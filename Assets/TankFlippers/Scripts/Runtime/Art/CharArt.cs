using UnityEngine;

namespace TF
{
    public class CharRig : MonoBehaviour
    {
        public Transform body, head, armL, armR, legL, legR, handR, handL, eyes;
        public float height = 1.75f;
        public Renderer[] rends;
        // animation state
        public float speed;            // m/s horizontal
        public bool grounded = true;
        public int emote;              // 0 none, 1 wave, 2 dance, 3 highfive, 4 scrub, 5 sit, 6 phone, 7 point, 8 stunned
        public float emoteT;
        public Vector3 lookAt; public bool hasLook;
        public float scrub;            // 0..1 arm working
        float phase, blinkT = 2f;
        Quaternion headBase;

        void Start() { if (head) headBase = head.localRotation; }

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
            if (scrub > 0.01f && emote == 0) aR = Vector3.Lerp(aR, new Vector3(-75 + Mathf.Sin(Time.time * 18) * 15, Mathf.Cos(Time.time * 18) * 15, 0), scrub);
            if (armL) armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(aL), 1 - Mathf.Exp(-14 * dt));
            if (armR) armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(aR), 1 - Mathf.Exp(-14 * dt));
            if (legL) legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(lL), 1 - Mathf.Exp(-14 * dt));
            if (legR) legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(lR), 1 - Mathf.Exp(-14 * dt));
            if (body)
            {
                body.localPosition = Vector3.Lerp(body.localPosition, new Vector3(0, bodyY, 0), 1 - Mathf.Exp(-12 * dt));
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(bodyTilt + Mathf.Clamp(sp, 0, 6) * 1.5f, bodyYaw, 0), 1 - Mathf.Exp(-10 * dt));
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
                head.localRotation = Quaternion.Slerp(head.localRotation, target, 1 - Mathf.Exp(-8 * dt));
            }
            if (eyes)
            {
                blinkT -= dt;
                float sy = 1;
                if (blinkT < 0.12f) sy = 0.1f;
                if (blinkT < 0) blinkT = 2f + Random.value * 3f;
                eyes.localScale = new Vector3(1, sy, 1);
            }
        }
    }

    public class CharLook
    {
        public Color skin = Mats.Hex("f0c8a0"), shirt = Mats.Hex("3a8ad8"), pants = Mats.Hex("3a4a6a"), hair = Mats.Hex("6a4020"), shoes = Mats.Hex("3a3030"), accent = Mats.Hex("ff8a2a");
        public int hair_ = 1;       // 0 bald, 1 short, 2 long, 3 mohawk, 4 bun, 5 curly
        public int hat;             // 0 none, 1 beanie, 2 captain, 3 chef, 4 top hat, 5 bowl (robot), 6 cap, 7 tiara
        public int extra;           // 0 none, 1 beard, 2 goggles, 3 glasses, 4 apron, 5 labcoat, 6 pearls, 7 ghost
        public float height = 1.0f, width = 1.0f, belly = 0f;
        public bool robot;
        public string name;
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
                case 0: return new CharLook { skin = Mats.Hex("e8b088"), shirt = Mats.Hex("28b8c8"), pants = Mats.Hex("f0d8a0"), hair = Mats.Hex("f0c860"), hair_ = 2, hat = 1, accent = Mats.Hex("ff8a2a"), shoes = Mats.Hex("40a0ff"), height = 1.02f };
                case 1: return new CharLook { skin = Mats.Hex("c8906a"), shirt = Mats.Hex("2a2a36"), pants = Mats.Hex("2a2a36"), hair = Mats.Hex("ff4fa0"), hair_ = 3, extra = 2, accent = Mats.Hex("20e0c0"), shoes = Mats.Hex("20e0c0"), height = 0.97f, width = 0.92f };
                case 2: return new CharLook { skin = Mats.Hex("f0c0a0"), shirt = Mats.Hex("ffd040"), pants = Mats.Hex("2a3a5a"), hair = Mats.Hex("f4f4f4"), hair_ = 0, hat = 2, extra = 1, accent = Mats.Hex("2a3a5a"), shoes = Mats.Hex("3a2a20"), height = 0.95f, width = 1.12f, belly = 0.6f };
                default: return new CharLook { skin = Mats.Hex("b8c4d0"), shirt = Mats.Hex("d8e0e8"), pants = Mats.Hex("8a98a8"), hair = Mats.Hex("40d0ff"), hair_ = 0, hat = 5, accent = Mats.Hex("40d0ff"), shoes = Mats.Hex("5a6878"), robot = true, height = 1.0f };
            }
        }

        public static CharLook NpcLook(int look, int seed)
        {
            var rng = new System.Random(seed * 13 + look);
            Color[] skins = { Mats.Hex("f4d0b0"), Mats.Hex("e0b090"), Mats.Hex("c08a60"), Mats.Hex("8a5a3a"), Mats.Hex("5a3a24") };
            Color[] hairs = { Mats.Hex("2a1a10"), Mats.Hex("6a4020"), Mats.Hex("d8b060"), Mats.Hex("a03020"), Mats.Hex("909090") };
            var l = new CharLook { skin = skins[rng.Next(skins.Length)], hair = hairs[rng.Next(hairs.Length)], hair_ = rng.Next(1, 6), shirt = Color.HSVToRGB((float)rng.NextDouble(), 0.5f, 0.85f), pants = Color.HSVToRGB((float)rng.NextDouble(), 0.3f, 0.4f), height = 0.92f + (float)rng.NextDouble() * 0.14f, width = 0.9f + (float)rng.NextDouble() * 0.25f };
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
            else
            {
                hb.Sphere(new Vector3(0, 0.13f, 0), new Vector3(0.17f, 0.19f, 0.17f), skin, 10, 14);
                hb.Sphere(new Vector3(0, 0.09f, 0.165f), new Vector3(0.035f, 0.03f, 0.03f), Mats.Shade(skin, 0.92f), 6, 8); // nose
                hb.Sphere(new Vector3(0.165f, 0.12f, 0), new Vector3(0.025f, 0.045f, 0.03f), skin, 5, 7);
                hb.Sphere(new Vector3(-0.165f, 0.12f, 0), new Vector3(0.025f, 0.045f, 0.03f), skin, 5, 7);
                hb.Box(new Vector3(0, 0.035f, 0.155f), new Vector3(0.07f, 0.012f, 0.01f), Mats.Shade(skin, 0.6f)); // mouth
                // hair
                switch (l.hair_)
                {
                    case 1: hb.Sphere(new Vector3(0, 0.2f, -0.01f), new Vector3(0.18f, 0.14f, 0.18f), hair, 8, 12); break;
                    case 2: hb.Sphere(new Vector3(0, 0.19f, -0.02f), new Vector3(0.185f, 0.15f, 0.19f), hair, 8, 12); hb.RoundBox(new Vector3(0, 0.02f, -0.1f), new Vector3(0.34f, 0.3f, 0.12f), 0.05f, hair, 2); break;
                    case 3: for (int i = 0; i < 7; i++) hb.Cone(new Vector3(0, 0.27f, -0.12f + i * 0.04f), 0.15f - Mathf.Abs(i - 3) * 0.02f, 0.035f, 6, hair); hb.Sphere(new Vector3(0, 0.2f, -0.01f), new Vector3(0.172f, 0.1f, 0.172f), Mats.Shade(hair, 0.6f), 6, 10); break;
                    case 4: hb.Sphere(new Vector3(0, 0.2f, -0.01f), new Vector3(0.18f, 0.14f, 0.18f), hair, 8, 12); hb.Sphere(new Vector3(0, 0.33f, -0.06f), 0.08f, hair, 7, 10); break;
                    case 5: for (int i = 0; i < 10; i++) { float a = i / 10f * Mathf.PI * 2; hb.Sphere(new Vector3(Mathf.Cos(a) * 0.14f, 0.25f, Mathf.Sin(a) * 0.12f - 0.02f), 0.07f, hair, 5, 7); } break;
                }
                if (l.extra == 1) { hb.Sphere(new Vector3(0, -0.02f, 0.1f), new Vector3(0.15f, 0.12f, 0.1f), hair, 7, 10); hb.Sphere(new Vector3(0, 0.06f, 0.15f), new Vector3(0.08f, 0.02f, 0.03f), hair, 4, 8); }
                if (l.extra == 2) { hb.Torus(new Vector3(0, 0.25f, 0.01f), 0.18f, 0.02f, 16, 5, (Color32)Mats.Hex("2a2a36")); hb.Box(new Vector3(0.06f, 0.27f, 0.17f), new Vector3(0.09f, 0.06f, 0.03f), (Color32)Mats.Hex("80e0ff")); hb.Box(new Vector3(-0.06f, 0.27f, 0.17f), new Vector3(0.09f, 0.06f, 0.03f), (Color32)Mats.Hex("80e0ff")); }
                if (l.extra == 3) { for (int g = -1; g <= 1; g += 2) { hb.Push(new Vector3(g * 0.062f, 0.15f, 0.175f), Quaternion.Euler(90, 0, 0)); hb.Torus(Vector3.zero, 0.038f, 0.007f, 12, 4, (Color32)Mats.Hex("2a2a2a")); hb.Pop(); } hb.Box(new Vector3(0, 0.155f, 0.18f), new Vector3(0.05f, 0.008f, 0.008f), (Color32)Mats.Hex("2a2a2a")); }
                switch (l.hat)
                {
                    case 1: hb.Sphere(new Vector3(0, 0.23f, -0.01f), new Vector3(0.19f, 0.15f, 0.19f), acc, 8, 12); hb.Torus(new Vector3(0, 0.2f, -0.01f), 0.18f, 0.025f, 14, 5, Mats.Shade(acc, 0.85f)); hb.Sphere(new Vector3(0, 0.38f, -0.02f), 0.04f, (Color32)Color.white, 5, 7); break;
                    case 2: hb.Cylinder(new Vector3(0, 0.24f, 0), 0.1f, 0.19f, 0.2f, 14, (Color32)Color.white); hb.Cylinder(new Vector3(0, 0.235f, 0.02f), 0.02f, 0.2f, 0.2f, 14, (Color32)Mats.Hex("1a2a4a")); hb.Box(new Vector3(0, 0.25f, 0.17f), new Vector3(0.16f, 0.02f, 0.1f), (Color32)Mats.Hex("1a2a4a")); hb.Box(new Vector3(0, 0.3f, 0.195f), new Vector3(0.05f, 0.04f, 0.01f), (Color32)Mats.Hex("ffd040")); break;
                    case 3: hb.Cylinder(new Vector3(0, 0.24f, 0), 0.08f, 0.17f, 0.17f, 12, (Color32)Color.white); hb.Sphere(new Vector3(0, 0.4f, 0), new Vector3(0.22f, 0.13f, 0.22f), (Color32)Color.white, 7, 12); break;
                    case 4: hb.Cylinder(new Vector3(0, 0.25f, 0), 0.02f, 0.25f, 0.25f, 14, (Color32)Mats.Hex("1a1a1a")); hb.Cylinder(new Vector3(0, 0.26f, 0), 0.22f, 0.14f, 0.15f, 14, (Color32)Mats.Hex("1a1a1a")); hb.Cylinder(new Vector3(0, 0.28f, 0), 0.04f, 0.152f, 0.152f, 14, (Color32)Mats.Hex("c03030")); break;
                    case 6: hb.Sphere(new Vector3(0, 0.22f, -0.01f), new Vector3(0.18f, 0.12f, 0.18f), acc, 8, 12); hb.Box(new Vector3(0, 0.22f, 0.19f), new Vector3(0.22f, 0.02f, 0.14f), acc); break;
                    case 7: for (int i = 0; i < 5; i++) hb.Cone(new Vector3(-0.08f + i * 0.04f, 0.3f, 0.06f), 0.05f + (i == 2 ? 0.04f : 0), 0.012f, 4, (Color32)Mats.Hex("ffd040")); break;
                }
            }
            var headGo = Mats.MakeObj("HeadMesh", hb.ToMesh("head"), Mats.Vertex, head); headGo.layer = layer;
            if (!l.robot)
            {
                var eb = new MB();
                eb.Sphere(new Vector3(0.062f, 0.15f, 0.148f), new Vector3(0.03f, 0.036f, 0.02f), (Color32)Color.white, 6, 8);
                eb.Sphere(new Vector3(-0.062f, 0.15f, 0.148f), new Vector3(0.03f, 0.036f, 0.02f), (Color32)Color.white, 6, 8);
                eb.Sphere(new Vector3(0.062f, 0.15f, 0.165f), new Vector3(0.015f, 0.02f, 0.01f), (Color32)Mats.Hex("1a1a24"), 5, 6);
                eb.Sphere(new Vector3(-0.062f, 0.15f, 0.165f), new Vector3(0.015f, 0.02f, 0.01f), (Color32)Mats.Hex("1a1a24"), 5, 6);
                var eyesRoot = new GameObject("Eyes").transform; eyesRoot.SetParent(head, false); eyesRoot.localPosition = new Vector3(0, 0.15f, 0);
                var eg = Mats.MakeObj("EyeMesh", eb.ToMesh("eyes"), Mats.Vertex, eyesRoot); eg.transform.localPosition = new Vector3(0, -0.15f, 0); eg.layer = layer;
                rig.eyes = eyesRoot;
            }
            // arms
            rig.armL = Limb(body, "ArmL", new Vector3(-0.27f * Wd, 1.2f * H, 0), 0.6f * H, 0.065f, shirt, l.robot ? shirt : skin, layer, true, out rig.handL);
            rig.armR = Limb(body, "ArmR", new Vector3(0.27f * Wd, 1.2f * H, 0), 0.6f * H, 0.065f, shirt, l.robot ? shirt : skin, layer, true, out rig.handR);
            rig.legL = Limb(root.transform, "LegL", new Vector3(-0.11f * Wd, 0.72f * H, 0), 0.72f * H, 0.085f, pants, shoes, layer, false, out _);
            rig.legR = Limb(root.transform, "LegR", new Vector3(0.11f * Wd, 0.72f * H, 0), 0.72f * H, 0.085f, pants, shoes, layer, false, out _);
            rig.height = 1.75f * H;
            if (l.extra == 7) foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) { var m = r.material; m.SetFloat("_Pale", 0.6f); }
            rig.rends = root.GetComponentsInChildren<Renderer>();
            return rig;
        }

        static Transform Limb(Transform parent, string name, Vector3 pivot, float len, float r, Color32 c, Color32 end, int layer, bool arm, out Transform hand)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pivot;
            var mb = new MB();
            mb.Capsule(new Vector3(0, -len * 0.45f, 0), len * 0.9f, r, c, 8);
            if (arm) mb.Sphere(new Vector3(0, -len + 0.02f, 0), r * 1.25f, end, 6, 8);
            else mb.RoundBox(new Vector3(0, -len + 0.03f, 0.05f), new Vector3(r * 2.4f, 0.08f, r * 3.6f), 0.03f, end, 2);
            var go = Mats.MakeObj(name + "Mesh", mb.ToMesh(name), Mats.Vertex, t); go.layer = layer;
            hand = new GameObject("Hand").transform; hand.SetParent(t, false); hand.localPosition = new Vector3(0, -len + 0.02f, 0.02f);
            return t;
        }
    }
}
