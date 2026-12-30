using UnityEngine;

namespace TF
{
    /// <summary>The little gold crown of a client's VIP fish (<see cref="Twist.Vip"/>), and a glint now and then.</summary>
    public class FishCrown : MonoBehaviour
    {
        static Mesh mesh;
        static FishCrown on;
        static int onFish = -1;
        float glint;

        /// <summary>Every frame on every peer: the crown sits on the fish with this number (-1 = on none).</summary>
        public static void Follow(World w, int uid)
        {
            if (uid == onFish && (uid < 0 || on != null)) return;
            if (on != null) Destroy(on.gameObject);
            on = null;
            onFish = -1;
            if (uid < 0 || !w.fish.TryGetValue(uid, out var f) || f.v == null || f.v.model == null) return;
            onFish = uid;
            on = Put(f.v);
        }

        public static FishCrown Put(FishView v)
        {
            if (mesh == null) mesh = Build();
            var go = Mats.MakeObj("Crown", mesh, Mats.Vertex, v.model, false);
            go.layer = v.model.gameObject.layer;
            var s = v.species;
            // (the model is one length long, nose at z = 0.5)
            float top = s.critter != null ? s.critter.Tall : s.height * 0.5f;
            go.transform.localPosition = new Vector3(0, top * (s.critter != null ? 0.92f : 0.86f), s.critter != null ? 0.36f : 0.2f);
            go.transform.localRotation = Quaternion.Euler(s.critter != null ? 0 : -14f, 0, 5f);
            go.transform.localScale = Vector3.one * Mathf.Clamp(0.08f / Mathf.Max(0.02f, s.length), 0.24f, 0.42f);
            return go.AddComponent<FishCrown>();
        }

        static Mesh Build()
        {
            var mb = new MB();
            Color32 gold = Mats.Hex("ffc93a"), deep = Mats.Hex("e09a18"), red = Mats.Hex("f0405a"), blue = Mats.Hex("3aa8ff");
            mb.Cylinder(Vector3.zero, 0.3f, 0.4f, 0.46f, 18, gold);
            mb.Torus(new Vector3(0, 0.03f, 0), 0.41f, 0.05f, 18, 6, deep);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Cone(d * 0.37f + Vector3.up * 0.27f, 0.38f, 0.15f, 8, gold);
                mb.Sphere(d * 0.37f + Vector3.up * 0.67f, 0.07f, i % 2 == 0 ? red : blue, 6, 8);
            }
            return mb.ToMesh("crown");
        }

        void Update()
        {
            glint -= Time.deltaTime;
            if (glint > 0) return;
            glint = 2.5f + Random.value * 3f;
            Fx.Glint(transform.position + Vector3.up * 0.01f);
        }

        void OnDestroy()
        {
            if (on == this) { on = null; onFish = -1; }
        }
    }

    /// <summary>The bobbing arrow over somebody who lies on the floor of a job with runaways (<see cref="Twist.Runaways"/>).</summary>
    public class FloorMark : MonoBehaviour
    {
        static Mesh mesh;
        static readonly System.Collections.Generic.Dictionary<int, FloorMark> all = new System.Collections.Generic.Dictionary<int, FloorMark>();
        static readonly System.Collections.Generic.List<int> gone = new System.Collections.Generic.List<int>();
        float phase;

        /// <summary>Every frame on every peer: one arrow per animal on the floor.</summary>
        public static void Follow(World w)
        {
            bool on = Meta.I.job != null && Meta.I.job.twist == Twist.Runaways && w.locId == Meta.I.job.loc;
            if (!on && all.Count == 0) return;
            gone.Clear();
            foreach (var kv in all)
                if (!on || kv.Value == null || !w.fish.TryGetValue(kv.Key, out var f) || f.c != FC.Floor || f.v == null) gone.Add(kv.Key);
            foreach (int id in gone)
            {
                if (all[id] != null) Destroy(all[id].gameObject);
                all.Remove(id);
            }
            if (!on) return;
            foreach (var f in w.fish.Values)
            {
                if (f.c != FC.Floor || f.v == null || f.a.state == FishState.Dead) continue;
                if (!all.TryGetValue(f.a.uid, out var m)) all[f.a.uid] = m = Make(w.root, f.a.uid);
                var p = f.v.transform.position;
                float y = 0.36f + 0.07f * Mathf.Abs(Mathf.Sin(Time.time * 4f + m.phase));
                m.transform.position = new Vector3(p.x, p.y + y, p.z);
                m.transform.rotation = Quaternion.Euler(0, Time.time * 90f, 0);
            }
        }

        static FloorMark Make(Transform root, int uid)
        {
            if (mesh == null)
            {
                var mb = new MB();
                // (no glow: it burned out to white on a pale floor)
                Color32 c = Mats.Hex("ff5a28"), rim = Mats.Hex("8a2410");
                mb.Cone(Vector3.zero, -0.15f, 0.095f, 4, c);
                mb.Cylinder(Vector3.zero, 0.016f, 0.1f, 0.1f, 4, rim);
                mb.Cylinder(new Vector3(0, 0.016f, 0), 0.12f, 0.038f, 0.038f, 4, c);
                mesh = mb.ToMesh("floormark");
            }
            var m = Mats.MakeObj("FloorMark", mesh, Mats.VertexCullOff, root, false).AddComponent<FloorMark>();
            m.phase = uid * 1.7f;
            return m;
        }
    }
}
