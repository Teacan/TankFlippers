using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>How many rooms every job has and how full they are (-tf_test rooms; -tf_loc 5,7 = only those, -tf_pics 1 = two pictures of
    /// every room from its corners): a floor plan of each room in the log, how much of the floor is taken, the biggest empty
    /// circle.</summary>
    public static partial class TestBot
    {
        /// <summary>Every room has to be this full, and no empty circle may be bigger than this (radius in metres): in a room, a hall, a
        /// hall
        /// for hundreds of people.</summary>
        const float RoomFull = 0.15f, RoomGap = 2.0f, HallGap = 3.0f, ParkGap = 4.5f;

        public static IEnumerator RoomsTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            var rng = new System.Random(7);
            int bad = 0;
            bool pics = Boot.Arg("pics", "0") != "0";
            foreach (var one in Boot.Arg("loc", "1,2,3,4,5,6,7,8,9,10,11,12,13,16,17,18").Split(','))
            {
                int loc = int.Parse(one);
                Meta.I.board.Insert(0, Jobs.Make(loc, rng, Meta.I.Level));
                Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
                yield return new WaitForSeconds(0.3f);
                Cmd(w => w.B(TF.Cmd.Travel).I(1));
                yield return new WaitForSeconds(2.8f);
                HUD.CloseAllPopups();
                var hud = GameObject.Find("HUDCanvas");
                if (hud != null) hud.GetComponent<Canvas>().enabled = false;
                var rt = World.I.root;
                var plans = rt.GetComponentsInChildren<EnvArt.RoomPlan>().Where(p => p.transform.parent == rt).ToList();
                var small = rt.Cast<Transform>().Count(t => t.name == "Cubby");
                Log("== " + loc + " " + Locations.Defs[loc].name + ": " + plans.Count + " rooms"
                    + (small > 0 ? " + " + small + " small ones" : ""));
                if (plans.Count + small < 3)
                {
                    Log(loc + ": only " + (plans.Count + small) + " rooms  FAIL");
                    bad++;
                }
                int k = 0;
                foreach (var p in plans)
                {
                    k++;
                    string map = FloorPlan(p, out float full, out float gap, out var at);
                    float w = p.max.x - p.min.x, d = p.max.z - p.min.z;
                    var kind = World.I.info.wing.FirstOrDefault(x => Mathf.Abs(x.min.x - p.min.x) < 0.3f
                        && Mathf.Abs(x.min.z - p.min.z) < 0.3f);
                    bool ok = full >= RoomFull && gap <= (w * d < 60f ? RoomGap : w * d < 800f ? HallGap : ParkGap) + 0.01f;
                    Log(loc + "." + k + " " + (kind != null ? kind.kind.ToString() : "main") + " " + w.ToString("0.0") + " x "
                        + d.ToString("0.0") + " m, " + (full * 100f).ToString("0") + "% taken, empty circle " + gap.ToString("0.0")
                        + " m at " + at.ToString("0.0") + (ok ? "" : "  EMPTY FAIL"));
                    Debug.Log("plan " + loc + "." + k + "\n" + map);
                    if (!ok) bad++;
                    if (!pics) continue;
                    var c = (p.min + p.max) * 0.5f;
                    float nx = Mathf.Min(1.2f, w * 0.12f), nz = Mathf.Min(1.2f, d * 0.12f);
                    var a = new Vector3(p.min.x + nx, 0, p.min.z + nz);
                    var b = new Vector3(p.max.x - nx, 0, p.max.z - nz);
                    yield return LookFrom(rt.TransformPoint(a), rt.TransformPoint(new Vector3(b.x, 1.1f, b.z)));
                    yield return Boot.Shot("ro" + loc.ToString("00") + "_" + k + "a");
                    yield return LookFrom(rt.TransformPoint(b), rt.TransformPoint(new Vector3(a.x, 1.1f, a.z)));
                    yield return Boot.Shot("ro" + loc.ToString("00") + "_" + k + "b");
                    if (w * d < 60f) continue;
                    var e = new Vector3(a.x, 0, b.z);
                    var f = new Vector3(b.x, 0, a.z);
                    yield return LookFrom(rt.TransformPoint(e), rt.TransformPoint(new Vector3(b.x, 1.1f, a.z)));
                    yield return Boot.Shot("ro" + loc.ToString("00") + "_" + k + "c");
                    yield return LookFrom(rt.TransformPoint(f), rt.TransformPoint(new Vector3(a.x, 1.1f, b.z)));
                    yield return Boot.Shot("ro" + loc.ToString("00") + "_" + k + "d");
                }
                if (pics)
                {
                    // the small rooms inside the halls
                    int n = 0;
                    foreach (var fl in rt.Cast<Transform>().Where(t => t.name == "CubbyFloor").ToList())
                    {
                        var fb = fl.GetComponent<MeshRenderer>().bounds;
                        var lo = fb.min + new Vector3(0.6f, 0, 0.6f);
                        var hi = fb.max - new Vector3(0.6f, 0, 0.6f);
                        n++;
                        yield return LookFrom(new Vector3(lo.x, fb.max.y, lo.z), new Vector3(hi.x, fb.max.y + 1f, hi.z));
                        yield return Boot.Shot("rc" + loc.ToString("00") + "_" + n + "a");
                        yield return LookFrom(new Vector3(hi.x, fb.max.y, hi.z), new Vector3(lo.x, fb.max.y + 1f, lo.z));
                        yield return Boot.Shot("rc" + loc.ToString("00") + "_" + n + "b");
                    }
                }
                Cmd(w => w.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(2.6f);
            }
            yield return Finish(bad == 0 ? "ROOMS OK" : "ROOMS FAIL (" + bad + ")");
        }

        /// <summary>The floor of a room from above, half a metre a letter: # something stands there, T a tank, - a rug or the like, D a
        /// door,
        /// W a window. full = how much of the floor is taken, gap = radius of the biggest empty circle, at = its middle.</summary>
        static string FloorPlan(EnvArt.RoomPlan p, out float full, out float gap, out Vector2 at)
        {
            const float S = 0.25f;
            var rt = World.I.root;
            int nx = Mathf.CeilToInt((p.max.x - p.min.x) / S), nz = Mathf.CeilToInt((p.max.z - p.min.z) / S);
            var on = new char[nx, nz];
            foreach (var mf in rt.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || !mf.gameObject.activeInHierarchy) continue;
                var bb = r.bounds;
                var bc = rt.InverseTransformPoint(bb.center);
                if (bc.x + bb.extents.x < p.min.x || bc.x - bb.extents.x > p.max.x || bc.z + bb.extents.z < p.min.z
                    || bc.z - bb.extents.z > p.max.z) continue;
                bool skip = false, tank = false;
                for (var t = mf.transform; t != null && t != rt; t = t.parent)
                {
                    skip |= t.GetComponent<EnvArt.RoomPlan>() != null || t.name == "Town" || t.name.Contains("Exterior") || t.name == "Yard"
                        || t.name.StartsWith("Scenery");
                    skip |= t.GetComponent<Npc>() != null || t.GetComponent<NetPlayer>() != null; // (they come and go)
                    tank |= t.GetComponent<TankView>() != null;
                }
                if (skip || mf.GetComponent<TMPro.TMP_Text>() != null) continue;
                var m = rt.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var v = mf.sharedMesh.vertices;
                for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
                var tri = mf.sharedMesh.triangles;
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    Vector3 a = v[tri[i]], b = v[tri[i + 1]], c = v[tri[i + 2]];
                    Vector3 lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
                    if (lo.y > 2.1f || hi.y < 0.003f) continue;
                    bool flat = hi.y < 0.1f;
                    int x0 = Mathf.Max(0, Mathf.FloorToInt((lo.x - p.min.x) / S)), x1 = Mathf.Min(nx - 1,
                        Mathf.FloorToInt((hi.x - p.min.x) / S));
                    int z0 = Mathf.Max(0, Mathf.FloorToInt((lo.z - p.min.z) / S)), z1 = Mathf.Min(nz - 1,
                        Mathf.FloorToInt((hi.z - p.min.z) / S));
                    // (thin things on the wall take no floor)
                    if (hi.x < p.min.x + 0.12f || lo.x > p.max.x - 0.12f || hi.z < p.min.z + 0.12f || lo.z > p.max.z - 0.12f) continue;
                    for (int x = x0; x <= x1; x++)
                        for (int z = z0; z <= z1; z++)
                            if (tank) on[x, z] = 'T';
                            else if (!flat && on[x, z] != 'T') on[x, z] = '#';
                            else if (flat && on[x, z] == 0) on[x, z] = '-';
                }
            }
            int taken = 0;
            gap = 0;
            at = default;
            var solid = new List<Vector2Int>();
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                    if (on[x, z] == '#' || on[x, z] == 'T') { taken++; solid.Add(new Vector2Int(x, z)); }
            full = taken / (float)(nx * nz);
            for (int x = 1; x < nx; x += 2)
                for (int z = 1; z < nz; z += 2)
                {
                    float best = Mathf.Min(Mathf.Min(x, nx - x), Mathf.Min(z, nz - z));
                    if (best * S <= gap) continue;
                    foreach (var s in solid) best = Mathf.Min(best, Vector2.Distance(s, new Vector2(x, z)));
                    if (best * S <= gap) continue;
                    gap = best * S;
                    at = new Vector2(p.min.x + x * S, p.min.z + z * S);
                }
            // the plan, front wall at the bottom (as you come in), left = the player's left = +x when looking to the back
            var sb = new StringBuilder();
            char Hole(int wall, float off)
            {
                if (p.openings != null) foreach (var o in p.openings) if ((int)o.x == wall && Mathf.Abs(off - o.y) < o.z * 0.5f) return 'D';
                if (p.windows != null) foreach (var o in p.windows) if ((int)o.x == wall && Mathf.Abs(off - o.y) < o.z * 0.5f) return 'W';
                return '=';
            }
            float cx = (p.min.x + p.max.x) * 0.5f, cz = (p.min.z + p.max.z) * 0.5f;
            string Edge(int wall)
            {
                var e = new StringBuilder("        ");
                for (int x = 0; x < nx; x += 2) e.Append(Hole(wall, (p.min.x + (x + 1) * S - cx) * (wall == 0 ? 1f : -1f)));
                return e.ToString();
            }
            sb.AppendLine("x from " + p.min.x.ToString("0.0") + " to " + p.max.x.ToString("0.0") + ", top = front wall (+z)");
            sb.AppendLine(Edge(0));
            for (int z = (nz - 1) / 2 * 2; z >= 0; z -= 2)
            {
                float zz = p.min.z + (z + 1) * S;
                sb.Append(zz.ToString("0.0").PadLeft(6)).Append(' ').Append(Hole(2, zz - cz) == '=' ? '|' : Hole(2, zz - cz));
                for (int x = 0; x < nx; x += 2)
                {
                    char best = '.';
                    for (int i = 0; i < 4; i++)
                    {
                        int a = x + (i & 1), b = z + (i >> 1);
                        char o = a < nx && b < nz ? on[a, b] : '\0';
                        if (o == 'T' || o == '#' && best != 'T' || o == '-' && best == '.') best = o;
                    }
                    sb.Append(best);
                }
                sb.Append(Hole(3, cz - zz) == '=' ? '|' : Hole(3, cz - zz)).AppendLine();
            }
            sb.AppendLine(Edge(1));
            return sb.ToString();
        }
    }
}
