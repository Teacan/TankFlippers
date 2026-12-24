using UnityEngine;

namespace TF
{
    public class CharRig : MonoBehaviour
    {
        public Transform body, head, armL, armR, legL, legR, handR, handL, eyes;
        public GameObject gripR, openR;   // right hand meshes: relaxed / closed around a held thing
        public GameObject gripL, openL;
        public bool gripping, grippingL;
        public bool armOverride;           // NetPlayer aims the right arm (tool use, carrying)
        public Quaternion armTarget = Quaternion.identity;
        public bool armOverrideL;          // NetPlayer aims the left arm (carrying with both hands)
        public Quaternion armTargetL = Quaternion.identity;
        public Transform palmR, palmL, fistR; // markers on each hand: the palm's centre, the middle of the fist
        public float height = 1.75f;
        /// <summary>The playable characters are chibi: big heads on short legs, eyes at 1.0 to 1.4 m, while their players looked
        /// out from 1.62 m. `size` scales the whole figure up towards the camera's height (sizeK); where they have to fit into
        /// something built for the plain figure (a van seat, a ride, the menu's class photo) it goes back to 1.</summary>
        public Transform size;
        public float sizeK = 1f;
        public float EyeY; // height of the eyes, scaled

        public void Fit(bool snug)
        {
            if (size == null) return;
            float k = snug ? 1f : sizeK;
            if (Mathf.Abs(size.localScale.x - k) > 1e-4f)
            {
                height *= k / size.localScale.x;
                EyeY *= k / size.localScale.x;
                size.localScale = Vector3.one * k;
            }
        }

        public Renderer[] rends;
        // animation state
        public float speed;            // m/s horizontal
        public bool grounded = true;
        public int emote;              // 0 none, 1 wave, 2 dance, 3 highfive, 4 scrub, 5 sit, 6 phone, 7 point, 8 stunned, 9 driving
        public float emoteT;
        public NetPlayer owner;        // whose body this is (null: a townsperson, a menu figure): their high five
        public Vector3 lookAt;
        public bool hasLook;
        public float swim;             // 0..1 swimming (a shrunk player in a tank): crawl when moving, treading water when not
        public GameObject[] faces;     // one per BodyArt expression (null for robots)
        public int expr;               // expression to show (BodyArt.Expr*)
        int exprShown;
        // reaction being played (NpcHit as int, -1 none), its age, and where it came from (rig-local, y = 0)
        public int react = -1;
        public float reactAge;
        public Vector3 reactFrom = Vector3.forward;
        // build and gait of the playable characters (the defaults are the townsfolk's)
        public float hip = 0.72f;      // height of the hip joints (sitting lowers them onto the seat)
        public float armOut = 6f;      // degrees the arms hang away from the body
        public float kick = 1f;        // swimming: how far the legs kick (less under a long coat or skirt)
        public float armUp;            // degrees raised arms stay clear of a big head
        public float waddle, lean;     // side-to-side roll while walking, resting lean (degrees)
        public float cadence = 1f;     // short legs step faster
        public float footLift;         // knees up: walking in flippers
        public float bounce;           // squash and stretch (0 = stiff)
        public bool hero;              // a playable character (HeroArt)
        public HeroFace face;          // cartoon eyes (pupils, lids) of the playable characters
        float squash, squashV;
        bool wasGrounded = true;
        float legY;
        Vector3 legL0, legR0;
        float phase, blinkT = 2f, breathPhase = -1f, swimPhase, swimBlend;
        Quaternion headBase;

        void Start()
        {
            if (head) headBase = head.localRotation;
            if (legL) legL0 = legL.localPosition;
            if (legR) legR0 = legR.localPosition;
        }

        /// <summary>Body language for being hit by a crew member (kinds = NpcHit: 0 bonk, 1 spray, 2 wash, 3 shove,
        /// 4 fish slap). Arm angles: x negative raises the arm forward/up; z swings it in across the body (left arm +z,
        /// right arm -z) or out to the side (left -z, right +z).</summary>
        void ReactPose(ref Vector3 aL, ref Vector3 aR, ref Vector3 lL, ref Vector3 lR, ref float tilt, ref float yaw, ref float roll,
            ref float bodyY, ref Vector3 off, ref Quaternion headAdd)
        {
            float t = reactAge;
            float side = reactFrom.x >= 0 ? 1f : -1f;           // which side it came from
            float fade = Mathf.Clamp01((2.2f - t) / 0.5f);        // blend back out at the end
            lL = lR = Vector3.zero;
            switch (react)
            {
                case 0: // bonk: head snaps back, then rubbing it and swaying, dizzy
                    {
                        float snap = Mathf.Clamp01(1f - t / 0.3f);
                        tilt = -14f * snap + Mathf.Sin(t * 3.4f) * 5f * fade;
                        roll = Mathf.Sin(t * 2.6f) * 7f * fade;
                        headAdd = Quaternion.Euler(-28f * snap + Mathf.Sin(t * 5f) * 6f, Mathf.Sin(t * 3f) * 12f, Mathf.Cos(t * 3.6f) * 8f);
                        aR = new Vector3(-158f + Mathf.Sin(t * 15f) * 9f, 0, -48f + Mathf.Cos(t * 15f) * 9f);
                        aL = new Vector3(-20f, 0, -38f + Mathf.Sin(t * 4f) * 10f);
                        lL = new Vector3(Mathf.Sin(t * 3.4f) * 8f, 0, -4f);
                        lR = new Vector3(-Mathf.Sin(t * 3.4f) * 8f, 0, 4f);
                        break;
                    }
                case 1:
                case 2: // sprayed: shield the face and turn away, then shake the water off like a dog
                    if (expr == BodyArt.ExprLaugh)
                    {
                        // "wheee!": arms up, bouncing
                        float b = Mathf.Abs(Mathf.Sin(t * 8f));
                        aL = new Vector3(-150f, 0, -28f + Mathf.Sin(t * 8f) * 14f);
                        aR = new Vector3(-150f, 0, 28f - Mathf.Sin(t * 8f) * 14f);
                        bodyY = b * 0.08f * fade;
                        yaw = Mathf.Sin(t * 4f) * 14f;
                        headAdd = Quaternion.Euler(-14f, 0, Mathf.Sin(t * 8f) * 8f);
                    }
                    else if (expr == BodyArt.ExprAngry)
                    {
                        // fist shaking, stomping
                        aR = new Vector3(-118f + Mathf.Sin(t * 20f) * 16f, 0, 12f);
                        aL = new Vector3(-30f, 0, 34f);
                        bodyY = Mathf.Max(0, Mathf.Sin(t * 10f)) * 0.03f;
                        tilt = 6f;
                        lL = new Vector3(-Mathf.Max(0, Mathf.Sin(t * 10f)) * 22f, 0, 0);
                        headAdd = Quaternion.Euler(10f, 0, Mathf.Sin(t * 20f) * 4f);
                    }
                    else if (t < 1.25f)
                    {
                        aL = new Vector3(-132f, 0, 30f);
                        aR = new Vector3(-128f, 0, -26f);
                        tilt = -9f;
                        yaw = -side * 28f;
                        off = new Vector3(-reactFrom.x, 0, -reactFrom.z) * 0.06f;
                        headAdd = Quaternion.Euler(14f, -side * 40f, side * 8f);
                        lL = new Vector3(-8f, 0, 0);
                        lR = new Vector3(6f, 0, 0);
                    }
                    else
                    {
                        float k = Mathf.Clamp01(1f - (t - 1.25f) / 0.9f);
                        yaw = Mathf.Sin(t * 44f) * 16f * k;
                        roll = Mathf.Sin(t * 44f + 1f) * 6f * k;
                        headAdd = Quaternion.Euler(0, Mathf.Sin(t * 44f + 0.5f) * 30f * k, 0);
                        aL = new Vector3(-12f, 0, -30f + Mathf.Sin(t * 44f) * 12f * k);
                        aR = new Vector3(-12f, 0, 30f - Mathf.Sin(t * 44f) * 12f * k);
                    }
                    break;
                case 3: // shoved: stumble away, arms windmilling
                    {
                        float k = Mathf.Clamp01(1f - t / 0.9f);
                        var d = new Vector3(-reactFrom.x, 0, -reactFrom.z);
                        float push = Mathf.Sin(Mathf.Clamp01(t / 0.9f) * Mathf.PI) * 0.12f;
                        off = d * push;
                        tilt = d.z * 16f * k;
                        roll = -d.x * 16f * k;
                        aL = new Vector3(-90f + Mathf.Sin(t * 17f) * 75f * k, 0, -45f);
                        aR = new Vector3(-90f + Mathf.Cos(t * 17f) * 75f * k, 0, 45f);
                        if (k <= 0) { aL = new Vector3(-10f, 0, -12f); aR = new Vector3(-62f, 0, 18f); } // brushing off the shirt
                        lL = new Vector3(Mathf.Sin(t * 14f) * 26f * k, 0, 0);
                        lR = new Vector3(-Mathf.Sin(t * 14f) * 26f * k, 0, 0);
                        headAdd = Quaternion.Euler(-12f * k, 0, 0);
                        break;
                    }
                default: // fish slap: head whips away, hand to the cheek, then wiping the slime off
                    {
                        float snap = Mathf.Clamp01(1f - t / 0.45f);
                        headAdd = Quaternion.Euler(-6f * snap, -side * 52f * snap + -side * 10f, side * 10f * snap);
                        yaw = -side * 12f * snap;
                        var cheek = new Vector3(-150f, 0, -30f);   // right-arm values (inward = -z)
                        var wipe = new Vector3(-136f + Mathf.Sin(t * 12f) * 12f, 0, -34f - Mathf.Sin(t * 12f) * 22f);
                        var hand = t < 0.9f ? cheek : wipe;
                        if (side > 0) aR = hand; else aL = new Vector3(hand.x, 0, -hand.z);
                        if (side > 0) aL = new Vector3(-10f, 0, -20f); else aR = new Vector3(-10f, 0, 20f);
                        tilt = -6f * snap;
                        break;
                    }
            }
        }

        /// <summary>Squash and stretch: a spring kicked by landing, jumping off, stopping and every step.</summary>
        void Squash(float dt)
        {
            if (grounded != wasGrounded) { squashV += grounded ? -2.6f : 1.7f; wasGrounded = grounded; }
            if (react >= 0 && reactAge < 0.05f) squashV += 0.9f;
            float want = grounded ? Mathf.Abs(Mathf.Cos(phase)) * 0.03f * Mathf.Clamp01(speed / 2.5f) : 0.04f;
            if (emote == 2) want += Mathf.Sin(emoteT * 18f) * 0.045f;
            float h = Mathf.Min(dt, 0.033f);
            squashV += ((want - squash) * 260f - squashV * 13f) * h;
            squash = Mathf.Clamp(squash + squashV * h, -0.14f, 0.14f);
            float k = squash * bounce * 0.6f;
            k = Mathf.Clamp(k, -0.16f, 0.16f);
            body.localScale = new Vector3(1f - k * 0.5f, 1f + k, 1f - k * 0.5f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float sp = Mathf.Clamp(speed, 0, 7);
            phase += dt * (3.0f + sp * 1.7f) * cadence * (sp > 0.15f ? 1 : 0);
            float swing = Mathf.Clamp01(sp / 3.5f) * 38f;
            float s = Mathf.Sin(phase);
            float bob = Mathf.Abs(Mathf.Cos(phase)) * Mathf.Clamp01(sp / 3f) * 0.05f;
            if (!grounded) { swing = 0; s = 0; }
            emoteT += dt;
            if (emote == 2 && Radio.Dance(out float hops)) emoteT = hops * Mathf.PI / 9f; // (land on the beat, everybody at once)
            // arms hang a little away from the hips and breathe; a slight bend forward reads as relaxed
            if (breathPhase < 0) breathPhase = Random.value * 10f;
            float breathe = Mathf.Sin(Time.time * 1.7f + breathPhase);
            Vector3 aL = new Vector3(s * swing - 4f, 0, -armOut - breathe * 1.2f),
                aR = new Vector3(-s * swing - 4f, 0, armOut + breathe * 1.2f);
            Vector3 lL = new Vector3(-s * swing, 0, 0), lR = new Vector3(s * swing, 0, 0);
            float walk = grounded ? Mathf.Clamp01(sp / 1.5f) : 0f;
            if (footLift > 0)
            {
                float up = 26f * footLift * walk;
                lL.x -= Mathf.Max(0, Mathf.Cos(phase)) * up;
                lR.x -= Mathf.Max(0, -Mathf.Cos(phase)) * up;
            }
            float bodyTilt = lean * (1f - 0.5f * walk), bodyYaw = 0, bodyY = bob + breathe * 0.004f, sit = 0f;
            switch (emote)
            {
                case 1: aR = new Vector3(-160, 0, armUp + Mathf.Sin(emoteT * 12) * 25); break;
                case 2:
                    aL = new Vector3(-120 + Mathf.Sin(emoteT * 9) * 50, 0, -30 - armUp * 0.6f);
                    aR = new Vector3(-120 - Mathf.Sin(emoteT * 9) * 50, 0, 30 + armUp * 0.6f);
                    bodyYaw = Mathf.Sin(emoteT * 4.5f) * 25;
                    bodyY = Mathf.Abs(Mathf.Sin(emoteT * 9)) * 0.12f;
                    lL = new Vector3(Mathf.Sin(emoteT * 9) * 20, 0, 0);
                    lR = -lL;
                    break;
                case 3: if (owner == null) aR = new Vector3(-170, 0, 0); break; // (a player's: HighFive.Arm)
                case 5:
                    lL = new Vector3(-90, 0, -7);
                    lR = new Vector3(-90, 0, 7);
                    sit = 1f;
                    bodyTilt = 0;
                    aL = aR = new Vector3(-40, 0, 0);
                    break;
                case 9: // behind the wheel: seated, both hands forward on the steering wheel, a little sway
                    {
                        float sw = Mathf.Sin(emoteT * 1.3f) * 6f;
                        lL = new Vector3(-88, 0, -7);
                        lR = new Vector3(-88, 0, 7);
                        sit = 1f;
                        bodyTilt = 0;
                        aL = new Vector3(-68 + sw, 0, -14);
                        aR = new Vector3(-68 - sw, 0, 14);
                        break;
                    }
                case 6:
                    aR = new Vector3(-100, 0, 20);
                    aL = new Vector3(-90, 0, -20);
                    bodyTilt = 8;
                    break;
                case 7: aR = new Vector3(-90, 0, 0); break;
                case 8:
                    bodyTilt = Mathf.Sin(emoteT * 20) * 8;
                    aL = new Vector3(-30, 0, -60);
                    aR = new Vector3(-30, 0, 60);
                    break;
            }
            // sitting: hips and legs come down together until the seat is 27 cm above the feet's origin
            if (sit > 0) bodyY = 0.27f - hip;
            float bodyRoll = Mathf.Sin(phase) * waddle * walk;
            if (waddle > 0 && walk > 0) bodyYaw += Mathf.Cos(phase) * waddle * 0.6f * walk;
            Vector3 bodyOff = Vector3.zero;
            Quaternion headAdd = Quaternion.identity;
            swimBlend = Mathf.MoveTowards(swimBlend, swim, dt * 3f);
            if (swimBlend > 0.01f)
            {
                // front crawl when moving (arms wheel round, body rolls, legs flutter), sculling and an eggbeater kick when not
                float mk = Mathf.Clamp01(sp / 0.8f);
                swimPhase += dt * Mathf.Lerp(0.6f, 1.25f, mk);
                float a = swimPhase * 360f;
                var cL = new Vector3(-180f + Mathf.Repeat(a, 360f), 0, -14f);
                var cR = new Vector3(-180f + Mathf.Repeat(a + 180f, 360f), 0, 14f);
                float tt = Time.time * 3f;
                var tL = new Vector3(-35f + Mathf.Sin(tt) * 20f, 0, -58f + Mathf.Cos(tt) * 16f);
                var tR = new Vector3(-35f + Mathf.Sin(tt + 1.5f) * 20f, 0, 58f - Mathf.Cos(tt + 1.5f) * 16f);
                aL = Vector3.Lerp(aL, Vector3.Lerp(tL, cL, mk), swimBlend);
                aR = Vector3.Lerp(aR, Vector3.Lerp(tR, cR, mk), swimBlend);
                float kick = Mathf.Sin(swimPhase * Mathf.PI * 2f * 2.5f) * Mathf.Lerp(16f, 26f, mk) * this.kick;
                lL = Vector3.Lerp(lL, new Vector3(kick, 0, -4f - (1 - mk) * 10f), swimBlend);
                lR = Vector3.Lerp(lR, new Vector3(-kick, 0, 4f + (1 - mk) * 10f), swimBlend);
                bodyY = Mathf.Lerp(bodyY, 0, swimBlend);
                float roll = Mathf.Sin(swimPhase * Mathf.PI * 2f) * 16f * mk * swimBlend;
                bodyRoll += roll;
                bodyOff.x += Mathf.Sin(roll * Mathf.Deg2Rad) * hip; // roll about the hips, or the legs come out through the side of a coat
                headAdd = Quaternion.Euler(-35f * mk * swimBlend, 0, 0); // look ahead, not at the floor
            }
            bool reacting = react >= 0;
            if (reacting)
                ReactPose(ref aL, ref aR, ref lL, ref lR, ref bodyTilt, ref bodyYaw, ref bodyRoll, ref bodyY, ref bodyOff, ref headAdd);
            bool five = owner != null && owner.fiveT >= 0f && !reacting;
            if (five) HighFive.Body(owner, ref bodyY, ref bodyTilt);
            float limbK = 1 - Mathf.Exp(-(reacting ? 24 : 14) * dt);
            if (armL) armL.localRotation = Quaternion.Slerp(armL.localRotation, armOverrideL && (emote == 0 || emote == 3) ? armTargetL
                : Quaternion.Euler(aL), limbK);
            if (armR) armR.localRotation = Quaternion.Slerp(armR.localRotation, armOverride && (emote == 0 || emote == 3) ? armTarget
                : Quaternion.Euler(aR), limbK);
            if (legL) legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(lL), limbK);
            if (legR) legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(lR), limbK);
            if (body)
            {
                body.localPosition = Vector3.Lerp(body.localPosition, new Vector3(bodyOff.x, bodyY, bodyOff.z),
                    1 - Mathf.Exp(-(five ? 40 : reacting ? 18 : 12) * dt));
                body.localRotation = Quaternion.Slerp(body.localRotation,
                    Quaternion.Euler(bodyTilt + Mathf.Clamp(sp, 0, 6) * 1.5f, bodyYaw, bodyRoll),
                    1 - Mathf.Exp(-(five ? 30 : reacting ? 18 : 10) * dt));
            }
            legY = Mathf.Lerp(legY, sit > 0 ? 0.27f - hip : 0f, 1 - Mathf.Exp(-12f * dt));
            if (legL && (legY < -0.001f || legL.localPosition != legL0))
            {
                var dy = new Vector3(0, legY < -0.001f ? legY : 0f, 0);
                legL.localPosition = legL0 + dy;
                if (legR) legR.localPosition = legR0 + dy;
            }
            if (bounce > 0 && body) Squash(dt);
            if (owner != null) HighFive.Arm(owner, this);
            Vector2 eyeLook = Vector2.zero;
            if (head)
            {
                Quaternion target = headBase;
                if (hasLook)
                {
                    var dir = head.parent.InverseTransformDirection(lookAt - head.position);
                    if (dir.sqrMagnitude > 0.01f)
                    {
                        var q = Quaternion.LookRotation(dir);
                        var e = q.eulerAngles;
                        float yaw = Mathf.DeltaAngle(0, e.y), pitch = Mathf.DeltaAngle(0, e.x);
                        target = Quaternion.Euler(Mathf.Clamp(pitch, -40, 40), Mathf.Clamp(yaw, -75, 75), 0);
                        // the eyes get there before the head does
                        var now = head.localRotation.eulerAngles;
                        eyeLook = new Vector2(yaw - Mathf.DeltaAngle(0, now.y), pitch - Mathf.DeltaAngle(0, now.x));
                    }
                }
                head.localRotation = Quaternion.Slerp(head.localRotation, target * headAdd, 1 - Mathf.Exp(-(reacting ? 20 : 8) * dt));
            }
            if (gripR && gripR.activeSelf != gripping)
            {
                gripR.SetActive(gripping);
                if (openR) openR.SetActive(!gripping);
            }
            if (gripL && gripL.activeSelf != grippingL)
            {
                gripL.SetActive(grippingL);
                if (openL) openL.SetActive(!grippingL);
            }
            // the players' own moods: laughing when they wave or dance, seeing stars when stunned
            if (hero && react < 0)
                expr = emote == 1 || emote == 2 || emote == 3 || owner != null && owner.fiveUp > 0.3f ? BodyArt.ExprLaugh
                    : emote == 8 ? BodyArt.ExprDizzy
                    : BodyArt.ExprNeutral;
            if (faces != null && expr != exprShown && expr >= 0 && expr < faces.Length)
            {
                if (faces[exprShown] != null) faces[exprShown].SetActive(false);
                if (faces[expr] != null) faces[expr].SetActive(true);
                exprShown = expr;
                if (eyes) eyes.gameObject.SetActive(!BodyArt.ExprHidesEyes(expr));
            }
            if (face) face.Tick(dt, exprShown, hasLook, eyeLook);
            else if (eyes)
            {
                blinkT -= dt;
                float sy = 1;
                if (blinkT < 0.12f) sy = 0.1f;
                if (blinkT < 0) blinkT = 2f + Random.value * 3f;
                // wide eyes when shocked, a squint when angry
                var es = exprShown == BodyArt.ExprShocked ? new Vector3(1.16f, 1.22f, 1f)
                    : exprShown == BodyArt.ExprAngry ? new Vector3(1f, 0.68f, 1f)
                    : Vector3.one;
                eyes.localScale = new Vector3(es.x, es.y * sy, es.z);
            }
        }
    }

    public static class CharArt
    {
        static Color32 C(Color c) => (Color32)c;

        public const int PlayerCount = 12;
        public static readonly string[] PlayerNames = { "Finn Waddle", "Coral Reyes", "Gus \"Barnacle\" Bob", "B.L.U.B.", "Axel Lotl",
            "Kevin the Shark", "Major Bubbles", "Olga Eightarms",
            "Spike Urchin", "Dusa Drift", "Duke Quackers", "Lou Lantern" };
        public static readonly string[] PlayerBlurbs =
        {
            "Surfer dude. Has never been on time. Has never been stressed.",
            "Punk diver. Talks to fish. Fish talk back (allegedly).",
            "Old sea dog. Has a story for every barnacle.",
            "Bio-Logical Underwater Butler. The fish is the pilot.",
            "Axolotl on a gap year. Loses things. Mostly arms. They grow back.",
            "100% real shark. Please ignore the zipper.",
            "Used to be a tank ornament. Climbed out in 1987. Still has the price tag.",
            "Eight arms, zero patience. Do NOT walk on her wet floor.",
            "Street urchin. Literally. Free hugs, at your own risk.",
            "Jellyfish. No bones, no brain, no stress.",
            "Rubber duck from the rough side of the tub. Squeaks when nervous.",
            "Deep-sea detective. Brings his own lamp. His partner is in the pocket.",
        };
        public static readonly Color[] PlayerColors = { Mats.Hex("ff8a2a"), Mats.Hex("ff4fa0"), Mats.Hex("ffd040"), Mats.Hex("40d0ff"),
            Mats.Hex("b48cff"), Mats.Hex("5c8dff"), Mats.Hex("48d890"), Mats.Hex("ff6450"),
            Mats.Hex("b8e23c"), Mats.Hex("6af0dc"), Mats.Hex("ff5a4c"), Mats.Hex("d8a860") };

        /// <summary>A character id that is safe to index with (they come over the network and from saved options).</summary>
        public static int Clamp(int ch) => Mathf.Clamp(ch, 0, PlayerCount - 1);

        /// <summary>The playable characters: colours here, bodies in Heroes.cs / HeroesStreet.cs (HeroArt).</summary>
        public static CharLook PlayerLook(int i)
        {
            CharLook l;
            switch (i)
            {
                case 0:
                    l = new CharLook { skin = Mats.Hex("eba878"), shirt = Mats.Hex("25b8c8"), pants = Mats.Hex("f5e2b4"),
                        hair = Mats.Hex("f7cf5e"), accent = Mats.Hex("ff8a2a"), shoes = Mats.Hex("8a5a34"), eye = Mats.Hex("3f93e8"),
                        top = 0 };
                    break;
                case 1:
                    l = new CharLook { skin = Mats.Hex("cd9066"), shirt = Mats.Hex("34344e"), pants = Mats.Hex("34344e"),
                        hair = Mats.Hex("ff4fa0"), accent = Mats.Hex("22dcc0"), shoes = Mats.Hex("22dcc0"), eye = Mats.Hex("38b070"),
                        top = 3 };
                    break;
                case 2:
                    l = new CharLook { skin = Mats.Hex("f3b896"), shirt = Mats.Hex("ffcb38"), pants = Mats.Hex("2c3c62"),
                        hair = Mats.Hex("fbf8f2"), accent = Mats.Hex("2c3c62"), shoes = Mats.Hex("d9553a"), eye = Mats.Hex("4a86d0"),
                        top = 1 };
                    break;
                case 3:
                    l = new CharLook { skin = Mats.Hex("b8c4d0"), shirt = Mats.Hex("e2eaf0"), pants = Mats.Hex("5b6b80"),
                        hair = Mats.Hex("40d0ff"), accent = Mats.Hex("3cccff"), shoes = Mats.Hex("e2eaf0"), hand = Mats.Hex("9fb0c0"),
                        fore = Mats.Hex("6b7b90"), robot = true };
                    break;
                case 4:
                    l = new CharLook { skin = Mats.Hex("ffc6d2"), shirt = Mats.Hex("9c7cec"), pants = Mats.Hex("3ecbb4"),
                        hair = Mats.Hex("ee4a80"), accent = Mats.Hex("b48cff"), shoes = Mats.Hex("ffc6d2"), eye = Mats.Hex("5a2a5a"),
                        top = 2 };
                    break;
                case 5:
                    l = new CharLook { skin = Mats.Hex("ffd9c2"), shirt = Mats.Hex("5f88c4"), pants = Mats.Hex("5f88c4"),
                        hair = Mats.Hex("8a5030"), accent = Mats.Hex("5c8dff"), shoes = Mats.Hex("f04848"), fore = Mats.Hex("5f88c4"),
                        eye = Mats.Hex("6a8a3a"), top = 3 };
                    break;
                case 6:
                    l = new CharLook { skin = Mats.Hex("f0b090"), shirt = Mats.Hex("8cb453"), pants = Mats.Hex("8cb453"),
                        hair = Mats.Hex("e8803a"), accent = Mats.Hex("e0aa44"), shoes = Mats.Hex("6a707e"), hand = Mats.Hex("a0623c"),
                        fore = Mats.Hex("8cb453"), eye = Mats.Hex("4a90c0"), top = 3 };
                    break;
                case 7:
                    l = new CharLook { skin = Mats.Hex("ea6c56"), shirt = Mats.Hex("2fa49c"), pants = Mats.Hex("2fa49c"),
                        hair = Mats.Hex("7c52d4"), accent = Mats.Hex("ff6450"), shoes = Mats.Hex("ff9ac0"), hand = Mats.Hex("ffd93c"),
                        eye = Mats.Hex("f0b030"), top = 0 };
                    break;
                case 8:
                    l = new CharLook { skin = Mats.Hex("cfb0f2"), shirt = Mats.Hex("bfe23a"), pants = Mats.Hex("4a4270"),
                        hair = Mats.Hex("4c2f86"), accent = Mats.Hex("b8e23c"), shoes = Mats.Hex("f8f4ea"), hand = Mats.Hex("a883e0"),
                        fore = Mats.Hex("f8f4ea"), eye = Mats.Hex("f0a828"), top = 0 };
                    break;
                case 9:
                    l = new CharLook { skin = Mats.Hex("ffdbe4"), shirt = Mats.Hex("5a5ce0"), pants = Mats.Hex("f0dfb8"),
                        hair = Mats.Hex("62dcd8"), accent = Mats.Hex("ff7ab8"), shoes = Mats.Hex("ff7ab8"), fore = Mats.Hex("5a5ce0"),
                        eye = Mats.Hex("2ab0a8"), top = 2 };
                    break;
                case 10:
                    l = new CharLook { skin = Mats.Hex("ffd42e"), shirt = Mats.Hex("d8302c"), pants = Mats.Hex("d8302c"),
                        hair = Mats.Hex("fdfeff"), accent = Mats.Hex("ff4668"), shoes = Mats.Hex("ff8a24"), fore = Mats.Hex("d8302c"),
                        eye = Mats.Hex("6a4020"), top = 2 };
                    break;
                default:
                    l = new CharLook { skin = Mats.Hex("4f9c98"), shirt = Mats.Hex("d8ac68"), pants = Mats.Hex("4c4a60"),
                        hair = Mats.Hex("6e4c3c"), accent = Mats.Hex("d8a860"), shoes = Mats.Hex("7a5240"), fore = Mats.Hex("d8ac68"),
                        eye = Mats.Hex("f0d038"), top = 1 };
                    break;
            }
            l.hero = Clamp(i);
            return l;
        }

        public static CharLook NpcLook(int look, int seed)
        {
            var rng = new System.Random(seed * 13 + look);
            Color[] skins = { Mats.Hex("f4d0b0"), Mats.Hex("e0b090"), Mats.Hex("c08a60"), Mats.Hex("8a5a3a"), Mats.Hex("5a3a24") };
            Color[] hairs = { Mats.Hex("2a1a10"), Mats.Hex("6a4020"), Mats.Hex("d8b060"), Mats.Hex("a03020"), Mats.Hex("909090") };
            var l = new CharLook { skin = skins[rng.Next(skins.Length)], hair = hairs[rng.Next(hairs.Length)], hair_ = rng.Next(1, 6),
                shirt = Color.HSVToRGB((float)rng.NextDouble(), 0.5f, 0.85f), pants = Color.HSVToRGB((float)rng.NextDouble(), 0.3f, 0.4f),
                height = 0.92f + (float)rng.NextDouble() * 0.14f, width = 0.9f + (float)rng.NextDouble() * 0.25f };
            Color[] irises = { Mats.Hex("5a3a1e"), Mats.Hex("3a2414"), Mats.Hex("3a78c8"), Mats.Hex("4a8a5a"), Mats.Hex("7a6a3a") };
            l.eye = irises[rng.Next(irises.Length)];
            l.jaw = 0.88f + (float)rng.NextDouble() * 0.24f;
            l.nose = 0.88f + (float)rng.NextDouble() * 0.3f;
            switch (look)
            {
                // Edna
                case 1:
                    l.hair = Mats.Hex("e8e8f0");
                    l.hair_ = 4;
                    l.shirt = Mats.Hex("c86a8a");
                    l.pants = Mats.Hex("8a4a6a");
                    l.extra = 6;
                    l.height = 0.85f;
                    l.skin = skins[0];
                    break;
                // student
                case 2:
                    l.shirt = Mats.Hex("6a6a6a");
                    l.hat = 6;
                    l.accent = Mats.Hex("e04040");
                    l.hair_ = 5;
                    break;
                // dentist
                case 3:
                    l.shirt = Mats.Hex("f4f8f8");
                    l.extra = 3;
                    l.hair_ = 1;
                    l.pants = Mats.Hex("40b0c0");
                    break;
                // mom
                case 4:
                    l.shirt = Mats.Hex("e08a3a");
                    l.hair_ = 2;
                    l.extra = 4;
                    l.accent = Mats.Hex("f0e0a0");
                    break;
                // chef
                case 5:
                    l.shirt = Mats.Hex("f4f4f4");
                    l.hat = 3;
                    l.extra = 4;
                    l.accent = Mats.Hex("c83a2a");
                    break;
                // lady
                case 6:
                    l.shirt = Mats.Hex("8a2a4a");
                    l.extra = 6;
                    l.hat = 7;
                    l.hair = Mats.Hex("d8b060");
                    l.hair_ = 4;
                    break;
                // mad scientist
                case 7:
                    l.shirt = Mats.Hex("f0f0f0");
                    l.extra = 5;
                    l.hair = Mats.Hex("f0f0f0");
                    l.hair_ = 5;
                    l.accent = Mats.Hex("40ff80");
                    break;
                // farmer
                case 8:
                    l.shirt = Mats.Hex("4a6a3a");
                    l.hat = 6;
                    l.accent = Mats.Hex("e0a030");
                    l.width = 1.2f;
                    l.belly = 0.4f;
                    break;
                // curator
                case 9:
                    l.shirt = Mats.Hex("1a3a5a");
                    l.extra = 3;
                    l.hair_ = 4;
                    break;
                // ghost
                case 10:
                    l.shirt = Mats.Hex("2a3a5a");
                    l.hat = 2;
                    l.extra = 7;
                    l.skin = Mats.Hex("c0e8f0");
                    break;
                // Gillbert
                case 11:
                    l.shirt = Mats.Hex("3a3a4a");
                    l.hat = 4;
                    l.extra = 3;
                    l.skin = Mats.Hex("9ab0c0");
                    l.width = 1.15f;
                    l.belly = 0.5f;
                    break;
                // Dave (backyard dad)
                case 12:
                    l.shirt = Mats.Hex("f08a3a");
                    l.pants = Mats.Hex("d8c8a0");
                    l.hat = 1;
                    l.extra = 1;
                    l.hair = Mats.Hex("6a4020");
                    l.width = 1.12f;
                    l.belly = 0.45f;
                    break;
                // Mrs. Tanaka
                case 13:
                    l.shirt = Mats.Hex("2a3a6a");
                    l.pants = Mats.Hex("1a2440");
                    l.hair = Mats.Hex("b8b8c0");
                    l.hair_ = 4;
                    l.extra = 3;
                    l.height = 0.9f;
                    break;
                // Ranger Rick
                case 14:
                    l.shirt = Mats.Hex("8a7a4a");
                    l.pants = Mats.Hex("4a4a30");
                    l.hat = 1;
                    l.accent = Mats.Hex("3a6a2a");
                    l.width = 1.08f;
                    break;
                // police
                case 15:
                    l.shirt = Mats.Hex("1a2a5a");
                    l.pants = Mats.Hex("141a30");
                    l.hat = 1;
                    l.accent = Mats.Hex("ffd040");
                    break;
                // Jenkins the butler
                case 16:
                    l.shirt = Mats.Hex("1a1a22");
                    l.pants = Mats.Hex("15151c");
                    l.hair = Mats.Hex("b0b0b8");
                    l.hair_ = 1;
                    l.accent = Mats.Hex("f4f4f4");
                    l.hat = 0;
                    l.extra = 0;
                    l.height = 1.04f;
                    l.width = 0.92f;
                    l.skin = skins[0];
                    break;
                // the Baroness
                case 17:
                    l.shirt = Mats.Hex("3a2a6a");
                    l.pants = Mats.Hex("2a1a4a");
                    l.extra = 6;
                    l.hat = 7;
                    l.hair = Mats.Hex("e8e0d0");
                    l.hair_ = 4;
                    l.height = 0.96f;
                    l.skin = skins[0];
                    break;
                // zookeeper
                case 18:
                    l.shirt = Mats.Hex("8a8a4a");
                    l.pants = Mats.Hex("4a5a2a");
                    l.hat = 1;
                    l.accent = Mats.Hex("3a7a3a");
                    l.width = 1.05f;
                    break;
                // Sea Life director
                case 19:
                    l.shirt = Mats.Hex("1a3a6a");
                    l.pants = Mats.Hex("1a2030");
                    l.accent = Mats.Hex("40c8d0");
                    l.extra = 3;
                    l.hair_ = 2;
                    break;
            }
            int[] tops = { -1, 2, 0, 1, 0, 2, 1, 1, 1, 1, 1, 1, 0, 2, 1, 1, 1, 2, 1, 1 };
            l.top = look >= 0 && look < tops.Length && tops[look] >= 0 ? tops[look] : rng.Next(3);
            Color[] shoeC = { Mats.Hex("3a3030"), Mats.Hex("5a3a24"), Mats.Hex("f0ece4"), Mats.Hex("2a3040"), Mats.Hex("8a4a2a") };
            l.shoes = shoeC[rng.Next(shoeC.Length)];
            return l;
        }

        public static CharRig Build(Transform parent, CharLook l, int layer)
        {
            if (l.hero >= 0) return HeroArt.Build(parent, l, layer);
            var root = new GameObject("Char");
            root.transform.SetParent(parent, false);
            var rig = root.AddComponent<CharRig>();
            float H = l.height, Wd = l.width;
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            rig.body = body;
            Color32 skin = C(l.skin), shirt = C(l.shirt), pants = C(l.pants), shoes = C(l.shoes), acc = C(l.accent);
            // torso
            var mb = new MB();
            if (l.robot)
            {
                mb.RoundBox(new Vector3(0, 1.0f * H, 0), new Vector3(0.48f * Wd, 0.55f * H, 0.32f), 0.08f, shirt, 3);
                mb.Box(new Vector3(0, 1.05f * H, 0.165f), new Vector3(0.2f, 0.14f, 0.01f), Mats.Glow(acc));
                for (int i = 0; i < 3; i++)
                    mb.Sphere(new Vector3(-0.08f + i * 0.08f, 0.88f * H, 0.165f), 0.02f,
                        Mats.Glow(i == 1 ? (Color32)Mats.Hex("ff4040") : (Color32)Mats.Hex("40ff80")), 4, 6);
                mb.Cylinder(new Vector3(0, 0.62f * H, 0), 0.12f * H, 0.16f, 0.2f, 10, pants);
            }
            else
            {
                Torso(mb, l, H, Wd, shirt, pants, acc, skin);
            }
            var torso = Mats.MakeObj("Torso", mb.ToMesh("torso"), Mats.Vertex, body);
            torso.layer = layer;
            // head
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0, 1.36f * H, 0);
            rig.head = head;
            var hb = new MB();
            if (l.robot)
            {
                hb.Cylinder(new Vector3(0, -0.04f, 0), 0.06f, 0.14f, 0.14f, 12, shirt);
                var eb = new MB();
                eb.Sphere(new Vector3(0, 0.17f, 0), 0.2f, new Color32(180, 230, 255, 255), 12, 16);
                var bowl = Mats.MakeObj("Bowl", eb.ToMesh("bowl"), Mats.Glass(), head, false);
                bowl.layer = layer;
                bowl.GetComponent<MeshRenderer>().material.renderQueue = 3001;
                // tiny pilot fish
                var pf = FishView.Create(FishDB.ByName("Goldfish") ?? FishDB.Get(0), head,
                    0.09f / Mathf.Max(0.05f, (FishDB.ByName("Goldfish") ?? FishDB.Get(0)).length));
                pf.transform.localPosition = new Vector3(0, 0.15f, 0.02f);
                pf.transform.localRotation = Quaternion.identity;
                Mats.SetLayerRecursive(pf.gameObject, layer);
                hb.Box(new Vector3(0, 0.03f, 0), new Vector3(0.36f, 0.04f, 0.1f), acc);
                hb.Cylinder(new Vector3(0.2f, 0.25f, 0), 0.18f, 0.008f, 0.008f, 4, shirt);
                hb.Sphere(new Vector3(0.2f, 0.44f, 0), 0.025f, Mats.Glow(acc), 5, 7);
            }
            Vector3[,] skull = null;
            if (!l.robot) skull = BodyArt.Head(hb, l, false);
            var headGo = Mats.MakeObj("HeadMesh", hb.ToMesh("head"), Mats.Vertex, head);
            headGo.layer = layer;
            if (skull != null)
            {
                // one small mesh per expression (mouth, brows, drawn-on eyes); CharRig.expr picks the visible one
                rig.faces = new GameObject[BodyArt.ExprCount];
                for (int e = 0; e < BodyArt.ExprCount; e++)
                {
                    var fb = new MB();
                    BodyArt.FaceParts(fb, l, skull, e);
                    var fg = Mats.MakeObj("Face" + e, fb.ToMesh("face" + e), Mats.Vertex, head);
                    fg.layer = layer;
                    fg.SetActive(e == 0);
                    rig.faces[e] = fg;
                }
            }
            if (!l.robot)
            {
                var eb = new MB();
                BodyArt.Eyes(eb, l);
                var eyesRoot = new GameObject("Eyes").transform;
                eyesRoot.SetParent(head, false);
                eyesRoot.localPosition = new Vector3(0, 0.15f, 0);
                var eg = Mats.MakeObj("EyeMesh", eb.ToMesh("eyes"), Mats.Vertex, eyesRoot);
                eg.transform.localPosition = new Vector3(0, -0.15f, 0);
                eg.layer = layer;
                rig.eyes = eyesRoot;
            }
            // arms
            Color32 handC = l.robot ? (Color32)Mats.Hex("8a98a8") : skin;
            rig.armL = Limb(body, "ArmL", new Vector3(-0.27f * Wd, 1.2f * H, 0), 0.6f * H, 0.065f, shirt, handC, layer, true, out rig.handL,
                l);
            rig.armR = Limb(body, "ArmR", new Vector3(0.27f * Wd, 1.2f * H, 0), 0.6f * H, 0.065f, shirt, handC, layer, true, out rig.handR,
                l);
            rig.gripR = rig.armR.Find("ArmRGrip") ? rig.armR.Find("ArmRGrip").gameObject : null;
            rig.openR = rig.armR.Find("ArmROpen") ? rig.armR.Find("ArmROpen").gameObject : null;
            rig.gripL = rig.armL.Find("ArmLGrip") ? rig.armL.Find("ArmLGrip").gameObject : null;
            rig.openL = rig.armL.Find("ArmLOpen") ? rig.armL.Find("ArmLOpen").gameObject : null;
            rig.palmR = rig.armR.Find("Palm");
            rig.fistR = rig.armR.Find("Fist");
            rig.palmL = rig.armL.Find("Palm");
            rig.legL = Limb(root.transform, "LegL", new Vector3(-0.11f * Wd, 0.72f * H, 0), 0.72f * H, 0.085f, pants, shoes, layer, false,
                out _, l);
            rig.legR = Limb(root.transform, "LegR", new Vector3(0.11f * Wd, 0.72f * H, 0), 0.72f * H, 0.085f, pants, shoes, layer, false,
                out _, l);
            rig.height = 1.75f * H;
            if (l.extra == 7) foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.material;
                m.SetFloat("_Pale", 0.6f);
            }
            rig.rends = root.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        // ---------------------------------------------------------------- body
        internal struct Ring
        {
            public float y, hw, dF, dB, ex;

            public Ring(float y, float hw, float dF, float dB, float ex = 2.5f)
            {
                this.y = y;
                this.hw = hw;
                this.dF = dF;
                this.dB = dB;
                this.ex = ex;
            }
        }

        /// <summary>A smooth body section lofted through superellipse rings (rounded-square cross sections with separate
        /// front and back depth). Each band between two rings gets its own colour and can be pushed out (belt, coat), and
        /// normals come from the whole grid so colour seams don't show as shading seams.</summary>
        internal static void Loft(MB mb, Ring[] r, Color32[] bandC, float[] inflate, int seg = 22, bool capBottom = false)
        {
            int n = r.Length;
            var P = new Vector3[n, seg + 1];
            for (int j = 0; j < n; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)i / seg * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), sn = Mathf.Sin(a), e = 2f / r[j].ex;
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * r[j].hw;
                    float z = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), e) * (sn > 0 ? r[j].dF : r[j].dB);
                    P[j, i] = new Vector3(x, r[j].y, z);
                }
            var Nn = new Vector3[n, seg + 1];
            for (int j = 0; j < n; j++)
                for (int i = 0; i <= seg; i++)
                {
                    int ip = i == seg ? 1 : i + 1, im = i == 0 ? seg - 1 : i - 1;
                    var tu = P[j, ip] - P[j, im];
                    var tv = P[Mathf.Min(n - 1, j + 1), i] - P[Mathf.Max(0, j - 1), i];
                    var nn = Vector3.Cross(tv, tu).normalized;
                    if (nn.sqrMagnitude < 0.5f) nn = new Vector3(P[j, i].x, 0, P[j, i].z).normalized;
                    Nn[j, i] = nn;
                }
            for (int j = 0; j < n - 1; j++)
            {
                int st = mb.V.Count;
                float inf = inflate != null ? inflate[j] : 0f;
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i <= seg; i++)
                        mb.Vert(P[j + k, i] + Nn[j + k, i] * inf, Nn[j + k, i], new Vector2((float)i / seg, j + k), bandC[j]);
                for (int i = 0; i < seg; i++) mb.Quad(st + i, st + seg + 1 + i, st + seg + 2 + i, st + i + 1);
            }
            // a ledge wherever a pushed-out band ends, or one looks into the gap behind it
            for (int j = 0; inflate != null && j < n; j++)
            {
                float below = j > 0 ? inflate[j - 1] : 0f, above = j < n - 1 ? inflate[j] : 0f;
                if (Mathf.Abs(below - above) < 1e-4f) continue;
                bool up = below > above;
                var c = up ? bandC[j - 1] : bandC[j];
                var ln = up ? Vector3.up : Vector3.down;
                int st = mb.V.Count;
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i <= seg; i++)
                        mb.Vert(P[j, i] + Nn[j, i] * (k == 0 ? Mathf.Min(below, above) : Mathf.Max(below, above)), ln,
                            new Vector2((float)i / seg, j), c);
                for (int i = 0; i < seg; i++)
                {
                    int a = st + i, b = a + seg + 1;
                    if (up) mb.Quad(a, a + 1, b + 1, b); else mb.Quad(a, b, b + 1, a + 1);
                }
            }
            if (capBottom)
            {
                int st = mb.V.Count;
                var cc = new Vector3(0, r[0].y, (r[0].dF - r[0].dB) * 0.3f);
                mb.Vert(cc, Vector3.down, Vector2.zero, bandC[0]);
                for (int i = 0; i <= seg; i++) mb.Vert(P[0, i], Vector3.down, Vector2.zero, bandC[0]);
                for (int i = 0; i < seg; i++) mb.Tri(st, st + 1 + i, st + 2 + i);
            }
        }

        static float FrontAt(Ring[] r, float y)
        {
            for (int j = 0; j < r.Length - 1; j++)
                if (y >= r[j].y && y <= r[j + 1].y)
                    return Mathf.Lerp(r[j].dF, r[j + 1].dF, (y - r[j].y) / Mathf.Max(1e-4f, r[j + 1].y - r[j].y));
            return r[r.Length - 1].dF;
        }

        /// <summary>Human torso: hips and seat in the trouser colour, a belt with a buckle, a waist, chest and sloped
        /// shoulders up to the neck, plus the collar and clothing details for the look's top.</summary>
        static void Torso(MB mb, CharLook l, float H, float Wd, Color32 shirt, Color32 pants, Color32 acc, Color32 skin)
        {
            float b = l.belly;
            int top = l.top < 0 ? 1 : l.top;
            Color32 belt = top == 3 ? acc : (Color32)Mats.Hex("3a2a22");
            var r = new[]
            {
                new Ring(0.6f * H, 0.13f * Wd, 0.08f, 0.09f, 2.3f),
                new Ring(0.64f * H, 0.198f * Wd, 0.118f, 0.128f, 2.5f),
                new Ring(0.72f * H, 0.213f * Wd, 0.13f, 0.14f, 2.6f),
                new Ring(0.785f * H, 0.207f * Wd, 0.13f + b * 0.03f, 0.13f, 2.6f),
                new Ring(0.825f * H, 0.203f * Wd, 0.13f + b * 0.06f, 0.125f, 2.6f),
                new Ring(0.90f * H, 0.203f * Wd, 0.135f + b * 0.1f, 0.12f, 2.6f),
                new Ring(0.98f * H, 0.218f * Wd, 0.145f + b * 0.1f, 0.123f, 2.7f),
                new Ring(1.06f * H, 0.235f * Wd, 0.152f + b * 0.05f, 0.13f, 2.8f),
                new Ring(1.15f * H, 0.245f * Wd, 0.142f, 0.13f, 2.8f),
                new Ring(1.205f * H, 0.238f * Wd, 0.122f, 0.116f, 2.6f),
                new Ring(1.24f * H, 0.185f * Wd, 0.098f, 0.094f, 2.3f),
                new Ring(1.262f * H, 0.11f * Wd, 0.072f, 0.072f, 2.1f),
                new Ring(1.272f * H, 0.07f, 0.062f, 0.062f, 2f),
            };
            var bc = new Color32[r.Length - 1];
            var inf = new float[r.Length - 1];
            for (int j = 0; j < bc.Length; j++) bc[j] = j < 3 ? pants : j == 3 ? belt : shirt;
            inf[3] = 0.006f;
            if (top == 3) { bc[3] = belt; }
            Loft(mb, r, bc, inf, 22, true);
            // belt buckle and loops
            float fz = FrontAt(r, 0.805f * H) + 0.006f;
            if (top != 3)
            {
                mb.RoundBox(new Vector3(0, 0.805f * H, fz + 0.004f), new Vector3(0.06f, 0.042f * H, 0.012f), 0.006f,
                    (Color32)Mats.Hex("d8c070"), 1);
                mb.Box(new Vector3(0, 0.805f * H, fz + 0.011f), new Vector3(0.028f, 0.02f * H, 0.004f), Mats.Shade(belt, 0.9f));
            }
            Color32 dark = Mats.Shade(shirt, 0.78f);
            // collar
            if (top == 1)
            {
                // shirt collar: two flaps meeting in a V at the front, and a button placket
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var p0 = new Vector3(sd * 0.012f, 1.215f * H, FrontAt(r, 1.215f * H) + 0.006f);
                    var p1 = new Vector3(sd * 0.085f, 1.262f * H, 0.035f);
                    var p2 = new Vector3(sd * 0.075f, 1.275f * H, -0.01f);
                    var p3 = new Vector3(sd * 0.085f, 1.222f * H, 0.085f);
                    mb.QuadFace(p0, p3, p1, p2, Mats.Shade(shirt, 1.08f), true);
                }
                mb.Torus(new Vector3(0, 1.268f * H, -0.004f), 0.068f, 0.012f, 16, 6, Mats.Shade(shirt, 0.92f));
                for (int i = 0; i < 4; i++)
                {
                    float y = (1.17f - i * 0.1f) * H;
                    if (y < 0.85f * H) break;
                    mb.Sphere(new Vector3(0, y, FrontAt(r, y) + 0.002f), new Vector3(0.011f, 0.011f, 0.006f), Mats.Shade(shirt, 0.62f), 4,
                        6);
                }
                mb.Box(new Vector3(0, 1.0f * H, FrontAt(r, 1.0f * H) - 0.001f), new Vector3(0.004f, 0.36f * H, 0.004f), dark);
            }
            else if (top == 3)
            {
                // wetsuit: high collar and a zip down the front in the accent colour
                mb.Cylinder(new Vector3(0, 1.255f * H, 0), 0.045f * H, 0.08f, 0.074f, 14, shirt);
                for (int i = 0; i < 10; i++)
                {
                    float y = Mathf.Lerp(0.84f * H, 1.215f * H, i / 9f);
                    mb.Box(new Vector3(0, y, FrontAt(r, y) - 0.001f), new Vector3(0.012f, 0.046f * H, 0.008f), acc);
                }
                mb.RoundBox(new Vector3(0, 1.2f * H, FrontAt(r, 1.2f * H) + 0.004f), new Vector3(0.022f, 0.036f, 0.01f), 0.004f,
                    (Color32)Mats.Hex("c8c8d0"), 1);
                // contrast stripe across the chest and down the outside of each arm (arms add their own)
                var cs = new[] { new Ring(1.1f * H, 0.24f * Wd, 0.148f, 0.13f, 2.8f),
                    new Ring(1.13f * H, 0.243f * Wd, 0.145f, 0.13f, 2.8f) };
                Loft(mb, cs, new[] { acc }, new[] { 0.003f });
            }
            else
            {
                // ribbed crew neck (t-shirt / sweater)
                mb.Torus(new Vector3(0, 1.262f * H, 0.002f), 0.07f, top == 2 ? 0.017f
                    : 0.012f, 18, 6, top == 2 ? Mats.Shade(shirt, 0.86f) : Mats.Shade(shirt, 0.9f));
                if (top == 2)
                {
                    // sweater: a ribbed hem band over the belt and a cable stripe across the chest
                    var rr = new[] { new Ring(0.8f * H, 0.212f * Wd, 0.137f + b * 0.04f, 0.132f, 2.6f),
                        new Ring(0.86f * H, 0.21f * Wd, 0.14f + b * 0.08f, 0.126f, 2.6f) };
                    Loft(mb, rr, new[] { Mats.Shade(shirt, 0.86f) }, new[] { 0.004f });
                    var st = new[] { new Ring(1.03f * H, 0.233f * Wd, 0.152f + b * 0.06f, 0.13f, 2.8f),
                        new Ring(1.07f * H, 0.237f * Wd, 0.152f + b * 0.045f, 0.131f, 2.8f) };
                    Loft(mb, st, new[] { Mats.Shade(acc, 1f) }, new[] { 0.003f });
                }
                else
                {
                    // t-shirt: a chest pocket with a little print
                    float y = 1.1f * H;
                    mb.RoundBox(new Vector3(-0.1f * Wd, y, FrontAt(r, y) - 0.002f), new Vector3(0.075f, 0.08f, 0.008f), 0.008f,
                        Mats.Shade(shirt, 0.9f), 1);
                }
            }
            if (l.extra == 4)
            {
                // apron with neck strap and waist ties
                float z = FrontAt(r, 0.92f * H) + 0.01f;
                mb.RoundBox(new Vector3(0, 0.9f * H, z), new Vector3(0.34f * Wd, 0.52f * H, 0.014f), 0.012f, acc, 1);
                mb.RoundBox(new Vector3(0, 0.84f * H, z + 0.01f), new Vector3(0.16f * Wd, 0.09f * H, 0.008f), 0.006f,
                    Mats.Shade(acc, 0.88f), 1);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var a0 = new Vector3(sd * 0.14f * Wd, 1.15f * H, z - 0.004f);
                    var a1 = new Vector3(sd * 0.06f, 1.27f * H, 0.03f);
                    mb.Tube(new[] { a0, a1 }, new[] { 0.008f, 0.008f }, 4, acc);
                    mb.Box(new Vector3(sd * 0.205f * Wd, 0.82f * H, 0.02f), new Vector3(0.012f, 0.02f, 0.18f), acc);
                }
            }
            if (l.extra == 5)
            {
                // lab coat: hangs open from the shoulders to mid thigh
                var c = new[]
                {
                    new Ring(0.5f * H, 0.245f * Wd, 0.16f + b * 0.08f, 0.17f, 2.4f),
                    new Ring(0.62f * H, 0.232f * Wd, 0.15f + b * 0.08f, 0.16f, 2.5f),
                    new Ring(0.72f * H, 0.228f * Wd, 0.148f + b * 0.08f, 0.158f, 2.6f),
                    new Ring(0.86f * H, 0.216f * Wd, 0.15f + b * 0.11f, 0.135f, 2.6f),
                    new Ring(0.98f * H, 0.229f * Wd, 0.158f + b * 0.11f, 0.135f, 2.7f),
                    new Ring(1.06f * H, 0.246f * Wd, 0.164f + b * 0.06f, 0.142f, 2.8f),
                    new Ring(1.15f * H, 0.256f * Wd, 0.154f, 0.142f, 2.8f),
                    new Ring(1.205f * H, 0.249f * Wd, 0.134f, 0.128f, 2.6f),
                    new Ring(1.24f * H, 0.196f * Wd, 0.11f, 0.106f, 2.3f),
                    new Ring(1.262f * H, 0.12f * Wd, 0.082f, 0.082f, 2.1f),
                };
                var cc = new Color32[c.Length - 1];
                for (int j = 0; j < cc.Length; j++) cc[j] = (Color32)Mats.Hex("f4f6f8");
                Loft(mb, c, cc, null);
                // the open front shows the shirt; lapels, pockets and a pen
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var q0 = new Vector3(sd * 0.012f, 0.95f * H, FrontAt(c, 0.95f * H) + 0.003f);
                    var q1 = new Vector3(sd * 0.1f, 1.2f * H, FrontAt(c, 1.2f * H) + 0.004f);
                    var q2 = new Vector3(sd * 0.06f, 1.25f * H, 0.09f);
                    mb.QuadFace(q0, q1, q2, new Vector3(sd * 0.012f, 1.2f * H, 0.11f), (Color32)Mats.Hex("e4e8ec"), true);
                    mb.RoundBox(new Vector3(sd * 0.13f * Wd, 0.66f * H, FrontAt(c, 0.66f * H) + 0.003f), new Vector3(0.09f, 0.08f, 0.008f),
                        0.006f, (Color32)Mats.Hex("e4e8ec"), 1);
                }
                mb.Box(new Vector3(0, 0.75f * H, FrontAt(c, 0.75f * H) + 0.002f), new Vector3(0.026f, 0.5f * H, 0.006f), shirt);
                mb.Box(new Vector3(0.12f, 1.07f * H, FrontAt(c, 1.07f * H) + 0.01f), new Vector3(0.012f, 0.1f, 0.012f), acc);
            }
            if (l.extra == 6) for (int i = 0; i < 11; i++)
            {
                float a = Mathf.Lerp(-1.25f, 1.25f, i / 10f);
                mb.Sphere(new Vector3(Mathf.Sin(a) * 0.1f, 1.235f * H - Mathf.Cos(a) * 0.035f, Mathf.Cos(a) * 0.1f), 0.016f,
                    (Color32)Mats.Hex("f8f4ec"), 4, 6);
            }
            // name badge in the character's accent colour
            if (l.hat == 1 || l.hat == 6 || (l.hat == 0 && l.extra == 0))
            {
                float y = 1.12f * H;
                mb.RoundBox(new Vector3(0.1f * Wd, y, FrontAt(r, y) + 0.003f), new Vector3(0.05f, 0.032f, 0.008f), 0.004f, acc, 1);
            }
            // neck
            mb.Cylinder(new Vector3(0, 1.235f * H, -0.004f), 0.125f * H + 0.012f, 0.072f, 0.064f, 12, skin);
        }

        static Transform Limb(Transform parent, string name, Vector3 pivot, float len, float r, Color32 c, Color32 end, int layer, bool arm,
            out Transform hand, CharLook l)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pivot;
            var mb = new MB();
            bool robot = l != null && l.robot;
            int top = l == null ? 1 : l.top;
            if (arm)
            {
                // tapered arm: shoulder cap (deltoid), upper arm, elbow, forearm, wrist
                float wristY = -len * 0.88f;
                bool shortSleeve = !robot && top == 0;
                Color32 armC = shortSleeve ? end : c;
                var path = new[] { new Vector3(0, -0.035f, 0), new Vector3(0, -len * 0.25f, 0.002f), new Vector3(0, -len * 0.48f, 0.006f),
                    new Vector3(0, -len * 0.7f, 0.01f), new Vector3(0, wristY + 0.01f, 0.006f) };
                var rad = new[] { r * 1.0f, r * 1.02f, r * 0.9f, r * 0.86f, r * 0.72f };
                mb.Tube(path, rad, 12, armC);
                mb.Sphere(new Vector3(0, -0.03f, 0), new Vector3(r * 1.16f, r * 1.08f, r * 1.14f), robot ? (Color32)Mats.Hex("5a6878") : c,
                    8, 12);
                if (robot) mb.Sphere(new Vector3(0, -len * 0.48f, 0.006f), r * 1.0f, (Color32)Mats.Hex("5a6878"), 6, 10);
                if (shortSleeve)
                {
                    var sp = new[] { new Vector3(0, -0.01f, 0), new Vector3(0, -len * 0.22f, 0.003f), new Vector3(0, -len * 0.4f, 0.006f) };
                    mb.Tube(sp, new[] { r * 1.2f, r * 1.24f, r * 1.24f }, 14, c, false);
                    mb.Torus(new Vector3(0, -len * 0.4f, 0.006f), r * 1.24f, 0.007f, 16, 4, Mats.Shade(c, 0.85f));
                }
                else
                {
                    // a cuff at the end of the sleeve
                    mb.Cylinder(new Vector3(0, wristY - 0.004f, 0), 0.032f, r * 0.84f, r * 0.8f, 12, Mats.Shade(c, robot ? 0.7f : 0.85f));
                }
                bool right = pivot.x > 0;
                var rot = Quaternion.LookRotation(Vector3.down, right ? Vector3.right : Vector3.left);
                var wrist = new Vector3(0, wristY - 0.012f, 0);
                var open = new MB();
                BodyArt.Hand(open, wrist, rot, 1.18f, 0.3f, end, right, null, 0.15f);
                var grip = new MB();
                BodyArt.Hand(grip, wrist, rot, 1.18f, 0.82f, end, right, null, 0.7f);
                var og = Mats.MakeObj(name + "Open", open.ToMesh(name + "Open"), Mats.Vertex, t);
                og.layer = layer;
                var gg = Mats.MakeObj(name + "Grip", grip.ToMesh(name + "Grip"), Mats.Vertex, t);
                gg.layer = layer;
                gg.SetActive(false);
                // where a carried thing touches this hand (Carry): the palm's centre and the middle of the fist
                var pm = new GameObject("Palm").transform;
                pm.SetParent(t, false);
                pm.localPosition = wrist + rot * (new Vector3(0, -0.016f, 0.046f) * 1.18f);
                var fm = new GameObject("Fist").transform;
                fm.SetParent(t, false);
                fm.localPosition = wrist + rot * (BodyArt.FistCentre * 1.18f);
            }
            else
            {
                // tapered trouser leg with a turned-up hem, then a sneaker / shoe with a sole and laces
                float ank = -len + 0.1f;
                var path = new[] { new Vector3(0, 0.02f, 0), new Vector3(0, -len * 0.3f, 0.004f), new Vector3(0, -len * 0.55f, 0.01f),
                    new Vector3(0, ank, 0.004f) };
                var rad = new[] { r * 1.2f, r * 1.06f, r * 0.94f, r * 0.9f };
                mb.Tube(path, rad, 12, c);
                if (robot) mb.Sphere(new Vector3(0, -len * 0.55f, 0.01f), r * 1.0f, (Color32)Mats.Hex("5a6878"), 6, 10);
                else mb.Cylinder(new Vector3(0, ank - 0.006f, 0.004f), 0.03f, r * 0.95f, r * 0.95f, 12, Mats.Shade(c, 0.86f));
                Color32 shoe = end;
                float lum = (shoe.r * 0.3f + shoe.g * 0.59f + shoe.b * 0.11f) / 255f;
                Color32 sole = lum > 0.75f ? Mats.Shade(shoe, 0.72f)
                    : lum > 0.32f ? new Color32(242, 238, 230, 255)
                    : Mats.Shade(shoe, 0.55f);
                float fy = -len;
                mb.RoundBox(new Vector3(0, fy + 0.017f, 0.034f), new Vector3(r * 2.18f, 0.034f, r * 3.3f), 0.016f, sole, 2);
                mb.RoundBox(new Vector3(0, fy + 0.058f, 0.03f), new Vector3(r * 2.05f, 0.07f, r * 3.0f), 0.032f, shoe, 3);
                mb.Sphere(new Vector3(0, fy + 0.046f, 0.03f + r * 1.32f), new Vector3(r * 1.02f, 0.048f, r * 0.62f), shoe, 7, 10);
                mb.Cylinder(new Vector3(0, fy + 0.05f, 0.004f), 0.06f, r * 0.98f, r * 0.92f, 12, shoe);
                if (!robot)
                {
                    Color32 lace = lum > 0.75f ? Mats.Shade(shoe, 0.6f) : new Color32(248, 246, 240, 255);
                    for (int i = 0; i < 3; i++)
                        mb.Box(new Vector3(0, fy + 0.094f - i * 0.008f, 0.055f + i * 0.026f), new Vector3(r * 0.9f, 0.006f, 0.008f), lace);
                }
            }
            var go = Mats.MakeObj(name + "Mesh", mb.ToMesh(name), Mats.Vertex, t);
            go.layer = layer;
            // attach point for held things: the middle of the palm
            hand = new GameObject("Hand").transform;
            hand.SetParent(t, false);
            hand.localPosition = new Vector3(0, -len * 0.88f - 0.075f, 0.012f);
            return t;
        }
    }
}
