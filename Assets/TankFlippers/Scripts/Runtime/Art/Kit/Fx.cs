using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>Particle effects built in code (pooled one-shot emitters + persistent systems).</summary>
    public static class Fx
    {
        static ParticleSystem sparkle, splash, foam, bubble, dust, spray, smoke, whiff, hearts, coins, drip, suds, run, ring, bits, suck, glint,
            mist, rainbow;
        static Transform root;

        static ParticleSystem Make(string name, Texture2D tex, bool additive, Transform parent, bool worldSpace = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = 600;
            var em = ps.emission;
            em.rateOverTime = 0;
            var sh = ps.shape;
            sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mats.Particle(tex, additive);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = -10;
            return ps;
        }

        public static void Init()
        {
            if (root != null) return;
            root = new GameObject("FX").transform;
            Object.DontDestroyOnLoad(root.gameObject);

            sparkle = Make("Sparkle", Tex.Sparkle, true, root);
            {
                var m = sparkle.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 0.8f), new Color(0.7f, 1f, 1f));
                m.gravityModifier = -0.05f;
                m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            }
            SizeOverLife(sparkle, 1f, 0f);

            splash = Make("Splash", Tex.SoftCircle, false, root);
            {
                var m = splash.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
                m.startColor = new Color(0.75f, 0.95f, 1f, 0.85f);
                m.gravityModifier = 1.2f;
            }
            SizeOverLife(splash, 1f, 0.4f);

            foam = Make("Foam", Tex.Bubble, false, root);
            {
                var m = foam.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.4f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.05f);
                m.startColor = new Color(1f, 1f, 1f, 0.9f);
                m.gravityModifier = 0.15f;
            }
            SizeOverLife(foam, 1f, 0.2f);

            bubble = Make("Bubble", Tex.Bubble, false, root);
            {
                var m = bubble.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.025f);
                m.startColor = new Color(0.9f, 1f, 1f, 0.9f);
                m.gravityModifier = -0.12f;
            }

            dust = Make("Dust", Tex.SoftCircle, false, root);
            {
                var m = dust.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.5f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
                m.startColor = new Color(0.45f, 0.55f, 0.25f, 0.7f);
                m.gravityModifier = 0.3f;
            }
            SizeOverLife(dust, 0.6f, 1.2f);
            ColorOverLife(dust);

            spray = Make("Spray", Tex.SoftCircle, false, root);
            {
                var m = spray.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
                m.startColor = new Color(0.8f, 0.95f, 1f, 0.7f);
                m.gravityModifier = 0.6f;
            }
            SizeOverLife(spray, 0.6f, 1.8f);
            ColorOverLife(spray);

            smoke = Make("Smoke", Tex.SoftCircle, false, root);
            {
                var m = smoke.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                m.startColor = new Color(0.25f, 0.25f, 0.25f, 0.5f);
                m.gravityModifier = -0.08f;
            }
            SizeOverLife(smoke, 0.5f, 2f);
            ColorOverLife(smoke);

            whiff = Make("Whiff", Tex.SoftCircle, false, root);
            SizeOverLife(whiff, 0.6f, 2.2f);
            ColorOverLife(whiff);

            hearts = Make("Stars", Tex.Sparkle, true, root);
            {
                var m = hearts.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.4f, 0.7f));
                m.gravityModifier = 0.5f;
                m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            }
            SizeOverLife(hearts, 1f, 0f);

            coins = Make("Coins", Tex.HardCircle, false, root);
            {
                var m = coins.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
                m.startColor = new Color(1f, 0.82f, 0.2f);
                m.gravityModifier = 1.4f;
            }

            drip = Make("Drip", Tex.SoftCircle, false, root);
            {
                var m = drip.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.6f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.025f);
                m.startColor = new Color(0.4f, 0.55f, 0.2f, 0.9f);
                m.gravityModifier = 1f;
            }
            InitTools();
        }

        static ParticleSystem.MinMaxCurve MM(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);

        static void SizeCurve(ParticleSystem ps, params float[] tv)
        {
            var k = new Keyframe[tv.Length / 2];
            for (int i = 0; i < k.Length; i++) k[i] = new Keyframe(tv[i * 2], tv[i * 2 + 1]);
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(k));
        }

        static void AlphaCurve(ParticleSystem ps, params float[] tv)
        {
            var k = new GradientAlphaKey[tv.Length / 2];
            for (int i = 0; i < k.Length; i++) k[i] = new GradientAlphaKey(tv[i * 2 + 1], tv[i * 2]);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, k);
            var c = ps.colorOverLifetime;
            c.enabled = true;
            c.color = g;
        }

        /// <summary>The effects of the hand tools at work.</summary>
        static void InitTools()
        {
            suds = Make("Suds", Tex.Sud, false, root);
            {
                var m = suds.main;
                m.startLifetime = MM(0.9f, 2.3f);
                m.startSpeed = MM(0.004f, 0.02f);
                m.startSize = MM(0.008f, 0.027f);
                m.startRotation = MM(-0.4f, 0.4f);
            }
            SizeCurve(suds, 0, 0.2f, 0.12f, 1f, 0.86f, 0.92f, 0.95f, 1.2f, 1, 0f);

            run = Make("Run", Tex.SoftCircle, false, root);
            {
                var m = run.main;
                m.startLifetime = MM(0.7f, 1.3f);
                m.startSpeed = MM(0.08f, 0.26f);
                m.startSize = MM(0.008f, 0.014f);
                m.startColor = new Color(0.86f, 0.96f, 1f, 0.9f);
                m.gravityModifier = 0.012f;
            }
            {
                var r = run.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 3.2f;
                r.velocityScale = 0.12f;
            }
            AlphaCurve(run, 0, 0f, 0.1f, 1f, 0.7f, 0.8f, 1, 0f);

            ring = Make("Ring", Tex.Ring, false, root);
            {
                var m = ring.main;
                m.startLifetime = MM(0.9f, 1.2f);
                m.startSpeed = MM(0, 0);
                m.startSize = MM(0.2f, 0.2f);
                m.startColor = new Color(1f, 1f, 1f, 0.75f);
            }
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            SizeCurve(ring, 0, 0.12f, 0.35f, 0.62f, 1, 1f);
            AlphaCurve(ring, 0, 0.9f, 0.4f, 0.55f, 1, 0f);

            bits = Make("Bits", Tex.HardCircle, false, root);
            {
                var m = bits.main;
                m.startLifetime = MM(0.9f, 2.1f);
                m.startSpeed = MM(0.03f, 0.16f);
                m.startSize = MM(0.004f, 0.0105f);
                m.gravityModifier = 0.006f;
            }
            {
                var no = bits.noise;
                no.enabled = true;
                no.strength = 0.05f;
                no.frequency = 1.4f;
                var lim = bits.limitVelocityOverLifetime;
                lim.enabled = true;
                lim.limit = 0.05f;
                lim.dampen = 0.08f;
            }
            AlphaCurve(bits, 0, 1f, 0.65f, 0.9f, 1, 0f);

            suck = Make("Suck", Tex.HardCircle, false, root);
            {
                var m = suck.main;
                m.startLifetime = MM(0.3f, 0.3f);
                m.startSpeed = MM(0, 0);
                m.startSize = MM(0.005f, 0.012f);
            }
            SizeCurve(suck, 0, 0.3f, 0.25f, 1f, 1, 0.55f);

            glint = Make("Glint", Tex.Sparkle, true, root);
            {
                var m = glint.main;
                m.startLifetime = MM(0.4f, 0.6f);
                m.startSpeed = MM(0, 0);
                m.startSize = MM(0.1f, 0.19f);
                m.startColor = new Color(1f, 1f, 0.94f, 1f);
                m.startRotation = MM(-0.3f, 0.3f);
            }
            {
                var ro = glint.rotationOverLifetime;
                ro.enabled = true;
                ro.z = MM(0.6f, 1.5f);
            }
            SizeCurve(glint, 0, 0f, 0.35f, 1f, 1, 0f);

            mist = Make("Mist", Tex.SoftCircle, false, root);
            {
                var m = mist.main;
                m.startLifetime = MM(0.45f, 0.95f);
                m.startSpeed = MM(0.25f, 0.9f);
                m.startSize = MM(0.1f, 0.26f);
                m.startColor = new Color(0.94f, 0.99f, 1f, 0.5f);
                m.gravityModifier = 0.04f;
            }
            SizeOverLife(mist, 0.5f, 1.9f);
            AlphaCurve(mist, 0, 0f, 0.15f, 1f, 1, 0f);

            rainbow = Make("Rainbow", Tex.Rainbow, false, root);
            {
                var m = rainbow.main;
                m.startLifetime = MM(1.7f, 1.7f);
                m.startSpeed = MM(0, 0);
                m.startSize = MM(0.75f, 0.75f);
                m.startColor = new Color(1f, 1f, 1f, 0.62f);
            }
            AlphaCurve(rainbow, 0, 0f, 0.3f, 1f, 0.7f, 1f, 1, 0f);
        }

        static void SizeOverLife(ParticleSystem ps, float a, float b)
        {
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, a, 1, b));
        }

        static void ColorOverLife(ParticleSystem ps)
        {
            var c = ps.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0, 1) });
            c.color = g;
        }

        /// <summary>Size and speed of the next bursts (a shrunk player sees tiny bubbles and crumbs). Reset it after.</summary>
        public static float Scale = 1f;

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 dir, int count, float spread, Color? col = null)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams();
            var main = ps.main;
            for (int i = 0; i < count; i++)
            {
                ep.position = pos + Random.insideUnitSphere * 0.01f * Scale;
                Vector3 d = (dir + Random.insideUnitSphere * spread).normalized;
                float sp = Random.Range(main.startSpeed.constantMin, main.startSpeed.constantMax);
                ep.velocity = d * sp * Scale;
                if (Scale != 1f) ep.startSize = Random.Range(main.startSize.constantMin, main.startSize.constantMax) * Scale;
                if (col.HasValue) ep.startColor = col.Value;
                ps.Emit(ep, 1);
            }
        }

        public static void Sparkle(Vector3 p, int n = 8) { Init(); Emit(sparkle, p, Vector3.up, n, 1f); }
        public static void Splash(Vector3 p, Vector3 dir, int n = 14) { Init(); Emit(splash, p, dir, n, 0.7f); }
        public static void Foam(Vector3 p, Vector3 n, int c = 4) { Init(); Emit(foam, p, n, c, 1f); }
        public static void Bubbles(Vector3 p, int n = 5) { Init(); Emit(bubble, p, Vector3.up, n, 0.5f); }
        public static void Dust(Vector3 p, Vector3 n, Color c, int k = 4) { Init(); Emit(dust, p, n, k, 0.9f, c); }
        public static void Spray(Vector3 p, Vector3 dir, int n = 3) { Init(); Emit(spray, p, dir, n, 0.06f); }
        public static void Smoke(Vector3 p, int n = 1) { Init(); Emit(smoke, p, Vector3.up, n, 0.3f); }
        public static void Stars(Vector3 p, int n = 12) { Init(); Emit(hearts, p, Vector3.up, n, 1f); }
        public static void Coins(Vector3 p, int n = 12) { Init(); Emit(coins, p, Vector3.up, n, 0.6f); }
        public static void Drip(Vector3 p, Color c, int n = 2) { Init(); Emit(drip, p, Vector3.down, n, 0.4f, c); }

        static ParticleSystem.EmitParams one;
        static void Put(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, Color? col = null, float life = -1f)
        {
            one = new ParticleSystem.EmitParams { position = pos, velocity = vel };
            var m = ps.main;
            one.startSize = (size > 0 ? size : Random.Range(m.startSize.constantMin, m.startSize.constantMax)) * Scale;
            if (life > 0) one.startLifetime = life;
            if (col.HasValue) one.startColor = col.Value;
            ps.Emit(one, 1);
        }

        /// <summary>While set, suds, drops and glints only appear on this pane (none hang in the air past its edge).</summary>
        public static DirtSurface On;
        static bool Off(Vector3 p, float margin) => On != null && !On.Covers(p, margin);

        /// <summary>Soap suds that cling to a surface (n = its normal), slide down it slowly and pop.</summary>
        public static void Suds(Vector3 p, Vector3 n, int k, float spread, Color tint)
        {
            Init();
            var down = Vector3.ProjectOnPlane(Vector3.down, n);
            for (int i = 0; i < k; i++)
            {
                var o = Vector3.ProjectOnPlane(Random.insideUnitSphere, n) * spread * Scale;
                if (Off(p + o, 0.012f)) continue;
                Put(suds, p + o + n * 0.004f * Scale,
                    (down * Random.Range(0.006f, 0.05f) + Vector3.ProjectOnPlane(Random.insideUnitSphere, n) * 0.008f) * Scale, -1f, tint);
            }
        }

        /// <summary>A drop running down a pane.</summary>
        public static void Run(Vector3 p, Vector3 n, Color? c = null)
        {
            Init();
            if (Off(p, 0.01f)) return;
            var d = Vector3.ProjectOnPlane(Vector3.down, n);
            Put(run, p + n * 0.003f * Scale, d * Random.Range(0.08f, 0.26f) * Scale, -1f, c);
        }

        /// <summary>A ripple on a water surface.</summary>
        public static void Ring(Vector3 p, float size)
        {
            Init();
            Put(ring, p + Vector3.up * 0.004f, Vector3.zero, size);
        }

        /// <summary>Flakes and crumbs that swirl off and sink slowly (in water).</summary>
        public static void Bits(Vector3 p, Vector3 dir, Color a, Color b, int k)
        {
            Init();
            for (int i = 0; i < k; i++)
                Put(bits, p + Random.insideUnitSphere * 0.02f * Scale,
                    (dir * Random.Range(0.3f, 1f) + Random.insideUnitSphere) * Random.Range(0.04f, 0.16f) * Scale, -1f,
                    Color.Lerp(a, b, Random.value));
        }

        /// <summary>Dirt drawn into a nozzle at p from all around (up = the open side).</summary>
        public static void Suck(Vector3 p, Vector3 up, float radius, Color a, Color b, int k)
        {
            Init();
            for (int i = 0; i < k; i++)
            {
                var o = Vector3.ProjectOnPlane(Random.onUnitSphere, up).normalized * radius * Random.Range(0.6f, 1f) * Scale
                    + up * Random.Range(0.004f, 0.03f) * Scale;
                float life = Random.Range(0.18f, 0.34f);
                Put(suck, p + o, -o / life, -1f, Color.Lerp(a, b, Random.value), life);
            }
        }

        /// <summary>One bright star: this spot is clean now.</summary>
        public static void Glint(Vector3 p, float size = -1f)
        {
            Init();
            if (Off(p, 0.02f)) return;
            Put(glint, p, Vector3.zero, size);
        }

        public static void Mist(Vector3 p, Vector3 dir, int k = 1)
        {
            Init();
            for (int i = 0; i < k; i++) Put(mist, p, (dir + Random.insideUnitSphere * 0.8f) * Random.Range(0.25f, 0.8f) * Scale, -1f);
        }

        /// <summary>A little green cloud rising from something that smells.</summary>
        public static void Whiff(Vector3 p)
        {
            Init();
            var drift = new Vector3(Random.Range(-0.012f, 0.012f), Random.Range(0.045f, 0.07f), Random.Range(-0.012f, 0.012f));
            Put(whiff, p, drift, Random.Range(0.016f, 0.024f), new Color(0.66f, 0.9f, 0.25f, 0.75f), Random.Range(1.1f, 1.6f));
        }

        public static void Rainbow(Vector3 p, float size) { Init(); Put(rainbow, p, Vector3.up * 0.03f, size); }

        /// <summary>Persistent bubble column (air stone). Toggle with emission.enabled.</summary>
        public static ParticleSystem MakeBubbles(Transform parent, Vector3 localPos, float height)
        {
            var ps = Make("AirBubbles", Tex.Bubble, false, parent, true);
            ps.transform.localPosition = localPos;
            var m = ps.main;
            m.startLifetime = Mathf.Max(0.4f, height / 0.25f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.018f);
            m.startColor = new Color(0.9f, 1f, 1f, 0.85f);
            m.maxParticles = 200;
            m.playOnAwake = true;
            var em = ps.emission;
            em.rateOverTime = 22;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 6;
            sh.radius = 0.01f;
            sh.rotation = new Vector3(-90, 0, 0);
            var no = ps.noise;
            no.enabled = true;
            no.strength = 0.08f;
            no.frequency = 1.5f;
            ps.Play();
            return ps;
        }
    }
}
