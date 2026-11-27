#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

// TARUH DI FOLDER Assets/Editor.
// Membuat material untuk SEMUA skin lewat menu: Tools > ITK Drone Mania > Buat Material Skin Drone
// Syarat: file Skin_<Nama>_Body.png ada di Assets/Skins. Skin yang teksturnya belum ada akan dilewati.
// Aman dijalankan berulang: material yang sudah ada diperbarui, bukan dibuat ganda.
public static class DroneSkinMaterialBuilder
{
    private const string SkinFolder = "Assets/Skins";
    private const string MaterialFolder = "Assets/Skins/Materials";

    private class SkinDef
    {
        public string name;          // contoh: Skin_Futuristik (tekstur: Skin_Futuristik_Body.png)
        public string propColorHex;  // warna baling-baling
        public float bodyMetallic, bodySmoothness, propMetallic, propSmoothness;

        public SkinDef(string name, string propColorHex, float bodyMetallic, float bodySmoothness, float propMetallic, float propSmoothness)
        {
            this.name = name;
            this.propColorHex = propColorHex;
            this.bodyMetallic = bodyMetallic;
            this.bodySmoothness = bodySmoothness;
            this.propMetallic = propMetallic;
            this.propSmoothness = propSmoothness;
        }
    }

    private static readonly SkinDef[] Skins =
    {
        new SkinDef("Skin_Futuristik", "#0A1A45", 0.35f, 0.65f, 0.20f, 0.60f),
        new SkinDef("Skin_Industrial", "#3B3F46", 0.55f, 0.35f, 0.40f, 0.40f),
        new SkinDef("Skin_Elektro",    "#5E1015", 0.40f, 0.60f, 0.25f, 0.55f),
        new SkinDef("Skin_Informatika","#14402A", 0.50f, 0.70f, 0.30f, 0.60f),
    };

    [MenuItem("Tools/ITK Drone Mania/Buat Material Skin Drone")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            AssetDatabase.CreateFolder(SkinFolder, "Materials");
        }

        int created = 0;
        StringBuilder missing = new StringBuilder();

        foreach (SkinDef def in Skins)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(SkinFolder + "/" + def.name + "_Body.png");
            if (texture == null)
            {
                missing.AppendLine("- " + def.name + "_Body.png");
                continue;
            }

            CreateMaterial(def.name + "_Body", texture, Color.white, def.bodyMetallic, def.bodySmoothness);
            CreateMaterial(def.name + "_Props", null, Hex(def.propColorHex), def.propMetallic, def.propSmoothness);
            created++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string message = created + " skin diproses. Material ada di " + MaterialFolder + ".";
        if (missing.Length > 0)
        {
            message += "\n\nTekstur berikut belum ditemukan di " + SkinFolder + ":\n" + missing;
        }
        EditorUtility.DisplayDialog("Skin Drone", message, "OK");
    }

    private static void CreateMaterial(string name, Texture2D texture, Color color, float metallic, float smoothness)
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

        // .color dan .mainTexture otomatis memetakan ke _BaseColor/_BaseMap (URP) atau _Color/_MainTex (Standard)
        mat.color = color;
        mat.mainTexture = texture;

        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        else if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

        if (isNew) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
#endif