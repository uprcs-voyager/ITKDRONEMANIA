using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;




public enum GameMode
{
    TimeAttack,
    FreeRoam
}

[System.Serializable]
public class LeaderboardEntry
{
    public float timeRemaining;  // Sisa waktu pas finish
    public int score;           // skor akhir
    public string timestamp;     // Jam pencapaian (misal: 22:45)
}

[System.Serializable]
public class LeaderboardSaveData
{
    public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static GameMode SelectedMode = GameMode.TimeAttack;


    private const string LeaderboardPrefsKey = "ITKDM_Leaderboard_V1";
    private static List<LeaderboardEntry> leaderboardData;
    private static bool isLeaderboardLoaded = false;

    public static List<LeaderboardEntry> LeaderboardData
    {
        get
        {
            if (!isLeaderboardLoaded)
            {
                LoadLeaderboard();
            }
            return leaderboardData;
        }
    }

    [Header("Pengaturan Time Attack")]
    [SerializeField] private float timeLimitSeconds = 60f;       // Batas waktu awal 60 detik
    [SerializeField] private float extraTimePerCheckpoint = 5f;  // Bonus waktu per ring (+5 detik)
    [SerializeField] private int scorePerSecondRemaining = 100;

    [Header("Pengaturan Free Roam")]
    [Tooltip("Layer rintangan yang akan dihilangkan pada mode Free Roam (otomatis mendeteksi layer 'Obstacle' jika dibiarkan Nothing)")]
    [SerializeField] private LayerMask obstacle2Layer;

    private float timeRemaining;
    private int totalCheckpoints;
    private int passedCheckpoints;

    // Progres Collectibles (Khusus Sesi Free Roam - otomatis reset ke 0 setiap sesi baru)
    private readonly HashSet<CollectibleId> collectedInSession = new HashSet<CollectibleId>();
    public int TotalCollectibles { get; private set; } = 0;
    public int CollectedCount => collectedInSession.Count;

    // Telemetri & Statistik 
    private FPVRacingDrone playerDrone;
    private float timeSpent;
    private float accumulatedSpeedTime;

    public bool IsGameActive { get; private set; } = true;
    public bool IsWon { get; private set; } = false;
    public string FailReason { get; private set; } = "";
    public int FinalScore { get; private set; } = 0;

    // on game lose and win 
    public event Action OnGameWonEvent;
    public event Action OnGameLostEvent;

    // Property Publik Telemetri
    public float TimeSpent => timeSpent;
    public float ImpactSpeedKmh { get; private set; } = 0f;
    public float AverageSpeedKmh => timeSpent > 0f ? (accumulatedSpeedTime / timeSpent) : 0f;

    public GameMode CurrentMode => SelectedMode;
    public float TimeRemaining => Mathf.Max(0f, timeRemaining);
    public float TimeLimitSeconds => timeLimitSeconds;
    public int TotalCheckpoints => totalCheckpoints;
    public int PassedCheckpoints => passedCheckpoints;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void Start()
    {

        ProgressionManager.ResetSessionCollectibles();

        float customTime = PlayerPrefs.GetFloat("TimeLimit", 60f);
        timeLimitSeconds = customTime;
        timeRemaining = customTime;

        timeRemaining = timeLimitSeconds;
        timeSpent = 0f;
        accumulatedSpeedTime = 0f;
        playerDrone = FindAnyObjectByType<FPVRacingDrone>();
        // Hitung otomatis semua objek checkpoint yang ada tag "Checkpoint" nya di scene
        GameObject[] checkpoints = GameObject.FindGameObjectsWithTag("Checkpoint");
        FinishLine finish = FindAnyObjectByType<FinishLine>();



        CollectibleItem[] collectibles = FindObjectsByType<CollectibleItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (SelectedMode == GameMode.FreeRoam)
        {
            // ngehilangin semua ring checkpoint
            foreach (var chk in checkpoints)
            {
                chk.SetActive(false);
            }

            //ngehilangin garis finih
            if (finish != null)
            {
                finish.gameObject.SetActive(false);
            }

            SetObstacles2Active(false);

            totalCheckpoints = 0;

            // Reset progres sesi ke 0 dan aktifkan seluruh objek collectibles di map
            collectedInSession.Clear();
            foreach (var item in collectibles)
            {
                item.gameObject.SetActive(true);
            }
            TotalCollectibles = collectibles.Length;
        }
        else
        {
            totalCheckpoints = checkpoints.Length;

            // Sembunyikan collectibles saat mode Time Attack
            foreach (var item in collectibles)
            {
                item.gameObject.SetActive(false);
            }
            TotalCollectibles = 0;
        }
    }


    private void SetObstacles2Active(bool isActive)
    {
        int mask = ResolveObstacle2LayerMask();
        if (mask == 0) return;

        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var obj in allObjects)
        {
            if (!obj.scene.IsValid()) continue;

            if (((1 << obj.layer) & mask) != 0)
            {
                obj.SetActive(isActive);
            }
        }
    }

    private int ResolveObstacle2LayerMask()
    {
        if (obstacle2Layer.value != 0)
        {
            return obstacle2Layer.value;
        }

        for (int i = 0; i < 32; i++)
        {
            if (string.Equals(LayerMask.LayerToName(i), "Obstacle", StringComparison.OrdinalIgnoreCase))
            {
                return 1 << i;
            }
        }

        Debug.LogWarning("[GameManager] Layer 'Obstacle' tidak ditemukan di pengaturan Layers Unity!");
        return 0;
    }

    public void SetTimeLimit(float seconds)
    {
        timeLimitSeconds = seconds;
        timeRemaining = seconds; // Mengubah batas waktu sekaligus mengupdate sisa waktu berjalan
    }

    private void Update()
    {
        // Quick Restart: Tombol R (Keyboard) atau Tombol X/Kotak (Gamepad buttonWest)
        // Diblokir saat sedang membuka Pause Menu (Time.timeScale == 0 && IsGameActive) agar tidak tertekan tidak sengaja
        bool isPaused = IsGameActive && Mathf.Approximately(Time.timeScale, 0f);
        if (!isPaused && IsQuickRestartPressed())
        {
            RestartGame();
            return;
        }

        if (!IsGameActive) return;

        // Akumulasi Waktu Bermain & Kecepatan Rata-Rata
        timeSpent += Time.deltaTime;
        if (playerDrone != null)
        {
            accumulatedSpeedTime += playerDrone.CurrentSpeedKmh * Time.deltaTime;
        }

        // Waktu hanya berkurang pada mode Time Attack
        if (SelectedMode == GameMode.TimeAttack)
        {
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f)
            {
                OnGameLost("WAKTU HABIS!");
            }
        }
    }

    private bool IsQuickRestartPressed()
    {
        bool keyR = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        bool padX = Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;
        return keyR || padX;
    }


    public void RegisterCheckpointPassed()
    {
        if (!IsGameActive || SelectedMode == GameMode.FreeRoam) return;
        passedCheckpoints++;
        timeRemaining += extraTimePerCheckpoint; // TAMBAH EXTRA TIME
    }

    public void RegisterCollectibleFound(CollectibleId id)
    {
        if (!IsGameActive || SelectedMode != GameMode.FreeRoam) return;

        // HashSet mencegah item yang sama terhitung ganda dalam satu sesi
        if (collectedInSession.Add(id))
        {
            // Menyimpan progres secara permanen hanya jika 3/3 collectibles terkumpul dalam 1 sesi
            bool allCollected = ProgressionManager.RegisterSessionCollectible(id);
        }
    }



    public void CheckFinishLine()
    {
        if (!IsGameActive || SelectedMode == GameMode.FreeRoam) return;

        if (passedCheckpoints >= totalCheckpoints)
        {
            OnGameWon();
        }
        else
        {
            OnGameLost("FINISH GAGAL! Belum melewati semua Ring Checkpoint!");
        }
    }

    public void OnGameWon()
    {


        if (!IsGameActive || SelectedMode == GameMode.FreeRoam) return;

        IsGameActive = false;
        IsWon = true;
        FinalScore = Mathf.RoundToInt(timeRemaining * scorePerSecondRemaining);

        if (SelectedMode == GameMode.TimeAttack && Mathf.Approximately(timeLimitSeconds, 60f))
        {
            LeaderboardEntry newEntry = new LeaderboardEntry
            {
                timeRemaining = timeRemaining,
                score = FinalScore,
                timestamp = DateTime.Now.ToString("HH:mm:ss")
            };

            LeaderboardData.Add(newEntry);

            // urutan skor dari yang tertinggi ke terendah
            LeaderboardData.Sort((a, b) => b.score.CompareTo(a.score));

            // simpan maksimal 10 rekor terbaik aja
            if (LeaderboardData.Count > 10)
            {
                LeaderboardData.RemoveAt(LeaderboardData.Count - 1);
            }
            SaveLeaderboard();
        }
        OnGameWonEvent?.Invoke();
    }

    public void OnGameLost(string reason, float impactSpeed = 0f)
    {
        if (!IsGameActive) return;

        IsGameActive = false;
        IsWon = false;
        FailReason = reason;
        FinalScore = 0;
        ImpactSpeedKmh = impactSpeed;

        OnGameLostEvent?.Invoke();
    }

    public void SetModeAndStart(GameMode mode)
    {
        SelectedMode = mode;
        RestartGame();
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }


    private static void LoadLeaderboard()
    {
        leaderboardData = new List<LeaderboardEntry>();
        isLeaderboardLoaded = true;

        string json = PlayerPrefs.GetString(LeaderboardPrefsKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        try
        {
            LeaderboardSaveData wrapper = JsonUtility.FromJson<LeaderboardSaveData>(json);
            if (wrapper != null && wrapper.entries != null)
            {
                leaderboardData = wrapper.entries;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GameManager] Gagal membaca data leaderboard tersimpan: {ex.Message}");
        }
    }

    private static void SaveLeaderboard()
    {
        if (leaderboardData == null) return;

        LeaderboardSaveData wrapper = new LeaderboardSaveData
        {
            entries = leaderboardData
        };

        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(LeaderboardPrefsKey, json);
        PlayerPrefs.Save();
    }

    [ContextMenu("Reset Saved Leaderboard")]
    public void ResetSavedLeaderboard()
    {
        leaderboardData = new List<LeaderboardEntry>();
        isLeaderboardLoaded = true;
        PlayerPrefs.DeleteKey(LeaderboardPrefsKey);
        PlayerPrefs.Save();
        Debug.Log("[GameManager] Data leaderboard tersimpan berhasil direset.");
    }


}