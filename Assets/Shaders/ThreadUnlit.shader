Shader "ARiadne/ThreadUnlit"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.75, 0.28, 0.95)
        _ScrollSpeed ("Scroll Speed", Float) = 0.45
        _FadeStart ("Fade Start", Float) = 2
        _FadeEnd ("Fade End", Float) = 14
        _Softness ("Edge Softness", Range(0.01, 1)) = 0.35
        _UseStripe ("Use Stripe", Float) = 1
        _UseEdge ("Use Edge", Float) = 1
        _BobHeight ("Bob Height", Float) = 0.012
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 10
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ThreadUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _ScrollSpeed;
                float _FadeStart;
                float _FadeEnd;
                float _Softness;
                float _UseStripe;
                float _UseEdge;
                float _BobHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 bobbed = input.positionOS.xyz;
                bobbed.y += sin(_Time.y * 2.2 + bobbed.x * 3.0) * _BobHeight;
                VertexPositionInputs pos = GetVertexPositionInputs(bobbed);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float along = frac(input.uv.x - _Time.y * _ScrollSpeed);
                float stripe = smoothstep(0.0, 0.12, along) * smoothstep(1.0, 0.45, along);
                float band = lerp(1.0, 0.45 + 0.55 * stripe, saturate(_UseStripe));

                float across = 1.0 - abs(input.uv.y * 2.0 - 1.0);
                float edge = smoothstep(0.0, max(_Softness, 0.01), across);
                edge = lerp(1.0, edge, saturate(_UseEdge));

                float dist = distance(input.positionWS, _WorldSpaceCameraPos.xyz);
                float fade = 1.0 - saturate((dist - _FadeStart) / max(_FadeEnd - _FadeStart, 0.01));

                return half4(_BaseColor.rgb, _BaseColor.a * band * edge * fade);
            }
            ENDHLSL
        }
    }
}
