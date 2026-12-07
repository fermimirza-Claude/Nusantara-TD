// Bayangan lembut di kaki karakter & bangunan (ambient occlusion palsu): quad datar, blend multiply,
// lingkaran gelap yang memudar ke tepi. Membuat benda terlihat menapak tanah, sangat murah.
Shader "NusantaraTD/BlobShadow"
{
    Properties
    {
        _Strength ("Kekuatan", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-70" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Blob"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Strength;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv * 2.0 - 1.0;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half d = length(i.uv);
                half s = saturate(1.0 - d);
                s = s * s * (3.0 - 2.0 * s) * _Strength;
                return half4(1.0 - s, 1.0 - s, 1.0 - s * 0.9, 1);
            }
            ENDHLSL
        }
    }
}
