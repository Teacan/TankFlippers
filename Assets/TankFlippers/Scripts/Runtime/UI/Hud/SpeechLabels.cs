using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>What people say, on the screen: a dark label right above the head. It never leaves the picture and never covers a face:
    /// from close up
    /// it stands beside the head, and somebody who talks to you from behind shows up at the edge, with their name.</summary>
    [DefaultExecutionOrder(900)]
    public class SpeechLabels : MonoBehaviour
    {
        class Label
        {
            public Transform who;
            public float head, life, age, alpha, scale = 1f;
            public string name, text;
            public bool toMe, hidden, atEdge, placed;
            public int side;
            public float lookT;
            public Vector2 size, at;
            public RectTransform rt;
            public CanvasGroup fade;
            public TextMeshProUGUI t;
        }

        const float MaxW = 380f, Far = 17f, Near = 9f;
        static SpeechLabels I;
        readonly List<Label> labels = new List<Label>();
        RectTransform area;
        static readonly Vector3[] corner = new Vector3[4];

        public static void Build(RectTransform game)
        {
            var n = UIKit.Node(game, "Speech");
            n.Fill();
            I = n.gameObject.AddComponent<SpeechLabels>();
            I.area = n;
        }

        /// <summary>`head` = height of the top of the head; `toMe` = worth hearing even when you look somewhere else (customers, not
        /// passers-by).</summary>
        public static void Say(Transform who, float head, string name, string text, bool toMe)
        {
            if (I == null || who == null || string.IsNullOrEmpty(text)) return;
            Label l = null;
            foreach (var x in I.labels) if (x.who == who) l = x;
            if (l == null)
            {
                l = new Label { who = who };
                l.rt = Skin.Glass(I.area, 14, "Says", 0.9f);
                l.fade = l.rt.gameObject.AddComponent<CanvasGroup>();
                l.fade.blocksRaycasts = false;
                l.fade.alpha = 0;
                l.t = UIKit.Text(l.rt, "", 23, Color.white, UIKit.Bold, TextAlignmentOptions.Center, "Text");
                l.t.textWrappingMode = TextWrappingModes.Normal;
                l.t.rectTransform.Fill(16, 9, 16, 9);
                l.rt.anchorMin = l.rt.anchorMax = Vector2.zero;
                l.rt.pivot = new Vector2(0.5f, 0f);
                I.labels.Add(l);
            }
            l.head = head;
            l.name = name;
            l.text = text;
            l.toMe = toMe;
            l.age = 0;
            l.placed = false;
            // (as long as it takes to read)
            l.life = Mathf.Clamp(1.8f + text.Length * 0.06f, 3f, 7f);
            l.atEdge = false;
            I.Fit(l);
        }

        /// <summary>Is there a label above this body right now (its name tag makes room), or at all?</summary>
        public static bool Busy(Transform who)
        {
            if (I == null) return false;
            foreach (var l in I.labels) if (l.who == who && l.alpha > 0.05f && !l.atEdge) return true;
            return false;
        }

        void Fit(Label l)
        {
            l.t.text = l.atEdge && !string.IsNullOrEmpty(l.name)
                ? "<size=82%><color=#ffd75e>" + l.name + "</color></size>\n" + l.text : l.text;
            var p = l.t.GetPreferredValues(l.t.text, MaxW - 34, 0);
            // (as narrow as it can be without one more line: no single word left over at the end)
            float lo = p.x * 0.55f, hi = MaxW - 34;
            for (int i = 0; i < 6 && p.y > 40f; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (l.t.GetPreferredValues(l.t.text, mid, 0).y > p.y + 1f) lo = mid; else hi = mid;
            }
            if (p.y > 40f) p.x = hi + 1f;
            l.size = new Vector2(Mathf.Min(MaxW, Mathf.Ceil(p.x) + 34), Mathf.Ceil(p.y) + 20);
            l.rt.sizeDelta = l.size;
        }

        void LateUpdate()
        {
            var cam = PlayerController.Cam;
            float dt = Time.unscaledDeltaTime;
            var full = area.rect.size;
            for (int i = labels.Count - 1; i >= 0; i--)
            {
                var l = labels[i];
                l.life -= Time.deltaTime;
                l.age += dt;
                if (l.who == null || l.life <= 0 && l.alpha <= 0.01f)
                {
                    if (l.rt != null) Destroy(l.rt.gameObject);
                    labels.RemoveAt(i);
                    continue;
                }
                bool show = cam != null && l.who.gameObject.activeInHierarchy && Place(l, cam, full);
                l.alpha = Mathf.MoveTowards(l.alpha, show && l.life > 0 ? 1f : 0f, dt * (show ? 7f : 4f));
                l.fade.alpha = l.alpha;
            }
            Apart(full);
            foreach (var l in labels)
            {
                l.rt.anchoredPosition = l.at;
                float pop = l.age < 0.16f ? Mathf.Lerp(0.86f, 1f, l.age / 0.16f) : 1f;
                l.rt.localScale = Vector3.one * (l.scale * pop);
            }
        }

        /// <summary>Where a label goes this frame; false = nowhere.</summary>
        bool Place(Label l, Camera cam, Vector2 full)
        {
            var top = l.who.position + Vector3.up * (l.head + 0.05f);
            var c = cam.transform;
            float dist = Vector3.Distance(c.position, top);
            if (dist > Far) return false;
            if ((l.lookT -= Time.unscaledDeltaTime) <= 0)
            {
                l.lookT = 0.2f;
                l.hidden = Physics.Linecast(c.position, top - Vector3.up * 0.2f, 1 << Layers.Default, QueryTriggerInteraction.Ignore);
            }
            var v = cam.WorldToViewportPoint(top);
            var chin = cam.WorldToViewportPoint(top - Vector3.up * 0.42f);
            bool seen = v.z > 0.1f && v.x > 0.02f && v.x < 0.98f && chin.y < 0.97f && v.y > 0.05f;
            bool edge = !seen || l.hidden;
            if (edge && !(l.toMe && dist < Near)) return false;
            if (edge != l.atEdge)
            {
                l.atEdge = edge;
                l.placed = false;
                Fit(l);
            }
            l.scale = Mathf.Lerp(1f, 0.74f, Mathf.InverseLerp(3f, 13f, dist));
            var size = l.size * l.scale;
            Vector2 at;
            if (edge)
            {
                // behind you, behind a door, above or below: at the edge it comes from
                float right = Vector3.Dot(c.right, (top - c.position).normalized);
                int side = l.side != 0 && l.placed && Mathf.Abs(right) < 0.15f ? l.side : right >= 0 ? 1 : -1;
                l.side = side;
                at = new Vector2(side > 0 ? full.x - 28 - size.x * 0.5f : 28 + size.x * 0.5f, full.y * 0.5f);
            }
            else
            {
                at = new Vector2(v.x * full.x, v.y * full.y + 6);
                float roof = full.y - 84 - size.y;
                float headR = Mathf.Abs(cam.WorldToViewportPoint(top - Vector3.up * 0.2f + c.right * 0.24f).x - v.x) * full.x;
                if (at.y > roof)
                {
                    // no room above the head: beside it, on the side with more space
                    float faceY = cam.WorldToViewportPoint(top - Vector3.up * 0.3f).y * full.y;
                    int side = l.side != 0 && l.placed ? l.side : v.x < 0.5f ? 1 : -1;
                    float x = at.x + side * (headR + size.x * 0.5f + 10);
                    if (x + size.x * 0.5f > full.x - 24 || x - size.x * 0.5f < 24) side = -side;
                    l.side = side;
                    // (it slides over while the head goes out at the top, it doesn't jump)
                    float k = Mathf.Clamp01((at.y - roof) / Mathf.Max(30f, size.y));
                    at.x += side * (headR + size.x * 0.5f + 10) * k;
                    at.y = Mathf.Min(roof, Mathf.Lerp(roof, faceY - size.y * 0.5f, k));
                }
                else l.side = 0;
            }
            at.x = Mathf.Clamp(at.x, 24 + size.x * 0.5f, full.x - 24 - size.x * 0.5f);
            at.y = Mathf.Clamp(at.y, 190, full.y - 84 - size.y);
            // not on top of the money or the job card
            foreach (var r in HUD.Taken)
            {
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                r.GetWorldCorners(corner);
                Vector2 a = area.InverseTransformPoint(corner[0]), b = area.InverseTransformPoint(corner[2]);
                a -= area.rect.min;
                b -= area.rect.min;
                if (at.x + size.x * 0.5f > a.x - 8 && at.x - size.x * 0.5f < b.x + 8 && at.y + size.y > a.y - 8 && at.y < b.y)
                    at.y = Mathf.Max(190, a.y - 8 - size.y);
            }
            l.at = l.placed && l.alpha > 0.05f ? Vector2.Lerp(l.at, at, 1 - Mathf.Exp(-(edge ? 12f : 30f) * Time.unscaledDeltaTime)) : at;
            l.placed = true;
            return true;
        }

        /// <summary>Two people talking at once: the later one goes above (or below, where there is no room above).</summary>
        void Apart(Vector2 full)
        {
            for (int i = 1; i < labels.Count; i++)
                for (int k = 0; k < i; k++)
                {
                    Label a = labels[k], b = labels[i];
                    if (a.alpha < 0.05f || b.alpha < 0.05f) continue;
                    Vector2 sa = a.size * a.scale, sb = b.size * b.scale;
                    if (Mathf.Abs(a.at.x - b.at.x) > (sa.x + sb.x) * 0.5f + 6 || a.at.y > b.at.y + sb.y + 6
                        || b.at.y > a.at.y + sa.y + 6) continue;
                    float up = a.at.y + sa.y + 8;
                    b.at.y = up + sb.y < full.y - 60 ? up : a.at.y - sb.y - 8;
                }
        }

        // ------------------------------------------------------------------ for the tests
        /// <summary>Text, place on the screen (0..1) and whether it stands at the edge, of everything that can be read right now.</summary>
        public static List<(string text, Rect at, bool edge)> Visible()
        {
            var o = new List<(string, Rect, bool)>();
            if (I == null) return o;
            var full = I.area.rect.size;
            foreach (var l in I.labels)
            {
                if (l.alpha < 0.9f) continue;
                var s = l.size * l.scale;
                o.Add((l.text, new Rect((l.at.x - s.x * 0.5f) / full.x, l.at.y / full.y, s.x / full.x, s.y / full.y), l.atEdge));
            }
            return o;
        }
    }
}
