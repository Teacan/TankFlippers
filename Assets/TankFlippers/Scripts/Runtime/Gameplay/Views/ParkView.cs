using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Everything that moves at Sea Life Bay Ocean Park (Locations.SeaLife), on every peer for itself: the show animals in
    /// the giant tanks (whale shark, mantas, sharks, turtles, a sardine school), the dolphin show, jelly columns, kelp, the
    /// carousel, the Ferris wheel, flags, the fountain, and the glass lift, whose up / down state is replicated (World.liftMask,
    /// Op.Lift). As scenery seen from the town only the open-air things run.</summary>
    public class ParkView : MonoBehaviour
    {
        public static ParkView I;
        LocInfo info;
        Transform root;
        bool live;
        float t, lodT;
        bool near = true;

        class Swimmer
        {
            public Transform tf;
            public Vector3 c;
            public float rx, rz, yAmp, w, ph, bank;
            public bool eight;
        }

        class Jelly { public Transform tf; public Vector3 c; public float r, h, spd, ph, size; }
        class Spinner { public Transform tf; public Vector3 axis; public float spd; }
        class Dolphin { public Transform tf; public float ph, z; public bool air; }
        readonly List<Swimmer> swim = new List<Swimmer>();
        readonly List<Jelly> jellies = new List<Jelly>();
        readonly List<Spinner> spin = new List<Spinner>();
        readonly List<Dolphin> dolphins = new List<Dolphin>();
        readonly List<(Transform tf, float ph, float amp)> kelp = new List<(Transform, float, float)>();
        readonly List<(Transform tf, float ph)> horses = new List<(Transform, float)>();
        readonly List<(Transform tf, float ang)> gondolas = new List<(Transform, float)>();
        readonly List<Transform> crowd = new List<Transform>(), jets = new List<Transform>();
        Vector3 wheelC;
        float wheelR, wheelA;
        Transform wheelTf;
        Vector3 arenaC;
        float arenaX, cheer = -9f;
        float[] liftY;
        bool[] liftUp;

        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));

        public void Setup(Transform r, LocInfo i, bool isLive)
        {
            root = r;
            info = i;
            live = isLive;
            t = 3f;
            if (live) I = this;
        }

        void OnDestroy() { if (I == this) I = null; }

        /// <summary>Everything that this view moves (tests look whether it is all still there).</summary>
        public IEnumerable<Transform> Moving()
        {
            foreach (var s in swim) yield return s.tf;
            foreach (var j in jellies) yield return j.tf;
            foreach (var s in spin) yield return s.tf;
            foreach (var d in dolphins) yield return d.tf;
            foreach (var k in kelp) yield return k.tf;
            foreach (var h in horses) yield return h.tf;
            foreach (var g in gondolas) yield return g.tf;
            foreach (var c in crowd) yield return c;
            foreach (var j in jets) yield return j;
            if (wheelTf != null) yield return wheelTf;
        }

        GameObject Obj(string name, MB mb, Vector3 pos, Material mat = null, bool shadows = true)
        {
            var go = Mats.MakeObj(name, mb.ToMesh(name), mat != null ? mat : Mats.Vertex, root, shadows);
            go.transform.localPosition = pos;
            return go;
        }

        /// <summary>Lets the toon shader bend a body from head (+z) to tail (-z): metres of sway at the tail, waves along it,
        /// speed.</summary>
        internal static void Undulate(GameObject go, float len, float amp, float freq, float speed, float flap = 0f)
        {
            var mr = go.GetComponent<MeshRenderer>();
            var b = new MaterialPropertyBlock();
            b.SetFloat(Mats._SwimAmp, amp);
            b.SetFloat(Mats._SwimFreq, freq);
            b.SetFloat(Mats._SwimSpeed, speed);
            b.SetFloat(Mats._SwimPhase, len * 3.7f);
            b.SetFloat(Mats._SwimHead, len * 0.4f);
            b.SetFloat(Mats._SwimTail, -len * 0.5f);
            b.SetFloat(Mats._FlapAmp, flap);
            mr.SetPropertyBlock(b);
        }

        // ------------------------------------------------------------------ animals (nose +z, metres)
        /// <summary>kind 0 reef shark, 1 hammerhead, 2 whale shark, 3 dolphin.</summary>
        internal static MB Shark(float L, int kind)
        {
            var mb = new MB();
            Color32 skin = kind == 2 ? C("3c5a78") : kind == 3 ? C("6a94b8") : kind == 1 ? C("7a8c98") : C("5c7488"), belly = C("e8eef0"),
                dark = Mats.Shade(skin, 0.78f);
            float R = L * (kind == 2 ? 0.115f : kind == 3 ? 0.105f : 0.095f);
            // a lofted body: rings from nose to tail
            float[] kz = { 0.5f, 0.47f, 0.4f, 0.28f, 0.12f, -0.06f, -0.22f, -0.34f, -0.43f, -0.47f };
            float[] kr = kind == 2 ? new[] { 0.62f, 0.82f, 0.95f, 1.0f, 1.0f, 0.86f, 0.6f, 0.36f, 0.2f, 0.14f }
                : kind == 3 ? new[] { 0.1f, 0.2f, 0.62f, 0.9f, 1.0f, 0.86f, 0.58f, 0.34f, 0.18f, 0.12f }
                : new[] { 0.06f, 0.3f, 0.62f, 0.92f, 1.0f, 0.84f, 0.56f, 0.32f, 0.18f, 0.13f };
            const int N = 14;
            int rings = kz.Length;
            for (int side = 0; side < 1; side++)
                for (int i = 0; i + 1 < rings; i++)
                    for (int k = 0; k < N; k++)
                    {
                        Vector3 P(int ri, int kk)
                        {
                            float a = kk * Mathf.PI * 2f / N;
                            float r = kr[ri] * R;
                            return new Vector3(Mathf.Cos(a) * r * (kind == 2 ? 1.12f : 0.86f), Mathf.Sin(a) * r * (kind == 2 ? 0.86f : 1f),
                                kz[ri] * L);
                        }
                        float am = (k + 0.5f) * Mathf.PI * 2f / N;
                        bool low = Mathf.Sin(am) < -0.35f;
                        mb.QuadFace(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), low ? belly : skin, true);
                    }
            void Fin(Color32 c, params Vector3[] p)
            {
                var m = Vector3.zero;
                foreach (var q in p) m += q;
                mb.FlatFan(new List<Vector3>(p) { p[0] }, m / p.Length, c, Mats.Shade(c, 0.9f), Vector3.right);
            }
            float h = L;
            // dorsal, second dorsal, pectorals
            Fin(dark, new Vector3(0, R * 0.9f, 0.10f * h), new Vector3(0, R * 0.95f + h * (kind == 3 ? 0.075f : 0.105f), -0.05f * h),
                new Vector3(0, R * 0.95f + h * 0.06f, -0.055f * h), new Vector3(0, R * 0.78f, -0.07f * h));
            if (kind != 3)
                Fin(dark, new Vector3(0, R * 0.5f, -0.25f * h), new Vector3(0, R * 0.5f + h * 0.03f, -0.31f * h),
                    new Vector3(0, R * 0.3f, -0.32f * h));
            foreach (var s in new[] { -1f, 1f })
            {
                Fin(dark, new Vector3(s * R * 0.7f, -R * 0.4f, 0.2f * h),
                    new Vector3(s * (R * 0.8f + h * (kind == 3 ? 0.1f : 0.17f)), -R * 0.7f - h * 0.045f, 0.06f * h),
                    new Vector3(s * (R * 0.8f + h * 0.1f), -R * 0.6f - h * 0.02f, 0.055f * h),
                    new Vector3(s * R * 0.7f, -R * 0.5f, 0.1f * h));
                float ez = (kind == 2 ? 0.44f : 0.41f) * h, ex = R * (kind == 2 ? 0.98f : 0.52f);
                if (kind != 1) mb.Sphere(new Vector3(s * ex, R * 0.14f, ez), h * 0.0085f + 0.02f, C("14141c"), 6, 8);
                if (kind == 0 || kind == 1) for (int g = 0; g < 4; g++)
                    mb.Box(new Vector3(s * R * 0.76f, -R * 0.02f, (0.27f - g * 0.016f) * h), new Vector3(0.02f, R * 0.7f, 0.012f), dark);
            }
            if (kind == 1)
            {
                mb.RoundBox(new Vector3(0, 0, 0.485f * h), new Vector3(h * 0.27f, R * 0.42f, h * 0.06f), R * 0.12f, skin, 1);
                foreach (var s in new[] { -1f, 1f })
                    mb.Sphere(new Vector3(s * h * 0.137f, 0, 0.49f * h), 0.05f + h * 0.006f, C("14141c"), 6, 8);
            }
            if (kind == 3)
            {
                mb.Sphere(new Vector3(0, -R * 0.2f, 0.52f * h), new Vector3(R * 0.26f, R * 0.18f, h * 0.055f), skin, 6, 10); // beak
                foreach (var s in new[] { -1f, 1f })
                    Fin(dark, new Vector3(0, 0, -0.44f * h), new Vector3(s * h * 0.12f, 0.01f, -0.53f * h),
                        new Vector3(s * h * 0.05f, 0.01f, -0.5f * h), new Vector3(0, 0, -0.485f * h)); // flukes
            }
            else
            {
                Fin(dark, new Vector3(0, R * 0.1f, -0.43f * h), new Vector3(0, h * 0.13f, -0.57f * h),
                    new Vector3(0, h * 0.11f, -0.565f * h), new Vector3(0, 0, -0.475f * h));
                Fin(dark, new Vector3(0, -R * 0.1f, -0.43f * h), new Vector3(0, -h * 0.075f, -0.53f * h),
                    new Vector3(0, -h * 0.06f, -0.53f * h), new Vector3(0, 0, -0.475f * h));
            }
            if (kind == 2)
            {
                // the whale shark's star map, and its letterbox mouth
                var r = new System.Random(5);
                for (int i = 0; i < 130; i++)
                {
                    float z = Mathf.Lerp(-0.4f, 0.44f, (float)r.NextDouble()),
                        a = Mathf.Lerp(0.05f, 0.95f, (float)r.NextDouble()) * Mathf.PI;
                    int j = 0;
                    while (j < rings - 2 && kz[j + 1] > z) j++;
                    float rr = Mathf.Lerp(kr[j], kr[j + 1], Mathf.InverseLerp(kz[j], kz[j + 1], z)) * R;
                    mb.Sphere(new Vector3(Mathf.Cos(a) * rr * 1.13f, Mathf.Sin(a) * rr * 0.87f, z * h),
                        new Vector3(0.05f, 0.05f, 0.05f) * (0.7f + (float)r.NextDouble() * 0.6f) * h / 9f, C("cfe2ee"), 4, 6);
                }
                mb.Box(new Vector3(0, -R * 0.05f, 0.5f * h), new Vector3(R * 1.15f, R * 0.24f, 0.05f), C("16202a"));
            }
            return mb;
        }

        internal static MB Manta(float W)
        {
            var mb = new MB();
            Color32 top = C("2c3a4c"), low = C("e4eaee");
            const int N = 18;
            for (int s = 0; s < 2; s++)
            {
                var a = new List<Vector3>();
                var b = new List<Vector3>();
                var ca = new List<Color32>();
                for (int i = 0; i <= N; i++)
                {
                    float x = Mathf.Lerp(-1f, 1f, i / (float)N), ax = Mathf.Abs(x);
                    float th = 0.085f * W * Mathf.Pow(1f - ax, 1.4f) * (s == 0 ? 1f : -0.7f);
                    a.Add(new Vector3(x * W * 0.5f, th, W * (0.27f - 0.34f * Mathf.Pow(ax, 1.5f))));
                    b.Add(new Vector3(x * W * 0.5f, th * 0.35f, W * (-0.2f - 0.02f * ax + 0.04f * Mathf.Sin(ax * 3f)) + W * 0.08f * ax));
                    ca.Add(s == 0 ? top : low);
                }
                mb.Strip(a, b, ca, ca);
            }
            mb.Sphere(new Vector3(0, 0, W * 0.06f), new Vector3(W * 0.1f, W * 0.07f, W * 0.23f), top, 8, 12);
            mb.Sphere(new Vector3(0, -W * 0.012f, W * 0.06f), new Vector3(W * 0.094f, W * 0.066f, W * 0.22f), low, 8, 12);
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Tube(new[] { new Vector3(s * W * 0.07f, 0, W * 0.25f), new Vector3(s * W * 0.085f, -W * 0.01f, W * 0.33f),
                    new Vector3(s * W * 0.065f, -W * 0.02f, W * 0.37f) }, new[] { W * 0.018f, W * 0.014f, W * 0.006f }, 6, top);
                mb.Sphere(new Vector3(s * W * 0.1f, W * 0.012f, W * 0.23f), W * 0.013f, C("0c0c12"), 6, 8);
                mb.Sphere(new Vector3(s * W * 0.16f, W * 0.05f, W * 0.1f), new Vector3(W * 0.055f, W * 0.012f, W * 0.03f), low, 5, 8);
            }
            mb.Tube(new[] { new Vector3(0, 0, -W * 0.2f), new Vector3(0, 0.02f * W, -W * 0.5f), new Vector3(0, 0, -W * 0.72f) },
                new[] { W * 0.014f, W * 0.008f, W * 0.003f }, 5, top);
            return mb;
        }

        internal static MB Turtle(float L)
        {
            var mb = new MB();
            Color32 shell = C("6a7a3c"), plate = C("8a9a50"), skin = C("7ab08a");
            mb.Sphere(Vector3.zero, new Vector3(L * 0.36f, L * 0.16f, L * 0.45f), shell, 9, 14);
            mb.Sphere(new Vector3(0, -L * 0.03f, 0), new Vector3(L * 0.33f, L * 0.12f, L * 0.42f), C("e8dca8"), 8, 12);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                var p = i == 6 ? new Vector3(0, L * 0.145f, 0) : new Vector3(Mathf.Cos(a) * L * 0.2f, L * 0.115f, Mathf.Sin(a) * L * 0.25f);
                mb.Sphere(p, new Vector3(L * 0.085f, L * 0.03f, L * 0.1f), plate, 5, 8);
            }
            mb.Sphere(new Vector3(0, L * 0.03f, L * 0.55f), new Vector3(L * 0.1f, L * 0.09f, L * 0.13f), skin, 8, 10);
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Sphere(new Vector3(s * L * 0.075f, L * 0.06f, L * 0.61f), L * 0.022f, C("14141c"), 5, 8);
                mb.Push(new Vector3(s * L * 0.3f, 0, L * 0.26f), Quaternion.Euler(0, s * 32f, 0));
                mb.Sphere(new Vector3(s * L * 0.24f, 0, 0), new Vector3(L * 0.3f, L * 0.025f, L * 0.1f), skin, 5, 10);
                mb.Pop();
                mb.Push(new Vector3(s * L * 0.24f, 0, -L * 0.36f), Quaternion.Euler(0, s * -40f, 0));
                mb.Sphere(new Vector3(s * L * 0.1f, 0, 0), new Vector3(L * 0.15f, L * 0.02f, L * 0.08f), skin, 5, 8);
                mb.Pop();
            }
            return mb;
        }

        internal static MB Jellyfish(Color32 bell, Color32 frill, System.Random r)
        {
            var mb = new MB();
            var gb = Mats.Glow(bell);
            var gf = Mats.Glow(frill);
            mb.Lathe(new List<Vector2> { new Vector2(0.94f, 0f), new Vector2(1f, 0.12f), new Vector2(0.93f, 0.36f),
                new Vector2(0.72f, 0.6f), new Vector2(0.4f, 0.76f), new Vector2(0.001f, 0.82f) }, 16, gb);
            mb.Lathe(new List<Vector2> { new Vector2(0.001f, 0.34f), new Vector2(0.5f, 0.24f), new Vector2(0.94f, 0f) }, 16, gf);
            for (int i = 0; i < 4; i++)
                mb.Sphere(new Vector3(Mathf.Cos(i * 1.57f) * 0.34f, 0.72f, Mathf.Sin(i * 1.57f) * 0.34f), new Vector3(0.2f, 0.05f, 0.2f),
                    gf, 5, 8);
            for (int i = 0; i < 9; i++)
            {
                bool arm = i < 4;
                float a = i * 2.399f, rr = arm ? 0.2f : 0.78f, len = arm ? 1.5f : 2.3f;
                var p = new List<Vector3>();
                var w = new List<float>();
                float ph = (float)r.NextDouble() * 6f;
                for (int k = 0; k <= 7; k++)
                {
                    float u = k / 7f;
                    p.Add(new Vector3(Mathf.Cos(a) * rr + Mathf.Sin(u * 6f + ph) * 0.12f * u, 0.1f - u * len,
                        Mathf.Sin(a) * rr + Mathf.Cos(u * 5f + ph) * 0.12f * u));
                    w.Add(Mathf.Lerp(arm ? 0.1f : 0.03f, 0.01f, u));
                }
                mb.Tube(p, w, 4, arm ? gf : gb);
            }
            return mb;
        }

        Transform AddSwim(string name, MB mb, float len, float amp, float freq, float speed, Vector3 c, float rx, float rz, float yAmp,
            float metresPerSec, float ph, bool eight, float flap = 0f, float bank = 14f)
        {
            var go = Obj(name, mb, c);
            Undulate(go, len, amp, freq, speed, flap);
            swim.Add(new Swimmer { tf = go.transform, c = c, rx = rx, rz = rz, yAmp = yAmp,
                w = metresPerSec / Mathf.Max(0.5f, (rx + rz) * 0.5f), ph = ph, eight = eight, bank = bank });
            return go.transform;
        }

        // ------------------------------------------------------------------ what the park asks for
        public void BigBlue(Vector3 c)
        {
            if (!live) return;
            AddSwim("WhaleShark", Shark(9.5f, 2), 9.5f, 0.75f, 0.35f, 1.5f, c + new Vector3(0, 6.6f, 0.4f), 11.2f, 3.4f, 0.9f, 1.5f, 0.4f,
                false, 0, 10f);
            AddSwim("Manta", Manta(4.4f), 4.4f, 0.05f, 0.5f, 2.6f, c + new Vector3(1f, 8.2f, 0.6f), 9.5f, 3.6f, 0.9f, 1.7f, 2.6f, true,
                0.028f, 26f);
            AddSwim("Manta2", Manta(3.4f), 3.4f, 0.05f, 0.5f, 3.0f, c + new Vector3(-2f, 4.6f, 1.4f), 10.5f, 3.2f, 0.7f, 1.6f, 5.1f, true,
                0.036f, 26f);
            AddSwim("Hammerhead", Shark(4.2f, 1), 4.2f, 0.36f, 0.8f, 3.0f, c + new Vector3(2f, 5.4f, 0.8f), 12.5f, 4.2f, 1.2f, 1.9f, 1.7f,
                false);
            AddSwim("Reefshark", Shark(3.2f, 0), 3.2f, 0.28f, 1.0f, 3.6f, c + new Vector3(-3f, 3.6f, 2.2f), 11.5f, 2.9f, 0.6f, 2.0f, 4.0f,
                false);
            AddSwim("Turtle", Turtle(1.7f), 1.7f, 0.02f, 1f, 2.2f, c + new Vector3(5f, 7.2f, 3.2f), 7f, 2.1f, 1.3f, 0.9f, 0.9f, true, 0.16f,
                18f);
            AddSwim("Turtle2", Turtle(1.35f), 1.35f, 0.02f, 1f, 2.5f, c + new Vector3(-8f, 5.8f, 3.4f), 6f, 1.9f, 1.4f, 0.9f, 3.9f, true,
                0.2f, 18f);
            Sardines(c + new Vector3(8.5f, 6.4f, 0.6f), 2.6f, 230, 0.34f);
            Sardines(c + new Vector3(-10.5f, 7.0f, 1.0f), 1.9f, 150, 0.3f);
        }

        /// <summary>A bait ball: one mesh of little silver fish on a torus, turning.</summary>
        void Sardines(Vector3 c, float R, int n, float len)
        {
            var mb = new MB();
            var r = new System.Random(n);
            Color32 back = C("4a7a9a"), side = C("dcecf4");
            for (int i = 0; i < n; i++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2f, b = (float)r.NextDouble() * Mathf.PI * 2f,
                    q = Mathf.Sqrt((float)r.NextDouble());
                var p = new Vector3(Mathf.Cos(a) * (R + Mathf.Cos(b) * q * R * 0.45f), Mathf.Sin(b) * q * R * 0.75f,
                    Mathf.Sin(a) * (R + Mathf.Cos(b) * q * R * 0.45f));
                var dir = new Vector3(-Mathf.Sin(a), ((float)r.NextDouble() - 0.5f) * 0.3f, Mathf.Cos(a));
                mb.Push(p, Quaternion.LookRotation(dir));
                float l = len * (0.8f + (float)r.NextDouble() * 0.4f), h = l * 0.16f, w = l * 0.07f;
                Vector3 nose = new Vector3(0, 0, l * 0.5f), tail = new Vector3(0, 0, -l * 0.38f), up = new Vector3(0, h, 0.08f * l),
                    dn = new Vector3(0, -h, 0.08f * l), rt = new Vector3(w, 0, 0.08f * l), lf = new Vector3(-w, 0, 0.08f * l);
                mb.QuadFace(nose, up, tail, rt, back, true);
                mb.QuadFace(nose, up, tail, lf, back, true);
                mb.QuadFace(nose, dn, tail, rt, side, true);
                mb.QuadFace(nose, dn, tail, lf, side, true);
                mb.QuadFace(tail, new Vector3(0, h * 0.9f, -l * 0.56f), new Vector3(0, 0, -l * 0.48f),
                    new Vector3(0, -h * 0.9f, -l * 0.56f), back, true);
                mb.Pop();
            }
            var go = Obj("Sardines", mb, c, null, false);
            spin.Add(new Spinner { tf = go.transform, axis = Vector3.down, spd = 26f });
        }

        /// <summary>Big sharks patrolling a tunnel tank (its long side runs along z).</summary>
        public void TankSharks(Vector3 c, int seed)
        {
            if (!live) return;
            AddSwim("SharkA" + seed, Shark(3.6f, seed == 1 ? 0 : 1), 3.6f, 0.32f, 0.9f, 3.2f, c + new Vector3(0, 3.6f, 0), 1.7f, 8.6f, 1.0f,
                1.8f, seed * 1.3f, false);
            AddSwim("SharkB" + seed, Shark(2.8f, 0), 2.8f, 0.25f, 1.1f, 3.8f, c + new Vector3(0, 2.4f, 0), 1.9f, 9.2f, 0.7f, -1.9f,
                seed * 2.1f + 1f, false);
        }

        public void TunnelSharks(Vector3 c, float half)
        {
            if (!live) return;
            AddSwim("Overhead1", Shark(2.4f, 0), 2.4f, 0.2f, 1.2f, 3.6f, c + new Vector3(0, 0.1f, 0), 1.0f, half, 0.12f, 1.8f, 0.2f, false,
                0, 6f);
            AddSwim("Overhead2", Shark(2.2f, 1), 2.2f, 0.18f, 1.2f, 3.4f, c + new Vector3(0, 0.05f, 0), 1.1f, half * 0.95f, 0.1f, 1.7f,
                2.4f, false, 0, 6f);
            AddSwim("Overhead3", Manta(1.7f), 1.7f, 0.02f, 1f, 3.4f, c + new Vector3(0, -0.1f, 0), 0.8f, half * 0.85f, 0.1f, 1.4f, 4.3f,
                false, 0.09f, 10f);
        }

        /// <summary>A lit glass column from floor to ceiling, jellyfish pulsing up it.</summary>
        public void JellyColumn(Vector3 at, float r, float h, Material glass, System.Random rng)
        {
            var g = new MB();
            g.Cylinder(at + Vector3.up * 0.5f, h - 0.5f, r, r, 28, C("a8e0ff"), false);
            Mats.MakeObj("JellyGlass", g.ToMesh("jellyglass"), glass, root, false);
            var b = new MB();
            b.Cylinder(at, 0.5f, r + 0.22f, r + 0.12f, 28, C("0e3a58"));
            b.Cylinder(at + Vector3.up * 0.5f, 0.06f, r + 0.02f, r + 0.02f, 28, G("50c8ff"));
            b.Torus(at + Vector3.up * 0.52f, r + 0.06f, 0.05f, 28, 6, C("40c8e0"));
            b.Cylinder(at + Vector3.up * (h - 0.35f), 0.35f, r + 0.12f, r + 0.22f, 28, C("0e3a58"));
            b.Cylinder(at + Vector3.up * 0.56f, h - 0.95f, r * 0.12f, r * 0.12f, 8, G("1c70a8"));
            var go = Mats.MakeObj("JellyBase", b.ToMesh("jellybase"), Mats.Vertex, root);
            var bc = go.AddComponent<CapsuleCollider>();
            bc.center = at + Vector3.up * h * 0.5f;
            bc.radius = r + 0.12f;
            bc.height = h + 2f;
            if (!live) return;
            (string a, string f)[] cols = { ("ff9ae0", "ffd8f4"), ("8ab4ff", "d0e4ff"), ("ffb878", "ffe8c0"), ("a890ff", "e8d8ff"),
                ("7af0e0", "d8fff8") };
            int n = 7, kind = Mathf.Abs(Mathf.RoundToInt(at.x * 3f + at.z * 7f)) % cols.Length;
            var meshes = new Mesh[2];
            for (int k = 0; k < 2; k++)
                meshes[k] = Jellyfish(C(cols[(kind + k) % cols.Length].a), C(cols[(kind + k) % cols.Length].f), rng).ToMesh("jelly");
            for (int i = 0; i < n; i++)
            {
                var j = Mats.MakeObj("Jelly", meshes[i % 2], Mats.Vertex, root, false);
                float s = r * (0.2f + (float)rng.NextDouble() * 0.16f);
                jellies.Add(new Jelly { tf = j.transform, c = at + Vector3.up * 1.6f, r = r * 0.42f, h = h - 3.0f,
                    spd = 0.28f + (float)rng.NextDouble() * 0.2f, ph = (i + (float)rng.NextDouble() * 0.6f) / n, size = s });
            }
        }

        /// <summary>Giant kelp from the bed to the surface (fronds with bladders), swaying.</summary>
        public void Kelp(Vector3 c, float r, float y0, float h, System.Random rng)
        {
            int n = live ? 15 : 0;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.399f, rr = r * Mathf.Sqrt((i + 0.6f) / n) * 0.92f,
                    top = (h - y0) * (0.72f + 0.26f * (float)rng.NextDouble());
                var mb = new MB();
                var p = new List<Vector3>();
                var w = new List<float>();
                float ph = (float)rng.NextDouble() * 6f;
                for (int k = 0; k <= 16; k++)
                {
                    float u = k / 16f;
                    p.Add(new Vector3(Mathf.Sin(u * 5f + ph) * 0.3f * u, u * top,
                        Mathf.Cos(u * 4f + ph) * 0.3f * u - 0.3f * u * Mathf.Cos(ph)));
                    w.Add(Mathf.Lerp(0.07f, 0.03f, u));
                }
                mb.Tube(p, w, 6, C("6a7a2c"));
                for (int k = 0; k < (int)(top * 2.6f); k++)
                {
                    float u = 0.08f + 0.9f * k / (top * 2.6f);
                    int j = Mathf.Min((int)(u * 16f), 15);
                    var at = Vector3.Lerp(p[j], p[j + 1], u * 16f - j);
                    float ya = k * 137f + ph * 57f;
                    var d = Quaternion.Euler(0, ya, 0) * Vector3.forward;
                    var s = new Vector3(d.z, 0, -d.x);
                    Color32 leaf = k % 3 == 0 ? C("a8a83c") : k % 3 == 1 ? C("7c9434") : C("8ca040");
                    float L = 0.75f + (float)rng.NextDouble() * 0.5f;
                    mb.QuadFace(at, at + d * L * 0.4f + s * 0.12f + Vector3.up * 0.2f, at + d * L + Vector3.up * 0.12f,
                        at + d * L * 0.45f - s * 0.12f + Vector3.up * 0.06f, leaf, true);
                    mb.Sphere(at + d * 0.08f, new Vector3(0.05f, 0.08f, 0.05f), C("c0b050"), 4, 6);
                }
                var go = Obj("Kelp", mb, c + new Vector3(Mathf.Cos(a) * rr, y0, Mathf.Sin(a) * rr));
                kelp.Add((go.transform, ph, 1.6f + (float)rng.NextDouble() * 1.4f));
            }
        }

        // ------------------------------------------------------------------ the dolphin show and its audience
        public void Arena(Vector3 surface, float rx, float rz, float standZ, float rowDepth, float rowRise, System.Random rng)
        {
            arenaC = surface;
            arenaX = rx;
            var mesh = Shark(2.7f, 3).ToMesh("dolphin");
            for (int i = 0; i < 3; i++)
            {
                var go = Mats.MakeObj("Dolphin", mesh, Mats.Vertex, root);
                Undulate(go, 2.7f, 0.02f, 1f, 5f);
                dolphins.Add(new Dolphin { tf = go.transform, ph = i * 0.17f, z = (i - 1) * rz * 0.75f });
            }
            // three blocks of spectators that jump up when a dolphin leaps
            Color32[] shirt = { C("e0563a"), C("ffd23f"), C("2f94bc"), C("58b878"), C("f07a9a"), C("f2f6f8"), C("8a6ad0") },
                skin = { C("f2c8a0"), C("c89068"), C("8a5a3c"), C("ffdcc0") },
                hair = { C("3a2a20"), C("8a5a2a"), C("e8c060"), C("20202a"), C("b8b8b8") };
            for (int b = 0; b < 3; b++)
            {
                var mb = new MB();
                for (int k = 0; k < 7; k++)
                    for (float x = 32.4f; x < 53.8f; x += 0.64f)
                    {
                        if (rng.NextDouble() < 0.42 || rng.Next(3) != b) continue;
                        if (Mathf.Abs(x - 35.2f) < 1.2f || Mathf.Abs(x - 50.8f) < 1.2f || k < 4 && x > 40.8f && x < 45.2f) continue;
                        float y = (k + 1) * rowRise + 0.24f, z = standZ + k * rowDepth + 0.66f, s = 0.82f + (float)rng.NextDouble() * 0.3f;
                        var sh = shirt[rng.Next(shirt.Length)];
                        var sk = skin[rng.Next(skin.Length)];
                        mb.Capsule(new Vector3(x, y + 0.3f * s, z + 0.08f), 0.62f * s, 0.17f * s, sh, 7);
                        mb.Sphere(new Vector3(x, y + 0.76f * s, z + 0.05f), new Vector3(0.13f, 0.155f, 0.14f) * s, sk, 6, 8);
                        mb.Sphere(new Vector3(x, y + 0.83f * s, z + 0.09f), new Vector3(0.14f, 0.12f, 0.14f) * s,
                            hair[rng.Next(hair.Length)], 5, 7);
                        foreach (var sd in new[] { -1f, 1f })
                        {
                            mb.Cylinder(new Vector3(x + sd * 0.09f, y - 0.4f, z - 0.3f), 0.42f, 0.06f, 0.07f, 5, C("3a4a6a"));
                            mb.Box(new Vector3(x + sd * 0.09f, y + 0.03f, z - 0.14f), new Vector3(0.13f, 0.12f, 0.4f), C("3a4a6a"));
                            if (rng.NextDouble() < 0.3)
                                mb.Tube(new[] { new Vector3(x + sd * 0.17f * s, y + 0.5f * s, z),
                                    new Vector3(x + sd * 0.3f * s, y + 0.95f * s, z - 0.05f) }, new[] { 0.05f, 0.04f }, 5, sk);
                        }
                    }
                crowd.Add(Obj("Crowd" + b, mb, Vector3.zero, null, false).transform);
            }
        }

        public void Fountain(Vector3 at, float r)
        {
            var mb = new MB();
            Color32 w = G("c8f4ff");
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var p = new List<Vector3>();
                var q = new List<float>();
                for (int k = 0; k <= 8; k++)
                {
                    float u = k / 8f;
                    p.Add(d * (r - u * r * 0.62f) + Vector3.up * (u * (1f - u) * 4f * 1.7f));
                    q.Add(Mathf.Lerp(0.03f, 0.06f, u));
                }
                mb.Tube(p, q, 5, w);
            }
            jets.Add(Obj("Jets", mb, at, null, false).transform);
        }

        public void Flag(Vector3 at, Color32 c)
        {
            var p = new MB();
            p.Cylinder(Vector3.zero, 6.4f, 0.06f, 0.045f, 8, C("d4dce2"));
            p.Sphere(new Vector3(0, 6.45f, 0), 0.1f, C("ffd23f"), 6, 8);
            Obj("FlagPole", p, at);
            var f = new MB();
            var a = new List<Vector3>();
            var b = new List<Vector3>();
            var ca = new List<Color32>();
            var cb = new List<Color32>();
            for (int i = 0; i <= 8; i++)
            {
                float u = i / 8f;
                a.Add(new Vector3(0, -0.12f * u * u, -u * 1.9f));
                b.Add(new Vector3(0, -1.15f - 0.2f * u * u, -u * 1.9f));
                ca.Add(c);
                cb.Add(Mats.Shade(c, 0.86f));
            }
            f.Strip(a, b, ca, cb);
            var go = Obj("Flag", f, at + new Vector3(0, 6.3f, 0));
            go.transform.localRotation = Quaternion.Euler(0, 70, 0);
            var mpb = new MaterialPropertyBlock();
            mpb.SetFloat(Mats._SwimAmp, 0.22f);
            mpb.SetFloat(Mats._SwimFreq, 3.2f);
            mpb.SetFloat(Mats._SwimSpeed, 5f);
            mpb.SetFloat(Mats._SwimPhase, at.x);
            mpb.SetFloat(Mats._SwimHead, 0f);
            mpb.SetFloat(Mats._SwimTail, -1.9f);
            go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        }

        // ------------------------------------------------------------------ rides
        public void Carousel(Vector3 at)
        {
            Color32 white = C("f6f2ea"), red = C("e0563a"), gold = C("ffd23f"), teal = C("2f94bc");
            var b = new MB();
            b.Cylinder(Vector3.zero, 0.36f, 5.4f, 5.3f, 40, teal);
            b.Cylinder(new Vector3(0, 0.36f, 0), 0.05f, 5.35f, 5.35f, 40, gold);
            var bo = Obj("CarouselBase", b, at);
            // (nobody rides without a ticket)
            var bc = bo.AddComponent<CapsuleCollider>();
            bc.radius = 5.4f;
            bc.height = 11f;
            bc.center = Vector3.zero;
            var m = new MB();
            m.Cylinder(new Vector3(0, 0.4f, 0), 0.06f, 5.1f, 5.1f, 40, C("c89868"));
            m.Cylinder(new Vector3(0, 0.4f, 0), 4.3f, 1.05f, 0.95f, 16, white);
            for (int i = 0; i < 16; i++)
            {
                float a0 = i * 22.5f * Mathf.Deg2Rad, a1 = (i + 1) * 22.5f * Mathf.Deg2Rad;
                Vector3 D(float a, float r, float y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                var c = i % 2 == 0 ? red : white;
                m.QuadFace(D(a0, 0.05f, 6.7f), D(a1, 0.05f, 6.7f), D(a1, 5.6f, 4.5f), D(a0, 5.6f, 4.5f), c, true);
                m.QuadFace(D(a0, 5.6f, 4.5f), D(a1, 5.6f, 4.5f), D(a1, 5.6f, 3.95f), D(a0, 5.6f, 3.95f), i % 2 == 0 ? gold : teal, true);
                m.Sphere(D(a0, 5.65f, 3.95f), 0.1f, G("fff2b0"), 6, 8);
                m.Box(D((a0 + a1) * 0.5f, 1.02f, 2.4f), new Vector3(0.3f, 2.2f, 0.3f), i % 2 == 0 ? teal : gold);
            }
            m.Sphere(new Vector3(0, 6.95f, 0), 0.35f, gold, 8, 12);
            var top = Obj("Carousel", m, at);
            spin.Add(new Spinner { tf = top.transform, axis = Vector3.up, spd = 22f });
            Color32[] cs = { C("ff9ab8"), C("7ad0e4"), C("ffd23f"), C("a8e08a"), C("c8a0f0"), C("ffb070") };
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad, r = i % 2 == 0 ? 4.3f : 2.9f;
                var h = new MB();
                var c = cs[i % cs.Length];
                // a seahorse: a curled tube with a snout and a saddle, on a pole
                var p = new List<Vector3>();
                var w = new List<float>();
                for (int k = 0; k <= 14; k++)
                {
                    float u = k / 14f;
                    p.Add(new Vector3(0, 1.0f - 1.15f * u + 0.18f * Mathf.Max(0, u - 0.7f) * 3f,
                        0.32f * Mathf.Sin(u * 5.2f) + (u > 0.7f ? 0.5f * (u - 0.7f) : 0f)));
                    w.Add(u < 0.2f ? 0.2f : Mathf.Lerp(0.3f, 0.05f, (u - 0.2f) / 0.8f));
                }
                h.Tube(p, w, 9, c);
                h.Sphere(new Vector3(0, 1.14f, 0.06f), new Vector3(0.2f, 0.22f, 0.24f), c, 7, 10);
                h.Tube(new[] { new Vector3(0, 1.1f, 0.22f), new Vector3(0, 1.02f, 0.56f) }, new[] { 0.09f, 0.07f }, 7, c);
                foreach (var s in new[] { -1f, 1f }) h.Sphere(new Vector3(s * 0.17f, 1.19f, 0.15f), 0.05f, C("1a1a22"), 5, 8);
                h.Box(new Vector3(0, 0.62f, -0.12f), new Vector3(0.44f, 0.1f, 0.42f), red);
                h.Cylinder(new Vector3(0, -1.0f, -0.1f), 4.0f, 0.035f, 0.035f, 6, gold);
                var go = Mats.MakeObj("Seahorse", h.ToMesh("seahorse"), Mats.Vertex, top.transform);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 1.5f, Mathf.Sin(a) * r);
                go.transform.localRotation = Quaternion.Euler(0, -i * 30f, 0);
                horses.Add((go.transform, i * 0.9f));
            }
        }

        public void Wheel(Vector3 at, float R)
        {
            wheelR = R;
            wheelC = at + Vector3.up * (R + 2.4f);
            Color32 white = C("f2f6f8"), teal = C("2f94bc"), gold = C("ffd23f");
            var s = new MB();
            foreach (var sz in new[] { -1f, 1f })
            {
                foreach (var sx in new[] { -1f, 1f })
                    HouseArt.Beam(s, at + new Vector3(sx * R * 0.5f, 0, sz * 1.9f), wheelC + new Vector3(0, 0, sz * 1.35f), 0.32f, 0.32f,
                        white);
                HouseArt.Beam(s, at + new Vector3(-R * 0.27f, R * 0.55f + 0.7f, sz * 1.64f),
                    at + new Vector3(R * 0.27f, R * 0.55f + 0.7f, sz * 1.64f), 0.2f, 0.2f, white);
            }
            s.Box(at + new Vector3(0, 0.2f, 0), new Vector3(R * 1.25f, 0.4f, 5f), teal);
            s.Box(at + new Vector3(0, 0.42f, 0), new Vector3(R * 1.27f, 0.06f, 5.1f), gold);
            var so = Obj("WheelStand", s, Vector3.zero);
            var bc = so.AddComponent<BoxCollider>();
            bc.center = at + new Vector3(0, 1.5f, 0);
            bc.size = new Vector3(R * 1.25f, 3f, 5f);
            var w = new MB();
            const int N = 12;
            w.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
            foreach (var y in new[] { -1.05f, 1.05f })
            {
                w.Torus(new Vector3(0, y, 0), R, 0.14f, 48, 7, white);
                w.Torus(new Vector3(0, y, 0), R * 0.55f, 0.08f, 36, 6, teal);
            }
            w.Cylinder(new Vector3(0, -1.5f, 0), 3.0f, 0.5f, 0.5f, 16, gold);
            w.Pop();
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                foreach (var z in new[] { -1.05f, 1.05f })
                    w.Tube(new[] { new Vector3(0, 0, z), d * R + new Vector3(0, 0, z) }, new[] { 0.09f, 0.06f }, 6, white);
                w.Tube(new[] { d * R + new Vector3(0, 0, -1.05f), d * R + new Vector3(0, 0, 1.05f) }, new[] { 0.07f, 0.07f }, 6, gold);
                w.Sphere(d * (R + 0.02f) + new Vector3(0, 0, 1.2f), 0.13f, G("fff2b0"), 6, 8);
            }
            // a starfish in the middle
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 0.4f + 0.3f;
                w.Sphere(new Vector3(Mathf.Cos(a) * 1.0f, Mathf.Sin(a) * 1.0f, 1.55f), new Vector3(0.5f, 0.5f, 0.25f), C("ff8a5a"), 6, 10);
                w.Sphere(new Vector3(Mathf.Cos(a) * 1.75f, Mathf.Sin(a) * 1.75f, 1.5f), new Vector3(0.3f, 0.3f, 0.18f), C("ff8a5a"), 6, 10);
            }
            w.Sphere(new Vector3(0, 0, 1.6f), new Vector3(0.9f, 0.9f, 0.3f), C("ffa070"), 8, 12);
            foreach (var sx in new[] { -0.28f, 0.28f }) w.Sphere(new Vector3(sx, 0.18f, 1.88f), 0.13f, C("1a1a22"), 6, 8);
            wheelTf = Obj("Wheel", w, wheelC).transform;
            Color32[] cs = { C("e0563a"), C("ffd23f"), C("2f94bc"), C("58b878"), C("f07a9a"), C("8a6ad0") };
            for (int i = 0; i < N; i++)
            {
                // a gondola is a fish bowl with a brass rim
                var g = new MB();
                var c = cs[i % cs.Length];
                g.Lathe(new List<Vector2> { new Vector2(0.001f, -1.75f), new Vector2(0.6f, -1.68f), new Vector2(0.86f, -1.3f),
                    new Vector2(0.84f, -1.0f) }, 16, c);
                g.Torus(new Vector3(0, -1.0f, 0), 0.85f, 0.06f, 20, 6, gold);
                g.Cone(new Vector3(0, -0.28f, 0), 0.38f, 1.0f, 12, white);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI / 2f + 0.78f;
                    g.Cylinder(new Vector3(Mathf.Cos(a) * 0.76f, -1.0f, Mathf.Sin(a) * 0.76f), 0.74f, 0.03f, 0.03f, 5, white);
                }
                g.Cylinder(new Vector3(0, -0.02f, 0), 0.12f, 0.05f, 0.05f, 6, gold);
                float ga = i * Mathf.PI * 2f / N; // (in place from the start: the wheel only turns while someone is near)
                gondolas.Add((Obj("Gondola", g, wheelC + new Vector3(Mathf.Cos(ga), Mathf.Sin(ga), 0) * R).transform, ga));
            }
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            if (root == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            t += dt;
            UpdateLifts(dt);
            lodT -= dt;
            if (lodT <= 0)
            {
                lodT = 0.5f;
                var cam = PlayerController.Cam != null ? PlayerController.Cam : Camera.main;
                near = cam == null
                    || (cam.transform.position - root.TransformPoint(new Vector3(0, 0, 0))).sqrMagnitude < (live ? 260f * 260f
                        : 170f * 170f);
            }
            if (!near) return;
            foreach (var s in swim)
            {
                float u = s.ph + t * s.w;
                Vector3 P(float v) =>
                    new Vector3(Mathf.Sin(v) * s.rx, Mathf.Sin(v * 0.73f + s.ph) * s.yAmp, s.eight ? Mathf.Sin(v * 2f) * s.rz * 0.8f
                        : Mathf.Cos(v) * s.rz);
                float e = 0.03f * Mathf.Sign(s.w);
                var p = P(u);
                var d = P(u + e) - p;
                var d2 = P(u + e * 3f) - P(u + e * 2f);
                if (d.sqrMagnitude < 1e-8f) continue;
                float turn = Vector3.SignedAngle(new Vector3(d.x, 0, d.z), new Vector3(d2.x, 0, d2.z), Vector3.up);
                s.tf.localPosition = s.c + p;
                s.tf.localRotation = Quaternion.Slerp(s.tf.localRotation,
                    Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, Mathf.Clamp(-turn * 6f, -s.bank, s.bank)),
                    1f - Mathf.Exp(-4f * dt));
            }
            foreach (var j in jellies)
            {
                float k = Mathf.Repeat(j.ph + t * j.spd / j.h, 1f), pul = Mathf.Sin(t * 2.6f + j.ph * 40f), y = k * j.h + 0.12f * pul;
                float ed = Mathf.Clamp01(Mathf.Min(k, 1f - k) * 12f), a = t * 0.12f + j.ph * 17f;
                j.tf.localPosition = j.c + new Vector3(Mathf.Cos(a) * j.r * (0.7f + 0.5f * Mathf.Sin(j.ph * 31f)), y, Mathf.Sin(a) * j.r);
                j.tf.localScale = new Vector3(1f - 0.13f * pul, 1f + 0.16f * pul, 1f - 0.13f * pul) * (j.size * Mathf.Max(0.02f, ed));
                j.tf.localRotation = Quaternion.Euler(Mathf.Sin(a * 3f) * 12f, a * 40f, Mathf.Cos(a * 2f) * 12f);
            }
            foreach (var s in spin) s.tf.Rotate(s.axis, s.spd * dt, Space.Self);
            foreach (var k in kelp)
                k.tf.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f + k.ph) * k.amp, 0, Mathf.Sin(t * 0.53f + k.ph * 1.7f) * k.amp);
            foreach (var h in horses)
            {
                var p = h.tf.localPosition;
                p.y = 1.75f + Mathf.Sin(t * 1.7f + h.ph) * 0.38f;
                h.tf.localPosition = p;
            }
            foreach (var j in jets) j.localScale = new Vector3(1f, 0.82f + 0.18f * Mathf.Sin(t * 1.3f) + 0.03f * Mathf.Sin(t * 17f), 1f);
            if (wheelTf != null)
            {
                wheelA += dt * 0.16f;
                wheelTf.localRotation = Quaternion.Euler(0, 0, wheelA * Mathf.Rad2Deg);
                foreach (var g in gondolas)
                {
                    float a = g.ang + wheelA;
                    g.tf.localPosition = wheelC + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * wheelR;
                    g.tf.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.1f + g.ang * 3f) * 4f);
                }
            }
            UpdateDolphins(dt);
            UpdateMood(dt);
        }

        /// <summary>Two leaps every ten seconds, the rest of the time they cruise under the surface.</summary>
        void UpdateDolphins(float dt)
        {
            const float Cyc = 10f, Air = 1.75f;
            for (int i = 0; i < dolphins.Count; i++)
            {
                // k = seconds into this length
                var d = dolphins[i];
                float c = Mathf.Repeat(t / Cyc - d.ph, 1f) * 2f;
                float dir = c < 1f ? 1f : -1f, k = Mathf.Repeat(c, 1f) * Cyc * 0.5f;
                float half = Cyc * 0.5f, x, y, vx, vy;
                bool air = false;
                const float H = 3.6f;
                float a0 = (half - Air) * 0.5f;
                float span = arenaX * 0.78f;
                if (k > a0 && k < a0 + Air)
                {
                    float u = (k - a0) / Air;
                    air = true;
                    x = Mathf.Lerp(-span * 0.5f, span * 0.5f, u);
                    y = -0.5f + (H + 0.5f) * 4f * u * (1f - u);
                    vx = span / Air;
                    vy = (H + 0.5f) * 4f * (1f - 2f * u) / Air;
                }
                else
                {
                    bool before = k <= a0;
                    float u = before ? k / a0 : (k - a0 - Air) / a0;
                    float e = before ? u * u : 1f - (1f - u) * (1f - u);
                    x = before ? Mathf.Lerp(-arenaX, -span * 0.5f, e) : Mathf.Lerp(span * 0.5f, arenaX, e);
                    float dip = before ? 1f - u : u;
                    y = -0.5f - 2.4f * Mathf.Sin(Mathf.Min(1f, dip * 1.4f) * Mathf.PI * 0.5f);
                    vx = 5f;
                    vy = before ? 9f * u * u : -9f * (1f - u) * (1f - u);
                }
                d.tf.localPosition = arenaC + new Vector3(x * dir, y, d.z);
                d.tf.localRotation = Quaternion.Slerp(d.tf.localRotation, Quaternion.LookRotation(new Vector3(vx * dir, vy, 0.001f)),
                    1f - Mathf.Exp(-14f * dt));
                if (air != d.air)
                {
                    d.air = air;
                    if (air) cheer = t;
                    var cam = PlayerController.Cam;
                    var at = root.TransformPoint(arenaC + new Vector3(x * dir, 0.05f, d.z));
                    if (live && cam != null && (cam.transform.position - at).sqrMagnitude < 70f * 70f)
                    {
                        Fx.Scale = 3.2f;
                        Fx.Splash(at, Vector3.up * 2f, air ? 14 : 26);
                        Fx.Scale = 1f;
                        Sfx.At(SfxId.Splash, at, 0.8f);
                    }
                }
            }
            for (int i = 0; i < crowd.Count; i++)
            {
                float s = t - cheer - i * 0.16f;
                crowd[i].localPosition = new Vector3(0, s > 0 && s < 2.4f ? Mathf.Abs(Mathf.Sin(s * 6.5f)) * 0.26f * (1f - s / 2.4f)
                    : 0.012f * Mathf.Sin(t * 2f + i), 0);
            }
        }

        // ------------------------------------------------------------------ mood: the halls are dark, the tanks glow
        float mood = 1f;
        void UpdateMood(float dt)
        {
            if (!live || PlayerController.Cam == null) return;
            var p = root.InverseTransformPoint(PlayerController.Cam.transform.position);
            float want = 1f;
            if (p.y < 17.5f && p.z < 1f && p.z > -39f && Mathf.Abs(p.x) < 26f) want = Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(1f, -9f, p.z));
            else if (p.y < 12f && p.z < 1f && p.z > -39f && p.x < -28f && p.x > -56f)
                want = Mathf.Lerp(1f, 0.38f, Mathf.InverseLerp(1f, -7f, p.z));
            mood = Mathf.MoveTowards(mood, want, dt * 0.7f);
            Boot.SetDim(mood);
        }

        // ------------------------------------------------------------------ the lift
        const float LiftSpeed = 2.7f;
        public static string LiftPrompt(int id)
        {
            var w = World.I;
            int i = id >> 2, k = id & 3;
            bool up = w != null && (w.liftMask & (1 << i)) != 0;
            if (I != null && I.liftY != null && i < I.liftY.Length && I.Moving(i)) return "The lift is on its way";
            return k == 2 ? up ? "Ride down" : "Ride up to the gallery" : (k == 1) == up ? "The lift is here: step in" : "Call the lift";
        }

        public static byte LiftWant(int id)
        {
            var w = World.I;
            int i = id >> 2, k = id & 3;
            bool up = w != null && (w.liftMask & (1 << i)) != 0;
            return (byte)(k == 0 ? 0 : k == 1 ? 1 : up ? 0 : 1);
        }

        bool Moving(int i) => Mathf.Abs(liftY[i] - (liftUp[i] ? info.lifts[i].rise : 0f)) > 0.01f;

        void UpdateLifts(float dt)
        {
            if (!live || info.lifts.Count == 0 || World.I == null) return;
            if (liftY == null)
            {
                liftY = new float[info.lifts.Count];
                liftUp = new bool[info.lifts.Count];
                for (int i = 0; i < liftY.Length; i++)
                {
                    liftUp[i] = (World.I.liftMask & (1 << i)) != 0;
                    liftY[i] = liftUp[i] ? info.lifts[i].rise : 0f;
                    info.lifts[i].car.localPosition = info.lifts[i].pos + Vector3.up * (0.06f + liftY[i]);
                }
            }
            for (int i = 0; i < liftY.Length; i++)
            {
                var L = info.lifts[i];
                bool want = (World.I.liftMask & (1 << i)) != 0;
                if (want != liftUp[i]) { liftUp[i] = want; Sfx.At(SfxId.Ding, L.car.position, 0.7f); }
                float goal = want ? L.rise : 0f, left = Mathf.Abs(goal - liftY[i]);
                bool move = left > 0.0005f;
                if (move)
                {
                    float y = Mathf.MoveTowards(liftY[i], goal, Mathf.Min(LiftSpeed, 0.35f + left * 2f) * dt), dy = y - liftY[i];
                    liftY[i] = y;
                    var pc = PlayerController.I;
                    bool ride = false;
                    if (pc != null)
                    {
                        var lp = root.InverseTransformPoint(pc.transform.position) - L.car.localPosition;
                        ride = Mathf.Abs(lp.x) < 1.15f && Mathf.Abs(lp.z) < 1.15f && lp.y > -0.5f && lp.y < 2f;
                    }
                    L.car.localPosition = L.pos + Vector3.up * (0.06f + y);
                    Physics.SyncTransforms();
                    if (ride) pc.Carry(Vector3.up * dy);
                    if (Mathf.Abs(goal - y) < 0.0005f) Sfx.At(SfxId.Ding, L.car.position, 0.5f, 1.2f);
                }
                bool atDown = liftY[i] < 0.03f, atUp = liftY[i] > L.rise - 0.03f;
                if (L.gateDown != null && L.gateDown.enabled == atDown) L.gateDown.enabled = !atDown;
                if (L.gateUp != null && L.gateUp.enabled == atUp) L.gateUp.enabled = !atUp;
            }
        }
    }
}
