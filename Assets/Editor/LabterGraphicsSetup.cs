#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// TARUH DI FOLDER Assets/Editor.
// Menu: Tools > ITK Drone Mania > Grafis > ...
// Hasilnya tersimpan di scene dan project (bukan hanya saat Play), jadi langsung terlihat
// di Scene view dan ikut masuk ke build. Hanya mengubah tampilan, tidak menyentuh logika permainan.
public static class LabterGraphicsSetup
{
    private const string Menu = "Tools/ITK Drone Mania/Grafis/";
    private const string GfxFolder = "Assets/Graphics";
    private const string ProbeFolder = "Assets/Graphics/Probes";
    private const string ProfilePath = "Assets/Graphics/LabterVolumeProfile.asset";

    private static readonly string[] TextureNames =
    {
        "T_Lantai_Albedo", "T_Lantai_Normal", "T_Plafon_Albedo", "T_Plafon_Normal", "T_Plafon_Emission",
        "T_Dinding_Albedo", "T_Dinding_Normal", "T_Kolom_Albedo", "T_Kolom_Normal", "T_Atap_Albedo"
    };

    // ------------------------------------------------------------------
    // Menu
    // ------------------------------------------------------------------

    [MenuItem(Menu + "0. Jalankan Semua (disarankan)")]
    public static void RunAll()
    {
        int tex = FixTextureFilters();
        int mat = TuneMaterials();
        string scene = SetupScene();

        EditorUtility.DisplayDialog("Grafis Labter",
            tex + " tekstur diperbaiki filternya.\n" +
            mat + " material disetel ulang.\n\n" + scene +
            "\n\nLangkah manual yang masih perlu: tambahkan Screen Space Ambient Occlusion di Renderer URP (lihat BACA_SAYA.txt).",
            "OK");
    }

    [MenuItem(Menu + "1. Perbaiki Filter Tekstur (anti berkedip/titik-titik)")]
    public static void FixTexturesMenu()
    {
        EditorUtility.DisplayDialog("Grafis Labter", FixTextureFilters() + " tekstur diperbaiki.", "OK");
    }

    [MenuItem(Menu + "2. Setel Ulang Material (kilau dan normal map)")]
    public static void TuneMaterialsMenu()
    {
        EditorUtility.DisplayDialog("Grafis Labter", TuneMaterials() + " material disetel ulang.", "OK");
    }

    [MenuItem(Menu + "3. Cahaya, Efek, dan Reflection Probe untuk Scene Ini")]
    public static void SetupSceneMenu()
    {
        EditorUtility.DisplayDialog("Grafis Labter", SetupScene(), "OK");
    }

    // ------------------------------------------------------------------
    // 1. Tekstur
    // ------------------------------------------------------------------

    private static int FixTextureFilters()
    {
        int count = 0;
        foreach (string name in TextureNames)
        {
            string path = FindAssetPath(name, "Texture2D");
            if (path == null) continue;

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool changed = false;
            if (importer.anisoLevel != 16) { importer.anisoLevel = 16; changed = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; changed = true; }

            if (changed) importer.SaveAndReimport();
            count++;
        }
        return count;
    }

    // ------------------------------------------------------------------
    // 2. Material
    // ------------------------------------------------------------------

    private static int TuneMaterials()
    {
        int count = 0;
        //                nama               kilau  normal  emission
        count += SetMat("M_Lantai",          0.62f, 0.50f, 0f);
        count += SetMat("M_Plafon",          0.15f, 0.40f, 2.2f);
        count += SetMat("M_Dinding",         0.12f, 0.50f, 0f);
        count += SetMat("M_Kolom",           0.12f, 0.60f, 0f);
        count += SetMat("M_Atap",            0.10f, -1f,   0f);
        count += SetMat("M_RangkaJendela",   0.55f, -1f,   0f);
        AssetDatabase.SaveAssets();
        return count;
    }

    private static int SetMat(string name, float smoothness, float bumpScale, float emission)
    {
        string path = FindAssetPath(name, "Material");
        if (path == null) return 0;

        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) return 0;

        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (bumpScale >= 0f && m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bumpScale);
        if (emission > 0f && m.HasProperty("_EmissionColor"))
        {
            m.SetColor("_EmissionColor", new Color(1f, 1f, 0.95f) * emission);
            m.EnableKeyword("_EMISSION");
        }

        EditorUtility.SetDirty(m);
        return 1;
    }

    // ------------------------------------------------------------------
    // 3. Scene: efek (Volume), cahaya, kamera, reflection probe
    // ------------------------------------------------------------------

    private static string SetupScene()
    {
        EnsureFolder(GfxFolder);
        string report = "";

        // --- Volume profile (disimpan sebagai aset)
        VolumeProfile profile = BuildProfile();

        GameObject volGo = GameObject.Find("Labter_GlobalVolume");
        if (volGo == null)
        {
            volGo = new GameObject("Labter_GlobalVolume");
            Undo.RegisterCreatedObjectUndo(volGo, "Labter Volume");
        }
        Volume volume = volGo.GetComponent<Volume>();
        if (volume == null) volume = Undo.AddComponent<Volume>(volGo);
        volume.isGlobal = true;
        volume.priority = 20f;
        volume.weight = 1f;
        volume.sharedProfile = profile;
        EditorUtility.SetDirty(volume);
        report += "Global Volume 'Labter_GlobalVolume' dibuat (Bloom, Tonemapping, warna, vinyet).\n";

        // --- Cahaya ambient 3 warna yang lebih terang untuk interior
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.52f, 0.56f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.28f, 0.30f);
        report += "Ambient light diatur (Trilight, lebih terang).\n";

        // --- Matahari
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            Undo.RecordObject(l, "Labter Sun");
            l.color = new Color(1f, 0.96f, 0.90f);
            l.intensity = 1.1f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.85f;
            EditorUtility.SetDirty(l);
            report += "Directional Light disetel (bayangan lembut).\n";
            break;
        }

        // --- Kamera utama: aktifkan post-processing dan SMAA
        int cams = 0;
        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!cam.CompareTag("MainCamera")) continue;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            Undo.RecordObject(data, "Labter Camera");
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            EditorUtility.SetDirty(data);
            cams++;
        }
        report += cams + " kamera MainCamera diaktifkan post-processing + SMAA.\n";

        // --- Reflection probe tiga lantai
        report += SetupProbes();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        report += "\nSimpan scene (Ctrl+S) setelah ini.";
        return report;
    }

    private static VolumeProfile BuildProfile()
    {
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath) != null)
        {
            AssetDatabase.DeleteAsset(ProfilePath);   // dibuat ulang supaya selalu bersih
        }

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, ProfilePath);

        Bloom bloom = AddEffect<Bloom>(profile);
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.5f);
        bloom.scatter.Override(0.65f);

        Tonemapping tone = AddEffect<Tonemapping>(profile);
        tone.mode.Override(TonemappingMode.Neutral);   // menjaga dinding putih tetap terang

        ColorAdjustments color = AddEffect<ColorAdjustments>(profile);
        color.postExposure.Override(0.4f);
        color.contrast.Override(8f);
        color.saturation.Override(6f);

        Vignette vignette = AddEffect<Vignette>(profile);
        vignette.intensity.Override(0.2f);
        vignette.smoothness.Override(0.4f);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    private static T AddEffect<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T effect = profile.Add<T>(true);
        effect.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(effect, profile);
        return effect;
    }

    // ------------------------------------------------------------------

    private static string SetupProbes()
    {
        Bounds b = new Bounds();
        bool found = false;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.name.StartsWith("02_lantai")) continue;
            if (!found) { b = r.bounds; found = true; }
            else b.Encapsulate(r.bounds);
        }

        if (!found) return "Reflection Probe dilewati: objek lantai gedung (02_lantai...) tidak ditemukan di scene ini.\n";

        EnsureFolder(ProbeFolder);

        GameObject parent = GameObject.Find("Labter_ReflectionProbes");
        if (parent == null)
        {
            parent = new GameObject("Labter_ReflectionProbes");
            Undo.RegisterCreatedObjectUndo(parent, "Labter Probes");
        }

        int baked = 0;
        float slice = b.size.y / 3f;
        for (int i = 0; i < 3; i++)
        {
            string goName = "Labter_Probe_" + (i + 1);
            Transform existing = parent.transform.Find(goName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(goName);
            if (existing == null)
            {
                Undo.RegisterCreatedObjectUndo(go, "Labter Probe");
                go.transform.SetParent(parent.transform, false);
            }

            go.transform.position = new Vector3(b.center.x, b.min.y + slice * (i + 0.5f), b.center.z);

            ReflectionProbe probe = go.GetComponent<ReflectionProbe>();
            if (probe == null) probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.resolution = 128;
            probe.hdr = true;
            probe.boxProjection = true;
            probe.center = Vector3.zero;
            probe.size = new Vector3(b.size.x, slice, b.size.z);
            probe.blendDistance = 1f;

            string path = ProbeFolder + "/Labter_Probe_" + (i + 1) + ".exr";
            try
            {
                if (Lightmapping.BakeReflectionProbe(probe, path))
                {
                    AssetDatabase.ImportAsset(path);
                    Texture tex = AssetDatabase.LoadAssetAtPath<Texture>(path);
                    if (tex != null) probe.bakedTexture = tex;
                    baked++;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Bake reflection probe gagal: " + e.Message);
            }
            EditorUtility.SetDirty(probe);
        }

        return "3 Reflection Probe dibuat dan " + baked + " berhasil di-bake (pantulan lantai mengkilap jadi benar).\n";
    }

    // ------------------------------------------------------------------

    private static string FindAssetPath(string name, string type)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:" + type))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name) return path;
        }
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
#endif
