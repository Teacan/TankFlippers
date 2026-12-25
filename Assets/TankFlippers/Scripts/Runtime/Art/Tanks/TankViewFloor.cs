using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The floor: real stones, and what happens when somebody takes them out.</summary>
    public partial class TankView
    {
        // ------------------------------------------------------------------ the gravel bed: real stones
        System.Func<float, float, float> subHf; // bed height above the glass bottom at local (x, z)

        /// <summary>Height of the gravel's visible surface (local y) at a local point, squashed as it's scooped out.</summary>
        public float BedY(float x, float z)
        {
            if (subHf == null) return baseY;
            var s = spec.size;
            float k = Mathf.Max(0.012f, 1f - GravelOut);
            if (shaped) return glassBottom + subHf(x, z) * k;
            return glassBottom + subHf(Mathf.Clamp(x, -s.x * 0.5f, s.x * 0.5f), Mathf.Clamp(z, -s.z * 0.5f, s.z * 0.5f)) * k;
        }

        /// <summary>The substrate mesh. Every stone is a real little lump with one colour of its own (no texture anywhere): stones
        /// lie two deep over a dark, shadowy bed and press against the panes, so it is gravel all the way down. A stone's UVs
        /// hold the point it lies at, which the shader asks for dirt: a whole stone comes clean at once.
        /// With bent glass it is built for the box round the tank and cut to the outline (BedShape). Deterministic from the
        /// seed; visual only (the collider stays a simple block).</summary>
        Mesh SubstrateMesh(int type, out Mesh growth, out float sway)
        {
            var s = spec.size;
            var core = new Vector2(s.x, s.z);
            var plan = shaped ? new BedShape(outline, s) : null;
            var hf = Viv ? VivSoil(subHf) : subHf;
            var def = FloorArt.Get(type);
            if (def.tile != null) return TerraFloor.Build(type, s.x, s.z, glassBottom, hf, spec.seed, plan, out growth, out sway);
            bool coarse = def.coarse, pond = spec.Pond;
            bool sides = coarse && def.density > 0 && !pond;
            float qf = Mathf.Clamp(Mathf.Min(s.x, s.z) / 0.45f, 0.7f, 2.2f);
            if (plan != null) s = new Vector3(plan.sx, s.y, plan.sz);
            var rng = new System.Random(spec.seed * 31 + 7 + type);
            float R() => (float)rng.NextDouble();
            var cols = def.cols;
            float area = s.x * s.z * (plan != null ? plan.fill : 1f);
            float pr = def.pr, density = def.density;
            // big venue tanks get more (and so finer) stones: a fixed count made 20 cm boulders across a 14 m bed
            int maxN = coarse ? Mathf.RoundToInt(Mathf.Clamp(1700f * Mathf.Sqrt(area / 1.5f), 1700f, 5000f)) : 1100;
            float cell = 1.62f * pr;
            float cnt = area / (cell * cell) * density;
            var ripple = FloorArt.Relief(type, core.x, core.y, spec.seed, qf, out float gs);
            if (cnt > maxN) pr *= Mathf.Sqrt(cnt / maxN);
            cell = 1.62f * pr;
            float inset = sides ? pr * 0.8f : type == FloorArt.Marbles ? FloorArt.MarbleR(area, qf) * 1.3f : 0.002f,
                sink = coarse ? pr * 0.55f : 0f; // the bed itself stays below the stones
            var mb = new MB();
            float bw = s.x - inset * 2f, bd = s.z - inset * 2f;
            int nx = Mathf.Clamp(Mathf.RoundToInt(s.x / gs), 12, ripple != null ? 260 : 80),
                nz = Mathf.Clamp(Mathf.RoundToInt(s.z / gs), 8, ripple != null ? 200 : 60);
            // coarse gravel: only deep shadow between the stones; sand and soil: the fine bed itself, in soft drifts of colour
            Color32 deep = Color32.Lerp(cols[1], new Color32(24, 20, 22, 255), type == 3 ? 0.72f : 0.55f);
            Color32 Bed(float x, float z)
            {
                if (coarse) return deep;
                if (def.nat != null) return FloorArt.NatTint(def, x, z, spec.seed);
                float n = Tex.Fbm(x * 9f + 7f, z * 9f + 3f, spec.seed + 5, 3), m = Tex.Fbm(x * 31f, z * 31f + 9f, spec.seed + 9, 2);
                return Color32.Lerp(Color32.Lerp(cols[1], cols[0], Mathf.Clamp01(n * 1.6f - 0.3f)), cols[2],
                    Mathf.Clamp01(m * 1.4f - 0.5f) * 0.6f);
            }
            int g0 = mb.VertCount;
            if (ripple != null && def.nat != null)
            {
                // raked for real: the pattern is in the ground, the texture stays the sand's own
                float amp = 0.003f * qf;
                mb.Grid(new Vector3(0, glassBottom, 0), new Vector2(bw, bd), nx, nz, deep, (x, z) => hf(x, z) + ripple(x, z), (x, z) =>
                {
                    var c = Bed(x, z);
                    float k = 0.9f + 0.16f * Mathf.Clamp(ripple(x, z) / amp, -1f, 1f);
                    return new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255);
                });
            }
            else if (ripple != null)
            {
                // blown or raked sand: light crests, dark troughs
                float amp = (type == FloorArt.Zen ? 0.0036f : 0.0058f) * qf;
                var crest = Color32.Lerp(cols[2], new Color32(255, 255, 255, 255), type == FloorArt.Zen ? 0.15f : 0f);
                var trough = Color32.Lerp(cols[1], cols[cols.Length - 1], type == FloorArt.Zen ? 0f : 0.6f);
                trough = Color32.Lerp(trough, new Color32(60, 40, 40, 255), type == FloorArt.Zen ? 0.34f : 0.2f);
                mb.Grid(new Vector3(0, glassBottom, 0), new Vector2(bw, bd), nx, nz, deep, (x, z) => hf(x, z) + ripple(x, z),
                    (x, z) => Color32.Lerp(trough, crest, Mathf.Clamp01(0.5f + ripple(x, z) / amp * 0.55f)));
            }
            else mb.Grid(new Vector3(0, glassBottom, 0), new Vector2(bw, bd), nx, nz, deep, (x, z) => hf(x, z) - sink, Bed);
            plan?.Cut(mb, inset, null);
            // the skirt: the side of the bed seen through the glass
            if (plan != null) Skirt(mb, TankShape.Offset(outline, -inset), Mathf.Max(0.012f, s.x / nx), (x, z) => hf(x, z) - sink, Bed,
                coarse);
            else for (int side = 0; side < 4; side++)
            {
                int n = side < 2 ? nx : nz;
                var top = new List<Vector3>();
                var bot = new List<Vector3>();
                var c0 = new List<Color32>();
                var c1 = new List<Color32>();
                for (int i = 0; i <= n; i++)
                {
                    float f = (float)i / n;
                    float x, z;
                    if (side == 0) { x = (f - 0.5f) * bw; z = bd * 0.5f; }
                    else if (side == 1) { x = (0.5f - f) * bw; z = -bd * 0.5f; }
                    else if (side == 2) { x = -bw * 0.5f; z = (f - 0.5f) * bd; }
                    else { x = bw * 0.5f; z = (0.5f - f) * bd; }
                    top.Add(new Vector3(x, glassBottom + hf(x, z) - sink, z));
                    bot.Add(new Vector3(x, glassBottom, z));
                    var c = Bed(x, z);
                    c0.Add(Color32.Lerp(c, new Color32(30, 24, 22, 255), coarse ? 0f : 0.22f));
                    c1.Add(c);
                }
                mb.Strip(bot, top, c0, c1);
            }
            mb.UVFromXZ(g0); // (dirt is looked up by UV)
            // stones on the surface: a jittered grid, each a squashed, lumpy little rock
            if (density > 0)
            {
                int gx = Mathf.Max(1, Mathf.FloorToInt(bw / cell)), gz = Mathf.Max(1, Mathf.FloorToInt(bd / cell));
            for (int j = 0; j < gz; j++)
                for (int i = 0; i < gx; i++)
                {
                    if (density < 1f && rng.NextDouble() > density) continue;
                    float big = coarse && rng.NextDouble() < 0.09 ? 1.45f : 1f; // now and then a proper pebble
                    float r = pr * (0.72f + R() * 0.5f) * big;
                    float el = coarse ? 1f + R() * 0.5f : 1f + R() * 0.6f;
                    var rad = new Vector3(r * el, r * (coarse ? 0.62f + R() * 0.26f : 0.5f), r);
                    float x = -bw * 0.5f + (i + 0.5f + (R() - 0.5f) * 0.85f) * cell;
                    float z = -bd * 0.5f + (j + 0.5f + (R() - 0.5f) * 0.85f) * cell;
                    float lim = Mathf.Min(rad.x + 0.002f, Mathf.Min(s.x, s.z) * 0.45f);
                    if (plan != null)
                    {
                        if (!plan.Keep(ref x, ref z, lim)) continue;
                    }
                    else
                    {
                        x = Mathf.Clamp(x, -s.x * 0.5f + lim, s.x * 0.5f - lim);
                        z = Mathf.Clamp(z, -s.z * 0.5f + lim, s.z * 0.5f - lim);
                    }
                    float y = glassBottom + hf(Mathf.Clamp(x, -bw * 0.5f, bw * 0.5f), Mathf.Clamp(z, -bd * 0.5f, bd * 0.5f))
                        - rad.y * (0.1f + R() * 0.4f);
                    Stone(mb, new Vector3(x, Mathf.Max(y, glassBottom + rad.y), z), rad,
                        new Vector3(R() * 26f - 13f, R() * 360f, R() * 26f - 13f), rng, Vector3.up, cols);
                }
            }
            // and the ones pressed against the glass, right down to its bottom edge: `g` = a point on the pane, `outD` = through it
            void Press(Vector2 g, Vector2 outD, int i)
            {
                float colTop = hf(g.x - outD.x * inset, g.y - outD.y * inset), yaw = Mathf.Atan2(outD.x, outD.y) * Mathf.Rad2Deg;
                float yy = pr * (0.26f + R() * 0.3f) + (i % 2) * pr * 0.4f;
                while (yy < colTop - pr * 0.3f)
                {
                    float r = pr * (0.78f + R() * 0.42f);
                    var rad = new Vector3(r * (1f + R() * 0.35f), r * (0.66f + R() * 0.3f), r);
                    // the axis towards the glass keeps radius r: centre r behind the inner face of the pane
                    var c = new Vector3(g.x - outD.x * (r + 0.0015f), glassBottom + yy, g.y - outD.y * (r + 0.0015f));
                    Stone(mb, c, rad, new Vector3(0, yaw + (R() - 0.5f) * 20f, R() * 30f - 15f), rng, new Vector3(outD.x, 0, outD.y), cols,
                        0.8f);
                    yy += rad.y * 2f * (0.82f + R() * 0.16f);
                }
            }
            if (sides && plan != null)
            {
                float len = BedShape.Length(outline);
                int n = Mathf.Max(8, Mathf.FloorToInt(len / (pr * 1.75f)));
                for (int i = 0; i < n; i++)
                {
                    var g = BedShape.Along(outline, (i + 0.5f + (R() - 0.5f) * 0.5f) / n * len, out var nr);
                    Press(g, nr, i);
                }
            }
            else if (sides)
                for (int side = 0; side < 4; side++)
                {
                    float len = side < 2 ? bw : bd;
                    int n = Mathf.Max(1, Mathf.FloorToInt(len / (pr * 1.75f)));
                    for (int i = 0; i < n; i++)
                    {
                        float along = ((i + 0.5f + (R() - 0.5f) * 0.5f) / n - 0.5f) * (len - pr * 2f);
                        if (side == 0) Press(new Vector2(along, s.z * 0.5f), Vector2.up, i);
                        else if (side == 1) Press(new Vector2(along, -s.z * 0.5f), Vector2.down, i);
                        else if (side == 2) Press(new Vector2(-s.x * 0.5f, along), Vector2.left, i);
                        else Press(new Vector2(s.x * 0.5f, along), Vector2.right, i);
                    }
                }
            growth = null;
            sway = 0;
            if (type > FloorArt.Soil)
            {
                mb.keepFlush = true;
                var bed = new FloorArt.Bed { solid = mb, leaf = new MB { keepFlush = true }, hf = hf, y0 = glassBottom, sx = s.x, sz = s.z,
                    core = core, shape = plan, q = qf, r = new System.Random(spec.seed * 17 + type * 5 + 3) };
                FloorArt.Dress(type, bed, spec.seed);
                sway = bed.swayAmp;
                if (plan != null)
                {
                    plan.Cut(bed.leaf, 0.0015f, null);
                    plan.Fold(bed.leaf);
                }
                if (bed.leaf.VertCount > 0) growth = bed.leaf.ToMesh("growth");
            }
            if (plan != null)
            {
                plan.Cut(mb, 0.0015f, (x, z) => glassBottom + hf(x, z) - sink - 0.002f);
                plan.Fold(mb);
            }
            return mb.ToMesh("substrate");
        }

        /// <summary>The side of the bed behind bent glass, all the way round and down to the bottom.</summary>
        void Skirt(MB mb, List<Vector2> loop, float step, System.Func<float, float, float> top, System.Func<float, float, Color32> col,
            bool coarse)
        {
            List<Vector3> hi = new List<Vector3>(), lo = new List<Vector3>();
            List<Color32> c0 = new List<Color32>(), c1 = new List<Color32>();
            void At(Vector2 p)
            {
                hi.Add(new Vector3(p.x, glassBottom + top(p.x, p.y), p.y));
                lo.Add(new Vector3(p.x, glassBottom, p.y));
                var c = col(p.x, p.y);
                c0.Add(Color32.Lerp(c, new Color32(30, 24, 22, 255), coarse ? 0f : 0.22f));
                c1.Add(c);
            }
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 a = loop[i], b = loop[(i + 1) % loop.Count];
                int m = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / step));
                for (int k = 0; k < m; k++) At(Vector2.Lerp(a, b, k / (float)m));
            }
            At(loop[0]);
            mb.Strip(lo, hi, c0, c1);
        }

        Material BedMat(int type) => FloorArt.Get(type).tile != null ? TerraFloor.Mat(type, spec.size.x, spec.size.z)
            : FloorArt.Get(type).nat != null ? FloorArt.NatMat(type)
            : Mats.Bed;

        GameObject growthObj;

        /// <summary>What grows (or lies loose) on the floor: a second mesh whose tips sway. It wears the floor's dirt.</summary>
        void Growth(Mesh m, float sway)
        {
            if (growthObj != null)
            {
                growthObj.SetActive(false);
                Destroy(growthObj);
                growthObj = null;
                gravel.Also(null);
            }
            if (m == null) return;
            growthObj = Mats.MakeObj("SubstrateGrowth", m, Flora.Leafy(sway, 1f), substrateObj.transform, false);
            growthObj.layer = Layers.Prop;
            gravel.Also(growthObj.GetComponent<Renderer>());
        }

        /// <summary>One stone: top, three lumpy rings of six and a bottom (20 verts), all in one colour, a touch darker
        /// underneath.</summary>
        internal static void Stone(MB mb, Vector3 c, Vector3 rad, Vector3 euler, System.Random rng, Vector3 bias, Color32[] cols,
            float jitterMax = 1f)
        {
            var q = Quaternion.Euler(euler);
            // the first colours are the common ones; each stone is a shade lighter or darker than the next
            float pick = (float)rng.NextDouble();
            pick *= pick * 0.55f + 0.45f;
            Color32 col = cols[Mathf.Min(cols.Length - 1, (int)(pick * cols.Length))];
            float sh = 0.8f + (float)rng.NextDouble() * 0.28f;
            Color32 Shade(float k)
            {
                k *= sh;
                return new Color32((byte)Mathf.Min(255, col.r * k), (byte)Mathf.Min(255, col.g * k), (byte)Mathf.Min(255, col.b * k), 255);
            }
            var top = Shade(1.05f);
            var mid = Shade(0.96f);
            var low = Shade(0.6f);
            var uv = new Vector2(c.x, c.z);
            int start = mb.VertCount;
            void V(float lat, float lon, float j, Color32 k)
            {
                float cl = Mathf.Cos(lat), sl = Mathf.Sin(lat), co = Mathf.Cos(lon), so = Mathf.Sin(lon);
                var lp = new Vector3(rad.x * cl * co, rad.y * sl, rad.z * cl * so) * j;
                var n = new Vector3(cl * co / rad.x, sl / rad.y, cl * so / rad.z).normalized;
                // normals bent towards the bed's own (up, or out through the glass): a stone keeps its soft shading but
                // never turns far enough from its neighbours for the screen-space outline to draw a ring round every one
                mb.Vert(c + q * lp, Vector3.Lerp(q * n, bias, 0.52f).normalized, uv, k);
            }
            float ph = (float)rng.NextDouble() * Mathf.PI, jit = 0.2f * jitterMax;
            V(Mathf.PI * 0.5f, 0, 1f, top);
            for (int ri = 0; ri < 3; ri++)
                for (int k = 0; k < 6; k++)
                    V(ri == 0 ? 0.9f
                        : ri == 1 ? 0.12f
                        : -0.75f, ph + k * Mathf.PI / 3f + ri * 0.4f, 1f - jit * 0.5f + (float)rng.NextDouble() * jit, ri == 0 ? top
                            : ri == 1 ? mid
                            : low);
            V(-Mathf.PI * 0.5f, 0, 1f, low);
            int bottom = start + 19;
            for (int k = 0; k < 6; k++)
            {
                int k1 = (k + 1) % 6;
                mb.Tri(start, start + 1 + k1, start + 1 + k);
                for (int ri = 0; ri < 2; ri++)
                {
                    int a = start + 1 + ri * 6 + k, b = start + 1 + ri * 6 + k1, a2 = start + 1 + (ri + 1) * 6 + k,
                        b2 = start + 1 + (ri + 1) * 6 + k1;
                    mb.Tri(a, b, b2);
                    mb.Tri(a, b2, a2);
                }
                mb.Tri(bottom, start + 13 + k, start + 13 + k1);
            }
        }

        // ------------------------------------------------------------------ gravel swap
        GameObject substrateObj;
        int substrateType;
        float substrateH;
        /// <summary>0 = full gravel bed, 1 = scooped out down to the bare glass.</summary>
        public float GravelOut { get; private set; }

        /// <summary>The three colours of a substrate (bags, dust).</summary>
        public static (Color a, Color b, Color c) SubstrateColors(int sub)
        {
            var d = FloorArt.Get(sub);
            return (d.a, d.b, d.c);
        }

        /// <summary>Server-driven gravel state: the substrate (bit 64 = bare) and how far it's scooped out.</summary>
        public void SetGravel(int sub, float out01)
        {
            int type = sub & 63;
            spec.substrate = sub;
            if (substrateObj == null) return;
            if (type != substrateType)
            {
                substrateType = type;
                var mf = substrateObj.GetComponent<MeshFilter>();
                gravel.label = FloorArt.Get(type).name;
                if (mf != null)
                {
                    var old = mf.sharedMesh;
                    mf.sharedMesh = SubstrateMesh(type, out var growth, out float sway);
                    if (old != null) Destroy(old);
                    substrateObj.GetComponent<MeshRenderer>().sharedMaterial = BedMat(type);
                    Growth(growth, sway);
                    if (Viv && poolBed != null)
                    {
                        poolBed.SetActive(false);
                        Destroy(poolBed);
                        poolBed = null;
                        BuildPoolBed();
                    }
                }
            }
            ApplyGravelOut(out01);
        }

        void ApplyGravelOut(float out01)
        {
            GravelOut = Mathf.Clamp01(out01);
            float k = Mathf.Max(0.012f, 1f - GravelOut);
            // squash the bed towards the glass bottom
            substrateObj.transform.localScale = new Vector3(1, k, 1);
            substrateObj.transform.localPosition = new Vector3(0, glassBottom * (1 - k), 0);
            var r = substrateObj.GetComponent<MeshRenderer>();
            bool vis = GravelOut < 0.97f;
            if (r.enabled != vis) r.enabled = vis;
            if (growthObj != null && growthObj.activeSelf != vis) growthObj.SetActive(vis);
            baseY = glassBottom + substrateH * 0.9f * k;
        }
    }
}
