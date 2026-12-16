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
                var pos = held.T.position;
                if (Physics.Raycast(pos + Vector3.up * 0.2f, Vector3.down, out var hit, 6f, Layers.Solid, QueryTriggerInteraction.Ignore)) pos = hit.point;
                E(Op.PropPlace).I(held.id).V(pos).Q(Quaternion.Euler(0, held.T.eulerAngles.y, 0)).I(-1).I(-1);
                Commit();
            }
            PropRt bucket = null; foreach (var p in props.Values) if (p.def.model == PM.Bucket) bucket = p;
            foreach (var f in new List<FishRt>(fish.Values))
            {
                if ((f.c == FC.Net || f.c == FC.Pocket) && f.cid == (int)id)
                {
                    if (bucket != null) S_MoveFish(f, FC.Bucket, bucket.id, Vector3.zero);
                    else S_RemoveFish(f);
                }
            }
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
                if (fish.TryGetValue(uid, out var f) && f.c == FC.Tank)
                {
                    if (!f.hasNet) { f.a.pos = pos; f.a.yaw = yaw; }
                    f.netPos = pos; f.netYaw = yaw; f.netPitch = pitch; f.hasNet = true;
                    f.a.speed01 = spd; f.a.puff = puff;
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
                int sid = r.I(); uint sum = (uint)r.U();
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
                var c = np.transform.position + Vector3.up * 1.2f;
                if (Vector3.Distance(c, p.T.position) < 0.55f)
                {
                    var dir = p.vel; dir.y = 0;
                    NetGame.I?.Knock(np.OwnerClientId, dir.normalized * 3f + Vector3.up * 2.5f, "BONK!");
                    S_Fx(3, p.T.position, Vector3.up);
                    p.vel = -p.vel * 0.25f + Vector3.up * 1.5f;
                    p.thrower = NoOne;
                    S_Toast(np.PlayerName + " got bonked by a flying " + p.def.name + "!", ToastKind.Info);
                    return;
                }
            }
            foreach (var n in npcs.Values)
            {
                var c = n.transform.position + Vector3.up * 1.3f;
                if (Vector3.Distance(c, p.T.position) < 0.55f && n.mood != 3)
                {
                    S_Fx(3, p.T.position, Vector3.up);
                    p.vel = -p.vel * 0.25f + Vector3.up * 1.5f;
                    E(Op.NpcSay).I(n.id).Str(Pick("OW!", "HEY! Watch it!", "Was that a FILTER?!", "I'm telling your manager!"));
                    if (n.kind == 0) { Meta.I.money -= 10; S_Toast("-$10 Customer compensation (you hit them)", ToastKind.Bad); S_Meta(); }
                    return;
                }
            }
        }

        string Pick(params string[] s) => s[srng.Next(s.Length)];

        // ------------------------------------------------------------------ server: npcs
        class Shopper { public int npc, tank, state; public float t; public Vector3 spot; }
        readonly List<Shopper> shoppers = new List<Shopper>();

        void ServerNpcs(float dt)
        {
            // job customer: periodically watches the crew
            if (locId != 0 && customerNpc >= 0 && npcs.TryGetValue(customerNpc, out var cust))
            {
                customerStateT -= dt;
                if (customerStateT <= 0)
                {
                    customerWatching = !customerWatching;
                    if (customerWatching)
                    {
                        customerStateT = 5f + (float)srng.NextDouble() * 4f;
                        var home = root.TransformPoint(info.customerPos);
                        var to = home + new Vector3((float)srng.NextDouble() - 0.5f, 0, (float)srng.NextDouble() - 0.5f) * 1.2f;
                        E(Op.NpcGoal).I(cust.id).V(to).B(1);
                        if (srng.NextDouble() < 0.4) E(Op.NpcSay).I(cust.id).Str(Story.CustomerLine(Meta.I.job ?? new JobOffer { loc = locId }, srng));
                    }
                    else
                    {
                        customerStateT = 9f + (float)srng.NextDouble() * 8f;
                        var home = root.TransformPoint(info.customerPos);
                        E(Op.NpcGoal).I(cust.id).V(home).B(0);
                    }
                    Commit();
                }
            }
            if (locId != 0) return;
            // shop: shoppers come in, look at display tanks, buy fish
            shopperTimer -= dt;
            if (shopperTimer <= 0)
            {
                shopperTimer = 22f + (float)srng.NextDouble() * 20f;
                var candidates = new List<TankRt>();
                foreach (var t in tanks.Values) if (t.shop && CountFish(FC.Tank, t.id) > 0) candidates.Add(t);
                if (candidates.Count > 0 && shoppers.Count < 2)
                {
                    var t = candidates[srng.Next(candidates.Count)];
                    int id = nextNpcId++;
                    var door = root.TransformPoint(info.shopperDoor);
                    var front = t.v.transform.TransformPoint(new Vector3(((float)srng.NextDouble() - 0.5f) * t.v.spec.size.x * 0.6f, 0, -t.v.spec.size.z * 0.5f - 0.9f));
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
                    s.state = 1; s.t = 0;
                    E(Op.NpcGoal).I(n.id).V(s.spot).B(2); Commit();
                }
                else if (s.state == 1 && s.t > 6f)
                {
                    s.state = 2; s.t = 0;
                    if (tanks.TryGetValue(s.tank, out var t))
                    {
                        float clean = (t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 0.5f;
                        int beauty = 0; foreach (var p in props.Values) if (p.tank == t.id && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant)) beauty += p.def.beauty;
                        float chance = Mathf.Clamp(0.2f + clean * 0.45f + beauty * 0.012f - t.murk * 0.3f, 0.08f, 0.9f);
                        var list = FishIn(FC.Tank, t.id);
                        list.RemoveAll(f => f.a.state == FishState.Dead);
                        if (list.Count > 0 && srng.NextDouble() < chance)
                        {
                            var f = list[srng.Next(list.Count)];
                            int price = Mathf.RoundToInt(f.a.sp.price * (0.9f + 0.5f * clean) * (f.a.sick > 0.3f ? 0.5f : 1f));
                            E(Op.NpcSay).I(n.id).Str(Pick("I'll take the " + f.a.sp.name + "!", "Ooh, a " + f.a.sp.name + "! Sold!", "This " + f.a.sp.name + " is coming home with me.", "Look at this little guy! I'm buying it."));
                            S_Fx(0, t.v.LocalToWorld(f.a.pos), Vector3.up);
                            S_RemoveFish(f);
                            Meta.I.fishSold++;
                            Money(price, "Shopper bought a " + f.a.sp.name, n.transform.position + Vector3.up * 2f);
                        }
                        else
                        {
                            string complaint = clean < 0.6f ? Pick("Ew, this tank is filthy.", "I can't even see the fish...", "Is that algae or a fish?") : beauty < 6 ? Pick("Kind of boring in there.", "Needs more decorations.", "Nice fish, sad tank.") : Pick("Just looking, thanks!", "Maybe next time.", "Hmm, too expensive.");
                            E(Op.NpcSay).I(n.id).Str(complaint);
                        }
                    }
                    E(Op.NpcGoal).I(n.id).V(root.TransformPoint(info.shopperDoor)).B(0);
                    Commit();
                }
                else if (s.state == 2 && (Vector3.Distance(Flat(n.transform.position), Flat(root.TransformPoint(info.shopperDoor))) < 0.4f || s.t > 20f))
                {
                    E(Op.NpcRemove).I(n.id); Commit();
                    shoppers.RemoveAt(i);
                }
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
