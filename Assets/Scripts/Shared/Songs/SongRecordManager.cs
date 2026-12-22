using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Stores the ten best completed performances for each MIDI file.</summary>
public static class SongRecordManager
{
    /// <summary>Stores one accuracy and rank using the existing JSON field names.</summary>
    [Serializable]
    public struct Performance
    {
        public double accuracy;
        public string rank;
    }

    /// <summary>Matches the root object in each song's JSON record file.</summary>
    [Serializable]
    private class SongRecords
    {
        public List<Performance> performances = new();
    }

    private static readonly Dictionary<(string player, string song), IReadOnlyList<Performance>> cache = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => cache.Clear();

    private const int Limit = 10;


    /// <summary>Returns the best performances first, or an empty list if no records are available.</summary>
    public static IReadOnlyList<Performance> Load(SongData song)
    {
        try
        {
            string player = ProfileManager.Active.LocalPlayerId;
            if (cache.TryGetValue((player, song.Id), out var records)) return records;
            return cache[(player, song.Id)] = Read(FilePath(player, song)).performances.AsReadOnly();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Could not load song records: {ex.Message}");
            return Array.Empty<Performance>();
        }
    }

    /// <summary>Saves a completed performance if it qualifies for the song's top ten.</summary>
    public static void Submit(SongData song, double accuracy, string rank)
        => Submit(ProfileManager.Active.LocalPlayerId, song, accuracy, rank);

    internal static void Submit(string player, SongData song, double accuracy, string rank)
    {
        try
        {
            string path = FilePath(player, song);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var data = Read(path);
            var entries = data.performances;
            if (entries.Count == Limit && accuracy <= entries[Limit - 1].accuracy)
            {
                return;
            }

            entries.Add(new Performance { accuracy = accuracy, rank = rank });
            entries.Sort((a, b) => b.accuracy.CompareTo(a.accuracy));
            if (entries.Count > Limit)
            {
                entries.RemoveAt(Limit);
            }

            // Write beside the previous file so an interrupted write cannot truncate it.
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
            }
            else
            {
                File.Move(temporary, path);
            }
            cache[(player, song.Id)] = entries.AsReadOnly();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Could not save song records: {ex.Message}");
        }
    }

    private static string FilePath(string player, SongData song)
    {
        if (song.Id.Length != 64 || !Array.TrueForAll(song.Id.ToCharArray(), Uri.IsHexDigit))
            throw new InvalidDataException("Invalid song ID.");
        return Path.Combine(ProfileManager.Records(player), song.Id + ".json");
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

        data.performances.RemoveAll(p => !(p.accuracy >= 0 && p.accuracy <= 100) || string.IsNullOrEmpty(p.rank));
        data.performances.Sort((a, b) => b.accuracy.CompareTo(a.accuracy));
        if (data.performances.Count > Limit)
        {
            data.performances.RemoveRange(Limit, data.performances.Count - Limit);
        }

        return data;
    }
}
