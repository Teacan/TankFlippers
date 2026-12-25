using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Listens inside a mouth (behind the volumes: divide by them). Nothing has to be heard in the room.</summary>
    public sealed class VoiceTap : MonoBehaviour
    {
        public static volatile float Peak;

        void OnAudioFilterRead(float[] d, int channels)
        {
            float p = Peak;
            foreach (float x in d) if (x > p) p = x;
            Peak = p;
        }
    }

    /// <summary>What people say (-tf_test talk): does everybody have a voice, is it heard, do the lips go with it, can the words be read
    /// from near,
    /// far, from the side and with your back to them. -tf_what voices | labels = only that.</summary>
    public static partial class TestBot
    {
        static bool talkBad;

        static void TalkCheck(bool ok, string what)
        {
            Log((ok ? "ok    " : "WRONG ") + what);
            if (!ok) talkBad = true;
        }

        public static IEnumerator Talking()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            yield return new WaitForSeconds(1f);
            HUD.CloseAllPopups();
            string what = Boot.Arg("what", "voices,labels");
            // (no loudspeaker is needed to measure)
            Options.MasterVol = Options.SfxVol = 1f; // (whoever owns this PC may have turned the game down)
            if (AudioListener.volume < 0.004f) AudioListener.volume = 0.004f;
            var w = World.I;
            if (what.Contains("voices")) yield return Voices(w);
            if (what.Contains("labels")) yield return Labels(w);
            Log(talkBad ? "TALK FAIL" : "TALK OK");
            Application.Quit();
        }

        static IEnumerator Voices(World w)
        {
            // the right number of recordings for everybody
            var used = new HashSet<string>();
            int short_ = 0;
            var all = new List<CharLook>();
            for (int i = 1; i <= Crowd.Looks; i++) all.Add(CharArt.NpcLook(i));
            for (int i = 0; i < Crowd.Count; i++) all.Add(CharArt.Of(Crowd.Citizen(i)));
            for (int i = 0; i < 12; i++) all.Add(CharArt.PlayerLook(i));
            foreach (var l in all)
            {
                string name = Voice.NameOf(l, 1), m = Voice.Moods(name);
                used.Add(name);
                if (m == "" || m.Contains("s0") || m.Contains("q0") || m.Contains("e0") || m.Contains("a0") || m.Contains("o0")) short_++;
            }
            TalkCheck(short_ == 0, $"{all.Count} people, {used.Count} voices, without one: {short_}");
            var said = new[] { ("Hello there!", Face.Neutral), ("Is the water warm enough for them?", Face.Neutral),
                ("HEY! THIEF!", Face.Neutral),
                ("The pipes again, I expect.", Face.Neutral), ("Hm.", Face.Neutral), ("Ow ow ow!", Face.Neutral),
                    ("That was my good coat", Face.Angry) };
            string moods = "";
            foreach (var (t, f) in said) moods += Voice.MoodOf(t, f);
            TalkCheck(moods == "eqashoa", "moods: " + moods);
            Voice.OnMouth = m => m.gameObject.AddComponent<VoiceTap>();
            // every voice once: how long until it is heard, how loud, do the lips move
            var root = new GameObject("Talkers").transform;
            root.SetParent(w.root, false);
            var me = Boot.Cam.transform;
            float slowest = 0, quiet = 9, loud = 0;
            int mute = 0, stiff = 0, late = 0;
            var done = new HashSet<string>();
            foreach (var l in all)
            {
                if (l.npc == null || !done.Add(Voice.NameOf(l, 1))) continue;
                var h = new GameObject("T").transform;
                h.SetParent(root, false);
                h.position = me.position + me.forward * 2f + Vector3.down * 1.4f;
                var rig = CharArt.Build(h, l, 0);
                yield return null;
                VoiceTap.Peak = 0;
                float t0 = Time.realtimeSinceStartup, heard = -1, top = 0, lo = 1, hi = 0;
                Voice.Say(rig, "Could you clean the tank before the guests arrive tonight, please?", 1);
                bool began = false, ended = false;
                while (Time.realtimeSinceStartup - t0 < (mute > 2 ? 0.5f : 3f) && !ended)
                {
                    int n = Voice.Speaking;
                    float v = VoiceTap.Peak / (0.9f * AudioListener.volume);
                    top = Mathf.Max(top, v);
                    if (v > 0.05f && heard < 0) heard = Time.realtimeSinceStartup - t0;
                    if (rig.talkOpen >= 0) { began = true; lo = Mathf.Min(lo, rig.talkOpen); hi = Mathf.Max(hi, rig.talkOpen); }
                    if (began && n == 0) ended = true;
                    // (half a sentence is enough to know)
                    if (heard > 0 && Time.realtimeSinceStartup - t0 > heard + 0.7f) break;
                    yield return null;
                }
                if (heard < 0) { mute++; Log("no sound: " + Voice.NameOf(l, 1)); }
                if (hi - lo < 0.3f) stiff++;
                if (heard > 0.35f) late++;
                slowest = Mathf.Max(slowest, heard);
                quiet = Mathf.Min(quiet, top);
                loud = Mathf.Max(loud, top);
                Object.Destroy(h.gameObject);
            }
            TalkCheck(mute == 0 && stiff == 0, $"{done.Count} voices played: silent {mute}, lips that don't move {stiff}, "
                + $"loudness {quiet:0.000}-{loud:0.000}");
            TalkCheck(slowest < 0.6f && late < 5, $"slowest first word {slowest * 1000:0} ms, later than 350 ms: {late}");
            Object.Destroy(root.gameObject);
        }

        /// <summary>The label of somebody, seen from different places: always inside the picture, never on the face.</summary>
        static IEnumerator Labels(World w)
        {
            // on the lawn in front of the shop: nothing in the way
            var at = w.root.TransformPoint(w.info.spawns[0]);
            var npc = Npc.Create(w.root, 990, 0, w.root.InverseTransformPoint(at), 0, 1, "Grandma Edna");
            var two = Npc.Create(w.root, 991, 0, w.root.InverseTransformPoint(at + w.root.right * 0.9f), 0, 12, "Dave");
            yield return new WaitForSeconds(0.3f);
            const string Long = "Could you please be careful with the big one? He has been in the family since before the war.";
            var views = new (string name, Vector3 off, Vector3 look, bool behind)[]
            {
                ("near", new Vector3(0.1f, 0, 1.0f), new Vector3(0, 1.0f, 0), false),
                    ("talk", new Vector3(0.3f, 0, 1.7f), new Vector3(0, 1.1f, 0), false),
                ("low", new Vector3(0, 0, 1.6f), new Vector3(0, 0.4f, 0), false),
                    ("side", new Vector3(1.2f, 0, 2f), new Vector3(1.6f, 1.0f, 0), false),
                ("far", new Vector3(0, 0, 6.5f), new Vector3(0, 1.2f, 0), false),
                    ("back", new Vector3(0, 0, 2.5f), new Vector3(0, 1.2f, 6f), true),
            };
            foreach (var v in views)
            {
                var p = npc.transform.position;
                yield return LookFrom(p + v.off, p + v.look);
                npc.Say(Long);
                if (v.name == "far") two.Say("She says that about every fish.");
                yield return new WaitForSeconds(0.7f);
                yield return Boot.Shot("ta_" + v.name);
                var seen = SpeechLabels.Visible();
                bool ok = false;
                string where = "not there";
                foreach (var s in seen)
                {
                    if (s.text != Long) continue;
                    var face = Boot.Cam.WorldToViewportPoint(p + Vector3.up * (npc.rig.height - 0.3f));
                    bool inside = s.at.xMin >= 0 && s.at.yMin >= 0 && s.at.xMax <= 1 && s.at.yMax <= 1,
                        onFace = face.z > 0 && s.at.Contains((Vector2)face);
                    ok = inside && !onFace && s.edge == v.behind;
                    where = $"{s.at.xMin:0.00}-{s.at.xMax:0.00}, {s.at.yMin:0.00}-{s.at.yMax:0.00}"
                        + (s.edge ? ", at the edge" : "") + (onFace ? ", ON THE FACE" : "");
                }
                if (v.name == "far") ok &= seen.Count == 2 && !seen[0].at.Overlaps(seen[1].at);
                TalkCheck(ok, v.name + ": " + where);
                yield return new WaitForSeconds(0.2f);
            }
            Object.Destroy(npc.gameObject);
            Object.Destroy(two.gameObject);
        }
    }
}
