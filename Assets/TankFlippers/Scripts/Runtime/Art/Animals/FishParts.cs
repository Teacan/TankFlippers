using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Fins, faces and everything that makes one species look unlike the next.</summary>
    public static partial class FishArt
    {
        // ------------------------------------------------------------------ fins
        static void BuildTail(MB mb, FishSpecies s, BodyModel bm)
        {
            if (s.tail == Tail.None) return;
            float z0 = -0.48f;
            float yc = bm.Yc(0);
            float h = Mathf.Max(bm.H, 0.12f) * s.tailSize;
            if (s.body == Body.Eel) h = bm.H * 2.2f * s.tailSize;
            if (s.body == Body.Ray)
            {
                // whip tail
                var path = new List<Vector3>();
                var rad = new List<float>();
                float L = 0.6f * s.tailSize;
                for (int i = 0; i <= 10; i++)
                {
                    float t = i / 10f;
                    path.Add(new Vector3(0, yc + Mathf.Sin(t * 3f) * 0.02f, z0 + 0.02f - t * L));
                    rad.Add(Mathf.Lerp(0.03f, 0.003f, t));
                }
                mb.Tube(path, rad, 6, (Color32)s.c1);
                return;
            }
            Color32 inner = (Color32)s.fin;
            Color32 outer = Mats.Shade((Color32)Color.Lerp(s.fin, s.c2, 0.45f), 1.15f);
            var o = new List<Vector3>();
            float L2 = h * 1.1f;
            int N = 24;
            for (int i = 0; i <= N; i++)
            {
                float a = (float)i / N; // 0 = top, 1 = bottom
                float ang = Mathf.Lerp(1f, -1f, a); // vertical extent
                float y = 0, z = 0;
                switch (s.tail)
                {
                    case Tail.Fork:
                    {
                        float fork = 1f - 0.6f * Mathf.Pow(1 - Mathf.Abs(ang), 2f);
                        y = ang * h * 1.05f;
                        z = -L2 * fork * (0.6f + 0.4f * Mathf.Abs(ang));
                        break;
                    }
                    case Tail.Crescent:
                    {
                        float fork = 1f - 0.75f * Mathf.Pow(1 - Mathf.Abs(ang), 1.5f);
                        y = ang * h * 1.3f;
                        z = -L2 * fork;
                        break;
                    }
                    case Tail.Lyre:
                    {
                        float fork = 1f - 0.65f * Mathf.Pow(1 - Mathf.Abs(ang), 2f);
                        float tip = Mathf.Pow(Mathf.Abs(ang), 6f) * 0.9f;
                        y = ang * h * 1.15f;
                        z = -L2 * (fork + tip);
                        break;
                    }
                    case Tail.Round:
                        y = ang * h * 0.9f;
                        z = -L2 * 0.85f * Mathf.Sqrt(Mathf.Max(0, 1 - ang * ang * 0.6f));
                        break;
                    case Tail.Fan:
                        y = ang * h * 1.5f;
                        z = -L2 * 1.1f * Mathf.Sqrt(Mathf.Max(0, 1 - ang * ang * 0.4f));
                        break;
                    case Tail.Veil:
                    {
                        y = ang * h * 1.3f - (1 - Mathf.Abs(ang)) * 0.1f;
                        z = -L2 * 1.5f * (0.8f + 0.2f * Mathf.Sin(a * 9f)) * Mathf.Sqrt(Mathf.Max(0, 1 - ang * ang * 0.3f));
                        y -= Mathf.Abs(z) * 0.25f; // droop
                        break;
                    }
                    case Tail.Sword:
                    {
                        y = ang * h * 0.9f;
                        z = -L2 * 0.8f * Mathf.Sqrt(Mathf.Max(0, 1 - ang * ang * 0.6f));
                        if (ang < -0.6f) z -= L2 * 1.4f * Mathf.Pow((-ang - 0.6f) / 0.4f, 0.8f);
                        break;
                    }
                    case Tail.Point:
                        y = ang * h * 0.6f;
                        z = -L2 * 1.2f * (1 - Mathf.Abs(ang));
                        break;
                    case Tail.Shark:
                    {
                        float up = ang > 0 ? 1.6f : 0.8f;
                        y = ang * h * up;
                        z = -L2 * (ang > 0 ? 1.4f : 0.7f) * (1 - 0.6f * Mathf.Pow(1 - Mathf.Abs(ang), 2));
                        if (ang > 0) z -= ang * 0.05f;
                        break;
                    }
                }
                o.Add(new Vector3(0, yc + y, z0 + z));
            }
            mb.FlatFan(o, new Vector3(0, yc, z0 + 0.02f), inner, outer, Vector3.right);
            if (s.tail == Tail.Sword)
            {
            }
            // fin rays
            Color32 rayC = Mats.Shade(inner, 0.8f);
            for (int i = 2; i < N; i += 4)
            {
                Vector3 tip = o[i];
                Vector3 bse = new Vector3(0, yc, z0 + 0.02f);
                var p = new List<Vector3> { bse, Vector3.Lerp(bse, tip, 0.92f) };
                mb.Tube(p, new List<float> { 0.0035f, 0.002f }, 4, rayC, false);
            }
        }

        static void BuildDorsal(MB mb, FishSpecies s, BodyModel bm)
        {
            if (s.dorsal == Dorsal.None && s.body != Body.Eel) return;
            Color32 inner = (Color32)s.fin;
            Color32 outer = Mats.Shade((Color32)Color.Lerp(s.fin, s.c2, 0.5f), 1.1f);
            float t0, t1, hMul;
            switch (s.dorsal)
            {
                case Dorsal.Small:
                    t0 = 0.38f;
                    t1 = 0.6f;
                    hMul = 0.6f;
                    break;
                case Dorsal.Tall:
                    t0 = 0.4f;
                    t1 = 0.62f;
                    hMul = 1.2f;
                    break;
                case Dorsal.Sail:
                    t0 = 0.28f;
                    t1 = 0.72f;
                    hMul = 1.2f;
                    break;
                case Dorsal.Spiky:
                    t0 = 0.25f;
                    t1 = 0.7f;
                    hMul = 1.1f;
                    break;
                case Dorsal.Long:
                    t0 = 0.15f;
                    t1 = 0.68f;
                    hMul = 0.7f;
                    break;
                case Dorsal.Streamer:
                    t0 = 0.3f;
                    t1 = 0.62f;
                    hMul = 1.5f;
                    break;
                // eel ridge
                default:
                    t0 = 0.05f;
                    t1 = 0.7f;
                    hMul = 0.35f;
                    break;
            }
            hMul *= s.dorsalSize;
            int N = 16;
            var top = new List<Vector3>();
            var bas = new List<Vector3>();
            for (int i = 0; i <= N; i++)
            {
                float a = (float)i / N;
                float t = Mathf.Lerp(t0, t1, a);
                Vector3 b = bm.S(t, 0) - new Vector3(0, 0.005f, 0);
                float hh = Mathf.Max(bm.H, 0.06f) * hMul;
                float shape;
                switch (s.dorsal)
                {
                    case Dorsal.Small: shape = Mathf.Sin(Mathf.Pow(a, 0.7f) * Mathf.PI) * (0.6f + 0.4f * a); break;
                    case Dorsal.Tall: shape = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a * Mathf.PI)), 0.8f) * (0.4f + 0.6f * a); break;
                    case Dorsal.Sail: shape = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a * Mathf.PI)), 0.5f); break;
                    case Dorsal.Spiky: shape = (i % 2 == 0 ? 1f : 0.45f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a * Mathf.PI)), 0.4f); break;
                    case Dorsal.Long: shape = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a * Mathf.PI)), 0.4f); break;
                    case Dorsal.Streamer: shape = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a * Mathf.PI)), 0.6f) * (0.5f + 0.5f * a); break;
                    default: shape = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a * Mathf.PI)), 0.3f); break;
                }
                // sweep back
                Vector3 tp = b + new Vector3(0, hh * shape, -hh * shape * 0.45f);
                top.Add(tp);
                bas.Add(b);
            }
            var ci = new List<Color32>();
            var co = new List<Color32>();
            for (int i = 0; i <= N; i++) { ci.Add(inner); co.Add(outer); }
            mb.Strip(bas, top, ci, co);
            if (s.dorsal == Dorsal.Streamer)
            {
                // long trailing filament from fin tip
                Vector3 tip = top[N * 2 / 3];
                var path = new List<Vector3>();
                var rad = new List<float>();
                for (int i = 0; i <= 8; i++)
                {
                    float a = i / 8f;
                    path.Add(tip + new Vector3(0, Mathf.Sin(a * 2f) * 0.05f, -a * 0.55f * s.dorsalSize));
                    rad.Add(Mathf.Lerp(0.008f, 0.002f, a));
                }
                mb.Tube(path, rad, 5, outer);
            }
            if (s.dorsal == Dorsal.Spiky || s.Has(Feat.Spikes) && s.body != Body.Round)
            {
                for (int i = 0; i <= N; i += 2)
                {
                    var p = new List<Vector3> { bas[i], top[i] + (top[i] - bas[i]) * 0.15f };
                    mb.Tube(p, new List<float> { 0.006f, 0.001f }, 4, Mats.Shade((Color32)s.c3, 1.2f), false);
                }
            }
            // anal fin (bottom)
            if (s.body != Body.Eel && s.body != Body.Ray && s.body != Body.Bread && s.body != Body.Box)
            {
                var ab = new List<Vector3>();
                var at = new List<Vector3>();
                int M = 8;
                float aHMul = s.body == Body.Disc ? hMul * 0.9f : hMul * 0.45f;
                for (int i = 0; i <= M; i++)
                {
                    float a = (float)i / M;
                    float t = Mathf.Lerp(0.18f, 0.42f, a);
                    Vector3 b = bm.S(t, Mathf.PI) + new Vector3(0, 0.005f, 0);
                    float hh = Mathf.Max(bm.H, 0.06f) * aHMul * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a * Mathf.PI)), 0.7f);
                    ab.Add(b);
                    at.Add(b + new Vector3(0, -hh, -hh * 0.4f));
                }
                var c1 = new List<Color32>();
                var c2 = new List<Color32>();
                for (int i = 0; i <= M; i++) { c1.Add(inner); c2.Add(outer); }
                mb.Strip(ab, at, c1, c2);
            }
        }

        static void BuildSideFins(MB mb, FishSpecies s, BodyModel bm)
        {
            if (s.body == Body.Ray || s.body == Body.Bread) return;
            Color32 inner = (Color32)s.fin;
            Color32 outer = Mats.Shade((Color32)Color.Lerp(s.fin, s.c2, 0.4f), 1.1f);
            float size = Mathf.Max(bm.H, 0.07f) * 0.7f * s.finSize;
            if (s.body == Body.Shark) size *= 1.6f;
            for (int side = -1; side <= 1; side += 2)
            {
                // pectoral
                float t = 0.68f;
                float th = side > 0 ? Mathf.PI * 0.62f : Mathf.PI * 2f - Mathf.PI * 0.62f;
                Vector3 b = bm.S(t, th);
                Vector3 outDir = new Vector3(side * 0.85f, -0.3f, -0.5f).normalized;
                var o = new List<Vector3>();
                for (int i = 0; i <= 10; i++)
                {
                    float a = (float)i / 10 * Mathf.PI;
                    Vector3 p = b + outDir * Mathf.Sin(a) * size + new Vector3(0, 0, -1) * (1 - Mathf.Cos(a)) * size * 0.45f;
                    o.Add(p);
                }
                o.Add(b);
                mb.FlatFan(o, b + outDir * size * 0.3f + Vector3.back * size * 0.3f, inner, outer, Vector3.up);
                // pelvic
                if (s.body != Body.Eel && s.body != Body.Seahorse)
                {
                    float tp = 0.5f;
                    Vector3 pb = bm.S(tp, Mathf.PI + side * 0.25f);
                    Vector3 pd = new Vector3(side * 0.35f, -1f, -0.5f).normalized;
                    var po = new List<Vector3>();
                    float ps = size * (s.body == Body.Disc ? 1.6f : 0.6f);
                    for (int i = 0; i <= 8; i++)
                    {
                        float a = (float)i / 8 * Mathf.PI;
                        po.Add(pb + pd * Mathf.Sin(a) * ps + Vector3.back * (1 - Mathf.Cos(a)) * ps * 0.3f);
                    }
                    po.Add(pb);
                    mb.FlatFan(po, pb + pd * ps * 0.3f, inner, outer, Vector3.right);
                }
            }
        }

        // ------------------------------------------------------------------ face
        static void Eye(MB mb, Vector3 pos, Vector3 dir, float r, bool googly, FishSpecies s)
        {
            Color32 white = new Color32(250, 250, 245, 255);
            Color32 pupil = s.Has(Feat.Barreleye) ? Mats.Glow(new Color32(60, 255, 120, 255)) : new Color32(12, 12, 18, 255);
            if (s.name == "Void Tetra")
            {
                white = new Color32(5, 5, 8, 255);
                pupil = Mats.Glow(new Color32(255, 255, 255, 255));
            }
            if (s.cat == FishCat.Horror && s.name != "Void Tetra" && !s.Has(Feat.Barreleye)) white = new Color32(230, 220, 120, 255);
            mb.Sphere(pos, r, white, 8, 12);
            if (googly)
            {
                Vector3 pp = pos + dir * r * 0.75f + Vector3.down * r * 0.35f;
                mb.Sphere(pp, r * 0.5f, pupil, 6, 10);
            }
            else
            {
                Vector3 pp = pos + dir * r * 0.62f;
                mb.Sphere(pp, r * 0.58f, pupil, 6, 10);
                // iris ring
                if (s.cat != FishCat.Horror) mb.Sphere(pos + dir * r * 0.5f, r * 0.68f, Mats.Shade((Color32)s.c2, 0.9f), 6, 10);
                // pupil again on top of the iris (slightly further out)
                mb.Sphere(pos + dir * r * 0.72f, r * 0.42f, pupil, 6, 10);
            }
            // highlight
            Vector3 hl = pos + dir * r * 0.9f + Vector3.up * r * 0.35f + Vector3.forward * r * 0.15f;
            mb.Sphere(hl, r * 0.2f, Mats.Glow(new Color32(255, 255, 255, 255)), 4, 6);
        }

        static void BuildFace(MB mb, FishSpecies s, BodyModel bm)
        {
            float tEye = s.Has(Feat.TubeSnout) ? 0.72f : (s.body == Body.Shark ? 0.84f : 0.8f);
            if (s.body == Body.Axolotl) tEye = 0.82f;
            float hh = bm.Hh(tEye);
            float r = Mathf.Clamp(Mathf.Min(hh, 0.18f) * 0.33f + 0.012f, 0.018f, 0.075f) * s.eyeSize;
            if (s.body == Body.Ray) r = 0.035f * s.eyeSize;
            bool googly = s.Has(Feat.Googly);
            for (int side = -1; side <= 1; side += 2)
            {
                float th = side > 0 ? Mathf.PI * 0.4f : Mathf.PI * 2f - Mathf.PI * 0.4f;
                if (s.body == Body.Ray) th = side > 0 ? 0.35f : Mathf.PI * 2 - 0.35f;
                if (s.name == "Pancake Flounder") th = side > 0 ? 0.25f : 0.6f;
                Vector3 p = bm.S(tEye, th);
                Vector3 n = bm.Nrm(tEye, th);
                if (s.Has(Feat.Hammer))
                {
                    p = new Vector3(side * (bm.W + 0.17f), bm.Yc(0.9f), 0.38f);
                    n = new Vector3(side, 0, 0.3f).normalized;
                }
                Eye(mb, p + n * r * 0.35f, (n + Vector3.forward * 0.25f).normalized, r, googly, s);
            }

            Vector3 tip = new Vector3(0, bm.Yc(1f), 0.5f);
            float mr = Mathf.Max(0.012f, Mathf.Min(bm.H, 0.15f) * 0.18f);
            if (s.Has(Feat.TubeSnout))
            {
                var path = new List<Vector3> { tip + new Vector3(0, 0, -0.04f), tip + new Vector3(0, -0.01f, 0.06f),
                    tip + new Vector3(0, -0.02f, 0.13f) };
                mb.Tube(path, new List<float> { mr * 1.5f, mr * 0.9f, mr * 0.8f }, 10, (Color32)s.c1);
                tip = path[2];
            }
            if (s.Has(Feat.BigJaw))
            {
                // gaping jaw with teeth
                Color32 gum = new Color32(90, 20, 30, 255);
                mb.Sphere(tip + new Vector3(0, -mr * 1.2f, -0.02f), new Vector3(mr * 2.4f, mr * 1.6f, mr * 2.2f), 8, 12, gum);
                Color32 jaw = Mats.Shade((Color32)s.c1, 0.9f);
                mb.Push(tip + new Vector3(0, -mr * 2.2f, -0.03f), Quaternion.Euler(28, 0, 0));
                mb.RoundBox(new Vector3(0, 0, 0.02f), new Vector3(mr * 4.5f, mr * 0.9f, mr * 4f), mr * 0.4f, jaw, 2);
                mb.Pop();
                for (int i = 0; i < 9; i++)
                {
                    float a = (i / 8f - 0.5f) * 2.2f;
                    Vector3 bp = tip + new Vector3(Mathf.Sin(a) * mr * 2f, -mr * 0.3f, Mathf.Cos(a) * mr * 1.6f - mr * 1.2f);
                    mb.Push(bp, Quaternion.Euler(180, 0, 0));
                    mb.Cone(Vector3.zero, mr * 1.4f, mr * 0.3f, 5, new Color32(245, 240, 220, 255));
                    mb.Pop();
                    Vector3 bp2 = bp + new Vector3(0, -mr * 2.4f, 0.01f);
                    mb.Cone(bp2, mr * 1.1f, mr * 0.28f, 5, new Color32(245, 240, 220, 255));
                }
            }
            else if (s.Has(Feat.Sucker))
            {
                mb.Push(tip + new Vector3(0, -0.01f, 0.01f), Quaternion.Euler(90, 0, 0));
                mb.Torus(Vector3.zero, mr * 2.2f, mr * 0.6f, 16, 6, new Color32(120, 60, 70, 255));
                mb.Disc(new Vector3(0, -0.002f, 0), mr * 2f, 16, Vector3.up, new Color32(60, 15, 25, 255));
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2 + ring * 0.3f;
                        float rr = mr * (1.7f - ring * 0.7f);
                        mb.Cone(new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr), mr * 0.5f, mr * 0.18f, 4,
                            new Color32(240, 230, 200, 255));
                    }
                mb.Pop();
            }
            else if (s.Has(Feat.HumanLips))
            {
                Color32 lip = new Color32(214, 96, 110, 255);
                float lr = Mathf.Max(mr * 1.9f, 0.02f);
                mb.Push(tip + new Vector3(0, -lr * 0.3f, -lr * 0.25f), Quaternion.Euler(0, 0, 0));
                mb.Sphere(new Vector3(0, lr * 0.35f, 0), new Vector3(lr * 1.5f, lr * 0.45f, lr * 0.7f), 6, 12, lip);
                mb.Sphere(new Vector3(0, -lr * 0.45f, 0), new Vector3(lr * 1.4f, lr * 0.5f, lr * 0.7f), 6, 12, lip);
                // teeth
                for (int i = 0; i < 6; i++)
                {
                    float x = (i - 2.5f) * lr * 0.38f;
                    mb.RoundBox(new Vector3(x, 0, lr * 0.45f), new Vector3(lr * 0.34f, lr * 0.5f, lr * 0.25f), lr * 0.06f,
                        new Color32(250, 248, 238, 255), 1);
                }
                mb.Pop();
            }
            else
            {
                Color32 mc = new Color32(40, 20, 30, 255);
                mb.Sphere(tip + new Vector3(0, -mr * 0.4f, -mr * 0.3f), new Vector3(mr * 1.3f, mr * 0.55f, mr * 0.8f), 6, 10, mc);
                if (s.Has(Feat.Underbite))
                    mb.Sphere(tip + new Vector3(0, -mr * 0.95f, mr * 0.05f), new Vector3(mr * 1.4f, mr * 0.5f, mr * 1f), 6, 10,
                        Mats.Shade((Color32)s.belly, 0.95f));
                if (s.Has(Feat.Teeth))
                {
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (i / 6f - 0.5f) * 1.8f;
                        Vector3 bp = tip + new Vector3(Mathf.Sin(a) * mr * 1.2f, -mr * 0.1f, Mathf.Cos(a) * mr * 0.8f - mr * 0.6f);
                        mb.Push(bp, Quaternion.Euler(180, 0, 0));
                        mb.Cone(Vector3.zero, mr * 0.9f, mr * 0.25f, 4, new Color32(250, 245, 230, 255));
                        mb.Pop();
                    }
                }
                if (s.Has(Feat.SadFace))
                {
                    var path = new List<Vector3>();
                    var rad = new List<float>();
                    for (int i = 0; i <= 8; i++)
                    {
                        float a = (i / 8f - 0.5f) * 2f;
                        path.Add(tip
                            + new Vector3(a * mr * 2.4f, -mr * 1.4f - Mathf.Abs(a) * a * 0f - (1 - a * a) * -mr * 0.8f, -mr * 0.6f
                                - a * a * mr * 0.8f));
                        rad.Add(mr * 0.22f);
                    }
                    mb.Tube(path, rad, 5, new Color32(120, 50, 60, 255));
                    // droopy nose
                    mb.Sphere(tip + new Vector3(0, mr * 0.2f, mr * 0.4f), new Vector3(mr * 2f, mr * 2.4f, mr * 1.8f), 8, 10,
                        Mats.Shade((Color32)s.c1, 1.05f));
                }
            }
            // gill line
            if (s.body != Body.Ray && s.body != Body.Bread && s.body != Body.Banana)
            {
                Color32 gc = Mats.Shade((Color32)s.c1, 0.65f);
                for (int side = -1; side <= 1; side += 2)
                {
                    var path = new List<Vector3>();
                    var rad = new List<float>();
                    float tg = tEye - 0.1f;
                    for (int i = 0; i <= 6; i++)
                    {
                        float a = Mathf.Lerp(0.3f, 0.85f, i / 6f) * Mathf.PI;
                        float th = side > 0 ? a : Mathf.PI * 2 - a;
                        Vector3 p = bm.S(tg - Mathf.Sin(i / 6f * Mathf.PI) * 0.03f, th);
                        path.Add(p * 1.01f);
                        rad.Add(Mathf.Max(0.003f, bm.H * 0.025f));
                    }
                    mb.Tube(path, rad, 4, gc, false);
                    if (s.body == Body.Shark)
                    {
                        for (int k = 1; k <= 3; k++)
                        {
                            for (int i = 0; i < path.Count; i++)
                                path[i] = bm.S(tg - 0.03f * k, side > 0 ? Mathf.Lerp(0.35f, 0.75f, i / 6f) * Mathf.PI
                                    : Mathf.PI * 2 - Mathf.Lerp(0.35f, 0.75f, i / 6f) * Mathf.PI) * 1.01f;
                            mb.Tube(path, rad, 4, gc, false);
                        }
                    }
                }
            }
        }

        // ------------------------------------------------------------------ features
        static void BuildFeatures(MB mb, FishSpecies s, BodyModel bm, System.Random rng)
        {
            Vector3 headTop = bm.S(0.82f, 0f);
            Vector3 tip = new Vector3(0, bm.Yc(1f), 0.5f);

            if (s.Has(Feat.Whiskers))
            {
                Color32 wc = Mats.Shade((Color32)s.c1, 0.85f);
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 2; k++)
                    {
                        var path = new List<Vector3>();
                        var rad = new List<float>();
                        float len = 0.18f + k * 0.08f;
                        for (int i = 0; i <= 8; i++)
                        {
                            float a = i / 8f;
                            path.Add(tip
                                + new Vector3(side * (0.02f + a * len * 0.6f), -0.02f - a * len * 0.5f - k * 0.01f, -0.02f - a * len * 0.4f
                                    + Mathf.Sin(a * 3) * 0.02f));
                            rad.Add(Mathf.Lerp(0.006f, 0.002f, a));
                        }
                        mb.Tube(path, rad, 4, wc, false);
                    }
            }
            if (s.Has(Feat.Lure))
            {
                var path = new List<Vector3>();
                var rad = new List<float>();
                for (int i = 0; i <= 10; i++)
                {
                    float a = i / 10f;
                    path.Add(headTop + new Vector3(0, Mathf.Sin(a * Mathf.PI * 0.6f) * 0.32f, a * 0.28f));
                    rad.Add(0.008f);
                }
                mb.Tube(path, rad, 5, Mats.Shade((Color32)s.c1, 1.3f));
                mb.Sphere(path[10] + new Vector3(0, -0.02f, 0.02f), 0.045f, Mats.Glow(new Color32(180, 255, 230, 255)), 8, 10);
            }
            if (s.Has(Feat.Spikes) && (s.body == Body.Round))
            {
                Color32 sc = Mats.Shade((Color32)s.c1, 0.85f);
                for (int i = 0; i < 70; i++)
                {
                    float t = Mathf.Lerp(0.15f, 0.9f, (float)rng.NextDouble());
                    float th = (float)rng.NextDouble() * Mathf.PI * 2f;
                    Vector3 p = bm.S(t, th);
                    Vector3 n = bm.Nrm(t, th);
                    mb.Push(p, Quaternion.FromToRotation(Vector3.up, n));
                    mb.Cone(Vector3.zero, 0.05f, 0.011f, 4, sc, false);
                    mb.Pop();
                }
            }
            if (s.Has(Feat.Horn))
            {
                Vector3 hp = s.name == "Goblin Shark" ? tip + new Vector3(0, 0.01f, -0.02f) : bm.S(0.88f, 0) + new Vector3(0, -0.01f, 0);
                Quaternion q = s.name == "Goblin Shark" ? Quaternion.Euler(80, 0, 0) : Quaternion.Euler(35, 0, 0);
                mb.Push(hp, q);
                mb.Cone(Vector3.zero, s.name == "Goblin Shark" ? 0.22f
                    : 0.16f, 0.035f, 10, s.name == "Goblin Shark" ? (Color32)s.c2 : new Color32(255, 240, 250, 255));
                mb.Pop();
            }
            if (s.Has(Feat.Hammer))
            {
                mb.Push(new Vector3(0, bm.Yc(0.9f), 0.4f));
                mb.RoundBox(Vector3.zero, new Vector3(bm.W * 2f + 0.34f, bm.H * 0.45f, 0.11f), 0.03f, (Color32)s.c1, 2);
                mb.Pop();
            }
            if (s.Has(Feat.TopHat))
            {
                Vector3 b = headTop + new Vector3(0, -0.005f, 0);
                mb.Push(b, Quaternion.Euler(-12, 0, 8));
                mb.Cylinder(Vector3.zero, 0.006f, 0.12f, 0.12f, 18, new Color32(25, 25, 30, 255));
                mb.Cylinder(Vector3.zero, 0.19f, 0.07f, 0.075f, 18, new Color32(25, 25, 30, 255));
                mb.Cylinder(new Vector3(0, 0.02f, 0), 0.035f, 0.077f, 0.077f, 18, new Color32(170, 30, 40, 255), false);
                mb.Pop();
            }
            if (s.Has(Feat.Monocle))
            {
                float tE = 0.8f;
                Vector3 p = bm.S(tE, Mathf.PI * 0.4f);
                Vector3 n = bm.Nrm(tE, Mathf.PI * 0.4f);
                mb.Push(p + n * 0.045f, Quaternion.LookRotation(n) * Quaternion.Euler(90, 0, 0));
                mb.Torus(Vector3.zero, 0.045f, 0.006f, 20, 5, new Color32(240, 200, 60, 255));
                mb.Pop();
                var chain = new List<Vector3>();
                var cr = new List<float>();
                for (int i = 0; i <= 8; i++)
                {
                    float a = i / 8f;
                    chain.Add(p + n * 0.04f + new Vector3(0.01f, -a * 0.12f - Mathf.Sin(a * 3f) * 0.02f, -a * 0.12f));
                    cr.Add(0.003f);
                }
                mb.Tube(chain, cr, 4, new Color32(240, 200, 60, 255));
            }
            if (s.Has(Feat.Mustache))
            {
                Color32 mc = new Color32(40, 30, 25, 255);
                for (int side = -1; side <= 1; side += 2)
                {
                    var path = new List<Vector3>();
                    var rad = new List<float>();
                    for (int i = 0; i <= 12; i++)
                    {
                        float a = i / 12f;
                        float curl = a > 0.6f ? (a - 0.6f) / 0.4f : 0;
                        path.Add(tip
                            + new Vector3(side * (0.01f + a * 0.1f - curl * curl * 0.03f), -0.005f + curl * 0.05f * curl
                                + Mathf.Sin(curl * 3f) * 0.02f, -0.015f - a * 0.03f));
                        rad.Add(Mathf.Lerp(0.016f, 0.005f, a));
                    }
                    mb.Tube(path, rad, 6, mc);
                }
            }
            if (s.Has(Feat.Crown))
            {
                Color32 gold = new Color32(255, 200, 40, 255);
                Vector3 b = headTop + new Vector3(0, -0.01f, -0.01f);
                mb.Cylinder(b, 0.045f, 0.07f, 0.075f, 16, gold, false);
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2;
                    Vector3 p = b + new Vector3(Mathf.Cos(a) * 0.072f, 0.045f, Mathf.Sin(a) * 0.072f);
                    mb.Cone(p, 0.05f, 0.018f, 4, gold);
                    mb.Sphere(p + new Vector3(0, 0.052f, 0), 0.01f,
                        Mats.Glow(i % 2 == 0 ? new Color32(255, 60, 80, 255) : new Color32(60, 160, 255, 255)), 4, 6);
                }
            }
            if (s.Has(Feat.Sunglasses))
            {
                float tE = 0.8f;
                Color32 gc = new Color32(15, 15, 25, 255);
                Vector3 l = bm.S(tE, Mathf.PI * 0.4f), r = bm.S(tE, Mathf.PI * 1.6f);
                float rr = Mathf.Clamp(bm.Hh(tE) * 0.4f, 0.03f, 0.07f);
                mb.Push(l + new Vector3(0.015f, 0, 0.01f), Quaternion.Euler(0, 0, 90));
                mb.Cylinder(Vector3.zero, 0.01f, rr, rr, 14, gc);
                mb.Pop();
                mb.Push(r + new Vector3(-0.015f, 0, 0.01f), Quaternion.Euler(0, 0, 90));
                mb.Cylinder(Vector3.zero, 0.01f, rr, rr, 14, gc);
                mb.Pop();
                var bridge = new List<Vector3> { l + new Vector3(0, rr * 0.4f, 0.02f), new Vector3(0, l.y + rr * 0.9f, l.z + 0.05f),
                    r + new Vector3(0, rr * 0.4f, 0.02f) };
                mb.Tube(bridge, new List<float> { 0.006f, 0.006f, 0.006f }, 4, gc);
            }
            if (s.Has(Feat.PartyHat))
            {
                Vector3 b = headTop + new Vector3(0, -0.01f, -0.02f);
                mb.Push(b, Quaternion.Euler(-15, 0, 12));
                int stripes = 5;
                for (int i = 0; i < stripes; i++)
                {
                    float y0 = i / (float)stripes * 0.22f, y1 = (i + 1) / (float)stripes * 0.22f;
                    float r0 = Mathf.Lerp(0.08f, 0.005f, y0 / 0.22f), r1 = Mathf.Lerp(0.08f, 0.005f, y1 / 0.22f);
                    mb.Cylinder(new Vector3(0, y0, 0), y1 - y0, r0, r1, 14, i % 2 == 0 ? new Color32(255, 70, 160, 255)
                        : new Color32(60, 220, 255, 255), false);
                }
                mb.Sphere(new Vector3(0, 0.23f, 0), 0.025f, new Color32(255, 230, 60, 255), 6, 8);
                mb.Pop();
            }
            if (s.Has(Feat.Halo))
            {
                mb.Torus(headTop + new Vector3(0, 0.12f, -0.02f), 0.09f, 0.012f, 24, 6, Mats.Glow(new Color32(255, 240, 160, 255)));
            }
            if (s.Has(Feat.Tie) || s.Has(Feat.Bowtie))
            {
                Vector3 throat = bm.S(0.72f, Mathf.PI) + new Vector3(0, -0.005f, 0);
                Color32 tc = new Color32(200, 30, 50, 255);
                if (s.Has(Feat.Tie))
                {
                    var o = new List<Vector3> { throat + new Vector3(0, 0, 0.02f), throat + new Vector3(0, -0.03f, -0.03f),
                        throat + new Vector3(0, -0.12f, -0.12f), throat + new Vector3(0, -0.09f, -0.16f),
                        throat + new Vector3(0, -0.02f, -0.06f), throat + new Vector3(0, 0, -0.01f) };
                    mb.FlatFan(o, throat + new Vector3(0, -0.04f, -0.06f), tc, Mats.Shade(tc, 0.8f), Vector3.right);
                    mb.Sphere(throat + new Vector3(0, -0.01f, 0), 0.02f, tc, 5, 8);
                }
                else mb.Sphere(throat, new Vector3(0.05f, 0.02f, 0.02f), 6, 8, tc);
            }
            if (s.Has(Feat.Arms))
            {
                Color32 skin = (Color32)Color.Lerp(s.c1, s.belly, 0.4f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 sh = bm.S(0.62f, side > 0 ? Mathf.PI * 0.55f : Mathf.PI * 1.45f);
                    Vector3 elbow = sh + new Vector3(side * 0.16f, -0.02f, 0.02f);
                    Vector3 hand = elbow + new Vector3(side * 0.02f, 0.15f, 0.03f);
                    mb.Tube(new List<Vector3> { sh, elbow }, new List<float> { 0.035f, 0.03f }, 8, skin);
                    mb.Sphere((sh + elbow) * 0.5f + Vector3.up * 0.025f, new Vector3(0.045f, 0.04f, 0.04f), 6, 8, skin);
                    mb.Tube(new List<Vector3> { elbow, hand }, new List<float> { 0.03f, 0.026f }, 8, skin);
                    mb.Sphere(hand, 0.04f, skin, 6, 8);
                }
            }
            if (s.Has(Feat.Legs))
            {
                Color32 lc = s.body == Body.Axolotl ? (Color32)s.c1 : Mats.Shade((Color32)s.c1, 0.9f);
                float[] ts = s.body == Body.Axolotl ? new[] { 0.68f, 0.32f } : new[] { 0.62f };
                foreach (float t in ts)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 hip = bm.S(t, side > 0 ? Mathf.PI * 0.72f : Mathf.PI * 1.28f);
                        Vector3 knee = hip + new Vector3(side * 0.07f, -0.06f, 0.02f);
                        Vector3 foot = knee + new Vector3(side * 0.02f, -0.06f, 0.03f);
                        mb.Tube(new List<Vector3> { hip, knee, foot }, new List<float> { 0.022f, 0.018f, 0.016f }, 6, lc);
                        for (int f = -1; f <= 1; f++) mb.Sphere(foot + new Vector3(f * 0.015f, -0.005f, 0.02f), 0.011f, lc, 4, 6);
                    }
            }
            if (s.Has(Feat.Gills))
            {
                Color32 gc = (Color32)s.c3;
                for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 b = bm.S(0.78f, side > 0 ? Mathf.PI * (0.3f + k * 0.13f) : Mathf.PI * 2 - Mathf.PI * (0.3f + k * 0.13f));
                        Vector3 d = new Vector3(side * 0.7f, 0.6f - k * 0.45f, -0.5f).normalized;
                        var path = new List<Vector3>();
                        var rad = new List<float>();
                        for (int i = 0; i <= 5; i++)
                        {
                            path.Add(b + d * i * 0.022f + Vector3.up * Mathf.Sin(i * 0.6f) * 0.01f);
                            rad.Add(0.01f);
                        }
                        mb.Tube(path, rad, 5, gc);
                        for (int i = 1; i <= 5; i++)
                            mb.Sphere(path[i] + Vector3.Cross(d, Vector3.forward).normalized * 0.01f, 0.012f, Mats.Shade(gc, 1.1f), 4, 6);
                    }
            }
            if (s.Has(Feat.Tentacles))
            {
                Color32 tc = (Color32)s.c2;
                for (int k = 0; k < 7; k++)
                {
                    float a = (k / 6f - 0.5f) * 2.2f;
                    Vector3 b = tip + new Vector3(Mathf.Sin(a) * 0.12f, -0.06f - Mathf.Abs(a) * 0.02f, -0.06f);
                    var path = new List<Vector3>();
                    var rad = new List<float>();
                    for (int i = 0; i <= 10; i++)
                    {
                        float t = i / 10f;
                        path.Add(b + new Vector3(Mathf.Sin(a) * t * 0.08f + Mathf.Sin(t * 5 + k) * 0.025f, -t * 0.32f,
                            t * 0.08f + Mathf.Cos(t * 4 + k) * 0.02f));
                        rad.Add(Mathf.Lerp(0.03f, 0.004f, t));
                    }
                    mb.Tube(path, rad, 6, tc);
                }
            }
            if (s.Has(Feat.ExtraEyes))
            {
                int count = s.Has(Feat.Tentacles) ? 6 : 16;
                for (int i = 0; i < count; i++)
                {
                    float t = Mathf.Lerp(0.2f, 0.75f, (float)rng.NextDouble());
                    float th = (float)rng.NextDouble() * Mathf.PI * 2f;
                    Vector3 p = bm.S(t, th);
                    Vector3 n = bm.Nrm(t, th);
                    float r = Mathf.Lerp(0.018f, 0.035f, (float)rng.NextDouble());
                    Eye(mb, p + n * r * 0.3f, n, r, false, s);
                }
            }
            if (s.Has(Feat.Barreleye))
            {
                Vector3 b = bm.S(0.78f, 0);
                mb.Sphere(b + new Vector3(0, 0.0f, 0), new Vector3(0.07f, 0.06f, 0.1f), 8, 12, Mats.Glow(new Color32(70, 120, 110, 255)));
                mb.Sphere(b + new Vector3(-0.025f, 0.02f, 0.03f), 0.025f, Mats.Glow(new Color32(90, 255, 120, 255)), 6, 8);
                mb.Sphere(b + new Vector3(0.025f, 0.02f, 0.03f), 0.025f, Mats.Glow(new Color32(90, 255, 120, 255)), 6, 8);
            }
            if (s.Has(Feat.Zipper))
            {
                Color32 zc = new Color32(200, 200, 210, 255);
                for (int i = 0; i < 14; i++)
                {
                    float t = Mathf.Lerp(0.2f, 0.75f, i / 13f);
                    Vector3 p = bm.S(t, Mathf.PI * 0.5f);
                    mb.Box(p + new Vector3(0.004f, 0, 0), new Vector3(0.006f, 0.012f, 0.008f), zc);
                }
                Vector3 pull = bm.S(0.76f, Mathf.PI * 0.5f) + new Vector3(0.01f, -0.02f, 0);
                mb.RoundBox(pull, new Vector3(0.008f, 0.04f, 0.018f), 0.004f, zc, 1);
            }
        }
    }
}
