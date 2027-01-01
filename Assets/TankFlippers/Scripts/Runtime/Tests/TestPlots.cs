using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Is every property closed off? (-tf_test plots; -tf_what edge,walk,clash,green,views,drive picks parts.) Walks along the
    /// border of every garden, yard, store, park and job lot: closed all the way but for its paths and driveways (edge); nobody can
    /// get shut in behind a fence (walk); no fence on a pavement, in a driveway or through a house (clash); the lawns inside and outside
    /// have one colour (green); pictures from the ground (views); the van gets from its spot at every job (-tf_from, -tf_to) onto the
    /// street (drive): PLOTS OK / FAIL.</summary>
    public static partial class TestBot
    {
        static readonly Collider[] near = new Collider[32];

        public static IEnumerator PlotsTest()
        {
            roadBad = false;
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.gifts = 3;
            Meta.I.closed = true;
            Meta.I.xp = 30000;
            World.I.S_Meta();
            SetSky(12.5f, Sky.Sunny);
            yield return new WaitForSeconds(1f);
            HUD.CloseAllPopups();
            string what = Boot.Arg("what", "edge,walk,clash,green,views,drive");
            if (what.Contains("edge")) yield return PlotEdges();
            if (what.Contains("clash")) FenceClash();
            if (what.Contains("green")) OneGreen();
            if (what.Contains("walk")) yield return ShutIn();
            if (what.Contains("views")) yield return PlotViews();
            if (what.Contains("drive")) yield return DriveOut();
            DayTime.ForceHour = -1;
            DayTime.ForceSky = -1;
            yield return Finish(roadBad ? "PLOTS FAIL" : "PLOTS OK");
        }

        static int SolidMask => Layers.M(Layers.Default, Layers.Glass, Layers.PlayerBlock);

        static bool IsGround(Collider c) => c.TryGetComponent<GroundMark>(out _)
            || c.name.StartsWith("Ground") || c.name.StartsWith("Land");

        /// <summary>Is there something you bump into at this point of a border (`across` = how far to either side)?</summary>
        static bool Shut(Vector3 p, Quaternion rot, float across)
        {
            var root = World.I.root;
            int n = Physics.OverlapBoxNonAlloc(root.TransformPoint(p + Vector3.up * 0.42f), new Vector3(0.04f, 0.14f, across), near,
                root.rotation * rot, SolidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!IsGround(near[i])) return true;
            return false;
        }

        static IEnumerator PlotEdges()
        {
            Physics.SyncTransforms();
            int bad = 0, plots = 0, ways = 0;
            float total = 0, worst = 0;
            foreach (var pl in Locations.AllPlots())
            {
                if (++plots % 20 == 0) yield return null;
                var r = pl.r;
                const float Step = 0.1f;
                float open = 0;
                var holes = new List<string>();
                for (int side = 0; side < 4; side++)
                {
                    Vector2 a = r[side], ab = r[side + 1] - a;
                    float len = ab.magnitude, from = float.NaN;
                    if (len < 0.4f) continue;
                    var u = ab / len;
                    var rot = Quaternion.Euler(0, Mathf.Atan2(-u.y, u.x) * Mathf.Rad2Deg, 0);
                    // (the last 15 cm of a side belong to the corner)
                    for (float s = 0.15f; s <= len - 0.15f + Step; s += Step)
                    {
                        bool shut = s > len - 0.15f;
                        if (!shut)
                        {
                            var p = new Vector3(a.x + u.x * s, 0, a.y + u.y * s);
                            p.y = Locations.LandY(p.x, p.z);
                            shut = Shut(p, rot, 0.3f) || Shut(p, rot, pl.reach);
                            total += Step;
                        }
                        if (!shut) { if (float.IsNaN(from)) from = s; continue; }
                        if (float.IsNaN(from)) continue;
                        float w = s - from;
                        if (w > 0.25f)
                        {
                            open += w;
                            ways++;
                            holes.Add((a + u * from).ToString("F1") + ".." + (a + u * s).ToString("F1"));
                        }
                        from = float.NaN;
                    }
                }
                worst = Mathf.Max(worst, open - pl.open);
                if (open <= pl.open + 0.45f) continue;
                bad++;
                Log("  OPEN: " + pl.name + " " + open.ToString("F1") + " m open, "
                    + pl.open.ToString("F1") + " m wanted: " + string.Join("; ", holes));
            }
            RoadCheck("CLOSED ALL ROUND", bad == 0 && plots > 130, plots + " properties, " + total.ToString("F0") + " m of border, " + ways
                + " ways in, " + bad + " with a gap that is none");
        }

        /// <summary>No fence on a sidewalk, in a way in, through a house, a tree or a parked car.</summary>
        static void FenceClash()
        {
            Physics.SyncTransforms();
            var root = World.I.root;
            var net = World.I.info.roads;
            var ways = Locations.WaysIn();
            int n = 0, street = 0, through = 0, blocked = 0, low = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                if (t.name != "FenceSolids") continue;
                foreach (var c in t.GetComponentsInChildren<BoxCollider>())
                {
                    n++;
                    Vector3 half = c.size * 0.5f, mid = c.transform.position;
                    for (float u = -1f; u <= 1f; u += Mathf.Min(0.5f, 0.5f / Mathf.Max(0.1f, half.z)))
                    {
                        var p = root.InverseTransformPoint(c.transform.TransformPoint(new Vector3(0, -half.y + 0.1f, half.z * u)));
                        float d = 99f;
                        foreach (var e in net.edges)
                            for (int i = 0; i + 1 < e.pts.Length; i++)
                            {
                                Vector2 a = new Vector2(e.pts[i].x, e.pts[i].z), ab = new Vector2(e.pts[i + 1].x, e.pts[i + 1].z) - a,
                                    q = new Vector2(p.x, p.z);
                                d = Mathf.Min(d,
                                    (q - a - ab * Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude))).magnitude);
                            }
                        if (d < RoadNet.Clear - 0.06f)
                        {
                            street++;
                            Log("  ON THE SIDEWALK: fence at " + p.ToString("F1") + ", " + d.ToString("F2")
                                + " m from the middle of the street (" + c.size.ToString("F2") + " m, turned "
                                    + c.transform.localEulerAngles.y.ToString("F0") + "°, middle "
                                + root.InverseTransformPoint(mid).ToString("F2") + " in " + t.parent.name + ")");
                            break;
                        }
                        foreach (var w in ways) if (Mathf.Abs(p.x - w.at.x) < w.half - 0.05f && Mathf.Abs(p.z - w.at.y) < 1.2f)
                        {
                            blocked++;
                            Log("  IN THE WAY: fence at " + p.ToString("F1") + " in the driveway of " + w.name);
                            break;
                        }
                        float hang = p.y + 0.1f - Locations.LandY(p.x, p.z);
                        // (a box that lies along a steep slope sticks into it a little)
                        if (hang > 0.22f || hang < -0.45f)
                        {
                            low++;
                            Log("  HANGS: fence at " + p.ToString("F1") + " " + hang.ToString("F2") + " m off the ground");
                            break;
                        }
                    }
                    var core = new Vector3(0.02f, half.y * 0.5f, Mathf.Max(0.05f, half.z - 0.4f));
                    int k = Physics.OverlapBoxNonAlloc(mid, core, near, c.transform.rotation, SolidMask,
                        QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < k; i++)
                    {
                        var o = near[i];
                        if (o == c || IsGround(o) || o.transform.IsChildOf(t) || o.GetComponentInParent<NetPlayer>() != null) continue;
                        if (o.transform.parent != null && o.transform.parent.name == "FenceSolids") continue;
                        through++;
                        Log("  THROUGH: fence at " + root.InverseTransformPoint(mid).ToString("F1") + " (" + c.size.z.ToString("F1")
                            + " m) through " + o.name + " "
                            + root.InverseTransformPoint(o.bounds.center).ToString("F1") + " size " + o.bounds.size.ToString("F1"));
                        break;
                    }
                }
            }
            RoadCheck("NO FENCE IN THE WAY", n > 1000 && street + through + blocked + low == 0,
                n + " pieces, " + street + " on a sidewalk, " + blocked
                + " in a driveway, " + through + " through something, " + low + " off the ground");
        }

        /// <summary>The lawn on both sides of every border, as the ground is coloured.</summary>
        static void OneGreen()
        {
            Color want = Locations.LawnTint(), worst = want;
            float off = 0;
            Vector2 at = default;
            int n = 0, bare = 0;
            foreach (var pl in Locations.AllPlots())
                for (int i = 0; i < 40; i++)
                    foreach (float o in new[] { -1.5f, 1.5f })
                    {
                        float u = i / 40f * 4f, k = u % 1f;
                        Vector2 a = pl.r[(int)u], b = pl.r[(int)u + 1], along = (b - a).normalized;
                        // (the corners go round clockwise: outside is on the left)
                        var at0 = Vector2.Lerp(a, b, k) + new Vector2(-along.y, along.x) * o;
                        float x = at0.x, z = at0.y;
                        if (o > 0 && !Locations.InLimits(x, z)) continue;
                        var c = Locations.GroundTint(x, z, out bool rock);
                        n++;
                        if (rock) { bare++; continue; }
                        if (Locations.Sandy(x, z)) continue; // (the beach is no lawn)
                        float d = Mathf.Max(Mathf.Abs(c.r - want.r) / want.r, Mathf.Abs(c.g - want.g) / want.g,
                            Mathf.Abs(c.b - want.b) / want.b);
                        if (d <= off) continue;
                        off = d;
                        at = new Vector2(x, z);
                    }
            RoadCheck("ONE GREEN", off < 0.03f && bare < n / 50,
                n + " places inside and outside, " + (off * 100f).ToString("F1") + " % off at most (" + at
                + "), " + bare + " on bare rock");
        }

        /// <summary>From the street to everywhere: is there ground inside or between the fences that nobody gets out of?</summary>
        static IEnumerator ShutIn()
        {
            const float Cell = 0.5f;
            var root = World.I.root;
            float x0 = -470f, x1 = 420f, z0 = Locations.CoastZ - 45f, z1 = 400f;
            int nx = (int)((x1 - x0) / Cell), nz = (int)((z1 - z0) / Cell);
            var h = new float[nx, nz];
            Locations.LandY(0, 0);
            System.Threading.Tasks.Parallel.For(0, nx, i =>
            {
                for (int j = 0; j < nz; j++) h[i, j] = Locations.LandY(x0 + i * Cell, z0 + j * Cell);
            });
            yield return null;
            var free = new bool[nx, nz];
            var rays = new RaycastHit[24];
            bool Floor(Collider c) => IsGround(c) || c.name == "StreetCollider";
            for (int i = 0; i < nx; i++)
            {
                if (i % 40 == 0) yield return null;
                for (int j = 0; j < nz; j++)
                {
                    var p = root.TransformPoint(new Vector3(x0 + i * Cell, h[i, j], z0 + j * Cell));
                    // (beside a retaining wall the sidewalk lies metres above the ground as it is planned)
                    float up = 0;
                    for (int k = Physics.RaycastNonAlloc(p + Vector3.up * 8f, Vector3.down, rays, 8f, SolidMask,
                             QueryTriggerInteraction.Ignore) - 1; k >= 0; k--)
                        if (Floor(rays[k].collider)) up = Mathf.Max(up, 8f - rays[k].distance);
                    h[i, j] += up;
                    p += Vector3.up * up;
                    int hits = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.62f, p + Vector3.up * 1.2f, 0.27f, near, SolidMask,
                        QueryTriggerInteraction.Ignore);
                    free[i, j] = hits == 0;
                }
            }
            var seen = new int[nx, nz];
            var todo = new Queue<(int, int)>();
            var edge = new Dictionary<string, int>(); // what the last flood ran into
            int Flood(int a, int b, int mark, out float sx, out float sz)
            {
                edge.Clear();
                void Met(string what) => edge[what] = edge.TryGetValue(what, out int had) ? had + 1 : 1;
                int n = 0;
                double mx = 0, mz = 0;
                seen[a, b] = mark;
                todo.Enqueue((a, b));
                while (todo.Count > 0)
                {
                    var (i, j) = todo.Dequeue();
                    n++;
                    mx += i;
                    mz += j;
                    for (int k = 0; k < 4; k++)
                    {
                        int u = i + (k == 0 ? 1 : k == 1 ? -1 : 0), v = j + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (u < 0 || v < 0 || u >= nx || v >= nz || seen[u, v] == mark) continue;
                        // (nobody climbs more than half a metre per step)
                        float step = Mathf.Abs(h[u, v] - h[i, j]);
                        if (mark > 1 && !free[u, v])
                        {
                            var p = root.TransformPoint(new Vector3(x0 + u * Cell, h[u, v], z0 + v * Cell));
                            int hits = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.62f, p + Vector3.up * 1.2f, 0.27f, near, SolidMask,
                                QueryTriggerInteraction.Ignore);
                            if (hits > 0) Met(near[0].name + " in " + near[0].transform.parent?.name);
                        }
                        else if (mark > 1 && step > Cell * 1.25f) Met("a step");
                        if (seen[u, v] != 0 || !free[u, v] || step > Cell * 1.25f) continue;
                        seen[u, v] = mark;
                        todo.Enqueue((u, v));
                    }
                }
                sx = x0 + (float)(mx / n) * Cell;
                sz = z0 + (float)(mz / n) * Cell;
                return n;
            }
            int main = Flood((int)((0f - x0) / Cell), (int)((17f - z0) / Cell), 1, out _, out _), pockets = 0, tag = 1;
            yield return null;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (!free[i, j] || seen[i, j] != 0) continue;
                    int n = Flood(i, j, ++tag, out float sx, out float sz);
                    // (a strip between a wall and a fence is no place to get shut in: nobody fits in there but by climbing over)
                    bool wide = false;
                    for (int a = Mathf.Max(1, i - 80); a < Mathf.Min(nx - 1, i + 80) && !wide; a++)
                        for (int b = Mathf.Max(1, j - 80); b < Mathf.Min(nz - 1, j + 80) && !wide; b++)
                        {
                            wide = seen[a, b] == tag;
                            for (int k = 0; k < 9 && wide; k++) wide = seen[a - 1 + k % 3, b - 1 + k / 3] == tag;
                        }
                    if (!wide || n * Cell * Cell < 6f || Locations.InPark(sx, sz) || !Locations.InLimits(sx, sz)) continue;
                    // (not a room behind a counter, nor a ledge in the rocks)
                    var mid = root.TransformPoint(new Vector3(x0 + i * Cell, h[i, j] + 1.5f, z0 + j * Cell));
                    if (Physics.Raycast(mid, Vector3.up, 12f, SolidMask, QueryTriggerInteraction.Ignore)) continue;
                    Locations.GroundTint(sx, sz, out bool rock);
                    if (rock) continue;
                    pockets++;
                    if (pockets <= 25)
                        Log("  SHUT IN: " + (n * Cell * Cell).ToString("F1") + " m² round (" + sx.ToString("F1")
                            + ", " + sz.ToString("F1") + "), between: "
                            + string.Join(", ", edge.OrderByDescending(e => e.Value).Take(4).Select(e => e.Key + " x" + e.Value)));
                }
            // the map of it: green = reached, red = shut in, black = solid
            var tex = new Texture2D(nx, nz, TextureFormat.RGB24, false);
            var px = new Color32[nx * nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    px[j * nx + i] = seen[i, j] == 1 ? new Color32(120, 200, 120, 255) : seen[i, j] > 1 ? new Color32(230, 40, 40, 255)
                        : new Color32(20, 20, 30, 255);
            tex.SetPixels32(px);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Boot.ShotDir, "reach.png"), tex.EncodeToPNG());
            RoadCheck("NOBODY SHUT IN", pockets == 0 && main > 600000,
                (main * Cell * Cell).ToString("F0") + " m² to walk on, " + pockets + " pockets without a way out");
        }

        // ------------------------------------------------------------------ pictures
        static IEnumerator PlotViews()
        {
            var root = World.I.root;
            PlayerController.ViewOn = true;
            HUD.I.canvas.enabled = false;
            if (ViewModel.I != null) ViewModel.I.gameObject.SetActive(false);
            IEnumerator One(string name, Vector2 from, float up, Vector2 to, float upTo = 0.8f)
            {
                PlayerController.ViewPos = root.TransformPoint(new Vector3(from.x, Locations.LandY(from.x, from.y) + up, from.y));
                var at = root.TransformPoint(new Vector3(to.x, Locations.LandY(to.x, to.y) + upTo, to.y));
                PlayerController.ViewRot = Quaternion.LookRotation(at - PlayerController.ViewPos);
                yield return new WaitForSeconds(0.9f);
                yield return Boot.Shot(name);
            }
            // one place only, and what the ground is like there: -tf_spot fromX/fromZ/toX/toZ
            if (Boot.HasArg("spot"))
            {
                var at = System.Array.ConvertAll(Boot.Arg("spot").Split('/'), float.Parse);
                yield return One("spot", new Vector2(at[0], at[1]), 4f, new Vector2(at[2], at[3]));
                for (float u = 0; u <= 1.001f; u += 0.05f)
                {
                    float x = Mathf.Lerp(at[0], at[2], u), z = Mathf.Lerp(at[1], at[3], u), y = Locations.LandY(x, z);
                    var hits = Physics.RaycastAll(root.TransformPoint(new Vector3(x, y + 5f, z)), Vector3.down, 9f, SolidMask);
                    System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                    Log("  " + x.ToString("F2") + " " + z.ToString("F2") + ": planned " + y.ToString("F2") + ", built "
                        + string.Join(", ", hits.Select(k => k.collider.name + " "
                            + root.InverseTransformPoint(k.point).y.ToString("F2"))));
                }
                yield break;
            }
            yield return One("pl00_shop", new Vector2(-15f, 25f), 5f, new Vector2(2f, 6f));
            yield return One("pl01_shop_side", new Vector2(23f, 14.5f), 3f, new Vector2(6f, -4f));
            yield return One("pl02_park", new Vector2(-10f, 15f), 4f, new Vector2(2f, 34f));
            // houses: from the pavement in front, and over the back fence
            int shot = 3, take = 0;
            foreach (var g in Locations.Gardens)
            {
                bool house = g.lot.kind == 2;
                if (take++ % 13 != (house ? 4 : 7) && take % 13 != 1) continue;
                if (shot > 16) break;
                Vector2 c = g.r.c, f = g.r.f, s = g.r.R;
                float hx = g.r.hz;
                yield return One("pl" + shot.ToString("00") + (house ? "_house_front" : "_yard_front"),
                        c + f * (hx + 6.5f) + s * 7f, 2.6f, c + f * (hx - 2f));
                yield return One("pl" + shot.ToString("00") + "_back", c - f * (hx + 5f) + s * 6f, 4f, c - f * (hx - 3f));
                shot++;
            }
            // the gates beside a pond garden, our own sign in the fence, a garden gate from close up
            var pond = Locations.SiteLotTown(12);
            yield return One("pl17_pond", new Vector2(pond.xMin + 4f, pond.yMin - 7f), 5f, pond.center);
            yield return One("pl18_sign", new Vector2(3f, 19f), 2.2f, new Vector2(10f, 11f));
            var home = Locations.Gardens.First(g => g.lot.kind == 2);
            Vector2 hf = home.r.f, hc = home.r.P(0, home.r.hz);
            yield return One("pl19_gate", hc + hf * 3.2f + new Vector2(hf.y, -hf.x) * 2f, 1.7f, hc, 0.6f);
            foreach (int l in new[] { 1, 2, 4, 5, 6, 8, 9, 13 })
            {
                var r = Locations.SiteLotTown(l);
                bool north = Locations.SiteFrontNorth(l);
                Vector2 c = r.center, f = new Vector2(0, north ? 1 : -1);
                yield return One("pj" + l.ToString("00") + "_lot",
                    c + f * (r.height * 0.5f + 8f) + new Vector2(-13f, 0), 4.5f, c + f * (r.height * 0.5f - 6f));
            }
            HUD.I.canvas.enabled = true;
            if (ViewModel.I != null) ViewModel.I.gameObject.SetActive(true);
            PlayerController.ViewOn = false;
        }

        // ------------------------------------------------------------------ the van's way out
        static IEnumerator DriveOut()
        {
            int from = int.Parse(Boot.Arg("from", "0")), to = int.Parse(Boot.Arg("to", "18"));
            for (int loc = from; loc <= to; loc++)
            {
                if (loc > 0 && !Locations.IsDayJob(loc)) continue;
                if (loc > 0)
                {
                    yield return GoTo(loc);
                    if (World.I.locId != loc)
                    {
                        RoadCheck("OUT OF THE DRIVE " + loc, false, "never got to the job (still at " + World.I.locId + ")");
                        continue;
                    }
                }
                var w = World.I;
                yield return BoardVan();
                Vector3 p0 = w.root.InverseTransformPoint(w.vanPos);
                // full gas to the left until it looks at the street, then straight on (a parked neighbour doesn't: no traffic here)
                float road = loc == 0 ? 17f : Locations.SiteStreet(loc), heading = 99f, stuck = 0;
                Vector3 p = p0, last = p0;
                bool there = false;
                bool ahead = Mathf.Abs(Mathf.DeltaAngle(w.vanYaw - w.root.eulerAngles.y, 0)) < 20f;
                for (float t = 0; t < 14f && !there; t += Time.deltaTime)
                {
                    var vd = VanDrive.I;
                    heading = Mathf.DeltaAngle(vd.TestYaw - w.root.eulerAngles.y, 0);
                    p = w.root.InverseTransformPoint(vd.TestPos);
                    In.FakeMove = new Vector2(Mathf.Clamp(heading / 12f, -1f, 1f), vd.TestSpeed > 3.5f ? 0f : 0.6f);
                    there = p.z > road - 3.2f;
                    stuck = (p - last).magnitude < 0.2f * Time.deltaTime && t > 2f ? stuck + Time.deltaTime : 0;
                    last = p;
                    if (stuck > 2.5f) break;
                    yield return null;
                }
                In.FakeMove = Vector2.zero;
                In.FakeHold = Key.None;
                RoadCheck("OUT OF THE DRIVE " + loc, there, (loc == 0 ? "our shop" : Locations.Def(loc).name) + (ahead ? " (straight)" : "")
                    + ": from " + p0.ToString("F1") + " to " + p.ToString("F1") + ", street at " + road.ToString("F1") + ", heading "
                    + heading.ToString("F0") + "°");
                if (!there) yield return Boot.Shot("pd" + loc.ToString("00") + "_stuck");
                VanDrive.I.TestHopOut();
                yield return new WaitForSeconds(0.7f);
            }
        }
    }
}
