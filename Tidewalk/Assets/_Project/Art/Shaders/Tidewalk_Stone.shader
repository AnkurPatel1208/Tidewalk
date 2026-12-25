Shader "Tidewalk/Stone"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.94, 0.90, 0.93, 1.0)
        _SideColor ("Side Color", Color) = (0.77, 0.72, 0.82, 1.0)
        _BottomColor ("Bottom Color", Color) = (0.46, 0.44, 0.58, 1.0)
        _ShadowTint ("Shadow Tint", Color) = (0.56, 0.52, 0.70, 1.0)
        _RimColor ("Rim Color", Color) = (1.0, 0.94, 0.90, 1.0)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.2
        _RimStrength ("Rim Strength", Range(0.0, 1.0)) = 0.28
        _GradientHeight ("Gradient Height", Range(0.5, 6.0)) = 3.2
        _GradientOffset ("Gradient Base Y", Float) = 0.0
        _WetTint ("Submerged Wet Tint", Color) = (0.42, 0.68, 0.72, 1.0)
        _CausticsColor ("Submerged Caustics Color", Color) = (0.78, 0.96, 0.94, 0.55)
        _CausticsScale ("Caustics Scale", Range(0.2, 4.0)) = 1.65
        _ReceiveCaustics ("Receive Water Caustics", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Global water surface world Y driven by WaterController.
            float _TidewalkWaterHeight;

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _SideColor;
                half4 _BottomColor;
                half4 _ShadowTint;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                float _GradientHeight;
                float _GradientOffset;
                half4 _WetTint;
                half4 _CausticsColor;
                float _CausticsScale;
                half _ReceiveCaustics;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                half4  color       : COLOR;
                float  fogFactor   : TEXCOORD2;
            };

            float StoneCaustics(float2 p, float t)
            {
                float2 a = p + float2(t * 0.14, -t * 0.11);
                float2 b = p * 1.41 + float2(-t * 0.12, t * 0.16);
                float c1 = abs(sin(a.x * 3.0 + sin(a.y * 2.5)) + cos(a.y * 2.7 - cos(a.x * 2.4)));
                float c2 = abs(sin(b.x * 2.5 - cos(b.y * 3.1)) + cos(b.y * 2.2 + sin(b.x * 2.8)));
                return saturate(1.0 - min(c1, c2) * 1.12);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetCameraPositionWS() - IN.positionWS);

                // Vertical gradient + top-face pastel pop (Monument Valley aesthetic).
                float heightT = saturate((IN.positionWS.y - _GradientOffset) / max(_GradientHeight, 0.01));
                half3 sideGrad = lerp(_BottomColor.rgb, _SideColor.rgb, heightT);
                float topBlend = smoothstep(0.45, 0.85, N.y);
                half3 albedo = lerp(sideGrad, _TopColor.rgb, topBlend);
                // Multiply subtle vertex color shading (default white when absent).
                albedo *= IN.color.rgb;

                // Main light with crisp Monument-Valley 3-value shading + pastel shadow tint.
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(N, mainLight.direction) * 0.72 + 0.28);
                float litMask = ndl * mainLight.shadowAttenuation;

                // Baked-style hemisphere ambient + directional lighting.
                half3 hemiAmbient = SampleSH(N) * 0.30;
                half3 lightCol = lerp(_ShadowTint.rgb, mainLight.color * 1.12, litMask);
                half3 color = albedo * (lightCol + hemiAmbient * 0.32);

                // Delicate Fresnel rim light for clean isometric separation.
                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower) * _RimStrength;
                color += _RimColor.rgb * rim * (0.45 + 0.55 * saturate(N.y + 0.2));

                // Submerged wet darkening + crisp shoreline foam collar + scrolling caustics synced with WaterController.
                if (_ReceiveCaustics > 0.01)
                {
                    float subDepth = _TidewalkWaterHeight - IN.positionWS.y;
                    float wetMask = smoothstep(-0.08, 0.06, subDepth);
                    color = lerp(color, color * _WetTint.rgb, wetMask * 0.55);

                    // Crisp animated foam collar hugging every stone & pillar right at the waterline.
                    float foamRipple = sin(IN.positionWS.x * 5.0 + IN.positionWS.z * 4.5 + _Time.y * 2.1) * 0.018;
                    float shoreline = 1.0 - smoothstep(0.0, 0.095, abs(subDepth + foamRipple));
                    float shoreSideMask = 1.0 - smoothstep(0.65, 0.9, N.y);
                    color = lerp(color, half3(0.95, 0.98, 0.99), shoreline * shoreSideMask * 0.85);

                    float caustics = StoneCaustics(IN.positionWS.xz * _CausticsScale + IN.positionWS.y * 0.35, _Time.y * 0.8);
                    float causticsMask = smoothstep(0.0, 0.22, subDepth) * (1.0 - saturate(subDepth / 2.2));
                    color += _CausticsColor.rgb * (caustics * caustics * causticsMask * _CausticsColor.a * _ReceiveCaustics);
                }

                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, _LightDirection));
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
