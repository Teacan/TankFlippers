using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Tanks that aren't boxes: bent panes, their water, stand and frame.</summary>
    public partial class TankView
    {
        // ------------------------------------------------------------------ unusual shapes (Glass Act)
        bool shaped;
        List<Vector2> outline;
        /// <summary>The outline of a tank with bent or slanted glass (null = a plain box).</summary>
        public List<Vector2> Bent => shaped ? outline : null;

        /// <summary>The glass of pane i along the shape's outline, in the pane's own space (x along its chord, z outward).
        /// Dirt maps by local x/y, so the usual pane dirt / cleaning works on the bent glass too.</summary>
        Mesh ShapedPane(int i, Transform pane, float ph, out List<Vector2> local, out float total)
        {
            var line = TankShape.Pane(spec.shape, spec.size, i);
            var mb = new MB();
            local = new List<Vector2>();
            var white = new Color32(255, 255, 255, 255);
            var parentToPane = Quaternion.Inverse(pane.localRotation);
            Vector3 L(Vector2 p, float y) => parentToPane * (new Vector3(p.x, glassBottom + y, p.y) - pane.localPosition);
            total = 0;
            for (int k = 0; k < line.Count - 1; k++) total += (line[k + 1] - line[k]).magnitude;
            foreach (var p in line) { var lp = L(p, 0); local.Add(new Vector2(lp.x, lp.z)); }
            float u = 0;
            for (int k = 0; k < line.Count - 1; k++)
            {
                var p = line[k];
                var q = line[k + 1];
                var dd = (q - p).normalized;
                var nw = new Vector3(-dd.y, 0, dd.x);
                var n = parentToPane * nw;
                float len = (q - p).magnitude;
                int a = mb.Vert(L(p, 0), n, new Vector2(u / total, 0), white);
                int b = mb.Vert(L(q, 0), n, new Vector2((u + len) / total, 0), white);
                int c = mb.Vert(L(q, ph), n, new Vector2((u + len) / total, 1), white);
                int d = mb.Vert(L(p, ph), n, new Vector2(u / total, 1), white);
                mb.Quad(a, b, c, d);
                u += len;
            }
            return mb.ToMesh("pane");
        }

        /// <summary>A collider copy of a bent pane that rays hit from inside the tank too (brush, net, fish view).</summary>
        static Mesh DoubleSided(Mesh m)
        {
            var v = m.vertices;
            var t = m.triangles;
            var t2 = new int[t.Length * 2];
            for (int i = 0; i < t.Length; i += 3)
            {
                t2[i] = t[i];
                t2[i + 1] = t[i + 1];
                t2[i + 2] = t[i + 2];
                t2[t.Length + i] = t[i];
                t2[t.Length + i + 1] = t[i + 2];
                t2[t.Length + i + 2] = t[i + 1];
            }
            var c = new Mesh { name = "panecol" };
            c.vertices = v;
            c.triangles = t2;
            c.RecalculateBounds();
            return c;
        }

        /// <summary>The outward normal of a pane at a world point (bent panes turn along their length).</summary>
        public static Vector3 GlassOutward(DirtSurface ds, Vector3 world)
        {
            if (ds == null) return Vector3.forward;
            if (ds.mapper == null) return ds.transform.forward;
            var tv = ds.GetComponentInParent<TankView>();
            var c = ds.GetComponent<Collider>();
            if (tv != null && c != null)
            {
                var mid = tv.transform.position;
                mid.y = world.y;
                var dir = world - mid;
                dir.y = 0;
                if (dir.sqrMagnitude > 1e-6f)
                {
                    dir.Normalize();
                    if (c.Raycast(new Ray(world + dir * 0.6f * tv.K, -dir), out var h, 1.2f * tv.K))
                        return Vector3.Dot(h.normal, dir) > 0 ? h.normal : -h.normal;
                    return dir;
                }
            }
            return ds.transform.forward;
        }

        /// <summary>World point → unrolled pane coordinates: x = distance along the bent glass (centred), y as usual.</summary>
        static System.Func<Vector3, Vector3> Unroller(Transform pane, List<Vector2> line, float total)
        {
            var cum = new float[line.Count];
            for (int k = 1; k < line.Count; k++) cum[k] = cum[k - 1] + (line[k] - line[k - 1]).magnitude;
            return world =>
            {
                var lp = pane.InverseTransformPoint(world);
                var q = new Vector2(lp.x, lp.z);
                float best = float.MaxValue, at = 0;
                for (int k = 0; k < line.Count - 1; k++)
                {
                    var a = line[k];
                    var ab = line[k + 1] - a;
                    float l2 = ab.sqrMagnitude;
                    float f = l2 > 1e-8f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / l2) : 0f;
                    float d = (a + ab * f - q).sqrMagnitude;
                    if (d < best) { best = d; at = cum[k] + Mathf.Sqrt(l2) * f; }
                }
                return new Vector3(at - total * 0.5f, lp.y, lp.z);
            };
        }

        void ShapedWater(MB mb, Color32 surf, Color32 body)
        {
            var o = TankShape.Offset(outline, -0.004f);
            var c = Vector2.zero;
            foreach (var p in o) c += p;
            c /= o.Count;
            var ext = TankShape.Extents(spec.shape, spec.size);
            Vector2 UV(Vector2 p) => new Vector2(p.x / (ext.x * 2f) + 0.5f, p.y / (ext.y * 2f) + 0.5f);
            // top: rings from the middle out to the glass, so the waves have vertices to move
            const int rings = 6;
            int ct = mb.Vert(new Vector3(c.x, 1, c.y), Vector3.up, UV(c), surf);
            int prev = -1;
            for (int r = 1; r <= rings; r++)
            {
                float f = (float)r / rings;
                int st = mb.VertCount;
                foreach (var p in o)
                {
                    var q = Vector2.Lerp(c, p, f);
                    mb.Vert(new Vector3(q.x, 1, q.y), Vector3.up, UV(q), surf);
                }
                for (int i = 0; i < o.Count; i++)
                {
                    int i1 = (i + 1) % o.Count;
                    if (r == 1) mb.Tri(ct, st + i, st + i1);
                    else mb.Quad(prev + i, st + i, st + i1, prev + i1);
                }
                prev = st;
            }
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                var dd = (q - p).normalized;
                var n = new Vector3(-dd.y, 0, dd.x);
                SideQuad(mb, new Vector3(p.x, 0, p.y), new Vector3(q.x, 0, q.y), new Vector3(q.x, 1, q.y), new Vector3(p.x, 1, p.y), n,
                    body, surf);
            }
        }

        /// <summary>The floor of the bulges outside the gravel bed (same colours as the substrate).</summary>
        void BuildBulgeFloor(float baseH)
        {
            var (ca, cb, cc) = SubstrateColors(spec.substrate & 63);
            var mb = new MB();
            TankShape.Prism(mb, TankShape.Offset(outline, -0.004f), glassBottom, glassBottom + baseH * 0.45f, (Color32)cb,
                (Color32)Color.Lerp(ca, cc, 0.3f), false);
            Mats.MakeObj("BulgeFloor", mb.ToMesh("bulgefloor"), Mats.Vertex, transform, false);
        }

        void BuildShapedStand(float h, System.Random rng)
        {
            var mb = new MB();
            var o = TankShape.Offset(outline, 0.035f);
            Color32 body, trim;
            switch (spec.stand)
            {
                case 2: body = C("2c2f34"); trim = C("4a4e54"); break;
                case 3: body = C("4a2a1a"); trim = C("d8a830"); break;
                case 4: body = C("9a9a96"); trim = C("f0c020"); break;
                default:
                    body = (rng.Next(3)) switch { 0 => C("8a5a34"), 1 => C("3a2a20"), _ => C("e8e0d4") };
                    trim = Mats.Shade(body, 0.8f);
                    break;
            }
            TankShape.Prism(mb, TankShape.Offset(outline, 0.01f), 0f, 0.07f, Mats.Shade(body, 0.6f), Mats.Shade(body, 0.6f));
            TankShape.Prism(mb, o, 0.07f, h - 0.035f, body, body, false);
            TankShape.Prism(mb, TankShape.Offset(outline, 0.05f), h - 0.035f, h, trim, Mats.Shade(body, 0.92f));
            if (spec.stand == 3 || spec.stand == 4) TankShape.Rail(mb, TankShape.Offset(outline, 0.04f), h * 0.5f, 0.012f, 0.008f, trim);
            var st = Mats.MakeObj("Stand", mb.ToMesh("stand"), Mats.Vertex, transform);
            var hull = new MB();
            TankShape.Prism(hull, o, 0f, h, body, body);
            var mc = st.AddComponent<MeshCollider>();
            mc.sharedMesh = hull.ToMesh("standhull");
            mc.convex = true;
        }

        void BuildShapedFrame(float sh, float rim)
        {
            var s = spec.size;
            Color32 fc = FrameColor(0), fc2 = FrameColor(1);
            float t = 0.02f;
            var mb = new MB();
            var outer = TankShape.Offset(outline, t);
            TankShape.Prism(mb, outer, sh, sh + rim, fc, fc);                               // bottom plate
            TankShape.Rail(mb, TankShape.Offset(outline, t * 0.5f), glassBottom + s.y + rim * 0.35f, rim * 0.7f, t, fc); // top rim
            var sharp = TankShape.SharpCorners(outline);
            if (spec.frame != 6)
                foreach (int i in sharp)
                {
                    var p = TankShape.Offset(outline, t * 0.3f)[i];
                    mb.Box(new Vector3(p.x, glassBottom + s.y * 0.5f, p.y), new Vector3(t * 0.8f, s.y, t * 0.8f),
                        spec.frame == 0 ? C("1d1f22")
                            : spec.frame == 4 ? fc2
                            : fc);
                }
            if (spec.frame == 3)
                foreach (int i in sharp)
                {
                    var p = outer[i];
                    mb.Sphere(new Vector3(p.x, glassBottom + s.y + rim * 0.9f, p.y), 0.025f, fc2, 6, 8);
                    mb.Sphere(new Vector3(p.x, sh + rim * 0.5f, p.y), 0.03f, fc2, 6, 8);
                }
            if (spec.frame == 5)
            {
                TankShape.Rail(mb, TankShape.Offset(outline, t * 1.05f), sh + rim + 0.002f, 0.006f, 0.004f, Mats.Glow(C("40e0ff")));
                TankShape.Rail(mb, TankShape.Offset(outline, t * 1.05f), glassBottom + s.y + rim * 0.72f, 0.006f, 0.004f,
                    Mats.Glow(C("ff40d0")));
            }
            var fr = Mats.MakeObj("Frame", mb.ToMesh("frame"),
                Mats.Toon(Color.white, null, false, 0.3f, spec.frame == 2 || spec.frame == 3 ? 0.4f : 0.08f, "frame"), transform);
            var hull = new MB();
            TankShape.Prism(hull, outer, sh, sh + rim, fc, fc);
            var mc = fr.AddComponent<MeshCollider>();
            mc.sharedMesh = hull.ToMesh("framehull");
            mc.convex = true;
        }

        static void SideQuad(MB mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color32 bottom, Color32 top)
        {
            int ia = mb.Vert(a, n, new Vector2(0, 0), bottom);
            int ib = mb.Vert(b, n, new Vector2(1, 0), bottom);
            int ic = mb.Vert(c, n, new Vector2(1, 1), top);
            int id = mb.Vert(d, n, new Vector2(0, 1), top);
            mb.Quad(ia, ib, ic, id);
        }

        Color32 FrameColor(int k)
        {
            switch (spec.frame)
            {
                case 1: return k == 0 ? C("7a4e2c") : C("a06a3c");
                case 2: return k == 0 ? C("c8ccd2") : C("eef0f4");
                case 3: return k == 0 ? C("d8a830") : C("ffd860");
                case 4: return k == 0 ? C("4a5058") : C("707880");
                case 5: return k == 0 ? C("1a1c28") : C("40e0ff");
                case 6: return k == 0 ? C("f4f4f4") : C("dcdcdc");
                default: return k == 0 ? C("1d1f22") : C("33363a");
            }
        }
    }
}
