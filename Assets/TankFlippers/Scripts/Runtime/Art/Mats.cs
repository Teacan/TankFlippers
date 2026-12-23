using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>Material factory and global shader parameters.</summary>
    public static class Mats
    {
        public static Shader ToonShader, GlassShader, WaterShader, ParticleShader, SkyShader, OutlineShader;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static bool inited;

        public static readonly int _BaseColor = Shader.PropertyToID("_BaseColor");
        public static readonly int _BaseMap = Shader.PropertyToID("_BaseMap");
        public static readonly int _DirtVol = Shader.PropertyToID("_DirtVol");
        public static readonly int _DirtMin = Shader.PropertyToID("_DirtMin");
        public static readonly int _DirtSize = Shader.PropertyToID("_DirtSize");
        public static readonly int _DirtEnabled = Shader.PropertyToID("_DirtEnabled");
        public static readonly int _DirtAmount = Shader.PropertyToID("_DirtAmount");
        public static readonly int _DirtColor = Shader.PropertyToID("_DirtColor");
        public static readonly int _DirtColor2 = Shader.PropertyToID("_DirtColor2");
        public static readonly int _Highlight = Shader.PropertyToID("_Highlight");
        public static readonly int _DirtReveal = Shader.PropertyToID("_DirtReveal");
        public static readonly int _SwimAmp = Shader.PropertyToID("_SwimAmp");
        public static readonly int _SwimFreq = Shader.PropertyToID("_SwimFreq");
        public static readonly int _SwimSpeed = Shader.PropertyToID("_SwimSpeed");
        public static readonly int _SwimPhase = Shader.PropertyToID("_SwimPhase");
        public static readonly int _SwimHead = Shader.PropertyToID("_SwimHead");
        public static readonly int _SwimTail = Shader.PropertyToID("_SwimTail");
        public static readonly int _FlapAmp = Shader.PropertyToID("_FlapAmp");
        public static readonly int _WaterHeight = Shader.PropertyToID("_WaterHeight");
        public static readonly int _CausticStrength = Shader.PropertyToID("_CausticStrength");
        public static readonly int _ViewModel = Shader.PropertyToID("_ViewModel");
        public static readonly int _Murk = Shader.PropertyToID("_Murk");
        public static readonly int _Wet = Shader.PropertyToID("_Wet");
        public static readonly int _Pale = Shader.PropertyToID("_Pale");
        public static readonly int _EmissionColor = Shader.PropertyToID("_EmissionColor");
        public static readonly int _ShallowColor = Shader.PropertyToID("_ShallowColor");
        public static readonly int _DeepColor = Shader.PropertyToID("_DeepColor");

        public static void Init()
        {
            if (inited) return;
            inited = true;
            ToonShader = Resources.Load<Shader>("Shaders/TF_Toon");
            GlassShader = Resources.Load<Shader>("Shaders/TF_Glass");
            WaterShader = Resources.Load<Shader>("Shaders/TF_Water");
            ParticleShader = Resources.Load<Shader>("Shaders/TF_Particle");
            SkyShader = Resources.Load<Shader>("Shaders/TF_Sky");
            OutlineShader = Resources.Load<Shader>("Shaders/TF_Outline");
            if (ToonShader == null) Debug.LogError("[TF] Toon shader missing");
            SetAmbient(new Color(0.55f, 0.62f, 0.78f), new Color(0.35f, 0.3f, 0.3f));
        }

        public static void SetAmbient(Color sky, Color ground)
        {
            Shader.SetGlobalVector("_TF_AmbientSky", (Vector4)sky);
            Shader.SetGlobalVector("_TF_AmbientGround", (Vector4)ground);
        }

        /// <summary>White vertex-coloured toon material (most props/environment).</summary>
        public static Material Vertex => Toon(Color.white);
        public static Material VertexCullOff => Toon(Color.white, cullOff: true);
        static Material noInk;
        /// <summary>Vertex colours, two-sided, drawn after the glass and the water and left alone by the ink outline: for things
        /// so small that the line would swallow them (food flakes, hearts).</summary>
        public static Material NoInk
        {
            get
            {
                if (noInk == null) noInk = new Material(VertexCullOff) { name = "NoInk", renderQueue = 3060 };
                return noInk;
            }
        }

        static Material clear, clearVm;
        /// <summary>See-through plastic and cloth on tools (vertex alpha = opacity). Drawn before the tank's water and glass, so a
        /// tool inside a tank sits behind them; without an ink line of its own.</summary>
        public static Material Clear
        {
            get { if (clear == null) clear = new Material(Particle(null, false)) { name = "Clear", renderQueue = 2950 }; return clear; }
        }
        /// <summary>The same for the tool in your own hand (view model depth).</summary>
        public static Material ClearVm
        {
            get { if (clearVm == null) { clearVm = new Material(Particle(null, false)) { name = "ClearVm", renderQueue = 3070 }; clearVm.SetFloat(_ViewModel, 1f); } return clearVm; }
        }

        public static Material Toon(Color c, Texture tex = null, bool cullOff = false, float rim = 0.28f, float spec = 0.06f, string tag = null)
        {
            Init();
            string key = "toon_" + ColorUtility.ToHtmlStringRGBA(c) + "_" + (tex != null ? tex.GetHashCode().ToString() : "n") + (cullOff ? "_co" : "") + "_" + rim + "_" + spec + (tag ?? "");
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(ToonShader) { name = key };
            m.SetColor(_BaseColor, c);
            if (tex != null) m.SetTexture(_BaseMap, tex);
            if (cullOff) m.SetFloat("_Cull", (float)CullMode.Off);
            m.SetColor("_RimColor", new Color(1, 1, 1, rim));
            m.SetColor("_SpecColor2", new Color(1, 1, 1, spec > 0 ? 0.3f : 0f));
            m.SetFloat("_SpecSize", spec);
            m.enableInstancing = false;
            cache[key] = m;
            return m;
        }

        /// <summary>Big plain faces (floors, walls) that must lose against whatever is stuck flush onto them: `rank` 1, 2, 3...
        /// pushes the surface back a hair in the depth buffer (surfaces of the same rank in one plane would still fight).</summary>
        public static Material Behind(Material m, int rank) { m.SetFloat("_ZBack", rank * 1e-5f); return m; }

        /// <summary>Vertex colours like <see cref="Vertex"/>, but losing against rank-0 things in the same plane.</summary>
        public static Material VertexBack(int rank) => Behind(Toon(Color.white, tag: "back" + rank), rank);

        /// <summary>For what lives under a tank's lamp (backdrops, floors): takes this much light at most, so its colours never burn out.</summary>
        public static Material Lamplit(Material m, float max = 1f) { m.SetFloat("_LightMax", max); return m; }
        /// <summary>The floor of a tank.</summary>
        public static Material Bed => Lamplit(Toon(Color.white, null, false, 0.05f, 0f, "bed"), 1.12f);

        /// <summary>Unique toon material (not cached) for objects that need per-instance properties set on the material itself.</summary>
        public static Material ToonUnique(Color c, Texture tex = null, bool cullOff = false)
        {
            Init();
            var m = new Material(ToonShader);
            m.SetColor(_BaseColor, c);
            if (tex != null) m.SetTexture(_BaseMap, tex);
            if (cullOff) m.SetFloat("_Cull", (float)CullMode.Off);
            return m;
        }

        public static Material Glass()
        {
            Init();
            return new Material(GlassShader) { name = "Glass" };
        }

        public static Material Water()
        {
            Init();
            return new Material(WaterShader) { name = "Water" };
        }

        public static Material Particle(Texture tex, bool additive)
        {
            Init();
            string key = "part_" + (tex != null ? tex.name : "n") + (additive ? "_add" : "_a");
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(ParticleShader) { name = key };
            if (tex != null) m.SetTexture(_BaseMap, tex);
            if (additive) { m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); }
            else { m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); }
            cache[key] = m;
            return m;
        }

        public static Material Sky(Color top, Color horizon, Color bottom, float clouds, float stars)
        {
            Init();
            var m = new Material(SkyShader) { name = "Sky" };
            m.SetColor("_TopColor", top);
            m.SetColor("_HorizonColor", horizon);
            m.SetColor("_BottomColor", bottom);
            m.SetFloat("_CloudAmount", clouds);
            m.SetFloat("_Stars", stars);
            return m;
        }

        // -------------------------------------------------------------- helpers
        public static GameObject MakeObj(string name, Mesh mesh, Material mat, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static GameObject MakeObj(string name, Mesh mesh, Material[] mats, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out var c);
            return c;
        }

        public static Color32 C32(string h) => (Color32)Hex(h);

        public static Color Shade(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);
        public static Color32 Shade(Color32 c, float f) => new Color32((byte)Mathf.Clamp(c.r * f, 0, 255), (byte)Mathf.Clamp(c.g * f, 0, 255), (byte)Mathf.Clamp(c.b * f, 0, 255), c.a);
        public static Color32 Glow(Color32 c) => new Color32(c.r, c.g, c.b, 0); // vertex alpha 0 = emissive
    }
}
