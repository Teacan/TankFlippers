using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TF
{
    /// <summary>What hangs and stands in the job rooms (-tf_test dress; -tf_loc 5,7 = only those, -tf_pics 0 = no pictures): every wall
    /// piece on
    /// a wall of its room, none over a door or a window, nothing inside something else, and a picture of every dressed wall.</summary>
    public static partial class TestBot
    {
        public static IEnumerator DressTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            var rng = new System.Random(7);
            int bad = 0, pieces = 0, rooms = 0;
            bool pics = Boot.Arg("pics", "1") != "0";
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
                bad += DressCheck(loc, ref pieces);
                var rt = World.I.root;
                int k = 0;
                foreach (var plan in rt.GetComponentsInChildren<EnvArt.RoomPlan>())
                {
                    if (plan.transform.parent != rt) continue;
                    rooms++;
                    k++;
                    if (!pics) continue;
                    Vector3 a = plan.min, b = plan.max, c = (a + b) * 0.5f;
                    float near = Mathf.Min(1.0f, (b.x - a.x) * 0.3f);
                    float eye = Mathf.Min(1.75f, (b.y - a.y) * 0.5f + 0.2f);
                    // every wall something hangs or stands at, from the other side of the room
                    for (int side = 0; side < 4; side++)
                    {
                        bool any = false;
                        foreach (Transform t in rt)
                            any |= t.name.StartsWith("Dress_") && SideOf(plan, t.localPosition) == side;
                        if (!any) continue;
                        var from = side == 0 ? new Vector3(c.x, 0, a.z + near) : side == 1 ? new Vector3(c.x, 0, b.z - near)
                            : side == 2 ? new Vector3(b.x - near, 0, c.z) : new Vector3(a.x + near, 0, c.z);
                        var to = side == 0 ? new Vector3(c.x, eye, b.z) : side == 1 ? new Vector3(c.x, eye, a.z)
                            : side == 2 ? new Vector3(a.x, eye, c.z) : new Vector3(b.x, eye, c.z);
                        yield return LookFrom(rt.TransformPoint(from), rt.TransformPoint(to));
                        yield return Boot.Shot("dr" + loc.ToString("00") + "_" + k + "FBLR"[side]);
                    }
                }
                if (loc == 18 && pics)
                {
                    // the posters of the big halls, one by one
                    int n = 0;
                    foreach (Transform t in rt)
                    {
                        if (!t.name.StartsWith("Dress_")) continue;
                        yield return LookFrom(t.TransformPoint(new Vector3(1.2f, -t.localPosition.y, 6f)), t.position);
                        yield return Boot.Shot("dr18_p" + n++);
                    }
                }
                Cmd(w => w.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(2.6f);
            }
            Log(pieces + " pieces in " + rooms + " rooms");
            yield return Finish(bad == 0 && pieces > (Boot.Arg("loc") != null ? 0 : 20) ? "DRESS OK" : "DRESS FAIL (" + bad + ")");
        }

        /// <summary>Everything Dress.cs has put up at this place against its room and its neighbours.</summary>
        static int DressCheck(int loc, ref int pieces)
        {
            var rt = World.I.root;
            int bad = 0;
            var plans = rt.GetComponentsInChildren<EnvArt.RoomPlan>().Where(p => p.transform.parent == rt).ToList();
            Bounds Local(Renderer r)
            {
                var b = r.bounds;
                return new Bounds(rt.InverseTransformPoint(b.center), b.size); // (a job's root isn't turned)
            }
            var all = new List<(string name, Transform t, Bounds b)>();
            foreach (var r in rt.GetComponentsInChildren<MeshRenderer>())
            {
                var t = r.transform;
                while (t.parent != rt && t.parent != null) t = t.parent;
                if (t.parent != rt || t.GetComponent<EnvArt.RoomPlan>() != null) continue;
                if (t.name.Contains("Town") || t.name.Contains("Exterior")) continue;
                all.Add((t.name, t, Local(r)));
            }
            foreach (var g in all.GroupBy(x => x.t).ToList())
            {
                if (!g.Key.name.StartsWith("Dress_")) continue;
                pieces++;
                var b = g.First().b;
                foreach (var x in g) b.Encapsulate(x.b);
                var at = g.Key.localPosition;
                string who = loc + " " + g.Key.name.Substring(6) + " " + at.ToString("0.00");
                bool rug = g.Key.name.StartsWith("Dress_rug"), wall = !rug && at.y > 0.5f && at.y != 2.6f, floor = at.y < 0.01f;
                var plan = plans.FirstOrDefault(p => SideOf(p, b.center) >= 0);
                if (plan == null)
                {
                    if (loc != 17 && loc != 18) { Log(who + ": in no room  FAIL"); bad++; }
                    continue;
                }
                const float e = 0.03f;
                if (b.min.x < plan.min.x - e || b.max.x > plan.max.x + e || b.min.z < plan.min.z - e || b.max.z > plan.max.z + e
                    || b.max.y > plan.max.y + 0.15f)
                {
                    Log(who + ": sticks out of its room  FAIL");
                    bad++;
                }
                if (wall && at.y < plan.max.y - 0.01f)
                {
                    string hole = Hole(plan, g.Key, b);
                    if (hole != null) { Log(who + ": " + hole + "  FAIL"); bad++; }
                }
                b.Expand(rug ? -0.2f : -0.05f);
                foreach (var o in all)
                {
                    if (o.t == g.Key || !o.b.Intersects(b)) continue;
                    // (what grows outside the wall, the little rooms inside a hall)
                    if (SideOf(plan, o.b.center) < 0 || o.name == "Cubby") continue;
                    // (whole floors, lawns, lattices: not things in the room)
                    if (o.b.size.x > 7f && o.b.size.z > 1f || o.b.size.z > 7f && o.b.size.x > 1f) continue;
                    // rugs lie under things, and lamps hang over them
                    if (rug != o.name.StartsWith("Dress_rug") || o.name == "Thresholds" || o.name == "Boardwalk") continue;
                    Log(who + ": in " + o.name + " at " + o.b.center.ToString("0.00") + " size " + o.b.size.ToString("0.00") + "  FAIL");
                    bad++;
                    break;
                }
            }
            return bad;
        }

        /// <summary>Which wall of its room a spot is nearest to (0 front +z, 1 back, 2 left, 3 right), -1 = not in this room.</summary>
        static int SideOf(EnvArt.RoomPlan p, Vector3 at)
        {
            if (at.x < p.min.x || at.x > p.max.x || at.z < p.min.z || at.z > p.max.z) return -1;
            var d = new[] { p.max.z - at.z, at.z - p.min.z, at.x - p.min.x, p.max.x - at.x };
            int best = 0;
            for (int i = 1; i < 4; i++) if (d[i] < d[best]) best = i;
            return best;
        }

        /// <summary>Is there a door or a window behind this piece?</summary>
        static string Hole(EnvArt.RoomPlan p, Transform t, Bounds b)
        {
            float yaw = Mathf.Repeat(t.localEulerAngles.y, 360f);
            int side = Mathf.RoundToInt(yaw / 90f) & 3, wall = side == 0 ? 1 : side == 2 ? 0 : side == 1 ? 2 : 3;
            var at = t.localPosition;
            float off = side == 0 ? at.z - p.min.z : side == 2 ? p.max.z - at.z : side == 1 ? at.x - p.min.x : p.max.x - at.x;
            if (Mathf.Abs(off) > 0.02f) return "hangs " + off.ToString("0.00") + " m off its wall";
            var c = (p.min + p.max) * 0.5f;
            float cc = side % 2 == 0 ? c.x : c.z, dir = wall == 0 || wall == 2 ? 1f : -1f;
            float a0 = ((side % 2 == 0 ? b.min.x : b.min.z) - cc) * dir, a1 = ((side % 2 == 0 ? b.max.x : b.max.z) - cc) * dir;
            float s0 = Mathf.Min(a0, a1), s1 = Mathf.Max(a0, a1);
            bool Over(Vector4 o, float low) => (int)o.x == wall && s1 > o.y - o.z * 0.5f - 0.06f && s0 < o.y + o.z * 0.5f + 0.06f
                && b.max.y > low - 0.06f && b.min.y < low + o.w + 0.06f;
            if (p.openings != null) foreach (var o in p.openings) if (Over(o, 0f)) return "over a door";
            if (p.windows != null) foreach (var o in p.windows) if (Over(o, 0.9f)) return "over a window";
            return null;
        }
    }
}
