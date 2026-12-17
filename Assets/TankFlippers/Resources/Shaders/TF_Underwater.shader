Shader "TF/Underwater"
{
    // Full-screen pass while the local (tiny) player is under water in a tank. Everything is worked out in the tank's
    // local space (the C# side sends the world-to-tank matrix and the water box): depth fog over the part of each view
    // ray that runs through water, caustics on the gravel / decor / glass, light shafts from the surface, the surface
    // seen from below (Snell's window inside ~49 degrees, a silvery mirror outside it) and a gentle wobble.
    Properties
    {
        _Density ("Fog per metre", Float) = 2.4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "TFUnderwater"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _Density;
            float4x4 _UW_W2L;        // world -> tank local
            float4 _UW_Min, _UW_Max; // water box in tank local space (max.y = the surface)
            float4 _UW_Deep, _UW_Shallow, _UW_Led; // fog colours, LED colour (a = how lit)
            float4 _UW_Params;       // x murk 0..1, y pattern scale (1 = shop size), z caustic strength, w shaft strength

            float2 Hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }
            float Hash1(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            // distance to the nearest cell border of a wobbling Voronoi pattern: 0 on the border
            float VoroEdge(float2 p, float t)
            {
                float2 g = floor(p), f = frac(p);
                float d1 = 8.0, d2 = 8.0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 b = float2(x, y);
                    float2 o = Hash2(g + b);
                    o = 0.5 + 0.45 * sin(t + 6.2831 * o);
                    float2 r = b + o - f;
                    float d = dot(r, r);
                    if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                }
                return sqrt(d2) - sqrt(d1);
            }

            // the bright web of light the rippled surface focuses onto things below it
            float Caustic(float2 p, float t)
            {
                float a = VoroEdge(p, t * 1.1);
                float b = VoroEdge(p * 1.37 + float2(3.1, 7.7), -t * 0.9 + 1.7);
                float c = 1.0 - smoothstep(0.0, 0.16, a);
                float d = 1.0 - smoothstep(0.0, 0.2, b);
                return saturate(c * c * 0.9 + d * d * 0.55 + c * d * 0.8);
            }

            // light shafts: bright streaks hanging down from the surface, drifting slowly
            float Shaft(float2 q, float t)
            {
                float s = sin(q.x * 1.0 + t * 0.55) * sin(q.y * 0.8 - t * 0.4) + 0.6 * sin((q.x - q.y) * 0.63 + t * 0.8) + 0.35 * sin(q.x * 2.3 - q.y * 1.7 - t * 0.3);
                return smoothstep(0.55, 1.35, s);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv0 = input.texcoord;
                float t = _Time.y;
                float ps = max(_UW_Params.y, 0.05);
                // gentle wobble, a bit stronger at the edges of the screen
                float2 ctr = uv0 - 0.5;
                float edge = saturate(dot(ctr, ctr) * 3.0);
                float2 wob = float2(sin(uv0.y * 38.0 + t * 2.1) + 0.5 * sin(uv0.y * 71.0 - t * 3.3), cos(uv0.x * 31.0 + t * 1.7) + 0.5 * cos(uv0.x * 63.0 + t * 2.6));
                float2 uv = uv0 + wob * (0.0011 + edge * 0.0016);

            #if UNITY_REVERSED_Z
                float raw = SampleSceneDepth(uv);
            #else
                float raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(uv));
            #endif
                float3 wpos = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float3 ro = _WorldSpaceCameraPos;
                float3 dv = wpos - ro;
                float d = length(dv);
                float3 rd = dv / max(d, 1e-5);

                float3 lro = mul(_UW_W2L, float4(ro, 1)).xyz;
                float3 lrd = normalize(mul((float3x3)_UW_W2L, rd));
                float3 bmin = _UW_Min.xyz, bmax = _UW_Max.xyz;
                lro = clamp(lro, bmin + 0.0005, bmax - 0.0005);
                float top = bmax.y;

                // where the ray leaves the water box, and through which face
                float3 inv = 1.0 / (abs(lrd) > 1e-5 ? lrd : (lrd >= 0 ? 1e-5 : -1e-5));
                float3 tf = ((lrd > 0 ? bmax : bmin) - lro) * inv;
                float tExit = min(tf.x, min(tf.y, tf.z));
                bool viaTop = tf.y <= tExit + 1e-5 && lrd.y > 0;
                float seg = min(d, tExit);
                bool beyond = d > tExit + 0.003;

                half3 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;

                float murk = _UW_Params.x;
                float lit = saturate(_UW_Led.a);
                float3 deep = _UW_Deep.rgb, shallow = _UW_Shallow.rgb;
                // fog colour: brighter looking up towards the light, darker looking down
                float upk = saturate(lrd.y * 0.55 + 0.45);
                float depthK = saturate((top - lro.y) / max(bmax.y - bmin.y, 0.05));
                float3 fogCol = lerp(deep, shallow, upk * (1.0 - depthK * 0.35));
                fogCol *= lerp(0.55, 1.0, lit);
                fogCol += _UW_Led.rgb * 0.04 * lit;

                float3 lp = lro + lrd * d;   // the scene point in tank space
                float3 dwx = ddx(wpos), dwy = ddy(wpos);
                float3 nw = normalize(cross(dwy, dwx) + 1e-7);
                if (dot(nw, rd) > 0) nw = -nw;
                if (!beyond)
                {
                    // caustics on everything in the tank, strongest on surfaces that face up, fading with depth
                    float3 nl = mul((float3x3)_UW_W2L, nw);
                    float facing = saturate(nl.y) * 0.8 + 0.2;
                    float below = max(0, top - lp.y);
                    float2 cp = (lp.xz + lp.y * 0.35 * float2(0.6, 0.4)) * (26.0 / ps);
                    float c = Caustic(cp, t * 1.3);
                    float ck = _UW_Params.z * facing * exp(-below * 2.2 / ps) * lit * (1.0 - murk * 0.7);
                    col += (col * 1.6 + float3(0.25, 0.4, 0.42)) * c * ck;
                }
                else if (viaTop)
                {
                    // the surface from below: inside the window you see out (wobbly), outside it mirrors the tank
                    float3 hit = lro + lrd * tExit;
                    float2 hp = hit.xz * (40.0 / ps);
                    float2 rip = float2(sin(hp.x * 1.3 + t * 2.4) + 0.6 * sin(hp.y * 1.9 - t * 1.8 + hp.x * 0.7),
                                        cos(hp.y * 1.1 + t * 2.0) + 0.6 * cos(hp.x * 1.7 + t * 2.7 - hp.y * 0.5));
                    float cosA = lrd.y;
                    float window = smoothstep(0.62, 0.7, cosA + rip.x * 0.008);
                    float2 ruv = uv + rip * 0.0035;
                    half3 outside = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, ruv).rgb;
                    outside = lerp(outside, outside * float3(0.85, 1.0, 1.05) + 0.05, 0.5);
                    float shimmer = pow(saturate(0.5 + 0.25 * (rip.x + rip.y)), 6.0);
                    float3 mirror = lerp(deep, shallow, 0.65) * lerp(0.7, 1.15, lit) + shimmer * 0.35 * lerp(0.4, 1.0, lit);
                    float rim = (1.0 - smoothstep(0.0, 0.05, abs(cosA - 0.66))) * 0.6;
                    col = lerp(mirror, outside * 1.05 + shimmer * 0.12, window) + rim * float3(0.6, 0.9, 1.0) * lerp(0.4, 1.0, lit);
                }
                else
                {
                    // through the glass: the room outside, seen through water and glass
                    col = lerp(col, col * float3(0.72, 0.92, 0.95) + fogCol * 0.25, 0.55 + murk * 0.3);
                }

                // fog over the part of the ray inside the water
                float dens = _Density * (1.0 + murk * 3.0) / ps;
                float fog = 1.0 - exp(-seg * dens);
                col = lerp(col, fogCol, saturate(fog * 0.92 + murk * 0.2));

                // light shafts: march the in-water part of the ray (jittered against banding)
                if (_UW_Params.w > 0.001)
                {
                    const int N = 10;
                    float len = min(seg, 0.6 * ps);
                    float stepL = len / N;
                    float jit = Hash1(uv0 * _ScreenParams.xy + frac(t * 7.0));
                    float acc = 0;
                    [unroll] for (int i = 0; i < N; i++)
                    {
                        float3 p = lro + lrd * ((i + jit) * stepL);
                        float dep = max(0, top - p.y);
                        float2 q = (p.xz + float2(0.35, 0.2) * dep) * (34.0 / ps);
                        acc += Shaft(q, t) * exp(-dep * 3.0 / ps);
                    }
                    acc *= stepL / ps;
                    col += (shallow * 0.6 + float3(0.4, 0.45, 0.4) + _UW_Led.rgb * 0.2) * acc * _UW_Params.w * lit * (1.0 - murk * 0.6);
                }

                // darker corners
                col *= 1.0 - edge * 0.35;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
