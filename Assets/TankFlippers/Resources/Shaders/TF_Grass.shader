// The meadow round the player (Gameplay/Views/Meadow.cs).
// Pass 0: blades and flowers, drawn from a list of places (no instancing keyword, so nothing can strip it). Drawn after the ink, or every
//         blade would get an outline; lit once per plant like the lawn it stands on.
// Pass 1: the map of the lawn from above: height and colour of the ground wherever something grows.
// Pass 2: the map of everything that lies or stands on that ground (paths, houses, water).
Shader "TF/Grass"
{
    Properties
    {
        _BaseMap ("Ground texture", 2D) = "white" {}
        _BaseColor ("Ground colour", Color) = (1,1,1,1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    // x0, z0 of the map, its size in metres, highest height
    float4 _MeadowMap;

    float4 MapPos(float3 ws)
    {
        float2 uv = (ws.xz - _MeadowMap.xy) / _MeadowMap.z;
        float4 cs = float4(uv * 2.0 - 1.0, 0.0, 1.0);
        #if UNITY_UV_STARTS_AT_TOP
            cs.y = -cs.y;
        #endif
        // higher = nearer
        float d = saturate((ws.y - _MeadowMap.w + 160.0) / 200.0);
        #if UNITY_REVERSED_Z
            cs.z = d;
        #else
            cs.z = 1.0 - 2.0 * d;
        #endif
        return cs;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-400" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Plant { float4 place; float4 tint; }; // xyz + turn, colour of the ground + size
            #include "TF_Outdoor.hlsl"
            StructuredBuffer<Plant> _Plants;
            // near / far edge of this layer: fades in behind x..y, out before z..w
            float4 _Fade;
            // who walks through it: xyz + how wide it bends out of the way
            float4 _Walkers[8];
            float3 _TF_AmbientSky;
            float3 _TF_AmbientGround;
            // sun on it at noon / in the shade: the same ramp as the lawn's
            float4 _Shade;
            // how dark a blade is at its foot, how light at the tip (times the lawn's colour)
            float4 _Blade;

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                uint id : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                Plant p = _Plants[v.id];
                float3 at = p.place.xyz;
                float d = distance(at.xz, _WorldSpaceCameraPos.xz);
                float k = p.tint.w * smoothstep(_Fade.x, _Fade.y, d) * (1.0 - smoothstep(_Fade.z, _Fade.w, d));
                float s = sin(p.place.w), c = cos(p.place.w);
                float3 q = v.positionOS * k;
                q = float3(q.x * c + q.z * s, q.y, q.z * c - q.x * s);
                float h = max(q.y, 0.0);
                // wind: long gusts that run over the meadow, and every plant trembles a little by itself
                float gust = sin(_Time.y * 1.1 + at.x * 0.21 + at.z * 0.13) * 0.6 + sin(_Time.y * 2.7 + at.x * 0.9 - at.z * 0.7) * 0.25;
                q.x += (0.22 + gust) * h * h * 0.75;
                q.z += (0.1 + gust * 0.6) * h * h * 0.5;
                // it makes way for whoever walks through
                for (int i = 0; i < 8; i++)
                {
                    float2 away = at.xz + q.xz - _Walkers[i].xz;
                    float r = _Walkers[i].w;
                    float m = length(away);
                    if (r > 0.0 && m < r && abs(at.y - _Walkers[i].y) < 1.2)
                    {
                        float push = 1.0 - m / r;
                        q.xz += away / max(m, 0.03) * push * h * 1.1;
                        q.y *= 1.0 - 0.75 * push;
                    }
                }
                float3 ws = at + q;
                o.positionCS = TransformWorldToHClip(ws);
                float3 ground = p.tint.rgb;
                // alpha 1: the lawn's own colour, darker at the foot, lighter and warmer at the tip
                float tip = saturate(v.color.r * 2.6 - 0.25);
                float3 blade = ground * lerp(float3(0.96, 1.0, 0.98) * _Blade.x, float3(1.14, 1.0, 0.84) * _Blade.y, tip);
                float3 albedo = lerp(v.color.rgb, blade, step(0.5, v.color.a));
                Light sun = GetMainLight(TransformWorldToShadowCoord(at + float3(0, 0.12, 0)));
                float open = _TF_Day.x;
                half3 light = sun.color; half shade = sun.shadowAttenuation; float3 from = sun.direction;
                TF_SunHere(from, light, shade, open);
                float up = from.y * 0.5 + 0.5;
                float band = smoothstep(_Shade.w - 0.035, _Shade.w + 0.035, up) * smoothstep(0.35, 0.65, shade);
                o.color = albedo * (lerp(_Shade.rgb, float3(1, 1, 1), band) * light + TF_AmbientHere(_TF_AmbientSky, 1.0, open) + TF_Lamps(at, float3(0, 1, 0), open));
                o.color = TF_Fogged(o.color, at, open);
                // (a plant that has faded away is no triangle at all)
                if (k < 0.02) o.positionCS = float4(2, 2, 2, 1);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(i.color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "LawnMap"
            Tags { "LightMode"="TFMeadowMap" }
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float4 _BaseMap_ST;
            float4 _BaseColor;
            // 1 = a mown lawn, 0 = wild land
            float _Mown;

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; half4 color : TEXCOORD2; float up : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(v.positionOS);
                o.positionCS = MapPos(o.ws);
                o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.color = v.color;
                o.up = TransformObjectToWorldNormal(v.normalOS).y;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                clip(i.up - 0.55);
                float3 c = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, 3).rgb * _BaseColor.rgb * i.color.rgb;
                // (a trail, rock and snow are part of the land too)
                clip(min(c.g - c.r * 1.12, c.g - c.b * 1.35));
                return float4(i.ws.y, c.r + (_Mown > 0.5 ? 2.0 : 0.0), c.g, c.b);
            }
            ENDHLSL
        }

        Pass
        {
            Name "CoverMap"
            Tags { "LightMode"="TFMeadowMap" }
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            TEXTURE2D(_Lawn);
            // how far above the ground something still counts (water: as deep as it likes)
            float _Above;

            struct Varyings { float4 positionCS : SV_POSITION; float y : TEXCOORD0; };

            Varyings vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(positionOS);
                o.positionCS = MapPos(ws);
                o.y = ws.y;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float g = LOAD_TEXTURE2D(_Lawn, uint2(i.positionCS.xy)).r;
                clip(min(i.y - g + 0.35, _Above - (i.y - g)));
                return 1;
            }
            ENDHLSL
        }
    }
}
