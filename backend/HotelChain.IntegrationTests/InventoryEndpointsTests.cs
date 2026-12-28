using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HotelChain.Application.DTOs.Auth;
using HotelChain.Application.DTOs.Inventory;

namespace HotelChain.IntegrationTests;

public class InventoryEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public InventoryEndpointsTests(CustomWebApplicationFactory factory)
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
            new RegisterRequest($"cust_{suffix}", $"cust_{suffix}@example.gr", "StrongPass1!", "Test Customer"));
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<AuthResponse>();
        return body!.Token;
    }

    [Fact]
    public async Task Inventory_FullCrud_Filtering_Rbac_And_SoftDelete_WorkAsExpected()
    {
        // 1. Public GET works without authentication
        var initialHotels = await _client.GetFromJsonAsync<List<HotelResponse>>("/api/hotels");
        Assert.NotNull(initialHotels);
        Assert.NotEmpty(initialHotels);

        // 2. Customer receives 403 Forbidden on Admin write endpoints
        var customerToken = await RegisterCustomerAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var forbiddenRes = await _client.PostAsJsonAsync(
            "/api/hotels",
            new CreateHotelRequest("Blocked Hotel", "Athens", "Test St 1", 4, "2100000000"));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        // 3. Admin creates a Hotel, RoomType, and Room
        var adminToken = await LoginAsAdminAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var createHotelRes = await _client.PostAsJsonAsync(
            "/api/hotels",
            new CreateHotelRequest("Test Palace", "Chania", "Harbor Rd 10", 5, "2821000000"));
        Assert.Equal(HttpStatusCode.Created, createHotelRes.StatusCode);
        var hotel = await createHotelRes.Content.ReadFromJsonAsync<HotelResponse>();
        Assert.NotNull(hotel);

        // Filter by city and minStars returns the created hotel
        var filtered = await _client.GetFromJsonAsync<List<HotelResponse>>("/api/hotels?city=Chania&minStars=5");
        Assert.NotNull(filtered);
        Assert.Contains(filtered, h => h.Id == hotel.Id);

        // Invalid minStars returns 400 Bad Request
        var badFilterRes = await _client.GetAsync("/api/hotels?minStars=9");
        Assert.Equal(HttpStatusCode.BadRequest, badFilterRes.StatusCode);

        // Create RoomType + duplicate check (409)
        var uniqueTypeName = $"Suite-{Guid.NewGuid().ToString("N")[..6]}";
        var createTypeRes = await _client.PostAsJsonAsync(
            "/api/roomtypes",
            new CreateRoomTypeRequest(uniqueTypeName, "Luxury suite", 3, 250m));
        Assert.Equal(HttpStatusCode.Created, createTypeRes.StatusCode);
        var roomType = await createTypeRes.Content.ReadFromJsonAsync<RoomTypeResponse>();
        Assert.NotNull(roomType);

        var dupTypeRes = await _client.PostAsJsonAsync(
            "/api/roomtypes",
            new CreateRoomTypeRequest(uniqueTypeName, "Duplicate", 2, 100m));
        Assert.Equal(HttpStatusCode.Conflict, dupTypeRes.StatusCode);

        // Create Room + duplicate room number in same hotel (409)
        var createRoomRes = await _client.PostAsJsonAsync(
            "/api/rooms",
            new CreateRoomRequest(hotel.Id, roomType.Id, "501", 5, true));
        Assert.Equal(HttpStatusCode.Created, createRoomRes.StatusCode);
        var room = await createRoomRes.Content.ReadFromJsonAsync<RoomResponse>();
        Assert.NotNull(room);

        var dupRoomRes = await _client.PostAsJsonAsync(
            "/api/rooms",
            new CreateRoomRequest(hotel.Id, roomType.Id, "501", 5, true));
        Assert.Equal(HttpStatusCode.Conflict, dupRoomRes.StatusCode);

        // Deleting RoomType while room is assigned returns 409 Conflict
        var typeInUseRes = await _client.DeleteAsync($"/api/roomtypes/{roomType.Id}");
        Assert.Equal(HttpStatusCode.Conflict, typeInUseRes.StatusCode);

        // 4. Soft-delete Hotel hides Hotel and its Rooms from public GET
        var deleteHotelRes = await _client.DeleteAsync($"/api/hotels/{hotel.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteHotelRes.StatusCode);

        var getDeletedHotel = await _client.GetAsync($"/api/hotels/{hotel.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeletedHotel.StatusCode);

        var getDeletedRoom = await _client.GetAsync($"/api/rooms/{room.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeletedRoom.StatusCode);

        // RoomType referenced by a soft-deleted room still returns 409 Conflict (FK Restrict)
        var deleteTypeRes = await _client.DeleteAsync($"/api/roomtypes/{roomType.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteTypeRes.StatusCode);

        // Deleting an unused RoomType returns 204 NoContent
        var unusedRes = await _client.PostAsJsonAsync(
            "/api/roomtypes",
            new CreateRoomTypeRequest($"Unused-{Guid.NewGuid().ToString("N")[..6]}", "Temp", 1, 50m));
        Assert.Equal(HttpStatusCode.Created, unusedRes.StatusCode);
        var unused = await unusedRes.Content.ReadFromJsonAsync<RoomTypeResponse>();
        var deleteUnusedRes = await _client.DeleteAsync($"/api/roomtypes/{unused!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteUnusedRes.StatusCode);
    }
}


