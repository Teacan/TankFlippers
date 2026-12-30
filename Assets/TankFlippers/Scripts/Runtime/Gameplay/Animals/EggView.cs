using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Fish eggs on the bottom of a tank: a ring of pebbles with pearls in it. What will be golden once is golden now.</summary>
    public class EggView : MonoBehaviour
    {
        static Mesh nest;
        static readonly Mesh[] pearls = new Mesh[Morphs.Kinds + 1];
        readonly List<Transform> eggs = new List<Transform>();
        float t, born, gone = -1f;
        const float R = 0.011f;

        public static EggView Lay(TankRt tank, Clutch c)
        {
            if (nest == null) nest = Nest();
            var go = Mats.MakeObj("Eggs", nest, Mats.Vertex, tank.v.fishRoot, false);
            go.transform.localPosition = c.at;
            var v = go.AddComponent<EggView>();
            float k = Mathf.Clamp(tank.v.spec.size.x, 0.7f, 1.3f) / tank.v.K;
            go.transform.localScale = Vector3.one * k;
            for (int i = 0; i < c.kids.Length; i++)
            {
                int m = Mathf.Clamp(c.kids[i] / Morphs.Step, 0, Morphs.Kinds);
                if (pearls[m] == null) pearls[m] = Pearl((Morph)m);
                var e = Mats.MakeObj("Egg", pearls[m], Mats.Vertex, go.transform, false).transform;
                // a little heap: a ring round one in the middle, the rest on top
                float a = i * 2.4f, d = i == 0 ? 0f : i < 6 ? R * 1.75f : R * 0.9f;
                e.localPosition = new Vector3(Mathf.Cos(a) * d, R * (i < 6 ? 1.1f : 2.4f), Mathf.Sin(a) * d);
                e.localRotation = Quaternion.Euler(20f, i * 77f, 0);
                v.eggs.Add(e);
            }
            return v;
        }

        static Mesh Nest()
        {
            var mb = new MB();
            var rng = new System.Random(5);
            for (int i = 0; i < 13; i++)
            {
                float a = i / 13f * Mathf.PI * 2f, s = 0.75f + (float)rng.NextDouble() * 0.5f;
                Color32 c = i % 3 == 0 ? Mats.C32("d8c8b0") : i % 3 == 1 ? Mats.C32("a8b4b8") : Mats.C32("c0a890");
                mb.Sphere(new Vector3(Mathf.Cos(a) * R * 3.6f, R * 0.3f, Mathf.Sin(a) * R * 3.6f), new Vector3(R * 0.95f, R * 0.6f, R * 0.8f) * s, 5, 8, c);
            }
            return mb.ToMesh("nest");
        }

        /// <summary>A pearl with a dark dot in it that will look back tomorrow.</summary>
        static Mesh Pearl(Morph m)
        {
            string shell = m == Morph.Albino ? "fff4f2" : m == Morph.Golden ? "ffc021" : m == Morph.Neon ? "1fe4ff" : m == Morph.Galaxy ? "6a3ad8" : "ffb48a";
            var c = Mats.C32(shell);
            var mb = new MB();
            mb.Sphere(Vector3.zero, R, m == Morph.Neon || m == Morph.Galaxy ? Mats.Glow(c) : c, 8, 12);
            mb.Sphere(new Vector3(0, R * 0.35f, R * 0.72f), R * 0.36f, m == Morph.Albino ? Mats.C32("e83a50") : Mats.C32("2a1a20"), 5, 8);
            mb.Sphere(new Vector3(-R * 0.35f, R * 0.6f, R * 0.6f), R * 0.2f, Mats.Glow(Mats.C32("ffffff")), 4, 6);
            return mb.ToMesh("egg" + m);
        }

        /// <summary>They hatched (or are gone, without a fuss).</summary>
        public void Hatch(bool fuss)
        {
            if (!fuss) { Destroy(gameObject); return; }
            gone = 0f;
            Fx.Bubbles(transform.position + Vector3.up * 0.02f, 10);
            Love.Heart(transform.position + Vector3.up * 0.05f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (gone >= 0f) gone += dt * 1.6f;
            born = Mathf.MoveTowards(born, 1f, dt * 1.5f);
            for (int i = 0; i < eggs.Count; i++)
            {
                // one after the other gives a little kick
                float kick = Mathf.Max(0f, Mathf.Sin(t * 1.3f + i * 2.1f) - 0.93f) * 14f;
                float s = Mathf.Sin(Mathf.Clamp01(born * 1.6f - i * 0.08f) * Mathf.PI * 0.5f) * Mathf.Clamp01(1f - (gone < 0f ? 0f : gone * 1.4f - i * 0.05f));
                eggs[i].localScale = Vector3.one * (s * (1f + kick * 0.09f));
                eggs[i].localRotation = Quaternion.Euler(20f + kick * Mathf.Sin(t * 40f) * 12f, i * 77f, kick * Mathf.Cos(t * 33f) * 12f);
            }
            if (gone > 1.6f) Destroy(gameObject);
        }
    }

    /// <summary>Couples in your own tanks: hearts now and then, and a little sign on a tank whose fish are not for sale. Every PC
    /// works it out for itself.</summary>
    public class Love : MonoBehaviour
    {
        static Mesh heart, board;
        static readonly List<(Transform t, Vector3 p, float age)> hearts = new List<(Transform, Vector3, float)>();
        static readonly Dictionary<int, GameObject> signs = new Dictionary<int, GameObject>();
        static readonly List<int> gone = new List<int>();
        static float nextLook, nextHeart = 3f;

        /// <summary>Every frame, from World.Tick.</summary>
        public static void Tick(World w, float dt)
        {
            for (int i = hearts.Count - 1; i >= 0; i--)
            {
                var (tr, p, age) = hearts[i];
                age += dt;
                if (tr == null || age > 1.7f)
                {
                    if (tr != null) Destroy(tr.gameObject);
                    hearts.RemoveAt(i);
                    continue;
                }
                hearts[i] = (tr, p, age);
                tr.position = p + new Vector3(Mathf.Sin(age * 5f) * 0.008f, age * 0.07f, 0);
                tr.localScale = Vector3.one * (Mathf.Sin(Mathf.Clamp01(age / 1.7f) * Mathf.PI) * 0.026f);
                if (PlayerController.Cam != null) tr.rotation = Quaternion.LookRotation(tr.position - PlayerController.Cam.transform.position);
            }
            nextLook -= dt;
            if (nextLook > 0f) return;
            nextLook = 0.5f;
            Signs(w);
            nextHeart -= 0.5f;
            if (nextHeart > 0f || w.locId != 0 || PlayerController.Cam == null) return;
            nextHeart = Random.Range(2.5f, 5f);
            foreach (var t in w.tanks.Values)
            {
                if (!t.shop || t.Land || t.eggs != null || t.v == null || t.v.DistTo(PlayerController.Cam.transform.position) > 7f) continue;
                var l = Breeding.Couples(w, t);
                if (l.Count == 0 || l[0].chance <= 0f) continue;
                foreach (var f in new[] { l[0].a, l[0].b })
                    if (f.v != null) Heart(f.v.transform.position + Vector3.up * (0.02f + f.a.sp.length * 0.3f));
            }
        }

        public static void Heart(Vector3 at)
        {
            if (hearts.Count > 14) return;
            if (heart == null) heart = HeartMesh(Mats.Glow(Mats.C32("a85a74")), Mats.Glow(Mats.C32("a02c54")));
            var g = Mats.MakeObj("Heart", heart, Mats.NoInk, null, false);
            g.transform.position = at;
            g.transform.localScale = Vector3.zero;
            hearts.Add((g.transform, at, 0f));
        }

        /// <summary>One unit wide, facing -z.</summary>
        static Mesh HeartMesh(Color32 mid, Color32 rim)
        {
            var hb = new MB();
            hb.FlatFan(HeartLine(1f), new Vector3(0, 0, -0.05f), mid, rim, Vector3.back);
            return hb.ToMesh("love_heart");
        }

        static List<Vector3> HeartLine(float size)
        {
            var l = new List<Vector3>();
            for (int i = 0; i <= 28; i++)
            {
                float a = i / 28f * Mathf.PI * 2f, s = Mathf.Sin(a);
                l.Add(new Vector3(s * s * s, (13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a)) / 16f, 0) * (size * 0.5f));
            }
            return l;
        }

        static void Signs(World w)
        {
            gone.Clear();
            foreach (var kv in signs)
                if (kv.Value == null || !w.tanks.TryGetValue(kv.Key, out var t) || t.mark != Breeding.Keep || t.v == null || t.Land) gone.Add(kv.Key);
            foreach (int id in gone)
            {
                if (signs[id] != null) Destroy(signs[id]);
                signs.Remove(id);
            }
            foreach (var t in w.tanks.Values)
                if (t.mark == Breeding.Keep && t.shop && !t.Land && t.v != null && !signs.ContainsKey(t.id)) signs[t.id] = Sign(t.v);
        }

        /// <summary>A little enamel plate that hangs over the top edge of the front glass.</summary>
        static GameObject Sign(TankView v)
        {
            if (board == null)
            {
                var mb = new MB();
                Color32 rim = Mats.C32("e83a6a"), cream = Mats.C32("fff4e4"), metal = Mats.C32("9aa4b4");
                mb.RoundBox(new Vector3(0, -0.045f, 0.006f), new Vector3(0.19f, 0.085f, 0.007f), 0.012f, rim, 3);
                mb.RoundBox(new Vector3(0, -0.045f, 0.0085f), new Vector3(0.178f, 0.073f, 0.006f), 0.009f, cream, 3);
                foreach (float x in new[] { -0.06f, 0.06f })
                    mb.Tube(new List<Vector3> { new Vector3(x, -0.008f, 0.008f), new Vector3(x, 0.012f, 0.009f), new Vector3(x, 0.018f, 0f), new Vector3(x, 0.012f, -0.014f),
                        new Vector3(x, -0.012f, -0.014f) }, new List<float> { 0.0022f, 0.0022f, 0.0022f, 0.0022f, 0.0022f }, 6, metal);
                mb.Push(new Vector3(-0.066f, -0.045f, 0.0125f), Quaternion.identity, Vector3.one * 0.036f);
                var line = HeartLine(1f);
                line.Reverse();
                mb.FlatFan(line, Vector3.zero, Mats.C32("ff5a8a"), rim, Vector3.forward);
                mb.Pop();
                board = mb.ToMesh("nosale");
            }
            var go = Mats.MakeObj("NotForSale", board, Mats.VertexCullOff, v.transform, false);
            float k = 1f / v.K;
            go.transform.localScale = Vector3.one * k;
            go.transform.localPosition = new Vector3(v.spec.size.x * 0.5f - 0.15f * k, v.glassBottom + v.spec.size.y, v.spec.size.z * 0.5f + 0.006f);
            var l = Locations.Label(go.transform, "NURSERY\n<size=62%>not for sale</size>", new Vector3(0.018f, -0.045f, 0.0135f), 0, 0.022f, Mats.Hex("b01f48"));
            l.lineSpacing = -18f;
            return go;
        }
    }
}
