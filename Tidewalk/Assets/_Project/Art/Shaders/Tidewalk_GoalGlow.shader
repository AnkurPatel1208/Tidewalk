Shader "Tidewalk/GoalGlow"
{
    Properties
    {
        [HDR] _GlowColor ("Glow Color", Color) = (1.6, 1.25, 0.65, 0.92)
        [HDR] _CoreColor ("Core Color", Color) = (2.1, 1.85, 1.35, 1.0)
        _PulseSpeed ("Pulse Speed", Range(0.2, 4.0)) = 1.4
        _PulseAmount ("Pulse Amount", Range(0.0, 0.5)) = 0.22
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
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmount;
                float centerX = 1.0 - abs(IN.uv.x * 2.0 - 1.0);
                float vFade = smoothstep(0.0, 0.2, IN.uv.y) * (1.0 - smoothstep(0.82, 1.0, IN.uv.y));
                float shimmer = 0.92 + 0.08 * sin(IN.uv.y * 12.0 - _Time.y * 2.6);

                float core = saturate(centerX * 1.15) * saturate(0.3 + IN.uv.y * 0.7);
                half3 col = lerp(_GlowColor.rgb, _CoreColor.rgb, core * 0.65) * (pulse * shimmer);
                half alpha = saturate((0.45 + centerX * 0.55) * (0.55 + vFade * 0.45)) * _GlowColor.a;

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
