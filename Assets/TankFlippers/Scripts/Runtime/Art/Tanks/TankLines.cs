using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What connects a tank's gear: power cables with a drip loop to a power strip and from there to a socket in the wall, the
    /// hoses of an
    /// outside filter, the air line with its check valve and stone, the misting line, the pipe and the hose of a pool pump. Made from what
    /// hangs
    /// in the tank's slots, on every PC for itself: nothing here has a collider, nothing is sent or saved. (TankLinesWet = everything with
    /// water
    /// or air in it, TankLinesPower = cables, strip and socket.)</summary>
    public sealed partial class TankLines : MonoBehaviour
    {
        TankView v;
        MB mb;
        MeshFilter mf;
        Mesh mesh;
        int kids = -1;
        long sign;
        float look;

        // the tank: half its width and depth, the glass's upper edge, the top of rim or lid, the outline of a bent one
        float hx, hz, top, rimTop, stand;
        List<Vector2> outline;
        Vector2 ext;
        readonly PropView[] gear = new PropView[6];

        const float Wire = 0.0048f, Floor = 0.0055f;
        static readonly Color32 Black = Mats.C32("23262b"), White = Mats.C32("eceff2"), Grey = Mats.C32("8d959e"), Air = Mats.C32("cfeedd");

        public static void Home(TankView v)
        {
            if (v.Giant) return; // (the park has its own machine rooms)
            v.gameObject.AddComponent<TankLines>().v = v;
        }

        /// <summary>The mesh of a tank's lines (null = none yet), and how often it was made: it goes up when they run differently.</summary>
        public static MeshFilter Of(TankView v) => v.TryGetComponent<TankLines>(out var l) ? l.mf : null;
        public static int Made(TankView v) => v.TryGetComponent<TankLines>(out var l) ? l.made : 0;
        int made;

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        void LateUpdate()
        {
            // something was plugged in or taken out: at once. Everything else (moved, a new back wall, other rocks): twice a second
            int n = 0;
            foreach (var s in v.slots) if (s != null) n = n * 5 + s.childCount;
            if (n == kids && Time.unscaledTime < look) return;
            if (n == 0 && kids <= 0) { kids = 0; return; }
            kids = n;
            look = Time.unscaledTime + 0.5f + (GetEntityId().GetHashCode() & 7) * 0.02f;
            long was = sign;
            sign = Sign();
            if (sign != was) Make();
        }

        /// <summary>A number that changes whenever the lines have to run differently.</summary>
        long Sign()
        {
            long h = 17;
            void Add(long x) => h = h * 1000003 + x;
            void At(Vector3 p) { Add(Mathf.RoundToInt(p.x * 50)); Add(Mathf.RoundToInt(p.y * 50)); Add(Mathf.RoundToInt(p.z * 50)); }
            for (int i = 0; i < 6; i++)
            {
                gear[i] = null;
                if (v.slots[i] == null) continue;
                foreach (Transform c in v.slots[i]) if (c.TryGetComponent<PropView>(out var pv)) gear[i] = pv;
                Add(gear[i] == null ? -1 : (int)gear[i].model);
            }
            At(v.transform.position);
            Add(Mathf.RoundToInt(v.transform.eulerAngles.y));
            Add(v.spec.background);
            Add(v.GravelOut > 0.5f ? 1 : 0);
            if (v.Viv && gear[(int)EquipType.AirPump] != null)
                foreach (var f in v.decorRoot.GetComponentsInChildren<FallView>()) At(f.transform.localPosition);
            return h;
        }

        /// <summary>For tests: a filter that found no free floor, and where things went.</summary>
        public int NoRoom { get; private set; }
        public string Told { get; private set; } = "";

        /// <summary>For tests: make them new, right now.</summary>
        public void Again()
        {
            sign = Sign();
            Make();
        }

        PropView Gear(EquipType t) => gear[(int)t];

        void Make()
        {
            made++;
            bool any = false;
            foreach (var g in gear) any |= g != null;
            if (mf == null)
            {
                if (!any) return;
                mb = new MB { keepFlush = true };
                mesh = new Mesh { name = "tanklines" };
                mf = Mats.MakeObj("Lines", mesh, Mats.Vertex, transform).GetComponent<MeshFilter>();
            }
            mf.gameObject.SetActive(any);
            if (!any) return;
            Physics.SyncTransforms();
            mb.Clear();
            var s = v.spec.size;
            hx = s.x * 0.5f;
            hz = s.z * 0.5f;
            top = v.glassBottom + s.y;
            rimTop = v.Land ? top + 0.032f : top + (v.glassBottom - v.StandTop) * 0.7f;
            stand = v.StandTop;
            outline = v.Bent;
            ext = outline != null ? TankShape.Extents(v.spec.shape, s) : new Vector2(hx, hz);
            plugs = 0;
            NoRoom = 0;
            Told = "";
            if (v.spec.Pond) PondLines();
            else TankGear();
            mb.Fill(mesh);
        }

        // ------------------------------------------------------------------ a place on the floor
        static readonly Collider[] hits = new Collider[24];

        /// <summary>Is there room for a box (tank space)? Walls, furniture, other tanks and shelves are in the way, small things
        /// aren't.</summary>
        bool Room(Vector3 at, Vector3 half, Transform self)
        {
            int n = Physics.OverlapBoxNonAlloc(v.transform.TransformPoint(at + Vector3.up * (half.y + 0.04f)), half, hits,
                v.transform.rotation,
                1 << Layers.Default | 1 << Layers.Glass | 1 << Layers.Prop, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var t = hits[i].transform;
                if (t.IsChildOf(v.transform) || self != null && t.IsChildOf(self)) continue;
                if (hits[i].gameObject.layer == Layers.Prop && hits[i].bounds.size.magnitude < 0.8f) continue;
                return false;
            }
            return true;
        }

        /// <summary>An outside filter stands on the floor: left of the tank, right of it or behind it, where there is room.
        /// `side`: -1 left, 1 right, 0 behind.</summary>
        Vector3 FloorSpot(PropView pv, Vector3 half, out int side)
        {
            float gap = half.x + 0.1f;
            var all = new (Vector3 p, int side)[]
            {
                (new Vector3(-ext.x - gap, 0, -hz + half.z + 0.02f), -1), (new Vector3(-ext.x - gap, 0, 0), -1),
                (new Vector3(-hx + 0.16f, 0, BackAt(-hx + 0.16f) - 0.06f - half.z), 0), (new Vector3(ext.x + gap, 0, 0.02f), 1),
                (new Vector3(-ext.x - gap, 0, hz - half.z), -1), (new Vector3(ext.x + gap, 0, hz - half.z), 1),
            };
            foreach (var (p, sd) in all)
                if (Room(p, half, pv.transform)) { side = sd; Told += " filter " + p.ToString("0.00"); return p; }
            side = -1;
            NoRoom++;
            return all[0].p;
        }

        // ------------------------------------------------------------------ tubes
        readonly List<Vector3> bent = new List<Vector3>();
        readonly List<float> thick = new List<float>();

        /// <summary>A tube through these points with round corners.</summary>
        void Line(List<Vector3> p, float r, Color32 c, float round = 0.045f, int seg = 6)
        {
            bent.Clear();
            void Add(Vector3 q) { if (bent.Count == 0 || (bent[bent.Count - 1] - q).sqrMagnitude > 4e-6f) bent.Add(q); }
            Add(p[0]);
            for (int i = 1; i < p.Count - 1; i++)
            {
                Vector3 a = p[i] - bent[bent.Count - 1], b = p[i + 1] - p[i];
                float la = a.magnitude, lb = b.magnitude;
                if (la < 0.002f || lb < 0.002f) continue;
                a /= la;
                b /= lb;
                if (Vector3.Dot(a, b) > 0.995f) { Add(p[i]); continue; }
                float cut = Mathf.Min(round, Mathf.Min(la * 0.95f, lb * 0.5f));
                for (int k = 0; k <= 4; k++)
                {
                    float t = k * 0.25f;
                    Add(p[i] - a * (cut * (1 - t) * (1 - t)) + b * (cut * t * t));
                }
            }
            Add(p[p.Count - 1]);
            if (bent.Count < 2) return;
            thick.Clear();
            for (int i = 0; i < bent.Count; i++) thick.Add(r);
            mb.Tube(bent, thick, seg, c);
        }

        /// <summary>The outside of the frame at the back (tank space).</summary>
        float BackAt(float x) => (outline != null ? TankShape.BackZ(outline, x) : -hz) - 0.02f;

        /// <summary>How far to the side the glass reaches at depth z.</summary>
        float SideAt(float z) => outline != null ? TankShape.HalfWidth(outline, z) : hx;

        /// <summary>Where something thin stands right in front of whatever covers the back glass.</summary>
        float InFront(float x, float r, float y0, float y1) => Mathf.Max(-hz,
            v.BackZ(x, r + 0.01f, y0, Mathf.Max(y0 + 0.02f, y1))) + r + 0.006f;

        /// <summary>Along the back of the tank from one x to another.</summary>
        void Behind(List<Vector3> p, float x0, float x1, float y, float off)
        {
            int n = outline != null ? 8 : 1;
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)n);
                p.Add(new Vector3(x, y, BackAt(x) - off));
            }
        }

        void Cyl(Vector3 a, Vector3 b, float r, Color32 c, int seg = 10)
        {
            var d = b - a;
            mb.Push(a, Quaternion.FromToRotation(Vector3.up, d));
            mb.Cylinder(Vector3.zero, d.magnitude, r, r, seg, c);
            mb.Pop();
        }

        /// <summary>A small clip that holds lines to an edge.</summary>
        void Clip(Vector3 at, Vector3 size) => mb.RoundBox(at, size, 0.004f, Grey, 1);
    }
}
