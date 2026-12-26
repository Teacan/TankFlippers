using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Wildwood Zoo's three houses: pictures of each, which tanks are the job's and which are show tanks, feet on the ground; and
    /// a job in each house (zoojob).</summary>
    public static partial class TestBot
    {
        static IEnumerator ZooHouses(ZooView zv, Transform rt, System.Action<string, bool> Check)
        {
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            Houses(Check);
            foreach (var (x, y, z, tx, ty, tz, name) in new[]
            {
                (0f, 17f, 40f, 0f, 1f, 2f, "zh00_three_houses"), (24.5f, 2.6f, 20f, 28f, 2.2f, 8f, "zh01_terra_front"),
                (28f, 1.7f, 6.8f, 28f, 1.3f, -7f, "zh02_terra_in"), (31f, 1.7f, 4.6f, 22f, 1.2f, -3f, "zh03_terra_left"),
                (24.6f, 1.7f, -2.6f, 34f, 1.2f, 2f, "zh04_terra_right"), (-24f, 2.6f, 20f, -28f, 3f, 5f, "zh05_dome_front"),
                (-28f, 1.7f, 5.8f, -28f, 1.6f, -5f, "zh06_dome_in"), (-25f, 1.7f, 0.4f, -28f, 1.2f, -6f, "zh07_dome_back"),
                (-31f, 1.7f, 0.6f, -34f, 1.2f, -2.4f, "zh08_dome_left"), (-38f, 9f, 12f, -28f, 2f, 0f, "zh09_dome_air"),
                (46f, 7f, -13f, 36f, 0.6f, -28f, "zh10_terrace"), (12f, 6f, 47f, 22f, 7.6f, 22f, "zh11_skyride"),
                (26.5f, 6.6f, 47f, 21.5f, 7.6f, 58f, "zh12_cabins"), (0f, 6f, -40f, 0f, 3.4f, -53f, "zh13_goat_mountain")
            }) yield return Aerial(W(x, y, z), W(tx, ty, tz), name);
            if (zv.HasKeeper)
            {
                var p = zv.RoundPos;
                yield return Aerial(W(p.x - 2.6f, 1.9f, p.z + 3.4f), W(p.x, 0.9f, p.z), "zh14_keeper");
            }
            Feet(zv, Check);
        }

        static void Houses(System.Action<string, bool> Check)
        {
            var w = World.I;
            var j = Meta.I.job;
            int home = LocInfo.HomeOf(j), show = 0, mine = 0, bare = 0, dirty = 0;
            foreach (var t in w.tanks.Values)
            {
                if (!t.show) { mine++; continue; }
                show++;
                if (w.CountFish(FC.Tank, t.id) == 0) bare++;
                if (t.v.AvgGlassAbsClean(0) < 0.98f || t.v.AvgGlassAbsClean(1) < 0.98f) dirty++;
            }
            int want = w.info.SlotsFor(j).Count;
            Check("house " + home + ": " + mine + " tanks of the job (" + want + " wanted), " + show + " show tanks",
                mine == want && mine + show == w.info.tankSlots.Count);
            Check("show tanks without anybody " + bare + ", dirty " + dirty, bare == 0 && dirty == 0);
        }

        /// <summary>Do the walkers stand on the ground? The lowest point of each kind above (or below) the floor of its pen.</summary>
        static void Feet(ZooView zv, System.Action<string, bool> Check)
        {
            var low = new SortedDictionary<string, float>();
            foreach (var b in zv.beasts)
            {
                if (!b.Roams || b.walking || b.lie > 0.05f || b.hop >= 0 || b.stand > 0.05f || b.soft > 0.02f) continue;
                float min = 99f;
                foreach (var mf in b.g.tf.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    foreach (var v in mf.sharedMesh.vertices) min = Mathf.Min(min, mf.transform.TransformPoint(v).y);
                }
                foreach (var sm in b.g.tf.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = new Mesh();
                    sm.BakeMesh(m, true);
                    foreach (var v in m.vertices) min = Mathf.Min(min, sm.transform.TransformPoint(v).y);
                    Object.Destroy(m);
                }
                if (min > 90f) continue;
                string k = b.g.kind + " x" + b.g.tf.localScale.y.ToString("0.00");
                float h = min - zv.transform.TransformPoint(b.pos).y;
                low[k] = low.TryGetValue(k, out var o) ? Mathf.Max(o, h) : h;
            }
            string bad = "";
            foreach (var kv in low)
            {
                Log("feet  " + kv.Key + " " + (kv.Value * 100f).ToString("0.0") + " cm");
                if (kv.Value > 0.03f || kv.Value < -0.12f) bad += " " + kv.Key;
            }
            Check("feet off the ground:" + (bad == "" ? " none" : bad), bad == "");
        }
    }
}
