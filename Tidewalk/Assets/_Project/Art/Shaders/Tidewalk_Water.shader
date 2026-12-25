Shader "Tidewalk/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.34, 0.80, 0.78, 0.76)
        _DeepColor ("Deep Color", Color) = (0.08, 0.28, 0.46, 0.96)
        _Absorption ("Depth Absorption (RGB)", Vector) = (1.35, 0.58, 0.34, 0.0)
        _FoamColor ("Foam Color", Color) = (0.95, 0.98, 1.0, 0.95)
        _CausticsColor ("Caustics Color", Color) = (0.76, 0.97, 0.95, 0.48)
        _SpecularColor ("Specular Color", Color) = (1.0, 0.96, 0.89, 1.0)
        _SkyReflectColor ("Sky Horizon Reflection", Color) = (0.93, 0.76, 0.84, 1.0)
        _SkyTopColor ("Sky Zenith Reflection", Color) = (0.35, 0.31, 0.56, 1.0)
        _ScatterColor ("Subsurface Scatter Color", Color) = (0.28, 0.86, 0.80, 1.0)
        _DepthFade ("Depth Fade Distance", Range(0.2, 8.0)) = 2.8
        _RefractionStrength ("Refraction Strength", Range(0.0, 0.06)) = 0.018
        _FoamDistance ("Foam Width", Range(0.02, 1.2)) = 0.38
        _FoamSoftness ("Foam Softness", Range(0.01, 0.35)) = 0.12
        _WaveSpeed ("Wave Speed", Range(0.0, 2.0)) = 0.58
        _WaveScale ("Wave Scale", Range(0.2, 4.0)) = 1.25
        _WaveStrength ("Normal Wave Strength", Range(0.0, 0.45)) = 0.13
        _SwellAmplitude ("Vertex Swell Height", Range(0.0, 0.08)) = 0.024
        _CausticsScale ("Caustics Scale", Range(0.2, 4.0)) = 1.25
        _Smoothness ("Smoothness", Range(0.1, 1.0)) = 0.90
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 3.8
        _RipplePulse ("Tide Transition Ripple Boost", Range(0.0, 1.0)) = 0.0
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float4 _Absorption;
                half4 _FoamColor;
                half4 _CausticsColor;
                half4 _SpecularColor;
                half4 _SkyReflectColor;
                half4 _SkyTopColor;
                half4 _ScatterColor;
                float _DepthFade;
                float _RefractionStrength;
                float _FoamDistance;
                float _FoamSoftness;
                float _WaveSpeed;
                float _WaveScale;
                float _WaveStrength;
                float _SwellAmplitude;
                float _CausticsScale;
                half _Smoothness;
                half _FresnelPower;
                half _RipplePulse;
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

            // 4-octave non-aligned directional wave height (organic non-repeating liquid motion).
            float WaveHeight(float2 p, float t)
            {
                float w1 = sin(dot(p, float2( 0.85,  0.52)) * 1.45 + t * 1.25);
                float w2 = sin(dot(p, float2(-0.63,  0.77)) * 2.18 - t * 1.48);
                float w3 = sin(dot(p, float2( 0.28, -0.96)) * 3.41 + t * 1.92) * 0.52;
                float w4 = sin(dot(p, float2(-0.92, -0.39)) * 4.85 - t * 2.35) * 0.26;
                return (w1 + w2 + w3 + w4) * 0.36;
            }

            // Fine capillary micro-ripples for crisp sunlit glitter & refraction shimmer.
            float MicroRipple(float2 p, float t)
            {
                float m1 = sin(dot(p, float2( 0.72, -0.69)) * 6.8 + t * 2.6);
                float m2 = sin(dot(p, float2(-0.54, -0.84)) * 9.3 - t * 3.1);
                float m3 = cos(dot(p, float2( 0.94,  0.34)) * 12.1 + t * 2.2) * 0.5;
                return (m1 + m2 + m3) * 0.28;
            }

            // Soft cellular hash for bubbly foam lace & organic Voronoi caustics.
            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453123);
            }

            // Crisp organic Voronoi ridge caustics (true optical water filament look).
            float VoronoiCaustics(float2 p, float t)
            {
                float2 n = floor(p);
                float2 f = frac(p);
                float md1 = 8.0;
                float md2 = 8.0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float2 o = Hash22(n + g);
                        o = 0.5 + 0.42 * sin(t * 1.15 + 6.2831 * o);
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        if (d < md1)
                        {
                            md2 = md1;
                            md1 = d;
                        }
                        else if (d < md2)
                        {
                            md2 = d;
                        }
                    }
                }

                float edge = saturate(1.0 - (sqrt(md2) - sqrt(md1)) * 2.6);
                return edge * edge * 0.78;
            }

            float GetLinearDepth(float rawDepth)
            {
                // Exact depth decoding for BOTH orthographic isometric cameras and perspective cameras.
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

            float GGXSpecular(float3 N, float3 V, float3 L, float roughness)
            {
                float3 H = normalize(L + V);
                float ndh = saturate(dot(N, H));
                float ndl = saturate(dot(N, L));
                float ndv = saturate(dot(N, V));
                float a = max(0.02, roughness * roughness);
                float a2 = a * a;
                float denom = (ndh * ndh * (a2 - 1.0) + 1.0);
                float D = a2 / max(3.14159 * denom * denom, 1e-5);
                float vis = 0.25 / max(ndv * ndl, 0.05);
                return saturate(D * vis * ndl);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;

                // Gentle multi-directional swell (boosted subtly during water gauge transitions).
                float amp = _SwellAmplitude * (1.0 + _RipplePulse * 0.85);
                float s1 = sin(dot(posWS.xz, float2(0.82, 0.57)) * 0.78 + t * 1.15);
                float s2 = cos(dot(posWS.xz, float2(-0.55, 0.83)) * 1.12 - t * 0.92);
                posWS.y += (s1 * 0.65 + s2 * 0.35) * amp;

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

                // Animated dual-scale wave normal (large calm swell + crisp capillary ripples).
                float eps = 0.06;
                float pulseBoost = 1.0 + _RipplePulse * 0.65;
                float hC = WaveHeight(wp, t) + MicroRipple(wp, t) * 0.42;
                float hX = WaveHeight(wp + float2(eps, 0.0), t) + MicroRipple(wp + float2(eps, 0.0), t) * 0.42;
                float hZ = WaveHeight(wp + float2(0.0, eps), t) + MicroRipple(wp + float2(0.0, eps), t) * 0.42;
                float3 normalWS = normalize(float3(
                    (hC - hX) / eps * _WaveStrength * pulseBoost,
                    1.0,
                    (hC - hZ) / eps * _WaveStrength * pulseBoost));

                // --- 1. Depth-safe Screen-Space Refraction ---
                // Distort UV along wave normal, falling back cleanly if the refracted sample is ABOVE water!
                float refractFade = saturate(waterDepth / 0.45);
                float2 refractOffset = normalWS.xz * (_RefractionStrength * refractFade * pulseBoost);
                float2 refractedUV = saturate(screenUV + refractOffset);
                float refractedEyeDepth = GetLinearDepth(SampleSceneDepth(refractedUV));
                float refractedWaterDepth = refractedEyeDepth - IN.viewDepth;
                if (refractedWaterDepth < 0.0)
                {
                    refractedUV = screenUV;
                    refractedWaterDepth = waterDepth;
                }
                half3 sceneUnder = SampleSceneColor(refractedUV);

                // --- 2. Beer-Lambert Optical Depth Absorption ---
                float effDepth = max(0.0, refractedWaterDepth);
                half3 transmittance = exp(-effDepth * _Absorption.rgb);
                float depthT = 1.0 - exp(-effDepth / max(_DepthFade, 0.15));
                half3 volumeColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);

                // Subtle radiant lagoon clarity right around the central puzzle sanctuary
                float centerDist = length(IN.positionWS.xz);
                float lagoonGlow = 1.0 - smoothstep(2.2, 13.0, centerDist);
                volumeColor = lerp(volumeColor, _ShallowColor.rgb * 1.06, lagoonGlow * 0.20);

                // Blend refracted crisp underwater blocks with optical water color absorption
                half3 underwater = sceneUnder * transmittance + volumeColor * (1.0 - transmittance);

                // --- 3. Dual-layer Refracted Voronoi Caustics ---
                Light mainLight = GetMainLight();
                float2 causticProj = IN.positionWS.xz * _CausticsScale - mainLight.direction.xz * effDepth * 0.35;
                float cA = VoronoiCaustics(causticProj + float2(t * 0.08, -t * 0.06), t * 0.85);
                float cB = VoronoiCaustics(causticProj * 1.38 + float2(-t * 0.07, t * 0.09), t * 1.1);
                float caustics = saturate((cA + cB * 0.7) * 0.72);
                float causticsDepthMask = smoothstep(0.03, 0.24, effDepth) * exp(-effDepth * 0.65);
                underwater += _CausticsColor.rgb * (caustics * causticsDepthMask * _CausticsColor.a * 0.48);

                // --- 4. Physical Fresnel + Procedural Sky Reflection ---
                // Use true parallel view ray for orthographic isometric cameras (uniform glassy reflections!).
                float3 viewDirWS = unity_OrthoParams.w > 0.5
                    ? normalize(UNITY_MATRIX_V[2].xyz)
                    : normalize(GetCameraPositionWS() - IN.positionWS);
                float3 reflectDir = reflect(-viewDirWS, normalWS);
                float reflectUp = saturate(reflectDir.y * 0.9 + 0.15);
                half3 skyRef = lerp(_SkyReflectColor.rgb, _SkyTopColor.rgb, pow(reflectUp, 0.75));
                // Soft reflected sun disc glare in sky reflection
                float sunRef = pow(saturate(dot(reflectDir, normalize(mainLight.direction))), 24.0) * 0.35;
                skyRef += _SpecularColor.rgb * sunRef;

                float ndv = saturate(dot(normalWS, viewDirWS));
                // Schlick Fresnel tuned for calm glassy pools (F0 ~ 0.04)
                float fresnel = saturate(0.04 + 0.96 * pow(1.0 - ndv, _FresnelPower));
                half3 surfaceCol = lerp(underwater, skyRef, fresnel * 0.78);

                // --- 5. Subsurface Scattering on Lit Wave Crests ---
                float crest = saturate(hC * 0.9 + 0.4);
                float sss = pow(saturate(dot(viewDirWS, -mainLight.direction + normalWS * 0.55)), 3.0) * crest;
                surfaceCol += _ScatterColor.rgb * (sss * 0.18 * (1.0 - depthT * 0.4));

                // --- 6. GGX Specular Glint + Organic Twinkling Starlight Glints (zero grid!) ---
                float roughness = lerp(0.55, 0.06, _Smoothness);
                float spec = GGXSpecular(normalWS, viewDirWS, mainLight.direction, roughness) * 0.42;
                float2 glintGrid = wp * 2.6 + float2(t * 0.14, -t * 0.09);
                float2 cellId = floor(glintGrid);
                float2 cellFrac = frac(glintGrid);
                float2 cellRnd = 0.25 + 0.50 * Hash22(cellId);
                float dGlint = length(cellFrac - cellRnd);
                float glintDot = exp(-dGlint * dGlint * 110.0);
                float twinkle = pow(saturate(sin(t * 2.1 + cellRnd.x * 41.3 + cellRnd.y * 17.9) * 0.5 + 0.5), 8.0);
                float glitterZone = smoothstep(0.5, 14.0, IN.positionWS.z + IN.positionWS.x) * 0.14;
                surfaceCol += _SpecularColor.rgb * (spec + glintDot * twinkle * glitterZone) * mainLight.color;

                // --- 7. Layered Aerated Shoreline Foam + Receding Ripple Ring ---
                float foamNoise = VoronoiCaustics(wp * 2.8 + float2(t * 0.12, -t * 0.09), t * 0.55);
                float foamWarp = WaveHeight(wp * 1.6, t * 0.65) * 0.07;
                float edgeBand = _FoamDistance + foamWarp;
                float contactFoam = 1.0 - smoothstep(0.0, edgeBand * 0.52, waterDepth);
                float laceFoam = (1.0 - smoothstep(edgeBand - _FoamSoftness, edgeBand + _FoamSoftness, waterDepth))
                                 * (0.38 + 0.62 * foamNoise);
                float ringOffset = edgeBand + 0.24 + sin(t * 2.1 + wp.x * 0.85) * 0.06;
                float rippleRing = (1.0 - saturate(abs(waterDepth - ringOffset) / 0.045)) * (0.28 + 0.45 * foamNoise);
                float foam = saturate(max(contactFoam * 0.90, max(laceFoam * 0.78, rippleRing * 0.42)));
                surfaceCol = lerp(surfaceCol, _FoamColor.rgb, foam * _FoamColor.a);

                // --- 8. Soft Horizon Atmospheric Reflection Melt ---
                float farGlow = smoothstep(8.0, 24.0, IN.positionWS.z + IN.positionWS.x);
                surfaceCol = lerp(surfaceCol, lerp(_SkyReflectColor.rgb, unity_FogColor.rgb, 0.58), farGlow * 0.56);

                // Feather right at zero contact edge for silky anti-aliased waterlines
                float edgeAlpha = saturate(waterDepth / 0.06 + foam * 0.8);
                surfaceCol = MixFog(surfaceCol, IN.fogFactor);
                return half4(surfaceCol, saturate(max(edgeAlpha, 0.92)));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
