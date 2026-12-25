using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Tests for the cars of the town (-tf_test cars) and the open / closed sign at the shop's door (-tf_test sign).</summary>
    public static partial class TestBot
    {
        static bool streetOk;
        static void Check(string what, bool ok) { Log(what + (ok ? "  OK" : "  FAIL")); streetOk &= ok; }

        /// <summary>Every kind of car on a stage, from both ends (cr0..cr3), then five of them in the traffic (cr_t0..4).</summary>
        public static IEnumerator Cars()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            HUD.CloseAllPopups();
            streetOk = true;
            PlayerTools.I.SetTool(ToolId.Hands);
            if (ViewModel.I != null) ViewModel.I.gameObject.SetActive(false);
            HUD.I.canvas.enabled = false;
            var root = new GameObject("Cars").transform;
            root.position = new Vector3(0, 400, 0);
            var stage = new MB();
            stage.Box(new Vector3(0, -0.05f, 0), new Vector3(120, 0.1f, 120), Mats.C32("8a8f98"));
            Mats.MakeObj("Stage", stage.ToMesh("stage"), Mats.Vertex, root);
            int[][] rows = { new[] { 0, 1, 2, 3 }, new[] { 5, 2, 9, 6 }, new[] { 11, 4, 1, 11 } };
            for (int r = 0; r < rows.Length; r++)
            {
                var row = new GameObject("Row").transform;
                row.SetParent(root, false);
                for (int s = 0; s < 4; s++)
                {
                    var m = CarArt.Full(s, rows[r][s]);
                    CarArt.Park(row, m, new Vector3(4.2f - s * 2.8f, 0, 0), Quaternion.Euler(0, r == 1 ? 215 : 28, 0));
                    var b = m.bounds;
                    int left = m.colors32.Count(c => c.g <= 2 && c.r > 60 && Mathf.Abs(c.r - c.b) <= 3);
                    Check($"car {s} colour {rows[r][s]}: {m.triangles.Length / 3} triangles, {b.size.x:0.00} x {b.size.z:0.00} m, {b.max.y:0.00} high, stands at "
                        + $"{b.min.y:0.000}, unpainted {left}", left == 0 && Mathf.Abs(b.min.y) < 0.02f && b.size.z <= CarArt.Length(s) + 0.1f
                        && b.size.z > CarArt.Length(s) - 0.4f);
                }
                View(root.TransformPoint(new Vector3(0, 2.6f, 7.2f)), root.TransformPoint(new Vector3(0, 0.55f, 0)));
                yield return new WaitForSeconds(r == 0 ? 1.2f : 0.3f);
                yield return Boot.Shot("cr" + r);
                Object.Destroy(row.gameObject);
            }
            Object.Destroy(root.gameObject);
            // the traffic
            for (int i = 0; i < 5; i++)
            {
                var car = GameObject.Find("TrafficCar" + i);
                if (car == null) { Check("traffic car " + i, false); continue; }
                var t = car.transform;
                var wheel = t.Find("Wheel0");
                var was = wheel.localRotation;
                var at = t.position;
                for (float s = 0; s < 0.6f; s += Time.deltaTime)
                {
                    View(t.TransformPoint(new Vector3(i % 2 == 0 ? 3.6f : -3.8f, 1.9f, i % 3 == 1 ? -5.2f : 5.4f)),
                        t.position + Vector3.up * 0.7f);
                    yield return null;
                }
                float went = Vector3.Distance(at, t.position), rolled = Quaternion.Angle(was, wheel.localRotation);
                Check("traffic car " + i + " went " + went.ToString("0.0") + " m, wheels turned " + (went < 0.02f || rolled > 0.5f),
                    went < 0.02f || rolled > 0.5f);
                yield return Boot.Shot("cr_t" + i);
            }
            PlayerController.ViewOn = false;
            // a car park
            yield return LookFrom(World.I.root.TransformPoint(new Vector3(36f, 0, 15.5f)),
                World.I.root.TransformPoint(new Vector3(42f, 0.6f, 8f)));
            yield return Boot.Shot("cr_park");
            yield return Finish(streetOk ? "CARS OK" : "CARS FAIL");
        }

        static void View(Vector3 eye, Vector3 at)
        {
            PlayerController.ViewPos = eye;
            PlayerController.ViewRot = Quaternion.LookRotation(at - eye);
            PlayerController.ViewOn = true;
        }

        static int Shoppers() => World.I.npcs.Values.Count(n => n.kind == 1);

        /// <summary>Turns the sign by hand from inside and from outside: customers go and stay away, come back, nothing sells overnight
        /// while it is closed, and the save remembers it.</summary>
        public static IEnumerator SignTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(6);
            Session.Host(6, false);
            yield return WaitGame();
            HUD.CloseAllPopups();
            streetOk = true;
            var w = World.I;
            Meta.I.tutorialDone = true;
            PlayerTools.I.SetTool(ToolId.Hands);
            Vector3 W(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
            Vector3 inside = W(1.75f, 1.36f, 4.96f), outside = W(1.75f, 1.36f, 5.24f);
            Check("a new shop is open", !Meta.I.closed);
            // somebody comes in
            w.ShopperNow();
            float t0 = Time.time;
            while (Shoppers() == 0 && Time.time - t0 < 5f) yield return null;
            Check("a customer comes", Shoppers() == 1);
            yield return new WaitForSeconds(2.5f);
            // [E] on the sign, from inside
            yield return LookFrom(W(1.3f, 0, 3.1f), inside);
            string pr = PlayerTools.I.prompt;
            yield return Boot.Shot("sg00_open");
            yield return Tap(Key.E);
            yield return Boot.Shot("sg01_turning");
            yield return new WaitForSeconds(0.7f);
            yield return Boot.Shot("sg02_closed");
            Check("'" + pr + "': closed " + Meta.I.closed + ", the plaques agree "
                + Object.FindObjectsByType<ShopSign>().Where(s => s.transform.Find("Plaque") != null).All(s => s.SaysClosed),
                    Meta.I.closed);
            Time.timeScale = 4f;
            t0 = Time.time;
            while (Shoppers() > 0 && Time.time - t0 < 25f) yield return null;
            Check("the customer left after " + (Time.time - t0).ToString("0") + " s", Shoppers() == 0);
            t0 = Time.time;
            int most = 0;
            while (Time.time - t0 < 60f) { most = Mathf.Max(most, Shoppers()); yield return null; }
            Time.timeScale = 1f;
            Check("a minute closed: " + most + " customers", most == 0);
            int cash = Meta.I.money, fish = w.fish.Values.Count(f => f.c == FC.Tank);
            for (int i = 0; i < 3; i++) w.NewDay(true);
            yield return new WaitForSeconds(0.3f);
            HUD.CloseAllPopups();
            Check("three nights closed: money " + cash + " -> " + Meta.I.money, Meta.I.money == cash);
            // from the street
            yield return LookFrom(W(1.2f, 0, 8.4f), outside);
            yield return Boot.Shot("sg03_street_closed");
            Session.Save();
            var bytes = new W();
            Meta.I.Write(bytes);
            var copy = new Meta();
            copy.Read(new R(bytes.ToArray()));
            Check("the save remembers it", copy.closed);
            yield return LookFrom(W(1.6f, 0, 7.0f), outside);
            pr = PlayerTools.I.prompt;
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.2f);
            Check("'" + pr + "' from outside: closed " + Meta.I.closed, !Meta.I.closed);
            yield return Boot.Shot("sg04_open_outside");
            yield return LookFrom(W(3.2f, 0, 12.4f), W(1.6f, 1.6f, 5f));
            yield return Boot.Shot("sg05_front");
            t0 = Time.time;
            while (Shoppers() == 0 && Time.time - t0 < 9f) yield return null;
            Check("open again: a customer after " + (Time.time - t0).ToString("0") + " s", Shoppers() > 0);
            yield return Finish(streetOk ? "SIGN OK" : "SIGN FAIL");
        }
    }
}
