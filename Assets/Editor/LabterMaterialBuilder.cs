#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// TARUH DI FOLDER Assets/Editor.
// Menu: Tools > ITK Drone Mania > Buat Material Gedung Labter dan Pasang ke Model
//
// Syarat: file di dalam folder Textures (T_Lantai_Albedo.png dst.) dan Gedung_Labter_Textured.fbx
// sudah ada di dalam folder Assets (lokasi mana pun). Script mencari file berdasarkan nama.
// Aman dijalankan berulang.
public static class LabterMaterialBuilder
{
    private const string MaterialFolder = "Assets/Labter/Materials";
    private const string ModelName = "Gedung_Labter_Textured";

    [MenuItem("Tools/ITK Drone Mania/Buat Material Gedung Labter dan Pasang ke Model")]
    public static void Build()
    {
        EnsureFolder("Assets/Labter");
        EnsureFolder(MaterialFolder);

        List<string> missing = new List<string>();

        // 1. Atur jenis tekstur: normal map harus diimpor sebagai Normal Map
        foreach (string n in new[] { "T_Lantai_Normal", "T_Plafon_Normal", "T_Dinding_Normal", "T_Kolom_Normal" })
        {
            SetAsNormalMap(n);
        }
        SetAniso("T_Lantai_Albedo", 8);

        // 2. Buat material
        Dictionary<string, Material> created = new Dictionary<string, Material>();

        created["M_Lantai"] = CreateLit("M_Lantai", Tex("T_Lantai_Albedo", missing), Tex("T_Lantai_Normal", missing), null,
            Color.white, 0.0f, 0.80f);
        created["M_Plafon"] = CreateLit("M_Plafon", Tex("T_Plafon_Albedo", missing), Tex("T_Plafon_Normal", missing), Tex("T_Plafon_Emission", missing),
            Color.white, 0.0f, 0.20f);
        created["M_Dinding"] = CreateLit("M_Dinding", Tex("T_Dinding_Albedo", missing), Tex("T_Dinding_Normal", missing), null,
            Color.white, 0.0f, 0.10f);
        created["M_Kolom"] = CreateLit("M_Kolom", Tex("T_Kolom_Albedo", missing), Tex("T_Kolom_Normal", missing), null,
            Color.white, 0.0f, 0.10f);
        created["M_Atap"] = CreateLit("M_Atap", Tex("T_Atap_Albedo", missing), null, null,
            Color.white, 0.0f, 0.10f);
        created["M_RangkaJendela"] = CreateLit("M_RangkaJendela", null, null, null,
            new Color(0.90f, 0.92f, 0.93f, 1f), 0.5f, 0.55f);

        Material glass = CreateLit("M_Kaca", null, null, null, new Color(0.65f, 0.80f, 0.90f, 0.25f), 0.0f, 0.95f);
        MakeTransparent(glass);
        created["M_Kaca"] = glass;

        // Bonus: untuk pintu nanti (belum dipakai model)
        Texture2D doorTex = FindTexture("T_PintuKayu_Albedo");
        if (doorTex != null)
        {
            CreateLit("M_PintuKayu", doorTex, null, null, Color.white, 0.0f, 0.40f);
        }

        AssetDatabase.SaveAssets();

        // 3. Pasang ke model FBX
        string modelPath = FindModelPath();
        string modelMessage;
        if (modelPath == null)
        {
            modelMessage = "Model " + ModelName + ".fbx belum ditemukan di Assets. Material tetap dibuat; masukkan FBX-nya lalu jalankan menu ini lagi.";
        }
        else
        {
            modelMessage = RemapModel(modelPath, created);
        }

        AssetDatabase.Refresh();

        string message = "Material dibuat di " + MaterialFolder + ".\n\n" + modelMessage;
        if (missing.Count > 0)
        {
            message += "\n\nTekstur yang tidak ditemukan:\n- " + string.Join("\n- ", missing);
        }
        EditorUtility.DisplayDialog("Gedung Labter", message, "OK");
    }

    // ------------------------------------------------------------------

    private static string RemapModel(string modelPath, Dictionary<string, Material> created)
    {
        ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer == null) return "Gagal membaca pengaturan impor model.";

        importer.addCollider = true; // setiap mesh mendapat Mesh Collider supaya drone tidak menembus bangunan

        int remapped = 0;
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(modelPath))
        {
            Material embedded = obj as Material;
            if (embedded == null) continue;

            if (created.TryGetValue(embedded.name, out Material target))
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), target);
                remapped++;
            }
        }

        importer.SaveAndReimport();

        if (remapped == 0)
        {
            return "Model ditemukan, tetapi tidak ada material bawaan yang bisa dihubungkan.\n" +
                   "Buka pengaturan impor model > tab Materials, pastikan Material Creation Mode bukan None dan Location = Use Embedded Materials, lalu jalankan menu ini lagi.";
        }

        return remapped + " material model sudah dihubungkan ke material baru, dan Generate Colliders diaktifkan.";
    }

    private static Material CreateLit(string name, Texture2D albedo, Texture2D normal, Texture2D emission,
                                      Color color, float metallic, float smoothness)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = mat == null;

        if (isNew)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
        }

        mat.color = color;
        if (albedo != null) mat.mainTexture = albedo;

        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        else if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

        if (normal != null && mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
        }

        if (emission != null && mat.HasProperty("_EmissionMap"))
        {
            mat.SetTexture("_EmissionMap", emission);
            mat.SetColor("_EmissionColor", new Color(1f, 1f, 0.95f) * 1.6f);
            mat.EnableKeyword("_EMISSION");
        }

        if (isNew) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);

        return mat;
    }

    // Kaca transparan (Surface Type = Transparent pada URP Lit)
    private static void MakeTransparent(Material mat)
    {
        if (!mat.HasProperty("_Surface")) return;

        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(mat);
    }

    // ------------------------------------------------------------------

    private static Texture2D FindTexture(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name)
            {
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }
        return null;
    }

    private static Texture2D Tex(string name, List<string> missing)
    {
        Texture2D t = FindTexture(name);
        if (t == null) missing.Add(name + ".png");
        return t;
    }

    private static string FindTexturePath(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name) return path;
        }
        return null;
    }

    private static void SetAsNormalMap(string name)
    {
        string path = FindTexturePath(name);
        if (path == null) return;

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
    }

    private static void SetAniso(string name, int level)
    {
        string path = FindTexturePath(name);
        if (path == null) return;

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.anisoLevel != level)
        {
            importer.anisoLevel = level;
            importer.SaveAndReimport();
        }
    }

    private static string FindModelPath()
    {
        foreach (string guid in AssetDatabase.FindAssets(ModelName + " t:Model"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == ModelName) return path;
        }
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
#endif
