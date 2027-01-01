using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The tanks of the cave a job can be about. Most of the time a window is a painted one: water that never gets dirty, fish on
    /// their rounds. When there is work to do behind it, a real tank stands in the hollow in the rock instead (its front glass in the
    /// window, its sides somewhere in the stone); the keepers' door beside it is the way in.</summary>
    public sealed partial class SeaCave
    {
        /// <summary>One of the nine, in the order of <see cref="Jobs.ParkTanks"/>.</summary>
        sealed class Bay
        {
            public string name;
            public TankSpec spec;
            /// <summary>The middle of its floor (plan coordinates), the way its front looks.</summary>
            public Vector3 at;
            public float yaw;
            /// <summary>Is there glass before this point of its front? (null = it is glass all round)</summary>
            public System.Func<Vector3, bool> glass;
            /// <summary>Before its door, and the way somebody looks who comes out of it.</summary>
            public Vector3 door;
            public float doorYaw;
            /// <summary>Its painted water: gone while the real tank stands there.</summary>
            public Nook room;
            public System.Func<Vector3, bool> painted;
            public string[] fish;
            public int fishN, decor;
        }

        readonly List<Bay> bays = new List<Bay>();

        /// <summary>The doors of the keepers, and with them the list of the tanks.</summary>
        IEnumerator Doors()
        {
            var r = new System.Random(77);
            TankSpec Spec(Vector3 size, int big, int bed, int shape = 0) => new TankSpec { size = size / big, big = big, frame = 0,
                stand = 0,
                standHeight = 0, substrate = bed, background = 0, shape = shape, water = Water.Salt, seed = 500 + bays.Count };

            // 0: behind the big window of the grotto
            var half = new Vector3(18.3f, 0, 7.95f);
            Bays("The Big Blue", Spec(new Vector3(half.x * 2f, 13.0f, half.z * 2f), 11, 4),
                GrottoAt + new Vector3(0, -1.5f, GrottoGlass + half.z), 180f, p => GrottoOpen(p - GrottoAt) < 0.1f, grotto,
                p => true, 22, 24, "Blue Tang", "Yellow Tang", "Emperor Angelfish", "Moorish Idol", "Clown Triggerfish");
            Door(grotto, new Vector3(13f, 1.2f, 3.4f), new Vector3(1f, 0, 0.32f), r);
            yield return null;

            // 1 .. 3 and 5 .. 8: the windows of the gallery
            var of = new Dictionary<string, (string name, int fish, int decor, string[] kinds)>
            {
                ["RAY LAGOON"] = ("Ray Lagoon", 8, 8, new[] { "Spotted Eagle Ray", "Bamboo Shark", "Blue Damselfish", "Pufferfish" }),
                ["CORAL WALL"] = ("Coral Wall", 12, 12, new[] { "Yellow Tang", "Blue Tang", "Moorish Idol", "Copperband Butterfly" }),
                ["TURTLE REEF"] = ("Turtle Reef", 10, 12, new[] { "Blue Tang", "Yellow Tang", "Flame Angelfish" }),
                ["CLOWNFISH CORNER"] = ("Clownfish Corner", 9, 9, new[] { "Clownfish", "Royal Gramma", "Yellow Tang" }),
                ["SEAHORSE GARDEN"] = ("Seahorse Garden", 9, 10, new[] { "Seahorse", "Leafy Seadragon", "Mandarin Dragonet" }),
                ["NEON NOOK"] = ("Neon Nook", 10, 9, new[] { "Banggai Cardinal", "Six-line Wrasse", "Coral Beauty" }),
                ["MORAY HOLES"] = ("Moray Holes", 7, 10, new[] { "Snowflake Moray", "Blue Ribbon Eel", "Firefish Goby" }),
            };
            foreach (var w in wins)
            {
                if (!of.TryGetValue(w.name ?? "", out var t)) continue;
                bool big = w.size.x > 7f;
                float hx = w.tankHalf.x + 0.35f, back = w.tankC.z + w.tankHalf.z + 0.3f;
                var win = w;
                Bays(t.name, Spec(new Vector3(hx * 2f, big ? 4.68f : 4.6f, back), big ? 5 : 4, big ? 4 : 5),
                    w.at + w.q * new Vector3(0, 0.05f, back * 0.5f), w.yaw + 180f, p =>
                    {
                        var q = win.In(p);
                        return win.open(q.x, q.y - win.cy) < 0.06f;
                    }, rooms[w.look], p => true, t.fish, t.decor, t.kinds);
                // (the lectern is on one side of the window: the door goes to whichever side has more wall)
                float best = -9f, side = -1f;
                foreach (float s in new[] { -1f, 1f })
                {
                    var c = w.at + w.q * new Vector3(s * (w.size.x * 0.5f + 1.15f), 0, -1.5f);
                    float free = s < 0 ? 0.7f : 0f;
                    float gap = 9f;
                    foreach (var o in wins)
                    {
                        if (o == w || (o.at - c).sqrMagnitude > 100f) continue;
                        var q = o.In(c);
                        if (Mathf.Abs(q.z) < 5f) gap = Mathf.Min(gap, Mathf.Abs(q.x) - o.size.x * 0.5f);
                    }
                    if (free + gap > best) (best, side) = (free + gap, s);
                }
                Door(rooms[w.look], new Vector3(side * (w.size.x * 0.5f + 1.1f), 1.2f, -3.2f - w.set), Vector3.forward, r);
                yield return null;
            }

            // 4: the kelp, glass all round
            const float R = 4.15f;
            Bays("Kelp Cathedral", Spec(new Vector3(R * 1.41421f, 11.8f, R * 1.41421f), 10, 4, TankShape.Round), DomeAt
                + new Vector3(0, 0.62f, 0),
                -112f, null, dome, p => true, 16, 14, "Green Chromis", "Flame Angelfish", "Yellow Tang", "Copperband Butterfly");
            Door(dome, Quaternion.Euler(0, 105f, 0) * new Vector3(0, 0, 6.6f) + Vector3.up * 1.2f, Quaternion.Euler(0, 105f, 0)
                * Vector3.forward, r);
            bays.Sort((a, b) => System.Array.IndexOf(Jobs.ParkTanks, a.name) - System.Array.IndexOf(Jobs.ParkTanks, b.name));
        }

        readonly Dictionary<int, Nook> rooms = new Dictionary<int, Nook>();

        void Bays(string name, TankSpec spec, Vector3 at, float yaw, System.Func<Vector3, bool> glass, Nook room, System.Func<Vector3, bool>
            painted, int fishN, int decor, params string[] fish) =>
            bays.Add(new Bay { name = name, spec = spec, at = at, yaw = yaw, glass = glass, room = room, painted = painted, fishN = fishN,
                decor = decor, fish = fish });

        /// <summary>A door in the rock for the last tank on the list: where a ray from `from` along `dir` meets the wall.</summary>
        void Door(Nook n, Vector3 from, Vector3 dir, System.Random r)
        {
            var bay = bays[bays.Count - 1];
            if (!n.Hit(from, dir, 9f, out _, out var nn)) Debug.LogError("[TF] cave: no wall for the door of " + bay.name);
            // (square on to the wall, as far out as its roundest boulder)
            nn.y = 0;
            if (nn.sqrMagnitude < 0.1f || Vector3.Dot(nn.normalized, dir.normalized) > -0.55f) nn = -dir;
            nn.y = 0;
            nn.Normalize();
            Vector3 side = new Vector3(nn.z, 0, -nn.x);
            float gap = 9f;
            foreach (float x in new[] { -0.62f, 0f, 0.62f })
                foreach (float y in new[] { -0.9f, -0.2f, 0.6f })
                    if (n.Hit(from + side * x + Vector3.up * y, -nn, 9f, out var h, out _))
                        gap = Mathf.Min(gap, Vector3.Dot(from - h, nn));
            if (gap > 8f) gap = 1.5f;
            var at = from - nn * gap;
            at.y = 0;
            float yaw = Mathf.Atan2(nn.x, nn.z) * Mathf.Rad2Deg;

            var mb = new MB { keepFlush = true };
            Color32 stone = Cc("a4967e"), steel = Cc("2f6f8c"), band = Cc("8fb4c4"), dark = Cc("1c2c36");
            // the frame: hewn blocks and a lintel, reaching back into the rock
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                    mb.RoundBox(new Vector3(s * 0.72f, 0.29f + i * 0.56f, -0.4f),
                        new Vector3(0.34f + Rn(r, 0f, 0.05f), 0.55f, 1.16f + Rn(r, 0f, 0.1f)),
                        0.05f, Mats.Shade(stone, Rn(r, 0.86f, 1.05f)), 1);
            mb.RoundBox(new Vector3(0, 2.42f, -0.4f), new Vector3(1.96f, 0.36f, 1.26f), 0.06f, Mats.Shade(stone, 1.03f), 1);
            // a steel door like on a ship
            mb.Box(new Vector3(0, 1.12f, -0.3f), new Vector3(1.14f, 2.24f, 0.5f), dark);
            mb.RoundBox(new Vector3(0, 1.12f, 0f), new Vector3(1.0f, 2.06f, 0.14f), 0.06f, steel, 2);
            foreach (float y in new[] { 0.3f, 1.94f }) mb.RoundBox(new Vector3(0, y, 0.07f), new Vector3(0.9f, 0.09f, 0.04f), 0.02f, band,
                1);
            mb.Push(new Vector3(0, 1.58f, 0.06f), Quaternion.Euler(90f, 0, 0));
            mb.Cylinder(Vector3.zero, 0.05f, 0.24f, 0.24f, 20, band);
            mb.Cylinder(new Vector3(0, 0.03f, 0), 0.035f, 0.185f, 0.185f, 20, Mats.Glow(Cc("8fe4ff")));
            mb.Pop();
            // its wheel
            var ring = new List<Vector3>();
            var thick = new List<float>();
            for (int i = 0; i <= 18; i++)
            {
                float a = i * Mathf.PI / 9f;
                ring.Add(new Vector3(Mathf.Cos(a) * 0.2f, 0.98f + Mathf.Sin(a) * 0.2f, 0.17f));
                thick.Add(0.021f);
            }
            mb.Tube(ring, thick, 6, Cc("e8a83a"));
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f + 0.4f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.2f;
                mb.Tube(new[] { new Vector3(0, 0.98f, 0.16f) - d, new Vector3(0, 0.98f, 0.16f) + d }, new[] { 0.014f, 0.014f }, 5,
                    Cc("e8a83a"));
            }
            mb.Tube(new[] { new Vector3(0, 0.98f, 0.04f), new Vector3(0, 0.98f, 0.18f) }, new[] { 0.035f, 0.035f }, 8, band);
            // a step, wet footprints of a diver's fins on it
            mb.RoundBox(new Vector3(0, 0.05f, 0.42f), new Vector3(1.5f, 0.14f, 0.66f), 0.04f, Mats.Shade(stone, 0.92f), 1);
            Put(n, "KeepersDoor", mb, at, yaw, null, false);
            Solid(n, at + nn * -0.3f + Vector3.up * 1.2f, new Vector3(1.7f, 2.6f, 0.9f), yaw);
            var q = Quaternion.Euler(0, yaw, 0);
            Board(n, "KEEPERS ONLY", at + q * new Vector3(0, 2.42f, 0.26f), q, new Vector2(1.5f, 0.26f), 0.17f);
            Lamp(n, at + q * new Vector3(0, 2.1f, 0.9f), new Color(0.6f, 0.9f, 1f), 3.6f, 1.5f);
            bay.door = n.P(at + nn * 0.95f);
            bay.doorYaw = Mathf.Atan2(n.Turned(nn).x, n.Turned(nn).z) * Mathf.Rad2Deg;
        }

        // ------------------------------------------------------------------ at work
        /// <summary>From the plan into the frame of a job (its origin is the gate too, but +z is the street), and back.</summary>
        public static Vector3 Site(Vector3 p) => new Vector3(-p.x, p.y, -p.z);

        /// <summary>The nine places for a tank, for the job's own list.</summary>
        public void Slots(LocInfo info)
        {
            foreach (var b in bays)
            {
                var bay = b;
                info.tankSlots.Add(new TankSlot
                {
                    spec = b.spec, pos = Site(b.at), yaw = Mathf.Repeat(b.yaw + 180f, 360f), title = b.name, decor = b.decor,
                        fishN = b.fishN,
                    fish = b.fish, rock = true, hatch = Site(b.door), hatchYaw = b.doorYaw + 180f,
                    glass = b.glass == null ? null : p => bay.glass(Site(p)), solid = p => cave.At(Site(p)) > -0.12f,
                });
            }
        }

        /// <summary>A real tank stands behind this window now: its painted water goes (and comes back with <see
        /// cref="Painted"/>).</summary>
        public void Real(string title)
        {
            foreach (var b in bays)
            {
                if (b.name != title) continue;
                foreach (Transform t in b.room.t)
                    if (t.name == "Pane" || t.name == "Haze" || t.name == Glazed) life.Hide(t.gameObject, true);
                // (its lamps shine on whatever lives in there now, too)
                foreach (var l in b.room.t.GetComponentsInChildren<Light>(true))
                    if (l.cullingMask == 1 << Layers.Wet) l.cullingMask = Lit;
            }
        }

        /// <summary>All the windows are painted ones again.</summary>
        public void Painted()
        {
            life.ShowAll();
            foreach (var b in bays)
                foreach (var l in b.room.t.GetComponentsInChildren<Light>(true)) if (l.cullingMask == Lit) l.cullingMask = 1 << Layers.Wet;
        }

        const int Lit = 1 << Layers.Wet | 1 << Layers.Fish | 1 << Layers.Prop | 1 << Layers.Glass | 1 << Layers.LocalPlayer | 1 << Layers.Player;

        const string Glazed = "Glazed";

        /// <summary>Keeps a diver out of the rock: the point moved so that there is room all round it (world space).</summary>
        public Vector3 Room(Vector3 world, float r = 0.5f)
        {
            var p = root.InverseTransformPoint(world);
            for (int i = 0; i < 2; i++)
            {
                float f = cave.At(p);
                if (f <= -r) break;
                p += cave.Normal(p) * Mathf.Min(f + r, 1.2f);
            }
            return root.TransformPoint(p);
        }

        /// <summary>How far inside the rock this point is, less than 0 = outside (world space).</summary>
        public float Rock(Vector3 world) => cave.At(root.InverseTransformPoint(world));

        /// <summary>A ray through the water against the rock (world space).</summary>
        public bool Ray(Vector3 o, Vector3 d, float far, out Vector3 p, out Vector3 n)
        {
            bool hit = cave.Hit(root.InverseTransformPoint(o), root.InverseTransformDirection(d), far, out p, out n);
            p = root.TransformPoint(p);
            n = root.TransformDirection(n);
            return hit;
        }
    }

    public static partial class Locations
    {
        // ====================================================================== 18 Sea Life Bay, in the mountain
        /// <summary>The cave itself stands in the town (<see cref="SeaCave"/>). The job adds its tanks, the van and the people.</summary>
        static void SeaLifeCave(Transform root, LocInfo info)
        {
            Lights(H("fff0d6"), 1.0f, new Vector3(46, 214, 0), H("7098c4"), H("4c5a54"), H("3a8ae0"), H("cdeeff"), H("5a6e7c"));
            info.van = new Vector3(-23f, 0, 24f);
            info.vanYaw = 90;
            if (Scenic) return;
            var cave = SeaCave.I;
            cave.Finish();
            cave.Painted();
            cave.Slots(info);
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(0, 0.09f, 17.5f), 180);
            info.trashPos = new Vector3(-12.6f, 0, 21.4f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            info.customerPos = new Vector3(3.4f, 0, 12.4f);
            info.customerYaw = 200;
            info.customerLook = 19;
            info.visitors = 5;
            info.visitSpots.AddRange(new[] { new Vector3(-6f, 0, 14f), new Vector3(5.4f, 0, 16f), new Vector3(-2.6f, 0, 9f),
                new Vector3(8.6f, 0, 12.6f), new Vector3(-9f, 0, 11.4f) });
            info.music = 4;
        }
    }
}
