using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The events (`Op.*`) every peer applies the same way: the only place where the shared world changes.</summary>
    public partial class World
    {
        // ------------------------------------------------------------------ applying (everyone)
        public void ApplyAll(byte[] data)
        {
            var r = new R(data);
            while (r.More)
            {
                byte op = r.B();
                try { Apply(op, r); }
                catch (Exception e) { Debug.LogError("[TF] apply op " + op + " failed: " + e); return; }
            }
        }

        void Apply(byte op, R r)
        {
            switch (op)
            {
                case Op.SnapBegin: synced = true; snapApplying = true; break;
                case Op.SnapEnd: snapApplying = false; break;
                case Op.LoadLoc: ApplyLoadLoc(r); break;
                case Op.TankSpawn: ApplyTankSpawn(r); break;
                case Op.TankWater: ApplyTankWater(r); break;
                case Op.PropParts: ApplyPropParts(r); break;
                case Op.Gravel: ApplyGravel(r); break;
                case Op.Backdrop: ApplyBackdrop(r); break;
                case Op.Night: ApplyNight(r); break;
                case Op.Van: ApplyTown(r); break;
                case Op.Cart: ApplyCart(r); break;
                case Op.Bench: ApplyBench(r); break;
                case Op.Tiny: ApplyTiny(r); break;
                case Op.Growth: ApplyGrowth(r); break;
                case Op.TankMove: ApplyTankMove(r); break;
                case Op.Puddle: ApplyPuddle(r); break;
                case Op.Ride: ApplyRide(r); break;
                case Op.HighFive:
                {
                    ulong a = r.U(), b = r.U();
                    if (synced) HighFive.Begin(a, b);
                    break;
                }
                case Op.Feed: ApplyFeed(r); break;
                case Op.Climate: ApplyClimate(r); break;
                case Op.Door: ApplyDoor(r); break;
                case Op.Price: ApplyPrice(r); break;
                case Op.Hurt: ApplyHurt(r); break;
                case Op.Radio: TF.Radio.Get().Apply(Cue.Read(r)); break;
                case Op.Lights:
                {
                    lightsOff = r.Bo();
                    if (synced) Locations.SetRoomLights(!lightsOff, false);
                    break;
                }
                case Op.Air: ApplyAir(r); break;
                case Op.TankRemove: ApplyTankRemove(r); break;
                case Op.PropSpawn: ApplyPropSpawn(r); break;
                case Op.PropPlace: ApplyPropPlace(r); break;
                case Op.PropHold: ApplyPropHold(r); break;
                case Op.PropThrow: ApplyPropThrow(r); break;
                case Op.PropRemove: ApplyPropRemove(r); break;
                case Op.PropBroken: ApplyPropBroken(r); break;
                case Op.PropContent: ApplyPropContent(r); break;
                case Op.FishSpawn: ApplyFishSpawn(r); break;
                case Op.FishMove: ApplyFishMove(r); break;
                case Op.FishRemove: ApplyFishRemove(r); break;
                case Op.Vet: ApplyVet(r); break;
                case Op.Strokes: ApplyStrokes(r); break;
                case Op.DirtSnap: ApplyDirtSnap(r); break;
                case Op.DirtClear: ApplyDirtClear(r); break;
                case Op.Fx: ApplyFx(r); break;
                case Op.Sound: ApplySound(r); break;
                case Op.Toast: ApplyToast(r); break;
                case Op.Popup: ApplyPopup(r); break;
                case Op.Chat: ApplyChat(r); break;
                case Op.Meta: ApplyMeta(r); break;
                case Op.Wash: washClock = 0; break;
                case Op.Breed: ApplyBreed(r); break;
                case Op.Shy: ApplyShy(r); break;
                case Op.Clock:
                {
                    float h = r.F();
                    if (!IsServer) Meta.I.hours = h;
                    break;
                }
                case Op.NpcSpawn: ApplyNpcSpawn(r); break;
                case Op.NpcGoal: ApplyNpcGoal(r); break;
                case Op.NpcSay: ApplyNpcSay(r); break;
                case Op.NpcReact: ApplyNpcReact(r); break;
                case Op.NpcRemove:
                {
                    int id = r.I();
                    if (npcs.TryGetValue(id, out var n)) { Destroy(n.gameObject); npcs.Remove(id); }
                    break;
                }
                case Op.Hose: ApplyHose(r); break;
                case Op.Caught: ApplyCaught(r); break;
                default:
                    throw new Exception("unknown op " + op);
            }
        }

        void ApplyLoadLoc(R r)
        {
            int ep = r.I(), loc = r.I(), seed = r.I();
            DoLoadLocation(ep, loc, seed);
            loadedAt = Time.time;
        }

        void ApplyTankSpawn(R r)
        {
            int id = r.I();
            var spec = ReadSpec(r);
            var pos = r.V();
            float yaw = r.F();
            float lvl = r.F(), murk = r.F();
            var type = (Water)r.B();
            int ds = r.I();
            byte da = r.B();
            byte kind = r.B();
            if (!synced) return;
            DoSpawnTank(id, spec, pos, yaw, lvl, murk, type, ds, da, (kind & 1) != 0);
            tanks[id].show = (kind & 2) != 0;
        }

        void ApplyTankWater(R r)
        {
            int id = r.I();
            float lvl = r.F(), murk = r.F();
            byte wb = r.B();
            var type = (Water)(wb & 63);
            if (tanks.TryGetValue(id, out var t))
            {
                t.level = lvl;
                t.murk = murk;
                t.type = type;
                if (t.Land) t.v.SetBrack((wb & 64) != 0);
                t.v.SetWater(lvl, murk, type);
            }
        }

        void ApplyPropParts(R r)
        {
            int id = r.I();
            int n = r.B();
            var list = new List<Part>(n);
            for (int i = 0; i < n; i++) list.Add(new Part { item = r.I(), pos = r.V(), rot = r.Q() });
            if (props.TryGetValue(id, out var p))
            {
                p.parts = list;
                bool had = p.v.dirt != null;
                p.v.BuildCreation(list, id);
                if (!had && p.v.dirt != null)
                {
                    p.v.dirt.kind = DirtKind.Algae;
                    p.v.dirt.Register(PropDirtId(id));
                }
                p.v.name = "Prop_" + id + "_" + Workshop.CreationName(list);
            }
        }

        void ApplyGravel(R r)
        {
            int id = r.I();
            int sub = r.B();
            float outK = r.B() / 255f;
            if (tanks.TryGetValue(id, out var t))
            {
                t.gravelOut = outK;
                if (t.v != null) t.v.SetGravel(sub, outK);
            }
        }

        void ApplyBackdrop(R r)
        {
            int id = r.I();
            int type = r.B();
            if (tanks.TryGetValue(id, out var t) && t.v != null) PutBackdrop(t, type);
        }

        void ApplyFeed(R r)
        {
            int tid = r.I();
            var at = r.V();
            ulong who = r.U();
            byte food = r.B();
            if (synced && tanks.TryGetValue(tid, out var ft)) Feeding.Begin(ft, at, who, food);
        }

        void ApplyAir(R r)
        {
            int id = r.I();
            float ox = r.B() / 255f;
            bool outA = r.Bo();
            float secs = r.U16();
            if (tanks.TryGetValue(id, out var t))
            {
                t.oxygen = ox;
                t.airOut = outA;
                t.airSecondsLeft = secs >= 65535 ? -1 : secs;
            }
        }

        void ApplyTankRemove(R r)
        {
            int id = r.I();
            if (tanks.TryGetValue(id, out var t))
            {
                UnregisterTankDirt(t);
                Destroy(t.v.gameObject);
                tanks.Remove(id);
                NavGrid.Invalidate();
            }
            var gone = new List<int>();
            foreach (var g in growths.Values) if (g.tank == id) gone.Add(g.id);
            foreach (var gid in gone) growths.Remove(gid);
        }

        void ApplyPropSpawn(R r)
        {
            int id = r.I(), item = r.I();
            var pos = r.V();
            var rot = r.Q();
            bool broken = r.Bo();
            int tank = r.I(), slot = r.I();
            ulong holder = r.U();
            int ds = r.I();
            byte da = r.B();
            int content = r.I(), count = r.I();
            if (!synced) return;
            DoSpawnProp(id, item, pos, rot, broken, tank, slot, holder, ds, da, content, count);
        }

        void ApplyPropPlace(R r)
        {
            int id = r.I();
            var pos = r.V();
            var rot = r.Q();
            int tank = r.I(), slot = r.I();
            if (props.TryGetValue(id, out var p)) DoPlace(p, pos, rot, tank, slot);
        }

        void ApplyPropHold(R r)
        {
            int id = r.I();
            ulong h = r.U();
            if (props.TryGetValue(id, out var p))
            {
                p.holder = h;
                p.flying = false;
                p.cart = -1;
                if (h != NoOne)
                {
                    if (tanks.TryGetValue(p.tank, out var t) && t.Land && t.v != null) t.v.HoldLid(0.8f);
                    p.tank = -1;
                    p.slot = -1;
                    p.T.SetParent(root, true);
                }
                SetPropColliders(p, h == NoOne);
            }
        }

        void ApplyPropThrow(R r)
        {
            int id = r.I();
            var pos = r.V();
            var vel = r.V();
            ulong by = r.U();
            if (props.TryGetValue(id, out var p))
            {
                p.holder = NoOne;
                p.cart = -1;
                p.tank = -1;
                p.slot = -1;
                p.T.SetParent(root, true);
                p.T.position = pos;
                p.vel = vel;
                p.flying = true;
                p.thrower = by;
                p.flyT = 0;
                SetPropColliders(p, false);
            }
        }

        void ApplyPropRemove(R r)
        {
            int id = r.I();
            if (props.TryGetValue(id, out var p))
            {
                if (p.v.dirt != null) DirtSurface.Registry.Remove(p.v.dirt.id);
                if (Shelves.IsShelf(p.def.model) || RoomItems.IsUp(p)) { p.v.gameObject.SetActive(false); NavGrid.Invalidate(); }
                Destroy(p.v.gameObject);
                props.Remove(id);
            }
        }

        void ApplyPropBroken(R r)
        {
            int id = r.I();
            bool b = r.Bo();
            if (props.TryGetValue(id, out var p)) { p.broken = b; p.v.Build(p.def.model, b, false); }
        }

        void ApplyPropContent(R r)
        {
            int id = r.I(), c = r.I(), n = r.I();
            if (props.TryGetValue(id, out var p))
            {
                p.content = c;
                p.count = n;
                if (p.def.cat == ItemCat.Care) ShowTray(p);
            }
        }

        void ApplyFishSpawn(R r)
        {
            int uid = r.I(), sp = r.I();
            var c = (FC)r.B();
            int cid = r.I();
            var pos = r.V();
            byte flags = r.B();
            float sick = r.F();
            bool dead = r.Bo();
            bool owned = r.Bo();
            bool stolen = r.Bo();
            byte more = r.B();
            if (!synced) return;
            DoSpawnFish(uid, sp, c, cid, pos, flags, sick, dead, owned, stolen, (more & 1) != 0);
            if (fish.TryGetValue(uid, out var f)) f.bred = (more & 2) != 0;
        }

        void ApplyFishMove(R r)
        {
            int uid = r.I();
            var c = (FC)r.B();
            int cid = r.I();
            var pos = r.V();
            float sick = r.F();
            bool dead = r.Bo();
            bool stolen = r.Bo();
            bool hot = r.Bo();
            if (fish.TryGetValue(uid, out var f)) DoMoveFish(f, c, cid, pos, sick, dead, stolen, hot);
        }

        void ApplyFishRemove(R r)
        {
            int uid = r.I();
            if (fish.TryGetValue(uid, out var f))
            {
                if (f.v) Destroy(f.v.gameObject);
                fish.Remove(uid);
            }
        }

        void ApplyStrokes(R r)
        {
            int ep = r.I();
            ulong from = r.U();
            int n = r.U16();
            bool skip = ep != epoch || from == NetBoot.LocalId;
            for (int i = 0; i < n; i++)
            {
                int sid = r.I();
                var lp = r.V();
                float rad = r.F();
                int str = r.U16();
                int layer = (sbyte)r.B();
                bool smear = layer >= PlayerTools.SmearCode;
                var push = smear ? r.V() : Vector3.zero;
                if (skip || !DirtSurface.Registry.TryGetValue(sid, out var ds)) continue;
                if (smear) ds.Smear(lp, push, rad, layer - PlayerTools.SmearCode - 1);
                else ds.Stroke(lp, rad, str, layer);
            }
        }

        void ApplyDirtSnap(R r)
        {
            int ep = r.I(), sid = r.I();
            long init = r.L(), i0 = r.L(), i1 = r.L();
            var rle = r.Bytes();
            if (ep == epoch && DirtSurface.Registry.TryGetValue(sid, out var ds)) ds.LoadSnapshot(rle, init, i0, i1);
        }

        void ApplyDirtClear(R r)
        {
            int ep = r.I(), sid = r.I();
            if (ep == epoch && DirtSurface.Registry.TryGetValue(sid, out var ds))
            {
                ds.ClearLayer(0);
                if (ds.layered) ds.ClearLayer(1);
            }
        }

        void ApplyFx(R r)
        {
            byte kind = r.B();
            var p = r.V();
            var d = r.V();
            PlayFx(kind, p, d);
        }

        void ApplySound(R r)
        {
            byte kind = r.B();
            var p = r.V();
            Sfx.At((SfxId)kind, p);
        }

        void ApplyToast(R r)
        {
            string txt = r.Str();
            int col = r.I();
            ulong to = r.U();
            if (to == NoOne || to == NetBoot.LocalId) HUD.Toast(txt, (ToastKind)col);
        }

        void ApplyPopup(R r)
        {
            string title = r.Str(), body = r.Str();
            ulong to = r.U();
            if (to == NoOne || to == NetBoot.LocalId) HUD.Popup(title, body);
        }

        void ApplyChat(R r)
        {
            string who = r.Str(), txt = r.Str();
            int ch = r.I();
            HUD.Chat(who, txt, ch);
        }

        void ApplyMeta(R r)
        {
            var b = r.Bytes();
            string outList = r.Str();
            if (!IsServer) { Meta.I.Read(new R(b)); jobOut = outList; }
            Meta.Changed();
            if (locId == 0) ShopLooks.Refresh(info);
        }

        void ApplyNpcSpawn(R r)
        {
            int id = r.I();
            int kind = r.I();
            var pos = r.V();
            float yaw = r.F();
            int look = r.I();
            string name = r.Str();
            if (!synced) return;
            if (npcs.TryGetValue(id, out var old)) { Destroy(old.gameObject); npcs.Remove(id); }
            var n = Npc.Create(root, id, kind, pos, yaw, look, name);
            npcs[id] = n;
        }

        void ApplyNpcGoal(R r)
        {
            int id = r.I();
            var goal = r.V();
            byte mood = r.B();
            if (npcs.TryGetValue(id, out var n)) { n.goal = goal; n.mood = mood; }
        }

        void ApplyNpcSay(R r)
        {
            int id = r.I();
            string s = r.Str();
            if (npcs.TryGetValue(id, out var n)) n.Say(s);
        }

        void ApplyNpcReact(R r)
        {
            int id = r.I();
            var kind = (NpcHit)r.B();
            var dir = r.V();
            var face = (Face)r.B();
            string line = r.Str();
            if (npcs.TryGetValue(id, out var n)) n.React(kind, dir, face, line);
        }

        void ApplyHose(R r)
        {
            int idx = r.B();
            ulong holder = r.U();
            if (idx >= 0 && idx < hoseHolder.Length) hoseHolder[idx] = holder;
        }

        void ApplyCaught(R r)
        {
            ulong who = r.U();
            int npc = r.I();
            if (npcs.TryGetValue(npc, out var n)) n.Say("HEY! THIEF!");
            if (who == NetBoot.LocalId)
            {
                HUD.Toast("CAUGHT STEALING! Fish returned and you got fined.", ToastKind.Bad);
                CamShake.Add(0.5f);
            }
        }
    }
}
