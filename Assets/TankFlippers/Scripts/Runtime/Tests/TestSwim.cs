using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // -tf_test swim: do fish swim through things? -tf_what corners = every frame on every tank shape, dirty and clean, corners close up.
    public static partial class TestBot
    {
        static IEnumerator SwimHome(int slot = 3)
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(slot);
            Session.Host(slot, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.money = 50000;
            Meta.I.xp = 5000;
            World.I.S_Meta();
            World.I.Flush();
            foreach (var id in new List<int>(World.I.tanks.Keys)) { World.I.E(Op.TankRemove).I(id); World.I.Commit(); }
        }

        /// <summary>How far a fish's middle line runs through the hard faces of what stands in its tank: true = it is stuck in
        /// something.</summary>
        static string cutIn = "", cutAt = "";

        static bool Cuts(TankRt t, FishAgent a, List<MeshFilter> hard)
        {
            var dir = Quaternion.Euler(a.pitch, a.yaw, 0) * Vector3.forward;
            float half = a.sp.length * 0.36f;
            var from = t.v.LocalToWorld(a.pos - dir * half);
            var d = t.v.LocalToWorld(a.pos + dir * half) - from;
            float len = d.magnitude;
            foreach (var mf in hard)
            {
                var b = mf.sharedMesh.bounds;
                b.Expand(0.02f);
                if (!b.Contains(mf.transform.InverseTransformPoint(from + d * 0.5f))) continue;
                if (MeshRay.Cast(mf.sharedMesh, mf.transform, from, d / len, len, out var hit, out _)
                    || MeshRay.Cast(mf.sharedMesh, mf.transform, from + d, -d / len, len, out hit, out _))
                {
                    cutAt = "cut at " + ((hit - from).magnitude / len).ToString("0.00") + " from the tail";
                    cutIn = mf.sharedMesh.name;
                    return true;
                }
            }
            return false;
        }

        public static IEnumerator Swim()
        {
            if (Boot.Arg("what", "") == "corners")
            {
                yield return Corners();
                yield break;
            }
            yield return SwimHome();
            var w = World.I;
            var root = w.root;
            // six tanks full of things: caves, wrecks and columns, big wood and rock, a small one, a round one
            var sets = new (Vector3 size, int shape, PM[] decor, int scape)[]
            {
                (new Vector3(1.2f, 0.55f, 0.5f), 0, new[] { PM.Castle, PM.ShipWreck, PM.TreasureChest, PM.Skull }, -1),
                (new Vector3(1.0f, 0.5f, 0.45f), 0, new[] { PM.ArchRock, PM.Driftwood, PM.Volcano, PM.Lighthouse, PM.Columns }, -1),
                (new Vector3(0.6f, 0.35f, 0.3f), 0, new[] { PM.Castle, PM.LavaRock }, -1),
                (new Vector3(1.0f, 0.5f, 0.45f), TankShape.Round, new[] { PM.ShipWreck, PM.SlateStack, PM.TreasureChest }, -1),
                (Vector3.zero, 0, null, 0),
                (Vector3.zero, 0, null, 4),
            };
            int only = int.Parse(Boot.Arg("only", "-1")); // the same one six times
            if (only >= 0) for (int i = 0, n = only; i < sets.Length; i++) if (i != n) sets[i] = sets[n];
            var made = new List<TankRt>();
            var rng = new System.Random(4);
            for (int i = 0; i < sets.Length; i++)
            {
                var (size, shape, decor, scape) = sets[i];
                if (scape >= 0) size = Scapes.All[scape].size;
                var spec = ItemDB.CustomSpec(ItemDB.PackSpec(size.x, size.y, size.z, i % 7, 1, 0, shape), 11 + i);
                if (scape >= 0) spec = Scapes.All[scape].Spec(new TankSpec { standHeight = 0.75f, seed = 5 });
                var at = new Vector3(-5.2f + i % 3 * 2.7f, 0, i < 3 ? -2.6f : 1.0f);
                var t = w.S_SpawnTank(spec, at, 0, 0.94f, 0.02f, Water.Fresh, 60 + i, 0, true);
                made.Add(t);
                if (scape >= 0) w.S_Scape(t, Scapes.All[scape], 0, rng, false);
                else for (int k = 0; k < decor.Length; k++)
                {
                    float x = ((k + 0.5f) / decor.Length - 0.5f) * (size.x - 0.16f), z = (k % 2 == 0 ? -0.06f : 0.05f) * size.z / 0.45f,
                        yaw = 25 * k - 20;
                    var p = new Vector3(x, t.v.StandY(decor[k], 1f, x, z, yaw, t.v.BedY(x, z) - 0.004f), z);
                    w.S_SpawnProp(ItemDB.ByModel(decor[k]).id, t.v.LocalToWorld(p), t.v.transform.rotation * Quaternion.Euler(0, yaw, 0),
                        false, t.id);
                }
                w.S_SpawnProp(ItemDB.All.Find(d => d.equip == EquipType.Filter && !d.pond && !d.land).id, t.v.transform.position,
                    Quaternion.identity,
                    false, t.id, (int)EquipType.Filter);
                w.S_SpawnProp(ItemDB.All.Find(d => d.equip == EquipType.Heater && !d.pond && !d.land).id, t.v.transform.position,
                    Quaternion.identity,
                    false, t.id, (int)EquipType.Heater);
                // four kinds, small to large, one of them living on the ground
                int put = 0;
                foreach (var b in new[] { Behave.Normal, Behave.Schooling, Behave.Bottom, Behave.Skittish, Behave.Aggressive })
                {
                    var sp = FishDB.All.Find(f => f.behave == b && f.critter == null && f.length > (b == Behave.Schooling ? 0.03f : 0.06f)
                        && f.length < size.x * 0.17f);
                    if (sp == null) continue;
                    for (int k = 0; k < (b == Behave.Schooling ? 5 : 2); k++, put++)
                        w.S_SpawnFish(sp.id, FC.Tank, t.id, FishSim.RandomIn(t.v.SwimBoundsLocal, rng), 0, false, true);
                }
                w.Commit();
                Log("tank " + i + " (" + (scape >= 0 ? Scapes.All[scape].name : TankShape.Names[shape]) + "): " + put + " fish");
            }
            w.Flush();
            yield return new WaitForSeconds(1.5f);

            var old = new int[made.Count];
            var now = new int[made.Count];
            var seen = new int[made.Count];
            var path = new float[2];
            var stuck = new Dictionary<string, (int n, Vector3 at, Vector3 to, Vector3 v)>();
            var where = new Dictionary<string, string>();
            bool fail = false;
            for (int pass = 0; pass < 2; pass++)
            {
                FishMap.Off = pass == 0; // first the way it was, as a measure
                yield return new WaitForSeconds(pass == 0 ? 1f : 4f);
                var last = new Dictionary<int, Vector3>();
                float until = Time.time + (pass == 0 ? 9f : 18f), span = pass == 0 ? 9f : 18f;
                while (Time.time < until)
                {
                    for (int i = 0; i < made.Count; i++)
                    {
                        var t = made[i];
                        var hard = new List<MeshFilter>();
                        foreach (var p in w.props.Values) if (p.tank == t.id && FishMap.Hard(p, w)) hard.Add(p.v.mf);
                        foreach (var f in w.fish.Values)
                        {
                            if (f.c != FC.Tank || f.cid != t.id || f.a.state != FishState.Swim) continue;
                            if (last.TryGetValue(f.a.uid, out var lp)) path[pass] += (f.a.pos - lp).magnitude / span;
                            last[f.a.uid] = f.a.pos;
                            if (pass == 1) seen[i]++;
                            if (!Cuts(t, f.a, hard)) continue;
                            (pass == 0 ? old : now)[i]++;
                            if (pass == 0) continue;
                            string key = "tank " + i + ": " + f.a.sp.name + " " + f.a.uid + " in " + cutIn;
                            if (t.swim != null)
                                where[key] = (where.TryGetValue(key, out var sofar) ? sofar : "")
                                    + "\n     " + f.a.pos.ToString("0.000") + " yaw "
                                    + f.a.yaw.ToString("0") + " pitch " + f.a.pitch.ToString("0") + " way " + f.a.way + ", free "
                                    + t.swim.Clear(f.a.pos).ToString("0.000") + ", " + f.a.sp.length.ToString("0.000") + " long, " + cutAt;
                            stuck[key] = (stuck.TryGetValue(key, out var was) ? was.n : 0) + 1 is int c ? (c, f.a.pos, f.a.target,
                                f.a.vel) : default;
                        }
                    }
                    yield return new WaitForSeconds(0.15f);
                }
            }
            for (int i = 0; i < made.Count; i++)
            {
                float before = old[i] * 200f / Mathf.Max(1, seen[i]), after = now[i] * 100f / Mathf.Max(1, seen[i]);
                bool ok = after < 1.5f;
                fail |= !ok;
                Log("tank " + i + ": in things " + before.ToString("0.0") + " % of the time before, " + after.ToString("0.00") + " % now"
                    + (ok ? "  OK" : "  FAIL"));
                var map = made[i].swim;
                Log("map " + i + ": " + (map != null ? "made " + map.Built + "x, cells " + (map.Cell * 100).ToString("0.0") + " cm"
                    : "none"));
            }
            foreach (var k in stuck)
                if (k.Value.n > 3)
                    Log("stuck " + k.Key + " " + k.Value.n + "x, at "
                        + k.Value.at.ToString("0.000") + " to " + k.Value.to.ToString("0.000") + " v "
                        + k.Value.v.ToString("0.000") + where[k.Key].Substring(0, Mathf.Min(900, where[k.Key].Length)));
            Log("swum per second, all fish together: " + path[0].ToString("0.00") + " m before, " + path[1].ToString("0.00") + " m now");
            fail |= path[1] < path[0] * 0.6f;
            foreach (var t in made)
            {
                var s = t.v.spec.size;
                var eye = t.v.LocalToWorld(new Vector3(0.1f, 0, s.z * 0.5f + 0.55f + s.x * 0.35f));
                eye.y = root.position.y;
                yield return LookFrom(eye, t.v.LocalToWorld(new Vector3(0, t.v.glassBottom + s.y * 0.45f, 0)));
                yield return Boot.Shot("sw_" + made.IndexOf(t));
            }

            // a rock on top of a fish: it gets out
            {
                var t = made[0];
                FishRt f = null;
                foreach (var x in w.fish.Values) if (x.c == FC.Tank && x.cid == t.id && x.a.sp.behave != Behave.Schooling) f = x;
                var at = f.a.pos;
                at.y = t.v.BedY(at.x, at.z);
                f.a.pos.y = at.y + 0.05f;
                var rock = w.S_SpawnProp(ItemDB.ByModel(PM.LiveRock).id, t.v.LocalToWorld(at), t.v.transform.rotation, false, t.id);
                float took = 0;
                var mf = new List<MeshFilter> { rock.v.mf };
                yield return null;
                // (in it = its line cuts the rock, or straight up it meets the rock's surface from the back)
                bool In()
                {
                    var p = t.v.LocalToWorld(f.a.pos);
                    return Cuts(t, f.a, mf)
                        || MeshRay.Cast(mf[0].sharedMesh, mf[0].transform, p, Vector3.up, 1f, out _, out _) && MeshRay.FromInside;
                }
                while (took < 6f && In())
                {
                    took += Time.deltaTime;
                    yield return null;
                }
                Log("a rock set down on a " + f.a.sp.name + ": out after " + took.ToString("0.0") + " s" + (took < 5f ? "  OK" : "  FAIL"));
                fail |= took >= 5f;
            }
            Log(fail ? "SWIM FAIL" : "SWIM OK");
            Application.Quit();
        }

        static IEnumerator Corners()
        {
            yield return SwimHome();
            var w = World.I;
            var root = w.root;
            foreach (bool dirty in new[] { true, false })
            {
                int from = int.Parse(Boot.Arg("from", "0")), to = int.Parse(Boot.Arg("to", "14"));
                for (int k = from; k < to; k++)
                {
                    // every frame on the box, then every shape with a frame and without one
                    int frame = k < 7 ? k : k % 2 == 0 ? 6 : 1, shape = k < 7 ? 0 : 1 + (k - 7) % (TankShape.Count - 1);
                    foreach (var id in new List<int>(w.tanks.Keys)) { w.E(Op.TankRemove).I(id); w.Commit(); }
                    var spec = ItemDB.CustomSpec(ItemDB.PackSpec(0.9f, 0.5f, 0.45f, frame, 1, 0, shape), 20 + k);
                    spec.frame = frame;
                    spec.substrate = k * 5 % FloorArt.Land;
                    var t = w.S_SpawnTank(spec, new Vector3(-2.4f, 0, -0.8f), 0, 0.92f, dirty ? 0.1f : 0f, Water.Fresh, 70 + k,
                        (byte)(dirty ? 210 : 0), true);
                    w.Flush();
                    yield return new WaitForSeconds(0.4f);
                    var e = TankShape.Extents(shape, spec.size);
                    var c = t.v.LocalToWorld(new Vector3(e.x * 0.55f, t.v.glassBottom + 0.2f, e.y * 0.55f));
                    PlayerController.ViewPos = t.v.LocalToWorld(new Vector3(e.x + 0.42f, t.v.glassBottom + 0.42f, e.y + 0.55f));
                    PlayerController.ViewRot = Quaternion.LookRotation(c - PlayerController.ViewPos);
                    PlayerController.ViewOn = true;
                    yield return new WaitForSeconds(0.9f);
                    yield return Boot.Shot("co_" + (dirty ? "d" : "c") + k.ToString("00") + "_f" + frame + "_"
                        + TankShape.Names[shape].Replace(" ", ""));
                    PlayerController.ViewOn = false;
                }
            }
            Log("CORNERS OK (pictures)");
            Application.Quit();
        }
    }
}
