using System.ComponentModel.DataAnnotations;

namespace Symphonia.Backend.DTOs;

/// <summary>One song per sync. An empty scores array requests the cloud records.</summary>
public sealed class ScoreSyncRequest : IValidatableObject
{
    [Required, RegularExpression(@"^[0-9A-F]{64}\z")]
    public required string SongId { get; init; }

    [Required, MaxLength(10)]
    public required ScoreSubmission[] Scores { get; init; }

    public DeviceTotals? Statistics { get; init; }
    [MaxLength(10)] public ScoreSubmission[]? Legacy { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Scores?.Any(score => score is null) == true || Legacy?.Any(score => score is null) == true)
            yield return new("Each score must be a performance object.", [nameof(Scores)]);
    }
}

/// <summary>The authenticated account supplies the owner. Unity supplies the raw results.</summary>
public sealed class ScoreSubmission : IValidatableObject
{
    public required Guid Id { get; init; }

    [Range(0, int.MaxValue)]
    public required int PerfectCount { get; init; }

    [Range(0, int.MaxValue)]
    public required int GreatCount { get; init; }

    [Range(0, int.MaxValue)]
    public required int GoodCount { get; init; }

    [Range(0, int.MaxValue)]
    public required int MissCount { get; init; }

    [Range(0, int.MaxValue)]
    public required int MaxCombo { get; init; }

    public required DateTime PlayedAt { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Id == Guid.Empty)
            yield return new("A performance UUID is required.", [nameof(Id)]);
        if (PlayedAt.Kind != DateTimeKind.Utc || PlayedAt.Year < 1000)
            yield return new("Use a UTC completion time ending in Z.", [nameof(PlayedAt)]);

        long hits = (long)PerfectCount + GreatCount + GoodCount;
        if (hits + MissCount == 0)
            yield return new("A performance must have at least one judgment.");
        if (MaxCombo > hits)
            yield return new("Max combo cannot exceed the number of hits.", [nameof(MaxCombo)]);
    }
}
