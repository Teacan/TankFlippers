using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The living body of a land animal: the Blender model with its skeleton, moved entirely by code. FishView owns it (position,
    /// health, highlight); how fast the animal really moves is measured here, so host and guests see the same steps. Bones have no rotation
    /// of their own in the model: x = its left, y = up, z = forward for every one of them.</summary>
    public class CritterView : MonoBehaviour
    {
        FishView fv;
        Critter c;
        Blend b;
        Transform[] bone;
        Vector3[] rest;
        Transform root;
        public SkinnedMeshRenderer smr;
        /// <summary>Crabs run sideways: how the body is turned against the way it goes, degrees.</summary>
        public float Turn { get; private set; }
        // (in the pool of a vivarium)
        float swim, face;
        bool wasWet, faced;
        float ringT;
        float unit; // metres per model unit
        float phase, walk, look, lookX, lookT, lookYaw, lookPitch, t, fear, hop = 1f, eat;
        Vector3 last;
        bool started;
        Transform lastParent;
        int hips = -1, chest = -1, neck = -1, head = -1, tongue = -1, jaw = -1;
        int[] tail;
        struct Leg { public int a, b, c; public float side, off; public bool front; }
        Leg[] legs;
        float seed;

        public static CritterView Attach(FishView v, FishSpecies s, float size)
        {
            var cv = v.model.gameObject.AddComponent<CritterView>();
            cv.Build(v, s.critter, size);
            return cv;
        }

        void Build(FishView v, Critter cr, float size)
        {
            fv = v;
            c = cr;
            b = BlendArt.Get(c.model);
            root = v.model;
            seed = Random.value * 100f;
            t = seed;
            unit = size / Mathf.Max(0.01f, b.mesh.bounds.size.z);
            root.localScale = Vector3.one * unit;
            int n = b.Rigged ? b.bones.Length : 0;
            bone = new Transform[n];
            rest = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject(b.bones[i]).transform;
                g.gameObject.layer = Layers.Fish;
                g.SetParent(b.parent[i] < 0 ? root : bone[b.parent[i]], false);
                rest[i] = b.parent[i] < 0 ? b.head[i] : b.head[i] - b.head[b.parent[i]];
                g.localPosition = rest[i];
                bone[i] = g;
            }
            smr = root.gameObject.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = b.mesh;
            smr.bones = bone;
            smr.rootBone = root;
            smr.sharedMaterial = CritterArt.Mat(c);
            smr.quality = SkinQuality.Bone4;
            var bb = b.mesh.bounds;
            float reach = c.kind == CritKind.Snake ? bb.size.z : bb.size.magnitude * 0.62f;
            smr.localBounds = new Bounds(bb.center, Vector3.one * reach * 2f);
            hips = b.Bone("hips");
            if (hips < 0) hips = b.Bone("body");
            chest = b.Bone("chest");
            neck = b.Bone("neck");
            head = b.Bone("head");
            tongue = b.Bone("tongue");
            jaw = b.Bone("jaw");
            var tl = new List<int>();
            for (int i = 1; i < 10; i++)
            {
                int k = b.Bone("tail" + i);
                if (k >= 0) tl.Add(k);
            }
            tail = tl.ToArray();
            var lg = new List<Leg>();
            void L(string stem, bool front, float off)
            {
                foreach (int s in new[] { 1, -1 })
                {
                    string S = s > 0 ? "L" : "R";
                    int a = b.Bone(stem + S + "_1");
                    if (a >= 0)
                        lg.Add(new Leg { a = a, b = b.Bone(stem + S + "_2"), c = b.Bone(stem + S + "_3"), side = s, front = front,
                            off = off + (s > 0 ? 0 : Mathf.PI) });
                }
            }
            if (c.kind == CritKind.Spider || c.kind == CritKind.Scorpion) for (int i = 1; i < 5; i++)
                L("leg" + i, i < 3, (i % 2) * Mathf.PI + i * 0.35f);
            else if (c.kind == CritKind.Crab) for (int i = 1; i < 5; i++) L("leg" + i, i < 3, (i % 2) * Mathf.PI + i * 0.5f);
            // (both arms at once: it walks on crutches)
            else if (c.kind == CritKind.Skipper)
            {
                L("fleg", true, 0);
                for (int i = 0; i < lg.Count; i++)
                {
                    var q = lg[i];
                    q.off = 0;
                    lg[i] = q;
                }
            }
            else if (c.kind == CritKind.Mantis) { L("leg1", true, 0); L("leg2", false, Mathf.PI); }
            else { L("fleg", true, 0); L("hleg", false, Mathf.PI); }
            legs = lg.ToArray();
            if (c.kind == CritKind.Snake)
            {
                var l = new List<int>();
                for (int i = 1; i < 30; i++)
                {
                    int k = b.Bone("s" + i);
                    if (k >= 0) l.Add(k);
                }
                tail = l.ToArray();
                thick = bb.size.x * 0.5f;
            }
            look = 1.5f;
        }

        public void Nom() { eat = 1f; }
        /// <summary>Height of the body above its feet, in metres.</summary>
        public float Tall => b.mesh.bounds.max.y * unit;

        void Rot(int i, float x, float y, float z) { if (i >= 0) bone[i].localRotation = Quaternion.Euler(x, y, z); }
        static float N(float x, float y) => Mathf.PerlinNoise(x, y) * 2f - 1f;

        public void Tick(float dt)
        {
            if (bone == null || bone.Length == 0) return;
            var tr = fv.transform;
            var p = tr.localPosition;
            if (!started || tr.parent != lastParent)
            {
                started = true;
                lastParent = tr.parent;
                last = p;
                ResetTrail();
            }
            float moved = (p - last).magnitude;
            last = p;
            if (moved > 0.3f) { moved = 0; ResetTrail(); }
            bool dead = fv.dead, held = fv.held;
            float speed = moved / Mathf.Max(dt, 0.001f), stride = unit * Stride();
            bool wet = !held && !dead && fv.wet == 5;
            swim = Mathf.MoveTowards(swim, wet ? 1f : 0f, dt * 4f);
            if (held || dead) speed = 0;
            float wantWalk = dead ? 0 : held ? (fv.flopping ? 0.8f : 0) : Mathf.Clamp01(speed / (stride * 0.35f));
            walk = Mathf.MoveTowards(walk, wantWalk, dt * 5f);
            phase += held
                ? (fv.flopping ? dt * 13f : 0)
                : Mathf.Min(speed / stride * Mathf.PI * 2f, fv.wet == 6 ? 34f : 26f) * dt + swim * dt * 1.6f;
            if (!held && !dead) Ripples(dt, speed); else wasWet = false;
            t += dt * (dead ? 0 : 1);
            eat = Mathf.MoveTowards(eat, 0, dt * 2.6f);
            fear = Mathf.Lerp(fear, dead ? 0 : fv.puff, 1f - Mathf.Exp(-6f * dt));
            // where it looks: a new spot every few seconds, quickly, then still
            lookT -= dt;
            if (lookT <= 0)
            {
                lookT = Random.Range(0.9f, 4.5f);
                look = walk > 0.3f ? Random.Range(-10f, 10f) : Random.Range(-38f, 38f);
                lookX = Random.Range(-14f, 10f);
            }
            float lk = 1f - Mathf.Exp(-9f * dt);
            lookYaw = Mathf.Lerp(lookYaw, look, lk);
            lookPitch = Mathf.Lerp(lookPitch, lookX, lk);
            switch (c.kind)
            {
                case CritKind.Crab: Crab(dt); break;
                case CritKind.Skipper: Skipper(); break;
                case CritKind.Turtle: Turtle(); break;
                case CritKind.Nessie: Nessie(); break;
                case CritKind.Snake: Snake(); break;
                case CritKind.Frog: Frog(dt, speed); break;
                case CritKind.Spider: Spider(); break;
                case CritKind.Scorpion: Scorpion(); break;
                case CritKind.Mantis: Mantis(); break;
                case CritKind.Snail: Snail(); break;
                case CritKind.Rex: Rex(); break;
                case CritKind.Tortoise: Tortoise(); break;
                case CritKind.Chameleon: Chameleon(dt); break;
                default: Lizard(); break;
            }
        }

        float Stride() => c.kind == CritKind.Rex ? 0.62f
            : c.kind == CritKind.Tortoise ? 0.3f
            : c.kind == CritKind.Spider || c.kind == CritKind.Scorpion ? 0.3f
            : c.kind == CritKind.Chameleon ? 0.32f
            : c.kind == CritKind.Snail ? 0.35f
            : c.kind == CritKind.Crab ? 0.34f
            : c.kind == CritKind.Skipper || c.kind == CritKind.Nessie ? 0.5f
            : c.kind == CritKind.Turtle ? 0.36f
            : 0.42f;

        /// <summary>Legs that stick out sideways: swing about the upright axis, lifted on the way forward.</summary>
        void Sprawl(float swing, float lift, float k)
        {
            foreach (var l in legs)
            {
                float s = Mathf.Sin(phase + l.off), up = Mathf.Max(0, Mathf.Cos(phase + l.off));
                Rot(l.a, 0, -l.side * swing * s * k, l.side * lift * up * k);
                Rot(l.b, 0, l.side * swing * 0.45f * s * k, -l.side * lift * 0.5f * up * k);
                Rot(l.c, 0, l.side * swing * 0.4f * s * k, 0);
            }
        }

        void TailWave(float amp, float idle, float curl = 0)
        {
            for (int i = 0; i < tail.Length; i++)
            {
                float k = (i + 1f) / tail.Length, w = Mathf.Sin(phase - i * 0.75f - 0.6f) * amp * walk,
                    d = N(t * 0.35f + 7f, i * 0.23f + seed) * idle * (0.4f + k);
                Rot(tail[i], curl * k, w + d, 0);
            }
        }

        void Breathe(int i, float k, float hz)
        {
            if (i >= 0)
            {
                float s = 1f + Mathf.Sin(t * hz) * k;
                bone[i].localScale = new Vector3(s, 1f + (s - 1f) * 1.4f, 1f);
            }
        }

        /// <summary>Rings and drops where it breaks the surface (only near the camera).</summary>
        void Ripples(float dt, float speed)
        {
            bool wet = fv.wet == 5 || fv.wet == 6;
            ringT -= dt;
            if (wet == wasWet && (!wet || ringT > 0)) return;
            var cam = PlayerController.Cam;
            var at = fv.transform.position;
            if (cam == null || (cam.transform.position - at).sqrMagnitude > 9f) { wasWet = wet; return; }
            var tv = fv.GetComponentInParent<TankView>();
            if (tv == null || !tv.Viv) { wasWet = wet; return; }
            at.y = tv.transform.TransformPoint(new Vector3(0, tv.PoolTopLocal, 0)).y;
            float size = fv.size;
            if (wet && !wasWet && speed > 0.05f)
            {
                Fx.Scale = 0.35f;
                Fx.Splash(at, Vector3.up, 6);
                Fx.Scale = 1f;
                Fx.Ring(at, Mathf.Clamp(size, 0.08f, 0.3f));
                if (size > 0.12f) Sfx.At(SfxId.Splash, at, 0.12f, 1.7f);
            }
            else if (fv.wet == 6)
            {
                Fx.Scale = 0.4f;
                Fx.Splash(at - fv.transform.forward * size * 0.1f, Vector3.up, 3);
                Fx.Scale = 1f;
                Fx.Ring(at, 0.1f);
            }
            else if (wet && speed > 0.02f && at.y - fv.transform.position.y < size * 0.3f)
                Fx.Ring(at + fv.transform.forward * size * 0.2f, Mathf.Clamp(size * 0.7f, 0.05f, 0.22f));
            wasWet = wet;
            ringT = fv.wet == 6 ? 0.09f : 0.7f;
        }

        /// <summary>Legs laid back along the body, as swimmers do; `beat` = a lazy paddle.</summary>
        void Fold(float k, float back, float beat)
        {
            if (k <= 0) return;
            foreach (var l in legs)
            {
                float s = Mathf.Sin(phase * 0.8f + l.off) * beat;
                bone[l.a].localRotation = Quaternion.Slerp(bone[l.a].localRotation, Quaternion.Euler(0, l.side * (back + s), -l.side * 8f),
                    k);
                bone[l.b].localRotation = Quaternion.Slerp(bone[l.b].localRotation, Quaternion.Euler(0, l.side * (12f + s * 0.4f), 0), k);
                if (l.c >= 0) bone[l.c].localRotation = Quaternion.Slerp(bone[l.c].localRotation, Quaternion.Euler(30f, 0, 0), k);
            }
        }

        /// <summary>Across the water on its hind legs, arms up, no questions.</summary>
        void Sprint()
        {
            float s = Mathf.Sin(phase);
            Rot(hips, -34f + Mathf.Abs(s) * 4f, 6f * s, 9f * s);
            bone[hips].localPosition = rest[hips] + new Vector3(0, 0.08f + 0.02f * Mathf.Abs(Mathf.Cos(phase)), 0);
            Rot(chest, -6f, -8f * s, 0);
            Rot(neck, 16f, 3f * s, 0);
            Rot(head, 18f, 2f * s, 0);
            foreach (var l in legs)
            {
                float q = Mathf.Sin(phase + (l.side > 0 ? 0 : Mathf.PI)), up = Mathf.Max(0, Mathf.Cos(phase + (l.side > 0 ? 0 : Mathf.PI)));
                if (l.front)
                {
                    Rot(l.a, 0, l.side * (34f + 10f * q), -l.side * 24f);
                    Rot(l.b, 0, 0, l.side * 14f);
                    Rot(l.c, 20f, 0, 0);
                }
                else
                {
                    Rot(l.a, 24f, -l.side * 58f * q, l.side * (40f * up - 18f));
                    Rot(l.b, 0, l.side * 34f * q, -l.side * 30f * up);
                    Rot(l.c, 20f * up, 0, 0);
                }
            }
            for (int i = 0; i < tail.Length; i++) Rot(tail[i], i == 0 ? 26f : 3f, Mathf.Sin(phase - i * 0.6f) * 9f, 0);
        }

        void Crab(float dt)
        {
            // it keeps its face where it was and slides off to the side
            float yaw = fv.transform.localEulerAngles.y;
            bool free = !fv.held && !fv.dead;
            if (!faced) { faced = true; face = yaw + (Mathf.Cos((yaw + 90f) * Mathf.Deg2Rad) > 0 ? 90f : -90f); }
            if (free)
            {
                float a = Mathf.DeltaAngle(face, yaw + 90f), z = Mathf.DeltaAngle(face, yaw - 90f), d = Mathf.Abs(a) < Mathf.Abs(z) ? a : z;
                if (walk > 0.15f) face += Mathf.Clamp(d, -1f, 1f) * Mathf.Min(Mathf.Abs(d), 75f * dt);
                Turn = Mathf.DeltaAngle(yaw, face);
            }
            else Turn = Mathf.MoveTowardsAngle(Turn, 0, dt * 200f);
            float dir = Mathf.Sin(-Turn * Mathf.Deg2Rad) > 0 ? 1f : -1f, w = walk, threat = Mathf.Clamp01(fear * 1.6f),
                wig = fv.held && fv.flopping ? 1f : 0f; // (+1: off to its left)
            foreach (var l in legs)
            {
                // reach > 0: stretched out
                float s = Mathf.Sin(phase + l.off), up = Mathf.Max(0, Mathf.Cos(phase + l.off)), reach = s * dir * l.side;
                Rot(l.a, 0, l.side * Mathf.Sin(phase * 0.5f + l.off) * 3f * w, l.side * (up * 17f + reach * 11f) * w);
                Rot(l.b, 0, 0, l.side * (reach * 17f - up * 9f) * w);
                Rot(l.c, 0, 0, -l.side * reach * 13f * w);
                if (wig > 0) Rot(l.b, 0, 0, l.side * Mathf.Sin(t * 15f + l.off) * 16f);
            }
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.008f * w - threat * 0.004f + Mathf.Sin(t * 1.8f) * 0.0025f;
            bone[hips].localPosition = rest[hips] + new Vector3(0, bob, 0);
            Rot(hips, -threat * 13f + Mathf.Sin(t * 0.9f), 0, Mathf.Sin(phase) * 2f * w);
            // the greeting: a fiddler beckons with the big one, the others stretch now and then
            bool fiddler = c.model == "FiddlerCrab";
            float cyc = Mathf.Repeat(t * 0.16f + seed, 1f), show = Mathf.Clamp01((fiddler ? 0.55f : 0.16f) - cyc) > 0 ? 1f : 0f,
                wave = Mathf.Max(0, Mathf.Sin(t * 4.2f)) * show * (1f - w) * (1f - threat);
            for (int k = 0; k < 2; k++)
            {
                string S = k == 0 ? "L" : "R";
                float sd = k == 0 ? 1
                    : -1, big = !fiddler ? 0.6f
                        : k == bigClaw ? 1f
                        : 0f, pick =
                            Mathf.Max(0, Mathf.Sin(t * (eat > 0 ? 11f : 3.1f) + k * 3.1f)) * (eat > 0 ? 1f
                                : Mathf.Max(0, N(t * 0.13f, seed + 3f)) * (1f - show)) * (fiddler && k == bigClaw ? 0 : 1f),
                    rise = Mathf.Max(wave * big, threat);
                Rot(b.Bone("arm" + S + "_1"), -rise * 34f + pick * 10f, -sd * rise * 26f + Mathf.Sin(t * 1.1f + k) * 2.5f, sd * rise * 22f);
                Rot(b.Bone("arm" + S + "_2"), -rise * 30f - pick * 16f, -sd * rise * 44f + sd * pick * 16f, 0);
                Rot(b.Bone("claw" + S), -rise * 14f - pick * 14f, sd * pick * 12f, 0);
                Rot(b.Bone("nip" + S), -(threat * (0.5f + 0.5f * Mathf.Sin(t * 13f + k)) + wave * 0.6f + pick * 0.8f + wig) * 26f, 0, 0);
                // the eyes look about on their stalks and fold away when it gets scary
                int e = b.Bone("eye" + S);
                float duck = Mathf.Clamp01(threat * 1.2f + Mathf.Max(0, N(t * 0.4f + k * 5f, seed) - 0.75f) * 3f);
                Rot(e, N(t * 0.5f, 3f + k) * 9f + duck * 48f, 0, N(t * 0.45f, 9f + k) * 9f + sd * duck * 30f);
            }
            int cp = b.Bone("cape");
            if (cp >= 0)
                Rot(cp, Mathf.Sin(t * 2.1f) * 3f + w * (14f + Mathf.Sin(t * 11f) * 5f) + threat * 34f,
                    Mathf.Sin(phase * 0.5f) * 5f * w, -dir * w * 9f);
        }

        int bigClaw => 0;

        void Skipper()
        {
            float w = walk * (1f - swim), row = Mathf.Sin(phase), up = Mathf.Max(0, Mathf.Cos(phase)),
                proud = Mathf.Clamp01(fear + Mathf.Clamp01((N(t * 0.17f, seed) - 0.35f) * 5f) * (1f - w) * (1f - swim)),
                bite = Mathf.Sin(eat * Mathf.PI);
            foreach (var l in legs)
            {
                Rot(l.a, 0, -l.side * 34f * row * w, l.side * 16f * up * w);
                Rot(l.b, 0, l.side * 20f * row * w, -l.side * 12f * up * w);
                Rot(l.c, 0, l.side * 16f * row * w, 0);
            }
            Fold(swim, 62f, 10f);
            bone[hips].localPosition = rest[hips] + new Vector3(0, 0.022f * Mathf.Max(0, -row) * w + proud * 0.012f, 0.03f * row * w);
            Rot(hips, -5f * Mathf.Max(0, -row) * w - proud * 5f, 6f * Mathf.Sin(phase) * swim, 0);
            Rot(chest, -proud * 9f + bite * 14f, -8f * Mathf.Sin(phase) * swim, 0);
            Rot(head, lookPitch * 0.3f + bite * 8f, lookYaw * 0.3f, 0);
            for (int i = 0; i < tail.Length; i++)
                Rot(tail[i], 0, Mathf.Sin(phase - i * 0.9f) * (20f * swim * Mathf.Max(0.3f, walk) + 5f * w) + N(t * 0.4f, i + seed) * 9f,
                    0);
            float flag = Mathf.Max(proud, 0.12f + swim * 0.4f);
            Rot(b.Bone("dorsal1"), -72f * (1f - flag) + Mathf.Sin(t * 9f) * 5f * proud, 0, Mathf.Sin(t * 5f) * 4f * proud);
            Rot(b.Bone("dorsal2"), -48f * (1f - flag), 0, 0);
            // (they pop in to be wetted)
            for (int k = 0; k < 2; k++)
            {
                int e = b.Bone(k == 0 ? "eyeL" : "eyeR");
                if (e < 0) continue;
                float blink = Mathf.Max(0, Mathf.Sin(t * 1.9f + k * 0.5f + seed) - 0.94f) * 16f;
                bone[e].localPosition = rest[e] - new Vector3(0, blink * 0.03f, 0);
                Rot(e, N(t * 0.6f, 4f + k) * 10f, N(t * 0.5f, 7f + k) * 24f, 0);
            }
        }

        void Turtle()
        {
            float land = 1f - swim, hide = Mathf.Clamp01(fear * 1.4f) * land, w = walk * (1f - hide) * land, go = Mathf.Max(walk, 0.22f);
            foreach (var l in legs)
            {
                float s = Mathf.Sin(phase + l.off), up = Mathf.Max(0, Mathf.Cos(phase + l.off));
                var on = Quaternion.Euler(0, -l.side * 28f * s * w, l.side * 15f * up * w);
                var on2 = Quaternion.Euler(0, l.side * 10f * s * w, 0);
                // paddles: a strong stroke back, feathered on the way forward
                var off = Quaternion.Euler(s * 24f * go, l.side * ((l.front ? 4f : 26f) - 40f * s * go),
                    l.side * (l.front ? 6f + 16f * up * go : 4f));
                bone[l.a].localRotation = Quaternion.Slerp(on, off, swim);
                bone[l.b].localRotation = Quaternion.Slerp(on2, Quaternion.Euler(0, -l.side * 14f * s * go, 0), swim);
                Rot(l.c, 18f * s * go * swim, 0, 0);
                bone[l.a].localScale = Vector3.one * (1f - hide * 0.5f);
            }
            Rot(hips, Mathf.Sin(phase * 2f) * 1.2f * w + Mathf.Sin(t * 0.9f) * 2f * swim, Mathf.Sin(phase) * 3f * swim * go,
                Mathf.Sin(phase) * 2.4f * w + Mathf.Sin(t * 0.7f) * 2.5f * swim);
            bone[hips].localPosition = rest[hips] - new Vector3(0, hide * 0.03f, 0);
            // sunbathing: neck out, hind legs stretched
            float bask = Mathf.Clamp01((N(t * 0.05f, seed + 4f) + 0.2f) * 4f) * (1f - walk) * land * (1f - hide),
                bite = Mathf.Sin(eat * Mathf.PI);
            foreach (var l in legs) if (!l.front && bask > 0)
            {
                bone[l.a].localRotation *= Quaternion.Euler(0, l.side * 30f * bask, l.side * 12f * bask);
            }
            if (neck >= 0)
            {
                bone[neck].localPosition = rest[neck] + new Vector3(0, -hide * 0.015f, -hide * 0.15f + bask * 0.02f);
                bone[neck].localScale = Vector3.one * (1f - hide * 0.32f);
            }
            Rot(neck, lookPitch * 0.4f + bite * 18f - bask * 20f - swim * 6f, lookYaw * 0.4f * (1f - hide), 0);
            Rot(head, lookPitch * 0.3f - bite * 8f - bask * 4f, lookYaw * 0.4f * (1f - hide), 0);
            TailWave(10f, 8f);
        }

        void Nessie()
        {
            float land = 1f - swim, go = Mathf.Max(walk, 0.25f), heave = Mathf.Max(0, Mathf.Sin(phase)) * walk * land,
                bite = Mathf.Sin(eat * Mathf.PI);
            foreach (var l in legs)
            {
                float s = Mathf.Sin(phase * (l.front ? 1f : 1f) + (l.front ? 0 : 1.2f)), up = Mathf.Cos(phase + (l.front ? 0 : 1.2f));
                Rot(l.a, up * 14f * go * swim, l.side * (12f - 26f * s * go), l.side * (14f * up * go * swim - 8f * heave));
                Rot(l.b, 0, -l.side * 12f * s * go, l.side * 8f * up * go);
            }
            bone[hips].localPosition = rest[hips] + new Vector3(0, heave * 0.03f, 0);
            Rot(hips, Mathf.Sin(t * 0.8f) * 2f * swim - heave * 6f, 0, Mathf.Sin(t * 0.6f + 1f) * 3f * swim);
            // the neck: a slow S that looks round, dips for food and ducks from the photographers
            string[] nk = { "nk1", "nk2", "nk3", "nk4" };
            float shyK = fear * 24f, bow = bite * 26f;
            for (int i = 0; i < 4; i++)
                Rot(b.Bone(nk[i]), Mathf.Sin(t * 1.1f - i * 0.7f) * 3.5f + walk * (i < 2 ? 9f : -6f) + bow + shyK * (i < 2 ? 1f : 0.4f),
                    lookYaw * 0.3f + Mathf.Sin(t * 0.7f - i * 0.5f) * 5f, Mathf.Sin(t * 0.5f - i * 0.6f) * 3f);
            Rot(head, lookPitch * 0.5f - bow * 1.6f - shyK * 1.2f, lookYaw * 0.4f, Mathf.Sin(t * 0.9f) * 4f);
            TailWave(16f * swim + 6f, 12f);
        }

        void Lizard()
        {
            if (fv.wet == 6 && !fv.held && !fv.dead) { Sprint(); return; }
            bone[hips].localPosition = Vector3.Lerp(bone[hips].localPosition, rest[hips], 0.2f);
            float w = walk, s = Mathf.Sin(phase);
            Sprawl(30f, 22f, w * (1f - swim));
            Fold(swim, 64f, 7f);
            Rot(hips, 0, -7f * s * w, 0);
            Rot(chest, 0, 13f * s * w, 0);
            // push-ups with the head
            float bob = c.climbs || w > 0.2f ? 0 : Mathf.Max(0, Mathf.Sin(t * 7f)) * Mathf.Max(0, N(t * 0.12f, seed) - 0.25f) * 22f;
            float bite = Mathf.Sin(eat * Mathf.PI);
            Rot(neck, lookPitch * 0.4f - fear * 8f + bite * 16f - bob, lookYaw * 0.4f - 5f * s * w, 0);
            Rot(head, lookPitch * 0.6f - fear * 10f - bite * 6f, lookYaw * 0.6f - 4f * s * w, lookYaw * 0.12f);
            TailWave(15f + 11f * swim, 9f + 5f * swim);
            Breathe(chest, 0.012f, 4.6f);
            if (tongue >= 0)
                bone[tongue].localPosition =
                    rest[tongue] + new Vector3(0, 0, Mathf.Max(bite, Mathf.Max(0, Mathf.Sin(t * 1.3f) - 0.93f) * 12f) * 0.05f);
            int fl = b.Bone("frillL");
            if (fl >= 0)
            {
                float open = Mathf.Clamp01(Mathf.Max(fear * 1.6f, (N(t * 0.1f, seed + 9f) - 0.55f) * 4f)), shut = (1f - open) * 74f;
                var sc = new Vector3(1f, Mathf.Lerp(0.55f, 1f, open), 1f);
                Rot(fl, 0, shut, 0);
                Rot(b.Bone("frillR"), 0, -shut, 0);
                bone[fl].localScale = sc;
                bone[b.Bone("frillR")].localScale = sc;
            }
            int cs = b.Bone("case");
            if (cs >= 0) Rot(cs, Mathf.Sin(phase) * 14f * w + Mathf.Sin(t * 1.1f) * 3f, 0, 0);
        }

        void Chameleon(float dt)
        {
            // two steps forward, one back: it rocks like a leaf in the wind
            float w = walk, rock = Mathf.Sin(t * 3.1f) * (0.35f + 0.65f * w);
            bone[hips].localPosition = rest[hips] + new Vector3(0, 0, rock * 0.012f);
            Rot(hips, rock * 1.6f, 0, Mathf.Sin(t * 1.55f) * 1.5f);
            foreach (var l in legs)
            {
                float s = Mathf.Sin(phase + l.off), up = Mathf.Max(0, Mathf.Cos(phase + l.off));
                Rot(l.a, -rock * 1.6f - 26f * s * w, 0, l.side * 10f * up * w);
                Rot(l.b, 14f * s * w - 24f * up * w, 0, 0);
                Rot(l.c, 10f * s * w, 0, 0);
            }
            Rot(neck, lookPitch * 0.3f, lookYaw * 0.25f, 0);
            Rot(head, lookPitch * 0.4f, lookYaw * 0.35f, 0);
            for (int i = 0; i < tail.Length; i++)
                Rot(tail[i], (Mathf.Sin(t * 0.7f + i * 0.4f) * 2.5f) * (i == 0 ? 1f : 0.7f), N(t * 0.3f, i + seed) * 3f, 0);
            // the eyes look about on their own
            for (int k = 0; k < 2; k++)
            {
                int e = b.Bone(k == 0 ? "eyeL" : "eyeR");
                if (e < 0) continue;
                float q = Mathf.Floor(t * (0.8f + k * 0.23f) + k * 0.5f);
                Rot(e, 0, 0, 0);
                bone[e].localRotation = Quaternion.Slerp(eye[k], Quaternion.Euler(N(q * 3.7f, 1f + k) * 45f, N(q * 5.1f, 8f + k) * 50f, 0),
                    1f - Mathf.Exp(-14f * dt));
                eye[k] = bone[e].localRotation;
            }
            if (tongue >= 0)
            {
                float z = eat > 0 ? Mathf.Sin(Mathf.Clamp01(eat) * Mathf.PI) : 0;
                z *= z;
                bone[tongue].localPosition = rest[tongue] + new Vector3(0, 0, 0.24f * z);
                bone[tongue].localScale = new Vector3(1, 1, 1f + 3.6f * z);
            }
        }

        readonly Quaternion[] eye = { Quaternion.identity, Quaternion.identity };

        void Tortoise()
        {
            float w = walk * (1f - fear), hide = Mathf.Clamp01(fear * 1.4f);
            foreach (var l in legs)
            {
                float s = Mathf.Sin(phase + l.off), up = Mathf.Max(0, Mathf.Cos(phase + l.off));
                Rot(l.a, 0, -l.side * 24f * s * w, l.side * 14f * up * w);
                Rot(l.b, 0, l.side * 8f * s * w, 0);
                bone[l.a].localScale = Vector3.one * (1f - hide * 0.45f);
            }
            Rot(hips, Mathf.Sin(phase * 2f) * 1.2f * w, 0, Mathf.Sin(phase) * 2.2f * w);
            bone[hips].localPosition = rest[hips] - new Vector3(0, hide * 0.035f, 0);
            float bite = Mathf.Sin(eat * Mathf.PI) + Mathf.Max(0, Mathf.Sin(t * 5f)) * eat;
            if (neck >= 0)
            {
                bone[neck].localPosition = rest[neck] - new Vector3(0, hide * 0.02f, hide * 0.13f);
                bone[neck].localScale = Vector3.one * (1f - hide * 0.3f);
            }
            Rot(neck, lookPitch * 0.4f + bite * 20f, lookYaw * 0.35f * (1f - hide), 0);
            Rot(head, lookPitch * 0.3f - bite * 10f, lookYaw * 0.4f * (1f - hide), 0);
            TailWave(10f, 8f);
        }

        void Frog(float dt, float speed)
        {
            // it doesn't walk: it leaps, lands, thinks
            bool leap = !fv.held && speed > unit * 0.55f && swim < 0.5f;
            if (hop >= 1f && leap) hop = 0f;
            if (hop < 1f) hop = Mathf.Min(1f, hop + dt / 0.32f);
            float a = hop < 1f ? Mathf.Sin(hop * Mathf.PI)
                : 0, stretch = hop < 1f ? Mathf.Clamp01(Mathf.Sin(Mathf.Min(1f, hop * 1.35f) * Mathf.PI))
                    : 0, wig = fv.held && fv.flopping ? Mathf.Sin(t * 16f) * 0.5f + 0.5f : 0;
            stretch = Mathf.Max(stretch, wig);
            if (swim > 0)
                stretch = Mathf.Lerp(stretch, speed > unit * 0.12f ? Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 7f), 0.6f) * 0.9f
                    : 0.34f + 0.06f * Mathf.Sin(t * 1.3f), swim); // (kick, glide; or just hang there)
            bone[hips].localPosition = rest[hips] + new Vector3(0, a * 0.42f, 0);
            Rot(hips, (hop < 0.5f ? -1f : 0.7f) * a * 24f, 0, 0);
            foreach (var l in legs)
                if (l.front)
                {
                    Rot(l.a, stretch * 30f, l.side * -stretch * 34f, l.side * stretch * 14f);
                    Rot(l.b, 0, -l.side * stretch * 20f, 0);
                }
                else
                {
                    Rot(l.a, 0, l.side * stretch * 78f, -l.side * stretch * 8f);
                    Rot(l.b, 0, -l.side * stretch * 128f, 0);
                    Rot(l.c, stretch * 40f, l.side * stretch * 60f, 0);
                }
            float gulp = Mathf.Sin(t * 9f) * (hop >= 1f ? 0.022f : 0) * (0.6f + 0.4f * Mathf.Sin(t * 0.7f)),
                bite = Mathf.Sin(eat * Mathf.PI);
            if (chest >= 0)
                bone[chest].localScale = new Vector3(1f + gulp * 0.5f + fear * 0.1f, 1f + gulp + fear * 0.12f, 1f + gulp * 0.3f);
            Rot(chest, -bite * 10f, 0, 0);
            Rot(head, lookPitch * 0.3f + bite * 18f, lookYaw * 0.3f, 0);
        }

        void Spider()
        {
            Sprawl(17f, 20f, walk);
            float threat = Mathf.Clamp01(fear * 1.5f);
            Rot(hips, -threat * 20f + Mathf.Sin(t * 1.2f) * 0.8f, 0, 0);
            bone[hips].localPosition = rest[hips] + new Vector3(0, Mathf.Sin(t * 1.7f) * 0.004f + threat * 0.03f, 0);
            for (int i = 0; i < 4 && i < legs.Length; i++)
            {
                var l = legs[i];
                if (i > 1 && threat <= 0) break;
                float feel = i < 2 ? Mathf.Max(0, N(t * 0.5f + i * 3f, seed)) * (1f - walk) * 16f : 0, up = i < 2 ? threat * 46f : 0;
                if (up + feel > 0.1f) bone[l.a].localRotation = bone[l.a].localRotation * Quaternion.Euler(-(up + feel), 0, 0);
            }
            for (int k = 0; k < 2; k++)
            {
                string S = k == 0 ? "L" : "R";
                float w = Mathf.Sin(t * 3f + k * 1.7f) * 7f + eat * Mathf.Sin(t * 20f + k * 3f) * 14f;
                Rot(b.Bone("palp" + S + "_1"), w, 0, 0);
                Rot(b.Bone("palp" + S + "_2"), -w * 0.6f, 0, 0);
            }
            int ab = b.Bone("abd");
            Rot(ab, Mathf.Sin(t * 1.1f) * 2f, Mathf.Sin(phase) * 4f * walk, 0);
        }

        void Scorpion()
        {
            Sprawl(18f, 18f, walk);
            float threat = Mathf.Clamp01(fear * 1.5f);
            for (int i = 0; i < tail.Length; i++)
                Rot(tail[i],
                    Mathf.Sin(t * 1.3f - i * 0.3f) * 2.5f + threat * (i < 2 ? -9f : 7f)
                        + (i > 2 ? Mathf.Max(0, Mathf.Sin(t * 9f)) * threat * 12f : 0), Mathf.Sin(phase * 0.5f + t * 0.8f - i * 0.4f) * 4f,
                    0);
            for (int k = 0; k < 2; k++)
            {
                string S = k == 0 ? "L" : "R";
                float sd = k == 0 ? 1
                    : -1, o = Mathf.Max(0, Mathf.Sin(t * 0.9f + k * 2.2f)),
                    snap = threat > 0.2f || eat > 0 ? 0.5f + 0.5f * Mathf.Sin(t * 14f + k * 2f)
                        : o * o;
                Rot(b.Bone("arm" + S + "_1"), -threat * 24f + Mathf.Sin(t * 1.1f + k) * 4f, -sd * threat * 14f
                    + Mathf.Sin(phase + k * 3f) * 5f * walk, 0);
                Rot(b.Bone("arm" + S + "_2"), Mathf.Sin(t * 1.4f + k * 2f) * 4f, 0, 0);
                Rot(b.Bone("claw" + S), 0, Mathf.Sin(t * 0.8f + k) * 6f, 0);
                Rot(b.Bone("nip" + S), 0, sd * -snap * 26f, 0);
            }
            bone[hips].localPosition = rest[hips] + new Vector3(0, Mathf.Sin(t * 1.9f) * 0.003f, 0);
        }

        void Mantis()
        {
            float sway = Mathf.Sin(t * 1.6f) * (0.6f + 0.4f * Mathf.Sin(t * 0.37f));
            Sprawl(20f, 16f, walk);
            Rot(hips, 0, 0, sway * 5f);
            bone[hips].localPosition = rest[hips] + new Vector3(sway * 0.018f, 0, 0);
            Rot(b.Bone("thorax"), -fear * 14f + Mathf.Sin(t * 0.9f) * 2f, 0, sway * 4f);
            Rot(head, lookPitch, lookYaw * 1.6f, -sway * 8f);
            Rot(b.Bone("abd"), Mathf.Sin(t * 1.3f) * 3f - fear * 14f, 0, 0);
            for (int k = 0; k < 2; k++)
            {
                string S = k == 0 ? "L" : "R";
                float sd = k == 0 ? 1
                    : -1, strike = Mathf.Sin(eat * Mathf.PI), rub = Mathf.Sin(t * 5f + k * Mathf.PI) * Mathf.Max(0, N(t * 0.2f, seed)) * 6f;
                Rot(b.Bone("arm" + S + "_1"), strike * -38f + rub - fear * 30f, -sd * fear * -30f, 0);
                Rot(b.Bone("arm" + S + "_2"), strike * 60f - rub, 0, 0);
                Rot(b.Bone("arm" + S + "_3"), -strike * 66f, 0, 0);
            }
        }

        void Snail()
        {
            float hide = Mathf.Clamp01(fear * 1.6f);
            for (int i = 1; i < 5; i++)
            {
                int k = b.Bone("foot" + i);
                if (k >= 0)
                {
                    float w = Mathf.Sin(phase * 1.5f + i * 1.3f) * walk;
                    bone[k].localScale = new Vector3(1f + w * 0.03f, 1f + w * 0.05f, 1f);
                }
            }
            int fr = b.Bone("foot1");
            Rot(fr, lookPitch * 0.3f + eat * Mathf.Sin(t * 8f) * 6f, lookYaw * 0.4f, 0);
            for (int k = 0; k < 2; k++)
            {
                string S = k == 0 ? "L" : "R";
                int a = b.Bone("stalk" + S + "_1"), e = b.Bone("stalk" + S + "_2");
                Rot(a, N(t * 0.5f, 3f + k) * 16f, N(t * 0.45f, 9f + k) * 18f, 0);
                Rot(e, N(t * 0.6f, 5f + k) * 14f, N(t * 0.7f, 2f + k) * 14f, 0);
                if (a >= 0) bone[a].localScale = Vector3.one * (1f - hide * 0.75f);
            }
            Rot(b.Bone("shell"), Mathf.Sin(phase * 1.5f) * 1.5f * walk + hide * 5f, 0, Mathf.Sin(phase * 0.75f) * 2.5f * walk);
        }

        void Rex()
        {
            float w = walk, s = Mathf.Sin(phase), roar = Mathf.Max(fear, Mathf.Clamp01((N(t * 0.16f, seed) - 0.42f) * 5f) * (1f - w)),
                chew = Mathf.Abs(Mathf.Sin(t * 9f)) * eat;
            foreach (var l in legs)
            {
                float q = Mathf.Sin(phase + (l.side > 0 ? 0 : Mathf.PI)), up = Mathf.Max(0, Mathf.Cos(phase + (l.side > 0 ? 0 : Mathf.PI)));
                Rot(l.a, -34f * q * w, 0, 0);
                Rot(l.b, 20f * q * w + 34f * up * w, 0, 0);
                Rot(l.c, 12f * q * w - 26f * up * w, 0, 0);
            }
            bone[hips].localPosition = rest[hips] + new Vector3(0, Mathf.Abs(Mathf.Cos(phase)) * 0.018f * w, 0);
            Rot(hips, 3f * w, -5f * s * w, 4f * s * w);
            Rot(chest, roar * -8f, 6f * s * w, 0);
            Rot(neck, lookPitch * 0.4f - roar * 14f, lookYaw * 0.4f, 0);
            Rot(head, lookPitch * 0.4f - roar * 10f + Mathf.Sin(eat * Mathf.PI) * 14f, lookYaw * 0.5f, 0);
            Rot(jaw, Mathf.Max(roar * (22f + Mathf.Sin(t * 24f) * 3f), chew * 18f), 0, 0);
            for (int k = 0; k < 2; k++)
            {
                string S = k == 0 ? "L" : "R";
                Rot(b.Bone("arm" + S + "_1"), Mathf.Sin(t * (roar > 0.2f ? 18f : 2.2f) + k * 2f) * (6f + roar * 20f), 0, 0);
                Rot(b.Bone("arm" + S + "_2"), Mathf.Sin(t * 2.7f + k) * 8f, 0, 0);
            }
            TailWave(9f, 9f);
        }

        // ------------------------------------------------------------------ snakes: every ring of the body goes where the head has been
        readonly List<Vector3> trail = new List<Vector3>(); // newest first, in the space the snake lives in
        float thick;
        bool coiled, perched;
        float perchYaw;
        Vector3 perchAt;

        /// <summary>The way a tree snake lies on its branch: loop after loop over the top, hanging down on both sides, the head on the
        /// middle of it all.</summary>
        void PerchTrail()
        {
            trail.Clear();
            var hp = fv.transform.localPosition;
            float yaw = fv.transform.localEulerAngles.y;
            perched = true;
            perchAt = hp;
            perchYaw = yaw;
            var q = Quaternion.Euler(0, yaw, 0);
            float r = thick, a = r * 1.5f, k = r * 1.95f / (2 * Mathf.PI), w = r * 1.4f, L = b.mesh.bounds.size.z * 1.15f, gone = 0;
            var last = Vector3.zero;
            for (float an = 0; gone < L && an < 60f; an += 0.16f)
            {
                float rad = a + k * an, x = Mathf.Sin(an) * rad, z = (Mathf.Cos(an) * rad - a) * 0.86f,
                    y = -1.15f * (Mathf.Sqrt(x * x + w * w) - w) - an * r * 0.012f;
                var p = new Vector3(x, y, z);
                if (an > 0) gone += (p - last).magnitude;
                last = p;
                trail.Add(hp + q * p * unit);
            }
        }

        void ResetTrail()
        {
            if (c.kind != CritKind.Snake) return;
            trail.Clear();
            coiled = false;
            var q = Quaternion.Euler(0, fv.transform.localEulerAngles.y, 0);
            var o = fv.transform.localPosition;
            float L = b.mesh.bounds.size.z;
            CritterArt.Coil(0, thick, out var p0, out var f0);
            var turn = q * Quaternion.Inverse(Quaternion.LookRotation(f0));
            for (float s = 0; s < L * 1.1f; s += 0.03f)
            {
                CritterArt.Coil(s, thick, out var p, out _);
                trail.Add(o + turn * (p - p0) * unit);
            }
        }

        void Snake()
        {
            var tr = fv.transform;
            int n = tail.Length;
            float hz = b.head[tail[0]].z;
            if (fv.held || fv.dead)
            {
                coiled = true;
                for (int i = 0; i < n; i++)
                {
                    CritterArt.Coil(hz - b.head[tail[i]].z, thick, out var p, out var f, Mathf.Sin(t * 0.8f) * 0.25f);
                    p.y = b.head[tail[i]].y + (fv.flopping && !fv.dead ? Mathf.Sin(t * 9f - i * 0.8f) * 0.03f : 0);
                    bone[tail[i]].SetPositionAndRotation(root.TransformPoint(p), root.rotation * Quaternion.LookRotation(f, Vector3.up));
                }
            }
            else
            {
                if (coiled) ResetTrail();
                var par = tr.parent;
                var hp = tr.localPosition;
                float step = 0.022f * unit;
                bool perch = fv.wet == CritterSim.Perched;
                if (perch && (!perched || coiled || (perchAt - hp).sqrMagnitude > 1e-6f
                    || Mathf.Abs(Mathf.DeltaAngle(perchYaw, tr.localEulerAngles.y)) > 1f))
                {
                    PerchTrail();
                    coiled = false;
                }
                else if (!perch) perched = false;
                var side = Quaternion.Euler(0, perchYaw, 0) * Vector3.right;
                if (trail.Count == 0) ResetTrail();
                if (!perch && (trail[0] - hp).sqrMagnitude > step * step)
                {
                    trail.Insert(0, hp);
                    int max = Mathf.CeilToInt(b.mesh.bounds.size.z / 0.02f) + 60;
                    if (trail.Count > max) trail.RemoveRange(max, trail.Count - max);
                }
                float k2 = unit * tr.localScale.x;
                int j = 0;
                Vector3 a = hp, prev = hp;
                float gone = 0;
                Vector3 up = tr.localRotation * Vector3.up;
                if (up.y > 0.5f) up = Vector3.up;
                for (int i = 0; i < n; i++)
                {
                    float want = (hz - b.head[tail[i]].z) * k2;
                    Vector3 q = a;
                    while (j < trail.Count)
                    {
                        float d = (trail[j] - a).magnitude;
                        if (gone + d >= want)
                        {
                            q = Vector3.Lerp(a, trail[j], (want - gone) / Mathf.Max(1e-5f, d));
                            break;
                        }
                        gone += d;
                        a = trail[j];
                        j++;
                        q = a;
                    }
                    if (j < trail.Count) { gone = want; a = q; }
                    var dir = i == 0 ? tr.localRotation * Vector3.forward : prev - q;
                    if (i > 0 && dir.sqrMagnitude < 1e-9f) dir = tr.localRotation * Vector3.forward;
                    if (i == 0 && trail.Count > 3) dir = (hp - trail[Mathf.Min(3, trail.Count - 1)]).normalized + dir * 0.6f;
                    // (looks out over its own coils)
                    if (perch && i == 0) dir = Quaternion.Euler(0, perchYaw, 0) * new Vector3(-0.5f, 0, -1f);
                    var nr = up;
                    if (perch)
                    {
                        float x = Vector3.Dot(q - perchAt, side);
                        nr = (Vector3.up + side * (1.1f * x / Mathf.Max(0.02f, Mathf.Abs(x) + thick * unit * 0.7f))).normalized;
                    }
                    prev = q;
                    var pos = q + nr * b.head[tail[i]].y * k2;
                    if (perch) pos.y += Mathf.Sin(t * 0.9f - i * 0.5f) * 0.0006f;
                    var rot = Quaternion.LookRotation(dir, nr);
                    // a muscle wave runs down the body while it crawls
                    if (par != null) { pos = par.TransformPoint(pos); rot = par.rotation * rot; }
                    bone[tail[i]].SetPositionAndRotation(pos, rot);
                }
            }
            float bite = Mathf.Sin(eat * Mathf.PI), rear = fear * 16f + Mathf.Max(0, N(t * 0.18f, seed)) * 12f * (1f - walk);
            Rot(head, -rear * 0.5f + lookPitch * 0.35f - bite * 10f, lookYaw * 0.55f, 0);
            bone[head].localPosition = rest[head] + new Vector3(0, rear * 0.0012f, bite * 0.05f);
            if (tongue >= 0)
            {
                float f = Mathf.Sin(t * 1.7f + seed) > 0.62f ? 1f : 0f;
                f *= 0.6f + 0.4f * Mathf.Sin(t * 26f);
                bone[tongue].localPosition = rest[tongue] + new Vector3(0, 0, 0.075f * f);
                Rot(tongue, Mathf.Sin(t * 26f) * 12f * f, 0, 0);
            }
        }
    }
}
