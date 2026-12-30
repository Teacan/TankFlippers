using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The town's cars, modelled in Blender (Tools/blender/t_cars.py): 0 the Guppy (small), 1 the Barracuda (saloon), 2 the
    /// Mudskipper
    /// (pickup), 3 the Whale (bus). Their paint is a key colour that is swapped here; some carry something: a taxi sign, a cone,
    /// surfboards.
    /// Origin on the ground, front +z.</summary>
    public static class CarArt
    {
        public enum Extra : byte { None, Taxi, Police, Cone, Boards, Luggage, Load }

        class Kind
        {
            public string body, wheel;
            /// <summary>Radius of the wheels, half their track, the two axles, and where something on the roof (or in the bed)
            /// stands.</summary>
            public float r, track, front, back, len, hgt;
            public Vector3 roof;
        }

        // (the same numbers as in t_cars.py)
        static readonly Kind[] Kinds =
        {
            new Kind { body = "TCarHatch", wheel = "TWheelCar", r = 0.35f, track = 0.7f, front = 1.08f, back = -1.06f, len = 3.7f,
                hgt = 1.66f,
                roof = new Vector3(0, 1.655f, -0.42f) },
            new Kind { body = "TCarSedan", wheel = "TWheelCar", r = 0.335f, track = 0.76f, front = 1.36f, back = -1.32f, len = 4.4f,
                hgt = 1.56f,
                roof = new Vector3(0, 1.55f, -0.34f) },
            new Kind { body = "TCarPickup", wheel = "TWheelTruck", r = 0.42f, track = 0.8f, front = 1.52f, back = -1.42f, len = 5f,
                hgt = 1.8f,
                roof = new Vector3(0, 0.75f, -1.45f) },
            new Kind { body = "TCarVan", wheel = "TWheelCar", r = 0.35f, track = 0.77f, front = 1.38f, back = -1.3f, len = 4.6f,
                hgt = 1.95f,
                roof = new Vector3(0, 1.955f, -0.2f) },
        };

        static readonly string[] Extras = { null, "TRoofTaxi", "TRoofLights", "TRoofCone", "TRoofBoards", "TRoofLuggage", "TBedLoad" };
        static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();
        static readonly Color32 White = new Color32(255, 255, 255, 255), Cream = Mats.C32("f6efdf");

        public static float Length(int style) => Kinds[style].len;
        public static float Height(int style) => Kinds[style].hgt;
        public static float WheelR(int style) => Kinds[style].r;
        public static Mesh Wheel(int style) => BlendArt.Mesh(Kinds[style].wheel);

        /// <summary>Where wheel i (0-3, the first two steer) sits.</summary>
        public static Vector3 WheelAt(int style, int i)
        {
            var k = Kinds[style];
            return new Vector3(i % 2 == 0 ? k.track : -k.track, k.r, i < 2 ? k.front : k.back);
        }

        /// <summary>What a car of this style and colour (an index into TownArt.CarColors) is: the same on every PC, without a
        /// die.</summary>
        static Extra ExtraOf(int style, int col)
        {
            switch (style)
            {
                case 0: return col == 5 || col == 0 ? Extra.Luggage : Extra.None;
                case 1: return col == 2 ? Extra.Taxi : col == 4 ? Extra.Police : Extra.None;
                case 2: return col % 2 == 1 ? Extra.Load : Extra.None;
                default: return col == 11 ? Extra.Cone : col == 6 || col == 8 || col == 1 ? Extra.Boards : Extra.None;
            }
        }

        static Color32 Second(int style, int col)
        {
            var c = TownArt.CarColors[col];
            if (style == 3) return col == 3 ? Mats.C32("4aa6bc") : Cream;
            if (style == 1) return col == 4 ? Mats.C32("f4f6f8") : col == 7 || col == 10 ? Cream : c;
            return style == 0 && (col == 1 || col == 0 || col == 5 || col == 8 || col == 11) ? Cream : c;
        }

        /// <summary>A car without its wheels (traffic: they roll).</summary>
        public static Mesh Body(int style, int col) => Make(style, TownArt.CarColors[col], Second(style, col), ExtraOf(style, col), false);
        /// <summary>A parked car.</summary>
        public static Mesh Full(int style, int col) => Make(style, TownArt.CarColors[col], Second(style, col), ExtraOf(style, col), true);
        /// <summary>A parked car in a colour of its own.</summary>
        public static Mesh Full(int style, Color32 paint, Extra extra = Extra.None) =>
            Make(style, paint, style == 3 ? Cream : paint, extra, true);

        static Mesh Make(int style, Color32 paint, Color32 second, Extra extra, bool wheels)
        {
            string key = "car" + style + (wheels ? "w" : "b") + (int)extra + ColorUtility.ToHtmlStringRGB(paint)
                + ColorUtility.ToHtmlStringRGB(second);
            if (made.TryGetValue(key, out var m) && m != null) return m;
            var k = Kinds[style];
            var mb = new MB();
            mb.AppendKept(BlendArt.Mesh(k.body), Matrix4x4.identity, White);
            var lights = wheels ? null : Lights(mb, k.len);
            Paint(mb.C, BlendArt.Lin(paint), BlendArt.Lin(second));
            if (lights != null) foreach (int i in lights) mb.C[i] = Mats.NightGlow(mb.C[i]);
            if (extra != Extra.None) mb.AppendKept(BlendArt.Mesh(Extras[(int)extra]), Matrix4x4.Translate(k.roof), White);
            for (int i = 0; i < 4 && wheels; i++)
                mb.AppendKept(BlendArt.Mesh(k.wheel), Matrix4x4.TRS(WheelAt(style, i), Quaternion.Euler(i * 50, 0, 0), Vector3.one * k.r),
                    White);
            return made[key] = mb.ToMesh(key);
        }

        /// <summary>The lenses of the headlights and the tail lights (before the paint goes on: a red car is not one big lamp). Cars on
        /// the road switch them on in the dark; parked ones stay dark.</summary>
        static List<int> Lights(MB mb, float len)
        {
            var on = new List<int>();
            for (int i = 0; i < mb.C.Count; i++)
            {
                var c = mb.C[i];
                float z = mb.V[i].z;
                bool head = z > len * 0.36f && c.a < 230 && c.r > 150 && c.g > 120, tail = z < -len * 0.36f && c.r > 90 && c.g < c.r * 0.4f && c.b < c.r * 0.4f;
                if (head || tail) on.Add(i);
            }
            return on;
        }

        /// <summary>Magenta becomes the paint, cyan the second colour (darker shades of them stay darker shades).</summary>
        static void Paint(List<Color32> c, Color32 a, Color32 b)
        {
            for (int i = 0; i < c.Count; i++)
            {
                var p = c[i];
                if (p.g <= 2 && p.r > 8 && Mathf.Abs(p.r - p.b) <= 3) c[i] = Shade(a, p.r, p.a);
                else if (p.r <= 2 && p.g > 8 && Mathf.Abs(p.g - p.b) <= 3) c[i] = Shade(b, p.g, p.a);
            }
        }

        static Color32 Shade(Color32 c, byte k, byte a) => new Color32((byte)(c.r * k / 255), (byte)(c.g * k / 255), (byte)(c.b * k / 255),
            a);

        /// <summary>Stands one somewhere (without a collider).</summary>
        public static GameObject Park(Transform root, Mesh car, Vector3 pos, Quaternion rot)
        {
            var go = Mats.MakeObj("ParkedCar", car, Mats.Vertex, root);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            return go;
        }
    }
}
