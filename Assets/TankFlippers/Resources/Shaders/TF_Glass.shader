Shader "TF/Glass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.7,0.9,1,0.035)
        _EdgeColor ("Edge Color", Color) = (0.7,0.95,1,0.35)
        _AlgaeColor ("Algae Color", Color) = (0.33,0.5,0.14,1)
        _AlgaeColor2 ("Algae Color 2", Color) = (0.16,0.3,0.08,1)
        _SmudgeColor ("Smudge Color", Color) = (0.62,0.58,0.5,1)
        _DirtVol ("Dirt Volume", 3D) = "black" {}
        _DirtMin ("Dirt Min (OS)", Vector) = (-0.5,-0.5,0,0)
        _DirtSize ("Dirt Size (OS)", Vector) = (1,1,1,0)
        _DirtEnabled ("Dirt Enabled", Float) = 0
        _NoiseScale ("Noise Scale", Float) = 7
        _Highlight ("Highlight", Float) = 0
        _DirtReveal ("Dirt Reveal (x inner, y outer)", Vector) = (0,0,0,0)
        _Fade ("Fade (decorate view)", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardGlass"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE3D(_DirtVol); SAMPLER(sampler_DirtVol);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _EdgeColor;
                half4 _AlgaeColor;
                half4 _AlgaeColor2;
                half4 _SmudgeColor;
                float4 _DirtMin;
                float4 _DirtSize;
                half _DirtEnabled;
                half _NoiseScale;
                half _Highlight;
                half4 _DirtReveal;
                half _Fade;
            CBUFFER_END

            #include "TF_Outdoor.hlsl"
            float3 _TF_AmbientSky;
            float _TF_RoomLight;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x)
            {
                float3 i = floor(x); float3 f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float Fbm(float3 p) { float v = 0, a = 0.5; for (int k = 0; k < 4; k++) { v += a * Noise(p); p = p * 2.1 + 13.7; a *= 0.5; } return v; }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionOS = v.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                if (!isFront) N = -N;
                float3 V = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                half ndv = saturate(abs(dot(N, V)));
                half fres = pow(1.0 - ndv, 4.0);

                Light ml = GetMainLight();
                half3 amb = _TF_AmbientSky;
                half lightAmt = saturate(dot(N, ml.direction) * 0.5 + 0.5);

                // base glass
                half3 col = _Tint.rgb;
                half alpha = _Tint.a * 0.4 + fres * 0.22; // (clean glass is seen through, not looked at)

                // cartoon glass streaks
                float diag = (i.positionOS.x * 1.1 + i.positionOS.y * 1.6) * 1.4;
                float fd = frac(diag * 0.5 + 0.3);
                half band = step(frac(floor(diag * 0.5 + 0.3) * 0.618), 0.45);
                half streak = step(0.80, fd) * step(fd, 0.86) + step(0.885, fd) * step(fd, 0.9);
                half streaks = streak * band * 0.22 * (0.6 + 0.4 * lightAmt);
                col = lerp(col, half3(1,1,1), streaks);
                alpha = max(alpha, streaks);

                // edge frame glint
                float2 e = min(i.uv, 1.0 - i.uv);
                if (_DirtMin.w > 0.5) e.x = 1.0; // (bent glass goes on round the corner)
                half edge = 1.0 - smoothstep(0.0, 0.025, min(e.x, e.y));
                col = lerp(col, _EdgeColor.rgb, edge);
                alpha = max(alpha, edge * _EdgeColor.a);
                // clean glass only shows the light around it: in a dark room it must not glow grey
                col *= lerp(0.12, 1.0, saturate(_TF_RoomLight));

                if (_DirtEnabled > 0.5)
                {
                    float2 uv2 = _DirtMin.w > 0.5 ? i.uv : (i.positionOS.xy - _DirtMin.xy) / max(_DirtSize.xy, 0.0001); // w = 1: bent glass, unrolled in the UVs
                    uv2 = float2(clamp(uv2.x, _DirtSize.w, 1.0 - _DirtSize.w), saturate(uv2.y)); // no dirt in the last column: carry on
                    half inner = SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, float3(uv2, 0.25)).r;
                    half outer = SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, float3(uv2, 0.75)).r;

                    float3 p = i.positionOS * _NoiseScale;
                    float n = Fbm(p);
                    float n2 = Noise(p * 3.7 + 11.0);
                    // algae on the inside: blotchy, opaque green
                    half algae = smoothstep(n - 0.1, n + 0.1, inner * 1.2 - 0.06);
                    half3 acol = lerp(_AlgaeColor2.rgb, _AlgaeColor.rgb, n2);
                    acol *= (0.55 + 0.45 * lightAmt) * ml.color + amb * 0.35;
                    // smudges outside: streaky fingerprints/dust
                    float sm = Noise(float3(i.positionOS.x * _NoiseScale * 0.6, i.positionOS.y * _NoiseScale * 2.5, 3.0)) * 0.6 + n2 * 0.4;
                    half smudge = smoothstep(sm - 0.12, sm + 0.12, outer * 1.15 - 0.05);
                    half3 scol = _SmudgeColor.rgb * ((0.6 + 0.4 * lightAmt) * ml.color + amb * 0.3);

                    // every bit of dirt that counts is visible: low amounts read as a thin film instead of vanishing
                    algae = max(algae, smoothstep(0.012, 0.06, inner) * (0.42 + 0.2 * n2));
                    smudge = max(smudge, smoothstep(0.012, 0.06, outer) * (0.5 + 0.2 * n2));

                    col = lerp(col, acol, algae * 0.96);
                    alpha = lerp(alpha, 0.86, algae);
                    col = lerp(col, scol, smudge * 0.7);
                    alpha = max(alpha, smudge * 0.62);

                    // near-done outline: a soft ring just outside the last specks of each layer
                    if (_DirtReveal.x + _DirtReveal.y > 0.001)
                    {
                        float2 o = 0.014 / max(_DirtSize.xy, 0.0001);
                        half nbIn = 0, nbOut = 0;
                        [unroll] for (int k = 0; k < 8; k++)
                        {
                            float a = k * 0.785398;
                            float2 q = saturate(uv2 + float2(cos(a), sin(a)) * o);
                            nbIn = max(nbIn, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, float3(q, 0.25)).r);
                            nbOut = max(nbOut, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, float3(q, 0.75)).r);
                        }
                        half ringIn = saturate(smoothstep(0.012, 0.05, nbIn) - smoothstep(0.012, 0.05, inner)) * _DirtReveal.x;
                        half ringOut = saturate(smoothstep(0.012, 0.05, nbOut) - smoothstep(0.012, 0.05, outer)) * _DirtReveal.y;
                        half pulse = 0.7 + 0.3 * sin(_Time.y * 4.0);
                        col = lerp(col, half3(1.0, 0.93, 0.5), ringIn * 0.8 * pulse);
                        col = lerp(col, half3(0.75, 0.97, 1.0), ringOut * 0.8 * pulse);
                        alpha = max(alpha, max(ringIn, ringOut) * 0.7 * pulse);
                    }
                }

                if (_Highlight > 0.001)
                {
                    half pulse = 0.5 + 0.5 * sin(_Time.y * 7.0);
                    col += _Highlight * half3(1.0, 0.85, 0.35) * (0.1 + 0.1 * pulse);
                    alpha = max(alpha, _Highlight * 0.15);
                }
                half outside = TF_Outside(i.positionWS, N);
                col = TF_Fogged(col * lerp(1.0, _TF_OutTint.rgb, outside), i.positionWS, outside);
                // the decorate view fades the panes (and their dirt) away; a faint edge stays so the tank keeps its shape
                half keep = 1.0 - _Fade;
                return half4(col, saturate(alpha) * keep + edge * _EdgeColor.a * 0.25 * _Fade);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
