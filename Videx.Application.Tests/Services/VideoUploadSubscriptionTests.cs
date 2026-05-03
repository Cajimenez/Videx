using AutoMapper;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable;
using Moq;
using Videx.Application.DTOs.Video;
using Videx.Application.Interfaces.Services;
using Videx.Application.Mappings;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Services;
using Xunit;

namespace Videx.Application.Tests.Services;

public class VideoUploadSubscriptionTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IFileStorageService> _storageMock = new();
    private readonly Mock<ISubscriptionService> _subscriptionMock = new();
    private readonly Mock<IEmailService> _emailMock = new();
    private readonly VideoService _service;

    public VideoUploadSubscriptionTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<VideoMappingProfile>());
        _service = new VideoService(
            _uowMock.Object,
            config.CreateMapper(),
            _storageMock.Object,
            _subscriptionMock.Object,
            _emailMock.Object,
            NullLogger<VideoService>.Instance);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Sets up Business repo so Query().FirstOrDefaultAsync() returns the given business.</summary>
    private void SetupBizQuery(Business? biz)
    {
        var repo = new Mock<IRepository<Business>>();
        var data = biz != null ? new List<Business> { biz } : new List<Business>();
        repo.Setup(r => r.Query()).Returns(data.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Business>()).Returns(repo.Object);
    }

    /// <summary>Returns a mock IFormFile with valid MP4 magic bytes in the stream.</summary>
    private static Mock<IFormFile> MakeValidMp4File(string name = "video.mp4", long size = 10_000_000)
    {
        // MP4 magic: 00 00 00 18 66 74 79 70  ("ftyp" at offset 4)
        var bytes = new byte[12];
        bytes[4] = 0x66; bytes[5] = 0x74; bytes[6] = 0x79; bytes[7] = 0x70;

        var file = new Mock<IFormFile>();
        file.Setup(f => f.FileName).Returns(name);
        file.Setup(f => f.ContentType).Returns("video/mp4");
        file.Setup(f => f.Length).Returns(size);
        file.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(bytes));
        return file;
    }

    /// <summary>Returns a mock IFormFile with corrupt (non-video) bytes.</summary>
    private static Mock<IFormFile> MakeCorruptFile(string name = "bad.mp4")
    {
        var bytes = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00, 0x00, 0x00, 0x00 }; // ZIP header
        var file = new Mock<IFormFile>();
        file.Setup(f => f.FileName).Returns(name);
        file.Setup(f => f.ContentType).Returns("video/mp4");
        file.Setup(f => f.Length).Returns(bytes.Length);
        file.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(bytes));
        return file;
    }

    // ─── Upload restriction ───────────────────────────────────────────────────

    [Fact]
    public async Task UploadAsync_WithoutActiveSubscription_ReturnsFailure()
    {
        var bizId = Guid.NewGuid();
        const string ownerId = "owner-1";
        SetupBizQuery(new Business { Id = bizId, OwnerId = ownerId });

        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var dto = new UploadVideoDto("Test Video", null, bizId, null, null, DateTime.UtcNow);
        var result = await _service.UploadAsync(MakeValidMp4File().Object, dto, ownerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("active subscription");
    }

    [Fact]
    public async Task UploadAsync_WithActiveSubscription_Succeeds()
    {
        var bizId = Guid.NewGuid();
        const string ownerId = "owner-1";
        SetupBizQuery(new Business { Id = bizId, OwnerId = ownerId });

        var videoRepoMock = new Mock<IRepository<Video>>();
        videoRepoMock.Setup(r => r.Query())
            .Returns(new List<Video>().AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepoMock.Object);

        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _storageMock
            .Setup(s => s.UploadVideoAsync(It.IsAny<IFormFile>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("videos/bizId/test.mp4");

        var dto = new UploadVideoDto("Test Video", null, bizId, null, null, DateTime.UtcNow);
        await _service.UploadAsync(MakeValidMp4File().Object, dto, ownerId);

        videoRepoMock.Verify(r => r.AddAsync(It.IsAny<Video>(), It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    // ─── Corrupt file validation ──────────────────────────────────────────────

    [Fact]
    public async Task UploadAsync_WithCorruptFile_ReturnsFailureAndSendsEmails()
    {
        var bizId = Guid.NewGuid();
        const string ownerId = "owner-1";
        const string ownerEmail = "owner@example.com";

        SetupBizQuery(new Business
        {
            Id = bizId,
            OwnerId = ownerId,
            Name = "Test Biz",
            Owner = new ApplicationUser { Id = ownerId, Email = ownerEmail }
        });

        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var dto = new UploadVideoDto("Bad Video", null, bizId, null, null, DateTime.UtcNow);
        var result = await _service.UploadAsync(MakeCorruptFile().Object, dto, ownerId);

        // Upload rejected
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("video file could not be processed");

        // Emails sent: one to owner, one to support
        _emailMock.Verify(e => e.SendAsync(ownerEmail, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        _emailMock.Verify(e => e.SendAsync("support@videxcr.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadAsync_WithEmptyFile_ReturnsFailure()
    {
        var bizId = Guid.NewGuid();
        const string ownerId = "owner-1";
        SetupBizQuery(new Business { Id = bizId, OwnerId = ownerId, Name = "Biz" });

        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var emptyFile = new Mock<IFormFile>();
        emptyFile.Setup(f => f.FileName).Returns("empty.mp4");
        emptyFile.Setup(f => f.ContentType).Returns("video/mp4");
        emptyFile.Setup(f => f.Length).Returns(0L);
        emptyFile.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(Array.Empty<byte>()));

        var dto = new UploadVideoDto("Empty", null, bizId, null, null, DateTime.UtcNow);
        var result = await _service.UploadAsync(emptyFile.Object, dto, ownerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("video file could not be processed");
    }

    // ─── Visibility: unsubscribed business videos hidden ─────────────────────

    [Fact]
    public async Task GetFilteredAsync_HidesVideosFromUnsubscribedBusiness()
    {
        var subscribedBizId = Guid.NewGuid();
        var unsubscribedBizId = Guid.NewGuid();

        var videos = new List<Video>
        {
            new Video { Id = Guid.NewGuid(), Title = "Subscribed Video", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = subscribedBizId,
                Business = new Business { Id = subscribedBizId, Name = "Biz A" } },
            new Video { Id = Guid.NewGuid(), Title = "Unsubscribed Video", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = unsubscribedBizId,
                Business = new Business { Id = unsubscribedBizId, Name = "Biz B" } }
        };
        var subscriptions = new List<Subscription>
        {
            new Subscription { BusinessId = subscribedBizId, Status = SubscriptionStatus.Active }
        };

        var videoRepoMock = new Mock<IRepository<Video>>();
        videoRepoMock.Setup(r => r.Query()).Returns(videos.AsQueryable().BuildMock());
        var subRepoMock = new Mock<IRepository<Subscription>>();
        subRepoMock.Setup(r => r.Query()).Returns(subscriptions.AsQueryable().BuildMock());
        var bizRepoMock = new Mock<IRepository<Business>>();
        bizRepoMock.Setup(r => r.Query()).Returns(new List<Business>().AsQueryable().BuildMock());

        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Subscription>()).Returns(subRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepoMock.Object);

        var result = await _service.GetFilteredAsync(new VideoFilterDto());

        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items[0].Title.Should().Be("Subscribed Video");
    }

    [Fact]
    public async Task GetFilteredAsync_ShowsVideosOnlyFromActiveSubscriptions()
    {
        var activeBizId = Guid.NewGuid();
        var cancelledBizId = Guid.NewGuid();

        var videos = new List<Video>
        {
            new Video { Id = Guid.NewGuid(), Title = "Active Biz Video", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = activeBizId,
                Business = new Business { Id = activeBizId, Name = "Active" } },
            new Video { Id = Guid.NewGuid(), Title = "Cancelled Biz Video", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = cancelledBizId,
                Business = new Business { Id = cancelledBizId, Name = "Cancelled" } }
        };
        var subscriptions = new List<Subscription>
        {
            new Subscription { BusinessId = activeBizId, Status = SubscriptionStatus.Active },
            new Subscription { BusinessId = cancelledBizId, Status = SubscriptionStatus.Cancelled }
        };

        var videoRepoMock = new Mock<IRepository<Video>>();
        videoRepoMock.Setup(r => r.Query()).Returns(videos.AsQueryable().BuildMock());
        var subRepoMock = new Mock<IRepository<Subscription>>();
        subRepoMock.Setup(r => r.Query()).Returns(subscriptions.AsQueryable().BuildMock());
        var bizRepoMock = new Mock<IRepository<Business>>();
        bizRepoMock.Setup(r => r.Query()).Returns(new List<Business>().AsQueryable().BuildMock());

        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Subscription>()).Returns(subRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepoMock.Object);

        var result = await _service.GetFilteredAsync(new VideoFilterDto());

        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items[0].Title.Should().Be("Active Biz Video");
    }
}
