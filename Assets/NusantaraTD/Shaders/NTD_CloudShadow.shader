// Bayangan awan bergerak di atas peta (URP): quad besar sedikit di atas tanah, blend multiply.
// Warna = 1 (tidak berubah) di sela awan, lebih gelap di bawah awan. Mati di grafis Rendah (objek tidak dibuat).
Shader "NusantaraTD/CloudShadow"
{
    Properties
    {
        _Strength ("Kekuatan", Range(0, 1)) = 0.22
        _Scale ("Skala", Float) = 0.07
        _Speed ("Kecepatan", Vector) = (0.35, 0.18, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-60" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "CloudShadow"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Strength;
                float _Scale;
                float4 _Speed;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float2 w : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.w = ws.xz;
                return o;
            }

            float H21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float N2(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(H21(i), H21(i + float2(1, 0)), f.x), lerp(H21(i + float2(0, 1)), H21(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(V i) : SV_Target
            {
                float2 p = i.w * _Scale + _Time.y * _Speed.xy * _Scale;
                float n = N2(p) * 0.65 + N2(p * 2.3 + 7.1) * 0.35;
                half s = smoothstep(0.52, 0.78, n) * _Strength;
                return half4(1.0 - s, 1.0 - s * 0.95, 1.0 - s * 0.85, 1);
            }
            ENDHLSL
        }
    }
}
