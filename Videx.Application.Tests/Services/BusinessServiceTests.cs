using AutoMapper;
using FluentAssertions;
using MockQueryable;
using MockQueryable.Moq;
using Moq;
using Videx.Application.DTOs.Business;
using Videx.Application.Mappings;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Services;
using Xunit;

namespace Videx.Application.Tests.Services;

public class BusinessServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly IMapper _mapper;
    private readonly BusinessService _service;
    private readonly Mock<IRepository<Business>> _repoMock;

    public BusinessServiceTests()
    {
        _uowMock = new Mock<IUnitOfWork>();
        _repoMock = new Mock<IRepository<Business>>();

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<BusinessMappingProfile>();
        });
        _mapper = config.CreateMapper();

        _uowMock.Setup(u => u.Repository<Business>()).Returns(_repoMock.Object);
        _service = new BusinessService(_uowMock.Object, _mapper);
    }

    [Fact]
    public async Task GetByIdAsync_WhenBusinessNotFound_ReturnsFailure()
    {
        // Arrange
        var id = Guid.NewGuid();
        var emptyList = new List<Business>().AsQueryable().BuildMock();
        _repoMock.Setup(r => r.Query()).Returns(emptyList);

        // Act
        var result = await _service.GetByIdAsync(id);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Business not found.");
    }

    [Fact]
    public async Task CreateAsync_WhenOwnerAlreadyHasBusiness_ReturnsFailure()
    {
        // Arrange
        var ownerId = "owner-1";
        var dto = new CreateBusinessDto("Test", "Desc", "Restaurant", null, null, null);

        var businesses = new List<Business> { new Business { OwnerId = ownerId } }
            .AsQueryable().BuildMock();
        _repoMock.Setup(r => r.Query()).Returns(businesses);

        // Act
        var result = await _service.CreateAsync(dto, ownerId);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("already have a business");
    }
}
