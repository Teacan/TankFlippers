using UnityEngine;

namespace TF
{
    /// <summary>A tall golden light with a name and the distance over it: where to drive (TownView), which house to clean
    /// (ZooView).</summary>
    public sealed class Beam
    {
        GameObject go;
        TMPro.TextMeshPro text;
        string key;
        readonly float size;

        /// <summary>`size` = 1: the wide ring for a van; smaller for people and carts.</summary>
        public Beam(float size = 1f) { this.size = size; }

        public void Hide()
        {
            if (go != null) go.SetActive(false);
        }

        public void Show(Transform root, Vector3 at, string label)
        {
            if (go == null) Build(root);
            go.SetActive(true);
            go.transform.position = at;
            var cam = PlayerController.Cam;
            if (cam == null) return;
            var d = at - cam.transform.position;
            d.y = 0;
            float dist = d.magnitude, s = Mathf.Clamp(dist / 28f, 0.5f, 9f);
            text.transform.position = at + Vector3.up * (5f + s * 2.6f);
            text.transform.localScale = Vector3.one * s / size;
            text.transform.rotation = Quaternion.LookRotation(text.transform.position - cam.transform.position);
            if (label != key || Time.frameCount % 10 == 0)
            {
                key = label;
                text.text = label + "\n<size=70%>" + Mathf.RoundToInt(dist) + " m</size>";
            }
            text.gameObject.SetActive(dist > 9f);
        }

        void Build(Transform root)
        {
            var mb = new MB();
            Color32 c = Mats.Glow(Mats.C32("ffd23f"));
            mb.Cylinder(Vector3.zero, 60f, 0.28f, 0.1f, 10, c, false);
            mb.Torus(new Vector3(0, 0.06f, 0), 3.0f, 0.12f, 32, 6, c);
            mb.Torus(new Vector3(0, 0.06f, 0), 2.2f, 0.06f, 28, 5, Mats.Glow(Mats.C32("ffffff")));
            go = Mats.MakeObj("Beacon", mb.ToMesh("beacon"), Mats.Vertex, root, false);
            go.transform.localScale = Vector3.one * size;
            var tg = new GameObject("BeaconText");
            tg.transform.SetParent(go.transform, false);
            text = tg.AddComponent<TMPro.TextMeshPro>();
            text.font = UIKit.Title;
            text.fontSize = 14;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.color = Mats.Hex("fff4c8");
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(30, 30, 40, 255);
            text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(60, 8);
        }
    }
}
