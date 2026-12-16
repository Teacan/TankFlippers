using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Everything the local player does with tools and hands. Cleaning is applied locally at once
    /// (feels instant) and streamed to the server, which relays it to everyone else.</summary>
    public class PlayerTools : MonoBehaviour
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
        public Vector3 aimPoint;
        public bool aimValid;
        public Water hoseType = Water.Fresh;
        public float holdProgress;

        // cleaning
        readonly W strokes = new W();
        int strokeCount;
        float strokeTick, strokeSend;
        DirtSurface lastSurf; Vector3 lastLocal; bool lastValid;
        float scrubIntensity;
        DirtSurface highlighted;

        // water
        float waterAcc, murkAcc, waterSend; int waterTank = -1;
        float netCd, gagCd, eHold; int eHoldProp = -1;
        float emoteT; bool dancing;
        Transform marker;
        float cleanedFlash;

        static readonly Key[] NumKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8 };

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
        }

        void OnDestroy()
        {
            DirtSurface.OnSurfaceCleaned -= OnCleaned;
            if (marker) Destroy(marker.gameObject);
            if (vm) Destroy(vm.gameObject);
            if (I == this) I = null;
            Sfx.StopLoops();
        }

        void OnCleaned(DirtSurface ds)
        {
            if (ds == null || ds.rend == null) return;
            var p = ds.rend.bounds.center;
            if (Vector3.Distance(p, transform.position) > 12f) return;
            Fx.Sparkle(p, 26);
            Sfx.At(SfxId.Ding, p);
            cleanedFlash = 1f;
            string what = ds.label;
            HUD.Toast("✓ " + what + " sparkling clean!", ToastKind.Good);
        }

        public List<ToolId> Available()
        {
            var l = new List<ToolId>();
            for (int i = 0; i < (int)ToolId.Count; i++) if (Meta.I.HasTool((ToolId)i)) l.Add((ToolId)i);
            return l;
        }

        PropRt Held => World.I != null ? World.I.HeldBy(NetBoot.LocalId) : null;

        void Update()
        {
            float dt = Time.deltaTime;
            var world = World.I;
            var cam = PlayerController.Cam;
            prompt = ""; prompt2 = ""; targetName = ""; targetClean = -1;
            aimTank = null; aimProp = null; aimStation = null; aimPlayer = null; aimValid = false;
            if (world == null || cam == null || world.root == null) { Busy = false; return; }
            netCd -= dt; gagCd -= dt; cleanedFlash -= dt;
            var held = Held;

            // ---------------- tool selection
            if (!In.Blocked)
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

            // ---------------- aim
            var origin = cam.transform.position; var dir = cam.transform.forward;
            float reach = tool == ToolId.Hose ? 5f : tool == ToolId.Washer ? 6.5f : tool == ToolId.Net ? 3f : 2.8f;
            bool hitG = Physics.Raycast(origin, dir, out var hg, reach, Layers.Aim, QueryTriggerInteraction.Ignore);
            bool hitN = Physics.Raycast(origin, dir, out var hn, reach, Layers.AimNoGlass, QueryTriggerInteraction.Ignore);
            var main = hitG ? hg : hn; bool hitAny = hitG || hitN;
            if (hitAny)
            {
                aimPoint = main.point;
                aimTank = world.TankOf(main.collider);
                aimProp = world.PropAt(main.collider);
                aimStation = main.collider.GetComponentInParent<Interact>();
                aimPlayer = main.collider.GetComponentInParent<NetPlayer>();
                if (aimTank == null && hitN) aimTank = world.TankOf(hn.collider);
                if (aimProp == null && hitN && tool != ToolId.Hands) aimProp = world.PropAt(hn.collider);
                if (aimProp != null && aimProp.tank >= 0 && aimTank == null) world.tanks.TryGetValue(aimProp.tank, out aimTank);
            }
            else aimPoint = origin + dir * reach;
            np.AimPoint = aimPoint;

            if (!In.Blocked)
            {
                if (In.Down(Key.Tab)) Phone.Toggle();
                if (In.Down(Key.T)) HUD.OpenChat();
                if (In.Down(Key.Z)) { np.emote = 1; emoteT = 2.2f; dancing = false; }
                if (In.Down(Key.X)) { dancing = !dancing; np.emote = dancing ? 2 : 0; emoteT = dancing ? 999 : 0; }
                if (In.Down(Key.H)) HighFive();
                if (In.Down(Key.G)) { if (held != null) Cmd(w => w.B(TF.Cmd.DropAll)); else if (world.CountFish(FC.Net, (int)NetBoot.LocalId) > 0) Cmd(w => w.B(TF.Cmd.NetDrop).V(aimPoint)); }
            }
            if (emoteT > 0) { emoteT -= dt; if (emoteT <= 0) np.emote = 0; }
            if (dancing && In.Move.sqrMagnitude > 0.1f) { dancing = false; np.emote = 0; }

            bool using_ = false, alt = false;
            if (!In.Blocked)
            {
                switch (tool)
                {
                    case ToolId.Hands: using_ = HandsUpdate(held, hitG, hg, hitN, hn, dt); break;
                    case ToolId.Net: using_ = NetUpdate(hitG, hg, dt); break;
                    case ToolId.Scraper: using_ = CleanUpdate(hitG, hg, hitN, hn, dt); break;
                    case ToolId.Sponge: using_ = CleanUpdate(hitG, hg, hitN, hn, dt); break;
                    case ToolId.Brush: using_ = CleanUpdate(hitG, hg, hitN, hn, dt); break;
                    case ToolId.GravelVac: using_ = CleanUpdate(hitG, hg, hitN, hn, dt); break;
                    case ToolId.Washer: using_ = CleanUpdate(hitG, hg, hitN, hn, dt); break;
                    case ToolId.Hose: using_ = HoseUpdate(dt, out alt); break;
                }
            }
            if (tool != ToolId.Hands && marker && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
            Busy = using_;
            np.usingTool = using_; np.altUse = alt;
            np.tool = (int)tool;
            if (vm != null) { vm.using_ = using_; vm.alt = alt; vm.hit = hitAny; vm.hitPoint = aimPoint; vm.scrub = scrubIntensity; }
            // stroke batches + water deltas to the server
            strokeSend += dt;
            if (strokeSend >= 0.1f && strokeCount > 0) FlushStrokes();
            waterSend += dt;
            if (waterSend >= 0.1f && waterTank >= 0 && (Mathf.Abs(waterAcc) > 0.0001f || Mathf.Abs(murkAcc) > 0.0001f))
            {
                int tid = waterTank; float wa = waterAcc, ma = murkAcc; var ht = hoseType;
                Cmd(w => { if (Mathf.Abs(wa) > 0.0001f) w.B(TF.Cmd.Water).I(tid).F(wa).B((byte)ht); if (Mathf.Abs(ma) > 0.0001f) w.B(TF.Cmd.Murk).I(tid).F(ma); });
                waterAcc = 0; murkAcc = 0; waterSend = 0;
            }
            scrubIntensity = Mathf.MoveTowards(scrubIntensity, 0, dt * 3f);
            UpdateLoops(using_);
            if (highlighted != null && (targetClean < 0 || tool == ToolId.Hands)) { highlighted.SetHighlight(0); highlighted = null; }
        }

        public void SetTool(ToolId t)
        {
            if (t == tool) return;
            if (t != ToolId.Hands && Held != null) return;
            tool = t;
            Sfx.Play(SfxId.Equip, 0.35f);
            if (vm != null) vm.SetTool(t);
            lastValid = false;
        }

        void Cmd(System.Action<W> write)
        {
            var w = new W();
            write(w);
            if (NetGame.I != null) NetGame.I.Cmd(w.ToArray());
        }

        // ================================================================== HANDS
        bool HandsUpdate(PropRt held, bool hitG, RaycastHit hg, bool hitN, RaycastHit hn, float dt)
        {
            var world = World.I;
            if (held == null)
            {
                if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                if (aimProp != null && aimProp.holder == World.NoOne)
                {
                    targetName = aimProp.def.name + (aimProp.broken ? " (BROKEN)" : "");
                    if (aimProp.slot >= 0)
                    {
                        prompt = "[Hold E] Remove " + aimProp.def.name;
                        if (In.Key(Key.E)) { if (eHoldProp != aimProp.id) { eHoldProp = aimProp.id; eHold = 0; } eHold += dt; holdProgress = eHold / 0.6f; if (eHold >= 0.6f) { int id = aimProp.id; Cmd(w => w.B(TF.Cmd.Unmount).I(id)); eHold = -99; } }
                        else { eHold = 0; holdProgress = 0; }
                    }
                    else
                    {
                        prompt = "[E] Pick up " + aimProp.def.name;
                        if (aimProp.def.model == PM.Bucket && world.CountFish(FC.Bucket, aimProp.id) > 0) prompt2 = world.CountFish(FC.Bucket, aimProp.id) + " fish inside";
                        if (aimProp.def.model == PM.Package || aimProp.def.model == PM.TankBox) { var c = ItemDB.Get(aimProp.content); if (c != null) prompt2 = "Contains: " + c.name; }
                        if (aimProp.def.model == PM.FishBag) prompt2 = Mathf.Max(1, aimProp.count) + "x " + FishDB.Get(aimProp.content).name;
                        if (In.Down(Key.E)) { int id = aimProp.id; Cmd(w => w.B(TF.Cmd.Hold).I(id)); Sfx.Play(SfxId.Pick, 0.5f); }
                    }
                    return false;
                }
                holdProgress = 0;
                if (aimStation != null)
                {
                    targetName = aimStation.kind == IK.Customer ? NpcName(aimStation.id) : "";
                    prompt = "[E] " + StationPrompt(aimStation, null);
                    if (In.Down(Key.E)) UseStation(aimStation, null);
                    return false;
                }
                if (aimPlayer != null && aimPlayer != np)
                {
                    targetName = aimPlayer.PlayerName;
                    prompt = "[RMB] Shove   [H] High five";
                    if (In.RMBDown && gagCd <= 0) { gagCd = 0.6f; ulong id = aimPlayer.OwnerClientId; Cmd(w => w.B(TF.Cmd.Shove).U(id).F(1)); }
                    return false;
                }
                if (aimTank != null)
                {
                    targetName = aimTank.shop ? "Display tank" : "Tank";
                    prompt = "[E] Feed fish (food: " + Meta.I.supplies[2] + ")";
                    prompt2 = TankInfo(aimTank);
                    if (In.Down(Key.E)) { int tid = aimTank.id; Cmd(w => w.B(TF.Cmd.Feed).I(tid)); }
                }
                return false;
            }

            // ---- holding something
            targetName = held.def.name + (held.broken ? " (BROKEN)" : "");
            if (In.Down(Key.Q)) np.holdYaw -= 45; if (In.Down(Key.R)) np.holdYaw += 45;
            if (In.Key(Key.Q)) np.holdYaw -= 90 * dt; if (In.Key(Key.R)) np.holdYaw += 90 * dt;
            string extra = "";
            bool isPackage = held.def.model == PM.Package || held.def.model == PM.TankBox;
            if (isPackage) extra = "[F] Open   ";
            // context actions with E
            if (aimStation != null)
            {
                prompt = "[E] " + StationPrompt(aimStation, held);
                if (In.Down(Key.E)) UseStation(aimStation, held);
            }
            else if (aimTank != null && held.def.cat == ItemCat.Equipment)
            {
                prompt = "[E] Install " + held.def.name + " in tank";
                if (In.Down(Key.E)) { int id = held.id, tid = aimTank.id; Cmd(w => w.B(TF.Cmd.Install).I(id).I(tid)); }
            }
            else if (aimTank != null && held.def.model == PM.FishBag)
            {
                prompt = "[E] Release fish into tank";
                if (In.Down(Key.E)) { int id = held.id, tid = aimTank.id; Cmd(w => w.B(TF.Cmd.BagRelease).I(id).I(tid)); }
            }
            if (isPackage && In.Down(Key.F)) { int id = held.id; float y = np.yaw; Cmd(w => w.B(TF.Cmd.Open).I(id).F(y)); }
            // placement target (ignores glass so you can place inside tanks)
            bool canPlace = false; Vector3 pp = Vector3.zero; int ptank = -1;
            if (hitN && hn.normal.y > 0.55f && hn.distance < 3.2f)
            {
                var col = hn.collider;
                var t = world.TankOf(col);
                var pr = world.PropAt(col);
                if (pr != null && pr.tank >= 0) ptank = pr.tank; else if (t != null && col == t.v.substrateCol) ptank = t.id;
                if (pr != held) { canPlace = true; pp = hn.point; }
                if (ptank < 0 && t != null && col != t.v.substrateCol) canPlace = false; // no placing on tank frames
            }
            marker.gameObject.SetActive(canPlace);
            if (canPlace) { marker.position = pp + Vector3.up * 0.01f; marker.rotation = Quaternion.identity; }
            if (string.IsNullOrEmpty(prompt)) prompt = canPlace ? (ptank >= 0 ? "[LMB] Place in tank" : "[LMB] Place") : "";
            prompt2 = extra + "[RMB] Throw   [Q/R] Rotate   [G] Drop";
            if (In.LMBDown && canPlace)
            {
                int id = held.id; var rot = Quaternion.Euler(0, np.yaw + np.holdYaw, 0);
                Cmd(w => w.B(TF.Cmd.Place).I(id).V(pp).Q(rot).I(ptank));
            }
            else if (In.RMBDown)
            {
                int id = held.id; var cam = PlayerController.Cam.transform;
                var v = cam.forward * 8.5f + Vector3.up * 1.5f;
                var from = held.T.position;
                Cmd(w => w.B(TF.Cmd.Throw).I(id).V(from).V(v));
                if (vm) vm.Kick(0.6f);
            }
            return false;
        }

        string NpcName(int id) => World.I != null && World.I.npcs.TryGetValue(id, out var n) ? n.npcName : "";

        string StationPrompt(Interact st, PropRt held)
        {
            var world = World.I;
            switch (st.kind)
            {
                case IK.Van:
                    if (world.locId == 0) return Meta.I.job != null ? "Drive to: " + Meta.I.job.title : "Van (accept a job on your phone first)";
                    if (held != null) return "Stash " + held.def.name + " in the van";
                    return "Finish job & drive home (" + Mathf.RoundToInt(world.JobCompletion() * 100) + "% done)";
                case IK.SellBin:
                    if (held != null) return "Sell " + held.def.name + " for $" + SellPrice(held);
                    return "Sell bin (hold an item, or E with fish in the net)";
                case IK.Trash: return held != null ? "Trash " + held.def.name : "Trash can";
                case IK.Bench:
                    if (held != null && held.def.cat == ItemCat.Equipment && held.broken) return "Repair " + held.def.name + " (spare parts: " + Meta.I.supplies[1] + ")";
                    return "Repair bench (bring broken equipment)";
                case IK.Computer: return "Use shop PC";
                case IK.Customer: return "Talk";
                case IK.Bed: return "Sleep (next day)";
                default: return st.Prompt;
            }
        }

        static int SellPrice(PropRt held)
        {
            if (held.def.cat == ItemCat.Equipment) return held.broken ? Mathf.Max(5, held.def.price / 10) : held.def.price * 6 / 10;
            if (held.def.cat == ItemCat.Decor || held.def.cat == ItemCat.Plant) return held.def.price / 2;
            if (held.def.model == PM.FishBag) return FishDB.Get(held.content).price * Mathf.Max(1, held.count) / 2;
            return 1;
        }

        void UseStation(Interact st, PropRt held)
        {
            switch (st.kind)
            {
                case IK.Computer: Phone.Open(); return;
                case IK.Bench:
                    if (held != null && held.def.cat == ItemCat.Equipment && held.broken)
                    {
                        if (Meta.I.supplies[1] <= 0) { HUD.Toast("You need a Spare Parts Kit (AquaMart > Supplies).", ToastKind.Warn); return; }
                        HUD.StartRepair(held.id, held.def.name);
                    }
                    else HUD.Toast("Bring broken equipment here to repair it.", ToastKind.Info);
                    return;
            }
            byte k = (byte)st.kind; int id = st.id;
            Cmd(w => w.B(TF.Cmd.Interact).B(k).I(id));
        }

        void HighFive()
        {
            np.emote = 3; emoteT = 2.5f; dancing = false;
            foreach (var o in NetPlayer.All)
            {
                if (o == np) continue;
                if (Vector3.Distance(o.transform.position, np.transform.position) < 2.6f && o.emote == 3)
                {
                    ulong id = o.OwnerClientId;
                    Cmd(w => w.B(TF.Cmd.HighFive).U(id));
                    np.emote = 0; emoteT = 0;
                    CamShake.Add(0.2f);
                    return;
                }
            }
            HUD.Toast("Hand up! Another player near you presses H too.", ToastKind.Info);
        }

        string TankInfo(TankRt t)
        {
            int n = World.I.CountFish(FC.Tank, t.id);
            string water = t.type == Water.Salt ? "<color=#60c0ff>SALT</color>" : t.type == Water.Brackish ? "<color=#c0a060>BRACKISH</color>" : "<color=#80ffc0>FRESH</color>";
            return "Water " + Mathf.RoundToInt(t.level * 100) + "% " + water + "   Fish: " + n + "   Glass: " + Mathf.RoundToInt((t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 50) + "% clean";
        }

        // ================================================================== NET
        bool NetUpdate(bool hitG, RaycastHit hg, float dt)
        {
            var world = World.I;
            int inNet = world.CountFish(FC.Net, (int)NetBoot.LocalId);
            int pocket = world.CountFish(FC.Pocket, (int)NetBoot.LocalId);
            prompt2 = "Net: " + inNet + "   Pocket: " + pocket + "   [F] Pocket   [G] Drop";
            bool aimBucket = aimProp != null && aimProp.def.model == PM.Bucket;
            bool aimSell = aimStation != null && aimStation.kind == IK.SellBin;
            if (aimTank != null)
            {
                targetName = aimTank.shop ? "Display tank" : "Tank";
                prompt = inNet > 0 ? "[LMB] Catch   [E] Release into tank" : "[LMB] Catch fish";
                prompt2 = TankInfo(aimTank) + "\n" + prompt2;
            }
            else if (aimBucket)
            {
                targetName = "Fish bucket (" + world.CountFish(FC.Bucket, aimProp.id) + ")";
                prompt = (inNet > 0 ? "[E] Put fish in bucket   " : "") + "[RMB] Scoop fish out";
            }
            else if (aimSell) { targetName = "Sell bin"; prompt = inNet > 0 ? "[E] Sell netted fish" : "Sell bin"; }
            else if (aimPlayer != null && aimPlayer != np) { targetName = aimPlayer.PlayerName; prompt = inNet > 0 ? "[LMB] FISH SLAP" : "Fish in net needed for a slap"; }
            else
            {
                // floor fish?
                foreach (var f in world.fish.Values)
                    if (f.c == FC.Floor && Vector3.Distance(f.v.transform.position, aimPoint) < 0.5f) { targetName = f.a.sp.name + " (on the floor!)"; prompt = "[LMB] Catch"; break; }
                if (prompt == "" && pocket > 0) prompt = "[RMB] Take fish out of pocket";
            }
            if (In.LMBDown && netCd <= 0)
            {
                netCd = Meta.I.ToolTier(ToolId.Net) >= 2 ? 0.32f : 0.45f;
                if (vm) vm.Swing();
                var cam = PlayerController.Cam.transform;
                if (aimPlayer != null && aimPlayer != np && inNet > 0) { ulong id = aimPlayer.OwnerClientId; Cmd(w => w.B(TF.Cmd.NetSlap).U(id)); }
                else
                {
                    int tid = aimTank != null ? aimTank.id : -1; var o = cam.position; var d = cam.forward; var hp = aimPoint;
                    Cmd(w => w.B(TF.Cmd.NetSwing).V(o).V(d).I(tid).V(hp));
                    Sfx.Play(SfxId.Whoosh, 0.35f, Random.Range(1.1f, 1.3f));
                    if (aimTank != null && aimTank.level > 0.2f) Fx.Splash(aimPoint, Vector3.up, 6);
                }
            }
            if (In.Down(Key.E) && inNet > 0)
            {
                if (aimBucket) { int id = aimProp.id; var p = aimPoint; Cmd(w => w.B(TF.Cmd.NetRelease).B(0).I(id).V(p)); }
                else if (aimTank != null) { int id = aimTank.id; var p = aimPoint; Cmd(w => w.B(TF.Cmd.NetRelease).B(1).I(id).V(p)); }
                else if (aimSell) { var p = aimPoint; Cmd(w => w.B(TF.Cmd.NetRelease).B(2).I(0).V(p)); }
            }
            if (In.RMBDown)
            {
                if (aimBucket) { int id = aimProp.id; Cmd(w => w.B(TF.Cmd.NetScoop).I(id)); }
                else if (pocket > 0) Cmd(w => w.B(TF.Cmd.NetFromPocket));
            }
            if (In.Down(Key.F) && inNet > 0) { Cmd(w => w.B(TF.Cmd.NetPocket)); if (vm) vm.Kick(0.5f); }
            return In.LMB;
        }

        // ================================================================== HOSE
        bool HoseUpdate(float dt, out bool alt)
        {
            alt = false;
            if (In.Down(Key.R))
            {
                hoseType = hoseType == Water.Fresh ? Water.Salt : Water.Fresh;
                HUD.Toast("Hose: " + (hoseType == Water.Salt ? "SALT water (uses Sea Salt Mix on an empty tank, you have " + Meta.I.supplies[0] + ")" : "FRESH water"), ToastKind.Info);
                Sfx.Play(SfxId.Equip, 0.4f);
            }
            float rate = Meta.I.ToolTier(ToolId.Hose) >= 2 ? 2f : 1f;
            string typeName = hoseType == Water.Salt ? "<color=#60c0ff>SALT</color>" : "<color=#80ffc0>FRESH</color>";
            prompt2 = "Mode: " + typeName + "  [R] switch";
            if (aimTank != null)
            {
                targetName = aimTank.shop ? "Display tank" : "Tank";
                prompt = "[LMB] Drain   [RMB] Fill";
                prompt2 = TankInfo(aimTank) + "\n" + prompt2;
                if (waterTank != aimTank.id && waterTank >= 0) { waterAcc = 0; murkAcc = 0; }
                waterTank = aimTank.id;
                if (In.LMB && aimTank.level > 0.001f)
                {
                    waterAcc -= dt * 0.09f * rate;
                    if (Random.value < dt * 20) Fx.Bubbles(aimTank.v.LocalToWorld(new Vector3(0, aimTank.v.WaterTopLocal - 0.03f, 0)) + Random.insideUnitSphere * 0.15f, 2);
                    return true;
                }
                if (In.RMB && aimTank.level < 0.999f)
                {
                    alt = true;
                    waterAcc += dt * 0.11f * rate;
                    murkAcc -= dt * 0.05f;
                    SprayFx(6f, 3);
                    return true;
                }
            }
            else if (aimPlayer != null && aimPlayer != np)
            {
                targetName = aimPlayer.PlayerName; prompt = "[RMB] Hose them down";
                if (In.RMB) { alt = true; SprayFx(6f, 3); if (gagCd <= 0) { gagCd = 0.4f; ulong id = aimPlayer.OwnerClientId; Cmd(w => w.B(TF.Cmd.Spray).U(id).F(0.8f)); } return true; }
            }
            else
            {
                prompt = "Aim at a tank: [LMB] drain  [RMB] fill";
                if (In.RMB) { alt = true; SprayFx(6f, 3); return true; }
            }
            return false;
        }

        void SprayFx(float speed, int n)
        {
            Vector3 from = vm != null && vm.nozzle != null ? vm.nozzle.position : PlayerController.Cam.transform.position + PlayerController.Cam.transform.forward * 0.5f;
            var dir = (aimPoint - from).normalized;
            Fx.Spray(from, dir * speed + Random.insideUnitSphere * 0.3f, n);
            if (Random.value < 0.3f) Fx.Splash(aimPoint, -dir, 2);
        }

        // ================================================================== CLEANING
        bool CleanUpdate(bool hitG, RaycastHit hg, bool hitN, RaycastHit hn, float dt)
        {
            int tier = Meta.I.ToolTier(tool);
            float tierMul = tier >= 3 ? 2.5f : tier == 2 ? 1.6f : 1f;
            DirtSurface surf = null; int layer = -1; Vector3 point = aimPoint; float radius = 0.07f; int strength = 24;
            float maxDist = 2.6f;
            switch (tool)
            {
                case ToolId.Scraper:
                    radius = tier >= 2 ? 0.085f : 0.07f; strength = Mathf.RoundToInt(26 * tierMul);
                    if (hitG) PickGlass(PlayerController.Cam.transform.position, PlayerController.Cam.transform.forward, 0, maxDist, out surf, out point);
                    layer = 0;
                    break;
                case ToolId.Sponge:
                    radius = tier >= 2 ? 0.1f : 0.08f; strength = Mathf.RoundToInt(22 * tierMul);
                    if (hitG && hg.distance < maxDist)
                    {
                        var ds = hg.collider.GetComponent<DirtSurface>();
                        if (ds != null && ds.layered) { surf = ds; layer = 1; point = hg.point; }
                        else { var pr = World.I.PropAt(hg.collider); if (pr != null && pr.v.dirt != null && pr.tank < 0 || (pr != null && pr.v.dirt != null && pr.slot >= 0)) { surf = pr.v.dirt; point = hg.point; strength = Mathf.RoundToInt(strength * 0.8f); } }
                    }
                    break;
                case ToolId.Brush:
                    radius = 0.06f; strength = Mathf.RoundToInt(22 * tierMul);
                    if (hitN && hn.distance < maxDist)
                    {
                        var pr = World.I.PropAt(hn.collider);
                        if (pr != null && pr.v.dirt != null) { surf = pr.v.dirt; point = hn.point; }
                    }
                    if (surf == null && hitG && hg.distance < maxDist)
                    {
                        var ds = hg.collider.GetComponent<DirtSurface>();
                        if (ds != null && ds.layered) { surf = ds; layer = 0; point = hg.point; strength = Mathf.RoundToInt(strength * 0.35f); }
                    }
                    break;
                case ToolId.GravelVac:
                    radius = tier >= 3 ? 0.11f : tier == 2 ? 0.09f : 0.07f; strength = Mathf.RoundToInt(20 * tierMul);
                    if (hitN && hn.distance < maxDist)
                    {
                        var ds = hn.collider.GetComponent<DirtSurface>();
                        var t = World.I.TankOf(hn.collider);
                        if (ds != null && t != null && ds == t.v.gravel) { surf = ds; point = hn.point; }
                    }
                    break;
                case ToolId.Washer:
                    radius = tier >= 2 ? 0.16f : 0.12f; strength = Mathf.RoundToInt(30 * tierMul); maxDist = 6.5f;
                    if (hitN && hn.distance < maxDist)
                    {
                        var pr = World.I.PropAt(hn.collider);
                        bool drainedTank = aimTank != null && aimTank.level < 0.15f;
                        var ds = hn.collider.GetComponent<DirtSurface>();
                        if (pr != null && pr.v.dirt != null && (pr.tank < 0 || drainedTank || pr.slot >= 0)) { surf = pr.v.dirt; point = hn.point; }
                        else if (ds != null && drainedTank && aimTank != null && ds == aimTank.v.gravel) { surf = ds; point = hn.point; }
                    }
                    if (surf == null && hitG && hg.distance < maxDist)
                    {
                        var ds = hg.collider.GetComponent<DirtSurface>();
                        if (ds != null && ds.layered)
                        {
                            surf = ds; point = hg.point; layer = 1;
                            var t = World.I.TankOf(hg.collider);
                            if (t != null && t.level < 0.15f && ds.SampleAt(ds.ToLocal(point), 1) < 10) layer = 0;
                        }
                    }
                    if (aimPlayer != null && aimPlayer != np && In.LMB && gagCd <= 0) { gagCd = 0.3f; ulong id = aimPlayer.OwnerClientId; Cmd(w => w.B(TF.Cmd.Spray).U(id).F(1.6f)); }
                    break;
            }
            // HUD info
            if (surf != null)
            {
                targetName = surf.label + (layer == 0 && surf.layered ? " (inside)" : layer == 1 ? " (outside)" : "");
                targetClean = surf.layered && layer >= 0 ? surf.LayerClean01(layer) : surf.Clean01;
                if (highlighted != surf) { if (highlighted) highlighted.SetHighlight(0); highlighted = surf; }
                surf.SetHighlight(0.5f);
                prompt = "[LMB] " + (tool == ToolId.Washer ? "Blast" : tool == ToolId.GravelVac ? "Vacuum" : tool == ToolId.Scraper ? "Scrape" : "Scrub");
            }
            else
            {
                if (highlighted) { highlighted.SetHighlight(0); highlighted = null; }
                prompt = ItemDB.ToolHints[(int)tool];
                if (aimTank != null) prompt2 = TankInfo(aimTank);
            }
            bool active = In.LMB;
            if (active && tool == ToolId.Washer) { SprayFx(12f, 4); CamShake.Add(dt * 0.25f); }
            if (active && tool == ToolId.GravelVac && aimTank != null && surf != null)
            {
                waterTank = aimTank.id;
                waterAcc -= dt * 0.006f;
                murkAcc -= dt * 0.02f;
            }
            if (active && tool == ToolId.Brush && surf != null && aimTank != null && aimTank.level > 0.3f) { waterTank = aimTank.id; murkAcc += dt * 0.004f; }
            if (!active || surf == null) { lastValid = false; return active; }
            // fixed-rate stamping, interpolated along the swipe
            strokeTick += dt;
            const float tick = 1f / 30f;
            var local = surf.ToLocal(point);
            int removedTotal = 0;
            while (strokeTick >= tick)
            {
                strokeTick -= tick;
                if (lastValid && lastSurf == surf && (lastLocal - local).magnitude < 0.6f)
                {
                    float dist = (lastLocal - local).magnitude;
                    int steps = Mathf.Clamp(Mathf.CeilToInt(dist / (radius * 0.5f)), 1, 12);
                    for (int s = 1; s <= steps; s++) removedTotal += Stamp(surf, Vector3.Lerp(lastLocal, local, s / (float)steps), radius, strength / steps + 2, layer);
                }
                else removedTotal += Stamp(surf, local, radius, strength, layer);
                lastLocal = local; lastSurf = surf; lastValid = true;
            }
            if (removedTotal > 0)
            {
                scrubIntensity = Mathf.Clamp01(scrubIntensity + removedTotal / 800f);
                var n = (PlayerController.Cam.transform.position - point).normalized;
                switch (tool)
                {
                    case ToolId.Sponge: if (Random.value < 0.5f) Fx.Foam(point + n * 0.01f, n, 2); break;
                    case ToolId.Scraper: if (Random.value < 0.4f) Fx.Dust(point + n * 0.02f, n, new Color(0.35f, 0.55f, 0.25f), 2); break;
                    case ToolId.Brush: if (Random.value < 0.4f) Fx.Dust(point + n * 0.02f, n, new Color(0.3f, 0.5f, 0.2f), 2); break;
                    case ToolId.GravelVac: if (Random.value < 0.5f) Fx.Bubbles(point + Vector3.up * 0.03f, 2); break;
                    case ToolId.Washer: if (Random.value < 0.6f) Fx.Foam(point + n * 0.02f, n, 3); break;
                }
            }
            return true;
        }

        /// <summary>For the magnet scraper: the first glass pane along the ray whose inside still has dirt here.</summary>
        void PickGlass(Vector3 o, Vector3 d, int layer, float max, out DirtSurface surf, out Vector3 point)
        {
            surf = null; point = Vector3.zero;
            var hits = Physics.RaycastAll(o, d, max + 1.5f, 1 << Layers.Glass, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            DirtSurface first = null; Vector3 firstP = Vector3.zero;
            foreach (var h in hits)
            {
                var ds = h.collider.GetComponent<DirtSurface>();
                if (ds == null || !ds.layered) continue;
                if (first == null) { if (h.distance > max) return; first = ds; firstP = h.point; }
                if (ds.SampleAt(ds.ToLocal(h.point), layer) > 6) { surf = ds; point = h.point; return; }
            }
            surf = first; point = firstP;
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
            strokeCount = 0; strokes.Clear(); strokeSend = 0;
        }

        void UpdateLoops(bool using_)
        {
            float scrub = scrubIntensity;
            Sfx.Loop(0, (tool == ToolId.Scraper || tool == ToolId.Sponge || tool == ToolId.Brush) && using_ && scrub > 0.02f, 0.25f + scrub * 0.5f, tool == ToolId.Scraper ? 1.25f : tool == ToolId.Brush ? 1.5f : 0.9f + scrub * 0.2f);
            Sfx.Loop(1, tool == ToolId.Hose && using_, 0.5f, np.altUse ? 1.1f : 0.7f);
            Sfx.Loop(2, tool == ToolId.Washer && using_, 0.6f, 1f + scrub * 0.15f);
            Sfx.Loop(3, tool == ToolId.GravelVac && using_, 0.4f, 1f + scrub * 0.3f);
        }

        public static void ResetAll()
        {
            if (I != null) { I.strokeCount = 0; I.waterTank = -1; I.waterAcc = 0; I.murkAcc = 0; }
        }
    }

    /// <summary>First-person tool model with procedural animation.</summary>
    public class ViewModel : MonoBehaviour
    {
        public static ViewModel I;
        public Transform netBag, nozzle, head;
        public bool using_, alt, hit;
        public Vector3 hitPoint;
        public float scrub;
        GameObject model;
        ToolId cur = (ToolId)255;
        float equipT, swingT = 1, kick;
        Vector3 pos; Quaternion rot = Quaternion.identity;
        Vector2 sway;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }
        void Start() { SetTool(PlayerTools.I != null ? PlayerTools.I.tool : ToolId.Hands); }

        public void SetTool(ToolId t)
        {
            if (t == cur) return;
            cur = t;
            if (model) Destroy(model);
            model = ToolArt.Build(t, transform, true, Meta.I.ToolTier(t));
            netBag = nozzle = head = null;
            if (model != null)
            {
                Mats.SetLayerRecursive(model, Layers.ViewModel);
                foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (t == ToolId.Hose || t == ToolId.Washer) model.transform.localScale = Vector3.one * 0.75f;
                netBag = model.transform.Find("Bag");
                nozzle = model.transform.Find("Nozzle");
                head = model.transform.Find("Head");
            }
            equipT = 0;
        }

        public void Swing() { swingT = 0; }
        public void Kick(float k) { kick = Mathf.Max(kick, k); }

        static Vector3 Rest(ToolId t)
        {
            switch (t)
            {
                case ToolId.Hands: return new Vector3(0.2f, -0.26f, 0.42f);
                case ToolId.Net: return new Vector3(0.24f, -0.3f, 0.2f);
                case ToolId.Scraper: return new Vector3(0.2f, -0.24f, 0.28f);
                case ToolId.Sponge: return new Vector3(0.19f, -0.22f, 0.32f);
                case ToolId.GravelVac: return new Vector3(0.2f, -0.32f, 0.2f);
                case ToolId.Brush: return new Vector3(0.2f, -0.27f, 0.15f);
                case ToolId.Hose: return new Vector3(0.22f, -0.21f, 0.36f);
                case ToolId.Washer: return new Vector3(0.21f, -0.22f, 0.26f);
            }
            return new Vector3(0.2f, -0.25f, 0.35f);
        }
        static Vector3 RestRot(ToolId t)
        {
            switch (t)
            {
                case ToolId.Net: return new Vector3(-14, -6, 0);
                case ToolId.GravelVac: return new Vector3(28, -4, 0);
                case ToolId.Brush: return new Vector3(8, -5, 0);
                case ToolId.Scraper: return new Vector3(-4, -6, 0);
                case ToolId.Hands: return new Vector3(10, -10, 0);
            }
            return new Vector3(0, -4, 0);
        }

        void LateUpdate()
        {
            if (model == null) return;
            float dt = Time.deltaTime;
            equipT = Mathf.Min(1, equipT + dt * 4f);
            swingT = Mathf.Min(1, swingT + dt * 2.8f);
            kick = Mathf.Max(0, kick - dt * 4f);
            var look = In.Look * Options.Sens * 0.002f;
            sway = Vector2.Lerp(sway, new Vector2(Mathf.Clamp(-look.x, -1, 1), Mathf.Clamp(-look.y, -1, 1)), 1 - Mathf.Exp(-10 * dt));
            var pc = PlayerController.I;
            float spd = pc != null ? pc.Speed : 0;
            float bobT = Time.time * (6f + spd * 1.5f);
            float bobAmt = Mathf.Clamp01(spd / 5f) * (pc != null && pc.Grounded ? 1 : 0.2f);
            var rest = Rest(cur);
            var rrot = RestRot(cur);
            var p = rest + new Vector3(Mathf.Cos(bobT) * 0.012f, Mathf.Abs(Mathf.Sin(bobT)) * 0.014f, 0) * bobAmt + new Vector3(sway.x * 0.03f, sway.y * 0.03f, 0);
            var r = rrot + new Vector3(sway.y * 4f, -sway.x * 4f, sway.x * 3f);
            p.y -= (1 - Smooth(equipT)) * 0.35f;
            r.x += (1 - Smooth(equipT)) * 30f;
            // per tool use
            bool scrubTool = cur == ToolId.Scraper || cur == ToolId.Sponge || cur == ToolId.Brush || cur == ToolId.GravelVac;
            if (scrubTool && using_ && hit && head != null)
            {
                var cam = transform.parent;
                var target = cam.InverseTransformPoint(hitPoint);
                var headOff = Quaternion.Euler(rrot) * head.localPosition;
                var want = target - headOff;
                want.z = Mathf.Clamp(want.z, rest.z - 0.1f, rest.z + 0.9f);
                if ((want - rest).magnitude < 1.4f) p = Vector3.Lerp(p, want, 0.85f);
                float w = Time.time * 16f;
                p += new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0) * (0.008f + scrub * 0.012f);
                r += new Vector3(Mathf.Sin(w) * 3f, 0, Mathf.Cos(w) * 4f);
            }
            if (cur == ToolId.Net && swingT < 1)
            {
                float s = Mathf.Sin(swingT * Mathf.PI);
                p += new Vector3(-0.08f, 0.05f, 0.35f) * s;
                r += new Vector3(32, -12, -20) * s;
            }
            if ((cur == ToolId.Hose || cur == ToolId.Washer) && using_)
            {
                p += Random.insideUnitSphere * (cur == ToolId.Washer ? 0.004f : 0.0015f);
                p.z -= cur == ToolId.Washer ? 0.02f : 0.008f;
            }
            if (cur == ToolId.Hands && NetPlayer.Local != null)
            {
                if (World.I != null && World.I.HeldBy(NetBoot.LocalId) != null) { p += new Vector3(-0.08f, 0.04f, 0.05f); r += new Vector3(-20, 0, 0); }
                if (NetPlayer.Local.emote == 1) { p += new Vector3(0, 0.25f, 0.05f); r += new Vector3(-70, 0, Mathf.Sin(Time.time * 12) * 25); }
                if (NetPlayer.Local.emote == 3) { p += new Vector3(-0.05f, 0.3f, 0.1f); r += new Vector3(-80, 0, 0); }
            }
            p.z -= kick * 0.08f; r.x -= kick * 18f;
            pos = Vector3.Lerp(pos, p, 1 - Mathf.Exp(-18 * dt));
            rot = Quaternion.Slerp(rot, Quaternion.Euler(r), 1 - Mathf.Exp(-16 * dt));
            model.transform.localPosition = pos;
            model.transform.localRotation = rot;
            bool hide = UIState.PhoneOpen;
            if (model.activeSelf == hide) model.SetActive(!hide);
        }

        static float Smooth(float t) => t * t * (3 - 2 * t);
    }
}
