using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Performance = SongRecordManager.Performance;

/// <summary>One worker per login. Only song IDs wait for retry, never individual plays.</summary>
internal sealed class ScoreSyncManager : MonoBehaviour
{
    [Serializable] private class Submission
    {
        public string id, playedAt;
        public int perfectCount, greatCount, goodCount, missCount, maxCombo;

        public Submission(Performance p)
        {
            id = p.id;
            playedAt = p.playedAt;
            perfectCount = p.perfectCount;
            greatCount = p.greatCount;
            goodCount = p.goodCount;
            missCount = p.missCount;
            maxCombo = p.maxCombo;
        }
    }

    [Serializable] private class Batch { public string songId; public Submission[] scores, legacy; }
    [Serializable] private sealed class ProgressBatch : Batch { public SongRecordManager.DeviceTotals statistics; }
    [Serializable] private class Reply { public bool statisticsSupported = false; public string songId = ""; public List<Performance> scores = null; }

    private static ScoreSyncManager current;
    private readonly HashSet<string> pending = new();
    private string player, token;
    private ApiClient client;
    private bool Active => current == this && ProfileManager.AccessToken == token
        && ProfileManager.Active.LocalPlayerId == player;

    internal static void Begin(ApiClient api)
    {
        if (current) Destroy(current.gameObject);
        current = new GameObject("Score sync").AddComponent<ScoreSyncManager>();
        DontDestroyOnLoad(current.gameObject);
        current.player = ProfileManager.Active.LocalPlayerId;
        current.token = ProfileManager.AccessToken;
        current.client = api;
        current.StartCoroutine(current.Sync());
    }

    internal static void Request(string song)
    {
        if (current && current.Active) current.pending.Add(song);
    }

    private void QueueLibrary()
    {
        foreach (var song in SongLibrary.Songs) Request(song.Id);
    }

    private void OnDestroy() => SongLibrary.Refreshed -= QueueLibrary;

    private IEnumerator Sync()
    {
        SongLibrary.Refreshed += QueueLibrary;
        QueueLibrary();
        // Also recover offline results for songs no longer installed.
        try
        {
            var folder = ProfileManager.Records(player);
            if (Directory.Exists(folder))
                foreach (var file in Directory.GetFiles(folder, "*.json"))
                    Request(Path.GetFileNameWithoutExtension(file));
        }
        catch (IOException ex) { Debug.LogWarning(ex.Message); }

        int delay = 2;
        while (Active)
        {
            if (pending.Count == 0) { yield return null; continue; }
            string song = pending.First();
            pending.Remove(song);
            IReadOnlyList<Performance> local;
            SongRecordManager.SongRecords data;
            try
            {
                local = SongRecordManager.Load(player, song);
                data = SongRecordManager.Snapshot(player, song);
            }
            catch (Exception ex) { Debug.LogWarning(ex.Message); continue; }

            Batch body = data.statistics.plays > 0
                ? new ProgressBatch { statistics = data.statistics } : new Batch();
            body.songId = song;
            body.scores = local.Select(p => new Submission(p)).ToArray();
            body.legacy = data.legacy.Select(p => new Submission(p)).ToArray();
            ApiClient.Response response = default;
            yield return client.Post("/api/scores/sync", body, r => response = r, token);
            if (!Active || response.Status == 401) break;
            if (!response.Success)
            {
                if (response.Status == 0 || response.Status >= 500 || response.Status is 408 or 429)
                {
                    Request(song);
                    yield return new WaitForSecondsRealtime(delay);
                    delay = Math.Min(60, delay * 2);
                }
                else Debug.LogWarning($"Score sync rejected ({response.Status}). Local records kept.");
                continue;
            }

            delay = 2;
            try
            {
                // A new play during the request must survive a stale server response.
                if (!ReferenceEquals(local, SongRecordManager.Load(player, song)))
                {
                    Request(song);
                    continue;
                }
                var reply = response.ReadJson<Reply>();
                var scores = reply?.scores;
                if (reply?.songId != song || scores == null || scores.Count < local.Count || scores.Count > 10
                    || scores.Any(p => !p.Valid()) || scores.Select(p => p.id).Distinct().Count() != scores.Count)
                    throw new InvalidDataException("Invalid score response.");
                if (data.legacy.Count == 0 && local.SequenceEqual(scores)) continue;
                data.performances = scores;
                // Older API builds accept scores but cannot acknowledge a legacy import.
                if (reply.statisticsSupported) data.legacy.Clear();
                SongRecordManager.Save(player, song, data);
            }
            catch (Exception ex) { Debug.LogWarning($"Could not apply score sync: {ex.Message}"); }
        }
        Destroy(gameObject);
    }
}
