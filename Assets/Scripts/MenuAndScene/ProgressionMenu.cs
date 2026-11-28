using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProgressionMenu : MonoBehaviour
{
    [System.Serializable]
    public struct ProgressionRewardEntry
    {
        [Range(1, 3)]
        public int requiredLevel;
        public string unlockedDisplayName;
        public Sprite rewardSprite;
    }

    [Header("Daftar Hadiah Progression (Level 1 - 3)")]
    [SerializeField]
    private ProgressionRewardEntry[] rewards = new ProgressionRewardEntry[]
    {
        new ProgressionRewardEntry { requiredLevel = 1, unlockedDisplayName = "Level 1: Skin Drone (Industrial)" },
        new ProgressionRewardEntry { requiredLevel = 2, unlockedDisplayName = "Level 2: Senter Drone" },
        new ProgressionRewardEntry { requiredLevel = 3, unlockedDisplayName = "Level 3: Modified Mini M270 MLRS" }
    };

    [Header("Referensi UI")]
    [SerializeField] private Image previewImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Button equipButton;
    [SerializeField] private TextMeshProUGUI equipButtonText;
    [SerializeField] private Button unlockAllButton;
    [SerializeField] private TextMeshProUGUI unlockAllButtonText;
    [Tooltip("Opsional: teks notifikasi jika saldo DM kurang")]
    [SerializeField] private TextMeshProUGUI feedbackText;

    [Header("Pengaturan Siluet")]
    [SerializeField] private Color unlockedColor = Color.white;
    [SerializeField] private Color lockedColor = Color.black;
    [SerializeField] private string lockedDisplayName = "???";

    private int currentIndex = 0;

    private void OnEnable()
    {
        currentIndex = 0;
        if (feedbackText != null) feedbackText.text = "";
        RefreshDisplay();
    }

    public void NextReward()
    {
        if (rewards == null || rewards.Length == 0) return;

        currentIndex = (currentIndex + 1) % rewards.Length;
        RefreshDisplay();
    }

    public void PreviousReward()
    {
        if (rewards == null || rewards.Length == 0) return;

        currentIndex = (currentIndex - 1 + rewards.Length) % rewards.Length;
        RefreshDisplay();
    }


    public void ToggleEquipCurrentReward()
    {
        if (rewards == null || rewards.Length == 0) return;

        ProgressionRewardEntry current = rewards[currentIndex];
        if (!ProgressionManager.IsProgressionLevelUnlocked(current.requiredLevel)) return;

        if (current.requiredLevel == 2)
        {
            bool nextState = !ProgressionManager.IsSenterEquipped();
            ProgressionManager.SetSenterEquipped(nextState);
        }
        else if (current.requiredLevel == 3)
        {
            bool nextState = !ProgressionManager.IsMLRSEquipped();
            ProgressionManager.SetMLRSEquipped(nextState);
        }

        RefreshDisplay();
    }

    public void BuyUnlockAllProgression()
    {
        if (ProgressionManager.GetUnlockedCollectiblesCount() >= 3) return;

        bool success = CurrencyManager.TryBuyUnlockAllProgression();
        if (success)
        {
            if (feedbackText != null) feedbackText.text = "<color=#00FF66>Semua Progression Berhasil Dibuka!</color>";
            RefreshDisplay();
        }
        else
        {
            if (feedbackText != null)
            {
                feedbackText.text = $"<color=#FF4444>Drone Money tidak cukup (Butuh {CurrencyManager.UnlockAllProgressionPrice} DM).</color>";
            }
        }
    }


    public void RefreshDisplay()
    {
        if (rewards == null || rewards.Length == 0) return;

        ProgressionRewardEntry current = rewards[currentIndex];
        bool isUnlocked = ProgressionManager.IsProgressionLevelUnlocked(current.requiredLevel);

        if (previewImage != null)
        {
            previewImage.sprite = current.rewardSprite;
            previewImage.color = isUnlocked ? unlockedColor : lockedColor;
        }

        if (nameText != null)
        {
            nameText.text = isUnlocked ? current.unlockedDisplayName : lockedDisplayName;
        }
        UpdateEquipButtonUI(current.requiredLevel, isUnlocked);
        UpdateUnlockAllButtonUI();
    }


    private void UpdateEquipButtonUI(int level, bool isUnlocked)
    {
        if (equipButton == null || equipButtonText == null) return;

        if (!isUnlocked)
        {
            equipButton.interactable = false;
            equipButtonText.text = "Locked";
            return;
        }

        if (level == 1)
        {
            // Skin diatur melalui menu Skin Selects
            equipButton.interactable = false;
            equipButtonText.text = "Atur di Skin Selects";
        }
        else if (level == 2)
        {
            equipButton.interactable = true;
            equipButtonText.text = ProgressionManager.IsSenterEquipped() ? "Unequip" : "Equip";
        }
        else if (level == 3)
        {
            equipButton.interactable = true;
            equipButtonText.text = ProgressionManager.IsMLRSEquipped() ? "Unequip" : "Equip";
        }
    }


    private void UpdateUnlockAllButtonUI()
    {
        if (unlockAllButton == null || unlockAllButtonText == null) return;

        bool allUnlocked = ProgressionManager.GetUnlockedCollectiblesCount() >= 3;
        unlockAllButton.interactable = !allUnlocked;
        unlockAllButtonText.text = allUnlocked
            ? "All Unlocked"
            : $"Unlock All ({CurrencyManager.UnlockAllProgressionPrice} DM)";
    }



}