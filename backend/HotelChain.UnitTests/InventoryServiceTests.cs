using HotelChain.Application.DTOs.Inventory;
using HotelChain.Application.Interfaces;
using HotelChain.Application.Services;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Exceptions;
using Moq;
using Xunit;

namespace HotelChain.UnitTests;

public class InventoryServiceTests
{
    [Fact]
    public async Task GetHotelsAsync_ThrowsBusinessRuleException_WhenMinStarsOutOfRange()
    {
        var repo = new Mock<IHotelRepository>();
        var service = new HotelService(repo.Object);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.GetHotelsAsync("Athens", 6));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.GetHotelsAsync("Athens", 0));
    }

    [Fact]
    public async Task DeleteHotelAsync_ThrowsConflictException_WhenActiveReservationsExist()
    {
        var hotel = new Hotel { Id = 1, Name = "Grand Athens", City = "Athens", StarRating = 5 };
        var repo = new Mock<IHotelRepository>();
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(hotel);
        repo.Setup(r => r.HasActiveReservationsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var service = new HotelService(repo.Object);

        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteHotelAsync(1));
        Assert.False(hotel.IsDeleted);
        repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteHotelAsync_SoftDeletesHotelAndRooms_WhenNoActiveReservations()
    {
        var room = new Room { Id = 10, HotelId = 1, RoomNumber = "101", IsActive = true, IsDeleted = false };
        var hotel = new Hotel { Id = 1, Name = "Grand Athens", Rooms = new List<Room> { room } };
        var repo = new Mock<IHotelRepository>();
        repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(hotel);
        repo.Setup(r => r.HasActiveReservationsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var service = new HotelService(repo.Object);

        await service.DeleteHotelAsync(1);

        Assert.True(hotel.IsDeleted);
        Assert.True(room.IsDeleted);
        Assert.False(room.IsActive);
        repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateRoomTypeAsync_ThrowsConflictException_WhenNameAlreadyExists()
    {
        var repo = new Mock<IRoomTypeRepository>();
        repo.Setup(r => r.ExistsByNameAsync("Deluxe", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var service = new RoomTypeService(repo.Object);
        var request = new CreateRoomTypeRequest("Deluxe", "Sea view", 2, 180m);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateRoomTypeAsync(request));
    }

    [Fact]
    public async Task DeleteRoomAsync_ThrowsConflictException_WhenActiveReservationsExist()
    {
        var room = new Room { Id = 5, HotelId = 1, RoomNumber = "202", IsActive = true, IsDeleted = false };
        var roomRepo = new Mock<IRoomRepository>();
        roomRepo.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(room);
        roomRepo.Setup(r => r.HasActiveReservationsAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var service = new RoomService(
            roomRepo.Object,
            new Mock<IHotelRepository>().Object,
            new Mock<IRoomTypeRepository>().Object);

        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteRoomAsync(5));
        Assert.False(room.IsDeleted);
        roomRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
