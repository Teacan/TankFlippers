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
                if (ts == World.TinyTank && !TinyToolOk(t)) continue; // tiny in a tank: the cleaning tools come along
                if (t == ToolId.Pickaxe && ts != World.TinyTank) continue; // the diver's own pickaxe / drill only exists at tiny size
                // the mop comes out when there's water on the floor
                if (t == ToolId.Mop && (World.I == null || World.I.puddles.Count == 0)) continue;
                if (t == ToolId.Mister && !AnyTerra()) continue; // the spray bottle only where somebody needs rain
                if (ts != 0 && ts != World.TinyTank && t != ToolId.Hands) continue;
                l.Add(t);
            }
            return l;
        }

        static bool AnyTerra()
        {
            if (World.I != null) foreach (var t in World.I.tanks.Values)
                if (t.Land) return true;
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

            // ---------------- tool selection (locked while carrying a trailer hose or with the net in the water)
            bool seated = NightView.Driving || VanDrive.Seated || Rides.Driving;
            if (seated && tool != ToolId.Hands) SetTool(ToolId.Hands);
            bool tinyLock = (LocalTiny && world.TinyState(NetBoot.LocalId) != World.TinyTank)
                || world.CarriedBy(NetBoot.LocalId) != World.NoOne;
            if (!In.Blocked && carry < 0 && held == null && !netIn && !Inspecting && !AtTable && !AtBench && !seated && !tinyLock)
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

            // ---------------- aim (through the hand offset while a tool is in hand mode)
            if (!handMode) handOff = Vector2.Lerp(handOff, Vector2.zero, 1 - Mathf.Exp(-10 * dt));
            // aim from the upright eye: leaning in (PlayerController.LeanTo) must not extend the reach
            var origin = cam.transform.position - (PlayerController.I != null ? PlayerController.I.LeanOffset : Vector3.zero);
            var dir = HandDir(cam.transform);
            float reach = carry >= 0 ? 6f
                : tool == ToolId.Washer ? 6.5f
                : tool == ToolId.Net ? 3.2f
                : tool == ToolId.Shrink ? 4f
                : 2.8f + deepReach;
            bool hitG = Physics.Raycast(origin, dir, out var hg, reach, Layers.Aim, QueryTriggerInteraction.Ignore);
            bool hitN = Physics.Raycast(origin, dir, out var hn, reach, Layers.AimNoGlass, QueryTriggerInteraction.Ignore);
            // the glass-ignoring ray may only reach INTO a tank through one pane: never out through a second pane
            // (looking at a side pane from the front used to hit the air pump on the floor behind it)
            if (hitN && hitG && hg.collider != hn.collider && !ThroughGlassOk(origin, dir, hn)) hitN = false;
            var main = hitG ? hg : hn;
            bool hitAny = hitG || hitN;
            if (hitAny)
            {
                aimPoint = main.point;
                aimTank = world.TankOf(main.collider);
                aimProp = world.PropAt(main.collider);
                // (a closed store round a job)
                aimStation = main.collider.GetComponentInParent<Interact>();
                if (aimStation != null && !aimStation.enabled) aimStation = null;
                aimPlayer = main.collider.GetComponentInParent<NetPlayer>();
                aimNpc = main.collider.GetComponentInParent<Npc>();
                if (aimTank == null && hitN) aimTank = world.TankOf(hn.collider);
                if (aimProp == null && hitN && tool != ToolId.Hands) aimProp = world.PropAt(hn.collider);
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
                    foreach (var h in Physics.RaycastAll(origin, dir, Mathf.Min(reach, main.distance + 1.5f), Layers.AimNoGlass,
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
            else aimPoint = origin + dir * reach;
            // Sea Life Bay's giant tanks are none of the ordinary tools' business (GiantUpdate has its own reach and rules)
            if (aimTank != null && aimTank.v != null && aimTank.v.Giant)
            {
                aimTank = null;
                if (aimProp != null && aimProp.tank >= 0) aimProp = null;
                if (main.collider != null && world.TankOf(main.collider) != null) hitG = hitN = false;
            }
            np.AimPoint = aimPoint;
            // the brush and the vac reach further into a deep tank (next frame's ray; the glass is always hit first)
            deepReach = (tool == ToolId.Brush || tool == ToolId.GravelVac) && aimTank != null && aimTank.v != null ? aimTank.v.DeepReach
                : 0f;

            bool reelHandled = false;
            if (!In.Blocked)
            {
                if (In.Down(Key.Tab)) Phone.Toggle();
                if (In.Down(Key.T)) HUD.OpenChat();
                if (In.Down(Key.Z))
                {
                    np.emote = 1;
                    emoteT = 2.2f;
                    dancing = false;
                }
                if (In.Down(Key.X))
                {
                    dancing = !dancing;
                    np.emote = dancing ? 2 : 0;
                    emoteT = dancing ? 999 : 0;
                }
                if (In.Down(Key.H)) HandUp();
                if (In.Down(Key.G))
                {
                    if (world.CarriedBy(NetBoot.LocalId) != World.NoOne) Cmd(w => w.B(TF.Cmd.Tiny).B(4).U(0).I(0).F(0));
                    else if (carry >= 0) { int idx = carry; Cmd(w => w.B(TF.Cmd.HoseDrop).B((byte)idx)); }
                    else if (held != null) Cmd(w => w.B(TF.Cmd.DropAll));
                    else if (world.CountFish(FC.Net, (int)NetBoot.LocalId) > 0) Cmd(w => w.B(TF.Cmd.NetDrop).V(aimPoint));
                }
                // water trailer reels work whatever is in hand
                if (aimStation != null && aimStation.kind == IK.Hose && Vector3.Distance(origin, aimPoint) < 3f)
                {
                    reelHandled = true;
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
                            else Cmd(w => w.B(TF.Cmd.HoseGrab).B((byte)idx));
                        }
                    }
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
                targetName = "";
                aimTank = null;
                aimProp = null;
                aimStation = null;
            }
            else if (VanDrive.Seated)
            {
                if (!In.Blocked) VanDrive.I.DriveInput(out prompt, out prompt2);
                targetName = "";
                aimTank = null;
                aimProp = null;
                aimStation = null;
            }
            else if (Rides.Driving)
            {
                if (!In.Blocked) Rides.I.DriveInput(out prompt, out prompt2);
                targetName = "";
                aimTank = null;
                aimProp = null;
                aimStation = null;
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
                    case ToolId.Hands: using_ = HandsUpdate(held, hitN, hn, dt, reelHandled); break;
                    case ToolId.Net: using_ = NetUpdate(origin, dir, dt, reelHandled); break;
                    case ToolId.Sponge:
                    case ToolId.Brush:
                    case ToolId.GravelVac:
                    case ToolId.Washer: using_ = CleanUpdate(hitG, hg, hitN, hn, dt, origin, dir); break;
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
            FiveUpdate();
            if (cardTank == null && aimTank != null && carry < 0) cardTank = aimTank; // the HUD tank card follows whatever tank you look at
            if (tool != ToolId.Net && netIn) LiftNet();
            if (tool != ToolId.Hose || carry >= 0) { siphonFlow = false; pumps = 0; }
            if (wringing)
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
            FeedUpdate(cam.transform);
            NetDrips(dt);
            if (!engaged && !netIn && !(tool == ToolId.Hose && (siphonFlow || pumps > 0))) HideWorldTool();
            if (wasEngaged && !engaged) lastValid = false;
            UpdateVacRelease(dt);
            if (tool != ToolId.Hands && marker && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
            Busy = using_;
            np.usingTool = using_;
            np.altUse = alt;
            np.toolEngaged = engaged || netIn || (tool == ToolId.Hose && (siphonFlow || pumps > 0));
            np.tool = carry >= 0 ? 20 + carry : (int)tool;
            np.worldNetBag = netIn && wt != null ? wt.bag : null;
            if (vm != null)
            {
                vm.using_ = using_;
                vm.hideModel = engaged || netIn || AtTable || AtBench || NightView.Driving || VanDrive.Seated || Rides.Driving;
            }
            if (tool == ToolId.Sponge && Mathf.Abs(SpongeGrime - grimeShown) >= 0.2f && vm != null)
            {
                grimeShown = SpongeGrime;
                vm.Rebuild();
            }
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
            scrubIntensity = Mathf.MoveTowards(scrubIntensity, 0, dt * 3f);
            UpdateLoops(using_);
            if (highlighted != null && (targetClean < 0 || tool == ToolId.Hands))
            {
                highlighted.SetHighlight(0);
                highlighted = null;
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

        // ================================================================== HANDS
        bool HandsUpdate(PropRt held, bool hitN, RaycastHit hn, float dt, bool reelHandled)
        {
            var world = World.I;
            if (moveTank >= 0 && MoveUpdate(held)) return false;
            if (held == null)
            {
                if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                if (aimProp != null && aimProp.holder == World.NoOne && aimProp.def.model == PM.CleanTable)
                {
                    var onIt = Workshop.TableItem(world, aimProp);
                    targetName = "Cleaning table";
                    if (onIt != null)
                    {
                        prompt = "[E] Work on the " + Workshop.Name(onIt) + " at the table";
                        prompt2 = Mathf.RoundToInt((onIt.v.dirt != null ? onIt.v.dirt.Clean01 : 1f) * 100) + "% clean   [F] Take it off";
                        if (In.Down(Key.E)) { StartTable(aimProp, onIt); return false; }
                        if (In.Down(Key.F))
                        {
                            int id = onIt.id;
                            Cmd(w => w.B(TF.Cmd.Hold).I(id));
                            Sfx.Play(SfxId.Pick, 0.5f);
                        }
                        eHold = 0;
                        holdProgress = 0;
                    }
                    else
                    {
                        prompt = "Hold a dirty ornament and press E to clamp it in";
                        prompt2 = "[Hold F] Fold it back into its suitcase";
                        if (In.Key(Key.F))
                        {
                            if (eHoldProp != aimProp.id) { eHoldProp = aimProp.id; eHold = 0; }
                            eHold += dt;
                            holdProgress = eHold / 0.7f;
                            if (eHold >= 0.7f)
                            {
                                int id = aimProp.id;
                                Cmd(w => w.B(TF.Cmd.Fold).I(id));
                                eHold = -99;
                            }
                        }
                        else { eHold = 0; holdProgress = 0; }
                    }
                    return false;
                }
                if (aimProp != null && aimProp.holder == World.NoOne && ShelfHands(dt)) return false;
                if (aimProp != null && aimProp.holder == World.NoOne && Workshop.TableOf(world, aimProp) is PropRt onTable)
                {
                    targetName = Workshop.Name(aimProp);
                    prompt = "[E] Work on it at the cleaning table";
                    prompt2 = "[F] Take it off the table";
                    if (In.Down(Key.E)) { StartTable(onTable, aimProp); return false; }
                    if (In.Down(Key.F))
                    {
                        int id = aimProp.id;
                        Cmd(w => w.B(TF.Cmd.Hold).I(id));
                        Sfx.Play(SfxId.Pick, 0.5f);
                        if (vm) vm.Grab();
                    }
                    return false;
                }
                if (aimProp != null && aimProp.holder == World.NoOne)
                {
                    targetName = Workshop.Name(aimProp) + (aimProp.broken ? " (BROKEN)" : "");
                    int shelfSlot = Workshop.ShelfSlotOf(aimProp);
                    if (aimProp.def.cat == ItemCat.Care)
                        prompt2 = Shelves.Units(aimProp) + "/" + aimProp.def.units + " left"
                            + (Shelves.SlotAt(world, shelfSlot, out var cs) && cs.sale
                                ? ", on sale for $" + Workshop.ShelfPrice(aimProp) + " a piece"
                                : "");
                    else if (Shelves.SlotAt(world, shelfSlot, out var gs) && gs.sale)
                    {
                        int sp = Workshop.ShelfPrice(aimProp);
                        prompt2 = sp > 0 ? "On sale: $" + sp + (sp < Workshop.Value(aimProp) ? " (cleaner = pricier)" : "")
                            : aimProp.broken ? "Broken: nobody will buy it"
                            : "Not for sale";
                    }
                    if (aimProp.slot >= 0)
                    {
                        prompt = "[Hold E] Remove " + aimProp.def.name;
                        if (In.Key(Key.E))
                        {
                            if (eHoldProp != aimProp.id) { eHoldProp = aimProp.id; eHold = 0; }
                            eHold += dt;
                            holdProgress = eHold / 0.6f;
                            if (eHold >= 0.6f)
                            {
                                int id = aimProp.id;
                                Cmd(w => w.B(TF.Cmd.Unmount).I(id));
                                eHold = -99;
                            }
                        }
                        else { eHold = 0; holdProgress = 0; }
                    }
                    else
                    {
                        prompt = "[E] Pick up " + Workshop.Name(aimProp);
                        if (aimProp.def.model == PM.Bucket)
                        {
                            int bp = World.BucketPct(aimProp), bf = world.CountFish(FC.Bucket, aimProp.id);
                            prompt2 = (bp < 2 ? "Empty: scoop water from a tank or spray it with a trailer hose"
                                : bp + "% " + World.BucketType(aimProp).ToString().ToLower() + " water")
                                + (bf > 0 ? ", " + bf + " fish inside" : "");
                        }
                        if (aimProp.def.model == PM.TCarrier) prompt2 = CarrierText(aimProp);
                        if (aimProp.def.id == ItemDB.CustomTank) prompt2 = "Contains: " + ItemDB.CustomName(aimProp.content);
                        else if (aimProp.def.model == PM.Package || aimProp.def.model == PM.TankBox)
                        {
                            var c = ItemDB.Get(aimProp.content);
                            if (c != null) prompt2 = "Contains: " + c.name;
                        }
                        if (ItemDB.IsBag(aimProp.def.model))
                            prompt2 = Mathf.Max(1, aimProp.count) + "x " + FishDB.Get(aimProp.content).name;
                        if (World.IsChest(aimProp))
                        {
                            prompt2 = World.ChestOpen(aimProp) ? "[F] Close the lid" : "[F] Open the lid";
                            if (In.Down(Key.F))
                            {
                                int cid = aimProp.id;
                                Cmd(w => w.B(TF.Cmd.Chest).I(cid));
                                if (vm) vm.Kick(0.3f);
                            }
                        }
                        else if (aimProp.tank >= 0 && Rides.KindOf(aimProp).mode != RideMode.None
                            && (world.RiderOf(aimProp.id) != World.NoOne || Available().Contains(ToolId.Shrink)))
                            prompt2 = world.RiderOf(aimProp.id) != World.NoOne ? "Someone tiny is driving it!"
                                : "Shrink down and swim in: tiny divers can drive this!";
                        if (In.Down(Key.E))
                        {
                            int id = aimProp.id;
                            Cmd(w => w.B(TF.Cmd.Hold).I(id));
                            Sfx.Play(SfxId.Pick, 0.5f);
                            if (vm) vm.Grab();
                        }
                    }
                    return false;
                }
                holdProgress = 0;
                if (reelHandled) return false;
                if (aimStation != null && HeistAim(dt, false)) return false;
                if (aimStation != null)
                {
                    targetName = aimStation.kind == IK.Customer ? NpcName(aimStation.id) : "";
                    prompt = "[E] " + StationPrompt(aimStation, null);
                    if (In.Down(Key.E))
                    {
                        UseStation(aimStation, null);
                        if (vm) vm.Grab();
                    }
                    if (aimStation.kind == IK.Van && VanDrive.I != null)
                    {
                        prompt2 = VanDrive.I.EnterPrompt();
                        if (In.Down(Key.F)) VanDrive.I.RequestSeat();
                    }
                    else if (aimStation.kind == IK.StoreItem || aimStation.kind == IK.StoreFish || aimStation.kind == IK.TankCounter
                        || aimStation.kind == IK.RepairDesk || aimStation.kind == IK.Radio)
                        prompt2 = StoreInfo(aimStation);
                    if (aimNpc != null && Vector3.Distance(origin(), aimNpc.transform.position) < 2.4f)
                    {
                        prompt += "   [RMB] Shove";
                        if (In.RMBDown && gagCd <= 0) { gagCd = 0.6f; NpcGag(aimNpc, NpcHit.Shove); }
                    }
                    return false;
                }
                if (aimPlayer != null && aimPlayer != np)
                {
                    targetName = aimPlayer.PlayerName;
                    prompt = "[RMB] Shove   [H] High five";
                    if (In.RMBDown && gagCd <= 0)
                    {
                        gagCd = 0.6f;
                        ulong id = aimPlayer.OwnerClientId;
                        Cmd(w => w.B(TF.Cmd.Shove).U(id).F(1));
                    }
                    return false;
                }
                if (aimTank != null && GravelScoopable(aimTank))
                {
                    targetName = TankWord(aimTank);
                    prompt = "[Hold E] Scoop out the " + (aimTank.v.gravel != null ? aimTank.v.gravel.label.ToLowerInvariant() : "gravel")
                        + " (" + Mathf.RoundToInt(aimTank.gravelOut * 100) + "% out)";
                    prompt2 = TankInfo(aimTank);
                    if (In.Key(Key.E))
                    {
                        scoopT -= dt;
                        if (scoopT <= 0)
                        {
                            scoopT = 0.25f;
                            int tid = aimTank.id;
                            Cmd(w => w.B(TF.Cmd.Scoop).I(tid));
                            if (vm) vm.Grab();
                            var gp = aimTank.v.transform.TransformPoint(new Vector3(0, aimTank.v.baseY, 0));
                            if (Vector3.Distance(aimPoint, gp) < 1.5f) gp = aimPoint;
                            var (ga, gb, gc) = TankView.SubstrateColors(aimTank.v.spec.substrate & 63);
                            Fx.Dust(gp + Vector3.up * 0.02f, Vector3.up, ga, 6);
                            Fx.Dust(gp + Vector3.up * 0.03f, Vector3.up, gb, 4);
                            Sfx.Play(SfxId.Gravel, 0.35f);
                        }
                    }
                    else scoopT = 0;
                    MoveOffer(aimTank, dt);
                    return false;
                }
                if (aimTank != null)
                {
                    targetName = TankWord(aimTank);
                    bool anyFish = world.CountAlive(aimTank.id) > 0;
                    prompt = anyFish
                        ? aimTank.Land && !World.FishOnly(aimTank) ? "[E] Feed the animals (critter mix: " + Meta.I.supplies[3] + ")"
                            : "[E] Feed fish (food: " + Meta.I.supplies[2] + ")"
                        : aimTank.Land
                            ? aimTank.gravelOut > 0.97f ? "Bare glass: pour in soil or sand first (hold a sack, [E])"
                                : aimTank.Viv && aimTank.level < 0.35f ? "Fill the pool: take a hose from the trailer, or a bucket"
                                : "Nobody home: hold a critter box" + (aimTank.Viv ? " or a fish bag" : "") + " and press [E]"
                        : aimTank.gravelOut > 0.97f && !aimTank.v.spec.Pond ? "Empty tank: pour gravel in first (hold a bag, [E])"
                        : aimTank.level < 0.4f ? "Fill it with the hose, then add fish" : "No fish yet: hold a fish bag and press [E]";
                    prompt2 = TankInfo(aimTank);
                    var meal = anyFish ? Feeding.At(aimTank.id) : null;
                    if (meal != null) prompt = meal.Eaten > 2 ? aimTank.Land ? "Crunch, crunch..." : "Nom nom nom..." : "Din-dins!";
                    else if (anyFish && In.Down(Key.E)) FeedTank(aimTank);
                    MoveOffer(aimTank, dt);
                }
                else moveHoldT = 0;
                return false;
            }

            // ---- holding something
            if (Inspecting) return InspectUpdate(held, dt);
            if (ShelfBoxUpdate(held)) { targetName = held.def.name; return false; }
            targetName = (held.def.id == ItemDB.CustomTank ? ItemDB.CustomName(held.content) : Workshop.Name(held))
                + (held.broken ? " (BROKEN)" : "");
            if (In.Down(Key.Q)) np.holdYaw -= 45;
            if (In.Down(Key.R)) np.holdYaw += 45;
            if (In.Key(Key.Q)) np.holdYaw -= 90 * dt;
            if (In.Key(Key.R)) np.holdYaw += 90 * dt;
            string extra = "";
            bool isPackage = held.def.model == PM.Package || held.def.model == PM.TankBox;
            if (isPackage) extra = "[F] Open   ";
            if (held.def.model == PM.TableCase) extra = "[F] Unfold the cleaning table here   ";
            int bucketPct = held.def.model == PM.Bucket ? World.BucketPct(held)
                : 0, bucketFish = held.def.model == PM.Bucket ? world.CountFish(FC.Bucket, held.id) : 0;
            if (held.def.model == PM.Bucket)
            {
                targetName =
                    "Fish bucket: " + (bucketPct < 2 ? "empty" : bucketPct + "% " + World.BucketType(held).ToString().ToLower() + " water")
                        + (bucketFish > 0 ? ", " + bucketFish + " fish" : "");
                if (aimTank == null && (bucketPct >= 2 || bucketFish > 0)) extra = "[F] Tip it out   ";
            }
            if (held.def.model == PM.TCarrier)
            {
                int inC = world.CountFish(FC.Bucket, held.id);
                targetName =
                    "Critter carrier: " + (inC == 0 ? "empty"
                        : inC == 1 ? world.FishIn(FC.Bucket, held.id)[0].a.sp.name
                        : inC + " animals");
                if (aimTank == null && inC > 0)
                {
                    extra = "[F] Let them out on the floor   ";
                    if (aimStation == null && In.Down(Key.F))
                    {
                        int id = held.id;
                        Cmd(w => w.B(TF.Cmd.Bucket).B(3).I(id).I(-1));
                        if (vm) vm.Kick(0.6f);
                    }
                }
            }
            if (CanInspect(held))
            {
                extra = "[F] Clean it in your hands   ";
                if (In.Down(Key.F)) { StartInspect(held); return false; }
            }
            // context actions with E
            PropRt aimTable = aimProp != null && aimProp.def.model == PM.CleanTable ? aimProp
                : aimProp != null ? Workshop.TableOf(world, aimProp)
                : null;
            if (reelHandled) { }
            else if (aimTable != null)
            {
                var occupant = Workshop.TableItem(world, aimTable);
                if (occupant != null) prompt = "The table is busy (" + Workshop.Name(occupant) + ")";
                else if (!Workshop.TableOk(held))
                    prompt = held.v.dirt == null ? "Only things that get dirty go in the gimbal" : "Too big for the table";
                else
                {
                    prompt = "[E] Clamp the " + Workshop.Name(held) + " in the gimbal";
                    if (In.Down(Key.E))
                    {
                        var rot = Quaternion.Euler(0, aimTable.T.eulerAngles.y + 180f, 0); // front faces the worker
                        var pos = Workshop.PivotFor(held, Workshop.HoldCentre(aimTable, held), rot);
                        int id = held.id;
                        Cmd(w => w.B(TF.Cmd.Place).I(id).V(pos).Q(rot).I(-1));
                        tableAutoFor = aimTable.id;
                        tableAutoT = 1.5f;
                        Sfx.Play(SfxId.Clack, 0.5f, 1.2f);
                    }
                }
            }
            else if (StockUpdate(held) || CareAtTank(held)) { }
            else if (aimStation != null && HeistAim(dt, true)) { }
            else if (aimStation != null)
            {
                prompt = "[E] " + StationPrompt(aimStation, held);
                if (In.Down(Key.E)) UseStation(aimStation, held);
                if (aimStation.kind == IK.StoreItem || aimStation.kind == IK.StoreFish || aimStation.kind == IK.RepairDesk
                    || aimStation.kind == IK.Radio)
                    prompt2 = StoreInfo(aimStation);
            }
            else if (aimTank != null && held.def.cat == ItemCat.Equipment)
            {
                bool pondT = aimTank.v.spec.Pond;
                prompt = held.def.pond != pondT
                    ? (pondT ? "Ponds need pond gear (Pond Box Filter, Pond Aerator)" : held.def.name + " is for garden ponds")
                    : held.def.land != aimTank.Land
                        ? (aimTank.Land ? "Terrariums need heat lamps, UV lights and misting systems"
                            : held.def.name + " is for terrariums")
                    : aimTank.Dry && held.def.equip == EquipType.AirPump ? "A pool pump needs a pool: that's for vivariums"
                    : "[E] Install " + held.def.name + (aimTank.Land
                        ? held.def.equip == EquipType.Filter || held.def.equip == EquipType.AirPump
                            ? " behind the " + TankWord(aimTank).ToLowerInvariant()
                            : " on the lid"
                        : pondT ? " at the pond"
                        : " in tank");
                if (In.Down(Key.E)) { int id = held.id, tid = aimTank.id; Cmd(w => w.B(TF.Cmd.Install).I(id).I(tid)); }
            }
            else if (aimTank != null && held.def.substrate >= 0 && !aimTank.v.spec.Pond)
            {
                if (FloorArt.IsLand(held.def.substrate) != aimTank.Land)
                    prompt = aimTank.Land ? "Aquarium gravel: a terrarium wants soil, sand or moss" : held.def.name + " is for terrariums";
                else if (aimTank.gravelOut >= 0.99f)
                {
                    prompt = "[E] Pour in the " + held.def.name;
                    if (In.Down(Key.E))
                    {
                        int id = held.id, tid = aimTank.id;
                        Cmd(w => w.B(TF.Cmd.Pour).I(id).I(tid));
                        if (vm) vm.Kick(0.4f);
                    }
                }
                else prompt = aimTank.gravelOut > 0 ? "Scoop out the rest of the old floor first"
                    : "Drain it and scoop the old floor out first (empty hands, hold E)";
            }
            else if (aimTank != null && held.def.backdrop >= 0 && !aimTank.v.spec.Pond)
            {
                bool mine = world.locId == 0 && aimTank.shop, order = Meta.I.job != null && Meta.I.job.Setup;
                int has = aimTank.v.spec.background;
                if (held.def.backdrop > 0 && BackArt.IsLand(held.def.backdrop) != aimTank.Land)
                    prompt = held.def.name + (aimTank.Land ? " is for aquariums" : " is for terrariums");
                else prompt = !mine && !order ? "Backdrops go into your own tanks"
                    : has == held.def.backdrop
                        ? (has == 0 ? "This tank has no backdrop" : "This tank has that backdrop already")
                    : held.def.backdrop == 0 ? "[E] Take down the " + BackArt.Get(has).name : "[E] Put up the " + held.def.name;
                if (mine && has > 0 && has != held.def.backdrop) extra = "Up now: " + BackArt.Get(has).name + " (you get it back)\n";
                if ((mine || order) && has != held.def.backdrop && In.Down(Key.E))
                {
                    int id = held.id, tid = aimTank.id;
                    Cmd(w => w.B(TF.Cmd.Backdrop).I(id).I(tid));
                    if (vm) vm.Kick(0.5f);
                }
            }
            else if (aimTank != null && held.def.model == PM.TCarrier) CarrierAtTank(held);
            else if (aimTank != null && ItemDB.IsBag(held.def.model))
            {
                bool crit = held.def.model == PM.CritterBox;
                prompt = crit
                    ? aimTank.Land || aimTank.level < 0.05f ? "[E] Let them out in here" : "They can't swim! Take them to a terrarium"
                    : aimTank.Viv
                        ? aimTank.level < 0.35f ? "The pool needs water first" : "[E] Release the fish into the pool"
                    : aimTank.Land ? "No water in there: fish go into an aquarium"
                    : "[E] Release fish into tank";
                if (In.Down(Key.E))
                {
                    int id = held.id, tid = aimTank.id;
                    Cmd(w => w.B(TF.Cmd.BagRelease).I(id).I(tid));
                }
            }
            else if (aimTank != null && held.def.model == PM.Bucket)
            {
                // the bucket at a tank: scoop water out of it, or pour the bucket (water and fish) in
                bool canScoop = bucketPct < 100 && aimTank.level >= 0.08f, canPour = bucketPct >= 2 || bucketFish > 0;
                if (aimTank.Dry) { canScoop = canPour = false; prompt = "A terrarium: no water in, no water out"; }
                else prompt = canScoop && canPour ? "[E] Scoop water   [F] Pour it in"
                    : canScoop ? "[E] Scoop water into the bucket"
                    : canPour
                        ? aimTank.Viv ? "[F] Pour the bucket into the pool" : "[F] Pour the bucket in"
                    : aimTank.Viv ? "The pool is empty: fill it with the hose"
                    : "The tank is empty: fill it with the hose";
                if (canPour && bucketFish > 0) prompt += " (with the " + bucketFish + " fish)";
                int id = held.id, tid = aimTank.id;
                if (canScoop && In.Down(Key.E))
                {
                    Cmd(w => w.B(TF.Cmd.Bucket).B(0).I(id).I(tid));
                    if (vm) vm.Kick(0.4f);
                }
                else if (canPour && In.Down(Key.F))
                {
                    Cmd(w => w.B(TF.Cmd.Bucket).B(1).I(id).I(tid));
                    if (vm) vm.Kick(0.6f);
                }
            }
            if (held.def.model == PM.Bucket && aimTank == null && aimStation == null && aimTable == null
                && (bucketPct >= 2 || bucketFish > 0) && In.Down(Key.F))
            {
                int id = held.id;
                Cmd(w => w.B(TF.Cmd.Bucket).B(3).I(id).I(-1));
                if (vm) vm.Kick(0.6f);
            }
            if (isPackage && In.Down(Key.F))
            {
                int id = held.id;
                float y = np.yaw;
                Cmd(w => w.B(TF.Cmd.Open).I(id).F(y));
            }
            if (held.def.model == PM.TableCase && In.Down(Key.F))
            {
                // on the floor where you look (if close), else a step in front of you
                var at = transform.position + Quaternion.Euler(0, np.yaw, 0) * new Vector3(0, 0, 1.1f);
                if (hitN && hn.normal.y > 0.9f && hn.distance < 2.6f && world.PropAt(hn.collider) == null
                    && world.TankOf(hn.collider) == null && hn.point.y < transform.position.y + 0.2f)
                    at = hn.point;
                at.y = transform.position.y;
                int id = held.id;
                float y = np.yaw;
                Cmd(w => w.B(TF.Cmd.Unfold).I(id).V(at).F(y));
            }
            // placement target (ignores glass so you can place inside tanks)
            bool canPlace = false;
            Vector3 pp = Vector3.zero;
            int ptank = -1;
            if (hitN && hn.normal.y > 0.55f && hn.distance < 3.2f)
            {
                var col = hn.collider;
                var t = world.TankOf(col);
                var pr = world.PropAt(col);
                if (pr != null && pr.tank >= 0) ptank = pr.tank;
                else if (t != null && col == t.v.substrateCol) ptank = t.id;
                if (pr != held) { canPlace = true; pp = hn.point; }
                if (ptank < 0 && t != null && col != t.v.substrateCol) canPlace = false; // no placing on tank frames
            }
            var prot = Quaternion.Euler(0, np.yaw + np.holdYaw + Carry.Turn(held), 0);
            // the decorate view: a decoration aimed into a tank floats there, the glass fades, the view zooms in
            TankRt dtank = null;
            bool onBed = hitN && ptank >= 0 && world.tanks.TryGetValue(ptank, out var bedTank) && hn.collider == bedTank.v.substrateCol;
            if (!onBed && aimStation == null
                && ScapeBed(held, ptank >= 0 && world.tanks.TryGetValue(ptank, out var scTank) ? scTank : aimTank, ref pp))
            {
                onBed = canPlace = true;
                if (ptank < 0) ptank = aimTank.id;
            }
            bool deco = canPlace && ptank >= 0 && Decorates(held) && aimStation == null && world.tanks.TryGetValue(ptank, out dtank);
            DecorateAim(deco, dtank, deco && onBed, held, ref pp, ref prot);
            if (world.locId == 0 && In.Down(Key.V))
            {
                GridOn = !GridOn;
                HUD.Toast(GridOn ? "Floor grid on [V]" : "Floor grid off [V]", ToastKind.Info);
            }
            bool snapped = canPlace && ptank < 0 && GridSnap(ref pp, ref prot, hn);
            marker.gameObject.SetActive(canPlace && !deco);
            if (canPlace)
            {
                marker.position = pp + Vector3.up * 0.01f;
                marker.rotation = snapped ? prot : Quaternion.identity;
            }
            if (deco)
            {
                prompt = decoSnap ? "[LMB] Fits like it grew there" : "[LMB] Set it down here";
                if (!decoSnap && decoSet >= 0)
                    extra = Scapes.PartText(held.def.model) + (Scapes.Partner(world, dtank, held) ? ": hold it next to its neighbour" : "")
                        + "   " + extra;
                prompt2 = extra + "[Q/R] or [Scroll] Turn it   [G] Drop";
            }
            else
            {
                if (string.IsNullOrEmpty(prompt)) prompt = canPlace
                    ? (ptank >= 0 ? "[LMB] Place in tank" : snapped ? "[LMB] Place (on the grid)" : "[LMB] Place")
                    : "";
                prompt2 = extra + "[RMB] Throw   [Q/R] Rotate   [G] Drop" + (world.locId == 0
                    ? (GridOn ? "   [V] Grid off" : "   [V] Grid on")
                    : "");
            }
            if (In.LMBDown && canPlace)
            {
                int id = held.id;
                Cmd(w => w.B(TF.Cmd.Place).I(id).V(pp).Q(prot).I(ptank));
            }
            else if (In.RMBDown && !deco)
            {
                int id = held.id;
                var cam = PlayerController.Cam.transform;
                var v = cam.forward * 8.5f + Vector3.up * 1.5f;
                var from = held.T.position;
                Cmd(w => w.B(TF.Cmd.Throw).I(id).V(from).V(v));
                if (vm) vm.Kick(0.6f);
            }
            return false;
        }

        float scoopT;

        /// <summary>The old gravel in this tank may come out now (mirrors the server's GravelBlock, minus the toasts).</summary>
        bool GravelScoopable(TankRt t)
        {
            if (t.v.spec.Pond || t.gravelOut >= 1f || t.level > 0.08f) return false;
            var world = World.I;
            bool allowed = (world.locId == 0 && t.shop) || (Meta.I.job != null && Meta.I.job.Has(Task.GravelSwap));
            if (!allowed) return false;
            // in the shop only once the tank is empty of fish, so a drained display tank doesn't nag
            return world.CountAlive(t.id) == 0;
        }

        void NpcGag(Npc n, NpcHit kind) { int id = n.id; Cmd(w => w.B(TF.Cmd.NpcGag).I(id).B((byte)kind)); }
        Vector3 origin() => PlayerController.Cam != null ? PlayerController.Cam.transform.position : transform.position;

        string NpcName(int id) => World.I != null && World.I.npcs.TryGetValue(id, out var n) ? n.npcName : "";

        string StationPrompt(Interact st, PropRt held)
        {
            var world = World.I;
            switch (st.kind)
            {
                case IK.Van:
                    if (world.locId == 0 && held != null)
                        return "Stash the " + (held.def.id == ItemDB.CustomTank ? "custom tank" : Workshop.Name(held)) + " in the van";
                    if (world.locId == 0)
                        return Meta.I.job != null
                            ? "Drive to: " + Meta.I.job.title
                                + (world.vanCargoCount > 0 ? " (" + world.vanCargoCount + " in the back)" : "")
                            : world.vanCargoCount > 0 ? "Unload the van (" + world.vanCargoCount + ")"
                            : "Van (accept a job on your phone first)";
                    if (Meta.I.job != null && Meta.I.job.Night)
                    {
                        if (held != null && held.def.model == PM.Bucket)
                        {
                            int nb = world.CountFish(FC.Bucket, held.id);
                            return "Stow the bucket on the van" + (nb > 0 ? " (" + nb + " fish)" : "");
                        }
                        int loot = 0;
                        foreach (var f in world.fish.Values) if (World.IsLoot(f)) loot++;
                        return loot > 0 ? "Drive off into the night with the loot (" + loot + " fish)" : "Drive off (empty-handed)";
                    }
                    if (held != null && held.def.model == PM.CleanTable) return "Fold the table up first (hold [F])";
                    if (held != null && held.def.model != PM.Bucket) return "Put the " + Workshop.Name(held) + " in the van";
                    if (!string.IsNullOrEmpty(world.jobOut)) return "Put back first: " + world.jobOut;
                    return "Finish job & drive home (" + Mathf.RoundToInt(world.JobCompletion() * 100) + "% done)";
                case IK.SellBin:
                    if (held != null) return "Sell " + held.def.name + " for $" + SellPrice(held);
                    return "Sell bin (hold an item, or E with fish in the net)";
                case IK.Trash: return held != null ? "Trash " + held.def.name : "Trash can";
                case IK.Bench:
                    if (world.bench.prop >= 0 && world.props.TryGetValue(world.bench.prop, out var onb))
                        return held != null ? "The bench is busy (" + onb.def.name + ")" : "Work on the " + onb.def.name;
                    if (held != null && held.def.cat == ItemCat.Equipment)
                        return (held.broken ? "Take the " + held.def.name + " apart and fix it"
                            : "Service the " + held.def.name + " (take it apart, clean it)") + " (Spare Parts Kits: " + Meta.I.supplies[1]
                            + ")";
                    return "Repair bench: bring broken equipment and take it apart here";
                case IK.Lift: return ParkView.LiftPrompt(st.id);
                case IK.Computer: return "Use shop PC";
                case IK.StoreItem:
                case IK.StoreFish: return TownView.BuyPrompt(st.id, held);
                case IK.RepairDesk: return "Buy a Spare Parts Kit ($" + World.KitPrice + ")";
                case IK.TankCounter: return Meta.I.orderSpec != -1 ? "Check on your custom tank" : "Design a custom tank";
                case IK.Customer: return "Talk";
                case IK.Radio: return !Radio.On ? "Switch the radio on" : "Next song";
                case IK.Bed: return "Sleep (next day)";
                case IK.LightSwitch: return world.lightsOff ? "Switch the lights on" : "Switch the lights off (show off the tank LEDs)";
                case IK.Boat:
                    {
                        ulong d = world.night.boatDriver[Mathf.Clamp(st.id, 0, NightState.Boats - 1)];
                        if (d != World.NoOne) return "Someone's driving this one";
                        return held != null ? "Put down the " + held.def.name + " first" : "Hop in the jet boat";
                    }
                case IK.Shelf:
                    {
                        bool sale = st.id == 0;
                        if (held == null)
                            return sale ? "Gear for sale: put clean, working gear or decor here and shoppers buy it"
                                : "Storage shelf: hold something and press E to put it here";
                        if (!Workshop.Shelvable(held)) return "That doesn't go on a shelf";
                        if (!sale) return "Put the " + Workshop.Name(held) + " on the shelf";
                        int sp = Workshop.ShelfPrice(held);
                        return sp > 0 ? "Put the " + Workshop.Name(held) + " up for sale ($" + sp + ")"
                            : "Put it on the shelf (" + (held.broken ? "broken: won't sell" : "won't sell") + ")";
                    }
                case IK.DecoTable:
                    {
                        if (held != null)
                            return Workshop.Gluable(held) ? "Put it on the mat with [LMB] (Q/R turn it), then glue with empty hands"
                                : "Only decor, stones, plants and junk can be glued";
                        var pcs = Workshop.DecoPieces(world);
                        if (pcs.Count < 2) return "Decor Studio: arrange 2+ decorations or stones on the mat, then glue them into one";
                        return "Glue the " + pcs.Count + " pieces together";
                    }
                default: return st.Prompt;
            }
        }

        static int SellPrice(PropRt held)
        {
            if (held.def.cat == ItemCat.Equipment) return held.broken ? Mathf.Max(5, held.def.price / 10) : held.def.price * 6 / 10;
            if (held.def.cat == ItemCat.Decor || held.def.cat == ItemCat.Plant) return Workshop.Value(held) / 2;
            if (held.def.model == PM.TableCase || Shelves.IsBox(held.def.model)) return held.def.price / 2;
            if (held.def.cat == ItemCat.Care) return Mathf.Max(1, Workshop.Value(held) / 2);
            if (ItemDB.IsBag(held.def.model)) return FishDB.Get(held.content).price * Mathf.Max(1, held.count) / 2;
            return 1;
        }

        /// <summary>Second prompt line in the town stores (price, level, what happens).</summary>
        string StoreInfo(Interact st)
        {
            switch (st.kind)
            {
                case IK.StoreItem:
                case IK.StoreFish: return TownView.BuyInfo(st.id);
                case IK.Radio:
                    return Radio.HasSong
                        ? "On air: " + Radio.Song.title + " by " + Radio.Song.artist + " · stations on your phone, [M] = off"
                        : "";
                case IK.RepairDesk: return "You have " + Meta.I.supplies[1] + ". Fix broken gear yourself at your shop's repair bench";
                case IK.TankCounter:
                    if (Meta.I.orderSpec != -1)
                        return "Building: " + ItemDB.CustomName(Meta.I.orderSpec) + " (" + Mathf.CeilToInt(World.I.OrderLeftNow)
                            + " s left)";
                    return "Pick the size, frame, stand and backdrop. Built while you wait";
            }
            return "";
        }

        void UseStation(Interact st, PropRt held)
        {
            switch (st.kind)
            {
                case IK.Lift:
                {
                    byte li = (byte)(st.id >> 2), lu = ParkView.LiftWant(st.id);
                    Cmd(w => w.B(TF.Cmd.Lift).B(li).B(lu));
                    Sfx.Play(SfxId.Click, 0.6f);
                    return;
                }
                case IK.Radio:
                    if (!Radio.On) Radio.On = true; else Radio.Send(Radio.CmdNext);
                    if (vm) vm.Kick(0.3f);
                    return;
                case IK.Computer: Phone.Open(); return;
                case IK.StoreItem:
                case IK.StoreFish:
                {
                    int sid = st.id;
                    Cmd(w => w.B(TF.Cmd.StoreBuy).I(sid));
                    if (vm) vm.Grab();
                    return;
                }
                case IK.TankCounter: TankBuilderUI.Open(); return;
                case IK.Shelf:
                    if (held != null && Workshop.Shelvable(held))
                    {
                        int hid = held.id, sh = st.id;
                        var at = aimPoint;
                        Cmd(w => w.B(TF.Cmd.Shelve).I(hid).I(sh).V(at));
                        if (vm) vm.Kick(0.3f);
                    }
                    else if (held == null)
                        HUD.Toast(st.id == 0 ? "Hold a clean, working item and press E to put it up for sale."
                            : "Hold something and press E to store it here.", ToastKind.Info);
                    return;
                case IK.Bench:
                    if (World.I.bench.prop >= 0 && World.I.props.ContainsKey(World.I.bench.prop))
                    {
                        if (held == null) StartBench();
                        else HUD.Toast("The bench is busy: put that down and finish the job on it first.", ToastKind.Info);
                    }
                    else if (held != null && held.def.cat == ItemCat.Equipment)
                    {
                        int hid = held.id;
                        Cmd(w => w.B(TF.Cmd.Bench).B(0).I(hid).F(0));
                        benchAutoT = 1.5f;
                        if (vm) vm.Kick(0.3f);
                    }
                    else HUD.Toast("Bring broken (or grubby) equipment here and press [E] to take it apart.", ToastKind.Info);
                    return;
            }
            byte k = (byte)st.kind;
            int id = st.id;
            Cmd(w => w.B(TF.Cmd.Interact).B(k).I(id));
        }

        /// <summary>[H]: hand up (and down again). The clap itself comes as soon as another hand is up near by: FiveUpdate.</summary>
        void HandUp()
        {
            if (np.fiveT >= 0f || !HighFive.Can(np)) return;
            if (np.emote == 3) { HandDown(); return; }
            np.emote = 3;
            emoteT = HighFive.Wait;
            dancing = false;
            Sfx.Play(SfxId.Whoosh, 0.2f, 1.7f);
            if (HighFive.Waiting(np) == null) HUD.Toast("Hand up! Now somebody near you has to press [H] too.", ToastKind.Info);
        }

        /// <summary>The hand has done its job (or [H] again).</summary>
        public void HandDown()
        {
            if (np != null && np.emote == 3) { np.emote = 0; emoteT = 0; }
        }

        float fiveAsk;
        void FiveUpdate()
        {
            if (np.fiveT >= 0f) { prompt = prompt2 = targetName = ""; return; } // (nothing in front of the two hands)
            var o = HighFive.Waiting(np);
            if (o == null) return;
            // two hands up near each other: whoever sees it says so (both may, the server claps once)
            if (np.emote == 3)
            {
                if (Time.time > fiveAsk)
                {
                    fiveAsk = Time.time + 0.4f;
                    ulong id = o.OwnerClientId;
                    Cmd(w => w.B(TF.Cmd.HighFive).U(id));
                }
            }
            else if (HighFive.Can(np))
                prompt = "[H] High five " + o.PlayerName + "!" + (aimPlayer != null || prompt.Length == 0 ? "" : "   " + prompt);
        }

        static string Lines(string a, string b) => a.Length == 0 ? b : b.Length == 0 ? a : a + "\n" + b;
        /// <summary>The tank whose stats the HUD's tank card shows this frame (null = none).</summary>
        public TankRt cardTank;

        /// <summary>Shows <paramref name="t"/> on the HUD tank card; returns a hint line for the prompt (usually empty).</summary>
        string TankInfo(TankRt t)
        {
            cardTank = t;
            if (t.v.spec.Pond && t.level < 0.2f && !t.v.LocalInPond) return "Drained: climb in to scrub the walls (steps in the corner)";
            return "";
        }

        // ================================================================== NET
        bool NetUpdate(Vector3 origin, Vector3 dir, float dt, bool reelHandled)
        {
            var world = World.I;
            int inNet = world.CountFish(FC.Net, (int)NetBoot.LocalId);
            int pocket = world.CountFish(FC.Pocket, (int)NetBoot.LocalId);
            int cap = World.NetCapacity();
            prompt2 = "Net: " + inNet + "/" + cap + "   Pocket: " + pocket + "   [F] Pocket   [G] Drop";
            if (reelHandled) return false;
            bool aimBucket = aimProp != null && ItemDB.IsBucket(aimProp.def.model);
            bool aimSell = aimStation != null && aimStation.kind == IK.SellBin;
            bool canDip = aimTank != null && (aimTank.Land || aimTank.level > 0.12f)
                && Mathf.Min(Vector3.Distance(origin, aimTank.v.transform.position), aimTank.v.DistTo(origin) + 1.2f) < 3.4f;

            // ---- the net is in the water: chase fish with the mouse
            if (netIn)
            {
                if (!In.LMB || netTank == null || netTank.v == null || !netTank.Land && netTank.level < 0.08f
                    || Mathf.Min(Vector3.Distance(origin, netTank.v.transform.position), netTank.v.DistTo(origin) + 1.2f) > 4.6f)
                    LiftNet();
                else
                {
                    NetDrive(origin, dt);
                    targetName = TankWord(netTank);
                    prompt = inNet >= cap ? "Net is full! Release LMB to lift it out"
                        : netTank.Land ? "Move the mouse to sweep the net over them   [Scroll] depth"
                        : "Move the mouse to sweep the net through the fish   [Scroll] depth";
                    prompt2 = Lines(TankInfo(netTank), prompt2);
                    return true;
                }
            }

            if (aimTank != null)
            {
                targetName = TankWord(aimTank);
                prompt = (canDip
                    ? aimTank.Land ? "[Hold LMB] Reach in with the net" : "[Hold LMB] Dip the net in"
                    : aimTank.Land ? "Step closer to the " + TankWord(aimTank).ToLowerInvariant()
                    : aimTank.level <= 0.12f ? "No water to fish in"
                    : "Step closer to the tank") + (inNet > 0
                        ? aimTank.Land ? "   [E] Let them out in here" : "   [E] Release into tank"
                        : "");
                prompt2 = Lines(TankInfo(aimTank), prompt2);
            }
            else if (aimBucket && aimProp.def.model == PM.TCarrier)
            {
                targetName = "Critter carrier (" + world.CountFish(FC.Bucket, aimProp.id) + ")";
                prompt = (inNet > 0 ? "[E] Put them in the carrier   " : "") + "[RMB] Scoop one out";
                prompt2 = Lines(CarrierText(aimProp), prompt2);
            }
            else if (aimBucket)
            {
                int bp = World.BucketPct(aimProp);
                targetName = "Fish bucket (" + world.CountFish(FC.Bucket, aimProp.id) + ")"
                    + (bp < World.BucketLow ? " - no water!" : " " + bp + "%");
                prompt = (inNet > 0
                    ? (bp < World.BucketLow ? "Bucket is empty: fill it with water first   " : "[E] Put fish in bucket   ")
                    : "") + "[RMB] Scoop fish out";
            }
            else if (aimSell) { targetName = "Sell bin"; prompt = inNet > 0 ? "[E] Sell netted fish" : "Sell bin"; }
            else if (aimPlayer != null && aimPlayer != np)
            {
                targetName = aimPlayer.PlayerName;
                prompt = inNet > 0 ? "[LMB] FISH SLAP" : "Fish in net needed for a slap";
            }
            else if (aimNpc != null)
            {
                targetName = aimNpc.npcName;
                prompt = inNet > 0 ? "[LMB] FISH SLAP (they won't like it)" : "";
            }
            else
            {
                // floor fish?
                foreach (var f in world.fish.Values)
                    if (f.c == FC.Floor && Vector3.Distance(f.v.transform.position, aimPoint) < 0.5f)
                    {
                        targetName = f.a.sp.name + (f.a.sp.critter != null ? " (on the run!)" : " (on the floor!)");
                        prompt = "[LMB] Catch";
                        break;
                    }
                if (prompt == "" && pocket > 0) prompt = "[RMB] Take fish out of pocket";
            }
            if (In.LMBDown && canDip) { DipNet(aimTank, origin, dir); return true; }
            if (In.LMBDown && netCd <= 0 && aimTank == null)
            {
                netCd = Meta.I.ToolTier(ToolId.Net) >= 2 ? 0.32f : 0.45f;
                if (vm) vm.Swing();
                var cam = PlayerController.Cam.transform;
                if (aimPlayer != null && aimPlayer != np && inNet > 0)
                {
                    ulong id = aimPlayer.OwnerClientId;
                    Cmd(w => w.B(TF.Cmd.NetSlap).U(id));
                }
                else if (aimNpc != null && inNet > 0 && Vector3.Distance(cam.position, aimNpc.transform.position) < 2.8f)
                    NpcGag(aimNpc, NpcHit.FishSlap);
                else
                {
                    int tid = -1;
                    var o = cam.position;
                    var d = cam.forward;
                    var hp = aimPoint;
                    Cmd(w => w.B(TF.Cmd.NetSwing).V(o).V(d).I(tid).V(hp));
                    Sfx.Play(SfxId.Whoosh, 0.35f, Random.Range(1.1f, 1.3f));
                }
            }
            if (In.Down(Key.E) && inNet > 0)
            {
                if (aimBucket)
                {
                    int id = aimProp.id;
                    var p = aimPoint;
                    Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(id).V(p));
                }
                else if (aimTank != null)
                {
                    int id = aimTank.id;
                    var p = aimPoint;
                    Cmd(w => w.B(TF.Cmd.NetRelease).B(1).I(id).V(p));
                }
                else if (aimSell) { var p = aimPoint; Cmd(w => w.B(TF.Cmd.NetRelease).B(2).I(0).V(p)); }
            }
            if (In.RMBDown)
            {
                if (aimBucket) { int id = aimProp.id; Cmd(w => w.B(TF.Cmd.NetScoop).I(id)); }
                else if (pocket > 0) Cmd(w => w.B(TF.Cmd.NetFromPocket));
            }
            if (In.Down(Key.F) && inNet > 0)
            {
                Cmd(w => w.B(TF.Cmd.NetPocket));
                if (vm) vm.Kick(0.5f);
            }
            return false;
        }

        static bool RayBox(Vector3 o, Vector3 d, Bounds b, out float t0, out float t1)
        {
            t0 = 0;
            t1 = 1e6f;
            for (int i = 0; i < 3; i++)
            {
                float oi = o[i], di = d[i], mn = b.min[i], mx = b.max[i];
                if (Mathf.Abs(di) < 1e-6f)
                {
                    if (oi < mn || oi > mx) return false;
                    continue;
                }
                float a = (mn - oi) / di, c = (mx - oi) / di;
                if (a > c)
                {
                    var tmp = a;
                    a = c;
                    c = tmp;
                }
                t0 = Mathf.Max(t0, a);
                t1 = Mathf.Min(t1, c);
                if (t0 > t1) return false;
            }
            return true;
        }

        Bounds NetBounds(TankView tv)
        {
            var b = tv.SwimBoundsLocal;
            float r = wt != null ? wt.hoopR : 0.1f;
            // sideways the hoop stays a little off the glass; down it skims the gravel, so bottom dwellers can be netted
            var mn = b.min;
            var mx = b.max;
            mn.x += r * 0.5f;
            mx.x -= r * 0.5f;
            mn.z += r * 0.5f;
            mx.z -= r * 0.5f;
            mn.y = tv.baseY + 0.012f;
            mx.y -= 0.02f;
            if (mx.x < mn.x) mn.x = mx.x = b.center.x;
            if (mx.z < mn.z) mn.z = mx.z = b.center.z;
            if (mx.y < mn.y) mx.y = mn.y;
            b.SetMinMax(mn, mx);
            return b;
        }

        Vector3 NetTarget(TankView tv, Vector3 origin, Vector3 dir)
        {
            var b = NetBounds(tv);
            var lo = tv.WorldToLocal(origin);
            var ld = tv.transform.InverseTransformDirection(dir);
            Vector3 t;
            if (RayBox(lo, ld, b, out float t0, out float t1)) t = lo + ld * Mathf.Lerp(t0, t1, netDepth);
            else t = b.ClosestPoint(lo + ld * Vector3.Distance(lo, b.center));
            return tv.LocalToWorld(b.ClosestPoint(t));
        }

        /// <summary>A terrarium: its animals sit on the floor, a branch or a pane, so the hoop goes to the depth of the one you aim
        /// at.</summary>
        Vector3 NetOver(TankRt t, Vector3 origin, Vector3 dir)
        {
            float best = 0.16f;
            Vector3 at = Vector3.zero;
            bool any = false;
            dir.Normalize();
            foreach (var f in World.I.fish.Values)
            {
                if (f.c != FC.Tank || f.cid != t.id || f.v == null) continue;
                var p = f.v.transform.position;
                float along = Vector3.Dot(p - origin, dir);
                if (along < 0.1f) continue;
                float off = Vector3.Distance(p, origin + dir * along);
                if (off >= best) continue;
                best = off;
                any = true;
                at = origin + dir * along;
            }
            return any ? t.v.LocalToWorld(NetBounds(t.v).ClosestPoint(t.v.WorldToLocal(at))) : NetTarget(t.v, origin, dir);
        }

        void DipNet(TankRt t, Vector3 origin, Vector3 dir)
        {
            // follows the aim down to what you look at (gravel, back glass)
            netIn = true;
            netTank = t;
            netDepth = 0.8f;
            EnsureWorldTool(ToolId.Net);
            wt.Show(true);
            var target = NetTarget(t.v, origin, dir);
            hoopPos = new Vector3(target.x, t.v.WaterTopWorld - 0.04f, target.z);
            hoopVel = Vector3.down * 0.5f;
            var toTank = t.v.transform.position - origin;
            toTank.y = 0;
            sweepDir = toTank.sqrMagnitude > 1e-4f ? toTank.normalized : Vector3.forward;
            // (the lid flips up by itself)
            if (t.Land)
            {
                hoopVel = Vector3.down * 0.3f;
                catchCd.Clear();
                return;
            }
            {
                var top = new Vector3(hoopPos.x, t.v.WaterTopWorld, hoopPos.z);
                Fx.Splash(top, Vector3.up, 12);
                Fx.Ring(top, 0.45f);
                Fx.Ring(top, 0.28f);
                Fx.Bubbles(hoopPos, 8);
            }
            Sfx.At(SfxId.Splash, hoopPos, 0.45f, 1.2f);
            catchCd.Clear();
        }

        void LiftNet()
        {
            if (!netIn) return;
            netIn = false;
            if (netTank != null && netTank.v != null && !netTank.Land)
            {
                var top = new Vector3(hoopPos.x, netTank.v.WaterTopWorld, hoopPos.z);
                Fx.Splash(top, Vector3.up, 14);
                Fx.Ring(top, 0.55f);
                Fx.Ring(top, 0.34f);
                Fx.Drip(top + Vector3.up * 0.2f, new Color(0.6f, 0.8f, 1f), 4);
                netDripT = 1.8f;
                Sfx.At(SfxId.Splash, top, 0.5f, 1.05f);
            }
            if (vm) vm.Kick(0.3f);
            netTank = null;
            HideWorldTool();
        }

        float netDripT;
        bool hoopWet;

        /// <summary>A net just lifted out drips for a moment.</summary>
        void NetDrips(float dt)
        {
            if (netDripT <= 0f) return;
            netDripT -= dt;
            if (tool != ToolId.Net || netIn || vm == null || vm.netBag == null) return;
            if (Random.value < dt * 16f * netDripT)
                Fx.Drip(vm.netBag.position + Vector3.down * 0.2f + Random.insideUnitSphere * 0.05f, new Color(0.72f, 0.9f, 1f, 0.95f), 1);
        }

        void NetDrive(Vector3 origin, float dt)
        {
            handMode = true;
            handMax = new Vector2(12f, 9f);
            var tv = netTank.v;
            var cam = PlayerController.Cam.transform;
            var sc = In.Scroll;
            if (sc > 0.1f) netDepth = Mathf.Clamp(netDepth - 0.1f, 0.05f, 1f);
            else if (sc < -0.1f) netDepth = Mathf.Clamp(netDepth + 0.1f, 0.05f, 1f);
            var target = netTank.Land ? NetOver(netTank, origin, HandDir(cam)) : NetTarget(tv, origin, HandDir(cam));
            int tier = Meta.I.ToolTier(ToolId.Net);
            float maxV = tier >= 2 ? 3.3f : 2.4f;
            var want = (target - hoopPos) * 12f;
            if (want.magnitude > maxV) want = want.normalized * maxV;
            hoopVel = Vector3.Lerp(hoopVel, want, 1 - Mathf.Exp(-12f * dt));
            hoopPos += hoopVel * dt;
            hoopPos = tv.LocalToWorld(NetBounds(tv).ClosestPoint(tv.WorldToLocal(hoopPos)));
            float spd = hoopVel.magnitude;
            if (netTank.Viv)
            {
                // in and out of the pool
                var hl = tv.WorldToLocal(hoopPos);
                bool wetNow = tv.Depth(hl.x, hl.z) > 0.01f && hl.y < tv.PoolTopLocal;
                var srf = tv.LocalToWorld(new Vector3(hl.x, tv.PoolTopLocal, hl.z));
                if (wetNow != hoopWet)
                {
                    hoopWet = wetNow;
                    Fx.Splash(srf, Vector3.up, 7);
                    Fx.Ring(srf, 0.22f);
                    Sfx.At(SfxId.Splash, srf, 0.25f, 1.5f);
                }
                else if (wetNow && spd > 0.15f && (ringT -= dt) <= 0f) { ringT = 0.15f; Fx.Ring(srf, 0.12f); }
            }
            if (spd > 0.12f) sweepDir = Vector3.Slerp(sweepDir, hoopVel / spd, 1 - Mathf.Exp(-9f * dt));
            var pd = WorldTool.PoleDir(tv, hoopPos, origin, out float len);
            EnsureWorldTool(ToolId.Net);
            wt.Show(true);
            wt.PosePole(hoopPos, Vector3.up, pd, sweepDir, len);
            wt.PoseArm(Shoulder(cam), pd);
            np.AimPoint = hoopPos; // fish flee from the net (server side threat)
            if (!netTank.Land && Random.value < dt * spd * 25f) Fx.Bubbles(hoopPos + Random.insideUnitSphere * 0.06f, 1);
            // the pole draws rings on the water
            ringT -= dt;
            float upTo = tv.WaterTopWorld - hoopPos.y;
            if (!netTank.Land && ringT <= 0f && spd > 0.15f && pd.y > 0.05f && upTo > 0f)
            {
                ringT = 0.15f;
                Fx.Ring(hoopPos + pd * (upTo / pd.y), 0.13f + 0.07f * Mathf.Min(2.5f, spd));
            }
            scrubIntensity = Mathf.Clamp01(spd / 2.5f);
            // anything inside the hoop while it moves gets scooped up
            if (spd < 0.18f && !netTank.Land) return; // (a gecko under the net is a gecko in the net)
            var world = World.I;
            float now = Time.time;
            foreach (var f in world.fish.Values)
            {
                if (f.c != FC.Tank || f.cid != netTank.id || f.v == null) continue;
                var fp = f.v.transform.position;
                float r = wt.hoopR + 0.03f + f.a.sp.length * 0.25f; // the mesh bag reaches a bit past the ring
                if ((fp - hoopPos).sqrMagnitude > r * r) continue;
                if (catchCd.TryGetValue(f.a.uid, out var until) && until > now) continue;
                catchCd[f.a.uid] = now + 0.35f;
                int uid = f.a.uid, tid = netTank.id;
                var hp = hoopPos;
                Cmd(w => w.B(TF.Cmd.NetCatch).I(uid).I(tid).V(hp));
            }
        }

        // ================================================================== SIPHON (drain only)
        bool SiphonUpdate(Vector3 origin, float dt, out bool alt)
        {
            alt = false;
            float rate = Meta.I.ToolTier(ToolId.Hose) >= 2 ? 2f : 1f;
            prompt2 = "Need water? Grab a FRESH or SALT hose from the trailer by the van";
            if (In.RMBDown)
                HUD.Toast("The siphon only drains. Fill tanks with the FRESH / SALT hoses on the water trailer!", ToastKind.Info);
            primeT -= dt;
            if (aimTank != null)
            {
                targetName = TankWord(aimTank);
                prompt2 = Lines(TankInfo(aimTank), prompt2);
                bool close = Vector3.Distance(origin, aimTank.v.transform.position) < 3.2f;
                if (aimTank.Dry) prompt = "A terrarium: nothing to drain in there";
                else if (aimTank.level <= 0.001f) prompt = "Tank is empty";
                else if (!close) prompt = "Step closer to the tank";
                else if (siphonFlow && siphonTank == aimTank) prompt = "Draining...   release LMB to pinch the hose";
                else prompt = "[LMB] Pump the bulb to start the siphon (" + Mathf.Min(pumps, 3) + "/3)";
                if (In.LMBDown && aimTank.level > 0.001f && close && !siphonFlow)
                {
                    if (siphonTank != aimTank) { pumps = 0; siphonTank = aimTank; }
                    pumps++;
                    primeT = 1.6f;
                    Sfx.Play(SfxId.Pump, 0.55f, 0.85f + pumps * 0.12f);
                    if (vm) vm.Pump();
                    if (pumps >= 3)
                    {
                        siphonFlow = true;
                        Sfx.Play(SfxId.Splash, 0.25f, 1.3f);
                        HUD.Toast("Siphon flowing! Keep LMB held to drain.", ToastKind.Info);
                    }
                }
            }
            if (siphonFlow
                && (!In.LMB || siphonTank == null || siphonTank.v == null || siphonTank.level <= 0.001f
                    || Vector3.Distance(origin, siphonTank.v.transform.position) > 4f))
            {
                siphonFlow = false;
                pumps = 0;
                if (siphonTank != null && siphonTank.level <= 0.001f) HUD.Toast("Tank drained.", ToastKind.Good);
            }
            if (!siphonFlow && primeT <= 0) pumps = 0;
            bool hooked = siphonTank != null && siphonTank.v != null && (siphonFlow || pumps > 0);
            if (vm != null) vm.FrontHose(!hooked);
            if (!hooked) return false;
            // J-tube hooked over the rim nearest to the player, outlet hose down to the floor
            var tv = siphonTank.v;
            var lp = tv.WorldToLocal(transform.position);
            float hx = tv.Inner.x * 0.5f - 0.06f, hz = tv.Inner.z * 0.5f - 0.05f;
            Vector3 at;
            if (Mathf.Abs(lp.z) / Mathf.Max(0.01f, tv.Inner.z) > Mathf.Abs(lp.x) / Mathf.Max(0.01f, tv.Inner.x))
                at = new Vector3(Mathf.Clamp(lp.x, -hx, hx), tv.baseY + 0.05f, Mathf.Sign(lp.z) * hz);
            else at = new Vector3(Mathf.Sign(lp.x) * hx, tv.baseY + 0.05f, Mathf.Clamp(lp.z, -hz, hz));
            float up = tv.glassBottom + tv.Inner.y + 0.02f - at.y;
            if (at.z < 0 && tv.backDirt != null)
                at.z = Mathf.Max(at.z, tv.BackZ(at.x, 0.04f, tv.baseY, tv.glassBottom + tv.Inner.y) + 0.04f); // in front of a sculpted wall
            if (tv.Viv)
            {
                at = tv.PoolDeep;
                at.x = Mathf.Lerp(at.x, Mathf.Clamp(lp.x, -hx, hx), 0.15f);
                at.y = tv.BedY(at.x, at.z) + 0.02f;
                up = tv.glassBottom + tv.Inner.y + 0.02f - at.y;
            }
            siphonAt = tv.LocalToWorld(at);
            var toUser = transform.position - siphonAt;
            toUser.y = 0;
            toUser = toUser.sqrMagnitude > 1e-4f ? toUser.normalized : Vector3.back;
            EnsureWorldTool(ToolId.Hose);
            wt.Show(true);
            wt.PosePole(siphonAt, Vector3.up, Vector3.up, -toUser, up);
            var floor = transform.position + (siphonAt - transform.position) * 0.4f;
            floor.y = transform.position.y + 0.02f;
            wt.Work(siphonFlow ? 1f : primeT > 1.25f ? 0.8f : 0f, dt);
            // the hose runs from the rim to the bulb in your hand (and on, behind you, to the floor)
            if (vm != null && vm.hoseIn != null)
            {
                vm.FrontHose(false);
                wt.PoseTailTo(vm.hoseIn.position, vm.hoseIn.forward, toUser);
            }
            else wt.PoseTail(floor, toUser);
            np.AimPoint = siphonAt;
            if (!siphonFlow) return true;
            waterTank = siphonTank.id;
            waterAcc -= dt * 0.09f * rate * Meta.I.HoseMul * VolMul(siphonTank);
            Fx.Suck(siphonAt + Vector3.up * 0.02f, Vector3.up, 0.12f, new Color(0.62f, 0.66f, 0.42f), new Color(0.86f, 0.93f, 0.9f),
                Random.value < dt * 24f ? 1 : 0);
            if (Random.value < dt * 9) Fx.Bubbles(siphonAt + Vector3.up * 0.05f, 1);
            ringT -= dt;
            if (ringT <= 0f && siphonTank.level > 0.08f)
            {
                ringT = 0.5f;
                Fx.Ring(new Vector3(siphonAt.x, tv.LocalToWorld(new Vector3(0, tv.FloatLocal, 0)).y, siphonAt.z), tv.Viv ? 0.12f : 0.24f);
            }
            if (Random.value < dt * 10) Fx.Splash(floor + toUser * 0.25f, Vector3.up, 2);
            return true;
        }

        /// <summary>Hoses and siphons move litres, not "tank fractions": a venue tank with forty cubic metres fills (and
        /// drains) slower than a living-room tank. Anything up to 4 m³ (every house job) is unchanged; ponds too.</summary>
        static float VolMul(TankRt t)
        {
            if (t == null || t.v == null || t.v.spec.Pond) return 1f;
            var s = t.v.spec.size;
            return 1f / Mathf.Max(1f, Mathf.Sqrt(s.x * s.y * s.z / 4f));
        }

        // ================================================================== TRAILER HOSE (fill)
        float fullHold, bucketFillT;
        bool CarryUpdate(int idx, float dt, out bool alt)
        {
            alt = false;
            if (!In.LMB) fullHold = 0;
            hoseType = idx == 1 ? Water.Salt : Water.Fresh;
            string wn = idx == 1 ? "<color=#60c0ff>SALT</color>" : "<color=#80ffc0>FRESH</color>";
            var hoses = Hoses.I;
            float len = hoses != null ? hoses.LengthOf(idx) : 0, max = hoses != null ? hoses.MaxLength : 30f;
            prompt2 = wn + " hose   " + Mathf.RoundToInt(len) + " / " + Mathf.RoundToInt(max) + " m   [G] Hang it back";
            if (aimTank != null)
            {
                targetName = TankWord(aimTank);
                bool full = aimTank.level >= 0.999f && !aimTank.v.spec.Pond;
                prompt = full ? "<color=#ff9a40>It's full! [LMB] would run it over the rim.</color>" : "[LMB] Fill with " + wn + " water";
                prompt2 = Lines(TankInfo(aimTank), prompt2);
                if (aimTank.Viv && full) { prompt = "The pool is full to the brim"; return false; }
                if (aimTank.Viv)
                    prompt = "[LMB] Fill the pool with " + wn + " water"
                        + (idx == 1 && !aimTank.v.spec.brack ? "  <color=#ffd27a>(it turns brackish)</color>" : "");
                if (aimTank.Dry)
                {
                    prompt = "A terrarium wants a drizzle, not a lake: take the spray bottle";
                    if (In.LMB) { SprayFx(7f); return true; }
                    return false;
                }
                if (waterTank != aimTank.id && waterTank >= 0) { waterAcc = 0; murkAcc = 0; }
                waterTank = aimTank.id;
                if (In.LMB)
                {
                    SprayFx(7f, aimTank.v);
                    // brim-full: half a second's grace (you see it's full), then it runs over the rim
                    fullHold = aimTank.level >= 0.999f ? fullHold + dt : 0f;
                    if (aimTank.level < 0.999f || (!aimTank.v.spec.Pond && fullHold > 0.5f))
                    {
                        waterAcc += dt * 0.14f * Meta.I.HoseMul * VolMul(aimTank);
                        murkAcc -= dt * 0.05f;
                        if (aimTank.level >= 0.999f && Random.value < dt * 10)
                        {
                            // over the top: a sheet of water down the front glass
                            var sz = aimTank.v.spec.size;
                            var rim = aimTank.v.transform.TransformPoint(new Vector3(Random.Range(-0.45f, 0.45f) * sz.x,
                                aimTank.v.glassBottom + sz.y, sz.z * 0.5f + 0.01f));
                            Fx.Drip(rim, new Color(0.6f, 0.85f, 1f, 0.8f), 3);
                            Fx.Splash(rim, aimTank.v.transform.forward + Vector3.down, 2);
                        }
                    }
                    return true;
                }
            }
            else if (aimProp != null && aimProp.def.model == PM.Bucket)
            {
                int bp = World.BucketPct(aimProp);
                targetName = "Fish bucket: " + (bp < 2 ? "empty" : bp + "% " + World.BucketType(aimProp).ToString().ToLower() + " water");
                prompt = bp >= 100 ? "The bucket is full" : "[LMB] Fill the bucket with " + wn + " water";
                if (In.LMB)
                {
                    SprayFx(7f);
                    bucketFillT += dt;
                    if (bucketFillT >= 0.2f)
                    {
                        bucketFillT = 0;
                        int id = aimProp.id, hi = idx;
                        Cmd(w => w.B(TF.Cmd.Bucket).B(2).I(id).I(hi));
                    }
                    if (Random.value < dt * 10)
                        Fx.Splash(aimProp.T.TransformPoint(new Vector3(0, PropView.BucketWaterY(bp / 100f), 0)), Vector3.up, 2);
                    return true;
                }
            }
            else if (aimPlayer != null && aimPlayer != np)
            {
                targetName = aimPlayer.PlayerName;
                prompt = "[LMB] Hose them down";
                if (In.LMB)
                {
                    SprayFx(7f);
                    if (gagCd <= 0)
                    {
                        gagCd = 0.4f;
                        ulong id = aimPlayer.OwnerClientId;
                        Cmd(w => w.B(TF.Cmd.Spray).U(id).F(0.8f));
                    }
                    return true;
                }
            }
            else if (aimNpc != null)
            {
                targetName = aimNpc.npcName;
                prompt = "[LMB] Hose them down (rude!)";
                if (In.LMB)
                {
                    SprayFx(7f);
                    if (gagCd <= 0) { gagCd = 0.4f; NpcGag(aimNpc, NpcHit.Spray); }
                    return true;
                }
            }
            else if (string.IsNullOrEmpty(prompt))
            {
                prompt = "Aim at a tank and hold [LMB] to fill it";
                if (In.LMB) { SprayFx(7f); return true; }
            }
            return false;
        }

        Jet jet;
        float jetHeld, jetLast = -1f, ringT;

        /// <summary>Water out of the nozzle in your hand: speed over 10 = the pressure washer's hard jet, else a hose. `into` = the
        /// tank it fills: the jet then goes over the rim and lands on the water.</summary>
        void SprayFx(float speed, TankView into = null)
        {
            var cam = PlayerController.Cam.transform;
            float dt = Time.deltaTime;
            bool hard = speed > 10f;
            Vector3 from = vm != null && vm.nozzle != null ? vm.nozzle.position : cam.position + cam.forward * 0.5f;
            if (jet == null) jet = Jet.Create(World.I != null ? World.I.root : null);
            jetHeld = Time.time - jetLast < 0.25f ? jetHeld + dt : 0f;
            jetLast = Time.time;
            SprayJet(jet, from, aimPoint, cam.position, speed, into, jetHeld, ref ringT, dt);
            var dir = (aimPoint - from).normalized;
            if (Random.value < dt * (hard ? 46f : 14f)) Fx.Spray(from + dir * 0.1f, dir * speed + Random.insideUnitSphere * 0.5f, 1);
        }

        /// <summary>The jet and what it does where it lands (also for the other players' nozzles).</summary>
        public static void SprayJet(Jet jet, Vector3 from, Vector3 to, Vector3 eye, float speed, TankView into, float held, ref float ringT,
            float dt)
        {
            bool hard = speed > 10f;
            float dist = Vector3.Distance(from, to);
            if (into != null && !into.spec.Pond && !into.Giant)
            {
                ToolFx.IntoTank(into, from, to, out var over, out var water);
                const float u = 0.6f; // the bend that makes the curve pass over the rim
                var b = (over - from * ((1 - u) * (1 - u)) - water * (u * u)) / (2f * u * (1 - u));
                jet.Set(from, b, water, 0.036f, 0.07f, 5f);
                ringT -= dt;
                if (ringT <= 0f) { ringT = 0.17f; Fx.Ring(water, Random.Range(0.22f, 0.36f)); }
                if (Random.value < dt * 26f) Fx.Splash(water + Vector3.up * 0.01f, Vector3.up, 1);
                if (Random.value < dt * 16f) Fx.Bubbles(water + Vector3.down * 0.05f + Random.insideUnitSphere * 0.05f, 1);
                return;
            }
            var mid = (from + to) * 0.5f + Vector3.up * (hard ? 0f : Mathf.Min(0.25f, dist * 0.06f));
            jet.Set(from, mid, to, hard ? 0.026f : 0.038f, hard ? 0.055f + dist * 0.03f : 0.075f, hard ? 9f : 5f);
            var d = (to - eye).normalized;
            if (Physics.Raycast(to - d * 0.3f, d, out var h, 0.45f, Layers.Aim, QueryTriggerInteraction.Ignore))
                ToolFx.Impact(h.point, h.normal, hard, held, dt, h.collider.GetComponent<DirtSurface>());
        }

        // ================================================================== CLEANING
        // sticky contact (see CleanUpdate)
        DirtSurface stickSurf;
        Collider stickCol;
        Vector3 stickPoint, stickNormal;
        int stickLayer;
        TankRt stickTank;
        float stickAt;
        Vector3 contactVel;
        bool scrubbedLast, spongeBoth;
        float engageLen;
        Vector3 leashPoint;
        const float PondReach = 2.0f; // hand tools on pond walls: the walls are below your waist, you bend down
        static bool ContactTool(ToolId t) => t == ToolId.Sponge || t == ToolId.Brush || t == ToolId.GravelVac;

        /// <summary>The ray meets this pane from inside the tank (over the rim, or standing in it).</summary>
        static bool FromInside(DirtSurface ds, Vector3 p, Vector3 dir) => Vector3.Dot(TankView.GlassOutward(ds, p), dir) > 0.02f;

        bool CleanUpdate(bool hitG, RaycastHit hg, bool hitN, RaycastHit hn, float dt, Vector3 origin, Vector3 dir)
        {
            int tier = Meta.I.ToolTier(tool);
            float tierMul = Meta.TierPower(tier) * Meta.I.CleanMul;
            DirtSurface surf = null;
            int layer = -1;
            Vector3 point = aimPoint, normal = -dir;
            float radius = 0.07f;
            int strength = 24;
            float maxDist = 2.6f;
            bool tooFar = false, wrongSide = false;
            TankRt tank = aimTank;
            switch (tool)
            {
                case ToolId.Sponge:
                    radius = tier >= 2 ? 0.1f : 0.08f;
                    strength = Mathf.RoundToInt(22 * tierMul);
                    maxDist = 1.45f;
                    if (hitG)
                    {
                        var ds = hg.collider.GetComponent<DirtSurface>();
                        var pr = World.I.PropAt(hg.collider);
                        bool ok = false;
                        if (ds != null && ds.layered)
                        {
                            var st = World.I.TankOf(hg.collider);
                            bool pw = st != null && st.v.spec.Pond;
                            // (over the rim you look at a pane's inside: the smudges are on the other side of the glass)
                            if (!pw && FromInside(ds, hg.point, dir)) wrongSide = true;
                            else
                            {
                                surf = ds;
                                layer = pw ? 0 : 1;
                                if (pw) maxDist = PondReach;
                                ok = true;
                            }
                        }
                        else if (pr != null && pr.v.dirt != null && (pr.tank < 0 || pr.slot >= 0))
                        {
                            surf = pr.v.dirt;
                            strength = Mathf.RoundToInt(strength * 0.8f);
                            ok = true;
                        }
                        if (ok && hg.distance > maxDist)
                        {
                            surf = null;
                            layer = -1;
                            tooFar = true;
                        }
                        if (surf != null) { point = hg.point; normal = hg.normal; }
                    }
                    break;
                case ToolId.Brush:
                    // long handle: reaches across a pond (and into a deep venue tank)
                    radius = 0.06f;
                    strength = Mathf.RoundToInt(22 * tierMul);
                    maxDist = aimTank != null && aimTank.v.spec.Pond ? 3.0f : 2.4f + (aimTank != null ? aimTank.v.DeepReach : 0f);
                    // algae on the pane in front of you comes first: only through clean glass do you get at what stands behind it
                    bool algae = hitG && hg.distance < maxDist && hg.collider.GetComponent<DirtSurface>() is DirtSurface gd && gd.layered
                        && gd.SampleAt(gd.ToLocal(hg.point), 0) > 40
                        && !(stickSurf != null && In.LMB && !stickSurf.layered);
                    if (hitN && !algae)
                    {
                        var pr = World.I.PropAt(hn.collider);
                        if (pr != null && pr.v.dirt != null)
                        {
                            if (hn.distance <= maxDist)
                            {
                                surf = pr.v.dirt;
                                point = hn.point;
                                normal = hn.normal;
                                if (pr.tank >= 0) World.I.tanks.TryGetValue(pr.tank, out tank);
                            }
                            else tooFar = true;
                        }
                    }
                    // a sculpted back wall grows algae like the glass it stands in front of
                    if (surf == null && hitN && !algae && World.I.TankOf(hn.collider) is TankRt bt && bt.v != null && bt.v.backDirt != null
                        && hn.collider.gameObject == bt.v.backDirt.gameObject)
                    {
                        if (hn.distance <= maxDist)
                        {
                            surf = bt.v.backDirt;
                            point = hn.point;
                            normal = hn.normal;
                            tank = bt;
                            radius = tier >= 3 ? 0.095f : tier == 2 ? 0.085f : 0.072f;
                            strength = Mathf.RoundToInt(26 * tierMul);
                        }
                        else tooFar = true;
                    }
                    if (surf == null && hitG)
                    {
                        PickGlass(origin, dir, 0, maxDist, out var gs, out var gp);
                        if (gs != null)
                        {
                            var outward = TankView.GlassOutward(gs, gp);
                            surf = gs;
                            layer = 0;
                            normal = -outward;
                            point = gp - outward * 0.013f;
                            // the inside of the glass is the brush's main job: a wide, firm stroke
                            radius = tier >= 3 ? 0.095f : tier == 2 ? 0.085f : 0.072f;
                            strength = Mathf.RoundToInt(26 * tierMul);
                            tank = World.I.TankOf(gs.GetComponent<Collider>());
                        }
                    }
                    break;
                case ToolId.GravelVac:
                    radius = tier >= 3 ? 0.11f : tier == 2 ? 0.09f : 0.07f;
                    strength = Mathf.RoundToInt(20 * tierMul);
                    maxDist = 2.4f + (aimTank != null && aimTank.v != null ? aimTank.v.DeepReach : 0f);
                    if (hitN)
                    {
                        var ds = hn.collider.GetComponent<DirtSurface>();
                        var t = World.I.TankOf(hn.collider);
                        if (ds != null && t != null && ds == t.v.gravel)
                        {
                            if (hn.distance <= maxDist)
                            {
                                surf = ds;
                                point = hn.point;
                                normal = Vector3.up;
                                tank = t;
                            }
                            else tooFar = true;
                        }
                    }
                    // rocks, plants and fish in the way: the vac works the gravel under them (it used to vanish)
                    if (surf == null && !tooFar && aimTank != null && aimTank.v.gravel != null)
                    {
                        var gc = aimTank.v.gravel.GetComponent<Collider>();
                        if (gc != null && gc.Raycast(new Ray(origin, dir), out var gh, maxDist))
                        {
                            surf = aimTank.v.gravel;
                            point = gh.point;
                            normal = Vector3.up;
                            tank = aimTank;
                        }
                    }
                    break;
                case ToolId.Washer:
                    radius = tier >= 2 ? 0.16f : 0.12f;
                    strength = Mathf.RoundToInt(30 * tierMul);
                    maxDist = 6.5f;
                    if (hitN && hn.distance < maxDist)
                    {
                        var pr = World.I.PropAt(hn.collider);
                        bool drainedTank = aimTank != null && aimTank.level < 0.15f;
                        var ds = hn.collider.GetComponent<DirtSurface>();
                        if (pr != null && pr.v.dirt != null && (pr.tank < 0 || drainedTank || pr.slot >= 0))
                        {
                            surf = pr.v.dirt;
                            point = hn.point;
                        }
                        else if (ds != null && drainedTank && aimTank != null && (ds == aimTank.v.gravel || ds == aimTank.v.backDirt))
                        {
                            surf = ds;
                            point = hn.point;
                        }
                    }
                    if (surf == null && hitG && hg.distance < maxDist)
                    {
                        var ds = hg.collider.GetComponent<DirtSurface>();
                        if (ds != null && ds.layered)
                        {
                            surf = ds;
                            point = hg.point;
                            layer = 1;
                            var t = World.I.TankOf(hg.collider);
                            if (t != null && (t.v.spec.Pond || t.level < 0.15f && ds.SampleAt(ds.ToLocal(point), 1) < 10)) layer = 0;
                            else if (FromInside(ds, point, dir))
                            {
                                if (t != null && t.level < 0.15f) layer = 0; else { surf = null; layer = -1; }
                            }
                        }
                    }
                    if (surf != null)
                    {
                        // close up: a tight, strong jet; far away: wide and weak
                        float k = Mathf.InverseLerp(0.6f, 6.5f, Vector3.Distance(origin, point));
                        radius *= Mathf.Lerp(0.65f, 1.6f, k);
                        strength = Mathf.RoundToInt(strength * Mathf.Lerp(1.5f, 0.35f, k));
                    }
                    washTank = OpenTop(origin, dir, maxDist, out washAt);
                    if (aimPlayer != null && aimPlayer != np && In.LMB && gagCd <= 0)
                    {
                        gagCd = 0.3f;
                        ulong id = aimPlayer.OwnerClientId;
                        Cmd(w => w.B(TF.Cmd.Spray).U(id).F(1.6f));
                    }
                    if (aimNpc != null && In.LMB && gagCd <= 0) { gagCd = 0.3f; NpcGag(aimNpc, NpcHit.Wash); }
                    break;
            }
            // sticky contact: while LMB keeps a contact tool on a surface, sweeping past its edge (or across a fish or a
            // plant in the way) keeps the tool on that surface, sliding along the edge, instead of dropping the stroke.
            // A stroke never hops onto another surface either (from the front pane onto a side pane, the gravel, a rock):
            // you let go of LMB to move on.
            if (ContactTool(tool) && In.LMB)
            {
                if ((surf == null || (stickSurf != null && surf != stickSurf)) && stickSurf != null && stickSurf.isActiveAndEnabled
                    && Time.time - stickAt < 0.75f)
                {
                    var ray = new Ray(origin, dir);
                    Vector3 p;
                    bool wall = stickTank != null && stickSurf == stickTank.v.backDirt;
                    if (wall)
                    {
                        // the rugged back wall: slide across its general plane, then feel for the rock under the brush
                        var back = stickTank.v.transform.forward;
                        var plane = new Plane(back, stickPoint);
                        p = plane.Raycast(ray, out var enter) && enter < maxDist + 0.6f ? ray.GetPoint(enter) : stickPoint;
                        if (stickCol != null
                            && stickCol.Raycast(new Ray(p + back * 0.25f * stickTank.v.K, -back), out var wh, 0.6f * stickTank.v.K))
                        {
                            p = wh.point;
                            stickNormal = Vector3.Slerp(stickNormal, wh.normal, 0.35f);
                        }
                        else p = stickPoint;
                    }
                    else if (stickCol is BoxCollider || stickSurf.layered || stickSurf == (stickTank != null ? stickTank.v.gravel : null))
                    {
                        // flat surfaces: follow the aim across the surface's plane, then clamp onto it
                        var plane = new Plane(stickNormal, stickPoint);
                        p = plane.Raycast(ray, out var enter) && enter < maxDist + 0.6f ? ray.GetPoint(enter) : stickPoint;
                    }
                    else p = ray.GetPoint(Vector3.Dot(stickPoint - origin, dir)); // round things: the aim point nearest the last contact
                    if (stickCol is MeshCollider mc && !mc.convex)
                    {
                        if (!wall && mc.Raycast(new Ray(p + stickNormal * 0.2f, -stickNormal), out var bh, 0.4f)) p = bh.point;
                    } // (ClosestPoint only knows convex shapes)
                    else if (stickCol != null) p = stickCol.ClosestPoint(p);
                    if ((p - stickPoint).magnitude < 0.5f)
                    {
                        surf = stickSurf;
                        layer = stickLayer;
                        normal = stickNormal;
                        tank = stickTank;
                        point = p;
                        tooFar = false;
                    }
                }
                if (surf != null)
                {
                    if (stickSurf != surf) stickCol = surf.GetComponent<Collider>();
                    stickSurf = surf;
                    stickPoint = point;
                    stickNormal = normal;
                    stickLayer = layer;
                    stickTank = tank;
                    stickAt = Time.time;
                }
            }
            else { stickSurf = null; stickCol = null; }
            bool contact = ContactTool(tool);
            // Magnet Sponge: on a tank pane its inside pad follows through the glass, both sides get the stroke
            spongeBoth = tool == ToolId.Sponge && tier >= 3 && surf != null && surf.layered && layer == 1;
            bool full = tool == ToolId.Sponge && SpongeFull;
            bool clogged = tool == ToolId.GravelVac && vacClog >= 1f;
            // HUD info
            if (surf != null)
            {
                bool pondLabel = surf.label.StartsWith("Pond");
                targetName =
                    surf.label + (pondLabel ? ""
                        : spongeBoth ? " (outside + inside)"
                        : layer == 0 && surf.layered ? " (inside)"
                        : layer == 1 ? " (outside)"
                        : "");
                targetClean = spongeBoth ? Mathf.Min(surf.LayerClean01(0), surf.LayerClean01(1))
                    : surf.layered && layer >= 0 ? surf.LayerClean01(layer)
                    : surf.Clean01;
                if (highlighted != surf)
                {
                    if (highlighted) highlighted.SetHighlight(0);
                    highlighted = surf;
                }
                surf.SetHighlight(0.5f);
                if (contact)
                    prompt = In.LMB
                        ? "Move the mouse to " + (tool == ToolId.GravelVac ? "work the gravel" : full ? "smear it around" : "scrub")
                        : "[Hold LMB] " + (tool == ToolId.GravelVac ? "Push the vac into the gravel" : "Press it on and scrub");
                else prompt = "[LMB] Blast";
            }
            else
            {
                if (highlighted) { highlighted.SetHighlight(0); highlighted = null; }
                // the how-to text lives above the hotbar (HUD.toolHint); here only what matters right now
                prompt = tooFar ? "Step closer, you can't reach from here"
                    : wrongSide ? "The sponge is for the outside: walk round the tank"
                    : "";
                if (wrongSide) targetName = "Glass (inside)";
                if (aimTank != null) prompt2 = TankInfo(aimTank);
            }
            if (tool == ToolId.Sponge)
            {
                // the grime itself is a bar on the sponge's hotbar slot; nag only once it really slows you down
                if (SpongePrompt() is string sp) prompt2 = Lines(prompt2, sp);
            }
            if (clogged) prompt = "Clogged with gravel! Let go of LMB to drop it back";

            if (tool != ToolId.Washer) washTank = null;
            if (washTank != null && surf == null)
            {
                targetName = TankWord(washTank);
                prompt = washTank.Land ? "[Hold LMB] Rain (from a safe distance)"
                    : washTank.level >= 0.999f ? "It's full"
                    : "[Hold LMB] Spray tap water in (slow, FRESH)";
                prompt2 = Lines(TankInfo(washTank),
                    washTank.type == Water.Salt && washTank.level > 0.06f
                        ? "<color=#ff9a40>Fresh water into a SALT tank makes it brackish!</color>"
                        : "");
            }
            bool active = In.LMB && !(tool == ToolId.Sponge && wringing);
            if (active && tool == ToolId.Washer) { SprayFx(12f); CamShake.Add(dt * 0.25f); }
            if (active && washTank != null && washTank.level < 0.999f)
            {
                // the jet goes in over the rim: a slow top-up with tap water, stirring the surface
                if (waterTank != washTank.id && waterTank >= 0) { waterAcc = 0; murkAcc = 0; }
                waterTank = washTank.id;
                washFill = true;
                waterAcc += dt * (tier >= 2 ? 0.009f : 0.006f) * Meta.I.HoseMul;
                var wsurf = washTank.v.LocalToWorld(new Vector3(0, washTank.v.WaterTopLocal, 0));
                wsurf.x = washAt.x;
                wsurf.z = washAt.z;
                if (washTank.Land)
                {
                    if (Random.value < dt * 9) MistInside(washTank.v, washTank.v.WorldToLocal(wsurf));
                }
                else if (Random.value < dt * 14) Fx.Splash(wsurf + Random.insideUnitSphere * 0.06f, Vector3.up, 2);
                if (!washTank.Land && Random.value < dt * 6) Fx.Bubbles(wsurf + Vector3.down * 0.08f, 2);
            }

            // ---- the tool is in the world, touching the surface
            if (contact && active && surf != null)
            {
                engaged = true;
                handMode = true;
                handMax = tool == ToolId.Brush || tool == ToolId.GravelVac ? new Vector2(10f, 8f) : new Vector2(8f, 6f);
                // while scrubbing you stay at the surface: walking away is held at the distance you started from
                // (sideways is free, the contact slides along with you)
                if (PlayerController.I != null)
                {
                    var feet = PlayerController.I.transform.position;
                    var off = point - feet;
                    off.y = 0;
                    if (!scrubbedLast) engageLen = Mathf.Max(0.55f, off.magnitude + 0.12f);
                    else
                    {
                        // the contact sliding away (sweeping the vac or a brush far left / right) lengthens the leash:
                        // only walking away is held, the tool moving never drags you after it
                        var prev = leashPoint - feet;
                        prev.y = 0;
                        float grow = off.magnitude - prev.magnitude;
                        if (grow > 0) engageLen += grow;
                    }
                    leashPoint = point;
                    PlayerController.I.SetLeash(new Vector3(point.x, feet.y, point.z), engageLen);
                }
                if (lastContactValid)
                    contactSpeed = Mathf.Lerp(contactSpeed, (point - lastContact).magnitude / Mathf.Max(dt, 0.001f),
                        1 - Mathf.Exp(-14f * dt));
                else contactSpeed = 0;
                contactVel =
                    lastContactValid ? Vector3.Lerp(contactVel, (point - lastContact) / Mathf.Max(dt, 0.001f), 1 - Mathf.Exp(-14f * dt))
                        : Vector3.zero;
                lastContact = point;
                lastContactValid = true;
                if (tool == ToolId.Sponge && PlayerController.I != null) PlayerController.I.LeanTo = point;
                PoseContact(point, normal, tank, origin, dt);
                bool wet = tank != null && tank.v != null && tool != ToolId.Sponge && point.y < tank.v.WaterTopWorld;
                bool cleanHere = surf.SampleAt(surf.ToLocal(point), Mathf.Max(0, layer)) < 8;
                ToolFx.Work(tool, point, normal, contactVel, cleanHere, SpongeGrime, wet, dt, true, 1f, surf);
                wt.Work(tool == ToolId.GravelVac ? (clogged ? 0f : 1f) : Mathf.Clamp01(contactSpeed / 0.45f), dt);
            }
            else { lastContactValid = false; contactSpeed = 0; }
            if (active && tool == ToolId.GravelVac && aimTank != null && surf != null && !clogged)
            {
                waterTank = aimTank.id;
                waterAcc -= dt * 0.006f;
                murkAcc -= dt * 0.02f;
            }
            if (active && tool == ToolId.Brush && surf != null && tank != null && tank.level > 0.3f && contactSpeed > 0.1f)
            {
                waterTank = tank.id;
                murkAcc += dt * 0.004f;
            }
            if (!active || surf == null || clogged) { lastValid = false; return active; }
            // how hard the player is actually scrubbing (contact tools only clean while moving)
            float rub = contact ? Mathf.Lerp(0.12f, 1.4f, Mathf.Clamp01(contactSpeed / 0.45f)) : 1f;
            float eff = tool == ToolId.Sponge ? SpongeEff : tool == ToolId.GravelVac ? 1f - 0.3f * vacClog : 1f;
            int str = Mathf.Max(1, Mathf.RoundToInt(strength * rub * eff));
            int removedTotal = Rub(surf, surf.ToLocal(point), radius, str, layer, spongeBoth, full, dt, out int smeared);
            if (tool == ToolId.GravelVac)
            {
                // gravel creeps up the tube; faster when the vac is held in one spot
                vacClog = Mathf.Min(1f,
                    vacClog + dt * (0.09f + 0.16f * (1f - Mathf.Clamp01(contactSpeed / 0.3f))) * (tier >= 2 ? 0.75f : 1f));
                if (vacClog >= 1f)
                {
                    HUD.Toast("Gravel vac clogged! Let go of LMB to drop the gravel.", ToastKind.Warn);
                    Sfx.Play(SfxId.Thud, 0.35f, 0.7f);
                }
            }
            if (removedTotal > 0)
            {
                scrubIntensity = Mathf.Clamp01(scrubIntensity + removedTotal / 800f);
                if (tool == ToolId.Sponge)
                {
                    SoakSponge(surf, removedTotal, tier, 1f);
                }
            }
            else if (smeared > 0) SmearFx(point, normal, smeared);
            return true;
        }

        // ------------------------------------------------------------------ the stroke
        /// <summary>How well the sponge still picks dirt up: as good as new until it is half full, then worse and worse.</summary>
        static float SpongeEff => 1f - 0.5f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1f, SpongeGrime));

        /// <summary>Works a tool over a surface at a fixed rate, interpolated along the swipe; `both` works the inside of the pane
        /// too (Magnet Sponge). A full sponge (`smear`) lifts nothing: it drags the dirt along with the swipe. Returns the dirt
        /// taken off, `smeared` the dirt pushed around.</summary>
        int Rub(DirtSurface surf, Vector3 local, float radius, int str, int layer, bool both, bool smear, float dt, out int smeared)
        {
            int removed = 0;
            smeared = 0;
            strokeTick += dt;
            const float tick = 1f / 30f;
            while (strokeTick >= tick)
            {
                strokeTick -= tick;
                bool cont = lastValid && lastSurf == surf && (lastLocal - local).magnitude < 0.6f;
                float dist = cont ? (lastLocal - local).magnitude : 0f;
                if (smear)
                {
                    float cell = surf.CellSize;
                    if (cont && dist < cell * 1.05f) continue; // not a whole dirt cell yet: wait for the swipe to get there
                    if (cont)
                    {
                        int parts = Mathf.Clamp(Mathf.CeilToInt(dist / (radius * 0.6f)), 1,
                            Mathf.Clamp(Mathf.FloorToInt(dist / cell), 1, 10));
                        var d = (local - lastLocal) / parts;
                        for (int s = 0; s < parts; s++)
                        {
                            smeared += StampSmear(surf, lastLocal + d * s, d, radius, layer);
                            if (both) smeared += StampSmear(surf, lastLocal + d * s, d, radius * 0.85f, 0);
                        }
                    }
                }
                else
                {
                    int steps = cont ? Mathf.Clamp(Mathf.CeilToInt(dist / (radius * 0.5f)), 1, 12) : 1, st = cont ? str / steps + 2 : str;
                    for (int s = 1; s <= steps; s++)
                    {
                        var at = cont ? Vector3.Lerp(lastLocal, local, s / (float)steps) : local;
                        removed += Stamp(surf, at, radius, st, layer);
                        if (both) removed += Stamp(surf, at, radius * 0.85f, st, 0);
                    }
                }
                lastLocal = local;
                lastSurf = surf;
                lastValid = true;
            }
            return removed;
        }

        /// <summary>The sponge takes up what it wiped off (by area of thick dirt); `size` = how much bigger the sponge is.</summary>
        void SoakSponge(DirtSurface surf, int removed, int tier, float size)
        {
            float cellArea = surf.size.x / surf.nx * (surf.size.y / surf.ny);
            bool was = SpongeFull;
            SpongeGrime = Mathf.Min(1f, SpongeGrime + removed / 255f * cellArea / (Meta.SpongeCap(tier) * size) * Meta.I.GrimeMul);
            if (!was && SpongeFull)
            {
                HUD.Toast("Your sponge is full! It only smears the dirt around now. [R] wring it out.", ToastKind.Warn);
                Sfx.Play(SfxId.Squish, 0.5f, 0.7f);
            }
        }

        /// <summary>A full sponge squelches brown drops along the swipe.</summary>
        static void SmearFx(Vector3 p, Vector3 n, int smeared)
        {
            if (Random.value > Mathf.Clamp01(smeared / 2500f)) return;
            Fx.Drip(p + n * 0.02f * Fx.Scale, new Color(0.38f, 0.4f, 0.2f), 2);
        }

        /// <summary>The sponge's own prompt line ([R] wrings it out), or null while it is still fresh.</summary>
        string SpongePrompt()
        {
            if (In.Down(Key.R) && SpongeGrime > 0.05f && !wringing) Wring();
            if (wringing) return null;
            return SpongeFull ? "<color=#ff9a40>Your sponge is full: it only smears!</color>  [R] Wring it out"
                : SpongeGrime >= 0.6f ? "[R] Wring out the sponge"
                : null;
        }

        /// <summary>The tank whose open top the aim ray drops into (from above the rim), with the point on the rim plane.</summary>
        static TankRt OpenTop(Vector3 origin, Vector3 dir, float maxDist, out Vector3 at)
        {
            at = Vector3.zero;
            TankRt best = null;
            float bestT = maxDist;
            if (World.I == null) return null;
            foreach (var t in World.I.tanks.Values)
            {
                var tv = t.v;
                if (tv == null) continue;
                var lo = tv.transform.InverseTransformPoint(origin);
                var ld = tv.transform.InverseTransformDirection(dir);
                float rimY = tv.glassBottom + tv.Inner.y;
                if (lo.y <= rimY || ld.y > -0.05f) continue;
                float k = (rimY - lo.y) / ld.y; // ray parameter in local units (no scale on tanks)
                if (k <= 0 || k >= bestT) continue;
                var hp = lo + ld * k;
                if (Mathf.Abs(hp.x) > tv.Inner.x * 0.5f - 0.02f || Mathf.Abs(hp.z) > tv.Inner.z * 0.5f - 0.02f) continue;
                best = t;
                bestT = k;
                at = tv.transform.TransformPoint(hp);
            }
            return best;
        }

        /// <summary>Places the in-world tool on the contact and the player's arm reaching to it.</summary>
        /// <summary>How hard the hand brush presses: firmer the faster you scrub, with a little uneven hand pressure
        /// (no mechanical pumping).</summary>
        float ScrubPress() =>
            Mathf.Clamp01(0.62f + 0.3f * Mathf.Clamp01(contactSpeed / 0.3f) + (Mathf.PerlinNoise(Time.time * 5f, 1.3f) - 0.5f) * 0.12f);

        void PoseContact(Vector3 point, Vector3 normal, TankRt tank, Vector3 origin, float dt)
        {
            EnsureWorldTool(tool);
            wt.Show(true);
            var cam = PlayerController.Cam.transform;
            switch (tool)
            {
                case ToolId.Sponge:
                    wt.SetGrime(SpongeGrime);
                    wt.PoseSurface(point, normal,
                        Mathf.Clamp01(0.35f + contactSpeed * 0.6f + (Mathf.PerlinNoise(Time.time * 4f, 0.7f) - 0.5f) * 0.12f));
                    if (wt.magnet) wt.PoseInner(point - normal * 0.013f, normal, spongeBoth);
                    wt.PoseArm(Shoulder(cam), Vector3.up);
                    break;
                case ToolId.Brush:
                case ToolId.GravelVac:
                    {
                        var tv = tank != null ? tank.v : null;
                        var pd = WorldTool.PoleDir(tv, point, origin, out float len);
                        if (tool == ToolId.GravelVac)
                        {
                            vacIntake = point;
                            wt.PosePole(point + Vector3.down * 0.02f, normal, pd, Vector3.zero, len);
                            wt.SetClog(vacClog, dt);
                            var toUser = origin - point;
                            toUser.y = 0;
                            toUser = toUser.sqrMagnitude > 1e-4f ? toUser.normalized : Vector3.back;
                            var floor = transform.position + (point - transform.position) * 0.35f;
                            floor.y = transform.position.y + 0.02f;
                            wt.PoseTail(floor, toUser);
                        }
                        else wt.PosePole(point, normal, pd, Vector3.zero, len);
                        wt.PoseArm(Shoulder(cam), pd);
                        break;
                    }
            }
            np.AimPoint = point;
        }

        void UpdateVacRelease(float dt)
        {
            bool on = tool == ToolId.GravelVac && engaged;
            if (!on && vacClog > 0)
            {
                if (vacWasOn && vacClog > 0.15f)
                {
                    Sfx.At(SfxId.Gravel, vacIntake, 0.6f);
                    Fx.Dust(vacIntake + Vector3.up * 0.1f, Vector3.down, new Color(0.55f, 0.45f, 0.35f), 6);
                    Fx.Bubbles(vacIntake + Vector3.up * 0.1f, 6);
                }
                vacClog = Mathf.Max(0, vacClog - dt * 1.6f);
            }
            vacWasOn = on;
        }

        void Wring()
        {
            wringing = true; // the grime runs out over the squeeze (Update)
            Sfx.Play(SfxId.Squish, 0.7f);
            if (vm) vm.Wring();
            var cam = PlayerController.Cam.transform;
            Fx.Drip(cam.TransformPoint(new Vector3(0.18f, -0.2f, 0.45f)), new Color(0.45f, 0.5f, 0.25f), 8);
        }

        /// <summary>For the brush: the first glass pane along the ray whose inside still has dirt here.</summary>
        void PickGlass(Vector3 o, Vector3 d, int layer, float max, out DirtSurface surf, out Vector3 point)
        {
            surf = null;
            point = Vector3.zero;
            var hits = Physics.RaycastAll(o, d, max + 1.5f, 1 << Layers.Glass, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            DirtSurface first = null;
            Vector3 firstP = Vector3.zero;
            foreach (var h in hits)
            {
                var ds = h.collider.GetComponent<DirtSurface>();
                if (ds == null || !ds.layered) continue;
                if (first == null)
                {
                    if (h.distance > max) return;
                    first = ds;
                    firstP = h.point;
                }
                if (ds.SampleAt(ds.ToLocal(h.point), layer) > 6)
                {
                    surf = ds;
                    point = h.point;
                    return;
                }
            }
            surf = first;
            point = firstP;
        }

        int Stamp(DirtSurface ds, Vector3 local, float radius, int strength, int layer)
        {
            int removed = ds.Stroke(local, radius, strength, layer);
            if (removed <= 0) return 0;
            if (strokeCount == 0) strokes.Clear();
            strokes.I(ds.id).V(local).F(radius).U16((ushort)Mathf.Clamp(strength, 0, 65535)).B((byte)(sbyte)layer);
            strokeCount++;
            World.I.MarkLocalStroke(ds.id);
            if (strokeCount >= 200) FlushStrokes();
            return removed;
        }

        /// <summary>Layer byte of a smear in the stroke stream: 16 + layer + 1, followed by the push.</summary>
        public const int SmearCode = 16;
        int StampSmear(DirtSurface ds, Vector3 local, Vector3 delta, float radius, int layer)
        {
            int moved = ds.Smear(local, delta, radius, layer);
            if (moved <= 0) return 0;
            if (strokeCount == 0) strokes.Clear();
            strokes.I(ds.id).V(local).F(radius).U16(0).B((byte)(SmearCode + layer + 1)).V(delta);
            strokeCount++;
            World.I.MarkLocalStroke(ds.id);
            if (strokeCount >= 200) FlushStrokes();
            return moved;
        }

        void FlushStrokes()
        {
            if (strokeCount == 0 || NetGame.I == null || World.I == null) { strokeCount = 0; return; }
            var w = new W();
            w.B(TF.Cmd.Strokes).I(World.I.epoch).U16((ushort)strokeCount);
            var body = strokes.ToArray();
            var all = w.ToArray();
            var msg = new byte[all.Length + body.Length];
            System.Buffer.BlockCopy(all, 0, msg, 0, all.Length);
            System.Buffer.BlockCopy(body, 0, msg, all.Length, body.Length);
            NetGame.I.Cmd(msg);
            strokeCount = 0;
            strokes.Clear();
            strokeSend = 0;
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
                netBag = model.transform.Find("Bag");
                nozzle = model.transform.Find("Nozzle");
                head = model.transform.Find("Head");
                hoseIn = model.transform.Find("HoseIn");
                frontHose = model.transform.Find("FrontHose");
                bit = model.transform.Find("Bit");
                needle = model.transform.Find("Gauge/Needle");
            }
            else bit = needle = null;
            wrist = model != null ? model.transform.Find("Wrist") : null;
            wristPose = wrist != null ? wrist.GetComponent<HandPose>() : null;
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
        public void Pump() { pumpT = 0; }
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
            if (cur == ToolId.Net && swingT < 1)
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
                float ph = PlayerTools.PickPhase, hitAt = PlayerTools.PickHit, wind = hitAt - 0.15f;
                var up = new Vector3(0.01f, 0.06f, -0.04f);
                var down = new Vector3(-0.03f, -0.05f, 0.1f);
                // wind up: the pick goes back over the shoulder
                if (ph > 0f && ph < wind)
                {
                    float k = Smooth(ph / wind);
                    r.x -= 55f * k;
                    p += up * k;
                }
                // the strike
                else if (ph >= wind && ph < hitAt)
                {
                    float k = (ph - wind) / 0.15f;
                    k *= k;
                    r.x += Mathf.Lerp(-55f, 75f, k);
                    p += Vector3.Lerp(up, down, k);
                }
                // bounce back
                else if (ph >= hitAt)
                {
                    float k = Smooth((ph - hitAt) / (1f - hitAt));
                    r.x += Mathf.Lerp(75f, 0f, k);
                    p += Vector3.Lerp(down, Vector3.zero, k);
                }
                if (PlayerTools.Drilling)
                {
                    p += Random.insideUnitSphere * 0.003f + new Vector3(-0.02f, 0.02f, 0.05f);
                    r += new Vector3(-6f, 0, Random.Range(-2f, 2f));
                }
                if (bit != null) bit.localRotation *= Quaternion.Euler(0, 0, (PlayerTools.Drilling ? 2200f : using_ ? 1400f : 0f) * dt);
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
            pos = Vector3.Lerp(pos, p, 1 - Mathf.Exp(-18 * dt));
            rot = Quaternion.Slerp(rot, Quaternion.Euler(r), 1 - Mathf.Exp(-16 * dt));
            model.transform.localPosition = pos;
            model.transform.localRotation = rot;
            model.transform.localScale = sc;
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

        /// <summary>The left arm mirrors the right one while swimming.</summary>
        void UpdateLeftArm(bool show)
        {
            if (!show)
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
                if (cur == ToolId.Sponge && wringT < 1) c += Mathf.Sin(wringT * Mathf.PI) * 0.15f;
            }
            if (grabT < 1)
            {
                float g = Mathf.Sin(grabT * Mathf.PI);
                c = Mathf.Lerp(c, 0.95f, g);
                th = Mathf.Lerp(th, 0.85f, g);
            }
            if (swimArms) { c = 0.22f; th = 0.15f; } // flat hands paddle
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
            if (two && !(fiveL != null && fiveL.gameObject.activeSelf)) PoseCarry(carryL, cam, hl, false);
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

        static float Smooth(float t) => t * t * (3 - 2 * t);
    }
}
