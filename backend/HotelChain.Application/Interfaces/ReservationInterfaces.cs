using HotelChain.Application.DTOs.Reservations;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Enums;

namespace HotelChain.Application.Interfaces;

public interface IReservationRepository
{
    Task<List<Room>> GetAvailableRoomsAsync(
        int? hotelId,
        DateOnly checkIn,
        DateOnly checkOut,
        int guests,
        CancellationToken ct = default);

    Task<bool> HasOverlappingReservationAsync(
        int roomId,
        DateOnly checkIn,
        DateOnly checkOut,
        int? excludeReservationId = null,
        CancellationToken ct = default);

    Task<Reservation?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);
    Task<List<Reservation>> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task<List<Reservation>> GetAllAsync(int? hotelId, ReservationStatus? status, CancellationToken ct = default);
    Task AddAsync(Reservation reservation, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IReservationService
{
    Task<List<AvailableRoomResponse>> SearchAvailableRoomsAsync(
        int? hotelId,
        DateOnly checkIn,
        DateOnly checkOut,
        int guests,
        CancellationToken ct = default);

    Task<ReservationResponse> CreateReservationAsync(
        int userId,
        CreateReservationRequest request,
        CancellationToken ct = default);

    Task<List<ReservationResponse>> GetMyReservationsAsync(int userId, CancellationToken ct = default);

    Task<List<ReservationResponse>> GetAllReservationsAsync(
        int? hotelId,
        ReservationStatus? status,
        CancellationToken ct = default);

    Task<ReservationResponse> GetReservationByIdAsync(
        int id,
        int currentUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ReservationResponse> CancelReservationAsync(
        int id,
        int currentUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ReservationResponse> UpdateReservationStatusAsync(
        int id,
        ReservationStatus newStatus,
        CancellationToken ct = default);
}
