using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The ground inside an enclosure as the animals feel it: the floor and the tops of everything that stands on it (rasterized
    /// from the real models), the caves with their doors, and the warm spot under the lamp. Rebuilt when the decoration changes.</summary>
    public sealed class TerraMap
    {
        public struct Cave { public Vector3 door, inside; public float size; }
        const float Cell = 0.014f;
        TankRt t;
        int nx, nz, key = -1;
        float next, sx, sz;
        float[] top, bed;
        float[] limb;
        public readonly List<Cave> caves = new List<Cave>();
        public bool lamp;
        public Vector2 warm;
        /// <summary>Level pieces of branch, high up and thin enough to hang over: where, which way the branch runs. `built` counts the
        /// rebuilds.</summary>
        public readonly List<(Vector3 at, float yaw)> perches = new List<(Vector3 at, float yaw)>();
        public int built;

        public static TerraMap Of(World w, TankRt t)
        {
            if (t.map == null) t.map = new TerraMap { t = t };
            if (Time.time >= t.map.next) { t.map.next = Time.time + 0.6f; t.map.Refresh(w); }
            return t.map;
        }

        void Refresh(World w)
        {
            int h = 17;
            void Mix(int v)
            {
                unchecked { h = h * 31 + v; }
            }
            Mix(Mathf.RoundToInt(t.v.GravelOut * 12f));
            Mix(t.v.spec.background);
            lamp = false;
            var list = new List<PropRt>();
            foreach (var p in t.local != null ? (IEnumerable<PropRt>)t.local : w.props.Values)
            {
                if (p.tank != t.id || p.v == null) continue;
                if (p.slot >= 0)
                {
                    if (p.slot == (int)EquipType.Heater && !p.broken)
                    {
                        lamp = true;
                        var lp = t.v.slots[p.slot].localPosition;
                        warm = new Vector2(lp.x, lp.z);
                    }
                    continue;
                }
                if (p.def.model == PM.TDroppings || p.def.model == PM.TShedSkin || PropView.IsPlant(p.def.model)) continue;
                list.Add(p);
                Mix(p.id);
                var q = t.v.WorldToLocal(p.T.position);
                Mix(Mathf.RoundToInt(q.x * 200));
                Mix(Mathf.RoundToInt(q.y * 200));
                Mix(Mathf.RoundToInt(q.z * 200));
                Mix(Mathf.RoundToInt(p.T.eulerAngles.y));
            }
            if (h == key) return;
            key = h;
            Build(list);
        }

        void Build(List<PropRt> list)
        {
            var s = t.v.spec.size;
            sx = s.x;
            sz = s.z;
            nx = Mathf.Clamp(Mathf.CeilToInt(sx / Cell), 12, 220) + 1;
            nz = Mathf.Clamp(Mathf.CeilToInt(sz / Cell), 10, 140) + 1;
            top = new float[nx * nz];
            bed = new float[nx * nz];
            limb = null;
            caves.Clear();
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) top[j * nx + i] = bed[j * nx + i] = t.v.BedY(X(i), Z(j));
            var inv = t.v.transform.worldToLocalMatrix;
            foreach (var p in list)
            {
                if (p.v.mf == null || p.v.mf.sharedMesh == null || !p.v.mf.sharedMesh.isReadable) continue;
                // (what you can walk on of an aquascape: its hull, not every leaf)
                var me = p.v.hull != null ? p.v.hull.sharedMesh : p.v.mf.sharedMesh;
                var m = inv * p.v.mf.transform.localToWorldMatrix;
                var v = me.vertices;
                var tr = me.triangles;
                for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
                for (int i = 0; i < tr.Length; i += 3) Tri(v[tr[i]], v[tr[i + 1]], v[tr[i + 2]]);
                AddCaves(p, inv * p.T.localToWorldMatrix);
            }
            if (climber) Perches(list, inv);
        }

        /// <summary>Is somebody in here who lives on a branch? (Only then the branches are measured, bark only: leaves and moss carry
        /// nobody.)</summary>
        bool climber;
        public void Climbers()
        {
            if (climber) return;
            climber = true;
            key = -1;
            Refresh(World.I);
        }

        void Perches(List<PropRt> list, Matrix4x4 inv)
        {
            var walk = top;
            top = (float[])bed.Clone();
            foreach (var p in list)
            {
                if (p.def.cat == ItemCat.Plant || p.def.model == PM.S_ShoreRoot || p.def.model == PM.S_FernBank || p.v.mf == null
                    || p.v.mf.sharedMesh == null || !p.v.mf.sharedMesh.isReadable)
                    continue;
                var me = p.v.mf.sharedMesh;
                var m = inv * p.v.mf.transform.localToWorldMatrix;
                var v = me.vertices;
                var tr = me.triangles;
                var uv = PropArt.IsNatural(p.def.model) ? me.uv : null;
                for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
                for (int i = 0; i < tr.Length; i += 3) if (uv == null || uv.Length == 0 || uv[tr[i]].x < 16 * 64 - 1f)
                    Tri(v[tr[i]], v[tr[i + 1]], v[tr[i + 2]]);
            }
            limb = top;
            top = walk;
            Hang();
        }

        float Limb(float x, float z) => At(limb, x, z);

        void Hang()
        {
            perches.Clear();
            built++;
            var s = t.v.spec.size;
            float lid = t.v.glassBottom + s.y - 0.12f, zb = -sz * 0.5f + t.v.backInset + 0.1f;
            var all = new List<(float q, Vector3 at, float yaw)>();
            for (int j = 2; j < nz - 2; j += 2) for (int i = 2; i < nx - 2; i += 2)
            {
                float x = X(i), z = Z(j), y = limb[j * nx + i], up = y - bed[j * nx + i];
                if (up < 0.11f || y > lid || Mathf.Abs(x) > sx * 0.5f - 0.13f || z > sz * 0.5f - 0.1f || z < zb) continue;
                for (int d = 0; d < 8; d++)
                {
                    float a = d * Mathf.PI / 8f, dx = Mathf.Sin(a), dz = Mathf.Cos(a), f = Limb(x + dx * 0.055f, z + dz * 0.055f),
                        b = Limb(x - dx * 0.055f, z - dz * 0.055f);
                    if (Mathf.Abs(f - y) > 0.03f || Mathf.Abs(b - y) > 0.03f) continue;
                    float l = Limb(x + dz * 0.05f, z - dx * 0.05f), r = Limb(x - dz * 0.05f, z + dx * 0.05f);
                    if (y - l < 0.05f || y - r < 0.05f) continue;
                    all.Add((Mathf.Min(up, 0.6f) - (Mathf.Abs(f - y) + Mathf.Abs(b - y)) * 4f - Mathf.Abs(dz) * 0.06f, new Vector3(x, y, z),
                        a * Mathf.Rad2Deg)); // (rather along the front pane: that is how one sees it)
                }
            }
            all.Sort((p, q) => q.q.CompareTo(p.q));
            foreach (var c in all)
            {
                if (perches.Count >= 5) break;
                bool near = false;
                foreach (var p in perches) near |= (p.at - c.at).sqrMagnitude < 0.05f;
                if (!near) perches.Add((c.at, c.yaw));
            }
        }

        float X(int i) => (i / (float)(nx - 1) - 0.5f) * sx;
        float Z(int j) => (j / (float)(nz - 1) - 0.5f) * sz;

        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector2 A = new Vector2((a.x / sx + 0.5f) * (nx - 1), (a.z / sz + 0.5f) * (nz - 1)),
                B = new Vector2((b.x / sx + 0.5f) * (nx - 1), (b.z / sz + 0.5f) * (nz - 1)),
                C = new Vector2((c.x / sx + 0.5f) * (nx - 1), (c.z / sz + 0.5f) * (nz - 1));
            Dot(A, a.y);
            Dot(B, b.y);
            Dot(C, c.y);
            int i0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x)))),
                i1 = Mathf.Min(nx - 1, Mathf.FloorToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x)))),
                j0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y)))),
                j1 = Mathf.Min(nz - 1, Mathf.FloorToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))));
            float d = (B.y - C.y) * (A.x - C.x) + (C.x - B.x) * (A.y - C.y);
            if (Mathf.Abs(d) < 1e-6f) return;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                float u = ((B.y - C.y) * (i - C.x) + (C.x - B.x) * (j - C.y)) / d,
                    v = ((C.y - A.y) * (i - C.x) + (A.x - C.x) * (j - C.y)) / d, w = 1 - u - v;
                if (u < -0.001f || v < -0.001f || w < -0.001f) continue;
                Put(i, j, u * a.y + v * b.y + w * c.y);
            }
        }

        void Dot(Vector2 p, float y)
        {
            int i = Mathf.RoundToInt(p.x), j = Mathf.RoundToInt(p.y);
            if (i >= 0 && j >= 0 && i < nx && j < nz) Put(i, j, y);
        }

        void Put(int i, int j, float y)
        {
            int k = j * nx + i;
            if (y > top[k]) top[k] = y;
        }

        /// <summary>The surface under (x, z), tank space.</summary>
        public float H(float x, float z) => At(top, x, z);
        /// <summary>The bare floor under (x, z), without what stands on it.</summary>
        public float Bed(float x, float z) => At(bed, x, z);

        float At(float[] top, float x, float z)
        {
            float u = Mathf.Clamp((x / sx + 0.5f) * (nx - 1), 0, nx - 1.001f), v = Mathf.Clamp((z / sz + 0.5f) * (nz - 1), 0, nz - 1.001f);
            int i = (int)u, j = (int)v;
            u -= i;
            v -= j;
            int k = j * nx + i;
            return Mathf.Lerp(Mathf.Lerp(top[k], top[k + 1], u), Mathf.Lerp(top[k + nx], top[k + nx + 1], u), v);
        }

        void AddCaves(PropRt p, Matrix4x4 m)
        {
            var b = p.v.mf.sharedMesh.bounds;
            float bed(Vector3 q) => t.v.BedY(q.x, q.z);
            void Door(Vector3 dir, float half)
            {
                var o = m.MultiplyPoint3x4(new Vector3(b.center.x, 0, b.center.z));
                var d = m.MultiplyVector(dir);
                d.y = 0;
                d.Normalize();
                var c = new Cave { door = o + d * (half + 0.07f), inside = o - d * 0.01f, size = half * 2f };
                c.door.y = bed(c.door);
                c.inside.y = bed(c.inside);
                if (Mathf.Abs(c.door.x) < sx * 0.5f - 0.03f && Mathf.Abs(c.door.z) < sz * 0.5f - 0.03f) caves.Add(c);
            }
            switch (p.def.model)
            {
                case PM.TCorkTunnel: Door(Vector3.right, b.extents.x); Door(Vector3.left, b.extents.x); break;
                case PM.TSlateCave: case PM.TCoconutHide: case PM.TJungleRuin: case PM.TTermiteMound: case PM.TTent: case PM.TPyramid:
                    Door(Vector3.forward, b.extents.z);
                    break;
                case PM.TLeafPile:
                    Door(Vector3.forward, b.extents.z * 0.8f);
                    Door(Vector3.back, b.extents.z * 0.8f);
                    break;
            }
        }
    }

    /// <summary>The water of a vivarium's pool as its animals feel it this tick (no pool, or an empty one: `on` = false).</summary>
    public struct PoolSense
    {
        public bool on;
        public float top;
        public Vector3 deep;
        TerraMap map;

        public PoolSense(TankRt t, TerraMap m)
        {
            on = t.v.Viv && t.level > 0.04f;
            top = on ? t.v.PoolTopAt(t.level) : -9f;
            deep = t.v.PoolDeep;
            map = m;
        }

        /// <summary>Water over what one could stand on at (x, z), metres; 0 where it is dry.</summary>
        public float Over(float x, float z) => on ? Mathf.Max(0, top - map.H(x, z)) : 0f;
        public bool Wet(Vector3 p, float than) => on && top - map.H(p.x, p.z) > than;

        /// <summary>The nearest dry (or wet) place, looking outward in rings.</summary>
        public Vector3 Nearest(Vector3 p, bool wet, float than, System.Func<Vector3, Vector3> In)
        {
            if (!on || Wet(p, than) == wet) return p;
            for (float r = 0.04f; r < 1.6f; r += 0.05f) for (int i = 0; i < 14; i++)
            {
                float a = i * 0.4488f + r * 9f;
                var q = In(p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                if (Wet(q, than) == wet) return In(q + (q - p).normalized * 0.03f);
            }
            return wet ? deep : p;
        }

        /// <summary>Is the straight way there dry?</summary>
        public bool DryWay(Vector3 a, Vector3 b, float than)
        {
            if (!on) return true;
            for (int i = 1; i <= 10; i++) if (Wet(Vector3.Lerp(a, b, i / 10f), than)) return false;
            return true;
        }
    }
}
