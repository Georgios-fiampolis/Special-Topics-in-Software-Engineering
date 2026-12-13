using HotelChain.Application.DTOs.Auth;
using HotelChain.Application.Interfaces;
using HotelChain.Application.Services;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Enums;
using HotelChain.Domain.Exceptions;
using Moq;

namespace HotelChain.UnitTests;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IPasswordHasher> _hasherMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtMock = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(_userRepoMock.Object, _hasherMock.Object, _jwtMock.Object);
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesCustomerAndReturnsToken()
    {
        var request = new RegisterRequest("giwrgos", "giwrgos@example.com", "Secret123", "Giorgos Fiampolis");
        _userRepoMock.Setup(r => r.ExistsByEmailOrUsernameAsync("giwrgos@example.com", "giwrgos")).ReturnsAsync(false);
        _hasherMock.Setup(h => h.Hash("Secret123")).Returns("hashed_pw");
        _jwtMock.Setup(j => j.GenerateToken(It.IsAny<User>())).Returns("jwt_token_123");

        var result = await _sut.RegisterAsync(request);

        Assert.Equal("jwt_token_123", result.Token);
        Assert.Equal("giwrgos", result.Username);
        Assert.Equal("Customer", result.Role);
        _userRepoMock.Verify(r => r.AddAsync(It.Is<User>(u =>
            u.Email == "giwrgos@example.com" &&
            u.PasswordHash == "hashed_pw" &&
            u.Role == UserRole.Customer)), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmailOrUsername_ThrowsConflictException()
    {
        var request = new RegisterRequest("admin", "admin@hotelchain.gr", "Secret123", "Duplicate User");
        _userRepoMock.Setup(r => r.ExistsByEmailOrUsernameAsync("admin@hotelchain.gr", "admin")).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.RegisterAsync(request));
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsAuthResponse()
    {
        var user = new User
        {
            Id = 5,
            Username = "customer1",
            Email = "customer1@test.gr",
            PasswordHash = "hashed_pw",
            FullName = "Test Customer",
            Role = UserRole.Customer
        };
        _userRepoMock.Setup(r => r.GetByEmailAsync("customer1@test.gr")).ReturnsAsync(user);
        _hasherMock.Setup(h => h.Verify("Pass123!", "hashed_pw")).Returns(true);
        _jwtMock.Setup(j => j.GenerateToken(user)).Returns("valid_jwt");

        var result = await _sut.LoginAsync(new LoginRequest("customer1@test.gr", "Pass123!"));

        Assert.Equal("valid_jwt", result.Token);
        Assert.Equal(5, result.UserId);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorizedException()
    {
        var user = new User { Email = "customer1@test.gr", PasswordHash = "hashed_pw" };
        _userRepoMock.Setup(r => r.GetByEmailAsync("customer1@test.gr")).ReturnsAsync(user);
        _hasherMock.Setup(h => h.Verify("WrongPass", "hashed_pw")).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.LoginAsync(new LoginRequest("customer1@test.gr", "WrongPass")));
    }
}
