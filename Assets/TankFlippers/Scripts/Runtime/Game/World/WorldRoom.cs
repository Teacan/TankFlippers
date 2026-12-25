using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Room decoration of your own shop: where a piece may go, putting it up, taking it down, playing with it, what the shop
    /// starts with (see <see cref="RoomItems"/>). A piece that is up has `count` 1; carried or lying about it is 0 and small.</summary>
    public partial class World
    {
        // ------------------------------------------------------------------ where things go
        /// <summary>Height of the two rooms in <see cref="ShelfRooms"/>.</summary>
        static readonly float[] RoomHigh = { 3.4f, 3.0f };
        const float WallGap = 0.002f;

        static int RoomOf(Vector3 local)
        {
            for (int i = 0; i < ShelfRooms.Length; i++)
            {
                var r = ShelfRooms[i];
                if (local.x > r.xMin - 0.01f && local.x < r.xMax + 0.01f && local.z > r.yMin - 0.01f && local.z < r.yMax + 0.01f) return i;
            }
            return -1;
        }

        /// <summary>The corners of the room round a spot (root-local).</summary>
        public static bool RoomSize(Vector3 local, out Vector3 lo, out Vector3 hi)
        {
            int i = RoomOf(local);
            lo = hi = Vector3.zero;
            if (i < 0) return false;
            lo = new Vector3(ShelfRooms[i].xMin, 0, ShelfRooms[i].yMin);
            hi = new Vector3(ShelfRooms[i].xMax, RoomHigh[i], ShelfRooms[i].yMax);
            return true;
        }

        /// <summary>How a piece hangs or stands: the way it faces, and how crooked.</summary>
        public static Quaternion RoomRot(float yaw, float roll) => Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, roll);

        /// <summary>The box round a piece that is up (root-local). Leaves may touch a wall.</summary>
        public static Bounds RoomBox(PM m, Vector3 at, Quaternion rot)
        {
            var b = PropArt.Get(m).bounds;
            Vector3 e = b.extents;
            if (m == PM.QPalm || m == PM.QMonstera) e = Vector3.Scale(e, new Vector3(0.8f, 1f, 0.8f));
            Vector3 x = rot * new Vector3(e.x, 0, 0), y = rot * new Vector3(0, e.y, 0), z = rot * new Vector3(0, 0, e.z);
            var s = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return new Bounds(at + rot * b.center, s * 2f);
        }

        Bounds RoomBox(PropRt p) =>
            RoomBox(p.def.model, root.InverseTransformPoint(p.T.position), Quaternion.Inverse(root.rotation) * p.T.rotation);

        /// <summary>Where a piece would go that is held against what the ray (root-local) meets: null, or what to do instead.</summary>
        public static string RoomSpot(PM m, Vector3 o, Vector3 d, ref float yaw, float roll, bool turned, bool grid, out Vector3 at)
        {
            at = o;
            var it = RoomItems.Get(m);
            int ri = RoomOf(o);
            if (ri < 0) return "Take it inside";
            var r = ShelfRooms[ri];
            float h = RoomHigh[ri];
            float tx = d.x > 1e-4f ? (r.xMax - o.x) / d.x : d.x < -1e-4f ? (r.xMin - o.x) / d.x : 1e9f;
            float tz = d.z > 1e-4f ? (r.yMax - o.z) / d.z : d.z < -1e-4f ? (r.yMin - o.z) / d.z : 1e9f;
            float ty = d.y > 1e-4f ? (h - o.y) / d.y : d.y < -1e-4f ? -o.y / d.y : 1e9f, tw = Mathf.Min(tx, tz);
            float step(float v, float g) => grid ? Mathf.Round(v / g) * g : v;
            if (it.mount == Mount.Wall)
            {
                at = o + d * tw;
                if (tw > 5f || at.y < -0.6f || at.y > h + 1.2f) return tw > 5f ? "Closer to the wall" : "Look at a wall to hang it up";
                yaw = tz < tx ? (d.z > 0 ? 180f : 0f) : d.x > 0 ? 270f : 90f;
                var b = RoomBox(m, Vector3.zero, RoomRot(yaw, roll));
                bool alongX = tz < tx;
                if (alongX) at.x = Mathf.Clamp(step(at.x, 0.05f), r.xMin + 0.03f - b.min.x, r.xMax - 0.03f - b.max.x);
                else at.z = Mathf.Clamp(step(at.z, 0.05f), r.yMin + 0.03f - b.min.z, r.yMax - 0.03f - b.max.z);
                at.y = Mathf.Clamp(step(at.y, 0.05f), 0.24f - b.min.y, h - 0.17f - b.max.y);
                if (alongX) at.z = d.z > 0 ? r.yMax - WallGap : r.yMin + WallGap;
                else at.x = d.x > 0 ? r.xMax - WallGap : r.xMin + WallGap;
                return null;
            }
            bool up = it.mount == Mount.Ceiling;
            if (up && (d.y <= 0.05f || ty > tw + 0.4f || ty > 5f)) return "Look up at the ceiling to hang it there";
            float t = up ? ty : Mathf.Min(ty < 0 ? 1e9f : d.y < 0 ? ty : 1e9f, tw);
            if (!up && t > 4.6f)
            {
                // looking straight ahead: a step in front of you
                var f = new Vector3(d.x, 0, d.z);
                at = o + (f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward) * Mathf.Min(2.4f, tw * f.magnitude);
            }
            else at = o + d * t;
            yaw = Mathf.Repeat(Mathf.Round(yaw / 15f) * 15f, 360f);
            if (it.mount == Mount.Floor && !turned)
            {
                // its back to a wall that is close
                float l = at.x - r.xMin, rr = r.xMax - at.x, b0 = at.z - r.yMin, f0 = r.yMax - at.z,
                    near = Mathf.Min(Mathf.Min(l, rr), Mathf.Min(b0, f0));
                if (near < 0.5f) yaw = near == l ? 90f : near == rr ? 270f : near == b0 ? 0f : 180f;
            }
            else if (it.mount == Mount.Rug && !turned) yaw = Mathf.Repeat(Mathf.Round(yaw / 90f) * 90f, 180f);
            at.x = step(at.x, 0.125f);
            at.z = step(at.z, 0.125f);
            var box = RoomBox(m, Vector3.zero, RoomRot(yaw, 0));
            const float gap = 0.03f;
            at.x = Mathf.Clamp(at.x, r.xMin + gap - box.min.x, r.xMax - gap - box.max.x);
            at.z = Mathf.Clamp(at.z, r.yMin + gap - box.min.z, r.yMax - gap - box.max.z);
            at.y = up ? h : 0f;
            return null;
        }

        /// <summary>Why a piece can't go there (null: it can; root-local). The same check for the ghost and for the server.</summary>
        public string RoomBlock(PM m, Vector3 at, float yaw, float roll)
        {
            var it = RoomItems.Get(m);
            if (it == null || locId != 0 || info == null) return "It goes up in your own shop";
            var rot = RoomRot(yaw, roll);
            var box = RoomBox(m, at, rot);
            int ri = RoomOf(at);
            if (ri < 0) return "It has to go inside the shop";
            var r = ShelfRooms[ri];
            float h = RoomHigh[ri];
            const float e = 0.015f;
            if (box.min.x < r.xMin - e || box.max.x > r.xMax + e || box.min.z < r.yMin - e || box.max.z > r.yMax + e)
                return "There isn't enough room";
            if (it.mount == Mount.Wall)
            {
                if (box.max.y > h - 0.1f) return "A little lower";
                if (box.min.y < 0.2f) return "A little higher";
                string hole = WallHole(ri, at, yaw, box);
                if (hole != null) return hole;
            }
            else if (it.mount == Mount.Ceiling)
            {
                if (Mathf.Abs(at.y - h) > 0.02f) return "Look up at the ceiling to hang it there";
                if (box.min.y < 1.85f) return "Everybody would bump into it here";
            }
            else
            {
                if (Mathf.Abs(at.y) > 0.02f) return "It stands on the floor";
                if (box.max.y > h - 0.02f) return "The ceiling is too low here";
                if (it.mount == Mount.Floor)
                {
                    foreach (var k in info.keepClear) if (k.Intersects(box)) return "Keep the doorway clear";
                    if (new Bounds(new Vector3(4.5f, 1f, -5.9f), new Vector3(1.7f, 2f,
                        1.4f)).Intersects(box)) return "Keep the doorway clear";
                    if (new Bounds(info.deliveryPos + Vector3.up, new Vector3(2.0f, 2f,
                        1.6f)).Intersects(box)) return "Deliveries land here";
                }
            }
            var small = box;
            small.Expand(-0.02f);
            if (it.mount != Mount.Rug)
                foreach (var k in info.wallKeep) if (k.Intersects(small)) return "There is something there already";
            foreach (var p in props.Values)
            {
                if (p.holder != NoOne || !RoomItems.IsUp(p)) continue;
                if ((RoomItems.Get(p.def.model).mount == Mount.Rug) != (it.mount == Mount.Rug)) continue;
                if (RoomBox(p).Intersects(small)) return InWay(p);
            }
            return it.mount == Mount.Rug ? null : RoomHit(it.mount, box, rot);
        }

        /// <summary>(pictures have titles, everything else a plain name)</summary>
        static string InWay(PropRt p)
        {
            var r = RoomItems.Get(p.def.model);
            string name = Workshop.Name(p);
            return r != null && r.page <= 1 ? "\"" + name + "\" hangs there" : "The " + name + " is in the way";
        }

        /// <summary>A door or a window behind it?</summary>
        string WallHole(int room, Vector3 at, float yaw, Bounds box)
        {
            var r = ShelfRooms[room];
            int side = Mathf.RoundToInt(yaw / 90f) & 3;
            // facing +z hangs on the -z wall, and so on
            float off = side == 0 ? at.z - r.yMin : side == 2 ? r.yMax - at.z : side == 1 ? at.x - r.xMin : r.xMax - at.x;
            if (Mathf.Abs(Mathf.DeltaAngle(yaw, side * 90f)) > 0.5f || Mathf.Abs(off) > 0.02f) return "Look at a wall to hang it up";
            int wall = side == 0 ? 1 : side == 2 ? 0 : side == 1 ? 2 : 3;
            var plan = info.lookRooms[room] != null ? info.lookRooms[room].GetComponent<EnvArt.RoomPlan>() : null;
            if (plan == null) return null;
            // along the wall as EnvArt.Room counts it
            float c = side % 2 == 0 ? r.center.x : r.center.y, a0 = side % 2 == 0 ? box.min.x : box.min.z,
                a1 = side % 2 == 0 ? box.max.x : box.max.z, dir = wall == 0 || wall == 2 ? 1f : -1f;
            float s0 = Mathf.Min((a0 - c) * dir, (a1 - c) * dir), s1 = Mathf.Max((a0 - c) * dir, (a1 - c) * dir);
            const float trim = 0.08f;
            bool Over(Vector4 o, float low) => (int)o.x == wall && s1 > o.y - o.z * 0.5f - trim && s0 < o.y + o.z * 0.5f + trim
                && box.max.y > low - trim && box.min.y < low + o.w + trim;
            if (plan.openings != null) foreach (var o in plan.openings) if (Over(o, 0f)) return "That's the door";
            if (plan.windows != null) foreach (var o in plan.windows) if (Over(o, 0.9f)) return "That's the window";
            return null;
        }

        static readonly Collider[] roomHits = new Collider[48];

        /// <summary>Furniture, tanks, shelves in the way?</summary>
        string RoomHit(Mount mount, Bounds box, Quaternion rot)
        {
            var c = box.center;
            var half = box.extents - Vector3.one * 0.015f;
            if (mount == Mount.Floor)
            {
                // (what lies on the floor under it, and the rug, don't count)
                half.y -= 0.03f;
                c.y += 0.035f;
            }
            else if (mount == Mount.Wall)
            {
                // a flat box in front of the wall, not in it
                var f = rot * Vector3.forward;
                bool z = Mathf.Abs(f.z) > 0.5f;
                float deep = Mathf.Max(0.012f, (z ? box.size.z : box.size.x) - 0.012f);
                if (z) half.z = deep * 0.5f; else half.x = deep * 0.5f;
                c += f * 0.008f;
            }
            half = Vector3.Max(half, Vector3.one * 0.004f);
            int mask = mount == Mount.Floor ? Layers.M(Layers.Default, Layers.Interact, Layers.Glass, Layers.PlayerBlock, Layers.Prop)
                : Layers.M(Layers.Default, Layers.Interact, Layers.Glass);
            int n = Physics.OverlapBoxNonAlloc(root.TransformPoint(c), half, roomHits, root.rotation, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = roomHits[i];
                if (col.GetComponentInParent<NetPlayer>() != null || col.GetComponentInParent<Npc>() != null) continue;
                if (TankOf(col) != null) return "Too close to a tank";
                var p = PropAt(col);
                if (p != null && (p.holder != NoOne || RoomItems.IsUp(p))) continue;
                return p != null ? InWay(p) : "Something is in the way";
            }
            return null;
        }

        /// <summary>Does a piece hang or stand where this box is (root-local)? For shelves and tanks that want to go there.</summary>
        string RoomPieceIn(Bounds local)
        {
            foreach (var p in props.Values)
            {
                if (p.holder != NoOne || !RoomItems.IsUp(p) || RoomItems.Get(p.def.model).mount == Mount.Rug) continue;
                var b = RoomBox(p);
                b.Expand(-0.02f);
                if (b.Intersects(local)) return InWay(p);
            }
            return null;
        }

        // ------------------------------------------------------------------ what players ask for
        readonly Dictionary<int, float> roomUsed = new Dictionary<int, float>();
        int arcadeBest;

        void RoomCmd(ulong from, R r)
        {
            byte sub = r.B();
            int id = r.I();
            if (!props.TryGetValue(id, out var p) || !RoomItems.Is(p.def.model)) return;
            var np = NetPlayer.Get(from);
            if (np == null) return;
            switch (sub)
            {
                case 0: PutUp(from, np, p, r.V(), r.F(), r.F()); break;
                case 1: TakeDown(from, np, p); break;
                case 2: PlayWith(np, p); break;
            }
        }

        void PutUp(ulong from, NetPlayer np, PropRt p, Vector3 at, float yaw, float roll)
        {
            if (p.holder != from || locId != 0 || float.IsNaN(at.x + at.y + at.z + yaw + roll)) return;
            var pos = root.TransformPoint(at);
            if (Vector3.Distance(Flat(np.transform.position), Flat(pos)) > 6f) return;
            var it = RoomItems.Get(p.def.model);
            roll = it.mount == Mount.Wall ? Mathf.Clamp(roll, -15f, 15f) : 0f;
            string why = RoomBlock(it.m, at, yaw, roll);
            if (why == null && it.mount == Mount.Floor)
            {
                var box = RoomBox(it.m, at, RoomRot(yaw, 0));
                box.Expand(new Vector3(0.44f, 4f, 0.44f));
                foreach (var o in NetPlayer.All)
                    if (box.Contains(root.InverseTransformPoint(o.transform.position)))
                    {
                        why = o == np ? "Step back a little first" : o.PlayerName + " is standing there";
                        break;
                    }
            }
            if (why != null)
            {
                S_Toast(why + ".", ToastKind.Warn, from);
                S_Sound(SfxId.Error, pos);
                return;
            }
            int before = RoomItems.Charm(this);
            S_RemoveProp(p);
            S_SpawnProp(p.def.id, pos, root.rotation * RoomRot(yaw, roll), false, -1, -1, 0, 0, -1, 1);
            S_Sound(it.mount == Mount.Wall ? SfxId.Clack : it.mount == Mount.Ceiling ? SfxId.Screw : SfxId.Thud, pos);
            S_Fx(5, pos + root.rotation * RoomRot(yaw, 0) * Vector3.forward * 0.1f, Vector3.up);
            int now = RoomItems.Charm(this);
            if (now > before)
                S_Toast(p.def.name + (it.mount == Mount.Wall ? " hung up" : " in its place") + ". Charm of the shop: " + now
                    + (before < RoomItems.FullCharm && now >= RoomItems.FullCharm ? ". Everybody in town talks about it!" : "."),
                        ToastKind.Good, from);
        }

        void TakeDown(ulong from, NetPlayer np, PropRt p)
        {
            if (p.holder != NoOne || p.count != 1 || HeldBy(from) != null || TinyOf(from) != null || HoseOf(from) >= 0 || CarriedBy(from) != NoOne)
                return;
            if (Vector3.Distance(Flat(np.transform.position), Flat(p.T.position)) > 5f) return;
            var at = p.T.position;
            var rot = Quaternion.Euler(0, p.T.eulerAngles.y, 0);
            S_RemoveProp(p);
            var b = S_SpawnProp(p.def.id, at, rot, false, -1, -1, 0, 0, -1, 0);
            S_Fx(5, at, Vector3.up);
            S_Sound(SfxId.Unscrew, at);
            if (b != null) { E(Op.PropHold).I(b.id).U(from); Commit(); }
        }

        /// <summary>[E] on a piece that does something: everybody sees and hears it.</summary>
        void PlayWith(NetPlayer np, PropRt p)
        {
            if (p.count != 1 || p.holder != NoOne || RoomView.Verb(p.def.model) == null) return;
            if (Vector3.Distance(Flat(np.transform.position), Flat(p.T.position)) > 5f) return;
            if (roomUsed.TryGetValue(p.id, out float last) && Time.time - last < RoomView.Busy(p.def.model)) return;
            roomUsed[p.id] = Time.time;
            S_Fx(12, p.T.position, new Vector3(p.id, 0, 0));
            if (p.def.model != PM.QArcade) return;
            int score = 100 * srng.Next(3, 60) + 10 * srng.Next(10);
            bool best = score > arcadeBest;
            if (best) arcadeBest = score;
            S_Toast(np.PlayerName + " scored " + score.ToString("N0") + " on Tank Invaders." + (best ? " HIGH SCORE!"
                : " (Best: " + arcadeBest.ToString("N0") + ")"), best ? ToastKind.Good : ToastKind.Info);
        }

        // ------------------------------------------------------------------ what the shop starts with
        /// <summary>Once per game (older saves too): the old man and a few cheap things hang in the shop. What is in the way of something
        /// the
        /// player has put there stays in the attic.</summary>
        void FirstDecor()
        {
            if (Meta.I.decorated) return;
            Meta.I.decorated = true;
            Physics.SyncTransforms();
            foreach (var s in RoomItems.Starter)
            {
                var it = RoomItems.Get(s.m);
                var at = s.at;
                // (the list says which wall, this says exactly where it is)
                if (it.mount == Mount.Wall) at += Quaternion.Euler(0, s.yaw, 0) * Vector3.forward * WallGap;
                string why = RoomBlock(s.m, at, s.yaw, 0f);
                if (why != null)
                {
                    Debug.Log("[TF] FirstDecor: " + s.m + " stays away: " + why);
                    continue;
                }
                S_SpawnProp(it.id, root.TransformPoint(at), root.rotation * RoomRot(s.yaw, 0), false, -1, -1, 0, 0, -1, 1);
            }
            S_Meta();
        }

        /// <summary>A shopper on the way out has something to say about the walls.</summary>
        string RoomRemark()
        {
            if (srng.NextDouble() > 0.45) return null;
            var up = new List<PM>();
            foreach (var p in props.Values)
                if (p.holder == NoOne && RoomItems.IsUp(p) && root.InverseTransformPoint(p.T.position).z > -5.1f) up.Add(p.def.model);
            return up.Count == 0 ? null : RoomItems.Remark(up[srng.Next(up.Count)], srng);
        }
    }
}
