using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TF
{
    /// <summary>The game without a window (-batchmode), for the automated tests: nothing opens on the desktop, no sound, few
    /// frames a second. The world is drawn tiny until a picture is wanted, the interface into a texture of its own; `Save`
    /// lays the two over each other exactly as the screen would.</summary>
    public static class Offscreen
    {
        public static bool On => Application.isBatchMode;
        /// <summary>The size of the (imagined) screen: use these instead of Screen.width / height.</summary>
        public static int Width => On ? w : Screen.width;
        public static int Height => On ? h : Screen.height;
        public const int Fps = 30;
        static int w = 1920, h = 1080;
        static RenderTexture full, tiny, ui;
        static Camera world, face;
        static readonly List<(ScriptableRendererFeature f, bool on)> feats = new List<(ScriptableRendererFeature, bool)>();

        public static void Setup(Camera cam)
        {
            if (!On || full != null) return;
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++)
            {
                if (a[i] == "-screen-width" && int.TryParse(a[i + 1], out int x)) w = x;
                if (a[i] == "-screen-height" && int.TryParse(a[i + 1], out int y)) h = y;
            }
            full = new RenderTexture(w, h, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Shot" };
            tiny = new RenderTexture(Mathf.Max(16, w / 5), Mathf.Max(9, h / 5), 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { name = "Idle" };
            ui = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Interface" };
            world = cam;
            world.targetTexture = tiny;
            // (far from everything else)
            var g = new GameObject("InterfaceCamera");
            Object.DontDestroyOnLoad(g);
            g.transform.position = new Vector3(0, -4000, 0);
            face = g.AddComponent<Camera>();
            face.orthographic = true;
            face.orthographicSize = 5;
            face.nearClipPlane = 0.1f;
            face.farClipPlane = 50;
            face.allowHDR = false;
            face.allowMSAA = false;
            face.clearFlags = CameraClearFlags.SolidColor;
            face.backgroundColor = Color.clear;
            face.targetTexture = ui;
            face.depth = 10;
            var d = g.AddComponent<UniversalAdditionalCameraData>();
            d.renderPostProcessing = false;
            d.renderShadows = false;
            d.requiresColorOption = CameraOverrideOption.Off;
            d.requiresDepthOption = CameraOverrideOption.Off;
            RenderPipelineManager.beginCameraRendering += Before;
            RenderPipelineManager.endCameraRendering += After;
            AudioListener.volume = Boot.HasArg("sound") ? 1 : 0;
        }

        // outlines and the underwater pass are for the world only (they would also fill the interface's empty background)
        static void Before(ScriptableRenderContext c, Camera cam)
        {
            if (cam != face || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return;
            feats.Clear();
            foreach (var rd in urp.rendererDataList) if (rd != null)
                foreach (var f in rd.rendererFeatures) if (f != null)
                {
                    feats.Add((f, f.isActive));
                    f.SetActive(false);
                }
        }

        static void After(ScriptableRenderContext c, Camera cam)
        {
            if (cam != face) return;
            foreach (var (f, on) in feats) if (f != null) f.SetActive(on);
            feats.Clear();
        }

        /// <summary>Puts a canvas before the interface camera.</summary>
        public static void Adopt(Canvas c)
        {
            if (!On) return;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = face;
            c.planeDistance = 10;
        }

        /// <summary>From now on the world is measured at full size (true) or tiny again.</summary>
        public static void Aim(bool big) { if (world != null) world.targetTexture = big ? full : tiny; }

        /// <summary>Without a window Unity draws nothing by itself: this draws one picture of the world and the interface.</summary>
        public static void Draw()
        {
            Canvas.ForceUpdateCanvases();
            if (world != null) world.Render();
            face.Render();
        }

        static Color32[] Read(RenderTexture rt)
        {
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
            RenderTexture.active = old;
            var px = t.GetPixels32();
            Object.Destroy(t);
            return px;
        }

        public static void Save(string path)
        {
            var a = Read(full);
            var b = Read(ui);
            // the interface comes premultiplied; blend in linear light, like the graphics card does
            var lin = new float[256];
            for (int i = 0; i < 256; i++) lin[i] = Mathf.GammaToLinearSpace(i / 255f);
            var back = new byte[4096];
            for (int i = 0; i < 4096; i++) back[i] = (byte)Mathf.RoundToInt(255f * Mathf.LinearToGammaSpace(i / 4095f));
            byte Mix(byte wo, byte ui_, float k) => back[Mathf.Min(4095, (int)((lin[ui_] + lin[wo] * k) * 4095f + 0.5f))];
            for (int i = 0; i < a.Length; i++)
            {
                var u = b[i];
                if (u.a == 0 && u.r == 0 && u.g == 0 && u.b == 0) { a[i].a = 255; continue; }
                float k = 1f - u.a / 255f;
                var o = a[i];
                a[i] = new Color32(Mix(o.r, u.r, k), Mix(o.g, u.g, k), Mix(o.b, u.b, k), 255);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(a);
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.Destroy(t);
        }
    }
}
