using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>One per connected player. The owner simulates its own movement and streams it (unreliable, 20 Hz)
    /// to everyone else, who interpolate. Name + character are server-written network variables.</summary>
    public class NetPlayer : NetworkBehaviour
    {
        public static readonly List<NetPlayer> All = new List<NetPlayer>();
        public static NetPlayer Local;

        public static NetPlayer Get(ulong id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].OwnerClientId == id) return All[i];
            return null;
        }

        public readonly NetworkVariable<FixedString64Bytes> nvName = new NetworkVariable<FixedString64Bytes>("Player");
        public readonly NetworkVariable<int> nvChar = new NetworkVariable<int>(0);

        public string PlayerName => nvName.Value.ToString();
        public int CharId => nvChar.Value;

        // replicated state
        public float yaw, pitch, holdYaw, speed;
        bool rodeLast;
        public int tool;
        public int emote;
        /// <summary>The high five (see HighFive): how far the hand is up (0..1), seconds into the clap (-1 = none), with whom, which hand,
        /// how high it gets.</summary>
        [System.NonSerialized] public float fiveUp, fiveT = -1f, fiveTop = 1.55f;
        [System.NonSerialized] public ulong fiveWith;
        [System.NonSerialized] public bool fiveLeft;
        /// <summary>This player is shaking a food tin over a tank: where their hand is, and until when (see Feeding).</summary>
        [System.NonSerialized] public Vector3 feedHand;
        [System.NonSerialized] public float feedHandT;
        public bool grounded = true, crouch, usingTool, altUse;
        public bool toolEngaged;          // the tool is out in the world (on glass, in a tank) at AimPoint
        public Vector3 AimPoint;
        public Transform worldNetBag;     // the net's bag while it is dipped into a tank
        WorldTool remoteWt;
        Vector3 lastAim, aimVel;
        public bool revving; // at the wheel of the van with gas and brake down together
        /// <summary>Height of everybody's camera above their feet, standing and crouched (metres, full size).</summary>
        public const float EyeH = 1.5f, CrouchH = 1.0f;
        /// <summary>Body scale on every peer: 1 normally, World.TinyScale when shrunk (animated in between).</summary>
        public float scale = 1f;
        CapsuleCollider capsule;
        /// <summary>An arm short right now (null = both there).</summary>
        [System.NonSerialized] public HurtView hurt;

        public CharRig rig;
        int builtChar = -1;
        TextMeshPro tag;
        bool tagTalks; // the tag shows that they are talking
        float tagLift, tagLiftTarget; // name tag raised so it doesn't overlap a nearer player's tag
        static int declutterFrame = -1;
        static readonly List<NetPlayer> tagList = new List<NetPlayer>();
        static readonly List<Rect> tagRects = new List<Rect>();
        GameObject handTool;
        int handToolId = -1;
        float sendT;

        /// <summary>Where this remote player's own machine says they are (before the seat or a carrier's hand moves them).</summary>
        public Vector3 NetPos { get; private set; }
        bool netPosSet;
        /// <summary>They have finished loading and are really here (their first position has arrived).</summary>
        public bool Arrived => IsOwner || netPosSet;
        struct Snap { public float t; public Vector3 pos; public float yaw, pitch; }
        readonly List<Snap> buf = new List<Snap>();

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            if (IsServer)
            {
                if (NetBoot.Pending.TryGetValue(OwnerClientId, out var info))
                {
                    nvName.Value = info.name;
                    nvChar.Value = info.ch;
                }
                else if (IsOwner) { nvName.Value = NetBoot.LocalName; nvChar.Value = NetBoot.LocalChar; }
            }
            name = "Player_" + OwnerClientId;
            if (IsOwner)
            {
                Local = this;
                gameObject.layer = Layers.LocalPlayer;
                gameObject.AddComponent<PlayerController>();
            }
            else
            {
                gameObject.layer = Layers.Player;
                var cc = gameObject.AddComponent<CapsuleCollider>();
                cc.center = new Vector3(0, 0.9f, 0);
                cc.height = 1.8f;
                cc.radius = 0.32f;
                capsule = cc;
            }
            nvChar.OnValueChanged += (a, b) => BuildBody();
            nvName.OnValueChanged += (a, b) => { if (tag) tag.text = PlayerName; };
            BuildBody();
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            if (Local == this) Local = null;
            if (remoteWt != null) Destroy(remoteWt.gameObject);
            if (jet != null) Destroy(jet.gameObject);
        }

        void BuildBody()
        {
            if (builtChar == CharId && rig != null) return;
            if (rig != null) Destroy(rig.gameObject);
            builtChar = CharId;
            int layer = IsOwner ? Layers.LocalPlayer : Layers.Player;
            rig = CharArt.Build(transform, CharArt.PlayerLook(CharId), layer);
            rig.owner = this;
            if (IsOwner)
            {
                // first person: body only casts shadows
                foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            else
            {
                if (tag == null)
                {
                    var go = new GameObject("NameTag");
                    go.transform.SetParent(transform, false);
                    tag = go.AddComponent<TextMeshPro>();
                    tag.font = UIKit.Title;
                    tag.fontSize = 2.2f;
                    tag.alignment = TextAlignmentOptions.Center;
                    tag.rectTransform.sizeDelta = new Vector2(3, 0.6f);
                    tag.outlineWidth = 0.25f;
                    tag.outlineColor = new Color32(20, 20, 40, 255);
                }
                tag.transform.localPosition = new Vector3(0, rig.height + 0.4f, 0);
                tag.text = PlayerName;
                tag.color = CharArt.PlayerColors[CharArt.Clamp(CharId)];
            }
            handToolId = -1;
        }

        /// <summary>Once per frame: nearer players keep their tag where it is, farther ones whose tag would
        /// overlap on screen get theirs lifted just above it (stacked like a little sign post).</summary>
        static void DeclutterTags(Camera cam)
        {
            if (declutterFrame == Time.frameCount) return;
            declutterFrame = Time.frameCount;
            var list = tagList;
            list.Clear();
            foreach (var p in All)
                if (p != null && !p.IsOwner && p.tag != null && p.rig != null && p.tag.gameObject.activeInHierarchy)
                {
                    p.tagLiftTarget = 0;
                    list.Add(p);
                }
            if (list.Count < 2) return;
            var cp = cam.transform.position;
            list.Sort((a, b) => (a.transform.position - cp).sqrMagnitude.CompareTo((b.transform.position - cp).sqrMagnitude));
            var placed = tagRects;
            placed.Clear();
            float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            foreach (var p in list)
            {
                var basePos = p.transform.position + Vector3.up * (p.rig.height + 0.4f);
                var sp = cam.WorldToScreenPoint(basePos);
                if (sp.z <= 0.2f) continue;
                float ppm = cam.pixelHeight / (2f * sp.z * tanHalf); // pixels per metre at that distance
                var b = p.tag.textBounds.size;
                float w = Mathf.Max(0.4f, b.x + 0.1f) * ppm, h = Mathf.Max(0.22f, b.y + 0.05f) * ppm;
                float lift = 0;
                for (int pass = 0; pass < 6; pass++)
                {
                    var r = new Rect(sp.x - w * 0.5f, sp.y + lift * ppm - h * 0.5f, w, h);
                    bool moved = false;
                    foreach (var q in placed)
                        if (r.Overlaps(q))
                        {
                            lift += (q.yMax - r.yMin) / ppm + 0.02f;
                            moved = true;
                            break;
                        }
                    if (!moved) { placed.Add(r); break; }
                }
                p.tagLiftTarget = Mathf.Min(lift, 1.5f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsOwner)
            {
                sendT += dt;
                // (nothing to tell before the level stands)
                if (sendT >= 0.05f && World.I != null && World.I.synced && World.I.info != null)
                {
                    sendT = 0;
                    byte flags = (byte)((grounded ? 1 : 0) | (crouch ? 2 : 0) | (usingTool ? 4 : 0) | (altUse ? 8 : 0)
                        | (toolEngaged ? 16 : 0) | (revving ? 32 : 0));
                    StateRpc(transform.position, yaw, pitch, holdYaw, (byte)tool, (byte)emote, flags, AimPoint, speed);
                }
            }
            else
            {
                Interpolate();
                // while a joining player still builds the town their body would stand at the world's origin: not shown yet
                if (rig != null && rig.gameObject.activeSelf != netPosSet)
                {
                    rig.gameObject.SetActive(netPosSet);
                    if (tag) tag.gameObject.SetActive(netPosSet);
                    if (netPosSet && World.I != null && World.I.JustAppeared)
                    {
                        Fx.Smoke(transform.position + Vector3.up * 0.8f, 8);
                        Sfx.At(SfxId.Pop, transform.position);
                    }
                }
                // carried in someone's hand: sit on that hand on every screen
                var tr = World.I != null ? World.I.TinyOf(OwnerClientId) : null;
                if (tr != null && tr.state == World.TinyCarried)
                {
                    var h = Get(tr.holder);
                    if (h != null) transform.position = HoldPoint(h);
                }
                // riding in the van: sit in the seat of the van as this screen places it (the streamed position lags
                // behind a moving van, so a passenger used to stand somewhere in the cab or poke out of the bonnet).
                // The van itself follows the driver's NetPos, never this transform: the two would hold each other in place
                int vs = VanSeat;
                if (vs >= 0) transform.SetPositionAndRotation(VanDrive.I.SeatWorld(vs), Quaternion.Euler(0, VanDrive.I.Yaw, 0));
                int cs = CartSeat;
                if (cs >= 0) transform.SetPositionAndRotation(CartDrive.I.SeatWorld(cs), Quaternion.Euler(0, CartDrive.I.Yaw(cs / 2), 0));
                if (tag)
                {
                    var cam = Camera.main;
                    if (cam)
                    {
                        tag.transform.rotation = Quaternion.LookRotation(cam.transform.forward);
                        bool talks = VoiceChat.Talking(OwnerClientId);
                        if (talks != tagTalks)
                        {
                            tagTalks = talks;
                            tag.text = talks ? "<color=#ffffff>((</color> " + PlayerName + " <color=#ffffff>))</color>" : PlayerName;
                        }
                        DeclutterTags(cam);
                        tagLift = Mathf.Lerp(tagLift, tagLiftTarget, 1 - Mathf.Exp(-12f * dt));
                        if (rig != null)
                            tag.transform.localPosition = new Vector3(0, scale < 0.99f ? rig.height * scale + 0.1f
                                : rig.height + 0.4f + tagLift, 0);
                        tag.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(World.TinyScale, 1f, scale));
                        // fade out right in your face, like the NPC tags
                        float a = Mathf.Clamp01((Vector3.Distance(cam.transform.position, tag.transform.position) - 1.0f) / 0.8f);
                        // the crosshair label already names the player you aim at: don't show it twice
                        if (PlayerTools.I != null && PlayerTools.I.aimPlayer == this && PlayerTools.I.targetName == PlayerName) a = 0;
                        if (fiveT >= 0f || PhotoMode.On) a = 0; // (two palms are about to be there)
                        if (Mathf.Abs(tag.alpha - a) > 0.01f) tag.alpha = a;
                    }
                }
                UpdateRemoteFx(dt);
            }
            UpdateScale(dt);
            HighFive.Tick(this, dt);
            HurtView.Tick(this, dt);
            if (rig != null)
            {
                int seat = VanSeat, cart = CartSeat;
                if (cart >= 0) seat = cart % 2;
                // driving a decor vehicle (tiny diver): seated or standing on it, facing the way it goes
                int rideId = World.I != null ? World.I.RideOf(OwnerClientId) : -1;
                RideKind rk = rideId >= 0 && World.I.props.TryGetValue(rideId, out var rideP) ? Rides.KindOf(rideP.def.model) : default;
                bool riding = rk.mode != RideMode.None;
                rig.speed = seat >= 0 || riding ? 0f
                    : World.I != null && World.I.TinyState(OwnerClientId) == World.TinyLand ? speed / Mathf.Max(0.05f, scale)
                    : scale < 0.99f ? speed / Mathf.Lerp(0.22f, 1f, Mathf.InverseLerp(World.TinyScale, 1f, scale))
                    : speed;
                rig.grounded = grounded || seat >= 0 || riding;
                // seated in the van or on a golf cart: the driver holds the wheel, passengers sit back
                int em = seat == 0 ? 9 : seat > 0 ? 5 : riding ? rk.emote : emote;
                if (IsOwner && em == emote && PhotoMode.PoseNow >= 0) em = PhotoMode.PoseNow;
                if (rig.emote != em) { rig.emote = em; rig.emoteT = 0; }
                rig.hasLook = !IsOwner;
                rig.lookAt = EyePos + Aim * 3f;
                if (IsOwner && PhotoMode.LookAt.HasValue) { rig.hasLook = true; rig.lookAt = PhotoMode.LookAt.Value; }
                if (!IsOwner && rig.body) rig.transform.localRotation = Quaternion.identity;
                bool inTank = World.I != null && World.I.TinyState(OwnerClientId) == World.TinyTank;
                rig.swim = inTank && !riding ? 1f : 0f;
                if (!IsOwner && inTank && !riding)
                {
                    // swimming: lie flat when moving, a little kick
                    swimK = Mathf.Lerp(swimK, Mathf.Clamp01(speed / (0.15f * scale / World.TinyScale)), 1 - Mathf.Exp(-5f * dt));
                    // lie forward around the hips (the rig rolls and kicks by itself: CharRig.swim)
                    var rot = Quaternion.Euler(75f * swimK, 0, 0);
                    // the rig is scaled, its local position is not: a full-size pivot threw the tiny swimmer up into the air
                    var pivot = Vector3.up * (rig.height * 0.54f) * scale;
                    rig.transform.localRotation = rot;
                    rig.transform.localPosition = pivot - rot * pivot;
                }
                else if (swimK > 0) { swimK = 0; rig.transform.localPosition = Vector3.zero; }
                if (riding)
                {
                    rig.transform.rotation = Quaternion.Euler(0, Rides.HeadingOf(OwnerClientId, holdYaw), 0);
                    rig.transform.localPosition = Vector3.zero;
                    rodeLast = true;
                }
                else if (rodeLast)
                {
                    rodeLast = false;
                    rig.transform.localRotation = Quaternion.identity;
                    rig.transform.localPosition = Vector3.zero;
                }
                // tool in hand (the local player has a view model, except when a photo is taken from outside)
                bool dress = !IsOwner || PhotoMode.On;
                if (!dress && handToolId != -1)
                {
                    if (handTool) Destroy(handTool);
                    handTool = null;
                    handToolId = -1;
                }
                if (dress && handToolId != tool && rig.handR != null)
                {
                    if (handTool) Destroy(handTool);
                    handToolId = tool;
                    handTool = ToolArt.BuildHandModel((ToolId)tool, rig.handR);
                    if (handTool) Mats.SetLayerRecursive(handTool, IsOwner ? Layers.LocalPlayer : Layers.Player);
                }
                bool worldTool = !IsOwner && seat < 0 && !riding && UpdateRemoteWorldTool(Time.deltaTime);
                bool showHand = !worldTool && seat < 0 && !riding && !(NightView.I != null && NightView.I.RodUp(OwnerClientId, out _));
                if (handTool && handTool.activeSelf != showHand) handTool.SetActive(showHand);
                rig.gripping = handTool != null && handTool.activeSelf || worldTool;
                rig.armOverrideL = false;
                rig.grippingL = false;
                // (the local player too: their shadow carries the same way)
                bool free = em == 0 || em == 3;
                var carried = free && World.I != null ? World.I.HeldBy(OwnerClientId) : null;
                if (carried != null && carried.v != null && Carry.ThirdPerson(this, carried, out var ct))
                {
                    // carrying: the arms reach round the box / hang with the bucket / hold the thing out on a flat hand
                    rig.armTarget = Carry.ArmRot(rig.armR, ct.fistR ? rig.fistR : rig.palmR, ct.dirR, ct.palmR, true);
                    rig.armOverride = true;
                    rig.gripping = ct.fistR;
                    if (ct.left)
                    {
                        rig.armTargetL = Carry.ArmRot(rig.armL, rig.palmL, ct.dirL, ct.palmL, false);
                        rig.armOverrideL = true;
                    }
                }
                else if (!IsOwner && NightView.I != null && NightView.I.RodUp(OwnerClientId, out var rodDir))
                {
                    var dl = rig.armR.parent.InverseTransformDirection(rodDir);
                    rig.armTarget = Quaternion.FromToRotation(Vector3.down, dl);
                    rig.armOverride = true;
                    rig.gripping = true;
                }
                else if (!IsOwner && free && Time.time < feedHandT)
                {
                    var dl = rig.armR.parent.InverseTransformDirection((feedHand - rig.armR.position).normalized);
                    rig.armTarget = Quaternion.FromToRotation(Vector3.down, dl);
                    rig.armOverride = true;
                    rig.gripping = true;
                }
                else if (!IsOwner && tool != 0 && free)
                {
                    // reach the tool arm towards whatever the tool is doing
                    var target = worldTool && remoteWt != null ? remoteWt.grip.position : AimPoint;
                    var dir = target - rig.armR.position;
                    if (dir.sqrMagnitude < 0.01f) dir = Aim;
                    var dl = rig.armR.parent.InverseTransformDirection(dir.normalized);
                    var q = Quaternion.FromToRotation(Vector3.down, dl);
                    if (!usingTool && !worldTool) q = Quaternion.Euler(-80 + Mathf.Clamp(pitch, -60, 60), 0, 0);
                    rig.armTarget = q;
                    rig.armOverride = true;
                }
                else if (!IsOwner && World.I != null && World.I.CarriedBy(OwnerClientId) != World.NoOne)
                {
                    // a tiny friend on the palm: arm out in front
                    rig.armTarget = Quaternion.Euler(-75 + Mathf.Clamp(pitch, -40, 40), 0, 0);
                    rig.armOverride = true;
                }
                else if (hurt != null && free && tool == 0)
                {
                    // the hand that is left holds what is left of the other one
                    var dl = rig.armR.parent.InverseTransformDirection(hurt.transform.position + rig.body.forward * (0.17f * scale)
                        - rig.armR.position);
                    rig.armTarget = Quaternion.FromToRotation(Vector3.down, dl.normalized);
                    rig.armOverride = true;
                }
                else rig.armOverride = false;
            }
        }

        /// <summary>The van seat this player sits in on this screen (-1: not in the van).</summary>
        int VanSeat => VanDrive.I != null && World.I != null && World.I.InTown ? World.I.VanSeatOf(OwnerClientId) : -1;
        /// <summary>cart * 2 + seat of the golf cart this player sits in (-1: in none).</summary>
        int CartSeat => CartDrive.I != null && World.I != null ? World.I.CartSeatOf(OwnerClientId) : -1;

        static bool WorldToolKind(int t) => t == (int)ToolId.Sponge || t == (int)ToolId.Brush || t == (int)ToolId.GravelVac
            || t == (int)ToolId.Net || t == (int)ToolId.Hose || t == (int)ToolId.Mop || t == (int)ToolId.Glove
                || t == (int)WorldTool.BroomId;

        /// <summary>Shows another player's tool where they are using it (on the glass, in the tank).</summary>
        bool UpdateRemoteWorldTool(float dt)
        {
            aimVel = Vector3.Lerp(aimVel, (AimPoint - lastAim) / Mathf.Max(dt, 0.001f), 1 - Mathf.Exp(-8f * dt));
            lastAim = AimPoint;
            bool show = toolEngaged && WorldToolKind(tool) && World.I != null && World.I.root != null;
            if (!show)
            {
                if (remoteWt != null) remoteWt.Show(false);
                worldNetBag = null;
                return false;
            }
            byte ts = World.I.TinyState(OwnerClientId);
            bool tiny = ts == World.TinyTank || ts == World.TinyLand; // (a diver: shrunk, or at full size in a giant tank)
            var want = tiny && (ToolId)tool == ToolId.Brush ? WorldTool.HandBrushId : (ToolId)tool; // a tiny diver scrubs with a hand brush
            if (remoteWt == null || remoteWt.tool != want)
            {
                if (remoteWt != null) Destroy(remoteWt.gameObject);
                remoteWt = WorldTool.Create(want, Meta.I != null ? Meta.I.ToolTier(want) : 1, null, World.I.root);
            }
            remoteWt.SetScale(tiny ? scale : 1f);
            remoteWt.Show(true);
            TankView tv = null;
            foreach (var t in World.I.tanks.Values) if (t.v != null && t.v.InsideTank(AimPoint, -0.05f))
            {
                tv = t.v;
                break;
            }
            var eye = EyePos;
            var p = AimPoint;
            var n = -Aim;
            if ((ToolId)tool == WorldTool.BroomId)
            {
                worldNetBag = null;
                if (tv == null)
                {
                    remoteWt.Show(false);
                    return false;
                }
                var pan = World.I.HeldBy(OwnerClientId);
                remoteWt.PoseSweep(tv, p, eye, Time.time, pan != null ? pan.count / 100f : 0f, tv.spec.substrate & 63, null);
                return true;
            }
            if (Physics.Raycast(eye, (p - eye).normalized, out var hit, Vector3.Distance(eye, p) + 0.2f,
                Layers.M(Layers.Glass, Layers.Prop, Layers.Default), QueryTriggerInteraction.Ignore)
                && (hit.point - p).sqrMagnitude < 0.09f)
            {
                n = hit.normal;
                // scrubbing the inside of that pane
                if ((ToolId)tool == ToolId.Brush && hit.collider.gameObject.layer == Layers.Glass) n = -n;
            }
            if (tiny)
            {
                // a tiny diver's tool sits on the surface they scrub inside the tank
                switch ((ToolId)tool)
                {
                    case ToolId.Sponge: remoteWt.PoseSurface(p, n, 0.4f + Mathf.Sin(Time.time * 20f) * 0.1f); break;
                    case ToolId.Brush: remoteWt.PoseHandBrush(p, n, eye, 0.6f); break;
                    case ToolId.GravelVac:
                    {
                        var toEye = eye - p;
                        toEye.y = 0;
                        var ax = (Vector3.up + (toEye.sqrMagnitude > 1e-6f ? toEye.normalized : Vector3.back) * 0.6f).normalized;
                        remoteWt.PosePole(p + Vector3.down * 0.012f * scale, n, ax, Vector3.zero, 0.55f);
                        break;
                    }
                    default: remoteWt.Show(false); return false;
                }
                worldNetBag = null;
                return true;
            }
            // on a giant tank's glass: the pole tool
            if (World.I.HasGiants && (ToolId)tool == ToolId.Sponge)
                foreach (var t in World.I.tanks.Values)
                    if (t.v != null && t.v.Giant && t.v.DistTo(p) < 0.35f * t.v.K && Vector3.Distance(eye, p) > 1.2f)
                    {
                        if (Physics.Raycast(eye, (p - eye).normalized, out var gh, Vector3.Distance(eye, p) + 1f, 1 << Layers.Glass,
                            QueryTriggerInteraction.Ignore))
                            n = gh.normal;
                        var hands = transform.position + transform.rotation * new Vector3(0.22f, 1.2f, 0.45f);
                        remoteWt.PoseGiant(p, n, PlayerTools.GiantHead(t.v), 0.5f, hands, t.v.K, remoteWt.magnet);
                        worldNetBag = null;
                        return true;
                    }
            switch ((ToolId)tool)
            {
                case ToolId.Sponge:
                    remoteWt.PoseSurface(p, n, 0.4f + (Mathf.PerlinNoise(Time.time * 4f, OwnerClientId * 0.37f) - 0.5f) * 0.2f);
                    // Magnet Sponge on a pane: its inside pad rides along through the glass
                    if (remoteWt.magnet)
                        remoteWt.PoseInner(p - n * 0.013f, n, hit.collider != null && hit.collider.gameObject.layer == Layers.Glass
                            && (hit.point - p).sqrMagnitude < 0.09f);
                    break;
                case ToolId.Net:
                {
                    var pd = WorldTool.PoleDir(tv, p, eye, out float len);
                    remoteWt.PosePole(p, Vector3.up, pd, aimVel.sqrMagnitude > 0.01f ? aimVel : Aim, len);
                    break;
                }
                case ToolId.Glove:
                {
                    remoteWt.SetShut(World.I.CountFish(FC.Net, (int)OwnerClientId) > 0);
                    var pd = WorldTool.GloveDir(tv, p, eye, out float len);
                    remoteWt.PosePole(p, Vector3.up, pd, Aim, len);
                    break;
                }
                case ToolId.Mop:
                {
                    // the head flat on the floor at the aim point, the handle up to their hands
                    var hands = transform.position + Vector3.up * 1.05f + transform.right * 0.18f;
                    var pd = (hands - p).normalized;
                    float len = Mathf.Clamp(Vector3.Distance(hands, p) + 0.25f, 1.1f, 1.6f);
                    remoteWt.PoseMop(p, pd, aimVel.sqrMagnitude > 0.01f ? aimVel : Aim, len, Mathf.Sin(Time.time * 9f) * 6f);
                    break;
                }
                case ToolId.Hose:
                {
                    float up = tv != null ? tv.LocalToWorld(new Vector3(0, tv.glassBottom + tv.Inner.y + 0.02f, 0)).y - p.y : 0.5f;
                    var toUser = transform.position - p;
                    toUser.y = 0;
                    remoteWt.PosePole(p, Vector3.up, Vector3.up, -toUser, Mathf.Max(0.1f, up));
                    var floor = transform.position + (p - transform.position) * 0.4f;
                    floor.y = transform.position.y + 0.02f;
                    remoteWt.PoseTail(floor, toUser.sqrMagnitude > 1e-4f ? toUser.normalized : Vector3.back);
                    SiphonSeen(p, tv, dt);
                    break;
                }
                default:
                {
                    var pd = WorldTool.PoleDir(tv, p, eye, out float len);
                    remoteWt.PosePole(p, n, pd, Vector3.zero, len);
                    if ((ToolId)tool == ToolId.GravelVac)
                    {
                        var toUser = eye - p;
                        toUser.y = 0;
                        var floor = transform.position + (p - transform.position) * 0.35f;
                        floor.y = transform.position.y + 0.02f;
                        remoteWt.PoseTail(floor, toUser.sqrMagnitude > 1e-4f ? toUser.normalized : Vector3.back);
                    }
                    break;
                }
            }
            worldNetBag = (ToolId)tool == ToolId.Net || (ToolId)tool == ToolId.Glove ? remoteWt.bag : null;
            // the same suds, flakes and whirling stones as in their own view
            var ds = hit.collider != null ? hit.collider.GetComponent<DirtSurface>() : null;
            float work = (ToolId)tool == ToolId.GravelVac || (ToolId)tool == ToolId.Hose && altUse ? 1f : (ToolId)tool == ToolId.Hose ? 0f
                : Mathf.Clamp01(aimVel.magnitude / 0.45f);
            if ((ToolId)tool != ToolId.Net && (ToolId)tool != ToolId.Hose && (ToolId)tool != ToolId.Glove)
                ToolFx.Work((ToolId)tool, p, (ToolId)tool == ToolId.Mop ? Vector3.up
                    : n, Vector3.ClampMagnitude(aimVel, 2f),
                    ds != null && ds.layered && ds.SampleAt(ds.ToLocal(p), (ToolId)tool == ToolId.Sponge ? 1 : 0) < 8, 0.2f, tv != null, dt,
                    false, 1f, ds);
            remoteWt.Work(work, dt);
            if ((ToolId)tool == ToolId.GravelVac) remoteWt.SetClog(0.5f, dt);
            return true;
        }

        readonly SiphonFx siphonFx = new SiphonFx();
        float siphonBeat, siphonSeen;
        int siphonN;

        /// <summary>Their siphon: a gulp of water for each squeeze (about where they are with it), then it runs.</summary>
        void SiphonSeen(Vector3 intake, TankView tv, float dt)
        {
            if (Time.time - siphonSeen > 0.3f) { siphonFx.Reset(); siphonN = 0; siphonBeat = 0; }
            siphonSeen = Time.time;
            var top = tv != null ? new Vector3(intake.x, tv.LocalToWorld(new Vector3(0, tv.FloatLocal, 0)).y, intake.z) : intake;
            if (altUse ? siphonN < 3 : siphonN < 2 && (siphonBeat -= dt) <= 0)
            {
                siphonN = altUse ? 3 : siphonN + 1;
                siphonBeat = 0.55f;
                siphonFx.Squeeze(siphonN, intake, top);
            }
            siphonFx.Step(remoteWt, intake, top, altUse, 1f, dt);
        }

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable)]
        void StateRpc(Vector3 pos, float y, float p, float hy, byte tl, byte em, byte flags, Vector3 aim, float spd)
        {
            if (IsOwner) return;
            buf.Add(new Snap { t = Time.time, pos = pos, yaw = y, pitch = p });
            if (buf.Count > 20) buf.RemoveAt(0);
            holdYaw = hy;
            tool = tl;
            emote = em;
            AimPoint = aim;
            speed = spd;
            grounded = (flags & 1) != 0;
            crouch = (flags & 2) != 0;
            usingTool = (flags & 4) != 0;
            altUse = (flags & 8) != 0;
            toolEngaged = (flags & 16) != 0;
            revving = (flags & 32) != 0;
        }

        // ------------------------------------------------------------------ voice chat (see VoiceChat)
        public void SendVoice(byte[] d)
        {
            if (IsSpawned && IsOwner) VoiceRpc(d);
        }

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
        void VoiceRpc(byte[] d) => VoiceChat.Receive(this, d);

        void Interpolate()
        {
            if (buf.Count == 0) return;
            float rt = Time.time - 0.11f;
            int i = buf.Count - 1;
            while (i > 0 && buf[i - 1].t > rt) i--;
            Snap a, b;
            if (i == 0) a = b = buf[0];
            else { a = buf[i - 1]; b = buf[i]; }
            float k = b.t > a.t ? Mathf.Clamp01((rt - a.t) / (b.t - a.t)) : 1f;
            if (rt > buf[buf.Count - 1].t) { a = b = buf[buf.Count - 1]; k = 1; }
            var pos = Vector3.Lerp(a.pos, b.pos, k);
            // smoothed from its own last value, not from the transform: a seat or a carrier's hand may have moved that
            NetPos = !netPosSet || (NetPos - pos).sqrMagnitude > 25f ? pos : Vector3.Lerp(NetPos, pos, 1 - Mathf.Exp(-30 * Time.deltaTime));
            netPosSet = true;
            transform.position = NetPos;
            yaw = Mathf.LerpAngle(a.yaw, b.yaw, k);
            pitch = Mathf.LerpAngle(a.pitch, b.pitch, k);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            while (buf.Count > 2 && buf[1].t < rt - 0.5f) buf.RemoveAt(0);
        }

        Jet jet;
        float jetHeld, ringT;
        float squirtT;

        void UpdateRemoteFx(float dt)
        {
            if (!usingTool) jetHeld = 0f;
            else if (tool == (int)ToolId.Mister && World.I != null)
            {
                squirtT -= dt;
                if (squirtT <= 0)
                {
                    squirtT = 0.32f;
                    var nz = handTool != null ? handTool.transform.Find("Nozzle") : null;
                    PlayerTools.Squirt(nz != null ? nz.position : EyePos + Aim * 0.45f, Aim);
                    foreach (var t in World.I.tanks.Values) if (t.v != null && t.Land && t.v.DistTo(AimPoint) < 0.1f)
                    {
                        var c = t.v.WorldToLocal(AimPoint);
                        PlayerTools.MistInside(t.v, new Vector3(c.x * 0.8f, t.v.baseY + t.v.Inner.y * 0.55f, c.z * 0.5f));
                        break;
                    }
                }
            }
            bool spray = usingTool && (tool == 20 || tool == 21 || tool == (int)ToolId.Washer);
            if (spray)
            {
                var noz = handTool != null ? handTool.transform.Find("Nozzle") : null;
                var from = noz != null ? noz.position : handTool != null ? handTool.transform.position + Aim * 0.3f : EyePos + Aim * 0.5f;
                if (jet == null) jet = Jet.Create(World.I != null ? World.I.root : null);
                TankView into = null;
                if (tool != (int)ToolId.Washer && World.I != null) foreach (var t in World.I.tanks.Values)
                    if (t.v != null && t.v.InsideTank(AimPoint, -0.06f)) { into = t.v; break; }
                jetHeld += dt;
                PlayerTools.SprayJet(jet, from, AimPoint, EyePos, tool == (int)ToolId.Washer ? 12f : 7f, into, jetHeld, ref ringT, dt);
                if (Random.value < dt * 20f) Fx.Spray(from, Aim * (tool == (int)ToolId.Washer ? 9f : 6f), 1);
            }
        }

        // ------------------------------------------------------------------ geometry helpers
        public Vector3 EyePos => transform.position + Vector3.up * ((crouch ? CrouchH : EyeH) * scale);

        float swimK;

        /// <summary>Shrinks / grows the body towards what the world says (log-space, about half a second).</summary>
        void UpdateScale(float dt)
        {
            float want = World.I != null ? World.I.ScaleOf(OwnerClientId) : 1f;
            if (Mathf.Abs(scale - want) > 1e-4f)
            {
                float l = Mathf.MoveTowards(Mathf.Log(scale), Mathf.Log(want), dt * 6f);
                scale = Mathf.Exp(l);
                if (Mathf.Abs(scale - want) < 1e-3f) scale = want;
            }
            if (rig != null) rig.Fit(VanSeat >= 0 || CartSeat >= 0 || (World.I != null && World.I.RideOf(OwnerClientId) >= 0));
            if (rig != null && Mathf.Abs(rig.transform.localScale.x - scale) > 1e-5f) rig.transform.localScale = Vector3.one * scale;
            // shrunk players have no collider: they are picked by PlayerOnRay, and must not block aiming at the tank
            // they sit in (or the one their carrier looks at)
            if (capsule != null && capsule.enabled != (want > 0.99f)) capsule.enabled = want > 0.99f;
            if (capsule != null && Mathf.Abs(capsule.height - 1.8f * scale) > 1e-4f)
            {
                capsule.center = new Vector3(0, 0.9f * scale, 0);
                capsule.height = 1.8f * scale;
                capsule.radius = 0.32f * scale;
            }
        }

        /// <summary>Where a tiny player carried by `h` sits (their feet): on the palm, in front of the holder.</summary>
        public static Vector3 HoldPoint(NetPlayer h)
        {
            if (h.IsOwner && PlayerController.Cam != null)
            {
                var c = PlayerController.Cam.transform;
                return c.TransformPoint(new Vector3(0.075f, -0.15f, 0.33f));
            }
            if (h.rig != null && h.rig.handR != null) return h.rig.handR.position + Vector3.up * 0.04f;
            return h.EyePos + h.Aim * 0.45f - Vector3.up * 0.35f;
        }

        public Vector3 Aim => Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;

        public (Vector3 pos, Quaternion rot) HoldPoint(PropRt p)
        {
            if (IsOwner && PlayerTools.I != null && PlayerTools.I.InspectPose(p, out var ip, out var ir)) return (ip, ir);
            if (IsOwner && PlayerTools.I != null && PlayerTools.I.PlacePose(p, out var pp, out var pr)) return (pp, pr);
            if (IsOwner && !Carry.ShowSelf && PlayerController.Cam != null)
                return Carry.FirstPerson(PlayerController.Cam.transform, holdYaw, p);
            if (Carry.ThirdPerson(this, p, out var cr)) return (cr.pos, cr.rot);
            var b = p.v.mf != null && p.v.mf.sharedMesh != null ? p.v.mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.3f);
            float size = b.extents.magnitude * p.def.scale;
            float dist = 0.7f + size * 1.2f;
            var eye = EyePos;
            if (IsOwner && PlayerController.Cam != null) eye = PlayerController.Cam.transform.position;
            var dir = Aim;
            var pos = eye + dir * dist + Vector3.down * (0.15f + size * 0.3f);
            pos -= Vector3.up * b.center.y * p.def.scale;
            var rot = Quaternion.Euler(0, yaw + holdYaw, 0);
            return (pos, rot);
        }

        /// <summary>Where a carried trailer hose plugs into the nozzle in this player's hand.</summary>
        public Vector3 HoseHandPoint()
        {
            if (IsOwner && ViewModel.I != null && ViewModel.I.hoseIn != null && ViewModel.I.hoseIn.gameObject.activeInHierarchy)
                return ViewModel.I.hoseIn.position;
            if (handTool != null)
            {
                var t = handTool.transform.Find("HoseIn");
                if (t != null) return t.position;
            }
            if (IsOwner && PlayerController.Cam != null)
                return PlayerController.Cam.transform.TransformPoint(new Vector3(0.2f, -0.4f, 0.3f));
            return transform.position + Vector3.up * 1.0f + transform.forward * 0.3f + transform.right * 0.25f;
        }

        public bool NetInWorld => worldNetBag != null && worldNetBag.gameObject.activeInHierarchy;

        public (Vector3 pos, Quaternion rot) NetBagPoint()
        {
            if (NetInWorld) return (worldNetBag.position, worldNetBag.rotation);
            if (IsOwner && ViewModel.I != null && ViewModel.I.netBag != null)
                return (ViewModel.I.netBag.position, ViewModel.I.netBag.rotation);
            if (handTool != null)
            {
                var t = handTool.transform.Find("Bag");
                if (t != null) return (t.position, t.rotation);
            }
            return (EyePos + Aim * 0.9f, Quaternion.Euler(0, yaw, 0));
        }

        public void Knocked(Vector3 impulse, string text)
        {
            if (!IsOwner) return;
            var pc = GetComponent<PlayerController>();
            if (pc != null) pc.Knock(impulse);
            HUD.Toast(text, ToastKind.Bad);
            CamShake.Add(0.6f);
        }
    }
}
