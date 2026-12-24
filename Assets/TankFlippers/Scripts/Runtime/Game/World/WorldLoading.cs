using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The loading zone: what you bring to a job and what comes home again.</summary>
    public partial class World
    {
        // ------------------------------------------------------------------ the loading zone and what rides along
        /// <summary>Things that came along to the job in the van: prop id → what it was. The shop save holds a copy
        /// of each (see <see cref="WriteCargoSave"/>), so on the way home only what got used up is taken out of it.</summary>
        readonly Dictionary<int, Cargo> jobBrought = new Dictionary<int, Cargo>();
        int loadNext;

        /// <summary>The i-th spot in the job's loading zone: rows of five, filled from the house side outwards
        /// (beside the van where a job has no zone).</summary>
        public Vector3 LoadSpot(int i)
        {
            if (info.hasLoadZone)
            {
                int col = i % 5, row = i / 5;
                return root.TransformPoint(
                    info.loadZone + Quaternion.Euler(0, info.loadZoneYaw, 0) * new Vector3((col - 2) * 0.5f, 0.03f, -0.5f + row * 0.5f));
            }
            var vr = Quaternion.Euler(0, info.vanYaw, 0);
            return root.TransformPoint(info.van + vr * new Vector3(-1.6f - (i / 6) * 0.6f, 0.02f, 1.3f - (i % 6) * 0.55f));
        }

        Quaternion LoadRot => Quaternion.Euler(0, (info.hasLoadZone ? info.loadZoneYaw : info.vanYaw) + root.eulerAngles.y, 0);

        void UnloadAlong(List<Cargo> along)
        {
            if (along.Count == 0) return;
            var names = new List<string>();
            foreach (var c in along)
            {
                var p = S_SpawnProp(c.item, LoadSpot(loadNext++), LoadRot, c.broken, -1, -1, c.ds, c.da, c.content, c.count);
                if (p == null) continue;
                jobBrought[p.id] = c;
                names.Add(c.item == ItemDB.CustomTank ? "custom tank" : Workshop.Name(p));
            }
            if (names.Count == 0) return;
            string list = names.Count > 3 ? string.Join(", ", names.GetRange(0, 3)) + " +" + (names.Count - 3) + " more"
                : string.Join(", ", names);
            S_Toast("Unloaded the van " + (info.hasLoadZone ? "into the loading zone" : "beside it") + ": " + list
                + ". It all rides home with you.", ToastKind.Info);
            S_Sound(SfxId.Clack, LoadSpot(0) + Vector3.up * 0.4f);
        }

        /// <summary>Same kind of thing as a cargo record (the cleaning table may have been unfolded and folded since).</summary>
        static bool SameAs(PropRt p, Cargo c)
        {
            var d = ItemDB.Get(c.item);
            if (d != null && d.model == PM.TableCase) return p.def.model == PM.TableCase || p.def.model == PM.CleanTable;
            return p.def.id == c.item && p.content == c.content;
        }

        /// <summary>The <see cref="jobBrought"/> key this prop stands for (int.MinValue: it didn't come along).</summary>
        int BroughtKey(PropRt held)
        {
            if (jobBrought.ContainsKey(held.id)) return held.id;
            if (jobDecorOrig.ContainsKey(held.id) || jobEquipIds.Contains(held.id)) return int.MinValue;
            foreach (var kv in jobBrought)
                if (SameAs(held, kv.Value) && (!props.TryGetValue(kv.Key, out var orig) || orig.tank >= 0)) return kv.Key;
            return int.MinValue;
        }

        /// <summary>What came along and won't come back: put in the client's tank, glued, sold or binned. Everything
        /// still lying about (or in someone's hands) rides home.</summary>
        List<Cargo> BroughtUsedUp()
        {
            var used = new List<Cargo>();
            if (jobBrought.Count == 0) return used;
            var pool = new List<PropRt>();
            foreach (var p in props.Values) if (p.tank < 0 && !jobDecorOrig.ContainsKey(p.id) && !jobEquipIds.Contains(p.id)) pool.Add(p);
            foreach (var kv in jobBrought)
            {
                int idx = props.TryGetValue(kv.Key, out var same) ? pool.IndexOf(same) : -1;
                if (idx < 0) for (int i = 0; i < pool.Count; i++)
                    if (!jobBrought.ContainsKey(pool[i].id) && SameAs(pool[i], kv.Value)) { idx = i; break; }
                if (idx >= 0) pool.RemoveAt(idx); else used.Add(kv.Value);
            }
            jobBrought.Clear();
            return used;
        }

        /// <summary>Takes the shop save's copy of a used-up cargo item off the delivery pad.</summary>
        void RemoveShopCopy(Cargo c)
        {
            var pad = root.TransformPoint(info.deliveryPos);
            PropRt best = null;
            float bd = float.MaxValue;
            foreach (var p in props.Values)
            {
                if (p.tank >= 0 || p.holder != NoOne || p.def.id != c.item || p.content != c.content) continue;
                float d = (p.T.position - pad).sqrMagnitude;
                if (d < bd) { bd = d; best = p; }
            }
            if (best != null) S_RemoveProp(best);
        }
    }
}
