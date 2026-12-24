using System;
using System.IO;
using Unity.Netcode;
using UnityEngine;

namespace TF
{
    /// <summary>The single replicated game object. Carries world events (server → clients), player commands
    /// (clients → server), the unreliable fish stream and dirt checksums.</summary>
    public class NetGame : NetworkBehaviour
    {
        public static NetGame I;
        public bool BlockJoins;
        const int Chunk = 12000;
        readonly MemoryStream rx = new MemoryStream();
        public static event Action OnReady;

        public override void OnNetworkSpawn()
        {
            I = this;
            if (IsServer)
            {
                NetworkManager.OnClientDisconnectCallback += OnClientLeft;
            }
            else
            {
                HelloRpc(NetBoot.Version);
            }
            OnReady?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && NetworkManager != null) NetworkManager.OnClientDisconnectCallback -= OnClientLeft;
            if (I == this) I = null;
        }

        int ClientCount => NetworkManager != null ? NetworkManager.ConnectedClientsIds.Count : 0;

        void OnClientLeft(ulong id)
        {
            if (World.I == null) return;
            World.I.OnPlayerLeft(id);
        }

        // ------------------------------------------------------------------ events
        public void Broadcast(byte[] data)
        {
            if (!IsSpawned || !IsServer || ClientCount <= 1) return;
            SendChunks(data, NoTarget);
        }

        public void BroadcastRaw(byte[] data) => Broadcast(data);

        const ulong NoTarget = ulong.MaxValue;

        void SendChunks(byte[] data, ulong to)
        {
            if (data == null || data.Length == 0) return;
            for (int off = 0; off < data.Length; off += Chunk)
            {
                int n = Math.Min(Chunk, data.Length - off);
                var seg = new byte[n];
                Buffer.BlockCopy(data, off, seg, 0, n);
                bool last = off + n >= data.Length;
                if (to == NoTarget) EvtRpc(seg, last);
                else EvtToRpc(seg, last, RpcTarget.Single(to, RpcTargetUse.Temp));
            }
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Reliable)]
        void EvtRpc(byte[] data, bool last) => Receive(data, last);

        [Rpc(SendTo.SpecifiedInParams, Delivery = RpcDelivery.Reliable)]
        void EvtToRpc(byte[] data, bool last, RpcParams p) => Receive(data, last);

        void Receive(byte[] seg, bool last)
        {
            if (IsServer) return;
            rx.Write(seg, 0, seg.Length);
            if (!last) return;
            var all = rx.ToArray();
            rx.SetLength(0);
            if (World.I != null) World.I.ApplyAll(all);
        }

        [Rpc(SendTo.Server, RequireOwnership = false, Delivery = RpcDelivery.Reliable)]
        void HelloRpc(string version, RpcParams p = default)
        {
            ulong id = p.Receive.SenderClientId;
            if (World.I == null) return;
            World.I.Flush();
            SendChunks(World.I.BuildSnapshot(), id);
            World.I.OnPlayerJoined(id);
        }

        // ------------------------------------------------------------------ commands
        public void Cmd(byte[] data)
        {
            if (!IsSpawned) return;
            if (IsServer) { World.I?.HandleCmd(NetworkManager.LocalClientId, data); }
            else CmdRpc(data);
        }

        [Rpc(SendTo.Server, RequireOwnership = false, Delivery = RpcDelivery.Reliable)]
        void CmdRpc(byte[] data, RpcParams p = default)
        {
            World.I?.HandleCmd(p.Receive.SenderClientId, data);
        }

        // ------------------------------------------------------------------ fish stream
        public void SendFish(byte[] d)
        {
            if (!IsSpawned || ClientCount <= 1) return;
            FishRpc(d);
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable)]
        void FishRpc(byte[] d) { World.I?.OnFishStream(d); }

        // ------------------------------------------------------------------ dirt consistency
        public void SendChecksums(byte[] d)
        {
            if (!IsSpawned || ClientCount <= 1) return;
            SumRpc(d);
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Reliable)]
        void SumRpc(byte[] d) { World.I?.OnChecksums(d); }

        public void RequestDirt(int sid)
        {
            if (IsServer) return;
            DirtReqRpc(sid);
        }

        [Rpc(SendTo.Server, RequireOwnership = false, Delivery = RpcDelivery.Reliable)]
        void DirtReqRpc(int sid, RpcParams p = default)
        {
            if (World.I == null) return;
            World.I.Flush();
            var b = World.I.DirtSnapshotOf(sid);
            if (b != null) SendChunks(b, p.Receive.SenderClientId);
        }

        // ------------------------------------------------------------------ physical gags
        public void Knock(ulong target, Vector3 impulse, string text)
        {
            if (target == NetworkManager.LocalClientId) { NetPlayer.Local?.Knocked(impulse, text); return; }
            KnockRpc(impulse, text, RpcTarget.Single(target, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, Delivery = RpcDelivery.Reliable)]
        void KnockRpc(Vector3 impulse, string text, RpcParams p) { NetPlayer.Local?.Knocked(impulse, text); }
    }
}
