using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>The game's name: fat letters with a thick ink edge that bob on the water.</summary>
    public class LogoArt : MonoBehaviour
    {
        class Letter
        {
            public RectTransform[] rt;
            public Vector2[] off;
            public Vector2 p;
            public float rot;
        }

        readonly List<Letter> letters = new List<Letter>();
        float t;
        static Material inkMat;

        public static RectTransform Make(Transform parent, bool dropIn)
        {
            var root = UIKit.Node(parent, "Logo");
            var l = root.gameObject.AddComponent<LogoArt>();
            l.t = dropIn ? 0 : 9;
            l.Build();
            l.Update();
            return root;
        }

        void Build()
        {
            var fa = UIKit.Logo;
            if (inkMat == null)
            {
                inkMat = new Material(fa.material) { name = "LogoInk" };
                inkMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.62f);
            }
            var layers = new RectTransform[7];
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i] = UIKit.Node(transform, "Layer" + i);
                layers[i].Fill();
            }
            var probe = UIKit.Text(transform, "", 100, Color.white, fa);
            probe.gameObject.SetActive(true);
            Line("TANK", 212, 30, -112, new Color[] { Skin.H("f4fffb"), Skin.H("35e0d4"), Skin.H("0f7fb0") }, layers, probe);
            Line("FLIPPERS", 172, 8, -284, new Color[] { Skin.H("fff0a0"), Skin.H("ffa12e"), Skin.H("c8322e") }, layers, probe);
            Destroy(probe.gameObject);
        }

        void Line(string s, float size, float x, float y, Color[] c, RectTransform[] layers, TextMeshProUGUI probe)
        {
            probe.fontSize = size;
            for (int i = 0; i < s.Length; i++)
            {
                string ch = s[i].ToString();
                float w = probe.GetPreferredValues(ch, 4000, 0).x + size * 0.018f;
                var l = new Letter { p = new Vector2(x + w * 0.5f, y + (i % 2 == 0 ? 5 : -5)), rot = (i % 2 == 0 ? 1 : -1) * (2f + i % 3),
                    rt = new RectTransform[layers.Length], off = new Vector2[layers.Length] };
                // 0-1 the ink behind everything (low and high), 2-5 the thick side of the letter, 6 its face
                for (int k = 0; k < layers.Length; k++)
                {
                    var t = UIKit.Text(layers[k], ch, size, k < 2 ? Skin.Edge
                        : k < 6 ? c[2]
                        : Color.white, UIKit.Logo, TextAlignmentOptions.Center, ch);
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    if (k < 2) t.fontSharedMaterial = inkMat;
                    if (k == 6)
                    {
                        t.enableVertexGradient = true;
                        t.colorGradient = new VertexGradient(c[0], c[0], c[1], c[1]);
                    }
                    l.rt[k] = t.rectTransform;
                    l.rt[k].anchorMin = l.rt[k].anchorMax = new Vector2(0, 1);
                    l.rt[k].sizeDelta = new Vector2(size * 1.6f, size * 1.6f);
                    l.off[k] = k == 0 ? new Vector2(0, -16) : k == 1 || k == 6 ? Vector2.zero : new Vector2(0, -13 + (k - 2) * 3.4f);
                }
                letters.Add(l);
                x += w;
            }
        }

        void Update()
        {
            t += Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float u = Time.unscaledTime;
            for (int i = 0; i < letters.Count; i++)
            {
                var l = letters[i];
                float k = Mathf.Clamp01((t - i * 0.045f) / 0.5f), s = k >= 1 ? 1 : 1 - Mathf.Pow(1 - k, 3) * Mathf.Cos(k * 9f);
                var p = l.p + new Vector2(0, Mathf.Sin(u * 1.9f + i * 0.6f) * 4.5f + (1 - k) * 60f);
                var q = Quaternion.Euler(0, 0, l.rot + Mathf.Sin(u * 1.3f + i * 0.9f) * 1.6f);
                for (int j = 0; j < l.rt.Length; j++)
                {
                    l.rt[j].anchoredPosition = p + l.off[j];
                    l.rt[j].localRotation = q;
                    l.rt[j].localScale = new Vector3(s, s, 1);
                }
            }
        }
    }
}
