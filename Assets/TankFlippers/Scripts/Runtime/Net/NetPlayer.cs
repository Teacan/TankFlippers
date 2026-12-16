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
        public int tool;
        public int emote;
        public bool grounded = true, crouch, usingTool, altUse;
        public Vector3 AimPoint;
        public float eyeHeight = 1.62f;

        public CharRig rig;
        int builtChar = -1;
        TextMeshPro tag;
        GameObject handTool; int handToolId = -1;
        float sendT;
        ParticleSystem sprayFx;

        struct Snap { public float t; public Vector3 pos; public float yaw, pitch; }
        readonly List<Snap> buf = new List<Snap>();

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            if (IsServer)
            {
                if (NetBoot.Pending.TryGetValue(OwnerClientId, out var info)) { nvName.Value = info.name; nvChar.Value = info.ch; }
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
                cc.center = new Vector3(0, 0.9f, 0); cc.height = 1.8f; cc.radius = 0.32f;
            }
            nvChar.OnValueChanged += (a, b) => BuildBody();
            nvName.OnValueChanged += (a, b) => { if (tag) tag.text = PlayerName; };
            BuildBody();
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            if (Local == this) Local = null;
        }

        void BuildBody()
        {
            if (builtChar == CharId && rig != null) return;
            if (rig != null) Destroy(rig.gameObject);
            builtChar = CharId;
            int layer = IsOwner ? Layers.LocalPlayer : Layers.Player;
            rig = CharArt.Build(transform, CharArt.PlayerLook(CharId), layer);
            if (IsOwner)
            {
                // first person: body only casts shadows
                foreach (var r in rig.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            else
            {
                if (tag == null)
                {
                    var go = new GameObject("NameTag");
                    go.transform.SetParent(transform, false);
                    tag = go.AddComponent<TextMeshPro>();
                    tag.font = UIKit.Title; tag.fontSize = 2.2f; tag.alignment = TextAlignmentOptions.Center;
                    tag.rectTransform.sizeDelta = new Vector2(3, 0.6f);
                    tag.outlineWidth = 0.25f; tag.outlineColor = new Color32(20, 20, 40, 255);
                }
                tag.transform.localPosition = new Vector3(0, rig.height + 0.4f, 0);
                tag.text = PlayerName;
                tag.color = CharArt.PlayerColors[Mathf.Clamp(CharId, 0, 3)];
            }
            handToolId = -1;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsOwner)
            {
                sendT += dt;
                if (sendT >= 0.05f)
                {
                    sendT = 0;
                    byte flags = (byte)((grounded ? 1 : 0) | (crouch ? 2 : 0) | (usingTool ? 4 : 0) | (altUse ? 8 : 0));
                    StateRpc(transform.position, yaw, pitch, holdYaw, (byte)tool, (byte)emote, flags, AimPoint, speed);
                }
            }
            else
            {
                Interpolate();
                if (tag)
                {
                    var cam = Camera.main;
                    if (cam) tag.transform.rotation = Quaternion.LookRotation(cam.transform.forward);
                }
                UpdateRemoteFx(dt);
            }
            if (rig != null)
            {
                rig.speed = speed;
                rig.grounded = grounded;
                rig.scrub = usingTool && tool >= 2 && tool <= 5 ? 1 : 0;
                if (rig.emote != emote) { rig.emote = emote; rig.emoteT = 0; }
                rig.hasLook = !IsOwner;
                rig.lookAt = EyePos + Aim * 3f;
                if (!IsOwner && rig.body) rig.transform.localRotation = Quaternion.identity;
                // tool in hand (remote only - local has a view model)
                if (!IsOwner && handToolId != tool && rig.handR != null)
                {
                    if (handTool) Destroy(handTool);
                    handToolId = tool;
                    handTool = ToolArt.BuildHandModel((ToolId)tool, rig.handR);
                    if (handTool) Mats.SetLayerRecursive(handTool, Layers.Player);
                }
                if (!IsOwner && rig.armR)
                {
                    // point the tool arm where the player aims
                    if (tool != 0 && emote == 0)
                    {
                        float p = Mathf.Clamp(pitch, -60, 60);
                        rig.armR.localRotation = Quaternion.Slerp(rig.armR.localRotation, Quaternion.Euler(-80 + p, 0, 0), 1 - Mathf.Exp(-12 * dt));
                    }
                }
            }
        }

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable)]
        void StateRpc(Vector3 pos, float y, float p, float hy, byte tl, byte em, byte flags, Vector3 aim, float spd)
        {
            if (IsOwner) return;
            buf.Add(new Snap { t = Time.time, pos = pos, yaw = y, pitch = p });
            if (buf.Count > 20) buf.RemoveAt(0);
            holdYaw = hy; tool = tl; emote = em; AimPoint = aim; speed = spd;
            grounded = (flags & 1) != 0; crouch = (flags & 2) != 0; usingTool = (flags & 4) != 0; altUse = (flags & 8) != 0;
        }

        void Interpolate()
        {
            if (buf.Count == 0) return;
            float rt = Time.time - 0.11f;
            int i = buf.Count - 1;
            while (i > 0 && buf[i - 1].t > rt) i--;
            Snap a, b;
            if (i == 0) { a = b = buf[0]; }
            else { a = buf[i - 1]; b = buf[i]; }
            float k = b.t > a.t ? Mathf.Clamp01((rt - a.t) / (b.t - a.t)) : 1f;
            if (rt > buf[buf.Count - 1].t) { a = b = buf[buf.Count - 1]; k = 1; }
            var pos = Vector3.Lerp(a.pos, b.pos, k);
            if ((transform.position - pos).sqrMagnitude > 25f) transform.position = pos;
            else transform.position = Vector3.Lerp(transform.position, pos, 1 - Mathf.Exp(-30 * Time.deltaTime));
            yaw = Mathf.LerpAngle(a.yaw, b.yaw, k); pitch = Mathf.LerpAngle(a.pitch, b.pitch, k);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            while (buf.Count > 2 && buf[1].t < rt - 0.5f) buf.RemoveAt(0);
        }

        void UpdateRemoteFx(float dt)
        {
            bool spray = usingTool && (tool == (int)ToolId.Hose || tool == (int)ToolId.Washer);
            if (spray)
            {
                var from = handTool != null ? handTool.transform.position + Aim * 0.3f : EyePos + Aim * 0.5f;
                Fx.Spray(from, Aim * (tool == (int)ToolId.Washer ? 9f : 5f), tool == (int)ToolId.Washer ? 4 : 2);
            }
        }

        // ------------------------------------------------------------------ geometry helpers
        public Vector3 EyePos => transform.position + Vector3.up * (crouch ? 1.1f : eyeHeight);
        public Vector3 Aim => Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;

        public (Vector3 pos, Quaternion rot) HoldPoint(PropRt p)
        {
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

        public (Vector3 pos, Quaternion rot) NetBagPoint()
        {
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
