using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The street crew, characters 8 to 11: big iconic heads on lanky bodies, sea creatures in streetwear, baggy
    /// trousers over huge shoes, bored eyes. Same rules as Heroes.cs: metres, +z forward, y = 0 the floor (heads: the neck).</summary>
    public static partial class HeroArt
    {
        // ------------------------------------------------------------------ streetwear kit
        /// <summary>Wide trousers that pile up in folds on top of the shoes.</summary>
        static void Baggy(Ctx c, float x, float hip, float r0, float r1, Color32 cloth, Action<MB, bool> shoe, float splay = 9f)
            => Legs(c, x, hip, r0, r1, cloth, 0, cloth, 0, (mb, right) =>
            {
                mb.Torus(V(0, 0.185f, 0.002f), r1 - 0.016f, 0.026f, 26, 9, cloth);
                mb.Torus(V(0, 0.135f, 0.012f), r1 - 0.008f, 0.03f, 26, 9, Sh(cloth, 0.93f));
                shoe(mb, right);
            }, splay);

        /// <summary>A big puffy sneaker on a thick two-part sole.</summary>
        static void Sneaker(MB mb, float w, float len, float h, Color32 upper, Color32 sole, Color32 accent, Color32? toe = null)
        {
            float zc = len * 0.5f - 0.095f;
            Soft(mb, V(0, 0.022f, zc), V(w + 0.016f, 0.024f, len * 0.5f + 0.016f), sole, 3.4f, 8, 26);
            Soft(mb, V(0, 0.055f, zc - 0.004f), V(w + 0.009f, 0.018f, len * 0.5f + 0.008f), accent, 3.2f, 8, 26);
            Upper(mb, V(0, 0.066f, zc), w, len * 0.5f, h, upper, toe ?? sole, 48f);
            Soft(mb, V(0, 0.066f + h * 0.97f, zc - len * 0.06f), E(24, 0, 0), V(w * 0.5f, 0.02f, len * 0.17f), accent, 3f, 8, 14); // tongue
            for (int i = 0; i < 2; i++)
            {
                float z = zc + len * (0.0f + i * 0.1f), y = 0.07f + h * (0.99f - i * 0.1f);
                Noodle(mb, new[] { V(-w * 0.6f, y - 0.012f, z), V(0, y + 0.018f, z), V(w * 0.6f, y - 0.012f, z) },
                    new[] { 0.0095f, 0.0095f, 0.0095f }, sole, 7);
            }
        }

        /// <summary>A hanging strand (jellyfish hair): springy links along a curve, the last one in the tip colour.</summary>
        static void Strand(Ctx c, string name, Transform parent, Vector3 a, Vector3 b, Vector3 d, Vector3 e, float r0, float r1,
            Color32 col, Color32 tip, float phase, int links = 3)
        {
            Transform par = parent;
            Vector3 at = a;
            for (int k = 0; k < links; k++)
            {
                float t0 = k / (float)links, t1 = (k + 1f) / links;
                var o = Bez(a, b, d, e, t0);
                var end = Bez(a, b, d, e, t1);
                var mb = new MB();
                var p = new Vector3[7];
                var r = new float[7];
                for (int i = 0; i < 7; i++)
                {
                    float t = Mathf.Lerp(t0, t1, i / 6f);
                    p[i] = Bez(a, b, d, e, t) - o;
                    r[i] = Mathf.Lerp(r0, r1, t) * (1f + 0.1f * Mathf.Sin(t * 21f));
                }
                Noodle(mb, p, r, k == links - 1 ? tip : col, 11);
                var t2 = Node(c, name + k, par, k == 0 ? a : o - at);
                Mesh(c, name + k + "Mesh", mb, t2);
                c.jig.Add(t2, end - o, 62f - k * 12f, 5f - k * 0.8f, 34f, 3f + k * 3.5f, 1.5f, phase - k * 0.9f);
                par = t2;
                at = o;
            }
        }

        static void Cone(MB mb, Vector3 at, Vector3 dir, float len, float r, Color32 c, int seg = 9)
        {
            mb.Push(at, Quaternion.FromToRotation(Vector3.up, dir));
            mb.Cone(Vector3.zero, len, r, seg, c);
            mb.Pop();
        }

        /// <summary>Parts that belong to the head but swing on their own count for the portrait's framing.</summary>
        static void InPortrait(Transform t)
        {
            foreach (var m in t.GetComponentsInChildren<MeshRenderer>()) m.gameObject.name = "HeadMesh";
        }

        // ================================================================== 8 Spike: a street urchin
        static void Spike(Ctx c)
        {
            Color32 dark = c.l.hair, tip = H("d77cf2"), skin = c.l.skin, tee = c.l.shirt, pants = c.l.pants, white = H("f8f4ea"),
                ink = H("3a3356"), silver = H("cfd6e2");
            var r = c.rig;
            r.height = 1.6f;
            r.hip = 0.46f;
            r.waddle = 4f;
            r.lean = -4f;
            r.cadence = 1.05f;
            r.armOut = 13f;
            r.armUp = 36f;
            r.kick = 0.8f;
            r.bounce = 1.2f;
            // a tee three sizes too big
            var p = new Prof(2.3f, 0.35f, 0.12f, 0.1f, 0.11f, 0.42f, 0.18f, 0.14f, 0.15f, 0.5f, 0.206f, 0.16f, 0.165f, 0.62f, 0.208f,
                0.162f, 0.158f, 0.76f, 0.2f, 0.15f, 0.146f, 0.87f, 0.172f, 0.124f, 0.124f, 0.93f, 0.11f, 0.09f, 0.09f, 0.955f, 0.078f,
                0.072f, 0.072f);
            Body(c.torso, p, tee, new[] { new Band(0.35f, 0.462f, pants), new Band(0.462f, 0.5f, Sh(tee, 0.84f), 0.022f) }, 24, 32);
            c.torso.Torus(V(0, 0.94f, 0), 0.083f, 0.017f, 24, 8, Sh(tee, 0.84f));
            c.torso.Cylinder(V(0, 0.92f, 0), 0.09f, 0.062f, 0.06f, 16, dark);
            // print: what is left of a fish
            float fy = 0.715f;
            Decal(c.torso, p.Front, Rect(0.005f, fy, 0.16f, 0.014f), 12, 1, 0.005f, ink);
            Decal(c.torso, p.Front, Disc(-0.092f, fy, 0.033f, 0.036f), 18, 2, 0.006f, ink);
            Decal(c.torso, p.Front, Disc(-0.1f, fy + 0.008f, 0.0085f, 0.0085f), 10, 1, 0.009f, tee, 0);
            for (int i = 0; i < 4; i++)
                Decal(c.torso, p.Front, Rect(-0.035f + i * 0.029f, fy, 0.0125f, 0.074f - i * 0.013f), 1, 6, 0.005f, ink);
            Decal(c.torso, p.Front, (u, v) => new Vector2(0.076f + u * 0.036f, fy + (v - 0.5f) * Mathf.Lerp(0.012f, 0.066f, u)), 4, 4,
                0.005f, ink);
            // skateboard strapped to the back
            {
                Color32 deck = H("ff7a4a"), strap = H("4b4470");
                float bz = -p.Back(0, 0.68f) - 0.05f;
                for (int s = -1; s <= 1; s += 2) Strap(c.torso, p, s * 0.134f, 0.6f, 0.6f, 0.0165f, strap);
                c.torso.Push(V(0, 0.7f, bz), E(0, 0, -26));
                BodyArt.Blob(c.torso, Vector3.zero, d =>
                {
                    var s = Squ(d, 3.2f);
                    float k = Mathf.Clamp01(Mathf.Abs(s.y) - 0.68f);
                    return V(s.x * 0.094f, s.y * 0.345f, s.z * 0.015f - k * 0.13f);
                }, 22, 28, (d, q) => deck);
                for (int i = 0; i < 3; i++)
                    Soft(c.torso, V(0, -0.05f + i * 0.05f, -0.0135f), E(0, 0, 38), V(0.05f, 0.011f, 0.005f), H("fff0d0"), 3.4f, 6, 14);
                foreach (var y in new[] { -0.2f, 0.2f })
                {
                    Soft(c.torso, V(0, y, -0.032f), V(0.022f, 0.026f, 0.022f), silver, 3f, 7, 12);
                    c.torso.Push(V(0, y, -0.052f), E(0, 0, 90));
                    c.torso.Cylinder(V(0, -0.082f, 0), 0.164f, 0.0105f, 0.0105f, 10, silver);
                    foreach (var w in new[] { -0.092f, 0.056f })
                    {
                        c.torso.Cylinder(V(0, w, 0), 0.036f, 0.032f, 0.032f, 18, H("7ae0d0"));
                        c.torso.Cylinder(V(0, w - 0.002f, 0), 0.04f, 0.013f, 0.013f, 12, white);
                    }
                    c.torso.Pop();
                }
                c.torso.Pop();
            }
            {
                // wallet chain
                var mb = new MB();
                Vector3 a = Vector3.zero, e = V(0.095f, 0.0f, -0.09f);
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f;
                    mb.Sphere(Bez(a, V(0.02f, -0.12f, 0.02f), V(0.085f, -0.13f, -0.02f), e, t), 0.0105f, silver, 6, 9);
                }
                Dangle(c, "Chain", c.body, V(0.115f, 0.45f, 0.125f), mb, V(0.045f, -0.1f, -0.02f), 60f, 3.5f, 45f);
            }

            Head(c, 0.955f);
            var h = new HeadP { c = V(0, 0.215f, 0), w = 0.205f, up = 0.2f, down = 0.195f, d = 0.196f, n = 2.05f, bot = -0.06f,
                cheek = 0.006f, chin = 0.01f };
            var m = Skull(c.skull, h, dark);
            const float FX = 0.162f, FY = 0.138f, CY = 0.192f;
            Decal(c.skull, m.Z, Disc(0, CY, FX, FY), 36, 8, 0.006f, skin, 0.016f);
            Func<float, float, float> F = (x, y) => m.Z(x, y) + 0.006f;
            // plaster, tiny nose
            Decal(c.skull, F, (u, v) =>
            {
                float a = (u - 0.5f) * 0.062f, b = (v - 0.5f) * 0.024f;
                return new Vector2(-0.102f + a * 0.86f - b * 0.5f, 0.118f + a * 0.5f + b * 0.86f);
            }, 6, 2, 0.005f, H("ffb884"), 0.008f);
            Soft(c.skull, V(0, 0.158f, F(0, 0.158f) + 0.004f), V(0.016f, 0.012f, 0.014f), Mix(skin, dark, 0.3f), 2f, 7, 12);
            var f = new Face { skin = skin, brow = dark, lip = Mix(skin, dark, 0.55f), lid = Mix(skin, dark, 0.42f), iris = c.l.eye,
                ex = 0.071f, ey = 0.212f, rx = 0.057f, ry = 0.06f, lidL = 2f, lidR = -7f, rollL = -3f, rollR = 3f, irisA = 38f,
                pupilA = 21f, my = 0.108f, mw = 0.046f, mouth = 7, browR = 0.0135f, browGap = -0.008f, browIn = -0.16f, browOut = 0.06f,
                F = F };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            // the spikes: one group that bristles when he is startled
            {
                var sp = new MB();
                var o = h.c;
                const int n = 92;
                float best = -2f;
                Vector3 dp = Vector3.zero, dd = Vector3.up, tp = Vector3.zero, td = Vector3.up;
                float bestT = -2f;
                for (int i = 0; i < n; i++)
                {
                    float y = 1f - (i + 0.5f) * 2f / n, q = Mathf.Sqrt(1 - y * y), a = i * 2.39996f;
                    var d = V(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
                    var b = h.At(d, 0.9f);
                    var on = h.At(d);
                    float fx = on.x / (FX + 0.012f), fz = (on.y - CY) / (FY + 0.012f);
                    if (d.y < -0.66f || (d.z > 0 && fx * fx + fz * fz < 1f)) continue;
                    float L = (0.165f + 0.055f * Mathf.Repeat(i * 0.618f, 1f)) * (d.z > 0.35f ? 0.8f : 1f) * (d.y < -0.2f ? 0.82f : 1f);
                    var dir = (d + V(0, 0.16f, -0.12f)).normalized;
                    Vector3 P(float t) => b - o + dir * L * t;
                    float R(float t) => Mathf.Lerp(0.036f, 0.007f, t);
                    Noodle(sp, new[] { P(0), P(0.35f), P(0.66f) }, new[] { R(0), R(0.35f), R(0.66f) }, dark, 9, false, false);
                    Noodle(sp, new[] { P(0.6f), P(0.8f), P(1f) }, new[] { R(0.6f) + 0.0035f, R(0.8f) + 0.0015f, R(1f) }, tip, 9, true,
                        true);
                    float k = Vector3.Dot(d, V(0.6f, 0.78f, 0.3f).normalized);
                    if (k > best)
                    {
                        best = k;
                        dp = P(0.62f);
                        dd = dir;
                    }
                    k = Vector3.Dot(d, V(-0.75f, 0.6f, 0.1f).normalized);
                    if (k > bestT)
                    {
                        bestT = k;
                        tp = P(0.7f);
                        td = dir;
                    }
                }
                // things that got stuck: a doughnut and a parking ticket
                sp.Push(dp, Quaternion.FromToRotation(Vector3.up, dd));
                sp.Torus(V(0, -0.004f, 0), 0.044f, 0.027f, 26, 10, H("e8a860"));
                sp.Torus(V(0, 0.008f, 0), 0.044f, 0.0245f, 26, 10, H("ff8ec4"));
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.698f, q = 0.044f + ((i & 1) * 2 - 1) * 0.009f;
                    Soft(sp, V(Mathf.Cos(a) * q, 0.0315f, Mathf.Sin(a) * q), E(0, i * 77f, 0), V(0.0085f, 0.0035f, 0.0035f),
                        H(new[] { "ffffff", "ffe04a", "6ae0ff" }[i % 3]), 2f, 5, 8);
                }
                sp.Pop();
                sp.Push(tp, Quaternion.FromToRotation(Vector3.up, td) * E(12, 40, 0));
                Soft(sp, Vector3.zero, V(0.052f, 0.0045f, 0.036f), H("fffdf4"), 5f, 7, 20);
                for (int i = 0; i < 3; i++)
                    Soft(sp, V(-0.004f, 0.0045f, -0.018f + i * 0.015f), V(0.034f - i * 0.006f, 0.002f, 0.003f),
                        H(i == 0 ? "e8504a" : "8a90a0"), 4f, 5, 10);
                sp.Pop();
                var sn = Node(c, "Spikes", c.head, o);
                Mesh(c, "SpikesMesh", sp, sn);
                InPortrait(sn);
                sn.gameObject.AddComponent<HeroBristle>().rig = r;
            }

            Arms(c, new ArmP { at = V(0.18f, 0.845f, 0), len = 0.44f, r0 = 0.052f, r1 = 0.045f, arm = white, sleeve = tee, sleeveTo = 0.4f,
                sleeveUp = 0.03f, handC = c.l.HandC, hand = 1.3f, extra = (mb, right) =>
                {
                    for (int i = 0; i < 3; i++)
                    mb.Cylinder(V(0, -0.262f - i * 0.055f, 0.006f), 0.028f, 0.0555f - i * 0.001f, 0.0555f - i * 0.001f, 22, ink);
                    mb.Torus(V(0, -0.425f, 0.002f), 0.046f, 0.012f, 20, 7, ink);
                } });
            Baggy(c, 0.104f, 0.46f, 0.1f, 0.112f, pants, (mb, right) =>
            {
                float s = right ? 1f : -1f;
                Soft(mb, V(s * 0.1f, 0.3f, 0.0f), E(0, 0, s * -2f), V(0.02f, 0.052f, 0.052f), Sh(pants, 1.16f), 4f, 9, 16);
                Soft(mb, V(s * 0.108f, 0.335f, 0.0f), E(0, 0, s * -2f), V(0.02f, 0.017f, 0.056f), Sh(pants, 1.3f), 4f, 7, 16);
                Sneaker(mb, 0.098f, 0.35f, 0.085f, white, white, tee, tee);
            }, 13f);
        }

        // ================================================================== 9 Dusa: a jellyfish who drifts through life
        static void Dusa(Ctx c)
        {
            Color32 skin = c.l.skin, aqua = c.l.hair, pink = c.l.accent, puff = c.l.shirt, cargo = c.l.pants, white = H("fdf8f2"),
                bell = Mix(aqua, H("ffffff"), 0.28f);
            var r = c.rig;
            r.height = 1.62f;
            r.hip = 0.5f;
            r.waddle = 3f;
            r.cadence = 0.8f;
            r.armOut = 19f;
            r.armUp = 42f;
            r.bounce = 2.4f;
            r.footLift = 0.5f;
            var p = new Prof(2.3f, 0.41f, 0.12f, 0.1f, 0.11f, 0.48f, 0.176f, 0.135f, 0.15f, 0.57f, 0.166f, 0.128f, 0.134f, 0.65f, 0.138f,
                0.108f, 0.108f, 0.8f, 0.15f, 0.118f, 0.112f, 0.88f, 0.13f, 0.1f, 0.1f, 0.93f, 0.08f, 0.072f, 0.072f, 0.955f, 0.056f, 0.056f,
                0.056f);
            Body(c.torso, p, white, new[] { new Band(0.41f, 0.585f, cargo), new Band(0.585f, 0.625f, pink, 0.013f) }, 22, 28);
            c.torso.Cylinder(V(0, 0.92f, 0), 0.08f, 0.05f, 0.048f, 16, skin);
            Soft(c.torso, V(0, 0.605f, p.Front(0, 0.605f) + 0.017f), V(0.03f, 0.026f, 0.012f), white, 4f, 8, 14);
            // cropped puffer: fat quilted rings, a big collar, a zip
            for (int i = 0; i < 3; i++)
                Soft(c.torso, V(0, 0.705f + i * 0.08f, -0.004f), V(0.2f - (i == 2 ? 0.014f : 0f), 0.056f, 0.162f - (i == 2 ? 0.01f : 0f)),
                    puff, 2.7f, 12, 30);
            c.torso.Push(V(0, 0.915f, -0.006f), E(6, 0, 0), V(1f, 1.2f, 0.95f));
            c.torso.Torus(Vector3.zero, 0.112f, 0.043f, 30, 11, Sh(puff, 0.9f));
            c.torso.Pop();
            for (int i = 0; i < 3; i++)
                Soft(c.torso, V(0, 0.705f + i * 0.08f, 0.14f - (i == 2 ? 0.01f : 0f)), V(0.012f, 0.05f - (i == 2 ? 0.008f : 0f), 0.026f),
                    H("ffe08a"), 2.6f, 10, 12);
            {
                var mb = new MB();
                Noodle(mb, new[] { Vector3.zero, V(0, -0.03f, 0.006f) }, new[] { 0.007f, 0.007f }, H("ffe08a"), 7);
                Soft(mb, V(0, -0.052f, 0.008f), V(0.017f, 0.021f, 0.013f), pink, 2.2f, 8, 12);
                Dangle(c, "ZipTab", c.body, V(0, 0.885f, 0.158f), mb, V(0, -0.06f, 0.008f), 55f, 3.5f, 55f);
            }
            // braces hanging off the hips, as nobody has ever worn them
            for (int s = -1; s <= 1; s += 2)
            {
                var mb = new MB();
                var pts = new Vector3[11];
                var rr = new float[11];
                for (int i = 0; i < 11; i++)
                {
                    pts[i] = Bez(Vector3.zero, V(s * 0.05f, -0.15f, 0.02f), V(s * 0.055f, -0.17f, -0.14f), V(s * 0.0f, 0.0f, -0.17f),
                        i / 10f);
                    rr[i] = 0.0135f;
                }
                Noodle(mb, pts, rr, pink, 9);
                Dangle(c, "Brace" + s, c.body, V(s * 0.155f, 0.6f, 0.08f), mb, V(s * 0.05f, -0.12f, -0.06f), 60f, 4f, 40f);
            }

            Head(c, 0.955f);
            var h = new HeadP { c = V(0, 0.175f, 0.01f), w = 0.184f, up = 0.18f, down = 0.168f, d = 0.176f, n = 2.15f, bot = -0.2f,
                cheek = 0.016f, chin = 0.016f };
            var m = Skull(c.skull, h, skin);
            for (int s = -1; s <= 1; s += 2)
                Decal(c.skull, m.Z, Disc(s * 0.112f, 0.098f, 0.032f, 0.019f), 18, 2, 0.002f, Mix(skin, H("ff5a94"), 0.5f), 0);
            Soft(c.skull, V(0, 0.118f, m.Z(0, 0.118f) + 0.006f), V(0.014f, 0.0115f, 0.014f), Mix(skin, H("ff7a9a"), 0.35f), 2f, 7, 12);
            var f = new Face { skin = skin, brow = Mix(aqua, H("2a7a8a"), 0.55f), lip = H("d8588e"), lid = Mix(pink, skin, 0.2f),
                iris = c.l.eye, ex = 0.072f, ey = 0.165f, rx = 0.054f, ry = 0.06f, lidL = -14f, lidR = -20f, rollL = 8f, rollR = -8f,
                irisA = 42f, pupilA = 25f, my = 0.066f, mw = 0.034f, mouth = 0, browR = 0.0095f, browGap = 0.006f, browIn = 0.15f,
                browOut = -0.25f, lashes = true, lash = H("4a3a6a"), F = m.Z };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            // the bell: a glossy dome with a frilled rim, four moons on top and lights along the edge
            var bq = E(-9, 0, 5);
            var bc = V(0, 0.262f, -0.014f);
            const float BW = 0.282f, BU = 0.262f;
            c.skull.Push(bc, bq);
            float Wave(float ph) => Mathf.Cos(ph * 11f);
            BodyArt.Blob(c.skull, Vector3.zero, d =>
            {
                float ph = Mathf.Atan2(d.x, d.z), rim = Mathf.Clamp01(1f - Mathf.Abs(d.y) * 3f), k = 1f + 0.035f * Wave(ph) * rim;
                if (d.y >= -0.12f) return V(d.x * BW * k, d.y * BU, d.z * BW * k);
                // hollow below
                float q = Mathf.Sqrt(Mathf.Max(0, 1f - d.y * d.y));
                return V(d.x * BW * k * 0.96f, -0.12f * BU + 0.06f * (1f - q), d.z * BW * k * 0.96f);
            }, 26, 66, (d, q) => d.y < -0.12f ? Mix(pink, H("ffffff"), 0.25f) : bell);
            {
                var pts = new List<Vector3>();
                var rr = new List<float>();
                for (int i = 0; i <= 90; i++)
                {
                    float ph = Mathf.PI + i / 88f * Mathf.PI * 2f, k = BW * (1.0f + 0.045f * Wave(ph));
                    pts.Add(V(Mathf.Sin(ph) * k, -0.022f + 0.01f * Wave(ph), Mathf.Cos(ph) * k));
                    rr.Add(0.026f);
                }
                c.skull.Tube(pts, rr, 9, pink, false);
                for (int i = 0; i < 11; i++)
                {
                    float ph = (i + 0.5f) / 11f * Mathf.PI * 2f, th = 78f * Mathf.Deg2Rad;
                    c.skull.Sphere(V(Mathf.Sin(ph) * Mathf.Sin(th) * BW, Mathf.Cos(th) * BU, Mathf.Cos(ph) * Mathf.Sin(th) * BW), 0.0165f,
                        Mats.Glow(H("fffbd0")), 8, 12);
                }
                for (int i = 0; i < 4; i++)
                {
                    float ph = (i + 0.5f) * Mathf.PI * 0.5f, th = 34f * Mathf.Deg2Rad;
                    var d = V(Mathf.Sin(ph) * Mathf.Sin(th), Mathf.Cos(th), Mathf.Cos(ph) * Mathf.Sin(th));
                    var q = Quaternion.FromToRotation(Vector3.up, d);
                    c.skull.Push(V(d.x * BW, d.y * BU, d.z * BW), q, V(1f, 0.55f, 1f));
                    c.skull.Torus(Vector3.zero, 0.048f, 0.0165f, 26, 8, pink);
                    c.skull.Pop();
                }
            }
            c.skull.Pop();
            // tentacle hair: a fringe over one eye, short strands at the sides, long ones down the back
            Color32 deep = Mix(aqua, H("3aa8c8"), 0.35f);
            Curve(c.skull, V(-0.03f, 0.245f, 0.14f), V(0.05f, 0.24f, 0.21f), V(0.14f, 0.19f, 0.235f), V(0.17f, 0.085f, 0.142f), 0.042f,
                0.012f, aqua, 10, 12, 0.014f);
            Curve(c.skull, V(-0.05f, 0.25f, 0.14f), V(-0.1f, 0.245f, 0.185f), V(-0.165f, 0.22f, 0.15f), V(-0.178f, 0.13f, 0.1f), 0.034f,
                0.01f, deep, 9, 11, 0.008f);
            for (int s = -1; s <= 1; s += 2)
            {
                Strand(c, "SideA" + s, c.head, V(s * 0.185f, 0.245f, 0.05f), V(s * 0.23f, 0.14f, 0.07f), V(s * 0.17f, 0.04f, 0.09f),
                    V(s * 0.215f, -0.055f, 0.1f), 0.036f, 0.013f, aqua, pink, s * 1.3f);
                Strand(c, "SideB" + s, c.head, V(s * 0.2f, 0.245f, -0.045f), V(s * 0.265f, 0.14f, -0.05f), V(s * 0.21f, 0.03f, -0.06f),
                    V(s * 0.27f, -0.06f, -0.09f), 0.038f, 0.013f, deep, pink, s * 1.3f + 1f);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.078f, L = 0.5f - Mathf.Abs(i - 2) * 0.05f + (i & 1) * 0.06f;
                Strand(c, "Back" + i, c.head, V(x, 0.24f, -0.165f + Mathf.Abs(i - 2) * 0.02f), V(x * 1.3f, 0.05f, -0.24f),
                    V(x * 0.8f, -L * 0.45f, -0.2f), V(x * 1.7f, -L, -0.25f), 0.042f, 0.012f, (i & 1) == 0 ? aqua : deep, pink, i * 1.1f);
            }

            Arms(c, new ArmP { at = V(0.186f, 0.835f, 0), len = 0.4f, r0 = 0.05f, r1 = 0.04f, arm = puff, sleeve = puff, sleeveTo = 0.84f,
                sleeveUp = 0.014f, cuff = 1, handC = c.l.HandC, hand = 1.16f, extra = (mb, right) =>
                {
                    for (int i = 0; i < 3; i++)
                    Soft(mb, V(0, -0.03f - i * 0.098f, 0.004f), V(0.079f - i * 0.004f, 0.06f, 0.08f - i * 0.004f), i == 0 ? puff : puff,
                        2.5f, 11, 20);
                } });
            Baggy(c, 0.098f, 0.5f, 0.096f, 0.108f, cargo, (mb, right) =>
            {
                float s = right ? 1f : -1f;
                Soft(mb, V(s * 0.094f, 0.33f, 0.0f), V(0.026f, 0.058f, 0.054f), Sh(cargo, 0.92f), 4f, 9, 16);
                Soft(mb, V(s * 0.1f, 0.372f, 0.0f), V(0.026f, 0.019f, 0.059f), Sh(cargo, 0.84f), 4f, 7, 16);
                mb.Sphere(V(s * 0.127f, 0.368f, 0), 0.0095f, pink, 6, 9);
                mb.Torus(V(0, 0.245f, 0.006f), 0.1f, 0.0135f, 26, 7, pink);
                Sneaker(mb, 0.088f, 0.31f, 0.09f, pink, white, puff);
            }, 10f);
            {
                var em = Node(c, "BellBubbles", c.head, V(0, 0.5f, -0.05f)).gameObject.AddComponent<HeroBubbles>();
                em.every = 0.9f;
                em.size = 0.03f;
                em.rise = 0.25f;
                em.Init(c.root, 4, c.layer);
            }
        }

        // ================================================================== 10 Duke: a rubber duck from the rough side of the tub
        static void Duke(Ctx c)
        {
            Color32 duck = c.l.skin, suit = c.l.shirt, white = H("fbf7f0"), orange = H("ff8a24"), gold = H("ffce4a"), deep = Sh(suit, 0.8f),
                foam = H("fdfeff"), foamB = H("e2f3ff");
            var r = c.rig;
            r.height = 1.6f;
            r.hip = 0.37f;
            r.waddle = 12f;
            r.lean = -4f;
            r.cadence = 1.2f;
            r.armOut = 21f;
            r.armUp = 38f;
            r.bounce = 2.8f;
            r.kick = 0.7f;
            var p = new Prof(2.2f, 0.27f, 0.15f, 0.13f, 0.14f, 0.35f, 0.225f, 0.192f, 0.21f, 0.47f, 0.246f, 0.22f, 0.222f, 0.6f, 0.234f,
                0.208f, 0.196f, 0.74f, 0.21f, 0.172f, 0.166f, 0.84f, 0.174f, 0.136f, 0.136f, 0.89f, 0.124f, 0.112f, 0.112f, 0.92f, 0.1f,
                0.1f, 0.1f);
            Body(c.torso, p, suit, new[] { new Band(0.27f, 0.385f, deep), new Band(0.385f, 0.425f, white, 0.02f),
                new Band(0.665f, 0.7f, white, 0.004f), new Band(0.715f, 0.735f, white, 0.004f) }, 26, 32);
            // zip half open over a yellow chest, stand-up collar
            Decal(c.torso, p.Front, (u, v) => new Vector2((u - 0.5f) * 2f * Mathf.Lerp(0.004f, 0.082f, v), Mathf.Lerp(0.655f, 0.905f, v)),
                10, 10, 0.009f, duck, 0.014f);
            for (int s = -1; s <= 1; s += 2)
            {
                var q = new Vector3[8];
                var rr = new float[8];
                for (int i = 0; i < 8; i++)
                {
                    float v = i / 7f, x = s * Mathf.Lerp(0.004f, 0.086f, v), y = Mathf.Lerp(0.65f, 0.9f, v);
                    q[i] = V(x, y, p.Front(x, y) + 0.01f);
                    rr[i] = 0.0135f;
                }
                Noodle(c.torso, q, rr, white, 9);
            }
            {
                var q = new Vector3[8];
                var rr = new float[8];
                for (int i = 0; i < 8; i++)
                {
                    float y = Mathf.Lerp(0.43f, 0.65f, i / 7f);
                    q[i] = V(0, y, p.Front(0, y) + 0.008f);
                    rr[i] = 0.009f;
                }
                Noodle(c.torso, q, rr, white, 8);
            }
            {
                var pts = new List<Vector3>();
                var rr = new List<float>();
                for (int i = 0; i <= 26; i++)
                {
                    float a = Mathf.Lerp(42f, 318f, i / 26f) * Mathf.Deg2Rad;
                    pts.Add(V(Mathf.Sin(a) * 0.132f, 0, Mathf.Cos(a) * 0.122f));
                    rr.Add(0.03f);
                }
                c.torso.Push(V(0, 0.905f, -0.002f), E(8, 0, 0), V(1f, 1.45f, 1f));
                Noodle(c.torso, pts.ToArray(), rr.ToArray(), suit, 11);
                c.torso.Pop();
            }
            // gold chain with the bath plug
            {
                var end = V(0, 0.685f, p.Front(0, 0.685f) + 0.02f);
                for (int s = -1; s <= 1; s += 2) for (int i = 0; i <= 11; i++)
                {
                    float t = i / 11f;
                    float x = s * Mathf.Lerp(0.105f, 0.004f, t), y = Mathf.Lerp(0.89f, end.y, Mathf.Pow(t, 0.82f));
                    c.torso.Sphere(V(x, y, p.Front(x, y) + 0.021f), 0.0135f, gold, 7, 10);
                }
                var mb = new MB();
                mb.Push(V(0, -0.012f, 0), E(0, 90, 0) * E(90, 0, 0));
                mb.Torus(Vector3.zero, 0.015f, 0.006f, 16, 7, gold);
                mb.Pop();
                mb.Push(V(0, -0.07f, 0.0f), E(90, 0, 0));
                mb.Cylinder(V(0, -0.014f, 0), 0.03f, 0.05f, 0.043f, 26, H("47506a"));
                mb.Torus(V(0, 0.016f, 0), 0.034f, 0.0075f, 26, 7, H("d8e0ea"));
                mb.Sphere(V(0, 0.017f, 0), V(0.017f, 0.011f, 0.017f), H("d8e0ea"), 7, 12);
                mb.Pop();
                Dangle(c, "Plug", c.body, end + V(0, -0.004f, 0.004f), mb, V(0, -0.09f, 0.004f), 65f, 3.5f, 45f);
            }
            {
                var mb = new MB();
                for (int i = -1; i <= 1; i++)
                    Curve(mb, V(i * 0.03f, 0, 0.05f), V(i * 0.045f, 0.0f, -0.05f), V(i * 0.05f, 0.03f, -0.1f),
                        V(i * 0.055f, 0.12f - Mathf.Abs(i) * 0.03f, -0.13f + Mathf.Abs(i) * 0.02f), 0.056f, 0.016f, i == 0 ? duck
                            : Sh(duck, 0.95f), 8, 12, 0.008f);
                Dangle(c, "Tail", c.body, V(0, 0.44f, -0.2f), mb, V(0, 0.09f, -0.13f), 130f, 5f, 40f);
            }

            Head(c, 0.915f);
            var h = new HeadP { c = V(0, 0.205f, 0), w = 0.222f, up = 0.212f, down = 0.19f, d = 0.206f, n = 2.05f, bot = -0.02f,
                cheek = 0.014f, chin = 0.006f };
            var m = Skull(c.skull, h, duck);
            for (int s = -1; s <= 1; s += 2)
                Decal(c.skull, m.Z, Disc(s * 0.148f, 0.155f, 0.03f, 0.02f), 16, 2, 0.002f, Mix(duck, H("ff7a3a"), 0.45f), 0);
            var bo = V(0, 0.15f, m.Z(0, 0.15f) - 0.03f);
            void Beak(MB mb, int e)
            {
                float open = e == BodyArt.ExprShocked ? 0.85f
                    : e == BodyArt.ExprLaugh ? 1f
                    : e == BodyArt.ExprAngry ? 0.16f
                    : e == BodyArt.ExprDizzy ? 0.4f
                    : e == BodyArt.ExprHurt ? 0.7f
                    : e == BodyArt.ExprSputter ? 0.1f
                    : 0f, wide = e == BodyArt.ExprSputter ? 0.68f : e == BodyArt.ExprShocked ? 0.86f : 1f;
                float smirk = e == BodyArt.ExprNeutral ? 0.012f : 0f;
                Color32 low = Sh(orange, 0.86f);
                mb.Push(bo, E(e == BodyArt.ExprLaugh ? -10f : 0f, 0, 0));
                BodyArt.Blob(mb, Vector3.zero, d =>
                {
                    var s = Squ(d, 2.25f);
                    float z = Mathf.Clamp01(d.z);
                    return V(s.x * 0.118f * wide * (1f - 0.08f * z),
                        s.y * (d.y > 0 ? 0.045f : 0.014f) + 0.03f * z * z * z - 0.018f * d.x * d.x * (1f - z) + d.x * smirk,
                        s.z * (d.z > 0 ? 0.148f : 0.05f));
                }, 16, 30, (d, q) => orange);
                for (int s = -1; s <= 1; s += 2)
                    Soft(mb, V(s * 0.03f * wide, 0.041f, 0.05f), E(8, s * -14f, 0), V(0.007f, 0.006f, 0.013f), Sh(orange, 0.5f), 2f, 6, 9);
                mb.Pop();
                mb.Push(bo + V(0, -0.02f, 0), E(open * 36f + 2f, 0, 0));
                BodyArt.Blob(mb, Vector3.zero, d =>
                {
                    var s = Squ(d, 2.25f);
                    float z = Mathf.Clamp01(d.z);
                    return V(s.x * 0.1f * wide * (1f - 0.08f * z), s.y * (d.y > 0 ? 0.008f : 0.026f) + 0.012f * z * z + d.x * smirk,
                        s.z * (d.z > 0 ? 0.124f : 0.05f));
                }, 12, 28, (d, q) => low);
                if (open > 0.12f)
                {
                    Soft(mb, V(0, 0.012f, 0.05f), V(0.036f * wide, 0.011f, 0.056f), H("ff7a8a"), 2f, 8, 16);
                }
                mb.Pop();
                if (open > 0.05f)
                {
                    mb.Push(bo + V(0, -0.012f, 0), E(open * 18f, 0, 0));
                    Soft(mb, V(0, 0, 0.02f), V(0.092f * wide, 0.006f + open * 0.026f, 0.072f), H("6a1c28"), 2f, 10, 22);
                    mb.Pop();
                }
                if (e == BodyArt.ExprNeutral || e == BodyArt.ExprAngry)
                {
                    // chews on a cotton bud
                    Vector3 a = bo + V(-0.06f, -0.006f, 0.075f), b = bo + V(-0.145f, -0.03f, 0.165f);
                    Noodle(mb, new[] { a, b }, new[] { 0.0062f, 0.0062f }, H("7ad0f0"), 8);
                    Soft(mb, b, Quaternion.FromToRotation(Vector3.up, b - a), V(0.0145f, 0.024f, 0.0145f), white, 2.2f, 8, 12);
                }
            }
            var f = new Face { skin = duck, brow = H("a8621c"), lip = orange, lid = Mix(duck, H("e88a1a"), 0.42f), iris = c.l.eye,
                ex = 0.086f, ey = 0.258f, rx = 0.052f, ry = 0.058f, rz = 0.04f, lidL = 3f, lidR = -10f, rollL = -4f, rollR = 4f,
                irisA = 36f, pupilA = 25f, my = 0.15f, mw = 0.05f, mouth = 5, browR = 0.014f, browGap = -0.006f, browIn = -0.16f,
                browOut = 0.08f, F = m.Z, own = Beak };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            // a quiff of bath foam
            {
                var mb = new MB();
                var o = V(0, 0.36f, 0);
                foreach (var (x, y, z, s, b) in new[] { (0f, 0.405f, 0.085f, 0.088f, 0), (-0.088f, 0.392f, 0.05f, 0.072f, 1),
                    (0.09f, 0.396f, 0.045f, 0.074f, 0), (0.005f, 0.42f, -0.02f, 0.092f, 1), (-0.075f, 0.392f, -0.055f, 0.07f, 0),
                    (0.08f, 0.39f, -0.06f, 0.068f, 1), (0f, 0.39f, -0.11f, 0.066f, 0), (0.028f, 0.482f, 0.085f, 0.07f, 0),
                    (-0.045f, 0.474f, 0.06f, 0.058f, 0), (0.062f, 0.468f, 0.015f, 0.052f, 1), (-0.012f, 0.5f, 0.02f, 0.052f, 0),
                    (0.018f, 0.535f, 0.105f, 0.045f, 1), (0.0f, 0.452f, 0.158f, 0.05f, 0) })
                    mb.Sphere(V(x, y, z) - o, s, b == 0 ? foam : foamB, 13, 18);
                InPortrait(Dangle(c, "Foam", c.head, o, mb, V(0.01f, 0.14f, 0.05f), 150f, 5f, 26f));
                var em = Node(c, "FoamBubbles", c.head, V(0, 0.56f, 0.06f)).gameObject.AddComponent<HeroBubbles>();
                em.every = 0.7f;
                em.size = 0.03f;
                em.rise = 0.3f;
                em.Init(c.root, 5, c.layer);
            }

            Arms(c, new ArmP { at = V(0.202f, 0.79f, 0), len = 0.4f, r0 = 0.064f, r1 = 0.052f, arm = suit, sleeve = suit, sleeveTo = 0.92f,
                sleeveUp = 0.01f, cuff = 1, handC = c.l.HandC, hand = 1.38f,
                extra = (mb, right) => Stripes(mb, right ? 1f : -1f, 0.03f, 0.32f, 0.073f, 0.062f, white) });
            Legs(c, 0.118f, 0.37f, 0.106f, 0.088f, suit, 0, suit, 0, (mb, right) =>
            {
                mb.Push(V(0, 0.37f, 0));
                Stripes(mb, right ? 1f : -1f, 0.05f, 0.24f, 0.106f, 0.094f, white);
                mb.Pop();
                mb.Torus(V(0, 0.108f, 0), 0.084f, 0.024f, 24, 8, white);
                // webbed feet in bath slippers
                Soft(mb, V(0, 0.018f, 0.06f), V(0.098f, 0.02f, 0.165f), white, 3f, 8, 26);
                Soft(mb, V(0, 0.05f, 0.0f), V(0.052f, 0.04f, 0.066f), orange, 2.2f, 9, 16);
                BodyArt.Blob(mb, V(0, 0.046f, 0.085f), d =>
                {
                    float a = Mathf.Atan2(d.x, d.z), q = 1f + 0.17f * Mathf.Cos(a * 5f) * Mathf.Clamp01(d.z * 1.5f);
                    return V(d.x * 0.1f * q, d.y * 0.02f, d.z * 0.11f * q);
                }, 9, 44, (d, q) => orange);
                for (int k = 0; k < 2; k++)
                {
                    var q = new Vector3[11];
                    var rr = new float[11];
                    for (int i = 0; i < 11; i++)
                    {
                        float a = i / 10f * Mathf.PI;
                        q[i] = V(Mathf.Cos(a) * 0.098f, 0.026f + Mathf.Sin(a) * (0.066f - k * 0.004f), 0.056f + k * 0.032f);
                        rr[i] = 0.0205f;
                    }
                    Noodle(mb, q, rr, k == 0 ? suit : white, 9, false, false);
                }
            }, 15f);
        }

        /// <summary>Two sporty stripes down the outside of a sleeve or trouser leg.</summary>
        static void Stripes(MB mb, float s, float y0, float y1, float r0, float r1, Color32 c)
        {
            for (int k = -1; k <= 1; k += 2)
            {
                var p = new Vector3[7];
                var r = new float[7];
                for (int i = 0; i < 7; i++)
                {
                    float u = i / 6f, y = Mathf.Lerp(y0, y1, u), q = Mathf.Lerp(r0, r1, u) - 0.003f, a = k * 17f * Mathf.Deg2Rad;
                    p[i] = V(s * Mathf.Cos(a) * q, -y, Mathf.Sin(a) * q + 0.004f);
                    r[i] = 0.0105f;
                }
                Noodle(mb, p, r, c, 8);
            }
        }

        // ================================================================== 11 Lou: a deep-sea detective with his own lamp
        static void Lou(Ctx c)
        {
            Color32 skin = c.l.skin, pale = Mix(skin, H("e4f2d8"), 0.6f), coat = c.l.shirt, dark = Sh(coat, 0.76f), brown = H("7a5240"),
                hat = c.l.hair, red = H("d8483c"), tooth = H("fffbe8"), lamp = H("fff3a0"), gold = H("ffce5a");
            var r = c.rig;
            r.height = 1.62f;
            r.hip = 0.38f;
            r.waddle = 6f;
            r.lean = 3f;
            r.cadence = 0.95f;
            r.armOut = 19f;
            r.armUp = 44f;
            r.kick = 0.22f;
            r.bounce = 0.8f;
            var p = new Prof(2.25f, 0.2f, 0.275f, 0.245f, 0.255f, 0.3f, 0.258f, 0.23f, 0.236f, 0.45f, 0.228f, 0.202f, 0.202f, 0.56f, 0.21f,
                0.186f, 0.18f, 0.7f, 0.226f, 0.192f, 0.18f, 0.84f, 0.212f, 0.158f, 0.158f, 0.915f, 0.156f, 0.128f, 0.128f, 0.95f, 0.11f,
                0.105f, 0.105f);
            Body(c.torso, p, coat, new[] { new Band(0.2f, 0.235f, dark, 0.018f), new Band(0.54f, 0.59f, brown, 0.016f) }, 26, 34);
            // shirt, tie, lapels, the coat's overlap with two rows of buttons
            Decal(c.torso, p.Front, (u, v) => new Vector2((u - 0.5f) * 2f * Mathf.Lerp(0.006f, 0.075f, v), Mathf.Lerp(0.67f, 0.915f, v)), 8,
                10, 0.004f, H("f6f2e8"));
            Decal(c.torso, p.Front,
                (u, v) => new Vector2((u - 0.5f) * 2f * (v > 0.86f ? 0.022f : Mathf.Lerp(0.02f, 0.013f, v)), Mathf.Lerp(0.68f, 0.9f, v)), 4,
                12, 0.012f, red);
            for (int s = -1; s <= 1; s += 2)
            {
                Decal(c.torso, p.Front, (u, v) =>
                {
                    float w = Mathf.Sin(Mathf.Clamp01(v * 0.86f + 0.04f) * Mathf.PI) * 0.082f;
                    return new Vector2(s * (Mathf.Lerp(0.008f, 0.066f, v) + u * w), Mathf.Lerp(0.665f, 0.905f, v));
                }, 8, 12, 0.017f, dark, 0.022f);
                foreach (var y in new[] { 0.36f, 0.465f })
                    Soft(c.torso, V(s * 0.075f, y, p.Front(s * 0.075f, y) + 0.012f), V(0.019f, 0.019f, 0.01f), brown, 2.2f, 7, 14);
                Soft(c.torso, V(s * 0.17f, 0.895f, 0), E(0, 0, s * -28f), V(0.058f, 0.013f, 0.04f), dark, 3.4f, 8, 16);
                c.torso.Sphere(V(s * 0.148f, 0.915f, 0.012f), 0.0115f, brown, 6, 9);
                if (s < 0)
                    Decal(c.torso, p.Front,
                        (u, v) => new Vector2(s * (0.17f + (u - 0.5f) * 0.032f - (v - 0.5f) * 0.03f), 0.395f + (v - 0.5f) * 0.12f), 2, 6,
                        0.014f, dark, 0.02f);
            }
            {
                var q = new Vector3[9];
                var rr = new float[9];
                for (int i = 0; i < 9; i++)
                {
                    float y = Mathf.Lerp(0.21f, 0.535f, i / 8f);
                    q[i] = V(0.012f, y, p.Front(0.012f, y) + 0.003f);
                    rr[i] = 0.007f;
                }
                Noodle(c.torso, q, rr, Sh(coat, 0.66f), 7);
            }
            Soft(c.torso, V(0.03f, 0.565f, p.Front(0.03f, 0.565f) + 0.02f), V(0.035f, 0.036f, 0.013f), gold, 4f, 8, 16);
            Soft(c.torso, V(0.03f, 0.565f, p.Front(0.03f, 0.565f) + 0.03f), V(0.02f, 0.021f, 0.009f), brown, 4f, 7, 14);
            {
                var mb = new MB();
                Curve(mb, Vector3.zero, V(-0.02f, -0.03f, 0.022f), V(-0.026f, -0.08f, 0.02f), V(-0.022f, -0.135f, 0.022f), 0.02f, 0.017f,
                    brown, 7, 10);
                Dangle(c, "BeltEnd", c.body, V(-0.02f, 0.562f, p.Front(-0.02f, 0.56f) + 0.02f), mb, V(-0.022f, -0.135f, 0.022f), 60f, 4f,
                    40f);
            }
            {
                // collar turned up, against the damp
                var pts = new List<Vector3>();
                var rr = new List<float>();
                for (int i = 0; i <= 28; i++)
                {
                    float a = Mathf.Lerp(48f, 312f, i / 28f) * Mathf.Deg2Rad;
                    pts.Add(V(Mathf.Sin(a) * 0.165f, 0.012f * Mathf.Cos(a * 2f), Mathf.Cos(a) * 0.15f));
                    rr.Add(0.028f);
                }
                c.torso.Push(V(0, 0.935f, -0.012f), E(6, 0, 0), V(1f, 2f, 1f));
                Noodle(c.torso, pts.ToArray(), rr.ToArray(), dark, 11);
                c.torso.Pop();
            }
            // the partner lives in the breast pocket
            {
                float px = -0.128f, py = 0.655f, pz = p.Front(px, py);
                Color32 crab = H("ff6a4a"), crabD = H("d84a34");
                Decal(c.torso, p.Front, Rect(px, py, 0.098f, 0.086f), 6, 5, 0.03f, dark, 0.034f);
                Decal(c.torso, p.Front, Rect(px, py + 0.036f, 0.108f, 0.022f), 6, 2, 0.038f, Sh(coat, 0.74f), 0.034f);
                var mb = new MB();
                Soft(mb, V(0, 0.024f, 0), V(0.041f, 0.032f, 0.026f), crab, 2.2f, 10, 18);
                for (int s = -1; s <= 1; s += 2)
                {
                    Noodle(mb, new[] { V(s * 0.015f, 0.045f, 0.004f), V(s * 0.019f, 0.075f, 0.008f) }, new[] { 0.0065f, 0.0065f }, crab, 7);
                    mb.Sphere(V(s * 0.0195f, 0.085f, 0.009f), 0.0185f, H("fdfaf4"), 9, 13);
                    mb.Sphere(V(s * 0.0165f, 0.085f, 0.0215f), 0.0095f, H("15121c"), 7, 10);
                    Noodle(mb, new[] { V(s * 0.034f, 0.02f, 0.006f), V(s * 0.052f, 0.032f, 0.022f) }, new[] { 0.0105f, 0.0105f }, crabD, 8);
                    Soft(mb, V(s * 0.055f, 0.038f, 0.026f), E(0, 0, s * -20f), V(0.02f, 0.017f, 0.0145f), crab, 2.2f, 8, 12);
                    for (int k = -1; k <= 1; k += 2)
                        Noodle(mb, new[] { V(s * (0.055f + k * 0.0095f), 0.048f, 0.027f), V(s * (0.055f + k * 0.0125f), 0.068f, 0.03f) },
                            new[] { 0.0095f, 0.004f }, crab, 7);
                }
                Noodle(mb, new[] { V(-0.012f, 0.02f, 0.026f), V(0, 0.016f, 0.028f), V(0.012f, 0.02f, 0.026f) },
                    new[] { 0.0032f, 0.0035f, 0.0032f }, H("7a2018"), 6);
                Dangle(c, "Partner", c.body, V(px, py + 0.04f, pz + 0.014f), mb, V(0, 0.085f, 0.01f), 120f, 5f, 26f, 7f, 2.3f);
            }
            {
                // magnifying glass on the belt
                float z0 = p.Front(0.15f, 0.53f) + 0.02f, dz = p.Front(0.15f, 0.42f) + 0.034f - z0; // the coat flares: it hangs outwards
                var mb = new MB();
                Noodle(mb, new[] { Vector3.zero, V(0.003f, -0.055f, dz * 0.62f) }, new[] { 0.0135f, 0.0125f }, H("5a3a34"), 9);
                mb.Push(V(0.006f, -0.105f, dz), E(78, 24, 0));
                mb.Torus(Vector3.zero, 0.044f, 0.0095f, 28, 8, gold);
                mb.Cylinder(V(0, -0.003f, 0), 0.006f, 0.041f, 0.041f, 24, H("c8f0ff"));
                mb.Pop();
                Dangle(c, "Lens", c.body, V(0.15f, 0.53f, z0), mb, V(0.005f, -0.14f, dz), 60f, 3.8f, 45f);
            }
            {
                // the tail never fits under the coat
                var a = new MB();
                Curve(a, V(0, 0.03f, 0.05f), V(0, 0.0f, -0.05f), V(0, -0.03f, -0.1f), V(0, -0.01f, -0.16f), 0.085f, 0.035f, skin, 8, 14);
                Fin(a, new[] { new Vector2(-0.12f, 0.035f), new Vector2(-0.19f, 0.105f), new Vector2(-0.265f, 0.15f),
                    new Vector2(-0.245f, 0.05f), new Vector2(-0.265f, -0.05f), new Vector2(-0.24f, -0.13f), new Vector2(-0.17f, -0.075f),
                    new Vector2(-0.12f, -0.045f) }, 0.018f, pale, Mix(skin, H("1a4a50"), 0.35f));
                Dangle(c, "Tail", c.body, V(0, 0.25f, -0.21f), a, V(0, -0.01f, -0.22f), 75f, 5f, 34f, 5f, 1.8f);
            }

            Head(c, 0.93f);
            var h = new HeadP { c = V(0, 0.215f, 0f), w = 0.238f, up = 0.19f, down = 0.19f, d = 0.212f, n = 2.2f, bot = 0.02f,
                cheek = 0.02f, chin = -0.02f };
            var m = Skull(c.skull, h, skin, (d, q) => Mix(skin, pale, Mathf.Clamp01((-d.y - 0.2f) * 1.6f)));
            foreach (var (x, y, z, s) in new[] { (0.95f, 0.25f, 0.2f, 0.03f), (-0.9f, 0.05f, 0.35f, 0.024f), (-0.9f, 0.4f, -0.1f, 0.034f),
                (0.9f, -0.1f, 0.42f, 0.019f), (0.7f, 0.2f, -0.7f, 0.042f), (-0.5f, 0.1f, -0.9f, 0.036f), (0.1f, 0.3f, -1f, 0.032f) })
            {
                var d = V(x, y, z).normalized;
                Soft(c.skull, h.At(d, 0.985f), Quaternion.FromToRotation(Vector3.up, d), V(s, 0.01f, s * 0.85f), Sh(skin, 0.78f), 2f, 6,
                    14);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // has not slept since the Cretaceous
                Decal(c.skull, m.Z, Disc(s * 0.097f, 0.196f, 0.05f, 0.022f), 18, 2, 0.003f, Sh(skin, 0.74f), 0.006f);
                Soft(c.skull, V(s * 0.02f, 0.185f, m.Z(s * 0.02f, 0.185f)), V(0.0065f, 0.009f, 0.005f), Sh(skin, 0.5f), 2f, 6, 9);
                var mb = new MB();
                mb.Push(Vector3.zero, E(0, s * -62f, 0));
                Fin(mb, new[] { new Vector2(0.03f, 0.035f), new Vector2(-0.05f, 0.075f), new Vector2(-0.135f, 0.105f),
                    new Vector2(-0.12f, 0.04f), new Vector2(-0.155f, 0.0f), new Vector2(-0.12f, -0.035f), new Vector2(-0.125f, -0.09f),
                    new Vector2(-0.05f, -0.065f), new Vector2(0.03f, -0.035f) }, 0.016f, pale, Mix(skin, H("1a4a50"), 0.35f));
                mb.Pop();
                Dangle(c, "EarFin" + s, c.head, V(s * 0.225f, 0.195f, -0.03f), mb, V(s * 0.12f, 0, -0.07f), 110f, 5f, 32f, 5f, 2.1f, s);
            }
            // an underbite with its own postcode
            void Jaw(MB mb, int e)
            {
                float open = e == BodyArt.ExprShocked ? 0.9f
                    : e == BodyArt.ExprLaugh ? 1f
                    : e == BodyArt.ExprDizzy ? 0.45f
                    : e == BodyArt.ExprHurt ? 0.75f
                    : e == BodyArt.ExprSputter ? 0.15f
                    : e == BodyArt.ExprAngry ? -0.05f
                    : 0.06f;
                Color32 lip = Mix(pale, H("c86a78"), 0.35f), gum = H("7a2a3c");
                if (open > 0.2f) Soft(mb, V(0, 0.1f, 0.1f), V(0.165f, 0.05f, 0.105f), H("48141f"), 2.2f, 10, 24);
                for (int i = 0; i < 6; i++)
                {
                    float x = (i - 2.5f) * 0.05f;
                    Cone(mb, V(x, 0.134f, m.Z(x, 0.134f) - 0.004f), V(0, -1f, 0.2f), (i & 1) == 0 ? 0.046f : 0.034f, 0.0135f, tooth);
                }
                mb.Push(V(0, 0.108f, 0f), E(open * 24f, 0, 0));
                BodyArt.Blob(mb, V(0, -0.038f, 0.05f), d =>
                {
                    var s = Squ(d, 2.35f);
                    return V(s.x * 0.206f, s.y * (d.y > 0 ? 0.04f : 0.078f), s.z * 0.196f);
                }, 16, 34, (d, q) => pale);
                Soft(mb, V(0, 0.0f, 0.06f), V(0.172f, 0.014f, 0.158f), gum, 2.35f, 8, 30);
                if (open > 0.2f) Soft(mb, V(0, 0.016f, 0.11f), V(0.07f, 0.018f, 0.09f), H("f07a88"), 2f, 9, 18);
                var pts = new List<Vector3>();
                var rr = new List<float>();
                for (int i = 0; i <= 26; i++)
                {
                    float a = Mathf.Lerp(-96f, 96f, i / 26f) * Mathf.Deg2Rad;
                    var q = Squ(V(Mathf.Sin(a), 0, Mathf.Cos(a)), 2.35f);
                    pts.Add(V(q.x * 0.19f, 0.002f, 0.05f + q.z * 0.18f));
                    rr.Add(0.0165f);
                }
                Noodle(mb, pts.ToArray(), rr.ToArray(), lip, 9);
                for (int i = 0; i < 9; i++)
                {
                    float a = (i - 4) * 19f * Mathf.Deg2Rad;
                    var q = Squ(V(Mathf.Sin(a), 0, Mathf.Cos(a)), 2.35f);
                    float L = i == 2 || i == 6 ? 0.088f : (i & 1) == 0 ? 0.062f : 0.046f;
                    Cone(mb, V(q.x * 0.183f, 0.006f, 0.05f + q.z * 0.174f), V(q.x * 0.1f, 1f, -0.12f + (i % 3) * 0.05f), L, 0.0165f, tooth,
                        10);
                }
                mb.Pop();
            }
            var f = new Face { skin = skin, brow = Mix(skin, H("1a3a40"), 0.65f), lip = pale, lid = Sh(skin, 0.86f), iris = c.l.eye,
                ex = 0.098f, ey = 0.246f, rx = 0.05f, ry = 0.054f, rz = 0.042f, lidL = 4f, lidR = -14f, rollL = 5f, rollR = -5f,
                irisA = 36f, pupilA = 17f, my = 0.11f, mw = 0.06f, mouth = 5, browR = 0.0155f, browGap = -0.006f, browIn = -0.2f,
                browOut = 0.06f, F = m.Z, own = Jaw };
            Eyes(c, f, c.head);
            Faces(c, f, c.head);
            // fedora, and the lamp that grows through it
            c.skull.Push(V(0, 0.348f, -0.012f), E(-5, 0, -6));
            BodyArt.Blob(c.skull, Vector3.zero, d =>
            {
                float q = d.x * d.x;
                return V(d.x * 0.305f, d.y * 0.0155f + 0.05f * q * q - 0.022f * Mathf.Clamp01(d.z) * Mathf.Clamp01(d.z), d.z * 0.292f);
            }, 14, 44, (d, q) => hat);
            BodyArt.Blob(c.skull, V(0, 0.085f, -0.008f), d =>
            {
                var s = Squ(d, 3f);
                float y = s.y * (s.y > 0 ? 0.098f : 0.08f);
                if (d.y > 0) y -= 0.036f * Mathf.Exp(-Mathf.Pow(s.x / 0.42f, 2f)) * Mathf.Clamp01(d.y * 1.6f) * (0.75f + 0.25f * s.z);
                float w = 1f - 0.1f * Mathf.Clamp01(d.y);
                return V(s.x * 0.19f * w * (1f - 0.13f * Mathf.Clamp01(d.z) * Mathf.Clamp01(d.y * 1.5f)), y, s.z * 0.198f * w);
            }, 24, 40, (d, q) => hat);
            c.skull.Push(V(0, 0.034f, -0.008f), Quaternion.identity, V(0.96f, 1f, 1f));
            c.skull.Cylinder(V(0, -0.037f, 0), 0.061f, 0.207f, 0.204f, 40, red, false);
            c.skull.Pop();
            c.skull.Pop();
            {
                var a = new MB();
                Curve(a, V(0, -0.03f, 0), V(0, 0.08f, -0.02f), V(0, 0.15f, 0.02f), V(0, 0.165f, 0.1f), 0.021f, 0.015f, skin, 9, 11);
                var t1 = Dangle(c, "Rod", c.head, V(0, 0.5f, 0.06f), a, V(0, 0.165f, 0.1f), 110f, 4.5f, 30f, 3f, 1.6f);
                InPortrait(t1);
                var b = new MB();
                Curve(b, Vector3.zero, V(0, 0.012f, 0.06f), V(0, 0.0f, 0.12f), V(0, -0.055f, 0.145f), 0.015f, 0.012f, skin, 8, 10);
                Soft(b, V(0, -0.075f, 0.148f), V(0.028f, 0.02f, 0.028f), Mix(skin, H("1a4a50"), 0.35f), 2.2f, 8, 14);
                b.Sphere(V(0, -0.12f, 0.15f), V(0.05f, 0.054f, 0.05f), Mats.Glow(lamp), 14, 20);
                for (int s = -1; s <= 1; s++)
                    Curve(b, V(s * 0.012f, -0.165f, 0.15f), V(s * 0.02f, -0.185f, 0.15f), V(s * 0.012f, -0.2f, 0.152f),
                        V(s * 0.03f, -0.225f + Mathf.Abs(s) * 0.012f, 0.152f), 0.0075f, 0.004f, skin, 5, 7);
                var t2 = Node(c, "Lamp", t1, V(0, 0.165f, 0.1f));
                var lm = Mesh(c, "LampMesh", b, t2);
                lm.name = "HeadMesh";
                c.jig.Add(t2, V(0, -0.12f, 0.15f), 55f, 2.6f, 42f, 5f, 1.6f, 0.8f);
            }

            Arms(c, new ArmP { at = V(0.21f, 0.83f, 0), len = 0.42f, r0 = 0.068f, r1 = 0.055f, arm = coat, sleeve = coat, sleeveTo = 0.92f,
                sleeveUp = 0.012f, cuff = 1, handC = c.l.HandC, hand = 1.32f, extra = (mb, right) =>
                {
                    mb.Torus(V(0, -0.315f, 0.004f), 0.071f, 0.011f, 22, 7, brown);
                    Soft(mb, V(right ? 0.08f : -0.08f, -0.315f, 0.004f), V(0.009f, 0.017f, 0.017f), gold, 3.6f, 7, 10);
                } });
            Legs(c, 0.1f, 0.38f, 0.082f, 0.076f, c.l.pants, 0, c.l.pants, 0, (mb, right) =>
            {
                mb.Torus(V(0, 0.1f, 0.002f), 0.07f, 0.019f, 24, 8, Sh(c.l.pants, 0.86f));
                Shoe(mb, 0.082f, 0.315f, 0.07f, brown, H("3a2a2c"), 0.022f, H("f4ead6"));
                for (int i = 0; i < 2; i++)
                    Noodle(mb, new[] { V(-0.03f, 0.087f - i * 0.006f, 0.07f + i * 0.026f), V(0, 0.097f - i * 0.0065f, 0.072f + i * 0.026f),
                        V(0.03f, 0.087f - i * 0.006f, 0.07f + i * 0.026f) }, new[] { 0.006f, 0.006f, 0.006f }, H("f4ead6"), 6);
            }, 12f);
        }
    }

    /// <summary>Spike's spines: they breathe a little, and stand on end when he is startled or angry.</summary>
    public class HeroBristle : MonoBehaviour
    {
        public CharRig rig;
        float k = 1f, v;

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0 || rig == null) return;
            float want = 1f + Mathf.Sin(Time.time * 1.9f) * 0.008f;
            if (rig.expr == BodyArt.ExprShocked) want += 0.2f;
            else if (rig.expr == BodyArt.ExprAngry) want += 0.12f;
            else if (rig.expr == BodyArt.ExprLaugh) want += Mathf.Sin(Time.time * 26f) * 0.02f;
            v += ((want - k) * 260f - v * 13f) * dt;
            k = Mathf.Clamp(k + v * dt, 0.8f, 1.5f);
            transform.localScale = Vector3.one * k;
        }
    }
}
