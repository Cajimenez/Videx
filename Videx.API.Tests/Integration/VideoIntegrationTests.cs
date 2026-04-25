using FluentAssertions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Videx.Application.DTOs.Auth;
using Videx.Application.DTOs.Business;
using Videx.Application.DTOs.Video;
using Videx.Domain.Common;

namespace Videx.API.Tests.Integration;

/// <summary>
/// Integration tests for the Video endpoints.
/// Tests filtering, authorization, and business scoping.
/// </summary>
public class VideoIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public VideoIntegrationTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<(string token, Guid businessId)> SetupOwnerWithBusinessAsync()
    {
        var email = $"videowner_{Guid.NewGuid():N}@test.com";
        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Vid",
            lastName = "Owner",
            email,
            password = "Video@1234",
            confirmPassword = "Video@1234",
            role = "BusinessOwner"
        });
        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponseDto>();
        var token = auth!.Token;

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var bizResp = await _client.PostAsJsonAsync("/api/v1/business", new
        {
            name = $"Video Biz {Guid.NewGuid():N}",
            description = "Video test business",
            category = "Retail Store",
            website = (string?)null,
            phone = (string?)null,
            email = (string?)null
        });
        var biz = await bizResp.Content.ReadFromJsonAsync<BusinessDto>();

        return (token, biz!.Id);
    }

    [Fact]
    public async Task GetVideos_Unauthenticated_Returns200WithEmptyList()
    {
        // Act
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync("/api/v1/video");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedResult<VideoDto>>();
        body.Should().NotBeNull();
        body!.Items.Should().NotBeNull();
    }

    [Fact]
    public async Task GetVideos_WithPaginationParams_Returns200()
    {
        // Act
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync("/api/v1/video?pageNumber=1&pageSize=5");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedResult<VideoDto>>();
        body!.PageSize.Should().Be(5);
        body.PageNumber.Should().Be(1);
    }

    [Fact]
    public async Task GetVideoById_WhenNotFound_Returns404()
    {
        // Act
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync($"/api/v1/video/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UploadVideo_Unauthenticated_Returns401()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = null;
        var form = new MultipartFormDataContent();
        form.Add(new StringContent("Test Video"), "title");
        form.Add(new StringContent(Guid.NewGuid().ToString()), "businessId");
        form.Add(new StringContent(DateTime.UtcNow.ToString("o")), "recordedAt");
        var fakeVideo = new ByteArrayContent(new byte[] { 0, 1, 2 });
        fakeVideo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("video/mp4");
        form.Add(fakeVideo, "file", "test.mp4");

        // Act
        var response = await _client.PostAsync("/api/v1/video/upload", form);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UploadVideo_AsClient_Returns403()
    {
        // Arrange — register as client
        var email = $"vidclient_{Guid.NewGuid():N}@test.com";
        var regResp = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            firstName = "Client",
            lastName = "User",
            email,
            password = "Client@1234",
            confirmPassword = "Client@1234",
            role = "Client"
        });
        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponseDto>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var form = new MultipartFormDataContent();
        form.Add(new StringContent("Test Video"), "title");
        form.Add(new StringContent(Guid.NewGuid().ToString()), "businessId");
        form.Add(new StringContent(DateTime.UtcNow.ToString("o")), "recordedAt");
        var fakeVideo = new ByteArrayContent(new byte[] { 0, 1, 2 });
        fakeVideo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("video/mp4");
        form.Add(fakeVideo, "file", "test.mp4");

        // Act
        var response = await _client.PostAsync("/api/v1/video/upload", form);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetVideosByBusiness_WithValidBusinessId_Returns200()
    {
        // Arrange
        var (token, businessId) = await SetupOwnerWithBusinessAsync();

        // Act (no auth needed to browse)
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync($"/api/v1/video/business/{businessId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<IEnumerable<VideoDto>>();
        body.Should().NotBeNull();
    }

    [Fact]
    public async Task GetVideos_FilterByNonExistentBusiness_ReturnsEmptyList()
    {
        // Act
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync($"/api/v1/video?businessId={Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedResult<VideoDto>>();
        body!.Items.Should().BeEmpty();
        body.TotalCount.Should().Be(0);
    }
}
