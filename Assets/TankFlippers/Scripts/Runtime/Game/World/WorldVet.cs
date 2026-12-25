using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Treatment jobs (docs/VET.md): who is ill, the examination, the vet's case, giving a remedy, getting better. A remedy brings
    /// an animal most of the way; the rest only comes once the cause is gone from its tank.</summary>
    public partial class World
    {
        /// <summary>How far the medicine alone gets an animal, and how long a whole recovery takes (seconds).</summary>
        public const float DoseOnly = 0.6f, Recovery = 32f;
        /// <summary>What a wrong dose costs (the first five of them).</summary>
        public const int WrongDose = 20;

        // server, for this job
        readonly HashSet<int> vetNagged = new HashSet<int>(), vetClear = new HashSet<int>();
        readonly Dictionary<int, float> vetMurk = new Dictionary<int, float>(); // tank -> how cloudy it was
        int vetWrong;
        float vetT, vetCaseT;

        static Ailment JobIll => Meta.I.job != null ? Meta.I.job.Ill : Ailment.None;

        void ResetVet()
        {
            vetNagged.Clear();
            vetClear.Clear();
            vetMurk.Clear();
            vetWrong = 0;
        }

        // ------------------------------------------------------------------ for everybody
        /// <summary>The cause of the illness is gone from this tank.</summary>
        public bool CauseGone(TankRt t, Ailment a)
        {
            switch (a)
            {
                case Ailment.Ich: return t.v.gravel == null || t.v.gravel.Clean01 >= Jobs.CleanDone;
                case Ailment.FinRot:
                case Ailment.RedLeg: return t.level >= 0.3f && t.murk <= ClearWater;
                case Ailment.Bone: return EquipIn(t, EquipType.Light) is PropRt uv && !uv.broken;
                case Ailment.Shed: return ClimateOk(t) || Meta.I.prog[(int)Task.Climate] >= 1f;
                case Ailment.Fungus: return Mess(t.id) == 0;
            }
            return true;
        }

        /// <summary>Murk below this is clear water (the tank card says "cloudy" above it).</summary>
        public const float ClearWater = 0.15f;

        /// <summary>The patients in a tank, a bucket or a carrier: how many, how many nobody has looked at yet, how many still need their
        /// remedy, how many are well again.</summary>
        public Ailment Patients(FC c, int cid, out int all, out int unseen, out int waiting, out int well)
        {
            all = unseen = waiting = well = 0;
            var a = Ailment.None;
            foreach (var f in fish.Values)
            {
                if (f.c != c || f.cid != cid || f.ill == Ailment.None || f.a.state == FishState.Dead) continue;
                a = f.ill;
                all++;
                if (!f.examined) unseen++;
                if (!f.dosed) waiting++;
                if (f.cure >= 1f) well++;
            }
            return a;
        }

        static void WriteVet(W w, FishRt f) => w.I(f.a.uid).B((byte)f.ill).B((byte)((f.examined ? 1 : 0) | (f.dosed ? 2 : 0)))
            .B((byte)Mathf.RoundToInt(Mathf.Clamp01(f.cure) * 250f));

        void ApplyVet(R r)
        {
            int uid = r.I();
            var ill = (Ailment)r.B();
            byte flags = r.B();
            float cure = r.B() / 250f;
            if (!fish.TryGetValue(uid, out var f)) return;
            f.ill = ill;
            f.examined = (flags & 1) != 0;
            f.dosed = (flags & 2) != 0;
            f.cure = cure;
            f.a.weak = ill == Ailment.None ? 0f : 1f - cure;
            if (f.v != null) f.v.SetIll(ill, cure);
        }

        // ------------------------------------------------------------------ the vet's case
        /// <summary>The case's `count`: bit 0 = the lid is up, bits 1..6 = that remedy has been taken out.</summary>
        public static bool CaseOpen(PropRt p) => p != null && p.def.model == PM.VetCase && (p.count & 1) != 0;
        public static bool InCase(PropRt p, int n) => p != null && (p.count & (1 << n)) == 0;

        void S_Case(PropRt c, int count) { E(Op.PropContent).I(c.id).I(c.content).I(count); Commit(); }

        /// <summary>Remedies that went into the bin or the sea turn up in the case again: nobody gets stuck without one.</summary>
        void RefillCases()
        {
            foreach (var c in props.Values)
            {
                if (c.def.model != PM.VetCase || c.count < 2) continue;
                int have = c.count;
                for (int n = 1; n < (int)Ailment.Count; n++)
                {
                    if (InCase(c, n)) continue;
                    bool about = false;
                    foreach (var p in props.Values) if (p.def.id == ItemDB.Remedy((Ailment)n)) { about = true; break; }
                    if (!about) have &= ~(1 << n);
                }
                if (have != c.count) { S_Case(c, have); return; }
            }
        }

        // ------------------------------------------------------------------ server
        void S_Vet(FishRt f)
        {
            f.sentCure = f.cure;
            WriteVet(E(Op.Vet), f);
            Commit();
        }

        /// <summary>A treatment job begins: who has it, and where the vet left the case.</summary>
        void PopulateVet(JobOffer j)
        {
            var rng = new System.Random(j.seed * 3 + 1);
            var d = Ailments.Get(j.Ill);
            foreach (var t in new List<TankRt>(tanks.Values))
            {
                if (t.show) continue;
                var can = new List<FishRt>();
                foreach (var f in fish.Values)
                    if (f.c == FC.Tank && f.cid == t.id && jobFish.Contains(f.a.uid) && Ailments.Fits(j.Ill, f.a.sp)) can.Add(f);
                if (can.Count == 0) continue;
                // white spot goes round the whole tank; a land animal is treated one by one, so not a dozen of them
                int n = d.who == Patient.Fish ? Mathf.CeilToInt(can.Count * (j.Ill == Ailment.Ich ? 0.8f : 0.6f)) : Mathf.Min(can.Count, 5);
                while (can.Count > n) can.RemoveAt(rng.Next(can.Count));
                foreach (var f in can) { f.ill = j.Ill; S_Vet(f); }
                if (j.Has(Task.WaterChange) && !t.Dry)
                {
                    t.murk = Mathf.Max(t.murk, 0.62f);
                    vetMurk[t.id] = t.murk;
                    S_Water(t);
                }
            }
            S_SpawnProp(ItemDB.VetCase, LoadSpot(loadNext++), LoadRot);
        }

        void VetTick(float dt)
        {
            if (JobIll == Ailment.None || locId == 0) return;
            vetT += dt;
            if (vetT < 0.2f) return;
            float step = vetT;
            vetT = 0;
            vetCaseT += step;
            if (vetCaseT > 1f) { vetCaseT = 0; RefillCases(); }
            foreach (var f in new List<FishRt>(fish.Values))
            {
                if (!f.Sick || !f.dosed) continue;
                TankRt t = null;
                bool home = f.c == FC.Tank && tanks.TryGetValue(f.cid, out t), gone = home && CauseGone(t, f.ill);
                float cap = gone ? 1f : DoseOnly;
                if (f.cure >= cap - 0.003f)
                {
                    if (home && !gone && vetNagged.Add(t.id)) S_Toast(Ailments.Get(f.ill).stuck, ToastKind.Warn);
                    continue;
                }
                f.cure = Mathf.Min(cap, f.cure + step / Recovery);
                if (f.cure >= cap || f.cure - f.sentCure > 0.04f) S_Vet(f);
                if (f.cure >= 1f) Healed(f);
            }
        }

        void Healed(FishRt f)
        {
            S_Fx(1, f.v.transform.position, Vector3.up);
            S_Stat(Stat.Cured);
            Patients(f.c, f.cid, out int all, out _, out _, out int well);
            if (well >= all && all > 1) S_Toast("All " + all + " patients in there are healthy again!", ToastKind.Good);
            else if (f.a.sp.critter != null || all == 1) S_Toast("The " + f.a.sp.name + " is healthy again!", ToastKind.Good);
        }

        /// <summary>The van leaves: whoever is as good as healthy counts as cured.</summary>
        void CountNearlyWell()
        {
            foreach (var uid in jobFish)
                if (fish.TryGetValue(uid, out var f) && f.Sick && f.cure >= 0.9f && f.a.state != FishState.Dead) S_Stat(Stat.Cured);
        }

        /// <summary>Water full of germs: no filter and no plant clears it, only a water change does.</summary>
        bool Stale(TankRt t) => vetMurk.ContainsKey(t.id) && !vetClear.Contains(t.id);

        /// <summary>The two tasks only a treatment job has.</summary>
        void VetProgress()
        {
            float sum = 0;
            int n = 0;
            foreach (var uid in jobFish)
            {
                if (!fish.TryGetValue(uid, out var f) || f.ill == Ailment.None || f.a.state == FishState.Dead) continue;
                n++;
                sum += (f.examined ? 0.1f : 0f) + 0.9f * f.cure;
            }
            var pr = Meta.I.prog;
            pr[(int)Task.Treat] = n == 0 ? 0 : sum / n;
            float water = 0;
            foreach (var kv in vetMurk)
            {
                if (!tanks.TryGetValue(kv.Key, out var t)) continue;
                if (t.level >= 0.8f && t.murk <= ClearWater) vetClear.Add(t.id);
                water += vetClear.Contains(t.id) ? 1f
                    : Mathf.Min(0.94f, Mathf.InverseLerp(kv.Value, ClearWater, t.murk) * Mathf.Clamp01(t.level / 0.8f));
            }
            pr[(int)Task.WaterChange] = vetMurk.Count == 0 ? 1 : water / vetMurk.Count;
        }

        // ------------------------------------------------------------------ what players ask for
        /// <summary>Cmd.Vet: 0 examine {where, id}, 1 take remedy {case, n}, 2 put it back {case}, 3 give it {remedy, where, id, animal},
        /// 4 open or shut the lid {case}.</summary>
        void OnVet(ulong from, R r, NetPlayer np)
        {
            byte sub = r.B();
            if (sub == 0)
            {
                var c = (FC)r.B();
                int cid = r.I();
                if (np != null) VetExamine(from, np, c, cid);
                return;
            }
            if (sub == 3)
            {
                int id = r.I();
                var c = (FC)r.B();
                int cid = r.I(), uid = r.I();
                if (np != null && props.TryGetValue(id, out var p) && p.holder == from) VetGive(from, np, p, c, cid, uid);
                return;
            }
            int caseId = r.I(), n = sub == 1 ? r.B() : 0;
            if (np == null || !props.TryGetValue(caseId, out var box) || box.def.model != PM.VetCase || box.holder != NoOne) return;
            if (Vector3.Distance(np.transform.position + Vector3.up * 0.8f, box.T.position) > 4f || TinyOf(from) != null) return;
            var held = HeldBy(from);
            if (sub == 1 && CaseOpen(box) && held == null && HoseOf(from) < 0 && n >= 1 && n < (int)Ailment.Count && InCase(box, n))
            {
                S_Case(box, box.count | 1 << n);
                S_SpawnProp(ItemDB.Remedy((Ailment)n), box.T.position + Vector3.up * 0.1f, box.T.rotation, false, -1, -1, 0, 0, -1, 0,
                    from);
                S_Sound(SfxId.Pick, box.T.position);
            }
            else if (sub == 2 && CaseOpen(box) && held != null && Ailments.IsRemedy(held.def.model))
            {
                int k = (int)Ailments.CuredBy(held.def.model);
                S_RemoveProp(held);
                S_Case(box, box.count & ~(1 << k));
                S_Sound(SfxId.Clack, box.T.position);
            }
            else if (sub == 4)
            {
                S_Case(box, box.count ^ 1);
                S_Sound(CaseOpen(box) ? SfxId.Open : SfxId.Close, box.T.position);
            }
        }

        /// <summary>Is this player near enough to the tank, the bucket or the carrier?</summary>
        bool NearVet(NetPlayer np, FC c, int cid, out Vector3 at)
        {
            at = default;
            var eye = np.transform.position + Vector3.up;
            if (c == FC.Tank)
            {
                if (!tanks.TryGetValue(cid, out var t) || t.v == null) return false;
                at = t.v.LocalToWorld(new Vector3(0, t.Land ? t.v.baseY + 0.1f : t.v.WaterTopLocal, 0));
                return t.v.DistTo(eye) <= 4.5f;
            }
            if (c != FC.Bucket || !props.TryGetValue(cid, out var p)) return false;
            at = p.T.position + Vector3.up * 0.2f;
            return Vector3.Distance(eye, p.T.position) <= 4.5f;
        }

        void VetExamine(ulong from, NetPlayer np, FC c, int cid)
        {
            if (!NearVet(np, c, cid, out var at)) return;
            var ill = Ailment.None;
            int found = 0;
            foreach (var f in new List<FishRt>(fish.Values))
            {
                if (f.c != c || f.cid != cid || !f.Sick) continue;
                ill = f.ill;
                if (f.examined) continue;
                f.examined = true;
                found++;
                S_Vet(f);
            }
            if (ill == Ailment.None) { S_Toast("Everybody in there looks fine.", ToastKind.Info, from); return; }
            var d = Ailments.Get(ill);
            S_Popup("DIAGNOSIS: " + d.name.ToUpperInvariant(),
                d.signs + "\n\nIt comes from " + d.cause + ".\n\n<b>1.</b> Give them the " + d.C + "<b>"
                    + d.brew + "</b></color> from the vet's case.\n<b>2.</b> " + d.fix, from);
            S_Sound(SfxId.Ding, at);
            if (found == 0) return;
            foreach (var o in NetPlayer.All)
                if (o.OwnerClientId != from)
                    S_Toast(np.PlayerName + " examined them: " + d.name + ". They need the " + d.C + d.brew + "</color>.", ToastKind.Info,
                        o.OwnerClientId);
        }

        void VetGive(ulong from, NetPlayer np, PropRt p, FC c, int cid, int uid)
        {
            var brew = Ailments.CuredBy(p.def.model);
            if (brew == Ailment.None || !NearVet(np, c, cid, out var at)) return;
            var d = Ailments.Get(brew);
            // drops and powder go into the water and reach everyone, the other four go on (or into) one animal
            var who = new List<FishRt>();
            if (d.who == Patient.Fish)
            {
                if (c == FC.Tank && tanks.TryGetValue(cid, out var t) && (t.Dry || t.level < 0.3f))
                {
                    S_Toast(t.Dry ? "That goes into water. There is none in here."
                        : "Not enough water in there to dissolve it.", ToastKind.Info, from);
                    return;
                }
                foreach (var f in fish.Values) if (f.c == c && f.cid == cid && f.Sick) who.Add(f);
            }
            else if (fish.TryGetValue(uid, out var one) && one.c == c && one.cid == cid && one.a.state != FishState.Dead)
            {
                at = one.v.transform.position;
                if (one.a.sp.critter == null)
                {
                    S_Toast("That's for animals with legs (or none). The fish swims off, insulted.", ToastKind.Info, from);
                    return;
                }
                if (one.Sick) who.Add(one);
            }
            else return;
            if (who.Count == 0)
            {
                S_Toast("Nothing wrong there. Save it for the patients.", ToastKind.Info, from);
                return;
            }
            var need = Ailments.Get(who[0].ill);
            if (need.id != brew)
            {
                vetWrong++;
                S_Fx(4, at, Vector3.up);
                S_Toast(who[0].examined ? d.brew + " is for " + d.name.ToLowerInvariant() + ". They have " + need.name.ToLowerInvariant()
                    + " and need the " + need.C
                    + need.brew + "</color>." : "That does nothing for them. Examine them first ([Hold E] at the tank).", ToastKind.Warn,
                    from);
                return;
            }
            int fresh = 0;
            foreach (var f in who)
            {
                if (f.dosed) continue;
                fresh++;
                f.dosed = f.examined = true;
                S_Vet(f);
            }
            if (fresh == 0)
            {
                S_Toast("They had their dose. It needs a moment to work.", ToastKind.Info, from);
                return;
            }
            S_Fx(11, at, new Vector3((int)brew, 0, 0));
            bool gone = c == FC.Tank && tanks.TryGetValue(cid, out var home) && CauseGone(home, brew);
            Patients(c, cid, out _, out _, out int waiting, out _);
            S_Toast(waiting > 0 ? "Good. " + waiting + " more to go." : gone ? "That's the right one. Give it half a minute."
                : "That's the right one! Now the cause: " + need.todo + ".", ToastKind.Good, from);
        }

        /// <summary>Everybody sees it: the coloured cloud when a remedy is given.</summary>
        static void RemedyFx(Vector3 p, Ailment a)
        {
            var d = Ailments.Get(a);
            if (!ColorUtility.TryParseHtmlString("#" + d.col, out var c)) c = Color.white;
            if (d.who == Patient.Fish)
            {
                for (int i = 0; i < 5; i++)
                {
                    var q = p + new Vector3(UnityEngine.Random.Range(-0.18f, 0.18f), -0.03f, UnityEngine.Random.Range(-0.05f, 0.05f));
                    Fx.Dust(q, Vector3.down, c, 6);
                    Fx.Drip(q + Vector3.up * 0.05f, c, 3);
                }
                Sfx.At(SfxId.Bubble, p);
            }
            else
            {
                Fx.Scale = 0.45f;
                Fx.Dust(p + Vector3.up * 0.03f, Vector3.up, c, 12);
                Fx.Sparkle(p + Vector3.up * 0.05f, 5);
                Fx.Scale = 1f;
                Sfx.At(a == Ailment.Fungus ? SfxId.Whoosh : SfxId.Pop, p);
            }
        }
    }
}
