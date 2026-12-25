namespace Symphonia.Backend.DTOs;

/// <summary>Successful login result. Send AccessToken as a bearer token on protected requests.</summary>
public record AuthResponse(Guid UserId, string Username, string AccessToken);
