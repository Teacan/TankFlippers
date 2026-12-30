using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Shopkeepers, walkers and what they say.</summary>
    public partial class TownView
    {
        // ------------------------------------------------------------------ talking
        /// <summary>Somebody in town says something: heard, and read above their head. `toMe` = to the player (a shopkeeper), not just to anybody.</summary>
        public void Say(Transform who, float height, string text, string name = null, bool toMe = false)
        {
            Voice.Say(who.GetComponent<CharRig>(), text, who.GetHashCode(), 0.8f);
            SpeechLabels.Say(who, height, name, text, toMe);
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
            Folk.Get("walker" + i, parent, tf => CharArt.Build(tf, CharArt.NpcLook(0, i), Layers.Default));
        public static CharRig ShopKeeper(int i, int look, Transform parent) =>
            Folk.Get("keeper" + i + "/" + look, parent, tf => CharArt.Build(tf, CharArt.NpcLook(look, 30 + i), Layers.Default));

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
                    Say(kr.rig.transform, kr.rig.height, kr.k.lines[rng.Next(kr.k.lines.Length)], null, true);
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
            public float s, dir, spd, lat, wait, down, hop, chatT, open, stood;
            public GameObject umbrella;
            public Vector3 pos, from, to, slip; // slip: what is left of a small step sideways at the last corner
            public Leg leg;
            public int kerb, next;
            public bool turned;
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
            int pi = 0;
            foreach (var p in peds)
            {
                UpdateUmbrella(p, pi++, dt);
                Stretch(p, out var la, out var lb);
                var a = root.TransformPoint(la);
                var ab = root.TransformPoint(lb) - a;
                float len = Mathf.Max(0.3f, ab.magnitude);
                var fwd = ab.sqrMagnitude > 0.01f ? ab.normalized : p.rig.transform.parent.forward;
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
                else if (p.leg == Leg.Wait) AtKerb(p, dt);
                else
                {
                    // politely stop for the player
                    var ahead = p.pos + fwd * p.dir * 0.9f;
                    if ((ahead - me).sqrMagnitude < 0.8f)
                    {
                        p.lat = Mathf.MoveTowards(p.lat, p.lat >= 0 ? 0.8f : -0.8f, dt * 1.5f);
                        move = p.spd * 0.3f;
                    }
                    else move = p.leg == Leg.Cross ? p.spd * 1.5f : p.spd;
                    p.s += move * p.dir * dt / len;
                    if (p.s > 1f || p.s < 0f)
                    {
                        p.s = Mathf.Clamp01(p.s);
                        if (Onward(p))
                        {
                            Stretch(p, out la, out lb);
                            a = root.TransformPoint(la);
                            ab = root.TransformPoint(lb) - a;
                            if (ab.sqrMagnitude > 0.01f) fwd = ab.normalized;
                            side = new Vector3(fwd.z, 0, -fwd.x);
                            p.slip = p.pos - (a + ab * p.s + side * p.lat);
                            p.slip.y = 0;
                            if (p.slip.sqrMagnitude > 4f) p.slip = Vector3.zero;
                        }
                        else
                        {
                            p.dir = -p.dir;
                            p.wait = 0.8f + (float)rng.NextDouble() * 2.5f;
                            if (rng.NextDouble() < 0.35) p.rig.emote = 6;
                        }
                    }
                }
                p.hop = Mathf.Max(0, p.hop - dt);
                p.slip = Vector3.MoveTowards(p.slip, Vector3.zero, dt * 0.9f);
                p.pos = a + ab * p.s + side * p.lat + p.slip;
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
    }
}
