#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Membuat 4 material skin lewat menu: Tools > ITK Drone Mania > Buat Material Skin Drone
// Syarat: Skin_Futuristik_Body.png dan Skin_Industrial_Body.png sudah ada di Assets/Skins.
public static class DroneSkinMaterialBuilder
{
    private const string SkinFolder = "Assets/Skins";
    private const string MaterialFolder = "Assets/Skins/Materials";

    [MenuItem("Tools/ITK Drone Mania/Buat Material Skin Drone")]
    public static void Build()
    {
        Texture2D futuristik = AssetDatabase.LoadAssetAtPath<Texture2D>(SkinFolder + "/Skin_Futuristik_Body.png");
        Texture2D industrial = AssetDatabase.LoadAssetAtPath<Texture2D>(SkinFolder + "/Skin_Industrial_Body.png");

        if (futuristik == null || industrial == null)
        {
            EditorUtility.DisplayDialog(
                "Skin Drone",
                "Texture belum ditemukan.\nTaruh Skin_Futuristik_Body.png dan Skin_Industrial_Body.png di folder Assets/Skins, lalu jalankan menu ini lagi.",
                "OK");
            return;
        }

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            AssetDatabase.CreateFolder(SkinFolder, "Materials");
        }

        // nama, texture, warna dasar, metallic, smoothness
        CreateMaterial("Skin_Futuristik_Body", futuristik, Color.white, 0.35f, 0.65f);
        CreateMaterial("Skin_Futuristik_Props", null, Hex("#0A1A45"), 0.20f, 0.60f);
        CreateMaterial("Skin_Industrial_Body", industrial, Color.white, 0.55f, 0.35f);
        CreateMaterial("Skin_Industrial_Props", null, Hex("#3B3F46"), 0.40f, 0.40f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Skin Drone", "4 material berhasil dibuat di " + MaterialFolder, "OK");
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
