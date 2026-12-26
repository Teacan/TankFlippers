using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Wildwood Zoo: pictures of the grounds, every pen and every animal; animals stay in, players stay out, free paths.</summary>
    public static partial class TestBot
    {
        /// <summary>Wildwood Zoo (17). -tf_what air (the grounds from above), animals, pens (pics = both), homes (the three houses), life
        /// (20 seconds of it: who leaves his pen, who stands still, ways in, free spots); nothing = all of it. ZOO OK / FAIL.</summary>
        public static IEnumerator Zoo()
        {
            string what = Boot.Arg("-tf_what", "");
            bool Part(string p) => what == "" || what.Contains(p);
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 30000;
            bool ok = true;
            void Check(string text, bool good)
            {
                Log((good ? "ok    " : "FAIL  ") + text);
                if (!good) ok = false;
            }
            Meta.I.board.Insert(0, Jobs.Make(17, new System.Random(5), Meta.I.Level));
            Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.3f);
            Cmd(w => w.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(3.0f);
            float late = 3f;
            for (; !World.I.ShowReady && late < 23f; late += Time.deltaTime) yield return null;
            Log("show tanks ready after " + late.ToString("0.0") + " s");
            HUD.CloseAllPopups();
            var rt = World.I.root;
            var info = World.I.info;
            var zv = ZooView.I;
            Vector3 W(float x, float y, float z) => rt.TransformPoint(new Vector3(x, y, z));
            Check("zoo is alive: " + (zv != null ? zv.beasts.Count : 0) + " animals", zv != null && zv.beasts.Count > 50);
            if (zv == null) { yield return Finish("ZOO FAIL"); yield break; }
            yield return Boot.Shot("zo01_arrival");
            if (Part("air"))
            {
                yield return Aerial(W(0f, 78f, 150f), W(0f, 0f, 38f), "zo02_from_street");
                yield return Aerial(W(0f, 178f, 25f), W(0f, 0f, 24f), "zo03_plan");
                yield return Aerial(W(62f, 46f, -100f), W(0f, 0f, 4f), "zo04_from_back");
                yield return Aerial(W(-1f, 8f, 106f), W(0f, 2.4f, 72f), "zo05_gate");
                yield return Aerial(W(-40f, 13f, 106f), W(-14f, 0f, 86f), "zo06_car_park");
                yield return Aerial(W(-10f, 18f, 48f), W(0f, 0f, 16f), "zo07_lake");
                yield return Aerial(W(-60f, 22f, 30f), W(-24f, 0f, -4f), "zo08_left_loop");
                yield return Aerial(W(60f, 22f, 30f), W(24f, 0f, -4f), "zo09_right_loop");
                yield return Aerial(W(-30f, 24f, -12f), W(-2f, 0f, -46f), "zo10_rear");
                yield return Aerial(W(-58f, 26f, 92f), W(-30f, 0f, 56f), "zo11_left_front");
                yield return Aerial(W(58f, 26f, 92f), W(30f, 0f, 56f), "zo12_right_front");
            }
            if (Part("pics") || what.Contains("animals")) ZooPortraits(zv);
            if (Part("pics") || what.Contains("pens")) ZooPens(W);
            if (Part("homes")) yield return ZooHouses(zv, rt, Check);
            if (Part("life")) yield return ZooLife(zv, info, rt, Check);
            Log("fps " + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0"));
            yield return Finish(ok ? "ZOO OK" : "ZOO FAIL");
        }

        /// <summary>Portraits of each kind from the front quarter and from the side.</summary>
        static void ZooPortraits(ZooView zv)
        {
            PlayerController.ViewOn = true;
            var an = new Sheet("animals", 4, 4, 640, 480);
            var seen = new HashSet<ZooArt.Kind>();
            foreach (var b in zv.beasts)
            {
                if (b.mode == ZooView.Mode.Swim || !seen.Add(b.g.kind)) continue;
                float h = b.g.height * b.g.tf.localScale.y, d = Mathf.Max(h, b.g.length * b.g.tf.localScale.y) * 1.5f + 0.3f;
                var c = b.g.tf.position + Vector3.up * h * 0.5f;
                an.Add(c + b.g.tf.rotation * new Vector3(0.7f, 0.25f, 1f).normalized * d, c, 48f);
                an.Add(c + b.g.tf.rotation * new Vector3(1f, 0.12f, 0.05f).normalized * d, c, 48f);
            }
            an.Flush();
            PlayerController.ViewOn = false;
        }

        /// <summary>A look into every pen from where visitors stand: x, z of the eye, then the point it looks at.</summary>
        static readonly (float x, float z, float tx, float ty, float tz)[] penViews =
        {
            // the front pens, then the middle row
            (-18f, 67.3f, -18f, 1.4f, 77f), (-6.1f, 79f, -18f, 1.4f, 77f), (18f, 67.3f, 18f, 2.2f, 77f), (6.1f, 79f, 18f, 2f, 77f),
            (-43f, 67.2f, -50f, 1.2f, 79f), (-34.6f, 75f, -46f, 1f, 77f), (43f, 67.2f, 49f, 1.2f, 79f), (34.6f, 76f, 46f, 1f, 77f),
            (-5.8f, 57f, -22f, 2f, 56.2f), (-16f, 66.9f, -20f, 1.6f, 56f), (6f, 52f, 18f, 0.6f, 55.4f), (17f, 66.9f, 18f, 0.6f, 56f),
            (-34.8f, 55f, -47f, 1.2f, 56f), (-45f, 45.2f, -48f, 1.2f, 56f), (37f, 48f, 47.4f, 2.2f, 56.4f), (0f, 67f, 0f, 1.6f, 50f),
            // beside the lake
            (-35.6f, 31f, -47f, 1.4f, 32.6f), (-49f, 44.4f, -47f, 1.2f, 33f), (35f, 33f, 47f, 2.4f, 33f), (47f, 45f, 47f, 2.4f, 34f),
            (0f, 45f, 0f, 1.2f, 30f), (-3f, 31f, -16f, 0.4f, 31f), (3f, 31f, 16f, 0.4f, 31f), (0f, 17f, 0f, 2.4f, 5f),
            // the pens beside and behind the houses
            (-48.1f, 5f, -54.5f, 0.8f, 5f), (-47.9f, -5.5f, -55.5f, 0.9f, -6f), (47.9f, 5f, 54.5f, 2f, 5f), (48.1f, -5f, 54.5f, 0.4f, -6f),
            (-36.4f, -14.6f, -36.4f, 3f, -26.4f), (-20f, -15.6f, -20f, 1.3f, -27f), (0f, -15.6f, 0f, 1.2f, -26f),
            (20f, -15.4f, 20f, 1f, -24f),
            (36f, -14.8f, 36f, 1.2f, -26f), (-20f, 13f, -28f, 2.4f, 2f), (20f, 13f, 28f, 2.4f, 2f), (-31.6f, 40f, -31.6f, 1.2f, 10f),
            // the rear row
            (-41f, -41.4f, -43.6f, 1.8f, -54f), (-28f, -41.4f, -31f, 1.2f, -52f), (-4f, -40.6f, 0f, 3.4f, -52f), (14f, -41f, 4f, 3f, -52f),
            (36f, -41.4f, 37f, 1.2f, -53f), (50f, -41.4f, 50f, 1.2f, -53f), (-14f, -41.4f, -16f, 1.6f, -54f), (45f, -37f, 0f, 1.4f, -40f)
        };

        static void ZooPens(System.Func<float, float, float, Vector3> W)
        {
            PlayerController.ViewOn = true;
            var pens = new Sheet("pens", 4, 4, 720, 450);
            foreach (var v in penViews) pens.Add(W(v.x, 1.65f, v.z), W(v.tx, v.ty, v.tz), 68f);
            pens.Flush();
            PlayerController.ViewOn = false;
        }

        /// <summary>20 seconds of zoo life: everybody stays in, nobody walks through rocks, and they do move; then the ways in and the
        /// spots.</summary>
        static IEnumerator ZooLife(ZooView zv, LocInfo info, Transform rt, System.Action<string, bool> Check)
        {
            var from = new List<Vector3>();
            foreach (var b in zv.beasts) from.Add(b.pos);
            int outs = 0, inRock = 0;
            string who = "";
            for (int k = 0; k < 40; k++)
            {
                yield return new WaitForSeconds(0.5f);
                foreach (var b in zv.beasts)
                {
                    if (!b.Roams && b.mode != ZooView.Mode.Peek) continue;
                    if (b.pos.x < b.area.xMin - 0.1f || b.pos.x > b.area.xMax + 0.1f || b.pos.z < b.area.yMin - 0.1f
                        || b.pos.z > b.area.yMax + 0.1f)
                    {
                        outs++;
                        if (who.Length < 300) who += " " + b.g.kind + "(out)";
                    }
                    if (b.mode == ZooView.Mode.Peek) continue;
                    foreach (var n in b.no)
                        if (new Vector2(b.pos.x - n.x, b.pos.z - n.y).magnitude < n.z * 0.8f)
                        {
                            inRock++;
                            if (who.Length < 300) who += " " + b.g.kind + "(in " + n + ")";
                        }
                }
            }
            int moved = 0, walkers = 0;
            for (int i = 0; i < from.Count; i++)
                if (zv.beasts[i].speed > 0.2f && zv.beasts[i].Roams)
                {
                    walkers++;
                    if ((zv.beasts[i].pos - from[i]).magnitude > 0.5f) moved++;
                }
            Check("animals out of their pens " + outs + ", inside rocks " + inRock + who, outs == 0 && inRock == 0);
            Check("moved about: " + moved + " of " + walkers, moved > walkers * 0.6f);
            // ---- no way in for a player, at walking and at jumping height
            int leaks = 0;
            foreach (var p in info.visitSpots)
            {
                if (Locations.InsideRoom(p.x, p.z)) continue;
                foreach (var b in zv.beasts)
                {
                    if (b.mode == ZooView.Mode.Perch || b.free) continue;
                    var c = new Vector3(b.area.center.x, 0, b.area.center.y);
                    if ((c - p).magnitude > 26f) continue;
                    foreach (var y in new[] { 0.9f, 2.6f })
                        if (!Physics.Linecast(rt.TransformPoint(p + Vector3.up * y), rt.TransformPoint(c + Vector3.up * y),
                            Layers.Solid | (1 << Layers.PlayerBlock), QueryTriggerInteraction.Ignore))
                        {
                            leaks++;
                            if (leaks < 8) Log("  open: " + p + " to " + b.g.kind);
                        }
                }
            }
            Check("ways into a pen: " + leaks, leaks == 0);
            // ---- there is room to stand at every spot
            int lost = 0;
            foreach (var p in info.visitSpots)
            {
                var q = NavGrid.FreeSpot(rt.TransformPoint(p));
                if (!NavGrid.Stuck(q)) { yield return null; continue; }
                lost++;
                Log("  no room at " + p);
            }
            Check("visit spots without room: " + lost, lost == 0);
        }
    }
}
