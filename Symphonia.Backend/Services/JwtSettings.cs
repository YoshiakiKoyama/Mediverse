using Microsoft.IdentityModel.Tokens;

namespace Symphonia.Backend.Services;

/// <summary>Shared token settings. ExpirationMinutes sets the lifetime of each new token.</summary>
public sealed record JwtSettings(
    string Issuer, string Audience, int ExpirationMinutes, SymmetricSecurityKey Key);
