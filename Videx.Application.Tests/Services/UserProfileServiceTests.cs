using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Moq;
using Videx.Application.DTOs.Auth;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Entities;
using Videx.Infrastructure.Services;
using Xunit;

namespace Videx.Application.Tests.Services;

public class UserProfileServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<IFileStorageService> _storageMock;
    private readonly UserProfileService _service;

    public UserProfileServiceTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _storageMock = new Mock<IFileStorageService>();
        _storageMock.Setup(s => s.UploadImageAsync(It.IsAny<IFormFile>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync("avatars/test.jpg");
        _storageMock.Setup(s => s.GetPublicUrl(It.IsAny<string>()))
                    .Returns<string>(p => $"/uploads/{p}");

        _service = new UserProfileService(_userManagerMock.Object, _storageMock.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserExists_ReturnsProfile()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = "user-1", Email = "test@test.com",
            FirstName = "John", LastName = "Doe", Role = "Client"
        };
        _userManagerMock.Setup(m => m.FindByIdAsync("user-1")).ReturnsAsync(user);

        // Act
        var result = await _service.GetByIdAsync("user-1");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.FirstName.Should().Be("John");
        result.Value.Email.Should().Be("test@test.com");
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserNotFound_ReturnsFailure()
    {
        // Arrange
        _userManagerMock.Setup(m => m.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((ApplicationUser?)null);

        // Act
        var result = await _service.GetByIdAsync("missing-user");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task UpdateAsync_WithNameOnly_UpdatesSuccessfully()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = "user-1", Email = "test@test.com",
            FirstName = "John", LastName = "Doe", Role = "Client"
        };
        _userManagerMock.Setup(m => m.FindByIdAsync("user-1")).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        var dto = new UpdateUserProfileDto("Jane", "Smith", null, null);

        // Act
        var result = await _service.UpdateAsync("user-1", dto);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.FirstName.Should().Be("Jane");
        result.Value.LastName.Should().Be("Smith");
    }

    [Fact]
    public async Task UpdateAsync_WithNewPasswordButNoCurrentPassword_ReturnsFailure()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-1", FirstName = "John", LastName = "Doe" };
        _userManagerMock.Setup(m => m.FindByIdAsync("user-1")).ReturnsAsync(user);

        var dto = new UpdateUserProfileDto("John", "Doe", null, "NewPass123!");

        // Act
        var result = await _service.UpdateAsync("user-1", dto);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Current password");
    }

    [Fact]
    public async Task UpdateAsync_WithWrongCurrentPassword_ReturnsFailure()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-1", FirstName = "John", LastName = "Doe" };
        _userManagerMock.Setup(m => m.FindByIdAsync("user-1")).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.CheckPasswordAsync(user, "wrong-pass")).ReturnsAsync(false);

        var dto = new UpdateUserProfileDto("John", "Doe", "wrong-pass", "NewPass123!");

        // Act
        var result = await _service.UpdateAsync("user-1", dto);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("incorrect");
    }

    [Fact]
    public async Task UploadProfilePictureAsync_WhenUserExists_SetsProfilePictureUrl()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = "user-1", Email = "test@test.com",
            FirstName = "John", LastName = "Doe", Role = "Client"
        };
        _userManagerMock.Setup(m => m.FindByIdAsync("user-1")).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("avatar.jpg");
        fileMock.Setup(f => f.Length).Returns(1024);

        // Act
        var result = await _service.UploadProfilePictureAsync("user-1", fileMock.Object);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.ProfilePictureUrl.Should().NotBeNullOrEmpty();
        result.Value.ProfilePictureUrl.Should().Contain("avatars");
    }
}
