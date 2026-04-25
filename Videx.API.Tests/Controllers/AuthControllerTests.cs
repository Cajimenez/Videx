using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Videx.API.Controllers;
using Videx.Application.DTOs.Auth;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;

namespace Videx.API.Tests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();
        _controller = new AuthController(_authServiceMock.Object);
    }

    [Fact]
    public async Task Register_WithValidData_ReturnsOk()
    {
        // Arrange
        var dto = new RegisterDto("John", "Doe", "john@test.com", "Pass@1234", "Pass@1234", "Client");
        var authResponse = new AuthResponseDto("token", "refresh", "id1", "john@test.com",
            "John", "Doe", "Client", DateTime.UtcNow.AddHours(1));

        _authServiceMock.Setup(s => s.RegisterAsync(dto, default))
            .ReturnsAsync(Result<AuthResponseDto>.Success(authResponse));

        // Act
        var result = await _controller.Register(dto, default);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var ok = (OkObjectResult)result;
        ok.Value.Should().Be(authResponse);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsBadRequest()
    {
        // Arrange
        var dto = new RegisterDto("John", "Doe", "existing@test.com", "Pass@1234", "Pass@1234", "Client");

        _authServiceMock.Setup(s => s.RegisterAsync(dto, default))
            .ReturnsAsync(Result<AuthResponseDto>.Failure("Email already registered."));

        // Act
        var result = await _controller.Register(dto, default);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOk()
    {
        // Arrange
        var dto = new LoginDto("john@test.com", "Pass@1234");
        var authResponse = new AuthResponseDto("token", "refresh", "id1", "john@test.com",
            "John", "Doe", "Client", DateTime.UtcNow.AddHours(1));

        _authServiceMock.Setup(s => s.LoginAsync(dto, default))
            .ReturnsAsync(Result<AuthResponseDto>.Success(authResponse));

        // Act
        var result = await _controller.Login(dto, default);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
    {
        // Arrange
        var dto = new LoginDto("wrong@test.com", "WrongPass");

        _authServiceMock.Setup(s => s.LoginAsync(dto, default))
            .ReturnsAsync(Result<AuthResponseDto>.Failure("Invalid credentials."));

        // Act
        var result = await _controller.Login(dto, default);

        // Assert
        result.Should().BeOfType<UnauthorizedObjectResult>();
    }
}
