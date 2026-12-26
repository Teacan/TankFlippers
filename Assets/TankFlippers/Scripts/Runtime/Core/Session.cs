using System;
using System.IO;
using UnityEngine;

namespace TF
{
    /// <summary>Starting / joining / leaving games and the save files (host only).</summary>
    public static class Session
    {
        public static int Slot;
        public static bool NewGame;
        public static bool InGame => World.I != null;
        static bool hooked;
        static float autosave;
        const int SaveVersion = 3;

        public static string PathOf(int slot) => System.IO.Path.Combine(Application.persistentDataPath, "slot" + slot + ".tfsave");

        public class Summary
        {
            public bool exists;
            public string shop;
            public int day, money, level, debt, dex;
            public DateTime when;
        }

        public static Summary Peek(int slot)
        {
            var s = new Summary();
            try
            {
                var p = PathOf(slot);
                if (!File.Exists(p)) return s;
                var r = new R(File.ReadAllBytes(p));
                if (r.Str() != "TFSAVE") return s;
                int ver = r.I();
                if (ver != SaveVersion) return s;
                var m = new Meta();
                m.Read(new R(r.Bytes()));
                s.exists = true;
                s.shop = m.shopName;
                s.day = m.day;
                s.money = m.money;
                s.level = m.Level;
                s.debt = m.debt;
                s.dex = m.DexCount(3);
                s.when = File.GetLastWriteTime(p);
            }
            catch (Exception e) { Debug.LogWarning("[TF] save peek failed: " + e.Message); }
            return s;
        }

        public static void Delete(int slot)
        {
            try { File.Delete(PathOf(slot)); } catch { }
        }

        static void Hook()
        {
            if (hooked) return;
            hooked = true;
            NetGame.OnReady += OnNetReady;
            NetBoot.OnFailed += OnFailed;
        }

        public static void Host(int slot, bool lan)
        {
            Hook();
            Slot = slot;
            NetBoot.LocalName = NetBoot.Sanitize(Options.Name);
            NetBoot.LocalChar = Options.Char;
            if (!NetBoot.StartHost(lan, NetBoot.GamePort))
            {
                Menus.ShowError(NetBoot.LastError ?? "Could not start the game.");
                return;
            }
            Menus.Hide();
            if (lan) HUD.Toast("Hosting! Friends join at " + NetHelp.AddressLine() + ". Can't connect? Phone › Crew › ALLOW IN FIREWALL",
                ToastKind.Info);
        }

        public static void Join(string ip)
        {
            Hook();
            NetBoot.LocalName = NetBoot.Sanitize(Options.Name);
            NetBoot.LocalChar = Options.Char;
            joinIp = ip;
            Menus.ShowConnecting(ip);
        }

        /// <summary>Whom we are about to join. The town gets built first, a few steps per picture: built after connecting it froze this
        /// PC for up to 15 s, and the host took the guest for gone.</summary>
        static string joinIp;
        public static bool Preparing => joinIp != null;

        static void JoinStep()
        {
            if (!Locations.TownReady && Locations.Warm(40f)) return;
            string ip = joinIp;
            joinIp = null;
            if (!NetBoot.StartClient(ip, NetBoot.GamePort)) Menus.ShowError(NetBoot.LastError ?? "Could not connect.");
        }

        static void OnFailed(string why)
        {
            Leave(false);
            Menus.ShowError(why);
        }

        static void OnNetReady()
        {
            if (World.I == null)
            {
                var g = new GameObject("World");
                g.AddComponent<World>();
            }
            HUD.Create();
            Phone.Create();
            Menus.Hide();
            if (NetBoot.IsServer) StartServerWorld();
        }

        static void StartServerWorld()
        {
            var w = World.I;
            byte[] shop = null;
            NewGame = true;
            Meta.I = new Meta();
            try
            {
                var p = PathOf(Slot);
                if (File.Exists(p))
                {
                    var r = new R(File.ReadAllBytes(p));
                    if (r.Str() == "TFSAVE" && r.I() == SaveVersion)
                    {
                        Meta.I.Read(new R(r.Bytes()));
                        bool hasShop = r.Bo();
                        if (hasShop) shop = r.Bytes();
                        NewGame = false;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[TF] load failed, starting fresh: " + e.Message);
                Meta.I = new Meta();
                shop = null;
                NewGame = true;
            }
            if (NewGame)
            {
                Story.Intro();
                Jobs.GenerateBoard(Meta.I, new System.Random(Environment.TickCount));
            }
            if (Meta.I.job != null && Meta.I.active >= 0) { /* keep the accepted job, player starts at the shop */ }
            w.shopData = shop;
            w.S_LoadLocation(0, 1);
            w.LoadShop();
            w.S_Meta();
            w.Flush();
            Music.Play(0);
            if (NewGame) w.S_Popup("Welcome to " + Meta.I.shopName + "!",
                "Your great-uncle <b>Barnaby</b> left you his aquarium shop... and a <color=#d8364a><b>$25,000 debt</b></color> to <b>AquaCorp</b>.\n\n"
                    +
                "Clean tanks for clients, fix gear, sell fish and pay it off before Gillbert Sharkowitz turns the place into a sushi bar.\n\n"
                    +
                "<b>[TAB]</b> opens your phone: accept your first job there!\n<b>1-8 / mouse wheel</b> switch tools. <b>E</b> interact.");
            Save();
        }

        public static void Save()
        {
            if (!NetBoot.IsServer || World.I == null) return;
            try
            {
                var w = World.I;
                if (w.locId == 0) w.SaveShop();
                var o = new W();
                o.Str("TFSAVE").I(SaveVersion);
                var mw = new W();
                Meta.I.Write(mw);
                o.Bytes(mw.ToArray());
                o.Bo(w.shopData != null);
                if (w.shopData != null) o.Bytes(w.shopData);
                var p = PathOf(Slot);
                var tmp = p + ".tmp";
                File.WriteAllBytes(tmp, o.ToArray());
                if (File.Exists(p)) File.Delete(p);
                File.Move(tmp, p);
                Debug.Log("[TF] saved slot " + Slot);
            }
            catch (Exception e) { Debug.LogWarning("[TF] save failed: " + e.Message); }
        }

        public static void Tick(float dt)
        {
            if (joinIp != null) JoinStep();
            if (!NetBoot.IsServer || World.I == null) return;
            autosave += dt;
            if (autosave > 90f && World.I.locId == 0) { autosave = 0; Save(); }
        }

        /// <summary>Back to the title screen.</summary>
        public static void Leave(bool save = true)
        {
            if (save) Save();
            joinIp = null;
            Sfx.StopLoops();
            if (World.I != null)
            {
                World.I.ClearWorld();
                UnityEngine.Object.Destroy(World.I.gameObject);
                World.I = null;
            }
            NetBoot.Shutdown();
            if (HUD.I != null) HUD.Destroy_();
            if (Phone.I != null) UnityEngine.Object.Destroy(Phone.I.gameObject);
            UIState.PhoneOpen = UIState.PauseOpen = UIState.ChatOpen = UIState.PopupOpen = UIState.RepairOpen = UIState.BuilderOpen = false;
            if (PlayerController.Cam != null)
            {
                PlayerController.Cam.transform.SetParent(null);
                UnityEngine.Object.DontDestroyOnLoad(PlayerController.Cam.gameObject);
            }
            Menus.ShowTitle();
        }
    }
}
