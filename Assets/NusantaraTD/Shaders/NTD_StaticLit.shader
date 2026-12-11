// Shader menara & properti statis HD (URP, Nusantara TD).
// - _BaseMap: tekstur hasil bake Blender (warna + AO + keausan tepi). Alfa = id detail material
//   (1 = polos, 0.8 = batu, 0.6 = kayu, 0.4 = serat/anyaman/kain, 0.2 = logam) — lihat Tools/blender/ntd_lib.DET_ID.
// - _DetailMap: tekstur detail bersama yang diulang (R batu, G kayu, B serat, A logam; Linear, rata-rata 0.5),
//   diproyeksikan triplanar di ruang objek (setelah static batching = ruang dunia), jadi butiran tetap tajam
//   walau tekstur bake per objek hanya 512–1024 px.
// - Cahaya: Lambert + ambient SH + bayangan + kabut, kilau Blinn-Phong pada bagian logam.
// - Material: Resources/NTD_Static.mat (NusantaraSetup); runtime Mat.Static(). Tanpa URP: material biasa.
Shader "NusantaraTD/StaticLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Tekstur bake", 2D) = "white" {}
        [MainColor] _BaseColor ("Warna", Color) = (1, 1, 1, 1)
        _DetailMap ("Detail bersama (RGBA)", 2D) = "gray" {}
        _DetailScale ("Skala detail (ulang/meter)", Float) = 1.6
        _DetailStr ("Kekuatan detail", Range(0, 1.5)) = 0.75
        _MetalSpec ("Kilau logam", Range(0, 2)) = 0.9
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _DetailMap_ST;
            half4 _BaseColor;
            float _DetailScale;
            half _DetailStr, _MetalSpec;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
            half4 _NTD_Rim;   // global (Shader.SetGlobalColor), bukan properti material
            half _NTD_CharFx; // tier rendah melewati detail mikro dan kilau tambahan

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                half3 normalOS : TEXCOORD4;
                half fogFactor : TEXCOORD5;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.positionOS = i.positionOS.xyz;
                o.normalOS = i.normalOS;
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Triplanar(float3 p, half3 n)
            {
                half3 w = abs(n); w *= w; w *= w;
                w /= max(1e-4, w.x + w.y + w.z);
                half4 x = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.zy);
                half4 y = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.xz + 0.37);
                half4 z = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.xy + 0.71);
                return x * w.x + y * w.y + z * w.z;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = base.rgb * _BaseColor.rgb;

                // bobot jenis bahan dari id di alfa (tepi pulau UV ikut terfilter -> campuran lembut)
                half id = base.a;
                half wS = saturate(1.0 - abs(id - 0.8) * 10.0);
                half wW = saturate(1.0 - abs(id - 0.6) * 10.0);
                half wF = saturate(1.0 - abs(id - 0.4) * 10.0);
                half wM = saturate(1.0 - abs(id - 0.2) * 10.0) + saturate((0.2 - id) * 10.0);
                half wsum = wS + wW + wF + wM;
                UNITY_BRANCH
                if (wsum > 0.01 && _NTD_CharFx > 0.01)
                {
                    half4 d = Triplanar(i.positionOS * _DetailScale, normalize(i.normalOS));
                    half det = d.r * wS + d.g * wW + d.b * wF + d.a * wM;
                    // detail rata-rata 0.5: dikalikan agar terang/gelap seimbang
                    albedo *= 1.0 + (det - 0.5 * wsum) * 2.0 * _DetailStr;
                }

                half3 n = normalize(i.normalWS);
                float4 sc = TransformWorldToShadowCoord(i.positionWS);
                Light l = GetMainLight(sc);
                half atten = l.shadowAttenuation * l.distanceAttenuation;
                half ndl = saturate(dot(n, l.direction));
                half3 c = albedo * (l.color * ndl * atten + SampleSH(n));
                UNITY_BRANCH
                if (_NTD_CharFx > 0.01)
                {
                    // Emas/perunggu punya highlight inti dan bahu yang lebih halus; kayu/batu tetap matte.
                    half3 v = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                    half nh = saturate(dot(n, SafeNormalize(l.direction + v)));
                    half h2 = nh * nh; half h4 = h2 * h2; half h8 = h4 * h4; half h16 = h8 * h8;
                    half sp = h16 * h16 * h16;
                    c += l.color * (albedo * sp * 3.0 + albedo * h8 * 0.28) * atten * wM * _MetalSpec;
                    // Cahaya tepi tetap mengikuti bioma, tanpa pow tambahan.
                    half fr = 1.0 - saturate(dot(n, v)); fr = fr * fr * fr;
                    c += _NTD_Rim.rgb * fr * (0.6 + 0.4 * saturate(n.y + 0.3));
                }
                c = MixFog(c, i.fogFactor);
                return half4(c, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 vert(Attributes i) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float3 nws = TransformObjectToWorldNormal(i.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, _LightDirection));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return cs;
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            float4 vert(Attributes i) : SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
