using System.ComponentModel.DataAnnotations;

namespace Symphonia.Backend.DTOs;

/// <summary>Cumulative plays on one installation, excluding restored cloud scores.</summary>
public sealed record DeviceTotals(Guid DeviceId, long Plays, double AccuracySum, double BestAccuracy,
    int HighestCombo, long SRanks, long Perfect, long Great, long Good, long Miss,
    DateTime FirstPlayed, DateTime LastPlayed) : IValidatableObject
{
    public bool Advances(DeviceTotals old) =>
        Perfect >= old.Perfect && Great >= old.Great && Good >= old.Good && Miss >= old.Miss
        && SRanks >= old.SRanks && SRanks - old.SRanks <= Plays - old.Plays
        && AccuracySum >= old.AccuracySum && AccuracySum - old.AccuracySum <= 100d * (Plays - old.Plays) + 0.001
        && HighestCombo >= old.HighestCombo && BestAccuracy >= old.BestAccuracy
        && FirstPlayed <= old.FirstPlayed && LastPlayed >= old.LastPlayed;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (DeviceId == Guid.Empty || Plays is < 1 or > 1000000000000
            || new[] { Perfect, Great, Good, Miss }.Any(n => n is < 0 or > 1000000000000000)
            || Perfect + Great + Good + Miss < Plays || HighestCombo < 0 || HighestCombo > Perfect + Great + Good
            || SRanks < 0 || SRanks > Plays || BestAccuracy is < 0 or > 100
            || AccuracySum < BestAccuracy || AccuracySum > Plays * 100d
            || FirstPlayed.Kind != DateTimeKind.Utc || LastPlayed.Kind != DateTimeKind.Utc
            || FirstPlayed.Year < 1000 || LastPlayed < FirstPlayed)
            yield return new("Invalid device statistics.");
    }
}
