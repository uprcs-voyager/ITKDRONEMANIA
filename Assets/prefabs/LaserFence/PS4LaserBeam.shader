Shader "Custom/URP/PS4LaserBeam"
{
    Properties
    {
        [HDR] _CoreColor ("Laser Color (HDR)", Color) = (6.0, 0.15, 0.08, 1.0)
        _FresnelPower ("Edge Softness (Fresnel Power)", Range(0.5, 6.0)) = 2.6
        _ScrollSpeed ("Energy Scroll Speed", Float) = 6.5
        _WaveFrequency ("Plasma Wave Frequency", Float) = 18.0
        _PulseSpeed ("High-Freq Flicker Speed", Float) = 28.0
        _CoreBoost ("Center Line Boost", Range(0.0, 3.0)) = 1.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "LaserPlasmaPass"
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 viewDirWS   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float _FresnelPower;
                float _ScrollSpeed;
                float _WaveFrequency;
                float _PulseSpeed;
                float _CoreBoost;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionHCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.normalWS = normInputs.normalWS;
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(posInputs.positionWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);

                // Inverted Fresnel: 1.0 at center of cylinder, 0.0 smoothly at grazing edges
                float ndotv = saturate(abs(dot(N, V)));
                float edgeMask = pow(ndotv, _FresnelPower);

                // Dual interfering energy waves along beam length (UV.x)
                float t = _Time.y;
                float wave1 = sin(IN.uv.x * _WaveFrequency - t * _ScrollSpeed) * 0.5 + 0.5;
                float wave2 = sin(IN.uv.x * (_WaveFrequency * 2.3) + t * (_ScrollSpeed * 1.4) + IN.uv.y * 6.2831) * 0.5 + 0.5;
                float plasmaPattern = lerp(0.55, 1.15, wave1 * 0.65 + wave2 * 0.35);

                // Subtle high-frequency voltage hum
                float flicker = 0.92 + 0.08 * sin(t * _PulseSpeed + IN.uv.x * 4.0);

                // Smooth fade near emitter nozzles (UV.x near 0 or 1) to prevent harsh clipping
                float endFade = smoothstep(0.0, 0.04, IN.uv.x) * smoothstep(1.0, 0.96, IN.uv.x);

                float intensity = edgeMask * plasmaPattern * flicker * endFade;
                float3 finalRGB = _CoreColor.rgb * intensity * (1.0 + edgeMask * _CoreBoost);

                return half4(finalRGB, 1.0);
            }
            ENDHLSL
        }
    }
}
