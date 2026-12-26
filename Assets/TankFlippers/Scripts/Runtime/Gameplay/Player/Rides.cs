using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    public enum RideMode { None, Ground, Float, Fly }

    /// <summary>How a decor model drives when a tiny diver climbs in.</summary>
    public struct RideKind
    {
        public RideMode mode;
        /// <summary>Model forward → heading: the vehicle's rotation is Euler(0, heading + yawOff) * fix.</summary>
        public float yawOff;
        /// <summary>Undoes the tilt the decor model is built with (a sunken car lies on its side a little).</summary>
        public Quaternion fix;
        /// <summary>The rider's feet in the heading frame (x right, y up, z forward), from the vehicle's origin (unscaled model
        /// units).</summary>
        public Vector3 seat;
        /// <summary>Floating: how far the origin sits under the water line.</summary>
        public float draft;
        /// <summary>Top speed, m/s (tiny metres: a 30 cm car).</summary>
        public float speed;
        /// <summary>CharRig emote while riding (9 hands on the wheel, 6 standing arms out, 5 lying back).</summary>
        public int emote;
        public string verb, honk;
        /// <summary>0 motor, 1 paddling.</summary>
        public int sound;
        public float pitch;
    }

    /// <summary>Tiny divers drive decor: the sunken car rolls over the gravel, boats and the rubber duck float on the
    /// surface, the submarine and the UFO fly through the water. The server only says who rides what (Op.Ride); the rider's
    /// own screen drives (the vehicle follows the rider's streamed position + heading on everyone else's screen) and sends
    /// the parking spot when they get out. Lives on the World object.</summary>
    [DefaultExecutionOrder(-50)]
    public class Rides : MonoBehaviour
    {
        public static Rides I;
        /// <summary>The local player is driving a decor vehicle.</summary>
        public static bool Driving => I != null && I.myProp >= 0;

        // ------------------------------------------------------------------ kinds
        static RideKind K(RideMode m, float yawOff, Quaternion fix, Vector3 seat, float draft, float speed, int emote, string verb,
            string honk, int sound, float pitch)
            => new RideKind { mode = m, yawOff = yawOff, fix = fix, seat = seat, draft = draft, speed = speed, emote = emote, verb = verb,
                honk = honk, sound = sound, pitch = pitch };

        /// <summary>The model's ride, size not checked (use <see cref="KindOf(PropRt)"/> for gameplay).</summary>
        public static RideKind KindOf(PM m)
        {
            switch (m)
            {
                // car surfing on the roof (the cabin is solid)
                case PM.SunkenCar:
                    return K(RideMode.Ground, -90f, Quaternion.Euler(0, 0, -8f), new Vector3(0, 0.128f, -0.02f), 0, 0.55f, 6, "Drive",
                        "honk", 0, 1f);
                // the captain stands in the hatch of the tower
                case PM.Submarine:
                    return K(RideMode.Fly, 0f, Quaternion.identity, new Vector3(0, 0.098f, 0.01f), 0, 0.34f, 6, "Captain", "sonar ping", 0,
                        0.62f);
                // astride the dome
                case PM.UFO:
                    return K(RideMode.Fly, 0f, Quaternion.Inverse(Quaternion.Euler(20f, 0, 8f)), new Vector3(0.004f, 0.062f, 0.01f), 0,
                        0.46f, 9, "Fly", "beam", 0, 1.7f);
                case PM.Rowboat:
                    return K(RideMode.Float, 0f, Quaternion.Euler(0, 0, -8f), new Vector3(0, 0.018f, -0.06f), 0.03f, 0.3f, 9, "Row",
                        "splash", 1, 1f);
                // at the helm on the stern castle
                case PM.PirateShip:
                    return K(RideMode.Float, 0f, Quaternion.identity, new Vector3(0, 0.159f, -0.12f), 0.045f, 0.32f, 6, "Captain",
                        "fire the cannon", 1, 0.8f);
                case PM.RubberDuck:
                    return K(RideMode.Float, 0f, Quaternion.identity, new Vector3(0, 0.024f, -0.025f), 0.016f, 0.28f, 9, "Ride", "squeak",
                        1, 1.4f);
                // lying back in the tub, the taps behind you
                case PM.Bathtub:
                    return K(RideMode.Float, 90f, Quaternion.identity, new Vector3(0, 0.002f, -0.02f), 0.026f, 0.24f, 5, "Take a bath in",
                        "bubble", 1, 1.2f);
            }
            return default;
        }

        /// <summary>Stays on the surface when it is let go there: boats, the duck, the tub, and frogbit.</summary>
        public static bool Floats(PM m) => Afloats(m) || KindOf(m).mode == RideMode.Float;
        /// <summary>Leaves on the water (and the turtles' raft): their origin is the water line.</summary>
        public static bool Afloats(PM m) => m == PM.S_Frogbit || m == PM.S_TurtleRaft || m >= PM.S_PondLily && m <= PM.S_GiantPad;

        /// <summary>Never sinks: put it into any water and it pops up (frogbit, and above all the duck).</summary>
        public static bool Buoyant(PM m) => Afloats(m) || m == PM.RubberDuck;
        /// <summary>How deep it sits in the water.</summary>
        public static float Draft(PM m) => Afloats(m) ? 0f : KindOf(m).draft;

        /// <summary>The ride of a placed decor prop: only the right models, and only if it's the right size for a tiny diver
        /// (9 to 50 cm across).</summary>
        public static RideKind KindOf(PropRt p)
        {
            if (p == null || p.def == null || p.v == null || p.v.col == null) return default;
            var k = KindOf(p.def.model);
            if (k.mode == RideMode.None) return default;
            float r = Radius(p);
            if (r < 0.045f || r > 0.25f) return default;
            return k;
        }

        /// <summary>Half the vehicle's largest width, world metres.</summary>
        public static float Radius(PropRt p)
        {
            if (p == null || p.v == null || p.v.col == null) return 0.15f;
            var e = Vector3.Scale(p.v.col.size, p.v.col.transform.lossyScale) * 0.5f;
            return Mathf.Max(e.x, e.z);
        }

        static float Scale(PropRt p) => p != null && p.v != null ? p.v.transform.lossyScale.x : 1f;

        // ------------------------------------------------------------------ lifecycle
        void Awake() { I = this; }

        void OnDestroy()
        {
            if (I != this) return;
            if (myProp >= 0)
            {
                PlayerController.InBoat = false;
                PlayerController.CamOverride = false;
                ShowSelf(false);
            }
            I = null;
        }

        /// <summary>From World.ApplyRide / ClearRides on every peer.</summary>
        public static void Note(ulong who, int prop)
        {
            if (I == null)
            {
                if (prop < 0 || World.I == null) return;
                World.I.gameObject.AddComponent<Rides>();
            }
            if (who == NetBoot.LocalId)
            {
                if (prop >= 0) I.StartLocal(prop);
                else I.StopLocal(false);
            }
            else if (prop < 0) I.remote.Remove(who);
        }

        // ------------------------------------------------------------------ local driving
        int myProp = -1;
        RideKind kind;
        Vector3 lpos;          // the unrocked vehicle origin, tank-local (survives a tank being moved)
        float lhead;           // heading relative to the tank's yaw
        float spd, vy, lastSpd, bobT, startT, honkCd, thudCd, fxT, paddleT;
        float camYaw, camPitch = 16f, camRecenter, chaseYaw;
        static bool showing;

        void StartLocal(int id)
        {
            var w = World.I;
            if (w == null || !w.props.TryGetValue(id, out var p) || p.v == null || p.tank < 0 || !w.tanks.TryGetValue(p.tank, out var t)
                || t.v == null)
                return;
            kind = KindOf(p.def.model);
            if (kind.mode == RideMode.None) return;
            myProp = id;
            var tt = t.v.transform;
            var r = p.T.rotation * Quaternion.Inverse(kind.fix);
            float wh = r.eulerAngles.y - kind.yawOff;
            lhead = wh - tt.eulerAngles.y;
            lpos = tt.InverseTransformPoint(p.T.position);
            spd = 0;
            vy = 0;
            lastSpd = 0;
            startT = Time.time;
            camYaw = 0;
            camPitch = 16f;
            chaseYaw = wh;
            camRecenter = 0;
            ShowSelf(true);
            Sfx.Play(SfxId.Door, 0.4f, 2f);
            HUD.Toast(kind.verb + "ing the " + p.def.name + "!", ToastKind.Info);
        }

        /// <summary>Climb out, as [E] does (tests).</summary>
        public void GetOut() => StopLocal(true);

        /// <summary>Get out (send = we decided; false = the server ended it).</summary>
        void StopLocal(bool send)
        {
            if (myProp < 0) return;
            var w = World.I;
            PropRt p = null;
            TankRt t = null;
            if (w != null && w.props.TryGetValue(myProp, out p) && p.v != null && p.tank >= 0) w.tanks.TryGetValue(p.tank, out t);
            if (send && NetGame.I != null)
            {
                var pos = p != null && p.v != null ? p.T.position : Vector3.zero;
                var rot = p != null && p.v != null ? p.T.rotation : Quaternion.identity;
                if (p != null && t != null && t.v != null)
                {
                    // park level: no boat stuck mid-rock
                    var tt = t.v.transform;
                    rot = Quaternion.Euler(0, tt.eulerAngles.y + lhead + kind.yawOff, 0) * kind.fix;
                    pos = tt.TransformPoint(lpos);
                }
                NetGame.I.Cmd(new W().B(TF.Cmd.Tiny).B(10).U(0).I(0).F(0).V(pos).Q(rot).ToArray());
            }
            // hop off beside it (the swim clamp keeps you inside the glass)
            if (PlayerController.I != null && p != null && p.v != null && t != null && t.v != null)
            {
                float wh = t.v.transform.eulerAngles.y + lhead;
                var side = Quaternion.Euler(0, wh, 0) * Vector3.right * (Radius(p) + 0.035f);
                var seatW = SeatWorld(p, t);
                PlayerController.I.transform.position = seatW + side;
            }
            myProp = -1;
            PlayerController.InBoat = false;
            PlayerController.CamOverride = false;
            ShowSelf(false);
            if (NetPlayer.Local != null) NetPlayer.Local.holdYaw = 0;
            Sfx.Play(SfxId.Door, 0.35f, 2.2f);
        }

        /// <summary>The local body is first-person invisible (shadows only); riding (golf carts too) you see yourself from
        /// behind.</summary>
        public static void ShowSelf(bool on)
        {
            if (showing == on) return;
            showing = on;
            var cam = PlayerController.Cam;
            if (cam != null)
            {
                if (on) cam.cullingMask |= 1 << Layers.LocalPlayer;
                else cam.cullingMask &= ~(1 << Layers.LocalPlayer);
            }
            var np = NetPlayer.Local;
            if (np != null && np.rig != null && np.rig.rends != null)
                foreach (var r in np.rig.rends) if (r != null)
                    r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On
                        : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        Vector3 SeatWorld(PropRt p, TankRt t) =>
            t.v.transform.TransformPoint(lpos) + Quaternion.Euler(0, t.v.transform.eulerAngles.y + lhead, 0) * kind.seat * Scale(p);

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            honkCd -= dt;
            thudCd -= dt;
            var w = World.I;
            bool motor = false;
            float mVol = 0, mPitch = 1;
            if (myProp >= 0)
            {
                var me = w != null ? w.TinyOf(NetBoot.LocalId) : null;
                if (w == null || me == null || me.state != World.TinyTank || !w.props.TryGetValue(myProp, out var p) || p.v == null
                    || p.holder != World.NoOne
                    || p.tank != me.tank || !w.tanks.TryGetValue(p.tank, out var t) || t.v == null)
                    StopLocal(true);
                else
                {
                    Drive(p, t, dt);
                    if (kind.sound == 0)
                    {
                        motor = true;
                        float k = Mathf.Clamp01(Mathf.Abs(spd) / kind.speed);
                        mVol = 0.1f + 0.22f * k;
                        mPitch = kind.pitch * (0.75f + 0.65f * k);
                    }
                }
            }
            Sfx.Loop(7, motor, mVol, mPitch);
        }

        static readonly Collider[] hits = new Collider[16];

        void Drive(PropRt p, TankRt t, float dt)
        {
            var tv = t.v;
            var tt = tv.transform;
            float sc = Scale(p);
            var mv = In.Move;
            bool boost = In.G(Key.LeftShift);
            float max = kind.speed * (boost ? 1.6f : 1f);
            float want = mv.y * max * (mv.y < 0 ? 0.55f : 1f);
            bool speedUp = Mathf.Abs(want) > Mathf.Abs(spd) && (Mathf.Abs(spd) < 0.005f || Mathf.Sign(want) == Mathf.Sign(spd));
            float acc = kind.mode == RideMode.Ground ? (speedUp ? 1.7f : 2.8f) : (speedUp ? 0.9f : 0.6f);
            lastSpd = spd;
            spd = Mathf.MoveTowards(spd, want, kind.speed * acc * dt);
            // steering: a car only turns while it rolls (and backwards the other way); boats turn slowly, the sub and UFO on the spot
            float turn = kind.mode == RideMode.Ground ? 120f * Mathf.Clamp(spd / (kind.speed * 0.3f), -1f, 1f)
                : kind.mode == RideMode.Float ? 62f * (0.45f + 0.55f * Mathf.Clamp01(Mathf.Abs(spd) / kind.speed)) : 88f;
            float oldHead = lhead;
            lhead += mv.x * turn * dt;
            if (kind.mode == RideMode.Fly)
            {
                float vw = (In.G(Key.Space) ? 1f : 0f) - (In.G(Key.LeftCtrl) || In.G(Key.C) ? 1f : 0f);
                vy = Mathf.MoveTowards(vy, vw * kind.speed * 0.6f, kind.speed * 1.5f * dt);
            }
            else vy = 0;
            var oldPos = lpos;
            var hdL = Quaternion.Euler(0, lhead, 0); // tank-local heading
            lpos += hdL * Vector3.forward * spd * dt + Vector3.up * vy * dt;

            // height
            float ground = GroundLocal(tv, lpos);
            if (kind.mode == RideMode.Ground) lpos.y = Mathf.Lerp(lpos.y, ground, 1 - Mathf.Exp(-14f * dt));
            else if (kind.mode == RideMode.Float)
            {
                // rises to the surface when you climb in, bobs there; beached on the gravel when the water is too low
                float fy = Mathf.Max(ground, tv.WaterTopLocal - kind.draft * sc + Mathf.Sin(bobT * 2.1f) * 0.0015f);
                float before = lpos.y;
                lpos.y = Mathf.Lerp(lpos.y, fy, 1 - Mathf.Exp(-3.5f * dt));
                if (lpos.y - before > 0.0005f && Random.value < 0.4f)
                {
                    Fx.Scale = 0.3f;
                    Fx.Bubbles(tt.TransformPoint(lpos), 1);
                    Fx.Scale = 1f;
                }
            }
            bobT += dt;

            // the vehicle's pose
            var frameL = hdL * Rock(kind, bobT, spd, (spd - lastSpd) / Mathf.Max(dt, 1e-4f), mv.x);
            var rotL = frameL * Quaternion.Euler(0, kind.yawOff, 0) * kind.fix;

            // stay inside the glass: the whole rotated box, not just the middle
            var col = p.v.col;
            var e = col.size * 0.5f * sc;
            var c0 = col.center * sc;
            float xl = 1e9f, xh = -1e9f, yl = 1e9f, yh = -1e9f, zl = 1e9f, zh = -1e9f;
            for (int i = 0; i < 8; i++)
            {
                var cn = rotL * (c0 + new Vector3((i & 1) != 0 ? e.x : -e.x, (i & 2) != 0 ? e.y : -e.y, (i & 4) != 0 ? e.z : -e.z));
                xl = Mathf.Min(xl, cn.x);
                xh = Mathf.Max(xh, cn.x);
                yl = Mathf.Min(yl, cn.y);
                yh = Mathf.Max(yh, cn.y);
                zl = Mathf.Min(zl, cn.z);
                zh = Mathf.Max(zh, cn.z);
            }
            var half = tv.spec.size * 0.5f;
            const float m = 0.006f;
            bool wall = false, vHit = false;
            lpos.x = Fit(lpos.x, xl, xh, -half.x + m, half.x - m, ref wall);
            lpos.z = Fit(lpos.z, zl, zh, -half.z + tv.backInset + m, half.z - m, ref wall);
            if (kind.mode == RideMode.Fly)
            {
                float lo = tv.baseY + 0.003f, hi = Mathf.Max(lo + (yh - yl), tv.WaterTopLocal + 0.012f);
                lpos.y = Fit(lpos.y, yl, yh, lo, hi, ref vHit);
                if (vHit) vy = 0;
            }

            // decor in the way: back off and bounce (plants are soft: drive right through)
            var cW = tt.TransformPoint(lpos + rotL * c0);
            var rW = tt.rotation * rotL;
            if (Blocked(p, t, cW, e, rW))
            {
                var oc = tt.TransformPoint(oldPos + Quaternion.Euler(0, oldHead, 0) * Quaternion.Euler(0, kind.yawOff, 0) * kind.fix * c0);
                var orot = tt.rotation * Quaternion.Euler(0, oldHead, 0) * Quaternion.Euler(0, kind.yawOff, 0) * kind.fix;
                if (!Blocked(p, t, oc, e, orot))
                {
                    lpos = oldPos;
                    lhead = oldHead;
                    hdL = Quaternion.Euler(0, lhead, 0);
                    frameL = hdL * Rock(kind, bobT, spd, 0, 0);
                    rotL = frameL * Quaternion.Euler(0, kind.yawOff, 0) * kind.fix;
                    wall = true;
                }
            }
            if (wall && Mathf.Abs(spd) > kind.speed * 0.12f)
            {
                if (thudCd <= 0)
                {
                    thudCd = 0.35f;
                    Sfx.Play(SfxId.Thud, 0.25f + 0.3f * Mathf.Clamp01(Mathf.Abs(spd) / kind.speed), 1.9f);
                    CamShake.Add(0.12f * Mathf.Clamp01(Mathf.Abs(spd) / kind.speed));
                    var nose = tt.TransformPoint(lpos) + tt.rotation * hdL * Vector3.forward * Radius(p) * Mathf.Sign(spd);
                    Fx.Scale = 0.3f;
                    Fx.Bubbles(nose + Vector3.up * 0.03f, 4);
                    Fx.Scale = 1f;
                }
                spd *= -0.25f;
            }
            else if (wall) spd = 0;

            // place it, the rider on the seat, the chase camera behind
            var hdW = Quaternion.Euler(0, tt.eulerAngles.y + lhead, 0);
            var seatW = tt.TransformPoint(lpos) + hdW * kind.seat * sc;
            var frameW = tt.rotation * frameL;
            p.T.SetPositionAndRotation(seatW - frameW * kind.seat * sc, tt.rotation * rotL);
            PlayerController.InBoat = true;
            PlayerController.BoatSeat = seatW;
            PlayerController.BoatTurn = 0;
            PlayerController.BoatSpeed = Mathf.Abs(spd);
            if (NetPlayer.Local != null) NetPlayer.Local.holdYaw = hdW.eulerAngles.y;
            MovingFx(p, kind, p.T, spd, dt, true);
            ChaseCam(p, tv, seatW, hdW.eulerAngles.y, dt);
        }

        static float Fit(float v, float lo, float hi, float min, float max, ref bool hit)
        {
            if (max - min < hi - lo) { hit = true; return (min + max) * 0.5f - (lo + hi) * 0.5f; }
            if (v + lo < min) { hit = true; return min - lo; }
            if (v + hi > max) { hit = true; return max - hi; }
            return v;
        }

        static float GroundLocal(TankView tv, Vector3 lp)
        {
            float y = tv.baseY;
            if (tv.gravel != null)
            {
                var gc = tv.gravel.GetComponent<Collider>();
                var o = tv.transform.TransformPoint(new Vector3(lp.x, tv.glassBottom + tv.spec.size.y, lp.z));
                if (gc != null && gc.enabled && gc.Raycast(new Ray(o, Vector3.down), out var h, tv.spec.size.y + 0.2f))
                    y = tv.transform.InverseTransformPoint(h.point).y;
            }
            return y;
        }

        static bool Blocked(PropRt self, TankRt t, Vector3 c, Vector3 e, Quaternion r)
        {
            int n = Physics.OverlapBoxNonAlloc(c, e * 0.9f, hits, r, 1 << Layers.Prop, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var pr = World.I.PropAt(hits[i]);
                if (pr == null || pr.id == self.id || pr.tank != t.id || pr.holder != World.NoOne || PropView.IsPlant(pr.def.model))
                    continue;
                return true;
            }
            return false;
        }

        /// <summary>The roll and pitch on top of the heading: boats bob and lean into turns, the car squats when it
        /// speeds up, the sub dips its nose, the UFO wobbles.</summary>
        static Quaternion Rock(RideKind k, float t, float spd, float accel, float steer)
        {
            float s = k.speed > 0 ? Mathf.Clamp(spd / k.speed, -1.6f, 1.6f) : 0;
            switch (k.mode)
            {
                case RideMode.Float:
                    return Quaternion.Euler(Mathf.Sin(t * 1.7f) * 2.2f - s * 3.5f, 0,
                        Mathf.Sin(t * 1.3f) * 2.8f - steer * Mathf.Abs(s) * 5f);
                case RideMode.Ground:
                    return Quaternion.Euler(-Mathf.Clamp(accel / Mathf.Max(k.speed, 0.01f), -3f, 3f) * 1.2f,
                        0, -steer * Mathf.Abs(s) * 2.5f);
                case RideMode.Fly:
                    return k.pitch > 1.2f ? Quaternion.Euler(Mathf.Sin(t * 2.3f) * 4f + s * 4f, 0, Mathf.Cos(t * 1.9f) * 4f - steer * 10f)
                        : Quaternion.Euler(s * 5f + Mathf.Sin(t * 1.1f) * 1.2f, 0, -steer * 6f);
            }
            return Quaternion.identity;
        }

        void ChaseCam(PropRt p, TankView tv, Vector3 seatW, float heading, float dt)
        {
            var look = In.Look * Options.Sens * 0.06f;
            camYaw += look.x;
            camPitch = Mathf.Clamp(camPitch + (Options.InvertY ? look.y : -look.y), -25f, 70f);
            if (Mathf.Abs(look.x) > 0.05f) camRecenter = 1.4f;
            camRecenter -= dt;
            if (camRecenter <= 0 && Mathf.Abs(spd) > kind.speed * 0.25f) camYaw = Mathf.LerpAngle(camYaw, 0, 1 - Mathf.Exp(-2f * dt));
            chaseYaw = Mathf.LerpAngle(chaseYaw, heading, 1 - Mathf.Exp(-5f * dt));
            var crot = Quaternion.Euler(camPitch, chaseYaw + camYaw, 0);
            float r = Radius(p);
            var focus = seatW + Vector3.up * 0.09f;
            float want = 0.14f + r * 1.6f + Mathf.Clamp01(Mathf.Abs(spd) / kind.speed) * 0.05f;
            var cpos = focus + crot * Vector3.back * want;
            // keep the camera inside the tank: no glass edges across the view
            var tt = tv.transform;
            var lc = tt.InverseTransformPoint(cpos);
            var half = tv.spec.size * 0.5f;
            lc.x = Mathf.Clamp(lc.x, -half.x + 0.012f, half.x - 0.012f);
            lc.z = Mathf.Clamp(lc.z, -half.z + tv.backInset + 0.012f, half.z - 0.012f);
            lc.y = Mathf.Clamp(lc.y, tv.baseY + 0.015f, tv.glassBottom + tv.spec.size.y + 0.04f);
            cpos = tt.TransformPoint(lc);
            var to = focus + Vector3.up * 0.015f - cpos;
            PlayerController.CamOverride = true;
            PlayerController.CamPos = cpos;
            PlayerController.CamRot = to.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(to) : crot;
        }

        /// <summary>Called by PlayerTools while driving: prompts, honking, getting out.</summary>
        public void DriveInput(out string prompt, out string prompt2)
        {
            prompt = "[E] Get out";
            prompt2 = (kind.mode == RideMode.Fly ? "[W]/[S] [A]/[D] fly · [Space]/[Ctrl] up / down"
                : kind.mode == RideMode.Ground ? "[W]/[S] drive · [A]/[D] steer"
                : "[W]/[S] paddle · [A]/[D] steer")
                + " · [Shift] boost · [LMB] " + kind.honk;
            if (Time.time - startT > 0.3f && In.Down(Key.E)) { StopLocal(true); return; }
            if (In.LMBDown && honkCd <= 0)
            {
                honkCd = 0.45f;
                NetGame.I.Cmd(new W().B(TF.Cmd.Tiny).B(11).U(0).I(0).F(0).ToArray());
            }
        }

        // ------------------------------------------------------------------ everyone: place the vehicles others drive
        class Remote { public float head, bobT, fxT, paddleT; public bool init; }
        readonly Dictionary<ulong, Remote> remote = new Dictionary<ulong, Remote>();

        /// <summary>The heading a rider faces (smoothed for remote riders; their holdYaw arrives 20 times a second).</summary>
        public static float HeadingOf(ulong who, float fallback)
        {
            if (I == null) return fallback;
            if (who == NetBoot.LocalId) return NetPlayer.Local != null ? NetPlayer.Local.holdYaw : fallback;
            return I.remote.TryGetValue(who, out var r) && r.init ? r.head : fallback;
        }

        void LateUpdate()
        {
            var w = World.I;
            if (w == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Afloat(w, dt);
            if (w.rides.Count == 0) return;
            foreach (var kv in w.rides)
            {
                ulong who = kv.Key;
                if (who == NetBoot.LocalId) continue; // the local ride is placed by Drive
                if (!w.props.TryGetValue(kv.Value, out var p) || p.v == null || p.holder != World.NoOne) continue;
                var np = NetPlayer.Get(who);
                if (np == null) continue;
                var k = KindOf(p.def.model);
                if (k.mode == RideMode.None) continue;
                if (!remote.TryGetValue(who, out var st)) remote[who] = st = new Remote();
                float before = st.head;
                st.head = st.init ? Mathf.LerpAngle(st.head, np.holdYaw, 1 - Mathf.Exp(-12f * dt)) : np.holdYaw;
                st.init = true;
                float steer = Mathf.Clamp(Mathf.DeltaAngle(before, st.head) / Mathf.Max(dt, 1e-4f) / 60f, -1f, 1f);
                st.bobT += dt;
                float sc = Scale(p);
                var frame = Quaternion.Euler(0, st.head, 0) * Rock(k, st.bobT, np.speed, 0, steer);
                var seat = np.transform.position;
                p.T.SetPositionAndRotation(seat - frame * k.seat * sc, frame * Quaternion.Euler(0, k.yawOff, 0) * k.fix);
                st.fxT -= dt;
                if (st.fxT <= 0) { st.fxT = 0.11f; MovingFx(p, k, p.T, np.speed, 0.11f, false); }
                if (k.sound == 1 && np.speed > k.speed * 0.15f)
                {
                    st.paddleT -= dt * np.speed / k.speed;
                    if (st.paddleT <= 0)
                    {
                        st.paddleT = 0.55f;
                        Sfx.At(SfxId.Splash, p.T.position, 0.25f, 1.9f * k.pitch);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ parked boats stay afloat
        readonly List<int> afloat = new List<int>();
        float scanT;

        /// <summary>A boat (or the duck, or the tub) parked on the surface (prop count 1) rides the water level up and down
        /// and bobs; drain the tank and it settles on the gravel.</summary>
        void Afloat(World w, float dt)
        {
            scanT -= dt;
            if (scanT <= 0)
            {
                scanT = 0.5f;
                afloat.Clear();
                foreach (var p in w.props.Values)
                    if (p.holder == World.NoOne && p.tank >= 0 && p.slot < 0 && (Buoyant(p.def.model) || p.count == 1
                        && Floats(p.def.model)))
                        afloat.Add(p.id);
            }
            foreach (var id in afloat)
            {
                if (!w.props.TryGetValue(id, out var p) || p.v == null || p.holder != World.NoOne || p.tank < 0) continue;
                if (w.RiderOf(id) != World.NoOne || !w.tanks.TryGetValue(p.tank, out var t) || t.v == null) continue;
                var k = KindOf(p.def.model);
                var tv = t.v;
                var tt = tv.transform;
                var lp = tt.InverseTransformPoint(p.T.position);
                // leaves on the water, roots below it: with the level up and down, and flat on the floor of a drained tank
                if (Afloats(p.def.model))
                {
                    float top = tv.FloatLocal, bed = tv.BedY(lp.x, lp.z) + (p.def.model == PM.S_TurtleRaft ? 0.012f : 0.008f);
                    lp.y = Mathf.Lerp(lp.y, Mathf.Max(top + Mathf.Sin(Time.time * 1.3f + id) * 0.0012f, bed), 1 - Mathf.Exp(-3f * dt));
                    p.T.position = tt.TransformPoint(lp);
                    continue;
                }
                float sc = Scale(p), ground = GroundLocal(tv, lp);
                float bob = Time.time * 1.9f + id * 1.7f;
                float surf = tv.FloatLocal - k.draft * sc;
                bool floating = surf > ground + 0.002f;
                if (Buoyant(p.def.model) && floating) Shove(w, p, t, ref lp, surf, dt);
                lp.y = Mathf.Lerp(lp.y, floating ? surf + Mathf.Sin(bob) * 0.0012f : ground, 1 - Mathf.Exp(-3f * dt));
                var q = p.T.rotation * Quaternion.Inverse(k.fix) * Quaternion.Euler(0, -k.yawOff, 0);
                var rock = floating ? Quaternion.Euler(Mathf.Sin(bob * 0.9f) * 1.6f, 0, Mathf.Sin(bob * 0.7f) * 2.2f) : Quaternion.identity;
                p.T.SetPositionAndRotation(tt.TransformPoint(lp),
                    Quaternion.Euler(0, q.eulerAngles.y, 0) * rock * Quaternion.Euler(0, k.yawOff, 0) * k.fix);
            }
        }

        class Bob
        {
            public Vector3 vel, sent;
            public float spin, squeak, still;
            public bool moved;
        }

        readonly Dictionary<int, Bob> bobs = new Dictionary<int, Bob>();

        /// <summary>The duck gets out of nobody's way: a net, a brush or a diver pushes it across the water, it bumps off the glass,
        /// turns, squeaks and drifts to a stop. Every peer moves its own; when it lies still the server tells them where.</summary>
        void Shove(World w, PropRt p, TankRt t, ref Vector3 lp, float surf, float dt)
        {
            if (!bobs.TryGetValue(p.id, out var b)) bobs[p.id] = b = new Bob { sent = lp };
            var tv = t.v;
            float r = Radius(p);
            b.squeak -= dt;
            foreach (var np in NetPlayer.All)
            {
                if (np == null) continue;
                bool tiny = w.TinyState(np.OwnerClientId) == World.TinyTank;
                if (tiny)
                {
                    var dl = tv.WorldToLocal(np.transform.position);
                    if (Mathf.Abs(dl.y - surf) < 0.09f) Bump(b, tv, ref lp, dl, r + 0.03f, 0.25f, dt);
                    continue;
                }
                if (!np.toolEngaged || !tv.InsideTank(np.AimPoint, 0.02f)) continue;
                // (the hoop near the surface, or the pole that goes down to it)
                var hoop = tv.WorldToLocal(np.AimPoint);
                bool net = np.tool == (int)ToolId.Net;
                float under = surf - hoop.y;
                if (under < (net ? 0.13f : 0.08f)) Bump(b, tv, ref lp, hoop, r + (net ? 0.1f : 0.05f), 0.7f, dt);
                else
                {
                    var d = tv.transform.InverseTransformDirection(
                        WorldTool.PoleDir(tv, np.AimPoint, np.transform.position + Vector3.up * 1.5f, out _));
                    if (d.y > 0.05f) Bump(b, tv, ref lp, hoop + d * (under / d.y), r + 0.015f, 0.7f, dt);
                }
            }
            b.vel.y = 0;
            if (b.vel.sqrMagnitude > 1e-7f)
            {
                var to = lp + b.vel * dt;
                float hx = tv.spec.size.x * 0.5f - r - 0.01f, hz = tv.spec.size.z * 0.5f - r - 0.01f, zb = -hz + tv.backInset;
                if (Mathf.Abs(to.x) > hx) { to.x = Mathf.Clamp(to.x, -hx, hx); b.vel.x *= -0.55f; b.spin += b.vel.z * 300f; }
                if (to.z > hz || to.z < zb) { to.z = Mathf.Clamp(to.z, Mathf.Min(zb, hz),
                    hz); b.vel.z *= -0.55f; b.spin -= b.vel.x * 300f; }
                // (the bank of a pool: it doesn't waddle ashore)
                if (tv.Viv && tv.BedY(to.x, to.z) > surf) { b.vel *= -0.5f; to = lp; }
                to.y = lp.y;
                lp = to;
                b.vel *= Mathf.Exp(-1.3f * dt);
                p.T.Rotate(0, b.spin * dt, 0, Space.World);
                b.spin *= Mathf.Exp(-1.6f * dt);
                b.moved = true;
            }
            if (!NetBoot.IsServer || !b.moved || b.vel.magnitude > 0.012f) { b.still = 0; return; }
            b.vel = Vector3.zero;
            b.still += dt;
            if (b.still < 0.6f) return;
            b.moved = false;
            if ((lp - b.sent).sqrMagnitude < 0.0004f) return;
            b.sent = lp;
            w.S_Settle(p, tv.LocalToWorld(lp));
        }

        static void Bump(Bob b, TankView tv, ref Vector3 lp, Vector3 by, float reach, float power, float dt)
        {
            var d = lp - by;
            d.y = 0;
            float m = d.magnitude;
            if (m >= reach) return;
            var n = m > 1e-3f ? d / m : Vector3.right;
            lp += n * Mathf.Min(reach - m, dt * 0.9f);
            float into = Vector3.Dot(b.vel, n);
            if (into < power * 0.45f) b.vel += n * (power * 0.45f - into);
            b.spin += Mathf.Sign(n.x * n.z + 0.01f) * 160f * dt * 6f;
            if (b.squeak > 0) return;
            b.squeak = 0.7f;
            var at = tv.LocalToWorld(lp);
            Fx.Ring(at, 0.14f);
            Sfx.At(SfxId.Squeak, at, 0.22f, Random.Range(1.5f, 1.9f));
        }

        /// <summary>Dust behind the car, bubbles from the propeller, a bow wave and wake on the boats, sparkles under the UFO.</summary>
        void MovingFx(PropRt p, RideKind k, Transform v, float speed, float dt, bool local)
        {
            float a = Mathf.Abs(speed);
            if (local)
            {
                fxT -= dt;
                if (k.sound == 1 && a > k.speed * 0.15f)
                {
                    paddleT -= dt * a / k.speed;
                    if (paddleT <= 0) { paddleT = 0.55f; Sfx.Play(SfxId.Splash, 0.2f, 1.9f * k.pitch); }
                }
                if (fxT > 0) return;
                fxT = 0.11f;
            }
            if (a < k.speed * 0.1f && k.mode != RideMode.Fly) return;
            float r = Radius(p);
            var fwd = Quaternion.Euler(0, v.eulerAngles.y - k.yawOff, 0) * Vector3.forward;
            var back = v.position - fwd * r * Mathf.Sign(speed == 0 ? 1 : speed);
            Fx.Scale = 0.3f;
            switch (k.mode)
            {
                case RideMode.Ground: Fx.Dust(back + Vector3.up * 0.01f, Vector3.up - fwd * 0.5f, new Color(0.62f, 0.56f, 0.44f), 1); break;
                case RideMode.Fly:
                    if (k.pitch > 1.2f) Fx.Sparkle(v.position + Vector3.down * 0.005f, 1);
                    else if (a > 0.02f) Fx.Bubbles(back + Vector3.up * 0.07f * Scale(p), 2);
                    break;
                case RideMode.Float:
                    Fx.Splash(v.position + fwd * r + Vector3.up * k.draft * Scale(p), Vector3.up + fwd * 0.4f, 1);
                    Fx.Foam(back + Vector3.up * k.draft * Scale(p), Vector3.up, 1);
                    break;
            }
            Fx.Scale = 1f;
        }

        /// <summary>PlayFx kind 10 on every peer: the vehicle's horn.</summary>
        public static void HonkFx(Vector3 p, PM m)
        {
            Fx.Scale = 0.3f;
            switch (m)
            {
                case PM.SunkenCar: Sfx.At(SfxId.Horn, p, 0.7f, 2.3f); Fx.Bubbles(p + Vector3.up * 0.06f, 3); break;
                case PM.Submarine: Sfx.At(SfxId.Ding, p, 0.8f, 0.55f); Fx.Bubbles(p + Vector3.up * 0.16f, 6); break;
                case PM.UFO: Sfx.At(SfxId.Sparkle, p, 0.8f, 0.75f); Fx.Sparkle(p, 10); break;
                case PM.Rowboat:
                    Sfx.At(SfxId.Splash, p, 0.6f, 1.5f);
                    Fx.Splash(p + Vector3.up * 0.03f, Vector3.up, 6);
                    break;
                case PM.PirateShip:
                    Sfx.At(SfxId.Thud, p, 1f, 0.55f);
                    Fx.Smoke(p + Vector3.up * 0.07f, 3);
                    if (NetPlayer.Local != null && Vector3.Distance(NetPlayer.Local.transform.position, p) < 0.8f) CamShake.Add(0.15f);
                    break;
                case PM.RubberDuck: Sfx.At(SfxId.Squish, p, 0.9f, 2.1f); Fx.Stars(p + Vector3.up * 0.08f, 3); break;
                default: Sfx.At(SfxId.Bubble, p, 0.9f, 0.8f); Fx.Bubbles(p + Vector3.up * 0.05f, 10); break;
            }
            Fx.Scale = 1f;
        }
    }
}
