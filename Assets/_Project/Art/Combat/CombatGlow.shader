Shader "Shadow Arena/Combat Glow"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _VertexColorWeight ("Use vertex tint", Range(0, 1)) = 1
        _SoftEdge ("Soft particle edges", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _DestinationBlend ("Destination blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha [_DestinationBlend]
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _SoftEdge;
                half _VertexColorWeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = lerp(half4(1, 1, 1, 1), input.color, _VertexColorWeight) * _Tint;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half glow = saturate(1 - length(input.uv * 2 - 1));
                return half4(input.color.rgb, input.color.a * lerp(1, glow * glow, _SoftEdge));
            }
            ENDHLSL
        }
    }
}
