namespace Symphonia.Backend.DTOs;

/// <summary>Wrap the array in an object so Unity can read it with JsonUtility.</summary>
public sealed record ScoreSyncResponse(string SongId, ScoreResponse[] Scores, bool StatisticsSupported = true);

/// <summary>A personal record with server-calculated accuracy and grade.</summary>
public sealed record ScoreResponse(
    Guid Id,
    int PerfectCount,
    int GreatCount,
    int GoodCount,
    int MissCount,
    int MaxCombo,
    double Accuracy,
    string Grade,
    DateTime PlayedAt);
