using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>The shop van in town: anyone can drive it (seat 0) or ride along (seats 1-3), with the water trailer in tow.
    /// The driver simulates it locally (an arcade bicycle model with box-cast collisions) and streams the pose; everybody
    /// else places it from the driver's player, like the jet boats on the lake. Van and trailer stand on the town's hillside
    /// (<see cref="Locations.GroundY"/>): every peer works out their height and tilt from the plan position. Runs before
    /// PlayerController so the seat and the chase camera use this frame's pose.</summary>
    [DefaultExecutionOrder(-20)]
    public class VanDrive : MonoBehaviour
    {
        public static VanDrive I;
        public static bool Seated => I != null && I.mySeat >= 0;
        public static bool Driving => I != null && I.mySeat == 0;

        /// <summary>Van-local seat positions (feet), driver first.</summary>
        public static readonly Vector3[] Seats = { new Vector3(-0.45f, 0.55f, 0.95f), new Vector3(0.45f, 0.55f, 0.95f),
            new Vector3(-0.45f, 0.55f, -0.7f), new Vector3(0.45f, 0.55f, -0.7f) };
        static readonly string[] SeatNames = { "driver's seat", "passenger seat", "back seat", "back seat" };
        const float Wheelbase = 3.15f, MaxFwd = 16f, Cruise = 11.5f, MaxRev = 5f, HitchZ = -2.3f, TrailerLen = 2.25f;
        static readonly Vector3 VanHalf = new Vector3(0.98f, 0.85f, 2.45f), VanCenter = new Vector3(0, 1.16f, 0.2f);
        static readonly Vector3 TrailerHalf = new Vector3(0.95f, 0.85f, 1.45f), TrailerCenter = new Vector3(0, 1.2f, GearArt.TrailerZ);
        static int Mask => Layers.M(Layers.Default, Layers.Glass, Layers.Interact, Layers.PlayerBlock, Layers.Npc);

        World w;
        Transform van, trailer;
        readonly Transform[] wheels = new Transform[4];
        public int mySeat = -1;
        float unboardT = -9;
        // the driver's simulation
        Vector3 pos, axle;
        float yaw, spd, steer;
        // what everybody sees
        Vector3 visPos, visAxle;
        float visYaw, visTYaw, visSpd, visSteer, lastVisYaw, seatYaw;
        float rearSpin, rpm, revT, limitT, revSmokeT, squat, charge;
        bool revHeld;
        float wheelSpin, poseSendT, crashCd, bumpCd, honkCd, smokeT, tilt, pitchK;
        float camYaw, camPitch = 14f, camRecenter, camDist = 8f, chaseYaw;
        readonly Collider[] hits = new Collider[24];
        readonly RaycastHit[] rayHits = new RaycastHit[16];

        public float Speed => mySeat == 0 ? spd : visSpd;
        /// <summary>Where a seat is right now on this screen (feet), body lean included.</summary>
        public Vector3 SeatWorld(int seat) =>
            visPos + visRot * Quaternion.Euler(0, 0, tilt) * Seats[Mathf.Clamp(seat, 0, Seats.Length - 1)];
        Quaternion visRot = Quaternion.identity;
        /// <summary>The van's tilt on the slope: degrees nose-up (tests).</summary>
        public float Pitch => -Mathf.DeltaAngle(0, visRot.eulerAngles.x);
        float bornT;
        public Vector3 Pos => visPos;
        public float Yaw => visYaw;

        public void Init(World world, Transform vanT, Transform trailerT)
        {
            w = world;
            van = vanT;
            trailer = trailerT;
            for (int i = 0; i < 4; i++) wheels[i] = van.Find("Wheel" + i);
            foreach (var t in new[] { van, trailer })
            {
                if (t == null) continue;
                // moving colliders
                var rb = t.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            visPos = pos = w.vanPos;
            visYaw = yaw = lastVisYaw = chaseYaw = w.vanYaw;
            visTYaw = w.vanTrailerYaw;
            visRot = Stand(ref visPos, visYaw, out _);
            pos = visPos;
            visAxle = axle = AxleOf(visPos, visYaw, visTYaw);
            proxyVan = MakeProxy("VanProxy", VanHalf);
            proxyTrailer = MakeProxy("TrailerProxy", TrailerHalf);
            I = this;
            bornT = Time.time;
            Apply();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (mySeat >= 0) { PlayerController.InBoat = false; PlayerController.CamOverride = false; }
            Sfx.Loop(5, false, 0, 1);
            Sfx.Loop(8, false, 0, 1);
            if (NetPlayer.Local != null) NetPlayer.Local.revving = false;
        }

        static Vector3 Hitch(Vector3 p, float y) => p + Quaternion.Euler(0, y, 0) * new Vector3(0, 0, HitchZ);
        static Vector3 AxleOf(Vector3 p, float y, float ty) => Hitch(p, y) + Quaternion.Euler(0, ty, 0) * new Vector3(0, 0, -TrailerLen);

        // ------------------------------------------------------------------ on the slope
        float Gy(Vector3 p) => Locations.GroundY(w.info, w.root, p);
        const float WheelF = 1.65f, WheelB = -1.5f, Track = 0.85f, MaxSlope = 0.4f;

        /// <summary>The van standing on the ground at a plan position: its height, its tilt (from the ground under its four
        /// wheels) and how steep that is.</summary>
        Quaternion Stand(ref Vector3 p, float y, out float steep)
        {
            var q = Quaternion.Euler(0, y, 0);
            Vector3 f = q * Vector3.forward, r = q * Vector3.right;
            float fl = Gy(p + f * WheelF - r * Track), fr = Gy(p + f * WheelF + r * Track), bl = Gy(p + f * WheelB - r * Track),
                br = Gy(p + f * WheelB + r * Track);
            float hf = (fl + fr) * 0.5f, hb = (bl + br) * 0.5f;
            p.y = Mathf.Lerp(hb, hf, -WheelB / (WheelF - WheelB));
            var df = f * (WheelF - WheelB) + Vector3.up * (hf - hb);
            var dr = r * (2f * Track) + Vector3.up * (fr + br - fl - bl) * 0.5f;
            steep = Mathf.Max(Mathf.Abs(hf - hb) / (WheelF - WheelB), Mathf.Abs(dr.y) / (2f * Track));
            return Quaternion.LookRotation(df, Vector3.Cross(df, dr));
        }

        /// <summary>The trailer on the slope: from its axle up (or down) to the hitch.</summary>
        void StandTrailer(Vector3 p, Quaternion vr, float ty, out Vector3 tp, out Quaternion tr)
        {
            var h = p + vr * new Vector3(0, 0, HitchZ);
            var q = Quaternion.Euler(0, ty, 0);
            Vector3 ax = h - q * Vector3.forward * TrailerLen, r = q * Vector3.right * Track;
            float l = Gy(ax - r), rt = Gy(ax + r);
            ax.y = (l + rt) * 0.5f;
            var df = h - ax;
            var dr = 2f * r + Vector3.up * (rt - l);
            tr = Quaternion.LookRotation(df, Vector3.Cross(df, dr));
            tp = h - tr * new Vector3(0, 0, HitchZ);
        }

        /// <summary>The trailer is pulled by its hitch: its axle trails behind on a rope, never jack-knifing past 75°.</summary>
        static float Trail(Vector3 p, float y, ref Vector3 ax)
        {
            var h = Hitch(p, y);
            var d = ax - h;
            d.y = 0;
            if (d.sqrMagnitude < 0.0001f) d = Quaternion.Euler(0, y, 0) * Vector3.back;
            float ty = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg;
            float rel = Mathf.DeltaAngle(y, ty);
            if (Mathf.Abs(rel) > 75f) ty = y + Mathf.Sign(rel) * 75f;
            ax = h + Quaternion.Euler(0, ty, 0) * new Vector3(0, 0, -TrailerLen);
            ax.y = p.y;
            return ty;
        }

        // ================================================================== every frame
        void Update()
        {
            if (w == null || w.root == null || van == null) return;
            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
            int seat = w.VanSeatOf(NetBoot.LocalId);
            if (Time.time - unboardT < 1.2f) seat = -1; // just hopped out: the server hasn't caught up yet
            if (seat != mySeat)
            {
                if (seat >= 0) Board(seat); else Unseat(true);
            }
            crashCd -= dt;
            bumpCd -= dt;
            honkCd -= dt;
            if (mySeat == 0) Drive(dt);
            else
            {
                revHeld = false;
                charge = 0;
                if (NetPlayer.Local != null) NetPlayer.Local.revving = false;
            }
            Place(dt);
            Rev(dt);
            Apply();
            if (mySeat >= 0) SitAndCamera(dt);
            BumpLocalPlayer();
            Engine();
        }

        void Board(int seat)
        {
            bool wasOut = mySeat < 0;
            mySeat = seat;
            if (seat == 0)
            {
                pos = visPos;
                yaw = visYaw;
                axle = visAxle;
                spd = 0;
                steer = 0;
                poseSendT = 0;
            }
            seatYaw = visYaw;
            chaseYaw = visYaw;
            camYaw = 0;
            camPitch = 14f;
            camDist = 8f;
            PlayerController.InBoat = true;
            if (wasOut && Time.time - bornT > 2f) // (not when the crew drove in and stays seated through the location change)
            {
                Sfx.Play(SfxId.Door, 0.7f);
                HUD.Toast(seat == 0
                    ? "Behind the wheel! [W]/[S] drive · [A]/[D] steer · [Shift] boost · [Space] handbrake · [W]+[Space] rev it up · [LMB] honk · [F] get out"
                    : "Riding along! [LMB] honk · [F] get out", ToastKind.Info);
            }
        }

        void Unseat(bool placeOutside)
        {
            int was = mySeat;
            mySeat = -1;
            PlayerController.InBoat = false;
            PlayerController.CamOverride = false;
            if (placeOutside && was >= 0 && PlayerController.I != null) PlayerController.I.Teleport(ExitPoint(was), visYaw, 0);
        }

        // ------------------------------------------------------------------ driving (the driver's peer)
        void Drive(float dt)
        {
            bool held = w.Washing && w.InBay(pos, yaw) == 2; // (the brushes have her)
            var mv = In.Blocked || held ? Vector2.zero : In.Move;
            bool brake = held || In.G(Key.Space), boost = In.G(Key.LeftShift);
            float thr = mv.y;
            // gas and brake together ([W] + [S], or [W] + [Space]): she stands still and howls; let go of the brake to launch
            bool gas = !held && (thr > 0.05f || In.G(Key.W) || In.G(Key.UpArrow)), foot = brake || gas && (In.G(Key.S) || In.G(Key.DownArrow));
            bool rev = gas && foot;
            if (rev) { charge = Mathf.Min(1f, charge + dt / 1.3f); brake = true; }
            else
            {
                if (revHeld && gas && charge > 0.25f && Mathf.Abs(spd) < 1.5f)
                {
                    spd = Mathf.Lerp(3f, 9.5f, charge);
                    CamShake.Add(0.2f + 0.3f * charge);
                    Sfx.At(SfxId.Squeak, visPos, 0.8f, 0.55f);
                }
                charge = 0;
            }
            revHeld = rev;
            if (NetPlayer.Local != null) NetPlayer.Local.revving = rev;
            if (brake) spd = Mathf.MoveTowards(spd, 0, 15f * DayTime.Grip * dt);
            else if (thr > 0.05f)
            {
                if (spd < -0.2f) spd = Mathf.MoveTowards(spd, 0, 13f * DayTime.Grip * dt);
                else spd = Mathf.MoveTowards(spd, thr * (boost ? MaxFwd : Cruise), (boost ? 6.5f : 5f) * dt);
            }
            else if (thr < -0.05f)
            {
                if (spd > 0.2f) spd = Mathf.MoveTowards(spd, 0, 13f * DayTime.Grip * dt);
                else spd = Mathf.MoveTowards(spd, thr * MaxRev, 4f * dt);
            }
            else spd = Mathf.MoveTowards(spd, 0, 2.4f * dt);
            float maxSteer = Mathf.Lerp(35f, 13f, Mathf.Clamp01(Mathf.Abs(spd) / MaxFwd));
            steer = Mathf.MoveTowards(steer, mv.x * maxSteer, (Mathf.Abs(mv.x) > 0.05f ? 110f : 160f) * dt);
            float yawRate = spd / Wheelbase * Mathf.Tan(steer * Mathf.Deg2Rad) * Mathf.Rad2Deg;
            if (brake && Mathf.Abs(spd) > 4f)
            {
                yawRate *= 1.45f + 0.4f * DayTime.Rain; // (she swings round further on a wet road)
                smokeT -= dt;
                if (smokeT <= 0)
                {
                    smokeT = 0.05f;
                    Fx.Smoke(van.TransformPoint(new Vector3(Random.value < 0.5f ? -0.9f : 0.9f, 0.1f, -1.5f)), 1);
                }
            }
            float ny = yaw + yawRate * dt;
            var np = pos + Quaternion.Euler(0, ny, 0) * Vector3.forward * (spd * dt);
            // stay in town
            var l = w.root.InverseTransformPoint(np);
            var a = w.info.driveArea;
            bool edge = l.x < a.xMin || l.x > a.xMax || l.z < a.yMin || l.z > a.yMax;
            l.x = Mathf.Clamp(l.x, a.xMin, a.xMax);
            l.z = Mathf.Clamp(l.z, a.yMin, a.yMax);
            np = w.root.TransformPoint(l);
            Stand(ref np, ny, out float steep);
            Stand(ref pos, yaw, out float steepNow);
            if (edge) spd *= 0.5f;
            // a bank too steep to climb (or to drive off) stops the van like a wall; it can always back away from one
            bool bank = steep > MaxSlope && steep > steepNow + 0.002f;
            if (bank || Blocked(np, ny))
            {
                if (Mathf.Abs(spd) > 2.5f && crashCd <= 0)
                {
                    crashCd = 0.45f;
                    float k = Mathf.Clamp01(Mathf.Abs(spd) / 14f);
                    Sfx.At(SfxId.Thud, van.position + Vector3.up, 0.6f + k * 0.5f, 0.7f);
                    if (k > 0.45f) Sfx.At(SfxId.Bonk, van.position + Vector3.up, 0.6f, 0.6f);
                    CamShake.Add(0.15f + k * 0.5f);
                    Fx.Dust(van.TransformPoint(new Vector3(0, 0.8f, spd > 0 ? 2.6f : -2.4f)), Vector3.up, new Color(0.8f, 0.78f, 0.72f), 6);
                }
                var nx = new Vector3(np.x, pos.y, pos.z);
                var nz = new Vector3(pos.x, pos.y, np.z);
                if (!Steeper(nx, ny, steepNow) && !Blocked(nx, ny))
                {
                    pos = nx;
                    yaw = ny;
                    spd *= 0.7f;
                }
                else if (!Steeper(nz, ny, steepNow) && !Blocked(nz, ny))
                {
                    pos = nz;
                    yaw = ny;
                    spd *= 0.7f;
                }
                else if (!Steeper(pos, ny, steepNow) && !Blocked(pos, ny)) { yaw = ny; spd *= -0.2f; }
                else spd *= -0.25f;
            }
            else { pos = np; yaw = ny; }
            Trail(pos, yaw, ref axle);
            if (NetPlayer.Local != null) NetPlayer.Local.holdYaw = yaw;
            poseSendT -= dt;
            if (poseSendT <= 0)
            {
                poseSendT = 0.25f;
                var ax = axle;
                float ty = Trail(pos, yaw, ref ax);
                NetGame.I.Cmd(new W().B(TF.Cmd.VanPose).V(pos).F(yaw).F(ty).ToArray());
            }
        }

        bool Steeper(Vector3 p, float y, float now)
        {
            Stand(ref p, y, out float s);
            return s > MaxSlope && s > now + 0.002f;
        }

        /// <summary>Van and trailer boxes for a van pose (the trailer swings behind on its hitch).</summary>
        void Boxes(Vector3 p, float y, Vector3 ax, out Vector3 vc, out Quaternion vr, out Vector3 tc, out Quaternion tr)
        {
            vr = Stand(ref p, y, out _);
            vc = p + vr * VanCenter;
            float ty = Trail(p, y, ref ax);
            StandTrailer(p, vr, ty, out var tp, out tr);
            tc = tp + tr * TrailerCenter;
        }

        /// <summary>A move is blocked only if it pushes the van or trailer deeper into something. Anything already
        /// overlapping (a car that drove into the trailer, a hedge we spawned against) never locks the van in place:
        /// driving away from it is always allowed.</summary>
        bool Blocked(Vector3 p, float y)
        {
            Boxes(p, y, axle, out var vc, out var vr, out var tc, out var tr);
            Boxes(pos, yaw, axle, out var ovc, out var ovr, out var otc, out var otr);
            return Deeper(proxyVan, VanHalf, vc, vr, ovc, ovr)
                || trailer != null && Deeper(proxyTrailer, TrailerHalf, tc, tr, otc, otr);
        }

        bool Deeper(BoxCollider proxy, Vector3 half, Vector3 c, Quaternion r, Vector3 oc, Quaternion or)
        {
            int n = Physics.OverlapBoxNonAlloc(c, half, hits, r, Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (Own(h.transform) || h.TryGetComponent<GroundMark>(out _)) continue;
                float now = Pen(proxy, c, r, h);
                if (now < 0.002f) continue;                       // only touching
                if (now <= Pen(proxy, oc, or, h) + 0.003f) continue; // already inside it and not getting deeper: let it go
                LastHit = h.name + " L" + h.gameObject.layer + " @" + h.bounds.center;
                return true;
            }
            return false;
        }

        static float Pen(BoxCollider proxy, Vector3 c, Quaternion r, Collider other)
        {
            if (proxy == null) return 1f;
            var ot = other.transform;
            return Physics.ComputePenetration(proxy, c, r, other, ot.position, ot.rotation, out _, out float d) ? d : 0f;
        }

        BoxCollider proxyVan, proxyTrailer;
        BoxCollider MakeProxy(string name, Vector3 half)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.layer = Layers.ViewModel; // hits nothing, nothing hits it
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = half * 2f;
            bc.center = Vector3.zero;
            return bc;
        }

        /// <summary>Points along the trailer for traffic to keep clear of.</summary>
        public Vector3 TrailerPoint(float along) => trailer != null ? trailer.TransformPoint(new Vector3(0, 0, GearArt.TrailerZ + along))
            : visPos;

        public static string LastHit = "";
        bool Own(Transform t) => t.IsChildOf(van) || trailer != null && t.IsChildOf(trailer);

        // ------------------------------------------------------------------ placing the van (every peer)
        void Place(float dt)
        {
            ulong d = w.vanSeat[0];
            NetPlayer dp = d != World.NoOne && mySeat != 0 ? NetPlayer.Get(d) : null;
            if (dp != null && dp.NetPos == Vector3.zero) dp = null; // (nothing heard from the driver yet)
            if (mySeat == 0)
            {
                visPos = pos;
                visYaw = yaw;
                visSpd = spd;
                visSteer = steer;
                visAxle = axle;
            }
            else if (dp != null)
            {
                float y = dp.holdYaw;
                // (the driver sits on the van's tilted floor: work back from the seat to the van's origin)
                var target = dp.NetPos - Quaternion.Euler(0, y, 0) * Seats[0];
                target = dp.NetPos - Stand(ref target, y, out _) * Seats[0];
                Stand(ref target, y, out _);
                if ((target - visPos).sqrMagnitude > 400f)
                {
                    visPos = target;
                    visYaw = y;
                    visAxle = AxleOf(target, y, y);
                }
                var old = visPos;
                visPos = Vector3.Lerp(visPos, target, 1 - Mathf.Exp(-14 * dt));
                visYaw = Mathf.LerpAngle(visYaw, y, 1 - Mathf.Exp(-12 * dt));
                float sp = Vector3.Dot(visPos - old, Quaternion.Euler(0, visYaw, 0) * Vector3.forward) / dt;
                visSpd = Mathf.Lerp(visSpd, sp, 1 - Mathf.Exp(-6 * dt));
                float rate = Mathf.DeltaAngle(lastVisYaw, visYaw) / dt * Mathf.Deg2Rad;
                float st = Mathf.Abs(visSpd) > 0.5f ? Mathf.Atan(rate * Wheelbase / visSpd) * Mathf.Rad2Deg : visSteer;
                visSteer = Mathf.Lerp(visSteer, Mathf.Clamp(st, -35f, 35f), 1 - Mathf.Exp(-8 * dt));
            }
            else
            {
                if ((w.vanPos - visPos).sqrMagnitude > 9f)
                {
                    visPos = w.vanPos;
                    visYaw = w.vanYaw;
                    visAxle = AxleOf(w.vanPos, w.vanYaw, w.vanTrailerYaw);
                }
                visPos = Vector3.Lerp(visPos, w.vanPos, 1 - Mathf.Exp(-8 * dt));
                visYaw = Mathf.LerpAngle(visYaw, w.vanYaw, 1 - Mathf.Exp(-8 * dt));
                visSpd = Mathf.MoveTowards(visSpd, 0, 12f * dt);
            }
            visTYaw = Trail(visPos, visYaw, ref visAxle);
            visRot = Stand(ref visPos, visYaw, out _);
            // body lean: into the corner, nose up when accelerating
            float yawRate = Mathf.DeltaAngle(lastVisYaw, visYaw) / dt;
            tilt = Mathf.Lerp(tilt, Mathf.Clamp(-yawRate * Mathf.Abs(visSpd) * 0.0035f, -3.5f, 3.5f), 1 - Mathf.Exp(-6 * dt));
            lastVisYaw = visYaw;
            wheelSpin += visSpd * dt / VanArt.WheelR * Mathf.Rad2Deg;
            rearSpin += visSpd * dt / VanArt.WheelR * Mathf.Rad2Deg;
        }

        void Apply()
        {
            // (howling on the spot she squats on her back wheels and trembles)
            float tr = squat * rpm;
            van.SetPositionAndRotation(visPos,
                visRot * Quaternion.Euler(-squat * 1.5f + Mathf.Sin(Time.time * 71f) * 0.16f * tr, 0,
                    tilt + Mathf.Sin(Time.time * 93f) * 0.42f * tr));
            for (int i = 0; i < 4; i++)
                if (wheels[i] != null) wheels[i].localRotation = Quaternion.Euler(i < 2 ? wheelSpin : rearSpin, i < 2 ? visSteer : 0f, 0);
            if (trailer != null)
            {
                StandTrailer(visPos, visRot, visTYaw, out var tpos, out var trot);
                trailer.SetPositionAndRotation(tpos, trot);
                if (w.info.hoseReels != null)
                    for (int i = 0; i < w.info.hoseReels.Length; i++)
                        w.info.hoseReels[i] = w.root.InverseTransformPoint(trailer.TransformPoint(GearArt.ReelOut(i)));
                w.info.trailerYaw = visTYaw - w.root.eulerAngles.y;
            }
            w.info.van = w.root.InverseTransformPoint(visPos);
            w.info.vanYaw = visYaw - w.root.eulerAngles.y;
        }

        // ------------------------------------------------------------------ in a seat: body + chase camera
        void SitAndCamera(float dt)
        {
            PlayerController.BoatSeat = visPos + visRot * Seats[mySeat];
            PlayerController.BoatTurn += Mathf.DeltaAngle(seatYaw, visYaw);
            seatYaw = visYaw;
            PlayerController.BoatSpeed = Mathf.Abs(visSpd);
            // mouse orbits the camera; it swings back behind the van once you drive on
            var look = In.Look * Options.Sens * 0.06f;
            camYaw += look.x;
            camPitch = Mathf.Clamp(camPitch + (Options.InvertY ? look.y : -look.y), -8f, 60f);
            if (Mathf.Abs(look.x) > 0.05f) camRecenter = 1.6f;
            camRecenter -= dt;
            if (camRecenter <= 0 && Mathf.Abs(visSpd) > 1.5f)
            {
                camYaw = Mathf.LerpAngle(camYaw, 0, 1 - Mathf.Exp(-2.2f * dt));
                camPitch = Mathf.Lerp(camPitch, 14f, 1 - Mathf.Exp(-1.5f * dt));
            }
            chaseYaw = Mathf.LerpAngle(chaseYaw, visYaw, 1 - Mathf.Exp(-5f * dt));
            // looking along the slope the van is on (half of it, eased)
            pitchK = Mathf.Lerp(pitchK, -Pitch * 0.55f * Mathf.Cos(camYaw * Mathf.Deg2Rad), 1 - Mathf.Exp(-3f * dt));
            // near the car wash the camera ducks under its header
            bayK = Mathf.MoveTowards(bayK, w.InBay(visPos, visYaw) > 0 ? 1 : 0, dt * 1.5f);
            var crot = Quaternion.Euler(Mathf.Lerp(camPitch, Mathf.Min(camPitch, 4f), bayK) + pitchK, chaseYaw + camYaw, 0);
            var focus = visPos + Vector3.up * 1.7f;
            float want = 8f + Mathf.Clamp01(Mathf.Abs(visSpd) / MaxFwd) * 1.8f;
            var dir = crot * Vector3.back;
            int n = Physics.SphereCastNonAlloc(focus, 0.3f, dir, rayHits, want, Layers.World, QueryTriggerInteraction.Ignore);
            float allowed = want;
            for (int i = 0; i < n; i++) if (!Own(rayHits[i].transform) && rayHits[i].distance > 0.01f)
                allowed = Mathf.Min(allowed, rayHits[i].distance - 0.15f);
            allowed = Mathf.Max(allowed, 1.5f);
            camDist = allowed < camDist ? allowed : Mathf.Lerp(camDist, allowed, 1 - Mathf.Exp(-3f * dt));
            var cpos = focus + dir * camDist;
            cpos.y = Mathf.Max(cpos.y, Gy(cpos) + 0.4f);
            var aim = focus + Vector3.up * 0.4f;
            WashRide(dt, ref cpos, ref aim);
            PlayerController.CamOverride = true;
            PlayerController.CamPos = cpos;
            PlayerController.CamRot = Quaternion.LookRotation(aim - cpos);
        }

        float bayK, washCam, washRide;

        /// <summary>While the brushes work: a slow ride along the side of the bay, over the splash wall.</summary>
        void WashRide(float dt, ref Vector3 cam, ref Vector3 aim)
        {
            bool on = w.Washing && w.InBay(visPos, visYaw) == 2;
            washCam = Mathf.MoveTowards(washCam, on ? 1 : 0, dt * 1.3f);
            if (washCam <= 0) return;
            if (on) washRide = w.washClock / World.WashTime;
            float k = Mathf.SmoothStep(0, 1, washCam);
            var side = w.info.wash + Quaternion.Euler(0, w.info.washYaw, 0) * new Vector3(5.6f, 2.7f, Mathf.Lerp(-4.6f, 4.4f, washRide));
            cam = Vector3.Lerp(cam, w.root.TransformPoint(side), k);
            aim = Vector3.Lerp(aim, visPos + Vector3.up * 1.15f, k);
        }

        /// <summary>Called by PlayerTools while seated: prompts, honking, getting out.</summary>
        public void DriveInput(out string prompt, out string prompt2)
        {
            if (mySeat == 0)
            {
                prompt2 = "[W]/[S] drive · [A]/[D] steer · [Shift] boost · [Space] handbrake (with [W]: rev) · [LMB] honk · [N] next song";
                prompt = Mathf.Abs(spd) < 2f ? "[F] Get out" : Mathf.RoundToInt(Mathf.Abs(spd) * 3.6f) + " km/h";
                if (revHeld) prompt = charge > 0.95f ? "Let go of the brake!" : "Revving up...";
                int bay = w.InBay(visPos, visYaw);
                if (w.Washing && bay == 2) prompt = "Scrub, scrub, scrub...";
                else if (bay > 0)
                    prompt2 = Meta.I.vanDirt < 0.05f ? "The Soapy Whale: spotless! Drive on out at the back."
                        : "The Soapy Whale: drive in between the walls and stop for a wash ($" + World.WashPrice + ")";
                if (w.vanCargoCount > 0) prompt2 = "Cargo: " + w.vanCargoCount + " (park at the shop to unload) · " + prompt2;
                if (In.GDown(Key.F) && Mathf.Abs(spd) < 2f) { HopOut(); return; }
            }
            else
            {
                var dn = NetPlayer.Get(w.vanSeat[0]);
                prompt = Mathf.Abs(visSpd) < 4f ? "[F] Get out" : "Riding along";
                prompt2 = (dn != null ? dn.PlayerName + " is driving" : "Nobody is driving") + " · " + SeatNames[mySeat]
                    + " · [LMB] honk · [N] next song";
                if (In.GDown(Key.F) && Mathf.Abs(visSpd) < 4f) { HopOut(); return; }
            }
            if (In.LMBDown && honkCd <= 0) { honkCd = 0.5f; NetGame.I.Cmd(new W().B(TF.Cmd.VanHonk).ToArray()); }
        }

        Vector3 ExitPoint(int seat)
        {
            var rot = Quaternion.Euler(0, visYaw, 0);
            float sz = Seats[Mathf.Clamp(seat, 0, 3)].z, sx = Mathf.Sign(Seats[Mathf.Clamp(seat, 0, 3)].x);
            Vector3[] tries = { new Vector3(sx * 1.75f, 0, sz), new Vector3(-sx * 1.75f, 0, sz), new Vector3(sx * 1.75f, 0, -1.2f),
                new Vector3(-sx * 1.75f, 0, -1.2f),
                                new Vector3(0, 0, 3.6f), new Vector3(sx * 1.9f, 0, 2.4f), new Vector3(0, 0, -8.6f) };
            foreach (var t in tries)
            {
                // (the ground beside the van may lie higher or lower than the van's own)
                var p = visPos + rot * t;
                p.y = Gy(p);
                if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.5f, 0.32f, Layers.World,
                    QueryTriggerInteraction.Ignore))
                    continue;
                if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var g, 1.5f, Layers.World, QueryTriggerInteraction.Ignore))
                    continue;
                return g.point + Vector3.up * 0.05f;
            }
            return visPos + rot * tries[0] + Vector3.up * 0.1f;
        }

        void HopOut()
        {
            if (mySeat < 0) return;
            int s = mySeat;
            var ax = visAxle;
            float ty = Trail(visPos, visYaw, ref ax);
            NetGame.I.Cmd(new W().B(TF.Cmd.VanLeave).V(visPos).F(visYaw).F(ty).ToArray());
            unboardT = Time.time;
            var exit = ExitPoint(s);
            Unseat(false);
            spd = 0;
            if (PlayerController.I != null) PlayerController.I.Teleport(exit, visYaw + (Seats[s].x < 0 ? -90f : 90f), 0);
            Sfx.Play(SfxId.Door, 0.7f);
        }

        /// <summary>The [F] line under the van's [E] prompt.</summary>
        public string EnterPrompt()
        {
            if (Time.time - unboardT < 1.2f) return "";
            if (w.HeldBy(NetBoot.LocalId) != null) return "";
            if (w.vanSeat[0] == World.NoOne) return "[F] Drive the van";
            for (int i = 1; i < World.VanSeats; i++) if (w.vanSeat[i] == World.NoOne)
            {
                var dn = NetPlayer.Get(w.vanSeat[0]);
                return "[F] Ride along" + (dn != null ? " with " + dn.PlayerName : "");
            }
            return "The van is full";
        }

        public void RequestSeat()
        {
            if (Time.time - unboardT < 1.2f) return;
            if (w.HeldBy(NetBoot.LocalId) != null)
            {
                HUD.Toast("Put down what you're holding first [G], or stash it in the van [E].", ToastKind.Info);
                return;
            }
            NetGame.I.Cmd(new W().B(TF.Cmd.VanSeat).B(255).ToArray());
        }

        // ------------------------------------------------------------------ getting run over, engine noise
        void BumpLocalPlayer()
        {
            var pc = PlayerController.I;
            if (pc == null || mySeat >= 0 || Time.time - unboardT < 1.2f) return;
            var rot = Quaternion.Euler(0, visYaw, 0);
            var rel = Quaternion.Inverse(rot) * (pc.transform.position - visPos);
            if (Mathf.Abs(rel.x) > 1.4f || rel.z < -2.8f || rel.z > 3.1f || rel.y > 2.3f || rel.y < -1f) return;
            float sp = Mathf.Abs(visSpd);
            var side = rot * new Vector3(rel.x >= 0 ? 1f : -1f, 0, 0);
            if (sp > 3f && bumpCd <= 0)
            {
                bumpCd = 1.2f;
                var fwd = rot * Vector3.forward * Mathf.Sign(visSpd);
                pc.Knock(fwd * sp * 0.55f + side * 3.5f + Vector3.up * (3f + sp * 0.2f));
                CamShake.Add(0.5f);
                Sfx.Play(SfxId.Bonk, 0.9f, 0.8f);
                Fx.Stars(pc.transform.position + Vector3.up * 1.6f, 8);
                HUD.Toast("BONK! Watch out for the van!", ToastKind.Warn);
            }
            else if (sp > 0.3f && bumpCd <= 0) { bumpCd = 0.15f; pc.Knock(side * 2.2f); }
        }

        /// <summary>Everyone's screen: the engine's speed. Gas and brake together let it howl up into the limiter, with smoke from the
        /// pipe and, after a second, from the back tyres; when it is let go she backfires.</summary>
        void Rev(float dt)
        {
            ulong d = w.vanSeat[0];
            var dn = d != World.NoOne ? NetPlayer.Get(d) : null;
            bool on = dn != null && dn.revving;
            float roll = Mathf.Clamp01(Mathf.Abs(visSpd) / MaxFwd) * 0.5f;
            squat = Mathf.MoveTowards(squat, on ? 1f : 0f, dt * (on ? 2.5f : 5f));
            revSmokeT -= dt;
            if (on)
            {
                revT += dt;
                if (limitT > 0) { limitT -= dt; rpm = Mathf.MoveTowards(rpm, 0.8f, dt * 3.4f); }
                else
                {
                    rpm += (1.15f - rpm) * (1f - Mathf.Exp(-3.2f * dt));
                    if (rpm >= 1f)
                    {
                        rpm = 1f;
                        limitT = 0.06f;
                        if (revT > 1.5f && Random.value < 0.09f) Backfire(0.5f);
                    }
                }
                bool burn = revT > 0.9f;
                if (burn) rearSpin += 2300f * dt;
                if (revSmokeT <= 0)
                {
                    revSmokeT = 0.07f;
                    Fx.Smoke(van.TransformPoint(VanArt.Pipe), 1);
                    if (burn) Fx.Smoke(van.TransformPoint(new Vector3(Random.value < 0.5f ? -0.9f : 0.9f, 0.1f, VanArt.WheelZR - 0.2f)), 1);
                }
                if (mySeat >= 0 && Random.value < dt * 8f) CamShake.Add(0.05f * rpm);
            }
            else
            {
                if (revT > 0.6f) Backfire(1f);
                revT = 0;
                limitT = 0;
                rpm = Mathf.MoveTowards(rpm, roll, dt * 1.5f);
            }
        }

        void Backfire(float k)
        {
            var p = van.TransformPoint(VanArt.Pipe);
            var dir = van.TransformDirection(new Vector3(-1f, 0.1f, -0.5f));
            Fx.Dust(p, dir, new Color(1f, 0.62f, 0.18f), Mathf.RoundToInt(5 + 5 * k));
            Fx.Smoke(p, 2);
            Sfx.At(SfxId.Pop, p, 0.9f * k, 0.5f);
            Sfx.At(SfxId.Thud, p, 0.7f * k, 1.5f);
        }

        /// <summary>How high the engine turns right now, 0..1 (tests).</summary>
        public float Rpm => rpm;

        void Engine()
        {
            var cam = PlayerController.Cam;
            float sp = Mathf.Abs(Speed);
            bool running = w.vanSeat[0] != World.NoOne;
            float vol = 0, howl = 0;
            if (running)
            {
                float dist = cam != null ? Vector3.Distance(cam.transform.position, visPos) : 99f;
                float near = mySeat >= 0 ? 1f : Mathf.Clamp01(1f - (dist - 6f) / 30f);
                vol = (0.12f + 0.3f * Mathf.Clamp01(sp / MaxFwd)) * near;
                howl = Mathf.Clamp01(rpm * 1.4f - sp / MaxFwd) * near * 0.62f * Mathf.Clamp01(squat + revT * 2f);
            }
            Sfx.Loop(5, vol > 0.01f, vol, 0.45f + Mathf.Max(sp / 13f, rpm * squat * 0.9f));
            Sfx.Loop(8, howl > 0.01f, howl, 0.55f + rpm * 1.55f);
        }

        // ------------------------------------------------------------------ test hooks
        public void TestPlace(Vector3 p, float y)
        {
            visRot = Stand(ref p, y, out _);
            pos = visPos = p;
            yaw = visYaw = lastVisYaw = y;
            axle = visAxle = AxleOf(p, y, y);
            spd = 0;
        }

        public float TestSpeed => spd;
        public float TestYaw => yaw;
        public Vector3 TestPos => pos;
        public void TestHopOut() => HopOut();
    }
}
