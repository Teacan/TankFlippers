using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The server's side of <see cref="Wishes"/>: what the client ordered for their dream tank and how good it looks, and the
    /// twists of a job (the VIP's mood, fish on the floor, a flooded room). Progress is replicated in <see cref="Meta"/>.</summary>
    public partial class World
    {
        readonly HashSet<int> runaways = new HashSet<int>();
        /// <summary>The last job's bill (tests).</summary>
        public string lastReport = "";
        float floodStart, vipNetT, vipWarnAt = -99;

        void ResetWish()
        {
            runaways.Clear();
            floodStart = 0;
            vipNetT = 0;
            Meta.I.vip = -1;
            Meta.I.style = 0;
            Meta.I.styleHint = Wishes.Hint.First;
            Meta.I.twist = 0;
        }

        // ------------------------------------------------------------------ the client's order
        /// <summary>What the boxes hold: enough pieces of the theme, no two alike if possible, and one or two that somebody ordered by
        /// mistake (leave those in their box or on the lawn).</summary>
        List<int> WishOrder(JobOffer j, System.Random rng)
        {
            var pool = Wishes.Pool(j.water);
            var fit = Wishes.Pieces(j.wish, j.water, pool);
            var order = new List<int>();
            var left = new List<ItemDef>(fit);
            for (int i = 0; i < j.decorWanted; i++)
            {
                if (left.Count == 0) left.AddRange(fit);
                int k = rng.Next(left.Count);
                order.Add(left[k].id);
                left.RemoveAt(k);
            }
            var odd = pool.FindAll(d => !Wishes.Fits(d, j.wish) && d.price >= 12 && !Rides.Afloats(d.model));
            for (int i = 0; i < 1 + rng.Next(2) && odd.Count > 0; i++) order.Insert(rng.Next(order.Count + 1), odd[rng.Next(odd.Count)].id);
            return order;
        }

        // ------------------------------------------------------------------ the look
        struct Piece
        {
            public PropRt p;
            public Vector3 at;
            public float rad, tall;
        }

        /// <summary>How well the pieces the crew put in fit the wish and stand in the tank (0..1), and what is missing most.</summary>
        public float StyleScore(JobOffer j, out Wishes.Hint hint)
        {
            hint = Wishes.Hint.First;
            int n = 0, fit = 0, straight = 0, want = Wishes.Wanted(j);
            var kinds = new HashSet<int>();
            var by = new Dictionary<int, List<Piece>>();
            foreach (var p in props.Values)
            {
                if (p.tank < 0 || p.holder != NoOne || p.flying || p.v == null || jobDecorOrig.ContainsKey(p.id)) continue;
                if (p.def.cat != ItemCat.Decor && p.def.cat != ItemCat.Plant || !tanks.TryGetValue(p.tank, out var t) || t.show) continue;
                n++;
                if (Wishes.Fits(p.def, j.wish)) { fit++; kinds.Add(p.def.id); }
                if (Vector3.Dot(p.T.up, Vector3.up) > 0.9f) straight++;
                if (!by.TryGetValue(p.tank, out var l)) by[p.tank] = l = new List<Piece>();
                var b = p.v.mf.sharedMesh != null ? p.v.mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.1f);
                float s = p.T.localScale.x;
                l.Add(new Piece { p = p, at = t.v.WorldToLocal(p.T.position), rad = Mathf.Min(b.extents.x, b.extents.z) * s,
                    tall = b.size.y * s });
            }
            if (n == 0) return 0;
            float theme = Mathf.Clamp01(fit / (float)want) * (1f - 0.8f * (n - fit) / n);
            float mix = Mathf.Clamp01(kinds.Count / (float)Mathf.Min(want, 4));
            float spread = 0, room = 0, depth = 0;
            foreach (var kv in by)
            {
                Layout(kv.Value, tanks[kv.Key].v.spec.size, out float a, out float b, out float c);
                float w = kv.Value.Count / (float)n;
                spread += a * w;
                room += b * w;
                depth += c * w;
            }
            float up = straight / (float)n;
            // the biggest loss is what the client mentions
            float worst = 0.03f;
            var h = Wishes.Hint.Love;
            void Lose(float points, Wishes.Hint what) { if (points > worst) { worst = points; h = what; } }
            Lose(0.4f * (1f - Mathf.Clamp01(fit / (float)want)) + (fit < want ? 0.02f : 0f), Wishes.Hint.More);
            Lose(0.4f * Mathf.Clamp01(fit / (float)want) * 0.8f * (n - fit) / n, Wishes.Hint.Wrong);
            Lose(0.12f * (1f - mix), Wishes.Hint.Twins);
            Lose(0.2f * (1f - spread), Wishes.Hint.Spread);
            Lose(0.12f * (1f - room), Wishes.Hint.Crowded);
            Lose(0.08f * (1f - depth), Wishes.Hint.Tall);
            Lose(0.08f * (1f - up), Wishes.Hint.Fallen);
            hint = h;
            return Mathf.Clamp01(0.4f * theme + 0.12f * mix + 0.2f * spread + 0.12f * room + 0.08f * depth + 0.08f * up);
        }

        /// <summary>One tank: over how much of its width the pieces stand, whether they have room, and whether the tall ones stand
        /// behind the small ones (+z is the front).</summary>
        static void Layout(List<Piece> l, Vector3 size, out float spread, out float room, out float depth)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            int pairs = 0, tight = 0, steps = 0, good = 0;
            for (int i = 0; i < l.Count; i++)
            {
                lo = Mathf.Min(lo, l[i].at.x);
                hi = Mathf.Max(hi, l[i].at.x);
                for (int k = i + 1; k < l.Count; k++)
                {
                    pairs++;
                    var d = l[i].at - l[k].at;
                    if (new Vector2(d.x, d.z).magnitude < (l[i].rad + l[k].rad) * 0.72f) tight++;
                    float a = l[i].tall, b = l[k].tall;
                    if (Mathf.Max(a, b) < Mathf.Min(a, b) * 1.5f) continue;
                    steps++;
                    if ((a > b ? l[i].at.z - l[k].at.z : l[k].at.z - l[i].at.z) < 0.03f) good++;
                }
            }
            // (their centres count, not how fat they are: a heap of big ones is still a heap)
            spread = l.Count < 2 ? 0.7f : Mathf.Clamp01((hi - lo) / Mathf.Max(0.1f, size.x * 0.5f));
            room = pairs == 0 ? 1f : 1f - tight / (float)pairs;
            depth = steps == 0 ? 1f : good / (float)steps;
        }

        // ------------------------------------------------------------------ the twists
        /// <summary>Everything is in its place: now something goes wrong.</summary>
        void StartTwist(JobOffer j)
        {
            var rng = new System.Random(j.seed ^ 0x3131);
            var own = new List<TankRt>();
            foreach (var t in tanks.Values) if (!t.show && !t.shop && t.v != null) own.Add(t);
            if (own.Count == 0) return;
            switch (j.twist)
            {
                case Twist.Vip: PickVip(own); break;
                case Twist.Runaways: LetOut(j, own, rng); break;
                case Twist.Flood: Flood(j, own, rng); break;
            }
        }

        /// <summary>The most precious of the client's fish.</summary>
        void PickVip(List<TankRt> own)
        {
            FishRt best = null;
            foreach (int uid in jobFish)
                if (fish.TryGetValue(uid, out var f) && f.c == FC.Tank && own.Exists(t => t.id == f.cid)
                    && (best == null || f.a.sp.price > best.a.sp.price))
                    best = f;
            if (best == null) return;
            Meta.I.vip = best.a.uid;
            Meta.I.twist = 1;
        }

        void LetOut(JobOffer j, List<TankRt> own, System.Random rng)
        {
            var home = own[0];
            int n = Mathf.Clamp(Mathf.RoundToInt(j.fish * 0.3f), 2, 4);
            foreach (var f in FishIn(FC.Tank, home.id))
            {
                if (runaways.Count >= n || FishIn(FC.Tank, home.id).Count <= 1) break;
                if (!FloorSpot(home, 0.5f, 1.9f, rng, out var at)) continue;
                S_MoveFish(f, FC.Floor, 0, ToLocalRoot(at + Vector3.up * 0.05f));
                f.a.dryTime = -55f; // (they jumped out this very moment: time enough to run in with the net)
                runaways.Add(f.a.uid);
                if (f.a.sp.critter == null) S_Puddle(at, 0.6f);
            }
        }

        void Flood(JobOffer j, List<TankRt> own, System.Random rng)
        {
            float litres = 45f + 14f * j.stars;
            int n = 5 + rng.Next(3) + (own.Count > 1 ? 2 : 0), laid = 0;
            for (int i = 0; i < n * 8 && laid < n; i++)
            {
                if (!FloorSpot(own[i % own.Count], 0.4f, 4.2f, rng, out var at) || PuddleAt(at, 0.3f) != null) continue;
                laid++;
                S_Puddle(at, litres / n * (0.7f + 0.6f * (float)rng.NextDouble()), true);
            }
            floodStart = WetLitres();
        }

        /// <summary>A free spot on the floor in front of a tank, in the same room and with room to stand on.</summary>
        bool FloorSpot(TankRt t, float near, float far, System.Random rng, out Vector3 at)
        {
            var s = t.v.spec.size;
            var front = t.v.transform.TransformPoint(new Vector3(0, 0, s.z * 0.5f + 0.35f));
            front.y = t.v.transform.position.y + 1.1f;
            for (int i = 0; i < 24; i++)
            {
                float x = ((float)rng.NextDouble() - 0.5f) * (s.x + far), z = s.z * 0.5f + near + (far - near) * (float)rng.NextDouble();
                var p = t.v.transform.TransformPoint(new Vector3(x, 0, z));
                p.y = front.y;
                if (Physics.Linecast(front, p, Layers.World, QueryTriggerInteraction.Ignore)
                    || Physics.CheckCapsule(p + Vector3.down * 0.7f, p + Vector3.up * 0.3f, 0.3f,
                        Layers.M(Layers.Default, Layers.Glass, Layers.Interact, Layers.Prop), QueryTriggerInteraction.Ignore)
                    || !Physics.Raycast(p, Vector3.down, out var hit, 1.6f, Layers.M(Layers.Default), QueryTriggerInteraction.Ignore)
                    || Mathf.Abs(hit.point.y - t.v.transform.position.y) > 0.25f)
                    continue;
                at = hit.point;
                return true;
            }
            at = front;
            return false;
        }

        /// <summary>The VIP keeps score: every second on the floor, in the net or in a dry bucket costs it some of its good mood.</summary>
        void WishTick(float dt)
        {
            var j = Meta.I.job;
            if (j == null || j.twist != Twist.Vip || locId != j.loc || Meta.I.vip < 0) return;
            if (!fish.TryGetValue(Meta.I.vip, out var f) || f.a.state == FishState.Dead) { Meta.I.twist = 0; return; }
            float lose = 0;
            string why = null;
            vipNetT = f.c == FC.Net || f.c == FC.Pocket ? vipNetT + dt : 0;
            if (f.c == FC.Floor) { lose = 0.07f; why = "is lying on the FLOOR"; }
            else if (vipNetT > 4f) { lose = 0.025f; why = "doesn't like nets"; }
            else if (f.c == FC.Bucket && f.a.sp.critter == null && props.TryGetValue(f.cid, out var b) && BucketPct(b) < BucketLow)
            {
                lose = 0.05f;
                why = "sits in a DRY bucket";
            }
            else if (f.c == FC.Tank && f.a.sick > 0.15f) { lose = 0.02f; why = "feels unwell in there"; }
            if (lose <= 0) return;
            Meta.I.twist = Mathf.Max(0, Meta.I.twist - lose * dt);
            if (Time.time - vipWarnAt < 9f) return;
            vipWarnAt = Time.time;
            S_Toast(Wishes.VipName(j) + " " + why + ". This will be in the review.", ToastKind.Warn);
        }

        /// <summary>Twice a second: how the look and the twist are doing (for everybody's checklist).</summary>
        void WishProgress(JobOffer j)
        {
            var m = Meta.I;
            if (j.wish > 0)
            {
                m.style = StyleScore(j, out var h);
                m.styleHint = h;
            }
            if (j.twist == Twist.Flood) m.twist = floodStart < 1f ? 1f : Mathf.Clamp01(1f - WetLitres() / floodStart);
            if (j.twist == Twist.Runaways) m.twist = Saved(out int all) / (float)Mathf.Max(1, all);
        }

        int Saved(out int all)
        {
            all = runaways.Count;
            int n = 0;
            foreach (int uid in runaways)
                if (fish.TryGetValue(uid, out var f) && f.a.state != FishState.Dead && f.c == FC.Tank) n++;
            return n;
        }

        // ------------------------------------------------------------------ payday
        /// <summary>The extra money of the wish and the twist, with a line each in the report. `xp` = its share of experience.</summary>
        int WishPay(JobOffer j, float comp, System.Text.StringBuilder sb, out float xp)
        {
            int sum = 0;
            xp = 1f;
            string C(string col, string s) => "<color=#" + col + ">" + s + "</color>\n";
            if (j.wish > 0)
            {
                var t = Wishes.Of(j);
                float s = Meta.I.style;
                int tip = Mathf.RoundToInt(Wishes.StylePay(j, s) * comp);
                sb.Append(C("ffd98a", t.name + ", style " + Mathf.RoundToInt(s * 100) + "%: " + (tip > 0 ? "tip +$" + tip : "no tip")
                    + "  <color=#c8d0f0>\"" + (Wishes.Tip(s) > 0.6f ? t.love : t.meh) + "\"</color>"));
                sum += tip;
                xp += 0.3f * Wishes.Tip(s) * comp;
                if (s >= 0.85f) S_Stat(Stat.Styled);
            }
            int won = 0;
            switch (j.twist)
            {
                case Twist.Rush:
                    won = comp > 0.9f ? Wishes.RushPay(j, Meta.I.jobTime) : 0;
                    sb.Append(won > 0 ? C("ffb0a0", "Just in time! Rush bonus: +$" + won)
                        : C("a0a8c8", comp > 0.9f ? "Too late for the rush bonus. The guests saw the bucket." : "No rush bonus for half a job."));
                    break;
                case Twist.Vip:
                {
                    bool alive = fish.TryGetValue(Meta.I.vip, out var f) && f.a.state != FishState.Dead, home = alive && f.c == FC.Tank;
                    string who = Wishes.VipName(j);
                    if (!alive)
                    {
                        int bill = Wishes.VipBill(j);
                        sum -= bill;
                        sb.Append(C("ff6060", who + " is no more. The lawyer's bill: -$" + bill));
                    }
                    else
                    {
                        won = home && !f.stolen ? Mathf.RoundToInt(Wishes.VipPay(j, Meta.I.twist) * comp) : 0;
                        sb.Append(won > 0 ? C("ffe07a", who + " is " + Mathf.RoundToInt(Meta.I.twist * 100) + "% happy: +$" + won)
                            : C("a0a8c8", who + " gives you one star. Out of ten."));
                    }
                    break;
                }
                case Twist.Runaways:
                {
                    int n = Saved(out int all);
                    won = Mathf.RoundToInt(Wishes.RunPay(j, n / (float)Mathf.Max(1, all)) * comp);
                    sb.Append(C(n == all ? "9aff9a" : "a0a8c8", "Runaways back home: " + n + " of " + all + (won > 0 ? ": +$" + won : "")));
                    break;
                }
                case Twist.Flood:
                    won = Mathf.RoundToInt(Wishes.FloodPay(j, Meta.I.twist) * comp);
                    sb.Append(won > 0 ? C("8ad0ff", "Floor " + Mathf.RoundToInt(Meta.I.twist * 100) + "% dry: +$" + won)
                        : C("a0a8c8", "The slippers are still floating."));
                    break;
            }
            if (won > 0) { S_Stat(Stat.Crises); xp += 0.15f; }
            return sum + won;
        }
    }
}
