#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Simpan file ini di: Assets/Editor/WarehouseBulbBuilder.cs
// Menu: Tools > ITK Drone Mania > Pasang Visual Bola Lampu Warehouse
public static class WarehouseBulbBuilder
{
    private const string MaterialFolder = "Assets/Labter/Materials";
    private const string BulbMaterialPath = MaterialFolder + "/M_WarehouseBulb.mat";
    private const string BulbObjectName = "Bulb_Visual";

    [MenuItem("Tools/ITK Drone Mania/Pasang Visual Bola Lampu Warehouse")]
    public static void BuildBulbs()
    {
        List<Transform> spotTargets = FindWarehouseSpotlights();
        if (spotTargets.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Lampu Sorot Tidak Ditemukan",
                "Tidak ditemukan objek 'WH_Spotlights' atau 'WH_SpotLight_*' di Scene aktif.\nPastikan skrip WarehouseArenaBuilder sudah dijalankan terlebih dahulu.",
                "OK"
            );
            return;
        }

        Material bulbMat = GetOrCreateBulbMaterial();
        int createdCount = 0;

        foreach (Transform spot in spotTargets)
        {
            // Hapus Bulb_Visual lama jika skrip dijalankan ulang agar tidak menumpuk
            Transform existingBulb = spot.Find(BulbObjectName);
            if (existingBulb != null)
            {
                Undo.DestroyObjectImmediate(existingBulb.gameObject);
            }

            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Undo.RegisterCreatedObjectUndo(bulb, "Pasang Visual Bola Lampu");
            bulb.name = BulbObjectName;
            bulb.transform.SetParent(spot, false);
            bulb.transform.localPosition = Vector3.zero;
            bulb.transform.localRotation = Quaternion.identity;
            bulb.transform.localScale = new Vector3(2.8f, 2.8f, 2.8f);

            // Hapus Collider agar tidak membebani fisika drone
            SphereCollider col = bulb.GetComponent<SphereCollider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            // Matikan bayangan & biarkan non-static agar tidak merusak hasil bake lightmap yang sudah ada
            MeshRenderer mr = bulb.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = bulbMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            GameObjectUtility.SetStaticEditorFlags(bulb, 0);
            createdCount++;
        }

        EditorUtility.DisplayDialog(
            "Bola Lampu Terpasang",
            "Berhasil memasang " + createdCount + " visual bola lampu menyala pada sudut atas warehouse.\nTidak perlu melakukan Generate Lighting ulang.",
            "OK"
        );
    }

    private static List<Transform> FindWarehouseSpotlights()
    {
        List<Transform> targets = new List<Transform>();

        GameObject group = GameObject.Find("WH_Spotlights");
        if (group != null)
        {
            foreach (Transform child in group.transform)
            {
                targets.Add(child);
            }
            return targets;
        }

        // Cadangan jika hierarki induk diubah namanya
        Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in allLights)
        {
            if (l.type == LightType.Spot && l.gameObject.name.StartsWith("WH_SpotLight"))
            {
                targets.Add(l.transform);
            }
        }

        return targets;
    }

    private static Material GetOrCreateBulbMaterial()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Labter"))
            AssetDatabase.CreateFolder("Assets", "Labter");
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Labter", "Materials");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(BulbMaterialPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, BulbMaterialPath);
        }

        Color baseWhite = new Color(0.95f, 0.98f, 1.0f, 1f);
        Color hdrEmission = new Color(0.92f, 0.96f, 1.0f, 1f) * 6.0f; // HDR Intensity = 6

        mat.color = baseWhite;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseWhite);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.9f);

        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", hdrEmission);

        // RealtimeEmissive agar langsung menyala untuk Bloom tanpa memicu re-bake lightmap
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        // GPU Instancing agar ke-6 bola lampu dirender dalam 1 draw call
        mat.enableInstancing = true;

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
#endif