using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>Client-side life in town (every peer runs its own): price tags in the stores, shopkeepers who greet you,
    /// people strolling the sidewalks, traffic going round the block, the park fountain, the Glass Act build bay and the
    /// custom-tank preview. Nothing here is replicated; it reads the shared World / Meta state.</summary>
    public class TownView : MonoBehaviour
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

        // ------------------------------------------------------------------ speech bubbles
        class Bubble { public TextMeshPro t; public Transform follow; public float h, life; }
        readonly List<Bubble> bubbles = new List<Bubble>();

        void Say(Transform who, float height, string text)
        {
            text = "<mark=#141a33d8 padding=\"18,18,8,8\">" + text + "</mark>";
            foreach (var b in bubbles) if (b.follow == who)
            {
                b.t.text = text;
                b.life = 3.4f;
                return;
            }
            var go = new GameObject("Bubble");
            go.transform.SetParent(transform, false);
            var tm = go.AddComponent<TextMeshPro>();
            tm.font = UIKit.Bold;
            tm.fontSize = 1.5f;
            tm.alignment = TextAlignmentOptions.Bottom;
            tm.textWrappingMode = TextWrappingModes.Normal;
            tm.rectTransform.sizeDelta = new Vector2(2.2f, 1.2f);
            tm.rectTransform.pivot = new Vector2(0.5f, 0f);
            tm.color = Color.white;
            tm.text = text;
            bubbles.Add(new Bubble { t = tm, follow = who, h = height, life = 3.4f });
        }

        void UpdateBubbles(float dt)
        {
            var cam = PlayerController.Cam;
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i];
                b.life -= dt;
                if (b.life <= 0 || b.follow == null)
                {
                    if (b.t) Destroy(b.t.gameObject);
                    bubbles.RemoveAt(i);
                    continue;
                }
                b.t.transform.position = b.follow.position + Vector3.up * (b.h + 0.28f + Mathf.Max(0, 3.4f - b.life) * 0.03f);
                float near = 1f;
                if (cam != null)
                {
                    var to = b.t.transform.position - cam.transform.position;
                    float dist = to.magnitude;
                    b.t.transform.rotation = Quaternion.LookRotation(to);
                    // roughly the same size on screen near and far; fade out right in front of the camera
                    b.t.transform.localScale = Vector3.one * Mathf.Clamp(dist / 7f, 0.45f, 1.8f);
                    near = Mathf.Clamp01((dist - 2.2f) / 1.5f);
                }
                b.t.enabled = near > 0.01f;
                var c = b.t.color;
                c.a = Mathf.Clamp01(b.life / 0.5f) * near;
                b.t.color = c;
            }
        }

        // ------------------------------------------------------------------ shopkeepers
        class KeeperRt
        {
            public Keeper k;
            public CharRig rig;
            public float greetT = -99, waveT;
            public bool wasNear;
        }

        readonly List<KeeperRt> keepers = new List<KeeperRt>();

        public const int Walkers = 26;
        public static CharRig Walker(int i, Transform parent) =>
            Folk.Get("walker" + i, parent, tf => CharArt.Build(tf, CharArt.NpcLook(0, 300 + i * 13), Layers.Default));
        public static CharRig ShopKeeper(int i, int look, Transform parent) =>
            Folk.Get("keeper" + i + "/" + look, parent, tf => CharArt.Build(tf, CharArt.NpcLook(look, 900 + i * 17), Layers.Default));

        void BuildKeepers()
        {
            int i = 0;
            foreach (var k in info.keepers)
            {
                var go = new GameObject("Keeper" + i);
                go.transform.SetParent(root, false);
                go.transform.localPosition = k.pos;
                go.transform.localRotation = Quaternion.Euler(0, k.yaw, 0);
                var rig = ShopKeeper(i, k.look, go.transform);
                keepers.Add(new KeeperRt { k = k, rig = rig });
                Sight.Add(go, 1f, 1.5f);
                i++;
            }
        }

        void UpdateKeepers(float dt)
        {
            var cam = PlayerController.Cam;
            var me = PlayerController.I != null ? PlayerController.I.transform.position : Vector3.one * 9999f;
            bool building = Meta.I.orderSpec != -1;
            foreach (var kr in keepers)
            {
                var p = kr.rig.transform.position;
                float d = Vector3.Distance(me, p);
                kr.rig.hasLook = d < 7f && cam != null;
                if (kr.rig.hasLook) kr.rig.lookAt = cam.transform.position;
                bool near = d < 4.5f;
                if (near && !kr.wasNear && Time.time - kr.greetT > 25f)
                {
                    kr.greetT = Time.time;
                    kr.waveT = 1.6f;
                    Say(kr.rig.transform, kr.rig.height, kr.k.lines[rng.Next(kr.k.lines.Length)]);
                    Sfx.At(SfxId.Talk, p + Vector3.up * 1.6f, 0.5f, 1f + (float)rng.NextDouble() * 0.3f);
                }
                kr.wasNear = near;
                kr.waveT -= dt;
                // the Glass Act workshop guy works on your order
                bool worker = kr.k.store == Locations.StoreGlass && kr.k.yaw < 0;
                kr.rig.emote = kr.waveT > 0 ? 1 : worker && building ? 4 : 0;
                kr.rig.speed = 0;
            }
        }

        // ------------------------------------------------------------------ pedestrians
        static readonly string[] Ouch = { "HEY!", "My hip!", "Learn to drive!", "I'm calling my lawyer!", "Ow ow ow...",
            "Did you get the plate of that van?!", "I saw my life flash..." };
        static readonly string[] Startled = { "!", "Jeez!", "Yes, yes, I'm moving!", "Rude.", "Beep beep yourself!" };
        static readonly string[] Chatter = { "Lovely day for fish.", "Is that the fish van?", "I need more snails.",
            "Have you been to Reef & Ripple?", "My tank's a mess...", "Sparky fixed my pump!" };

        class Ped
        {
            public CharRig rig;
            public int lane;
            public float s, dir, spd, lat, wait, down, hop, chatT;
            public Vector3 pos;
        }

        readonly List<Ped> peds = new List<Ped>();

        void BuildPeds()
        {
            if (info.walkLanes.Count == 0) return;
            // lanes nearest the shop first: a third of the walkers stroll there
            var near = new List<int>();
            for (int i = 0; i < info.walkLanes.Count; i++) near.Add(i);
            near.Sort((x, y) => LaneDist(x).CompareTo(LaneDist(y)));
            for (int i = 0; i < Walkers; i++)
            {
                int lane = i % 3 == 0 ? near[rng.Next(Mathf.Min(8, near.Count))] : rng.Next(info.walkLanes.Count);
                var go = new GameObject("Walker" + i);
                go.transform.SetParent(root, false);
                var rig = Walker(i, go.transform);
                var p = new Ped { rig = rig, lane = lane, s = (float)rng.NextDouble(), dir = rng.Next(2) == 0 ? -1
                    : 1, spd = 1.1f + (float)rng.NextDouble() * 0.5f, lat = ((float)rng.NextDouble() - 0.5f) * 0.6f,
                    chatT = 4f + (float)rng.NextDouble() * 20f };
                peds.Add(p);
                Sight.Add(go, 1f, 1.6f);
            }
        }

        float LaneDist(int i)
        {
            var l = info.walkLanes[i];
            return new Vector2((l.x + l.z) * 0.5f, (l.y + l.w) * 0.5f - 16f).magnitude;
        }

        void UpdatePeds(float dt)
        {
            var me = PlayerController.I != null ? PlayerController.I.transform.position : Vector3.one * 9999f;
            var van = VanDrive.I;
            foreach (var p in peds)
            {
                var ln = info.walkLanes[p.lane];
                var a = root.TransformPoint(new Vector3(ln.x, 0, ln.y));
                var b = root.TransformPoint(new Vector3(ln.z, 0, ln.w));
                var ab = b - a;
                float len = Mathf.Max(1f, ab.magnitude);
                var fwd = ab / len;
                var side = new Vector3(fwd.z, 0, -fwd.x);
                float move = 0;
                if (p.down > 0)
                {
                    p.down -= dt;
                    float k = p.down > 2.0f ? Mathf.Clamp01((2.6f - p.down) / 0.25f) : Mathf.Clamp01(p.down / 0.5f);
                    p.rig.transform.localRotation = Quaternion.Euler(-82f * k, p.dir > 0 ? Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg
                        : Mathf.Atan2(-fwd.x, -fwd.z) * Mathf.Rad2Deg, 0);
                    p.rig.transform.localPosition = new Vector3(0, 0.15f * k, 0);
                    p.rig.emote = 8;
                    p.rig.expr = BodyArt.ExprDizzy;
                    p.rig.speed = 0;
                    if (p.down <= 0)
                    {
                        p.rig.transform.localRotation = Quaternion.identity;
                        p.rig.transform.localPosition = Vector3.zero;
                        p.rig.emote = 0;
                        p.rig.expr = 0;
                    }
                    continue;
                }
                if (p.wait > 0)
                {
                    p.wait -= dt;
                    if (p.wait <= 0) p.rig.emote = 0;
                }
                else
                {
                    // politely stop for the player
                    var ahead = p.pos + fwd * p.dir * 0.9f;
                    if ((ahead - me).sqrMagnitude < 0.8f)
                    {
                        p.lat = Mathf.MoveTowards(p.lat, p.lat >= 0 ? 0.8f : -0.8f, dt * 1.5f);
                        move = p.spd * 0.3f;
                    }
                    else move = p.spd;
                    p.s += move * p.dir * dt / len;
                    if (p.s > 1f || p.s < 0f)
                    {
                        p.s = Mathf.Clamp01(p.s);
                        p.dir = -p.dir;
                        p.wait = 0.8f + (float)rng.NextDouble() * 2.5f;
                        if (rng.NextDouble() < 0.35) p.rig.emote = 6;
                    }
                }
                p.hop = Mathf.Max(0, p.hop - dt);
                p.pos = a + ab * p.s + side * p.lat;
                p.pos.y = Locations.GroundY(info, root, p.pos) + 0.03f;
                p.rig.transform.parent.position = p.pos + Vector3.up * (Mathf.Sin(Mathf.Clamp01(p.hop / 0.35f) * Mathf.PI) * 0.3f);
                var face = fwd * p.dir;
                p.rig.transform.parent.rotation = Quaternion.Slerp(p.rig.transform.parent.rotation, Quaternion.LookRotation(face),
                    1 - Mathf.Exp(-8 * dt));
                p.rig.speed = p.wait > 0 ? 0 : move;
                p.rig.hasLook = (me - p.pos).sqrMagnitude < 9f;
                if (p.rig.hasLook) p.rig.lookAt = me + Vector3.up * 1.6f;
                // small talk now and then
                p.chatT -= dt;
                if (p.chatT <= 0)
                {
                    p.chatT = 18f + (float)rng.NextDouble() * 30f;
                    if ((me - p.pos).sqrMagnitude < 100f) Say(p.rig.transform, p.rig.height, Chatter[rng.Next(Chatter.Length)]);
                }
                // run over by the van: down they go
                if (van != null && Mathf.Abs(van.Speed) > 3f)
                {
                    var rel = Quaternion.Inverse(Quaternion.Euler(0, van.Yaw, 0)) * (p.pos - van.Pos);
                    if (Mathf.Abs(rel.x) < 1.35f && rel.z > -2.8f && rel.z < 3.1f)
                    {
                        p.down = 2.6f;
                        p.wait = 0;
                        p.lat = Mathf.Clamp(
                            p.lat + (rel.x >= 0 ? 1.2f
                                : -1.2f) * Mathf.Sign(Vector3.Dot(Quaternion.Euler(0, van.Yaw, 0) * Vector3.right, side)), -1.6f, 1.6f);
                        Sfx.At(SfxId.Bonk, p.pos + Vector3.up, 0.9f, 0.8f + (float)rng.NextDouble() * 0.3f);
                        Fx.Stars(p.pos + Vector3.up * 1.4f, 10);
                        Say(p.rig.transform, p.rig.height, Ouch[rng.Next(Ouch.Length)]);
                    }
                }
            }
        }

        /// <summary>The van honked: everyone nearby jumps.</summary>
        public void Honked(Vector3 at)
        {
            Sfx.At(SfxId.Horn, at, 1f, 1f);
            foreach (var p in peds)
            {
                if (p.down > 0 || (p.pos - at).sqrMagnitude > 15f * 15f) continue;
                p.hop = 0.35f;
                p.rig.expr = BodyArt.ExprShocked;
                if (rng.NextDouble() < 0.35) Say(p.rig.transform, p.rig.height, Startled[rng.Next(Startled.Length)]);
            }
            foreach (var kr in keepers) if ((kr.rig.transform.position - at).sqrMagnitude < 12f * 12f) kr.waveT = 1.2f;
        }

        // ------------------------------------------------------------------ traffic
        // Cars drive the road network: along a lane to the stop line, through the junction on a turn path (a random way
        // on, never back), then along the next lane. Crossings have traffic lights, side roads give way, the roundabout
        // lets the cars already on it go first. Everyone brakes for cars, players and the van ahead.
        class Car
        {
            public Transform tf;
            public float s, spd, blockedT, carT, honkCd, len, wid = 1.85f;
            public Transform[] wheels;
            public bool[] front;
            public float wheelR, spin, steer;
            public int edge, node = -1, nEdge;
            public bool fwd, nFwd, turning, go;
            public RoadNet.Path path;
        }

        readonly List<Car> cars = new List<Car>();
        readonly List<int> pick = new List<int>();
        RoadNet net;
        /// <summary>How many junction turns the traffic has made (tests).</summary>
        public static int TurnsDone;
        public int CarCount => cars.Count;
        /// <summary>Tests: the most car pairs seen overlapping in one frame (footprints without the safety margin), and respawns.</summary>
        public static int MaxOverlaps, Respawns;
        static readonly bool testing = Boot.HasArg("test");

        int CountOverlaps()
        {
            int n = 0;
            for (int i = 0; i < cars.Count; i++)
                for (int j = i + 1; j < cars.Count; j++)
                {
                    var a = cars[i];
                    var b = cars[j];
                    if ((a.tf.position - b.tf.position).sqrMagnitude > 400f) continue;
                    if (Overlap(a.tf.position, a.tf.forward, a.len - 0.9f, a.wid - 0.4f, b.tf.position, b.tf.forward, b.len - 0.9f,
                        b.wid - 0.4f))
                        n++;
                }
            return n;
        }

        void BuildCars()
        {
            net = info.roads;
            if (net == null || net.edges.Count == 0) return;
            int n = net.edges.Count > 24 ? 30 : 20;
            for (int i = 0; i < n; i++)
            {
                int style = rng.Next(4), col = rng.Next(TownArt.CarColors.Length);
                GameObject go;
                float len;
                Transform[] wheels = null;
                bool[] front = null;
                float wheelR = 0.3f;
                var cm = PackArt.Choose(i, col, out var paint);
                if (cm != null)
                {
                    // a car from the vehicle pack, its wheels apart so they roll and steer
                    go = Mats.MakeObj("TrafficCar" + i, PackArt.Painted(cm, cm.body, paint), Mats.Vertex, root);
                    len = cm.len;
                    wheelR = Mathf.Max(0.1f, cm.wheelR);
                    wheels = new Transform[cm.wheels.Length];
                    front = new bool[cm.wheels.Length];
                    for (int k = 0; k < wheels.Length; k++)
                    {
                        var w = Mats.MakeObj("Wheel" + k, cm.wheels[k], Mats.Vertex, go.transform);
                        w.transform.localPosition = cm.wheelPos[k];
                        wheels[k] = w.transform;
                        front[k] = cm.wheelPos[k].z > 0;
                    }
                    float h = Mathf.Min(cm.hgt, 2.4f);
                    var pbc = go.AddComponent<BoxCollider>();
                    pbc.center = new Vector3(0, h * 0.5f, 0);
                    pbc.size = new Vector3(cm.wid, h, len);
                }
                else
                {
                    var mb = new MB();
                    TownArt.Car(mb, TownArt.CarColors[col], style);
                    go = Mats.MakeObj("TrafficCar" + i, mb.ToMesh("car"), Mats.Vertex, root);
                    len = TownArt.CarLength(style);
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0, 0.75f, 0);
                    bc.size = new Vector3(1.8f, 1.5f, len);
                }
                go.layer = Layers.PlayerBlock;
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                var c = new Car { tf = go.transform, len = len, wid = cm != null ? cm.wid
                    : 1.8f, spd = 5f, honkCd = (float)rng.NextDouble() * 5f, wheels = wheels, front = front, wheelR = wheelR };
                c.edge = (i * 7 + 3) % net.edges.Count;
                c.fwd = (i / net.edges.Count) % 2 == 0 ? i % 2 == 0 : i % 2 == 1;
                c.path = net.Lane(c.edge, c.fwd);
                c.s = c.path.len * (0.15f + 0.55f * (float)rng.NextDouble());
                // never start inside another car (on the same lane): move along until there's room
                for (int tries = 0; tries < 12 && Crowded(c, c.path.At(c.s, out _), 0f); tries++)
                    c.s = Mathf.Repeat(c.s + c.len + 3f, Mathf.Max(1f, c.path.len));
                PickNext(c);
                cars.Add(c);
                Sight.Add(go, 0.9f, len * 0.5f + 1.1f);
                PlaceCar(c, 1f);
            }
        }

        /// <summary>Is there another car within its own length plus `extra` of this root-local point?</summary>
        bool Crowded(Car c, Vector3 at, float extra)
        {
            var w = root.TransformPoint(at);
            foreach (var o in cars) if (o != c && (o.tf.position - w).sqrMagnitude < Mathf.Pow((c.len + o.len) * 0.5f + 1.5f + extra, 2f))
                return true;
            return false;
        }

        /// <summary>Do two cars' footprints (x/z rectangles, a little margin) overlap? Separating axis test.</summary>
        static bool Overlap(Vector3 pa, Vector3 fa, float la, float wa, Vector3 pb, Vector3 fb, float lb, float wb)
        {
            var d = new Vector2(pb.x - pa.x, pb.z - pa.z);
            var ax = new[] { new Vector2(fa.x, fa.z).normalized, new Vector2(fb.x, fb.z).normalized };
            float hla = la * 0.5f + 0.3f, hwa = wa * 0.5f + 0.15f, hlb = lb * 0.5f + 0.3f, hwb = wb * 0.5f + 0.15f;
            for (int k = 0; k < 2; k++)
            {
                var f = ax[k];
                var sdir = new Vector2(f.y, -f.x);
                foreach (var axis in new[] { f, sdir })
                {
                    float ra = Mathf.Abs(Vector2.Dot(ax[0], axis)) * hla
                        + Mathf.Abs(Vector2.Dot(new Vector2(ax[0].y, -ax[0].x), axis)) * hwa;
                    float rb = Mathf.Abs(Vector2.Dot(ax[1], axis)) * hlb
                        + Mathf.Abs(Vector2.Dot(new Vector2(ax[1].y, -ax[1].x), axis)) * hwb;
                    if (Mathf.Abs(Vector2.Dot(d, axis)) > ra + rb) return false;
                }
            }
            return true;
        }

        /// <summary>A car stuck in a jam for ages leaves the road where nobody sees it and comes back on a free lane far away
        /// (cars used to squeeze through each other).</summary>
        bool Respawn(Car c)
        {
            var cam = PlayerController.Cam != null ? PlayerController.Cam.transform.position : c.tf.position;
            if ((c.tf.position - cam).sqrMagnitude < 30f * 30f) return false; // not in front of the player
            for (int tries = 0; tries < 12; tries++)
            {
                int e = rng.Next(net.edges.Count);
                bool fw = rng.Next(2) == 0;
                var path = net.Lane(e, fw);
                if (path.len < c.len + 6f) continue;
                float s0 = path.len * (0.2f + 0.3f * (float)rng.NextDouble());
                var at = path.At(s0, out _);
                if ((root.TransformPoint(at) - cam).sqrMagnitude < 45f * 45f || Crowded(c, at, 6f)) continue;
                c.edge = e;
                c.fwd = fw;
                c.path = path;
                c.s = s0;
                c.turning = false;
                c.go = false;
                c.node = -1;
                c.spd = 3f;
                c.carT = 0;
                Respawns++;
                PickNext(c);
                PlaceCar(c, 1f);
                return true;
            }
            return false;
        }

        void PickNext(Car c)
        {
            int node = net.EndNode(c.edge, c.fwd);
            pick.Clear();
            foreach (var e in net.nodes[node].edges) if (e != c.edge) pick.Add(e);
            if (pick.Count == 0) pick.Add(c.edge);
            c.nEdge = pick[rng.Next(pick.Count)];
            c.nFwd = net.edges[c.nEdge].a == node;
        }

        void PlaceCar(Car c, float k)
        {
            var a = c.path.At(c.s, out var d);
            var b = c.path.At(c.s + 2.2f, out _);
            var look = b - a; // (along the slope)
            if (look.sqrMagnitude < 0.3f) look = d;
            c.tf.position = root.TransformPoint(a);
            c.tf.rotation = Quaternion.Slerp(c.tf.rotation, root.rotation * Quaternion.LookRotation(look), k);
            if (c.wheels != null)
            {
                // roll with the distance driven, steer the front wheels into the bend ahead
                float want = Mathf.Clamp(Vector3.SignedAngle(d, look, Vector3.up) * 2.2f, -32f, 32f);
                c.steer = Mathf.Lerp(c.steer, want, k);
                for (int i = 0; i < c.wheels.Length; i++)
                    c.wheels[i].localRotation = Quaternion.Euler(c.spin, c.front[i] ? c.steer : 0f, 0);
            }
        }

        /// <summary>May this car drive into the junction at the end of its lane now?</summary>
        bool CanEnter(Car c)
        {
            int node = net.EndNode(c.edge, c.fwd);
            var n = net.nodes[node];
            var arm = net.ArmDir(node, c.edge);
            if (n.round > 0)
            {
                // give way to cars already going round near our entry
                var entry = root.TransformPoint(c.path.pts[c.path.pts.Count - 1]);
                foreach (var o in cars) if (o != c && o.turning && o.node == node && (o.tf.position - entry).sqrMagnitude < 9f * 9f)
                    return false;
                return true;
            }
            if (n.lights)
            {
                bool ns = RoadNet.NorthSouth(arm);
                int st = RoadNet.LightState(node, ns, t);
                if (st == 0) return false;
                if (st == 1 && c.path.len - c.s > c.len * 0.5f + 3f) return false; // amber: only if we can't stop
                foreach (var o in cars) if (o != c && o.turning && o.node == node && RoadNet.NorthSouth(net.ArmDir(node, o.edge)) != ns)
                    return false;
                return true;
            }
            bool stem = net.IsStem(node, c.edge);
            foreach (var o in cars)
            {
                if (o == c) continue;
                if (o.turning) { if (o.node == node && (stem || net.IsStem(node, o.edge))) return false; }
                else if (stem && o.edge != c.edge && net.EndNode(o.edge, o.fwd) == node && o.path.len - o.s < 18f && o.spd > 0.5f)
                    return false;
            }
            return true;
        }

        void UpdateCars(float dt)
        {
            if (cars.Count == 0) return;
            var van = VanDrive.I;
            var obstacles = obs;
            obstacles.Clear();
            if (PlayerController.I != null && !VanDrive.Seated) obstacles.Add(PlayerController.I.transform.position);
            foreach (var np in NetPlayer.All) if (np != null && np != NetPlayer.Local) obstacles.Add(np.transform.position);
            if (van != null)
            {
                var vr = Quaternion.Euler(0, van.Yaw, 0);
                obstacles.Add(van.Pos);
                obstacles.Add(van.Pos + vr * new Vector3(0, 0, 2.2f));
                obstacles.Add(van.Pos + vr * new Vector3(0, 0, -2.2f));
                obstacles.Add(van.TrailerPoint(-1.2f));
                obstacles.Add(van.TrailerPoint(0f));
                obstacles.Add(van.TrailerPoint(1.2f));
            }
            for (int i = 0; i < cars.Count; i++)
            {
                var c = cars[i];
                var p = c.tf.position;
                var f = c.tf.forward;
                var side = new Vector3(f.z, 0, -f.x);
                float want = c.turning ? (net.nodes[c.node].round > 0 ? 6f : 5f) : net.edges[c.edge].speed;
                float toEnd = c.path.len - c.s;
                if (!c.turning && toEnd < 14f) want = Mathf.Min(want, Mathf.Lerp(5f, want, toEnd / 14f)); // slow down for the junction
                float look = c.len * 0.5f + 2.5f + c.spd * 0.7f;
                float gap = 99f;
                bool byPlayer = false, byCar = false;
                foreach (var o in obstacles)
                {
                    var d = o - p;
                    d.y = 0;
                    float fd = Vector3.Dot(d, f), sd = Mathf.Abs(Vector3.Dot(d, side));
                    if (fd > 0 && fd < look && sd < 1.6f && Mathf.Abs(o.y - p.y) < 6f)
                    {
                        gap = Mathf.Min(gap, fd - c.len * 0.5f);
                        byPlayer = true;
                    }
                }
                foreach (var o in cars)
                {
                    if (o == c) continue;
                    var d = o.tf.position - p;
                    d.y = 0;
                    float fd = Vector3.Dot(d, f), sd = Mathf.Abs(Vector3.Dot(d, side));
                    if (fd > 0 && fd < look + o.len * 0.5f && sd < (c.wid + o.wid) * 0.5f + 0.3f && Vector3.Dot(o.tf.forward, f) > -0.5f)
                    {
                        gap = Mathf.Min(gap, fd - (c.len + o.len) * 0.5f);
                        byCar = true;
                    }
                }
                // the stop line
                if (!c.turning && !c.go && toEnd < 9f) c.go = CanEnter(c);
                if (!c.turning && !c.go) gap = Mathf.Min(gap, toEnd - c.len * 0.5f + 1.2f);
                if (gap < 99f) want = Mathf.Min(want, Mathf.Max(0, (gap - 1.2f) * 1.4f));
                c.spd = Mathf.MoveTowards(c.spd, want, (want < c.spd ? 9f : 3f) * dt);
                if (c.spd < 0.3f && byPlayer) c.blockedT += dt; else c.blockedT = 0;
                // never drive into another car: the footprint a step ahead must be free of every car in front
                float step = c.spd * dt;
                if (step > 0)
                {
                    var p2 = p + f * (step + 0.2f);
                    foreach (var o in cars)
                    {
                        if (o == c || Vector3.Dot(o.tf.position - p, f) <= 0) continue;
                        if (Overlap(p2, f, c.len, c.wid, o.tf.position, o.tf.forward, o.len, o.wid))
                        {
                            c.spd = 0;
                            step = 0;
                            byCar = true;
                            break;
                        }
                    }
                    // nor into the van or its trailer
                    if (step > 0 && van != null)
                    {
                        var vf = Quaternion.Euler(0, van.Yaw, 0) * Vector3.forward;
                        var t0 = van.TrailerPoint(-1.2f);
                        var t1 = van.TrailerPoint(1.2f);
                        if ((Vector3.Dot(van.Pos - p, f) > 0 && Overlap(p2, f, c.len, c.wid, van.Pos, vf, 5.2f, 2.2f))
                            || (Vector3.Dot(van.TrailerPoint(0f) - p, f) > 0
                                && Overlap(p2, f, c.len, c.wid, van.TrailerPoint(0f), t1 - t0, 3.4f, 2.1f)))
                        { c.spd = 0; step = 0; }
                    }
                }
                // stuck behind another car for ages (a jam in a junction): leave quietly and come back elsewhere
                if (c.spd < 0.3f && byCar) c.carT += dt; else c.carT = 0;
                if (c.carT > 6f && !Respawn(c)) c.carT = 3f;
                c.honkCd -= dt;
                if (c.blockedT > 1.6f && c.honkCd <= 0)
                {
                    c.honkCd = 5f + (float)rng.NextDouble() * 4f;
                    Sfx.At(SfxId.Horn, p + Vector3.up, 0.6f, 1.25f + (float)rng.NextDouble() * 0.3f);
                }
                c.s += step;
                c.spin = Mathf.Repeat(c.spin + step / c.wheelR * Mathf.Rad2Deg, 360f);
                for (int guard = 0; guard < 3 && c.s >= c.path.len; guard++)
                {
                    float over = c.s - c.path.len;
                    if (!c.turning)
                    {
                        if (!c.go)
                        {
                            c.s = c.path.len;
                            c.spd = 0;
                            break;
                        }
                        c.node = net.EndNode(c.edge, c.fwd);
                        c.turning = true;
                        c.path = net.Turn(c.node, c.edge, c.fwd, c.nEdge, c.nFwd);
                        c.s = over;
                        TurnsDone++;
                    }
                    else
                    {
                        c.turning = false;
                        c.go = false;
                        c.node = -1;
                        c.edge = c.nEdge;
                        c.fwd = c.nFwd;
                        c.path = net.Lane(c.edge, c.fwd);
                        c.s = over;
                        PickNext(c);
                    }
                }
                PlaceCar(c, 1 - Mathf.Exp(-10 * dt));
            }
            if (testing) MaxOverlaps = Mathf.Max(MaxOverlaps, CountOverlaps());
        }

        readonly List<Vector3> obs = new List<Vector3>();

        // ------------------------------------------------------------------ traffic lights
        class Signal
        {
            public GameObject[] lit;
            public int node;
            public bool ns;
            public int shown = -1;
        }

        readonly List<Signal> signals = new List<Signal>();

        void BuildLights()
        {
            if (net == null) return;
            var cols = new[] { Mats.C32("ff3a2a"), Mats.C32("ffb020"), Mats.C32("3aff6a") };
            var lens = new Mesh[3];
            for (int k = 0; k < 3; k++)
            {
                var mb = new MB();
                mb.Disc(Vector3.zero, 0.115f, 14, Vector3.forward, Mats.Glow(cols[k]));
                mb.Disc(new Vector3(0, 0, -0.001f), 0.2f, 14, Vector3.forward,
                    Mats.Glow(new Color32((byte)(cols[k].r / 3), (byte)(cols[k].g / 3), (byte)(cols[k].b / 3), 255)));
                lens[k] = mb.ToMesh("lens" + k);
            }
            for (int ni = 0; ni < net.nodes.Count; ni++)
            {
                if (!net.nodes[ni].lights) continue;
                foreach (var hd in Locations.LightHeads(net, ni))
                {
                    var q = Quaternion.Euler(0, hd.yaw, 0);
                    var sg = new Signal { node = ni, ns = hd.ns, lit = new GameObject[3] };
                    var holder = new GameObject("Signal");
                    holder.transform.SetParent(root, false);
                    for (int k = 0; k < 3; k++)
                    {
                        var g = new GameObject("Lit" + k);
                        g.transform.SetParent(holder.transform, false);
                        foreach (var (hp, sc) in new[] { (hd.headLocal, 1f), (new Vector3(0, 2.6f, 0.12f), 0.7f) })
                        {
                            var o = Mats.MakeObj("Lens", lens[k], Mats.Vertex, g.transform, false);
                            o.transform.localPosition = hd.pole + q * (hp + new Vector3(0, (0.32f - k * 0.32f) * sc, 0.118f * sc));
                            o.transform.localRotation = q;
                            o.transform.localScale = Vector3.one * sc;
                        }
                        g.SetActive(false);
                        sg.lit[k] = g;
                    }
                    signals.Add(sg);
                }
            }
        }

        void UpdateLights()
        {
            foreach (var sg in signals)
            {
                int st = RoadNet.LightState(sg.node, sg.ns, t); // 0 red, 1 amber, 2 green
                if (st == sg.shown) continue;
                sg.shown = st;
                sg.lit[0].SetActive(st == 0);
                sg.lit[1].SetActive(st == 1);
                sg.lit[2].SetActive(st == 2);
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
