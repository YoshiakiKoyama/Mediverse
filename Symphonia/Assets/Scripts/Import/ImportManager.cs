using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Validates a local song, previews it and publishes a complete folder to the library.</summary>
public sealed class ImportManager : MonoBehaviour
{
    [Header("Import form")]
    [SerializeField] private ImportUI importUI;

    private SongData draft;
    private byte[] midiBytes;
    private byte[] imageBytes;
    private string imageFile = "";
    private Texture2D image;
    private MidiAudioPlayer player;
    private double previewOrigin;
    internal bool IsPreviewing => isPreviewing;
    private bool resumeMusic;
    private bool isPreviewing;
    private bool isLeaving;

    private void Start()
    {
        player = MenuMusicManager.Instance.CreatePlayer(gameObject);
    }

    private void Update()
    {
        if (!isPreviewing)
        {
            return;
        }

        if (AudioSettings.dspTime >= previewOrigin + draft.Duration + MidiAudioPlayer.ReleaseSeconds)
        {
            StopPreview();
            return;
        }

        player.Tick(previewOrigin, SettingsManager.MenuMusicVolume);
    }

    private void OnDisable()
    {
        player?.Stop();
        isPreviewing = false;
        ResumeMusic();
    }

    private void ResumeMusic()
    {
        var music = MenuMusicManager.Instance;
        if (resumeMusic && music && music.IsPaused) music.TogglePause();
        resumeMusic = false;
    }

    private void OnDestroy()
    {
        if (image)
        {
            Destroy(image);
        }
    }

    public void SelectMidi() => PickFile(true);

    public void SelectImage() => PickFile(false);

    public void RemoveImage()
    {
        ReplaceImage(null, null, "");
        importUI.ShowStatus("");
    }

    /// <summary>Auditions the draft using menu samples without putting it in shuffle history.</summary>
    public void TogglePreview()
    {
        if (isPreviewing)
        {
            StopPreview();
            return;
        }

        if (!ValidatePreview(out double seconds))
        {
            return;
        }

        importUI.ShowStatus("");
        var music = MenuMusicManager.Instance;
        resumeMusic = music.CurrentSong != null && !music.IsPaused;
        if (resumeMusic) music.TogglePause();
        player.Prepare(draft.Notes);
        previewOrigin = AudioSettings.dspTime - seconds;
        player.Tick(previewOrigin, SettingsManager.MenuMusicVolume, resuming: seconds > 0);
        isPreviewing = true;
        importUI.SetPreviewing(true);
    }

    public void ImportSong()
    {
        if (isLeaving || !ValidatePreview(out double seconds))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(importUI.Title))
        {
            importUI.ShowStatus("Enter a song title.", true);
            return;
        }

        StopPreview();
        try
        {
            // Check again in case a folder was added while the form was open.
            SongLibrary.CheckExternalChanges();
            RejectDuplicate(draft.Id);
            var metadata = importUI.ReadMetadata(seconds, imageFile);
            SaveSong(metadata);
            draft = null;
            midiBytes = null;
            RemoveImage();
            importUI.ResetForm();
            importUI.ShowStatus($"Imported {metadata.title}");
        }
        catch (Exception ex)
        {
            importUI.ShowStatus(ex.Message, true);
        }
    }

    public void Back()
    {
        if (isLeaving)
        {
            return;
        }

        isLeaving = true;
        StopPreview();
        SceneManager.LoadSceneAsync("MainMenuScene");
    }

    private void PickFile(bool isMidi)
    {
        if (isLeaving)
        {
            return;
        }

        StopPreview();
        try
        {
            string path = WindowsFilePicker.Open(isMidi);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            if (isMidi)
            {
                LoadMidi(path);
            }
            else
            {
                LoadImage(path);
            }

            importUI.ShowStatus("");
        }
        catch (Exception ex)
        {
            importUI.ShowStatus(ex.Message, true);
        }
    }

    private void LoadMidi(string path)
    {
        // Legacy Unity exports are accepted here only. Saving uses the SongMetadata default.
        if (!SongLibrary.IsMidi(path) && !path.EndsWith(".mid.bytes", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Select a .mid, .midi or .mid.bytes file.");
        }

        byte[] bytes = File.ReadAllBytes(path);
        string id = SongData.CalculateId(bytes);
        RejectDuplicate(id);
        string title = Regex.Replace(Path.GetFileName(path), @"\.midi?(\.bytes)?$", "", RegexOptions.IgnoreCase);
        var metadata = new SongMetadata { title = title };
        try
        {
            draft = new SongData(id, metadata, path, null, bytes, null);
        }
        catch (Exception ex)
        {
            throw new InvalidDataException("Invalid MIDI file or no playable piano notes.", ex);
        }

        // Keep the exact bytes validated above even if the selected file changes later.
        midiBytes = bytes;
        importUI.ShowSong(draft);
    }

    private void LoadImage(string path)
    {
        if (!SongLibrary.IsImage(path))
        {
            throw new InvalidDataException("Select a PNG, JPG or JPEG image.");
        }

        byte[] bytes = File.ReadAllBytes(path);
        string extension = Path.GetExtension(path).ToLowerInvariant();
        bool isPng = bytes.Length >= 8 && bytes[0] == 137 && bytes[1] == 80 && bytes[2] == 78 && bytes[3] == 71;
        bool isJpeg = bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
        if (extension == ".png" ? !isPng : !isJpeg)
        {
            throw new InvalidDataException("The image does not match its file extension.");
        }

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(bytes, true))
        {
            Destroy(texture);
            throw new InvalidDataException("Cannot decode this image.");
        }

        ReplaceImage(texture, bytes, "background" + extension);
    }

    private void ReplaceImage(Texture2D texture, byte[] bytes, string file)
    {
        if (image)
        {
            Destroy(image);
        }

        image = texture;
        imageBytes = bytes;
        imageFile = file;
        importUI.SetImage(image);
    }

    private bool ValidatePreview(out double seconds)
    {
        seconds = 0;
        if (draft == null)
        {
            importUI.ShowStatus("Select a MIDI file first.", true);
            return false;
        }

        if (!importUI.TryGetPreviewTime(out seconds) || !(seconds >= 0 && seconds < draft.Duration))
        {
            importUI.ShowStatus($"Enter a preview time from 0 to less than {draft.Duration:0.###} seconds.", true);
            return false;
        }

        return true;
    }

    internal void StopForHeader()
    {
        resumeMusic = false;
        if (isPreviewing) StopPreview();
    }

    private void StopPreview()
    {
        player?.Stop();
        isPreviewing = false;
        importUI.SetPreviewing(false);
        ResumeMusic();
    }

    private static void RejectDuplicate(string id)
    {
        var existing = SongLibrary.Find(id);
        if (existing != null)
        {
            throw new InvalidOperationException($"MIDI already imported as {existing.Title}.");
        }
    }

    private static string AvailableFolder(string title)
    {
        string name = string.Join("_", title.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
        if (name.Length > 80)
        {
            name = name.Substring(0, char.IsHighSurrogate(name[79]) ? 79 : 80).TrimEnd(' ', '.');
        }

        // Windows reserves device names. Unity also treats certain folder names specially.
        if (name.Length == 0 || name.StartsWith(".") || name.EndsWith("~") ||
            Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)", RegexOptions.IgnoreCase) ||
            Regex.IsMatch(name, @"^(Editor|Resources|StreamingAssets|Plugins)$", RegexOptions.IgnoreCase))
        {
            name = "Song " + name.TrimEnd('~');
        }

        string path = Path.Combine(SongLibrary.ImportedRoot, name.Trim());
        string candidate = path;
        for (int suffix = 2; Directory.Exists(candidate) || File.Exists(candidate); suffix++)
        {
            candidate = $"{path} ({suffix})";
        }

        return candidate;
    }

    private void SaveSong(SongMetadata metadata)
    {
        Directory.CreateDirectory(SongLibrary.ImportedRoot);
        string destination = AvailableFolder(metadata.title);
        // Stage on the same volume, outside the library. Directory.Move never replaces a song.
        string staging = Path.Combine(Path.GetDirectoryName(SongLibrary.ImportedRoot), ".import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        string ownedFolder = staging;
        try
        {
            File.WriteAllBytes(Path.Combine(staging, metadata.midiFile), midiBytes);
            if (imageBytes != null)
            {
                File.WriteAllBytes(Path.Combine(staging, metadata.backgroundFile), imageBytes);
            }

            File.WriteAllText(Path.Combine(staging, "info.json"), JsonUtility.ToJson(metadata, true));
            Directory.Move(staging, destination);
            ownedFolder = destination;
            SongLibrary.RegisterImport(destination, draft, metadata);
        }
        catch
        {
            // Roll back only files created by this import.
            File.Delete(Path.Combine(ownedFolder, "info.json"));
            File.Delete(Path.Combine(ownedFolder, metadata.midiFile));
            if (imageBytes != null)
            {
                File.Delete(Path.Combine(ownedFolder, metadata.backgroundFile));
            }

            Directory.Delete(ownedFolder);

            throw;
        }
    }
}
