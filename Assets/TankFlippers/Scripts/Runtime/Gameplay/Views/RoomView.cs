using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A piece of room decoration: small while it is carried (<see cref="Dress"/>), and what it does by itself or when somebody
    /// plays with it once it is up. Runs on every peer for itself; `World.PlayFx` kind 12 = somebody pressed [E].</summary>
    public class RoomView : MonoBehaviour
    {
        PM model;
        Transform vis, part, hourHand, minuteHand;
        Vector3 pivot;
        Quaternion rest;
        float born = 1f, used = 99f, spin, sway;
        int note, lastHour = -1;
        const float PopTime = 0.45f;

        // ------------------------------------------------------------------ what it is
        /// <summary>What [E] does to it (null: nothing).</summary>
        public static string Verb(PM m)
        {
            switch (m)
            {
                case PM.QBass: return "Press the button";
                case PM.QCuckoo: return "Call the cuckoo";
                case PM.QGrandClock: return "Make it strike";
                case PM.QGlobe: return "Give it a spin";
                case PM.QArcade: return "Play a round";
                case PM.QFeeder: return "Turn the crank";
                case PM.QHelmet: return "Knock";
                case PM.QPuffbag: return "Squeeze it";
                default: return null;
            }
        }

        /// <summary>Seconds until it can be done again.</summary>
        public static float Busy(PM m) => m == PM.QBass ? 6.2f : m == PM.QArcade ? 3.2f : m == PM.QGrandClock ? 2.6f : m == PM.QCuckoo ? 1.8f
            : m == PM.QHelmet ? 1.4f : 0.35f;

        /// <summary>What a player bumps into: the pot, not the leaves.</summary>
        public static Vector2 Core(PM m)
        {
            switch (m)
            {
                case PM.QPalm: return new Vector2(0.38f, 0.38f);
                case PM.QMonstera: return new Vector2(0.42f, 0.42f);
                case PM.QCactus: return new Vector2(0.45f, 0.38f);
                case PM.QCoats: return new Vector2(0.45f, 0.45f);
                case PM.QFlamingo: return new Vector2(0.32f, 0.36f);
                case PM.QSurf: return new Vector2(0.5f, 0.22f);
                default: return Vector2.zero;
            }
        }

        /// <summary>From World.DoSpawnProp: small and standing on its lower edge, or full size and alive.</summary>
        public static void Dress(PropRt p)
        {
            var pv = p.v;
            var m = p.def.model;
            var t = pv.mf.transform;
            if (p.count != 1)
            {
                if (RoomItems.IsRug(m))
                {
                    pv.mf.sharedMesh = PictureArt.Roll(m);
                    pv.col.center = pv.mf.sharedMesh.bounds.center;
                    pv.col.size = pv.mf.sharedMesh.bounds.size;
                }
                var b = pv.mf.sharedMesh.bounds;
                t.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                return;
            }
            var mount = RoomItems.Get(m).mount;
            // what stands is furniture. The rest is only looked at: nobody bumps into a picture
            int layer = mount == Mount.Floor ? Layers.Default : Layers.Npc;
            pv.gameObject.layer = t.gameObject.layer = layer;
            var core = Core(m);
            var size = pv.col.size;
            if (core.x > 0)
            {
                size.x = core.x;
                size.z = core.y;
            }
            if (mount == Mount.Wall) size.z = Mathf.Max(size.z, 0.05f);
            if (mount == Mount.Ceiling) size = Vector3.Max(size, Vector3.one * 0.3f);
            pv.col.size = size;
            if (core.x > 0) pv.col.center = new Vector3(0, pv.col.center.y, 0);
            pv.gameObject.AddComponent<RoomView>().Begin(m, pv.mf, World.I != null && World.I.JustAppeared);
        }

        /// <summary>A piece that belongs to a place (Dress.cs) and does something by itself: hands that turn, bubbles, swaying.</summary>
        public static void Bring(GameObject go, PM m)
        {
            switch (m)
            {
                case PM.QFishClock:
                case PM.QCuckoo:
                case PM.QGrandClock:
                case PM.QBubble:
                case PM.QMobile:
                case PM.QWhale:
                case PM.QShip:
                case PM.QLanterns:
                    // (its own object moves; what it was put on keeps its place)
                    var mf = Mats.MakeObj("Alive", go.GetComponent<MeshFilter>().sharedMesh, PropArt.Mat(m),
                        go.transform).GetComponent<MeshFilter>();
                    Destroy(go.GetComponent<MeshRenderer>());
                    Destroy(go.GetComponent<MeshFilter>());
                    go.AddComponent<RoomView>().Begin(m, mf, false);
                    break;
            }
        }

        void Begin(PM m, MeshFilter mf, bool pop)
        {
            model = m;
            vis = mf.transform;
            sway = Random.value * 10f;
            rest = Quaternion.identity;
            switch (m)
            {
                case PM.QFishClock: Hands(new Vector3(0.02f, 0, 0.055f), 0.075f, 0.118f, 0.012f); break;
                case PM.QCuckoo: Hands(new Vector3(0, 0.02f, 0.120f), 0.040f, 0.062f, 0.007f); break;
                case PM.QGrandClock: Hands(new Vector3(0, 1.69f, 0.207f), 0.085f, 0.138f, 0.013f); break;
                case PM.QBass: Split(mf, new Vector3(-0.06f, 0, 0.05f)); break;
                case PM.QGlobe: Split(mf, new Vector3(0, 0.8f, 0)); break;
                case PM.QMirrorBall: gameObject.AddComponent<BallLight>(); break;
                case PM.QBubble: Rising(); break;
            }
            if (!pop) return;
            born = 0f;
            vis.localScale = Vector3.one * 0.2f;
        }

        /// <summary>The model without its moving part, and the part by itself (exported from the same Blender model).</summary>
        void Split(MeshFilter mf, Vector3 turnsAt)
        {
            pivot = turnsAt;
            mf.sharedMesh = BlendArt.Mesh(model + "_Body");
            part = Mats.MakeObj("Part", BlendArt.Mesh(model + "_Part"), Mats.Vertex, vis).transform;
        }

        void Hands(Vector3 at, float hour, float minute, float w)
        {
            Transform Hand(float len, float wide, float z)
            {
                var mb = new MB();
                mb.RoundBox(new Vector3(0, len * 0.42f, 0), new Vector3(wide, len * 1.16f, 0.0025f), 0.0012f, Mats.C32("1c1c26"), 1);
                mb.Cylinder(new Vector3(0, 0, -0.002f), 0.004f, wide, wide, 10, Mats.C32("1c1c26"));
                var t = Mats.MakeObj("Hand", mb.ToMesh("hand"), Mats.Vertex, vis, false).transform;
                t.localPosition = at + Vector3.forward * z;
                return t;
            }
            hourHand = Hand(hour, w * 1.35f, 0f);
            minuteHand = Hand(minute, w, 0.0045f);
            Clock();
        }

        void Clock()
        {
            var now = System.DateTime.Now;
            float min = now.Minute + now.Second / 60f;
            minuteHand.localRotation = Quaternion.Euler(0, 0, min * 6f);
            hourHand.localRotation = Quaternion.Euler(0, 0, (now.Hour % 12 + min / 60f) * 30f);
            // strikes on the hour by itself
            if (lastHour >= 0 && now.Hour != lastHour && Verb(model) != null) Use();
            lastHour = now.Hour;
        }

        // ------------------------------------------------------------------ bubbles in the column
        Transform[] rising;
        void Rising()
        {
            var mb = new MB();
            mb.Sphere(Vector3.zero, 1f, Mats.Glow(Mats.C32("e8fbff")), 6, 10);
            var mesh = mb.ToMesh("risingbubble");
            rising = new Transform[14];
            for (int i = 0; i < rising.Length; i++) rising[i] = Mats.MakeObj("Bubble", mesh, Mats.Vertex, vis, false).transform;
        }

        void Rise()
        {
            for (int i = 0; i < rising.Length; i++)
            {
                float k = Mathf.Repeat(Time.time * (0.10f + 0.013f * (i % 5)) + i * 0.37f, 1f),
                    a = i * 2.4f + Mathf.Sin(Time.time * 1.3f + i) * 0.25f;
                float r = 0.143f + 0.004f * Mathf.Sin(k * 20f + i);
                rising[i].localPosition = new Vector3(Mathf.Cos(a) * r, 0.18f + 1.30f * k, Mathf.Sin(a) * r);
                rising[i].localScale = Vector3.one * ((0.008f + 0.005f * (i % 3)) * Mathf.Clamp01(Mathf.Min(k, 1f - k) * 12f));
            }
        }

        // ------------------------------------------------------------------ somebody plays with it
        // "My Bonnie lies over the ocean" (when it sounds, half tones above the lowest note)
        static readonly Vector2[] Bonnie = { new Vector2(0f, 0), new Vector2(0.38f, 9), new Vector2(0.86f, 7), new Vector2(1.1f, 5),
            new Vector2(1.48f, 7), new Vector2(1.86f, 5), new Vector2(2.24f, 2), new Vector2(2.62f, 0), new Vector2(3.0f, -3),
            new Vector2(3.95f, 0), new Vector2(4.33f, 9), new Vector2(4.8f, 7), new Vector2(5.1f, 5), new Vector2(5.4f, 5),
                new Vector2(5.7f, 4) };

        public void Use()
        {
            used = 0f;
            note = 0;
            var at = vis.TransformPoint(vis.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            switch (model)
            {
                case PM.QGlobe:
                    spin += 620f;
                    Sfx.At(SfxId.Whoosh, at, 0.6f, 1.1f);
                    break;
                case PM.QPuffbag:
                    Sfx.At(SfxId.Squeak, at, 0.8f, Random.Range(0.55f, 0.8f));
                    Fx.Dust(at + Vector3.up * 0.2f, Vector3.up, new Color(1f, 0.95f, 0.8f), 5);
                    break;
                case PM.QFeeder:
                    Sfx.At(SfxId.Coin, at, 0.6f, 1.2f);
                    break;
                case PM.QHelmet:
                    Sfx.At(SfxId.Clack, at, 0.8f, 0.6f);
                    break;
                case PM.QArcade: won = Random.value < 0.6f; break;
                case PM.QBass:
                    Sfx.At(SfxId.Click, at);
                    break;
            }
        }

        /// <summary>Sounds and gags that come a moment later: true the first frame after second <paramref name="t"/>.</summary>
        bool Due(float t)
        {
            if (used < t) return false;
            note++;
            return true;
        }

        void Playing()
        {
            var at = vis.TransformPoint(vis.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            switch (model)
            {
                case PM.QBass:
                    if (note < Bonnie.Length && Due(Bonnie[note].x))
                    {
                        float p = Mathf.Pow(2f, (Bonnie[note - 1].y - 5f) / 12f);
                        Sfx.At(SfxId.Trumpet, at, 0.35f, 0.5f * p);
                        Sfx.At(SfxId.Talk, at, 0.8f, 0.55f * p);
                        if (note % 3 == 1) Fx.Stars(at + vis.forward * 0.15f, 1);
                    }
                    break;
                case PM.QArcade:
                    if (note < 14 && Due(note * 0.2f))
                    {
                        if (note == 14) Sfx.At(won ? SfxId.LevelUp : SfxId.Sad, at, 0.6f, 1.2f);
                        else Sfx.At(note % 4 == 0 ? SfxId.Pop : SfxId.Click, at, 0.5f, 1f + 0.25f * (note * 5 % 7));
                        if (note % 5 == 0) Fx.Sparkle(at + vis.forward * 0.35f + Vector3.up * 0.3f, 3);
                    }
                    break;
                case PM.QCuckoo:
                    if (note < 4 && Due(new[] { 0f, 0.26f, 0.75f, 1.01f }[note]))
                        Sfx.At(SfxId.Squeak, at, 0.7f, note % 2 == 1 ? 0.75f : 0.6f);
                    break;
                case PM.QGrandClock:
                    if (note < 3 && Due(note * 0.8f)) Sfx.At(SfxId.Ding, at, 0.9f, 0.38f);
                    break;
                case PM.QFeeder:
                    if (note < 1 && Due(0.35f))
                    {
                        var hatch = vis.TransformPoint(new Vector3(0, 0.55f, 0.24f));
                        Sfx.At(SfxId.Gravel, hatch, 0.7f, 1.4f);
                        Fx.Bits(hatch, vis.forward + Vector3.up * 0.4f, Mats.Hex("d8743a"), Mats.Hex("8a9a3a"), 12);
                    }
                    break;
                case PM.QHelmet:
                    if (note < 2 && Due(0.35f + 0.35f * note))
                    {
                        Sfx.At(note == 1 ? SfxId.Bubble : SfxId.Talk, at, 0.8f, note == 1 ? 0.8f : 0.45f);
                        if (note == 1) Fx.Bubbles(vis.TransformPoint(new Vector3(0, 1.1f, 0.1f)), 8);
                    }
                    break;
            }
        }
        bool won;

        // ------------------------------------------------------------------ every frame
        static float Back(float k)
        {
            k = Mathf.Clamp01(k) - 1f;
            const float s = 1.9f;
            return k * k * ((s + 1) * k + s) + 1;
        }

        void Update()
        {
            float dt = Time.deltaTime, T = Time.time + sway;
            if (used < 20f)
            {
                used += dt;
                Playing();
            }
            var size = Vector3.one;
            var rot = rest;
            switch (model)
            {
                case PM.QMobile: rot = Quaternion.Euler(Mathf.Sin(T * 0.7f) * 1.5f, T * 9f, Mathf.Sin(T * 0.9f) * 2f); break;
                case PM.QWhale: rot = Quaternion.Euler(Mathf.Sin(T * 0.45f) * 0.9f, Mathf.Sin(T * 0.21f) * 2.5f,
                    Mathf.Sin(T * 0.37f) * 0.8f); break;
                case PM.QShip: rot = Quaternion.Euler(Mathf.Sin(T * 0.8f) * 2.2f, Mathf.Sin(T * 0.25f) * 6f,
                    Mathf.Sin(T * 0.6f) * 1.4f); break;
                case PM.QLanterns: rot = Quaternion.Euler(Mathf.Sin(T * 0.8f) * 1.2f, Mathf.Sin(T * 0.4f) * 3f,
                    Mathf.Sin(T * 0.65f) * 1.2f); break;
                case PM.QMirrorBall: rot = Quaternion.Euler(0, T * 24f, 0); break;
                case PM.QPuffbag:
                    if (used < 1.2f)
                    {
                        float q = Mathf.Exp(-used * 4f) * Mathf.Cos(used * 19f) * 0.32f;
                        size = new Vector3(1f + q * 0.45f, 1f - q, 1f + q * 0.45f);
                    }
                    break;
                case PM.QHelmet:
                    if (used < 1.2f) rot = Quaternion.Euler(0, Mathf.Sin(used * 34f) * 3f * Mathf.Exp(-used * 3f), 0);
                    break;
                case PM.QFeeder:
                    if (used < 0.7f) rot = Quaternion.Euler(0, 0, Mathf.Sin(used * 38f) * 1.6f * (1f - used / 0.7f));
                    break;
                case PM.QArcade:
                    if (used < 2.8f) rot = Quaternion.Euler(0, 0, Mathf.Sin(used * 31f) * 0.5f);
                    break;
                case PM.QCuckoo:
                    if (used < 1.5f) rot = Quaternion.Euler(0, 0, Mathf.Sin(used * 24f) * 3f * Mathf.Exp(-used * 2f));
                    break;
                case PM.QBass:
                {
                    // head out, tail out, in time with the song
                    float a = used < 6f ? Mathf.Sin(used * 8.2f) * 21f : 0f;
                    var q = Quaternion.Euler(0, a, 0);
                    part.localRotation = q;
                    part.localPosition = pivot - q * pivot + Vector3.forward * (Mathf.Abs(a) * 0.0016f);
                    break;
                }
                case PM.QGlobe:
                {
                    spin *= Mathf.Exp(-0.75f * dt);
                    if (spin < 2f) spin = 0f;
                    var axis = new Vector3(Mathf.Sin(23f * Mathf.Deg2Rad), Mathf.Cos(23f * Mathf.Deg2Rad), 0);
                    part.localRotation = Quaternion.AngleAxis(-spin * dt, axis) * part.localRotation;
                    part.localPosition = pivot - part.localRotation * pivot;
                    break;
                }
            }
            if (hourHand != null) Clock();
            if (rising != null) Rise();
            if (born < 1f)
            {
                born = Mathf.Min(1f, born + dt / PopTime);
                size *= Mathf.LerpUnclamped(0.2f, 1f, Back(born));
            }
            vis.localScale = size;
            vis.localRotation = rot;
        }

        /// <summary>The spots of a mirror ball run over floor and walls.</summary>
        class BallLight : MonoBehaviour
        {
            const int N = 90;
            Mesh mesh;
            Transform t;
            readonly Vector3[] dir = new Vector3[N], verts = new Vector3[N * 4];
            readonly float[] wide = new float[N];
            readonly Color32[] tint = new Color32[N * 4];
            float dark = -1f;

            void Start()
            {
                var rng = new System.Random(5);
                var cols = new Color32[N * 4];
                var tris = new int[N * 6];
                var norm = new Vector3[N * 4];
                Color32[] kinds = { new Color32(255, 250, 225, 105), new Color32(200, 230, 255, 95), new Color32(255, 205, 235, 90) };
                for (int i = 0; i < N; i++)
                {
                    float a = i * 2.39996f, y = 0.35f - 1.3f * (i + 0.5f) / N;
                    dir[i] = new Vector3(Mathf.Cos(a) * Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), y,
                        Mathf.Sin(a) * Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)));
                    wide[i] = 0.05f + 0.05f * (float)rng.NextDouble();
                    for (int k = 0; k < 4; k++) { cols[i * 4 + k] = tint[i * 4 + k] = kinds[i % 3]; norm[i * 4 + k] = Vector3.up; }
                    int v = i * 4, q = i * 6;
                    tris[q] = v; tris[q + 1] = v + 1; tris[q + 2] = v + 2; tris[q + 3] = v; tris[q + 4] = v + 2; tris[q + 5] = v + 3;
                }
                mesh = new Mesh { name = "balllight" };
                mesh.MarkDynamic();
                mesh.vertices = verts;
                mesh.normals = norm;
                mesh.colors32 = cols;
                mesh.triangles = tris;
                var go = Mats.MakeObj("BallLight", mesh, Mats.Clear, transform.parent, false);
                t = go.transform;
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
            }

            /// <summary>By day you hardly see it; with the lights off it's a disco.</summary>
            void Shine(float k)
            {
                if (Mathf.Abs(k - dark) < 0.01f) return;
                dark = k;
                var c = mesh.colors32;
                for (int i = 0; i < c.Length; i++)
                {
                    c[i] = tint[i];
                    c[i].a = (byte)(tint[i].a * Mathf.Lerp(0.16f, 1.25f, k));
                }
                mesh.colors32 = c;
            }

            void LateUpdate()
            {
                Shine(Mathf.MoveTowards(Mathf.Max(0f, dark), World.I != null && World.I.lightsOff ? 1f : 0f, Time.deltaTime * 2f));
                var o = transform.localPosition + Vector3.down * 0.55f;
                if (!World.RoomSize(o, out var lo, out var hi)) return;
                var turn = Quaternion.Euler(0, Time.time * 24f, 0);
                for (int i = 0; i < N; i++)
                {
                    var d = turn * dir[i];
                    float tx = ((d.x > 0 ? hi.x : lo.x) - o.x) / (Mathf.Abs(d.x) < 1e-4f ? 1e-4f : d.x),
                        ty = ((d.y > 0 ? hi.y : lo.y) - o.y) / (Mathf.Abs(d.y) < 1e-4f ? 1e-4f : d.y),
                        tz = ((d.z > 0 ? hi.z : lo.z) - o.z) / (Mathf.Abs(d.z) < 1e-4f ? 1e-4f : d.z);
                    float len = Mathf.Min(tx, Mathf.Min(ty, tz));
                    var p = o + d * len;
                    Vector3 n = len == tx ? Vector3.left * Mathf.Sign(d.x) : len == ty ? Vector3.down * Mathf.Sign(d.y) : Vector3.back * Mathf.Sign(d.z);
                    // the further away and the flatter it lands, the longer the spot
                    var u = Vector3.ProjectOnPlane(d, n);
                    u = u.sqrMagnitude < 1e-3f ? Vector3.ProjectOnPlane(Vector3.right + Vector3.up, n).normalized : u.normalized;
                    var v = Vector3.Cross(n, u);
                    float s = wide[i] * (0.5f + len * 0.16f), stretch = Mathf.Min(2.2f,
                        1f / Mathf.Max(0.35f, Mathf.Abs(Vector3.Dot(d, n))));
                    p += n * 0.016f;
                    verts[i * 4] = p - u * (s * stretch) - v * s;
                    verts[i * 4 + 1] = p - u * (s * stretch) + v * s;
                    verts[i * 4 + 2] = p + u * (s * stretch) + v * s;
                    verts[i * 4 + 3] = p + u * (s * stretch) - v * s;
                }
                mesh.vertices = verts;
                mesh.RecalculateBounds();
            }

            void OnDestroy()
            {
                if (t != null) Destroy(t.gameObject);
                if (mesh != null) Destroy(mesh);
            }
        }
    }
}
