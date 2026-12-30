#ifndef TF_TOON_COMMON
#define TF_TOON_COMMON

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "TF_Outdoor.hlsl"

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE3D(_DirtVol); SAMPLER(sampler_DirtVol);

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _ShadeColor;
    half _RampThreshold;
    half _RampSmooth;
    half4 _RimColor;
    half _RimPower;
    half4 _SpecColor2;
    half _SpecSize;
    half4 _EmissionColor;
    half _GlowStrength;
    half4 _DirtColor;
    half4 _DirtColor2;
    half _DirtAmount;
    half _DirtScale;
    float4 _DirtMin;
    float4 _DirtSize;
    half _DirtEnabled;
    half _SwimAmp;
    half _SwimFreq;
    half _SwimSpeed;
    float _SwimPhase;
    half _SwimBend;
    half _SwimHead;
    half _SwimTail;
    half _FlapAmp;
    float _WaterHeight;
    half _CausticStrength;
    half _ViewModel;
    half _Highlight;
    half4 _DirtReveal;
    half _Wet;
    half _Pale;
    half _Cull;
    float _ZBack;
    float _Sway;
    float _SwayFreq;
    float _FloorY;
    float4 _Scroll;
    half _LightMax;
    half _Slice;
    half _Gloss;
    float _TileK;
    float4 _GlassX;
    float4 _GlassZ;
CBUFFER_END

float3 _TF_AmbientSky;
float3 _TF_AmbientGround;

// --- Deformation -------------------------------------------------------------
// (alpha = the vertex colour's: with _Sway set it says how loose this point is, 1 = rooted, 0 = the tip of a leaf)
float3 TF_Deform(float3 posOS, float alpha)
{
    if (_Sway > 0.0)
    {
        float w = (1.0 - alpha) * _Sway, p = (posOS.x + posOS.z * 0.7) * _SwayFreq;
        posOS.x += (sin(_Time.y * 1.15 + p) + 0.4 * sin(_Time.y * 2.3 + p * 2.7 + posOS.y * _SwayFreq)) * w;
        posOS.z += cos(_Time.y * 0.9 + p * 1.6) * w * 0.6;
    }
    // falling water ends at the water line, falling sand at the bottom
    posOS.y = max(posOS.y, _FloorY);
    float denom = max(0.0001, _SwimHead - _SwimTail);
    float t = saturate((_SwimHead - posOS.z) / denom);
    // how far each part of a fish swings while it swims (measured on real ones): the head a little, the shoulders least, the tail most
    float w = 0.2 - 0.825 * t + 1.625 * t * t;
    // (whoever changes the speed of a beat has to add up the phase himself and leave the speed at 0: time x speed jumps)
    float ph = _Time.y * _SwimSpeed + _SwimPhase;
    posOS.x += sin(ph + posOS.z * _SwimFreq) * _SwimAmp * w + _SwimBend * (t - 0.4) * (t - 0.4);
    // flap (rays / pectoral wings): bend tips up/down with distance from centre line
    posOS.y += sin(ph * 0.5 + posOS.z * 2.0) * _FlapAmp * posOS.x * posOS.x * 4.0;
    return posOS;
}

float4 TF_ViewModelClip(float4 cs)
{
    // Mats.Behind: a hair further away than it is, the same share at any distance and any viewing angle (a hardware depth
    // bias grows with the slope and the size of the triangle: the lawn came through the shop floor)
    #if UNITY_REVERSED_Z
        cs.z *= 1.0 - _ZBack;
    #else
        cs.z += (cs.w - cs.z) * _ZBack;
    #endif
    if (_ViewModel > 0.5)
    {
    #if UNITY_REVERSED_Z
        cs.z = lerp(cs.z, cs.w, 0.92);
    #else
        cs.z = lerp(cs.z, -cs.w, 0.92);
    #endif
    }
    return cs;
}

// --- Noise -------------------------------------------------------------------
float TF_Hash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float TF_Noise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(TF_Hash(i + float3(0,0,0)), TF_Hash(i + float3(1,0,0)), f.x),
                     lerp(TF_Hash(i + float3(0,1,0)), TF_Hash(i + float3(1,1,0)), f.x), f.y),
                lerp(lerp(TF_Hash(i + float3(0,0,1)), TF_Hash(i + float3(1,0,1)), f.x),
                     lerp(TF_Hash(i + float3(0,1,1)), TF_Hash(i + float3(1,1,1)), f.x), f.y), f.z);
}

float TF_Fbm(float3 p);

// --- The shop van (_DirtEnabled 3): mud from the sills up, dust over everything; in the car wash _DirtMin is the plane of the brushes
// (xyz = the way they go, w = how far they are) and _DirtSize.x what they are doing: 1 = leaving foam behind, 2 = rinsing it off
half3 TF_Mud(half3 albedo, float3 p, float3 pw)
{
    half amt = _DirtAmount;
    float n = TF_Fbm(p * 2.6), n2 = TF_Noise(p * 11.0 + 3.0);
    half low = saturate(1.3 - p.y * 0.62), rear = smoothstep(-2.0, -2.3, p.z) * smoothstep(-2.6, -2.4, p.z);
    half3 dust = half3(0.42, 0.33, 0.24), mud = lerp(_DirtColor2.rgb, _DirtColor.rgb, n2);
    half cover = smoothstep(n - 0.05, n + 0.05, amt * (0.28 + 1.05 * low + 0.35 * rear) - 0.03);
    half3 c = lerp(albedo, dust, saturate(amt * (0.22 + 0.25 * low + 0.45 * rear)));
    c = lerp(c, mud, cover * 0.92);
    if (_DirtSize.x > 0.5)
    {
        float d = dot(pw, _DirtMin.xyz) - _DirtMin.w + (n - 0.5) * 0.35;
        half behind = smoothstep(-0.12, 0.12, _DirtSize.x < 1.5 ? d : -d);
        half3 foam = lerp(half3(0.72, 0.88, 0.97), half3(1, 1, 1), smoothstep(0.35, 0.65, TF_Noise(p * 7.0)));
        half suds = smoothstep(n - 0.2, n + 0.1, 0.62);
        half3 soaped = lerp(c, foam, suds);
        c = _DirtSize.x < 1.5 ? lerp(c, soaped, behind) : lerp(soaped, albedo, behind);
    }
    return c;
}

float TF_Fbm(float3 p)
{
    float v = 0.0;
    float a = 0.5;
    for (int k = 0; k < 4; k++)
    {
        v += a * TF_Noise(p);
        p = p * 2.03 + 17.1;
        a *= 0.5;
    }
    return v;
}

float2 TF_Hash2(float2 p)
{
    p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
    return frac(sin(p) * 43758.5453);
}

// Animated voronoi edge pattern for cartoon caustics
float TF_Caustic(float2 p, float t)
{
    float2 ip = floor(p);
    float2 fp = frac(p);
    float d1 = 8.0, d2 = 8.0;
    for (int y = -1; y <= 1; y++)
    for (int x = -1; x <= 1; x++)
    {
        float2 g = float2(x, y);
        float2 o = TF_Hash2(ip + g);
        o = 0.5 + 0.45 * sin(t + 6.2831 * o);
        float2 r = g + o - fp;
        float d = dot(r, r);
        if (d < d1) { d2 = d1; d1 = d; }
        else if (d < d2) { d2 = d; }
    }
    float e = sqrt(d2) - sqrt(d1);
    return 1.0 - smoothstep(0.02, 0.12, e);
}

#endif

// (also used by TF_Natural.shader)
