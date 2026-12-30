using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TF
{
    /// <summary>Crossing the street: where the zebra crossings are, how people get from one sidewalk to the next over them, when they may
    /// go, and where cars have to wait for them. Every PC works its own people and cars out.</summary>
    public partial class TownView
    {
        /// <summary>A zebra crossing: one arm of a junction.</summary>
        class Zebra
        {
            public Vector3 mid, along;   // root-local: its middle, and the way out of the junction
            public int node, edge, busy, want;
            public bool lights, ns;
        }

        /// <summary>One end of a crossing, on the sidewalk.</summary>
        class Kerb
        {
            public Vector3 p;
            public int zebra, over;                              // `over` = the kerb on the other side
            public readonly List<int> corner = new List<int>();  // the other crossings of the same street corner
            public readonly List<int> lanes = new List<int>();   // walk lanes that end here: index * 2 + (1 = its far end)
        }

        readonly List<Zebra> zebras = new List<Zebra>();
        readonly List<Kerb> kerbs = new List<Kerb>();
        readonly Dictionary<int, int> laneKerb = new Dictionary<int, int>();
        readonly Dictionary<int, int> zebraAt = new Dictionary<int, int>(); // edge * 2 + (1 = at its node b)
        const float ZebraHalf = 1.4f, KerbOff = RoadNet.Half + 1.2f;
        /// <summary>Tests: how many people crossed the street, and how often a rolling car touched one on a crossing.</summary>
        public int Crossed { get; private set; }
        public int Grazed { get; private set; }
        public int Crossing { get { int n = 0; foreach (var z in zebras) n += z.busy; return n; } }

        /// <summary>The clock of the traffic lights, the same on every PC of the crew (it wraps after a hundred rounds of the lights).</summary>
        public static float LightClock
        {
            get
            {
                var nm = NetworkManager.Singleton;
                return nm != null && nm.IsListening ? (float)(nm.ServerTime.Time % 2200.0) : Time.time % 2200f;
            }
        }

        void BuildZebras()
        {
            net = info.roads;
            if (net == null) return;
            for (int ni = 0; ni < net.nodes.Count; ni++)
            {
                var n = net.nodes[ni];
                if (n.edges.Count < 3) continue;
                foreach (int ei in n.edges)
                {
                    var e = net.edges[ei];
                    bool start = e.a == ni;
                    float s = n.round > 0 ? n.round + 5.6f : 7f;
                    if (e.len < s * 2f + 4f) continue;
                    var mid = RoadNet.At(e.pts, e.cum, start ? s : e.len - s, out var d);
                    if (!start) d = -d;
                    d.y = 0;
                    d.Normalize();
                    zebraAt[ei * 2 + (start ? 0 : 1)] = zebras.Count;
                    zebras.Add(new Zebra { mid = mid, along = d, node = ni, edge = ei, lights = n.lights,
                        ns = RoadNet.NorthSouth(net.ArmDir(ni, ei)) });
                    var side = new Vector3(d.z, 0, -d.x);
                    int k = kerbs.Count;
                    kerbs.Add(new Kerb { p = mid + side * KerbOff, zebra = zebras.Count - 1, over = k + 1 });
                    kerbs.Add(new Kerb { p = mid - side * KerbOff, zebra = zebras.Count - 1, over = k });
                }
            }
            for (int i = 0; i < kerbs.Count; i++)
                for (int j = 0; j < kerbs.Count; j++)
                {
                    Zebra a = zebras[kerbs[i].zebra], b = zebras[kerbs[j].zebra];
                    if (a != b && a.node == b.node && net.nodes[a.node].round <= 0 && Flat(kerbs[i].p - kerbs[j].p) < 4.2f)
                        kerbs[i].corner.Add(j);
                }
            for (int l = 0; l < info.walkLanes.Count; l++)
                for (int end = 0; end < 2; end++)
                {
                    var q = LaneEnd(l * 2 + end);
                    int best = -1;
                    for (int i = 0; i < kerbs.Count; i++)
                        if (Flat(kerbs[i].p - q) < (best < 0 ? 4f : Flat(kerbs[best].p - q))) best = i;
                    if (best < 0) continue;
                    laneKerb[l * 2 + end] = best;
                    kerbs[best].lanes.Add(l * 2 + end);
                }
        }

        static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;

        Vector3 LaneEnd(int code)
        {
            var l = info.walkLanes[code / 2];
            return code % 2 == 0 ? new Vector3(l.x, 0, l.y) : new Vector3(l.z, 0, l.w);
        }

        // ------------------------------------------------------------------ people
        /// <summary>What somebody is doing: strolling along a sidewalk, going round a corner to a kerb, waiting there, crossing, or going
        /// from the kerb to the next sidewalk.</summary>
        enum Leg : byte { Lane, ToKerb, Wait, Cross, ToLane }

        void Go(Ped p, Leg leg, Vector3 from, Vector3 to)
        {
            p.leg = leg;
            p.from = from;
            p.to = to;
            p.s = 0;
            p.dir = 1;
        }

        /// <summary>Where the stretch somebody walks begins and ends (root-local).</summary>
        void Stretch(Ped p, out Vector3 a, out Vector3 b)
        {
            a = p.leg == Leg.Lane ? LaneEnd(p.lane * 2) : p.from;
            b = p.leg == Leg.Lane ? LaneEnd(p.lane * 2 + 1) : p.to;
        }

        /// <summary>At the end of a stretch: on over the street or round the corner. False = turn round (the old stroll).</summary>
        bool Onward(Ped p)
        {
            switch (p.leg)
            {
                case Leg.Lane:
                {
                    int code = p.lane * 2 + (p.s >= 0.5f ? 1 : 0);
                    if (!laneKerb.TryGetValue(code, out int k) || rng.NextDouble() < 0.2) return false;
                    p.kerb = k;
                    p.turned = false;
                    Go(p, Leg.ToKerb, LaneEnd(code), kerbs[k].p);
                    return true;
                }
                case Leg.ToKerb:
                    if (!p.turned && kerbs[p.kerb].corner.Count > 0 && rng.NextDouble() < 0.4) RoundCorner(p); else Wait(p);
                    return true;
                case Leg.Cross:
                    zebras[kerbs[p.kerb].zebra].busy--;
                    Crossed++;
                    p.kerb = kerbs[p.kerb].over;
                    LeaveKerb(p);
                    return true;
                case Leg.ToLane:
                    p.leg = Leg.Lane;
                    p.lane = p.next / 2;
                    p.s = p.next % 2;
                    p.dir = p.next % 2 == 0 ? 1 : -1;
                    return true;
            }
            return true;
        }

        void RoundCorner(Ped p)
        {
            var c = kerbs[p.kerb].corner;
            int k = c[rng.Next(c.Count)];
            p.turned = true;
            Go(p, Leg.ToKerb, kerbs[p.kerb].p, kerbs[k].p);
            p.kerb = k;
        }

        void Wait(Ped p)
        {
            Go(p, Leg.Wait, kerbs[p.kerb].p, kerbs[kerbs[p.kerb].over].p);
            p.stood = 0;
            zebras[kerbs[p.kerb].zebra].want++;
        }

        void LeaveKerb(Ped p)
        {
            var k = kerbs[p.kerb];
            if (k.lanes.Count > 0 && (k.corner.Count == 0 || rng.NextDouble() < 0.7))
            {
                p.next = k.lanes[rng.Next(k.lanes.Count)];
                Go(p, Leg.ToLane, k.p, LaneEnd(p.next));
            }
            else if (k.corner.Count > 0) { p.turned = false; RoundCorner(p); }
            else Wait(p);
        }

        /// <summary>Standing at the kerb: look, then go.</summary>
        void AtKerb(Ped p, float dt)
        {
            p.stood += dt;
            var z = zebras[kerbs[p.kerb].zebra];
            if (p.stood > 0.7f && Free(z))
            {
                z.want--;
                z.busy++;
                p.leg = Leg.Cross;
            }
            else if (p.stood > 45f && z.want > 0) // (enough of this: somewhere else then)
            {
                z.want--;
                LeaveKerb(p);
            }
        }

        /// <summary>Is it safe (and allowed) to step onto a crossing? About six seconds to the other side.</summary>
        bool Free(Zebra z)
        {
            if (z.lights && RoadNet.RedLeft(z.node, z.ns, LightClock) < 6.2f) return false;
            var side = new Vector3(z.along.z, 0, -z.along.x);
            foreach (var c in cars)
            {
                var d = root.InverseTransformPoint(c.tf.position) - z.mid;
                float al = Mathf.Abs(Vector3.Dot(d, z.along)), ac = Mathf.Abs(Vector3.Dot(d, side));
                if (ac > 5.5f) continue;
                if (al < c.len * 0.5f + ZebraHalf + 0.3f) return false; // it stands on the stripes
                var f = root.InverseTransformDirection(c.tf.forward);
                bool comes = Vector3.Dot(f, -d) > 0;
                if (comes && c.spd > 0.6f && al < 5f + c.spd * 1.6f) return false;
            }
            var van = VanDrive.I;
            if (van == null) return true;
            var v = root.InverseTransformPoint(van.Pos) - z.mid;
            float va = Vector3.Dot(v, z.along), vc = Mathf.Abs(Vector3.Dot(v, side));
            if (vc > 5.5f) return true;
            if (Mathf.Abs(va) < 4.2f || Flat(root.InverseTransformPoint(van.TrailerPoint(0)) - z.mid) < 4f) return false;
            float speed = van.Speed * Vector3.Dot(root.InverseTransformDirection(Quaternion.Euler(0, van.Yaw, 0) * Vector3.forward), z.along);
            return va * speed >= 0 || Mathf.Abs(va) > 4f + Mathf.Abs(speed) * 1.7f;
        }

        // ------------------------------------------------------------------ cars
        /// <summary>How far this car may still roll before a crossing somebody is on (or, without lights, wants to use);
        /// 99 = no reason to stop.</summary>
        float ZebraGap(Car c)
        {
            float front = c.s + c.len * 0.5f, gap = 99f;
            void Look(int edge, bool atB, float line)
            {
                if (!zebraAt.TryGetValue(edge * 2 + (atB ? 1 : 0), out int zi)) return;
                var z = zebras[zi];
                if (z.busy == 0 && (z.lights || z.want == 0)) return;
                float g = line - ZebraHalf - 0.7f - front;
                if (g > (z.busy > 0 ? -1f : c.spd * c.spd / 18f - 0.5f)) gap = Mathf.Min(gap, g + 1.2f); // (too late to stop politely: drive on)
            }
            if (!c.turning)
            {
                // the one at the end of this street, and the one behind a roundabout just left
                int nb = net.EndNode(c.edge, c.fwd), na = net.EndNode(c.edge, !c.fwd);
                Look(c.edge, c.fwd, c.path.len + (net.nodes[nb].round > 0 ? -5f : 2.2f));
                if (net.nodes[na].round > 0) Look(c.edge, !c.fwd, 5f);
            }
            else Look(c.nEdge, !c.nFwd, c.path.len + (net.nodes[c.node].round > 0 ? 5f : -2.2f));
            return gap;
        }

        void CountGrazes()
        {
            foreach (var c in cars)
            {
                if (c.spd < 0.8f) continue;
                Vector3 f = c.tf.forward, side = new Vector3(f.z, 0, -f.x);
                foreach (var p in peds)
                {
                    if (p.leg != Leg.Cross || p.down > 0) continue;
                    var d = p.pos - c.tf.position;
                    if (Mathf.Abs(Vector3.Dot(d, f)) < c.len * 0.5f + 0.15f && Mathf.Abs(Vector3.Dot(d, side)) < 1.1f) Grazed++;
                }
            }
        }

        public bool VanWaits => vanWaits;

        /// <summary>Tests: a crossing with somebody on it (world), and the way out of its junction.</summary>
        public bool SomebodyCrossing(out Vector3 at, out Vector3 way)
        {
            at = way = Vector3.zero;
            Ped best = null;
            foreach (var p in peds)
                if (p.leg == Leg.Cross && p.s > 0.2f && p.s < 0.5f && (best == null || p.pos.sqrMagnitude < best.pos.sqrMagnitude)) best = p;
            if (best == null) return false;
            at = best.pos;
            way = root.TransformDirection(zebras[kerbs[best.kerb].zebra].along);
            return true;
        }

        /// <summary>Tests: a crossing with traffic lights near the shop: its middle, the way out of the junction, its node.</summary>
        public bool AnyLights(out Vector3 mid, out Vector3 along, out int node, out bool ns)
        {
            Zebra best = null;
            foreach (var z in zebras) if (z.lights && (best == null || z.mid.magnitude < best.mid.magnitude)) best = z;
            mid = best != null ? best.mid : Vector3.zero;
            along = best != null ? best.along : Vector3.forward;
            node = best != null ? best.node : -1;
            ns = best != null && best.ns;
            return best != null;
        }

        /// <summary>Tests: puts a car on the lane into a junction, `back` metres before the stop line.</summary>
        public void TestCar(int i, int node, Vector3 arm, float back)
        {
            var c = cars[i];
            foreach (int ei in net.nodes[node].edges)
            {
                if (Vector3.Dot(net.ArmDir(node, ei), arm) < 0.8f) continue;
                c.edge = ei;
                c.fwd = net.edges[ei].b == node;
                c.path = net.Lane(ei, c.fwd);
                c.s = c.path.len - back;
                c.turning = c.go = false;
                c.node = -1;
                c.spd = 0;
                PickNext(c);
                PlaceCar(c, 1f);
            }
        }

        /// <summary>Tests: whoever stands in the lane of this arm turns up on the crossing street instead.</summary>
        public void TestClear(int node, Vector3 arm)
        {
            var cross = new Vector3(arm.z, 0, -arm.x);
            int n = 0;
            for (int i = 0; i < cars.Count; i++)
            {
                var c = cars[i];
                if (c.turning || net.EndNode(c.edge, c.fwd) != node || Vector3.Dot(net.ArmDir(node, c.edge), arm) < 0.8f) continue;
                TestCar(i, node, n % 2 == 0 ? cross : -cross, 4f + n / 2 * 7f);
                n++;
            }
        }

        // ------------------------------------------------------------------ the crew's van at the lights
        float greenT, scareT;
        int insideNode = -1;
        bool vanWaits;
        /// <summary>Tests: red lights the van ran, cars that braked for it, impatient honks at green.</summary>
        public int RedRuns { get; private set; }
        public int Scares { get; private set; }
        public int GreenHonks { get; private set; }
        static readonly string[] Hurry = { "It won't get any greener!", "Hello?! GREEN!", "Is that a van or a statue?",
            "My fish are getting old here!", "Any shade of green you like?" };
        static readonly string[] RanRed = { "That was RED!", "Are you colour-blind?!", "RED means STOP!", "Fish people. Of course.",
            "I have a hamster in here!" };

        /// <summary>Is the van first at a red light (then nobody honks), does it sleep through the green one, did it just run a red one?</summary>
        void WatchVan(float dt)
        {
            vanWaits = false;
            scareT -= dt;
            var van = VanDrive.I;
            if (van == null || net == null) return;
            var p = root.InverseTransformPoint(van.Pos);
            var f = root.InverseTransformDirection(Quaternion.Euler(0, van.Yaw, 0) * Vector3.forward);
            bool stands = false;
            int inside = -1;
            for (int i = 0; i < net.nodes.Count; i++)
            {
                var n = net.nodes[i];
                if (!n.lights) continue;
                var d = p - n.p;
                float far = Flat(d);
                if (far > 34f) continue;
                int st = RoadNet.LightState(i, RoadNet.NorthSouth(f), LightClock);
                float ahead = -Vector3.Dot(d, f), off = Mathf.Abs(Vector3.Dot(d, new Vector3(f.z, 0, -f.x)));
                if (far < 8f)
                {
                    inside = i;
                    if (insideNode != i && st == 0 && van.Speed > 3f && ahead > 0) Ran(i, van.Pos);
                }
                else if (ahead > 8f && ahead < 30f && off < 4.5f && Mathf.Abs(van.Speed) < 1f)
                {
                    if (st != 2) vanWaits = true;
                    else if (ahead < 17f) stands = true;
                }
            }
            insideNode = inside;
            greenT = stands ? greenT + dt : 0;
        }

        /// <summary>Through a red light: whoever is near brakes, honks and shouts.</summary>
        void Ran(int node, Vector3 at)
        {
            RedRuns++;
            bool said = false;
            foreach (var c in cars)
            {
                float d = Flat(c.tf.position - at);
                if (d > 26f) continue;
                if (c.spd > 2f)
                {
                    Scares++;
                    Fx.Smoke(c.tf.position + c.tf.forward * 0.8f, 2);
                    Sfx.At(SfxId.Squeak, c.tf.position + Vector3.up, 0.7f, 0.5f);
                }
                c.fright = 1.1f + (float)rng.NextDouble() * 0.8f;
                c.honkCd = 0.1f + (float)rng.NextDouble() * 0.7f;
                if (!said) { Say(c.tf, 1.7f, RanRed[rng.Next(RanRed.Length)]); said = true; }
            }
            foreach (var p in peds)
            {
                if (Flat(p.pos - at) > 13f || p.down > 0) continue;
                p.hop = 0.35f;
                p.rig.expr = BodyArt.ExprShocked;
                if (!said) { Say(p.rig.transform, p.rig.height, RanRed[rng.Next(RanRed.Length)]); said = true; }
            }
        }

        /// <summary>A car that stands behind somebody: patient at a red light, not at all at a green one.</summary>
        void Impatient(Car c, bool behindVan)
        {
            if (behindVan && vanWaits) { c.blockedT = 0; return; }
            bool green = behindVan && greenT > 1.3f;
            if (c.fright > 0 ? c.honkCd > 0 : c.honkCd > 0 || c.blockedT <= (green ? 1.0f : 1.6f)) return;
            c.honkCd = 3.5f + (float)rng.NextDouble() * 4f;
            Sfx.At(SfxId.Horn, c.tf.position + Vector3.up, 0.6f, 1.25f + (float)rng.NextDouble() * 0.3f);
            if (!green) return;
            GreenHonks++;
            if (scareT > 0) return;
            scareT = 6f;
            Say(c.tf, 1.7f, Hurry[rng.Next(Hurry.Length)]);
        }
    }
}
