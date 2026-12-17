using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>Particle effects built in code (pooled one-shot emitters + persistent systems).</summary>
    public static class Fx
    {
        static ParticleSystem sparkle, splash, foam, bubble, dust, spray, smoke, hearts, stars, coins, drip;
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
            var em = ps.emission; em.rateOverTime = 0;
            var sh = ps.shape; sh.enabled = false;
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
            { var m = sparkle.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f); m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 0.8f), new Color(0.7f, 1f, 1f)); m.gravityModifier = -0.05f; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); }
            SizeOverLife(sparkle, 1f, 0f);

            splash = Make("Splash", Tex.SoftCircle, false, root);
            { var m = splash.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f); m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f); m.startColor = new Color(0.75f, 0.95f, 1f, 0.85f); m.gravityModifier = 1.2f; }
            SizeOverLife(splash, 1f, 0.4f);

            foam = Make("Foam", Tex.Bubble, false, root);
            { var m = foam.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.4f); m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.05f); m.startColor = new Color(1f, 1f, 1f, 0.9f); m.gravityModifier = 0.15f; }
            SizeOverLife(foam, 1f, 0.2f);

            bubble = Make("Bubble", Tex.Bubble, false, root);
            { var m = bubble.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f); m.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.025f); m.startColor = new Color(0.9f, 1f, 1f, 0.9f); m.gravityModifier = -0.12f; }

            dust = Make("Dust", Tex.SoftCircle, false, root);
            { var m = dust.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.5f); m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f); m.startColor = new Color(0.45f, 0.55f, 0.25f, 0.7f); m.gravityModifier = 0.3f; }
            SizeOverLife(dust, 0.6f, 1.2f);
            ColorOverLife(dust);

            spray = Make("Spray", Tex.SoftCircle, false, root);
            { var m = spray.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f); m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f); m.startColor = new Color(0.8f, 0.95f, 1f, 0.7f); m.gravityModifier = 0.6f; }
            SizeOverLife(spray, 0.6f, 1.8f);
            ColorOverLife(spray);

            smoke = Make("Smoke", Tex.SoftCircle, false, root);
            { var m = smoke.main; m.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f); m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f); m.startColor = new Color(0.25f, 0.25f, 0.25f, 0.5f); m.gravityModifier = -0.08f; }
            SizeOverLife(smoke, 0.5f, 2f);
            ColorOverLife(smoke);

            hearts = Make("Stars", Tex.Sparkle, true, root);
            { var m = hearts.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f); m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f); m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.4f, 0.7f)); m.gravityModifier = 0.5f; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); }
            SizeOverLife(hearts, 1f, 0f);

            coins = Make("Coins", Tex.HardCircle, false, root);
            { var m = coins.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f); m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f); m.startColor = new Color(1f, 0.82f, 0.2f); m.gravityModifier = 1.4f; }

            drip = Make("Drip", Tex.SoftCircle, false, root);
            { var m = drip.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.6f); m.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.025f); m.startColor = new Color(0.4f, 0.55f, 0.2f, 0.9f); m.gravityModifier = 1f; }
        }

        static void SizeOverLife(ParticleSystem ps, float a, float b)
        {
            var s = ps.sizeOverLifetime; s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, a, 1, b));
        }

        static void ColorOverLife(ParticleSystem ps)
        {
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0, 1) });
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
            var em = ps.emission; em.rateOverTime = 22;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6; sh.radius = 0.01f;
            sh.rotation = new Vector3(-90, 0, 0);
            var no = ps.noise; no.enabled = true; no.strength = 0.08f; no.frequency = 1.5f;
            ps.Play();
            return ps;
        }
    }
}
