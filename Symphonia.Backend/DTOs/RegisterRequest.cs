using System.ComponentModel.DataAnnotations;

namespace Symphonia.Backend.DTOs;

/// <summary>ASP.NET Core validates these fields before the registration action runs.</summary>
public record RegisterRequest(
    // Keep usernames distinct from email addresses.
    [Required, StringLength(32, MinimumLength = 3)]
    [RegularExpression(@"^[^@\s]+\z",
        ErrorMessage = "Username cannot contain @ or spaces.")]
    string Username,

    [Required, EmailAddress, MaxLength(255)]
    string Email,

    [Required, StringLength(128, MinimumLength = 8)]
    string Password
);
