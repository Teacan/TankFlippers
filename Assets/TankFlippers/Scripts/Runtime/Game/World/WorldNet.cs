using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public partial class World
    {
        // ------------------------------------------------------------------ players
        public void OnPlayerJoined(ulong id)
        {
            var np = NetPlayer.Get(id);
            S_Toast((np != null ? np.PlayerName : "A new crew member") + " joined the crew!", ToastKind.Good);
            Discovery.Info.players = NetBoot.NM != null ? NetBoot.NM.ConnectedClientsIds.Count : 1;
        }

        public void OnPlayerLeft(ulong id)
        {
            if (!IsServer) return;
            var held = HeldBy(id);
            if (held != null)
            {
                var pos = SafeGround(held.T.position, ChestOf(id, held.T.position));
                E(Op.PropPlace).I(held.id).V(pos).Q(Quaternion.Euler(0, held.T.eulerAngles.y, 0)).I(-1).I(-1);
                Commit();
            }
            foreach (var f in new List<FishRt>(fish.Values))
            {
                if ((f.c == FC.Net || f.c == FC.Pocket) && f.cid == (int)id)
                    ToBox(f, true);
            }
            VanPlayerLeft(id);
            CartPlayerLeft(id);
            S_Toast("A crew member left.", ToastKind.Info);
            Discovery.Info.players = NetBoot.NM != null ? Mathf.Max(1, NetBoot.NM.ConnectedClientsIds.Count - 1) : 1;
        }

        // ------------------------------------------------------------------ client: fish stream
        public void OnFishStream(byte[] d)
        {
            if (IsServer) return;
            var r = new R(d);
            int ep = r.I();
            if (ep != epoch) return;
            int n = r.U16();
            for (int i = 0; i < n; i++)
            {
                int uid = r.I();
                var pos = new Vector3(r.S() / 2000f, r.S() / 2000f, r.S() / 2000f);
                float yaw = r.B() / 255f * 360f, pitch = r.B() / 255f * 120f - 60f, spd = r.B() / 255f, puff = r.B() / 255f;
                byte surf = r.B();
                if (fish.TryGetValue(uid, out var f) && f.c == FC.Tank)
                {
                    f.a.surf = surf < 5 ? surf : (byte)0;
                    f.a.wet = surf < 5 ? (byte)0 : surf;
                    if (!f.hasNet) { f.a.pos = pos; f.a.yaw = yaw; }
                    f.netPos = pos;
                    f.netYaw = yaw;
                    f.netPitch = pitch;
                    f.hasNet = true;
                    f.a.speed01 = spd;
                    f.a.puff = puff;
                }
            }
        }

        // ------------------------------------------------------------------ client: dirt checksums
        readonly Dictionary<int, int> mismatch = new Dictionary<int, int>();
        readonly Dictionary<int, float> localStroke = new Dictionary<int, float>();
        public void MarkLocalStroke(int sid) { localStroke[sid] = Time.time; }

        public void OnChecksums(byte[] d)
        {
            if (IsServer) return;
            var r = new R(d);
            int ep = r.I();
            if (ep != epoch) return;
            int n = r.U16();
            for (int i = 0; i < n; i++)
            {
                int sid = r.I();
                uint sum = (uint)r.U();
                if (!DirtSurface.Registry.TryGetValue(sid, out var ds)) continue;
                if (ds.Checksum() == sum) { mismatch.Remove(sid); continue; }
                if (localStroke.TryGetValue(sid, out var t) && Time.time - t < 2.5f) continue;
                mismatch.TryGetValue(sid, out var m);
                m++;
                if (m >= 2) { NetGame.I?.RequestDirt(sid); m = 0; }
                mismatch[sid] = m;
            }
        }

        // ------------------------------------------------------------------ server: thrown things hit people
        void ServerCheckBonk(PropRt p)
        {
            if (p.flyT < 0.08f) return;
            foreach (var np in NetPlayer.All)
            {
                if (np.OwnerClientId == p.thrower && p.flyT < 0.4f) continue;
                long key = (long)np.OwnerClientId;
                if (p.bonkKey == key && Time.time - p.bonkAt < 1.5f) continue;
                var c = np.transform.position + Vector3.up * 1.2f;
                if (Vector3.Distance(c, p.T.position) < 0.55f)
                {
                    var dir = p.vel;
                    dir.y = 0;
                    NetGame.I?.Knock(np.OwnerClientId, dir.normalized * 3f + Vector3.up * 2.5f, "BONK!");
                    S_Fx(3, p.T.position, Vector3.up);
                    S_Toast(np.PlayerName + " got bonked by a flying " + p.def.name + "!", ToastKind.Info);
                    Rebound(p, c, key);
                    QueueSpill(p, p.T.position, true);
                    return;
                }
            }
            foreach (var n in npcs.Values)
            {
                long key = 1L << 40 | (uint)n.id;
                if (p.bonkKey == key && Time.time - p.bonkAt < 1.5f) continue;
                var c = n.transform.position + Vector3.up * 1.3f;
                if (Vector3.Distance(c, p.T.position) < 0.55f)
                {
                    S_Fx(3, p.T.position, Vector3.up);
                    S_NpcHit(n, NpcHit.Bonk, p.vel, p.def.name);
                    Rebound(p, c, key);
                    QueueSpill(p, p.T.position, true);
                    return;
                }
            }
        }

        /// <summary>Bounce a thrown prop off a person: out of their hit sphere and away from them, replicated as a
        /// fresh throw so clients see the same arc (the old code reversed it in place and it re-hit every frame).</summary>
        void Rebound(PropRt p, Vector3 centre, long key)
        {
            p.bonkKey = key;
            p.bonkAt = Time.time;
            var away = p.T.position - centre;
            away.y = 0;
            if (away.sqrMagnitude < 0.0001f) { away = -p.vel; away.y = 0; }
            if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
            away.Normalize();
            var pos = centre + away * 0.62f + Vector3.up * 0.05f;
            var vel = away * (1.6f + Mathf.Min(2.5f, p.vel.magnitude * 0.15f)) + Vector3.up * 2.2f;
            // someone standing against a wall: bounce back off the wall, not through it
            var safe = centre + Vector3.up * 0.1f;
            if (Physics.Linecast(safe, pos, out var wh, Layers.World, QueryTriggerInteraction.Ignore))
            {
                pos = wh.point + (safe - wh.point).normalized * 0.14f;
                vel = Vector3.Reflect(vel, wh.normal);
                vel.y = Mathf.Abs(vel.y);
            }
            E(Op.PropThrow).I(p.id).V(pos).V(vel).U(NoOne);
            Commit();
            p.flySafe = safe;
        }

        string Pick(params string[] s) => s[srng.Next(s.Length)];

        // ------------------------------------------------------------------ server: npcs react to being hit
        readonly Dictionary<int, float> npcHitAt = new Dictionary<int, float>(), npcAnnoy = new Dictionary<int, float>();

        /// <summary>An NPC got hit by a crew member (thrown prop, hose, pressure washer, shove, fish slap): pick a face,
        /// a line and maybe a fine, and replicate it. Annoyance builds with repeated hits and fades over time.</summary>
        public void S_NpcHit(Npc n, NpcHit kind, Vector3 dir, string what)
        {
            float now = Time.time;
            float cd = kind == NpcHit.Spray || kind == NpcHit.Wash ? 1.2f : 0.45f;
            if (npcHitAt.TryGetValue(n.id, out var last) && now - last < cd) return;
            float annoy = npcAnnoy.TryGetValue(n.id, out var a) ? Mathf.Max(0, a - (now - last) / 7f) : 0;
            npcHitAt[n.id] = now;
            annoy += kind == NpcHit.Bonk ? 2f : kind == NpcHit.Wash ? 1.5f : 1f;
            npcAnnoy[n.id] = annoy;
            bool customer = n.kind == 0;
            Face face;
            string line;
            int fine = 0;
            switch (kind)
            {
                case NpcHit.Bonk:
                    face = Face.Dizzy;
                    line = Pick("OW!", "HEY! Watch it!", "Was that a " + (what ?? "bucket").ToUpperInvariant() + "?!",
                        "I'm telling your manager!", "*sees stars*", "My HEAD!");
                    fine = customer ? 10 : 0;
                    break;
                case NpcHit.Shove:
                    face = annoy > 2.5f ? Face.Angry : Face.Shocked;
                    line = Pick("Excuse YOU!", "Personal space, please!", "Whoa, hands off!", "Do you shove all your clients?");
                    break;
                case NpcHit.FishSlap:
                    face = Face.Shocked;
                    line = Pick("Did you just slap me with a FISH?!", "Eww, it's SLIMY!", "That fish looked me in the eye!",
                        "I... what... a FISH?!");
                    break;
                default: // spray / wash
                    if (annoy < 1.6f && srng.NextDouble() < 0.3)
                    {
                        face = Face.Laugh;
                        line = Pick("Hah! Refreshing!", "Okay, that tickles!", "Oh, a sprinkler! Wheee!", "Ha! I needed a shower anyway.");
                        annoy -= 0.5f;
                        npcAnnoy[n.id] = annoy;
                    }
                    else if (annoy < 1.6f)
                    {
                        face = Face.Shocked;
                        line = Pick("HEY!", "Whoa! That's COLD!", "Aah! Not the hair!", "Is it raining in here?!");
                    }
                    else if (annoy < 3.5f)
                    {
                        face = Face.Sputter;
                        line = Pick("Pfft! I'm SOAKED!", "*spits out water*", "This is a new shirt!", "Blub blub... STOP!");
                    }
                    else
                    {
                        face = Face.Angry;
                        line = Pick("That's IT! I'm docking your pay!", "Do that again and you're FIRED!", "I am calling AquaCorp!",
                            "UNACCEPTABLE!");
                        fine = customer ? 5 : 0;
                    }
                    if (kind == NpcHit.Wash && face != Face.Laugh && srng.NextDouble() < 0.5)
                        line = Pick("A PRESSURE WASHER?! Are you insane?!", "My skin is CLEAN now, thanks!",
                            "That's for tanks, not PEOPLE!");
                    break;
            }
            if (locId == 0 && !customer && face == Face.Angry) line += " I'm shopping elsewhere!";
            E(Op.NpcReact).I(n.id).B((byte)kind).V(dir).B((byte)face).Str(line);
            if (kind == NpcHit.Spray || kind == NpcHit.Wash) S_Fx(0, n.transform.position + Vector3.up * 1.5f, -dir);
            else S_Sound(SfxId.Bonk, n.transform.position + Vector3.up * 1.4f);
            if (fine > 0) Money(-fine, "Customer compensation (" + (kind == NpcHit.Bonk ? "you hit them" : "you soaked them") + ")");
            Commit();
        }

        // ------------------------------------------------------------------ server: npcs
        class Shopper { public int npc, tank, state, slot = -1; public float t; public Vector3 spot; }
        /// <summary>Test hooks: shoppers always go for the sales shelf; send the next shopper now.</summary>
        public static bool TestShelfShoppers;
        public void ShopperNow() => shopperTimer = 0;

        /// <summary>Test hooks: the job customer starts watching the crew now and keeps watching for a while.</summary>
        public void TestCustomerWatch(float secs)
        {
            customerWatching = true;
            customerStateT = secs;
            // she may be pottering about in the kitchen: put her back at her watch spot, facing the room
            var n = customerNpc >= 0 && npcs.TryGetValue(customerNpc, out var c) ? c : null;
            if (n == null) return;
            var at = CustomerSpot(info.customerPos);
            n.transform.SetPositionAndRotation(at, Quaternion.Euler(0, info.customerYaw + root.eulerAngles.y, 0));
            E(Op.NpcGoal).I(n.id).V(at).B(1);
            Commit();
        }

        /// <summary>Test hook: the server leaves the customer alone.</summary>
        public bool TestHoldNpc;
        public Npc CustomerNpc => customerNpc >= 0 && npcs.TryGetValue(customerNpc, out var n) ? n : null;
        readonly List<Shopper> shoppers = new List<Shopper>();

        // ------------------------------------------------------------------ venue visitors
        // The zoo and Sea Life Bay are open while you work: visitors (kind 1, so no fines, they just yelp when splashed)
        // stroll from tank to tank, stop, point and chat. One of them moves on every couple of seconds.
        readonly List<int> visitors = new List<int>();
        float visitorT;
        static readonly string[] VisitorNames = { "Tourist", "School Kid", "Fish Fan", "Grandpa", "Photographer", "Teacher", "Toddler",
            "Student", "Day Tripper", "Grandma", "Couple", "Biology Nerd" };
        static readonly string[] VisitorLines = { "Mum, look! That one's huge!", "Is that Nemo?", "Don't tap the glass, Kevin.",
            "They clean it by hand?!", "That fish is staring at me.",
            "Can I swim in there?", "I want one for my room.", "Do fish sleep?", "Ooh, shiny.", "Take a picture of me with the fish!",
            "Excuse me, where's the toilet?", "Is the cleaner part of the show?" };
        static readonly string[] ZooLines = { "Where are the monkeys?", "It's so humid in the fish house.", "Is that a piranha?!",
            "That log just moved.", "Mum, the elephant sneezed on me!", "The lion is asleep. Again.", "Which end of the panda is that?",
            "I want to be a flamingo when I grow up.", "That monkey has my sandwich.", "Don't feed Grandpa to the hippos.",
            "There's a panda in the cable car.", "The goats are plotting something.", "I came for the sloth coffee. It's still brewing.",
            "Mind the golf cart!", "Capybaras in a hot tub. I want to live here.", "That stick has eyes.", "The dome is full of butterflies!",
            "Do the tigers know the wall is only this high?", "The sea lion plays better than our team." };
        static readonly string[] SeaLines = { "Daddy, a SHARK!", "Look at the jellyfish!", "How deep is it?", "Is the whale real?",
            "Can we touch the starfish?", "Do the sharks eat the cleaners?", "There's a person in the tank!",
            "The octopus on the roof winked at me.", "I dropped my ice cream in the ray pool.", "How do they get the shark to the vet?",
            "One more ride on the seahorses!" };

        void SpawnVisitors()
        {
            visitors.Clear();
            if (info.visitors <= 0 || info.visitSpots.Count == 0) return;
            for (int i = 0; i < info.visitors; i++)
            {
                int id = nextNpcId++;
                var at = CustomerSpot(info.visitSpots[srng.Next(info.visitSpots.Count)]
                    + new Vector3((float)srng.NextDouble() - 0.5f, 0, (float)srng.NextDouble() - 0.5f));
                E(Op.NpcSpawn).I(id).I(1).V(at).F((float)srng.NextDouble() * 360f).I(0).Str(VisitorNames[srng.Next(VisitorNames.Length)]);
                E(Op.NpcGoal).I(id).V(at).B(2);
                visitors.Add(id);
            }
            Commit();
            visitorT = 2f;
        }

        void ServerVisitors(float dt)
        {
            if (visitors.Count == 0) return;
            visitorT -= dt;
            if (visitorT > 0) return;
            visitorT = 1.5f + (float)srng.NextDouble() * 1.8f;
            int id = visitors[srng.Next(visitors.Count)];
            if (!npcs.ContainsKey(id)) { visitors.Remove(id); return; }
            var spot = info.visitSpots[srng.Next(info.visitSpots.Count)];
            // (the park is big: people wander to something nearby)
            for (int k = 0; k < 8 && (root.TransformPoint(spot) - npcs[id].transform.position).sqrMagnitude > 24f * 24f; k++)
                spot = info.visitSpots[srng.Next(info.visitSpots.Count)];
            spot += new Vector3((float)srng.NextDouble() - 0.5f, 0, (float)srng.NextDouble() - 0.5f) * 1.4f;
            E(Op.NpcGoal).I(id).V(CustomerSpot(spot)).B(2);
            if (srng.NextDouble() < 0.22)
            {
                var pool = locId == 17 && srng.NextDouble() < 0.5 ? ZooLines
                    : locId == 18 && srng.NextDouble() < 0.5 ? SeaLines
                    : VisitorLines;
                E(Op.NpcSay).I(id).Str(pool[srng.Next(pool.Length)]);
            }
            Commit();
        }

        /// <summary>A root-local spot for the job's resident, moved out of any furniture it would stand in (world space).</summary>
        Vector3 CustomerSpot(Vector3 local)
        {
            var p = root.TransformPoint(local);
            if (p.y < root.position.y + 0.2f) p.y = root.position.y;
            return NavGrid.FreeSpot(p, 2.5f);
        }

        void ServerNpcs(float dt)
        {
            // job customer: periodically watches the crew
            if (TestHoldNpc) return;
            if (locId != 0 && customerNpc >= 0 && npcs.TryGetValue(customerNpc, out var cust))
            {
                customerStateT -= dt;
                if (customerStateT <= 0)
                {
                    // a house with rooms: mostly pottering about (kitchen, bathroom, bedroom, the sofa), now and then coming
                    // over to see how the crew is doing; a shop or office: busy at the desk, watching now and then
                    bool roams = info.roam.Count > 0;
                    customerWatching = !customerWatching && (!roams || srng.NextDouble() < 0.45);
                    if (customerWatching)
                    {
                        customerStateT = 5f + (float)srng.NextDouble() * 4f;
                        // over to have a look, but not right where someone is working
                        var to = Vector3.zero;
                        float room = -1f;
                        for (int k = 0; k < 6 && room < 1.8f; k++)
                        {
                            var c = CustomerSpot(info.customerPos
                                + new Vector3((float)srng.NextDouble() - 0.5f, 0, (float)srng.NextDouble() - 0.5f) * (1.2f + k * 0.5f));
                            float d = 99f;
                            foreach (var np in NetPlayer.All) d = Mathf.Min(d, Vector3.Distance(np.transform.position, c));
                            if (d > room) { room = d; to = c; }
                        }
                        E(Op.NpcGoal).I(cust.id).V(to).B(1);
                        if (srng.NextDouble() < 0.4)
                            E(Op.NpcSay).I(cust.id).Str(Story.CustomerLine(Meta.I.job ?? new JobOffer { loc = locId }, srng));
                    }
                    else if (roams)
                    {
                        customerStateT = 8f + (float)srng.NextDouble() * 9f;
                        var spot = info.roam[srng.Next(info.roam.Count)];
                        E(Op.NpcGoal).I(cust.id).V(CustomerSpot(spot)).B((byte)(srng.NextDouble() < 0.5 ? 0 : 2));
                    }
                    else
                    {
                        customerStateT = 9f + (float)srng.NextDouble() * 8f;
                        E(Op.NpcGoal).I(cust.id).V(CustomerSpot(info.customerPos)).B(0);
                    }
                    Commit();
                }
            }
            if (locId != 0) { ServerVisitors(dt); return; }
            // shop: shoppers come in, look at display tanks, buy fish
            ServerShy(dt);
            shopperTimer = Meta.I.closed ? Mathf.Max(shopperTimer, 1f) : shopperTimer - dt;
            if (shopperTimer <= 0 && CallShy()) shopperTimer = 20f + (float)srng.NextDouble() * 15f;
            if (shopperTimer <= 0)
            {
                shopperTimer = 22f + (float)srng.NextDouble() * 20f;
                var candidates = new List<TankRt>();
                foreach (var t in tanks.Values) if (t.Display && CountFish(FC.Tank, t.id) > 0) candidates.Add(t);
                // gear on the sales shelf draws its own shoppers
                var wares = WaresForSale(false);
                shopperTimer *= Mathf.Lerp(1f, 0.6f, wares.Count / 10f); // a well-stocked shop gets talked about
                shopperTimer *= 1f - RoomItems.Pull(RoomItems.Charm(this)); // and so does a pretty one
                if (wares.Count > 0 && shoppers.Count < 2 && (candidates.Count == 0 || srng.NextDouble() < 0.45 || TestShelfShoppers))
                {
                    int slot = wares[srng.Next(wares.Count)];
                    int id = nextNpcId++;
                    var door = root.TransformPoint(info.shopperDoor);
                    var front = BrowseSpot(slot);
                    string[] names = Workshop.OnShelf(this, slot).def.cat == ItemCat.Care
                        ? new[] { "Guppy Mum", "Betta Boss", "Fish Dad", "Snack Scout", "Aquarist", "New Owner" }
                        : new[] { "Handy Hank", "Tinkerer", "Bargain Hunter", "DIY Dad", "Gear Head", "Hobbyist" };
                    E(Op.NpcSpawn).I(id).I(1).V(door).F(180).I(0).Str(names[srng.Next(names.Length)]);
                    E(Op.NpcGoal).I(id).V(front).B(0);
                    Commit();
                    shoppers.Add(new Shopper { npc = id, tank = -1, slot = slot, state = 0, t = 0, spot = front });
                    candidates.Clear();
                }
                if (candidates.Count > 0 && shoppers.Count < 2)
                {
                    var t = candidates[srng.Next(candidates.Count)];
                    int id = nextNpcId++;
                    var door = root.TransformPoint(info.shopperDoor);
                    // the glass people look through is the tank's +z side (the -z side faces the wall: shoppers used to
                    // walk round into the back room to stare at the tanks from behind)
                    var front = t.v.transform.TransformPoint(new Vector3(((float)srng.NextDouble() - 0.5f) * t.v.spec.size.x * 0.6f, 0,
                        t.v.spec.size.z * 0.5f + 0.9f));
                    front.y = 0;
                    string[] names = { "Shopper", "Fish Fan", "Curious Kid", "Tourist", "Collector", "Regular" };
                    E(Op.NpcSpawn).I(id).I(1).V(door).F(180).I(0).Str(names[srng.Next(names.Length)]);
                    E(Op.NpcGoal).I(id).V(front).B(0);
                    Commit();
                    shoppers.Add(new Shopper { npc = id, tank = t.id, state = 0, t = 0, spot = front });
                }
            }
            for (int i = shoppers.Count - 1; i >= 0; i--)
            {
                var s = shoppers[i];
                if (!npcs.TryGetValue(s.npc, out var n)) { shoppers.RemoveAt(i); continue; }
                s.t += dt;
                if (s.state == 0 && (Vector3.Distance(Flat(n.transform.position), Flat(s.spot)) < 0.3f || s.t > 15f))
                {
                    s.state = 1;
                    s.t = 0;
                    E(Op.NpcGoal).I(n.id).V(s.spot).B(2);
                    if (RoomRemark() is string word) E(Op.NpcSay).I(n.id).Str(word);
                    Commit();
                }
                else if (s.state == 1 && s.t > 6f)
                {
                    s.state = 2;
                    s.t = 0;
                    if (s.slot >= 0) BuyFromShelf(n, s.slot);
                    else if (tanks.TryGetValue(s.tank, out var t))
                    {
                        float clean = (t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 0.5f;
                        int beauty = 0;
                        foreach (var p in props.Values) if (p.tank == t.id && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant))
                            beauty += Workshop.Beauty(p);
                        beauty += ScapeBeauty(t);
                        float chance = Mathf.Clamp(0.2f + clean * 0.45f + beauty * 0.012f - t.murk * 0.3f, 0.08f, 0.9f);
                        var list = FishIn(FC.Tank, t.id);
                        list.RemoveAll(f => f.a.state == FishState.Dead || f.young > 0);
                        double dice = srng.NextDouble();
                        if (list.Count > 0 && dice < Workshop.Willing(chance, t.mark))
                        {
                            var f = list[srng.Next(list.Count)];
                            int price = Mathf.RoundToInt(f.a.sp.price * (0.9f + 0.5f * clean) * (f.a.sick > 0.3f ? 0.5f : 1f)
                                * (1f + t.mark / 100f));
                            E(Op.NpcSay).I(n.id)
                                .Str(Pick("I'll take the " + f.a.sp.name + "!", "Ooh, a " + f.a.sp.name + "! Sold!",
                                    "This " + f.a.sp.name + " is coming home with me.", "Look at this little guy! I'm buying it."));
                            S_Fx(0, t.v.LocalToWorld(f.a.pos), Vector3.up);
                            bool wasHot = f.hot;
                            S_RemoveFish(f);
                            Meta.I.fishSold++;
                            S_Stat(Stat.Earned, price);
                            if (wasHot) HotSold(f);
                            Money(price, "Shopper bought a " + f.a.sp.name, n.transform.position + Vector3.up * 2f);
                        }
                        else
                        {
                            s.t = 1f; // (no fish today, but perhaps something for the ones at home)
                            string complaint = t.mark == Breeding.Keep
                                ? Pick("Not for sale? Look at them, they're in love!", "Aww. Will there be babies?", "Call me when they have grown-up kids.",
                                    "A nursery! I'll be very quiet.")
                                : t.mark > 0 && list.Count > 0 && dice < chance
                                ? TooDear(Workshop.WithMark(list[0].a.sp.price, t.mark), t.mark)
                                : clean < 0.6f ? Pick("Ew, this tank is filthy.", "I can't even see the fish...",
                                    "Is that algae or a fish?")
                                    : beauty < 6 ? Pick("Kind of boring in there.", "Needs more decorations.", "Nice fish, sad tank.")
                                    : Pick("Just looking, thanks!", "Maybe next time.", "Hmm, too expensive.");
                            E(Op.NpcSay).I(n.id).Str(complaint);
                        }
                        // and something for the fish on the way out
                        var more = WaresForSale(true);
                        if (more.Count > 0 && srng.NextDouble() < (s.t > 0.5f ? 0.3 : 0.6))
                        {
                            s.slot = more[srng.Next(more.Count)];
                            s.tank = -1;
                            s.state = 0;
                            s.t = 0;
                            s.spot = BrowseSpot(s.slot);
                            E(Op.NpcGoal).I(n.id).V(s.spot).B(0);
                            Commit();
                            continue;
                        }
                        s.t = 0;
                    }
                    E(Op.NpcGoal).I(n.id).V(root.TransformPoint(info.shopperDoor)).B(0);
                    Commit();
                }
                else if (s.state == 2
                    && (Vector3.Distance(Flat(n.transform.position), Flat(root.TransformPoint(info.shopperDoor))) < 0.4f || s.t > 20f))
                {
                    E(Op.NpcRemove).I(n.id);
                    Commit();
                    shoppers.RemoveAt(i);
                }
            }
        }

        /// <summary>Somebody turned the sign at the door. Closed: whoever is in the shop goes home and nobody new comes. Open: the first
        /// ones are there in a moment.</summary>
        void FlipSign(ulong from)
        {
            if (locId != 0) return;
            bool shut = Meta.I.closed = !Meta.I.closed;
            S_Meta();
            var at = root.TransformPoint(new Vector3(info.shopperDoor.x, 1.8f, 5f));
            S_Sound(SfxId.Clack, at);
            S_Sound(SfxId.Ding, at);
            if (!shut)
            {
                shopperTimer = Mathf.Min(shopperTimer, 4f);
                bool goods = WaresForSale(false).Count > 0;
                foreach (var t in tanks.Values) goods |= t.Display && CountFish(FC.Tank, t.id) > 0;
                S_Toast(goods ? "The shop is open! Customers are on their way."
                    : "The shop is open, but there is nothing to buy: fill a display tank or the sales shelf.",
                    goods ? ToastKind.Good : ToastKind.Warn);
                Commit();
                return;
            }
            S_Toast("The shop is closed. No customers until you turn the sign again.", ToastKind.Info);
            ShyGoesHome();
            bool said = false;
            foreach (var s in shoppers)
            {
                if (s.state >= 2) continue;
                s.state = 2;
                s.t = 0;
                if (!said) E(Op.NpcSay).I(s.npc).Str(Pick("Oh, closing already?", "All right, all right, I'm going.",
                    "I'll come back tomorrow!"));
                said = true;
                E(Op.NpcGoal).I(s.npc).V(root.TransformPoint(info.shopperDoor)).B(0);
            }
            Commit();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
