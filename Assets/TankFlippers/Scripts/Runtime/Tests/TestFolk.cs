using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>The people of the town where they belong (-tf_test folk): every shopkeeper at the counter, walkers on the pavement,
    /// shoppers.</summary>
    public static partial class TestBot
    {
        public static IEnumerator Townsfolk()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            yield return new WaitForSeconds(1f);
            HUD.CloseAllPopups();
            HUD.I.canvas.enabled = false;
            var w = World.I;
            var info = w.info;
            int seen = 0;
            for (int i = 0; i < info.keepers.Count; i++)
            {
                var k = info.keepers[i];
                var fwd = Quaternion.Euler(0, k.yaw, 0) * Vector3.forward;
                var side = new Vector3(fwd.z, 0, -fwd.x);
                var at = w.root.TransformPoint(k.pos);
                yield return LookFrom(at + w.root.TransformDirection(fwd * 1.95f + side * 0.35f), at + Vector3.up * 1.12f);
                yield return new WaitForSeconds(0.5f);
                yield return Boot.Shot("fo0_keeper" + i);
                if (TownView.I != null) seen++;
            }
            for (int i = 0; i < 12; i++)
            {
                var ped = w.root.Find("Walker" + i * 2);
                if (ped == null) continue;
                var body = ped.GetComponentInChildren<CharRig>().transform;
                var from = body.position + body.forward * 3.1f + body.right * 0.7f;
                from.y = Locations.GroundY(info, w.root, from);
                yield return LookFrom(from, body.position + body.forward * 0.6f + Vector3.up * 0.95f);
                yield return Boot.Shot("fo1_walker" + i * 2);
                seen++;
            }
            int shoppers = 0;
            for (float t = 0; t < 12f && shoppers < 3; t += 0.5f)
            {
                foreach (var n in w.npcs.Values)
                {
                    if (n == null || shoppers >= 3) continue;
                    var p = n.transform.position;
                    yield return LookFrom(p + n.transform.forward * 2.2f + n.transform.right * 0.4f, p + Vector3.up * 1f);
                    yield return Boot.Shot("fo2_shopper" + shoppers++);
                    break;
                }
                yield return new WaitForSeconds(0.5f);
            }
            Log($"keepers and walkers {seen}, shoppers {shoppers}");
            Log(seen == info.keepers.Count + 12 ? "FOLK OK" : "FOLK FAIL");
            Application.Quit();
        }
    }
}
