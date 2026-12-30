using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A shy customer: wants to meet somebody from a terrarium and is afraid of it. One at a time.</summary>
    public class ShyRt
    {
        public int npc, uid = -1;
        public Shy.Kind want;
        /// <summary>0 = waits, 1 = is stroking the animal, 2 = happy, 3 = ran away, 4 = gave up.</summary>
        public byte state;
        /// <summary>How far the customer has warmed up, how much of it the animal has had; the animal has just tensed up.</summary>
        public float trust, nerves;
        public bool tense;
        // server only
        public float t, petAt = -99, wrongAt = -99, tenseT = 2.5f, jerk, sentAt, sayCd, stepT, lastYaw, moveAt;
        public ulong by = World.NoOne;
        public Vector3 spot, lastPos;
        public bool warm, alarm;
        public int sent;
        // everybody
        /// <summary>Has arrived and told what they want.</summary>
        public bool here;
        public int shown = -1;
    }

    /// <summary>Animals on the hand: the customer who dreams of a snake and is scared of snakes. Hold a calm one out to them with the Grabby
    /// Glove, stop when it gets nervous, go on when it has calmed down.</summary>
    public partial class World
    {
        public ShyRt shy;
        float shyNext;
        /// <summary>Test hook: the next customer is a shy one.</summary>
        public static bool TestShy;
        /// <summary>Server: which tank somebody in a glove came out of (uid -> tank).</summary>
        readonly Dictionary<int, int> cameFrom = new Dictionary<int, int>();

        /// <summary>Test hooks: the next customer comes now; this animal is in the glove, as if caught.</summary>
        public void TestShopper() => shopperTimer = 0f;
        public void TestCatch(int uid, int tank)
        {
            cameFrom[uid] = tank;
            fish[uid].a.dryTime = 0;
            S_MoveFish(fish[uid], FC.Net, (int)NetBoot.LocalId, Vector3.zero);
        }

        void ResetShy()
        {
            shy = null;
            shyNext = Time.time + 45f;
            cameFrom.Clear();
        }

        // ------------------------------------------------------------------ coming and going
        /// <summary>Is it time for one? (Called when a customer is due.)</summary>
        bool CallShy()
        {
            if (shy != null || !TestShy && (Time.time < shyNext || Meta.I.Level < 2 || srng.NextDouble() > 0.4)) return false;
            var can = new List<FishRt>();
            foreach (var f in fish.Values)
                if (f.c == FC.Tank && f.a.sp.critter != null && f.a.state != FishState.Dead && f.young == 0 && f.a.sick < 0.3f && f.a.sp.length <= 1f
                    && tanks.TryGetValue(f.cid, out var q) && q.shop && q.Land)
                    can.Add(f);
            if (can.Count == 0) return false;
            TestShy = false;
            shyNext = Time.time + 180f;
            var dream = can[srng.Next(can.Count)];
            var t = tanks[dream.cid];
            var s = shy = new ShyRt { want = Shy.Of(dream.a.sp), npc = nextNpcId++ };
            var box = t.v.spec.size;
            s.spot = t.v.transform.TransformPoint(new Vector3(((float)srng.NextDouble() - 0.5f) * box.x * 0.5f, 0, box.z * 0.5f + 1.7f));
            s.spot.y = root.position.y;
            s.spot = NavGrid.FreeSpot(s.spot, 1.5f);
            E(Op.NpcSpawn).I(s.npc).I(1).V(root.TransformPoint(info.shopperDoor)).F(180).I(0).Str(Shy.Who[srng.Next(Shy.Who.Length)]);
            E(Op.NpcGoal).I(s.npc).V(s.spot).B(0);
            Commit();
            S_Shy(s);
            Letter(131072, "Scales & Tails",
                "A word among colleagues: some customers are afraid of exactly what they dream of. You'll know them, they whisper. Put on the GRABBY GLOVE, take a calm animal of the kind they ask for out of its terrarium, walk over slowly, look at them and hold [E]. They stroke it and warm up. But every animal has its limits: when it tenses up, let go of [E] until it has calmed down, or it jumps for it, and so does your customer. Stand still while you do it. Whoever makes a friend takes them home and pays well over the price. (Animals from a tank that is NOT FOR SALE stay; you get a tip.)");
            return true;
        }

        /// <summary>Server, every frame (in the shop).</summary>
        void ServerShy(float dt)
        {
            var s = shy;
            if (s == null) return;
            if (!npcs.TryGetValue(s.npc, out var n)) { S_Shy(null); return; }
            s.t += dt;
            s.sayCd -= dt;
            var pos = n.transform.position;
            if (s.state >= 2)
            {
                if (Vector3.Distance(Flat(pos), Flat(root.TransformPoint(info.shopperDoor))) > 0.45f && s.t < 22f) return;
                E(Op.NpcRemove).I(s.npc);
                S_Shy(null);
                return;
            }
            if (!s.here)
            {
                if (Vector3.Distance(Flat(pos), Flat(s.spot)) > 0.35f && s.t < 15f) return;
                s.here = true;
                s.t = 0;
                ShySay(s, Pick("Um... hello? I'd love to meet " + Shy.Names[(int)s.want] + ". But I'm a bit scared.",
                    "Psst. Do you have " + Shy.Names[(int)s.want] + "? A calm one? A VERY calm one?",
                    "I dream of " + Shy.Names[(int)s.want] + " every night. Then I wake up screaming."));
                S_Shy(s);
                return;
            }
            MakeRoom(s, pos);
            var f = Petting(s, out var np);
            if (f != null) Stroke(s, f, np, n, dt);
            else
            {
                s.nerves = Mathf.Max(0f, s.nerves - 0.28f * dt);
                s.trust = Mathf.Max(0f, s.trust - 0.012f * dt);
                if (s.tense && (s.tenseT -= dt) <= 0f) { s.tense = false; s.tenseT = 1.6f; }
                if (s.state == 1) { s.state = 0; s.t = 0; S_Shy(s); }
                if (s.t > 110f)
                {
                    ShyLeaves(s, 4, Pick("Maybe I'm not brave enough today.", "I'll practise with a plush one first. Bye!", "Never mind. I was never here."));
                    return;
                }
                if (s.t > 28f && s.sayCd <= 0f)
                    ShySay(s, Pick("Is it... slimy?", "Does it bite? It bites, doesn't it.", "I'll just stand here and be brave.", "You could hold it. And I look. From here."));
            }
            int now = Mathf.RoundToInt(s.trust * 50f) | Mathf.RoundToInt(s.nerves * 50f) << 8 | (s.tense ? 1 << 16 : 0);
            if (now != s.sent && Time.time - s.sentAt > 0.12f) S_Shy(s);
        }

        /// <summary>Somebody walked right up to them and they stepped aside: that is where they stand from now on. (Going back to a spot with
        /// players on it, they walked round and round the crew.)</summary>
        void MakeRoom(ShyRt s, Vector3 pos)
        {
            if (s.state != 0 || Time.time < s.moveAt || Vector3.Distance(Flat(pos), Flat(s.spot)) < 0.12f) return;
            s.moveAt = Time.time + 0.4f;
            pos.y = s.spot.y;
            s.spot = NavGrid.FreeSpot(pos, 1f);
            E(Op.NpcGoal).I(s.npc).V(s.spot).B(0);
            Commit();
        }

        /// <summary>The animal that is held out to them right now, and by whom.</summary>
        FishRt Petting(ShyRt s, out NetPlayer np)
        {
            np = NetPlayer.Get(s.by);
            if (np == null || Time.time - s.petAt > 0.55f || !fish.TryGetValue(s.uid, out var f)) return null;
            if (f.c != FC.Net || (ulong)f.cid != s.by || f.a.state == FishState.Dead) return null;
            return Vector3.Distance(Flat(np.transform.position), Flat(npcs[s.npc].transform.position)) < PetReach + 0.5f ? f : null;
        }

        /// <summary>How near you have to be to hold somebody out to them, metres.</summary>
        public const float PetReach = 2.6f;

        void Stroke(ShyRt s, FishRt f, NetPlayer np, Npc n, float dt)
        {
            if (s.state != 1)
            {
                s.state = 1;
                s.t = 0;
                s.lastPos = np.transform.position;
                s.lastYaw = np.yaw;
                s.tenseT = Mathf.Max(s.tenseT, 1.4f);
            }
            var sp = f.a.sp;
            // somebody who runs about or spins round with an animal in hand makes it nervous
            float per = 1f / Mathf.Max(dt, 0.001f);
            float v = (np.transform.position - s.lastPos).magnitude * per, w = Mathf.Abs(Mathf.DeltaAngle(np.yaw, s.lastYaw)) * per;
            s.lastPos = np.transform.position;
            s.lastYaw = np.yaw;
            s.jerk = Mathf.Lerp(s.jerk, Mathf.Clamp01(v * 0.6f - 0.2f) + Mathf.Clamp01(w / 140f - 0.25f), 1f - Mathf.Exp(-5f * dt));
            float rate = Shy.Nerves(sp);
            if ((s.tenseT -= dt) <= 0f)
            {
                s.tense = !s.tense;
                s.tenseT = s.tense ? 1.25f : (1.6f + (float)srng.NextDouble() * 2.4f) * Mathf.Clamp(0.125f / rate, 0.6f, 1.4f);
                if (s.tense) S_Sound(SfxId.Squeak, np.AimPoint);
            }
            s.nerves += rate * (s.tense ? 3f : 1f) * (1f + 2.2f * s.jerk) * dt;
            s.trust += dt / 7.5f * (s.tense ? 0.4f : 1f);
            ShyFeels(s, sp);
            // (they come closer the braver they get)
            if ((s.stepT -= dt) <= 0f)
            {
                s.stepT = 0.5f;
                var d = Flat(n.transform.position - np.transform.position);
                if (d.sqrMagnitude > 0.01f)
                {
                    var by = Flat(np.transform.position) + d.normalized * Mathf.Lerp(1.6f, 1.12f, s.trust);
                    var to = NavGrid.FreeSpot(by + Vector3.up * n.transform.position.y, 0.6f);
                    if (Vector3.Distance(Flat(to), Flat(s.spot)) > 0.16f)
                    {
                        s.spot = to;
                        E(Op.NpcGoal).I(s.npc).V(to).B(0);
                    }
                }
            }
            if (s.nerves >= 1f) Bolt(s, f, n);
            else if (s.trust >= 1f) MadeFriends(s, f, n);
        }

        void ShyFeels(ShyRt s, FishSpecies sp)
        {
            if (s.nerves > 0.72f && !s.alarm)
            {
                s.alarm = true;
                ShySay(s, Pick("It's LOOKING at me!", "Is it supposed to do that?!", "It moved. IT MOVED."));
            }
            else if (s.nerves < 0.3f) s.alarm = false;
            if (s.trust > 0.4f && !s.warm)
            {
                s.warm = true;
                ShySay(s, Pick("Oh! It's not slimy at all.", "It's so soft... I'm TOUCHING it!", "Look at those tiny feet! Does it have feet?", "Hello, " + sp.name + ". I'm very brave."));
            }
        }

        /// <summary>Somebody talks to them.</summary>
        void ShyTalk(ShyRt s)
        {
            if (!s.here || s.state != 0) return;
            string who = Shy.Names[(int)s.want];
            ShySay(s, Pick("I came to meet " + who + ". Could you hold it, please? With the glove?", "Is " + who + " heavy? Is it cold? Does it have... opinions?",
                "My doctor says " + who + " would be good for me."));
        }

        void ShySay(ShyRt s, string line)
        {
            s.sayCd = 26f;
            E(Op.NpcSay).I(s.npc).Str(line);
            Commit();
        }

        void ShyLeaves(ShyRt s, byte state, string line)
        {
            s.state = state;
            s.t = 0;
            s.tense = false;
            s.spot = root.TransformPoint(info.shopperDoor);
            if (line != null) E(Op.NpcSay).I(s.npc).Str(line);
            E(Op.NpcGoal).I(s.npc).V(s.spot).B(0);
            S_Shy(s);
        }

        /// <summary>The animal has had enough: down on the floor, and the customer out of the door.</summary>
        void Bolt(ShyRt s, FishRt f, Npc n)
        {
            var a = n.transform.position;
            var np = NetPlayer.Get(s.by);
            var at = np != null ? Vector3.Lerp(a, np.transform.position, 0.5f) : a;
            f.a.dryTime = 0;
            S_MoveFish(f, FC.Floor, 0, ToLocalRoot(at + Vector3.up * 0.1f));
            S_Fx(1, at + Vector3.up * 0.2f, Vector3.up);
            var away = Flat(np != null ? a - np.transform.position : Vector3.forward).normalized;
            E(Op.NpcReact).I(s.npc).B((byte)NpcHit.Shove).V(away).B((byte)Face.Shocked).Str(Pick("EEEEEK! IT JUMPED!", "NOPE. NOPE NOPE NOPE!", "AAAH! TELL MY MUM I WAS BRAVE!"));
            S_Toast("The " + f.a.sp.name + " had enough and jumped! Catch it. (Next time: let go of [E] when it tenses up.)", ToastKind.Bad);
            ShyLeaves(s, 3, null);
        }

        /// <summary>Two new friends. The animal moves out, unless it isn't for sale (or not grown up): then there is a tip.</summary>
        void MadeFriends(ShyRt s, FishRt f, Npc n)
        {
            var sp = f.a.sp;
            var above = n.transform.position + Vector3.up * 2f;
            int mark = cameFrom.TryGetValue(f.a.uid, out int tid) && tanks.TryGetValue(tid, out var t) ? t.mark : 0;
            Meta.I.xp += 15;
            S_Stat(Stat.Brave);
            if (mark == Breeding.Keep || f.young > 0)
            {
                int tip = Mathf.Clamp(20 + sp.price / 4, 20, 160);
                S_Stat(Stat.Earned, tip);
                ShyLeaves(s, 2, Pick("It likes me! Thank you. THANK YOU.", "I held a " + sp.name + "! Wait till they hear about this!", "I'm not scared any more. Only a bit. Here, for you."));
                Money(tip, s.want == Shy.Kind.Snake ? "Tip from a brave snake friend" : "Tip from a very brave customer", above);
                return;
            }
            int price = Mathf.RoundToInt(Shy.Pay(sp.price) * (1f + mark / 100f) * (f.a.sick > 0.3f ? 0.5f : 1f));
            bool wasHot = f.hot;
            S_RemoveFish(f);
            Meta.I.fishSold++;
            S_Stat(Stat.Earned, price);
            if (wasHot) HotSold(f);
            ShyLeaves(s, 2, Pick("We're going home, you and I. I'll call you Fluffy.", "It picked ME! Take my money. All of it.", "I'm not scared of you any more, " + sp.name + ". Let's go home!"));
            Money(price, "A shy customer fell in love with your " + sp.name, above);
        }

        /// <summary>Closing time.</summary>
        void ShyGoesHome()
        {
            if (shy != null && shy.state < 2) ShyLeaves(shy, 4, Pick("Oh thank goodness. I mean: what a pity!", "Closing? I was JUST about to be brave."));
        }

        // ------------------------------------------------------------------ what the crew does
        /// <summary>Cmd.Pet: holding an animal out to the customer (sent again and again while [E] is down), or pulling it back.</summary>
        void OnPet(ulong from, R r, NetPlayer np)
        {
            int id = r.I();
            bool on = r.Bo();
            var s = shy;
            if (s == null || np == null || s.npc != id || !s.here || s.state >= 2 || !npcs.TryGetValue(id, out var n) || TinyOf(from) != null) return;
            if (!on) { if (s.by == from) s.petAt = -99f; return; }
            if (s.by != from && Time.time - s.petAt < 0.55f) return; // (one at a time, please)
            if (Vector3.Distance(Flat(np.transform.position), Flat(n.transform.position)) > PetReach + 0.3f) return;
            FishRt f = null;
            foreach (var x in FishIn(FC.Net, (int)from)) if (x.a.sp.critter != null && x.a.state != FishState.Dead) f = x;
            if (f == null) return;
            if (Shy.Of(f.a.sp) != s.want)
            {
                if (Time.time - s.wrongAt < 3f) return;
                s.wrongAt = Time.time;
                ShySay(s, Pick("That's very nice. But it's not " + Shy.Names[(int)s.want] + ".", "Oh no, not that one! " + Shy.Names[(int)s.want] + ", please.",
                    "Is that supposed to be " + Shy.Names[(int)s.want] + "?"));
                return;
            }
            s.by = from;
            s.uid = f.a.uid;
            s.petAt = Time.time;
        }

        // ------------------------------------------------------------------ replication
        void S_Shy(ShyRt s)
        {
            var w = E(Op.Shy).I(s != null ? s.npc : -1);
            if (s != null)
            {
                WriteShy(w, s);
                s.sent = Mathf.RoundToInt(s.trust * 50f) | Mathf.RoundToInt(s.nerves * 50f) << 8 | (s.tense ? 1 << 16 : 0);
                s.sentAt = Time.time;
            }
            Commit();
        }

        static void WriteShy(W w, ShyRt s) => w.B((byte)s.want).B((byte)(s.state | (s.tense ? 16 : 0) | (s.here ? 32 : 0)))
            .B((byte)Mathf.RoundToInt(Mathf.Clamp01(s.trust) * 255f)).B((byte)Mathf.RoundToInt(Mathf.Clamp01(s.nerves) * 255f)).I(s.uid);

        void WriteShySnapshot(W w)
        {
            if (shy != null) WriteShy(w.B(Op.Shy).I(shy.npc), shy);
        }

        void ApplyShy(R r)
        {
            int id = r.I();
            if (id < 0) { shy = null; return; }
            var s = shy != null && shy.npc == id ? shy : new ShyRt { npc = id };
            int was = s.shown;
            s.want = (Shy.Kind)r.B();
            byte st = r.B();
            float trust = r.B() / 255f, nerves = r.B() / 255f;
            s.uid = r.I();
            s.state = (byte)(st & 15);
            if (!IsServer)
            {
                s.tense = (st & 16) != 0;
                s.here = (st & 32) != 0;
                s.trust = trust;
                s.nerves = nerves;
            }
            shy = s;
            s.shown = s.state;
            if (was == s.state || !npcs.TryGetValue(id, out var n)) return;
            if (s.state == 2)
                for (int i = 0; i < 5; i++)
                    Love.Heart(n.transform.position + new Vector3(Random.Range(-0.35f, 0.35f), 1.45f + i * 0.14f, Random.Range(-0.35f, 0.35f)));
        }

        /// <summary>The player nearest to this place, if one is that near.</summary>
        static NetPlayer NearestTo(Vector3 at, float reach)
        {
            NetPlayer best = null;
            foreach (var np in NetPlayer.All)
            {
                if (np == null) continue;
                float d = Vector3.Distance(np.transform.position, at);
                if (d < reach) { reach = d; best = np; }
            }
            return best;
        }

        /// <summary>The customer's pose, on every screen: they look at whoever comes over, reach for the animal while stroking it, and
        /// run away with wide eyes.</summary>
        public void ShyPose(Npc n, float speed, float dt)
        {
            var s = shy;
            if (s == null || s.npc != n.id || n.rig == null) return;
            if (s.state == 3) n.rig.expr = (int)Face.Shocked;
            if (n.reactT > 0) return;
            var who = s.state == 1 && fish.TryGetValue(s.uid, out var f) && f.c == FC.Net ? NetPlayer.Get((ulong)f.cid) : null;
            if (s.state == 0 && s.here) who = NearestTo(n.transform.position, 3.2f); // (whoever comes over to them is looked at)
            if (who == null) return;
            var d = who.transform.position - n.transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 0.01f && speed < 0.1f)
                n.transform.rotation = Quaternion.Slerp(n.transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-6f * dt));
            n.rig.hasLook = true;
            n.rig.lookAt = who.transform.position + Vector3.up * (s.state == 1 ? 1.15f : 1.5f);
            if (s.state != 1) return;
            n.rig.emote = s.tense ? 0 : 7;
            if (s.tense || s.nerves > 0.72f) n.rig.expr = (int)Face.Shocked;
        }
    }
}
