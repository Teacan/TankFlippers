using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Glass Act's custom-tank designer: pick width, height, depth, frame, stand and backdrop, watch the tank
    /// change on the podium, see the price / build time / level, and order it (Cmd.CustomOrder).</summary>
    public class TankBuilderUI : MonoBehaviour
    {
        public static TankBuilderUI I;
        // the last design (kept between visits)
        static int wi = 6, hi = 3, di = 2, frame = 1, stand = 1, bg = 1;

        Canvas canvas;
        TextMeshProUGUI stats, priceText, status;
        Button orderBtn;
        float refreshT;

        public static int Packed => ItemDB.PackSpec(wi, hi, di, frame, stand, bg);

        public static void Open()
        {
            if (I != null || World.I == null || !World.I.InTown) return;
            var go = new GameObject("TankBuilderUI");
            I = go.AddComponent<TankBuilderUI>();
            I.Build();
            UIState.BuilderOpen = true; UIState.ApplyCursor();
            if (TownView.I != null) { TownView.I.ShowPreview(Packed); TownView.I.ViewOn(); }
            Sfx.Play(SfxId.Open, 0.6f);
        }

        public static void Close()
        {
            if (I == null) return;
            Destroy(I.gameObject);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (canvas != null) Destroy(canvas.gameObject);
            UIState.BuilderOpen = false; UIState.ApplyCursor();
            if (TownView.I != null) TownView.I.ViewOff();
            Sfx.Play(SfxId.Close, 0.5f);
        }

        static string[] Range(float a, float step, int n)
        {
            var r = new string[n];
            for (int i = 0; i < n; i++) r[i] = Mathf.RoundToInt((a + step * i) * 100f) + " cm";
            return r;
        }

        void Build()
        {
            canvas = UIKit.MakeCanvas("TankBuilderCanvas", 70);
            var panel = UIKit.Shadowed(canvas.transform, UIKit.Navy, 26);
            ((RectTransform)panel.transform.parent).At(1, 0.5f, new Vector2(-60, 0), new Vector2(640, 880));
            UIKit.Outline(panel, UIKit.Sky, 4);
            var v = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(34, 34, 28, 28); v.spacing = 12; v.childControlHeight = true; v.childControlWidth = true; v.childForceExpandHeight = false;

            var h = UIKit.Heading(panel.transform, "GLASS ACT", 46, UIKit.Sky, TextAlignmentOptions.Center); UIKit.Size(h, 54);
            var sub = UIKit.Text(panel.transform, "Design your own tank. Built while you wait!", 22, UIKit.Cream, UIKit.Body, TextAlignmentOptions.Center); UIKit.Size(sub, 30);

            Row(panel.transform, "Width", Range(ItemDB.CustomW0, ItemDB.CustomWStep, ItemDB.CustomWN), wi, i => wi = i);
            Row(panel.transform, "Height", Range(ItemDB.CustomH0, ItemDB.CustomHStep, ItemDB.CustomHN), hi, i => hi = i);
            Row(panel.transform, "Depth", Range(ItemDB.CustomD0, ItemDB.CustomDStep, ItemDB.CustomDN), di, i => di = i);
            Row(panel.transform, "Frame", ItemDB.FrameNames, frame, i => frame = i);
            Row(panel.transform, "Stand", ItemDB.StandNames, stand, i => stand = i);
            Row(panel.transform, "Backdrop", ItemDB.BackgroundNames, bg, i => bg = i);

            var box = UIKit.Panel(panel.transform, new Color(0, 0, 0, 0.28f), 16); UIKit.Size(box, 128);
            stats = UIKit.Text(box.transform, "", 23, Color.white, UIKit.Body, TextAlignmentOptions.TopLeft);
            stats.rectTransform.Fill(18, 10, 18, 10);
            priceText = UIKit.Text(box.transform, "", 40, UIKit.Sun, UIKit.Title, TextAlignmentOptions.BottomRight);
            priceText.rectTransform.Fill(18, 8, 18, 8);

            status = UIKit.Text(panel.transform, "", 21, UIKit.Cream, UIKit.Body, TextAlignmentOptions.Center); UIKit.Size(status, 30);

            var btns = UIKit.HRow(panel.transform, 14, "Buttons"); UIKit.Size(btns, 70);
            btns.childForceExpandWidth = true;
            orderBtn = UIKit.Button(btns.transform, "ORDER", OrderIt, UIKit.Coral, Color.white, 30); UIKit.Size(orderBtn, 70, -1, 2);
            var close = UIKit.Button(btns.transform, In.Prompt("CLOSE [ESC]"), Close, UIKit.Navy3, Color.white, 24); UIKit.Size(close, 70, -1, 1);
            Refresh();
        }

        void Row(Transform parent, string label, string[] values, int index, System.Action<int> set)
        {
            var row = UIKit.HRow(parent, 12, label); UIKit.Size(row, 56);
            var l = UIKit.Text(row.transform, label, 26, UIKit.Cream, UIKit.Bold, TextAlignmentOptions.Left); UIKit.Size(l, 56, 150);
            var sel = Selector.Make(row.transform, values, index, i => { set(i); Changed(); });
            UIKit.Size(sel, 56, -1, 1);
        }

        void Changed()
        {
            Sfx.Play(SfxId.Click, 0.4f, 1.1f);
            if (TownView.I != null) TownView.I.ShowPreview(Packed);
            Refresh();
        }

        void Refresh()
        {
            var m = Meta.I;
            int packed = Packed;
            var s = ItemDB.CustomSpec(packed, 1);
            int price = m.Price(ItemDB.CustomPrice(packed)), lvl = ItemDB.CustomLevel(packed);
            float secs = ItemDB.CustomBuildTime(packed);
            stats.text = Mathf.RoundToInt(ItemDB.Litres(s)) + " litres\n" + "Built in about " + Mathf.RoundToInt(secs) + " s\n" +
                         (lvl > m.Level ? "<color=#ff8a7a>Needs level " + lvl + "</color>" : "Level " + lvl + "+");
            priceText.text = UIKit.Money(price);
            bool busy = m.orderSpec >= 0;
            bool ok = !busy && lvl <= m.Level && m.money >= price;
            if (busy) status.text = "Building: " + ItemDB.CustomName(m.orderSpec) + " (" + Mathf.CeilToInt(World.I != null ? World.I.OrderLeftNow : 0) + " s left)";
            else if (lvl > m.Level) status.text = "Too big for now: smaller tanks unlock bigger builds as you level up.";
            else if (m.money < price) status.text = "You have " + UIKit.Money(m.money) + ". Not enough for this one.";
            else status.text = "It goes on the pick-up pad in the workshop when it's done.";
            orderBtn.interactable = ok;
            UIKit.SetLabel(orderBtn, busy ? "BUILDING..." : "ORDER " + UIKit.Money(price));
            orderBtn.image.color = ok ? UIKit.Coral : new Color(0.45f, 0.45f, 0.52f);
        }

        void OrderIt()
        {
            int packed = Packed;
            NetGame.I.Cmd(new W().B(TF.Cmd.CustomOrder).I(packed).ToArray());
            Close();
        }

        void Update()
        {
            if (World.I == null || !World.I.InTown || TownView.I == null) { Close(); return; }
            var kb = Keyboard.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || In.PadBack) { Close(); return; }
            refreshT -= Time.unscaledDeltaTime;
            if (refreshT <= 0) { refreshT = 0.5f; Refresh(); }
        }

        /// <summary>Test hook: set a design without clicking.</summary>
        public static void TestSet(int w_, int h_, int d_, int f_, int s_, int b_)
        {
            wi = w_; hi = h_; di = d_; frame = f_; stand = s_; bg = b_;
            if (I != null) { I.Changed(); I.Close_Rebuild(); }
        }

        void Close_Rebuild()
        {
            // rebuild so the selectors show the new values
            if (canvas != null) Destroy(canvas.gameObject);
            Build();
        }
    }
}
