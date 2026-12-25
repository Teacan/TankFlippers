using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Options, tab "Voice": microphone, talk key, a test that plays back what the others hear, the others' volume.</summary>
    public partial class Menus
    {
        const float VoiceRow = 62, VoiceGap = 6;

        void FillVoice()
        {
            var body = OptBody(96, 98, VoiceGap);
            string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";
            var page = body.gameObject.AddComponent<VoicePage>();
            Half(body, "Voice chat", Options.VoiceOn, v => Options.VoiceOn = v, "Lower music for voices", Options.DuckMusic,
                v => Options.DuckMusic = v);
            var rows = new List<CanvasGroup>();
            void Add(RectTransform row) => rows.Add(row.gameObject.AddComponent<CanvasGroup>());

            var mics = MicList(out int at);
            var names = mics.Select(m => m.show).ToArray();
            Add(Row(body, "Microphone", r => Pick(r, names, at, i => Options.MicDevice = mics[i].id), VoiceRow));
            Add(Row(body, "Talking", r =>
            {
                var pick = UIKit.Node(r, "Mode");
                pick.Fill(0, 0, 214, 0);
                Pick(pick, new[] { "Hold a key", "Open mic" }, Options.TalkMode, v => Options.TalkMode = v);
                page.key = BtnAt(r, "", page.AskKey, Skin.H("1c2f63"), 1, 0.5f, Vector2.zero, new Vector2(200, 50), 23, Color.white);
            }, VoiceRow));
            Add(Row(body, "Microphone volume", r => Slider(r, 0.2f, 3f, Options.MicGain, v => Options.MicGain = v, Pct), VoiceRow));
            Add(Half(body, "Noise suppression", Options.CutNoise, v => Options.CutNoise = v, "Even out loudness", Options.EvenVoice,
                v => Options.EvenVoice = v));
            Add(Row(body, "Microphone test", r =>
            {
                page.test = BtnAt(r, "", VoiceChat.NextTrial, UIKit.Aqua, 0, 0.5f,
                    Vector2.zero, new Vector2(200, 50), 23, Color.white);
                var m = UIKit.Node(r, "Meter");
                m.Fill(214, 0, 0, 0);
                page.BuildMeter(m);
            }, VoiceRow));
            Add(Row(body, "Volume of the others", r => Slider(r, 0, 2, Options.VoiceVol, v => Options.VoiceVol = v, Pct), VoiceRow));
            Add(Row(body, "You hear them", r => Pick(r, new[] { "Everywhere, full volume", "Quieter far away", "Only close by" },
                Options.HearMode, v => Options.HearMode = v), VoiceRow));
            page.rows = rows;
            page.mics = mics.Count;
            page.refill = FillOptions;
            page.hint = KeyText.Make(body, 21, Color.white, UIKit.Body, TextAlignmentOptions.Center, "Hint");
            page.hint.t.enableAutoSizing = true;
            page.hint.t.fontSizeMin = 14;
            page.hint.t.fontSizeMax = 21;
            UIKit.Size(page.hint, 46);
        }

        /// <summary>Every microphone Windows knows. The chosen one stays in the list while it is unplugged.</summary>
        static List<(string id, string show)> MicList(out int at)
        {
            var l = new List<(string id, string show)> { ("", "Windows default") };
            foreach (var d in VoiceChat.Devices) l.Add((d, d));
            at = l.FindIndex(m => m.id == Options.MicDevice);
            if (at >= 0) return l;
            l.Add((Options.MicDevice, Options.MicDevice + " (unplugged)"));
            at = l.Count - 1;
            return l;
        }

        /// <summary>One row with two switches.</summary>
        static RectTransform Half(Transform parent, string a, bool onA, Action<bool> setA, string b, bool onB, Action<bool> setB)
        {
            var row = UIKit.Node(parent, "Half");
            UIKit.Size(row, VoiceRow);
            for (int i = 0; i < 2; i++)
            {
                var p = UIKit.Panel(row, new Color(0.01f, 0.03f, 0.13f, 0.5f), 18, "Row");
                p.raycastTarget = false;
                p.rectTransform.anchorMin = new Vector2(i * 0.5f, 0);
                p.rectTransform.anchorMax = new Vector2(0.5f + i * 0.5f, 1);
                p.rectTransform.offsetMin = new Vector2(i * 4, 0);
                p.rectTransform.offsetMax = new Vector2(i * 4 - 4, 0);
                var l = UIKit.Text(p.transform, i == 0 ? a : b, 27, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft);
                l.rectTransform.Fill(24, 0, 0, 0);
                l.textWrappingMode = TextWrappingModes.NoWrap;
                var holder = UIKit.Node(p.transform, "Ctl");
                holder.At(1, 0.5f, new Vector2(-14, 0), new Vector2(100, 54));
                Flip(holder, i == 0 ? onA : onB, i == 0 ? setA : setB);
            }
            return row;
        }
    }

    /// <summary>What moves on the voice tab: the meter, the button that waits for a key, the line of help at the bottom.</summary>
    public class VoicePage : MonoBehaviour
    {
        public Button key, test;
        public KeyText hint;
        public List<CanvasGroup> rows;
        public int mics;
        public Action refill;
        RectTransform track, fill;
        Image fillI;
        Slider sense;
        bool waiting, taken;
        static int closedFrame = -1;
        static VoicePage open;
        float look;

        /// <summary>A key is being chosen: [Esc] belongs to that, not to the menu.</summary>
        public static bool WantsKeys => (open != null && open.waiting) || closedFrame == Time.frameCount;

        /// <summary>How loud the microphone is; with the open microphone the knob on it says from where on one is heard.</summary>
        public void BuildMeter(RectTransform parent)
        {
            sense = WaterSlider.Make(parent, 0, 1, 1f - Options.MicSense, v => Options.MicSense = 1f - v, v => "", false, 0);
            sense.fillRect.GetComponent<Image>().color = Color.clear;
            track = (RectTransform)sense.transform.Find("Track");
            fillI = UIKit.Panel(track, Skin.Mint, 7, "Level");
            fillI.raycastTarget = false;
            fill = fillI.rectTransform;
            fill.anchorMin = new Vector2(0, 0);
            fill.anchorMax = new Vector2(0, 1);
            fill.pivot = new Vector2(0, 0.5f);
            fill.anchoredPosition = new Vector2(4, 0);
        }

        public void AskKey()
        {
            waiting = true;
            taken = false;
        }

        void OnEnable() => open = this;
        void OnDisable() { if (open == this) open = null; }

        void Update()
        {
            if (waiting) TakeKey();
            // a microphone was plugged in or pulled out
            look += Time.unscaledDeltaTime;
            if (look > 1f)
            {
                look = 0;
                int n = 1 + VoiceChat.Devices.Length;
                bool lost = !string.IsNullOrEmpty(Options.MicDevice) && Array.IndexOf(VoiceChat.Devices, Options.MicDevice) < 0;
                if (n + (lost ? 1 : 0) != mics) { refill(); return; }
            }
            bool on = Options.VoiceOn, openMic = Options.TalkMode == 1;
            foreach (var r in rows)
            {
                r.alpha = Mathf.MoveTowards(r.alpha, on ? 1f : 0.4f, Time.unscaledDeltaTime * 5f);
                r.interactable = r.blocksRaycasts = on;
            }
            if (!on && VoiceChat.Testing != VoiceChat.Trial.Off) VoiceChat.Test(false);
            UIKit.SetLabel(key, waiting ? "PRESS A KEY" : "KEY:  " + VoiceChat.TalkKeyName);
            UIKit.SetLabel(test, VoiceChat.Testing == VoiceChat.Trial.Off ? "START"
                : VoiceChat.Testing == VoiceChat.Trial.Speak ? "PLAY BACK" : "STOP");
            sense.handleRect.gameObject.SetActive(openMic);
            sense.interactable = openMic;
            // (the knob keeps 20 away from the ends: the level uses the same scale)
            float w = track.rect.width, k = VoiceChat.Meter;
            fill.sizeDelta = new Vector2(k < 0.01f ? 0 : Mathf.Max(14, 16 + k * (w - 40)), -8);
            fillI.enabled = k >= 0.01f;
            fillI.color = VoiceChat.Opens ? Skin.Mint : Skin.H("7f93cc");
            string s = Help(on, openMic, out bool bad);
            if (hint.text != s) hint.text = s;
            hint.t.color = bad ? Skin.H("ffc07a") : new Color(0.88f, 0.95f, 1f, 0.95f);
        }

        string Help(bool on, bool openMic, out bool bad)
        {
            string k = "[" + VoiceChat.TalkKeyName + "]";
            bad = false;
            if (!on) return "Voice chat is off: you hear nobody and nobody hears you.";
            if (taken) return "The game already uses that key. Press another one, or [Esc] to keep " + k + ".";
            if (waiting) return "Press the key or side mouse button you want to talk with. [Esc] keeps " + k + ".";
            string t = VoiceChat.Devices.Length == 0 ? VoiceChat.NoMic : VoiceChat.Trouble;
            if (t.Length > 0) { bad = true; return t; }
            if (VoiceChat.Testing == VoiceChat.Trial.Listen) return "This is what your friends hear.";
            if (VoiceChat.Testing == VoiceChat.Trial.Speak) return openMic
                ? "Say something, then pause to hear it. The knob belongs between the noise of your room and your voice."
                : "Say something, then pause: you hear yourself exactly the way your friends do.";
            if (VoiceChat.Verdict.Length > 0) { bad = VoiceChat.VerdictBad; return VoiceChat.Verdict; }
            return openMic ? "You are heard whenever you speak. " + k + " turns your microphone off and on."
                : "Hold " + k + " while you talk. Nothing is sent the rest of the time.";
        }

        void TakeKey()
        {
            int k = VoiceChat.PressedKey();
            if (k == 0) return;
            if (k == -1) { taken = true; return; }
            if (k > 0) Options.TalkKey = k;
            Sfx.Play(SfxId.Click, 0.5f, 1.2f);
            waiting = taken = false;
            closedFrame = Time.frameCount;
        }
    }
}
