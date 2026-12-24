using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public static partial class TestBot
    {
        static float outMax;

        /// <summary>Loudness of what really comes out of the speakers for a while (dB, RMS of the left channel).</summary>
        static IEnumerator Listen(float seconds, System.Action<float> done)
        {
            var b = new float[1024];
            double sum = 0;
            int n = 0;
            outMax = 0;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                AudioListener.GetOutputData(b, 0);
                for (int i = 0; i < b.Length; i++) { sum += b[i] * b[i]; outMax = Mathf.Max(outMax, Mathf.Abs(b[i])); }
                n += b.Length;
                yield return null;
            }
            done(10f * Mathf.Log10((float)(sum / Mathf.Max(1, n)) + 1e-10f));
        }

        static bool radioOk;
        static void Check(bool ok, string what)
        {
            Log((ok ? "ok    " : "WRONG ") + what);
            if (!ok) radioOk = false;
        }

        static IEnumerator Until(System.Func<bool> f, float max)
        {
            for (float t = 0; t < max && !f(); t += Time.unscaledDeltaTime) yield return null;
        }

        /// <summary>The radio: title song, first song with its jingle, every song plays and is audible, the rotation doesn't
        /// repeat, next / previous / station / off, muffled under water, night and chase music, boombox, phone app.
        /// Parts, to run side by side (each its own TF_OUT and TF_PORT): -tf_what songs (-tf_from / -tf_to), knobs, places, pics.</summary>
        public static IEnumerator RadioTest()
        {
            radioOk = true;
            string what = Boot.Arg("what", "");
            bool Do(string w) => what == "" || what == w;
            string pre = Boot.Arg("shotname", "ra") + "_";
            // (quiet: somebody may be working at this PC)
            Radio.On = true;
            Options.MasterVol = 0.2f;
            Options.MusicVol = 0.6f;
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            float db = 0;
            Menus.ShowTitle();
            yield return Until(() => Radio.Playing && Radio.Pos > 1.5f, 8);
            Check(Radio.HasSong && Radio.Now.song == RadioDB.Funk && Radio.Playing,
                "title plays " + (Radio.HasSong ? Radio.Song.title : "nothing"));
            yield return new WaitForSecondsRealtime(1f);
            yield return Boot.Shot(pre + "title");
            if (Do("pics"))
            {
                Menus.ShowOptions(1);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Boot.Shot(pre + "options");
                Menus.ShowTitle();
            }
            int slot = 40 + Mathf.Abs(what.GetHashCode()) % 50 + int.Parse(Boot.Arg("from", "0"));
            Session.Delete(slot);
            Session.Host(slot, false);
            yield return WaitGame();
            Log("jingle " + Radio.Now.jingle + ", line: " + Radio.Line);
            Check(Radio.Now.mood == Radio.Day && Radio.Now.song != RadioDB.Funk,
                "in the shop: " + Radio.Song.title + " after a jingle " + Radio.Now.jingle);
            if (Radio.Talking) yield return Boot.Shot(pre + "talk");
            yield return Until(() => Radio.Playing && Radio.Pos > 1.2f, 9);
            yield return Boot.Shot(pre + "card");
            Meta.I.tutorialDone = true;
            Meta.I.xp = 1300;
            Meta.I.money = 4321;
            if (Do("songs"))
            {
                // every song on the shelf: loads, runs, can be heard; the volume of the whole shelf is even
                float lo = 99, hi = -99;
                int to = Mathf.Min(int.Parse(Boot.Arg("to", "99")) + 1, RadioDB.Songs.Length);
                for (int i = int.Parse(Boot.Arg("from", "0")); i < to; i++)
                {
                    int k = i;
                    float t0 = Time.realtimeSinceStartup;
                    Radio.Send(Radio.CmdSong, i);
                    yield return Until(() => Radio.Now.song == k && Radio.Playing, 5);
                    float wait = Time.realtimeSinceStartup - t0;
                    var src = Radio.Source;
                    float len = src != null && src.clip != null ? src.clip.length : 0;
                    if (i < RadioDB.Real)
                    {
                        Radio.Seek(35f);
                        yield return Until(() => Radio.Playing && Radio.Pos > 35.2f, 5);
                    }
                    yield return new WaitForSecondsRealtime(0.8f);
                    yield return Listen(2.4f, v => db = v);
                    bool ok = Radio.Now.song == i && Radio.Playing && db > -57f
                        && (RadioDB.Songs[i].loop >= 0 || Mathf.Abs(len - RadioDB.Songs[i].len) < 0.3f);
                    Check(ok, RadioDB.Songs[i].title + ": " + db.ToString("0.0") + " dB, peak " + outMax.ToString("0.00")
                        + ", starts after " + wait.ToString("0.00") + " s, clip " + len.ToString("0.0") + " s");
                    if (i < RadioDB.Real) { lo = Mathf.Min(lo, db); hi = Mathf.Max(hi, db); }
                }
                Check(hi - lo < 9f, "loudness spread " + (hi - lo).ToString("0.0") + " dB");
            }
            if (Do("knobs"))
            {
                // the rotation by itself: jump to the last seconds of each song and let the next one come
                Radio.Send(Radio.CmdStation, 0);
                yield return new WaitForSecondsRealtime(0.4f);
                var seen = new List<int> { Radio.Now.song };
                int jings = 0;
                bool gap = false;
                for (int i = 0; i < 9; i++)
                {
                    int was = Radio.Now.song;
                    Radio.Seek(Radio.Song.len - 1.2f);
                    yield return Until(() => Radio.Now.song != was, 6);
                    if (Radio.Now.song == was) { gap = true; break; }
                    if (Radio.Now.jingle > 0) jings++;
                    seen.Add(Radio.Now.song);
                    yield return new WaitForSecondsRealtime(0.25f);
                }
                var set = new HashSet<int>(seen);
                Check(!gap && set.Count == seen.Count && seen.Count == 10 && jings >= 3,
                    "rotation: " + set.Count + " different songs in a row, " + jings + " jingles: " + string.Join(",", seen));
                // previous, stations, somebody plays with every knob
                int a = Radio.Now.song;
                yield return new WaitForSecondsRealtime(0.2f);
                Radio.Send(Radio.CmdNext);
                yield return new WaitForSecondsRealtime(0.4f);
                int b = Radio.Now.song;
                Radio.Send(Radio.CmdPrev);
                yield return new WaitForSecondsRealtime(0.4f);
                Check(a != b && Radio.Now.song == a, "next and previous");
                bool inList = true;
                for (int s = 1; s < 4; s++)
                {
                    Radio.Send(Radio.CmdStation, s);
                    yield return new WaitForSecondsRealtime(0.5f);
                    inList &= Radio.Now.station == s && System.Array.IndexOf(RadioDB.Stations[s].songs, (int)Radio.Now.song) >= 0;
                }
                Check(inList, "stations play their own songs");
                Cmd(w => w.B(TF.Cmd.Radio).B(2).B(77));
                Cmd(w => w.B(TF.Cmd.Radio).B(3).B(200));
                Cmd(w => w.B(TF.Cmd.Radio).B(9).B(0));
                yield return new WaitForSecondsRealtime(0.3f);
                Check(Radio.Now.station == 3 && Radio.HasSong, "nonsense commands are ignored");
                // off, on, clock against the sound card
                Radio.Send(Radio.CmdStation, 0);
                yield return new WaitForSecondsRealtime(0.4f);
                Radio.Send(Radio.CmdSong, RadioDB.Disco);
                yield return Until(() => Radio.Playing && Radio.Pos > 1, 5);
                Radio.Seek(40);
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Listen(2f, v => db = v);
                float loud = db;
                In.FakeKey = UnityEngine.InputSystem.Key.M;
                In.FakeKeyFrame = Time.frameCount + 1;
                yield return new WaitForSecondsRealtime(1f);
                yield return Listen(1.5f, v => db = v);
                bool off = !Radio.On;
                float quiet = db;
                yield return Boot.Shot(pre + "off");
                In.FakeKeyFrame = Time.frameCount + 1;
                yield return new WaitForSecondsRealtime(1f);
                yield return Listen(2f, v => db = v);
                In.FakeKey = UnityEngine.InputSystem.Key.None;
                Check(off && Radio.On && quiet < loud - 20 && db > loud - 5,
                    "[M]: " + loud.ToString("0") + " dB, off " + quiet.ToString("0") + " dB, on again " + db.ToString("0") + " dB, still "
                        + Radio.Song.title);
                Check(Mathf.Abs(Radio.Source.time - Radio.Pos) < 0.15f,
                    "clock and sound card agree: " + (Radio.Source.time - Radio.Pos).ToString("0.000") + " s");
                int beforeN = Radio.Now.song;
                In.FakeKey = UnityEngine.InputSystem.Key.N;
                In.FakeKeyFrame = Time.frameCount + 1;
                yield return new WaitForSecondsRealtime(0.5f);
                In.FakeKey = UnityEngine.InputSystem.Key.None;
                Check(Radio.Now.song != beforeN, "[N] = next song");
            }
            if (Do("pics"))
            {
            // the boombox on the counter
            Interact box = null;
                foreach (var it in World.I.root.GetComponentsInChildren<Interact>()) if (it.kind == IK.Radio) box = it;
            Check(box != null, "boombox on the counter");
            if (box != null)
            {
                Radio.Send(Radio.CmdSong, RadioDB.Funk);
                yield return Until(() => Radio.Playing && Radio.Pos > 0.5f, 5);
                Radio.Seek(30);
                yield return new WaitForSecondsRealtime(2.5f);
                var p = box.transform.position + Vector3.up * 0.18f;
                yield return LookFrom(new Vector3(p.x - 1.15f, 0.02f, p.z + 0.3f), p);
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Boot.Shot(pre + "boombox");
                PlayerController.I.LookAtPoint(p);
                yield return new WaitForSecondsRealtime(0.3f);
                int was = Radio.Now.song;
                yield return Boot.Shot(pre + "boombox_prompt");
                In.FakeKey = UnityEngine.InputSystem.Key.E;
                In.FakeKeyFrame = Time.frameCount + 1;
                yield return new WaitForSecondsRealtime(0.6f);
                In.FakeKey = UnityEngine.InputSystem.Key.None;
                Check(Radio.Now.song != was, "[E] on the boombox = next song");
                yield return LookFrom(new Vector3(p.x - 3.4f, 0.02f, p.z - 1.6f), p);
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Boot.Shot(pre + "boombox_far");
            }
            // the phone
            Radio.Send(Radio.CmdStation, 0);
                yield return new WaitForSecondsRealtime(0.4f);
                Radio.Send(Radio.CmdSong, RadioDB.Synth);
                yield return Until(() => Radio.Playing, 4);
                Radio.Seek(62);
                yield return new WaitForSecondsRealtime(1f);
            Phone.Open();
                Phone.I.GoPublic(0);
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Boot.Shot(pre + "phone_home");
            Phone.I.GoPublic(13);
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Boot.Shot(pre + "phone_radio");
            Phone.I.ScrollTo(0);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Boot.Shot(pre + "phone_radio2");
            Radio.Send(Radio.CmdStation, 2);
                yield return new WaitForSecondsRealtime(1.0f);
                Phone.I.ScrollTo(1);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Boot.Shot(pre + "phone_lounge");
            Phone.I.Close();
                yield return new WaitForSecondsRealtime(0.6f);
            }
            if (Do("places"))
            {
                Radio.Send(Radio.CmdStation, 0);
                yield return new WaitForSecondsRealtime(0.4f);
                // a day job: the song simply goes on; a night job sneaks, the alarm runs
                Radio.Send(Radio.CmdSong, RadioDB.Polka);
                yield return Until(() => Radio.Playing, 5);
                Jobs.GenerateBoard(Meta.I, new System.Random(3));
                Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Travel).I(1));
                yield return new WaitForSeconds(4f);
                HUD.CloseAllPopups();
                Check(World.I.locId != 0 && Radio.Now.song == RadioDB.Polka && Radio.Playing,
                    "at job " + World.I.locId + " the polka goes on");
                Cmd(w => w.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(3f);
                HUD.CloseAllPopups();
                Meta.I.job = null;
                Meta.I.xp = Mathf.Max(Meta.I.xp, Meta.LevelXp[4]);
                if (World.I.locId == 0)
                {
                    Cmd(w => w.B(TF.Cmd.Night).B(2));
                    yield return new WaitForSeconds(4f);
                    HUD.CloseAllPopups();
                    Check(World.I.locId == Jobs.HeistLoc && Radio.Now.mood == Radio.Night
                        && System.Array.IndexOf(RadioDB.NightSongs, (int)Radio.Now.song) >= 0,
                        "night job " + World.I.locId + ": " + Radio.Song.title);
                    World.I.night.alarm = NightState.Alarm;
                    World.I.night.policeT = 60;
                    yield return new WaitForSeconds(0.8f);
                    Check(Radio.Now.mood == Radio.Chase && Radio.Now.song == RadioDB.Surf, "alarm: " + Radio.Song.title);
                    yield return new WaitForSeconds(0.8f);
                    yield return Boot.Shot(pre + "chase");
                    World.I.night.alarm = NightState.Quiet;
                    yield return new WaitForSeconds(0.8f);
                    Check(Radio.Now.mood == Radio.Night && Radio.Now.song != RadioDB.Surf, "all quiet again: " + Radio.Song.title);
                }
                else Check(false, "home again after the job (at " + World.I.locId + ")");
            }
            Log("heard: " + Radio.Log);
            Session.Leave(false);
            Session.Delete(slot);
            yield return new WaitForSeconds(1.5f);
            Check(Radio.Now.mood == Radio.Title && Radio.Now.song == RadioDB.Funk, "back on the title: " + Radio.Song.title);
            Log(radioOk ? "RADIO OK" : "RADIO FAIL");
            Application.Quit();
        }

        /// <summary>Host and guest hear the same bar (Tools/radio.sh): the host plays DJ, the guest turns the knob once.
        /// Both print where they are at the same moments of the PC's clock.</summary>
        public static IEnumerator RadioLan(bool host)
        {
            Radio.On = true;
            Options.MasterVol = 0.5f;
            Options.MusicVol = 0.4f;
            Options.Name = host ? "Hosty" : "Guesty";
            Options.Char = host ? 1 : 3;
            if (host) { Session.Delete(8); Session.Host(8, true); }
            else { yield return new WaitForSeconds(7); Session.Join("127.0.0.1"); }
            yield return WaitGame(40);
            Meta.I.tutorialDone = true;
            if (host) { yield return new WaitForSeconds(1); Radio.Send(Radio.CmdSong, RadioDB.Disco); }
            yield return new WaitForSeconds(host ? 9 : 5);
            // marks every 3 s of wall time
            for (int i = 0; i < 9; i++)
            {
                double now = (System.DateTime.UtcNow - System.DateTime.Today.ToUniversalTime()).TotalSeconds;
                double next = System.Math.Floor(now / 3 + 1) * 3;
                yield return new WaitForSecondsRealtime((float)(next - now));
                now = (System.DateTime.UtcNow - System.DateTime.Today.ToUniversalTime()).TotalSeconds;
                float late = (float)(now - next);
                var s = Radio.Source;
                Log("AT " + (long)next + " " + Radio.Now.song + " st" + Radio.Now.station + " pos " + (Radio.Pos - late).ToString("0.000")
                    + " sound " + (s != null && s.isPlaying ? (s.time - late).ToString("0.000") : "-") + " by "
                    + (Radio.Now.by == World.NoOne ? "-" : Radio.Now.by.ToString()));
                if (!host && i == 2) Radio.Send(Radio.CmdStation, 1);
                // (the guest's game hangs while the new song is announced, as if it was loading a town: it must not fall behind)
                if (!host && i == 5)
                {
                    Radio.Send(Radio.CmdNext);
                    yield return null;
                    yield return null;
                    System.Threading.Thread.Sleep(1300);
                }
                if (i == 3) yield return Boot.Shot(host ? "rl_host" : "rl_guest");
            }
            if (host) yield return new WaitForSeconds(6);
            Application.Quit();
        }
    }
}
