Shader "TF/Natural"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _ShadeColor ("Shade Color", Color) = (0.52,0.56,0.78,1)
        _RampThreshold ("Ramp Threshold", Range(0,1)) = 0.48
        _RampSmooth ("Ramp Smooth", Range(0.001,0.5)) = 0.035
        _RimColor ("Rim Color", Color) = (1,1,1,0.28)
        _RimPower ("Rim Power", Range(0.5,8)) = 3.5
        _SpecColor2 ("Spec Color", Color) = (1,1,1,0.25)
        _SpecSize ("Spec Size", Range(0,1)) = 0.06
        _EmissionColor ("Emission", Color) = (0,0,0,0)
        _GlowStrength ("Vertex Glow Strength", Float) = 2.5
        _DirtVol ("Dirt Volume", 3D) = "black" {}
        _DirtColor ("Dirt Color", Color) = (0.36,0.45,0.12,1)
        _DirtColor2 ("Dirt Color 2", Color) = (0.2,0.24,0.07,1)
        _DirtAmount ("Dirt Amount (uniform)", Range(0,1)) = 0
        _DirtScale ("Dirt Noise Scale", Float) = 9
        _DirtMin ("Dirt Min (OS)", Vector) = (0,0,0,0)
        _DirtSize ("Dirt Size (OS)", Vector) = (1,1,1,0)
        _DirtEnabled ("Dirt Enabled", Float) = 0
        _SwimAmp ("Swim Amp", Float) = 0
        _SwimFreq ("Swim Freq", Float) = 6
        _SwimSpeed ("Swim Speed", Float) = 8
        _SwimPhase ("Swim Phase", Float) = 0
        _SwimBend ("Swim Bend", Float) = 0
        _SwimHead ("Swim Head Z", Float) = 0.5
        _SwimTail ("Swim Tail Z", Float) = -0.5
        _FlapAmp ("Flap Amp", Float) = 0
        _WaterHeight ("Water Height", Float) = -9999
        _CausticStrength ("Caustic Strength", Float) = 0
        _ViewModel ("ViewModel", Float) = 0
        _Highlight ("Highlight", Float) = 0
        _DirtReveal ("Dirt Reveal (x = outline remaining dirt)", Vector) = (0,0,0,0)
        _Wet ("Wet", Float) = 0
        _Pale ("Pale (sick)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _ZBack ("Depth push-back, share of the distance (loses against anything in the same plane)", Float) = 0
        _Sway ("Plant sway (metres at the tips; vertex alpha 0 = tip)", Float) = 0
        _SwayFreq ("Plant sway frequency", Float) = 9
        _FloorY ("Falling water ends here (OS)", Float) = -9999
        _Scroll ("Texture scroll per second", Vector) = (0,0,0,0)
        _LightMax ("Most light it can take (0 = no limit)", Float) = 1.3
        _Slice ("One texture for the whole mesh (0 = the mesh says it in uv.x)", Float) = 0
        _Gloss ("Shine", Range(0,2)) = 1
        _TileK ("Repeats per metre of the solids", Float) = 5
        _GlassX ("Side panes in object space (dot(xyz, p) + w = -1..1 inside)", Vector) = (0,0,0,0)
        _GlassZ ("Front and back pane", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite On
            AlphaToMask On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog

            #include "TF_Natural.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half4 color : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                half fogFactor : TEXCOORD5;
                nointerpolation float slice : TEXCOORD6;
                float3 normalOS : TEXCOORD7;
                float2 glass : TEXCOORD8;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 pos = TF_Deform(v.positionOS.xyz, v.color.a);
                o.positionOS = v.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(pos); o.glass = TF_NatGlass(pos);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TF_ViewModelClip(TransformWorldToHClip(o.positionWS));
                TF_NatUV(v.uv, o.uv, o.slice);
                o.normalOS = v.normalOS;
                o.color = v.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // soft daylight instead of toon bands: `wrap` lets it reach round leaves, `back` shines through them
            half3 NatLight(float3 N, float3 V, Light light, half3 albedo, half leaf, half gloss, bool isMain)
            {
                half ndl = dot(N, light.direction), wrap = lerp(0.18, 0.55, leaf);
                half d = saturate((ndl + wrap) / (1.0 + wrap)); d *= lerp(d, 1.0, 0.45);
                half back = leaf * saturate(-ndl * 0.6 + 0.4) * 0.35;
                half sh = light.shadowAttenuation, at = isMain ? 1.0 : saturate(light.distanceAttenuation);
                half3 lit = albedo * (lerp(0.2, 1.0, d * sh) + back * sh * half3(0.9, 1.05, 0.45)) * at;
                float3 H = SafeNormalize(light.direction + V); half nh = saturate(dot(N, H));
                lit += (pow(nh, 38.0) * 0.22 + pow(nh, 9.0) * 0.05) * gloss * saturate(ndl * 4.0) * sh * at;
                return lit * light.color;
            }

            half4 frag(Varyings i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                if (i.slice < 15.5 && !isFront) N = -N; // (leaves and moss keep the normal of the clump they belong to)
                NatSurf sf = TF_NatSample(i.uv, i.slice, i.positionOS, normalize(i.normalOS), N, i.positionWS);
                clip(sf.alpha - 0.02); if (sf.leaf > 0.5) clip(1.0 - max(abs(i.glass.x), abs(i.glass.y))); N = sf.n;
                half3 albedo = sf.albedo * _BaseColor.rgb * i.color.rgb * 2.0;

                // sickness: desaturate + pale
                half lum = dot(albedo, half3(0.3, 0.59, 0.11));
                albedo = lerp(albedo, lerp(half3(lum, lum, lum), half3(0.85, 0.9, 0.75), 0.4), _Pale * 0.75);

                // --- dirt --------------------------------------------------------
                half dirtVal = _DirtAmount;
                half dirtRing = 0;
                float3 dirtAt = i.positionOS;
                if (_DirtEnabled > 0.5)
                {
                    if (_DirtEnabled > 1.5) { float2 at = i.uv; dirtAt = float3(at.x, i.positionOS.y * 0.25, at.y); } // gravel: the middle of this stone
                    float3 uvw = (dirtAt - _DirtMin.xyz) / max(_DirtSize.xyz, 0.0001);
                    dirtVal = max(dirtVal, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, saturate(uvw)).r);
                    // near-done outline: a soft ring just outside whatever dirt is left
                    if (_DirtReveal.x > 0.001)
                    {
                        float3 o = 0.013 / max(_DirtSize.xyz, 0.0001);
                        half nb = 0;
                        nb = max(nb, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, saturate(uvw + float3(o.x, 0, 0))).r);
                        nb = max(nb, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, saturate(uvw - float3(o.x, 0, 0))).r);
                        nb = max(nb, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, saturate(uvw + float3(0, o.y, 0))).r);
                        nb = max(nb, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, saturate(uvw - float3(0, o.y, 0))).r);
                        nb = max(nb, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, saturate(uvw + float3(0, 0, o.z))).r);
                        nb = max(nb, SAMPLE_TEXTURE3D(_DirtVol, sampler_DirtVol, saturate(uvw - float3(0, 0, o.z))).r);
                        half here = smoothstep(0.012, 0.05, dirtVal);
                        dirtRing = saturate(smoothstep(0.012, 0.05, nb) - here) * _DirtReveal.x;
                    }
                }
                if (dirtVal > 0.001)
                {
                    float n = TF_Fbm(dirtAt * _DirtScale);
                    float n2 = TF_Noise(dirtAt * _DirtScale * 3.1 + 5.0);
                    half cover = smoothstep(n - 0.12, n + 0.12, dirtVal * 1.18 - 0.05);
                    // every bit of dirt that counts is visible: low amounts read as a thin film instead of vanishing
                    cover = max(cover, smoothstep(0.012, 0.06, dirtVal) * (0.4 + 0.2 * n2));
                    half3 dcol = lerp(_DirtColor2.rgb, _DirtColor.rgb, n2);
                    // heavy dirt gets crusty darker spots
                    dcol = lerp(dcol, _DirtColor2.rgb * 0.6, smoothstep(0.75, 0.95, dirtVal) * step(0.55, n2));
                    dcol *= 0.5 + 0.5 * sf.h + 0.6 * dot(albedo, half3(0.3, 0.59, 0.11)); // (a slimy stone is still a stone)
                    albedo = lerp(albedo, dcol, cover * 0.92);
                }

                // wet darkening
                albedo *= lerp(1.0, 0.75, saturate(_Wet));

                // --- lighting ----------------------------------------------------
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half outside = TF_Outside(i.positionWS, N);
                half3 wet = TF_Wet(albedo, i.positionWS, N, V, outside);
                TF_SunHere(mainLight.direction, mainLight.color, mainLight.shadowAttenuation, outside);
                half gloss = _Gloss * lerp(0.35 + 0.8 * sf.h, 0.5, sf.leaf);
                half3 col = NatLight(N, V, mainLight, albedo, sf.leaf, gloss, true);

                half3 amb = TF_AmbientHere(lerp(_TF_AmbientGround, _TF_AmbientSky, N.y * 0.5 + 0.5), N.y, outside);
                half3 ambient = albedo * amb;

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    float2 ssuv = GetNormalizedScreenSpaceUV(i.positionCS);
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(ssuv);
                    ambient *= ao.indirectAmbientOcclusion;
                    col *= lerp(1.0, ao.directAmbientOcclusion, 0.5);
                #endif
                col += ambient;

                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalWS = N;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    half4 shadowMask = half4(1,1,1,1);
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light al = GetAdditionalLight(lightIndex, i.positionWS, shadowMask);
                        col += NatLight(N, V, al, albedo, sf.leaf, gloss, false);
                    LIGHT_LOOP_END
                }
                #endif

                col += albedo * TF_Lamps(i.positionWS, N, outside) + wet;

                // under a tank's own lamp, the room's sun and the ambient light a pale thing burns out: a soft shoulder keeps its colour
                if (_LightMax > 0.01)
                {
                    half3 lk = col / max(albedo, 0.004);
                    half m = max(max(lk.r, lk.g), lk.b), q = m / _LightMax; q *= q; q *= q;
                    col /= pow(1.0 + q, 0.25);
                }

                half fres = pow(1.0 - saturate(dot(N, V)), _RimPower);

                // caustics (objects under water inside tanks)
                if (_CausticStrength > 0.001 && i.positionWS.y < _WaterHeight)
                {
                    // (light that the waves bundle: it brightens what is there instead of painting lines on it)
                    float c = TF_Caustic(i.positionWS.xz * 7.0 + i.positionWS.y * 2.0, _Time.y * 1.1);
                    float c2 = TF_Caustic(i.positionWS.xz * 4.3 - i.positionWS.y, _Time.y * 0.8 + 3.0);
                    half up = saturate(N.y * 0.7 + 0.4);
                    col += albedo * (c * 0.8 + c2 * 0.7) * _CausticStrength * up * mainLight.color * 1.5;
                }

                // emission
                col += _EmissionColor.rgb;

                // interact highlight
                if (_Highlight > 0.001)
                {
                    half pulse = 0.55 + 0.45 * sin(_Time.y * 7.0);
                    col += _Highlight * (0.12 + 0.12 * pulse) * half3(1.0, 0.85, 0.35);
                    col += _Highlight * smoothstep(0.35, 0.6, fres) * half3(1.0, 0.8, 0.3) * 0.8;
                }

                // remaining-dirt outline (pulses gently, ignores lighting so it reads in dark corners too)
                if (dirtRing > 0.001)
                {
                    half pulse = 0.7 + 0.3 * sin(_Time.y * 4.0);
                    col = lerp(col, half3(1.0, 0.93, 0.5), dirtRing * 0.75 * pulse);
                }

                col = TF_Fogged(col, i.positionWS, outside);
                return half4(col, sf.alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "TF_Natural.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct VOut { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float slice : TEXCOORD1; };

            VOut vertShadow(A v)
            {
                VOut o;
                TF_NatUV(v.uv, o.uv, o.slice);
                float3 pos = TF_Deform(v.positionOS.xyz, v.color.a);
                float3 positionWS = TransformObjectToWorld(pos);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                return o;
            }

            half4 fragShadow(VOut i) : SV_Target { TF_NatClip(i.uv, i.slice); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #include "TF_Natural.hlsl"

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct VOut { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float slice : TEXCOORD1; float2 glass : TEXCOORD2; };

            VOut vertDepth(A v)
            {
                VOut o;
                TF_NatUV(v.uv, o.uv, o.slice);
                float3 pos = TF_Deform(v.positionOS.xyz, v.color.a);
                o.positionCS = TF_ViewModelClip(TransformObjectToHClip(pos)); o.glass = TF_NatGlass(pos);
                return o;
            }
            half4 fragDepth(VOut i) : SV_Target { TF_NatClip(i.uv, i.slice); TF_NatPane(i.glass, i.slice); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "TF_Natural.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct VOut { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; nointerpolation float slice : TEXCOORD2; float2 glass : TEXCOORD3; };

            VOut vertDN(A v)
            {
                VOut o;
                TF_NatUV(v.uv, o.uv, o.slice);
                float3 pos = TF_Deform(v.positionOS.xyz, v.color.a);
                o.positionCS = TF_ViewModelClip(TransformObjectToHClip(pos)); o.glass = TF_NatGlass(pos);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 fragDN(VOut i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                TF_NatClip(i.uv, i.slice); TF_NatPane(i.glass, i.slice);
                float3 n = normalize(i.normalWS);
                if (i.slice < 15.5 && !isFront) n = -n;
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    float2 rem = saturate(oct * 0.5 + 0.5);
                    return half4(PackFloat2To888(rem), 1.0);
                #else
                    return half4(n, 1.0); // (alpha 1 = no ink: TF_Outline)
                #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
