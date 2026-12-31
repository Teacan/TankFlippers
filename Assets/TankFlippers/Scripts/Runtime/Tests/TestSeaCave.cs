using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public static partial class TestBot
    {
        /// <summary>A trial of the Sea Life in the mountain (TankFlippers.exe -tf_cave): a solo game on a slot of its own that starts
        /// before the gate. The town is there too, three kilometres away.</summary>
        public static IEnumerator CaveTrial()
        {
            Session.Delete(7);
            Session.Host(7, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            HUD.TravelFade("Sea Life Bay");
            yield return new WaitForSeconds(0.9f);
            var c = SeaCave.Raise(new Vector3(3000f, 0f, 0f));
            c.Enter();
            PlayerController.I.Teleport(c.World(new Vector3(0, 0.2f, -24f)), 0f, -4f);
            HUD.CloseAllPopups();
            HUD.Toast("Walk into the mountain. The round leads back to the entrance hall.", ToastKind.Info);
            Log("CAVE up after " + c.Millis + " ms, " + c.Tris / 1000 + "k triangles of rock, " + c.life.Count + " things (" + c.Steps
                + ")");
        }

        /// <summary>Walks the whole round with the player's own legs (-tf_test cavewalk): nobody falls through, nobody gets stuck; pictures
        /// from the player's eyes (cw01..). -tf_what pics / walk / film = only one of them; film writes every frame for a video.</summary>
        public static IEnumerator CaveWalk()
        {
            string what = "," + Boot.Arg("what", "pics,walk") + ",";
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            yield return CaveTrial();
            HUD.CloseAllPopups();
            HUD.I.canvas.enabled = false;
            Boot.Cam.cullingMask &= ~(1 << Layers.ViewModel); // (no arm in the pictures)
            var c = SeaCave.I;
            var pc = PlayerController.I;
            bool ok = true;
            if (what.Contains(",pics,")) yield return CavePics(c);
            if (what.Contains(",speed,")) yield return CaveSpeed(c);
            CaveLamps(c);
            var tour = c.Tour();
            if (what.Contains(",walk,") || what.Contains(",film,"))
            {
                bool film = what.Contains(",film,");
                float pace = Boot.HasArg("pace") ? float.Parse(Boot.Arg("pace")) : 1f;
                pc.Teleport(c.World(tour[0] + Vector3.up * 0.2f), 0f, 0f);
                yield return new WaitForSeconds(0.5f);
                int at = 1, frame = 0, slow = 0, stuck = 0;
                float yaw = 0, pitch = 0, still = 0, length = 0, worst = 0, t0 = Time.time, spent = 0;
                Vector3 before = pc.transform.position;
                if (film) Time.captureFramerate = 25;
                while (at < tour.Count && Time.time - t0 < 260f)
                {
                    Vector3 pos = c.root.InverseTransformPoint(pc.transform.position), to = tour[at] - pos;
                    to.y = 0;
                    if (to.magnitude < 0.9f)
                    {
                        at++;
                        continue;
                    }
                    // the feet follow the way, the eyes look a little ahead and to the side
                    float go = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    var (wy, wp) = c.Gaze(pos, go, Time.time - t0);
                    float dt = Time.deltaTime;
                    yaw += Mathf.DeltaAngle(yaw, wy) * (1f - Mathf.Exp(-2.4f * dt));
                    pitch = Mathf.Lerp(pitch, wp, 1f - Mathf.Exp(-2f * dt));
                    pc.SetLook(yaw, pitch);
                    float a = Mathf.DeltaAngle(yaw, go) * Mathf.Deg2Rad;
                    In.FakeMove = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * pace;
                    yield return null;
                    if (film) CaveFrame(frame++);
                    Vector3 now = pc.transform.position;
                    float step = (now - before).magnitude;
                    length += step;
                    still = step < 0.2f * dt ? still + dt : 0;
                    before = now;
                    float y = c.root.InverseTransformPoint(now).y;
                    worst = Mathf.Max(worst, Mathf.Abs(y - 0.07f));
                    if (Time.unscaledDeltaTime > 0.05f) slow++;
                    spent += Time.unscaledDeltaTime;
                    if (still > 1.5f)
                    {
                        Log("stuck at " + pos + " on the way to " + tour[at]);
                        stuck++;
                        still = 0;
                        pc.Teleport(c.World(tour[at] + Vector3.up * 0.2f), yaw, pitch);
                        at++;
                    }
                }
                In.FakeMove = Vector2.zero;
                Time.captureFramerate = 0;
                bool done = at >= tour.Count && stuck == 0 && worst < 0.6f;
                ok &= done;
                Log("walk: " + (int)length + " m in " + (int)(Time.time - t0) + " s, point " + at + " of " + tour.Count + ", " + stuck
                    + " times stuck, feet at most "
                    + worst.ToString("0.00") + " m off the floor " + (done ? "OK" : "FAIL"));
            }
            Log("CAVEWALK " + (ok ? "OK" : "FAIL"));
            Application.Quit();
        }

        /// <summary>A thing takes no more than eight lamps; where more of them reach it some are left out, and it stands out from its
        /// neighbours. Which places have too many?</summary>
        static void CaveLamps(SeaCave c)
        {
            var lamps = c.root.GetComponentsInChildren<Light>(true);
            var worst = new Dictionary<string, (int n, int many, Vector3 at)>();
            foreach (var mr in c.root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.name != "Rock" && mr.name != "Slabs") continue;
                var b = mr.bounds;
                int n = 0;
                foreach (var l in lamps)
                {
                    if ((l.cullingMask >> mr.gameObject.layer & 1) == 0 || b.SqrDistance(l.transform.position) > l.range * l.range
                        * 0.8f) continue;
                    if (l.type == LightType.Spot)
                    {
                        var d = b.center - l.transform.position;
                        float r = b.extents.magnitude, a = Vector3.Angle(d, l.transform.forward)
                            - Mathf.Asin(Mathf.Clamp01(r / Mathf.Max(r, d.magnitude))) * Mathf.Rad2Deg;
                        if (a > l.spotAngle * 0.5f) continue;
                    }
                    n++;
                }
                var p = c.root.InverseTransformPoint(b.center);
                string k = "room " + CaveLife.Zone(p) + (mr.gameObject.layer == Layers.Wet ? " wet" : "");
                worst.TryGetValue(k, out var w);
                if (n > 8) w.many++;
                if (n > w.n) (w.n, w.at) = (n, p);
                worst[k] = w;
            }
            foreach (var kv in worst) if (kv.Value.many > 0) Log("lamps " + kv.Key + ": " + kv.Value.many
                + " lumps have more than 8, worst " + kv.Value.n + " at " + kv.Value.at.ToString("0"));
        }

        /// <summary>How long one picture takes here, in the worst rooms, and in front of the shop in town.</summary>
        static IEnumerator CaveSpeed(SeaCave c)
        {
            var pc = PlayerController.I;
            var one = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var shop = World.I.root.TransformPoint(new Vector3(0, 0.3f, 14f));
            var spots = new List<(string, Vector3, float, float)> { ("town", shop, 0f, 0f), ("town, along the street", shop, 90f, 0f) };
            foreach (var (name, from, to) in c.Views())
            {
                var d = to - from;
                spots.Add((name, c.World(from + Vector3.up * 0.09f), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -8f));
            }
            foreach (var (name, at, yaw, pitch) in spots)
            {
                pc.Teleport(at, yaw, pitch);
                yield return new WaitForSeconds(0.5f);
                Offscreen.Aim(true);
                var ms = new List<float>();
                for (int i = 0; i < 24; i++)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    Boot.Cam.Render();
                    var old = RenderTexture.active;
                    RenderTexture.active = Boot.Cam.targetTexture;
                    one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false); // (waits for the graphics card)
                    RenderTexture.active = old;
                    ms.Add((float)sw.Elapsed.TotalMilliseconds);
                    yield return null;
                }
                Offscreen.Aim(false);
                ms.Sort();
                Log("speed " + name + ": " + ms[ms.Count / 2].ToString("0.0") + " ms a picture");
            }
        }

        static Texture2D caveTex;

        static void CaveFrame(int i)
        {
            Offscreen.Aim(true);
            Offscreen.Draw();
            var rt = Boot.Cam.targetTexture;
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            if (caveTex == null) caveTex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            caveTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
            RenderTexture.active = old;
            Offscreen.Aim(false);
            var jpg = caveTex.EncodeToJPG(93);
            string path = System.IO.Path.Combine(Boot.ShotDir, "f" + i.ToString("00000") + ".jpg");
            System.Threading.Tasks.Task.Run(() => System.IO.File.WriteAllBytes(path, jpg));
        }

        static IEnumerator CavePics(SeaCave c)
        {
            string only = Boot.Arg("only", "");
            var pc = PlayerController.I;
            // (-tf_at x,z,yaw,pitch;... = more pictures from places on the plan)
            var views = new List<(string, Vector3, Vector3)>(c.Views());
            foreach (string s in Boot.Arg("at", "").Split(';'))
            {
                var v = s.Split(',');
                if (v.Length < 4) continue;
                float F(int i) => float.Parse(v[i], System.Globalization.CultureInfo.InvariantCulture);
                var from = new Vector3(F(0), 0, F(1));
                views.Add(("at_" + views.Count, from, from + Vector3.up * 1.6f + Quaternion.Euler(F(3), F(2), 0) * Vector3.forward * 5f));
            }
            foreach (var (name, from, to) in views)
            {
                if (only != "" && !("," + only + ",").Contains("," + name + ",")) continue;
                var d = to - (from + Vector3.up * 1.62f);
                pc.Teleport(c.World(from + Vector3.up * 0.09f), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg,
                    -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                yield return new WaitForSeconds(1.3f);
                yield return Boot.Shot("cw_" + name);
                Log("view " + name + ": " + c.life.Drawn + " of " + c.life.Count + " things");
            }
        }
    }
}
