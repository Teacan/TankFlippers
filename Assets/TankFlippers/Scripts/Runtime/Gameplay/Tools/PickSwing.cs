using UnityEngine;

namespace TF
{
    /// <summary>How the tiny pickaxe swings: far too far back, trembling at the top, WHAM, stuck and humming like a ruler on the edge of a
    /// table, yanked out. Every other swing is shown off: twirled in the fingers, or thrown up, a somersault, caught again.</summary>
    public static class PickSwing
    {
        /// <summary>Seconds a swing takes, the damage it does, and where in the swing (0..1) it is held up,
        /// comes down and comes loose.</summary>
        public const float Time = 0.7f, Damage = 0.7f, Top = 0.42f, Loose = 0.84f;

        public struct Pose
        {
            /// <summary>Added to the hand: position, angles, stretch.</summary>
            public Vector3 pos, rot, scale;
            /// <summary>What the pick does on its own while the hand stays where it is: up in the air, spun.</summary>
            public Vector3 toss;
            public Quaternion spin;
            /// <summary>How far the fingers let go (0..1).</summary>
            public float open;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }

        /// <summary>`ph` 0..1 through the swing (0 = at rest), `n` = how many swings there were.</summary>
        public static Pose At(float ph, int n)
        {
            const float hit = PlayerTools.PickHit;
            var o = new Pose { scale = Vector3.one, spin = Quaternion.identity };
            if (ph <= 0f) return o;
            var up = new Vector3(0.05f, 0.1f, -0.09f);
            var down = new Vector3(-0.07f, -0.07f, 0.17f);
            const float back = -118f, front = 86f;
            if (ph < Top)
            {
                // back over the shoulder, further than any shoulder goes
                float k = Smooth(ph / (Top * 0.72f)), over = Mathf.Sin(Mathf.Clamp01(ph / Top) * Mathf.PI) * 0.14f;
                o.rot.x = back * (k + over);
                o.rot.z = -16f * k;
                o.pos = up * (k + over);
                // up there it can hardly wait
                float shake = Mathf.Clamp01((ph - Top * 0.6f) / (Top * 0.4f));
                o.rot.x += Mathf.Sin(ph * 260f) * 5f * shake;
                o.pos.x += Mathf.Sin(ph * 310f) * 0.005f * shake;
                o.scale = new Vector3(1f + 0.12f * shake, 1f - 0.16f * shake, 1f + 0.12f * shake);
                float u = Mathf.Clamp01((ph - 0.03f) / (Top * 0.82f));
                if (n % 3 == 1)
                {
                    o.spin = Quaternion.Euler(0, 720f * Smooth(u), 0);
                    o.open = Mathf.Sin(u * Mathf.PI) * 0.5f;
                }
                else if (n % 3 == 2)
                {
                    o.spin = Quaternion.Euler(-360f * u, 0, 0);
                    o.toss = Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.15f);
                    o.open = Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 1.6f);
                }
            }
            else if (ph < hit)
            {
                float k = (ph - Top) / (hit - Top);
                k *= k;
                o.rot.x = Mathf.Lerp(back, front, k);
                o.rot.z = Mathf.Lerp(-16f, 8f, k);
                o.pos = Vector3.Lerp(up, down, k);
                o.scale = new Vector3(0.88f, 1f + 0.34f * Mathf.Sin(k * Mathf.PI), 0.88f);
            }
            else if (ph < Loose)
            {
                // stuck: doiiing
                float k = (ph - hit) / (Loose - hit), hum = Mathf.Exp(-k * 3.2f);
                o.rot = new Vector3(front + Mathf.Sin(k * 46f) * 15f * hum, 0, 8f + Mathf.Sin(k * 38f) * 13f * hum);
                o.pos = down + new Vector3(Mathf.Sin(k * 38f) * 0.012f, 0, Mathf.Sin(k * 46f) * 0.012f) * hum;
                float sq = Mathf.Cos(k * 30f) * 0.26f * hum;
                o.scale = new Vector3(1f + sq, 1f - sq, 1f + sq);
            }
            else
            {
                // out it comes, with a jerk
                float k = (ph - Loose) / (1f - Loose), e = Smooth(k);
                o.rot = new Vector3(Mathf.Lerp(front, 0, e), 0, Mathf.Lerp(8f, 0, e) + Mathf.Sin(k * Mathf.PI) * 20f);
                o.pos = Vector3.Lerp(down, Vector3.zero, e) + new Vector3(0.02f, 0.02f, -0.07f) * Mathf.Sin(k * Mathf.PI);
            }
            return o;
        }
    }
}
