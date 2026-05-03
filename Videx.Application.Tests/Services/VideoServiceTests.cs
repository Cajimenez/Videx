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
        var videos = new List<Video>
        {
            new Video { Id = Guid.NewGuid(), Title = "Test", Status = VideoStatus.Active, RecordedAt = DateTime.UtcNow,
                BusinessId = bizId, Business = new Business { Id = bizId, Name = "Biz" } }
        };
        var subscriptions = new List<Subscription>
        {
            new Subscription { BusinessId = bizId, Status = SubscriptionStatus.Active }
        };

        var mockVideoQueryable = videos.AsQueryable().BuildMock();
        var mockSubQueryable = subscriptions.AsQueryable().BuildMock();

        var subRepoMock = new Mock<IRepository<Subscription>>();
        subRepoMock.Setup(r => r.Query()).Returns(mockSubQueryable);

        // Required: Business repo for trial check
        var bizRepoMock = new Mock<IRepository<Business>>();
        bizRepoMock.Setup(r => r.Query()).Returns(new List<Business>().AsQueryable().BuildMock());

        _repoMock.Setup(r => r.Query()).Returns(mockVideoQueryable);
        _uowMock.Setup(u => u.Repository<Video>()).Returns(_repoMock.Object);
        _uowMock.Setup(u => u.Repository<Subscription>()).Returns(subRepoMock.Object);
        _uowMock.Setup(u => u.Repository<Business>()).Returns(bizRepoMock.Object);

        var filter = new VideoFilterDto();

        // Act
        var result = await _service.GetFilteredAsync(filter);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(1);
    }
}
