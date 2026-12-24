using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>The look of the aquascapes (TF_Natural.shader): the pictures of stone, wood, soil, moss and leaves made in Blender
    /// (Tools/blender/s_tex.py, s_leaf.py -> Resources/Scape), stacked into texture arrays, so that one material draws every
    /// piece.</summary>
    public static class NatArt
    {
        /// <summary>The solids in the order of their layers (SOLIDS in s_tex.py).</summary>
        public static readonly string[] Solids = { "river", "shard", "boulder", "slate", "cork", "soil", "sand", "drift", "bark", "moss",
            "gravel" };
        static readonly string[] Leaves = { "moss", "leaf", "pond" };
        // how deep the relief of each one looks
        static readonly float[] Depth = { 5f, 8f, 7f, 8f, 9f, 9f, 5f, 7f, 9f, 9f, 11f };
        /// <summary>Slice of a solid laid on from three sides (floors and walls wear one for the whole mesh: `Solid`).</summary>
        public static int Slice(string solid) => 1 + System.Array.IndexOf(Solids, solid);

        static Shader shader;
        static Texture2DArray tex, leaf;
        static RenderTexture nrm;
        static Material mat, land;

        static Texture2DArray Stack(string pre, string[] names, TextureWrapMode wrap)
        {
            Texture2DArray a = null;
            for (int i = 0; i < names.Length; i++)
            {
                var t = Resources.Load<Texture2D>("Scape/" + pre + names[i]);
                if (t == null) { Debug.LogError("[TF] no picture " + pre + names[i]); continue; }
                if (a == null)
                    a = new Texture2DArray(t.width, t.height, names.Length, t.format, t.mipmapCount, false)
                        { name = "nat_" + pre, wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                if (t.width == a.width && t.height == a.height && t.format == a.format) Graphics.CopyTexture(t, 0, a, i);
                else Debug.LogError("[TF] " + t.name + " is " + t.width + " " + t.format + ", not " + a.width + " " + a.format);
            }
            return a;
        }

        /// <summary>Loads everything once (behind the title screen).</summary>
        public static void Init()
        {
            if (shader != null && tex != null && nrm != null && nrm.IsCreated()) return;
            shader = Resources.Load<Shader>("Shaders/TF_Natural");
            if (shader == null) { Debug.LogError("[TF] Natural shader missing"); shader = Mats.ToonShader; }
            tex = Stack("N_", Solids, TextureWrapMode.Repeat);
            leaf = Stack("L_", Leaves, TextureWrapMode.Clamp);
            if (tex == null) return;
            var hn = Resources.Load<Shader>("Shaders/TF_HeightNormal");
            var was = RenderTexture.active;
            nrm = new RenderTexture(new RenderTextureDescriptor(tex.width, tex.height, RenderTextureFormat.ARGB32, 0)
                { dimension = TextureDimension.Tex2DArray, volumeDepth = Solids.Length, useMipMap = true, autoGenerateMips = false,
                    sRGB = false }) { name = "nat_normals", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear,
                        anisoLevel = 4 };
            nrm.Create();
            var m = new Material(hn);
            for (int i = 0; i < Solids.Length; i++)
            {
                var t = Resources.Load<Texture2D>("Scape/N_" + Solids[i]);
                if (t == null) continue;
                m.SetFloat("_Depth", Depth[i]);
                m.SetTexture("_MainTex", t);
                Graphics.Blit(t, nrm, m, 0, i);
            }
            nrm.GenerateMips();
            RenderTexture.active = was;
            Object.Destroy(m);
            Shader.SetGlobalTexture("_NatTex", tex);
            Shader.SetGlobalTexture("_NatNrm", nrm);
            Shader.SetGlobalTexture("_NatLeaf", leaf);
        }

        static Material New(string name, float sway, float max)
        {
            Init();
            var m = new Material(shader) { name = name };
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.SetFloat("_Sway", sway);
            m.SetFloat("_SwayFreq", 11f);
            m.SetFloat("_LightMax", max);
            return m;
        }

        /// <summary>Every piece of an aquascape. Its mesh says what is stone, wood or leaf; the loose ends move in the water.</summary>
        public static Material Mat
        {
            get
            {
                Init();
                if (mat == null) mat = New("Natural", 0.0045f, 1.35f);
                return mat;
            }
        }

        /// <summary>The same without the current: pieces for terrariums, and what stands on a shelf.</summary>
        public static Material Still
        {
            get
            {
                Init();
                if (land == null) land = New("NaturalStill", 0f, 1.35f);
                return land;
            }
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> solid =
            new System.Collections.Generic.Dictionary<string, Material>();

        /// <summary>One solid for a whole mesh that has other plans for its uvs (tank floors). `k` = repeats per metre.</summary>
        public static Material Solid(string name, float k, float max, float gloss = 0.6f)
        {
            string key = name + k + "_" + max;
            if (solid.TryGetValue(key, out var m) && m != null) return m;
            m = New("Natural_" + key, 0f, max);
            m.SetFloat("_Slice", Slice(name));
            m.SetFloat("_TileK", k);
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Cull", (float)CullMode.Back);
            return solid[key] = m;
        }
    }
}
