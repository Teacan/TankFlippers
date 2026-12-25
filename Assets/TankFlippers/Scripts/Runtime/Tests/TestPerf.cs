using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TF
{
    // -tf_test perf: what a picture costs. No window: the world camera draws into a texture as fast as it can, with the same edge smoothing
    // as the real game.
    // -tf_what all (default: 0 to 8 finished tanks in the shop, both stores, the street, sizes, quality levels (pq_N), what each part of
    // the picture costs) | quick (without the parts) | parts (only the shop and its parts)
    // places (-tf_loc 5,8,11: main room, every room behind and the front garden of these job places; without: the meadows of the town),
    // each view also without the grass
    // tank (each finished tank on its own) | census, census8, big (what is in the picture: groups, sizes, materials, the heaviest things)
    // sight (Core/Sight.cs hides what can't be seen: every view with and without, do the pictures differ? The town and a full shop, or with
    // -tf_from / -tf_to the job places): SIGHT OK / FAIL
    // -tf_page N = quality level. -force-device-index 1 = the PC's other graphics card (a processor's own tiny one makes a good worst
    // case).
    public static partial class TestBot
    {
        sealed class PerfRow { public float main, all; public long tris, calls, setpass; }
        static RenderTexture perfRt;
        static int perfW = 1920, perfH = 1080;
        static ProfilerRecorder rTris, rCalls, rPass;
        static Texture2D perfPx;
        static MaterialPropertyBlock perfMpb;

        static UniversalRenderPipelineAsset Urp => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        static List<ScriptableRendererFeature> PerfFeats()
        {
            var l = new List<ScriptableRendererFeature>();
            foreach (var rd in Urp.rendererDataList) if (rd != null)
                foreach (var f in rd.rendererFeatures) if (f != null && f.isActive) l.Add(f);
            return l;
        }

        static void PerfTarget(int w, int h)
        {
            perfW = w;
            perfH = h;
            if (perfRt != null)
            {
                Boot.Cam.targetTexture = null;
                perfRt.Release();
                Object.Destroy(perfRt);
            }
            perfRt = new RenderTexture(w, h, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { name = "Perf", antiAliasing = Mathf.Max(1, Urp.msaaSampleCount) };
            perfRt.Create();
            Boot.Cam.targetTexture = perfRt;
        }

        // the graphics card has to finish everything before it can hand back a pixel
        static void PerfSync()
        {
            var was = RenderTexture.active;
            var small = RenderTexture.GetTemporary(1, 1, 0);
            Graphics.Blit(perfRt, small);
            RenderTexture.active = small;
            perfPx.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(small);
        }

        /// <summary>Draws the view over and over: `main` = what the processor needs to hand one picture over, `all` = what one picture
        /// takes in a long row (the slower of processor and graphics card).</summary>
        static IEnumerator PerfRun(PerfRow o, float seconds = 0.35f)
        {
            var cam = Boot.Cam;
            if (cam.targetTexture != perfRt) cam.targetTexture = perfRt;
            for (int i = 0; i < 3; i++) cam.Render();
            PerfSync();
            var sw = new System.Diagnostics.Stopwatch();
            double main = 0;
            int n = 0;
            var best = new List<double>();
            var all = System.Diagnostics.Stopwatch.StartNew();
            // four short rows, the middle of them counts: someone else may use this PC
            for (int row = 0; row < 4; row++)
            {
                double t0 = all.Elapsed.TotalMilliseconds;
                int k = 0;
                while ((all.Elapsed.TotalMilliseconds - t0 < seconds * 250 && k < 400) || k < 2)
                {
                    sw.Restart();
                    cam.Render();
                    main += sw.Elapsed.TotalMilliseconds;
                    k++;
                    n++;
                    if (k % 3 == 2) PerfSync();
                }
                PerfSync();
                best.Add((all.Elapsed.TotalMilliseconds - t0) / k);
                if (row % 2 == 1) yield return null;
            }
            best.Sort();
            o.all = (float)((best[0] + best[1]) * 0.5);
            o.main = (float)(main / n);
            // one more, alone in its frame, for the counters
            yield return null;
            cam.Render();
            PerfSync();
            yield return null;
            o.tris = rTris.Valid ? rTris.LastValue : -1;
            o.calls = rCalls.Valid ? rCalls.LastValue : -1;
            o.setpass = rPass.Valid ? rPass.LastValue : -1;
        }

        static string PerfText(PerfRow r) =>
            r.all.ToString("0.00").PadLeft(7) + " ms = " + Mathf.RoundToInt(1000f / Mathf.Max(0.01f, r.all)).ToString()
                .PadLeft(4) + " fps, processor " + r.main.ToString("0.00") + " ms"
                + (r.tris > 0 ? ", " + (r.tris / 1000f).ToString("0") + "k triangles, " + r.calls + " calls, " + r.setpass + " passes"
                    : "");

        /// <summary>The game without a picture: everything that moves and thinks, per frame.</summary>
        static IEnumerator PerfLogic(string name)
        {
            int was = Application.targetFrameRate;
            Application.targetFrameRate = 1000;
            yield return null;
            yield return null;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int n = 0;
            while (sw.Elapsed.TotalSeconds < 0.8 && n < 700) { n++; yield return null; }
            Log("logic  " + name.PadRight(22) + (sw.Elapsed.TotalMilliseconds / n).ToString("0.00").PadLeft(7) + " ms a frame");
            Application.targetFrameRate = was;
        }

        /// <summary>Puts a finished tank into the world, for looks only (like the ones on show in the stores).</summary>
        static LocalTank PerfTank(Transform root, int scape, Vector3 at, float yaw)
        {
            var sc = Scapes.All[scape];
            var tv = TankView.Build(root, sc.Spec(new TankSpec { standHeight = 0.6f, seed = 11 + scape }), at, yaw, 0);
            Sight.Add(tv);
            var lt = tv.gameObject.AddComponent<LocalTank>();
            lt.tank = tv;
            lt.AddScape(sc);
            if (sc.land)
            {
                tv.SetWater(sc.viv > 0 ? 1f : 0, 0, Water.Land);
                tv.SetHeat(1, true);
                var (lc, lk) = TankLight.Look(ItemDB.LandEquip(EquipType.Light, 2).model);
                tv.SetLed(true, lc, lk);
            }
            else
            {
                tv.SetWater(0.96f, 0f, Water.Fresh);
                if (!sc.open) lt.AddGear(EquipType.Light, PM.LightBar);
                tv.SetLed(true, Color.white, 1f);
            }
            if (sc.fish != null) foreach (var n in sc.fish)
            {
                var f = FishDB.ByName(n);
                if (f != null) lt.AddFish(f, n == "Neon Tetra" ? 9 : 2);
            }
            return lt;
        }

        // what is in the picture: groups of the town, sizes, materials
        static string PerfGroup(Transform t, Transform root)
        {
            string a = t.name, b = "";
            while (t.parent != null && t.parent != root)
            {
                b = a;
                t = t.parent;
                a = t.name;
            }
            string N(string s) => System.Text.RegularExpressions.Regex.Replace(s, "[0-9]+", "#");
            return N(a) + (b.Length > 0 ? "/" + N(b) : "");
        }

        static void PerfCensus(string name)
        {
            var w = World.I;
            var pl = GeometryUtility.CalculateFrustumPlanes(Boot.Cam);
            var eye = Boot.Cam.transform.position;
            var by = new Dictionary<string, (int n, long t)>();
            var mats = new Dictionary<string, (int n, long t)>();
            var size = new (int n, long t)[7];
            int all = 0;
            long tris = 0;
            void Add(Dictionary<string, (int n, long t)> d, string k, long t)
            {
                d.TryGetValue(k, out var v);
                d[k] = (v.n + 1, v.t + t);
            }
            foreach (var m in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!m.enabled || m.forceRenderingOff || !GeometryUtility.TestPlanesAABB(pl, m.bounds)) continue;
                var mf = m.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                long t = 0;
                for (int k = 0; k < mf.sharedMesh.subMeshCount; k++) t += mf.sharedMesh.GetIndexCount(k) / 3;
                all++;
                tris += t;
                Add(by, PerfGroup(m.transform, w.root), t);
                Add(mats, m.sharedMaterial != null
                    ? m.sharedMaterial.shader.name + " " + System.Text.RegularExpressions.Regex.Replace(m.sharedMaterial.name, "[0-9]+",
                        "#")
                    : "-", t);
                float px = m.bounds.extents.magnitude * 2f / (Mathf.Max(0.5f, Vector3.Distance(eye, m.bounds.center)) * 1.453f) * 1080f;
                int s = px < 5 ? 0 : px < 10 ? 1 : px < 20 ? 2 : px < 40 ? 3 : px < 100 ? 4 : px < 300 ? 5 : 6;
                size[s] = (size[s].n + 1, size[s].t + t);
            }
            Log("census " + name + ": " + all + " objects, " + tris / 1000 + "k triangles in view");
            var lab = new[] { "<5", "<10", "<20", "<40", "<100", "<300", "more" };
            string sz = "";
            for (int i = 0; i < 7; i++) sz += lab[i] + " px: " + size[i].n + " / " + size[i].t / 1000 + "k   ";
            Log("  size " + sz);
            var l = new List<KeyValuePair<string, (int n, long t)>>(by);
            l.Sort((a, b) => b.Value.t.CompareTo(a.Value.t));
            for (int i = 0; i < l.Count && i < 26; i++)
                Log("  group " + l[i].Key.PadRight(44) + l[i].Value.n.ToString().PadLeft(6) + (l[i].Value.t / 1000).ToString().PadLeft(8)
                    + "k");
            l.Sort((a, b) => b.Value.n.CompareTo(a.Value.n));
            for (int i = 0; i < l.Count && i < 16; i++)
                Log("  most  " + l[i].Key.PadRight(44) + l[i].Value.n.ToString().PadLeft(6) + (l[i].Value.t / 1000).ToString().PadLeft(8)
                    + "k");
            l = new List<KeyValuePair<string, (int n, long t)>>(mats);
            l.Sort((a, b) => b.Value.n.CompareTo(a.Value.n));
            Log("  " + l.Count + " kinds of material");
            for (int i = 0; i < l.Count && i < 18; i++)
                Log("  mat   " + l[i].Key.PadRight(44) + l[i].Value.n.ToString().PadLeft(6) + (l[i].Value.t / 1000).ToString().PadLeft(8)
                    + "k");
        }

        /// <summary>Does hiding what can't be seen (Sight) show? Every view twice in the same frame, with and without; counts the pixels
        /// that differ.</summary>
        static int sightViews, sightBad;
        static float sightWorst;

        static IEnumerator SightLook(string name, Vector3 eye, int turns = 8, float pitch = 4f, float yaw0 = 0)
        {
            var cam = Boot.Cam;
            int W = perfW, H = perfH;
            var a = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var b = new Texture2D(W, H, TextureFormat.RGBA32, false);
            string line = "";
            float worst = 0;
            int hid = 0, small = 0, only = 0, of = 0;
            void Grab(Texture2D t)
            {
                var small1 = RenderTexture.GetTemporary(W, H, 0);
                Graphics.Blit(perfRt, small1);
                var was = RenderTexture.active;
                RenderTexture.active = small1;
                t.ReadPixels(new Rect(0, 0, W, H), 0, 0, false);
                RenderTexture.active = was == small1 ? null : was;
                RenderTexture.ReleaseTemporary(small1);
            }
            for (int i = 0; i < turns; i++)
            {
                var p0 = cam.transform.position;
                var q0 = cam.transform.rotation;
                cam.targetTexture = perfRt;
                cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw0 + i * 360f / turns, 0));
                Sight.On = true;
                cam.Render();
                hid += Sight.Behind;
                small += Sight.Small;
                only += Sight.ShadowOnly;
                of += Sight.Count;
                Grab(a);
                Sight.On = false;
                cam.Render();
                Grab(b);
                Sight.On = true;
                cam.transform.SetPositionAndRotation(p0, q0);
                var pa = a.GetRawTextureData<Color32>();
                var pb = b.GetRawTextureData<Color32>();
                int n = 0, big = 0;
                int x0 = W, x1 = 0, y0 = H, y1 = 0;
                for (int k = 0; k < pa.Length; k++)
                {
                    int d = Mathf.Abs(pa[k].r - pb[k].r) + Mathf.Abs(pa[k].g - pb[k].g) + Mathf.Abs(pa[k].b - pb[k].b);
                    if (d > 40)
                    {
                        n++;
                        if (d > 120)
                        {
                            big++;
                            int x = k % W, y = k / W;
                            x0 = Mathf.Min(x0, x);
                            x1 = Mathf.Max(x1, x);
                            y0 = Mathf.Min(y0, y);
                            y1 = Mathf.Max(y1, y);
                        }
                    }
                }
                float pc = n * 100f / pa.Length;
                worst = Mathf.Max(worst, pc);
                line += pc.ToString("0.00") + (big > 0 ? "(" + big + ")" : "") + " ";
                sightViews++;
                sightWorst = Mathf.Max(sightWorst, pc);
                if (pc > 0.3f || big > 400)
                {
                    sightBad++;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Boot.Arg("shotdir"),
                        "si_" + name.Replace(" ", "") + "_" + i + "a.jpg"), a.EncodeToJPG(88));
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Boot.Arg("shotdir"),
                        "si_" + name.Replace(" ", "") + "_" + i + "b.jpg"), b.EncodeToJPG(88));
                    line += "<" + x0 + "-" + x1 + "," + (H - y1) + "-" + (H - y0) + "> ";
                }
                yield return null;
            }
            Log("sight  " + name.PadRight(24) + "% of the pixels differ: " + line + "  hidden " + hid / turns + " behind walls, "
                + small / turns + " too small, " + only / turns + " shadow only, of " + of / turns);
            Object.Destroy(a);
            Object.Destroy(b);
        }

        /// <summary>The two-step ink against the old one: same picture?</summary>
        static IEnumerator InkLook(PerfRow r)
        {
            int W = perfW, H = perfH;
            var a = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var b = new Texture2D(W, H, TextureFormat.RGBA32, false);
            void Grab(Texture2D t)
            {
                var was = RenderTexture.active;
                var s = RenderTexture.GetTemporary(W, H, 0);
                Graphics.Blit(perfRt, s);
                RenderTexture.active = s;
                t.ReadPixels(new Rect(0, 0, W, H), 0, 0, false);
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(s);
            }
            float ts = Time.timeScale;
            Time.timeScale = 0;
            yield return null;
            yield return PerfRun(r);
            float ne = r.all;
            Boot.Cam.Render();
            Grab(a);
            InkFeature.Old(true);
            yield return null;
            yield return PerfRun(r);
            float ol = r.all;
            Boot.Cam.Render();
            Grab(b);
            InkFeature.Old(false);
            Time.timeScale = ts;
            yield return null;
            var pa = a.GetRawTextureData<Color32>();
            var pb = b.GetRawTextureData<Color32>();
            int n = 0, big = 0;
            for (int k = 0; k < pa.Length; k++)
            {
                int d = Mathf.Abs(pa[k].r - pb[k].r) + Mathf.Abs(pa[k].g - pb[k].g) + Mathf.Abs(pa[k].b - pb[k].b);
                if (d > 40) n++;
                if (d > 120) big++;
            }
            Log("ink    old " + ol.ToString("0.00") + " ms, two steps " + ne.ToString("0.00") + " ms; pixels that differ: "
                + (n * 100f / pa.Length).ToString("0.000") + "%, strongly " + big);
            string dir = Boot.Arg("shotdir");
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "ink_new.png"), a.EncodeToPNG());
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "ink_old.png"), b.EncodeToPNG());
            Object.Destroy(a);
            Object.Destroy(b);
        }

        static IEnumerator SightAll()
        {
            var w = World.I;
            Vector3 R(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, Locations.LandY(x, z) + y, z));
            Vector3 S(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
            foreach (var (n, p) in new[] { ("shop middle", S(0, 1.6f, 0)), ("shop at the window", S(-4.5f, 1.6f, 4.2f)),
                ("shop in the door", S(0, 1.6f, 4.9f)), ("shop corner", S(6.4f, 1.6f, -4.4f)), ("back room", S(-3f, 1.6f, -8f)),
                ("before the door", S(0, 1.6f, 6.2f)), ("drive", R(-3f, 1.6f, 9.5f)), ("street", R(20f, 1.6f, 14f)),
                ("reef in", R(46f, 1.6f, 2f)), ("reef back", R(43.2f, 1.6f, -7.3f)), ("scales in", R(54.6f, 1.6f, 34.4f)),
                ("before scales", R(54f, 1.6f, 25f)), ("ring road east", R(75f, 1.6f, 14f)), ("harbour road", R(0f, 1.6f, -40f)),
                ("above the shop", R(0, 14f, 26f)), ("hill", R(30f, 1.6f, 120f)) })
                yield return SightLook(n, p);
        }

        /// <summary>What each group of the town costs in this view (-tf_groups 1).</summary>
        static IEnumerator PerfGroups(string name, PerfRow r)
        {
            var f = new PerfRow();
            var by = new Dictionary<string, List<Renderer>>();
            foreach (var m in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!m.enabled) continue;
                string k = PerfGroup(m.transform, World.I.root);
                if (!by.TryGetValue(k, out var l)) by[k] = l = new List<Renderer>();
                l.Add(m);
            }
            foreach (var kv in by)
            {
                if (kv.Value.Count < 20) continue;
                // (with it right before: someone else may use this PC)
                yield return PerfRun(f, 0.12f);
                foreach (var m in kv.Value) m.enabled = false;
                yield return PerfRun(r, 0.12f);
                foreach (var m in kv.Value) m.enabled = true;
                if (f.all - r.all > 0.08f || f.main - r.main > 0.08f)
                    Log("group  " + name.PadRight(18) + kv.Key.PadRight(24) + kv.Value.Count.ToString().PadLeft(6) + " things: "
                        + (f.all - r.all).ToString("0.00") + " ms, processor " + (f.main - r.main).ToString("0.00") + " ms, "
                        + (f.tris - r.tris) / 1000 + "k triangles");
            }
        }

        /// <summary>One view with everything and the same without the grass.</summary>
        static IEnumerator PerfView(string name, PerfRow r)
        {
            yield return new WaitForSeconds(0.25f);
            yield return PerfRun(r, 0.25f);
            string s = PerfText(r);
            float with = r.all;
            Meadow.On = false;
            yield return null;
            yield return PerfRun(r, 0.25f);
            Meadow.On = true;
            Log("place  " + name.PadRight(28) + s + ", grass " + (with - r.all).ToString("0.00") + " ms");
        }

        static IEnumerator PerfPlaces(PerfRow r)
        {
            var w = World.I;
            string locs = Boot.Arg("loc");
            if (locs == null)
            {
                Vector3 R(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, Locations.LandY(x, z) + y, z));
                foreach (var (n, at, look) in new[] { ("hill meadow", R(9f, 0, 196f), R(20f, 0.5f, 170f)), ("trail", R(30f, 0, 120f),
                    R(20f, 1f, 150f)), ("front of the shop", R(-3f, 0, 9.5f), R(40f, 2f, 12f)), ("ring road", R(20f, 0, 14f),
                    R(70f, 1f, 0f)), ("harbour road", R(0f, 0, -40f), R(40f, 1f, -40f)) })
                {
                    yield return LookFrom(at, look);
                    yield return PerfView(n, r);
                    if (Boot.HasArg("groups")) yield return PerfGroups(n, r);
                    else yield return PerfLogic(n);
                }
                yield break;
            }
            Meta.I.xp = 30000;
            foreach (var one in locs.Split(','))
            {
                int loc = int.Parse(one);
                if (w.locId != 0) Cmd(x => x.B(TF.Cmd.Abandon));
                yield return new WaitForSeconds(0.3f);
                Meta.I.board.Insert(0, Jobs.Make(loc, new System.Random(loc), Meta.I.Level));
                Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
                yield return new WaitForSeconds(0.3f);
                Cmd(x => x.B(TF.Cmd.Travel).I(1));
                float until = Time.time + 12f;
                while (w.locId != loc && Time.time < until) yield return null;
                yield return new WaitForSeconds(1.2f);
                HUD.CloseAllPopups();
                Boot.Cam.targetTexture = perfRt;
                Vector3 P(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
                var t = FirstTank();
                if (t != null)
                {
                    var f = t.v.transform.TransformPoint(new Vector3(0.6f, 0, t.v.spec.size.z * 0.5f + 2.6f / t.v.K));
                    yield return LookFrom(f, t.v.transform.position + Vector3.up);
                    yield return PerfView(loc + " tank", r);
                }
                foreach (var ws in w.info.wing)
                {
                    yield return LookFrom(P(Mathf.Clamp(ws.door.x, ws.min.x + 0.45f, ws.max.x - 0.45f), 0, Mathf.Clamp(ws.door.z,
                        ws.min.z + 0.45f, ws.max.z - 0.35f)), P(ws.Center.x, 0.9f, ws.min.z));
                    yield return PerfView(loc + " " + ws.kind, r);
                }
                yield return LookFrom(w.root.TransformPoint(w.info.van) + new Vector3(2.5f, 0, 2.5f), P(0, 1.5f, 0));
                yield return PerfView(loc + " from the van", r);
                yield return PerfLogic(loc.ToString());
            }
        }

        public static IEnumerator Perf()
        {
            string what = Boot.Arg("what") ?? "all";
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(9);
            Session.Host(9, false);
            yield return WaitGame();
            var w = World.I;
            Meta.I.tutorialDone = true;
            w.TestHoldNpc = true;
            HUD.CloseAllPopups();
            if (int.TryParse(Boot.Arg("page"), out int q)) { Options.Quality = q; Options.ApplyDisplay(false); }
            rTris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            rCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            rPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            perfPx = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            perfMpb = new MaterialPropertyBlock();
            Log("card: " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsMemorySize + " MB, " + SystemInfo.graphicsDeviceType
                + ", quality " + Options.Quality + ", edge smoothing " + Urp.msaaSampleCount + "x, shadows to " + Urp.shadowDistance
                + " m, " + Urp.shadowCascadeCount + " steps");
            PerfTarget(1920, 1080);
            var r = new PerfRow();
            Vector3 R(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, Locations.LandY(x, z) + y, z));
            Vector3 S(float x, float y, float z) => w.root.TransformPoint(new Vector3(x, y, z));
            var made = new List<LocalTank>();
            // where the test tanks stand: a back row, two at the sides, two in the middle of the shop
            var spots = new[] { (-1.7f, -4.2f, 0f), (1.7f, -4.2f, 0f), (-5.0f, -4.2f, 0f), (5.0f, -4.2f, 0f), (-2.4f, -0.6f, 0f),
                (2.4f, -0.6f, 0f), (-6.1f, -1.2f, 90f), (6.1f, -1.2f, -90f) };
            var pick = new[] { 0, 2, 18, 6, 20, 8, 12, 22 };
            IEnumerator Shop() { yield return LookFrom(S(0, 0, 4.4f), S(0, 0.9f, -4f)); }
            if (what == "census8")
            {
                yield return Shop();
                for (int i = 0; i < 8; i++)
                {
                    var (x, z, yaw) = spots[i];
                    made.Add(PerfTank(w.root, pick[i], new Vector3(x, 0, z), yaw));
                }
                yield return new WaitForSeconds(0.5f);
                Boot.Cam.Render();
                PerfCensus("shop, 8 tanks");
                int own = 0, cast = 0, both = 0;
                var kinds = new Dictionary<string, int>();
                foreach (var m in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                    if (m.enabled && !m.forceRenderingOff && m.isVisible)
                    {
                        bool o = m.HasPropertyBlock(), c = m.shadowCastingMode != ShadowCastingMode.Off;
                        if (o)
                    {
                        own++;
                        var k = PerfGroup(m.transform, w.root) + " " + m.sharedMaterial.shader.name;
                        kinds.TryGetValue(k, out int n0);
                        kinds[k] = n0 + 1;
                    }
                        if (c) cast++;
                        if (o && c) both++;
                    }
                Log("own values: " + own + ", cast shadows " + cast + ", both " + both);
                foreach (var k in kinds) if (k.Value > 3) Log("  own   " + k.Key.PadRight(60) + k.Value);
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                    if (l.enabled && l.type != LightType.Directional)
                    {
                        kinds.TryGetValue("light", out int n1);
                        kinds["light"] = n1 + 1;
                        if (l.shadows != LightShadows.None)
                        Log("  light with shadows: " + l.name + " in " + (l.transform.parent != null ? l.transform.parent.name : ""));
                    }
                Log("  lights " + (kinds.TryGetValue("light", out int nl) ? nl : 0));
                Log("PERF OK");
                Session.Leave(false);
                yield return new WaitForSeconds(0.3f);
                Application.Quit();
                yield break;
            }
            if (what == "big")
            {
                yield return Shop();
                Sight.On = true;
                Boot.Cam.Render();
                var l = new List<(long t, string s)>();
                foreach (var m in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                {
                    if (!m.enabled || m.forceRenderingOff) continue;
                    var mf = m.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    long t = 0;
                    for (int k = 0; k < mf.sharedMesh.subMeshCount; k++) t += mf.sharedMesh.GetIndexCount(k) / 3;
                    l.Add((t, (t / 1000 + "k").PadLeft(6) + " " + PerfGroup(m.transform, w.root).PadRight(40) + m.name.PadRight(20)
                        + m.bounds.size.ToString("0") + " at " + m.bounds.center.ToString("0")
                        + (GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(Boot.Cam), m.bounds) ? " in view" : "")));
                }
                l.Sort((a, b) => b.t.CompareTo(a.t));
                for (int i = 0; i < 70 && i < l.Count; i++) Log("big " + l[i].s);
                Log("PERF OK");
                Session.Leave(false);
                yield return new WaitForSeconds(0.3f);
                Application.Quit();
                yield break;
            }
            if (what == "census")
            {
                yield return Shop();
                PerfCensus("shop");
                yield return LookFrom(R(-3f, 0, 9.5f), R(40f, 2f, 12f));
                PerfCensus("in front of the shop");
                yield return LookFrom(R(9f, 0, 196f), R(20f, 0.5f, 170f));
                yield return null;
                Boot.Cam.Render();
                PerfCensus("hill meadow");
                Boot.Cam.targetTexture = null;
                Offscreen.Aim(false);
                yield return Boot.Shot("pf_hill");
                Log("PERF OK");
                Session.Leave(false);
                yield return new WaitForSeconds(0.3f);
                Application.Quit();
                yield break;
            }
            if (what == "sight")
            {
                // hiding what can't be seen: with and without, the same picture? The town and the shop full of tanks, or (-tf_from, -tf_to)
                // job places
                yield return Shop();
                yield return new WaitForSeconds(0.5f);
                PerfTarget(960, 540);
                sightViews = sightBad = 0;
                sightWorst = 0;
                if (Boot.Arg("from") == null)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        var (x, z, yaw) = spots[i];
                        made.Add(PerfTank(w.root, pick[i], new Vector3(x, 0, z), yaw));
                    }
                    yield return new WaitForSeconds(1.5f);
                    yield return SightAll();
                }
                else for (int loc = int.Parse(Boot.Arg("from")); loc <= int.Parse(Boot.Arg("to") ?? Boot.Arg("from")); loc++)
                {
                    if (!Locations.IsDayJob(loc)) continue;
                    Meta.I.xp = 30000;
                    if (w.locId != 0)
                    {
                        Cmd(x => x.B(TF.Cmd.Abandon));
                        yield return new WaitForSeconds(0.3f);
                        Cmd(x => x.B(TF.Cmd.Travel).I(0));
                        float back = Time.time + 15f;
                        while (w.locId != 0 && Time.time < back) yield return null;
                        yield return new WaitForSeconds(1f);
                    }
                    Meta.I.board.Insert(0, Jobs.Make(loc, new System.Random(loc), Meta.I.Level));
                    Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(x => x.B(TF.Cmd.Travel).I(1));
                    float until = Time.time + 15f;
                    while (w.locId != loc && Time.time < until) yield return null;
                    yield return new WaitForSeconds(1.5f);
                    HUD.CloseAllPopups();
                    int k = 0;
                    if (w.locId != loc)
                    {
                        Log("sight: never got to place " + loc + " (still at " + w.locId + ")");
                        sightBad++;
                        continue;
                    }
                    foreach (var t in w.tanks.Values)
                    {
                        if (k++ >= 3) break;
                        var f = t.v.transform.TransformPoint(new Vector3(0, 0, t.v.spec.size.z * 0.5f + 1.6f / t.v.K));
                        f.y = t.v.transform.position.y + 1.6f;
                        yield return SightLook(loc + " tank " + k, f, 6);
                    }
                    yield return SightLook(loc + " van", w.root.TransformPoint(w.info.van) + new Vector3(2.5f, 1.7f, 2.5f), 6);
                    if (w.npcs.Count > 0) foreach (var n in w.npcs.Values)
                    {
                        if (n != null) yield return SightLook(loc + " somebody", n.transform.position + Vector3.up * 2.2f, 6);
                        break;
                    }
                }
                Log("sight: " + sightViews + " views, " + sightBad + " differ, worst " + sightWorst.ToString("0.00") + "%");
                Log(sightBad == 0 ? "SIGHT OK" : "SIGHT FAIL");
                Boot.Cam.targetTexture = null;
                Session.Leave(false);
                yield return new WaitForSeconds(0.3f);
                Application.Quit();
                yield break;
            }
            if (what == "places")
            {
                yield return PerfPlaces(r);
                Log("PERF OK");
                Boot.Cam.targetTexture = null;
                Session.Leave(false);
                yield return new WaitForSeconds(0.3f);
                Application.Quit();
                yield break;
            }
            if (what == "tank")
            {
                yield return Shop();
                yield return PerfRun(r);
                Log("view   empty shop            " + PerfText(r));
                for (int i = 0; i < Scapes.All.Length; i++)
                {
                    var t = PerfTank(w.root, i, new Vector3(0, 0, 0.9f), 0);
                    yield return new WaitForSeconds(0.3f);
                    yield return LookFrom(S(0, 0, 3.0f), S(0, 1.0f, 0));
                    yield return PerfRun(r, 0.25f);
                    Log("tank   " + (i + " " + Scapes.All[i].name).PadRight(22) + PerfText(r) + ", model " + Tris(t) / 1000 + "k");
                    Object.Destroy(t.gameObject);
                    yield return null;
                }
                Log("PERF OK");
                Session.Leave(false);
                yield return new WaitForSeconds(0.3f);
                Application.Quit();
                yield break;
            }
            yield return Shop();
            yield return new WaitForSeconds(0.5f);
            for (int n = 0; n <= 8; n++)
            {
                if (n > 0)
                {
                    var (x, z, yaw) = spots[n - 1];
                    made.Add(PerfTank(w.root, pick[n - 1], new Vector3(x, 0, z), yaw));
                    yield return null;
                }
                if (n != 0 && n != 1 && n != 2 && n != 4 && n != 8) continue;
                yield return new WaitForSeconds(0.5f);
                yield return PerfRun(r);
                Log("view   " + ("shop, " + n + " tanks").PadRight(22) + PerfText(r));
                yield return PerfLogic("shop, " + n + " tanks");
            }
            Boot.Cam.targetTexture = null;
            Offscreen.Aim(false);
            yield return Boot.Shot("pf_shop8");
            Boot.Cam.targetTexture = perfRt;
            IEnumerator Parts(string name)
            {
                var full = new PerfRow();
                yield return PerfRun(full);
                Log("parts  " + name + ", everything on: " + PerfText(full));
                var cd = Boot.Cam.GetComponent<UniversalAdditionalCameraData>();
                var urp = Urp;
                int ms = urp.msaaSampleCount, sc = urp.shadowCascadeCount;
                var sun = Boot.Sun.shadows;
                var aa = cd.antialiasing;
                float far = Boot.Cam.farClipPlane;
                var feats = PerfFeats();
                IEnumerator Without(string part, System.Action off, System.Action on)
                {
                    off();
                    yield return PerfRun(r, 0.3f);
                    on();
                    Log("parts  - " + part.PadRight(26) + PerfText(r) + "   saves " + (full.all - r.all).ToString("0.00") + " ms ("
                        + Mathf.RoundToInt((full.all - r.all) / full.all * 100) + "%)");
                }
                yield return Without("no sun shadows", () => Boot.Sun.shadows = LightShadows.None, () => Boot.Sun.shadows = sun);
                yield return Without("one shadow step", () => urp.shadowCascadeCount = 1, () => urp.shadowCascadeCount = sc);
                yield return Without("no 4x edge smoothing", () =>
                {
                    urp.msaaSampleCount = 1;
                    PerfTarget(perfW, perfH);
                }, () => { urp.msaaSampleCount = ms; PerfTarget(perfW, perfH); });
                yield return Without("no SMAA", () => cd.antialiasing = AntialiasingMode.None, () => cd.antialiasing = aa);
                foreach (var f in feats) yield return Without("no " + f.name, () => f.SetActive(false), () => f.SetActive(true));
                yield return Without("no ink, no SSAO", () =>
                {
                    foreach (var f in feats) f.SetActive(false);
                }, () =>
                {
                    foreach (var f in feats) f.SetActive(true);
                });
                yield return Without("no colour grading / bloom", () => cd.renderPostProcessing = false,
                    () => cd.renderPostProcessing = true);
                var nat = new List<Renderer>();
                foreach (var m in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                    if (m.enabled && m.sharedMaterial != null && m.sharedMaterial.shader.name == "TF/Natural")
                        nat.Add(m);
                yield return Without("natural pieces hidden", () =>
                {
                    foreach (var m in nat) m.enabled = false;
                }, () =>
                {
                    foreach (var m in nat) m.enabled = true;
                });
                yield return Without("natural without own values", () =>
                {
                    foreach (var m in nat) { m.GetPropertyBlock(perfMpb); m.SetPropertyBlock(null); }
                }, () =>
                {
                    foreach (var m in nat)
                    {
                        var ds = m.GetComponentInParent<DirtSurface>();
                        if (ds != null) ds.Apply();
                    }
                });
                var cast = nat.FindAll(m => m.shadowCastingMode != ShadowCastingMode.Off);
                yield return Without("natural without shadows", () =>
                {
                    foreach (var m in cast) m.shadowCastingMode = ShadowCastingMode.Off;
                }, () =>
                {
                    foreach (var m in cast) m.shadowCastingMode = ShadowCastingMode.On;
                });
                var tanks = new List<Renderer>();
                foreach (var t in Object.FindObjectsByType<TankView>(FindObjectsInactive.Exclude))
                    foreach (var m in t.GetComponentsInChildren<Renderer>())
                        if (m.enabled) tanks.Add(m);
                yield return Without("no tanks at all", () =>
                {
                    foreach (var m in tanks) m.enabled = false;
                }, () =>
                {
                    foreach (var m in tanks) if (m != null) m.enabled = true;
                });
                var town = new List<Renderer>();
                var tr = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
                foreach (var t in tr) if (t.name == "Town" && t.parent == w.root)
                    foreach (var m in t.GetComponentsInChildren<Renderer>()) if (m.enabled) town.Add(m);
                yield return Without("town hidden (" + town.Count + ")", () =>
                {
                    foreach (var m in town) m.enabled = false;
                }, () =>
                {
                    foreach (var m in town) if (m != null) m.enabled = true;
                });
                yield return Without("nothing beyond 60 m", () => Boot.Cam.farClipPlane = 60, () => Boot.Cam.farClipPlane = far);
            }
            yield return InkLook(r);
            if (what == "all" || what == "parts") yield return Parts("shop, 8 tanks");
            if (what == "parts")
            {
                Log("PERF OK");
                Boot.Cam.targetTexture = null;
                Session.Leave(false);
                yield return new WaitForSeconds(0.3f);
                Application.Quit();
                yield break;
            }
            foreach (var (x, y) in new[] { (2560, 1440), (3840, 2160), (320, 180) })
            {
                PerfTarget(x, y);
                yield return PerfRun(r);
                Log("size   " + (x + "x" + y).PadRight(22) + PerfText(r));
            }
            PerfTarget(1920, 1080);
            int q0 = Options.Quality;
            for (int i = 0; i < 4; i++)
            {
                Options.Quality = i;
                Options.ApplyDisplay(false);
                PerfTarget(1920, 1080);
                yield return PerfRun(r);
                Log("level  " + ("quality " + i).PadRight(22) + PerfText(r));
            }
            Options.Quality = q0;
            Options.ApplyDisplay(false);
            PerfTarget(1920, 1080);
            for (int i = 0; i < 4; i++)
            {
                Options.Quality = i;
                Options.ApplyDisplay(false);
                PerfTarget(1920, 1080);
                yield return null;
                yield return new WaitForSeconds(0.3f);
                for (int k = 0; k < 2; k++) Boot.Cam.Render();
                var shot = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
                var was = RenderTexture.active;
                var tmp = RenderTexture.GetTemporary(1920, 1080, 0);
                Graphics.Blit(perfRt, tmp);
                RenderTexture.active = tmp;
                shot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0, false);
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(tmp);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Boot.Arg("shotdir"), "pq_" + i + ".jpg"), shot.EncodeToJPG(92));
                Object.Destroy(shot);
            }
            Options.Quality = q0;
            Options.ApplyDisplay(false);
            PerfTarget(1920, 1080);
            foreach (var t in made) Object.Destroy(t.gameObject);
            yield return null;
            var views = new (string, Vector3, Vector3)[] { ("Reef & Ripple", R(46f, 0, 3f), R(47f, 1f, -6f)),
                ("Reef, show tanks", R(43.2f, 0, -7.3f), R(42.4f, 1.1f, -10f)), ("Scales & Tails", R(54.6f, 0, 34.4f), R(60f, 1.1f, 32f)),
                ("in front of the shop", R(-3f, 0, 9.5f), R(40f, 2f, 12f)), ("ring road", R(20f, 0, 14f), R(70f, 1f, 0f)) };
            foreach (var (name, at, look) in views)
            {
                yield return LookFrom(at, look);
                yield return new WaitForSeconds(0.5f);
                yield return PerfRun(r);
                Log("view   " + name.PadRight(22) + PerfText(r));
                Boot.Cam.targetTexture = null;
                Offscreen.Aim(false);
                yield return Boot.Shot("pf_" + name.Replace(" ", "").Replace("&", "").Replace(",", ""));
                Boot.Cam.targetTexture = perfRt;
                yield return PerfLogic(name);
                if (what == "all" && name == "in front of the shop") yield return Parts(name);
            }
            Boot.Cam.targetTexture = null;
            Offscreen.Aim(false);
            Log("PERF OK");
            Session.Leave(false);
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
        }
    }
}
