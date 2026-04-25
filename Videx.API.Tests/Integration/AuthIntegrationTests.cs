using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using Videx.Application.DTOs.Auth;

namespace Videx.API.Tests.Integration;

/// <summary>
/// Integration tests for the Auth endpoints using an in-memory database.
/// These tests exercise the full HTTP pipeline: routing, validation, services, and responses.
/// </summary>
public class AuthIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthIntegrationTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_WithValidData_Returns200AndToken()
    {
        // Arrange
        var dto = new
        {
            firstName = "Jane",
            lastName = "Smith",
            email = $"jane_{Guid.NewGuid():N}@test.com",
            password = "Test@1234",
            confirmPassword = "Test@1234",
            role = "Client"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        body.Should().NotBeNull();
        body!.Token.Should().NotBeNullOrEmpty();
        body.Email.Should().Be(dto.email);
        body.Role.Should().Be("Client");
    }

    [Fact]
    public async Task Register_AsBusinessOwner_Returns200WithCorrectRole()
    {
        // Arrange
        var dto = new
        {
            firstName = "Bob",
            lastName = "Owner",
            email = $"bob_{Guid.NewGuid():N}@test.com",
            password = "Owner@1234",
            confirmPassword = "Owner@1234",
            role = "BusinessOwner"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        body!.Role.Should().Be("BusinessOwner");
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns400()
    {
        // Arrange — register once
        var email = $"dup_{Guid.NewGuid():N}@test.com";
        var dto = new
        {
            firstName = "Alice",
            lastName = "Test",
            email,
            password = "Test@1234",
            confirmPassword = "Test@1234",
            role = "Client"
        };
        await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Act — register again with same email
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithMismatchedPasswords_Returns400()
    {
        // Arrange
        var dto = new
        {
            firstName = "Test",
            lastName = "User",
            email = $"mismatch_{Guid.NewGuid():N}@test.com",
            password = "Test@1234",
            confirmPassword = "Different@5678",
            role = "Client"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithInvalidRole_Returns400()
    {
        // Arrange
        var dto = new
        {
            firstName = "Test",
            lastName = "User",
            email = $"badrole_{Guid.NewGuid():N}@test.com",
            password = "Test@1234",
            confirmPassword = "Test@1234",
            role = "SuperAdmin"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_AfterRegister_Returns200AndToken()
    {
        // Arrange — register first
        var email = $"login_{Guid.NewGuid():N}@test.com";
        var password = "Login@1234";
        await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Login",
            lastName = "User",
            email,
            password,
            confirmPassword = password,
            role = "Client"
        });

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        body!.Token.Should().NotBeNullOrEmpty();
        body.Email.Should().Be(email);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        // Arrange — register first
        var email = $"badpass_{Guid.NewGuid():N}@test.com";
        await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Test",
            lastName = "User",
            email,
            password = "Correct@1234",
            confirmPassword = "Correct@1234",
            role = "Client"
        });

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login",
            new { email, password = "Wrong@5678" });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithNonExistentEmail_Returns401()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login",
            new { email = "nobody@nowhere.com", password = "Test@1234" });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
