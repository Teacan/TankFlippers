using UnityEngine;

namespace TF
{
    public class CharRig : MonoBehaviour
    {
        public Transform body, head, armL, armR, legL, legR, handR, handL, eyes;
        public GameObject gripR, openR;   // right hand meshes: relaxed / closed around a held thing
        public bool gripping;
        public bool armOverride;           // NetPlayer aims the right arm (tool use)
        public Quaternion armTarget = Quaternion.identity;
        public float height = 1.75f;
        public Renderer[] rends;
        // animation state
        public float speed;            // m/s horizontal
        public bool grounded = true;
        public int emote;              // 0 none, 1 wave, 2 dance, 3 highfive, 4 scrub, 5 sit, 6 phone, 7 point, 8 stunned
        public float emoteT;
        public Vector3 lookAt; public bool hasLook;
        public float scrub;            // 0..1 arm working
        public GameObject[] faces;     // one per BodyArt expression (null for robots)
        public int expr;               // expression to show (BodyArt.Expr*)
        int exprShown;
        // reaction being played (NpcHit as int, -1 none), its age, and where it came from (rig-local, y = 0)
        public int react = -1;
        public float reactAge;
        public Vector3 reactFrom = Vector3.forward;
        float phase, blinkT = 2f;
        Quaternion headBase;

        void Start() { if (head) headBase = head.localRotation; }

        /// <summary>Body language for being hit by a crew member (kinds = NpcHit: 0 bonk, 1 spray, 2 wash, 3 shove,
        /// 4 fish slap). Arm angles: x negative raises the arm forward/up; z swings it in across the body (left arm +z,
        /// right arm -z) or out to the side (left -z, right +z).</summary>
        void ReactPose(ref Vector3 aL, ref Vector3 aR, ref Vector3 lL, ref Vector3 lR, ref float tilt, ref float yaw, ref float roll, ref float bodyY, ref Vector3 off, ref Quaternion headAdd)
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
                        lL = new Vector3(Mathf.Sin(t * 3.4f) * 8f, 0, -4f); lR = new Vector3(-Mathf.Sin(t * 3.4f) * 8f, 0, 4f);
                        break;
                    }
                case 1:
                case 2: // sprayed: shield the face and turn away, then shake the water off like a dog
                    if (expr == BodyArt.ExprLaugh)
                    {
                        // "wheee!": arms up, bouncing
                        float b = Mathf.Abs(Mathf.Sin(t * 8f));
                        aL = new Vector3(-150f, 0, -28f + Mathf.Sin(t * 8f) * 14f); aR = new Vector3(-150f, 0, 28f - Mathf.Sin(t * 8f) * 14f);
                        bodyY = b * 0.08f * fade; yaw = Mathf.Sin(t * 4f) * 14f;
                        headAdd = Quaternion.Euler(-14f, 0, Mathf.Sin(t * 8f) * 8f);
                    }
                    else if (expr == BodyArt.ExprAngry)
                    {
                        // fist shaking, stomping
                        aR = new Vector3(-118f + Mathf.Sin(t * 20f) * 16f, 0, 12f);
                        aL = new Vector3(-30f, 0, 34f);
                        bodyY = Mathf.Max(0, Mathf.Sin(t * 10f)) * 0.03f; tilt = 6f;
                        lL = new Vector3(-Mathf.Max(0, Mathf.Sin(t * 10f)) * 22f, 0, 0);
                        headAdd = Quaternion.Euler(10f, 0, Mathf.Sin(t * 20f) * 4f);
                    }
                    else if (t < 1.25f)
                    {
                        aL = new Vector3(-132f, 0, 30f); aR = new Vector3(-128f, 0, -26f);
                        tilt = -9f; yaw = -side * 28f; off = new Vector3(-reactFrom.x, 0, -reactFrom.z) * 0.06f;
                        headAdd = Quaternion.Euler(14f, -side * 40f, side * 8f);
                        lL = new Vector3(-8f, 0, 0); lR = new Vector3(6f, 0, 0);
                    }
                    else
                    {
                        float k = Mathf.Clamp01(1f - (t - 1.25f) / 0.9f);
                        yaw = Mathf.Sin(t * 44f) * 16f * k; roll = Mathf.Sin(t * 44f + 1f) * 6f * k;
                        headAdd = Quaternion.Euler(0, Mathf.Sin(t * 44f + 0.5f) * 30f * k, 0);
                        aL = new Vector3(-12f, 0, -30f + Mathf.Sin(t * 44f) * 12f * k); aR = new Vector3(-12f, 0, 30f - Mathf.Sin(t * 44f) * 12f * k);
                    }
                    break;
                case 3: // shoved: stumble away, arms windmilling
                    {
                        float k = Mathf.Clamp01(1f - t / 0.9f);
                        var d = new Vector3(-reactFrom.x, 0, -reactFrom.z);
                        float push = Mathf.Sin(Mathf.Clamp01(t / 0.9f) * Mathf.PI) * 0.12f;
                        off = d * push;
                        tilt = d.z * 16f * k; roll = -d.x * 16f * k;
                        aL = new Vector3(-90f + Mathf.Sin(t * 17f) * 75f * k, 0, -45f); aR = new Vector3(-90f + Mathf.Cos(t * 17f) * 75f * k, 0, 45f);
                        if (k <= 0) { aL = new Vector3(-10f, 0, -12f); aR = new Vector3(-62f, 0, 18f); } // brushing off the shirt
                        lL = new Vector3(Mathf.Sin(t * 14f) * 26f * k, 0, 0); lR = new Vector3(-Mathf.Sin(t * 14f) * 26f * k, 0, 0);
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

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float sp = Mathf.Clamp(speed, 0, 7);
            phase += dt * (3.0f + sp * 1.7f) * (sp > 0.15f ? 1 : 0);
            float swing = Mathf.Clamp01(sp / 3.5f) * 38f;
            float s = Mathf.Sin(phase);
            float bob = Mathf.Abs(Mathf.Cos(phase)) * Mathf.Clamp01(sp / 3f) * 0.05f;
            if (!grounded) { swing = 0; s = 0; }
            emoteT += dt;
            Vector3 aL = new Vector3(s * swing, 0, 0), aR = new Vector3(-s * swing, 0, 0);
            Vector3 lL = new Vector3(-s * swing, 0, 0), lR = new Vector3(s * swing, 0, 0);
            float bodyTilt = 0, bodyYaw = 0, bodyY = bob;
            switch (emote)
            {
                case 1: aR = new Vector3(-160, 0, Mathf.Sin(emoteT * 12) * 25); break;
                case 2:
                    aL = new Vector3(-120 + Mathf.Sin(emoteT * 9) * 50, 0, -30); aR = new Vector3(-120 - Mathf.Sin(emoteT * 9) * 50, 0, 30);
                    bodyYaw = Mathf.Sin(emoteT * 4.5f) * 25; bodyY = Mathf.Abs(Mathf.Sin(emoteT * 9)) * 0.12f; lL = new Vector3(Mathf.Sin(emoteT * 9) * 20, 0, 0); lR = -lL;
                    break;
                case 3: aR = new Vector3(-170, 0, 0); break;
                case 5: lL = lR = new Vector3(-90, 0, 0); bodyY = -0.45f; aL = aR = new Vector3(-40, 0, 0); break;
                case 6: aR = new Vector3(-100, 0, 20); aL = new Vector3(-90, 0, -20); bodyTilt = 8; break;
                case 7: aR = new Vector3(-90, 0, 0); break;
                case 8: bodyTilt = Mathf.Sin(emoteT * 20) * 8; aL = new Vector3(-30, 0, -60); aR = new Vector3(-30, 0, 60); break;
            }
            float bodyRoll = 0; Vector3 bodyOff = Vector3.zero; Quaternion headAdd = Quaternion.identity;
            bool reacting = react >= 0;
            if (reacting) ReactPose(ref aL, ref aR, ref lL, ref lR, ref bodyTilt, ref bodyYaw, ref bodyRoll, ref bodyY, ref bodyOff, ref headAdd);
            float limbK = 1 - Mathf.Exp(-(reacting ? 24 : 14) * dt);
            if (armL) armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(aL), limbK);
            if (armR) armR.localRotation = Quaternion.Slerp(armR.localRotation, armOverride && emote == 0 ? armTarget : Quaternion.Euler(aR), limbK);
            if (legL) legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(lL), limbK);
            if (legR) legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(lR), limbK);
            if (body)
            {
                body.localPosition = Vector3.Lerp(body.localPosition, new Vector3(bodyOff.x, bodyY, bodyOff.z), 1 - Mathf.Exp(-(reacting ? 18 : 12) * dt));
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(bodyTilt + Mathf.Clamp(sp, 0, 6) * 1.5f, bodyYaw, bodyRoll), 1 - Mathf.Exp(-(reacting ? 18 : 10) * dt));
            }
            if (head)
            {
                Quaternion target = headBase;
                if (hasLook)
                {
                    var dir = head.parent.InverseTransformDirection(lookAt - head.position);
                    if (dir.sqrMagnitude > 0.01f)
                    {
                        var q = Quaternion.LookRotation(dir);
                        var e = q.eulerAngles; float yaw = Mathf.DeltaAngle(0, e.y), pitch = Mathf.DeltaAngle(0, e.x);
                        target = Quaternion.Euler(Mathf.Clamp(pitch, -40, 40), Mathf.Clamp(yaw, -75, 75), 0);
                    }
                }
                head.localRotation = Quaternion.Slerp(head.localRotation, target * headAdd, 1 - Mathf.Exp(-(reacting ? 20 : 8) * dt));
            }
            if (gripR && gripR.activeSelf != gripping) { gripR.SetActive(gripping); if (openR) openR.SetActive(!gripping); }
            if (faces != null && expr != exprShown && expr >= 0 && expr < faces.Length)
            {
                if (faces[exprShown] != null) faces[exprShown].SetActive(false);
                if (faces[expr] != null) faces[expr].SetActive(true);
                exprShown = expr;
                if (eyes) eyes.gameObject.SetActive(!BodyArt.ExprHidesEyes(expr));
            }
            if (eyes)
            {
                blinkT -= dt;
                float sy = 1;
                if (blinkT < 0.12f) sy = 0.1f;
                if (blinkT < 0) blinkT = 2f + Random.value * 3f;
                // wide eyes when shocked, a squint when angry
                var es = exprShown == BodyArt.ExprShocked ? new Vector3(1.16f, 1.22f, 1f) : exprShown == BodyArt.ExprAngry ? new Vector3(1f, 0.68f, 1f) : Vector3.one;
                eyes.localScale = new Vector3(es.x, es.y * sy, es.z);
            }
        }
    }

    public static class CharArt
    {
        static Color32 C(Color c) => (Color32)c;

        public static readonly string[] PlayerNames = { "Finn Waddle", "Coral Reyes", "Gus \"Barnacle\" Bob", "B.L.U.B." };
        public static readonly string[] PlayerBlurbs =
        {
            "Surfer dude. Has never been on time. Has never been stressed.",
            "Punk diver. Talks to fish. Fish talk back (allegedly).",
            "Old sea dog. Has a story for every barnacle.",
            "Bio-Logical Underwater Butler. The fish is the pilot.",
        };
        public static readonly Color[] PlayerColors = { Mats.Hex("ff8a2a"), Mats.Hex("ff4fa0"), Mats.Hex("ffd040"), Mats.Hex("40d0ff") };

        public static CharLook PlayerLook(int i)
        {
            switch (i)
            {
                case 0: return new CharLook { skin = Mats.Hex("e8b088"), shirt = Mats.Hex("28b8c8"), pants = Mats.Hex("f0d8a0"), hair = Mats.Hex("f0c860"), hair_ = 2, hat = 1, accent = Mats.Hex("ff8a2a"), shoes = Mats.Hex("40a0ff"), height = 1.02f, eye = Mats.Hex("3a7ad8"), jaw = 0.95f };
                case 1: return new CharLook { skin = Mats.Hex("c8906a"), shirt = Mats.Hex("2a2a36"), pants = Mats.Hex("2a2a36"), hair = Mats.Hex("ff4fa0"), hair_ = 3, extra = 2, accent = Mats.Hex("20e0c0"), shoes = Mats.Hex("20e0c0"), height = 0.97f, width = 0.92f, eye = Mats.Hex("5a3418"), jaw = 0.9f, nose = 0.9f };
                case 2: return new CharLook { skin = Mats.Hex("f0c0a0"), shirt = Mats.Hex("ffd040"), pants = Mats.Hex("2a3a5a"), hair = Mats.Hex("f4f4f4"), hair_ = 0, hat = 2, extra = 1, accent = Mats.Hex("2a3a5a"), shoes = Mats.Hex("3a2a20"), height = 0.95f, width = 1.12f, belly = 0.6f, eye = Mats.Hex("4a80c0"), jaw = 1.12f, nose = 1.18f };
                default: return new CharLook { skin = Mats.Hex("b8c4d0"), shirt = Mats.Hex("d8e0e8"), pants = Mats.Hex("8a98a8"), hair = Mats.Hex("40d0ff"), hair_ = 0, hat = 5, accent = Mats.Hex("40d0ff"), shoes = Mats.Hex("5a6878"), robot = true, height = 1.0f };
            }
        }

        public static CharLook NpcLook(int look, int seed)
        {
            var rng = new System.Random(seed * 13 + look);
            Color[] skins = { Mats.Hex("f4d0b0"), Mats.Hex("e0b090"), Mats.Hex("c08a60"), Mats.Hex("8a5a3a"), Mats.Hex("5a3a24") };
            Color[] hairs = { Mats.Hex("2a1a10"), Mats.Hex("6a4020"), Mats.Hex("d8b060"), Mats.Hex("a03020"), Mats.Hex("909090") };
            var l = new CharLook { skin = skins[rng.Next(skins.Length)], hair = hairs[rng.Next(hairs.Length)], hair_ = rng.Next(1, 6), shirt = Color.HSVToRGB((float)rng.NextDouble(), 0.5f, 0.85f), pants = Color.HSVToRGB((float)rng.NextDouble(), 0.3f, 0.4f), height = 0.92f + (float)rng.NextDouble() * 0.14f, width = 0.9f + (float)rng.NextDouble() * 0.25f };
            Color[] irises = { Mats.Hex("5a3a1e"), Mats.Hex("3a2414"), Mats.Hex("3a78c8"), Mats.Hex("4a8a5a"), Mats.Hex("7a6a3a") };
            l.eye = irises[rng.Next(irises.Length)];
            l.jaw = 0.88f + (float)rng.NextDouble() * 0.24f;
            l.nose = 0.88f + (float)rng.NextDouble() * 0.3f;
            switch (look)
            {
                case 1: l.hair = Mats.Hex("e8e8f0"); l.hair_ = 4; l.shirt = Mats.Hex("c86a8a"); l.pants = Mats.Hex("8a4a6a"); l.extra = 6; l.height = 0.85f; l.skin = skins[0]; break; // Edna
                case 2: l.shirt = Mats.Hex("6a6a6a"); l.hat = 6; l.accent = Mats.Hex("e04040"); l.hair_ = 5; break; // student
                case 3: l.shirt = Mats.Hex("f4f8f8"); l.extra = 3; l.hair_ = 1; l.pants = Mats.Hex("40b0c0"); break; // dentist
                case 4: l.shirt = Mats.Hex("e08a3a"); l.hair_ = 2; l.extra = 4; l.accent = Mats.Hex("f0e0a0"); break; // mom
                case 5: l.shirt = Mats.Hex("f4f4f4"); l.hat = 3; l.extra = 4; l.accent = Mats.Hex("c83a2a"); break; // chef
                case 6: l.shirt = Mats.Hex("8a2a4a"); l.extra = 6; l.hat = 7; l.hair = Mats.Hex("d8b060"); l.hair_ = 4; break; // lady
                case 7: l.shirt = Mats.Hex("f0f0f0"); l.extra = 5; l.hair = Mats.Hex("f0f0f0"); l.hair_ = 5; l.accent = Mats.Hex("40ff80"); break; // mad scientist
                case 8: l.shirt = Mats.Hex("4a6a3a"); l.hat = 6; l.accent = Mats.Hex("e0a030"); l.width = 1.2f; l.belly = 0.4f; break; // farmer
                case 9: l.shirt = Mats.Hex("1a3a5a"); l.extra = 3; l.hair_ = 4; break; // curator
                case 10: l.shirt = Mats.Hex("2a3a5a"); l.hat = 2; l.extra = 7; l.skin = Mats.Hex("c0e8f0"); break; // ghost
                case 11: l.shirt = Mats.Hex("3a3a4a"); l.hat = 4; l.extra = 3; l.skin = Mats.Hex("9ab0c0"); l.width = 1.15f; l.belly = 0.5f; break; // Gillbert
                case 12: l.shirt = Mats.Hex("f08a3a"); l.pants = Mats.Hex("d8c8a0"); l.hat = 1; l.extra = 1; l.hair = Mats.Hex("6a4020"); l.width = 1.12f; l.belly = 0.45f; break; // Dave (backyard dad)
                case 13: l.shirt = Mats.Hex("2a3a6a"); l.pants = Mats.Hex("1a2440"); l.hair = Mats.Hex("b8b8c0"); l.hair_ = 4; l.extra = 3; l.height = 0.9f; break; // Mrs. Tanaka
                case 14: l.shirt = Mats.Hex("8a7a4a"); l.pants = Mats.Hex("4a4a30"); l.hat = 1; l.accent = Mats.Hex("3a6a2a"); l.width = 1.08f; break; // Ranger Rick
                case 15: l.shirt = Mats.Hex("1a2a5a"); l.pants = Mats.Hex("141a30"); l.hat = 1; l.accent = Mats.Hex("ffd040"); break; // police
            }
            return l;
        }

        public static CharRig Build(Transform parent, CharLook l, int layer)
        {
            var root = new GameObject("Char");
            root.transform.SetParent(parent, false);
            var rig = root.AddComponent<CharRig>();
            float H = l.height, Wd = l.width;
            var body = new GameObject("Body").transform; body.SetParent(root.transform, false);
            rig.body = body;
            Color32 skin = C(l.skin), shirt = C(l.shirt), pants = C(l.pants), hair = C(l.hair), shoes = C(l.shoes), acc = C(l.accent);
            // torso
            var mb = new MB();
            if (l.robot)
            {
                mb.RoundBox(new Vector3(0, 1.0f * H, 0), new Vector3(0.48f * Wd, 0.55f * H, 0.32f), 0.08f, shirt, 3);
                mb.Box(new Vector3(0, 1.05f * H, 0.165f), new Vector3(0.2f, 0.14f, 0.01f), Mats.Glow(acc));
                for (int i = 0; i < 3; i++) mb.Sphere(new Vector3(-0.08f + i * 0.08f, 0.88f * H, 0.165f), 0.02f, Mats.Glow(i == 1 ? (Color32)Mats.Hex("ff4040") : (Color32)Mats.Hex("40ff80")), 4, 6);
                mb.Cylinder(new Vector3(0, 0.62f * H, 0), 0.12f * H, 0.16f, 0.2f, 10, pants);
            }
            else
            {
                mb.RoundBox(new Vector3(0, 1.02f * H, 0), new Vector3(0.46f * Wd, 0.52f * H, 0.28f + l.belly * 0.08f), 0.11f, shirt, 3);
                if (l.belly > 0) mb.Sphere(new Vector3(0, 0.92f * H, 0.08f), new Vector3(0.22f * Wd, 0.2f, 0.14f + l.belly * 0.06f), shirt, 7, 10);
                mb.RoundBox(new Vector3(0, 0.72f * H, 0), new Vector3(0.44f * Wd, 0.16f, 0.27f), 0.06f, pants, 2);
                mb.Cylinder(new Vector3(0, 1.27f * H, 0), 0.08f, 0.08f, 0.075f, 8, skin);
                if (l.extra == 4) mb.RoundBox(new Vector3(0, 0.9f * H, 0.15f), new Vector3(0.36f * Wd, 0.5f * H, 0.02f), 0.01f, acc, 1);
                if (l.extra == 5) { mb.RoundBox(new Vector3(0, 0.88f * H, 0), new Vector3(0.5f * Wd, 0.7f * H, 0.31f), 0.1f, (Color32)Color.white, 2); mb.Box(new Vector3(0.12f, 1.05f * H, 0.16f), new Vector3(0.08f, 0.1f, 0.01f), acc); }
                if (l.extra == 6) for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-1.2f, 1.2f, i / 8f); mb.Sphere(new Vector3(Mathf.Sin(a) * 0.11f, 1.24f * H - Mathf.Cos(a) * 0.05f, 0.1f + Mathf.Cos(a) * 0.02f), 0.018f, (Color32)Mats.Hex("f8f4ec"), 4, 6); }
                if (l.hat == 1 || l.hat == 6 || (l.hat == 0 && l.extra == 0)) mb.Box(new Vector3(0, 1.15f * H, 0.142f), new Vector3(0.05f, 0.05f, 0.01f), acc);
            }
            var torso = Mats.MakeObj("Torso", mb.ToMesh("torso"), Mats.Vertex, body); torso.layer = layer;
            // head
            var head = new GameObject("Head").transform; head.SetParent(body, false); head.localPosition = new Vector3(0, 1.36f * H, 0);
            rig.head = head;
            var hb = new MB();
            Transform eyesT = null;
            if (l.robot)
            {
                hb.Cylinder(new Vector3(0, -0.04f, 0), 0.06f, 0.14f, 0.14f, 12, shirt);
                var eb = new MB();
                eb.Sphere(new Vector3(0, 0.17f, 0), 0.2f, new Color32(180, 230, 255, 255), 12, 16);
                var bowl = Mats.MakeObj("Bowl", eb.ToMesh("bowl"), Mats.Glass(), head, false); bowl.layer = layer;
                bowl.GetComponent<MeshRenderer>().material.renderQueue = 3001;
                // tiny pilot fish
                var pf = FishView.Create(FishDB.ByName("Goldfish") ?? FishDB.Get(0), head, 0.09f / Mathf.Max(0.05f, (FishDB.ByName("Goldfish") ?? FishDB.Get(0)).length));
                pf.transform.localPosition = new Vector3(0, 0.15f, 0.02f); pf.transform.localRotation = Quaternion.identity;
                Mats.SetLayerRecursive(pf.gameObject, layer);
                hb.Box(new Vector3(0, 0.03f, 0), new Vector3(0.36f, 0.04f, 0.1f), acc);
                hb.Cylinder(new Vector3(0.2f, 0.25f, 0), 0.18f, 0.008f, 0.008f, 4, shirt);
                hb.Sphere(new Vector3(0.2f, 0.44f, 0), 0.025f, Mats.Glow(acc), 5, 7);
            }
            Vector3[,] skull = null;
            if (!l.robot) skull = BodyArt.Head(hb, l, false);
            var headGo = Mats.MakeObj("HeadMesh", hb.ToMesh("head"), Mats.Vertex, head); headGo.layer = layer;
            if (skull != null)
            {
                // one small mesh per expression (mouth, brows, drawn-on eyes); CharRig.expr picks the visible one
                rig.faces = new GameObject[BodyArt.ExprCount];
                for (int e = 0; e < BodyArt.ExprCount; e++)
                {
                    var fb = new MB();
                    BodyArt.FaceParts(fb, l, skull, e);
                    var fg = Mats.MakeObj("Face" + e, fb.ToMesh("face" + e), Mats.Vertex, head); fg.layer = layer;
                    fg.SetActive(e == 0);
                    rig.faces[e] = fg;
                }
            }
            if (!l.robot)
            {
                var eb = new MB();
                BodyArt.Eyes(eb, l);
                var eyesRoot = new GameObject("Eyes").transform; eyesRoot.SetParent(head, false); eyesRoot.localPosition = new Vector3(0, 0.15f, 0);
                var eg = Mats.MakeObj("EyeMesh", eb.ToMesh("eyes"), Mats.Vertex, eyesRoot); eg.transform.localPosition = new Vector3(0, -0.15f, 0); eg.layer = layer;
                rig.eyes = eyesRoot;
            }
            // arms
            Color32 handC = l.robot ? (Color32)Mats.Hex("8a98a8") : skin;
            rig.armL = Limb(body, "ArmL", new Vector3(-0.27f * Wd, 1.2f * H, 0), 0.6f * H, 0.065f, shirt, handC, layer, true, out rig.handL);
            rig.armR = Limb(body, "ArmR", new Vector3(0.27f * Wd, 1.2f * H, 0), 0.6f * H, 0.065f, shirt, handC, layer, true, out rig.handR);
            rig.gripR = rig.armR.Find("ArmRGrip") ? rig.armR.Find("ArmRGrip").gameObject : null;
            rig.openR = rig.armR.Find("ArmROpen") ? rig.armR.Find("ArmROpen").gameObject : null;
            rig.legL = Limb(root.transform, "LegL", new Vector3(-0.11f * Wd, 0.72f * H, 0), 0.72f * H, 0.085f, pants, shoes, layer, false, out _);
            rig.legR = Limb(root.transform, "LegR", new Vector3(0.11f * Wd, 0.72f * H, 0), 0.72f * H, 0.085f, pants, shoes, layer, false, out _);
            rig.height = 1.75f * H;
            if (l.extra == 7) foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) { var m = r.material; m.SetFloat("_Pale", 0.6f); }
            rig.rends = root.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        static Transform Limb(Transform parent, string name, Vector3 pivot, float len, float r, Color32 c, Color32 end, int layer, bool arm, out Transform hand)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pivot;
            var mb = new MB();
            mb.Capsule(new Vector3(0, -len * 0.45f, 0), len * 0.9f, r, c, 8);
            if (arm)
            {
                // a cuff at the end of the sleeve, then a real hand (relaxed, and a gripping one for held things)
                float wristY = -len * 0.88f;
                mb.Cylinder(new Vector3(0, wristY - 0.004f, 0), 0.03f, r * 1.04f, r * 0.98f, 10, Mats.Shade(c, 0.85f));
                bool right = pivot.x > 0;
                var rot = Quaternion.LookRotation(Vector3.down, right ? Vector3.right : Vector3.left);
                var wrist = new Vector3(0, wristY - 0.012f, 0);
                var open = new MB(); BodyArt.Hand(open, wrist, rot, 1.18f, 0.3f, end, right, null, 0.15f);
                var grip = new MB(); BodyArt.Hand(grip, wrist, rot, 1.18f, 0.82f, end, right, null, 0.7f);
                var og = Mats.MakeObj(name + "Open", open.ToMesh(name + "Open"), Mats.Vertex, t); og.layer = layer;
                var gg = Mats.MakeObj(name + "Grip", grip.ToMesh(name + "Grip"), Mats.Vertex, t); gg.layer = layer; gg.SetActive(false);
            }
            else mb.RoundBox(new Vector3(0, -len + 0.03f, 0.05f), new Vector3(r * 2.4f, 0.08f, r * 3.6f), 0.03f, end, 2);
            var go = Mats.MakeObj(name + "Mesh", mb.ToMesh(name), Mats.Vertex, t); go.layer = layer;
            // attach point for held things: the middle of the palm
            hand = new GameObject("Hand").transform; hand.SetParent(t, false); hand.localPosition = new Vector3(0, -len * 0.88f - 0.075f, 0.012f);
            return t;
        }
    }
}
