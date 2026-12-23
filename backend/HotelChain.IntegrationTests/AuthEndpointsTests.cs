using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HotelChain.Application.DTOs.Auth;

namespace HotelChain.IntegrationTests;

public class AuthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_Login_And_GetMe_ReturnsExpectedResponses()
    {
        var registerReq = new RegisterRequest("maria_k", "maria@example.gr", "StrongPass1!", "Maria K.");

        var registerRes = await _client.PostAsJsonAsync("/api/auth/register", registerReq);
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        var authBody = await registerRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authBody);
        Assert.False(string.IsNullOrWhiteSpace(authBody.Token));

        // Duplicate registration returns 409 Conflict
        var duplicateRes = await _client.PostAsJsonAsync("/api/auth/register", registerReq);
        Assert.Equal(HttpStatusCode.Conflict, duplicateRes.StatusCode);

        // Login with seeded admin succeeds
        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin@hotelchain.gr", "Admin123!"));
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        // Unauthenticated /me returns 401
        var unauthMe = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthMe.StatusCode);

        // Authenticated /me returns profile
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authBody.Token);
        var meRes = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
    }
}
