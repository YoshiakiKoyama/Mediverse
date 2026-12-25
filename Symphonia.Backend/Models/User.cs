using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Symphonia.Backend.Models;

/// <summary>Account record mapped to the users table in 001_create_users.sql.</summary>
[Table("users")]
public class User
{
    [Key]
    [Column("id", TypeName = "binary(16)")]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [Column("username")]
    [MaxLength(32)]
    public required string Username { get; set; }

    [Column("email")]
    [MaxLength(255)]
    public required string Email { get; set; }

    [Column("password_hash")]
    [MaxLength(255)]
    public required string PasswordHash { get; set; }

    // MySQL supplies CURRENT_TIMESTAMP when the account is created.
    [Column("created_at")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public DateTime CreatedAt { get; set; }

    // Remains null until the first successful login.
    [Column("last_login_at")]
    public DateTime? LastLoginAt { get; set; }
}
