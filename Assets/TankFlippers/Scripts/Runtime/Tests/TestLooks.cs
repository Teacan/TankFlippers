using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Pictures and checks of models: asset packs, decor, outlines, tank shapes, carrying.</summary>
    public static partial class TestBot
    {
        /// <summary>Carrying: a box and a tank box with both hands, the bucket / suitcase / gravel sack / fish bag by
        /// the handle, decor, a plant and gear in one hand. First person (cy..a) and seen from outside (cy..b).</summary>
        public static IEnumerator CarryTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(4);
            Session.Host(4, false);
            yield return WaitGame();
            var w = World.I;
            ItemDef First(ItemCat c, System.Func<ItemDef, bool> okf = null)
            {
                foreach (var d in ItemDB.InCat(c)) if (okf == null || okf(d)) return d;
                return null;
            }
            var heater = First(ItemCat.Equipment);
            var ship = First(ItemCat.Decor, d => d.name == "Pirate Ship");
            if (ship == null) ship = First(ItemCat.Decor);
            var items = new System.Collections.Generic.List<(string, int, int, int)>
            {
                ("box", ItemDB.Package, 0, 0), ("tankbox", ItemDB.TankStd, -1, 0), ("bucket", ItemDB.Bucket, -1, 0),
                ("case", ItemDB.TableCase, -1, 0),
                ("sack", ItemDB.GravelFirst, -1, 0), ("fishbag", ItemDB.FishBag, 0, 1), ("ship", ship.id, -1, 0),
                ("fern", First(ItemCat.Plant).id, -1, 0), ("heater", heater.id, -1, 0),
            };
            var pl = NetPlayer.Local;
            var stand = PlayerController.I.transform.position;
            float yaw = pl.yaw;
            var F = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var R = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var cam = PlayerController.Cam;
            int mask = cam.cullingMask;
            bool ok = true;
            int n = 0;
            foreach (var (name, id, content, count) in items)
            {
                n++;
                string tag = "cy" + n.ToString("00");
                yield return LookFrom(stand, stand + F * 3f + Vector3.up * 1.25f);
                var p = w.S_SpawnProp(id, stand + F + Vector3.up, Quaternion.identity, false, -1, -1, 0, 0, content, count,
                    NetBoot.LocalId);
                yield return new WaitForSeconds(0.8f);
                var s = Carry.Of(p);
                Carry.FirstPersonHands(cam.transform, p, out var hr, out var hl, out bool two);
                // the hands really touch it: the palm / fist sits on the item's bounds (+ a little slack)
                var inv = Quaternion.Inverse(p.T.rotation);
                float Gap(Carry.Hand h, bool fist)
                {
                    var at = h.wrist + h.rot * (fist ? ArmRig.FistCentre : new Vector3(0, -0.016f, 0.046f) * ArmRig.HandScale);
                    var l = inv * (at - p.T.position);
                    var q = Vector3.Max(s.min, Vector3.Min(s.max, l));
                    return (l - q).magnitude;
                }
                float gr = Gap(hr, s.style == CarryStyle.Handle), gl = two ? Gap(hl, false) : 0f;
                var vp = cam.WorldToViewportPoint(hr.wrist);
                bool seen = vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1;
                bool good = gr < 0.03f && gl < 0.03f && (s.style == CarryStyle.Two) == two;
                if (!good) ok = false;
                Log("carry " + name + ": style " + s.style + " size " + s.Size.ToString("F2") + " two hands " + two + " gap R "
                    + gr.ToString("F3") + " L " + gl.ToString("F3") + " right hand on screen " + seen + (good ? "" : "  BAD"));
                yield return Boot.Shot(tag + "a_" + name);
                if (name == "bucket")
                {
                    // swing it: a quick turn of the view, the bucket lags behind and swings, then settles
                    float maxTilt = 0;
                    float pitch0 = -Mathf.Atan2(1.25f - NetPlayer.EyeH, 3f) * Mathf.Rad2Deg;
                    bool shot = false;
                    for (float t = 0; t < 1.2f; t += Time.deltaTime)
                    {
                        // a brisk mouse turn: 100 degrees in 0.35 s, eased
                        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.35f));
                        PlayerController.I.Teleport(stand, yaw + 100f * k, pitch0);
                        maxTilt = Mathf.Max(maxTilt, Vector3.Angle(p.T.up, Vector3.up));
                        if (!shot && t > 0.4f) { shot = true; yield return Boot.Shot(tag + "d_bucket_swing"); }
                        yield return null;
                    }
                    yield return new WaitForSeconds(2.5f);
                    float settled = Vector3.Angle(p.T.up, Vector3.up);
                    bool swung = maxTilt > 3f && settled < 2f;
                    if (!swung) ok = false;
                    Log("bucket swing: max tilt " + maxTilt.ToString("F1") + " deg, after 3 s " + settled.ToString("F1") + " deg"
                        + (swung ? "" : "  BAD"));
                }
                if (name == "box" || name == "bucket" || name == "fern")
                {
                    // looking down at it
                    yield return LookFrom(stand, stand + F * 1.2f);
                    yield return new WaitForSeconds(0.3f);
                    yield return Boot.Shot(tag + "c_" + name + "_down");
                }
                // from outside: the same carry other players see
                Carry.ShowSelf = true;
                foreach (var r in pl.rig.rends) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                cam.cullingMask = mask | (1 << Layers.LocalPlayer);
                PlayerController.CamOverride = true;
                if (ViewModel.I != null) ViewModel.I.hideModel = true;
                PlayerController.CamPos = stand + F * 1.35f + R * 0.75f + Vector3.up * 1.4f;
                PlayerController.CamRot = Quaternion.LookRotation(stand + Vector3.up * 1.0f - PlayerController.CamPos);
                yield return new WaitForSeconds(0.9f);
                yield return Boot.Shot(tag + "b_" + name + "_3p");
                PlayerController.CamOverride = false;
                if (ViewModel.I != null) ViewModel.I.hideModel = false;
                cam.cullingMask = mask;
                foreach (var r in pl.rig.rends) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                Carry.ShowSelf = false;
                w.S_RemoveProp(p);
                yield return new WaitForSeconds(0.3f);
            }
            Log(ok ? "CARRY OK" : "CARRY FAIL");
            Application.Quit();
        }

        /// <summary>Gallery of the art baked from Asset Store packs (cars, trees, plants, ship decor): rows with name
        /// labels outside the town, one shot per family (gp01..). Prints PACKS OK with the counts.</summary>
        public static IEnumerator PacksTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            HUD.CloseAllPopups();
            PlayerTools.I.SetTool(ToolId.Hands);
            if (ViewModel.I != null) ViewModel.I.gameObject.SetActive(false);
            if (HUD.I != null) HUD.I.canvas.enabled = false;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            // a stage high above the town (no hills or houses in the way), lit by the same sun
            var root = new GameObject("PackGallery").transform;
            root.position = new Vector3(0, 400, 0);
            var stage = new MB();
            stage.Box(new Vector3(0, -0.05f, -20), new Vector3(160, 0.1f, 120), Mats.C32("6fc05a"));
            Mats.MakeObj("Stage", stage.ToMesh("stage"), Mats.Vertex, root);
            Transform last = null;
            Log("pack meshes " + PackArt.Count + ", cars " + PackArt.Cars.Count);
            int page = 0;
            IEnumerator Row(string title, List<Mesh> ms, float gap, int perRow, float camH, float camD, int maxRows = 99)
            {
                if (ms.Count == 0) { Log(title + ": none"); yield break; }
                page++;
                if (last != null) Object.Destroy(last.gameObject);
                var pr = new GameObject(title).transform;
                pr.SetParent(root, false);
                last = pr;
                int rows = Mathf.Min(maxRows, (ms.Count + perRow - 1) / perRow);
                var rowGo = new GameObject[rows];
                for (int r = 0; r < rows; r++)
                {
                    rowGo[r] = new GameObject("Row" + r);
                    rowGo[r].transform.SetParent(pr, false);
                    rowGo[r].SetActive(false);
                }
                for (int i = 0; i < ms.Count && i / perRow < rows; i++)
                {
                    int r = i / perRow, c = i % perRow;
                    int n = Mathf.Min(perRow, ms.Count - r * perRow);
                    var pos = new Vector3(((n - 1) * 0.5f - c) * gap, 0, 0);
                    var go = Mats.MakeObj(ms[i].name, ms[i], Mats.Vertex, rowGo[r].transform);
                    go.transform.localPosition = pos;
                    go.transform.localRotation = Quaternion.Euler(0, 200, 0);
                    string label = ms[i].name.Replace("_Spring", "").Replace("_Fall", "");
                    Locations.Label(rowGo[r].transform, label, pos + new Vector3(0, 0.02f, gap * 0.45f), 0,
                        Mathf.Clamp(gap * 0.13f, 0.1f, 0.8f), Color.white);
                }
                for (int r = 0; r < rows; r++)
                {
                    for (int k = 0; k < rows; k++) rowGo[k].SetActive(k == r);
                    var eye = pr.TransformPoint(new Vector3(0, camH, camD));
                    var at = pr.TransformPoint(new Vector3(0, camH * 0.3f, 0));
                    PlayerController.ViewPos = eye;
                    PlayerController.ViewRot = Quaternion.LookRotation(at - eye);
                    PlayerController.ViewOn = true;
                    yield return new WaitForSeconds(0.5f);
                    yield return Boot.Shot("gp" + page.ToString("00") + "_" + title + "_r" + r);
                }
            }
            var carMs = new List<Mesh>();
            foreach (var c in PackArt.Cars) carMs.Add(c.full);
            yield return Row("cars", carMs, 4.6f, 7, 2.6f, 7f);
            yield return Row("trees_spring", PackArt.Family("Tree_", "_Spring"), 6.5f, 8, 3.5f, 12.5f);
            yield return Row("trees_fall", PackArt.Family("Tree_", "_Fall"), 6.5f, 8, 3.5f, 12.5f, 2);
            yield return Row("trunks", PackArt.Family("TreeTrunk_"), 5f, 10, 3f, 12f);
            var bushes = new List<Mesh>(PackArt.Family("Bush_"));
            bushes.AddRange(PackArt.Family("Plant_"));
            bushes.AddRange(PackArt.Family("Log_"));
            bushes.AddRange(PackArt.Family("Stick"));
            yield return Row("bushes_logs", bushes, 2.6f, 10, 1.5f, 6.5f);
            yield return Row("grass", PackArt.Family("Grass_"), 1.0f, 14, 0.8f, 3.6f);
            yield return Row("flowers", PackArt.Family("Flower_"), 0.9f, 12, 0.7f, 2.9f);
            var small = new List<Mesh>(PackArt.Family("Mashroom_"));
            small.AddRange(PackArt.Family("Foliage_"));
            yield return Row("mushrooms_foliage", small, 0.9f, 12, 0.7f, 2.9f);
            yield return Row("ship_decor", PackArt.Family("Ocean_"), 1.2f, 8, 1.6f, 6f);
            PlayerController.ViewOn = false;
            if (ViewModel.I != null) ViewModel.I.gameObject.SetActive(true);
            if (HUD.I != null) HUD.I.canvas.enabled = true;
            RenderSettings.fog = fog;
            yield return Finish(PackArt.Count > 0 ? "PACKS OK" : "PACKS FAIL (nothing imported)");
        }

        /// <summary>The crystal / mineral / shell / coral / rock decor: every new model in the biggest shop tank, seen
        /// from outside and by a tiny diver (de01..de06), and listed in the shop.</summary>
        public static IEnumerator DecorTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            HUD.CloseAllPopups();
            var t = WetTank();
            if (t == null) { yield return Finish("DECOR FAIL (no tank)"); yield break; }
            var tv = t.v;
            // -tf_page 1: the ocean decor (Ocean Assets pack models where they are baked)
            bool ocean = Boot.Arg("page", "0") == "1";
            PM[] models = ocean
                ? new[] { PM.ShipWreck, PM.TreasureChest, PM.Anemone, PM.PirateShip, PM.Submarine, PM.SeaMine, PM.SeaBase, PM.OldChest,
                    PM.Rowboat, PM.Buoy, PM.ReefCoral, PM.CoralSprig, PM.SeaGrass }
                : new[] { PM.Geode, PM.CrystalCluster, PM.QuartzSpire, PM.MineralRock, PM.ClamShell, PM.Conch, PM.Scallops, PM.Starfish,
                    PM.TableCoral, PM.TubeCoral, PM.PillarRocks, PM.MossyBoulder, PM.WhaleBones,
                            PM.PlateCoral, PM.FingerCoral, PM.GemNode, PM.CrystalShard, PM.CopperNode, PM.Sandstone, PM.BeastSkull };
            int fromPack = 0;
            foreach (var m in models)
                if (Resources.Load<Mesh>("Pandazole/" + m) != null || Resources.Load<Mesh>("PackArt/Props/" + m) != null)
                    fromPack++;
            Log("models from the packs: " + fromPack + "/" + models.Length);
            int listed = 0, magenta = 0;
            foreach (var m in models)
            {
                foreach (var d in ItemDB.All) if (d.model == m && !d.hidden && (d.cat == ItemCat.Decor || d.cat == ItemCat.Plant))
                {
                    listed++;
                    break;
                }
                var mesh = PropArt.Get(m);
                foreach (var c in mesh.colors32) if (c.r == 255 && c.g == 0 && c.b == 255) { magenta++; break; }
                var b = mesh.bounds;
                Log(m + " bounds " + b.size.ToString("0.000") + " verts " + mesh.vertexCount);
            }
            // hide what's in there and lay the new decor out in three rows
            foreach (Transform c in tv.decorRoot) c.gameObject.SetActive(false);
            var hx = tv.spec.size.x * 0.5f - 0.09f;
            for (int i = 0; i < models.Length; i++)
            {
                int row = i / 7, col = i % 7, n = row < 2 ? 7 : models.Length - 14;
                if (ocean)
                {
                    row = i < 6 ? 0 : 2;
                    col = i < 6 ? i : i - 6;
                    n = i < 6 ? 6 : 7;
                }
                var pv = PropView.Create(models[i], tv.decorRoot, false, false);
                float x = Mathf.Lerp(-hx, hx, n == 1 ? 0.5f : col / (float)(n - 1)) + (row == 1 ? 0.03f : 0f);
                pv.transform.localPosition = new Vector3(x, tv.baseY, (row - 1) * tv.spec.size.z * 0.27f + 0.02f);
                pv.transform.localRotation = Quaternion.Euler(0, -10f + i * 9f, 0);
                pv.transform.localScale = Vector3.one * (ocean ? 0.62f : 0.8f);
            }
            // close-ups from outside through the front glass (free camera)
            var shotsOut = new (Vector3 eye, Vector3 at, string n)[]
            {
                (new Vector3(0, tv.baseY + 0.2f, tv.spec.size.z * 0.5f + 0.75f), new Vector3(0, tv.baseY + 0.05f, 0),
                    (ocean ? "oc" : "de") + "01_front"),
                (new Vector3(-hx * 0.55f, tv.baseY + 0.12f, tv.spec.size.z * 0.5f + 0.1f),
                    new Vector3(-hx * 0.55f, tv.baseY + 0.04f, -0.02f), (ocean ? "oc" : "de") + "02_left"),
                (new Vector3(hx * 0.55f, tv.baseY + 0.12f, tv.spec.size.z * 0.5f + 0.1f), new Vector3(hx * 0.55f, tv.baseY + 0.04f, -0.02f),
                    (ocean ? "oc" : "de") + "03_right"),
            };
            PlayerTools.I.SetTool(ToolId.Hands);
            if (ViewModel.I != null) ViewModel.I.hideModel = true;
            foreach (var v in shotsOut)
            {
                var pe = tv.transform.TransformPoint(v.eye);
                var pa = tv.transform.TransformPoint(v.at);
                PlayerController.ViewPos = pe;
                PlayerController.ViewRot = Quaternion.LookRotation(pa - pe);
                PlayerController.ViewOn = true;
                yield return new WaitForSeconds(1.1f);
                yield return Boot.Shot(v.n);
            }
            PlayerController.ViewOn = false;
            if (ViewModel.I != null) ViewModel.I.hideModel = false;
            yield return new WaitForSeconds(0.6f);
            // tiny: see it all from the gravel
            yield return FaceTank(t, 1.2f, -0.05f);
            PlayerTools.I.SetTool(ToolId.Shrink);
            yield return new WaitForSeconds(0.6f);
            In.FakeRMBFrame = Time.frameCount + 1;
            yield return new WaitForSeconds(1.6f);
            bool dove = w.TinyState(NetBoot.LocalId) == World.TinyTank;
            float gy = tv.baseY + 0.07f;
            yield return TinyLook(tv.transform.TransformPoint(new Vector3(-hx * 0.2f, gy, tv.spec.size.z * 0.42f)),
                tv.transform.TransformPoint(new Vector3(-hx * 0.75f, tv.baseY + 0.04f, -tv.spec.size.z * 0.15f)));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot((ocean ? "oc" : "de") + "04_tiny_left");
            yield return TinyLook(tv.transform.TransformPoint(new Vector3(hx * 0.2f, gy, tv.spec.size.z * 0.42f)),
                tv.transform.TransformPoint(new Vector3(hx * 0.75f, tv.baseY + 0.04f, -tv.spec.size.z * 0.1f)));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot((ocean ? "oc" : "de") + "05_tiny_right");
            yield return TinyLook(tv.transform.TransformPoint(new Vector3(0, tv.baseY + 0.03f, 0.02f)),
                tv.transform.TransformPoint(new Vector3(hx * 0.3f, tv.baseY + 0.12f, -tv.spec.size.z * 0.3f)));
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot((ocean ? "oc" : "de") + "06_tiny_up");
            Log("listed " + listed + "/" + models.Length + " placeholder meshes " + magenta + " dove " + dove);
            yield return Finish(listed == models.Length && magenta == 0 && dove ? "DECOR OK" : "DECOR FAIL");
        }

        /// <summary>Outline shimmer: the camera creeps sideways a few millimetres per shot with the world frozen; the
        /// shots are compared by Tools/flicker.py (pixels that change between neighbouring shots).</summary>
        public static IEnumerator OutlineTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var root = World.I.root;
            Meta.I.tutorialDone = true;
            World.I.S_Meta();
            World.I.Flush();
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            var views = new (Vector3 p, Vector3 t, string n)[]
            {
                (new Vector3(8f, 1.7f, 13.6f), new Vector3(70f, 1.0f, 16.5f), "street"),
                (new Vector3(-31.5f, 1.7f, -2f), new Vector3(-31.5f, 0.4f, 45f), "avenue"),
                (new Vector3(-20f, 7f, 8f), new Vector3(30f, 0f, 30f), "high"),
                (new Vector3(1.5f, 1.6f, 4.0f), new Vector3(-2f, 0.9f, -2.5f), "shop"),
            };
            foreach (var v in views)
            {
                var p = root.TransformPoint(v.p);
                var t = root.TransformPoint(v.t);
                var rot = Quaternion.LookRotation(t - p);
                var right = rot * Vector3.right;
                PlayerController.ViewPos = p;
                PlayerController.ViewRot = rot;
                PlayerController.ViewOn = true;
                yield return new WaitForSeconds(1.0f);
                Time.timeScale = 0f;
                for (int i = 0; i < 6; i++)
                {
                    PlayerController.ViewPos = p + right * (i * 0.004f) + Vector3.up * (i * 0.0015f);
                    for (int f = 0; f < 3; f++) yield return null;
                    yield return Boot.Shot("o_" + v.n + "_" + i);
                }
                Time.timeScale = 1f;
            }
            PlayerController.ViewOn = false;
            yield return Finish("OUTLINE SHOTS DONE");
        }

        /// <summary>Glass Act tank shapes: spec save round trip, old order format, every shape built in the shop (z01, z02),
        /// rays hit bent glass from outside and inside, the unrolled dirt mapping, sponging a bow front, the designer (z03..z06).</summary>
        public static IEnumerator ShapesTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(3);
            Session.Host(3, false);
            yield return WaitGame();
            var w = World.I;
            var root = w.root;
            Meta.I.tutorialDone = true;
            Meta.I.money = 50000;
            w.S_Meta();
            w.Flush();
            // ---- save round trip + both order formats
            bool io = true;
            for (int sh = 0; sh < TankShape.Count; sh++)
            {
                var s0 = ItemDB.CustomSpec(ItemDB.PackSpec(1.35f, 0.65f, 0.55f, 2, 1, 3, sh), 5);
                var wr = new W();
                World.WriteSpec(wr, s0);
                var back = World.ReadSpec(new R(wr.ToArray()));
                if (back.shape != sh || back.frame != 2 || Mathf.Abs(back.size.x - 1.35f) > 0.01f || Mathf.Abs(back.size.z - 0.55f) > 0.01f)
                    io = false;
            }
            var v1 = ItemDB.CustomSpec(6 | 3 << 5 | 2 << 9 | 1 << 13 | 1 << 16 | 1 << 19, 1); // a first-format order (1.2 x 0.55 x 0.45)
            bool oldOk = Mathf.Abs(v1.size.x - 1.2f) < 0.01f && Mathf.Abs(v1.size.y - 0.55f) < 0.01f && Mathf.Abs(v1.size.z - 0.45f) < 0.01f
                && v1.shape == 0;
            var huge = ItemDB.CustomSpec(ItemDB.PackSpec(5.5f, 2.2f, 2.6f, 0, 1, 0, TankShape.Round), 1);
            bool bigOk = huge.size.x > 5.4f && huge.standHeight + huge.size.y < 3.3f && ItemDB.Litres(huge) > 20000f;
            Log("shapes io " + io + " v1 " + oldOk + " big " + bigOk + " (" + Mathf.RoundToInt(ItemDB.Litres(huge)) + " l, $"
                + ItemDB.CustomPrice(ItemDB.PackSpec(5.5f, 2.2f, 2.6f, 0, 1, 0, TankShape.Round)) + ")");

            // ---- every shape in the shop
            foreach (var id in new List<int>(w.tanks.Keys)) { w.E(Op.TankRemove).I(id); w.Commit(); }
            var made = new List<TankRt>();
            float[] xs = { -5.0f, -2.3f, 0.4f, 3.1f };
            for (int sh = 1; sh < TankShape.Count + 1; sh++)
            {
                int shape = sh % TankShape.Count;
                int k = (sh - 1) % 4;
                float z = sh <= 4 ? -2.6f : 1.2f;
                var spec = ItemDB.CustomSpec(ItemDB.PackSpec(1.05f, 0.55f, 0.42f, (sh * 3) % 7, 1 + sh % 4, 1 + sh % 5, shape), 10 + sh);
                spec.substrate = sh * 3 % FloorArt.Land;
                made.Add(w.S_SpawnTank(spec, new Vector3(xs[k], 0, z), 0, 0.9f, 0.05f, Water.Fresh, 40 + sh, 150, true));
            }
            yield return new WaitForSeconds(1.2f);
            yield return Aerial(root.TransformPoint(new Vector3(-0.9f, 2.9f, 4.6f)), root.TransformPoint(new Vector3(-0.9f, 0.6f, -2.2f)),
                "z01_shapes_shop");
            yield return Aerial(root.TransformPoint(new Vector3(-6.2f, 2.2f, -0.6f)), root.TransformPoint(new Vector3(0.5f, 0.7f, -0.6f)),
                "z02_shapes_side");
            for (int i = 0; i < made.Count; i++)
            {
                var t = made[i].v;
                var c = t.transform.position + Vector3.up * (t.glassBottom + t.spec.size.y * 0.3f);
                var e = TankShape.Extents(t.spec.shape, t.spec.size);
                var stand = t.transform.position + new Vector3(0.5f, 0, 0.95f).normalized * (Mathf.Max(e.x, e.y) + 0.75f);
                yield return LookFrom(stand, c);
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("zs" + i + "_" + TankShape.Names[t.spec.shape].Replace(" ", ""));
            }

            // ---- the bow front: rays, mapping, sponge
            var bow = made[0];
            var tv = bow.v;
            var front = tv.panes[0];
            var apex =
                tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + tv.spec.size.y * 0.5f,
                    TankShape.Extents(TankShape.Bow, tv.spec.size).y));
            var outDir = tv.transform.forward;
            bool hitOut =
                Physics.Raycast(apex + outDir * 0.8f, -outDir, out var ho, 1.5f, 1 << Layers.Glass, QueryTriggerInteraction.Ignore)
                    && ho.collider.GetComponent<DirtSurface>() == front && ho.point.z > apex.z - 0.05f;
            bool hitIn = Physics.Raycast(tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + 0.3f, 0)), outDir, out var hi, 1.5f,
                1 << Layers.Glass, QueryTriggerInteraction.Ignore) && hi.collider.GetComponent<DirtSurface>() == front;
            float midX = front.ToLocal(apex).x;
            var corner = tv.transform.TransformPoint(new Vector3(tv.spec.size.x * 0.5f, tv.glassBottom + 0.2f, tv.spec.size.z * 0.5f));
            float endX = front.ToLocal(corner).x;
            bool mapOk = Mathf.Abs(midX) < 0.03f && Mathf.Abs(endX - front.size.x * 0.5f) < 0.04f && front.size.x > tv.spec.size.x + 0.01f;
            var nrm = TankView.GlassOutward(front,
                tv.transform.TransformPoint(new Vector3(tv.spec.size.x * 0.4f, tv.glassBottom + 0.3f, 0.3f)));
            Log("bow rays out " + hitOut + " in " + hitIn + " map mid " + midX.ToString("F3") + " end " + endX.ToString("F3") + "/"
                + (front.size.x * 0.5f).ToString("F3") + " normal " + nrm);
            float c0 = front.LayerClean01(1);
            yield return LookFrom(tv.transform.TransformPoint(new Vector3(0.1f, 0, tv.spec.size.z * 0.5f + 1.0f)), apex);
            PlayerTools.I.SetTool(ToolId.Sponge);
            yield return new WaitForSeconds(0.4f);
            In.FakeLMB = true;
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                float x = Mathf.Sin(t * 5f) * 0.4f;
                var p = tv.transform.TransformPoint(new Vector3(x, tv.glassBottom + tv.spec.size.y * (0.45f + 0.2f * Mathf.Sin(t * 1.7f)),
                    tv.spec.size.z * 0.5f + 0.18f * (1f - x * x / 0.3f)));
                PlayerController.I.LookAtPoint(p);
                yield return null;
            }
            yield return Boot.Shot("z03_bow_sponge");
            In.FakeLMB = false;
            float c1 = front.LayerClean01(1);
            bool sponged = c1 > c0 + 0.02f;
            Log("bow sponge outer layer " + c0.ToString("F3") + " -> " + c1.ToString("F3"));
            PlayerTools.I.SetTool(ToolId.Hands);

            // ---- the rock wall backdrop: real rocks inside, fish kept clear, no hidden algae behind them
            foreach (var m in made) { w.E(Op.TankRemove).I(m.id); w.Commit(); }
            var rspec = ItemDB.CustomSpec(ItemDB.PackSpec(1.5f, 0.7f, 0.6f, 1, 1, 2, TankShape.Rect), 77);
            var rock = w.S_SpawnTank(rspec, new Vector3(-1.5f, 0, -2.4f), 0, 0.9f, 0.05f, Water.Fresh, 91, 160, true);
            var rspec2 = ItemDB.CustomSpec(ItemDB.PackSpec(1.2f, 0.65f, 0.5f, 3, 2, 2, TankShape.Round), 78);
            var rock2 = w.S_SpawnTank(rspec2, new Vector3(1.6f, 0, -2.2f), 0, 0.9f, 0.02f, Water.Fresh, 92, 0, true);
            yield return new WaitForSeconds(1.2f);
            var rv = rock.v;
            bool rockOk = rv.RockWall && rv.backInset > 0.03f && rv.SwimBoundsLocal.min.z > -rv.spec.size.z * 0.5f + rv.backInset * 0.9f
                && rv.panes[1].layerInit[0] == 0 && rv.panes[0].layerInit[0] > 0 && rock2.v.RockWall;
            Log("rock wall: built " + rv.RockWall + " inset " + rv.backInset.ToString("F3") + " swim z "
                + rv.SwimBoundsLocal.min.z.ToString("F3") + " back algae " + rv.panes[1].layerInit[0] + " front algae "
                + rv.panes[0].layerInit[0] + " round " + rock2.v.RockWall);
            var rc = rv.transform.TransformPoint(new Vector3(0, rv.glassBottom + rv.spec.size.y * 0.42f, -0.1f));
            yield return LookFrom(rv.transform.TransformPoint(new Vector3(0.35f, 0, rv.spec.size.z * 0.5f + 1.15f)), rc);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("z07_rockwall");
            {
                // eye level, straight through clean glass
                var eye = rv.transform.TransformPoint(new Vector3(0.25f, 0, rv.spec.size.z * 0.5f + 0.6f));
                var tgt = rv.transform.TransformPoint(new Vector3(0f, rv.glassBottom + rv.spec.size.y * 0.4f, -rv.spec.size.z * 0.5f));
                PlayerController.ViewPos = eye + Vector3.up * (rv.glassBottom + rv.spec.size.y * 0.55f);
                PlayerController.ViewRot = Quaternion.LookRotation(tgt - PlayerController.ViewPos);
                PlayerController.ViewOn = true;
                foreach (var pn in rv.panes) { pn.ClearLayer(0); pn.ClearLayer(1); }
                yield return new WaitForSeconds(0.6f);
                yield return Boot.Shot("z07c_rockwall_eye");
                PlayerController.ViewOn = false;
            }
            yield return LookFrom(rv.transform.TransformPoint(new Vector3(-rv.spec.size.x * 0.5f - 0.9f, 0, 0.5f)), rc);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("z08_rockwall_side");
            var r2c = rock2.v.transform.TransformPoint(new Vector3(0, rock2.v.glassBottom + 0.25f, -0.1f));
            yield return LookFrom(rock2.v.transform.TransformPoint(new Vector3(-0.2f, 0, 1.25f)), r2c);
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("z09_rockwall_round");

            // ---- the designer at Glass Act
            var counter = root.TransformPoint(w.info.tankCounter);
            yield return LookFrom(counter + root.TransformDirection(Vector3.right) * 1.5f, counter + Vector3.up * 1.1f);
            TankBuilderUI.Open();
            yield return new WaitForSeconds(0.3f);
            TankBuilderUI.TestSet(1.6f, 0.7f, 0.9f, 3, 3, 5, TankShape.Hex);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("z04_designer_hex");
            TankBuilderUI.TestSet(1.2f, 1.1f, 1.2f, 5, 4, 3, TankShape.Round);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("z05_designer_round");
            TankBuilderUI.TestSet(5.5f, 2.2f, 2.6f, 2, 1, 1, TankShape.Capsule);
            yield return new WaitForSeconds(1.4f);
            yield return Boot.Shot("z06_designer_huge");
            TankBuilderUI.Close();
            yield return new WaitForSeconds(0.3f);

            bool ok = io && oldOk && bigOk && hitOut && hitIn && mapOk && sponged && rockOk;
            Log(ok ? "SHAPES OK"
                : "SHAPES FAIL io " + io + " v1 " + oldOk + " big " + bigOk + " out " + hitOut + " in " + hitIn + " map " + mapOk
                    + " sponge " + sponged + " rock " + rockOk);
            Application.Quit();
        }
    }
}
