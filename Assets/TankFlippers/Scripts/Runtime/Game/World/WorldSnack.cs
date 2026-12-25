using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A shrunk player on foot in a terrarium: bagging droppings among animals that may take them for lunch. One bite and they
    /// are outside again at full size, one arm short for a while. Server rules + replication.</summary>
    public partial class World
    {
        /// <summary>Tiny state: walking about in a terrarium.</summary>
        public const byte TinyLand = 4;
        public const float HurtTime = 45f;
        /// <summary>Tests: everybody is always (1) or never (0) hungry; -1 = as they like.</summary>
        public static float TestAppetite = -1f;
        /// <summary>Who is an arm short, and until when (this peer's clock).</summary>
        readonly Dictionary<ulong, float> hurtTill = new Dictionary<ulong, float>();
        /// <summary>Server: when somebody got in (nobody pounces in the first seconds).</summary>
        readonly Dictionary<ulong, float> strollFrom = new Dictionary<ulong, float>();

        public float HurtLeft(ulong id) => hurtTill.TryGetValue(id, out var t) ? Mathf.Max(0f, t - Time.time) : 0f;

        void ApplyHurt(R r)
        {
            ulong id = r.U();
            float left = r.F();
            if (left > 0f) hurtTill[id] = Time.time + left;
            else hurtTill.Remove(id);
        }

        void WriteHurt(W w)
        {
            foreach (ulong id in hurtTill.Keys) if (HurtLeft(id) > 0f) w.B(Op.Hurt).U(id).F(HurtLeft(id));
        }

        /// <summary>How likely an animal is to see lunch in somebody seven centimetres tall, each time it thinks about it.</summary>
        public static float Appetite(FishSpecies s)
        {
            if (s.critter == null) return 0f;
            float v;
            switch (s.critter.kind)
            {
                case CritKind.Rex: v = 0.6f; break;
                case CritKind.Snake: case CritKind.Frog: v = 0.3f; break;
                case CritKind.Scorpion: case CritKind.Spider: case CritKind.Mantis: v = 0.28f; break;
                case CritKind.Lizard: case CritKind.Chameleon: v = 0.22f; break;
                case CritKind.Crab: case CritKind.Nessie: v = 0.15f; break;
                case CritKind.Turtle: case CritKind.Skipper: v = 0.09f; break;
                default: v = 0.02f; break; // (even the snail thinks about it)
            }
            return s.behave == Behave.Aggressive || s.behave == Behave.Biter ? Mathf.Min(0.8f, v * 1.8f)
                : s.behave == Behave.Skittish ? v * 0.4f
                : v;
        }

        /// <summary>Where the teeth are (tank space).</summary>
        static Vector3 MouthOf(FishAgent a) =>
            a.pos + CritterSim.Rot(a) * Vector3.forward * (a.sp.length * (a.sp.critter.kind == CritKind.Snake ? 0.1f : 0.42f));

        /// <summary>Server, every frame: who in there is hungry, who is close enough to bite.</summary>
        void SnackTick(float dt)
        {
            if (strollFrom.Count > 0)
            {
                foreach (ulong id in new List<ulong>(strollFrom.Keys)) if (TinyState(id) != TinyLand) strollFrom.Remove(id);
            }
            foreach (ulong id in new List<ulong>(tiny.Keys))
            {
                var me = tiny[id];
                if (me.state != TinyLand) continue;
                var np = NetPlayer.Get(id);
                if (np == null) continue;
                if (!strollFrom.ContainsKey(id)) strollFrom[id] = Time.time;
                if (!tanks.TryGetValue(me.tank, out var t) || t.v == null) { S_Tiny(id, 0); continue; }
                var at = t.v.WorldToLocal(np.transform.position);
                bool safe = Time.time - strollFrom[id] < 5f;
                int after = 0;
                foreach (var f in fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.a.mind != null && f.a.mind.hunt > 0f) after++;
                FishRt bites = null;
                foreach (var f in fish.Values)
                {
                    var a = f.a;
                    if (f.c != FC.Tank || f.cid != t.id || a.sp.critter == null || a.state != FishState.Swim || a.mind == null) continue;
                    var m = a.mind;
                    if (m.hunt > 0f)
                    {
                        m.prey = at;
                        var d = MouthOf(a) - at;
                        float up = d.y - 0.05f;
                        d.y = 0;
                        if (Mathf.Abs(up) < 0.1f && d.magnitude < Mathf.Clamp(0.028f + a.sp.length * 0.07f, 0.03f,
                            0.065f)) { bites = f; break; }
                        continue;
                    }
                    m.glare -= dt;
                    if (m.glare > 0f || safe) continue;
                    m.glare = 3.5f + (float)srng.NextDouble() * 3f;
                    if (after >= 2 || a.eager || srng.NextDouble() >= (TestAppetite >= 0f ? TestAppetite : Appetite(a.sp))) continue;
                    after++;
                    m.prey = at;
                    m.hunt = 8f + (float)srng.NextDouble() * 6f;
                    S_Sound(a.sp.critter.kind == CritKind.Rex ? SfxId.Roar : SfxId.Chatter, t.v.LocalToWorld(a.pos));
                    S_Toast(Pick("The " + a.sp.name + " is looking at you like you're lunch. RUN!",
                        "The " + a.sp.name + " licks its lips. That's about you!",
                        "You look crunchy, thinks the " + a.sp.name + "."), ToastKind.Bad, id);
                }
                if (bites != null) Bite(id, np, bites);
            }
        }

        /// <summary>CHOMP. Back to full size next to the tank; the arm stays in there.</summary>
        void Bite(ulong id, NetPlayer np, FishRt f)
        {
            var at = np.transform.position;
            f.a.mind.hunt = 0f;
            f.a.mind.glare = 40f;
            f.a.mind.wait = 2.5f;
            f.a.mind.doing = CritterMind.Do.Rest;
            diveCool[id] = Time.time + 1.2f;
            E(Op.Hurt).U(id).F(HurtTime);
            S_Tiny(id, 0);
            S_Sound(SfxId.Clack, at);
            S_Sound(SfxId.Squish, at);
            foreach (var p in NetPlayer.All)
            {
                bool me = p.OwnerClientId == id;
                S_Toast(me ? "CHOMP! The " + f.a.sp.name + " bit your arm off! It grows back in a minute."
                    : "The " + f.a.sp.name + " took " + np.PlayerName + " for a snack and kept an arm!",
                        me ? ToastKind.Bad : ToastKind.Info,
                    p.OwnerClientId);
            }
        }

        /// <summary>Cmd.Tiny 13: a dropping (or an old skin) next to somebody tiny goes into their bag.</summary>
        void BagMess(ulong from, NetPlayer np, TinyRt me, int id)
        {
            if (me == null || me.state != TinyLand || !props.TryGetValue(id,
                out var p) || p.tank != me.tank || !ItemDB.IsJunk(p.def.id)) return;
            if (Vector3.Distance(p.T.position, np.transform.position) > 0.35f) return;
            int tank = p.tank;
            S_Sound(SfxId.Squish, p.T.position);
            S_RemoveProp(p);
            Meta.I.xp += 3;
            S_Meta();
            if (Mess(tank) == 0) S_Toast("All clean in here! Now get out before somebody gets hungry.", ToastKind.Good, from);
        }
    }
}
