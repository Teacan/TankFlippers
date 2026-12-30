using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Local, non-networked tank display (title screen backdrop + visual tests).</summary>
    public class LocalTank : MonoBehaviour
    {
        public TankView tank;
        public readonly List<FishAgent> fish = new List<FishAgent>();
        public readonly List<FishView> views = new List<FishView>();
        System.Random rng = new System.Random(5);
        List<FishAgent> swim, walk = new List<FishAgent>();

        public void AddFish(FishSpecies s, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var a = new FishAgent { uid = fish.Count, sp = s, pos = FishSim.RandomIn(tank.SwimBoundsLocal, rng), yaw = rng.Next(360) };
                if (tank.Land)
                {
                    a.pos.x *= 0.7f;
                    a.pos.z *= 0.6f;
                    a.pos.y = tank.BedY(a.pos.x, a.pos.z);
                    if (tank.Viv && s.critter == null) { a.pos = tank.PoolDeep; a.pos.y = tank.PoolBounds.center.y; }
                    else if (tank.Viv) for (int k = 0; k < 30 && tank.Depth(a.pos.x, a.pos.z) > 0; k++)
                    {
                        a.pos.x = ((float)rng.NextDouble() - 0.5f) * tank.spec.size.x * 0.85f;
                        a.pos.z = ((float)rng.NextDouble() - 0.5f) * tank.spec.size.z * 0.8f;
                        a.pos.y = tank.BedY(a.pos.x, a.pos.z);
                    }
                }
                fish.Add(a);
                var v = FishView.Create(s, tank.fishRoot);
                views.Add(v);
            }
        }

        /// <summary>A display terrarium: its own little world for the animals (what stands in it, where the lamp is).</summary>
        TankRt rt;
        static int ids;

        public TankRt Rt
        {
            get
            {
                if (rt == null)
                    rt = new TankRt { id = -9000 - ids++, v = tank, type = Water.Land, temp = 27f, hum = 60f, local = new List<PropRt>() };
                return rt;
            }
        }

        public PropView AddDecor(PM m, Vector3 at, float yaw)
        {
            var pv = PropView.Create(m, tank.decorRoot, false, false);
            at.y = tank.StandY(m, 1f, at.x, at.z, yaw, tank.BedY(at.x, at.z) - 0.004f);
            pv.transform.localPosition = at;
            pv.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Rt.local.Add(new PropRt { id = Rt.local.Count + 1, def = ItemDB.ByModel(m), v = pv, tank = rt.id });
            FallView.Home(pv, tank);
            return pv;
        }

        /// <summary>A finished aquascape, every piece in its place.</summary>
        public void AddScape(ScapeDef s)
        {
            Rt.type = s.land ? Water.Land : Water.Fresh;
            for (int i = 0; i < s.parts.Length; i++)
            {
                var p = Scapes.Spot(s, i, tank);
                var pv = AddDecor(s.parts[i].m, p, 0);
                pv.transform.localPosition = p;
                pv.transform.localRotation = s.Rot(i);
                if (s.land) pv.rend.sharedMaterial = NatArt.Still; else pv.rend.sharedMaterial = NatArt.Mat;
                if (PropArt.Get(s.parts[i].m).bounds.max.y < tank.spec.size.y) DirtSurface.Glass(pv, tank);
            }
        }

        public void AddGear(EquipType e, PM m)
        {
            var pv = PropView.Create(m, tank.slots[(int)e], false, false);
            Rt.local.Add(new PropRt { id = Rt.local.Count + 1, def = ItemDB.ByModel(m), v = pv, tank = rt.id, slot = (int)e });
            if (e == EquipType.AirPump) tank.SetPump(m == PM.TRiverPump ? 2 : 1);
        }

        void Update()
        {
            if (tank.Land)
            {
                float dt = Mathf.Min(0.05f, Time.deltaTime);
                if (tank.Viv)
                {
                    Rt.level = tank.level;
                    if (swim == null || swim.Count + walk.Count != fish.Count)
                    {
                        swim = fish.FindAll(a => a.sp.critter == null);
                        walk = fish.FindAll(a => a.sp.critter != null);
                    }
                    CritterSim.StepPool(World.I, Rt, swim, dt, null, tank.level < 0.3f, rng);
                }
                CritterSim.Step(World.I, Rt, tank.Viv ? walk : fish, dt, null, rng);
                for (int i = 0; i < fish.Count; i++)
                {
                    var v = views[i];
                    v.transform.localPosition = fish[i].pos;
                    v.transform.localRotation = Quaternion.Slerp(v.transform.localRotation, FishSim.Rot(fish[i]), 1f - Mathf.Exp(-9f * dt));
                    v.swimSpeed01 = fish[i].speed01;
                    v.puff = fish[i].puff;
                    v.wet = fish[i].wet;
                }
                return;
            }
            FishSim.Step(fish, tank.SwimBoundsLocal, Time.deltaTime, null, false, rng, FishMap.Of(null, Rt));
            for (int i = 0; i < fish.Count; i++)
            {
                var v = views[i];
                v.transform.localPosition = fish[i].pos;
                v.transform.localRotation = FishSim.Rot(fish[i]);
                v.swimSpeed01 = fish[i].speed01;
                v.puff = fish[i].puff;
            }
        }
    }

    public static class Showcase
    {
        public static LocalTank BuildLivingRoom(Transform root, int seed, bool dirty)
        {
            var rng = new System.Random(seed);
            var st = new RoomStyle { wallA = Mats.Hex("cfe3d8"), wallB = Mats.Hex("b8d4c6"), wallPattern = 1, floorA = Mats.Hex("b07c52"),
                floorB = Mats.Hex("6e4a2e") };
            EnvArt.Room(root, new Vector3(-3.5f, 0, -3.5f), new Vector3(3.5f, 0, 3.5f), st, null,
                new List<Vector4> { new Vector4(2, 0.5f, 1.6f, 1.2f), new Vector4(3, -1f, 1.4f, 1.2f) });
            EnvArt.Obj("Sofa", EnvArt.Sofa(Mats.C32("e06a50"), 2.2f), root, new Vector3(0, 0, 1.8f), 180);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(2.6f, 1.8f), Mats.C32("3a6aa0"), Mats.C32("f0d070")), root, new Vector3(0, 0, 0.5f), 0,
                false);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(1.0f, 0.42f, 0.6f), Mats.C32("8a5a34")), root, new Vector3(0, 0, 0.7f), 0);
            EnvArt.Obj("Lamp", EnvArt.Lamp(Mats.C32("f4d090")), root, new Vector3(-2.8f, 0, 2.6f), 0);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng), root, new Vector3(2.8f, 0, 2.7f), 0);
            EnvArt.Obj("Shelf", EnvArt.Shelf(new Vector3(1.2f, 1.9f, 0.35f), Mats.C32("8a5a34"), 4, rng), root,
                new Vector3(2.4f, 0, -3.25f), 0);
            var pic = Mats.MakeObj("Painting", PictureArt.Picture("lilies", 0.6f, Frame.Wood), PictureArt.Mat, root);
            pic.transform.localPosition = new Vector3(-1.5f, 1.7f, -3.49f);
            EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(Mats.C32("f0f0e0")), root, new Vector3(0, 2.8f, 0), 0, false);

            var spec = new TankSpec { size = new Vector3(1.4f, 0.6f, 0.5f), frame = 1, stand = 1, standHeight = 0.72f, substrate = 0,
                background = 1, seed = seed };
            var tv = TankView.Build(root, spec, new Vector3(-0.6f, 0, -3.0f), 0, 0);
            var lt = tv.gameObject.AddComponent<LocalTank>();
            lt.tank = tv;
            // decor
            PM[] decor = { PM.Castle, PM.AmazonSword, PM.JavaFern, PM.Vallisneria, PM.LavaRock, PM.TreasureChest, PM.Driftwood,
                PM.RedLudwigia, PM.MossBall, PM.Vallisneria };
            for (int i = 0; i < decor.Length; i++)
            {
                var pv = PropView.Create(decor[i], tv.decorRoot);
                lt.Rt.local.Add(new PropRt { id = i + 1, def = ItemDB.ByModel(decor[i]), v = pv, tank = lt.Rt.id });
                float x = Mathf.Lerp(-spec.size.x * 0.4f, spec.size.x * 0.4f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-spec.size.z * 0.35f, spec.size.z * 0.1f, (float)rng.NextDouble());
                pv.transform.localPosition = new Vector3(x, tv.baseY - 0.01f, z);
                pv.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                if (dirty) pv.dirt.Generate(seed + i, 0.8f, DirtKind.Algae);
            }
            // equipment
            PropView.Create(PM.FilterHOB, tv.slots[(int)EquipType.Filter], false, false);
            PropView.Create(PM.HeaterBasic, tv.slots[(int)EquipType.Heater], dirty, false);
            PropView.Create(PM.LightBar, tv.slots[(int)EquipType.Light], false, false);
            PropView.Create(PM.AirPump, tv.slots[(int)EquipType.AirPump], false, false);
            if (dirty)
            {
                for (int i = 0; i < 4; i++)
                {
                    tv.panes[i].Generate(seed * 3 + i, 0.9f, DirtKind.Algae, 0);
                    tv.panes[i].Generate(seed * 5 + i, 0.8f, DirtKind.Smudge, 1);
                }
                tv.gravel.Generate(seed, 0.9f, DirtKind.Debris);
                tv.murk = 0.6f;
            }
            string[] names = { "Neon Tetra", "Guppy", "Clownfish", "Goldfish", "Breadfish", "Sir Reginald Gillsworth III", "Angelfish",
                "Googly Gus", "Disco Guppy", "Human-Teeth Pacu" };
            foreach (var n in names)
            {
                var s = FishDB.ByName(n);
                if (s != null) lt.AddFish(s, n == "Neon Tetra" ? 6 : n == "Guppy" ? 3 : 1);
            }
            if (lt.fish.Count == 0) for (int i = 0; i < 8; i++) lt.AddFish(FishDB.Get(i), 1);
            return lt;
        }

        /// <summary>Fish gallery used for testing the procedural fish generator.</summary>
        public static void BuildFishGallery(Transform root, int start, int count, int morph = 0)
        {
            int cols = 6;
            for (int i = 0; i < count && start + i < FishDB.Count; i++)
            {
                var s = FishDB.Get(start + i);
                if (morph > 0 && s.critter == null) s = FishDB.Get(Morphs.Id(s, (Morph)morph));
                var fv = FishView.Create(s, root, 0.18f / Mathf.Max(0.05f, s.length) * (s.length > 1 ? 1.2f : 1f));
                fv.transform.localPosition = new Vector3((i % cols - (cols - 1) * 0.5f) * 0.32f, 1.6f - (i / cols) * 0.22f, 0);
                fv.transform.localRotation = Quaternion.Euler(0, 90, 0);
            }
        }
    }
}
