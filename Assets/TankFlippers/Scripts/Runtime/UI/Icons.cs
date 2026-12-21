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
        Light key;
        readonly Dictionary<string, RenderTexture> cache = new Dictionary<string, RenderTexture>();
        readonly Queue<(string key, RenderTexture rt, System.Action<Transform> build, Vector3 view)> queue = new Queue<(string, RenderTexture, System.Action<Transform>, Vector3)>();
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
                inst.cam.nearClipPlane = 0.01f; inst.cam.farClipPlane = 20f;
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
                r.sharedMaterials = new[] { vis.body, vis.parts };
                var mpb = new MaterialPropertyBlock();
                mpb.SetFloat(Mats._SwimAmp, 0); mpb.SetFloat(Mats._FlapAmp, 0);
                r.SetPropertyBlock(mpb);
            }, new Vector3(-1, 0.12f, 0.25f));
        }

        public static Texture Item(ItemDef d, int w = 128, int h = 128)
        {
            string k = "i" + d.id + "_" + w;
            return Get(k, w, h, root =>
            {
                if (d.cat == ItemCat.Tool) { BuildTool(root, d.tool, Mathf.Max(1, d.tier)); return; }
                var mesh = PropArt.Get(d.model);
                var go = new GameObject("icon");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Vertex;
            }, new Vector3(-0.8f, 0.55f, -1f));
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
                Color32 skin = look.robot ? Mats.C32("8a98a8") : (Color32)look.skin;
                var mb = new MB();
                BodyArt.Hand(mb, Vector3.zero, Quaternion.Euler(0, 180, -12) * Quaternion.Euler(-90, 0, 0), 1f, 0.08f, skin);
                // a cuff so the wrist doesn't end in a cut
                mb.Push(new Vector3(0, -0.02f, 0), Quaternion.identity);
                mb.Cylinder(new Vector3(0, -0.06f, 0), 0.06f, 0.042f, 0.04f, 14, (Color32)look.shirt);
                mb.Pop();
                Mats.MakeObj("hand", mb.ToMesh("icon_hand"), Mats.Vertex, root, false);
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
                case ToolId.Sponge: return Quaternion.Euler(0, 0, 20) * side * Quaternion.Euler(-25, 0, 0);
                case ToolId.Scraper: return Quaternion.Euler(0, 0, 40) * side * Quaternion.Euler(0, 0, 90);
                case ToolId.Shrink:
                case ToolId.Washer: return Quaternion.Euler(0, 0, 12) * side;
                case ToolId.Pickaxe: return tier >= 2 ? Quaternion.Euler(0, 0, 10) * side : Quaternion.Euler(0, 0, -28) * side;
                case ToolId.Hose: return Quaternion.Euler(0, 0, 35) * side;
                default: return Quaternion.Euler(0, 0, 45) * side;
            }
        }

        static Texture Get(string key, int w, int h, System.Action<Transform> build, Vector3 view)
        {
            var I = Inst;
            if (I.cache.TryGetValue(key, out var rt) && rt != null && rt.IsCreated()) return rt;
            rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = key };
            rt.Create();
            I.cache[key] = rt;
            I.queue.Enqueue((key, rt, build, view));
            return rt;
        }

        void LateUpdate()
        {
            int n = 0;
            while (queue.Count > 0 && n < 6)
            {
                var q = queue.Dequeue();
                Render(q.rt, q.build, q.view);
                n++;
            }
        }

        void Render(RenderTexture rt, System.Action<Transform> build, Vector3 view)
        {
            var root = new GameObject("IconStage").transform;
            root.position = Stage;
            try { build(root); }
            catch (System.Exception e) { Debug.LogWarning("[TF] icon build failed: " + e.Message); }
            var b = new Bounds(Stage, Vector3.zero); bool any = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.gameObject.layer = Layer;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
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
                    var corner = b.center + Vector3.Scale(ext, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var lp = cam.transform.InverseTransformPoint(corner);
                    maxProj = Mathf.Max(maxProj, Mathf.Abs(lp.y));
                    maxProjX = Mathf.Max(maxProjX, Mathf.Abs(lp.x));
                }
                cam.orthographicSize = Mathf.Max(maxProj, maxProjX / aspect) * 1.12f + 0.001f;
                cam.aspect = aspect;
                cam.targetTexture = rt;
                // studio light: the same bright key and ambient whatever the time of day (an icon first drawn at a night
                // job stayed dark for the rest of the session)
                var aSky = Shader.GetGlobalVector("_TF_AmbientSky"); var aGround = Shader.GetGlobalVector("_TF_AmbientGround");
                var sun = Boot.Sun; Quaternion sRot = Quaternion.identity; Color sCol = Color.white; float sInt = 1f; bool sOn = true;
                if (sun != null)
                {
                    sRot = sun.transform.rotation; sCol = sun.color; sInt = sun.intensity; sOn = sun.enabled; sun.enabled = true;
                    sun.transform.rotation = Quaternion.LookRotation(dir + new Vector3(0.5f, -0.9f, 0.2f), Vector3.up);
                    sun.color = new Color(1f, 0.97f, 0.92f); sun.intensity = 1.15f;
                }
                Mats.SetAmbient(new Color(0.6f, 0.66f, 0.8f), new Color(0.38f, 0.34f, 0.34f));
                cam.Render();
                Mats.SetAmbient(aSky, aGround);
                if (sun != null) { sun.transform.rotation = sRot; sun.color = sCol; sun.intensity = sInt; sun.enabled = sOn; }
                cam.targetTexture = null;
            }
            root.gameObject.SetActive(false);
            Destroy(root.gameObject);
        }
    }
}
