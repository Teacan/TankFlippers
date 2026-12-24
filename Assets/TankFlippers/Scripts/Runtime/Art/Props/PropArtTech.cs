using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Filters, heaters, lamps, pumps: everything with a plug.</summary>
    public static partial class PropArt
    {
        static void BuildFilterHOB(MB mb, bool broken, System.Random rng)
        {
            Color32 body = broken ? C("5d6066") : C("2f3540"), acc = broken ? C("7a5a40") : C("3fc1ff");
            mb.RoundBox(new Vector3(0, 0.07f, 0), new Vector3(0.16f, 0.14f, 0.08f), 0.015f, body);
            mb.RoundBox(new Vector3(0, 0.145f, 0), new Vector3(0.17f, 0.02f, 0.09f), 0.008f, Mats.Shade(body, 1.3f));
            // spillway lip over the glass towards +Z (into the tank)
            mb.Box(new Vector3(0, 0.13f, 0.065f), new Vector3(0.12f, 0.012f, 0.06f), body);
            // intake tube going into the tank
            mb.Cylinder(new Vector3(0.05f, -0.16f, 0.09f), 0.3f, 0.012f, 0.012f, 10, C("bfe9ff"));
            mb.Box(new Vector3(0.05f, 0.14f, 0.075f), new Vector3(0.026f, 0.02f, 0.04f), C("bfe9ff"));
            mb.Box(new Vector3(0, 0.09f, -0.041f), new Vector3(0.1f, 0.02f, 0.004f), broken ? acc : G("3fc1ff"));
            if (broken) Cracks(mb, new Vector3(0, 0.07f, -0.041f), rng);
        }

        static void BuildFilterCanister(MB mb, bool broken, System.Random rng)
        {
            Color32 body = broken ? C("4c4d52") : C("1f2a36");
            mb.Cylinder(Vector3.zero, 0.24f, 0.08f, 0.08f, 20, body);
            mb.Cylinder(new Vector3(0, 0.24f, 0), 0.04f, 0.085f, 0.07f, 20, broken ? C("6b5b4b") : C("4fd1c5"));
            mb.Torus(new Vector3(0, 0.12f, 0), 0.081f, 0.006f, 20, 4, C("8899aa"));
            var hose = new List<Vector3> { new Vector3(0.03f, 0.27f, 0), new Vector3(0.05f, 0.4f, 0.02f),
                new Vector3(0.05f, 0.52f, 0.12f) };
            mb.Tube(hose, new List<float> { 0.012f, 0.012f, 0.012f }, 8, C("9fd8c0"));
            var hose2 = new List<Vector3> { new Vector3(-0.03f, 0.27f, 0), new Vector3(-0.05f, 0.42f, 0.03f),
                new Vector3(-0.05f, 0.52f, 0.12f) };
            mb.Tube(hose2, new List<float> { 0.012f, 0.012f, 0.012f }, 8, C("9fd8c0"));
            mb.Box(new Vector3(0, 0.15f, 0.08f), new Vector3(0.06f, 0.03f, 0.004f), broken ? C("442222") : G("4fd1c5"));
            if (broken) Cracks(mb, new Vector3(0, 0.1f, 0.081f), rng);
        }

        static void BuildFilterTurbo(MB mb, bool broken, System.Random rng)
        {
            Color32 body = broken ? C("5a4a3a") : C("ffb020");
            mb.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.24f, 0.18f), 0.03f, body);
            mb.Cylinder(new Vector3(0, 0.24f, 0), 0.04f, 0.07f, 0.05f, 16, C("2a2a2a"));
            for (int i = 0; i < 5; i++)
                mb.Box(new Vector3(-0.08f + i * 0.04f, 0.12f, 0.091f), new Vector3(0.02f, 0.16f, 0.004f), C("2a2a2a"));
            mb.Box(new Vector3(0.09f, 0.21f, 0.091f), new Vector3(0.03f, 0.03f, 0.006f), broken ? C("550000") : G("ff3030"));
            mb.Cylinder(new Vector3(0.06f, 0.24f, 0.05f), 0.25f, 0.018f, 0.018f, 10, C("444444"));
            if (broken) Cracks(mb, new Vector3(0, 0.12f, 0.091f), rng);
        }

        static void BuildHeater(MB mb, PM m, bool broken)
        {
            Color32 glass = m == PM.HeaterTitan ? C("9aa3ad") : C("d8f0ff");
            float len = m == PM.HeaterTitan ? 0.28f : 0.24f;
            mb.Cylinder(Vector3.zero, len, 0.017f, 0.017f, 12, glass);
            mb.Sphere(Vector3.zero, 0.017f, glass, 6, 10);
            mb.Cylinder(new Vector3(0, len, 0), 0.05f, 0.02f, 0.02f, 12, m == PM.HeaterSmart ? C("ffffff") : C("222222"));
            if (!broken)
            {
                mb.Cylinder(new Vector3(0, 0.03f, 0), len * 0.7f, 0.01f, 0.01f, 8, m == PM.HeaterSmart ? G("40ff90")
                    : G("ff6a30"));
                mb.Sphere(new Vector3(0, len + 0.05f, 0), 0.008f, G(m == PM.HeaterSmart ? "40a0ff" : "ff2020"), 4, 6);
            }
            else mb.Cylinder(new Vector3(0, 0.03f, 0), len * 0.7f, 0.01f, 0.01f, 8, C("333333"));
            // suction cups
            mb.Sphere(new Vector3(0, 0.05f, 0.022f), new Vector3(0.012f, 0.012f, 0.006f), 4, 8, C("e0f0ff"));
            mb.Sphere(new Vector3(0, len - 0.05f, 0.022f), new Vector3(0.012f, 0.012f, 0.006f), 4, 8, C("e0f0ff"));
            // cable
            var cable = new List<Vector3> { new Vector3(0, len + 0.05f, 0), new Vector3(0, len + 0.12f, -0.02f),
                new Vector3(0, len + 0.1f, -0.12f) };
            mb.Tube(cable, new List<float> { 0.005f, 0.005f, 0.005f }, 5, C("1a1a1a"));
        }

        static void BuildLightBar(MB mb, PM m, bool broken)
        {
            // unit-length bar along X, scaled by tank width at runtime
            Color32 body = m == PM.LightReef ? C("1c1c22") : m == PM.LightSpectrum ? C("f2f2f2") : C("2c2c30");
            mb.RoundBox(new Vector3(0, 0.02f, 0), new Vector3(1f, 0.035f, 0.12f), 0.012f, body);
            Color32 led = broken ? C("333338")
                : (m == PM.LightReef ? G("6fb4ff") : m == PM.LightSpectrum ? G("fff2e0") : G("ffffff"));
            for (int i = 0; i < 14; i++)
            {
                float x = -0.45f + i * (0.9f / 13f);
                Color32 lc = led;
                if (!broken && m == PM.LightSpectrum && i % 3 == 1) lc = G("ff60a0");
                if (!broken && m == PM.LightReef && i % 2 == 1) lc = G("ffffff");
                if (broken && i % 4 == 0) lc = G("ffe0a0");
                mb.Box(new Vector3(x, 0.0f, 0), new Vector3(0.035f, 0.006f, 0.05f), lc);
            }
            // legs resting on the rim
            mb.Box(new Vector3(-0.47f, 0.0f, 0), new Vector3(0.03f, 0.02f, 0.16f), body);
            mb.Box(new Vector3(0.47f, 0.0f, 0), new Vector3(0.03f, 0.02f, 0.16f), body);
        }

        static void BuildAirPump(MB mb, PM m, bool broken, System.Random rng)
        {
            Color32 body = broken ? C("666a70") : (m == PM.AirPump ? C("3a7bd5") : C("eeeeee"));
            mb.RoundBox(new Vector3(0, 0.03f, 0), new Vector3(0.12f, 0.06f, 0.08f), 0.02f, body);
            mb.Sphere(new Vector3(0, 0.06f, 0), new Vector3(0.04f, 0.012f, 0.03f), 4, 8, Mats.Shade(body, 0.8f));
            for (int i = 0; i < 4; i++)
                mb.Cylinder(new Vector3(-0.045f + i * 0.03f, 0, 0.03f), 0.006f, 0.008f, 0.008f, 6, C("222222"));
            var tube = new List<Vector3> { new Vector3(0.06f, 0.03f, 0), new Vector3(0.12f, 0.05f, 0.02f),
                new Vector3(0.16f, 0.25f, 0.06f) };
            mb.Tube(tube, new List<float> { 0.005f, 0.005f, 0.005f }, 5, C("c8f0d0"));
            if (broken) Cracks(mb, new Vector3(0, 0.03f, 0.041f), rng);
        }

        static void BuildSkimmer(MB mb, bool broken)
        {
            Color32 body = broken ? C("555555") : C("101418");
            mb.Cylinder(Vector3.zero, 0.32f, 0.055f, 0.055f, 16, C("cfe8ff"));
            mb.Cylinder(new Vector3(0, 0.22f, 0), 0.1f, 0.06f, 0.06f, 16, broken ? C("4a3a2a") : C("8a6a3a"));
            mb.Cylinder(new Vector3(0, 0.32f, 0), 0.03f, 0.065f, 0.065f, 16, body);
            mb.RoundBox(new Vector3(0, 0.03f, 0.06f), new Vector3(0.08f, 0.06f, 0.05f), 0.01f, body);
        }

        /// <summary>Outdoor box filter for a garden pond. It stands on the coping behind the pond: +z is the water
        /// (its inner edge is ~0.16 m ahead, the surface ~0.08 m down). A spillway pours back into the pond and a ribbed
        /// hose dives in to the pump. The UV model adds a clarifier tube with a glowing window.</summary>
        static void PondFilter(MB mb, bool uv, bool broken, System.Random rng)
        {
            Color32 body = broken ? C("5e665a")
                : uv ? C("2f5f6a")
                : C("3f6b3a"), lid = broken ? C("4a5048") : uv ? C("23474f") : C("2c5030");
            Color32 black = C("1e2022"), hose = C("26282a");
            float w = uv ? 0.48f : 0.42f, h = uv ? 0.36f : 0.32f, d = 0.24f, zc = -0.04f;
            // the box, a bit narrower at the foot, on a plinth
            mb.RoundBox(new Vector3(0, 0.012f, zc), new Vector3(w * 0.92f, 0.024f, d * 0.9f), 0.008f, black, 2);
            mb.Push(new Vector3(0, 0.024f + h * 0.5f, zc));
            mb.RoundBox(Vector3.zero, new Vector3(w, h, d), 0.03f, body, 3);
            // moulded ribs on the sides and the back (the side you see from the lawn)
            for (int i = 0; i < 5; i++)
            {
                float x = -w * 0.36f + i * w * 0.18f;
                mb.RoundBox(new Vector3(x, -0.01f, -d * 0.5f - 0.004f), new Vector3(0.03f, h * 0.72f, 0.012f), 0.005f,
                    Mats.Shade(body, 0.85f), 1);
            }
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < 2; i++)
                    mb.RoundBox(new Vector3(sd * (w * 0.5f + 0.004f), -0.01f, -d * 0.2f + i * d * 0.4f),
                        new Vector3(0.012f, h * 0.72f, 0.03f), 0.005f, Mats.Shade(body, 0.85f), 1);
            mb.Pop();
            // the lid with a grip ridge and four latches
            float ly = 0.024f + h;
            mb.RoundBox(new Vector3(0, ly + 0.018f, zc), new Vector3(w + 0.03f, 0.036f, d + 0.03f), 0.014f, lid, 2);
            mb.RoundBox(new Vector3(0, ly + 0.044f, zc), new Vector3(w * 0.5f, 0.018f, 0.05f), 0.008f, Mats.Shade(lid, 1.2f), 2);
            for (int sd = -1; sd <= 1; sd += 2)
                for (int k = -1; k <= 1; k += 2)
                    mb.RoundBox(new Vector3(sd * (w * 0.5f + 0.018f), ly - 0.005f, zc + k * d * 0.28f), new Vector3(0.016f, 0.05f, 0.03f),
                        0.005f, black, 1);
            // label plate (glows on a working UV model)
            mb.Box(new Vector3(0, 0.024f + h * 0.62f, zc - d * 0.5f - 0.012f), new Vector3(w * 0.4f, 0.05f, 0.004f), broken ? C("6a5a40")
                : uv ? G("60e0ff")
                : C("e8e4d0"));
            // spillway: a wide lip that pours back over the coping into the pond
            float sy = 0.024f + h * 0.32f;
            mb.RoundBox(new Vector3(0, sy, zc + d * 0.5f + 0.02f), new Vector3(0.2f, 0.07f, 0.05f), 0.01f, Mats.Shade(body, 0.9f), 2);
            mb.Push(new Vector3(0, sy - 0.03f, zc + d * 0.5f + 0.13f), Quaternion.Euler(16, 0, 0));
            mb.Box(Vector3.zero, new Vector3(0.18f, 0.012f, 0.2f), Mats.Shade(body, 0.75f));
            mb.Box(new Vector3(-0.094f, 0.018f, 0), new Vector3(0.012f, 0.036f, 0.2f), Mats.Shade(body, 0.75f));
            mb.Box(new Vector3(0.094f, 0.018f, 0), new Vector3(0.012f, 0.036f, 0.2f), Mats.Shade(body, 0.75f));
            // a sheet of water
            if (!broken) mb.Box(new Vector3(0, 0.008f, 0.03f), new Vector3(0.16f, 0.004f, 0.16f), new Color32(150, 200, 210, 255));
            mb.Pop();
            // the ribbed hose from the pump in the pond, over the edge and into the side of the box
            var path = new List<Vector3> { new Vector3(-w * 0.5f - 0.01f, 0.1f, zc), new Vector3(-w * 0.5f - 0.05f, 0.09f, 0.06f),
                new Vector3(-w * 0.5f - 0.04f, 0.05f, 0.19f), new Vector3(-w * 0.5f - 0.03f, -0.04f, 0.25f),
                new Vector3(-w * 0.5f - 0.02f, -0.11f, 0.26f) };
            var rad = new List<float> { 0.022f, 0.022f, 0.022f, 0.022f, 0.022f };
            mb.Tube(path, rad, 8, hose);
            for (int i = 0; i < 9; i++)
            {
                float t = (i + 0.5f) / 9f;
                int a = Mathf.Min(path.Count - 2, (int)(t * (path.Count - 1)));
                float f = t * (path.Count - 1) - a;
                var p = Vector3.Lerp(path[a], path[a + 1], f);
                var dir = (path[a + 1] - path[a]).normalized;
                mb.Push(p, Quaternion.FromToRotation(Vector3.up, dir));
                mb.Torus(Vector3.zero, 0.022f, 0.005f, 10, 3, Mats.Shade(hose, 1.4f));
                mb.Pop();
            }
            mb.Cylinder(new Vector3(-w * 0.5f - 0.02f, -0.14f, 0.26f), 0.04f, 0.035f, 0.035f, 10, black); // the strainer basket on the pump
            if (uv)
            {
                // UV clarifier: a grey tube along the back, a little window glowing violet while it works
                mb.Push(new Vector3(0, 0.024f + h * 0.78f, zc - d * 0.5f - 0.05f), Quaternion.Euler(0, 0, 90));
                mb.Cylinder(new Vector3(0, -w * 0.42f, 0), w * 0.84f, 0.035f, 0.035f, 14, C("c8ccd0"));
                mb.Cylinder(new Vector3(0, -w * 0.46f, 0), 0.04f, 0.038f, 0.038f, 14, C("3a3e44"));
                mb.Cylinder(new Vector3(0, w * 0.42f, 0), 0.04f, 0.038f, 0.038f, 14, C("3a3e44"));
                mb.Pop();
                mb.Box(new Vector3(0, 0.024f + h * 0.78f, zc - d * 0.5f - 0.086f), new Vector3(0.08f, 0.018f, 0.004f), broken ? C("332a40")
                    : G("b070ff"));
                // its power cable, off to the lawn
                var cable = new List<Vector3> { new Vector3(w * 0.42f, 0.024f + h * 0.78f, zc - d * 0.5f - 0.05f),
                    new Vector3(w * 0.5f + 0.04f, 0.04f, zc - d * 0.5f - 0.06f),
                    new Vector3(w * 0.5f + 0.1f, 0.006f, zc - d * 0.5f - 0.02f) };
                mb.Tube(cable, new List<float> { 0.006f, 0.006f, 0.006f }, 5, black);
            }
            if (broken) Cracks(mb, new Vector3(0, 0.024f + h * 0.4f, zc - d * 0.5f - 0.002f), rng);
        }

        /// <summary>Weatherproof pond air pump on the coping (+z is the water): a louvred box under a rain hood, air
        /// lines over the edge to stones on the pond floor (two on the Aerator, four on the Koi Air Station).</summary>
        static void PondAirPump(MB mb, bool pro, bool broken, System.Random rng)
        {
            Color32 body = broken ? C("6a6e70")
                : pro ? C("e8e6de")
                : C("5a7a5a"), hood = broken ? C("55585a") : pro ? C("3a4a5a") : C("2e4430"), black = C("1e2022");
            float w = pro ? 0.3f : 0.22f, h = pro ? 0.16f : 0.13f, d = pro ? 0.2f : 0.16f, zc = -0.04f;
            for (int i = 0; i < 4; i++)
                mb.Cylinder(new Vector3((i % 2 == 0 ? -1 : 1) * w * 0.38f, 0, zc + (i < 2 ? -1 : 1) * d * 0.34f), 0.016f, 0.014f, 0.012f, 8,
                    black);
            mb.RoundBox(new Vector3(0, 0.016f + h * 0.5f, zc), new Vector3(w, h, d), 0.025f, body, 3);
            // louvres on both long sides
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < 4; i++)
                    mb.Box(new Vector3(0, 0.016f + h * (0.25f + i * 0.15f), zc + sd * (d * 0.5f + 0.002f)),
                        new Vector3(w * 0.6f, 0.01f, 0.006f), Mats.Shade(body, 0.7f));
            // the rain hood, sloped back from the pond
            mb.Push(new Vector3(0, 0.016f + h + 0.02f, zc - 0.01f), Quaternion.Euler(-8, 0, 0));
            mb.RoundBox(Vector3.zero, new Vector3(w + 0.05f, 0.022f, d + 0.06f), 0.01f, hood, 2);
            mb.Pop();
            // power lamp
            mb.Sphere(new Vector3(w * 0.32f, 0.016f + h * 0.7f, zc - d * 0.5f - 0.004f), 0.008f, broken ? C("402020") : G("40ff70"), 4, 6);
            // air lines: out of the pond side, over the coping lip and down into the water
            int n = pro ? 4 : 2;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * 0.045f;
                var path = new List<Vector3> { new Vector3(x, 0.016f + h * 0.35f, zc + d * 0.5f),
                    new Vector3(x * 1.3f, 0.016f + h * 0.4f, zc + d * 0.5f + 0.07f), new Vector3(x * 1.8f, 0.03f, 0.2f),
                    new Vector3(x * 2.2f, -0.06f, 0.24f), new Vector3(x * 2.4f, -0.12f, 0.25f) };
                mb.Tube(path, new List<float> { 0.006f, 0.006f, 0.006f, 0.006f, 0.006f }, 5, C("b8e0c8"));
                mb.Cylinder(new Vector3(x, 0.016f + h * 0.35f - 0.008f, zc + d * 0.5f - 0.004f), 0.016f, 0.009f, 0.009f, 6, black);
            }
            if (broken) Cracks(mb, new Vector3(0, 0.016f + h * 0.5f, zc - d * 0.5f - 0.002f), rng);
        }
    }
}
