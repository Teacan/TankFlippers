using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The area at the end of the cart lanes: beside the Rainforest House (aquariums, Venues.ZooHouse) the adobe Terrarium House
    /// and the glass Vivarium Dome, each with the tanks its jobs are about. The tanks of the other two are clean and full of life
    /// (WorldZoo.cs).</summary>
    public static partial class Locations
    {
        static readonly Vector3 DomeC = new Vector3(-28f, 0, 0);
        const float DomeR = 7.3f, SandX = 28f;

        static TankSlot HomeSlot(int home, Vector3 size, float standH, Vector3 pos, float yaw, int seed, bool extra = false,
            int biome = -1) => new TankSlot
        {
            home = home, extra = extra, biome = biome, pos = pos, yaw = yaw,
            spec = new TankSpec { size = size, frame = home == 1 ? 1 : 0, stand = 4, standHeight = standH, substrate = 1, background = 1,
                seed = seed }
        };

        /// <summary>Both houses with their tank places, and what tells the crew which one is today's.</summary>
        static void ZooHomes(Transform root, LocInfo info, System.Random rng)
        {
            var r = new System.Random(rng.Next());
            var zv = root.GetComponent<ZooView>();
            TerrariumHouse(root, info, r);
            VivariumDome(root, info, r, zv);
            info.homes = new[]
            {
                new ZooHome { name = "Rainforest House", door = new Vector3(0, 0, 11.6f), client = new Vector3(9f, 0, 7.9f),
                    clientYaw = 180 },
                new ZooHome { name = "Terrarium House", door = new Vector3(SandX, 0, 9.6f), client = new Vector3(32.6f, 0, 5.6f),
                    clientYaw = 200 },
                new ZooHome { name = "Vivarium Dome", door = new Vector3(DomeC.x, 0, 9.6f), client = new Vector3(-25.2f, 0, 4.3f),
                    clientYaw = 200 }
            };
            for (int i = 0; i < 3; i++)
                zv.Today(i, info.homes[i].name, info.homes[i].door,
                    CrewBoard(root, info.homes[i].door + new Vector3(i == 0 ? 2.8f : 2.3f, 0.03f, i == 0 ? -0.4f : -0.2f)));
        }

        /// <summary>The board in front of the house where the crew works today.</summary>
        static GameObject CrewBoard(Transform root, Vector3 at)
        {
            var mb = new MB();
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Push(new Vector3(0, 0.56f, s * 0.2f), Quaternion.Euler(-s * 15f, 0, 0));
                mb.RoundBox(Vector3.zero, new Vector3(0.92f, 1.16f, 0.05f), 0.02f, C("f2c12e"), 1);
                mb.Box(new Vector3(0, 0, s * 0.028f), new Vector3(0.82f, 1.06f, 0.014f), C("2a3440"));
                mb.Pop();
            }
            var go = EnvArt.Obj("CrewBoard", mb, root, at, -12f, false);
            foreach (var s in new[] { -1f, 1f })
            {
                var f = new GameObject("Face").transform;
                f.SetParent(go.transform, false);
                f.localPosition = new Vector3(0, 0.56f, s * 0.2f);
                f.localRotation = Quaternion.Euler(0, s > 0 ? 0 : 180f, 0) * Quaternion.Euler(-15f, 0, 0);
                Label(f, "CREW\nAT WORK", new Vector3(0, 0.2f, 0.045f), 0, 0.17f, H("ffd860"));
                Label(f, "Please don't feed\nthe cleaners.", new Vector3(0, -0.27f, 0.045f), 0, 0.075f, H("f4f8ec"));
            }
            return go;
        }

        /// <summary>A round thing people walk round: four boxes turned against each other.</summary>
        static void RoundCol(Transform root, Vector3 c, float r, float h)
        {
            var go = ZCols(root, "RoundCol");
            for (int i = 0; i < 4; i++)
            {
                var k = new GameObject("c");
                k.transform.SetParent(go.transform, false);
                k.transform.localPosition = c;
                k.transform.localRotation = Quaternion.Euler(0, i * 45f, 0);
                var bc = k.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, h * 0.5f, 0);
                bc.size = new Vector3(r * 1.94f, h, r * 0.82f);
            }
        }

        // ================================================================== the Terrarium House
        static void TerrariumHouse(Transform root, LocInfo info, System.Random r)
        {
            const float X0 = SandX - 7f, X1 = SandX + 7f, Z0 = -8f, Z1 = 8f, Hh = 4.6f;
            var st = new RoomStyle { wallA = H("cf9558"), wallB = H("be8248"), wallPattern = 5, floorA = H("d8b078"), floorB = H("c49a62"),
                floorType = 1, height = Hh, trim = H("7a4a2c"), wainscot = 0, ceiling = H("8a5e3c") };
            st.ext = new ExtStyle { wall = 2, wallC = H("dca06a"), trim = H("8a5532"), roof = 1, roofC = H("b87a4a"), door = H("1f9a94"),
                plinth = H("b07850"), parapet = 0.8f, number = "72" };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1), st, new List<Vector4> { new Vector4(0, 0, 2.8f, 2.9f) },
                new List<Vector4> { new Vector4(0, -4.6f, 1.8f, 1.8f), new Vector4(0, 4.6f, 1.8f, 1.8f), new Vector4(2, 5.0f, 1.8f, 1.6f),
                    new Vector4(3, -5.0f, 1.8f, 1.6f) });
            FacadeSign(root, "TERRARIUM HOUSE", new Vector3(SandX, 3.72f, Z1 + 0.22f), new Vector2(6.6f, 0.86f), C("1f7a78"), C("e8b04a"),
                H("fff0c8"), 0.58f);
            AdobeFront(root, X0, X1, Z0, Z1, Hh);
            info.tankSlots.Add(HomeSlot(1, new Vector3(3.2f, 1.5f, 1.2f), 0.6f, new Vector3(SandX, 0, Z0 + 0.8f), 0, r.Next(), false,
                (int)Biome.Desert));
            info.tankSlots.Add(HomeSlot(1, new Vector3(2.6f, 1.2f, 0.95f), 0.7f, new Vector3(X0 + 0.68f, 0, -1.6f), 90, r.Next(), false,
                (int)Biome.Rainforest));
            info.tankSlots.Add(HomeSlot(1, new Vector3(2.6f, 1.2f, 0.95f), 0.7f, new Vector3(X1 - 0.68f, 0, 1.4f), -90, r.Next(), false,
                (int)Biome.Woodland));
            info.tankSlots.Add(HomeSlot(1, new Vector3(1.4f, 1.8f, 1.0f), 0.5f, new Vector3(X0 + 2.5f, 0, Z0 + 0.7f), 0, r.Next(), false,
                (int)Biome.Rainforest));
            Label(root, "DRAGONS' DEN", new Vector3(SandX, 3.1f, Z0 + 0.08f), 0, 0.36f, H("fff0c8"));
            Label(root, "TREETOPS", new Vector3(X0 + 2.5f, 3.1f, Z0 + 0.08f), 0, 0.24f, H("fff0c8"));
            Label(root, "RAIN DANCERS", new Vector3(X0 + 0.08f, 2.75f, -1.6f), 90, 0.26f, H("fff0c8"));
            Label(root, "NIGHT SHIFT", new Vector3(X1 - 0.08f, 2.75f, 1.4f), -90, 0.26f, H("fff0c8"));
            Plate(root, "PLEASE DON'T TAP.\nTHEY TAP BACK.", new Vector3(X0 + 4.35f, 1.7f, Z0 + 0.012f), 0, new Vector2(1.3f, 0.42f),
                C("1f7a78"), H("fff0c8"), 0.115f);
            Plate(root, "THE STICK\nIS AN ANIMAL.", new Vector3(X1 - 0.012f, 1.7f, -1.4f), -90, new Vector2(1.2f, 0.42f), C("1f7a78"),
                H("fff0c8"), 0.115f);
            DesertIsland(root, r, new Vector3(SandX, 0, 1.2f));
            // rocks in the corners, as if the house had been built round them
            var mb = new MB();
            Color32 red = C("c07a4a");
            foreach (var (x, z, sx, sy, sz) in new[] { (X1 - 0.8f, Z0 + 0.7f, 1.3f, 1.7f, 1.0f), (X1 - 2.3f, Z0 + 0.5f, 0.9f, 1.0f, 0.7f),
                (X1 - 0.5f, Z0 + 2.2f, 0.7f, 1.0f, 0.9f),
                (X0 + 0.5f, Z1 - 0.6f, 0.9f, 1.2f, 0.7f), (X1 - 0.5f, Z1 - 0.6f, 0.8f, 0.9f, 0.7f), (X0 + 0.4f, 0.9f, 0.5f, 0.7f, 0.6f),
                (X1 - 0.4f, 3.9f, 0.5f, 0.6f, 0.6f),
                (X0 + 0.4f, -4.2f, 0.5f, 0.6f, 0.6f) })
                Boulder(mb, new Vector3(x, sy * 0.35f, z), new Vector3(sx, sy, sz), r, Mats.Shade(red, 0.9f + 0.2f * (float)r.NextDouble()),
                    0);
            Saguaro(mb, new Vector3(X1 - 2.2f, 0.9f, Z0 + 0.8f), 1.9f);
            Frieze(mb, X0, X1, Z0, Z1, 3.62f);
            // roof beams, and lamps woven like baskets
            for (float z = Z0 + 1.2f; z < Z1; z += 1.95f)
            {
                mb.Push(new Vector3(SandX, Hh - 0.13f, z), Quaternion.Euler(0, 0, 90f));
                mb.Cylinder(new Vector3(0, -7f, 0), 14f, 0.13f, 0.13f, 9, C("7a4a2c"));
                mb.Pop();
            }
            foreach (var (x, z) in new[] { (SandX - 3.6f, 1.6f), (SandX + 3.6f, 1.6f), (SandX, -3.6f), (SandX - 3.4f, -4.6f),
                (SandX + 3.4f, -3.0f) })
            {
                mb.Cylinder(new Vector3(x, 3.3f, z), Hh - 3.3f, 0.015f, 0.015f, 5, C("4a3424"));
                mb.Sphere(new Vector3(x, 3.1f, z), new Vector3(0.34f, 0.26f, 0.34f), C("d8a458"), 8, 14);
                mb.Sphere(new Vector3(x, 2.92f, z), new Vector3(0.2f, 0.12f, 0.2f), G("ffe2a8"), 6, 10);
            }
            EnvArt.Obj("SandRocks", mb, root, Vector3.zero, 0, false);
            var cols = ZCols(root, "SandCol");
            ZBox(cols, new Vector3(X1 - 1.7f, 0, Z0), new Vector3(X1 - 1.7f, 0, Z0 + 1.5f), 0, 2f, 3.0f);
            ZBox(cols, new Vector3(X1 - 0.5f, 0, Z0 + 1.5f), new Vector3(X1 - 0.5f, 0, Z0 + 2.9f), 0, 1.5f, 1.0f);
            foreach (var x in new[] { SandX - 3.2f, SandX + 3.2f })
                EnvArt.Obj("Bench", HouseArt.Bench(C("8a5532")), root, new Vector3(x, 0, 4.9f), 180);
            // two loungers under a lamp of their own: whoever looks at basking lizards for long enough wants one
            foreach (var (x, yaw) in new[] { (SandX + 2.75f, 172f), (SandX + 4.05f, 189f) })
                Piece(root, "HLounger", new Vector3(x, 0, -3.0f), yaw).Solid(0, 0.05f, 0.74f, 1.9f, 0.6f);
            // somebody has dug up one of the family
            Piece(root, "HDig", new Vector3(SandX - 2.7f, 0, -3.4f), 12).Solid(0, 0, 2.6f, 1.8f, 0.34f).Solid(0.72f, 0.2f, 0.6f, 0.34f, 0.7f);
            Plate(root, "DINOSAUR. DO NOT FEED.\n(IT'S A BIT LATE FOR THAT.)", new Vector3(SandX - 2.7f, 0.15f, -3.4f)
                + Quaternion.Euler(0, 12, 0) * new Vector3(0, 0, 0.906f), 12, new Vector2(1.5f, 0.24f), C("7c4f2c"), H("fff0c8"), 0.075f);
            Plate(root, "BASKING SPOT.\nONE HUMAN PER LAMP.", new Vector3(X1 - 0.012f, 1.7f, -3.1f), -90, new Vector2(1.5f, 0.42f),
                C("1f7a78"), H("fff0c8"), 0.115f);
            new Dresser { root = root, x0 = X0, x1 = X1, z0 = Z0, z1 = Z1, h = Hh }.Pic(Front, SandX - 2.45f, 2.2f, "landchart", 1.3f,
                Frame.Poster)
                .Pic(Front, SandX + 2.45f, 2.2f, "rex", 1.2f, Frame.Wood).Pic(Left, 1.9f, 2.2f, "evolution", 1.05f, Frame.Gilt)
                .Pic(Right, -2.2f, 3.0f, "frogking", 0.9f, Frame.Gilt);
            PointLight(root, new Vector3(SandX, 3.4f, -4f), H("ffd9a0"), 11, 1.0f);
            PointLight(root, new Vector3(SandX, 3.4f, 3.4f), H("ffe4b8"), 11, 0.9f);
            foreach (var (x, z) in new[] { (SandX - 0.8f, -4.6f), (SandX + 1.4f, -4.6f), (X0 + 2.7f, -4.9f), (X0 + 2.6f, -1.2f),
                (X1 - 2.6f, 1.2f), (X1 - 2.4f, 2.6f), (SandX + 2.8f, 6.4f) })
                info.visitSpots.Add(new Vector3(x, 0, z));
        }

        /// <summary>A band of painted diamonds round the room.</summary>
        static void Frieze(MB mb, float x0, float x1, float z0, float z1, float y)
        {
            Color32[] c = { C("1f8a86"), C("e8b04a"), C("b8482e"), C("f4e2b8") };
            void Side(Vector3 a, Vector3 b, Vector3 inward)
            {
                int n = Mathf.RoundToInt((b - a).magnitude / 0.42f);
                var q = Quaternion.LookRotation(inward);
                for (int i = 0; i < n; i++)
                {
                    var p = Vector3.Lerp(a, b, (i + 0.5f) / n) + inward * 0.012f + Vector3.up * y;
                    mb.Push(p, q * Quaternion.Euler(0, 0, 45f));
                    mb.Box(Vector3.zero, new Vector3(0.27f, 0.27f, 0.012f), c[i % 4]);
                    mb.Box(new Vector3(0, 0, 0.01f), new Vector3(0.13f, 0.13f, 0.012f), c[(i + 2) % 4]);
                    mb.Pop();
                }
            }
            Side(new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), Vector3.forward);
            Side(new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), Vector3.back);
            Side(new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), Vector3.right);
            Side(new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), Vector3.left);
        }

        /// <summary>The outside: beam ends, a ladder to the roof, pots, buttresses, and a lizard up the wall.</summary>
        static void AdobeFront(Transform root, float x0, float x1, float z0, float z1, float h)
        {
            var mb = new MB();
            Color32 mud = C("d4985f"), wood = C("7a4a2c");
            for (float x = x0 + 0.8f; x < x1; x += 1.24f)
                foreach (var s in new[] { -1f, 1f })
                {
                    if (s > 0 && Mathf.Abs(x - SandX) < 3.6f) continue;
                    mb.Push(new Vector3(x, h - 0.12f, s > 0 ? z1 : z0), Quaternion.Euler(s * 90f, 0, 0));
                    mb.Cylinder(new Vector3(0, 0, 0), 0.62f, 0.13f, 0.12f, 9, wood);
                    mb.Pop();
                }
            foreach (var x in new[] { x0, x1 })
                foreach (var z in new[] { z0, z1 })
                {
                    mb.Cylinder(new Vector3(x, 0, z), h + 0.85f, 0.85f, 0.5f, 14, mud);
                    mb.Sphere(new Vector3(x, h + 0.85f, z), new Vector3(0.5f, 0.24f, 0.5f), mud, 6, 14);
                }
            // the ladder
            foreach (var s in new[] { -0.26f, 0.26f })
                HouseArt.Beam(mb, new Vector3(x1 - 1.5f + s, 0, z1 + 1.0f), new Vector3(x1 - 1.5f + s, h + 1.7f, z1 + 0.12f), 0.08f, 0.08f,
                    C("a87c50"));
            for (int i = 1; i < 12; i++)
            {
                float u = i / 12f;
                mb.Box(new Vector3(x1 - 1.5f, u * (h + 1.7f), Mathf.Lerp(z1 + 1.0f, z1 + 0.12f, u)), new Vector3(0.62f, 0.06f, 0.07f),
                    C("a87c50"));
            }
            // pots with cacti beside the door
            foreach (var (x, k) in new[] { (SandX - 2.3f, 1.25f), (SandX + 5.4f, 1.0f), (SandX - 5.6f, 0.95f) })
            {
                mb.Cylinder(new Vector3(x, 0.02f, z1 + 0.75f), 0.55f * k, 0.3f * k, 0.44f * k, 14, C("1f8a86"));
                mb.Cylinder(new Vector3(x, 0.02f + 0.55f * k, z1 + 0.75f), 0.08f, 0.48f * k, 0.48f * k, 14, C("e8b04a"));
                Saguaro(mb, new Vector3(x, 0.5f * k, z1 + 0.75f), 1.2f * k);
            }
            // a big enamelled gecko climbs the wall
            float s2 = 2.9f / Mathf.Max(0.01f, BlendArt.Mesh("LeopardGecko").bounds.size.z);
            var lizard = new MB { keepFlush = true };
            BlendArt.Put(lizard, "LeopardGecko", Vector3.zero, Quaternion.identity, s2, C("1f9a94"));
            EnvArt.Obj("WallGecko", lizard, root, new Vector3(SandX - 4.9f, 3.05f, z1 + 0.12f), 0, false).transform.localRotation =
                Quaternion.Euler(0, 0, -38f) * Quaternion.LookRotation(Vector3.up, Vector3.forward);
            var go = EnvArt.Obj("AdobeFront", mb, root, Vector3.zero, 0, false);
            foreach (var x in new[] { SandX - 2.3f, SandX + 5.4f, SandX - 5.6f, x1 - 1.5f })
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(x, 0.9f, z1 + 0.75f);
                bc.size = new Vector3(0.8f, 1.8f, 0.8f);
            }
        }

        static void Saguaro(MB mb, Vector3 p, float h)
        {
            Color32 c = C("4a9a5a");
            float r = h * 0.11f;
            mb.Capsule(p + Vector3.up * h * 0.5f, h, r, c, 10);
            foreach (var (s, y, up) in new[] { (-1f, 0.42f, 0.34f), (1f, 0.55f, 0.28f) })
            {
                var e = p + new Vector3(s * h * 0.24f, h * y, 0);
                mb.Tube(new[] { p + Vector3.up * h * y, e, e + Vector3.up * h * 0.06f }, new[] { r * 0.66f, r * 0.68f, r * 0.7f }, 9, c);
                mb.Capsule(e + Vector3.up * h * up * 0.5f, h * up, r * 0.7f, c, 9);
            }
            mb.Sphere(p + new Vector3(r * 0.4f, h * 0.99f, 0), r * 0.5f, C("ff7ab0"), 5, 8);
            mb.Sphere(p + new Vector3(-r * 0.4f, h * 0.98f, r * 0.3f), r * 0.38f, C("ffd23f"), 5, 8);
        }

        /// <summary>A round bed of sand in the middle of the hall, with cacti, bones and a golden dragon on a rock.</summary>
        static void DesertIsland(Transform root, System.Random r, Vector3 c)
        {
            var mb = new MB();
            Color32 mud = C("c8864e"), sand = C("e6c07c");
            mb.Cylinder(c, 0.46f, 1.75f, 1.7f, 26, mud);
            mb.Torus(c + Vector3.up * 0.46f, 1.66f, 0.1f, 32, 7, C("1f8a86"));
            mb.Cylinder(c + Vector3.up * 0.4f, 0.1f, 1.6f, 1.6f, 26, sand);
            mb.Sphere(c + new Vector3(0, 0.44f, 0), new Vector3(1.45f, 0.22f, 1.45f), sand, 6, 24);
            Boulder(mb, c + new Vector3(0.1f, 0.75f, 0), new Vector3(0.95f, 0.55f, 0.7f), r, C("c07a4a"), 0);
            Saguaro(mb, c + new Vector3(-0.95f, 0.5f, -0.55f), 1.9f);
            Saguaro(mb, c + new Vector3(0.95f, 0.5f, -0.7f), 1.1f);
            foreach (var (x, z, s) in new[] { (-0.8f, 0.75f, 0.2f), (0.35f, 1.12f, 0.15f), (1.15f, 0.35f, 0.17f) })
            {
                mb.Sphere(c + new Vector3(x, 0.5f + s, z), new Vector3(s, s * 1.05f, s), C("5aa860"), 8, 12);
                mb.Sphere(c + new Vector3(x, 0.5f + s * 2f, z), s * 0.3f, C("ff7ab0"), 5, 8);
            }
            mb.keepFlush = true;
            var m = BlendArt.Mesh("BeardedDragon");
            float k = 1.9f / Mathf.Max(0.01f, m.bounds.size.z);
            BlendArt.Put(mb, "BeardedDragon", c + new Vector3(0.05f, 1.2f - m.bounds.min.y * k, 0.05f), Quaternion.Euler(-8f, 24f, 0), k,
                C("e8b83c"));
            EnvArt.Obj("DesertIsland", mb, root, Vector3.zero, 0, false);
            RoundCol(root, c, 1.78f, 1.3f);
        }

        // ================================================================== the Vivarium Dome
        /// <summary>The dome's outline: height and radius at u (0 = the ground, 1 = the lantern on top).</summary>
        static Vector2 DomeLine(float u)
        {
            const float Wall = 3.2f, Top = 7.0f, RTop = 1.1f;
            if (u < 0.4f) return new Vector2(DomeR, u / 0.4f * Wall);
            float a = (u - 0.4f) / 0.6f * Mathf.PI * 0.5f;
            return new Vector2(Mathf.Lerp(RTop, DomeR, Mathf.Cos(a)), Wall + Mathf.Sin(a) * (Top - Wall));
        }

        static Material domeGlass;

        static void VivariumDome(Transform root, LocInfo info, System.Random r, ZooView zv)
        {
            const int Seg = 16, Rows = 12;
            var c = DomeC;
            Color32 iron = C("2e6a5a"), stone = C("d8ccb4"), gold = C("e8b83c");
            Vector3 P(float a, float u)
            {
                var q = DomeLine(u);
                return c + new Vector3(Mathf.Cos(a) * q.x, q.y, Mathf.Sin(a) * q.x);
            }
            // (segment 0 is the doorway, straight towards the plaza)
            float A(int i) => Mathf.PI * 0.5f + (i - 0.5f) * Mathf.PI * 2f / Seg;
            if (domeGlass == null)
            {
                domeGlass = Mats.Glass();
                domeGlass.SetColor("_Tint", new Color(0.72f, 0.95f, 0.88f, 0.07f));
            }
            var mb = new MB();
            var gl = new MB();
            var cols = ZCols(root, "DomeCol");
            for (int i = 0; i < Seg; i++)
            {
                var pts = new List<Vector3>();
                var rad = new List<float>();
                for (int k = 0; k <= Rows; k++) { pts.Add(P(A(i), k / (float)Rows)); rad.Add(0.075f); }
                mb.Tube(pts, rad, 7, iron);
                Vector3 a = P(A(i), 0), b = P(A(i + 1), 0);
                for (int k = 0; k < Rows; k++)
                {
                    if (i == 0 && DomeLine((k + 1f) / Rows).y < 3.3f) continue;
                    gl.QuadFace(P(A(i), k / (float)Rows), P(A(i), (k + 1f) / Rows), P(A(i + 1), (k + 1f) / Rows),
                        P(A(i + 1), k / (float)Rows), C("ffffff"));
                }
                foreach (var u in new[] { 0.225f, 0.4f, 0.6f, 0.8f, 1f })
                    if (i > 0 || u > 0.39f) mb.Tube(new[] { P(A(i), u), P(A(i + 1), u) }, new[] { 0.05f, 0.05f }, 6, iron);
                if (i == 0) continue;
                mb.Push((a + b) * 0.5f, Quaternion.LookRotation(b - a));
                float len = (b - a).magnitude;
                mb.Box(new Vector3(0, 0.28f, 0), new Vector3(0.36f, 0.56f, len + 0.06f), stone);
                mb.Box(new Vector3(0, 0.6f, 0), new Vector3(0.46f, 0.08f, len + 0.14f), Mats.Shade(stone, 1.1f));
                mb.Pop();
                ZBox(cols, a, b, 0, 5f, 0.36f);
            }
            // the lantern: a small crown of glass with a golden frog-green ball on top
            mb.Cylinder(c + Vector3.up * 7.0f, 0.12f, 1.2f, 1.2f, 16, iron);
            for (int i = 0; i < 8; i++)
                mb.Cylinder(c + new Vector3(Mathf.Cos(i * 0.785f) * 1.0f, 7.1f, Mathf.Sin(i * 0.785f) * 1.0f), 0.8f, 0.05f, 0.05f, 6, iron);
            mb.Cylinder(c + Vector3.up * 7.9f, 0.7f, 1.25f, 0.1f, 16, C("3a8a74"));
            mb.Sphere(c + Vector3.up * 8.75f, 0.2f, gold, 8, 12);
            DomePorch(root, mb, gl, c, iron, stone, gold);
            EnvArt.Obj("VivariumDome", mb, root, Vector3.zero, 0, false);
            var pane = Mats.MakeObj("DomePanes", gl.ToMesh("domepane"), domeGlass, root, false);
            NoShadow(pane);
            DomeFloor(root, c);
            // five vivariums round the back: the first two are what jobs are about
            Vector3 At(float ang, float d) => c + Quaternion.Euler(0, 180f + ang, 0) * Vector3.forward * d;
            foreach (var (ang, w, extra) in new[] { (0f, 2.0f, false), (40f, 1.8f, false), (-40f, 1.8f, true), (80f, 1.8f, true),
                (-80f, 1.8f, true) })
                info.tankSlots.Add(HomeSlot(2, new Vector3(w, 1.1f, 0.75f), 0.75f, At(ang, 5.95f), ang, r.Next(), extra));
            DomeGarden(root, r, c, zv);
            FacadeSign(root, "VIVARIUM DOME", c + new Vector3(0, 3.42f, 8.62f), new Vector2(4.6f, 0.7f), C("2e6a4a"), gold, H("f8f0d0"),
                0.46f);
            PointLight(root, c + new Vector3(0, 4.4f, -3.4f), H("eaffe0"), 11, 0.8f);
            PointLight(root, c + new Vector3(0, 4.4f, 3.0f), H("fff6dc"), 10, 0.6f);
            foreach (var ang in new[] { 0f, 40f, -40f, 80f, -80f, 12f }) info.visitSpots.Add(At(ang, 3.7f));
            info.visitSpots.Add(c + new Vector3(0.9f, 0, 4.4f));
        }

        static void DomePorch(Transform root, MB mb, MB gl, Vector3 c, Color32 iron, Color32 stone, Color32 gold)
        {
            float z0 = Mathf.Cos(Mathf.PI / 16f) * DomeR, z1 = 8.45f, x = Mathf.Sin(Mathf.PI / 16f) * DomeR + 0.02f;
            var cols = ZCols(root, "PorchCol");
            foreach (var s in new[] { -1f, 1f })
            {
                Vector3 a = c + new Vector3(s * x, 0, z0), b = c + new Vector3(s * x, 0, z1);
                mb.Cylinder(b, 3.1f, 0.09f, 0.09f, 9, iron);
                mb.Sphere(b + Vector3.up * 3.15f, 0.14f, gold, 6, 10);
                mb.Box((a + b) * 0.5f + Vector3.up * 0.28f, new Vector3(0.3f, 0.56f, z1 - z0), stone);
                mb.Box((a + b) * 0.5f + Vector3.up * 3.05f, new Vector3(0.12f, 0.12f, z1 - z0), iron);
                gl.QuadFace(a + Vector3.up * 0.56f, b + Vector3.up * 0.56f, b + Vector3.up * 3f, a + Vector3.up * 3f, C("ffffff"));
                HouseArt.Beam(mb, c + new Vector3(s * (x + 0.3f), 2.98f, (z0 + z1) * 0.5f + 0.1f),
                    c + new Vector3(0, 4.15f, (z0 + z1) * 0.5f + 0.1f), z1 - z0 + 0.5f, 0.1f, C("3a8a74"));
                ZBox(cols, a, b, 0, 3.2f, 0.3f);
            }
            mb.QuadFace(c + new Vector3(-x, 3.05f, z1), c + new Vector3(0, 4.1f, z1), c + new Vector3(0, 4.1f, z1),
                c + new Vector3(x, 3.05f, z1), C("f0ead8"), true);
            AutoDoor.Hang(root, c + new Vector3(0, 0, z0 + 0.02f), Quaternion.identity, x * 2f - 0.16f, 3.1f, AutoDoor.Kind.SlideGlass,
                iron, C("f0ead8"));
        }

        static void DomeFloor(Transform root, Vector3 c)
        {
            var mat = Mats.Toon(Color.white, Tex.Tiles(H("c8c0a8"), H("a8b494"), H("8a8a74"), 4, true), false, 0.12f, 0.03f, "domefloor");
            mat.SetTextureScale(Mats._BaseMap, new Vector2(0.7f, 0.7f));
            var fl = new MB();
            fl.Cylinder(c + Vector3.up * -0.06f, 0.1f, DomeR + 0.1f, DomeR + 0.1f, 32, White);
            fl.Box(c + new Vector3(0, -0.01f, 7.9f), new Vector3(2.9f, 0.1f, 1.7f), White);
            fl.UVFromXZ(0);
            var mesh = fl.ToMesh("domefloor");
            var go = Mats.MakeObj("DomeFloor", mesh, mat, root, false);
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>A palm island with a little fall in the middle, a bench round it, plants in the gaps, lianas and flower baskets on two
        /// beams, and butterflies everywhere.</summary>
        static void DomeGarden(Transform root, System.Random r, Vector3 c, ZooView zv)
        {
            DomeIsland(root, r, c);
            // big pots between the tanks and beside the door
            var pots = new MB();
            var pc = ZCols(root, "PotCol");
            foreach (var ang in new[] { 20f, -20f, 60f, -60f, 103f, -103f, 122f, -122f, 141f, -141f, 158f, -158f })
            {
                var p = c + Quaternion.Euler(0, 180f + ang, 0) * Vector3.forward * 6.35f;
                float s = 0.8f + 0.35f * (float)r.NextDouble();
                pots.Cylinder(p, 0.5f * s, 0.28f * s, 0.38f * s, 14, r.NextDouble() < 0.5 ? C("b8643a") : C("3a8a74"));
                pots.Cylinder(p + Vector3.up * 0.47f * s, 0.04f, 0.34f * s, 0.34f * s, 14, C("3a2a1a"));
                pots.Add(JunglePlant(r, 1.35f * s, (int)(Mathf.Abs(ang) / 20f) % 3), p + Vector3.up * 0.48f * s, ang);
                var bc = pc.AddComponent<BoxCollider>();
                bc.center = p + Vector3.up * 0.5f;
                bc.size = new Vector3(0.66f, 1f, 0.66f);
            }
            EnvArt.Obj("DomePots", pots, root, Vector3.zero, 0, false);
            DomeLianas(root, r, c);
            zv.Butterflies(c, 4.6f, 1.2f, 4.4f, 18);
            foreach (var ang in new[] { 60f, -60f }) zv.Steam(c + Quaternion.Euler(0, ang, 0) * Vector3.forward * 4.5f + Vector3.up * 0.2f);
        }

        static void DomeIsland(Transform root, System.Random r, Vector3 c)
        {
            var mb = new MB();
            Color32 stone = C("d8ccb4"), wood = C("a87c50"), rock = C("8a9284"), water = C("7ad0dc");
            const float R = 2.05f;
            mb.Cylinder(c, 0.62f, R, R - 0.05f, 32, stone);
            mb.Cylinder(c + Vector3.up * 0.58f, 0.08f, R - 0.14f, R - 0.14f, 32, C("5a4230"));
            mb.Cylinder(c + Vector3.up * 0.42f, 0.07f, R + 0.5f, R + 0.5f, 36, wood);
            for (int i = 0; i < 10; i++)
                mb.Box(c + Quaternion.Euler(0, i * 36f, 0) * new Vector3(0, 0.21f, R + 0.32f), new Vector3(0.1f, 0.42f, 0.1f),
                    Mats.Shade(wood, 0.8f));
            // the pool towards the door, and the rocks the water comes down from
            var pool = new List<Vector3>();
            var rim = new List<Vector3>();
            for (int i = 0; i <= 28; i++)
            {
                float a = i % 28 * Mathf.PI * 2f / 28f, k = 1f + 0.07f * Mathf.Sin(a * 3f + 1f);
                pool.Add(c + new Vector3(Mathf.Cos(a) * 1.05f * k, 0.7f, 0.92f + Mathf.Sin(a) * 0.68f * k));
                rim.Add(c + new Vector3(Mathf.Cos(a) * 1.2f * k, 0.68f, 0.92f + Mathf.Sin(a) * 0.82f * k));
            }
            mb.FlatFan(rim, c + new Vector3(0, 0.68f, 0.92f), rock, rock, Vector3.up);
            mb.FlatFan(pool, c + new Vector3(0, 0.7f, 0.92f), C("4aaec4"), water, Vector3.up);
            foreach (var (x, z, s, h) in new[] { (-0.75f, -0.1f, 0.6f, 0.85f), (0.62f, -0.15f, 0.62f, 1.05f), (-0.1f, -0.35f, 0.8f, 1.5f),
                (0.2f, -0.95f, 0.7f, 0.8f),
                (1.25f, 0.85f, 0.3f, 0.3f), (-1.3f, 1.0f, 0.32f, 0.28f), (0.7f, 1.6f, 0.24f, 0.2f), (-0.6f, 1.62f, 0.22f, 0.18f) })
                Boulder(mb, c + new Vector3(x, 0.6f + h * 0.4f, z), new Vector3(s, h * 0.62f, s * 0.85f), r,
                    Mats.Shade(rock, 0.9f + 0.2f * (float)r.NextDouble()), 0.75f);
            mb.Tube(new[] { c + new Vector3(-0.08f, 1.86f, 0.0f), c + new Vector3(-0.06f, 1.78f, 0.38f),
                c + new Vector3(-0.04f, 1.3f, 0.52f), c + new Vector3(-0.02f, 0.7f, 0.62f) },
                new[] { 0.16f, 0.2f, 0.24f, 0.3f }, 9, C("c8eef4"));
            for (int i = 0; i < 13; i++)
            {
                float a = -0.35f - i * 0.215f;
                mb.Add(JunglePlant(r, 0.6f + 0.45f * (float)r.NextDouble(), i % 3),
                    c + new Vector3(Mathf.Cos(a) * 1.55f, 0.64f, Mathf.Sin(a) * 1.55f), i * 40f);
            }
            mb.keepFlush = true;
            var m = BlendArt.Mesh("DartFrog");
            float k2 = 0.6f / Mathf.Max(0.01f, m.bounds.size.z);
            BlendArt.Put(mb, "DartFrog", c + new Vector3(1.24f, 0.86f - m.bounds.min.y * k2, 0.86f), Quaternion.Euler(0, -32f, 0), k2,
                C("e8b83c"));
            EnvArt.Obj("DomeBed", mb, root, Vector3.zero, 0, false);
            RoundCol(root, c, R + 0.5f, 0.62f);
            RoundCol(root, c, 1.1f, 2.2f);
            PalmTree(root, c + new Vector3(-0.55f, 0.5f, -0.95f), r, 1.15f);
        }

        /// <summary>Two beams across the dome with lianas and flower baskets.</summary>
        static void DomeLianas(Transform root, System.Random r, Vector3 c)
        {
            var mb = new MB();
            const float Y = 5.5f;
            Color32 iron = C("2e6a5a");
            Color32[] bloom = { C("ff7ab0"), C("ffd23f"), C("f4f0ff"), C("ff8a4a"), C("b888f0") };
            foreach (var s in new[] { -1f, 1f })
            {
                float z = s * 2.1f, half = 5.5f;
                mb.Tube(new[] { c + new Vector3(-half, Y, z), c + new Vector3(0, Y + 0.12f, z), c + new Vector3(half, Y, z) },
                    new[] { 0.06f, 0.06f, 0.06f }, 7, iron);
                for (int i = 0; i < 11; i++)
                {
                    float x = -4.9f + i * 0.98f;
                    if (i % 3 == 1)
                    {
                        // a basket on three chains
                        var b = c + new Vector3(x, Y - 1.15f, z);
                        for (int k = 0; k < 3; k++)
                            mb.Tube(new[] { b + Quaternion.Euler(0, k * 120f, 0) * new Vector3(0, 0.1f, 0.3f),
                                b + new Vector3(0, 1.2f, 0) }, new[] { 0.01f, 0.01f }, 4, C("5a4a3a"));
                        mb.Sphere(b, new Vector3(0.34f, 0.22f, 0.34f), C("8a5e3c"), 7, 14);
                        for (int k = 0; k < 10; k++)
                        {
                            float a = k * 2.4f, d = 0.1f + 0.025f * k;
                            mb.Sphere(b + new Vector3(Mathf.Cos(a) * d, 0.2f + 0.05f * (k % 3), Mathf.Sin(a) * d), 0.12f,
                                k % 2 == 0 ? C("4a9a3a")
                                    : bloom[(i + k) % 5], 5, 8);
                        }
                        for (int k = 0; k < 6; k++)
                            Liana(mb, r, b + Quaternion.Euler(0, k * 60f, 0) * new Vector3(0, 0.05f, 0.3f),
                                0.5f + 0.4f * (float)r.NextDouble(), 0.07f, null);
                    }
                    else Liana(mb, r, c + new Vector3(x, Y, z), 1.3f + 1.5f * (float)r.NextDouble(), 0.13f, bloom);
                }
            }
            NoShadow(EnvArt.Obj("DomeLianas", mb, root, Vector3.zero, 0, false));
        }

        /// <summary>One liana: a bent stem with pairs of leaves that hang from it.</summary>
        static void Liana(MB mb, System.Random r, Vector3 top, float len, float leaf, Color32[] bloom)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(len / (leaf * 1.35f)));
            float ph = (float)r.NextDouble() * 6f;
            var pts = new List<Vector3>();
            var rad = new List<float>();
            for (int k = 0; k <= n; k++)
            {
                float f = k / (float)n;
                pts.Add(top + new Vector3(Mathf.Sin(f * 4f + ph) * 0.1f * f * len, -f * len, Mathf.Cos(f * 3f + ph) * 0.1f * f * len));
                rad.Add(Mathf.Lerp(0.022f, 0.01f, f));
            }
            mb.Tube(pts, rad, 5, C("4a7a34"));
            for (int k = 1; k <= n; k++)
            {
                var c = Mats.Shade(C("4a9a3a"), 0.82f + 0.36f * (float)r.NextDouble());
                foreach (var s in new[] { -1f, 1f })
                {
                    mb.Push(pts[k], Quaternion.Euler(0, k * 137f + ph * 57f, 0) * Quaternion.Euler(0, 0, s * -38f));
                    mb.Sphere(new Vector3(s * leaf * 0.85f, 0, 0), new Vector3(leaf, leaf * 0.12f, leaf * 0.52f), c, 4, 8);
                    mb.Pop();
                }
                if (bloom != null && r.Next(5) == 0)
                    mb.Sphere(pts[k] + new Vector3(0, -0.02f, 0.06f), leaf * 0.5f, bloom[r.Next(bloom.Length)], 5, 8);
            }
        }
    }
}
