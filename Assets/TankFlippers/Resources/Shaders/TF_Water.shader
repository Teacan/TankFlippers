Shader "TF/Water"
{
    Properties
    {
        _ShallowColor ("Shallow", Color) = (0.45,0.85,0.95,0.18)
        _DeepColor ("Deep", Color) = (0.08,0.42,0.62,0.6)
        _MurkColor ("Murk", Color) = (0.3,0.46,0.3,0.72)
        _Murk ("Murk Amount", Range(0,1)) = 0
        _Density ("Density", Float) = 1.6
        _Sea ("Open sea", Float) = 0
        _FoamColor ("Foam", Color) = (0.92,1,1,0.9)
        _WaveAmp ("Wave Amp", Float) = 0.008
        _WaveFreq ("Wave Freq", Float) = 9
        _Unit ("World metres per tank unit", Float) = 1
        _Highlight ("Highlight", Float) = 0
        _Lit ("LED on", Range(0,1)) = 1
        _LedColor ("LED colour", Color) = (0,0,0,0)
        _Clear ("Clear when clean (tanks)", Range(0,1)) = 0
        _Pool ("A small pool with a shore (vivariums)", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _MurkColor;
                half _Murk;
                half _Density;
                half4 _FoamColor;
                half _WaveAmp;
                half _WaveFreq;
                float _Unit;
                half _Highlight;
                half _Lit;
                half4 _LedColor;
                half _Clear;
                half _Pool;
                half _Sea;
            CBUFFER_END

            #include "TF_Outdoor.hlsl"
            float3 _TF_AmbientSky;
            float _TF_RoomLight; // 1 = room lights on, ~0 = switched off (Boot.SetDim)

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
            };

            float Wave(float2 p, float t)
            {
                return sin(p.x * _WaveFreq + t * 2.1) * 0.5 + sin(p.y * _WaveFreq * 1.3 - t * 1.7) * 0.35 + sin((p.x + p.y) * _WaveFreq * 2.1 + t * 3.3) * 0.15;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                // vertex colour alpha marks surface vertices
                ws.y += Wave(ws.xz, _Time.y) * _WaveAmp * v.color.a;
                o.positionWS = ws;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.color = v.color;
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneRaw = SampleSceneDepth(suv);
                float sceneEye = LinearEyeDepth(sceneRaw, _ZBufferParams);
                float fragEye = i.screenPos.w;
                float thick = max(0.0, sceneEye - fragEye);

                half dens = _Density * (1.0 + _Murk * 3.0);
                half a = 1.0 - exp(-min(thick, _Sea > 0.5 ? 12.0 : 1000.0) * dens);
                half3 col = lerp(_ShallowColor.rgb, _DeepColor.rgb, a);
                half alpha = lerp(_ShallowColor.a, _DeepColor.a, a);
                col = lerp(col, _MurkColor.rgb, _Murk * 0.85);
                alpha = lerp(alpha, _MurkColor.a, _Murk * (0.5 + 0.5 * a));
                // clean tank water is seen through, not looked at: a deep tint instead of a bright haze over what's behind it
                half clr = _Clear * (1.0 - saturate(_Murk * 2.5)) * step(N.y, 0.5);
                col *= 1.0 - 0.82 * clr; alpha *= 1.0 - 0.45 * clr;

                Light ml = GetMainLight();
                half up = saturate(N.y);
                // top surface: cartoon sparkle bands
                if (up > 0.5)
                {
                    float t = _Time.y;
                    float w = Wave(i.positionWS.xz * 1.7, t * 1.3);
                    half band = smoothstep(0.62, 0.7, w * 0.5 + 0.5);
                    col = lerp(col, half3(1,1,1), band * 0.28 * (1.0 - _Murk));
                    // a floor, not a lid: from standing height you look down through the surface into the tank
                    half ct = _Clear * (1.0 - saturate(_Murk * 2.5));
                    col *= 1.0 - 0.3 * ct * (1.0 - band * 0.8);
                    alpha = max(alpha, 0.2 + band * 0.12) * (1.0 - 0.4 * ct * (1.0 - band * 0.5));
                    float2 e = min(i.uv, 1.0 - i.uv);
                    half rimFoam = 1.0 - smoothstep(0.0, _Unit > 1.5 ? 0.012 : 0.035, min(e.x, e.y));
                    col = lerp(col, _FoamColor.rgb, rimFoam * _FoamColor.a);
                    alpha = max(alpha, rimFoam * 0.8);
                    if (_Sea > 0.5)
                    {
                        // the open sea: long lazy swells of light and dark, sparks of sun near by, surf that breathes along the shore
                        float2 q = i.positionWS.xz; float far = length(GetCameraPositionWS().xz - q);
                        float2 bend = float2(sin(q.y * 0.071 + t * 0.21), sin(q.x * 0.083 - t * 0.17)) * 3.1;
                        half swell = sin((q.x + bend.x) * 0.11 + (q.y + bend.y) * 0.19 + t * 0.35) * 0.5 + sin((q.x - bend.y) * 0.27 - (q.y + bend.x) * 0.16 + t * 0.5) * 0.5;
                        float2 r = q * 0.9 + bend; half net = abs(sin(r.x + sin(r.y * 0.8 + t * 0.9)) * 0.5 + sin(r.y * 1.13 + sin(r.x * 0.7 - t * 0.7)) * 0.5);
                        half close = 1.0 - smoothstep(18.0, 90.0, far);
                        half3 sc = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(a * 1.05)) * (1.0 + 0.09 * swell);
                        sc += (1.0 - smoothstep(0.0, 0.075, net)) * 0.16 * close * (0.4 + 0.6 * (1.0 - a));
                        half run = 0.22 + 0.16 * sin(t * 0.7 + q.x * 0.09 + q.y * 0.05) + 0.05 * sin(q.x * 1.7 + q.y * 1.3);
                        half surf = 1.0 - smoothstep(run * 0.45, run, thick); surf *= step(0.0005, thick) * (1.0 - smoothstep(150.0, 320.0, far));
                        col = lerp(sc, _FoamColor.rgb, surf * 0.8); alpha = max(lerp(_ShallowColor.a, _DeepColor.a, a), surf * 0.8);
                    }
                    if (_Pool > 0.5)
                    {
                        // seen from above: teal where it is deep, clear at the edge, a net of light on it and a bright line that breathes along the shore
                        float2 q = i.positionWS.xz * 34.0; float2 bend = float2(sin(q.y * 0.9 + t * 1.1), sin(q.x * 0.8 - t * 0.9)) * 0.7;
                        half net = pow(1.0 - abs(sin(q.x + bend.x) * 0.5 + sin(q.y * 1.1 + bend.y + q.x * 0.35) * 0.5), 7.0);
                        half clean = 1.0 - saturate(_Murk * 1.6);
                        half3 pc = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(a * 1.15)); pc = lerp(pc, _MurkColor.rgb, _Murk * 0.85);
                        half pa = max(lerp(0.12, 0.62, a), _Murk * _MurkColor.a);
                        pc += net * 0.32 * clean; pa = saturate(pa + net * 0.16 * clean);
                        half wob = 0.010 + 0.004 * sin(i.positionWS.x * 41.0 + t * 1.7) * sin(i.positionWS.z * 37.0 - t * 1.3);
                        half shore = 1.0 - smoothstep(wob * 0.55, wob, thick); shore *= step(0.0005, thick);
                        pc = lerp(pc, _FoamColor.rgb, shore * 0.75); pa = max(pa, shore * 0.62);
                        col = lerp(pc, _FoamColor.rgb, rimFoam * _FoamColor.a * 0.8); alpha = max(pa, rimFoam * 0.7);
                    }
                }
                else
                {
                    // meniscus line along top edge of side faces
                    half men = smoothstep(0.965, 0.99, i.uv.y);
                    col = lerp(col, _FoamColor.rgb, men * 0.85);
                    alpha = max(alpha, men * 0.8);
                    alpha *= lerp(1.0, smoothstep(0.018, 0.045, thick), _Pool); // (no water where the bank stands right behind the glass)
                }
                // contact foam with objects
                half contact = (1.0 - _Pool) * (1.0 - _Sea) * (1.0 - smoothstep(0.0, 0.03 * max(1.0, _Unit * 0.5), thick));
                col = lerp(col, _FoamColor.rgb, contact * 0.5 * up);

                half fres = pow(1.0 - saturate(dot(N, V)), 3.0);
                col += fres * 0.15 * (1.0 - 0.6 * clr);
                col *= (0.75 + 0.25 * ml.color) ;
                col += _TF_AmbientSky * 0.05 * (1.0 - 0.8 * clr);
                // hood LED: without it the water looks dim and murky-blue; with it, it glows from the top down
                half vert = up > 0.5 ? 1.0 : saturate(i.uv.y);
                half room = saturate(_TF_RoomLight);
                // dark room + LED: the water itself stays dark and clear so the lit fish and gravel shine through
                half bright = room * lerp(0.6, 1.0, _Lit) + _Lit * (1.0 - room) * 0.3 + 0.04;
                col *= bright;
                col = lerp(col, col * half3(0.78, 0.88, 1.08), 1.0 - _Lit);
                alpha = saturate(alpha * lerp(1.0, 0.6, _Lit * (1.0 - room)) + (1.0 - _Lit) * 0.07 * (1.0 - 0.6 * clr));
                col += _LedColor.rgb * (0.02 + 0.08 * vert * vert) * (0.6 + 0.6 * (1.0 - room));
                if (_Unit > 1.5)
                {
                    // a house-sized tank glows like the open sea: what's further away sinks into blue (lighter towards the
                    // surface), and shafts of light lean through it
                    half far = 1.0 - exp(-thick / _Unit * 1.35);
                    half h = up > 0.5 ? 1.0 : saturate(i.uv.y);
                    half3 sea = lerp(half3(0.012, 0.085, 0.24), half3(0.05, 0.40, 0.68), h * h);
                    float across = dot(i.positionWS.xz, normalize(float2(-N.z, N.x) + 1e-4)) + i.positionWS.y * 0.45;
                    half shaft = saturate(sin(across * 0.62 + _Time.y * 0.12) * 0.6 + sin(across * 1.37 - _Time.y * 0.17) * 0.4 - 0.15);
                    sea += half3(0.10, 0.26, 0.30) * shaft * h * (up > 0.5 ? 0.0 : 1.0);
                    sea = lerp(sea, _MurkColor.rgb * (0.35 + 0.5 * h), _Murk * 0.75) * (0.85 + 0.45 * room);
                    if (up > 0.5) { col = lerp(col, sea, 0.55 * far); alpha = max(alpha, far * 0.6); }
                    else
                    {
                        half rim = smoothstep(0.985, 0.995, i.uv.y);
                        col = lerp(sea, _FoamColor.rgb, rim * 0.7);
                        alpha = max(0.10 + 0.80 * far, rim * 0.8);
                    }
                }
                half outside = TF_Outside(i.positionWS, N);
                col *= lerp(1.0, _TF_OutTint.rgb, outside);
                if (up > 0.5 && outside * _TF_LampN > 0.5)
                {
                    // the lamps on the shore lie on the water as broken streaks
                    float3 rn = normalize(float3(Wave(i.positionWS.xz * 1.9, _Time.y) * 0.07, 1, Wave(i.positionWS.zx * 2.3, _Time.y * 1.2) * 0.07)), r = reflect(-V, rn);
                    for (int li = 0; li < (int)_TF_LampN; li++) col += _TF_LampCol[li].rgb * pow(saturate(dot(r, normalize(_TF_LampAt[li].xyz - i.positionWS))), 60.0) * 0.5;
                }
                col = TF_Fogged(col, i.positionWS, outside);
                col += _Highlight * half3(0.2, 0.18, 0.05);
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
