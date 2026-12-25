using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Voice chat on the screen: small chips next to the phone chip while somebody talks or your microphone is off.</summary>
    public partial class HUD
    {
        class TalkChip
        {
            public Chip chip;
            public CanvasGroup fade;
            public float show, level;
        }

        TalkChip ownMic;
        readonly List<TalkChip> talkers = new List<TalkChip>();

        TalkChip NewTalkChip(string glyph)
        {
            var c = new TalkChip { chip = Chip.Make(game, 34, 17, glyph, Color.white, null, 260, 0.8f, "Voice") };
            c.fade = c.chip.gameObject.AddComponent<CanvasGroup>();
            c.fade.blocksRaycasts = false;
            c.chip.rt.At(0, 1, new Vector2(20, -130), c.chip.rt.sizeDelta);
            c.chip.gameObject.SetActive(false);
            return c;
        }

        void BuildVoice()
        {
            ownMic = NewTalkChip("mic");
            for (int i = 0; i < 3; i++) talkers.Add(NewTalkChip("speaker"));
        }

        void UpdateVoice(float dt)
        {
            float x = 20 + phoneChip.Width + 8;
            // your own microphone
            string say = null, glyph = "mic";
            var c = Skin.Mint;
            bool live = VoiceChat.Live;
            if (live && VoiceChat.Fault.Length > 0 && (VoiceChat.TalkKeyHeld || Options.TalkMode == 1))
                (say, glyph, c) = (VoiceChat.Fault, "micoff", UIKit.Coral);
            else if (live && VoiceChat.Sending) say = "You";
            else if (live && Options.TalkMode == 1 && VoiceChat.MicOff) (say, glyph, c) = ("Mic off", "micoff", UIKit.Coral);
            Draw(ownMic, say, glyph, c, VoiceChat.Sending ? VoiceChat.Meter : 0, ref x, dt);
            // the others
            int n = 0;
            foreach (var p in NetPlayer.All)
            {
                if (p == null || p.IsOwner || n >= talkers.Count) continue;
                var o = VoiceChat.OutOf(p.OwnerClientId);
                bool on = o != null && o.Talking;
                Draw(talkers[n++], on ? p.PlayerName : null, "speaker", CharArt.PlayerColors[CharArt.Clamp(p.CharId)],
                    on ? Mathf.Clamp01(o.Level * 6f) : 0, ref x, dt);
            }
            for (; n < talkers.Count; n++) Draw(talkers[n], null, "speaker", Color.white, 0, ref x, dt);
        }

        static void Draw(TalkChip t, string say, string glyph, Color c, float level, ref float x, float dt)
        {
            t.show = Mathf.MoveTowards(t.show, say != null ? 1 : 0, dt * (say != null ? 9f : 3.5f));
            bool on = t.show > 0;
            if (t.chip.gameObject.activeSelf != on) t.chip.gameObject.SetActive(on);
            if (!on) return;
            if (say != null)
            {
                t.chip.Set(say);
                var g = IconPainter.Glyph(glyph);
                if (t.chip.icon.sprite != g) t.chip.icon.sprite = g;
                t.chip.icon.color = c;
            }
            t.level = Mathf.Lerp(t.level, level, 1 - Mathf.Exp(-18f * dt));
            t.chip.icon.transform.localScale = Vector3.one * (0.92f + 0.22f * t.level);
            t.fade.alpha = t.show;
            t.chip.rt.anchoredPosition = new Vector2(x, -130);
            x += t.chip.Width + 8;
        }
    }
}
