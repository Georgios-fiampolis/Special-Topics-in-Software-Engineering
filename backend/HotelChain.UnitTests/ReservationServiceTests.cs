using HotelChain.Application.DTOs.Reservations;
using HotelChain.Application.Interfaces;
using HotelChain.Application.Services;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Enums;
using HotelChain.Domain.Exceptions;
using Moq;
using Xunit;

namespace HotelChain.UnitTests;

public class ReservationServiceTests
{
    [Fact]
    public async Task SearchAvailableRoomsAsync_ThrowsBusinessRuleException_WhenCheckOutNotAfterCheckIn()
    {
        var service = new ReservationService(
            new Mock<IReservationRepository>().Object,
            new Mock<IRoomRepository>().Object);

        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.SearchAvailableRoomsAsync(null, checkIn, checkIn, 2));
    }

    [Fact]
    public async Task CreateReservationAsync_ThrowsBusinessRuleException_WhenGuestCountExceedsMaxGuests()
    {
        var room = new Room
        {
            Id = 1,
            IsActive = true,
            IsDeleted = false,
            RoomType = new RoomType { MaxGuests = 2, BasePricePerNight = 100m }
        };

        var roomRepo = new Mock<IRoomRepository>();
        roomRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(room);

        var service = new ReservationService(
            new Mock<IReservationRepository>().Object,
            roomRepo.Object);

        var req = new CreateReservationRequest(
            1,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(4)),
            3);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateReservationAsync(10, req));
    }

    [Fact]
    public async Task CreateReservationAsync_ThrowsConflictException_WhenOverlappingBookingExists()
    {
        var room = new Room
        {
            Id = 1,
            IsActive = true,
            IsDeleted = false,
            RoomType = new RoomType { MaxGuests = 2, BasePricePerNight = 120m }
        };

        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2));
        var checkOut = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));

        var roomRepo = new Mock<IRoomRepository>();
        roomRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(room);

        var resRepo = new Mock<IReservationRepository>();
        resRepo.Setup(r => r.HasOverlappingReservationAsync(1, checkIn, checkOut, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new ReservationService(resRepo.Object, roomRepo.Object);
        var req = new CreateReservationRequest(1, checkIn, checkOut, 2);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateReservationAsync(10, req));
        resRepo.Verify(r => r.AddAsync(It.IsAny<Reservation>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetReservationByIdAsync_ThrowsForbiddenException_WhenNonAdminViewsOtherUsersBooking()
    {
        var reservation = new Reservation
        {
            Id = 5,
            UserId = 10,
            User = new User { FullName = "Alice" },
            Room = new Room { RoomNumber = "101", Hotel = new Hotel { Name = "Grand" }, RoomType = new RoomType { Name = "Double" } }
        };

        var resRepo = new Mock<IReservationRepository>();
        resRepo.Setup(r => r.GetByIdWithDetailsAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(reservation);

        var service = new ReservationService(resRepo.Object, new Mock<IRoomRepository>().Object);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetReservationByIdAsync(5, currentUserId: 99, isAdmin: false));
    }

    [Fact]
    public async Task CancelReservationAsync_ThrowsConflictException_WhenAlreadyCancelled()
    {
        var reservation = new Reservation
        {
            Id = 7,
            UserId = 10,
            Status = ReservationStatus.Cancelled,
            User = new User { FullName = "Alice" },
            Room = new Room { RoomNumber = "101", Hotel = new Hotel { Name = "Grand" }, RoomType = new RoomType { Name = "Double" } }
        };

        var resRepo = new Mock<IReservationRepository>();
        resRepo.Setup(r => r.GetByIdWithDetailsAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(reservation);

        var service = new ReservationService(resRepo.Object, new Mock<IRoomRepository>().Object);

        await Assert.ThrowsAsync<ConflictException>(() => service.CancelReservationAsync(7, currentUserId: 10, isAdmin: false));
    }
}
