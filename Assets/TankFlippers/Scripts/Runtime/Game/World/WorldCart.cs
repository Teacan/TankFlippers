using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The zoo's golf carts: who sits in which, where they stand, what lies on their two decks. The driver's peer moves a cart
    /// (<see cref="CartDrive"/>) and streams its pose; things on it are ordinary props that ride along (<see
    /// cref="PropRt.cart"/>).</summary>
    public partial class World
    {
        public class CartRt
        {
            /// <summary>Driver, passenger.</summary>
            public readonly ulong[] seat = { NoOne, NoOne };
            /// <summary>Where it was last heard of (world space).</summary>
            public Vector3 pos;
            public float yaw;
        }

        public readonly List<CartRt> carts = new List<CartRt>();
        const float CartReach = 4.2f;

        /// <summary>cart * 2 + seat of the cart somebody sits in (-1 = none).</summary>
        public int CartSeatOf(ulong id)
        {
            for (int i = 0; i < carts.Count; i++)
                for (int s = 0; s < 2; s++) if (carts[i].seat[s] == id) return i * 2 + s;
            return -1;
        }

        void ResetCarts()
        {
            carts.Clear();
            if (info == null || info.carts <= 0) return;
            for (int i = 0; i < info.carts; i++)
            {
                Locations.CartHome(i, out var p, out var y);
                carts.Add(new CartRt { pos = root.TransformPoint(p), yaw = y + root.eulerAngles.y });
            }
            var go = new GameObject("Carts");
            go.transform.SetParent(root, false);
            go.AddComponent<CartDrive>().Init(this);
        }

        // ------------------------------------------------------------------ every peer
        void ApplyCart(R r)
        {
            byte k = r.B();
            int i = r.B();
            var c = i < carts.Count ? carts[i] : null;
            switch (k)
            {
                case 0: // who sits in it, and where it is
                {
                    ulong a = r.U(), b = r.U();
                    var p = r.V();
                    float y = r.F();
                    if (c == null) break;
                    c.seat[0] = a;
                    c.seat[1] = b;
                    c.pos = p;
                    c.yaw = y;
                    break;
                }
                case 1:
                {
                    var p = r.V();
                    float y = r.F();
                    if (c == null) break;
                    c.pos = p;
                    c.yaw = y;
                    break;
                }
                case 2:
                {
                    int id = r.I(), spot = r.B();
                    if (c != null && props.TryGetValue(id, out var p) && CartDrive.I != null) PutOnCart(p, i, spot);
                    break;
                }
                case 3: if (CartDrive.I != null) CartDrive.I.Honked(i); break;
            }
        }

        void WriteCart(W w, int i)
        {
            var c = carts[i];
            w.B(0).B((byte)i).U(c.seat[0]).U(c.seat[1]).V(c.pos).F(c.yaw);
        }

        void WriteCartSnapshot(W w)
        {
            for (int i = 0; i < carts.Count; i++) WriteCart(w.B(Op.Cart), i);
            foreach (var p in props.Values)
                if (p.cart >= 0) w.B(Op.Cart).B(2).B((byte)(p.cart / CartArt.Spots)).I(p.id).B((byte)(p.cart % CartArt.Spots));
        }

        /// <summary>From here on the thing rides on the cart, on every screen.</summary>
        void PutOnCart(PropRt p, int cart, int spot)
        {
            var body = CartDrive.I.Deck(cart);
            DoPlace(p, p.T.position, p.T.rotation, -1, -1);
            p.T.SetParent(body, false);
            CartArt.Measure(p, out bool turned);
            var b = p.v.mf != null && p.v.mf.sharedMesh != null ? p.v.mf.sharedMesh.bounds : new Bounds();
            var rot = Quaternion.Euler(0, turned ? 90f : 180f, 0);
            float k = p.T.localScale.x;
            p.T.localRotation = rot;
            // the middle of its underside on the spot, whatever its own origin
            p.T.localPosition = CartArt.Spot(spot) + Vector3.up * 0.008f - rot * new Vector3(b.center.x, b.min.y, b.center.z) * k;
            p.cart = cart * CartArt.Spots + spot;
        }

        /// <summary>The free spot for a thing on a cart: the one nearest to `at` (cart space) on the deck that is looked at, else on the
        /// other one. -1 = nothing free or too big; `why` says so.</summary>
        public int CartSpot(int cart, PropRt p, Vector3 at, out string why)
        {
            why = "";
            var size = CartArt.Measure(p, out _);
            if (size.x > 1.75f || size.z > 1.6f || size.y > 2f)
            {
                why = "That's bigger than the whole cart!";
                return -1;
            }
            bool big = CartArt.Big(size), tall = size.y > CartArt.Under;
            int best = -1;
            float bd = 1e9f;
            for (int s = big ? 8 : 0; s < (big ? 10 : 8); s++)
            {
                if (tall && !CartArt.Upper(s) || !CartFree(cart, s, p)) continue;
                float d = (CartArt.Spot(s) - at).sqrMagnitude + (CartArt.Upper(s) == at.y > 1f ? 0f : 9f);
                if (d < bd) { bd = d; best = s; }
            }
            if (best < 0)
                why = tall && !big ? "That only fits on the upper deck, and it's full."
                    : big ? "That needs a deck to itself."
                    : "The cart is full!";
            return best;
        }

        bool CartFree(int cart, int spot, PropRt but)
        {
            foreach (var p in props.Values)
                if (p != but && p.cart >= 0 && p.cart / CartArt.Spots == cart && CartArt.Clash(p.cart % CartArt.Spots, spot)) return false;
            return true;
        }

        public int CartLoad(int cart)
        {
            int n = 0;
            foreach (var p in props.Values) if (p.cart >= 0 && p.cart / CartArt.Spots == cart) n++;
            return n;
        }

        /// <summary>Things that can't stand on a cart: what is folded out, on wheels or up on a wall.</summary>
        public static string CartRefuses(PropRt p) =>
            p.def.model == PM.CleanTable ? "Fold the table up first (hold [F])."
                : Shelves.IsShelf(p.def.model) ? "Shelves stay where they are."
                : "";

        // ------------------------------------------------------------------ server
        void S_Cart(int i) { WriteCart(E(Op.Cart), i); Commit(); }

        CartRt CartNear(ulong from, int i, float reach)
        {
            var np = NetPlayer.Get(from);
            if (np == null || i < 0 || i >= carts.Count) return null;
            var d = np.transform.position - carts[i].pos;
            d.y = 0;
            return d.magnitude < reach ? carts[i] : null;
        }

        void OnCartSeat(ulong from, R r)
        {
            int i = r.B(), seat = r.B();
            var c = CartNear(from, i, CartReach);
            if (c == null || CartSeatOf(from) >= 0 || InTown && VanSeatOf(from) >= 0) return;
            if (TinyOf(from) != null)
            {
                S_Toast("You can't reach the pedals. You can't even reach the seat.", ToastKind.Info, from);
                return;
            }
            if (HeldBy(from) != null)
            {
                S_Toast("Both hands on the wheel! Put that on the cart first [E].", ToastKind.Info, from);
                return;
            }
            if (HoseOf(from) >= 0) { S_Toast("Hang the water hose back up first.", ToastKind.Info, from); return; }
            if (CarriedBy(from) != NoOne)
            {
                S_Toast("Put your tiny friend down first [G].", ToastKind.Info, from);
                return;
            }
            if (seat > 1 || c.seat[seat] != NoOne) seat = c.seat[0] == NoOne ? 0 : 1;
            if (c.seat[seat] != NoOne)
            {
                S_Toast("This cart is full! Take another one.", ToastKind.Info, from);
                return;
            }
            c.seat[seat] = from;
            S_Cart(i);
            S_Sound(SfxId.Squish, c.pos + Vector3.up * 0.7f);
        }

        void OnCartLeave(ulong from, R r)
        {
            var pos = r.V();
            float yaw = r.F();
            int k = CartSeatOf(from);
            if (k < 0) return;
            if (k % 2 == 0) SetCartPose(from, k / 2, pos, yaw, false);
            carts[k / 2].seat[k % 2] = NoOne;
            S_Cart(k / 2);
        }

        void OnCartPose(ulong from, R r)
        {
            var pos = r.V();
            float yaw = r.F();
            int k = CartSeatOf(from);
            if (k >= 0 && k % 2 == 0) SetCartPose(from, k / 2, pos, yaw, true);
        }

        void SetCartPose(ulong from, int i, Vector3 pos, float yaw, bool tell)
        {
            if (float.IsNaN(pos.x) || float.IsNaN(pos.z) || float.IsNaN(yaw)) return;
            var np = NetPlayer.Get(from);
            var d = np != null ? np.transform.position - pos : Vector3.zero;
            d.y = 0;
            if (d.magnitude > 8f) return; // (the cart is where its driver sits)
            var l = root.InverseTransformPoint(pos);
            var a = info.cartArea;
            var c = carts[i];
            l.x = Mathf.Clamp(l.x, a.xMin, a.xMax);
            l.z = Mathf.Clamp(l.z, a.yMin, a.yMax);
            l.y = Locations.CartFloor(l.z);
            c.pos = root.TransformPoint(l);
            c.yaw = Mathf.Repeat(yaw, 360f);
            if (!tell) return;
            E(Op.Cart).B(1).B((byte)i).V(c.pos).F(c.yaw);
            Commit();
        }

        /// <summary>[E] at a cart with something in the hands.</summary>
        void OnCartPut(ulong from, R r)
        {
            int i = r.B();
            var at = r.V();
            var held = HeldBy(from);
            if (held == null || CartNear(from, i, CartReach) == null) return;
            S_PutOnCart(from, held, i, at);
        }

        bool S_PutOnCart(ulong from, PropRt p, int i, Vector3 at)
        {
            string why = CartRefuses(p);
            int spot = why != "" ? -1 : CartSpot(i, p, at, out why);
            if (spot < 0) { S_Toast(why, ToastKind.Info, from); return false; }
            E(Op.Cart).B(2).B((byte)i).I(p.id).B((byte)spot);
            Commit();
            S_Sound(SfxId.Place, p.T.position);
            return true;
        }

        /// <summary>Server: something thrown hit a cart: it stays on it, if there is room.</summary>
        bool ThrownOnCart(PropRt p, Collider hit)
        {
            if (hit == null || carts.Count == 0 || CartDrive.I == null || p.thrower == NoOne) return false;
            int i = CartDrive.I.CartOf(hit.transform);
            if (i < 0 || CartRefuses(p) != "") return false;
            int spot = CartSpot(i, p, CartDrive.I.Deck(i).InverseTransformPoint(p.T.position), out _);
            if (spot < 0) return false;
            bool spills = ItemDB.IsBucket(p.def.model) || ItemDB.IsBag(p.def.model);
            if (spills) return false; // (those burst and spill as anywhere else)
            E(Op.Cart).B(2).B((byte)i).I(p.id).B((byte)spot);
            E(Op.Sound).B((byte)SfxId.Thud).V(p.T.position);
            Commit();
            return true;
        }

        void OnCartHonk(ulong from)
        {
            int k = CartSeatOf(from);
            if (k < 0) return;
            if (lastHonk.TryGetValue(from, out var t) && Time.time - t < 0.6f) return;
            lastHonk[from] = Time.time;
            E(Op.Cart).B(3).B((byte)(k / 2));
            Commit();
        }

        void CartPlayerLeft(ulong id)
        {
            int k = CartSeatOf(id);
            if (k < 0) return;
            carts[k / 2].seat[k % 2] = NoOne;
            S_Cart(k / 2);
        }
    }
}
