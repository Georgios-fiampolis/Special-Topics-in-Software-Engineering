using HotelChain.Application.DTOs.Auth;
using HotelChain.Application.Interfaces;
using HotelChain.Domain.Entities;
using HotelChain.Domain.Enums;
using HotelChain.Domain.Exceptions;

namespace HotelChain.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new BusinessRuleException("All registration fields are required.");
        }

        if (request.Password.Length < 6)
        {
            throw new BusinessRuleException("Password must be at least 6 characters long.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedUsername = request.Username.Trim();

        if (await _userRepository.ExistsByEmailOrUsernameAsync(normalizedEmail, normalizedUsername))
        {
            throw new ConflictException("A user with this email or username already exists.");
        }

        var user = new User
        {
            Username = normalizedUsername,
            Email = normalizedEmail,
            PasswordHash = _passwordHasher.Hash(request.Password),
            FullName = request.FullName.Trim(),
            Role = UserRole.Customer,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);

        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(token, user.Id, user.Username, user.Email, user.FullName, user.Role.ToString());
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.EmailOrUsername) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new UnauthorizedException("Invalid credentials.");
        }

        var identifier = request.EmailOrUsername.Trim();
        var user = identifier.Contains('@')
            ? await _userRepository.GetByEmailAsync(identifier.ToLowerInvariant())
            : await _userRepository.GetByUsernameAsync(identifier);

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid credentials.");
        }

        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(token, user.Id, user.Username, user.Email, user.FullName, user.Role.ToString());
    }

    public async Task<UserProfileResponse> GetCurrentUserAsync(int userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

        return new UserProfileResponse(
            user.Id,
            user.Username,
            user.Email,
            user.FullName,
            user.Role.ToString(),
            user.CreatedAt);
    }
}
