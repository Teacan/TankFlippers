using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>What the photo mode writes on the screen (never into the picture): the frame of the picked shape with thin
    /// thirds, one row of settings, one row of keys, a line that says where the picture went.</summary>
    public class PhotoBar : MonoBehaviour
    {
        PhotoMode mode;
        Canvas canvas;
        RectTransform root, tray, frame;
        readonly RectTransform[] shade = new RectTransform[4];
        TextMeshProUGUI[] values;
        KeyText keys;
        TextMeshProUGUI said;
        CanvasGroup trayCg, saidCg, gridCg;
        Image flash;
        float flashA;
        public bool Hidden { get; private set; }

        public static PhotoBar Make(PhotoMode m)
        {
            var c = UIKit.MakeCanvas("PhotoCanvas", 60);
            var b = c.gameObject.AddComponent<PhotoBar>();
            b.canvas = c;
            b.mode = m;
            b.Build();
            return b;
        }

        public void Show(bool on)
        {
            canvas.enabled = on;
            Hidden = false;
            flashA = 0;
            trayCg.alpha = 0;
        }

        public void Hide(bool on) => Hidden = on;

        public void Shutter() => flashA = 0.85f;

        void Build()
        {
            root = (RectTransform)canvas.transform;
            // outside the frame it gets dark
            for (int i = 0; i < 4; i++)
            {
                var s = UIKit.Node(root, "Shade");
                var img = s.gameObject.AddComponent<Image>();
                img.color = new Color(0.01f, 0.015f, 0.04f, 0.72f);
                img.raycastTarget = false;
                shade[i] = s;
            }
            frame = UIKit.Node(root, "Frame");
            var grid = UIKit.Node(frame, "Thirds");
            grid.Fill();
            gridCg = grid.gameObject.AddComponent<CanvasGroup>();
            void Line(float x0, float y0, float x1, float y1, Vector2 size)
            {
                var l = UIKit.Node(grid, "Line");
                l.anchorMin = new Vector2(x0, y0);
                l.anchorMax = new Vector2(x1, y1);
                l.sizeDelta = size;
                l.anchoredPosition = Vector2.zero;
                var i = l.gameObject.AddComponent<Image>();
                i.color = Color.white;
                i.raycastTarget = false;
            }
            for (int i = 1; i < 3; i++)
            {
                Line(i / 3f, 0, i / 3f, 1, new Vector2(1.5f, 0));
                Line(0, i / 3f, 1, i / 3f, new Vector2(0, 1.5f));
            }
            // the tray
            const float W = 1480, Cell = W / 8f;
            tray = Skin.Glass(root, 20, "Photo", 0.82f);
            tray.At(0.5f, 0, new Vector2(0, 26), new Vector2(W + 24, 124));
            trayCg = tray.gameObject.AddComponent<CanvasGroup>();
            values = new TextMeshProUGUI[mode.set.Length];
            for (int i = 0; i < values.Length; i++)
            {
                float x = 12 + Cell * i;
                var k = KeyText.Make(tray, 17, new Color(0.75f, 0.88f, 1f, 0.85f), UIKit.Bold, TextAlignmentOptions.Midline, "Name");
                k.Rt.At(0, 1, new Vector2(x, -12), new Vector2(Cell, 28));
                k.t.textWrappingMode = TextWrappingModes.NoWrap;
                k.text = "[" + (i + 1) + "] " + mode.set[i].name;
                var v = UIKit.Text(tray, "", 20, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "Value");
                v.rectTransform.At(0, 1, new Vector2(x + 4, -42), new Vector2(Cell - 8, 28));
                v.textWrappingMode = TextWrappingModes.NoWrap;
                v.enableAutoSizing = true;
                v.fontSizeMin = 14;
                v.fontSizeMax = 20;
                values[i] = v;
                if (i == 0) continue;
                var cut = UIKit.Node(tray, "Cut");
                cut.At(0, 1, new Vector2(x, -18), new Vector2(1.5f, 46));
                var ci = cut.gameObject.AddComponent<Image>();
                ci.color = new Color(1, 1, 1, 0.1f);
                ci.raycastTarget = false;
            }
            keys = KeyText.Make(tray, 17, new Color(0.85f, 0.93f, 1f, 0.8f), UIKit.Body, TextAlignmentOptions.Midline, "Keys");
            keys.Rt.At(0.5f, 0, new Vector2(0, 10), new Vector2(W, 34));
            keys.t.textWrappingMode = TextWrappingModes.NoWrap;
            // where the picture went
            var note = Skin.Glass(root, 18, "Said", 0.82f);
            note.At(0.5f, 0, new Vector2(0, 162), new Vector2(720, 44));
            saidCg = note.gameObject.AddComponent<CanvasGroup>();
            said = UIKit.Text(note, "", 19, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "T");
            said.rectTransform.Fill(14, 0, 14, 0);
            said.textWrappingMode = TextWrappingModes.NoWrap;
            said.enableAutoSizing = true;
            said.fontSizeMin = 12;
            said.fontSizeMax = 19;
            var f = UIKit.Node(root, "Flash");
            f.Fill();
            flash = f.gameObject.AddComponent<Image>();
            flash.raycastTarget = false;
            flash.color = Color.clear;
        }

        void LateUpdate()
        {
            mode.Finish();
            if (!canvas.enabled) return;
            float dt = Time.unscaledDeltaTime;
            // the frame: as big as fits
            var full = root.rect.size;
            float a = mode.Aspect;
            var size = a > full.x / full.y ? new Vector2(full.x, full.x / a) : new Vector2(full.y * a, full.y);
            frame.At(0.5f, 0.5f, Vector2.zero, size);
            float sx = (full.x - size.x) * 0.5f, sy = (full.y - size.y) * 0.5f;
            Put(0, 0, 0, sx, full.y);
            Put(1, full.x - sx, 0, sx, full.y);
            Put(2, sx, 0, size.x, sy);
            Put(3, sx, full.y - sy, size.x, sy);
            float want = Hidden ? 0 : 1;
            trayCg.alpha = Mathf.MoveTowards(trayCg.alpha, want, dt * 5f);
            gridCg.alpha = trayCg.alpha * 0.16f;
            for (int i = 0; i < values.Length; i++)
            {
                values[i].text = mode.set[i].Value;
                values[i].color = mode.set[i].at == 0 && i != PhotoMode.Size ? new Color(1, 1, 1, 0.62f) : UIKit.Sun;
            }
            keys.text = "[LMB] take the picture   [WASD] fly   [Scroll] zoom   [Space] [C] up, down   [Q] [E] tilt   [Shift] faster   [F] "
                + (mode.FocusHeld ? "let the focus go" : "hold the focus") + "   [R] reset   [O] folder   [Tab] hide   [K] back";
            said.text = PhotoMode.Message;
            saidCg.alpha = Mathf.MoveTowards(saidCg.alpha, PhotoMode.MessageT > 0 ? 1 : 0, dt * 5f);
            flashA = Mathf.MoveTowards(flashA, 0, dt * 3.2f);
            flash.color = new Color(1, 1, 1, flashA);
        }

        void Put(int i, float x, float y, float w, float h)
        {
            var s = shade[i];
            s.gameObject.SetActive(w > 0.5f && h > 0.5f);
            s.At(0, 0, new Vector2(x, y), new Vector2(w, h));
        }
    }
}
