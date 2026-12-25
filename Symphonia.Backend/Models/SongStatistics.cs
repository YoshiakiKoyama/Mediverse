using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Symphonia.Backend.DTOs;

namespace Symphonia.Backend.Models;

[Table("user_song_statistics")]
public sealed class SongStatistics
{
    [Column("user_id", TypeName = "binary(16)")] public Guid UserId { get; init; }
    [Column("song_id")] public required string SongId { get; init; }
    [Column("plays")] public long Plays { get; set; }
    [Column("accuracy_sum")] public double AccuracySum { get; set; }
    [Column("best_accuracy")] public double BestAccuracy { get; set; }
    [Column("highest_combo")] public int HighestCombo { get; set; }
    [Column("s_ranks")] public long SRanks { get; set; }
    [Column("perfect")] public long Perfect { get; set; }
    [Column("great")] public long Great { get; set; }
    [Column("good")] public long Good { get; set; }
    [Column("miss")] public long Miss { get; set; }
    [Column("first_played")] public DateTime FirstPlayed { get; set; }
    [Column("last_played")] public DateTime LastPlayed { get; set; }
    [Column("checkpoints")] public string Checkpoints { get; set; } = "{}";
    [Column("legacy_ids")] public string LegacyIds { get; set; } = "[]";

    // Only pre-upgrade files use UUID deduplication. New plays use cumulative counters.
    public void Import(IEnumerable<Score> legacy)
    {
        var known = JsonSerializer.Deserialize<HashSet<Guid>>(LegacyIds)!;
        foreach (var play in legacy)
        {
            if (!known.Add(play.Id)) continue;
            Add(new DeviceTotals(play.Id, 1, play.Accuracy, play.Accuracy, play.MaxCombo,
                play.Grade == "S" ? 1 : 0, play.PerfectCount, play.GreatCount, play.GoodCount,
                play.MissCount, play.PlayedAt, play.PlayedAt), null);
            LegacyIds = JsonSerializer.Serialize(known);
        }
    }

    public void Merge(DeviceTotals next)
    {
        var devices = JsonSerializer.Deserialize<Dictionary<Guid, DeviceTotals>>(Checkpoints)!;
        devices.TryGetValue(next.DeviceId, out var old);
        if (old != null && next.Plays <= old.Plays) return;
        if (old != null && !next.Advances(old)) throw new InvalidProgressException();
        Add(next, old);
        devices[next.DeviceId] = next;
        Checkpoints = JsonSerializer.Serialize(devices);
    }

    private void Add(DeviceTotals next, DeviceTotals? old)
    {
        if (Plays == 0 || next.FirstPlayed < FirstPlayed) FirstPlayed = next.FirstPlayed;
        if (next.LastPlayed > LastPlayed) LastPlayed = next.LastPlayed;
        HighestCombo = Math.Max(HighestCombo, next.HighestCombo);
        BestAccuracy = Math.Max(BestAccuracy, next.BestAccuracy);
        Plays += next.Plays - (old?.Plays ?? 0);
        AccuracySum += next.AccuracySum - (old?.AccuracySum ?? 0);
        SRanks += next.SRanks - (old?.SRanks ?? 0);
        Perfect += next.Perfect - (old?.Perfect ?? 0);
        Great += next.Great - (old?.Great ?? 0);
        Good += next.Good - (old?.Good ?? 0);
        Miss += next.Miss - (old?.Miss ?? 0);
    }
}

public sealed class InvalidProgressException : Exception;
