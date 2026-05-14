using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GameState : MonoBehaviour
{
    public static GameState Instance { get; private set; }

    [Header("Lives")]
    public int maxLives = 3;
    public int lives;

    [Header("Stats")]
    public int collisions;
    public int coinsCollected;
    public float levelTime;
    public float timeLimit = 12f;

    [Header("Win Condition")]
    public int targetCoins = 5;

    [Header("Player")]
    public string playerLogin = "Player";

    [Header("Record")]
    public int bestCoins;
    public float bestTime;
    public int maxRecords = 10;

    public event Action OnLose;
    public event Action<string> OnLoseWithReason;
    public event Action<string> OnWin;

    private readonly List<RecordEntry> _records = new List<RecordEntry>();

    private string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Load();
        ResetRun();
    }

    void Update()
    {
        levelTime += Time.deltaTime;

        if (levelTime >= timeLimit)
        {
            Lose("Час вийшов");
        }
    }

    public void ResetRun()
    {
        lives = maxLives;
        collisions = 0;
        coinsCollected = 0;
        levelTime = 0f;
    }

    public void SetPlayerLogin(string login)
    {
        if (!string.IsNullOrWhiteSpace(login))
        {
            playerLogin = login.Trim();
        }
    }

    public void AddCoin()
    {
        coinsCollected++;

        if (targetCoins > 0 && coinsCollected >= targetCoins)
        {
            Win("Рівень завершено");
        }
    }

    public void HitTrap()
    {
        collisions++;
        lives--;

        if (lives <= 0)
        {
            Lose("Життя закінчились");
        }
    }

    public void CompleteLevel(string reason)
    {
        Win(string.IsNullOrWhiteSpace(reason) ? "Рівень завершено" : reason);
    }

    private void Lose(string reason)
    {
        Debug.Log($"Програш: {reason}");
        OnLose?.Invoke();
        OnLoseWithReason?.Invoke(reason);
        RegisterRecord(false);
    }

    private void Win(string reason)
    {
        Debug.Log($"Перемога: {reason}");
        OnWin?.Invoke(reason);
        RegisterRecord(true);
    }

    private void RegisterRecord(bool won)
    {
        var record = new RecordEntry
        {
            login = string.IsNullOrWhiteSpace(playerLogin) ? "Player" : playerLogin,
            coins = coinsCollected,
            time = levelTime,
            won = won,
            date = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        };

        _records.Add(record);
        _records.Sort(CompareRecords);

        if (_records.Count > maxRecords)
        {
            _records.RemoveRange(maxRecords, _records.Count - maxRecords);
        }

        UpdateBestFromRecords();
        Save();
    }

    private static int CompareRecords(RecordEntry a, RecordEntry b)
    {
        int coinsCompare = b.coins.CompareTo(a.coins);
        if (coinsCompare != 0) return coinsCompare;
        return a.time.CompareTo(b.time);
    }

    private void UpdateBestFromRecords()
    {
        if (_records.Count == 0)
        {
            bestCoins = 0;
            bestTime = 0f;
            return;
        }

        bestCoins = _records[0].coins;
        bestTime = _records[0].time;
    }

    public IReadOnlyList<RecordEntry> GetRecords()
    {
        return _records;
    }

    void OnApplicationQuit()
    {
        Save();
    }

    public void Save()
    {
        var data = new SaveData
        {
            bestCoins = bestCoins,
            bestTime = bestTime,
            records = _records
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);
    }

    public void Load()
    {
        if (!File.Exists(SavePath)) return;

        string json = File.ReadAllText(SavePath);
        var data = JsonUtility.FromJson<SaveData>(json);

        if (data != null)
        {
            bestCoins = data.bestCoins;
            bestTime = data.bestTime;

            _records.Clear();
            if (data.records != null && data.records.Count > 0)
            {
                _records.AddRange(data.records);
                _records.Sort(CompareRecords);
                UpdateBestFromRecords();
            }
        }
    }

    [Serializable]
    public class SaveData
    {
        public int bestCoins;
        public float bestTime;
        public List<RecordEntry> records;
    }

    [Serializable]
    public class RecordEntry
    {
        public string login;
        public int coins;
        public float time;
        public bool won;
        public string date;
    }
}
