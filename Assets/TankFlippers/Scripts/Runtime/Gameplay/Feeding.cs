using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>One feeding: a food tin is shaken over the tank, the flakes flutter onto the water, float, sink, and the fish
    /// come up and nibble them away. Started on every peer by Op.Feed; the flakes themselves are local (the fish are steered
    /// by the server, see World.FeedFish). In a terrarium it is live food, greens and berries instead: they land on the floor, crickets hop
    /// about, and frogs and chameleons shoot their tongues.</summary>
    public class Feeding : MonoBehaviour
    {
        /// <summary>How long the tin is shaken, and how long the fish go for the food (seconds).</summary>
        public const float ShakeTime = 1.5f, MealTime = 11f;
        static readonly float[] Shakes = { 0.42f, 0.7f, 0.98f, 1.24f };
        const int PerShake = 11;

        // 0 air, 1 floating, 2 sinking, 3 lying on the gravel, 4 being eaten
        class Flake
        {
            public Transform t;
            public Vector3 p, v;
            public float age, wait, spin, ph, size;
            public byte st, kind;
            public float hop;
        }

        class Heart { public Transform t; public Vector3 p; public float age; }

        TankRt tank;
        ulong who;
        Vector3 pour;
        float t0;
        int shaken;
        Transform tin;
        readonly List<Flake> flakes = new List<Flake>();
        readonly List<Heart> hearts = new List<Heart>();
        readonly Dictionary<int, int> bites = new Dictionary<int, int>();
        float nomCd;
        bool land;
        byte food = 255;
        readonly List<byte> menu = new List<byte>();
        Transform tongue;
        FishRt licker;
        float lickT;
        Vector3 lickAt;
        static Mesh[] flakeMesh;
        static Mesh heartMesh;

        /// <summary>The feeding going on in a tank right now (null: none).</summary>
        public static Feeding At(int tankId)
        {
            foreach (var f in All) if (f != null && f.tank != null && f.tank.id == tankId) return f;
            return null;
        }

        public static readonly List<Feeding> All = new List<Feeding>();
        public int Eaten { get; private set; }
        public int Left => flakes.Count;
        /// <summary>The tin is still being shaken.</summary>
        public bool Shaking => Time.time - t0 < ShakeTime;

        public static void Begin(TankRt tank, Vector3 pourLocal, ulong who, byte food = 255)
        {
            if (tank == null || tank.v == null) return;
            var go = new GameObject("Feeding");
            go.transform.SetParent(tank.v.transform, false);
            var f = go.AddComponent<Feeding>();
            f.tank = tank;
            f.who = who;
            f.pour = pourLocal;
            f.t0 = Time.time;
            f.food = food;
            if (tank.Land)
            {
                f.Menu();
                f.land = true;
                if (tank.Viv) f.Pool();
            }
            All.Add(f);
            if (PlayerTools.I != null && who == NetBoot.LocalId) PlayerTools.I.FeedAnim(f);
            else
            {
                // another player's tin: in their outstretched hand
                var mb = new MB();
                if (f.land) BlendArt.Put(mb, TubOf(food), Vector3.zero, Quaternion.identity, 1f);
                else GearArt.FoodTin(mb);
                f.tin = Mats.MakeObj("FoodTin", mb.ToMesh("food_tin"), Mats.Vertex, tank.v.transform.parent).transform;
                f.PoseTin();
            }
        }

        /// <summary>The tub this food comes in (255 = the mix).</summary>
        public static string TubOf(byte food) => food == (byte)Diet.Worms ? "TFoodWorms"
            : food == (byte)Diet.Salad ? "TFoodSalad"
            : food == (byte)Diet.Mice ? "TFoodMice"
            : food == (byte)Diet.Nectar ? "TFoodNectar"
            : "TFoodCrickets";

        static readonly string[] Bits = { "TCricket", "TWorm", "TGreens", "TMouseCookie", "TBerry" };
        public bool InLand => land;
        /// <summary>The mix holds something for everybody who lives here.</summary>
        int walkers;
        bool swimmers;
        Vector3 pool;
        const byte Flk = 9;

        /// <summary>A vivarium: is there somebody in the pool, and where does their share go?</summary>
        void Pool()
        {
            var tv = tank.v;
            pool = tv.Depth(pour.x, pour.z) > 0.03f ? pour : tv.PoolDeep;
            var w = World.I;
            if (w != null) foreach (var fr in w.fish.Values)
                if (fr.c == FC.Tank && fr.cid == tank.id)
                {
                    if (fr.a.sp.critter == null) swimmers = true; else walkers++;
                }
            land = walkers > 0 || !swimmers;
        }

        void Menu()
        {
            if (food != 255) { menu.Add(food); return; }
            var w = World.I;
            if (w != null) foreach (var fr in w.fish.Values)
                if (fr.c == FC.Tank && fr.cid == tank.id && fr.a.sp.critter != null) menu.Add((byte)fr.a.sp.critter.diet);
            if (menu.Count == 0) menu.Add(0);
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (tin != null) Destroy(tin.gameObject);
        }

        /// <summary>Where the food goes in (world).</summary>
        public Vector3 PourPoint => tank.v.transform.TransformPoint(pour);

        /// <summary>How the tin is held `t` seconds in: brought up, tipped over, shaken, taken away again. from = the hand's
        /// side (world), returns the tin's pose.</summary>
        public void TinPose(Vector3 from, float reach, out Vector3 p, out Quaternion q)
        {
            float t = Time.time - t0;
            var at = PourPoint + Vector3.up * 0.16f;
            var to = at - from;
            if (to.magnitude > reach) at = from + to.normalized * reach;
            var side = Vector3.ProjectOnPlane(to, Vector3.up);
            side = side.sqrMagnitude > 1e-4f ? side.normalized : tank.v.transform.forward;
            float tip =
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.12f, 0.36f, t))
                    * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ShakeTime - 0.2f, ShakeTime, t)));
            float shake = 0;
            foreach (var s in Shakes)
            {
                float d = t - s;
                if (d > -0.12f && d < 0.16f) shake += Mathf.Sin(Mathf.InverseLerp(-0.12f, 0.16f, d) * Mathf.PI * 2f);
            }
            p = at + Vector3.up * (0.05f * (1f - tip) - shake * 0.035f) + side * shake * 0.01f;
            q = Quaternion.LookRotation(side, Vector3.up) * Quaternion.Euler(tip * (138f + shake * 16f), 0, shake * 5f);
        }

        void PoseTin()
        {
            if (tin == null) return;
            var np = NetPlayer.Get(who);
            if (np == null || !Shaking)
            {
                Destroy(tin.gameObject);
                tin = null;
                return;
            }
            var sh = np.transform.position + np.transform.rotation * new Vector3(0.2f, 1.25f, 0.1f);
            TinPose(sh, 0.62f, out var p, out var q);
            tin.SetPositionAndRotation(p, q);
            np.feedHand = p;
            np.feedHandT = Time.time + 0.1f;
        }

        void Shake()
        {
            Vector3 mouth;
            if (tin != null) mouth = tin.TransformPoint(0, 0.06f, 0);
            else mouth = PlayerTools.I != null && who == NetBoot.LocalId ? PlayerTools.I.FeedMouth(PourPoint + Vector3.up * 0.14f)
                : PourPoint + Vector3.up * 0.14f;
            var tv = tank.v.transform;
            var m = tv.InverseTransformPoint(mouth);
            float drop = Mathf.Max(0.02f, m.y - tank.v.FloatLocal), fall = Mathf.Sqrt(2f * drop / 3.2f);
            bool viv = tank.Viv;
            var spot = viv ? pool : pour;
            if (land)
            {
                int per = Mathf.Clamp(2 + menu.Count / 2, 2, 5);
                fall = Mathf.Sqrt(2f * Mathf.Max(0.05f, m.y - tank.v.BedY(pour.x, pour.z)) / 6f);
                for (int i = 0; i < per; i++)
                {
                    byte k = menu[Random.Range(0, menu.Count)];
                    var g = Mats.MakeObj("Food", BlendArt.Mesh(Bits[k]), Mats.Vertex, tv, false);
                    var f = new Flake { t = g.transform, kind = k, p = m + Random.insideUnitSphere * 0.012f, ph = Random.value * 10f,
                        spin = Random.Range(-300f, 300f), size = Random.Range(0.85f, 1.15f), hop = Random.Range(0.5f, 1.4f) };
                    var land = pour + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-0.8f, 1f)) * 0.13f;
                    f.v = new Vector3((land.x - m.x) / fall, -0.1f, (land.z - m.z) / fall);
                    f.t.localPosition = f.p;
                    f.t.localRotation = Random.rotation;
                    flakes.Add(f);
                }
                Sfx.At(SfxId.Gravel, mouth, 0.3f, 2.3f + Random.value * 0.3f);
                if (!viv || !swimmers) return;
                fall = Mathf.Sqrt(2f * drop / 3.2f);
            }
            for (int i = 0; i < (land ? 5 : PerShake); i++)
            {
                if (flakeMesh == null) MakeMeshes();
                var g = Mats.MakeObj("Flake", flakeMesh[Random.Range(0, flakeMesh.Length)], Mats.NoInk, tv, false);
                var f = new Flake { t = g.transform, p = m + Random.insideUnitSphere * 0.012f, ph = Random.value * 10f,
                    spin = Random.Range(-300f, 300f), size = Random.Range(0.75f, 1.25f), wait = Random.Range(1.2f, 4.5f), kind = Flk };
                // tossed so that it lands around the pouring point
                var to = spot + new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)) * 0.075f;
                f.v = new Vector3((to.x - m.x) / fall, -0.1f, (to.z - m.z) / fall) * 0.85f;
                f.t.localPosition = f.p;
                f.t.localRotation = Random.rotation;
                flakes.Add(f);
            }
            Sfx.At(SfxId.Gravel, mouth, 0.4f, 1.9f + Random.value * 0.3f);
        }

        void Update()
        {
            if (tank == null || tank.v == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime, t = Time.time - t0;
            PoseTin();
            while (shaken < Shakes.Length && t >= Shakes[shaken]) { shaken++; Shake(); }
            nomCd -= dt;
            var tv = tank.v;
            float top = tv.FloatLocal;
            var inner = tv.Inner;
            float hx = inner.x * 0.5f - 0.012f, hz = inner.z * 0.5f - 0.012f;
            bool rippled = false;
            if (land) { LandFood(dt, tv, hx, hz); Lick(dt); }
            if (!land || swimmers) for (int i = flakes.Count - 1; i >= 0; i--)
            {
                var f = flakes[i];
                if (f.kind != Flk) continue;
                f.age += dt;
                float bed = tv.BedY(f.p.x, f.p.z) + 0.006f, sc = 1f;
                switch (f.st)
                {
                    case 0:
                        f.v.y -= 3.2f * dt;
                        f.v.x += Mathf.Sin(f.age * 22f + f.ph) * 0.8f * dt;
                        f.v.z += Mathf.Cos(f.age * 19f + f.ph) * 0.8f * dt;
                        f.p += f.v * dt;
                        f.t.localRotation = Quaternion.Euler(f.spin * dt, f.spin * 0.7f * dt, 0) * f.t.localRotation;
                        if (f.p.y <= top && bed < top)
                        {
                            f.p.y = top;
                            f.st = 1;
                            f.age = 0;
                            f.v = new Vector3(f.v.x, 0, f.v.z) * 0.35f;
                            if (!rippled && Random.value < 0.3f)
                            {
                                rippled = true;
                                Fx.Scale = 0.35f;
                                Fx.Splash(tv.transform.TransformPoint(f.p), Vector3.up, 2);
                                Fx.Scale = 1f;
                            }
                        }
                        else if (f.p.y < bed)
                        {
                            f.p.y = bed;
                            f.st = 3;
                            f.age = 0;
                        }
                        break;
                    case 1: // floating: spreads out, lies flat, bobs
                        f.v *= Mathf.Exp(-1.2f * dt);
                        f.p += f.v * dt
                            + new Vector3(Mathf.Sin(f.ph + f.age * 0.7f), 0, Mathf.Cos(f.ph * 1.7f + f.age * 0.6f)) * 0.006f * dt;
                        f.p.y = top + Mathf.Sin(f.age * 3f + f.ph) * 0.0012f;
                        f.t.localRotation = Quaternion.Slerp(f.t.localRotation, Quaternion.Euler(0, f.ph * 57f + f.age * 12f, 0),
                            1 - Mathf.Exp(-7f * dt));
                        if (f.age > f.wait) { f.st = 2; f.age = 0; }
                        break;
                    case 2: // soaked: sinks slowly, rocking from side to side like a leaf
                        {
                            float r = f.age * 2.2f + f.ph;
                            f.p += new Vector3(Mathf.Cos(r) * 0.03f, -0.03f - 0.012f * Mathf.Sin(r * 2f), Mathf.Sin(r * 0.8f) * 0.02f) * dt;
                            f.t.localRotation = Quaternion.Euler(Mathf.Sin(r) * 38f, f.ph * 57f + f.age * 30f, Mathf.Cos(r) * 32f);
                            if (f.p.y <= bed)
                            {
                                f.p.y = bed;
                                f.st = 3;
                                f.age = 0;
                            }
                            break;
                        }
                    case 3: sc = 1f - Mathf.InverseLerp(5f, 7f, f.age); if (f.age > 7f) f.size = 0; break; // the clean-up crew gets it
                }
                f.p.x = Mathf.Clamp(f.p.x, -hx, hx);
                f.p.z = Mathf.Clamp(f.p.z, -hz, hz);
                f.t.localPosition = f.p;
                f.t.localScale = Vector3.one * Mathf.Max(0.001f, f.size * sc);
                if (f.st != 0) Nibble(f, dt);
                if (f.size <= 0) { Destroy(f.t.gameObject); flakes.RemoveAt(i); }
            }
            for (int i = hearts.Count - 1; i >= 0; i--)
            {
                var h = hearts[i];
                h.age += dt / 1.1f;
                h.p += Vector3.up * dt * 0.09f;
                if (h.age >= 1f)
                {
                    Destroy(h.t.gameObject);
                    hearts.RemoveAt(i);
                    continue;
                }
                h.t.position = h.p + Vector3.right * Mathf.Sin(h.age * 9f) * 0.004f;
                h.t.localScale = Vector3.one * (Mathf.Sin(Mathf.Clamp01(h.age * 1.15f) * Mathf.PI * 0.86f) * 1.1f);
                var cam = PlayerController.Cam;
                if (cam != null) h.t.rotation = Quaternion.LookRotation(h.t.position - cam.transform.position);
            }
            if (t > ShakeTime && flakes.Count == 0 && hearts.Count == 0 || t > 30f) Destroy(gameObject);
        }

        /// <summary>What lies (or hops, or crawls) on the terrarium floor.</summary>
        void LandFood(float dt, TankView tv, float hx, float hz)
        {
            for (int i = flakes.Count - 1; i >= 0; i--)
            {
                var f = flakes[i];
                if (f.kind == Flk) continue;
                f.age += dt;
                float bed = tv.BedY(f.p.x, f.p.z), sc = 1f;
                bool afloat = tv.Depth(f.p.x, f.p.z) > 0.004f;
                if (afloat) bed = tv.PoolTopLocal;
                if (f.st == 0)
                {
                    f.v.y -= 6f * dt;
                    f.p += f.v * dt;
                    if (f.v.sqrMagnitude > 0.01f && f.hop < 90f)
                        f.t.localRotation = Quaternion.Euler(f.spin * dt, f.spin * 0.7f * dt, 0) * f.t.localRotation;
                    if (f.p.y <= bed)
                    {
                        f.p.y = bed;
                        f.st = 3;
                        f.t.localRotation = Quaternion.Euler(0, f.hop > 90f ? Mathf.Atan2(f.v.x, f.v.z) * Mathf.Rad2Deg : f.ph * 57f, 0);
                        f.v = Vector3.zero;
                        f.hop = Random.Range(0.5f, 1.8f);
                    }
                }
                else if (f.st == 3)
                {
                    // (the leftovers dig themselves in)
                    f.p.y = bed;
                    sc = 1f - Mathf.InverseLerp(15f, 17f, f.age);
                    if (f.age > 17f) f.size = 0;
                    // (whatever falls into the pool drifts there until somebody swims by)
                    if (afloat) f.p.y = bed + Mathf.Sin(f.age * 3f + f.ph) * 0.0015f;
                    else if (f.kind == 0)
                    {
                        f.hop -= dt;
                        if (f.hop <= 0)
                        {
                            float a = Random.value * 6.28f, sp = Random.Range(0.12f, 0.24f);
                            f.v = new Vector3(Mathf.Sin(a) * sp, Random.Range(0.5f, 0.85f), Mathf.Cos(a) * sp);
                            f.t.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
                            f.st = 0;
                            f.hop = 99f;
                        }
                    }
                    else if (f.kind == 1)
                    {
                        float q = f.age * 1.7f + f.ph;
                        f.p += f.t.localRotation * Vector3.forward * 0.006f * dt;
                        f.t.localRotation = Quaternion.Euler(0, f.ph * 57f + Mathf.Sin(q) * 40f, 0);
                        sc *= 1f + 0.12f * Mathf.Sin(q * 5f);
                    }
                }
                f.p.x = Mathf.Clamp(f.p.x, -hx, hx);
                f.p.z = Mathf.Clamp(f.p.z, -hz, hz);
                if (f.st != 4)
                {
                    f.t.localPosition = f.p;
                    f.t.localScale = Vector3.one * Mathf.Max(0.001f, f.size * sc);
                }
                if (f.st == 3 && f.age > 0.4f) Munch(f);
                if (f.size <= 0) { Destroy(f.t.gameObject); flakes.RemoveAt(i); }
            }
        }

        /// <summary>A mouth close by takes it; frogs and chameleons don't even get up.</summary>
        void Munch(Flake f)
        {
            var w = World.I;
            if (w == null) return;
            foreach (var fr in w.fish.Values)
            {
                if (fr.c != FC.Tank || fr.cid != tank.id || fr.v == null || fr.v.dead || fr.a.sp.critter == null) continue;
                var c = fr.a.sp.critter;
                if (food == 255 && (byte)c.diet != f.kind) continue;
                var ft = fr.v.transform;
                float len = fr.a.sp.length;
                bool lick = c.kind == CritKind.Frog || c.kind == CritKind.Chameleon;
                float head = c.kind == CritKind.Snake ? 0.3f : c.kind == CritKind.Lizard || c.kind == CritKind.Rex ? 0.36f : 0.42f;
                var mouth = tank.v.transform.InverseTransformPoint(ft.position + ft.forward * len * head + ft.up * len * 0.08f);
                var d = f.p - mouth;
                float reach = c.kind == CritKind.Chameleon ? len * 1.1f
                    : c.kind == CritKind.Frog ? 0.09f + len * 0.6f
                    : 0.028f + len * 0.1f;
                if (d.magnitude > reach
                    || Vector3.Dot(tank.v.transform.TransformDirection(d), ft.forward) < (lick ? 0.35f * d.magnitude : -0.02f))
                    continue;
                if (lick)
                {
                    if (licker != null) continue;
                    licker = fr;
                    lickT = 0;
                    lickAt = f.p;
                    f.st = 4;
                    fr.v.Nom();
                    Sfx.At(SfxId.Pop, ft.position, 0.35f, 0.8f);
                    return;
                }
                Gulp(f, fr, ft, len);
                return;
            }
        }

        void Gulp(Flake f, FishRt fr, Transform ft, float len)
        {
            f.size = 0;
            Eaten++;
            fr.v.Nom();
            bites.TryGetValue(fr.a.uid, out int n);
            bites[fr.a.uid] = ++n;
            Fx.Scale = 0.35f;
            Fx.Dust(tank.v.transform.TransformPoint(f.p), Vector3.up, f.kind == 2 ? Mats.C32("6fae3a") : Mats.C32("b58a52"), 2);
            Fx.Scale = 1f;
            if (nomCd <= 0) { nomCd = 0.12f; Sfx.At(SfxId.Pop, ft.position, 0.28f, Random.Range(1.1f, 1.5f)); }
            if (n == 1 || n % 3 == 0) AddHeart(ft.position + Vector3.up * (0.05f + len * 0.3f));
        }

        void Lick(float dt)
        {
            if (licker == null) return;
            Flake f = null;
            foreach (var x in flakes) if (x.st == 4) f = x;
            if (licker.v == null || licker.c != FC.Tank || f == null)
            {
                if (f != null) { f.st = 3; }
                licker = null;
                if (tongue != null) tongue.gameObject.SetActive(false);
                return;
            }
            if (tongue == null)
            {
                var mb = new MB();
                mb.Tube(new[] { Vector3.zero, Vector3.forward * 0.5f, Vector3.forward }, new[] { 0.0034f, 0.0026f, 0.0028f }, 8,
                    Mats.C32("ff7d96"));
                mb.Sphere(Vector3.forward, new Vector3(0.0062f, 0.0062f, 0.03f), Mats.C32("ff5f80"), 6, 8);
                tongue = Mats.MakeObj("Tongue", mb.ToMesh("tongue"), Mats.NoInk, tank.v.transform, false).transform;
            }
            lickT += dt / 0.26f;
            var ft = licker.v.transform;
            float len = licker.a.sp.length, k = lickT < 0.4f ? lickT / 0.4f : 1f - (lickT - 0.4f) / 0.6f;
            var m = tank.v.transform.InverseTransformPoint(ft.position + ft.forward * len * 0.4f + ft.up * len * 0.1f);
            var tip = Vector3.Lerp(m, lickAt + Vector3.up * 0.006f, Mathf.Clamp01(k));
            var d = tip - m;
            tongue.gameObject.SetActive(d.magnitude > 0.004f);
            if (d.sqrMagnitude > 1e-6f)
            {
                tongue.localPosition = m;
                tongue.localRotation = Quaternion.LookRotation(d);
                tongue.localScale = new Vector3(1, 1, d.magnitude);
            }
            if (lickT > 0.4f) { f.p = tip; f.t.localPosition = tip; }
            if (lickT >= 1f)
            {
                Gulp(f, licker, ft, len);
                licker = null;
                tongue.gameObject.SetActive(false);
            }
        }

        /// <summary>A fish mouth close by sucks the flake in.</summary>
        void Nibble(Flake f, float dt)
        {
            var w = World.I;
            if (w == null) return;
            foreach (var fr in w.fish.Values)
            {
                if (fr.c != FC.Tank || fr.cid != tank.id || fr.v == null || fr.v.dead || fr.a == null || land && fr.a.sp.critter != null)
                    continue;
                var ft = fr.v.transform;
                float len = fr.a.sp.length;
                var mouth = tank.v.transform.InverseTransformPoint(ft.position + ft.forward * len * 0.46f);
                float d = (mouth - f.p).magnitude, bite = 0.014f + len * 0.06f;
                if (d < bite)
                {
                    f.size = 0;
                    Eaten++;
                    fr.v.Nom();
                    bites.TryGetValue(fr.a.uid, out int n);
                    bites[fr.a.uid] = ++n;
                    var wp = tank.v.transform.TransformPoint(mouth);
                    Fx.Scale = 0.3f;
                    Fx.Bubbles(wp, 1);
                    Fx.Scale = 1f;
                    if (nomCd <= 0) { nomCd = 0.09f; Sfx.At(SfxId.Pop, wp, 0.22f, Random.Range(1.7f, 2.3f)); }
                    if (n == 2 || n % 6 == 0) AddHeart(ft.position + Vector3.up * (0.03f + len * 0.3f));
                    return;
                }
                if (d < bite * 2.6f) f.p = Vector3.MoveTowards(f.p, mouth, dt * 0.22f);
            }
        }

        void AddHeart(Vector3 at)
        {
            if (hearts.Count > 5) return;
            if (heartMesh == null) MakeMeshes();
            var g = Mats.MakeObj("Heart", heartMesh, Mats.NoInk, tank.v.transform.parent, false);
            g.transform.position = at;
            g.transform.localScale = Vector3.zero;
            hearts.Add(new Heart { t = g.transform, p = at });
        }

        static void MakeMeshes()
        {
            string[] cols = { "f0642c", "e8a02c", "c83a2a", "6fae3a", "f4c84a", "d8782c" };
            flakeMesh = new Mesh[cols.Length];
            for (int k = 0; k < cols.Length; k++)
            {
                // a torn little wafer, slightly curled
                var mb = new MB();
                var r = new System.Random(k * 13 + 5);
                var pts = new List<Vector3>();
                int n = 6;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f, rr = 0.0098f * (0.7f + (float)r.NextDouble() * 0.55f);
                    pts.Add(new Vector3(Mathf.Cos(a) * rr, 0.0008f * Mathf.Sin(a * 2f + k), Mathf.Sin(a) * rr * 0.85f));
                }
                var c = Mats.C32(cols[k]);
                mb.FlatFan(pts, new Vector3(0, 0.0012f, 0), Color32.Lerp(c, new Color32(255, 255, 255, 255), 0.18f), c, Vector3.up);
                flakeMesh[k] = mb.ToMesh("flake" + k);
            }
            var hb = new MB();
            var hp = new List<Vector3>();
            for (int i = 0; i <= 22; i++)
            {
                float a = i / 22f * Mathf.PI * 2f, s = Mathf.Sin(a);
                hp.Add(new Vector3(16f * s * s * s, 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2 * a) - 2f * Mathf.Cos(3 * a) - Mathf.Cos(4 * a),
                    0) * 0.0011f);
            }
            hb.FlatFan(hp, new Vector3(0, 0, -0.002f), Mats.Glow(Mats.C32("ff8ab8")), Mats.Glow(Mats.C32("ff3f80")), Vector3.back);
            heartMesh = hb.ToMesh("feed_heart");
        }
    }
}
