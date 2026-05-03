using AutoMapper;
using FluentAssertions;
using MockQueryable;
using MockQueryable.Moq;
using Moq;
using Videx.Application.DTOs.Video;
using Videx.Application.Interfaces.Services;
using Videx.Application.Mappings;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Services;
using Xunit;

namespace Videx.Application.Tests.Services;

public class RegisterFromStorageTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IFileStorageService> _storageMock = new();
    private readonly Mock<ISubscriptionService> _subscriptionMock = new();
    private readonly VideoService _service;

    // Reusable test data
    private readonly Guid _bizId = Guid.NewGuid();
    private const string OwnerId = "owner-1";
    private const string OtherOwnerId = "other-owner";
    private const string StoragePath = "videos/test-biz/abc123.mp4";

    private static RegisterVideoDto MakeDto(Guid bizId, string path = StoragePath) =>
        new(bizId, null, null, path, "recording.mp4", "Test Recording",
            null, DateTime.UtcNow, "video/mp4", 50_000_000);

    public RegisterFromStorageTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<VideoMappingProfile>());
        var mapper = config.CreateMapper();
        _service = new VideoService(_uowMock.Object, mapper, _storageMock.Object, _subscriptionMock.Object,
            new Mock<IEmailService>().Object, Microsoft.Extensions.Logging.Abstractions.NullLogger<VideoService>.Instance);
    }

    // ── Helper: set up Business repo ──────────────────────────────────────────

    private void SetupBusiness(Business? business)
    {
        var bizRepo = new Mock<IRepository<Business>>();
        bizRepo.Setup(r => r.GetByIdAsync(_bizId, It.IsAny<CancellationToken>()))
               .ReturnsAsync(business);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepo.Object);
    }

    private Mock<IRepository<Video>> SetupVideoRepo(IEnumerable<Video>? existing = null)
    {
        var repo = new Mock<IRepository<Video>>();
        repo.Setup(r => r.Query())
            .Returns((existing ?? Enumerable.Empty<Video>()).AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Video>()).Returns(repo.Object);
        return repo;
    }

    // ── 1. Business not found ─────────────────────────────────────────────────

    [Fact]
    public async Task RegisterFromStorageAsync_BusinessNotFound_ReturnsFailure()
    {
        SetupBusiness(null);

        var result = await _service.RegisterFromStorageAsync(MakeDto(_bizId), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Business not found");
    }

    // ── 2. Wrong owner ────────────────────────────────────────────────────────

    [Fact]
    public async Task RegisterFromStorageAsync_WrongOwner_ReturnsFailure()
    {
        SetupBusiness(new Business { Id = _bizId, OwnerId = OwnerId });

        var result = await _service.RegisterFromStorageAsync(MakeDto(_bizId), OtherOwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Unauthorized");
    }

    // ── 3. No subscription and no active trial ────────────────────────────────

    [Fact]
    public async Task RegisterFromStorageAsync_NoSubscriptionAndNoTrial_ReturnsFailure()
    {
        SetupBusiness(new Business { Id = _bizId, OwnerId = OwnerId, TrialEndsAt = null });
        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(_bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.RegisterFromStorageAsync(MakeDto(_bizId), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("subscription");
    }

    // ── 4. Expired trial, no subscription ─────────────────────────────────────

    [Fact]
    public async Task RegisterFromStorageAsync_ExpiredTrialNoSubscription_ReturnsFailure()
    {
        SetupBusiness(new Business
        {
            Id = _bizId,
            OwnerId = OwnerId,
            TrialEndsAt = DateTime.UtcNow.AddDays(-1)   // expired yesterday
        });
        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(_bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.RegisterFromStorageAsync(MakeDto(_bizId), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("subscription");
    }

    // ── 5. Duplicate storage path ─────────────────────────────────────────────

    [Fact]
    public async Task RegisterFromStorageAsync_DuplicateStoragePath_ReturnsFailure()
    {
        SetupBusiness(new Business { Id = _bizId, OwnerId = OwnerId });
        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(_bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Existing video with same StoragePath
        var existing = new List<Video>
        {
            new Video { Id = Guid.NewGuid(), StoragePath = StoragePath, BusinessId = _bizId }
        };
        SetupVideoRepo(existing);

        var result = await _service.RegisterFromStorageAsync(MakeDto(_bizId), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("already exists");
    }

    // ── 6. Active subscription → video added ─────────────────────────────────

    [Fact]
    public async Task RegisterFromStorageAsync_WithActiveSubscription_AddsVideo()
    {
        SetupBusiness(new Business { Id = _bizId, OwnerId = OwnerId });
        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(_bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var videoRepo = SetupVideoRepo(); // no duplicates

        var dto = MakeDto(_bizId);
        await _service.RegisterFromStorageAsync(dto, OwnerId);

        videoRepo.Verify(r => r.AddAsync(
            It.Is<Video>(v =>
                v.StoragePath  == dto.StoragePath &&
                v.BusinessId   == _bizId          &&
                v.FileName     == dto.FileName     &&
                v.FileSizeBytes == dto.FileSizeBytes),
            It.IsAny<CancellationToken>()), Times.Once);

        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    // ── 7. Active trial (no subscription) → video added ──────────────────────

    [Fact]
    public async Task RegisterFromStorageAsync_WithActiveTrial_AddsVideo()
    {
        SetupBusiness(new Business
        {
            Id = _bizId,
            OwnerId = OwnerId,
            TrialEndsAt = DateTime.UtcNow.AddDays(5)    // trial active
        });
        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(_bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);   // no paid subscription, but trial is enough

        var videoRepo = SetupVideoRepo();

        var dto = MakeDto(_bizId);
        await _service.RegisterFromStorageAsync(dto, OwnerId);

        videoRepo.Verify(r => r.AddAsync(
            It.Is<Video>(v => v.StoragePath == dto.StoragePath),
            It.IsAny<CancellationToken>()), Times.Once);

        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    // ── 8. Correct fields saved ───────────────────────────────────────────────

    [Fact]
    public async Task RegisterFromStorageAsync_SavesAllFieldsCorrectly()
    {
        var locationId = Guid.NewGuid();
        SetupBusiness(new Business { Id = _bizId, OwnerId = OwnerId });
        _subscriptionMock
            .Setup(s => s.HasActiveSubscriptionAsync(_bizId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var videoRepo = SetupVideoRepo();

        var recordedAt = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);
        var dto = new RegisterVideoDto(
            _bizId, locationId, null, "videos/biz/specific.mp4",
            "specific.mp4", "Match Highlights", "Great game",
            recordedAt, "video/mp4", 200_000_000, 3600);

        await _service.RegisterFromStorageAsync(dto, OwnerId);

        videoRepo.Verify(r => r.AddAsync(
            It.Is<Video>(v =>
                v.Title           == "Match Highlights"        &&
                v.Description     == "Great game"              &&
                v.FileName        == "specific.mp4"            &&
                v.StoragePath     == "videos/biz/specific.mp4" &&
                v.FileSizeBytes   == 200_000_000               &&
                v.DurationSeconds == 3600                      &&
                v.RecordedAt      == recordedAt                &&
                v.BusinessId      == _bizId                    &&
                v.StoreLocationId == locationId),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
