Shader "TF/Outline"
{
    Properties
    {
        _OutlineThickness ("Thickness (px)", Float) = 1.2
        _OutlineColor ("Outline Color (rgb mult, a strength)", Color) = (0.08,0.06,0.14,0.92)
        _DepthSens ("Depth Sensitivity", Float) = 0.06
        _NormalSens ("Normal Sensitivity", Float) = 0.45
        _MaxDist ("Fade Distance", Float) = 60
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "TFOutline"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float _OutlineThickness;
            float4 _OutlineColor;
            float _DepthSens;
            float _NormalSens;
            float _MaxDist;
            float _TF_OutlineScale;
            float _TF_OutlineOff; // the Outline option (0 = on; unset globals read 0, so the editor keeps its lines)

            float4 _TF_FogCol, _TF_Day; float _TF_CamOut;
            float Clear(float d) { float f = d * _TF_FogCol.a * _TF_Day.x * _TF_CamOut; return exp(-1.4 * f * sqrt(max(f, 0.0))); }

            float EyeDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            // A jump that holds over two samples in the same direction. A one-pixel sliver (the side of a road dash,
            // a kerb edge, a far-away twig) flips on and off as the camera moves; it never holds over two samples,
            // so it draws no line and can't flicker.
            float Held(float j1, float j2) { return j1 * j2 > 0 ? min(abs(j1), abs(j2)) : 0; }

            // The ink mask of one pixel is yes or no, so a slanted line is a staircase and a line near the limit a row of
            // dashes that crawl when the camera moves. The mask is therefore worked out for the pixel and its eight
            // neighbours (33 samples, shared between them) and blended: steps turn soft, gaps close, lone dots vanish.
            static float gD[49];
            static float3 gN[49];
            #define AT(x, y) ((y) * 7 + (x) + 24)

            float Edge(int x, int y)
            {
                int c = AT(x, y);
                float d0 = gD[c]; float3 n0 = gN[c];
                float de = 0, ne = 0;
                static const int step4[4] = { 1, -1, 7, -7 };
                [unroll] for (int k = 0; k < 4; k++)
                {
                    int a = c + step4[k], b = a + step4[k];
                    float d1 = gD[a], d2 = gD[b];
                    float thr = _DepthSens * min(d0, min(d1, d2)) + 0.015;
                    de = max(de, smoothstep(thr, thr * 1.6, Held(d1 - d0, d2 - d0)));
                    float j = min(1.0 - dot(n0, gN[a]), 1.0 - dot(n0, gN[b]));
                    ne = max(ne, smoothstep(_NormalSens, _NormalSens * 1.5, j));
                }
                // creases fade out sooner than silhouettes: far-away detail is where the shimmer lives
                float depthFade = 1.0 - smoothstep(_MaxDist * 0.6, _MaxDist, d0);
                float normalFade = 1.0 - smoothstep(_MaxDist * 0.35, _MaxDist * 0.7, d0);
                return max(de * depthFade, ne * normalFade) * Clear(d0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                if (_TF_OutlineOff > 0.5) return col;
                // (TF_Natural writes 1 into the normals' alpha: stones, wood and leaves that look real get no ink)
                float plain = 1.0 - SAMPLE_TEXTURE2D_X(_CameraNormalsTexture, sampler_PointClamp, uv).a;
                if (plain < 0.01) return col;

                float2 px = _ScreenSize.zw * max(1.0, floor(_OutlineThickness * max(_TF_OutlineScale, 0.5)));
                [unroll] for (int y = -3; y <= 3; y++)
                    [unroll] for (int x = -3; x <= 3; x++)
                    {
                        int i = AT(x, y);
                        if (abs(x) > 1 && abs(y) > 1) { gD[i] = 0; gN[i] = 0; continue; }
                        float2 p = uv + float2(x, y) * px;
                        gD[i] = EyeDepth(p); gN[i] = SampleSceneNormals(p);
                    }
                float ink = Edge(0, 0) * 4.0 + (Edge(1, 0) + Edge(-1, 0) + Edge(0, 1) + Edge(0, -1)) * 2.0 + Edge(1, 1) + Edge(-1, 1) + Edge(1, -1) + Edge(-1, -1);
                float edge = saturate((ink / 16.0 - 0.14) * 1.75);
                half3 lineCol = col.rgb * _OutlineColor.rgb;
                col.rgb = lerp(col.rgb, lineCol, edge * _OutlineColor.a * plain);
                return col;
            }
            ENDHLSL
        }

        // ---- the same lines in two steps (Art/Kit/Ink.cs): every pixel's own edge, then the blend of nine of them
        Pass
        {
            Name "TFInkEdges"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            float _OutlineThickness, _DepthSens, _NormalSens, _MaxDist, _TF_OutlineScale;
            float4 _TF_FogCol, _TF_Day; float _TF_CamOut;
            float Clear(float d) { float f = d * _TF_FogCol.a * _TF_Day.x * _TF_CamOut; return exp(-1.4 * f * sqrt(max(f, 0.0))); }
            float EyeDepth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
            float Held(float j1, float j2) { return j1 * j2 > 0 ? min(abs(j1), abs(j2)) : 0; }

            float Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord; float d0 = EyeDepth(uv);
                [branch] if (d0 >= _MaxDist) return 0; // (both fades below are over: most of a landscape)
                float3 n0 = SampleSceneNormals(uv); float2 px = _ScreenSize.zw * max(1.0, floor(_OutlineThickness * max(_TF_OutlineScale, 0.5)));
                float de = 0, ne = 0; static const float2 step4[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float2 a = uv + step4[k] * px, b = uv + step4[k] * 2.0 * px; float d1 = EyeDepth(a), d2 = EyeDepth(b);
                    float thr = _DepthSens * min(d0, min(d1, d2)) + 0.015; de = max(de, smoothstep(thr, thr * 1.6, Held(d1 - d0, d2 - d0)));
                    float j = min(1.0 - dot(n0, SampleSceneNormals(a)), 1.0 - dot(n0, SampleSceneNormals(b))); ne = max(ne, smoothstep(_NormalSens, _NormalSens * 1.5, j));
                }
                return max(de * (1.0 - smoothstep(_MaxDist * 0.6, _MaxDist, d0)), ne * (1.0 - smoothstep(_MaxDist * 0.35, _MaxDist * 0.7, d0))) * Clear(d0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "TFInk"
            Blend DstColor Zero, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            TEXTURE2D_X(_TF_Ink);
            float _OutlineThickness, _TF_OutlineScale; float4 _OutlineColor;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 p = int2(input.positionCS.xy), top = int2(_ScreenSize.xy) - 1; int s = (int)max(1.0, floor(_OutlineThickness * max(_TF_OutlineScale, 0.5)));
                static const float w[3] = { 1, 2, 1 }; float ink = 0;
                [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++) ink += LOAD_TEXTURE2D_X(_TF_Ink, clamp(p + int2(x, y) * s, 0, top)).r * w[x + 1] * w[y + 1];
                float edge = saturate((ink / 16.0 - 0.14) * 1.75); if (edge <= 0) discard;
                float plain = 1.0 - LOAD_TEXTURE2D_X(_CameraNormalsTexture, p).a; // (no ink on stones, wood and leaves that look real)
                return half4(lerp(1.0, _OutlineColor.rgb, edge * _OutlineColor.a * plain), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
