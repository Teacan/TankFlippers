using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The workshop on the server: glued creations, Glass Act's build bay, gifts, gravel and backdrops.</summary>
    public partial class World
    {
        // ------------------------------------------------------------------ workshop
        static W WriteParts(W w, int id, List<Part> parts)
        {
            w.I(id).B((byte)parts.Count);
            foreach (var pt in parts) w.I(pt.item).V(pt.pos).Q(pt.rot);
            return w;
        }

        public void S_Parts(PropRt p, List<Part> parts) { WriteParts(E(Op.PropParts), p.id, parts); Commit(); }

        /// <summary>Decor Studio: every piece on the mat becomes part of one new decor piece, as arranged.</summary>
        void Glue(ulong from, PropRt held)
        {
            if (held != null)
            {
                S_Toast("Put the " + Workshop.Name(held) + " down on the mat first [LMB], arranged how you like.", ToastKind.Info, from);
                return;
            }
            var pieces = Workshop.DecoPieces(this);
            if (pieces.Count < 2)
            {
                S_Toast("Arrange at least two decorations, stones or plants on the mat (stack them!), then glue them into one piece.",
                    ToastKind.Info, from);
                return;
            }
            foreach (var p in pieces)
            {
                if (p.v.dirt == null) continue;
                float c = p.v.dirt.LayerAbsClean01(0);
                if (c < 0.8f)
                {
                    S_Toast("Glue won't stick to grime: clean the " + Workshop.Name(p) + " first (" + Mathf.RoundToInt(c * 100)
                        + "% clean).", ToastKind.Warn, from);
                    return;
                }
            }
            // origin: under the middle of the pieces, on the mat, facing like the table
            var st = info.decoTable;
            Vector3 mid = Vector3.zero;
            foreach (var p in pieces) mid += p.T.position;
            mid /= pieces.Count;
            var lm = st.InverseTransformPoint(mid);
            lm.y = Workshop.DecoTop;
            var origin = st.TransformPoint(lm);
            var orot = Quaternion.Euler(0, st.eulerAngles.y + 180f, 0); // faces the person at the table
            var inv = Matrix4x4.TRS(origin, orot, Vector3.one).inverse;
            var parts = new List<Part>();
            foreach (var p in pieces)
            {
                var pm = Matrix4x4.TRS(p.T.position, p.T.rotation, Vector3.one);
                if (p.parts != null) foreach (var sub in p.parts) Add(pm * Matrix4x4.TRS(sub.pos, sub.rot, Vector3.one), sub.item);
                else Add(pm, p.def.id);
            }
            void Add(Matrix4x4 world, int item)
            {
                var m = inv * world;
                parts.Add(new Part { item = item, pos = m.GetColumn(3), rot = Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)) });
            }
            if (parts.Count > Workshop.MaxParts)
            {
                S_Toast("Too many pieces: " + parts.Count + " (max " + Workshop.MaxParts + "). Take a few off the mat.", ToastKind.Warn,
                    from);
                return;
            }
            foreach (var p in pieces) S_RemoveProp(p);
            var c2 = S_SpawnProp(ItemDB.Creation, origin, orot);
            S_Parts(c2, parts);
            S_Sound(SfxId.Sparkle, origin);
            S_Fx(1, origin + Vector3.up * 0.15f, Vector3.up);
            S_Fx(5, origin + Vector3.up * 0.1f, Vector3.up);
            Meta.I.xp += 10;
            S_Meta();
            S_Toast("You made: " + Workshop.CreationName(parts) + "! Worth about $" + Workshop.Value(c2) + ", beauty " + Workshop.Beauty(c2)
                + ". Shoppers love handmade decor.", ToastKind.Good);
        }

        /// <summary>FishBay orders ship straight away: new gear in its box, used gear as it is (grime and all).</summary>
        void BayDeliver(FishBay.Listing l)
        {
            var d = ItemDB.Get(l.item);
            if (d == null) return;
            if (l.cond == BayCond.PartsLot) { Meta.I.supplies[1] += 3; return; }
            bool broken = l.cond == BayCond.ForParts || (l.scam && d.cat == ItemCat.Equipment);
            int dirt = l.scam ? 255 : l.dirt;
            if (l.cond == BayCond.New && !l.scam || l.cond == BayCond.Mystery)
            {
                if (locId == 0) S_SpawnProp(ItemDB.Package, DeliveryPoint(), Quaternion.identity, false, -1, -1, 0, 0, d.id, 1);
                else pendingDeliveries.Add((ItemDB.Package, d.id, 1));
            }
            else if (locId == 0)
                S_SpawnProp(d.id, DeliveryPoint(), Quaternion.Euler(0, srng.Next(0, 360), 0), broken, -1, -1, srng.Next(1, 9999),
                    (byte)dirt);
            else pendingDeliveries.Add((-2, d.id, broken ? 1 : 0));
            if (l.scam)
                Meta.I.AddMsg(l.seller,
                    Pick("lol it worked when i packed it. no refunds", "item was perfect when it left me!! 1 star for YOU",
                        "pls dont leave bad feedback my cat ate the instructions", "sold as seen. what you see is what you get :)"));
        }

        /// <summary>One-off presents from Great-Uncle Barnaby as you level up.</summary>
        void Gifts()
        {
            var m = Meta.I;
            if (m.tutorialDone && (m.gifts & 2) == 0)
            {
                m.gifts |= 2;
                m.AddMsg("Great-Uncle Barnaby",
                    "I cleared my dusty old stock off the shop floor, there's room for yours now! I've sent you a flat-packed shelf and a tray of Sunny Flakes. Carry the shelf where you want it, put it up, then set the tray on it with [E]. Customers buy it tin by tin. AquaMart has more under Care and Setup, and wallpaper under Interior!");
                var sb = ItemDB.ByModel(PM.ShelfBoxSmall);
                var fl = ItemDB.ByModel(PM.CareFlakes);
                if (locId == 0) { DeliverNow(sb, 1); DeliverNow(fl, 1); }
                else { pendingDeliveries.Add((-1, sb.id, 1)); pendingDeliveries.Add((-2, fl.id, 0)); }
                S_Toast("Barnaby sent you a shelf and something to put on it! Check your messages.", ToastKind.Good);
                S_Meta();
            }
            if (!m.tutorialDone || (m.gifts & 1) != 0 || m.Level < 2) return;
            m.gifts |= 1;
            m.AddMsg("Great-Uncle Barnaby",
                "Level 2! I'm proud of you, kiddo. I've sent you my old cleaning table: it's the fancy suitcase in the back room. Unfold it (hold it, press F), clamp an ornament in the gimbal and scrub away. Gets into every nook.");
            var d = ItemDB.Get(ItemDB.TableCase);
            if (locId == 0) DeliverNow(d, 1); else pendingDeliveries.Add((-1, d.id, 1));
            S_Toast("Barnaby sent you a present! Check your messages.", ToastKind.Good);
            S_Meta();
        }

        void S_Gravel(TankRt t, int sub)
        {
            t.sentGravel = t.gravelOut;
            E(Op.Gravel).I(t.id).B((byte)sub).B((byte)Mathf.RoundToInt(t.gravelOut * 255));
            Commit();
        }

        /// <summary>A backdrop panel in hand goes up in a tank: your own at any time (what was there comes back into your hands), a
        /// client's new tank where they bought one.</summary>
        void PutUpBackdrop(ulong from, int id, int tid)
        {
            if (!props.TryGetValue(id, out var p) || p.holder != from || p.def.backdrop < 0) return;
            if (!tanks.TryGetValue(tid, out var t) || t.v == null || t.v.spec.Pond) return;
            var np = NetPlayer.Get(from);
            if (np == null
                || Vector3.Distance(np.transform.position, t.v.transform.position) > Mathf.Max(t.v.spec.size.x, t.v.spec.size.z) * 0.5f
                    + 2.5f)
                return;
            int type = p.def.backdrop, old = t.v.spec.background;
            bool mine = locId == 0 && t.shop, ordered = jobBack.TryGetValue(tid, out int want);
            if (!mine && !ordered)
            {
                S_Toast("The client likes the wall they have. Yours goes into your own tanks.", ToastKind.Warn, from);
                return;
            }
            if (!mine && want != type)
            {
                S_Toast("The client ordered the " + BackArt.Get(want).name + " for this one.", ToastKind.Warn, from);
                return;
            }
            if (type > 0 && BackArt.IsLand(type) != t.Land)
            {
                S_Toast(t.Land ? "That one is made for aquariums. Terrariums get cork, clay and jungle (AquaMart > Setup)."
                    : "That wall is made for terrariums. It would fall apart in water.", ToastKind.Warn, from);
                return;
            }
            if (old == type)
            {
                S_Toast(type == 0 ? "There's nothing behind this tank already." : "That's the one it already has.", ToastKind.Info, from);
                return;
            }
            foreach (var d in tiny.Values) if (d.tank == tid && d.state == 3)
            {
                S_Toast("There's a diver in there! Out first.", ToastKind.Warn, from);
                return;
            }
            S_RemoveProp(p);
            E(Op.Backdrop).I(tid).B((byte)type);
            Commit();
            Physics.SyncTransforms();
            ClearOfWall(t);
            t.map = null; // (new ledges to climb)
            S_Sound(SfxId.Place, t.v.transform.position + Vector3.up);
            S_Sound(SfxId.Thud, t.v.transform.position + Vector3.up);
            if (BackArt.Get(type).wall && t.level > 0.2f) { t.murk = Mathf.Clamp01(t.murk + 0.08f); S_Water(t); }
            S_Toast(type == 0 ? "Bare glass. Very modern." : "The " + BackArt.Get(type).name + " is up!", ToastKind.Good, from);
            if (mine && old > 0)
                S_SpawnProp(ItemDB.BackItem(old), np.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, -1, 0,
                    from);
            S_Stat(Stat.DecorPlaced);
        }

        /// <summary>Decor, snails and crust that the new wall would swallow move out in front of it.</summary>
        void ClearOfWall(TankRt t)
        {
            foreach (var p in new List<PropRt>(props.Values))
            {
                if (p.tank != t.id || p.slot >= 0 || p.holder != NoOne) continue;
                var lp = t.v.WorldToLocal(p.T.position);
                var to = InFront(t.v, p.def, lp);
                if (to.z > lp.z + 0.002f)
                {
                    E(Op.PropPlace).I(p.id).V(t.v.LocalToWorld(to)).Q(p.T.rotation).I(t.id).I(-1);
                    Commit();
                }
            }
            foreach (var g in new List<GrowthRt>(growths.Values))
            {
                if (g.tank != t.id
                    || g.pos.z > t.v.BackZ(g.pos.x, 0.02f, g.pos.y - 0.02f, g.pos.y + 0.02f) + 0.004f && Seated(t, g.pos, g.nrm))
                    continue;
                if (GrowthSpot(t, g.kind, out var np, out var nn)) E(Op.Growth).B(3).I(g.id).V(np).V(nn);
                else E(Op.Growth).B(2).I(g.id).B(0);
                Commit();
            }
        }

        /// <summary>A spot for a decoration (tank space) that keeps it out of a sculpted back wall.</summary>
        static Vector3 InFront(TankView v, ItemDef d, Vector3 lp)
        {
            if (v.backDirt == null) return lp;
            var e = PropArt.Get(d.model).bounds.extents * d.scale;
            float back = v.BackZ(lp.x, Mathf.Max(e.x, e.z) * 0.75f, v.baseY, v.baseY + e.y * 2f) + Mathf.Min(e.x, e.z) * 0.8f;
            lp.z = Mathf.Max(lp.z, Mathf.Min(back, v.spec.size.z * 0.5f - Mathf.Min(0.05f + e.z * 0.5f, v.spec.size.z * 0.3f)));
            return lp;
        }

        /// <summary>Why this player can't scoop gravel out of this tank right now (null = go ahead).</summary>
        string GravelBlock(ulong from, TankRt t)
        {
            var np = NetPlayer.Get(from);
            if (np == null || t.v.spec.Pond) return "";
            bool allowed = (locId == 0 && t.shop) || (Meta.I.job != null && Meta.I.job.Has(Task.GravelSwap));
            if (!allowed) return "The client didn't ask for new gravel. Leave it in!";
            if (Vector3.Distance(np.transform.position, t.v.transform.position) > Mathf.Max(t.v.spec.size.x, t.v.spec.size.z) * 0.5f + 2.2f)
                return "";
            if (t.level > 0.08f) return "Drain the tank first: you can't scoop gravel out of a full tank.";
            if (CountAlive(t.id) > 0) return t.Land ? "Catch the animals first!" : "Catch the fish first!";
            foreach (var p in props.Values)
                if (p.tank == t.id && p.slot < 0 && p.holder == NoOne && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant))
                    return "Take the decorations and plants out first (" + p.def.name + ").";
            return null;
        }
    }
}
