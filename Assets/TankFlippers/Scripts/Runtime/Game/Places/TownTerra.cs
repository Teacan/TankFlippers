using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What a terrarium of each climate is made of: floors, walls and decorations that go together. The jobs, the
    /// store and the designer's preview all pick from here.</summary>
    public static class TerraSets
    {
        public static readonly int[][] Floors =
        {
            new[] { FloorArt.Desert, FloorArt.Desert, FloorArt.Carpet, FloorArt.Paper, FloorArt.Leca },
            new[] { FloorArt.Coco, FloorArt.Beech, FloorArt.CorkChips, FloorArt.Forest },
            new[] { FloorArt.Coco, FloorArt.Sphagnum, FloorArt.Forest, FloorArt.Mud },
        };
        public static readonly int[][] Walls =
        {
            new[] { BackArt.Ledges, BackArt.Pueblo, BackArt.Termite, BackArt.DesertPic, BackArt.Burrow },
            new[] { BackArt.Cork, BackArt.Burrow, BackArt.Termite, BackArt.SavannaPic, BackArt.Ledges },
            new[] { BackArt.TreeFern, BackArt.Fig, BackArt.JungleWall, BackArt.Coconut, BackArt.LostCity, BackArt.RainPic },
        };
        /// <summary>Decorations of a climate, big ones first.</summary>
        static readonly PM[][] Big =
        {
            new[] { PM.TBaskRocks, PM.TSlateCave, PM.TSandArch, PM.TMopani, PM.TPyramid },
            new[] { PM.TCorkTunnel, PM.TMopani, PM.TTermiteMound, PM.TClimbBranch, PM.TSlateCave },
            new[] { PM.TClimbBranch, PM.TCorkTunnel, PM.TJungleRuin, PM.TBamboo, PM.TMopani },
        };
        static readonly PM[][] Small =
        {
            new[] { PM.TBarrelCactus, PM.TPricklyPear, PM.TAloe, PM.TJade, PM.TCowSkull },
            new[] { PM.TSnakePlant, PM.TSavannaGrass, PM.TLeafPile, PM.TAloe, PM.TMushrooms },
            new[] { PM.TBromeliad, PM.TPothos, PM.TFern, PM.TMonstera, PM.TOrchid, PM.TMoss, PM.TPitcher },
        };
        public static PM BigOne(Biome b, System.Random r) => Big[(int)b][r.Next(Big[(int)b].Length)];
        public static PM SmallOne(Biome b, System.Random r) => Small[(int)b][r.Next(Small[(int)b].Length)];

        /// <summary>Something to drink from.</summary>
        public static PM Bowl(Biome b, System.Random r)
        {
            int k = r.Next(5);
            return k < 2 ? PM.TWaterBowl : k == 2 ? PM.TSipBowl : k == 3
                && b == Biome.Rainforest ? PM.TDripBottle : k == 4 ? PM.TFrogSip : PM.TWaterBowl;
        }

        /// <summary>The climate a land floor belongs to (bare glass and aquarium floors: woodland).</summary>
        public static Biome OfFloor(int sub)
        {
            for (int b = 0; b < 3; b++) if (System.Array.IndexOf(Floors[b], sub) >= 0) return (Biome)b;
            return Biome.Woodland;
        }

        /// <summary>The floor that comes with a wall (Glass Act fills a terrarium to match its back).</summary>
        public static int FloorFor(int wall)
        {
            for (int b = 0; b < 3; b++) if (System.Array.IndexOf(Walls[b], wall) >= 0) return Floors[b][0];
            return FloorArt.Coco;
        }

        /// <summary>Animals of a climate, from cheap to fancy.</summary>
        public static List<FishSpecies> Pick(System.Random r, Biome biome, int n, int minRarity, int maxRarity, float maxLen = 9f)
        {
            var pool = new List<FishSpecies>();
            foreach (var s in FishDB.All)
                if (s.critter != null && s.critter.pool == Water.None && s.cat == FishCat.Normal && s.critter.biome == biome
                    && (int)s.rarity >= minRarity && (int)s.rarity <= maxRarity && s.length <= maxLen)
                    pool.Add(s);
            pool.Sort((a, b) => a.rarity != b.rarity ? a.rarity.CompareTo(b.rarity) : a.id.CompareTo(b.id));
            var res = new List<FishSpecies>();
            for (int i = 0; i < n && pool.Count > 0; i++)
            {
                int k = Mathf.Clamp(Mathf.FloorToInt((i + (float)r.NextDouble() * 0.9f) / n * pool.Count), 0, pool.Count - 1);
                res.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return res;
        }
    }

    public static partial class Locations
    {
        // ---------------- Scales & Tails: everything for terrariums, on the corner of Mega Mart's car park
        /// <summary>Its corner of the car park (no bays, no parked cars there).</summary>
        static readonly Rect ScalesLot = MM(49.6f, 23.6f, 64.4f, 38.4f);

        /// <summary>A furnished display terrarium: floor, wall, decor, lamps, and animals that live in it.</summary>
        public static LocalTank TerraDisplay(TankView tv, Biome biome, System.Random r, FishSpecies sp, int count, int props,
            ScapeDef scape = null)
        {
            tv.SetWater(0f, 0f, Water.Land);
            var lt = tv.gameObject.AddComponent<LocalTank>();
            lt.tank = tv;
            var s = tv.spec.size;
            float zb = -s.z * 0.5f + tv.backInset;
            if (scape != null)
            {
                lt.AddScape(scape);
                lt.AddGear(EquipType.Heater, PM.THeatLamp);
                lt.AddGear(EquipType.Light, PM.TUVStrip);
                tv.SetHeat(1, true);
                if (sp != null) lt.AddFish(sp, count);
                return lt;
            }
            lt.AddDecor(TerraSets.BigOne(biome, r), new Vector3(-s.x * 0.24f, 0, Mathf.Lerp(zb, s.z * 0.5f, 0.42f)), -20f + r.Next(40));
            lt.AddDecor(PM.TWaterBowl, new Vector3(s.x * 0.34f, 0, s.z * 0.22f), r.Next(360));
            for (int i = 0; i < props; i++)
            {
                float x = props == 1 ? 0.14f : Mathf.Lerp(-0.06f, 0.38f, i / (props - 1f));
                lt.AddDecor(TerraSets.SmallOne(biome, r), new Vector3(s.x * x, 0, Mathf.Lerp(zb + 0.07f, s.z * 0.1f, (i % 2) * 0.55f)),
                    r.Next(360));
            }
            lt.AddGear(EquipType.Heater, PM.THeatLamp);
            lt.AddGear(EquipType.Light, PM.TUVStrip);
            tv.SetHeat(1, true);
            if (biome == Biome.Rainforest) { lt.AddGear(EquipType.Filter, PM.TDripper); tv.SetMister(1); }
            if (sp != null) lt.AddFish(sp, count);
            return lt;
        }

        /// <summary>A display vivarium: one of the finished ones with everybody who lives in it, or (the designer's preview) a few rocks,
        /// plants and tenants wherever its shore happens to be.</summary>
        public static LocalTank VivDisplay(TankView tv, System.Random r, ScapeDef scape = null)
        {
            tv.SetWater(0.95f, 0f, Water.Land);
            var lt = tv.gameObject.AddComponent<LocalTank>();
            lt.tank = tv;
            var s = tv.spec.size;
            lt.AddGear(EquipType.Heater, PM.THeatLamp);
            lt.AddGear(EquipType.Light, PM.TUVStrip);
            lt.AddGear(EquipType.AirPump, s.x > 1.4f ? PM.TRiverPump : PM.TPoolPump);
            tv.SetHeat(1, true);
            var folk = new List<string>();
            if (scape != null) { lt.AddScape(scape); folk.AddRange(scape.fish); }
            else
            {
                // `d` = metres from the shoreline (more than 0: on land), `back` = rather far away from the front pane
                void Put(PM m, float d, bool back)
                {
                    float best = 9f;
                    var at = Vector3.zero;
                    for (int i = 0; i < 90; i++)
                    {
                        float x = ((float)r.NextDouble() - 0.5f) * s.x * 0.74f,
                            z = ((float)r.NextDouble() - 0.5f) * s.z * 0.6f + tv.backInset * 0.5f,
                            e = Mathf.Abs(VivShape.Shore(tv.spec.viv, s, tv.spec.seed, x, z) - d)
                                + (back ? z + s.z * 0.5f : s.z * 0.5f - z) * 0.12f;
                        foreach (var o in put)
                        {
                            var q = new Vector2(o.x - x, o.z - z);
                            if (q.magnitude < 0.24f) e += 0.24f - q.magnitude;
                        }
                        if (e < best) { best = e; at = new Vector3(x, 0, z); }
                    }
                    put.Add(at);
                    lt.AddDecor(m, at, r.Next(-25, 26));
                }
                put.Clear();
                bool big = s.x >= 1.1f && s.y >= 0.6f;
                Put(s.y >= 0.95f && s.x >= 1f ? PM.S_WaterfallTall : big ? PM.S_Waterfall : PM.S_BaskStones, 0.1f, true);
                Put(PM.S_ShoreRoot, 0.02f, false);
                Put(big ? PM.S_Monstera : PM.S_PeaceLily, 0.14f, true);
                Put(PM.S_PebbleShore, -0.01f, false);
                Put(PM.S_PondLily, -0.15f, false);
                if (s.x > 1.4f)
                {
                    Put(PM.S_Taro, 0.16f, true);
                    Put(PM.S_JungleMix, 0.12f, true);
                    Put(PM.S_GiantPad, -0.16f, false);
                }
                var rows = s.x >= 1.3f ? new[] { "Painted Turtle", "Zebra Danio", "Zebra Danio", "Zebra Danio", "Zebra Danio" }
                    : new[] { "Vampire Crab", "Vampire Crab", "Chili Rasbora", "Chili Rasbora", "Chili Rasbora", "Chili Rasbora" };
                folk.AddRange(rows);
            }
            foreach (var n in folk) if (FishDB.ByName(n) is FishSpecies f) lt.AddFish(f, 1);
            return lt;
        }

        static readonly List<Vector3> put = new List<Vector3>();

        static TankSpec TerraSpec(Vector3 size, Biome b, int n, int frame, int stand, float sh, System.Random r)
            => Spec(size, frame, stand, sh, TerraSets.Floors[(int)b][n % TerraSets.Floors[(int)b].Length],
                TerraSets.Walls[(int)b][n % TerraSets.Walls[(int)b].Length], Water.Land, r);

        static System.Collections.IEnumerator ScalesStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = 50.4f, X1 = 63.6f, Z0 = 24.6f, Z1 = 37.6f, CX = 57f;
            var moss = C("5a8a3a");
            var sand = C("e8c98a");
            var ext = new ExtStyle { wall = 3, wallC = H("d8b074"), trim = H("4a6a2c"), roof = 1, awning = H("5a8a3a"), canopy = false,
                door = H("4a6a2c"), plinth = H("8a7a60") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1),
                StoreStyle("e8ddb8", "d8cc9c", 3, "b08050", "8a6038", 0, "4a6a2c", ext),
                new List<Vector4> { new Vector4(1, 0, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(1, -4.2f, 2.8f, 1.8f), new Vector4(1, 4.2f, 2.8f, 1.8f) });
            SignBoard(root, "SCALES & TAILS", new Vector3(CX, 3.55f, Z0 - 0.25f), 180, new Vector2(6.6f, 1.0f), C("3f6a2c"), sand,
                H("fff2cc"), 0.6f);
            SignBoard(root, "terrariums · lizards · snakes · frogs", new Vector3(CX, 2.85f, Z0 - 0.24f), 180, new Vector2(4.4f, 0.36f),
                sand, C("3f6a2c"), H("3a4a1c"), 0.2f);
            // the landlord: a day gecko the size of a cow, stuck to the front
            var land = FishDB.All.Find(s => s.name == "Giant Day Gecko");
            if (land != null)
            {
                var g = Mats.MakeObj("BigGecko", CritterArt.Still(land.critter), CritterArt.Mat(land.critter), root, true);
                g.transform.localPosition = new Vector3(CX + 4.9f, 3.35f, Z0 - 0.16f);
                g.transform.localRotation = Quaternion.LookRotation(new Vector3(-0.42f, 1f, 0).normalized, Vector3.back);
                g.transform.localScale = Vector3.one * 2.5f;
            }
            StoreLamp(root, new Vector3(CX - 3.4f, 3.1f, 31f), H("fff0d0"), 10f, 1.0f);
            StoreLamp(root, new Vector3(CX + 3.4f, 3.1f, 31f), H("fff0d0"), 10f, 1.0f);
            for (int i = 0; i < 3; i++)
                EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f4e8c8")), root, new Vector3(CX - 4f + i * 4f, 3.6f, 31f), 0, false);
            var r = new System.Random(rng.Next());

            // the long wall: two deserts, two vivariums, two woodlands
            int k = 0;
            for (int v = 0; v < 2; v++)
            {
                var sc = System.Array.Find(Scapes.All, x => x.name == (v == 0 ? "Crab Brook" : "Turtle Pond"));
                var sp = FishDB.ByName(sc.fish[0]);
                var spec = TerraSpec(sc.size, sc.biome, 0, 0, 1, 0.78f, r);
                FishTank(root, info, sp, spec, new Vector3(X1 - 1.2f - (2 + v) * 2.16f, 0, Z1 - 0.62f), 180, 1, false, sc.biome, 0, sc);
                yield return null;
            }
            foreach (var b in new[] { Biome.Desert, Biome.Woodland })
                foreach (var sp in TerraSets.Pick(r, b, 2, 0, 2))
                {
                    var spec = TerraSpec(new Vector3(1.4f, 0.55f, 0.55f), b, k, k % 2 == 0 ? 1 : 0, 1, 0.78f, r);
                    spec.seed = 40 + k;
                    FishTank(root, info, sp, spec, new Vector3(X1 - 1.2f - (k < 2 ? k : k + 2) * 2.16f, 0, Z1 - 0.62f), 180,
                        sp.length > 0.5f ? 1
                            : 2, false, b, 3, k == 3 ? Scapes.All[13] : null);
                    k++;
                    yield return null;
                }
            Label(root, "DESERT", new Vector3(X1 - 2.28f, 2.6f, Z1 - 0.12f), 180, 0.34f, H("b0642a"));
            Label(root, "LAND + WATER", new Vector3(X1 - 6.6f, 2.6f, Z1 - 0.12f), 180, 0.34f, H("1f7a8a"));
            Label(root, "WOODLAND", new Vector3(X1 - 10.92f, 2.6f, Z1 - 0.12f), 180, 0.34f, H("6a5a2a"));
            // three towers of rainforest on the right
            k = 0;
            foreach (var sp in TerraSets.Pick(r, Biome.Rainforest, 3, 0, 2, 0.4f))
            {
                var spec = TerraSpec(new Vector3(0.85f, 1.15f, 0.6f), Biome.Rainforest, k == 1 ? 2 : k == 2 ? 4 : 0, 0, 1, 0.62f, r);
                spec.seed = 50 + k;
                FishTank(root, info, sp, spec, new Vector3(X1 - 0.62f, 0, 28.6f + k * 2.5f), -90, 2, false, Biome.Rainforest, 4,
                    k == 0 ? Scapes.All[11] : k == 2 ? Scapes.All[12] : null);
                k++;
                yield return null;
            }
            Label(root, "RAINFOREST", new Vector3(X1 - 0.12f, 2.75f, 31.1f), -90, 0.34f, H("2f7a3a"));
            // animal of the week, right behind the window
            var rare = TerraSets.Pick(r, (Biome)r.Next(3), 5, 2, 2);
            if (rare.Count > 0)
            {
                var sp = rare[r.Next(rare.Count)];
                var spec = TerraSpec(new Vector3(1.3f, 0.75f, 0.6f), sp.critter.biome, 3, 3, 3, 0.65f, r);
                spec.seed = 60;
                FishTank(root, info, sp, spec, new Vector3(X1 - 1.3f, 0, Z0 + 1.55f), -60, 1, true, sp.critter.biome, 3);
                Label(root, "ANIMAL OF THE WEEK", new Vector3(X1 - 1.3f, 2.3f, Z0 + 1.55f), -60, 0.22f, H("ff8a2a"));
            }
            LoadProf.Mark("terra");
            yield return null;

            // two racks: food, lamps, terrariums and floors on the first, plants and decor on the second
            var front = new List<int>();
            var beds = new List<int>();
            var decor = new List<int>();
            var walls = new List<int>();
            foreach (var d in ItemDB.All)
            {
                if (d.hidden || !d.land) continue;
                if (d.backdrop > 0) walls.Add(d.id);
                else if (d.substrate >= 0) beds.Add(d.id);
                else if (d.cat == ItemCat.Decor || d.cat == ItemCat.Plant) decor.Add(d.id);
                else if (d.cat == ItemCat.Care || d.cat == ItemCat.Supply) front.Insert(0, d.id);
                else front.Add(d.id);
            }
            const float GW = 6.2f, GH = 1.5f, GD = 0.9f;
            const int GL = 3, Per = 7;
            for (int g = 0; g < 2; g++)
            {
                var gb = new MB();
                TownArt.StoreShelf(gb, GW, GH, GD, GL, C("6a4a2c"), C("f0e2c0"), false);
                gb.Box(new Vector3(0, GH * 0.5f, 0), new Vector3(GW - 0.1f, GH - 0.1f, 0.04f), C("c8d8a8"));
                var gc = new Vector3(CX - 0.3f, 0, 29.3f + g * 3.0f);
                EnvArt.Obj("Gondola", gb, root, gc, 0, false);
                Solid(gc + new Vector3(0, GH * 0.5f, 0), new Vector3(GW, GH, GD));
                int next = 0;
                foreach (var face in new[] { -1f, 1f })
                {
                    var stock = g == 1 ? decor : face < 0 ? front : beds;
                    if (g == 0) next = 0;
                    int per = stock == beds ? Mathf.Max(5, (beds.Count + 2) / 3)
                        : stock == decor ? Mathf.Max(Per, (decor.Count + 5) / 6)
                        : Mathf.Max(Per, (front.Count + 2) / 3);
                    for (int lv = GL - 1; lv >= 0; lv--)
                        for (int i = 0; i < per && next < stock.Count; i++)
                        {
                            var p = new Vector3(gc.x - face * (i - (per - 1) * 0.5f) * (GW - 0.3f) / per, TownArt.ShelfY(GH, GL, lv),
                                gc.z + face * GD * 0.25f);
                            ShopItem(root, info, StoreScales, stock[next++], p, face > 0 ? 0
                                : 180, new Vector3(Mathf.Min(stock == beds ? 0.9f : 0.72f, (GW - 0.4f) / per), (GH - 0.2f) / GL - 0.1f,
                                    GD * 0.42f), GD * 0.25f + 0.014f);
                            yield return null;
                        }
                }
            }
            // the back walls on two ledges on the left
            {
                var led = new MB();
                const float GZ = 32.6f, GLen = 6.7f;
                led.RoundBox(new Vector3(0.03f, 1.12f, 0), new Vector3(0.05f, 1.6f, GLen + 0.2f), 0.02f, C("f0e2c0"), 1);
                for (int row = 0; row < 2; row++)
                {
                    float y = 0.52f + row * 0.75f;
                    led.RoundBox(new Vector3(0.14f, y, 0), new Vector3(0.2f, 0.035f, GLen), 0.01f, moss, 1);
                    led.RoundBox(new Vector3(0.24f, y - 0.012f, 0), new Vector3(0.02f, 0.075f, GLen), 0.006f, C("f0e2c0"), 1);
                }
                EnvArt.Obj("WallGallery", led, root, new Vector3(X0 + 0.02f, 0, GZ), 0, false);
                Solid(new Vector3(X0 + 0.14f, 1f, GZ), new Vector3(0.26f, 2f, GLen));
                int per = Mathf.Max(7, (walls.Count + 1) / 2);
                for (int i = 0; i < walls.Count; i++)
                {
                    ShopItem(root, info, StoreScales, walls[i],
                        new Vector3(X0 + 0.15f, 0.54f + (1 - i / per) * 0.75f, GZ + ((per - 1) * 0.5f - i % per) * 6.51f / per), 90,
                        new Vector3(5.18f / per, 0.54f, 0.17f), 0.137f);
                    yield return null;
                }
                Label(root, "BACK WALLS", new Vector3(X0 + 0.12f, 2.35f, GZ), 90, 0.32f, H("4a6a2c"));
            }
            // the counter
            var ct = new MB();
            TownArt.CounterTill(ct, 2.4f, moss, C("f0e2c0"));
            EnvArt.Obj("Counter", ct, root, new Vector3(X0 + 2.5f, 0, Z0 + 1.9f), 90);
            info.keepers.Add(new Keeper { pos = new Vector3(X0 + 1.3f, 0, Z0 + 1.9f), yaw = 90, look = 25, store = StoreScales,
                lines = new[]
                    { "Welcome to Scales & Tails! Mind the tail.",
                        "Everything here has lungs. Please don't pour water in. Except into the two by the back wall: those have a pool.",
                        "Crabs, shrimp, tiny fish: the best neighbours in the world. Newts: lovely, as long as nobody else has skin.",
                        "Lamp on one side, shade on the other. That's the whole secret.", "The gecko on the roof isn't for sale. I asked.",
                        "Frogs want fog. Dragons want beach. Easy.", "If you hear a chirp, that's lunch." } });
            Label(root, "Lamp, UV, water bowl, a place to hide. Then the animal!", new Vector3(X0 + 0.12f, 2.35f, Z0 + 2.2f), 90, 0.14f,
                H("4a5a2a"));
            EnvArt.Obj("Plant", EnvArt.PottedPlant(r, 1.3f), root, new Vector3(X0 + 0.7f, 0, Z0 + 4.0f), 0);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(r, 1.1f), root, new Vector3(X1 - 0.6f, 0, Z1 - 2.3f), 0);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(2.4f, 1.5f), moss, sand), root, new Vector3(CX, 0, Z0 + 1.3f), 0, false);
            // two boulders and cacti by the door
            foreach (var sd in new[] { -1f, 1f })
            {
                var p = new Vector3(CX + sd * 2.05f, 0, Z0 - 0.75f);
                EnvArt.Obj("DoorPlanter",
                    new MB().Also(m => m.RoundBox(new Vector3(0, 0.2f, 0), new Vector3(0.7f, 0.4f, 0.6f), 0.06f, C("a86a3c"), 1)), root, p,
                    0);
                var cac = Mats.MakeObj("BigCactus", PropArt.Get(sd < 0 ? PM.TPricklyPear : PM.TBarrelCactus), Mats.Vertex, root, true);
                cac.transform.localPosition = p + Vector3.up * 0.39f;
                cac.transform.localScale = Vector3.one * (sd < 0 ? 4.2f : 3.6f);
                cac.transform.localRotation = Quaternion.Euler(0, 160 + sd * 20, 0);
            }
        }

        static MB Also(this MB mb, System.Action<MB> f) { f(mb); return mb; }
    }
}
