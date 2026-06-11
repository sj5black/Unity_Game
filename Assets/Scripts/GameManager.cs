using System;
using System.Collections.Generic;
using UnityEngine;

public static class GameManager
{
    const string LeaderboardKey = "JumpGame_Leaderboard";

    public static bool IsGameOver { get; private set; }
    public static float ElapsedTime { get; private set; }

    public static event Action<float> GameCleared;
    public static event Action<float> GameFailed;

    public static void ResetGame()
    {
        IsGameOver = false;
        ElapsedTime = 0f;
        Time.timeScale = 1f;
    }

    public static void AddTime(float deltaTime)
    {
        if (IsGameOver || deltaTime <= 0f)
            return;

        ElapsedTime += deltaTime;
    }

    public static void EndGame()
    {
        if (IsGameOver)
            return;

        IsGameOver = true;
        Time.timeScale = 0f;
        RecordTime(ElapsedTime);
        GameCleared?.Invoke(ElapsedTime);
    }

    public static void FailGame()
    {
        if (IsGameOver)
            return;

        IsGameOver = true;
        Time.timeScale = 0f;
        GameFailed?.Invoke(ElapsedTime);
    }

    public static IReadOnlyList<float> GetTopTimes(int count = 3)
    {
        var list = LoadTimes();
        list.Sort();
        if (list.Count > count)
            list = list.GetRange(0, count);
        return list;
    }

    static void RecordTime(float seconds)
    {
        var list = LoadTimes();
        list.Add(seconds);
        list.Sort();
        if (list.Count > 3)
            list = list.GetRange(0, 3);
        SaveTimes(list);
    }

    static List<float> LoadTimes()
    {
        var raw = PlayerPrefs.GetString(LeaderboardKey, string.Empty);
        var list = new List<float>();
        if (string.IsNullOrEmpty(raw))
            return list;

        foreach (var part in raw.Split('|'))
        {
            if (float.TryParse(part, out var value))
                list.Add(value);
        }

        list.Sort();
        return list;
    }

    static void SaveTimes(List<float> list)
    {
        var parts = new string[list.Count];
        for (var i = 0; i < list.Count; i++)
            parts[i] = list[i].ToString("F2");
        PlayerPrefs.SetString(LeaderboardKey, string.Join("|", parts));
        PlayerPrefs.Save();
    }
}
