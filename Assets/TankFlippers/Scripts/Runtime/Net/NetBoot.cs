using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace TF
{
    /// <summary>Creates and drives the NetworkManager. Solo play is a host bound to localhost.</summary>
    public static class NetBoot
    {
        public const string Version = "TF-1.0.21";
        public const ushort DefaultPort = 47770;
        public const int DiscoveryPort = 47777;
        /// <summary>The game port: <c>-tf_port N</c> moves test instances off the default so they can run next to a game
        /// someone is playing.</summary>
        public static ushort GamePort => ushort.TryParse(Boot.Arg("port", ""), out var p) && p > 0 ? p : DefaultPort;
        public const int MaxPlayers = 4;

        public static NetworkManager NM;
        public static UnityTransport UT;
        public static GameObject GamePrefab, PlayerPrefab;
        public static string LastError;
        /// <summary>The address the last join went to (for the error message and RETRY).</summary>
        public static string LastJoinIp;
        public static bool IsSolo;
        public static string LocalName = "Player";
        public static int LocalChar;
        public static event Action<string> OnFailed;

        // per-client info collected during approval
        public static readonly Dictionary<ulong, (string name, int ch)> Pending = new Dictionary<ulong, (string, int)>();

        public static bool IsServer => NM != null && NM.IsServer;
        public static ulong LocalId => NM != null ? NM.LocalClientId : 0;

        public static void Init()
        {
            if (NM != null) return;
            var go = new GameObject("Network");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.SetActive(false);
            UT = go.AddComponent<UnityTransport>();
            NM = go.AddComponent<NetworkManager>();
            NM.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = UT,
                ConnectionApproval = true,
                EnableSceneManagement = false,
                TickRate = 30,
                ClientConnectionBufferTimeout = 15,
                ProtocolVersion = 7,
            };
            GamePrefab = Resources.Load<GameObject>("NetPrefabs/TF_Game");
            PlayerPrefab = Resources.Load<GameObject>("NetPrefabs/TF_Player");
            go.SetActive(true);
            NM.NetworkConfig.PlayerPrefab = PlayerPrefab;
            NM.AddNetworkPrefab(GamePrefab);
            NM.AddNetworkPrefab(PlayerPrefab);
            NM.ConnectionApprovalCallback = Approve;
            NM.OnClientDisconnectCallback += OnDisconnect;
            NM.OnTransportFailure += () => Fail("Network transport failure.");
            UT.MaxPacketQueueSize = 512;
            UT.DisconnectTimeoutMS = 20000; // a slow PC stands still for a while when it loads a place
            UT.HeartbeatTimeoutMS = 500;
            UT.ConnectTimeoutMS = 1000;
            UT.MaxConnectAttempts = 12; // 12 s: relayed Hamachi/Tailscale links can be slow to answer
        }

        static void Fail(string why)
        {
            LastError = why;
            Debug.Log("[TF] Net failure: " + why);
            OnFailed?.Invoke(why);
        }

        static byte[] Payload()
        {
            var w = new W();
            w.Str(Version).Str(LocalName).B((byte)LocalChar);
            return w.ToArray();
        }

        static void Approve(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse resp)
        {
            string name = "Player";
            int ch = 0;
            string ver = "";
            try
            {
                var r = new R(req.Payload);
                ver = r.Str();
                name = r.Str();
                ch = r.B();
            }
            catch { }
            // a solo game listens on localhost only, but another copy of the game on this PC could still walk in
            if (IsSolo && req.ClientNetworkId != NetworkManager.ServerClientId)
            {
                resp.Approved = false;
                resp.Reason = "That's a solo game. The host has to pick HOST LAN GAME.";
                return;
            }
            if (ver != Version)
            {
                resp.Approved = false;
                resp.Reason = "Version mismatch (host " + Version + ", you " + ver + ")";
                return;
            }
            if (NM.ConnectedClientsIds.Count >= MaxPlayers)
            {
                resp.Approved = false;
                resp.Reason = "Crew is full (4/4).";
                return;
            }
            if (NetGame.I != null && NetGame.I.BlockJoins)
            {
                resp.Approved = false;
                resp.Reason = "Host is in a cutscene, try again.";
                return;
            }
            name = Sanitize(name);
            Pending[req.ClientNetworkId] = (name, CharArt.Clamp(ch));
            resp.Approved = true;
            resp.CreatePlayerObject = true;
            resp.Position = new Vector3(0, -50, 0);
            resp.Rotation = Quaternion.identity;
        }

        public static string Sanitize(string n)
        {
            n = (n ?? "").Trim();
            if (n.Length == 0) n = "Player";
            if (n.Length > 16) n = n.Substring(0, 16);
            n = n.Replace("<", "").Replace(">", "");
            return n;
        }

        static void OnDisconnect(ulong id)
        {
            if (NM == null) return;
            if (!NM.IsServer && (id == NM.LocalClientId || id == NetworkManager.ServerClientId))
            {
                string reason = NM.DisconnectReason;
                Fail(string.IsNullOrEmpty(reason) ? "Lost connection to host." : NetHelp.Explain(reason, LastJoinIp));
            }
        }

        public static bool StartHost(bool lan, ushort port = DefaultPort)
        {
            Init();
            LastError = null;
            IsSolo = !lan;
            UT.SetConnectionData(lan ? "0.0.0.0" : "127.0.0.1", port, lan ? "0.0.0.0" : "127.0.0.1");
            NM.NetworkConfig.ConnectionData = Payload();
            Pending.Clear();
            bool ok = NM.StartHost();
            if (!ok) { Fail("Could not start host on port " + port + "."); return false; }
            var g = UnityEngine.Object.Instantiate(GamePrefab);
            g.GetComponent<NetworkObject>().Spawn();
            if (lan) Discovery.StartAdvertising(port);
            return true;
        }

        public static bool StartClient(string ip, ushort port = DefaultPort)
        {
            Init();
            LastError = null;
            IsSolo = false;
            if (string.IsNullOrWhiteSpace(ip)) ip = "127.0.0.1";
            ip = ip.Trim();
            if (ip.Equals("localhost", StringComparison.OrdinalIgnoreCase)) ip = "127.0.0.1";
            if (!IPAddress.TryParse(ip, out _))
            {
                try
                {
                    var addrs = Dns.GetHostAddresses(ip);
                    foreach (var a in addrs) if (a.AddressFamily == AddressFamily.InterNetwork)
                    {
                        ip = a.ToString();
                        break;
                    }
                }
                catch { Fail("Unknown address: " + ip); return false; }
            }
            LastJoinIp = ip;
            UT.SetConnectionData(ip, port);
            NM.NetworkConfig.ConnectionData = Payload();
            bool ok = NM.StartClient();
            if (!ok) { Fail("Could not connect to " + ip + "."); return false; }
            return true;
        }

        public static string HostAddress()
        {
            if (cachedIp != null) return cachedIp;
            cachedIp = "?";
            var all = NetHelp.Addresses();
            if (all.Count > 0) return cachedIp = all[0].ip.ToString();
            try
            {
                foreach (var a in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                    if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))
                    {
                        cachedIp = a.ToString();
                        break;
                    }
            }
            catch { }
            return cachedIp;
        }

        static string cachedIp;

        public static int Rtt()
        {
            try
            {
                if (NM != null && UT != null && !NM.IsServer) return (int)UT.GetCurrentRtt(NetworkManager.ServerClientId);
            }
            catch { }
            return 0;
        }

        public static void Shutdown()
        {
            Discovery.StopAdvertising();
            // tell the crew why they're being sent home instead of letting them time out
            if (NM != null && NM.IsServer && NM.IsListening && NM.ConnectedClientsIds != null)
                foreach (var id in new List<ulong>(NM.ConnectedClientsIds))
                    if (id != NetworkManager.ServerClientId) NM.DisconnectClient(id, "The host ended the session.");
            if (NM != null && (NM.IsListening || NM.ShutdownInProgress == false)) NM.Shutdown();
        }
    }

    /// <summary>LAN discovery via UDP broadcast. Host answers "TF?" pings with its info.</summary>
    public static class Discovery
    {
        public class Found
        {
            public string ip;
            public ushort port;
            public string host;
            public int players;
            public string where;
            public float seen;
        }

        public static readonly List<Found> Hosts = new List<Found>();
        static UdpClient server, client;
        static ushort advPort;
        static readonly object lk = new object();

        public static void StartAdvertising(ushort gamePort)
        {
            StopAdvertising();
            advPort = gamePort;
            try
            {
                server = new UdpClient();
                server.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                server.Client.Bind(new IPEndPoint(IPAddress.Any, NetBoot.DiscoveryPort));
                server.BeginReceive(OnServerRecv, null);
            }
            catch (Exception e) { Debug.Log("[TF] discovery advertise failed: " + e.Message); server = null; }
        }

        public static void StopAdvertising()
        {
            try { server?.Close(); } catch { }
            server = null;
        }

        static void OnServerRecv(IAsyncResult ar)
        {
            var s = server;
            if (s == null) return;
            try
            {
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                var data = s.EndReceive(ar, ref ep);
                if (data.Length >= 3 && data[0] == (byte)'T' && data[1] == (byte)'F' && data[2] == (byte)'?')
                {
                    string info = "TF!|" + advPort + "|" + Info.hostName + "|" + Info.players + "|" + Info.where + "|" + NetBoot.Version;
                    var b = Encoding.UTF8.GetBytes(info);
                    s.Send(b, b.Length, ep);
                }
                s.BeginReceive(OnServerRecv, null);
            }
            catch { }
        }

        // updated by NetGame on the main thread
        public static class Info
        {
            public static volatile string hostName = "Host";
            public static volatile int players = 1;
            public static volatile string where = "Shop";
        }

        public static void Ping()
        {
            try
            {
                if (client == null)
                {
                    client = new UdpClient();
                    client.EnableBroadcast = true;
                    client.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
                    client.BeginReceive(OnClientRecv, null);
                }
                var b = Encoding.UTF8.GetBytes("TF?");
                client.Send(b, b.Length, new IPEndPoint(IPAddress.Broadcast, NetBoot.DiscoveryPort));
                // and once per network: 255.255.255.255 only leaves through one adapter, so Hamachi/ZeroTier hosts need their own
                foreach (var bc in NetHelp.Broadcasts())
                    try { client.Send(b, b.Length, new IPEndPoint(bc, NetBoot.DiscoveryPort)); } catch { }
                // also try localhost so two instances on one PC find each other
                client.Send(b, b.Length, new IPEndPoint(IPAddress.Loopback, NetBoot.DiscoveryPort));
            }
            catch (Exception e) { Debug.Log("[TF] discovery ping failed: " + e.Message); }
            lock (lk) Hosts.RemoveAll(h => Time.realtimeSinceStartup - h.seen > 6f && h.seen > 0);
        }

        static float now;
        public static void Tick() { now = Time.realtimeSinceStartup; }

        static void OnClientRecv(IAsyncResult ar)
        {
            var c = client;
            if (c == null) return;
            try
            {
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                var data = c.EndReceive(ar, ref ep);
                var str = Encoding.UTF8.GetString(data).Split('|');
                if (str.Length >= 6 && str[0] == "TF!")
                {
                    var f = new Found { ip = ep.Address.ToString(), port = ushort.Parse(str[1]), host = str[2], players = int.Parse(str[3]),
                        where = str[4] + (str[5] != NetBoot.Version ? " (other version)" : ""), seen = now };
                    lock (lk)
                    {
                        // prefer a real LAN address over loopback for the same host
                        var ex = Hosts.Find(h => h.host == f.host && h.port == f.port);
                        if (ex != null)
                        {
                            if (f.ip != "127.0.0.1" || ex.ip == "127.0.0.1") ex.ip = f.ip;
                            ex.players = f.players;
                            ex.where = f.where;
                            ex.seen = now;
                        }
                        else Hosts.Add(f);
                    }
                }
                c.BeginReceive(OnClientRecv, null);
            }
            catch { }
        }

        public static List<Found> Snapshot() { lock (lk) return new List<Found>(Hosts); }

        public static void StopPing()
        {
            try { client?.Close(); } catch { }
            client = null;
            lock (lk) Hosts.Clear();
        }
    }
}
