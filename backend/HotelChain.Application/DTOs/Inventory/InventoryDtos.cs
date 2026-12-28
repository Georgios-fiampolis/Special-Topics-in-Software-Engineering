using System.ComponentModel.DataAnnotations;

namespace HotelChain.Application.DTOs.Inventory;

// ---------- Hotels ----------
public record HotelResponse(
    int Id,
    string Name,
    string City,
    string Address,
    int StarRating,
    string Phone,
    int ActiveRoomCount
);

public record CreateHotelRequest(
    [Required, MaxLength(150)] string Name,
    [Required, MaxLength(100)] string City,
    [Required, MaxLength(250)] string Address,
    [Range(1, 5)] int StarRating,
    [Required, MaxLength(30)] string Phone
);

public record UpdateHotelRequest(
    [Required, MaxLength(150)] string Name,
    [Required, MaxLength(100)] string City,
    [Required, MaxLength(250)] string Address,
    [Range(1, 5)] int StarRating,
    [Required, MaxLength(30)] string Phone
);

// ---------- Room Types ----------
public record RoomTypeResponse(
    int Id,
    string Name,
    string Description,
    int MaxGuests,
    decimal BasePricePerNight
);

public record CreateRoomTypeRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string Description,
    [Range(1, 20)] int MaxGuests,
    [Range(0.01, 100000)] decimal BasePricePerNight
);

public record UpdateRoomTypeRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string Description,
    [Range(1, 20)] int MaxGuests,
    [Range(0.01, 100000)] decimal BasePricePerNight
);

// ---------- Rooms ----------
public record RoomResponse(
    int Id,
    int HotelId,
    string HotelName,
    int RoomTypeId,
    string RoomTypeName,
    decimal BasePricePerNight,
    int MaxGuests,
    string RoomNumber,
    int Floor,
    bool IsActive
);

public record CreateRoomRequest(
    [Range(1, int.MaxValue)] int HotelId,
    [Range(1, int.MaxValue)] int RoomTypeId,
    [Required, MaxLength(20)] string RoomNumber,
    [Range(0, 200)] int Floor,
    bool IsActive = true
);

public record UpdateRoomRequest(
    [Range(1, int.MaxValue)] int RoomTypeId,
    [Required, MaxLength(20)] string RoomNumber,
    [Range(0, 200)] int Floor,
    bool IsActive
);
