using HotelChain.Application.DTOs.Reservations;
using HotelChain.Application.Interfaces;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Enums;
using HotelChain.Domain.Exceptions;

namespace HotelChain.Application.Services;

public class ReservationService : IReservationService
{
    private readonly IReservationRepository _reservationRepo;
    private readonly IRoomRepository _roomRepo;

    public ReservationService(
        IReservationRepository reservationRepo,
        IRoomRepository roomRepo)
    {
        _reservationRepo = reservationRepo;
        _roomRepo = roomRepo;
    }

    public async Task<List<AvailableRoomResponse>> SearchAvailableRoomsAsync(
        int? hotelId,
        DateOnly checkIn,
        DateOnly checkOut,
        int guests,
        CancellationToken ct = default)
    {
        ValidateDates(checkIn, checkOut, allowPast: false);

        if (guests < 1)
            throw new BusinessRuleException("Guest count must be at least 1.");

        var nights = checkOut.DayNumber - checkIn.DayNumber;
        var rooms = await _reservationRepo.GetAvailableRoomsAsync(hotelId, checkIn, checkOut, guests, ct);

        return rooms.Select(r => new AvailableRoomResponse(
            r.Id,
            r.HotelId,
            r.Hotel.Name,
            r.Hotel.City,
            r.RoomTypeId,
            r.RoomType.Name,
            r.RoomType.MaxGuests,
            r.RoomNumber,
            r.Floor,
            r.RoomType.BasePricePerNight,
            nights,
            nights * r.RoomType.BasePricePerNight
        )).ToList();
    }

    public async Task<ReservationResponse> CreateReservationAsync(
        int userId,
        CreateReservationRequest request,
        CancellationToken ct = default)
    {
        ValidateDates(request.CheckInDate, request.CheckOutDate, allowPast: false);

        var room = await _roomRepo.GetByIdAsync(request.RoomId, ct)
            ?? throw new NotFoundException($"Room with id {request.RoomId} was not found.");

        if (!room.IsActive || room.IsDeleted)
            throw new BusinessRuleException("Selected room is not available for booking.");

        if (request.GuestCount > room.RoomType.MaxGuests)
            throw new BusinessRuleException(
                $"Guest count ({request.GuestCount}) exceeds room capacity ({room.RoomType.MaxGuests}).");

        if (await _reservationRepo.HasOverlappingReservationAsync(
                request.RoomId, request.CheckInDate, request.CheckOutDate, null, ct))
        {
            throw new ConflictException("Room is already reserved for the selected dates.");
        }

        var nights = request.CheckOutDate.DayNumber - request.CheckInDate.DayNumber;
        var reservation = new Reservation
        {
            UserId = userId,
            RoomId = room.Id,
            CheckInDate = request.CheckInDate,
            CheckOutDate = request.CheckOutDate,
            GuestCount = request.GuestCount,
            TotalPrice = nights * room.RoomType.BasePricePerNight,
            Status = ReservationStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _reservationRepo.AddAsync(reservation, ct);
        await _reservationRepo.SaveChangesAsync(ct);

        var created = await _reservationRepo.GetByIdWithDetailsAsync(reservation.Id, ct)
            ?? throw new NotFoundException($"Reservation with id {reservation.Id} was not found.");

        return Map(created);
    }

    public async Task<List<ReservationResponse>> GetMyReservationsAsync(int userId, CancellationToken ct = default)
    {
        var items = await _reservationRepo.GetByUserIdAsync(userId, ct);
        return items.Select(Map).ToList();
    }

    public async Task<List<ReservationResponse>> GetAllReservationsAsync(
        int? hotelId,
        ReservationStatus? status,
        CancellationToken ct = default)
    {
        var items = await _reservationRepo.GetAllAsync(hotelId, status, ct);
        return items.Select(Map).ToList();
    }

    public async Task<ReservationResponse> GetReservationByIdAsync(
        int id,
        int currentUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var reservation = await _reservationRepo.GetByIdWithDetailsAsync(id, ct)
            ?? throw new NotFoundException($"Reservation with id {id} was not found.");

        if (!isAdmin && reservation.UserId != currentUserId)
            throw new ForbiddenException("You do not have permission to view this reservation.");

        return Map(reservation);
    }

    public async Task<ReservationResponse> CancelReservationAsync(
        int id,
        int currentUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var reservation = await _reservationRepo.GetByIdWithDetailsAsync(id, ct)
            ?? throw new NotFoundException($"Reservation with id {id} was not found.");

        if (!isAdmin && reservation.UserId != currentUserId)
            throw new ForbiddenException("You do not have permission to cancel this reservation.");

        if (reservation.Status == ReservationStatus.Cancelled)
            throw new ConflictException("Reservation is already cancelled.");

        if (reservation.Status == ReservationStatus.Completed)
            throw new BusinessRuleException("Completed reservations cannot be cancelled.");

        if (!isAdmin && reservation.Status == ReservationStatus.CheckedIn)
            throw new BusinessRuleException("Checked-in reservations can only be cancelled by an administrator.");

        reservation.Status = ReservationStatus.Cancelled;
        await _reservationRepo.SaveChangesAsync(ct);

        return Map(reservation);
    }

    public async Task<ReservationResponse> UpdateReservationStatusAsync(
        int id,
        ReservationStatus newStatus,
        CancellationToken ct = default)
    {
        var reservation = await _reservationRepo.GetByIdWithDetailsAsync(id, ct)
            ?? throw new NotFoundException($"Reservation with id {id} was not found.");

        if (reservation.Status == ReservationStatus.Cancelled && newStatus != ReservationStatus.Cancelled)
            throw new BusinessRuleException("Cancelled reservations cannot be reactivated.");

        if (reservation.Status == ReservationStatus.Completed && newStatus != ReservationStatus.Completed)
            throw new BusinessRuleException("Completed reservations cannot change status.");

        reservation.Status = newStatus;
        await _reservationRepo.SaveChangesAsync(ct);

        return Map(reservation);
    }

    private static void ValidateDates(DateOnly checkIn, DateOnly checkOut, bool allowPast)
    {
        if (checkOut <= checkIn)
            throw new BusinessRuleException("Check-out date must be after check-in date.");

        if (!allowPast && checkIn < DateOnly.FromDateTime(DateTime.UtcNow))
            throw new BusinessRuleException("Check-in date cannot be in the past.");
    }

    private static ReservationResponse Map(Reservation r) => new(
        r.Id,
        r.UserId,
        r.User.FullName,
        r.RoomId,
        r.Room.RoomNumber,
        r.Room.HotelId,
        r.Room.Hotel.Name,
        r.Room.RoomType.Name,
        r.CheckInDate,
        r.CheckOutDate,
        r.CheckOutDate.DayNumber - r.CheckInDate.DayNumber,
        r.GuestCount,
        r.TotalPrice,
        r.Status,
        r.CreatedAt
    );
}
