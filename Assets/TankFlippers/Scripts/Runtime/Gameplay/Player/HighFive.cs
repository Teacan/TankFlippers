using UnityEngine;

namespace TF
{
    /// <summary>The high five. [H] puts a hand up (emote 3, replicated); as soon as two hands are up near each other the server announces
    /// one clap (Op.HighFive) and every peer plays it for both: they step together and look at each other (each player's own machine moves
    /// them), swing, the palms meet between them, and down again. The bodies are posed from here (CharRig.LateUpdate), your own hand in
    /// ViewModel.UpdateFive. A busy right hand (tool, load, hose) stays where it is: then it's the left one.</summary>
    public static class HighFive
    {
        /// <summary>How near the other one has to be, how far apart the two stand when they clap (metres), how long a hand stays up
        /// (seconds).</summary>
        public const float Range = 2.8f, Near = 1.1f, Wait = 5f;
        /// <summary>Seconds into the clap: together, the palms meet, let go, hands down again, over.</summary>
        public const float Step = 0.2f, Hit = 0.34f, Off = 0.46f, Down = 0.72f, Len = 1f;
        const float Hop = 0.2f; // how high they jump into it
        /// <summary>Tests: the clap stands still at this moment (-1 = runs).</summary>
        public static float Hold = -1f;
        /// <summary>The last clap this machine saw: how far the other one's palm was from the meeting point at worst (metres), and how many
        /// claps there were (tests).</summary>
        public static float Gap;
        public static int Seen;

        static float S(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// <summary>Is this player able to lift a hand at all (not at a wheel, not carried about)?</summary>
        public static bool Can(NetPlayer p) => p != null && p.rig != null && World.I != null && World.I.synced
            && World.I.TinyState(p.OwnerClientId) != World.TinyCarried && World.I.RideOf(p.OwnerClientId) < 0
            && !(World.I.InTown && World.I.VanSeatOf(p.OwnerClientId) >= 0) && World.I.CartSeatOf(p.OwnerClientId) < 0;

        /// <summary>Somebody near who has a hand up and waits for yours (null = nobody).</summary>
        public static NetPlayer Waiting(NetPlayer me)
        {
            NetPlayer best = null;
            float bd = 1e9f;
            foreach (var o in NetPlayer.All)
            {
                if (o == null || o == me || o.emote != 3 || o.fiveT >= 0f || !Reach(me, o) || !Can(o)) continue;
                float d = (o.transform.position - me.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = o; }
            }
            return best;
        }

        /// <summary>Near enough for one another (`more` = the server's tolerance: everybody is a little further on their own
        /// screen).</summary>
        public static bool Reach(NetPlayer a, NetPlayer b, float more = 0f)
        {
            var d = b.transform.position - a.transform.position;
            float k = Mathf.Max(a.scale, b.scale);
            return d.magnitude < Range * k + more && Mathf.Abs(d.y) < 1.1f * k + more;
        }

        /// <summary>The server's word: these two clap now (Op.HighFive, on every peer).</summary>
        public static void Begin(ulong a, ulong b)
        {
            var p = NetPlayer.Get(a);
            var q = NetPlayer.Get(b);
            if (p == null || q == null || p.rig == null || q.rig == null) return;
            Start(p, b);
            Start(q, a);
            Seen++;
            Gap = 0f;
            var me = NetPlayer.Local;
            if (me != p && me != q) return;
            if (PlayerTools.I != null) PlayerTools.I.HandDown();
            if (PlayerController.I != null) PlayerController.I.FiveStep(me == p ? q : p);
            Sfx.Play(SfxId.Whoosh, 0.35f, 1.5f);
        }

        static void Start(NetPlayer p, ulong with)
        {
            if (p.fiveUp <= 0.01f) p.fiveLeft = Busy(p);
            p.fiveT = 0f;
            p.fiveWith = with;
            p.fiveUp = Mathf.Max(p.fiveUp, 0.02f);
            // how high this one's palm gets without stretching: shoulder + most of the arm + the hop
            var arm = p.rig.armR;
            p.fiveTop = arm == null || p.rig.palmR == null ? 1.65f
                : arm.position.y - p.transform.position.y
                    + (Hop * p.scale + 0.78f * p.rig.palmR.localPosition.magnitude * arm.parent.lossyScale.y);
        }

        /// <summary>The right hand has something in it.</summary>
        static bool Busy(NetPlayer p) =>
            p.tool != 0
                || World.I != null && (World.I.HeldBy(p.OwnerClientId) != null || World.I.CarriedBy(p.OwnerClientId) != World.NoOne);

        /// <summary>Once per frame for every player (NetPlayer.Update).</summary>
        public static void Tick(NetPlayer p, float dt)
        {
            if (p.fiveT >= 0f)
            {
                float was = p.fiveT;
                p.fiveT += dt;
                if (Hold >= 0f) p.fiveT = Mathf.Max(was, Mathf.Min(p.fiveT, Hold));
                var q = NetPlayer.Get(p.fiveWith);
                if (was < Hit && p.fiveT >= Hit && q != null && (p.OwnerClientId < p.fiveWith || q.fiveT < 0f)) Clap(p, q);
                if (p.fiveT >= Len || q == null) p.fiveT = -1f;
            }
            bool up = p.fiveT >= 0f ? p.fiveT < Down : p.emote == 3 && Can(p);
            if (up && p.fiveUp <= 0f) p.fiveLeft = Busy(p);
            p.fiveUp = Mathf.MoveTowards(p.fiveUp, up ? 1f : 0f, dt * (up ? 5f : 3.6f));
        }

        static void Clap(NetPlayer a, NetPlayer b)
        {
            var c = Point(a, b);
            float k = (a.scale + b.scale) * 0.5f;
            Fx.Scale = k;
            Fx.Stars(c, 14);
            Fx.Sparkle(c, 14);
            Fx.Dust(c, Vector3.up, new Color(1f, 0.95f, 0.75f), 6);
            Fx.Scale = 1f;
            Sfx.At(SfxId.HighFive, c);
            if (a.IsOwner || b.IsOwner) CamShake.Add(0.3f);
        }

        /// <summary>Where the two palms meet: half way between them, as high as both can reach.</summary>
        public static Vector3 Point(NetPlayer a, NetPlayer b)
        {
            var c = (a.transform.position + b.transform.position) * 0.5f;
            c.y += Mathf.Clamp((a.fiveTop + b.fiveTop) * 0.5f, 1.58f * Mathf.Min(a.scale, b.scale), 1.76f * Mathf.Max(a.scale, b.scale));
            return c;
        }

        /// <summary>The way to the other one, level (or straight ahead while waiting).</summary>
        static Vector3 To(NetPlayer p, NetPlayer q)
        {
            var d = q != null ? q.transform.position - p.transform.position : p.transform.forward;
            d.y = 0;
            return d.sqrMagnitude > 1e-4f ? d.normalized : p.transform.forward;
        }

        /// <summary>From one key position to the next: hand up → swing back → the palm on theirs → bounced off.</summary>
        static Vector3 Path(NetPlayer p, Vector3 up, Vector3 back, Vector3 hit)
        {
            float t = p.fiveT;
            if (t < 0f) return up;
            if (t < Hit - 0.12f) return Vector3.Lerp(up, back, S(t / (Hit - 0.12f)));
            if (t < Hit) { float k = (t - Hit + 0.12f) / 0.12f; return Vector3.Lerp(back, hit, k * k); }
            if (t < Off) return hit;
            return Vector3.Lerp(hit, Vector3.Lerp(up, back, 0.5f), S((t - Off) / (Down - Off)));
        }

        /// <summary>The body: a little hop into it, knees bent before and after.</summary>
        public static void Body(NetPlayer p, ref float bodyY, ref float tilt)
        {
            float t = p.fiveT;
            if (t < 0f) return;
            float crouch = Mathf.Sin(Mathf.Clamp01(t / 0.2f) * Mathf.PI) * 0.05f,
                hop = Mathf.Sin(Mathf.Clamp01((t - 0.18f) / 0.42f) * Mathf.PI) * Hop;
            bodyY += hop - crouch;
            tilt += (S(t / Hit) - S((t - Off) / 0.3f)) * 9f - Mathf.Sin(Mathf.Clamp01(t / 0.24f) * Mathf.PI) * 7f;
        }

        /// <summary>The arm of a body everybody else sees (and of your own shadow), after the ordinary animation. The arms are straight:
        /// they turn to the target and give a little in length.</summary>
        public static void Arm(NetPlayer p, CharRig rig)
        {
            var arm = p.fiveLeft ? rig.armL : rig.armR;
            var palm = p.fiveLeft ? rig.palmL : rig.palmR;
            var rest = p.fiveLeft ? rig.armR : rig.armL;
            if (rest != null && rest.localScale != Vector3.one) rest.localScale = Vector3.one;
            if (arm == null || palm == null) return;
            if (p.fiveUp <= 0f) { arm.localScale = Vector3.one; return; }
            var q = p.fiveT >= 0f ? NetPlayer.Get(p.fiveWith) : null;
            float side = p.fiveLeft ? -1f : 1f, big = arm.parent.lossyScale.y, reach = palm.localPosition.magnitude * big;
            Vector3 F = To(p, q), R = Vector3.Cross(Vector3.up, F) * side, from = arm.position;
            // clear of a big head; a small wave while waiting
            float a = (12f + rig.armUp + (p.fiveT < 0f ? Mathf.Sin(Time.time * 7f) * 5f : 0f)) * Mathf.Deg2Rad;
            var up = from + (Vector3.up * Mathf.Cos(a) + R * Mathf.Sin(a) + F * 0.22f).normalized * reach;
            var back = from + (Vector3.up * 0.9f + R * 0.45f - F * 0.4f).normalized * reach;
            var at = q != null ? Path(p, up, back, Point(p, q) - F * 0.006f) : up;
            var to = at - from;
            if (to.sqrMagnitude < 1e-6f) return;
            // the arm's length first (only along itself), then the turn that brings the palm exactly there
            var l = palm.localPosition;
            float want = Mathf.Clamp(to.magnitude, reach * 0.7f, reach * 1.45f) / big,
                k = Mathf.Lerp(1f, Mathf.Sqrt(Mathf.Max(0.01f, want * want - l.x * l.x - l.z * l.z)) / Mathf.Max(0.01f, Mathf.Abs(l.y)),
                    S(p.fiveUp));
            arm.localScale = new Vector3(1f, k, 1f);
            arm.localRotation = Quaternion.Slerp(arm.localRotation, Carry.ArmRot(arm, new Vector3(l.x, l.y * k, l.z), to, F, !p.fiveLeft),
                S(p.fiveUp));
            if (q != null && p.fiveT >= Hit && p.fiveT < Off && !p.IsOwner) Gap = Mathf.Max(Gap, Vector3.Distance(palm.position, at));
        }

        /// <summary>Your own hand in first person: where the palm is, and how the hand is turned (fingers along +z, its back along
        /// +y).</summary>
        public static void Mine(NetPlayer p, Transform cam, out Vector3 palm, out Quaternion rot)
        {
            float k = p.scale, side = p.fiveLeft ? -1f : 1f;
            Vector3 C(float x, float y, float z) => cam.position + cam.rotation * (new Vector3(x * side, y, z) * k);
            var q = p.fiveT >= 0f ? NetPlayer.Get(p.fiveWith) : null;
            var F = To(p, q);
            float w = p.fiveT < 0f ? Mathf.Sin(Time.time * 7f) : 0f;
            var up = C(0.25f + w * 0.012f, 0.07f, 0.5f);
            var at = q != null ? Path(p, up, C(0.25f, 0.1f, 0.34f), Point(p, q) + F * -0.012f) : up;
            palm = Vector3.Lerp(C(0.3f, -0.5f, 0.3f), at, S(p.fiveUp));
            var fingers = cam.rotation * new Vector3((0.14f + w * 0.07f) * side, 1f, 0.12f);
            var away = -cam.forward;
            float m = p.fiveT < 0f ? 0f : S((p.fiveT - Hit + 0.12f) / 0.12f) - S((p.fiveT - Off) / 0.2f);
            rot = Quaternion.Slerp(Quaternion.LookRotation(fingers, away), Quaternion.LookRotation(Vector3.up + F * 0.08f, -F), m);
        }
    }
}
