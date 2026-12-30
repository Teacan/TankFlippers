using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Terrarium families: the nest with eggs in it, and the incubator (its moving parts: IncubatorView).</summary>
    public static partial class PropArt
    {
        // the incubator, metres: where the parts go that IncubatorView adds
        /// <summary>The plan below is drawn for a small one; the real thing is this much bigger.</summary>
        public const float HatchK = 1.3f;
        public static readonly Vector3 HatchDeck = new Vector3(0, 0.125f, -0.012f) * HatchK, HatchKnob = new Vector3(0.118f, 0.066f, 0.152f) * HatchK,
            HatchScreen = new Vector3(-0.062f, 0.066f, 0.1535f) * HatchK;
        /// <summary>The dome: half its width, height and depth.</summary>
        public static readonly Vector3 HatchDome = new Vector3(0.166f, 0.168f, 0.118f) * HatchK;

        /// <summary>A cream-coloured kitchen appliance for people who can't wait: warm deck with a bed of moss, dial, display.</summary>
        static void BuildIncubator(MB mb)
        {
            Color32 body = C("2a9d8f"), trim = C("e9a23b"), dark = C("1c2238"), coral = C("e4572e"), steel = C("8d99a6");
            Vector3 dome = HatchDome / HatchK, deck = HatchDeck / HatchK;
            mb.Push(Vector3.zero, Quaternion.identity, Vector3.one * HatchK);
            foreach (float x in new[] { -0.145f, 0.145f })
                foreach (float z in new[] { -0.105f, 0.105f }) mb.Cylinder(new Vector3(x, 0, z), 0.018f, 0.016f, 0.02f, 12, dark);
            mb.RoundBox(new Vector3(0, 0.066f, 0), new Vector3(0.4f, 0.1f, 0.3f), 0.03f, body, 4);
            mb.RoundBox(new Vector3(0, 0.026f, 0), new Vector3(0.406f, 0.022f, 0.306f), 0.01f, trim, 3);
            // the front: a dark window for the numbers, a plate behind the dial with a cold and a warm side
            mb.RoundBox(new Vector3(-0.062f, 0.066f, 0.148f), new Vector3(0.158f, 0.062f, 0.012f), 0.006f, dark, 3);
            mb.RoundBox(new Vector3(-0.062f, 0.066f, 0.1508f), new Vector3(0.144f, 0.048f, 0.008f), 0.004f, C("10162c"), 2);
            for (int i = 0; i < 13; i++)
            {
                float k = i / 12f, a = Mathf.Lerp(222f, -42f, k) * Mathf.Deg2Rad;
                var c = Color32.Lerp(C("4aa8ff"), C("ff5a3a"), k);
                mb.Sphere(new Vector3(0.118f + Mathf.Cos(a) * 0.042f, 0.066f + Mathf.Sin(a) * 0.036f, 0.1505f), new Vector3(0.0034f, 0.0034f, 0.002f), 6, 8,
                    i % 3 == 0 ? Mats.Glow(c) : c);
            }
            // grips at the sides, slots at the back
            foreach (float x in new[] { -1f, 1f })
            {
                mb.RoundBox(new Vector3(x * 0.205f, 0.078f, 0), new Vector3(0.016f, 0.022f, 0.12f), 0.007f, trim, 3);
                for (int i = 0; i < 5; i++) mb.Box(new Vector3(x * (0.05f + i * 0.018f), 0.07f, -0.1505f), new Vector3(0.008f, 0.034f, 0.002f), dark);
            }
            // the deck: a ring for the dome, a warm plate, moss
            var ring = new List<Vector3>();
            var rad = new List<float>();
            for (int i = 0; i <= 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f;
                ring.Add(new Vector3(Mathf.Cos(a) * dome.x, 0.119f, Mathf.Sin(a) * dome.z + deck.z));
                rad.Add(0.0085f);
            }
            mb.Tube(ring, rad, 8, steel, false);
            mb.Push(new Vector3(0, 0.1135f, deck.z), Quaternion.identity, new Vector3(1f, 1f, dome.z / dome.x));
            mb.Cylinder(Vector3.zero, 0.005f, dome.x, dome.x, 36, C("8a5a2c"));
            mb.Pop();
            var rng = new System.Random(11);
            for (int i = 0; i < 90; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * 0.92f, s = 0.7f + (float)rng.NextDouble() * 0.6f;
                var c = Color32.Lerp(C("2f5a1c"), C("6f9a32"), (float)rng.NextDouble());
                mb.Sphere(new Vector3(Mathf.Cos(a) * r * dome.x * 0.94f, 0.118f, Mathf.Sin(a) * r * dome.z * 0.94f + deck.z),
                    new Vector3(0.019f, 0.007f, 0.019f) * s, 5, 7, c);
            }
            // an egg on the lid of the box says what it is for
            mb.Sphere(new Vector3(-0.166f, 0.066f, 0.1505f), new Vector3(0.009f, 0.012f, 0.003f), 8, 10, coral);
            mb.Pop();
        }

        /// <summary>A hollow of moss, straw and dry leaves (the eggs: NestView).</summary>
        static void BuildEggNest(MB mb, System.Random rng)
        {
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 0.028f + (float)rng.NextDouble() * 0.034f, s = 0.7f + (float)rng.NextDouble() * 0.6f;
                var c = i % 5 == 0 ? C("8a5f2a") : Color32.Lerp(C("2f5a1c"), C("6f9a32"), (float)rng.NextDouble());
                float y = 0.006f + Mathf.InverseLerp(0.03f, 0.055f, r) * 0.011f * s;
                mb.Sphere(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(0.012f, 0.007f, 0.012f) * s, 5, 7, c);
            }
            mb.Push(Vector3.zero, Quaternion.identity, new Vector3(1f, 0.35f, 1f));
            mb.Sphere(new Vector3(0, 0.006f, 0), 0.036f, C("3d4f1e"), 6, 14);
            mb.Pop();
            for (int i = 0; i < 26; i++)
            {
                float a = (float)rng.NextDouble() * 360f, l = 0.03f + (float)rng.NextDouble() * 0.03f, r = 0.04f + (float)rng.NextDouble() * 0.016f;
                mb.Push(Quaternion.Euler(0, a, 0) * new Vector3(0, 0.016f + (float)rng.NextDouble() * 0.006f, r), Quaternion.Euler((float)rng.NextDouble() * 24f - 12f, a + 90f
                    + (float)rng.NextDouble() * 40f - 20f, 0));
                mb.Box(Vector3.zero, new Vector3(0.0016f, 0.0013f, l), i % 2 == 0 ? C("c79a45") : C("a1742f"));
                mb.Pop();
            }
        }

        static readonly Mesh[] eggs = new Mesh[3];

        /// <summary>One egg, a leathery oval of about 3 cm: plain, with golden dots (somebody special) or in two colours that don't go together
        /// (a mixed couple's).</summary>
        public static Mesh Egg(FishSpecies s)
        {
            int k = s.bred ? 2 : s != Nests.Wild(s) ? 1 : 0;
            if (eggs[k] != null) return eggs[k];
            var mb = new MB();
            Color32 shell = k == 2 ? C("ee8fbe") : k == 1 ? C("ecd9a6") : C("d8b98c");
            var half = new Vector3(0.0125f, 0.0115f, 0.0165f);
            mb.Sphere(Vector3.zero, half, 12, 18, shell);
            var rng = new System.Random(3 + k);
            for (int i = 0; i < 26; i++)
            {
                float y = 1f - (i + 0.5f) / 26f * 2f, a = i * 2.39996f, r = Mathf.Sqrt(1f - y * y), d = 0.0011f + (float)rng.NextDouble() * 0.0013f;
                var n = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                var c = k == 0 ? C("7d5630") : k == 1 ? C("d97f0c") : i % 2 == 0 ? C("0f8f94") : C("c21f68");
                mb.Push(Vector3.Scale(n, half), Quaternion.LookRotation(n));
                mb.Sphere(Vector3.zero, new Vector3(d, d, 0.0004f), 4, 7, c);
                mb.Pop();
            }
            return eggs[k] = mb.ToMesh("land_egg" + k);
        }
    }
}
