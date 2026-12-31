using System.Collections.Generic;
using UnityEngine;
using Kind = TF.ZooArt.Kind;

namespace TF
{
    /// <summary>The living part of Wildwood Zoo (Locations.ZooHouse builds the pens): every animal wanders, grazes, swims or climbs in
    /// its own pen and comes over to have a look when a player stands at the fence. Runs on every peer for itself (nothing to
    /// sync), also when the zoo is only seen from the town; far away it sleeps.</summary>
    public partial class ZooView : MonoBehaviour
    {
        public static ZooView I;

        public enum Mode
        {
            Walk, Bathe, Wade, Waddle, Swim, Climb, Peek, Sit, Perch, Cruise, Show, Soak, Paddle, Fish, Fly
        }

        public class Beast
        {
            // no = (x, z, radius) to keep out of
            public ZooArt.Rig g;
            public Mode mode;
            public Rect area;
            public List<Vector3> no;
            public Vector3 pos, goal;
            public float yaw, y, speed, turn, amp, radius;
            public bool walking;
            public float t, phase, blend, down, downTo, lie, lieTo, ph, cool, act;
            public List<Vector3> perches;
            /// <summary>Which perches are joined by a branch (null = it leaps wherever it likes).</summary>
            public List<(int a, int b)> ways;
            public int at, to, to0 = -1;
            public float hop = -1f;
            // (the ones from Blender: up on the hind legs, a fan opened, the landing of a leap)
            public float stand, standT, fan, fanT, soft;
            /// <summary>What it plays with (a sea lion's ball), whom it follows (a duckling).</summary>
            public Transform prop;
            public Beast leader;
            /// <summary>Lives outside, among the visitors (a peacock).</summary>
            public bool free;
            /// <summary>Walks about in its area (the others sit, climb, swim their round or stay by their hole).</summary>
            public bool Roams => mode == Mode.Walk || mode == Mode.Bathe || mode == Mode.Wade || mode == Mode.Waddle;
        }

        public readonly List<Beast> beasts = new List<Beast>();
        readonly List<(Transform tf, float ph, float amp)> swings = new List<(Transform, float, float)>();
        readonly List<(Transform tf, float ph, float amp)> bobs = new List<(Transform, float, float)>();
        readonly List<(Transform tf, Vector3 axis, float speed, Quaternion rest)> spins =
            new List<(Transform, Vector3, float, Quaternion)>();
        readonly List<(Transform tf, float ph)> rides = new List<(Transform, float)>();
        readonly List<Vector3> steams = new List<Vector3>();
        readonly List<(Transform tf, float ph)> ripples = new List<(Transform, float)>();
        Transform root, pen;
        bool live, near = true;
        int frame;
        float lodT, t, hello;
        System.Random r = new System.Random(77);

        public void Setup(Transform rt, bool isLive)
        {
            root = rt;
            live = isLive;
            if (live) I = this;
            pen = new GameObject("Animals").transform;
            pen.SetParent(root, false);
            Moves.Mark(pen);
        }

        void OnDestroy() { if (I == this) I = null; }
        float R(float a, float b) => a + (b - a) * (float)r.NextDouble();

        // ------------------------------------------------------------------ who lives here
        /// <summary>Where the pen that is being built stands: everything given to Add and Ripple is moved by this much.</summary>
        public Vector3 Shift;

        public List<Vector3> Shifted(List<Vector3> l)
        {
            var o = new List<Vector3>();
            foreach (var p in l) o.Add(p + Shift);
            return o;
        }

        /// <summary>An animal in its pen (root-local rect, floor height y). Keep-outs are (x, z, radius).</summary>
        public Beast Add(Kind k, Mode m, Rect area, float y = 0f, float scale = 1f, List<Vector3> no = null, Vector3? start = null,
            float yaw = float.NaN, int coat = 0)
        {
            y += Shift.y;
            area.position += new Vector2(Shift.x, Shift.z);
            var keep = new List<Vector3>();
            if (no != null) foreach (var n in no) keep.Add(new Vector3(n.x + Shift.x, n.y + Shift.z, n.z));
            var b = new Beast { g = ZooArt.Build(k, pen, scale, coat), mode = m, area = area, y = y, no = keep,
                ph = R(0, 60f), t = R(0.5f, 6f), cool = R(4f, 20f) };
            (b.speed, b.turn, b.amp, b.radius) = k == Kind.Elephant ? (0.95f, 38f, 15f, 1.7f)
                : k == Kind.Giraffe ? (1.1f, 45f, 13f, 1.3f)
                : k == Kind.Zebra ? (1.15f, 95f, 22f, 0.9f)
                : k == Kind.Lion || k == Kind.Lioness ? (0.8f, 90f, 21f, 0.9f)
                : k == Kind.Panda ? (0.55f, 60f, 20f, 0.8f)
                : k == Kind.Hippo ? (0.5f, 40f, 16f, 1.5f)
                : k == Kind.Flamingo ? (0.35f, 70f, 14f, 0.4f)
                : k == Kind.Penguin ? (0.45f, 150f, 0f, 0.3f) : k == Kind.Tortoise ? (0.12f, 20f, 16f, 0.7f) : (0.5f, 90f, 0f, 0.3f);
            if (ZooArt.FromBlender(k)) (b.speed, b.turn, b.amp, b.radius) = ZooArt.Moves(k);
            b.speed *= Mathf.Sqrt(scale);
            b.radius *= scale;
            b.pos = start.HasValue ? start.Value + Shift : Spot(b);
            b.pos.y = y;
            b.yaw = float.IsNaN(yaw) ? R(0, 360f) : yaw;
            b.goal = b.pos;
            b.g.tf.localPosition = b.pos;
            b.g.tf.localRotation = Quaternion.Euler(0, b.yaw, 0);
            beasts.Add(b);
            // (in the town it is hidden behind the houses and from far away, as a whole)
            float tall = b.g.height * scale, reach = Mathf.Max(tall, b.g.length * scale) * 0.75f + 0.2f;
            if (!live) Sight.Add(b.g.tf.gameObject, tall * 0.5f, reach);
            return b;
        }

        /// <summary>Something hanging that swings (a tyre on its rope).</summary>
        public void Swing(Transform tf, float amp)
        {
            Moves.Mark(tf);
            swings.Add((tf, R(0, 6f), amp));
        }

        /// <summary>Something that turns and turns (a wind wheel, a carousel): degrees per second.</summary>
        public void Spin(Transform tf, Vector3 axis, float speed)
        {
            Moves.Mark(tf);
            spins.Add((tf, axis, speed, tf.localRotation));
        }

        /// <summary>A carousel animal on its pole, up and down.</summary>
        public void Ride(Transform tf, float ph)
        {
            Moves.Mark(tf);
            rides.Add((tf, ph));
        }

        /// <summary>Steam rises here (only while somebody is close enough to see it).</summary>
        public void Steam(Vector3 at) => steams.Add(at + Shift);

        /// <summary>A thing the animals play with, and an empty spot things can hang on.</summary>
        public Transform Prop(string name, MB mb) => Mats.MakeObj(name, mb.ToMesh(name), Mats.Vertex, pen).transform;

        public Transform Holder(Vector3 at)
        {
            var t = new GameObject("Holder").transform;
            t.SetParent(pen, false);
            t.localPosition = at + Shift;
            return t;
        }

        /// <summary>Something that floats: it rolls a little and turns on the spot.</summary>
        public void Bob(Transform tf, float amp)
        {
            Moves.Mark(tf);
            bobs.Add((tf, R(0, 6f), amp));
        }

        /// <summary>A ring that keeps spreading on a water surface.</summary>
        public void Ripple(Vector3 at, float size)
        {
            var mb = new MB();
            mb.Torus(Vector3.zero, 1f, 0.02f, 28, 4, Mats.C32("e6f8ff"));
            var go = Mats.MakeObj("Ripple", mb.ToMesh("ripple"), Mats.Vertex, pen, false);
            go.transform.localPosition = at + Shift;
            go.transform.localScale = new Vector3(size, 0.3f, size);
            ripples.Add((go.transform, R(0, 1f)));
        }

        // ------------------------------------------------------------------ where to go
        bool Blocked(Beast b, Vector3 a, Vector3 c)
        {
            foreach (var n in b.no)
            {
                var o = new Vector2(n.x, n.y);
                Vector2 p = new Vector2(a.x, a.z), q = new Vector2(c.x, c.z), d = q - p;
                float rr = n.z + b.radius * 0.75f;
                if ((o - p).magnitude < rr && (o - q).magnitude > (o - p).magnitude) continue; // already inside: only the way out
                float s = d.sqrMagnitude < 1e-4f ? 0 : Mathf.Clamp01(Vector2.Dot(o - p, d) / d.sqrMagnitude);
                if ((p + d * s - o).magnitude < rr) return true;
            }
            foreach (var o in beasts)
            {
                if (o == b || o.mode != b.mode || (o.pos - c).sqrMagnitude > 400f) continue;
                float rr = (o.radius + b.radius) * 0.9f;
                if ((o.pos - c).magnitude < rr || o.walking && (o.goal - c).magnitude < rr) return true;
                Vector3 d = c - a;
                float s = d.sqrMagnitude < 1e-4f ? 0 : Mathf.Clamp01(Vector3.Dot(o.pos - a, d) / d.sqrMagnitude);
                if (s > 0.02f && (a + d * s - o.pos).magnitude < rr * 0.9f) return true;
            }
            return false;
        }

        Vector3 Spot(Beast b)
        {
            float m = b.radius * 0.9f;
            var p = b.pos;
            for (int i = 0; i < 40; i++)
            {
                p = new Vector3(R(b.area.xMin + m, b.area.xMax - m), b.y, R(b.area.yMin + m, b.area.yMax - m));
                bool ok = true;
                foreach (var n in b.no) if ((new Vector2(n.x, n.y) - new Vector2(p.x, p.z)).magnitude < n.z + b.radius) ok = false;
                foreach (var o in beasts) if (o != b && (o.pos - p).magnitude < o.radius + b.radius) ok = false;
                if (ok) return p;
            }
            return p;
        }

        void Go(Beast b, Vector3? guest)
        {
            for (int i = 0; i < 14; i++)
            {
                Vector3 g;
                if (guest.HasValue && i == 0)
                {
                    float m = b.radius * 0.95f;
                    g = new Vector3(Mathf.Clamp(guest.Value.x, b.area.xMin + m, b.area.xMax - m), b.y,
                        Mathf.Clamp(guest.Value.z, b.area.yMin + m, b.area.yMax - m));
                }
                else
                {
                    g = Spot(b);
                    if ((g - b.pos).magnitude > Mathf.Max(b.area.width, b.area.height) * 0.7f) continue;
                }
                if ((g - b.pos).magnitude < 0.6f || Blocked(b, b.pos, g)) continue;
                b.goal = g;
                b.walking = true;
                b.t = 0;
                b.downTo = 0;
                b.lieTo = 0;
                return;
            }
            b.t = R(1f, 3f);
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            t += dt;
            lodT -= dt;
            var cam = PlayerController.Cam != null ? PlayerController.Cam : Camera.main;
            if (lodT <= 0)
            {
                lodT = 0.4f;
                bool n = cam == null || (cam.transform.position - root.TransformPoint(new Vector3(0, 0, 14f))).sqrMagnitude < 170f * 170f;
                if (n != near) { near = n; pen.gameObject.SetActive(n); }
            }
            if (!near) return;
            // the closest guest at the fences
            Vector3? guest = null;
            if (cam != null)
            {
                var g = root.InverseTransformPoint(cam.transform.position);
                if (g.y < 8f) guest = new Vector3(g.x, 0, g.z);
            }
            frame++;
            for (int i = 0; i < beasts.Count; i++)
            {
                // far away every third picture is enough
                var b = beasts[i];
                if (!guest.HasValue || (guest.Value - b.pos).sqrMagnitude < 45f * 45f) Live(b, dt, guest);
                else if ((frame + i) % 3 == 0) Live(b, dt * 3f, guest);
            }
            Salmons();
            foreach (var s in swings)
                s.tf.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f + s.ph) * s.amp, Mathf.Sin(t * 0.5f + s.ph) * 20f,
                    Mathf.Cos(t * 1.3f + s.ph) * s.amp * 0.3f);
            foreach (var (tf, axis, speed, rest) in spins)
                tf.localRotation = rest * Quaternion.AngleAxis(Mathf.Repeat(t * speed, 360f), axis);
            foreach (var (tf, ph) in rides) tf.localPosition = Vector3.up * (0.28f + Mathf.Sin(t * 1.5f + ph) * 0.24f);
            Steaming(dt, guest);
            Flutter(guest);
            Cabins(dt);
            Round(dt);
            Guide();
            foreach (var (tf, ph, amp) in bobs)
            {
                tf.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f + ph) * amp * 0.6f, Mathf.Sin(t * 0.23f + ph) * amp * 3f,
                    Mathf.Sin(t * 1.3f + ph * 2f) * amp);
                tf.localPosition = Vector3.up * (Mathf.Sin(t * 1.1f + ph) * 0.02f);
            }
            foreach (var (tf, ph) in ripples)
            {
                float k = Mathf.Repeat(t * 0.3f + ph, 1f);
                float s = 0.25f + k * 1.1f;
                tf.localScale = new Vector3(s, 0.35f * (1f - k), s);
            }
        }

        static float Off(Beast b, Vector3 g)
        {
            float dx = Mathf.Max(b.area.xMin - g.x, g.x - b.area.xMax, 0f), dz = Mathf.Max(b.area.yMin - g.z, g.z - b.area.yMax, 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        void Live(Beast b, float dt, Vector3? guest)
        {
            var g = b.g;
            float time = t + b.ph;
            bool close = guest.HasValue && Off(b, guest.Value) < 5.5f;
            switch (b.mode)
            {
                case Mode.Swim: Swim(b, time); return;
                case Mode.Cruise: Cruise(b, dt, time, guest.HasValue && Off(b, guest.Value) < 16f); return;
                case Mode.Show: Perform(b, dt, time, guest, guest.HasValue && Off(b, guest.Value) < 12f); return;
                case Mode.Soak: Soak(b, time, guest, close); return;
                case Mode.Paddle: Paddle(b, dt, time); return;
                case Mode.Fish: Fisher(b, dt, time); return;
                case Mode.Fly: Fly(b, time); return;
                case Mode.Climb: Climb(b, dt, time, guest, close); return;
                case Mode.Peek: Peek(b, dt, time, guest, close); return;
                case Mode.Sit: // the panda has his bamboo, nothing else matters
                {
                    float bite = Mathf.SmoothStep(0, 1, Mathf.PingPong(time * 0.55f, 1.6f) - 0.3f),
                        chew = Mathf.Sin(time * 9f) * (bite > 0.6f ? 1f : 0.25f);
                    g.armR.localRotation = Quaternion.Euler(-8f - bite * 48f, -bite * 14f, 0);
                    g.armL.localRotation = Quaternion.Euler(6f + Mathf.Sin(time * 0.7f) * 5f, 0, 0);
                    g.head.localRotation = Quaternion.Euler(6f + bite * 6f + chew * 1.8f, Mathf.Sin(time * 0.31f) * 12f,
                        Mathf.Sin(time * 0.5f) * 5f);
                    g.body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 0.6f) * 2.5f);
                    return;
                }
                case Mode.Perch:
                {
                    float flap = Mathf.Max(0, Mathf.Sin(time * 0.45f) - 0.93f) * 14f, f = Mathf.Sin(time * 26f) * 45f * flap;
                    g.armL.localRotation = Quaternion.Euler(0, 0, -flap * 60f + f);
                    g.armR.localRotation = Quaternion.Euler(0, 0, flap * 60f - f);
                    g.head.localRotation = Quaternion.Euler(Mathf.Sin(time * 2.6f) * 7f,
                        Mathf.Round(Mathf.Sin(time * 0.6f) * 2.4f) * 26f, Mathf.Round(Mathf.Sin(time * 0.37f) * 1.4f) * 16f);
                    g.body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(time * 2.6f)) * 0.012f;
                    return;
                }
            }
            // ---- walkers
            b.cool -= dt;
            bool hopper = g.kind == Kind.Kangaroo || g.kind == Kind.KangarooMum;
            if (b.walking)
            {
                var to = b.goal - b.pos;
                to.y = 0;
                b.t += dt;
                if (to.magnitude < 0.25f + b.radius * 0.12f || b.t > 40f)
                {
                    b.walking = false;
                    b.t = R(3f, 10f);
                    bool lion = g.kind == Kind.Lion || g.kind == Kind.Lioness || g.kind == Kind.Tiger || g.kind == Kind.Capybara;
                    if (close && b.t < 9f) { b.t = R(4f, 7f); b.downTo = 0; }
                    else
                    {
                        b.downTo = r.NextDouble() < 0.6 ? 1f : 0f;
                        if (lion && r.NextDouble() < 0.7) { b.lieTo = 1f; b.t = R(12f, 35f); }
                    }
                }
                else
                {
                    float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, off = Mathf.Abs(Mathf.DeltaAngle(b.yaw, want));
                    b.yaw = Mathf.MoveTowardsAngle(b.yaw, want, b.turn * dt);
                    float sp = b.lie > 0.1f ? 0 : b.speed * Mathf.Clamp01(1.15f - off / 60f) * (b.mode == Mode.Bathe ? 0.6f : 1f);
                    if (off > 60f) sp = b.lie > 0.1f ? 0 : b.speed * 0.12f;
                    if (hopper) sp *= Leap(b.phase) > 0 ? 1.3f : 0.15f;
                    b.pos += Quaternion.Euler(0, b.yaw, 0) * Vector3.forward * (sp * dt);
                    float stride = b.amp > 1f ? 4f * g.legLen * g.tf.localScale.y * Mathf.Sin(b.amp * Mathf.Deg2Rad) : 0.3f;
                    if (hopper) b.phase += dt / (Leap(b.phase) > 0 ? 0.62f : 0.5f);
                    else b.phase += Mathf.Max(sp, b.speed * 0.4f * Mathf.Clamp01(off / 40f)) * dt / stride;
                }
            }
            else
            {
                b.t -= dt;
                if (close && b.lie < 0.1f && b.downTo < 0.5f) // look at the guest
                {
                    var d = guest.Value - b.pos;
                    float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(b.yaw, want);
                    if (Mathf.Abs(off) > 50f)
                    {
                        b.yaw = Mathf.MoveTowardsAngle(b.yaw, want, b.turn * 0.6f * dt);
                        b.phase += dt * 0.35f;
                    }
                }
                if (b.t <= 0) Go(b, close && r.NextDouble() < 0.75 ? guest : null);
            }
            b.blend = Mathf.MoveTowards(b.blend, b.walking ? 1f : 0f, dt * 3f);
            b.down = Mathf.MoveTowards(b.down, b.walking ? 0f : b.downTo, dt * 0.7f);
            b.lie = Mathf.MoveTowards(b.lie, b.walking ? 0 : b.lieTo, dt * 0.8f);
            float L = Mathf.SmoothStep(0, 1, b.lie), D = Mathf.SmoothStep(0, 1, b.down), w = b.phase * Mathf.PI * 2f;
            g.tf.localPosition = b.pos;
            g.tf.localRotation = Quaternion.Euler(0, b.yaw, 0);
            float look = 0; // the head turns towards a guest
            if (close && !b.walking && D < 0.5f)
            {
                var d = guest.Value - b.pos;
                look = Mathf.Clamp(Mathf.DeltaAngle(b.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), -50f, 50f);
            }
            b.act = Mathf.Lerp(b.act, look, dt * 3f);
            float idle = Mathf.Sin(time * 0.43f) * 14f * (1f - D);
            if (g.bl != null) { Animal(b, dt, time, L, D, w, idle, guest, close); return; }
            if (g.tail != null) g.tail.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.1f) * 5f, 0, Mathf.Sin(time * 1.9f) * 16f);
            if (g.kind == Kind.Penguin)
            {
                float wd = Mathf.Sin(w) * 9f * b.blend;
                g.body.localRotation = Quaternion.Euler(0, wd * 0.6f, wd);
                g.body.localPosition = Vector3.up * Mathf.Abs(Mathf.Cos(w)) * 0.015f * b.blend;
                float fl = 14f + 10f * b.blend + Mathf.Max(0, Mathf.Sin(time * 0.6f) - 0.9f) * 400f * Mathf.Abs(Mathf.Sin(time * 14f));
                g.armL.localRotation = Quaternion.Euler(0, 0, -fl);
                g.armR.localRotation = Quaternion.Euler(0, 0, fl);
                g.head.localRotation = Quaternion.Euler(D * 10f, b.act + idle, 0);
                return;
            }
            if (g.kind == Kind.Flamingo)
            {
                // on one leg while standing, the other tucked up; now and then the beak goes down into the water
                float tuck = 1f - b.blend;
                g.legs[0].localRotation = Quaternion.Euler(Mathf.Sin(w) * 16f * b.blend, 0, 0);
                g.legs[1].localRotation = Quaternion.Euler(-Mathf.Sin(w) * 16f * b.blend + tuck * 24f, 0, 0);
                g.legs[1].localScale = new Vector3(1, 1f - 0.52f * tuck, 1);
                g.head.localRotation = Quaternion.Euler(D * (158f + Mathf.Sin(time * 5f) * 4f), (b.act + idle) * (1f - D), 0);
                g.body.localRotation = Quaternion.Euler(D * 13f, 0, Mathf.Sin(time * 0.8f) * 1.4f);
                return;
            }
            float A = b.amp * b.blend;
            for (int i = 0; i < 4; i++)
            {
                float o = i == 0 ? 0f : i == 1 ? 0.5f : i == 2 ? 0.75f : 0.25f, a = Mathf.Sin(w + o * Mathf.PI * 2f) * A;
                g.legs[i].localRotation = Quaternion.Euler(Mathf.Lerp(a, i < 2 ? -84f : -78f, L), 0, L * (i % 2 == 0 ? -8f : 8f));
            }
            g.body.localPosition =
                new Vector3(0, Mathf.Abs(Mathf.Sin(w * 2f)) * 0.012f * g.height * b.blend - L * 0.44f + Mathf.Sin(time * 1.4f) * 0.004f, 0);
            g.body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(w) * 1.2f * b.blend);
            float nod = Mathf.Sin(w * 2f) * 2.5f * b.blend;
            switch (g.kind)
            {
                case Kind.Elephant: Trunk(b, dt, time, guest, close, nod + 4f, idle * 0.5f, D); break;
                case Kind.Giraffe:
                    g.head.localRotation = Quaternion.Euler(nod - 3f + D * (-6f + Mathf.Sin(time * 2.2f) * 2.5f), (b.act * 0.7f + idle), 0);
                    break;
                case Kind.Zebra:
                    g.head.localRotation = Quaternion.Euler(nod + D * (84f + Mathf.Sin(time * 4f) * 3f), (b.act + idle) * (1f - D), 0);
                    break;
                case Kind.Panda: g.head.localRotation = Quaternion.Euler(nod + D * 26f, b.act + idle, Mathf.Sin(time * 0.6f) * 6f); break;
                case Kind.Tortoise:
                    g.head.localRotation = Quaternion.Euler(D * 24f, idle, 0);
                    g.head.localPosition = new Vector3(0, 0.3f, 0.48f - 0.12f * Mathf.Max(0, Mathf.Sin(time * 0.3f)));
                    break;
                case Kind.Hippo:
                {
                    float yawn = Mathf.Clamp01((Mathf.Sin(time * 0.35f) - 0.8f) * 9f);
                    yawn = Mathf.SmoothStep(0, 1, yawn);
                    g.head.localRotation = Quaternion.Euler(-24f * yawn + (1f - yawn) * (3f + nod), b.act * 0.6f + idle * 0.6f, 0);
                    g.jaw.localRotation = Quaternion.Euler(46f * yawn, 0, 0);
                    break;
                }
                default: // lions: heads up when lying, a roar now and then
                {
                    float roar = b.cool < 0 && b.cool > -1.6f ? Mathf.Sin(-b.cool / 1.6f * Mathf.PI) : 0f;
                    if (b.cool < 0 && b.cool + dt >= 0 && g.kind == Kind.Lion && close)
                        Sfx.At(SfxId.Roar, g.tf.position + Vector3.up, 0.55f);
                    if (b.cool < -1.6f) b.cool = R(16f, 34f);
                    g.head.localRotation =
                        Quaternion.Euler(nod - 8f * L - 24f * roar * (g.kind == Kind.Lion ? 1f : 0f) + (1f - L) * D * 14f, b.act + idle,
                            0);
                    break;
                }
            }
        }

        /// <summary>Elephants: ears, a trunk that feels about in the hay, and a shower for whoever stands too close.</summary>
        void Trunk(Beast b, float dt, float time, Vector3? guest, bool close, float pitch, float yaw, float down)
        {
            var g = b.g;
            float ear = Mathf.Sin(time * 1.5f) * 10f + 6f;
            g.earL.localRotation = Quaternion.Euler(0, 24f + ear, 0);
            g.earR.localRotation = Quaternion.Euler(0, -24f - ear, 0);
            float up = 0;
            if (b.cool <= 0 && b.cool > -2.2f) up = Mathf.Clamp01(Mathf.Min(-b.cool * 2.2f, (b.cool + 2.2f) * 2.2f));
            else if (b.cool <= -2.2f) b.cool = R(18f, 40f);
            if (b.cool <= 0 && b.cool + dt > 0)
            {
                if (!close)
                {
                    if (guest.HasValue && Off(b, guest.Value) < 25f) Sfx.At(SfxId.Trumpet, g.tf.position + Vector3.up * 2.5f, 0.4f);
                }
                else b.act = Mathf.Clamp(b.act, -40f, 40f);
            }
            g.head.localRotation = Quaternion.Euler(pitch - up * 10f + down * 12f, b.act * 0.6f + yaw, 0);
            ZooArt.Trunk(g, Mathf.SmoothStep(0, 1, up), time);
            // (only for players who really stand there, and never the same one twice in a row)
            if (!live || !close || !guest.HasValue || Time.time < hello || g.tf.localScale.y < 0.8f || up < 0.95f) return;
            var tip = g.trunk[g.trunk.Length - 1].TransformPoint(new Vector3(0, -0.34f, 0));
            var cam = PlayerController.Cam;
            if (cam == null) return;
            hello = Time.time + 45f;
            var d = cam.transform.position + Vector3.up * 0.6f - tip;
            for (int i = 0; i < 6; i++) Fx.Splash(tip + d * (i * 0.13f), d.normalized * 1.4f, 7);
            Fx.Splash(cam.transform.position + cam.transform.forward * 0.6f, -cam.transform.forward, 16);
            Sfx.At(SfxId.Trumpet, tip, 0.6f);
            Sfx.At(SfxId.Splash, cam.transform.position, 0.6f);
            HUD.Toast("The elephant says hello.", ToastKind.Info);
        }

        void Swim(Beast b, float time)
        {
            // penguins fly under water: a wobbling loop behind the glass, porpoising now and then
            float rx = b.area.width * 0.5f - 0.35f, rz = b.area.height * 0.5f - 0.4f, a = time * 1.7f / Mathf.Max(1f, (rx + rz) * 0.5f);
            Vector3 P(float q) => new Vector3(b.area.center.x + Mathf.Cos(q) * rx * (0.72f + 0.28f * Mathf.Sin(q * 0.37f + b.ph)),
                b.y + 0.24f * Mathf.Sin(q * 2.3f + b.ph) + 0.1f * Mathf.Sin(q * 5.1f),
                b.area.center.y + Mathf.Sin(q) * rz * (0.75f + 0.25f * Mathf.Cos(q * 0.53f + b.ph)));
            var p = P(a);
            var d = P(a + 0.05f) - p;
            b.pos = p;
            b.g.tf.localPosition = p;
            b.g.tf.localRotation =
                Quaternion.LookRotation(d) * Quaternion.Euler(90f, 0, 0) * Quaternion.Euler(0, Mathf.Sin(a * 3f) * 18f, 0);
            float f = 35f + Mathf.Sin(time * 9f) * 28f;
            b.g.armL.localRotation = Quaternion.Euler(0, 0, -f);
            b.g.armR.localRotation = Quaternion.Euler(0, 0, f);
            b.g.head.localRotation = Quaternion.Euler(-62f, 0, 0);
        }

        void Climb(Beast b, float dt, float time, Vector3? guest, bool close)
        {
            var g = b.g;
            if (b.hop < 0)
            {
                b.t -= dt;
                b.pos = b.perches[b.at];
                float scratch = Mathf.Clamp01((Mathf.Sin(time * 0.6f) - 0.5f) * 4f);
                if (guest.HasValue && close)
                {
                    var d = guest.Value - b.pos;
                    b.yaw = Mathf.MoveTowardsAngle(b.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 160f * dt);
                }
                if (g.bl != null)
                {
                    Resting(b, time, scratch);
                    if (b.t <= 0) NextPerch(b, close);
                    return;
                }
                g.armR.localRotation = Quaternion.Euler(-scratch * (105f + Mathf.Sin(time * 16f) * 12f), 0, 0);
                g.armL.localRotation = Quaternion.Euler(-12f + Mathf.Sin(time) * 6f, 0, 0);
                g.head.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.3f) * 7f, Mathf.Round(Mathf.Sin(time * 0.7f) * 1.6f) * 28f,
                    scratch * 14f);
                g.body.localRotation = Quaternion.identity;
                g.body.localScale = Vector3.one;
                if (b.t <= 0) NextPerch(b, close);
            }
            else
            {
                Vector3 p = b.perches[b.at], q = b.perches[b.to];
                float d = (q - p).magnitude;
                bool walks = b.ways != null;
                b.hop += dt / (walks ? 0.15f + d * 1.15f : 0.35f + d * 0.13f);
                float k = Mathf.Clamp01(b.hop);
                b.pos = Vector3.Lerp(p, q, k) + Vector3.up * (walks ? 0 : Mathf.Sin(k * Mathf.PI) * (0.35f + d * 0.16f));
                var flat = q - p;
                if (flat.x * flat.x + flat.z * flat.z > 0.01f)
                    b.yaw = Mathf.MoveTowardsAngle(b.yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, 720f * dt);
                if (g.bl != null) Climbing(b, q - p, k);
                else
                {
                    g.armL.localRotation = g.armR.localRotation = Quaternion.Euler(-150f * Mathf.Sin(k * Mathf.PI), 0, 0);
                    g.body.localRotation = Quaternion.Euler(28f * Mathf.Sin(k * Mathf.PI), 0, 0);
                    g.body.localScale = new Vector3(1, 1f + 0.14f * Mathf.Sin(k * Mathf.PI), 1);
                }
                if (b.hop >= 1f)
                {
                    b.at = b.to;
                    b.hop = -1f;
                    b.pos = q;
                }
            }
            if (g.tail != null) g.tail.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.6f) * 10f, Mathf.Sin(time * 1.1f) * 22f, 0);
            g.tf.localPosition = b.pos;
            g.tf.localRotation = Quaternion.Euler(0, b.yaw, 0);
        }

        /// <summary>Off to another place within reach where nobody sits.</summary>
        void NextPerch(Beast b, bool close)
        {
            for (int i = 0; i < 16; i++)
            {
                int k = r.Next(b.perches.Count);
                if (b.ways != null)
                {
                    var (p, q) = b.ways[r.Next(b.ways.Count)];
                    // (looked for along the branches; mostly straight on, seldom back)
                    k = -1;
                    foreach (var (x, y) in b.ways)
                        if ((x == b.at || y == b.at) && r.NextDouble() < (x + y - b.at == b.to0 ? 0.08 : 0.5)) k = x + y - b.at;
                    if (k < 0) continue;
                }
                float d = (b.perches[k] - b.pos).magnitude;
                if (k == b.at || d > 4.2f) continue;
                bool busy = false;
                foreach (var o in beasts)
                    if (o != b && o.mode == Mode.Climb && o.perches.Count == b.perches.Count && (o.at == k || o.hop >= 0 && o.to == k))
                        busy = true;
                if (busy) continue;
                b.to = k;
                b.to0 = b.at;
                b.hop = 0;
                break;
            }
            b.t = b.ways != null ? r.NextDouble() < 0.72 ? 0f : R(4f, 14f) : b.g.bl != null ? R(3f, 14f) : R(1.5f, 7f);
            if (close && b.hop >= 0 && r.NextDouble() < 0.18) Sfx.At(SfxId.Chatter, b.g.tf.position, 0.4f, R(0.9f, 1.25f));
        }

        void Peek(Beast b, float dt, float time, Vector3? guest, bool close)
        {
            // up out of the burrow, scan the horizon, down again; a guest brings them all up
            b.t -= dt;
            if (b.t <= 0)
            {
                b.lieTo = b.lieTo > 0.5f && !close ? 0f : 1f;
                b.t = b.lieTo > 0.5f ? R(5f, 14f) : R(1.5f, 5f);
            }
            if (close && b.lieTo < 0.5f && b.t > 0.6f) b.t = R(0.05f, 0.6f);
            b.lie = Mathf.MoveTowards(b.lie, b.lieTo, dt * (b.lieTo > b.lie ? 4.5f : 3f));
            float k = Mathf.SmoothStep(0, 1, b.lie);
            b.g.tf.localPosition = b.pos + Vector3.up * (-0.56f * (1f - k) * b.g.tf.localScale.y + 0.02f);
            float want = close ? Mathf.Atan2(guest.Value.x - b.pos.x, guest.Value.z - b.pos.z) * Mathf.Rad2Deg : b.yaw;
            b.yaw = Mathf.MoveTowardsAngle(b.yaw, want, 200f * dt);
            b.g.tf.localRotation = Quaternion.Euler(0, b.yaw, 0);
            b.g.head.localRotation = Quaternion.Euler(Mathf.Sin(time * 0.9f) * 6f, close ? Mathf.Sin(time * 3f) * 5f
                : Mathf.Round(Mathf.Sin(time * 0.8f) * 2f) * 34f, 0);
            b.g.body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 1.5f) * 2f);
        }
    }
}
