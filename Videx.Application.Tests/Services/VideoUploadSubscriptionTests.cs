using AutoMapper;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using MockQueryable;
using MockQueryable.Moq;
using Moq;
using Videx.Application.DTOs.Video;
using Videx.Application.Interfaces.Services;
using Videx.Application.Mappings;
using Videx.Domain.Common;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Services;
using Xunit;

namespace Videx.Application.Tests.Services;

public class VideoUploadSubscriptionTests
{
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly Mock<IFileStorageService> _storageMock;
    private readonly Mock<ISubscriptionService> _subscriptionMock;
    private readonly IMapper _mapper;
    private readonly VideoService _service;

    public VideoUploadSubscriptionTests()
    {
        _uowMock = new Mock<IUnitOfWork>();
        _storageMock = new Mock<IFileStorageService>();
        _subscriptionMock = new Mock<ISubscriptionService>();

        var config = new MapperConfiguration(cfg => cfg.AddProfile<VideoMappingProfile>());
        _mapper = config.CreateMapper();

        _service = new VideoService(_uowMock.Object, _mapper, _storageMock.Object, _subscriptionMock.Object);
    }

    // ─── Upload restriction ───────────────────────────────────────────────

    [Fact]
    public async Task UploadAsync_WithoutActiveSubscription_ReturnsFailure()
    {
        // Arrange
        var bizId = Guid.NewGuid();
        var ownerId = "owner-1";
        var business = new Business { Id = bizId, OwnerId = ownerId };

        var bizRepoMock = new Mock<IRepository<Business>>();
        bizRepoMock.Setup(r => r.GetByIdAsync(bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(business);

        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepoMock.Object);
        _subscriptionMock.Setup(s => s.HasActiveSubscriptionAsync(bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);  // No subscription

        var file = new Mock<IFormFile>();
        file.Setup(f => f.FileName).Returns("video.mp4");
        file.Setup(f => f.ContentType).Returns("video/mp4");
        file.Setup(f => f.Length).Returns(1000);

        var dto = new UploadVideoDto("Test Video", null, bizId, null, null, DateTime.UtcNow);

        // Act
        var result = await _service.UploadAsync(file.Object, dto, ownerId);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("active subscription");
    }

    [Fact]
    public async Task UploadAsync_WithActiveSubscription_Succeeds()
    {
        // Arrange
        var bizId = Guid.NewGuid();
        var ownerId = "owner-1";
        var business = new Business { Id = bizId, OwnerId = ownerId };

        var bizRepoMock = new Mock<IRepository<Business>>();
        bizRepoMock.Setup(r => r.GetByIdAsync(bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(business);

        var videoRepoMock = new Mock<IRepository<Video>>();
        videoRepoMock.Setup(r => r.Query())
            .Returns(new List<Video>().AsQueryable().BuildMock());

        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepoMock.Object);

        _subscriptionMock.Setup(s => s.HasActiveSubscriptionAsync(bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);  // Active subscription

        _storageMock.Setup(s => s.UploadVideoAsync(It.IsAny<IFormFile>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("videos/bizId/test.mp4");

        var file = new Mock<IFormFile>();
        file.Setup(f => f.FileName).Returns("video.mp4");
        file.Setup(f => f.ContentType).Returns("video/mp4");
        file.Setup(f => f.Length).Returns(1000);

        var dto = new UploadVideoDto("Test Video", null, bizId, null, null, DateTime.UtcNow);

        // Act
        var result = await _service.UploadAsync(file.Object, dto, ownerId);

        // Assert — video repo AddAsync + SaveChanges should have been called
        videoRepoMock.Verify(r => r.AddAsync(It.IsAny<Video>(), It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    // ─── Visibility: unsubscribed business videos hidden ─────────────────

    [Fact]
    public async Task GetFilteredAsync_HidesVideosFromUnsubscribedBusiness()
    {
        // Arrange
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
            // unsubscribedBizId has no active subscription
        };

        var videoRepoMock = new Mock<IRepository<Video>>();
        videoRepoMock.Setup(r => r.Query()).Returns(videos.AsQueryable().BuildMock());

        var subRepoMock = new Mock<IRepository<Subscription>>();
        subRepoMock.Setup(r => r.Query()).Returns(subscriptions.AsQueryable().BuildMock());

        // Required: Business repo for trial check
        var bizRepoMock = new Mock<IRepository<Business>>();
        bizRepoMock.Setup(r => r.Query()).Returns(new List<Business>().AsQueryable().BuildMock());

        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Subscription>()).Returns(subRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepoMock.Object);

        // Act
        var result = await _service.GetFilteredAsync(new VideoFilterDto());

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items[0].Title.Should().Be("Subscribed Video");
    }

    [Fact]
    public async Task GetFilteredAsync_ShowsVideosOnlyFromActiveSubscriptions()
    {
        // Arrange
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

        // Required: Business repo for trial check
        var bizRepoMock = new Mock<IRepository<Business>>();
        bizRepoMock.Setup(r => r.Query()).Returns(new List<Business>().AsQueryable().BuildMock());

        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Subscription>()).Returns(subRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepoMock.Object);

        // Act
        var result = await _service.GetFilteredAsync(new VideoFilterDto());

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items[0].Title.Should().Be("Active Biz Video");
    }
}
