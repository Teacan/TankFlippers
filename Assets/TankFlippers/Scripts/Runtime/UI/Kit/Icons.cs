using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Renders 3D fish/items into small render textures for UI lists (cached, a few per frame).</summary>
    public class Icons : MonoBehaviour
    {
        public const int Layer = 31;
        static Icons inst;
        Camera cam;
        readonly Dictionary<string, RenderTexture> cache = new Dictionary<string, RenderTexture>();
        // what was asked for last is drawn first (the page somebody looks at now, not the long one they left), each page in its own order
        readonly List<(string key, RenderTexture rt, System.Action<Transform> build, Vector3 view, string focus)> queue =
            new List<(string, RenderTexture, System.Action<Transform>, Vector3, string)>();
        int pageFrame = -1, pageAt;
        static readonly Vector3 Stage = new Vector3(0, -800, 0);

        static Icons Inst
        {
            get
            {
                if (inst != null) return inst;
                var g = new GameObject("Icons");
                DontDestroyOnLoad(g);
                inst = g.AddComponent<Icons>();
                var cg = new GameObject("IconCam");
                cg.transform.SetParent(g.transform);
                inst.cam = cg.AddComponent<Camera>();
                inst.cam.enabled = false;
                inst.cam.cullingMask = 1 << Layer;
                inst.cam.clearFlags = CameraClearFlags.SolidColor;
                inst.cam.backgroundColor = new Color(0, 0, 0, 0);
                inst.cam.orthographic = true;
                inst.cam.nearClipPlane = 0.01f;
                inst.cam.farClipPlane = 20f;
                var data = cg.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                data.renderPostProcessing = false;
                data.renderShadows = false;
                if (Boot.Cam != null) Boot.Cam.cullingMask &= ~(1 << Layer);
                return inst;
            }
        }

        public static Texture Fish(FishSpecies s, int w = 192, int h = 128)
        {
            string k = "f" + s.id + "_" + w;
            return Get(k, w, h, root =>
            {
                var vis = FishArt.Get(s);
                var go = new GameObject("icon");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = vis.mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = vis.Mats;
                var mpb = new MaterialPropertyBlock();
                mpb.SetFloat(Mats._SwimAmp, 0);
                mpb.SetFloat(Mats._FlapAmp, 0);
                r.SetPropertyBlock(mpb);
            }, s.critter == null ? new Vector3(-1, 0.12f, 0.25f)
                : s.critter.kind == CritKind.Snake ? new Vector3(-0.5f, -0.9f, -0.75f)
                : new Vector3(-1f, -0.55f, -0.62f));
        }

        public static Texture Item(ItemDef d, int w = 128, int h = 128)
        {
            bool stock = d.cat == ItemCat.Care || Shelves.IsBox(d.model); // seen from a little above, in softer light: small and colourful
            string k = (stock ? "ic" : "i") + d.id + "_" + w;
            return Get(k, w, h, root =>
            {
                if (d.cat == ItemCat.Tool) { BuildTool(root, d.tool, Mathf.Max(1, d.tier)); return; }
                if (d.substrate >= 0) { FloorTray(root, d.substrate); return; } // what is in the sack, not the sack
                var mesh = PropArt.Get(Shelves.IsBox(d.model) ? Shelves.ShelfOf(d.model) : d.model); // (a flat pack shows what's in it)
                var go = new GameObject("icon");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = PropArt.IsNatural(d.model) ? NatArt.Still
                    : d.cat == ItemCat.Room ? PropArt.Mat(d.model) : Mats.Vertex;
            }, stock ? new Vector3(-0.42f, -0.3f, -1f)
                : d.backdrop >= 0 ? new Vector3(-0.3f, -0.12f, -1f)
                : d.substrate >= 0 ? new Vector3(-0.45f, -1.05f, -1f)
                : PropArt.IsNatural(d.model) ? new Vector3(-0.3f, -0.28f, -1f)
                : RoomItems.IsRug(d.model) ? new Vector3(0f, -1.5f, -0.6f)
                : RoomItems.IsPicture(d.model) ? new Vector3(-0.16f, -0.05f, -1f)
                : d.cat == ItemCat.Room ? new Vector3(-0.42f, -0.22f, -1f)
                : new Vector3(-0.8f, 0.55f, -1f));
        }

        /// <summary>A tray with a piece of the tank floor in it.</summary>
        static void FloorTray(Transform root, int sub)
        {
            const float W = 0.3f, D = 0.25f;
            var mb = new MB();
            Color32 w0 = Mats.C32("d9b47a"), w1 = Mats.C32("b98e54");
            mb.Box(new Vector3(0, -0.012f, 0), new Vector3(W, 0.012f, D), w1);
            foreach (int s in new[] { -1, 1 })
            {
                mb.RoundBox(new Vector3(0, 0, s * (D * 0.5f + 0.006f)), new Vector3(W + 0.03f, 0.036f, 0.014f), 0.005f, w0, 1);
                mb.RoundBox(new Vector3(s * (W * 0.5f + 0.006f), 0, 0), new Vector3(0.014f, 0.036f, D), 0.005f, w0, 1);
            }
            var fd = FloorArt.Get(sub);
            if (fd.nat != null) Mats.MakeObj("bed", FloorArt.NatSample(sub, W, D), FloorArt.NatMat(sub), root, false);
            else mb.Append(FloorArt.Sample(sub, W, D), Matrix4x4.identity, new Color32(255, 255, 255, 255));
            Mats.MakeObj("tray", mb.ToMesh("tray"), Mats.Vertex, root, false);
        }

        /// <summary>A tool as the hotbar shows it: the real model, cut short (ToolArt.IconMode) and posed so its working
        /// end reads at a glance: long tools lie diagonally (grip bottom-left, head top-right), guns point right.</summary>
        public static Texture Tool(ToolId t, int tier = 1, int w = 128, int h = 128)
        {
            string k = "t" + (int)t + "_" + tier + "_" + w + (t == ToolId.Hands ? "_c" + Options.Char : "");
            return Get(k, w, h, root => BuildTool(root, t, tier), ToolView);
        }

        static readonly Vector3 ToolView = new Vector3(0.2f, -0.28f, 1f);

        static void BuildTool(Transform root, ToolId t, int tier)
        {
            if (t == ToolId.Hands)
            {
                // an open right hand, fingers up, palm to the viewer (the hand you grab things with)
                var look = CharArt.PlayerLook(NetPlayer.Local != null ? NetPlayer.Local.CharId : Options.Char);
                Color32 skin = look.HandC;
                var mb = new MB();
                HeroArt.Hand(mb, Vector3.zero, Quaternion.Euler(0, 180, -12) * Quaternion.Euler(-90, 0, 0), 1f, 0.08f, skin, true, 0.05f);
                // a cuff so the wrist doesn't end in a cut
                mb.Push(new Vector3(0, -0.02f, 0), Quaternion.identity);
                mb.Cylinder(new Vector3(0, -0.06f, 0), 0.06f, 0.042f, 0.04f, 14, (Color32)look.shirt);
                mb.Pop();
                Mats.MakeObj("hand", mb.ToMesh("icon_hand"), Mats.Vertex, root, false);
                return;
            }
            if (t == ItemDB.BucketTool)
            {
                Mats.MakeObj("travel", PropArt.Get(PM.TCarryTank), Mats.Vertex, root,
                    false).transform.localRotation = Quaternion.Euler(12, 205, 0);
                return;
            }
            GameObject g;
            ToolArt.IconMode = true;
            try { g = ToolArt.Build(t, root, false, tier); }
            finally { ToolArt.IconMode = false; }
            if (g != null) g.transform.localRotation = ToolPose(t, tier);
        }

        /// <summary>Tool models point +z (grip at the origin). Yaw 90 turns +z to screen right, the roll then lifts it.</summary>
        static Quaternion ToolPose(ToolId t, int tier)
        {
            var side = Quaternion.Euler(0, 90, 0);
            switch (t)
            {
                case ToolId.Net: return Quaternion.Euler(0, 0, 45) * side * Quaternion.Euler(0, 0, 70); // hoop turned to the viewer
                case ToolId.Glove: return Quaternion.Euler(0, 0, 45) * side * Quaternion.Euler(0, 0, 80); // the palm to the viewer
                // the yarn fanned out, seen from above
                case ToolId.Mop: return Quaternion.Euler(0, 0, 45) * side * Quaternion.Euler(0, 0, 80);
                case ToolId.Sponge: return Quaternion.Euler(0, 0, 20) * side * Quaternion.Euler(-25, 0, 0);
                case ToolId.Mister:
                case ToolId.Shrink:
                case ToolId.Washer: return Quaternion.Euler(0, 0, 12) * side;
                case ToolId.Pickaxe: return tier >= 2 ? Quaternion.Euler(0, 0, 10) * side : Quaternion.Euler(0, 0, -28) * side;
                case ToolId.Hose: return Quaternion.Euler(0, 0, 35) * side;
                default: return Quaternion.Euler(0, 0, 45) * side;
            }
        }

        /// <summary>A head-and-shoulders portrait of a playable character.</summary>
        public static Texture Char(int i, int w = 256, int h = 256)
        {
            i = CharArt.Clamp(i);
            return Get("char" + i + "_" + w + "x" + h, w, h, root => CharArt.Build(root, CharArt.PlayerLook(i), Layer),
                new Vector3(0.36f, -0.1f, -1f), "HeadMesh");
        }

        static Texture Get(string key, int w, int h, System.Action<Transform> build, Vector3 view, string focus = null)
        {
            var I = Inst;
            // crisp at 1440p and 4K
            if (Offscreen.Height > 1200)
            {
                bool big = Offscreen.Height > 1700;
                w = big ? w * 2 : w * 3 / 2;
                h = big ? h * 2 : h * 3 / 2;
                key += big ? "_x2" : "_x15";
            }
            if (I.pageFrame != Time.frameCount) { I.pageFrame = Time.frameCount; I.pageAt = 0; }
            if (I.cache.TryGetValue(key, out var rt) && rt != null && rt.IsCreated())
            {
                // (still waiting behind another page: it comes along to the front)
                int at = I.queue.Count > 0 ? I.queue.FindIndex(I.pageAt, q => q.rt == rt) : -1;
                if (at < 0) return rt;
                var wait = I.queue[at];
                I.queue.RemoveAt(at);
                I.queue.Insert(I.pageAt++, wait);
                return rt;
            }
            // (drawn with 4x MSAA into a borrowed texture, see Render)
            rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = key };
            rt.Create();
            I.cache[key] = rt;
            I.queue.Insert(I.pageAt++, (key, rt, build, view, focus));
            return rt;
        }

        /// <summary>Tests: the names of finished icons with nothing in them, and how many there are in all.</summary>
        public static string Empty(out int all)
        {
            var sb = new System.Text.StringBuilder();
            all = 0;
            var I = Inst;
            var old = RenderTexture.active;
            var waiting = new HashSet<RenderTexture>();
            foreach (var q in I.queue) waiting.Add(q.rt);
            foreach (var kv in I.cache)
            {
                var rt = kv.Value;
                if (rt == null || !rt.IsCreated() || waiting.Contains(rt)) continue;
                all++;
                RenderTexture.active = rt;
                var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
                bool any = false;
                foreach (var p in t.GetPixels32()) if (p.a > 40) { any = true; break; }
                Destroy(t);
                if (!any) sb.Append(' ').Append(kv.Key);
            }
            RenderTexture.active = old;
            return sb.ToString();
        }

        void LateUpdate()
        {
            int n = 0;
            while (queue.Count > 0 && n < 3)
            {
                var q = queue[0];
                queue.RemoveAt(0);
                pageAt = Mathf.Max(0, pageAt - 1);
                Render(q.rt, q.build, q.view, q.focus);
                n++;
            }
        }

        void Render(RenderTexture rt, System.Action<Transform> build, Vector3 view, string focus)
        {
            var root = new GameObject("IconStage").transform;
            root.position = Stage;
            try { build(root); }
            catch (System.Exception e) { Debug.LogWarning("[TF] icon build failed: " + e.Message); }
            var b = new Bounds(Stage, Vector3.zero);
            bool any = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.gameObject.layer = Layer;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (focus != null && r.name != focus) continue; // frame this part only, the rest may run out of the picture
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any && focus != null)
            {
                float s = Mathf.Max(b.extents.x, b.extents.y) * 0.98f; // a square round the head, with a bit of collar
                b = new Bounds(b.center + Vector3.down * s * 0.2f, new Vector3(s * 1.5f, s * 2.1f, s * 1.5f));
            }
            foreach (var c in root.GetComponentsInChildren<Collider>()) c.enabled = false;
            if (any)
            {
                var dir = view.normalized;
                cam.transform.position = b.center - dir * 8f;
                cam.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                // fit bounds in view
                float aspect = rt.width / (float)rt.height;
                Vector3 ext = b.extents;
                float maxProj = 0, maxProjX = 0;
                for (int i = 0; i < 8; i++)
                {
                    var corner =
                        b.center + Vector3.Scale(ext, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var lp = cam.transform.InverseTransformPoint(corner);
                    maxProj = Mathf.Max(maxProj, Mathf.Abs(lp.y));
                    maxProjX = Mathf.Max(maxProjX, Mathf.Abs(lp.x));
                }
                cam.orthographicSize = Mathf.Max(maxProj, maxProjX / aspect) * 1.12f + 0.001f;
                cam.aspect = aspect;
                var tmp = RenderTexture.GetTemporary(rt.width, rt.height, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default,
                    4);
                cam.targetTexture = tmp;
                // studio light: the same bright key and ambient whatever the time of day (an icon first drawn at a night
                // job stayed dark for the rest of the session)
                var aSky = Shader.GetGlobalVector("_TF_AmbientSky");
                var aGround = Shader.GetGlobalVector("_TF_AmbientGround");
                var sun = Boot.Sun;
                Quaternion sRot = Quaternion.identity;
                Color sCol = Color.white;
                float sInt = 1f;
                bool sOn = true;
                if (sun != null)
                {
                    sRot = sun.transform.rotation;
                    sCol = sun.color;
                    sInt = sun.intensity;
                    sOn = sun.enabled;
                    sun.enabled = true;
                    sun.transform.rotation = Quaternion.LookRotation(dir + new Vector3(0.5f, -0.9f, 0.2f), Vector3.up);
                    // skin and white hats burn out in the full key light
                    sun.color = new Color(1f, 0.97f, 0.92f);
                    sun.intensity = focus != null || rt.name.StartsWith("ic", System.StringComparison.Ordinal) ? 0.86f : 1.15f;
                }
                float amb = focus != null ? 0.78f : 1f;
                Mats.SetAmbient(new Color(0.6f, 0.66f, 0.8f) * amb, new Color(0.38f, 0.34f, 0.34f) * amb);
                cam.Render();
                Mats.SetAmbient(aSky, aGround);
                if (sun != null)
                {
                    sun.transform.rotation = sRot;
                    sun.color = sCol;
                    sun.intensity = sInt;
                    sun.enabled = sOn;
                }
                cam.targetTexture = null;
                // (Blit leaves its target active, and the next clear of "the screen" wiped the icon drawn last)
                var active = RenderTexture.active;
                Graphics.Blit(tmp, rt);
                RenderTexture.active = active == tmp ? null : active;
                RenderTexture.ReleaseTemporary(tmp);
            }
            root.gameObject.SetActive(false);
            Destroy(root.gameObject);
        }
    }
}
