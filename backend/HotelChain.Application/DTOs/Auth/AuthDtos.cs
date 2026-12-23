namespace HotelChain.Application.DTOs.Auth;

public record RegisterRequest(string Username, string Email, string Password, string FullName);
public record LoginRequest(string EmailOrUsername, string Password);
public record AuthResponse(string Token, int UserId, string Username, string Email, string FullName, string Role);
public record UserProfileResponse(int UserId, string Username, string Email, string FullName, string Role, DateTime CreatedAt);
