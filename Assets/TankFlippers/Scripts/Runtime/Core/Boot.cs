using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TF
{
    /// <summary>Rendering + test helpers shared by everything (camera, sun, post processing, screenshots).</summary>
    public static class Boot
    {
        public static Camera Cam;
        public static Light Sun;
        public static Volume PostVolume;
        public static Material SkyMat;
        /// <summary>The picture as it comes out of the camera (the photo filters start from here).</summary>
        public const float Exposure = 0.05f, Contrast = 15f, Saturation = 18f;
        static readonly Dictionary<string, string> args = new Dictionary<string, string>();
        static bool parsed;

        public static string Arg(string key, string def = null)
        {
            if (!parsed)
            {
                parsed = true;
                var a = Environment.GetCommandLineArgs();
                for (int i = 0; i < a.Length; i++)
                {
                    if (!a[i].StartsWith("-tf_")) continue;
                    string v = i + 1 < a.Length && !a[i + 1].StartsWith("-") ? a[i + 1] : "1";
                    args[a[i].Substring(4)] = v;
                }
            }
            return args.TryGetValue(key, out var r) ? r : def;
        }

        public static bool HasArg(string key) => Arg(key) != null;

        public static void SetupRendering()
        {
            Mats.Init();
            Fx.Init();
            if (Cam == null)
            {
                var cg = new GameObject("MainCamera");
                UnityEngine.Object.DontDestroyOnLoad(cg);
                cg.tag = "MainCamera";
                Cam = cg.AddComponent<Camera>();
                Cam.nearClipPlane = 0.03f;
                Cam.farClipPlane = Far;
                Cam.fieldOfView = 72f;
                Cam.allowMSAA = true;
                Cam.allowHDR = true;
                cg.AddComponent<AudioListener>();
                var data = cg.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.None;
                data.requiresDepthTexture = true;
                data.renderShadows = true;
            }
            Underwater.Ensure(Cam);
            Offscreen.Setup(Cam);
            if (Sun == null)
            {
                var sg = new GameObject("Sun");
                UnityEngine.Object.DontDestroyOnLoad(sg);
                Sun = sg.AddComponent<Light>();
                Sun.type = LightType.Directional;
                Sun.shadows = LightShadows.Soft;
                Sun.shadowStrength = 0.85f;
                Sun.intensity = 1.25f;
                Sun.color = new Color(1f, 0.95f, 0.86f);
                sg.transform.rotation = Quaternion.Euler(48, -35, 0);
                RenderSettings.sun = Sun;
            }
            if (PostVolume == null)
            {
                var vg = new GameObject("PostFX");
                UnityEngine.Object.DontDestroyOnLoad(vg);
                PostVolume = vg.AddComponent<Volume>();
                PostVolume.isGlobal = true;
                PostVolume.priority = 10;
                var prof = ScriptableObject.CreateInstance<VolumeProfile>();
                var bloom = prof.Add<Bloom>(true);
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(0.55f);
                bloom.scatter.Override(0.65f);
                var tone = prof.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.Neutral);
                var ca = prof.Add<ColorAdjustments>(true);
                ca.saturation.Override(Saturation);
                ca.contrast.Override(Contrast);
                ca.postExposure.Override(Exposure);
                var vig = prof.Add<Vignette>(true);
                vig.intensity.Override(0.22f);
                vig.smoothness.Override(0.45f);
                var wb = prof.Add<WhiteBalance>(true);
                wb.temperature.Override(4f);
                PostVolume.sharedProfile = prof;
            }
            for (int i = 0; i < 32; i++)
            {
                Physics.IgnoreLayerCollision(Layers.ViewModel, i, true);
                Physics.IgnoreLayerCollision(Layers.Water, i, true);
                Physics.IgnoreLayerCollision(Layers.Fish, i, true);
                Physics.IgnoreLayerCollision(Layers.PlayerBlock, i, i != Layers.LocalPlayer && i != Layers.Player);
                Physics.IgnoreLayerCollision(Layers.Npc, i, true); // they step aside by themselves (Npc.Manners)
            }
            UpdateOutlineScale();
            Shader.SetGlobalFloat("_TF_RoomLight", 1f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.52f, 0.6f);
            RenderSettings.fog = false;
            QualitySettings.shadowDistance = 35f;
        }

        public static void UpdateOutlineScale()
        {
            Shader.SetGlobalFloat("_TF_OutlineScale", Mathf.Max(1f, Offscreen.Height / 1080f));
        }

        public static void SetSky(Color top, Color horizon, Color bottom, float clouds, float stars)
        {
            if (SkyMat == null) SkyMat = Mats.Sky(top, horizon, bottom, clouds, stars);
            SkyMat.SetColor("_TopColor", top);
            SkyMat.SetColor("_HorizonColor", horizon);
            SkyMat.SetColor("_BottomColor", bottom);
            SkyMat.SetColor("_CloudColor", Color.white);
            SkyMat.SetFloat("_CloudAmount", clouds);
            SkyMat.SetFloat("_Stars", stars);
            SetDisc(1f, new Color(1f, 0.95f, 0.8f), stars > 0.5f);
            RenderSettings.skybox = SkyMat;
            Cam.clearFlags = CameraClearFlags.Skybox;
        }

        /// <summary>The sun (or, small and as far away as the stars, the moon) in the sky: 0 = not there.</summary>
        public static void SetDisc(float k, Color c, bool moon)
        {
            SkyMat.SetFloat("_Disc", k);
            SkyMat.SetColor("_SunColor", moon ? new Color(1f, 0.95f, 0.8f) : c);
            SkyMat.SetFloat("_SunSize", moon ? 0.0016f : 0.035f);
        }

        /// <summary>Where the place's own sun stands (at noon).</summary>
        public static Vector3 SunEuler { get; private set; } = new Vector3(48, -35, 0);
        public static void ResetSun() { if (Sun != null) Sun.transform.rotation = Quaternion.Euler(SunEuler); }

        static float baseSun = 1.25f;
        static Color baseSky = Color.gray, baseGround = Color.gray;
        static float dim = 1f;
        /// <summary>1 = room lights on, 0 = switched off.</summary>
        public static float RoomLight => dim;

        /// <summary>How far one sees: to the mountains round the town.</summary>
        public const float Far = 1100f;

        /// <summary>The light of the place as it is now, to be put back later.</summary>
        public static (Color sun, float k, Color sky, Color ground, float dim) Lighting
        {
            get => (Sun.color, baseSun, baseSky, baseGround, dim);
            set
            {
                SetLighting(value.sun, value.k, SunEuler, value.sky, value.ground);
                SetDim(value.dim);
            }
        }

        public static void SetLighting(Color sunCol, float sunInt, Vector3 sunEuler, Color ambSky, Color ambGround)
        {
            baseSun = sunInt;
            baseSky = ambSky;
            baseGround = ambGround;
            dim = 1f;
            Shader.SetGlobalFloat("_TF_RoomLight", 1f);
            Sun.color = sunCol;
            Sun.intensity = sunInt;
            SunEuler = sunEuler;
            ResetSun();
            Mats.SetAmbient(ambSky, ambGround);
            RenderSettings.ambientLight = Color.Lerp(ambSky, ambGround, 0.5f);
        }

        /// <summary>Room lights switched off (k → 0): sun and ambient go down, the blue of the evening creeps in.</summary>
        public static void SetDim(float k)
        {
            if (Mathf.Approximately(k, dim) || Sun == null) return;
            dim = k;
            Shader.SetGlobalFloat("_TF_RoomLight", k);
            Sun.intensity = baseSun * Mathf.Lerp(0.05f, 1f, k);
            var night = new Color(0.36f, 0.42f, 0.75f);
            var sky = Color.Lerp(baseSky * night, baseSky, k) * Mathf.Lerp(0.42f, 1f, k);
            var ground = Color.Lerp(baseGround * night, baseGround, k) * Mathf.Lerp(0.3f, 1f, k);
            Mats.SetAmbient(sky, ground);
            RenderSettings.ambientLight = Color.Lerp(sky, ground, 0.5f);
        }

        // ------------------------------------------------------------------ screenshots for automated tests
        public static string ShotDir
        {
            get
            {
                string d = Arg("shotdir");
                if (string.IsNullOrEmpty(d)) d = Path.Combine(Application.persistentDataPath, "shots");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        public static IEnumerator Shot(string name)
        {
            string p = Path.Combine(ShotDir, name + ".png");
            if (Offscreen.On)
            {
                // no window: this frame is drawn at full size, then saved
                Offscreen.Aim(true);
                yield return null;
                Offscreen.Draw();
                Offscreen.Save(p);
                Offscreen.Aim(false);
                Debug.Log("[TF] Screenshot " + p);
                yield return null;
                yield break;
            }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(p);
            Debug.Log("[TF] Screenshot " + p);
            yield return null;
            yield return null;
        }
    }
}
