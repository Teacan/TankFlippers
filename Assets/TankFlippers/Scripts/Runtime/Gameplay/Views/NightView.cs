using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Night jobs on every peer: the jet boats (and driving the local one), the ranger's boat with its
    /// searchlight, the bubbling fishing spots, and the night HUD (noise meter, police countdown, flashing lights).</summary>
    public partial class NightView : MonoBehaviour
    {
        public static NightView I;
        World w;
        bool lake;
        const int NB = NightState.Boats;
        readonly Transform[] boats = new Transform[NB];
        readonly Collider[] boatCols = new Collider[NB];
        readonly Vector3[] visPos = new Vector3[NB];
        readonly float[] visYaw = new float[NB], visSpd = new float[NB];
        Transform ranger, beamPivot;
        Light beam;
        Renderer sirenRed, sirenBlue;
        MaterialPropertyBlock mpb;
        readonly List<Transform> rings = new List<Transform>();
        float t, jumpT, sprayT;
        static readonly Vector3 Seat = new Vector3(0, 0.3f, -0.38f);

        // local driving
        public static bool Driving => I != null && I.myBoat >= 0;
        int myBoat = -1;
        Vector3 bpos;
        float heading, spd, unboardT = -9;

        // HUD
        Canvas canvas;
        RectTransform panel;
        Image flash, iconGlyph, iconDisc;
        RectTransform icon;
        string iconName = "night";
        TextMeshProUGUI title;
        KeyText sub;
        Chip loot;
        LiquidBar bar;
        float alarmMax = 40f;

        public static void Attach(World world)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("NightView");
            go.transform.SetParent(world.root, false);
            I = go.AddComponent<NightView>();
            I.w = world;
            I.lake = world.locId == Jobs.LakeLoc;
            I.Build();
        }

        void OnDestroy()
        {
            if (canvas) Destroy(canvas.gameObject);
            StopFishing(false);
            if (I == this) { I = null; PlayerController.InBoat = false; }
            Sfx.StopLoops();
        }

        // ================================================================== build
        void Build()
        {
            mpb = new MaterialPropertyBlock();
            if (lake)
            {
                for (int i = 0; i < NB; i++)
                {
                    var go = Mats.MakeObj("JetBoat" + i, JetBoatMesh(i), Mats.Vertex, transform);
                    go.layer = Layers.Interact;
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0, 0.35f, -0.1f);
                    bc.size = new Vector3(1.3f, 0.8f, 3.0f);
                    var it = go.AddComponent<Interact>();
                    it.kind = IK.Boat;
                    it.id = i;
                    boats[i] = go.transform;
                    boatCols[i] = bc;
                    visPos[i] = w.night.boatPos[i];
                    visYaw[i] = w.night.boatYaw[i];
                }
                BuildRanger();
            }
            else BuildDoors();
            BuildRack();
            BuildHud();
        }

        /// <summary>The loot rack: a slatted shelf folded down from the van's side, with a rail so no bucket slides off.</summary>
        void BuildRack()
        {
            var info = w.info;
            if (info.spawns == null || info.spawns.Length == 0) return;
            float sd = w.RackSide, y = World.RackY, x0 = 1.0f, x1 = 1.42f, z0 = -1.1f, z1 = 1.25f;
            Color32 wood = C("8a6238"), wood2 = C("7a5430"), steel = C("3a3e4a"), chrome = C("c8ccd4");
            var mb = new MB();
            float zm = (z0 + z1) * 0.5f, zl = z1 - z0;
            for (int i = 0; i < 4; i++)
                mb.RoundBox(new Vector3(sd * (x0 + 0.05f + i * 0.105f), y - 0.012f, zm), new Vector3(0.092f, 0.024f, zl), 0.006f,
                    i % 2 == 0 ? wood : wood2, 1);
            foreach (var z in new[] { z0 + 0.12f, zm, z1 - 0.12f })
            {
                mb.Box(new Vector3(sd * (x0 + x1) * 0.5f, y - 0.036f, z), new Vector3(x1 - x0, 0.024f, 0.04f), steel);
                // chains up to the van's side
                for (int i = 0; i < 9; i++)
                {
                    float k = i / 8f;
                    mb.Sphere(new Vector3(sd * Mathf.Lerp(x1 - 0.02f, x0 + 0.012f, k), y + 0.01f + 0.4f * k, z), 0.011f, chrome, 4, 6);
                }
                mb.Cylinder(new Vector3(sd * (x1 - 0.012f), y - 0.02f, z), 0.13f, 0.008f, 0.008f, 6, steel);
            }
            mb.Box(new Vector3(sd * (x1 - 0.012f), y + 0.11f, zm), new Vector3(0.016f, 0.02f, zl), steel);
            var go = Mats.MakeObj("LootRack", mb.ToMesh("lootrack"), Mats.Vertex, w.root);
            go.transform.localPosition = info.van;
            go.transform.localRotation = Quaternion.Euler(0, info.vanYaw, 0);
            go.layer = Layers.Interact;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(sd * (x0 + x1) * 0.5f, y * 0.5f, zm);
            bc.size = new Vector3(x1 - x0, y, zl);
            var it = go.AddComponent<Interact>();
            it.kind = IK.Van;
            Locations.Label(go.transform, "LOOT", new Vector3(sd * (x1 + 0.003f), y - 0.03f, zm), sd * 90f, 0.055f,
                new Color(0.96f, 0.9f, 0.75f));
        }

        // ================================================================== heist: doors that lock, the doorbell
        class DoorVis
        {
            public Transform[] vis, col;
            public float[] sign;
            public float ang, target;
            public byte shown = 255;
        }

        readonly List<DoorVis> doors = new List<DoorVis>();

        void BuildDoors()
        {
            var info = w.info;
            Color32 wood = C("5a3020"), panel = C("6e3c28"), brass = C("e8c050"), dark = C("2a1a12");
            for (int i = 0; i < info.heistDoors.Count; i++)
            {
                var d = info.heistDoors[i];
                var dv = new DoorVis();
                var frame = new GameObject("HeistDoor" + i).transform;
                frame.SetParent(w.root, false);
                frame.localPosition = d.pos;
                frame.localRotation = Quaternion.Euler(0, d.yaw, 0);
                int leaves = d.width > 1.6f ? 2 : 1;
                float lw = d.width / leaves - 0.015f, h = d.height - 0.02f;
                dv.vis = new Transform[leaves];
                dv.col = new Transform[leaves];
                dv.sign = new float[leaves];
                for (int k = 0; k < leaves; k++)
                {
                    float s = k == 0 ? 1f : -1f; // the leaf runs from its hinge towards +x (left leaf) or -x (right leaf)
                    var hinge = new Vector3(-s * d.width * 0.5f, 0, 0);
                    var mb = new MB();
                    mb.Push(new Vector3(s * lw * 0.5f, 0, 0), Quaternion.identity);
                    mb.Box(new Vector3(0, h * 0.5f, 0), new Vector3(lw, h, 0.05f), wood);
                    foreach (var side in new[] { 1f, -1f })
                    {
                        // raised panels both sides, a brass knob and a keyhole plate on the side away from the hinge
                        float py0 = 0.18f, pmid = h * 0.47f, py1 = h - 0.16f;
                        mb.Box(new Vector3(0, (py0 + pmid) * 0.5f, side * 0.029f), new Vector3(lw - 0.2f, pmid - py0 - 0.06f, 0.012f),
                            panel);
                        mb.Box(new Vector3(0, (pmid + py1) * 0.5f + 0.03f, side * 0.029f),
                            new Vector3(lw - 0.2f, py1 - pmid - 0.06f, 0.012f), panel);
                        float kx = s * (lw * 0.5f - 0.09f);
                        mb.Box(new Vector3(kx, 1.0f, side * 0.032f), new Vector3(0.05f, 0.2f, 0.01f), brass);
                        mb.Sphere(new Vector3(kx, 1.04f, side * 0.06f), 0.032f, brass, 5, 8);
                        mb.Box(new Vector3(kx, 0.93f, side * 0.038f), new Vector3(0.012f, 0.03f, 0.004f), dark);
                    }
                    mb.Pop();
                    var vp = new GameObject("Leaf" + k).transform;
                    vp.SetParent(frame, false);
                    vp.localPosition = hinge;
                    Mats.MakeObj("Mesh", mb.ToMesh("heistdoor"), Mats.Vertex, vp);
                    var cp = new GameObject("LeafCol" + k).transform;
                    cp.SetParent(frame, false);
                    cp.localPosition = hinge;
                    var cgo = new GameObject("Col");
                    cgo.transform.SetParent(cp, false);
                    cgo.layer = Layers.Default;
                    // (no gap between two leaves: aiming at the middle of a double door found nothing)
                    var bc = cgo.AddComponent<BoxCollider>();
                    float cw = d.width / leaves;
                    bc.center = new Vector3(s * cw * 0.5f, h * 0.5f, 0);
                    bc.size = new Vector3(cw, h, 0.07f);
                    var it = cgo.AddComponent<Interact>();
                    it.kind = IK.HeistDoor;
                    it.id = i;
                    dv.vis[k] = vp;
                    dv.col[k] = cp;
                    dv.sign[k] = s;
                }
                doors.Add(dv);
            }
            if (info.heistDoors.Count > 0)
            {
                // the doorbell: a brass plate with a glowing button beside the front door
                var mb = new MB();
                mb.RoundBox(new Vector3(0, 0, 0.012f), new Vector3(0.085f, 0.13f, 0.024f), 0.01f, brass);
                mb.Cylinder(new Vector3(0, 0.01f, 0.026f), 0.012f, 0.022f, 0.022f, 12, C("fff0c0"));
                var bell = Mats.MakeObj("Doorbell", mb.ToMesh("doorbell"), Mats.Vertex, w.root);
                bell.transform.localPosition = info.doorbell;
                bell.transform.localRotation = Quaternion.Euler(0, info.doorbellYaw, 0);
                bell.layer = Layers.Interact;
                var bc = bell.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, 0, 0.05f);
                bc.size = new Vector3(0.24f, 0.3f, 0.1f);
                var it = bell.AddComponent<Interact>();
                it.kind = IK.Doorbell;
                it.id = 0;
                var glow = new MB();
                glow.Sphere(new Vector3(0, 0.01f, 0.03f), 0.014f, Mats.Glow(C("ffd870")), 5, 8);
                var g = Mats.MakeObj("Glow", glow.ToMesh("doorbellglow"), Mats.Vertex, bell.transform);
                g.transform.localPosition = Vector3.zero;
            }
            SyncDoors();
        }

        /// <summary>The server changed a door: its collider swings at once (so walkers' paths see it), the leaf follows.</summary>
        public void SyncDoors()
        {
            bool changed = false;
            for (int i = 0; i < doors.Count; i++)
            {
                var dv = doors[i];
                byte st = i < w.night.doors.Count ? w.night.doors[i] : World.DoorLocked;
                if (st == dv.shown) continue;
                bool first = dv.shown == 255;
                dv.shown = st;
                changed = true;
                dv.target = st == World.DoorOpen ? 95f : st == World.DoorBroken ? 108f : 0f;
                if (first) dv.ang = dv.target;
                for (int k = 0; k < dv.col.Length; k++)
                    dv.col[k].localRotation = Quaternion.Euler(0, dv.sign[k] * dv.target, st == World.DoorBroken ? dv.sign[k] * 6f : 0);
            }
            if (changed) { Physics.SyncTransforms(); NavGrid.Invalidate(); }
        }

        void UpdateDoors(float dt)
        {
            foreach (var dv in doors)
            {
                float speed = dv.shown == World.DoorBroken ? 900f : 260f;
                dv.ang = Mathf.MoveTowards(dv.ang, dv.target, speed * dt);
                for (int k = 0; k < dv.vis.Length; k++)
                    dv.vis[k].localRotation = Quaternion.Euler(0, dv.sign[k] * dv.ang,
                        dv.shown == World.DoorBroken ? dv.sign[k] * 6f * Mathf.Clamp01(dv.ang / 100f)
                            : 0);
            }
        }

        static Color32 C(string h) => Mats.Hex(h);

        static readonly string[] BoatStripe = { "ff7a2a", "2fb8d8", "f2c230", "e0609a" };
        static Mesh JetBoatMesh(int which)
        {
            var mb = new MB();
            Color32 hull = C("1e2638"), hull2 = C("141a28"), stripe = C(BoatStripe[which % BoatStripe.Length]), seat = C("26262c"),
                chrome = C("c0c8d0");
            mb.RoundBox(new Vector3(0, 0.14f, -0.25f), new Vector3(1.2f, 0.4f, 2.2f), 0.15f, hull, 2);
            mb.Sphere(new Vector3(0, 0.16f, 0.9f), new Vector3(0.6f, 0.2f, 0.8f), hull, 8, 12);
            mb.Box(new Vector3(0, 0.02f, -0.2f), new Vector3(1.1f, 0.08f, 2.4f), hull2);
            mb.Box(new Vector3(0, 0.27f, -0.25f), new Vector3(1.23f, 0.06f, 2.0f), stripe);
            mb.RoundBox(new Vector3(0, 0.42f, -0.5f), new Vector3(0.5f, 0.2f, 1.05f), 0.08f, seat, 2);
            mb.RoundBox(new Vector3(0, 0.5f, 0.32f), new Vector3(0.66f, 0.3f, 0.46f), 0.1f, hull, 2);
            mb.Box(new Vector3(0, 0.66f, 0.45f), new Vector3(0.5f, 0.12f, 0.03f), C("6a9ac8")); // little windscreen
            mb.Box(new Vector3(0, 0.75f, 0.28f), new Vector3(0.8f, 0.035f, 0.035f), chrome);
            foreach (var sx in new[] { -0.4f, 0.4f }) mb.Box(new Vector3(sx, 0.75f, 0.28f), new Vector3(0.12f, 0.05f, 0.05f), seat);
            mb.Sphere(new Vector3(-0.58f, 0.36f, 0.6f), 0.045f, Mats.Glow(C("ff3a3a")), 4, 6);
            mb.Sphere(new Vector3(0.58f, 0.36f, 0.6f), 0.045f, Mats.Glow(C("3aff6a")), 4, 6);
            mb.RoundBox(new Vector3(0, 0.44f, -1.12f), new Vector3(0.62f, 0.3f, 0.34f), 0.04f, C("e8eef4"), 1); // the cooler
            mb.Box(new Vector3(0, 0.6f, -1.12f), new Vector3(0.64f, 0.03f, 0.36f), stripe);
            return mb.ToMesh("jetboat");
        }

        void BuildRanger()
        {
            var root = new GameObject("RangerBoat").transform;
            root.SetParent(transform, false);
            var mb = new MB();
            Color32 hull = C("eef0ec"), green = C("2e6a3a"), dark = C("2a2e34"), glass = C("8ab8d8");
            mb.RoundBox(new Vector3(0, 0.2f, -0.2f), new Vector3(1.9f, 0.6f, 3.6f), 0.2f, hull, 2);
            mb.Sphere(new Vector3(0, 0.22f, 1.55f), new Vector3(0.95f, 0.3f, 1.0f), hull, 8, 12);
            mb.Box(new Vector3(0, 0.38f, -0.2f), new Vector3(1.93f, 0.12f, 3.4f), green);
            mb.Box(new Vector3(0, 0.0f, -0.1f), new Vector3(1.8f, 0.1f, 3.9f), dark);
            mb.RoundBox(new Vector3(0, 0.95f, -0.5f), new Vector3(1.4f, 0.9f, 1.4f), 0.08f, hull, 2);
            mb.Box(new Vector3(0, 1.1f, 0.21f), new Vector3(1.2f, 0.45f, 0.03f), glass);
            foreach (var sx in new[] { -0.71f, 0.71f }) mb.Box(new Vector3(sx, 1.1f, -0.5f), new Vector3(0.03f, 0.4f, 1.0f), glass);
            mb.Box(new Vector3(0, 1.43f, -0.5f), new Vector3(1.5f, 0.06f, 1.5f), green);
            mb.Cylinder(new Vector3(0, 1.45f, -0.2f), 0.5f, 0.04f, 0.04f, 6, dark); // searchlight post
            Mats.MakeObj("RangerHull", mb.ToMesh("rangerboat"), Mats.Vertex, root);
            // siren lights on the roof
            var rm = new MB();
            rm.RoundBox(new Vector3(-0.3f, 1.52f, -0.75f), new Vector3(0.36f, 0.12f, 0.16f), 0.04f, Mats.Glow(C("ff2020")), 1);
            sirenRed = Mats.MakeObj("SirenRed", rm.ToMesh("sirenR"), Mats.Vertex, root, false).GetComponent<Renderer>();
            var blm = new MB();
            blm.RoundBox(new Vector3(0.3f, 1.52f, -0.75f), new Vector3(0.36f, 0.12f, 0.16f), 0.04f, Mats.Glow(C("2050ff")), 1);
            sirenBlue = Mats.MakeObj("SirenBlue", blm.ToMesh("sirenB"), Mats.Vertex, root, false).GetComponent<Renderer>();
            foreach (var sx in new[] { -1f, 1f })
            {
                var lab = Locations.Label(root, "RANGER", new Vector3(sx * 0.98f, 0.6f, -0.2f), sx > 0 ? -90 : 90, 0.42f, C("2e6a3a"));
                lab.transform.localRotation = Quaternion.Euler(0, sx > 0 ? -90 : 90, 0);
            }
            // the ranger himself, at the wheel
            var rig = CharArt.Build(root, CharArt.NpcLook(14), Layers.Default);
            rig.emote = 11;
            rig.transform.localPosition = new Vector3(0, 0.45f, -0.75f);
            // the searchlight: a lamp, a real spot light and a soft beam cone
            beamPivot = new GameObject("Beam").transform;
            beamPivot.SetParent(root, false);
            beamPivot.localPosition = new Vector3(0, 2.0f, -0.2f);
            var lampMb = new MB();
            lampMb.Cylinder(new Vector3(0, -0.15f, 0), 0.3f, 0.16f, 0.2f, 12, dark);
            lampMb.Disc(new Vector3(0, 0.16f, 0), 0.17f, 12, Vector3.up, Mats.Glow(C("fff8d8")));
            var lamp = Mats.MakeObj("Lamp", lampMb.ToMesh("lamp"), Mats.Vertex, beamPivot, false);
            lamp.transform.localRotation = Quaternion.Euler(90, 0, 0);
            beam = beamPivot.gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 38f;
            beam.spotAngle = 30f;
            beam.innerSpotAngle = 18f;
            beam.intensity = 13f;
            beam.color = new Color(1f, 0.96f, 0.85f);
            beam.shadows = LightShadows.None;
            var cone = Mats.MakeObj("Cone", ConeMesh(29f, 6.2f), Mats.Particle(null, true), beamPivot, false);
            cone.transform.localPosition = Vector3.zero;
            ranger = root;
            ranger.position = w.night.patrolPos;
        }

        /// <summary>A soft additive light cone along +z: bright at the lamp, fading out at the far end.</summary>
        static Mesh ConeMesh(float len, float r)
        {
            var m = new Mesh { name = "beamcone" };
            int seg = 20;
            var v = new List<Vector3>();
            var c = new List<Color32>();
            var tri = new List<int>();
            for (int ring = 0; ring <= 4; ring++)
            {
                float k = ring / 4f, rad = Mathf.Lerp(0.16f, r, k);
                byte a = (byte)(56 * (1f - k) * (1f - k));
                for (int i = 0; i <= seg; i++)
                {
                    float an = i * Mathf.PI * 2 / seg;
                    v.Add(new Vector3(Mathf.Cos(an) * rad, Mathf.Sin(an) * rad, k * len));
                    c.Add(new Color32(255, 246, 220, a));
                }
            }
            for (int ring = 0; ring < 4; ring++)
                for (int i = 0; i < seg; i++)
                {
                    int a0 = ring * (seg + 1) + i, b0 = a0 + seg + 1;
                    tri.AddRange(new[] { a0, b0, a0 + 1, a0 + 1, b0, b0 + 1 });
                }
            m.SetVertices(v);
            m.SetColors(c);
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh ringMesh, glowMesh;
        static void MakeRingMesh()
        {
            if (ringMesh != null) return;
            var mb = new MB();
            mb.Torus(Vector3.zero, 1f, 0.035f, 28, 4, new Color32(190, 225, 255, 90), 1f);
            ringMesh = mb.ToMesh("ripple");
        }

        Transform MakeRing(int i)
        {
            MakeRingMesh();
            var root = new GameObject("Spot" + i).transform;
            root.SetParent(transform, false);
            for (int k = 0; k < 3; k++)
            {
                var r = Mats.MakeObj("Ring" + k, ringMesh, Mats.Particle(null, true), root, false);
                r.transform.localScale = new Vector3(1, 0.3f, 1);
            }
            // moonlit mist over the bubbles: seen from far across the water
            if (glowMesh == null) glowMesh = ConeMesh(3.6f, 1.3f);
            var g = Mats.MakeObj("Mist", glowMesh, Mats.Particle(null, true), root, false);
            g.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            return root;
        }

        // ================================================================== HUD
        void BuildHud()
        {
            canvas = UIKit.MakeCanvas("NightCanvas", 11);
            var root = (RectTransform)canvas.transform;
            flash = UIKit.Node(root, "PoliceFlash").gameObject.AddComponent<Image>();
            flash.rectTransform.Fill();
            flash.raycastTarget = false;
            flash.color = Color.clear;
            panel = Skin.Glass(root, 22, "NightPanel", 0.88f, Skin.H("3a2f86"), Skin.H("0a0b26"));
            panel.At(0.5f, 1, new Vector2(0, -16), new Vector2(760, 100));
            icon = Skin.Bubble(panel, 60, Skin.H("7a5cff"), "night", "Icon");
            icon.anchorMin = icon.anchorMax = new Vector2(0, 0.5f);
            icon.anchoredPosition = new Vector2(46, 2);
            iconGlyph = icon.Find("Glyph").GetComponent<Image>();
            iconDisc = icon.Find("Disc").GetComponent<Image>();
            title = UIKit.Heading(panel, "", 30, Color.white, TextAlignmentOptions.TopLeft);
            title.rectTransform.Fill(88, 56, 190, 8);
            title.characterSpacing = 1;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            loot = Chip.Make(panel, 32, 18, "fish", UIKit.Sun, null, 240, 0.7f, "Loot");
            loot.rt.At(1, 1, new Vector2(-14, -10), loot.rt.sizeDelta);
            sub = KeyText.Make(panel, 17, new Color(0.93f, 0.93f, 1f, 0.95f), UIKit.Body, TextAlignmentOptions.MidlineLeft, "Sub");
            sub.Rt.Fill(88, 28, 16, 44);
            sub.t.textWrappingMode = TextWrappingModes.NoWrap;
            sub.t.enableAutoSizing = true;
            sub.t.fontSizeMin = 11;
            sub.t.fontSizeMax = 17;
            bar = LiquidBar.Make(panel, 654, 15, UIKit.Lime, "Bar");
            bar.Rt.At(0, 0, new Vector2(88, 11), new Vector2(654, 15));
        }

        void UpdateHud()
        {
            var n = w.night;
            bool alarm = n.alarm == NightState.Alarm;
            if (alarm && n.policeT > alarmMax) alarmMax = n.policeT;
            float fill;
            Color col;
            if (alarm)
            {
                int s = Mathf.CeilToInt(Mathf.Max(0, n.policeT));
                title.text = "POLICE IN " + s / 60 + ":" + (s % 60).ToString("00");
                title.color = Color.Lerp(Color.white, UIKit.Coral, 0.5f + 0.5f * Mathf.Sin(Time.time * 9f));
                float rd = NetPlayer.Local != null ? Vector3.Distance(NetPlayer.Local.transform.position, n.patrolPos) : 99f;
                sub.text = "Get back to the van and drive off!" + (lake && n.patrolState == 2
                    ? rd < 16f ? "  <color=#ff9a9a>The ranger is right behind you!</color>"
                        : "  <color=#ffd0a0>The ranger is after you, " + Mathf.RoundToInt(rd / 5f) * 5 + " m away</color>"
                    : "");
                fill = Mathf.Clamp01(n.policeT / alarmMax);
                col = UIKit.Coral;
                bool redPhase = Mathf.Repeat(Time.time * 2.2f, 1f) < 0.5f;
                var fc = redPhase ? new Color(1f, 0.1f, 0.15f) : new Color(0.15f, 0.3f, 1f);
                fc.a = 0.035f + 0.05f * (1f - fill);
                flash.color = fc;
            }
            else if (lake)
            {
                title.text = n.patrolState == 1 ? "RANGER: SEARCHING" : "RANGER: PATROLLING";
                title.color = Color.white;
                sub.text = Driving ? "Stay out of the searchlight · stop near the bubbles and cast your line, [Hold LMB]"
                    : "Take a jet boat from the dock [E] · stay out of the searchlight";
                float d = Vector3.Distance(NetPlayer.Local != null ? NetPlayer.Local.transform.position : Vector3.zero, n.patrolPos);
                fill = Mathf.Clamp01(1f - (d - 8f) / 42f);
                col = Color.Lerp(UIKit.Lime, UIKit.Sun, fill);
                flash.color = Color.clear;
            }
            else
            {
                bool up = n.alarm == NightState.Searching;
                bool inside = NetPlayer.Local != null
                    && w.info.house.Contains(new Vector2(w.root.InverseTransformPoint(NetPlayer.Local.transform.position).x,
                        w.root.InverseTransformPoint(NetPlayer.Local.transform.position).z));
                if (n.lure == 2)
                {
                    title.text = "SOMEONE'S OUTSIDE";
                    sub.text = "They're on the front path looking round: the front door's open, slip in now (or round the back)";
                }
                else if (n.lure == 1)
                {
                    title.text = "SOMEONE'S COMING TO THE DOOR";
                    sub.text = "Hide out of sight of the front door: they'll step outside to look round";
                }
                else if (up)
                {
                    title.text = "SOMEONE HEARD THAT!";
                    sub.text = "They're coming to look: crouch [Ctrl] out of sight until they give up";
                }
                else if (inside)
                {
                    title.text = "NOISE";
                    sub.text = "Crouch [Ctrl] to sneak · running and throwing things are loud · don't let them see you";
                }
                else
                {
                    title.text = "THE VILLA";
                    sub.text = "Ring the bell to lure someone out · [Hold E] pick the garden door's lock · [Hold F] kick a door in (loud!)";
                }
                title.color = up || n.lure > 0 ? UIKit.Sun : Color.white;
                fill = n.noise / 100f;
                col = up ? UIKit.Sun : Color.Lerp(UIKit.Lime, UIKit.Coral, fill);
                flash.color = Color.clear;
            }
            bar.Set(fill, col);
            string g = alarm ? "bang" : lake ? "night" : n.noise > 1f || n.lure > 0 ? "speaker" : "mask";
            if (g != iconName)
            {
                iconName = g;
                iconGlyph.sprite = IconPainter.Glyph(g);
                icon.Find("GlyphShadow").GetComponent<Image>().sprite = iconGlyph.sprite;
            }
            iconDisc.color = Color.Lerp(iconDisc.color, alarm ? new Color(1f, 0.45f, 0.45f) : Color.white, 0.2f);
            icon.localScale =
                Vector3.one
                    * (1 + (alarm ? 0.09f * Mathf.Abs(Mathf.Sin(Time.time * 9f)) : 0.12f * fill * Mathf.Abs(Mathf.Sin(Time.time * 14f))));
            // the whole crew's: pockets, nets, buckets and the shelf on the van
            int got = 0;
            foreach (var f in w.fish.Values) if (World.IsLoot(f)) got++;
            loot.Set("Loot: " + got);
            Sfx.Loop(6, alarm, 0.12f + 0.3f * (1f - Mathf.Clamp01(n.policeT / alarmMax)), 1f);
        }

        // ================================================================== frame
        void Update()
        {
            if (w == null || w.root == null) return;
            float dt = Time.deltaTime;
            t += dt;
            var n = w.night;
            if (lake)
            {
                int mine = n.BoatOf(NetBoot.LocalId);
                if (Time.time - unboardT < 1.2f) mine = -1; // just hopped out: the server hasn't caught up yet
                if (mine != myBoat)
                {
                    if (mine >= 0)
                    {
                        myBoat = mine;
                        bpos = n.boatPos[mine];
                        heading = n.boatYaw[mine];
                        spd = 0;
                        fs = Fs.None;
                        PlayerController.InBoat = true;
                        HUD.Toast("Jet boat! [W/S] throttle  [A/D] steer  [Shift] boost  ·  stop near bubbling water and [Hold LMB] to cast",
                            ToastKind.Info);
                        Sfx.Play(SfxId.Splash, 0.5f);
                    }
                    else
                    {
                        StopFishing(true);
                        myBoat = -1;
                        PlayerController.InBoat = false;
                    }
                }
                if (myBoat >= 0) Drive(dt);
                for (int i = 0; i < NB; i++) PlaceBoat(i, dt);
                UpdateLines(dt);
                UpdateRanger(dt);
                UpdateSpots(dt);
                Sfx.Loop(5, myBoat >= 0, 0.18f + 0.32f * Mathf.Clamp01(Mathf.Abs(spd) / 14f), 0.55f + Mathf.Abs(spd) / 13f);
            }
            else UpdateDoors(dt);
            UpdateHud();
        }

        void PlaceBoat(int i, float dt)
        {
            var n = w.night;
            ulong d = n.boatDriver[i];
            Vector3 target;
            float yaw;
            float speed = 0;
            if (i == myBoat)
            {
                target = bpos;
                yaw = heading;
                speed = Mathf.Abs(spd);
                visPos[i] = target;
                visYaw[i] = yaw;
            }
            else if (d != World.NoOne && NetPlayer.Get(d) is NetPlayer dp && dp != null)
            {
                yaw = dp.holdYaw;
                target = dp.transform.position - Quaternion.Euler(0, yaw, 0) * Seat;
                target.y = n.boatPos[i].y;
                speed = (target - visPos[i]).magnitude / Mathf.Max(dt, 0.001f);
                visPos[i] = Vector3.Lerp(visPos[i], target, 1 - Mathf.Exp(-14 * dt));
                visYaw[i] = Mathf.LerpAngle(visYaw[i], yaw, 1 - Mathf.Exp(-12 * dt));
            }
            else
            {
                target = n.boatPos[i];
                yaw = n.boatYaw[i];
                if ((visPos[i] - target).sqrMagnitude > 25f) { visPos[i] = target; visYaw[i] = yaw; } // first state / late join: snap
                visPos[i] = Vector3.Lerp(visPos[i], target, 1 - Mathf.Exp(-6 * dt));
                visYaw[i] = Mathf.LerpAngle(visYaw[i], yaw, 1 - Mathf.Exp(-6 * dt));
            }
            visSpd[i] = Mathf.Lerp(visSpd[i], Mathf.Min(speed, 16f), 1 - Mathf.Exp(-4 * dt));
            float bob = Mathf.Sin(t * 1.7f + i * 2f) * 0.03f;
            boats[i].position = visPos[i] + Vector3.up * bob;
            boats[i].rotation = Quaternion.Euler(-Mathf.Clamp01(visSpd[i] / 10f) * 5f + Mathf.Sin(t * 1.3f + i) * 1.2f, visYaw[i],
                Mathf.Sin(t * 1.1f + i) * 1.5f);
            if (boatCols[i]) boatCols[i].enabled = d == World.NoOne;
            // wake spray behind a moving boat
            if (visSpd[i] > 3f)
            {
                sprayT -= dt;
                if (sprayT <= 0)
                {
                    sprayT = 0.06f;
                    Fx.Splash(boats[i].TransformPoint(new Vector3(0, 0.05f, -1.45f)), Vector3.up + boats[i].forward * -0.6f, 2);
                }
            }
        }

        void UpdateRanger(float dt)
        {
            if (ranger == null) return;
            var n = w.night;
            if ((ranger.position - n.patrolPos).sqrMagnitude > 400f) ranger.position = n.patrolPos;
            ranger.position = Vector3.Lerp(ranger.position, n.patrolPos + Vector3.up * Mathf.Sin(t * 1.4f) * 0.04f, 1 - Mathf.Exp(-8 * dt));
            ranger.rotation = Quaternion.Slerp(ranger.rotation, Quaternion.Euler(0, n.patrolYaw, Mathf.Sin(t) * 1.5f),
                1 - Mathf.Exp(-6 * dt));
            var want = Quaternion.Euler(7f, n.lightYaw, 0);
            beamPivot.rotation = Quaternion.Slerp(beamPivot.rotation, want, 1 - Mathf.Exp(-10 * dt));
            bool chase = n.patrolState == 2 || n.alarm == NightState.Alarm;
            bool redOn = chase && Mathf.Repeat(Time.time * 3f, 1f) < 0.5f, blueOn = chase && !redOn;
            sirenRed.enabled = !chase || redOn;
            sirenBlue.enabled = !chase || blueOn;
            if (!chase) { sirenRed.enabled = false; sirenBlue.enabled = false; }
            beam.color = n.patrolState == 2 ? new Color(1f, 0.85f, 0.8f) : new Color(1f, 0.96f, 0.85f);
        }

        void UpdateSpots(float dt)
        {
            var n = w.night;
            while (rings.Count < n.spots.Count) rings.Add(MakeRing(rings.Count));
            jumpT -= dt;
            for (int i = 0; i < n.spots.Count; i++)
            {
                var root = rings[i];
                bool on = n.spotLeft[i] > 0;
                if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
                if (!on) continue;
                root.position = n.spots[i] + Vector3.up * 0.02f;
                for (int k = 0; k < 3; k++)
                {
                    float ph = Mathf.Repeat(t * 0.45f + k / 3f + i * 0.37f, 1f);
                    var c = root.GetChild(k);
                    c.localScale = new Vector3(0.3f + ph * 1.8f, 0.3f, 0.3f + ph * 1.8f);
                    var r = c.GetComponent<Renderer>();
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", new Color(1, 1, 1, (1f - ph) * 0.9f));
                    r.SetPropertyBlock(mpb);
                }
            }
            if (jumpT <= 0 && n.spots.Count > 0)
            {
                jumpT = 1.2f + Random.value * 1.6f;
                int i = Random.Range(0, n.spots.Count);
                if (n.spotLeft[i] > 0)
                {
                    var p = n.spots[i] + new Vector3(Random.Range(-0.6f, 0.6f), 0.05f, Random.Range(-0.6f, 0.6f));
                    Fx.Splash(p, Vector3.up, 5);
                    Sfx.At(SfxId.Splash, p, 0.35f, 1.3f);
                }
            }
        }

        // ================================================================== driving
        void Drive(float dt)
        {
            var info = w.info;
            var root = w.root;
            var mv = fs == Fs.None || fs == Fs.Charge ? In.Move : Vector2.zero; // (with a line out the boat lies still)
            if (fs > Fs.Charge) spd = Mathf.MoveTowards(spd, 0, 6f * dt);
            bool boost = In.G(Key.LeftShift) && mv.y > 0.1f;
            float target = mv.y > 0 ? mv.y * (boost ? 15f : 10f) : mv.y * 4f;
            float acc = Mathf.Abs(target) > Mathf.Abs(spd) ? (boost ? 7f : 5f) : 3.5f;
            spd = Mathf.MoveTowards(spd, target, acc * dt);
            float turn = Mathf.Abs(spd) < 0.3f ? mv.x * 28f
                : mv.x * Mathf.Lerp(30f, 78f, Mathf.Clamp01(Mathf.Abs(spd) / 5f)) * (spd < 0 ? -1f : 1f);
            float dh = turn * dt;
            heading += dh;
            var fwd = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            var np = bpos + fwd * spd * dt;
            // the shore and the islands: bump and lose speed
            if (w.OnLake(ref np, 0.965f, 1.1f, out _))
            {
                if (Mathf.Abs(spd) > 3f) { Sfx.Play(SfxId.Thud, 0.6f); CamShake.Add(0.3f); }
                spd *= 0.3f;
            }
            // the dock is solid
            var dk = info.dock;
            var dc = root.TransformPoint(dk.center);
            float hx = dk.extents.x + 0.75f, hz = dk.extents.z + 0.9f;
            var rel = np - dc;
            if (Mathf.Abs(rel.x) < hx && Mathf.Abs(rel.z) < hz)
            {
                float px = hx - Mathf.Abs(rel.x), pz = hz - Mathf.Abs(rel.z);
                if (px < pz) np.x = dc.x + Mathf.Sign(rel.x) * hx; else np.z = dc.z + Mathf.Sign(rel.z) * hz;
                if (Mathf.Abs(spd) > 3f) { Sfx.Play(SfxId.Thud, 0.6f); CamShake.Add(0.25f); }
                spd *= 0.3f;
            }
            np.y = root.position.y + info.lakeY;
            bpos = np;
            PlayerController.BoatTurn += dh;
            PlayerController.BoatSeat = bpos + Quaternion.Euler(0, heading, 0) * Seat
                + Vector3.up * Mathf.Sin(t * 1.7f + myBoat * 2f) * 0.03f;
            PlayerController.BoatSpeed = Mathf.Abs(spd);
            if (NetPlayer.Local != null) NetPlayer.Local.holdYaw = heading;
            if (boost && Random.value < dt * 3f) CamShake.Add(0.05f);
        }

        /// <summary>Called by PlayerTools while driving: the prompts, hauling the net, hopping out.</summary>
        public void DriveInput(float dt, out string prompt, out string prompt2)
        {
            prompt2 = "[W/S] throttle  [A/D] steer  [Shift] boost";
            if (Fishing(dt, out prompt, ref prompt2)) return; // a line is out: nothing else to do right now
            bool nearDock = NearDock(out var hop);
            if (nearDock)
            {
                if (prompt.Length == 0) prompt = "[F] Hop out onto the dock";
                else prompt2 = "[F] Hop out onto the dock · " + prompt2;
                if (In.GDown(Key.F)) HopOut(hop);
            }
            else
            {
                var dd = w.root.TransformPoint(w.info.dock.center) - bpos;
                dd.y = 0;
                prompt2 += " · dock " + Mathf.RoundToInt(dd.magnitude) + " m (the red and white beacon)";
            }
        }

        bool NearDock(out Vector3 hop)
        {
            var dk = w.info.dock;
            var dc = w.root.TransformPoint(dk.center);
            var rel = bpos - dc;
            float cx = Mathf.Clamp(rel.x, -dk.extents.x + 0.3f, dk.extents.x - 0.3f),
                cz = Mathf.Clamp(rel.z, -dk.extents.z + 0.6f, dk.extents.z - 0.6f);
            hop = dc + new Vector3(cx, dk.extents.y + 0.02f, cz);
            var gap = new Vector2(rel.x - cx, rel.z - cz);
            return gap.magnitude < 2.6f && Mathf.Abs(spd) < 3f;
        }

        void HopOut(Vector3 hop)
        {
            int i = myBoat;
            if (i < 0) return;
            StopFishing(true);
            var pos = bpos;
            float yaw = heading;
            NetGame.I.Cmd(new W().B(TF.Cmd.Unboard).V(pos).F(yaw).ToArray());
            unboardT = Time.time;
            myBoat = -1;
            spd = 0;
            PlayerController.InBoat = false;
            if (PlayerController.I != null) PlayerController.I.Teleport(hop, heading, 0);
            Sfx.Play(SfxId.Step, 0.5f);
        }

        // ---------------------------------------------------------------- test hooks
        public void TestPlaceBoat(Vector3 pos, float yaw)
        {
            bpos = pos;
            heading = yaw;
            spd = 0;
        }

        public float TestSpeed => spd;
        public void TestHopOut() { NearDock(out var hop); HopOut(hop); }
    }
}
