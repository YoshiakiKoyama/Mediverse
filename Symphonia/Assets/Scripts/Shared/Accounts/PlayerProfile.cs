using System;
using UnityEngine;

/// <summary>Local identity. An empty account ID means this profile is offline.</summary>
[Serializable]
public sealed class PlayerProfile
{
    [SerializeField] private string localPlayerId;
    [SerializeField] private string accountId = "";
    [SerializeField] private string username;
    [SerializeField] private string avatarId;
    [SerializeField] private string createdAt;
    [SerializeField] private string lastPlayedAt;
    [SerializeField] private bool defaultGuest;

    public string LocalPlayerId => localPlayerId;
    public string AccountId => accountId;
    public bool IsGuest => string.IsNullOrEmpty(accountId);
    public string Username => username;
    public string AvatarId => avatarId;
    public string CreatedAt => createdAt;
    public string LastPlayedAt => lastPlayedAt;
    internal bool DefaultGuest => defaultGuest;

    internal PlayerProfile(string name, string avatar, bool isDefault = false, Guid? onlineId = null)
    {
        // Unity serializes the canonical UUID text. Guests have no server identity.
        accountId = onlineId?.ToString("D") ?? "";
        localPlayerId = Guid.NewGuid().ToString("D");
        createdAt = DateTime.UtcNow.ToString("O");
        lastPlayedAt = createdAt;
        defaultGuest = isDefault;
        SetDetails(name, avatar);
    }

    private void SetDetails(string name, string avatar)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Enter a profile name.", nameof(name));
        username = name.Trim();
        avatarId = string.IsNullOrWhiteSpace(avatar) ? "default" : avatar.Trim();
    }

    internal PlayerProfile Updated(string name, string avatar, bool played)
    {
        var copy = (PlayerProfile)MemberwiseClone();
        copy.SetDetails(name, avatar);
        if (played) copy.lastPlayedAt = DateTime.UtcNow.ToString("O");
        return copy;
    }
}
