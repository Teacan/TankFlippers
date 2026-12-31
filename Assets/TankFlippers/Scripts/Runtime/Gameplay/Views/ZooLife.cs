using System.Collections.Generic;
using UnityEngine;
using Kind = TF.ZooArt.Kind;

namespace TF
{
    // What else moves at the zoo (every peer for itself): butterflies, the cable car, the keeper on the daily round, and the light over the
    // house the crew works in today.
    public partial class ZooView
    {
        // ------------------------------------------------------------------ today's house
        class HouseMark { public string name; public Vector3 door; public GameObject board; }
        readonly HouseMark[] houses = new HouseMark[3];
        readonly Beam beam = new Beam(0.42f);

        /// <summary>House i of the zoo: its door, and the board that stands there while the crew works in it.</summary>
        public void Today(int i, string name, Vector3 door, GameObject board)
        {
            houses[i] = new HouseMark { name = name, door = door, board = board };
            board.SetActive(false);
        }

        /// <summary>The house today's job is about (-1 = none).</summary>
        public static int TodayHouse => Meta.I == null || Meta.I.job == null || Meta.I.job.loc != 17 ? -1 : LocInfo.HomeOf(Meta.I.job);

        void Guide()
        {
            int now = TodayHouse;
            for (int i = 0; i < houses.Length; i++)
                if (houses[i] != null && houses[i].board.activeSelf != (i == now)) houses[i].board.SetActive(i == now);
            var cam = PlayerController.Cam;
            if (!live || now < 0 || houses[now] == null || cam == null) { beam.Hide(); return; }
            var at = root.TransformPoint(houses[now].door + new Vector3(0, 0.05f, 1.2f));
            // (nobody needs a light who stands in front of the door or is inside)
            var d = root.InverseTransformPoint(cam.transform.position) - houses[now].door;
            if (d.z < 9f && Mathf.Abs(d.x) < 11f || d.z < 2f && Mathf.Abs(d.x) < 15f && d.z > -22f) beam.Hide();
            else beam.Show(root, at, "YOUR TANKS · " + houses[now].name);
        }

        // ------------------------------------------------------------------ butterflies
        class Moth { public Transform tf, l, r; public Vector3 c; public float rad, y0, y1, ph, speed; }
        readonly List<Moth> moths = new List<Moth>();
        static readonly string[] mothPaint = { "3a8af0", "ff9a2a", "ffe04a", "f06ab0", "9a6af0", "f4f4f0", "3ac8a0" };

        /// <summary>n butterflies round c, in a circle of `rad`, between the heights y0 and y1.</summary>
        public void Butterflies(Vector3 c, float rad, float y0, float y1, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Color32 col = Mats.C32(mothPaint[(moths.Count * 3 + i) % mothPaint.Length]), ink = Mats.C32("2a2430");
                var go = new GameObject("Butterfly").transform;
                go.SetParent(pen, false);
                var body = new MB();
                body.Sphere(Vector3.zero, new Vector3(0.011f, 0.011f, 0.055f), ink, 5, 7);
                Mats.MakeObj("Body", body.ToMesh("mothbody"), Mats.Vertex, go, false);
                Transform Wing(float s)
                {
                    var mb = new MB();
                    mb.Sphere(new Vector3(s * 0.055f, 0, 0.028f), new Vector3(0.056f, 0.004f, 0.045f), col, 4, 10);
                    mb.Sphere(new Vector3(s * 0.042f, 0, -0.036f), new Vector3(0.042f, 0.004f, 0.036f), Mats.Shade(col, 0.86f), 4, 10);
                    return Mats.MakeObj("Wing", mb.ToMesh("mothwing"), Mats.Vertex, go, false).transform;
                }
                var m = new Moth { tf = go, l = Wing(-1f), r = Wing(1f), c = c + Shift, rad = rad, y0 = y0, y1 = y1, ph = R(0, 60f),
                    speed = R(0.75f, 1.25f) };
                go.localScale = Vector3.one * R(1.2f, 1.9f);
                go.localPosition = MothAt(m, m.ph * m.speed);
                moths.Add(m);
            }
        }

        static Vector3 MothAt(Moth m, float x) =>
            m.c + new Vector3((Mathf.Sin(x * 0.41f) * 0.6f + Mathf.Sin(x * 0.97f + 2f) * 0.4f) * m.rad,
                Mathf.Lerp(m.y0, m.y1, 0.5f + 0.32f * Mathf.Sin(x * 0.63f + 1f) + 0.18f * Mathf.Sin(x * 2.3f)),
                (Mathf.Cos(x * 0.37f + 4f) * 0.6f + Mathf.Cos(x * 0.83f) * 0.4f) * m.rad);

        void Flutter(Vector3? guest)
        {
            foreach (var m in moths)
            {
                bool on = guest.HasValue && (guest.Value - new Vector3(m.c.x, 0, m.c.z)).sqrMagnitude < 34f * 34f;
                if (m.tf.gameObject.activeSelf != on) m.tf.gameObject.SetActive(on);
                if (!on) continue;
                float x = (t + m.ph) * m.speed;
                Vector3 a = MothAt(m, x), d = MothAt(m, x + 0.08f) - a;
                m.tf.localPosition = a;
                if (d.sqrMagnitude > 1e-6f) m.tf.localRotation = Quaternion.LookRotation(new Vector3(d.x, d.y * 0.4f, d.z));
                // a few beats, a short glide
                float beat = Mathf.Sin(x * 1.7f) > 0.72f ? 12f : Mathf.Sin((t + m.ph) * 24f) * 62f + 8f;
                m.l.localRotation = Quaternion.Euler(0, 0, -beat);
                m.r.localRotation = Quaternion.Euler(0, 0, beat);
            }
        }

        // ------------------------------------------------------------------ the cable car
        class Cabin { public Transform tf, head; public Quaternion headRest; public float at; }
        readonly List<Cabin> cabins = new List<Cabin>();
        /// <summary>The cabins of the cable car (tests).</summary>
        public List<Transform> CabinRoots => cabins.ConvertAll(c => c.tf);
        List<Vector3> skyWay;
        float[] skyLen;

        static readonly string[] cabinPaint = { "f2c12e", "4aa8d8", "e8743a", "6ab84a", "d86a9a", "8a6ad8", "2a9a9a", "e0484a" };

        public void Skyride(List<Vector3> way, (Kind k, int coat)[] who)
        {
            skyWay = way;
            skyLen = Lengths(way, true);
            for (int i = 0; i < who.Length; i++)
            {
                var go = new GameObject("Cabin").transform;
                go.SetParent(pen, false);
                Mats.MakeObj("Tub", CabinMesh(Mats.C32(cabinPaint[i % cabinPaint.Length])).ToMesh("cabin"), Mats.Vertex, go);
                var rig = ZooArt.Build(who[i].k, go, 1f, who[i].coat);
                // everybody just fits
                var b = new Bounds();
                bool first = true;
                foreach (var rd in rig.tf.GetComponentsInChildren<Renderer>())
                {
                    if (first) b = rd.bounds; else b.Encapsulate(rd.bounds);
                    first = false;
                }
                float s = Mathf.Min(1.5f / Mathf.Max(0.1f, b.size.y), 1.75f / Mathf.Max(0.1f, Mathf.Max(b.size.x, b.size.z)));
                rig.tf.localScale = Vector3.one * s;
                rig.tf.localPosition = new Vector3(0, CabinFloor, 0);
                cabins.Add(new Cabin { tf = go, head = rig.head, headRest = rig.head != null ? rig.head.localRotation : Quaternion.identity,
                    at = skyLen[skyLen.Length - 1] * i / who.Length });
                // (as scenery nobody moves them: each has to hang in its place from the start)
                go.localPosition = Along(way, skyLen, cabins[i].at, out var d);
                go.localRotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
                Sight.Add(go.gameObject, -1.4f, 1.7f);
            }
        }

        const float CabinFloor = -2.86f;

        /// <summary>A round open tub under a little roof, hanging from the rope at the origin.</summary>
        static MB CabinMesh(Color32 paint)
        {
            var mb = new MB();
            Color32 white = Mats.C32("fbf6ea"), iron = Mats.C32("4a5058");
            mb.Cylinder(new Vector3(0, CabinFloor - 0.1f, 0), 0.12f, 0.82f, 1.0f, 18, Mats.Shade(paint, 0.8f));
            mb.Cylinder(new Vector3(0, CabinFloor, 0), 0.62f, 1.0f, 1.08f, 18, paint, false);
            mb.Cylinder(new Vector3(0, CabinFloor + 0.62f, 0), -0.6f, 1.02f, 0.94f, 18, Mats.Shade(paint, 0.7f), false);
            mb.Torus(new Vector3(0, CabinFloor + 0.63f, 0), 1.06f, 0.07f, 24, 6, white);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                mb.Cylinder(new Vector3(Mathf.Cos(a) * 1.02f, CabinFloor + 0.6f, Mathf.Sin(a) * 1.02f), 1.5f, 0.035f, 0.035f, 7, iron);
            }
            mb.Cylinder(new Vector3(0, CabinFloor + 2.06f, 0), 0.08f, 1.24f, 1.24f, 18, white);
            mb.Cylinder(new Vector3(0, CabinFloor + 2.14f, 0), 0.34f, 1.2f, 0.12f, 18, paint);
            mb.Cylinder(new Vector3(0, CabinFloor + 2.4f, 0), -CabinFloor - 2.4f, 0.05f, 0.05f, 8, iron);
            mb.RoundBox(new Vector3(0, 0.02f, 0), new Vector3(0.16f, 0.16f, 0.5f), 0.04f, iron, 1);
            return mb;
        }

        /// <summary>How far along a way each of its points is (a ring: one more, back at the start).</summary>
        static float[] Lengths(List<Vector3> way, bool ring)
        {
            var l = new float[way.Count + (ring ? 1 : 0)];
            for (int i = 1; i < l.Length; i++) l[i] = l[i - 1] + (way[i % way.Count] - way[i - 1]).magnitude;
            return l;
        }

        static Vector3 Along(List<Vector3> way, float[] len, float s, out Vector3 dir)
        {
            float all = len[len.Length - 1];
            s = Mathf.Repeat(s, all);
            int lo = 0, hi = len.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (len[mid] <= s) lo = mid; else hi = mid;
            }
            Vector3 a = way[lo % way.Count], b = way[hi % way.Count];
            dir = (b - a).normalized;
            return Vector3.Lerp(a, b, (s - len[lo]) / Mathf.Max(1e-4f, len[hi] - len[lo]));
        }

        void Cabins(float dt)
        {
            for (int i = 0; i < cabins.Count; i++)
            {
                var c = cabins[i];
                c.at += dt * 1.5f;
                c.tf.localPosition = Along(skyWay, skyLen, c.at, out var d);
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                var want = Quaternion.Euler(Mathf.Sin(t * 1.1f + i * 1.7f) * 2.2f, yaw, Mathf.Sin(t * 0.8f + i * 2.3f) * 2.6f);
                c.tf.localRotation = Quaternion.Slerp(c.tf.localRotation, want, 1f - Mathf.Exp(-3f * dt));
                if (c.head != null) c.head.localRotation = c.headRest * Quaternion.Euler(0, Mathf.Sin(t * 0.7f + i * 2.1f) * 22f, 0);
            }
        }

        // ------------------------------------------------------------------ the keeper's round
        CartArt.Rig round;
        CharRig keeper;
        List<Vector3> roundWay;
        float[] roundLen;
        float roundAt = 20f, roundV, roundRoll, roundSteer, roundWait, roundStop, roundHonk;

        /// <summary>Where the keeper's cart is (root space; tests).</summary>
        public Vector3 RoundPos => round != null ? round.tf.localPosition : Vector3.zero;
        public bool HasKeeper => round != null;

        /// <summary>The keeper drives round and round on the right-hand side of the loop, stops at the pens and for everybody who is in
        /// the way.</summary>
        public void Keeper(List<Vector3> loop)
        {
            roundWay = new List<Vector3>();
            for (int i = 0; i < loop.Count - 1; i++) roundWay.Add(loop[i] + RoadNet.Side(loop, i) * 0.72f + Vector3.up * Locations.LaneTop);
            roundLen = Lengths(roundWay, true);
            round = CartArt.Build(pen, CartArt.Keeper, "KeeperCart");
            var seat = new GameObject("Seat").transform;
            seat.SetParent(round.body, false);
            seat.localPosition = CartArt.Seats[0];
            keeper = CharArt.Build(seat, CharArt.NpcLook(KeeperLook, 3), Layers.Default);
            keeper.emote = 9;
            // hay and a bucket of fish on the decks
            var mb = new MB();
            mb.RoundBox(new Vector3(-0.2f, CartArt.Low + 0.21f, -1.0f), new Vector3(0.62f, 0.4f, 0.8f), 0.07f, Mats.C32("e8cc6a"), 2);
            mb.Cylinder(new Vector3(0.3f, CartArt.Low, -0.8f), 0.36f, 0.15f, 0.19f, 14, Mats.C32("8a9aa8"));
            for (int i = 0; i < 4; i++)
                mb.Sphere(new Vector3(0.24f + i * 0.04f, CartArt.Low + 0.38f, -0.86f + i * 0.04f), new Vector3(0.035f, 0.1f, 0.05f),
                    Mats.C32("7ab0d0"), 6, 9);
            mb.RoundBox(new Vector3(0, CartArt.High + 0.17f, -1.0f), new Vector3(0.7f, 0.32f, 0.5f), 0.05f, Mats.C32("a87c50"), 1);
            for (int i = 0; i < 6; i++)
                mb.Sphere(new Vector3(-0.24f + i * 0.095f, CartArt.High + 0.35f, -1.05f + i % 2 * 0.12f), 0.08f,
                    Mats.C32(i % 2 == 0 ? "ff8a2a" : "e0484a"), 7, 10);
            Mats.MakeObj("Load", mb.ToMesh("roundload"), Mats.Vertex, round.body);
            var col = new GameObject("Col") { layer = Layers.PlayerBlock };
            col.transform.SetParent(round.tf, false);
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 0.95f, -0.2f);
            bc.size = new Vector3(1.16f, 1.9f, 2.7f);
            Sight.Add(round.tf.gameObject, 1f, 2f);
        }

        const int KeeperLook = 14; // (Crowd: the ranger)

        /// <summary>Is somebody (or somebody's cart) in front of the keeper?</summary>
        bool RoundBlocked()
        {
            bool Hit(Vector3 world, float r)
            {
                var p = round.tf.InverseTransformPoint(world);
                return Mathf.Abs(p.x) < 0.75f + r && p.z > -0.4f && p.z < 4.4f + r && Mathf.Abs(p.y) < 2f;
            }
            foreach (var np in NetPlayer.All) if (np != null && Hit(np.transform.position, 0.25f)) return true;
            if (World.I == null) return false;
            foreach (var n in World.I.npcs.Values) if (n != null && Hit(n.transform.position, 0.2f)) return true;
            if (CartDrive.I != null)
                for (int i = 0; i < CartDrive.I.Count; i++) if (Hit(CartDrive.I.Pos(i), 1.0f)) return true;
            return false;
        }

        void Round(float dt)
        {
            if (round == null) return;
            bool stop = RoundBlocked();
            roundStop -= dt;
            if (stop) roundWait += dt; else roundWait = 0;
            if (roundWait > 4f && Time.time > roundHonk)
            {
                roundHonk = Time.time + 9f;
                Sfx.At(SfxId.Horn, round.tf.position + Vector3.up, 0.35f, 1.5f);
            }
            float want = stop || roundStop > 0 ? 0f : 2.7f;
            roundV = Mathf.MoveTowards(roundV, want, (want < roundV ? 5f : 1.6f) * dt);
            float before = roundAt;
            roundAt += roundV * dt;
            // a break at the pens, every 45 metres
            if (Mathf.Floor(before / 45f) != Mathf.Floor(roundAt / 45f)) roundStop = R(5f, 10f);
            var p = Along(roundWay, roundLen, roundAt, out var d);
            Along(roundWay, roundLen, roundAt + 1.6f, out var ahead);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, turn = Mathf.DeltaAngle(yaw, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg);
            roundSteer = Mathf.Lerp(roundSteer, Mathf.Clamp(turn * 1.6f, -28f, 28f), 1f - Mathf.Exp(-6f * dt));
            roundRoll = Mathf.Repeat(roundRoll + roundV * dt / CartArt.WheelR * Mathf.Rad2Deg, 360f);
            round.tf.localPosition = p;
            round.tf.localRotation = Quaternion.Slerp(round.tf.localRotation, Quaternion.Euler(0, yaw, 0), 1f - Mathf.Exp(-9f * dt));
            CartArt.Pose(round, roundRoll, roundSteer, Mathf.Sin(t * 5f) * 8f * Mathf.Clamp01(roundV), Mathf.Sin(t * 7f) * 2f * roundV);
            var cam = PlayerController.Cam;
            bool look = cam != null && (cam.transform.position - round.tf.position).sqrMagnitude < 9f * 9f;
            keeper.hasLook = look;
            if (look) keeper.lookAt = cam.transform.position;
            keeper.emote = 9;
        }
    }
}
