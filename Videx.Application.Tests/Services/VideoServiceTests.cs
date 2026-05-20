using AutoMapper;
using FluentAssertions;
using MockQueryable;
using MockQueryable.Moq;
using Moq;
using Videx.Application.DTOs.Video;
using Videx.Application.Interfaces.Services;
using Videx.Application.Mappings;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Services;
using Xunit;
using Videx.Domain.Common;

namespace Videx.Application.Tests.Services;

public class VideoServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly Mock<IFileStorageService> _storageMock;
    private readonly Mock<ISubscriptionService> _subscriptionMock;
    private readonly IMapper _mapper;
    private readonly VideoService _service;
    private readonly Mock<IRepository<Video>> _repoMock;

    public VideoServiceTests()
    {
        _uowMock = new Mock<IUnitOfWork>();
        _storageMock = new Mock<IFileStorageService>();
        _subscriptionMock = new Mock<ISubscriptionService>();
        _repoMock = new Mock<IRepository<Video>>();

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<VideoMappingProfile>();
        });
        _mapper = config.CreateMapper();

        _uowMock.Setup(u => u.Repository<Video>()).Returns(_repoMock.Object);

        // Default: empty subscription repo (individual tests override when needed)
        var emptySubRepo = new Mock<IRepository<Subscription>>();
        emptySubRepo.Setup(r => r.Query()).Returns(new List<Subscription>().AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Subscription>()).Returns(emptySubRepo.Object);

        // Default: subscription active
        _subscriptionMock.Setup(s => s.HasActiveSubscriptionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _service = new VideoService(_uowMock.Object, _mapper, _storageMock.Object, _subscriptionMock.Object,
            new Mock<IEmailService>().Object, Microsoft.Extensions.Logging.Abstractions.NullLogger<VideoService>.Instance);
    }

    [Fact]
    public async Task GetByIdAsync_WhenVideoNotFound_ReturnsFailure()
    {
        // Arrange
        var id = Guid.NewGuid();
        var emptyList = new List<Video>().AsQueryable().BuildMock();
        _repoMock.Setup(r => r.Query()).Returns(emptyList);

        // Act
        var result = await _service.GetByIdAsync(id);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Video not found.");
    }

    [Fact]
    public async Task GetFilteredAsync_ReturnsPagedResult()
    {
        // Arrange
        var bizId = Guid.NewGuid();
        var activeSub = new Subscription { BusinessId = bizId, Status = SubscriptionStatus.Active };
        var biz = new Business { Id = bizId, Name = "Biz" };
        var videos = new List<Video>
        {
            new Video { Id = Guid.NewGuid(), Title = "Test", Status = VideoStatus.Active, RecordedAt = DateTime.UtcNow,
                BusinessId = bizId, Business = biz }
        };

        _repoMock.Setup(r => r.Query()).Returns(videos.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Video>()).Returns(_repoMock.Object);

        // Subscription repo returns the active subscription for this business
        var subRepo = new Mock<IRepository<Subscription>>();
        subRepo.Setup(r => r.Query()).Returns(new List<Subscription> { activeSub }.AsQueryable().BuildMock());
        _uowMock.Setup(u => u.Repository<Subscription>()).Returns(subRepo.Object);

        var filter = new VideoFilterDto();

        // Act
        var result = await _service.GetFilteredAsync(filter);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(1);
    }
}
