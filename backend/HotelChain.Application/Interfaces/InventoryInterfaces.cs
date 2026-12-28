using HotelChain.Application.DTOs.Inventory;
using HotelChain.Domain.Entities;

namespace HotelChain.Application.Interfaces;

// ---------- Repositories ----------
public interface IHotelRepository
{
    Task<List<Hotel>> GetAllAsync(string? city, int? minStars, CancellationToken ct = default);
    Task<Hotel?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> HasActiveReservationsAsync(int hotelId, CancellationToken ct = default);
    Task AddAsync(Hotel hotel, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IRoomTypeRepository
{
    Task<List<RoomType>> GetAllAsync(CancellationToken ct = default);
    Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken ct = default);
    Task<bool> IsInUseByRoomsAsync(int roomTypeId, CancellationToken ct = default);
    Task AddAsync(RoomType roomType, CancellationToken ct = default);
    void Remove(RoomType roomType);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IRoomRepository
{
    Task<List<Room>> GetAllAsync(int? hotelId, int? roomTypeId, bool onlyActive, CancellationToken ct = default);
    Task<Room?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsRoomNumberAsync(int hotelId, string roomNumber, int? excludeRoomId = null, CancellationToken ct = default);
    Task<bool> HasActiveReservationsAsync(int roomId, CancellationToken ct = default);
    Task AddAsync(Room room, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

// ---------- Services ----------
public interface IHotelService
{
    Task<List<HotelResponse>> GetHotelsAsync(string? city, int? minStars, CancellationToken ct = default);
    Task<HotelResponse> GetHotelByIdAsync(int id, CancellationToken ct = default);
    Task<HotelResponse> CreateHotelAsync(CreateHotelRequest request, CancellationToken ct = default);
    Task<HotelResponse> UpdateHotelAsync(int id, UpdateHotelRequest request, CancellationToken ct = default);
    Task DeleteHotelAsync(int id, CancellationToken ct = default);
}

public interface IRoomTypeService
{
    Task<List<RoomTypeResponse>> GetRoomTypesAsync(CancellationToken ct = default);
    Task<RoomTypeResponse> GetRoomTypeByIdAsync(int id, CancellationToken ct = default);
    Task<RoomTypeResponse> CreateRoomTypeAsync(CreateRoomTypeRequest request, CancellationToken ct = default);
    Task<RoomTypeResponse> UpdateRoomTypeAsync(int id, UpdateRoomTypeRequest request, CancellationToken ct = default);
    Task DeleteRoomTypeAsync(int id, CancellationToken ct = default);
}

public interface IRoomService
{
    Task<List<RoomResponse>> GetRoomsAsync(int? hotelId, int? roomTypeId, bool onlyActive, CancellationToken ct = default);
    Task<RoomResponse> GetRoomByIdAsync(int id, CancellationToken ct = default);
    Task<RoomResponse> CreateRoomAsync(CreateRoomRequest request, CancellationToken ct = default);
    Task<RoomResponse> UpdateRoomAsync(int id, UpdateRoomRequest request, CancellationToken ct = default);
    Task DeleteRoomAsync(int id, CancellationToken ct = default);
}
