Shader "Tidewalk/GradientSkybox"
{
    Properties
    {
        _TopColor ("Top Sky Color", Color) = (0.36, 0.32, 0.56, 1.0)
        _HorizonColor ("Horizon Color", Color) = (0.93, 0.72, 0.78, 1.0)
        _BottomColor ("Bottom Color", Color) = (0.28, 0.34, 0.50, 1.0)
        _SunColor ("Sun / Moon Glow Color", Color) = (1.0, 0.92, 0.80, 1.0)
        _SunDirection ("Sun Direction", Vector) = (0.35, 0.42, -0.84, 0.0)
        _SunSize ("Glow Radius", Range(0.02, 0.6)) = 0.24
        _HorizonExponent ("Horizon Spread", Range(0.5, 6.0)) = 2.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half4 _SunColor;
                float4 _SunDirection;
                half _SunSize;
                half _HorizonExponent;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float h = d.y;

                half3 col;
                if (h >= 0.0)
                {
                    float t = pow(saturate(h), 1.0 / _HorizonExponent);
                    col = lerp(_HorizonColor.rgb, _TopColor.rgb, t);
                }
                else
                {
                    float t = pow(saturate(-h), 1.0 / _HorizonExponent);
                    col = lerp(_HorizonColor.rgb, _BottomColor.rgb, t);
                }

                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(d, sunDir));
                float halo = pow(sunDot, lerp(4.0, 28.0, 1.0 - _SunSize)) * 0.45;
                float core = smoothstep(0.996 - _SunSize * 0.02, 0.999, sunDot) * 0.85;
                col += _SunColor.rgb * (halo + core);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
