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
    public static partial class EnvArt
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
            var size = max - min;
            RoomFloor(min, max, st, root, size);
            RoomCeiling(min, max, st, root, h, size);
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
            for (int w = 0; w < 4; w++) RoomWall(min, max, st, openings, windows, root, h, wl, wt, trimMb, solid, w);
            RoomWindows(min, max, st, windows, root, trimMb);
            Mats.MakeObj("Trim", trimMb.ToMesh("trim"), Mats.VertexBack(1), root.transform);
            if (st.ext != null) HouseArt.Exterior(root.transform, min, max, h, st.ext, openings, windows);
            var kept = root.AddComponent<RoomPlan>();
            kept.min = min;
            kept.max = new Vector3(max.x, min.y + h, max.z);
            kept.openings = openings;
            kept.windows = windows;
            return root;
        }

        /// <summary>The floor of a room as a material (its mesh needs UVs in metres).</summary>
        public static Material FloorMat(RoomStyle st)
        {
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
            var fm = fl != null ? Mats.Toon(Color.white, ft, false, 0.12f, fl.gloss, "look")
                : Mats.Toon(Color.white, ft, false, 0.12f, st.floorType == 1 || st.floorType == 4 ? 0.2f
                    : 0.05f, "floor" + st.floorType + ColorUtility.ToHtmlStringRGB(st.floorA));
            // world-scaled UVs: box UVs are in meters already
            fm.SetTextureScale(Mats._BaseMap, Vector2.one * (fl != null ? 1f / fl.tile : 1.3f));
            return fm;
        }

        static void RoomFloor(Vector3 min, Vector3 max, RoomStyle st, GameObject root, Vector3 size)
        {
            var mb = new MB();
            mb.Box(new Vector3((min.x + max.x) * 0.5f, -0.05f, (min.z + max.z) * 0.5f), new Vector3(size.x, 0.1f, size.z),
                new Color32(255, 255, 255, 255));
            var go = Mats.MakeObj("Floor", mb.ToMesh("floor"), Mats.Behind(FloorMat(st), 20), root.transform);
            go.AddComponent<BoxCollider>();
        }

        static void RoomCeiling(Vector3 min, Vector3 max, RoomStyle st, GameObject root, float h, Vector3 size)
        {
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
        }

        static void RoomWall(Vector3 min, Vector3 max, RoomStyle st, List<Vector4> openings, List<Vector4> windows, GameObject root,
            float h, ShopLook wl, Texture2D wt, MB trimMb, RoomWalls solid, int w)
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

        static void RoomWindows(Vector3 min, Vector3 max, RoomStyle st, List<Vector4> windows, GameObject root, MB trimMb)
        {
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
        }

        /// <summary>What a room was built from (to repaint it later).</summary>
        public class RoomPlan : MonoBehaviour { public Vector3 min, max; public List<Vector4> openings, windows; }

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
    }
}
