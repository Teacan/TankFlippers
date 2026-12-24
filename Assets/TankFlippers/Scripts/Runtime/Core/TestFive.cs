using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>High fives between two players: what does each of them see (TF_MODE=five Tools/lan.sh).</summary>
    public static partial class TestBot
    {
        struct FiveRound
        {
            public string name;
            public float host, join, dist;
            public ToolId toolH, toolJ;
            public bool box, fast, side;
            public int a, b;
        }

        static FiveRound[] FiveRounds = // (TF_MODE=fivechars: all the characters in pairs)
        {
            new FiveRound { name = "join answers", host = 0.6f, join = 1.6f, dist = 1.6f },
            new FiveRound { name = "host answers", host = 1.6f, join = 0.6f, dist = 1.6f },
            new FiveRound { name = "both at once", host = 1.0f, join = 1.0f, dist = 1.6f, fast = true },
            new FiveRound { name = "tools in hand", host = 0.6f, join = 1.6f, dist = 1.6f, toolH = ToolId.Sponge, toolJ = ToolId.Brush },
            new FiveRound { name = "2.6 m apart", host = 0.6f, join = 1.6f, dist = 2.6f, fast = true },
            new FiveRound { name = "a box to carry", host = 0.6f, join = 1.6f, dist = 1.4f, box = true },
            new FiveRound { name = "from the side", host = 0.6f, join = 1.6f, dist = 1.6f, side = true },
            new FiveRound { name = "nobody near", host = 0.6f, join = 1.6f, dist = 5f, fast = true },
        };
        const float FiveLen = 6f;
        static double Clock => (System.DateTime.UtcNow - new System.DateTime(2026, 1, 1)).TotalSeconds;

        /// <summary>Every character claps with another one (the host changes both bodies).</summary>
        public static void FiveChars()
        {
            var l = new List<FiveRound>();
            foreach (var (a, b) in new[] { (2, 3), (4, 5), (6, 7), (8, 9), (10, 11), (5, 7), (4, 10) })
                l.Add(new FiveRound { name = "looks " + a + " + " + b, host = 0.8f, join = 1.4f, dist = 1.7f, a = a, b = b });
            FiveRounds = l.ToArray();
        }

        public static IEnumerator FiveHost()
        {
            string mark = Path.Combine(Boot.ShotDir, "five_start.txt");
            if (File.Exists(mark)) File.Delete(mark);
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            World.I.TestHoldNpc = true;
            Meta.I.tutorialDone = true;
            World.I.S_Meta();
            World.I.Flush();
            float t = 0;
            while ((NetPlayer.All.Count < 2 || !NetPlayer.All.TrueForAll(p => p.Arrived)) && t < 45f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(2f);
            double start = Clock + 3;
            File.WriteAllText(mark, start.ToString("R"));
            yield return Fives(true, start);
            yield return new WaitForSeconds(3f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator FiveJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(6f);
            Session.Join("127.0.0.1");
            yield return WaitGame(30);
            string mark = Path.Combine(Boot.ShotDir, "five_start.txt");
            float t = 0;
            while (!File.Exists(mark) && t < 40f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.3f);
            yield return Fives(false, double.Parse(File.ReadAllText(mark)));
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>The two of them from the side, your own body too.</summary>
        static void FiveSide(bool on, NetPlayer a, NetPlayer b)
        {
            var cam = PlayerController.Cam;
            if (on) cam.cullingMask |= 1 << Layers.LocalPlayer;
            else cam.cullingMask &= ~(1 << Layers.LocalPlayer);
            foreach (var r in a.rig.rends) if (r != null)
                r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            var c = (a.transform.position + b.transform.position) * 0.5f + Vector3.up * 1.05f;
            var d = b.transform.position - a.transform.position;
            d.y = 0;
            PlayerController.CamPos = c + Vector3.Cross(Vector3.up, d.normalized) * 2.3f + Vector3.up * 0.25f;
            PlayerController.CamRot = Quaternion.LookRotation(c - PlayerController.CamPos);
            PlayerController.CamOverride = on;
            if (ViewModel.I != null) ViewModel.I.hideModel = on;
        }

        static IEnumerator Fives(bool host, double start)
        {
            string me = host ? "host" : "join";
            HUD.CloseAllPopups();
            int good = 0;
            bool all = true;
            var mid = World.I.root.TransformPoint(World.I.info.spawns[0]) + World.I.root.TransformDirection(Vector3.back) * 2.6f;
            var side = World.I.root.TransformDirection(Vector3.right);
            for (int i = 0; i < FiveRounds.Length; i++)
            {
                var r = FiveRounds[i];
                double t0 = start + i * FiveLen;
                NetPlayer other = null, self = NetPlayer.Local;
                foreach (var p in NetPlayer.All) if (!p.IsOwner) other = p;
                if (other == null)
                {
                    Log(me + ": nobody else is here");
                    all = false;
                    break;
                }
                PlayerTools.I.SetTool(host ? r.toolH : r.toolJ);
                HUD.CloseAllPopups();
                PlayerController.I.Teleport(mid + side * (host ? -0.5f : 0.5f) * r.dist, World.I.root.eulerAngles.y + (host ? 70f : -70f),
                    12f); // (not quite facing each other)
                PropRt box = null;
                if (r.box && host)
                {
                    box = World.I.S_SpawnProp(ItemDB.Package, self.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0,
                        0, 0, 0, NetBoot.LocalId);
                    World.I.Flush();
                }
                if (r.a != r.b && host) { self.nvChar.Value = r.a; other.nvChar.Value = r.b; }
                while (Clock < t0 + (r.a != r.b ? 0.5f : 0f)) yield return null;
                string tag = "five_" + i + "_" + (host ? "h" : "j");
                int before = Meta.I.Get(Stat.HighFives), seen = HighFive.Seen;
                float press = host ? r.host
                    : r.join, first = Mathf.Min(r.host, r.join), rest = other.rig.palmR.position.y - other.transform.position.y, top = 0f,
                    apart = 0f;
                bool pressed = false, waited = false;
                string prompt = "";
                HighFive.Hold = r.fast ? -1f : HighFive.Hit - 0.12f;
                while (Clock < t0 + FiveLen - 1.4f)
                {
                    float now = (float)(Clock - t0);
                    if (!pressed && now >= press)
                    {
                        pressed = true;
                        In.FakeKey = Key.H;
                        In.FakeKeyFrame = Time.frameCount + 1;
                    }
                    if (!waited && now >= first + 0.6f)
                    {
                        waited = true;
                        prompt = PlayerTools.I.prompt;
                        if (r.host != r.join || r.dist > 3f) yield return Boot.Shot(tag + "0");
                    }
                    if (HighFive.Seen > seen)
                    {
                        top = Mathf.Max(top, (other.fiveLeft ? other.rig.palmL : other.rig.palmR).position.y - other.transform.position.y);
                        if (self.fiveT > 0f && self.fiveT < HighFive.Off)
                        {
                            var d = other.transform.position - self.transform.position;
                            d.y = 0;
                            apart = d.magnitude;
                        }
                    }
                    if (HighFive.Hold >= 0f && self.fiveT >= HighFive.Hold - 0.001f)
                    {
                        if (r.side && host) FiveSide(true, self, other);
                        yield return new WaitForSeconds(0.3f);
                        yield return Boot.Shot(tag + "1");
                        HighFive.Hold = HighFive.Hit + 0.04f;
                        while (self.fiveT < HighFive.Hold - 0.001f && self.fiveT >= 0f) yield return null;
                        yield return null;
                        yield return Boot.Shot(tag + "2");
                        {
                            var d = other.transform.position - self.transform.position;
                            d.y = 0;
                            apart = d.magnitude;
                        }
                        HighFive.Hold = HighFive.Off + 0.12f;
                        while (self.fiveT < HighFive.Hold - 0.001f && self.fiveT >= 0f) yield return null;
                        yield return Boot.Shot(tag + "3");
                        HighFive.Hold = -1f;
                        if (r.side && host) FiveSide(false, self, other);
                    }
                    yield return null;
                }
                HighFive.Hold = -1f;
                int claps = Meta.I.Get(Stat.HighFives) - before, shown = HighFive.Seen - seen;
                bool far = r.dist > 3f;
                bool ok = far ? claps == 0 && shown == 0
                    : claps == 1 && shown == 1 && top > rest + 0.5f && HighFive.Gap < 0.05f && self.emote == 0 && self.fiveUp <= 0f;
                if (ok) good++; else all = false;
                Log(me + " " + r.name.PadRight(14) + " claps " + claps + ", played " + shown + ", " + apart.ToString("0.00")
                    + " m apart, the other's palm up to " + top.ToString("0.00") + " m (rest " + rest.ToString("0.00") + "), off by "
                    + (HighFive.Gap * 100f).ToString("0.0") + " cm, prompt '" + prompt + "'" + (ok ? "  OK" : "  FAIL"));
                if (box != null) { World.I.S_RemoveProp(box); World.I.Flush(); }
            }
            Log(me + ": " + good + " of " + FiveRounds.Length
                + (all ? "  FIVE" + me.ToUpper() + " OK" : "  FIVE" + me.ToUpper() + " FAIL"));
        }
    }
}
