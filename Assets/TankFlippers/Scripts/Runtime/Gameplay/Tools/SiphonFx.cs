using UnityEngine;

namespace TF
{
    /// <summary>What you see and hear of the siphon: every squeeze of the bulb sends a gulp of water up the hose, a bit further each time,
    /// and
    /// with the third one it shoots through. The same for your own siphon and for a co-op player's.</summary>
    public sealed class SiphonFx
    {
        /// <summary>How far the water stands in the hose (0..1).</summary>
        public float Fill { get; private set; }
        /// <summary>The first water reached the bulb this frame / a gulp passes through it.</summary>
        public bool Arrived { get; private set; }
        public bool Gulp { get; private set; }

        float want, slug = -1f, gulpT, suckT, spitT;
        bool flow;

        public void Reset()
        {
            Fill = want = 0;
            slug = -1f;
            flow = Arrived = Gulp = false;
        }

        /// <summary>One squeeze, the n-th (1..3). `intake` = the strainer in the water, `top` = the water's surface above it.</summary>
        public void Squeeze(int n, Vector3 intake, Vector3 top)
        {
            want = n >= 3 ? 1f : n == 2 ? 0.76f : 0.42f;
            slug = Mathf.Max(0f, Fill - 0.35f);
            suckT = 0.3f;
            // the air in the bulb goes out at the bottom, and up it comes
            Fx.Bubbles(intake + Vector3.up * 0.03f, 5 + 5 * n);
            Fx.Ring(top, 0.1f + 0.06f * n);
            Sfx.At(SfxId.Pump, intake, 0.35f, 0.8f + n * 0.13f);
            Sfx.At(SfxId.Bubble, intake, 0.4f, 0.5f + n * 0.12f);
        }

        /// <summary>The hose is pinched, or the tank is empty: what is in it runs back.</summary>
        public void Stop(Vector3 intake)
        {
            if (flow || Fill > 0.2f)
            {
                Sfx.At(SfxId.Bubble, intake, 0.45f, 0.45f);
                Fx.Bubbles(intake + Vector3.up * 0.03f, 9);
            }
            want = 0;
            slug = -1f;
            flow = false;
        }

        public void Step(WorldTool wt, Vector3 intake, Vector3 top, bool flowing, float level, float dt)
        {
            Arrived = Gulp = false;
            if (slug >= 0)
            {
                slug += dt * 2.7f;
                Fill = Mathf.Max(Fill, Mathf.Min(slug, want));
                if (slug >= want)
                {
                    slug = -1f;
                    Arrived = want >= 1f && !flow;
                    if (Arrived) flow = true;
                }
            }
            else if (!flow) Fill = Mathf.MoveTowards(Fill, Mathf.Max(0, want - 0.14f), dt * 0.16f); // it slips back until the next squeeze
            if (suckT > 0)
            {
                suckT -= dt;
                Fx.Suck(intake + Vector3.up * 0.02f, Vector3.up, 0.13f, new Color(0.6f, 0.78f, 0.86f), new Color(0.9f, 0.97f, 1f), 1);
            }
            if (flowing && flow)
            {
                Fill = 1f;
                gulpT -= dt;
                if (gulpT <= 0)
                {
                    gulpT = 0.42f;
                    Gulp = true;
                }
                if (level < 0.12f)
                {
                    // the last of it: it slurps air
                    spitT -= dt;
                    if (spitT <= 0)
                    {
                        spitT = Random.Range(0.12f, 0.3f);
                        Fx.Bubbles(intake + Vector3.up * 0.02f, 3);
                        Sfx.At(SfxId.Bubble, intake, 0.35f, Random.Range(0.6f, 1.3f));
                        if (level > 0.02f) Fx.Ring(top, 0.12f);
                    }
                }
            }
            wt.Water(Fill, slug);
        }
    }
}
