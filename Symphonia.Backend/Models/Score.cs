using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Symphonia.Backend.Models;

/// <summary>One completed performance retained in a player's personal top ten.</summary>
[Table("scores")]
public sealed class Score
{
    // Unity keeps this UUID across offline saves and retries.
    [Key, Column("id", TypeName = "binary(16)")]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public required Guid Id { get; init; }

    [Column("user_id", TypeName = "binary(16)")]
    public required Guid UserId { get; init; }

    [Column("song_id", TypeName = "char(64)")]
    public required string SongId { get; init; }

    [Column("perfect_count")]
    public required int PerfectCount { get; init; }

    [Column("great_count")]
    public required int GreatCount { get; init; }

    [Column("good_count")]
    public required int GoodCount { get; init; }

    [Column("miss_count")]
    public required int MissCount { get; init; }

    [Column("max_combo")]
    public required int MaxCombo { get; init; }

    // The server derives both values from the four judgment counts.
    [Column("accuracy")]
    public required double Accuracy { get; init; }

    [Column("grade", TypeName = "char(1)")]
    public required string Grade { get; init; }

    [Column("played_at", TypeName = "datetime(3)")]
    public required DateTime PlayedAt { get; init; }
}
