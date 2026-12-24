using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Procedural meshes for decor, plants, equipment and misc props. Origin = bottom centre, +Z = front.</summary>
    public static class PropArt
    {
        static readonly Dictionary<PM, Mesh> cache = new Dictionary<PM, Mesh>();
        static readonly Dictionary<PM, Mesh> brokenCache = new Dictionary<PM, Mesh>();

        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));

        // ------------------------------------------------------------------ cleaning table parts (animated by CleanTableView)
        static Mesh tableLegs, tableLid, tableLamp;

        static void Bar(MB mb, Vector3 a, Vector3 b, float r, Color32 c)
        {
            var d = b - a;
            mb.Push(a, Quaternion.FromToRotation(Vector3.up, d.normalized));
            mb.Cylinder(Vector3.zero, d.magnitude, r, r, 8, c);
            mb.Pop();
        }

        /// <summary>Chrome X legs, pivot under the table top (y = 0.82 → 0).</summary>
        public static Mesh TableLegs()
        {
            if (tableLegs != null) return tableLegs;
            var mb = new MB();
            Color32 chrome = C("c8ccd4"), dark = C("5a5e66");
            foreach (var x in new[] { -0.44f, 0.44f })
            {
                Bar(mb, new Vector3(x, -0.81f, -0.22f), new Vector3(x, -0.01f, 0.24f), 0.014f, chrome);
                Bar(mb, new Vector3(x, -0.81f, 0.24f), new Vector3(x, -0.01f, -0.22f), 0.014f, chrome);
                mb.Cylinder(new Vector3(x - 0.02f, -0.41f, 0.01f), 0.04f, 0.02f, 0.02f, 8, dark); // hinge pin
                foreach (var z in new[] { -0.22f, 0.24f }) mb.Sphere(new Vector3(x, -0.815f, z), 0.022f, dark, 5, 8); // rubber feet
            }
            Bar(mb, new Vector3(-0.44f, -0.41f, 0.01f), new Vector3(0.44f, -0.41f, 0.01f), 0.011f, chrome);
            tableLegs = mb.ToMesh("table_legs");
            return tableLegs;
        }

        /// <summary>The suitcase lid standing up as a backboard: quilted cream velvet with brushes strapped in. Pivot = back
        /// hinge.</summary>
        public static Mesh TableLid()
        {
            if (tableLid != null) return tableLid;
            var mb = new MB();
            Color32 lea = C("2e0812"), gold = C("e8c060"), vel = C("efe2c8");
            mb.RoundBox(new Vector3(0, 0.23f, 0.02f), new Vector3(1.04f, 0.46f, 0.04f), 0.012f, lea, 2);
            mb.Box(new Vector3(0, 0.23f, -0.001f), new Vector3(0.96f, 0.4f, 0.006f), vel);
            for (int ix = 0; ix < 9; ix++)
                for (int iy = 0; iy < 4; iy++)
                {
                    float x = -0.42f + ix * 0.105f + (iy % 2) * 0.052f, y = 0.08f + iy * 0.1f;
                    if (x > 0.46f) continue;
                    mb.Sphere(new Vector3(x, y, -0.005f), 0.006f, C("b8a888"), 3, 5);
                }
            mb.Box(new Vector3(0, 0.455f, -0.003f), new Vector3(1.0f, 0.012f, 0.01f), gold);
            mb.Box(new Vector3(0, 0.008f, -0.003f), new Vector3(1.0f, 0.012f, 0.01f), gold);
            foreach (var x in new[] { -0.5f, 0.5f }) mb.Box(new Vector3(x, 0.23f, -0.003f), new Vector3(0.012f, 0.46f, 0.01f), gold);
            // strapped brushes and a scraper
            for (int i = 0; i < 5; i++)
            {
                float x = -0.34f + i * 0.17f;
                mb.Cylinder(new Vector3(x, 0.08f, -0.018f), 0.24f, 0.01f, 0.008f, 6, i == 2 ? C("2f3540") : C("b07a4a"));
                mb.Box(new Vector3(x, 0.34f, -0.018f), new Vector3(i == 2 ? 0.06f : 0.035f, 0.05f, 0.016f), i == 2 ? C("a0a8b4")
                    : i % 2 == 0 ? C("f4f0e4")
                    : C("3a3a44"));
                mb.Box(new Vector3(x, 0.2f, -0.012f), new Vector3(0.05f, 0.022f, 0.008f), C("1a040a"));
            }
            // the handle on the outside: it's the suitcase
            mb.Push(new Vector3(0, 0.38f, 0.042f), Quaternion.Euler(0, 0, 90));
            mb.Torus(Vector3.zero, 0.07f, 0.012f, 12, 5, C("1a040a"), 0.5f);
            mb.Pop();
            tableLid = mb.ToMesh("table_lid");
            return tableLid;
        }

        /// <summary>Articulated ring-light magnifier, pivot at its brass base. Head (glowing ring) at about (-0.2, 0.52, -0.16).</summary>
        public static Mesh TableLamp()
        {
            if (tableLamp != null) return tableLamp;
            var mb = new MB();
            Color32 brass = C("c89a40"), dark = C("3a3a44");
            mb.Cylinder(Vector3.zero, 0.02f, 0.05f, 0.045f, 14, brass);
            var elbow = new Vector3(0.0f, 0.36f, 0.04f);
            var head = LampHead;
            Bar(mb, new Vector3(0, 0.02f, 0), elbow, 0.009f, brass);
            Bar(mb, elbow, head + new Vector3(0.05f, 0.02f, 0.03f), 0.008f, brass);
            mb.Sphere(elbow, 0.016f, dark, 5, 8);
            var aim = new Vector3(0, 1.12f, 0.04f) - new Vector3(0.42f, 0.862f, 0.2f) - head; // at the gimbal, from the lamp's base
            mb.Push(head, Quaternion.FromToRotation(Vector3.down, aim.normalized));
            mb.Torus(Vector3.zero, 0.075f, 0.016f, 24, 6, dark);
            mb.Torus(new Vector3(0, -0.006f, 0), 0.075f, 0.009f, 24, 5, G("fff4d0"));
            mb.Disc(new Vector3(0, -0.002f, 0), 0.06f, 20, Vector3.down, new Color32(200, 230, 255, 255));
            mb.Pop();
            tableLamp = mb.ToMesh("table_lamp");
            return tableLamp;
        }

        public static readonly Vector3 LampHead = new Vector3(-0.1f, 0.66f, -0.02f);

        public static Mesh Get(PM m, bool broken = false)
        {
            var c = broken ? brokenCache : cache;
            if (c.TryGetValue(m, out var mesh)) return mesh;
            if (CareArt.Is(m)) return c[m] = CareArt.Tray(m, 6);
            if (IsBlend(m))
                return c[m] = broken ? Burnt(BlendArt.Mesh(m.ToString())) : BlendArt.Mesh(m == PM.CritterBox ? "TCarrier" : m.ToString());
            // art from the Pandazole pack, if this PC has it imported (Tank Flippers > Import Pandazole Decor):
            // fitted to the procedural model's bounds, so colliders and dirt match players without it
            if (!broken && Application.isPlaying)
            {
                var ext = Resources.Load<Mesh>("PackArt/Props/" + m);
                if (ext == null) ext = Resources.Load<Mesh>("Pandazole/" + m);
                if (ext != null)
                {
                    c[m] = ext;
                    external.Add(m);
                    return ext;
                }
            }
            var mb = new MB();
            Build(mb, m, broken);
            mesh = mb.ToMesh(m.ToString() + (broken ? "_broken" : ""));
            c[m] = mesh;
            return mesh;
        }

        /// <summary>A model from Blender (terrariums): it has the enum's name in Resources/Terra.</summary>
        public static bool IsBlend(PM m) => m >= PM.TCorkTunnel && m <= PM.CritterBox || m == PM.TCritterMix || m == PM.TPoolPump
            || m == PM.TRiverPump || IsNatural(m);
        /// <summary>A piece of an aquascape: real textures (NatArt) instead of flat colours, and a hull of its own to touch.</summary>
        public static bool IsNatural(PM m) => m >= PM.S_ZenStones && m <= PM.S_MMiniChristmas || m >= PM.S_Waterfall && m <= PM.S_GiantPad;

        /// <summary>What a prop's model is drawn with. `dry` = nothing on it moves (on a shelf, in a picture, behind the glass of a
        /// terrarium).</summary>
        public static Material Mat(PM m, bool dry = false) => IsNatural(m)
            ? dry || ItemDB.ByModel(m)?.land == true ? NatArt.Still : NatArt.Mat
            : PropView.IsPlant(m) ? Mats.VertexCullOff
            : Mats.Vertex;

        /// <summary>Broken gear: sooty at the top, dull all over, and nothing on it glows.</summary>
        static Mesh Burnt(Mesh src)
        {
            var m = Object.Instantiate(src);
            m.name = src.name + "_broken";
            var v = m.vertices;
            var c = m.colors32;
            var b = m.bounds;
            for (int i = 0; i < c.Length; i++)
            {
                float n = Tex.Fbm(v[i].x * 28f + 3f, v[i].y * 28f + v[i].z * 21f, 5, 3),
                    k = Mathf.Lerp(0.72f, 0.16f,
                        Mathf.Clamp01((n - 0.42f) * 5f + (v[i].y - b.center.y) / Mathf.Max(0.02f, b.size.y) * 0.8f));
                c[i] = new Color32((byte)(c[i].r * k), (byte)(c[i].g * k * 0.96f), (byte)(c[i].b * k * 0.92f), 255);
            }
            m.colors32 = c;
            return m;
        }

        static int FloorOf(PM m) => m >= PM.FAquaSand && m <= PM.FBlackEarth ? m - PM.FAquaSand + FloorArt.AquaSand
            : m >= PM.TFCoco && m <= PM.TFLeca ? m - PM.TFCoco + FloorArt.Land
            : m >= PM.FloorCoral ? m - PM.FloorCoral + FloorArt.Coral
            : m - PM.GravelRiver;

        // ------------------------------------------------------------------ chests: a body + a lid on a hinge
        static bool skipLid;
        static readonly HashSet<PM> external = new HashSet<PM>();
        static readonly Dictionary<int, Mesh> chestParts = new Dictionary<int, Mesh>();
        public static bool HasLid(PM m) => m == PM.TreasureChest || m == PM.OldChest;

        /// <summary>Where the lid's hinge sits in the chest's model space.</summary>
        public static Vector3 ChestHinge(PM m) => packHinge.TryGetValue(m, out var ph) ? ph
            : m == PM.OldChest ? new Vector3(0, 0.084f, -0.044f)
            : new Vector3(0, 0.07f, -0.04f);

        static readonly Dictionary<PM, Vector3> packHinge = new Dictionary<PM, Vector3>();

        /// <summary>A chest from an imported pack is one mesh, but its lid is a part of its own (no shared vertices): take the
        /// connected piece that reaches the top as the lid, everything else stays the body. False if it can't be told apart.</summary>
        static bool SplitPackChest(PM m, Mesh full)
        {
            int kb = (int)m * 4;
            if (chestParts.ContainsKey(kb)) return packHinge.ContainsKey(m);
            if (!full.isReadable) return false;
            var vs = full.vertices;
            var ns = full.normals;
            var cs = full.colors32;
            var ts = full.triangles;
            if (vs.Length == 0 || ns.Length != vs.Length || cs.Length != vs.Length) return false;
            var idOf = new Dictionary<Vector3Int, int>();
            var par = new List<int>();
            var key = new int[vs.Length];
            int Find(int x)
            {
                while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; }
                return x;
            }
            for (int i = 0; i < vs.Length; i++)
            {
                var q = Vector3Int.RoundToInt(vs[i] * 10000f);
                if (!idOf.TryGetValue(q, out key[i]))
                {
                    key[i] = par.Count;
                    idOf[q] = key[i];
                    par.Add(key[i]);
                }
            }
            for (int t = 0; t < ts.Length; t += 3)
            {
                int a = Find(key[ts[t]]);
                par[Find(key[ts[t + 1]])] = a;
                par[Find(key[ts[t + 2]])] = a;
            }
            var b = full.bounds;
            int top = -1;
            float ty = float.MinValue;
            for (int i = 0; i < vs.Length; i++) if (vs[i].y > ty) { ty = vs[i].y; top = Find(key[i]); }
            float lidLow = float.MaxValue, lidBack = float.MaxValue, bodyTop = float.MinValue;
            bool rest = false;
            for (int i = 0; i < vs.Length; i++)
            {
                if (Find(key[i]) == top) { lidLow = Mathf.Min(lidLow, vs[i].y); lidBack = Mathf.Min(lidBack, vs[i].z); }
                else
                {
                    rest = true;
                    if (vs[i].z > b.center.z) bodyTop = Mathf.Max(bodyTop, vs[i].y);
                }
            }
            if (!rest || lidLow < b.min.y + b.size.y * 0.2f) return false;
            var hinge = new Vector3(0, Mathf.Clamp(bodyTop, lidLow, b.max.y), lidBack);
            Mesh Part(bool lid)
            {
                var pv = new List<Vector3>();
                var pn = new List<Vector3>();
                var pc = new List<Color32>();
                var pt = new List<int>();
                for (int t = 0; t < ts.Length; t += 3)
                {
                    if ((Find(key[ts[t]]) == top) != lid) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        int i = ts[t + k];
                        pt.Add(pv.Count);
                        pv.Add(lid ? vs[i] - hinge : vs[i]);
                        pn.Add(ns[i]);
                        pc.Add(cs[i]);
                    }
                }
                var me = new Mesh { name = m + (lid ? "_packlid" : "_packbody") };
                me.SetVertices(pv);
                me.SetNormals(pn);
                me.SetColors(pc);
                me.SetTriangles(pt, 0);
                me.RecalculateBounds();
                return me;
            }
            var body = Part(false);
            body.bounds = b;
            chestParts[kb] = body;
            chestParts[kb + 2] = Part(true);
            packHinge[m] = hinge;
            return true;
        }

        /// <summary>The chest without its lid (bounds kept from the whole model: collider + dirt volume unchanged).
        /// Null when the art comes from an imported pack and its lid can't be separated.</summary>
        public static Mesh ChestBody(PM m, bool broken)
        {
            if (!HasLid(m)) return null;
            var full = Get(m, broken);
            if (!broken && external.Contains(m)) return SplitPackChest(m, full) ? chestParts[(int)m * 4] : null;
            int key = (int)m * 4 + (broken ? 1 : 0);
            if (chestParts.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            skipLid = true;
            try { Build(mb, m, broken); } finally { skipLid = false; }
            mesh = mb.ToMesh(m + "_body");
            mesh.bounds = full.bounds;
            chestParts[key] = mesh;
            return mesh;
        }

        /// <summary>The lid, closed, in hinge space (rotate it about x: negative opens).</summary>
        public static Mesh ChestLid(PM m, bool broken)
        {
            if (!HasLid(m)) return null;
            int key = (int)m * 4 + 2 + (broken ? 1 : 0);
            if (chestParts.TryGetValue(key, out var mesh)) return mesh;
            var mb = new MB();
            bool old = m == PM.OldChest;
            if (old) mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 1.2f, 1.1f));
            Color32 w = C("7a4a24"), gold = C("ffc830"), inner = C("4a2a12");
            HalfBarrel(mb, 0f, 0.12f, 0.04f, 0.04f, 12, w, inner);
            HalfBarrel(mb, -0.045f, 0.01f, 0.0415f, 0.04f, 12, gold, gold);
            HalfBarrel(mb, 0.045f, 0.01f, 0.0415f, 0.04f, 12, gold, gold);
            mb.Box(new Vector3(0, -0.004f, 0.0815f), new Vector3(0.014f, 0.014f, 0.003f), gold); // the hasp over the lock
            if (old)
            {
                mb.Pop();
                Hue(mb, 0, 0.08f, 0.72f);
                var rng = new System.Random(4242);
                for (int i = 0; i < 3; i++)
                    mb.Sphere(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.1f, 0.03f + (float)rng.NextDouble() * 0.015f,
                        0.03f + (float)rng.NextDouble() * 0.03f), 0.005f, C("d8d0c0"), 3, 5);
            }
            mesh = mb.ToMesh(m + "_lid");
            chestParts[key] = mesh;
            return mesh;
        }

        /// <summary>Half a barrel along x (centre cx, length len): the arc rises from z = zc + r (front, y 0) over to
        /// z = zc - r (back, the hinge at the origin when zc = r), with end caps and a flat underside.</summary>
        static void HalfBarrel(MB mb, float cx, float len, float r, float zc, int seg, Color32 c, Color32 under)
        {
            float x0 = cx - len * 0.5f, x1 = cx + len * 0.5f;
            var a = new int[seg + 1];
            var b = new int[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float t = Mathf.PI * i / seg;
                var n = new Vector3(0, Mathf.Sin(t), Mathf.Cos(t));
                a[i] = mb.Vert(new Vector3(x0, r * n.y, zc + r * n.z), n, new Vector2(0, i / (float)seg), c);
                b[i] = mb.Vert(new Vector3(x1, r * n.y, zc + r * n.z), n, new Vector2(1, i / (float)seg), c);
            }
            for (int i = 0; i < seg; i++) mb.Quad(a[i], b[i], b[i + 1], a[i + 1]);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x = sd < 0 ? x0 : x1;
                var n = new Vector3(sd, 0, 0);
                int ctr = mb.Vert(new Vector3(x, 0, zc), n, new Vector2(0.5f, 0), c);
                var rim = new int[seg + 1];
                for (int i = 0; i <= seg; i++)
                {
                    float t = Mathf.PI * i / seg;
                    rim[i] = mb.Vert(new Vector3(x, r * Mathf.Sin(t), zc + r * Mathf.Cos(t)), n,
                        new Vector2(0.5f + 0.5f * Mathf.Cos(t), Mathf.Sin(t)), c);
                }
                for (int i = 0; i < seg; i++)
                {
                    if (sd > 0) mb.Tri(ctr, rim[i + 1], rim[i]); else mb.Tri(ctr, rim[i], rim[i + 1]);
                }
            }
            mb.QuadFace(new Vector3(x0, 0, zc - r), new Vector3(x1, 0, zc - r), new Vector3(x1, 0, zc + r), new Vector3(x0, 0, zc + r),
                under);
        }

        static void Build(MB mb, PM m, bool broken)
        {
            if (Shelves.IsBox(m) || Shelves.IsShelf(m)) { ShelfArt.Build(mb, m); return; }
            var rng = new System.Random((int)m * 977 + 3);
            switch (m)
            {
                // ===================================================== equipment
                case PM.FilterHOB:
                    {
                        Color32 body = broken ? C("5d6066") : C("2f3540"), acc = broken ? C("7a5a40") : C("3fc1ff");
                        mb.RoundBox(new Vector3(0, 0.07f, 0), new Vector3(0.16f, 0.14f, 0.08f), 0.015f, body);
                        mb.RoundBox(new Vector3(0, 0.145f, 0), new Vector3(0.17f, 0.02f, 0.09f), 0.008f, Mats.Shade(body, 1.3f));
                        // spillway lip over the glass towards +Z (into the tank)
                        mb.Box(new Vector3(0, 0.13f, 0.065f), new Vector3(0.12f, 0.012f, 0.06f), body);
                        // intake tube going into the tank
                        mb.Cylinder(new Vector3(0.05f, -0.16f, 0.09f), 0.3f, 0.012f, 0.012f, 10, C("bfe9ff"));
                        mb.Box(new Vector3(0.05f, 0.14f, 0.075f), new Vector3(0.026f, 0.02f, 0.04f), C("bfe9ff"));
                        mb.Box(new Vector3(0, 0.09f, -0.041f), new Vector3(0.1f, 0.02f, 0.004f), broken ? acc : G("3fc1ff"));
                        if (broken) Cracks(mb, new Vector3(0, 0.07f, -0.041f), rng);
                        break;
                    }
                case PM.FilterCanister:
                    {
                        Color32 body = broken ? C("4c4d52") : C("1f2a36");
                        mb.Cylinder(Vector3.zero, 0.24f, 0.08f, 0.08f, 20, body);
                        mb.Cylinder(new Vector3(0, 0.24f, 0), 0.04f, 0.085f, 0.07f, 20, broken ? C("6b5b4b") : C("4fd1c5"));
                        mb.Torus(new Vector3(0, 0.12f, 0), 0.081f, 0.006f, 20, 4, C("8899aa"));
                        var hose = new List<Vector3> { new Vector3(0.03f, 0.27f, 0), new Vector3(0.05f, 0.4f, 0.02f),
                            new Vector3(0.05f, 0.52f, 0.12f) };
                        mb.Tube(hose, new List<float> { 0.012f, 0.012f, 0.012f }, 8, C("9fd8c0"));
                        var hose2 = new List<Vector3> { new Vector3(-0.03f, 0.27f, 0), new Vector3(-0.05f, 0.42f, 0.03f),
                            new Vector3(-0.05f, 0.52f, 0.12f) };
                        mb.Tube(hose2, new List<float> { 0.012f, 0.012f, 0.012f }, 8, C("9fd8c0"));
                        mb.Box(new Vector3(0, 0.15f, 0.08f), new Vector3(0.06f, 0.03f, 0.004f), broken ? C("442222") : G("4fd1c5"));
                        if (broken) Cracks(mb, new Vector3(0, 0.1f, 0.081f), rng);
                        break;
                    }
                case PM.FilterTurbo:
                    {
                        Color32 body = broken ? C("5a4a3a") : C("ffb020");
                        mb.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.24f, 0.18f), 0.03f, body);
                        mb.Cylinder(new Vector3(0, 0.24f, 0), 0.04f, 0.07f, 0.05f, 16, C("2a2a2a"));
                        for (int i = 0; i < 5; i++)
                            mb.Box(new Vector3(-0.08f + i * 0.04f, 0.12f, 0.091f), new Vector3(0.02f, 0.16f, 0.004f), C("2a2a2a"));
                        mb.Box(new Vector3(0.09f, 0.21f, 0.091f), new Vector3(0.03f, 0.03f, 0.006f), broken ? C("550000") : G("ff3030"));
                        mb.Cylinder(new Vector3(0.06f, 0.24f, 0.05f), 0.25f, 0.018f, 0.018f, 10, C("444444"));
                        if (broken) Cracks(mb, new Vector3(0, 0.12f, 0.091f), rng);
                        break;
                    }
                case PM.HeaterBasic:
                case PM.HeaterSmart:
                case PM.HeaterTitan:
                    {
                        Color32 glass = m == PM.HeaterTitan ? C("9aa3ad") : C("d8f0ff");
                        float len = m == PM.HeaterTitan ? 0.28f : 0.24f;
                        mb.Cylinder(Vector3.zero, len, 0.017f, 0.017f, 12, glass);
                        mb.Sphere(Vector3.zero, 0.017f, glass, 6, 10);
                        mb.Cylinder(new Vector3(0, len, 0), 0.05f, 0.02f, 0.02f, 12, m == PM.HeaterSmart ? C("ffffff") : C("222222"));
                        if (!broken)
                        {
                            mb.Cylinder(new Vector3(0, 0.03f, 0), len * 0.7f, 0.01f, 0.01f, 8, m == PM.HeaterSmart ? G("40ff90")
                                : G("ff6a30"));
                            mb.Sphere(new Vector3(0, len + 0.05f, 0), 0.008f, G(m == PM.HeaterSmart ? "40a0ff" : "ff2020"), 4, 6);
                        }
                        else mb.Cylinder(new Vector3(0, 0.03f, 0), len * 0.7f, 0.01f, 0.01f, 8, C("333333"));
                        // suction cups
                        mb.Sphere(new Vector3(0, 0.05f, 0.022f), new Vector3(0.012f, 0.012f, 0.006f), 4, 8, C("e0f0ff"));
                        mb.Sphere(new Vector3(0, len - 0.05f, 0.022f), new Vector3(0.012f, 0.012f, 0.006f), 4, 8, C("e0f0ff"));
                        // cable
                        var cable = new List<Vector3> { new Vector3(0, len + 0.05f, 0), new Vector3(0, len + 0.12f, -0.02f),
                            new Vector3(0, len + 0.1f, -0.12f) };
                        mb.Tube(cable, new List<float> { 0.005f, 0.005f, 0.005f }, 5, C("1a1a1a"));
                        break;
                    }
                case PM.LightBar:
                case PM.LightSpectrum:
                case PM.LightReef:
                    {
                        // unit-length bar along X, scaled by tank width at runtime
                        Color32 body = m == PM.LightReef ? C("1c1c22") : m == PM.LightSpectrum ? C("f2f2f2") : C("2c2c30");
                        mb.RoundBox(new Vector3(0, 0.02f, 0), new Vector3(1f, 0.035f, 0.12f), 0.012f, body);
                        Color32 led = broken ? C("333338")
                            : (m == PM.LightReef ? G("6fb4ff") : m == PM.LightSpectrum ? G("fff2e0") : G("ffffff"));
                        for (int i = 0; i < 14; i++)
                        {
                            float x = -0.45f + i * (0.9f / 13f);
                            Color32 lc = led;
                            if (!broken && m == PM.LightSpectrum && i % 3 == 1) lc = G("ff60a0");
                            if (!broken && m == PM.LightReef && i % 2 == 1) lc = G("ffffff");
                            if (broken && i % 4 == 0) lc = G("ffe0a0");
                            mb.Box(new Vector3(x, 0.0f, 0), new Vector3(0.035f, 0.006f, 0.05f), lc);
                        }
                        // legs resting on the rim
                        mb.Box(new Vector3(-0.47f, 0.0f, 0), new Vector3(0.03f, 0.02f, 0.16f), body);
                        mb.Box(new Vector3(0.47f, 0.0f, 0), new Vector3(0.03f, 0.02f, 0.16f), body);
                        break;
                    }
                case PM.AirPump:
                case PM.AirPumpSilent:
                    {
                        Color32 body = broken ? C("666a70") : (m == PM.AirPump ? C("3a7bd5") : C("eeeeee"));
                        mb.RoundBox(new Vector3(0, 0.03f, 0), new Vector3(0.12f, 0.06f, 0.08f), 0.02f, body);
                        mb.Sphere(new Vector3(0, 0.06f, 0), new Vector3(0.04f, 0.012f, 0.03f), 4, 8, Mats.Shade(body, 0.8f));
                        for (int i = 0; i < 4; i++)
                            mb.Cylinder(new Vector3(-0.045f + i * 0.03f, 0, 0.03f), 0.006f, 0.008f, 0.008f, 6, C("222222"));
                        var tube = new List<Vector3> { new Vector3(0.06f, 0.03f, 0), new Vector3(0.12f, 0.05f, 0.02f),
                            new Vector3(0.16f, 0.25f, 0.06f) };
                        mb.Tube(tube, new List<float> { 0.005f, 0.005f, 0.005f }, 5, C("c8f0d0"));
                        if (broken) Cracks(mb, new Vector3(0, 0.03f, 0.041f), rng);
                        break;
                    }
                case PM.Skimmer:
                    {
                        Color32 body = broken ? C("555555") : C("101418");
                        mb.Cylinder(Vector3.zero, 0.32f, 0.055f, 0.055f, 16, C("cfe8ff"));
                        mb.Cylinder(new Vector3(0, 0.22f, 0), 0.1f, 0.06f, 0.06f, 16, broken ? C("4a3a2a") : C("8a6a3a"));
                        mb.Cylinder(new Vector3(0, 0.32f, 0), 0.03f, 0.065f, 0.065f, 16, body);
                        mb.RoundBox(new Vector3(0, 0.03f, 0.06f), new Vector3(0.08f, 0.06f, 0.05f), 0.01f, body);
                        break;
                    }

                case PM.PondFilter:
                case PM.PondFilterUV:
                    PondFilter(mb, m == PM.PondFilterUV, broken, rng);
                    break;
                case PM.PondAirPump:
                case PM.PondAirPumpPro:
                    PondAirPump(mb, m == PM.PondAirPumpPro, broken, rng);
                    break;

                // ===================================================== plants
                case PM.JavaFern: Plant(mb, rng, 9, 0.16f, 0.025f, C("2f7d32"), C("7cc95a"), 0.55f, 1); break;
                case PM.Anubias: Plant(mb, rng, 7, 0.1f, 0.045f, C("1f5c2a"), C("3f9a4a"), 0.85f, 2); break;
                case PM.AmazonSword: Plant(mb, rng, 12, 0.24f, 0.04f, C("2e8a3a"), C("8fd65a"), 0.35f, 1); break;
                case PM.Vallisneria: Plant(mb, rng, 14, 0.34f, 0.012f, C("3a8a2a"), C("9be060"), 0.15f, 0); break;
                case PM.Kelp: Plant(mb, rng, 8, 0.42f, 0.03f, C("6a5a1a"), C("b8a040"), 0.12f, 3); break;
                case PM.RedLudwigia:
                    {
                        for (int s = 0; s < 6; s++)
                        {
                            float a = s / 6f * Mathf.PI * 2, r = 0.02f + (float)rng.NextDouble() * 0.03f;
                            Vector3 b = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                            float h = 0.18f + (float)rng.NextDouble() * 0.12f;
                            mb.Cylinder(b, h, 0.004f, 0.003f, 5, C("7a2a2a"), false);
                            for (int k = 2; k < 9; k++)
                            {
                                float y = h * k / 9f;
                                for (int q = 0; q < 2; q++)
                                {
                                    float la = k * 1.3f + q * Mathf.PI;
                                    Vector3 d = new Vector3(Mathf.Cos(la), 0.3f, Mathf.Sin(la));
                                    Leaf(mb, b + Vector3.up * y, d, 0.035f, 0.012f, Color32.Lerp(C("a8323a"), C("ff7050"), k / 9f));
                                }
                            }
                        }
                        break;
                    }
                case PM.MossBall:
                    Fuzzy(mb, new Vector3(0, 0.035f, 0), 0.038f, C("2f6b26"), C("5fae3a"), rng, 0.8f);
                    break;
                case PM.CarpetGrass:
                    {
                        mb.Box(new Vector3(0, 0.005f, 0), new Vector3(0.2f, 0.01f, 0.14f), C("3d6b2a"));
                        for (int i = 0; i < 160; i++)
                        {
                            Vector3 b = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.2f, 0.008f,
                                ((float)rng.NextDouble() - 0.5f) * 0.14f);
                            Vector3 d = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, 1,
                                ((float)rng.NextDouble() - 0.5f) * 0.6f).normalized;
                            Leaf(mb, b, d, 0.02f + (float)rng.NextDouble() * 0.015f, 0.004f,
                                Color32.Lerp(C("4a9a32"), C("9ee070"), (float)rng.NextDouble()));
                        }
                        break;
                    }
                case PM.PlasticPlant:
                    Plant(mb, rng, 8, 0.18f, 0.03f, C("10c040"), C("60ff60"), 0.4f, 1);
                    mb.Cylinder(Vector3.zero, 0.02f, 0.035f, 0.03f, 10, C("ff40a0"));
                    break;
                case PM.CactusPlant:
                    {
                        Color32 g = C("3c9a46");
                        mb.Capsule(new Vector3(0, 0.1f, 0), 0.2f, 0.035f, g, 12);
                        mb.Push(new Vector3(0.05f, 0.1f, 0), Quaternion.Euler(0, 0, -50));
                        mb.Capsule(new Vector3(0, 0.03f, 0), 0.08f, 0.02f, g, 10);
                        mb.Pop();
                        mb.Push(new Vector3(-0.05f, 0.13f, 0), Quaternion.Euler(0, 0, 50));
                        mb.Capsule(new Vector3(0, 0.03f, 0), 0.07f, 0.018f, g, 10);
                        mb.Pop();
                        mb.Sphere(new Vector3(0, 0.205f, 0), 0.015f, C("ff5aa0"), 5, 8);
                        mb.Cylinder(Vector3.zero, 0.04f, 0.05f, 0.06f, 14, C("c86a3a"));
                        break;
                    }
                case PM.SeaFan:
                    {
                        Color32 a = C("7a2fb0"), b2 = C("d080ff");
                        Branch(mb, Vector3.zero, Vector3.up, 0.12f, 0.008f, 4, rng, a, b2, true);
                        break;
                    }
                case PM.Staghorn:
                    Branch(mb, Vector3.zero, Vector3.up, 0.1f, 0.016f, 4, rng, C("e0608a"), C("ffb0c8"), false);
                    break;
                case PM.BrainCoral:
                    {
                        int start = mb.VertCount;
                        mb.Sphere(new Vector3(0, 0.02f, 0), new Vector3(0.09f, 0.07f, 0.09f), 14, 20, C("b8a040"));
                        for (int i = start; i < mb.V.Count; i++)
                        {
                            Vector3 p = mb.V[i];
                            float w = Mathf.Sin(p.x * 160f + Mathf.Sin(p.z * 90f) * 2f);
                            mb.V[i] = p + mb.N[i] * w * 0.004f;
                            mb.C[i] = w > 0.3f ? C("d8c070") : C("8a7a30");
                            if (mb.V[i].y < 0) mb.V[i] = new Vector3(mb.V[i].x, 0, mb.V[i].z);
                        }
                        break;
                    }
                case PM.Anemone:
                    {
                        mb.Cylinder(Vector3.zero, 0.03f, 0.05f, 0.045f, 14, C("b0405a"));
                        for (int i = 0; i < 40; i++)
                        {
                            float a = (float)rng.NextDouble() * Mathf.PI * 2, r = (float)rng.NextDouble() * 0.04f;
                            Vector3 b = new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r);
                            Vector3 d = new Vector3(Mathf.Cos(a) * r * 8f, 1, Mathf.Sin(a) * r * 8f).normalized;
                            var path = new List<Vector3>();
                            var rad = new List<float>();
                            for (int k = 0; k <= 4; k++)
                            {
                                path.Add(b + d * k * 0.022f + new Vector3(Mathf.Sin(k + i) * 0.004f, 0, 0));
                                rad.Add(Mathf.Lerp(0.006f, 0.004f, k / 4f));
                            }
                            var cols = new List<Color32>();
                            for (int k = 0; k <= 4; k++) cols.Add(k == 4 ? G("ff9ad0") : C("e06aa0"));
                            mb.Tube(path, rad, 5, C("e06aa0"), true, cols);
                        }
                        break;
                    }
                case PM.MushroomCoral:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 1.3f;
                        Vector3 b = new Vector3(Mathf.Cos(a) * 0.05f * (i > 0 ? 1 : 0), 0.008f * i, Mathf.Sin(a) * 0.05f * (i > 0 ? 1 : 0));
                        mb.Cylinder(b, 0.012f, 0.035f, 0.04f, 16, i % 2 == 0 ? G("40e0c0") : G("ff7ae0"));
                        mb.Sphere(b + new Vector3(0, 0.012f, 0), 0.008f, C("2a6a5a"), 4, 6);
                    }
                    break;

                // ===================================================== rocks / wood
                case PM.LavaRock: Rock(mb, Vector3.zero, new Vector3(0.12f, 0.08f, 0.1f), C("4a3a3a"), C("2a2020"), rng, 0.35f); break;
                case PM.LiveRock:
                    Rock(mb, Vector3.zero, new Vector3(0.14f, 0.09f, 0.12f), C("b07a6a"), C("6a4a5a"), rng, 0.3f);
                    for (int i = 0; i < 6; i++)
                        mb.Sphere(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.12f, 0.07f, ((float)rng.NextDouble() - 0.5f) * 0.1f),
                            0.01f, G("ff60a0"), 4, 6);
                    break;
                case PM.RiverStone:
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 p = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.12f, 0, ((float)rng.NextDouble() - 0.5f) * 0.08f);
                        float s = 0.025f + (float)rng.NextDouble() * 0.02f;
                        mb.Sphere(p + Vector3.up * s * 0.4f, new Vector3(s * 1.3f, s * 0.6f, s), 6, 10,
                            Color32.Lerp(C("8a8a80"), C("c8c0b0"), (float)rng.NextDouble()));
                    }
                    break;
                case PM.SlateStack:
                    {
                        float y = 0;
                        for (int i = 0; i < 5; i++)
                        {
                            float w = 0.16f - i * 0.02f;
                            mb.Push(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.02f, y, 0),
                                Quaternion.Euler(0, (float)rng.NextDouble() * 40 - 20, 0));
                            mb.RoundBox(new Vector3(0, 0.0125f, 0), new Vector3(w, 0.025f, w * 0.7f), 0.006f,
                                Color32.Lerp(C("3a4048"), C("5a626a"), (float)rng.NextDouble()), 1);
                            mb.Pop();
                            y += 0.025f;
                            if (i == 1) y += 0.03f; // cave gap
                        }
                        mb.Box(new Vector3(-0.06f, 0.04f, 0), new Vector3(0.02f, 0.03f, 0.06f), C("3a4048"));
                        mb.Box(new Vector3(0.06f, 0.04f, 0), new Vector3(0.02f, 0.03f, 0.06f), C("3a4048"));
                        break;
                    }
                case PM.ArchRock:
                    {
                        var path = new List<Vector3>();
                        var rad = new List<float>();
                        for (int i = 0; i <= 12; i++)
                        {
                            float a = i / 12f * Mathf.PI;
                            path.Add(new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.12f, 0));
                            rad.Add(0.035f + 0.008f * Mathf.Sin(i * 1.7f));
                        }
                        int s0 = mb.VertCount;
                        mb.Tube(path, rad, 10, C("8a7a68"));
                        Roughen(mb, s0, 0.008f, rng, C("6a5a48"), C("a89a80"));
                        break;
                    }
                case PM.Driftwood:
                case PM.Spiderwood:
                    {
                        Color32 a = m == PM.Driftwood ? C("6a4a2a") : C("3a2a1e"), b2 = m == PM.Driftwood ? C("a07850") : C("6a5040");
                        Branch(mb, new Vector3(0, 0.01f, 0), new Vector3(0.5f, 0.8f, 0.1f).normalized, m == PM.Driftwood ? 0.12f : 0.1f,
                            m == PM.Driftwood ? 0.02f : 0.012f, m == PM.Driftwood ? 3 : 4, rng, a, b2, false);
                        mb.Push(Vector3.zero, Quaternion.Euler(0, 0, 80));
                        mb.Cylinder(new Vector3(0, -0.1f, 0), 0.2f, 0.022f, 0.016f, 8, a);
                        mb.Pop();
                        break;
                    }

                // ===================================================== ornaments
                case PM.Castle:
                    {
                        Color32 s = C("d8c8a0"), d = C("b0a078"), roof = C("c04040");
                        mb.Box(new Vector3(0, 0.05f, 0), new Vector3(0.16f, 0.1f, 0.1f), s);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            mb.Cylinder(new Vector3(i * 0.08f, 0, 0.05f), 0.16f, 0.03f, 0.03f, 12, s);
                            mb.Cone(new Vector3(i * 0.08f, 0.16f, 0.05f), 0.07f, 0.036f, 12, roof);
                            mb.Cylinder(new Vector3(i * 0.08f, 0, -0.05f), 0.13f, 0.026f, 0.026f, 12, s);
                            mb.Cone(new Vector3(i * 0.08f, 0.13f, -0.05f), 0.06f, 0.032f, 12, roof);
                        }
                        mb.Cylinder(new Vector3(0, 0.1f, 0), 0.1f, 0.035f, 0.035f, 12, s);
                        mb.Cone(new Vector3(0, 0.2f, 0), 0.09f, 0.042f, 12, roof);
                        mb.Box(new Vector3(0.001f, 0.3f, 0), new Vector3(0.002f, 0.04f, 0.002f), C("444444"));
                        mb.QuadFace(new Vector3(0, 0.32f, 0), new Vector3(0, 0.32f, 0.03f), new Vector3(0, 0.3f, 0.03f),
                            new Vector3(0, 0.3f, 0), C("ffd040"), true);
                        mb.Box(new Vector3(0, 0.03f, 0.051f), new Vector3(0.04f, 0.06f, 0.004f), C("3a2a1a"));
                        for (int i = 0; i < 5; i++)
                            mb.Box(new Vector3(-0.06f + i * 0.03f, 0.107f, 0.045f), new Vector3(0.015f, 0.015f, 0.012f), d);
                        break;
                    }
                case PM.ShipWreck:
                    {
                        Color32 w = C("6a4428"), w2 = C("8a5a34");
                        mb.Push(new Vector3(0, 0.0f, 0), Quaternion.Euler(0, 0, 18));
                        var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.05f, 0.01f), new Vector2(0.07f, 0.05f),
                            new Vector2(0.075f, 0.09f) };
                        mb.Push(new Vector3(0, 0.01f, 0), Quaternion.identity, new Vector3(1f, 1f, 2.6f));
                        mb.Lathe(prof, 16, w);
                        mb.Pop();
                        // deck
                        mb.Box(new Vector3(0, 0.085f, 0), new Vector3(0.13f, 0.008f, 0.34f), w2);
                        for (int i = -3; i <= 3; i++) mb.Box(new Vector3(0, 0.09f, i * 0.045f), new Vector3(0.13f, 0.002f, 0.004f), w);
                        // broken mast
                        mb.Push(new Vector3(0, 0.09f, 0.04f), Quaternion.Euler(-15, 0, 10));
                        mb.Cylinder(Vector3.zero, 0.22f, 0.008f, 0.006f, 8, w);
                        mb.Box(new Vector3(0, 0.16f, 0), new Vector3(0.12f, 0.006f, 0.006f), w);
                        mb.QuadFace(new Vector3(-0.05f, 0.155f, 0.002f), new Vector3(0.05f, 0.155f, 0.002f),
                            new Vector3(0.04f, 0.07f, 0.03f), new Vector3(-0.045f, 0.08f, 0.02f), C("d8ccb0"), true);
                        mb.Pop();
                        // hole
                        mb.Sphere(new Vector3(0.068f, 0.05f, -0.05f), new Vector3(0.012f, 0.03f, 0.04f), 6, 8, C("1a1008"));
                        mb.Pop();
                        mb.Sphere(new Vector3(0.1f, 0.01f, 0.12f), 0.012f, C("2a2a2a"), 5, 8); // cannon ball
                        break;
                    }
                case PM.TreasureChest:
                    {
                        Color32 w = C("7a4a24"), gold = C("ffc830");
                        mb.Box(new Vector3(0, 0.035f, 0), new Vector3(0.12f, 0.07f, 0.08f), w);
                        if (!skipLid) // (in a placed chest the lid is a separate, hinged part: ChestView)
                        {
                            mb.Push(new Vector3(0, 0.07f, -0.04f), Quaternion.Euler(-35, 0, 0));
                            mb.Push(new Vector3(0, 0, 0.04f), Quaternion.Euler(0, 0, 90), new Vector3(1, 1, 1));
                            mb.Cylinder(new Vector3(0, -0.06f, 0), 0.12f, 0.04f, 0.04f, 12, w, true, 1);
                            mb.Pop();
                            mb.Pop();
                        }
                        // the dark inside under the coins
                        else mb.Box(new Vector3(0, 0.0695f, 0), new Vector3(0.116f, 0.001f, 0.076f), C("3a2210"));
                        mb.Box(new Vector3(-0.045f, 0.035f, 0.041f), new Vector3(0.01f, 0.07f, 0.002f), gold);
                        mb.Box(new Vector3(0.045f, 0.035f, 0.041f), new Vector3(0.01f, 0.07f, 0.002f), gold);
                        mb.Box(new Vector3(0, 0.06f, 0.042f), new Vector3(0.016f, 0.02f, 0.004f), gold);
                        for (int i = 0; i < 18; i++)
                            mb.Cylinder(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.1f, 0.068f + (float)rng.NextDouble() * 0.012f,
                                ((float)rng.NextDouble() - 0.5f) * 0.06f), 0.003f, 0.009f, 0.009f, 8, G("ffd040"));
                        mb.Sphere(new Vector3(0.02f, 0.08f, 0.0f), 0.012f, G("ff3060"), 5, 8);
                        break;
                    }
                case PM.Diver:
                    {
                        Color32 suit = C("c89030"), brass = C("e0b040"), glass = C("203040");
                        mb.Cylinder(new Vector3(-0.02f, 0, 0), 0.07f, 0.016f, 0.018f, 10, suit);
                        mb.Cylinder(new Vector3(0.02f, 0, 0), 0.07f, 0.016f, 0.018f, 10, suit);
                        mb.Box(new Vector3(-0.02f, 0.008f, 0.008f), new Vector3(0.024f, 0.016f, 0.04f), C("333333"));
                        mb.Box(new Vector3(0.02f, 0.008f, 0.008f), new Vector3(0.024f, 0.016f, 0.04f), C("333333"));
                        mb.RoundBox(new Vector3(0, 0.11f, 0), new Vector3(0.07f, 0.08f, 0.05f), 0.02f, suit);
                        mb.Sphere(new Vector3(0, 0.18f, 0), 0.038f, brass, 10, 14);
                        mb.Disc(new Vector3(0, 0.18f, 0.037f), 0.02f, 14, Vector3.forward, glass);
                        mb.Torus(new Vector3(0, 0.18f, 0.036f), 0.021f, 0.004f, 14, 4, brass);
                        mb.Push(new Vector3(0, 0.18f, 0.036f), Quaternion.Euler(90, 0, 0));
                        mb.Torus(Vector3.zero, 0.021f, 0.004f, 14, 4, brass);
                        mb.Pop();
                        mb.Cylinder(new Vector3(-0.05f, 0.08f, 0), 0.06f, 0.012f, 0.012f, 8, suit);
                        mb.Cylinder(new Vector3(0.05f, 0.08f, 0), 0.06f, 0.012f, 0.012f, 8, suit);
                        mb.Cylinder(new Vector3(0, 0.1f, -0.035f), 0.07f, 0.018f, 0.018f, 10, C("8a8a8a"));
                        break;
                    }
                case PM.Skull:
                    {
                        Color32 b = C("ece4cc");
                        mb.Sphere(new Vector3(0, 0.05f, 0), new Vector3(0.045f, 0.042f, 0.05f), 10, 14, b);
                        mb.RoundBox(new Vector3(0, 0.018f, 0.025f), new Vector3(0.05f, 0.03f, 0.04f), 0.01f, b, 2);
                        mb.Sphere(new Vector3(-0.017f, 0.052f, 0.04f), 0.013f, C("201810"), 6, 8);
                        mb.Sphere(new Vector3(0.017f, 0.052f, 0.04f), 0.013f, C("201810"), 6, 8);
                        mb.Sphere(new Vector3(0, 0.035f, 0.05f), new Vector3(0.006f, 0.008f, 0.004f), 4, 6, C("201810"));
                        for (int i = 0; i < 6; i++)
                            mb.Box(new Vector3(-0.014f + i * 0.0056f, 0.015f, 0.046f), new Vector3(0.0045f, 0.008f, 0.003f), C("fff8e0"));
                        break;
                    }
                case PM.RubberDuck:
                    {
                        Color32 y = C("ffd21a");
                        mb.Sphere(new Vector3(0, 0.03f, 0), new Vector3(0.045f, 0.03f, 0.055f), 10, 14, y);
                        mb.Sphere(new Vector3(0, 0.07f, 0.025f), 0.027f, y, 10, 14);
                        mb.Sphere(new Vector3(0, 0.065f, 0.052f), new Vector3(0.016f, 0.006f, 0.014f), 5, 8, C("ff7a10"));
                        mb.Sphere(new Vector3(-0.014f, 0.078f, 0.045f), 0.005f, C("111111"), 4, 6);
                        mb.Sphere(new Vector3(0.014f, 0.078f, 0.045f), 0.005f, C("111111"), 4, 6);
                        mb.Cone(new Vector3(0, 0.03f, -0.05f), 0.03f, 0.015f, 6, y);
                        break;
                    }
                case PM.Toilet:
                    {
                        Color32 w = C("f4f4f0");
                        mb.Cylinder(Vector3.zero, 0.05f, 0.025f, 0.035f, 14, w);
                        mb.Push(new Vector3(0, 0.05f, 0.01f), Quaternion.identity, new Vector3(1f, 1f, 1.3f));
                        mb.Torus(Vector3.zero, 0.035f, 0.01f, 18, 6, w);
                        mb.Disc(new Vector3(0, -0.005f, 0), 0.03f, 16, Vector3.up, C("6ab0d0"));
                        mb.Pop();
                        mb.RoundBox(new Vector3(0, 0.09f, -0.045f), new Vector3(0.08f, 0.08f, 0.03f), 0.008f, w, 2);
                        mb.Box(new Vector3(0.03f, 0.12f, -0.028f), new Vector3(0.012f, 0.004f, 0.004f), C("c0c0c8"));
                        mb.Push(new Vector3(0, 0.06f, -0.04f), Quaternion.Euler(-80, 0, 0), new Vector3(1, 1, 1.3f));
                        mb.Cylinder(Vector3.zero, 0.006f, 0.045f, 0.045f, 16, C("e0e0e0"));
                        mb.Pop();
                        break;
                    }
                case PM.PineappleHouse:
                    {
                        int s0 = mb.VertCount;
                        mb.Sphere(new Vector3(0, 0.09f, 0), new Vector3(0.07f, 0.09f, 0.07f), 14, 18, C("f0a020"));
                        for (int i = s0; i < mb.V.Count; i++)
                        {
                            Vector3 p = mb.V[i];
                            float a = Mathf.Atan2(p.z, p.x);
                            float d = Mathf.Sin(a * 9f + p.y * 90f) * Mathf.Sin(a * 9f - p.y * 90f);
                            mb.C[i] = d > 0.2f ? C("c07010") : C("f8b030");
                        }
                        for (int i = 0; i < 9; i++)
                        {
                            float a = i / 9f * Mathf.PI * 2;
                            Leaf(mb, new Vector3(0, 0.17f, 0), new Vector3(Mathf.Cos(a) * 0.5f, 1, Mathf.Sin(a) * 0.5f).normalized,
                                0.09f + (i % 3) * 0.02f, 0.016f, C("3aa040"));
                        }
                        mb.Box(new Vector3(0, 0.04f, 0.066f), new Vector3(0.035f, 0.06f, 0.01f), C("4a90c0"));
                        mb.Disc(new Vector3(0.035f, 0.11f, 0.06f), 0.014f, 12, new Vector3(0.4f, 0, 1).normalized, C("80d0ff"));
                        mb.Torus(new Vector3(-0.04f, 0.1f, 0.058f), 0.014f, 0.003f, 12, 4, C("808890"));
                        break;
                    }
                case PM.Moai:
                    {
                        Color32 s = C("7a7a72");
                        mb.RoundBox(new Vector3(0, 0.1f, 0), new Vector3(0.08f, 0.2f, 0.07f), 0.015f, s, 2);
                        mb.RoundBox(new Vector3(0, 0.13f, 0.04f), new Vector3(0.025f, 0.06f, 0.025f), 0.008f, s, 1);
                        mb.Box(new Vector3(0, 0.165f, 0.033f), new Vector3(0.07f, 0.015f, 0.012f), Mats.Shade(s, 0.8f));
                        mb.Box(new Vector3(0, 0.07f, 0.036f), new Vector3(0.04f, 0.008f, 0.006f), Mats.Shade(s, 0.6f));
                        mb.Box(new Vector3(0, 0.2f, 0), new Vector3(0.082f, 0.02f, 0.072f), C("a04a3a"));
                        break;
                    }
                case PM.Gnome:
                    {
                        mb.Cylinder(Vector3.zero, 0.06f, 0.03f, 0.022f, 12, C("3060c0"));
                        mb.Sphere(new Vector3(0, 0.075f, 0), 0.022f, C("f0c0a0"), 8, 10);
                        mb.Sphere(new Vector3(0, 0.072f, 0.02f), 0.008f, C("f09080"), 5, 6);
                        mb.Cone(new Vector3(0, 0.05f, 0.012f), 0.035f, 0.02f, 10, C("f4f4f4"));
                        mb.Push(new Vector3(0, 0.085f, 0), Quaternion.Euler(-10, 0, 0));
                        mb.Cone(Vector3.zero, 0.07f, 0.024f, 12, C("d02a2a"));
                        mb.Pop();
                        break;
                    }
                case PM.Columns:
                    {
                        Color32 m2 = C("e8e2d4");
                        mb.Box(new Vector3(0, 0.01f, 0), new Vector3(0.2f, 0.02f, 0.06f), m2);
                        mb.Cylinder(new Vector3(-0.07f, 0.02f, 0), 0.16f, 0.018f, 0.016f, 12, m2);
                        mb.Cylinder(new Vector3(0.07f, 0.02f, 0), 0.1f, 0.018f, 0.016f, 12, m2);
                        mb.Box(new Vector3(-0.07f, 0.185f, 0), new Vector3(0.05f, 0.012f, 0.05f), m2);
                        mb.Push(new Vector3(0.03f, 0.02f, 0.05f), Quaternion.Euler(0, 30, 90));
                        mb.Cylinder(Vector3.zero, 0.08f, 0.017f, 0.017f, 12, m2);
                        mb.Pop();
                        break;
                    }
                case PM.Lighthouse:
                    {
                        for (int i = 0; i < 5; i++)
                            mb.Cylinder(new Vector3(0, i * 0.04f, 0), 0.04f, 0.045f - i * 0.004f, 0.041f - i * 0.004f, 14,
                                i % 2 == 0 ? C("f0f0f0")
                                    : C("d02a2a"));
                        mb.Cylinder(new Vector3(0, 0.2f, 0), 0.035f, 0.027f, 0.027f, 12, G("fff0a0"));
                        mb.Cone(new Vector3(0, 0.235f, 0), 0.04f, 0.035f, 12, C("303030"));
                        mb.Torus(new Vector3(0, 0.2f, 0), 0.032f, 0.003f, 14, 4, C("303030"));
                        break;
                    }
                case PM.Volcano:
                    {
                        var prof = new List<Vector2> { new Vector2(0.12f, 0), new Vector2(0.09f, 0.05f), new Vector2(0.05f, 0.12f),
                            new Vector2(0.03f, 0.15f), new Vector2(0.02f, 0.14f) };
                        int s0 = mb.VertCount;
                        mb.Lathe(prof, 18, C("4a3030"));
                        Roughen(mb, s0, 0.006f, rng, C("3a2424"), C("5a3a34"));
                        for (int i = s0; i < mb.V.Count; i++) if (mb.V[i].y > 0.1f)
                            mb.C[i] = Color32.Lerp(mb.C[i], G("ff6020"), (mb.V[i].y - 0.1f) / 0.05f);
                        mb.Disc(new Vector3(0, 0.14f, 0), 0.022f, 12, Vector3.up, G("ffa020"));
                        break;
                    }
                case PM.TinySofa:
                    {
                        Color32 f = C("c04a6a");
                        mb.RoundBox(new Vector3(0, 0.025f, 0), new Vector3(0.16f, 0.03f, 0.07f), 0.01f, f, 2);
                        mb.RoundBox(new Vector3(0, 0.06f, -0.028f), new Vector3(0.16f, 0.06f, 0.018f), 0.008f, f, 2);
                        mb.RoundBox(new Vector3(-0.075f, 0.045f, 0), new Vector3(0.018f, 0.05f, 0.07f), 0.008f, f, 2);
                        mb.RoundBox(new Vector3(0.075f, 0.045f, 0), new Vector3(0.018f, 0.05f, 0.07f), 0.008f, f, 2);
                        mb.RoundBox(new Vector3(-0.035f, 0.045f, 0.005f), new Vector3(0.065f, 0.015f, 0.055f), 0.006f, Mats.Shade(f, 1.15f),
                            2);
                        mb.RoundBox(new Vector3(0.035f, 0.045f, 0.005f), new Vector3(0.065f, 0.015f, 0.055f), 0.006f, Mats.Shade(f, 1.15f),
                            2);
                        for (int i = 0; i < 4; i++)
                            mb.Cylinder(new Vector3((i % 2 == 0 ? -1 : 1) * 0.07f, 0, (i < 2 ? -1 : 1) * 0.025f), 0.012f, 0.005f, 0.004f, 6,
                                C("4a3020"));
                        break;
                    }
                case PM.DoNotTapSign:
                    {
                        mb.Cylinder(Vector3.zero, 0.12f, 0.005f, 0.005f, 6, C("8a6a4a"));
                        mb.Box(new Vector3(0, 0.12f, 0.006f), new Vector3(0.12f, 0.06f, 0.008f), C("fff4d0"));
                        mb.Box(new Vector3(0, 0.12f, 0.0105f), new Vector3(0.1f, 0.012f, 0.001f), C("d02020"));
                        mb.Box(new Vector3(0, 0.1f, 0.0105f), new Vector3(0.07f, 0.006f, 0.001f), C("202020"));
                        mb.Box(new Vector3(0, 0.14f, 0.0105f), new Vector3(0.06f, 0.006f, 0.001f), C("202020"));
                        break;
                    }
                case PM.GoldStatue:
                    {
                        Color32 g = C("ffc830");
                        mb.Cylinder(Vector3.zero, 0.04f, 0.05f, 0.045f, 16, C("2a2a2a"));
                        mb.Push(new Vector3(0, 0.12f, 0), Quaternion.Euler(-60, 0, 0), Vector3.one * 0.18f);
                        var fs = FishDB.ByName("Goldfish") ?? FishDB.Get(0);
                        var fishMesh = FishArt.Get(fs).mesh;
                        mb.Pop();
                        mb.Append(fishMesh, Matrix4x4.TRS(new Vector3(0, 0.12f, 0), Quaternion.Euler(-60, 0, 0), Vector3.one * 0.18f), g,
                            0);
                        mb.Cylinder(new Vector3(0, 0.04f, 0), 0.03f, 0.012f, 0.012f, 8, g);
                        break;
                    }
                case PM.UFO:
                    {
                        mb.Push(new Vector3(0, 0.03f, 0), Quaternion.Euler(20, 0, 8));
                        mb.Sphere(Vector3.zero, new Vector3(0.12f, 0.025f, 0.12f), 10, 20, C("b0b8c8"));
                        mb.Sphere(new Vector3(0, 0.025f, 0), new Vector3(0.05f, 0.04f, 0.05f), 8, 14, C("80f0c0"));
                        for (int i = 0; i < 10; i++)
                        {
                            float a = i / 10f * Mathf.PI * 2;
                            mb.Sphere(new Vector3(Mathf.Cos(a) * 0.1f, -0.004f, Mathf.Sin(a) * 0.1f), 0.008f, i % 2 == 0 ? G("ff40c0")
                                : G("40ffd0"), 4, 6);
                        }
                        mb.Pop();
                        break;
                    }
                case PM.SunkenCar:
                    {
                        Color32 p = C("3aa0c8"), dark = C("202428");
                        mb.Push(Vector3.zero, Quaternion.Euler(0, 0, 8));
                        mb.RoundBox(new Vector3(0, 0.05f, 0), new Vector3(0.3f, 0.07f, 0.14f), 0.025f, p, 2);
                        mb.RoundBox(new Vector3(-0.02f, 0.1f, 0), new Vector3(0.16f, 0.06f, 0.12f), 0.02f, p, 2);
                        mb.Box(new Vector3(-0.02f, 0.1f, 0.061f), new Vector3(0.13f, 0.04f, 0.002f), C("204050"));
                        mb.Box(new Vector3(-0.02f, 0.1f, -0.061f), new Vector3(0.13f, 0.04f, 0.002f), C("204050"));
                        for (int i = 0; i < 4; i++)
                        {
                            mb.Push(new Vector3((i % 2 == 0 ? -1 : 1) * 0.09f, 0.025f, (i < 2 ? -1 : 1) * 0.07f),
                                Quaternion.Euler(90, 0, 0));
                            mb.Cylinder(new Vector3(0, -0.012f, 0), 0.024f, 0.028f, 0.028f, 12, dark);
                            mb.Pop();
                        }
                        mb.Box(new Vector3(0.151f, 0.05f, 0.04f), new Vector3(0.004f, 0.015f, 0.025f), C("fff0c0"));
                        mb.Box(new Vector3(0.151f, 0.05f, -0.04f), new Vector3(0.004f, 0.015f, 0.025f), C("fff0c0"));
                        mb.Pop();
                        break;
                    }
                case PM.Bathtub:
                    {
                        Color32 w = C("f4f0ea");
                        var prof = new List<Vector2> { new Vector2(0.001f, 0.02f), new Vector2(0.05f, 0.022f), new Vector2(0.065f, 0.06f),
                            new Vector2(0.068f, 0.08f), new Vector2(0.06f, 0.082f), new Vector2(0.055f, 0.04f),
                            new Vector2(0.001f, 0.035f) };
                        mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1.9f, 1f, 1f));
                        mb.Lathe(prof, 20, w);
                        mb.Pop();
                        for (int i = 0; i < 4; i++)
                            mb.Sphere(new Vector3((i % 2 == 0 ? -1 : 1) * 0.09f, 0.01f, (i < 2 ? -1 : 1) * 0.035f), 0.012f, C("d0a030"), 5,
                                6);
                        mb.Cylinder(new Vector3(0.12f, 0.08f, 0), 0.04f, 0.004f, 0.004f, 6, C("c0c0c8"));
                        break;
                    }
                case PM.GameConsole:
                    {
                        mb.RoundBox(new Vector3(0, 0.02f, 0), new Vector3(0.16f, 0.04f, 0.1f), 0.01f, C("2a2a34"), 2);
                        mb.Box(new Vector3(-0.04f, 0.041f, 0.01f), new Vector3(0.05f, 0.002f, 0.04f), C("4a4a5a"));
                        mb.Sphere(new Vector3(0.04f, 0.042f, 0.02f), 0.007f, G("ff3050"), 4, 6);
                        mb.Sphere(new Vector3(0.055f, 0.042f, 0.005f), 0.007f, G("30a0ff"), 4, 6);
                        mb.Box(new Vector3(0, 0.02f, 0.051f), new Vector3(0.02f, 0.004f, 0.002f), G("40ff60"));
                        var cable = new List<Vector3> { new Vector3(0.06f, 0.02f, -0.05f), new Vector3(0.1f, 0.005f, -0.08f),
                            new Vector3(0.14f, 0.005f, -0.02f) };
                        mb.Tube(cable, new List<float> { 0.004f, 0.004f, 0.004f }, 4, C("111111"));
                        mb.RoundBox(new Vector3(0.15f, 0.008f, 0.0f), new Vector3(0.06f, 0.016f, 0.035f), 0.008f, C("2a2a34"), 2);
                        break;
                    }
                case PM.Tombstone:
                    {
                        Color32 s = C("8a8f96");
                        mb.RoundBox(new Vector3(0, 0.07f, 0), new Vector3(0.09f, 0.14f, 0.025f), 0.02f, s, 2);
                        mb.Box(new Vector3(0, 0.1f, 0.013f), new Vector3(0.05f, 0.008f, 0.002f), C("4a4f56"));
                        mb.Box(new Vector3(0, 0.11f, 0.013f), new Vector3(0.008f, 0.04f, 0.002f), C("4a4f56"));
                        mb.Box(new Vector3(0, 0.005f, 0.03f), new Vector3(0.1f, 0.01f, 0.06f), C("5a4a3a"));
                        break;
                    }
                case PM.CreepyDoll:
                    {
                        mb.RoundBox(new Vector3(0, 0.04f, 0), new Vector3(0.05f, 0.06f, 0.03f), 0.012f, C("a05a7a"), 2);
                        mb.Sphere(new Vector3(0, 0.095f, 0), 0.032f, C("f0e0d8"), 10, 12);
                        mb.Sphere(new Vector3(-0.012f, 0.1f, 0.026f), 0.009f, C("101010"), 5, 6);
                        mb.Sphere(new Vector3(0.012f, 0.1f, 0.026f), 0.009f, C("101010"), 5, 6);
                        mb.Sphere(new Vector3(-0.012f, 0.1f, 0.033f), 0.0025f, G("ff2020"), 3, 4);
                        mb.Sphere(new Vector3(0.012f, 0.1f, 0.033f), 0.0025f, G("ff2020"), 3, 4);
                        mb.Box(new Vector3(0, 0.082f, 0.03f), new Vector3(0.02f, 0.002f, 0.002f), C("701010"));
                        for (int i = 0; i < 10; i++)
                        {
                            float a = i / 10f * Mathf.PI;
                            mb.Cylinder(new Vector3(Mathf.Cos(a) * 0.03f, 0.06f, -0.01f + Mathf.Sin(a) * 0.01f), 0.06f, 0.006f, 0.004f, 4,
                                C("3a2010"), false);
                        }
                        mb.Cylinder(new Vector3(-0.015f, 0, 0), 0.015f, 0.008f, 0.008f, 6, C("f0e0d8"));
                        mb.Cylinder(new Vector3(0.015f, 0, 0), 0.015f, 0.008f, 0.008f, 6, C("f0e0d8"));
                        break;
                    }

                // ===================================================== misc
                case PM.Boot:
                    {
                        Color32 lea = C("5a3a22"), sole = C("2a2018");
                        mb.RoundBox(new Vector3(0, 0.03f, 0.04f), new Vector3(0.1f, 0.06f, 0.24f), 0.025f, lea);
                        mb.RoundBox(new Vector3(0, 0.12f, -0.04f), new Vector3(0.1f, 0.2f, 0.1f), 0.03f, lea);
                        mb.Box(new Vector3(0, 0.005f, 0.03f), new Vector3(0.11f, 0.012f, 0.27f), sole);
                        mb.Torus(new Vector3(0, 0.22f, -0.04f), 0.045f, 0.008f, 10, 5, sole);
                        mb.Box(new Vector3(0, 0.08f, 0.11f), new Vector3(0.06f, 0.004f, 0.02f), C("d8d0b0"));
                        break;
                    }
                case PM.SodaCan:
                    {
                        mb.Cylinder(new Vector3(0, 0, 0), 0.12f, 0.033f, 0.033f, 12, C("e0302a"));
                        mb.Cylinder(new Vector3(0, 0.04f, 0), 0.035f, 0.0335f, 0.0335f, 12, C("f4f4f4"), false);
                        mb.Disc(new Vector3(0, 0.1201f, 0), 0.028f, 12, Vector3.up, C("c0c0c8"));
                        break;
                    }
                case PM.Sock:
                    {
                        var path = new List<Vector3> { new Vector3(0, 0.02f, -0.1f), new Vector3(0, 0.025f, 0),
                            new Vector3(0.02f, 0.03f, 0.08f), new Vector3(0.06f, 0.03f, 0.12f) };
                        mb.Tube(path, new List<float> { 0.03f, 0.03f, 0.03f, 0.028f }, 8, C("f0f0f0"), true,
                            new List<Color32> { C("e04060"), C("f0f0f0"), C("f0f0f0"), C("e04060") });
                        break;
                    }
                case PM.TankBox:
                    {
                        mb.Box(new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.6f, 0.45f), C("b08850"));
                        mb.Box(new Vector3(0, 0.3f, 0.226f), new Vector3(0.5f, 0.3f, 0.002f), C("f4f4f4"));
                        mb.Box(new Vector3(0, 0.33f, 0.228f), new Vector3(0.32f, 0.14f, 0.002f), C("40a8e0"));
                        mb.Box(new Vector3(0, 0.601f, 0), new Vector3(0.9f, 0.002f, 0.08f), C("d8c070"));
                        break;
                    }
                case PM.Package:
                    {
                        Color32 card = C("c89a5a");
                        mb.Box(new Vector3(0, 0.15f, 0), new Vector3(0.4f, 0.3f, 0.3f), card);
                        mb.Box(new Vector3(0, 0.301f, 0), new Vector3(0.4f, 0.002f, 0.06f), C("d8c070"));
                        mb.Box(new Vector3(0, 0.15f, 0.151f), new Vector3(0.18f, 0.1f, 0.002f), C("f4f4f4"));
                        mb.Box(new Vector3(-0.03f, 0.17f, 0.1525f), new Vector3(0.1f, 0.01f, 0.001f), C("2080d0"));
                        mb.Box(new Vector3(-0.02f, 0.14f, 0.1525f), new Vector3(0.12f, 0.006f, 0.001f), C("333333"));
                        mb.Box(new Vector3(0.05f, 0.12f, 0.1525f), new Vector3(0.04f, 0.006f, 0.001f), C("333333"));
                        break;
                    }
                case PM.Bucket:
                    {
                        Color32 b = C("ff7a20");
                        var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.13f, 0), new Vector2(0.16f, 0.3f),
                            new Vector2(0.17f, 0.31f), new Vector2(0.155f, 0.305f), new Vector2(0.125f, 0.02f),
                            new Vector2(0.001f, 0.02f) };
                        mb.Lathe(prof, 24, b);
                        // wire bail: hinged on two ears just under the rim, arcing over the top, with a grip
                        Color32 wire = C("c0c0c8"), grip = C("2a2a30");
                        foreach (int sx in new[] { -1, 1 })
                        {
                            mb.RoundBox(new Vector3(sx * 0.158f, 0.272f, 0), new Vector3(0.016f, 0.045f, 0.03f), 0.006f, b, 1);
                            mb.Cylinder(new Vector3(sx * 0.15f, 0.278f, 0), 0.026f, 0.007f, 0.007f, 8, wire);
                        }
                        mb.Push(new Vector3(0, 0.278f, 0), Quaternion.Euler(-90 + 14, 0, 0)); // leaning back a little, like a resting bail
                        mb.Torus(Vector3.zero, 0.172f, 0.0045f, 22, 5, wire, 0.5f);
                        mb.Push(new Vector3(0, 0, 0.172f), Quaternion.Euler(0, 0, 90));
                        mb.Cylinder(new Vector3(0, -0.045f, 0), 0.09f, 0.011f, 0.011f, 10, grip);
                        mb.Pop();
                        mb.Pop();
                        mb.Box(new Vector3(0, 0.15f, 0.145f), new Vector3(0.12f, 0.05f, 0.01f), C("f4f4f4"));
                        break;
                    }
                case PM.GravelRiver: case PM.GravelSand: case PM.GravelBlack:
                case PM.GravelNeon: case PM.GravelWhite: case PM.GravelSoil:
                case PM.FloorCoral: case PM.FloorCobbles: case PM.FloorRedSand: case PM.FloorLava: case PM.FloorLitter:
                case PM.FloorShells: case PM.FloorSlate:
                case PM.FloorBark: case PM.FloorMarbles: case PM.FloorZen: case PM.FloorGlacier: case PM.FloorGold:
                case PM.TFCoco: case PM.TFDesert: case PM.TFForest: case PM.TFCork: case PM.TFMud: case PM.TFBeech: case PM.TFLeca:
                case PM.FAquaSand: case PM.FGardenSand: case PM.FAquaSoil: case PM.FBrook: case PM.FBlackEarth:
                    {
                        // a plump burlap sack, tied at the top, with a window showing the gravel inside
                        mb.keepFlush = true; // (a floor sample has thousands of faces: comparing them all takes minutes)
                        int fl = FloorOf(m);
                        Color32 sack = C("c8a878"), sackD = C("a8885a");
                        mb.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.24f, 0.15f), 0.06f, sack, 2);
                        mb.Cylinder(new Vector3(0, 0.255f, 0), 0.05f, 0.05f, 0.035f, 10, sackD);
                        mb.Torus(new Vector3(0, 0.255f, 0), 0.04f, 0.009f, 12, 6, C("6a4a2a"));
                        mb.Sphere(new Vector3(0, 0.3f, 0), 0.045f, sack, 6, 8);
                        // a window with a real bit of the floor behind it, and the label band in its colour
                        mb.RoundBox(new Vector3(0, 0.108f, 0.074f), new Vector3(0.196f, 0.134f, 0.016f), 0.012f, C("f4f0e4"), 1);
                        mb.Append(FloorArt.Sample(fl, 0.31f, 0.2f),
                            Matrix4x4.TRS(new Vector3(0, 0.108f, 0.0835f), Quaternion.Euler(90, 0, 0), Vector3.one * 0.55f),
                            new Color32(255, 255, 255, 255));
                        mb.Box(new Vector3(0, 0.19f, 0.076f), new Vector3(0.2f, 0.018f, 0.004f), fl < 6 ? C("2f8fb0")
                            : FloorArt.IsLand(fl) ? C("5a9a3c")
                            : C("e0683a"));
                        break;
                    }
                case PM.FloorMoss: case PM.FloorGrass: case PM.FloorClover: case PM.FloorSeagrass: case PM.TFSphagnum: case PM.TFCarpet:
                case PM.TFPaper:
                    {
                        // a carpet that grew on a jute mat, rolled up like the real ones, with one end lying open
                        mb.keepFlush = true;
                        int fl = FloorOf(m);
                        Color32 jute = C("a88a5c"), juteD = C("7e6440"), strap = C("5a3420"), brass = C("d8b050");
                        var grow = FloorArt.Get(fl).cols;
                        Color32 g0 = FloorArt.IsLand(fl) ? grow[0]
                            : fl == FloorArt.Seagrass ? C("4e9a3e")
                            : fl == FloorArt.Moss ? C("5c8a2c")
                            : fl == FloorArt.Clover ? C("4a9440")
                            : C("62a838");
                        const float W = 0.4f, RR = 0.088f;
                        mb.Push(new Vector3(-W * 0.5f, RR, -0.05f), Quaternion.Euler(0, 0, -90));
                        mb.Cylinder(Vector3.zero, W, RR, RR, 24, jute, true, 1);
                        mb.Pop();
                        foreach (int s in new[] { -1, 1 })
                        {
                            // the spiral on both ends: jute, green, jute, green
                            for (int k = 0; k < 4; k++)
                            {
                                mb.Push(new Vector3(s * (W * 0.5f + 0.001f + k * 0.0012f), RR, -0.05f), Quaternion.Euler(0, 0, 90));
                                mb.Torus(Vector3.zero, 0.016f + k * 0.019f, 0.0085f, 18, 6, k % 2 == 0 ? g0 : juteD, 0.6f);
                                mb.Pop();
                            }
                            mb.Push(new Vector3(s * 0.12f, RR, -0.05f), Quaternion.Euler(0, 0, 90));
                            mb.Torus(Vector3.zero, RR + 0.002f, 0.007f, 26, 6, strap);
                            mb.Pop();
                            mb.RoundBox(new Vector3(s * 0.12f, RR * 2f + 0.004f, -0.05f), new Vector3(0.026f, 0.012f, 0.032f), 0.004f,
                                brass, 1);
                        }
                        mb.RoundBox(new Vector3(0, 0.007f, 0.075f), new Vector3(W, 0.014f, 0.2f), 0.004f, juteD, 1);
                        mb.Append(FloorArt.Sample(fl, 0.42f, 0.2f),
                            Matrix4x4.TRS(new Vector3(0, 0.017f, 0.08f), Quaternion.identity, Vector3.one * 0.92f),
                            new Color32(255, 255, 255, 255));
                        break;
                    }
                case PM.FloorTiles: case PM.FloorPlanks:
                    {
                        // a slatted crate, open at the top, with a laid-out piece of the floor in it
                        mb.keepFlush = true;
                        int fl = m - PM.FloorCoral + FloorArt.Coral;
                        Color32 w0 = C("c89a5e"), w1 = C("b0844c"), iron = C("5a5e68");
                        const float W = 0.42f, H = 0.17f, D = 0.3f;
                        mb.Box(new Vector3(0, H * 0.45f, 0), new Vector3(W - 0.03f, H * 0.86f, D - 0.03f), C("4a3420"));
                        for (int k = 0; k < 3; k++)
                        {
                            float y = 0.03f + k * 0.055f;
                            var c = k % 2 == 0 ? w0 : w1;
                            foreach (int s in new[] { -1, 1 })
                            {
                                mb.RoundBox(new Vector3(0, y, s * (D * 0.5f - 0.008f)), new Vector3(W, 0.044f, 0.016f), 0.004f, c, 1);
                                mb.RoundBox(new Vector3(s * (W * 0.5f - 0.008f), y, 0), new Vector3(0.016f, 0.044f, D - 0.034f), 0.004f, c,
                                    1);
                            }
                        }
                        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                            mb.RoundBox(new Vector3(sx * (W * 0.5f - 0.012f), H * 0.5f, sz * (D * 0.5f - 0.004f)),
                                new Vector3(0.036f, H + 0.01f, 0.016f), 0.004f, iron, 1);
                        mb.Append(FloorArt.Sample(fl, W - 0.036f, D - 0.036f), Matrix4x4.Translate(new Vector3(0, H * 0.94f, 0)),
                            new Color32(255, 255, 255, 255));
                        break;
                    }
                case PM.BackClear: case PM.BackOcean: case PM.BackRocks: case PM.BackMidnight: case PM.BackJungle: case PM.BackSpace:
                case PM.BackSlate: case PM.BackBasalt:
                case PM.BackCanyon: case PM.BackLava: case PM.BackRoots: case PM.BackForest: case PM.BackBranches: case PM.BackBamboo:
                case PM.BackMoss: case PM.BackPlants:
                case PM.BackGrass: case PM.BackWaterfall: case PM.BackSandFall: case PM.BackReef: case PM.BackKelp: case PM.BackMangrove:
                case PM.BackTemple: case PM.BackWreck: case PM.BackIce:
                    mb.keepFlush = true;
                    BackArt.Sample(mb, m - PM.BackClear);
                    break;
                case PM.TWCork: case PM.TWTreeFern: case PM.TWBurrow: case PM.TWLedges: case PM.TWFig: case PM.TWJungle: case PM.TWCoco:
                case PM.TWLost: case PM.TWTermite: case PM.TWPueblo: case PM.TPDesert: case PM.TPRainforest: case PM.TPSavanna:
                    mb.keepFlush = true;
                    BackArt.Sample(mb, m - PM.TWCork + BackArt.Land);
                    break;
                case PM.WLightScreen: case PM.WTealFilm: case PM.WBlackFilm:
                    mb.keepFlush = true;
                    BackArt.Sample(mb, m - PM.WLightScreen + BackArt.LightScreen);
                    break;
                case PM.TableCase:
                    {
                        // a very fancy suitcase: wine-red leather, gold piping, brass corners and latches, monogram plate
                        Color32 lea = C("2e0812"), leaD = C("1a040a"), gold = C("e8c060"), brass = C("c89a40");
                        mb.RoundBox(new Vector3(0, 0.225f, 0), new Vector3(0.62f, 0.42f, 0.15f), 0.03f, lea, 3);
                        mb.RoundBox(new Vector3(0, 0.225f, 0), new Vector3(0.628f, 0.428f, 0.014f), 0.032f, gold, 3); // the split line
                        foreach (var x in new[] { -1f, 1f }) foreach (var y in new[] { 0.025f, 0.425f })
                            foreach (var z in new[] { -1f, 1f })
                                mb.RoundBox(new Vector3(x * 0.295f, y, z * 0.062f), new Vector3(0.05f, 0.05f, 0.04f), 0.012f, brass, 2);
                        foreach (var x in new[] { -0.17f, 0.17f })
                        {
                            mb.RoundBox(new Vector3(x, 0.415f, 0.05f), new Vector3(0.06f, 0.035f, 0.03f), 0.008f, gold, 2);
                            mb.Box(new Vector3(x, 0.405f, 0.067f), new Vector3(0.02f, 0.012f, 0.004f), leaD);
                        }
                        // handle on two gold mounts
                        foreach (var x in new[] { -0.085f, 0.085f })
                            mb.RoundBox(new Vector3(x, 0.44f, 0), new Vector3(0.03f, 0.025f, 0.04f), 0.008f, gold, 2);
                        mb.Push(new Vector3(0, 0.445f, 0), Quaternion.Euler(-90, 0, 0));
                        mb.Torus(Vector3.zero, 0.085f, 0.014f, 14, 6, leaD, 0.5f);
                        mb.Pop();
                        // monogram plate + engraved lines
                        mb.RoundBox(new Vector3(0, 0.25f, 0.077f), new Vector3(0.12f, 0.06f, 0.006f), 0.01f, C("f0d070"), 1);
                        mb.Box(new Vector3(0, 0.26f, 0.0805f), new Vector3(0.07f, 0.008f, 0.002f), C("8a6a20"));
                        mb.Box(new Vector3(0, 0.243f, 0.0805f), new Vector3(0.045f, 0.006f, 0.002f), C("8a6a20"));
                        // luggage tag on a string
                        mb.Push(new Vector3(0.11f, 0.39f, 0.08f), Quaternion.Euler(0, 0, -14));
                        mb.Box(new Vector3(0, -0.04f, 0), new Vector3(0.05f, 0.075f, 0.003f), C("f4ead0"));
                        mb.Box(new Vector3(0, -0.025f, 0.002f), new Vector3(0.034f, 0.006f, 0.002f), C("2f8fb0"));
                        mb.Box(new Vector3(0, 0.01f, 0), new Vector3(0.003f, 0.03f, 0.003f), C("8a7a5a"));
                        mb.Pop();
                        // feet
                        foreach (var x in new[] { -0.22f, 0.22f })
                            mb.Cylinder(new Vector3(x, -0.002f, 0), 0.012f, 0.014f, 0.014f, 8, brass);
                        break;
                    }
                case PM.CleanTable:
                    {
                        // the static part of the unfolded table (legs, lid and lamp are animated children, see CleanTableView)
                        Color32 lea = C("2e0812"), gold = C("e8c060"), brass = C("c89a40");
                        mb.RoundBox(new Vector3(0, 0.84f, 0.02f), new Vector3(1.04f, 0.04f, 0.58f), 0.012f, lea, 2);
                        mb.Box(new Vector3(0, 0.861f, 0.02f), new Vector3(0.96f, 0.004f, 0.5f), C("0c2c1e"));                 // green felt
                        mb.Box(new Vector3(0, 0.846f, -0.271f), new Vector3(1.05f, 0.03f, 0.008f), gold);
                        mb.Box(new Vector3(0, 0.846f, 0.311f), new Vector3(1.05f, 0.03f, 0.008f), gold);
                        foreach (var x in new[] { -0.521f, 0.521f })
                            mb.Box(new Vector3(x, 0.846f, 0.02f), new Vector3(0.008f, 0.03f, 0.59f), gold);
                        // where the halves meet
                        mb.Box(new Vector3(0, 0.8625f, 0.02f), new Vector3(0.006f, 0.003f, 0.5f), gold);
                        // turntable: brass base, wine velvet top
                        mb.Cylinder(new Vector3(0, 0.862f, 0.04f), 0.022f, 0.155f, 0.15f, 28, brass);
                        mb.Cylinder(new Vector3(0, 0.884f, 0.04f), 0.011f, 0.138f, 0.136f, 28, C("3a0614"));
                        mb.Torus(new Vector3(0, 0.884f, 0.04f), 0.145f, 0.005f, 28, 5, gold);
                        // brush caddy, front right
                        mb.RoundBox(new Vector3(0.39f, 0.9f, -0.16f), new Vector3(0.14f, 0.08f, 0.08f), 0.01f, C("1a040a"), 2);
                        for (int i = 0; i < 3; i++)
                        {
                            float x = 0.35f + i * 0.04f;
                            mb.Cylinder(new Vector3(x, 0.92f, -0.16f), 0.11f, 0.008f, 0.007f, 6, C("b07a4a"));
                            mb.Box(new Vector3(x, 1.04f, -0.16f), new Vector3(0.025f, 0.03f, 0.012f), i == 1 ? C("f4f0e4") : C("3a3a44"));
                        }
                        // nameplate
                        mb.RoundBox(new Vector3(0, 0.842f, -0.296f), new Vector3(0.16f, 0.026f, 0.006f), 0.004f, C("f0d070"), 1);
                        break;
                    }
                case PM.Creation:
                    mb.Sphere(new Vector3(0, 0.05f, 0), 0.05f, C("8a8a8a"), 6, 8); // placeholder until the parts arrive
                    break;
                case PM.SaltBag:
                    {
                        mb.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.22f, 0.24f, 0.09f), 0.04f, C("f4f8ff"), 2);
                        mb.Box(new Vector3(0, 0.15f, 0.046f), new Vector3(0.16f, 0.06f, 0.002f), C("2a80d0"));
                        mb.Box(new Vector3(0, 0.07f, 0.046f), new Vector3(0.1f, 0.03f, 0.002f), C("ffd030"));
                        break;
                    }
                case PM.NewPart:
                    {
                        mb.RoundBox(new Vector3(0, 0.04f, 0), new Vector3(0.16f, 0.08f, 0.12f), 0.01f, C("d03030"), 1);
                        mb.Torus(new Vector3(0, 0.09f, 0), 0.03f, 0.008f, 12, 6, C("c0c0c8"));
                        break;
                    }
                case PM.BrokenPart:
                    {
                        mb.RoundBox(new Vector3(0, 0.04f, 0), new Vector3(0.12f, 0.08f, 0.1f), 0.01f, C("5a5a5a"), 1);
                        Cracks(mb, new Vector3(0, 0.04f, 0.051f), rng);
                        break;
                    }
                case PM.FishBag:
                    {
                        mb.Sphere(new Vector3(0, 0.08f, 0), new Vector3(0.08f, 0.09f, 0.08f), 8, 12, C("d0f0ff"));
                        mb.Cone(new Vector3(0, 0.15f, 0), 0.06f, 0.03f, 8, C("d0f0ff"));
                        mb.Torus(new Vector3(0, 0.17f, 0), 0.012f, 0.004f, 8, 4, C("ffd020"));
                        break;
                    }
                // ===================================================== crystals, minerals, shells, corals, rocks
                case PM.Geode:
                    {
                        // half a geode standing on its edge, the purple inside facing the glass (+z)
                        mb.Push(new Vector3(0, 0.062f, 0), Quaternion.Euler(72, 0, 0));
                        int s0 = mb.VertCount;
                        var prof = new List<Vector2>();
                        for (int i = 0; i <= 8; i++)
                        {
                            float a = i / 8f * Mathf.PI * 0.5f;
                            prof.Add(new Vector2(Mathf.Sin(a) * 0.07f, -Mathf.Cos(a) * 0.066f));
                        }
                        prof.Add(new Vector2(0.066f, 0.004f));
                        prof.Add(new Vector2(0.056f, 0.004f));
                        for (int i = 8; i >= 0; i--)
                        {
                            float a = i / 8f * Mathf.PI * 0.5f;
                            prof.Add(new Vector2(Mathf.Sin(a) * 0.056f, -Mathf.Cos(a) * 0.05f));
                        }
                        mb.Lathe(prof, 18, C("6a5a50"));
                        int seed = rng.Next(1000);
                        for (int i = s0; i < mb.V.Count; i++)
                        {
                            var lp = mb.V[i];
                            float r = lp.magnitude;
                            float n = Tex.ValueNoise(lp.x * 70f + lp.z * 31f, lp.y * 70f, seed) - 0.5f;
                            bool inner = mb.N[i].y > -0.2f && r < 0.1f && Vector3.Dot(mb.N[i], lp) < 0;
                            mb.V[i] = lp + mb.N[i] * n * (inner ? 0.002f : 0.008f);
                            mb.C[i] = inner ? Color32.Lerp(C("5a2a8a"), C("b080e8"), n + 0.5f)
                                : Color32.Lerp(C("5a4a40"), C("8a7a6a"), n + 0.5f);
                        }
                        mb.Pop();
                        // a band of white quartz along the rim, crystals packed inside
                        mb.Push(new Vector3(0, 0.062f, 0), Quaternion.Euler(72, 0, 0));
                        mb.Torus(new Vector3(0, 0.004f, 0), 0.061f, 0.0055f, 22, 5, C("ece4f4"));
                        for (int i = 0; i < 34; i++)
                        {
                            float a = (float)rng.NextDouble() * Mathf.PI * 2f, b = 0.15f + (float)rng.NextDouble() * 1.25f;
                            var dirIn = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a));
                            var at = dirIn * 0.05f;
                            float len = 0.012f + (float)rng.NextDouble() * 0.016f;
                            Color32 body = Color32.Lerp(C("7a3ac0"), C("c890ff"), (float)rng.NextDouble());
                            Crystal(mb, at, (-dirIn + Random3(rng) * 0.3f + Vector3.up * 0.4f).normalized, len,
                                0.0045f + (float)rng.NextDouble() * 0.0025f, body, i % 3 == 0 ? G("e0b0ff")
                                    : C("e8c8ff"));
                        }
                        mb.Pop();
                        // a few loose crystals on the gravel
                        Crystal(mb, new Vector3(0.07f, 0, 0.05f), new Vector3(0.6f, 0.5f, 0.3f).normalized, 0.03f, 0.007f, C("8a4ad0"),
                            G("d8a8ff"));
                        Crystal(mb, new Vector3(-0.065f, 0, 0.06f), new Vector3(-0.4f, 0.6f, 0.5f).normalized, 0.022f, 0.006f, C("9a5ae0"),
                            C("e8c8ff"));
                        break;
                    }
                case PM.CrystalCluster:
                    {
                        Rock(mb, Vector3.zero, new Vector3(0.09f, 0.035f, 0.08f), C("4a4a58"), C("2e2e3a"), rng, 0.3f);
                        Color32[] body = { C("30c8e8"), C("e870c8"), C("8a60e8"), C("40e0c0") };
                        Color32[] tip = { G("a0f4ff"), G("ffb0f0"), G("c8b0ff"), G("a0ffe8") };
                        Crystal(mb, new Vector3(0, 0.02f, 0), new Vector3(0.05f, 1f, 0.02f).normalized, 0.14f, 0.017f, body[0], tip[0]);
                        for (int i = 0; i < 9; i++)
                        {
                            float a = i / 9f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                            float tilt = 0.35f + (float)rng.NextDouble() * 0.7f;
                            var dir = new Vector3(Mathf.Cos(a) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(a) * Mathf.Sin(tilt));
                            var at = new Vector3(Mathf.Cos(a) * 0.015f, 0.018f, Mathf.Sin(a) * 0.013f);
                            int k = (i + 1) % 4;
                            Crystal(mb, at, dir, 0.045f + (float)rng.NextDouble() * 0.06f, 0.008f + (float)rng.NextDouble() * 0.006f,
                                body[k], tip[k]);
                        }
                        break;
                    }
                case PM.QuartzSpire:
                    {
                        Rock(mb, Vector3.zero, new Vector3(0.07f, 0.03f, 0.06f), C("8a8278"), C("5a544c"), rng, 0.3f);
                        Crystal(mb, new Vector3(0, 0.015f, 0), new Vector3(-0.08f, 1f, 0.05f).normalized, 0.19f, 0.022f, C("dcecf8"),
                            G("ffffff"));
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i / 6f * Mathf.PI * 2f + 0.3f;
                            var dir = new Vector3(Mathf.Cos(a) * 0.55f, 1f, Mathf.Sin(a) * 0.55f).normalized;
                            Crystal(mb, new Vector3(Mathf.Cos(a) * 0.018f, 0.015f, Mathf.Sin(a) * 0.016f), dir,
                                0.04f + (float)rng.NextDouble() * 0.05f, 0.008f + (float)rng.NextDouble() * 0.004f,
                                Color32.Lerp(C("c8dcec"), C("f4f8ff"), (float)rng.NextDouble()), C("ffffff"));
                        }
                        break;
                    }
                case PM.MineralRock:
                    {
                        Rock(mb, Vector3.zero, new Vector3(0.13f, 0.09f, 0.11f), C("5a5650"), C("3a3632"), rng, 0.32f);
                        // gold nuggets, green malachite patches, a few ruby and sapphire points
                        for (int i = 0; i < 9; i++)
                        {
                            float a = (float)rng.NextDouble() * Mathf.PI * 2f, h = 0.02f + (float)rng.NextDouble() * 0.06f;
                            var at = new Vector3(Mathf.Cos(a) * 0.055f * (1f - h * 4f), h, Mathf.Sin(a) * 0.045f * (1f - h * 4f));
                            float s = 0.008f + (float)rng.NextDouble() * 0.008f;
                            if (i < 5) mb.Sphere(at, new Vector3(s * 1.3f, s * 0.8f, s), 4, 6, i % 2 == 0 ? C("f0c040") : C("d8a028"));
                            else mb.Sphere(at, new Vector3(s * 1.5f, s * 0.5f, s * 1.2f), 4, 6, C("2aa070"));
                        }
                        Crystal(mb, new Vector3(0.02f, 0.075f, 0.01f), new Vector3(0.3f, 1f, 0.3f).normalized, 0.045f, 0.009f, C("d02040"),
                            G("ff7090"));
                        Crystal(mb, new Vector3(-0.03f, 0.06f, 0.02f), new Vector3(-0.6f, 0.8f, 0.4f).normalized, 0.032f, 0.007f,
                            C("2050d0"), G("80b0ff"));
                        Crystal(mb, new Vector3(0.04f, 0.05f, -0.02f), new Vector3(0.7f, 0.6f, -0.3f).normalized, 0.026f, 0.006f,
                            C("d02040"), C("ff90a8"));
                        break;
                    }
                case PM.ClamShell:
                    {
                        Shell(mb, new Vector3(0, 0.004f, -0.055f), Quaternion.identity, 0.08f, 0.11f, 0.03f, 7, C("e8e0d0"), C("b8a888"),
                            false);
                        Shell(mb, new Vector3(0, 0.014f, -0.055f), Quaternion.Euler(-58, 0, 0), 0.08f, 0.11f, 0.03f, 7, C("e8e0d0"),
                            C("b8a888"), true);
                        // the frilly blue mantle along the lower lip, and the pearl
                        var lip = new List<Vector3>();
                        var lr = new List<float>();
                        var lc = new List<Color32>();
                        for (int i = 0; i <= 20; i++)
                        {
                            float u = i / 20f * 2f - 1f, a = u * 1.15f;
                            lip.Add(new Vector3(Mathf.Sin(a) * 0.078f * 0.95f,
                                0.012f + Mathf.Sin(i * 1.9f) * 0.002f, -0.055f + Mathf.Cos(a) * 0.104f * 0.92f));
                            lr.Add(0.006f);
                            lc.Add(i % 2 == 0 ? G("40b0ff") : C("4a3ac8"));
                        }
                        mb.Tube(lip, lr, 6, C("4a3ac8"), true, lc);
                        mb.Sphere(new Vector3(0, 0.02f, -0.01f), 0.014f, C("fff8f4"), 8, 12);
                        break;
                    }
                case PM.Conch:
                    {
                        // a log spiral tube lying on its side, pink inside the opening, knobs on the top whorl
                        mb.Push(new Vector3(0, 0.03f, 0), Quaternion.Euler(0, 20, 78));
                        var path = new List<Vector3>();
                        var rad = new List<float>();
                        var cols = new List<Color32>();
                        int n = 34;
                        for (int i = 0; i <= n; i++)
                        {
                            float t = i / (float)n, th = t * Mathf.PI * 2f * 2.6f;
                            float R = 0.004f + 0.032f * t * t;
                            path.Add(new Vector3(Mathf.Cos(th) * R, (1f - t) * 0.09f - 0.03f, Mathf.Sin(th) * R));
                            rad.Add(0.002f + 0.03f * t * t);
                            cols.Add(i == n ? C("ff9ab0") : Color32.Lerp(C("e8d4b0"), C("c89870"), Mathf.Abs(Mathf.Sin(th * 1.5f))));
                        }
                        mb.Tube(path, rad, 12, C("e8d4b0"), true, cols);
                        for (int i = 12; i < n; i += 3)
                        {
                            float t = i / (float)n, th = t * Mathf.PI * 2f * 2.6f, R = 0.004f + 0.032f * t * t;
                            var at = new Vector3(Mathf.Cos(th) * R, (1f - t) * 0.09f - 0.03f + 0.002f + 0.03f * t * t * 0.8f,
                                Mathf.Sin(th) * R);
                            mb.Cone(at, 0.01f + t * 0.008f, 0.004f, 5, C("d8c0a0"), false);
                        }
                        mb.Disc(path[n] + (path[n] - path[n - 1]).normalized * 0.0006f, rad[n] * 0.85f, 12,
                            (path[n] - path[n - 1]).normalized, C("ffb0c0"));
                        mb.Pop();
                        break;
                    }
                case PM.Scallops:
                    {
                        Color32[] a = { C("f08a50"), C("f0a0b8"), C("f4e4c8") }, b = { C("c05a30"), C("d07090"), C("c8b090") };
                        Vector3[] at = { new Vector3(-0.045f, 0.003f, 0.01f), new Vector3(0.035f, 0.003f, -0.02f),
                            new Vector3(0.025f, 0.012f, 0.045f) };
                        float[] yaw = { 30f, -50f, 160f }, tilt = { 0f, 0f, 22f };
                        for (int i = 0; i < 3; i++)
                        {
                            float s = i == 1 ? 1.15f : 0.95f;
                            mb.Push(at[i], Quaternion.Euler(tilt[i], yaw[i], 0), Vector3.one * s);
                            Shell(mb, new Vector3(0, 0, -0.025f), Quaternion.Euler(180, 0, 0), 0.04f, 0.05f, 0.008f, 9, a[i], b[i], false);
                            mb.Box(new Vector3(0, -0.003f, -0.027f), new Vector3(0.022f, 0.004f, 0.008f), b[i]); // the little "ears"
                            mb.Pop();
                        }
                        break;
                    }
                case PM.Starfish:
                    {
                        Color32 a = C("f07838"), b = C("ffa860");
                        mb.Sphere(new Vector3(0, 0.008f, 0), new Vector3(0.02f, 0.009f, 0.02f), 6, 10, a);
                        for (int i = 0; i < 5; i++)
                        {
                            float ang = i / 5f * Mathf.PI * 2f;
                            var d = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                            var path = new List<Vector3>();
                            var rad = new List<float>();
                            for (int k = 0; k <= 5; k++)
                            {
                                float t = k / 5f;
                                path.Add(d * t * 0.07f
                                    + Vector3.up * (0.007f + Mathf.Sin(t * Mathf.PI) * 0.006f + (i == 2 ? t * t * 0.02f : 0)));
                                rad.Add(Mathf.Lerp(0.011f, 0.0025f, t));
                            }
                            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1, 0.6f, 1));
                            mb.Tube(path, rad, 7, a);
                            mb.Pop();
                            for (int k = 1; k < 5; k++) mb.Sphere(path[k] + Vector3.up * rad[k] * 0.5f, rad[k] * 0.32f, b, 3, 5);
                        }
                        break;
                    }
                case PM.TableCoral:
                    {
                        Color32 a = C("2f8f82"), b = C("78d8b8");
                        mb.Cylinder(Vector3.zero, 0.05f, 0.018f, 0.012f, 9, C("6a7a68"));
                        float[] ys = { 0.05f, 0.085f, 0.11f };
                        Vector3[] off = { Vector3.zero, new Vector3(0.03f, 0, 0.02f), new Vector3(-0.025f, 0, -0.015f) };
                        float[] rs = { 0.085f, 0.055f, 0.035f };
                        for (int i = 0; i < 3; i++)
                        {
                            if (i > 0)
                                mb.Cylinder(new Vector3(off[i].x * 0.5f, ys[i - 1], off[i].z * 0.5f), ys[i] - ys[i - 1], 0.008f, 0.006f, 6,
                                    a);
                            int s0 = mb.VertCount;
                            mb.Sphere(new Vector3(off[i].x, ys[i], off[i].z), new Vector3(rs[i], 0.008f, rs[i] * 0.85f), 6, 20, a);
                            int seed = rng.Next(1000);
                            for (int v = s0; v < mb.V.Count; v++)
                            {
                                var p = mb.V[v] - new Vector3(off[i].x, ys[i], off[i].z);
                                float edge = new Vector2(p.x / rs[i], p.z / (rs[i] * 0.85f)).magnitude;
                                float wob = Mathf.Sin(Mathf.Atan2(p.z, p.x) * 9f) * 0.004f;
                                mb.V[v] += new Vector3(p.x, 0, p.z).normalized * wob * edge + Vector3.up * edge * edge * 0.006f;
                                mb.C[v] = edge > 0.85f ? b : Color32.Lerp(a, b, Tex.ValueNoise(p.x * 200f, p.z * 200f, seed) * 0.6f);
                            }
                            for (int k = 0; k < 10; k++)
                            {
                                float an = (float)rng.NextDouble() * Mathf.PI * 2f, r = (float)rng.NextDouble() * rs[i] * 0.8f;
                                mb.Sphere(new Vector3(off[i].x + Mathf.Cos(an) * r, ys[i] + 0.007f, off[i].z + Mathf.Sin(an) * r * 0.85f),
                                    0.003f, G("b0ffe0"), 3, 5);
                            }
                        }
                        break;
                    }
                case PM.TubeCoral:
                    {
                        for (int i = 0; i < 16; i++)
                        {
                            float a = i * 2.4f, r = Mathf.Sqrt(i / 16f) * 0.045f;
                            var b = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                            float h = 0.11f - r * 1.2f + (float)rng.NextDouble() * 0.02f;
                            var dir = new Vector3(b.x * 3f, 1f, b.z * 3f).normalized;
                            mb.Push(b, Quaternion.FromToRotation(Vector3.up, dir));
                            Color32 c = Color32.Lerp(C("e85a20"), C("ffa030"), (float)rng.NextDouble());
                            mb.Cylinder(Vector3.zero, h, 0.007f, 0.0085f, 8, c, false);
                            mb.Torus(new Vector3(0, h, 0), 0.0075f, 0.0022f, 10, 4, G("ffe060"));
                            mb.Disc(new Vector3(0, h - 0.003f, 0), 0.007f, 8, Vector3.up, C("5a2010"));
                            mb.Pop();
                        }
                        break;
                    }
                case PM.PillarRocks:
                    {
                        // basalt columns packed on a hex grid, flat tops at different heights
                        float r = 0.019f, dx = r * 1.73f;
                        Vector2[] cells = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0.5f, 0.87f),
                            new Vector2(-0.5f, 0.87f), new Vector2(0.5f, -0.87f), new Vector2(-0.5f, -0.87f), new Vector2(1.5f, 0.87f),
                            new Vector2(-1.5f, -0.87f), new Vector2(2f, 0) };
                        float[] hs = { 0.15f, 0.11f, 0.12f, 0.08f, 0.095f, 0.13f, 0.06f, 0.05f, 0.07f, 0.035f };
                        for (int i = 0; i < cells.Length; i++)
                        {
                            var b = new Vector3(cells[i].x * dx, 0, cells[i].y * dx);
                            Color32 c = Color32.Lerp(C("3a3e44"), C("5a5e66"), (float)rng.NextDouble());
                            mb.Push(b, Quaternion.Euler(0, 30, 0));
                            mb.Cylinder(Vector3.zero, hs[i], r * 0.98f, r * 0.94f, 6, c, true);
                            mb.Pop();
                        }
                        break;
                    }
                case PM.MossyBoulder:
                    {
                        int s0 = mb.VertCount;
                        Rock(mb, Vector3.zero, new Vector3(0.15f, 0.11f, 0.13f), C("7a7a74"), C("54544e"), rng, 0.28f);
                        int seed = rng.Next(1000);
                        for (int i = s0; i < mb.V.Count; i++)
                        {
                            var p = mb.V[i];
                            float moss = mb.N[i].y + (Tex.ValueNoise(p.x * 40f, p.z * 40f + p.y * 30f, seed) - 0.5f) * 0.9f;
                            if (moss > 0.45f)
                            {
                                mb.C[i] = Color32.Lerp(C("3a7a2a"), C("6ab040"), Tex.ValueNoise(p.x * 90f, p.z * 90f, seed + 3));
                                mb.V[i] += mb.N[i] * 0.003f;
                            }
                        }
                        for (int i = 0; i < 4; i++)
                            Fuzzy(mb, new Vector3(((float)rng.NextDouble() - 0.5f) * 0.07f, 0.1f + (float)rng.NextDouble() * 0.01f,
                                ((float)rng.NextDouble() - 0.5f) * 0.06f), 0.014f, C("3a7a2a"), C("7ac048"), rng, 1f);
                        break;
                    }
                case PM.WhaleBones:
                    {
                        Color32 a = C("e8dcc0"), b = C("bfae88");
                        // the spine half sunk into the gravel, ribs arching up on both sides
                        var spine = new List<Vector3>();
                        for (int i = 0; i <= 10; i++)
                        {
                            float t = i / 10f;
                            spine.Add(new Vector3((t - 0.5f) * 0.22f, 0.01f + Mathf.Sin(t * Mathf.PI) * 0.012f, Mathf.Sin(t * 3f) * 0.01f));
                        }
                        for (int i = 0; i <= 10; i++)
                        {
                            mb.Sphere(spine[i], new Vector3(0.008f, 0.009f, 0.011f) * (i == 0 ? 1.6f : 1f), 4, 7, i % 2 == 0 ? a : b);
                            if (i < 10) mb.Box(spine[i] + Vector3.up * 0.009f, new Vector3(0.004f, 0.01f, 0.004f), a);
                        }
                        for (int i = 2; i <= 8; i += 1)
                        {
                            float t = i / 10f, size = Mathf.Sin(t * Mathf.PI) * 0.9f + 0.2f;
                            for (int side = -1; side <= 1; side += 2)
                            {
                                var path = new List<Vector3>();
                                var rad = new List<float>();
                                for (int k = 0; k <= 7; k++)
                                {
                                    float u = k / 7f * Mathf.PI * 0.85f;
                                    path.Add(spine[i] + new Vector3(0.004f * k * (i < 5 ? -1 : 1) * 0.3f, Mathf.Sin(u) * 0.07f * size,
                                        side * (1f - Mathf.Cos(u)) * 0.045f * size));
                                    rad.Add(Mathf.Lerp(0.0045f, 0.002f, k / 7f));
                                }
                                mb.Tube(path, rad, 5, Color32.Lerp(a, b, (i % 3) / 3f));
                            }
                        }
                        // the skull end
                        mb.Sphere(spine[0] + new Vector3(-0.03f, 0.008f, 0), new Vector3(0.035f, 0.016f, 0.025f), 6, 10, a);
                        mb.Sphere(spine[0] + new Vector3(-0.025f, 0.016f, 0.014f), 0.006f, C("3a3020"), 3, 5);
                        mb.Sphere(spine[0] + new Vector3(-0.025f, 0.016f, -0.014f), 0.006f, C("3a3020"), 3, 5);
                        break;
                    }
                // same families, recoloured (the Pandazole importer gives each its own model)
                case PM.PlateCoral:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.TableCoral, broken);
                    Hue(mb, s0, 0.93f, 1.1f);
                    break;
                }
                case PM.FingerCoral:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.TubeCoral, broken);
                    Hue(mb, s0, 0.72f, 1f);
                    break;
                }
                case PM.GemNode:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.CrystalCluster, broken);
                    Hue(mb, s0, 0.3f, 1f);
                    break;
                }
                case PM.CrystalShard:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.QuartzSpire, broken);
                    Hue(mb, s0, 0.9f, 1.25f);
                    break;
                }
                case PM.CopperNode:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.MineralRock, broken);
                    Hue(mb, s0, 0.45f, 1.1f);
                    break;
                }
                case PM.Sandstone:
                    Rock(mb, Vector3.zero, new Vector3(0.14f, 0.075f, 0.11f), C("d8a868"), C("b07a48"), rng, 0.3f);
                    Rock(mb, new Vector3(0.06f, 0, 0.03f), new Vector3(0.06f, 0.04f, 0.05f), C("e0b47a"), C("b88450"), rng, 0.35f);
                    break;
                case PM.BeastSkull:
                    {
                        mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1.6f, 1.1f, 1.9f));
                        int s0 = mb.VertCount;
                        Build(mb, PM.Skull, broken);
                        Hue(mb, s0, -1f, 0.92f);
                        mb.Pop();
                        // horns
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            var path = new List<Vector3>();
                            var rad = new List<float>();
                            for (int k = 0; k <= 6; k++)
                            {
                                float t = k / 6f;
                                path.Add(new Vector3(sd * (0.05f + t * 0.06f), 0.08f + Mathf.Sin(t * 2.2f) * 0.05f, 0.01f - t * 0.05f));
                                rad.Add(Mathf.Lerp(0.012f, 0.002f, t));
                            }
                            mb.Tube(path, rad, 6, C("d8ccb0"));
                        }
                        break;
                    }
                // ===================================================== ocean decor (sizes match the baked "Ocean Assets" models)
                case PM.PirateShip:
                    {
                        Color32 w = C("7a4a26"), w2 = C("a06a3a"), sail = C("efe6cc");
                        var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.05f, 0.012f), new Vector2(0.085f, 0.05f),
                            new Vector2(0.1f, 0.1f) };
                        mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 1f, 1.55f));
                        mb.Lathe(prof, 18, w);
                        mb.Pop();
                        mb.Box(new Vector3(0, 0.097f, 0), new Vector3(0.18f, 0.01f, 0.29f), w2);
                        mb.Box(new Vector3(0, 0.125f, -0.12f), new Vector3(0.16f, 0.05f, 0.07f), w);  // stern castle
                        mb.Box(new Vector3(0, 0.155f, -0.12f), new Vector3(0.17f, 0.008f, 0.075f), w2);
                        for (int i = 0; i < 3; i++)
                        {
                            float z = -0.06f + i * 0.075f, h = i == 1 ? 0.17f : 0.14f;
                            mb.Cylinder(new Vector3(0, 0.1f, z), h, 0.006f, 0.005f, 8, w);
                            for (int k = 0; k < 2; k++)
                            {
                                float y0 = 0.13f + k * 0.065f * (h / 0.17f), sw = 0.15f - k * 0.04f;
                                mb.Box(new Vector3(0, y0 + 0.052f, z), new Vector3(sw + 0.01f, 0.005f, 0.005f), w);
                                mb.QuadFace(new Vector3(-sw * 0.5f, y0 + 0.05f, z + 0.004f), new Vector3(sw * 0.5f, y0 + 0.05f, z + 0.004f),
                                    new Vector3(sw * 0.45f, y0, z + 0.016f), new Vector3(-sw * 0.45f, y0, z + 0.016f), sail, true);
                            }
                        }
                        mb.QuadFace(new Vector3(0, 0.255f, 0.015f), new Vector3(0, 0.255f, -0.03f), new Vector3(0, 0.225f, -0.03f),
                            new Vector3(0, 0.225f, 0.015f), C("1a1a1a"), true); // the skull flag
                        mb.Sphere(new Vector3(0.001f, 0.241f, -0.008f), 0.006f, C("f0f0f0"), 4, 6);
                        mb.Cylinder(new Vector3(0, 0.1f, 0.15f), 0.09f, 0.004f, 0.003f, 6, w); // bowsprit (leans forward below)
                        for (int k = -2; k <= 2; k++)
                            mb.Cylinder(new Vector3(k < 0 ? -0.098f : 0.098f, 0.07f, k * 0.05f), 0.012f, 0.006f, 0.006f, 6, C("2a2a2a"));
                        break;
                    }
                case PM.Submarine:
                    {
                        Color32 y = C("ffc832"), y2 = C("e0a020"), d = C("3a3a44");
                        mb.Sphere(new Vector3(0, 0.07f, 0), new Vector3(0.065f, 0.06f, 0.105f), 12, 16, y);
                        mb.RoundBox(new Vector3(0, 0.13f, 0.01f), new Vector3(0.045f, 0.045f, 0.06f), 0.015f, y2);
                        mb.Cylinder(new Vector3(0.008f, 0.15f, 0.02f), 0.012f, 0.004f, 0.004f, 6, d);
                        mb.Box(new Vector3(0.008f, 0.162f, 0.026f), new Vector3(0.008f, 0.006f, 0.016f), d);
                        for (int i = -1; i <= 1; i++) for (int sd = -1; sd <= 1; sd += 2)
                        {
                            mb.Disc(new Vector3(sd * 0.06f, 0.075f, i * 0.035f), 0.011f, 10, new Vector3(sd, 0, 0), G("bfeaff"));
                            mb.Push(new Vector3(sd * 0.059f, 0.075f, i * 0.035f), Quaternion.Euler(0, 0, 90));
                            mb.Torus(Vector3.zero, 0.012f, 0.0025f, 10, 4, d);
                            mb.Pop();
                        }
                        mb.Push(new Vector3(0, 0.07f, -0.1f), Quaternion.Euler(-90, 0, 0));
                        mb.Cone(Vector3.zero, 0.02f, 0.012f, 8, d);
                        mb.Pop();
                        for (int k = 0; k < 3; k++)
                        {
                            mb.Push(new Vector3(0, 0.07f, -0.11f), Quaternion.Euler(0, 0, k * 120));
                            mb.Box(new Vector3(0, 0.012f, 0), new Vector3(0.006f, 0.022f, 0.004f), d);
                            mb.Pop();
                        }
                        mb.Box(new Vector3(0, 0.07f, -0.085f), new Vector3(0.12f, 0.006f, 0.02f), y2);
                        mb.Box(new Vector3(0, 0.0f + 0.005f, 0), new Vector3(0.03f, 0.01f, 0.08f), d); // keel it rests on
                        break;
                    }
                case PM.SeaMine:
                    {
                        Color32 mm = C("2e3036"), m2 = C("8a8f99");
                        mb.Box(new Vector3(0, 0.01f, 0), new Vector3(0.07f, 0.02f, 0.07f), C("4a4038"));
                        for (int i = 0; i < 6; i++) mb.Torus(new Vector3(0, 0.03f + i * 0.012f, 0), 0.005f, 0.0015f, 8, 3, m2);
                        mb.Sphere(new Vector3(0, 0.145f, 0), 0.045f, mm, 10, 14);
                        for (int i = 0; i < 10; i++)
                        {
                            float a = i * 2.4f, e = (i % 3 - 1) * 0.6f;
                            var dir = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)).normalized;
                            mb.Push(new Vector3(0, 0.145f, 0) + dir * 0.04f, Quaternion.FromToRotation(Vector3.up, dir));
                            mb.Cylinder(Vector3.zero, 0.016f, 0.005f, 0.004f, 6, m2);
                            mb.Sphere(new Vector3(0, 0.017f, 0), 0.005f, G("ff4030"), 3, 5);
                            mb.Pop();
                        }
                        mb.Cylinder(new Vector3(0, 0.185f, 0), 0.012f, 0.004f, 0.004f, 6, m2);
                        break;
                    }
                case PM.SeaBase:
                    {
                        Color32 hull = C("d8dde4"), dark = C("5a6270"), win = G("9fe8ff");
                        mb.Box(new Vector3(0, 0.012f, 0), new Vector3(0.21f, 0.024f, 0.29f), dark);
                        void Dome(Vector3 c, float r)
                        {
                            mb.Sphere(c, new Vector3(r, r * 0.9f, r), 10, 14, hull);
                            for (int k = 0; k < 6; k++)
                            {
                                float a = k / 6f * Mathf.PI * 2;
                                mb.Disc(c + new Vector3(Mathf.Cos(a) * r * 0.97f, r * 0.35f, Mathf.Sin(a) * r * 0.97f), r * 0.16f, 8,
                                    new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)), win);
                            }
                        }
                        Dome(new Vector3(0, 0.03f, -0.03f), 0.085f);
                        Dome(new Vector3(-0.06f, 0.03f, 0.1f), 0.045f);
                        Dome(new Vector3(0.065f, 0.03f, 0.09f), 0.04f);
                        mb.Push(new Vector3(-0.03f, 0.05f, 0.05f), Quaternion.Euler(90, 20, 0));
                        mb.Cylinder(Vector3.zero, 0.07f, 0.014f, 0.014f, 10, hull);
                        mb.Pop();
                        mb.Push(new Vector3(0.03f, 0.05f, 0.04f), Quaternion.Euler(90, -25, 0));
                        mb.Cylinder(Vector3.zero, 0.07f, 0.014f, 0.014f, 10, hull);
                        mb.Pop();
                        mb.Cylinder(new Vector3(0, 0.1f, -0.03f), 0.11f, 0.008f, 0.006f, 8, dark);   // antenna mast
                        mb.Sphere(new Vector3(0, 0.215f, -0.03f), 0.008f, G("ff5050"), 4, 6);
                        break;
                    }
                case PM.OldChest:
                    {
                        int s0 = mb.VertCount;
                        mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 1.2f, 1.1f));
                        Build(mb, PM.TreasureChest, broken);
                        mb.Pop();
                        Hue(mb, s0, 0.08f, 0.72f);
                        for (int i = 0; i < 6; i++)
                            mb.Sphere(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.12f, 0.02f + (float)rng.NextDouble() * 0.06f,
                                0.045f), 0.006f, C("d8d0c0"), 3, 5); // barnacles
                        break;
                    }
                case PM.Rowboat:
                    {
                        Color32 w = C("8a5a32"), w2 = C("b07a46");
                        var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.04f, 0.01f), new Vector2(0.058f, 0.04f),
                            new Vector2(0.06f, 0.075f) };
                        mb.Push(Vector3.zero, Quaternion.Euler(0, 0, 8), new Vector3(1f, 1f, 2.1f));
                        mb.Lathe(prof, 14, w);
                        mb.Pop();
                        for (int i = -1; i <= 1; i++) mb.Box(new Vector3(0, 0.05f, i * 0.06f), new Vector3(0.1f, 0.006f, 0.022f), w2);
                        mb.Push(new Vector3(0.03f, 0.06f, 0), Quaternion.Euler(80, 10, 0));
                        mb.Cylinder(new Vector3(0, -0.1f, 0), 0.2f, 0.003f, 0.003f, 6, w2);
                        mb.Box(new Vector3(0, 0.1f, 0), new Vector3(0.02f, 0.045f, 0.003f), w2);
                        mb.Pop();
                        break;
                    }
                case PM.Buoy:
                    {
                        Color32 r = C("e8403a"), wht = C("f2f2ee");
                        mb.Cylinder(Vector3.zero, 0.05f, 0.05f, 0.045f, 14, r);
                        mb.Cylinder(new Vector3(0, 0.05f, 0), 0.03f, 0.045f, 0.035f, 14, wht);
                        mb.Cylinder(new Vector3(0, 0.08f, 0), 0.04f, 0.035f, 0.022f, 14, r);
                        for (int k = 0; k < 4; k++)
                        {
                            float a = k * Mathf.PI * 0.5f;
                            mb.Cylinder(new Vector3(Mathf.Cos(a) * 0.018f, 0.12f, Mathf.Sin(a) * 0.018f), 0.03f, 0.003f, 0.003f, 5,
                                C("3a3a3a"));
                        }
                        mb.Box(new Vector3(0, 0.152f, 0), new Vector3(0.045f, 0.004f, 0.045f), C("3a3a3a"));
                        mb.Sphere(new Vector3(0, 0.135f, 0), 0.012f, G("ffe060"), 5, 8);
                        break;
                    }
                case PM.ReefCoral:
                    {
                        int s0 = mb.VertCount;
                        mb.Push(Vector3.zero, Quaternion.identity, new Vector3(0.8f, 2.1f, 1f));
                        Branch(mb, Vector3.zero, Vector3.up, 0.1f, 0.014f, 4, rng, C("8a3ab0"), C("e0a0ff"), false);
                        mb.Pop();
                        Hue(mb, s0, 0.8f, 1.05f);
                        break;
                    }
                case PM.CoralSprig:
                    Branch(mb, Vector3.zero, Vector3.up, 0.05f, 0.012f, 3, rng, C("ff7a4a"), C("ffd0a0"), false);
                    Branch(mb, new Vector3(0.035f, 0, 0.02f), new Vector3(0.4f, 1f, 0.2f).normalized, 0.04f, 0.01f, 3, rng, C("ff7a4a"),
                        C("ffd0a0"), false);
                    break;
                case PM.SeaGrass: Plant(mb, rng, 16, 0.24f, 0.016f, C("2f7a3a"), C("8fd870"), 0.2f, 0); break;
                default:
                    mb.RoundBox(new Vector3(0, 0.05f, 0), new Vector3(0.1f, 0.1f, 0.1f), 0.02f, C("ff00ff"), 1);
                    break;
            }
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Recolours the vertices from `s0` on: hue moved to `hue` (0..1, &lt; 0 keeps it), value scaled; the glow
        /// flag (alpha) stays.</summary>
        static void Hue(MB mb, int s0, float hue, float val)
        {
            for (int i = s0; i < mb.C.Count; i++)
            {
                var c = mb.C[i];
                Color.RGBToHSV(c, out float h, out float s, out float v);
                if (hue >= 0 && s > 0.12f) h = Mathf.Repeat(hue + (h - 0.5f) * 0.15f, 1f);
                var o = (Color32)Color.HSVToRGB(h, s, Mathf.Clamp01(v * val));
                o.a = c.a;
                mb.C[i] = o;
            }
        }

        /// <summary>A six-sided crystal from `b` along `dir`: a faceted prism with a pointed tip.</summary>
        static void Crystal(MB mb, Vector3 b, Vector3 dir, float len, float r, Color32 body, Color32 tip)
        {
            mb.Push(b, Quaternion.FromToRotation(Vector3.up, dir.normalized));
            float h = len * 0.72f;
            mb.Cylinder(Vector3.zero, h, r * 0.86f, r, 6, body, false);
            mb.Cylinder(new Vector3(0, h, 0), len - h, r, 0.0001f, 6, tip, false);
            mb.Pop();
        }

        /// <summary>A ribbed fan shell, hinge at `hinge`, opening towards +z (`w` wide, `l` long, `depth` bowl), both
        /// sides drawn. `upper` turns the bowl over (the lid of a clam).</summary>
        static void Shell(MB mb, Vector3 hinge, Quaternion rot, float w, float l, float depth, int ribs, Color32 c0, Color32 c1, bool upper)
        {
            const int nu = 26, nv = 9;
            mb.Push(hinge, rot);
            var P = new Vector3[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i / (float)nu * 2f - 1f, v = j / (float)nv;
                    float a = u * 1.15f;
                    float rr = v * (0.25f + 0.75f * Mathf.Sqrt(Mathf.Max(0, 1f - u * u * 0.3f)));
                    float x = Mathf.Sin(a) * rr * w, z = Mathf.Cos(a) * rr * l;
                    float bowl = Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI * 0.85f) * (1f - u * u * 0.6f) * depth;
                    float rib = Mathf.Abs(Mathf.Sin(u * ribs * Mathf.PI * 0.5f)) * 0.004f * v * (l / 0.1f);
                    float y = -(bowl + rib);
                    if (upper) y = -y;
                    P[i, j] = new Vector3(x, y, z);
                }
            for (int side = 0; side < 2; side++)
            {
                int s0 = mb.VertCount;
                for (int i = 0; i <= nu; i++)
                    for (int j = 0; j <= nv; j++)
                    {
                        var du = P[Mathf.Min(i + 1, nu), j] - P[Mathf.Max(i - 1, 0), j];
                        var dv = P[i, Mathf.Min(j + 1, nv)] - P[i, Mathf.Max(j - 1, 0)];
                        var n = Vector3.Cross(dv, du).normalized;
                        if (upper) n = -n;
                        if (side == 1) n = -n;
                        float stripe = Mathf.Abs(Mathf.Sin((i / (float)nu * 2f - 1f) * ribs * Mathf.PI * 0.5f));
                        var c = side == 1 ? C("f4ece4") : Color32.Lerp(c0, c1, stripe * 0.7f + (j % 3 == 0 ? 0.25f : 0f));
                        mb.Vert(P[i, j], n, new Vector2(i / (float)nu, j / (float)nv), c);
                    }
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nv; j++)
                    {
                        int a = s0 + i * (nv + 1) + j, b = a + nv + 1;
                        bool flip = (side == 1) != upper;
                        if (!flip) mb.Quad(a, a + 1, b + 1, b); else mb.Quad(a, b, b + 1, a + 1);
                    }
            }
            mb.Pop();
        }

        public static void Leaf(MB mb, Vector3 b, Vector3 dir, float len, float wid, Color32 c)
        {
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            var outl = new List<Vector3>();
            int n = 10;
            for (int i = 0; i <= n; i++)
            {
                float a = (float)i / n * Mathf.PI * 2;
                float along = (1 - Mathf.Cos(a)) * 0.5f;
                float w = Mathf.Sin(a) * wid * Mathf.Sin(Mathf.Clamp01(along) * Mathf.PI) * 1.2f;
                // droop
                Vector3 p = b + dir * along * len + side * w + Vector3.down * along * along * len * 0.25f;
                outl.Add(p);
            }
            mb.FlatFan(outl, b + dir * len * 0.45f + Vector3.down * len * 0.05f, Mats.Shade(c, 0.8f), c, Vector3.Cross(dir, side));
        }

        static void Plant(MB mb, System.Random rng, int leaves, float len, float wid, Color32 dark, Color32 light, float spread, int style)
        {
            // little root clump
            mb.Sphere(new Vector3(0, 0.005f, 0), new Vector3(0.03f, 0.012f, 0.03f), 5, 8, Mats.Shade(dark, 0.7f));
            for (int i = 0; i < leaves; i++)
            {
                float a = (float)i / leaves * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
                float l = len * (0.6f + (float)rng.NextDouble() * 0.5f);
                Vector3 dir = new Vector3(Mathf.Cos(a) * spread, 1f, Mathf.Sin(a) * spread).normalized;
                Color32 c = Color32.Lerp(dark, light, (float)rng.NextDouble());
                if (style == 0 || style == 3)
                {
                    // ribbon blade
                    var a1 = new List<Vector3>();
                    var b1 = new List<Vector3>();
                    var ca = new List<Color32>();
                    var cb = new List<Color32>();
                    Vector3 side = Vector3.Cross(dir, Vector3.up);
                    if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                    side.Normalize();
                    float bend = ((float)rng.NextDouble() - 0.5f) * 0.6f;
                    for (int k = 0; k <= 8; k++)
                    {
                        float t = k / 8f;
                        Vector3 p = new Vector3(Mathf.Cos(a) * 0.01f, 0, Mathf.Sin(a) * 0.01f) + dir * t * l
                            + side * Mathf.Sin(t * 3f) * bend * l * 0.2f + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * t * t * l * 0.25f;
                        float w = wid * (style == 3 ? (0.8f + 0.4f * Mathf.Sin(t * 9f)) : (1 - t * 0.7f));
                        a1.Add(p - side * w * 0.5f);
                        b1.Add(p + side * w * 0.5f);
                        ca.Add(Color32.Lerp(dark, c, t));
                        cb.Add(Color32.Lerp(dark, c, t));
                    }
                    mb.Strip(a1, b1, ca, cb);
                }
                else
                {
                    // stem + leaf
                    Vector3 tip = dir * l * 0.45f;
                    mb.Tube(new List<Vector3> { Vector3.zero, tip * 0.5f + Vector3.up * 0.01f, tip },
                        new List<float> { 0.003f, 0.0025f, 0.002f }, 4, dark, false);
                    Leaf(mb, tip, (dir + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.6f).normalized, l * 0.6f, wid, c);
                }
            }
        }

        static void Branch(MB mb, Vector3 b, Vector3 dir, float len, float r, int depth, System.Random rng, Color32 c0, Color32 c1,
            bool flat)
        {
            if (depth <= 0 || len < 0.01f) return;
            Vector3 e = b + dir * len;
            mb.Tube(new List<Vector3> { b, Vector3.Lerp(b, e, 0.5f) + Random3(rng) * len * 0.1f, e },
                new List<float> { r, r * 0.85f, r * 0.7f }, 6, Color32.Lerp(c0, c1, 1f - depth / 4f), depth > 1);
            if (depth == 1) mb.Sphere(e, r * 0.9f, c1, 4, 6);
            int kids = 2;
            for (int i = 0; i < kids; i++)
            {
                Vector3 nd = dir + Random3(rng) * 0.9f;
                if (flat) nd.z *= 0.1f;
                nd.y = Mathf.Abs(nd.y) + 0.3f;
                Branch(mb, e, nd.normalized, len * 0.78f, r * 0.72f, depth - 1, rng, c0, c1, flat);
            }
        }

        static Vector3 Random3(System.Random rng) =>
            new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1);

        public static void Rock(MB mb, Vector3 c, Vector3 size, Color32 a, Color32 b, System.Random rng, float rough)
        {
            int s0 = mb.VertCount;
            mb.Sphere(c + Vector3.up * size.y * 0.5f, size * 0.5f, 8, 12, a);
            int seed = rng.Next(1000);
            for (int i = s0; i < mb.V.Count; i++)
            {
                Vector3 p = mb.V[i];
                Vector3 d = (p - c - Vector3.up * size.y * 0.5f);
                float n = Tex.ValueNoise(d.x * 30f + d.z * 13f, d.y * 30f, seed) - 0.5f;
                // facet: quantize radius
                Vector3 np = p + mb.N[i] * n * rough * size.magnitude * 0.5f;
                if (np.y < c.y) np.y = c.y;
                mb.V[i] = np;
                mb.C[i] = Color32.Lerp(a, b, Tex.ValueNoise(d.x * 50f, d.z * 50f + d.y * 20f, seed + 1));
            }
        }

        static void Roughen(MB mb, int s0, float amt, System.Random rng, Color32 a, Color32 b)
        {
            int seed = rng.Next(1000);
            for (int i = s0; i < mb.V.Count; i++)
            {
                Vector3 p = mb.V[i];
                float n = Tex.ValueNoise(p.x * 60f + p.z * 31f, p.y * 60f, seed) - 0.5f;
                mb.V[i] = p + mb.N[i] * n * amt * 2f;
                mb.C[i] = Color32.Lerp(a, b, Tex.ValueNoise(p.x * 90f, p.z * 90f + p.y * 40f, seed + 1));
            }
        }

        static void Fuzzy(MB mb, Vector3 c, float r, Color32 a, Color32 b, System.Random rng, float rough)
        {
            int s0 = mb.VertCount;
            mb.Sphere(c, r, a, 10, 14);
            for (int i = s0; i < mb.V.Count; i++)
            {
                float n = (float)rng.NextDouble();
                mb.V[i] = mb.V[i] + mb.N[i] * n * r * 0.12f * rough;
                mb.C[i] = Color32.Lerp(a, b, n);
            }
        }

        /// <summary>Outdoor box filter for a garden pond. It stands on the coping behind the pond: +z is the water
        /// (its inner edge is ~0.16 m ahead, the surface ~0.08 m down). A spillway pours back into the pond and a ribbed
        /// hose dives in to the pump. The UV model adds a clarifier tube with a glowing window.</summary>
        static void PondFilter(MB mb, bool uv, bool broken, System.Random rng)
        {
            Color32 body = broken ? C("5e665a")
                : uv ? C("2f5f6a")
                : C("3f6b3a"), lid = broken ? C("4a5048") : uv ? C("23474f") : C("2c5030");
            Color32 black = C("1e2022"), hose = C("26282a");
            float w = uv ? 0.48f : 0.42f, h = uv ? 0.36f : 0.32f, d = 0.24f, zc = -0.04f;
            // the box, a bit narrower at the foot, on a plinth
            mb.RoundBox(new Vector3(0, 0.012f, zc), new Vector3(w * 0.92f, 0.024f, d * 0.9f), 0.008f, black, 2);
            mb.Push(new Vector3(0, 0.024f + h * 0.5f, zc));
            mb.RoundBox(Vector3.zero, new Vector3(w, h, d), 0.03f, body, 3);
            // moulded ribs on the sides and the back (the side you see from the lawn)
            for (int i = 0; i < 5; i++)
            {
                float x = -w * 0.36f + i * w * 0.18f;
                mb.RoundBox(new Vector3(x, -0.01f, -d * 0.5f - 0.004f), new Vector3(0.03f, h * 0.72f, 0.012f), 0.005f,
                    Mats.Shade(body, 0.85f), 1);
            }
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < 2; i++)
                    mb.RoundBox(new Vector3(sd * (w * 0.5f + 0.004f), -0.01f, -d * 0.2f + i * d * 0.4f),
                        new Vector3(0.012f, h * 0.72f, 0.03f), 0.005f, Mats.Shade(body, 0.85f), 1);
            mb.Pop();
            // the lid with a grip ridge and four latches
            float ly = 0.024f + h;
            mb.RoundBox(new Vector3(0, ly + 0.018f, zc), new Vector3(w + 0.03f, 0.036f, d + 0.03f), 0.014f, lid, 2);
            mb.RoundBox(new Vector3(0, ly + 0.044f, zc), new Vector3(w * 0.5f, 0.018f, 0.05f), 0.008f, Mats.Shade(lid, 1.2f), 2);
            for (int sd = -1; sd <= 1; sd += 2)
                for (int k = -1; k <= 1; k += 2)
                    mb.RoundBox(new Vector3(sd * (w * 0.5f + 0.018f), ly - 0.005f, zc + k * d * 0.28f), new Vector3(0.016f, 0.05f, 0.03f),
                        0.005f, black, 1);
            // label plate (glows on a working UV model)
            mb.Box(new Vector3(0, 0.024f + h * 0.62f, zc - d * 0.5f - 0.012f), new Vector3(w * 0.4f, 0.05f, 0.004f), broken ? C("6a5a40")
                : uv ? G("60e0ff")
                : C("e8e4d0"));
            // spillway: a wide lip that pours back over the coping into the pond
            float sy = 0.024f + h * 0.32f;
            mb.RoundBox(new Vector3(0, sy, zc + d * 0.5f + 0.02f), new Vector3(0.2f, 0.07f, 0.05f), 0.01f, Mats.Shade(body, 0.9f), 2);
            mb.Push(new Vector3(0, sy - 0.03f, zc + d * 0.5f + 0.13f), Quaternion.Euler(16, 0, 0));
            mb.Box(Vector3.zero, new Vector3(0.18f, 0.012f, 0.2f), Mats.Shade(body, 0.75f));
            mb.Box(new Vector3(-0.094f, 0.018f, 0), new Vector3(0.012f, 0.036f, 0.2f), Mats.Shade(body, 0.75f));
            mb.Box(new Vector3(0.094f, 0.018f, 0), new Vector3(0.012f, 0.036f, 0.2f), Mats.Shade(body, 0.75f));
            // a sheet of water
            if (!broken) mb.Box(new Vector3(0, 0.008f, 0.03f), new Vector3(0.16f, 0.004f, 0.16f), new Color32(150, 200, 210, 255));
            mb.Pop();
            // the ribbed hose from the pump in the pond, over the edge and into the side of the box
            var path = new List<Vector3> { new Vector3(-w * 0.5f - 0.01f, 0.1f, zc), new Vector3(-w * 0.5f - 0.05f, 0.09f, 0.06f),
                new Vector3(-w * 0.5f - 0.04f, 0.05f, 0.19f), new Vector3(-w * 0.5f - 0.03f, -0.04f, 0.25f),
                new Vector3(-w * 0.5f - 0.02f, -0.11f, 0.26f) };
            var rad = new List<float> { 0.022f, 0.022f, 0.022f, 0.022f, 0.022f };
            mb.Tube(path, rad, 8, hose);
            for (int i = 0; i < 9; i++)
            {
                float t = (i + 0.5f) / 9f;
                int a = Mathf.Min(path.Count - 2, (int)(t * (path.Count - 1)));
                float f = t * (path.Count - 1) - a;
                var p = Vector3.Lerp(path[a], path[a + 1], f);
                var dir = (path[a + 1] - path[a]).normalized;
                mb.Push(p, Quaternion.FromToRotation(Vector3.up, dir));
                mb.Torus(Vector3.zero, 0.022f, 0.005f, 10, 3, Mats.Shade(hose, 1.4f));
                mb.Pop();
            }
            mb.Cylinder(new Vector3(-w * 0.5f - 0.02f, -0.14f, 0.26f), 0.04f, 0.035f, 0.035f, 10, black); // the strainer basket on the pump
            if (uv)
            {
                // UV clarifier: a grey tube along the back, a little window glowing violet while it works
                mb.Push(new Vector3(0, 0.024f + h * 0.78f, zc - d * 0.5f - 0.05f), Quaternion.Euler(0, 0, 90));
                mb.Cylinder(new Vector3(0, -w * 0.42f, 0), w * 0.84f, 0.035f, 0.035f, 14, C("c8ccd0"));
                mb.Cylinder(new Vector3(0, -w * 0.46f, 0), 0.04f, 0.038f, 0.038f, 14, C("3a3e44"));
                mb.Cylinder(new Vector3(0, w * 0.42f, 0), 0.04f, 0.038f, 0.038f, 14, C("3a3e44"));
                mb.Pop();
                mb.Box(new Vector3(0, 0.024f + h * 0.78f, zc - d * 0.5f - 0.086f), new Vector3(0.08f, 0.018f, 0.004f), broken ? C("332a40")
                    : G("b070ff"));
                // its power cable, off to the lawn
                var cable = new List<Vector3> { new Vector3(w * 0.42f, 0.024f + h * 0.78f, zc - d * 0.5f - 0.05f),
                    new Vector3(w * 0.5f + 0.04f, 0.04f, zc - d * 0.5f - 0.06f),
                    new Vector3(w * 0.5f + 0.1f, 0.006f, zc - d * 0.5f - 0.02f) };
                mb.Tube(cable, new List<float> { 0.006f, 0.006f, 0.006f }, 5, black);
            }
            if (broken) Cracks(mb, new Vector3(0, 0.024f + h * 0.4f, zc - d * 0.5f - 0.002f), rng);
        }

        /// <summary>Weatherproof pond air pump on the coping (+z is the water): a louvred box under a rain hood, air
        /// lines over the edge to stones on the pond floor (two on the Aerator, four on the Koi Air Station).</summary>
        static void PondAirPump(MB mb, bool pro, bool broken, System.Random rng)
        {
            Color32 body = broken ? C("6a6e70")
                : pro ? C("e8e6de")
                : C("5a7a5a"), hood = broken ? C("55585a") : pro ? C("3a4a5a") : C("2e4430"), black = C("1e2022");
            float w = pro ? 0.3f : 0.22f, h = pro ? 0.16f : 0.13f, d = pro ? 0.2f : 0.16f, zc = -0.04f;
            for (int i = 0; i < 4; i++)
                mb.Cylinder(new Vector3((i % 2 == 0 ? -1 : 1) * w * 0.38f, 0, zc + (i < 2 ? -1 : 1) * d * 0.34f), 0.016f, 0.014f, 0.012f, 8,
                    black);
            mb.RoundBox(new Vector3(0, 0.016f + h * 0.5f, zc), new Vector3(w, h, d), 0.025f, body, 3);
            // louvres on both long sides
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < 4; i++)
                    mb.Box(new Vector3(0, 0.016f + h * (0.25f + i * 0.15f), zc + sd * (d * 0.5f + 0.002f)),
                        new Vector3(w * 0.6f, 0.01f, 0.006f), Mats.Shade(body, 0.7f));
            // the rain hood, sloped back from the pond
            mb.Push(new Vector3(0, 0.016f + h + 0.02f, zc - 0.01f), Quaternion.Euler(-8, 0, 0));
            mb.RoundBox(Vector3.zero, new Vector3(w + 0.05f, 0.022f, d + 0.06f), 0.01f, hood, 2);
            mb.Pop();
            // power lamp
            mb.Sphere(new Vector3(w * 0.32f, 0.016f + h * 0.7f, zc - d * 0.5f - 0.004f), 0.008f, broken ? C("402020") : G("40ff70"), 4, 6);
            // air lines: out of the pond side, over the coping lip and down into the water
            int n = pro ? 4 : 2;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * 0.045f;
                var path = new List<Vector3> { new Vector3(x, 0.016f + h * 0.35f, zc + d * 0.5f),
                    new Vector3(x * 1.3f, 0.016f + h * 0.4f, zc + d * 0.5f + 0.07f), new Vector3(x * 1.8f, 0.03f, 0.2f),
                    new Vector3(x * 2.2f, -0.06f, 0.24f), new Vector3(x * 2.4f, -0.12f, 0.25f) };
                mb.Tube(path, new List<float> { 0.006f, 0.006f, 0.006f, 0.006f, 0.006f }, 5, C("b8e0c8"));
                mb.Cylinder(new Vector3(x, 0.016f + h * 0.35f - 0.008f, zc + d * 0.5f - 0.004f), 0.016f, 0.009f, 0.009f, 6, black);
            }
            if (broken) Cracks(mb, new Vector3(0, 0.016f + h * 0.5f, zc - d * 0.5f - 0.002f), rng);
        }

        static void Cracks(MB mb, Vector3 at, System.Random rng)
        {
            Color32 k = C("120c08");
            for (int i = 0; i < 3; i++)
            {
                var p = new List<Vector3>();
                var r = new List<float>();
                Vector3 cur = at;
                for (int j = 0; j < 4; j++)
                {
                    p.Add(cur);
                    r.Add(0.0025f);
                    cur += new Vector3(((float)rng.NextDouble() - 0.5f) * 0.04f, ((float)rng.NextDouble() - 0.5f) * 0.04f, 0.0005f);
                }
                mb.Tube(p, r, 3, k, false);
            }
            mb.Sphere(at + new Vector3(0.02f, 0.02f, 0), 0.008f, C("1a1a1a"), 4, 5);
        }
    }
}
