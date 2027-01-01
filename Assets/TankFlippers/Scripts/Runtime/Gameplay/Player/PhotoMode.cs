using System;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TF
{
    /// <summary>[K]: the photo mode. The camera leaves the head and flies, everything written on the screen goes away, there are
    /// filters, blur, picture shapes and poses, and [LMB] saves a clean picture (up to 4K, whatever size the window has) in
    /// Pictures\TankFlippers. Playing alone the time can be stopped. The bar at the bottom is <see cref="PhotoBar"/>.</summary>
    [DefaultExecutionOrder(2000)]
    public class PhotoMode : MonoBehaviour
    {
        public static PhotoMode I;
        public static bool On;

        /// <summary>One thing the number keys go through.</summary>
        public class Setting
        {
            public string name;
            public string[] values;
            public int at;
            public string Value => values[at];
        }

        public const int Filter = 0, Shape = 1, Blur = 2, Pose = 3, Face = 4, Look = 5, Size = 6, Stop = 7;
        public readonly Setting[] set =
        {
            new Setting { name = "Filter", values = new[] { "None", "Sunny", "Fresh", "Vivid", "Dream", "Old film", "Black & white",
                "Night" } },
            new Setting { name = "Shape", values = new[] { "Screen", "Wide 21:9", "Square 1:1", "Portrait 4:5", "Phone 9:16" } },
            new Setting { name = "Blur", values = new[] { "Off", "Soft", "Strong" } },
            new Setting { name = "Pose", values = new[] { "None", "Wave", "Dance", "Hand up" } },
            new Setting { name = "Face", values = new[] { "Normal", "Laugh", "Shocked", "Angry", "Dizzy", "Ouch" } },
            new Setting { name = "You", values = new[] { "Into the camera", "Straight on", "Not in it" } },
            new Setting { name = "Size", values = new[] { "1080p", "1440p", "4K" }, at = 2 },
            new Setting { name = "Time", values = new[] { "Runs", "Stopped" } },
        };
        static readonly float[] Shapes = { 0, 21f / 9f, 1f, 4f / 5f, 9f / 16f };
        static readonly int[] Heights = { 1080, 1440, 2160 };
        static readonly int[] Faces = { -1, BodyArt.ExprLaugh, BodyArt.ExprShocked, BodyArt.ExprAngry, BodyArt.ExprDizzy,
            BodyArt.ExprHurt };
        static readonly Key[] Numbers = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8 };

        // the camera
        Vector3 pos, vel;
        Vector2 turn, turnTo;
        float roll, rollTo, fov, fovTo, startFov;
        bool hadSelf, hadBit, hadShow;
        Transform world;
        // the focus: metres, and whether [F] holds it there
        float focus = 4f;
        bool focusHeld;
        public bool FocusHeld => focusHeld;
        public float FovNow => fov;
        Volume volume;
        VolumeProfile look;
        PhotoBar bar;
        bool saving;
        /// <summary>Where the last picture went ("" = none yet), and what it is called on the screen.</summary>
        public static string LastFile = "", Message = "";
        public static float MessageT;

        public static void Ensure()
        {
            if (I != null) return;
            var g = new GameObject("PhotoMode");
            DontDestroyOnLoad(g);
            I = g.AddComponent<PhotoMode>();
        }

        /// <summary>Tests: where pictures go instead of the Pictures folder.</summary>
        public static string Folder = "";

        static string Dir
        {
            get
            {
                string d = Folder.Length > 0 ? Folder
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "TankFlippers");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        /// <summary>The picture's width by its height.</summary>
        public float Aspect => Shapes[set[Shape].at] > 0 ? Shapes[set[Shape].at] : (float)Offscreen.Width / Offscreen.Height;

        /// <summary>What the own body does with its eyes: into the camera, or null = straight on.</summary>
        public static Vector3? LookAt => On && I.set[Look].at == 0 ? I.pos : (Vector3?)null;
        /// <summary>The face picked for the photo, -1 = its own.</summary>
        public static int FaceNow => On ? Faces[I.set[Face].at] : -1;
        /// <summary>The pose picked for the photo, -1 = whatever it does.</summary>
        public static int PoseNow => On && I.set[Pose].at > 0 ? I.set[Pose].at : -1;

        // ------------------------------------------------------------------ in and out
        public static bool Can => NetPlayer.Local != null && World.I != null && World.I.info != null && PlayerController.Cam != null && !On;

        public static void Open()
        {
            Ensure();
            if (!Can) return;
            I.Begin();
        }

        public static void Close()
        {
            if (On) I.End();
        }

        void Begin()
        {
            On = true;
            var cam = PlayerController.Cam;
            world = World.I.root;
            pos = cam.transform.position;
            var e = cam.transform.eulerAngles;
            turn = turnTo = new Vector2(Mathf.DeltaAngle(0, e.x), e.y);
            roll = rollTo = 0;
            vel = Vector3.zero;
            fov = fovTo = startFov = cam.fieldOfView;
            focusHeld = false;
            hadBit = (cam.cullingMask & 1 << Layers.LocalPlayer) != 0;
            hadSelf = hadBit && !Hidden;
            hadShow = Carry.ShowSelf;
            Carry.ShowSelf = true;
            // a step back, so that you are in the picture (not when the camera already looks from outside: van, boats, toys)
            if (!hadSelf)
            {
                float s = NetPlayer.Local.scale;
                var back = -cam.transform.forward;
                back.y = Mathf.Max(back.y, 0.05f);
                float d = 2.2f * s;
                if (Physics.Raycast(pos, back.normalized, out var hit, d, Solid,
                    QueryTriggerInteraction.Ignore)) d = hit.distance - 0.15f * s;
                pos += back.normalized * Mathf.Max(0, d);
            }
            Self(set[Look].at != 2);
            cam.cullingMask &= ~(1 << Layers.ViewModel);
            UIKit.ShowAll(false);
            if (bar == null) bar = PhotoBar.Make(this);
            bar.Show(true);
            MakeVolume();
            Apply();
            Sfx.Play(SfxId.Open, 0.4f, 1.3f);
            UIState.ApplyCursor();
        }

        void End()
        {
            On = false;
            Time.timeScale = 1f;
            set[Stop].at = 0;
            var cam = PlayerController.Cam;
            Carry.ShowSelf = hadShow;
            if (cam != null)
            {
                cam.cullingMask |= 1 << Layers.ViewModel;
                cam.fieldOfView = startFov;
                cam.transform.localPosition = Vector3.zero;
                cam.transform.localRotation = Quaternion.identity;
            }
            Self(hadSelf);
            if (cam != null && hadBit) cam.cullingMask |= 1 << Layers.LocalPlayer;
            UIKit.ShowAll(true);
            if (bar != null) bar.Show(false);
            if (volume != null) volume.weight = 0;
            Sfx.Play(SfxId.Close, 0.4f, 1.3f);
            UIState.ApplyCursor();
        }

        void OnDestroy()
        {
            if (On) Time.timeScale = 1f;
            On = false;
            if (I == this) I = null;
        }

        /// <summary>Only the shadow of the own body is drawn (first person).</summary>
        public static bool Hidden
        {
            get
            {
                var np = NetPlayer.Local;
                if (np == null || np.rig == null) return true;
                foreach (var r in np.rig.GetComponentsInChildren<Renderer>(true))
                    if (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly) return false;
                return true;
            }
        }

        /// <summary>The own body: in first person only its shadow is drawn.</summary>
        static void Self(bool on)
        {
            var cam = PlayerController.Cam;
            if (cam != null)
            {
                if (on) cam.cullingMask |= 1 << Layers.LocalPlayer;
                else cam.cullingMask &= ~(1 << Layers.LocalPlayer);
            }
            var np = NetPlayer.Local;
            if (np == null || np.rig == null) return;
            foreach (var r in np.rig.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }

        // ------------------------------------------------------------------ every frame
        const int Solid = 1 << Layers.Default | 1 << Layers.Prop | 1 << Layers.Player | 1 << Layers.LocalPlayer | 1 << Layers.Fish
            | 1 << Layers.Npc;

        void Update()
        {
            MessageT -= Time.unscaledDeltaTime;
            if (!On)
            {
                if (Can && In.GDown(Key.K)) Open();
                return;
            }
            // somebody drove off, the game ended, a window opened
            if (NetPlayer.Local == null || World.I == null || World.I.root != world || UIState.CursorFree) { End(); return; }
            if (In.Down(Key.K) || In.PadBack) { End(); return; }
            for (int i = 0; i < Numbers.Length; i++) if (In.Down(Numbers[i])) Next(i, In.Key(Key.LeftShift) ? -1 : 1);
            if (In.Down(Key.Tab)) bar.Hide(!bar.Hidden);
            if (In.Down(Key.F))
            {
                focusHeld = !focusHeld;
                if (focusHeld && set[Blur].at == 0) Next(Blur, 1);
                Sfx.Play(SfxId.Click, 0.4f, focusHeld ? 1.4f : 0.9f);
            }
            if (In.PadActive && In.Down(Key.H)) Next(Filter, 1);
            if (In.PadActive && In.Down(Key.G)) Next(Shape, 1);
            if (In.Down(Key.O)) Application.OpenURL("file://" + Dir.Replace('\\', '/'));
            if (Fire && !saving) Take();
        }

        static bool Fire => In.FakeLMBFrame == Time.frameCount || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
            || Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame;

        /// <summary>The next value of a setting.</summary>
        public void Next(int i, int step)
        {
            var s = set[i];
            // time belongs to everybody: it can only be stopped when nobody else is there
            if (i == Stop && !NetBoot.IsSolo) { Say("Only when you play alone"); Sfx.Play(SfxId.Error, 0.3f); return; }
            s.at = (s.at + step + s.values.Length) % s.values.Length;
            Sfx.Play(SfxId.Click, 0.4f, 1.1f);
            if (i == Look) Self(s.at != 2);
            if (i == Stop) Time.timeScale = s.at == 1 ? 0f : 1f;
            Apply();
        }

        /// <summary>Tests: the camera flies there at once and looks at a point.</summary>
        public void Place(Vector3 from, Vector3 to)
        {
            pos = from;
            vel = Vector3.zero;
            var e = Quaternion.LookRotation(to - from).eulerAngles;
            turn = turnTo = new Vector2(Mathf.DeltaAngle(0, e.x), e.y);
        }

        public static void Say(string s) { Message = s; MessageT = 4f; }

        void LateUpdate()
        {
            if (!On) return;
            var cam = PlayerController.Cam;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), s = Mathf.Clamp(NetPlayer.Local.scale, 0.06f, 1f);
            // look round (the closer the zoom, the calmer the hand)
            var d = (Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero) + In.PadStick + In.FakeLook;
            turnTo += new Vector2(-d.y * (Options.InvertY ? -1 : 1), d.x) * Options.Sens * 0.06f * Mathf.Clamp(fov / 60f, 0.12f, 1.2f);
            turnTo.x = Mathf.Clamp(turnTo.x, -89f, 89f);
            rollTo += ((In.Key(Key.E) ? 1 : 0) - (In.Key(Key.Q) ? 1 : 0)) * 32f * dt;
            float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;
            if (Mathf.Abs(wheel) > 0.01f) fovTo = Mathf.Clamp(fovTo * Mathf.Pow(1.09f, -Mathf.Sign(wheel)), 8f, 110f);
            if (In.PadZoom != 0) fovTo = Mathf.Clamp(fovTo * Mathf.Pow(0.35f, In.PadZoom * dt), 8f, 110f);
            if (In.Down(Key.R)) { rollTo = 0; fovTo = startFov; focusHeld = false; }
            float k = 1 - Mathf.Exp(-16f * dt);
            turn = Vector2.Lerp(turn, turnTo, k);
            roll = Mathf.Lerp(roll, rollTo, k);
            fov = Mathf.Lerp(fov, fovTo, 1 - Mathf.Exp(-9f * dt));
            var rot = Quaternion.Euler(turn.x, turn.y, 0) * Quaternion.Euler(0, 0, -roll);
            // fly
            var mv = In.RawMove;
            float up = (In.Key(Key.Space) ? 1 : 0) - (In.Key(Key.C) || In.Key(Key.LeftCtrl) ? 1 : 0);
            float speed = 2.6f * s * (In.Key(Key.LeftShift) ? 4.5f : 1f) * (In.Key(Key.LeftAlt) ? 0.25f : 1f);
            var want = (Quaternion.Euler(turn.x, turn.y, 0) * new Vector3(mv.x, 0, mv.y) + Vector3.up * up) * speed;
            vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-7f * dt));
            pos += vel * dt;
            // not out of sight of yourself
            var me = NetPlayer.Local.transform.position;
            pos = me + Vector3.ClampMagnitude(pos - me, 90f);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
            cam.nearClipPlane = Mathf.Clamp(0.05f * s, 0.004f, 0.05f);
            Focus(rot, dt);
            if (saveNow) Render(cam);
        }

        void Focus(Quaternion rot, float dt)
        {
            if (set[Blur].at == 0 || look == null) return;
            if (!focusHeld)
            {
                float want = Physics.Raycast(pos, rot * Vector3.forward, out var hit, 60f, Solid,
                    QueryTriggerInteraction.Ignore) ? hit.distance : 60f;
                focus = Mathf.Lerp(focus, want, 1 - Mathf.Exp(-6f * dt));
            }
            if (!look.TryGet(out DepthOfField dof)) return;
            dof.focusDistance.Override(Mathf.Max(0.1f, focus));
            // (a real lens blurs less the further away it focuses: grown with the distance, or a street scene would stay sharp)
            dof.focalLength.Override(Mathf.Clamp((set[Blur].at == 1 ? 55f : 95f) * Mathf.Sqrt(Mathf.Max(0.3f, focus) / 2f), 20f, 300f));
            dof.aperture.Override(set[Blur].at == 1 ? 5.6f : 3.2f);
        }

        // ------------------------------------------------------------------ filters
        void MakeVolume()
        {
            if (volume != null) { volume.weight = 1; return; }
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20;
            look = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = look;
            look.Add<ColorAdjustments>();
            look.Add<WhiteBalance>();
            look.Add<Bloom>();
            look.Add<Vignette>();
            look.Add<FilmGrain>();
            look.Add<DepthOfField>();
        }

        /// <summary>Puts the picked filter and blur on. The numbers stand on top of the game's own look (Boot.SetupRendering).</summary>
        void Apply()
        {
            float light = 0, contrast = 0, colour = 0, warm = 0, bloom = 0.55f, edge = 0.22f, grain = 0;
            var tint = Color.white;
            switch (set[Filter].at)
            {
                case 1: light = 0.12f; warm = 22; colour = 8; bloom = 0.8f; break;
                case 2: light = 0.08f; warm = -16; colour = 10; contrast = 5; break;
                case 3: colour = 32; contrast = 14; break;
                case 4: light = 0.18f; contrast = -16; bloom = 2.2f; warm = 8; edge = 0.12f; tint = new Color(1f, 0.95f, 0.98f); break;
                case 5: colour = -34; warm = 26; contrast = -4; edge = 0.4f; grain = 0.55f; tint = new Color(1f, 0.96f, 0.88f); break;
                case 6: colour = -114; contrast = 20; edge = 0.3f; grain = 0.25f; break;
                case 7: light = -1.15f; warm = -34; colour = -8; contrast = 12; bloom = 1.4f; edge = 0.4f; tint = new Color(0.8f, 0.88f,
                    1f); break;
            }
            if (look.TryGet(out ColorAdjustments c))
            {
                c.postExposure.Override(Boot.Exposure + light);
                c.contrast.Override(Boot.Contrast + contrast);
                c.saturation.Override(Mathf.Max(-100f, Boot.Saturation + colour));
                c.colorFilter.Override(tint);
            }
            if (look.TryGet(out WhiteBalance w)) w.temperature.Override(4f + warm);
            if (look.TryGet(out Bloom b)) b.intensity.Override(bloom);
            if (look.TryGet(out Vignette v)) v.intensity.Override(edge);
            if (look.TryGet(out FilmGrain g)) { g.type.Override(FilmGrainLookup.Medium1); g.intensity.Override(grain); }
            if (look.TryGet(out DepthOfField d)) d.mode.Override(set[Blur].at == 0 ? DepthOfFieldMode.Off : DepthOfFieldMode.Bokeh);
        }

        // ------------------------------------------------------------------ the picture
        bool saveNow;

        public void Take()
        {
            saveNow = true;
            saving = true;
        }

        void Render(Camera cam)
        {
            saveNow = false;
            float asp = Aspect, screen = cam.aspect;
            int h = Heights[set[Size].at], w = Mathf.RoundToInt(h * asp);
            // wider than 16:9: that many lines would be too wide a picture, the width decides
            if (asp > 16f / 9f + 0.01f && Shapes[set[Shape].at] > 0) { w = Mathf.RoundToInt(h * 16f / 9f); h = Mathf.RoundToInt(w / asp); }
            w = Mathf.Min(w & ~1, SystemInfo.maxTextureSize);
            h &= ~1;
            var rt = new RenderTexture(w, h, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Photo" };
            var old = cam.targetTexture;
            float fovWas = cam.fieldOfView;
            // the frame on the screen is as high as the screen, unless the shape is wider: then it is as wide
            if (asp > screen) cam.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(fovWas * 0.5f * Mathf.Deg2Rad) * screen / asp);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = old;
            cam.fieldOfView = fovWas;
            string file = Path.Combine(Dir, "TankFlippers_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff") + ".png");
            AsyncGPUReadback.Request(rt, 0, GraphicsFormat.R8G8B8A8_SRGB, q =>
            {
                rt.Release();
                Destroy(rt);
                if (q.hasError) { saving = false; Say("That one got lost, please try again"); return; }
                var px = q.GetData<byte>().ToArray();
                // packing 4K takes half a second: not in the way of the game
                new Thread(() =>
                {
                    try
                    {
                        for (int i = 3; i < px.Length; i += 4) px[i] = 255;
                        File.WriteAllBytes(file, ImageConversion.EncodeArrayToPNG(px, GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h));
                        done = file;
                    }
                    catch (Exception e) { failed = e.Message; }
                }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
            });
            bar.Shutter();
            Sfx.Play(SfxId.Clack, 0.7f, 1.6f);
        }

        volatile string done, failed;

        /// <summary>Called by the bar every frame: what the thread has to say.</summary>
        public void Finish()
        {
            if (done != null)
            {
                LastFile = done;
                Debug.Log("[TF] Photo " + done);
                Say("Saved: " + (Folder.Length > 0 ? "" : "Pictures\\TankFlippers\\") + Path.GetFileName(done));
                done = null;
                saving = false;
            }
            if (failed != null)
            {
                Debug.LogWarning("[TF] Photo not saved: " + failed);
                Say("Could not save the picture");
                failed = null;
                saving = false;
            }
        }
    }
}
