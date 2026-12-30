using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Everything the local player does with tools and hands. Cleaning is applied locally at once
    /// (feels instant) and streamed to the server, which relays it to everyone else.
    /// Contact tools (sponge, brush, gravel vac) and the net exist in the world while in use:
    /// they touch the surface the player aims at, and the mouse moves them ("hand mode"), so the player does
    /// the scrubbing / chasing themselves.</summary>
    public partial class PlayerTools : MonoBehaviour
    {
        public static PlayerTools I;
        public ToolId tool = ToolId.Hands;
        public bool Busy;
        NetPlayer np;
        public ViewModel vm;

        // aim state (read by HUD)
        public string prompt = "", prompt2 = "", targetName = "";
        public float targetClean = -1;
        public TankRt aimTank;
        public PropRt aimProp;
        public Interact aimStation;
        public NetPlayer aimPlayer;
        public Npc aimNpc;
        public Vector3 aimPoint;
        public Water hoseType = Water.Fresh;
        public float holdProgress;

        // cleaning
        readonly W strokes = new W();
        int strokeCount;
        float strokeTick, strokeSend;
        DirtSurface lastSurf;
        Vector3 lastLocal;
        bool lastValid;
        float scrubIntensity;
        DirtSurface highlighted;

        // hand mode: the mouse moves the tool (an angular offset from the crosshair) instead of the camera
        Vector2 handOff;
        bool handMode;
        Vector2 handMax = new Vector2(9f, 7f);
        WorldTool wt;
        public bool engaged;                 // a contact tool is touching something right now
        Vector3 lastContact;
        bool lastContactValid;
        float contactSpeed;
        public static float SpongeGrime;     // 0 fresh .. 1 filthy (read by ToolArt for the view model colour)
        float grimeShown = -1;
        /// <summary>A soaked sponge lifts nothing any more: it pushes the dirt around until you wring it out.</summary>
        public static bool SpongeFull => SpongeGrime >= 1f;
        /// <summary>Squeezing the sponge out right now (a moment without scrubbing).</summary>
        bool wringing;
        // gravel vac
        float vacClog;
        bool vacWasOn;
        Vector3 vacIntake;
        // net
        bool netIn;
        TankRt netTank;
        Vector3 hoopPos, hoopVel, sweepDir = Vector3.forward;
        float netDepth = 0.45f;
        readonly Dictionary<int, float> catchCd = new Dictionary<int, float>();
        // siphon
        int pumps;
        float primeT;
        bool siphonFlow;
        TankRt siphonTank;
        Vector3 siphonAt;
        float deepReach; // extra ray length for the brush / vac at a deep tank (see Update)

        // water
        float waterAcc, murkAcc, waterSend;
        int waterTank = -1;
        // pressure washer spraying in over a tank's rim
        bool washFill;
        TankRt washTank;
        Vector3 washAt;
        float netCd, gagCd, eHold;
        int eHoldProp = -1;
        float emoteT;
        bool dancing;
        Transform marker;

        static readonly Key[] NumKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8,
            Key.Digit9, Key.Digit0 };

        void Start()
        {
            I = this;
            np = GetComponent<NetPlayer>();
            var cam = PlayerController.Cam;
            if (cam != null)
            {
                var go = new GameObject("ViewModel");
                go.transform.SetParent(cam.transform, false);
                vm = go.AddComponent<ViewModel>();
            }
            var mb = new MB();
            mb.Torus(Vector3.zero, 0.12f, 0.012f, 24, 4, Mats.Glow(new Color32(120, 255, 160, 255)));
            var m = Mats.MakeObj("PlaceMarker", mb.ToMesh("marker"), Mats.Vertex, null, false);
            marker = m.transform;
            m.SetActive(false);
            DirtSurface.OnSurfaceCleaned += OnCleaned;
            PlayerController.LookFilter = FilterLook;
            SpongeGrime = 0;
        }

        void OnDestroy()
        {
            DirtSurface.OnSurfaceCleaned -= OnCleaned;
            if (marker) Destroy(marker.gameObject);
            EndDecorate();
            if (vm) Destroy(vm.gameObject);
            if (wt) Destroy(wt.gameObject);
            if (jet) Destroy(jet.gameObject);
            if (leftArm) Destroy(leftArm.gameObject);
            EndMove();
            if (gridViz != null) Destroy(gridViz.gameObject);
            PlayerController.Frozen = false;
            PlayerController.FovMul = 1f;
            if (AtBench || AtTable) PlayerController.ViewOn = false;
            if (I == this) { I = null; PlayerController.LookFilter = null; }
            if (np != null) np.worldNetBag = null;
            Sfx.StopLoops();
        }

        void OnCleaned(DirtSurface ds)
        {
            if (ds == null || ds.rend == null) return;
            var p = ds.rend.bounds.center;
            if (Vector3.Distance(p, transform.position) > 12f) return;
            Fx.Sparkle(p, 26);
            Sfx.At(SfxId.Ding, p);
            string what = ds.label;
            HUD.Toast("✓ " + what + " sparkling clean!", ToastKind.Good);
        }

        public List<ToolId> Available()
        {
            var l = new List<ToolId>();
            byte ts = World.I != null ? World.I.TinyState(NetBoot.LocalId) : (byte)0;
            for (int i = 0; i < (int)ToolId.Count; i++)
            {
                var t = (ToolId)i;
                if (!Meta.I.HasTool(t)) continue;
                if (ts == World.TinyLand && (!TinyToolOk(t) || t == ToolId.GravelVac)) continue;
                if (ts == World.TinyTank && !TinyToolOk(t)) continue; // tiny in a tank: the cleaning tools come along
                if (t == ToolId.Pickaxe && ts != World.TinyTank) continue; // the diver's own pickaxe / drill only exists at tiny size
                // the mop comes out when there's water on the floor
                if (t == ToolId.Mop && (World.I == null || World.I.puddles.Count == 0)) continue;
                if (t == ToolId.Mister && !AnyTerra()) continue; // the spray bottle only where somebody needs rain
                if (t == ToolId.Glove && !AnyTerra() && !AnyAnimal(true)) continue;
                if (t == ToolId.Net && AllDry() && !AnyAnimal(false)) continue; // (nothing but terrariums: nobody to net)
                if (ts != 0 && ts != World.TinyTank && ts != World.TinyLand && t != ToolId.Hands) continue;
                l.Add(t);
            }
            return l;
        }

        static bool AnyTerra()
        {
            if (World.I != null) foreach (var t in World.I.tanks.Values)
                if (t.Land && !t.show) return true;
            return false;
        }

        /// <summary>Is there an animal with legs (or a fish) anywhere here?</summary>
        static bool AnyAnimal(bool critter)
        {
            if (World.I != null) foreach (var f in World.I.fish.Values)
                if (f.a.sp.critter != null == critter && !(f.c == FC.Tank && World.I.tanks.TryGetValue(f.cid, out var t) && t.show)) return true;
            return false;
        }

        static bool AllDry()
        {
            if (World.I == null || World.I.tanks.Count == 0) return false;
            foreach (var t in World.I.tanks.Values) if (!t.Dry && !t.show) return false;
            return true;
        }

        /// <summary>Whoever is in the net or the glove has to go somewhere before you can take another tool in your hand.</summary>
        static bool Loaded(World w, out ToolId with)
        {
            with = ToolId.Net;
            foreach (var f in w.fish.Values)
            {
                if (f.c != FC.Net || f.cid != (int)NetBoot.LocalId) continue;
                if (f.a.sp.critter != null) with = ToolId.Glove;
                return true;
            }
            return false;
        }

        PropRt Held => World.I != null ? World.I.HeldBy(NetBoot.LocalId) : null;
        /// <summary>Index of the trailer hose the local player carries (0 fresh, 1 salt) or -1.</summary>
        public int Carrying => World.I != null ? World.I.HoseOf(NetBoot.LocalId) : -1;

        // ------------------------------------------------------------------ hand mode
        Vector2 FilterLook(Vector2 d)
        {
            // the mouse turns / scrubs the object in hand or on the table
            if (Inspecting || AtTable || AtBench) { inspLook += d; return Vector2.zero; }
            if (dialTank != null || hatchHeld) { dialTurn += d.x; return Vector2.zero; }
            if (snailId >= 0) return SnailLook(d);
            if (!handMode) return d;
            handOff += d;
            var cl = new Vector2(Mathf.Clamp(handOff.x, -handMax.x, handMax.x), Mathf.Clamp(handOff.y, -handMax.y, handMax.y));
            var over = handOff - cl;
            handOff = cl;
            // scrubbing near the middle keeps the view still; only reaching out past the dead zone makes the
            // camera follow the tool (it stays put on the glass while the view drifts after it)
            var dz = handMax * 0.4f;
            var beyond = new Vector2(Mathf.Sign(handOff.x) * Mathf.Max(0f, Mathf.Abs(handOff.x) - dz.x),
                                     Mathf.Sign(handOff.y) * Mathf.Max(0f, Mathf.Abs(handOff.y) - dz.y));
            var rc = beyond * (1f - Mathf.Exp(-2.4f * Time.deltaTime));
            handOff -= rc;
            return over + rc;
        }

        Vector3 HandDir(Transform cam)
        {
            float pitchOff = Options.InvertY ? handOff.y : -handOff.y;
            return Quaternion.AngleAxis(handOff.x, cam.up) * Quaternion.AngleAxis(pitchOff, cam.right) * cam.forward;
        }

        /// <summary>The local player's right shoulder, beside and below the eye (never on screen).</summary>
        static Vector3 Shoulder(Transform cam) => cam.TransformPoint(new Vector3(0.24f, -0.46f, -0.14f));

        WorldTool EnsureWorldTool(ToolId t, float scale = 1f)
        {
            if (wt != null && wt.tool == t && wt.Tier == Meta.I.ToolTier(t)) { wt.SetScale(scale); return wt; }
            if (wt != null) Destroy(wt.gameObject);
            var look = CharArt.PlayerLook(np != null ? np.CharId : Options.Char);
            wt = WorldTool.Create(t, Meta.I.ToolTier(t), look, World.I != null && World.I.root != null ? World.I.root : null);
            wt.SetScale(scale);
            return wt;
        }

        void HideWorldTool()
        {
            if (wt == null) return;
            wt.Show(false);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var world = World.I;
            var cam = PlayerController.Cam;
            ForgetAim();
            if (world == null || cam == null || world.root == null)
            {
                Busy = false;
                handMode = false;
                return;
            }
            DecorateTick(dt);
            netCd -= dt;
            gagCd -= dt;
            var held = Held;
            int carry = Carrying;
            if (Inspecting && (held == null || held.id != inspectId || carry >= 0 || In.Blocked)) StopInspect();

            ChooseTool(world, held, carry);

            // aim through the hand offset while a tool is in hand mode
            if (!handMode) handOff = Vector2.Lerp(handOff, Vector2.zero, 1 - Mathf.Exp(-10 * dt));
            var aim = TakeAim(cam, carry, world);
            Vector3 origin = aim.origin, dir = aim.dir;

            bool reelHandled = false;
            if (!In.Blocked)
            {
                Shortcuts(world, held, carry);
                // water trailer reels work whatever is in hand
                if (aimStation != null && aimStation.kind == IK.Hose && Vector3.Distance(origin, aimPoint) < 3f)
                {
                    reelHandled = true;
                    LookAtReel(world, held, carry);
                }
            }
            string reelPrompt = prompt, reelPrompt2 = prompt2, reelName = targetName;
            if (emoteT > 0)
            {
                emoteT -= dt;
                if (emoteT <= 0) np.emote = 0;
            }
            if (dancing && In.Move.sqrMagnitude > 0.1f) { dancing = false; np.emote = 0; }

            bool using_ = false, alt = false;
            bool wasEngaged = engaged;
            scrubbedLast = engaged;
            engaged = false;
            handMode = false;
            if (PlayerController.I != null) PlayerController.I.LeanTo = null;
            TableAutoStart(held, dt);
            BenchAutoStart(held, dt);
            if (AtTable) using_ = TableUpdate(dt);
            else if (AtBench) using_ = BenchUpdate(dt);
            else if (NightView.Driving)
            {
                if (!In.Blocked) NightView.I.DriveInput(dt, out prompt, out prompt2);
                LookAtNothing();
            }
            else if (VanDrive.Seated)
            {
                if (!In.Blocked) VanDrive.I.DriveInput(out prompt, out prompt2);
                LookAtNothing();
            }
            else if (CartDrive.Seated)
            {
                if (!In.Blocked) CartDrive.I.DriveInput(out prompt, out prompt2);
                LookAtNothing();
            }
            else if (Rides.Driving)
            {
                if (!In.Blocked) Rides.I.DriveInput(out prompt, out prompt2);
                LookAtNothing();
            }
            else if (!In.Blocked)
            {
                ulong carriedTiny = world.CarriedBy(NetBoot.LocalId);
                if (LocalTiny) using_ = TinyUpdate(cam.transform, dt);
                else if (carriedTiny != World.NoOne) using_ = TinyCarryUpdate(carriedTiny);
                else if (!reelHandled && GiantUpdate(origin, dir, dt, held, carry, out bool gUse)) using_ = gUse;
                else if (carry >= 0) using_ = CarryUpdate(carry, dt, out alt);
                else if (TinyPickUpdate(held, carry, origin, dir)) using_ = false;
                else switch (tool)
                {
                    case ToolId.Hands: using_ = HandsUpdate(held, aim, dt, reelHandled); break;
                    case ToolId.Net:
                    case ToolId.Glove: using_ = NetUpdate(origin, dir, dt, reelHandled); break;
                    case ToolId.Sponge:
                    case ToolId.Brush:
                    case ToolId.GravelVac:
                    case ToolId.Washer: using_ = CleanUpdate(aim, dt); break;
                    case ToolId.Hose: using_ = SiphonUpdate(origin, dt, out alt); break;
                    case ToolId.Shrink: using_ = ShrinkUpdate(origin, dir, dt); break;
                    case ToolId.Mop: using_ = MopUpdate(origin, dir, dt); break;
                    case ToolId.Mister: using_ = MistUpdate(origin, dir, dt); break;
                }
            }
            if (reelHandled)
            {
                prompt = reelPrompt;
                prompt2 = reelPrompt2;
                targetName = reelName;
            }
            if (dialTank != null && (tool != ToolId.Hands || In.Blocked || held != null)) dialTank = null;
            if (hatchHeld && (tool != ToolId.Hands || In.Blocked || held != null)) hatchHeld = false;
            PetWatch();
            FiveUpdate();
            if (cardTank == null && aimTank != null && carry < 0) cardTank = aimTank; // the HUD tank card follows whatever tank you look at
            if (tool != ToolId.Net && tool != ToolId.Glove && netIn) LiftNet();
            if (tool != ToolId.Hose || carry >= 0) { siphonFlow = false; pumps = 0; }
            if (wringing) WringOut(dt, cam);
            FeedUpdate(cam.transform);
            NetDrips(dt);
            if (!engaged && !netIn && !(tool == ToolId.Hose && (siphonFlow || pumps > 0))) HideWorldTool();
            if (wasEngaged && !engaged) lastValid = false;
            UpdateVacRelease(dt);
            if (tool != ToolId.Hands && marker && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
            ShowOthers(carry, using_, alt);
            SendWork(dt);
            scrubIntensity = Mathf.MoveTowards(scrubIntensity, 0, dt * 3f);
            UpdateLoops(using_);
            if (highlighted != null && (targetClean < 0 || tool == ToolId.Hands))
            {
                highlighted.SetHighlight(0);
                highlighted = null;
            }
        }

        /// <summary>Droppings, shed skins, old boots, nests: empty hands get them out of a tank although the pane is in front (no way down to
        /// the floor over the rim of a tall one). Small things, so a near miss counts.</summary>
        static PropRt JunkNear(World world, TankRt t, in Aim aim)
        {
            PropRt best = null;
            float bestMiss = 1f;
            foreach (var p in world.props.Values)
            {
                if (p.tank != t.id || p.holder != World.NoOne || !ItemDB.IsJunk(p.def.id) && p.def.model != PM.EggNest || p.v == null) continue;
                var b = p.v.col.bounds;
                float along = Vector3.Dot(b.center - aim.origin, aim.dir);
                if (along <= 0 || along > aim.reach) continue;
                // 0 = right in the middle, 1 = just beside it
                float miss = Vector3.Distance(aim.origin + aim.dir * along, b.center) / (b.extents.magnitude + 0.025f);
                if (miss < bestMiss) { bestMiss = miss; best = p; }
            }
            return best;
        }

        void LookAtNothing()
        {
            targetName = "";
            aimTank = null;
            aimProp = null;
            aimStation = null;
        }

        void ForgetAim()
        {
            prompt = "";
            prompt2 = "";
            targetName = "";
            targetClean = -1;
            cardTank = null;
            aimTank = null;
            aimProp = null;
            aimStation = null;
            aimPlayer = null;
            aimNpc = null;
        }

        /// <summary>Number keys and scroll wheel; locked while both hands are busy with something else.</summary>
        void ChooseTool(World world, PropRt held, int carry)
        {
            // ---------------- tool selection (locked while carrying a trailer hose or with the net in the water)
            bool seated = NightView.Driving || VanDrive.Seated || CartDrive.Seated || Rides.Driving;
            if (seated && tool != ToolId.Hands) SetTool(ToolId.Hands);
            byte size = world.TinyState(NetBoot.LocalId);
            bool tinyLock = LocalTiny && size != World.TinyTank && size != World.TinyLand
                || world.CarriedBy(NetBoot.LocalId) != World.NoOne;
            var with = tool;
            bool full = !seated && !tinyLock && !LocalTiny && held == null && carry < 0 && Loaded(world, out with);
            if (full)
            {
                if (tool != with) SetTool(with);
                if (!In.Blocked && !netIn && TriesToSwap())
                {
                    HUD.Toast(with == ToolId.Glove
                        ? "Hands full! Put the animal down first: [E] at a terrarium or the carrier, [G] drops it."
                        : "There's fish in your net! [E] at a tank or the bucket, [F] pocket, [G] drop.", ToastKind.Warn);
                    Sfx.Play(SfxId.Error, 0.3f, 1.2f);
                }
            }
            if (!full && !In.Blocked && carry < 0 && held == null && !netIn && !Inspecting && !AtTable && !AtBench && !seated && !tinyLock)
            {
                var avail = Available();
                int cur = avail.IndexOf(tool);
                for (int i = 0; i < NumKeys.Length && i < avail.Count; i++) if (In.Down(NumKeys[i])) SetTool(avail[i]);
                float sc = In.Scroll;
                if (sc > 0.1f) SetTool(avail[(cur - 1 + avail.Count) % avail.Count]);
                else if (sc < -0.1f) SetTool(avail[(cur + 1) % avail.Count]);
                if (!avail.Contains(tool)) SetTool(ToolId.Hands);
            }
            if (held != null && tool != ToolId.Hands) SetTool(ToolId.Hands);
            if (carry >= 0 && tool != ToolId.Hands) SetTool(ToolId.Hands);
            if (vm != null) vm.SetTool(carry >= 0 ? (ToolId)(20 + carry) : tool);
        }

        /// <summary>A number key of another tool, or the wheel.</summary>
        bool TriesToSwap()
        {
            var avail = Available();
            for (int i = 0; i < NumKeys.Length && i < avail.Count; i++) if (In.Down(NumKeys[i]) && avail[i] != tool) return true;
            return Mathf.Abs(In.Scroll) > 0.1f;
        }

        /// <summary>The ray through the crosshair and what it met: with the glass (G) and as if there were none (N).</summary>
        struct Aim
        {
            public Vector3 origin, dir;
            public float reach;
            public bool hitG, hitN;
            public RaycastHit hg, hn;
        }

        Aim TakeAim(Camera cam, int carry, World world)
        {
            // from the upright eye: leaning in (PlayerController.LeanTo) must not extend the reach
            var aim = new Aim
            {
                origin = cam.transform.position - (PlayerController.I != null ? PlayerController.I.LeanOffset : Vector3.zero),
                dir = HandDir(cam.transform),
                reach = carry >= 0 ? 6f
                    : tool == ToolId.Washer ? 6.5f
                    : tool == ToolId.Net || tool == ToolId.Glove ? 3.2f
                    : tool == ToolId.Shrink ? 4f
                    : 2.8f + deepReach
            };
            aim.hitG = Physics.Raycast(aim.origin, aim.dir, out aim.hg, aim.reach, Layers.Aim, QueryTriggerInteraction.Ignore);
            aim.hitN = Physics.Raycast(aim.origin, aim.dir, out aim.hn, aim.reach, Layers.AimNoGlass, QueryTriggerInteraction.Ignore);
            // the glass-ignoring ray may only reach INTO a tank through one pane: never out through a second pane
            // (looking at a side pane from the front used to hit the air pump on the floor behind it)
            if (aim.hitN && aim.hitG && aim.hg.collider != aim.hn.collider && !ThroughGlassOk(aim.origin, aim.dir, aim.hn))
                aim.hitN = false;
            var main = aim.hitG ? aim.hg : aim.hn;
            if (aim.hitG || aim.hitN) Recognise(world, aim, main);
            else aimPoint = aim.origin + aim.dir * aim.reach;
            // Sea Life Bay's giant tanks are none of the ordinary tools' business (GiantUpdate has its own reach and rules)
            if (aimTank != null && aimTank.v != null && aimTank.v.Giant)
            {
                aimTank = null;
                if (aimProp != null && aimProp.tank >= 0) aimProp = null;
                if (main.collider != null && world.TankOf(main.collider) != null) aim.hitG = aim.hitN = false;
            }
            np.AimPoint = aimPoint;
            // the brush and the vac reach further into a deep tank (next frame's ray; the glass is always hit first)
            deepReach = (tool == ToolId.Brush || tool == ToolId.GravelVac) && aimTank != null && aimTank.v != null ? aimTank.v.DeepReach
                : 0f;
            return aim;
        }

        /// <summary>What the ray met: a tank, a thing, a station, a person.</summary>
        void Recognise(World world, in Aim aim, RaycastHit main)
        {
            aimPoint = main.point;
            aimTank = world.TankOf(main.collider);
            aimProp = world.PropAt(main.collider);
            // (a closed store round a job)
            aimStation = main.collider.GetComponentInParent<Interact>();
            if (aimStation != null && !aimStation.enabled) aimStation = null;
            if (aimProp != null && aimProp.cart >= 0)
            {
                // on a golf cart: with full hands you mean the cart, else the thing
                if (Held != null && tool == ToolId.Hands) aimProp = null;
                else aimStation = null;
            }
            aimPlayer = main.collider.GetComponentInParent<NetPlayer>();
            aimNpc = main.collider.GetComponentInParent<Npc>();
            if (aimTank == null && aim.hitN) aimTank = world.TankOf(aim.hn.collider);
            if (aimProp == null && aim.hitN && tool != ToolId.Hands) aimProp = world.PropAt(aim.hn.collider);
            if (aimProp == null && aimTank != null && tool == ToolId.Hands && Held == null) aimProp = JunkNear(world, aimTank, aim);
            if (aimProp != null && aimProp.tank >= 0 && aimTank == null) world.tanks.TryGetValue(aimProp.tank, out aimTank);
            // something lying on a station (the pump you just repaired on the bench, a box on a counter) sits inside
            // the station's box collider: the ray meets the station first, but the thing is what you look at
            if (aimProp == null && aimStation != null && tool == ToolId.Hands && Held == null)
            {
                var sb = main.collider.bounds;
                sb.Expand(0.1f);
                PropRt best = null;
                float bd = 1e9f;
                Vector3 bp = Vector3.zero;
                foreach (var h in Physics.RaycastAll(aim.origin, aim.dir, Mathf.Min(aim.reach, main.distance + 1.5f), Layers.AimNoGlass,
                    QueryTriggerInteraction.Ignore))
                {
                    if (h.collider == main.collider || h.distance >= bd || !sb.Contains(h.point)) continue;
                    var pr = world.PropAt(h.collider);
                    if (pr != null && pr.holder == World.NoOne && pr.tank < 0)
                    {
                        best = pr;
                        bd = h.distance;
                        bp = h.point;
                    }
                }
                if (best != null)
                {
                    aimProp = best;
                    aimStation = null;
                    aimPoint = bp;
                }
            }
        }

        /// <summary>Phone, chat, waving, dancing, high five, dropping things.</summary>
        void Shortcuts(World world, PropRt held, int carry)
        {
            if (In.Down(Key.Tab)) Phone.Toggle();
            if (In.Down(Key.T)) HUD.OpenChat();
            if (In.Down(Key.Z)) Wave();
            if (In.Down(Key.X)) Dance();
            if (In.Down(Key.H)) HandUp();
            if (In.Down(Key.G))
            {
                if (world.CarriedBy(NetBoot.LocalId) != World.NoOne) Cmd(w => w.B(TF.Cmd.Tiny).B(4).U(0).I(0).F(0));
                else if (carry >= 0) { int idx = carry; Cmd(w => w.B(TF.Cmd.HoseDrop).B((byte)idx)); }
                else if (held != null) Cmd(w => w.B(TF.Cmd.DropAll));
                else if (world.CountFish(FC.Net, (int)NetBoot.LocalId) > 0) Cmd(w => w.B(TF.Cmd.NetDrop).V(aimPoint));
            }
        }

        public void Wave()
        {
            np.emote = 1;
            emoteT = 2.2f;
            dancing = false;
        }

        /// <summary>Starts dancing, or stops.</summary>
        public void Dance()
        {
            dancing = !dancing;
            np.emote = dancing ? 2 : 0;
            emoteT = dancing ? 999 : 0;
        }

        /// <summary>A reel of the water trailer: take the hose off, hang it back.</summary>
        void LookAtReel(World world, PropRt held, int carry)
        {
            int idx = aimStation.id;
            string nm = idx == 1 ? "SALT" : "FRESH";
            targetName = nm + " water hose";
            if (carry == idx)
            {
                prompt = "[E] Hang the hose back up";
                if (In.Down(Key.E)) Cmd(w => w.B(TF.Cmd.HoseDrop).B((byte)idx));
            }
            else if (world.hoseHolder[idx] != World.NoOne && world.hoseHolder[idx] != NetBoot.LocalId)
            {
                var o = NetPlayer.Get(world.hoseHolder[idx]);
                prompt = (o != null ? o.PlayerName : "Someone") + " has this hose";
            }
            else
            {
                prompt = "[E] Grab the " + nm + " hose";
                prompt2 = idx == 1 ? "Salt water for marine tanks" : "Fresh water for freshwater tanks";
                if (In.Down(Key.E))
                {
                    if (held != null) HUD.Toast("Put down the " + held.def.name + " first (G).", ToastKind.Warn);
                    else if (Loaded(world, out _)) HUD.Toast("Both hands, please: put down who you caught first.", ToastKind.Warn);
                    else Cmd(w => w.B(TF.Cmd.HoseGrab).B((byte)idx));
                }
            }
        }

        void WringOut(float dt, Camera cam)
        {
            // the muck runs out in a stream, and out comes a sponge as good as new
            var wp = cam.transform.TransformPoint(new Vector3(0.1f, -0.2f, 0.42f));
            if (Random.value < dt * 60f)
                Fx.Drip(wp + Random.insideUnitSphere * 0.04f,
                    Color.Lerp(new Color(0.75f, 0.9f, 0.95f), new Color(0.45f, 0.48f, 0.24f), SpongeGrime), 2);
            SpongeGrime = Mathf.MoveTowards(SpongeGrime, 0f, dt / 0.55f);
            if (SpongeGrime <= 0f || tool != ToolId.Sponge)
            {
                wringing = false;
                if (tool == ToolId.Sponge)
                {
                    Fx.Sparkle(cam.transform.TransformPoint(new Vector3(0.06f, -0.1f, 0.5f)), 10);
                    Sfx.Play(SfxId.Sparkle, 0.28f, 1.35f);
                }
            }
        }

        /// <summary>What the other players and the hand on the screen are told about this frame.</summary>
        void ShowOthers(int carry, bool using_, bool alt)
        {
            Busy = using_;
            np.usingTool = using_;
            np.altUse = alt;
            np.toolEngaged = engaged || netIn || (tool == ToolId.Hose && (siphonFlow || pumps > 0));
            bool sweeping = engaged && tool == ToolId.Hands && wt != null && wt.tool == WorldTool.BroomId;
            np.tool = carry >= 0 ? 20 + carry : sweeping ? (int)WorldTool.BroomId : (int)tool;
            np.worldNetBag = netIn && wt != null ? wt.bag : null;
            if (vm != null)
            {
                vm.using_ = using_;
                vm.hideModel = engaged || netIn || AtTable || AtBench || NightView.Driving || VanDrive.Seated || CartDrive.Seated
                    || Rides.Driving;
            }
            if (tool == ToolId.Sponge && Mathf.Abs(SpongeGrime - grimeShown) >= 0.2f && vm != null)
            {
                grimeShown = SpongeGrime;
                vm.Rebuild();
            }
        }

        /// <summary>Stroke batches and water go to the server ten times a second.</summary>
        void SendWork(float dt)
        {
            // stroke batches + water deltas to the server
            strokeSend += dt;
            if (strokeSend >= 0.1f && strokeCount > 0) FlushStrokes();
            waterSend += dt;
            if (waterSend >= 0.1f && waterTank >= 0 && (Mathf.Abs(waterAcc) > 0.0001f || Mathf.Abs(murkAcc) > 0.0001f))
            {
                int tid = waterTank;
                float wa = waterAcc, ma = murkAcc;
                byte ht = washFill ? (byte)((byte)Water.Fresh | 0x80) : (byte)hoseType; // bit 7: tap water from the pressure washer
                Cmd(w =>
                {
                    if (Mathf.Abs(wa) > 0.0001f) w.B(TF.Cmd.Water).I(tid).F(wa).B(ht);
                    if (Mathf.Abs(ma) > 0.0001f) w.B(TF.Cmd.Murk).I(tid).F(ma);
                });
                waterAcc = 0;
                murkAcc = 0;
                waterSend = 0;
                washFill = false;
            }
        }

        static readonly RaycastHit[] glassHits = new RaycastHit[8];

        /// <summary>True if a hit seen through glass is really reachable: no pane on the way, or exactly one pane of
        /// the tank the hit is inside of.</summary>
        static bool ThroughGlassOk(Vector3 origin, Vector3 dir, RaycastHit hit)
        {
            var w = World.I;
            int n = Physics.RaycastNonAlloc(origin, dir, glassHits, hit.distance, 1 << Layers.Glass, QueryTriggerInteraction.Ignore);
            if (n == 0) return true;
            if (n > 1 || w == null) return false;
            var gt = w.TankOf(glassHits[0].collider);
            if (gt == null || gt.v == null) return false;
            var pr = w.PropAt(hit.collider);
            var ht = w.TankOf(hit.collider);
            int tid = ht != null ? ht.id : pr != null ? pr.tank : -1;
            return tid == gt.id && gt.v.InsideTank(hit.point, -0.04f);
        }

        public void SetTool(ToolId t)
        {
            if (t == tool) return;
            if (t != ToolId.Hands && Held != null) return;
            tool = t;
            Sfx.Play(SfxId.Equip, 0.35f);
            lastValid = false;
        }

        void Cmd(System.Action<W> write)
        {
            var w = new W();
            write(w);
            if (NetGame.I != null) NetGame.I.Cmd(w.ToArray());
        }

        void UpdateLoops(bool using_)
        {
            float scrub = scrubIntensity;
            bool handBrush = Inspecting || AtTable;
            bool rubbing = engaged && (tool == ToolId.Sponge || tool == ToolId.Brush || handBrush) && contactSpeed > 0.05f;
            float rubAmt = Mathf.Clamp01(contactSpeed / 0.6f);
            // a spinning ornament under a still brush scrubs too
            if (AtTable && tableScrubNow) { rubbing = true; rubAmt = Mathf.Max(rubAmt, 0.35f); }
            if (AtBench && benchScrubNow) { rubbing = true; rubAmt = 0.6f; }
            if (TinyScrubbing && tool != ToolId.GravelVac) { rubbing = true; rubAmt = 0.55f; }
            // the short stiff hand brush: a higher scritch
            if (handBrush || AtBench) Sfx.Loop(0, rubbing, 0.25f + rubAmt * 0.5f, 1.45f + rubAmt * 0.3f);
            else Sfx.Loop(0, rubbing, 0.2f + rubAmt * 0.45f, (tool == ToolId.Brush ? 1.4f : SpongeFull ? 0.62f : 0.9f) + rubAmt * 0.25f);
            bool water = (Carrying >= 0 && using_) || (tool == ToolId.Hose && siphonFlow);
            Sfx.Loop(1, water, 0.5f, Carrying >= 0 ? 1.1f : 0.7f);
            Sfx.Loop(2, tool == ToolId.Washer && using_ && Carrying < 0, 0.6f, 1f + scrub * 0.15f);
            Sfx.Loop(3, tool == ToolId.GravelVac && (engaged && vacClog < 1f || TinyScrubbing), 0.4f,
                (1f + scrub * 0.3f - vacClog * 0.35f) * (TinyScrubbing ? 1.6f : 1f));
            Sfx.Loop(4, netIn, 0.15f + scrub * 0.5f, 0.8f + scrub * 0.5f);
        }
    }
}
