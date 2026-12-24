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
        /// <summary>Footprint shape (TankShape: 0 classic box, bow front, round, hexagon, ...). Saved in the frame byte's high
        /// bits.</summary>
        public int shape;
        /// <summary>frame 7 = a sunken garden pond: stone edge instead of glass, opaque liner walls, no stand.</summary>
        public bool Pond => frame == 7;
        /// <summary>Theme-park tanks: the whole tank (glass, frame, gravel, rocks, decor, fish, water) is a normal one scaled up by
        /// this factor (2..15, 0 = normal size). `size` and everything else in tank space stays in the usual aquarium
        /// measures, so dirt, fish and job logic work unchanged; a full-size person is to it what a tiny diver is to a
        /// living-room tank. Saved in the stand byte's high bits.</summary>
        public int big;
        public float K => big > 1 ? big : 1f;
        /// <summary>A vivarium's ground (VivShape: 0 = no pool, 1 shore in front, 2 at the side, 3 a brook, 4 an island) and whether its
        /// pool is brackish. Only together with Water.Land. Saved in the last byte of the spec.</summary>
        public int viv;
        public bool brack;
        /// <summary>The inner glass box in real metres.</summary>
        public Vector3 WorldSize => size * K;
    }

    /// <summary>Visual + physical representation of an aquarium. Built locally and identically on every peer.</summary>
    public partial class TankView : MonoBehaviour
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
        public Collider substrateCol;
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
        /// <summary>A theme-park tank (TankSpec.big): metres per tank unit.</summary>
        public float K => spec.K;
        public bool Giant => spec.big > 1;
        /// <summary>World height of the top edge of the glass.</summary>
        public float RimWorld => transform.TransformPoint(new Vector3(0, glassBottom + spec.size.y, 0)).y;
        /// <summary>A name on the sign ("The Big Blue"), empty for ordinary tanks.</summary>
        public string title = "";

        /// <summary>Distance from a world point to the glass box (0 inside it). Reach checks use this instead of the distance
        /// to the tank's centre, which is 7 m away at the end of the 14 m Sea Life tank.</summary>
        public float DistTo(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            float dx = Mathf.Max(0, Mathf.Abs(p.x) - spec.size.x * 0.5f), dz = Mathf.Max(0, Mathf.Abs(p.z) - spec.size.z * 0.5f);
            float y0 = glassBottom, y1 = glassBottom + spec.size.y;
            float dy = p.y < y0 ? y0 - p.y : p.y > y1 ? p.y - y1 : 0;
            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz) * spec.K;
        }

        /// <summary>Extra reach for the long-handled brush and the gravel vac in deep tanks (venues): 0 up to 1.2 m deep.</summary>
        public float DeepReach => spec.Pond || Giant ? 0f : Mathf.Clamp((spec.size.z - 1.2f) * 0.8f, 0f, 2.4f);
        /// <summary>How far a sculpted backdrop reaches into the inner box from the back; fish keep clear of it.</summary>
        public float backInset;
        /// <summary>The sculpted wall of the backdrop (null with a poster or none). It hides the back glass from the inside, and
        /// collects its algae instead of it (`backDirt`).</summary>
        public GameObject rockWall;
        GameObject backRoot;
        BackWall backArt;
        public DirtSurface backDirt;
        public bool RockWall => rockWall != null;
        /// <summary>The sculpted back wall as it is drawn (null: glass or a poster).</summary>
        public MeshFilter WallFilter => rockWall != null ? rockWall.GetComponent<MeshFilter>() : null;
        /// <summary>The water's surface (tank space). A terrarium has none: there it is the height of its lid, where nets and food come
        /// in.</summary>
        public float WaterTopLocal => Land ? glassBottom + spec.size.y * 0.93f
            : glassBottom + spec.size.y * 0.92f * Mathf.Clamp01(shownLevel < 0 ? level : shownLevel);
        public float WaterTopWorld => transform.TransformPoint(new Vector3(0, WaterTopLocal, 0)).y;

        public Bounds SwimBoundsLocal
        {
            get
            {
                float top = Mathf.Max(baseY + 0.03f, WaterTopLocal - 0.03f);
                Vector3 c = new Vector3(0, (baseY + 0.02f + top) * 0.5f, 0);
                Vector3 s = new Vector3(spec.size.x - 0.12f, Mathf.Max(0.01f, top - baseY - 0.02f), spec.size.z - 0.1f - backInset);
                c.z = backInset * 0.5f;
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
            if (spec.big > 1) go.transform.localScale = Vector3.one * spec.K;
            var tv = go.AddComponent<TankView>();
            tv.spec = spec;
            tv.index = index;
            tv.waterType = spec.water;
            tv.BuildAll();
            return tv;
        }

        void BuildAll()
        {
            var s = spec.size;
            bool pond = spec.Pond;
            float sh = spec.stand == 0 || pond ? 0 : spec.standHeight;
            float rim = spec.frame == 4 ? 0.045f : spec.frame == 3 ? 0.05f : 0.028f;
            glassBottom = pond ? 0.03f : sh + rim;
            var rng = new System.Random(spec.seed);
            shaped = spec.shape > 0 && spec.shape < TankShape.Count && !pond;
            outline = shaped ? TankShape.Outline(spec.shape, s) : null;

            // ------------------------------------------------ stand
            if (spec.stand != 0 && shaped) BuildShapedStand(sh, rng);
            else if (spec.stand != 0 && !pond)
            {
                var mb = new MB();
                BuildStand(mb, s, sh, rng);
                var st = Mats.MakeObj("Stand", mb.ToMesh("stand"), Mats.Vertex, transform);
                var bc = st.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, sh * 0.5f, 0);
                bc.size = new Vector3(s.x + 0.1f, sh, s.z + 0.12f);
            }

            // ------------------------------------------------ frame (bottom + top rims, corner posts)
            if (pond) BuildPondEdge(s, rng);
            else if (shaped) BuildShapedFrame(sh, rim);
            else
            {
                var mb = new MB();
                Color32 fc = FrameColor(0), fc2 = FrameColor(1);
                float t = 0.02f;
                // bottom rim
                mb.RoundBox(new Vector3(0, sh + rim * 0.5f, 0), new Vector3(s.x + t * 2, rim, s.z + t * 2), 0.006f, fc, 1);
                // top rim
                mb.RoundBox(new Vector3(0, glassBottom + s.y + rim * 0.35f, s.z * 0.5f + t * 0.5f), new Vector3(s.x + t * 2, rim * 0.7f, t),
                    0.004f, fc, 1);
                mb.RoundBox(new Vector3(0, glassBottom + s.y + rim * 0.35f, -s.z * 0.5f - t * 0.5f),
                    new Vector3(s.x + t * 2, rim * 0.7f, t), 0.004f, fc, 1);
                mb.RoundBox(new Vector3(s.x * 0.5f + t * 0.5f, glassBottom + s.y + rim * 0.35f, 0), new Vector3(t, rim * 0.7f, s.z), 0.004f,
                    fc, 1);
                mb.RoundBox(new Vector3(-s.x * 0.5f - t * 0.5f, glassBottom + s.y + rim * 0.35f, 0), new Vector3(t, rim * 0.7f, s.z),
                    0.004f, fc, 1);
                // corner posts
                if (spec.frame != 6)
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i % 2 == 0 ? -1 : 1) * (s.x * 0.5f + t * 0.3f), z = (i < 2 ? -1 : 1) * (s.z * 0.5f + t * 0.3f);
                        mb.Box(new Vector3(x, glassBottom + s.y * 0.5f, z), new Vector3(t * 0.8f, s.y, t * 0.8f),
                            spec.frame == 0 ? C("1d1f22")
                                : fc);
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
                    mb.Box(new Vector3(0, sh + rim + 0.002f, s.z * 0.5f + t * 1.05f), new Vector3(s.x + t * 2, 0.006f, 0.004f),
                        Mats.Glow(C("40e0ff")));
                    mb.Box(new Vector3(0, glassBottom + s.y + rim * 0.72f, s.z * 0.5f + t * 1.05f),
                        new Vector3(s.x + t * 2, 0.006f, 0.004f), Mats.Glow(C("ff40d0")));
                }
                var fr = Mats.MakeObj("Frame", mb.ToMesh("frame"),
                    Mats.Toon(Color.white, null, false, 0.3f, spec.frame == 2 || spec.frame == 3 ? 0.4f : 0.08f, "frame"), transform);
                var bc = fr.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, sh + rim * 0.5f, 0);
                bc.size = new Vector3(s.x + 0.04f, rim, s.z + 0.04f);
                // top rim colliders (so you can't walk through) are covered by glass colliders
            }

            // ------------------------------------------------ substrate
            {
                float baseH = Mathf.Clamp(s.y * 0.12f, 0.035f, 0.12f);
                int seed = spec.seed;
                subHf = (x, z) =>
                {
                    float back = Mathf.InverseLerp(s.z * 0.5f, -s.z * 0.5f, z); // slope up toward the back
                    float n = Tex.Fbm(x * 4f + 3, z * 4f, seed, 3);
                    return baseH * (0.75f + back * 0.6f) + (n - 0.5f) * baseH * 0.35f;
                };
                float reach = baseH * 2f + 0.02f;
                if (Viv)
                {
                    subHf = VivGround();
                    baseH = vivFloor / 0.9f;
                    reach = vivLine + 0.14f;
                }
                substrateType = spec.substrate & 63;
                substrateH = baseH;
                var g = Mats.MakeObj("Substrate", SubstrateMesh(substrateType, out var growth, out float sway), BedMat(substrateType),
                    transform, false);
                substrateObj = g;
                g.GetComponent<MeshRenderer>().receiveShadows = true;
                baseY = glassBottom + baseH * 0.9f;
                if (Viv) VivCollider(g);
                else
                {
                    var bed = g.AddComponent<BoxCollider>();
                    bed.center = new Vector3(0, glassBottom + baseH * 0.5f, 0);
                    bed.size = new Vector3(s.x - 0.01f, baseH, s.z - 0.01f);
                    substrateCol = bed;
                }
                gravel = g.AddComponent<DirtSurface>();
                gravel.label = FloorArt.Get(substrateType).name;
                gravel.stones = true;
                gravel.Setup(g.GetComponent<MeshRenderer>(), new Vector3(-s.x * 0.5f, glassBottom - 0.01f, -s.z * 0.5f),
                    new Vector3(s.x, reach, s.z),
                    Mathf.Clamp(Mathf.RoundToInt(s.x * 70), 16, 128), 1, Mathf.Clamp(Mathf.RoundToInt(s.z * 70), 12, 96));
                g.layer = Layers.Prop;
                Growth(growth, sway);
                if (Viv) BuildPoolBed();
                if ((spec.substrate & 64) != 0) ApplyGravelOut(1f);
                if (shaped) BuildBulgeFloor(baseH);
            }

            // ------------------------------------------------ backdrop
            BuildBackdrop();

            // ------------------------------------------------ water
            {
                var mb = new MB();
                Color32 surf = new Color32(255, 255, 255, 255), body = new Color32(255, 255, 255, 0);
                float w = s.x - 0.006f, d = s.z - 0.006f;
                if (shaped) ShapedWater(mb, surf, body);
                else
                {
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
                        mb.Vert(new Vector3(-w / 2 + w * i / n, 1, -d / 2 + d * j / n), Vector3.up, new Vector2((float)i / n, (float)j / n),
                            surf);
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
                }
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
                float wv = Viv ? vivLine : s.y;
                waterVolume.center = new Vector3(0, glassBottom + wv * 0.5f, 0);
                waterVolume.size = new Vector3(s.x - 0.01f, wv, s.z - 0.01f);
            }

            // ------------------------------------------------ glass panes
            {
                float t = 0.012f;
                var glassMat = Mats.Glass();
                glassMat.renderQueue = 3000;
                // (dry glass: limescale and dust, no algae)
                if (spec.water == Water.Land)
                {
                    glassMat.SetColor("_AlgaeColor", Mats.Hex("d9d0b4"));
                    glassMat.SetColor("_AlgaeColor2", Mats.Hex("a08a62"));
                }
                if (!pond) glassFadeMat = glassMat;
                if (pond)
                {
                    // opaque pond liner: dark, a little mottled; the quad sits on the inner face (dirt layer 0 = algae)
                    var liner = Tex.Noisy(Mats.Hex("4c5648"), Mats.Hex("2c3430"), 5f, 13, "pondliner");
                    glassMat = Mats.Toon(Color.white, liner, false, 0.08f, 0.02f, "pondwall");
                }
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
                    float qz = pond ? -t / 2 + 0.0015f : 0;
                    var qn = pond ? Vector3.back : Vector3.forward;
                    int a = mb.Vert(new Vector3(-pw / 2, -ph / 2, qz), qn, new Vector2(0, 0), new Color32(255, 255, 255, 255));
                    float us = pond ? pw * 2f : 1f, vs = pond ? ph * 2f : 1f; // liner texture tiles, glass uses 0..1
                    int b = mb.Vert(new Vector3(pw / 2, -ph / 2, qz), qn, new Vector2(us, 0), new Color32(255, 255, 255, 255));
                    int c = mb.Vert(new Vector3(pw / 2, ph / 2, qz), qn, new Vector2(us, vs), new Color32(255, 255, 255, 255));
                    int d = mb.Vert(new Vector3(-pw / 2, ph / 2, qz), qn, new Vector2(0, vs), new Color32(255, 255, 255, 255));
                    if (pond) mb.Quad(a, d, c, b); else mb.Quad(a, b, c, d);
                    Mesh paneMesh;
                    List<Vector2> bent = null;
                    if (shaped) { paneMesh = ShapedPane(i, pg.transform, ph, out bent, out float len); pw = len; }
                    else paneMesh = mb.ToMesh("pane");
                    var mf = pg.AddComponent<MeshFilter>();
                    mf.sharedMesh = paneMesh;
                    var mr = pg.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = glassMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    if (shaped) { var mc = pg.AddComponent<MeshCollider>(); mc.sharedMesh = DoubleSided(paneMesh); }
                    else { var bc = pg.AddComponent<BoxCollider>(); bc.size = new Vector3(pw, ph, t); }
                    var ds = pg.AddComponent<DirtSurface>();
                    ds.label = pond ? (i == 0 ? "Pond wall (near)" : i == 1 ? "Pond wall (far)" : "Pond wall (side)")
                        : i == 0 ? "Front glass" : i == 1 ? "Back glass" : i == 2 ? "Left glass" : "Right glass";
                    if (bent != null) ds.mapper = Unroller(pg.transform, bent, pw);
                    ds.Setup(mr, new Vector3(-pw / 2, -ph / 2, -t / 2), new Vector3(pw, ph, t),
                        Mathf.Clamp(Mathf.RoundToInt(pw * 110), 24, 256), Mathf.Clamp(Mathf.RoundToInt(ph * 110), 16, 200), 2, true);
                    panes[i] = ds;
                }
                if (pond) MaskPondHidden();
            }

            // ------------------------------------------------ equipment slots
            for (int i = 0; i < slots.Length; i++)
            {
                var sl = new GameObject("Slot_" + (EquipType)i).transform;
                sl.SetParent(transform, false);
                slots[i] = sl;
            }
            float topY = glassBottom + s.y;
            slots[(int)EquipType.Filter].localPosition = new Vector3(-s.x * 0.5f + Mathf.Min(0.18f, s.x * 0.2f),
                topY - 0.12f, -s.z * 0.5f - 0.06f);
            slots[(int)EquipType.Heater].localPosition = new Vector3(s.x * 0.5f - 0.07f, baseY + 0.03f, -s.z * 0.5f + 0.035f);
            slots[(int)EquipType.Light].localPosition = new Vector3(0, topY + 0.02f, 0);
            slots[(int)EquipType.AirPump].localPosition = new Vector3(s.x * 0.5f - 0.1f, spec.stand == 0 ? 0
                : spec.standHeight, -s.z * 0.5f - 0.08f);
            if (spec.stand != 0) slots[(int)EquipType.AirPump].localPosition = new Vector3(s.x * 0.5f + 0.16f, 0f, -s.z * 0.5f + 0.05f);
            slots[(int)EquipType.Skimmer].localPosition = new Vector3(-s.x * 0.5f + 0.08f, baseY + 0.02f, -s.z * 0.5f + 0.07f);
            slots[(int)EquipType.Light].localScale = LightScale(s, null);
            if (shaped)
            {
                // gear hangs on the real (bulged) back glass, the hood covers the whole footprint
                var ext = TankShape.Extents(spec.shape, s);
                float fx = slots[(int)EquipType.Filter].localPosition.x;
                slots[(int)EquipType.Filter].localPosition = new Vector3(fx, topY - 0.12f, TankShape.BackZ(outline, fx) - 0.06f);
                slots[(int)EquipType.Light].localScale = LightScale(s, outline);
                if (spec.stand != 0) slots[(int)EquipType.AirPump].localPosition = new Vector3(ext.x + 0.16f, 0f, -s.z * 0.5f + 0.05f);
                else
                {
                    float ax = s.x * 0.5f - 0.1f;
                    slots[(int)EquipType.AirPump].localPosition = new Vector3(ax, 0, TankShape.BackZ(outline, ax) - 0.08f);
                }
            }
            if (pond)
            {
                // pond gear sits on the coping / lawn behind the pond
                float edgeTop = topY + 0.08f;
                // (clear of the rounded corners, where the stones overhang and a hose would poke through them)
                slots[(int)EquipType.Filter].localPosition = new Vector3(Mathf.Min(-s.x * 0.5f + pondR + 0.32f, -0.3f),
                    edgeTop, -s.z * 0.5f - 0.16f);
                slots[(int)EquipType.AirPump].localPosition = new Vector3(Mathf.Max(s.x * 0.5f - pondR - 0.2f, 0.3f),
                    edgeTop, -s.z * 0.5f - 0.17f);
                slots[(int)EquipType.Skimmer].localPosition = new Vector3(s.x * 0.5f - 0.1f, baseY + 0.02f, -s.z * 0.5f + 0.1f);
                slots[(int)EquipType.Light].localScale = Vector3.one;
            }

            var fr2 = new GameObject("Fish");
            fr2.transform.SetParent(transform, false);
            fishRoot = fr2.transform;
            var dr = new GameObject("Decor");
            dr.transform.SetParent(transform, false);
            decorRoot = dr.transform;

            // bubbles inside the tank (driven by air pump state)
            // under the aerator's air lines
            var bubbleAt = pond ? new Vector3(slots[(int)EquipType.AirPump].localPosition.x, baseY + 0.02f, -s.z * 0.5f + 0.2f)
                : new Vector3(s.x * 0.5f - 0.1f, baseY + 0.02f, -s.z * 0.5f + 0.06f);
            if (!Land) bubbles = Fx.MakeBubbles(transform, bubbleAt, s.y * 0.9f); // (dry in a terrarium)
            if (Giant && bubbles != null)
            {
                var bm = bubbles.main;
                bm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            if (pond) BuildLilies(s, rng);
            if (Land) { TerraSlots(); BuildTerra(); }
            PlaceBackGear();

            SetWater(level, murk, waterType);
        }

        // ------------------------------------------------------------------ unusual shapes (Glass Act)
        bool shaped;
        List<Vector2> outline;

        /// <summary>The poster behind the glass and the sculpted wall in front of it (BackArt). Deterministic from the tank's seed,
        /// so every peer builds the same stones and leaves.</summary>
        void BuildBackdrop()
        {
            if (backRoot != null) { backRoot.SetActive(false); Destroy(backRoot); }
            backRoot = null;
            rockWall = null;
            backArt = null;
            backDirt = null;
            backInset = 0;
            if (spec.background == 0 || spec.Pond) return;
            var s = spec.size;
            var line = new List<Vector2>();
            if (shaped) line.AddRange(TankShape.Pane(spec.shape, s, 1));
            else { line.Add(new Vector2(-s.x * 0.5f, -s.z * 0.5f)); line.Add(new Vector2(s.x * 0.5f, -s.z * 0.5f)); }
            if (line[0].x > line[line.Count - 1].x) line.Reverse(); // left to right, seen from the front
            var b = BackArt.Build(transform, spec.background, line, glassBottom, s.y, s.z, spec.seed * 31 + 7,
                shaped ? Mathf.Max(0f, -s.z * 0.5f - TankShape.BackZ(outline, 0f))
                    : 0f);
            if (b == null) return;
            backRoot = b.root;
            screen = spec.background == BackArt.LightScreen ? b.root.GetComponentInChildren<Renderer>() : null;
            screenLit = -1f;
            rockWall = b.wall;
            backArt = b.w;
            backInset = b.inset;
            if (b.wall == null) return;
            var bb = b.wall.GetComponent<MeshFilter>().sharedMesh.bounds;
            backDirt = b.wall.AddComponent<DirtSurface>();
            backDirt.label = "Back wall";
            backDirt.finish = 0.1f;
            var mn = new Vector3(bb.min.x - 0.01f, glassBottom - 0.01f, bb.min.z - 0.01f);
            var sz = new Vector3(bb.size.x + 0.02f, bb.max.y - mn.y + 0.01f, bb.size.z + 0.02f);
            backDirt.Setup(b.skins[0], mn, sz, Mathf.Clamp(Mathf.RoundToInt(sz.x * 70), 20, 160),
                Mathf.Clamp(Mathf.RoundToInt(sz.y * 70), 12, 110), 1);
            if (b.skins.Length > 1) backDirt.Also(b.skins[1]);
            // none above its edge, none under the gravel
            var tops = new float[backDirt.nx];
            for (int i = 0; i < tops.Length; i++) tops[i] = glassBottom + backArt.TopAtX(mn.x + sz.x * (i + 0.5f) / tops.Length);
            float bed = baseY + (baseY - glassBottom) * 0.35f;
            float rim = glassBottom + spec.size.y * 0.97f; // (nor on a cliff that stands out of the water)
            backDirt.MaskOut(
                c => c.y < bed || c.y > rim || c.y > tops[Mathf.Clamp((int)((c.x - mn.x) / sz.x * tops.Length), 0, tops.Length - 1)]);
        }

        /// <summary>Another backdrop in the finished tank (bought and put in): the gear at the back moves in front of it.</summary>
        public void SetBackdrop(int type, bool show = false)
        {
            spec.background = type;
            BuildBackdrop();
            PlaceBackGear();
            if (!show || !Application.isPlaying) return;
            if (backRoot != null) StartCoroutine(SlideIn(backRoot.transform));
            float top = glassBottom + spec.size.y * 0.9f, z = -spec.size.z * 0.5f + backInset;
            for (int i = 0; i < 9; i++)
            {
                var p = transform.TransformPoint(new Vector3((i / 8f - 0.5f) * spec.size.x * 0.9f,
                    Mathf.Min(top, level > 0.2f ? WaterTopLocal - 0.04f : top) * (0.35f + 0.65f * ((i * 5) % 9) / 8f), z + 0.02f));
                if (level > 0.2f) Fx.Bubbles(p, 5);
                else Fx.Dust(p, transform.forward, new Color(0.8f, 0.75f, 0.62f), 2);
            }
        }

        /// <summary>The new backdrop comes down from above and settles with a little bounce.</summary>
        System.Collections.IEnumerator SlideIn(Transform b)
        {
            float t = 0, h = spec.size.y * 1.02f;
            while (t < 1f && b != null)
            {
                t += Time.deltaTime / 0.55f;
                float k = Mathf.Clamp01(t);
                float y = k < 0.62f ? 1f - (k / 0.62f) * (k / 0.62f) : 0.05f * Mathf.Sin((k - 0.62f) / 0.38f * Mathf.PI);
                b.localPosition = new Vector3(0, y * h, 0);
                yield return null;
            }
            if (b != null) b.localPosition = Vector3.zero;
        }

                /// <summary>Heater, skimmer and the air stone stand at the back: in front of whatever wall is there.</summary>
        void PlaceBackGear()
        {
            if (spec.Pond || Land) return;
            var s = spec.size;
            float top = glassBottom + s.y;
            void Put(EquipType t, float z, float half)
            {
                var sl = slots[(int)t];
                var p = sl.localPosition;
                float w = BackZ(p.x, half, p.y, Mathf.Min(top, p.y + 0.4f));
                sl.localPosition = new Vector3(p.x, p.y, Mathf.Max(z, w + z + s.z * 0.5f - 0.015f));
            }
            Put(EquipType.Heater, -s.z * 0.5f + 0.035f, 0.03f);
            Put(EquipType.Skimmer, -s.z * 0.5f + 0.07f, 0.07f);
            if (bubbles != null)
            {
                var p = bubbles.transform.localPosition;
                bubbles.transform.localPosition =
                    new Vector3(p.x, p.y, Mathf.Max(-s.z * 0.5f + 0.06f, BackZ(p.x, 0.03f, p.y, p.y + 0.1f) + 0.03f));
            }
        }

        /// <summary>How far to the front the backdrop wall reaches round x, between the heights y0 and y1 (tank space).</summary>
        public float BackZ(float x, float half, float y0, float y1) => backArt == null ? -spec.size.z * 0.5f
            : backArt.FrontZ(x, half, y0 - glassBottom, y1 - glassBottom);

        /// <summary>The glass of pane i along the shape's outline, in the pane's own space (x along its chord, z outward).
        /// Dirt maps by local x/y, so the usual pane dirt / cleaning works on the bent glass too.</summary>
        Mesh ShapedPane(int i, Transform pane, float ph, out List<Vector2> local, out float total)
        {
            var line = TankShape.Pane(spec.shape, spec.size, i);
            var mb = new MB();
            local = new List<Vector2>();
            var white = new Color32(255, 255, 255, 255);
            var parentToPane = Quaternion.Inverse(pane.localRotation);
            Vector3 L(Vector2 p, float y) => parentToPane * (new Vector3(p.x, glassBottom + y, p.y) - pane.localPosition);
            total = 0;
            for (int k = 0; k < line.Count - 1; k++) total += (line[k + 1] - line[k]).magnitude;
            foreach (var p in line) { var lp = L(p, 0); local.Add(new Vector2(lp.x, lp.z)); }
            float u = 0;
            for (int k = 0; k < line.Count - 1; k++)
            {
                var p = line[k];
                var q = line[k + 1];
                var dd = (q - p).normalized;
                var nw = new Vector3(-dd.y, 0, dd.x);
                var n = parentToPane * nw;
                float len = (q - p).magnitude;
                int a = mb.Vert(L(p, 0), n, new Vector2(u / total, 0), white);
                int b = mb.Vert(L(q, 0), n, new Vector2((u + len) / total, 0), white);
                int c = mb.Vert(L(q, ph), n, new Vector2((u + len) / total, 1), white);
                int d = mb.Vert(L(p, ph), n, new Vector2(u / total, 1), white);
                mb.Quad(a, b, c, d);
                u += len;
            }
            return mb.ToMesh("pane");
        }

        /// <summary>A collider copy of a bent pane that rays hit from inside the tank too (brush, net, fish view).</summary>
        static Mesh DoubleSided(Mesh m)
        {
            var v = m.vertices;
            var t = m.triangles;
            var t2 = new int[t.Length * 2];
            for (int i = 0; i < t.Length; i += 3)
            {
                t2[i] = t[i];
                t2[i + 1] = t[i + 1];
                t2[i + 2] = t[i + 2];
                t2[t.Length + i] = t[i];
                t2[t.Length + i + 1] = t[i + 2];
                t2[t.Length + i + 2] = t[i + 1];
            }
            var c = new Mesh { name = "panecol" };
            c.vertices = v;
            c.triangles = t2;
            c.RecalculateBounds();
            return c;
        }

        /// <summary>The outward normal of a pane at a world point (bent panes turn along their length).</summary>
        public static Vector3 GlassOutward(DirtSurface ds, Vector3 world)
        {
            if (ds == null) return Vector3.forward;
            if (ds.mapper == null) return ds.transform.forward;
            var tv = ds.GetComponentInParent<TankView>();
            var c = ds.GetComponent<Collider>();
            if (tv != null && c != null)
            {
                var mid = tv.transform.position;
                mid.y = world.y;
                var dir = world - mid;
                dir.y = 0;
                if (dir.sqrMagnitude > 1e-6f)
                {
                    dir.Normalize();
                    if (c.Raycast(new Ray(world + dir * 0.6f * tv.K, -dir), out var h, 1.2f * tv.K))
                        return Vector3.Dot(h.normal, dir) > 0 ? h.normal : -h.normal;
                    return dir;
                }
            }
            return ds.transform.forward;
        }

        /// <summary>World point → unrolled pane coordinates: x = distance along the bent glass (centred), y as usual.</summary>
        static System.Func<Vector3, Vector3> Unroller(Transform pane, List<Vector2> line, float total)
        {
            var cum = new float[line.Count];
            for (int k = 1; k < line.Count; k++) cum[k] = cum[k - 1] + (line[k] - line[k - 1]).magnitude;
            return world =>
            {
                var lp = pane.InverseTransformPoint(world);
                var q = new Vector2(lp.x, lp.z);
                float best = float.MaxValue, at = 0;
                for (int k = 0; k < line.Count - 1; k++)
                {
                    var a = line[k];
                    var ab = line[k + 1] - a;
                    float l2 = ab.sqrMagnitude;
                    float f = l2 > 1e-8f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / l2) : 0f;
                    float d = (a + ab * f - q).sqrMagnitude;
                    if (d < best) { best = d; at = cum[k] + Mathf.Sqrt(l2) * f; }
                }
                return new Vector3(at - total * 0.5f, lp.y, lp.z);
            };
        }

        void ShapedWater(MB mb, Color32 surf, Color32 body)
        {
            var o = TankShape.Offset(outline, -0.004f);
            var c = Vector2.zero;
            foreach (var p in o) c += p;
            c /= o.Count;
            var ext = TankShape.Extents(spec.shape, spec.size);
            Vector2 UV(Vector2 p) => new Vector2(p.x / (ext.x * 2f) + 0.5f, p.y / (ext.y * 2f) + 0.5f);
            // top: rings from the middle out to the glass, so the waves have vertices to move
            const int rings = 6;
            int ct = mb.Vert(new Vector3(c.x, 1, c.y), Vector3.up, UV(c), surf);
            int prev = -1;
            for (int r = 1; r <= rings; r++)
            {
                float f = (float)r / rings;
                int st = mb.VertCount;
                foreach (var p in o)
                {
                    var q = Vector2.Lerp(c, p, f);
                    mb.Vert(new Vector3(q.x, 1, q.y), Vector3.up, UV(q), surf);
                }
                for (int i = 0; i < o.Count; i++)
                {
                    int i1 = (i + 1) % o.Count;
                    if (r == 1) mb.Tri(ct, st + i, st + i1);
                    else mb.Quad(prev + i, st + i, st + i1, prev + i1);
                }
                prev = st;
            }
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                var dd = (q - p).normalized;
                var n = new Vector3(-dd.y, 0, dd.x);
                SideQuad(mb, new Vector3(p.x, 0, p.y), new Vector3(q.x, 0, q.y), new Vector3(q.x, 1, q.y), new Vector3(p.x, 1, p.y), n,
                    body, surf);
            }
        }

        /// <summary>The floor of the bulges outside the gravel bed (same colours as the substrate).</summary>
        void BuildBulgeFloor(float baseH)
        {
            var (ca, cb, cc) = SubstrateColors(spec.substrate & 63);
            var mb = new MB();
            TankShape.Prism(mb, TankShape.Offset(outline, -0.004f), glassBottom, glassBottom + baseH * 0.45f, (Color32)cb,
                (Color32)Color.Lerp(ca, cc, 0.3f), false);
            Mats.MakeObj("BulgeFloor", mb.ToMesh("bulgefloor"), Mats.Vertex, transform, false);
        }

        void BuildShapedStand(float h, System.Random rng)
        {
            var mb = new MB();
            var o = TankShape.Offset(outline, 0.035f);
            Color32 body, trim;
            switch (spec.stand)
            {
                case 2: body = C("2c2f34"); trim = C("4a4e54"); break;
                case 3: body = C("4a2a1a"); trim = C("d8a830"); break;
                case 4: body = C("9a9a96"); trim = C("f0c020"); break;
                default:
                    body = (rng.Next(3)) switch { 0 => C("8a5a34"), 1 => C("3a2a20"), _ => C("e8e0d4") };
                    trim = Mats.Shade(body, 0.8f);
                    break;
            }
            TankShape.Prism(mb, TankShape.Offset(outline, 0.01f), 0f, 0.07f, Mats.Shade(body, 0.6f), Mats.Shade(body, 0.6f));
            TankShape.Prism(mb, o, 0.07f, h - 0.035f, body, body, false);
            TankShape.Prism(mb, TankShape.Offset(outline, 0.05f), h - 0.035f, h, trim, Mats.Shade(body, 0.92f));
            if (spec.stand == 3 || spec.stand == 4) TankShape.Rail(mb, TankShape.Offset(outline, 0.04f), h * 0.5f, 0.012f, 0.008f, trim);
            var st = Mats.MakeObj("Stand", mb.ToMesh("stand"), Mats.Vertex, transform);
            var hull = new MB();
            TankShape.Prism(hull, o, 0f, h, body, body);
            var mc = st.AddComponent<MeshCollider>();
            mc.sharedMesh = hull.ToMesh("standhull");
            mc.convex = true;
        }

        void BuildShapedFrame(float sh, float rim)
        {
            var s = spec.size;
            Color32 fc = FrameColor(0), fc2 = FrameColor(1);
            float t = 0.02f;
            var mb = new MB();
            var outer = TankShape.Offset(outline, t);
            TankShape.Prism(mb, outer, sh, sh + rim, fc, fc);                               // bottom plate
            TankShape.Rail(mb, TankShape.Offset(outline, t * 0.5f), glassBottom + s.y + rim * 0.35f, rim * 0.7f, t, fc); // top rim
            var sharp = TankShape.SharpCorners(outline);
            if (spec.frame != 6)
                foreach (int i in sharp)
                {
                    var p = TankShape.Offset(outline, t * 0.3f)[i];
                    mb.Box(new Vector3(p.x, glassBottom + s.y * 0.5f, p.y), new Vector3(t * 0.8f, s.y, t * 0.8f),
                        spec.frame == 0 ? C("1d1f22")
                            : spec.frame == 4 ? fc2
                            : fc);
                }
            if (spec.frame == 3)
                foreach (int i in sharp)
                {
                    var p = outer[i];
                    mb.Sphere(new Vector3(p.x, glassBottom + s.y + rim * 0.9f, p.y), 0.025f, fc2, 6, 8);
                    mb.Sphere(new Vector3(p.x, sh + rim * 0.5f, p.y), 0.03f, fc2, 6, 8);
                }
            if (spec.frame == 5)
            {
                TankShape.Rail(mb, TankShape.Offset(outline, t * 1.05f), sh + rim + 0.002f, 0.006f, 0.004f, Mats.Glow(C("40e0ff")));
                TankShape.Rail(mb, TankShape.Offset(outline, t * 1.05f), glassBottom + s.y + rim * 0.72f, 0.006f, 0.004f,
                    Mats.Glow(C("ff40d0")));
            }
            var fr = Mats.MakeObj("Frame", mb.ToMesh("frame"),
                Mats.Toon(Color.white, null, false, 0.3f, spec.frame == 2 || spec.frame == 3 ? 0.4f : 0.08f, "frame"), transform);
            var hull = new MB();
            TankShape.Prism(hull, outer, sh, sh + rim, fc, fc);
            var mc = fr.AddComponent<MeshCollider>();
            mc.sharedMesh = hull.ToMesh("framehull");
            mc.convex = true;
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
                            mb.Box(new Vector3(i * w * 0.25f, h * 0.5f, d * 0.5f + 0.002f), new Vector3(w * 0.42f, h * 0.65f, 0.006f),
                                Mats.Shade(wd, 1.2f));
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
                            mb.Box(new Vector3(x, h * 0.5f + 0.03f, d * 0.5f + 0.004f), new Vector3(dw - 0.015f, h - 0.12f, 0.008f),
                                Mats.Shade(wd, 1.08f));
                            mb.Box(new Vector3(x + (i % 2 == 0 ? dw * 0.35f : -dw * 0.35f), h * 0.6f, d * 0.5f + 0.012f),
                                new Vector3(0.012f, 0.06f, 0.012f), C("c0c0c8"));
                        }
                        break;
                    }
            }
        }

        // ------------------------------------------------------------------ runtime state
        // ------------------------------------------------------------------ LED hood light
        /// <summary>The light bar (a model one metre long) lies across the rim from side to side: exactly as long as the tank is
        /// wide where it lies, never over the edge. `o` = the outline of an unusual shape.</summary>
        static Vector3 LightScale(Vector3 s, List<Vector2> o)
        {
            float d = Mathf.Clamp(s.z / 0.45f, 0.6f, 2.5f), half = s.x * 0.5f;
            if (o != null)
            {
                float e = 0.08f * d;
                half = Mathf.Min(TankShape.HalfWidth(o, -e), Mathf.Min(TankShape.HalfWidth(o, 0), TankShape.HalfWidth(o, e)));
            }
            return new Vector3(half * 2f + 0.03f, 1, d);
        }

        Light led;
        Texture2D[] ledCookies;
        Renderer screen;
        float screenLit = -1f;
        MaterialPropertyBlock screenMpb;
        static readonly int _EmissionColor = Shader.PropertyToID("_EmissionColor");
        bool ledOn, ledKnown;
        Color ledCol = Color.white;
        float ledK = 1f, ledShown = -1f, ledFlick;
        static readonly int _Lit = Shader.PropertyToID("_Lit"), _LedColor = Shader.PropertyToID("_LedColor");

        /// <summary>Whether a working LED is plugged into this tank (World derives it from the equipment).</summary>
        public void SetLed(bool on, Color c, float k)
        {
            if (!ledKnown) { ledKnown = true; ledShown = on ? 1f : 0f; } // already on when you arrive
            else if (on && !ledOn) ledFlick = 0.35f;                     // plugged in: a little start-up flicker
            ledOn = on;
            if (on) { ledCol = c; ledK = k; }
        }

        public bool LedOn => ledOn;
        /// <summary>A glowing coral grows in here: the water never goes fully dark.</summary>
        public bool plantGlow;
        // test switches
        public static bool NoCookie;
        public static float LedBoost = 1f;

        void UpdateLed()
        {
            if (spec.Pond || !ledKnown) return; // ponds are lit by the sky
            float target = ledOn ? 1f : 0f;
            if (ledShown < 0) ledShown = target;
            ledShown = Mathf.MoveTowards(ledShown, target, Time.deltaTime * (ledOn ? 2.5f : 4f));
            float shown = ledShown;
            if (ledFlick > 0) { ledFlick -= Time.deltaTime; shown *= (Mathf.Sin(ledFlick * 70f) > -0.2f ? 1f : 0.15f); }
            float depth = spec.size.y + 0.02f;
            if (shown > 0.001f && led == null)
            {
                var go = new GameObject("LedLight");
                go.transform.SetParent(transform, false);
                float up = Giant ? depth * 0.5f : 0f; // (a floodlight high above a giant tank)
                go.transform.localPosition = new Vector3(0, glassBottom + depth + up, 0);
                go.transform.localRotation = Quaternion.Euler(90, 0, 0);
                led = go.AddComponent<Light>();
                led.type = LightType.Spot;
                led.shadows = LightShadows.None;
                led.renderMode = LightRenderMode.ForcePixel;
                led.spotAngle = TankLight.SpotAngle(spec.size, depth + up);
                led.innerSpotAngle = led.spotAngle * 0.8f;
                led.range = (depth + up + 0.35f) * K;
                ledCookies = TankLight.Cookies(spec.size);
            }
            if (led != null)
            {
                bool on = shown > 0.001f;
                if (led.enabled != on) led.enabled = on;
                // inverse-square falloff: scale with depth so a deep tank's gravel gets as much light as a nano's
                // the toon shader caps distance falloff at 1 and side faces get a third: in a dark room the LED has
                // to carry the whole tank
                led.intensity =
                    shown * ledK * Mathf.Lerp(3.6f, 1.4f, Boot.RoomLight) * LedBoost * (Giant ? depth * 0.5f * K * depth * 0.5f * K : 1f); // (falloff doesn't scale with the tank)
                led.color = ledCol;
                led.cookie = NoCookie ? null : ledCookies[(int)(Time.time * 9f + index * 3) % TankLight.Frames];
            }
            if (screen != null && screenLit != shown)
            {
                // the light screen behind the glass goes on and off with the lamp
                screenLit = shown;
                if (screenMpb == null) screenMpb = new MaterialPropertyBlock();
                screenMpb.SetColor(_EmissionColor, Color.Lerp(ledCol, Color.white, 0.6f) * (shown * 0.62f));
                screen.SetPropertyBlock(screenMpb);
            }
            if (waterMat != null)
            {
                float lit = plantGlow ? Mathf.Max(shown, 0.6f) : shown;
                waterMat.SetFloat(_Lit, lit);
                var glow = ledCol * shown * ledK;
                if (plantGlow) glow += new Color(0.5f, 0.25f, 0.8f) * 0.6f * (1f - shown * 0.5f);
                waterMat.SetColor(_LedColor, glow);
            }
        }

        // ------------------------------------------------------------------ decorate view
        Material glassFadeMat;
        float glassFade;
        public float GlassFade => glassFade;

        /// <summary>Vertices in the gravel bed's mesh (tests: the pebbles are there).</summary>
        public int SubstrateVerts
        {
            get
            {
                var mf = substrateObj != null ? substrateObj.GetComponent<MeshFilter>() : null;
                return mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : 0;
            }
        }

        public MeshFilter SubstrateFilter => substrateObj != null ? substrateObj.GetComponent<MeshFilter>() : null;
        static readonly int _Fade = Shader.PropertyToID("_Fade");

        /// <summary>Fade the panes (and their dirt) away while someone here decorates the tank: 0 = normal glass.</summary>
        public void SetGlassFade(float f)
        {
            f = Mathf.Clamp01(f);
            if (glassFadeMat == null || Mathf.Abs(f - glassFade) < 0.002f) return;
            glassFade = f;
            glassFadeMat.SetFloat(_Fade, f);
        }

        // ------------------------------------------------------------------ the gravel bed: real stones
        System.Func<float, float, float> subHf; // bed height above the glass bottom at local (x, z)

        /// <summary>Height of the gravel's visible surface (local y) at a local point, squashed as it's scooped out.</summary>
        public float BedY(float x, float z)
        {
            if (subHf == null) return baseY;
            var s = spec.size;
            float k = Mathf.Max(0.012f, 1f - GravelOut);
            return glassBottom + subHf(Mathf.Clamp(x, -s.x * 0.5f, s.x * 0.5f), Mathf.Clamp(z, -s.z * 0.5f, s.z * 0.5f)) * k;
        }

        /// <summary>The substrate mesh. Every stone is a real little lump with one colour of its own (no texture anywhere): stones
        /// lie two deep over a dark, shadowy bed and press against the panes, so it is gravel all the way down. A stone's UVs
        /// hold the point it lies at, which the shader asks for dirt: a whole stone comes clean at once.
        /// Deterministic from the seed; visual only (the collider stays a box).</summary>
        Mesh SubstrateMesh(int type, out Mesh growth, out float sway)
        {
            var s = spec.size;
            var hf = Viv ? VivSoil(subHf) : subHf;
            var def = FloorArt.Get(type);
            if (def.tile != null) return TerraFloor.Build(type, s.x, s.z, glassBottom, hf, spec.seed, out growth, out sway);
            bool coarse = def.coarse, pond = spec.Pond;
            bool sides = coarse && def.density > 0 && !shaped && !pond;
            float qf = Mathf.Clamp(Mathf.Min(s.x, s.z) / 0.45f, 0.7f, 2.2f);
            var rng = new System.Random(spec.seed * 31 + 7 + type);
            float R() => (float)rng.NextDouble();
            var cols = def.cols;
            float area = s.x * s.z;
            float pr = def.pr, density = def.density;
            // big venue tanks get more (and so finer) stones: a fixed count made 20 cm boulders across a 14 m bed
            int maxN = coarse ? Mathf.RoundToInt(Mathf.Clamp(1700f * Mathf.Sqrt(area / 1.5f), 1700f, 5000f)) : 1100;
            float cell = 1.62f * pr;
            float cnt = area / (cell * cell) * density;
            var ripple = FloorArt.Relief(type, s.x, s.z, spec.seed, qf, out float gs);
            if (cnt > maxN) pr *= Mathf.Sqrt(cnt / maxN);
            cell = 1.62f * pr;
            float inset = sides ? pr * 0.8f : type == FloorArt.Marbles ? FloorArt.MarbleR(s.x, s.z, qf) * 1.3f : 0.002f,
                sink = coarse ? pr * 0.55f : 0f; // the bed itself stays below the stones
            var mb = new MB();
            float bw = s.x - inset * 2f, bd = s.z - inset * 2f;
            int nx = Mathf.Clamp(Mathf.RoundToInt(s.x / gs), 12, ripple != null ? 260 : 80),
                nz = Mathf.Clamp(Mathf.RoundToInt(s.z / gs), 8, ripple != null ? 200 : 60);
            // coarse gravel: only deep shadow between the stones; sand and soil: the fine bed itself, in soft drifts of colour
            Color32 deep = Color32.Lerp(cols[1], new Color32(24, 20, 22, 255), type == 3 ? 0.72f : 0.55f);
            Color32 Bed(float x, float z)
            {
                if (coarse) return deep;
                if (def.nat != null) return FloorArt.NatTint(def, x, z, spec.seed);
                float n = Tex.Fbm(x * 9f + 7f, z * 9f + 3f, spec.seed + 5, 3), m = Tex.Fbm(x * 31f, z * 31f + 9f, spec.seed + 9, 2);
                return Color32.Lerp(Color32.Lerp(cols[1], cols[0], Mathf.Clamp01(n * 1.6f - 0.3f)), cols[2],
                    Mathf.Clamp01(m * 1.4f - 0.5f) * 0.6f);
            }
            int g0 = mb.VertCount;
            if (ripple != null && def.nat != null)
            {
                // raked for real: the pattern is in the ground, the texture stays the sand's own
                float amp = 0.003f * qf;
                mb.Grid(new Vector3(0, glassBottom, 0), new Vector2(bw, bd), nx, nz, deep, (x, z) => hf(x, z) + ripple(x, z), (x, z) =>
                {
                    var c = Bed(x, z);
                    float k = 0.9f + 0.16f * Mathf.Clamp(ripple(x, z) / amp, -1f, 1f);
                    return new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255);
                });
            }
            else if (ripple != null)
            {
                // blown or raked sand: light crests, dark troughs
                float amp = (type == FloorArt.Zen ? 0.0036f : 0.0058f) * qf;
                var crest = Color32.Lerp(cols[2], new Color32(255, 255, 255, 255), type == FloorArt.Zen ? 0.15f : 0f);
                var trough = Color32.Lerp(cols[1], cols[cols.Length - 1], type == FloorArt.Zen ? 0f : 0.6f);
                trough = Color32.Lerp(trough, new Color32(60, 40, 40, 255), type == FloorArt.Zen ? 0.34f : 0.2f);
                mb.Grid(new Vector3(0, glassBottom, 0), new Vector2(bw, bd), nx, nz, deep, (x, z) => hf(x, z) + ripple(x, z),
                    (x, z) => Color32.Lerp(trough, crest, Mathf.Clamp01(0.5f + ripple(x, z) / amp * 0.55f)));
            }
            else mb.Grid(new Vector3(0, glassBottom, 0), new Vector2(bw, bd), nx, nz, deep, (x, z) => hf(x, z) - sink, Bed);
            // the skirt: the side of the bed seen through the glass
            for (int side = 0; side < 4; side++)
            {
                int n = side < 2 ? nx : nz;
                var top = new List<Vector3>();
                var bot = new List<Vector3>();
                var c0 = new List<Color32>();
                var c1 = new List<Color32>();
                for (int i = 0; i <= n; i++)
                {
                    float f = (float)i / n;
                    float x, z;
                    if (side == 0) { x = (f - 0.5f) * bw; z = bd * 0.5f; }
                    else if (side == 1) { x = (0.5f - f) * bw; z = -bd * 0.5f; }
                    else if (side == 2) { x = -bw * 0.5f; z = (f - 0.5f) * bd; }
                    else { x = bw * 0.5f; z = (0.5f - f) * bd; }
                    top.Add(new Vector3(x, glassBottom + hf(x, z) - sink, z));
                    bot.Add(new Vector3(x, glassBottom, z));
                    var c = Bed(x, z);
                    c0.Add(Color32.Lerp(c, new Color32(30, 24, 22, 255), coarse ? 0f : 0.22f));
                    c1.Add(c);
                }
                mb.Strip(bot, top, c0, c1);
            }
            mb.UVFromXZ(g0); // (dirt is looked up by UV)
            // stones on the surface: a jittered grid, each a squashed, lumpy little rock
            if (density > 0)
            {
                int gx = Mathf.Max(1, Mathf.FloorToInt(bw / cell)), gz = Mathf.Max(1, Mathf.FloorToInt(bd / cell));
            for (int j = 0; j < gz; j++)
                for (int i = 0; i < gx; i++)
                {
                    if (density < 1f && rng.NextDouble() > density) continue;
                    float big = coarse && rng.NextDouble() < 0.09 ? 1.45f : 1f; // now and then a proper pebble
                    float r = pr * (0.72f + R() * 0.5f) * big;
                    float el = coarse ? 1f + R() * 0.5f : 1f + R() * 0.6f;
                    var rad = new Vector3(r * el, r * (coarse ? 0.62f + R() * 0.26f : 0.5f), r);
                    float x = -bw * 0.5f + (i + 0.5f + (R() - 0.5f) * 0.85f) * cell;
                    float z = -bd * 0.5f + (j + 0.5f + (R() - 0.5f) * 0.85f) * cell;
                    float lim = Mathf.Min(rad.x + 0.002f, Mathf.Min(s.x, s.z) * 0.45f);
                    x = Mathf.Clamp(x, -s.x * 0.5f + lim, s.x * 0.5f - lim);
                    z = Mathf.Clamp(z, -s.z * 0.5f + lim, s.z * 0.5f - lim);
                    float y = glassBottom + hf(Mathf.Clamp(x, -bw * 0.5f, bw * 0.5f), Mathf.Clamp(z, -bd * 0.5f, bd * 0.5f))
                        - rad.y * (0.1f + R() * 0.4f);
                    Stone(mb, new Vector3(x, Mathf.Max(y, glassBottom + rad.y), z), rad,
                        new Vector3(R() * 26f - 13f, R() * 360f, R() * 26f - 13f), rng, Vector3.up, cols);
                }
            }
            // and the ones pressed against the glass
            if (sides)
                for (int side = 0; side < 4; side++)
                {
                    float len = side < 2 ? bw : bd;
                    int n = Mathf.Max(1, Mathf.FloorToInt(len / (pr * 1.75f)));
                    for (int i = 0; i < n; i++)
                    {
                        float f = (i + 0.5f + (R() - 0.5f) * 0.5f) / n;
                        float along = (f - 0.5f) * (len - pr * 2f);
                        float ex = side < 2 ? along : (side == 2 ? -bw : bw) * 0.5f, ez = side < 2 ? (side == 0 ? bd : -bd) * 0.5f : along;
                        float colTop = hf(ex, ez);
                        float yy = pr * (0.6f + R() * 0.4f) + (i % 2) * pr * 0.8f;
                        while (yy < colTop - pr * 0.3f)
                        {
                            float r = pr * (0.78f + R() * 0.42f);
                            var rad = new Vector3(r * (1f + R() * 0.35f), r * (0.66f + R() * 0.3f), r);
                            // the axis towards the glass keeps radius r: centre r behind the inner face of the pane
                            Vector3 c, outD;
                            float yaw;
                            if (side == 0)
                            {
                                c = new Vector3(ex, glassBottom + yy, s.z * 0.5f - r - 0.0015f);
                                yaw = 0;
                                outD = Vector3.forward;
                            }
                            else if (side == 1)
                            {
                                c = new Vector3(ex, glassBottom + yy, -s.z * 0.5f + r + 0.0015f);
                                yaw = 0;
                                outD = Vector3.back;
                            }
                            else if (side == 2)
                            {
                                c = new Vector3(-s.x * 0.5f + r + 0.0015f, glassBottom + yy, ez);
                                yaw = 90;
                                outD = Vector3.left;
                            }
                            else
                            {
                                c = new Vector3(s.x * 0.5f - r - 0.0015f, glassBottom + yy, ez);
                                yaw = 90;
                                outD = Vector3.right;
                            }
                            Stone(mb, c, rad, new Vector3(0, yaw + (R() - 0.5f) * 20f, R() * 30f - 15f), rng, outD, cols, 0.8f);
                            yy += rad.y * 2f * (0.82f + R() * 0.16f);
                        }
                    }
                }
            growth = null;
            sway = 0;
            if (type > FloorArt.Soil)
            {
                mb.keepFlush = true;
                var bed = new FloorArt.Bed { solid = mb, leaf = new MB { keepFlush = true }, hf = hf, y0 = glassBottom, sx = s.x, sz = s.z,
                    q = qf, r = new System.Random(spec.seed * 17 + type * 5 + 3) };
                FloorArt.Dress(type, bed, spec.seed);
                sway = bed.swayAmp;
                if (bed.leaf.VertCount > 0) growth = bed.leaf.ToMesh("growth");
            }
            return mb.ToMesh("substrate");
        }

        Material BedMat(int type) => FloorArt.Get(type).tile != null ? TerraFloor.Mat(type, spec.size.x, spec.size.z)
            : FloorArt.Get(type).nat != null ? FloorArt.NatMat(type)
            : Mats.Bed;

        GameObject growthObj;

        /// <summary>What grows (or lies loose) on the floor: a second mesh whose tips sway. It wears the floor's dirt.</summary>
        void Growth(Mesh m, float sway)
        {
            if (growthObj != null)
            {
                growthObj.SetActive(false);
                Destroy(growthObj);
                growthObj = null;
                gravel.Also(null);
            }
            if (m == null) return;
            growthObj = Mats.MakeObj("SubstrateGrowth", m, Flora.Leafy(sway, 1f), substrateObj.transform, false);
            growthObj.layer = Layers.Prop;
            gravel.Also(growthObj.GetComponent<Renderer>());
        }

        /// <summary>One stone: top, three lumpy rings of six and a bottom (20 verts), all in one colour, a touch darker
        /// underneath.</summary>
        internal static void Stone(MB mb, Vector3 c, Vector3 rad, Vector3 euler, System.Random rng, Vector3 bias, Color32[] cols,
            float jitterMax = 1f)
        {
            var q = Quaternion.Euler(euler);
            // the first colours are the common ones; each stone is a shade lighter or darker than the next
            float pick = (float)rng.NextDouble();
            pick *= pick * 0.55f + 0.45f;
            Color32 col = cols[Mathf.Min(cols.Length - 1, (int)(pick * cols.Length))];
            float sh = 0.8f + (float)rng.NextDouble() * 0.28f;
            Color32 Shade(float k)
            {
                k *= sh;
                return new Color32((byte)Mathf.Min(255, col.r * k), (byte)Mathf.Min(255, col.g * k), (byte)Mathf.Min(255, col.b * k), 255);
            }
            var top = Shade(1.05f);
            var mid = Shade(0.96f);
            var low = Shade(0.6f);
            var uv = new Vector2(c.x, c.z);
            int start = mb.VertCount;
            void V(float lat, float lon, float j, Color32 k)
            {
                float cl = Mathf.Cos(lat), sl = Mathf.Sin(lat), co = Mathf.Cos(lon), so = Mathf.Sin(lon);
                var lp = new Vector3(rad.x * cl * co, rad.y * sl, rad.z * cl * so) * j;
                var n = new Vector3(cl * co / rad.x, sl / rad.y, cl * so / rad.z).normalized;
                // normals bent towards the bed's own (up, or out through the glass): a stone keeps its soft shading but
                // never turns far enough from its neighbours for the screen-space outline to draw a ring round every one
                mb.Vert(c + q * lp, Vector3.Lerp(q * n, bias, 0.52f).normalized, uv, k);
            }
            float ph = (float)rng.NextDouble() * Mathf.PI, jit = 0.2f * jitterMax;
            V(Mathf.PI * 0.5f, 0, 1f, top);
            for (int ri = 0; ri < 3; ri++)
                for (int k = 0; k < 6; k++)
                    V(ri == 0 ? 0.9f
                        : ri == 1 ? 0.12f
                        : -0.75f, ph + k * Mathf.PI / 3f + ri * 0.4f, 1f - jit * 0.5f + (float)rng.NextDouble() * jit, ri == 0 ? top
                            : ri == 1 ? mid
                            : low);
            V(-Mathf.PI * 0.5f, 0, 1f, low);
            int bottom = start + 19;
            for (int k = 0; k < 6; k++)
            {
                int k1 = (k + 1) % 6;
                mb.Tri(start, start + 1 + k1, start + 1 + k);
                for (int ri = 0; ri < 2; ri++)
                {
                    int a = start + 1 + ri * 6 + k, b = start + 1 + ri * 6 + k1, a2 = start + 1 + (ri + 1) * 6 + k,
                        b2 = start + 1 + (ri + 1) * 6 + k1;
                    mb.Tri(a, b, b2);
                    mb.Tri(a, b2, a2);
                }
                mb.Tri(bottom, start + 13 + k, start + 13 + k1);
            }
        }

        // ------------------------------------------------------------------ gravel swap
        GameObject substrateObj;
        int substrateType;
        float substrateH;
        /// <summary>0 = full gravel bed, 1 = scooped out down to the bare glass.</summary>
        public float GravelOut { get; private set; }

        /// <summary>The three colours of a substrate (bags, dust).</summary>
        public static (Color a, Color b, Color c) SubstrateColors(int sub)
        {
            var d = FloorArt.Get(sub);
            return (d.a, d.b, d.c);
        }

        /// <summary>Server-driven gravel state: the substrate (bit 64 = bare) and how far it's scooped out.</summary>
        public void SetGravel(int sub, float out01)
        {
            int type = sub & 63;
            spec.substrate = sub;
            if (substrateObj == null) return;
            if (type != substrateType)
            {
                substrateType = type;
                var mf = substrateObj.GetComponent<MeshFilter>();
                gravel.label = FloorArt.Get(type).name;
                if (mf != null)
                {
                    var old = mf.sharedMesh;
                    mf.sharedMesh = SubstrateMesh(type, out var growth, out float sway);
                    if (old != null) Destroy(old);
                    substrateObj.GetComponent<MeshRenderer>().sharedMaterial = BedMat(type);
                    Growth(growth, sway);
                    if (Viv && poolBed != null)
                    {
                        poolBed.SetActive(false);
                        Destroy(poolBed);
                        poolBed = null;
                        BuildPoolBed();
                    }
                }
            }
            ApplyGravelOut(out01);
        }

        void ApplyGravelOut(float out01)
        {
            GravelOut = Mathf.Clamp01(out01);
            float k = Mathf.Max(0.012f, 1f - GravelOut);
            // squash the bed towards the glass bottom
            substrateObj.transform.localScale = new Vector3(1, k, 1);
            substrateObj.transform.localPosition = new Vector3(0, glassBottom * (1 - k), 0);
            var r = substrateObj.GetComponent<MeshRenderer>();
            bool vis = GravelOut < 0.97f;
            if (r.enabled != vis) r.enabled = vis;
            if (growthObj != null && growthObj.activeSelf != vis) growthObj.SetActive(vis);
            baseY = glassBottom + substrateH * 0.9f * k;
        }

        public void SetWater(float lvl, float murkiness, Water type)
        {
            bool dry = Land && !Viv;
            level = dry ? 0 : Mathf.Clamp01(lvl);
            murk = dry ? 0 : Mathf.Clamp01(murkiness);
            waterType = Land ? Water.Land : type;
        }

        void Update()
        {
            if (waterTf == null) return;
            if (Land)
            {
                if (Viv) UpdatePool();
                else if (waterRenderer.enabled) waterRenderer.enabled = false;
                UpdateLed();
                UpdateTerra();
                return;
            }
            if (shownLevel < 0) shownLevel = level;
            shownLevel = Mathf.MoveTowards(shownLevel, level, Time.deltaTime * 0.5f);
            float h = spec.size.y * 0.92f * shownLevel;
            bool vis = h > 0.004f;
            if (waterRenderer.enabled != vis) waterRenderer.enabled = vis;
            waterTf.localPosition = new Vector3(0, glassBottom + 0.002f, 0);
            waterTf.localScale = new Vector3(1, Mathf.Max(0.001f, h), 1);
            waterMat.SetFloat(Mats._Murk, murk);
            if (spec.Pond)
            {
                // garden pond: green-brown, never crystal clear
                waterMat.SetColor(Mats._ShallowColor, new Color(0.55f, 0.8f, 0.5f, 0.22f));
                waterMat.SetColor(Mats._DeepColor, new Color(0.14f, 0.34f, 0.2f, 0.68f));
            }
            // clean water is clear: the back of the tank (rock walls, fish hiding there) keeps its colour through it
            else if (waterType == Water.Salt)
            {
                waterMat.SetColor(Mats._ShallowColor, new Color(0.45f, 0.86f, 1f, 0.12f));
                waterMat.SetColor(Mats._DeepColor, new Color(0.03f, 0.38f, 0.72f, 0.42f));
            }
            else
            {
                waterMat.SetColor(Mats._ShallowColor, new Color(0.5f, 0.9f, 0.86f, 0.12f));
                waterMat.SetColor(Mats._DeepColor, new Color(0.06f, 0.44f, 0.5f, 0.42f));
            }
            // (a theme-park tank is a scaled-up one: the same look through many more metres of water, long slow waves)
            waterMat.SetFloat("_Density", (spec.Pond ? 1.6f : 1.25f) / K);
            waterMat.SetFloat("_Clear", spec.Pond || Giant ? 0f : 1f);
            if (Giant && !waveSet)
            {
                waveSet = true;
                waterMat.SetFloat("_WaveAmp", 0.008f * K * 0.8f);
                waterMat.SetFloat("_WaveFreq", 9f / (K * 0.7f));
                waterMat.SetFloat("_Unit", K);
            }
            UpdateBubbles();
            UpdateLed();
            UpdatePondBlocker();
            UpdateLocalInTank();
            if (lilies != null)
            {
                // lily pads ride the surface and settle on the bottom when it's drained
                float y = Mathf.Max(glassBottom + 0.002f + h, baseY + 0.012f) + 0.004f;
                for (int i = 0; i < lilies.Length; i++)
                {
                    var lp = lilies[i].localPosition;
                    float bob = h > 0.02f ? Mathf.Sin(Time.time * 0.9f + i * 1.7f) * 0.004f : 0;
                    lilies[i].localPosition = new Vector3(lp.x, y + bob, lp.z);
                    lilies[i].localRotation = Quaternion.Euler(0, lilyYaw[i] + Mathf.Sin(Time.time * 0.25f + i) * 6f, 0);
                }
            }
        }

        bool waveSet;
        Transform[] lilies;
        float[] lilyYaw;

        /// <summary>Stone edge of a sunken pond: outer walls (mostly below the lawn), a ring of irregular natural flagstones
        /// that overhang the water a little (and a lot at three corners, so the water reads as a rounded, natural pool
        /// from above), colliders to stand on, rock steps in the fourth corner, and an invisible blocker over the water so
        /// the crew can't walk in (only players collide with <see cref="Layers.PlayerBlock"/>). The basin itself stays a
        /// box (water, walls, dirt and fish need that): only what you see at the rim is organic.</summary>
        void BuildPondEdge(Vector3 s, System.Random rng)
        {
            var mb = new MB();
            float top = glassBottom + s.y, wall = 0.18f, ow = s.x + 0.024f + wall * 2, od = s.z + 0.024f + wall * 2;
            Color32 dark = C("4e4c46");
            mb.Box(new Vector3(0, top * 0.5f, s.z * 0.5f + 0.012f + wall * 0.5f), new Vector3(ow, top, wall), dark);
            mb.Box(new Vector3(0, top * 0.5f, -s.z * 0.5f - 0.012f - wall * 0.5f), new Vector3(ow, top, wall), dark);
            mb.Box(new Vector3(s.x * 0.5f + 0.012f + wall * 0.5f, top * 0.5f, 0), new Vector3(wall, top, s.z + 0.024f), dark);
            mb.Box(new Vector3(-s.x * 0.5f - 0.012f - wall * 0.5f, top * 0.5f, 0), new Vector3(wall, top, s.z + 0.024f), dark);
            mb.Box(new Vector3(0, glassBottom * 0.5f, 0), new Vector3(ow, glassBottom, od), dark);
            Color32[] stones = { C("b8b0a0"), C("a8a294"), C("c8c0ae"), C("9a968c"), C("bab4a2"), C("8e8a80") };
            const float over = 0.035f, depth = 0.33f;
            float ch = top + 0.075f;

            // the rim path (inner edge of the stones), clockwise from above, starting at the step corner (-x, +z) and
            // running along the front: rounded at the other three corners
            float hx = s.x * 0.5f - over, hz = s.z * 0.5f - over;
            float R = Mathf.Min(s.x, s.z) * 0.3f;
            pondR = R;
            var path = new List<Vector2>();
            void Line(Vector2 a, Vector2 b)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.02f));
                for (int i = 0; i < n; i++) path.Add(Vector2.Lerp(a, b, i / (float)n));
            }
            void Arc(Vector2 c, float a0, float a1)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * R / 0.02f));
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                    path.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R);
                }
            }
            Line(new Vector2(-hx, hz), new Vector2(hx - R, hz));
            Arc(new Vector2(hx - R, hz - R), 90, 0);
            Line(new Vector2(hx, hz - R), new Vector2(hx, -hz + R));
            Arc(new Vector2(hx - R, -hz + R), 0, -90);
            Line(new Vector2(hx - R, -hz), new Vector2(-hx + R, -hz));
            Arc(new Vector2(-hx + R, -hz + R), -90, -180);
            Line(new Vector2(-hx, -hz + R), new Vector2(-hx, hz));
            path.Add(new Vector2(-hx, hz));
            var cum = new float[path.Count];
            for (int i = 1; i < path.Count; i++) cum[i] = cum[i - 1] + (path[i] - path[i - 1]).magnitude;
            float total = cum[path.Count - 1];
            Vector2 At(float t, out Vector2 nrm)
            {
                t = Mathf.Clamp(t, 0, total);
                int i = System.Array.BinarySearch(cum, t);
                if (i < 0) i = ~i - 1;
                i = Mathf.Clamp(i, 0, path.Count - 2);
                var a = path[i];
                var b = path[i + 1];
                float f = cum[i + 1] - cum[i] > 1e-5f ? (t - cum[i]) / (cum[i + 1] - cum[i]) : 0;
                // outward, for a clockwise path
                var d = (b - a).normalized;
                nrm = new Vector2(-d.y, d.x);
                return Vector2.Lerp(a, b, f);
            }
            // how far out from p (along n) a stone has to reach to cover the hole in the lawn, plus a little
            float holeX = s.x * 0.5f + 0.012f + wall + 0.045f, holeZ = s.z * 0.5f + 0.012f + wall + 0.045f;
            float Reach(Vector2 p, Vector2 n)
            {
                float r = 1.2f; // where the ray leaves the hole's rectangle
                if (n.x > 0.05f) r = Mathf.Min(r, (holeX - p.x) / n.x);
                else if (n.x < -0.05f) r = Mathf.Min(r, (-holeX - p.x) / n.x);
                if (n.y > 0.05f) r = Mathf.Min(r, (holeZ - p.y) / n.y);
                else if (n.y < -0.05f) r = Mathf.Min(r, (-holeZ - p.y) / n.y);
                return Mathf.Max(0f, r);
            }
            bool NearSteps(Vector2 p) => p.x < -s.x * 0.5f + 0.75f && p.y > s.z * 0.5f - 0.75f;
            // walk round the rim laying flagstones
            float t0 = 0;
            while (t0 < total - 0.05f)
            {
                float l = 0.2f + (float)rng.NextDouble() * 0.2f;
                float t1 = Mathf.Min(total, t0 + l);
                if (total - t1 < 0.14f) t1 = total;
                const float gap = 0.006f;
                int k = Mathf.Clamp(Mathf.CeilToInt((t1 - t0) / 0.09f), 2, 6);
                float d = depth + ((float)rng.NextDouble() - 0.3f) * 0.07f;
                float lip = ((float)rng.NextDouble() - 0.4f) * 0.035f;            // the inner edge wanders a little
                var inner = new List<Vector2>();
                var outer = new List<Vector2>();
                for (int i = 0; i <= k; i++)
                {
                    float t = Mathf.Lerp(t0 + gap, t1 - gap, i / (float)k);
                    var p = At(t, out var n);
                    bool calm = NearSteps(p);
                    var pi = p - n * (calm ? 0 : lip + ((float)rng.NextDouble() - 0.5f) * 0.012f);
                    float r = Mathf.Max(d + ((float)rng.NextDouble() - 0.5f) * 0.05f, Reach(p, n));
                    inner.Add(pi);
                    outer.Add(p + n * r);
                }
                // clockwise from above: along the inner edge, then back along the outer one
                var poly = new List<Vector2>();
                for (int i = 0; i <= k; i++) poly.Add(inner[i]);
                for (int i = k; i >= 0; i--) poly.Add(outer[i]);
                poly.Reverse(); // (the inner edge runs clockwise round the pond = anticlockwise round the stone)
                float y1 = ch - 0.012f + (float)rng.NextDouble() * 0.02f;
                Slab(mb, poly, top - 0.03f, y1, 0.018f, stones[rng.Next(stones.Length)]);
                t0 = t1;
            }
            // the square corner over the steps
            {
                float d = Reach(new Vector2(-hx, hz), new Vector2(-0.7071f, 0.7071f)) * 0.7071f + 0.01f;
                var poly = new List<Vector2> { new Vector2(-hx - d, hz + d), new Vector2(-hx - 0.004f, hz + d),
                    new Vector2(-hx - 0.004f, hz + 0.004f), new Vector2(-hx - d, hz + 0.004f) };
                Slab(mb, poly, top - 0.03f, ch - 0.004f, 0.018f, stones[rng.Next(stones.Length)]);
            }
            // a few pebbles and moss tufts on the coping
            for (int i = 0; i < 12; i++)
            {
                var p = At((float)rng.NextDouble() * total, out var n) + n * (0.12f + (float)rng.NextDouble() * 0.14f);
                var e = new Vector3(p.x, ch + 0.012f, p.y);
                if (i % 2 == 0) mb.Sphere(e, new Vector3(0.03f, 0.016f, 0.025f), C("7a9a4a"), 4, 6);
                else mb.Sphere(e, new Vector3(0.022f, 0.016f, 0.02f), stones[rng.Next(stones.Length)], 4, 6);
            }
            // grass tufts tucked in at the rounded corners, where the stones meet the lawn
            Color32 grassA = C("5a8a3a"), grassB = C("8ab850");
            foreach (var cn in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
            {
                var cc = new Vector2(cn.x * (holeX - 0.06f), cn.y * (holeZ - 0.06f));
                for (int b = 0; b < 9; b++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, len = 0.14f + (float)rng.NextDouble() * 0.16f;
                    var bp = new Vector3(cc.x + Mathf.Cos(a) * 0.06f, ch - 0.01f, cc.y + Mathf.Sin(a) * 0.06f);
                    var tip = bp + new Vector3(Mathf.Cos(a) * len * 0.35f, len, Mathf.Sin(a) * len * 0.35f);
                    mb.Tube(new List<Vector3> { bp, Vector3.Lerp(bp, tip, 0.6f) + Vector3.up * 0.01f, tip },
                        new List<float> { 0.007f, 0.005f, 0.0015f }, 4, b % 2 == 0 ? grassA
                            : grassB);
                }
            }
            var edge = Mats.MakeObj("PondEdge", mb.ToMesh("pond_edge"), Mats.Toon(Color.white, null, false, 0.2f, 0.05f, "pondedge"),
                transform);
            void Box(Vector3 c, Vector3 sz)
            {
                var bc = edge.AddComponent<BoxCollider>();
                bc.center = c;
                bc.size = sz;
            }
            // collide from behind the liner (the coping's overhang must not cover the walls for tools)
            float inner0 = 0.014f, dc = depth - over - inner0;
            float zc = s.z * 0.5f + inner0 + dc * 0.5f, xc = s.x * 0.5f + inner0 + dc * 0.5f;
            Box(new Vector3(0, ch * 0.5f, zc), new Vector3(s.x + (inner0 + dc) * 2f, ch, dc));
            Box(new Vector3(0, ch * 0.5f, -zc), new Vector3(s.x + (inner0 + dc) * 2f, ch, dc));
            Box(new Vector3(xc, ch * 0.5f, 0), new Vector3(dc, ch, s.z + inner0 * 2f));
            Box(new Vector3(-xc, ch * 0.5f, 0), new Vector3(dc, ch, s.z + inner0 * 2f));
            // rock steps in one corner, so the crew can climb into a drained pond and back out
            pondSteps.Clear();
            {
                var sm = new MB();
                float floorY = glassBottom + Mathf.Clamp(s.y * 0.12f, 0.035f, 0.12f) * 0.8f, rise = (ch - floorY) / 3f, run = 0.3f,
                    w = 0.55f;
                for (int k = 0; k < 2; k++)
                {
                    float topK = floorY + rise * (2 - k);  // k = 0: the higher step against the wall
                    var c = new Vector3(-s.x * 0.5f + run * (k + 0.5f), (glassBottom + topK) * 0.5f, s.z * 0.5f - w * 0.5f);
                    var sz = new Vector3(run, topK - glassBottom, w);
                    // an irregular slab of rock that fills the collider's box (its top is the tread)
                    var poly = new List<Vector2>();
                    int n = 7;
                    float ph = (float)rng.NextDouble() * 6.28f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = -i / (float)n * Mathf.PI * 2f + ph; // clockwise from above
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        float m = 1f / Mathf.Max(Mathf.Abs(dir.x) / (run * 0.5f), Mathf.Abs(dir.y) / (w * 0.5f)); // to the box's edge
                        m *= 0.96f + (float)rng.NextDouble() * 0.06f;
                        var q = new Vector2(c.x, c.z) + dir * m;
                        q.x = Mathf.Clamp(q.x, -s.x * 0.5f + 0.004f, c.x + run * 0.5f + 0.01f);
                        q.y = Mathf.Min(q.y, s.z * 0.5f - 0.004f);
                        poly.Add(q);
                    }
                    Slab(sm, poly, glassBottom, topK, 0.025f, stones[(k + 2) % stones.Length]);
                    Box(c, sz);
                    pondSteps.Add(new Bounds(c, sz));
                }
                // pebbles at the foot of the steps
                for (int i = 0; i < 5; i++)
                    sm.Sphere(new Vector3(-s.x * 0.5f + 0.62f + (float)rng.NextDouble() * 0.12f, floorY + 0.01f,
                        s.z * 0.5f - 0.05f - (float)rng.NextDouble() * 0.5f), new Vector3(0.03f, 0.018f, 0.026f),
                        stones[rng.Next(stones.Length)], 4, 6);
                Mats.MakeObj("PondSteps", sm.ToMesh("pond_steps"), Mats.Toon(Color.white, null, false, 0.2f, 0.05f, "pondedge"), transform);
            }
            var blk = new GameObject("PondBlocker");
            blk.transform.SetParent(transform, false);
            blk.layer = Layers.PlayerBlock;
            pondBlocker = blk.AddComponent<BoxCollider>();
            pondBlocker.center = new Vector3(0, ch + 1.0f, 0);
            pondBlocker.size = new Vector3(s.x - over, 2.0f, s.z - over);
            pondEdgeTop = ch;
        }

        /// <summary>Radius of the rounded pond corners (inner rim), 0 for tanks.</summary>
        float pondR;
        /// <summary>The pond's rock steps (tank space): the walls and bottom behind them get no dirt.</summary>
        readonly List<Bounds> pondSteps = new List<Bounds>();

        /// <summary>A flat rock: outline o (clockwise from above, roughly convex) from y0 up to y1, with a bevel round the
        /// top edge so it reads as a stone and not a box.</summary>
        static void Slab(MB mb, List<Vector2> o, float y0, float y1, float bev, Color32 col)
        {
            var c = Vector2.zero;
            foreach (var p in o) c += p;
            c /= o.Count;
            var ins = new List<Vector2>(o.Count);
            foreach (var p in o)
            {
                var d = c - p;
                float l = d.magnitude;
                ins.Add(l > bev * 2.5f ? p + d / l * bev : Vector2.Lerp(p, c, 0.4f));
            }
            float ym = y1 - bev;
            Color32 topC = Mats.Shade(col, 1.06f), sideC = Mats.Shade(col, 0.82f);
            int ct = mb.Vert(new Vector3(c.x, y1, c.y), Vector3.up, Vector2.zero, topC);
            int st = mb.VertCount;
            foreach (var p in ins) mb.Vert(new Vector3(p.x, y1, p.y), Vector3.up, Vector2.zero, topC);
            for (int i = 0; i < ins.Count; i++) mb.Tri(ct, st + i, st + (i + 1) % ins.Count);
            for (int i = 0; i < o.Count; i++)
            {
                var p = o[i];
                var q = o[(i + 1) % o.Count];
                var pi = ins[i];
                var qi = ins[(i + 1) % o.Count];
                var dd = (q - p);
                if (dd.sqrMagnitude < 1e-8f) continue;
                dd.Normalize();
                var nn = new Vector3(-dd.y, 0, dd.x);
                int a = mb.Vert(new Vector3(p.x, y0, p.y), nn, Vector2.zero, sideC),
                    b = mb.Vert(new Vector3(q.x, y0, q.y), nn, Vector2.zero, sideC);
                int cc = mb.Vert(new Vector3(q.x, ym, q.y), nn, Vector2.zero, col),
                    d = mb.Vert(new Vector3(p.x, ym, p.y), nn, Vector2.zero, col);
                mb.Quad(a, b, cc, d);
                var bn = (nn + Vector3.up).normalized;
                int e = mb.Vert(new Vector3(p.x, ym, p.y), bn, Vector2.zero, col),
                    f = mb.Vert(new Vector3(q.x, ym, q.y), bn, Vector2.zero, col);
                int g = mb.Vert(new Vector3(qi.x, y1, qi.y), bn, Vector2.zero, topC),
                    h = mb.Vert(new Vector3(pi.x, y1, pi.y), bn, Vector2.zero, topC);
                mb.Quad(e, f, g, h);
            }
        }

        /// <summary>Ponds: no dirt where nobody can see or reach it, behind and under the rock steps and in the top band of
        /// wall under the overhanging corner stones. Deterministic (built from the spec), so every peer agrees.</summary>
        void MaskPondHidden()
        {
            var s = spec.size;
            float top = glassBottom + s.y, hx = s.x * 0.5f - 0.035f, hz = s.z * 0.5f - 0.035f, R = pondR;
            bool Hidden(Vector3 tl)
            {
                foreach (var b in pondSteps)
                {
                    var e = b;
                    e.Expand(0.07f);
                    if (e.Contains(tl)) return true;
                }
                if (R > 0.05f && tl.y > top - 0.12f)
                {
                    // the three rounded corners (+x+z, +x-z, -x-z): outside the arc = under the rock
                    foreach (var cn in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
                    {
                        var cc = new Vector2(cn.x * (hx - R), cn.y * (hz - R));
                        if ((tl.x - cc.x) * cn.x > 0 && (tl.z - cc.y) * cn.y > 0
                            && new Vector2(tl.x - cc.x, tl.z - cc.y).magnitude > R + 0.01f)
                            return true;
                    }
                }
                return false;
            }
            for (int i = 0; i < 4; i++)
            {
                if (panes[i] == null) continue;
                var pt = panes[i].transform;
                var lp = pt.localPosition;
                var lr = pt.localRotation;
                panes[i].MaskOut(p => Hidden(lr * p + lp));
            }
            if (gravel != null)
            {
                var gt = gravel.transform;
                var lp = gt.localPosition;
                var lr = gt.localRotation;
                gravel.MaskOut(p =>
                {
                    var tl = lr * p + lp;
                    foreach (var b in pondSteps)
                    {
                        var e = b;
                        e.Expand(0.07f);
                        e.size = new Vector3(e.size.x, 10f, e.size.z);
                        if (e.Contains(tl)) return true;
                    }
                    return false;
                });
            }
        }

        BoxCollider pondBlocker;
        float pondEdgeTop;
        /// <summary>The local player is down in this (pond) basin.</summary>
        public bool LocalInPond { get; private set; }
        /// <summary>The local player is standing inside this tank (not a pond: that's LocalInPond).</summary>
        public bool LocalInTank { get; private set; }

        /// <summary>Climbing into a tank: is the local player's body inside the glass?</summary>
        void UpdateLocalInTank()
        {
            var pc = PlayerController.I;
            // (in a giant tank you swim: World.TinyTank)
            if (pc == null || spec.Pond || Giant || pc.TinyS < 0.99f) { LocalInTank = false; return; }
            var lp = transform.InverseTransformPoint(pc.transform.position);
            var s = spec.size;
            LocalInTank = Mathf.Abs(lp.x) < s.x * 0.5f && Mathf.Abs(lp.z) < s.z * 0.5f && lp.y > glassBottom - 0.15f
                && lp.y < glassBottom + s.y * 0.85f;
        }

        /// <summary>With water in the pond an invisible wall keeps the local player out; once it's drained they can
        /// climb in (and the wall stays off until they're back out and clear of the edge).</summary>
        void UpdatePondBlocker()
        {
            if (pondBlocker == null) return;
            var pc = PlayerController.I;
            if (pc != null)
            {
                var lp = transform.InverseTransformPoint(pc.transform.position);
                var s = spec.size;
                bool inInner = Mathf.Abs(lp.x) < s.x * 0.5f && Mathf.Abs(lp.z) < s.z * 0.5f && lp.y < pondEdgeTop - 0.15f;
                bool nearEdge = Mathf.Abs(lp.x) < s.x * 0.5f + 0.5f && Mathf.Abs(lp.z) < s.z * 0.5f + 0.5f && lp.y < pondEdgeTop + 0.4f;
                if (!LocalInPond && inInner) LocalInPond = true;
                else if (LocalInPond && !nearEdge) LocalInPond = false;
            }
            bool on = level > 0.2f && !LocalInPond;
            if (pondBlocker.enabled != on) pondBlocker.enabled = on;
        }

        /// <summary>Floating lily pads (some with a flower) for ponds.</summary>
        void BuildLilies(Vector3 s, System.Random rng)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(s.x * s.z * 1.6f), 3, 12);
            lilies = new Transform[n];
            lilyYaw = new float[n];
            for (int i = 0; i < n; i++)
            {
                var mb = new MB();
                float r = 0.07f + (float)rng.NextDouble() * 0.07f;
                var pts = new List<Vector3>();
                for (int k = 0; k <= 20; k++)
                {
                    float a = 0.35f + k / 20f * (Mathf.PI * 2f - 0.7f); // a notch cut out of the pad
                    pts.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                }
                pts.Add(Vector3.zero);
                mb.FlatFan(pts, new Vector3(0, 0.002f, 0), C("5aa040"), C("3a7a30"), Vector3.up);
                if (rng.NextDouble() < 0.35)
                {
                    Color32 petal = rng.NextDouble() < 0.5 ? C("ffc0d8") : C("fff4f8");
                    for (int k = 0; k < 7; k++)
                    {
                        mb.Push(new Vector3(r * 0.2f, 0.012f, 0), Quaternion.Euler(-35, k * 360f / 7f, 0));
                        mb.Sphere(new Vector3(0, 0, 0.022f), new Vector3(0.012f, 0.006f, 0.026f), petal, 4, 6);
                        mb.Pop();
                    }
                    mb.Sphere(new Vector3(r * 0.2f, 0.022f, 0), 0.011f, C("ffd040"), 4, 6);
                }
                var go = Mats.MakeObj("Lily" + i, mb.ToMesh("lily"), Mats.Vertex, transform, false);
                go.transform.localPosition = new Vector3(((float)rng.NextDouble() - 0.5f) * (s.x - 0.3f), glassBottom + s.y * 0.9f,
                    ((float)rng.NextDouble() - 0.5f) * (s.z - 0.3f));
                lilies[i] = go.transform;
                lilyYaw[i] = (float)rng.NextDouble() * 360f;
            }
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
                if (bubbleBuf[i].position.y > topW && bubbleBuf[i].remainingLifetime > 0)
                {
                    bubbleBuf[i].remainingLifetime = 0;
                    changed = true;
                }
            if (changed) bubbles.SetParticles(bubbleBuf, n);
        }

        /// <summary>A spot in front of the front glass, `dist` real metres away from it (side -0.5..0.5 along the pane), at floor
        /// level.</summary>
        public Vector3 FrontPoint(float side, float dist) =>
            transform.TransformPoint(new Vector3(side * spec.size.x, 0, spec.size.z * 0.5f + dist / K));

        public Vector3 LocalToWorld(Vector3 p) => transform.TransformPoint(p);
        public Vector3 WorldToLocal(Vector3 p) => transform.InverseTransformPoint(p);

        public bool InsideWater(Vector3 world, float margin = 0f)
        {
            Vector3 l = WorldToLocal(world);
            var s = spec.size;
            return Mathf.Abs(l.x) < s.x * 0.5f - margin && Mathf.Abs(l.z) < s.z * 0.5f - margin && l.y > glassBottom
                && l.y < WaterTopLocal - margin;
        }

        public bool InsideTank(Vector3 world, float margin = 0f)
        {
            Vector3 l = WorldToLocal(world);
            var s = spec.size;
            return Mathf.Abs(l.x) < s.x * 0.5f - margin && Mathf.Abs(l.z) < s.z * 0.5f - margin && l.y > glassBottom
                && l.y < glassBottom + s.y + 0.1f;
        }

        /// <summary>(layer 0 = the inside: a sculpted wall stands in front of the back glass and counts instead of it)</summary>
        public float AvgGlassAbsClean(int layer)
        {
            float t = 0;
            int n = 0;
            for (int i = 0; i < panes.Length; i++)
            {
                var p = layer == 0 && i == 1 && backDirt != null ? backDirt : panes[i];
                if (p != null) { t += p.LayerAbsClean01(layer); n++; }
            }
            return n > 0 ? t / n : 1;
        }

        /// <summary>Cleaning progress of one glass layer, weighted by how dirty each pane started
        /// (a pane that never had dirt, like the back pane's outside, doesn't count as "already done").</summary>
        public float AvgGlassClean(int layer)
        {
            long init = 0, left = 0;
            foreach (var p in panes) if (p != null)
            {
                init += p.layerInit[layer];
                left += System.Math.Min(p.layerSum[layer], p.layerInit[layer]);
            }
            if (layer == 0 && backDirt != null)
            {
                init += backDirt.layerInit[0];
                left += System.Math.Min(backDirt.layerSum[0], backDirt.layerInit[0]);
            }
            return init <= 0 ? 1f : 1f - (float)left / init;
        }
    }
}
