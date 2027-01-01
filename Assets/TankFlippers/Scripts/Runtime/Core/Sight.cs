using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>The walls of a room with their doors and windows: what stands completely behind the solid part of one can't be seen.
    /// Every EnvArt.Room has one. Everything in the room's own space.</summary>
    public sealed class RoomWalls : MonoBehaviour
    {
        /// <summary>A wall (or the ceiling): a corner, along, up, its two lengths, and its holes (s0, s1, y0, y1).</summary>
        public struct Side { public Vector3 a, dir, up; public float len, top, low; public Vector4[] holes; }
        public static readonly List<RoomWalls> All = new List<RoomWalls>();
        public readonly List<Side> sides = new List<Side>();
        public Vector3 min, max;
        public bool roof;
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool Inside(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            return p.x > min.x && p.x < max.x && p.z > min.z && p.z < max.z && p.y > min.y - 0.3f && p.y < max.y + 0.3f;
        }
    }

    /// <summary>Many small things in one mesh (the town's bushes): `size` = one of them, what decides "too small". `lod`: drawn only
    /// near by, or only from further away in its place.</summary>
    public sealed class Detail : MonoBehaviour
    {
        public const byte Near = 1, Far = 2;
        public byte lod;
        public float size;
        /// <summary>No plants: a wall, a hedge, a fence. No grass grows through it (<see cref="Meadow"/>).</summary>
        public bool solid;
    }

    /// <summary>What the camera can't see is not drawn: things of the town behind the walls of the room you are in (or of the house you
    /// look at), and things too small to matter from where you stand. The town is thousands of objects; the graphics card would draw all of
    /// them, three times, behind the wallpaper. Runs right before the world camera draws, so it is never a picture late. Only
    /// `Renderer.forceRenderingOff` and the shadow mode are touched.</summary>
    public static class Sight
    {
        /// <summary>Off = draw everything (tests compare the two).</summary>
        public static bool On = true;
        /// <summary>How many things the last look hid: behind walls, too small, shadow only, and of how many.</summary>
        public static int Behind, Small, ShadowOnly, Count;

        // e = half its box; size = what decides "too small"; inside = in a room: its shadow stays in there
        struct Thing { public float3 c, e; public float r, size; public byte inside, lod; }
        struct Wall { public float3 a, dir, up, n; public float len, top, low; public int h0, h1; }

        [BurstCompile(FloatPrecision.Standard, FloatMode.Fast)]
        struct Look : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Thing> things;
            [ReadOnly] public NativeArray<Wall> walls;
            [ReadOnly] public NativeArray<float4> holes;
            [ReadOnly] public NativeArray<byte> old;
            public NativeArray<byte> now;
            /// <summary>When the eye is in a room with a roof: one door or window after the other, five planes each (n, d): what is on the
            /// outer side of one of them can't be seen through it.</summary>
            [ReadOnly] public NativeArray<float4> gates;
            public int gateN;
            public float3 roomC, roomE;
            public bool room;
            public float3x3 roomR;
            public float3 eye;
            public float far, shadow, lodAt;
            public int wallN;

            public void Execute(int i)
            {
                var t = things[i];
                float3 to = t.c - eye;
                float d = math.length(to);
                if (t.lod != 0 && d > lodAt == (t.lod == Detail.Near)) { now[i] = 1; return; }
                if (d < t.r + 0.6f) { now[i] = 0; return; }
                // (a little nearer to come back than to go: nothing flickers on the limit)
                if (d > t.size * far * (old[i] == 1 ? 0.95f : 1f)) { now[i] = 1; return; }
                if (room)
                {
                    float3 q = math.abs(math.mul(roomR, t.c - roomC));
                    bool outside = math.any(q - roomE > t.r);
                    if (outside)
                    {
                        bool seen = false;
                        for (int g = 0; g < gateN && !seen; g++)
                        {
                            bool inHole = true;
                            for (int k = 0; k < 5 && inHole; k++)
                            {
                                var pl = gates[g * 5 + k];
                                float reach = math.min(t.r, math.dot(math.abs(pl.xyz), t.e));
                                inHole = math.dot(pl.xyz, t.c) + pl.w > -reach - 0.12f;
                            }
                            seen = inHole;
                        }
                        if (!seen) { now[i] = (byte)(t.inside != 0 || d > shadow + t.r ? 2 : 3); return; }
                    }
                }
                for (int k = 0; k < wallN; k++)
                {
                    var w = walls[k];
                    float de = math.dot(eye - w.a, w.n), dc = math.dot(t.c - w.a, w.n);
                    if (de * dc >= 0) continue;
                    de = math.abs(de);
                    dc = math.abs(dc);
                    if (de < 0.05f || dc < t.r + 0.05f) continue;
                    // the shadow of the thing's ball on the wall, seen from the eye
                    float s = de / (de + dc);
                    float3 p = eye + to * s - w.a;
                    float r = t.r * s * d / (de + dc) * 1.1f + 0.12f, x = math.dot(p, w.dir), y = math.dot(p, w.up);
                    if (x - r < 0 || x + r > w.len || y + r > w.top || y - r < w.low) continue;
                    bool open = false;
                    for (int h = w.h0; h < w.h1 && !open; h++)
                    {
                        var o = holes[h];
                        open = o.y > x - r && o.x < x + r && o.w > y - r && o.z < y + r;
                    }
                    if (open) continue;
                    now[i] = (byte)(t.inside != 0 || d > shadow + t.r ? 2 : 3);
                    return;
                }
                now[i] = 0;
            }
        }

        // ---- the things: the town's own (they never move against each other), then the walkers, keepers and cars
        static readonly List<Renderer[]> rends = new List<Renderer[]>();
        static readonly List<ShadowCastingMode[]> modes = new List<ShadowCastingMode[]>();
        static readonly List<Vector3> local = new List<Vector3>(), box = new List<Vector3>();
        static readonly List<byte> lit = new List<byte>();

        sealed class Mover
        {
            public Transform t;
            public Renderer[] r;
            public ShadowCastingMode[] m;
            public float up, rad, size;
            public byte state;
        }

        static readonly List<Mover> movers = new List<Mover>();
        static NativeArray<Thing> things;
        static NativeArray<byte> now, old;
        static NativeArray<Wall> walls;
        static NativeArray<float4> holes, gates;
        static Transform town;
        static Matrix4x4 townAt;
        static int still;
        static bool hooked;
        const int MaxWalls = 28, MaxHoles = 160, MaxGates = 40;

        static void Hook()
        {
            if (hooked) return;
            hooked = true;
            RenderPipelineManager.beginCameraRendering += (c, cam) => { if (cam == Boot.Cam) Update(cam); };
            Application.quitting += Free;
            walls = new NativeArray<Wall>(MaxWalls, Allocator.Persistent);
            holes = new NativeArray<float4>(MaxHoles, Allocator.Persistent);
            gates = new NativeArray<float4>(MaxGates * 5, Allocator.Persistent);
        }

        static void Free()
        {
            if (things.IsCreated) things.Dispose();
            if (now.IsCreated) now.Dispose();
            if (old.IsCreated) old.Dispose();
            if (walls.IsCreated) walls.Dispose();
            if (holes.IsCreated) holes.Dispose();
            if (gates.IsCreated) gates.Dispose();
            town = null;
            still = 0;
        }

        static void Grow(int n)
        {
            if (things.IsCreated && things.Length >= n) return;
            n = Mathf.Max(256, n + 128);
            var a = new NativeArray<Thing>(n, Allocator.Persistent);
            var b = new NativeArray<byte>(n, Allocator.Persistent);
            var o = new NativeArray<byte>(n, Allocator.Persistent);
            if (things.IsCreated)
            {
                int k = things.Length;
                NativeArray<Thing>.Copy(things, a, k);
                NativeArray<byte>.Copy(now, b, k);
                NativeArray<byte>.Copy(old, o, k);
                things.Dispose();
                now.Dispose();
                old.Dispose();
            }
            things = a;
            now = b;
            old = o;
        }

        /// <summary>The town is built (or built anew): learn where everything stands.</summary>
        public static void Learn(Transform root)
        {
            Hook();
            Forget();
            town = root;
            townAt = root.localToWorldMatrix;
            var rooms = root.GetComponentsInChildren<RoomWalls>(true);
            var inv = root.worldToLocalMatrix;
            var tanks = new Dictionary<Transform, (Vector3 c, float r)>();
            foreach (var tv in root.GetComponentsInChildren<TankView>(true)) if (tv.fishRoot != null)
            {
                var s = tv.spec.size;
                tanks[tv.fishRoot] = (tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + s.y * 0.5f, 0)),
                    s.magnitude * 0.5f + 0.1f);
            }
            var all = root.GetComponentsInChildren<Renderer>(true);
            Grow(all.Length);
            var one = new List<Thing>();
            foreach (var r in all)
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (r.GetComponentInParent<Moves>(true) != null) continue; // (it won't stay where it is)
                if (SeaCave.I != null && SeaCave.I.root != null && r.transform.IsChildOf(SeaCave.I.root)) continue; // (CaveLife looks after the mountain)
                var b = r.bounds;
                float rad = b.extents.magnitude;
                var c = b.center;
                var tmp = r.GetComponent<TMPro.TMP_Text>();
                // (its letters may not be laid out yet)
                if (tmp != null)
                {
                    rad = Mathf.Max(rad, tmp.text.Length * tmp.fontSize * 0.032f);
                    if (b.extents.sqrMagnitude < 1e-6f) c = r.transform.position;
                }
                // (what swims is somewhere in its tank)
                float size = Mathf.Max(rad, 0.03f);
                for (var p = r.transform.parent; p != null && p != root; p = p.parent) if (tanks.TryGetValue(p, out var tk))
                {
                    c = tk.c;
                    rad = tk.r;
                    break;
                }
                if (r.GetComponentInParent<AutoDoor>(true) != null) rad = rad * 2f + 0.5f; // (it opens)
                byte inside = 0;
                foreach (var w in rooms) if (w.Inside(c)) { inside = 1; break; }
                rends.Add(new[] { r });
                modes.Add(new[] { r.shadowCastingMode });
                local.Add(inv.MultiplyPoint3x4(c));
                var e = tmp != null || rad > b.extents.magnitude + 0.01f ? Vector3.one * rad : b.extents;
                box.Add(e);
                lit.Add((byte)(inside == 0 || r.shadowCastingMode == ShadowCastingMode.Off || rad > 3f ? 1 : 0));
                var many = r.GetComponent<Detail>();
                if (many != null)
                {
                    size = many.size;
                    if (rad > 8f) inside = 0;
                }
                one.Add(new Thing { c = c, e = e, r = rad + 0.03f, size = size, inside = inside, lod = many != null ? many.lod : (byte)0 });
            }
            still = one.Count;
            for (int i = 0; i < still; i++)
            {
                things[i] = one[i];
                now[i] = 0;
                old[i] = 0;
            }
        }

        /// <summary>A walker, a keeper, a car: hidden as a whole. The ball round it: `up` above its origin, `r` wide.</summary>
        public static void Add(GameObject go, float up, float r)
        {
            Hook();
            var l = new List<Renderer>();
            foreach (var x in go.GetComponentsInChildren<Renderer>(true)) if (x is MeshRenderer || x is SkinnedMeshRenderer) l.Add(x);
            // (the figures are kept between trips: this one may have been hidden when the last place went)
            foreach (var x in l)
            {
                x.forceRenderingOff = false;
                if (x.shadowCastingMode == ShadowCastingMode.ShadowsOnly) x.shadowCastingMode = ShadowCastingMode.On;
            }
            var rs = l.ToArray();
            movers.Add(new Mover { t = go.transform, r = rs, m = System.Array.ConvertAll(rs, x => x.shadowCastingMode), up = up, rad = r,
                size = r * 0.6f });
        }

        /// <summary>What the last look decided about a mover (tests).</summary>
        public static string Why(Transform t)
        {
            string s = "";
            for (int i = 0; i < movers.Count; i++)
            {
                var m = movers[i];
                if (m.t != t) continue;
                int off = 0;
                foreach (var r in m.r) if (r != null && r.forceRenderingOff) off++;
                s += "state " + m.state + ", " + off + " of " + m.r.Length + " off, radius " + m.rad.ToString("F2") + "; ";
            }
            return s == "" ? "not a mover" : s;
        }

        static void Forget()
        {
            for (int i = 0; i < still; i++) if (old.IsCreated && old[i] != 0) Set(rends[i], modes[i], 0);
            rends.Clear();
            modes.Clear();
            local.Clear();
            box.Clear();
            lit.Clear();
            still = 0;
            litAt = 0;
        }

        static void Set(Renderer[] rs, ShadowCastingMode[] ms, byte s)
        {
            for (int i = 0; i < rs.Length; i++)
            {
                var r = rs[i];
                if (r == null) continue;
                bool only = s == 3 && ms[i] != ShadowCastingMode.Off;
                r.forceRenderingOff = s != 0 && !only;
                r.shadowCastingMode = only ? ShadowCastingMode.ShadowsOnly : ms[i];
            }
        }

        /// <summary>The room round the eye (it has a roof): its doors and windows as five planes each.</summary>
        static int Gates(Vector3 eye, out RoomWalls room)
        {
            room = null;
            foreach (var w in RoomWalls.All) if (w.roof && w.Inside(eye)) { room = w; break; }
            if (room == null) return 0;
            int n = 0;
            var tr = room.transform;
            foreach (var s in room.sides)
                foreach (var h in s.holes)
                {
                    if (n >= MaxGates) { room = null; return 0; }
                    var o = tr.TransformPoint(s.a);
                    var dir = tr.TransformDirection(s.dir);
                    var up = tr.TransformDirection(s.up);
                    Vector3 P(float x, float y) => o + dir * x + up * y;
                    Vector3 a = P(h.x, h.z), b = P(h.y, h.z), c = P(h.y, h.w), d = P(h.x, h.w), mid = (a + c) * 0.5f;
                    void Plane(int k, Vector3 nrm, Vector3 at)
                    {
                        nrm.Normalize();
                        gates[n * 5 + k] = new float4(nrm, -Vector3.Dot(nrm, at));
                    }
                    void Side(int k, Vector3 p, Vector3 q)
                    {
                        var nrm = Vector3.Cross(p - eye, q - eye);
                        if (nrm.sqrMagnitude < 1e-8f) { gates[n * 5 + k] = new float4(0, 0, 0, 1e6f); return; }
                        if (Vector3.Dot(nrm, mid - eye) < 0) nrm = -nrm;
                        Plane(k, nrm, eye);
                    }
                    Side(0, a, b);
                    Side(1, b, c);
                    Side(2, c, d);
                    Side(3, d, a);
                    var outw = Vector3.Cross(dir, up);
                    if (Vector3.Dot(outw, mid - eye) < 0) outw = -outw;
                    Plane(4, outw, mid - outw * 0.2f);
                    // (standing in the doorway: everything on the other side)
                    if (Vector3.Dot(outw, mid - eye) < 0.25f) for (int k = 0; k < 4; k++) gates[n * 5 + k] = new float4(0, 0, 0, 1e6f);
                    n++;
                }
            return n;
        }

        // ---- tanks: hidden as a whole, contents and all; and where no sun gets in, nothing in them needs to be drawn for its shadow
        sealed class Tank
        {
            public TankView v;
            public byte state, sun;
            public float next, sunNext;
            public readonly List<Renderer> off = new List<Renderer>();
            public readonly List<Renderer> plain = new List<Renderer>();
        }

        static readonly List<Tank> tanks = new List<Tank>();

        /// <summary>A tank that belongs to the place, not to the town.</summary>
        public static void Add(TankView v)
        {
            Hook();
            tanks.Add(new Tank { v = v, next = Time.time + 0.5f + tanks.Count % 7 * 0.05f });
        }

        static void Reach(TankView v, out Vector3 c, out Vector3 e, out float r)
        {
            var s = v.spec.size;
            float up = v.glassBottom + s.y + 0.55f;
            c = v.transform.TransformPoint(new Vector3(0, up * 0.5f, 0));
            e = new Vector3(s.x * 0.5f + 0.35f, up * 0.5f, s.z * 0.5f + 0.35f) * v.K;
            r = e.magnitude;
            e = Vector3.one * r;
        }

        /// <summary>Does the sun shine on any part of this box? (Rays from its corners, edges and middle; walls and roofs have
        /// colliders.)</summary>
        static bool Sunny(Vector3 c, Vector3 e, Quaternion q, Vector3 to, int fine)
        {
            int mask = 1 << Layers.Default;
            for (int x = 0; x < fine; x++) for (int y = 0; y < fine; y++)
                for (int z = 0; z < fine; z++)
                {
                    float K(int i) => i * 2f / (fine - 1) - 1f;
                    var p = c + q * new Vector3(e.x * K(x), e.y * K(y), e.z * K(z));
                    if (!Physics.Raycast(p + to * 0.02f, to, 60f, mask, QueryTriggerInteraction.Ignore)) return true;
                }
            return false;
        }

        static int litAt;
        static readonly List<Renderer> found = new List<Renderer>();

        static void Shade(Tank t, bool dark)
        {
            foreach (var r in t.plain) if (r != null) r.shadowCastingMode = ShadowCastingMode.On;
            t.plain.Clear();
            if (!dark) return;
            t.v.GetComponentsInChildren(true, found);
            foreach (var r in found) if (r.shadowCastingMode == ShadowCastingMode.On)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                t.plain.Add(r);
            }
        }

        static void Hide(Tank t, bool hide)
        {
            foreach (var r in t.off) if (r != null) r.forceRenderingOff = false;
            t.off.Clear();
            if (!hide) return;
            t.v.GetComponentsInChildren(true, found);
            foreach (var r in found) { r.forceRenderingOff = true; t.off.Add(r); }
        }

        static readonly List<(float k, RoomWalls w, int s)> near = new List<(float, RoomWalls, int)>();
        static int Walls(Vector3 eye)
        {
            near.Clear();
            foreach (var w in RoomWalls.All)
            {
                var e = w.transform.InverseTransformPoint(eye);
                var at = Vector3.Max(w.min, Vector3.Min(w.max, e));
                if ((at - e).sqrMagnitude > 70f * 70f) continue;
                for (int i = 0; i < w.sides.Count; i++)
                {
                    var s = w.sides[i];
                    var d = s.a + s.dir * Mathf.Clamp(Vector3.Dot(e - s.a, s.dir), 0, s.len)
                        + s.up * Mathf.Clamp(Vector3.Dot(e - s.a, s.up), 0, s.top) - e;
                    near.Add((s.len * s.top / Mathf.Max(0.5f, d.sqrMagnitude), w, i));
                }
            }
            near.Sort((a, b) => b.k.CompareTo(a.k));
            int n = 0, h = 0;
            foreach (var (_, w, si) in near)
            {
                if (n >= MaxWalls || h + 8 > MaxHoles) break;
                var s = w.sides[si];
                var tr = w.transform;
                var dir = tr.TransformDirection(s.dir);
                var up = tr.TransformDirection(s.up);
                var o = new Wall { a = tr.TransformPoint(s.a), dir = dir, up = up, n = Vector3.Cross(dir, up), len = s.len, top = s.top,
                    low = s.low, h0 = h };
                foreach (var x in s.holes)
                {
                    if (h >= MaxHoles) break;
                    holes[h++] = x;
                }
                o.h1 = h;
                walls[n++] = o;
            }
            return n;
        }

        static bool wasOn;
        static void Update(Camera cam)
        {
            if (!On)
            {
                if (!wasOn) return;
                wasOn = false;
                for (int i = 0; i < still; i++)
                {
                    // (everything, but never a thing and its coarse copy)
                    byte s = things[i].lod == Detail.Far ? (byte)1 : (byte)0;
                    if (old[i] == s && lit[i] != 2) continue;
                    Set(rends[i], modes[i], s);
                    old[i] = s;
                }
                foreach (var m in movers) if (m.state != 0) { Set(m.r, m.m, 0); m.state = 0; }
                foreach (var t in tanks) if (t.v != null)
                {
                    if (t.state != 0) Hide(t, false);
                    t.state = 0;
                    if (t.sun == 2) Shade(t, false);
                    t.sun = 0;
                    t.sunNext = 0;
                }
                return;
            }
            wasOn = true;
            for (int i = movers.Count - 1; i >= 0; i--) if (movers[i].t == null) movers.RemoveAt(i);
            for (int i = tanks.Count - 1; i >= 0; i--) if (tanks[i].v == null) tanks.RemoveAt(i);
            bool awake = town != null && town.gameObject.activeInHierarchy;
            if (!awake && movers.Count == 0 && tanks.Count == 0) return;
            var to = Boot.Sun != null ? -Boot.Sun.transform.forward : Vector3.up;
            if (awake)
            {
                var at = town.localToWorldMatrix;
                if (at != townAt)
                {
                    townAt = at;
                    float A(int r, int c) => Mathf.Abs(at[r, c]);
                    litAt = 0;
                    for (int i = 0; i < still; i++)
                    {
                        var t = things[i];
                        t.c = at.MultiplyPoint3x4(local[i]);
                        var e = box[i];
                        t.e = new float3(A(0, 0) * e.x + A(0, 1) * e.y + A(0, 2) * e.z, A(1, 0) * e.x + A(1, 1) * e.y + A(1, 2) * e.z,
                            A(2, 0) * e.x + A(2, 1) * e.y + A(2, 2) * e.z);
                        things[i] = t;
                        if (lit[i] == 2) { modes[i][0] = ShadowCastingMode.On; Set(rends[i], modes[i], old[i]); }
                        if (lit[i] == 2 || lit[i] == 3) lit[i] = 0;
                    }
                }
                // things on the stores' shelves: a few at a time, does the sun reach them at all?
                float reach = QualityShadow + 4f;
                for (int k = 0, done = 0; k < 400 && k < still && done < 16; k++)
                {
                    litAt = (litAt + 1) % still;
                    int i = litAt;
                    if (lit[i] != 0) continue;
                    var t = things[i];
                    if (math.distancesq(t.c, cam.transform.position) > reach * reach) continue;
                    done++;
                    bool sunny = Sunny(t.c, t.e, Quaternion.identity, to, 2);
                    lit[i] = (byte)(sunny ? 3 : 2);
                    if (!sunny) { modes[i][0] = ShadowCastingMode.Off; Set(rends[i], modes[i], old[i]); }
                }
            }
            int from = awake ? 0 : still, mid = still + movers.Count, n = mid + tanks.Count;
            Grow(n);
            for (int i = 0; i < movers.Count; i++)
            {
                var m = movers[i];
                things[still + i] = new Thing { c = m.t.position + Vector3.up * m.up, e = Vector3.one * m.rad, r = m.rad, size = m.size };
                old[still + i] = m.state;
            }
            for (int i = 0; i < tanks.Count; i++)
            {
                var t = tanks[i];
                Reach(t.v, out var c, out var e, out float r);
                byte inside = 0;
                foreach (var w in RoomWalls.All) if (w.Inside(c)) { inside = 1; break; }
                things[mid + i] = new Thing { c = c, e = e, r = r, size = r, inside = inside };
                old[mid + i] = t.state;
                if (Time.time > t.sunNext)
                {
                    t.sunNext = Time.time + 1f;
                    bool dark = inside == 1 && t.v.K < 1.5f
                        && !Sunny(c, new Vector3(t.v.spec.size.x * 0.5f + 0.1f, e.y > 0 ? (t.v.glassBottom + t.v.spec.size.y + 0.4f) * 0.5f
                            : 0, t.v.spec.size.z * 0.5f + 0.1f), t.v.transform.rotation, to, 3);
                    if (dark || t.sun == 2) Shade(t, dark);
                    t.sun = (byte)(dark ? 2 : 1);
                }
            }
            var eye = cam.transform.position;
            int wn = Walls(eye), gn = Gates(eye, out var room);
            // a thing this many times its own radius away is a few dots on the screen
            float dots = Options.Quality >= 3 ? 0.0035f : Options.Quality == 2 ? 0.005f : Options.Quality == 1 ? 0.0075f : 0.011f,
                far = 1f / (dots * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            var job = new Look { things = things, walls = walls, holes = holes, gates = gates, gateN = gn, old = old, now = now, eye = eye,
                far = far, shadow = QualityShadow, wallN = wn, room = room != null,
                // (not before its shadow is out of reach; a zoomed camera sees further)
                lodAt = (QualityShadow + 26f) * Mathf.Max(1f, 0.7265f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) };
            if (room != null)
            {
                var tr = room.transform;
                job.roomC = tr.TransformPoint((room.min + room.max) * 0.5f);
                job.roomE = (room.max - room.min) * 0.5f;
                job.roomR = new float3x3(math.conjugate(tr.rotation));
            }
            job.Schedule(n, 128).Complete();
            Behind = Small = ShadowOnly = 0;
            Count = n - from;
            for (int i = from; i < n; i++)
            {
                byte s = now[i];
                if (s == 1) Small++;
                else if (s == 2) Behind++;
                else if (s == 3) ShadowOnly++;
                if (i >= mid)
                {
                    var t = tanks[i - mid];
                    if (s == 3) s = 0;
                    if (s != t.state || (s != 0 && Time.time > t.next))
                    {
                        t.next = Time.time + 0.5f;
                        Hide(t, s != 0);
                        t.state = s;
                    }
                    continue;
                }
                if (s == old[i]) continue;
                if (i < still) { Set(rends[i], modes[i], s); old[i] = s; }
                else
                {
                    var m = movers[i - still];
                    Set(m.r, m.m, s);
                    m.state = s;
                }
            }
        }

        static float QualityShadow =>
            GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset u ? u.shadowDistance
                : 40f;
    }
}
