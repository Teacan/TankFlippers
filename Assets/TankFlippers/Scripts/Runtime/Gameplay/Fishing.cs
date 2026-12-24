using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TF
{
    /// <summary>A fishing rod that bends: cork handle, a reel with a crank, and a tapered blank of short pieces, each turned a
    /// little further towards whatever pulls at the tip. Origin in the grip, pointing along +z.</summary>
    public class FishingRod : MonoBehaviour
    {
        const int N = 9;
        const float Seg = 0.17f, Z0 = 0.2f;
        readonly Transform[] seg = new Transform[N];
        public Transform tip, crank;
        float turn;
        /// <summary>The crank's knob and the butt of the handle, for the left hand (rod space).</summary>
        public Vector3 Knob => crank.localPosition + Quaternion.Euler(turn, 0, 0) * new Vector3(-0.05f, 0.048f, 0);
        public static readonly Vector3 Butt = new Vector3(0, 0, -0.19f);

        public static FishingRod Make(Transform parent, int layer = -1)
        {
            var go = new GameObject("FishingRod");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<FishingRod>();
            Color32 cork = Mats.C32("c79a62"), corkD = Mats.C32("a87c48"), dark = Mats.C32("22262e"), blank = Mats.C32("2c4454"),
                wrap = Mats.C32("ff7a4a"), steel = Mats.C32("c8ced6");
            var mb = new MB();
            mb.Tube(new List<Vector3> { new Vector3(0, 0, -0.27f), new Vector3(0, 0, -0.25f), new Vector3(0, 0, -0.12f),
                new Vector3(0, 0, -0.1f) }, new[] { 0.014f, 0.019f, 0.018f, 0.015f }, 12, cork);
            mb.Tube(new List<Vector3> { new Vector3(0, 0, -0.1f), new Vector3(0, 0, 0.09f) }, new[] { 0.0135f, 0.0135f }, 12, dark);
            mb.Tube(new List<Vector3> { new Vector3(0, 0, 0.09f), new Vector3(0, 0, 0.11f), new Vector3(0, 0, 0.19f),
                new Vector3(0, 0, 0.21f) }, new[] { 0.015f, 0.018f, 0.015f, 0.009f }, 12, corkD);
            mb.Sphere(new Vector3(0, 0, -0.275f), 0.016f, dark, 6, 10);
            // the reel, hanging under the handle
            mb.Tube(new List<Vector3> { new Vector3(0, -0.012f, 0.045f), new Vector3(0, -0.062f, 0.05f) }, new[] { 0.007f, 0.009f }, 8,
                dark);
            mb.Push(new Vector3(0, -0.082f, 0.05f), Quaternion.Euler(0, 0, 90));
            mb.Cylinder(new Vector3(0, -0.028f, 0), 0.056f, 0.03f, 0.03f, 18, steel);
            mb.Cylinder(new Vector3(0, -0.032f, 0), 0.006f, 0.037f, 0.037f, 18, dark);
            mb.Cylinder(new Vector3(0, 0.026f, 0), 0.006f, 0.037f, 0.037f, 18, dark);
            mb.Cylinder(new Vector3(0, -0.02f, 0), 0.04f, 0.0325f, 0.0325f, 18, wrap);
            mb.Pop();
            Mats.MakeObj("Handle", mb.ToMesh("rodhandle"), Mats.Vertex, go.transform, false);
            r.crank = new GameObject("Crank").transform;
            r.crank.SetParent(go.transform, false);
            r.crank.localPosition = new Vector3(-0.034f, -0.082f, 0.05f);
            var cm = new MB();
            cm.Tube(new List<Vector3> { Vector3.zero, new Vector3(-0.012f, 0, 0), new Vector3(-0.014f, 0.048f, 0) },
                new[] { 0.005f, 0.005f, 0.004f }, 6, steel);
            cm.Tube(new List<Vector3> { new Vector3(-0.012f, 0.048f, 0), new Vector3(-0.05f, 0.048f, 0) }, new[] { 0.009f, 0.01f }, 8,
                dark);
            Mats.MakeObj("CrankMesh", cm.ToMesh("rodcrank"), Mats.Vertex, r.crank, false);
            var p = go.transform;
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N, b = (i + 1f) / N;
                float ra = Mathf.Lerp(0.0092f, 0.0026f, a), rb = Mathf.Lerp(0.0092f, 0.0026f, b);
                var s = new GameObject("Seg" + i).transform;
                s.SetParent(p, false);
                s.localPosition = new Vector3(0, 0, i == 0 ? Z0 : Seg);
                var m = new MB();
                m.Tube(new List<Vector3> { Vector3.zero, new Vector3(0, 0, Seg) }, new[] { ra, rb }, 8, i == N - 1 ? Mats.C32("f4f0e4")
                    : blank);
                if (i % 2 == 1 || i == N - 1)
                {
                    m.Tube(new List<Vector3> { new Vector3(0, 0, Seg - 0.02f), new Vector3(0, 0, Seg - 0.002f) },
                        new[] { rb + 0.0024f, rb + 0.0024f }, 8, wrap);
                    m.Push(new Vector3(0, -rb - 0.009f, Seg - 0.01f), Quaternion.Euler(90, 0, 0));
                    m.Torus(Vector3.zero, 0.009f, 0.0015f, 10, 4, steel);
                    m.Pop();
                }
                Mats.MakeObj("Blank", m.ToMesh("rodblank"), Mats.Vertex, s, false);
                r.seg[i] = s;
                p = s;
            }
            r.tip = new GameObject("Tip").transform;
            r.tip.SetParent(p, false);
            r.tip.localPosition = new Vector3(0, -0.009f, Seg);
            if (layer >= 0) Mats.SetLayerRecursive(go, layer);
            return r;
        }

        public void Crank(float degrees)
        {
            turn = Mathf.Repeat(turn + degrees, 360f);
            crank.localRotation = Quaternion.Euler(turn, 0, 0);
        }

        /// <summary>Bends the blank towards `at` (world), k 0..1.</summary>
        public void Bend(Vector3 at, float k)
        {
            var f = transform.forward;
            var pull = at - tip.position;
            if (pull.sqrMagnitude < 1e-4f) pull = f;
            pull.Normalize();
            for (int i = 0; i < N; i++)
            {
                float u = (i + 1f) / N;
                seg[i].rotation = Quaternion.LookRotation(Vector3.Slerp(f, pull, Mathf.Clamp01(k) * 0.62f * u * u), transform.up);
            }
        }
    }

    /// <summary>Night fishing: cast ([Hold LMB], let go), wait for the float to go under, strike in time, then keep the line's
    /// tension where the fish wants it until it is at the boat. Runs on the angler's screen; everybody sees rod, line and float.</summary>
    public partial class NightView
    {
        enum Fs : byte { None, Charge, Fly, Wait, Bite, Reel, Land }
        Fs fs;
        float fsT, power, nibbleT, biteT, runT, runIn, tension, tensV, zoneC, zoneH, reelK, snapT, cleanT, fightT, seed, lineSendT;
        int fSpot = -1, tier;
        Vector3 cast0, castTo, floatAt;
        float rodPitch = 40f, rodYaw;
        string fishMsg = "";
        float fishMsgT;
        static readonly float[] Fight = { 3.2f, 4.6f, 6.2f }, Zone = { 0.175f, 0.145f, 0.12f }, Speed01 = { 0.42f, 0.62f, 0.85f };
        const float MinCast = 3.5f, MaxCast = 14f, SpotR = 2.5f, BiteTime = 1.05f;

        FishingRod rod;
        ArmRig rodR, rodL;

        class LineVis
        {
            public ulong who;
            public byte st;
            public float t;
            public Vector3 at, shown;
            public FishingRod rod;
            public LineRenderer line;
            public Transform bob;
            public float splashT, slack = 0.5f, pull;
        }

        readonly Dictionary<ulong, LineVis> lines = new Dictionary<ulong, LineVis>();
        class LeapVis
        {
            public Transform tf;
            public Vector3 from;
            public ulong who;
            public float t;
        }

        readonly List<LeapVis> leaps = new List<LeapVis>();
        static readonly Vector3[] pts = new Vector3[20];

        // the tension gauge
        RectTransform gauge, gZone, gMark, gFish, gProg;
        Image gZoneI, gMarkI, gProgI;
        TextMeshPro bang;

        public int TestLeaps;
        public int TestLine(ulong who) => lines.TryGetValue(who, out var v) ? v.st : 0;
        public bool TestAuto;
        public int TestFs => (int)fs;
        public float TestTension => tension;
        public int TestSpot => fSpot;
        public bool TestOnSpot => SpotNear(castTo, SpotR) >= 0;
        public string TestMsg => fishMsg;
        public int TestTier => tier;
        bool Hold => In.LMB || TestAuto && fs == Fs.Reel && tension + tensV * 0.16f < zoneC;

        void Set(Fs s)
        {
            fs = s;
            fsT = 0;
            var me = Line(NetBoot.LocalId);
            me.st = (byte)s;
            me.t = 0;
            me.at = s == Fs.Fly ? castTo : floatAt;
            NetGame.I.Cmd(new W().B(TF.Cmd.FishLine).B((byte)s).V(me.at).ToArray());
        }

        void StopFishing(bool tell)
        {
            if (fs != Fs.None && tell && NetGame.I != null) Set(Fs.None);
            fs = Fs.None;
            TestAuto = false;
            if (rod != null) { Destroy(rod.gameObject); rod = null; }
            if (rodR != null) { Destroy(rodR.gameObject); rodR = null; }
            if (rodL != null) { Destroy(rodL.gameObject); rodL = null; }
            if (gauge != null) gauge.gameObject.SetActive(false);
            Sfx.Loop(4, false, 0, 1);
        }

        void Say(string s) { fishMsg = s; fishMsgT = 2.6f; }

        int SpotNear(Vector3 p, float r)
        {
            int best = -1;
            var n = w.night;
            for (int i = 0; i < n.spots.Count; i++)
            {
                if (n.spotLeft[i] <= 0) continue;
                var d = n.spots[i] - p;
                d.y = 0;
                if (d.magnitude < r) { r = d.magnitude; best = i; }
            }
            return best;
        }

        /// <summary>The angler's turn, every frame at the wheel of the boat. True while the rod is out (prompts are set).</summary>
        bool Fishing(float dt, out string prompt, ref string prompt2)
        {
            prompt = "";
            fsT += dt;
            fishMsgT -= dt;
            var cam = PlayerController.Cam != null ? PlayerController.Cam.transform : transform;
            var eye = bpos + Vector3.up * 0.4f;
            if (fs == Fs.None)
            {
                int near = SpotNear(bpos, MaxCast + 1f);
                bool slow = Mathf.Abs(spd) < 2.5f;
                if (fishMsgT > 0) prompt = fishMsg;
                else if (near >= 0)
                    prompt = slow ? "[Hold LMB] Cast into the bubbles (" + w.night.spotLeft[near] + " fish)"
                        : "Slow down to cast your line";
                if (slow && In.LMBDown)
                {
                    power = 0;
                    rodPitch = 40f;
                    EnsureRod(cam);
                    Set(Fs.Charge);
                }
                return false;
            }
            if (fs > Fs.Charge && fs < Fs.Land && (In.RMBDown || fs == Fs.Wait && fsT > 0.4f && In.Move.sqrMagnitude > 0.3f))
            {
                Say("Line reeled in");
                Sfx.Play(SfxId.Reel, 0.5f, 1.2f);
                Set(Fs.None);
                StopFishing(false);
                return false;
            }
            var flat = cam.forward;
            flat.y = 0;
            flat = flat.sqrMagnitude > 1e-4f ? flat.normalized : Quaternion.Euler(0, heading, 0) * Vector3.forward;
            switch (fs)
            {
                case Fs.Charge:
                    {
                        power = Mathf.PingPong(fsT / 0.95f, 1f);
                        castTo = bpos + flat * Mathf.Lerp(MinCast, MaxCast, power);
                        w.OnLake(ref castTo, 0.975f, 0f, out _);
                        castTo.y = w.root.position.y + w.info.lakeY;
                        bool on = SpotNear(castTo, SpotR) >= 0;
                        prompt = on ? "Let go: right into the bubbles!" : "Let go of [LMB] to cast";
                        prompt2 = "[RMB] put the rod away";
                        if (In.RMBDown)
                        {
                            Set(Fs.None);
                            StopFishing(false);
                            return false;
                        }
                        if (!In.LMB && fsT > 0.12f)
                        {
                            cast0 = eye;
                            Sfx.Play(SfxId.Whoosh, 0.8f, 1.1f);
                            Set(Fs.Fly);
                        }
                        break;
                    }
                case Fs.Fly:
                    {
                        prompt2 = "";
                        if (fsT < FlyTime(castTo - cast0)) break;
                        floatAt = castTo;
                        fSpot = SpotNear(floatAt, SpotR);
                        seed = Random.value * 90f;
                        nibbleT = 0.7f + Random.value * 0.8f;
                        biteT = 1.5f + Random.value * 2.4f;
                        Fx.Splash(floatAt, Vector3.up, 6);
                        Sfx.At(SfxId.Splash, floatAt, 0.45f, 1.5f);
                        Set(Fs.Wait);
                        break;
                    }
                case Fs.Wait:
                    {
                        prompt2 = "[RMB] or drive on: reel in";
                        if (fSpot >= 0 && w.night.spotLeft[fSpot] <= 0) { fSpot = -1; } // (somebody else took the last one)
                        if (fSpot < 0)
                        {
                            prompt = fsT > 1.2f ? "Nothing bites here: cast into the bubbles  [LMB] again" : "";
                            if (fsT > 0.5f && In.LMBDown) { power = 0; Set(Fs.Charge); }
                            break;
                        }
                        prompt = "Wait until the float goes under...";
                        if (fsT > 0.3f && In.LMBDown)
                        {
                            Say("Too early!");
                            biteT = fsT + 1.6f + Random.value * 1.5f;
                            Line(NetBoot.LocalId).pull = 1f;
                            Sfx.Play(SfxId.Tug, 0.4f, 1.2f);
                        }
                        if (fishMsgT > 1.4f) prompt = fishMsg;
                        if (fsT > nibbleT && fsT < biteT - 0.5f)
                        {
                            nibbleT = fsT + 0.6f + Random.value * 0.9f;
                            Line(NetBoot.LocalId).pull = 0.5f;
                            Sfx.At(SfxId.Bubble, floatAt, 0.5f, 1.5f);
                        }
                        if (fsT > biteT)
                        {
                            float r = Random.value;
                            tier = r < 0.56f ? 0 : r < 0.87f ? 1 : 2;
                            Fx.Splash(floatAt, Vector3.up, 9);
                            Sfx.At(SfxId.Splash, floatAt, 0.9f, 1.1f);
                            Sfx.Play(SfxId.Ding, 0.6f, 1.3f);
                            Set(Fs.Bite);
                        }
                        break;
                    }
                case Fs.Bite:
                    {
                        prompt = "[LMB] STRIKE!";
                        prompt2 = "";
                        if (In.LMBDown || TestAuto && fsT > 0.25f)
                        {
                            tension = 0.42f;
                            tensV = 0;
                            reelK = 0.22f;
                            snapT = 0;
                            cleanT = 0;
                            fightT = 0;
                            runIn = 1.6f;
                            runT = 0;
                            zoneC = 0.5f;
                            zoneH = Zone[tier];
                            CamShake.Add(0.2f);
                            Sfx.Play(SfxId.Tug, 0.9f);
                            Set(Fs.Reel);
                            break;
                        }
                        if (fsT > BiteTime)
                        {
                            Say("Missed it! It'll be back, wait for the next bite");
                            Set(Fs.Wait);
                            nibbleT = 1f;
                            biteT = 1.8f + Random.value * 2.2f;
                        }
                        break;
                    }
                case Fs.Reel: Reel(dt, out prompt, out prompt2); break;
                case Fs.Land:
                    prompt2 = "";
                    if (fsT > 0.95f)
                    {
                        Set(Fs.None);
                        StopFishing(false);
                        return false;
                    }
                    break;
            }
            return true;
        }

        static float FlyTime(Vector3 d) => 0.38f + d.magnitude * 0.028f;

        /// <summary>The fight: holding the button winds in and tightens the line, letting go gives line. The fish decides how much
        /// tension it takes (the green zone wanders); now and then it makes a run.</summary>
        void Reel(float dt, out string prompt, out string prompt2)
        {
            bool hold = Hold;
            fightT += dt;
            float sp = Speed01[tier], tt = fightT * sp;
            float want = 0.5f + (Mathf.PerlinNoise(tt, seed) - 0.5f) * 1.25f;
            zoneC = Mathf.Lerp(zoneC, Mathf.Clamp(want, zoneH + 0.04f, 1f - zoneH - 0.07f), 1 - Mathf.Exp(-4f * dt));
            runIn -= dt;
            runT -= dt;
            if (runIn <= 0)
            {
                runIn = 2.2f + Random.value * 2.6f - tier * 0.4f;
                runT = 0.45f + tier * 0.12f;
                Fx.Splash(floatAt, Vector3.up, 8);
                Sfx.At(SfxId.Splash, floatAt, 0.8f, 1f);
                Sfx.Play(SfxId.Tug, 0.6f, 0.9f);
                CamShake.Add(0.1f);
            }
            tensV += ((hold ? 2.7f : -2.4f) + (runT > 0 ? 1.5f + tier * 0.3f : 0f)) * dt;
            tensV *= Mathf.Exp(-1.7f * dt);
            tension += tensV * dt;
            if (tension < 0) { tension = 0; tensV = Mathf.Abs(tensV) * 0.2f; }
            else if (tension > 1) { tension = 1; tensV = -Mathf.Abs(tensV) * 0.12f; }
            bool inside = Mathf.Abs(tension - zoneC) < zoneH;
            if (inside) { reelK += dt / Fight[tier]; cleanT += dt; }
            else reelK -= dt / Fight[tier] * (tension > zoneC ? 0.35f : 0.6f);
            snapT = tension > 0.97f ? snapT + dt : Mathf.Max(0, snapT - dt * 2f);
            // the fish comes in with the line, darting from side to side
            var home = bpos + (castTo - bpos).normalized * 1.7f;
            var side = Vector3.Cross(Vector3.up, (castTo - bpos).normalized);
            var at = Vector3.Lerp(castTo, home, Mathf.Clamp01(reelK))
                + side * (Mathf.PerlinNoise(seed, fightT * (0.9f + sp)) - 0.5f) * Mathf.Lerp(4.2f, 1.2f, reelK);
            w.OnLake(ref at, 0.985f, 0f, out _);
            floatAt = Vector3.Lerp(floatAt, at, 1 - Mathf.Exp(-6f * dt));
            Line(NetBoot.LocalId).at = floatAt;
            Sfx.Loop(4, true, hold ? 0.34f : 0.12f, 0.75f + tension * 0.7f);
            if (rod != null) rod.Crank(hold ? 620f * dt : runT > 0 ? -900f * dt : 0f);
            if ((lineSendT -= dt) <= 0)
            {
                lineSendT = 0.2f;
                NetGame.I.Cmd(new W().B(TF.Cmd.FishLine).B((byte)Fs.Reel).V(floatAt).ToArray());
            }
            prompt = snapT > 0.12f ? "Too tight! Let go!" : runT > 0 && !inside ? "It's running: give it line!" : "";
            prompt2 = "[Hold LMB] wind in · let go to give line · keep the marker in the green";
            if (snapT > 0.6f)
            {
                Say("SNAP! The line broke");
                Sfx.Play(SfxId.Slap, 0.9f, 1.4f);
                CamShake.Add(0.3f);
                Lose();
                return;
            }
            if (reelK <= 0)
            {
                Say("It slipped the hook...");
                Sfx.Play(SfxId.Sad, 0.5f);
                Lose();
                return;
            }
            if (reelK >= 1f)
            {
                int good = Mathf.RoundToInt(100f * cleanT / Mathf.Max(0.1f, fightT));
                Fx.Splash(floatAt, Vector3.up, 16);
                Sfx.At(SfxId.Splash, floatAt, 1f, 0.9f);
                NetGame.I.Cmd(new W().B(TF.Cmd.Poach).I(fSpot).B((byte)tier).B((byte)good).ToArray());
                CamShake.Add(0.15f);
                Sfx.Loop(4, false, 0, 1);
                Set(Fs.Land);
            }
        }

        void Lose()
        {
            Sfx.Loop(4, false, 0, 1);
            Set(Fs.None);
            StopFishing(false);
        }

        // ================================================================== the rod in your own hands
        void EnsureRod(Transform cam)
        {
            if (rod != null) return;
            rod = FishingRod.Make(cam);
            foreach (var r in rod.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var look = CharArt.PlayerLook(NetPlayer.Local != null ? NetPlayer.Local.CharId : Options.Char);
            rodR = ArmRig.Create("RodArmR", cam, look, true, Mats.Vertex);
            rodL = ArmRig.Create("RodArmL", cam, look, false, Mats.Vertex);
            PoseRod(0);
        }

        /// <summary>Back over the shoulder while you hold, a whip forward for the cast, then out over the water; up and bent in a
        /// fight.</summary>
        void PoseRod(float dt)
        {
            if (rod == null) return;
            var cam = rod.transform.parent;
            float pitch = 30f + Mathf.Sin(Time.time * 1.3f) * 1.2f, rate = 7f, yaw = -4f;
            var at = new Vector3(0.19f, -0.27f, 0.47f);
            switch (fs)
            {
                case Fs.Charge:
                    pitch = Mathf.Lerp(48f, 122f, Mathf.SmoothStep(0, 1, fsT / 0.4f)) + Mathf.Sin(Time.time * 17f) * power * 1.6f;
                    at += new Vector3(0.02f, 0.1f, -0.1f) * Mathf.Clamp01(fsT / 0.4f);
                    rate = 11f;
                    break;
                case Fs.Fly:
                    pitch = fsT < 0.17f ? 4f : 26f;
                    at.z += fsT < 0.25f ? 0.1f : 0f;
                    rate = fsT < 0.17f ? 24f : 8f;
                    break;
                case Fs.Bite: pitch = 17f + Mathf.Sin(Time.time * 40f) * 2.5f; rate = 18f; break;
                case Fs.Reel:
                    {
                        pitch = 40f + tension * 20f + Mathf.Sin(Time.time * 37f) * (0.4f + (runT > 0 ? 1.6f : 0.4f) * tension);
                        rate = 10f;
                        var l = cam.InverseTransformPoint(floatAt);
                        yaw = Mathf.Clamp(-Mathf.Atan2(l.x, Mathf.Max(0.5f, l.z)) * Mathf.Rad2Deg * 0.6f, -26f, 26f);
                        at.y += 0.05f;
                        break;
                    }
                case Fs.Land:
                    pitch = 82f;
                    rate = 13f;
                    at.y += 0.07f;
                    break;
            }
            float k = dt <= 0 ? 1f : 1 - Mathf.Exp(-rate * dt);
            rodPitch = Mathf.Lerp(rodPitch, pitch, k);
            rodYaw = Mathf.Lerp(rodYaw, yaw, k);
            var t = rod.transform;
            t.localPosition = dt <= 0 ? at : Vector3.Lerp(t.localPosition, at, k);
            t.localRotation = Quaternion.Euler(0, rodYaw, 0) * Quaternion.Euler(-rodPitch, 0, 0);
            if (rodR == null || rodL == null) return;
            var shR = cam.TransformPoint(new Vector3(0.3f, -0.46f, -0.08f));
            var shL = cam.TransformPoint(new Vector3(-0.26f, -0.48f, -0.06f));
            var g = t.TransformPoint(new Vector3(0, 0, -0.03f));
            var h = Carry.Fist(g, t.forward, shR - g, 0.84f);
            rodR.SetHand(h.curl, h.thumb);
            rodR.Pose(shR, h.wrist, h.rot, ArmRig.ElbowHint(cam, true));
            bool wind = fs == Fs.Reel || fs == Fs.Land;
            var lp = t.TransformPoint(wind ? rod.Knob : FishingRod.Butt);
            var h2 = Carry.Fist(lp, wind ? -t.right : t.forward, shL - lp, wind ? 0.78f : 0.86f);
            rodL.SetHand(h2.curl, h2.thumb);
            rodL.Pose(shL, h2.wrist, h2.rot, ArmRig.ElbowHint(cam, false));
        }

        // ================================================================== everybody's rods, lines and floats
        static Mesh floatMesh;
        LineVis Line(ulong who)
        {
            if (lines.TryGetValue(who, out var v)) return v;
            v = new LineVis { who = who };
            lines[who] = v;
            var lg = new GameObject("Line");
            lg.transform.SetParent(transform, false);
            v.line = lg.AddComponent<LineRenderer>();
            v.line.sharedMaterial = Mats.Particle(null, false);
            v.line.positionCount = pts.Length;
            v.line.useWorldSpace = true;
            v.line.startColor = v.line.endColor = new Color(0.86f, 0.93f, 1f, 0.85f);
            v.line.startWidth = 0.004f;
            v.line.endWidth = 0.012f;
            v.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.line.receiveShadows = false;
            v.line.enabled = false;
            if (floatMesh == null)
            {
                var mb = new MB();
                mb.Sphere(Vector3.zero, 0.075f, Mats.C32("f4f0e4"), 8, 12);
                mb.Sphere(new Vector3(0, 0.022f, 0), new Vector3(0.074f, 0.062f, 0.074f), Mats.C32("e8402e"), 8, 12);
                // (a glow tip: it's night)
                mb.Tube(new List<Vector3> { new Vector3(0, 0.06f, 0), new Vector3(0, 0.2f, 0) }, new[] { 0.011f, 0.008f }, 6,
                    Mats.C32("22262e"));
                mb.Sphere(new Vector3(0, 0.215f, 0), 0.022f, Mats.Glow(Mats.C32("ffd860")), 6, 8);
                floatMesh = mb.ToMesh("float");
            }
            v.bob = Mats.MakeObj("Float", floatMesh, Mats.Vertex, transform, false).transform;
            v.bob.gameObject.SetActive(false);
            return v;
        }

        /// <summary>Another angler's line changed (Op.Night 6).</summary>
        public void LineState(ulong who, byte st, Vector3 at)
        {
            if (who == NetBoot.LocalId) return;
            var v = Line(who);
            if (v.st != st)
            {
                if (st == (byte)Fs.Wait || st == (byte)Fs.Bite)
                {
                    Fx.Splash(at, Vector3.up, 6);
                    Sfx.At(SfxId.Splash, at, 0.4f, 1.4f);
                }
                v.t = 0;
                if (st == (byte)Fs.Wait) v.shown = at;
            }
            v.st = st;
            v.at = at;
        }

        /// <summary>For the bodies of other anglers: is the rod up, and where does the arm point (world)?</summary>
        public bool RodUp(ulong who, out Vector3 dir)
        {
            dir = Vector3.up;
            if (!lines.TryGetValue(who, out var v) || v.st == 0 || NetPlayer.Get(who) == null) return false;
            var np = NetPlayer.Get(who);
            var f = v.st == (byte)Fs.Charge ? Quaternion.Euler(0, np.yaw, 0) * Vector3.forward : v.at - np.transform.position;
            f.y = 0;
            dir = (f.normalized + Vector3.up * (v.st == (byte)Fs.Charge ? 0.9f : v.st >= (byte)Fs.Reel ? 0.35f : -0.1f)).normalized;
            return true;
        }

        void UpdateLines(float dt)
        {
            foreach (var v in lines.Values)
            {
                v.t += dt;
                v.pull = Mathf.MoveTowards(v.pull, 0, dt * 3f);
                if (v.st == 0 && v.who != NetBoot.LocalId && v.rod != null) { Destroy(v.rod.gameObject); v.rod = null; }
                if (v.st == (byte)Fs.Reel || v.st == (byte)Fs.Bite)
                {
                    v.splashT -= dt;
                    if (v.splashT <= 0) { v.splashT = 0.13f + Random.value * 0.12f; Fx.Splash(v.shown, Vector3.up, 2); }
                }
            }
            for (int i = leaps.Count - 1; i >= 0; i--)
            {
                var l = leaps[i];
                l.t += dt / 0.8f;
                int b = w.night.BoatOf(l.who);
                if (l.t >= 1f || b < 0 || l.tf == null)
                {
                    if (l.tf != null) { Fx.Splash(l.tf.position, Vector3.up, 5); Destroy(l.tf.gameObject); }
                    leaps.RemoveAt(i);
                    continue;
                }
                var to = visPos[b] + Quaternion.Euler(0, visYaw[b], 0) * new Vector3(0, 0.62f, -1.05f); // into the cooler
                float k = l.t;
                var p = Vector3.Lerp(l.from, to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 1.5f;
                l.tf.rotation = Quaternion.Euler(-70f + k * 130f, visYaw[b] + k * 260f, Mathf.Sin(k * 30f) * 25f);
                l.tf.position = p;
                l.tf.localScale = Vector3.one * Mathf.Clamp01((1.08f - k) * 7f);
            }
        }

        /// <summary>A fish was landed: it leaps out of the water into the angler's cooler (every screen).</summary>
        public void Leap(ulong who, int species, Vector3 at)
        {
            var sp = FishDB.Get(species);
            if (sp == null) return;
            var from = lines.TryGetValue(who, out var v) && v.st != 0 ? v.shown : at;
            var fv = FishView.Create(sp, transform, Mathf.Max(1f, 0.34f / Mathf.Max(0.02f, sp.length)));
            fv.flopping = true;
            fv.swimSpeed01 = 1f;
            fv.transform.position = from;
            leaps.Add(new LeapVis { tf = fv.transform, from = from, who = who });
            TestLeaps++;
            Fx.Splash(from, Vector3.up, 14);
            Sfx.At(SfxId.Catch, from, 1f);
        }

        void LateUpdate()
        {
            if (w == null || !lake) return;
            PoseRod(Time.deltaTime);
            UpdateGauge();
            foreach (var v in lines.Values)
            {
                bool mine = v.who == NetBoot.LocalId, on = v.st >= (byte)Fs.Fly && v.st != 0;
                var np = NetPlayer.Get(v.who);
                if (!mine && v.st != 0 && np != null && np.rig != null && np.rig.fistR != null)
                {
                    if (v.rod == null) v.rod = FishingRod.Make(transform);
                    RodUp(v.who, out var d);
                    var fl = v.st == (byte)Fs.Charge ? Quaternion.Euler(0, np.yaw, 0) * Vector3.forward : v.at - np.transform.position;
                    fl.y = 0;
                    fl.Normalize();
                    float up = v.st == (byte)Fs.Charge ? 118f
                        : v.st == (byte)Fs.Fly && v.t < 0.2f ? 8f
                        : v.st == (byte)Fs.Reel ? 52f
                        : v.st == (byte)Fs.Land ? 80f
                        : 32f;
                    v.rod.transform.position = np.rig.fistR.position;
                    v.rod.transform.rotation = Quaternion.Slerp(v.rod.transform.rotation,
                        Quaternion.LookRotation(fl) * Quaternion.Euler(-up, 0, 0), 1 - Mathf.Exp(-12f * Time.deltaTime));
                    if (v.st == (byte)Fs.Reel) v.rod.Crank(500f * Time.deltaTime);
                }
                var r = mine ? rod : v.rod;
                on &= r != null;
                if (v.line.enabled != on) v.line.enabled = on;
                if (v.bob.gameObject.activeSelf != on) v.bob.gameObject.SetActive(on);
                if (!on)
                {
                    if (r != null) r.Bend(r.tip.position + Vector3.down, v.st == (byte)Fs.Charge ? 0.25f : 0.08f);
                    continue;
                }
                // the float
                float tm = Time.time, k = 1f, bend = 0.12f, sag = 0.9f;
                Vector3 p = v.at;
                if (v.st == (byte)Fs.Fly)
                {
                    var from = r.tip.position;
                    k = Mathf.Clamp01(v.t / FlyTime(v.at - from));
                    p = Vector3.Lerp(from, v.at, k);
                    p.y += Mathf.Sin(k * Mathf.PI) * 2.1f;
                    sag = 0.1f;
                    bend = v.t < 0.15f ? 0.8f : 0.1f;
                }
                else
                {
                    float dip = v.st == (byte)Fs.Bite ? 0.2f + Mathf.Sin(tm * 34f) * 0.05f
                        : v.st == (byte)Fs.Reel ? 0.08f + Mathf.Sin(tm * 21f) * 0.05f
                        : v.pull * 0.11f;
                    p.y += 0.02f + Mathf.Sin(tm * 2.1f + v.who) * 0.018f - dip;
                    if (v.st == (byte)Fs.Bite) { sag = 0.15f; bend = 0.65f; }
                    else if (v.st == (byte)Fs.Reel)
                    {
                        sag = 0f;
                        bend = mine ? 0.45f + tension * 0.6f : 0.75f + Mathf.Sin(tm * 3f) * 0.15f;
                    }
                    else if (v.st == (byte)Fs.Land) { sag = 0.3f; bend = 0.1f; }
                }
                v.shown = v.st == (byte)Fs.Fly ? p
                    : Vector3.Lerp(v.shown, p, 1 - Mathf.Exp(-(v.st == (byte)Fs.Bite ? 30f : 14f) * Time.deltaTime));
                v.bob.position = v.shown;
                v.bob.rotation = Quaternion.Euler(Mathf.Sin(tm * 1.7f) * 9f, 0, Mathf.Cos(tm * 1.4f) * 9f - v.pull * 30f);
                r.Bend(v.shown, bend);
                v.slack = Mathf.Lerp(v.slack, sag, 1 - Mathf.Exp(-6f * Time.deltaTime));
                Vector3 a = r.tip.position, b = v.shown + Vector3.up * 0.05f;
                float len = (b - a).magnitude, w0 = w.root.position.y + w.info.lakeY + 0.01f;
                for (int i = 0; i < pts.Length; i++)
                {
                    float u = i / (pts.Length - 1f);
                    var q = Vector3.Lerp(a, b, u);
                    q.y -= Mathf.Sin(u * Mathf.PI) * v.slack * len * 0.09f;
                    q.y = Mathf.Max(q.y, w0);
                    pts[i] = q;
                }
                v.line.SetPositions(pts);
            }
            if (fs == Fs.Bite)
            {
                if (bang == null) { bang = Locations.Label(transform, "!", Vector3.zero, 0, 0.62f, UIKit.Sun); }
            }
            if (bang != null)
            {
                bool show = fs == Fs.Bite && PlayerController.Cam != null;
                if (bang.gameObject.activeSelf != show) bang.gameObject.SetActive(show);
                if (show)
                {
                    bang.transform.position = floatAt + Vector3.up * (0.75f + Mathf.Abs(Mathf.Sin(fsT * 12f)) * 0.12f);
                    bang.transform.rotation = PlayerController.Cam.transform.rotation;
                    bang.transform.localScale =
                        Vector3.one * Mathf.Min(1f, fsT * 9f)
                            * Mathf.Clamp(Vector3.Distance(PlayerController.Cam.transform.position, floatAt) * 0.16f, 0.8f, 2.4f);
                }
            }
            Marker();
        }

        // ================================================================== where it will land, and the tension gauge
        Transform marker;
        Renderer markerR;

        void Marker()
        {
            bool on = fs == Fs.Charge;
            if (marker == null)
            {
                if (!on) return;
                MakeRingMesh();
                marker = Mats.MakeObj("CastMark", ringMesh, Mats.Particle(null, true), transform, false).transform;
                markerR = marker.GetComponent<Renderer>();
            }
            if (marker.gameObject.activeSelf != on) marker.gameObject.SetActive(on);
            if (!on) return;
            bool good = SpotNear(castTo, SpotR) >= 0;
            marker.position = castTo + Vector3.up * 0.03f;
            marker.localScale = new Vector3(0.42f, 0.4f, 0.42f);
            markerR.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", good ? new Color(0.5f, 1.6f, 0.6f, 1f) : new Color(1f, 1f, 1f, 0.75f));
            markerR.SetPropertyBlock(mpb);
        }

        const float GW = 380f;
        /// <summary>A line is out (or about to be): the prompts and the gauge stand above the crosshair, clear of the float.</summary>
        public bool Angling => fs != Fs.None;
        public const float GaugeY = 96f;

        void BuildGauge()
        {
            gauge = UIKit.Node(canvas.transform, "FishGauge");
            gauge.anchorMin = gauge.anchorMax = new Vector2(0.5f, 0.5f);
            gauge.anchoredPosition = new Vector2(0, GaugeY);
            gauge.sizeDelta = new Vector2(GW, 40);
            Image Bar(string n, float h, float y, Color c)
            {
                var i = Skin.Img(gauge, Tex.RoundRect(Mathf.RoundToInt(h * 0.5f)), c, n, Image.Type.Sliced);
                var r = i.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0, 0.5f);
                r.pivot = new Vector2(0, 0.5f);
                r.anchoredPosition = new Vector2(0, y);
                r.sizeDelta = new Vector2(GW, h);
                return i;
            }
            Bar("Track", 18, 6, new Color(0.03f, 0.05f, 0.11f, 0.78f));
            gZoneI = Bar("Zone", 14, 6, UIKit.Lime);
            gZone = gZoneI.rectTransform;
            gZone.pivot = new Vector2(0.5f, 0.5f);
            var f = Skin.Img(gauge, IconPainter.Glyph("fish"), new Color(0.03f, 0.1f, 0.08f, 0.75f), "Fish");
            gFish = f.rectTransform;
            gFish.anchorMin = gFish.anchorMax = new Vector2(0, 0.5f);
            gFish.sizeDelta = new Vector2(15, 15);
            gMarkI = Bar("Marker", 30, 6, Color.white);
            gMark = gMarkI.rectTransform;
            gMark.pivot = new Vector2(0.5f, 0.5f);
            gMarkI.sprite = Tex.RoundRect(3);
            gMark.sizeDelta = new Vector2(6, 30);
            Bar("ProgBack", 6, -14, new Color(0.03f, 0.05f, 0.11f, 0.7f));
            gProgI = Bar("Prog", 6, -14, UIKit.Aqua);
            gProg = gProgI.rectTransform;
        }

        void UpdateGauge()
        {
            bool on = fs == Fs.Reel || fs == Fs.Charge;
            if (gauge == null)
            {
                if (!on || canvas == null) return;
                BuildGauge();
            }
            if (gauge.gameObject.activeSelf != on) gauge.gameObject.SetActive(on);
            if (!on) return;
            bool reel = fs == Fs.Reel;
            gFish.gameObject.SetActive(reel);
            gProg.gameObject.SetActive(reel);
            gauge.Find("ProgBack").gameObject.SetActive(reel);
            if (!reel)
            {
                // casting: how far
                gZone.anchoredPosition = new Vector2(2 + (GW - 4) * power * 0.5f, 6);
                gZone.sizeDelta = new Vector2(Mathf.Max(14, (GW - 4) * power), 14);
                gZoneI.color = SpotNear(castTo, SpotR) >= 0 ? UIKit.Lime : new Color(1, 1, 1, 0.55f);
                gMark.anchoredPosition = new Vector2(2 + (GW - 4) * power, 6);
                gMarkI.color = Color.white;
                return;
            }
            bool inside = Mathf.Abs(tension - zoneC) < zoneH;
            float x = 2 + (GW - 4) * zoneC;
            gZone.anchoredPosition = gFish.anchoredPosition = new Vector2(x, 6);
            gZone.sizeDelta = new Vector2((GW - 4) * zoneH * 2f, 14);
            gZoneI.color = Color.Lerp(gZoneI.color, inside ? UIKit.Lime : new Color(1f, 0.78f, 0.3f, 0.75f), 0.25f);
            gMark.anchoredPosition = new Vector2(2 + (GW - 4) * tension + (snapT > 0 ? Random.Range(-2f, 2f) : 0), 6);
            gMarkI.color = snapT > 0.1f ? UIKit.Coral : Color.white;
            gProg.sizeDelta = new Vector2(Mathf.Max(6, GW * Mathf.Clamp01(reelK)), 6);
        }
    }
}
