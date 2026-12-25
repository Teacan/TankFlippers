using UnityEngine;

namespace TF
{
    /// <summary>How somebody walks.</summary>
    public enum Gait { Normal, Shuffle, Strut, Waddle, Bouncy, March, Sneak, Glide, Slouch, Cowboy, Jog, Float }

    /// <summary>What somebody does with their arms while nothing happens.</summary>
    public enum Habit { Hang, Hips, Behind, Cross, Clasp, Pockets }

    /// <summary>What somebody carries about in the left hand.</summary>
    public enum Holds { Nothing, Bag, Stick, Mug, Snack, Lantern, Tentacle }

    /// <summary>Little things people do when they stand about.</summary>
    public enum Gesture { None, Watch, Scratch, Hips, Cross, Behind, Chin, Shrug, Look, Flex, Kiss, Sip, Glasses, Beard, Bow, Stretch, Tap,
        Hop, Laugh, Wipe }

    /// <summary>Moves a figure of NpcArt: a walk whose feet stay where they are put down, elbows and knees, hands that find the hip, the
    /// chin or
    /// the phone on any body, small habits while standing about. CharRig calls `Step` once a frame.</summary>
    public sealed class NpcMotion
    {
        struct Walk
        {
            /// <summary>Length of a step, how high the foot comes up, bounce, sway to the standing leg (metres on a grown-up), degrees the
            /// body rolls and
            /// turns, the arms swing and their elbows are bent, lean, how hunched the back is, feet apart, share of a step on the
            /// ground.</summary>
            public float stride, lift, bob, sway, roll, yaw, arm, elbow, lean, hunch, apart, duty;
        }

        static Walk W(float stride, float lift, float bob, float sway, float roll, float yaw, float arm, float elbow, float lean,
            float hunch,
            float apart = 0f, float duty = 0.6f) => new Walk { stride = stride, lift = lift, bob = bob, sway = sway, roll = roll, yaw = yaw,
                arm = arm, elbow = elbow, lean = lean, hunch = hunch, apart = apart, duty = duty };

        static readonly Walk[] Walks =
        {
            W(1.00f, 0.060f, 0.012f, 0.018f, 2.5f, 7f, 27f, 22f, 2f, 0f),             // Normal
            W(0.50f, 0.018f, 0.004f, 0.022f, 5.0f, 5f, 9f, 40f, 5f, 7f, 0.01f, 0.68f), // Shuffle
            W(1.08f, 0.055f, 0.022f, 0.030f, 5.0f, 11f, 34f, 16f, -4f, -4f, 0.02f),   // Strut
            W(0.72f, 0.040f, 0.012f, 0.042f, 10f, 12f, 18f, 24f, -2f, 0f, 0.03f),     // Waddle
            W(0.95f, 0.095f, 0.050f, 0.012f, 3.0f, 8f, 36f, 58f, 1f, 0f, 0f, 0.52f),  // Bouncy
            W(1.05f, 0.105f, 0.018f, 0.008f, 1.0f, 5f, 42f, 26f, -1f, -4f),           // March
            W(0.85f, 0.130f, 0.030f, 0.020f, 3.0f, 10f, 8f, 100f, 13f, 12f, 0.01f),   // Sneak
            W(0.60f, 0.016f, 0.003f, 0.010f, 1.0f, 4f, 7f, 14f, -1f, -3f, 0f, 0.66f),  // Glide
            W(0.90f, 0.030f, 0.014f, 0.026f, 4.0f, 6f, 15f, 14f, 6f, 13f),            // Slouch
            W(0.95f, 0.050f, 0.014f, 0.034f, 5.5f, 9f, 24f, 24f, -3f, -3f, 0.045f),   // Cowboy
            W(0.90f, 0.110f, 0.055f, 0.010f, 2.0f, 9f, 40f, 95f, 5f, 0f, 0f, 0.45f),  // Jog
            W(1.00f, 0f, 0f, 0f, 1.0f, 3f, 5f, 26f, 6f, 2f),                          // Float
        };

        /// <summary>One arm this frame: where the shoulder, the elbow and the wrist turn to.</summary>
        struct Arm { public Quaternion up, fore, hand; public float curl; }

        readonly CharRig rig;
        readonly Person who;
        readonly NpcArt.Model m;
        readonly Transform root, body, chest, head, spin;
        readonly Transform[] arm = new Transform[2], fore = new Transform[2], hand = new Transform[2], grip = new Transform[2],
            leg = new Transform[2], shin = new Transform[2], foot = new Transform[2]; // 0 = right (+x), 1 = left
        readonly MeshFilter face;
        readonly Walk g;
        readonly Vector3 chestAt, sh;      // the chest's joint and the right shoulder, in the resting pose
        readonly float hip, legX, ankle, thigh, calf, upper, lower, handK, hang, neck, headK, seed;
        readonly Arm[] want = new Arm[2];

        float time, v, walk, phase, turn, yawWas, legLen, sitK, spinA;
        bool fresh = true;
        Gesture gest;
        float gestT, gestLen, nextGest = 3f, talkStyle, mouthT;
        bool mouthOpen;
        int shown;
        Vector2 idleLook;
        float idleLookT;

        // ---- for whoever sets a scene (ClinicView): all of it only counts while rig.emote is 5
        /// <summary>Height of the hips over the figure's own origin when seated, how far it leans, 0..1 how frightened, how much a foot
        /// taps, whether a hand is on
        /// a sore cheek; lying = in the dentist's chair, pain 0..1.</summary>
        public float seat = 0.27f, seatLean = -6f, fright, tap, pain;
        public bool soreCheek, lying;
        /// <summary>Emote 4 (work): where the hands work, in the rig's own space (zero = in front of the chest).</summary>
        public Vector3 workAt;

        public NpcMotion(CharRig rig, Person who, NpcArt.Model m, Transform[] bones, MeshFilter face)
        {
            this.rig = rig;
            this.who = who;
            this.m = m;
            this.face = face;
            root = rig.transform;
            Transform B(string n)
            {
                int i = m.Bone(n);
                return i < 0 ? null : bones[i];
            }
            Vector3 At(string n) => m.at[m.Bone(n)];
            body = B("Body");
            chest = B("Chest");
            head = B("Head");
            spin = B("spin");
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "R" : "L";
                arm[i] = B("Arm" + s);
                fore[i] = B("Fore" + s);
                hand[i] = B("Hand" + s);
                grip[i] = B("Grip" + s);
                leg[i] = B("Leg" + s);
                shin[i] = B("Shin" + s);
                foot[i] = B("Foot" + s);
                want[i] = new Arm { up = Quaternion.identity, fore = Quaternion.identity, hand = Quaternion.identity };
            }
            chestAt = At("Chest");
            sh = At("ArmR");
            hip = At("LegR").y;
            legX = At("LegR").x;
            ankle = At("FootR").y;
            thigh = hip - At("ShinR").y;
            calf = At("ShinR").y - ankle;
            legLen = thigh + calf;
            upper = sh.y - At("ForeR").y;
            lower = At("ForeR").y - At("HandR").y;
            handK = (At("HandR").y - At("GripR").y) / 0.098f;
            neck = m.neck.y;
            headK = m.headK;
            g = Walks[(int)who.gait];
            // hanging arms have to clear hips and skirts
            float reach = upper + lower + 0.09f, low = sh.y - reach, wide = 0;
            for (float y = low; y < sh.y - reach * 0.45f; y += 0.03f) wide = Mathf.Max(wide, m.trunk.Side(y));
            hang = Mathf.Clamp(Mathf.Asin(Mathf.Clamp((wide + 0.055f - sh.x) / reach, 0f, 0.6f)) * Mathf.Rad2Deg, 4f, 32f) + who.armOut;
            seed = Tex.Hash(who.no, 5, 11) * 40f;
            time = seed;
            nextGest = 1.5f + Tex.Hash(who.no, 7, 3) * 5f;
        }

        static float Ease(float t) => t <= 0 ? 0 : t >= 1 ? 1 : t * t * (3f - 2f * t);
        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        float Wave(float speed, float phase = 0f) => Mathf.Sin(time * speed + seed + phase);
        float K(float rate, float dt) => fresh ? 1f : 1f - Mathf.Exp(-rate * dt);

        // ------------------------------------------------------------------ arms
        /// <summary>An arm by its joints: forward, out to the side, turned inwards, elbow bent (degrees).</summary>
        void Swing(int i, float forward, float side, float inward, float elbow, float curl = 10f, float wristIn = 0f, float wristFwd = 0f)
        {
            float s = i == 0 ? 1f : -1f;
            want[i] = new Arm
            {
                up = E(-forward, 0, side * s) * Quaternion.AngleAxis(-inward * s, Vector3.up), fore = E(-elbow, 0, 0),
                hand = E(-wristFwd, 0, -wristIn * s), curl = curl,
            };
        }

        /// <summary>The palm goes to p (resting-pose space of the chest), the fingers point along d, the palm looks towards n, the elbow
        /// towards
        /// `pole`. Everything as for the right arm: the left one mirrors it.</summary>
        void Reach(int i, Vector3 p, Vector3 d, Vector3 n, Vector3 pole, float curl = 15f)
        {
            if (i == 1) { p.x = -p.x; d.x = -d.x; n.x = -n.x; pole.x = -pole.x; }
            ReachTo(i, p, d, n, pole, curl);
        }

        void ReachTo(int i, Vector3 p, Vector3 d, Vector3 n, Vector3 pole, float curl)
        {
            d.Normalize();
            n = (n - d * Vector3.Dot(n, d)).normalized;
            var s = V(i == 0 ? sh.x : -sh.x, sh.y, sh.z);
            var to = p - d * (0.072f * handK) - n * (0.03f * handK) - s;
            // (an elbow bent further than that crumples the sleeve)
            float len = Mathf.Clamp(to.magnitude, (upper + lower) * 0.45f, upper + lower - 0.003f);
            var dir = to.sqrMagnitude > 1e-6f ? to.normalized : Vector3.down;
            float a = (upper * upper - lower * lower + len * len) / (2f * len), h = Mathf.Sqrt(Mathf.Max(0, upper * upper - a * a));
            var side = pole - dir * Vector3.Dot(pole, dir);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.back;
            var elbow = dir * a + side * h;
            var u = elbow.normalized;
            var f = (dir * len - elbow).normalized;
            var bend = f - u * Vector3.Dot(f, u);
            bend = bend.sqrMagnitude > 1e-6f ? bend.normalized : -side;
            var up = Quaternion.LookRotation(bend, -u);
            var fo = E(-Vector3.Angle(u, f), 0, 0);
            var palm = Quaternion.LookRotation(i == 0 ? Vector3.Cross(n, d) : Vector3.Cross(d, n), -d);
            var q = Quaternion.Inverse(up * fo) * palm;
            // half of the wrist's turn belongs to the forearm
            float tw = Mathf.DeltaAngle(0, 2f * Mathf.Atan2(q.y, q.w) * Mathf.Rad2Deg);
            var half = Quaternion.AngleAxis(tw * 0.5f, Vector3.up);
            want[i] = new Arm { up = up, fore = fo * half, hand = Quaternion.Inverse(half) * q, curl = curl };
        }

        /// <summary>The same with a point and directions in head space (0 = the neck joint; it follows the head).</summary>
        void ReachHead(int i, Vector3 p, Vector3 d, Vector3 n, Vector3 pole, float curl = 15f)
        {
            if (i == 1) { p.x = -p.x; d.x = -d.x; n.x = -n.x; pole.x = -pole.x; }
            var q = Quaternion.Inverse(chest.rotation) * head.rotation;
            var at = chest.InverseTransformPoint(head.TransformPoint(p * headK)) + chestAt;
            ReachTo(i, at, q * d, q * n, pole, curl);
        }

        /// <summary>The same with a point in the rig's own space (hands on knees, a wheel).</summary>
        void ReachRoot(int i, Vector3 p, Vector3 d, Vector3 n, Vector3 pole, float curl = 15f)
        {
            if (i == 1) { p.x = -p.x; d.x = -d.x; n.x = -n.x; pole.x = -pole.x; }
            var q = Quaternion.Inverse(chest.rotation) * root.rotation;
            ReachTo(i, chest.InverseTransformPoint(root.TransformPoint(p)) + chestAt, q * d, q * n, pole, curl);
        }

        // ---- things hands do; i = 0 right, 1 left
        void OnHip(int i)
        {
            float y = Mathf.Lerp(hip, neck, 0.3f);
            Reach(i, V(m.trunk.Side(y) + 0.005f, y, 0.02f), V(-0.25f, -0.45f, 0.85f), V(-1, 0, 0), V(1f, 0, -0.55f), 30f);
        }

        void Folded(int i)
        {
            // one hand over the other in front of the belly
            float y = sh.y - (upper + lower) * 0.66f, z = m.trunk.Front(y);
            Reach(i, V(i == 0 ? 0.0f : -0.01f, y + (i == 0 ? 0 : 0.012f), z + (i == 0 ? 0.012f : 0.07f)), V(-0.9f, -0.3f, 0.05f),
                V(0, 0, -1),
                V(0.8f, -0.5f, -0.3f), 25f);
        }

        void AtBack(int i)
        {
            float y = Mathf.Lerp(hip, neck, 0.16f), z = m.trunk.Back(y);
            Reach(i, V(-0.02f, y + (i == 0 ? 0.03f : 0f), z - (i == 0 ? 0.055f : 0.11f)), V(-0.85f, -0.45f, 0), V(0, 0, -1),
                V(0.8f, -0.1f, -0.9f), 45f);
        }

        void Crossed(int i)
        {
            float y = sh.y - upper * 0.86f, z = m.trunk.Front(y);
            if (i == 0) Reach(0, V(-sh.x + 0.05f, y, z + 0.02f), V(-0.95f, 0.12f, -0.2f), V(0, 0, -1), V(0.75f, -0.8f, 0.1f), 35f);
            else Reach(1, V(-sh.x + 0.07f, y + 0.035f, z + 0.085f), V(-0.95f, 0.22f, -0.25f), V(0, -0.1f, -1), V(0.75f, -0.8f, 0.2f), 35f);
        }

        void InPocket(int i)
        {
            float y = Mathf.Lerp(hip, neck, 0.2f);
            // (the wrist at the opening, the hand itself inside)
            Reach(i, V(0.075f, y, m.trunk.Front(y) - 0.055f), V(-0.75f, -0.6f, -0.3f), V(-0.2f, 0, -1), V(1f, -0.1f, -0.4f), 30f);
        }

        void Open(int i, float up, float outwards, float fwd)
        {
            Reach(i, V(sh.x + 0.05f + outwards, sh.y - upper * 0.75f + up, sh.z + lower * 0.95f + fwd), V(0.12f, 0.25f, 1f),
                V(-0.35f, 0.9f, -0.1f),
                V(0.7f, -1f, -0.3f), 4f);
        }

        /// <summary>The left hand and what it always holds: the arm is not free for much else.</summary>
        bool Busy()
        {
            float s = Mathf.Cos(phase * Mathf.PI * 2f) * walk;
            switch (who.holds)
            {
                case Holds.Bag:
                    Swing(1, 14f + s * 6f, hang * 0.6f, 32f, 82f, 40f);
                    return true;
                case Holds.Stick:
                {
                    // the stick stands still while the other foot is in the air
                    float f = -Mathf.Cos(phase * Mathf.PI * 2f) * 0.09f * walk, up = Mathf.Max(0,
                        Mathf.Sin(phase * Mathf.PI * 2f)) * 0.035f * walk;
                    float y = sh.y - upper - lower - 0.075f * handK;
                    Reach(1, V(sh.x + 0.05f, y + 0.012f + up, sh.z + 0.05f + f), Vector3.down, V(-1, 0, 0), V(0.6f, 0, -1f), 55f);
                    return true;
                }
                case Holds.Mug:
                    Reach(1, V(sh.x - 0.03f, sh.y - upper * 0.92f + Wave(1.3f) * 0.006f, sh.z + m.trunk.Front(sh.y - upper) + 0.09f),
                        V(-0.25f, 0, 1f),
                        V(-1f, 0, -0.2f), V(0.8f, -1f, -0.4f), 45f);
                    return true;
                case Holds.Snack:
                    Reach(1, V(sh.x - 0.02f, sh.y - upper * 0.8f, sh.z + lower * 0.9f), V(-0.35f, 0.5f, 0.8f), V(-0.9f, 0.1f, -0.4f),
                        V(0.8f, -1f, -0.3f), 40f);
                    return true;
                case Holds.Lantern:
                    Reach(1, V(sh.x + 0.06f, sh.y - upper * 0.35f + Wave(0.9f) * 0.02f, sh.z + lower * 1.25f), V(0.1f, -0.75f, 0.7f),
                        V(-1f, 0, 0),
                        V(0.8f, -1f, -0.3f), 60f);
                    return true;
                case Holds.Tentacle:
                    Swing(1, 24f + Wave(1.1f) * 10f + s * 12f, hang + 14f + Wave(0.8f, 2f) * 8f, 20f, 46f + Wave(1.6f, 1f) * 18f);
                    return true;
            }
            return false;
        }

        /// <summary>For pictures: so many double steps further, or one of the little things, now and for good.</summary>
        internal void Skip(float steps) => phase = steps;

        internal void Do(Gesture g)
        {
            gest = g;
            gestT = 0;
            gestLen = 2.2f;
            if (g == Gesture.None) nextGest = 99f;
        }

        // ------------------------------------------------------------------ the frame
        public void Step(float dt)
        {
            time += dt;
            float size = root.localScale.x, sp = Mathf.Clamp(rig.speed, 0, 6) / Mathf.Max(0.2f, size);
            int emote = rig.emote;
            bool reacting = rig.react >= 0, sits = emote == 5 || emote == 9, down = emote == 8;
            v = fresh ? sp : Mathf.MoveTowards(v, sp, dt * 9f);
            float yawNow = root.eulerAngles.y;
            if (dt > 0) turn = Mathf.Lerp(turn, Mathf.Abs(Mathf.DeltaAngle(yawWas, yawNow)) / dt, K(10f, dt));
            yawWas = yawNow;
            if (fresh) turn = 0;
            bool still = sits || down;
            walk = Mathf.MoveTowards(walk, still ? 0 : Mathf.Max(Mathf.Clamp01(v / 0.45f), Mathf.Clamp01((turn - 50f) / 90f) * 0.8f),
                dt * 5f);
            sitK = Mathf.MoveTowards(sitK, sits ? 1f : 0f, fresh ? 1f : dt * 5f);
            // how far one foot reaches to the front and to the back, and so how many steps it takes
            float duty = v > 2f ? 0.46f : g.duty, reach = hip * Mathf.Clamp(0.22f + 0.16f * v, 0.2f, 0.52f) * g.stride;
            float rate = v > 0.1f ? Mathf.Min(v * duty / (2f * Mathf.Max(0.02f, reach)), 3.2f) : 1.6f;
            if (walk > 0.001f) phase = Mathf.Repeat(phase + rate * dt, 1f);
            reach = v > 0.05f ? v * duty / (2f * rate) : 0f;

            float ph = phase * Mathf.PI * 2f, c = Mathf.Cos(ph), s = Mathf.Sin(ph), scale = hip / 0.6f;
            float breath = Mathf.Sin(time * 1.9f), stand = 1f - walk;
            // ---- the trunk
            var off = V(g.sway * scale * s * walk + Wave(0.42f) * 0.014f * stand, 0, 0);
            float drop = legLen - Mathf.Sqrt(Mathf.Max(0.01f, legLen * legLen - reach * reach * 0.7f));
            off.y = -(drop * (0.5f + 0.5f * Mathf.Cos(ph * 2f)) + 0.006f) * walk + g.bob * scale * (0.5f - 0.5f * Mathf.Cos(ph * 2f)) * walk
                + breath * 0.002f;
            float lean = g.lean * (0.35f + 0.65f * walk) + v * 1.2f, roll = -g.roll * s * walk - Wave(0.42f) * 1.2f * stand,
                yaw = -g.yaw * c * walk;
            float hunch = g.hunch + breath * 0.9f, chestYaw = g.yaw * 1.7f * c * walk, chestRoll = g.roll * 0.45f * s * walk;
            var look = V(0, 0, 0); // the head: pitch, yaw, roll
            var headAdd = Quaternion.identity;
            float footSpread = g.apart + legX, bodyRate = 14f, armRate = 12f, legLift = 0f;
            int mood = 0;
            // ---- arms: swinging, or doing what they usually do
            bool habit = walk < 0.4f || who.keep;
            for (int i = 0; i < 2; i++)
            {
                float fwd = (i == 0 ? -c : c) * g.arm * walk;
                Swing(i, fwd + 3f, hang + breath * 0.8f, 10f, g.elbow * (0.35f + 0.65f * walk) + Mathf.Max(0, fwd) * 0.7f, 12f, 4f);
            }
            if (who.gait == Gait.Sneak) for (int i = 0; i < 2; i++)
                Reach(i, V(sh.x - 0.03f, sh.y - upper * 0.35f + (i == 0 ? c : -c) * 0.04f * walk, sh.z + lower * 0.85f),
                    V(-0.1f, 0.35f, 1f),
                    V(-0.2f, -1f, 0.2f), V(0.9f, -0.5f, -0.4f), 35f);
            if (habit) for (int i = 0; i < 2; i++) Rest(i);
            bool heldL = Busy();

            if (emote == 0 && !reacting) Idle(dt, ref lean, ref hunch, ref off, ref look, ref mood, ref heldL, ref legLift);
            else gest = Gesture.None;
            if (rig.talkT > 0 && !reacting && (emote == 0 || emote == 1)) Talk(heldL, ref look, ref lean);
            switch (emote)
            {
                case 1: // hello!
                {
                    float w = Mathf.Sin(time * 11f);
                    Reach(0, V(sh.x + 0.17f + w * 0.05f, sh.y + upper * 0.85f + 0.06f, sh.z + 0.1f), V(w * 0.35f + 0.1f, 1f, 0),
                        V(0, 0, 1f),
                        V(1f, -0.35f, 0.1f), 0f);
                    roll += 3f;
                    look.z -= 6f;
                    mood = BodyArt.ExprLaugh;
                    break;
                }
                case 2:
                {
                    float b = time * 8f;
                    off.y += Mathf.Abs(Mathf.Sin(b)) * 0.05f - 0.03f;
                    yaw += Mathf.Sin(b * 0.5f) * 20f;
                    for (int i = 0; i < 2; i++) Swing(i, 100f + Mathf.Sin(b + i * Mathf.PI) * 40f, 26f, 10f, 80f, 30f);
                    mood = BodyArt.ExprLaugh;
                    break;
                }
                case 4: Work(ref lean, ref look); break;
                case 6: Phone(ref look, ref hunch, heldL); break;
                case 7:
                    Reach(0, V(sh.x - 0.05f, sh.y + 0.03f, sh.z + upper + lower + 0.04f), V(-0.05f, 0.05f, 1f), V(-0.3f, -1f, 0),
                        V(0.6f, -1f, 0), 25f);
                    break;
                case 10: Furious(ref lean, ref off, ref look, ref legLift); break;
                case 11: // standing at a wheel
                    for (int i = 0; i < 2; i++)
                        Reach(i, V(0.15f, sh.y - upper * 0.6f + Wave(1.7f) * (i == 0 ? 0.03f : -0.03f), sh.z + lower + upper * 0.55f),
                            V(-0.35f, 0.5f, 0.8f),
                            V(-0.4f, -0.4f, 0.9f), V(0.8f, -1f, 0), 60f);
                    break;
                case 8:
                    for (int i = 0; i < 2; i++) Swing(i, 60f + Wave(9f, i * 2f) * 14f, 62f, 0f, 30f + Wave(7f, i) * 12f, 0f);
                    footSpread += 0.05f;
                    break;
            }
            if (reacting)
                Hit(ref lean, ref roll, ref yaw, ref off, ref headAdd, ref footSpread, ref legLift, ref bodyRate, ref armRate);

            // ---- put it on the bones
            float bk = K(bodyRate, dt);
            var q = Quaternion.Euler(lean, yaw, roll);
            var pivot = V(0, hip, 0);
            float down_ = 0;
            if (sitK > 0)
            {
                down_ = seat / size - hip;
                q = Quaternion.Slerp(q, Quaternion.Euler(lying ? seatLean + Mathf.Sin(time * 41f) * pain : seatLean + 10f * fright, 0,
                    Mathf.Sin(time * 45f) * (lying ? pain * 2.5f : fright * 1.6f)), sitK);
                off = Vector3.Lerp(off, V(0, down_, 0), sitK);
            }
            if (who.gait == Gait.Float) off.y += 0.1f + Wave(1.3f) * 0.035f;
            var pos = pivot + off - q * pivot;
            body.localPosition = Vector3.Lerp(body.localPosition, pos, K(sitK > 0 ? 40f : 26f, dt));
            body.localRotation = Quaternion.Slerp(body.localRotation, q, bk);
            if (sitK > 0) hunch = Mathf.Lerp(hunch, lying ? 0 : 4f + 8f * fright, sitK);
            chest.localRotation = Quaternion.Slerp(chest.localRotation, Quaternion.Euler(hunch, chestYaw, chestRoll), bk);

            Legs(dt, footSpread, reach, duty, legLift, down_);
            if (sitK > 0.5f) Seated();
            Head(dt, look, headAdd, reacting);
            float ak = K(armRate, dt);
            for (int i = 0; i < 2; i++)
            {
                arm[i].localRotation = Quaternion.Slerp(arm[i].localRotation, want[i].up, ak);
                fore[i].localRotation = Quaternion.Slerp(fore[i].localRotation, want[i].fore, ak);
                hand[i].localRotation = Quaternion.Slerp(hand[i].localRotation, want[i].hand, ak);
                grip[i].localRotation = Quaternion.Slerp(grip[i].localRotation, E(0, 0, i == 0 ? -want[i].curl : want[i].curl), ak);
            }
            if (spin != null)
            {
                spinA += dt * (60f + v * 700f);
                spin.localRotation = E(0, spinA, 0);
            }
            Show(rig.expr != 0 ? rig.expr : mood, dt);
            fresh = false;
        }

        /// <summary>Arms while standing about.</summary>
        void Rest(int i)
        {
            if (walk > 0.4f && who.habit == Habit.Hips) return;
            switch (who.habit)
            {
                case Habit.Hips: OnHip(i); break;
                case Habit.Behind: AtBack(i); break;
                case Habit.Cross: Crossed(i); break;
                case Habit.Clasp: Folded(i); break;
                case Habit.Pockets: InPocket(i); break;
            }
        }

        // ------------------------------------------------------------------ little things
        void Idle(float dt, ref float lean, ref float hunch, ref Vector3 off, ref Vector3 look, ref int mood, ref bool heldL,
            ref float legLift)
        {
            if (walk > 0.3f || rig.talkT > 0)
            {
                gest = Gesture.None;
                nextGest = Mathf.Max(nextGest, 1.2f);
                return;
            }
            if (gest == Gesture.None)
            {
                nextGest -= dt;
                if (nextGest > 0 || who.idles.Length == 0) return;
                gest = who.idles[Random.Range(0, who.idles.Length)];
                gestT = 0;
                gestLen = gest == Gesture.Flex || gest == Gesture.Cross || gest == Gesture.Behind || gest == Gesture.Hips ? 4.5f
                    : gest == Gesture.Kiss || gest == Gesture.Shrug || gest == Gesture.Glasses ? 1.7f : 2.8f;
                nextGest = 2.5f + Random.value * 6f;
            }
            gestT += dt;
            float t = gestT, u = t / gestLen, bell = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
            if (u >= 1f) { gest = Gesture.None; return; }
            switch (gest)
            {
                case Gesture.Watch:
                    if (heldL) { gest = Gesture.Chin; break; }
                    Reach(1, V(-0.02f, sh.y - upper * 0.62f, sh.z + m.trunk.Front(sh.y - upper * 0.6f) + 0.11f), V(-0.95f, 0.1f, 0.1f),
                        V(0, -1f, -0.35f),
                        V(0.9f, -0.6f, 0), 20f);
                    look = V(30f, -8f, 0);
                    if (t > 1.6f) look = V(4f, 12f + Mathf.Sin(t * 3f) * 5f, 3f);
                    break;
                case Gesture.Scratch:
                    ReachHead(0, V(0.165f, 0.31f + Mathf.Sin(t * 17f) * 0.016f, 0.02f), V(-0.45f, 0.85f, -0.15f), V(-0.9f, -0.35f, 0),
                        V(1f, 0, 0.1f), 35f);
                    look = V(4f, 10f, 9f);
                    break;
                case Gesture.Hips: OnHip(0); if (!heldL) OnHip(1); break;
                case Gesture.Cross: if (!heldL) { Crossed(0); Crossed(1); } break;
                case Gesture.Behind: AtBack(0); if (!heldL) AtBack(1); break;
                case Gesture.Chin:
                    ReachHead(0, V(0.035f, 0.0f, 0.17f), V(-0.5f, 0.75f, 0.1f), V(-0.1f, 0.35f, -1f), V(0.5f, -1f, 0.3f), 30f);
                    look = V(-9f, 14f, 6f);
                    break;
                case Gesture.Shrug:
                    for (int i = heldL ? 1 : 2; i-- > 0;)
                        Reach(i, V(sh.x + 0.14f, sh.y - upper * 0.45f + bell * 0.05f, sh.z + 0.14f), V(0.75f, 0.1f, 0.7f), V(0, 1f, 0),
                            V(0.4f, -1f, -0.5f), 0f);
                    look = V(0, 0, 13f * bell);
                    hunch -= 4f * bell;
                    break;
                case Gesture.Look: // hand over the eyes: what is that over there?
                    ReachHead(0, V(0.05f, 0.305f, 0.2f), V(-0.95f, 0.15f, 0.25f), V(0.1f, -1f, 0.1f), V(1f, 0.1f, 0.2f), 5f);
                    look = V(-3f, Mathf.Sin(u * Mathf.PI * 2f) * 42f, 0);
                    lean += 5f * bell;
                    break;
                case Gesture.Flex:
                    for (int i = heldL ? 1 : 2; i-- > 0;)
                        Reach(i, V(sh.x + 0.17f - Mathf.Abs(Mathf.Sin(t * 3f)) * 0.03f, sh.y + upper * 0.75f, sh.z + 0.04f),
                            V(-0.1f, 1f, 0.1f),
                            V(-1f, -0.1f, 0), V(1f, -0.15f, 0), 55f);
                    look = V(-4f, Mathf.Sin(t * 1.4f) * 38f, 0);
                    off.y += Mathf.Abs(Mathf.Sin(t * 3f)) * 0.012f;
                    break;
                case Gesture.Kiss:
                    if (u < 0.45f) ReachHead(0, V(0.0f, 0.075f, 0.235f), V(-0.25f, 0.55f, -0.8f), V(-0.5f, -0.6f, -0.6f),
                        V(0.8f, -1f, 0.1f), 45f);
                    else Reach(0, V(sh.x + 0.05f, sh.y + 0.13f, sh.z + lower + 0.1f), V(0.15f, 0.75f, 0.7f), V(-0.1f, 0.6f, -0.8f),
                        V(0.8f, -1f, 0), 0f);
                    if (u > 0.4f) mood = BodyArt.ExprLaugh;
                    break;
                case Gesture.Sip:
                {
                    // the mug (or the doughnut) goes to the mouth
                    float k = Ease(t / 0.6f) * Ease((gestLen - t) / 0.6f);
                    if (k > 0.35f && who.holds == Holds.Mug)
                        ReachHead(1, V(0.045f, 0.055f, 0.26f), V(-0.7f, 0.35f, -0.25f), V(-0.2f, 0.1f, -1f), V(1f, -0.5f, 0.1f), 45f);
                    else if (k > 0.35f && who.holds == Holds.Snack)
                        ReachHead(1, V(0.04f, 0.05f, 0.25f), V(-0.6f, 0.7f, -0.2f), V(-0.35f, 0, -1f), V(1f, -0.6f, 0.1f), 40f);
                    look = V(who.holds == Holds.Mug ? -12f * k : 3f, 0, Mathf.Sin(t * 14f) * 1.5f * k);
                    break;
                }
                case Gesture.Glasses:
                    ReachHead(0, V(0.165f, 0.185f + bell * 0.012f, 0.17f), V(-0.1f, 0.95f, 0.1f), V(-0.8f, 0, -0.6f), V(0.8f, -0.8f, 0.1f),
                        30f);
                    look = V(4f - 8f * bell, 0, 0);
                    break;
                case Gesture.Beard:
                {
                    float d = Mathf.Repeat(t * 0.9f, 1f);
                    ReachHead(0, V(0.03f, 0.02f - d * 0.13f, 0.2f), V(-0.4f, 0.85f, 0.1f), V(-0.15f, 0.1f, -1f), V(0.7f, -1f, 0.2f), 40f);
                    look = V(-6f, 10f, 3f);
                    break;
                }
                case Gesture.Bow:
                    lean += 26f * bell;
                    look = V(12f * bell, 0, 0);
                    if (!heldL) { Folded(0); Folded(1); }
                    break;
                case Gesture.Stretch:
                    for (int i = heldL ? 1 : 2; i-- > 0;)
                        Reach(i, V(sh.x + 0.16f, sh.y + (upper + lower) * (0.45f + 0.5f * bell), 0.03f), V(0.12f, 1f, 0), V(0, 0, 1f),
                            V(1f, -0.2f, 0), 30f);
                    hunch -= 9f * bell;
                    look = V(-14f * bell, 0, 0);
                    break;
                case Gesture.Tap: legLift = 1f; look = V(2f, Mathf.Sin(t * 1.8f) * 24f, 0); break;
                case Gesture.Hop:
                    off.y += Mathf.Abs(Mathf.Sin(t * 7f)) * 0.07f;
                    for (int i = heldL ? 1 : 2; i-- > 0;) Swing(i, 45f + Mathf.Sin(t * 7f) * 20f, 48f, 0, 50f, 0);
                    mood = BodyArt.ExprLaugh;
                    break;
                case Gesture.Laugh: // from the belly
                    hunch -= 8f * bell;
                    look = V(-14f * bell + Mathf.Sin(t * 20f) * 2.5f, 0, 0);
                    off.y += Mathf.Abs(Mathf.Sin(t * 10f)) * 0.008f;
                    mood = u > 0.08f && u < 0.92f ? BodyArt.ExprLaugh : 0;
                    if (who.gait == Gait.Sneak) Reach(0, V(sh.x + 0.1f, sh.y + 0.08f, sh.z + 0.2f), V(0, 0.9f, 0.3f), V(-0.2f, 0.4f, -1f),
                        V(1f, -1f, 0), 50f);
                    else
                    {
                        float y = Mathf.Lerp(hip, neck, 0.34f);
                        Reach(0, V(0.05f, y, m.trunk.Front(y) + 0.01f), V(-0.9f, -0.1f, 0.05f), V(0, 0, -1f), V(1f, -0.4f, 0), 12f);
                    }
                    break;
                case Gesture.Wipe: // phew
                    ReachHead(0, V(0.13f - u * 0.2f, 0.32f, 0.17f), V(-0.95f, 0.2f, 0.1f), V(0, -0.2f, -1f), V(1f, 0.1f, 0.2f), 10f);
                    look = V(-4f, 0, -7f * bell);
                    break;
            }
        }

        void Talk(bool heldL, ref Vector3 look, ref float lean)
        {
            if (talkStyle <= 0) talkStyle = Random.value + 0.001f;
            float a = Mathf.Sin(time * 5.2f), b = Mathf.Sin(time * 3.7f + 1.3f), beat = Mathf.Max(0, Mathf.Sin(time * 7.5f));
            if (rig.emote != 1)
            {
                if (talkStyle < 0.4f) Open(0, a * 0.05f + 0.02f, b * 0.05f, beat * 0.05f);
                else if (talkStyle < 0.75f) { Open(0, a * 0.05f, 0.03f + b * 0.04f, 0); if (!heldL) Open(1, -a * 0.05f, 0.03f - b * 0.04f,
                    0); }
                else // and another thing
                    Reach(0, V(sh.x + 0.02f, sh.y - upper * 0.25f - beat * 0.06f, sh.z + lower + 0.06f), V(-0.1f, 0.8f, 0.55f),
                        V(-1f, 0, -0.1f),
                        V(0.8f, -1f, 0), 50f);
            }
            look += V(beat * 5f - 2f, b * 4f, a * 4f);
            lean += 2f;
            if (rig.talkT < 0.12f) talkStyle = 0;
        }

        void Work(ref float lean, ref Vector3 look)
        {
            float a = time * 9f;
            var at = workAt != Vector3.zero ? workAt : V(0, sh.y - upper * 0.7f, sh.z + lower + 0.12f);
            Reach(0, at + V(0.05f + Mathf.Sin(a) * 0.045f, Mathf.Cos(a) * 0.03f, 0), V(-0.35f, -0.1f, 1f), V(-0.2f, -1f, 0),
                V(1f, -0.6f, 0), 45f);
            Reach(1, at + V(0.1f, -0.01f, -0.02f), V(-0.35f, 0f, 1f), V(-1f, 0, 0), V(1f, -0.8f, 0), 35f);
            lean += 7f;
            look = V(20f, Mathf.Sin(time * 0.9f) * 6f, 0);
        }

        void Phone(ref Vector3 look, ref float hunch, bool heldL)
        {
            // the right thumb scrolls, the left hand taps when it is free
            float y = sh.y - upper * 0.42f, z = Mathf.Max(m.trunk.Front(y) + 0.13f, sh.z + 0.2f);
            Reach(0, V(0.055f, y + breathY(), z), V(-0.3f, 0.75f, 0.45f), V(-0.1f, 0.55f, -0.8f), V(1f, -1f, -0.1f), 30f);
            if (!heldL)
            {
                float tick = Mathf.Max(0, Mathf.Sin(time * 8.5f)) * (Mathf.Sin(time * 1.3f) > -0.3f ? 1f : 0f);
                var d = V(-0.55f, 0.05f, 0.75f).normalized;
                var tip = V(0.02f + Mathf.Sin(time * 1.9f) * 0.02f, y + 0.05f + Mathf.Sin(time * 2.7f) * 0.03f,
                    z - 0.035f - (1f - tick) * 0.035f);
                Reach(1, tip - d * (0.09f * handK), d, V(-0.2f, -1f, 0), V(1f, -0.8f, -0.1f), 38f);
            }
            hunch += 7f;
            look = V(27f, -3f, Mathf.Sin(time * 0.6f) * 3f);
            float breathY() => Mathf.Sin(time * 1.9f) * 0.004f;
        }

        void Furious(ref float lean, ref Vector3 off, ref Vector3 look, ref float legLift)
        {
            float shake = Mathf.Sin(time * 21f);
            Reach(0, V(sh.x + 0.05f, sh.y + 0.1f + shake * 0.03f, sh.z + lower * 1.3f), V(-0.15f, 0.9f, 0.3f), V(-0.4f, -0.2f, 0.9f),
                V(1f, -0.8f, 0), 85f);
            if (who.holds == Holds.Nothing) OnHip(1);
            lean += 5f;
            look = V(6f, 0, shake * 2.5f);
            off.x += shake * 0.004f;
            legLift = 2f;
        }

        // ------------------------------------------------------------------ hit by something (NpcHit: 0 bonk, 1 spray, 2 wash, 3 shove, 4
        // fish)
        void Hit(ref float lean, ref float roll, ref float yaw, ref Vector3 off, ref Quaternion headAdd, ref float apart, ref float legLift,
            ref float bodyRate, ref float armRate)
        {
            float t = rig.reactAge, side = rig.reactFrom.x >= 0 ? 1f : -1f, fade = Mathf.Clamp01((2.2f - t) / 0.5f);
            bodyRate = 22f;
            armRate = 24f;
            var from = rig.reactFrom;
            switch (rig.react)
            {
                case 0:
                {
                    float snap = Mathf.Clamp01(1f - t / 0.3f);
                    lean = -16f * snap + Mathf.Sin(t * 3.4f) * 6f * fade;
                    roll = Mathf.Sin(t * 2.6f) * 9f * fade;
                    off += V(Mathf.Sin(t * 2.6f) * 0.05f, -0.035f, 0) * fade;
                    headAdd = E(-30f * snap + Mathf.Sin(t * 5f) * 6f, Mathf.Sin(t * 3f) * 14f, Mathf.Cos(t * 3.6f) * 10f);
                    ReachHead(0, V(0.12f + Mathf.Cos(t * 13f) * 0.025f, 0.38f, 0.03f + Mathf.Sin(t * 13f) * 0.03f), V(-0.7f, 0.6f, 0),
                        V(-0.4f, -0.9f, 0),
                        V(1f, 0.1f, 0.2f), 20f);
                    Swing(1, 20f + Mathf.Sin(t * 4f) * 12f, 42f, 0, 26f, 0f);
                    apart += 0.04f;
                    break;
                }
                case 1:
                case 2:
                    if (rig.expr == BodyArt.ExprLaugh)
                    {
                        float b = Mathf.Abs(Mathf.Sin(t * 8f));
                        for (int i = 0; i < 2; i++)
                            Reach(i, V(sh.x + 0.13f, sh.y + upper + b * 0.08f, sh.z + 0.05f), V(0.35f, 1f, 0), V(0, 0, 1f), V(1f, -0.3f, 0),
                                0f);
                        off.y += b * 0.09f * fade;
                        yaw = Mathf.Sin(t * 4f) * 16f;
                        headAdd = E(-14f, 0, Mathf.Sin(t * 8f) * 8f);
                    }
                    else if (rig.expr == BodyArt.ExprAngry)
                    {
                        var none = Vector3.zero;
                        Furious(ref lean, ref off, ref none, ref legLift);
                        headAdd = E(8f, 0, Mathf.Sin(t * 20f) * 4f);
                    }
                    else if (t < 1.25f)
                    {
                        // both hands in front of the face, turning away
                        for (int i = 0; i < 2; i++)
                            ReachHead(i, V(0.07f, 0.17f + i * 0.05f, 0.29f), V(-0.45f, 0.9f, 0), V(0, 0, 1f), V(1f, -0.6f, 0.2f), 0f);
                        lean = -10f;
                        yaw = -side * 26f;
                        off += V(-from.x, 0, -from.z) * 0.06f;
                        headAdd = E(12f, -side * 26f, side * 8f);
                    }
                    else
                    {
                        // and shaken dry like a dog
                        float k = Mathf.Clamp01(1f - (t - 1.25f) / 0.9f), z = Mathf.Sin(t * 44f);
                        yaw = z * 17f * k;
                        roll = Mathf.Sin(t * 44f + 1f) * 7f * k;
                        headAdd = E(0, Mathf.Sin(t * 44f + 0.5f) * 32f * k, 0);
                        for (int i = 0; i < 2; i++) Swing(i, 14f, 34f + z * 13f * k, 0, 20f, 0f);
                    }
                    break;
                case 3:
                {
                    float k = Mathf.Clamp01(1f - t / 0.9f), push = Mathf.Sin(Mathf.Clamp01(t / 0.9f) * Mathf.PI) * 0.13f;
                    var d = V(-from.x, 0, -from.z);
                    off += d * push;
                    lean = d.z * 18f * k;
                    roll = -d.x * 18f * k;
                    if (k > 0) for (int i = 0; i < 2; i++) Swing(i, 95f + Mathf.Sin(t * 17f + i * 1.6f) * 80f * k, 48f, 0, 24f, 0f);
                    else
                    {
                        // brushing the shirt off
                        float y = sh.y - upper * 0.6f;
                        Reach(0, V(-0.03f, y + Mathf.Sin(t * 13f) * 0.05f, m.trunk.Front(y) + 0.01f), V(-0.9f, 0.1f, 0), V(0, 0, -1f),
                            V(1f, -0.5f, 0), 5f);
                    }
                    apart += 0.05f * k;
                    legLift = 2f * k;
                    headAdd = E(-12f * k, 0, 0);
                    break;
                }
                default:
                {
                    float snap = Mathf.Clamp01(1f - t / 0.45f);
                    headAdd = E(-6f * snap, -side * 54f * snap - side * 10f, side * 11f * snap);
                    yaw = -side * 13f * snap;
                    lean = -6f * snap;
                    int i = side > 0 ? 0 : 1;
                    float w = t < 0.9f ? 0 : Mathf.Sin(t * 12f);
                    ReachHead(i, V(0.15f, 0.12f + w * 0.05f, 0.11f + w * 0.02f), V(-0.25f, 0.95f, 0), V(-1f, 0, -0.35f), V(1f, -0.4f, 0.2f),
                        5f);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ legs
        void Legs(float dt, float apart, float reach, float duty, float lift, float down_)
        {
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? 1f : -1f;
                float p = Mathf.Repeat(phase + i * 0.5f, 1f), z, y = 0, pitch;
                if (p < duty)
                {
                    float t = p / duty;
                    z = reach * (1f - 2f * t);
                    pitch = -16f * Mathf.Clamp01(1f - t / 0.16f) + 34f * Ease((t - 0.68f) / 0.32f);
                }
                else
                {
                    float u = (p - duty) / (1f - duty);
                    z = -reach + 2f * reach * Ease(u);
                    y = Mathf.Sin(u * Mathf.PI) * g.lift * hip / 0.6f * (reach > 0.01f ? 1f : 0.55f);
                    pitch = Mathf.Lerp(34f, -16f, Ease(u * 1.15f));
                }
                pitch *= Mathf.Clamp01(reach / 0.12f);
                // (the ankle comes up when the foot stands on its toes)
                y += Mathf.Max(0, Mathf.Sin(pitch * Mathf.Deg2Rad)) * 0.1f;
                y *= walk;
                z *= walk;
                pitch *= walk;
                if (lift > 0 && walk < 0.2f)
                {
                    // tapping (1) or stamping (2) with the right foot
                    if (lift <= 1f && i == 0) { pitch -= Mathf.Max(0, Mathf.Sin(time * 13f)) * 17f * lift; z += 0.03f; }
                    if (lift > 1f)
                    {
                        float st = Mathf.Max(0, Mathf.Sin(time * 11f + i * Mathf.PI));
                        y += st * 0.05f;
                        z += st * 0.03f;
                    }
                }
                var at = V(sx * apart, ankle + y, z);
                var hipAt = body.localPosition + body.localRotation * V(sx * legX, hip, 0);
                if (sitK > 0)
                {
                    Vector3 s;
                    float sp;
                    if (lying)
                    {
                        // along the leg rest; it kicks when it hurts
                        float kick = Mathf.Max(0, Mathf.Sin(time * 19f + i * Mathf.PI)) * pain;
                        var d = E(-6f - kick * 34f, 0, 0) * Vector3.forward;
                        s = hipAt + d * (legLen * (0.97f - kick * 0.12f)) + V(sx * 0.02f, 0, 0);
                        sp = -72f - kick * 20f;
                    }
                    else
                    {
                        // dangling, or a tapping foot, or knees pulled up
                        float sw = Mathf.Sin(time * 2.1f + i * 2.4f + seed) * 0.02f, tp = i == 0 ? Mathf.Max(0,
                            Mathf.Sin(time * 13f)) * tap : 0;
                        s = hipAt + V(sx * 0.03f, -calf * (0.96f - 0.42f * fright), thigh * (0.97f + 0.22f * fright) + sw);
                        // (feet on the floor when it is near enough)
                        sp = -14f * tp - 20f * fright;
                    }
                    at = Vector3.Lerp(at, s, sitK);
                    pitch = Mathf.Lerp(pitch, sp, sitK);
                }
                if (who.gait == Gait.Float) at = hipAt + V(0, -legLen * 0.99f, -v * 0.08f);
                Bend(i, hipAt, at, pitch);
            }
        }

        /// <summary>Hip, knee and ankle so that the ankle is at `to` (the rig's own space).</summary>
        void Bend(int i, Vector3 from, Vector3 to, float pitch)
        {
            leg[i].localPosition = from;
            var d = to - from;
            float len = Mathf.Clamp(d.magnitude, Mathf.Abs(thigh - calf) + 0.02f, legLen - 0.0005f);
            var dir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.down;
            float a = (thigh * thigh - calf * calf + len * len) / (2f * len), h = Mathf.Sqrt(Mathf.Max(0, thigh * thigh - a * a));
            var pole = V(i == 0 ? 0.12f : -0.12f, 0.25f, 1f);
            var side = (pole - dir * Vector3.Dot(pole, dir)).normalized;
            var knee = dir * a + side * h;
            var u = knee.normalized;
            var f = (dir * len - knee).normalized;
            // (a knee bends the other way round than an elbow: z = the shin's back)
            var fwd = side - u * Vector3.Dot(side, u);
            var up = Quaternion.LookRotation(fwd.normalized, -u);
            var sh_ = E(Vector3.Angle(u, f), 0, 0);
            leg[i].localRotation = up;
            shin[i].localRotation = sh_;
            foot[i].localRotation = Quaternion.Inverse(up * sh_) * E(pitch, 0, 0);
        }

        // ------------------------------------------------------------------ seated: hands and what the fright does to them
        void Seated()
        {
            if (rig.emote == 9)
            {
                float sw = Mathf.Sin(time * 1.3f) * 0.03f;
                for (int i = 0; i < 2; i++)
                    Reach(i, V(0.14f, sh.y - upper * 0.5f + (i == 0 ? sw : -sw), sh.z + upper * 0.5f + lower), V(-0.3f, 0.4f, 0.9f),
                        V(-0.5f, -0.6f, 0.4f),
                        V(0.8f, -1f, 0), 60f);
                return;
            }
            var hips = body.localPosition + body.localRotation * V(0, hip, 0);
            for (int i = 0; i < 2; i++)
            {
                if (i == 1 && who.holds == Holds.Mug) continue;
                if (lying)
                {
                    // on the rests, or up in the air
                    if (pain > 0.5f)
                        Reach(i, V(sh.x + 0.14f, sh.y + upper * 0.8f + Mathf.Sin(time * 23f + i * 2f) * 0.07f, sh.z + 0.12f),
                            V(0.3f, 1f, 0.2f), V(0, 0, 1f),
                            V(1f, -0.4f, 0), 0f);
                    else Swing(i, 22f + pain * 30f, 24f, 0, 38f, 50f + pain * 60f);
                    continue;
                }
                if (fright > 0.15f)
                    ReachHead(i, V(0.17f, 0.08f, 0.1f), V(-0.1f, 1f, 0.05f), V(-1f, 0, -0.3f), V(1f, -0.6f, 0.4f), 0f);
                else if (soreCheek && i == 0)
                    ReachHead(0, V(0.165f, 0.07f + Mathf.Sin(time * 2f) * 0.006f, 0.09f), V(-0.2f, 1f, 0.05f), V(-1f, 0, -0.35f),
                        V(0.8f, -1f, 0.4f), 5f);
                else
                    ReachRoot(i, hips + V(legX + 0.02f, 0.105f, thigh * 0.72f), V(-0.15f, -0.1f, 1f), V(0, -1f, 0), V(1f, -0.2f, -0.4f),
                        12f);
            }
        }

        // ------------------------------------------------------------------ head and face
        Vector2 eyeLook;

        void Head(float dt, Vector3 look, Quaternion add, bool reacting)
        {
            eyeLook = Vector2.zero;
            float pitch = look.x, yaw = look.y, roll = look.z;
            bool own = look != Vector3.zero;
            if (rig.hasLook && rig.emote != 6 && !lying)
            {
                var d = root.InverseTransformDirection(rig.lookAt - (head.position + head.up * (0.2f * headK * root.lossyScale.x)));
                if (d.sqrMagnitude > 0.01f)
                {
                    var e = Quaternion.LookRotation(d).eulerAngles;
                    float y = Mathf.DeltaAngle(0, e.y), p = Mathf.DeltaAngle(0, e.x);
                    if (Mathf.Abs(y) < 115f)
                    {
                        yaw = Mathf.Clamp(y, -72f, 72f) + yaw * 0.3f;
                        pitch = Mathf.Clamp(p, -38f, 34f) + pitch * 0.4f;
                        own = true;
                    }
                }
            }
            if (!own && !lying)
            {
                // somebody looking about
                idleLookT -= dt;
                if (idleLookT <= 0)
                {
                    idleLookT = 1.2f + Random.value * 3.2f;
                    idleLook = Random.value < 0.4f ? Vector2.zero : new Vector2(Random.Range(-34f, 34f),
                        Random.Range(-7f, 9f)) * (walk > 0.5f ? 0.6f : 1f);
                }
                yaw = idleLook.x;
                pitch = idleLook.y;
            }
            var world = Quaternion.Euler(pitch, yaw, roll);
            // the head stays level whatever the back does
            var back = body.localRotation * chest.localRotation;
            var q = lying ? Quaternion.Euler(4f, Mathf.Sin(time * 27f) * 10f * pain, 0)
                : Quaternion.Inverse(back) * Quaternion.Slerp(back, Quaternion.identity, 0.88f) * world;
            q *= add;
            head.localRotation = Quaternion.Slerp(head.localRotation, q, K(reacting ? 20f : 7f, dt));
            if (rig.hasLook)
            {
                // the eyes get there first
                var now = (back * head.localRotation).eulerAngles;
                eyeLook = new Vector2(yaw - Mathf.DeltaAngle(0, now.y), pitch - Mathf.DeltaAngle(0, now.x));
            }
            else if (rig.emote == 6) eyeLook = new Vector2(0, 14f);
            if (rig.talkT > 0) rig.talkT -= dt;
        }

        void Show(int expr, float dt)
        {
            if (rig.talkT > 0 && expr == 0)
            {
                mouthT -= dt;
                if (rig.talkOpen >= 0f)
                {
                    // open and shut with the words you hear
                    if (mouthT <= 0 && mouthOpen != rig.talkOpen > (mouthOpen ? 0.3f : 0.45f)) (mouthOpen, mouthT) = (!mouthOpen, 0.07f);
                }
                else if (mouthT <= 0) (mouthOpen, mouthT) = (!mouthOpen, 0.12f);
                if (mouthOpen) expr = BodyArt.ExprTalk;
            }
            if (expr != shown)
            {
                shown = expr;
                face.sharedMesh = m.Face(expr);
                rig.eyes.localScale = BodyArt.ExprHidesEyes(expr) ? Vector3.zero : Vector3.one;
            }
            rig.face.Tick(dt, expr, rig.hasLook || rig.emote == 6, eyeLook);
        }
    }
}
