using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Tanks, props and fish coming, moving and going.</summary>
    public partial class World
    {
        // ------------------------------------------------------------------ tanks
        public static int PaneId(int tank, int pane) => 1000 + tank * 8 + pane;
        public static int PropDirtId(int prop) => 1000000 + prop;

        void DoSpawnTank(int id, TankSpec spec, Vector3 pos, float yaw, float lvl, float murk, Water type, int ds, byte da, bool shop)
        {
            if (tanks.TryGetValue(id, out var old)) { UnregisterTankDirt(old); Destroy(old.v.gameObject); }
            var tv = TankView.Build(root, spec, pos, yaw, id);
            Sight.Add(tv);
            var t = new TankRt { id = id, v = tv, level = lvl, murk = murk, type = type, shop = shop, dirtSeed = ds,
                gravelOut = (spec.substrate & 64) != 0 ? 1f
                    : 0f };
            tv.level = lvl;
            tv.murk = murk;
            tv.waterType = type;
            if (info != null) foreach (var sl in info.tankSlots)
                if (sl.title.Length > 0 && (sl.pos - pos).sqrMagnitude < 0.01f)
                {
                    tv.title = sl.title;
                    if (!sl.rock) continue;
                    tv.Sink(sl);
                    SeaCave.I.Real(sl.title);
                }
            int pen = SeaPen.Of(spec);
            if (pen >= 0 && info != null && pen < info.pens.Count)
            {
                tv.title = info.pens[pen].title;
                tv.Sink(info.pens[pen]);
                if (SeaPens.I != null && SeaPens.I.idle[pen] != null) SeaPens.I.idle[pen].SetActive(false);
            }
            tv.SetWater(lvl, murk, type);
            float amt = da / 255f;
            for (int i = 0; i < 4; i++)
            {
                if (amt > 0 && !(tv.Walled && i > 0))
                {
                    // the rocks hide the back glass inside
                    if (!(i == 1 && tv.RockWall)) tv.panes[i].Generate(ds * 7 + i, amt, DirtKind.Algae, 0);
                    // back outside faces the wall; ponds have no outside
                    if (i != 1 && !spec.Pond) tv.panes[i].Generate(ds * 13 + i, Mathf.Clamp01(amt * 1.1f), DirtKind.Smudge, 1);
                }
                tv.panes[i].Register(PaneId(id, i));
            }
            if (tv.backDirt != null)
            {
                if (amt > 0) tv.backDirt.Generate(ds * 7 + 5, amt, DirtKind.Algae);
                tv.backDirt.Register(PaneId(id, 5));
            }
            if (tv.gravel != null)
            {
                if (amt > 0) tv.gravel.Generate(ds * 3 + 1, amt, DirtKind.Debris);
                tv.gravel.Register(PaneId(id, 4));
            }
            tanks[id] = t;
            if (id >= nextTankId) nextTankId = id + 1;
            NavGrid.Invalidate(); // shoppers walk round the new tank
        }

        void UnregisterTankDirt(TankRt t)
        {
            for (int i = 0; i < Surfaces; i++) DirtSurface.Registry.Remove(PaneId(t.id, i));
        }

        /// <summary>Things of a tank that get dirty, by pane number: 0-3 the glass, 4 the floor, 5 a sculpted back wall.</summary>
        public const int Surfaces = 6;

        /// <summary>Another backdrop goes up (every peer): the new wall is clean, and the algae on the glass behind it is gone.</summary>
        void PutBackdrop(TankRt t, int type)
        {
            DirtSurface.Registry.Remove(PaneId(t.id, 5));
            t.v.SetBackdrop(type, true);
            if (t.v.backDirt == null) return;
            t.v.backDirt.Register(PaneId(t.id, 5));
            t.v.panes[1].ClearLayer(0);
        }

        // ------------------------------------------------------------------ props
        void DoSpawnProp(int id, int item, Vector3 pos, Quaternion rot, bool broken, int tank, int slot, ulong holder, int ds, byte da,
            int content, int count)
        {
            if (props.TryGetValue(id, out var old))
            {
                if (old.v.dirt) DirtSurface.Registry.Remove(old.v.dirt.id);
                Destroy(old.v.gameObject);
                props.Remove(id);
            }
            var def = ItemDB.Get(item);
            if (def == null) return;
            bool dirt = def.cat == ItemCat.Decor || def.cat == ItemCat.Plant || def.cat == ItemCat.Equipment;
            var pv = PropView.Create(def.model, root, broken, dirt);
            pv.name = "Prop_" + id + "_" + def.name;
            if (def.cat == ItemCat.Care && count <= 0) count = def.units; // a new tray is full (an empty one is gone)
            var p = new PropRt { id = id, def = def, v = pv, broken = broken, content = content, count = count, dirtSeed = ds,
                dirtAmt = da };
            float size = RoomItems.ScaleOf(p);
            if (size != 1f) pv.transform.localScale = Vector3.one * size;
            if (def.cat == ItemCat.Room) RoomView.Dress(p);
            var tag = pv.gameObject.AddComponent<PropTag>();
            tag.id = id;
            props[id] = p;
            if (pv.dirt != null)
            {
                pv.dirt.kind = def.cat == ItemCat.Equipment ? DirtKind.Grime : DirtKind.Algae;
                if (da > 0) pv.dirt.Generate(ds, da / 255f, pv.dirt.kind);
                pv.dirt.Register(PropDirtId(id));
            }
            if (holder != NoOne)
            {
                p.holder = holder;
                pv.transform.SetParent(root, false);
                pv.transform.position = pos;
                SetPropColliders(p, false);
            }
            else DoPlace(p, pos, rot, tank, slot);
            if (da > 0 && holder == NoOne && tank >= 0 && slot < 0 && PropArt.IsNatural(def.model) && tanks.TryGetValue(tank, out var st)
                && !st.shop)
                Scapes.Reachable(p, st.v);
            if (id >= nextPropId) nextPropId = id + 1;
            if (def.cat == ItemCat.Care) ShowTray(p);
            else if (Shelves.IsShelf(def.model) || def.cat == ItemCat.Room && p.count == 1) { NavGrid.Invalidate(); Physics.SyncTransforms(); } // shoppers walk round it
        }

        void DoPlace(PropRt p, Vector3 pos, Quaternion rot, int tank, int slot)
        {
            p.holder = NoOne;
            p.flying = false;
            p.cart = -1;
            p.tank = tank;
            p.slot = slot;
            Transform parent = root;
            if (tank >= 0 && tanks.TryGetValue(tank, out var t)) parent = slot >= 0 ? t.v.slots[slot] : t.v.decorRoot;
            p.T.SetParent(parent, false);
            if (slot >= 0) { p.T.localPosition = Vector3.zero; p.T.localRotation = Quaternion.identity; }
            else { p.T.position = pos; p.T.rotation = rot; }
            p.T.localScale = Vector3.one * RoomItems.ScaleOf(p);
            if (PropArt.IsNatural(p.def.model))
            {
                // (only water moves the leaves)
                TankRt wt = null;
                if (tank >= 0) tanks.TryGetValue(tank, out wt);
                p.v.rend.sharedMaterial = wt != null && !wt.Land ? NatArt.Mat : NatArt.Still;
                FallView.Home(p.v, wt != null && slot < 0 ? wt.v : null);
                DirtSurface.Glass(p.v, wt != null && PropArt.Get(p.def.model).bounds.max.y * p.def.scale < wt.v.spec.size.y ? wt.v : null);
            }
            SetPropColliders(p, true);
        }

        void SetPropColliders(PropRt p, bool on)
        {
            // (out of its tank: the leaves are whole again)
            if (p.v)
            {
                p.v.SetCol(on);
                if (!on && PropArt.IsNatural(p.def.model)) { DirtSurface.Glass(p.v, null); FallView.Home(p.v, null); }
            }
        }

        public PropRt PropAt(Collider c)
        {
            if (c == null) return null;
            var tag = c.GetComponentInParent<PropTag>();
            if (tag != null && props.TryGetValue(tag.id, out var p)) return p;
            return null;
        }

        public TankRt TankOf(Collider c)
        {
            if (c == null) return null;
            var tv = c.GetComponentInParent<TankView>();
            if (tv != null && tanks.TryGetValue(tv.index, out var t)) return t;
            return null;
        }

        /// <summary>The water in <paramref name="t"/> is too shallow for a fish of this size to swim in.</summary>
        public static bool Stranded(TankRt t, FishSpecies sp, bool shown)
        {
            // (land animals stand on their own feet)
            var v = t.v;
            if (v == null || sp.critter != null) return false;
            if (v.Viv)
                return (shown ? v.PoolTopLocal : v.PoolTopAt(t.level)) - v.BedY(v.PoolDeep.x, v.PoolDeep.z) < Mathf.Max(0.02f,
                    sp.length * 0.3f);
            float top = shown ? v.WaterTopLocal : v.glassBottom + v.spec.size.y * 0.92f * t.level;
            return top - v.baseY < Mathf.Max(0.025f, sp.length * 0.3f);
        }

        public PropRt EquipIn(TankRt t, EquipType e)
        {
            foreach (var p in props.Values) if (p.tank == t.id && p.slot == (int)e) return p;
            return null;
        }

        // ------------------------------------------------------------------ fish
        void DoSpawnFish(int uid, int sp, FC c, int cid, Vector3 pos, byte flags, float sick, bool dead, bool owned, bool stolen, bool hot)
        {
            if (fish.TryGetValue(uid, out var old))
            {
                if (old.v) Destroy(old.v.gameObject);
                fish.Remove(uid);
            }
            var s = FishDB.Get(sp);
            var a = new FishAgent { uid = uid, sp = s, pos = pos, flags = flags, sick = sick, owned = owned, yaw = (uid * 77) % 360 };
            a.state = dead ? FishState.Dead : FishState.Swim;
            var f = new FishRt { a = a, stolen = stolen, young = (byte)(flags >> 4) };
            f.v = FishView.Create(s, root);
            f.v.name = "Fish_" + uid + "_" + s.name;
            fish[uid] = f;
            DoMoveFish(f, c, cid, pos, sick, dead, stolen, hot);
            if (uid >= nextFishId) nextFishId = uid + 1;
        }

        /// <summary>In a giant tank a fish is as long as it is in the sea, not as long as the scaled-up aquarium would make it:
        /// how many times its aquarium length (small reef fish 2.6x, sharks and rays 6x).</summary>
        /// <summary>How much bigger than usual a fish is drawn in this tank: the giants of Sea Life Bay, and out in the sea everybody eats well.</summary>
        public static float SizeIn(TankView tv, FishSpecies s) => tv == null ? 1f : tv.Giant ? GiantFish(s) / tv.K : tv.spec.Pen ? SeaPen.Grown(s) : 1f;

        public static float GiantFish(FishSpecies s) => Mathf.Lerp(2.6f, 6f, Mathf.InverseLerp(0.22f, 0.45f, s.length));

        void DoMoveFish(FishRt f, FC c, int cid, Vector3 pos, float sick, bool dead, bool stolen, bool hot)
        {
            // (a new home: start thinking afresh, on the ground)
            if (f.c != c || f.cid != cid)
            {
                f.a.mind = null;
                f.a.surf = 0;
                f.a.wet = 0;
            }
            f.a.sentSick = sick;
            f.c = c;
            f.cid = cid;
            f.a.sick = sick;
            f.stolen = stolen;
            f.hot = hot;
            f.a.state = dead ? FishState.Dead
                : c == FC.Tank ? FishState.Swim
                : c == FC.Floor ? FishState.Floor
                : c == FC.Bucket ? FishState.Bucket
                : c == FC.Pocket ? FishState.Pocket
                : FishState.Netted;
            f.a.pos = pos;
            f.netPos = pos;
            f.hasNet = false;
            f.a.dryTime = 0;
            Transform parent = root;
            TankRt t0 = null;
            if (c == FC.Tank && tanks.TryGetValue(cid, out t0)) parent = t0.v.fishRoot;
            f.v.transform.SetParent(parent, false);
            bool inGiant = c == FC.Tank && t0 != null && t0.v != null && t0.v.Giant;
            f.v.rate = inGiant ? 1.4f / Mathf.Sqrt(t0.v.K) : 1f;
            f.v.transform.localScale = Vector3.one * (c == FC.Tank && t0 != null ? SizeIn(t0.v, f.a.sp) : 1f) * Breeding.Size(f.young);
            f.v.transform.localPosition = pos;
            f.v.dead = dead;
            f.v.pale = sick;
            f.v.wet = 0;
            f.v.held = c == FC.Net || c == FC.Bucket || c == FC.Bag;
            f.v.flopping = c == FC.Floor && !dead;
            f.v.viewModel = c == FC.Net && (ulong)cid == NetBoot.LocalId;
            bool visible = c == FC.Tank || c == FC.Floor || c == FC.Net || c == FC.Bucket;
            f.v.gameObject.SetActive(visible && c != FC.Gone);
            // landing on the floor: a first big flop off wherever it fell from
            f.floorVel = c == FC.Floor && !dead ? new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(1.2f, 2.4f),
                UnityEngine.Random.Range(-1.2f, 1.2f))
                : Vector3.zero;
        }

        public List<FishRt> FishIn(FC c, int cid)
        {
            var l = new List<FishRt>();
            foreach (var f in fish.Values) if (f.c == c && f.cid == cid) l.Add(f);
            return l;
        }

        public int CountFish(FC c, int cid)
        {
            int n = 0;
            foreach (var f in fish.Values) if (f.c == c && f.cid == cid) n++;
            return n;
        }
    }
}
