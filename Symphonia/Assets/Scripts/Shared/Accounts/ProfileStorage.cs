using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

internal sealed class ProfileStorage
{
    [Serializable]
    private sealed class Index
    {
        public string activePlayerId;
        public List<string> profileIds = new();
    }

    private readonly string root;
    private readonly string legacy;
    private string IndexPath => Path.Combine(root, "profiles.json");

    internal ProfileStorage(string persistentPath)
    {
        root = Path.Combine(persistentPath, "Profiles");
        legacy = Path.Combine(persistentPath, "SaveData", "SongRecords");
        Directory.CreateDirectory(root);
    }

    private string Folder(string id)
    {
        if (!Guid.TryParseExact(id, "D", out var guid) || guid.ToString("D") != id)
            throw new ArgumentException("Invalid local player ID.");
        return Path.Combine(root, id);
    }

    internal string Records(string id) => Path.Combine(Folder(id), "SongRecords");

    private static void Write(string path, object value)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(value, true));
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);
    }

    private static T Read<T>(string path, Predicate<T> valid) where T : class
    {
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            if (!File.Exists(candidate)) continue;
            try
            {
                var value = JsonUtility.FromJson<T>(File.ReadAllText(candidate));
                if (value != null && valid(value)) return value;
            }
            catch (ArgumentException) { /* Try the last committed backup. */ }
            Debug.LogWarning("Ignoring invalid profile data: " + candidate);
        }
        return null;
    }

    internal byte[] Photo(PlayerProfile profile)
    {
        if (!Guid.TryParseExact(profile.AvatarId, "N", out var avatar)) return null;
        string path = Path.Combine(Folder(profile.LocalPlayerId), avatar.ToString("N") + ".png");
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    internal void Save(PlayerProfile profile, byte[] photo = null)
    {
        string id = profile.LocalPlayerId;
        Directory.CreateDirectory(Records(id));
        string folder = Folder(id);
        if (photo != null)
        {
            string file = Guid.ParseExact(profile.AvatarId, "N").ToString("N") + ".png";
            File.WriteAllBytes(Path.Combine(folder, file), photo);
        }
        Write(Path.Combine(folder, "profile.json"), profile);

    }

    internal void SaveIndex(IEnumerable<PlayerProfile> profiles, string active)
    {
        var index = new Index { activePlayerId = active };
        foreach (var profile in profiles) index.profileIds.Add(profile.LocalPlayerId);
        Write(IndexPath, index);
    }

    internal List<PlayerProfile> Load(out string active)
    {
        var index = Read<Index>(IndexPath, i => i.profileIds != null && i.profileIds.Contains(i.activePlayerId));
        var profiles = new List<PlayerProfile>();
        // Discover committed profile folders even if the index write was interrupted.
        foreach (string directory in Directory.GetDirectories(root))
        {
            string id = Path.GetFileName(directory);
            if (!Guid.TryParseExact(id, "D", out var guid) || guid.ToString("D") != id) continue;
            var profile = Read<PlayerProfile>(Path.Combine(directory, "profile.json"),
                p => p.LocalPlayerId == id && !string.IsNullOrWhiteSpace(p.Username));
            if (profile != null) profiles.Add(profile);
        }
        profiles.Sort((a, b) => string.CompareOrdinal(a.CreatedAt, b.CreatedAt));
        var guest = profiles.Find(p => p.DefaultGuest);
        if (guest == null)
        {
            guest = new PlayerProfile("Guest", "default", true);
            Save(guest);
            profiles.Insert(0, guest);
        }
        Migrate(guest);
        active = profiles.Exists(p => p.LocalPlayerId == index?.activePlayerId)
            ? index.activePlayerId : guest.LocalPlayerId;
        SaveIndex(profiles, active);
        return profiles;
    }

    private void Migrate(PlayerProfile guest)
    {
        string marker = Path.Combine(root, "legacy-records.migrated");
        if (File.Exists(marker)) return;
        string destination = Records(guest.LocalPlayerId);
        Directory.CreateDirectory(destination);
        if (Directory.Exists(legacy))
        {
            foreach (string source in Directory.GetFiles(legacy, "*.json"))
            {
                string target = Path.Combine(destination, Path.GetFileName(source));
                if (File.Exists(target)) continue;
                // Never replace a newer Guest score when resuming a partial migration.
                string temp = target + ".migrating";
                File.Copy(source, temp, true);
                File.Move(temp, target);
            }
        }
        File.WriteAllText(marker, guest.LocalPlayerId);
    }
}
