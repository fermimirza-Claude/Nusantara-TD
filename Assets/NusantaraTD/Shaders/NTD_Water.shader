// Air bergerak (URP, transparan) di atas genangan yang sudah dilukis di tanah:
// riak gelombang (normal prosedural), pantulan langit (fresnel), kilau matahari, busa di tepi daratan,
// tepi lembut menyatu ke pasir lukisan. Satu quad per genangan; UV 0..1, _Size = ukuran genangan (petak).
Shader "NusantaraTD/Water"
{
    Properties
    {
        _Shallow ("Dangkal", Color) = (0.32, 0.62, 0.66, 1)
        _Deep ("Dalam", Color) = (0.08, 0.3, 0.42, 1)
        _Sky ("Langit", Color) = (0.7, 0.85, 1, 1)
        _Foam ("Busa", Color) = (0.95, 0.98, 1, 1)
        _Size ("Ukuran (petak)", Vector) = (4, 4, 0, 0)
        _Glow ("Pendar", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Sky, _Foam;
                float4 _Size;
                half _Glow;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            V vert(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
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

            // Jarak ke daratan dengan garis pantai membulat & berlekuk: RUMUS SAMA dengan GroundPainter.PaintMask
            float Shore(float2 p, float2 size)
            {
                float rad = min(1.3, min(size.x, size.y) * 0.46);
                float2 q = abs(p - size * 0.5) - (size * 0.5 - rad);
                float wob = 0.10 * sin(p.x * 1.7 + size.y) + 0.09 * sin(p.y * 2.3 + size.x * 1.3) + 0.06 * sin((p.x + p.y) * 3.1);
                return -(length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - rad + 0.12 + wob);
            }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.uv * _Size.xy;                                  // petak
                float d = Shore(p, _Size.xy);                                 // jarak ke tepi (petak); < 0 = daratan
                float2 w = i.positionWS.xz;

                // riak: jumlah gelombang searah + noise bergerak
                float2 g = float2(0, 0);
                g += float2(0.8, 0.6) * cos(dot(w, float2(0.8, 0.6)) * 2.1 + t * 1.6) * 0.5;
                g += float2(-0.5, 0.86) * cos(dot(w, float2(-0.5, 0.86)) * 3.3 + t * 2.1) * 0.32;
                g += float2(0.2, -0.98) * cos(dot(w, float2(0.2, -0.98)) * 5.7 + t * 2.9) * 0.18;
                float n1 = N2(w * 2.2 + t * float2(0.25, 0.18));
                float n2 = N2(w * 3.7 - t * float2(0.2, 0.31));
                g += (float2(n1, n2) - 0.5) * 0.6;
                half3 nrm = normalize(half3(-g.x * 0.16, 1.0, -g.y * 0.16));

                half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light l = GetMainLight();
                half depth = saturate(d / 1.6);
                half3 c = lerp(_Shallow.rgb, _Deep.rgb, depth);
                c *= 0.65 + 0.35 * saturate(dot(nrm, l.direction)) * l.color;
                half fres = pow(1.0 - saturate(dot(nrm, v)), 4.0);
                c = lerp(c, _Sky.rgb, fres * 0.55 + 0.08);
                // kilau matahari (melewati ambang bloom)
                half3 rf = reflect(-l.direction, nrm);
                half spec = pow(saturate(dot(rf, v)), 90.0);
                half sparkle = smoothstep(0.90, 0.98, N2(w * 13.0 + t * 0.7)) * smoothstep(0.45, 0.65, n1);
                // jaring cahaya (kaustik) halus: punggungan dua noise yang bergerak berlawanan
                half ra = 1.0 - abs(2.0 * N2(w * 3.1 + t * float2(0.22, -0.15)) - 1.0);
                half rb = 1.0 - abs(2.0 * N2(float2(0.8 * w.x - 0.6 * w.y, 0.6 * w.x + 0.8 * w.y) * 3.7 - t * float2(0.17, 0.2)) - 1.0);
                half ca = ra * rb; ca *= ca; ca *= ca;
                c += _Shallow.rgb * ca * (0.55 - 0.3 * depth);
                c += l.color * (spec * 1.8 + sparkle * 0.35);
                // busa tepi: garis bergelombang yang maju-mundur + bintik busa
                float edge = d + (n1 - 0.5) * 0.25 + sin(t * 1.3 + w.x * 1.7 + w.y * 1.3) * 0.06;
                // renda busa: garis tipis di bibir air + gelembung halus yang memudar ke tengah
                half lace = N2(w * 11.0 + t * float2(0.3, -0.2)) * 0.6 + N2(w * 23.0 - t * 0.25) * 0.4;
                half foam = smoothstep(0.075, 0.02, abs(edge - 0.13)) * (0.45 + 0.55 * lace);
                foam += smoothstep(0.52, 0.72, lace) * smoothstep(0.55, 0.16, edge) * smoothstep(0.04, 0.12, edge) * 0.7;
                c = lerp(c, _Foam.rgb, saturate(foam) * 0.5);
                c += _Shallow.rgb * _Glow * (0.6 + 0.4 * sin(t * 1.5 + w.x));
                c = MixFog(c, i.fog);
                half a = smoothstep(0.02, 0.32, d) * (0.72 + 0.25 * depth) + saturate(foam) * 0.2 * step(0.02, d);
                return half4(c, saturate(a) * step(0.0, d));
            }
            ENDHLSL
        }
    }
}
