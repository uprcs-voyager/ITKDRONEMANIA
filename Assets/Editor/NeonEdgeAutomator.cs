using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class NeonEdgeAutomator : EditorWindow
{
    private const string RootFolder = "Assets/NeonEdgeGenerated";
    private const string MeshFolder = RootFolder + "/Meshes";
    private const string ShaderPath = RootFolder + "/HybridNeonEdge.shader";
    private const string MaterialPath = RootFolder + "/Mat_HybridNeonEdge.mat";

    private Color baseColor = new Color(0.05f, 0.06f, 0.10f, 1.0f);
    private Color neonColor = new Color(0.0f, 0.85f, 1.0f, 1.0f);
    private float edgeThickness = 2.0f;
    private float fresnelPower = 4.0f;
    private float neonIntensity = 2.8f;
    private float sharpAngleThreshold = 30.0f;
    private bool includeChildren = true;
    private bool markBatchingStatic = true;

    [MenuItem("Tools/Neon Edge Automator")]
    public static void ShowWindow()
    {
        GetWindow<NeonEdgeAutomator>("Neon Edge Tool");
    }

    private void OnGUI()
    {
        GUILayout.Label("Pengaturan Visual Neon (Lengkung & Sudut Tajam)", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        baseColor = EditorGUILayout.ColorField("Warna Dasar Objek", baseColor);
        neonColor = EditorGUILayout.ColorField("Warna Cahaya Neon", neonColor);
        edgeThickness = EditorGUILayout.Slider("Ketebalan Garis Kotak (px)", edgeThickness, 1.0f, 6.0f);
        fresnelPower = EditorGUILayout.Slider("Ketipisan Tepi Lengkung", fresnelPower, 1.0f, 10.0f);
        neonIntensity = EditorGUILayout.Slider("Intensitas Pendaran (HDR)", neonIntensity, 1.0f, 8.0f);

        EditorGUILayout.Space(8);
        GUILayout.Label("Opsi Deteksi & Optimasi", EditorStyles.boldLabel);
        sharpAngleThreshold = EditorGUILayout.Slider("Batas Sudut Tajam (°)", sharpAngleThreshold, 10.0f, 80.0f);
        includeChildren = EditorGUILayout.Toggle("Sertakan Child Objects", includeChildren);
        markBatchingStatic = EditorGUILayout.Toggle("Aktifkan Batching Static", markBatchingStatic);

        EditorGUILayout.Space(12);

        if (GUILayout.Button("Terapkan ke Objek Terpilih", GUILayout.Height(34)))
        {
            ApplyToSelectedObjects();
        }

        if (GUILayout.Button("Update Warna & Ketebalan Material Saja", GUILayout.Height(24)))
        {
            Material mat = EnsureMaterialAsset();
            UpdateMaterialProperties(mat);
            Debug.Log("[NeonEdgeAutomator] Properti material berhasil diperbarui.");
        }
    }

    private void ApplyToSelectedObjects()
    {
        GameObject[] selectedObjects = Selection.gameObjects;
        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "Tidak Ada Objek Terpilih",
                "Pilih minimal satu GameObject di Hierarchy atau Scene terlebih dahulu.",
                "OK"
            );
            return;
        }

        EnsureFolders();
        Material sharedNeonMat = EnsureMaterialAsset();
        UpdateMaterialProperties(sharedNeonMat);

        HashSet<MeshRenderer> targetRenderers = new HashSet<MeshRenderer>();
        foreach (GameObject go in selectedObjects)
        {
            if (includeChildren)
            {
                foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    targetRenderers.Add(mr);
                }
            }
            else
            {
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    targetRenderers.Add(mr);
                }
            }
        }

        if (targetRenderers.Count == 0)
        {
            Debug.LogWarning("[NeonEdgeAutomator] Tidak ditemukan komponen MeshRenderer pada objek terpilih.");
            return;
        }

        Dictionary<Mesh, Mesh> bakedMeshCache = new Dictionary<Mesh, Mesh>();
        List<UnityEngine.Object> undoTargets = new List<UnityEngine.Object>();

        foreach (MeshRenderer mr in targetRenderers)
        {
            undoTargets.Add(mr);
            undoTargets.Add(mr.gameObject);
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf != null) undoTargets.Add(mf);
        }

        Undo.RecordObjects(undoTargets.ToArray(), "Apply Hybrid Neon Edge");

        int processedCount = 0;
        foreach (MeshRenderer mr in targetRenderers)
        {
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Mesh originalMesh = mf.sharedMesh;
                if (!bakedMeshCache.TryGetValue(originalMesh, out Mesh bakedMesh))
                {
                    bakedMesh = GetOrCreateBakedMeshAsset(originalMesh, sharpAngleThreshold);
                    bakedMeshCache[originalMesh] = bakedMesh;
                }
                mf.sharedMesh = bakedMesh;
            }

            int slotCount = Mathf.Max(1, mr.sharedMaterials.Length);
            Material[] newSlots = new Material[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                newSlots[i] = sharedNeonMat;
            }
            mr.sharedMaterials = newSlots;

            if (markBatchingStatic)
            {
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(mr.gameObject);
                GameObjectUtility.SetStaticEditorFlags(
                    mr.gameObject,
                    flags | StaticEditorFlags.BatchingStatic
                );
            }

            processedCount++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[NeonEdgeAutomator] Selesai menerapkan Hybrid Neon Edge ke {processedCount} objek dengan 1 Shared Material.");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
        {
            AssetDatabase.CreateFolder("Assets", "NeonEdgeGenerated");
        }
        if (!AssetDatabase.IsValidFolder(MeshFolder))
        {
            AssetDatabase.CreateFolder(RootFolder, "Meshes");
        }
    }

    private Mesh GetOrCreateBakedMeshAsset(Mesh sourceMesh, float angleThresholdDeg)
    {
        string safeName = string.Join("_", sourceMesh.name.Split(Path.GetInvalidFileNameChars()));
        if (string.IsNullOrEmpty(safeName)) safeName = "Mesh";

        string sourceAssetPath = AssetDatabase.GetAssetPath(sourceMesh);
        Hash128 hash = new Hash128();
        if (!string.IsNullOrEmpty(sourceAssetPath))
        {
            hash.Append(AssetDatabase.AssetPathToGUID(sourceAssetPath));
        }
        hash.Append(sourceMesh.name);
        hash.Append(sourceMesh.vertexCount);
        hash.Append(sourceMesh.subMeshCount);

        string assetPath = $"{MeshFolder}/{safeName}_NeonBaked_{hash}.asset";

        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        Mesh baked = BakeEdgeDataToMesh(sourceMesh, angleThresholdDeg);

        if (existing != null)
        {
            EditorUtility.CopySerialized(baked, existing);
            DestroyImmediate(baked);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        AssetDatabase.CreateAsset(baked, assetPath);
        return baked;
    }

    private struct QuantizedPos : IEquatable<QuantizedPos>
    {
        public readonly int x, y, z;

        public QuantizedPos(Vector3 p)
        {
            x = Mathf.RoundToInt(p.x * 100000f);
            y = Mathf.RoundToInt(p.y * 100000f);
            z = Mathf.RoundToInt(p.z * 100000f);
        }

        public bool Equals(QuantizedPos other) => x == other.x && y == other.y && z == other.z;
        public override bool Equals(object obj) => obj is QuantizedPos other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
    }

    private struct EdgeKey : IEquatable<EdgeKey>
    {
        public readonly QuantizedPos a;
        public readonly QuantizedPos b;

        public EdgeKey(QuantizedPos p1, QuantizedPos p2)
        {
            if (p1.x != p2.x ? p1.x < p2.x : (p1.y != p2.y ? p1.y < p2.y : p1.z < p2.z))
            {
                a = p1;
                b = p2;
            }
            else
            {
                a = p2;
                b = p1;
            }
        }

        public bool Equals(EdgeKey other) => a.Equals(other.a) && b.Equals(other.b);
        public override bool Equals(object obj) => obj is EdgeKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(a, b);
    }

    private static Mesh BakeEdgeDataToMesh(Mesh source, float angleThresholdDeg)
    {
        Vector3[] srcVerts = source.vertices;
        Vector3[] srcNormals = source.normals;
        Vector2[] srcUVs = source.uv;
        Vector4[] srcTangents = source.tangents;

        bool hasNormals = srcNormals != null && srcNormals.Length == srcVerts.Length;
        bool hasUVs = srcUVs != null && srcUVs.Length == srcVerts.Length;
        bool hasTangents = srcTangents != null && srcTangents.Length == srcVerts.Length;

        int subMeshCount = source.subMeshCount;
        List<int[]> subMeshTris = new List<int[]>(subMeshCount);
        int totalTriIndices = 0;

        for (int s = 0; s < subMeshCount; s++)
        {
            int[] tris = source.GetTriangles(s);
            subMeshTris.Add(tris);
            totalTriIndices += tris.Length;
        }

        QuantizedPos[] qVerts = new QuantizedPos[srcVerts.Length];
        for (int i = 0; i < srcVerts.Length; i++)
        {
            qVerts[i] = new QuantizedPos(srcVerts[i]);
        }

        Dictionary<EdgeKey, List<Vector3>> edgeFaceNormals = new Dictionary<EdgeKey, List<Vector3>>(totalTriIndices);

        for (int s = 0; s < subMeshCount; s++)
        {
            int[] tris = subMeshTris[s];
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                Vector3 faceNormal = Vector3.Cross(
                    srcVerts[i1] - srcVerts[i0],
                    srcVerts[i2] - srcVerts[i0]
                );
                if (faceNormal.sqrMagnitude > 1e-12f)
                {
                    faceNormal.Normalize();
                }

                AddEdgeNormal(edgeFaceNormals, new EdgeKey(qVerts[i0], qVerts[i1]), faceNormal);
                AddEdgeNormal(edgeFaceNormals, new EdgeKey(qVerts[i1], qVerts[i2]), faceNormal);
                AddEdgeNormal(edgeFaceNormals, new EdgeKey(qVerts[i2], qVerts[i0]), faceNormal);
            }
        }

        float sharpCosThreshold = Mathf.Cos(angleThresholdDeg * Mathf.Deg2Rad);
        const float coplanarCosThreshold = 0.9998f; // ~1.1 derajat

        Dictionary<EdgeKey, bool> isSharpEdgeMap = new Dictionary<EdgeKey, bool>(edgeFaceNormals.Count);
        HashSet<QuantizedPos> hasCurvedEdgeVerts = new HashSet<QuantizedPos>();

        foreach (var kvp in edgeFaceNormals)
        {
            List<Vector3> normals = kvp.Value;
            if (normals.Count < 2)
            {
                // Open boundary edge (misal tepi plane) -> anggap tajam
                isSharpEdgeMap[kvp.Key] = true;
                continue;
            }

            float minDot = 1.0f;
            for (int a = 0; a < normals.Count; a++)
            {
                for (int b = a + 1; b < normals.Count; b++)
                {
                    float d = Vector3.Dot(normals[a], normals[b]);
                    if (d < minDot) minDot = d;
                }
            }

            bool isSharp = minDot < sharpCosThreshold;
            isSharpEdgeMap[kvp.Key] = isSharp;

            // Jika sudut berada di antara bidang datar (coplanar) dan sudut tajam, artinya permukaan melengkung halus
            if (!isSharp && minDot < coplanarCosThreshold)
            {
                hasCurvedEdgeVerts.Add(kvp.Key.a);
                hasCurvedEdgeVerts.Add(kvp.Key.b);
            }
        }

        Vector3[] outVerts = new Vector3[totalTriIndices];
        Vector3[] outNormals = new Vector3[totalTriIndices];
        Vector2[] outUVs = hasUVs ? new Vector2[totalTriIndices] : null;
        Vector4[] outTangents = hasTangents ? new Vector4[totalTriIndices] : null;
        Vector2[] outBarycentric = new Vector2[totalTriIndices];
        Color[] outEdgeData = new Color[totalTriIndices];

        Mesh result = new Mesh
        {
            name = source.name + "_NeonBaked"
        };
        if (totalTriIndices > 65535)
        {
            result.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        int cursor = 0;
        List<int[]> newSubMeshTris = new List<int[]>(subMeshCount);

        for (int s = 0; s < subMeshCount; s++)
        {
            int[] srcTris = subMeshTris[s];
            int[] dstTris = new int[srcTris.Length];

            for (int i = 0; i < srcTris.Length; i += 3)
            {
                int i0 = srcTris[i], i1 = srcTris[i + 1], i2 = srcTris[i + 2];

                float e0 = isSharpEdgeMap[new EdgeKey(qVerts[i1], qVerts[i2])] ? 1.0f : 0.0f;
                float e1 = isSharpEdgeMap[new EdgeKey(qVerts[i2], qVerts[i0])] ? 1.0f : 0.0f;
                float e2 = isSharpEdgeMap[new EdgeKey(qVerts[i0], qVerts[i1])] ? 1.0f : 0.0f;

                float s0 = hasCurvedEdgeVerts.Contains(qVerts[i0]) ? 1.0f : 0.0f;
                float s1 = hasCurvedEdgeVerts.Contains(qVerts[i1]) ? 1.0f : 0.0f;
                float s2 = hasCurvedEdgeVerts.Contains(qVerts[i2]) ? 1.0f : 0.0f;

                Vector3 fallbackNormal = Vector3.Cross(
                    srcVerts[i1] - srcVerts[i0],
                    srcVerts[i2] - srcVerts[i0]
                ).normalized;

                int[] triIndices = { i0, i1, i2 };
                float[] smoothness = { s0, s1, s2 };
                Vector2[] baryCoords =
                {
                    new Vector2(1f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, 0f)
                };

                for (int k = 0; k < 3; k++)
                {
                    int srcIdx = triIndices[k];
                    int dstIdx = cursor + k;

                    outVerts[dstIdx] = srcVerts[srcIdx];
                    outNormals[dstIdx] = hasNormals ? srcNormals[srcIdx] : fallbackNormal;
                    if (hasUVs) outUVs[dstIdx] = srcUVs[srcIdx];
                    if (hasTangents) outTangents[dstIdx] = srcTangents[srcIdx];

                    outBarycentric[dstIdx] = baryCoords[k];
                    outEdgeData[dstIdx] = new Color(e0, e1, e2, smoothness[k]);
                    dstTris[i + k] = dstIdx;
                }

                cursor += 3;
            }

            newSubMeshTris.Add(dstTris);
        }

        result.vertices = outVerts;
        result.normals = outNormals;
        if (hasUVs) result.uv = outUVs;
        if (hasTangents) result.tangents = outTangents;
        result.uv2 = outBarycentric;
        result.colors = outEdgeData;

        result.subMeshCount = subMeshCount;
        for (int s = 0; s < subMeshCount; s++)
        {
            result.SetTriangles(newSubMeshTris[s], s);
        }

        result.RecalculateBounds();
        return result;
    }

    private static void AddEdgeNormal(Dictionary<EdgeKey, List<Vector3>> map, EdgeKey key, Vector3 normal)
    {
        if (!map.TryGetValue(key, out List<Vector3> list))
        {
            list = new List<Vector3>(2);
            map[key] = list;
        }
        list.Add(normal);
    }

    private Material EnsureMaterialAsset()
    {
        EnsureFolders();

        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (shader == null)
        {
            File.WriteAllText(ShaderPath, GetHybridShaderCode());
            AssetDatabase.ImportAsset(ShaderPath, ImportAssetOptions.ForceUpdate);
            shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(shader);
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
            mat.enableInstancing = true;
        }

        return mat;
    }

    private void UpdateMaterialProperties(Material mat)
    {
        if (mat == null) return;

        Undo.RecordObject(mat, "Update Hybrid Neon Material");
        mat.SetColor("_BaseColor", baseColor);
        mat.SetColor("_NeonColor", neonColor);
        mat.SetFloat("_EdgeThickness", edgeThickness);
        mat.SetFloat("_FresnelPower", fresnelPower);
        mat.SetFloat("_NeonIntensity", neonIntensity);
        EditorUtility.SetDirty(mat);
    }

    private static string GetHybridShaderCode()
    {
        return @"Shader ""Custom/HybridNeonEdge""
{
    Properties
    {
        _BaseColor (""Base Color"", Color) = (0.05, 0.06, 0.10, 1)
        [HDR] _NeonColor (""Neon Edge Color"", Color) = (0.0, 0.85, 1.0, 1)
        _EdgeThickness (""Sharp Edge Thickness (px)"", Range(1.0, 6.0)) = 2.0
        _FresnelPower (""Smooth Curve Thinness"", Range(1.0, 10.0)) = 4.0
        _NeonIntensity (""Glow Intensity"", Range(1.0, 8.0)) = 2.8
    }

    // SubShader 1: Universal Render Pipeline (URP) - SRP Batcher Compatible
    SubShader
    {
        Tags { ""RenderType""=""Opaque"" ""Queue""=""Geometry"" ""RenderPipeline""=""UniversalPipeline"" }
        LOD 100

        Pass
        {
            Name ""ForwardLit""
            Tags { ""LightMode""=""UniversalForward"" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv2        : TEXCOORD1;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 viewDirWS   : TEXCOORD1;
                float3 bary        : TEXCOORD2;
                half4  edgeData    : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _NeonColor;
                half _EdgeThickness;
                half _FresnelPower;
                half _NeonIntensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = vertexInput.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(vertexInput.positionWS);
                output.bary = float3(input.uv2.x, input.uv2.y, 1.0 - input.uv2.x - input.uv2.y);
                output.edgeData = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                // 1. Sharp Edge Glow (untuk kotak, dinding, dan sudut tajam)
                float3 fw = max(fwidth(input.bary), 1e-5);
                float3 distPx = input.bary / fw;
                float3 lines = 1.0 - smoothstep(_EdgeThickness - 0.75, _EdgeThickness + 0.75, distPx);
                lines *= input.edgeData.rgb;
                half sharpEdgeGlow = (half)max(lines.x, max(lines.y, lines.z));

                // 2. Smooth Fresnel Glow (aktif hanya pada permukaan melengkung halus)
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(input.viewDirWS);
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half fresnelGlow = pow(1.0h - ndotv, _FresnelPower) * input.edgeData.a;

                half totalGlow = saturate(max(sharpEdgeGlow, fresnelGlow));
                half3 emission = _NeonColor.rgb * _NeonIntensity;
                half3 finalColor = lerp(_BaseColor.rgb, emission, totalGlow);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }
    }

    // SubShader 2: Built-in Render Pipeline Fallback
    SubShader
    {
        Tags { ""RenderType""=""Opaque"" ""Queue""=""Geometry"" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include ""UnityCG.cginc""

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv2    : TEXCOORD1;
                fixed4 color  : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos       : SV_POSITION;
                float3 normalWS  : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float3 bary      : TEXCOORD2;
                fixed4 edgeData  : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            half4 _BaseColor;
            half4 _NeonColor;
            half _EdgeThickness;
            half _FresnelPower;
            half _NeonIntensity;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);

                o.pos = UnityObjectToClipPos(v.vertex);
                o.normalWS = UnityObjectToWorldNormal(v.normal);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDirWS = UnityWorldSpaceViewDir(worldPos);
                o.bary = float3(v.uv2.x, v.uv2.y, 1.0 - v.uv2.x - v.uv2.y);
                o.edgeData = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                float3 fw = max(fwidth(i.bary), 1e-5);
                float3 distPx = i.bary / fw;
                float3 lines = 1.0 - smoothstep(_EdgeThickness - 0.75, _EdgeThickness + 0.75, distPx);
                lines *= i.edgeData.rgb;
                half sharpEdgeGlow = (half)max(lines.x, max(lines.y, lines.z));

                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = normalize(i.viewDirWS);
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half fresnelGlow = pow(1.0h - ndotv, _FresnelPower) * i.edgeData.a;

                half totalGlow = saturate(max(sharpEdgeGlow, fresnelGlow));
                half3 emission = _NeonColor.rgb * _NeonIntensity;
                half3 finalColor = lerp(_BaseColor.rgb, emission, totalGlow);
                return fixed4(finalColor, 1.0h);
            }
            ENDCG
        }
    }
}";
    }
}