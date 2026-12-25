using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Springy bits on a character (beard, mohawk, gills, tails, tentacles, pom-poms): every bone's tip chases its
    /// rest position on a spring and drags behind when the body moves. Works at any scale (shrunk players).</summary>
    [DefaultExecutionOrder(60)] // after CharRig has posed the body
    public class CharJiggle : MonoBehaviour
    {
        class Bone
        {
            public Transform t;
            public Quaternion rest;
            public Vector3 tip;
            public float k, d, max, sway, freq, phase;
            public Vector3 pos, vel, lastTarget;
            public bool init, hangs;
        }

        readonly List<Bone> bones = new List<Bone>();

        /// <summary>tip = where the end of the part is in the bone's own space. sway = idle waving in degrees. hangs = it hangs down as the
        /// figure stands, whatever the limb it is on does (a bag on an arm).</summary>
        public void Add(Transform t, Vector3 tip, float stiff = 110f, float damp = 9f, float maxDeg = 35f, float sway = 0f,
            float freq = 1.5f, float phase = 0f, bool hangs = false)
        {
            bones.Add(new Bone { t = t, rest = t.localRotation, tip = tip, k = stiff, d = damp, max = maxDeg, sway = sway, freq = freq,
                phase = phase, hangs = hangs });
        }

        void OnEnable()
        {
            foreach (var b in bones) b.init = false;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0) return;
            int n = dt > 0.034f ? 3 : dt > 0.017f ? 2 : 1;
            float h = dt / n, now = Time.time, sc = transform.lossyScale.x;
            foreach (var b in bones)
            {
                if (b.t == null) continue;
                var q = b.rest;
                if (b.sway > 0)
                    q *= Quaternion.Euler(Mathf.Sin(now * b.freq + b.phase) * b.sway, 0,
                        Mathf.Cos(now * b.freq * 0.77f + b.phase * 1.7f) * b.sway);
                var restRot = (b.hangs ? transform : b.t.parent).rotation * q;
                var restDir = restRot * b.tip;
                float len = b.tip.magnitude * sc;
                var pivot = b.t.position;
                var target = pivot + restDir * sc;
                if (!b.init || (target - b.lastTarget).sqrMagnitude > sc * sc)
                {
                    b.pos = target;
                    b.vel = Vector3.zero;
                    b.lastTarget = target;
                    b.init = true;
                }
                var tv = (target - b.lastTarget) / dt;
                b.lastTarget = target;
                for (int i = 0; i < n; i++)
                {
                    // damped against most of the body's own motion: a little drag stays, so things trail behind
                    b.vel += ((target - b.pos) * b.k - (b.vel - tv * 0.8f) * b.d) * h;
                    b.pos += b.vel * h;
                }
                var dir = b.pos - pivot;
                dir = dir.sqrMagnitude > 1e-10f ? dir.normalized : restDir.normalized;
                float ang = Vector3.Angle(restDir, dir);
                if (ang > b.max)
                {
                    dir = Vector3.Slerp(restDir.normalized, dir, b.max / ang);
                    b.vel = Vector3.Lerp(b.vel, tv, 0.5f);
                }
                b.pos = pivot + dir * len;
                b.t.rotation = Quaternion.FromToRotation(restDir, dir) * restRot;
            }
        }
    }

    /// <summary>Cartoon eyes: pupils that look around, lids that blink and carry the mood (sleepy, smug, wide awake).</summary>
    public class HeroFace : MonoBehaviour
    {
        public Transform[] pupils = new Transform[2], lids = new Transform[2]; // left (-x), right (+x)
        public float[] lidOpen = { -40f, -40f };   // lid angle at rest: 0 = half shut, -90 = gone
        public float[] lidRoll = { 0f, 0f };
        public float[] cross = { 0f, 0f };         // resting yaw of each pupil (googly)
        public float gaze = 1f;
        float blinkT = 1.5f, glanceT = 1f;
        Vector2 glance, cur;

        /// <summary>look = where to look relative to the head (yaw, pitch in degrees).</summary>
        public void Tick(float dt, int expr, bool hasLook, Vector2 look)
        {
            blinkT -= dt;
            float shut = blinkT < 0.17f ? Mathf.Sin(Mathf.Clamp01(blinkT / 0.17f) * Mathf.PI) : 0f;
            if (blinkT < 0) blinkT = Random.value < 0.2f ? 0.3f : 1.6f + Random.value * 3.6f; // sometimes a double blink
            glanceT -= dt;
            if (glanceT < 0)
            {
                glanceT = 0.5f + Random.value * 2.4f;
                glance = Random.value < 0.45f ? Vector2.zero : new Vector2(Random.Range(-24f, 24f), Random.Range(-10f, 12f));
            }
            var want = hasLook ? new Vector2(Mathf.Clamp(look.x, -26f, 26f), Mathf.Clamp(look.y, -18f, 18f)) + glance * 0.25f : glance;
            cur = Vector2.Lerp(cur, want * gaze, 1 - Mathf.Exp(-16f * dt));
            bool wide = expr == BodyArt.ExprShocked, angry = expr == BodyArt.ExprAngry;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                if (pupils[i] != null)
                {
                    pupils[i].localRotation = Quaternion.Euler(cur.y, cur.x + cross[i], 0);
                    float k = wide ? 0.6f : 1f, z = wide ? 1.1f : 1f; // pinprick pupils (z keeps them on the eyeball)
                    pupils[i].localScale = Vector3.Lerp(pupils[i].localScale, new Vector3(k * z, k * z, z), 1 - Mathf.Exp(-14f * dt));
                }
                if (lids[i] != null)
                {
                    float open = wide ? -84f : angry ? Mathf.Max(lidOpen[i], -26f) : lidOpen[i];
                    float roll = angry ? s * 20f : lidRoll[i];
                    lids[i].localRotation = Quaternion.Euler(0, 0, roll) * Quaternion.Euler(Mathf.Lerp(open, 86f, shut), 0, 0);
                }
            }
        }
    }

    /// <summary>Soap bubbles rising from a helmet valve or a bubble pipe.</summary>
    public class HeroBubbles : MonoBehaviour
    {
        public float every = 0.7f, size = 0.03f, rise = 0.35f;
        class Bub { public Transform t; public Vector3 pos; public float age, life, size, seed; }
        readonly List<Bub> pool = new List<Bub>();
        float next;
        Transform root;
        static Mesh mesh;
        static Material mat;

        public void Init(Transform rigRoot, int count, int layer)
        {
            root = rigRoot;
            if (mesh == null)
            {
                var mb = new MB();
                mb.Sphere(Vector3.zero, 1f, new Color32(255, 255, 255, 255), 10, 14);
                mesh = mb.ToMesh("hero_bubble");
            }
            if (mat == null)
            {
                mat = Mats.Glass();
                mat.name = "HeroBubble";
                mat.renderQueue = 3003;
                mat.SetColor("_Tint", new Color(0.75f, 0.95f, 1f, 0.28f));
                mat.SetColor("_EdgeColor", new Color(1f, 1f, 1f, 0f));
            }
            for (int i = 0; i < count; i++)
            {
                var g = Mats.MakeObj("Bubble", mesh, mat, rigRoot, false);
                g.layer = layer;
                g.transform.localScale = Vector3.zero;
                pool.Add(new Bub { t = g.transform, age = 1f, life = 0f });
            }
            next = Random.value * every;
        }

        void LateUpdate()
        {
            if (root == null) return;
            float dt = Time.deltaTime, sc = root.lossyScale.x;
            next -= dt;
            foreach (var b in pool)
            {
                b.age += dt;
                if (b.age >= b.life)
                {
                    if (b.t.localScale.x > 0) b.t.localScale = Vector3.zero;
                    if (next > 0) continue;
                    next = every * (0.5f + Random.value);
                    b.age = 0;
                    b.life = 1.3f + Random.value * 1.1f;
                    b.size = size * (0.55f + Random.value * 0.8f);
                    b.seed = Random.value * 10f;
                    b.pos = transform.position;
                }
                float u = b.age / b.life;
                b.pos += new Vector3(Mathf.Sin(b.age * 5f + b.seed) * 0.07f, rise * (0.6f + 0.4f * u),
                    Mathf.Cos(b.age * 4f + b.seed) * 0.05f) * (sc * dt);
                float pop = u > 0.94f ? 1.35f * (1f - (u - 0.94f) / 0.06f) : Mathf.SmoothStep(0.1f, 1f, u * 4f);
                b.t.position = b.pos;
                b.t.localScale = Vector3.one * b.size * pop;
            }
        }
    }

    /// <summary>The goldfish in B.L.U.B.'s bowl: hovers at the controls, leans into turns, does laps when dancing.</summary>
    public class BowlPilot : MonoBehaviour
    {
        public CharRig rig;
        public Vector3 home;
        public float room = 0.06f;
        float yaw, t, lap, lastHead;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || rig == null) return;
            t += dt;
            float headYaw = rig.head != null ? rig.head.eulerAngles.y : 0;
            float turn = Mathf.DeltaAngle(lastHead, headYaw);
            lastHead = headYaw;
            if (Mathf.Abs(turn) < 40f) yaw = Mathf.Clamp(yaw - turn * 0.9f, -110f, 110f);
            yaw = Mathf.Lerp(yaw, Mathf.Sin(t * 0.7f) * 32f, 1 - Mathf.Exp(-3f * dt));
            bool party = rig.emote == 2;
            lap = Mathf.MoveTowards(lap, party ? 1f : 0f, dt * 2f);
            float a = t * 5.5f;
            var p = new Vector3(Mathf.Sin(t * 0.9f) * room * 0.5f, Mathf.Sin(t * 1.7f) * room * 0.35f, Mathf.Cos(t * 0.6f) * room * 0.3f);
            var pl = new Vector3(Mathf.Cos(a), Mathf.Sin(a * 0.5f) * 0.3f, Mathf.Sin(a)) * room * 1.25f;
            transform.localPosition = home + Vector3.Lerp(p, pl, lap);
            var ql = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)));
            transform.localRotation = Quaternion.Slerp(Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6f - rig.speed * 2f, yaw, 0), ql, lap);
        }
    }
}
