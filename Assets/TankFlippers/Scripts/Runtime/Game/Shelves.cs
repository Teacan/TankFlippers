using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The shelves you buy flat-packed and put up yourself (AquaMart, Setup). A standing shelf is a prop whose
    /// <c>content</c> is its number (0..31); wares on it carry <c>slot = Workshop.ShelfMark(First + number * Per + spot)</c>, so the
    /// built-in shelves (<see cref="LocInfo.shelfSlots"/>, below <see cref="First"/>) and these share one list of spots.
    /// Pure functions of replicated state: server and clients agree.</summary>
    public static class Shelves
    {
        public const int First = 100, Per = 8, Max = 32;
        /// <summary>Added to a prop id where a command names a shelf (small numbers = the built-in shelves).</summary>
        public const int CodeBase = 1000000;

        public static bool IsBox(PM m) => m >= PM.ShelfBoxSmall && m <= PM.ShelfBoxFish;
        public static bool IsShelf(PM m) => m >= PM.ShelfSmall && m <= PM.ShelfFish;
        public static PM ShelfOf(PM box) => box + (PM.ShelfSmall - PM.ShelfBoxSmall);
        public static PM BoxOf(PM shelf) => shelf - (PM.ShelfSmall - PM.ShelfBoxSmall);

        /// <summary>Width, height, depth.</summary>
        public static Vector3 Size(PM shelf) => shelf == PM.ShelfTall ? new Vector3(0.64f, 1.74f, 0.32f)
            : shelf == PM.ShelfFish ? new Vector3(0.96f, 1.62f, 0.32f)
            : new Vector3(0.9f, 0.82f, 0.34f);

        /// <summary>Tops of the boards that hold wares, from the bottom up (two spots on each).</summary>
        public static readonly float[] SmallY = { 0.095f, 0.445f, 0.82f }, TallY = { 0.095f, 0.49f, 0.885f, 1.28f },
            FishY = { 0.36f, 0.71f, 1.06f };
        public static float[] Boards(PM shelf) => shelf == PM.ShelfTall ? TallY : shelf == PM.ShelfFish ? FishY : SmallY;
        public static int Spots(PM shelf) => Boards(shelf).Length * 2;
        static float SpotX(PM shelf) => shelf == PM.ShelfTall ? 0.148f : shelf == PM.ShelfFish ? 0.165f : 0.212f;

        /// <summary>Front face of the price rail under a spot.</summary>
        public static float RailZ(PM shelf) => shelf == PM.ShelfSmall ? 0.166f : shelf == PM.ShelfTall ? 0.157f : 0.147f;

        public static Vector3 Spot(PM shelf, int k) => new Vector3((k % 2 == 0 ? -1f : 1f) * SpotX(shelf), Boards(shelf)[k / 2], 0.012f);

        /// <summary>Free height above spot k (the open top of the small shelf takes anything).</summary>
        static float Headroom(PM shelf, int k)
        {
            var b = Boards(shelf);
            int row = k / 2;
            if (row + 1 < b.Length) return b[row + 1] - b[row] - 0.035f;
            return shelf == PM.ShelfSmall ? 1.2f : 0.34f;
        }

        /// <summary>It fits on that spot: not wider than its half of the board, not taller than the gap.</summary>
        public static bool Fits(PropRt p, PM shelf, int k)
        {
            var m = p.v != null && p.v.mf != null ? p.v.mf.sharedMesh : null;
            if (m == null) return true;
            var s = m.bounds.size * p.def.scale;
            return s.x <= SpotX(shelf) * 2f + 0.03f && s.y <= Headroom(shelf, k) && s.z <= Size(shelf).z + 0.12f;
        }

        public static PropRt ByNo(World w, int no)
        {
            foreach (var p in w.props.Values) if (p.content == no && IsShelf(p.def.model) && p.holder == World.NoOne) return p;
            return null;
        }

        /// <summary>The lowest free shelf number (-1: that's plenty of shelves).</summary>
        public static int NextNo(World w)
        {
            for (int n = 0; n < Max; n++) if (ByNo(w, n) == null) return n;
            return -1;
        }

        /// <summary>Position and kind of a spot, on a built-in shelf or one you put up. False: there is no such spot (any more).</summary>
        public static bool SlotAt(World w, int idx, out ShelfSlot s)
        {
            s = default;
            if (idx < 0 || w.info == null) return false;
            if (idx < First)
            {
                if (idx >= w.info.shelfSlots.Count) return false;
                s = w.info.shelfSlots[idx];
                return true;
            }
            var sh = ByNo(w, (idx - First) / Per);
            int k = (idx - First) % Per;
            if (sh == null || k >= Spots(sh.def.model)) return false;
            s = SpotOf(w, sh, k);
            return true;
        }

        public static ShelfSlot SpotOf(World w, PropRt shelf, int k) => new ShelfSlot
        { pos = shelf.T.TransformPoint(Spot(shelf.def.model, k)), yaw = shelf.T.eulerAngles.y, sale = Sells(w, shelf),
            shelf = CodeBase + shelf.id };

        public static int SlotNo(PropRt shelf, int k) => First + shelf.content * Per + k;

        /// <summary>Shelves on the sales floor sell what's on them, in the back room they are storage.</summary>
        public static bool Sells(World w, PropRt shelf) => w.root.InverseTransformPoint(shelf.T.position).z > -5.1f;

        /// <summary>The shelf (one you put up) this ware stands on.</summary>
        public static PropRt HostOf(World w, PropRt ware)
        {
            int idx = Workshop.ShelfSlotOf(ware);
            return idx < First || ware.holder != World.NoOne ? null : ByNo(w, (idx - First) / Per);
        }

        public static int Used(World w, PropRt shelf)
        {
            int n = 0;
            for (int k = 0; k < Spots(shelf.def.model); k++) if (Workshop.OnShelf(w, SlotNo(shelf, k)) != null) n++;
            return n;
        }

        /// <summary>Every spot customers buy from.</summary>
        public static List<int> SaleSlots(World w)
        {
            var l = new List<int>();
            for (int i = 0; i < w.info.shelfSlots.Count; i++) if (w.info.shelfSlots[i].sale) l.Add(i);
            foreach (var p in w.props.Values)
                if (IsShelf(p.def.model) && p.holder == World.NoOne && Sells(w, p))
                    for (int k = 0; k < Spots(p.def.model); k++) l.Add(SlotNo(p, k));
            return l;
        }

        // ------------------------------------------------------------------ care trays
        /// <summary>Pieces left on a care tray.</summary>
        public static int Units(PropRt p) => p.def.cat != ItemCat.Care ? 0 : Mathf.Clamp(p.count, 0, p.def.units);
        /// <summary>What a customer pays for one piece.</summary>
        public static int UnitPrice(ItemDef d) => d.units <= 0 ? 0 : Mathf.Max(2, Mathf.RoundToInt(d.price * d.markup / d.units));
    }
}
