using FluentAssertions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Videx.Application.DTOs.Auth;
using Videx.Application.DTOs.Business;
using Videx.Domain.Common;

namespace Videx.API.Tests.Integration;

/// <summary>
/// Integration tests for the Business endpoints.
/// Tests authenticated and unauthenticated access, ownership enforcement, and CRUD operations.
/// </summary>
public class BusinessIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public BusinessIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // Helper: register a business owner and return JWT token
    private async Task<string> RegisterAndGetTokenAsync(string role = "BusinessOwner")
    {
        var email = $"owner_{Guid.NewGuid():N}@test.com";
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Owner",
            lastName = "Test",
            email,
            password = "Owner@1234",
            confirmPassword = "Owner@1234",
            role
        });
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        return auth!.Token;
    }

    [Fact]
    public async Task GetAllBusinesses_Unauthenticated_Returns200()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/business");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedResult<BusinessDto>>();
        body.Should().NotBeNull();
        body!.Items.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateBusiness_AsBusinessOwner_Returns201()
    {
        // Arrange
        var token = await RegisterAndGetTokenAsync("BusinessOwner");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new
        {
            name = $"Test Restaurant {Guid.NewGuid():N}",
            description = "A great test restaurant",
            category = "Restaurant",
            website = (string?)null,
            phone = "+1234567890",
            email = (string?)null
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/business", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<BusinessDto>();
        body.Should().NotBeNull();
        body!.Name.Should().Be(dto.name);
        body.Category.Should().Be("Restaurant");
    }

    [Fact]
    public async Task CreateBusiness_Unauthenticated_Returns401()
    {
        // Arrange — no auth header
        _client.DefaultRequestHeaders.Authorization = null;
        var dto = new { name = "Anon Business", description = "Test", category = "Restaurant" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/business", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateBusiness_AsClient_Returns403()
    {
        // Arrange
        var clientToken = await RegisterAndGetTokenAsync("Client");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", clientToken);

        var dto = new { name = "Client Business", description = "Test", category = "Restaurant" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/business", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetMyBusiness_AfterCreating_ReturnsCorrectBusiness()
    {
        // Arrange
        var token = await RegisterAndGetTokenAsync("BusinessOwner");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new
        {
            name = $"My Unique Biz {Guid.NewGuid():N}",
            description = "My business",
            category = "Hotel",
            website = (string?)null,
            phone = (string?)null,
            email = (string?)null
        };
        await _client.PostAsJsonAsync("/api/v1/business", dto);

        // Act
        var response = await _client.GetAsync("/api/v1/business/my");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<BusinessDto>();
        body!.Name.Should().Be(dto.name);
    }

    [Fact]
    public async Task GetBusinessById_WhenExists_Returns200()
    {
        // Arrange — create a business
        var token = await RegisterAndGetTokenAsync("BusinessOwner");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createDto = new
        {
            name = $"FindMe {Guid.NewGuid():N}",
            description = "Findable",
            category = "Gym",
            website = (string?)null,
            phone = (string?)null,
            email = (string?)null
        };
        var createResp = await _client.PostAsJsonAsync("/api/v1/business", createDto);
        var created = await createResp.Content.ReadFromJsonAsync<BusinessDto>();

        // Act — get by id (no auth needed)
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync($"/api/v1/business/{created!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<BusinessDto>();
        body!.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetBusinessById_WhenNotFound_Returns404()
    {
        // Act
        var response = await _client.GetAsync($"/api/v1/business/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateBusiness_Twice_Returns400()
    {
        // Arrange — owner creates once
        var token = await RegisterAndGetTokenAsync("BusinessOwner");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new
        {
            name = "First Business",
            description = "First",
            category = "Restaurant",
            website = (string?)null,
            phone = (string?)null,
            email = (string?)null
        };
        await _client.PostAsJsonAsync("/api/v1/business", dto);

        // Act — try to create again
        var response = await _client.PostAsJsonAsync("/api/v1/business",
            new { name = "Second Business", description = "Second", category = "Hotel", website = (string?)null, phone = (string?)null, email = (string?)null });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
