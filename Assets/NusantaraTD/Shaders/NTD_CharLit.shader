// Shader karakter (hero, prajurit, makhluk) untuk URP — gaya "mitologi + energi" Nusantara TD.
// - Cahaya: matahari (Lambert) + ambient SH + bayangan + kabut, setara Simple Lit agar menyatu dengan dunia.
// - Emisi (_EmissionColor, HDR): garis energi, senjata pusaka & mata menyala ikut shader yang sama sehingga
//   seluruh karakter bisa terurai (dissolve) serempak.
// - Urat energi: digambar di tekstur bake; alfa tekstur = 1 - porsi cahaya (lihat ntd_lib.bake).
// - Rim light: garis cahaya tipis di tepi siluet (_RimColor). Dikalikan global _NTD_CharFx (0 di grafis Rendah).
// - _Hit (0..1, MaterialPropertyBlock): kilatan rim + pola heksagon "perisai energi" saat kena pukul.
// - Keyword lokal _DISSOLVE + _Dissolve (0..1): tubuh terurai/terbentuk dari serpihan cahaya; tepinya menyala
//   _DissolveColor. Material varian dissolve dipakai hanya selama efek (CharGlow), sehingga karakter biasa tetap
//   tanpa clip() (early-Z tetap jalan di GPU mobile).
// Material dasar: Resources/NTD_Char.mat (dibuat NusantaraSetup). Tanpa URP: tidak dipakai (Mat.Char cadangan).
Shader "NusantaraTD/CharLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Tekstur", 2D) = "white" {}
        [MainColor] _BaseColor ("Warna", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Emisi", Color) = (0, 0, 0, 1)
        [HDR] _RimColor ("Warna rim", Color) = (1, 0.8, 0.45, 1)
        _RimPower ("Ketajaman rim", Float) = 3.2
        _RimStrength ("Kekuatan rim", Float) = 0.55
        _Hit ("Kena pukul", Range(0, 1)) = 0
        _Dissolve ("Terurai", Range(0, 1)) = 0
        [HDR] _DissolveColor ("Warna tepi terurai", Color) = (2.5, 1.6, 0.6, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _Hit;
            half _Dissolve;
            half4 _DissolveColor;
        CBUFFER_END

        // global (Shader.SetGlobalFloat): 1 = efek karakter aktif (Tinggi/Sedang), 0 = Rendah
        half _NTD_CharFx;

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        float NtdHash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float NtdNoise(float3 x)
        {
            float3 i = floor(x);
            float3 f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(NtdHash(i + float3(0, 0, 0)), NtdHash(i + float3(1, 0, 0)), f.x),
                             lerp(NtdHash(i + float3(0, 1, 0)), NtdHash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(NtdHash(i + float3(0, 0, 1)), NtdHash(i + float3(1, 0, 1)), f.x),
                             lerp(NtdHash(i + float3(0, 1, 1)), NtdHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        // posisi relatif terhadap pusat objek (meter dunia): pola stabil walau karakter berjalan
        float3 NtdLocal(float3 posWS)
        {
            return posWS - TransformObjectToWorld(float3(0, 0, 0));
        }

        float NtdDissolveCut(float3 localWS)
        {
            float n = NtdNoise(localWS * 9.0) * 0.65 + NtdNoise(localWS * 23.0) * 0.35;
            return n - (_Dissolve * 1.08 - 0.04);
        }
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
            #pragma multi_compile_local _ _DISSOLVE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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
                float3 localWS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                o.positionWS = ws;
                o.localWS = NtdLocal(ws);
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // garis heksagon (pola perisai energi)
            half HexLines(float2 p)
            {
                p.x *= 1.1547;
                p.y += fmod(floor(p.x), 2.0) * 0.5;
                p = abs(frac(p) - 0.5);
                half d = max(p.x * 1.5 + p.y, p.y * 2.0);
                return smoothstep(0.86, 0.98, d);
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half4 albedo = tex * _BaseColor;
                half edgeGlow = 0;
            #if defined(_DISSOLVE)
                float cut = NtdDissolveCut(i.localWS);
                clip(cut);
                edgeGlow = 1.0 - saturate(cut / 0.09);
            #endif
                half3 nrm = normalize(i.normalWS);
                float4 sc = TransformWorldToShadowCoord(i.positionWS);
                Light l = GetMainLight(sc);
                half ndl = saturate(dot(nrm, l.direction));
                half3 diff = l.color * (ndl * l.shadowAttenuation * l.distanceAttenuation);
                half3 amb = SampleSH(nrm);
                // Pantulan lembut menjaga wajah, kain, dan ukiran tetap terbaca di sisi gelap.
                // Tetap memakai warna material asli; tidak perlu tekstur/ lampu tambahan.
                half lift = (1.0 - ndl) * (0.055 + 0.055 * saturate(nrm.y));
                half3 fill = lerp(half3(0.28, 0.34, 0.42), _RimColor.rgb * 0.18, 0.3) * lift;
                half3 c = albedo.rgb * (diff + amb + fill) + _EmissionColor.rgb;

                half fx = _NTD_CharFx;
                half rim = 0;
                UNITY_BRANCH
                if (fx > 0.01)
                {
                    half3 v = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                    rim = pow(1.0 - saturate(dot(nrm, v)), _RimPower);
                    // Lobe lembut dan kilau kecil pada bagian terang; 3 perkalian berulang, bukan pow.
                    half nh = saturate(dot(nrm, SafeNormalize(l.direction + v)));
                    half nh2 = nh * nh;
                    half nh4 = nh2 * nh2;
                    half nh8 = nh4 * nh4;
                    half luminance = dot(albedo.rgb, half3(0.3, 0.59, 0.11));
                    half sheen = nh4 * 0.045 + nh8 * (0.025 + 0.11 * smoothstep(0.32, 0.8, luminance));
                    c += l.color * sheen * l.shadowAttenuation * l.distanceAttenuation * ndl;
                }
                // rim lebih kuat di sisi yang membelakangi matahari (cahaya pinggir ala game modern)
                half back = 0.75 + 0.35 * (1.0 - ndl);
                c += _RimColor.rgb * rim * back * (_RimStrength + _Hit * 2.2) * fx;
                if (fx > 0.01 && _Hit > 0.001)
                {
                    half hex = HexLines(float2(i.localWS.x + i.localWS.z, i.localWS.y) * 13.0);
                    c += _RimColor.rgb * hex * _Hit * (0.6 + rim) * 1.6 * fx;
                }
                // urat gaib: porsi cahaya = 1 - alfa tekstur bake (tekstur tanpa alfa = 1, jadi tidak menyala); berdenyut pelan
                half vein = 1.0 - tex.a;
                c += tex.rgb * vein * (1.7 + 0.7 * sin(_Time.y * 2.2 + i.localWS.y * 5.0));
                c += _DissolveColor.rgb * edgeGlow * 3.0;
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
            #pragma multi_compile_local _ _DISSOLVE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
            #if defined(_DISSOLVE)
                float3 localWS : TEXCOORD0;
            #endif
            };

            ShadowVaryings vert(Attributes i)
            {
                ShadowVaryings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
            #if defined(_DISSOLVE)
                o.localWS = NtdLocal(ws);
            #endif
                float3 nws = TransformObjectToWorldNormal(i.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, _LightDirection));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs;
                return o;
            }

            half4 frag(ShadowVaryings i) : SV_Target
            {
            #if defined(_DISSOLVE)
                clip(NtdDissolveCut(i.localWS));
            #endif
                return 0;
            }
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
            #pragma multi_compile_local _ _DISSOLVE

            struct Attributes { float4 positionOS : POSITION; };
            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
            #if defined(_DISSOLVE)
                float3 localWS : TEXCOORD0;
            #endif
            };

            DepthVaryings vert(Attributes i)
            {
                DepthVaryings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
            #if defined(_DISSOLVE)
                o.localWS = NtdLocal(ws);
            #endif
                return o;
            }

            half4 frag(DepthVaryings i) : SV_Target
            {
            #if defined(_DISSOLVE)
                clip(NtdDissolveCut(i.localWS));
            #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
