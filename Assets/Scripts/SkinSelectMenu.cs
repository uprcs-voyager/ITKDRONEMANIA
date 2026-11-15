using TMPro;
using UnityEngine;

// Pasang di objek "skinselectscontainer" (scene MainMenu).
// Panah kiri/kanan mengganti skin pada drone preview, tombol Equip Skin menyimpan pilihannya.
public class SkinSelectMenu : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("DroneSkinApplier yang ada di DronePreviewStage.")]
    [SerializeField] private DroneSkinApplier previewApplier;
    [Tooltip("Teks nama skin (yang sekarang bertuliskan Default Skin).")]
    [SerializeField] private TextMeshProUGUI skinNameText;
    [Tooltip("Teks di dalam tombol Equip Skin (opsional).")]
    [SerializeField] private TextMeshProUGUI equipButtonText;

    [Header("Teks Tombol")]
    [SerializeField] private string equipLabel = "Equip Skin";
    [SerializeField] private string equippedLabel = "Equipped";

    private int currentIndex;
    private int equippedIndex;

    // Dipanggil setiap panel ini dibuka: mulai dari skin yang sedang dipakai.
    private void OnEnable()
    {
        equippedIndex = PlayerPrefs.GetInt(DroneSkinApplier.PrefsKey, 0);
        currentIndex = equippedIndex;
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

        DroneSkinApplier.SaveSelection(currentIndex);
        equippedIndex = currentIndex;
        Refresh();
    }

    private void Step(int direction)
    {
        if (previewApplier == null || previewApplier.SkinCount == 0) return;

        int count = previewApplier.SkinCount;
        currentIndex = (currentIndex + direction + count) % count;
        Refresh();
    }

    private void Refresh()
    {
        if (previewApplier == null) return;

        previewApplier.Apply(currentIndex);

        if (skinNameText != null)
        {
            skinNameText.text = previewApplier.GetSkinName(currentIndex);
        }

        if (equipButtonText != null)
        {
            equipButtonText.text = currentIndex == equippedIndex ? equippedLabel : equipLabel;
        }
    }
}
