using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What the rooms of the cave are furnished with: lamps, panes of glass with the blue of deep water behind them, corals,
    /// crystals, lanterns, paths, rails, signs, fish and people.</summary>
    public sealed partial class SeaCave
    {
        /// <summary>A place in the cave with a frame of its own: whatever is put into it is measured from there.</summary>
        internal sealed class Nook
        {
            public readonly Transform t;
            readonly Cavern cave;
            readonly Vector3 o;
            readonly Quaternion q, back;

            public Nook(Transform root, Cavern cave, string name, Vector3 o, float yaw = 0)
            {
                t = new GameObject(name).transform;
                t.SetParent(root, false);
                t.localPosition = this.o = o;
                t.localRotation = q = Quaternion.Euler(0, yaw, 0);
                back = Quaternion.Inverse(q);
                this.cave = cave;
            }

            public Vector3 P(Vector3 v) => o + q * v;
            public Vector3 In(Vector3 p) => back * (p - o);
            public Vector3 Turned(Vector3 d) => q * d;

            public bool Hit(Vector3 from, Vector3 dir, float far, out Vector3 p, out Vector3 n)
            {
                bool hit = cave.Hit(P(from), q * dir, far, out p, out n);
                p = In(p);
                n = back * n;
                return hit;
            }
        }

        static Color32 Cc(string h) => Mats.C32(h);
        static Color32 Gl(string h) => Mats.Glow(Mats.C32(h));
        static float Rn(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static Material RockMat(float max) => Mats.Lamplit(Mats.Toon(Color.white, null, false, 0.04f, 0f, "rock" + max), max);

        static readonly Color Amber = new Color(1f, 0.68f, 0.34f), Blue = new Color(0.6f, 0.86f, 1f), Day = new Color(1f, 0.94f, 0.78f);
        static readonly string[] Warm = { "ff7a5a", "ff9ac0", "ffb84a", "f05a8a", "c86ae0", "ffd86a", "5ac8b8" },
            Cool = { "6a8aff", "b07af0", "4ad0d0", "f08ad0", "7ae0a0", "ffa0b8" },
                Reefy = { "ff6a6a", "ffa04a", "ffe06a", "e070d0", "7ad06a", "ff8ab0" };

        /// <summary>Things that glow of their own accord and keep their colour (the usual glow burns out to white).</summary>
        static Material Soft(float glow)
        {
            var m = new Material(Mats.Toon(Color.white, null, false, 0.1f, 0f, "soft")) { name = "Soft" };
            m.SetFloat("_GlowStrength", glow);
            return m;
        }

        // ------------------------------------------------------------------ light
        static void Lamp(Nook n, Vector3 at, Color c, float range, float k, bool wet = false)
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(n.t, false);
            l.transform.localPosition = at;
            l.type = LightType.Point;
            l.cullingMask = wet ? 1 << Layers.Wet : ~(1 << Layers.Wet);
            l.color = c;
            l.range = range;
            l.intensity = k;
            l.shadows = LightShadows.None;
        }

        static void Beam(Nook n, Vector3 at, Vector3 to, Color c, float angle, float range, float k, Vector3? cookie = null,
            bool wet = false)
        {
            var l = new GameObject("Beam").AddComponent<Light>();
            l.transform.SetParent(n.t, false);
            l.transform.localPosition = at;
            l.transform.localRotation = Quaternion.LookRotation(to - at, Mathf.Abs((to - at).normalized.y) > 0.95f ? Vector3.forward
                : Vector3.up);
            l.type = LightType.Spot;
            l.cullingMask = wet ? 1 << Layers.Wet : ~(1 << Layers.Wet);
            l.renderMode = LightRenderMode.ForcePixel;
            l.color = c;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.6f;
            l.range = range;
            l.intensity = k;
            l.shadows = LightShadows.None;
            if (cookie != null) l.cookie = TankLight.Cookies(cookie.Value)[2];
        }

        /// <summary>A soft shaft of light (only adds, so it never darkens anything).</summary>
        static void Shaft(Nook n, Vector3 top, Vector3 foot, float r0, float r1, Color c, float k, int count, System.Random r)
        {
            var mb = new MB { keepFlush = true };
            var side = Vector3.Cross(foot - top, Vector3.forward).normalized;
            for (int i = 0; i < count; i++)
            {
                float u = Rn(r, -1f, 1f), w = Rn(r, 0.12f, 0.4f), zz = Rn(r, -1f, 1f);
                Vector3 a = top + side * (u * r0) + Vector3.forward * (zz * r0),
                    b = foot + side * (u * r1 + Rn(r, -0.2f, 0.2f) * r1) + Vector3.forward * (zz * r1);
                Color32 on = c, off = c;
                on.a = (byte)(255 * k * Rn(r, 0.5f, 1f));
                off.a = 0;
                // (three strips across: bright in the middle, nothing at the edges)
                int v = mb.VertCount;
                foreach (float t in new[] { 0f, Rn(r, 0.12f, 0.3f), 1f })
                {
                    var m = Vector3.Lerp(a, b, t);
                    var s0 = side * (w * Mathf.Lerp(r0, r1, t));
                    mb.Vert(m - s0, Vector3.back, Vector2.zero, off);
                    mb.Vert(m, Vector3.back, Vector2.zero, t > 0 && t < 1 ? on : off);
                    mb.Vert(m + s0, Vector3.back, Vector2.zero, off);
                }
                foreach (int q in new[] { v, v + 1, v + 3, v + 4 }) mb.Quad(q, q + 1, q + 4, q + 3);
            }
            Put(n, "Shaft", mb, default, 0, Mats.Particle(null, true), false);
        }

        // ------------------------------------------------------------------ things
        static GameObject Put(Nook n, string name, MB mb, Vector3 at = default, float yaw = 0, Material mat = null, bool shadows = true)
        {
            var go = Mats.MakeObj(name, mb.ToMesh(name), mat != null ? mat : Mats.Vertex, n.t, shadows);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        /// <summary>The same in lumps (each of them gets its own eight lights).</summary>
        static void PutCells(Nook n, string name, MB mb, float size, Material mat, bool shadows = false, bool wet = false)
        {
            foreach (var c in mb.Cells(size)) if (c.VertCount > 0) Put(n, name, c, default, 0, mat, shadows).layer = wet ? Layers.Wet : 0;
        }

        /// <summary>Something nobody sees but everybody bumps into.</summary>
        static void Solid(Nook n, Vector3 c, Vector3 size, float yaw = 0, bool playersOnly = false, string name = "Solid")
        {
            var go = new GameObject(name) { layer = playersOnly ? Layers.PlayerBlock : 0 };
            go.transform.SetParent(n.t, false);
            go.transform.localPosition = c;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>A line nobody walks across.</summary>
        static void Fence(Nook n, bool ring, params Vector3[] p)
        {
            for (int i = ring ? 0 : 1; i < p.Length; i++)
            {
                Vector3 a = p[(i + p.Length - 1) % p.Length], b = p[i], d = b - a;
                Solid(n, (a + b) * 0.5f + Vector3.up * 1.4f, new Vector3(0.24f, 3.2f, d.magnitude + 0.12f), Mathf.Atan2(d.x, d.z)
                    * Mathf.Rad2Deg, true);
            }
        }

        static Vector3[] Ring(Vector3 c, float r, int k)
        {
            var p = new Vector3[k];
            for (int i = 0; i < k; i++) p[i] = c + new Vector3(Mathf.Cos(i * Mathf.PI * 2f / k), 0, Mathf.Sin(i * Mathf.PI * 2f / k)) * r;
            return p;
        }

        // ------------------------------------------------------------------ glass and water
        /// <summary>Water behind a pane: the further away something in it is, the bluer it gets.</summary>
        static Material Haze(Color near, Color far, float density)
        {
            var m = Mats.Water();
            m.SetColor("_ShallowColor", near);
            m.SetColor("_DeepColor", far);
            m.SetFloat("_Density", density);
            m.SetFloat("_WaveAmp", 0);
            m.renderQueue = 2990;
            return m;
        }

        static Material Clear(float a = 0.08f)
        {
            var m = Mats.Glass();
            m.SetColor("_Tint", new Color(0.62f, 0.88f, 1f, a));
            return m;
        }

        /// <summary>The streaks on the glass are drawn from the local position. Panes this small, blown up again, have none.</summary>
        const float Tiny = 0.001f;

        static readonly Color32 NoFoam = new Color32(255, 255, 255, 0);

        /// <summary>A pane of glass across the opening (it looks towards -z), the water right behind it.</summary>
        static void Pane(Nook n, Vector3 c, Vector2 size, Material haze, System.Func<Vector3, float> open = null)
        {
            const int Nx = 40, Ny = 28;
            foreach (bool water in new[] { true, false })
            {
                var mb = new MB { keepFlush = true };
                float z = water ? 0.06f : 0f;
                Vector3 At(int i, int k) => new Vector3((i / (float)Nx - 0.5f) * size.x, (k / (float)Ny - 0.5f) * size.y, z);
                for (int k = 0; k <= Ny; k++)
                    for (int i = 0; i <= Nx; i++) mb.Vert(At(i, k) * Tiny, Vector3.back,
                        new Vector2(0.1f + 0.8f * i / Nx, 0.1f + 0.8f * k / Ny), NoFoam);
                for (int k = 0; k < Ny; k++)
                    for (int i = 0; i < Nx; i++)
                    {
                        if (open != null && open(c + (At(i, k) + At(i + 1, k + 1)) * 0.5f) > 0.5f) continue;
                        int q = k * (Nx + 1) + i;
                        mb.Tri(q, q + Nx + 1, q + Nx + 2);
                        mb.Tri(q, q + Nx + 2, q + 1);
                    }
                Put(n, water ? "Haze" : "Pane", mb, c, 0, water ? haze : Clear(), false).transform.localScale = Vector3.one / Tiny;
            }
        }

        /// <summary>Any curved pane: `at(u, v, out n)` for u, v in 0..1 is a point on it, n looks at the visitors.</summary>
        delegate Vector3 Skin(float u, float v, bool water, out Vector3 n);

        static void Curved(Nook n, int nu, int nv, Skin at, Material haze, bool both)
        {
            foreach (bool water in new[] { true, false })
            {
                var mb = new MB { keepFlush = true };
                for (int k = 0; k <= nv; k++)
                    for (int i = 0; i <= nu; i++)
                    {
                        var p = at(i / (float)nu, k / (float)nv, water, out var nn);
                        mb.Vert(p * Tiny, nn, new Vector2(0.1f + 0.8f * i / nu, 0.5f), NoFoam);
                    }
                for (int k = 0; k < nv; k++)
                    for (int i = 0; i < nu; i++)
                    {
                        int q = k * (nu + 1) + i;
                        mb.Quad(q, q + 1, q + nu + 2, q + nu + 1);
                        if (water && both) mb.Quad(q, q + nu + 1, q + nu + 2, q + 1);
                    }
                Put(n, water ? "Haze" : "Pane", mb, default, 0, water ? haze : Clear(0.07f),
                    false).transform.localScale = Vector3.one / Tiny;
            }
        }

        // ------------------------------------------------------------------ what grows in a tank
        static Material reefMat;

        /// <summary>Corals wherever a ray from somewhere in the tank meets its rock.</summary>
        static void Reef(Nook nook, Vector3 c, Vector3 half, int count, float size, System.Random r, string[] tones, System.Func<Vector3,
            bool> ok = null)
        {
            MB solid = new MB { keepFlush = true }, leaf = new MB { keepFlush = true };
            for (int i = 0; i < count; i++)
            {
                var o = c + new Vector3(Rn(r, -1, 1) * half.x, Rn(r, -0.6f, 1) * half.y, Rn(r, -1, 1) * half.z);
                if (!nook.Hit(o, new Vector3(Rn(r, -0.6f, 0.6f), -1f, Rn(r, -0.2f, 1f)), 9f, out var p, out var nn) || ok != null
                    && !ok(p)) continue;
                var col = Cc(tones[r.Next(tones.Length)]);
                var pale = Color32.Lerp(col, new Color32(255, 255, 255, 255), 0.55f);
                float s = size * Rn(r, 0.7f, 1.35f);
                p -= nn * 0.05f;
                var up = (nn + Vector3.up * 0.8f).normalized;
                switch (r.Next(7))
                {
                    case 0:
                    case 1:
                        for (int k = 0; k < 4; k++)
                            Flora.Staghorn(solid, r, p + new Vector3(Rn(r, -1, 1), 0, Rn(r, -1, 1)) * (s * 0.16f), up, s * 0.34f, s
                                * 0.055f, col, pale, 2);
                        break;
                    case 2: Flora.Brain(solid, r, p, up, s * 0.36f, col, Mats.Shade(col, 0.55f)); break;
                    case 3: Flora.Tubes(solid, r, p, up, 6, s * 0.75f, s * 0.09f, col, pale); break;
                    case 4: Flora.Fan(leaf, r, p, up, Vector3.right, s * 1.1f, col, 0.2f); break;
                    case 5: Flora.Anemone(solid, leaf, r, p, up, s * 0.4f, Mats.Shade(col, 0.7f), col, pale, 0.3f); break;
                    default:
                        for (int k = 0; k < 5; k++)
                            solid.Sphere(p + new Vector3(Rn(r, -1, 1), Rn(r, 0, 0.4f), Rn(r, -1, 1)) * (s * 0.3f), s * Rn(r, 0.1f, 0.2f),
                                Mats.Shade(col, Rn(r, 0.85f, 1.1f)), 6, 9);
                        break;
                }
            }
            if (reefMat == null) reefMat = Mats.Lamplit(Mats.Toon(Color.white, null, true, 0.06f, 0f, "reef"), 1.25f);
            PutCells(nook, "Reef", solid, 5f, reefMat, false, true);
            PutCells(nook, "ReefLeaf", leaf, 5f, Flora.Leafy(0.1f, 3f), false, true);
        }

        /// <summary>A strand of giant kelp from the bed up to the light.</summary>
        static void Kelp(MB stem, MB leaf, Vector3 at, float top, System.Random r)
        {
            var p = new List<Vector3>();
            var w = new List<float>();
            float ph = Rn(r, 0f, 6.28f);
            for (int k = 0; k <= 16; k++)
            {
                float u = k / 16f;
                float sway = 0.5f * Mathf.Sqrt(u);
                p.Add(at + new Vector3((Mathf.Sin(u * 7f + ph) - Mathf.Sin(ph)) * sway, u * top, (Mathf.Cos(u * 5.5f + ph) - Mathf.Cos(ph))
                    * sway));
                w.Add(Mathf.Lerp(0.05f, 0.02f, u));
            }
            stem.Tube(p, w, 6, Cc("3a441a"));
            int n = (int)(top * 5f);
            for (int k = 0; k < n; k++)
            {
                float u = 0.06f + 0.92f * k / n;
                int j = Mathf.Min((int)(u * 16f), 15);
                var q = Vector3.Lerp(p[j], p[j + 1], u * 16f - j);
                var d = Quaternion.Euler(0, k * 137f + ph * 57f, 0) * Vector3.forward;
                Color32 c0 = k % 3 == 0 ? Cc("6e6c14") : k % 3 == 1 ? Cc("33581a") : Cc("507020"),
                    c1 = Color32.Lerp(c0, Cc("b89a28"), 0.35f);
                Flora.Leaf(leaf, q, (d + Vector3.up * Rn(r, 0.7f, 1.5f)).normalized, Vector3.up, Rn(r, 1.1f, 1.9f), Rn(r, 0.5f, 0.8f),
                    0.8f, c0, c1, 0.8f, 6, 0.3f);
            }
        }

        static void Gem(MB mb, Vector3 at, Vector3 dir, float len, float r, Color32 body, Color32 tip)
        {
            mb.Push(at, Quaternion.FromToRotation(Vector3.up, dir.normalized));
            mb.Cylinder(Vector3.zero, len * 0.7f, r * 0.82f, r, 6, body, false);
            mb.Cylinder(new Vector3(0, len * 0.7f, 0), len * 0.3f, r, 0.001f, 6, tip, false);
            mb.Pop();
        }

        static Material gemMat;

        /// <summary>Crystals out of the rock where the ray from o along d meets it, and the light they give.</summary>
        static void Gems(Nook n, Vector3 o, Vector3 d, string body, string tip, Color light, int count, float size, System.Random r,
            float k = 3.2f)
        {
            if (!n.Hit(o, d, 12f, out var p, out var nn)) return;
            var mb = new MB { keepFlush = true };
            Color32 a = Cc(body), b = Cc(tip);
            a.a = 170;
            b.a = 60;
            for (int i = 0; i < count; i++)
            {
                var off = Vector3.ProjectOnPlane(new Vector3(Rn(r, -1, 1), Rn(r, -1, 1), Rn(r, -1, 1)), nn) * 0.75f;
                float big = Mathf.Lerp(1.5f, 0.45f, off.magnitude / 0.9f) * Rn(r, 0.75f, 1.15f) * size;
                Gem(mb, p + off * size - nn * 0.18f, nn * 1.3f + off * 0.9f + Vector3.up * 0.35f, big, big * 0.13f, a, b);
            }
            if (gemMat == null) gemMat = Soft(0.42f);
            Put(n, "Gems", mb, default, 0, gemMat, false);
            Lamp(n, p + nn * 2.1f, light, 6.5f, k);
        }

        // ------------------------------------------------------------------ what stands by the path
        static Material flameMat;

        static void Lantern(Nook n, Vector3 at, float k)
        {
            MB mb = new MB { keepFlush = true }, glow = new MB { keepFlush = true };
            mb.Cylinder(Vector3.zero, 0.5f, 0.15f, 0.1f, 7, Cc("5a5a60"));
            mb.Cylinder(new Vector3(0, 0.5f, 0), 0.05f, 0.17f, 0.17f, 7, Cc("46464c"));
            glow.Cylinder(new Vector3(0, 0.55f, 0), 0.2f, 0.11f, 0.11f, 8, Gl("ffb45a"));
            mb.Cone(new Vector3(0, 0.75f, 0), 0.16f, 0.2f, 7, Cc("46464c"));
            Put(n, "Lantern", mb, at, 0, null, false);
            if (flameMat == null) flameMat = Soft(1.05f);
            Put(n, "Flame", glow, at, 0, flameMat, false);
            if (k > 0) Lamp(n, at + new Vector3(0, 1.0f, 0), Amber, 5.5f, k);
        }

        /// <summary>A path of worn stone slabs along a line.</summary>
        static void Slabs(Nook n, System.Func<float, Vector3> line, float len, float wide, string a, string b, System.Random r,
            System.Func<Vector3, bool> ok = null)
        {
            var mb = new MB { keepFlush = true };
            Color32 ca = Cc(a), cb = Cc(b);
            for (float s = 0; s < len; s += 0.86f)
            {
                Vector3 p = line(s), d = (line(s + 0.1f) - p).normalized, side = new Vector3(d.z, 0, -d.x);
                float off = r.Next(2) * 0.35f;
                for (float x = -wide * 0.5f + off; x < wide * 0.5f; x += 1.12f)
                {
                    var c = p + side * (x + 0.35f);
                    if (ok != null && !ok(c)) continue;
                    mb.Push(c + Vector3.up * Rn(r, 0.02f, 0.038f), Quaternion.LookRotation(d) * Quaternion.Euler(0, Rn(r, -2.5f, 2.5f), 0));
                    mb.RoundBox(Vector3.zero, new Vector3(1.07f, 0.12f, 0.8f), 0.04f, Color32.Lerp(ca, cb, (float)r.NextDouble()), 1);
                    mb.Pop();
                }
            }
            PutCells(n, "Slabs", mb, 4f, RockMat(1.15f));
        }

        /// <summary>Posts and ropes; nobody gets over them.</summary>
        static void Rail(Nook n, float h, params Vector3[] p)
        {
            var mb = new MB { keepFlush = true };
            for (int i = 0; i < p.Length; i++)
            {
                mb.Cylinder(p[i], h, 0.06f, 0.05f, 8, Cc("6b4a30"));
                mb.Sphere(p[i] + Vector3.up * h, 0.075f, Cc("8a6440"), 6, 8);
                if (i == 0) continue;
                foreach (float y in new[] { h - 0.1f, h * 0.5f })
                {
                    var l = new List<Vector3>();
                    var w = new List<float>();
                    for (int k = 0; k <= 8; k++)
                    {
                        float t = k / 8f;
                        l.Add(Vector3.Lerp(p[i - 1], p[i], t) + Vector3.up * (y - 0.16f * 4f * t * (1 - t)));
                        w.Add(0.026f);
                    }
                    mb.Tube(l, w, 6, Cc("d8c49a"));
                }
            }
            Put(n, "Rail", mb, default, 0, null, false);
            Fence(n, false, p);
        }

        /// <summary>A sign (its front looks along +z of `rot`).</summary>
        static GameObject Board(Nook n, string text, Vector3 at, Quaternion rot, Vector2 size, float letter)
        {
            var mb = new MB();
            mb.RoundBox(Vector3.zero, new Vector3(size.x, size.y, 0.1f), 0.04f, Cc("6b4a30"), 1);
            mb.RoundBox(new Vector3(0, 0, 0.03f), new Vector3(size.x - 0.12f, size.y - 0.12f, 0.08f), 0.03f, Cc("16384e"), 1);
            var go = Put(n, "Board", mb, at, 0, null, false);
            go.transform.localRotation = rot;
            Locations.Label(go.transform, text, new Vector3(0, 0, 0.075f), 0, letter, Mats.Hex("eafaff"));
            return go;
        }

        /// <summary>A desk with the name of the tank on it; the reader stands at -z of it and looks at the tank.</summary>
        static void Lectern(Nook n, string text, Vector3 at)
        {
            var mb = new MB { keepFlush = true };
            mb.Cylinder(Vector3.zero, 0.92f, 0.07f, 0.055f, 8, Cc("6b4a30"));
            mb.Cylinder(Vector3.zero, 0.07f, 0.2f, 0.17f, 10, Cc("4a3524"));
            Put(n, "Post", mb, at, 0, null, false);
            Board(n, text, at + new Vector3(0, 0.98f, 0), Quaternion.Euler(-48f, 180f, 0), new Vector2(0.24f + text.Length * 0.077f, 0.34f),
                0.17f);
            Solid(n, at + new Vector3(0, 0.6f, 0), new Vector3(0.5f, 1.2f, 0.4f), 0, true);
        }

        // ------------------------------------------------------------------ who lives here
        /// <summary>Somebody who stands there and looks.</summary>
        void Visitor(Nook n, int look, float x, float z, float yaw, float y = 0.07f)
        {
            var h = new GameObject("Visitor").transform;
            h.SetParent(n.t, false);
            h.localPosition = new Vector3(x, y, z);
            h.localRotation = Quaternion.Euler(0, yaw, 0);
            CharArt.Build(h, CharArt.NpcLook(0, look), 0);
            life.Guest(h);
        }

        /// <summary>Somebody who walks up and down a line (plan coordinates).</summary>
        void Stroller(Nook n, int look, float speed, float start, params Vector3[] line)
        {
            var h = new GameObject("Stroller").transform;
            h.SetParent(n.t, false);
            life.Walk(h, CharArt.Build(h, CharArt.NpcLook(0, look), 0), line, speed, start);
        }

        static Transform Fishy(Nook n, string species, float len, float phase)
        {
            var s = FishDB.ByName(species);
            if (s == null)
            {
                Debug.LogError("[TF] cave: no fish called " + species);
                return null;
            }
            var v = FishArt.Get(s);
            var go = Mats.MakeObj(species, v.mesh, v.Mats, n.t, false);
            go.layer = Layers.Wet;
            go.transform.localScale = Vector3.one * (len / Mathf.Max(0.01f, v.mesh.bounds.size.z));
            var b = new MaterialPropertyBlock();
            b.SetFloat(Mats._SwimAmp, v.swimAmp);
            b.SetFloat(Mats._SwimFreq, v.swimFreq);
            b.SetFloat(Mats._SwimPhase, phase * 17f);
            go.GetComponent<MeshRenderer>().SetPropertyBlock(b);
            return go.transform;
        }

        /// <summary>A shoal that goes round and round: c = the middle of its round, a / b = how wide it is across and in depth.</summary>
        void Shoal(Nook n, string species, int count, float len, Vector3 c, float a, float b, Vector3 spread, float speed, System.Random r)
        {
            float start = Rn(r, 0f, 6.28f), way = r.Next(2) == 0 ? -1f : 1f, wave = Rn(r, 0.1f, 0.3f);
            int id = ++shoals;
            for (int i = 0; i < count; i++)
            {
                var t = Fishy(n, species, len * Rn(r, 0.8f, 1.2f), Rn(r, 0f, 1f));
                if (t == null) return;
                float lag = Rn(r, -1f, 1f) * spread.x / Mathf.Max(0.5f, (a + b) * 0.5f), wide = Rn(r, -0.5f, 0.5f) * spread.z;
                life.Swim(t, n.t, c + new Vector3(0, Rn(r, -1f, 1f) * spread.y, 0), a + wide, b + wide, wave, start + lag, speed * way, 0f,
                    id);
            }
        }

        int shoals;

        /// <summary>Something big on its round.</summary>
        void Beast(Nook n, MB mb, float len, float amp, float freq, float flap, Vector3 c, float a, float b, float wave, float start,
            float speed, float bank)
        {
            var go = Put(n, "Beast", mb, default, 0, null, false);
            go.layer = Layers.Wet;
            SeaGiants.Undulate(go, len, amp, freq, 2.2f, flap);
            life.Swim(go.transform, n.t, c, a, b, wave, start, speed, bank);
        }
    }
}
