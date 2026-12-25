using UnityEngine;

namespace TF
{
    /// <summary>Player settings, stored in PlayerPrefs.</summary>
    public static class Options
    {
        public static float Fov = 80, Sens = 1f, Bob = 1f, Shake = 1f, UiScale = 1f;
        public static float MasterVol = 0.8f, MusicVol = 0.6f, SfxVol = 0.9f;
        public static bool InvertY, VSync = true, ShowFps;
        public static int Res = 0, Mode = 0, Quality = 2, Outline = 1;
        public static string Name = "", LastIp = "127.0.0.1";
        public static int Char;
        /// <summary>Voice chat: on, microphone ("" = the one Windows prefers), 0 hold a key to talk / 1 open microphone, that key (a
        /// `Key` or VoiceChat.Mouse…), the microphone's volume, how soft a voice it reacts to (0..1), how loud the others are, 0 always
        /// full volume / 1 quieter far away / 2 only nearby, noise suppression, even volume, music quieter while somebody speaks.</summary>
        public static bool VoiceOn = true, CutNoise = true, EvenVoice = true, DuckMusic = true;
        public static string MicDevice = "";
        public static int TalkMode, TalkKey = (int)UnityEngine.InputSystem.Key.B, HearMode = 1;
        public static float MicGain = 1f, MicSense = 0.6f, VoiceVol = 1f;
        public static readonly Vector2Int[] Resolutions = { new Vector2Int(1920, 1080), new Vector2Int(2560, 1440),
            new Vector2Int(3840, 2160), new Vector2Int(1600, 900), new Vector2Int(1280, 720) };
        public static readonly string[] ResNames = { "1920 x 1080 (Full HD)", "2560 x 1440 (2K)", "3840 x 2160 (4K)", "1600 x 900",
            "1280 x 720" };
        public static readonly string[] ModeNames = { "Fullscreen", "Windowed", "Borderless" };
        public static readonly string[] QualityNames = { "Low", "Medium", "High", "Ultra" };

        public static void Load()
        {
            Fov = PlayerPrefs.GetFloat("fov", 80);
            Sens = PlayerPrefs.GetFloat("sens", 1);
            Bob = PlayerPrefs.GetFloat("bob", 1);
            Shake = PlayerPrefs.GetFloat("shake", 1);
            // (tests)
            UiScale = PlayerPrefs.GetFloat("ui", 1);
            if (Boot.HasArg("ui")
                && float.TryParse(Boot.Arg("ui"), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float us))
                UiScale = us;
            MasterVol = PlayerPrefs.GetFloat("vol", 0.8f);
            MusicVol = PlayerPrefs.GetFloat("mus", 0.6f);
            SfxVol = PlayerPrefs.GetFloat("sfx", 0.9f);
            InvertY = PlayerPrefs.GetInt("inv", 0) == 1;
            VSync = PlayerPrefs.GetInt("vsync", 1) == 1;
            ShowFps = PlayerPrefs.GetInt("fps", 0) == 1;
            Res = PlayerPrefs.GetInt("res", -1);
            Mode = PlayerPrefs.GetInt("mode", 0);
            Quality = PlayerPrefs.GetInt("q", 2);
            Outline = PlayerPrefs.GetInt("outline", 1);
            Name = PlayerPrefs.GetString("name", "");
            LastIp = PlayerPrefs.GetString("ip", "127.0.0.1");
            Char = CharArt.Clamp(PlayerPrefs.GetInt("char", 0));
            VoiceOn = PlayerPrefs.GetInt("voice", 1) == 1;
            MicDevice = PlayerPrefs.GetString("mic", "");
            TalkMode = PlayerPrefs.GetInt("talkmode", 0);
            TalkKey = PlayerPrefs.GetInt("talkkey", (int)UnityEngine.InputSystem.Key.B);
            HearMode = PlayerPrefs.GetInt("hear", 1);
            MicGain = PlayerPrefs.GetFloat("micgain", 1);
            MicSense = PlayerPrefs.GetFloat("micsense", 0.6f);
            VoiceVol = PlayerPrefs.GetFloat("voicevol", 1);
            CutNoise = PlayerPrefs.GetInt("cutnoise", 1) == 1;
            EvenVoice = PlayerPrefs.GetInt("evenvoice", 1) == 1;
            DuckMusic = PlayerPrefs.GetInt("duck", 1) == 1;
            if (Res < 0)
            {
                // first start: 1920x1080 (owner's default); 2K and 4K are one click away in Options
                Res = 0;
            }
        }

        public static void Save()
        {
            if (Boot.HasArg("test")) return; // (a test run never touches the settings of whoever uses this PC)
            PlayerPrefs.SetFloat("fov", Fov);
            PlayerPrefs.SetFloat("sens", Sens);
            PlayerPrefs.SetFloat("bob", Bob);
            PlayerPrefs.SetFloat("shake", Shake);
            PlayerPrefs.SetFloat("ui", UiScale);
            PlayerPrefs.SetFloat("vol", MasterVol);
            PlayerPrefs.SetFloat("mus", MusicVol);
            PlayerPrefs.SetFloat("sfx", SfxVol);
            PlayerPrefs.SetInt("inv", InvertY ? 1 : 0);
            PlayerPrefs.SetInt("vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("fps", ShowFps ? 1 : 0);
            PlayerPrefs.SetInt("res", Res);
            PlayerPrefs.SetInt("mode", Mode);
            PlayerPrefs.SetInt("q", Quality);
            PlayerPrefs.SetInt("outline", Outline);
            PlayerPrefs.SetString("name", Name);
            PlayerPrefs.SetString("ip", LastIp);
            PlayerPrefs.SetInt("char", Char);
            PlayerPrefs.SetInt("voice", VoiceOn ? 1 : 0);
            PlayerPrefs.SetString("mic", MicDevice);
            PlayerPrefs.SetInt("talkmode", TalkMode);
            PlayerPrefs.SetInt("talkkey", TalkKey);
            PlayerPrefs.SetInt("hear", HearMode);
            PlayerPrefs.SetFloat("micgain", MicGain);
            PlayerPrefs.SetFloat("micsense", MicSense);
            PlayerPrefs.SetFloat("voicevol", VoiceVol);
            PlayerPrefs.SetInt("cutnoise", CutNoise ? 1 : 0);
            PlayerPrefs.SetInt("evenvoice", EvenVoice ? 1 : 0);
            PlayerPrefs.SetInt("duck", DuckMusic ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Applies display settings. Skipped when the game was launched with explicit -screen-width (tests).</summary>
        public static void ApplyDisplay(bool resolution = true)
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync ? -1 : 240;
            if (Offscreen.On)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = Offscreen.Fps;
                resolution = false;
            }
            if (resolution && !Boot.HasArg("shotdir"))
            {
                var r = Resolutions[Mathf.Clamp(Res, 0, Resolutions.Length - 1)];
                var mode = Mode == 0 ? FullScreenMode.ExclusiveFullScreen
                    : Mode == 1 ? FullScreenMode.Windowed
                    : FullScreenMode.FullScreenWindow;
                if (Mode == 2) r = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
                Screen.SetResolution(r.x, r.y, mode);
            }
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (urp != null)
            {
                // (the lowest level is for laptops without a graphics card: the interface stays sharp, only the world is drawn smaller)
                urp.renderScale = Quality == 0 ? 0.8f : 1f;
                urp.shadowCascadeCount = Quality == 0 ? 1 : 2;
                urp.msaaSampleCount = Quality >= 2 ? 4 : Quality == 1 ? 2 : 1;
                urp.shadowDistance = Quality >= 3 ? 60 : Quality == 2 ? 40 : Quality == 1 ? 28 : 18;
            }
            if (Boot.Sun) Boot.Sun.shadows = Quality == 0 ? LightShadows.Hard : LightShadows.Soft;
            // post-process edge smoothing: the screen-space outline is aliased (MSAA can't reach it) and its stair steps
            // crawl along slanted edges while you move. SMAA smooths them; FXAA on the lowest setting.
            if (Boot.Cam != null)
            {
                var cd = Boot.Cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (cd != null)
                {
                    cd.antialiasing = Quality == 0 ? UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing
                        : UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    cd.antialiasingQuality = Quality >= 2 ? UnityEngine.Rendering.Universal.AntialiasingQuality.High
                        : UnityEngine.Rendering.Universal.AntialiasingQuality.Medium;
                }
            }
            InkFeature.Install();
            InkFeature.On = Outline != 0;
            InkFeature.Shade(Quality == 0 ? 0 : Quality == 1 ? 1 : 2);
            Shader.SetGlobalFloat("_TF_OutlineOff", Outline != 0 ? 0f : 1f);
            Boot.UpdateOutlineScale();
            UIKit.ApplyScale();
        }
    }
}
