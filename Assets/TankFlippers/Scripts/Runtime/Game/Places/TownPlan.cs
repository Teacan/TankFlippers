using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The map of the town, as numbers (town space, metres; the shop's front door is at 0, 0): where the streets run and how high
    /// they lie, the big lots, the job sites, the coast and the edge of the settled land. Everything else follows from it.
    ///  * the core: a flat grid of streets round the shop, down to the harbour in the south;
    ///  * three suburbs with winding streets: Hillcrest on a low rise in the north, Willowbrook in the west, Coral Cove by the sea in the
    ///    south-west;
    ///  * country roads between them; the zoo far out in the east, the Sea Life in its own mountain on the coast.</summary>
    public static partial class Locations
    {
        public const float StreetZ = 16.5f, StreetHalf = RoadNet.Half, LaneOff = RoadNet.LaneOff;
        /// <summary>The grid of the core: its avenues (x) and streets (z), Harbour Road, the coast road, the first street of Hillcrest, the
        /// roundabout on Main Street.</summary>
        public const float AveW = -124f, Ave1 = -30f, Ave2 = 25f, Ave3 = 80f, AveE = 188f, SouthZ = -46f, NorthZ = 86f, HarbourZ = -132f,
            CoastZ = -352f, UpZ = 212f, RoundR = 11f;
        /// <summary>How high the coast road, the quay and the sea lie.</summary>
        public const float HCoast = -2f, HHarbour = -0.8f, SeaY = -3.4f;

        // L: traffic lights, R: a roundabout, C: a dead end with a circle to turn in
        static readonly (string name, float x, float z, float h, char kind)[] PlanNodes =
        {
            ("mW", AveW, StreetZ, 0, 'L'), ("m1", Ave1, StreetZ, 0, 'L'), ("m2", Ave2, StreetZ, 0, 'L'), ("m3", Ave3, StreetZ, 0, 'R'),
            ("mE", AveE, StreetZ, 0, 'L'),
            ("sW", -92, SouthZ, 0, ' '), ("s1", Ave1, SouthZ, 0, 'L'), ("s2", Ave2, SouthZ, 0, ' '), ("s3", Ave3, SouthZ, 0, 'L'),
            ("sE", 150, SouthZ, 0, ' '),
            ("n1", Ave1, NorthZ, 0.3f, ' '), ("n2", Ave2, NorthZ, 0.4f, 'L'), ("n3", Ave3, NorthZ, 0.3f, ' '),
            ("kW", AveW, 52, 0, ' '), ("k1", Ave1, 52, 0, ' '), ("k3", Ave3, 54, 0, ' '), ("kE", AveE, 54, 0, ' '),
            ("hW", -92, HarbourZ, HHarbour, ' '), ("hA", Ave1, HarbourZ, HHarbour, 'L'), ("hB", Ave3, HarbourZ, HHarbour, 'L'),
            // Hillcrest
            ("u0", 20, UpZ, 4.4f, ' '), ("uL", -84, 252, 5.2f, ' '), ("uR", 134, 252, 5.4f, ' '), ("uT", 96, 292, 6.2f, ' '),
            ("uC", 108, 346, 6.6f, 'C'),
            // Willowbrook
            ("wA", -262, 34, 2.2f, ' '), ("wM", -330, 34, 2.2f, ' '), ("wB", -404, 34, 2.2f, ' '), ("wN", -268, 112, 2.8f, ' '),
            ("wT", -346, 122, 3.2f, ' '), ("wC", -352, 178, 3.5f, 'C'), ("wS", -322, -30, 2.1f, 'C'),
            // Coral Cove
            ("c2", -252, CoastZ, HCoast, ' '), ("p2", -346, -250, -1.2f, ' '), ("p3", -292, -254, -1.3f, ' '),
                ("pC", -288, -196, -0.9f, 'C'),
            // out at the zoo
            ("zA", 284, StreetZ, 1, ' '), ("zE", 464, StreetZ, 1.4f, 'C'),
        };

        /// <summary>The roads: from, to, name, the corners between (x, z and how wide the bend is). A name with a * is a country road:
        /// nobody lives there.</summary>
        static readonly (string a, string b, string name, float[] via)[] PlanRoads =
        {
            ("mW", "m1", "Main Street", null), ("m1", "m2", "Main Street", null), ("m2", "m3", "Main Street", null),
            ("m3", "mE", "Main Street", null),
            ("mW", "kW", "West Avenue", null), ("kW", "n1", "West Avenue", new[] { AveW, NorthZ, 24f }),
            ("m1", "k1", "First Avenue", null), ("k1", "n1", "First Avenue", null), ("m1", "s1", "First Avenue", null),
            ("m2", "s2", "Second Avenue", null), ("m2", "n2", "Second Avenue", null),
            ("m3", "k3", "Third Avenue", null), ("k3", "n3", "Third Avenue", null), ("m3", "s3", "Third Avenue", null),
            ("mE", "kE", "East Avenue", null), ("kE", "n3", "East Avenue", new[] { AveE, NorthZ, 24f }),
            ("kW", "k1", "Market Street", null), ("k3", "kE", "Market Street", null),
            ("mW", "sW", "West Avenue", new[] { AveW, SouthZ, 22f }), ("sW", "s1", "South Street", null),
            ("s1", "s2", "South Street", null), ("s2", "s3", "South Street", null), ("s3", "sE", "South Street", null),
            ("sE", "mE", "East Avenue", new[] { AveE, SouthZ, 24f }),
            ("n1", "n2", "North Street", null), ("n2", "n3", "North Street", null),
            ("sW", "hW", "Dock Lane", null), ("s1", "hA", "First Avenue", null), ("s3", "hB", "Third Avenue", null),
            ("sE", "hB", "Cannery Row", new[] { 150f, HarbourZ, 24f }), ("hW", "hA", "Harbour Road", null),
            ("hA", "hB", "Harbour Road", null),
            // across the country
            ("n2", "u0", "*Hill Road", new[] { 25f, 128f, 44f, -8f, 158f, 40f, 20f, 184f, 40f }),
            ("mW", "wA", "*Willow Road", new[] { -166f, StreetZ, 46f, -206f, 40f, 46f, -236f, 34f, 46f }),
            ("mE", "zA", "*Zoo Road", new[] { 216f, StreetZ, 40f, 236f, 4f, 40f, 258f, StreetZ, 40f }), ("zA", "zE", "*Zoo Road", null),
            ("zA", "uR", "*Ridge Road", new[] { 284f, 150f, 90f, 232f, 252f, 70f }),
            ("uL", "wN", "*Ridge Road", new[] { -150f, 252f, 70f, -214f, 226f, 60f, -232f, 142f, 60f }),
            ("wB", "p2", "*Orchard Road", new[] { -436f, 34f, 30f, -428f, -60f, 90f, -392f, -150f, 90f, -346f, -204f, 44f }),
            ("hW", "c2", "Coast Road*", new[] { -104f, -170f, 60f, -66f, -238f, 60f, -66f, CoastZ, 40f }),
            // Hillcrest
            ("u0", "uL", "Hillcrest", new[] { -60f, UpZ, 34f, -84f, 226f, 34f }),
            ("u0", "uR", "Hillcrest", new[] { 110f, UpZ, 34f, 134f, 226f, 34f }),
            ("uL", "uT", "Upper Hillcrest", new[] { -84f, 292f, 34f }), ("uT", "uR", "Upper Hillcrest", new[] { 134f, 292f, 34f }),
            ("uT", "uC", "Hilltop Close", new[] { 96f, 316f, 24f, 108f, 326f, 24f }),
            // Willowbrook
            ("wA", "wM", "Willow Lane", null), ("wM", "wB", "Willow Lane", null), ("wA", "wN", "Brook Street", new[] { -250f, 70f, 40f }),
            ("wN", "wT", "Brook Street", new[] { -296f, 106f, 60f }),
            ("wT", "wB", "Brook Street", new[] { -396f, 122f, 34f, -416f, 74f, 40f }), ("wT", "wC", "Heron Close", null),
            ("wM", "wS", "Mill Close", new[] { -330f, 4f, 30f, -322f, -14f, 30f }),
            // Coral Cove
            ("c2", "p3", "Cove Street", new[] { -252f, -318f, 30f, -242f, -296f, 30f, -252f, -262f, 22f }),
                ("p3", "p2", "Cove Street", null),
            ("p2", "c2", "Coast Road", new[] { -396f, -250f, 40f, -396f, CoastZ, 34f }), ("p3", "pC", "Shell Close", null),
        };

        /// <summary>Roads that are level in front of the lots along them: they only climb or fall between these two points (metres from
        /// their first end; less than 0: from their other end).</summary>
        static readonly (string a, string b, float from, float to)[] PlanSlopes =
        {
            ("u0", "uL", 78, -14), ("u0", "uR", 84, -14), ("uL", "uT", 14, 52), ("p2", "c2", 14, 150), ("zA", "zE", 14, 48),
        };

        // ------------------------------------------------------------------ where the land ends
        /// <summary>The sea (its shoreline from west to east, then round the open water).</summary>
        static readonly Vector2[] SeaPoly =
        {
            new Vector2(-900, -392), new Vector2(-430, -388), new Vector2(-380, -377), new Vector2(-276, -373), new Vector2(-262, -388),
            new Vector2(-236, -391), new Vector2(-204, -388), new Vector2(-190, -374), new Vector2(-90, -373), new Vector2(-56, -368),
            new Vector2(-42, -350), new Vector2(-40, -300), new Vector2(-42, -240), new Vector2(-54, -195), new Vector2(-62, -174),
            new Vector2(-59, -160), new Vector2(160, -160), new Vector2(200, -156), new Vector2(236, -166), new Vector2(300, -150),
            new Vector2(380, -118), new Vector2(450, -112), new Vector2(560, -140), new Vector2(900, -150), new Vector2(900, -900),
            new Vector2(-900, -900),
        };

        /// <summary>The settled land (and the sea in front of it): the hills begin where it ends.</summary>
        static readonly Vector2[] LandPoly =
        {
            new Vector2(-425, -330), new Vector2(-450, -200), new Vector2(-452, 40), new Vector2(-444, 140), new Vector2(-384, 220),
            new Vector2(-150, 280), new Vector2(-90, 338), new Vector2(-34, 352), new Vector2(-24, 398), new Vector2(38, 398),
            new Vector2(52, 366), new Vector2(150, 366), new Vector2(166, 320), new Vector2(260, 270), new Vector2(330, 210),
            new Vector2(484, 206), new Vector2(494, 0), new Vector2(474, -60), new Vector2(474, -900), new Vector2(-405, -900),
        };

        /// <summary>The quay of the harbour, its piers (x; they reach out to PierZ), and the two at Coral Cove.</summary>
        static readonly Rect QuayRect = MM(-58f, -160.4f, 158f, HarbourZ - RoadNet.Clear);
        static readonly float[] PierX = { -44f, -12f, 20f, 52f, 84f, 116f, 148f };
        const float PierZ = -192f;

        /// <summary>The breeding station on the beach: its yard between the coast road and the water.</summary>
        static readonly Rect StationRect = MM(-255f, -380f, -211f, CoastZ - RoadNet.Clear);

        /// <summary>Fields: middle, size, how far they are turned.</summary>
        static readonly (float x, float z, float w, float d, float yaw)[] FieldTab =
        {
            (-206, -40, 64, 46, 8), (-206, -94, 60, 44, 8), (-268, -110, 50, 40, 4), (246, -50, 58, 44, -6), (310, -46, 54, 40, -6),
            (238, 78, 44, 54, 0),
        };

        // ------------------------------------------------------------------ the job sites
        // yaw 180: the house is north of the road (its front faces -z); yaw 0: south of it, facing +z
        static readonly SiteDef[] SiteTable =
        {
            // downtown: the dorm, the dentist, the Pembertons on South Street; the oceanarium and the sushi place by the harbour
            new SiteDef(2, -2f, SouthZ, 0), new SiteDef(3, 50f, SouthZ, 0), new SiteDef(4, 115f, SouthZ, 0),
            new SiteDef(9, 22f, HarbourZ, 180), new SiteDef(5, 104.12f, HarbourZ, 180),
            // Hillcrest: the lab, the koi garden, the villa, the manor
            new SiteDef(7, -34f, UpZ, 180), new SiteDef(13, 78f, UpZ, 180), new SiteDef(6, -22f, 292f, 180),
                new SiteDef(16, 44f, 292f, 180, 17.5f),
            // Willowbrook: Edna, a pond garden, the fish farm
            new SiteDef(1, -296f, 34f, 0), new SiteDef(12, -300f, 34f, 180), new SiteDef(8, -372f, 34f, 0),
            // the coast road: the lighthouse, the water park, the mountain of the Sea Life
            new SiteDef(10, -344f, CoastZ, 180), new SiteDef(11, -296f, CoastZ, 180), new SiteDef(18, -150f, CoastZ, 180, 58f),
            // far out in the east: the zoo
            new SiteDef(17, 394f, StreetZ, 180, 60f),
        };

        // ------------------------------------------------------------------ the streets
        static RoadNet BuildNet()
        {
            var n = new RoadNet();
            var ix = new Dictionary<string, int>();
            foreach (var (name, x, z, h, kind) in PlanNodes)
                ix[name] = n.AddNode(new Vector3(x, h, z), kind == 'L', kind == 'R' ? RoundR : kind == 'C' ? RoadNet.EndR : 0f);
            foreach (var (a, b, name, via) in PlanRoads)
            {
                int i = ix[a], j = ix[b];
                bool country = name.IndexOf('*') >= 0, town = !country && n.nodes[i].p.z < 100f && n.nodes[i].p.x > -200f;
                int e = n.AddEdge(i, j, Bends(n.nodes[i].p, via, n.nodes[j].p), country ? 12f : town ? 8.5f : 7.5f);
                n.edges[e].name = name.Replace("*", "");
                n.edges[e].country = country;
            }
            for (int i = 0; i < n.edges.Count; i++) n.Grade(i);
            foreach (var (a, b, from, to) in PlanSlopes)
                for (int i = 0; i < n.edges.Count; i++)
                    if (n.edges[i].a == ix[a] && n.edges[i].b == ix[b]) n.Grade(i, from, to);
            return n;
        }

        /// <summary>The points of a road between its ends: every corner rounded to its own radius (less where there is no room).</summary>
        static List<Vector3> Bends(Vector3 from, float[] via, Vector3 to)
        {
            var l = new List<Vector3>();
            if (via == null) return l;
            var p = new List<Vector3> { new Vector3(from.x, 0, from.z) };
            for (int i = 0; i < via.Length; i += 3) p.Add(new Vector3(via[i], 0, via[i + 1]));
            p.Add(new Vector3(to.x, 0, to.z));
            for (int i = 1; i + 1 < p.Count; i++)
            {
                Vector3 u = p[i - 1] - p[i], v = p[i + 1] - p[i];
                float lu = u.magnitude, lv = v.magnitude, r = via[(i - 1) * 3 + 2], half = Vector3.Angle(u, v) * Mathf.Deg2Rad * 0.5f;
                u /= lu;
                v /= lv;
                if (half > Mathf.PI * 0.5f - 0.01f) { l.Add(p[i]); continue; }
                // (between two corners each has half the way; the level ends at the junctions stay straight)
                float t = r / Mathf.Tan(half), room = Mathf.Min(i == 1 ? lu - 12f : lu * 0.5f, i + 2 == p.Count ? lv - 12f : lv * 0.5f);
                float k = Mathf.Min(1f, room * 0.99f / t);
                t *= k;
                r *= k;
                Vector3 c = p[i] + (u + v).normalized * (r / Mathf.Sin(half)), a = p[i] + u * t - c, b = p[i] + v * t - c;
                float turn = Vector3.SignedAngle(a, b, Vector3.up);
                int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(turn) * Mathf.Deg2Rad * r / 2.5f));
                for (int j = 0; j <= n; j++) l.Add(c + Quaternion.Euler(0, turn * j / n, 0) * a);
            }
            return l;
        }
    }
}
