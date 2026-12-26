using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>The zoo's golf carts on this screen: driving one (the driver's peer simulates it and streams the pose), riding along, the
    /// chase camera, and what a cart does by itself: ears that flap in the wind, a tail that wags, a horn that is no horn. What lies on
    /// the decks hangs on the cart's body, so it leans along (<see cref="World.CartRt"/> has the state).</summary>
    [DefaultExecutionOrder(-19)]
    public class CartDrive : MonoBehaviour
    {
        public static CartDrive I;
        public static bool Seated => I != null && I.mine >= 0;
        public static bool Driving => I != null && I.mine >= 0 && I.mine % 2 == 0;

        class Cart
        {
            public World.CartRt rt;
            public CartArt.Rig rig;
            public BoxCollider proxy;
            public Vector3 pos;
            public float yaw, spd, steer, lastYaw, roll, lean, pitch, lastSpd, wag, wagV, ears, honk;
        }

        const float MaxFwd = 6.4f, Boost = 9f, MaxRev = 3f, MaxSteer = 33f;
        static readonly Vector3 Half = new Vector3(0.6f, 0.8f, 1.46f), Center = new Vector3(0, 1.02f, -0.07f);
        static int Mask => Layers.M(Layers.Default, Layers.Glass, Layers.Interact, Layers.PlayerBlock);

        World w;
        readonly List<Cart> carts = new List<Cart>();
        int mine = -1;
        float outT = -9f, sendT, crashCd, bumpCd, honkCd, shoveCd, indoorCd, dustT;
        float seatYaw, camYaw, camPitch, camRecenter, camDist, chaseYaw;
        readonly Collider[] hits = new Collider[24];
        readonly RaycastHit[] rayHits = new RaycastHit[16];

        public void Init(World world)
        {
            w = world;
            for (int i = 0; i < w.carts.Count; i++)
            {
                var rt = w.carts[i];
                var c = new Cart { rt = rt, rig = CartArt.Build(transform, i % CartArt.Keeper, "Cart" + i), pos = rt.pos, yaw = rt.yaw,
                    lastYaw = rt.yaw };
                Solid(c.rig.tf.gameObject, i);
                var go = new GameObject("CartProxy") { layer = Layers.ViewModel }; // hits nothing, nothing hits it
                go.transform.SetParent(transform, false);
                c.proxy = go.AddComponent<BoxCollider>();
                c.proxy.isTrigger = true;
                c.proxy.size = Half * 2f;
                carts.Add(c);
                Sight.Add(c.rig.tf.gameObject, 1f, 2f);
                Show(c);
            }
            I = this;
        }

        /// <summary>What people bump into and aim at: the car up to the lower deck, seat backs, the upper deck, the posts of the
        /// roof.</summary>
        static void Solid(GameObject go, int id)
        {
            var it = go.AddComponent<Interact>();
            it.kind = IK.Cart;
            it.id = id;
            void Box(Vector3 c, Vector3 s)
            {
                var b = go.AddComponent<BoxCollider>();
                b.center = c;
                b.size = s;
            }
            Box(new Vector3(0, 0.33f, -0.07f), new Vector3(1.2f, 0.46f, 2.9f));
            Box(new Vector3(0, 0.6f, 0.98f), new Vector3(1.1f, 0.42f, 0.7f));
            Box(new Vector3(0, 0.85f, -0.42f), new Vector3(1.14f, 0.74f, 0.1f));
            Box(new Vector3(0, CartArt.High - 0.025f, (CartArt.DeckBack + CartArt.DeckFront) * 0.5f),
                new Vector3(CartArt.DeckHalf * 2f, 0.05f, CartArt.DeckFront - CartArt.DeckBack));
            go.layer = Layers.Interact;
            var rb = go.AddComponent<Rigidbody>(); // moving colliders
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (mine >= 0)
            {
                PlayerController.InBoat = false;
                PlayerController.CamOverride = false;
                Rides.ShowSelf(false);
            }
            Sfx.Loop(9, false, 0, 1);
        }

        // ------------------------------------------------------------------ asked by others
        /// <summary>What the things on a cart hang on.</summary>
        public Transform Deck(int cart) => carts[cart].rig.body;

        public int CartOf(Transform t)
        {
            for (int i = 0; i < carts.Count; i++) if (t.IsChildOf(carts[i].rig.tf)) return i;
            return -1;
        }

        public Vector3 SeatWorld(int seat) =>
            carts[seat / 2].rig.body.TransformPoint(CartArt.Seats[seat % 2]);
        public float Yaw(int cart) => carts[cart].yaw;
        public Vector3 Pos(int cart) => carts[cart].pos;
        public float Speed(int cart) => carts[cart].spd;
        public int Count => carts.Count;

        /// <summary>Is a cart in the way of somebody on foot at `p`? `away` = where to step (a moving one is felt from further
        /// off).</summary>
        public bool InWay(Vector3 p, out Vector3 away)
        {
            away = Vector3.zero;
            foreach (var c in carts)
            {
                var l = Quaternion.Inverse(Quaternion.Euler(0, c.yaw, 0)) * (p - c.pos);
                float ahead = Mathf.Max(0, c.spd) * 0.7f, behind = Mathf.Max(0, -c.spd) * 0.7f;
                if (Mathf.Abs(l.x) > 1.25f || l.z > 1.9f + ahead || l.z < -2.0f - behind || Mathf.Abs(l.y) > 1.5f) continue;
                away = Quaternion.Euler(0, c.yaw, 0) * new Vector3(l.x >= 0 ? 1f : -1f, 0, 0);
                return true;
            }
            return false;
        }

        /// <summary>Things in the way for carts nobody drives (the keepers').</summary>
        public bool Near(Vector3 p, float dist, Transform but = null)
        {
            foreach (var c in carts) if (c.rig.tf != but && (c.pos - p).sqrMagnitude < dist * dist) return true;
            return false;
        }

        // ================================================================== every frame
        void Update()
        {
            if (w == null || w.root == null) return;
            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
            int seat = w.CartSeatOf(NetBoot.LocalId);
            if (Time.time - outT < 1.2f) seat = -1; // just hopped out: the server hasn't caught up yet
            if (seat != mine)
            {
                if (seat >= 0) Board(seat); else GetOut(true);
            }
            crashCd -= dt;
            bumpCd -= dt;
            honkCd -= dt;
            shoveCd -= dt;
            indoorCd -= dt;
            for (int i = 0; i < carts.Count; i++)
            {
                var c = carts[i];
                if (Driving && mine / 2 == i) Drive(c, i, dt);
                else Follow(c, dt);
                Wobble(c, dt);
                Show(c);
                if (mine < 0) Bump(c);
            }
            if (mine >= 0) SitAndCamera(carts[mine / 2], dt);
            Hum();
        }

        void Board(int seat)
        {
            mine = seat;
            var c = carts[seat / 2];
            c.steer = 0;
            sendT = 0;
            seatYaw = chaseYaw = c.yaw;
            camYaw = 0;
            camPitch = 16f;
            camDist = 5f;
            PlayerController.InBoat = true;
            Rides.ShowSelf(true);
            c.wagV += 260f;
            Sfx.Play(SfxId.Squish, 0.5f, 1.2f);
            HUD.Toast(seat % 2 == 0
                ? "All aboard the " + CartArt.Names[seat / 2 % CartArt.Keeper]
                    + "! [W]/[S] drive · [A]/[D] steer · [Shift] faster · [LMB] horn · [F] get out"
                : "Riding along! [LMB] horn · [F] get out", ToastKind.Info);
        }

        void GetOut(bool placeOutside)
        {
            int was = mine;
            mine = -1;
            PlayerController.InBoat = false;
            PlayerController.CamOverride = false;
            Rides.ShowSelf(false);
            if (placeOutside && was >= 0 && PlayerController.I != null) PlayerController.I.Teleport(ExitPoint(was), carts[was / 2].yaw, 0);
        }

        // ------------------------------------------------------------------ driving (the driver's peer)
        void Drive(Cart c, int id, float dt)
        {
            var mv = In.Blocked ? Vector2.zero : In.Move;
            bool brake = In.G(Key.Space), boost = In.G(Key.LeftShift);
            float thr = mv.y;
            if (brake) c.spd = Mathf.MoveTowards(c.spd, 0, 11f * dt);
            else if (thr > 0.05f) c.spd = Mathf.MoveTowards(c.spd, thr * (boost ? Boost : MaxFwd), (c.spd < -0.1f ? 9f : 3.6f) * dt);
            else if (thr < -0.05f) c.spd = Mathf.MoveTowards(c.spd, thr * MaxRev, (c.spd > 0.1f ? 9f : 2.8f) * dt);
            else c.spd = Mathf.MoveTowards(c.spd, 0, 2.6f * dt);
            float max = Mathf.Lerp(MaxSteer, 17f, Mathf.Clamp01(Mathf.Abs(c.spd) / Boost));
            c.steer = Mathf.MoveTowards(c.steer, mv.x * max, (Mathf.Abs(mv.x) > 0.05f ? 95f : 150f) * dt);
            float ny = c.yaw + c.spd / CartArt.Wheelbase * Mathf.Tan(c.steer * Mathf.Deg2Rad) * Mathf.Rad2Deg * dt;
            var np = Ground(c.pos + Quaternion.Euler(0, ny, 0) * Vector3.forward * (c.spd * dt), out bool edge);
            if (edge) c.spd *= 0.6f;
            if (Blocked(c, np, ny)) Crash(c, np, ny);
            else { c.pos = np; c.yaw = ny; }
            People(c);
            if (NetPlayer.Local != null) NetPlayer.Local.holdYaw = c.yaw;
            sendT -= dt;
            if (sendT > 0) return;
            sendT = 0.25f;
            NetGame.I.Cmd(new W().B(Cmd.CartPose).V(c.pos).F(c.yaw).ToArray());
        }

        /// <summary>A spot inside the zoo's fence, at the height of the ground there.</summary>
        Vector3 Ground(Vector3 p, out bool edge)
        {
            var l = w.root.InverseTransformPoint(p);
            var a = w.info.cartArea;
            edge = l.x < a.xMin || l.x > a.xMax || l.z < a.yMin || l.z > a.yMax;
            l.x = Mathf.Clamp(l.x, a.xMin, a.xMax);
            l.z = Mathf.Clamp(l.z, a.yMin, a.yMax);
            l.y = Locations.CartFloor(l.z);
            return w.root.TransformPoint(l);
        }

        void Crash(Cart c, Vector3 np, float ny)
        {
            float hard = Mathf.Abs(c.spd);
            if (hard > 1.6f && crashCd <= 0)
            {
                crashCd = 0.45f;
                float k = Mathf.Clamp01(hard / Boost);
                var nose = c.rig.tf.TransformPoint(new Vector3(0, 0.6f, c.spd > 0 ? 1.5f : -1.6f));
                Sfx.At(SfxId.Thud, nose, 0.45f + k * 0.5f, 1.1f);
                if (k > 0.5f) Sfx.At(SfxId.Bonk, nose, 0.5f, 1.2f);
                CamShake.Add(0.1f + k * 0.35f);
                Fx.Dust(nose, Vector3.up, new Color(0.8f, 0.78f, 0.72f), 5);
                c.wagV += 500f * k;
                c.ears += 26f * k;
            }
            var nx = new Vector3(np.x, np.y, c.pos.z);
            var nz = new Vector3(c.pos.x, np.y, np.z);
            if (!Blocked(c, nx, ny))
            {
                c.pos = nx;
                c.yaw = ny;
                c.spd *= 0.8f;
            }
            else if (!Blocked(c, nz, ny))
            {
                c.pos = nz;
                c.yaw = ny;
                c.spd *= 0.8f;
            }
            else c.spd *= -0.22f;
        }

        /// <summary>Only what pushes the cart deeper into something stops it: driving away is always possible.</summary>
        bool Blocked(Cart c, Vector3 p, float y)
        {
            Quaternion r = Quaternion.Euler(0, y, 0), or = Quaternion.Euler(0, c.yaw, 0);
            Vector3 at = p + r * Center, was = c.pos + or * Center;
            int n = Physics.OverlapBoxNonAlloc(at, Half, hits, r, Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (h.transform.IsChildOf(c.rig.tf) || h.TryGetComponent<GroundMark>(out _)) continue;
                float now = Pen(c.proxy, at, r, h);
                if (now < 0.002f || now <= Pen(c.proxy, was, or, h) + 0.003f) continue;
                LastHit = h.name + " @" + h.bounds.center;
                return true;
            }
            // not indoors
            foreach (var z in new[] { 1.5f, -1.6f })
            {
                Vector3 q = w.root.InverseTransformPoint(p + r * new Vector3(0, 0, z)),
                    o = w.root.InverseTransformPoint(c.pos + or * new Vector3(0, 0, z));
                if (!Locations.CartsOut(q) || Locations.CartsOut(o)) continue;
                if (indoorCd <= 0 && mine >= 0)
                {
                    indoorCd = 8f;
                    HUD.Toast("Carts stay outside. The floor was just mopped.", ToastKind.Info);
                }
                LastHit = "a house";
                return true;
            }
            return false;
        }

        public static string LastHit = "";

        static float Pen(BoxCollider proxy, Vector3 c, Quaternion r, Collider other)
        {
            var t = other.transform;
            return Physics.ComputePenetration(proxy, c, r, other, t.position, t.rotation, out _, out float d) ? d : 0f;
        }

        /// <summary>Visitors step aside by themselves; whoever doesn't make it gets a gentle nudge and says what they think.</summary>
        void People(Cart c)
        {
            if (Mathf.Abs(c.spd) < 0.8f) return;
            var inv = Quaternion.Inverse(Quaternion.Euler(0, c.yaw, 0));
            foreach (var n in w.npcs.Values)
            {
                if (n == null) continue;
                var l = inv * (n.transform.position - c.pos);
                if (Mathf.Abs(l.x) > 0.85f || l.z > 1.85f || l.z < -1.9f || (l.z > 0) != (c.spd > 0)) continue;
                c.spd = Mathf.MoveTowards(c.spd, Mathf.Sign(c.spd) * 0.7f, 26f * Time.deltaTime);
                if (shoveCd > 0 || Mathf.Abs(c.spd) < 1.6f) continue;
                shoveCd = 1.4f;
                int id = n.id;
                NetGame.I.Cmd(new W().B(Cmd.NpcGag).I(id).B((byte)NpcHit.Shove).ToArray());
                CamShake.Add(0.1f);
            }
        }

        // ------------------------------------------------------------------ the others' carts
        void Follow(Cart c, float dt)
        {
            ulong d = c.rt.seat[0];
            var np = d != World.NoOne && d != NetBoot.LocalId ? NetPlayer.Get(d) : null;
            if (np != null && np.NetPos == Vector3.zero) np = null; // (nothing heard from the driver yet)
            var target = c.rt.pos;
            float yaw = c.rt.yaw;
            if (np != null)
            {
                yaw = np.holdYaw;
                target = Ground(np.NetPos - Quaternion.Euler(0, yaw, 0) * CartArt.Seats[0], out _);
            }
            if ((target - c.pos).sqrMagnitude > 60f) { c.pos = target; c.yaw = yaw; }
            var old = c.pos;
            c.pos = Vector3.Lerp(c.pos, target, 1 - Mathf.Exp(-(np != null ? 14f : 9f) * dt));
            c.yaw = Mathf.LerpAngle(c.yaw, yaw, 1 - Mathf.Exp(-12f * dt));
            float sp = Vector3.Dot(c.pos - old, Quaternion.Euler(0, c.yaw, 0) * Vector3.forward) / dt;
            c.spd = np != null ? Mathf.Lerp(c.spd, sp, 1 - Mathf.Exp(-6f * dt)) : Mathf.MoveTowards(c.spd, 0, 8f * dt);
            float rate = Mathf.DeltaAngle(c.lastYaw, c.yaw) / dt * Mathf.Deg2Rad;
            float st = Mathf.Abs(c.spd) > 0.5f ? Mathf.Atan(rate * CartArt.Wheelbase / c.spd) * Mathf.Rad2Deg : c.steer;
            c.steer = Mathf.Lerp(c.steer, Mathf.Clamp(st, -MaxSteer, MaxSteer), 1 - Mathf.Exp(-8f * dt));
        }

        /// <summary>Body roll, ears and tail: springs that the driving pulls at.</summary>
        void Wobble(Cart c, float dt)
        {
            float rate = Mathf.DeltaAngle(c.lastYaw, c.yaw) / dt;
            c.lastYaw = c.yaw;
            c.lean = Mathf.Lerp(c.lean, Mathf.Clamp(rate * Mathf.Abs(c.spd) * 0.008f, -5f, 5f), 1 - Mathf.Exp(-7f * dt));
            float push = Mathf.Clamp((c.spd - c.lastSpd) / dt, -14f, 14f);
            c.lastSpd = c.spd;
            c.pitch = Mathf.Lerp(c.pitch, -push * 0.32f, 1 - Mathf.Exp(-8f * dt));
            c.roll += c.spd * dt / CartArt.WheelR * Mathf.Rad2Deg;
            // the tail: a soft spring, driven by turning and by its own good mood while somebody is on board
            float mood = c.rt.seat[0] != World.NoOne ? Mathf.Sin(Time.time * 7f) * 16f : 0f;
            c.wagV += (-(c.wag - mood) * 90f - c.wagV * 5f - rate * 6f) * dt;
            c.wag = Mathf.Clamp(c.wag + c.wagV * dt, -60f, 60f);
            c.honk = Mathf.MoveTowards(c.honk, 0, dt * 2.2f);
            float blow = Mathf.Clamp(c.spd, -2f, Boost) * 2.2f + Mathf.Sin(Time.time * 19f) * Mathf.Clamp01(Mathf.Abs(c.spd) / 4f) * 3f
                + c.honk * Mathf.Sin(Time.time * 34f) * 14f;
            c.ears = Mathf.Lerp(c.ears, blow, 1 - Mathf.Exp(-9f * dt));
        }

        void Show(Cart c)
        {
            float shake = Mathf.Clamp01(Mathf.Abs(c.spd) / 3f);
            c.rig.tf.SetPositionAndRotation(c.pos, Quaternion.Euler(0, c.yaw, 0));
            c.rig.body.localRotation = Quaternion.Euler(c.pitch, 0, c.lean + Mathf.Sin(Time.time * 23f) * 0.22f * shake);
            c.rig.body.localPosition = new Vector3(0, Mathf.Sin(Time.time * 31f) * 0.004f * shake + c.honk * 0.03f, 0);
            CartArt.Pose(c.rig, c.roll, c.steer, c.wag, c.ears);
        }

        /// <summary>Somebody pressed the horn: every cart speaks its animal's language.</summary>
        public void Honked(int cart)
        {
            if (cart >= carts.Count) return;
            var c = carts[cart];
            c.honk = 1f;
            c.wagV += 420f;
            var at = c.pos + Vector3.up * 1.2f;
            switch (cart % CartArt.Keeper)
            {
                case 0: // a zebra barks more than it neighs
                    Sfx.At(SfxId.Chatter, at, 0.8f, 0.75f);
                    Sfx.At(SfxId.Horn, at, 0.5f, 1.9f);
                    break;
                case 1: Sfx.At(SfxId.Horn, at, 0.75f, 0.72f); break; // very long neck, very low note
                case 2: Sfx.At(SfxId.Roar, at, 0.8f, 1.15f); break;
                default:
                    Sfx.At(SfxId.Squeak, at, 0.8f, 0.9f);
                    Sfx.At(SfxId.Horn, at, 0.5f, 1.5f);
                    break;
            }
        }

        // ------------------------------------------------------------------ in a seat: body and chase camera
        void SitAndCamera(Cart c, float dt)
        {
            PlayerController.BoatSeat = SeatWorld(mine);
            PlayerController.BoatTurn += Mathf.DeltaAngle(seatYaw, c.yaw);
            seatYaw = c.yaw;
            PlayerController.BoatSpeed = Mathf.Abs(c.spd);
            var look = In.Look * Options.Sens * 0.06f;
            camYaw += look.x;
            camPitch = Mathf.Clamp(camPitch + (Options.InvertY ? look.y : -look.y), -6f, 62f);
            if (Mathf.Abs(look.x) > 0.05f) camRecenter = 1.6f;
            camRecenter -= dt;
            if (camRecenter <= 0 && Mathf.Abs(c.spd) > 1f)
            {
                camYaw = Mathf.LerpAngle(camYaw, 0, 1 - Mathf.Exp(-2.2f * dt));
                camPitch = Mathf.Lerp(camPitch, 16f, 1 - Mathf.Exp(-1.5f * dt));
            }
            chaseYaw = Mathf.LerpAngle(chaseYaw, c.yaw, 1 - Mathf.Exp(-4.5f * dt));
            var rot = Quaternion.Euler(camPitch, chaseYaw + camYaw, 0);
            var focus = c.pos + Vector3.up * 1.75f;
            float want = 4.7f + Mathf.Clamp01(Mathf.Abs(c.spd) / Boost) * 1.1f, allowed = want;
            var dir = rot * Vector3.back;
            int n = Physics.SphereCastNonAlloc(focus, 0.25f, dir, rayHits, want, Layers.World, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (rayHits[i].distance > 0.01f) allowed = Mathf.Min(allowed, rayHits[i].distance - 0.12f);
            allowed = Mathf.Max(allowed, 1.4f);
            camDist = allowed < camDist ? allowed : Mathf.Lerp(camDist, allowed, 1 - Mathf.Exp(-3f * dt));
            var p = focus + dir * camDist;
            p.y = Mathf.Max(p.y, c.pos.y + 0.35f);
            PlayerController.CamOverride = true;
            PlayerController.CamPos = p;
            PlayerController.CamRot = Quaternion.LookRotation(focus + Vector3.up * 0.2f - p);
            Leaves(c, dt);
        }

        /// <summary>Off the cobbles: grass flies.</summary>
        void Leaves(Cart c, float dt)
        {
            dustT -= dt;
            if (dustT > 0 || Mathf.Abs(c.spd) < 3f) return;
            dustT = 0.09f;
            var l = w.root.InverseTransformPoint(c.pos);
            if (Locations.OnZooPaving(l.x, l.z)) return;
            Fx.Dust(c.rig.tf.TransformPoint(new Vector3(Random.value < 0.5f ? -0.5f : 0.5f, 0.05f, -1.1f)), Vector3.up,
                new Color(0.42f, 0.66f, 0.28f), 2);
        }

        /// <summary>Called by PlayerTools while seated.</summary>
        public void DriveInput(out string prompt, out string prompt2)
        {
            int i = mine / 2;
            var c = carts[i];
            int load = w.CartLoad(i);
            string cargo = load > 0 ? load + (load == 1 ? " thing" : " things") + " on board · " : "";
            bool slow = Mathf.Abs(c.spd) < 2.5f;
            if (mine % 2 == 0)
            {
                prompt = slow ? "[F] Get out" : Mathf.RoundToInt(Mathf.Abs(c.spd) * 3.6f) + " km/h";
                prompt2 = cargo + "[W]/[S] drive · [A]/[D] steer · [Shift] faster · [Space] brake · [LMB] horn";
            }
            else
            {
                var dn = NetPlayer.Get(c.rt.seat[0]);
                prompt = slow ? "[F] Get out" : "Riding along";
                prompt2 = cargo + (dn != null ? dn.PlayerName + " is driving" : "Nobody is driving") + " · [LMB] horn";
            }
            if (In.GDown(Key.F) && slow) { HopOut(); return; }
            if (!In.LMBDown || honkCd > 0) return;
            honkCd = 0.65f;
            NetGame.I.Cmd(new W().B(Cmd.CartHonk).ToArray());
        }

        Vector3 ExitPoint(int seat)
        {
            var c = carts[seat / 2];
            var rot = Quaternion.Euler(0, c.yaw, 0);
            float s = seat % 2 == 0 ? -1f : 1f;
            Vector3[] tries = { new Vector3(s * 1.15f, 0, 0.1f), new Vector3(-s * 1.15f, 0, 0.1f), new Vector3(s * 1.15f, 0, -1.2f),
                new Vector3(-s * 1.15f, 0, -1.2f), new Vector3(0, 0, 2.1f), new Vector3(0, 0, -2.3f) };
            foreach (var t in tries)
            {
                var p = c.pos + rot * t;
                if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.5f, 0.32f, Layers.World | 1 << Layers.PlayerBlock,
                    QueryTriggerInteraction.Ignore))
                    continue;
                if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var g, 1.5f, Layers.World, QueryTriggerInteraction.Ignore))
                    return g.point + Vector3.up * 0.05f;
            }
            return c.pos + rot * tries[0] + Vector3.up * 0.1f;
        }

        void HopOut()
        {
            if (mine < 0) return;
            int s = mine;
            var c = carts[s / 2];
            NetGame.I.Cmd(new W().B(Cmd.CartLeave).V(c.pos).F(c.yaw).ToArray());
            outT = Time.time;
            c.spd = 0;
            c.rt.pos = c.pos;
            c.rt.yaw = c.yaw;
            var exit = ExitPoint(s);
            GetOut(false);
            if (PlayerController.I != null) PlayerController.I.Teleport(exit, c.yaw + (s % 2 == 0 ? 90f : -90f), 0);
            Sfx.Play(SfxId.Squish, 0.5f, 1.5f);
        }

        // ------------------------------------------------------------------ from outside
        /// <summary>The words for empty hands in front of cart `i`.</summary>
        public string EnterPrompt(int i)
        {
            if (i >= carts.Count) return "";
            var c = carts[i].rt;
            string name = "the " + CartArt.Names[i % CartArt.Keeper] + " cart";
            if (c.seat[0] == World.NoOne) return "Drive " + name;
            var dn = NetPlayer.Get(c.seat[0]);
            return c.seat[1] == World.NoOne ? "Ride along" + (dn != null ? " with " + dn.PlayerName : "") : "No seat left on " + name;
        }

        public void RequestSeat(int i)
        {
            if (Time.time - outT < 0.8f) return;
            NetGame.I.Cmd(new W().B(Cmd.CartSeat).B((byte)i).B(255).ToArray());
        }

        void Bump(Cart c)
        {
            var pc = PlayerController.I;
            float sp = Mathf.Abs(c.spd);
            if (pc == null || Time.time - outT < 1.2f || sp < 0.3f || bumpCd > 0) return;
            var rot = Quaternion.Euler(0, c.yaw, 0);
            var l = Quaternion.Inverse(rot) * (pc.transform.position - c.pos);
            if (Mathf.Abs(l.x) > 0.98f || l.z < -1.95f || l.z > 1.95f || l.y > 1.8f || l.y < -1f) return;
            var side = rot * new Vector3(l.x >= 0 ? 1f : -1f, 0, 0);
            if (sp < 2.4f)
            {
                bumpCd = 0.15f;
                pc.Knock(side * 2f);
                return;
            }
            bumpCd = 1.2f;
            pc.Knock(rot * Vector3.forward * (c.spd * 0.5f) + side * 2.6f + Vector3.up * (2f + sp * 0.2f));
            CamShake.Add(0.35f);
            Sfx.Play(SfxId.Bonk, 0.8f, 1.1f);
            Fx.Stars(pc.transform.position + Vector3.up * 1.6f, 6);
            HUD.Toast("Run over by a " + CartArt.Names[carts.IndexOf(c) % CartArt.Keeper].ToLowerInvariant() + ". On wheels.",
                ToastKind.Warn);
        }

        /// <summary>The electric whirr of the nearest cart that somebody drives.</summary>
        void Hum()
        {
            var cam = PlayerController.Cam;
            float vol = 0, pitch = 1f;
            for (int i = 0; i < carts.Count; i++)
            {
                var c = carts[i];
                if (c.rt.seat[0] == World.NoOne) continue;
                float dist = cam != null ? Vector3.Distance(cam.transform.position, c.pos)
                    : 99f, k = Mathf.Clamp01(Mathf.Abs(c.spd) / Boost);
                float v = (0.02f + 0.2f * k) * (mine / 2 == i && mine >= 0 ? 1f : Mathf.Clamp01(1f - (dist - 4f) / 20f));
                if (v < vol) continue;
                vol = v;
                pitch = 0.55f + 0.95f * k;
            }
            Sfx.Loop(9, vol > 0.01f, vol, pitch);
        }

        // ------------------------------------------------------------------ test hooks
        public void TestPlace(int i, Vector3 p, float yaw)
        {
            var c = carts[i];
            c.pos = Ground(p, out _);
            c.yaw = c.lastYaw = yaw;
            c.spd = 0;
            c.rt.pos = c.pos;
            c.rt.yaw = yaw;
        }

        public void TestHopOut() => HopOut();
        public int Seat => mine;
    }
}
