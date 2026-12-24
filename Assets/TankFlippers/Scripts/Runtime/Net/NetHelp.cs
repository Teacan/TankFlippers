using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

namespace TF
{
    /// <summary>Help for playing over the internet with a virtual LAN (Hamachi, Tailscale, ZeroTier, Radmin):
    /// lists this PC's addresses per network, the directed broadcast addresses for discovery, a readable
    /// "can't reach the host" message, and a one-click Windows Firewall rule for the game (asks for admin).</summary>
    public static class NetHelp
    {
        public struct Addr { public string kind; public IPAddress ip; public IPAddress broadcast; }

        static List<Addr> cache;
        static float cacheT = -99;

        /// <summary>This PC's IPv4 addresses, labelled LAN / Hamachi / Tailscale / ZeroTier / Radmin / VPN. Cached for 10 s.</summary>
        public static List<Addr> Addresses()
        {
            if (cache != null && Time.realtimeSinceStartup - cacheT < 10f) return cache;
            var list = new List<Addr>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    string kind = Kind(ni.Name + " " + ni.Description);
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        var ip = ua.Address;
                        if (ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip)) continue;
                        var b = ip.GetAddressBytes();
                        if (b[0] == 169 && b[1] == 254) continue; // no DHCP: not reachable by anyone
                        string k = kind;
                        if (k == "LAN" && b[0] == 100 && b[1] >= 64 && b[1] < 128) k = "Tailscale";
                        if (k == "LAN" && b[0] == 25) k = "Hamachi";
                        IPAddress bc = null;
                        try
                        {
                            var m = ua.IPv4Mask;
                            if (m != null && !m.Equals(IPAddress.Any) && !m.Equals(IPAddress.Broadcast))
                            {
                                var mb = m.GetAddressBytes();
                                var o = new byte[4];
                                for (int i = 0; i < 4; i++) o[i] = (byte)(b[i] | ~mb[i]);
                                bc = new IPAddress(o);
                            }
                        }
                        catch { }
                        list.Add(new Addr { kind = k, ip = ip, broadcast = bc });
                    }
                }
            }
            catch (Exception e) { UnityEngine.Debug.Log("[TF] address scan failed: " + e.Message); }
            // real LAN first, then the virtual networks
            list.Sort((x, y) => Rank(x.kind).CompareTo(Rank(y.kind)));
            cache = list;
            cacheT = Time.realtimeSinceStartup;
            return list;
        }

        static int Rank(string k) => k == "LAN" ? 0 : k == "Hamachi" ? 1 : k == "Tailscale" ? 2 : 3;

        static string Kind(string s)
        {
            s = s.ToLowerInvariant();
            if (s.Contains("hamachi")) return "Hamachi";
            if (s.Contains("tailscale")) return "Tailscale";
            if (s.Contains("zerotier")) return "ZeroTier";
            if (s.Contains("radmin")) return "Radmin";
            if (s.Contains("vpn") || s.Contains("wireguard") || s.Contains("tap-windows")) return "VPN";
            return "LAN";
        }

        /// <summary>"LAN 192.168.2.10 · Hamachi 25.1.2.3": every address friends could join at.</summary>
        public static string AddressLine(string sep = " · ")
        {
            var l = Addresses();
            if (l.Count == 0) return NetBoot.HostAddress();
            var parts = new List<string>();
            foreach (var a in l) parts.Add(a.kind + " " + a.ip);
            return string.Join(sep, parts);
        }

        /// <summary>Directed broadcast addresses of every network (a plain 255.255.255.255 only leaves through one adapter,
        /// so hosts on Hamachi or ZeroTier would never answer).</summary>
        public static List<IPAddress> Broadcasts()
        {
            var r = new List<IPAddress>();
            foreach (var a in Addresses()) if (a.broadcast != null && !r.Contains(a.broadcast)) r.Add(a.broadcast);
            return r;
        }

        // ------------------------------------------------------------------ errors

        /// <summary>Turns Unity Transport's connect timeout into something a player can act on.</summary>
        public static string Explain(string raw, string ip)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            if (raw.Contains("MaxConnectionAttempts") || raw.Contains("maximum connection attempts"))
                return "Couldn't reach the host at <b>" + (string.IsNullOrEmpty(ip) ? "?" : ip) + "</b>. Nothing answered.\n\n"
                    + "• The host must start with <b>HOST LAN GAME</b>. Solo games can't be joined.\n"
                    + "• The host's <b>Windows Firewall</b> must let Tank Flippers in. Hamachi and Tailscale count as <b>public</b> "
                    + "networks, which Windows blocks by default. Host: <b>Phone › Crew › ALLOW IN FIREWALL</b>.\n"
                    + "• Type the address shown in the host's Crew app (Hamachi 25.x.x.x, Tailscale 100.x.x.x).\n"
                    + "• Both of you need the same build.";
            return raw;
        }

        // ------------------------------------------------------------------ firewall

        /// <summary>Path of the running game exe, or null in the editor / on other platforms.</summary>
        public static string ExePath
        {
            get
            {
                if (Application.isEditor || Application.platform != RuntimePlatform.WindowsPlayer) return null;
                try
                {
                    var p = Process.GetCurrentProcess().MainModule.FileName;
                    if (!string.IsNullOrEmpty(p)) return p;
                }
                catch { }
                try
                {
                    var d = Application.dataPath; // ...\TankFlippers_Data
                    if (d.EndsWith("_Data")) return d.Substring(0, d.Length - 5).Replace('/', '\\') + ".exe";
                }
                catch { }
                return null;
            }
        }

        public static bool CanFixFirewall => ExePath != null;

        /// <summary>The elevated command: drop every rule Windows made for this exe (the "Allow access?" dialog creates
        /// BLOCK rules for unticked network types, and block wins over allow), then allow it in on every network type.</summary>
        public static string FirewallCommand(string exe)
        {
            return "netsh advfirewall firewall delete rule name=all program=\"" + exe + "\""
                + " & netsh advfirewall firewall add rule name=\"Tank Flippers\" dir=in action=allow program=\"" + exe
                + "\" enable=yes profile=any";
        }

        static volatile int fwResult; // 0 idle, 1 running, 2 ok, 3 failed, 4 cancelled
        public static bool FirewallBusy => fwResult == 1;

        /// <summary>Shows Windows' admin prompt and adds the rule. The result arrives as a toast.</summary>
        public static void FixFirewall()
        {
            var exe = ExePath;
            if (exe == null) { HUD.Toast("Only works in the built game on Windows.", ToastKind.Warn); return; }
            if (fwResult == 1) return;
            fwResult = 1;
            Runner.Ensure();
            var psi = new ProcessStartInfo
            {
                FileName = Environment.SystemDirectory + "\\cmd.exe",
                Arguments = "/s /c \"" + FirewallCommand(exe) + "\"",
                Verb = "runas",
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            UnityEngine.Debug.Log("[TF] firewall fix: " + psi.Arguments);
            var th = new System.Threading.Thread(() =>
            {
                try
                {
                    using (var p = Process.Start(psi))
                    {
                        if (p == null) { fwResult = 3; return; }
                        p.WaitForExit(30000);
                        fwResult = p.HasExited && p.ExitCode == 0 ? 2 : 3;
                    }
                }
                catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == 1223) { fwResult = 4; } // admin prompt declined
                catch (Exception e) { UnityEngine.Debug.Log("[TF] firewall fix failed: " + e.Message); fwResult = 3; }
            }) { IsBackground = true };
            th.Start();
        }

        /// <summary>Reports the firewall result on the main thread.</summary>
        class Runner : MonoBehaviour
        {
            static Runner inst;

            public static void Ensure()
            {
                if (inst != null) return;
                var go = new GameObject("NetHelp");
                DontDestroyOnLoad(go);
                inst = go.AddComponent<Runner>();
            }

            void Update()
            {
                int r = fwResult;
                if (r < 2) return;
                fwResult = 0;
                UnityEngine.Debug.Log("[TF] firewall fix result " + r);
                if (r == 2) HUD.Toast("Firewall rule added. Friends on LAN, Hamachi and Tailscale can join now.", ToastKind.Good);
                else if (r == 4) HUD.Toast("Cancelled: Windows needs admin rights to change the firewall.", ToastKind.Warn);
                else HUD.Toast(
                    "Couldn't add the firewall rule. Allow Tank Flippers in Windows Security › Firewall › Allow an app (tick Private AND Public).",
                    ToastKind.Bad);
            }
        }
    }
}
