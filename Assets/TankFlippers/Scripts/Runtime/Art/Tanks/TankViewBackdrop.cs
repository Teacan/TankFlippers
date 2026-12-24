using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The wall behind the tank: put up, swapped, how far it sticks out.</summary>
    public partial class TankView
    {
        /// <summary>The poster behind the glass and the sculpted wall in front of it (BackArt). Deterministic from the tank's seed,
        /// so every peer builds the same stones and leaves.</summary>
        void BuildBackdrop()
        {
            if (backRoot != null) { backRoot.SetActive(false); Destroy(backRoot); }
            backRoot = null;
            rockWall = null;
            backArt = null;
            backDirt = null;
            backInset = 0;
            if (spec.background == 0 || spec.Pond) return;
            var s = spec.size;
            var line = new List<Vector2>();
            if (shaped) line.AddRange(TankShape.Pane(spec.shape, s, 1));
            else { line.Add(new Vector2(-s.x * 0.5f, -s.z * 0.5f)); line.Add(new Vector2(s.x * 0.5f, -s.z * 0.5f)); }
            if (line[0].x > line[line.Count - 1].x) line.Reverse(); // left to right, seen from the front
            var b = BackArt.Build(transform, spec.background, line, glassBottom, s.y, s.z, spec.seed * 31 + 7,
                shaped ? Mathf.Max(0f, -s.z * 0.5f - TankShape.BackZ(outline, 0f))
                    : 0f);
            if (b == null) return;
            backRoot = b.root;
            screen = spec.background == BackArt.LightScreen ? b.root.GetComponentInChildren<Renderer>() : null;
            screenLit = -1f;
            rockWall = b.wall;
            backArt = b.w;
            backInset = b.inset;
            if (b.wall == null) return;
            var bb = b.wall.GetComponent<MeshFilter>().sharedMesh.bounds;
            backDirt = b.wall.AddComponent<DirtSurface>();
            backDirt.label = "Back wall";
            backDirt.finish = 0.1f;
            var mn = new Vector3(bb.min.x - 0.01f, glassBottom - 0.01f, bb.min.z - 0.01f);
            var sz = new Vector3(bb.size.x + 0.02f, bb.max.y - mn.y + 0.01f, bb.size.z + 0.02f);
            backDirt.Setup(b.skins[0], mn, sz, Mathf.Clamp(Mathf.RoundToInt(sz.x * 70), 20, 160),
                Mathf.Clamp(Mathf.RoundToInt(sz.y * 70), 12, 110), 1);
            if (b.skins.Length > 1) backDirt.Also(b.skins[1]);
            // none above its edge, none under the gravel
            var tops = new float[backDirt.nx];
            for (int i = 0; i < tops.Length; i++) tops[i] = glassBottom + backArt.TopAtX(mn.x + sz.x * (i + 0.5f) / tops.Length);
            float bed = baseY + (baseY - glassBottom) * 0.35f;
            float rim = glassBottom + spec.size.y * 0.97f; // (nor on a cliff that stands out of the water)
            backDirt.MaskOut(
                c => c.y < bed || c.y > rim || c.y > tops[Mathf.Clamp((int)((c.x - mn.x) / sz.x * tops.Length), 0, tops.Length - 1)]);
        }

        /// <summary>Another backdrop in the finished tank (bought and put in): the gear at the back moves in front of it.</summary>
        public void SetBackdrop(int type, bool show = false)
        {
            spec.background = type;
            BuildBackdrop();
            PlaceBackGear();
            if (!show || !Application.isPlaying) return;
            if (backRoot != null) StartCoroutine(SlideIn(backRoot.transform));
            float top = glassBottom + spec.size.y * 0.9f, z = -spec.size.z * 0.5f + backInset;
            for (int i = 0; i < 9; i++)
            {
                var p = transform.TransformPoint(new Vector3((i / 8f - 0.5f) * spec.size.x * 0.9f,
                    Mathf.Min(top, level > 0.2f ? WaterTopLocal - 0.04f : top) * (0.35f + 0.65f * ((i * 5) % 9) / 8f), z + 0.02f));
                if (level > 0.2f) Fx.Bubbles(p, 5);
                else Fx.Dust(p, transform.forward, new Color(0.8f, 0.75f, 0.62f), 2);
            }
        }

        /// <summary>The new backdrop comes down from above and settles with a little bounce.</summary>
        System.Collections.IEnumerator SlideIn(Transform b)
        {
            float t = 0, h = spec.size.y * 1.02f;
            while (t < 1f && b != null)
            {
                t += Time.deltaTime / 0.55f;
                float k = Mathf.Clamp01(t);
                float y = k < 0.62f ? 1f - (k / 0.62f) * (k / 0.62f) : 0.05f * Mathf.Sin((k - 0.62f) / 0.38f * Mathf.PI);
                b.localPosition = new Vector3(0, y * h, 0);
                yield return null;
            }
            if (b != null) b.localPosition = Vector3.zero;
        }

                /// <summary>Heater, skimmer and the air stone stand at the back: in front of whatever wall is there.</summary>
        void PlaceBackGear()
        {
            if (spec.Pond || Land) return;
            var s = spec.size;
            float top = glassBottom + s.y;
            void Put(EquipType t, float z, float half)
            {
                var sl = slots[(int)t];
                var p = sl.localPosition;
                float w = BackZ(p.x, half, p.y, Mathf.Min(top, p.y + 0.4f));
                sl.localPosition = new Vector3(p.x, p.y, Mathf.Max(z, w + z + s.z * 0.5f - 0.015f));
            }
            Put(EquipType.Heater, -s.z * 0.5f + 0.035f, 0.03f);
            Put(EquipType.Skimmer, -s.z * 0.5f + 0.07f, 0.07f);
            if (bubbles != null)
            {
                var p = bubbles.transform.localPosition;
                bubbles.transform.localPosition =
                    new Vector3(p.x, p.y, Mathf.Max(-s.z * 0.5f + 0.06f, BackZ(p.x, 0.03f, p.y, p.y + 0.1f) + 0.03f));
            }
        }

        /// <summary>How far to the front the backdrop wall reaches round x, between the heights y0 and y1 (tank space).</summary>
        public float BackZ(float x, float half, float y0, float y1) => backArt == null ? -spec.size.z * 0.5f
            : backArt.FrontZ(x, half, y0 - glassBottom, y1 - glassBottom);
    }
}
