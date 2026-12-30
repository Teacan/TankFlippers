// The glow round every street lamp when it is dark: one mesh for the whole town, a quad per lamp that turns to the camera.
Shader "TF/Halo"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.72, 0.36, 1)
        _Size ("Radius of the glow", Float) = 0.85
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+30" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Halo"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TF_Outdoor.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Size;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half k : TEXCOORD1; };
            V vert(A v)
            {
                V o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz), to = _WorldSpaceCameraPos - ws;
                float d = length(to);
                to /= max(d, 0.01);
                float3 side = normalize(cross(float3(0, 1, 0), to)), up = cross(to, side);
                float r = _Size * (1.0 + 0.6 * _TF_Day.z) + d * 0.004; // (far away it stays a spark; rain and fog spread it)
                ws += to * 0.35 + (side * (v.uv.x - 0.5) + up * (v.uv.y - 0.5)) * 2.0 * r;
                o.positionCS = _TF_Day.y * _TF_Day.x < 0.02 ? float4(0, 0, -5, 1) : TransformWorldToHClip(ws);
                o.uv = v.uv * 2.0 - 1.0;
                o.k = _TF_Day.y * _TF_Day.x * (1.0 - 0.75 * TF_FogK(ws, 1));
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half m = saturate(1.0 - length(i.uv));
                return half4(_Color.rgb * (i.k * (m * m * 0.32 + pow(m, 7.0) * 0.8)), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
