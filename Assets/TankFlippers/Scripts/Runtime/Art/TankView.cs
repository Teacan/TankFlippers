using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    public class TankSpec
    {
        public Vector3 size = new Vector3(1.0f, 0.5f, 0.45f); // inner glass box (w, h, d)
        public int frame;       // 0 black, 1 wood, 2 chrome, 3 gold ornate, 4 industrial, 5 neon scifi, 6 white modern
        public int stand = 1;   // 0 none, 1 wood cabinet, 2 metal stand, 3 ornate, 4 concrete plinth
        public float standHeight = 0.75f;
        public Water water = Water.Fresh;
        public int substrate;   // 0 gravel mix, 1 sand, 2 black, 3 neon, 4 white sand, 5 dark mud
        public int background;  // 0 none, 1 blue gradient, 2 rock wall, 3 black, 4 jungle, 5 space
        public int seed = 1;
        public bool glassBottomVisible;
    }

    /// <summary>Visual + physical representation of an aquarium. Built locally and identically on every peer.</summary>
    public class TankView : MonoBehaviour
    {
        public TankSpec spec;
        public int index;
        public Transform waterTf, fishRoot, decorRoot;
        public MeshRenderer waterRenderer;
        public Material waterMat;
        public DirtSurface[] panes = new DirtSurface[4]; // 0 front, 1 back, 2 left, 3 right
        public DirtSurface gravel;
        public Transform[] slots = new Transform[6];      // by EquipType
        public BoxCollider waterVolume;                   // trigger covering the inside (layer Water)
        public BoxCollider substrateCol;
        public float baseY;      // local y of substrate top
        public float glassBottom;// local y of glass bottom
        public float level = 1f; // 0..1
        public float murk;
        public Water waterType;
        public ParticleSystem bubbles;
        /// <summary>Bubbles per second from working air gear (air pump / filter); set by World every half second.</summary>
        public float airRate = 3f;
        ParticleSystem.Particle[] bubbleBuf;
        float shownLevel = -1;

        public Vector3 Inner => spec.size;
        public float WaterTopLocal => glassBottom + spec.size.y * 0.92f * Mathf.Clamp01(shownLevel < 0 ? level : shownLevel);
        public float WaterTopWorld => transform.TransformPoint(new Vector3(0, WaterTopLocal, 0)).y;

        public Bounds SwimBoundsLocal
        {
            get
            {
                float top = Mathf.Max(baseY + 0.03f, WaterTopLocal - 0.03f);
                Vector3 c = new Vector3(0, (baseY + 0.02f + top) * 0.5f, 0);
                Vector3 s = new Vector3(spec.size.x - 0.12f, Mathf.Max(0.01f, top - baseY - 0.02f), spec.size.z - 0.1f);
                return new Bounds(c, s);
            }
        }

        static Color32 C(string h) => Mats.C32(h);

        public static TankView Build(Transform parent, TankSpec spec, Vector3 pos, float yaw, int index)
        {
            var go = new GameObject("Tank_" + index);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var tv = go.AddComponent<TankView>();
            tv.spec = spec; tv.index = index; tv.waterType = spec.water;
            tv.BuildAll();
            return tv;
        }

        void BuildAll()
        {
            var s = spec.size;
            float sh = spec.stand == 0 ? 0 : spec.standHeight;
            float rim = spec.frame == 4 ? 0.045f : spec.frame == 3 ? 0.05f : 0.028f;
            glassBottom = sh + rim;
            var rng = new System.Random(spec.seed);

            // ------------------------------------------------ stand
            if (spec.stand != 0)
            {
                var mb = new MB();
                BuildStand(mb, s, sh, rng);
                var st = Mats.MakeObj("Stand", mb.ToMesh("stand"), Mats.Vertex, transform);
                var bc = st.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, sh * 0.5f, 0); bc.size = new Vector3(s.x + 0.1f, sh, s.z + 0.12f);
            }

            // ------------------------------------------------ frame (bottom + top rims, corner posts)
            {
                var mb = new MB();
                Color32 fc = FrameColor(0), fc2 = FrameColor(1);
                float t = 0.02f;
                // bottom rim
                mb.RoundBox(new Vector3(0, sh + rim * 0.5f, 0), new Vector3(s.x + t * 2, rim, s.z + t * 2), 0.006f, fc, 1);
                // top rim
                mb.RoundBox(new Vector3(0, glassBottom + s.y + rim * 0.35f, s.z * 0.5f + t * 0.5f), new Vector3(s.x + t * 2, rim * 0.7f, t), 0.004f, fc, 1);
                mb.RoundBox(new Vector3(0, glassBottom + s.y + rim * 0.35f, -s.z * 0.5f - t * 0.5f), new Vector3(s.x + t * 2, rim * 0.7f, t), 0.004f, fc, 1);
                mb.RoundBox(new Vector3(s.x * 0.5f + t * 0.5f, glassBottom + s.y + rim * 0.35f, 0), new Vector3(t, rim * 0.7f, s.z), 0.004f, fc, 1);
                mb.RoundBox(new Vector3(-s.x * 0.5f - t * 0.5f, glassBottom + s.y + rim * 0.35f, 0), new Vector3(t, rim * 0.7f, s.z), 0.004f, fc, 1);
                // corner posts
                if (spec.frame != 6)
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i % 2 == 0 ? -1 : 1) * (s.x * 0.5f + t * 0.3f), z = (i < 2 ? -1 : 1) * (s.z * 0.5f + t * 0.3f);
                        mb.Box(new Vector3(x, glassBottom + s.y * 0.5f, z), new Vector3(t * 0.8f, s.y, t * 0.8f), spec.frame == 0 ? C("1d1f22") : fc);
                    }
                if (spec.frame == 3)
                {
                    // ornate gold: scroll knobs on corners and a crest
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i % 2 == 0 ? -1 : 1) * (s.x * 0.5f + t), z = (i < 2 ? -1 : 1) * (s.z * 0.5f + t);
                        mb.Sphere(new Vector3(x, glassBottom + s.y + rim * 0.9f, z), 0.025f, fc2, 6, 8);
                        mb.Sphere(new Vector3(x, sh + rim * 0.5f, z), 0.03f, fc2, 6, 8);
                    }
                    mb.Sphere(new Vector3(0, sh + rim * 0.5f, s.z * 0.5f + t * 1.2f), new Vector3(0.08f, 0.03f, 0.012f), 6, 10, fc2);
                }
                if (spec.frame == 4)
                {
                    // industrial: bolts along the bottom rim
                    int nb = Mathf.Max(3, Mathf.RoundToInt(s.x / 0.15f));
                    for (int i = 0; i <= nb; i++)
                    {
                        float x = -s.x * 0.5f + s.x * i / nb;
                        mb.Push(new Vector3(x, sh + rim * 0.5f, s.z * 0.5f + t + 0.002f), Quaternion.Euler(90, 0, 0));
                        mb.Cylinder(Vector3.zero, 0.006f, 0.009f, 0.009f, 6, C("b0b4b8"));
                        mb.Pop();
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i % 2 == 0 ? -1 : 1) * (s.x * 0.5f + t * 0.3f), z = (i < 2 ? -1 : 1) * (s.z * 0.5f + t * 0.3f);
                        mb.Box(new Vector3(x, glassBottom + s.y * 0.5f, z), new Vector3(0.05f, s.y + 0.02f, 0.05f), fc);
                    }
                }
                if (spec.frame == 5)
                {
                    // neon trim
                    mb.Box(new Vector3(0, sh + rim + 0.002f, s.z * 0.5f + t * 1.05f), new Vector3(s.x + t * 2, 0.006f, 0.004f), Mats.Glow(C("40e0ff")));
                    mb.Box(new Vector3(0, glassBottom + s.y + rim * 0.72f, s.z * 0.5f + t * 1.05f), new Vector3(s.x + t * 2, 0.006f, 0.004f), Mats.Glow(C("ff40d0")));
                }
                var fr = Mats.MakeObj("Frame", mb.ToMesh("frame"), Mats.Toon(Color.white, null, false, 0.3f, spec.frame == 2 || spec.frame == 3 ? 0.4f : 0.08f, "frame"), transform);
                var bc = fr.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, sh + rim * 0.5f, 0); bc.size = new Vector3(s.x + 0.04f, rim, s.z + 0.04f);
                // top rim colliders (so you can't walk through) are covered by glass colliders
            }

            // ------------------------------------------------ substrate
            {
                var mb = new MB();
                float baseH = Mathf.Clamp(s.y * 0.12f, 0.035f, 0.12f);
                int nx = Mathf.Clamp(Mathf.RoundToInt(s.x / 0.03f), 12, 80), nz = Mathf.Clamp(Mathf.RoundToInt(s.z / 0.03f), 8, 60);
                int seed = spec.seed;
                System.Func<float, float, float> hf = (x, z) =>
                {
                    float back = Mathf.InverseLerp(s.z * 0.5f, -s.z * 0.5f, z); // slope up toward the back
                    float n = Tex.Fbm(x * 4f + 3, z * 4f, seed, 3);
                    return baseH * (0.75f + back * 0.6f) + (n - 0.5f) * baseH * 0.35f;
                };
                mb.Grid(new Vector3(0, glassBottom, 0), new Vector2(s.x - 0.004f, s.z - 0.004f), nx, nz, new Color32(255, 255, 255, 255), hf);
                // front skirt so the gravel layer is visible through the front glass
                Color32 dark = new Color32(200, 200, 200, 255);
                for (int side = 0; side < 4; side++)
                {
                    int n = side < 2 ? nx : nz;
                    var top = new List<Vector3>(); var bot = new List<Vector3>(); var c0 = new List<Color32>(); var c1 = new List<Color32>();
                    for (int i = 0; i <= n; i++)
                    {
                        float f = (float)i / n;
                        float x, z;
                        if (side == 0) { x = (f - 0.5f) * (s.x - 0.004f); z = (s.z - 0.004f) * 0.5f; }
                        else if (side == 1) { x = (0.5f - f) * (s.x - 0.004f); z = -(s.z - 0.004f) * 0.5f; }
                        else if (side == 2) { x = -(s.x - 0.004f) * 0.5f; z = (f - 0.5f) * (s.z - 0.004f); }
                        else { x = (s.x - 0.004f) * 0.5f; z = (0.5f - f) * (s.z - 0.004f); }
                        top.Add(new Vector3(x, glassBottom + hf(x, z), z)); bot.Add(new Vector3(x, glassBottom, z));
                        c0.Add(dark); c1.Add(dark);
                    }
                    mb.Strip(bot, top, c0, c1);
                }
                Color ga, gb, gc;
                switch (spec.substrate)
                {
                    case 1: ga = Mats.Hex("e8d4a0"); gb = Mats.Hex("d0b880"); gc = Mats.Hex("f4e6c0"); break;
                    case 2: ga = Mats.Hex("2a2a2e"); gb = Mats.Hex("18181a"); gc = Mats.Hex("44444a"); break;
                    case 3: ga = Mats.Hex("ff4fa0"); gb = Mats.Hex("40d0ff"); gc = Mats.Hex("b0ff40"); break;
                    case 4: ga = Mats.Hex("f4f4f0"); gb = Mats.Hex("dcdcd4"); gc = Mats.Hex("ffffff"); break;
                    case 5: ga = Mats.Hex("4a3a2a"); gb = Mats.Hex("3a2a1a"); gc = Mats.Hex("6a5a40"); break;
                    default: ga = Mats.Hex("b89a70"); gb = Mats.Hex("8a7458"); gc = Mats.Hex("d8c8a8"); break;
                }
                var tex = Tex.Gravel(ga, gb, gc, spec.substrate * 7 + 1);
                var mat = Mats.Toon(Color.white, tex, true, 0.15f, 0.04f, "gravel" + spec.substrate);
                mat.SetTextureScale(Mats._BaseMap, new Vector2(s.x * 3f, s.z * 3f));
                var g = Mats.MakeObj("Substrate", mb.ToMesh("substrate"), mat, transform, false);
                g.GetComponent<MeshRenderer>().receiveShadows = true;
                baseY = glassBottom + baseH * 0.9f;
                substrateCol = g.AddComponent<BoxCollider>();
                substrateCol.center = new Vector3(0, glassBottom + baseH * 0.5f, 0);
                substrateCol.size = new Vector3(s.x - 0.01f, baseH, s.z - 0.01f);
                gravel = g.AddComponent<DirtSurface>();
                gravel.label = "Gravel";
                gravel.owner = this;
                gravel.Setup(g.GetComponent<MeshRenderer>(), new Vector3(-s.x * 0.5f, glassBottom - 0.01f, -s.z * 0.5f), new Vector3(s.x, baseH * 2f + 0.02f, s.z),
                    Mathf.Clamp(Mathf.RoundToInt(s.x * 70), 16, 128), 1, Mathf.Clamp(Mathf.RoundToInt(s.z * 70), 12, 96));
                g.layer = Layers.Prop;
            }

            // ------------------------------------------------ background
            if (spec.background != 0)
            {
                var mb = new MB();
                Texture2D bgTex;
                switch (spec.background)
                {
                    case 2: bgTex = Tex.Noisy(Mats.Hex("5a6a7a"), Mats.Hex("2a3440"), 4f, 3, "bgrock"); break;
                    case 3: bgTex = null; break;
                    case 4: bgTex = Tex.Noisy(Mats.Hex("2a6a3a"), Mats.Hex("0e2a18"), 6f, 5, "bgjungle"); break;
                    case 5: bgTex = Tex.Noisy(Mats.Hex("1a1040"), Mats.Hex("05030f"), 8f, 9, "bgspace"); break;
                    default: bgTex = null; break;
                }
                Color32 top = spec.background == 1 ? C("1a5a9a") : spec.background == 3 ? C("08080a") : new Color32(255, 255, 255, 255);
                Color32 bot = spec.background == 1 ? C("0a2040") : spec.background == 3 ? C("08080a") : new Color32(200, 200, 200, 255);
                int a = mb.Vert(new Vector3(-s.x * 0.5f, glassBottom, -s.z * 0.5f - 0.012f), Vector3.forward, new Vector2(0, 0), bot);
                int b = mb.Vert(new Vector3(s.x * 0.5f, glassBottom, -s.z * 0.5f - 0.012f), Vector3.forward, new Vector2(s.x, 0), bot);
                int c = mb.Vert(new Vector3(s.x * 0.5f, glassBottom + s.y, -s.z * 0.5f - 0.012f), Vector3.forward, new Vector2(s.x, s.y), top);
                int d = mb.Vert(new Vector3(-s.x * 0.5f, glassBottom + s.y, -s.z * 0.5f - 0.012f), Vector3.forward, new Vector2(0, s.y), top);
                mb.Quad(a, b, c, d);
                var mat = Mats.Toon(Color.white, bgTex, true, 0f, 0f, "bg" + spec.background);
                Mats.MakeObj("Background", mb.ToMesh("bg"), mat, transform, false);
            }

            // ------------------------------------------------ water
            {
                var mb = new MB();
                Color32 surf = new Color32(255, 255, 255, 255), body = new Color32(255, 255, 255, 0);
                float w = s.x - 0.006f, d = s.z - 0.006f;
                // unit-height box (scaled in y by level), top verts flagged with alpha 1
                Vector3[] p =
                {
                    new Vector3(-w/2,0,-d/2), new Vector3(w/2,0,-d/2), new Vector3(w/2,0,d/2), new Vector3(-w/2,0,d/2),
                    new Vector3(-w/2,1,-d/2), new Vector3(w/2,1,-d/2), new Vector3(w/2,1,d/2), new Vector3(-w/2,1,d/2)
                };
                // top (subdivided for waves)
                int n = 16;
                int st = mb.VertCount;
                for (int j = 0; j <= n; j++)
                    for (int i = 0; i <= n; i++)
                        mb.Vert(new Vector3(-w / 2 + w * i / n, 1, -d / 2 + d * j / n), Vector3.up, new Vector2((float)i / n, (float)j / n), surf);
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        int q = st + j * (n + 1) + i;
                        mb.Quad(q, q + n + 1, q + n + 2, q + 1);
                    }
                // sides: front(+z) back(-z) left right, uv.y = 1 at top
                SideQuad(mb, p[3], p[2], p[6], p[7], Vector3.forward, body, surf);
                SideQuad(mb, p[1], p[0], p[4], p[5], Vector3.back, body, surf);
                SideQuad(mb, p[0], p[3], p[7], p[4], Vector3.left, body, surf);
                SideQuad(mb, p[2], p[1], p[5], p[6], Vector3.right, body, surf);
                var wgo = new GameObject("Water");
                wgo.transform.SetParent(transform, false);
                waterTf = wgo.transform;
                var wobj = Mats.MakeObj("WaterMesh", mb.ToMesh("water"), waterMat = Mats.Water(), waterTf, false);
                waterRenderer = wobj.GetComponent<MeshRenderer>();
                waterRenderer.receiveShadows = false;
                waterMat.renderQueue = 3000;
                wgo.layer = Layers.Water;

                var vol = new GameObject("WaterVolume");
                vol.transform.SetParent(transform, false);
                vol.layer = Layers.Water;
                waterVolume = vol.AddComponent<BoxCollider>();
                waterVolume.isTrigger = true;
                waterVolume.center = new Vector3(0, glassBottom + s.y * 0.5f, 0);
                waterVolume.size = new Vector3(s.x - 0.01f, s.y, s.z - 0.01f);
            }

            // ------------------------------------------------ glass panes
            {
                float t = 0.012f;
                var glassMat = Mats.Glass();
                glassMat.renderQueue = 3000;
                for (int i = 0; i < 4; i++)
                {
                    var pg = new GameObject(i == 0 ? "GlassFront" : i == 1 ? "GlassBack" : i == 2 ? "GlassLeft" : "GlassRight");
                    pg.transform.SetParent(transform, false);
                    pg.layer = Layers.Glass;
                    float pw = i < 2 ? s.x : s.z, ph = s.y;
                    Vector3 center = new Vector3(0, glassBottom + s.y * 0.5f, 0);
                    Quaternion rot;
                    switch (i)
                    {
                        case 0: center.z = s.z * 0.5f + t * 0.5f; rot = Quaternion.LookRotation(Vector3.forward); break;
                        case 1: center.z = -s.z * 0.5f - t * 0.5f; rot = Quaternion.LookRotation(Vector3.back); break;
                        case 2: center.x = -s.x * 0.5f - t * 0.5f; rot = Quaternion.LookRotation(Vector3.left); break;
                        default: center.x = s.x * 0.5f + t * 0.5f; rot = Quaternion.LookRotation(Vector3.right); break;
                    }
                    pg.transform.localPosition = center;
                    pg.transform.localRotation = rot;
                    // quad in local XY; normal +Z = outward
                    var mb = new MB();
                    int a = mb.Vert(new Vector3(-pw / 2, -ph / 2, 0), Vector3.forward, new Vector2(0, 0), new Color32(255, 255, 255, 255));
                    int b = mb.Vert(new Vector3(pw / 2, -ph / 2, 0), Vector3.forward, new Vector2(1, 0), new Color32(255, 255, 255, 255));
                    int c = mb.Vert(new Vector3(pw / 2, ph / 2, 0), Vector3.forward, new Vector2(1, 1), new Color32(255, 255, 255, 255));
                    int d = mb.Vert(new Vector3(-pw / 2, ph / 2, 0), Vector3.forward, new Vector2(0, 1), new Color32(255, 255, 255, 255));
                    mb.Quad(a, b, c, d);
                    var mf = pg.AddComponent<MeshFilter>(); mf.sharedMesh = mb.ToMesh("pane");
                    var mr = pg.AddComponent<MeshRenderer>(); mr.sharedMaterial = glassMat; mr.shadowCastingMode = ShadowCastingMode.Off;
                    var bc = pg.AddComponent<BoxCollider>(); bc.size = new Vector3(pw, ph, t);
                    var ds = pg.AddComponent<DirtSurface>();
                    ds.label = i == 0 ? "Front glass" : i == 1 ? "Back glass" : i == 2 ? "Left glass" : "Right glass";
                    ds.owner = this;
                    ds.Setup(mr, new Vector3(-pw / 2, -ph / 2, -t / 2), new Vector3(pw, ph, t), Mathf.Clamp(Mathf.RoundToInt(pw * 110), 24, 220), Mathf.Clamp(Mathf.RoundToInt(ph * 110), 16, 160), 2, true);
                    panes[i] = ds;
                }
            }

            // ------------------------------------------------ equipment slots
            for (int i = 0; i < slots.Length; i++)
            {
                var sl = new GameObject("Slot_" + (EquipType)i).transform;
                sl.SetParent(transform, false);
                slots[i] = sl;
            }
            float topY = glassBottom + s.y;
            slots[(int)EquipType.Filter].localPosition = new Vector3(-s.x * 0.5f + Mathf.Min(0.18f, s.x * 0.2f), topY - 0.12f, -s.z * 0.5f - 0.06f);
            slots[(int)EquipType.Heater].localPosition = new Vector3(s.x * 0.5f - 0.07f, baseY + 0.03f, -s.z * 0.5f + 0.035f);
            slots[(int)EquipType.Light].localPosition = new Vector3(0, topY + 0.02f, 0);
            slots[(int)EquipType.AirPump].localPosition = new Vector3(s.x * 0.5f - 0.1f, spec.stand == 0 ? 0 : spec.standHeight, -s.z * 0.5f - 0.08f);
            if (spec.stand != 0) slots[(int)EquipType.AirPump].localPosition = new Vector3(s.x * 0.5f + 0.16f, 0f, -s.z * 0.5f + 0.05f);
            slots[(int)EquipType.Skimmer].localPosition = new Vector3(-s.x * 0.5f + 0.08f, baseY + 0.02f, -s.z * 0.5f + 0.07f);
            slots[(int)EquipType.Light].localScale = new Vector3(s.x + 0.04f, 1, Mathf.Clamp(s.z / 0.45f, 0.8f, 2.5f));

            var fr2 = new GameObject("Fish"); fr2.transform.SetParent(transform, false); fishRoot = fr2.transform;
            var dr = new GameObject("Decor"); dr.transform.SetParent(transform, false); decorRoot = dr.transform;

            // bubbles inside the tank (driven by air pump state)
            bubbles = Fx.MakeBubbles(transform, new Vector3(s.x * 0.5f - 0.1f, baseY + 0.02f, -s.z * 0.5f + 0.06f), s.y * 0.9f);

            SetWater(level, murk, waterType);
        }

        static void SideQuad(MB mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color32 bottom, Color32 top)
        {
            int ia = mb.Vert(a, n, new Vector2(0, 0), bottom);
            int ib = mb.Vert(b, n, new Vector2(1, 0), bottom);
            int ic = mb.Vert(c, n, new Vector2(1, 1), top);
            int id = mb.Vert(d, n, new Vector2(0, 1), top);
            mb.Quad(ia, ib, ic, id);
        }

        Color32 FrameColor(int k)
        {
            switch (spec.frame)
            {
                case 1: return k == 0 ? C("7a4e2c") : C("a06a3c");
                case 2: return k == 0 ? C("c8ccd2") : C("eef0f4");
                case 3: return k == 0 ? C("d8a830") : C("ffd860");
                case 4: return k == 0 ? C("4a5058") : C("707880");
                case 5: return k == 0 ? C("1a1c28") : C("40e0ff");
                case 6: return k == 0 ? C("f4f4f4") : C("dcdcdc");
                default: return k == 0 ? C("1d1f22") : C("33363a");
            }
        }

        void BuildStand(MB mb, Vector3 s, float h, System.Random rng)
        {
            float w = s.x + 0.06f, d = s.z + 0.08f;
            switch (spec.stand)
            {
                case 2: // metal frame stand with shelf
                    {
                        Color32 m = C("2c2f34");
                        for (int i = 0; i < 4; i++)
                        {
                            float x = (i % 2 == 0 ? -1 : 1) * (w * 0.5f - 0.02f), z = (i < 2 ? -1 : 1) * (d * 0.5f - 0.02f);
                            mb.Box(new Vector3(x, h * 0.5f, z), new Vector3(0.035f, h, 0.035f), m);
                        }
                        mb.Box(new Vector3(0, h - 0.02f, 0), new Vector3(w, 0.04f, d), m);
                        mb.Box(new Vector3(0, 0.12f, 0), new Vector3(w - 0.02f, 0.02f, d - 0.02f), C("4a4e54"));
                        // stuff on the shelf
                        mb.RoundBox(new Vector3(-w * 0.25f, 0.18f, 0), new Vector3(0.12f, 0.1f, 0.1f), 0.01f, C("2a7ad0"), 1);
                        mb.Cylinder(new Vector3(w * 0.2f, 0.13f, 0), 0.14f, 0.04f, 0.04f, 10, C("e0e0e0"));
                        break;
                    }
                case 3: // ornate wood with gold
                    {
                        Color32 wd = C("4a2a1a"), gd = C("d8a830");
                        mb.RoundBox(new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), 0.02f, wd, 2);
                        mb.Box(new Vector3(0, h - 0.015f, 0), new Vector3(w + 0.04f, 0.03f, d + 0.04f), wd);
                        mb.Box(new Vector3(0, 0.04f, 0), new Vector3(w + 0.03f, 0.08f, d + 0.03f), wd);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            mb.Box(new Vector3(i * w * 0.25f, h * 0.5f, d * 0.5f + 0.002f), new Vector3(w * 0.42f, h * 0.65f, 0.006f), Mats.Shade(wd, 1.2f));
                            mb.Box(new Vector3(i * w * 0.25f, h * 0.5f, d * 0.5f + 0.006f), new Vector3(w * 0.36f, 0.01f, 0.004f), gd);
                            mb.Sphere(new Vector3(i * 0.03f, h * 0.5f, d * 0.5f + 0.012f), 0.012f, gd, 5, 6);
                        }
                        break;
                    }
                case 4: // concrete plinth
                    mb.RoundBox(new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), 0.03f, C("9a9a96"), 2);
                    mb.Box(new Vector3(0, h * 0.5f, d * 0.5f + 0.002f), new Vector3(w * 0.7f, 0.01f, 0.004f), C("f0c020"));
                    break;
                default: // wood cabinet
                    {
                        Color32 wd = (rng.Next(3)) switch { 0 => C("8a5a34"), 1 => C("3a2a20"), _ => C("e8e0d4") };
                        mb.RoundBox(new Vector3(0, h * 0.5f + 0.03f, 0), new Vector3(w, h - 0.06f, d), 0.01f, wd, 1);
                        mb.Box(new Vector3(0, h - 0.015f, 0), new Vector3(w + 0.02f, 0.03f, d + 0.02f), Mats.Shade(wd, 0.9f));
                        mb.Box(new Vector3(0, 0.03f, 0), new Vector3(w - 0.04f, 0.06f, d - 0.04f), Mats.Shade(wd, 0.6f));
                        int doors = w > 1.2f ? 3 : 2;
                        for (int i = 0; i < doors; i++)
                        {
                            float dw = (w - 0.04f) / doors;
                            float x = -w * 0.5f + 0.02f + dw * (i + 0.5f);
                            mb.Box(new Vector3(x, h * 0.5f + 0.03f, d * 0.5f + 0.004f), new Vector3(dw - 0.015f, h - 0.12f, 0.008f), Mats.Shade(wd, 1.08f));
                            mb.Box(new Vector3(x + (i % 2 == 0 ? dw * 0.35f : -dw * 0.35f), h * 0.6f, d * 0.5f + 0.012f), new Vector3(0.012f, 0.06f, 0.012f), C("c0c0c8"));
                        }
                        break;
                    }
            }
        }

        // ------------------------------------------------------------------ runtime state
        public void SetWater(float lvl, float murkiness, Water type)
        {
            level = Mathf.Clamp01(lvl); murk = Mathf.Clamp01(murkiness); waterType = type;
        }

        void Update()
        {
            if (waterTf == null) return;
            if (shownLevel < 0) shownLevel = level;
            shownLevel = Mathf.MoveTowards(shownLevel, level, Time.deltaTime * 0.5f);
            float h = spec.size.y * 0.92f * shownLevel;
            bool vis = h > 0.004f;
            if (waterRenderer.enabled != vis) waterRenderer.enabled = vis;
            waterTf.localPosition = new Vector3(0, glassBottom + 0.002f, 0);
            waterTf.localScale = new Vector3(1, Mathf.Max(0.001f, h), 1);
            waterMat.SetFloat(Mats._Murk, murk);
            if (waterType == Water.Salt)
            {
                waterMat.SetColor(Mats._ShallowColor, new Color(0.5f, 0.9f, 1f, 0.16f));
                waterMat.SetColor(Mats._DeepColor, new Color(0.05f, 0.45f, 0.75f, 0.55f));
            }
            else
            {
                waterMat.SetColor(Mats._ShallowColor, new Color(0.55f, 0.92f, 0.9f, 0.16f));
                waterMat.SetColor(Mats._DeepColor, new Color(0.1f, 0.5f, 0.55f, 0.55f));
            }
            UpdateBubbles();
        }

        /// <summary>Bubbles only rise while water covers the air stone, live just long enough to reach the
        /// surface and pop there: a drained tank has none, and a draining tank loses them from the top down.</summary>
        void UpdateBubbles()
        {
            if (bubbles == null) return;
            float depth = WaterTopLocal - bubbles.transform.localPosition.y;
            var em = bubbles.emission;
            em.rateOverTime = depth > 0.05f ? airRate * Mathf.Clamp01((depth - 0.05f) / 0.12f) : 0f;
            var main = bubbles.main;
            main.startLifetime = Mathf.Clamp(depth / 0.2f, 0.1f, 8f);
            int n = bubbles.particleCount;
            if (n == 0) return;
            if (bubbleBuf == null || bubbleBuf.Length < n) bubbleBuf = new ParticleSystem.Particle[Mathf.Max(64, n * 2)];
            n = bubbles.GetParticles(bubbleBuf, n);
            float topW = WaterTopWorld - 0.004f;
            bool changed = false;
            for (int i = 0; i < n; i++)
                if (bubbleBuf[i].position.y > topW && bubbleBuf[i].remainingLifetime > 0) { bubbleBuf[i].remainingLifetime = 0; changed = true; }
            if (changed) bubbles.SetParticles(bubbleBuf, n);
        }

        public Vector3 LocalToWorld(Vector3 p) => transform.TransformPoint(p);
        public Vector3 WorldToLocal(Vector3 p) => transform.InverseTransformPoint(p);

        public bool InsideWater(Vector3 world, float margin = 0f)
        {
            Vector3 l = WorldToLocal(world);
            var s = spec.size;
            return Mathf.Abs(l.x) < s.x * 0.5f - margin && Mathf.Abs(l.z) < s.z * 0.5f - margin && l.y > glassBottom && l.y < WaterTopLocal - margin;
        }

        public bool InsideTank(Vector3 world, float margin = 0f)
        {
            Vector3 l = WorldToLocal(world);
            var s = spec.size;
            return Mathf.Abs(l.x) < s.x * 0.5f - margin && Mathf.Abs(l.z) < s.z * 0.5f - margin && l.y > glassBottom && l.y < glassBottom + s.y + 0.1f;
        }

        public float AvgGlassAbsClean(int layer)
        {
            float t = 0; int n = 0;
            foreach (var p in panes) if (p != null) { t += p.LayerAbsClean01(layer); n++; }
            return n > 0 ? t / n : 1;
        }

        /// <summary>Cleaning progress of one glass layer, weighted by how dirty each pane started
        /// (a pane that never had dirt, like the back pane's outside, doesn't count as "already done").</summary>
        public float AvgGlassClean(int layer)
        {
            long init = 0, left = 0;
            foreach (var p in panes) if (p != null) { init += p.layerInit[layer]; left += System.Math.Min(p.layerSum[layer], p.layerInit[layer]); }
            return init <= 0 ? 1f : 1f - (float)left / init;
        }
    }
}
