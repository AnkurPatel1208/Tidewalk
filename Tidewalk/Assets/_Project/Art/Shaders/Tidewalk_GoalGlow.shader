Shader "Tidewalk/GoalGlow"
{
    Properties
    {
        [HDR] _GlowColor ("Warm Amber Glow", Color) = (1.55, 1.02, 0.44, 0.94)
        [HDR] _CoreColor ("Radiant Ivory Core", Color) = (2.15, 1.75, 1.15, 1.0)
        _PulseSpeed ("Pulse Speed", Range(0.2, 4.0)) = 1.3
        _PulseAmount ("Pulse Amount", Range(0.0, 0.4)) = 0.18
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                half4 _CoreColor;
                float _PulseSpeed;
                float _PulseAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float pulse = 1.0 + sin(t * _PulseSpeed) * _PulseAmount;

                // Soft glowing inner heart rising up toward the curved arch crown.
                float distFromCenter = abs(IN.uv.x * 2.0 - 1.0);
                float centerGlow = pow(saturate(1.0 - distFromCenter), 1.35);
                float verticalGrad = smoothstep(0.0, 0.85, IN.uv.y);
                float lightBeam = 0.92 + 0.08 * sin(IN.uv.y * 4.5 - t * 1.4);
                float risingSparkle = pow(saturate(sin(IN.uv.y * 14.0 - t * 2.4 + IN.uv.x * 6.0) * 0.5 + 0.5), 18.0) * 0.16;

                // Rich amber outer border grading smoothly into luminous golden-ivory center.
                float coreMask = saturate(centerGlow * (0.48 + verticalGrad * 0.62));
                half3 col = lerp(_GlowColor.rgb, _CoreColor.rgb, coreMask) * (pulse * lightBeam);
                col += _CoreColor.rgb * risingSparkle;

                // Grounded soft glow at step threshold + crisp velvety edge fade inside stone arch.
                half alpha = saturate(0.76 + centerGlow * 0.24) * _GlowColor.a;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
