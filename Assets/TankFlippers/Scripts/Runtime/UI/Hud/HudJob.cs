using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>The checklist of a job.</summary>
    public partial class HUD
    {
        // ================================================================== job checklist (top-right)
        class TaskRow
        {
            public Task t;
            public RectTransform rt;
            public TextMeshProUGUI label, pct;
            public Image ring, disc, glyph;
            public int state = -1;
            public float shown, pop;
        }

        RectTransform jobPanel, hintPill;
        Image jobPlate;
        VGrad jobShade;
        RectTransform jobIcon;
        Image jobGlyph;
        string jobGlyphName = "";
        TextMeshProUGUI jobTitle, jobSub, jobTime, jobCount;
        RectTransform timePill;
        KeyText shopHint;
        readonly List<TaskRow> taskRows = new List<TaskRow>();
        int jobKey = -999;
        string jobSig = "";
        float jobBaseH = 86, jobH = 86, jobOut, trayOut;
        RectTransform putBack;
        TextMeshProUGUI putBackT;
        const float JobW = 430;

        void BuildJob()
        {
            jobPanel = Skin.Glass(game, 22, "Job", 0.86f);
            jobPanel.At(1, 1, new Vector2(-20, -20), new Vector2(JobW, 86));
            jobPlate = Skin.Img(jobPanel, Tex.RoundRect(16), Color.white, "Plate", Image.Type.Sliced);
            jobPlate.rectTransform.anchorMin = new Vector2(0, 1);
            jobPlate.rectTransform.anchorMax = Vector2.one;
            jobPlate.rectTransform.pivot = new Vector2(0.5f, 1);
            jobPlate.rectTransform.sizeDelta = new Vector2(-16, 70);
            jobPlate.rectTransform.anchoredPosition = new Vector2(0, -8);
            jobShade = Skin.Grad(jobPlate, UIKit.Pink, UIKit.Purple);
            Skin.Frame(jobPlate.transform, 16);
            jobIcon = Skin.Bubble(jobPlate.transform, 52, UIKit.Navy3, "shop", "Icon");
            jobIcon.anchorMin = jobIcon.anchorMax = new Vector2(0, 0.5f);
            jobIcon.anchoredPosition = new Vector2(35, 0);
            jobGlyph = jobIcon.Find("Glyph").GetComponent<Image>();
            jobTitle = UIKit.Heading(jobPlate.transform, "", 27, Color.white, TextAlignmentOptions.MidlineLeft);
            jobTitle.characterSpacing = 0;
            jobTitle.textWrappingMode = TextWrappingModes.NoWrap;
            jobTitle.enableAutoSizing = true;
            jobTitle.fontSizeMin = 14;
            jobTitle.fontSizeMax = 27;
            jobSub = UIKit.Text(jobPlate.transform, "", 17, new Color(1, 1, 1, 0.95f), UIKit.Bold, TextAlignmentOptions.MidlineLeft, "Sub");
            jobSub.textWrappingMode = TextWrappingModes.NoWrap;
            jobSub.enableAutoSizing = true;
            jobSub.fontSizeMin = 12;
            jobSub.fontSizeMax = 17;
            timePill = UIKit.Panel(jobPlate.transform, new Color(0.02f, 0.04f, 0.14f, 0.72f), 13, "Time").rectTransform;
            timePill.At(1, 1, new Vector2(-8, -8), new Vector2(84, 27));
            Skin.Glyph(timePill, "clock", UIKit.Sun, 0, 0.5f, new Vector2(6, 0), 18);
            jobTime = UIKit.Text(timePill, "", 17, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "T");
            jobTime.rectTransform.Fill(22, 0, 9, 1);
            jobTime.textWrappingMode = TextWrappingModes.NoWrap;
            jobCount = UIKit.Text(jobPlate.transform, "", 17, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "Count");
            jobCount.rectTransform.At(1, 0, new Vector2(-14, 7), new Vector2(110, 24));

            // the client's things that are still out: a warning row at the bottom of the job panel
            putBack = UIKit.Node(jobPanel, "PutBack");
            putBack.At(0, 1, Vector2.zero, new Vector2(JobW, 54));
            var wb = Skin.Bubble(putBack, 34, Skin.Orange, "bang", "Warn");
            wb.anchorMin = wb.anchorMax = new Vector2(0, 0.5f);
            wb.anchoredPosition = new Vector2(33, 0);
            putBackT = UIKit.Text(putBack, "", 18, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "T");
            putBackT.rectTransform.Fill(60, 0, 16, 0);
            putBackT.overflowMode = TextOverflowModes.Ellipsis;
            putBackT.enableAutoSizing = true;
            putBackT.fontSizeMin = 14;
            putBackT.fontSizeMax = 18;
            putBack.gameObject.SetActive(false);

            hintPill = Skin.Glass(game, 18, "Hint", 0.72f, null, null, false);
            hintPill.At(1, 1, new Vector2(-20, -120), new Vector2(300, 60));
            shopHint = KeyText.Make(hintPill, 19, new Color(0.95f, 0.98f, 1f, 1f), UIKit.Body, TextAlignmentOptions.MidlineLeft,
                "ShopHint");
            shopHint.Rt.Fill(18, 8, 16, 8);
        }

        void SetHint(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                if (hintPill.gameObject.activeSelf) hintPill.gameObject.SetActive(false);
                return;
            }
            if (!hintPill.gameObject.activeSelf) hintPill.gameObject.SetActive(true);
            if (shopHint.text == s) return;
            shopHint.text = s;
            var p = shopHint.Preferred(JobW - 34);
            hintPill.sizeDelta = new Vector2(Mathf.Min(JobW, Mathf.Ceil(p.x) + 38), Mathf.Ceil(p.y) + 20);
        }

        void UpdateJob(World world, Meta meta, float dt)
        {
            var j = meta.job;
            bool atJob = j != null && world.locId != 0 && world.locId == j.loc;
            int key = atJob ? j.seed : world.locId == 0 ? meta.closed ? -3 : -1 : -2;
            if (key != jobKey)
            {
                jobKey = key;
                string sig = key + "|" + meta.shopName + "|" + world.locId + "|" + (world.info != null ? world.info.name : "")
                    + (atJob ? "|" + j.title + j.client + j.decorWanted + "|" + j.wish + "|" + (int)j.twist + "|" + string.Join(",", Jobs.Order(j)) : "");
                if (sig != jobSig) { jobSig = sig; FillJob(world, meta, j, atJob); }
            }
            string outList = atJob ? world.jobOut : "";
            bool showOut = !string.IsNullOrEmpty(outList);
            if (putBack.gameObject.activeSelf != showOut) putBack.gameObject.SetActive(showOut);
            if (showOut)
            {
                putBackT.text = "<color=#ffc060>Put back in the tank:</color> " + outList;
                putBack.anchoredPosition = new Vector2(0, -jobBaseH + 8);
                putBack.GetChild(0).localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(Time.unscaledTime * 5f));
            }
            jobH = Mathf.Lerp(jobH, jobBaseH + (showOut ? 56 : 0), 1 - Mathf.Exp(-14 * dt));
            jobPanel.sizeDelta = new Vector2(JobW, jobH);
            // the tank designer stands where the job panel is: it slides out of the way
            jobOut = Mathf.Lerp(jobOut, UIState.BuilderOpen ? 1 : 0, 1 - Mathf.Exp(-10 * dt));
            float jx = -20 + (JobW + 60) * jobOut;
            jobPanel.anchoredPosition = new Vector2(jx, -20);
            hintPill.anchoredPosition = new Vector2(jx, -20 - jobH - 12); // (hangs under the job panel, whatever its height)
            if (atJob)
            {
                int done = 0;
                bool anyClean = false, sparkle = true;
                foreach (var r in taskRows)
                {
                    float p = meta.prog[(int)r.t];
                    bool cleanTask = Jobs.IsCleaning(r.t), ok = Jobs.Done(r.t, p), shiny = cleanTask && p >= Jobs.Spotless;
                    if (cleanTask)
                    {
                        anyClean = true;
                        if (!shiny) sparkle = false;
                    }
                    if (ok) done++;
                    int st = shiny ? 2 : ok ? 1 : 0;
                    if (st != r.state)
                    {
                        bool up = r.state >= 0 && st > r.state;
                        r.state = st;
                        r.glyph.sprite = IconPainter.Glyph(st == 0 ? IconPainter.TaskGlyph(r.t) : st == 1 ? "check" : "perks");
                        r.disc.color = st == 0 ? Skin.H("31447f") : st == 1 ? Skin.H("35b85c") : Skin.H("22a8d8");
                        r.ring.color = st == 0 ? UIKit.Aqua : st == 1 ? UIKit.Lime : Skin.H("9af2ff");
                        r.label.color = st == 0 ? Color.white
                            : st == 1 ? new Color(0.72f, 1f, 0.72f, 0.85f)
                            : new Color(0.7f, 0.95f, 1f, 0.95f);
                        if (up) { r.pop = 1; Skin.Burst(r.rt, 0, 0.5f, new Vector2(18, 0), 9, r.ring.color); }
                    }
                    // cleaning rings fill to "done" at 80%; the rest is the polish toward the spotless bonus
                    r.shown = Mathf.Lerp(r.shown, Mathf.Clamp01(p), 1 - Mathf.Exp(-8f * dt));
                    r.ring.fillAmount = r.state == 1 && !cleanTask ? 1 : r.shown;
                    r.pct.text = shiny || ok && !cleanTask ? "" : Mathf.FloorToInt(p * 100) + "%";
                    r.pct.color = ok ? new Color(0.72f, 1f, 0.72f, 0.85f) : new Color(1, 1, 1, 0.9f);
                    r.pop = Mathf.MoveTowards(r.pop, 0, dt * 2f);
                    r.ring.transform.parent.localScale = Vector3.one * (1 + 0.45f * Mathf.Sin(r.pop * Mathf.PI));
                }
                UpdateBonus(meta, j, dt);
                int sec = Mathf.FloorToInt(meta.jobTime);
                jobTime.text = (sec / 60) + ":" + (sec % 60).ToString("00");
                jobCount.text = done + " / " + taskRows.Count;
                string polish = anyClean
                    ? (sparkle ? "\n<color=#7ff0ff>Spotless! Bonus pay and XP when you finish.</color>"
                        : "\n<color=#9fdcff>Polish the cleaning to 97% for a spotless bonus.</color>")
                    : "";
                SetHint(done == taskRows.Count
                    ? (showOut ? "<color=#ffb040><b>Almost!</b></color> Put the client's things back, then drive home with the van."
                        : In.Prompt("<color=#8cff5a><b>All tasks done!</b></color> Drive home with the van (or [E] at the van) to finish.")
                            + polish)
                    : "");
            }
            else if (world.locId == 0)
            {
                if (meta.closed && meta.job == null)
                    SetHint("The shop is <color=#ffb040>closed</color>: turn the sign by the front door to let customers in.");
                else if (meta.ended == 1) SetHint("<color=#ffd23f>You saved the shop!</color> Keep playing as long as you like.");
                else SetHint(meta.job != null
                    ? "Job accepted: <b>" + meta.job.title + "</b>\n"
                        + (Locations.InTownSite(meta.job.loc)
                            ? "Drive the <color=#ffd23f>van</color> to <b>" + Locations.Address(meta.job.loc)
                                + "</b> (follow the beacon) or quick travel: " + In.Prompt("[E]") + " at the van."
                            : "Use the <color=#ffd23f>van</color> outside to get there.")
                    : In.Prompt("Open your phone [TAB] to accept a job, order supplies or buy fish."));
            }
            else SetHint("");
        }

        void FillJob(World world, Meta meta, JobOffer j, bool atJob)
        {
            foreach (var r in taskRows) Destroy(r.rt.gameObject);
            taskRows.Clear();
            FillBonus(null, 0);
            bool shop = world.locId == 0, night = world.locId == 14 || world.locId == 15, salt = atJob && j.water == Water.Salt;
            string g = shop ? "shop" : night ? "night" : atJob ? "drop" : "van";
            if (g != jobGlyphName)
            {
                jobGlyphName = g;
                jobGlyph.sprite = IconPainter.Glyph(g);
                jobIcon.Find("GlyphShadow").GetComponent<Image>().sprite = jobGlyph.sprite;
            }
            Color a = shop ? Skin.H("ff6cb0") : night ? Skin.H("8a6cff") : salt ? Skin.H("5db8ff") : Skin.H("33d9c6"),
                b = shop ? Skin.H("b83a9a") : night ? Skin.H("3d2a96") : salt ? Skin.H("2a5fc4") : Skin.H("157f9c");
            jobShade.top = a;
            jobShade.low = b;
            jobPlate.SetVerticesDirty();
            timePill.gameObject.SetActive(atJob);
            jobCount.gameObject.SetActive(atJob);
            float right = atJob ? 100 : 14;
            jobTitle.rectTransform.Fill(68, 28, right, 5);
            jobSub.rectTransform.Fill(68, 7, atJob ? 70 : 14, 40);
            if (!atJob)
            {
                jobTitle.text = shop ? meta.shopName : world.info != null ? world.info.name : "";
                jobSub.text = !shop ? "On the road" : meta.closed ? "Closed" : "Open for customers";
                jobBaseH = 86;
                return;
            }
            jobTitle.text = j.title;
            jobSub.text = j.client + " · " + (night ? "Night job"
                : j.Ill != Ailment.None ? "Treatment"
                : j.Viv ? "Vivarium"
                : j.water == Water.Land ? "Terrarium"
                : salt ? "Saltwater"
                : "Freshwater");
            float yy = -88;
            foreach (int t in Jobs.Order(j))
            {
                var r = new TaskRow { t = (Task)t };
                taskRows.Add(r);
                r.rt = UIKit.Node(jobPanel, "Task");
                r.rt.At(0, 1, new Vector2(16, yy), new Vector2(JobW - 32, 36));
                var ic = UIKit.Node(r.rt, "Icon");
                ic.At(0, 0.5f, new Vector2(18, 0), new Vector2(36, 36));
                ic.pivot = new Vector2(0.5f, 0.5f);
                Mid(Skin.Img(ic, Skin.Disc, Skin.Edge, "Back"), 37);
                Mid(Skin.Img(ic, Skin.Donut, Skin.H("1c2a5a"), "Track"), 36);
                r.ring = Mid(Skin.Img(ic, Skin.Donut, UIKit.Aqua, "Ring", Image.Type.Filled), 36);
                r.ring.fillMethod = Image.FillMethod.Radial360;
                r.ring.fillOrigin = 2;
                r.ring.fillAmount = 0;
                r.disc = Mid(Skin.Img(ic, Skin.Disc, Color.white, "Disc"), 26);
                r.glyph = Mid(Skin.Img(ic, IconPainter.Glyph("check"), Color.white, "Glyph"), 19);
                r.label = UIKit.Text(r.rt, Jobs.TaskName(t, j), 19, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft, "L");
                r.label.rectTransform.Fill(46, 0, 58, 1);
                r.label.textWrappingMode = TextWrappingModes.NoWrap;
                r.label.enableAutoSizing = true;
                r.label.fontSizeMin = 12;
                r.label.fontSizeMax = 19;
                r.pct = UIKit.Text(r.rt, "", 18, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineRight, "P");
                r.pct.rectTransform.At(1, 0.5f, new Vector2(-2, 0), new Vector2(60, 30));
                r.pct.textWrappingMode = TextWrappingModes.NoWrap;
                yy -= 39;
            }
            float extra = FillBonus(j, yy - 3);
            if (extra > 0) yy -= extra + 3;
            jobBaseH = -yy + 8;
        }
    }
}
