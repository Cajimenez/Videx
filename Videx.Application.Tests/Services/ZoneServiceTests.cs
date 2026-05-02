using AutoMapper;
using FluentAssertions;
using MockQueryable;
using Moq;
using Videx.Application.DTOs.Zone;
using Videx.Application.Mappings;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Services;
using Xunit;

namespace Videx.Application.Tests.Services;

public class ZoneServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly ZoneService _service;

    private readonly Guid _locationId = Guid.NewGuid();
    private readonly Guid _bizId = Guid.NewGuid();
    private const string OwnerId = "owner-1";
    private const string OtherOwnerId = "other-owner";

    public ZoneServiceTests()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<ZoneMappingProfile>();
            cfg.AddProfile<LocationMappingProfile>();
        });
        _service = new ZoneService(_uowMock.Object, config.CreateMapper());
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private StoreLocation MakeLocation(string ownerId = OwnerId) => new()
    {
        Id = _locationId,
        Name = "Main Store",
        Address = "123 Main St",
        City = "San José",
        State = "SJ",
        Country = "CR",
        BusinessId = _bizId,
        Business = new Business { Id = _bizId, OwnerId = ownerId }
    };

    private Zone MakeZone(string ownerId = OwnerId) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Camera 1",
        Description = "Entrance camera",
        IsActive = true,
        StoreLocationId = _locationId,
        StoreLocation = MakeLocation(ownerId)
    };

    private void SetupLocationRepo(StoreLocation? location)
    {
        var repo = new Mock<IRepository<StoreLocation>>();
        var data = location != null ? new List<StoreLocation> { location } : new List<StoreLocation>();
        repo.Setup(r => r.Query()).Returns(data.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<StoreLocation>()).Returns(repo.Object);
    }

    private Mock<IRepository<Zone>> SetupZoneRepo(IEnumerable<Zone>? zones = null)
    {
        var repo = new Mock<IRepository<Zone>>();
        var data = (zones ?? Enumerable.Empty<Zone>()).ToList();
        repo.Setup(r => r.Query()).Returns(data.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Zone>()).Returns(repo.Object);
        return repo;
    }

    // ── GetByLocationIdAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task GetByLocationIdAsync_ReturnsActiveZonesForLocation()
    {
        var activeZone = MakeZone();
        var inactiveZone = MakeZone();
        inactiveZone.IsActive = false;
        var otherLocationZone = MakeZone();
        otherLocationZone.StoreLocationId = Guid.NewGuid();

        SetupZoneRepo(new[] { activeZone, inactiveZone, otherLocationZone });

        var result = await _service.GetByLocationIdAsync(_locationId);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Count.Should().Be(1);
        result.Value![0].Name.Should().Be("Camera 1");
    }

    [Fact]
    public async Task GetByLocationIdAsync_NoZones_ReturnsEmptyList()
    {
        SetupZoneRepo();

        var result = await _service.GetByLocationIdAsync(_locationId);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().BeEmpty();
    }

    // ── GetByIdAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ZoneNotFound_ReturnsFailure()
    {
        SetupZoneRepo();

        var result = await _service.GetByIdAsync(Guid.NewGuid());

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task GetByIdAsync_ZoneFound_ReturnsDto()
    {
        var zone = MakeZone();
        SetupZoneRepo(new[] { zone });

        var result = await _service.GetByIdAsync(zone.Id);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Name.Should().Be("Camera 1");
        result.Value!.StoreLocationId.Should().Be(_locationId);
    }

    // ── CreateAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_LocationNotFound_ReturnsFailure()
    {
        SetupLocationRepo(null);

        var result = await _service.CreateAsync(_locationId, new CreateZoneDto("Cam 1", null), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task CreateAsync_WrongOwner_ReturnsFailure()
    {
        SetupLocationRepo(MakeLocation(OwnerId));
        SetupZoneRepo();

        var result = await _service.CreateAsync(_locationId, new CreateZoneDto("Cam 1", null), OtherOwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Unauthorized");
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_AddsZone()
    {
        SetupLocationRepo(MakeLocation());
        var zoneRepo = SetupZoneRepo();

        var dto = new CreateZoneDto("Camera 2", "Back door camera");
        await _service.CreateAsync(_locationId, dto, OwnerId);

        zoneRepo.Verify(r => r.AddAsync(
            It.Is<Zone>(z =>
                z.Name == "Camera 2" &&
                z.Description == "Back door camera" &&
                z.StoreLocationId == _locationId),
            It.IsAny<CancellationToken>()), Times.Once);

        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    // ── UpdateAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ZoneNotFound_ReturnsFailure()
    {
        SetupZoneRepo();

        var result = await _service.UpdateAsync(Guid.NewGuid(), new CreateZoneDto("X", null), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task UpdateAsync_WrongOwner_ReturnsFailure()
    {
        var zone = MakeZone(OwnerId);
        SetupZoneRepo(new[] { zone });

        var result = await _service.UpdateAsync(zone.Id, new CreateZoneDto("X", null), OtherOwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Unauthorized");
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_UpdatesZone()
    {
        var zone = MakeZone();
        var zoneRepo = SetupZoneRepo(new[] { zone });

        await _service.UpdateAsync(zone.Id, new CreateZoneDto("Camera Updated", "New desc"), OwnerId);

        zoneRepo.Verify(r => r.UpdateAsync(
            It.Is<Zone>(z => z.Name == "Camera Updated" && z.Description == "New desc"),
            It.IsAny<CancellationToken>()), Times.Once);

        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    // ── DeleteAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ZoneNotFound_ReturnsFailure()
    {
        SetupZoneRepo();

        var result = await _service.DeleteAsync(Guid.NewGuid(), OwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task DeleteAsync_WrongOwner_ReturnsFailure()
    {
        var zone = MakeZone(OwnerId);
        SetupZoneRepo(new[] { zone });

        var result = await _service.DeleteAsync(zone.Id, OtherOwnerId);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Unauthorized");
    }

    [Fact]
    public async Task DeleteAsync_ValidRequest_SoftDeletesZone()
    {
        var zone = MakeZone();
        var zoneRepo = SetupZoneRepo(new[] { zone });

        var result = await _service.DeleteAsync(zone.Id, OwnerId);

        result.IsSuccess.Should().BeTrue();
        zoneRepo.Verify(r => r.UpdateAsync(
            It.Is<Zone>(z => z.IsDeleted),
            It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }
}
