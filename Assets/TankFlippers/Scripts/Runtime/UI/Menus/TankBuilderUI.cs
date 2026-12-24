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
        static float dw = 1.2f, dh = 0.55f, dd = 0.45f;
        static int frame = 1, stand = 1, bg = 1, shape = 0, landBg = BackArt.Cork, viv = VivShape.Front;
        static bool land, pool;

        Canvas canvas;
        TextMeshProUGUI stats, priceText, status;
        Button orderBtn;
        float refreshT;

        public static int Packed => ItemDB.PackSpec(dw, dh, dd, frame, stand, land ? landBg : bg, shape, land, land && pool ? viv : 0);
        float previewT = -1;

        public static void Open()
        {
            if (I != null || World.I == null || !World.I.AtShop) return;
            var go = new GameObject("TankBuilderUI");
            I = go.AddComponent<TankBuilderUI>();
            I.Build();
            UIState.BuilderOpen = true;
            UIState.ApplyCursor();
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
            UIState.BuilderOpen = false;
            UIState.ApplyCursor();
            if (TownView.I != null) TownView.I.ViewOff();
            Sfx.Play(SfxId.Close, 0.5f);
        }

        static string Cm(float v) => v >= 1f ? (Mathf.Round(v * 20f) / 20f).ToString("0.00") + " m" : Mathf.RoundToInt(v * 100f) + " cm";

        void Build()
        {
            canvas = UIKit.MakeCanvas("TankBuilderCanvas", 70);
            var inner = Skin.Window(canvas.transform, 690, 1006, "GLASS ACT", UIKit.Sky, out var win, "tank");
            Canvas.ForceUpdateCanvases(); // (a big UI scale leaves less than the window's height: it shrinks to fit)
            win.localScale = Vector3.one * Mathf.Min(1f, ((RectTransform)canvas.transform).rect.height * 0.98f / 1030f);
            win.anchorMin = win.anchorMax = win.pivot = new Vector2(1, 0.5f);
            win.anchoredPosition = new Vector2(-56, 0);
            var panel = UIKit.Node(inner, "Body");
            panel.Fill();
            var v = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(34, 34, 16, 26);
            v.spacing = 9;
            v.childControlHeight = true;
            v.childControlWidth = true;
            v.childForceExpandHeight = false;
            var sub = UIKit.Text(panel, "Any size, any shape. Built while you wait!", 21, new Color(0.9f, 0.98f, 1f, 0.95f), UIKit.Bold,
                TextAlignmentOptions.Center);
            UIKit.Size(sub, 28);

            Row(panel, "Kind", new[] { "Aquarium", "Terrarium", "Vivarium" }, land ? pool ? 2 : 1 : 0, i =>
            {
                land = i > 0;
                pool = i == 2;
                if (pool)
                {
                    dw = Mathf.Max(dw, ItemDB.VivW);
                    dh = Mathf.Max(dh, ItemDB.VivH);
                    dd = Mathf.Max(dd, ItemDB.VivD);
                }
                if (land)
                {
                    dw = Mathf.Max(0.3f, Mathf.Round(dw * 10f) / 10f);
                    dh = Mathf.Max(0.3f, Mathf.Round(dh * 10f) / 10f);
                    dd = Mathf.Max(0.3f, Mathf.Round(dd * 10f) / 10f);
                }
                rebuild = true;
            });
            // (a vivarium is always a box: what one chooses is where the water goes)
            bool vv = land && pool;
            if (vv)
            {
                var shores = new string[VivShape.Count - 1];
                System.Array.Copy(VivShape.Names, 1, shores, 0, shores.Length);
                Row(panel, "Shore", shores, viv - 1, i => viv = i + 1);
            }
            else Row(panel, "Shape", TankShape.Names, shape, i => shape = i);
            SizeRow(panel, "Width", vv ? ItemDB.VivW : ItemDB.CustomWMin, ItemDB.CustomWMax, dw, x => dw = x);
            SizeRow(panel, "Height", vv ? ItemDB.VivH : ItemDB.CustomHMin, ItemDB.CustomHMax, dh, x => dh = x);
            SizeRow(panel, "Depth", vv ? ItemDB.VivD : ItemDB.CustomDMin, ItemDB.CustomDMax, dd, x => dd = x);
            Row(panel, "Frame", ItemDB.FrameNames, frame, i => frame = i);
            Row(panel, "Stand", ItemDB.StandNames, stand, i => stand = i);
            // (only what your level can buy)
            var backs = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= BackArt.SavannaPic; i++) if (BackArt.Get(i).level <= Meta.I.Level && (i == 0 || i >= BackArt.Land == land))
                backs.Add(i);
            if (!backs.Contains(bg) && !land) bg = 1;
            if (!backs.Contains(landBg)) landBg = backs.Count > 1 && land ? backs[1] : BackArt.Cork;
            Row(panel, land ? "Back wall"
                : "Backdrop", backs.ConvertAll(i => BackArt.Get(i).name).ToArray(), backs.IndexOf(land ? landBg : bg), i =>
                {
                    if (land) landBg = backs[i]; else bg = backs[i];
                });

            var box = Skin.PaperCard(panel, 18, "Slip");
            UIKit.Size(box, 122);
            stats = UIKit.Text(box, "", 22, UIKit.Ink, UIKit.Body, TextAlignmentOptions.TopLeft);
            stats.rectTransform.Fill(20, 10, 18, 12);
            priceText = UIKit.Text(box, "", 44, Skin.H("1f9a5a"), UIKit.Title, TextAlignmentOptions.BottomRight);
            priceText.rectTransform.Fill(18, 8, 20, 8);

            status = UIKit.Text(panel, "", 21, UIKit.Cream, UIKit.Body, TextAlignmentOptions.Center);
            UIKit.Size(status, 30);

            var btns = UIKit.HRow(panel, 14, "Buttons");
            UIKit.Size(btns, 70);
            btns.childForceExpandWidth = true;
            orderBtn = UIKit.Button(btns.transform, "ORDER", OrderIt, Skin.H("2fc4b8"), Skin.H("071427"), 30, "Order");
            UIKit.Size(orderBtn, 70, -1, 2);
            var close = UIKit.Button(btns.transform, "CLOSE", Close, Skin.H("1c2f63"), Color.white, 26, "Close");
            UIKit.Size(close, 70, -1, 1);
            Refresh();
        }

        void Row(Transform parent, string label, string[] values, int index, System.Action<int> set)
        {
            var row = UIKit.HRow(parent, 12, label);
            UIKit.Size(row, 54);
            var l = UIKit.Text(row.transform, label, 25, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft);
            UIKit.Size(l, 54, 142);
            var sel = Selector.Make(row.transform, values, index, i => { set(i); Changed(); });
            UIKit.Size(sel, 54, -1, 1);
        }

        /// <summary>A size slider in 5 cm steps; the preview rebuilds once the handle rests.</summary>
        void SizeRow(Transform parent, string label, float min, float max, float val, System.Action<float> set)
        {
            var row = UIKit.HRow(parent, 12, label);
            UIKit.Size(row, 54);
            row.childControlWidth = true;
            row.childForceExpandWidth = false;
            var l = UIKit.Text(row.transform, label, 25, Color.white, UIKit.Bold, TextAlignmentOptions.MidlineLeft);
            UIKit.Size(l, 54, 142);
            var holder = UIKit.Node(row.transform, "Slider");
            UIKit.Size(holder, 54, -1, 1);
            float step = land ? ItemDB.LandStep : ItemDB.CustomStep;
            if (land) min = Mathf.Max(min, ItemDB.LandMin);
            float lo = Mathf.Round(min / step), hi = Mathf.Round(max / step); // whole steps of 5 cm (terrariums: 10 cm)
            WaterSlider.Make(holder, lo, hi, Mathf.Round(val / step), x =>
            {
                set(x * step);
                if (Time.unscaledTime - lastTick > 0.05f)
                {
                    lastTick = Time.unscaledTime;
                    Sfx.Play(SfxId.Click, 0.18f, 0.9f + (x - lo) / Mathf.Max(1f, hi - lo) * 0.6f);
                }
                previewT = 0.18f;
                Refresh();
            }, x => Cm(x * step), true, 108, 25);
        }

        static float lastTick;

        bool rebuild;
        void Changed()
        {
            if (rebuild) { rebuild = false; Close_Rebuild(); }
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
            string fun = litres < 40 ? "Desk buddy"
                : litres < 150 ? "Living-room classic"
                : litres < 500 ? "Show tank"
                : litres < 1500 ? "Monster tank"
                : litres < 4000 ? "Public-aquarium vibes"
                : "Is that a swimming pool?";
            if (land)
            {
                string who = pool ? VivShape.Hints[viv]
                    : s.size.x >= 1.5f ? "Room for an iguana"
                    : s.size.y > s.size.x * 1.15f ? "Tree frogs love it tall"
                    : s.size.x >= 1f ? "Dragon-sized"
                    : s.size.x >= 0.6f ? "Gecko flat"
                    : "Studio for one frog";
                stats.text = (pool ? "" : "<b>" + Cm(s.size.x) + " x " + Cm(s.size.z) + " of land</b>  ") + "<color=#c8480a>"
                    + (pool ? "<b>" + who + "</b>" : who) + "</color>\nFootprint " + Cm(ext.x * 2f) + " x " + Cm(ext.y * 2f)
                    + "\nWith floor and wall, in " + Mathf.RoundToInt(secs) + " s";
            }
            else stats.text = "<b>" + Mathf.RoundToInt(litres).ToString("N0") + " litres</b>  <color=#c8480a>" + fun + "</color>\n" +
                         "Footprint " + Cm(ext.x * 2f) + " x " + Cm(ext.y * 2f) + "\n" + "Built in about " + Mathf.RoundToInt(secs) + " s";
            priceText.text = UIKit.Money(price);
            bool busy = m.orderSpec != -1;
            bool ok = !busy && m.money >= price;
            if (busy) status.text = "Building: " + ItemDB.CustomName(m.orderSpec) + " ("
                + Mathf.CeilToInt(World.I != null ? World.I.OrderLeftNow : 0) + " s left)";
            else if (ext.x * 2f > 11f || ext.y * 2f > 8f)
                status.text = "<color=#ffd27a>That's huge: make sure your shop floor has room!</color>";
            else if (m.money < price) status.text = "You have " + UIKit.Money(m.money) + ". Not enough for this one.";
            else status.text = "It goes on the pick-up pad in the workshop when it's done.";
            orderBtn.interactable = ok;
            UIKit.SetLabel(orderBtn, busy ? "BUILDING..." : "ORDER " + UIKit.Money(price));
            orderBtn.image.color = ok ? Skin.H("2fc4b8") : new Color(0.45f, 0.45f, 0.52f);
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
            if (previewT > 0)
            {
                previewT -= Time.unscaledDeltaTime;
                if (previewT <= 0 && TownView.I != null) { TownView.I.ShowPreview(Packed); TownView.I.ViewOn(); }
            }
        }

        /// <summary>Test hook: set a design without clicking.</summary>
        public static void TestSet(float w_, float h_, float d_, int f_, int s_, int b_, int shape_ = 0, bool land_ = false, int viv_ = 0)
        {
            land = land_;
            pool = viv_ > 0;
            if (pool) viv = viv_;
            if (land_) landBg = b_;
            dw = w_;
            dh = h_;
            dd = d_;
            frame = f_;
            stand = s_;
            if (!land_) bg = b_;
            shape = shape_;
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
