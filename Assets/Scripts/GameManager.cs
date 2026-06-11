using System;
using System.Collections.Generic;
using UnityEngine;

public static class GameManager
{
    const string LeaderboardKey = "JumpGame_Leaderboard_Altitude";

    public const float MaxHealth = 100f;
    public const float BaseHealthDrainPerSecond = 4.8f;
    public const float AltitudeDrainBonus = 0.028f;

    public static bool IsGameOver { get; private set; }
    public static float StartAltitudeY { get; private set; }
    public static float CurrentAltitude { get; private set; }
    public static float MaxAltitudeReached { get; private set; }
    public static float CurrentHealth { get; private set; } = MaxHealth;

    public static event Action<float> GameCleared;
    public static event Action<float> GameFailed;
    public static event Action<float, float> HealthChanged;
    public static event Action<float> AltitudeChanged;

    public static void ResetGame()
    {
        IsGameOver = false;
        StartAltitudeY = 0f;
        CurrentAltitude = 0f;
        MaxAltitudeReached = 0f;
        CurrentHealth = MaxHealth;
        Time.timeScale = 1f;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        AltitudeChanged?.Invoke(CurrentAltitude);
    }

    public static void SetStartAltitude(float worldY)
    {
        StartAltitudeY = worldY;
        CurrentAltitude = 0f;
        MaxAltitudeReached = 0f;
        AltitudeChanged?.Invoke(CurrentAltitude);
    }

    public static void UpdateAltitude(float playerWorldY)
    {
        if (IsGameOver)
            return;

        CurrentAltitude = playerWorldY - StartAltitudeY;
        if (CurrentAltitude > MaxAltitudeReached)
            MaxAltitudeReached = CurrentAltitude;

        AltitudeChanged?.Invoke(CurrentAltitude);
    }

    public static float GetHealthDrainPerSecond()
    {
        return BaseHealthDrainPerSecond + Mathf.Max(0f, CurrentAltitude) * AltitudeDrainBonus;
    }

    public static void DrainHealth(float deltaTime)
    {
        if (IsGameOver || deltaTime <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - GetHealthDrainPerSecond() * deltaTime);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if (CurrentHealth <= 0f)
            FailGame();
    }

    public static bool RestoreHealth(float amount)
    {
        if (IsGameOver || amount <= 0f || CurrentHealth >= MaxHealth)
            return false;

        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        return true;
    }

    public static void EndGame()
    {
        if (IsGameOver)
            return;

        IsGameOver = true;
        Time.timeScale = 0f;
        RecordAltitude(MaxAltitudeReached);
        GameCleared?.Invoke(MaxAltitudeReached);
    }

    public static void FailGame()
    {
        if (IsGameOver)
            return;

        IsGameOver = true;
        Time.timeScale = 0f;
        RecordAltitude(MaxAltitudeReached);
        GameFailed?.Invoke(MaxAltitudeReached);
    }

    public static IReadOnlyList<float> GetTopAltitudes(int count = 3)
    {
        var list = LoadAltitudes();
        list.Sort((a, b) => b.CompareTo(a));
        if (list.Count > count)
            list = list.GetRange(0, count);
        return list;
    }

    static void RecordAltitude(float altitude)
    {
        var list = LoadAltitudes();
        list.Add(altitude);
        list.Sort((a, b) => b.CompareTo(a));
        if (list.Count > 3)
            list = list.GetRange(0, 3);
        SaveAltitudes(list);
    }

    static List<float> LoadAltitudes()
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

        return list;
    }

    static void SaveAltitudes(List<float> list)
    {
        var parts = new string[list.Count];
        for (var i = 0; i < list.Count; i++)
            parts[i] = list[i].ToString("F1");
        PlayerPrefs.SetString(LeaderboardKey, string.Join("|", parts));
        PlayerPrefs.Save();
    }
}
