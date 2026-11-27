#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Simpan file ini di: Assets/Editor/WarehouseArenaBuilder.cs
// Menu: Tools > ITK Drone Mania > Bangun Warehouse dan Bake Pencahayaan
public static class WarehouseArenaBuilder
{
    private const string TargetBuildingName = "Gedung_Labter_Textured";
    private const string ArenaRootName = "Warehouse_Arena";
    private const string MaterialFolder = "Assets/Labter/Materials";
    private const string WallMaterialPath = MaterialFolder + "/M_WarehouseWall.mat";

    [MenuItem("Tools/ITK Drone Mania/Bangun Warehouse dan Bake Pencahayaan")]
    public static void BuildAndBake()
    {
        GameObject building = GameObject.Find(TargetBuildingName);
        if (building == null)
        {
            EditorUtility.DisplayDialog(
                "Gedung Tidak Ditemukan",
                "Objek '" + TargetBuildingName + "' tidak ditemukan di Scene aktif.\nPastikan gedung sudah ada di Hierarchy sebelum menjalankan menu ini.",
                "OK"
            );
            return;
        }

        // 1. Hitung ukuran dan posisi gedung secara otomatis
        Bounds bBounds = CalculateBounds(building);
        float innerWidth = Mathf.Max(200f, bBounds.size.x + 120f);
        float innerLength = Mathf.Max(200f, bBounds.size.z + 120f);
        float innerHeight = Mathf.Max(60f, bBounds.size.y + 38f);
        float wallThickness = 2f;

        // 2. Matikan Directional Light (matahari) dan ubah lingkungan menjadi gelap
        DisableDirectionalLights();
        SetupDarkEnvironment();

        // 3. Buat material dinding warehouse beton gelap semi-matte
        Material wallMat = GetOrCreateWarehouseMaterial();

        // 4. Hapus Warehouse_Arena lama jika skrip dijalankan ulang
        GameObject existingArena = GameObject.Find(ArenaRootName);
        if (existingArena != null)
        {
            Undo.DestroyObjectImmediate(existingArena);
        }

        GameObject arenaRoot = new GameObject(ArenaRootName);
        Undo.RegisterCreatedObjectUndo(arenaRoot, "Buat Warehouse Arena");
        arenaRoot.transform.position = new Vector3(bBounds.center.x, bBounds.min.y, bBounds.center.z);

        // 5. Bangun 6 sisi ruangan tertutup (Lantai, Atap, 4 Dinding) dengan BoxCollider
        CreateWall(arenaRoot.transform, "WH_Floor",
            new Vector3(0f, -wallThickness * 0.5f - 0.05f, 0f),
            new Vector3(innerWidth + wallThickness * 2f, wallThickness, innerLength + wallThickness * 2f),
            wallMat);

        CreateWall(arenaRoot.transform, "WH_Ceiling",
            new Vector3(0f, innerHeight + wallThickness * 0.5f, 0f),
            new Vector3(innerWidth + wallThickness * 2f, wallThickness, innerLength + wallThickness * 2f),
            wallMat);

        CreateWall(arenaRoot.transform, "WH_Wall_North",
            new Vector3(0f, innerHeight * 0.5f, innerLength * 0.5f + wallThickness * 0.5f),
            new Vector3(innerWidth + wallThickness * 2f, innerHeight, wallThickness),
            wallMat);

        CreateWall(arenaRoot.transform, "WH_Wall_South",
            new Vector3(0f, innerHeight * 0.5f, -innerLength * 0.5f - wallThickness * 0.5f),
            new Vector3(innerWidth + wallThickness * 2f, innerHeight, wallThickness),
            wallMat);

        CreateWall(arenaRoot.transform, "WH_Wall_East",
            new Vector3(innerWidth * 0.5f + wallThickness * 0.5f, innerHeight * 0.5f, 0f),
            new Vector3(wallThickness, innerHeight, innerLength),
            wallMat);

        CreateWall(arenaRoot.transform, "WH_Wall_West",
            new Vector3(-innerWidth * 0.5f - wallThickness * 0.5f, innerHeight * 0.5f, 0f),
            new Vector3(wallThickness, innerHeight, innerLength),
            wallMat);

        // 6. Pasang 6 lampu sorot (Spot Light - Baked) di sudut atas dan tengah sisi panjang
        SetupCornerSpotlights(arenaRoot.transform, bBounds, innerWidth, innerLength, innerHeight);

        // 7. Buat Light Probe Group di ruang terbang luar gedung agar drone ikut tersorot cahaya
        SetupExteriorLightProbes(arenaRoot.transform, bBounds, innerWidth, innerLength, innerHeight);

        // 8. Tandai seluruh Warehouse_Arena sebagai Static untuk Lightmapping
        StaticEditorFlags flags = StaticEditorFlags.ContributeGI
                                 | StaticEditorFlags.OccluderStatic
                                 | StaticEditorFlags.OccludeeStatic
                                 | StaticEditorFlags.BatchingStatic
                                 | StaticEditorFlags.ReflectionProbeStatic;
        SetStaticRecursive(arenaRoot, flags);

        // 9. Pastikan kualitas bake optimal & mulai Generate Lighting secara otomatis
        Lightmapping.bakedGI = true;
        Lightmapping.realtimeGI = false;
        Lightmapping.BakeAsync();

        EditorUtility.DisplayDialog(
            "Warehouse Arena Selesai Dibuat",
            "Matahari dimatikan, ruangan warehouse tertutup (" + Mathf.RoundToInt(innerWidth) + "m x " +
            Mathf.RoundToInt(innerHeight) + "m x " + Mathf.RoundToInt(innerLength) +
            "m) dan 6 lampu sorot Baked telah terpasang.\n\nProses Generate Lighting sedang berjalan di pojok kanan bawah.",
            "OK"
        );
    }

    private static Bounds CalculateBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(root.transform.position, new Vector3(40f, 20f, 120f));
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    private static void DisableDirectionalLights()
    {
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in lights)
        {
            if (l.type == LightType.Directional && l.gameObject.activeInHierarchy)
            {
                Undo.RecordObject(l.gameObject, "Matikan Matahari");
                l.gameObject.SetActive(false);
            }
        }
    }

    private static void SetupDarkEnvironment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.051f, 0.063f, 0.082f, 1f); // #0D1015
        RenderSettings.reflectionIntensity = 0.4f;

        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.071f, 0.082f, 0.110f, 1f); // #12151C
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.003f;
    }

    private static Material GetOrCreateWarehouseMaterial()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Labter"))
            AssetDatabase.CreateFolder("Assets", "Labter");
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Labter", "Materials");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(WallMaterialPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, WallMaterialPath);
        }

        mat.color = new Color(0.168f, 0.180f, 0.200f, 1f); // Beton gelap #2B2E33
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mat.color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
        else if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.25f);

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    private static void CreateWall(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = scale;

        MeshRenderer mr = wall.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = mat;
    }

    private static void SetupCornerSpotlights(Transform parent, Bounds bBounds, float innerW, float innerL, float innerH)
    {
        GameObject lightGroup = new GameObject("WH_Spotlights");
        lightGroup.transform.SetParent(parent, false);

        float hx = innerW * 0.5f - 6f;
        float hz = innerL * 0.5f - 6f;
        float ly = innerH - 3f;

        List<Vector3> localPositions = new List<Vector3>
        {
            new Vector3(-hx, ly, -hz),
            new Vector3( hx, ly, -hz),
            new Vector3(-hx, ly,  hz),
            new Vector3( hx, ly,  hz),
        };

        // Tambahkan 2 lampu sorot tambahan di tengah sisi panjang gedung
        if (innerL >= innerW)
        {
            localPositions.Add(new Vector3(-hx, ly, 0f));
            localPositions.Add(new Vector3( hx, ly, 0f));
        }
        else
        {
            localPositions.Add(new Vector3(0f, ly, -hz));
            localPositions.Add(new Vector3(0f, ly,  hz));
        }

        float maxDist = Mathf.Sqrt(hx * hx + ly * ly + hz * hz);
        float spotRange = Mathf.Max(180f, maxDist * 1.35f);

        for (int i = 0; i < localPositions.Count; i++)
        {
            GameObject spotObj = new GameObject("WH_SpotLight_" + (i + 1));
            spotObj.transform.SetParent(lightGroup.transform, false);
            spotObj.transform.localPosition = localPositions[i];

            // Arahkan lampu sorot ke dinding atas & atap gedung
            Vector3 worldPos = spotObj.transform.position;
            Vector3 nearestSurface = new Vector3(
                Mathf.Clamp(worldPos.x, bBounds.min.x, bBounds.max.x),
                bBounds.min.y + bBounds.size.y * 0.65f,
                Mathf.Clamp(worldPos.z, bBounds.min.z, bBounds.max.z)
            );
            Vector3 centerUpper = new Vector3(bBounds.center.x, bBounds.min.y + bBounds.size.y * 0.65f, bBounds.center.z);
            spotObj.transform.LookAt(Vector3.Lerp(nearestSurface, centerUpper, 0.45f));

            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.lightmapBakeType = LightmapBakeType.Baked;
            spot.range = spotRange;
            spot.spotAngle = 75f;
            spot.innerSpotAngle = 45f;
            spot.intensity = 6500f;
            spot.color = new Color(0.95f, 0.97f, 1.0f, 1f);
            spot.shadows = LightShadows.Soft;
        }
    }

    private static void SetupExteriorLightProbes(Transform parent, Bounds bBounds, float innerW, float innerL, float innerH)
    {
        GameObject probeObj = new GameObject("WH_ExteriorLightProbes");
        probeObj.transform.SetParent(parent, false);
        LightProbeGroup lpg = probeObj.AddComponent<LightProbeGroup>();

        Bounds paddedBuilding = bBounds;
        paddedBuilding.Expand(3f);

        List<Vector3> probes = new List<Vector3>();
        float halfW = innerW * 0.45f;
        float halfL = innerL * 0.45f;
        float stepXZ = 24f;
        float stepY = 14f;

        for (float x = -halfW; x <= halfW; x += stepXZ)
        {
            for (float z = -halfL; z <= halfL; z += stepXZ)
            {
                for (float y = 2f; y <= innerH - 4f; y += stepY)
                {
                    Vector3 localPos = new Vector3(x, y, z);
                    Vector3 worldPos = probeObj.transform.TransformPoint(localPos);
                    if (!paddedBuilding.Contains(worldPos))
                    {
                        probes.Add(localPos);
                    }
                }
            }
        }

        lpg.probePositions = probes.ToArray();
    }

    private static void SetStaticRecursive(GameObject obj, StaticEditorFlags flags)
    {
        GameObjectUtility.SetStaticEditorFlags(obj, flags);
        foreach (Transform child in obj.transform)
        {
            SetStaticRecursive(child.gameObject, flags);
        }
    }
}
#endif