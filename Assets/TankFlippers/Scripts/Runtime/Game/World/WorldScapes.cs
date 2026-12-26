using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // Aquascapes in the world (docs/AQUASCAPES.md): finished ones in the clients' tanks, and what happens when a player completes one.
    public partial class World
    {
        readonly HashSet<int> scapeSeen = new HashSet<int>();

        /// <summary>Server: puts every piece of a finished scape into a tank, as part of the job.</summary>
        internal void S_Scape(TankRt t, ScapeDef s, byte dirt, System.Random rng, bool job = true)
        {
            for (int i = 0; i < s.parts.Length; i++)
            {
                var p = S_ScapePart(t, s, i, dirt, rng);
                if (job && p != null) jobDecorOrig[p.id] = p.def.id;
            }
        }

        PropRt S_ScapePart(TankRt t, ScapeDef s, int i, byte dirt, System.Random rng)
        {
            var d = ItemDB.ByModel(s.parts[i].m);
            if (d == null) return null;
            var p = S_SpawnProp(d.id, t.v.LocalToWorld(Scapes.Spot(s, i, t.v)), t.v.transform.rotation * s.Rot(i), false, t.id, -1,
                rng.Next(), dirt);
            if (Rides.Floats(d.model)) { E(Op.PropContent).I(p.id).I(p.content).I(1); Commit(); }
            return p;
        }

        /// <summary>Server: a piece was set down in a tank. Does it float, does it finish a picture?</summary>
        void ScapePlaced(PropRt p)
        {
            if (p.def == null || !PropArt.IsNatural(p.def.model) || p.tank < 0 || !tanks.TryGetValue(p.tank, out var t) || t.v == null)
                return;
            if (Rides.Floats(p.def.model) && p.count != 1) { E(Op.PropContent).I(p.id).I(p.content).I(1); Commit(); }
            int k = Scapes.Complete(this, t, p);
            if (k < 0) return;
            var s = Scapes.All[k];
            var top = t.v.LocalToWorld(new Vector3(0, t.v.glassBottom + t.v.spec.size.y * 0.55f, t.v.spec.size.z * 0.2f));
            if (!t.shop || !scapeSeen.Add(t.id * 64 + k)) return; // (a client's own picture, or one that was only shifted a little)
            S_Fx(7, top, Vector3.up);
            S_Stat(Stat.Scapes);
            Meta.I.xp += 40;
            S_Meta();
            S_Toast((s.viv > 0 ? "Vivarium complete: \"" : "Aquascape complete: \"") + s.name + "\"! +40 XP, and buyers stop and stare.",
                ToastKind.Good);
        }

        /// <summary>What a complete picture adds to a tank's looks (buyers).</summary>
        int ScapeBeauty(TankRt t) => (Scapes.Complete(this, t) >= 0 ? 14 : 0) + WorldBeauty(t);
    }
}
