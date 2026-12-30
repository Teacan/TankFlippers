// Rain round the camera: one mesh of streaks that wraps round it, so it needs no particles. It stops at every roof.
Shader "TF/Rain"
{
    Properties
    {
        _Color ("Colour", Color) = (0.86, 0.92, 1, 0.5)
        _Box ("Size of the box, its height, speed, width of a streak", Vector) = (14, 9, 12, 0.011)
        _Amount ("Amount", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+40" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Rain"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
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
                float4 _Box;
                half _Amount;
            CBUFFER_END
            struct A { float4 seed : POSITION; float2 uv : TEXCOORD0; }; // seed = where in the box (0..1), uv = corner of the streak
            struct V { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; half fade : TEXCOORD2; };
            V vert(A v)
            {
                V o;
                float3 size = float3(_Box.x, _Box.y, _Box.x), cam = _WorldSpaceCameraPos;
                float3 p = v.seed.xyz * size;
                p.y -= _Time.y * _Box.z * (0.85 + 0.3 * frac(v.seed.x * 37.0));
                p = cam + (frac((p - cam) / size + 0.5) - 0.5) * size; // (wraps round the camera: the rain stands still when you walk)
                float3 fall = normalize(float3(0.09, -1, 0.05)), side = normalize(cross(fall, p - cam));
                float len = _Box.z * 0.045;
                float3 ws = p + fall * (v.uv.y * len) + side * ((v.uv.x - 0.5) * _Box.w);
                o.ws = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                float d = length((p - cam).xz) / (size.x * 0.5);
                o.fade = saturate((1.0 - d) * 4.0) * smoothstep(0.35, 1.2, length(p - cam)) * step(frac(v.seed.z * 91.0), _Amount);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half a = _Color.a * i.fade * smoothstep(0.0, 0.5, i.uv.y) * TF_Outside(i.ws, 0);
                clip(a - 0.004);
                return half4(_Color.rgb * lerp(0.35, 1.0, _TF_OutTint.g) + TF_Lamps(i.ws, float3(0, 1, 0), 1) * 0.5, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
