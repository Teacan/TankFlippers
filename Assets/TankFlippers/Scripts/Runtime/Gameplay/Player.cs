using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Input helpers (new Input System only). Gameplay input is muted while a UI wants the cursor.</summary>
    public static class In
    {
        public static bool Blocked => UIState.CursorFree;
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad P => Gamepad.current;
        public static bool Key(Key k) => (K != null && K[k].isPressed) || PadKey(k);
        public static bool Down(Key k) => (K != null && K[k].wasPressedThisFrame) || PadDown(k);
        public static bool Up(Key k) => (K != null && K[k].wasReleasedThisFrame) || PadUp(k);
        public static bool G(Key k) => !Blocked && Key(k);
        public static bool GDown(Key k) => !Blocked && Down(k);
        /// <summary>Test automation can hold the mouse buttons.</summary>
        public static bool FakeLMB, FakeRMB; public static int FakeLMBFrame = -1, FakeRMBFrame = -1;
        public static bool LMB => FakeLMB || (!Blocked && ((M != null && M.leftButton.isPressed) || (P != null && P.rightTrigger.isPressed)));
        public static bool LMBDown => FakeLMBFrame == Time.frameCount || (!Blocked && ((M != null && M.leftButton.wasPressedThisFrame) || (P != null && P.rightTrigger.wasPressedThisFrame)));
        public static bool RMB => FakeRMB || (!Blocked && ((M != null && M.rightButton.isPressed) || (P != null && P.leftTrigger.isPressed)));
        public static bool RMBDown => FakeRMBFrame == Time.frameCount || (!Blocked && ((M != null && M.rightButton.wasPressedThisFrame) || (P != null && P.leftTrigger.wasPressedThisFrame)));
        public static bool AnyLMBDown => (M != null && M.leftButton.wasPressedThisFrame) || (P != null && P.rightTrigger.wasPressedThisFrame);
        public static Vector2 Look => (Blocked ? Vector2.zero : (M != null ? M.delta.ReadValue() : Vector2.zero) + PadLook) + FakeLook;
        /// <summary>Test automation can move the mouse (pixels per frame).</summary>
        public static Vector2 FakeLook;
        public static float Scroll => Blocked ? 0 : (M != null ? M.scroll.ReadValue().y : 0) + PadScroll;
        /// <summary>Test automation can hold the movement keys (x = strafe, y = forward).</summary>
        public static Vector2 FakeMove;
        public static Vector2 Move
        {
            get
            {
                if (FakeMove != Vector2.zero) return FakeMove;
                if (Blocked) return Vector2.zero;
                var v = K == null ? Vector2.zero : new Vector2((K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0), (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0));
                if (v == Vector2.zero && P != null) v = P.leftStick.ReadValue(); // (the stick's own dead zone applies)
                return v.sqrMagnitude > 1 ? v.normalized : v;
            }
        }

        // ------------------------------------------------------------------ gamepad
        // Layout (Xbox names): left stick move, right stick look, RT = LMB, LT = RMB, A jump, X interact (E),
        // Y pocket / use (F), B back, LB / RB previous / next tool, L3 sprint (latches until the stick lets go),
        // R3 crouch, d-pad: left / right rotate (Q / R), down drop (G), up high five (H), View phone, Menu pause.
        /// <summary>True while the gamepad was the last thing touched: prompts then name pad buttons.</summary>
        public static bool PadActive;
        static int padFrame = -1;
        static bool sprintLatch;
        /// <summary>Right stick in "mouse pixels" for this frame (response curve x·|x| for fine aiming).</summary>
        static Vector2 PadLook
        {
            get
            {
                if (P == null) return Vector2.zero;
                var r = P.rightStick.ReadValue();
                return r * r.magnitude * 2400f * Time.unscaledDeltaTime;
            }
        }
        static float PadScroll => P == null ? 0 : (P.leftShoulder.wasPressedThisFrame ? 1 : 0) - (P.rightShoulder.wasPressedThisFrame ? 1 : 0);
        public static bool PadBack => P != null && P.buttonEast.wasPressedThisFrame;
        public static bool PadStart => P != null && P.startButton.wasPressedThisFrame;
        public static bool PadSelect => P != null && P.selectButton.wasPressedThisFrame;

        static UnityEngine.InputSystem.Controls.ButtonControl Pad(Key k)
        {
            var p = P; if (p == null) return null;
            switch (k)
            {
                case UnityEngine.InputSystem.Key.E: return p.buttonWest;
                case UnityEngine.InputSystem.Key.F: return p.buttonNorth;
                case UnityEngine.InputSystem.Key.Space: return p.buttonSouth;
                case UnityEngine.InputSystem.Key.C: case UnityEngine.InputSystem.Key.LeftCtrl: return p.rightStickButton;
                case UnityEngine.InputSystem.Key.LeftShift: return p.leftStickButton;
                case UnityEngine.InputSystem.Key.Q: return p.dpad.left;
                case UnityEngine.InputSystem.Key.R: return p.dpad.right;
                case UnityEngine.InputSystem.Key.G: return p.dpad.down;
                case UnityEngine.InputSystem.Key.H: return p.dpad.up;
                case UnityEngine.InputSystem.Key.Tab: return p.selectButton;
                case UnityEngine.InputSystem.Key.Escape: return p.buttonEast;
                case UnityEngine.InputSystem.Key.W: return p.leftStick.up;
                case UnityEngine.InputSystem.Key.S: return p.leftStick.down;
                case UnityEngine.InputSystem.Key.A: return p.leftStick.left;
                case UnityEngine.InputSystem.Key.D: return p.leftStick.right;
            }
            return null;
        }
        static bool PadKey(Key k)
        {
            if (k == UnityEngine.InputSystem.Key.LeftShift) return SprintLatched();
            var b = Pad(k); return b != null && b.isPressed;
        }
        static bool PadDown(Key k) { var b = Pad(k); return b != null && b.wasPressedThisFrame; }
        static bool PadUp(Key k) { var b = Pad(k); return b != null && b.wasReleasedThisFrame; }
        static bool SprintLatched()
        {
            if (P == null) return false;
            if (padFrame != Time.frameCount)
            {
                padFrame = Time.frameCount;
                if (P.leftStickButton.wasPressedThisFrame) sprintLatch = true;
                if (P.leftStick.ReadValue().sqrMagnitude < 0.04f) sprintLatch = false;
            }
            return sprintLatch || P.leftStickButton.isPressed;
        }

        /// <summary>Keep <see cref="PadActive"/> up to date (called once per frame by <see cref="PadCursor"/>).</summary>
        public static void TrackDevice()
        {
            var p = P;
            if (p != null)
            {
                bool pad = p.leftStick.ReadValue().sqrMagnitude > 0.09f || p.rightStick.ReadValue().sqrMagnitude > 0.09f || p.buttonSouth.isPressed || p.buttonWest.isPressed ||
                           p.buttonNorth.isPressed || p.buttonEast.isPressed || p.rightTrigger.isPressed || p.leftTrigger.isPressed || p.leftShoulder.isPressed ||
                           p.rightShoulder.isPressed || p.startButton.isPressed || p.selectButton.isPressed || p.dpad.ReadValue().sqrMagnitude > 0.25f;
                if (pad) PadActive = true;
            }
            else PadActive = false;
            if (PadActive && ((M != null && (M.delta.ReadValue().sqrMagnitude > 4f || M.leftButton.wasPressedThisFrame)) || (K != null && (K.wKey.isPressed || K.aKey.isPressed || K.sKey.isPressed || K.dKey.isPressed || K.spaceKey.isPressed || K.escapeKey.isPressed))))
                PadActive = false;
        }

        static readonly (string key, string pad)[] PadNames =
        {
            ("[Hold LMB]", "[Hold RT]"), ("[Hold RMB]", "[Hold LT]"), ("[Hold E]", "[Hold X]"), ("[Hold F]", "[Hold Y]"), ("[F with net]", "[Y with net]"),
            ("[LMB]", "[RT]"), ("[RMB]", "[LT]"), ("[E]", "[X]"), ("[F]", "[Y]"), ("[G]", "[D-pad ▼]"), ("[H]", "[D-pad ▲]"), ("[Q/R]", "[D-pad ◄/►]"),
            ("[Q]", "[D-pad ◄]"), ("[R]", "[D-pad ►]"), ("[TAB]", "[View]"), ("[ESC]", "[B]"), ("[Space]", "[A]"), ("[Ctrl]", "[R3]"), ("[Wheel]", "[LB/RB]"),
            ("[Scroll]", "[LB/RB]"), ("[W/S]", "[Left stick]"), ("[A/D]", "[Left stick]"), ("Move the mouse", "Move the right stick"), ("move the mouse", "move the right stick"),
            ("with the mouse", "with the right stick"),
        };
        /// <summary>Prompts are written for keyboard and mouse; with a gamepad in hand they name its buttons instead.</summary>
        public static string Prompt(string s)
        {
            if (!PadActive || string.IsNullOrEmpty(s) || s.IndexOf('[') < 0 && s.IndexOf("ouse", System.StringComparison.Ordinal) < 0) return s;
            foreach (var (k, p) in PadNames) if (s.Contains(k)) s = s.Replace(k, p);
            return s;
        }
    }

    /// <summary>Who currently owns the cursor.</summary>
    public static class UIState
    {
        public static bool PhoneOpen, PauseOpen, ChatOpen, PopupOpen, MenuOpen, RepairOpen, BuilderOpen;
        public static bool CursorFree => PhoneOpen || PauseOpen || ChatOpen || PopupOpen || MenuOpen || RepairOpen || BuilderOpen;
        public static void ApplyCursor()
        {
            bool free = CursorFree || NetPlayer.Local == null;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }

    public static class CamShake
    {
        public static float trauma;
        public static void Add(float t) { trauma = Mathf.Clamp01(trauma + t * Options.Shake); PadCursor.Rumble(t * 1.6f * Mathf.Max(0.35f, Options.Shake)); }
        public static Vector3 Offset(float dt, out Vector3 rot)
        {
            trauma = Mathf.Max(0, trauma - dt * 1.6f);
            float s = trauma * trauma;
            float t = Time.time * 25f;
            rot = new Vector3((Mathf.PerlinNoise(t, 1) - 0.5f) * 6f, (Mathf.PerlinNoise(t, 2) - 0.5f) * 6f, (Mathf.PerlinNoise(t, 3) - 0.5f) * 8f) * s;
            return new Vector3(Mathf.PerlinNoise(t, 4) - 0.5f, Mathf.PerlinNoise(t, 5) - 0.5f, 0) * 0.12f * s;
        }
    }

    /// <summary>First person movement of the local player.</summary>
    public class PlayerController : MonoBehaviour
    {
        public static Camera Cam;
        public static PlayerController I;
        CharacterController cc;
        NetPlayer np;
        Transform camPivot;
        Vector3 vel;
        float yaw, pitch, stunT, bobT, stepDist, eye = 1.62f, fov;
        bool crouching;
        public bool Grounded => cc != null && cc.isGrounded;
        public float Speed { get; private set; }

        void Start()
        {
            I = this;
            np = GetComponent<NetPlayer>();
            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.875f, 0);
            cc.stepOffset = 0.32f; cc.slopeLimit = 50; cc.skinWidth = 0.03f; cc.minMoveDistance = 0;
            Cam = Camera.main;
            camPivot = new GameObject("CamPivot").transform;
            camPivot.SetParent(transform, false);
            camPivot.localPosition = new Vector3(0, eye, 0);
            if (Cam != null)
            {
                Cam.transform.SetParent(camPivot, false);
                Cam.transform.localPosition = Vector3.zero; Cam.transform.localRotation = Quaternion.identity;
                Cam.nearClipPlane = 0.03f;
                fov = Options.Fov;
            }
            gameObject.AddComponent<PlayerTools>();
            World.OnLocationLoaded += Respawn;
            if (World.I != null && World.I.info != null) Respawn();
            UIState.ApplyCursor();
        }

        void OnDestroy()
        {
            World.OnLocationLoaded -= Respawn;
            if (Cam != null && Cam.transform.parent == camPivot) { Cam.transform.SetParent(null); }
            if (I == this) I = null;
        }

        public void Respawn()
        {
            if (World.I == null || World.I.info == null) return;
            var info = World.I.info;
            int idx = 0;
            var ids = new System.Collections.Generic.List<ulong>();
            foreach (var p in NetPlayer.All) ids.Add(p.OwnerClientId);
            ids.Sort();
            idx = Mathf.Max(0, ids.IndexOf(np.OwnerClientId));
            var pos = World.I.root.TransformPoint(info.spawns[idx % info.spawns.Length]);
            cc.enabled = false;
            transform.position = pos + Vector3.up * 0.05f;
            cc.enabled = true;
            yaw = info.spawnYaw + World.I.root.eulerAngles.y;
            pitch = 0; vel = Vector3.zero; leashFrame = -10;
        }

        public void Teleport(Vector3 pos, float yaw_, float pitch_)
        {
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            yaw = yaw_; pitch = pitch_; vel = Vector3.zero; leashFrame = -10; // a teleport drops any hose / scrub leash
        }

        // ------------------------------------------------------------------ standing in a tank full of fish
        float wadeDist; TankRt wadeTank; float wadeWarnAt = -99;
        /// <summary>The tank with water the local player is standing in (null if none).</summary>
        static TankRt WadingIn()
        {
            if (World.I == null) return null;
            foreach (var t in World.I.tanks.Values) if (t.v != null && t.v.LocalInTank && t.level > 0.05f) return t;
            return null;
        }

        /// <summary>Every step in a tank with fish in it can squash one (the server decides which, if any).</summary>
        void UpdateWading(TankRt t, float dt)
        {
            if (t != wadeTank)
            {
                wadeTank = t; wadeDist = 0;
                if (t != null)
                {
                    Sfx.Play(SfxId.Splash, 0.6f);
                    Fx.Splash(transform.position + Vector3.up * 0.3f, Vector3.up, 10);
                    int n = World.I.CountAlive(t.id);
                    if (n > 0 && Time.time - wadeWarnAt > 15f) { wadeWarnAt = Time.time; HUD.Toast("You're standing IN the tank! Every step could squash one of the " + n + " fish...", ToastKind.Warn); }
                }
            }
            if (t == null || !cc.isGrounded) return;
            wadeDist += Speed * dt;
            if (wadeDist < 0.4f) return;
            wadeDist = 0;
            if (Random.value < 0.6f) Fx.Splash(transform.position + Vector3.up * 0.15f, Vector3.up, 3);
            if (Random.value < 0.45f && World.I.CountAlive(t.id) > 0)
            {
                int tid = t.id; var foot = transform.position + transform.right * (Random.value < 0.5f ? -0.12f : 0.12f);
                NetGame.I.Cmd(new W().B(TF.Cmd.Stomp).I(tid).V(foot).ToArray());
            }
        }

        public void Knock(Vector3 impulse)
        {
            vel += impulse;
            stunT = 0.45f;
        }

        // hose leash: the player can't walk further than `leashLen` from `leashAt` (set every frame while held)
        Vector3 leashAt; float leashLen; int leashFrame = -10;
        public void SetLeash(Vector3 anchor, float maxDist) { leashAt = anchor; leashLen = maxDist; leashFrame = Time.frameCount; }

        /// <summary>Lets tools steal mouse look (e.g. to move a sponge across glass): gets the look delta in
        /// degrees and returns what is left for the camera.</summary>
        public static System.Func<Vector2, Vector2> LookFilter;
        /// <summary>Set while cleaning something in the hands: no walking, a slightly narrower view.</summary>
        public static bool Frozen; public static float FovMul = 1f;
        /// <summary>While on, the camera glides to this pose (working at the cleaning table) and glides back after.</summary>
        public static bool ViewOn; public static Vector3 ViewPos; public static Quaternion ViewRot = Quaternion.identity;
        float viewK;
        /// <summary>Driving a jet boat (night lake job): NightView sets the seat every frame and how far the boat turned.</summary>
        public static bool InBoat; public static Vector3 BoatSeat; public static float BoatTurn, BoatSpeed;
        /// <summary>A chase camera (driving the van): the camera sits exactly here this frame (camera shake still applies).</summary>
        public static bool CamOverride; public static Vector3 CamPos; public static Quaternion CamRot = Quaternion.identity;
        bool wasBoat;

        /// <summary>Set every frame by PlayerTools while a hand-held tool (sponge, magnet scraper) is pressed on a surface:
        /// the camera leans towards that point so the arm stays arm-length. Null = stand upright.</summary>
        [System.NonSerialized] public Vector3? LeanTo;
        Vector3 leanCur;
        /// <summary>Current world-space lean of the camera; aim rays start at the camera minus this so reach is unchanged.</summary>
        public Vector3 LeanOffset => leanCur;
        const float LeanKeep = 0.46f, LeanMax = 0.6f; // keep the contact about an arm's length away

        public void LookAtPoint(Vector3 p)
        {
            var d = p - (transform.position + Vector3.up * eye);
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            UIState.ApplyCursor();
            // look
            var look = In.Look * Options.Sens * 0.06f;
            if (LookFilter != null) look = LookFilter(look);
            yaw += look.x;
            pitch += Options.InvertY ? look.y : -look.y;
            pitch = Mathf.Clamp(pitch, -86f, 86f);
            // move
            stunT -= dt;
            Vector2 input; bool sprint, grounded; TankRt wadeIn = null;
            if (InBoat)
            {
                // seated in a boat: NightView drives, the view turns with the boat
                yaw += BoatTurn; BoatTurn = 0;
                input = Vector2.zero; sprint = false; grounded = true; crouching = true; wasBoat = true;
                cc.enabled = false; transform.position = BoatSeat;
                vel = Vector3.zero; Speed = BoatSpeed;
            }
            else
            {
            if (!cc.enabled) cc.enabled = true;
            if (wasBoat) { wasBoat = false; crouching = false; BoatTurn = 0; }
            input = stunT > 0 || Frozen ? Vector2.zero : In.Move;
            if (In.GDown(Key.LeftCtrl) || In.GDown(Key.C)) crouching = !crouching;
            sprint = In.G(Key.LeftShift) && input.y > 0.1f && !crouching;
            float maxSpd = (crouching ? 1.8f : sprint ? 5.8f : 3.5f) * Meta.I.SpeedMul;
            if (PlayerTools.I != null && PlayerTools.I.Busy) maxSpd *= 0.75f;
            if (PlayerTools.I != null && PlayerTools.I.engaged) maxSpd *= 0.45f; // scrubbing: shuffle along the glass
            wadeIn = WadingIn();
            if (wadeIn != null) maxSpd *= 0.55f; // knee-deep in a tank
            var fwd = Quaternion.Euler(0, yaw, 0);
            var wish = fwd * new Vector3(input.x, 0, input.y) * maxSpd;
            grounded = cc.isGrounded;
            float accel = grounded ? (wish.sqrMagnitude > 0.01f ? 14f : 10f) : 2.5f;
            var hv = new Vector3(vel.x, 0, vel.z);
            hv = Vector3.Lerp(hv, wish, 1 - Mathf.Exp(-accel * dt));
            vel.x = hv.x; vel.z = hv.z;
            if (grounded && vel.y < 0) vel.y = -2f;
            if (grounded && In.GDown(Key.Space) && stunT <= 0 && !Frozen) { vel.y = 5.2f; Sfx.Play(SfxId.Jump, 0.4f); crouching = false; }
            vel.y -= 17f * dt;
            float targetH = crouching ? 1.2f : 1.75f;
            cc.height = Mathf.MoveTowards(cc.height, targetH, dt * 4f);
            cc.center = new Vector3(0, cc.height * 0.5f, 0);
            var before = transform.position;
            var flags = cc.Move(vel * dt);
            if (Time.frameCount - leashFrame <= 2)
            {
                var off = transform.position - leashAt; off.y = 0;
                float d = off.magnitude;
                if (d > leashLen && d > 0.001f)
                {
                    var n = off / d;
                    cc.Move(-n * (d - leashLen));
                    float outV = Vector3.Dot(new Vector3(vel.x, 0, vel.z), n);
                    if (outV > 0) { vel.x -= n.x * outV; vel.z -= n.z * outV; }
                }
            }
            // never end up on the far side of a wall: a remote player's capsule walking into you (or a shove into a
            // corner) makes the controller's overlap recovery pop you out through thin walls
            {
                var mid = Vector3.up * Mathf.Max(cc.radius + 0.05f, cc.center.y);
                if (Physics.Linecast(before + mid, transform.position + mid, Layers.World, QueryTriggerInteraction.Ignore))
                {
                    cc.enabled = false; transform.position = before; cc.enabled = true;
                    vel.x = 0; vel.z = 0;
                }
            }
            if ((flags & CollisionFlags.Above) != 0 && vel.y > 0) vel.y = 0;
            Speed = new Vector3(cc.velocity.x, 0, cc.velocity.z).magnitude;
            UpdateWading(wadeIn, dt);
            if (transform.position.y < -25f) Respawn();
            }
            // camera
            eye = Mathf.Lerp(eye, crouching ? 1.1f : 1.62f, 1 - Mathf.Exp(-10 * dt));
            float bobAmt = grounded && !InBoat ? Mathf.Clamp01(Speed / 5f) : 0;
            bobT += dt * (6f + Speed * 1.5f) * (bobAmt > 0.05f ? 1 : 0);
            var bob = new Vector3(Mathf.Cos(bobT) * 0.025f, Mathf.Abs(Mathf.Sin(bobT)) * 0.045f - 0.02f, 0) * bobAmt * Options.Bob;
            var shake = CamShake.Offset(dt, out var shakeRot);
            // lean in towards a tool contact (along the line of sight, so the aimed point stays put)
            var leanWant = Vector3.zero;
            if (LeanTo.HasValue)
            {
                var eyeBase = transform.TransformPoint(new Vector3(0, eye, 0));
                var to = LeanTo.Value - eyeBase;
                float d = to.magnitude;
                if (d > LeanKeep) leanWant = to / d * Mathf.Min(LeanMax, d - LeanKeep);
            }
            leanCur = Vector3.Lerp(leanCur, leanWant, 1 - Mathf.Exp(-(LeanTo.HasValue ? 7f : 10f) * dt));
            camPivot.localPosition = new Vector3(0, eye, 0) + bob + shake + transform.InverseTransformVector(leanCur);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            camPivot.localRotation = Quaternion.Euler(pitch + shakeRot.x, shakeRot.y, shakeRot.z + Mathf.Clamp(-input.x * 1.2f, -2, 2));
            viewK = Mathf.MoveTowards(viewK, ViewOn ? 1f : 0f, dt * 2.6f);
            if (viewK > 0.0001f)
            {
                float k = Mathf.SmoothStep(0f, 1f, viewK);
                camPivot.SetPositionAndRotation(Vector3.Lerp(camPivot.position, ViewPos, k), Quaternion.Slerp(camPivot.rotation, ViewRot, k));
            }
            if (CamOverride) camPivot.SetPositionAndRotation(CamPos + CamRot * shake, CamRot * Quaternion.Euler(shakeRot));
            if (Cam != null)
            {
                float targetFov = (Options.Fov + (sprint && Speed > 4f ? 6f : 0f) + (InBoat ? Mathf.Clamp01((Speed - 8f) / 6f) * 9f : 0f)) * FovMul;
                fov = Mathf.Lerp(fov, targetFov, 1 - Mathf.Exp(-8 * dt));
                Cam.fieldOfView = fov;
            }
            // footsteps
            if (grounded && !InBoat)
            {
                stepDist += Speed * dt;
                if (stepDist > (sprint ? 1.6f : 1.25f)) { stepDist = 0; Sfx.Play(SfxId.Step, crouching ? 0.12f : 0.3f, Random.Range(0.85f, 1.15f)); }
            }
            // replicate
            np.yaw = yaw; np.pitch = pitch; np.speed = Speed; np.grounded = grounded; np.crouch = crouching;
        }
    }
}
