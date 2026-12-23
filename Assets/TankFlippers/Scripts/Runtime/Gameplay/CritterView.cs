using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The living body of a land animal: the Blender model with its skeleton, moved entirely by code. FishView owns it (position, health,
    /// highlight); how fast the animal really moves is measured here, so host and guests see the same steps. Bones have no rotation of
    /// their own in the model: x = its left, y = up, z = forward for every one of them.</summary>
    public class CritterView : MonoBehaviour
    {
        FishView fv; Critter c; Blend b; Transform[] bone; Vector3[] rest; Transform root;
        public SkinnedMeshRenderer smr;
        float unit; // metres per model unit
        float phase, walk, look, lookX, lookT, lookYaw, lookPitch, t, fear, hop = 1f, eat, blinkOff; Vector3 last; bool started; Transform lastParent;
        int hips = -1, chest = -1, neck = -1, head = -1, tongue = -1, jaw = -1; int[] tail;
        struct Leg { public int a, b, c; public float side, off; public bool front; }
        Leg[] legs; float seed;

        public static CritterView Attach(FishView v, FishSpecies s, float size)
        {
            var cv = v.model.gameObject.AddComponent<CritterView>(); cv.Build(v, s.critter, size); return cv;
        }

        void Build(FishView v, Critter cr, float size)
        {
            fv = v; c = cr; b = BlendArt.Get(c.model); root = v.model; seed = Random.value * 100f; t = seed;
            unit = size / Mathf.Max(0.01f, b.mesh.bounds.size.z); root.localScale = Vector3.one * unit;
            int n = b.Rigged ? b.bones.Length : 0; bone = new Transform[n]; rest = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject(b.bones[i]).transform; g.gameObject.layer = Layers.Fish; g.SetParent(b.parent[i] < 0 ? root : bone[b.parent[i]], false);
                rest[i] = b.parent[i] < 0 ? b.head[i] : b.head[i] - b.head[b.parent[i]]; g.localPosition = rest[i]; bone[i] = g;
            }
            smr = root.gameObject.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = b.mesh; smr.bones = bone; smr.rootBone = root; smr.sharedMaterial = CritterArt.Mat(c);
            smr.quality = SkinQuality.Bone4; var bb = b.mesh.bounds; float reach = c.kind == CritKind.Snake ? bb.size.z : bb.size.magnitude * 0.62f;
            smr.localBounds = new Bounds(bb.center, Vector3.one * reach * 2f);
            hips = b.Bone("hips"); if (hips < 0) hips = b.Bone("body"); chest = b.Bone("chest"); neck = b.Bone("neck"); head = b.Bone("head"); tongue = b.Bone("tongue"); jaw = b.Bone("jaw");
            var tl = new List<int>(); for (int i = 1; i < 10; i++) { int k = b.Bone("tail" + i); if (k >= 0) tl.Add(k); } tail = tl.ToArray();
            var lg = new List<Leg>();
            void L(string stem, bool front, float off) { foreach (int s in new[] { 1, -1 }) { string S = s > 0 ? "L" : "R"; int a = b.Bone(stem + S + "_1"); if (a >= 0) lg.Add(new Leg { a = a, b = b.Bone(stem + S + "_2"), c = b.Bone(stem + S + "_3"), side = s, front = front, off = off + (s > 0 ? 0 : Mathf.PI) }); } }
            if (c.kind == CritKind.Spider || c.kind == CritKind.Scorpion) for (int i = 1; i < 5; i++) L("leg" + i, i < 3, (i % 2) * Mathf.PI + i * 0.35f);
            else if (c.kind == CritKind.Mantis) { L("leg1", true, 0); L("leg2", false, Mathf.PI); }
            else { L("fleg", true, 0); L("hleg", false, Mathf.PI); }
            legs = lg.ToArray();
            if (c.kind == CritKind.Snake) { var l = new List<int>(); for (int i = 1; i < 30; i++) { int k = b.Bone("s" + i); if (k >= 0) l.Add(k); } tail = l.ToArray(); thick = bb.size.x * 0.5f; }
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
            var tr = fv.transform; var p = tr.localPosition;
            if (!started || tr.parent != lastParent) { started = true; lastParent = tr.parent; last = p; ResetTrail(); }
            float moved = (p - last).magnitude; last = p; if (moved > 0.3f) { moved = 0; ResetTrail(); }
            bool dead = fv.dead, held = fv.held;
            float speed = moved / Mathf.Max(dt, 0.001f), stride = unit * Stride();
            if (held || dead) speed = 0;
            float wantWalk = dead ? 0 : held ? (fv.flopping ? 0.8f : 0) : Mathf.Clamp01(speed / (stride * 0.35f));
            walk = Mathf.MoveTowards(walk, wantWalk, dt * 5f);
            phase += held ? (fv.flopping ? dt * 13f : 0) : Mathf.Min(speed / stride * Mathf.PI * 2f, 26f) * dt;
            t += dt * (dead ? 0 : 1); eat = Mathf.MoveTowards(eat, 0, dt * 2.6f); fear = Mathf.Lerp(fear, dead ? 0 : fv.puff, 1f - Mathf.Exp(-6f * dt));
            // where it looks: a new spot every few seconds, quickly, then still
            lookT -= dt; if (lookT <= 0) { lookT = Random.Range(0.9f, 4.5f); look = walk > 0.3f ? Random.Range(-10f, 10f) : Random.Range(-38f, 38f); lookX = Random.Range(-14f, 10f); }
            float lk = 1f - Mathf.Exp(-9f * dt); lookYaw = Mathf.Lerp(lookYaw, look, lk); lookPitch = Mathf.Lerp(lookPitch, lookX, lk);
            switch (c.kind)
            {
                case CritKind.Snake: Snake(dt); break;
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

        float Stride() => c.kind == CritKind.Rex ? 0.62f : c.kind == CritKind.Tortoise ? 0.3f : c.kind == CritKind.Spider || c.kind == CritKind.Scorpion ? 0.3f : c.kind == CritKind.Chameleon ? 0.32f : c.kind == CritKind.Snail ? 0.35f : 0.42f;

        /// <summary>Legs that stick out sideways: swing about the upright axis, lifted on the way forward.</summary>
        void Sprawl(float swing, float lift, float k)
        {
            foreach (var l in legs)
            {
                float s = Mathf.Sin(phase + l.off), up = Mathf.Max(0, Mathf.Cos(phase + l.off));
                Rot(l.a, 0, -l.side * swing * s * k, l.side * lift * up * k); Rot(l.b, 0, l.side * swing * 0.45f * s * k, -l.side * lift * 0.5f * up * k); Rot(l.c, 0, l.side * swing * 0.4f * s * k, 0);
            }
        }
        void TailWave(float amp, float idle, float curl = 0)
        {
            for (int i = 0; i < tail.Length; i++)
            {
                float k = (i + 1f) / tail.Length, w = Mathf.Sin(phase - i * 0.75f - 0.6f) * amp * walk, d = N(t * 0.35f + 7f, i * 0.23f + seed) * idle * (0.4f + k);
                Rot(tail[i], curl * k, w + d, 0);
            }
        }
        void Breathe(int i, float k, float hz) { if (i >= 0) { float s = 1f + Mathf.Sin(t * hz) * k; bone[i].localScale = new Vector3(s, 1f + (s - 1f) * 1.4f, 1f); } }

        void Lizard()
        {
            float w = walk, s = Mathf.Sin(phase);
            Sprawl(30f, 22f, w); Rot(hips, 0, -7f * s * w, 0); Rot(chest, 0, 13f * s * w, 0);
            float bob = c.climbs || w > 0.2f ? 0 : Mathf.Max(0, Mathf.Sin(t * 7f)) * Mathf.Max(0, N(t * 0.12f, seed) - 0.25f) * 22f; // push-ups with the head
            float bite = Mathf.Sin(eat * Mathf.PI);
            Rot(neck, lookPitch * 0.4f - fear * 8f + bite * 16f - bob, lookYaw * 0.4f - 5f * s * w, 0); Rot(head, lookPitch * 0.6f - fear * 10f - bite * 6f, lookYaw * 0.6f - 4f * s * w, lookYaw * 0.12f);
            TailWave(15f, 9f); Breathe(chest, 0.012f, 4.6f);
            if (tongue >= 0) bone[tongue].localPosition = rest[tongue] + new Vector3(0, 0, Mathf.Max(bite, Mathf.Max(0, Mathf.Sin(t * 1.3f) - 0.93f) * 12f) * 0.05f);
            int fl = b.Bone("frillL"); if (fl >= 0)
            {
                float open = Mathf.Clamp01(Mathf.Max(fear * 1.6f, (N(t * 0.1f, seed + 9f) - 0.55f) * 4f)), shut = (1f - open) * 74f; var sc = new Vector3(1f, Mathf.Lerp(0.55f, 1f, open), 1f);
                Rot(fl, 0, shut, 0); Rot(b.Bone("frillR"), 0, -shut, 0); bone[fl].localScale = sc; bone[b.Bone("frillR")].localScale = sc;
            }
            int cs = b.Bone("case"); if (cs >= 0) Rot(cs, Mathf.Sin(phase) * 14f * w + Mathf.Sin(t * 1.1f) * 3f, 0, 0);
        }

        void Chameleon(float dt)
        {
            // two steps forward, one back: it rocks like a leaf in the wind
            float w = walk, rock = Mathf.Sin(t * 3.1f) * (0.35f + 0.65f * w);
            bone[hips].localPosition = rest[hips] + new Vector3(0, 0, rock * 0.012f); Rot(hips, rock * 1.6f, 0, Mathf.Sin(t * 1.55f) * 1.5f);
            foreach (var l in legs) { float s = Mathf.Sin(phase + l.off), up = Mathf.Max(0, Mathf.Cos(phase + l.off)); Rot(l.a, -rock * 1.6f - 26f * s * w, 0, l.side * 10f * up * w); Rot(l.b, 14f * s * w - 24f * up * w, 0, 0); Rot(l.c, 10f * s * w, 0, 0); }
            Rot(neck, lookPitch * 0.3f, lookYaw * 0.25f, 0); Rot(head, lookPitch * 0.4f, lookYaw * 0.35f, 0);
            for (int i = 0; i < tail.Length; i++) Rot(tail[i], (Mathf.Sin(t * 0.7f + i * 0.4f) * 2.5f) * (i == 0 ? 1f : 0.7f), N(t * 0.3f, i + seed) * 3f, 0);
            // the eyes look about on their own
            for (int k = 0; k < 2; k++) { int e = b.Bone(k == 0 ? "eyeL" : "eyeR"); if (e < 0) continue; float q = Mathf.Floor(t * (0.8f + k * 0.23f) + k * 0.5f); Rot(e, 0, 0, 0); bone[e].localRotation = Quaternion.Slerp(eye[k], Quaternion.Euler(N(q * 3.7f, 1f + k) * 45f, N(q * 5.1f, 8f + k) * 50f, 0), 1f - Mathf.Exp(-14f * dt)); eye[k] = bone[e].localRotation; }
            if (tongue >= 0) { float z = eat > 0 ? Mathf.Sin(Mathf.Clamp01(eat) * Mathf.PI) : 0; z *= z; bone[tongue].localPosition = rest[tongue] + new Vector3(0, 0, 0.24f * z); bone[tongue].localScale = new Vector3(1, 1, 1f + 3.6f * z); }
        }
        readonly Quaternion[] eye = { Quaternion.identity, Quaternion.identity };

        void Tortoise()
        {
            float w = walk * (1f - fear), hide = Mathf.Clamp01(fear * 1.4f);
            foreach (var l in legs)
            {
                float s = Mathf.Sin(phase + l.off), up = Mathf.Max(0, Mathf.Cos(phase + l.off));
                Rot(l.a, 0, -l.side * 24f * s * w, l.side * 14f * up * w); Rot(l.b, 0, l.side * 8f * s * w, 0); bone[l.a].localScale = Vector3.one * (1f - hide * 0.45f);
            }
            Rot(hips, Mathf.Sin(phase * 2f) * 1.2f * w, 0, Mathf.Sin(phase) * 2.2f * w); bone[hips].localPosition = rest[hips] - new Vector3(0, hide * 0.035f, 0);
            float bite = Mathf.Sin(eat * Mathf.PI) + Mathf.Max(0, Mathf.Sin(t * 5f)) * eat;
            if (neck >= 0) { bone[neck].localPosition = rest[neck] - new Vector3(0, hide * 0.02f, hide * 0.13f); bone[neck].localScale = Vector3.one * (1f - hide * 0.3f); }
            Rot(neck, lookPitch * 0.4f + bite * 20f, lookYaw * 0.35f * (1f - hide), 0); Rot(head, lookPitch * 0.3f - bite * 10f, lookYaw * 0.4f * (1f - hide), 0); TailWave(10f, 8f);
        }

        void Frog(float dt, float speed)
        {
            // it doesn't walk: it leaps, lands, thinks
            bool leap = !fv.held && speed > unit * 0.55f;
            if (hop >= 1f && leap) hop = 0f; if (hop < 1f) hop = Mathf.Min(1f, hop + dt / 0.32f);
            float a = hop < 1f ? Mathf.Sin(hop * Mathf.PI) : 0, stretch = hop < 1f ? Mathf.Clamp01(Mathf.Sin(Mathf.Min(1f, hop * 1.35f) * Mathf.PI)) : 0, wig = fv.held && fv.flopping ? Mathf.Sin(t * 16f) * 0.5f + 0.5f : 0; stretch = Mathf.Max(stretch, wig);
            bone[hips].localPosition = rest[hips] + new Vector3(0, a * 0.42f, 0); Rot(hips, (hop < 0.5f ? -1f : 0.7f) * a * 24f, 0, 0);
            foreach (var l in legs)
                if (l.front) { Rot(l.a, stretch * 30f, l.side * -stretch * 34f, l.side * stretch * 14f); Rot(l.b, 0, -l.side * stretch * 20f, 0); }
                else { Rot(l.a, 0, l.side * stretch * 78f, -l.side * stretch * 8f); Rot(l.b, 0, -l.side * stretch * 128f, 0); Rot(l.c, stretch * 40f, l.side * stretch * 60f, 0); }
            float gulp = Mathf.Sin(t * 9f) * (hop >= 1f ? 0.022f : 0) * (0.6f + 0.4f * Mathf.Sin(t * 0.7f)), bite = Mathf.Sin(eat * Mathf.PI);
            if (chest >= 0) bone[chest].localScale = new Vector3(1f + gulp * 0.5f + fear * 0.1f, 1f + gulp + fear * 0.12f, 1f + gulp * 0.3f);
            Rot(chest, -bite * 10f, 0, 0); Rot(head, lookPitch * 0.3f + bite * 18f, lookYaw * 0.3f, 0);
        }

        void Spider()
        {
            Sprawl(17f, 20f, walk); float threat = Mathf.Clamp01(fear * 1.5f);
            Rot(hips, -threat * 20f + Mathf.Sin(t * 1.2f) * 0.8f, 0, 0); bone[hips].localPosition = rest[hips] + new Vector3(0, Mathf.Sin(t * 1.7f) * 0.004f + threat * 0.03f, 0);
            for (int i = 0; i < 4 && i < legs.Length; i++)
            {
                var l = legs[i]; if (i > 1 && threat <= 0) break; float feel = i < 2 ? Mathf.Max(0, N(t * 0.5f + i * 3f, seed)) * (1f - walk) * 16f : 0, up = i < 2 ? threat * 46f : 0;
                if (up + feel > 0.1f) bone[l.a].localRotation = bone[l.a].localRotation * Quaternion.Euler(-(up + feel), 0, 0);
            }
            for (int k = 0; k < 2; k++) { string S = k == 0 ? "L" : "R"; float w = Mathf.Sin(t * 3f + k * 1.7f) * 7f + eat * Mathf.Sin(t * 20f + k * 3f) * 14f; Rot(b.Bone("palp" + S + "_1"), w, 0, 0); Rot(b.Bone("palp" + S + "_2"), -w * 0.6f, 0, 0); }
            int ab = b.Bone("abd"); Rot(ab, Mathf.Sin(t * 1.1f) * 2f, Mathf.Sin(phase) * 4f * walk, 0);
        }

        void Scorpion()
        {
            Sprawl(18f, 18f, walk); float threat = Mathf.Clamp01(fear * 1.5f);
            for (int i = 0; i < tail.Length; i++) Rot(tail[i], Mathf.Sin(t * 1.3f - i * 0.3f) * 2.5f + threat * (i < 2 ? -9f : 7f) + (i > 2 ? Mathf.Max(0, Mathf.Sin(t * 9f)) * threat * 12f : 0), Mathf.Sin(phase * 0.5f + t * 0.8f - i * 0.4f) * 4f, 0);
            for (int k = 0; k < 2; k++)
            {
                string S = k == 0 ? "L" : "R"; float sd = k == 0 ? 1 : -1, o = Mathf.Max(0, Mathf.Sin(t * 0.9f + k * 2.2f)), snap = threat > 0.2f || eat > 0 ? 0.5f + 0.5f * Mathf.Sin(t * 14f + k * 2f) : o * o;
                Rot(b.Bone("arm" + S + "_1"), -threat * 24f + Mathf.Sin(t * 1.1f + k) * 4f, -sd * threat * 14f + Mathf.Sin(phase + k * 3f) * 5f * walk, 0); Rot(b.Bone("arm" + S + "_2"), Mathf.Sin(t * 1.4f + k * 2f) * 4f, 0, 0); Rot(b.Bone("claw" + S), 0, Mathf.Sin(t * 0.8f + k) * 6f, 0);
                Rot(b.Bone("nip" + S), 0, sd * -snap * 26f, 0);
            }
            bone[hips].localPosition = rest[hips] + new Vector3(0, Mathf.Sin(t * 1.9f) * 0.003f, 0);
        }

        void Mantis()
        {
            float sway = Mathf.Sin(t * 1.6f) * (0.6f + 0.4f * Mathf.Sin(t * 0.37f));
            Sprawl(20f, 16f, walk); Rot(hips, 0, 0, sway * 5f); bone[hips].localPosition = rest[hips] + new Vector3(sway * 0.018f, 0, 0);
            Rot(b.Bone("thorax"), -fear * 14f + Mathf.Sin(t * 0.9f) * 2f, 0, sway * 4f); Rot(head, lookPitch, lookYaw * 1.6f, -sway * 8f); Rot(b.Bone("abd"), Mathf.Sin(t * 1.3f) * 3f - fear * 14f, 0, 0);
            for (int k = 0; k < 2; k++) { string S = k == 0 ? "L" : "R"; float sd = k == 0 ? 1 : -1, strike = Mathf.Sin(eat * Mathf.PI), rub = Mathf.Sin(t * 5f + k * Mathf.PI) * Mathf.Max(0, N(t * 0.2f, seed)) * 6f; Rot(b.Bone("arm" + S + "_1"), strike * -38f + rub - fear * 30f, -sd * fear * -30f, 0); Rot(b.Bone("arm" + S + "_2"), strike * 60f - rub, 0, 0); Rot(b.Bone("arm" + S + "_3"), -strike * 66f, 0, 0); }
        }

        void Snail()
        {
            float hide = Mathf.Clamp01(fear * 1.6f);
            for (int i = 1; i < 5; i++) { int k = b.Bone("foot" + i); if (k >= 0) { float w = Mathf.Sin(phase * 1.5f + i * 1.3f) * walk; bone[k].localScale = new Vector3(1f + w * 0.03f, 1f + w * 0.05f, 1f); } }
            int fr = b.Bone("foot1"); Rot(fr, lookPitch * 0.3f + eat * Mathf.Sin(t * 8f) * 6f, lookYaw * 0.4f, 0);
            for (int k = 0; k < 2; k++) { string S = k == 0 ? "L" : "R"; int a = b.Bone("stalk" + S + "_1"), e = b.Bone("stalk" + S + "_2"); Rot(a, N(t * 0.5f, 3f + k) * 16f, N(t * 0.45f, 9f + k) * 18f, 0); Rot(e, N(t * 0.6f, 5f + k) * 14f, N(t * 0.7f, 2f + k) * 14f, 0); if (a >= 0) bone[a].localScale = Vector3.one * (1f - hide * 0.75f); }
            Rot(b.Bone("shell"), Mathf.Sin(phase * 1.5f) * 1.5f * walk + hide * 5f, 0, Mathf.Sin(phase * 0.75f) * 2.5f * walk);
        }

        void Rex()
        {
            float w = walk, s = Mathf.Sin(phase), roar = Mathf.Max(fear, Mathf.Clamp01((N(t * 0.16f, seed) - 0.42f) * 5f) * (1f - w)), chew = Mathf.Abs(Mathf.Sin(t * 9f)) * eat;
            foreach (var l in legs) { float q = Mathf.Sin(phase + (l.side > 0 ? 0 : Mathf.PI)), up = Mathf.Max(0, Mathf.Cos(phase + (l.side > 0 ? 0 : Mathf.PI))); Rot(l.a, -34f * q * w, 0, 0); Rot(l.b, 20f * q * w + 34f * up * w, 0, 0); Rot(l.c, 12f * q * w - 26f * up * w, 0, 0); }
            bone[hips].localPosition = rest[hips] + new Vector3(0, Mathf.Abs(Mathf.Cos(phase)) * 0.018f * w, 0); Rot(hips, 3f * w, -5f * s * w, 4f * s * w); Rot(chest, roar * -8f, 6f * s * w, 0);
            Rot(neck, lookPitch * 0.4f - roar * 14f, lookYaw * 0.4f, 0); Rot(head, lookPitch * 0.4f - roar * 10f + Mathf.Sin(eat * Mathf.PI) * 14f, lookYaw * 0.5f, 0); Rot(jaw, Mathf.Max(roar * (22f + Mathf.Sin(t * 24f) * 3f), chew * 18f), 0, 0);
            for (int k = 0; k < 2; k++) { string S = k == 0 ? "L" : "R"; Rot(b.Bone("arm" + S + "_1"), Mathf.Sin(t * (roar > 0.2f ? 18f : 2.2f) + k * 2f) * (6f + roar * 20f), 0, 0); Rot(b.Bone("arm" + S + "_2"), Mathf.Sin(t * 2.7f + k) * 8f, 0, 0); }
            TailWave(9f, 9f);
        }

        // ------------------------------------------------------------------ snakes: every ring of the body goes where the head has been
        readonly List<Vector3> trail = new List<Vector3>(); // newest first, in the space the snake lives in
        float thick; bool coiled;
        void ResetTrail()
        {
            if (c.kind != CritKind.Snake) return; trail.Clear(); coiled = false;
            var q = Quaternion.Euler(0, fv.transform.localEulerAngles.y, 0); var o = fv.transform.localPosition; float L = b.mesh.bounds.size.z;
            CritterArt.Coil(0, thick, out var p0, out var f0); var turn = q * Quaternion.Inverse(Quaternion.LookRotation(f0));
            for (float s = 0; s < L * 1.1f; s += 0.03f) { CritterArt.Coil(s, thick, out var p, out _); trail.Add(o + turn * (p - p0) * unit); }
        }

        void Snake(float dt)
        {
            var tr = fv.transform; int n = tail.Length; float hz = b.head[tail[0]].z;
            if (fv.held || fv.dead)
            {
                coiled = true;
                for (int i = 0; i < n; i++)
                {
                    CritterArt.Coil(hz - b.head[tail[i]].z, thick, out var p, out var f, Mathf.Sin(t * 0.8f) * 0.25f); p.y = b.head[tail[i]].y + (fv.flopping && !fv.dead ? Mathf.Sin(t * 9f - i * 0.8f) * 0.03f : 0);
                    bone[tail[i]].SetPositionAndRotation(root.TransformPoint(p), root.rotation * Quaternion.LookRotation(f, Vector3.up));
                }
            }
            else
            {
                if (coiled) ResetTrail();
                var par = tr.parent; var hp = tr.localPosition; float step = 0.022f * unit;
                if (trail.Count == 0) ResetTrail();
                if ((trail[0] - hp).sqrMagnitude > step * step) { trail.Insert(0, hp); int max = Mathf.CeilToInt(b.mesh.bounds.size.z / 0.02f) + 60; if (trail.Count > max) trail.RemoveRange(max, trail.Count - max); }
                float k2 = unit * tr.localScale.x; int j = 0; Vector3 a = hp, prev = hp; float gone = 0; Vector3 up = tr.localRotation * Vector3.up; if (up.y > 0.5f) up = Vector3.up;
                for (int i = 0; i < n; i++)
                {
                    float want = (hz - b.head[tail[i]].z) * k2; Vector3 q = a;
                    while (j < trail.Count) { float d = (trail[j] - a).magnitude; if (gone + d >= want) { q = Vector3.Lerp(a, trail[j], (want - gone) / Mathf.Max(1e-5f, d)); break; } gone += d; a = trail[j]; j++; q = a; }
                    if (j < trail.Count) { gone = want; a = q; }
                    var dir = i == 0 ? tr.localRotation * Vector3.forward : prev - q; if (i > 0 && dir.sqrMagnitude < 1e-9f) dir = tr.localRotation * Vector3.forward;
                    if (i == 0 && trail.Count > 3) dir = (hp - trail[Mathf.Min(3, trail.Count - 1)]).normalized + dir * 0.6f;
                    prev = q; var pos = q + up * b.head[tail[i]].y * k2; var rot = Quaternion.LookRotation(dir, up);
                    // a muscle wave runs down the body while it crawls
                    if (par != null) { pos = par.TransformPoint(pos); rot = par.rotation * rot; }
                    bone[tail[i]].SetPositionAndRotation(pos, rot);
                }
            }
            float bite = Mathf.Sin(eat * Mathf.PI), rear = fear * 16f + Mathf.Max(0, N(t * 0.18f, seed)) * 12f * (1f - walk);
            Rot(head, -rear * 0.5f + lookPitch * 0.35f - bite * 10f, lookYaw * 0.55f, 0); bone[head].localPosition = rest[head] + new Vector3(0, rear * 0.0012f, bite * 0.05f);
            if (tongue >= 0) { float f = Mathf.Sin(t * 1.7f + seed) > 0.62f ? 1f : 0f; f *= 0.6f + 0.4f * Mathf.Sin(t * 26f); bone[tongue].localPosition = rest[tongue] + new Vector3(0, 0, 0.075f * f); Rot(tongue, Mathf.Sin(t * 26f) * 12f * f, 0, 0); }
        }
    }
}
