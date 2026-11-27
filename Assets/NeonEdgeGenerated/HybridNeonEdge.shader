Shader "Custom/HybridNeonEdge"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.05, 0.06, 0.10, 1)
        [HDR] _NeonColor ("Neon Edge Color", Color) = (0.0, 0.85, 1.0, 1)
        _EdgeThickness ("Sharp Edge Thickness (px)", Range(1.0, 6.0)) = 2.0
        _FresnelPower ("Smooth Curve Thinness", Range(1.0, 10.0)) = 4.0
        _NeonIntensity ("Glow Intensity", Range(1.0, 8.0)) = 2.8
    }

    // SubShader 1: Universal Render Pipeline (URP) - SRP Batcher Compatible
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "UnityCG.cginc"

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
}