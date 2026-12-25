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
        /// <summary>What this body was built from (its voice goes with it), and how long it goes on talking.</summary>
        public CharLook made;
        public float talkT;
        /// <summary>In pain (an arm short, HurtView): it shows on the face, and the shoulders heave.</summary>
        public bool hurt;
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
            if (hurt && !reacting)
            {
                float sob = Mathf.Sin(Time.time * 9f), slow = Mathf.Sin(Time.time * 2.1f);
                bodyTilt += 7f + sob * 1.2f;
                bodyRoll += slow * 2.5f;
                bodyY += Mathf.Abs(sob) * 0.006f;
                headAdd *= Quaternion.Euler(6f + sob * 2f, slow * 7f, 8f * slow);
            }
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
                if (talkT > 0f)
                {
                    // nodding along with their own words
                    talkT -= dt;
                    target *= Quaternion.Euler(Mathf.Sin(Time.time * 15f) * 3.4f - 1.5f, Mathf.Sin(Time.time * 4.1f) * 3f,
                        Mathf.Sin(Time.time * 6.3f) * 3.2f);
                }
                head.localRotation = Quaternion.Slerp(head.localRotation, target * headAdd,
                    1 - Mathf.Exp(-(reacting || talkT > 0f ? 20 : 8) * dt));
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
                expr = PhotoMode.On && owner != null && owner.IsOwner && PhotoMode.FaceNow >= 0 ? PhotoMode.FaceNow
                    : hurt ? BodyArt.ExprHurt
                    : emote == 1 || emote == 2 || emote == 3 || owner != null && owner.fiveUp > 0.3f ? BodyArt.ExprLaugh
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
}
