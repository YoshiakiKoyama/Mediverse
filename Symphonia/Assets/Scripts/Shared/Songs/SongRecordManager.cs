using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using UnityEngine;

/// <summary>Stores the ten best completed performances for each MIDI file.</summary>
public static class SongRecordManager
{
    internal static event Action Changed;
    [Serializable]
    public struct Performance
    {
        public double accuracy;
        public string id, grade, playedAt;
        public int perfectCount, greatCount, goodCount, missCount, maxCombo;

        internal bool Valid() =>
            Guid.TryParseExact(id, "D", out var key) && key != Guid.Empty &&
            DateTime.TryParse(playedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
            && date.Kind == DateTimeKind.Utc && date.Year >= 1000
            && accuracy >= 0 && accuracy <= 100 && grade is "S" or "A" or "B" or "C" or "D"
            && perfectCount >= 0 && greatCount >= 0 && goodCount >= 0 && missCount >= 0
            && (long)perfectCount + greatCount + goodCount + missCount > 0
            && maxCombo >= 0 && maxCombo <= (long)perfectCount + greatCount + goodCount;
    }

    // One cumulative snapshot per local song file. Never include downloaded plays.
    [Serializable]
    internal sealed class DeviceTotals
    {
        public string deviceId, firstPlayed, lastPlayed;
        public long plays, sRanks, perfect, great, good, miss;
        public int highestCombo;
        public double accuracySum, bestAccuracy;

        internal void Add(Performance p)
        {
            if (plays == 0) deviceId = Guid.NewGuid().ToString("D");
            if (plays == 0 || string.CompareOrdinal(p.playedAt, firstPlayed) < 0) firstPlayed = p.playedAt;
            if (plays == 0 || string.CompareOrdinal(p.playedAt, lastPlayed) > 0) lastPlayed = p.playedAt;
            plays++;
            accuracySum += p.accuracy;
            bestAccuracy = Math.Max(bestAccuracy, p.accuracy);
            highestCombo = Math.Max(highestCombo, p.maxCombo);
            if (p.grade == "S") sRanks++;
            perfect += p.perfectCount;
            great += p.greatCount;
            good += p.goodCount;
            miss += p.missCount;
        }
    }

    /// <summary>Matches the root object in each song's JSON record file.</summary>
    [Serializable]
    internal class SongRecords
    {
        public List<Performance> performances = new();
        public int version;
        public DeviceTotals statistics;
        public List<Performance> legacy;
    }

    private static readonly Dictionary<(string player, string song), IReadOnlyList<Performance>> cache = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() { cache.Clear(); Changed = null; }

    private const int Limit = 10;


    /// <summary>Returns the best performances first, or an empty list if no records are available.</summary>
    public static IReadOnlyList<Performance> Load(SongData song)
    {
        try
        {
            return Load(ProfileManager.Active.LocalPlayerId, song.Id);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Could not load song records: {ex.Message}");
            return Array.Empty<Performance>();
        }
    }

    internal static IReadOnlyList<Performance> Load(string player, string song)
    {
        if (cache.TryGetValue((player, song), out var records)) return records;
        return cache[(player, song)] = Read(FilePath(player, song)).performances.AsReadOnly();
    }

    internal static SongRecords Snapshot(string player, string song)
    {
        var data = Read(FilePath(player, song));
        if (data.version == 0)
        {
            // An old file can contain downloaded scores. Send their IDs separately.
            data.version = 1;
            data.legacy = data.performances.ToList();
            data.statistics = new DeviceTotals();
            if (ProfileManager.Active.LocalPlayerId == player && ProfileManager.Active.IsGuest)
            {
                foreach (var play in data.legacy) data.statistics.Add(play);
                data.legacy.Clear();
            }
        }
        return data;
    }

    // Persist before scheduling any network work, including when playing offline.
    internal static void Submit(string player, SongData song, RhythmJudge judge)
    {
        var play = new Performance {
            id = Guid.NewGuid().ToString("D"),
            playedAt = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            perfectCount = judge.Perfect, greatCount = judge.Great, goodCount = judge.Good,
            missCount = judge.Miss, maxCombo = judge.MaxCombo, accuracy = judge.Accuracy, grade = judge.Rank
        };
        try
        {
            var data = Snapshot(player, song.Id);
            data.statistics.Add(play);
            data.performances = Best(data.performances.Append(play));
            Save(player, song.Id, data);
            if (ProfileManager.Active.LocalPlayerId == player) ScoreSyncManager.Request(song.Id);
        }
        catch (Exception ex) { Debug.LogWarning($"Could not save song records: {ex.Message}"); }
    }

    private static List<Performance> Best(IEnumerable<Performance> plays) =>
        plays.Where(p => p.Valid()).GroupBy(p => p.id).Select(g => g.First())
            .OrderByDescending(p => p.accuracy)
            .ThenBy(p => DateTime.Parse(p.playedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind))
            .ThenBy(p => p.id, StringComparer.Ordinal).Take(Limit).ToList();

    internal static void Save(string player, string song, SongRecords data)
    {
        var entries = data.performances;
        string path = FilePath(player, song);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
        if (File.Exists(path)) File.Replace(temporary, path, null);
        else File.Move(temporary, path);
        cache[(player, song)] = entries.AsReadOnly();
        Changed?.Invoke();
    }

    private static string FilePath(string player, string song)
    {
        if (song.Length != 64 || !Array.TrueForAll(song.ToCharArray(), Uri.IsHexDigit))
            throw new InvalidDataException("Invalid song ID.");
        return Path.Combine(ProfileManager.Records(player), song + ".json");
    }

    private static SongRecords Read(string path)
    {
        if (!File.Exists(path))
        {
            return new SongRecords();
        }

        var data = JsonUtility.FromJson<SongRecords>(File.ReadAllText(path));
        if (data?.performances == null)
        {
            throw new InvalidDataException("Missing performances.");
        }

        // Legacy accuracy-only records cannot be reconstructed from judgment counts.
        data.performances = Best(data.performances);
        return data;
    }
}
