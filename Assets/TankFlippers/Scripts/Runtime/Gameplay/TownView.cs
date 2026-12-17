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
        World w; LocInfo info; Transform root;
        System.Random rng;
        float tagT, lodT, sprayT, sparkT, t;

        // ------------------------------------------------------------------ setup
        public void Init(World world)
        {
            w = world; info = world.info; root = world.root; I = this;
            rng = new System.Random(world.locSeed * 7 + 3);
            BuildKeepers();
            BuildPeds();
            BuildCars();
            RefreshTags();
        }

        void OnDestroy() { if (I == this) I = null; ViewOff(); }

        void Update()
        {
            if (w == null || root == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f); t += dt;
            tagT -= dt; if (tagT <= 0) { tagT = 0.5f; RefreshTags(); }
            lodT -= dt; if (lodT <= 0) { lodT = 0.5f; Lod(); }
            UpdateKeepers(dt);
            UpdatePeds(dt);
            UpdateCars(dt);
            UpdateBubbles(dt);
            Fountain(dt);
            BuildBay(dt);
        }

        // ------------------------------------------------------------------ prices on the shelves
        static string Money(int v) => "$" + v.ToString("N0");

        void RefreshTags()
        {
            var m = Meta.I;
            foreach (var s in info.storeSlots)
            {
                if (s.tag == null) continue;
                string txt; Color c = Mats.Hex("1e3a4a");
                if (s.fish >= 0)
                {
                    var sp = FishDB.Get(s.fish);
                    if (!World.StoreFishOk(sp)) { txt = sp.name + "\n<size=80%>unlocks at level " + World.StoreFishLevel(sp) + "</size>"; c = Mats.Hex("8a5a3a"); }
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
                if (s.tag.text != txt) s.tag.text = txt;
                s.tag.color = c;
            }
        }

        /// <summary>"[E] ..." line for a store shelf item / display tank.</summary>
        public static string BuyPrompt(IK kind, int slot, PropRt held)
        {
            var wl = World.I; if (wl == null || wl.info == null || slot < 0 || slot >= wl.info.storeSlots.Count) return "Buy";
            var s = wl.info.storeSlots[slot];
            if (s.fish >= 0)
            {
                var sp = FishDB.Get(s.fish);
                if (!World.StoreFishOk(sp)) return sp.name + " (needs level " + World.StoreFishLevel(sp) + ")";
                int p = World.StorePrice(sp.price);
                if (held != null && held.def.model == PM.FishBag && held.content == sp.id) return "Add a " + sp.name + " to your bag (" + Money(p) + ")";
                return "Buy a " + sp.name + " (" + Money(p) + ")";
            }
            var d = ItemDB.Get(s.item);
            if (d == null) return "Buy";
            if (d.cat == ItemCat.Tool && Meta.I.upgrades.Contains(d.id)) return d.name + " (owned)";
            if (d.rep > Meta.I.Level) return d.name + " (needs level " + d.rep + ")";
            return "Buy the " + d.name + " (" + Money(World.StorePrice(d.price)) + ")";
        }

        /// <summary>The second prompt line: what it is, and what happens when you buy it.</summary>
        public static string BuyInfo(IK kind, int slot)
        {
            var wl = World.I; if (wl == null || wl.info == null || slot < 0 || slot >= wl.info.storeSlots.Count) return "";
            var s = wl.info.storeSlots[slot];
            if (s.fish >= 0)
            {
                var sp = FishDB.Get(s.fish);
                string water = sp.water == Water.Salt ? "saltwater" : sp.water == Water.Brackish ? "brackish" : "freshwater";
                return sp.rarity + " " + water + " fish · comes in a bag you carry · 15% cheaper than FishMart";
            }
            var d = ItemDB.Get(s.item);
            if (d == null) return "";
            string what = d.cat == ItemCat.Supply ? "goes straight into your stock" : d.cat == ItemCat.Tool ? "unlocks the upgrade right away" : "you carry it out ([E] on the van stashes it)";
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
                bool near = (tt.position - cp).sqrMagnitude < 50f * 50f;
                if (lt.enabled != near) { lt.enabled = near; if (lt.tank != null && lt.tank.fishRoot != null) lt.tank.fishRoot.gameObject.SetActive(near); }
            }
        }

        // ------------------------------------------------------------------ speech bubbles
        class Bubble { public TextMeshPro t; public Transform follow; public float h, life; }
        readonly List<Bubble> bubbles = new List<Bubble>();

        void Say(Transform who, float height, string text)
        {
            text = "<mark=#141a33d8 padding=\"18,18,8,8\">" + text + "</mark>";
            foreach (var b in bubbles) if (b.follow == who) { b.t.text = text; b.life = 3.4f; return; }
            var go = new GameObject("Bubble");
            go.transform.SetParent(transform, false);
            var tm = go.AddComponent<TextMeshPro>();
            tm.font = UIKit.Bold; tm.fontSize = 1.5f; tm.alignment = TextAlignmentOptions.Bottom;
            tm.textWrappingMode = TextWrappingModes.Normal; tm.rectTransform.sizeDelta = new Vector2(2.2f, 1.2f);
            tm.rectTransform.pivot = new Vector2(0.5f, 0f); tm.color = Color.white;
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
                if (b.life <= 0 || b.follow == null) { if (b.t) Destroy(b.t.gameObject); bubbles.RemoveAt(i); continue; }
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
                var c = b.t.color; c.a = Mathf.Clamp01(b.life / 0.5f) * near; b.t.color = c;
            }
        }

        // ------------------------------------------------------------------ shopkeepers
        class KeeperRt { public Keeper k; public CharRig rig; public float greetT = -99, waveT; public bool wasNear; }
        readonly List<KeeperRt> keepers = new List<KeeperRt>();

        void BuildKeepers()
        {
            int i = 0;
            foreach (var k in info.keepers)
            {
                var go = new GameObject("Keeper" + i);
                go.transform.SetParent(root, false);
                go.transform.localPosition = k.pos; go.transform.localRotation = Quaternion.Euler(0, k.yaw, 0);
                var rig = CharArt.Build(go.transform, CharArt.NpcLook(k.look, 900 + i * 17), Layers.Default);
                keepers.Add(new KeeperRt { k = k, rig = rig });
                i++;
            }
        }

        void UpdateKeepers(float dt)
        {
            var cam = PlayerController.Cam;
            var me = PlayerController.I != null ? PlayerController.I.transform.position : Vector3.one * 9999f;
            bool building = Meta.I.orderSpec >= 0;
            foreach (var kr in keepers)
            {
                var p = kr.rig.transform.position;
                float d = Vector3.Distance(me, p);
                kr.rig.hasLook = d < 7f && cam != null;
                if (kr.rig.hasLook) kr.rig.lookAt = cam.transform.position;
                bool near = d < 4.5f;
                if (near && !kr.wasNear && Time.time - kr.greetT > 25f)
                {
                    kr.greetT = Time.time; kr.waveT = 1.6f;
                    Say(kr.rig.transform, kr.rig.height, kr.k.lines[rng.Next(kr.k.lines.Length)]);
                    Sfx.At(SfxId.Talk, p + Vector3.up * 1.6f, 0.5f, 1f + (float)rng.NextDouble() * 0.3f);
                }
                kr.wasNear = near;
                kr.waveT -= dt;
                // the Glass Act workshop guy works on your order
                bool worker = kr.k.store == Locations.StoreGlass && kr.k.yaw < 0;
                kr.rig.emote = kr.waveT > 0 ? 1 : worker && building ? 4 : 0;
                kr.rig.scrub = worker && building ? 0.5f + 0.5f * Mathf.Sin(t * 7f) : 0;
                kr.rig.speed = 0;
            }
        }

        // ------------------------------------------------------------------ pedestrians
        static readonly string[] Ouch = { "HEY!", "My hip!", "Learn to drive!", "I'm calling my lawyer!", "Ow ow ow...", "Did you get the plate of that van?!", "I saw my life flash..." };
        static readonly string[] Startled = { "!", "Jeez!", "Yes, yes, I'm moving!", "Rude.", "Beep beep yourself!" };
        static readonly string[] Chatter = { "Lovely day for fish.", "Is that the fish van?", "I need more snails.", "Have you been to Reef & Ripple?", "My tank's a mess...", "Sparky fixed my pump!" };

        class Ped { public CharRig rig; public int lane; public float s, dir, spd, lat, wait, down, hop, chatT; public Vector3 pos; }
        readonly List<Ped> peds = new List<Ped>();

        void BuildPeds()
        {
            if (info.walkLanes.Count == 0) return;
            for (int i = 0; i < 16; i++)
            {
                int lane = i < 12 ? i % 2 : 2 + i % 2;
                var go = new GameObject("Walker" + i);
                go.transform.SetParent(root, false);
                var rig = CharArt.Build(go.transform, CharArt.NpcLook(0, 300 + i * 13), Layers.Default);
                var p = new Ped { rig = rig, lane = lane, s = (float)rng.NextDouble(), dir = rng.Next(2) == 0 ? -1 : 1, spd = 1.1f + (float)rng.NextDouble() * 0.5f, lat = ((float)rng.NextDouble() - 0.5f) * 0.6f, chatT = 4f + (float)rng.NextDouble() * 20f };
                peds.Add(p);
            }
        }

        void UpdatePeds(float dt)
        {
            var me = PlayerController.I != null ? PlayerController.I.transform.position : Vector3.one * 9999f;
            var van = VanDrive.I;
            foreach (var p in peds)
            {
                var ln = info.walkLanes[p.lane];
                var a = root.TransformPoint(new Vector3(ln.x, 0, ln.y)); var b = root.TransformPoint(new Vector3(ln.z, 0, ln.w));
                var ab = b - a; float len = Mathf.Max(1f, ab.magnitude); var fwd = ab / len; var side = new Vector3(fwd.z, 0, -fwd.x);
                float move = 0;
                if (p.down > 0)
                {
                    p.down -= dt;
                    float k = p.down > 2.0f ? Mathf.Clamp01((2.6f - p.down) / 0.25f) : Mathf.Clamp01(p.down / 0.5f);
                    p.rig.transform.localRotation = Quaternion.Euler(-82f * k, p.dir > 0 ? Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg : Mathf.Atan2(-fwd.x, -fwd.z) * Mathf.Rad2Deg, 0);
                    p.rig.transform.localPosition = new Vector3(0, 0.15f * k, 0);
                    p.rig.emote = 8; p.rig.expr = BodyArt.ExprDizzy; p.rig.speed = 0;
                    if (p.down <= 0) { p.rig.transform.localRotation = Quaternion.identity; p.rig.transform.localPosition = Vector3.zero; p.rig.emote = 0; p.rig.expr = 0; }
                    continue;
                }
                if (p.wait > 0) { p.wait -= dt; if (p.wait <= 0) p.rig.emote = 0; }
                else
                {
                    // politely stop for the player
                    var ahead = p.pos + fwd * p.dir * 0.9f;
                    if ((ahead - me).sqrMagnitude < 0.8f) { p.lat = Mathf.MoveTowards(p.lat, p.lat >= 0 ? 0.8f : -0.8f, dt * 1.5f); move = p.spd * 0.3f; }
                    else move = p.spd;
                    p.s += move * p.dir * dt / len;
                    if (p.s > 1f || p.s < 0f) { p.s = Mathf.Clamp01(p.s); p.dir = -p.dir; p.wait = 0.8f + (float)rng.NextDouble() * 2.5f; if (rng.NextDouble() < 0.35) p.rig.emote = 6; }
                }
                p.hop = Mathf.Max(0, p.hop - dt);
                p.pos = a + ab * p.s + side * p.lat;
                p.rig.transform.parent.position = p.pos + Vector3.up * (Mathf.Sin(Mathf.Clamp01(p.hop / 0.35f) * Mathf.PI) * 0.3f);
                var face = fwd * p.dir;
                p.rig.transform.parent.rotation = Quaternion.Slerp(p.rig.transform.parent.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-8 * dt));
                p.rig.speed = p.wait > 0 ? 0 : move;
                p.rig.hasLook = (me - p.pos).sqrMagnitude < 9f;
                if (p.rig.hasLook) p.rig.lookAt = me + Vector3.up * 1.6f;
                // small talk now and then
                p.chatT -= dt;
                if (p.chatT <= 0) { p.chatT = 18f + (float)rng.NextDouble() * 30f; if ((me - p.pos).sqrMagnitude < 100f) Say(p.rig.transform, p.rig.height, Chatter[rng.Next(Chatter.Length)]); }
                // run over by the van: down they go
                if (van != null && Mathf.Abs(van.Speed) > 3f)
                {
                    var rel = Quaternion.Inverse(Quaternion.Euler(0, van.Yaw, 0)) * (p.pos - van.Pos);
                    if (Mathf.Abs(rel.x) < 1.35f && rel.z > -2.8f && rel.z < 3.1f)
                    {
                        p.down = 2.6f; p.wait = 0;
                        p.lat = Mathf.Clamp(p.lat + (rel.x >= 0 ? 1.2f : -1.2f) * Mathf.Sign(Vector3.Dot(Quaternion.Euler(0, van.Yaw, 0) * Vector3.right, side)), -1.6f, 1.6f);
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
        class Car { public Transform tf; public float s, spd, blockedT, honkCd, len; }
        readonly List<Car> cars = new List<Car>();
        float[] cum; float loopLen;

        void BuildCars()
        {
            var path = info.trafficPath;
            if (path.Count < 4) return;
            cum = new float[path.Count + 1];
            for (int i = 0; i < path.Count; i++) cum[i + 1] = cum[i] + Vector3.Distance(path[i], path[(i + 1) % path.Count]);
            loopLen = cum[path.Count];
            int n = 9;
            for (int i = 0; i < n; i++)
            {
                int style = rng.Next(4);
                var mb = new MB();
                TownArt.Car(mb, TownArt.CarColors[rng.Next(TownArt.CarColors.Length)], style);
                var go = Mats.MakeObj("TrafficCar" + i, mb.ToMesh("car"), Mats.Vertex, root);
                go.layer = Layers.PlayerBlock;
                float len = TownArt.CarLength(style);
                var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.75f, 0); bc.size = new Vector3(1.8f, 1.5f, len);
                var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
                cars.Add(new Car { tf = go.transform, s = loopLen * i / n + (float)rng.NextDouble() * 6f, spd = 7f, len = len, honkCd = (float)rng.NextDouble() * 5f });
            }
            foreach (var c in cars) PlaceCar(c, 1f);
        }

        Vector3 PathAt(float s, out Vector3 dir)
        {
            var path = info.trafficPath;
            s = Mathf.Repeat(s, loopLen);
            int lo = 0, hi = path.Count;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (cum[mid] <= s) lo = mid; else hi = mid; }
            var a = path[lo]; var b = path[(lo + 1) % path.Count];
            float seg = Mathf.Max(0.001f, cum[lo + 1] - cum[lo]);
            dir = (b - a) / seg;
            return root.TransformPoint(Vector3.Lerp(a, b, (s - cum[lo]) / seg));
        }

        void PlaceCar(Car c, float k)
        {
            var p = PathAt(c.s, out var d);
            var p2 = PathAt(c.s + 2.5f, out _);
            var look = p2 - p; look.y = 0;
            if (look.sqrMagnitude < 0.0001f) look = d;
            c.tf.position = p;
            c.tf.rotation = Quaternion.Slerp(c.tf.rotation, Quaternion.LookRotation(look), k);
        }

        void UpdateCars(float dt)
        {
            if (cars.Count == 0) return;
            var van = VanDrive.I;
            var obstacles = obs; obstacles.Clear();
            if (PlayerController.I != null && !VanDrive.Seated) obstacles.Add((PlayerController.I.transform.position, true));
            foreach (var np in NetPlayer.All) if (np != null && np != NetPlayer.Local) obstacles.Add((np.transform.position, true));
            if (van != null)
            {
                var vr = Quaternion.Euler(0, van.Yaw, 0);
                obstacles.Add((van.Pos, true)); obstacles.Add((van.Pos + vr * new Vector3(0, 0, 2.2f), true)); obstacles.Add((van.Pos + vr * new Vector3(0, 0, -2.2f), true));
                obstacles.Add((van.Pos + vr * new Vector3(0, 0, -4.5f), true));
            }
            for (int i = 0; i < cars.Count; i++)
            {
                var c = cars[i];
                var p = c.tf.position; var f = c.tf.forward;
                bool round = Mathf.Abs(root.InverseTransformPoint(p).x) > Locations.TownEndX - 4f;
                float want = round ? 5.5f : 8.5f;
                float look = c.len * 0.5f + 2.5f + c.spd * 0.6f;
                bool byPlayer = false; float gap = 99f;
                foreach (var o in obstacles)
                {
                    var d = o.p - p; d.y = 0;
                    float fd = Vector3.Dot(d, f), sd = Mathf.Abs(Vector3.Dot(d, new Vector3(f.z, 0, -f.x)));
                    if (fd > 0 && fd < look && sd < 1.7f) { gap = Mathf.Min(gap, fd - c.len * 0.5f); byPlayer = true; }
                }
                foreach (var o in cars)
                {
                    if (o == c) continue;
                    float ds = Mathf.Repeat(o.s - c.s, loopLen);
                    if (ds > 0 && ds < look + o.len * 0.5f) gap = Mathf.Min(gap, ds - (c.len + o.len) * 0.5f);
                }
                if (gap < 99f) want = Mathf.Min(want, Mathf.Max(0, (gap - 1.2f) * 1.4f));
                c.spd = Mathf.MoveTowards(c.spd, want, (want < c.spd ? 9f : 3f) * dt);
                if (c.spd < 0.3f && byPlayer) c.blockedT += dt; else c.blockedT = 0;
                c.honkCd -= dt;
                if (c.blockedT > 1.6f && c.honkCd <= 0) { c.honkCd = 5f + (float)rng.NextDouble() * 4f; Sfx.At(SfxId.Horn, p + Vector3.up, 0.6f, 1.25f + (float)rng.NextDouble() * 0.3f); }
                c.s = Mathf.Repeat(c.s + c.spd * dt, loopLen);
                PlaceCar(c, 1 - Mathf.Exp(-10 * dt));
            }
        }
        readonly List<(Vector3 p, bool player)> obs = new List<(Vector3, bool)>();

        // ------------------------------------------------------------------ the fountain
        void Fountain(float dt)
        {
            var cam = PlayerController.Cam;
            var spout = root.TransformPoint(new Vector3(0, 4.0f, 34.25f));
            if (cam == null || (cam.transform.position - spout).sqrMagnitude > 60f * 60f) return;
            sprayT -= dt;
            if (sprayT > 0) return;
            sprayT = 0.06f;
            Fx.Spray(spout, (Vector3.forward * 0.6f + Vector3.up + Random.insideUnitSphere * 0.25f).normalized * 1.4f, 2);
            if (Random.value < 0.3f) Fx.Splash(root.TransformPoint(new Vector3(Random.Range(-2f, 2f), 0.5f, 34f + Random.Range(-2f, 2f))), Vector3.up, 2);
        }

        // ------------------------------------------------------------------ Glass Act: the build bay + the preview podium
        TankView building; int buildingSpec = -2;
        TankView preview; int previewSpec = -2;

        void BuildBay(float dt)
        {
            int spec = Meta.I.orderSpec;
            if (spec != buildingSpec)
            {
                buildingSpec = spec;
                if (building != null) Destroy(building.gameObject);
                building = null;
                if (spec >= 0)
                {
                    var s = ItemDB.CustomSpec(spec, 77); s.stand = 0; s.standHeight = 0;
                    building = TankView.Build(root, s, info.buildBay + new Vector3(0, 0.2f, 0), 0, 701);
                    building.SetWater(0, 0, Water.Fresh);
                }
            }
            if (building == null) return;
            float total = Mathf.Max(1f, w.orderTotalRep > 0 ? w.orderTotalRep : Meta.I.orderTotal);
            float k = 1f - Mathf.Clamp01(w.OrderLeftNow / total);
            if (w.orderSpecRep < 0) k = 0.1f;
            building.transform.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0, 1, k)), 1f);
            sparkT -= dt;
            if (sparkT <= 0)
            {
                sparkT = 0.25f + Random.value * 0.4f;
                var b = building.transform;
                var sz = building.spec.size;
                var p = b.TransformPoint(new Vector3(Random.Range(-sz.x, sz.x) * 0.5f, building.glassBottom + sz.y * b.localScale.y, sz.z * (Random.value < 0.5f ? -0.5f : 0.5f)));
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
            if (spec < 0) return;
            var s = ItemDB.CustomSpec(spec, 31);
            preview = TankView.Build(root, s, info.glassPreview + new Vector3(0, 0.15f, 0), 0, 702);
            preview.SetWater(0.92f, 0, Water.Fresh);
            var lt = preview.gameObject.AddComponent<LocalTank>(); lt.tank = preview;
            var pool = FishDB.Pool(Water.Fresh, 1, FishCat.Normal, false);
            if (pool.Count > 0) lt.AddFish(pool[(spec * 7 + 3) % pool.Count], Mathf.Clamp(Mathf.RoundToInt(ItemDB.Litres(s) / 60f), 2, 9));
            PropView.Create(PM.Driftwood, preview.decorRoot, false, false).transform.localPosition = new Vector3(-s.size.x * 0.25f, preview.baseY, 0);
            PropView.Create(PM.AmazonSword, preview.decorRoot, false, false).transform.localPosition = new Vector3(s.size.x * 0.28f, preview.baseY, -s.size.z * 0.1f);
        }

        /// <summary>Glide the camera onto the preview podium (the custom-tank designer is open).</summary>
        public void ViewOn()
        {
            var c = root.TransformPoint(info.glassPreview);
            var eye = c + root.TransformDirection(new Vector3(-3.4f, 1.9f, 2.6f));
            PlayerController.ViewPos = eye;
            PlayerController.ViewRot = Quaternion.LookRotation(c + Vector3.up * 0.9f - eye);
            PlayerController.ViewOn = true;
        }

        public void ViewOff() { PlayerController.ViewOn = false; }
    }
}
