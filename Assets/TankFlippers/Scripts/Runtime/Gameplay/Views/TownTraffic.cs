using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Cars, crossings and traffic lights.</summary>
    public partial class TownView
    {
        // ------------------------------------------------------------------ traffic
        // Cars drive the road network: along a lane to the stop line, through the junction on a turn path (a random way
        // on, never back), then along the next lane. Crossings have traffic lights, side roads give way, the roundabout
        // lets the cars already on it go first. Everyone brakes for cars, players and the van ahead.
        class Car
        {
            public Transform tf;
            public float s, spd, blockedT, carT, honkCd, fright, len, wid = 1.85f;
            public Transform[] wheels;
            public bool[] front;
            public float wheelR, spin, steer;
            public int edge, node = -1, nEdge;
            public bool fwd, nFwd, turning, go;
            public RoadNet.Path path;
        }

        readonly List<Car> cars = new List<Car>();
        readonly List<int> pick = new List<int>();
        RoadNet net;
        /// <summary>How many junction turns the traffic has made (tests).</summary>
        public static int TurnsDone;
        public int CarCount => cars.Count;
        /// <summary>Tests: the most car pairs seen overlapping in one frame (footprints without the safety margin), and respawns.</summary>
        public static int MaxOverlaps, Respawns;
        static readonly bool testing = Boot.HasArg("test");

        int CountOverlaps()
        {
            int n = 0;
            for (int i = 0; i < cars.Count; i++)
                for (int j = i + 1; j < cars.Count; j++)
                {
                    var a = cars[i];
                    var b = cars[j];
                    if ((a.tf.position - b.tf.position).sqrMagnitude > 400f) continue;
                    if (Overlap(a.tf.position, a.tf.forward, a.len - 0.9f, a.wid - 0.4f, b.tf.position, b.tf.forward, b.len - 0.9f,
                        b.wid - 0.4f))
                        n++;
                }
            return n;
        }

        /// <summary>Taxi, ice cream van, police, the surfers' bus, the pickup with the fish tank.</summary>
        static readonly (int style, int col)[] Working = { (1, 2), (3, 11), (1, 4), (3, 6), (2, 5) };

        void BuildCars()
        {
            if (net == null || net.edges.Count == 0) return;
            int n = net.edges.Count > 24 ? 30 : 20;
            for (int i = 0; i < n; i++)
            {
                int style = rng.Next(4), col = rng.Next(TownArt.CarColors.Length);
                // (one of each that has a job to do; the rest as the dice fall)
                if (i < Working.Length) (style, col) = Working[i];
                var go = Mats.MakeObj("TrafficCar" + i, CarArt.Body(style, col), Mats.Vertex, root);
                float len = CarArt.Length(style), wheelR = CarArt.WheelR(style), h = CarArt.Height(style);
                var wheels = new Transform[4];
                var front = new bool[4];
                for (int k = 0; k < 4; k++)
                {
                    var w = Mats.MakeObj("Wheel" + k, CarArt.Wheel(style), Mats.Vertex, go.transform).transform;
                    w.localPosition = CarArt.WheelAt(style, k);
                    w.localScale = Vector3.one * wheelR;
                    wheels[k] = w;
                    front[k] = k < 2;
                }
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, h * 0.5f, 0);
                bc.size = new Vector3(1.8f, h, len);
                go.layer = Layers.PlayerBlock;
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                var c = new Car { tf = go.transform, len = len, wid = 1.8f, spd = 5f, honkCd = (float)rng.NextDouble() * 5f,
                    wheels = wheels, front = front, wheelR = wheelR };
                c.edge = (i * 7 + 3) % net.edges.Count;
                c.fwd = (i / net.edges.Count) % 2 == 0 ? i % 2 == 0 : i % 2 == 1;
                c.path = net.Lane(c.edge, c.fwd);
                c.s = c.path.len * (0.15f + 0.55f * (float)rng.NextDouble());
                // never start inside another car (on the same lane): move along until there's room
                for (int tries = 0; tries < 12 && Crowded(c, c.path.At(c.s, out _), 0f); tries++)
                    c.s = Mathf.Repeat(c.s + c.len + 3f, Mathf.Max(1f, c.path.len));
                PickNext(c);
                cars.Add(c);
                Sight.Add(go, 0.9f, len * 0.5f + 1.1f);
                PlaceCar(c, 1f);
            }
        }

        /// <summary>Is there another car within its own length plus `extra` of this root-local point?</summary>
        bool Crowded(Car c, Vector3 at, float extra)
        {
            var w = root.TransformPoint(at);
            foreach (var o in cars) if (o != c && (o.tf.position - w).sqrMagnitude < Mathf.Pow((c.len + o.len) * 0.5f + 1.5f + extra, 2f))
                return true;
            return false;
        }

        /// <summary>Do two cars' footprints (x/z rectangles, a little margin) overlap? Separating axis test.</summary>
        static bool Overlap(Vector3 pa, Vector3 fa, float la, float wa, Vector3 pb, Vector3 fb, float lb, float wb)
        {
            var d = new Vector2(pb.x - pa.x, pb.z - pa.z);
            var ax = new[] { new Vector2(fa.x, fa.z).normalized, new Vector2(fb.x, fb.z).normalized };
            float hla = la * 0.5f + 0.3f, hwa = wa * 0.5f + 0.15f, hlb = lb * 0.5f + 0.3f, hwb = wb * 0.5f + 0.15f;
            for (int k = 0; k < 2; k++)
            {
                var f = ax[k];
                var sdir = new Vector2(f.y, -f.x);
                foreach (var axis in new[] { f, sdir })
                {
                    float ra = Mathf.Abs(Vector2.Dot(ax[0], axis)) * hla
                        + Mathf.Abs(Vector2.Dot(new Vector2(ax[0].y, -ax[0].x), axis)) * hwa;
                    float rb = Mathf.Abs(Vector2.Dot(ax[1], axis)) * hlb
                        + Mathf.Abs(Vector2.Dot(new Vector2(ax[1].y, -ax[1].x), axis)) * hwb;
                    if (Mathf.Abs(Vector2.Dot(d, axis)) > ra + rb) return false;
                }
            }
            return true;
        }

        /// <summary>A car stuck in a jam for ages leaves the road where nobody sees it and comes back on a free lane far away
        /// (cars used to squeeze through each other).</summary>
        bool Respawn(Car c)
        {
            var cam = PlayerController.Cam != null ? PlayerController.Cam.transform.position : c.tf.position;
            if ((c.tf.position - cam).sqrMagnitude < 30f * 30f) return false; // not in front of the player
            for (int tries = 0; tries < 12; tries++)
            {
                if (!MoveCar(c, rng.Next(net.edges.Count), rng.Next(2) == 0, null, 45f)) continue;
                Respawns++;
                return true;
            }
            return false;
        }

        /// <summary>Puts a car on a lane, if there is room and nobody sees it happen.</summary>
        bool MoveCar(Car c, int e, bool fw, Transform cam, float near)
        {
            var path = net.Lane(e, fw);
            if (path.len < c.len + 6f) return false;
            float s0 = path.len * (cam != null ? 0.1f + 0.7f * (float)rng.NextDouble() : 0.2f + 0.3f * (float)rng.NextDouble());
            var at = path.At(s0, out _);
            var eye = PlayerController.Cam != null ? PlayerController.Cam.transform.position : c.tf.position;
            if (cam != null ? !Backstage(root.TransformPoint(at), cam, near) : (root.TransformPoint(at) - eye).sqrMagnitude < near
                * near) return false;
            if (Crowded(c, at, 6f)) return false;
            c.edge = e;
            c.fwd = fw;
            c.path = path;
            c.s = s0;
            c.turning = false;
            c.go = false;
            c.node = -1;
            c.spd = 3f;
            c.carT = 0;
            PickNext(c);
            PlaceCar(c, 1f);
            return true;
        }

        const float NearBy = 60f, FarOff = 230f;
        float followT;
        int followCar, followPed;

        /// <summary>A spot where somebody may turn up: not so far off that nobody notices, and not before the camera's eyes.</summary>
        static bool Backstage(Vector3 at, Transform cam, float near)
        {
            var d = at - cam.position;
            float m = d.magnitude;
            return m > near && m < FarOff * 0.85f && (m > FarOff * 0.6f || Vector3.Dot(d / m, cam.forward) < 0.35f);
        }

        /// <summary>The town is large, and what nobody sees is wasted: cars and walkers that are far away come back to the quarter where
        /// you
        /// are, round a corner or behind your back.</summary>
        void FollowPlayer(float dt)
        {
            followT -= dt;
            if (followT > 0 || PlayerController.Cam == null) return;
            followT = 0.2f;
            var cam = PlayerController.Cam.transform;
            if (cars.Count > 0)
            {
                var c = cars[followCar = (followCar + 1) % cars.Count];
                if ((c.tf.position - cam.position).sqrMagnitude > FarOff * FarOff)
                    for (int tries = 0; tries < 24; tries++)
                        if (MoveCar(c, rng.Next(net.edges.Count), rng.Next(2) == 0, cam, NearBy)) break;
            }
            if (peds.Count == 0) return;
            var p = peds[followPed = (followPed + 1) % peds.Count];
            if ((p.pos - cam.position).sqrMagnitude < FarOff * FarOff * 0.5f || p.down > 0) return;
            for (int tries = 0; tries < 24; tries++)
            {
                int lane = rng.Next(info.walkLanes.Count);
                float s = (float)rng.NextDouble();
                var at = root.TransformPoint(Vector3.Lerp(LaneEnd(lane * 2), LaneEnd(lane * 2 + 1), s));
                if (!Backstage(at, cam, 30f)) continue;
                p.lane = lane;
                p.s = s;
                p.leg = Leg.Lane;
                p.wait = 0;
                p.slip = Vector3.zero;
                break;
            }
        }

        /// <summary>Tests: how many cars and walkers are within r metres.</summary>
        public void Around(Vector3 at, float r, out int carsThere, out int pedsThere)
        {
            carsThere = pedsThere = 0;
            foreach (var c in cars) if ((c.tf.position - at).sqrMagnitude < r * r) carsThere++;
            foreach (var p in peds) if ((p.pos - at).sqrMagnitude < r * r) pedsThere++;
        }

        void PickNext(Car c)
        {
            int node = net.EndNode(c.edge, c.fwd);
            pick.Clear();
            foreach (var e in net.nodes[node].edges) if (e != c.edge) pick.Add(e);
            if (pick.Count == 0) pick.Add(c.edge);
            c.nEdge = pick[rng.Next(pick.Count)];
            c.nFwd = net.edges[c.nEdge].a == node;
        }

        void PlaceCar(Car c, float k)
        {
            var a = c.path.At(c.s, out var d);
            var b = c.path.At(c.s + 2.2f, out _);
            var look = b - a; // (along the slope)
            if (look.sqrMagnitude < 0.3f) look = d;
            c.tf.position = root.TransformPoint(a);
            c.tf.rotation = Quaternion.Slerp(c.tf.rotation, root.rotation * Quaternion.LookRotation(look), k);
            if (c.wheels != null)
            {
                // roll with the distance driven, steer the front wheels into the bend ahead
                float want = Mathf.Clamp(Vector3.SignedAngle(d, look, Vector3.up) * 2.2f, -32f, 32f);
                c.steer = Mathf.Lerp(c.steer, want, k);
                for (int i = 0; i < c.wheels.Length; i++)
                    c.wheels[i].localRotation = Quaternion.Euler(c.spin, c.front[i] ? c.steer : 0f, 0);
            }
        }

        /// <summary>May this car drive into the junction at the end of its lane now?</summary>
        bool CanEnter(Car c)
        {
            int node = net.EndNode(c.edge, c.fwd);
            var n = net.nodes[node];
            var arm = net.ArmDir(node, c.edge);
            if (n.round > 0)
            {
                // give way to cars already going round near our entry
                var entry = root.TransformPoint(c.path.pts[c.path.pts.Count - 1]);
                foreach (var o in cars) if (o != c && o.turning && o.node == node && (o.tf.position - entry).sqrMagnitude < 9f * 9f)
                    return false;
                return true;
            }
            if (n.lights)
            {
                bool ns = RoadNet.NorthSouth(arm);
                int st = RoadNet.LightState(node, ns, LightClock);
                if (st == 0) return false;
                if (st == 1 && c.path.len - c.s > c.len * 0.5f + 3f) return false; // amber: only if we can't stop
                foreach (var o in cars) if (o != c && o.turning && o.node == node && RoadNet.NorthSouth(net.ArmDir(node, o.edge)) != ns)
                    return false;
                return true;
            }
            bool stem = net.IsStem(node, c.edge);
            foreach (var o in cars)
            {
                if (o == c) continue;
                if (o.turning) { if (o.node == node && (stem || net.IsStem(node, o.edge))) return false; }
                else if (stem && o.edge != c.edge && net.EndNode(o.edge, o.fwd) == node && o.path.len - o.s < 18f && o.spd > 0.5f)
                    return false;
            }
            return true;
        }

        void UpdateCars(float dt)
        {
            if (cars.Count == 0) return;
            var van = VanDrive.I;
            var obstacles = obs;
            obstacles.Clear();
            if (PlayerController.I != null && !VanDrive.Seated) obstacles.Add(PlayerController.I.transform.position);
            foreach (var np in NetPlayer.All) if (np != null && np != NetPlayer.Local) obstacles.Add(np.transform.position);
            int vanFrom = obstacles.Count;
            WatchVan(dt);
            FollowPlayer(dt);
            var vanWay = Vector3.forward;
            if (van != null)
            {
                var vr = Quaternion.Euler(0, van.Yaw, 0);
                vanWay = vr * Vector3.forward;
                obstacles.Add(van.Pos);
                obstacles.Add(van.Pos + vr * new Vector3(0, 0, 2.2f));
                obstacles.Add(van.Pos + vr * new Vector3(0, 0, -2.2f));
                obstacles.Add(van.TrailerPoint(-1.2f));
                obstacles.Add(van.TrailerPoint(0f));
                obstacles.Add(van.TrailerPoint(1.2f));
            }
            for (int i = 0; i < cars.Count; i++)
            {
                var c = cars[i];
                var p = c.tf.position;
                var f = c.tf.forward;
                var side = new Vector3(f.z, 0, -f.x);
                float want = c.turning ? (net.nodes[c.node].round > 0 ? 6f : 5f) : net.edges[c.edge].speed;
                float toEnd = c.path.len - c.s;
                if (!c.turning && toEnd < 14f) want = Mathf.Min(want, Mathf.Lerp(5f, want, toEnd / 14f)); // slow down for the junction
                float look = c.len * 0.5f + 2.5f + c.spd * 0.7f;
                float gap = 99f;
                bool byPlayer = false, byCar = false, byVan = false;
                for (int oi = 0; oi < obstacles.Count; oi++)
                {
                    var o = obstacles[oi];
                    var d = o - p;
                    d.y = 0;
                    float fd = Vector3.Dot(d, f), sd = Mathf.Abs(Vector3.Dot(d, side));
                    if (fd > 0 && fd < look && sd < 1.6f && Mathf.Abs(o.y - p.y) < 6f)
                    {
                        gap = Mathf.Min(gap, fd - c.len * 0.5f);
                        byPlayer = true;
                        byVan |= oi >= vanFrom;
                    }
                }
                // the van is about to cut across: brake for where it will be
                if (van != null && Mathf.Abs(van.Speed) > 3f && Mathf.Abs(Vector3.Dot(f, vanWay)) < 0.6f
                    && (van.Pos - p).sqrMagnitude < 900f)
                    for (int k = 1; k <= 3; k++)
                    {
                        var d = van.Pos + vanWay * (van.Speed * 0.33f * k) - p;
                        float fd = Vector3.Dot(d, f);
                        if (fd > 0 && fd < look + 1.5f && Mathf.Abs(Vector3.Dot(d, side)) < 2f) gap = Mathf.Min(gap, fd - c.len * 0.5f
                            - 1f);
                    }
                foreach (var o in cars)
                {
                    if (o == c) continue;
                    var d = o.tf.position - p;
                    d.y = 0;
                    float fd = Vector3.Dot(d, f), sd = Mathf.Abs(Vector3.Dot(d, side));
                    if (fd > 0 && fd < look + o.len * 0.5f && sd < (c.wid + o.wid) * 0.5f + 0.3f && Vector3.Dot(o.tf.forward, f) > -0.5f)
                    {
                        gap = Mathf.Min(gap, fd - (c.len + o.len) * 0.5f);
                        byCar = true;
                    }
                }
                // the stop line
                if (!c.turning && !c.go && toEnd < 9f) c.go = CanEnter(c);
                if (!c.turning && !c.go) gap = Mathf.Min(gap, toEnd - c.len * 0.5f + 1.2f);
                gap = Mathf.Min(gap, ZebraGap(c));
                if (gap < 99f) want = Mathf.Min(want, Mathf.Max(0, (gap - 1.2f) * 1.4f));
                if (c.fright > 0)
                {
                    c.fright -= dt;
                    want = 0;
                }
                c.spd = Mathf.MoveTowards(c.spd, want, (want < c.spd ? 9f : 3f) * dt);
                if (c.spd < 0.3f && byPlayer) c.blockedT += dt; else c.blockedT = 0;
                // never drive into another car: the footprint a step ahead must be free of every car in front
                float step = c.spd * dt;
                if (step > 0)
                {
                    var p2 = p + f * (step + 0.2f);
                    foreach (var o in cars)
                    {
                        if (o == c || Vector3.Dot(o.tf.position - p, f) <= 0) continue;
                        if (Overlap(p2, f, c.len, c.wid, o.tf.position, o.tf.forward, o.len, o.wid))
                        {
                            c.spd = 0;
                            step = 0;
                            byCar = true;
                            break;
                        }
                    }
                    // nor into the van or its trailer
                    if (step > 0 && van != null)
                    {
                        var vf = Quaternion.Euler(0, van.Yaw, 0) * Vector3.forward;
                        var t0 = van.TrailerPoint(-1.2f);
                        var t1 = van.TrailerPoint(1.2f);
                        if ((Vector3.Dot(van.Pos - p, f) > 0 && Overlap(p2, f, c.len, c.wid, van.Pos, vf, 5.2f, 2.2f))
                            || (Vector3.Dot(van.TrailerPoint(0f) - p, f) > 0
                                && Overlap(p2, f, c.len, c.wid, van.TrailerPoint(0f), t1 - t0, 3.4f, 2.1f)))
                        { c.spd = 0; step = 0; }
                    }
                }
                // stuck behind another car for ages (a jam in a junction): leave quietly and come back elsewhere
                if (c.spd < 0.3f && byCar) c.carT += dt; else c.carT = 0;
                if (c.carT > 9f && !Respawn(c)) c.carT = 5f;
                c.honkCd -= dt;
                Impatient(c, byVan);
                c.s += step;
                c.spin = Mathf.Repeat(c.spin + step / c.wheelR * Mathf.Rad2Deg, 360f);
                for (int guard = 0; guard < 3 && c.s >= c.path.len; guard++)
                {
                    float over = c.s - c.path.len;
                    if (!c.turning)
                    {
                        if (!c.go)
                        {
                            c.s = c.path.len;
                            c.spd = 0;
                            break;
                        }
                        c.node = net.EndNode(c.edge, c.fwd);
                        c.turning = true;
                        c.path = net.Turn(c.node, c.edge, c.fwd, c.nEdge, c.nFwd);
                        c.s = over;
                        TurnsDone++;
                    }
                    else
                    {
                        c.turning = false;
                        c.go = false;
                        c.node = -1;
                        c.edge = c.nEdge;
                        c.fwd = c.nFwd;
                        c.path = net.Lane(c.edge, c.fwd);
                        c.s = over;
                        PickNext(c);
                    }
                }
                PlaceCar(c, 1 - Mathf.Exp(-10 * dt));
            }
            if (!testing) return;
            MaxOverlaps = Mathf.Max(MaxOverlaps, CountOverlaps());
            CountGrazes();
        }

        readonly List<Vector3> obs = new List<Vector3>();

        // ------------------------------------------------------------------ traffic lights
        class Signal
        {
            public GameObject[] lit;
            public int node;
            public bool ns;
            public int shown = -1;
        }

        readonly List<Signal> signals = new List<Signal>();

        void BuildLights()
        {
            if (net == null) return;
            var cols = new[] { Mats.C32("ff3a2a"), Mats.C32("ffb020"), Mats.C32("3aff6a") };
            var lens = new Mesh[3];
            for (int k = 0; k < 3; k++)
            {
                var mb = new MB();
                mb.Disc(Vector3.zero, 0.115f, 14, Vector3.forward, Mats.Glow(cols[k]));
                mb.Disc(new Vector3(0, 0, -0.001f), 0.2f, 14, Vector3.forward,
                    Mats.Glow(new Color32((byte)(cols[k].r / 3), (byte)(cols[k].g / 3), (byte)(cols[k].b / 3), 255)));
                lens[k] = mb.ToMesh("lens" + k);
            }
            for (int ni = 0; ni < net.nodes.Count; ni++)
            {
                if (!net.nodes[ni].lights) continue;
                foreach (var hd in Locations.LightHeads(net, ni))
                {
                    var q = Quaternion.Euler(0, hd.yaw, 0);
                    var sg = new Signal { node = ni, ns = hd.ns, lit = new GameObject[3] };
                    var holder = new GameObject("Signal");
                    holder.transform.SetParent(root, false);
                    for (int k = 0; k < 3; k++)
                    {
                        var g = new GameObject("Lit" + k);
                        g.transform.SetParent(holder.transform, false);
                        foreach (var (hp, sc) in new[] { (hd.headLocal, 1f), (new Vector3(0, 2.6f, 0.12f), 0.7f) })
                        {
                            var o = Mats.MakeObj("Lens", lens[k], Mats.Vertex, g.transform, false);
                            o.transform.localPosition = hd.pole + q * (hp + new Vector3(0, (0.32f - k * 0.32f) * sc, 0.118f * sc));
                            o.transform.localRotation = q;
                            o.transform.localScale = Vector3.one * sc;
                        }
                        g.SetActive(false);
                        sg.lit[k] = g;
                    }
                    signals.Add(sg);
                }
            }
        }

        void UpdateLights()
        {
            foreach (var sg in signals)
            {
                int st = RoadNet.LightState(sg.node, sg.ns, LightClock); // 0 red, 1 amber, 2 green
                if (st == sg.shown) continue;
                sg.shown = st;
                sg.lit[0].SetActive(st == 0);
                sg.lit[1].SetActive(st == 1);
                sg.lit[2].SetActive(st == 2);
            }
        }
    }
}
