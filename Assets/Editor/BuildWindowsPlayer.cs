#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWindowsPlayer
{
    const string BuildFolder = "Builds/Windows";
    const string ExeName = "JumpGame.exe";

    [MenuItem("Jump Game/Build Windows (.exe)")]
    public static void BuildFromMenu() => Build();

    public static void Build()
    {
        var scenes = EditorBuildSettings.scenes;
        var scenePaths = new string[scenes.Length];
        for (var i = 0; i < scenes.Length; i++)
            scenePaths[i] = scenes[i].path;

        if (scenePaths.Length == 0 || string.IsNullOrEmpty(scenePaths[0]))
        {
            Debug.LogError("빌드할 씬이 Editor Build Settings에 없습니다.");
            return;
        }

        var outputDir = Path.Combine(Path.GetDirectoryName(Application.dataPath)!, BuildFolder);
        Directory.CreateDirectory(outputDir);
        var location = Path.Combine(outputDir, ExeName);

        var options = new BuildPlayerOptions
        {
            scenes = scenePaths,
            locationPathName = location,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
            Debug.Log($"빌드 완료: {location}");
        else
            Debug.LogError($"빌드 실패: {report.summary.result}");
    }
}
#endif
