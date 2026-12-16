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

            float EyeDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float scale = max(_TF_OutlineScale, 0.5);
                float2 px = _ScreenSize.zw * _OutlineThickness * scale;

                float d0 = EyeDepth(uv);
                float d1 = EyeDepth(uv + float2(px.x, 0));
                float d2 = EyeDepth(uv - float2(px.x, 0));
                float d3 = EyeDepth(uv + float2(0, px.y));
                float d4 = EyeDepth(uv - float2(0, px.y));
                float dmin = min(min(min(d1, d2), min(d3, d4)), d0);

                // only draw the line on the near side of a depth discontinuity
                float dd = max(max(abs(d1 - d0), abs(d2 - d0)), max(abs(d3 - d0), abs(d4 - d0)));
                float depthEdge = step(_DepthSens * dmin + 0.015, dd);

                float3 n0 = SampleSceneNormals(uv);
                float3 n1 = SampleSceneNormals(uv + float2(px.x, 0));
                float3 n2 = SampleSceneNormals(uv + float2(0, px.y));
                float3 n3 = SampleSceneNormals(uv - float2(px.x, 0));
                float3 n4 = SampleSceneNormals(uv - float2(0, px.y));
                float nd = 0;
                nd = max(nd, 1.0 - dot(n0, n1));
                nd = max(nd, 1.0 - dot(n0, n2));
                nd = max(nd, 1.0 - dot(n0, n3));
                nd = max(nd, 1.0 - dot(n0, n4));
                float normalEdge = step(_NormalSens, nd);

                float edge = max(depthEdge, normalEdge);
                // fade with distance & skip sky
                float fade = 1.0 - smoothstep(_MaxDist * 0.6, _MaxDist, dmin);
                edge *= fade;
                half3 lineCol = col.rgb * _OutlineColor.rgb;
                col.rgb = lerp(col.rgb, lineCol, edge * _OutlineColor.a);
                return col;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
