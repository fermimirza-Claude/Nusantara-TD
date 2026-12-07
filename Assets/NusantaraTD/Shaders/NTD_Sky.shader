// Kubah langit (URP): gradasi zenit -> cakrawala (sama dengan warna kabut agar menyatu), pendar matahari,
// dan awan tipis prosedural yang bergerak pelan. Digambar paling awal tanpa menulis kedalaman; tanpa kabut.
Shader "NusantaraTD/Sky"
{
    Properties
    {
        _Top ("Zenit", Color) = (0.32, 0.55, 0.9, 1)
        _Horizon ("Cakrawala", Color) = (0.85, 0.9, 0.95, 1)
        _SunCol ("Matahari", Color) = (1, 0.9, 0.7, 1)
        _Cloud ("Awan", Color) = (1, 1, 1, 1)
        _CloudAmt ("Banyak awan", Range(0, 1)) = 0.5
        _Stars ("Bintang", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Skybox" }
        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Horizon, _SunCol, _Cloud;
                half _CloudAmt, _Stars;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
            #if UNITY_REVERSED_Z
                o.positionCS.z = o.positionCS.w * 0.000001;   // selalu di belakang semuanya
            #else
                o.positionCS.z = o.positionCS.w * 0.999999;
            #endif
                o.dir = i.positionOS.xyz;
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
                float3 d = normalize(i.dir);
                float h = saturate(d.y);
                half3 c = lerp(_Horizon.rgb, _Top.rgb, pow(h, 0.55));
                // di bawah cakrawala: tetap warna cakrawala (menyatu dengan kabut tanah)
                c = d.y < 0 ? _Horizon.rgb : c;
                Light l = GetMainLight();
                half sun = saturate(dot(d, l.direction));
                c += _SunCol.rgb * (pow(sun, 8.0) * 0.35 + pow(sun, 300.0) * 1.5);
                // awan: proyeksi ke bidang langit, dua lapis noise bergerak
                float2 uv = d.xz / max(0.08, d.y + 0.25) * 1.6;
                float t = _Time.y * 0.012;
                float n = N2(uv + float2(t, t * 0.6)) * 0.6 + N2(uv * 2.3 - float2(t * 1.7, t)) * 0.3 + N2(uv * 5.1 + t * 2.0) * 0.1;
                half cl = smoothstep(1.0 - _CloudAmt * 0.75, 1.05 - _CloudAmt * 0.35, n) * smoothstep(-0.02, 0.25, d.y);
                half3 cc = _Cloud.rgb * (0.85 + 0.25 * sun);
                c = lerp(c, cc, cl * 0.85);
                // bintang (malam)
                float2 su = d.xz / max(0.05, d.y + 0.1) * 40.0;
                half st = step(0.985, H21(floor(su))) * smoothstep(0.1, 0.4, d.y) * (1.0 - cl);
                c += st * _Stars * (0.6 + 0.4 * sin(_Time.y * 3.0 + H21(floor(su)) * 20.0));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
