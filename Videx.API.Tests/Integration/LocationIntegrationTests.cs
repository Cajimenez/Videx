using FluentAssertions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Videx.Application.DTOs.Auth;
using Videx.Application.DTOs.Business;
using Videx.Application.DTOs.Location;

namespace Videx.API.Tests.Integration;

/// <summary>
/// Integration tests for the StoreLocation endpoints.
/// Tests CRUD operations and authorization.
/// </summary>
public class LocationIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public LocationIntegrationTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<(string token, Guid businessId)> SetupOwnerWithBusinessAsync()
    {
        var email = $"locowner_{Guid.NewGuid():N}@test.com";
        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Loc",
            lastName = "Owner",
            email,
            password = "Loc@12345",
            confirmPassword = "Loc@12345",
            role = "BusinessOwner"
        });
        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponseDto>();
        var token = auth!.Token;

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var bizResp = await _client.PostAsJsonAsync("/api/v1/business", new
        {
            name = $"Loc Biz {Guid.NewGuid():N}",
            description = "Location test biz",
            category = "Supermarket",
            website = (string?)null,
            phone = (string?)null,
            email = (string?)null
        });
        var biz = await bizResp.Content.ReadFromJsonAsync<BusinessDto>();
        return (token, biz!.Id);
    }

    [Fact]
    public async Task GetLocations_Unauthenticated_Returns200()
    {
        // Arrange
        var (_, businessId) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await _client.GetAsync($"/api/v1/businesses/{businessId}/locations");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<IEnumerable<StoreLocationDto>>();
        body.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateLocation_AsOwner_Returns201()
    {
        // Arrange
        var (token, businessId) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new
        {
            name = "Main Branch",
            address = "123 Main Street",
            city = "San Jose",
            state = "CA",
            country = "USA",
            postalCode = "95101",
            latitude = (double?)null,
            longitude = (double?)null
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/v1/businesses/{businessId}/locations", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<StoreLocationDto>();
        body.Should().NotBeNull();
        body!.Name.Should().Be("Main Branch");
        body.City.Should().Be("San Jose");
        body.BusinessId.Should().Be(businessId);
    }

    [Fact]
    public async Task CreateLocation_Unauthenticated_Returns401()
    {
        // Arrange
        var (_, businessId) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = null;

        var dto = new { name = "Branch", address = "456 St", city = "LA", state = "CA", country = "USA", postalCode = (string?)null, latitude = (double?)null, longitude = (double?)null };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/v1/businesses/{businessId}/locations", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateLocation_ThenGetLocations_ListIncludesNew()
    {
        // Arrange
        var (token, businessId) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var locationName = $"Branch {Guid.NewGuid():N}";
        await _client.PostAsJsonAsync($"/api/v1/businesses/{businessId}/locations", new
        {
            name = locationName,
            address = "789 Ave",
            city = "Miami",
            state = "FL",
            country = "USA",
            postalCode = (string?)null,
            latitude = (double?)null,
            longitude = (double?)null
        });

        // Act
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync($"/api/v1/businesses/{businessId}/locations");
        var body = await response.Content.ReadFromJsonAsync<IEnumerable<StoreLocationDto>>();

        // Assert
        body.Should().Contain(l => l.Name == locationName);
    }

    [Fact]
    public async Task DeleteLocation_AsOwner_Returns204()
    {
        // Arrange
        var (token, businessId) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createResp = await _client.PostAsJsonAsync($"/api/v1/businesses/{businessId}/locations", new
        {
            name = "To Delete",
            address = "Del Ave",
            city = "NYC",
            state = "NY",
            country = "USA",
            postalCode = (string?)null,
            latitude = (double?)null,
            longitude = (double?)null
        });
        var created = await createResp.Content.ReadFromJsonAsync<StoreLocationDto>();

        // Act
        var deleteResp = await _client.DeleteAsync($"/api/v1/businesses/{businessId}/locations/{created!.Id}");

        // Assert
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
