using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using System.Security.Claims;
using Videx.API.Controllers;
using Videx.Application.DTOs.Business;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;

namespace Videx.API.Tests.Controllers;

public class BusinessControllerTests
{
    private readonly Mock<IBusinessService> _bizServiceMock;
    private readonly Mock<IFileStorageService> _storageMock;
    private readonly Mock<IEmailService> _emailMock;
    private readonly Mock<UserManager<ApplicationUser>> _usersMock;
    private readonly BusinessController _controller;

    public BusinessControllerTests()
    {
        _bizServiceMock = new Mock<IBusinessService>();
        _storageMock    = new Mock<IFileStorageService>();
        _emailMock      = new Mock<IEmailService>();
        _usersMock      = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(),
            Mock.Of<IOptions<IdentityOptions>>(),
            Mock.Of<IPasswordHasher<ApplicationUser>>(),
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            Mock.Of<ILookupNormalizer>(),
            Mock.Of<IdentityErrorDescriber>(),
            Mock.Of<IServiceProvider>(),
            Mock.Of<ILogger<UserManager<ApplicationUser>>>());

        _controller = new BusinessController(
            _bizServiceMock.Object,
            _storageMock.Object,
            _emailMock.Object,
            _usersMock.Object);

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

        _usersMock.Setup(u => u.FindByIdAsync("user-id-123"))
            .ReturnsAsync((ApplicationUser?)null); // no email → skip send

        // Act
        var result = await _controller.Create(dto, default);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
    }
}
