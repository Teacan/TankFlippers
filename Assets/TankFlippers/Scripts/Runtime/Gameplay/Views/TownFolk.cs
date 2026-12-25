using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>Shopkeepers, walkers and what they say.</summary>
    public partial class TownView
    {
        // ------------------------------------------------------------------ speech bubbles
        class Bubble { public TextMeshPro t; public Transform follow; public float h, life; }
        readonly List<Bubble> bubbles = new List<Bubble>();

        public void Say(Transform who, float height, string text)
        {
            var rig = who.GetComponent<CharRig>();
            Voice.Say(rig, text, who.GetHashCode(), 0.8f);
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
    }
}
