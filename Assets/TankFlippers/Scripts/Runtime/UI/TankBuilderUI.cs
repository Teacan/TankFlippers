using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TF
{
    /// <summary>Glass Act's custom-tank designer: pick a shape, drag width / height / depth freely (5 cm steps), choose
    /// frame, stand and backdrop, watch the tank change on the podium, see litres / price / build time and order it
    /// (Cmd.CustomOrder).</summary>
    public class TankBuilderUI : MonoBehaviour
    {
        public static TankBuilderUI I;
        // the last design (kept between visits)
        static float dw = 1.2f, dh = 0.55f, dd = 0.45f; static int frame = 1, stand = 1, bg = 1, shape = 0;

        Canvas canvas;
        TextMeshProUGUI stats, priceText, status;
        Button orderBtn;
        float refreshT;

        public static int Packed => ItemDB.PackSpec(dw, dh, dd, frame, stand, bg, shape);
        float previewT = -1;

        public static void Open()
        {
            if (I != null || World.I == null || !World.I.AtShop) return;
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

        static string Cm(float v) => v >= 1f ? (Mathf.Round(v * 20f) / 20f).ToString("0.00") + " m" : Mathf.RoundToInt(v * 100f) + " cm";

        void Build()
        {
            canvas = UIKit.MakeCanvas("TankBuilderCanvas", 70);
            var panel = UIKit.Shadowed(canvas.transform, UIKit.Navy, 26);
            ((RectTransform)panel.transform.parent).At(1, 0.5f, new Vector2(-50, 0), new Vector2(660, 920));
            UIKit.Outline(panel, UIKit.Sky, 4);
            var v = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(34, 34, 24, 24); v.spacing = 10; v.childControlHeight = true; v.childControlWidth = true; v.childForceExpandHeight = false;

            var h = UIKit.Heading(panel.transform, "GLASS ACT", 46, UIKit.Sky, TextAlignmentOptions.Center); UIKit.Size(h, 54);
            var sub = UIKit.Text(panel.transform, "Any size, any shape. Built while you wait!", 22, UIKit.Cream, UIKit.Body, TextAlignmentOptions.Center); UIKit.Size(sub, 30);

            Row(panel.transform, "Shape", TankShape.Names, shape, i => shape = i);
            SizeRow(panel.transform, "Width", ItemDB.CustomWMin, ItemDB.CustomWMax, dw, x => dw = x);
            SizeRow(panel.transform, "Height", ItemDB.CustomHMin, ItemDB.CustomHMax, dh, x => dh = x);
            SizeRow(panel.transform, "Depth", ItemDB.CustomDMin, ItemDB.CustomDMax, dd, x => dd = x);
            Row(panel.transform, "Frame", ItemDB.FrameNames, frame, i => frame = i);
            Row(panel.transform, "Stand", ItemDB.StandNames, stand, i => stand = i);
            // (only what your level can buy)
            var backs = new System.Collections.Generic.List<int>(); for (int i = 0; i < BackArt.Count; i++) if (BackArt.Get(i).level <= Meta.I.Level) backs.Add(i);
            if (!backs.Contains(bg)) bg = 1;
            Row(panel.transform, "Backdrop", backs.ConvertAll(i => BackArt.Get(i).name).ToArray(), backs.IndexOf(bg), i => bg = backs[i]);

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

        /// <summary>A size slider in 5 cm steps; the preview rebuilds once the handle rests.</summary>
        void SizeRow(Transform parent, string label, float min, float max, float val, System.Action<float> set)
        {
            var row = UIKit.HRow(parent, 12, label); UIKit.Size(row, 56);
            row.childControlWidth = true; row.childForceExpandWidth = false;
            var l = UIKit.Text(row.transform, label, 26, UIKit.Cream, UIKit.Bold, TextAlignmentOptions.Left); UIKit.Size(l, 56, 150);
            var bgr = UIKit.Node(row.transform, "Slider"); UIKit.Size(bgr, 56, -1, 1);
            var sl = bgr.gameObject.AddComponent<Slider>();
            var track = UIKit.Panel(bgr, new Color(0, 0, 0, 0.4f), 10, "Track");
            track.rectTransform.anchorMin = new Vector2(0, 0.5f); track.rectTransform.anchorMax = new Vector2(1, 0.5f); track.rectTransform.sizeDelta = new Vector2(0, 16);
            var fillArea = UIKit.Node(bgr, "FillArea"); fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.sizeDelta = new Vector2(-20, 16);
            var fill = UIKit.Panel(fillArea, UIKit.Sky, 8, "Fill"); fill.rectTransform.sizeDelta = new Vector2(10, 0);
            var handleArea = UIKit.Node(bgr, "HandleArea"); handleArea.Fill(14, 0, 14, 0);
            var handle = UIKit.Panel(handleArea, Color.white, 18, "Handle"); handle.rectTransform.sizeDelta = new Vector2(34, 0);
            UIKit.Outline(handle, UIKit.Ink, 3);
            sl.fillRect = fill.rectTransform; sl.handleRect = handle.rectTransform; sl.targetGraphic = handle;
            // whole steps of 5 cm
            sl.wholeNumbers = true; sl.minValue = Mathf.Round(min / ItemDB.CustomStep); sl.maxValue = Mathf.Round(max / ItemDB.CustomStep);
            sl.value = Mathf.Round(val / ItemDB.CustomStep);
            var vt = UIKit.Text(row.transform, Cm(val), 26, UIKit.Sun, UIKit.Title, TextAlignmentOptions.MidlineRight); UIKit.Size(vt, 56, 120);
            sl.onValueChanged.AddListener(x =>
            {
                float m = x * ItemDB.CustomStep; set(m); vt.text = Cm(m);
                if (Time.unscaledTime - lastTick > 0.05f) { lastTick = Time.unscaledTime; Sfx.Play(SfxId.Click, 0.18f, 0.9f + (x - sl.minValue) / Mathf.Max(1f, sl.maxValue - sl.minValue) * 0.6f); }
                previewT = 0.18f; Refresh();
            });
        }
        static float lastTick;

        void Changed()
        {
            Sfx.Play(SfxId.Click, 0.4f, 1.1f);
            if (TownView.I != null) { TownView.I.ShowPreview(Packed); TownView.I.ViewOn(); }
            Refresh();
        }

        void Refresh()
        {
            var m = Meta.I;
            int packed = Packed;
            var s = ItemDB.CustomSpec(packed, 1);
            int price = m.Price(ItemDB.CustomPrice(packed));
            float secs = ItemDB.CustomBuildTime(packed);
            float litres = ItemDB.Litres(s);
            var ext = TankShape.Extents(s.shape, s.size);
            string fun = litres < 40 ? "Desk buddy" : litres < 150 ? "Living-room classic" : litres < 500 ? "Show tank" : litres < 1500 ? "Monster tank" : litres < 4000 ? "Public-aquarium vibes" : "Is that a swimming pool?";
            stats.text = "<b>" + Mathf.RoundToInt(litres).ToString("N0") + " litres</b>  <color=#9fd8ff>" + fun + "</color>\n" +
                         "Footprint " + Cm(ext.x * 2f) + " x " + Cm(ext.y * 2f) + "\n" + "Built in about " + Mathf.RoundToInt(secs) + " s";
            priceText.text = UIKit.Money(price);
            bool busy = m.orderSpec != -1;
            bool ok = !busy && m.money >= price;
            if (busy) status.text = "Building: " + ItemDB.CustomName(m.orderSpec) + " (" + Mathf.CeilToInt(World.I != null ? World.I.OrderLeftNow : 0) + " s left)";
            else if (ext.x * 2f > 11f || ext.y * 2f > 8f) status.text = "<color=#ffd27a>That's huge: make sure your shop floor has room!</color>";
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
            if (World.I == null || !World.I.AtShop || TownView.I == null) { Close(); return; }
            var kb = Keyboard.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || In.PadBack) { Close(); return; }
            refreshT -= Time.unscaledDeltaTime;
            if (refreshT <= 0) { refreshT = 0.5f; Refresh(); }
            if (previewT > 0) { previewT -= Time.unscaledDeltaTime; if (previewT <= 0 && TownView.I != null) { TownView.I.ShowPreview(Packed); TownView.I.ViewOn(); } }
        }

        /// <summary>Test hook: set a design without clicking.</summary>
        public static void TestSet(float w_, float h_, float d_, int f_, int s_, int b_, int shape_ = 0)
        {
            dw = w_; dh = h_; dd = d_; frame = f_; stand = s_; bg = b_; shape = shape_;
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
