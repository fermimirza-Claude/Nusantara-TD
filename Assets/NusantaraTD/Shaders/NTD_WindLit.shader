// Shader daun/rumput bergoyang angin untuk URP (Nusantara TD).
// - Bobot goyang dari warna vertex R (dibuat Blender: 0 = pangkal diam, 1 = ujung bergoyang penuh), sehingga tetap
//   benar setelah static batching (posisi objek hilang, warna vertex tetap).
// - Cahaya: matahari dengan "wrap" lembut (daun tidak gelap pekat di sisi belakang) + ambient SH + bayangan + kabut.
// - Dua sisi (Cull Off) untuk helai rumput & pelepah; normal sisi belakang dibalik.
// - Material: Resources/NTD_Wind.mat dibuat NusantaraSetup; runtime memakai Mat.Wind(). Tanpa URP: tidak dipakai.
Shader "NusantaraTD/WindLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Tekstur", 2D) = "white" {}
        [MainColor] _BaseColor ("Warna", Color) = (1, 1, 1, 1)
        _Wind ("Kekuatan angin", Float) = 0.07
        _WindSpeed ("Kecepatan angin", Float) = 1.7
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _Wind;
            float _WindSpeed;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        float3 WindOffset(float3 posWS, float w)
        {
            float t = _Time.y * _WindSpeed;
            float ph = dot(posWS.xz, float2(0.37, 0.29));
            float s = sin(t + ph) * 0.7 + sin(t * 2.31 + ph * 1.7) * 0.3;
            float gust = sin(t * 0.37 + posWS.x * 0.07 + posWS.z * 0.05) * 0.5 + 0.5;
            float a = _Wind * w * (0.55 + 0.75 * gust);
            return float3(s * a, -abs(s) * a * 0.25, s * a * 0.55);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            half4 _NTD_Rim;   // global (Atmos)
            half _NTD_FoliageDesat;   // global (Atmos): 0 = asli, 1 = abu-abu

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                ws += WindOffset(ws, i.color.r);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                // hijau neon -> hijau hutan/zaitun kalem
                half lumA = dot(albedo.rgb, half3(0.3, 0.59, 0.11));
                albedo.rgb = lerp(albedo.rgb, lumA.xxx, _NTD_FoliageDesat) * lerp(half3(1, 1, 1), half3(1.04, 1.0, 0.82), _NTD_FoliageDesat);
                half3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                float4 sc = TransformWorldToShadowCoord(i.positionWS);
                Light l = GetMainLight(sc);
                // normal condong ke atas: helai & daun menerima cahaya seperti tajuk, bukan lembar kertas (sisi gelap kebiruan hilang)
                half upK = lerp(4.0, 0.95, saturate((i.positionWS.y - 0.25) * 2.5));   // tanaman rendah: hampir selalu normal tanah, jadi tidak menghitam saat bulan di belakangnya
                half3 nl = normalize(half3(n.x, abs(n.y) + upK, n.z));
                half wrap = saturate((dot(nl, l.direction) + 0.4) / 1.4);
                half3 vd = normalize(GetWorldSpaceViewDir(i.positionWS));
                half sss = pow(saturate(dot(-vd, l.direction) * 0.6 + 0.4), 3.0) * 0.45;   // cahaya menembus daun
                half3 diff = l.color * ((wrap + sss) * l.shadowAttenuation * l.distanceAttenuation);
                half3 amb = SampleSH(nl) * lerp(half3(1, 1, 1), half3(1.02, 1.05, 0.82), 0.8);
                half3 c = albedo.rgb * (diff + amb);
                c += _NTD_Rim.rgb * albedo.rgb * pow(1.0 - saturate(abs(dot(n, vd))), 3.0) * 0.9;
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            float4 vert(Attributes i) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                ws += WindOffset(ws, i.color.r);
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            float4 vert(Attributes i) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                ws += WindOffset(ws, i.color.r);
                return TransformWorldToHClip(ws);
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
