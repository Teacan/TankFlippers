using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>One piece of a glued-together decor creation, relative to the creation's origin.</summary>
    public struct Part { public int item; public Vector3 pos; public Quaternion rot; }

    /// <summary>A spot on a shop shelf. Props on it carry <c>slot = Workshop.ShelfMark(index)</c>.</summary>
    public struct ShelfSlot
    {
        public Vector3 pos;
        public float yaw;
        public bool sale;
        public int shelf;
    }

    /// <summary>Shared rules for the workshop: the cleaning table, the Decor Studio, shop shelves.
    /// Pure functions of replicated state, so server and clients agree.</summary>
    public static class Workshop
    {
        // ------------------------------------------------------------------ cleaning table
        /// <summary>Top centre of the velvet turntable, in the table's local space.</summary>
        public static readonly Vector3 Turntable = new Vector3(0, 0.895f, 0.04f);

        public static Vector3 MeshCentre(PropRt p)
        {
            var m = p.v.mf != null ? p.v.mf.sharedMesh : null;
            return m != null ? m.bounds.center * p.def.scale : Vector3.up * 0.05f;
        }

        public static float Radius(PropRt p)
        {
            var m = p.v.mf != null ? p.v.mf.sharedMesh : null;
            return m != null ? m.bounds.extents.magnitude * p.def.scale : 0.1f;
        }

        /// <summary>Where the gimbal holds an object: its mesh centre floats just above the turntable.</summary>
        public static Vector3 HoldCentre(PropRt table, PropRt item) =>
            table.T.TransformPoint(Turntable + Vector3.up * (0.03f + Radius(item) * 0.92f));

        /// <summary>The prop pivot that puts the mesh centre of <paramref name="item"/> at <paramref name="centre"/>.</summary>
        public static Vector3 PivotFor(PropRt item, Vector3 centre, Quaternion rot) => centre - rot * MeshCentre(item);

        /// <summary>Objects that go in the table's gimbal: anything that can get dirty and fits.</summary>
        public static bool TableOk(PropRt p) => PlayerTools.CanInspect(p) && Radius(p) < 0.5f;

        /// <summary>The object held in this cleaning table's gimbal (null = none).</summary>
        public static PropRt TableItem(World w, PropRt table)
        {
            if (table == null || table.v == null) return null;
            var axis = table.T.TransformPoint(Turntable);
            PropRt best = null;
            float bestD = 0.16f;
            foreach (var p in w.props.Values)
            {
                if (p == table || p.holder != World.NoOne || p.flying || p.tank >= 0 || p.v == null || p.def.model == PM.CleanTable)
                    continue;
                var c = p.T.position + p.T.rotation * MeshCentre(p);
                var d = c - axis;
                if (d.y < -0.02f || d.y > 0.8f) continue;
                float flat = new Vector2(d.x, d.z).magnitude;
                if (flat < bestD) { bestD = flat; best = p; }
            }
            return best;
        }

        /// <summary>The cleaning table this prop sits in (null = not on one).</summary>
        public static PropRt TableOf(World w, PropRt item)
        {
            foreach (var t in w.props.Values)
                if (t.def.model == PM.CleanTable && t.holder == World.NoOne && TableItem(w, t) == item) return t;
            return null;
        }

        // ------------------------------------------------------------------ Decor Studio
        /// <summary>Can go into a creation: decor, plants, junk (a boot planter is art) and other creations.</summary>
        public static bool Gluable(PropRt p) => p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant || ItemDB.IsJunk(p.def.id);

        public const int MaxParts = 8;

        /// <summary>Pieces lying on the Decor Studio's work mat.</summary>
        public static List<PropRt> DecoPieces(World w)
        {
            var list = new List<PropRt>();
            var st = w.info?.decoTable;
            if (st == null) return list;
            foreach (var p in w.props.Values)
            {
                if (p.holder != World.NoOne || p.flying || p.tank >= 0 || p.v == null || !Gluable(p)) continue;
                var lp = st.InverseTransformPoint(p.T.position);
                if (Mathf.Abs(lp.x) < 0.82f && lp.z > -0.4f && lp.z < 0.46f && lp.y > DecoTop - 0.05f && lp.y < DecoTop + 0.7f) list.Add(p);
            }
            return list;
        }

        public const float DecoTop = 0.9f;

        public static int Value(PropRt p)
        {
            // what's left on the tray
            if (p.def.cat == ItemCat.Care) return Mathf.RoundToInt(p.def.price * Shelves.Units(p) / (float)Mathf.Max(1, p.def.units));
            if (p.parts == null) return p.def.price;
            float v = 0;
            foreach (var pt in p.parts)
            {
                var d = ItemDB.Get(pt.item);
                if (d != null) v += d.price;
            }
            return Mathf.RoundToInt(v * 1.25f);
        }

        public static int Beauty(PropRt p)
        {
            if (p.parts == null) return p.def.beauty;
            int b = 2;
            foreach (var pt in p.parts)
            {
                var d = ItemDB.Get(pt.item);
                if (d != null) b += d.beauty;
            }
            return Mathf.Min(20, b);
        }

        public static string Name(PropRt p) => p.parts != null ? CreationName(p.parts)
            : p.def.model == PM.EggNest && p.count > 0 ? Nests.Name(p.content, p.count)
            : p.def.name;

        /// <summary>"Lava Castle", "Rubber Shipwreck", "Triple Rock": the second-priciest piece names the biggest one.</summary>
        public static string CreationName(List<Part> parts)
        {
            if (parts == null || parts.Count == 0) return "Creation";
            var defs = new List<ItemDef>();
            foreach (var pt in parts)
            {
                var d = ItemDB.Get(pt.item);
                if (d != null) defs.Add(d);
            }
            if (defs.Count == 0) return "Creation";
            defs.Sort((a, b) => b.price != a.price ? b.price.CompareTo(a.price) : a.id.CompareTo(b.id));
            string noun = Noun(defs[0]);
            bool allSame = defs.TrueForAll(d => d.id == defs[0].id);
            string name;
            if (allSame) name = (defs.Count == 2 ? "Double " : defs.Count == 3 ? "Triple " : "Mega ") + noun;
            else
            {
                var second = defs.Find(d => d.id != defs[0].id);
                name = Adjective(second) + " " + noun;
            }
            if (defs.Count >= 5 && !allSame) name += " Deluxe";
            return name;
        }

        static string Noun(ItemDef d)
        {
            switch (d.model)
            {
                case PM.RiverStone: return "Rocks";
                case PM.LavaRock: case PM.LiveRock: case PM.ArchRock: return "Rock";
                case PM.SlateStack: return "Cave";
                case PM.Driftwood: case PM.Spiderwood: return "Tree";
                case PM.Castle: return "Castle";
                case PM.ShipWreck: return "Shipwreck";
                case PM.TreasureChest: return "Treasure";
                case PM.Moai: return "Head";
                case PM.Columns: return "Temple";
                case PM.GoldStatue: return "Statue";
                case PM.DoNotTapSign: return "Sign";
                case PM.Boot: return "Boot";
                case PM.SodaCan: return "Can";
                case PM.Sock: return "Sock";
            }
            var w = d.name.Split(' ');
            return w[w.Length - 1].Trim('\'');
        }

        static string Adjective(ItemDef d)
        {
            switch (d.model)
            {
                case PM.RiverStone: return "Pebbly";
                case PM.LavaRock: return "Lava";
                case PM.SlateStack: return "Slate";
                case PM.LiveRock: return "Living";
                case PM.ArchRock: return "Arched";
                case PM.Driftwood: return "Driftwood";
                case PM.Spiderwood: return "Spooky";
                case PM.RubberDuck: return "Ducky";
                case PM.Skull: return "Skull";
                case PM.Diver: return "Diver's";
                case PM.GoldStatue: return "Golden";
                case PM.UFO: return "Alien";
                case PM.Toilet: return "Flushing";
                case PM.Gnome: return "Gnomish";
                case PM.DoNotTapSign: return "Do-Not-Tap";
                case PM.CreepyDoll: return "Creepy";
                case PM.Boot: return "Booted";
                case PM.SodaCan: return "Fizzy";
                case PM.Sock: return "Smelly";
                case PM.MossBall: return "Mossy";
                case PM.PlasticPlant: return "Plastic";
            }
            if (d.cat == ItemCat.Plant) return "Leafy";
            var w = d.name.Split(' ');
            return w[0].Trim('\'');
        }

        // ------------------------------------------------------------------ shelves
        public static int ShelfMark(int slot) => -100 - slot;
        public static int ShelfSlotOf(PropRt p) => p.slot <= -100 ? -100 - p.slot : -1;

        /// <summary>Things that go on a shelf (not boxes, buckets, bags of fish or tables).</summary>
        public static bool Shelvable(PropRt p) => p.def.model != PM.Package && p.def.model != PM.TankBox && !ItemDB.IsBucket(p.def.model) &&
            !ItemDB.IsBag(p.def.model) && p.def.model != PM.CleanTable && p.def.model != PM.TableCase && !Shelves.IsBox(p.def.model)
            && !Shelves.IsShelf(p.def.model) && p.def.cat != ItemCat.Room;

        // ------------------------------------------------------------------ your own prices
        /// <summary>What you can put on top of the usual price (percent). Up to 15 % somebody may still pay it, nobody pays more.</summary>
        public static readonly int[] Marks = { 0, 5, 10, 15, 20, 30 };

        public static int NextMark(int m)
        {
            int i = System.Array.IndexOf(Marks, m);
            return Marks[(i + 1) % Marks.Length];
        }

        /// <summary>The same for the fish of a tank; after the highest price comes "not for sale".</summary>
        public static int NextTankMark(int m) => m == Marks[Marks.Length - 1] ? Breeding.Keep : m == Breeding.Keep ? 0 : NextMark(m);

        public static int WithMark(int price, int mark) => Mathf.RoundToInt(price * (1f + mark / 100f));

        /// <summary>How likely a customer who would pay the usual price (`chance`) still buys: half of them at +5 %,
        /// one in five at +10 %, at
        /// +15 % never more than one in twenty.</summary>
        public static float Willing(float chance, int mark) => mark <= 0 ? chance
            : mark == Breeding.Keep ? 0f
            : mark <= 5 ? chance * 0.5f
            : mark <= 10 ? chance * 0.2f
            : mark <= 15 ? Mathf.Min(chance * 0.1f, 0.05f)
            : 0f;

        public static string MarkText(int m) => m == Breeding.Keep ? "not for sale" : m <= 0 ? "usual price" : "+" + m + " %" + (m > 15 ? ", nobody pays that" : m == 15
            ? ", hardly anybody pays that" : "");

        /// <summary>What a shopper pays for it on a sales shelf: a sparkling item a little over list price, a grubby one about half.
        /// Care trays: the price of one piece. 0 = not for sale.</summary>
        public static int ShelfPrice(PropRt p)
        {
            if (p.def.cat == ItemCat.Care) return WithMark(Shelves.UnitPrice(p.def), p.mark);
            int v = Value(p);
            if (p.broken || v <= 0 || ItemDB.IsJunk(p.def.id)) return 0;
            float clean = p.v != null && p.v.dirt != null ? p.v.dirt.LayerAbsClean01(0) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(v * (0.55f + 0.55f * clean) * (1f + p.mark / 100f)));
        }

        /// <summary>The prop on shelf slot <paramref name="slot"/> (null = empty).</summary>
        public static PropRt OnShelf(World w, int slot)
        {
            int mark = ShelfMark(slot);
            foreach (var p in w.props.Values) if (p.slot == mark && p.holder == World.NoOne && p.tank < 0) return p;
            return null;
        }
    }
}
