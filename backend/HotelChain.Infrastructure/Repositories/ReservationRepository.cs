using HotelChain.Application.Interfaces;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Enums;
using HotelChain.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelChain.Infrastructure.Repositories;

public class ReservationRepository : IReservationRepository
{
    private readonly AppDbContext _db;

    public ReservationRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Room>> GetAvailableRoomsAsync(
        int? hotelId,
        DateOnly checkIn,
        DateOnly checkOut,
        int guests,
        CancellationToken ct = default)
    {
        IQueryable<Room> query = _db.Rooms
            .Include(r => r.Hotel)
            .Include(r => r.RoomType)
            .AsNoTracking()
            .Where(r => r.IsActive && r.RoomType.MaxGuests >= guests);

        if (hotelId.HasValue)
            query = query.Where(r => r.HotelId == hotelId.Value);

        query = query.Where(r => !r.Reservations.Any(res =>
            (res.Status == ReservationStatus.Pending ||
             res.Status == ReservationStatus.Confirmed ||
             res.Status == ReservationStatus.CheckedIn) &&
            res.CheckInDate < checkOut &&
            res.CheckOutDate > checkIn));

        return await query
            .OrderBy(r => r.Hotel.Name)
            .ThenBy(r => r.RoomType.BasePricePerNight)
            .ThenBy(r => r.RoomNumber)
            .ToListAsync(ct);
    }

    public Task<bool> HasOverlappingReservationAsync(
        int roomId,
        DateOnly checkIn,
        DateOnly checkOut,
        int? excludeReservationId = null,
        CancellationToken ct = default)
        => _db.Reservations.AnyAsync(
            res => res.RoomId == roomId &&
                   (!excludeReservationId.HasValue || res.Id != excludeReservationId.Value) &&
                   (res.Status == ReservationStatus.Pending ||
                    res.Status == ReservationStatus.Confirmed ||
                    res.Status == ReservationStatus.CheckedIn) &&
                   res.CheckInDate < checkOut &&
                   res.CheckOutDate > checkIn,
            ct);

    public Task<Reservation?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default)
        => _db.Reservations
            .Include(r => r.User)
            .Include(r => r.Room)
                .ThenInclude(room => room.Hotel)
            .Include(r => r.Room)
                .ThenInclude(room => room.RoomType)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<List<Reservation>> GetByUserIdAsync(int userId, CancellationToken ct = default)
        => _db.Reservations
            .Include(r => r.User)
            .Include(r => r.Room)
                .ThenInclude(room => room.Hotel)
            .Include(r => r.Room)
                .ThenInclude(room => room.RoomType)
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task<List<Reservation>> GetAllAsync(
        int? hotelId,
        ReservationStatus? status,
        CancellationToken ct = default)
    {
        IQueryable<Reservation> query = _db.Reservations
            .Include(r => r.User)
            .Include(r => r.Room)
                .ThenInclude(room => room.Hotel)
            .Include(r => r.Room)
                .ThenInclude(room => room.RoomType)
            .AsNoTracking();

        if (hotelId.HasValue)
            query = query.Where(r => r.Room.HotelId == hotelId.Value);

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        return await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task AddAsync(Reservation reservation, CancellationToken ct = default)
        => await _db.Reservations.AddAsync(reservation, ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
