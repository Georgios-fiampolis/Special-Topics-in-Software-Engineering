using HotelChain.Application.Interfaces;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Enums;
using HotelChain.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelChain.Infrastructure.Repositories;

public class HotelRepository : IHotelRepository
{
    private static readonly ReservationStatus[] ActiveStatuses =
    [
        ReservationStatus.Pending,
        ReservationStatus.Confirmed,
        ReservationStatus.CheckedIn
    ];

    private readonly AppDbContext _db;

    public HotelRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Hotel>> GetAllAsync(string? city, int? minStars, CancellationToken ct = default)
    {
        IQueryable<Hotel> query = _db.Hotels
            .Include(h => h.Rooms)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(city))
        {
            var normalizedCity = city.Trim().ToLower();
            query = query.Where(h => h.City.ToLower() == normalizedCity);
        }

        if (minStars.HasValue)
        {
            query = query.Where(h => h.StarRating >= minStars.Value);
        }

        return await query
            .OrderByDescending(h => h.StarRating)
            .ThenBy(h => h.Name)
            .ToListAsync(ct);
    }

    public Task<Hotel?> GetByIdAsync(int id, CancellationToken ct = default)
        => _db.Hotels
            .Include(h => h.Rooms)
            .FirstOrDefaultAsync(h => h.Id == id, ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default)
        => _db.Hotels.AnyAsync(h => h.Id == id, ct);

    public Task<bool> HasActiveReservationsAsync(int hotelId, CancellationToken ct = default)
        => _db.Reservations
            .AnyAsync(
                r => r.Room.HotelId == hotelId &&
                     (r.Status == ReservationStatus.Pending ||
                      r.Status == ReservationStatus.Confirmed ||
                      r.Status == ReservationStatus.CheckedIn),
                ct);

    public async Task AddAsync(Hotel hotel, CancellationToken ct = default)
        => await _db.Hotels.AddAsync(hotel, ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}

public class RoomTypeRepository : IRoomTypeRepository
{
    private readonly AppDbContext _db;

    public RoomTypeRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<RoomType>> GetAllAsync(CancellationToken ct = default)
        => _db.RoomTypes
            .AsNoTracking()
            .OrderBy(rt => rt.BasePricePerNight)
            .ToListAsync(ct);

    public Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default)
        => _db.RoomTypes.FirstOrDefaultAsync(rt => rt.Id == id, ct);

    public Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken ct = default)
    {
        var normalized = name.Trim().ToLower();
        return _db.RoomTypes.AnyAsync(
            rt => rt.Name.ToLower() == normalized && (!excludeId.HasValue || rt.Id != excludeId.Value),
            ct);
    }

    public Task<bool> IsInUseByRoomsAsync(int roomTypeId, CancellationToken ct = default)
        => _db.Rooms.IgnoreQueryFilters().AnyAsync(r => r.RoomTypeId == roomTypeId, ct);

    public async Task AddAsync(RoomType roomType, CancellationToken ct = default)
        => await _db.RoomTypes.AddAsync(roomType, ct);

    public void Remove(RoomType roomType)
        => _db.RoomTypes.Remove(roomType);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}

public class RoomRepository : IRoomRepository
{
    private static readonly ReservationStatus[] ActiveStatuses =
    [
        ReservationStatus.Pending,
        ReservationStatus.Confirmed,
        ReservationStatus.CheckedIn
    ];

    private readonly AppDbContext _db;

    public RoomRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Room>> GetAllAsync(int? hotelId, int? roomTypeId, bool onlyActive, CancellationToken ct = default)
    {
        IQueryable<Room> query = _db.Rooms
            .Include(r => r.Hotel)
            .Include(r => r.RoomType)
            .AsNoTracking();

        if (hotelId.HasValue)
            query = query.Where(r => r.HotelId == hotelId.Value);

        if (roomTypeId.HasValue)
            query = query.Where(r => r.RoomTypeId == roomTypeId.Value);

        if (onlyActive)
            query = query.Where(r => r.IsActive);

        return await query
            .OrderBy(r => r.HotelId)
            .ThenBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .ToListAsync(ct);
    }

    public Task<Room?> GetByIdAsync(int id, CancellationToken ct = default)
        => _db.Rooms
            .Include(r => r.Hotel)
            .Include(r => r.RoomType)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<bool> ExistsRoomNumberAsync(int hotelId, string roomNumber, int? excludeRoomId = null, CancellationToken ct = default)
    {
        var normalized = roomNumber.Trim().ToLower();
        return _db.Rooms.AnyAsync(
            r => r.HotelId == hotelId
                 && r.RoomNumber.ToLower() == normalized
                 && (!excludeRoomId.HasValue || r.Id != excludeRoomId.Value),
            ct);
    }

    public Task<bool> HasActiveReservationsAsync(int roomId, CancellationToken ct = default)
        => _db.Reservations.AnyAsync(
            r => r.RoomId == roomId &&
                 (r.Status == ReservationStatus.Pending ||
                  r.Status == ReservationStatus.Confirmed ||
                  r.Status == ReservationStatus.CheckedIn),
            ct);

    public async Task AddAsync(Room room, CancellationToken ct = default)
        => await _db.Rooms.AddAsync(room, ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}



