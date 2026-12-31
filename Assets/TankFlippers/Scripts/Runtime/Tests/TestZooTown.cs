using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The zoo and the ocean park as you find them on a walk through the town, without a job there (-tf_test zootown): is every
    /// animal still in one piece, does every cabin of the cable car hang round its passenger, is everything that moves still there?
    /// ZOOTOWN OK / FAIL, pictures zt01...</summary>
    public static partial class TestBot
    {
        public static IEnumerator ZooTown()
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
            HUD.CloseAllPopups();
            HUD.I.canvas.enabled = false;
            if (ViewModel.I != null) ViewModel.I.gameObject.SetActive(false);
            ZooView zv = null;
            foreach (var z in Object.FindObjectsByType<ZooView>(FindObjectsInactive.Include)) if (z != ZooView.I) zv = z;
            if (zv == null) { yield return Finish("ZOOTOWN FAIL (no zoo in the town)"); yield break; }
            var rt = zv.transform;
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            PlayerController.ViewOn = true;
            PlayerController.ViewPos = W(12f, 1.8f, 40f);
            PlayerController.ViewRot = Quaternion.LookRotation(W(21f, 8f, 20f) - W(12f, 1.8f, 40f));
            yield return new WaitForSeconds(5f);
            yield return Boot.Shot("zt01_skyride");

            // every animal against a new one of its kind: as many pieces, and none of them left behind
            int torn = 0, far = 0, hid = 0, nowhere = 0, latest = 0;
            var pieces = new Dictionary<(ZooArt.Kind, int), int>();
            foreach (var b in zv.beasts)
            {
                var key = (b.g.kind, b.g.coat);
                if (!pieces.TryGetValue(key, out int want))
                {
                    var fresh = ZooArt.Build(b.g.kind, null, 1f, b.g.coat);
                    pieces[key] = want = Drawn(fresh.tf, out _);
                    Object.Destroy(fresh.tf.gameObject);
                }
                int have = Drawn(b.g.tf, out float off);
                if (have < want) { torn++; Log("  TORN: " + b.g.kind + " has " + have + " of " + want + " pieces"); }
                float reach = Mathf.Max(b.g.height, b.g.length) * b.g.tf.localScale.y * 1.6f + 0.6f;
                if (off > reach) { far++; Log("  LEFT BEHIND: a piece of " + b.g.kind + " " + off.ToString("F1") + " m away from it"); }
            }
            RoadCheck("ANIMALS WHOLE", zv.beasts.Count > 50 && torn + far == 0, zv.beasts.Count + " animals, " + torn
                + " with pieces missing, " + far + " with pieces left behind");

            int empty = 0;
            foreach (var c in zv.CabinRoots)
            {
                var tub = c.Find("Tub");
                bool ok = tub != null && tub.TryGetComponent<MeshRenderer>(out var r) && r.enabled && !r.forceRenderingOff
                    && (r.bounds.center - c.position).magnitude < 3f;
                if (!ok) empty++;
            }
            RoadCheck("CABINS", zv.CabinRoots.Count == 8 && empty == 0, zv.CabinRoots.Count + " passengers, " + empty + " without a cabin");

            int gone = 0, all = 0;
            foreach (var pv in Object.FindObjectsByType<ParkView>(FindObjectsInactive.Include))
                foreach (var m in pv.Moving())
                {
                    all++;
                    if (Drawn(m, out _) > 0) continue;
                    gone++;
                    Log("  GONE: " + m.name + " of " + pv.name);
                }
            RoadCheck("RIDES", all > 25 && gone == 0, all + " things that move at the ocean park, " + gone + " of them empty");

            // walk along the pens: does something small vanish when you stand right in front of it?
            foreach (var b in zv.beasts)
            {
                if (b.g.kind == ZooArt.Kind.Macaw || !b.g.tf.gameObject.activeInHierarchy) continue;
                var at = b.g.tf.position + Vector3.up * b.g.height * 0.5f;
                // (from somewhere you can really stand: not in a rock or a house, nothing in between)
                bool stand = false;
                for (int k = 0; k < 16 && !stand; k++)
                {
                    var p = at + Quaternion.Euler(0, k * 45f, 0) * new Vector3(0, 0.6f, k < 8 ? 4.2f : 2.6f);
                    stand = !Physics.CheckSphere(p, 0.3f, SolidMask) && !Physics.Linecast(p, at, SolidMask)
                        && !Physics.Linecast(at, p, SolidMask)
                        && !Physics.Raycast(p, Vector3.up, 12f, SolidMask);
                    PlayerController.ViewPos = p;
                }
                if (!stand) { nowhere++; continue; }
                PlayerController.ViewRot = Quaternion.LookRotation(at - PlayerController.ViewPos);
                // (how long until all of it is there again after the jump)
                int late = 0;
                bool Off()
                {
                    foreach (var r in b.g.tf.GetComponentsInChildren<Renderer>()) if (r.forceRenderingOff) return true;
                    return false;
                }
                yield return null;
                // (without a window nothing is drawn, and so nothing hidden or shown, unless somebody asks for a picture)
                if (Offscreen.On) Offscreen.Draw();
                while (late < 20 && Off()) { late++; yield return null; }
                latest = Mathf.Max(latest, late);
                foreach (var r in b.g.tf.GetComponentsInChildren<Renderer>()) if (r.forceRenderingOff)
                {
                    hid++;
                    Log("  HIDDEN: " + b.g.kind + " at " + rt.InverseTransformPoint(b.g.tf.position).ToString("F1") + ", radius "
                        + b.radius.ToString("F2") + ", camera " + (PlayerController.Cam.transform.position - at).magnitude.ToString("F1")
                        + " m away: " + r.name + ", " + Sight.Why(b.g.tf));
                    break;
                }
            }
            RoadCheck("ANIMALS SEEN", hid == 0 && nowhere < 40, hid + " with pieces hidden from somebody who stands in front of them, "
                + nowhere + " with no free place in front of them, the slowest took " + latest + " frames to show");

            int shot = 2;
            foreach (var (from, to) in new[] { (W(8f, 2f, 66f), W(0f, 1f, 52f)), (W(-20f, 2f, 40f), W(-29f, 1f, 20f)),
                (W(20f, 2f, 34f), W(30f, 1f, 18f)), (W(0f, 2.4f, 34f), W(6f, 1f, 14f)), (W(-20f, 2f, -20f), W(-34f, 1f, -34f)),
                (W(20f, 2f, -40f), W(8f, 1f, -52f)), (W(30f, 14f, 70f), W(10f, 0f, 20f)) })
            {
                PlayerController.ViewPos = from;
                PlayerController.ViewRot = Quaternion.LookRotation(to - from);
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("zt" + (shot++).ToString("00"));
            }
            foreach (var pv in Object.FindObjectsByType<ParkView>(FindObjectsInactive.Include))
            {
                if (pv.transform == rt) continue;
                Vector3 from = pv.transform.TransformPoint(new Vector3(0, 9f, 48f)),
                    to = pv.transform.TransformPoint(new Vector3(0, 4f, 0));
                PlayerController.ViewPos = from;
                PlayerController.ViewRot = Quaternion.LookRotation(to - from);
                yield return new WaitForSeconds(3f);
                yield return Boot.Shot("zt" + (shot++).ToString("00") + "_ocean_park");
            }
            HUD.I.canvas.enabled = true;
            PlayerController.ViewOn = false;
            yield return Finish(roadBad ? "ZOOTOWN FAIL" : "ZOOTOWN OK");
        }

        /// <summary>How many meshes hang on this thing, and how far away the furthest of them is.</summary>
        static int Drawn(Transform t, out float off)
        {
            int n = 0;
            off = 0;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                n++;
                if (r.gameObject.activeInHierarchy) off = Mathf.Max(off, (r.bounds.center - t.position).magnitude);
            }
            return n;
        }
    }
}
