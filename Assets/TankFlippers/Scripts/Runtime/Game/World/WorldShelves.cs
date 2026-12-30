using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Shelves you put up yourself and the fish care sold from them: server side (see <see cref="Shelves"/>).</summary>
    public partial class World
    {
        // ------------------------------------------------------------------ where a shelf may stand
        /// <summary>The two rooms a shelf can stand in (root-local x/z): the sales room and the back room.</summary>
        static readonly Rect[] ShelfRooms = { Rect.MinMaxRect(-7f, -5f, 7f, 5f), Rect.MinMaxRect(-7f, -10.2f, 7f, -5.2f) };

        /// <summary>Pulls a spot (root-local) up to the wall behind it when it is close to one, and squares the yaw to 90 degrees
        /// (<paramref name="free"/>: keep the asked yaw, only stay out of the wall).</summary>
        public static void SnapShelf(PM shelf, ref Vector3 local, ref float yaw, bool free)
        {
            yaw = Mathf.Repeat(Mathf.Round(yaw / 90f) * 90f, 360f);
            var s = Shelves.Size(shelf);
            const float gap = 0.03f;
            foreach (var r in ShelfRooms)
            {
                if (!r.Contains(new Vector2(local.x, local.z))) continue;
                float reach = s.z * 0.5f + 0.4f;
                float l = local.x - r.xMin, rr = r.xMax - local.x, b = local.z - r.yMin, f = r.yMax - local.z,
                    m = Mathf.Min(Mathf.Min(l, rr), Mathf.Min(b, f));
                if (!free && m < reach) yaw = m == l ? 90f : m == rr ? 270f : m == b ? 0f : 180f;
                bool side = Mathf.RoundToInt(yaw / 90f) % 2 == 1;
                float hx = (side ? s.z : s.x) * 0.5f + gap, hz = (side ? s.x : s.z) * 0.5f + gap;
                if (l < reach) local.x = r.xMin + hx;
                else if (rr < reach) local.x = r.xMax - hx;
                if (b < reach) local.z = r.yMin + hz;
                else if (f < reach) local.z = r.yMax - hz;
                local.x = Mathf.Clamp(local.x, r.xMin + hx, r.xMax - hx);
                local.z = Mathf.Clamp(local.z, r.yMin + hz, r.yMax - hz);
                return;
            }
        }

        static readonly Collider[] shelfHits = new Collider[48];

        /// <summary>Why a shelf can't stand there (null: it can). Same check for the ghost on the client and for the server.</summary>
        public string ShelfBlock(PM shelf, Vector3 worldPos, float yaw)
        {
            if (locId != 0 || info == null) return "Shelves go up in your own shop";
            var local = root.InverseTransformPoint(worldPos);
            var s = Shelves.Size(shelf);
            bool side = Mathf.RoundToInt(yaw / 90f) % 2 != 0;
            float hx = (side ? s.z : s.x) * 0.5f, hz = (side ? s.x : s.z) * 0.5f;
            bool inside = false;
            foreach (var r in ShelfRooms)
                inside |= local.x - hx >= r.xMin && local.x + hx <= r.xMax && local.z - hz >= r.yMin && local.z + hz <= r.yMax;
            if (!inside || Mathf.Abs(local.y) > 0.08f) return "Shelves stand on the shop floor";
            var foot = new Bounds(new Vector3(local.x, 1f, local.z), new Vector3(hx * 2f, 1f, hz * 2f));
            foreach (var k in info.keepClear) if (k.Intersects(foot)) return "Keep the doorway clear";
            if (new Bounds(new Vector3(4.5f, 1f, -5.9f), new Vector3(1.7f, 2f, 1.4f)).Intersects(foot)) return "Keep the doorway clear";
            if (new Bounds(info.deliveryPos + Vector3.up, new Vector3(2.0f, 2f, 1.6f)).Intersects(foot)) return "Deliveries land here";
            var rot = Quaternion.Euler(0, yaw + root.eulerAngles.y, 0);
            string Hit(Vector3 c, Vector3 half, int mask, bool wares)
            {
                int n = Physics.OverlapBoxNonAlloc(worldPos + rot * c, half, shelfHits, rot, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var col = shelfHits[i];
                    if (col.GetComponentInParent<NetPlayer>() != null || col.GetComponentInParent<Npc>() != null) continue;
                    if (TankOf(col) != null) return "Too close to a tank";
                    var p = PropAt(col);
                    if (p != null && p.holder != NoOne) continue;
                    if (p != null && !Shelves.IsShelf(p.def.model))
                    {
                        if (wares) return "The " + Workshop.Name(p) + " is in the way";
                        continue;
                    }
                    return p != null ? "Too close to another shelf" : "Something is in the way";
                }
                return null;
            }
            string why = Hit(new Vector3(0, s.y * 0.5f + 0.05f, 0), new Vector3(s.x * 0.5f - 0.02f, s.y * 0.5f - 0.02f, s.z * 0.5f),
                Layers.M(Layers.Default, Layers.Interact, Layers.Glass, Layers.PlayerBlock, Layers.Prop), true);
            if (why != null) return why;
            // customers have to get at it
            why = Hit(new Vector3(0, 0.7f, s.z * 0.5f + 0.33f), new Vector3(s.x * 0.5f - 0.1f, 0.5f, 0.28f),
                Layers.M(Layers.Default, Layers.Interact, Layers.Glass), false);
            if (why != null) return "Leave some room in front of it";
            return RoomPieceIn(new Bounds(new Vector3(local.x, s.y * 0.5f, local.z), new Vector3(hx * 2f - 0.02f, s.y, hz * 2f - 0.02f)));
        }

        void SetShelf(ulong from, int id, Vector3 pos, float yaw)
        {
            if (!props.TryGetValue(id, out var p) || p.holder != from || !Shelves.IsBox(p.def.model)
                || float.IsNaN(pos.x + pos.y + pos.z + yaw))
                return;
            var np = NetPlayer.Get(from);
            if (np == null || Vector3.Distance(Flat(np.transform.position), Flat(pos)) > 4.2f) return;
            var shelf = Shelves.ShelfOf(p.def.model);
            yaw = Mathf.Repeat(Mathf.Round(yaw / 90f) * 90f, 360f);
            var local = root.InverseTransformPoint(pos);
            local.y = 0f;
            pos = root.TransformPoint(local);
            string why = ShelfBlock(shelf, pos, yaw);
            var rot = root.rotation * Quaternion.Euler(0, yaw, 0);
            var s = Shelves.Size(shelf);
            if (why == null)
                foreach (var o in NetPlayer.All)
                {
                    var l = Quaternion.Inverse(rot) * (o.transform.position - pos);
                    if (Mathf.Abs(l.x) < s.x * 0.5f + 0.25f && Mathf.Abs(l.z) < s.z * 0.5f + 0.25f)
                    {
                        why = o == np ? "Step back a little first" : o.PlayerName + " is standing there";
                        break;
                    }
                }
            int no = Shelves.NextNo(this);
            if (why == null && no < 0) why = "That's plenty of shelves";
            if (why != null)
            {
                S_Toast(why + ".", ToastKind.Warn, from);
                S_Sound(SfxId.Error, pos + Vector3.up * 0.5f);
                return;
            }
            S_RemoveProp(p);
            var d = ItemDB.ByModel(shelf);
            S_SpawnProp(d.id, pos, rot, false, -1, -1, 0, 0, no);
            bool sells = local.z > -5.1f;
            S_Toast(sells
                ? "Shelf up! Order fish care in AquaMart, hold a tray and press [E] on the shelf: customers buy it piece by piece."
                : "Shelf up! Back here it's storage. Out in the shop it sells what's on it.", ToastKind.Good, from);
        }

        /// <summary>An empty shelf goes back into its box, and the box into the player's hands.</summary>
        void PackShelf(ulong from, int id)
        {
            if (!props.TryGetValue(id, out var p) || !Shelves.IsShelf(p.def.model) || p.holder != NoOne || HeldBy(from) != null
                || TinyOf(from) != null || HoseOf(from) >= 0)
                return;
            var np = NetPlayer.Get(from);
            if (np == null || Vector3.Distance(Flat(np.transform.position), Flat(p.T.position)) > 3.6f) return;
            if (Shelves.Used(this, p) > 0)
            {
                S_Toast("Take everything off the shelf first.", ToastKind.Warn, from);
                return;
            }
            var at = p.T.position;
            var rot = p.T.rotation;
            var box = ItemDB.ByModel(Shelves.BoxOf(p.def.model));
            S_RemoveProp(p);
            var b = S_SpawnProp(box.id, at + rot * new Vector3(0, 0.5f, 0.2f), rot, false, -1, -1, 0, 0, box.id, 1);
            S_Fx(5, at + Vector3.up * 0.4f, Vector3.up);
            S_Sound(SfxId.Unscrew, at + Vector3.up * 0.5f);
            if (b != null) { E(Op.PropHold).I(b.id).U(from); Commit(); }
        }

        // ------------------------------------------------------------------ stocking
        void ShelveCmd(ulong from, R r)
        {
            int id = r.I(), shelf = r.I();
            var at = r.V();
            if (!props.TryGetValue(id, out var p) || p.holder != from || !Workshop.Shelvable(p)) return;
            var spots = new List<(int idx, ShelfSlot s, bool fits)>();
            if (shelf >= Shelves.CodeBase)
            {
                if (!props.TryGetValue(shelf - Shelves.CodeBase, out var sh) || !Shelves.IsShelf(sh.def.model) || sh.holder != NoOne)
                    return;
                for (int k = 0; k < Shelves.Spots(sh.def.model); k++)
                    spots.Add((Shelves.SlotNo(sh, k), Shelves.SpotOf(this, sh, k), Shelves.Fits(p, sh.def.model, k)));
            }
            else for (int i = 0; i < info.shelfSlots.Count; i++) if (info.shelfSlots[i].shelf == shelf)
                spots.Add((i, info.shelfSlots[i], true));
            if (spots.Count == 0) return;
            var np = NetPlayer.Get(from);
            if (np == null || Vector3.Distance(Flat(np.transform.position), Flat(spots[0].s.pos)) > 5f) return;
            // a half-empty tray of the same article gets filled up first
            if (p.def.cat == ItemCat.Care && !TopUp(from, p, spots, at)) return;
            int best = -1;
            float bd = 1e9f;
            bool free = false;
            for (int i = 0; i < spots.Count; i++)
            {
                if (Workshop.OnShelf(this, spots[i].idx) != null) continue;
                free = true;
                if (!spots[i].fits) continue;
                float d = (spots[i].s.pos - at).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            if (best < 0)
            {
                S_Toast(free ? "It doesn't fit in there. Try the top or a bigger shelf." : "That shelf is full!", ToastKind.Warn, from);
                return;
            }
            var slot = spots[best].s;
            E(Op.PropPlace).I(id).V(slot.pos).Q(Quaternion.Euler(0, slot.yaw, 0)).I(-1).I(Workshop.ShelfMark(spots[best].idx));
            Commit();
            S_Sound(SfxId.Place, slot.pos);
            if (!slot.sale) return;
            int price = Workshop.ShelfPrice(p);
            if (p.def.cat == ItemCat.Care) S_Toast(p.def.name + " on sale for $" + price + " a piece.", ToastKind.Good, from);
            else if (price <= 0)
                S_Toast(p.broken ? "Nobody buys broken gear. Repair it at the bench first."
                    : "Shoppers won't pay for that.", ToastKind.Warn, from);
            else S_Toast("On sale for $" + price + (price < Workshop.Value(p) ? " (clean it to sell for more)" : "")
                + ". Shoppers browse the shelf.", ToastKind.Good, from);
        }

        /// <summary>Fills partly sold trays of the same article from the one in your hands. False: the held tray is used up.</summary>
        bool TopUp(ulong from, PropRt held, List<(int idx, ShelfSlot s, bool fits)> spots, Vector3 at)
        {
            while (true)
            {
                PropRt to = null;
                float bd = 1e9f;
                foreach (var sp in spots)
                {
                    var o = Workshop.OnShelf(this, sp.idx);
                    if (o == null || o.def.id != held.def.id || Shelves.Units(o) >= o.def.units) continue;
                    float d = (sp.s.pos - at).sqrMagnitude;
                    if (d < bd) { bd = d; to = o; }
                }
                if (to == null) return true;
                int have = Shelves.Units(held), n = Mathf.Min(have, to.def.units - Shelves.Units(to));
                SetUnits(to, Shelves.Units(to) + n);
                S_Sound(SfxId.Place, to.T.position);
                S_Toast("Topped up the " + to.def.name + ".", ToastKind.Good, from);
                if (n >= have) { S_RemoveProp(held); return false; }
                SetUnits(held, have - n);
            }
        }

        void SetUnits(PropRt p, int n) { E(Op.PropContent).I(p.id).I(p.content).I(n); Commit(); }

        /// <summary>The tray shows as many pieces as are left (every peer).</summary>
        static void ShowTray(PropRt p)
        {
            if (p.v != null && p.v.mf != null) p.v.mf.sharedMesh = CareArt.Tray(p.def.model, Shelves.Units(p));
        }

        /// <summary>Takes n pieces off a tray; an empty one is cleared away.</summary>
        void SellUnits(PropRt tray, int n)
        {
            int left = Shelves.Units(tray) - n;
            if (left > 0) { SetUnits(tray, left); return; }
            string nm = tray.def.name;
            S_RemoveProp(tray);
            S_Toast(nm + " sold out! Order more in AquaMart > Care.", ToastKind.Info);
        }

        /// <summary>After loading: wares whose shelf is gone stand on the delivery pad instead of in mid-air.</summary>
        void LostWares()
        {
            foreach (var p in new List<PropRt>(props.Values))
            {
                int idx = Workshop.ShelfSlotOf(p);
                if (idx < Shelves.First || Shelves.SlotAt(this, idx, out _)) continue;
                E(Op.PropPlace).I(p.id).V(DeliveryPoint()).Q(Quaternion.identity).I(-1).I(-1);
                Commit();
            }
        }

        // ------------------------------------------------------------------ prices
        /// <summary>Cmd.Price: the next price for a ware on a sales shelf (0) or for the fish of a display tank (1).</summary>
        void OnPrice(ulong from, R r)
        {
            byte kind = r.B();
            int id = r.I(), now;
            if (locId != 0) return;
            if (kind == 0)
            {
                if (!props.TryGetValue(id, out var p) || Workshop.ShelfSlotOf(p) < 0) return;
                now = p.mark;
            }
            else
            {
                if (!tanks.TryGetValue(id, out var t) || !t.shop) return;
                now = t.mark;
            }
            E(Op.Price).B(kind).I(id).B((byte)(kind == 1 ? Workshop.NextTankMark(now) : Workshop.NextMark(now)));
            Commit();
        }

        void ApplyPrice(R r)
        {
            byte kind = r.B();
            int id = r.I();
            byte mark = r.B();
            if (kind == 0 && props.TryGetValue(id, out var p)) p.mark = mark;
            else if (kind == 1 && tanks.TryGetValue(id, out var t)) t.mark = mark;
        }

        /// <summary>What they say about a price that is too high.</summary>
        string TooDear(int price, int mark) => mark > 15
            ? Pick("$" + price + "?! Is it made of gold?", "Ha! Good one. No.", "For that money I want the whole shop.",
                "$" + price + "? My first car was cheaper!")
            : Pick("Bit pricey, isn't it?", "I've seen that cheaper across the street.", "Hmm. My wallet says no.",
                "Call me when it's on sale.");

        // ------------------------------------------------------------------ customers
        /// <summary>Sale spots with something on them a customer would pay for (<paramref name="care"/>: only fish care).</summary>
        List<int> WaresForSale(bool care)
        {
            var l = Shelves.SaleSlots(this);
            l.RemoveAll(i =>
            {
                var w = Workshop.OnShelf(this, i);
                return w == null || (care && w.def.cat != ItemCat.Care) || Workshop.ShelfPrice(w) <= 0;
            });
            return l;
        }

        /// <summary>Where a customer stands to look at a sale spot.</summary>
        Vector3 BrowseSpot(int idx)
        {
            if (!Shelves.SlotAt(this, idx, out var sl)) return root.TransformPoint(info.shopperInside);
            var f = sl.pos + Quaternion.Euler(0, sl.yaw, 0) * new Vector3(0, 0, 0.8f);
            f.y = root.position.y;
            return f;
        }

        void BuyFromShelf(Npc n, int idx)
        {
            var ware = Workshop.OnShelf(this, idx);
            int price = ware != null ? Workshop.ShelfPrice(ware) : 0;
            float clean = ware != null && ware.v.dirt != null ? ware.v.dirt.LayerAbsClean01(0) : 1f;
            bool care = ware != null && ware.def.cat == ItemCat.Care;
            float usual = care ? 0.92f : 0.3f + 0.6f * clean;
            int mark = ware != null ? ware.mark : 0;
            double dice = srng.NextDouble();
            if (price > 0 && dice < Workshop.Willing(usual, mark))
            {
                var at = ware.T.position + Vector3.up * 0.12f;
                string nm = Workshop.Name(ware);
                if (care)
                {
                    int want = srng.NextDouble() < 0.5 ? 1 : srng.NextDouble() < 0.7 ? 2 : 3, k = Mathf.Min(want, Shelves.Units(ware));
                    E(Op.NpcSay).I(n.id).Str(CareTalk(ware.def, k));
                    S_Fx(1, at, Vector3.up);
                    price *= k;
                    nm = (k > 1 ? k + "x " : "") + nm;
                    SellUnits(ware, k);
                }
                else
                {
                    E(Op.NpcSay).I(n.id)
                        .Str(Pick("A " + nm + "! Just what I needed.", "Sold! This " + nm + " looks brand new.",
                            "I'll take the " + nm + ".", "Ooh, " + nm + ". Wrap it up!"));
                    S_Fx(0, at, Vector3.up);
                    S_RemoveProp(ware);
                }
                S_Stat(Stat.Earned, price);
                Money(price, "Shopper bought " + (care ? "" : "the ") + nm, n.transform.position + Vector3.up * 2f);
            }
            else if (price > 0 && dice < usual) E(Op.NpcSay).I(n.id).Str(TooDear(price, mark));
            else E(Op.NpcSay).I(n.id).Str(ware == null ? Pick("Hm, it's gone.", "Someone beat me to it.")
                : care ? Pick("My fish is on a diet.", "I'll ask my fish first.", "Maybe on payday.")
                :
                    clean < 0.6f ? Pick("Bit grubby, isn't it?", "Used, and it looks it.", "Not at that price, not that dirty.")
                : Pick("Just browsing!", "Maybe next time.", "Hmm. I'll think about it."));
        }

        string CareTalk(ItemDef d, int n)
        {
            if (srng.NextDouble() < 0.55)
                switch (d.model)
                {
                    case PM.CareGummies: return Pick("These are for the fish. Mostly.", "Can people eat these? Asking for me.");
                    case PM.CareBites: return Pick("My betta runs the house. This is protection money.", "He bites me anyway.");
                    case PM.CareShrimp: return Pick("Shrimp night! For the fish. I get toast.", "My eel is a foodie.");
                    case PM.CareBacteria: return Pick("I'm buying a billion pets at once!", "Do I have to name them all?");
                    case PM.CareTest: return Pick("Last time it turned purple. Is purple bad?", "Science!");
                    case PM.CareStones: return Pick("Rocks that bubble! What a time to be alive.", "My guppy wants a jacuzzi.");
                    case PM.CareTonic: return Pick("Dr. Gill never misses.", "My goldfish has a case of the Mondays.");
                    case PM.CareConditioner: return Pick("My tap water has a bad attitude.", "One capful, right? Right?");
                    case PM.CareSponges: return Pick("I will absolutely do the dishes with these.", "The filter sounds like my uncle.");
                    case PM.CarePlant: return Pick("My plants are plastic, but they deserve it.", "Grow, my pretties!");
                }
            return n >= 3 ? Pick("Stocking up! " + n + "x " + d.name + ", please.", "Fish club meets tonight. I need " + n + ".")
                : Pick("Ah, " + d.name + "! My fish asked for these.", "One happy fish coming up.", "I knew you'd have " + d.name + ".",
                    "My fish will love me again.");
        }

        /// <summary>Overnight the self-service till takes a few pieces from every care tray on sale.</summary>
        void OvernightCare(out int pieces, out int income)
        {
            pieces = 0;
            income = 0;
            if (Meta.I.closed) return;
            foreach (int idx in WaresForSale(true))
            {
                var tray = Workshop.OnShelf(this, idx);
                if (tray == null) continue;
                int have = Shelves.Units(tray), n = 0;
                for (int i = 0; i < have; i++) if (srng.NextDouble() < Workshop.Willing(0.3f, tray.mark)) n++;
                if (n == 0) continue;
                pieces += n;
                income += n * Workshop.ShelfPrice(tray);
                if (n < have) SetUnits(tray, have - n); else S_RemoveProp(tray);
            }
        }

        // ------------------------------------------------------------------ using a piece yourself
        /// <summary>This tank's fish are ready for another meal.</summary>
        public bool CanFeed(TankRt t) => t != null && t.v != null && !t.v.Giant && t.feedT <= Feeding.MealTime - 4f && CountAlive(t.id) > 0;

        /// <summary>Food goes in: it floats, sinks and gets eaten on every screen; hungry or poorly fish perk up.</summary>
        void Meal(TankRt t, Vector3 at, ulong from, float heal)
        {
            var inn = t.v.Inner;
            at = new Vector3(Mathf.Clamp(at.x, -inn.x * 0.42f, inn.x * 0.42f), t.v.WaterTopLocal,
                Mathf.Clamp(at.z, -inn.z * 0.4f, inn.z * 0.4f));
            t.feedT = Feeding.MealTime;
            t.feedAt = at;
            foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == t.id)
            {
                f.a.sick = Mathf.Max(0, f.a.sick - heal);
                f.a.retarget = 0;
            }
            E(Op.Feed).I(t.id).V(at).U(from).B(t.foodKind);
            Commit();
            t.foodKind = 255;
            S_Fed(t, true);
        }

        void UseCare(ulong from, int id, int tid, Vector3 at)
        {
            if (locId != 0 || !props.TryGetValue(id, out var p) || p.holder != from || p.def.cat != ItemCat.Care
                || p.def.use == CareUse.None)
                return;
            if (!tanks.TryGetValue(tid, out var t) || t.v == null || !t.shop || float.IsNaN(at.x + at.y + at.z)) return;
            var np = NetPlayer.Get(from);
            if (np == null || t.v.DistTo(np.transform.position + Vector3.up) > 4f) return;
            if (p.def.land != t.Land && !t.Viv)
            {
                S_Toast(t.Land ? p.def.name + " is for fish. Nobody in here has gills."
                    : p.def.name + " is for land animals. The fish are confused.", ToastKind.Info, from);
                return;
            }
            if (!p.def.land && t.level < 0.2f) { S_Toast("There's no water in there.", ToastKind.Info, from); return; }
            var top = t.Viv && !p.def.land ? SurfaceOf(t) : t.v.LocalToWorld(new Vector3(0, t.v.WaterTopLocal, 0));
            switch (p.def.use)
            {
                case CareUse.Feed:
                    if (CountAlive(tid) == 0) { S_Toast("Nobody home to eat it.", ToastKind.Info, from); return; }
                    if (!CanFeed(t)) { S_Toast("They're still chewing.", ToastKind.Info, from); return; }
                    if (p.def.land)
                    {
                        int fans = 0, all = 0;
                        string who = null;
                        foreach (var f in fish.Values)
                            if (f.c == FC.Tank && f.cid == tid && f.a.sp.critter != null && f.a.state != FishState.Dead)
                            {
                                all++;
                                if (f.a.sp.critter.diet == p.def.diet) { fans++; who = f.a.sp.name; }
                            }
                        t.foodKind = (byte)p.def.diet;
                        Meal(t, at, from, p.def.strength * (all == 0 ? 1f : Mathf.Lerp(0.4f, 1.5f, fans / (float)all)));
                        S_Toast(fans == 0 ? p.def.name + "! They poke it with a nose. It isn't what they order."
                            : p.def.name + "! The " + who + (fans > 1 ? " and friends can't" : " can't") + " believe its luck.",
                            fans == 0 ? ToastKind.Info : ToastKind.Good, from);
                        break;
                    }
                    Meal(t, at, from, p.def.strength);
                    S_Toast(p.def.name + "! The fish approve.", ToastKind.Good, from);
                    break;
                case CareUse.Heal:
                {
                    int ill = 0;
                    foreach (var f in fish.Values)
                        if (f.c == FC.Tank && f.cid == tid && f.a.state != FishState.Dead && f.a.sick > 0.05f
                            && (!t.Viv || f.a.sp.critter != null == p.def.land))
                        {
                            ill++;
                            f.a.sick = Mathf.Max(0, f.a.sick - p.def.strength);
                        }
                    if (ill == 0)
                    {
                        S_Toast("Everyone in there is fit as a fiddle. Save it.", ToastKind.Info, from);
                        return;
                    }
                    S_Fx(6, top, Vector3.up);
                    S_Sound(SfxId.Sparkle, top);
                    S_Toast(ill + (p.def.land
                        ? (ill == 1 ? " animal feels" : " animals feel")
                        : (ill == 1 ? " fish feels" : " fish feel")) + " better already.", ToastKind.Good, from);
                    break;
                }
                case CareUse.Clear:
                    if (t.murk < 0.04f)
                    {
                        S_Toast("That water is already crystal clear.", ToastKind.Info, from);
                        return;
                    }
                    t.murk = Mathf.Max(0f, t.murk - p.def.strength);
                    S_Water(t);
                    S_Fx(6, top, Vector3.up);
                    S_Toast("The water clears up nicely.", ToastKind.Good, from);
                    break;
                case CareUse.Test:
                {
                    int ill = 0;
                    foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == tid && f.a.sick > 0.3f) ill++;
                    float glass = (t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 0.5f;
                    S_Popup("Water test", "Water: <b>" + (t.Wet == Water.Salt ? "salt" : t.Wet == Water.Brackish ? "brackish" : "fresh")
                        + "</b>, " + Mathf.RoundToInt(t.level * 100) + "% full\nClarity: <b>" + Mathf.RoundToInt((1f - t.murk) * 100)
                        + "%</b>" + (t.murk > 0.3f ? " (Friendly Bacteria or Clear-O would help)" : "") +
                        "\nGlass: <b>" + Mathf.RoundToInt(glass * 100) + "%</b> clean\nPoorly fish: <b>" + ill + "</b>"
                        + (ill > 0 ? " (try Dr. Gill's Tonic)" : ""), from);
                    S_Sound(SfxId.Ding, top);
                    break;
                }
            }
            int left = Shelves.Units(p) - 1;
            if (left > 0) SetUnits(p, left); else S_RemoveProp(p);
        }
    }
}
