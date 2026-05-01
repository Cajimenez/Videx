using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using Videx.API.Controllers;
using Videx.Application.DTOs.Business;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;

namespace Videx.API.Tests.Controllers;

public class BusinessControllerTests
{
    private readonly Mock<IBusinessService> _bizServiceMock;
    private readonly Mock<IFileStorageService> _storageMock;
    private readonly BusinessController _controller;

    public BusinessControllerTests()
    {
        _bizServiceMock = new Mock<IBusinessService>();
        _storageMock = new Mock<IFileStorageService>();
        _controller = new BusinessController(_bizServiceMock.Object, _storageMock.Object);

        // Set up a fake authenticated user
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "user-id-123"),
            new Claim(ClaimTypes.Role, "BusinessOwner")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithPagedResult()
    {
        // Arrange
        var pagedResult = PagedResult<BusinessDto>.Create(new List<BusinessDto>(), 0, 1, 12);
        _bizServiceMock.Setup(s => s.GetAllAsync(1, 12, null, default))
            .ReturnsAsync(Result<PagedResult<BusinessDto>>.Success(pagedResult));

        // Act
        var result = await _controller.GetAll(1, 12, null, default);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GetById_WhenNotFound_ReturnsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _bizServiceMock.Setup(s => s.GetByIdAsync(id, default))
            .ReturnsAsync(Result<BusinessDto>.Failure("Business not found."));

        // Act
        var result = await _controller.GetById(id, default);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task Create_WithValidData_ReturnsCreated()
    {
        // Arrange
        var dto = new CreateBusinessDto("Test Biz", "Desc", "Restaurant", null, null, null);
        var bizDto = new BusinessDto(Guid.NewGuid(), "Test Biz", "Desc", "Restaurant",
            null, null, null, null, true, false, "user-id-123", 0, 0, DateTime.UtcNow,
            null, null, false);

        _bizServiceMock.Setup(s => s.CreateAsync(dto, "user-id-123", default))
            .ReturnsAsync(Result<BusinessDto>.Success(bizDto));

        // Act
        var result = await _controller.Create(dto, default);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
    }
}
