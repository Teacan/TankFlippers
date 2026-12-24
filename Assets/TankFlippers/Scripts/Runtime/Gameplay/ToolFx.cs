using UnityEngine;

namespace TF
{
    /// <summary>What you see and hear while a tool works: suds that cling to the glass, flakes in the water, stones and dirt
    /// going up the vac, a glint and a squeak where it is clean. The same calls serve the local player and everybody else's
    /// tool. All rates are per second and scale with how fast the tool moves.</summary>
    public static class ToolFx
    {
        static readonly Color SudClean = Color.white, SudDirty = new Color(0.72f, 0.74f, 0.52f);
        static readonly Color AlgaeA = new Color(0.33f, 0.55f, 0.22f), AlgaeB = new Color(0.56f, 0.68f, 0.3f),
            MudA = new Color(0.5f, 0.4f, 0.28f), MudB = new Color(0.72f, 0.62f, 0.44f);
        static float squeakCd, glintCd, runCd;

        static bool Chance(float perSecond, float dt) => Random.value < perSecond * dt;

        /// <summary>A contact tool on a surface. p / n = contact and normal, vel = how the tool moves, clean = the surface under it
        /// is already clean, grime = how full the sponge is, wet = under water, sound = only for the player who does it.</summary>
        public static void Work(ToolId t, Vector3 p, Vector3 n, Vector3 vel, bool clean, float grime, bool wet, float dt, bool sound,
            float size = 1f, DirtSurface on = null)
        {
            Fx.On = on;
            float spd = vel.magnitude, k = Mathf.Clamp01(spd / 0.5f), was = Fx.Scale;
            Fx.Scale = was * size;
            float S = Fx.Scale;
            squeakCd -= dt;
            glintCd -= dt;
            runCd -= dt;
            var trail = spd > 0.05f ? -vel / spd : Vector3.zero;
            switch (t)
            {
                case ToolId.Sponge:
                    {
                        var tint = Color.Lerp(SudClean, SudDirty, grime);
                        tint.a = 0.95f;
                        int c = Count(4f + 46f * k, dt);
                        if (c > 0) Fx.Suds(p + trail * 0.05f * S, n, c, 0.075f, tint);
                        if (runCd <= 0f && spd > 0.08f)
                        {
                            runCd = Random.Range(0.12f, 0.4f);
                            Fx.Run(p + (Vector3.ProjectOnPlane(Vector3.down, n) * 0.055f
                                + Vector3.Cross(n, Vector3.up) * Random.Range(-0.06f, 0.06f)) * S, n,
                                grime > 0.6f ? new Color(0.62f, 0.62f, 0.4f, 0.9f)
                                    : (Color?)null);
                        }
                        if (clean && grime < 0.98f && spd > 0.25f)
                        {
                            if (glintCd <= 0f)
                            {
                                glintCd = Random.Range(0.16f, 0.42f);
                                Fx.Glint(p
                                    + (trail * Random.Range(0.08f, 0.2f) + Vector3.Cross(n, trail) * Random.Range(-0.07f, 0.07f)
                                        + n * 0.012f) * S);
                            }
                            if (sound && squeakCd <= 0f)
                            {
                                squeakCd = Random.Range(0.45f, 1.1f);
                                Sfx.At(SfxId.Squeak, p, 0.16f + 0.1f * k, Random.Range(0.88f, 1.22f));
                            }
                        }
                        break;
                    }
                case ToolId.Brush:
                    if (wet)
                    {
                        if (!clean) Fx.Bits(p + n * 0.02f * S, n * 0.6f - trail * 0.8f, AlgaeA, AlgaeB, Count(3f + 34f * k, dt));
                        if (Chance(1f + 7f * k, dt)) Fx.Bubbles(p + n * 0.02f * S, 1);
                    }
                    else if (!clean && Chance(4f + 14f * k, dt)) Fx.Dust(p + n * 0.03f * S, n, AlgaeA, 2);
                    if (clean && spd > 0.2f && glintCd <= 0f)
                    {
                        glintCd = Random.Range(0.25f, 0.6f);
                        Fx.Glint(p + (trail * 0.08f + n * 0.02f) * S, 0.09f);
                    }
                    break;
                case ToolId.GravelVac:
                    Fx.Suck(p, Vector3.up, 0.13f, MudA, MudB, Count(clean ? 10f : 34f, dt));
                    if (wet && Chance(7f, dt)) Fx.Bubbles(p + Vector3.up * 0.05f * S, 1);
                    break;
                case ToolId.Mop:
                    {
                        int c = Count(1f + 16f * k, dt);
                        if (c > 0) Fx.Suds(p + trail * 0.09f + Vector3.up * 0.004f, Vector3.up, c, 0.12f, new Color(1f, 1f, 1f, 0.85f));
                        if (Chance(3f + 14f * k, dt)) Fx.Splash(p + Vector3.up * 0.02f + Random.insideUnitSphere * 0.08f, Vector3.up, 1);
                        if (spd > 0.4f && glintCd <= 0f)
                        {
                            glintCd = Random.Range(0.35f, 0.8f);
                            Fx.Glint(p + trail * 0.24f + Vector3.up * 0.02f, 0.11f);
                        }
                        break;
                    }
            }
            Fx.Scale = was;
            Fx.On = null;
        }

        static int Count(float perSecond, float dt)
        {
            float x = perSecond * dt;
            int n = Mathf.FloorToInt(x);
            return n + (Random.value < x - n ? 1 : 0);
        }

        /// <summary>Where the jet of the pressure washer hits: mist, foam, drops running off; after a while a small rainbow.</summary>
        public static void Impact(Vector3 p, Vector3 n, bool strong, float held, float dt, DirtSurface on = null)
        {
            Fx.On = on;
            Fx.Mist(p + n * 0.05f, n, Count(strong ? 16f : 5f, dt));
            int c = Count(strong ? 26f : 9f, dt);
            if (c > 0) Fx.Splash(p, n, c);
            if (Chance(strong ? 12f : 5f, dt)) Fx.Run(p + Vector3.ProjectOnPlane(Random.insideUnitSphere, n) * 0.1f, n);
            if (strong && Mathf.Abs(n.y) < 0.6f && Chance(18f, dt)) Fx.Suds(p, n, 1, 0.12f, new Color(1f, 1f, 1f, 0.8f));
            if (strong && held > 1.4f && Mathf.Repeat(held - 1.4f, 2.6f) < dt) Fx.Rainbow(p + n * 0.12f + Vector3.up * 0.2f, 0.8f);
            Fx.On = null;
        }

        /// <summary>The path of a filling jet from a nozzle into an open tank: over the rim and down onto the water.</summary>
        public static void IntoTank(TankView tv, Vector3 from, Vector3 aim, out Vector3 over, out Vector3 water)
        {
            var a = tv.WorldToLocal(aim);
            var u = tv.WorldToLocal(from);
            float hx = tv.Inner.x * 0.5f, hz = tv.Inner.z * 0.5f, rim = tv.glassBottom + tv.Inner.y;
            bool front = Mathf.Abs(u.z) / hz >= Mathf.Abs(u.x) / hx; // the side the player stands at
            var w = front ? new Vector3(Mathf.Clamp(a.x, -hx * 0.7f, hx * 0.7f), 0, Mathf.Sign(u.z) * hz * 0.25f)
                : new Vector3(Mathf.Sign(u.x) * hx * 0.3f, 0, Mathf.Clamp(a.z, -hz * 0.6f, hz * 0.6f));
            w.y = Mathf.Max(tv.WaterTopLocal, tv.baseY + 0.02f);
            // (into the pool, not over the frogs)
            if (tv.Viv) { w = tv.PoolDeep; w.y = Mathf.Max(tv.PoolTopLocal, tv.BedY(w.x, w.z) + 0.01f); }
            var o = front ? new Vector3(w.x, rim, Mathf.Sign(u.z) * hz) : new Vector3(Mathf.Sign(u.x) * hx, rim, w.z);
            water = tv.LocalToWorld(w);
            over = tv.LocalToWorld(o) + Vector3.up * 0.16f;
        }
    }

    /// <summary>A jet of water from a nozzle: a white core in a blue sheath, streaks racing along it. Call <see cref="Set"/> every
    /// frame it runs; it dries up by itself.</summary>
    public class Jet : MonoBehaviour
    {
        const int N = 14;
        LineRenderer core, sheath;
        Material mc, ms;
        float power;
        int frame = -10;
        Vector3 from, mid, to;
        float width, spread, flow;
        static readonly Vector3[] pts = new Vector3[N];

        public static Jet Create(Transform parent)
        {
            var g = new GameObject("Jet");
            g.transform.SetParent(parent, false);
            var j = g.AddComponent<Jet>();
            j.sheath = j.Line("Sheath", new Color(0.55f, 0.84f, 1f, 0.6f), out j.ms, 0);
            j.core = j.Line("Core", new Color(1f, 1f, 1f, 0.95f), out j.mc, 1);
            return j;
        }

        LineRenderer Line(string n, Color c, out Material m, int order)
        {
            var g = new GameObject(n);
            g.transform.SetParent(transform, false);
            var l = g.AddComponent<LineRenderer>();
            m = new Material(Mats.Particle(Tex.Stream, false)) { name = "Jet" + n };
            m.SetColor(Mats._BaseColor, c);
            l.sharedMaterial = m;
            l.positionCount = N;
            l.useWorldSpace = true;
            l.textureMode = LineTextureMode.Tile;
            l.numCapVertices = 3;
            l.numCornerVertices = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.sortingOrder = order;
            l.enabled = false;
            return l;
        }

        void OnDestroy()
        {
            if (mc != null) Destroy(mc);
            if (ms != null) Destroy(ms);
        }

        /// <summary>a → c through the bend b (b in the middle = straight). w0 at the nozzle, w1 at the far end, speed in m/s.</summary>
        public void Set(Vector3 a, Vector3 b, Vector3 c, float w0, float w1, float speed)
        {
            from = a;
            mid = b;
            to = c;
            width = w0;
            spread = w1;
            flow = speed;
            frame = Time.frameCount;
        }

        void LateUpdate()
        {
            bool on = Time.frameCount - frame <= 1;
            power = Mathf.MoveTowards(power, on ? 1f : 0f, Time.deltaTime * (on ? 9f : 7f));
            bool show = power > 0.01f;
            if (core.enabled != show) core.enabled = sheath.enabled = show;
            if (!show) return;
            float t = Time.time, len = (mid - from).magnitude + (to - mid).magnitude;
            // the jet shoots out when it starts, and drops off when it stops
            float a0 = on ? 0f : 1f - power, a1 = on ? power : 1f;
            var side = Vector3.Cross(to - from, Vector3.up).normalized;
            for (int i = 0; i < N; i++)
            {
                float u = Mathf.Lerp(a0, a1, i / (N - 1f));
                var p = Vector3.Lerp(Vector3.Lerp(from, mid, u), Vector3.Lerp(mid, to, u), u);
                float wob = u * u * Mathf.Min(0.05f, len * 0.012f);
                p += side * (Mathf.PerlinNoise(t * 9f + u * 3f, 0.3f) - 0.5f) * wob
                    + Vector3.up * (Mathf.PerlinNoise(0.7f, t * 8f + u * 3f) - 0.5f) * wob;
                pts[i] = p;
            }
            core.SetPositions(pts);
            sheath.SetPositions(pts);
            core.startWidth = width * 0.55f;
            core.endWidth = spread * 0.45f;
            sheath.startWidth = width;
            sheath.endWidth = spread;
            float off = -t * flow;
            mc.SetTextureScale(Mats._BaseMap, new Vector2(1.6f, 1f));
            mc.SetTextureOffset(Mats._BaseMap, new Vector2(Mathf.Repeat(off * 1.6f, 1f), 0));
            ms.SetTextureScale(Mats._BaseMap, new Vector2(1.1f, 1f));
            ms.SetTextureOffset(Mats._BaseMap, new Vector2(Mathf.Repeat(off * 0.9f, 1f), 0));
        }
    }
}
