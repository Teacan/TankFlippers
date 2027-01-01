using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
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
        /// <summary>The top of what the tank stands on (0 = it stands on the floor).</summary>
        public float StandTop => spec.stand == 0 || spec.Pond ? 0 : spec.standHeight;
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
        /// <summary>The hollow in the rock it stands in (null = it stands in a room, as tanks do).</summary>
        public TankSlot bay;
        /// <summary>There is rock round it, and glass only where the window is.</summary>
        public bool Walled => bay != null && bay.glass != null;
        /// <summary>There is rock in it as well (the tanks in the mountain; the pens of the nursery are clear inside).</summary>
        public bool Rocky => Walled && bay.solid != null;

        /// <summary>Into the rock with it: the rock takes the place of the frame and of every pane but the front, and what is behind
        /// stone never gets dirty. (Before any dirt is put on it.)</summary>
        public void Sink(TankSlot b)
        {
            bay = b;
            if (!Walled) return;
            var place = transform.parent;
            foreach (Transform t in transform)
                if (t.name == "Frame") t.GetComponent<MeshRenderer>().enabled = false;
            for (int i = 1; i < 4; i++) panes[i].GetComponent<MeshRenderer>().enabled = false;
            var g = panes[0].transform;
            if (!Rocky) return;
            panes[0].MaskOut(p => !b.glass(place.InverseTransformPoint(g.TransformPoint(p))));
            var bed = gravel.transform;
            gravel.MaskOut(p => b.solid(place.InverseTransformPoint(bed.TransformPoint(new Vector3(p.x, baseY + 0.02f, p.z)))));
        }

        /// <summary>How far these feet are from where one gets into it at full size: the gallery round its rim, or the keepers' door (more
        /// than a kilometre: not there at all).</summary>
        public float ToRim(Vector3 feet)
        {
            if (bay == null) return feet.y < RimWorld - 1.6f || feet.y > RimWorld + 1.6f ? 9999f : DistTo(feet);
            var d = feet - Hatch;
            return Mathf.Abs(d.y) > 1.6f ? 9999f : new Vector2(d.x, d.z).magnitude;
        }

        /// <summary>Before the keepers' door.</summary>
        public Vector3 Hatch => transform.parent.TransformPoint(bay.hatch);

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
                // (the rock round it is uneven)
                float rock = Rocky ? 1.7f / K : Walled ? 0.24f : 0;
                Vector3 s = new Vector3(spec.size.x - 0.12f - rock, Mathf.Max(0.01f, top - baseY - 0.02f - rock * 0.4f),
                    spec.size.z - 0.1f - backInset - rock);
                c.y -= rock * 0.2f;
                c.z = backInset * 0.5f;
                if (spec.Pen)
                {
                    // (the corals stand at the back, and up at the glass there is more to see of them)
                    s.z -= 0.6f;
                    c.z += 0.3f;
                }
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
                BuildFrame(s, sh, rim);
                // top rim colliders (so you can't walk through) are covered by glass colliders
            }

            BuildSubstrate(s);

            // ------------------------------------------------ backdrop
            BuildBackdrop();

            BuildWaterBody(s);

            BuildPanes(s, pond);

            PlaceSlots(s, pond);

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
            TankLines.Home(this);
        }

        /// <summary>Bottom and top rims, corner posts.</summary>
        void BuildFrame(Vector3 s, float sh, float rim)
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
            else
                for (int i = 0; i < 4; i++) Seam(mb, new Vector2((i % 2 == 0 ? -1 : 1) * (s.x * 0.5f + 0.006f),
                    (i < 2 ? -1 : 1) * (s.z * 0.5f + 0.006f)));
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
        }

        /// <summary>A rimless tank has no posts: at its corners you see the edges of the panes, green like all thick glass.</summary>
        void Seam(MB mb, Vector2 p) => mb.Box(new Vector3(p.x, glassBottom + spec.size.y * 0.5f, p.y),
            new Vector3(0.0085f, spec.size.y, 0.0085f), C("9fd2c8"));

        void BuildSubstrate(Vector3 s)
        {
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
                else if (shaped)
                {
                    var hull = new MB();
                    TankShape.Prism(hull, TankShape.Offset(outline, -0.005f), glassBottom, glassBottom + baseH, Color.white, Color.white);
                    var bed = g.AddComponent<MeshCollider>();
                    bed.sharedMesh = hull.ToMesh("bedhull");
                    bed.convex = true;
                    substrateCol = bed;
                }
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
                if (shaped)
                {
                    var plan = new BedShape(outline, s);
                    gravel.mapper = w =>
                    {
                        var p = g.transform.InverseTransformPoint(w);
                        var q = plan.Fold(new Vector2(p.x, p.z));
                        return new Vector3(q.x, p.y, q.y);
                    };
                }
                gravel.Setup(g.GetComponent<MeshRenderer>(), new Vector3(-s.x * 0.5f, glassBottom - 0.01f, -s.z * 0.5f),
                    new Vector3(s.x, reach, s.z),
                    Mathf.Clamp(Mathf.RoundToInt(s.x * 70), 16, 128), 1, Mathf.Clamp(Mathf.RoundToInt(s.z * 70), 12, 96));
                g.layer = Layers.Prop;
                Growth(growth, sway);
                if (Viv) BuildPoolBed();
                if ((spec.substrate & 64) != 0) ApplyGravelOut(1f);
            }
        }

        void BuildWaterBody(Vector3 s)
        {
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
        }

        void BuildPanes(Vector3 s, bool pond)
        {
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
                    // (the panes meet at the corner: each is as much wider than the box as it stands off it)
                    var mb = new MB();
                    float qz = pond ? -t / 2 + 0.0015f : 0, x1 = pond ? pw / 2 : (pw + t) / 2;
                    var qn = pond ? Vector3.back : Vector3.forward;
                    int a = mb.Vert(new Vector3(-x1, -ph / 2, qz), qn, new Vector2(0, 0), new Color32(255, 255, 255, 255));
                    float us = pond ? pw * 2f : 1f, vs = pond ? ph * 2f : 1f; // liner texture tiles, glass uses 0..1
                    int b = mb.Vert(new Vector3(x1, -ph / 2, qz), qn, new Vector2(us, 0), new Color32(255, 255, 255, 255));
                    int c = mb.Vert(new Vector3(x1, ph / 2, qz), qn, new Vector2(us, vs), new Color32(255, 255, 255, 255));
                    int d = mb.Vert(new Vector3(-x1, ph / 2, qz), qn, new Vector2(0, vs), new Color32(255, 255, 255, 255));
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
        }

        /// <summary>Where the filter, heater, light and the rest sit.</summary>
        void PlaceSlots(Vector3 s, bool pond)
        {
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
            else if (spec.Pen)
            {
                // a piece of the lagoon
                waterMat.SetColor(Mats._ShallowColor, new Color(0.30f, 0.84f, 0.86f, 0.30f));
                waterMat.SetColor(Mats._DeepColor, new Color(0.03f, 0.47f, 0.66f, 0.74f));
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
            waterMat.SetFloat("_Density", (spec.Pond ? 1.6f : spec.Pen ? 0.34f : 1.25f) / K);
            waterMat.SetFloat("_Clear", spec.Pond || Giant || spec.Pen ? 0f : 1f);
            if (spec.Pen && !waveSet)
            {
                waveSet = true;
                waterMat.SetFloat("_WaveAmp", 0.012f);
                waterMat.SetFloat("_WaveFreq", 3f);
                waterMat.SetFloat("_Unit", 4f);
                waterMat.SetFloat("_Sea", 1f);
            }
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
                if (Walled) break; // (behind stone nothing gets dirty)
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
