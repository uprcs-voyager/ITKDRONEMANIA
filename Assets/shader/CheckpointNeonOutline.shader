Shader "Custom/URP/CheckpointNeonOutline"
{
    Properties
    {
        [Header(Base Surface)]
        _BaseColor ("Base Color", Color) = (0.08, 0.10, 0.14, 1.0)
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.8
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.65

        [Header(Neon Blue Outline and Rim)]
        [HDR] _OutlineColor ("Outline Color (HDR)", Color) = (0.0, 1.8, 4.5, 1.0)
        _OutlineWidth ("Outline Width", Range(0.0, 0.1)) = 0.018
        _FresnelPower ("Inner Rim Fresnel Power", Range(0.5, 8.0)) = 2.5
        _PulseSpeed ("Neon Pulse Speed", Range(0.0, 10.0)) = 2.0
        _PulseMin ("Neon Pulse Min Intensity", Range(0.2, 1.0)) = 0.8
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Metallic;
            half _Smoothness;
            half4 _OutlineColor;
            float _OutlineWidth;
            half _FresnelPower;
            half _PulseSpeed;
            half _PulseMin;
        CBUFFER_END
        ENDHLSL

        // PASS 1: Badan Utama Ring + Inner Fresnel Neon Glow
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Pencahayaan utama sederhana agar tetap terlihat metalik di dalam ruangan
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(normalWS, mainLight.direction)) * 0.5 + 0.5;
                half3 litBase = _BaseColor.rgb * mainLight.color * NdotL;

                // Efek Fresnel neon biru pada tepi dalam cincin
                half fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _FresnelPower);
                half pulse = lerp(_PulseMin, 1.0, 0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                half3 neonRim = _OutlineColor.rgb * fresnel * pulse;

                return half4(litBase + neonRim, 1.0);
            }
            ENDHLSL
        }

        // PASS 2: Inverted Hull Neon Blue Outline
        Pass
        {
            Name "NeonOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vertOutline(Attributes input)
            {
                Varyings output;
                float3 extrudedPosOS = input.positionOS.xyz + normalize(input.normalOS) * _OutlineWidth;
                output.positionCS = TransformObjectToHClip(extrudedPosOS);
                return output;
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                half pulse = lerp(_PulseMin, 1.0, 0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                return half4(_OutlineColor.rgb * pulse, 1.0);
            }
            ENDHLSL
        }
    }
}