using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Do the streets join? (-tf_test roads; -tf_what net,scan,drive,sites,map,nodes picks parts, -tf_loc N
    /// looks at the town round a job.) Looks straight down on what is
    /// really drawn, every 12 cm of every street: no hole, no grass or kerb on the asphalt, no step, no open edge; every lane and
    /// every turn can be reached and driven; every lot has a way in. Pictures: a map of the whole town from above (map.png),
    /// every junction (nodes) and every way in (sites): ROADS OK / FAIL.</summary>
    public static partial class TestBot
    {
        public static IEnumerator RoadsTest()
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
            World.I.S_Meta();
            SetSky(12.5f, Sky.Sunny);
            yield return new WaitForSeconds(1f);
            HUD.CloseAllPopups();
            // (-tf_loc N: the same town, built round a job)
            int loc = int.Parse(Boot.Arg("loc", "0"));
            if (loc > 0)
            {
                Meta.I.xp = 20000;
                Meta.I.board.Insert(0, Jobs.Make(loc, new System.Random(5), Meta.I.Level));
                World.I.S_Meta();
                Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Travel).I(1));
                for (float t = 0; t < 20f && World.I.locId != loc; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(2.5f);
                HUD.CloseAllPopups();
                RoadCheck("AT THE JOB", World.I.locId == loc && World.I.info.townFrame != null, Locations.Def(loc).name);
            }
            string what = Boot.Arg("what", loc > 0 ? "net,scan,drive" : "net,scan,drive,sites,map,nodes");
            var net = World.I.info.roads;
            if (what.Contains("net")) NetCheck(net);
            if (what.Contains("scan")) yield return new RoadScan(World.I.root, net).Run();
            if (what.Contains("drive")) yield return LaneCheck(net);
            if (Boot.Arg("at", "") != "") yield return LookAt();
            if (what.Contains("map") || what.Contains("nodes") || what.Contains("sites")) yield return FromAbove(net, what);
            DayTime.ForceHour = -1;
            DayTime.ForceSky = -1;
            yield return Finish(roadBad ? "ROADS FAIL" : "ROADS OK");
        }

        // ------------------------------------------------------------------ the network itself
        static void NetCheck(RoadNet net)
        {
            // every junction from every other
            var seen = new HashSet<int> { 0 };
            var todo = new Queue<int>();
            todo.Enqueue(0);
            while (todo.Count > 0)
            {
                int n = todo.Dequeue();
                foreach (var ei in net.nodes[n].edges)
                {
                    var e = net.edges[ei];
                    int o = e.a == n ? e.b : e.a;
                    if (seen.Add(o)) todo.Enqueue(o);
                }
            }
            RoadCheck("CONNECTED", seen.Count == net.nodes.Count, seen.Count + " of " + net.nodes.Count + " junctions, "
                + net.edges.Count + " streets");
            int dead = 0;
            foreach (var n in net.nodes) if (n.edges.Count < 2 && !n.End) dead++; // (a circle to turn round in is none)
            RoadCheck("NO DEAD ENDS", dead == 0, dead + "");
            // every way over every junction: from the end of one lane to the start of the next, without a jump or a kink
            int turns = 0;
            float gap = 0, kink = 0, step = 0;
            for (int ni = 0; ni < net.nodes.Count; ni++)
                foreach (var a in net.nodes[ni].edges) foreach (var b in net.nodes[ni].edges)
                {
                    if (a == b) continue;
                    bool af = net.edges[a].b == ni, bf = net.edges[b].a == ni;
                    var la = net.Lane(a, af);
                    var lb = net.Lane(b, bf);
                    var t = net.Turn(ni, a, af, b, bf);
                    turns++;
                    gap = Mathf.Max(gap, Vector3.Distance(la.At(la.len, out _), t.At(0, out _)),
                        Vector3.Distance(lb.At(0, out _), t.At(t.len, out _)));
                    for (float s = 0.5f; s < t.len; s += 0.5f)
                    {
                        var p = t.At(s - 0.5f, out var d0);
                        var q = t.At(s, out var d1);
                        step = Mathf.Max(step, Mathf.Abs(q.y - p.y));
                        if (net.nodes[ni].round <= 0) kink = Mathf.Max(kink, Vector3.Angle(d0, d1));
                    }
                }
            RoadCheck("TURNS JOIN", gap < 0.01f && step < 0.12f && kink < 40f,
                turns + " ways over junctions, gap " + gap.ToString("F3") + " m, step "
                + step.ToString("F2") + " m, bend " + kink.ToString("F0") + "° per half metre");
        }

        // ------------------------------------------------------------------ what is drawn there, from straight above
        sealed class RoadScan
        {
            const float Px = 0.12f, Reach = RoadNet.Clear + 1.2f;
            readonly Transform root;
            readonly RoadNet net;
            readonly Transform frame; // the town's own space, when a job is loaded in the middle of it
            readonly int w, h;
            readonly float x0, z0;
            readonly float[] dist, want, top;
            /// <summary>The street here is a country road (no sidewalk).</summary>
            readonly bool[] verge;
            readonly byte[] kind;
            readonly short[] from;
            readonly List<string> names = new List<string>();
            readonly bool[] near;
            readonly int cw;
            const int Cell = 40;
            // what an eye from above sees there
            const byte None = 0, Asphalt = 1, Walk = 2, Land = 3, Other = 4;

            public RoadScan(Transform root, RoadNet net)
            {
                this.root = root;
                this.net = net;
                frame = World.I.locId == 0 ? null : World.I.info.townFrame;
                var a = Vector2.one * 9999f;
                var b = -a;
                foreach (var e in net.edges) { a = Vector2.Min(a, e.min); b = Vector2.Max(b, e.max); }
                x0 = a.x - 20f;
                z0 = a.y - 20f;
                w = Mathf.CeilToInt((b.x + 20f - x0) / Px);
                h = Mathf.CeilToInt((b.y + 20f - z0) / Px);
                verge = new bool[w * h];
                dist = new float[w * h];
                want = new float[w * h];
                top = new float[w * h];
                kind = new byte[w * h];
                from = new short[w * h];
                cw = w / Cell + 1;
                near = new bool[cw * (h / Cell + 1)];
            }

            Vector2 At(int i) => new Vector2(x0 + (i % w + 0.5f) * Px, z0 + (i / w + 0.5f) * Px);

            /// <summary>How far every point is from the middle of the nearest street, and how high that street is there.</summary>
            void Measure()
            {
                for (int i = 0; i < dist.Length; i++) { dist[i] = 99f; top[i] = -999f; }
                foreach (var e in net.edges)
                    for (int k = 0; k + 1 < e.pts.Length; k++)
                    {
                        Vector3 a = e.pts[k], b = e.pts[k + 1];
                        Vector2 p = new Vector2(a.x, a.z), d = new Vector2(b.x, b.z) - p;
                        float l2 = Mathf.Max(1e-6f, d.sqrMagnitude);
                        int i0 = Mathf.Max(0, (int)((Mathf.Min(a.x, b.x) - Reach - x0) / Px)), i1 = Mathf.Min(w - 1,
                            (int)((Mathf.Max(a.x, b.x) + Reach - x0) / Px));
                        int j0 = Mathf.Max(0, (int)((Mathf.Min(a.z, b.z) - Reach - z0) / Px)), j1 = Mathf.Min(h - 1,
                            (int)((Mathf.Max(a.z, b.z) + Reach - z0) / Px));
                        for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                        {
                            int n = j * w + i;
                            var q = At(n) - p;
                            float t = Mathf.Clamp01(Vector2.Dot(q, d) / l2), m = (q - d * t).magnitude;
                            if (m >= dist[n] || m > Reach) continue;
                            dist[n] = m;
                            want[n] = Mathf.Lerp(a.y, b.y, t);
                            verge[n] = e.country;
                        }
                    }
                // (the ring of a roundabout is street as well)
                foreach (var nd in net.nodes)
                {
                    if (nd.round <= 0) continue;
                    float r = nd.round + RoadNet.Walk + 1.2f;
                    for (int j = (int)((nd.p.z - r - z0) / Px); j <= (nd.p.z + r - z0) / Px; j++)
                        for (int i = (int)((nd.p.x - r - x0) / Px); i <= (nd.p.x + r - x0) / Px; i++)
                        {
                            int n = j * w + i;
                            float m = (At(n) - new Vector2(nd.p.x, nd.p.z)).magnitude;
                            if (m > r) continue;
                            // (the island isn't)
                            dist[n] = m < 5.5f ? 99f : Mathf.Min(dist[n], Mathf.Max(0f, m - nd.round + RoadNet.Half));
                            want[n] = nd.p.y;
                        }
                }
                for (int i = 0; i < dist.Length; i++) if (dist[i] < 90f) near[i / w / Cell * cw + i % w / Cell] = true;
            }

            bool Near(Bounds b)
            {
                int i0 = Mathf.Max(0, (int)((b.min.x - x0) / Px) / Cell), i1 = Mathf.Min(cw - 1, (int)((b.max.x - x0) / Px) / Cell);
                int j0 = Mathf.Max(0, (int)((b.min.z - z0) / Px) / Cell);
                int j1 = Mathf.Min(near.Length / cw - 1, (int)((b.max.z - z0) / Px) / Cell);
                for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) if (near[j * cw + i]) return true;
                return false;
            }

            static bool Is(Color32 c, Color32 o, int tol = 14)
                => Mathf.Abs(c.r - o.r) < tol && Mathf.Abs(c.g - o.g) < tol && Mathf.Abs(c.b - o.b) < tol;

            void Draw(MeshFilter mf, Color32 asphalt, Color32 line)
            {
                var m = mf.sharedMesh;
                var v = m.vertices;
                var c = m.colors32;
                var t = m.triangles;
                var f = Matrix4x4.TRS(root.position, root.rotation, root.lossyScale).inverse * mf.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length; i++) v[i] = f.MultiplyPoint3x4(v[i]);
                bool street = mf.name.StartsWith("Streets"), land = mf.name.StartsWith("LandTown");
                short id = -1;
                for (int k = 0; k < t.Length; k += 3)
                {
                    Vector3 a = v[t[k]], b = v[t[k + 1]], q = v[t[k + 2]];
                    float area = (b.x - a.x) * (q.z - a.z) - (b.z - a.z) * (q.x - a.x);
                    if (area > -1e-7f) continue; // (seen from above front faces turn clockwise)
                    int i0 = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(a.x, Mathf.Min(b.x, q.x)) - x0) / Px - 0.5f)),
                        i1 = Mathf.Min(w - 1, Mathf.FloorToInt((Mathf.Max(a.x, Mathf.Max(b.x, q.x)) - x0) / Px - 0.5f));
                    int j0 = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(a.z, Mathf.Min(b.z, q.z)) - z0) / Px - 0.5f)),
                        j1 = Mathf.Min(h - 1, Mathf.FloorToInt((Mathf.Max(a.z, Mathf.Max(b.z, q.z)) - z0) / Px - 0.5f));
                    for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                    {
                        int n = j * w + i;
                        if (dist[n] > 90f) continue;
                        float x = x0 + (i + 0.5f) * Px, z = z0 + (j + 0.5f) * Px;
                        float u = ((x - a.x) * (q.z - a.z) - (z - a.z) * (q.x - a.x)) / area,
                            s = ((b.x - a.x) * (z - a.z) - (b.z - a.z) * (x - a.x)) / area;
                        if (u < -1e-4f || s < -1e-4f || u + s > 1.0002f) continue;
                        float y = a.y + (b.y - a.y) * u + (q.y - a.y) * s;
                        if (y <= top[n] || y > want[n] + 0.5f || y < want[n] - 1.5f) continue;
                        top[n] = y;
                        if (street)
                        {
                            var cl = c[t[k]];
                            kind[n] = Is(cl, asphalt) || Is(cl, line, 6) ? Asphalt : Walk;
                        }
                        else kind[n] = land ? Land : Other;
                        if (id < 0)
                        {
                            string nm = mf.name + (mf.transform.parent != null ? " in " + mf.transform.parent.name : "");
                            id = (short)names.IndexOf(nm);
                            if (id < 0) { id = (short)names.Count; names.Add(nm); }
                        }
                        from[n] = id;
                    }
                }
            }

            /// <summary>Points that aren't as they should be, gathered into spots of 3 m, the biggest first.</summary>
            void Report(string name, System.Func<int, bool> bad, int allow)
            {
                var spots = new Dictionary<int, (int n, int at, float lo, float hi)>();
                int all = 0;
                for (int i = 0; i < dist.Length; i++)
                {
                    if (dist[i] > 90f || !bad(i)) continue;
                    all++;
                    int key = i / w / 25 * 10000 + i % w / 25;
                    float dy = top[i] - want[i];
                    spots[key] = spots.TryGetValue(key, out var s) ? (s.n + 1, s.at, Mathf.Min(s.lo, dy), Mathf.Max(s.hi, dy))
                        : (1, i, dy, dy);
                }
                var l = new List<(int n, int at, float lo, float hi)>(spots.Values);
                l.RemoveAll(s => s.n <= allow);
                l.Sort((a, b) => b.n.CompareTo(a.n));
                RoadCheck(name, l.Count == 0, l.Count + " spots, " + (all * Px * Px).ToString("F2") + " m²");
                for (int i = 0; i < l.Count && i < 40; i++)
                {
                    var p = At(l[i].at);
                    Log("   " + name + " at (" + p.x.ToString("F1") + ", " + p.y.ToString("F1") + ") "
                        + (l[i].n * Px * Px).ToString("F2") + " m², "
                        + dist[l[i].at].ToString("F2") + " m from the middle, height "
                        + l[i].lo.ToString("F2") + ".." + l[i].hi.ToString("F2") + ", "
                        + (kind[l[i].at] == None ? "nothing" : names[from[l[i].at]]));
                }
            }

            public IEnumerator Run()
            {
                Measure();
                yield return null;
                Color32 asphalt = new Color32(0x5a, 0x5a, 0x64, 255), line = new Color32(0xf0, 0xf0, 0xe0, 255);
                int n = 0, tooBig = 0;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
                {
                    var r = mf.GetComponent<MeshRenderer>();
                    if (r == null || !r.enabled || mf.sharedMesh == null) continue;
                    if (mf.name == "Beacon" || mf.GetComponentInParent<TownView>() != null
                        || mf.GetComponentInParent<Rigidbody>() != null) continue;
                    var b = r.bounds;
                    var lb = new Bounds(root.InverseTransformPoint(b.center), b.size);
                    if (!Near(lb)) continue;
                    if (!mf.sharedMesh.isReadable) { tooBig++; continue; }
                    Draw(mf, asphalt, line);
                    if (++n % 60 == 0) yield return null;
                }
                Log("scanned " + n + " meshes (" + tooBig + " unreadable), " + w + " x " + h + " points");
                const float H = RoadNet.Half, C = RoadNet.Clear;
                Report("NO HOLES", i => dist[i] < C - 0.05f && kind[i] == None, 2);
                Report("ASPHALT", i => dist[i] < H - 0.08f && kind[i] != Asphalt && kind[i] != None, 2);
                // (a country road has gravel and grass beside it)
                Report("SIDEWALK", i => !verge[i] && dist[i] > H + 0.1f && dist[i] < C - 0.1f && kind[i] == Land, 2);
                Report("HEIGHT", i => dist[i] < H - 0.08f && kind[i] == Asphalt && Mathf.Abs(top[i] - want[i]) > 0.05f, 2);
                // (against the slope on both sides of the point: a fold in a climbing bend is no step)
                Report("NO STEPS", i =>
                {
                    if (dist[i] > H - 0.2f || kind[i] != Asphalt) return false;
                    foreach (int o in new[] { 1, w })
                        if (i >= o && i + o < kind.Length && dist[i + o] < H && dist[i - o] < H && kind[i + o] == Asphalt
                        && kind[i - o] == Asphalt
                            && Mathf.Abs(top[i + o] + top[i - o] - 2f * top[i]) > 0.032f) return true;
                    return false;
                }, 2);
                // (right behind the sidewalk is ground, or the coping of a wall that holds the street up)
                Report("EDGE", i => dist[i] > C + 0.06f && dist[i] < C + 0.21f && (kind[i] == None || top[i] < want[i] - 0.45f), 4);
                Ways();
                Picture();
            }

            /// <summary>From every street into every lot: the driveway starts right at the sidewalk, on the same level, the kerb in front
            /// of
            /// it is lowered, and the van of a job stands on it.</summary>
            void Ways()
            {
                var l = Locations.WaysIn();
                int bad = 0;
                foreach (var way in l)
                {
                    var wy = way;
                    if (frame != null)
                    {
                        var q = root.InverseTransformPoint(frame.TransformPoint(new Vector3(wy.at.x, 0, wy.at.y)));
                        wy.at = new Vector2(q.x, q.z);
                    }
                    // the street it leads to, and the way there
                    float best = 1e9f;
                    Vector3 on = default, dir = default;
                    foreach (var e in net.edges) for (float s = 0; s < e.len; s += 0.25f)
                    {
                        var p = RoadNet.At(e.pts, e.cum, s, out var d);
                        float m = new Vector2(p.x - wy.at.x, p.z - wy.at.y).sqrMagnitude;
                        if (m < best) { best = m; on = p; dir = d; }
                    }
                    dir.y = 0;
                    dir.Normalize();
                    var outw = new Vector3(wy.at.x - on.x, 0, wy.at.y - on.z).normalized;
                    int kerb = 0, gap = 0, step = 0, all = 0;
                    string what = "";
                    for (float a = -wy.half + 0.35f; a <= wy.half - 0.35f; a += Px)
                        for (float o = RoadNet.Half + 0.05f; o < RoadNet.Clear + 1f; o += Px)
                        {
                            var p = on + dir * a + outw * o;
                            int n = (int)((p.z - z0) / Px) * w + (int)((p.x - x0) / Px);
                            if (dist[n] > 90f) continue;
                            all++;
                            float up = top[n] - want[n];
                            string by = kind[n] == None ? "nothing" : names[from[n]];
                            if (o < RoadNet.Clear - 0.1f) { if (up > 0.045f) { kerb++; what = by; } }
                            else if (kind[n] == None || Mathf.Abs(up) > 0.06f) { step++; what = by; }
                            else if (o > RoadNet.Clear + 0.08f && (kind[n] == Land || by.StartsWith("Ground") || by.StartsWith("Lawn")))
                            {
                                gap++;
                                what = by;
                            }
                        }
                    string more = "";
                    if (frame == null && wy.loc > 0 && Locations.SiteVan(wy.loc, out var van, out _))
                    {
                        float off = Mathf.Abs(Vector3.Dot(new Vector3(van.x - wy.at.x, 0, van.z - wy.at.y), dir));
                        more = ", the van " + off.ToString("F1") + " m beside it";
                        // (the drive lies ahead of the van, where it swings out: `plots -tf_what drive` tries it)
                        if (off > Locations.DriveAhead + 0.4f) bad++;
                    }
                    // (a few points of something that stands or grows there are fine)
                    if (kerb + gap + step > all / 60 || all < 20) bad++;
                    Log("   way in: " + wy.name + " at (" + wy.at.x.ToString("F1") + ", " + wy.at.y.ToString("F1") + "), "
                        + (wy.half * 2f).ToString("F1")
                        + " m wide, " + all + " points, kerb " + kerb + ", lawn " + gap + ", steps " + step
                        + (what != "" ? " (" + what + ")" : "") + more);
                }
                RoadCheck("WAYS IN", bad == 0 && l.Count == 23, l.Count + " ways in, " + bad + " not right");
            }

            /// <summary>roads_scan.png: asphalt grey, sidewalk light, ground green, the rest blue, holes red.</summary>
            void Picture()
            {
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                var px = new Color32[w * h];
                Color32[] cs = { new Color32(255, 0, 0, 255), new Color32(90, 90, 100, 255), new Color32(210, 205, 195, 255),
                    new Color32(110, 180, 90, 255), new Color32(60, 120, 230, 255) };
                for (int i = 0; i < px.Length; i++) px[i] = dist[i] > 90f ? new Color32(25, 30, 35, 255) : cs[kind[i]];
                tex.SetPixels32(px);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Boot.ShotDir, "roads_scan.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }

        // ------------------------------------------------------------------ the van on every lane
        static IEnumerator LaneCheck(RoadNet net)
        {
            var root = World.I.root;
            var hits = new Collider[32];
            int mask = Layers.M(Layers.Default, Layers.Glass, Layers.Interact, Layers.PlayerBlock);
            var found = new Dictionary<string, string>();
            int n = 0;
            void Go(RoadNet.Path p, string name)
            {
                for (float s = 0; s < p.len; s += 1f)
                {
                    var at = p.At(s, out var d);
                    n++;
                    var q = root.rotation * Quaternion.LookRotation(d);
                    var c = root.TransformPoint(at) + q * new Vector3(0, 1.2f, 0);
                    int k = Physics.OverlapBoxNonAlloc(c, new Vector3(1.0f, 0.9f, 1.2f), hits, q, mask, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < k; i++)
                    {
                        var h = hits[i];
                        if (h.GetComponent<GroundMark>() != null || h.GetComponentInParent<Rigidbody>() != null
                            || h.GetComponentInParent<TownView>() != null) continue;
                        var b = root.InverseTransformPoint(h.bounds.center);
                        found[h.name + " " + b.ToString("F1")] = name + " at " + at.ToString("F1")
                            + ", size " + h.bounds.size.ToString("F1");
                    }
                }
            }
            for (int ei = 0; ei < net.edges.Count; ei++)
            {
                Go(net.Lane(ei, true), "street " + ei);
                Go(net.Lane(ei, false), "street " + ei + " back");
            }
            for (int ni = 0; ni < net.nodes.Count; ni++)
                foreach (var a in net.nodes[ni].edges) foreach (var b in net.nodes[ni].edges)
                    if (a != b) Go(net.Turn(ni, a, net.edges[a].b == ni, b, net.edges[b].a == ni), "junction " + ni);
            yield return null;
            RoadCheck("NOTHING IN THE WAY", found.Count == 0, found.Count + " things on " + n + " m of lanes");
            foreach (var kv in found) Log("   " + kv.Key + " on " + kv.Value);
        }

        /// <summary>-tf_at "x,z;x,z": these places from four sides (at_0 ...); the first number may not be negative (it would read as
        /// the next argument).</summary>
        static IEnumerator LookAt()
        {
            var sheet = new Sheet("at", 4, 4, 960, 600);
            PlayerController.ViewOn = true;
            foreach (var one in Boot.Arg("at", "").Split(';'))
            {
                var n = one.Split(',');
                float x = float.Parse(n[0]), z = float.Parse(n[1]);
                var p = new Vector3(x, Locations.LandY(x, z), z);
                Log("   at " + one + ": " + Locations.WhyHigh(x, z));
                PlayerController.ViewPos = World.I.root.TransformPoint(p + Vector3.up * 3f);
                yield return new WaitForSeconds(0.5f);
                for (int k = 0; k < 4; k++)
                {
                    var d = Quaternion.Euler(0, 35f + k * 90f, 0) * Vector3.forward * 13f;
                    var e = p + d;
                    e.y = Mathf.Max(p.y, Locations.LandY(e.x, e.z)) + 4f;
                    sheet.Add(World.I.root.TransformPoint(e), World.I.root.TransformPoint(p), 62f);
                }
            }
            sheet.Flush();
            PlayerController.ViewOn = false;
        }

        // ------------------------------------------------------------------ pictures from straight above
        static IEnumerator FromAbove(RoadNet net, string what)
        {
            var root = World.I.root;
            var cam = PlayerController.Cam;
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline
                    as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            float sd = urp != null ? urp.shadowDistance : 0;
            var cd = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (urp != null) urp.shadowDistance = 160f;
            Sight.On = false;
            PlayerController.ViewOn = true;
            PlayerController.ViewPos = root.TransformPoint(new Vector3(35f, 90f, 0));
            PlayerController.ViewRot = Quaternion.Euler(90f, 0, 0);
            yield return new WaitForSeconds(1f);
            // one square seen from straight above, north up, into a picture
            var one = new Dictionary<int, Texture2D>();
            void Snap(int size, Vector3 c, float metres)
            {
                if (!one.ContainsKey(size)) one[size] = new Texture2D(size, size, TextureFormat.RGBAHalf, false, true);
                var rt = RenderTexture.GetTemporary(size, size, 32, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear, 4);
                var t = cam.transform;
                Vector3 p0 = t.position;
                var q0 = t.rotation;
                float n0 = cam.nearClipPlane, f0 = cam.farClipPlane;
                var target = cam.targetTexture;
                cam.orthographic = true;
                cam.orthographicSize = metres * 0.5f;
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 150f;
                t.SetPositionAndRotation(root.TransformPoint(new Vector3(c.x, c.y + 60f, c.z)),
                    root.rotation * Quaternion.Euler(90f, 0, 0));
                cam.targetTexture = rt;
                // no vignette on every square, no mist from up here
                bool post = cd.renderPostProcessing;
                cd.renderPostProcessing = false;
                var mist = Shader.GetGlobalVector("_TF_FogCol");
                Shader.SetGlobalVector("_TF_FogCol", new Vector4(mist.x, mist.y, mist.z, 0));
                cam.Render();
                cd.renderPostProcessing = post;
                Shader.SetGlobalVector("_TF_FogCol", mist);
                cam.targetTexture = target;
                cam.orthographic = false;
                cam.nearClipPlane = n0;
                cam.farClipPlane = f0;
                if (target == null) cam.ResetAspect();
                t.SetPositionAndRotation(p0, q0);
                var a = RenderTexture.active;
                RenderTexture.active = rt;
                one[size].ReadPixels(new Rect(0, 0, size, size), 0, 0, false);
                RenderTexture.active = a;
                RenderTexture.ReleaseTemporary(rt);
            }
            void Look(Texture2D into, int px, int py, int size, Vector3 c, float metres)
            {
                Snap(size, c, metres);
                // from above everything is in full sun: a little less light than for somebody in the street
                var p = one[size].GetPixels();
                for (int i = 0; i < p.Length; i++) p[i] = (p[i] * 0.56f).gamma;
                into.SetPixels(px, py, size, size, p);
            }
            void Keep(Texture2D tex, string name)
            {
                tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Boot.ShotDir, name),
                    name.EndsWith("png") ? tex.EncodeToPNG() : tex.EncodeToJPG(92));
                Object.Destroy(tex);
            }
            if (what.Contains("map"))
            {
                // the whole town, 4 points to the metre, in squares of 64 m
                const int M = 64, S = 256, NX = 15, NZ = 14;
                var tex = new Texture2D(NX * S, NZ * S, TextureFormat.RGB24, false);
                for (int j = 0; j < NZ; j++)
                {
                    for (int i = 0; i < NX; i++)
                    {
                        var c = new Vector3(-480f + (i + 0.5f) * M, 0, -448f + (j + 0.5f) * M);
                        c.y = Locations.LandY(c.x, Mathf.Max(c.z, -340f));
                        Look(tex, i * S, j * S, S, c, M);
                    }
                    yield return null;
                }
                Keep(tex, "map.png");
                Log("map from (-480, -448), 64 m squares, 4 points a metre");
            }
            if (what.Contains("nodes"))
            {
                const int S = 600, N = 4;
                var tex = new Texture2D(N * S, N * S, TextureFormat.RGB24, false);
                int k = 0, page = 0;
                for (int ni = 0; ni < net.nodes.Count; ni++)
                {
                    Look(tex, k % N * S, (N - 1 - k / N) * S, S, net.nodes[ni].p, net.nodes[ni].round > 0 ? 40f : 30f);
                    Log("junction " + ni + " = nodes_" + page + " row " + k / N + " column " + k % N + " at " + net.nodes[ni].p);
                    if (++k == N * N || ni == net.nodes.Count - 1)
                    {
                        Keep(tex, "nodes_" + page++ + ".jpg");
                        tex = new Texture2D(N * S, N * S, TextureFormat.RGB24, false);
                        k = 0;
                    }
                }
                yield return null;
            }
            if (what.Contains("sites"))
            {
                var spots = new List<(string n, Vector3 p)>
                    { ("shop", World.I.info.van), ("reef", new Vector3(46f, 0, 12f)), ("mart", new Vector3(47f, 0, 28f)),
                    ("glass", new Vector3(146f, 0, 9f)), ("sparky", new Vector3(-86f, 0, 24f)), ("gas", new Vector3(146f, 0, 28f)) };
                foreach (int l in Locations.SiteLocs()) if (Locations.SiteVan(l, out var sp, out _)) spots.Add(("site " + l, sp));
                const int S = 600, N = 5;
                var tex = new Texture2D(N * S, N * S, TextureFormat.RGB24, false);
                for (int k = 0; k < spots.Count && k < N * N; k++)
                {
                    Look(tex, k % N * S, (N - 1 - k / N) * S, S, spots[k].p, 34f);
                    Log("way in " + spots[k].n + " = sites row " + k / N + " column " + k % N + " at " + spots[k].p);
                }
                Keep(tex, "sites.jpg");
            }
            if (urp != null) urp.shadowDistance = sd;
            Sight.On = true;
            PlayerController.ViewOn = false;
        }
    }
}
