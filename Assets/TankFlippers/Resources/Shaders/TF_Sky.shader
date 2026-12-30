Shader "TF/Sky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.25,0.55,0.95,1)
        _HorizonColor ("Horizon", Color) = (0.75,0.9,1,1)
        _BottomColor ("Bottom", Color) = (0.35,0.4,0.5,1)
        _SunColor ("Sun", Color) = (1,0.95,0.8,1)
        _SunSize ("Sun Size", Float) = 0.035
        _CloudColor ("Cloud", Color) = (1,1,1,1)
        _CloudAmount ("Cloud Amount", Range(0,1)) = 0.5
        _Stars ("Stars", Range(0,1)) = 0
        _Disc ("Sun or moon there", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor, _HorizonColor, _BottomColor, _SunColor, _CloudColor;
                half _SunSize, _CloudAmount, _Stars, _Disc;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x)
            {
                float3 i = floor(x); float3 f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            V vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 col = d.y > 0 ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(d.y), 0.6)) : lerp(_HorizonColor.rgb, _BottomColor.rgb, pow(saturate(-d.y), 0.5));
                Light l = GetMainLight();
                half sd = dot(d, l.direction);
                // by day the sun with a wide glow, by night a small moon with a few grey seas and a tight halo
                half night = saturate(_Stars), disc = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * lerp(0.8, 0.93, night), sd);
                col += _Disc * _SunColor.rgb * disc * (1.0 - night * 0.22 * smoothstep(0.46, 0.6, Noise(d * 34.0)));
                col += _Disc * _SunColor.rgb * lerp(pow(saturate(sd), 12.0) * 0.25, pow(saturate(sd), 160.0) * 0.2, night);
                if (d.y > 0.0)
                {
                    float2 cp = d.xz / (d.y + 0.25) * 1.6 + _Time.y * 0.01;
                    float n = Noise(float3(cp * 1.5, 1.0)) * 0.6 + Noise(float3(cp * 3.7, 2.0)) * 0.3 + Noise(float3(cp * 8.0, 3.0)) * 0.1;
                    half c = smoothstep(1.0 - _CloudAmount * 0.75, 1.05 - _CloudAmount * 0.75, n) * smoothstep(0.0, 0.15, d.y);
                    col = lerp(col, lerp(_CloudColor.rgb, _HorizonColor.rgb * 1.7 + _CloudColor.rgb * 0.06, night), c * lerp(0.9, 0.75, night)); // (white by day, moonlit wisps by night)
                    float s = step(0.996, Hash(floor(d * 300.0))) * (1.0 - disc);
                    col += s * _Stars * smoothstep(0.1, 0.4, d.y);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
