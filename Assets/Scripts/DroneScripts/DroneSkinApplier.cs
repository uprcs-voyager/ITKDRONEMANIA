using System;
using System.Collections.Generic;
using UnityEngine;

// Pasang di PlayerDrone (scene gameplay) dan di DronePreviewStage (scene MainMenu).
// Isi daftar Skins dengan URUTAN YANG SAMA di kedua tempat.
// Skin dengan material kosong = tampilan asli model (Default Skin).
// Pilihan pemain disimpan di PlayerPrefs (kunci "SelectedSkin").
public class DroneSkinApplier : MonoBehaviour
{
    public const string PrefsKey = "SelectedSkin";

    [Serializable]
    public class Skin
    {
        public string displayName = "Skin";
        [Tooltip("Kosongkan untuk memakai material asli model (Default Skin).")]
        public Material bodyMaterial;
        public Material propMaterial;
    }

    [Header("Daftar Skin (urutan = nomor skin)")]
    [SerializeField] private Skin[] skins;

    [Header("Renderer (boleh kosong, dicari otomatis)")]
    [Tooltip("Kosong = renderer terbesar di dalam objek ini dianggap bodi.")]
    [SerializeField] private MeshRenderer bodyRenderer;
    [Tooltip("Kosong = semua renderer selain bodi dianggap baling-baling.")]
    [SerializeField] private MeshRenderer[] propRenderers;

    [Header("Uji Coba")]
    [Tooltip("Isi 0, 1, 2... untuk mencoba skin tanpa menu. -1 = pakai pilihan yang tersimpan.")]
    [SerializeField] private int previewSkinIndex = -1;

    private readonly Dictionary<Renderer, Material[]> originalMaterials = new Dictionary<Renderer, Material[]>();

    public int SkinCount => skins != null ? skins.Length : 0;

    private void Awake()
    {
        DetectRenderers();
        CacheOriginalMaterials();

        int index = previewSkinIndex >= 0 ? previewSkinIndex : PlayerPrefs.GetInt(PrefsKey, 0);
        if (previewSkinIndex < 0 && !ProgressionManager.IsSkinUnlocked(index))
        {
            index = 0;
            SaveSelection(0);
        }

        Apply(index);
    }

    /// <summary>Terapkan skin sekarang juga (dipakai untuk preview di layar Skin Select).</summary>
    public void Apply(int index)
    {
        if (skins == null || skins.Length == 0) return;

        index = Mathf.Clamp(index, 0, skins.Length - 1);
        Skin skin = skins[index];

        SetMaterial(bodyRenderer, skin.bodyMaterial);

        if (propRenderers != null)
        {
            foreach (MeshRenderer r in propRenderers)
            {
                SetMaterial(r, skin.propMaterial);
            }
        }
    }

    public string GetSkinName(int index)
    {
        if (skins == null || skins.Length == 0) return "";

        index = Mathf.Clamp(index, 0, skins.Length - 1);
        string skinName = skins[index].displayName;
        return string.IsNullOrEmpty(skinName) ? "Skin " + (index + 1) : skinName;
    }

    /// <summary>Simpan pilihan pemain. Skin dipakai saat scene gameplay dimuat.</summary>
    public static void SaveSelection(int index)
    {
        PlayerPrefs.SetInt(PrefsKey, index);
        PlayerPrefs.Save();
    }

    private void DetectRenderers()
    {
        bool hasBody = bodyRenderer != null;
        bool hasProps = propRenderers != null && propRenderers.Length > 0;
        if (hasBody && hasProps) return;

        MeshRenderer[] all = GetComponentsInChildren<MeshRenderer>(true);

        if (!hasBody)
        {
            float biggest = -1f;
            foreach (MeshRenderer r in all)
            {
                float size = r.bounds.size.sqrMagnitude;
                if (size > biggest)
                {
                    biggest = size;
                    bodyRenderer = r;
                }
            }
        }

        if (!hasProps)
        {
            List<MeshRenderer> props = new List<MeshRenderer>();
            foreach (MeshRenderer r in all)
            {
                if (r != bodyRenderer) props.Add(r);
            }
            propRenderers = props.ToArray();
        }
    }

    // Simpan material asli supaya "Default Skin" bisa dikembalikan.
    private void CacheOriginalMaterials()
    {
        if (bodyRenderer != null) originalMaterials[bodyRenderer] = bodyRenderer.sharedMaterials;

        if (propRenderers != null)
        {
            foreach (MeshRenderer r in propRenderers)
            {
                if (r != null) originalMaterials[r] = r.sharedMaterials;
            }
        }
    }

    private void SetMaterial(Renderer renderer, Material material)
    {
        if (renderer == null) return;

        if (material == null)
        {
            if (originalMaterials.TryGetValue(renderer, out Material[] original))
            {
                renderer.sharedMaterials = original;
            }
            return;
        }

        Material[] mats = renderer.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            mats[i] = material;
        }
        renderer.sharedMaterials = mats;
    }
}