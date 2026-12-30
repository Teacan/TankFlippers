using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>Terrarium families on the server: nests in the morning, the incubator, and the young ones that come out of it
    /// (<see cref="Nests"/> has the rules).</summary>
    public partial class World
    {
        /// <summary>One night for the land animals. Called by BreedNight.</summary>
        void NestNight()
        {
            var beeps = new StringBuilder();
            foreach (var p in new List<PropRt>(props.Values)) if (p.def.model == PM.Incubator) HatchNight(p, beeps);
            if (beeps.Length > 0) S_Toast("The incubator beeps: " + beeps + "! Take the little ones out and give them a home.", ToastKind.Good);
            var laid = new StringBuilder();
            bool waiting = false;
            foreach (var t in new List<TankRt>(tanks.Values))
            {
                if (!t.shop || !t.Land) continue;
                foreach (var c in Nests.Couples(this, t))
                {
                    waiting = true;
                    if (c.chance <= 0f || srng.NextDouble() >= c.chance) continue;
                    if (laid.Length > 0) laid.Append(", ");
                    laid.Append(LeaveNest(t, c));
                    break;
                }
                S_Fed(t, false);
            }
            if (waiting) Letter(65536, "Great-Uncle Barnaby",
                "Kiddo, I hear it's getting cosy in your terrariums. Two grown-ups of one family, a climate they both like, clean glass and something to hide behind: that's all it takes, and one morning there is a NEST. Fish eggs hatch by themselves. These don't! Look at the nest, take it out with your bare hands [E] and put it into an INCUBATOR (AquaMart: Setup, Terrarium). Then turn its dial and watch the eggs: if they shiver they're cold, if they sweat they're hot, and if they wobble they're happy. Sleep twice, and somebody looks back at you. Coats run in the family, by the way. And your aunt swears a leopard gecko once married a bearded dragon.");
            if (laid.Length > 0) S_Toast("A nest in the terrarium: " + laid + ". They need an incubator.", ToastKind.Good);
        }

        string LeaveNest(TankRt t, Breeding.Look c)
        {
            int n = Mathf.Clamp(Nests.Litter(srng, c.kid), 1, Nests.Most);
            var kids = new int[n];
            for (int i = 0; i < n; i++) kids[i] = Nests.Child(srng, c.kid, c.a.a.sp, c.b.a.sp).id;
            int packed = Nests.Pack(kids);
            S_SpawnProp(ItemDB.EggNest, t.v.LocalToWorld(NestPlace(t)), Quaternion.Euler(0, (float)srng.NextDouble() * 360f, 0), false, t.id, -1, 0, 0, packed, n);
            return Nests.Name(packed, n);
        }

        /// <summary>A dry place with some room round it, rather towards the front (somebody has to reach it).</summary>
        Vector3 NestPlace(TankRt t)
        {
            var inn = t.v.Inner;
            Vector3 best = Vector3.zero;
            float score = -99f;
            for (int i = 0; i < 24; i++)
            {
                var at = new Vector3(((float)srng.NextDouble() - 0.5f) * (inn.x - 0.2f), 0, ((float)srng.NextDouble() - 0.35f) * (inn.z - 0.2f) * 0.8f);
                float k = Mathf.Min(0f, at.z) * 0.6f;
                if (t.Viv && t.v.Depth(at.x, at.z) > -0.015f) k -= 5f;
                float room = 0.3f;
                foreach (var p in props.Values)
                {
                    if (p.tank != t.id || p.slot >= 0 || p.v == null) continue;
                    var b = p.v.rend.bounds;
                    var w = t.v.LocalToWorld(at);
                    float dx = Mathf.Max(0, Mathf.Abs(w.x - b.center.x) - b.extents.x), dz = Mathf.Max(0, Mathf.Abs(w.z - b.center.z) - b.extents.z);
                    room = Mathf.Min(room, Mathf.Sqrt(dx * dx + dz * dz));
                }
                k += room;
                if (k <= score) continue;
                score = k;
                best = at;
            }
            best.y = t.v.BedY(best.x, best.z) - 0.004f;
            return best;
        }

        // ------------------------------------------------------------------ the incubator
        void S_Hatch(PropRt p, Hatchery h)
        {
            E(Op.PropContent).I(p.id).I(h.n > 0 ? h.kids : -1).I(h.Count);
            Commit();
        }

        void HatchNight(PropRt p, StringBuilder beeps)
        {
            var h = Hatchery.Of(p);
            if (h.n == 0 || h.hatched) return;
            int mood = h.Mood;
            h.progress += 3 - mood;
            if (mood == 2)
            {
                h.n--;
                S_Toast("One of the eggs didn't make it: the incubator is far too " + (h.Off < 0 ? "cold" : "hot") + "! Turn its dial until the eggs wobble.", ToastKind.Bad);
            }
            if (h.n > 0 && h.progress >= Hatchery.Ready)
            {
                h.hatched = true;
                S_Stat(Stat.Hatched, h.n);
                if (beeps.Length > 0) beeps.Append(", ");
                beeps.Append(Babies(h));
            }
            if (h.n == 0) h.progress = 0;
            S_Hatch(p, h);
        }

        /// <summary>"a " or "an ".</summary>
        static string A(string name) => "AEIOU".IndexOf(name[0]) >= 0 ? "an " : "a ";

        /// <summary>"2x Leopard Gecko, a Blizzard Leopard Gecko".</summary>
        public static string Babies(Hatchery h)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < h.n; i++)
            {
                var s = Nests.Kid(h.kids, i);
                int n = 0;
                bool told = false;
                for (int k = 0; k < h.n; k++)
                {
                    if (Nests.Kid(h.kids, k) != s) continue;
                    n++;
                    told |= k < i;
                }
                if (told) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(n > 1 ? n + "x " : A(s.name)).Append(s.name);
            }
            return sb.ToString();
        }

        /// <summary>Cmd.Nest: 0 = the nest in hand goes under the dome, 1 = the dial, 2 = take young ones out (one kind per box).</summary>
        void OnNest(ulong from, R r, NetPlayer np)
        {
            byte sub = r.B();
            int id = r.I();
            byte v = r.B();
            if (np == null || !props.TryGetValue(id, out var p) || p.def.model != PM.Incubator || p.holder != NoOne || TinyOf(from) != null) return;
            if (Vector3.Distance(np.transform.position, p.T.position) > 3.8f) return;
            var h = Hatchery.Of(p);
            var held = HeldBy(from);
            if (sub == 0) EggsIn(from, p, h, held);
            else if (sub == 1)
            {
                h.dial = Mathf.Clamp(Hatchery.Min + v * 0.5f, Hatchery.Min, Hatchery.Max);
                S_Hatch(p, h);
            }
            else if (sub == 2) YoungOut(from, p, h, held, np);
        }

        void EggsIn(ulong from, PropRt p, Hatchery h, PropRt nest)
        {
            if (nest == null || nest.def.model != PM.EggNest) return;
            if (h.n > 0)
            {
                S_Toast(h.hatched ? "Occupied! Take the young ones out first." : "There are eggs in it already. One family at a time.", ToastKind.Info, from);
                return;
            }
            h.n = Mathf.Clamp(nest.count, 1, Nests.Most);
            h.kids = nest.content;
            h.progress = 0;
            h.hatched = false;
            S_RemoveProp(nest);
            S_Hatch(p, h);
            S_Sound(SfxId.Place, p.T.position);
            if (h.Mood > 0) S_Toast(h.Off < 0 ? "The eggs shiver. Turn the dial up." : "The eggs sweat. Turn the dial down.", ToastKind.Info, from);
        }

        void YoungOut(ulong from, PropRt p, Hatchery h, PropRt held, NetPlayer np)
        {
            if (!h.hatched || h.n == 0) return;
            if (held != null) { S_Toast("You need both hands for that.", ToastKind.Info, from); return; }
            var kind = Nests.Kid(h.kids, 0);
            var rest = new List<int>();
            int n = 0;
            for (int i = 0; i < h.n; i++)
            {
                var s = Nests.Kid(h.kids, i);
                if (s == kind) n++; else rest.Add(s.id);
            }
            h.n = rest.Count;
            h.kids = Nests.Pack(rest);
            if (h.n == 0) { h.hatched = false; h.progress = 0; }
            S_Hatch(p, h);
            // (how many days they have to grow travels with the box: it has no dirt, so that number is free)
            S_SpawnProp(ItemDB.CritterBox, np.transform.position + Vector3.up, Quaternion.identity, false, -1, -1, Breeding.GrowDays(kind), 0, kind.id, n, from);
            S_Sound(SfxId.Clack, p.T.position);
            S_Fx(1, p.T.position + Vector3.up * 0.2f, Vector3.up);
        }

        /// <summary>Days until the animals in this box are grown up (0 = they are).</summary>
        public static byte YoungIn(PropRt box) => box.def.model == PM.CritterBox ? (byte)Mathf.Clamp(box.dirtSeed, 0, 3) : (byte)0;

        /// <summary>A nest that was thrown somewhere.</summary>
        void Scramble(PropRt p, Vector3 at)
        {
            S_RemoveProp(p);
            S_Sound(SfxId.Squish, at);
            S_Fx(8, at + Vector3.up * 0.05f, Vector3.up);
            S_Toast("Scrambled eggs. Please, nobody tell the parents.", ToastKind.Bad);
        }
    }
}
