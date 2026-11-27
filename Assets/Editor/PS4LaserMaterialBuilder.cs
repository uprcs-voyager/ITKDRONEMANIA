using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PS4LaserMaterialBuilder
{
    private const string BaseFolder = "Assets/prefabs/LaserFence";
    private const string MaterialsFolder = "Assets/prefabs/LaserFence/Materials";
    private const string ModelAssetPath = "Assets/prefabs/LaserFence/PagarLaser_PS4.obj";
    private const string PrefabAssetPath = "Assets/prefabs/LaserFence/PagarLaser_PS4.prefab";

    private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
    private const string CustomLaserShaderName = "Custom/URP/PS4LaserBeam";

    [MenuItem("Tools/LaserFence/Build PS4 Materials & Assign Prefab")]
    public static void BuildAndAssign()
    {
        Shader urpLitShader = Shader.Find(UrpLitShaderName);
        Shader laserShader = Shader.Find(CustomLaserShaderName);

        if (urpLitShader == null)
        {
            Debug.LogError($"[PS4LaserMaterialBuilder] Shader '{UrpLitShaderName}' tidak ditemukan. Pastikan proyek menggunakan URP.");
            return;
        }

        if (laserShader == null)
        {
            Debug.LogError($"[PS4LaserMaterialBuilder] Shader '{CustomLaserShaderName}' tidak ditemukan. Periksa nama shader di PS4LaserBeam.shader.");
            return;
        }

        EnsureFolderExists(BaseFolder, "Materials");

        Material matGunmetal;
        Material matEmitter;
        Material matCore;
        Material matPlasma;

        AssetDatabase.StartAssetEditing();
        try
        {
            // 1. MAT_Pillar_Gunmetal
            matGunmetal = CreateOrLoadMaterial($"{MaterialsFolder}/MAT_Pillar_Gunmetal.mat", urpLitShader);
            ConfigureGunmetalMaterial(matGunmetal);

            // 2. MAT_Emitter_Accent
            matEmitter = CreateOrLoadMaterial($"{MaterialsFolder}/MAT_Emitter_Accent.mat", urpLitShader);
            ConfigureEmitterMaterial(matEmitter);

            // 3. MAT_Laser_Core
            matCore = CreateOrLoadMaterial($"{MaterialsFolder}/MAT_Laser_Core.mat", laserShader);
            ConfigureLaserCoreMaterial(matCore);

            // 4. MAT_Laser_PlasmaShell
            matPlasma = CreateOrLoadMaterial($"{MaterialsFolder}/MAT_Laser_PlasmaShell.mat", laserShader);
            ConfigurePlasmaShellMaterial(matPlasma);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var materialMap = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase)
        {
            { "MAT_Pillar_Gunmetal", matGunmetal },
            { "MAT_Emitter_Accent", matEmitter },
            { "MAT_Laser_Core", matCore },
            { "MAT_Laser_PlasmaShell", matPlasma }
        };

        Material[] orderedFallback = { matGunmetal, matEmitter, matCore, matPlasma };
        AssignMaterialsToPrefab(materialMap, orderedFallback);

        Debug.Log("[PS4LaserMaterialBuilder] Konfigurasi 4 material PS4 dan pemasangan ke prefab PagarLaser_PS4 selesai.");
    }

    private static void ConfigureGunmetalMaterial(Material mat)
    {
        if (ColorUtility.TryParseHtmlString("#24282E", out Color baseColor))
        {
            mat.SetColor("_BaseColor", baseColor);
        }

        mat.SetFloat("_Metallic", 0.85f);
        mat.SetFloat("_Smoothness", 0.62f);
        mat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
    }

    private static void ConfigureEmitterMaterial(Material mat)
    {
        if (ColorUtility.TryParseHtmlString("#3A0505", out Color baseColor))
        {
            mat.SetColor("_BaseColor", baseColor);
        }

        mat.SetFloat("_Metallic", 0.1f);
        mat.SetFloat("_Smoothness", 0.5f);

        // Aktifkan Emission dengan HDR Intensity 2.5 (skala linear 2^2.5)
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        Color emissionBase = new Color(1.0f, 0.06f, 0.04f, 1.0f);
        Color hdrEmission = emissionBase * Mathf.Pow(2f, 2.5f);
        mat.SetColor("_EmissionColor", hdrEmission);

        EditorUtility.SetDirty(mat);
    }

    private static void ConfigureLaserCoreMaterial(Material mat)
    {
        Color coreBase = new Color(1.0f, 0.65f, 0.65f, 1.0f);
        Color hdrCore = coreBase * Mathf.Pow(2f, 4.5f);

        SetShaderColorSmart(mat, hdrCore, new[] { "_LaserColor", "_BaseColor", "_Color" }, "Laser Color");
        SetShaderFloatSmart(mat, 1.8f, new[] { "_EdgeSoftness", "_FresnelPower" }, "Edge Softness");
        SetShaderFloatSmart(mat, 1.5f, new[] { "_CenterLineBoost", "_CenterBoost" }, "Center Line Boost");

        EditorUtility.SetDirty(mat);
    }

    private static void ConfigurePlasmaShellMaterial(Material mat)
    {
        Color plasmaBase = new Color(1.0f, 0.04f, 0.02f, 1.0f);
        Color hdrPlasma = plasmaBase * Mathf.Pow(2f, 2.2f);

        SetShaderColorSmart(mat, hdrPlasma, new[] { "_LaserColor", "_BaseColor", "_Color" }, "Laser Color");
        SetShaderFloatSmart(mat, 2.8f, new[] { "_EdgeSoftness", "_FresnelPower" }, "Edge Softness");
        SetShaderFloatSmart(mat, 7.5f, new[] { "_EnergyScrollSpeed", "_ScrollSpeed" }, "Energy Scroll Speed");
        SetShaderFloatSmart(mat, 20.0f, new[] { "_PlasmaWaveFrequency", "_WaveFrequency" }, "Plasma Wave Frequency");

        EditorUtility.SetDirty(mat);
    }

    private static void AssignMaterialsToPrefab(Dictionary<string, Material> materialMap, Material[] orderedFallback)
    {
        GameObject prefabRoot = null;
        bool createdNewPrefab = false;

        if (File.Exists(PrefabAssetPath))
        {
            prefabRoot = PrefabUtility.LoadPrefabContents(PrefabAssetPath);
        }
        else
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssetPath);
            if (modelAsset == null)
            {
                Debug.LogWarning($"[PS4LaserMaterialBuilder] Asset '{PrefabAssetPath}' maupun '{ModelAssetPath}' tidak ditemukan. Material sudah dibuat di '{MaterialsFolder}', silakan pasang manual jika path berbeda.");
                return;
            }

            prefabRoot = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            createdNewPrefab = true;
        }

        try
        {
            MeshRenderer[] renderers = prefabRoot.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer renderer in renderers)
            {
                Material[] currentMats = renderer.sharedMaterials;
                for (int i = 0; i < currentMats.Length; i++)
                {
                    Material matched = null;

                    if (currentMats[i] != null)
                    {
                        foreach (var kvp in materialMap)
                        {
                            if (currentMats[i].name.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                matched = kvp.Value;
                                break;
                            }
                        }
                    }

                    // Fallback berdasarkan urutan sub-mesh jika slot masih Default-Material / null
                    if (matched == null && i < orderedFallback.Length)
                    {
                        matched = orderedFallback[i];
                    }

                    if (matched != null)
                    {
                        currentMats[i] = matched;
                    }
                }

                renderer.sharedMaterials = currentMats;
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabAssetPath);
        }
        finally
        {
            if (createdNewPrefab)
            {
                UnityEngine.Object.DestroyImmediate(prefabRoot);
            }
            else
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }
    }

    private static Material CreateOrLoadMaterial(string assetPath, Shader shader)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (existing != null)
        {
            if (existing.shader != shader)
            {
                existing.shader = shader;
            }
            return existing;
        }

        Material created = new Material(shader);
        AssetDatabase.CreateAsset(created, assetPath);
        return created;
    }

    private static void EnsureFolderExists(string parentFolder, string newFolderName)
    {
        string fullPath = $"{parentFolder}/{newFolderName}";
        if (!AssetDatabase.IsValidFolder(fullPath))
        {
            AssetDatabase.CreateFolder(parentFolder, newFolderName);
        }
    }

    private static void SetShaderColorSmart(Material mat, Color value, string[] candidateNames, string displayKeyword)
    {
        string resolved = ResolvePropertyName(mat.shader, ShaderPropertyType.Color, candidateNames, displayKeyword);
        if (!string.IsNullOrEmpty(resolved))
        {
            mat.SetColor(resolved, value);
        }
        else
        {
            Debug.LogWarning($"[PS4LaserMaterialBuilder] Properti Color '{displayKeyword}' tidak ditemukan pada shader '{mat.shader.name}'.");
        }
    }

    private static void SetShaderFloatSmart(Material mat, float value, string[] candidateNames, string displayKeyword)
    {
        string resolved = ResolvePropertyName(mat.shader, ShaderPropertyType.Float, candidateNames, displayKeyword);
        if (!string.IsNullOrEmpty(resolved))
        {
            mat.SetFloat(resolved, value);
        }
        else
        {
            Debug.LogWarning($"[PS4LaserMaterialBuilder] Properti Float/Range '{displayKeyword}' tidak ditemukan pada shader '{mat.shader.name}'.");
        }
    }

    private static string ResolvePropertyName(Shader shader, ShaderPropertyType expectedType, string[] candidateNames, string displayKeyword)
    {
        foreach (string candidate in candidateNames)
        {
            if (shader.FindPropertyIndex(candidate) != -1)
            {
                return candidate;
            }
        }

        int count = shader.GetPropertyCount();
        for (int i = 0; i < count; i++)
        {
            ShaderPropertyType propType = shader.GetPropertyType(i);
            bool typeMatches = propType == expectedType ||
                               (expectedType == ShaderPropertyType.Float && propType == ShaderPropertyType.Range);

            if (!typeMatches) continue;

            string description = shader.GetPropertyDescription(i);
            if (description.IndexOf(displayKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return shader.GetPropertyName(i);
            }
        }

        return null;
    }
}