Shader "CushionChallenge/GameMakerBallScroll"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Scroll ("Scroll", Vector) = (0,0,0,0)
        _UVBounds ("UV Bounds", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_ST;
            float4 _Color;
            float4 _Scroll;
            float4 _UVBounds;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color * _Color;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uvSize = _UVBounds.zw - _UVBounds.xy;
                float2 localUv = (input.uv - _UVBounds.xy) / uvSize;
                float2 movingLocal = frac(localUv + _Scroll.xy);
                float2 movingUv = _UVBounds.xy + movingLocal * uvSize;

                float4 original = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float4 moving = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, movingUv);
                float3 baseColour = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,
                    _UVBounds.xy + float2(0.75, 0.5) * uvSize).rgb;

                float sourceRadius = length((movingLocal - 0.5) * 2.0);
                float targetRadius = length((localUv - 0.5) * 2.0);
                float interior = (1.0 - smoothstep(0.78, 0.84, sourceRadius)) * moving.a;
                float3 rollingColour = lerp(baseColour, moving.rgb, interior);
                float fixedEdge = smoothstep(0.78, 0.90, targetRadius);
                float3 colour = lerp(rollingColour, original.rgb, fixedEdge);
                return input.color * float4(colour, original.a);
            }
            ENDHLSL
        }
    }
}
