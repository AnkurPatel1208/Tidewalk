Shader "Tidewalk/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.36, 0.80, 0.78, 0.78)
        _DeepColor ("Deep Color", Color) = (0.14, 0.36, 0.52, 0.94)
        _FoamColor ("Foam Color", Color) = (0.94, 0.97, 0.98, 0.95)
        _CausticsColor ("Caustics Color", Color) = (0.72, 0.95, 0.92, 0.35)
        _SpecularColor ("Specular Color", Color) = (1.0, 0.95, 0.88, 1.0)
        _SkyReflectColor ("Sky Reflection Tint", Color) = (0.93, 0.76, 0.84, 1.0)
        _DepthFade ("Depth Fade Distance", Range(0.1, 6.0)) = 2.6
        _FoamDistance ("Foam Width", Range(0.02, 1.2)) = 0.44
        _FoamSoftness ("Foam Softness", Range(0.01, 0.35)) = 0.14
        _WaveSpeed ("Wave Speed", Range(0.0, 2.0)) = 0.52
        _WaveScale ("Wave Scale", Range(0.2, 4.0)) = 1.15
        _WaveStrength ("Normal Wave Strength", Range(0.0, 0.4)) = 0.095
        _CausticsScale ("Caustics Scale", Range(0.2, 4.0)) = 1.6
        _Smoothness ("Smoothness", Range(0.1, 1.0)) = 0.86
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 2.8
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _CausticsColor;
                half4 _SpecularColor;
                half4 _SkyReflectColor;
                float _DepthFade;
                float _FoamDistance;
                float _FoamSoftness;
                float _WaveSpeed;
                float _WaveScale;
                float _WaveStrength;
                float _CausticsScale;
                half _Smoothness;
                half _FresnelPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float4 screenPos   : TEXCOORD1;
                float  viewDepth   : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            float WaveNoise(float2 p, float t)
            {
                float w = sin(p.x * 1.3 + t * 1.05) * cos(p.y * 1.1 - t * 0.88);
                w += 0.5 * sin((p.x * 0.7 - p.y * 1.2) * 2.1 + t * 1.55);
                w += 0.25 * cos((p.x * 1.6 + p.y * 0.8) * 3.1 - t * 1.25);
                return w * 0.57;
            }

            float CausticPattern(float2 p, float t)
            {
                float2 a = p + float2(t * 0.19, -t * 0.14);
                float2 b = p * 1.37 + float2(-t * 0.16, t * 0.22);
                float c1 = abs(sin(a.x * 3.1 + sin(a.y * 2.7)) + cos(a.y * 2.9 - cos(a.x * 2.3)));
                float c2 = abs(sin(b.x * 2.6 - cos(b.y * 3.3)) + cos(b.y * 2.4 + sin(b.x * 3.0)));
                return saturate(1.0 - min(c1, c2) * 1.15);
            }

            float GetLinearDepth(float rawDepth)
            {
                if (unity_OrthoParams.w > 0.5)
                {
                    #if UNITY_REVERSED_Z
                        float z01 = 1.0 - rawDepth;
                    #else
                        float z01 = rawDepth;
                    #endif
                    return lerp(_ProjectionParams.y, _ProjectionParams.z, z01);
                }
                return LinearEyeDepth(rawDepth, _ZBufferParams);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                posWS.y += sin(posWS.x * 0.9 + t) * cos(posWS.z * 0.8 - t * 0.85) * 0.018;

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                float3 posVS = TransformWorldToView(posWS);
                OUT.viewDepth = -posVS.z;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                float rawSceneDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = GetLinearDepth(rawSceneDepth);
                float waterDepth = max(0.0, sceneEyeDepth - IN.viewDepth);

                float t = _Time.y * _WaveSpeed;
                float2 wp = IN.positionWS.xz * _WaveScale;

                // Animated soft wave normals
                float eps = 0.08;
                float hC = WaveNoise(wp, t);
                float hX = WaveNoise(wp + float2(eps, 0.0), t);
                float hZ = WaveNoise(wp + float2(0.0, eps), t);
                float3 normalWS = normalize(float3((hC - hX) / eps * _WaveStrength, 1.0, (hC - hZ) / eps * _WaveStrength));

                // Rich turquoise-to-indigo water depth ramp
                float depthT = saturate(waterDepth / max(_DepthFade, 0.01));
                half3 baseCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);
                half alpha = lerp(_ShallowColor.a, _DeepColor.a, depthT);

                // Subtle radial lagoon halo around the central temple sanctuary
                float centerDist = length(IN.positionWS.xz);
                float lagoonHalo = 1.0 - smoothstep(2.0, 12.0, centerDist);
                baseCol = lerp(baseCol, _ShallowColor.rgb * 1.05, lagoonHalo * 0.22);

                // Scrolling underwater caustics in shallow zones
                float caustics = CausticPattern(IN.positionWS.xz * _CausticsScale, t);
                float shallowMask = (1.0 - saturate(waterDepth / 1.7)) * smoothstep(0.01, 0.12, waterDepth);
                baseCol += _CausticsColor.rgb * (caustics * caustics * shallowMask * _CausticsColor.a * 1.2);

                // Crisp double shoreline foam ring hugging stones, pillars, monoliths & rafts
                float foamNoise = WaveNoise(wp * 1.9, t * 0.7) * 0.055;
                float foamEdge = _FoamDistance + foamNoise;
                float foamMask = 1.0 - smoothstep(foamEdge - _FoamSoftness, foamEdge + _FoamSoftness, waterDepth);
                float rippleRing = 1.0 - saturate(abs(waterDepth - (foamEdge + 0.24 + sin(t * 2.0 + wp.x) * 0.05)) / 0.045);
                float combinedFoam = saturate(foamMask + rippleRing * 0.34);

                baseCol = lerp(baseCol, _FoamColor.rgb, combinedFoam * _FoamColor.a);
                alpha = saturate(max(alpha, combinedFoam * 0.94));

                // Main directional light + shimmering sun glitter sparkle path
                Light mainLight = GetMainLight();
                float3 viewDirWS = normalize(GetCameraPositionWS() - IN.positionWS);
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float ndh = saturate(dot(normalWS, halfVec));
                float spec = pow(ndh, lerp(18.0, 110.0, _Smoothness)) * 0.48;
                float glitter = pow(saturate(WaveNoise(wp * 6.2 + float2(t * 0.35, -t * 0.25), t * 1.9) * 0.5 + 0.5), 22.0);
                float glitterMask = smoothstep(-3.0, 14.0, IN.positionWS.z + IN.positionWS.x) * 0.48;

                // Soft Fresnel sky reflection sheen (blends warm pastel dusk tint across distant sea)
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _FresnelPower);
                float horizonT = smoothstep(-2.0, 19.0, IN.positionWS.z + IN.positionWS.x);
                half3 skyRef = lerp(_ShallowColor.rgb, _SkyReflectColor.rgb, horizonT * 0.72 + 0.18);

                baseCol *= (0.76 + 0.30 * ndl * mainLight.color);
                baseCol = lerp(baseCol, skyRef, saturate(fresnel * 0.38 + horizonT * 0.48));
                baseCol += _SpecularColor.rgb * (spec + glitter * glitterMask) * mainLight.color;

                // Delicate pastel atmospheric horizon melt
                float farGlow = smoothstep(7.0, 24.0, IN.positionWS.z + IN.positionWS.x);
                baseCol = lerp(baseCol, lerp(_SkyReflectColor.rgb, unity_FogColor.rgb, 0.55), farGlow * 0.62);

                baseCol = MixFog(baseCol, IN.fogFactor);
                return half4(baseCol, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
