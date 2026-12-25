using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // What grows outside: the meadow round the player, bushes and flowers.
    public static partial class TestBot
    {
        /// <summary>-tf_test meadow: pictures of the yard, streets, gardens and the hill, how many plants stand there, what planting
        /// costs, and that nothing grows on the roads (md_*): MEADOW OK / FAIL.</summary>
        public static IEnumerator MeadowTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            HUD.I.canvas.enabled = false;
            bool ok = true;
            var info = World.I.info;
            IEnumerator At(string name, Vector3 from, Vector3 to, int least)
            {
                from.y = Locations.GroundY(info, World.I.root, from);
                to.y += Locations.GroundY(info, World.I.root, new Vector3(to.x, 0, to.z));
                yield return LookFrom(from, to);
                for (float t = 0; t < 4f && !(Meadow.I != null && Meadow.I.Ready); t += 0.1f) yield return new WaitForSeconds(0.1f);
                yield return new WaitForSeconds(0.4f);
                int n = Meadow.I != null ? Meadow.I.Count : 0, tall = Meadow.I != null ? Meadow.I.Tall : 0;
                bool good = n >= least;
                ok &= good;
                Log(name + ": " + n + " plants, " + tall + " of them high grass, planted in "
                    + (Meadow.I != null ? Meadow.I.Cost.ToString("F1") : "-") + " ms  " + (good ? "OK" : "FAIL"));
                yield return Boot.Shot("md_" + name);
            }
            yield return At("yard", new Vector3(-15f, 0, 11.5f), new Vector3(3f, 1f, 3f), 500);
            // the meadow below the lookout, and close to the ground
            yield return At("hill", new Vector3(3f, 0, 188f), new Vector3(2f, 3f, 236f), 2000);
            yield return At("hilldown", new Vector3(12f, 0, 206f), new Vector3(0f, 0.5f, 170f), 2000);
            yield return At("close", new Vector3(12f, 0, 200f), new Vector3(13.5f, 0f, 202f), 2000);
            // gardens: three houses from the street, one from behind
            int k = 0;
            foreach (var l in Locations.Lots)
            {
                if (l.kind != 2 || k >= 4 || l.slope && k < 2) continue;
                var q = Quaternion.Euler(0, l.yaw, 0);
                bool back = k == 3;
                yield return At("house" + k, l.at + q * new Vector3(back ? 5f : -5f, 0, back ? l.b.min.z - 5.5f : l.front + 3f),
                    l.at + q * new Vector3(0, 1.2f, back ? l.b.min.z : 0) - Vector3.up * l.at.y, 200);
                k++;
            }
            // nothing on the asphalt: straight down from over the street
            var a = Meadow.I != null ? Meadow.I.OnHard(info) : -1;
            Log("plants on asphalt: " + a + (a == 0 ? "  OK" : "  FAIL"));
            ok &= a == 0;
            foreach (int loc in new[] { 1, 4, 12 })
            {
                var j = Jobs.Make(loc, new System.Random(5), Meta.I.Level);
                Meta.I.job = j;
                World.I.GoToJob();
                yield return new WaitForSeconds(2.8f);
                HUD.CloseAllPopups();
                info = World.I.info;
                var sp = info.spawns[0];
                yield return At("job" + loc, new Vector3(-9f, 0, sp.z + 3.5f), new Vector3(1f, 1.4f, -1f), 100);
            }
            if (Meadow.I != null) Log("the map from above: " + Meadow.I.Pieces + " pieces, " + Meadow.I.AskCost.ToString("F1") + " ms");
            Log(ok ? "MEADOW OK" : "MEADOW FAIL");
            Application.Quit(ok ? 0 : 1);
        }
    }
}
