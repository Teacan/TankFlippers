using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Cables, hoses and air lines (-tf_test lines): tanks of every kind with every tier of gear in a room, from both sides and
    /// from
    /// behind (li_NN_a, b, c). -tf_from -tf_to = which.</summary>
    public static partial class TestBot
    {
        struct Rig
        {
            public string name;
            public TankSpec spec;
            public PM[] gear;
            public int viv;
            public float gap;
        }

        static List<Rig> Rigs()
        {
            TankSpec S(float w, float h, float d, int stand, float sh, int back = 0, int shape = 0, Water wa = Water.Fresh,
                int frame = 0) => new TankSpec
                { size = new Vector3(w, h, d), stand = stand, standHeight = sh, background = back, substrate = 0, seed = 11, shape = shape,
                    water = wa, frame = frame };
            var r = new List<Rig>
            {
                new Rig { name = "starter", spec = S(1.2f, 0.55f, 0.5f, 1, 0.72f),
                    gear = new[] { PM.FilterHOB, PM.HeaterBasic, PM.LightBar, PM.AirPump } },
                new Rig { name = "canister, reef", spec = S(1.6f, 0.65f, 0.55f, 1, 0.75f, 2, 0, Water.Salt),
                    gear = new[] { PM.FilterCanister, PM.HeaterSmart, PM.LightSpectrum, PM.AirPumpSilent, PM.Skimmer } },
                new Rig { name = "turbo on a metal frame", spec = S(2.0f, 0.7f, 0.6f, 2, 0.8f, 1),
                    gear = new[] { PM.FilterTurbo, PM.HeaterTitan, PM.LightReef, PM.AirPump } },
                new Rig { name = "desk tank", spec = S(0.6f, 0.4f, 0.35f, 1, 0.72f, 0, 0, Water.Fresh, 1),
                    gear = new[] { PM.FilterHOB, PM.HeaterBasic, PM.LightBar, PM.AirPump } },
                new Rig { name = "on the floor", spec = S(2.6f, 1.4f, 1.2f, 0, 0),
                    gear = new[] { PM.FilterCanister, PM.HeaterTitan, PM.LightReef, PM.AirPump } },
                new Rig { name = "in a corner on the left", spec = S(1.2f, 0.55f, 0.45f, 3, 0.75f, 0, 0, Water.Fresh, 3), gap = -1,
                    gear = new[] { PM.FilterCanister, PM.HeaterBasic, PM.LightBar, PM.AirPump } },
            };
            for (int i = 1; i < TankShape.Count; i++)
                r.Add(new Rig { name = "shape " + i, spec = S(1.2f, 0.6f, 0.55f, 1, 0.72f, 0, i),
                    gear = new[] { i % 2 == 0 ? PM.FilterHOB : PM.FilterCanister, PM.HeaterBasic, PM.LightBar, PM.AirPump } });
            var w0 = TerraSets.Walls;
            r.Add(new Rig { name = "desert", spec = S(1.2f, 0.6f, 0.5f, 1, 0.72f, w0[0][0], 0, Water.Land),
                gear = new[] { PM.TDripper, PM.THeatLamp, PM.TUVStrip } });
            r.Add(new Rig { name = "rainforest", spec = S(0.8f, 1.0f, 0.6f, 1, 0.6f, w0[1][0], 0, Water.Land),
                gear = new[] { PM.TMistSystem, PM.TCeramicHeater, PM.TUVTwin } });
            r.Add(new Rig { name = "big rain", spec = S(1.6f, 0.8f, 0.6f, 2, 0.6f, 0, 0, Water.Land),
                gear = new[] { PM.TRainMaker, PM.TSolarFlood, PM.TSunDeck } });
            for (int k = 0; k < 9; k += 2)
                r.Add(new Rig { name = "vivarium " + k, viv = k + 1, gear = new[] { k % 4 == 0 ? PM.TMistSystem : PM.TRainMaker,
                    PM.THeatLamp, PM.TUVTwin,
                    k % 4 == 0 ? PM.TPoolPump : PM.TRiverPump } });
            r.Add(new Rig { name = "vivarium without rocks", spec = new TankSpec { size = new Vector3(1.2f, 0.7f, 0.5f), stand = 1,
                standHeight = 0.7f, water = Water.Land,
                viv = 1, seed = 5, substrate = TerraSets.Floors[1][0], background = 0 },
                    gear = new[] { PM.TMistSystem, PM.THeatLamp, PM.TUVTwin, PM.TPoolPump } });
            return r;
        }

        /// <summary>The same in real places (-tf_what places, -tf_from -tf_to: 0 = the shop): every tank gets what it lacks.</summary>
        static IEnumerator LinePlaces()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            var rng = new System.Random(5);
            int from = int.Parse(Boot.Arg("from", "0")), to = int.Parse(Boot.Arg("to", "18")), bad = 0;
            var cam = Boot.Cam.transform;
            for (int loc = from; loc <= to; loc++)
            {
                if (loc > 0)
                {
                    if (!Locations.IsDayJob(loc)) continue;
                    Meta.I.board.Insert(0, Jobs.Make(loc, rng, Meta.I.Level));
                    Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(w => w.B(TF.Cmd.Travel).I(1));
                    yield return new WaitForSeconds(2.5f);
                }
                HUD.CloseAllPopups();
                HUD.I.canvas.enabled = false;
                var views = new List<TankView>();
                foreach (var t in World.I.tanks.Values) views.Add(t.v);
                int n = 0;
                foreach (var tv in views)
                {
                    if (tv == null || tv.Giant) continue;
                    foreach (var e in new[] { EquipType.Filter, EquipType.Heater, EquipType.Light, EquipType.AirPump })
                    {
                        bool pond = tv.spec.Pond;
                        if (pond && (e == EquipType.Heater || e == EquipType.Light)) continue;
                        if (tv.Land && !tv.Viv && e == EquipType.AirPump) continue;
                        // (what the place brought stays)
                        if (tv.slots[(int)e].GetComponentInChildren<PropView>() != null) continue;
                        PM m = pond ? e == EquipType.Filter ? n % 2 == 0 ? PM.PondFilterUV : PM.PondFilter : PM.PondAirPumpPro
                            : tv.Land ? ItemDB.LandEquip(e, 2).model
                            : e == EquipType.Filter ? loc % 2 == 0 ? PM.FilterTurbo : PM.FilterCanister
                            : e == EquipType.Heater ? PM.HeaterSmart
                            : e == EquipType.Light ? PM.LightReef : PM.AirPump;
                        PropView.Create(m, tv.slots[(int)e], false, false);
                    }
                    yield return null;
                    yield return null;
                    var z = tv.spec.size;
                    var lines = tv.GetComponent<TankLines>();
                    bool ok = lines != null && lines.transform.Find("Lines") != null && lines.NoRoom == 0;
                    if (!ok) bad++;
                    Log((ok ? "ok    " : "WRONG ") + "loc " + loc + " tank " + n + " " + z + " stand " + tv.spec.stand + ": "
                        + (lines == null ? "no lines" : lines.Told));
                    if (n < 3)
                        foreach (int side in new[] { 1, -1 })
                        {
                            float high = tv.glassBottom + z.y, wide = Mathf.Max(z.x, high * 1.1f), mid = tv.spec.Pond ? high : high * 0.5f;
                            Vector3 T(float x, float y, float zz) => tv.transform.TransformPoint(new Vector3(x, y, zz));
                            var aim = tv.spec.Pond ? T(0, mid, -z.z * 0.5f - 0.3f) : T(side * z.x * 0.25f, mid * 0.9f, -z.z * 0.5f);
                            var eye = tv.spec.Pond ? T(side * 1.6f, mid + 1.3f, -z.z * 0.5f - 2.3f) : T(side * (z.x * 0.5f + Mathf.Min(1.1f,
                                wide * 0.6f)), mid * 1.5f + 0.2f,
                                z.z * 0.5f + Mathf.Min(1.5f, wide * 0.5f));
                            var d = eye - aim;
                            foreach (var h in Physics.RaycastAll(eye - d * 0.6f, d.normalized, d.magnitude * 0.6f + 0.15f,
                                1 << Layers.Default))
                                if (!h.transform.IsChildOf(tv.transform)) d = d.normalized * Mathf.Min(d.magnitude,
                                    d.magnitude * 0.4f + h.distance - 0.15f);
                            yield return LookFrom(aim + d, aim);
                            cam.position = aim + d;
                            cam.LookAt(aim);
                            yield return new WaitForSeconds(0.2f);
                            yield return Boot.Shot($"lp_{loc:00}_{n}_{(side > 0 ? "a" : "b")}");
                        }
                    n++;
                }
                HUD.I.canvas.enabled = true;
                if (loc == 0 || loc >= to) continue;
                Cmd(w => w.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(2.5f);
            }
            Log(bad == 0 ? "LINES OK (places)" : "LINES FAIL (places) " + bad);
            Application.Quit();
        }

        public static IEnumerator Lines(Transform world)
        {
            if (Boot.Arg("what", "") == "places") { yield return LinePlaces(); yield break; }
            Boot.SetSky(Mats.Hex("5aa0e8"), Mats.Hex("cfe8ff"), Mats.Hex("8aa0b0"), 0.5f, 0);
            Boot.SetLighting(new Color(1f, 0.93f, 0.82f), 1.3f, new Vector3(40, 60, 0), new Color(0.62f, 0.66f, 0.78f),
                new Color(0.4f, 0.34f, 0.3f));
            var st = new RoomStyle { wallA = Mats.Hex("cfe3d8"), wallB = Mats.Hex("b8d4c6"), wallPattern = 1, floorA = Mats.Hex("b07c52"),
                floorB = Mats.Hex("6e4a2e") };
            EnvArt.Room(world, new Vector3(-4f, 0, -3.5f), new Vector3(4f, 0, 4.5f), st, null,
                new List<Vector4> { new Vector4(3, -1f, 1.4f, 1.2f) });
            int from = int.Parse(Boot.Arg("from", "0")), to = int.Parse(Boot.Arg("to", "99"));
            NatArt.Init();
            var cam = Boot.Cam.transform;
            Boot.Cam.fieldOfView = 46;
            var all = Rigs();
            var sw = new System.Diagnostics.Stopwatch();
            float worst = 0;
            int bad = 0;
            for (int i = from; i < all.Count && i <= to; i++)
            {
                var r = all[i];
                TankView tv;
                float back(TankSpec q) => -3.5f + 0.3f + TankShape.Extents(q.shape, q.size).y;
                if (r.viv > 0)
                {
                    int n = 0;
                    ScapeDef def = null;
                    foreach (var sc in Scapes.All) if (sc.viv > 0 && ++n == r.viv) def = sc;
                    r.name += " " + def.name;
                    r.spec = def.Spec(new TankSpec { standHeight = 0.75f });
                    tv = TankView.Build(world, r.spec, new Vector3(0, 0, back(r.spec)), 0, 0);
                    Locations.VivDisplay(tv, new System.Random(3), def);
                    foreach (var s in tv.slots)
                        foreach (var pv in s.GetComponentsInChildren<PropView>()) Object.DestroyImmediate(pv.gameObject);
                }
                else tv = TankView.Build(world, r.spec, new Vector3(r.gap < 0 ? -4f + r.spec.size.x * 0.5f + 0.12f : 0, 0, back(r.spec)), 0,
                    0);
                foreach (var m in r.gear) PropView.Create(m, tv.slots[(int)ItemDB.ByModel(m).equip], false, false);
                if (r.viv > 0) { }
                else if (r.spec.water != Water.Land || r.spec.viv > 0) tv.SetWater(1f, 0f, r.spec.water);
                tv.SetLed(true, Color.white, 1f);
                yield return null;
                yield return null;
                var lines = tv.transform.Find("Lines");
                var mesh = lines != null ? lines.GetComponent<MeshFilter>().sharedMesh : null;
                sw.Restart();
                tv.GetComponent<TankLines>().Again();
                worst = Mathf.Max(worst, (float)sw.Elapsed.TotalMilliseconds);
                bool ok = mesh != null && mesh.vertexCount > 200 && !float.IsNaN(mesh.bounds.size.x)
                    && mesh.bounds.size.magnitude < r.spec.size.magnitude * 1.5f + 5f
                    && mesh.bounds.min.y > -0.02f;
                if (!ok) bad++;
                Log((ok ? "ok    " : "WRONG ") + i + " " + r.name + ": "
                    + (mesh == null ? "no lines" : mesh.GetIndexCount(0) / 3 + " triangles, " + mesh.bounds));
                var z = r.spec.size;
                Vector3 T(float x, float y, float zz) => tv.transform.TransformPoint(new Vector3(x, y, zz));
                float wide = Mathf.Max(z.x, (tv.glassBottom + z.y) * 1.1f), mid = (tv.glassBottom + z.y) * 0.5f;
                cam.position = T(z.x * 0.5f + wide * 0.62f, mid * 1.5f, z.z * 0.5f + wide * 0.72f);
                cam.LookAt(T(z.x * 0.1f, mid * 0.95f, -z.z * 0.4f));
                yield return new WaitForSeconds(i == from ? 1.5f : 0.35f);
                yield return Boot.Shot("li_" + i.ToString("00") + "_a");
                cam.position = T(-z.x * 0.5f - (r.gap < 0 ? -0.1f : wide * 0.62f), mid * 1.6f, z.z * 0.5f + wide * 0.72f);
                cam.LookAt(T(-z.x * 0.1f, mid * 0.95f, -z.z * 0.4f));
                yield return Boot.Shot("li_" + i.ToString("00") + "_b");
                // from behind: a step into the room
                tv.transform.localPosition += Vector3.forward * 3f;
                tv.GetComponent<TankLines>().Again();
                cam.position = T(z.x * 0.5f + wide * 0.35f, mid * 1.9f, -z.z * 0.5f - wide * 0.85f);
                cam.LookAt(T(z.x * 0.06f, mid * 0.9f, 0));
                yield return Boot.Shot("li_" + i.ToString("00") + "_c");
                Object.Destroy(tv.gameObject);
                yield return null;
            }
            Log($"slowest to make {worst:0.0} ms");
            Log(bad == 0 ? "LINES OK" : "LINES FAIL " + bad);
            Application.Quit();
        }
    }
}
