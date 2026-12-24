using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public class RoomStyle
    {
        public Color wallA = Mats.Hex("e8d8c0"), wallB = Mats.Hex("d8c4a8");
        public int wallPattern = 0;
        public Color floorA = Mats.Hex("a87850"), floorB = Mats.Hex("6a4a30");
        public int floorType = 0; // 0 planks, 1 tiles, 2 concrete, 3 carpet, 4 checker
        public Color ceiling = Mats.Hex("f4f0ea");
        public Color trim = Mats.Hex("f4f0ea");
        public float height = 2.8f;
        public bool ceilingOn = true;
        /// <summary>Lower-wall finish: -1 auto (painted panelling under a chair rail for the homely wallpapers 0-2),
        /// 0 none, 1 panelling, 2 chair rail only.</summary>
        public int wainscot = -1;
        public ExtStyle ext;   // null = no exterior (an inner room or a backdrop)
        /// <summary>Shop only: a bought wallpaper / floor instead of the patterns above (see ShopLooks).</summary>
        public ShopLook wallLook, floorLook;
    }

    /// <summary>Environment building blocks: rooms, furniture, set dressing.</summary>
    public static class EnvArt
    {
        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));

        // ------------------------------------------------------------------ rooms
        /// <summary>Builds an axis-aligned room (min..max in local XZ). Openings: list of (wallIndex 0=+z,1=-z,2=-x,3=+x, center offset,
        /// width, height, bottom).</summary>
        public static GameObject Room(Transform parent, Vector3 min, Vector3 max, RoomStyle st, List<Vector4> openings = null,
            List<Vector4> windows = null)
        {
            var root = new GameObject("Room");
            root.transform.SetParent(parent, false);
            float h = st.height;
            // floor
            Texture2D ft;
            switch (st.floorType)
            {
                case 1: ft = Tex.Tiles(st.floorA, st.floorB, Mats.Hex("c8c8c0"), 4, false); break;
                case 2: ft = Tex.Noisy(st.floorA, st.floorB, 3f, 7, "concrete"); break;
                case 3: ft = Tex.Noisy(st.floorA, st.floorB, 22f, 2, "carpet"); break;
                case 4: ft = Tex.Tiles(st.floorA, st.floorB, Mats.Hex("888888"), 4, true); break;
                default: ft = Tex.Planks(st.floorA, st.floorB, 3); break;
            }
            var fl = st.floorLook;
            if (fl != null) ft = LookTex.Get(fl, 1024);
            var size = max - min;
            {
                var mb = new MB();
                mb.Box(new Vector3((min.x + max.x) * 0.5f, -0.05f, (min.z + max.z) * 0.5f), new Vector3(size.x, 0.1f, size.z),
                    new Color32(255, 255, 255, 255));
                var fm = fl != null ? Mats.Toon(Color.white, ft, false, 0.12f, fl.gloss, "look")
                    : Mats.Toon(Color.white, ft, false, 0.12f, st.floorType == 1 || st.floorType == 4 ? 0.2f
                        : 0.05f, "floor" + st.floorType + ColorUtility.ToHtmlStringRGB(st.floorA));
                var go = Mats.MakeObj("Floor", mb.ToMesh("floor"), fm, root.transform);
                // world-scaled UVs: box UVs are in meters already
                fm.SetTextureScale(Mats._BaseMap, Vector2.one * (fl != null ? 1f / fl.tile : 1.3f));
                Mats.Behind(fm, 20);
                go.AddComponent<BoxCollider>();
            }
            // ceiling
            if (st.ceilingOn)
            {
                var mb = new MB();
                mb.Box(new Vector3((min.x + max.x) * 0.5f, h + 0.05f, (min.z + max.z) * 0.5f), new Vector3(size.x, 0.1f, size.z),
                    (Color32)st.ceiling);
                var go = Mats.MakeObj("Ceiling", mb.ToMesh("ceil"), Mats.Vertex, root.transform, false);
                go.GetComponent<MeshRenderer>().receiveShadows = false;
                go.AddComponent<BoxCollider>();
            }
            // walls
            var wl = st.wallLook;
            var wt = wl != null ? LookTex.Get(wl, 1024) : Tex.Wallpaper(st.wallA, st.wallB, st.wallPattern, 1);
            // (what stands behind them isn't drawn: Sight)
            var trimMb = new MB();
            var solid = root.AddComponent<RoomWalls>();
            solid.roof = st.ceilingOn;
            solid.min = min;
            solid.max = new Vector3(max.x, min.y + h, max.z);
            if (st.ceilingOn)
                solid.sides.Add(new RoomWalls.Side { a = new Vector3(min.x, h, min.z), dir = Vector3.right, up = Vector3.forward,
                    len = size.x, top = size.z, holes = new Vector4[0] });
            for (int w = 0; w < 4; w++)
            {
                // wall line
                Vector3 a, b;
                Vector3 inward;
                switch (w)
                {
                    case 0:
                        a = new Vector3(min.x, 0, max.z);
                        b = new Vector3(max.x, 0, max.z);
                        inward = Vector3.back;
                        break;
                    case 1:
                        a = new Vector3(max.x, 0, min.z);
                        b = new Vector3(min.x, 0, min.z);
                        inward = Vector3.forward;
                        break;
                    case 2:
                        a = new Vector3(min.x, 0, min.z);
                        b = new Vector3(min.x, 0, max.z);
                        inward = Vector3.right;
                        break;
                    default:
                        a = new Vector3(max.x, 0, max.z);
                        b = new Vector3(max.x, 0, min.z);
                        inward = Vector3.left;
                        break;
                }
                float len = Vector3.Distance(a, b);
                Vector3 dir = (b - a).normalized;
                // gather openings on this wall as [start,end,bottom,top]
                var holes = new List<Vector4>();
                if (openings != null) foreach (var o in openings)
                    if ((int)o.x == w) holes.Add(new Vector4(len * 0.5f + o.y - o.z * 0.5f, len * 0.5f + o.y + o.z * 0.5f, 0, o.w));
                if (windows != null) foreach (var o in windows)
                    if ((int)o.x == w)
                        holes.Add(new Vector4(len * 0.5f + o.y - o.z * 0.5f, len * 0.5f + o.y + o.z * 0.5f, 0.9f, 0.9f + o.w));
                holes.Sort((p, q) => p.x.CompareTo(q.x));
                solid.sides.Add(new RoomWalls.Side { a = a, dir = dir, up = Vector3.up, len = len, top = h, low = -3f,
                    holes = holes.ToArray() });
                var mb = new MB();
                float cur = 0;
                const float T = 0.12f;
                // the walls run up into the ceiling slab: no seam or light gap along the top edge
                float wallTop = st.ceilingOn ? h + 0.1f : h;
                Vector3 off = -inward * T * 0.5f;
                System.Action<float, float, float, float> seg = (s0, s1, y0, y1) =>
                {
                    if (s1 - s0 < 0.001f || y1 - y0 < 0.001f) return;
                    // the +z / -z walls run on over the corners so the outside corner is closed too
                    if (w < 2)
                    {
                        if (s0 <= 0.0001f) s0 = -T;
                        if (s1 >= len - 0.0001f) s1 = len + T;
                    }
                    Vector3 c = a + dir * ((s0 + s1) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f) + off;
                    Vector3 sz = new Vector3(Mathf.Abs(dir.x) * (s1 - s0) + Mathf.Abs(inward.x) * T, y1 - y0,
                        Mathf.Abs(dir.z) * (s1 - s0) + Mathf.Abs(inward.z) * T);
                    mb.Box(c, sz, new Color32(255, 255, 255, 255));
                };
                foreach (var hole in holes)
                {
                    seg(cur, hole.x, 0, wallTop);
                    seg(hole.x, hole.y, 0, hole.z);          // below (windows)
                    seg(hole.x, hole.y, hole.w, wallTop);    // above
                    // frame trim around the hole
                    Vector3 hc = a + dir * ((hole.x + hole.y) * 0.5f);
                    Color32 tc = (Color32)st.trim;
                    trimMb.Box(hc + Vector3.up * hole.w + inward * 0.01f,
                        new Vector3(Mathf.Abs(dir.x) * (hole.y - hole.x + 0.12f) + Mathf.Abs(inward.x) * (T + 0.04f), 0.07f,
                            Mathf.Abs(dir.z) * (hole.y - hole.x + 0.12f) + Mathf.Abs(inward.z) * (T + 0.04f)), tc);
                    if (hole.z > 0.01f)
                        trimMb.Box(hc + Vector3.up * hole.z + inward * 0.02f,
                            new Vector3(Mathf.Abs(dir.x) * (hole.y - hole.x + 0.12f) + Mathf.Abs(inward.x) * (T + 0.1f), 0.05f,
                                Mathf.Abs(dir.z) * (hole.y - hole.x + 0.12f) + Mathf.Abs(inward.z) * (T + 0.1f)), tc);
                    for (int k = 0; k < 2; k++)
                    {
                        float sx = k == 0 ? hole.x - 0.03f : hole.y + 0.03f;
                        Vector3 pc = a + dir * sx + Vector3.up * ((hole.z + hole.w) * 0.5f) + inward * 0.01f;
                        trimMb.Box(pc, new Vector3(Mathf.Abs(dir.x) * 0.06f + Mathf.Abs(inward.x) * (T + 0.04f), hole.w - hole.z,
                            Mathf.Abs(dir.z) * 0.06f + Mathf.Abs(inward.z) * (T + 0.04f)), tc);
                    }
                    cur = hole.y;
                }
                seg(cur, len, 0, wallTop);
                // the pattern runs on along the whole wall (box UVs would start again beside every window)
                for (int i = 0; i < mb.V.Count; i++) if (Mathf.Abs(Vector3.Dot(mb.N[i], inward)) > 0.9f)
                    mb.UV[i] = new Vector2(Vector3.Dot(mb.V[i] - a, dir), mb.V[i].y);
                var wm = Mats.Toon(Color.white, wt, false, 0.1f, wl != null ? wl.gloss
                    : 0f, "wall" + st.wallPattern + ColorUtility.ToHtmlStringRGB(st.wallA) + "_" + w);
                wm.SetTextureScale(Mats._BaseMap, Vector2.one * (wl != null ? 1f / wl.tile : 1.1f));
                // (walls of two rooms share planes at the corners and in doorways)
                Mats.Behind(wm, 4 + w + 4 * ((st.wallPattern + (int)(st.wallA.r * 255f) + (int)(st.wallA.b * 255f)) % 3));
                var go = Mats.MakeObj("Wall" + w, mb.ToMesh("wall"), wm, root.transform, false);
                // colliders per wall piece: use a mesh collider (static)
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                // ---- trim along the inner face: skirting, chair rail / panelling, crown moulding
                // a box running [s0,s1] along the wall, y0..y1 high, sticking d out of the wall face
                void Run(float s0, float s1, float y0, float y1, float d, Color32 col)
                {
                    if (s1 - s0 < 0.01f) return;
                    var cc = a + dir * ((s0 + s1) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f) + inward * (d * 0.5f - 0.004f);
                    trimMb.Box(cc, new Vector3(Mathf.Abs(dir.x) * (s1 - s0) + Mathf.Abs(inward.x) * (d + 0.008f), y1 - y0,
                        Mathf.Abs(dir.z) * (s1 - s0) + Mathf.Abs(inward.z) * (d + 0.008f)), col);
                }
                // a slope from height y0 (d0 out of the wall) to y1 (d1 out): a lip with a soft edge gets no ink line, a stack
                // of thin steps got four that broke into dashes a few metres away
                void Slope(float s0, float s1, float y0, float d0, float y1, float d1, Color32 col)
                {
                    if (s1 - s0 < 0.01f) return;
                    Vector3 P(float s, float y, float d) => a + dir * s + Vector3.up * y + inward * d;
                    trimMb.QuadFace(P(s1, y0, d0), P(s0, y0, d0), P(s0, y1, d1), P(s1, y1, d1), col);
                }
                // the stretches of this wall that no opening cuts between heights y0 and y1
                List<Vector2> Spans(float y0, float y1)
                {
                    var r = new List<Vector2>();
                    float c0 = 0;
                    foreach (var ho in holes)
                    {
                        if (ho.z >= y1 || ho.w <= y0) continue;
                        float hs = ho.x - 0.1f, he = ho.y + 0.1f; // stop at the casing
                        if (hs > c0) r.Add(new Vector2(c0, hs));
                        c0 = Mathf.Max(c0, he);
                    }
                    if (len > c0) r.Add(new Vector2(c0, len));
                    return r;
                }
                Color32 trimC = (Color32)st.trim, trimD = Mats.Shade(trimC, 0.86f);
                // skirting: a tall board with a sloped cap
                foreach (var sp in Spans(0, 0.16f))
                {
                    Run(sp.x, sp.y, 0f, 0.142f, 0.024f, trimC);
                    Slope(sp.x, sp.y, 0.142f, 0.024f, 0.168f, 0f, Mats.Shade(trimC, 1.06f));
                }
                // lower wall: painted panelling under a chair rail (house rooms), or just the rail
                int wain = st.wainscot >= 0 ? st.wainscot : (st.wallPattern <= 2 && st.floorType != 2 && h < 3.6f ? 1 : 0);
                if (wain > 0)
                {
                    Color32 paint = (Color32)Color.Lerp(st.wallB, st.trim, 0.35f) , paintD = Mats.Shade(paint, 0.9f);
                    foreach (var sp in Spans(0.17f, 0.86f))
                    {
                        if (wain == 1)
                        {
                            Run(sp.x, sp.y, 0.165f, 0.8f, 0.012f, paint);
                            // raised panels, about 0.7 m wide, evenly spread over the stretch
                            float L = sp.y - sp.x;
                            int n = Mathf.Max(1, Mathf.RoundToInt(L / 0.75f));
                            float pw = L / n;
                            if (pw > 0.3f)
                                for (int k = 0; k < n; k++)
                                {
                                    float p0 = sp.x + k * pw + 0.09f, p1 = sp.x + (k + 1) * pw - 0.09f;
                                    Run(p0, p1, 0.27f, 0.3f, 0.02f, paintD);   // frame: bottom
                                    Run(p0, p1, 0.67f, 0.7f, 0.02f, paintD);   // top
                                    Run(p0, p0 + 0.03f, 0.27f, 0.7f, 0.02f, paintD);
                                    Run(p1 - 0.03f, p1, 0.27f, 0.7f, 0.02f, paintD);
                                }
                        }
                        // chair rail
                        Slope(sp.x, sp.y, 0.78f, 0.01f, 0.803f, 0.03f, trimD);
                        Run(sp.x, sp.y, 0.803f, 0.84f, 0.03f, trimC);
                        Slope(sp.x, sp.y, 0.84f, 0.03f, 0.866f, 0f, trimC);
                    }
                }
                // crown moulding: a board in the ceiling's colour where wall meets ceiling, sloping back to the wall below
                if (st.ceilingOn)
                {
                    Color32 crown = Mats.Shade((Color32)st.ceiling, 0.97f), crownD = Mats.Shade((Color32)st.ceiling, 0.88f);
                    foreach (var sp in Spans(h - 0.16f, h))
                    {
                        Run(sp.x - 0.004f, sp.y + 0.004f, h - 0.09f, h, 0.07f, crown);
                        Slope(sp.x, sp.y, h - 0.15f, 0f, h - 0.09f, 0.07f, crownD);
                    }
                }
            }
            // window glass panes
            if (windows != null)
            {
                foreach (var o in windows)
                {
                    int w = (int)o.x;
                    Vector3 a, b;
                    Vector3 inward;
                    switch (w)
                    {
                        case 0:
                            a = new Vector3(min.x, 0, max.z);
                            b = new Vector3(max.x, 0, max.z);
                            inward = Vector3.back;
                            break;
                        case 1:
                            a = new Vector3(max.x, 0, min.z);
                            b = new Vector3(min.x, 0, min.z);
                            inward = Vector3.forward;
                            break;
                        case 2:
                            a = new Vector3(min.x, 0, min.z);
                            b = new Vector3(min.x, 0, max.z);
                            inward = Vector3.right;
                            break;
                        default:
                            a = new Vector3(max.x, 0, max.z);
                            b = new Vector3(max.x, 0, min.z);
                            inward = Vector3.left;
                            break;
                    }
                    float len = Vector3.Distance(a, b);
                    Vector3 dir = (b - a).normalized;
                    Vector3 c = a + dir * (len * 0.5f + o.y) + Vector3.up * (0.9f + o.w * 0.5f) - inward * 0.06f;
                    // mullions
                    trimMb.Box(c, new Vector3(Mathf.Abs(dir.x) * o.z + Mathf.Abs(inward.x) * 0.04f, 0.04f,
                        Mathf.Abs(dir.z) * o.z + Mathf.Abs(inward.z) * 0.04f), (Color32)st.trim);
                    trimMb.Box(c, new Vector3(Mathf.Abs(dir.x) * 0.04f + Mathf.Abs(inward.x) * 0.04f, o.w,
                        Mathf.Abs(dir.z) * 0.04f + Mathf.Abs(inward.z) * 0.04f), (Color32)st.trim);
                    var pane = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.Destroy(pane.GetComponent<Collider>());
                    pane.name = "WindowGlass";
                    // room-local: the room may stand anywhere (job houses are built round the town, the town round a job)
                    pane.transform.SetParent(root.transform, false);
                    pane.transform.localPosition = c;
                    pane.transform.localRotation = Quaternion.LookRotation(-inward);
                    pane.transform.localScale = new Vector3(o.z, o.w, 1);
                    var gm = Mats.Glass();
                    gm.SetColor("_Tint", new Color(0.7f, 0.9f, 1f, 0.12f));
                    pane.GetComponent<MeshRenderer>().sharedMaterial = gm;
                    // invisible collider so players don't fall out
                    var col = new GameObject("WindowCol");
                    col.transform.SetParent(root.transform, false);
                    col.transform.localPosition = c;
                    col.transform.localRotation = pane.transform.localRotation;
                    col.AddComponent<BoxCollider>().size = new Vector3(o.z, o.w, 0.1f);
                }
            }
            Mats.MakeObj("Trim", trimMb.ToMesh("trim"), Mats.VertexBack(1), root.transform);
            if (st.ext != null) HouseArt.Exterior(root.transform, min, max, h, st.ext, openings, windows);
            var kept = root.AddComponent<RoomPlan>();
            kept.min = min;
            kept.max = max;
            kept.openings = openings;
            kept.windows = windows;
            return root;
        }

        /// <summary>What a room was built from (to repaint it later).</summary>
        class RoomPlan : MonoBehaviour { public Vector3 min, max; public List<Vector4> openings, windows; }

        /// <summary>New wallpaper, floor and trim colour for a room that stands: built once more out of sight, and the standing
        /// room takes over its materials and mouldings (colliders, windows and the outside stay).</summary>
        public static void Repaint(GameObject room, RoomStyle st, System.Action change)
        {
            var plan = room.GetComponent<RoomPlan>();
            if (plan == null) return;
            change();
            var hide = new GameObject("Repaint");
            hide.SetActive(false);
            var ext = st.ext;
            st.ext = null;
            GameObject tmp;
            try { tmp = Room(hide.transform, plan.min, plan.max, st, plan.openings, plan.windows); }
            finally { st.ext = ext; }
            foreach (var part in new[] { "Floor", "Wall0", "Wall1", "Wall2", "Wall3", "Trim" })
            {
                var a = room.transform.Find(part);
                var b = tmp.transform.Find(part);
                if (a == null || b == null) continue;
                a.GetComponent<MeshRenderer>().sharedMaterial = b.GetComponent<MeshRenderer>().sharedMaterial;
                if (part == "Trim") a.GetComponent<MeshFilter>().sharedMesh = b.GetComponent<MeshFilter>().sharedMesh;
            }
            Object.Destroy(hide);
        }

        public static GameObject Obj(string name, MB mb, Transform parent, Vector3 pos, float yaw, bool collider = true,
            Material mat = null)
        {
            var go = Mats.MakeObj(name, mb.ToMesh(name), mat ?? Mats.Vertex, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (collider)
            {
                var b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
                var bc = go.AddComponent<BoxCollider>();
                bc.center = b.center;
                bc.size = b.size;
            }
            return go;
        }

        // ------------------------------------------------------------------ furniture (origin bottom centre, front = +Z)
        public static MB Sofa(Color32 fabric, float width = 2f)
        {
            var mb = new MB();
            Color32 f2 = Mats.Shade(fabric, 1.12f);
            mb.RoundBox(new Vector3(0, 0.25f, 0), new Vector3(width, 0.3f, 0.9f), 0.06f, fabric, 2);
            mb.RoundBox(new Vector3(0, 0.6f, -0.35f), new Vector3(width, 0.6f, 0.22f), 0.08f, fabric, 2);
            mb.RoundBox(new Vector3(-width * 0.5f + 0.1f, 0.45f, 0), new Vector3(0.2f, 0.45f, 0.9f), 0.08f, fabric, 2);
            mb.RoundBox(new Vector3(width * 0.5f - 0.1f, 0.45f, 0), new Vector3(0.2f, 0.45f, 0.9f), 0.08f, fabric, 2);
            int n = Mathf.Max(2, Mathf.RoundToInt(width / 0.8f));
            float cw = (width - 0.4f) / n;
            for (int i = 0; i < n; i++)
            {
                float x = -width * 0.5f + 0.2f + cw * (i + 0.5f);
                mb.RoundBox(new Vector3(x, 0.45f, 0.05f), new Vector3(cw - 0.03f, 0.12f, 0.72f), 0.05f, f2, 2);
                mb.RoundBox(new Vector3(x, 0.68f, -0.2f), new Vector3(cw - 0.06f, 0.38f, 0.14f), 0.06f, f2, 2);
            }
            mb.RoundBox(new Vector3(-width * 0.3f, 0.62f, -0.05f), new Vector3(0.32f, 0.32f, 0.12f), 0.06f, C("f0d060"), 2);
            for (int i = 0; i < 4; i++)
                mb.Cylinder(new Vector3((i % 2 == 0 ? -1 : 1) * (width * 0.5f - 0.1f), 0, (i < 2 ? -1 : 1) * 0.35f), 0.1f, 0.03f, 0.02f, 8,
                    C("3a2a1a"));
            return mb;
        }

        public static MB Table(Vector3 size, Color32 wood, bool round = false)
        {
            var mb = new MB();
            if (round) mb.Cylinder(new Vector3(0, size.y - 0.04f, 0), 0.04f, size.x * 0.5f, size.x * 0.5f, 24, wood);
            else mb.RoundBox(new Vector3(0, size.y - 0.02f, 0), new Vector3(size.x, 0.04f, size.z), 0.012f, wood, 1);
            Color32 leg = Mats.Shade(wood, 0.8f);
            if (round)
            {
                mb.Cylinder(Vector3.zero, size.y - 0.04f, 0.04f, 0.04f, 10, leg);
                mb.Cylinder(Vector3.zero, 0.03f, size.x * 0.25f, size.x * 0.25f, 16, leg);
            }
            else
                for (int i = 0; i < 4; i++)
                    mb.Box(new Vector3((i % 2 == 0 ? -1 : 1) * (size.x * 0.5f - 0.05f), (size.y - 0.04f) * 0.5f,
                        (i < 2 ? -1 : 1) * (size.z * 0.5f - 0.05f)), new Vector3(0.05f, size.y - 0.04f, 0.05f), leg);
            return mb;
        }

        public static MB Shelf(Vector3 size, Color32 wood, int shelves, System.Random rng, bool books = true)
        {
            var mb = new MB();
            mb.Box(new Vector3(-size.x * 0.5f + 0.015f, size.y * 0.5f, 0), new Vector3(0.03f, size.y, size.z), wood);
            mb.Box(new Vector3(size.x * 0.5f - 0.015f, size.y * 0.5f, 0), new Vector3(0.03f, size.y, size.z), wood);
            mb.Box(new Vector3(0, size.y * 0.5f, -size.z * 0.5f + 0.01f), new Vector3(size.x, size.y, 0.02f), Mats.Shade(wood, 0.8f));
            for (int i = 0; i <= shelves; i++)
            {
                float y = 0.02f + i * (size.y - 0.04f) / shelves;
                mb.Box(new Vector3(0, y, 0), new Vector3(size.x, 0.03f, size.z), wood);
                if (i < shelves && books)
                {
                    float x = -size.x * 0.5f + 0.05f;
                    float sh = (size.y - 0.04f) / shelves;
                    while (x < size.x * 0.5f - 0.08f)
                    {
                        if (rng.NextDouble() < 0.15) { x += 0.08f; continue; }
                        float bw = 0.025f + (float)rng.NextDouble() * 0.03f, bh = sh * (0.55f + (float)rng.NextDouble() * 0.3f);
                        Color32 bc = Color.HSVToRGB((float)rng.NextDouble(), 0.5f, 0.6f + (float)rng.NextDouble() * 0.3f);
                        if (rng.NextDouble() < 0.12)
                        {
                            // a little pot or trinket instead
                            mb.Cylinder(new Vector3(x + 0.04f, y + 0.015f, 0), 0.08f, 0.035f, 0.04f, 10, bc);
                            mb.Sphere(new Vector3(x + 0.04f, y + 0.12f, 0), 0.05f, C("4a9a40"), 5, 8);
                            x += 0.1f;
                            continue;
                        }
                        mb.Box(new Vector3(x + bw * 0.5f, y + 0.015f + bh * 0.5f, 0.01f), new Vector3(bw, bh, size.z * 0.75f), bc);
                        x += bw + 0.003f;
                    }
                }
            }
            return mb;
        }

        /// <summary>Shop shelving stocked with fish-food cans, boxed gear and bottles.</summary>
        public static MB ProductShelf(Vector3 size, Color32 frame, int shelves, System.Random rng)
        {
            var mb = new MB();
            mb.Box(new Vector3(-size.x * 0.5f + 0.02f, size.y * 0.5f, 0), new Vector3(0.04f, size.y, size.z), frame);
            mb.Box(new Vector3(size.x * 0.5f - 0.02f, size.y * 0.5f, 0), new Vector3(0.04f, size.y, size.z), frame);
            mb.Box(new Vector3(0, size.y * 0.5f, -size.z * 0.5f + 0.01f), new Vector3(size.x, size.y, 0.02f), Mats.Shade(frame, 0.75f));
            // header board
            mb.Box(new Vector3(0, size.y + 0.12f, -size.z * 0.3f), new Vector3(size.x, 0.24f, 0.04f), Mats.Shade(frame, 1.15f));
            Color32[] brand = { C("ff6a3a"), C("2fb8e0"), C("ffd040"), C("40c070"), C("ff4fa0"), C("7a5cff"), C("f4f4f4") };
            for (int i = 0; i <= shelves; i++)
            {
                float y = 0.1f + i * (size.y - 0.14f) / shelves;
                mb.Box(new Vector3(0, y, 0), new Vector3(size.x - 0.04f, 0.03f, size.z), C("e8e8ec"));
                // price strip
                mb.Box(new Vector3(0, y - 0.005f, size.z * 0.5f), new Vector3(size.x - 0.04f, 0.05f, 0.012f), brand[i % brand.Length]);
                if (i == shelves) break;
                float sh = (size.y - 0.14f) / shelves;
                float x = -size.x * 0.5f + 0.08f;
                int kind = rng.Next(3);
                Color32 col = brand[rng.Next(brand.Length)];
                while (x < size.x * 0.5f - 0.12f)
                {
                    if (rng.NextDouble() < 0.18) { kind = rng.Next(3); col = brand[rng.Next(brand.Length)]; }
                    if (kind == 0)
                    {
                        // fish food cans: colored body, white label band, lid
                        float h = Mathf.Min(sh * 0.55f, 0.16f);
                        for (int z = 0; z < 2; z++)
                        {
                            var p = new Vector3(x + 0.045f, y + 0.015f, size.z * 0.18f - z * 0.13f);
                            mb.Cylinder(p, h, 0.04f, 0.04f, 10, col);
                            mb.Cylinder(p + new Vector3(0, h * 0.35f, 0), h * 0.3f, 0.0405f, 0.0405f, 10, C("fff8e8"));
                            mb.Cylinder(p + new Vector3(0, h, 0), 0.012f, 0.042f, 0.042f, 10, Mats.Shade(col, 0.7f));
                        }
                        x += 0.1f;
                    }
                    else if (kind == 1)
                    {
                        // boxed gear: box with a stripe and a little window
                        float bw = 0.16f + (float)rng.NextDouble() * 0.1f, bh = Mathf.Min(sh * 0.75f, 0.32f);
                        var p = new Vector3(x + bw * 0.5f, y + 0.015f + bh * 0.5f, 0.02f);
                        mb.Box(p, new Vector3(bw, bh, size.z * 0.7f), col);
                        mb.Box(p + new Vector3(0, bh * 0.25f, size.z * 0.35f + 0.002f), new Vector3(bw * 0.92f, bh * 0.18f, 0.004f),
                            C("fff8e8"));
                        mb.Box(p + new Vector3(0, -bh * 0.12f, size.z * 0.35f + 0.003f), new Vector3(bw * 0.5f, bh * 0.3f, 0.004f),
                            C("9fe0ff"));
                        x += bw + 0.02f;
                    }
                    else
                    {
                        // water conditioner bottles
                        float h = Mathf.Min(sh * 0.6f, 0.22f);
                        var p = new Vector3(x + 0.04f, y + 0.015f, 0.04f);
                        mb.Cylinder(p, h * 0.75f, 0.035f, 0.035f, 8, col);
                        mb.Cylinder(p + new Vector3(0, h * 0.75f, 0), h * 0.15f, 0.035f, 0.014f, 8, col);
                        mb.Cylinder(p + new Vector3(0, h * 0.9f, 0), h * 0.12f, 0.016f, 0.016f, 8, C("f4f4f4"));
                        mb.Box(p + new Vector3(0, h * 0.35f, 0.034f), new Vector3(0.05f, h * 0.3f, 0.004f), C("fff8e8"));
                        x += 0.085f;
                    }
                }
            }
            return mb;
        }

        /// <summary>Wall poster with a big cartoon fish.</summary>
        public static MB FishPoster(Vector2 size, Color32 bg, Color32 fish)
        {
            var mb = new MB();
            mb.Box(Vector3.zero, new Vector3(size.x + 0.04f, size.y + 0.04f, 0.015f), C("f4f4f4"));
            mb.Box(new Vector3(0, 0, 0.009f), new Vector3(size.x, size.y, 0.004f), bg);
            float r = Mathf.Min(size.x, size.y) * 0.28f;
            mb.Push(new Vector3(-size.x * 0.05f, size.y * 0.05f, 0.012f), Quaternion.identity, new Vector3(1.4f, 1f, 0.15f));
            mb.Sphere(Vector3.zero, r, fish, 6, 12);
            mb.Pop();
            mb.Push(new Vector3(r * 1.55f, size.y * 0.05f, 0.012f), Quaternion.Euler(0, 0, 45), new Vector3(1f, 1f, 0.15f));
            mb.Box(Vector3.zero, new Vector3(r * 0.7f, r * 0.7f, r), Mats.Shade(fish, 0.8f));
            mb.Pop();
            mb.Sphere(new Vector3(-r * 0.85f, size.y * 0.05f + r * 0.25f, 0.03f), r * 0.17f, C("ffffff"), 4, 8);
            mb.Sphere(new Vector3(-r * 0.88f, size.y * 0.05f + r * 0.25f, 0.045f), r * 0.08f, C("1a1a22"), 4, 8);
            for (int i = 0; i < 3; i++)
                mb.Sphere(new Vector3(-r * 1.4f - i * r * 0.15f, size.y * 0.15f + i * r * 0.45f, 0.015f), r * (0.08f + i * 0.03f),
                    C("e8f8ff"), 3, 6);
            mb.Box(new Vector3(0, -size.y * 0.36f, 0.012f), new Vector3(size.x * 0.8f, size.y * 0.1f, 0.004f), C("fff8e8"));
            return mb;
        }

        public static MB Lamp(Color32 shade, bool floor = true)
        {
            var mb = new MB();
            float h = floor ? 1.55f : 0.45f;
            mb.Cylinder(Vector3.zero, 0.03f, floor ? 0.16f : 0.09f, floor ? 0.16f : 0.08f, 16, C("2a2a2a"));
            mb.Cylinder(new Vector3(0, 0.03f, 0), h - 0.2f, 0.015f, 0.015f, 8, C("c0a060"));
            mb.Cylinder(new Vector3(0, h - 0.22f, 0), floor ? 0.28f : 0.18f, floor ? 0.22f : 0.13f, floor ? 0.14f : 0.08f, 20, shade,
                false);
            mb.Sphere(new Vector3(0, h - 0.15f, 0), 0.05f, G("fff0c0"), 5, 8);
            return mb;
        }

        public static MB PottedPlant(System.Random rng, float h = 0.9f, Color32? pot = null)
        {
            var mb = new MB();
            Color32 pc = pot ?? C("c8643a");
            mb.Cylinder(Vector3.zero, 0.28f, 0.14f, 0.18f, 16, pc);
            mb.Cylinder(new Vector3(0, 0.26f, 0), 0.02f, 0.17f, 0.17f, 16, C("3a2a1a"));
            int leaves = 14;
            for (int i = 0; i < leaves; i++)
            {
                float a = i / (float)leaves * Mathf.PI * 2 + (float)rng.NextDouble();
                Vector3 d = new Vector3(Mathf.Cos(a) * 0.5f, 1f, Mathf.Sin(a) * 0.5f).normalized;
                var stem = new List<Vector3> { new Vector3(0, 0.27f, 0), new Vector3(0, 0.27f, 0) + d * h * 0.4f };
                mb.Tube(stem, new List<float> { 0.01f, 0.008f }, 4, C("3a6a2a"), false);
                PropArt.Leaf(mb, stem[1], (d + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))).normalized, h * 0.45f, 0.09f,
                    Color32.Lerp(C("2a7a3a"), C("7acc5a"), (float)rng.NextDouble()));
            }
            return mb;
        }

        public static MB Rug(Vector2 size, Color32 a, Color32 b)
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0.006f, 0), new Vector3(size.x, 0.012f, size.y), 0.005f, a, 1);
            mb.Box(new Vector3(0, 0.013f, 0), new Vector3(size.x * 0.8f, 0.002f, size.y * 0.75f), b);
            mb.Box(new Vector3(0, 0.0145f, 0), new Vector3(size.x * 0.6f, 0.002f, size.y * 0.5f), a);
            return mb;
        }

        public static MB TV(float w = 1.2f)
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0.25f, 0), new Vector3(w + 0.3f, 0.5f, 0.45f), 0.02f, C("3a2e28"), 1);
            mb.Box(new Vector3(0, 0.5f + w * 0.3f, 0), new Vector3(w, w * 0.58f, 0.05f), C("111114"));
            mb.Box(new Vector3(0, 0.5f + w * 0.3f, 0.026f), new Vector3(w - 0.04f, w * 0.58f - 0.04f, 0.002f), G("3060a0"));
            mb.Box(new Vector3(0, 0.52f, 0), new Vector3(0.3f, 0.04f, 0.2f), C("111114"));
            return mb;
        }

        public static MB Bed(Color32 sheet, Color32 frame)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.2f, 0), new Vector3(1.5f, 0.25f, 2.1f), frame);
            mb.RoundBox(new Vector3(0, 0.42f, 0.05f), new Vector3(1.45f, 0.2f, 2f), 0.06f, C("f4f4f4"), 2);
            mb.RoundBox(new Vector3(0, 0.5f, 0.25f), new Vector3(1.5f, 0.08f, 1.6f), 0.04f, sheet, 2);
            mb.RoundBox(new Vector3(-0.35f, 0.56f, -0.75f), new Vector3(0.6f, 0.14f, 0.4f), 0.06f, C("ffffff"), 2);
            mb.RoundBox(new Vector3(0.35f, 0.56f, -0.75f), new Vector3(0.6f, 0.14f, 0.4f), 0.06f, C("ffffff"), 2);
            mb.Box(new Vector3(0, 0.6f, -1.05f), new Vector3(1.6f, 1.2f, 0.08f), frame);
            return mb;
        }

        public static MB Desk(Color32 wood, bool computer)
        {
            var mb = Table(new Vector3(1.4f, 0.75f, 0.7f), wood);
            if (computer)
            {
                mb.Box(new Vector3(0, 0.77f, -0.15f), new Vector3(0.25f, 0.02f, 0.18f), C("222222"));
                mb.Box(new Vector3(0, 0.95f, -0.15f), new Vector3(0.04f, 0.35f, 0.04f), C("222222"));
                mb.Box(new Vector3(0, 1.08f, -0.13f), new Vector3(0.62f, 0.38f, 0.03f), C("1a1a1e"));
                mb.Box(new Vector3(0, 1.08f, -0.114f), new Vector3(0.58f, 0.34f, 0.002f), G("50a0e0"));
                mb.Box(new Vector3(0, 0.765f, 0.1f), new Vector3(0.45f, 0.02f, 0.15f), C("2a2a2e"));
                mb.RoundBox(new Vector3(0.32f, 0.77f, 0.1f), new Vector3(0.06f, 0.025f, 0.1f), 0.012f, C("2a2a2e"), 1);
                mb.Cylinder(new Vector3(-0.5f, 0.75f, 0.1f), 0.11f, 0.04f, 0.04f, 10, C("ffffff")); // mug
            }
            return mb;
        }

        public static MB Chair(Color32 c)
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.06f, 0.45f), 0.02f, c, 1);
            mb.RoundBox(new Vector3(0, 0.75f, -0.2f), new Vector3(0.45f, 0.55f, 0.05f), 0.02f, c, 1);
            for (int i = 0; i < 4; i++)
                mb.Box(new Vector3((i % 2 == 0 ? -1 : 1) * 0.19f, 0.21f, (i < 2 ? -1 : 1) * 0.19f), new Vector3(0.035f, 0.42f, 0.035f),
                    Mats.Shade(c, 0.7f));
            return mb;
        }

        public static MB Counter(float length, Color32 body, Color32 top, bool sink = false)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.44f, 0), new Vector3(length, 0.88f, 0.6f), body);
            mb.Box(new Vector3(0, 0.9f, 0.01f), new Vector3(length + 0.02f, 0.04f, 0.64f), top);
            int doors = Mathf.Max(1, Mathf.RoundToInt(length / 0.5f));
            for (int i = 0; i < doors; i++)
            {
                float x = -length * 0.5f + length * (i + 0.5f) / doors;
                mb.Box(new Vector3(x, 0.45f, 0.302f), new Vector3(length / doors - 0.03f, 0.75f, 0.01f), Mats.Shade(body, 1.08f));
                mb.Box(new Vector3(x, 0.78f, 0.312f), new Vector3(0.12f, 0.015f, 0.015f), C("c0c0c8"));
            }
            if (sink)
            {
                mb.Box(new Vector3(0, 0.9f, 0.0f), new Vector3(0.5f, 0.045f, 0.4f), C("c8ccd0"));
                mb.Box(new Vector3(0, 0.9f, 0.0f), new Vector3(0.44f, 0.05f, 0.34f), C("8a8e94"));
                mb.Cylinder(new Vector3(0, 0.92f, -0.22f), 0.25f, 0.015f, 0.015f, 8, C("d0d4d8"));
                mb.Box(new Vector3(0, 1.16f, -0.14f), new Vector3(0.03f, 0.03f, 0.18f), C("d0d4d8"));
            }
            return mb;
        }

        public static MB Fridge()
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0.9f, 0), new Vector3(0.75f, 1.8f, 0.7f), 0.04f, C("eef2f4"), 2);
            mb.Box(new Vector3(0, 1.25f, 0.352f), new Vector3(0.7f, 0.01f, 0.01f), C("b0b4b8"));
            mb.Box(new Vector3(0.3f, 1.45f, 0.37f), new Vector3(0.03f, 0.3f, 0.03f), C("b0b4b8"));
            mb.Box(new Vector3(0.3f, 0.9f, 0.37f), new Vector3(0.03f, 0.4f, 0.03f), C("b0b4b8"));
            mb.Box(new Vector3(-0.15f, 1.5f, 0.355f), new Vector3(0.08f, 0.08f, 0.01f), C("ff5050"));
            mb.Box(new Vector3(-0.05f, 1.42f, 0.355f), new Vector3(0.1f, 0.12f, 0.01f), C("f0f0a0"));
            return mb;
        }

        // ------------------------------------------------------------------ house rooms: kitchen, bathroom, bedroom
        /// <summary>A fitted kitchen run (origin bottom centre, front +z, its back on the wall at z = -0.3): base units under a
        /// worktop, a sink with a mixer tap at <paramref name="sinkX"/>, a hob over an oven at <paramref name="hobX"/>, a
        /// tiled splashback, wall cupboards and a cooker hood. A window (<paramref name="gapX"/>, <paramref name="gapW"/>) keeps
        /// its stretch of wall free of tiles and cupboards.</summary>
        public static MB Kitchen(float length, Color32 body, Color32 top, Color32 tile, float sinkX, float hobX, float gapX = float.NaN,
            float gapW = 0f)
        {
            bool InGap(float a, float b) => !float.IsNaN(gapX) && b > gapX - gapW * 0.5f && a < gapX + gapW * 0.5f;
            var mb = Counter(length, body, top, false);
            Color32 steel = C("d4d8dc"), steelD = C("8a8e94");
            // sink: a steel bowl sunk into the worktop, a draining board and a swan-neck tap
            mb.Box(new Vector3(sinkX, 0.905f, 0.02f), new Vector3(0.78f, 0.012f, 0.48f), steel);
            mb.Box(new Vector3(sinkX - 0.12f, 0.906f, 0.02f), new Vector3(0.44f, 0.014f, 0.38f), steelD);
            for (int i = 0; i < 5; i++)
                mb.Box(new Vector3(sinkX + 0.24f, 0.913f, -0.12f + i * 0.07f), new Vector3(0.24f, 0.004f, 0.012f), Mats.Shade(steel, 0.9f));
            mb.Cylinder(new Vector3(sinkX - 0.12f, 0.92f, -0.2f), 0.27f, 0.017f, 0.014f, 8, steel);
            mb.Box(new Vector3(sinkX - 0.12f, 1.18f, -0.12f), new Vector3(0.024f, 0.024f, 0.18f), steel);
            mb.Cylinder(new Vector3(sinkX - 0.12f, 1.12f, -0.04f), 0.07f, 0.012f, 0.012f, 6, steel);
            mb.Box(new Vector3(sinkX - 0.03f, 1.0f, -0.2f), new Vector3(0.1f, 0.018f, 0.018f), steel);
            // hob: black glass with four rings, controls on the front edge, an oven under it
            mb.Box(new Vector3(hobX, 0.924f, 0.02f), new Vector3(0.6f, 0.01f, 0.52f), C("16161a"));
            for (int i = 0; i < 4; i++)
                mb.Torus(new Vector3(hobX + (i % 2 == 0 ? -0.14f : 0.14f), 0.931f, 0.02f + (i < 2 ? -0.12f : 0.12f)), i == 1 ? 0.085f
                    : 0.065f, 0.005f, 18, 3, i == 1 ? G("ff5a2a") : C("4a4a52"));
            mb.Box(new Vector3(hobX, 0.42f, 0.312f), new Vector3(0.58f, 0.62f, 0.014f), C("2a2a30"));
            mb.Box(new Vector3(hobX, 0.4f, 0.321f), new Vector3(0.44f, 0.32f, 0.004f), C("4a3a34"));
            mb.Box(new Vector3(hobX, 0.67f, 0.34f), new Vector3(0.44f, 0.022f, 0.022f), steel);
            for (int i = 0; i < 4; i++) mb.Cylinder(new Vector3(hobX - 0.2f + i * 0.13f, 0.79f, 0.318f), 0.02f, 0.022f, 0.02f, 10, steelD);
            // splashback: small glazed tiles up to the wall cupboards
            float tx0 = -length * 0.5f, tx1 = length * 0.5f;
            foreach (var (a, b) in float.IsNaN(gapX) ? new[] { (tx0, tx1) }
                : new[] { (tx0, gapX - gapW * 0.5f), (gapX + gapW * 0.5f, tx1) })
                if (b - a > 0.05f)
                    mb.Box(new Vector3((a + b) * 0.5f, 1.21f, -0.293f), new Vector3(b - a, 0.58f, 0.012f), Mats.Shade(tile, 0.8f));
            for (float y = 0.935f; y < 1.48f; y += 0.1f)
                for (float x = tx0 + 0.005f; x < tx1 - 0.05f; x += 0.15f)
                {
                    float w = Mathf.Min(0.14f, tx1 - 0.005f - x);
                    if (InGap(x, x + w)) continue;
                    mb.Box(new Vector3(x + w * 0.5f, y + 0.045f, -0.285f), new Vector3(w, 0.09f, 0.006f),
                        Mats.Shade(tile, 0.96f + (Mathf.Abs(Mathf.Sin(x * 37f + y * 91f)) * 0.08f)));
                }
            // wall cupboards (a cooker hood over the hob)
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 0.6f));
            float uw = length / n;
            for (int i = 0; i < n; i++)
            {
                float x = tx0 + uw * (i + 0.5f);
                if (InGap(x - uw * 0.5f, x + uw * 0.5f)) continue;
                if (Mathf.Abs(x - hobX) < uw * 0.5f)
                {
                    mb.Box(new Vector3(hobX, 1.6f, -0.08f), new Vector3(0.62f, 0.1f, 0.44f), steel);
                    mb.Box(new Vector3(hobX, 1.55f, 0.06f), new Vector3(0.5f, 0.006f, 0.12f), G("fff0c8"));
                    mb.Box(new Vector3(hobX, 1.98f, -0.17f), new Vector3(0.28f, 0.66f, 0.24f), steel);
                    continue;
                }
                mb.Box(new Vector3(x, 1.86f, -0.13f), new Vector3(uw - 0.01f, 0.68f, 0.34f), body);
                mb.Box(new Vector3(x, 1.86f, 0.044f), new Vector3(uw - 0.04f, 0.64f, 0.01f), Mats.Shade(body, 1.08f));
                mb.Box(new Vector3(x + (i % 2 == 0 ? 1 : -1) * (uw * 0.5f - 0.07f), 1.6f, 0.055f), new Vector3(0.015f, 0.12f, 0.015f),
                    C("c0c0c8"));
            }
            // a few things on the worktop: a kettle, a fruit bowl, a chopping board
            float kx = hobX + (hobX < sinkX ? -0.55f : 0.55f);
            if (kx > tx0 + 0.15f && kx < tx1 - 0.15f)
            {
                mb.Cylinder(new Vector3(kx, 0.92f, -0.12f), 0.2f, 0.08f, 0.065f, 12, C("d84a3a"));
                mb.Box(new Vector3(kx + 0.09f, 1.03f, -0.12f), new Vector3(0.03f, 0.12f, 0.03f), C("2a2a30"));
            }
            float bx = (sinkX + hobX) * 0.5f;
            if (Mathf.Abs(bx - sinkX) > 0.6f && Mathf.Abs(bx - hobX) > 0.5f)
            {
                mb.Cylinder(new Vector3(bx, 0.92f, -0.05f), 0.07f, 0.1f, 0.14f, 14, C("e8e0d4"));
                mb.Sphere(new Vector3(bx - 0.04f, 1.0f, -0.05f), 0.045f, C("e84a3a"), 6, 8);
                mb.Sphere(new Vector3(bx + 0.05f, 1.0f, -0.03f), 0.045f, C("f0b030"), 6, 8);
                mb.Sphere(new Vector3(bx, 1.0f, -0.1f), 0.045f, C("8ac040"), 6, 8);
            }
            return mb;
        }

        /// <summary>A bathtub on its side of the room (origin bottom centre, 1.7 m along x, taps at -x), full of foam.</summary>
        public static MB Bathtub(Color32 c, bool feet = false)
        {
            var mb = new MB();
            float lift = feet ? 0.12f : 0f;
            mb.RoundBox(new Vector3(0, lift + 0.25f, 0), new Vector3(1.7f, 0.5f, 0.76f), 0.05f, c, 2);
            Color32 rim = Mats.Shade(c, 1.06f);
            mb.RoundBox(new Vector3(0, lift + 0.52f, 0.33f), new Vector3(1.72f, 0.06f, 0.1f), 0.025f, rim, 1);
            mb.RoundBox(new Vector3(0, lift + 0.52f, -0.33f), new Vector3(1.72f, 0.06f, 0.1f), 0.025f, rim, 1);
            mb.RoundBox(new Vector3(-0.8f, lift + 0.52f, 0), new Vector3(0.12f, 0.06f, 0.76f), 0.025f, rim, 1);
            mb.RoundBox(new Vector3(0.8f, lift + 0.52f, 0), new Vector3(0.12f, 0.06f, 0.76f), 0.025f, rim, 1);
            mb.Box(new Vector3(0, lift + 0.47f, 0), new Vector3(1.5f, 0.01f, 0.56f), C("9ac8e4"));
            var r = new System.Random(5);
            for (int i = 0; i < 14; i++)
                mb.Sphere(new Vector3(-0.55f + (float)r.NextDouble() * 1.2f, lift + 0.49f, ((float)r.NextDouble() - 0.5f) * 0.44f),
                    0.04f + (float)r.NextDouble() * 0.05f, C("f8fbff"), 5, 7);
            mb.Cylinder(new Vector3(-0.8f, lift + 0.55f, -0.2f), 0.14f, 0.016f, 0.014f, 8, C("d4d8dc"));
            mb.Box(new Vector3(-0.74f, lift + 0.68f, -0.2f), new Vector3(0.14f, 0.02f, 0.02f), C("d4d8dc"));
            if (feet)
                for (int i = 0; i < 4; i++)
                    mb.Sphere(new Vector3((i % 2 == 0 ? -1 : 1) * 0.7f, 0.06f, (i < 2 ? -1 : 1) * 0.28f), new Vector3(0.06f, 0.07f, 0.06f),
                        C("d4aa3a"), 5, 7);
            return mb;
        }

        /// <summary>A toilet (origin bottom centre, front +z, the cistern against the wall at -z), lid up.</summary>
        public static MB Toilet()
        {
            var mb = new MB();
            Color32 w = C("f4f6f8"), w2 = C("e4e8ec");
            mb.Cylinder(new Vector3(0, 0, 0.04f), 0.36f, 0.13f, 0.17f, 16, w);
            mb.Push(new Vector3(0, 0.38f, 0.08f), Quaternion.identity, new Vector3(1f, 1f, 1.3f));
            mb.Cylinder(new Vector3(0, -0.04f, 0), 0.06f, 0.17f, 0.19f, 18, w);
            mb.Torus(new Vector3(0, 0.035f, 0), 0.155f, 0.03f, 18, 6, w2);
            mb.Disc(new Vector3(0, 0.025f, 0), 0.13f, 16, Vector3.up, C("a8c8dc"));
            mb.Pop();
            mb.Push(new Vector3(0, 0.44f, -0.12f), Quaternion.Euler(-12, 0, 0));
            mb.RoundBox(new Vector3(0, 0.2f, 0), new Vector3(0.38f, 0.42f, 0.03f), 0.04f, w2, 2);
            mb.Pop();
            mb.RoundBox(new Vector3(0, 0.62f, -0.25f), new Vector3(0.42f, 0.42f, 0.17f), 0.03f, w, 2);
            mb.RoundBox(new Vector3(0, 0.845f, -0.25f), new Vector3(0.44f, 0.03f, 0.19f), 0.012f, w2, 1);
            mb.Cylinder(new Vector3(0, 0.858f, -0.25f), 0.012f, 0.03f, 0.03f, 10, C("c0c4c8"));
            return mb;
        }

        /// <summary>A washbasin unit with a mirror and a light over it (origin bottom centre, front +z, back on the wall at
        /// -0.25).</summary>
        public static MB Vanity(float width, Color32 body)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.42f, 0), new Vector3(width, 0.76f, 0.46f), body);
            mb.Box(new Vector3(0, 0.03f, 0.02f), new Vector3(width - 0.04f, 0.06f, 0.44f), Mats.Shade(body, 0.6f));
            int doors = Mathf.Max(1, Mathf.RoundToInt(width / 0.45f));
            for (int i = 0; i < doors; i++)
            {
                float x = -width * 0.5f + width * (i + 0.5f) / doors;
                mb.Box(new Vector3(x, 0.44f, 0.232f), new Vector3(width / doors - 0.03f, 0.62f, 0.01f), Mats.Shade(body, 1.08f));
                mb.Box(new Vector3(x, 0.66f, 0.243f), new Vector3(0.1f, 0.014f, 0.014f), C("c0c0c8"));
            }
            mb.Box(new Vector3(0, 0.82f, 0.01f), new Vector3(width + 0.02f, 0.04f, 0.5f), C("eceae4"));
            mb.Push(new Vector3(0, 0.842f, 0.03f), Quaternion.identity, new Vector3(1f, 1f, 0.72f));
            mb.Cylinder(Vector3.zero, 0.012f, 0.2f, 0.2f, 20, C("f6f8fa"));
            mb.Disc(new Vector3(0, 0.013f, 0), 0.17f, 20, Vector3.up, C("c8d4dc"));
            mb.Pop();
            mb.Cylinder(new Vector3(0, 0.84f, -0.17f), 0.16f, 0.014f, 0.012f, 8, C("d4d8dc"));
            mb.Box(new Vector3(0, 0.99f, -0.12f), new Vector3(0.022f, 0.022f, 0.12f), C("d4d8dc"));
            float mw = Mathf.Min(width * 0.85f, 1.1f);
            mb.Box(new Vector3(0, 1.45f, -0.235f), new Vector3(mw + 0.06f, 0.78f, 0.025f), C("e8e4da"));
            mb.Box(new Vector3(0, 1.45f, -0.22f), new Vector3(mw, 0.72f, 0.006f), C("b4ccd8"));
            mb.Push(new Vector3(-mw * 0.18f, 1.5f, -0.215f), Quaternion.Euler(0, 0, 35));
            mb.Box(Vector3.zero, new Vector3(0.05f, 0.5f, 0.002f), C("e4f0f6"));
            mb.Box(new Vector3(0.09f, 0, 0), new Vector3(0.02f, 0.4f, 0.002f), C("e4f0f6"));
            mb.Pop();
            mb.Box(new Vector3(0, 1.9f, -0.2f), new Vector3(mw * 0.7f, 0.05f, 0.08f), C("d4d8dc"));
            mb.Box(new Vector3(0, 1.872f, -0.17f), new Vector3(mw * 0.66f, 0.008f, 0.04f), G("fff4dc"));
            // a toothbrush mug and a soap bottle
            mb.Cylinder(new Vector3(width * 0.5f - 0.15f, 0.84f, -0.12f), 0.1f, 0.035f, 0.035f, 10, C("6ab0d8"));
            mb.Cylinder(new Vector3(width * 0.5f - 0.15f, 0.92f, -0.12f), 0.1f, 0.006f, 0.006f, 4, C("f04a6a"));
            mb.RoundBox(new Vector3(-width * 0.5f + 0.15f, 0.92f, -0.12f), new Vector3(0.07f, 0.16f, 0.05f), 0.02f, C("f0d060"), 1);
            return mb;
        }

        /// <summary>A two-door wardrobe (origin bottom centre, front +z, back on the wall).</summary>
        public static MB Wardrobe(float width, Color32 wood)
        {
            var mb = new MB();
            Color32 d = Mats.Shade(wood, 1.08f), dd = Mats.Shade(wood, 0.8f);
            mb.Box(new Vector3(0, 0.06f, 0), new Vector3(width - 0.04f, 0.12f, 0.56f), dd);
            mb.Box(new Vector3(0, 1.06f, 0), new Vector3(width, 1.88f, 0.6f), wood);
            mb.Box(new Vector3(0, 2.03f, 0.01f), new Vector3(width + 0.06f, 0.06f, 0.64f), dd);
            for (int k = 0; k < 2; k++)
            {
                float x = (k == 0 ? -1 : 1) * width * 0.25f;
                mb.Box(new Vector3(x, 1.06f, 0.304f), new Vector3(width * 0.5f - 0.03f, 1.8f, 0.012f), d);
                mb.Box(new Vector3(x, 1.5f, 0.312f), new Vector3(width * 0.5f - 0.15f, 0.7f, 0.006f), Mats.Shade(d, 0.95f));
                mb.Box(new Vector3(x, 0.66f, 0.312f), new Vector3(width * 0.5f - 0.15f, 0.7f, 0.006f), Mats.Shade(d, 0.95f));
                mb.Box(new Vector3(k == 0 ? -0.05f : 0.05f, 1.08f, 0.325f), new Vector3(0.02f, 0.16f, 0.02f), C("c8a848"));
            }
            // a suitcase on top
            mb.RoundBox(new Vector3(width * 0.15f, 2.18f, 0), new Vector3(0.55f, 0.24f, 0.36f), 0.03f, C("6a3a2a"), 1);
            return mb;
        }

        /// <summary>A bedside table with a drawer and a little lamp (origin bottom centre, front +z).</summary>
        public static MB Nightstand(Color32 wood, Color32 shade)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.27f, 0), new Vector3(0.46f, 0.5f, 0.4f), wood);
            mb.Box(new Vector3(0, 0.525f, 0), new Vector3(0.5f, 0.03f, 0.43f), Mats.Shade(wood, 0.85f));
            mb.Box(new Vector3(0, 0.38f, 0.202f), new Vector3(0.4f, 0.18f, 0.01f), Mats.Shade(wood, 1.1f));
            mb.Box(new Vector3(0, 0.38f, 0.212f), new Vector3(0.1f, 0.016f, 0.016f), C("c8a848"));
            for (int i = 0; i < 4; i++)
                mb.Box(new Vector3((i % 2 == 0 ? -1 : 1) * 0.2f, 0.01f, (i < 2 ? -1 : 1) * 0.16f), new Vector3(0.04f, 0.02f, 0.04f),
                    Mats.Shade(wood, 0.6f));
            mb.Cylinder(new Vector3(-0.08f, 0.54f, -0.04f), 0.03f, 0.07f, 0.07f, 12, C("e8e0d4"));
            mb.Cylinder(new Vector3(-0.08f, 0.57f, -0.04f), 0.18f, 0.014f, 0.014f, 6, C("c8a848"));
            mb.Cylinder(new Vector3(-0.08f, 0.7f, -0.04f), 0.16f, 0.12f, 0.08f, 16, Mats.Glow(shade), false);
            mb.RoundBox(new Vector3(0.12f, 0.56f, 0.04f), new Vector3(0.14f, 0.03f, 0.2f), 0.01f, C("4a6aa8"), 1); // a book
            return mb;
        }

        /// <summary>A framed picture (origin centre, facing +Z). Vertex-coloured shapes with gradients make a small
        /// painting: a mountain landscape, a seascape with a sailboat, a goldfish portrait, an abstract or flowers in a
        /// vase. Seed 77 is the portrait of Great-Uncle Barnaby.</summary>
        public static MB Painting(Vector2 size, int seed)
        {
            var mb = new MB();
            var rng = new System.Random(seed);
            float w = size.x, h = size.y, hw = w * 0.5f, hh = h * 0.5f;
            // frame: four bevelled bars (gilt or wood) and a cream mat board
            bool gilt = seed == 77 || rng.Next(3) == 0;
            Color32 fr = gilt ? C("c89a3a") : rng.Next(2) == 0 ? C("6a4424") : C("2a2a30");
            float fw = 0.05f;
            mb.RoundBox(new Vector3(0, hh + fw * 0.5f, 0.025f), new Vector3(w + fw * 2, fw, 0.05f), 0.012f, fr, 1);
            mb.RoundBox(new Vector3(0, -hh - fw * 0.5f, 0.025f), new Vector3(w + fw * 2, fw, 0.05f), 0.012f, fr, 1);
            mb.RoundBox(new Vector3(-hw - fw * 0.5f, 0, 0.025f), new Vector3(fw, h, 0.05f), 0.012f, fr, 1);
            mb.RoundBox(new Vector3(hw + fw * 0.5f, 0, 0.025f), new Vector3(fw, h, 0.05f), 0.012f, fr, 1);
            mb.Box(new Vector3(0, 0, 0.02f), new Vector3(w, h, 0.04f), C("f2ecdc"));
            float m = Mathf.Min(w, h) * 0.07f;
            float x0 = -hw + m, x1 = hw - m, y0 = -hh + m, y1 = hh - m;
            float z = 0.041f;
            float cw = x1 - x0, ch = y1 - y0;
            // the picture faces +Z, so u runs to -x
            Vector3 Pt(float u, float v) => new Vector3(Mathf.Lerp(x1, x0, u), Mathf.Lerp(y0, y1, v), z);
            void Grad(float u0, float v0, float u1, float v1, Color32 top, Color32 bot)
            {
                int st = mb.V.Count;
                mb.Vert(Pt(u0, v0), Vector3.forward, Vector2.zero, bot);
                mb.Vert(Pt(u1, v0), Vector3.forward, Vector2.zero, bot);
                mb.Vert(Pt(u1, v1), Vector3.forward, Vector2.zero, top);
                mb.Vert(Pt(u0, v1), Vector3.forward, Vector2.zero, top);
                mb.Tri(st, st + 2, st + 1);
                mb.Tri(st, st + 3, st + 2);
                z += 0.0015f;
            }
            void Poly(Color32 c, params Vector2[] uv)
            {
                int st = mb.V.Count;
                Vector2 cen = Vector2.zero;
                foreach (var q in uv) cen += q;
                cen /= uv.Length;
                mb.Vert(Pt(cen.x, cen.y), Vector3.forward, Vector2.zero, c);
                foreach (var q in uv) mb.Vert(Pt(q.x, q.y), Vector3.forward, Vector2.zero, c);
                for (int i = 0; i < uv.Length; i++)
                {
                    int a = st + 1 + i, bb = st + 1 + (i + 1) % uv.Length;
                    if (Vector3.Cross(mb.V[a] - mb.V[st], mb.V[bb] - mb.V[st]).z > 0) mb.Tri(st, a, bb);
                    else mb.Tri(st, bb, a);
                }
                z += 0.0015f;
            }
            void Dot(float u, float v, float r, Color32 c)
            {
                mb.Disc(Pt(u, v), r * Mathf.Min(cw, ch), 20, Vector3.forward, c);
                z += 0.0015f;
            }
            void Oval(float u, float v, float rx, float ry, Color32 c, float rot = 0)
            {
                var pts = new Vector2[18];
                float k = Mathf.Min(cw, ch);
                for (int i = 0; i < 18; i++)
                {
                    float a = i / 18f * Mathf.PI * 2f;
                    var d = new Vector2(Mathf.Cos(a) * rx * k, Mathf.Sin(a) * ry * k);
                    d = new Vector2(d.x * Mathf.Cos(rot) - d.y * Mathf.Sin(rot), d.x * Mathf.Sin(rot) + d.y * Mathf.Cos(rot));
                    pts[i] = new Vector2(u + d.x / cw, v + d.y / ch);
                }
                Poly(c, pts);
            }
            Vector2 V(float u, float v) => new Vector2(u, v);

            int style = seed == 77 ? 5 : rng.Next(5);
            float hue = (float)rng.NextDouble();
            switch (style)
            {
                case 0: // mountains at sunset over a lake
                {
                    Grad(0, 0.45f, 1, 1, (Color32)Color.HSVToRGB(0.6f, 0.45f, 0.85f), (Color32)Color.HSVToRGB(0.07f, 0.5f, 1f));
                    Dot(0.7f, 0.62f, 0.1f, C("fff0b0"));
                    Poly((Color32)Color.HSVToRGB(0.7f, 0.25f, 0.6f), V(0, 0.45f), V(0.25f, 0.82f), V(0.42f, 0.6f), V(0.58f, 0.88f),
                        V(0.85f, 0.55f), V(1, 0.65f), V(1, 0.45f));
                    Poly(C("f4f4f8"), V(0.2f, 0.75f), V(0.25f, 0.82f), V(0.3f, 0.75f), V(0.26f, 0.73f));
                    Poly(C("f4f4f8"), V(0.53f, 0.8f), V(0.58f, 0.88f), V(0.63f, 0.8f), V(0.58f, 0.78f));
                    Poly((Color32)Color.HSVToRGB(0.38f, 0.45f, 0.45f), V(0, 0.45f), V(0, 0.58f), V(0.3f, 0.5f), V(0.6f, 0.56f), V(1, 0.48f),
                        V(1, 0.45f));
                    Grad(0, 0, 1, 0.45f, (Color32)Color.HSVToRGB(0.55f, 0.5f, 0.8f), (Color32)Color.HSVToRGB(0.6f, 0.6f, 0.5f));
                    for (int i = 0; i < 4; i++)
                        Grad(0.45f + i * 0.04f, 0.38f - i * 0.07f, 0.95f - i * 0.04f, 0.385f - i * 0.07f, C("fff0b0"), C("fff0b0"));
                    for (int i = 0; i < 5; i++)
                    {
                        float u = 0.05f + i * 0.08f;
                        Poly((Color32)Color.HSVToRGB(0.36f, 0.6f, 0.3f), V(u - 0.04f, 0.44f), V(u, 0.62f + (i % 2) * 0.05f),
                            V(u + 0.04f, 0.44f));
                    }
                    break;
                }
                case 1: // seascape with a sailboat
                {
                    Grad(0, 0.5f, 1, 1, (Color32)Color.HSVToRGB(0.57f, 0.5f, 0.95f), (Color32)Color.HSVToRGB(0.55f, 0.15f, 1f));
                    Oval(0.25f, 0.82f, 0.12f, 0.05f, C("ffffff"));
                    Oval(0.33f, 0.85f, 0.08f, 0.05f, C("ffffff"));
                    Oval(0.75f, 0.75f, 0.1f, 0.04f, C("ffffff"));
                    Grad(0, 0, 1, 0.5f, (Color32)Color.HSVToRGB(0.55f, 0.7f, 0.75f), (Color32)Color.HSVToRGB(0.6f, 0.8f, 0.4f));
                    for (int i = 0; i < 6; i++)
                        Grad(0.05f + (i % 3) * 0.3f, 0.12f + i * 0.06f, 0.2f + (i % 3) * 0.3f, 0.125f + i * 0.06f, C("e8f4ff"),
                            C("e8f4ff"));
                    Poly(C("8a4a2a"), V(0.38f, 0.42f), V(0.64f, 0.42f), V(0.6f, 0.34f), V(0.42f, 0.34f));
                    Grad(0.505f, 0.42f, 0.515f, 0.82f, C("5a3a1a"), C("5a3a1a"));
                    Poly(C("fffaf0"), V(0.52f, 0.46f), V(0.52f, 0.8f), V(0.66f, 0.46f));
                    Poly((Color32)Color.HSVToRGB(hue, 0.7f, 0.9f), V(0.5f, 0.48f), V(0.5f, 0.74f), V(0.4f, 0.48f));
                    break;
                }
                case 2: // goldfish portrait
                {
                    Grad(0, 0, 1, 1, (Color32)Color.HSVToRGB(0.52f, 0.35f, 0.9f), (Color32)Color.HSVToRGB(0.58f, 0.6f, 0.55f));
                    for (int i = 0; i < 6; i++)
                        Grad(0.1f + i * 0.16f, 0, 0.12f + i * 0.16f, 0.25f + (i % 3) * 0.1f, (Color32)Color.HSVToRGB(0.35f, 0.6f, 0.55f),
                            (Color32)Color.HSVToRGB(0.38f, 0.7f, 0.35f));
                    Poly(C("ff6a1a"), V(0.57f, 0.5f), V(0.86f, 0.72f), V(0.78f, 0.5f), V(0.86f, 0.28f));
                    Oval(0.45f, 0.5f, 0.24f, 0.16f, C("ff8a2a"));
                    Oval(0.42f, 0.45f, 0.17f, 0.09f, C("ffb050"));
                    Poly(C("ff6a1a"), V(0.38f, 0.62f), V(0.5f, 0.76f), V(0.58f, 0.62f));
                    Dot(0.3f, 0.54f, 0.045f, C("ffffff"));
                    Dot(0.29f, 0.54f, 0.025f, C("1a1a22"));
                    Dot(0.18f, 0.7f, 0.03f, C("e8f8ff"));
                    Dot(0.15f, 0.82f, 0.02f, C("e8f8ff"));
                    Dot(0.2f, 0.9f, 0.014f, C("e8f8ff"));
                    break;
                }
                case 3: // abstract: bands and circles
                {
                    Grad(0, 0, 1, 1, (Color32)Color.HSVToRGB(hue, 0.15f, 0.97f), (Color32)Color.HSVToRGB(hue, 0.25f, 0.9f));
                    for (int i = 0; i < 3; i++)
                    {
                        float v = 0.15f + i * 0.28f;
                        Poly((Color32)Color.HSVToRGB((hue + 0.3f * i) % 1f, 0.6f, 0.85f), V(0, v), V(1, v + 0.12f), V(1, v + 0.2f),
                            V(0, v + 0.08f));
                    }
                    Dot(0.3f, 0.65f, 0.2f, (Color32)Color.HSVToRGB((hue + 0.5f) % 1f, 0.7f, 0.9f));
                    Dot(0.3f, 0.65f, 0.11f, (Color32)Color.HSVToRGB((hue + 0.15f) % 1f, 0.8f, 0.95f));
                    Dot(0.72f, 0.3f, 0.13f, C("2a2a3a"));
                    Grad(0.6f, 0.55f, 0.63f, 0.95f, C("2a2a3a"), C("2a2a3a"));
                    break;
                }
                case 4: // flowers in a vase
                {
                    Grad(0, 0, 1, 1, (Color32)Color.HSVToRGB(hue, 0.2f, 0.75f), (Color32)Color.HSVToRGB(hue, 0.3f, 0.5f));
                    Grad(0, 0, 1, 0.22f, C("8a5a3a"), C("6a4024"));
                    Poly((Color32)Color.HSVToRGB((hue + 0.5f) % 1f, 0.5f, 0.85f), V(0.4f, 0.18f), V(0.6f, 0.18f), V(0.64f, 0.32f),
                        V(0.58f, 0.45f), V(0.42f, 0.45f), V(0.36f, 0.32f));
                    for (int i = 0; i < 6; i++)
                    {
                        float a = Mathf.Lerp(-0.9f, 0.9f, i / 5f);
                        float u = 0.5f + Mathf.Sin(a) * 0.25f, v = 0.45f + Mathf.Cos(a) * 0.38f;
                        Grad(Mathf.Min(0.5f, u) - 0.005f, 0.45f, Mathf.Max(0.5f, u) + 0.005f, v, C("3a7a3a"), C("3a7a3a"));
                        Dot(u, v, 0.07f, (Color32)Color.HSVToRGB((hue + i * 0.13f) % 1f, 0.7f, 0.95f));
                        Dot(u, v, 0.025f, C("ffd040"));
                    }
                    break;
                }
                default: // Great-Uncle Barnaby: captain's hat, white beard, pipe
                {
                    Grad(0, 0, 1, 1, C("2a5a7a"), C("12283a"));
                    Poly(C("1a2a4a"), V(0.12f, 0), V(0.2f, 0.3f), V(0.8f, 0.3f), V(0.88f, 0));
                    for (int i = 0; i < 3; i++) Dot(0.5f, 0.24f - i * 0.08f, 0.018f, C("e0c060"));
                    Oval(0.5f, 0.55f, 0.21f, 0.25f, C("f0c0a0"));
                    Oval(0.5f, 0.38f, 0.23f, 0.15f, C("f4f4f4"));
                    Oval(0.5f, 0.47f, 0.13f, 0.04f, C("f4f4f4"));
                    Oval(0.5f, 0.52f, 0.045f, 0.06f, C("e8a888"));
                    Dot(0.43f, 0.6f, 0.025f, C("1a1a22"));
                    Dot(0.57f, 0.6f, 0.025f, C("1a1a22"));
                    Grad(0.38f, 0.65f, 0.47f, 0.67f, C("f4f4f4"), C("f4f4f4"));
                    Grad(0.53f, 0.65f, 0.62f, 0.67f, C("f4f4f4"), C("f4f4f4"));
                    Poly(C("f4f4f4"), V(0.27f, 0.72f), V(0.73f, 0.72f), V(0.7f, 0.86f), V(0.3f, 0.86f));
                    Grad(0.25f, 0.69f, 0.75f, 0.74f, C("1a1a2a"), C("1a1a2a"));
                    Dot(0.5f, 0.8f, 0.035f, C("e0c060"));
                    Poly(C("6a3a1a"), V(0.58f, 0.42f), V(0.74f, 0.4f), V(0.74f, 0.37f), V(0.58f, 0.39f));
                    Poly(C("6a3a1a"), V(0.71f, 0.37f), V(0.78f, 0.37f), V(0.78f, 0.47f), V(0.71f, 0.47f));
                    break;
                }
            }
            return mb;
        }

        public static MB CeilingLamp(Color32 c)
        {
            var mb = new MB();
            mb.Cylinder(new Vector3(0, -0.5f, 0), 0.5f, 0.006f, 0.006f, 6, C("222222"));
            mb.Cylinder(new Vector3(0, -0.72f, 0), 0.22f, 0.25f, 0.06f, 20, c, false);
            mb.Sphere(new Vector3(0, -0.66f, 0), 0.06f, G("fff2d0"), 6, 8);
            return mb;
        }

        public static MB Crate(Vector3 s, Color32 wood)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, s.y * 0.5f, 0), s, wood);
            Color32 d = Mats.Shade(wood, 0.75f);
            mb.Box(new Vector3(0, s.y * 0.5f, s.z * 0.5f + 0.005f), new Vector3(s.x, 0.06f, 0.01f), d);
            mb.Box(new Vector3(0, s.y * 0.15f, s.z * 0.5f + 0.005f), new Vector3(s.x, 0.06f, 0.01f), d);
            mb.Box(new Vector3(0, s.y * 0.85f, s.z * 0.5f + 0.005f), new Vector3(s.x, 0.06f, 0.01f), d);
            return mb;
        }

        public static MB Barrel(Color32 c)
        {
            var mb = new MB();
            var prof = new List<Vector2> { new Vector2(0.001f, 0), new Vector2(0.26f, 0), new Vector2(0.3f, 0.45f),
                new Vector2(0.26f, 0.9f), new Vector2(0.001f, 0.9f) };
            mb.Lathe(prof, 18, c);
            mb.Torus(new Vector3(0, 0.15f, 0), 0.275f, 0.012f, 18, 4, C("3a3a3a"));
            mb.Torus(new Vector3(0, 0.75f, 0), 0.275f, 0.012f, 18, 4, C("3a3a3a"));
            return mb;
        }

        public static MB Pipe(Vector3 a, Vector3 b, float r, Color32 c)
        {
            var mb = new MB();
            mb.Tube(new List<Vector3> { a, b }, new List<float> { r, r }, 12, c);
            return mb;
        }

        public static MB Door(Color32 c)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 1.05f, 0), new Vector3(0.95f, 2.1f, 0.05f), c);
            mb.Box(new Vector3(0, 1.45f, 0.03f), new Vector3(0.7f, 0.7f, 0.01f), Mats.Shade(c, 1.1f));
            mb.Box(new Vector3(0, 0.55f, 0.03f), new Vector3(0.7f, 0.7f, 0.01f), Mats.Shade(c, 1.1f));
            mb.Sphere(new Vector3(0.38f, 1.0f, 0.05f), 0.035f, C("d0b050"), 5, 8);
            return mb;
        }

        public static MB Railing(float len, Color32 c)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 1.0f, 0), new Vector3(len, 0.05f, 0.06f), c);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.8f));
            for (int i = 0; i <= n; i++) mb.Box(new Vector3(-len * 0.5f + len * i / n, 0.5f, 0), new Vector3(0.04f, 1f, 0.04f), c);
            mb.Box(new Vector3(0, 0.5f, 0), new Vector3(len, 0.03f, 0.03f), c);
            return mb;
        }

        public static MB Sign(Vector2 size, Color32 bg, Color32 fg)
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0, 0), new Vector3(size.x, size.y, 0.05f), 0.02f, bg, 1);
            // a line under the words, not through them
            mb.Box(new Vector3(0, size.y * -0.28f, 0.026f), new Vector3(size.x * 0.85f, size.y * 0.055f, 0.004f), fg);
            return mb;
        }
    }
}
