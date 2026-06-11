#if UNITY_EDITOR
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class GenerateGameAudioMenu
{
    [MenuItem("Jump Game/Generate Game Audio")]
    public static void Generate()
    {
        var script = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/generate_game_audio.py"));
        if (!File.Exists(script))
        {
            EditorUtility.DisplayDialog("Jump Game", "generate_game_audio.py 를 찾을 수 없습니다.", "OK");
            return;
        }

        var start = new ProcessStartInfo
        {
            FileName = "python",
            Arguments = $"\"{script}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(script)
        };

        using var process = Process.Start(start);
        process?.WaitForExit();
        AssetDatabase.Refresh();
        UnityEngine.Debug.Log("게임 오디오 재생성 완료 (Assets/Resources/Audio)");
    }
}
#endif
