using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HotelChain.Application.DTOs.Auth;
using HotelChain.Application.DTOs.Reservations;
using HotelChain.Domain.Enums;

namespace HotelChain.IntegrationTests;

public class ReservationEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ReservationEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> LoginAsAdminAsync()
    {
        var res = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("admin@hotelchain.gr", "Admin123!"));
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<AuthResponse>();
        return body!.Token;
    }

    private async Task<string> RegisterCustomerAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var res = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest($"guest_{suffix}", $"guest_{suffix}@example.gr", "StrongPass1!", "Test Guest"));
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<AuthResponse>();
        return body!.Token;
    }

    [Fact]
    public async Task Reservations_Availability_Overlap_Ownership_Status_And_Cancel_WorkEndToEnd()
    {
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));
        var checkOut = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(13));
        var checkInStr = checkIn.ToString("yyyy-MM-dd");
        var checkOutStr = checkOut.ToString("yyyy-MM-dd");

        // 1. Public availability search returns available rooms
        var available = await _client.GetFromJsonAsync<List<AvailableRoomResponse>>(
            $"/api/reservations/availability?checkIn={checkInStr}&checkOut={checkOutStr}&guests=1");
        Assert.NotNull(available);
        Assert.NotEmpty(available);
        var targetRoom = available.First();

        // 2. Customer 1 creates a reservation
        var customer1Token = await RegisterCustomerAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customer1Token);

        var createRes = await _client.PostAsJsonAsync(
            "/api/reservations",
            new CreateReservationRequest(targetRoom.RoomId, checkIn, checkOut, 1));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<ReservationResponse>();
        Assert.NotNull(created);
        Assert.Equal(ReservationStatus.Pending, created.Status);
        Assert.Equal(3, created.Nights);

        // 3. Overlapping reservation for the same room returns 409 Conflict
        var overlapRes = await _client.PostAsJsonAsync(
            "/api/reservations",
            new CreateReservationRequest(targetRoom.RoomId, checkIn.AddDays(1), checkOut.AddDays(1), 1));
        Assert.Equal(HttpStatusCode.Conflict, overlapRes.StatusCode);

        // 4. Customer 1 sees booking in /my
        var myBookings = await _client.GetFromJsonAsync<List<ReservationResponse>>("/api/reservations/my");
        Assert.NotNull(myBookings);
        Assert.Contains(myBookings, r => r.Id == created.Id);

        // 5. Customer 2 receives 403 Forbidden trying to view or cancel Customer 1's booking
        var customer2Token = await RegisterCustomerAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customer2Token);

        var forbiddenGet = await _client.GetAsync($"/api/reservations/{created.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenGet.StatusCode);

        var forbiddenCancel = await _client.PostAsync($"/api/reservations/{created.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCancel.StatusCode);

        // 6. Admin confirms the reservation via PATCH /status
        var adminToken = await LoginAsAdminAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var patchRes = await _client.PatchAsJsonAsync(
            $"/api/reservations/{created.Id}/status",
            new UpdateReservationStatusRequest(ReservationStatus.Confirmed));
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);
        var confirmed = await patchRes.Content.ReadFromJsonAsync<ReservationResponse>();
        Assert.Equal(ReservationStatus.Confirmed, confirmed!.Status);

        // 7. Customer 1 cancels the reservation and room becomes available again
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customer1Token);
        var cancelRes = await _client.PostAsync($"/api/reservations/{created.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);
        var cancelled = await cancelRes.Content.ReadFromJsonAsync<ReservationResponse>();
        Assert.Equal(ReservationStatus.Cancelled, cancelled!.Status);

        var availableAgain = await _client.GetFromJsonAsync<List<AvailableRoomResponse>>(
            $"/api/reservations/availability?checkIn={checkInStr}&checkOut={checkOutStr}&guests=1");
        Assert.NotNull(availableAgain);
        Assert.Contains(availableAgain, r => r.RoomId == targetRoom.RoomId);
    }
}
