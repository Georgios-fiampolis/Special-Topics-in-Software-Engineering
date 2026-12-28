using HotelChain.Application.DTOs.Inventory;
using HotelChain.Application.Interfaces;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Exceptions;

namespace HotelChain.Application.Services;

public class HotelService : IHotelService
{
    private readonly IHotelRepository _hotelRepo;

    public HotelService(IHotelRepository hotelRepo)
    {
        _hotelRepo = hotelRepo;
    }

    public async Task<List<HotelResponse>> GetHotelsAsync(string? city, int? minStars, CancellationToken ct = default)
    {
        if (minStars is < 1 or > 5)
            throw new BusinessRuleException("minStars must be between 1 and 5.");

        var hotels = await _hotelRepo.GetAllAsync(city?.Trim(), minStars, ct);
        return hotels.Select(Map).ToList();
    }

    public async Task<HotelResponse> GetHotelByIdAsync(int id, CancellationToken ct = default)
    {
        var hotel = await _hotelRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Hotel with id {id} was not found.");
        return Map(hotel);
    }

    public async Task<HotelResponse> CreateHotelAsync(CreateHotelRequest request, CancellationToken ct = default)
    {
        var hotel = new Hotel
        {
            Name = request.Name.Trim(),
            City = request.City.Trim(),
            Address = request.Address.Trim(),
            StarRating = request.StarRating,
            Phone = request.Phone.Trim(),
            IsDeleted = false
        };

        await _hotelRepo.AddAsync(hotel, ct);
        await _hotelRepo.SaveChangesAsync(ct);

        return Map(hotel);
    }

    public async Task<HotelResponse> UpdateHotelAsync(int id, UpdateHotelRequest request, CancellationToken ct = default)
    {
        var hotel = await _hotelRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Hotel with id {id} was not found.");

        hotel.Name = request.Name.Trim();
        hotel.City = request.City.Trim();
        hotel.Address = request.Address.Trim();
        hotel.StarRating = request.StarRating;
        hotel.Phone = request.Phone.Trim();

        await _hotelRepo.SaveChangesAsync(ct);
        return Map(hotel);
    }

    public async Task DeleteHotelAsync(int id, CancellationToken ct = default)
    {
        var hotel = await _hotelRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Hotel with id {id} was not found.");

        if (await _hotelRepo.HasActiveReservationsAsync(id, ct))
            throw new ConflictException("Cannot delete hotel because it has active reservations.");

        hotel.IsDeleted = true;
        foreach (var room in hotel.Rooms)
        {
            room.IsDeleted = true;
            room.IsActive = false;
        }

        await _hotelRepo.SaveChangesAsync(ct);
    }

    private static HotelResponse Map(Hotel h) => new(
        h.Id,
        h.Name,
        h.City,
        h.Address,
        h.StarRating,
        h.Phone,
        h.Rooms.Count(r => !r.IsDeleted && r.IsActive)
    );
}

public class RoomTypeService : IRoomTypeService
{
    private readonly IRoomTypeRepository _roomTypeRepo;

    public RoomTypeService(IRoomTypeRepository roomTypeRepo)
    {
        _roomTypeRepo = roomTypeRepo;
    }

    public async Task<List<RoomTypeResponse>> GetRoomTypesAsync(CancellationToken ct = default)
    {
        var items = await _roomTypeRepo.GetAllAsync(ct);
        return items.Select(Map).ToList();
    }

    public async Task<RoomTypeResponse> GetRoomTypeByIdAsync(int id, CancellationToken ct = default)
    {
        var item = await _roomTypeRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"RoomType with id {id} was not found.");
        return Map(item);
    }

    public async Task<RoomTypeResponse> CreateRoomTypeAsync(CreateRoomTypeRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (await _roomTypeRepo.ExistsByNameAsync(name, null, ct))
            throw new ConflictException($"RoomType '{name}' already exists.");

        var item = new RoomType
        {
            Name = name,
            Description = request.Description?.Trim() ?? string.Empty,
            MaxGuests = request.MaxGuests,
            BasePricePerNight = request.BasePricePerNight
        };

        await _roomTypeRepo.AddAsync(item, ct);
        await _roomTypeRepo.SaveChangesAsync(ct);

        return Map(item);
    }

    public async Task<RoomTypeResponse> UpdateRoomTypeAsync(int id, UpdateRoomTypeRequest request, CancellationToken ct = default)
    {
        var item = await _roomTypeRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"RoomType with id {id} was not found.");

        var name = request.Name.Trim();
        if (await _roomTypeRepo.ExistsByNameAsync(name, id, ct))
            throw new ConflictException($"RoomType '{name}' already exists.");

        item.Name = name;
        item.Description = request.Description?.Trim() ?? string.Empty;
        item.MaxGuests = request.MaxGuests;
        item.BasePricePerNight = request.BasePricePerNight;

        await _roomTypeRepo.SaveChangesAsync(ct);
        return Map(item);
    }

    public async Task DeleteRoomTypeAsync(int id, CancellationToken ct = default)
    {
        var item = await _roomTypeRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"RoomType with id {id} was not found.");

        if (await _roomTypeRepo.IsInUseByRoomsAsync(id, ct))
            throw new ConflictException("Cannot delete RoomType while rooms are assigned to it.");

        _roomTypeRepo.Remove(item);
        await _roomTypeRepo.SaveChangesAsync(ct);
    }

    private static RoomTypeResponse Map(RoomType rt) => new(
        rt.Id,
        rt.Name,
        rt.Description,
        rt.MaxGuests,
        rt.BasePricePerNight
    );
}

public class RoomService : IRoomService
{
    private readonly IRoomRepository _roomRepo;
    private readonly IHotelRepository _hotelRepo;
    private readonly IRoomTypeRepository _roomTypeRepo;

    public RoomService(
        IRoomRepository roomRepo,
        IHotelRepository hotelRepo,
        IRoomTypeRepository roomTypeRepo)
    {
        _roomRepo = roomRepo;
        _hotelRepo = hotelRepo;
        _roomTypeRepo = roomTypeRepo;
    }

    public async Task<List<RoomResponse>> GetRoomsAsync(int? hotelId, int? roomTypeId, bool onlyActive, CancellationToken ct = default)
    {
        var rooms = await _roomRepo.GetAllAsync(hotelId, roomTypeId, onlyActive, ct);
        return rooms.Select(Map).ToList();
    }

    public async Task<RoomResponse> GetRoomByIdAsync(int id, CancellationToken ct = default)
    {
        var room = await _roomRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Room with id {id} was not found.");
        return Map(room);
    }

    public async Task<RoomResponse> CreateRoomAsync(CreateRoomRequest request, CancellationToken ct = default)
    {
        if (!await _hotelRepo.ExistsAsync(request.HotelId, ct))
            throw new NotFoundException($"Hotel with id {request.HotelId} was not found.");

        var roomType = await _roomTypeRepo.GetByIdAsync(request.RoomTypeId, ct)
            ?? throw new NotFoundException($"RoomType with id {request.RoomTypeId} was not found.");

        var roomNumber = request.RoomNumber.Trim();
        if (await _roomRepo.ExistsRoomNumberAsync(request.HotelId, roomNumber, null, ct))
            throw new ConflictException($"Room '{roomNumber}' already exists in hotel {request.HotelId}.");

        var room = new Room
        {
            HotelId = request.HotelId,
            RoomTypeId = roomType.Id,
            RoomNumber = roomNumber,
            Floor = request.Floor,
            IsActive = request.IsActive,
            IsDeleted = false
        };

        await _roomRepo.AddAsync(room, ct);
        await _roomRepo.SaveChangesAsync(ct);

        var created = await _roomRepo.GetByIdAsync(room.Id, ct)
            ?? throw new NotFoundException($"Room with id {room.Id} was not found.");
        return Map(created);
    }

    public async Task<RoomResponse> UpdateRoomAsync(int id, UpdateRoomRequest request, CancellationToken ct = default)
    {
        var room = await _roomRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Room with id {id} was not found.");

        if (await _roomTypeRepo.GetByIdAsync(request.RoomTypeId, ct) is null)
            throw new NotFoundException($"RoomType with id {request.RoomTypeId} was not found.");

        var roomNumber = request.RoomNumber.Trim();
        if (await _roomRepo.ExistsRoomNumberAsync(room.HotelId, roomNumber, id, ct))
            throw new ConflictException($"Room '{roomNumber}' already exists in hotel {room.HotelId}.");

        room.RoomTypeId = request.RoomTypeId;
        room.RoomNumber = roomNumber;
        room.Floor = request.Floor;
        room.IsActive = request.IsActive;

        await _roomRepo.SaveChangesAsync(ct);

        var updated = await _roomRepo.GetByIdAsync(room.Id, ct);
        return Map(updated!);
    }

    public async Task DeleteRoomAsync(int id, CancellationToken ct = default)
    {
        var room = await _roomRepo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Room with id {id} was not found.");

        if (await _roomRepo.HasActiveReservationsAsync(id, ct))
            throw new ConflictException("Cannot delete room because it has active reservations.");

        room.IsDeleted = true;
        room.IsActive = false;

        await _roomRepo.SaveChangesAsync(ct);
    }

    private static RoomResponse Map(Room r) => new(
        r.Id,
        r.HotelId,
        r.Hotel.Name,
        r.RoomTypeId,
        r.RoomType.Name,
        r.RoomType.BasePricePerNight,
        r.RoomType.MaxGuests,
        r.RoomNumber,
        r.Floor,
        r.IsActive
    );
}
