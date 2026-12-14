using System;
using UnityEngine;

/// <summary>
/// Прогресс прохождения: открытые уровни, текущий уровень для «Продолжить»
/// и отметки о пройденных уровнях. Хранится в PlayerPrefs.
/// </summary>
public static class ProgressStore
{
    public const int LevelCount = 5;

    private const string UnlockedKey = "progress.unlocked";
    private const string CurrentKey = "progress.current";
    private const string CompletedKey = "progress.completed";
    private const string HasSaveKey = "progress.hasSave";

    /// <summary>Вызывается после сохранения, сброса или завершения уровня.</summary>
    public static event Action Changed;

    private static bool _loaded;
    private static int _unlocked = 1;
    private static int _current = 1;
    private static int _completed;
    private static bool _hasProgress;

    /// <summary>Наибольший открытый уровень (1..LevelCount).</summary>
    public static int UnlockedLevel
    {
        get { EnsureLoaded(); return _unlocked; }
    }

    /// <summary>Уровень, который загрузит кнопка «Продолжить».</summary>
    public static int CurrentLevel
    {
        get { EnsureLoaded(); return _current; }
    }

    public static bool HasProgress
    {
        get { EnsureLoaded(); return _hasProgress; }
    }

    public static int CompletedCount
    {
        get
        {
            EnsureLoaded();
            int count = 0;
            for (int i = 1; i <= LevelCount; i++)
                if (IsCompleted(i)) count++;
            return count;
        }
    }

    public static bool IsUnlocked(int level)
    {
        EnsureLoaded();
        return level >= 1 && level <= _unlocked;
    }

    public static bool IsCompleted(int level)
    {
        EnsureLoaded();
        return level >= 1 && level <= LevelCount && (_completed & (1 << level)) != 0;
    }

    /// <summary>Начать новую игру: прогресс сбрасывается, открыт первый уровень.</summary>
    public static void StartNewGame()
    {
        _unlocked = 1;
        _current = 1;
        _completed = 0;
        _hasProgress = true;
        _loaded = true;
        Save();
        Changed?.Invoke();
    }

    /// <summary>Запомнить уровень, на который игрок переходит (для «Продолжить»).</summary>
    public static void SaveCurrentLevel(int level)
    {
        EnsureLoaded();
        if (level < 1 || level > LevelCount) return;

        _current = level;
        _hasProgress = true;
        Save();
        Changed?.Invoke();
    }

    /// <summary>Отметить уровень пройденным и открыть следующий.</summary>
    public static void CompleteLevel(int level)
    {
        EnsureLoaded();
        if (level < 1 || level > LevelCount) return;

        _completed |= 1 << level;
        if (level < LevelCount)
            _unlocked = Mathf.Max(_unlocked, level + 1);
        else
            _unlocked = LevelCount;

        _hasProgress = true;
        Save();
        Changed?.Invoke();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(UnlockedKey);
        PlayerPrefs.DeleteKey(CurrentKey);
        PlayerPrefs.DeleteKey(CompletedKey);
        PlayerPrefs.DeleteKey(HasSaveKey);
        PlayerPrefs.Save();

        _unlocked = 1;
        _current = 1;
        _completed = 0;
        _hasProgress = false;
        _loaded = true;

        Changed?.Invoke();
    }

    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        _unlocked = Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, LevelCount);
        _current = Mathf.Clamp(PlayerPrefs.GetInt(CurrentKey, 1), 1, LevelCount);
        _completed = PlayerPrefs.GetInt(CompletedKey, 0);
        _hasProgress = PlayerPrefs.GetInt(HasSaveKey, 0) == 1;
    }

    private static void Save()
    {
        PlayerPrefs.SetInt(UnlockedKey, _unlocked);
        PlayerPrefs.SetInt(CurrentKey, _current);
        PlayerPrefs.SetInt(CompletedKey, _completed);
        PlayerPrefs.SetInt(HasSaveKey, _hasProgress ? 1 : 0);
        PlayerPrefs.Save();
    }
}
