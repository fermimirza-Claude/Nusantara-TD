// Tanah bioma (URP): tekstur daratan & jalur yang diulang (seamless) dengan normal map, dicampur oleh
// masker per peta (R = jalur, G = pasir tepi air, B = bayangan/alur, A = dasar air) dari GroundPainter.PaintMask.
// Anti-pengulangan: dua sampel per tekstur (skala & rotasi berbeda) dibaur noise frekuensi rendah + variasi
// terang makro, jadi pola tidak tampak kotak-kotak. Jalur dicampur berbasis tinggi (batu menonjol di tepi).
// Smoothness rendah (0.15–0.25) kecuali rawa basah; emisi celah magma untuk bioma kawah (bloom).
Shader "NusantaraTD/Ground"
{
    Properties
    {
        _GroundTex ("Daratan", 2D) = "white" {}
        [Normal] _GroundNrm ("Daratan normal", 2D) = "bump" {}
        _PathTex ("Jalur", 2D) = "white" {}
        [Normal] _PathNrm ("Jalur normal", 2D) = "bump" {}
        _Mask ("Masker peta", 2D) = "black" {}
        _MaskRect ("Masker: x0 z0 lebar tinggi (dunia)", Vector) = (-15, -10, 30, 20)
        _GroundTint ("Rona daratan", Color) = (1, 1, 1, 1)
        _PathTint ("Rona jalur", Color) = (1, 1, 1, 1)
        _ShoreTint ("Pasir tepi", Color) = (0.86, 0.78, 0.6, 1)
        _WaterTint ("Dasar air", Color) = (0.2, 0.42, 0.5, 1)
        _GroundScale ("Skala daratan (ulang/meter)", Float) = 0.45
        _PathScale ("Skala jalur (ulang/meter)", Float) = 0.6
        _NrmStr ("Kekuatan normal", Float) = 1
        _Smooth ("Smoothness", Range(0, 1)) = 0.2
        _PathSmooth ("Smoothness jalur", Range(0, 1)) = 0.2
        _GroundDesat ("Desaturasi daratan", Range(0, 1)) = 0
        _PathDesat ("Desaturasi jalur", Range(0, 1)) = 0
        _PathDark ("Gelap jalur (tanah basah)", Range(0.3, 1.2)) = 0.82
        _GroundSat ("Saturasi daratan", Range(0.5, 1.6)) = 1.15
        _BorderColor ("Warna kerikil tepi jalur", Color) = (0.62, 0.6, 0.55, 1)
        _BorderStr ("Kekuatan tepi jalur", Range(0, 1)) = 1
        _Emit ("Emisi magma", Float) = 0
        [HDR] _EmitColor ("Warna magma", Color) = (3, 0.9, 0.2, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _GroundTex_ST, _PathTex_ST, _Mask_ST, _GroundNrm_ST, _PathNrm_ST;
                float4 _MaskRect;
                half4 _GroundTint, _PathTint, _ShoreTint, _WaterTint, _EmitColor;
                float _GroundScale, _PathScale;
                half _NrmStr, _Smooth, _PathSmooth, _Emit, _GroundDesat, _PathDesat;
                half _PathDark, _GroundSat, _BorderStr;
                half4 _BorderColor;
            CBUFFER_END

            TEXTURE2D(_GroundTex); SAMPLER(sampler_GroundTex);
            TEXTURE2D(_GroundNrm); SAMPLER(sampler_GroundNrm);
            TEXTURE2D(_PathTex); SAMPLER(sampler_PathTex);
            TEXTURE2D(_PathNrm); SAMPLER(sampler_PathNrm);
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fog : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float H21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float N2(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(H21(i), H21(i + float2(1, 0)), f.x), lerp(H21(i + float2(0, 1)), H21(i + float2(1, 1)), f.x), f.y);
            }

            // dua sampel (asli & diputar 37°, skala 0.83) dibaur noise -> warna & normal (ruang tangen, xy)
            void Sample2(TEXTURE2D_PARAM(t, st), TEXTURE2D_PARAM(nt, nst), float2 w, float2 dx, float2 dy, float scale, float blend, out half3 col, out half3 nrm)
            {
                const float ca = 0.7986, sa = 0.6018;
                float2 uvA = w * scale;
                float2 uvB = float2(ca * w.x - sa * w.y, sa * w.x + ca * w.y) * scale * 0.83 + float2(0.37, 0.71);
                float2 dxA = dx * scale, dyA = dy * scale;
                float2 dxB = float2(ca * dx.x - sa * dx.y, sa * dx.x + ca * dx.y) * scale * 0.83;
                float2 dyB = float2(ca * dy.x - sa * dy.y, sa * dy.x + ca * dy.y) * scale * 0.83;
                half3 cA = SAMPLE_TEXTURE2D_GRAD(t, st, uvA, dxA, dyA).rgb;
                half3 cB = SAMPLE_TEXTURE2D_GRAD(t, st, uvB, dxB, dyB).rgb;
                half3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(nt, nst, uvA, dxA, dyA), _NrmStr);
                half3 nB = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(nt, nst, uvB, dxB, dyB), _NrmStr);
                // normal B kembali ke sumbu dunia (putar balik)
                nB.xy = half2(ca * nB.x + sa * nB.y, -sa * nB.x + ca * nB.y);
                col = lerp(cA, cB, blend);
                nrm = normalize(lerp(nA, nB, blend));
            }

            half Lum(half3 c) { return dot(c, half3(0.3, 0.59, 0.11)); }

            half4 frag(V i) : SV_Target
            {
                float2 w = i.positionWS.xz;
                float2 dx = ddx(w), dy = ddy(w);
                // Kedua ubin tetap berkontribusi agar pola berulang tidak mendominasi bentang luas.
                float nb = lerp(0.20, 0.80, smoothstep(0.3, 0.7, N2(w * 0.09 + 3.1)));
                float macro = 0.86 + 0.24 * N2(w * 0.035 + 11.7) + 0.06 * (N2(w * 0.4) - 0.5);

                float2 muv = (w - _MaskRect.xy) / _MaskRect.zw;
                half4 m = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, muv);
                half inside = step(0.0, muv.x) * step(muv.x, 1.0) * step(0.0, muv.y) * step(muv.y, 1.0);
                m *= inside;

                half3 gc, gn, pc, pn;
                Sample2(TEXTURE2D_ARGS(_GroundTex, sampler_GroundTex), TEXTURE2D_ARGS(_GroundNrm, sampler_GroundNrm), w, dx, dy, _GroundScale, nb, gc, gn);
                half3 rawG = gc;
                half dg = Lum(SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, w * _GroundScale * 3.7 + 0.21).rgb);
                gc *= 1.0 + (dg - Lum(gc)) * 0.45;

                // Di luar jalur, mask memaksa pa=0. Hindari 5 fetch tekstur jalur pada piksel tersebut.
                // Gradien UV dihitung sebelum branch: mipmap tetap benar di batas jalur.
                pc = gc; pn = gn;
                UNITY_BRANCH
                if (m.r >= 0.02)
                {
                    Sample2(TEXTURE2D_ARGS(_PathTex, sampler_PathTex), TEXTURE2D_ARGS(_PathNrm, sampler_PathNrm), w, dx, dy, _PathScale, 1.0 - nb, pc, pn);
                    float microScale = _PathScale * 3.3;
                    half dp = Lum(SAMPLE_TEXTURE2D_GRAD(_PathTex, sampler_PathTex, w * microScale + 0.53, dx * microScale, dy * microScale).rgb);
                    pc *= 1.0 + (dp - Lum(pc)) * 0.4;
                }
                // tepi jalur: piksel rumput yang dekat jalur (maks 4 sampel tetangga ~0,2 petak) -> pita kerikil
                float2 px = 0.2 / _MaskRect.zw;
                half nb4 = max(max(SAMPLE_TEXTURE2D(_Mask, sampler_Mask, muv + float2(px.x, 0)).r, SAMPLE_TEXTURE2D(_Mask, sampler_Mask, muv - float2(px.x, 0)).r),
                               max(SAMPLE_TEXTURE2D(_Mask, sampler_Mask, muv + float2(0, px.y)).r, SAMPLE_TEXTURE2D(_Mask, sampler_Mask, muv - float2(0, px.y)).r));
                half border = saturate((nb4 - m.r) * 1.6) * inside * (1.0 - m.a);

                gc = lerp(gc, Lum(gc).xxx, _GroundDesat);
                gc = max(0, lerp(Lum(gc).xxx, gc, _GroundSat));            // rumput lebih hidup -> kontras dengan jalur
                pc = lerp(pc, Lum(pc).xxx, _PathDesat);
                pc *= _PathDark;                                             // jalur sedikit gelap seperti tanah padat / batu tua
                // variasi batu pipih: bercak terang-gelap lembut berukuran ~setengah petak
                pc *= 0.88 + 0.24 * N2(w * 2.1 + 7.7);
                half3 g = gc * _GroundTint.rgb * macro;
                half3 p = pc * _PathTint.rgb * (0.92 + 0.08 * macro);
                // campur berbasis tinggi: batu/papan jalur menonjol di tepi, rumput menyusup di sela
                half hp = Lum(pc), hg = Lum(gc);
                half pa = saturate((m.r - 0.5) * 4.0 + (hp - hg) * 1.4 + 0.5);
                pa = m.r < 0.02 ? 0 : (m.r > 0.98 ? 1 : pa);
                half3 c = lerp(g, p, pa);
                half3 n = normalize(lerp(gn, pn, pa));
                half smooth = lerp(_Smooth, max(_PathSmooth, 0.32), pa);   // kilau tipis cahaya bulan di permukaan jalur
                // pasir tepi air & dasar air
                c = lerp(c, _ShoreTint.rgb * (0.75 + 0.5 * hg), m.g * 0.85);
                c = lerp(c, _WaterTint.rgb * (0.7 + 0.3 * hg), m.a * 0.9);
                c *= 1.0 - m.b * 0.45;

                // kerikil pembatas: gumpalan noise berbentuk batu kecil di pita tepi, dengan bayangan di bawahnya
                float pnz = N2(w * 9.0 + 5.3) * 0.65 + N2(w * 21.0 + 1.7) * 0.35;
                half pebble = smoothstep(0.5, 0.56, pnz) * border;
                half under = smoothstep(0.42, 0.5, pnz) * border;
                c *= 1.0 - (under * 0.45 + border * 0.18) * _BorderStr;     // tanah basah gelap di bibir jalur
                half3 pcol = _BorderColor.rgb * (0.75 + 0.5 * N2(w * 37.0)) * (0.85 + 0.3 * hg);
                c = lerp(c, pcol, pebble * _BorderStr);
                smooth = lerp(smooth, 0.35, pebble * _BorderStr);
                // ruang tangen bidang datar: u -> x dunia, v -> z dunia
                half3 nw = normalize(half3(n.x, n.z, n.y));
                float4 sc = TransformWorldToShadowCoord(i.positionWS);
                Light l = GetMainLight(sc);
                half atten = l.shadowAttenuation * l.distanceAttenuation;
                half ndl = saturate(dot(nw, l.direction));
                half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half3 hv = normalize(l.direction + v);
                half sp = pow(saturate(dot(nw, hv)), exp2(10.0 * smooth + 1.0)) * smooth * 1.5;
                half3 col = c * (l.color * ndl * atten + SampleSH(nw)) + l.color * sp * atten;

                // magma: celah oranye terang dari tekstur menyala (hanya bioma kawah), sedikit berdenyut
                half glow = saturate((rawG.r - rawG.b * 1.4 - 0.28) * 3.0) * (1.0 - pa) * (1.0 - m.a);
                glow *= 0.75 + 0.25 * sin(_Time.y * 1.7 + N2(w * 0.5) * 6.28);
                col += _EmitColor.rgb * glow * _Emit;

                col = MixFog(col, i.fog);
                return half4(col, 1);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS : POSITION; };
            float4 vert(A i) : SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
