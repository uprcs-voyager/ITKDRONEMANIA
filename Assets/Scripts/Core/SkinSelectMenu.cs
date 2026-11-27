using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pasang di objek "skinselectscontainer" (scene MainMenu).
// Panah kiri/kanan mengganti skin pada drone preview, tombol Equip Skin menyimpan pilihannya.
public class SkinSelectMenu : MonoBehaviour
{
    //[Header("Referensi")]
    //[Tooltip("DroneSkinApplier yang ada di DronePreviewStage.")]
    //[SerializeField] private DroneSkinApplier previewApplier;
    //[Tooltip("Teks nama skin (yang sekarang bertuliskan Default Skin).")]
    //[SerializeField] private TextMeshProUGUI skinNameText;
    //[Tooltip("Teks di dalam tombol Equip Skin (opsional).")]
    //[SerializeField] private TextMeshProUGUI equipButtonText;

    //[Header("Teks Tombol")]
    //[SerializeField] private string equipLabel = "Equip Skin";
    //[SerializeField] private string equippedLabel = "Equipped";


    [Header("Referensi")]
    [Tooltip("DroneSkinApplier yang ada di DronePreviewStage.")]
    [SerializeField] private DroneSkinApplier previewApplier;
    [Tooltip("RawImage di dalam skinselectscontainer yang menampilkan RT_DronePreview.")]
    [SerializeField] private RawImage dronePreviewImage;
    [Tooltip("Teks nama skin (SkinNameText).")]
    [SerializeField] private TextMeshProUGUI skinNameText;
    [Tooltip("Tombol EquipSkinsButton agar bisa dinonaktifkan saat skin terkunci.")]
    [SerializeField] private Button equipButton;
    [Tooltip("Teks di dalam tombol Equip Skin.")]
    [SerializeField] private TextMeshProUGUI equipButtonText;
    [Tooltip("Opsional: teks notifikasi jika saldo DM tidak cukup")]
    [SerializeField] private TextMeshProUGUI feedbackText;

    [Header("Teks & Warna Status")]
    [SerializeField] private string equipLabel = "Equip Skin";
    [SerializeField] private string equippedLabel = "Equipped";
    [SerializeField] private string lockedLabel = "Locked (Need 1 Collectible)";
    [SerializeField] private Color unlockedPreviewColor = Color.white;
    [SerializeField] private Color lockedPreviewColor = Color.black;

    private int currentIndex;
    private int equippedIndex;

    // Dipanggil setiap panel ini dibuka: mulai dari skin yang sedang dipakai.
    private void OnEnable()
    {
        equippedIndex = PlayerPrefs.GetInt(DroneSkinApplier.PrefsKey, 0);
        if (!ProgressionManager.IsSkinUnlocked(equippedIndex))
        {
            equippedIndex = 0;
            DroneSkinApplier.SaveSelection(0);
        }

        currentIndex = equippedIndex;
        if (feedbackText != null) feedbackText.text = "";
        Refresh();
    }

    // Hubungkan ke OnClick panah kanan
    public void NextSkin()
    {
        Step(1);
    }

    // Hubungkan ke OnClick panah kiri
    public void PreviousSkin()
    {
        Step(-1);
    }

    // Hubungkan ke OnClick tombol Equip Skin
    public void EquipSkin()
    {

        if (previewApplier == null || previewApplier.SkinCount == 0) return;


        // Jika skin berbayar (Elektro / Informatika) dan belum dibeli -> proses pembelian
        if (CurrencyManager.IsPaidSkin(currentIndex) && !CurrencyManager.IsPaidSkinOwned(currentIndex))
        {
            int price = CurrencyManager.GetSkinPrice(currentIndex);
            if (CurrencyManager.TryBuyPaidSkin(currentIndex))
            {
                if (feedbackText != null) feedbackText.text = "<color=#00FF66>Skin berhasil dibeli!</color>";
                Refresh();
            }
            else
            {
                if (feedbackText != null) feedbackText.text = $"<color=#FF4444>Drone Money kurang (Butuh {price} DM).</color>";
            }
            return;
        }

        // Blokir pemasangan jika skin saat ini masih terkunci di Progression
        if (!ProgressionManager.IsSkinUnlocked(currentIndex)) return;

        DroneSkinApplier.SaveSelection(currentIndex);
        equippedIndex = currentIndex;
        Refresh();
    }

    private void Step(int direction)
    {
        if (previewApplier == null || previewApplier.SkinCount == 0) return;

        int count = previewApplier.SkinCount;
        currentIndex = (currentIndex + direction + count) % count;
        if (feedbackText != null) feedbackText.text = "";
        Refresh();
    }

    private void Refresh()
    {
        if (previewApplier == null) return;

        previewApplier.Apply(currentIndex);
        bool isPaid = CurrencyManager.IsPaidSkin(currentIndex);
        bool isPaidOwned = isPaid && CurrencyManager.IsPaidSkinOwned(currentIndex);
        bool isUnlocked = ProgressionManager.IsSkinUnlocked(currentIndex);

        if (dronePreviewImage != null)
        {
            bool showSilhouette = !isUnlocked && !isPaid;
            dronePreviewImage.color = showSilhouette ? lockedPreviewColor : unlockedPreviewColor;
        }

        if (skinNameText != null)
        {
            skinNameText.text = previewApplier.GetSkinName(currentIndex);
        }

        if (equipButton != null)
        {
            equipButton.interactable = isUnlocked || (isPaid && !isPaidOwned);
        }

        if (equipButtonText != null)
        {
            if (isPaid && !isPaidOwned)
            {
                equipButtonText.text = $"Buy ({CurrencyManager.GetSkinPrice(currentIndex)} DM)";
            }
            else if (!isUnlocked)
            {
                equipButtonText.text = lockedLabel;
            }
            else
            {
                equipButtonText.text = currentIndex == equippedIndex ? equippedLabel : equipLabel;
            }
        }
    }
}
