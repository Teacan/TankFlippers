using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The stores on the ring road: Reef & Ripple, Sparky's Spares, Glass Act, Mega Mart, the gas station.</summary>
    public static partial class Locations
    {
        // ------------------------------------------------------------------ shared store helpers
        /// <summary>One thing for sale on a shelf: its model, a buy collider (IK.StoreItem) and a price tag.</summary>
        static void ShopItem(Transform root, LocInfo info, int store, int item, Vector3 pos, float yaw, Vector3 room, float front = -1f)
        {
            var d = ItemDB.Get(item);
            if (d == null) return;
            int idx = info.storeSlots.Count;
            var slot = new StoreSlot { store = store, item = item, pos = pos, yaw = yaw };
            info.storeSlots.Add(slot);
            var go = new GameObject("StoreItem" + idx);
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.layer = Layers.Interact;
            Mesh mesh;
            Bounds b;
            if (d.model != PM.None)
            {
                mesh = PropArt.Get(d.model);
                b = mesh.bounds;
            }
            else
            {
                // tools have no model of their own: a product box in the store's colours
                var bm = new MB();
                Color32 bc0 = d.cat == ItemCat.Tool ? C("2f6ab0") : C("b08850"), band = d.tool == ToolId.Washer ? C("ffd040") : C("ff8a3a");
                TownArt.ProductBox(bm, new Vector3(0.42f, 0.32f, 0.22f), bc0, band);
                mesh = bm.ToMesh("productbox");
                b = mesh.bounds;
            }
            float s = Mathf.Min(1.6f, room.x / Mathf.Max(0.01f, b.size.x), room.y / Mathf.Max(0.01f, b.size.y),
                room.z / Mathf.Max(0.01f, b.size.z));
            var vis = Mats.MakeObj("Vis", mesh, PropArt.Mat(d.model, true), go.transform);
            vis.layer = Layers.Interact;
            vis.transform.localScale = Vector3.one * s;
            vis.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s + 0.005f, -b.center.z * s);
            var col = go.AddComponent<BoxCollider>();
            col.size = Vector3.Max(new Vector3(b.size.x * s, b.size.y * s, b.size.z * s), new Vector3(0.22f, 0.16f, 0.2f));
            col.center = new Vector3(0, col.size.y * 0.5f, 0);
            var it = go.AddComponent<Interact>();
            it.kind = IK.StoreItem;
            it.id = idx;
            // price tag on the shelf edge below the item
            // (on a shelf the card clips onto the front lip; on a plinth it stands just in front of the item)
            float ty = front > 0 ? -0.04f : -0.035f;
            if (front <= 0) front = room.z * 0.5f + 0.02f;
            slot.card = PriceCard.Make(go.transform, new Vector3(0, ty, front), Mathf.Clamp(room.x * 0.8f, 0.17f, 0.24f), 0.092f);
        }

        /// <summary>A display tank with live fish of one species (local visuals) you can buy from (IK.StoreFish).</summary>
        static void FishTank(Transform root, LocInfo info, FishSpecies sp, TankSpec spec, Vector3 pos, float yaw, int count,
            bool feature = false, Biome biome = Biome.Desert, int props = 0, ScapeDef scape = null)
        {
            if (scape != null) spec = scape.Spec(spec);
            int idx = info.storeSlots.Count;
            var slot = new StoreSlot { store = sp.critter != null ? StoreScales : StoreFish, fish = sp.id, pos = pos, yaw = yaw };
            info.storeSlots.Add(slot);
            var tv = TankView.Build(root, spec, pos, yaw, 600 + info.storeTanks.Count);
            info.storeTanks.Add(tv.transform);
            if (spec.viv > 0) VivDisplay(tv, new System.Random(spec.seed), scape);
            else if (sp.critter != null) TerraDisplay(tv, biome, new System.Random(spec.seed), sp, count, props, scape);
            else
            {
                tv.SetWater(0.95f, 0f, spec.water);
                var lt = tv.gameObject.AddComponent<LocalTank>();
                lt.tank = tv;
                if (scape != null)
                {
                    lt.AddScape(scape);
                    if (!scape.open) lt.AddGear(EquipType.Light, PM.LightBar);
                    tv.SetLed(true, Color.white, 1f);
                }
                lt.AddFish(sp, count);
            }
            var it = tv.gameObject.AddComponent<Interact>();
            it.kind = IK.StoreFish;
            it.id = idx;
            // a price card on the stand
            float y = Mathf.Max(0.25f, spec.standHeight * 0.55f), z = spec.size.z * 0.5f + 0.09f;
            var card = new MB();
            card.RoundBox(Vector3.zero, new Vector3(0.62f, 0.26f, 0.012f), 0.02f, feature ? C("ffe9a8") : C("fffaf0"), 1);
            EnvArt.Obj("Card", card, tv.transform, new Vector3(0, y, z - 0.01f), 0, false);
            slot.tag = Label(tv.transform, "", new Vector3(0, y, z), 0, 0.085f, H("16303e"));
            slot.tag.rectTransform.sizeDelta = new Vector2(0.58f, 0.25f);
            slot.tag.enableAutoSizing = true;
            slot.tag.fontSizeMin = 0.4f;
            slot.tag.fontSizeMax = 0.92f;
        }

        static TankSpec Spec(Vector3 size, int frame, int stand, float sh, int sub, int bg, Water w, System.Random r)
            => new TankSpec { size = size, frame = frame, stand = stand, standHeight = sh, substrate = sub, background = bg, water = w,
                seed = r.Next() };

        static RoomStyle StoreStyle(string wallA, string wallB, int pattern, string floorA, string floorB, int floorType, string trim,
            ExtStyle ext)
            => new RoomStyle { wallA = H(wallA), wallB = H(wallB), wallPattern = pattern, floorA = H(floorA), floorB = H(floorB),
                floorType = floorType, height = 3.6f, trim = H(trim), ext = ext };

        /// <summary>The fish species a town store keeps in its display tanks (deterministic per seed).</summary>
        static List<FishSpecies> StoreFishList(System.Random r, Water water, int n, int maxRarity)
        {
            var pool = new List<FishSpecies>();
            foreach (var s in FishDB.All)
                if (s.cat == FishCat.Normal && s.water == water && (int)s.rarity <= maxRarity && s.rarity != Rarity.Legendary)
                    pool.Add(s);
            pool.Sort((a, b) => a.rarity != b.rarity ? a.rarity.CompareTo(b.rarity) : a.id.CompareTo(b.id));
            var res = new List<FishSpecies>();
            // a spread from cheap to fancy
            for (int i = 0; i < n && pool.Count > 0; i++)
            {
                int k = Mathf.Clamp(Mathf.FloorToInt((i + (float)r.NextDouble() * 0.9f) / n * pool.Count), 0, pool.Count - 1);
                res.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return res;
        }

        // ------------------------------------------------------------------ Reef & Ripple: fish, decor, plants, gravel
        static System.Collections.IEnumerator FishStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = 36f, X1 = 56f, Z0 = -10f, Z1 = 4f, CX = 46f;
            var ext = new ExtStyle { wall = 2, wallC = H("e8f6f4"), trim = H("1a8a9a"), roof = 1, awning = H("1a8a9a"), canopy = true,
                door = H("1a8a9a"), plinth = H("6a7a80") };
            // (the stock room behind: as deep as the lot allows)
            ext.plain = 2;
            var staff = new[] { new WingRoom(RoomKind.Stock, 42.4f, 50.4f, 46.1f) };
            Wing(root, info, Z0, 2.1f, 2.8f, ext, new WingLook { trim = H("1a8a9a"), door = C("1a8a9a"), leaves = true }, staff, 1120);
            DoorPlates(root, staff, Z0, C("ffd040"), H("1a4a5a"), "STAFF");
            var open = new List<Vector4> { new Vector4(0, 0, 2.2f, 2.7f) };
            WingDoors(open, X0, X1, staff);
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1),
                StoreStyle("bfe8f0", "a8dce8", 3, "e8f4f4", "c8e0e4", 1, "1a8a9a", ext), open,
                new List<Vector4> { new Vector4(0, -6f, 4f, 1.8f), new Vector4(0, 6f, 4f, 1.8f) });
            SignBoard(root, "REEF & RIPPLE", new Vector3(CX, 3.55f, Z1 + 0.25f), 0, new Vector2(6.4f, 1.0f), C("1a8a9a"), C("ffd040"),
                H("fffbe8"), 0.62f);
            SignBoard(root, "fish · decor · plants", new Vector3(CX, 2.85f, Z1 + 0.24f), 0, new Vector2(3.2f, 0.36f), C("fffbe8"),
                C("1a8a9a"), H("1a6a7a"), 0.2f);
            var lights = H("eaf8ff");
            StoreLamp(root, new Vector3(41f, 3.1f, -3f), lights, 10f, 1.0f);
            StoreLamp(root, new Vector3(51f, 3.1f, -3f), lights, 10f, 1.0f);
            StoreLamp(root, new Vector3(46f, 3.1f, -8f), H("bfe8ff"), 9f, 0.8f);
            for (int i = 0; i < 4; i++)
                EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f0f8f8")), root, new Vector3(39.5f + i * 4.6f, 3.6f, -3f), 0, false);

            var r = new System.Random(rng.Next());
            // freshwater wall: 6 tanks along the back
            var fresh = StoreFishList(r, Water.Fresh, 6, 2);
            for (int i = 0; i < fresh.Count; i++)
            {
                // every display tank shows off another floor and backdrop you can buy here
                int[] fs = { FloorArt.Moss, FloorArt.Cobbles, FloorArt.Litter, FloorArt.Black, FloorArt.Grass, FloorArt.Slate },
                    bs = { BackArt.Roots, BackArt.Slate, BackArt.Branches, BackArt.Midnight, BackArt.Bamboo, BackArt.Plants };
                r.Next(6);
                var spec = Spec(new Vector3(1.2f, 0.55f, 0.45f), i % 2 == 0 ? 0 : 6, 2, 0.8f, fs[i % 6], bs[i % 6], Water.Fresh, r);
                // (two of them are finished aquascapes)
                FishTank(root, info, fresh[i], spec, new Vector3(38.6f + i * 3.0f, 0, Z0 + 0.62f), 0, 4 + r.Next(4),
                    scape: i == 1 ? Scapes.All[1]
                        : i == 4 ? Scapes.All[2]
                        : null);
                yield return null;
            }
            Label(root, "FRESHWATER", new Vector3(CX, 2.75f, Z0 + 0.12f), 0, 0.36f, H("1a6a7a"));
            // saltwater wall on the right, under a blue light
            LoadProf.Mark("fresh");
            var salt = StoreFishList(r, Water.Salt, 3, 2);
            for (int i = 0; i < salt.Count; i++)
            {
                var spec = Spec(new Vector3(1.4f, 0.6f, 0.5f), 5, 2, 0.75f, i == 0 ? FloorArt.Coral
                    : i == 1 ? FloorArt.Seagrass
                    : FloorArt.White, i == 0 ? BackArt.Reef : i == 1 ? BackArt.Kelp : BackArt.Midnight, Water.Salt, r);
                FishTank(root, info, salt[i], spec, new Vector3(X1 - 0.65f, 0, -6.8f + i * 3.0f), -90, 3 + r.Next(3));
                yield return null;
            }
            Label(root, "SALTWATER", new Vector3(X1 - 0.12f, 2.75f, -3.8f), -90, 0.36f, H("2a5aa0"));
            StoreLamp(root, new Vector3(X1 - 1.5f, 2.6f, -3.8f), H("7ab8ff"), 7f, 1.0f);
            // the fish of the week: something rare on a gold stand in the middle of the floor
            var rare = StoreFishList(r, r.NextDouble() < 0.5 ? Water.Fresh : Water.Salt, 1, 3);
            if (rare.Count > 0 && rare[0].rarity < Rarity.Rare)
            {
                foreach (var s in FishDB.All) if (s.cat == FishCat.Normal && s.rarity == Rarity.Rare && s.water != Water.Brackish)
                {
                    if (s.critter == null) rare[0] = s;
                    if (r.NextDouble() < 0.3) break;
                }
            }
            if (rare.Count > 0)
            {
                var spec = Spec(new Vector3(1.4f, 0.7f, 0.6f), 3, 3, 0.65f, rare[0].water == Water.Salt ? FloorArt.Glacier : FloorArt.Moss,
                    rare[0].water == Water.Salt ? BackArt.Ice : BackArt.Waterfall, rare[0].water == Water.Salt ? Water.Salt : Water.Fresh,
                    r);
                FishTank(root, info, rare[0], spec, new Vector3(51.0f, 0, -6.4f), 0, 2, true);
                Label(root, "FISH OF THE WEEK", new Vector3(51.0f, 2.25f, -6.4f), 0, 0.28f, H("ff8a2a"));
            }
            LoadProf.Mark("salt+rare");
            yield return null;
            var items = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && d.cat == ItemCat.Plant && !PropArt.IsNatural(d.model))
                items.Add(d.id);
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && d.cat == ItemCat.Decor && !PropArt.IsNatural(d.model))
                items.Add(d.id);
            var scapes = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && PropArt.IsNatural(d.model)) scapes.Add(d.id);
            var beds = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && d.substrate >= 0) beds.Add(d.id);
            beds.Add(ItemDB.SaltMix);
            var food = ItemDB.All.Find(d => d.cat == ItemCat.Supply && d.model == PM.None);
            if (food != null) beds.Add(food.id);
            int next = 0;
            const float GW = 6f, GH = 1.5f, GD = 0.9f;
            const int GL = 3;
            foreach (var gz in new[] { -5.2f, -2.4f, 0.4f, -1.4f })
            {
                // the back one holds everything for the bottom of a tank, the next two plants and decor, the one on the right the pieces of
                // the aquascapes
                bool floors = gz < -4f, nat = gz == -1.4f;
                var stock = floors ? beds : nat ? scapes : items;
                int PerRow = floors ? 5 : nat ? Mathf.Max(7, (stock.Count + 5) / 6) : 7;
                if (floors || nat || gz == -2.4f) next = 0;
                var g = new MB();
                TownArt.StoreShelf(g, GW, GH, GD, GL, C("1a8a9a"), C("f4f0e4"), false);
                g.Box(new Vector3(0, GH * 0.5f, 0), new Vector3(GW - 0.1f, GH - 0.1f, 0.04f), C("cfe8ec"));
                var gc = new Vector3(nat ? 50.6f : 43.0f, 0, gz);
                if (nat)
                {
                    SignBoard(root, "AQUASCAPING", gc + new Vector3(0, GH + 0.34f, 0), 0, new Vector2(2.6f, 0.42f), C("2a5a3a"),
                        C("f4f0e4"), H("f4f0e4"), 0.3f);
                    SignBoard(root, "AQUASCAPING", gc + new Vector3(0, GH + 0.34f, -0.02f), 180, new Vector2(2.6f, 0.42f), C("2a5a3a"),
                        C("f4f0e4"), H("f4f0e4"), 0.3f);
                }
                EnvArt.Obj("Gondola", g, root, gc, 0, false);
                Solid(gc + new Vector3(0, GH * 0.5f, 0), new Vector3(GW, GH, GD));
                foreach (var face in new[] { 1f, -1f })
                    for (int lv = 0; lv < GL; lv++)
                        for (int k = 0; k < PerRow && next < stock.Count; k++)
                        {
                            float x = gc.x + (k - (PerRow - 1) * 0.5f) * (GW - 0.3f) / PerRow;
                            var p = new Vector3(x, TownArt.ShelfY(GH, GL, lv), gc.z + face * GD * 0.25f);
                            ShopItem(root, info, StoreFish, stock[next++], p, face > 0 ? 0
                                : 180, new Vector3(floors ? 0.9f : nat ? (GW - 0.4f) / PerRow : 0.74f, (GH - 0.2f) / GL - 0.1f, GD * 0.42f),
                                GD * 0.25f + 0.014f);
                            yield return null;
                        }
            }
            // the backdrop gallery on the left wall: a framed sample of every one, on three ledges
            {
                var led = new MB();
                const float GZ = -4.75f, GLen = 7.5f;
                led.RoundBox(new Vector3(0.03f, 1.33f, 0), new Vector3(0.05f, 2.2f, GLen + 0.2f), 0.02f, C("e6dcc4"), 1);
                for (int row = 0; row < 3; row++)
                {
                    float y = 0.42f + row * 0.7f;
                    led.RoundBox(new Vector3(0.14f, y, 0), new Vector3(0.2f, 0.035f, GLen), 0.01f, C("1a8a9a"), 1);
                    led.RoundBox(new Vector3(0.24f, y - 0.012f, 0), new Vector3(0.02f, 0.075f, GLen), 0.008f, C("f4f0e4"), 1);
                }
                EnvArt.Obj("BackdropWall", led, root, new Vector3(X0 + 0.02f, 0, GZ), 0, false);
                Solid(new Vector3(X0 + 0.14f, 1.2f, GZ), new Vector3(0.26f, 2.4f, GLen));
                var backs = new List<ItemDef>();
                foreach (var d in ItemDB.All) if (d.backdrop > 0 && !d.land) backs.Add(d);
                int per = Mathf.Max(8, (backs.Count + 2) / 3);
                for (int i = 0; i < backs.Count; i++)
                {
                    ShopItem(root, info, StoreFish, backs[i].id,
                        new Vector3(X0 + 0.15f, 0.44f + (2 - i / per) * 0.7f, GZ + ((per - 1) * 0.5f - i % per) * 7.36f / per), 90,
                        new Vector3(5.76f / per, 0.5f, 0.17f), 0.137f);
                    yield return null;
                }
                Label(root, "BACKDROPS", new Vector3(X0 + 0.12f, 2.72f, GZ), 90, 0.34f, H("1a6a7a"));
                StoreLamp(root, new Vector3(X0 + 1.7f, 2.7f, GZ), H("fff0d8"), 6f, 0.9f);
            }
            LoadProf.Mark("racks");
            var counter = new MB();
            TownArt.CounterTill(counter, 3.2f, C("1a8a9a"), C("f4f0e4"));
            EnvArt.Obj("Counter", counter, root, new Vector3(X0 + 2.7f, 0, 1.2f), 90);
            info.keepers.Add(new Keeper { pos = new Vector3(X0 + 1.5f, 0, 1.2f), yaw = 90, look = 20, store = StoreFish,
                lines = new[] { "Welcome to Reef & Ripple!", "Bags are free. Fish are not.", "Please don't tap the glass.",
                    "Fresh stock every morning!", "Hold a bag and buy more of the same: same bag!" } });
            Label(root, "Buy fish right out of the tanks. Same fish again? Same bag!", new Vector3(X0 + 0.12f, 2.3f, 1.2f), 90, 0.16f,
                H("1a5a6a"));
            // decoration: posters, plants, bubble columns, a rug
            HangPicture(root, "bay", 1.2f, Frame.Poster, new Vector3(X0 + 0.01f, 1.6f, 3.2f), Quaternion.Euler(0, 90, 0));
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.3f), root, new Vector3(X1 - 0.8f, 0, Z1 - 0.8f), 0);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.1f), root, new Vector3(X1 - 2.6f, 0, Z1 - 0.7f), 0);
            WovenRug(root, "wave", 2.6f, new Vector3(CX, 0, Z1 - 1.2f));
            var bub = new MB();
            foreach (var bx in new[] { -1.6f, 1.6f })
            {
                bub.Cylinder(new Vector3(bx, 0, 0), 0.2f, 0.28f, 0.28f, 16, C("2a3040"));
                bub.Cylinder(new Vector3(bx, 0.2f, 0), 1.7f, 0.2f, 0.2f, 16, G("40c8ff"));
                bub.Cylinder(new Vector3(bx, 1.9f, 0), 0.12f, 0.26f, 0.26f, 16, C("2a3040"));
            }
            EnvArt.Obj("BubbleColumns", bub, root, new Vector3(CX, 0, 2.5f), 0);
            // a school of hanging fish mobiles
            var mob = new MB();
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(40f + i * 3.6f, 2.7f + (i % 2) * 0.2f, -4.5f + (i % 3) * 1.2f);
                mob.Cylinder(p + new Vector3(0, 0.5f, 0), 0.4f, 0.005f, 0.005f, 4, C("a8acb4"));
                mob.Push(p, Quaternion.Euler(0, 0, 90));
                TownArt.FishStatue(mob, Vector3.zero, 0.22f, TownArt.CarColors[i * 2 % TownArt.CarColors.Length]);
                mob.Pop();
            }
            EnvArt.Obj("Mobiles", mob, root, Vector3.zero, 0, false);
            // cars parked out front
            for (int i = 0; i < 6; i++)
            {
                if (i == 2 || i == 3 || rng.NextDouble() < 0.45) continue; // keep the walk to the door clear
                ParkedCar(new Vector3(38.85f + i * 2.7f, 0, 8.0f), rng.NextDouble() < 0.5 ? 0 : 180, rng);
            }
            // palms either side of the door (nature pack only; their own Random)
            if (NatureArt.Has)
                foreach (var px in new[] { 33.6f, 58.4f })
                {
                    var pr = new System.Random((int)(px * 10));
                    var pp = V(px, 6.2f);
                    Put(NatureArt.Tree(NatureArt.Kind.Palm, pr, false, 0.85f), pp, pr.Next(360));
                    Solid(pp + Vector3.up, new Vector3(0.4f, 2f, 0.4f));
                }
        }

        // ------------------------------------------------------------------ Sparky's Spares: equipment, spare parts, repairs
        static void ElectroStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = -66f, X1 = -46f, Z0 = 27f, Z1 = 41f, CX = -56f;
            var ext = new ExtStyle { wall = 1, wallC = H("c8644a"), wallC2 = H("e0d8cc"), trim = H("2a2c34"), roof = 1,
                awning = H("ffd040"), canopy = true, door = H("ffd040"), plinth = H("5a5e66") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1),
                StoreStyle("f0ece4", "e0dcd4", 0, "5a5e66", "4a4e56", 2, "ffd040", ext),
                new List<Vector4> { new Vector4(1, 0, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(1, -6f, 4f, 1.8f), new Vector4(1, 6f, 4f, 1.8f) });
            SignBoard(root, "SPARKY'S SPARES", new Vector3(CX, 3.55f, Z0 - 0.25f), 180, new Vector2(7.2f, 1.0f), C("2a2c34"), C("ffd040"),
                H("ffd040"), 0.6f, true);
            SignBoard(root, "pumps · heaters · lights · repairs", new Vector3(CX, 2.85f, Z0 - 0.24f), 180, new Vector2(4.2f, 0.36f),
                C("ffd040"), C("2a2c34"), H("2a2c34"), 0.2f);
            StoreLamp(root, new Vector3(-61f, 3.1f, 34f), H("fff4e0"), 10f, 1.0f);
            StoreLamp(root, new Vector3(-51f, 3.1f, 34f), H("fff4e0"), 10f, 1.0f);
            for (int i = 0; i < 4; i++)
                EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("e8e8e0")), root, new Vector3(-62.5f + i * 4.6f, 3.6f, 34f), 0, false);
            // back wall: equipment + spare parts
            var equip = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && d.cat == ItemCat.Equipment) equip.Add(d.id);
            equip.Insert(0, ItemDB.SpareParts); // first: the shelf has only so many places
            {
                const float W = 8.4f, Hh = 2.1f, D = 0.55f;
                const int L = 3, Per = 6;
                var sh = new MB();
                TownArt.StoreShelf(sh, W, Hh, D, L, C("2a2c34"), C("d8d4cc"));
                var sc = new Vector3(-58f, 0, Z1 - 0.4f);
                EnvArt.Obj("WallShelf", sh, root, sc, 180, false);
                Solid(sc + new Vector3(0, Hh * 0.5f, 0), new Vector3(W, Hh, D));
                int n = 0;
                for (int lv = 0; lv < L; lv++)
                    for (int k = 0; k < Per && n < equip.Count; k++)
                    {
                        var p = new Vector3(sc.x - (k - (Per - 1) * 0.5f) * (W - 0.4f) / Per, TownArt.ShelfY(Hh, L, lv), sc.z - 0.04f);
                        ShopItem(root, info, StoreElectro, equip[n++], p, 180, new Vector3(1.1f, (Hh - 0.2f) / L - 0.12f, D * 0.7f),
                            D * 0.5f - 0.04f + 0.014f);
                    }
                Label(root, "EQUIPMENT", new Vector3(sc.x, Hh + 0.35f, sc.z - 0.1f), 180, 0.3f, H("2a2c34"));
            }
            // left wall: tool upgrades on a pegboard shelf
            var tools = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && d.cat == ItemCat.Tool) tools.Add(d.id);
            {
                const float W = 7.5f, Hh = 1.6f, D = 0.5f;
                const int L = 2, Per = 5;
                var pb = new MB();
                TownArt.Pegboard(pb, W, 1.2f, C("c8a070"));
                EnvArt.Obj("Pegboard", pb, root, new Vector3(X0 + 0.12f, 2.25f, 34.5f), 90, false);
                var sh = new MB();
                TownArt.StoreShelf(sh, W, Hh, D, L, C("2a2c34"), C("d8d4cc"), false);
                var sc = new Vector3(X0 + 0.4f, 0, 34.5f);
                EnvArt.Obj("ToolShelf", sh, root, sc, 90, false);
                Solid(sc + new Vector3(0, Hh * 0.5f, 0), new Vector3(D, Hh, W));
                int n = 0;
                for (int lv = 0; lv < L; lv++)
                    for (int k = 0; k < Per && n < tools.Count; k++)
                    {
                        var p = new Vector3(sc.x + 0.04f, TownArt.ShelfY(Hh, L, lv), sc.z + (k - (Per - 1) * 0.5f) * (W - 0.4f) / Per);
                        ShopItem(root, info, StoreElectro, tools[n++], p, 90, new Vector3(1.1f, (Hh - 0.2f) / L - 0.12f, D * 0.7f),
                            D * 0.5f - 0.04f + 0.014f);
                    }
                Label(root, "TOOL UPGRADES", new Vector3(X0 + 0.15f, 3.2f, 34.5f), 90, 0.3f, H("2a2c34"));
            }
            // right wall: a wall of TVs
            var tvs = new MB();
            TownArt.TvWall(tvs, 4, 2, rng);
            EnvArt.Obj("TvWall", tvs, root, new Vector3(X1 - 0.12f, 0, 36.5f), -90, false);
            // repair desk with the technician behind it
            info.repairDesk = new Vector3(-50.5f, 0, 37.2f);
            var desk = new MB();
            desk.Box(new Vector3(0, 0.95f, 0), new Vector3(2.6f, 0.08f, 1.0f), C("8a6a4a"));
            foreach (var x in new[] { -1.2f, 1.2f }) desk.Box(new Vector3(x, 0.47f, 0), new Vector3(0.1f, 0.94f, 0.9f), C("2a2c34"));
            desk.Box(new Vector3(0, 0.5f, 0.45f), new Vector3(2.4f, 0.8f, 0.04f), C("ffd040"));
            desk.RoundBox(new Vector3(-0.8f, 1.08f, -0.2f), new Vector3(0.36f, 0.18f, 0.3f), 0.03f, C("3a3a44"), 1);   // soldering station
            desk.Box(new Vector3(-0.8f, 1.12f, -0.04f), new Vector3(0.2f, 0.06f, 0.01f), G("ff6a3a"));
            desk.Cylinder(new Vector3(0.6f, 0.99f, -0.1f), 0.5f, 0.015f, 0.015f, 6, C("5a5e66"));                       // magnifier lamp
            desk.Torus(new Vector3(0.6f, 1.5f, 0.05f), 0.12f, 0.02f, 14, 4, C("5a5e66"));
            desk.Disc(new Vector3(0.6f, 1.5f, 0.05f), 0.11f, 14, Vector3.up, G("fff0c0"));
            for (int i = 0; i < 4; i++) desk.Sphere(new Vector3(0.1f + i * 0.12f, 1.0f, 0.2f), 0.03f, TownArt.CarColors[i], 4, 6);
            Station(root, IK.RepairDesk, desk, info.repairDesk, 180, "PARTS COUNTER", H("ffd040"));
            info.keepers.Add(new Keeper { pos = info.repairDesk + new Vector3(0, 0, 1.0f), yaw = 180, look = 21, store = StoreElectro,
                lines = new[] { "Broken pump? Hand it over.", "I fix anything that hums.",
                    "Bring broken gear here, I'll fix it on the spot.", "Don't lick the batteries." } });
            // till by the door
            var till = new MB();
            TownArt.CounterTill(till, 2.6f, C("2a2c34"), C("ffd040"));
            EnvArt.Obj("Counter", till, root, new Vector3(-62.0f, 0, 30.2f), 90);
            info.keepers.Add(new Keeper { pos = new Vector3(-63.2f, 0, 30.2f), yaw = 90, look = 22, store = StoreElectro,
                lines = new[] { "Welcome to Sparky's!", "If it hums, we sell it.", "Batteries not included. Ever.",
                    "Cheaper than online, and no waiting!" } });
            // the workshop where hopeless cases go, in the back corner
            Cubby(root, Rect.MinMaxRect(X0, 38.45f, -62.35f, Z1), 2.8f, 2 | 8, 2, -63.4f, "e8e0d0", "2a2c34", "WORKSHOP");
            Piece(root, "RStock", new Vector3(X0 + 1.1f, 0, Z1 - 0.29f), 180, 1f, Box(2.0f, 2.05f, 0.54f));
            Piece(root, "RCoffee", new Vector3(X0 + 0.31f, 0, 39.3f), 90, 1f, Box(1.24f, 0.9f, 0.58f));
            // clutter: cable reels, boxes, a neon OPEN in the window
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(0.8f, 0.6f, 0.6f), C("b08850")), root, new Vector3(-48f, 0, 39.5f), 15);
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(0.6f, 0.5f, 0.6f), C("a07840")), root, new Vector3(-48.2f, 0.6f, 39.6f), 40);
            var reel = new MB();
            foreach (var x in new[] { -0.3f, 0.3f })
            {
                reel.Push(new Vector3(x, 0.5f, 0), Quaternion.Euler(0, 0, 90));
                reel.Cylinder(new Vector3(0, -0.06f, 0), 0.12f, 0.5f, 0.5f, 18, C("b08050"));
                reel.Pop();
            }
            reel.Push(new Vector3(0, 0.5f, 0), Quaternion.Euler(0, 0, 90));
            reel.Cylinder(new Vector3(0, -0.3f, 0), 0.6f, 0.38f, 0.38f, 18, C("e84a4a"));
            reel.Pop();
            EnvArt.Obj("CableReel", reel, root, new Vector3(-53.5f, 0, 39.8f), 0);
            var neon = new MB();
            neon.RoundBox(Vector3.zero, new Vector3(1.2f, 0.5f, 0.04f), 0.08f, C("1a1a22"), 1);
            EnvArt.Obj("Neon", neon, root, new Vector3(-50f, 1.8f, Z0 + 0.3f), 180, false);
            Label(root, "OPEN", new Vector3(-50f, 1.8f, Z0 + 0.27f), 180, 0.34f, H("ff4fa0"), true);
            WovenRug(root, "stripe", 2.6f, new Vector3(CX, 0, Z0 + 1.2f), 180);
        }

        // ------------------------------------------------------------------ Glass Act: tanks and custom builds
        static void GlassStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = 102f, X1 = 128f, Z0 = -14f, Z1 = 4f, PX = 116f;
            var ext = new ExtStyle { wall = 4, wallC = H("dfe6ea"), trim = H("2a6ab0"), roof = 1, canopy = false, door = H("2a6ab0"),
                plinth = H("5a6a7a") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1),
                StoreStyle("f4f6f8", "e4e8ec", 0, "c8ccd0", "b8bcc0", 2, "2a6ab0", ext),
                new List<Vector4> { new Vector4(0, -7f, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(0, -2f, 4f, 2.0f), new Vector4(0, -11f, 1.6f, 1.6f) });
            SignBoard(root, "GLASS ACT", new Vector3(X0 + 6f, 3.6f, Z1 + 0.25f), 0, new Vector2(5.0f, 1.0f), C("2a6ab0"), C("bfe6f0"),
                H("ffffff"), 0.66f);
            SignBoard(root, "custom aquariums and terrariums · any size", new Vector3(X0 + 6f, 2.95f, Z1 + 0.24f), 0,
                new Vector2(4.4f, 0.34f), C("ffffff"), C("2a6ab0"), H("2a5a8a"), 0.18f);
            // a (closed) roll-up workshop door on the front
            var roll = new MB();
            roll.Box(new Vector3(0, 1.7f, 0), new Vector3(4.2f, 3.4f, 0.06f), C("a8b0bc"));
            for (float y = 0.2f; y < 3.4f; y += 0.22f) roll.Box(new Vector3(0, y, 0.035f), new Vector3(4.2f, 0.03f, 0.01f), C("8a929e"));
            roll.Box(new Vector3(0, 3.45f, 0.05f), new Vector3(4.6f, 0.2f, 0.2f), C("2a6ab0"));
            EnvArt.Obj("RollDoor", roll, root, new Vector3(123f, 0, Z1 + 0.2f), 0, false);
            StoreLamp(root, new Vector3(108f, 3.1f, -5f), H("f4f8ff"), 11f, 1.1f);
            StoreLamp(root, new Vector3(122f, 3.1f, -6f), H("fff4e0"), 11f, 1.0f);
            for (int i = 0; i < 2; i++)
                EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f0f0f0")), root, new Vector3(105.5f + i * 6f, 3.6f, -5f), 0, false);
            // glass partition between showroom and workshop, open at the front
            var part = new MB();
            part.Box(new Vector3(0, 0.5f, 0), new Vector3(0.14f, 1.0f, 12.6f), C("2a6ab0"));
            for (float z = -6.2f; z <= 6.21f; z += 2.1f) part.Box(new Vector3(0, 1.8f, z), new Vector3(0.1f, 3.6f, 0.08f), C("2a6ab0"));
            var pc = new Vector3(PX, 0, Z0 + 6.4f);
            EnvArt.Obj("Partition", part, root, pc, 0, false);
            Solid(pc + new Vector3(0, 1.8f, 0), new Vector3(0.16f, 3.6f, 12.6f));
            var pg = new MB();
            pg.Box(new Vector3(0, 2.3f, 0), new Vector3(0.02f, 2.6f, 12.5f), new Color32(255, 255, 255, 255));
            var pgo = Mats.MakeObj("PartitionGlass", pg.ToMesh("partglass"), Mats.Glass(), root, false);
            pgo.transform.localPosition = pc;
            // showroom tanks with fish
            var r = new System.Random(rng.Next());
            var t1 = TankView.Build(root, Spec(new Vector3(2.2f, 0.7f, 0.6f), 1, 1, 0.65f, FloorArt.Grass, BackArt.Plants, Water.Fresh, r),
                new Vector3(106f, 0, Z0 + 0.75f), 0, 650);
            var t2 = TankView.Build(root, Spec(new Vector3(1.6f, 0.9f, 0.7f), 5, 4, 0.5f, FloorArt.Coral, BackArt.Reef, Water.Salt, r),
                new Vector3(111.5f, 0, Z0 + 0.85f), 0, 651);
            foreach (var (tv, w) in new[] { (t1, Water.Fresh), (t2, Water.Salt) })
            {
                tv.SetWater(0.95f, 0f, w);
                var lt = tv.gameObject.AddComponent<LocalTank>();
                lt.tank = tv;
                var sp = StoreFishList(r, w, 2, 1);
                foreach (var s in sp) lt.AddFish(s, 4);
                info.storeTanks.Add(tv.transform);
                PropView.Create(PM.Driftwood, tv.decorRoot, false, false).transform.localPosition = new Vector3(-0.4f, tv.baseY, 0);
                PropView.Create(w == Water.Salt ? PM.BrainCoral : PM.AmazonSword, tv.decorRoot, false, false).transform.localPosition =
                    new Vector3(0.35f, tv.baseY, -0.05f);
            }
            Label(root, "BUILT HERE", new Vector3(109f, 2.6f, Z0 + 0.12f), 0, 0.34f, H("2a6ab0"));
            // stock tanks in their boxes along the partition
            var stock = new List<int> { ItemDB.TankNano, ItemDB.TankStd, ItemDB.TankBig, ItemDB.TankReef, ItemDB.TableCase };
            var plinth = new MB();
            plinth.Box(new Vector3(0, 0.1f, 0), new Vector3(1.4f, 0.2f, 10.6f), C("2a3040"));
            EnvArt.Obj("Plinth", plinth, root, new Vector3(PX - 1.0f, 0, -6.6f), 0);
            for (int i = 0; i < stock.Count; i++)
                ShopItem(root, info, StoreGlass, stock[i], new Vector3(PX - 1.0f, 0.2f, -10.8f + i * 2.1f), -90,
                    new Vector3(1.0f, 0.7f, 0.9f));
            // the custom-tank counter with the preview podium in front of it
            info.glassPreview = new Vector3(109f, 0, -6.2f);
            var pod = new MB();
            TownArt.Podium(pod, 2.0f);
            EnvArt.Obj("Podium", pod, root, info.glassPreview, 0);
            info.tankCounter = new Vector3(103.6f, 0, -6.2f);
            var cmb = new MB();
            TownArt.CounterTill(cmb, 2.4f, C("2a6ab0"), C("f4f6f8"));
            // a tablet with the designer on it
            cmb.Box(new Vector3(-0.3f, 1.35f, 0), new Vector3(0.7f, 0.45f, 0.04f), C("1a1a22"));
            cmb.Box(new Vector3(-0.3f, 1.35f, 0.022f), new Vector3(0.62f, 0.37f, 0.005f), G("40e0ff"));
            Station(root, IK.TankCounter, cmb, info.tankCounter, 90, "CUSTOM TANKS", H("40e0ff"));
            info.keepers.Add(new Keeper { pos = info.tankCounter + new Vector3(-1.0f, 0, 0), yaw = 90, look = 23, store = StoreGlass,
                lines = new[] { "Welcome to Glass Act!", "Any size, any style. Tell me your dream tank.",
                    "Custom tanks are built while you wait.", "Mind the silicone, it's still wet." } });
            // workshop: glass rack, cutting table, the build bay where orders come together
            var rack = new MB();
            TownArt.GlassRack(rack, 6);
            EnvArt.Obj("GlassRack", rack, root, new Vector3(126.4f, 0, -4.5f), 90);
            var cut = new MB();
            TownArt.CuttingTable(cut);
            EnvArt.Obj("CuttingTable", cut, root, new Vector3(121.5f, 0, -1.6f), 0);
            info.buildBay = new Vector3(122f, 0, -10.6f);
            var bay = new MB();
            TownArt.BuildBay(bay);
            EnvArt.Obj("BuildBay", bay, root, info.buildBay, 0, false);
            Solid(info.buildBay + new Vector3(0, 0.1f, 0), new Vector3(3.4f, 0.2f, 2.0f));
            info.glassBay = new Vector3(119.0f, 0, -7.4f);
            var pad = new MB();
            pad.Box(new Vector3(0, 0.005f, 0), new Vector3(1.8f, 0.01f, 1.6f), C("ffd040"));
            pad.Box(new Vector3(0, 0.008f, 0), new Vector3(1.6f, 0.01f, 1.4f), C("3a3a44"));
            EnvArt.Obj("PickupPad", pad, root, info.glassBay, 0, false);
            Label(root, "PICK-UP", info.glassBay + new Vector3(0, 0.02f, 0.9f), 0, 0.2f, H("ffd040")).transform.localRotation =
                Quaternion.Euler(90, 180, 0);
            info.keepers.Add(new Keeper { pos = new Vector3(123.9f, 0, -8.9f), yaw = -135, look = 24, store = StoreGlass,
                lines = new[] { "Measure twice, cut once.", "Silicone is drying. Don't poke it.",
                    "Your tank will be on the pad when it's done.", "I've cut myself zero times. Today." } });
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(1.0f, 0.8f, 1.0f), C("b08850")), root, new Vector3(126.5f, 0, -12.6f), 10);
            EnvArt.Obj("Barrel", EnvArt.Barrel(C("2a6ab0")), root, new Vector3(126.6f, 0, -0.8f), 0);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.2f), root, new Vector3(X0 + 0.7f, 0, Z1 - 0.7f), 0);
            // a Glass Act van in the yard
            CarArt.Park(townSolids, CarArt.Full(3, C("2a6ab0"), CarArt.Extra.Luggage), new Vector3(124f, 0, 8.3f) + lotOff,
                Quaternion.Euler(0, 90, 0));
            Solid(new Vector3(124f, 0.75f, 8.3f), new Vector3(4.6f, 1.5f, 1.8f));
        }

        // ------------------------------------------------------------------ Mega Mart (across Main Street from Reef & Ripple)
        static void MegaMart(Transform root, System.Random rng)
        {
            var mm = new MB();
            TownArt.Storefront(mm, rng, 32f, 14f, 2, C("f4f2ec"), C("e84a4a"), C("e84a4a"), true, false);
            var at = new Vector3(47f, 0, 45.2f);
            Put(mm, at, 180);
            Solid(at + new Vector3(0, 3f, 7f), new Vector3(32f, 6f, 14f));
            SignBoard(root, "MEGA MART", at + new Vector3(0, 7.4f, -0.4f), 180, new Vector2(9f, 1.8f), C("e84a4a"), C("ffd040"),
                H("fff8e8"), 1.0f);
            SignBoard(root, "open 24/7 · everything · probably", at + new Vector3(0, 3.6f, -0.35f), 180, new Vector2(7f, 0.5f), C("2a2c34"),
                C("e84a4a"), H("ffd040"), 0.24f);
            var tr = new MB();
            for (int i = 0; i < 5; i++)
            {
                tr.Box(new Vector3(i * 0.35f, 0.55f, 0), new Vector3(0.55f, 0.4f, 0.8f), C("a8acb4"));
                tr.Box(new Vector3(i * 0.35f, 0.15f, 0), new Vector3(0.5f, 0.05f, 0.75f), C("5a5e66"));
                tr.Box(new Vector3(i * 0.35f, 0.85f, -0.42f), new Vector3(0.5f, 0.04f, 0.04f), C("e84a4a"));
            }
            Put(tr, new Vector3(33.5f, 0, 42.6f), 90);
            Solid(new Vector3(34.2f, 0.5f, 42.6f), new Vector3(2.2f, 1f, 1.2f));
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 11; i++)
                {
                    if (rng.NextDouble() < 0.4) continue;
                    // (Scales & Tails; the same random numbers as ever)
                    if (32.85f + i * 2.7f > ScalesLot.xMin - 2f)
                    {
                        rng.Next();
                        rng.Next();
                        continue;
                    }
                    ParkedCar(new Vector3(32.85f + i * 2.7f, 0, row == 0 ? 29.0f : 37.6f), row == 0 ? 180 : 0, rng);
                }
        }

        static void GasStation(Transform root, LocInfo info, System.Random rng)
        {
            var gs = new MB();
            TownArt.GasStation(gs, Vector3.zero);
            var at = new Vector3(120.9f, 0, 30.5f);
            Put(gs, at);
            foreach (var x in new[] { -4.5f, 4.5f }) foreach (var z in new[] { -2.5f, 2.5f })
                Solid(at + new Vector3(x, 2.4f, z), new Vector3(0.4f, 4.8f, 0.4f));
            foreach (var z in new[] { -1.6f, 1.6f }) Solid(at + new Vector3(0, 0.9f, z), new Vector3(4.4f, 1.8f, 0.6f));
            var kiosk = new MB();
            TownArt.Storefront(kiosk, rng, 10f, 6f, 1, C("f4f2ec"), C("e8403a"), C("e8403a"), true);
            Put(kiosk, at + new Vector3(0, 0, 10.5f), 180);
            Solid(at + new Vector3(0, 2f, 13.5f), new Vector3(10f, 4f, 6f));
            SignBoard(root, "FUEL UP", at + new Vector3(0, 5.15f, -3.8f), 180, new Vector2(4f, 0.6f), C("e8403a"), C("f4f2ec"), H("ffffff"),
                0.42f);
            CarWash(root, info, new Vector3(104.7f, 0, 28.8f));
        }

        /// <summary>The Soapy Whale beside the pumps: in from the street, out at the back and round to the road again.</summary>
        static void CarWash(Transform root, LocInfo info, Vector3 at)
        {
            var mb = new MB();
            WashArt.Bay(mb);
            Put(mb, at);
            // asphalt from the street through the bay, round the back and past the pumps, with arrows
            var ground = new MB();
            WashArt.Apron(ground, 101.3f - at.x, 113.9f - at.x, 127.9f - at.x, 20.5f - at.z, 25.6f - at.z, 46.2f - at.z);
            Put(ground, at);
            info.hasWash = true;
            info.wash = at + lotOff;
            info.washYaw = 0;
            float x = WashArt.HalfW, z = WashArt.HalfL, h = WashArt.High;
            foreach (float s in new[] { -1f, 1f })
            {
                Solid(at + new Vector3(s * x, 0.6f, 0), new Vector3(0.2f, 1.2f, z * 2f));
                foreach (float e in new[] { -1f, 1f }) Solid(at + new Vector3(s * x, h * 0.5f, e * z), new Vector3(0.36f, h, 0.36f));
            }
            Solid(at + new Vector3(-x - 0.5f, 0.5f, 0.2f), new Vector3(0.6f, 1f, 3.6f));
            Label(root, "THE SOAPY WHALE", at + new Vector3(0, h + 0.09f, -z - 0.21f), 180, 0.5f, H("ffffff"));
            Label(root, "BYE-BYE, MUD!", at + new Vector3(0, h + 0.09f, z + 0.21f), 0, 0.5f, H("ffffff"));
            // the board with the price, by the way in
            var pole = new MB();
            pole.Box(new Vector3(0, 1.3f, 0), new Vector3(0.12f, 2.6f, 0.12f), C("a8acb4"));
            var sign = at + new Vector3(x + 0.75f, 0, -z - 0.4f);
            Put(pole, sign);
            SignBoard(root, "CAR WASH  $" + World.WashPrice, sign + new Vector3(0, 2.5f, -0.08f), 180, new Vector2(1.9f, 0.46f), C("ff7ab0"),
                C("ffffff"), H("ffffff"), 0.3f);
            SignBoard(root, "Drive in, stop, sing along", sign + new Vector3(0, 2.0f, -0.08f), 180, new Vector2(1.9f, 0.34f), C("1f3a6e"),
                C("ffffff"), H("ffffff"), 0.17f);
        }
    }
}
