using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CollectiblesMenu : MonoBehaviour
{
    [System.Serializable]
    public struct CollectibleEntry
    {
        public CollectibleId id;
        public string displayName;
        public Sprite previewSprite;
    }

    [Header("Daftar Collectibles (Urutan Tampil)")]
    [SerializeField]
    private CollectibleEntry[] collectibles = new CollectibleEntry[]
    {
        new CollectibleEntry { id = CollectibleId.Scoopy, displayName = "Scoopy" },
        new CollectibleEntry { id = CollectibleId.KipasAngin4Kepala, displayName = "Kipas Angin 4 Kepala" },
        new CollectibleEntry { id = CollectibleId.LanyardLenin, displayName = "Lanyard Lenin" }
    };

    [Header("Referensi UI")]
    [SerializeField] private Image previewImage;
    [SerializeField] private TextMeshProUGUI nameText;

    [Header("Pengaturan Warna Siluet")]
    [SerializeField] private Color unlockedColor = Color.white;
    [SerializeField] private Color lockedColor = Color.black;
    [SerializeField] private string lockedDisplayName = "???";

    private int currentIndex = 0;

    private void OnEnable()
    {
        currentIndex = 0;
        RefreshDisplay();
    }

    public void NextCollectible()
    {
        if (collectibles == null || collectibles.Length == 0) return;

        currentIndex = (currentIndex + 1) % collectibles.Length;
        RefreshDisplay();
    }

    public void PreviousCollectible()
    {
        if (collectibles == null || collectibles.Length == 0) return;

        currentIndex = (currentIndex - 1 + collectibles.Length) % collectibles.Length;
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        if (collectibles == null || collectibles.Length == 0) return;

        CollectibleEntry current = collectibles[currentIndex];
        bool isUnlocked = PlayerPrefs.GetInt($"Collectible_Unlocked_{current.id}", 0) == 1;

        if (previewImage != null)
        {
            previewImage.sprite = current.previewSprite;
            previewImage.color = isUnlocked ? unlockedColor : lockedColor;
        }

        if (nameText != null)
        {
            nameText.text = isUnlocked ? current.displayName : lockedDisplayName;
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Debug: Reset Semua Progress Collectibles")]
    private void DebugResetCollectibles()
    {
        foreach (CollectibleId id in System.Enum.GetValues(typeof(CollectibleId)))
        {
            PlayerPrefs.DeleteKey($"Collectible_Unlocked_{id}");
        }
        PlayerPrefs.Save();
        RefreshDisplay();
        Debug.Log("[CollectiblesMenu] Semua status unlock collectibles telah di-reset.");
    }
#endif
}