using System.ComponentModel.DataAnnotations;
using HotelChain.Domain.Enums;

namespace HotelChain.Application.DTOs.Reservations;

public record AvailableRoomResponse(
    int RoomId,
    int HotelId,
    string HotelName,
    string City,
    int RoomTypeId,
    string RoomTypeName,
    int MaxGuests,
    string RoomNumber,
    int Floor,
    decimal BasePricePerNight,
    int Nights,
    decimal EstimatedTotalPrice
);

public record ReservationResponse(
    int Id,
    int UserId,
    string UserFullName,
    int RoomId,
    string RoomNumber,
    int HotelId,
    string HotelName,
    string RoomTypeName,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Nights,
    int GuestCount,
    decimal TotalPrice,
    ReservationStatus Status,
    DateTime CreatedAt
);

public record CreateReservationRequest(
    [Range(1, int.MaxValue)] int RoomId,
    [Required] DateOnly CheckInDate,
    [Required] DateOnly CheckOutDate,
    [Range(1, 20)] int GuestCount
);

public record UpdateReservationStatusRequest(
    [Required] ReservationStatus Status
);
