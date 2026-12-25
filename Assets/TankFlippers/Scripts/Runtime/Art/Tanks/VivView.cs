using UnityEngine;

namespace TF
{
    /// <summary>The ground of a vivarium (docs/VIVARIUMS.md): part of it is land, part of it a pool. Everything follows from the
    /// distance to the shoreline, worked out the same on every peer from the tank's seed.</summary>
    public static class VivShape
    {
        public const int Front = 1, Side = 2, Valley = 3, Island = 4, Count = 5;
        public static readonly string[] Names = { "Dry Land", "Front Shore", "Side Bank", "Brook Valley", "Island" };
        public static readonly string[] Hints = { "No pool: a terrarium.", "Water in front, land behind it",
            "Water on one side, land on the other", "A brook between two banks", "One island, water all the way round" };

        /// <summary>Heights above the glass bottom: the pool's floor, the water line of a full pool, the land.</summary>
        public static void Levels(Vector3 s, out float floor, out float line, out float land)
        {
            floor = Mathf.Clamp(s.y * 0.05f, 0.025f, 0.05f);
            line = floor + Mathf.Clamp(s.y * 0.2f, 0.08f, 0.24f);
            land = line + Mathf.Clamp(s.y * 0.05f, 0.02f, 0.05f);
        }

        /// <summary>Metres to the shoreline at a point of the tank: more than 0 on land, less in the water.</summary>
        public static float Shore(int kind, Vector3 s, int seed, float x, float z)
        {
            float W(float a, float k) => (Tex.Fbm(a * 3.1f + k * 7f, k * 3f + 1.7f, seed + 11, 3) - 0.5f) * 2f;
            switch (kind)
            {
                case Side:
                {
                    float x0 = -s.x * 0.05f + W(z * 1.3f, 1f) * Mathf.Min(0.12f, s.x * 0.12f) + z / s.z * s.x * 0.16f;
                    return (x - x0) * 0.97f;
                }
                case Valley:
                {
                    float k = Mathf.InverseLerp(-s.z * 0.5f, s.z * 0.5f, z),
                        xc = Mathf.Sin(k * 3.4f + seed % 7) * s.x * 0.07f + W(z, 2f) * 0.03f,
                        w = Mathf.Max(0.055f, s.x * Mathf.Lerp(0.1f, 0.25f, k * k * 0.6f + k * 0.4f));
                    return Mathf.Abs(x - xc) - w;
                }
                case Island:
                {
                    float rx = s.x * 0.29f, rz = s.z * 0.3f, a = Mathf.Atan2(z, x),
                        r = Mathf.Sqrt(x * x / (rx * rx) + (z + s.z * 0.05f) * (z + s.z * 0.05f) / (rz * rz));
                    return (1f - r) * Mathf.Min(rx, rz) * 1.1f + W(Mathf.Cos(a) * 0.5f + Mathf.Sin(a) * 0.3f, 3f) * 0.03f;
                }
                default:
                {
                    float e = Mathf.Abs(x) / (s.x * 0.5f),
                        z0 = s.z * 0.02f + W(x, 0f) * Mathf.Min(0.1f, s.z * 0.17f) + e * e * e * s.z * 0.2f;
                    return (z0 - z) * 0.93f;
                }
            }
        }

        /// <summary>A big piece stands as deep as the lowest corner of its foot (`bed` = the ground, `y` = where it would stand on level
        /// ground).</summary>
        public static float Stand(System.Func<float, float, float> bed, PM m, float scale, float x, float z, float yaw, float y)
        {
            var b = BlendArt.Hull(m.ToString());
            var bb = b != null ? b.bounds : PropArt.Get(m).bounds;
            if (PropView.IsPlant(m) || bb.size.y < 0.075f) return y;
            var q = Quaternion.Euler(0, yaw, 0);
            float at = bed(x, z), lo = at;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f, k = i % 2 == 0 ? 0.62f : 0.8f;
                var p = q * (new Vector3(bb.center.x + Mathf.Cos(a) * bb.extents.x * k, 0, bb.center.z + Mathf.Sin(a) * bb.extents.z * k)
                    * scale);
                lo = Mathf.Min(lo, bed(x + p.x, z + p.z));
            }
            return Mathf.Max(lo, at - bb.size.y * scale * 0.35f) - 0.006f;
        }

        public static System.Func<float, float, float> Height(int kind, Vector3 s, int seed)
        {
            Levels(s, out float floor, out float line, out float land);
            float D = line - floor;
            return (x, z) =>
            {
                float d = Shore(kind, s, seed, x, z), n = Tex.Fbm(x * 5f + 3f, z * 5f, seed, 3) - 0.5f;
                if (d <= 0)
                {
                    float t = Mathf.Clamp01(-d / (D * 1.45f));
                    return line - D * (t * t * (3f - 2f * t) * 0.6f + t * 0.4f) + n * 0.02f * Mathf.Clamp01(-d / 0.05f);
                }
                float u = Mathf.Clamp01(d / 0.1f), back = Mathf.InverseLerp(s.z * 0.5f, -s.z * 0.5f, z);
                return line + (land - line) * u * (2f - u) + (n * 0.035f + back * 0.03f) * Mathf.Clamp01(d / 0.12f);
            };
        }
    }

    // The pool of a vivarium: its floor, the pebbles along the shore, the water in it, and what runs into it.
    public partial class TankView
    {
        /// <summary>A terrarium with a pool: the only land tank whose `level` and `murk` mean something.</summary>
        public bool Viv => spec.viv > 0 && Land;
        /// <summary>What kind of water a vivarium's pool holds.</summary>
        public Water PoolWater => spec.brack ? Water.Brackish : Water.Fresh;
        float vivFloor, vivLine;
        GameObject poolBed;
        bool vivMat;
        /// <summary>Litres in a full pool, and a point over its deepest spot (tank space).</summary>
        public float PoolLitres = 1f;
        public Vector3 PoolDeep;
        /// <summary>The working pump (0 = none): its water falls down the rocks.</summary>
        public int pump, pumpWant;
        /// <summary>The pool's water line, tank space (the pool's floor while it is empty).</summary>
        public float PoolTopLocal => PoolTopAt(shownLevel < 0 ? level : shownLevel);
        public float PoolTopAt(float lvl) => glassBottom + vivFloor + (vivLine - vivFloor) * Mathf.Clamp01(lvl);
        /// <summary>The surface things float on and splash into: the pool of a vivarium, else the tank's own water.</summary>
        public float FloatLocal => Viv ? PoolTopLocal : WaterTopLocal;
        /// <summary>How deep the water stands at a point (0 on land and in a dry terrarium).</summary>
        public float Depth(float x, float z) => !Viv || level < 0.03f ? 0f : Mathf.Max(0f, PoolTopLocal - BedY(x, z));

        /// <summary>Where the pool's fish may be: the box; `BedY` says where the bank is.</summary>
        public Bounds PoolBounds
        {
            get
            {
                float lo = glassBottom + vivFloor + 0.012f, hi = Mathf.Max(lo + 0.01f, PoolTopLocal - 0.012f);
                return new Bounds(new Vector3(0, (lo + hi) * 0.5f, backInset * 0.5f),
                    new Vector3(spec.size.x - 0.05f, hi - lo, spec.size.z - 0.05f - backInset));
            }
        }

        System.Func<float, float, float> VivGround()
        {
            var s = spec.size;
            VivShape.Levels(s, out vivFloor, out vivLine, out _);
            var hf = VivShape.Height(spec.viv, s, spec.seed);
            const int N = 28;
            float sum = 0, best = 99f;
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float x = ((i + 0.5f) / N - 0.5f) * s.x, z = ((j + 0.5f) / N - 0.5f) * s.z, h = hf(x, z);
                sum += Mathf.Max(0, vivLine - h);
                float q = h + (Mathf.Abs(x) / s.x + Mathf.Abs(z) / s.z) * 0.03f;
                if (q < best) { best = q; PoolDeep = new Vector3(x, 0, z); }
            }
            PoolLitres = Mathf.Max(1f, sum / (N * N) * s.x * s.z * 1000f);
            return hf;
        }

        /// <summary>What the dry floor is made of stays a little lower where the pool's own floor covers it.</summary>
        System.Func<float, float, float> VivSoil(System.Func<float, float, float> hf) => (x, z) =>
        {
            float h = hf(x, z);
            return h - 0.016f * Mathf.Clamp01((vivLine + 0.004f - h) / 0.012f);
        };

        /// <summary>The collider: hands, tools and decorations feel the bank.</summary>
        void VivCollider(GameObject g)
        {
            var s = spec.size;
            int nx = Mathf.Clamp(Mathf.RoundToInt(s.x / 0.025f), 12, 90), nz = Mathf.Clamp(Mathf.RoundToInt(s.z / 0.025f), 10, 60);
            var v = new Vector3[(nx + 1) * (nz + 1)];
            var t = new int[nx * nz * 6];
            int k = 0;
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
            {
                float x = (i / (float)nx - 0.5f) * (s.x - 0.01f), z = (j / (float)nz - 0.5f) * (s.z - 0.01f);
                v[j * (nx + 1) + i] = new Vector3(x, glassBottom + subHf(x, z), z);
            }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + nx + 1;
                t[k++] = a;
                t[k++] = b;
                t[k++] = b + 1;
                t[k++] = a;
                t[k++] = b + 1;
                t[k++] = a + 1;
            }
            var m = new Mesh { name = "bank" };
            m.vertices = v;
            m.triangles = t;
            m.RecalculateBounds();
            var mc = g.AddComponent<MeshCollider>();
            mc.sharedMesh = m;
            substrateCol = mc;
        }

        /// <summary>Gravel (sand where the sea comes in) under the water and a ragged edge of it up the beach, with pebbles washed
        /// ashore.</summary>
        void BuildPoolBed()
        {
            var s = spec.size;
            int type = spec.brack ? FloorArt.AquaSand : FloorArt.Brook;
            var def = FloorArt.Get(type);
            var hf = subHf;
            float line = vivLine;
            float bw = s.x - 0.003f, bd = s.z - 0.003f;
            int nx = Mathf.Clamp(Mathf.RoundToInt(s.x / 0.012f), 20, 190), nz = Mathf.Clamp(Mathf.RoundToInt(s.z / 0.012f), 16, 120);
            var mb = new MB { keepFlush = true };
            float Edge(float x, float z) => 0.007f + 0.014f * Tex.Fbm(x * 13f + 5f, z * 13f, spec.seed + 21, 3);
            float Y(float x, float z)
            {
                float h = hf(x, z), e = line + Edge(x, z);
                return glassBottom + h + Mathf.Lerp(0.004f, -0.014f, Mathf.InverseLerp(e - 0.004f, e + 0.004f, h));
            }
            var id = new int[(nx + 1) * (nz + 1)];
            for (int i = 0; i < id.Length; i++) id[i] = -1;
            int V(int i, int j)
            {
                int k = j * (nx + 1) + i;
                if (id[k] >= 0) return id[k];
                float x = (i / (float)nx - 0.5f) * bw, z = (j / (float)nz - 0.5f) * bd;
                const float e = 0.006f;
                var n = new Vector3(Y(x - e, z) - Y(x + e, z), 2f * e, Y(x, z - e) - Y(x, z + e)).normalized;
                // (wet stones are darker, and so is the strip the water has just left)
                var c = FloorArt.NatTint(def, x, z, spec.seed);
                float h = hf(x, z), wet = h < line ? 0.8f : Mathf.Lerp(0.74f, 1f, (h - line) / 0.02f);
                c = new Color32((byte)(c.r * wet), (byte)(c.g * wet), (byte)(c.b * wet), 255);
                return id[k] = mb.Vert(new Vector3(x, Y(x, z), z), n, new Vector2(x, z), c);
            }
            bool Wet(int i, int j)
            {
                float x = (i / (float)nx - 0.5f) * bw, z = (j / (float)nz - 0.5f) * bd;
                return hf(x, z) < line + 0.028f;
            }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
                if (Wet(i, j) || Wet(i + 1, j) || Wet(i, j + 1) || Wet(i + 1, j + 1))
                    mb.Quad(V(i, j), V(i, j + 1), V(i + 1, j + 1), V(i + 1, j));
            // its cut edge behind the glass
            for (int side = 0; side < 4; side++)
            {
                int n = side < 2 ? nx : nz;
                int p0 = -1, p1 = -1;
                var nr = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.left : Vector3.right;
                for (int i = 0; i <= n; i++)
                {
                    float f = i / (float)n - 0.5f, x = side == 0 ? f * bw : side == 1 ? -f * bw : side == 2 ? -bw * 0.5f : bw * 0.5f,
                        z = side == 0 ? bd * 0.5f : side == 1 ? -bd * 0.5f : side == 2 ? f * bd : -f * bd, h = hf(x, z);
                    if (h > line + Edge(x, z) - 0.002f) { p0 = -1; continue; }
                    float y = Y(x, z);
                    var c = FloorArt.NatTint(def, x, z, spec.seed);
                    c = new Color32((byte)(c.r * 0.78f), (byte)(c.g * 0.78f), (byte)(c.b * 0.78f), 255);
                    int a = mb.Vert(new Vector3(x,
                        Mathf.Max(glassBottom + 0.002f, y - Mathf.Lerp(0.004f, 0.026f, (line + Edge(x, z) - h) / 0.02f)), z), nr,
                        new Vector2(x, z), c), b = mb.Vert(new Vector3(x, y, z), nr, new Vector2(x, z), c);
                    if (p0 >= 0) mb.Quad(p0, a, b, p1);
                    p0 = a;
                    p1 = b;
                }
            }
            poolBed = Mats.MakeObj("PoolBed", mb.ToMesh("poolbed"), FloorArt.NatMat(type), substrateObj.transform, false);
            poolBed.layer = Layers.Prop;
            // pebbles along the shoreline, half of them in the water
            var st = new MB { keepFlush = true };
            var r = new System.Random(spec.seed * 17 + 3);
            float R() => (float)r.NextDouble();
            if (FloorArt.Get(substrateType).tile != null) Earth(st, r);
            var cols = new[] { new Color32(178, 172, 160, 255), new Color32(150, 146, 138, 255), new Color32(198, 184, 158, 255),
                new Color32(124, 122, 118, 255), new Color32(168, 148, 122, 255) };
            int want = Mathf.Clamp(Mathf.RoundToInt((s.x + s.z) * (spec.brack ? 45f : 85f)), 40, 260), tries = want * 14;
            float slice = 64f * NatArt.Slice("river");
            for (int i = 0; i < tries && want > 0; i++)
            {
                float x = (R() - 0.5f) * (s.x - 0.03f), z = (R() - 0.5f) * (s.z - 0.03f), d = VivShape.Shore(spec.viv, s, spec.seed, x, z),
                    g = (R() + R() + R() - 1.5f) * 0.045f;
                if (Mathf.Abs(d - g - 0.004f) > 0.006f) continue;
                want--;
                float a = Mathf.Lerp(0.004f, 0.0135f, Mathf.Pow(R(), 2.6f));
                int v0 = st.VertCount;
                Stone(st, new Vector3(x, glassBottom + hf(x, z) + a * 0.25f, z),
                    new Vector3(a * (1f + R() * 0.5f), a * (0.55f + R() * 0.25f), a),
                    new Vector3(R() * 22f - 11f, R() * 360f, R() * 22f - 11f), r, Vector3.up, cols);
                for (int v = v0; v < st.VertCount; v++) st.UV[v] = new Vector2(slice, 0);
            }
            Mats.MakeObj("ShorePebbles", st.ToMesh("pebbles"), NatArt.Still, poolBed.transform, false).layer = Layers.Prop;
        }

        /// <summary>The cut through the bank behind the glass: dark earth in layers and three rows of clay balls below it, where the rain
        /// collects.</summary>
        void Earth(MB balls, System.Random r)
        {
            var s = spec.size;
            var hf = subHf;
            var mb = new MB { keepFlush = true };
            const float ball = 0.0092f;
            const float drain = ball * 4.7f;
            float bw = s.x - 0.007f, bd = s.z - 0.007f, slice = 64f * NatArt.Slice("sand");
            var cols = new[] { Mats.C32("c06c42"), Mats.C32("a85a34"), Mats.C32("d08258"), Mats.C32("904a2c") };
            for (int side = 0; side < 4; side++)
            {
                float len = side < 2 ? bw : bd;
                int n = Mathf.Clamp(Mathf.RoundToInt(len / 0.02f), 12, 110), rows = 10, st = mb.VertCount;
                var nr = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.left : Vector3.right;
                Vector2 At(float f) => side == 0 ? new Vector2(f * bw, bd * 0.5f)
                    : side == 1 ? new Vector2(-f * bw, -bd * 0.5f)
                    : side == 2 ? new Vector2(-bw * 0.5f, f * bd)
                    : new Vector2(bw * 0.5f, -f * bd);
                for (int i = 0; i <= n; i++)
                {
                    var p = At(i / (float)n - 0.5f);
                    float top = Mathf.Max(0.004f, hf(p.x, p.y) - 0.005f), low = Mathf.Min(drain, top);
                    for (int j = -3; j <= rows; j++)
                    {
                        float h = j <= -2 ? 0.0015f
                            : j <= 0 ? low
                            : Mathf.Lerp(low, top, j / (float)rows),
                            layer = Tex.Fbm((p.x + p.y + side) * 4f, h * 30f + Tex.Fbm((p.x - p.y) * 7f, side, spec.seed + 8, 2) * 2f,
                                spec.seed + 5, 3), k = j < 0 ? 0.35f
                                    : Mathf.Clamp(0.95f + 1.3f * (layer - 0.45f), 0.6f, 1.3f) * Mathf.Lerp(0.82f, 1.1f,
                                        h / Mathf.Max(0.01f, top));
                        mb.Vert(new Vector3(p.x, glassBottom + h, p.y) - nr * (j < 0 && j > -3 ? ball * 2.1f : 0f), nr, p,
                            new Color32((byte)Mathf.Clamp(205 * k, 0, 255), (byte)Mathf.Clamp(188 * k, 0, 255),
                                (byte)Mathf.Clamp(172 * k, 0, 255), 255));
                    }
                }
                int w = rows + 4;
                for (int i = 0; i < n; i++) for (int j = 0; j < w - 1; j++)
                {
                    int a = st + i * w + j, b = a + w;
                    mb.Quad(a, b, b + 1, a + 1);
                }
                if (side == 1) continue;
                int m = Mathf.Clamp(Mathf.FloorToInt((len - ball * 2f) / (ball * 1.85f)), 4, 150);
                for (int row = 0; row < 3; row++) for (int i = 0; i < m; i++)
                {
                    var p = At((i + 0.5f + (row & 1) * 0.5f) / (m + 0.5f) - 0.5f);
                    float a = ball * (0.9f + (float)r.NextDouble() * 0.2f), y = ball * (0.95f + row * 1.62f);
                    if (y + a > hf(p.x, p.y) - 0.012f) continue;
                    int v0 = balls.VertCount;
                    Stone(balls, new Vector3(p.x, glassBottom + y, p.y) - nr * a, new Vector3(a, a * 0.95f, a),
                        new Vector3((float)r.NextDouble() * 90f, (float)r.NextDouble() * 360f, 0), r, nr, cols, 0.85f);
                    for (int v = v0; v < balls.VertCount; v++) balls.UV[v] = new Vector2(slice, 0);
                }
            }
            Mats.MakeObj("Earth", mb.ToMesh("earth"), FloorArt.NatMat(FloorArt.BlackEarth), poolBed.transform, false).layer = Layers.Prop;
        }

        /// <summary>How high a piece of an aquascape stands at (x, z): `y` on level ground; on the bank of a vivarium a big one sits as
        /// deep as its lowest corner, so that nothing hangs in the air over the water.</summary>
        public float StandY(PM m, float scale, float x, float z, float yaw, float y)
        {
            if (!Viv) return y;
            if (Rides.Buoyant(m)) return Depth(x, z) > 0.01f ? PoolTopLocal - Rides.Draft(m) * scale : BedY(x, z) + 0.004f;
            if (!PropArt.IsNatural(m)) return y;
            return VivShape.Stand(BedY, m, scale, x, z, yaw, y);
        }

        static readonly int _WaveAmp = Shader.PropertyToID("_WaveAmp"), _Density = Shader.PropertyToID("_Density"),
            _Clear = Shader.PropertyToID("_Clear");

        /// <summary>The pool's water: the same box as an aquarium's, only as high as the pool; the bank stands in its way.</summary>
        void UpdatePool()
        {
            if (shownLevel < 0) shownLevel = level;
            shownLevel = Mathf.MoveTowards(shownLevel, level, Time.deltaTime * 0.35f);
            bool vis = shownLevel > 0.02f;
            if (waterRenderer.enabled != vis) waterRenderer.enabled = vis;
            bool bed = GravelOut < 0.9f;
            if (poolBed != null && poolBed.activeSelf != bed) poolBed.SetActive(bed);
            waterTf.localPosition = new Vector3(0, glassBottom + 0.002f, 0);
            waterTf.localScale = new Vector3(1f - 0.004f / spec.size.x, Mathf.Max(0.001f, PoolTopLocal - glassBottom - 0.002f),
                1f - 0.004f / spec.size.z);
            waterMat.SetFloat(Mats._Murk, murk);
            if (vivMat) return;
            vivMat = true;
            waterMat.SetFloat(_WaveAmp, pump > 0 ? 0.0028f : 0.0018f);
            waterMat.SetFloat("_WaveFreq", 16f);
            waterMat.SetFloat(_Density, 6.5f);
            waterMat.SetFloat(_Clear, 0.25f);
            waterMat.SetFloat("_Pool", 1f);
            // tea-coloured in the mangroves, green and clear in the forest
            waterMat.SetColor(Mats._ShallowColor, spec.brack ? new Color(0.62f, 0.66f, 0.42f, 0.16f)
                : new Color(0.38f, 0.78f, 0.74f, 0.16f));
            waterMat.SetColor(Mats._DeepColor, spec.brack ? new Color(0.3f, 0.34f, 0.18f, 0.7f) : new Color(0.05f, 0.36f, 0.4f, 0.66f));
            waterMat.SetColor(_MurkColor, spec.brack ? new Color(0.4f, 0.38f, 0.22f, 0.76f) : new Color(0.3f, 0.42f, 0.24f, 0.74f));
        }

        static readonly int _MurkColor = Shader.PropertyToID("_MurkColor");

        public void SetPump(int tier)
        {
            if (tier == pump) return;
            pump = tier;
            vivMat = false;
        }

        /// <summary>Server-driven: somebody made the pool brackish (or fresh again).</summary>
        public void SetBrack(bool on)
        {
            if (spec.brack == on) return;
            spec.brack = on;
            vivMat = false;
            if (poolBed != null)
            {
                poolBed.SetActive(false);
                Destroy(poolBed);
                poolBed = null;
            }
            if (Viv && substrateObj != null) BuildPoolBed();
        }
    }
}
