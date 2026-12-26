using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // Wildwood Zoo has three houses (LocInfo.homes): a job is about one of them, the tanks of the other two are clean and full of life.
    public partial class World
    {
        /// <summary>Server: the client waits in the house the job is about.</summary>
        void ZooToday(JobOffer j)
        {
            if (info.homes == null) return;
            var h = info.homes[LocInfo.HomeOf(j)];
            info.customerPos = h.client;
            info.customerYaw = h.clientYaw;
        }

        /// <summary>Which house it is today, for the message on arrival.</summary>
        string ZooHint(JobOffer j) => info.homes == null ? "" : "\n\n<b>Today: the " + info.homes[LocInfo.HomeOf(j)].name
            + ".</b> Load a golf cart by the gate and follow the paved lane to the golden light.";

        /// <summary>Server: the show tanks that still have to be set up. They are far from where the crew arrives, so they come one piece
        /// after the other while the game already runs (all at once the trip took two seconds longer).</summary>
        IEnumerator<int> showing;
        public bool ShowReady => showing == null;

        void ShowTanks(JobOffer j) => showing = info.homes == null ? null : ShowSteps(j);

        void ShowTick()
        {
            if (showing == null) return;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.005f)
                if (!showing.MoveNext()) { showing = null; return; }
        }

        /// <summary>Every tank at the zoo that is not part of this job: spotless, stocked and only there to be looked at.</summary>
        IEnumerator<int> ShowSteps(JobOffer j)
        {
            var rng = new System.Random(j.seed * 5 + 3);
            var mine = info.SlotsFor(j);
            var vivs = ShowVivs(j, rng);
            int nv = 0;
            foreach (var slot in info.tankSlots)
            {
                if (mine.Contains(slot)) continue;
                if (slot.home == 2 && nv >= vivs.Count) continue;
                var steps = slot.home == 0 ? ShowWet(slot, rng) : slot.home == 1 ? ShowLand(slot, rng) : ShowViv(slot, vivs[nv++], rng);
                while (steps.MoveNext()) yield return 0;
            }
        }

        /// <summary>The finished vivariums in a random order, without the one the job is about.</summary>
        static List<ScapeDef> ShowVivs(JobOffer j, System.Random rng)
        {
            var l = new List<ScapeDef>();
            int mine = Scapes.For(j);
            for (int i = 0; i < Scapes.All.Length; i++)
                if (Scapes.All[i].viv > 0 && i != mine && Scapes.All[i].size.x >= 0.85f) l.Insert(rng.Next(l.Count + 1), Scapes.All[i]);
            return l;
        }

        /// <summary>Gear that runs, spotless.</summary>
        IEnumerator<int> ShowGear(TankRt t, IEnumerable<EquipType> kinds, bool land, System.Random rng)
        {
            foreach (var et in kinds)
            {
                var d = land ? ItemDB.LandEquip(et, 3) ?? ItemDB.LandEquip(et, 2) : ItemDB.Equip(et, 3) ?? ItemDB.Equip(et, 2);
                if (d == null) continue;
                S_SpawnProp(d.id, Vector3.zero, Quaternion.identity, false, t.id, (int)et, rng.Next(), 0);
                yield return 0;
            }
        }

        // schools for the big aquariums: a few kinds each, many of every kind
        static readonly string[][] ShowSchools =
        {
            new[] { "Neon Tetra", "Angelfish", "Neon Tetra", "Discus", "Neon Tetra", "Corydoras" },
            new[] { "Boesemani Rainbowfish", "German Blue Ram", "Clown Loach", "Tiger Barb" },
            new[] { "Guppy", "Platy", "Swordtail", "Black Molly" },
            new[] { "White Cloud Minnow", "Dwarf Gourami", "Cherry Barb", "Kuhli Loach" }
        };

        IEnumerator<int> ShowWet(TankSlot slot, System.Random rng)
        {
            var spec = slot.spec;
            spec.water = Water.Fresh;
            var t = S_SpawnTank(spec, slot.pos, slot.yaw, 1f, 0f, Water.Fresh, rng.Next(1, 99999), 0, false, true);
            yield return 0;
            for (var g = ShowGear(t, new[] { EquipType.Filter, EquipType.Heater, EquipType.Light }, false, rng); g.MoveNext();)
                yield return 0;
            var pool = new List<ItemDef>();
            foreach (var d in ItemDB.All)
                if ((d.cat == ItemCat.Plant || d.cat == ItemCat.Decor && PropArt.IsNatural(d.model)) && !d.hidden && !d.land
                    && Scapes.Loose(d)
                    && (d.water == Water.None || d.water == Water.Fresh)) pool.Add(d);
            int n = Mathf.Min(16, Mathf.RoundToInt(spec.size.x * 3f + 2));
            for (int k = 0; k < n; k++)
            {
                var d = pool[rng.Next(pool.Count)];
                var lp = new Vector3((-0.44f + 0.88f * (k + (float)rng.NextDouble() * 0.7f) / n) * spec.size.x, t.v.baseY - 0.01f,
                    (-0.32f + 0.5f * (float)rng.NextDouble()) * spec.size.z);
                lp = InFront(t.v, d, lp);
                float yaw = rng.Next(360);
                if (PropArt.IsNatural(d.model))
                {
                    Scapes.Keep(d, t.v, ref lp, yaw);
                    lp.y = t.v.BedY(lp.x, lp.z) - 0.005f;
                }
                S_SpawnProp(d.id, t.v.LocalToWorld(lp), t.v.transform.rotation * Quaternion.Euler(0, yaw, 0), false, t.id, -1, rng.Next(),
                    0);
                yield return 0;
            }
            var names = ShowSchools[(int)((uint)info.tankSlots.IndexOf(slot) % 4u)];
            int many = Mathf.Clamp(Mathf.RoundToInt(spec.size.x * 3.5f), 6, 26);
            for (int k = 0; k < many; k++)
            {
                var sp = FishDB.ByName(names[k % names.Length]) ?? FishDB.Roll(rng, Water.Fresh, 2, false, false);
                S_SpawnFish(sp.id, FC.Tank, t.id, FishSim.RandomIn(t.v.SwimBoundsLocal, rng), 0, false, true);
                yield return 0;
            }
        }

        IEnumerator<int> ShowLand(TankSlot slot, System.Random rng)
        {
            var biome = slot.biome >= 0 ? (Biome)slot.biome : (Biome)rng.Next(3);
            var spec = slot.spec;
            spec.water = Water.Land;
            spec.background = TerraWallPick(rng, biome, 9);
            spec.substrate = (spec.substrate & ~127) | TerraFloorPick(rng, biome, 9, -1);
            var t = S_SpawnTank(spec, slot.pos, slot.yaw, 0f, 0f, Water.Land, rng.Next(1, 99999), 0, false, true);
            yield return 0;
            for (var g = ShowGear(t, TerraGear(rng, biome, true), true, rng); g.MoveNext();) yield return 0;
            int n = Mathf.Clamp(Mathf.RoundToInt(spec.size.x * 3.2f + 3), 4, 13);
            for (int k = 0; k < n; k++) { TerraPiece(t, biome, k, n, 0, rng); yield return 0; }
            var folk = TerraFolk(rng, biome, spec.size, 4, 3);
            for (var f = ShowFolk(t, folk, Mathf.Clamp(Mathf.RoundToInt(spec.size.x * 1.6f), 2, 5), rng); f.MoveNext();) yield return 0;
            GoodAir(t);
        }

        IEnumerator<int> ShowViv(TankSlot slot, ScapeDef sc, System.Random rng)
        {
            var spec = sc.Spec(slot.spec);
            var t = S_SpawnTank(spec, Scapes.Back(sc, slot.pos, slot.yaw, slot.spec.size), slot.yaw, 0.95f, 0f, Water.Land,
                rng.Next(1, 99999), 0,
                false, true);
            if (sc.brack) jobPool[t.id] = Water.Brackish;
            yield return 0;
            var all = new[] { EquipType.AirPump, EquipType.Heater, EquipType.Light, EquipType.Filter };
            for (var g = ShowGear(t, all, true, rng); g.MoveNext();) yield return 0;
            for (int i = 0; i < sc.parts.Length; i++) { S_ScapePart(t, sc, i, 0, rng); yield return 0; }
            var folk = new List<FishSpecies>();
            foreach (var who in sc.fish) if (FishDB.ByName(who) is FishSpecies s) folk.Add(s);
            for (var f = ShowFolk(t, folk, folk.Count, rng); f.MoveNext();) yield return 0;
            GoodAir(t);
        }

        IEnumerator<int> ShowFolk(TankRt t, List<FishSpecies> folk, int n, System.Random rng)
        {
            var s = t.v.spec.size;
            for (int k = 0; k < n && folk.Count > 0; k++)
            {
                var near = new Vector3(((float)rng.NextDouble() - 0.5f) * s.x * 0.8f, 0, ((float)rng.NextDouble() - 0.4f) * s.z * 0.6f);
                S_SpawnFish(folk[k % folk.Count].id, FC.Tank, t.id, DropSpot(t, folk[k % folk.Count], near), 0, false, true);
                yield return 0;
            }
        }

        /// <summary>The climate its animals want, and the thermostat set to it.</summary>
        void GoodAir(TankRt t)
        {
            ClimateWant(t, out float temp, out float hum, out _, out _, out _, out _);
            t.temp = temp;
            t.dial = Mathf.Clamp(temp, DialMin, DialMax);
            t.hum = hum;
            S_Climate(t);
        }
    }
}
