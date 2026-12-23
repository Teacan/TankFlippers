#ifndef TF_NATURAL
#define TF_NATURAL
// What aquascapes are made of: stone, wood, soil, moss and leaves with real textures instead of the flat toon look.
// A model needs one mesh and one material for all of it: uv.x = u + 64 * slice says which texture a triangle wears.
//   0        no texture (the vertex colour alone: ordinary decor glued to a piece in the Decor Studio)
//   1..15    solids, laid on from three sides (stone, soil): layer slice - 1 of _NatTex
//   16..31   solids along their uv (wood, bark): layer slice - 16 of _NatTex
//   32..     leaves and moss, cut out: layer slice - 32 of _NatLeaf
// Vertex colour: rgb = tint * shade (0.5 = the texture as it is), alpha = how firmly the point is rooted (1) or sways (0).
#include "TF_ToonCommon.hlsl"

TEXTURE2D_ARRAY(_NatTex); SAMPLER(sampler_NatTex);
TEXTURE2D_ARRAY(_NatNrm); SAMPLER(sampler_NatNrm);
TEXTURE2D_ARRAY(_NatLeaf); SAMPLER(sampler_NatLeaf);

void TF_NatUV(float2 raw, out float2 uv, out float slice)
{
    slice = _Slice > 0.5 ? _Slice : floor(raw.x / 64.0 + 0.001);
    uv = _Slice > 0.5 ? raw : float2(raw.x - slice * 64.0, raw.y);
}

// leaves: a crisp edge at any distance
half TF_LeafAlpha(half a) { return saturate((a - 0.42) / max(fwidth(a), 0.02) + 0.5); }

struct NatSurf { half3 albedo; half h; float3 n; half alpha; half leaf; };

float3 TF_TriWeights(float3 n) { float3 w = abs(n); w = max(w - 0.18, 0.0); w *= w; w *= w; return w / max(w.x + w.y + w.z, 1e-5); }

NatSurf TF_NatSample(float2 uv, float slice, float3 pos, float3 nOS, float3 nWS, float3 posWS)
{
    NatSurf s; s.albedo = 0.5; s.h = 0.5; s.n = nWS; s.alpha = 1; s.leaf = 0;
    if (slice > 31.5)
    {
        half4 c = SAMPLE_TEXTURE2D_ARRAY(_NatLeaf, sampler_NatLeaf, uv, slice - 32.0);
        s.albedo = c.rgb; s.alpha = TF_LeafAlpha(c.a); s.leaf = 1; s.h = 0.5; return s;
    }
    if (slice > 15.5)
    {
        float l = slice - 16.0; half4 c = SAMPLE_TEXTURE2D_ARRAY(_NatTex, sampler_NatTex, uv, l); s.albedo = c.rgb; s.h = c.a;
        half2 t = SAMPLE_TEXTURE2D_ARRAY(_NatNrm, sampler_NatNrm, uv, l).xy * 2.0 - 1.0;
        // a frame from the screen's derivatives (the models carry no tangents)
        float3 dp1 = ddx(posWS), dp2 = ddy(posWS); float2 d1 = ddx(uv), d2 = ddy(uv);
        float3 p2 = cross(dp2, nWS), p1 = cross(nWS, dp1); float3 T = p2 * d1.x + p1 * d2.x, B = p2 * d1.y + p1 * d2.y;
        float inv = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-20)); s.n = normalize(nWS + (T * t.x + B * t.y) * inv); return s;
    }
    if (slice > 0.5)
    {
        float l = slice - 1.0; float3 w = TF_TriWeights(nOS), q = pos * _TileK; half4 c = 0; half3 dn = 0;
        [branch] if (w.x > 0.004) { c += SAMPLE_TEXTURE2D_ARRAY(_NatTex, sampler_NatTex, q.zy, l) * w.x; half2 t = SAMPLE_TEXTURE2D_ARRAY(_NatNrm, sampler_NatNrm, q.zy, l).xy * 2.0 - 1.0; dn += half3(0, t.y, t.x) * w.x; }
        [branch] if (w.y > 0.004) { c += SAMPLE_TEXTURE2D_ARRAY(_NatTex, sampler_NatTex, q.xz, l) * w.y; half2 t = SAMPLE_TEXTURE2D_ARRAY(_NatNrm, sampler_NatNrm, q.xz, l).xy * 2.0 - 1.0; dn += half3(t.x, 0, t.y) * w.y; }
        [branch] if (w.z > 0.004) { c += SAMPLE_TEXTURE2D_ARRAY(_NatTex, sampler_NatTex, q.xy, l) * w.z; half2 t = SAMPLE_TEXTURE2D_ARRAY(_NatNrm, sampler_NatNrm, q.xy, l).xy * 2.0 - 1.0; dn += half3(t.x, t.y, 0) * w.z; }
        s.albedo = c.rgb; s.h = c.a; s.n = normalize(nWS + TransformObjectToWorldDir(dn, false) * (1.0 / max(length(TransformObjectToWorldDir(float3(0, 1, 0), false)), 1e-4)));
    }
    return s;
}

// leaves end at the panes of the tank they stand in (DirtSurface.Glass sets the planes; 0 = no glass near)
float2 TF_NatGlass(float3 pos) { return float2(dot(_GlassX.xyz, pos) + _GlassX.w, dot(_GlassZ.xyz, pos) + _GlassZ.w); }
void TF_NatPane(float2 g, float slice) { if (slice > 31.5) clip(1.0 - max(abs(g.x), abs(g.y))); }

// the depth passes only need the cut-out
void TF_NatClip(float2 uv, float slice) { if (slice > 31.5) clip(SAMPLE_TEXTURE2D_ARRAY(_NatLeaf, sampler_NatLeaf, uv, slice - 32.0).a - 0.42); }
#endif
