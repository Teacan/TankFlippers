using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>A little price card clipped to a shelf's edge: cream card in a dark frame, leaning back so it faces whoever stands in
    /// front of it, with one big number. It is only there while there is something to say.</summary>
    public class PriceCard : MonoBehaviour
    {
        TextMeshPro text;
        string shown = "";
        static readonly Dictionary<long, Mesh> meshes = new Dictionary<long, Mesh>();
        static readonly Color Ink = Mats.Hex("16303e");

        /// <summary>`at` = middle of the card on the shelf's front; the card faces the parent's +z.</summary>
        public static PriceCard Make(Transform parent, Vector3 at, float w, float h, float lean = 14f)
        {
            var go = new GameObject("PriceCard");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(-lean, 0, 0);
            long key = Mathf.RoundToInt(w * 1000) * 10000L + Mathf.RoundToInt(h * 1000);
            if (!meshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                var mb = new MB();
                mb.RoundBox(new Vector3(0, 0, 0.004f), new Vector3(w, h, 0.008f), 0.004f, Mats.C32("1f4a5c"), 1);
                mb.RoundBox(new Vector3(0, 0, 0.0085f), new Vector3(w - 0.012f, h - 0.012f, 0.003f), 0.0014f, Mats.C32("fff8e6"), 1);
                mb.Box(new Vector3(0, h * 0.5f, 0.002f), new Vector3(0.03f, 0.018f, 0.014f), Mats.C32("c8ccd2")); // the clip
                meshes[key] = mesh = mb.ToMesh("pricecard");
            }
            Mats.MakeObj("Card", mesh, Mats.Vertex, go.transform, false);
            var c = go.AddComponent<PriceCard>();
            var t = c.text = Locations.Label(go.transform, "", new Vector3(0, -0.001f, 0.0112f), 0, h * 0.95f, Ink);
            t.rectTransform.sizeDelta = new Vector2(w - 0.022f, h);
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.2f;
            t.fontSizeMax = h * 9.6f;
            t.fontStyle = FontStyles.Bold;
            go.SetActive(false);
            return c;
        }

        public string Text => shown;

        public void Show(string s, Color? ink = null)
        {
            var c = ink ?? Ink;
            if (s != shown)
            {
                shown = s;
                text.text = s;
                gameObject.SetActive(s.Length > 0);
            }
            if (text.color != c) text.color = c;
        }

        /// <summary>What the card under a ware on one of your own sale shelves says ("" = nothing there).</summary>
        public static string For(PropRt p)
        {
            if (p == null) return "";
            int price = Workshop.ShelfPrice(p);
            return price > 0 ? "$" + price.ToString("N0")
                : p.broken ? "<color=#c8321e>BROKEN</color>"
                : "<color=#7a7f86>not for sale</color>";
        }
    }
}
