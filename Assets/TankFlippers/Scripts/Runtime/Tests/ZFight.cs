using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Finds z-fighting (-tf_test zfight): triangles of different colours that lie on top of each other in the same plane
    /// and face the same way. -tf_from -tf_to = which places (0 = the shop with the town, then every job), -tf_what props =
    /// every prop model, tool and vehicle on its own. Prints the worst overlaps with their object names, how much of each can be seen
    /// (the rest is inside or behind something) and "ZFIGHT n" = the pairs in sight.</summary>
    public static class ZFight
    {
        struct Tri
        {
            public Vector3 a, b, c, n;
            public float d;
            public Color32 col;
            public int obj;
            public float area, back;
        }

        class Hit
        {
            public string key;
            public float area, big;
            public int n;
            public Vector3 at;
            public string cols;
            public float open; // the part of the area that can be seen at all
            public readonly List<Spot> spots = new List<Spot>();
        }

        struct Spot
        {
            public Vector3 p, n;
            public float area;
            public string cols;
        }

        static readonly List<Tri> tris = new List<Tri>();
        static readonly List<string> names = new List<string>();
        const float Gap = 0.00025f; // closer than this = the depth buffer (or the float maths) can't tell them apart

        static string PathOf(Transform t, int up = 2)
        {
            string s = t.name;
            for (int i = 0; i < up && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        static void AddMesh(Mesh m, Matrix4x4 mat, string name, Color32 tint, float back = 0)
        {
            if (m == null || !m.isReadable) return;
            var v = m.vertices;
            var col = m.colors32;
            var t = m.triangles;
            int obj = names.Count;
            names.Add(name);
            var w = new Vector3[v.Length];
            float low = float.MaxValue;
            for (int i = 0; i < v.Length; i++) { w[i] = mat.MultiplyPoint3x4(v[i]); low = Mathf.Min(low, w[i].y); }
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = w[t[i]], b = w[t[i + 1]], c = w[t[i + 2]];
                // smaller than 1 cm²
                var n = Vector3.Cross(b - a, c - a);
                float l = n.magnitude;
                if (l < 0.0002f) continue;
                // the underside it stands on
                n /= l;
                if (n.y < -0.99f && a.y < low + 0.03f) continue;
                Color32 k = tint;
                if (col.Length > 0)
                {
                    var q = col[t[i]];
                    k = new Color32((byte)(q.r * tint.r / 255), (byte)(q.g * tint.g / 255), (byte)(q.b * tint.b / 255), 255);
                }
                tris.Add(new Tri { a = a, b = b, c = c, n = n, d = Vector3.Dot(n, a), col = k, obj = obj, area = l * 0.5f, back = back });
            }
        }

        static bool In(Vector3 p, Tri t)
        {
            const float e = -1e-7f;
            return Vector3.Dot(Vector3.Cross(t.b - t.a, p - t.a), t.n) > -e && Vector3.Dot(Vector3.Cross(t.c - t.b, p - t.b), t.n) > -e
                && Vector3.Dot(Vector3.Cross(t.a - t.c, p - t.c), t.n) > -e;
        }

        static List<Hit> Scan()
        {
            // buckets by direction and plane distance
            var buckets = new Dictionary<long, List<int>>();
            long Key(Vector3 n, float d, int o) =>
                ((long)Mathf.RoundToInt(n.x * 50) + 60) * 7919L * 7919L * 101L + ((long)Mathf.RoundToInt(n.y * 50) + 60) * 7919L * 7919L
                    + ((long)Mathf.RoundToInt(n.z * 50) + 60) * 400009L * 13L + (Mathf.FloorToInt(d / 0.001f) + o);
            for (int i = 0; i < tris.Count; i++)
            {
                long k = Key(tris[i].n, tris[i].d, 0);
                if (!buckets.TryGetValue(k, out var l)) buckets[k] = l = new List<int>();
                l.Add(i);
            }
            var hits = new Dictionary<string, Hit>();
            void Pair(Tri A, Tri B)
            {
                if (Mathf.Abs(A.d - B.d) > Gap || Vector3.Dot(A.n, B.n) < 0.9995f) return;
                int dc = Mathf.Abs(A.col.r - B.col.r) + Mathf.Abs(A.col.g - B.col.g) + Mathf.Abs(A.col.b - B.col.b);
                if (dc < 12 || A.back != B.back) return; // same colour: nobody can see it; other depth rank: settled
                if (A.area > B.area)
                {
                    var s = A;
                    A = B;
                    B = s;
                }
                // bounds first
                if (Mathf.Max(A.a.x, Mathf.Max(A.b.x, A.c.x)) < Mathf.Min(B.a.x, Mathf.Min(B.b.x, B.c.x)) - 1e-4f
                    || Mathf.Min(A.a.x, Mathf.Min(A.b.x, A.c.x)) > Mathf.Max(B.a.x, Mathf.Max(B.b.x, B.c.x)) + 1e-4f)
                    return;
                if (Mathf.Max(A.a.y, Mathf.Max(A.b.y, A.c.y)) < Mathf.Min(B.a.y, Mathf.Min(B.b.y, B.c.y)) - 1e-4f
                    || Mathf.Min(A.a.y, Mathf.Min(A.b.y, A.c.y)) > Mathf.Max(B.a.y, Mathf.Max(B.b.y, B.c.y)) + 1e-4f)
                    return;
                if (Mathf.Max(A.a.z, Mathf.Max(A.b.z, A.c.z)) < Mathf.Min(B.a.z, Mathf.Min(B.b.z, B.c.z)) - 1e-4f
                    || Mathf.Min(A.a.z, Mathf.Min(A.b.z, A.c.z)) > Mathf.Max(B.a.z, Mathf.Max(B.b.z, B.c.z)) + 1e-4f)
                    return;
                int inside = 0;
                const int N = 5;
                int total = 0;
                var at = A.a;
                for (int i = 0; i < N; i++) for (int j = 0; j < N - i; j++)
                    {
                        float u = (i + 0.33f) / N, v = (j + 0.33f) / N;
                        if (u + v >= 1f) continue;
                        total++;
                        var p = A.a + (A.b - A.a) * u + (A.c - A.a) * v;
                        if (In(p, B)) { inside++; at = p; }
                    }
                if (inside == 0) return;
                float ar = A.area * inside / total;
                if (ar < 0.00004f) return;
                string na = names[A.obj], nb = names[B.obj];
                if (string.CompareOrdinal(na, nb) > 0)
                {
                    var s = na;
                    na = nb;
                    nb = s;
                }
                string key = na == nb ? na : na + "  <>  " + nb;
                if (!hits.TryGetValue(key, out var h))
                    hits[key] = h = new Hit
                        { key = key, cols = "#" + ColorUtility.ToHtmlStringRGB(A.col) + "/#" + ColorUtility.ToHtmlStringRGB(B.col) };
                if (ar > h.big)
                {
                    h.big = ar;
                    h.at = at;
                }
                h.area += ar;
                h.n++;
                h.spots.Add(new Spot { p = at, n = A.n, area = ar,
                    cols = ColorUtility.ToHtmlStringRGB(A.col) + "/" + ColorUtility.ToHtmlStringRGB(B.col) });
            }
            foreach (var kv in buckets)
            {
                var l = kv.Value;
                if (l.Count > 9000)
                {
                    Debug.Log("[TFTest] skipped a plane with " + l.Count + " triangles: " + names[tris[l[0]].obj]);
                    continue;
                }
                for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++) Pair(tris[l[i]], tris[l[j]]);
                if (buckets.TryGetValue(kv.Key + 1, out var up)) foreach (var i in l)
                    foreach (var j in up) Pair(tris[i], tris[j]);
            }
            var r = new List<Hit>(hits.Values);
            Look(r);
            r.Sort((x, y) => y.open != x.open ? y.open.CompareTo(x.open) : y.area.CompareTo(x.area));
            return r;
        }

        const float Free = 0.5f; // a place is seen when one of nine directions out of the face is clear this far

        /// <summary>Works out how much of each overlap can be seen: the bottom of a closed tub on its shelf flickers for nobody.</summary>
        static void Look(List<Hit> hits)
        {
            var at = new List<Spot>();
            foreach (var h in hits) at.AddRange(h.spots);
            if (at.Count == 0) return;
            var near = new List<int>[at.Count];
            for (int i = 0; i < near.Length; i++) near[i] = new List<int>();
            // the faces round each place, by way of a grid of one metre (a town has nine million of them)
            var grid = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < at.Count; i++) foreach (var c in Cells(at[i].p - Vector3.one * Free, at[i].p + Vector3.one * Free))
                {
                    if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<int>();
                    l.Add(i);
                }
            var every = new List<int>();
            for (int i = 0; i < at.Count; i++) every.Add(i);
            for (int k = 0; k < tris.Count; k++)
            {
                var t = tris[k];
                Vector3 lo = Vector3.Min(t.a, Vector3.Min(t.b, t.c)), hi = Vector3.Max(t.a, Vector3.Max(t.b, t.c)), ext = hi - lo;
                void Try(List<int> places)
                {
                    foreach (int i in places)
                    {
                        var p = at[i].p;
                        if (lo.x > p.x + Free || hi.x < p.x - Free || lo.y > p.y + Free || hi.y < p.y - Free || lo.z > p.z + Free
                            || hi.z < p.z - Free || near[i].Count > 0 && near[i][near[i].Count - 1] == k)
                            continue;
                        near[i].Add(k);
                    }
                }
                if (ext.x + ext.y + ext.z > 6f) Try(every);
                else foreach (var c in Cells(lo, hi)) if (grid.TryGetValue(c, out var l)) Try(l);
            }
            var open = new bool[at.Count];
            System.Threading.Tasks.Parallel.For(0, at.Count, i =>
            {
                var n = at[i].n;
                var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var v = Vector3.Cross(n, u);
                int clear = 0, within = 0;
                for (int k = 0; k < 9; k++)
                {
                    float a = k * Mathf.PI * 0.5f + (k > 4 ? 0.785f : 0f), lean = k == 0 ? 0f : k > 4 ? 1.2f : 0.7f;
                    var d = n * Mathf.Cos(lean) + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * Mathf.Sin(lean);
                    int side = First(at[i].p + n * 0.002f, d, near[i]);
                    if (side == 0) clear++;
                    if (side < 0) within++;
                }
                // (rays that meet the back of a face start inside something solid: a partition, a box)
                open[i] = clear > 0 && within < 3;
            });
            int no = 0;
            foreach (var h in hits) foreach (var s in h.spots) if (open[no++]) h.open += s.area;
        }

        static IEnumerable<Vector3Int> Cells(Vector3 lo, Vector3 hi)
        {
            Vector3Int a = Vector3Int.FloorToInt(lo), b = Vector3Int.FloorToInt(hi);
            for (int x = a.x; x <= b.x; x++) for (int y = a.y; y <= b.y; y++) for (int z = a.z; z <= b.z; z++)
                        yield return new Vector3Int(x, y, z);
        }

        /// <summary>What a ray meets first: 0 nothing, 1 the front of a face, -1 the back of one.</summary>
        static int First(Vector3 o, Vector3 d, List<int> among)
        {
            float best = Free;
            int side = 0;
            foreach (int k in among)
            {
                var t = tris[k];
                float dn = Vector3.Dot(d, t.n);
                if (Mathf.Abs(dn) < 1e-5f) continue;
                float s = (t.d - Vector3.Dot(o, t.n)) / dn;
                if (s <= 0f || s >= best || !In(o + d * s, t)) continue;
                best = s;
                side = dn < 0f ? 1 : -1;
            }
            return side;
        }

        /// <summary>Where else, for the worst ones (biggest first).</summary>
        static string Places(Hit h)
        {
            h.spots.Sort((x, y) => y.area.CompareTo(x.area));
            string s = "  places:";
            for (int i = 0; i < h.spots.Count && i < 8; i++)
                s += " " + (h.spots[i].area * 1e4f).ToString("0") + h.spots[i].p.ToString("0.00") + h.spots[i].cols;
            return s;
        }

        static int Report(string where, int max = 40)
        {
            var r = Scan();
            int seen = 0;
            foreach (var h in r) if (h.open > 0.0005f) seen++;
            Debug.Log("[TFTest] == " + where + ": " + tris.Count + " triangles, " + r.Count + " overlapping pairs, " + seen + " in sight");
            for (int i = 0; i < r.Count && i < max; i++)
                Debug.Log("[TFTest] Z " + (r[i].open * 1e4f).ToString("0.0") + " cm2 in sight of " + (r[i].area * 1e4f).ToString("0.0")
                    + " x" + r[i].n + "  " + r[i].key + "  " + r[i].at.ToString("0.00") + " " + r[i].cols + (i < 3 ? Places(r[i]) : ""));
            tris.Clear();
            names.Clear();
            return seen;
        }

        static void Gather(float range)
        {
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                var mat = mr.sharedMaterial;
                if (mat == null || mat.renderQueue > 2600) continue;
                if (World.I != null && World.I.root != null && mr.bounds.SqrDistance(World.I.root.position) > range * range) continue;
                if (mf.GetComponentInParent<Npc>() != null || mf.GetComponentInParent<FishView>() != null
                    || mf.GetComponentInParent<NetPlayer>() != null)
                    continue;
                Color32 tint = mat.HasProperty("_BaseColor") ? (Color32)mat.GetColor("_BaseColor") : new Color32(255, 255, 255, 255);
                if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") is Texture tx && tx != null)
                    tint.g = (byte)Mathf.Max(0, tint.g - 13 - Mathf.Abs(tx.name.GetHashCode()) % 40); // another texture = another look
                AddMesh(mf.sharedMesh, mf.transform.localToWorldMatrix, PathOf(mf.transform), tint,
                    mat.HasProperty("_ZBack") ? mat.GetFloat("_ZBack")
                        : 0);
            }
        }

        public static IEnumerator Run()
        {
            int sum = 0, lost = 0;
            if (Boot.Arg("what") == "props")
            {
                yield return null;
                foreach (PM m in System.Enum.GetValues(typeof(PM)))
                {
                    if (m == PM.Creation || PropArt.IsNatural(m)) continue; // (moss is made of crossing leaves)
                    foreach (var brk in new[] { false, true })
                    {
                        Mesh mesh = null;
                        try { mesh = PropArt.Get(m, brk); } catch (System.Exception) { }
                        AddMesh(mesh, Matrix4x4.identity, m + (brk ? " (broken)" : ""), new Color32(255, 255, 255, 255));
                        var r = Scan();
                        tris.Clear();
                        names.Clear();
                        float a = 0;
                        foreach (var h in r) a += h.area;
                        if (r.Count > 0)
                        {
                            sum++;
                            Debug.Log("[TFTest] Z " + (a * 1e4f).ToString("0.0") + " cm2 x" + r[0].n + "  " + r[0].key + "  "
                                + r[0].at.ToString("0.000") + " " + r[0].cols);
                        }
                        if (!brk && mesh != null && PropArt.Get(m, true) == mesh) break;
                    }
                }
            }
            else
            {
                Options.Name = "Tester";
                Options.Char = 0;
                int slot = int.Parse(Boot.Arg("slot", "5"));
                Session.Delete(slot);
                Session.Host(slot, false);
                for (float t = 0; t < 20 && (World.I == null || !World.I.synced || PlayerController.I == null); t += Time.deltaTime)
                    yield return null;
                yield return new WaitForSeconds(1f);
                Meta.I.tutorialDone = true;
                Meta.I.xp = 60000;
                int from = int.Parse(Boot.Arg("from", "0")), to = int.Parse(Boot.Arg("to", "18"));
                if (from == 0)
                {
                    Gather(999f);
                    sum += Report("shop + town", 120);
                    from = 1;
                }
                for (int loc = from; loc <= to; loc++)
                {
                    if (!Locations.IsDayJob(loc)) continue;
                    yield return TestBot.GoTo(loc);
                    if (World.I.locId != loc)
                    {
                        lost++;
                        Debug.Log("[TFTest] never got to " + loc + ", still at " + World.I.locId + "  FAIL");
                        continue;
                    }
                    Gather(loc >= 16 ? 60f : 22f);
                    sum += Report("loc " + loc);
                }
            }
            Debug.Log("[TFTest] faces lifted " + MB.Lifted + " in " + MB.LiftMs.ToString("0") + " ms");
            Debug.Log("[TFTest] ZFIGHT " + sum + (lost > 0 ? "  FAIL: " + lost + " places not looked at" : ""));
            Application.Quit();
        }
    }
}
