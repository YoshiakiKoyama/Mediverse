using System;

/// <summary>Descriptive only. Difficulty does not affect gameplay or judgment.</summary>
public enum SongDifficulty
{
    Beginner,
    Easy,
    Normal,
    Hard,
    Expert,
    Master
}

/// <summary>Version one of the editable info.json file. Paths are relative to the song folder.</summary>
[Serializable]
public sealed class SongMetadata
{
    public int version = 1;
    public string title = "";
    public string artist = "";
    public string arranger = "";
    public string difficulty = nameof(SongDifficulty.Normal);
    public string genre = "";
    public double previewTime;
    public string midiFile = "song.mid";
    public string backgroundFile = "";

    public SongDifficulty Difficulty
    {
        get
        {
            if (Enum.TryParse(difficulty, true, out SongDifficulty value) &&
                Enum.IsDefined(typeof(SongDifficulty), value))
            {
                return value;
            }

            return SongDifficulty.Normal;
        }
    }
}
