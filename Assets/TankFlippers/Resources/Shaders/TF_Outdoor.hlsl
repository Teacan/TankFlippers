#ifndef TF_OUTDOOR
#define TF_OUTDOOR

// Day, night and weather for everything that is not in a room (Game/Sky/DayTime.cs sets all of this).
// No clock (title screen, night jobs, tests): _TF_Day.x is 0 and every function hands back what it was given.
Texture2D<float2> _TF_Rooms;                     // over each spot of the ground: floor and ceiling of the room there
float4 _TF_RoomsRect;                            // world x and z of the map's corner, texels per metre, texels per side
float4 _TF_Day;                                  // 1 = a clock runs, how dark it is, rain, how much the lamps light a room
float4 _TF_OutSun;                               // outside: sun or moon against the room's sun; a = overcast (no hard shadows)
float4 _TF_OutSky, _TF_OutGround, _TF_OutTint;   // outside: ambient light; tint = how bright a day is against noon
float4 _TF_FogCol, _TF_Horizon;                  // fog: colour, a = density; what wet ground mirrors
float4 _TF_LampAt[12], _TF_LampCol[12], _TF_LampDir[12]; // at + reach, colour, way it shines + width of the cone
float _TF_LampN, _TF_CamOut;

// 1 = under the open sky, 0 = in a room
half TF_Outside(float3 ws, float3 n)
{
    if (_TF_Day.x < 0.5) return 0;
    float3 p = ws + n * 0.14; // (the outer face of a wall looks at the street, the inner one at the room)
    int2 t = int2(floor((p.xz - _TF_RoomsRect.xy) * _TF_RoomsRect.z));
    if (any(t < 0) || any(t >= (int)_TF_RoomsRect.w)) return 1;
    float2 r = _TF_Rooms.Load(int3(t, 0));
    return p.y > r.x && p.y < r.y ? 0 : 1;
}

// The sun outside, and the ceiling lamp that takes over in a room when it gets dark
void TF_SunHere(inout float3 dir, inout half3 color, inout half shadow, half outside)
{
    if (_TF_Day.x < 0.5) return;
    half lamp = (1.0 - outside) * _TF_Day.w;
    color *= lerp(half3(1, 1, 1), _TF_OutSun.rgb, outside) * lerp(half3(1, 1, 1), half3(0.6, 0.52, 0.41), lamp);
    shadow = lerp(shadow, 1.0, max(outside * _TF_OutSun.a, lamp));
    dir = normalize(lerp(dir, float3(0.1, 0.98, 0.16), lamp));
}

half3 TF_AmbientHere(half3 room, float ny, half outside)
{
    return lerp(room, lerp(_TF_OutGround.rgb, _TF_OutSky.rgb, ny * 0.5 + 0.5), outside);
}

// Street lamps and headlights near the camera
half3 TF_Lamps(float3 ws, float3 n, half outside)
{
    half3 sum = 0;
    if (outside * _TF_LampN < 0.5) return sum;
    for (int i = 0; i < (int)_TF_LampN; i++)
    {
        float3 d = _TF_LampAt[i].xyz - ws;
        float m = length(d), k = saturate(1.0 - m / _TF_LampAt[i].w);
        d /= max(m, 0.01);
        half cone = smoothstep(_TF_LampDir[i].w, _TF_LampDir[i].w + 0.22, dot(-d, _TF_LampDir[i].xyz));
        sum += _TF_LampCol[i].rgb * (k * k * cone * smoothstep(-0.15, 0.55, dot(n, d)));
    }
    return sum;
}

float TF_OutHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float TF_OutNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(TF_OutHash(i), TF_OutHash(i + float2(1, 0)), f.x), lerp(TF_OutHash(i + float2(0, 1)), TF_OutHash(i + float2(1, 1)), f.x), f.y);
}

// Rings where drops land: a drop per cell, each cell in its own time
float TF_Rings(float2 p, float t)
{
    float2 c = floor(p), f = frac(p) - 0.5;
    float h = TF_OutHash(c), k = frac(t + h);
    float2 at = (float2(TF_OutHash(c + 7.3 + floor(t + h)), TF_OutHash(c + 3.1 + floor(t + h))) - 0.5) * 0.5;
    float d = length(f - at), r = k * 0.34;
    return smoothstep(0.045, 0.0, abs(d - r)) * (1.0 - k);
}

// Wet ground: darker, puddles that mirror the sky and the lamps, rings of drops (call it before the light, add the result after)
half3 TF_Wet(inout half3 albedo, float3 ws, float3 n, float3 v, half outside)
{
    half w = _TF_Day.z * outside;
    if (w < 0.01) return 0;
    half up = smoothstep(0.55, 0.9, n.y), hard = 1.0 - saturate((albedo.g - max(albedo.r, albedo.b) * 1.06) * 14.0); // (grass has no puddles)
    albedo *= lerp(1.0, lerp(0.82, 0.62, up * hard), w);
    half pool = smoothstep(0.42, 0.62, TF_OutNoise(ws.xz * 0.42) * 0.7 + TF_OutNoise(ws.xz * 1.7) * 0.3) * up * hard;
    float near = saturate(1.0 - distance(ws, _WorldSpaceCameraPos) / 16.0);
    half ring = near > 0.0 ? (TF_Rings(ws.xz * 3.1, _Time.y * 1.7) + TF_Rings(ws.xz * 4.3 + 5.0, _Time.y * 1.4)) * near * up : 0;
    half fres = 0.05 + 0.6 * pow(1.0 - saturate(dot(n, v)), 4.0);
    half3 sky = _TF_Horizon.rgb * (fres * (0.35 + 0.65 * pool) * up * hard + ring * 0.16);
    // the lamps run down the wet street as long streaks
    half3 streak = 0;
    for (int i = 0; i < (int)_TF_LampN; i++)
    {
        float3 l = _TF_LampAt[i].xyz - ws, r = reflect(-v, n);
        float m = length(l);
        l /= max(m, 0.01);
        r = normalize(float3(r.x, r.y * 0.6, r.z));
        streak += _TF_LampCol[i].rgb * pow(saturate(dot(r, l)), 40.0) * saturate(1.0 - m / (_TF_LampAt[i].w * 2.0)) * step(0.0, l.y);
    }
    return (sky + streak * 0.35 * (0.4 + 0.6 * pool) * up * hard) * w;
}

half TF_FogK(float3 ws, half outside)
{
    float d = distance(ws, _WorldSpaceCameraPos) * _TF_FogCol.a;
    return _TF_FogCol.a <= 0.0 || _TF_Day.x < 0.5 ? 0 : (1.0 - exp(-d * sqrt(d))) * max(outside, _TF_CamOut);
}

half3 TF_Fogged(half3 col, float3 ws, half outside) { return lerp(col, _TF_FogCol.rgb, TF_FogK(ws, outside)); }

// Vertex alpha 0.5 = lit only when it is dark (street lamps, windows, headlights)
half TF_NightGlow(half alpha) { return abs(alpha - 0.502) < 0.02 ? 1 : 0; }

#endif
