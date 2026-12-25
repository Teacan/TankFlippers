using UnityEngine;

namespace TF
{
    /// <summary>Client-side life in town (every peer runs its own): price tags in the stores, shopkeepers who greet you,
    /// people strolling the sidewalks, traffic going round the block, the park fountain, the Glass Act build bay and the
    /// custom-tank preview. Nothing here is replicated; it reads the shared World / Meta state.</summary>
    public partial class TownView : MonoBehaviour
    {
        public static TownView I;
        World w;
        LocInfo info;
        Transform root;
        System.Random rng;
        float tagT, lodT, sprayT, sparkT, t;

        // ------------------------------------------------------------------ setup
        public void Init(World world)
        {
            w = world;
            info = world.info;
            root = world.root;
            I = this;
            rng = new System.Random(world.locSeed * 7 + 3);
            LoadProf.Mark("van");
            BuildKeepers();
            BuildPeds();
            LoadProf.Mark("people");
            BuildCars();
            LoadProf.Mark("cars");
            BuildLights();
            RefreshTags();
            LoadProf.Mark("signals");
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            ViewOff();
        }

        void Update()
        {
            if (w == null || root == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            t += dt;
            tagT -= dt;
            if (tagT <= 0) { tagT = 0.5f; RefreshTags(); }
            lodT -= dt;
            if (lodT <= 0) { lodT = 0.5f; Lod(); }
            UpdateKeepers(dt);
            UpdatePeds(dt);
            UpdateCars(dt);
            UpdateLights();
            UpdateBubbles(dt);
            Fountain(dt);
            BuildBay(dt);
            Beacon();
        }

        // ------------------------------------------------------------------ the beacon: where to drive
        GameObject beacon;
        TMPro.TextMeshPro beaconText;
        string beaconKey;

        /// <summary>A tall light over the accepted job's driveway (or, at a job, over the shop's), with its name and
        /// distance, so the van can be driven there through town.</summary>
        void Beacon()
        {
            var j = Meta.I.job;
            Vector3 at = default;
            string label = null, key = null;
            if (j != null && w.locId == 0 && Locations.SiteVan(j.loc, out var sv, out _))
            {
                at = root.TransformPoint(sv);
                label = "JOB · " + Locations.Def(j.loc).name;
                key = "j" + j.loc;
            }
            else if (j != null && w.locId == j.loc && info.hasHome)
            {
                at = root.TransformPoint(info.homeSpot);
                label = "SHOP · drive in to finish";
                key = "h";
            }
            if (label == null)
            {
                if (beacon != null) beacon.SetActive(false);
                return;
            }
            if (beacon == null)
            {
                var mb = new MB();
                Color32 c = Mats.Glow(Mats.C32("ffd23f"));
                mb.Cylinder(Vector3.zero, 60f, 0.28f, 0.1f, 10, c, false);
                mb.Torus(new Vector3(0, 0.06f, 0), 3.0f, 0.12f, 32, 6, c);
                mb.Torus(new Vector3(0, 0.06f, 0), 2.2f, 0.06f, 28, 5, Mats.Glow(Mats.C32("ffffff")));
                beacon = Mats.MakeObj("Beacon", mb.ToMesh("beacon"), Mats.Vertex, root, false);
                var tg = new GameObject("BeaconText");
                tg.transform.SetParent(beacon.transform, false);
                beaconText = tg.AddComponent<TMPro.TextMeshPro>();
                beaconText.font = UIKit.Title;
                beaconText.fontSize = 14;
                beaconText.alignment = TMPro.TextAlignmentOptions.Center;
                beaconText.color = Mats.Hex("fff4c8");
                beaconText.outlineWidth = 0.25f;
                beaconText.outlineColor = new Color32(30, 30, 40, 255);
                beaconText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                beaconText.rectTransform.sizeDelta = new Vector2(60, 8);
            }
            beacon.SetActive(true);
            beacon.transform.position = at;
            var cam = PlayerController.Cam;
            if (cam == null) return;
            var d = at - cam.transform.position;
            d.y = 0;
            float dist = d.magnitude;
            float s = Mathf.Clamp(dist / 28f, 0.5f, 9f);
            beaconText.transform.position = at + Vector3.up * (5f + s * 2.6f);
            beaconText.transform.localScale = Vector3.one * s;
            beaconText.transform.rotation = Quaternion.LookRotation(beaconText.transform.position - cam.transform.position);
            if (key != beaconKey || Time.frameCount % 10 == 0)
            {
                beaconKey = key;
                beaconText.text = label + "\n<size=70%>" + Mathf.RoundToInt(dist) + " m</size>";
            }
            beaconText.gameObject.SetActive(dist > 9f);
        }

        // ------------------------------------------------------------------ prices on the shelves
        static string Money(int v) => "$" + v.ToString("N0");

        void RefreshTags()
        {
            var m = Meta.I;
            foreach (var s in info.storeSlots)
            {
                if (s.tag == null && s.card == null) continue;
                string txt;
                Color c = Mats.Hex("16303e");
                if (s.fish >= 0)
                {
                    var sp = FishDB.Get(s.fish);
                    if (!World.StoreFishOk(sp))
                    {
                        txt = sp.name + "\n<size=80%>unlocks at level " + World.StoreFishLevel(sp) + "</size>";
                        c = Mats.Hex("8a5a3a");
                    }
                    else txt = sp.name + "\n" + Money(World.StorePrice(sp.price)) + " <size=70%>each</size>";
                }
                else
                {
                    var d = ItemDB.Get(s.item);
                    if (d == null) continue;
                    if (d.cat == ItemCat.Tool && m.upgrades.Contains(d.id)) { txt = "OWNED"; c = Mats.Hex("2a8a4a"); }
                    else if (d.rep > m.Level) { txt = "Lv " + d.rep; c = Mats.Hex("a04a3a"); }
                    else if (m.fresh.Contains(d.id)) { txt = "NEW  " + Money(World.StorePrice(d.price)); c = Mats.Hex("d8501e"); }
                    else txt = Money(World.StorePrice(d.price));
                }
                if (s.card != null) { s.card.Show(txt, c); continue; }
                if (s.tag.text != txt) s.tag.text = txt;
                s.tag.color = c;
            }
        }

        /// <summary>"[E] ..." line for a store shelf item / display tank.</summary>
        public static string BuyPrompt(int slot, PropRt held)
        {
            var wl = World.I;
            if (wl == null || wl.info == null || slot < 0 || slot >= wl.info.storeSlots.Count) return "Buy";
            var s = wl.info.storeSlots[slot];
            if (s.fish >= 0)
            {
                var sp = FishDB.Get(s.fish);
                if (!World.StoreFishOk(sp)) return sp.name + " (needs level " + World.StoreFishLevel(sp) + ")";
                int p = World.StorePrice(sp.price);
                if (held != null && ItemDB.IsBag(held.def.model) && held.content == sp.id)
                    return "Add a " + sp.name + (sp.critter != null ? " to your box" : " to your bag") + " (" + Money(p) + ")";
                return "Buy a " + sp.name + " (" + Money(p) + ")";
            }
            var d = ItemDB.Get(s.item);
            if (d == null) return "Buy";
            if (d.cat == ItemCat.Tool && Meta.I.upgrades.Contains(d.id)) return d.name + " (owned)";
            if (d.rep > Meta.I.Level) return d.name + " (needs level " + d.rep + ")";
            return "Buy the " + d.name + " (" + Money(World.StorePrice(d.price)) + ")";
        }

        /// <summary>The second prompt line: what it is, and what happens when you buy it.</summary>
        public static string BuyInfo(int slot)
        {
            var wl = World.I;
            if (wl == null || wl.info == null || slot < 0 || slot >= wl.info.storeSlots.Count) return "";
            var s = wl.info.storeSlots[slot];
            if (s.fish >= 0)
            {
                var sp = FishDB.Get(s.fish);
                if (sp.critter != null)
                    return sp.rarity + " · wants " + sp.critter.Climate + " · comes in a box you carry · 15% cheaper than FishMart";
                string water = sp.water == Water.Salt ? "saltwater" : sp.water == Water.Brackish ? "brackish" : "freshwater";
                return sp.rarity + " " + water + " fish · comes in a bag you carry · 15% cheaper than FishMart";
            }
            var d = ItemDB.Get(s.item);
            if (d == null) return "";
            string what = d.cat == ItemCat.Supply ? "goes straight into your stock"
                : d.cat == ItemCat.Tool ? "unlocks the upgrade right away"
                : "you carry it out ([E] on the van stashes it)";
            return d.desc + "  ·  " + what;
        }

        void Lod()
        {
            var cam = PlayerController.Cam;
            if (cam == null) return;
            var cp = cam.transform.position;
            foreach (var tt in info.storeTanks)
            {
                if (tt == null) continue;
                var lt = tt.GetComponent<LocalTank>();
                if (lt == null) continue;
                bool near = (tt.position - cp).sqrMagnitude < (lt.tank != null && lt.tank.Land ? 28f * 28f : 50f * 50f);
                if (lt.enabled != near)
                {
                    lt.enabled = near;
                    if (lt.tank != null && lt.tank.fishRoot != null) lt.tank.fishRoot.gameObject.SetActive(near);
                }
            }
        }

        // ------------------------------------------------------------------ the fountain
        void Fountain(float dt)
        {
            var cam = PlayerController.Cam;
            var town = info.townFrame != null ? info.townFrame : root;
            var spout = town.TransformPoint(new Vector3(0, 4.0f, 34.25f));
            if (cam == null || (cam.transform.position - spout).sqrMagnitude > 60f * 60f) return;
            sprayT -= dt;
            if (sprayT > 0) return;
            sprayT = 0.06f;
            Fx.Spray(spout, (Vector3.forward * 0.6f + Vector3.up + Random.insideUnitSphere * 0.25f).normalized * 1.4f, 2);
            if (Random.value < 0.3f)
                Fx.Splash(town.TransformPoint(new Vector3(Random.Range(-2f, 2f), 0.5f, 34f + Random.Range(-2f, 2f))), Vector3.up, 2);
        }

        // ------------------------------------------------------------------ Glass Act: the build bay + the preview podium
        TankView building;
        int buildingSpec = -2;
        TankView preview;
        int previewSpec = -2;
        float bayScale = 1f, previewScale = 1f;
        TMPro.TextMeshPro previewTag;

        /// <summary>Big builds are shown as a scale model so they fit the podium / the build bay.</summary>
        static float ModelScale(TankSpec s, float maxW, float maxD, float maxH)
        {
            var e = TankShape.Extents(s.shape, s.size);
            return Mathf.Min(1f, maxW / (e.x * 2f + 0.1f), maxD / (e.y * 2f + 0.1f), maxH / (s.standHeight + s.size.y + 0.15f));
        }

        void BuildBay(float dt)
        {
            if (w.locId != 0) return; // Glass Act only builds while you're in town at the shop
            int spec = Meta.I.orderSpec;
            if (spec != buildingSpec)
            {
                buildingSpec = spec;
                if (building != null) Destroy(building.gameObject);
                building = null;
                if (spec != -1)
                {
                    var s = ItemDB.CustomSpec(spec, 77);
                    s.stand = 0;
                    s.standHeight = 0;
                    building = TankView.Build(root, s, info.buildBay + new Vector3(0, 0.2f, 0), 0, 701);
                    building.SetWater(0, 0, s.water);
                    bayScale = ModelScale(s, 3.3f, 1.9f, 2.6f);
                }
            }
            if (building == null) return;
            float total = Mathf.Max(1f, w.orderTotalRep > 0 ? w.orderTotalRep : Meta.I.orderTotal);
            float k = 1f - Mathf.Clamp01(w.OrderLeftNow / total);
            if (w.orderSpecRep == -1) k = 0.1f;
            building.transform.localScale = new Vector3(bayScale, bayScale * Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0, 1, k)), bayScale);
            sparkT -= dt;
            if (sparkT <= 0)
            {
                sparkT = 0.25f + Random.value * 0.4f;
                var b = building.transform;
                var sz = building.spec.size;
                var p = b.TransformPoint(new Vector3(Random.Range(-sz.x, sz.x) * 0.5f, building.glassBottom + sz.y,
                    sz.z * (Random.value < 0.5f ? -0.5f : 0.5f)));
                Fx.Sparkle(p, 4);
            }
        }

        /// <summary>Shows a custom tank on the Glass Act podium (null = take it away).</summary>
        public void ShowPreview(int spec)
        {
            if (spec == previewSpec) return;
            previewSpec = spec;
            if (preview != null) Destroy(preview.gameObject);
            preview = null;
            if (spec == -1) return;
            var s = ItemDB.CustomSpec(spec, 31);
            preview = TankView.Build(root, s, info.glassPreview + new Vector3(0, 0.15f, 0), 0, 702);
            bool land = s.water == Water.Land;
            if (s.viv == 0) preview.SetWater(land ? 0f : 0.92f, 0, s.water);
            previewScale = ModelScale(s, 3.6f, 2.4f, 2.5f);
            preview.transform.localScale = Vector3.one * previewScale;
            if (previewTag == null)
            {
                previewTag = Locations.Label(root, "", info.glassPreview + new Vector3(0, 0.08f, 1.12f), 0, 0.16f,
                    new Color(1f, 0.84f, 0.3f));
            }
            int ratio = Mathf.RoundToInt(1f / previewScale);
            previewTag.text =
                previewScale < 0.97f ? "SCALE MODEL " + (ratio >= 2 ? "1:" + ratio : "1:" + (1f / previewScale).ToString("0.0"))
                    : "";
            if (s.viv > 0) { Locations.VivDisplay(preview, new System.Random((int)((uint)spec % 9973u))); return; }
            if (land)
            {
                var r = new System.Random((int)((uint)spec % 9973u));
                var bio = TerraSets.OfFloor(s.substrate);
                var who = TerraSets.Pick(r, bio, 1, 0, 1, Mathf.Max(0.12f, s.size.x * 0.6f));
                Locations.TerraDisplay(preview, bio, r, who.Count > 0 ? who[0]
                    : null, s.size.x > 1.2f ? 2 : 1, Mathf.Clamp(Mathf.RoundToInt(s.size.x * 2f), 1, 6));
                return;
            }
            var lt = preview.gameObject.AddComponent<LocalTank>();
            lt.tank = preview;
            var pool = FishDB.Pool(Water.Fresh, 1, FishCat.Normal, false);
            if (pool.Count > 0)
                lt.AddFish(pool[(int)((uint)(spec * 7 + 3) % (uint)pool.Count)],
                    Mathf.Clamp(Mathf.RoundToInt(ItemDB.Litres(s) / 60f), 2, 9));
            PropView.Create(PM.Driftwood, preview.decorRoot, false, false).transform.localPosition = new Vector3(-s.size.x * 0.25f,
                preview.baseY, 0);
            PropView.Create(PM.AmazonSword, preview.decorRoot, false, false).transform.localPosition = new Vector3(s.size.x * 0.28f,
                preview.baseY, -s.size.z * 0.1f);
        }

        /// <summary>Glide the camera onto the preview podium (the custom-tank designer is open).</summary>
        public void ViewOn()
        {
            var c = root.TransformPoint(info.glassPreview);
            float k = 1f, hgt = 0.9f;
            if (preview != null)
            {
                var e = TankShape.Extents(preview.spec.shape, preview.spec.size) * previewScale;
                k = Mathf.Clamp(Mathf.Max(e.x / 1.1f, e.y / 0.75f, (preview.spec.standHeight + preview.spec.size.y) * previewScale / 1.3f),
                    0.75f, 1.6f);
                hgt = (preview.spec.standHeight + preview.spec.size.y * 0.55f) * previewScale + 0.15f;
            }
            var eye = c + root.TransformDirection(new Vector3(-2.5f, 1.5f, 2.1f) * k);
            PlayerController.ViewPos = eye;
            PlayerController.ViewRot = Quaternion.LookRotation(c + Vector3.up * hgt - eye);
            PlayerController.ViewOn = true;
        }

        public void ViewOff() { PlayerController.ViewOn = false; }
    }
}
