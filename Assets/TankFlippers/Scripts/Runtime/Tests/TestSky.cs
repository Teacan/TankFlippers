using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>The town's clock, its light and its weather (-tf_test sky; -tf_what rules | day | weather | job picks one).</summary>
    public static partial class TestBot
    {
        static bool skyBad;

        static void SkyCheck(string name, bool ok, string more = "")
        {
            if (!ok) skyBad = true;
            Log(name + (ok ? " OK " : " FAIL ") + more);
        }

        static void SetSky(float hour, Sky sky)
        {
            DayTime.ForceHour = hour;
            DayTime.ForceSky = (int)sky;
        }

        public static IEnumerator SkyTest()
        {
            skyBad = false;
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.xp = Meta.LevelXp[5];
            World.I.S_Meta();
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            string what = Boot.Arg("what", "all");
            if (what == "all" || what == "rules") yield return SkyRules();
            if (what == "all" || what == "day") yield return SkyDay();
            if (what == "all" || what == "weather") yield return SkyWeather();
            if (what == "all" || what == "job") yield return SkyJob();
            SetSky(-1, 0);
            DayTime.ForceSky = -1;
            yield return Finish(skyBad ? "SKY FAIL" : "SKY OK");
        }

        // ------------------------------------------------------------------ the clock and what hangs on it
        static IEnumerator SkyRules()
        {
            var w = World.I;
            SkyCheck("START", Mathf.Abs(DayTime.Hour - 8f) < 0.3f && DayTime.Dark < 0.05f && DayTime.Rain == 0, "it is " + DayTime.Clock);
            float a = Meta.I.hours;
            yield return new WaitForSeconds(3f);
            SkyCheck("RUNS", Mathf.Abs(Meta.I.hours - a - 0.05f) < 0.02f, "3 s = " + ((Meta.I.hours - a) * 60).ToString("F1") + " game minutes");
            SkyCheck("MORNING", DayTime.NextMorning(20f) == 32f && DayTime.NextMorning(26f) == 32f && DayTime.NextMorning(8.5f) == 32f
                && DayTime.Tonight(13f) == 22f && DayTime.Tonight(23f) == 23f && DayTime.Tonight(33f) == 46f);
            Meta.I.hours = 21f;
            int day = Meta.I.day;
            Cmd(x => x.B(TF.Cmd.Sleep));
            yield return new WaitForSeconds(0.5f);
            HUD.CloseAllPopups();
            SkyCheck("SLEEP", Mathf.Abs(DayTime.Hour - 8f) < 0.1f && Meta.I.day == day + 1, DayTime.Clock + ", day " + Meta.I.day);
            // the weather: every kind turns up, never two days of nothing but rain
            var n = new int[4];
            int wet = 0, worst = 0;
            for (int i = 8; i < 2008; i++)
            {
                n[(int)DayTime.SpellSky(i)]++;
                wet = DayTime.SpellSky(i) == Sky.Rain ? wet + 1 : 0;
                worst = Mathf.Max(worst, wet);
            }
            SkyCheck("WEATHER", n[0] > 900 && n[1] > 250 && n[2] > 60 && n[3] > 250 && worst < 8,
                "of 2000 spells: sun " + n[0] + ", clouds " + n[1] + ", fog " + n[2] + ", rain " + n[3] + ", longest rain " + worst * 3 + " h");
            // rooms and streets
            var root = w.root;
            Vector3 L(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z));
            SkyCheck("ROOMS", RoomMap.Count > 30 && RoomMap.Inside(L(0, 1.5f, 0)) && !RoomMap.Inside(L(0, 1.5f, 14f)) && !RoomMap.Inside(L(0, 30f, 0)),
                RoomMap.Count + " rooms on the map");
            // the save keeps the hour, an older one starts at eight
            Meta.I.hours = 61.5f;
            var o = new W();
            Meta.I.Write(o);
            var bytes = o.ToArray();
            var cut = new byte[bytes.Length - 8 - NewTail];
            System.Array.Copy(bytes, cut, cut.Length);
            var back = new Meta();
            back.Read(new R(bytes));
            var old = new Meta();
            old.Read(new R(cut));
            SkyCheck("SAVE", Mathf.Approximately(back.hours, 61.5f) && Mathf.Approximately(old.hours, 8f));
            SetSky(12, Sky.Rain);
            yield return null;
            yield return null;
            float grip = DayTime.Grip;
            SetSky(12, Sky.Sunny);
            yield return null;
            yield return null;
            SkyCheck("GRIP", grip < 0.8f && DayTime.Grip == 1f, "wet " + grip.ToString("F2"));
        }

        // ------------------------------------------------------------------ pictures
        static IEnumerator SkyShot(Vector3 from, Vector3 to, string name)
        {
            var root = World.I.root;
            yield return LookFrom(root.TransformPoint(from), root.TransformPoint(to));
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot(name);
        }

        static readonly Vector3 StreetFrom = new Vector3(14f, 0.05f, 11.9f), StreetTo = new Vector3(44f, 1.6f, 15.5f);

        static IEnumerator SkyDay()
        {
            var root = World.I.root;
            foreach (float h in new[] { 6.2f, 13f, 18.8f, 19.8f, 23f })
            {
                SetSky(h, Sky.Sunny);
                yield return SkyShot(StreetFrom, StreetTo, "sk1_street_" + h.ToString("00.0").Replace('.', '_'));
            }
            SkyCheck("LAMPS", SkyView.Lit >= 5 && DayTime.Dark > 0.95f, World.I.info.lamps.Count + " street lamps, " + SkyView.Lit + " lights near");
            yield return SkyShot(new Vector3(2f, 0.05f, 21f), new Vector3(-1f, 2.2f, 4f), "sk2_shop_outside_night");
            yield return SkyShot(new Vector3(2.5f, 0.05f, 3.2f), new Vector3(-3f, 1.2f, -3f), "sk2_shop_inside_night");
            if (!World.I.lightsOff) Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.LightSwitch).I(0));
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("sk2_shop_inside_lights_off");
            if (World.I.lightsOff) Cmd(x => x.B(TF.Cmd.Interact).B((byte)IK.LightSwitch).I(0));
            yield return new WaitForSeconds(1f);
            yield return Aerial(root.TransformPoint(new Vector3(35f, 60f, -120f)), root.TransformPoint(new Vector3(35f, 0f, 20f)), "sk3_town_night");
            SetSky(19.4f, Sky.Sunny);
            yield return Aerial(root.TransformPoint(new Vector3(35f, 60f, -120f)), root.TransformPoint(new Vector3(35f, 0f, 20f)), "sk3_town_evening");
            SetSky(13f, Sky.Sunny);
            yield return SkyShot(new Vector3(2.5f, 0.05f, 3.2f), new Vector3(-3f, 1.2f, -3f), "sk2_shop_inside_noon");
        }

        static IEnumerator SkyWeather()
        {
            SetSky(14f, Sky.Rain);
            yield return LookFrom(World.I.root.TransformPoint(StreetFrom), World.I.root.TransformPoint(StreetTo));
            yield return new WaitForSeconds(2.5f);
            SkyCheck("UMBRELLAS", TownView.I.UmbrellasUp() > 15, TownView.I.UmbrellasUp() + " of " + TownView.Walkers);
            yield return Boot.Shot("sk4_rain_day");
            var near = TownView.I.NearestUmbrella(PlayerController.I.transform.position);
            SkyCheck("PEOPLE", near != null);
            if (near != null)
            {
                for (float t = 0; t < 1.3f; t += Time.deltaTime)
                {
                    Vector3 who = near.position, from = who + new Vector3(1.6f, 0, 1.9f);
                    from.y = Locations.GroundY(World.I.info, World.I.root, from) + 1.6f;
                    PlayerController.ViewPos = from;
                    PlayerController.ViewRot = Quaternion.LookRotation(who + Vector3.up * 0.1f - from);
                    PlayerController.ViewOn = true;
                    yield return null;
                }
                yield return Boot.Shot("sk4_umbrella");
                PlayerController.ViewOn = false;
            }
            yield return SkyShot(new Vector3(2.5f, 0.05f, 3.2f), new Vector3(1f, 1.4f, 12f), "sk4_rain_from_inside");
            SetSky(22.5f, Sky.Rain);
            yield return SkyShot(StreetFrom, StreetTo, "sk5_rain_night");
            SetSky(8f, Sky.Fog);
            yield return SkyShot(StreetFrom, StreetTo, "sk6_fog");
            SetSky(13f, Sky.Cloudy);
            yield return SkyShot(StreetFrom, StreetTo, "sk7_cloudy");
            SkyCheck("DRY", DayTime.Rain == 0);
            yield return new WaitForSeconds(1.2f);
            SkyCheck("UMBRELLAS DOWN", TownView.I.UmbrellasUp() == 0, "" + TownView.I.UmbrellasUp());
        }

        /// <summary>A house in the evening, and a night job (which has a night of its own).</summary>
        static IEnumerator SkyJob()
        {
            SetSky(20.5f, Sky.Rain);
            yield return WishGo(WishJob(4, false));
            yield return FaceTank(JobTanks()[0], 2.4f, -0.5f);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("sk8_job_evening");
            SkyCheck("JOB", DayTime.Running && RoomMap.Inside(PlayerController.Cam.transform.position) && World.I.info.lamps.Count > 50,
                World.I.info.lamps.Count + " lamps round the house");
            SetSky(-1, 0);
            DayTime.ForceSky = -1;
            Cmd(x => x.B(TF.Cmd.Abandon));
            for (float t = 0; t < 15f && World.I.locId != 0; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.8f);
            Meta.I.hours = 34f; // ten in the morning
            World.I.S_LoadLocation(Jobs.LakeLoc, 3);
            yield return new WaitForSeconds(2f);
            SkyCheck("NIGHT JOB", !DayTime.Running && DayTime.Hour >= 22f, DayTime.Clock);
            yield return Boot.Shot("sk9_lake");
        }

        // ------------------------------------------------------------------ two players: one clock (TF_MODE=sky Tools/lan.sh)
        public static IEnumerator SkyHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            Meta.I.hours = 90.5f; // half past six in the evening of day 4
            for (float t = 0; t < 50f && NetPlayer.All.Count < 2; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(16f);
            Log("host clock " + Meta.I.hours.ToString("F2") + " " + DayTime.Clock + " rain " + DayTime.Rain.ToString("F2") + " at " + System.DateTime.Now.ToString("HH:mm:ss.ff")
                + "  = " + (Meta.I.hours - (float)System.DateTime.Now.TimeOfDay.TotalSeconds * DayTime.Pace).ToString("F3"));
            yield return new WaitForSeconds(4f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator SkyJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(14f);
            Session.Join("127.0.0.1");
            yield return WaitGame(40);
            yield return new WaitForSeconds(14f);
            Log("client clock " + Meta.I.hours.ToString("F2") + " " + DayTime.Clock + " rain " + DayTime.Rain.ToString("F2") + " at " + System.DateTime.Now.ToString("HH:mm:ss.ff")
                + "  = " + (Meta.I.hours - (float)System.DateTime.Now.TimeOfDay.TotalSeconds * DayTime.Pace).ToString("F3")
                + (Meta.I.hours > 90.4f && Meta.I.hours < 92f ? "  SKYJOIN OK" : "  SKYJOIN FAIL"));
            Application.Quit();
        }
    }
}
