using FluentAssertions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Videx.Application.DTOs.Auth;
using Videx.Application.DTOs.Business;
using Videx.Application.DTOs.Subscription;

namespace Videx.API.Tests.Integration;

/// <summary>
/// Integration tests for Subscription endpoints.
/// </summary>
public class SubscriptionIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public SubscriptionIntegrationTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<(string token, Guid businessId)> SetupOwnerWithBusinessAsync()
    {
        var email = $"subowner_{Guid.NewGuid():N}@test.com";
        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Sub",
            lastName = "Owner",
            email,
            password = "Sub@12345",
            confirmPassword = "Sub@12345",
            role = "BusinessOwner"
        });
        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponseDto>();
        var token = auth!.Token;

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var bizResp = await _client.PostAsJsonAsync("/api/v1/business", new
        {
            name = $"Sub Biz {Guid.NewGuid():N}",
            description = "Subscription test biz",
            category = "Restaurant",
            website = (string?)null,
            phone = (string?)null,
            email = (string?)null
        });
        var biz = await bizResp.Content.ReadFromJsonAsync<BusinessDto>();
        return (token, biz!.Id);
    }

    [Fact]
    public async Task GetMySubscriptions_Unauthenticated_Returns401()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await _client.GetAsync("/api/v1/subscription/my");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMySubscriptions_Authenticated_Returns200()
    {
        // Arrange
        var (token, _) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/v1/subscription/my");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<IEnumerable<SubscriptionDto>>();
        body.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateSubscription_AsOwner_Returns201()
    {
        // Arrange
        var (token, businessId) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new
        {
            businessId,
            paymentMethod = "PayPal",
            paymentToken = (string?)null
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/subscription", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<SubscriptionDto>();
        body.Should().NotBeNull();
        body!.Amount.Should().Be(40.00m);
        body.PlanName.Should().Be("Monthly");
        body.Status.Should().Be(0); // Active
    }

    [Fact]
    public async Task CreateSubscription_ThenCancel_Returns204()
    {
        // Arrange
        var (token, businessId) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createResp = await _client.PostAsJsonAsync("/api/v1/subscription", new
        {
            businessId,
            paymentMethod = "CreditCard",
            paymentToken = (string?)null
        });
        var sub = await createResp.Content.ReadFromJsonAsync<SubscriptionDto>();

        // Act
        var cancelResp = await _client.PostAsync($"/api/v1/subscription/{sub!.Id}/cancel", null);

        // Assert
        cancelResp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task CreateSubscription_Twice_Returns400()
    {
        // Arrange
        var (token, businessId) = await SetupOwnerWithBusinessAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new { businessId, paymentMethod = "PayPal", paymentToken = (string?)null };
        await _client.PostAsJsonAsync("/api/v1/subscription", dto);

        // Act — second subscription for same business
        var response = await _client.PostAsJsonAsync("/api/v1/subscription", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
