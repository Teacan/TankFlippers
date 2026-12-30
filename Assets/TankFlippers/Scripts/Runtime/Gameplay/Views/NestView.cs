using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>What the nest and the incubator have in common: they show what the numbers of their prop say.</summary>
    public abstract class ContentView : MonoBehaviour
    {
        protected PropView pv;
        int propId = -1;
        protected static readonly Vector3[] Heap =
        {
            new Vector3(-0.013f, 0, 0.007f), new Vector3(0.015f, 0, 0.004f), new Vector3(0.001f, 0, -0.019f), new Vector3(0.001f, 0.015f, -0.003f)
        };

        protected PropRt Prop()
        {
            if (propId < 0)
            {
                var tag = GetComponent<PropTag>();
                if (tag != null) propId = tag.id;
            }
            return World.I != null && propId >= 0 && World.I.props.TryGetValue(propId, out var p) ? p : null;
        }

        protected Transform Piece(string name, Mesh m, Material mat, Vector3 at)
        {
            var go = Mats.MakeObj(name, m, mat, pv.rend.transform, false);
            go.layer = pv.rend.gameObject.layer;
            go.transform.localPosition = at;
            return go.transform;
        }

        protected static void Clear(List<Transform> l)
        {
            foreach (var x in l) if (x != null) Destroy(x.gameObject);
            l.Clear();
        }
    }

    /// <summary>A nest with the eggs that are in it.</summary>
    public class NestView : ContentView
    {
        readonly List<Transform> eggs = new List<Transform>();
        int shown = -99, shownN;
        float t;

        public static void Attach(PropView pv)
        {
            if (pv.GetComponent<NestView>() == null) pv.gameObject.AddComponent<NestView>().pv = pv;
        }

        void LateUpdate()
        {
            var p = Prop();
            if (p == null) return;
            if (p.content != shown || p.count != shownN)
            {
                shown = p.content;
                shownN = p.count;
                Clear(eggs);
                for (int i = 0; i < Mathf.Clamp(p.count, 0, Nests.Most); i++)
                    eggs.Add(Piece("Egg", PropArt.Egg(Nests.Kid(p.content, i)), Mats.Vertex, Heap[i] + Vector3.up * 0.021f));
            }
            t += Time.deltaTime;
            for (int i = 0; i < eggs.Count; i++)
            {
                float kick = Mathf.Max(0f, Mathf.Sin(t * 1.1f + i * 2.1f) - 0.95f) * 160f;
                eggs[i].localRotation = Quaternion.Euler(0, i * 67f, Mathf.Sin(t * 26f) * kick);
            }
        }
    }

    /// <summary>The incubator: glass dome, dial, numbers, and how the eggs feel about the temperature. Just right: they wobble with joy. Too
    /// cold: they shiver and go blue. Too hot: they sweat. Later there are small faces under the dome.</summary>
    public class IncubatorView : ContentView
    {
        /// <summary>Eggs under the dome are drawn this much bigger than in the nest (everybody wants to watch them).</summary>
        const float EggK = 2.3f;
        static Mesh dome, knob, lamp, bead;
        Transform dial, glow;
        TextMeshPro screen;
        MeshRenderer glowR;
        readonly List<Transform> eggs = new List<Transform>();
        readonly List<FishView> young = new List<FishView>();
        MaterialPropertyBlock mpb;
        int shown = -99, shownN = -1;
        bool wasHatched, first = true;
        float t, turn, fx;
        string text;

        /// <summary>Where the eggs are, for the camera and the sparks.</summary>
        public Vector3 Middle => pv.rend.transform.TransformPoint(PropArt.HatchDeck + Vector3.up * 0.04f);
        public Vector3 Knob => pv.rend.transform.TransformPoint(PropArt.HatchKnob);

        public static void Attach(PropView pv)
        {
            if (pv.GetComponent<IncubatorView>() != null) return;
            var v = pv.gameObject.AddComponent<IncubatorView>();
            v.pv = pv;
            if (dome == null) Meshes();
            v.Piece("Dome", dome, Mats.Clear, PropArt.HatchDeck);
            v.dial = v.Piece("Knob", knob, Mats.Vertex, PropArt.HatchKnob);
            v.glow = v.Piece("Lamp", lamp, Mats.Vertex, PropArt.HatchDeck + new Vector3(0, 0.146f * PropArt.HatchK, 0));
            v.dial.localScale = v.glow.localScale = Vector3.one * PropArt.HatchK;
            v.glowR = v.glow.GetComponent<MeshRenderer>();
            v.screen = Locations.Label(pv.rend.transform, "", PropArt.HatchScreen + new Vector3(0, 0, 0.003f), 0, 0.034f * PropArt.HatchK, Color.white);
            v.screen.gameObject.layer = pv.rend.gameObject.layer;
        }

        static void Meshes()
        {
            var mb = new MB { keepFlush = true };
            var h = PropArt.HatchDome;
            var glass = new Color32(190, 232, 242, 58);
            var prof = new List<Vector2>();
            for (int i = 0; i <= 14; i++)
            {
                float a = i / 14f * Mathf.PI * 0.5f;
                prof.Add(new Vector2(Mathf.Cos(a) * h.x, Mathf.Sin(a) * h.y));
            }
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 1f, h.z / h.x));
            mb.Lathe(prof, 36, glass);
            mb.Pop();
            // two streaks of light on it, or nobody sees that it is there
            Shine(mb, h, 118f, 10f, 0.2f, 0.72f);
            Shine(mb, h, 101f, 3.5f, 0.3f, 0.6f);
            dome = mb.ToMesh("hatch_dome");
            mb = new MB();
            mb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
            mb.Cylinder(Vector3.zero, 0.02f, 0.029f, 0.025f, 24, Mats.C32("ff7a5c"));
            mb.Cylinder(new Vector3(0, 0.02f, 0), 0.003f, 0.025f, 0.021f, 24, Mats.C32("ff9a80"));
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                mb.Capsule(new Vector3(Mathf.Cos(a) * 0.028f, 0.01f, Mathf.Sin(a) * 0.028f), 0.016f, 0.0024f, Mats.C32("e85f42"), 6);
            }
            mb.Pop();
            mb.RoundBox(new Vector3(0, 0.014f, 0.0225f), new Vector3(0.0045f, 0.017f, 0.003f), 0.0014f, Mats.C32("fff6ea"), 2);
            knob = mb.ToMesh("hatch_knob");
            mb = new MB();
            mb.Cylinder(new Vector3(0, 0.004f, 0), 0.014f, 0.03f, 0.018f, 20, Mats.C32("4fc4ae"));
            mb.Sphere(new Vector3(0, 0.004f, 0), new Vector3(0.024f, 0.011f, 0.024f), 8, 18, Mats.Glow(Mats.C32("b06a24")));
            mb.Cylinder(new Vector3(0, 0.017f, 0), 0.012f, 0.011f, 0.014f, 14, Mats.C32("ff7a5c"));
            lamp = mb.ToMesh("hatch_lamp");
            mb = new MB();
            mb.Sphere(Vector3.zero, new Vector3(0.0019f, 0.0028f, 0.0019f), 6, 8, Mats.C32("9fdcff"));
            bead = mb.ToMesh("sweat");
        }

        /// <summary>A bright streak on the dome: at this angle round it, this wide (degrees), from here to there up the curve.</summary>
        static void Shine(MB mb, Vector3 h, float at, float wide, float from, float to)
        {
            Vector3 P(float a, float u)
            {
                float r = a * Mathf.Deg2Rad, k = u * Mathf.PI * 0.5f;
                return new Vector3(Mathf.Cos(r) * Mathf.Cos(k) * h.x, Mathf.Sin(k) * h.y, Mathf.Sin(r) * Mathf.Cos(k) * h.z) * 1.006f;
            }
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float u0 = Mathf.Lerp(from, to, i / (float)n), u1 = Mathf.Lerp(from, to, (i + 1f) / n);
                mb.QuadFace(P(at - wide, u0), P(at + wide, u0), P(at + wide, u1), P(at - wide, u1), new Color32(255, 255, 255, 120), true);
            }
        }

        void Fill(Hatchery h)
        {
            Clear(eggs);
            foreach (var y in young) if (y != null) Destroy(y.gameObject);
            young.Clear();
            for (int i = 0; i < Mathf.Min(h.n, Nests.Most); i++)
            {
                var s = Nests.Kid(h.kids, i);
                if (!h.hatched)
                {
                    var e = Piece("Egg", PropArt.Egg(s), Mats.Vertex, PropArt.HatchDeck + Heap[i] * EggK * 1.15f + Vector3.up * (0.0085f * EggK));
                    e.localScale = Vector3.one * EggK;
                    if (h.Mood > 0 && h.Off > 0)
                        for (int k = 0; k < 3; k++)
                        {
                            var d = Piece("Sweat", bead, Mats.Vertex, Vector3.zero);
                            d.SetParent(e, false);
                            d.localPosition = Quaternion.Euler(0, k * 95f - 60f, 0) * new Vector3(0, 0.007f, 0.0135f);
                        }
                    eggs.Add(e);
                    continue;
                }
                // side by side, noses to the front glass
                bool snake = s.critter.kind == CritKind.Snake;
                var v = FishView.Create(s, pv.rend.transform);
                v.held = true;
                v.transform.localPosition = PropArt.HatchDeck + new Vector3((i - (h.n - 1) * 0.5f) * Mathf.Min(0.11f, 0.3f / h.n), 0.004f, i % 2 == 0 ? 0.02f : -0.035f);
                v.transform.localRotation = Quaternion.Euler(0, snake ? i * 80f : (i - (h.n - 1) * 0.5f) * 16f, 0);
                v.transform.localScale = Vector3.one * Mathf.Min(1f, (snake ? 0.3f : 0.15f) / s.length);
                foreach (var r in v.GetComponentsInChildren<Renderer>()) r.gameObject.layer = pv.rend.gameObject.layer;
                young.Add(v);
            }
        }

        void LateUpdate()
        {
            var p = Prop();
            if (p == null) return;
            var h = Hatchery.Of(p);
            int key = h.n | (h.hatched ? 8 : 0) | (h.n > 0 && !h.hatched ? h.Mood + (h.Off > 0 ? 4 : 0) : 0) << 4;
            if (p.content != shown || key != shownN)
            {
                shown = p.content;
                shownN = key;
                Fill(h);
                if (h.hatched && !wasHatched && !first)
                {
                    Fx.Sparkle(Middle, 14);
                    Love.Heart(Middle + Vector3.up * 0.22f);
                    Sfx.At(SfxId.Ding, Middle, 0.6f);
                }
                wasHatched = h.hatched;
            }
            float dt = Time.deltaTime;
            t += dt;
            float want = Mathf.Lerp(132f, -132f, Mathf.InverseLerp(Hatchery.Min, Hatchery.Max, h.dial));
            turn = first ? want : Mathf.Lerp(turn, want, 1f - Mathf.Exp(-16f * dt));
            first = false;
            dial.localRotation = Quaternion.Euler(0, 0, turn);
            bool on = h.n > 0 && !h.hatched;
            // 0 = joy, 1 = hm, 2 = help
            int mood = h.Mood;
            string now = h.hatched ? "HELLO!" : h.dial.ToString("0.0") + "°";
            var col = h.hatched ? new Color(1f, 0.62f, 0.8f) : !on ? new Color(0.5f, 0.62f, 0.7f)
                : mood == 0 ? new Color(0.45f, 1f, 0.5f) : h.Off < 0 ? new Color(0.45f, 0.75f, 1f) : new Color(1f, 0.5f, 0.35f);
            if (now != text) screen.text = text = now;
            if (screen.color != col) screen.color = col;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", on ? Color.white * (0.85f + 0.15f * Mathf.Sin(t * 2f)) : new Color(0.42f, 0.42f, 0.46f));
            glowR.SetPropertyBlock(mpb);
            Feel(h, on, mood);
        }

        /// <summary>The eggs say what they think of it.</summary>
        void Feel(Hatchery h, bool on, int mood)
        {
            if (!on) return;
            bool cold = h.Off < 0;
            var tint = mood == 0 ? Color.white : cold ? Color.Lerp(Color.white, new Color(0.55f, 0.75f, 1f), mood * 0.5f)
                : Color.Lerp(Color.white, new Color(1f, 0.66f, 0.55f), mood * 0.5f);
            for (int i = 0; i < eggs.Count; i++)
            {
                var e = eggs[i];
                if (e == null) continue;
                var rest = Quaternion.Euler(0, i * 67f, 0);
                if (mood == 0)
                {
                    float swing = Mathf.Sin(t * 5.2f + i * 1.3f);
                    e.localRotation = rest * Quaternion.Euler(0, 0, swing * 9f);
                    e.localScale = new Vector3(1f - Mathf.Abs(swing) * 0.02f, 1f + Mathf.Abs(swing) * 0.04f, 1f) * EggK;
                }
                else if (cold) e.localRotation = rest * Quaternion.Euler(0, 0, Mathf.Sin(t * 47f + i) * 2.4f * mood);
                else e.localRotation = rest * Quaternion.Euler(Mathf.Sin(t * 1.4f + i) * 3f, 0, 0);
                mpb.SetColor("_BaseColor", tint);
                e.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            }
            if (mood == 0 && (fx -= Time.deltaTime) <= 0)
            {
                fx = 2.5f + Random.value * 2f;
                Fx.Sparkle(Middle, 2);
            }
        }
    }
}
