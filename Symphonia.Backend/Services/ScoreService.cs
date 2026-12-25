using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using Symphonia.Backend.Data;
using Symphonia.Backend.DTOs;
using Symphonia.Backend.Models;

namespace Symphonia.Backend.Services;

/// <summary>Combines a validated local batch with the player's saved records for one song.</summary>
public sealed class ScoreService(AppDbContext db)
{
    private const int Limit = 10;

    // The controller supplies the authenticated JWT subject. Null means the account no longer exists.
    public async Task<ScoreSyncResponse?> SyncAsync(
        Guid userId, ScoreSyncRequest request, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Lock the account before reading scores. This also serializes two first-time
        // uploads when there are no existing score rows to lock.
        var account = await db.Database.SqlQuery<int>(
            $"SELECT 1 AS `Value` FROM users WHERE id = UUID_TO_BIN({userId.ToString("D")}) FOR UPDATE")
            .ToListAsync(cancellationToken);
        if (account.Count == 0) return null;

        var saved = await db.Scores
            .Where(s => s.UserId == userId && s.SongId == request.SongId)
            .ToListAsync(cancellationToken);
        var best = Merge(userId, request, saved);

        // Update counters in the same account-locked transaction as the top ten.
        if (request.Statistics != null || request.Legacy is { Length: > 0 })
        {
            var table = db.Set<SongStatistics>();
            var stats = await table.FindAsync([userId, request.SongId], cancellationToken);
            if (stats == null)
            {
                stats = new SongStatistics { UserId = userId, SongId = request.SongId };
                table.Add(stats);
            }
            if (request.Legacy is { Length: > 0 })
                stats.Import(request.Legacy.Select(p => Calculate(userId, request.SongId, p)));
            if (request.Statistics != null) stats.Merge(request.Statistics);
        }

        // Only write changes. Replaying the same batch leaves the database untouched.
        db.Scores.RemoveRange(saved.ExceptBy(best.Select(s => s.Id), s => s.Id));
        db.Scores.AddRange(best.ExceptBy(saved.Select(s => s.Id), s => s.Id));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            // A UUID already belongs to another song or player. Never overwrite it.
            throw new ScoreConflictException(ex);
        }

        await transaction.CommitAsync(cancellationToken);
        return new ScoreSyncResponse(request.SongId, best.Select(s => new ScoreResponse(
            s.Id, s.PerfectCount, s.GreatCount, s.GoodCount, s.MissCount,
            s.MaxCombo, s.Accuracy, s.Grade, s.PlayedAt)).ToArray());
    }

    internal static Score[] Merge(Guid userId, ScoreSyncRequest request, IEnumerable<Score> saved)
    {
        // Existing records win on UUID retries. Different plays with equal accuracy are valid.
        return saved.Concat(request.Scores.Select(s => Calculate(userId, request.SongId, s)))
            .DistinctBy(s => s.Id)
            .OrderByDescending(s => s.Accuracy)
            .ThenBy(s => s.PlayedAt)
            .ThenBy(s => s.Id)
            .Take(Limit)
            .ToArray();
    }

    private static Score Calculate(Guid userId, string songId, ScoreSubmission play)
    {
        // Match RhythmJudge's completed-play formula. Misses count toward the denominator.
        long total = (long)play.PerfectCount + play.GreatCount + play.GoodCount + play.MissCount;
        double accuracy = (100d * play.PerfectCount + 80d * play.GreatCount + 50d * play.GoodCount) / total;
        string grade = accuracy switch
        {
            >= 95 => "S",
            >= 90 => "A",
            >= 80 => "B",
            >= 70 => "C",
            _ => "D"
        };

        // Match DATETIME(3) precision before sorting, so ties remain stable after a reload.
        var ticks = play.PlayedAt.Ticks;
        return new Score
        {
            Id = play.Id,
            UserId = userId,
            SongId = songId,
            PerfectCount = play.PerfectCount,
            GreatCount = play.GreatCount,
            GoodCount = play.GoodCount,
            MissCount = play.MissCount,
            MaxCombo = play.MaxCombo,
            Accuracy = accuracy,
            Grade = grade,
            PlayedAt = new DateTime(ticks - ticks % TimeSpan.TicksPerMillisecond, DateTimeKind.Utc)
        };
    }
}

public sealed class ScoreConflictException(Exception inner)
    : Exception("Performance ID is already in use.", inner);
