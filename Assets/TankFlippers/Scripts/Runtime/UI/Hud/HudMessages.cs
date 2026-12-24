using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Toasts, chat, popups and the wave that covers a trip.</summary>
    public partial class HUD
    {
        // ================================================================== popup
        void BuildPopup()
        {
            popup = UIKit.Node(root, "Popup");
            popup.Fill();
            var dimImg = popup.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0, 0.01f, 0.07f, 0.58f);
            var inner = Skin.Window(popup, 860, 640, " ", UIKit.Aqua, out popWin, "msg");
            popTitle = popWin.Find("Hood/Title").GetComponent<TextMeshProUGUI>();
            var paper = Skin.PaperCard(inner, 24, "Paper");
            paper.Fill(36, 104, 36, 28);
            popBody = KeyText.Make(paper, 25, UIKit.Ink, UIKit.Body, TextAlignmentOptions.TopLeft, "Body");
            popBody.hold = Skin.H("d8541a");
            popBody.Rt.Fill(30, 20, 30, 20);
            popBody.t.enableAutoSizing = true;
            popBody.t.fontSizeMin = 15;
            popBody.t.fontSizeMax = 25;
            var hg = popWin.Find("Hood").GetComponentsInChildren<Image>(true);
            foreach (var g in hg)
                if (g.name == "Glyph") popGlyph = g;
                else if (g.name == "GlyphShadow") popGlyphS = g;
            // the five places for a job's stars
            starRow = UIKit.Node(paper, "Stars");
            starRow.At(0.5f, 0, new Vector2(0, 12), new Vector2(520, 106));
            for (int i = 0; i < 5; i++)
            {
                var place = UIKit.Node(starRow, "Place" + i);
                place.At(0.5f, 0.5f, new Vector2((i - 2) * 104, i == 2 ? 4 : i % 4 == 0 ? -5 : 0), new Vector2(100, 100));
                place.pivot = new Vector2(0.5f, 0.5f);
                Mid(Skin.Img(place, IconPainter.Glyph("perks"), new Color(0.35f, 0.26f, 0.12f, 0.2f), "Empty"), 86);
                stars[i] = UIKit.Node(place, "Star");
                stars[i].At(0.5f, 0.5f, Vector2.zero, new Vector2(100, 100));
                stars[i].pivot = new Vector2(0.5f, 0.5f);
                Mid(Skin.Img(stars[i], IconPainter.Glyph("perks"), Skin.Edge, "Ink"), 112);
                Skin.Grad(Mid(Skin.Img(stars[i], IconPainter.Glyph("perks"), Color.white, "Gold"), 88), Skin.H("ffe98a"), Skin.H("ffb01a"));
            }
            starRow.gameObject.SetActive(false);
            var fish = Skin.Img(inner, IconPainter.Goldfish, Color.white, "Goldfish");
            fish.rectTransform.At(1, 0, new Vector2(-46, 22), new Vector2(118, 84));
            fish.gameObject.AddComponent<Sway>().Set(5f, 0.9f, 0);
            var ok = UIKit.Button(inner, "OK!", ClosePopup, Skin.H("2fc4b8"), Skin.H("071427"), 34);
            ((RectTransform)ok.transform).At(0.5f, 0, new Vector2(0, 20), new Vector2(260, 70));
            popup.gameObject.SetActive(false);
        }

        // ================================================================== the travel wave
        RectTransform fade;
        CanvasGroup fadeCg;
        WaveSheet sea, seaBack;
        TextMeshProUGUI fadeText;
        float fadeT, fadeUpUntil;

        void BuildCurtain()
        {
            fade = UIKit.Node(root, "Fade");
            fade.Fill();
            seaBack = WaveSheet.Make(fade, false, Skin.H("2a7fc0"), Skin.H("5fd0e8"), Color.white, 20, 330, 1.7f, 2f, "SeaBack");
            seaBack.color = new Color(1, 1, 1, 0.6f);
            sea = WaveSheet.Make(fade, false, Skin.H("0b1338"), Skin.H("1f6ea6"), Skin.H("d8fbff"), 16, 420, 1.2f, 0, "Sea");
            var mid = UIKit.Node(fade, "Under");
            mid.Fill();
            fadeCg = mid.gameObject.AddComponent<CanvasGroup>();
            fadeCg.blocksRaycasts = false;
            Skin.Life(mid, 1920, 1080, 26, 5, 0.32f);
            var fish = Mid(Skin.Img(mid, IconPainter.Goldfish, Color.white, "Goldfish"), 200);
            fish.rectTransform.sizeDelta = new Vector2(236, 168);
            fish.rectTransform.anchoredPosition = new Vector2(0, 64);
            fish.gameObject.AddComponent<Sway>().Set(6f, 1.1f, 0);
            fadeText = UIKit.Heading(mid, "", 42, Color.white, TextAlignmentOptions.Center);
            fadeText.rectTransform.At(0.5f, 0.5f, new Vector2(0, -78), new Vector2(1500, 80));
            fadeT = 1;
        }

        /// <summary>The water comes up before a drive-in swaps the location (the build then happens under it instead of
        /// freezing the picture), with where you're heading in the middle.</summary>
        public static void TravelFade(string where)
        {
            if (I == null) return;
            I.fadeUpUntil = Time.unscaledTime + 3f; // (safety: drains by itself if the swap never comes)
            I.fadeText.text = string.IsNullOrEmpty(where) ? "" : "Driving to " + where + "…";
        }

        void UpdateCurtain(float dt)
        {
            float fdt = Mathf.Min(dt, 0.05f); // (the frame after a location build is long: don't skip the fade-in)
            if (Time.unscaledTime < fadeUpUntil) fadeT = Mathf.Min(1.15f, fadeT + fdt * 2.6f);
            else if (fadeT > 0) fadeT -= fdt * 1.3f;
            bool on = fadeT > 0;
            if (fade.gameObject.activeSelf != on) fade.gameObject.SetActive(on);
            if (!on)
            {
                if (fadeText.text.Length > 0) fadeText.text = "";
                return;
            }
            float k = Mathf.Clamp01(fadeT), h = root.rect.height;
            k = k * k * (3 - 2 * k);
            sea.level = Mathf.Lerp(-90, h + 40, k);
            seaBack.level = Mathf.Lerp(-50, h + 90, k);
            fadeCg.alpha = Mathf.Clamp01(fadeT * 3f - 2f);
        }

        // ================================================================== static API
        public static void Toast(string text, ToastKind kind)
        {
            text = In.Prompt(text); // (names pad buttons while the pad is in use)
            if (I == null) { pendingToasts.Add((text, kind)); return; }
            I.AddToast(text, kind);
        }

        /// <summary>Every popup title so far, '|'-separated (for the automated tests).</summary>
        public static string PopupLog = "";
        public static void Popup(string title, string body)
        {
            PopupLog += "|" + title;
            if (I == null) return;
            I.popQueue.Enqueue((title, body));
            if (!I.popup.gameObject.activeSelf) I.NextPopup();
        }

        public static void Chat(string who, string txt, int ch)
        {
            if (I == null) return;
            var col = UIKit.Hex(CharArt.PlayerColors[CharArt.Clamp(ch)]);
            I.AddChat("<color=#" + col + "><b>" + who + ":</b></color> " + txt);
            Sfx.Play(SfxId.Notify, 0.25f, 1.3f);
        }

        public static void CloseAllPopups()
        {
            if (I == null) return;
            I.popQueue.Clear();
            I.NextPopup();
        }

        public static void SysMsg(string txt) { if (I != null) I.AddChat("<color=#ffd23f><i>" + txt + "</i></color>"); }

        public static void OpenChat()
        {
            if (I == null || UIState.ChatOpen) return;
            UIState.ChatOpen = true;
            UIState.ApplyCursor();
            I.chatInput.gameObject.SetActive(true);
            I.chatInput.text = "";
            I.chatInput.ActivateInputField();
            I.chatInput.Select();
            I.chatOpenFrame = Time.frameCount;
        }

        int chatOpenFrame;

        public void Flash(Color c) { vignette.color = c; }

        // ================================================================== toast / chat / popup impl
        string lastToast;
        float lastToastT;

        void AddToast(string text, ToastKind kind)
        {
            // the same message again within a few seconds just refreshes the existing toast
            if (text == lastToast && Time.unscaledTime - lastToastT < 4f && toasts.Count > 0)
            {
                lastToastT = Time.unscaledTime;
                toasts[0].t = Mathf.Min(toasts[0].t, 0.3f);
                return;
            }
            lastToast = text;
            lastToastT = Time.unscaledTime;
            Color c;
            string glyph;
            bool big = false;
            switch (kind)
            {
                case ToastKind.Good: c = Skin.H("2cc877"); glyph = "perks"; break;
                case ToastKind.Bad: c = Skin.H("f0445a"); glyph = "cross"; break;
                case ToastKind.Warn: c = Skin.H("ff9d2e"); glyph = "bang"; break;
                case ToastKind.Money: c = Skin.H("f5b81e"); glyph = "coin"; break;
                case ToastKind.Dex: c = Skin.H("9a5aff"); glyph = "dex"; break;
                case ToastKind.Sneaky: c = Skin.H("6a66a8"); glyph = "mask"; break;
                default: c = Skin.H("3a8cff"); glyph = "info"; break;
            }
            string show = text;
            if (text.StartsWith("TROPHY  "))
            {
                // "TROPHY  glyph  name  TIER": a cup, the name large
                var part = text.Split(new[] { "  " }, System.StringSplitOptions.RemoveEmptyEntries);
                if (part.Length >= 4)
                {
                    show = "<size=72%><color=#ffd23f>TROPHY UNLOCKED</color></size>\n" + part[2] + "  <size=80%>" + part[3] + "</size>";
                    big = true;
                    c = Skin.H("f5b81e");
                    glyph = "trophy";
                }
            }
            else if (text.StartsWith("LEVEL "))
            {
                int cut = text.IndexOf('!');
                if (cut > 0)
                {
                    show = "<size=125%><color=#ffd23f>" + text.Substring(0, cut + 1) + "</color></size>\n<size=88%>"
                        + text.Substring(cut + 1).Trim() + "</size>";
                    big = true;
                    c = UIKit.Aqua;
                    glyph = "up";
                }
            }
            float ic = big ? 56 : 38, left = ic + 22;
            var rt = Skin.Glass(toastRoot, 20, "Toast", 0.9f, Color.Lerp(c, Skin.GlassTop, 0.52f), Color.Lerp(c, Skin.GlassLow, 0.82f));
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            var bub = Skin.Bubble(rt, ic, c, glyph, "Icon");
            bub.anchorMin = bub.anchorMax = new Vector2(0, 0.5f);
            bub.anchoredPosition = new Vector2(ic * 0.5f + 9, 0);
            bub.gameObject.AddComponent<Sway>().Set(big ? 7f : 3f, big ? 1.6f : 1f, 0);
            var t = KeyText.Make(rt, big ? 22 : 19.5f, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Msg");
            t.text = show;
            var pref = t.Preferred(420);
            t.Rt.Fill(left, 4, 14, 5);
            rt.sizeDelta = new Vector2(Mathf.Min(420, Mathf.Ceil(pref.x) + 4) + left + 18, Mathf.Max(ic + 14, Mathf.Ceil(pref.y) + 20));
            rt.anchoredPosition = new Vector2(-560, 0);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            toasts.Insert(0, new ToastItem { rt = rt, cg = cg, life = big ? 8f : 6f });
            while (toasts.Count > 6)
            {
                Destroy(toasts[toasts.Count - 1].rt.gameObject);
                toasts.RemoveAt(toasts.Count - 1);
            }
            if (big) Skin.Burst(rt, 0, 0.5f, new Vector2(ic * 0.5f + 9, 0), 12, c, 230f);
            if (kind == ToastKind.Money) Sfx.Play(SfxId.Cash, 0.5f);
            else if (kind == ToastKind.Bad) Sfx.Play(SfxId.Error, 0.5f);
            else if (kind == ToastKind.Dex) Sfx.Play(SfxId.LevelUp, 0.45f, 1.2f);
            else Sfx.Play(SfxId.Notify, 0.3f);
        }

        void UpdateToasts(float dt)
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var tt = toasts[i];
                tt.t += dt;
                if (tt.t > tt.life) { Destroy(tt.rt.gameObject); toasts.RemoveAt(i); }
            }
            // it must end above the chat (while somebody talks) or the bottom of the screen: the oldest make room
            bool talk = UIState.ChatOpen;
            for (int i = 0; i < chatLines.Count && !talk; i++) talk = Time.time - chatLines[i].time < 11f;
            float room = root.rect.height + ToastY - (talk ? 160 + chatLift + Mathf.Min(280, chatLines.Count * 34)
                : RadioCard.Showing ? RadioCard.Top + 16
                : 60), total = 0;
            for (int i = 0; i < toasts.Count; i++)
            {
                total += toasts[i].rt.sizeDelta.y + 8;
                if (i > 0 && total > room) toasts[i].t = Mathf.Max(toasts[i].t, toasts[i].life - 0.5f);
            }
            float y = 0;
            for (int i = 0; i < toasts.Count; i++)
            {
                var tt = toasts[i];
                float slide = EaseOut(Mathf.Clamp01(tt.t * 4f)), over = Mathf.Sin(Mathf.Clamp01(tt.t * 2.6f) * Mathf.PI) * 14f;
                float ty = Mathf.Lerp(tt.rt.anchoredPosition.y, -y, tt.t < 0.1f ? 1 : 1 - Mathf.Exp(-14 * dt));
                tt.rt.anchoredPosition = new Vector2((1 - slide) * -560 + over * slide, ty);
                tt.cg.alpha = Mathf.Clamp01((tt.life - tt.t) * 2);
                y += tt.rt.sizeDelta.y + 8;
            }
        }

        void AddChat(string rich)
        {
            var t = UIKit.Text(chatLog, rich, 22, Color.white, UIKit.Body, TextAlignmentOptions.BottomLeft, "Line");
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(11, 15, 31, 255);
            chatLines.Add((t, Time.time));
            while (chatLines.Count > 8) { Destroy(chatLines[0].t.gameObject); chatLines.RemoveAt(0); }
        }

        void SendChat(string s)
        {
            s = s.Trim();
            if (s.Length > 0 && NetGame.I != null)
            {
                var w = new W();
                w.B(Cmd.Chat).Str(s);
                NetGame.I.Cmd(w.ToArray());
            }
            CloseChat();
        }

        void CloseChat()
        {
            chatInput.DeactivateInputField();
            chatInput.gameObject.SetActive(false);
            UIState.ChatOpen = false;
            UIState.ApplyCursor();
        }

        void NextPopup()
        {
            if (popQueue.Count == 0)
            {
                popup.gameObject.SetActive(false);
                UIState.PopupOpen = false;
                UIState.ApplyCursor();
                return;
            }
            var (t, b) = popQueue.Dequeue();
            // a finished job: its stars come down one by one, big, instead of as a line of text
            int at = b.IndexOfAny(new[] { '★', '☆' }), len = 0;
            starN = 0;
            popT = 0;
            starShown = 0;
            while (at >= 0 && at + len < b.Length && (b[at + len] == '★' || b[at + len] == '☆'))
            {
                if (b[at + len] == '★') starN++;
                len++;
            }
            bool rated = len == 5;
            if (rated) b = b.Remove(at, len).Insert(at, "").Replace("\n   +", "\n+");
            popWin.sizeDelta = new Vector2(860, rated ? 800 : 640);
            starRow.gameObject.SetActive(rated);
            popBody.Rt.Fill(30, rated ? 124 : 20, 30, 20);
            popGlyph.sprite = IconPainter.Glyph(rated ? "trophy" : "msg");
            popGlyphS.sprite = popGlyph.sprite;
            for (int i = 0; i < 5; i++) stars[i].localScale = Vector3.zero;
            if (!rated) starN = 0;
            popTitle.text = t;
            popup.gameObject.SetActive(true);
            popBody.text = OnPaper(In.Prompt(b));
            popWin.localScale = Vector3.one * 0.8f;
            UIState.PopupOpen = true;
            UIState.ApplyCursor();
            Sfx.Play(SfxId.Open, 0.5f);
        }

        /// <summary>Text colours meant for dark glass, made dark enough for paper.</summary>
        static string OnPaper(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<color=#([0-9a-fA-F]{6})(?:[0-9a-fA-F]{2})?>",
            m =>
            {
                var c = Skin.H(m.Groups[1].Value.ToLowerInvariant());
            if (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f < 0.42f) return m.Value;
                Color.RGBToHSV(c, out float h, out float sa, out float v);
                return "<color=#"
                    + UIKit.Hex(Color.HSVToRGB(h, sa < 0.08f ? sa
                        : Mathf.Min(1, sa * 1.5f + 0.25f), v * (h > 0.08f && h < 0.55f ? 0.58f : 0.76f))) + ">";
            });

        /// <summary>The stars drop in one after the other, each with a pling; five of them make the paper rain bubbles.</summary>
        void UpdateStars(float dt)
        {
            popT += dt;
            for (int i = 0; i < starN; i++)
            {
                float k = Mathf.Clamp01((popT - 0.45f - i * 0.24f) / 0.22f);
                if (k <= 0) break;
                stars[i].localScale = Vector3.one * (k + 0.9f * Mathf.Sin(k * Mathf.PI));
                stars[i].localRotation = Quaternion.Euler(0, 0, (1 - k) * 70f + (k >= 1 ? Mathf.Sin(popT * 2.2f + i * 0.8f) * 5f : 0));
                if (k < 0.9f || starShown > i) continue;
                starShown = i + 1;
                Sfx.Play(SfxId.Ding, 0.45f, 0.9f + i * 0.14f);
                Skin.Burst(stars[i], 0.5f, 0.5f, Vector2.zero, 7, UIKit.Sun, 190f);
                if (i == 4)
                {
                    Sfx.Play(SfxId.LevelUp, 0.5f);
                    for (int b = 0; b < 5; b++)
                        Skin.Burst(stars[b], 0.5f, 0.5f, Vector2.zero, 9, b % 2 == 0 ? UIKit.Aqua : UIKit.Sun, 420f);
                }
            }
        }

        void ClosePopup() { Sfx.Play(SfxId.Close, 0.4f); NextPopup(); }
    }
}
