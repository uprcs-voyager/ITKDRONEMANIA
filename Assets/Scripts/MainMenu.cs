using TMPro;
using UnityEngine;
using UnityEngine.EventSystems; // Wajib untuk navigasi Gamepad / Xbox Controller
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Panel Navigation")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject sessionPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject leaderboardPanel;
    [SerializeField] private GameObject skinSelectsPanel;
    [SerializeField] private GameObject collectiblesPanel;
    [SerializeField] private GameObject progressionPanel;
    [SerializeField] private GameObject currencyPanel;
    [SerializeField] private GameObject creditsPanel;

    [SerializeField] private GameObject wipPanel; // Panel untuk fitur On Progress


    [Header("Start Session")]
    [Tooltip("Teks yang menampilkan mode terpilih, contoh: MODE: TIME ATTACK")]
    [SerializeField] private TextMeshProUGUI modeLabel;
    [Tooltip("Nama scene gameplay di Build Profiles.")]
    [SerializeField] private string gameSceneName = "MainScene";

    [Header("Leaderboard")]
    [SerializeField] private TextMeshProUGUI leaderboardText;

    [Header("Settings: Transparansi OSD")]
    [SerializeField] private Slider osdAlphaSlider;
    [SerializeField] private TextMeshProUGUI osdAlphaText;

    [Header("Work In Progress UI")]
    [SerializeField] private TextMeshProUGUI wipTitleText;

    [Header("Controller Focus Defaults (Wajib untuk Xbox Controller)")]
    [Tooltip("Tentukan tombol pertama yang disorot Gamepad saat panel dibuka")]
    [SerializeField] private GameObject mainFirstSelected;
    [SerializeField] private GameObject sessionFirstSelected;
    [SerializeField] private GameObject settingsFirstSelected;
    [SerializeField] private GameObject leaderboardFirstSelected;
    [SerializeField] private GameObject skinSelectsFirstSelected;
    [SerializeField] private GameObject collectiblesFirstSelected;
    [SerializeField] private GameObject progressionFirstSelected;
    [SerializeField] private GameObject currencyFirstSelected;
    [SerializeField] private GameObject creditsFirstSelected;
    [SerializeField] private GameObject wipFirstSelected;

    [Header("Skin Selects Shortcut Buttons (LB / RB)")]
    [SerializeField] private Button skinLeftArrowButton;
    [SerializeField] private Button skinRightArrowButton;

    [Header("Collectibles Shortcut Buttons (LB / RB)")]
    [SerializeField] private Button collectiblesLeftArrowButton;
    [SerializeField] private Button collectiblesRightArrowButton;


    [Header("Progression Shortcut Buttons (LB / RB)")]
    [SerializeField] private Button progressionLeftArrowButton;
    [SerializeField] private Button progressionRightArrowButton;

    [Header("Extra Settings Controls")]
    [SerializeField] private Toggle osdToggle;
    [SerializeField] private Slider timeLimitSlider;
    [SerializeField] private TextMeshProUGUI timeLimitText;

    private GameMode selectedMode = GameMode.TimeAttack;

    private GameObject lastSelectedMainButton;




    private void Start()
    {
        // Memastikan fisika/waktu game berjalan normal saat kembali dari gameplay
        Time.timeScale = 1f;

        SyncOsdAlphaSlider();
        SyncExtraSettings(); 
        UpdateModeLabel();
        ShowMain();
    }

    private void Update()
    {
        HandleControllerNavigation();
    }

    private void HandleControllerNavigation()
    {
        Gamepad pad = Gamepad.current;
        Keyboard kb = Keyboard.current;

        // 1 Tombol Back (Gamepad B / buttonEast atau Keyboard ESC) saat berada di sub-panel
        bool backPressed = (pad != null && pad.buttonEast.wasPressedThisFrame)
                        || (kb != null && kb.escapeKey.wasPressedThisFrame);

        if (backPressed && !IsPanelActive(mainPanel))
        {
            ShowMain();
            return;
        }

        // 2 shortcut LB / RB untuk ganti skin saat panel Skin Selects aktif
        if (pad != null && IsPanelActive(skinSelectsPanel))
        {
            if (pad.leftShoulder.wasPressedThisFrame && skinLeftArrowButton != null)
            {
                skinLeftArrowButton.onClick.Invoke();
            }
            else if (pad.rightShoulder.wasPressedThisFrame && skinRightArrowButton != null)
            {
                skinRightArrowButton.onClick.Invoke();
            }

           
        }


        // shortcut for collectibles
        if (pad != null && IsPanelActive(collectiblesPanel))
        {
            if (pad.leftShoulder.wasPressedThisFrame && collectiblesLeftArrowButton != null)
            {
                collectiblesLeftArrowButton.onClick.Invoke();
            }
            else if (pad.rightShoulder.wasPressedThisFrame && collectiblesRightArrowButton != null)
            {
                collectiblesRightArrowButton.onClick.Invoke();
            }
        }

        // shortcut for progression
        if (pad != null && IsPanelActive(progressionPanel))
        {
            if (pad.leftShoulder.wasPressedThisFrame && progressionLeftArrowButton != null)
            {
                progressionLeftArrowButton.onClick.Invoke();
            }
            else if (pad.rightShoulder.wasPressedThisFrame && progressionRightArrowButton != null)
            {
                progressionRightArrowButton.onClick.Invoke();
            }
        }



        // 3 Pulihkan fokus jika sempat hilang akibat klik mouse lalu pemain memakai Gamepad
        if (pad != null && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
        {
            bool padInputDetected = pad.dpad.ReadValue().sqrMagnitude > 0.01f
                                 || pad.leftStick.ReadValue().sqrMagnitude > 0.04f
                                 || pad.buttonSouth.wasPressedThisFrame;

            if (padInputDetected)
            {
                RestoreActivePanelFocus();
            }
        }
    }

    private void RestoreActivePanelFocus()
    {
        if (IsPanelActive(mainPanel)) SetControllerFocus(mainFirstSelected);
        else if (IsPanelActive(sessionPanel)) SetControllerFocus(sessionFirstSelected);
        else if (IsPanelActive(settingsPanel)) SetControllerFocus(settingsFirstSelected);
        else if (IsPanelActive(leaderboardPanel)) SetControllerFocus(leaderboardFirstSelected);
        else if (IsPanelActive(skinSelectsPanel)) SetControllerFocus(skinSelectsFirstSelected);
        else if (IsPanelActive(wipPanel)) SetControllerFocus(wipFirstSelected);
        else if (IsPanelActive(collectiblesPanel)) SetControllerFocus(collectiblesFirstSelected);
        else if (IsPanelActive(progressionPanel)) SetControllerFocus(progressionFirstSelected);
        else if (IsPanelActive(currencyPanel)) SetControllerFocus(currencyFirstSelected);
        else if (IsPanelActive(creditsPanel)) SetControllerFocus(creditsFirstSelected);
    }

    private static bool IsPanelActive(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }




    // ---------------- Navigasi Panel ----------------

    public void ShowMain()
    {
        ShowOnly(mainPanel);
        // Kembalikan fokus ke tombol terakhir, jika tidak ada gunakan tombol default pertama
        if (lastSelectedMainButton != null && lastSelectedMainButton.activeInHierarchy)
        {
            SetControllerFocus(lastSelectedMainButton);
        }
        else
        {
            SetControllerFocus(mainFirstSelected);
        }
    }

    public void ShowSession()
    {
        if (EventSystem.current != null) lastSelectedMainButton = EventSystem.current.currentSelectedGameObject;
        ShowOnly(sessionPanel);
        SetControllerFocus(sessionFirstSelected);
    }

    public void ShowSettings()
    {
        if (EventSystem.current != null) lastSelectedMainButton = EventSystem.current.currentSelectedGameObject;
        ShowOnly(settingsPanel);
        SetControllerFocus(settingsFirstSelected);
    }

    public void ShowLeaderboard()
    {
        if (EventSystem.current != null) lastSelectedMainButton = EventSystem.current.currentSelectedGameObject;
        ShowOnly(leaderboardPanel);
        UpdateLeaderboardDisplay();
        SetControllerFocus(leaderboardFirstSelected);
    }

    // --- Tombol SHOW SKIN, COLLECTIBLLES, AND PROGRESSION ---

    public void ShowSkinSelects()
    {
        if (EventSystem.current != null) lastSelectedMainButton = EventSystem.current.currentSelectedGameObject;
        ShowOnly(skinSelectsPanel);
        SetControllerFocus(skinSelectsFirstSelected);
    }

    public void ShowCollectibles()
    {
        if (EventSystem.current != null) lastSelectedMainButton = EventSystem.current.currentSelectedGameObject;
        ShowOnly(collectiblesPanel);
        SetControllerFocus(collectiblesFirstSelected);
    }

    public void ShowProgression()
    {
        if (EventSystem.current != null) lastSelectedMainButton = EventSystem.current.currentSelectedGameObject;
        ShowOnly(progressionPanel);
        SetControllerFocus(progressionFirstSelected);
    }

    public void ShowCurrency()
    {
        if (EventSystem.current != null) lastSelectedMainButton = EventSystem.current.currentSelectedGameObject;
        ShowOnly(currencyPanel);
        SetControllerFocus(currencyFirstSelected);
    }

    public void ShowCredits()
    {
        if (EventSystem.current != null) lastSelectedMainButton = EventSystem.current.currentSelectedGameObject;
        ShowOnly(creditsPanel);
        SetControllerFocus(creditsFirstSelected);
    }

    private void ShowWorkInProgress(string featureName)
    {
        ShowOnly(wipPanel);
        if (wipTitleText != null)
        {
            wipTitleText.text = $"<b>{featureName}</b>\n\n<size=18><color=#FFCC00>FITUR SEDANG DALAM TAHAP PENGEMBANGAN</color></size>\n<size=14><color=#A0A0A0>(WORK IN PROGRESS)</color></size>";
        }
        SetControllerFocus(wipFirstSelected);
    }

    private void ShowOnly(GameObject target)
    {
        SetActive(mainPanel, target == mainPanel);
        SetActive(sessionPanel, target == sessionPanel);
        SetActive(settingsPanel, target == settingsPanel);
        SetActive(leaderboardPanel, target == leaderboardPanel);
        SetActive(wipPanel, target == wipPanel);
        SetActive(skinSelectsPanel, target == skinSelectsPanel);
        SetActive(collectiblesPanel, target == collectiblesPanel);
        SetActive(progressionPanel, target == progressionPanel);
        SetActive(currencyPanel, target == currencyPanel);
        SetActive(creditsPanel, target == creditsPanel);
    }

    private static void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }

    // ---------------- Navigasi Gamepad / Xbox Controller ----------------

    /// <summary>
    /// Memaksa EventSystem menyorot tombol pertama saat panel berganti.
    /// Tanpa fungsi ini, D-Pad / Left Stick Gamepad tidak bisa memilih tombol.
    /// </summary>
    private void SetControllerFocus(GameObject targetButton)
    {
        if (EventSystem.current != null && targetButton != null)
        {
            EventSystem.current.SetSelectedGameObject(null); // Reset fokus lama
            EventSystem.current.SetSelectedGameObject(targetButton); // Set fokus baru
        }
    }

    // ---------------- Start Session ----------------

    public void SelectTimeAttack()
    {
        selectedMode = GameMode.TimeAttack;
        UpdateModeLabel();
    }

    public void SelectFreeRoam()
    {
        selectedMode = GameMode.FreeRoam;
        UpdateModeLabel();
    }

    public void StartGame()
    {
        GameManager.SelectedMode = selectedMode;
        SceneManager.LoadScene(gameSceneName);
    }

    private void UpdateModeLabel()
    {
        if (modeLabel == null) return;
        modeLabel.text = selectedMode == GameMode.TimeAttack ? "MODE: TIME ATTACK" : "MODE: FREE ROAM";
    }

    // ---------------- Leaderboard Sync ----------------

    private void UpdateLeaderboardDisplay()
    {
        if (leaderboardText == null) return;

        if (GameManager.LeaderboardData == null || GameManager.LeaderboardData.Count == 0)
        {
            leaderboardText.text = "Belum Ada Catatan Rekor\n<size=12><color=#A0A0A0>(Khusus Time Attack 60s)</color></size>";
            return;
        }

        string displayText = "<b>TOP RECORDS (TIME ATTACK 60S)</b>\n\n";
        for (int i = 0; i < GameManager.LeaderboardData.Count; i++)
        {
            var record = GameManager.LeaderboardData[i];
            displayText += $"#{i + 1}  |  Skor: <b>{record.score}</b> Points  |  Sisa Waktu: <b>{record.timeRemaining:0.00}s</b>  [{record.timestamp}]\n";
        }

        leaderboardText.text = displayText;
    }

    // ---------------- Settings ----------------

    public void OnOSDAlphaChanged(float value)
    {
        float alpha01 = value > 1f ? value / 100f : value;
        alpha01 = Mathf.Clamp(alpha01, 0.1f, 1f); // Batasi transparansi minimal 10% (0.1)

        PlayerPrefs.SetFloat("OSD_Alpha", alpha01);
        PlayerPrefs.Save();

        if (osdAlphaText != null)
        {
            osdAlphaText.text = Mathf.RoundToInt(alpha01 * 100f) + "%";
        }
    }

    private void SyncOsdAlphaSlider()
    {
        float saved = PlayerPrefs.GetFloat("OSD_Alpha", 0.80f);
        if (saved < 0.1f) saved = 0.80f; // Safeguard reset ke 80% jika 0

        if (osdAlphaSlider != null)
        {
            osdAlphaSlider.value = osdAlphaSlider.maxValue > 1f ? saved * 100f : saved;
        }

        if (osdAlphaText != null)
        {
            osdAlphaText.text = Mathf.RoundToInt(saved * 100f) + "%";
        }
    }

    private void SyncExtraSettings()
    {
        // 1 Load OSD Toggle (Default: 1 / Aktif)
        bool isOsdOn = PlayerPrefs.GetInt("OSD_Enabled", 1) == 1;
        if (osdToggle != null) osdToggle.isOn = isOsdOn;

        // 2 Load Time Limit (Default: 60 detik)
        float savedTimeLimit = PlayerPrefs.GetFloat("TimeLimit", 60f);
        if (timeLimitSlider != null)
        {
            timeLimitSlider.value = savedTimeLimit;
            if (timeLimitText != null) timeLimitText.text = $"{savedTimeLimit:0}s";
        }
    }

    // Event Handler Toggle OSD
    public void OnOSDToggleChanged(bool isEnabled)
    {
        PlayerPrefs.SetInt("OSD_Enabled", isEnabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    // Event Handler Time Limit Slider
    public void OnTimeLimitChanged(float value)
    {
        PlayerPrefs.SetFloat("TimeLimit", value);
        PlayerPrefs.Save();
        if (timeLimitText != null)
        {
            timeLimitText.text = $"{value:0}s";
        }
    }

    // ---------------- Keluar ----------------

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}