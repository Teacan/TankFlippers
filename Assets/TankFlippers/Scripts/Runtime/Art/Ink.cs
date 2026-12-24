using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace TF
{
    /// <summary>The black lines, in two cheap steps: first every pixel's own "is there an edge" (9 samples), then the soft line from it and
    /// its eight neighbours, multiplied onto the picture. The same picture as pass 0 of TF_Outline.shader (which reads 33 depths and 33
    /// normals for every pixel and needs a copy of the picture), at less than half the price. Takes the place of the asset's "TF Outline"
    /// feature while the game runs; the asset itself is left alone (Install / Restore).</summary>
    public sealed class InkFeature : ScriptableRendererFeature
    {
        public Material mat;
        InkPass pass;
        /// <summary>The Outline option.</summary>
        public static bool On = true;

        public override void Create()
        {
            pass = new InkPass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents, requiresIntermediateTexture = true };
            pass.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            var type = data.cameraData.cameraType;
            if (!On || mat == null || type == CameraType.Preview || type == CameraType.Reflection) return;
            pass.mat = mat;
            renderer.EnqueuePass(pass);
        }

        sealed class InkPass : ScriptableRenderPass
        {
            public Material mat;
            readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            static readonly int _Ink = Shader.PropertyToID("_TF_Ink"), _ScaleBias = Shader.PropertyToID("_BlitScaleBias");
            sealed class Data { public Material mat; public MaterialPropertyBlock mpb; public TextureHandle ink; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                var color = res.activeColorTexture;
                if (!color.IsValid() || !res.cameraDepthTexture.IsValid() || !res.cameraNormalsTexture.IsValid()) return;
                var d = graph.GetTextureDesc(res.cameraColor);
                d.name = "_TFInk";
                d.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm;
                d.depthBufferBits = DepthBits.None;
                d.msaaSamples = MSAASamples.None;
                d.bindTextureMS = false;
                d.clearBuffer = false;
                d.filterMode = FilterMode.Point;
                d.useMipMap = false;
                d.enableRandomWrite = false;
                var ink = graph.CreateTexture(d);
                using (var b = graph.AddRasterRenderPass<Data>("TF Ink edges", out var data))
                {
                    data.mat = mat;
                    data.mpb = mpb;
                    b.UseTexture(res.cameraDepthTexture);
                    b.UseTexture(res.cameraNormalsTexture);
                    b.SetRenderAttachment(ink, 0, AccessFlags.WriteAll);
                    b.SetRenderFunc(static (Data x, RasterGraphContext c) =>
                    {
                        x.mpb.Clear();
                        x.mpb.SetVector(_ScaleBias, new Vector4(1, 1, 0, 0));
                        c.cmd.DrawProcedural(Matrix4x4.identity, x.mat, 1, MeshTopology.Triangles, 3, 1, x.mpb);
                    });
                }
                using (var b = graph.AddRasterRenderPass<Data>("TF Ink", out var data))
                {
                    data.mat = mat;
                    data.mpb = mpb;
                    data.ink = ink;
                    b.UseTexture(ink);
                    b.UseTexture(res.cameraNormalsTexture);
                    b.SetRenderAttachment(color, 0, AccessFlags.ReadWrite);
                    b.SetRenderFunc(static (Data x, RasterGraphContext c) =>
                    {
                        x.mpb.Clear();
                        x.mpb.SetVector(_ScaleBias, new Vector4(1, 1, 0, 0));
                        x.mpb.SetTexture(_Ink, x.ink);
                        c.cmd.DrawProcedural(Matrix4x4.identity, x.mat, 2, MeshTopology.Triangles, 3, 1, x.mpb);
                    });
                }
            }
        }

        // ---------------- in place of the asset's own feature, and what each quality level leaves out
        static ScriptableRendererData owner;
        static ScriptableRendererFeature was, shade;
        static int at;
        static InkFeature mine;
        static bool shadeOn, hooked;

        public static void Install()
        {
            if (mine != null) return;
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null) return;
            foreach (var rd in asset.rendererDataList)
            {
                if (rd == null) continue;
                at = rd.rendererFeatures.FindIndex(f => f != null && f.name == "TF Outline");
                shade = rd.rendererFeatures.Find(f => f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion");
                if (shade != null) shadeOn = shade.isActive;
                owner = rd;
                if (at < 0 || !(rd.rendererFeatures[at] is FullScreenPassRendererFeature old) || old.passMaterial == null
                    || old.passMaterial.passCount < 3)
                    break;
                mine = CreateInstance<InkFeature>();
                mine.name = "TF Ink";
                mine.hideFlags = HideFlags.DontSave;
                mine.mat = old.passMaterial;
                was = old;
                rd.rendererFeatures[at] = mine;
                rd.SetDirty();
                break;
            }
            if (!hooked) { hooked = true; Application.quitting += Restore; }
        }

        /// <summary>In the editor the renderer asset is the real one: everything back as it was.</summary>
        static void Restore()
        {
            if (owner == null) return;
            if (mine != null)
            {
                int i = owner.rendererFeatures.IndexOf(mine);
                if (i >= 0) owner.rendererFeatures[i] = was;
                Destroy(mine);
                mine = null;
            }
            if (shade != null) shade.SetActive(shadeOn);
            owner.SetDirty();
            owner = null;
        }

        /// <summary>Tests: the old one-step lines instead, to compare the two.</summary>
        public static void Old(bool on)
        {
            if (owner == null || mine == null) return;
            int i = owner.rendererFeatures.FindIndex(f => f == mine || f == was);
            owner.rendererFeatures[i] = on ? was : mine;
            owner.SetDirty();
        }

        /// <summary>The soft shade in corners: 0 none, 1 at half size, 2 full.</summary>
        public static void Shade(int level)
        {
            // (since URP 17.7 its settings come from the volumes, not from the feature)
            if (shade == null) return;
            shade.SetActive(shadeOn && level > 0);
            if (Boot.PostVolume == null || Boot.PostVolume.sharedProfile == null) return;
            var prof = Boot.PostVolume.sharedProfile;
            // (its public property sets the value, but not the tick that makes it count)
            if (!prof.TryGet<ScreenSpaceAmbientOcclusionVolumeOverride>(out var v))
                v = prof.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(false);
            (typeof(ScreenSpaceAmbientOcclusionVolumeOverride).GetField("m_Downsample",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(
                    v) as BoolParameter)?.Override(level == 1);
        }
    }
}
