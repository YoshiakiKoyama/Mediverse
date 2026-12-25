using System.ComponentModel.DataAnnotations;

namespace Symphonia.Backend.DTOs;

/// <summary>Players sign in with their username and password.</summary>
public record LoginRequest(
    [Required, StringLength(32, MinimumLength = 3)]
    [RegularExpression(@"^[^@\s]+\z")]
    string Username,

    [Required, MaxLength(128)]
    string Password
);
