using UnityEngine;

namespace TF
{
    /// <summary>First-person tool model with procedural animation. Hidden while the tool is out in the
    /// world (WorldTool), e.g. pressed against glass or dipped into a tank.</summary>
    public class ViewModel : MonoBehaviour
    {
        public static ViewModel I;
        public Transform netBag, nozzle, head, hoseIn, bit, needle;
        public bool using_, hideModel;
        GameObject model;
        ToolId cur = (ToolId)255;
        float equipT, press, swingT = 1, kick, wringT = 1, pumpT = 1, grabT = 1;
        ArmRig arm;
        Transform wrist;
        HandPose wristPose;
        /// <summary>Camera-local right shoulder of the first-person arm.</summary>
        static readonly Vector3 VmShoulder = new Vector3(0.22f, -0.3f, -0.15f);
        Vector3 pos;
        Quaternion rot = Quaternion.identity;
        Vector2 sway;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }
        void Start() { SetTool(PlayerTools.I != null ? PlayerTools.I.tool : ToolId.Hands); }

        Transform frontHose;

        /// <summary>The loose end of the siphon hose in your hand (gone while it hangs in a tank).</summary>
        public void FrontHose(bool on)
        {
            if (frontHose != null && frontHose.gameObject.activeSelf != on) frontHose.gameObject.SetActive(on);
        }

        public void SetTool(ToolId t)
        {
            if (t == cur) return;
            cur = t;
            if (model) Destroy(model);
            model = ToolArt.Build(t, transform, true, (int)t < (int)ToolId.Count ? Meta.I.ToolTier(t) : 1);
            netBag = nozzle = head = hoseIn = null;
            if (model != null)
            {
                Mats.SetLayerRecursive(model, Layers.ViewModel);
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (t == ToolId.Washer) model.transform.localScale = Vector3.one * 0.75f;
                // (where the hand is right now: a picture taken before LateUpdate had it on the camera, as big as the screen)
                model.transform.localPosition = pos;
                model.transform.localRotation = rot;
                netBag = model.transform.Find("Bag");
                nozzle = model.transform.Find("Nozzle");
                head = model.transform.Find("Head");
                hoseIn = model.transform.Find("HoseIn");
                frontHose = model.transform.Find("FrontHose");
                bulb = model.transform.Find("Bulb");
                bit = model.transform.Find("Bit");
                needle = model.transform.Find("Gauge/Needle");
            }
            else bit = needle = bulb = null;
            wrist = model != null ? model.transform.Find("Wrist") : null;
            wristPose = wrist != null ? wrist.GetComponent<HandPose>() : null;
            if (wrist != null) { wristAt = wrist.localPosition; wristRot = wrist.localRotation; }
            equipT = 0;
        }

        /// <summary>Rebuilds the current model (e.g. the sponge changed colour).</summary>
        public void Rebuild()
        {
            var t = cur;
            cur = (ToolId)255;
            SetTool(t);
            equipT = 1;
        }

        public void Swing() { swingT = 0; }
        public void Kick(float k) { kick = Mathf.Max(kick, k); }
        public void Wring() { wringT = 0; }
        public void Pump() { pumpT = 0; bulbV += 14f; }
        Transform bulb;
        float bulbK, bulbV;
        public bool bulbFlow;
        /// <summary>The siphon's bulb: 0 = round, 1 = squeezed flat (the hand holds it there), in between while the water runs
        /// through.</summary>
        public float bulbWant;
        /// <summary>Something goes through it: a kick from inside.</summary>
        public void Bulge(float k) { bulbV -= k; }

        /// <summary>Rubber: it goes flat between the fingers, jumps back when they let go and wobbles after.</summary>
        void UpdateBulb(float dt)
        {
            if (bulb == null) { bulbK = bulbV = 0; return; }
            float h = Mathf.Min(dt, 0.033f) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                bulbV += ((bulbWant - bulbK) * 620f - bulbV * (bulbWant > 0.5f ? 34f : 9f)) * h;
                bulbK += bulbV * h;
            }
            float k = bulbK = Mathf.Clamp(bulbK, -0.45f, 1.1f);
            bulb.localScale = new Vector3(1f - 0.38f * k, 1f - 0.5f * k, 1f + 0.2f * k);
        }
        /// <summary>Quick grab: the hand darts forward and closes (picking something up, pressing a button).</summary>
        public void Grab() { grabT = 0; }

        static bool IsNozzle(ToolId t) => (int)t == 20 || (int)t == 21;

        static Vector3 Rest(ToolId t)
        {
            if (IsNozzle(t)) return new Vector3(0.2f, -0.2f, 0.34f);
            switch (t)
            {
                case ToolId.Hands: return new Vector3(0.2f, -0.26f, 0.42f);
                case ToolId.Net: return new Vector3(0.24f, -0.3f, 0.2f);
                case ToolId.Sponge: return new Vector3(0.19f, -0.22f, 0.34f);
                case ToolId.GravelVac: return new Vector3(0.2f, -0.28f, 0.24f);
                case ToolId.Brush: return new Vector3(0.2f, -0.27f, 0.15f);
                case ToolId.Hose: return new Vector3(0.2f, -0.24f, 0.36f);
                case ToolId.Washer: return new Vector3(0.19f, -0.205f, 0.37f);
                case ToolId.Shrink: return new Vector3(0.19f, -0.2f, 0.36f);
                case ToolId.Mister: return new Vector3(0.18f, -0.17f, 0.38f);
                case ToolId.Glove: return new Vector3(0.23f, -0.3f, 0.2f);
                case ToolId.Mop: return new Vector3(0.21f, -0.25f, 0.2f);
                case ToolId.Pickaxe:
                    return Meta.I.ToolTier(ToolId.Pickaxe) >= 2 ? new Vector3(0.19f, -0.2f, 0.36f) : new Vector3(0.22f, -0.3f, 0.4f);
            }
            return new Vector3(0.2f, -0.25f, 0.35f);
        }

        static Vector3 RestRot(ToolId t)
        {
            if (IsNozzle(t)) return new Vector3(-2, -5, 0);
            switch (t)
            {
                case ToolId.Net: return new Vector3(-14, -6, 0);
                case ToolId.Glove: return new Vector3(-9, -7, 0);
                case ToolId.GravelVac: return new Vector3(10, -6, 0);
                case ToolId.Brush: return new Vector3(8, -5, 0);
                case ToolId.Hands: return new Vector3(10, -10, 0);
                case ToolId.Hose: return new Vector3(4, -12, 0);
                case ToolId.Mop: return new Vector3(17, -9, 0);
                case ToolId.Pickaxe: return Meta.I.ToolTier(ToolId.Pickaxe) >= 2 ? new Vector3(0, -4, 0) : new Vector3(-8, -10, 8);
            }
            return new Vector3(0, -4, 0);
        }

        void LateUpdate()
        {
            if (model == null) return;
            float dt = Time.deltaTime;
            equipT = Mathf.Min(1, equipT + dt * 4f);
            swingT = Mathf.Min(1, swingT + dt * 2.8f);
            wringT = Mathf.Min(1, wringT + dt * 1.8f);
            pumpT = Mathf.Min(1, pumpT + dt * 4.5f);
            grabT = Mathf.Min(1, grabT + dt * 3.2f);
            UpdateBulb(dt);
            kick = Mathf.Max(0, kick - dt * 4f);
            var look = In.Look * Options.Sens * 0.002f;
            sway = Vector2.Lerp(sway, new Vector2(Mathf.Clamp(-look.x, -1, 1), Mathf.Clamp(-look.y, -1, 1)), 1 - Mathf.Exp(-10 * dt));
            var pc = PlayerController.I;
            float spd = pc != null ? pc.Speed : 0;
            float bobT = Time.time * (6f + spd * 1.5f);
            float bobAmt = Mathf.Clamp01(spd / 5f) * (pc != null && pc.Grounded ? 1 : 0.2f);
            var rest = Rest(cur);
            var rrot = RestRot(cur);
            var p = rest + new Vector3(Mathf.Cos(bobT) * 0.012f, Mathf.Abs(Mathf.Sin(bobT)) * 0.014f, 0) * bobAmt
                + new Vector3(sway.x * 0.03f, sway.y * 0.03f, 0);
            var r = rrot + new Vector3(sway.y * 4f, -sway.x * 4f, sway.x * 3f);
            var sc = Vector3.one * (cur == ToolId.Washer ? 0.75f : 1f);
            var pick = new PickSwing.Pose { spin = Quaternion.identity };
            // coming up with a little overshoot and a twist of the wrist
            float eb = 1f + 2.2f * Mathf.Pow(equipT - 1f, 3f) + 1.2f * Mathf.Pow(equipT - 1f, 2f);
            p.y -= (1 - eb) * 0.35f;
            r += new Vector3((1 - eb) * 30f, 0, cur == ToolId.Hands ? 0 : Mathf.Sin(equipT * Mathf.PI) * -9f);
            if (needle != null)
            {
                // the pressure gauge: up with a jolt, trembling in the red, sinking back when you let go
                press = Mathf.Lerp(press, using_ ? 1f : 0f, 1f - Mathf.Exp(-(using_ ? 9f : 2.4f) * dt));
                needle.localRotation = Quaternion.Euler(0,
                    Mathf.Lerp(-120f, 96f, press) + (using_ ? (Mathf.PerlinNoise(Time.time * 22f, 0.5f) - 0.5f) * 34f : 0f), 0);
            }
            if ((cur == ToolId.Net || cur == ToolId.Glove) && swingT < 1)
            {
                float s = Mathf.Sin(swingT * Mathf.PI);
                p += new Vector3(-0.08f, 0.05f, 0.35f) * s;
                r += new Vector3(32, -12, -20) * s;
            }
            if (cur == ToolId.Sponge && wringT < 1)
            {
                // twist and squeeze the sponge out in front of you
                float s = Mathf.Sin(wringT * Mathf.PI);
                p += new Vector3(-0.08f, 0.06f, -0.04f) * s;
                r += new Vector3(-25f, 0, Mathf.Sin(wringT * Mathf.PI * 4f) * 35f) * s;
                sc = new Vector3(1f + s * 0.25f, 1f - s * 0.35f, 1f + s * 0.1f);
            }
            if (cur == ToolId.Hose && pumpT < 1)
            {
                float s = Mathf.Sin(pumpT * Mathf.PI);
                sc = new Vector3(1f + s * 0.08f, 1f - s * 0.12f, 1f);
                p.y -= s * 0.015f;
            }
            if (cur == ToolId.Hose && bulb != null)
            {
                // the whole forearm works on it, and shivers while the water shoots through
                p += new Vector3(-0.02f, 0.012f, -0.035f) * Mathf.Max(0, bulbK);
                r += new Vector3(-7f, 3f, 5f) * bulbK;
                if (bulbFlow) p += Random.insideUnitSphere * 0.0022f;
            }
            if ((cur == ToolId.Washer || IsNozzle(cur)) && using_)
            {
                p += Random.insideUnitSphere * (cur == ToolId.Washer ? 0.004f : 0.002f);
                p.z -= cur == ToolId.Washer ? 0.02f : 0.01f;
                r.x -= 2f;
            }
            if (cur == ToolId.Hands && NetPlayer.Local != null)
            {
                if (World.I != null && World.I.HeldBy(NetBoot.LocalId) != null)
                {
                    p += new Vector3(-0.08f, 0.04f, 0.05f);
                    r += new Vector3(-20, 0, 0);
                }
                if (NetPlayer.Local.emote == 1)
                {
                    p += new Vector3(0, 0.25f, 0.05f);
                    r += new Vector3(-70, 0, Mathf.Sin(Time.time * 12) * 25);
                }
                if (World.I != null && World.I.CarriedBy(NetBoot.LocalId) != World.NoOne)
                {
                    p += new Vector3(-0.115f, 0.075f, -0.075f);
                    r += new Vector3(-15, 0, 25);
                }
            }
            if (cur == ToolId.Pickaxe)
            {
                pick = PickSwing.At(PlayerTools.PickPhase, PlayerTools.PickCount);
                p += pick.pos;
                r += pick.rot;
                sc = pick.scale;
                if (PlayerTools.Drilling)
                {
                    // holding on for dear life
                    float j = Time.time * 47f;
                    p += Random.insideUnitSphere * 0.007f + new Vector3(-0.02f + Mathf.Sin(j * 0.31f) * 0.02f, 0.02f,
                        0.05f + Mathf.Sin(j) * 0.008f);
                    r += new Vector3(-6f + Mathf.Sin(j * 0.7f) * 4f, Mathf.Sin(j * 0.23f) * 6f, Random.Range(-7f, 7f));
                    sc = Vector3.one + new Vector3(1f, -1f, 1f) * (Mathf.Sin(j) * 0.05f);
                }
                if (bit != null) bit.localRotation *= Quaternion.Euler(0, 0, (PlayerTools.Drilling ? 2200f : using_ ? 1400f : 0f) * dt);
            }
            if (cur == ToolId.Glove && PlayerTools.I != null && PlayerTools.I.Petting)
            {
                p += new Vector3(-0.12f, -0.035f, 0.17f);
                r += new Vector3(-6f, -8f, 0);
            }
            if (PlayerTools.SnailHeld)
            {
                // a fist round the shell (or the pick under it), and the arm goes where the mouse pulls
                var t = PlayerTools.SnailPull;
                p += new Vector3(-0.09f + t.x * 0.1f, 0.1f + t.y * 0.08f, (cur == ToolId.Hands ? 0.16f : 0.04f) - t.magnitude * 0.05f);
                r += new Vector3((cur == ToolId.Hands ? -42f : -8f) - t.y * 22f, t.x * 24f, -t.x * 30f);
                p += Random.insideUnitSphere * (0.004f * t.magnitude);
            }
            else if (PlayerTools.TinyScrubbing)
            {
                // the tiny diver works with the whole arm: quick little circles
                float a = Time.time * 16f;
                if (cur == ToolId.Hands)
                {
                    p += new Vector3(-0.07f + Mathf.Cos(a) * 0.03f, 0.08f + Mathf.Sin(a) * 0.025f, 0.12f);
                    r += new Vector3(-45, 0, 0);
                }
                else
                {
                    p += new Vector3(-0.05f + Mathf.Cos(a) * 0.025f, 0.05f + Mathf.Sin(a) * 0.02f, 0.06f);
                    r += new Vector3(-20f + Mathf.Sin(a) * 6f, 0, Mathf.Cos(a) * 8f);
                }
            }
            else if (cur == ToolId.Hands && PlayerController.I != null && PlayerController.I.Swimming) SwimStroke(ref p, ref r);
            if (grabT < 1)
            {
                float g = Mathf.Sin(grabT * Mathf.PI);
                p += new Vector3(-0.03f, 0.02f, 0.09f) * g;
                r += new Vector3(-12f, 0, 0) * g;
            }
            p.z -= kick * 0.08f;
            r.x -= kick * 18f;
            float quick = cur == ToolId.Pickaxe && PlayerTools.PickPhase > 0f ? 2.6f : 1f;
            pos = Vector3.Lerp(pos, p, 1 - Mathf.Exp(-18 * quick * dt));
            rot = Quaternion.Slerp(rot, Quaternion.Euler(r), 1 - Mathf.Exp(-16 * quick * dt));
            model.transform.localPosition = pos;
            model.transform.localRotation = rot;
            model.transform.localScale = sc;
            letGo = pick.open;
            if (cur == ToolId.Pickaxe && wrist != null) Toss(pick);
            bool hide = UIState.PhoneOpen || hideModel;
            if (model.activeSelf == hide) model.SetActive(!hide);
            UpdateArm(hide);
        }

        // ---- swimming (tiny diver, empty hands): breaststroke with both arms
        ArmRig armL;
        bool stroking;
        static readonly Vector3[] StrokeKeys =
        {
            new Vector3(0.05f, -0.1f, 0.5f),   // glide: hands together, reaching forward
            new Vector3(0.3f, -0.11f, 0.4f),   // sweep out
            new Vector3(0.19f, -0.24f, 0.2f),  // pull in under the chest
            new Vector3(0.05f, -0.17f, 0.27f), // hands meet under the chin
        };
        static readonly float[] StrokeTimes = { 0f, 0.34f, 0.6f, 0.82f, 1f };
        static readonly Vector3[] StrokeRots = { new Vector3(-8, 0, -70), new Vector3(-12, 20, -85), new Vector3(-35, 30, -20),
            new Vector3(-55, 0, 10) };

        void SwimStroke(ref Vector3 p, ref Vector3 r)
        {
            var pc = PlayerController.I;
            float ph = Mathf.Repeat(pc.StrokePhase, 1f), amt = pc.StrokeAmt;
            int k = 0;
            while (k < 3 && ph >= StrokeTimes[k + 1]) k++;
            float u = Mathf.InverseLerp(StrokeTimes[k], StrokeTimes[k + 1], ph);
            u = u * u * (3 - 2 * u);
            var a = StrokeKeys[k];
            var b = StrokeKeys[(k + 1) % 4];
            var ra = StrokeRots[k];
            var rb = StrokeRots[(k + 1) % 4];
            var sp = Vector3.Lerp(a, b, u);
            var sr = Vector3.Lerp(ra, rb, u);
            // treading water: small sculling circles
            float t = Time.time * 2.6f;
            var idle = new Vector3(0.17f + Mathf.Cos(t) * 0.035f, -0.2f + Mathf.Sin(t * 2f) * 0.012f, 0.34f + Mathf.Sin(t) * 0.035f);
            var idleR = new Vector3(-20f, 0, -55f + Mathf.Sin(t) * 25f);
            p = Vector3.Lerp(idle, sp, amt);
            r = Vector3.Lerp(idleR, sr, amt);
            stroking = true;
        }

        Vector3 wristAt;
        Quaternion wristRot = Quaternion.identity;
        float letGo;

        /// <summary>The pick flies or spins by itself, the hand stays where it was.</summary>
        void Toss(PickSwing.Pose k)
        {
            var m = model.transform;
            var par = m.parent;
            Vector3 hp = m.TransformPoint(wristAt), mid = new Vector3(0, 0.08f, 0);
            var hr = m.rotation * wristRot;
            m.localPosition += k.toss + m.localRotation * (mid - k.spin * mid);
            m.localRotation *= k.spin;
            wrist.SetPositionAndRotation(hp, hr);
        }

        /// <summary>The left arm mirrors the right one while swimming.</summary>
        void UpdateLeftArm(bool show)
        {
            if (!show || HurtView.Mine)
            {
                if (armL != null) armL.Show(false);
                return;
            }
            if (armL == null)
            {
                var look = CharArt.PlayerLook(NetPlayer.Local != null ? NetPlayer.Local.CharId : Options.Char);
                armL = ArmRig.Create("VMArmL", transform, look, false, ToolArt.ViewModelMat, Layers.ViewModel);
            }
            armL.Show(true);
            armL.SetHand(0.25f, 0.2f);
            // mirror the right wrist across the view's centre line (in view-model space)
            var lp = transform.InverseTransformPoint(wrist.position);
            lp.x = -lp.x;
            var lr = Quaternion.Inverse(transform.rotation) * wrist.rotation;
            lr = new Quaternion(lr.x, -lr.y, -lr.z, lr.w);
            var sh = VmShoulder;
            sh.x = -sh.x;
            var cam = transform;
            armL.Pose(cam.TransformPoint(sh), cam.TransformPoint(lp), cam.rotation * lr, ArmRig.ElbowHint(cam, false));
        }

        /// <summary>The first-person arm reaches from the shoulder to the tool's wrist marker; the fingers live a little.</summary>
        void UpdateArm(bool hide)
        {
            if (arm == null)
            {
                var look = CharArt.PlayerLook(NetPlayer.Local != null ? NetPlayer.Local.CharId : Options.Char);
                arm = ArmRig.Create("VMArm", transform, look, true, ToolArt.ViewModelMat, Layers.ViewModel);
            }
            bool five = UpdateFive();
            if (UpdateCarry(hide) || Carry.ShowSelf || five && !NetPlayer.Local.fiveLeft)
            {
                arm.Show(false);
                UpdateLeftArm(false);
                stroking = false;
                return;
            }
            bool show = !hide && wrist != null && wristPose != null;
            arm.Show(show);
            bool swimArms = show && stroking;
            stroking = false;
            if (!show) { UpdateLeftArm(false); return; }
            float t = Time.time;
            float c = wristPose.curl, th = wristPose.thumb;
            if (cur == ToolId.Hands)
            {
                // relaxed, breathing
                c = 0.3f + Mathf.Sin(t * 1.1f) * 0.05f;
                th = 0.25f + Mathf.Sin(t * 0.8f + 1f) * 0.05f;
                var lp = NetPlayer.Local;
                if (World.I != null && World.I.HeldBy(NetBoot.LocalId) != null) { c = 0.16f; th = 0.1f; } // palm open under the load
                if (lp != null && lp.emote == 1) { c = 0.02f; th = 0f; }                                  // wave
                if (lp != null && lp.emote == 2) { c = 0.5f + Mathf.Sin(t * 9f) * 0.35f; th = 0.6f; }      // dancing: snapping
            }
            else
            {
                if (using_) { c += 0.08f; th += 0.05f; } // squeeze the handle while working
                if (cur == ToolId.Hose && bulb != null) { c += 0.2f * bulbK; th += 0.25f * bulbK; }
                if (cur == ToolId.Sponge && wringT < 1) c += Mathf.Sin(wringT * Mathf.PI) * 0.15f;
            }
            if (grabT < 1)
            {
                float g = Mathf.Sin(grabT * Mathf.PI);
                c = Mathf.Lerp(c, 0.95f, g);
                th = Mathf.Lerp(th, 0.85f, g);
            }
            if (PlayerTools.SnailHeld && cur == ToolId.Hands) { c = 0.72f; th = 0.7f; }
            if (swimArms) { c = 0.22f; th = 0.15f; } // flat hands paddle
            c = Mathf.Lerp(c, 0.1f, letGo);
            th = Mathf.Lerp(th, 0.05f, letGo);
            arm.SetHand(c, th);
            var cam = transform.parent;
            if (cam == null) return;
            // shoulder in view-model space (it shrinks with a tiny player)
            arm.Pose(transform.TransformPoint(VmShoulder), wrist.position, wrist.rotation, ArmRig.ElbowHint(cam, true));
            UpdateLeftArm(swimArms);
        }

        // ---- carrying a prop: both hands on a box, a fist round a handle, or the item in the cupped hand.
        // These arms live in the world (not squashed like the view model) so the hands sit on the item with real depth.
        ArmRig carryR, carryL;

        // ---- a high five: the hand goes up in front of you and claps the other one's, in the real world like the hands that carry
        ArmRig fiveR, fiveL;

        /// <summary>The hand that is up for a high five; true while there is one.</summary>
        bool UpdateFive()
        {
            var lp = NetPlayer.Local;
            var cam = transform.parent;
            bool on = lp != null && lp.fiveUp > 0.005f && cam != null && !UIState.PhoneOpen && !Carry.ShowSelf
                && !PlayerController.CamOverride;
            if (fiveR != null) fiveR.Show(on && !lp.fiveLeft);
            if (fiveL != null) fiveL.Show(on && lp.fiveLeft);
            if (!on) return false;
            bool right = !lp.fiveLeft;
            var a = right ? fiveR : fiveL;
            if (a == null)
            {
                a = ArmRig.Create("Five" + (right ? "R" : "L"), transform, CharArt.PlayerLook(lp.CharId), right, Mats.Vertex);
                a.SetHand(0.03f, 0f);
                a.SnapHand();
                if (right) fiveR = a; else fiveL = a;
            }
            HighFive.Mine(lp, cam, out var palm, out var rot);
            a.SetHand(0.03f, 0f);
            var sh = cam.position + cam.rotation * (new Vector3(right ? 0.24f : -0.24f, -0.34f, -0.05f) * lp.scale);
            a.Pose(sh, palm - rot * (new Vector3(0, -0.016f, 0.046f) * ArmRig.HandScale * lp.scale), rot, Carry.ElbowHint(cam, right));
            return true;
        }

        bool UpdateCarry(bool hide)
        {
            var held = cur == ToolId.Hands && World.I != null ? World.I.HeldBy(NetBoot.LocalId) : null;
            var cam = transform.parent;
            bool on = !hide && held != null && held.v != null && cam != null && PlayerTools.I != null && !PlayerTools.I.Inspecting
                && !PlayerTools.I.Placing && !Carry.ShowSelf;
            if (!on)
            {
                if (carryR != null) carryR.Show(false);
                if (carryL != null) carryL.Show(false);
                return false;
            }
            if (carryR == null)
            {
                var look = CharArt.PlayerLook(NetPlayer.Local != null ? NetPlayer.Local.CharId : Options.Char);
                carryR = ArmRig.Create("CarryR", transform, look, true, Mats.Vertex);
                carryL = ArmRig.Create("CarryL", transform, look, false, Mats.Vertex);
            }
            Carry.FirstPersonHands(cam, held, out var hr, out var hl, out bool two);
            PoseCarry(carryR, cam, hr, true);
            if (two && !HurtView.Mine && !(fiveL != null && fiveL.gameObject.activeSelf)) PoseCarry(carryL, cam, hl, false);
            else carryL.Show(false);
            return true;
        }

        static void PoseCarry(ArmRig a, Transform cam, Carry.Hand h, bool right)
        {
            a.Show(true);
            a.SetHand(h.curl, h.thumb);
            var sh = Carry.Shoulder(cam, right);
            // still flying into your hands: reach out towards it rather than stretching like rubber
            var d = h.wrist - sh;
            float max = (ArmRig.UpperLen + ArmRig.ForeLen) * 1.03f;
            var w = d.magnitude > max ? sh + d.normalized * max : h.wrist;
            a.Pose(sh, w, h.rot, Carry.ElbowHint(cam, right));
        }

    }
}
