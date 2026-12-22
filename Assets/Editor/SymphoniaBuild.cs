using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SymphoniaBuild
{
    [MenuItem("Build/Symphonia Windows x64 Development")]
    public static void WindowsDevelopment()
    {
        if (Application.isBatchMode)
            typeof(EditorApplication).Assembly.GetType("UnityEditor.SyncVS")?
                .GetMethod("SyncSolution", System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
                    null, System.Type.EmptyTypes, null)?.Invoke(null, null);

        SongLibrary.Refresh();
        Debug.Log($"Symphonia library: {SongLibrary.Songs.Count} songs");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/Windows/Symphonia.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception($"Windows build failed: {report.summary.totalErrors} errors");
    }
}
