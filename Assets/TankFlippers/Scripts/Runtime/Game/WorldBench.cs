using UnityEngine;

namespace TF
{
    /// <summary>The repair bench in the shop's back room: server rules and the replicated state (see <see cref="Bench"/>).</summary>
    public partial class World
    {
        public BenchState bench = new BenchState();
        bool benchDirty;
        float benchSendT;
        int benchHidden = -1;

        public bool HasBench => info != null && info.benchPos != Vector3.zero && locId == 0;
        public Vector3 BenchPos => root.TransformPoint(info.benchPos);
        public Quaternion BenchRot => root.rotation;
        public Vector3 BenchPoint(Vector3 local) => root.TransformPoint(info.benchPos + local);

        // ------------------------------------------------------------------ replication
        void WriteBench(W w)
        {
            w.I(bench.prop).B(bench.stage).Bo(bench.kit).B(bench.fails).B((byte)bench.pieces.Count);
            foreach (var p in bench.pieces)
                w.B((byte)p.kind).B((byte)Mathf.RoundToInt(Mathf.Clamp01(p.dirt) * 255))
                    .B((byte)((p.bad ? 1 : 0) | (p.fresh ? 2 : 0) | (p.state << 2)));
        }

        void ApplyBench(R r)
        {
            bench.prop = r.I();
            bench.stage = r.B();
            bench.kit = r.Bo();
            bench.fails = r.B();
            int n = r.B();
            while (bench.pieces.Count < n) bench.pieces.Add(new BenchPiece());
            while (bench.pieces.Count > n) bench.pieces.RemoveAt(bench.pieces.Count - 1);
            for (int i = 0; i < n; i++)
            {
                var p = bench.pieces[i];
                p.kind = (PieceKind)r.B();
                p.dirt = r.B() / 255f;
                int f = r.B();
                p.bad = (f & 1) != 0;
                p.fresh = (f & 2) != 0;
                p.state = (byte)((f >> 2) & 3);
            }
            SyncBenchView();
        }

        /// <summary>Hides the real device while its pieces are on the bench and keeps the bench view alive.</summary>
        void SyncBenchView()
        {
            int want = bench.prop >= 0 && bench.stage >= 1 ? bench.prop : -1;
            if (benchHidden != want)
            {
                if (benchHidden >= 0 && props.TryGetValue(benchHidden, out var old)) ShowProp(old, true);
                benchHidden = want;
                if (want >= 0 && props.TryGetValue(want, out var p)) ShowProp(p, false);
            }
            if (bench.prop >= 0 && HasBench) BenchView.Ensure(this);
            else BenchView.Remove();
        }

        static void ShowProp(PropRt p, bool on)
        {
            if (p.v == null) return;
            foreach (var r in p.v.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            foreach (var c in p.v.GetComponentsInChildren<Collider>(true)) c.enabled = on;
        }

        void ResetBench()
        {
            bench = new BenchState();
            benchHidden = -1;
            benchDirty = false;
            BenchView.Remove();
        }

        void SendBench()
        {
            WriteBench(E(Op.Bench));
            Commit();
            benchDirty = false;
            benchSendT = 0.1f;
        }

        // ------------------------------------------------------------------ server
        void BenchTick(float dt)
        {
            if (bench.prop < 0) return;
            if (!props.TryGetValue(bench.prop, out var p) || p.holder != NoOne || p.tank >= 0)
            {
                bench = new BenchState();
                SendBench();
                return;
            }
            benchSendT -= dt;
            if (benchDirty && benchSendT <= 0) SendBench();
        }

        /// <summary>Is the device on the bench and already in pieces (so it can't be picked up)?</summary>
        public bool BenchLocked(int propId)
        {
            if (bench.prop != propId || bench.stage == 0) return false;
            foreach (var p in bench.pieces) if (p.state != Bench.OnDevice) return true;
            return false;
        }

        void BenchCmd(ulong from, R r)
        {
            byte sub = r.B();
            int a = r.I();
            float f = r.F();
            if (!HasBench) return;
            var np = NetPlayer.Get(from);
            if (np == null || !Bench.Near(np.transform.position, BenchPos)) return;
            var b = bench;
            var at = BenchPoint(Bench.Device) + Vector3.up * 0.1f;
            switch (sub)
            {
                case 0: // put a device on the bench
                    {
                        if (!props.TryGetValue(a, out var p) || p.holder != from) return;
                        if (p.def.cat != ItemCat.Equipment)
                        {
                            S_Toast("Only pumps, filters, heaters and lights come apart here.", ToastKind.Info, from);
                            return;
                        }
                        if (b.prop >= 0 && props.ContainsKey(b.prop))
                        {
                            S_Toast("The bench is busy: finish the " + props[b.prop].def.name + " first.", ToastKind.Info, from);
                            return;
                        }
                        var pos = BenchPoint(Bench.Device);
                        var rot = BenchRot;
                        E(Op.PropPlace).I(p.id).V(pos).Q(rot).I(-1).I(-1);
                        Commit();
                        bench = b = new BenchState { prop = p.id, stage = 1 };
                        var lay = Bench.Layout(p.def.equip);
                        var rng = new System.Random(srng.Next());
                        for (int i = 0; i < lay.Length; i++)
                            b.pieces.Add(new BenchPiece { kind = lay[i].k, dirt = lay[i].k == PieceKind.Sponge ? 1f
                                : 0.55f + (float)rng.NextDouble() * 0.45f });
                        if (p.broken && lay.Length > 1)
                        {
                            int bad = 1 + rng.Next(lay.Length - 1);
                            b.pieces[bad].bad = true;
                            if (lay.Length > 4 && rng.NextDouble() < 0.35) b.pieces[1 + (bad % (lay.Length - 1))].bad = true;
                        }
                        SendBench();
                        S_Sound(SfxId.Clack, at);
                        S_Toast(p.broken ? "Take it apart: hold [LMB] on it to unscrew the pieces."
                            : "A service: take it apart and clean it, it'll work like new.", ToastKind.Info, from);
                        return;
                    }
                case 1: // unscrew the top piece
                    {
                        if (b.stage != 1) return;
                        int i = Bench.TopPiece(b);
                        if (i < 0) return;
                        b.pieces[i].state = Bench.OnMat;
                        if (Bench.TopPiece(b) < 0) b.stage = 2;
                        SendBench();
                        S_Sound(SfxId.Unscrew, at);
                        if (b.stage == 2)
                            S_Toast("All apart! Scrub every piece clean: the dirt hides what's broken.", ToastKind.Info, from);
                        return;
                    }
                case 2: // scrub (batched, a little per message)
                    {
                        if (a < 0 || a >= b.pieces.Count || b.stage == 0) return;
                        var pc = b.pieces[a];
                        if (pc.state == Bench.Scrapped) return;
                        float was = pc.dirt;
                        pc.dirt = Mathf.Max(0, pc.dirt - Mathf.Clamp(f, 0, 0.35f));
                        if (was >= Bench.CleanDirt && pc.dirt < Bench.CleanDirt)
                        {
                            pc.dirt = 0;
                            SendBench();
                            S_Fx(1, BenchPoint(PieceLocal(a)), Vector3.up);
                        }
                        else benchDirty = true;
                        return;
                    }
                case 3: // into the scrap bin
                    {
                        if (a < 1 || a >= b.pieces.Count || b.stage != 2) return;
                        var pc = b.pieces[a];
                        if (pc.state != Bench.OnMat) return;
                        pc.state = Bench.Scrapped;
                        SendBench();
                        S_Sound(SfxId.Thud, BenchPoint(Bench.Scrap));
                        if (pc.bad)
                        {
                            S_Toast("Good riddance! Now fit a new " + Bench.Name(pc.kind).ToLowerInvariant() + ".", ToastKind.Good, from);
                            Meta.I.xp += 3;
                            S_Meta();
                        }
                        else S_Toast("That " + Bench.Name(pc.kind).ToLowerInvariant() + " was fine... into the scrap with it anyway.",
                            ToastKind.Warn, from);
                        return;
                    }
                case 4: // a new piece from the Spare Parts Kit
                    {
                        if (a < 0) a = Bench.Missing(b);
                        if (a < 1 || a >= b.pieces.Count || b.pieces[a].state != Bench.Scrapped) return;
                        if (!b.kit)
                        {
                            if (Meta.I.supplies[1] <= 0)
                            {
                                S_Toast("No Spare Parts Kit! Order one on the Shop PC, or grab one at Sparky's.", ToastKind.Warn, from);
                                return;
                            }
                            Meta.I.supplies[1]--;
                            b.kit = true;
                            S_Meta();
                            S_Toast("Opened a Spare Parts Kit (" + Meta.I.supplies[1] + " left).", ToastKind.Info, from);
                        }
                        var pc = b.pieces[a];
                        pc.state = Bench.OnMat;
                        pc.bad = false;
                        pc.fresh = true;
                        pc.dirt = 0;
                        SendBench();
                        S_Sound(SfxId.Pick, BenchPoint(Bench.Kit));
                        return;
                    }
                case 5: // fit a piece back on
                    {
                        if (a < 1 || a >= b.pieces.Count || b.stage != 2) return;
                        string why = Bench.AssembleBlock(b);
                        if (why != null) { S_Toast(why + ".", ToastKind.Info, from); return; }
                        int next = Bench.NextFit(b);
                        if (next < 0) return;
                        if (a != next)
                        {
                            S_Toast("Not yet! The " + Bench.Name(b.pieces[next].kind).ToLowerInvariant() + " goes on first.",
                                ToastKind.Warn, from);
                            S_Sound(SfxId.Bonk, at);
                            return;
                        }
                        b.pieces[a].state = Bench.Fitted;
                        S_Sound(SfxId.Screw, at);
                        if (Bench.NextFit(b) >= 0) { SendBench(); return; }
                        PowerTest(from);
                        return;
                    }
            }
        }

        /// <summary>Everything is back on: switch it on. A bad piece inside goes bang and the lot bursts apart.</summary>
        void PowerTest(ulong from)
        {
            var b = bench;
            var at = BenchPoint(Bench.Device) + Vector3.up * 0.12f;
            bool ok = true;
            foreach (var pc in b.pieces) if (pc.bad) ok = false;
            if (!ok)
            {
                b.fails++;
                for (int i = 1; i < b.pieces.Count; i++) b.pieces[i].state = Bench.OnMat;
                SendBench();
                S_Fx(4, at, Vector3.up);
                S_Fx(3, at, Vector3.up);
                S_Toast("BZZZT! It still doesn't work: a bad part went back in. Find it!", ToastKind.Bad, from);
                return;
            }
            if (!props.TryGetValue(b.prop, out var p))
            {
                bench = new BenchState();
                SendBench();
                return;
            }
            bool wasBroken = p.broken;
            // clean and fixed BEFORE the bench lets go of it: the device shows up again with the bench reset, and it
            // must not flash its old grime (or the broken look) for a frame
            if (wasBroken) { E(Op.PropBroken).I(p.id).Bo(false); Commit(); }
            if (p.v != null && p.v.dirt != null) { E(Op.DirtClear).I(epoch).I(p.v.dirt.id); Commit(); }
            bench = new BenchState();
            SendBench();
            S_Sound(SfxId.Ding, at);
            S_Fx(7, at, Vector3.up);
            S_Toast(wasBroken ? "It hums! " + p.def.name + " repaired, good as new." : p.def.name + " serviced: spotless inside and out.",
                ToastKind.Good);
            Meta.I.xp += wasBroken ? 25 : 10;
            S_Meta();
        }

        /// <summary>Where piece <paramref name="i"/> sits right now (bench local; for effects).</summary>
        public Vector3 PieceLocal(int i)
        {
            var pc = bench.pieces[i];
            if (pc.state == Bench.OnMat) return Bench.Slot(i);
            if (pc.state == Bench.Scrapped) return Bench.Scrap;
            return Bench.Device
                + (props.TryGetValue(bench.prop, out var p)
                    ? Bench.Layout(p.def.equip)[Mathf.Min(i, Bench.Layout(p.def.equip).Length - 1)].at
                    : Vector3.zero);
        }
    }
}
