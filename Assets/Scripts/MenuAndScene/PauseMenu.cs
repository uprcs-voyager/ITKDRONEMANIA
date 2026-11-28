using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement; // buat reload scene (Retry)
using UnityEngine.UI;
using TMPro;                        // Buat TextMeshPro ini buat kata kata di menunya itu 

public class PauseMenu : MonoBehaviour
{
    [Header("UI Containers")]
    public GameObject pausecontainer;
    public GameObject settingscontainer;
    public GameObject sessioncontainer;
    public GameObject personalleaderboardcontainer;
    [SerializeField] private GameObject wincontainer;
    [SerializeField] private GameObject failcontainer;

    [SerializeField] private GameObject pauseFirstSelected;
    [SerializeField] private GameObject settingsFirstSelected;
    [SerializeField] private GameObject sessionFirstSelected;
    [SerializeField] private GameObject leaderboardFirstSelected;
    [SerializeField] private GameObject winFirstSelected;
    [SerializeField] private GameObject failFirstSelected;

    [Header("Post-Win UI Elements")]
    [SerializeField] private TMP_Text winTimeText;
    [SerializeField] private TMP_Text winScoreText;
    [SerializeField] private TMP_Text winAvgSpeedText;

    [Header("Post-Mortem UI Elements")]
    [SerializeField] private TMP_Text failReasonText;
    [SerializeField] private TMP_Text failImpactSpeedText;
    [SerializeField] private TMP_Text failAvgSpeedText;

    [Header("Leaderboard Display")]
    public TextMeshProUGUI leaderboardContentText;

    [Header("Settings Controls")]
    public FPV_OSD fpvOSD;
    public GameObject osdCanvas;
    public Slider timeLimitSlider;
    public Toggle osdToggle;
    public TextMeshProUGUI timeLimitText;

    [Header("OSD Settings")]
    public Slider osdTransparencySlider;
    public TextMeshProUGUI osdTransparencyText;

    private bool hasHandledGameOver = false;
    private Coroutine focusCoroutine;

    private void Update()
    {
        Gamepad pad = Gamepad.current;
        Keyboard kb = Keyboard.current;
        // 1. Jika permainan berakhir (Kalah/Menang), kunci input ESC dan tampilkan UI Game Over
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive)
        {
            if (!hasHandledGameOver)
            {
                HandleGameOverUI();
            }
            // Jika pemain membuka Leaderboard dari layar Win/ Fail, izinkan tombol B / ESC untuk kembali ke layar hasil
            bool gameOverBackPressed = (pad != null && pad.buttonEast.wasPressedThisFrame)
                                    || (kb != null && kb.escapeKey.wasPressedThisFrame);

            if (gameOverBackPressed && IsPanelActive(personalleaderboardcontainer))
            {
                backbutton();
            }

            HandleMouseToGamepadFocusRecovery(pad);
            return; // Menghentikan eksekusi di sini agar tombol ESC tidak bisa membuka pause menu
        }

        // 2. Kontrol Pause & Navigasi Selama Sesi Penerbangan Berlangsung
        bool pauseTogglePressed = (kb != null && kb.escapeKey.wasPressedThisFrame)
                               || (pad != null && pad.startButton.wasPressedThisFrame);

        bool cancelPressed = (pad != null && pad.buttonEast.wasPressedThisFrame);

        if (pauseTogglePressed)
        {
            if (IsInAnySubContainer())
            {
                backbutton();
            }
            else if (IsPanelActive(pausecontainer))
            {
                resumebutton();
            }
            else
            {
                OpenPauseMenu();
            }
        }
        else if (cancelPressed)
        {
            if (IsInAnySubContainer())
            {
                backbutton();
            }
            else if (IsPanelActive(pausecontainer))
            {
                resumebutton();
            }
        }

        HandleMouseToGamepadFocusRecovery(pad);
    }

    private void HandleMouseToGamepadFocusRecovery(Gamepad pad)
    {
        if (pad == null || EventSystem.current == null) return;
        if (EventSystem.current.currentSelectedGameObject != null) return;

        bool padInputDetected = pad.dpad.ReadValue().sqrMagnitude > 0.01f
                             || pad.leftStick.ReadValue().sqrMagnitude > 0.04f
                             || pad.buttonSouth.wasPressedThisFrame;

        if (!padInputDetected) return;

        if (IsPanelActive(settingscontainer)) SetControllerFocus(settingsFirstSelected);
        else if (IsPanelActive(sessioncontainer)) SetControllerFocus(sessionFirstSelected);
        else if (IsPanelActive(personalleaderboardcontainer)) SetControllerFocus(leaderboardFirstSelected);
        else if (IsPanelActive(pausecontainer)) SetControllerFocus(pauseFirstSelected);
        else if (IsPanelActive(wincontainer)) SetControllerFocus(winFirstSelected);
        else if (IsPanelActive(failcontainer)) SetControllerFocus(failFirstSelected);
    }



   

    private void SetControllerFocus(GameObject targetButton)
    {
        if (EventSystem.current == null || targetButton == null) return;

        if (focusCoroutine != null)
        {
            StopCoroutine(focusCoroutine);
        }
        focusCoroutine = StartCoroutine(SelectButtonNextFrame(targetButton));
    }

    private IEnumerator SelectButtonNextFrame(GameObject targetButton)
    {
        // Tunggu 1 frame agar komponen Selectable di panel yang baru diaktifkan selesai OnEnable()
        // yield return null tetap berjalan meskipun Time.timeScale == 0f
        yield return null;

        if (EventSystem.current != null && targetButton != null && targetButton.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(targetButton);
        }
        focusCoroutine = null;
    }

    private void ClearControllerFocus()
    {
        if (focusCoroutine != null)
        {
            StopCoroutine(focusCoroutine);
            focusCoroutine = null;
        }
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    // ---------------- Helper Panel ----------------

    private void SetAllContainersInactive()
    {
        if (pausecontainer != null) pausecontainer.SetActive(false);
        if (settingscontainer != null) settingscontainer.SetActive(false);
        if (sessioncontainer != null) sessioncontainer.SetActive(false);
        if (personalleaderboardcontainer != null) personalleaderboardcontainer.SetActive(false);
        if (wincontainer != null) wincontainer.SetActive(false);
        if (failcontainer != null) failcontainer.SetActive(false);
    }

    private bool IsInAnySubContainer()
    {
        return IsPanelActive(settingscontainer)
            || IsPanelActive(sessioncontainer)
            || IsPanelActive(personalleaderboardcontainer);
    }

    private static bool IsPanelActive(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }

    private void OpenPauseMenu()
    {
        SetAllContainersInactive();
        if (pausecontainer != null) pausecontainer.SetActive(true);
        Time.timeScale = 0f;
        SetControllerFocus(pauseFirstSelected);
    }

    private void Start()

    {
        SetAllContainersInactive();
        if (wincontainer != null) wincontainer.SetActive(false);
        if (failcontainer != null) failcontainer.SetActive(false);

        //ngeload dan sinkronkan nilai Transparansi OSD
        float savedAlpha = PlayerPrefs.GetFloat("OSD_Alpha", 0.80f);

        if (osdTransparencySlider != null)
        {
            float sliderValue = osdTransparencySlider.maxValue > 1f ? savedAlpha * 100f : savedAlpha;
            osdTransparencySlider.value = sliderValue;
        }

        if (osdTransparencyText != null)
        {
            osdTransparencyText.text = Mathf.RoundToInt(savedAlpha * 100f) + "%";
        }

        if (fpvOSD != null)
        {
            fpvOSD.SetOSDAlpha(savedAlpha);
        }

        // 2. Load & Sync OSD Toggle
        bool isOsdEnabled = PlayerPrefs.GetInt("OSD_Enabled", 1) == 1;
        if (osdToggle != null)
        {
            osdToggle.isOn = isOsdEnabled;
        }
        if (fpvOSD != null)
        {
            fpvOSD.enabled = isOsdEnabled;
        }

        // 3. Load & Sync Time Limit
        float savedTimeLimit = PlayerPrefs.GetFloat("TimeLimit", 60f);
        if (timeLimitSlider != null)
        {
            timeLimitSlider.value = savedTimeLimit;
        }
        if (timeLimitText != null)
        {
            timeLimitText.text = "Time Limit: " + savedTimeLimit.ToString("0") + " s";
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetTimeLimit(savedTimeLimit);
        }
    }

    private void HandleGameOverUI()
    {
        hasHandledGameOver = true;

        // Tutup menu pause biasa jika sedang aktif
        if (pausecontainer != null) pausecontainer.SetActive(false);
        if (settingscontainer != null) settingscontainer.SetActive(false);
        if (sessioncontainer != null) sessioncontainer.SetActive(false);
        if (personalleaderboardcontainer != null) personalleaderboardcontainer.SetActive(false);

        SetAllContainersInactive();
        // Hentikan fisika game saat game over
        Time.timeScale = 0f;

        if (GameManager.Instance.IsWon)
        {
            // Tampilkan Panel Post-Win
            if (wincontainer != null) wincontainer.SetActive(true);

            if (winTimeText != null) 
                winTimeText.text = $"Waktu Tempuh: {GameManager.Instance.TimeSpent:F2}s";
            
            if (winScoreText != null) 
                winScoreText.text = $"Skor Akhir: {GameManager.Instance.FinalScore}";
            
            if (winAvgSpeedText != null) 
                winAvgSpeedText.text = $"Rata-rata Kecepatan: {GameManager.Instance.AverageSpeedKmh:F1} km/jam";
            SetControllerFocus(winFirstSelected);
        }
        else
        {
            // Tampilkan Panel Post-Mortem
            if (failcontainer != null) failcontainer.SetActive(true);

            if (failReasonText != null) 
                failReasonText.text = $"{GameManager.Instance.FailReason}";

            if (failImpactSpeedText != null)
            {
                // Kecepatan benturan hanya tampil jika kekalahan karena tabrakan
                if (GameManager.Instance.ImpactSpeedKmh > 0f)
                {
                    failImpactSpeedText.gameObject.SetActive(true);
                    failImpactSpeedText.text = $"{GameManager.Instance.ImpactSpeedKmh:F1} km/jam";
                }
                else
                {
                    failImpactSpeedText.gameObject.SetActive(false);
                }
            }

            if (failAvgSpeedText != null) 
                failAvgSpeedText.text = $"{GameManager.Instance.AverageSpeedKmh:F1} km/jam";
            SetControllerFocus(failFirstSelected);
        }
    }

    public void resumebutton() {
        pausecontainer.SetActive(false);
        if (settingscontainer != null) settingscontainer.SetActive(false);
        if (sessioncontainer != null) sessioncontainer.SetActive(false);
        if (personalleaderboardcontainer != null) personalleaderboardcontainer.SetActive(false);
        Time.timeScale = 1f;
        ClearControllerFocus();

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void retrybutton()
    {
        Time.timeScale = 1f; // Selalu kembaliin timeScale ke 1 sebelum reload
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void settingsbutton()
    {
        SetAllContainersInactive();
        if (settingscontainer != null)
        {
            settingscontainer.SetActive(true);
            SetControllerFocus(settingsFirstSelected);
        }
    }



    public void sessionbutton()
    {
        SetAllContainersInactive();
        if (sessioncontainer != null)
        {
            sessioncontainer.SetActive(true);
            SetControllerFocus(sessionFirstSelected);
        }
    }

    public void leaderboardbutton()
    {
        SetAllContainersInactive();
        if (personalleaderboardcontainer != null)
        {
            personalleaderboardcontainer.SetActive(true);
            UpdateLeaderboardDisplay();
            SetControllerFocus(leaderboardFirstSelected);
        }
    }

    public void mainmenubutton()
    {
        // Best Practice: Selalu kembalikan timeScale ke 1f sebelum berpindah scene.
        // Jika tidak, waktu pada scene MainMenu akan ikut beku (freeze) karena timeScale 0f dari state pause.
        Time.timeScale = 1f;

        // Memuat scene MainMenu berdasarkan nama scene di Build Profiles
        SceneManager.LoadScene("MainMenu");
    }


    // SEETINGS MENU BUTTON AND CONTROLLER
    public void backbutton()
    {
        if (settingscontainer != null) settingscontainer.SetActive(false);
        if (sessioncontainer != null) sessioncontainer.SetActive(false);
        if (personalleaderboardcontainer != null) personalleaderboardcontainer.SetActive(false);

        // Jika permainan sudah selesai (Win/Fail), kembali ke panel Post-Win / Post-Mortem
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive)
        {
            if (GameManager.Instance.IsWon && wincontainer != null)
            {
                wincontainer.SetActive(true);
                SetControllerFocus(winFirstSelected);
            }
            else if (!GameManager.Instance.IsWon && failcontainer != null)
            {
                failcontainer.SetActive(true);
                SetControllerFocus(failFirstSelected);
            }
        }
        else
        {
            // Jika sesi biasa (Pause), kembali ke Pause Menu
            if (pausecontainer != null)
            {
                pausecontainer.SetActive(true);
                SetControllerFocus(pauseFirstSelected);
            }
        }
    }

    public void UpdateLeaderboardDisplay()
    {
        if (leaderboardContentText == null) return;

        if (GameManager.LeaderboardData == null || GameManager.LeaderboardData.Count == 0)
        {
            leaderboardContentText.text = "Belum Ada Catatan Rekor\n<size=12><color=#A0A0A0>(Khusus Time Attack 60s)</color></size>";
            return;
        }

        string displayText = "<b>TOP RECORDS (TIME ATTACK 60S)</b>\n\n";
        for (int i = 0; i < GameManager.LeaderboardData.Count; i++)
        {
            var record = GameManager.LeaderboardData[i];
            displayText += $"#{i + 1}  |  Skor: <b>{record.score}</b> Points  |  Sisa Waktu: <b>{record.timeRemaining:0.00}s</b>  [{record.timestamp}]\n";
        }

        leaderboardContentText.text = displayText;
    }

    // HANDLER PEMILIHAN MODE
    public void SelectTimeAttack()
    {
        resumebutton();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetModeAndStart(GameMode.TimeAttack);
        }
    }

    public void SelectFreeRoam()
    {
        resumebutton();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetModeAndStart(GameMode.FreeRoam);
        }
    }

    public void ToggleOSD(bool isEnabled)
    {
        if (fpvOSD != null)
        {
            fpvOSD.enabled = isEnabled; // Mematikan atau menyalakan fungsi OSD (buat milih OSD nya mau dikasi liat apa enggak)
        }
        PlayerPrefs.SetInt("OSD_Enabled", isEnabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void OnOSDTransparencySliderChanged(float value)
    {
        // kalo slider bernilai 0 - 100, konversi ke skala 0.0 - 1.0
        float alpha01 = value > 1f ? value / 100f : value;

        if (fpvOSD != null)
        {
            fpvOSD.SetOSDAlpha(alpha01);
        }

        if (osdTransparencyText != null)
        {
            osdTransparencyText.text = Mathf.RoundToInt(alpha01 * 100f) + "%";
        }
    }

    public void OnTimeLimitSliderChanged(float value)
    {
        if (timeLimitText != null)
        {
            timeLimitText.text = "Time Limit: " + value.ToString("0") + " s";
        }

        // Ngirim nilai dari Slider ke GameManager (custom time)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetTimeLimit(value);
        }
        PlayerPrefs.SetFloat("TimeLimit", value);
        PlayerPrefs.Save();
    }   



   

    //public void leaderboardbutton()
    //{

    //}



}
