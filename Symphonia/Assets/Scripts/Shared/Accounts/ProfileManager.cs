using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

/// <summary>Single active local player shared by every scene, including direct Editor launches.</summary>
public static class ProfileManager
{
    private static ProfileStorage storage;
    private static List<PlayerProfile> profiles;
    private static ReadOnlyCollection<PlayerProfile> view;
    private static string activeId;
    // Keep credentials out of profile.json and PlayerPrefs.
    internal static string AccessToken { get; private set; }
    internal static bool IsSignedIn => !string.IsNullOrEmpty(AccessToken);
    public static event Action ActiveChanged;

    public static IReadOnlyList<PlayerProfile> Profiles
    {
        get { Initialize(); return view; }
    }

    public static PlayerProfile Active
    {
        get { Initialize(); return profiles.Find(p => p.LocalPlayerId == activeId); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        storage = null;
        profiles = null;
        view = null;
        activeId = null;
        AccessToken = null;
        ActiveChanged = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (storage == null) Open(Application.persistentDataPath);
    }

    private static void Open(string path)
    {
        var next = new ProfileStorage(path);
        var loaded = next.Load(out _);
        profiles = loaded;
        view = loaded.AsReadOnly();
        // Offline sessions belong to the original Guest. Leave legacy profiles intact.
        activeId = loaded.Find(player => player.DefaultGuest).LocalPlayerId;
        storage = next;
    }

    internal static byte[] Photo(PlayerProfile player) => storage.Photo(player);

    public static PlayerProfile Create(string username, string avatarId = "default", byte[] photo = null)
    {
        Initialize();
        if (photo != null) avatarId = Guid.NewGuid().ToString("N");
        var profile = new PlayerProfile(username, avatarId);
        storage.Save(profile, photo);
        profiles.Add(profile);
        storage.SaveIndex(profiles, activeId);
        return profile;
    }

    // Keep each account's local scores separate from Guest and other players.
    internal static void SignIn(Guid userId, string username, string token)
    {
        Initialize();
        if (userId == Guid.Empty) throw new ArgumentException("Missing account ID.", nameof(userId));
        var player = profiles.Find(p => p.AccountId == userId.ToString("D"));
        if (player == null)
        {
            player = new PlayerProfile(username, "default", onlineId: userId);
            storage.Save(player);
            profiles.Add(player);
        }
        Switch(player.LocalPlayerId);
        AccessToken = token;
    }

    internal static void SignOut()
    {
        Initialize();
        Switch(profiles.Find(p => p.DefaultGuest).LocalPlayerId);
        AccessToken = null;
    }

    public static void Switch(string localPlayerId)
    {
        Initialize();
        if (activeId == localPlayerId) return;
        if (!profiles.Exists(p => p.LocalPlayerId == localPlayerId))
            throw new ArgumentException("Unknown player profile.", nameof(localPlayerId));
        storage.SaveIndex(profiles, localPlayerId);
        AccessToken = null;
        activeId = localPlayerId;
        ActiveChanged?.Invoke();
    }

    public static void EditActive(string username, string avatarId, byte[] photo = null)
    {
        if (photo != null) avatarId = Guid.NewGuid().ToString("N");
        ReplaceActive(Active.Updated(username, avatarId, false), photo);
        ActiveChanged?.Invoke();
    }

    internal static string BeginPlay()
    {
        try
        {
            var player = Active;
            ReplaceActive(player.Updated(player.Username, player.AvatarId, true));
        }
        catch (Exception ex) { Debug.LogWarning("Could not update player data: " + ex.Message); }
        return activeId;
    }

    private static void ReplaceActive(PlayerProfile updated, byte[] photo = null)
    {
        storage.Save(updated, photo);
        profiles[profiles.FindIndex(p => p.LocalPlayerId == activeId)] = updated;
    }

    internal static string Records(string id)
    {
        Initialize();
        if (!profiles.Exists(p => p.LocalPlayerId == id)) throw new ArgumentException("Unknown player profile.");
        return storage.Records(id);
    }
}
