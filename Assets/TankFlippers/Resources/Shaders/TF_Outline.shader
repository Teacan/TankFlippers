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

            float EyeDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            // A jump that holds over two samples in the same direction. A one-pixel sliver (the side of a road dash,
            // a kerb edge, a far-away twig) flips on and off as the camera moves; it never holds over two samples,
            // so it draws no line and can't flicker.
            float Held(float j1, float j2) { return j1 * j2 > 0 ? min(abs(j1), abs(j2)) : 0; }

            float DepthJump(float d0, float2 uv, float2 o)
            {
                float d1 = EyeDepth(uv + o), d2 = EyeDepth(uv + o * 2.0);
                float thr = _DepthSens * min(d0, min(d1, d2)) + 0.015;
                return smoothstep(thr, thr * 1.6, Held(d1 - d0, d2 - d0));
            }

            float NormalJump(float3 n0, float2 uv, float2 o)
            {
                float a = 1.0 - dot(n0, SampleSceneNormals(uv + o));
                float b = 1.0 - dot(n0, SampleSceneNormals(uv + o * 2.0));
                return smoothstep(_NormalSens, _NormalSens * 1.5, min(a, b));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float scale = max(_TF_OutlineScale, 0.5);
                float2 px = _ScreenSize.zw * _OutlineThickness * scale;
                float2 ox = float2(px.x, 0), oy = float2(0, px.y);

                float d0 = EyeDepth(uv);
                float depthEdge = max(max(DepthJump(d0, uv, ox), DepthJump(d0, uv, -ox)), max(DepthJump(d0, uv, oy), DepthJump(d0, uv, -oy)));

                float3 n0 = SampleSceneNormals(uv);
                float normalEdge = max(max(NormalJump(n0, uv, ox), NormalJump(n0, uv, -ox)), max(NormalJump(n0, uv, oy), NormalJump(n0, uv, -oy)));

                // creases fade out sooner than silhouettes: far-away detail is where the shimmer lives
                float depthFade = 1.0 - smoothstep(_MaxDist * 0.6, _MaxDist, d0);
                float normalFade = 1.0 - smoothstep(_MaxDist * 0.35, _MaxDist * 0.7, d0);
                float edge = max(depthEdge * depthFade, normalEdge * normalFade) * (1.0 - _TF_OutlineOff);
                half3 lineCol = col.rgb * _OutlineColor.rgb;
                col.rgb = lerp(col.rgb, lineCol, edge * _OutlineColor.a);
                return col;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
