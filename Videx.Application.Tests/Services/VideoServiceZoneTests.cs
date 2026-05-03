using AutoMapper;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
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

/// <summary>
/// Tests that verify Zone validation logic inside VideoService:
///   - UploadAsync   : zone must exist and belong to the given location
///   - UpdateAsync   : same rules apply on edit
///   - RegisterFromStorageAsync : same rules apply for watcher script path
///   - GetFilteredAsync : ZoneId filter returns only matching videos
/// </summary>
public class VideoServiceZoneTests
{
    // ── Infrastructure ────────────────────────────────────────────────────────

    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IFileStorageService> _storageMock = new();
    private readonly Mock<ISubscriptionService> _subscriptionMock = new();
    private readonly VideoService _service;

    private readonly Guid _bizId = Guid.NewGuid();
    private readonly Guid _locationId = Guid.NewGuid();
    private readonly Guid _zoneId = Guid.NewGuid();
    private readonly Guid _otherLocationId = Guid.NewGuid();
    private const string OwnerId = "owner-1";

    public VideoServiceZoneTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<VideoMappingProfile>());
        _service = new VideoService(_uowMock.Object, config.CreateMapper(), _storageMock.Object, _subscriptionMock.Object,
            new Mock<IEmailService>().Object, Microsoft.Extensions.Logging.Abstractions.NullLogger<VideoService>.Instance);

        // Active subscription by default
        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Storage upload returns a fixed path
        _storageMock
            .Setup(s => s.UploadVideoAsync(It.IsAny<IFormFile>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("videos/test/new.mp4");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SetupBusiness()
    {
        var biz = new Business { Id = _bizId, OwnerId = OwnerId };
        var bizRepo = new Mock<IRepository<Business>>();
        // UploadAsync uses Query().Include(b => b.Owner).FirstOrDefaultAsync() — must use BuildMock
        bizRepo.Setup(r => r.Query())
               .Returns(new List<Business> { biz }.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepo.Object);
    }

    private void SetupZoneRepo(Zone? zone)
    {
        var repo = new Mock<IRepository<Zone>>();
        repo.Setup(r => r.GetByIdAsync(_zoneId, It.IsAny<CancellationToken>())).ReturnsAsync(zone);
        _uowMock.Setup(u => u.Repository<Zone>()).Returns(repo.Object);
    }

    private Mock<IRepository<Video>> SetupVideoRepo(IEnumerable<Video>? videos = null)
    {
        var repo = new Mock<IRepository<Video>>();
        repo.Setup(r => r.Query())
            .Returns((videos ?? Enumerable.Empty<Video>()).AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Video>()).Returns(repo.Object);
        return repo;
    }

    private static Mock<IFormFile> MakeFile()
    {
        // MP4 magic: ftyp at offset 4 (bytes 4-7 = 0x66 0x74 0x79 0x70)
        var bytes = new byte[12];
        bytes[4] = 0x66; bytes[5] = 0x74; bytes[6] = 0x79; bytes[7] = 0x70;

        var f = new Mock<IFormFile>();
        f.Setup(x => x.FileName).Returns("cam.mp4");
        f.Setup(x => x.ContentType).Returns("video/mp4");
        f.Setup(x => x.Length).Returns(10_000_000);
        f.Setup(x => x.OpenReadStream()).Returns(new MemoryStream(bytes));
        return f;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  UploadAsync — zone validation
    // ══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task UploadAsync_WithValidZone_SetsZoneIdOnVideo()
    {
        // Zone belongs to the correct location
        var zone = new Zone { Id = _zoneId, StoreLocationId = _locationId };
        SetupBusiness();
        SetupZoneRepo(zone);
        var videoRepo = SetupVideoRepo();

        var dto = new UploadVideoDto("Title", null, _bizId, _locationId, _zoneId, DateTime.UtcNow);
        await _service.UploadAsync(MakeFile().Object, dto, OwnerId);

        videoRepo.Verify(r => r.AddAsync(
            It.Is<Video>(v => v.ZoneId == _zoneId && v.StoreLocationId == _locationId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadAsync_WithZoneFromDifferentLocation_ReturnsFailure()
    {
        // Zone belongs to a DIFFERENT location
        var zone = new Zone { Id = _zoneId, StoreLocationId = _otherLocationId };
        SetupBusiness();
        SetupZoneRepo(zone);

        var dto = new UploadVideoDto("Title", null, _bizId, _locationId, _zoneId, DateTime.UtcNow);
        var result = await _service.UploadAsync(MakeFile().Object, dto, OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("store location");
    }

    [Fact]
    public async Task UploadAsync_WithNonExistentZone_ReturnsFailure()
    {
        SetupBusiness();
        SetupZoneRepo(null); // zone not found

        var dto = new UploadVideoDto("Title", null, _bizId, _locationId, _zoneId, DateTime.UtcNow);
        var result = await _service.UploadAsync(MakeFile().Object, dto, OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Zone not found");
    }

    [Fact]
    public async Task UploadAsync_WithoutZone_SucceedsAndLeavesZoneNull()
    {
        SetupBusiness();
        var videoRepo = SetupVideoRepo();

        var dto = new UploadVideoDto("Title", null, _bizId, _locationId, null, DateTime.UtcNow);
        await _service.UploadAsync(MakeFile().Object, dto, OwnerId);

        videoRepo.Verify(r => r.AddAsync(
            It.Is<Video>(v => v.ZoneId == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  UpdateAsync — zone validation
    // ══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task UpdateAsync_WithZoneFromDifferentLocation_ReturnsFailure()
    {
        var videoId = Guid.NewGuid();
        var existingVideo = new Video
        {
            Id = videoId,
            BusinessId = _bizId,
            Business = new Business { Id = _bizId, OwnerId = OwnerId }
        };

        var videoRepo = new Mock<IRepository<Video>>();
        videoRepo.Setup(r => r.Query())
            .Returns(new List<Video> { existingVideo }.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepo.Object);

        // Zone belongs to a DIFFERENT location
        var zone = new Zone { Id = _zoneId, StoreLocationId = _otherLocationId };
        SetupZoneRepo(zone);

        var dto = new UploadVideoDto("Updated", null, _bizId, _locationId, _zoneId, DateTime.UtcNow);
        var result = await _service.UpdateAsync(videoId, dto, OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("store location");
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistentZone_ReturnsFailure()
    {
        var videoId = Guid.NewGuid();
        var existingVideo = new Video
        {
            Id = videoId,
            BusinessId = _bizId,
            Business = new Business { Id = _bizId, OwnerId = OwnerId }
        };

        var videoRepo = new Mock<IRepository<Video>>();
        videoRepo.Setup(r => r.Query())
            .Returns(new List<Video> { existingVideo }.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepo.Object);

        SetupZoneRepo(null); // zone not found

        var dto = new UploadVideoDto("Updated", null, _bizId, _locationId, _zoneId, DateTime.UtcNow);
        var result = await _service.UpdateAsync(videoId, dto, OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Zone not found");
    }

    [Fact]
    public async Task UpdateAsync_WithValidZone_UpdatesZoneId()
    {
        var videoId = Guid.NewGuid();
        var existingVideo = new Video
        {
            Id = videoId,
            BusinessId = _bizId,
            Business = new Business { Id = _bizId, OwnerId = OwnerId }
        };

        var videoRepo = new Mock<IRepository<Video>>();
        videoRepo.Setup(r => r.Query())
            .Returns(new List<Video> { existingVideo }.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Video>()).Returns(videoRepo.Object);

        var zone = new Zone { Id = _zoneId, StoreLocationId = _locationId };
        SetupZoneRepo(zone);

        var dto = new UploadVideoDto("Updated title", null, _bizId, _locationId, _zoneId, DateTime.UtcNow);
        await _service.UpdateAsync(videoId, dto, OwnerId);

        videoRepo.Verify(r => r.UpdateAsync(
            It.Is<Video>(v => v.ZoneId == _zoneId && v.Title == "Updated title"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  RegisterFromStorageAsync — zone validation
    // ══════════════════════════════════════════════════════════════════════════

    private RegisterVideoDto MakeRegisterDto(Guid? zoneId) =>
        new(_bizId, _locationId, zoneId, "videos/biz/test.mp4",
            "test.mp4", "Camera Feed", null, DateTime.UtcNow, "video/mp4", 50_000_000);

    [Fact]
    public async Task RegisterFromStorageAsync_WithValidZone_SetsZoneIdOnVideo()
    {
        var biz = new Business { Id = _bizId, OwnerId = OwnerId };
        var bizRepo = new Mock<IRepository<Business>>();
        bizRepo.Setup(r => r.GetByIdAsync(_bizId, It.IsAny<CancellationToken>())).ReturnsAsync(biz);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepo.Object);

        var zone = new Zone { Id = _zoneId, StoreLocationId = _locationId };
        SetupZoneRepo(zone);
        var videoRepo = SetupVideoRepo(); // no duplicates

        await _service.RegisterFromStorageAsync(MakeRegisterDto(_zoneId), OwnerId);

        videoRepo.Verify(r => r.AddAsync(
            It.Is<Video>(v => v.ZoneId == _zoneId && v.StoreLocationId == _locationId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterFromStorageAsync_WithZoneFromDifferentLocation_ReturnsFailure()
    {
        var biz = new Business { Id = _bizId, OwnerId = OwnerId };
        var bizRepo = new Mock<IRepository<Business>>();
        bizRepo.Setup(r => r.GetByIdAsync(_bizId, It.IsAny<CancellationToken>())).ReturnsAsync(biz);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepo.Object);

        // Zone belongs to a DIFFERENT location
        var zone = new Zone { Id = _zoneId, StoreLocationId = _otherLocationId };
        SetupZoneRepo(zone);
        SetupVideoRepo(); // no duplicates

        var result = await _service.RegisterFromStorageAsync(MakeRegisterDto(_zoneId), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("store location");
    }

    [Fact]
    public async Task RegisterFromStorageAsync_WithNonExistentZone_ReturnsFailure()
    {
        var biz = new Business { Id = _bizId, OwnerId = OwnerId };
        var bizRepo = new Mock<IRepository<Business>>();
        bizRepo.Setup(r => r.GetByIdAsync(_bizId, It.IsAny<CancellationToken>())).ReturnsAsync(biz);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepo.Object);

        SetupZoneRepo(null); // zone not found
        SetupVideoRepo();    // no duplicates

        var result = await _service.RegisterFromStorageAsync(MakeRegisterDto(_zoneId), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Zone not found");
    }

    [Fact]
    public async Task RegisterFromStorageAsync_WithoutZone_SucceedsAndLeavesZoneNull()
    {
        var biz = new Business { Id = _bizId, OwnerId = OwnerId };
        var bizRepo = new Mock<IRepository<Business>>();
        bizRepo.Setup(r => r.GetByIdAsync(_bizId, It.IsAny<CancellationToken>())).ReturnsAsync(biz);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepo.Object);

        var videoRepo = SetupVideoRepo();

        await _service.RegisterFromStorageAsync(MakeRegisterDto(null), OwnerId);

        videoRepo.Verify(r => r.AddAsync(
            It.Is<Video>(v => v.ZoneId == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  GetFilteredAsync — ZoneId filter
    // ══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task GetFilteredAsync_WithZoneFilter_ReturnsOnlyMatchingVideos()
    {
        var bizId = Guid.NewGuid();
        var targetZoneId = Guid.NewGuid();
        var otherZoneId = Guid.NewGuid();

        var videos = new List<Video>
        {
            new Video
            {
                Id = Guid.NewGuid(), Title = "Zone A Video", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = bizId,
                Business = new Business { Id = bizId, Name = "Biz" },
                ZoneId = targetZoneId, Zone = new Zone { Id = targetZoneId, Name = "Camera 1" }
            },
            new Video
            {
                Id = Guid.NewGuid(), Title = "Zone B Video", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = bizId,
                Business = new Business { Id = bizId, Name = "Biz" },
                ZoneId = otherZoneId, Zone = new Zone { Id = otherZoneId, Name = "Camera 2" }
            },
            new Video
            {
                Id = Guid.NewGuid(), Title = "No Zone Video", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = bizId,
                Business = new Business { Id = bizId, Name = "Biz" },
                ZoneId = null
            }
        };

        var subscriptions = new List<Subscription>
        {
            new Subscription { BusinessId = bizId, Status = SubscriptionStatus.Active }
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

        var filter = new VideoFilterDto(ZoneId: targetZoneId);
        var result = await _service.GetFilteredAsync(filter);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items[0].Title.Should().Be("Zone A Video");
        result.Value.Items[0].ZoneId.Should().Be(targetZoneId);
    }

    [Fact]
    public async Task GetFilteredAsync_WithoutZoneFilter_ReturnsAllVideos()
    {
        var bizId = Guid.NewGuid();

        var videos = new List<Video>
        {
            new Video
            {
                Id = Guid.NewGuid(), Title = "With Zone", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = bizId,
                Business = new Business { Id = bizId, Name = "Biz" },
                ZoneId = Guid.NewGuid()
            },
            new Video
            {
                Id = Guid.NewGuid(), Title = "No Zone", Status = VideoStatus.Active,
                RecordedAt = DateTime.UtcNow, BusinessId = bizId,
                Business = new Business { Id = bizId, Name = "Biz" },
                ZoneId = null
            }
        };

        var subscriptions = new List<Subscription>
        {
            new Subscription { BusinessId = bizId, Status = SubscriptionStatus.Active }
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

        var filter = new VideoFilterDto(); // no zone filter
        var result = await _service.GetFilteredAsync(filter);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(2);
    }
}
