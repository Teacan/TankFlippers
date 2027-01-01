using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Work = System.Threading.Tasks.Task;

namespace TF
{
    /// <summary>The rooms of the cave, one after the other, and how it is put up.</summary>
    public sealed partial class SeaCave
    {
        readonly HashSet<GameObject> placed = new HashSet<GameObject>();
        Nook all, hall, deep, dome, grotto, front;
        /// <summary>How long it took to put up (milliseconds, from the start to the end), how much of that the game had to wait for, and
        /// how many triangles of rock it is.</summary>
        public long Millis { get; private set; }
        public float Busied { get; private set; }
        public int Tris => cave.Tris + cliff.Tris;
        public string Log { get; private set; } = "";
        /// <summary>The longest single step (milliseconds) and what it was.</summary>
        public (float ms, string what) Worst { get; private set; }
        /// <summary>Everything stands.</summary>
        public bool Done { get; private set; }
        /// <summary>What lies on the town's lawn: no grass grows through it.</summary>
        public readonly List<MeshRenderer> Ground = new List<MeshRenderer>();
        /// <summary>The mountain stands (the rooms in it may still be missing).</summary>
        public bool MountainDone { get; private set; }

        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        readonly Stack<IEnumerator> steps = new Stack<IEnumerator>();
        readonly Cavern.Quarry near, far, inside;
        readonly Work planned;
        bool waiting;
        string now = "";

        /// <summary>The mountain begins to grow in the town, its gate at `at` (town space, +z into the rock). The rock is cut on other
        /// cores; the rest is done bit by bit by <see cref="Tick"/>, or all at once by <see cref="Finish"/>.</summary>
        public static SeaCave Begin(Transform town, Vector3 at)
        {
            if (I == null || I.root == null) I = new SeaCave(town, at);
            return I;
        }

        SeaCave(Transform town, Vector3 at)
        {
            root = new GameObject("SeaCave").transform;
            root.SetParent(town, false);
            root.localPosition = at;
            life = root.gameObject.AddComponent<CaveLife>();
            life.cave = this;
            foreach (var (a, b) in Indoors)
            {
                var w = new GameObject("Indoors").AddComponent<RoomWalls>();
                w.transform.SetParent(root, false);
                w.min = a;
                w.max = b;
            }
            _ = GalA; // (the colours come from the main thread)
            cave = new Cavern { seed = 5, bulge = 0.72f, bulgeSize = 1.75f, grain = 0.16f, grainSize = 0.55f, flat = 0.58f, shape = Shape,
                late = Late, busy = Busy, rough = Rough, kind = p => Wet(p) ? 1 : 0, paint = Paint };
            Cliff();
            front = new Nook(root, cliff, "Front", FrontAt);
            var stone = Mats.Toon(Color.white, null, false, 0.05f, 0f, "cliff");
            near = cliff.Quarried(front.t, "Cliff", new Vector3(-84f, -1f, -5f), new Vector3(72f, 62f, 21f), 0.55f, 15, true, null, stone,
                RockMat(1.25f));
            far = cliff.Quarried(front.t, "Cliff", new Vector3(-84f, -1f, 18.6f), new Vector3(72f, 64f, 121f), 1.3f, 10, true, null, stone,
                stone);
            inside = cave.Quarried(root, "Rock", new Vector3(-72f, -2.2f, 2f), new Vector3(58f, 27.8f, 107f), 0.23f, 13, false, null,
                RockMat(1.1f), RockMat(1.16f));
            planned = Work.Run(() =>
            {
                Plan();
                Drips();
            });
            woods = Work.Run(Woods);
            // (half of the cores, and only what nobody else needs of them)
            for (int i = Mathf.Max(1, System.Environment.ProcessorCount / 2); i > 0; i--)
                new System.Threading.Thread(Dig) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal,
                    Name = "Cave" }.Start();
            steps.Push(Raise());
        }

        void Dig()
        {
            near.Work();
            far.Work();
            planned.Wait();
            inside.Work();
        }

        /// <summary>A few milliseconds of work on the cave. False = it is finished.</summary>
        public bool Tick(float ms)
        {
            if (Done) return false;
            float t0 = clock.ElapsedMilliseconds;
            do Step(); while (!Done && !waiting && clock.ElapsedMilliseconds - t0 < ms);
            return !Done;
        }

        /// <summary>The rest of it, now.</summary>
        public void Finish()
        {
            if (Done) return;
            Parallel.For(0, System.Environment.ProcessorCount, i => Dig());
            while (!Done)
            {
                Step();
                if (waiting) System.Threading.Thread.Sleep(1);
            }
        }

        /// <summary>The mountain, now; the rooms can wait.</summary>
        public void FinishMountain()
        {
            while (!MountainDone && !Done)
            {
                Step();
                if (waiting) System.Threading.Thread.Sleep(1);
            }
        }

        void Step()
        {
            waiting = false;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var top = steps.Peek();
                if (!top.MoveNext()) steps.Pop();
                else if (top.Current is IEnumerator sub) steps.Push(sub);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                steps.Pop();
            }
            float took = (float)sw.Elapsed.TotalMilliseconds;
            Busied += took;
            if (took > Worst.ms) Worst = (took, now);
            if (steps.Count > 0) return;
            Done = MountainDone = true;
            Millis = clock.ElapsedMilliseconds;
            Debug.Log("[TF] cave: up after " + Millis + " ms, " + (int)Busied + " ms of them on the main thread, longest step "
                + (int)Worst.ms + " ms (" + Worst.what + "), " + Tris / 1000 + "k triangles," + Log);
        }

        void Mark(string what)
        {
            Log += " " + now + " " + clock.ElapsedMilliseconds;
            now = what;
        }

        IEnumerator Raise()
        {
            now = "mountain";
            var walls = new List<Cavern.Piece>();
            yield return Outside();
            yield return Taken(near, false, walls);
            yield return Taken(far, false, walls);
            MountainDone = true;
            if (Meadow.I != null) Meadow.I.Also(Ground);
            Mark("plan");
            while (!planned.IsCompleted)
            {
                waiting = true;
                yield return null;
            }
            planned.Wait(); // (says what went wrong, if something did)
            all = new Nook(root, cave, "Ways", Vector3.zero);
            hall = new Nook(root, cave, "Hall", HallAt);
            deep = new Nook(root, cave, "Deep", DeepAt, DeepYaw);
            dome = new Nook(root, cave, "Dome", DomeAt);
            grotto = new Nook(root, cave, "Grotto", GrottoAt);
            Solid(all, new Vector3(-2f, -0.93f, 52.4f), new Vector3(122f, 2f, 108f)); // the floor, everywhere
            foreach (var (name, room) in new[] { ("entrance", Entrance()), ("gallery", Gallery()), ("dark cave", DarkCave()), ("dome", Dome()),
                ("grotto", Grotto()), ("tunnel", Tunnel()) })
            {
                Mark(name);
                yield return room;
            }
            Mark("rock");
            yield return Taken(inside, true, walls);
            Mark("walls");
            // (cooked elsewhere, handed over a few at a time)
            var ids = new EntityId[walls.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = walls[i].mesh.GetEntityId();
            var cooked = Work.Run(() => { foreach (var id in ids) Physics.BakeMesh(id, false); });
            while (!cooked.IsCompleted)
            {
                waiting = true;
                yield return null;
            }
            foreach (var p in walls)
            {
                p.go.AddComponent<MeshCollider>().sharedMesh = p.mesh;
                yield return null;
            }
            Mark("list");
            yield return life.Collect(placed);
            yield return Doors();
            Mark("");
        }

        /// <summary>The lumps of a quarry as they come.</summary>
        IEnumerator Taken(Cavern.Quarry q, bool rooms, List<Cavern.Piece> walls)
        {
            var got = new List<Cavern.Piece>();
            while (!q.Empty)
            {
                got.Clear();
                if (!q.Take(got, (box, kind) => rooms ? kind == 0 && box.min.y < 3.2f : kind == 0 && box.min.y < 3f)) waiting = true;
                foreach (var p in got)
                {
                    placed.Add(p.go);
                    if (p.kind == 1 && q != far) p.go.layer = Layers.Wet;
                    if (rooms ? p.kind == 0 && p.box.min.y < 3.2f : p.kind == 0 && p.box.min.y < 3f) walls.Add(p);
                    if (rooms)
                    {
                        life.Still(p.go, p.box, CaveLife.Zone(p.box.center));
                        continue;
                    }
                    if (p.box.min.y < 1.5f) Ground.Add(p.go.GetComponent<MeshRenderer>());
                    p.box.center += FrontAt;
                    life.Still(p.go, p.box, p.box.center.z > 9f || Mathf.Abs(p.box.center.x) > 26f ? CaveLife.Peak : CaveLife.Front);
                }
                yield return null;
            }
        }

        /// <summary>Where the light is the cave's own (boxes over the rooms; their tops stay open to the sky).</summary>
        static readonly (Vector3, Vector3)[] Indoors =
        {
            (new Vector3(-5.2f, -3f, Threshold), new Vector3(5.2f, 9f, 18f)), (new Vector3(-14f, -3f, 17f), new Vector3(14f, 11f, 38f)),
            (new Vector3(-72f, -3f, 13f), new Vector3(-13f, 11f, 58f)), (new Vector3(-72f, -3f, 57f), new Vector3(-30f, 12f, 86f)),
            (new Vector3(-50f, -3f, 80f), new Vector3(-14f, 17f, 106f)), (new Vector3(-30f, -3f, 40f), new Vector3(27f, 15f, 88f)),
                (new Vector3(13f, -3f, 20f), new Vector3(58f, 15f, 70f)),
        };

        /// <summary>Is this point (plan coordinates) in one of the rooms?</summary>
        public static bool InRooms(Vector3 p)
        {
            foreach (var (a, b) in Indoors)
                if (p.x > a.x && p.x < b.x && p.y > a.y && p.y < b.y + 12f && p.z > a.z && p.z < b.z) return true;
            return false;
        }

        /// <summary>The round through the whole cave, from the gate and back to it (plan coordinates, on the floor).</summary>
        public List<Vector3> Tour()
        {
            var l = new List<Vector3> { new Vector3(0, 0, -23f), new Vector3(0, 0, -8f), new Vector3(0, 0, 4f), new Vector3(0, 0, 14f),
                new Vector3(-2.4f, 0, 22f), new Vector3(-7f, 0, 25.6f) };
            for (float s = 3f; s < gallery.Length - 1f; s += 1.5f) l.Add(gallery.P(s));
            for (float x = -11f; x < 11f; x += 2f) l.Add(deep.P(new Vector3(x, 0, Shore(x) + 3.1f)));
            for (float s = 3f; s < linkA.Length - 1f; s += 1.5f) l.Add(linkA.P(s));
            for (float a = 176f; a < 286f; a += 12f) l.Add(DomeAt + Quaternion.Euler(0, -a, 0) * new Vector3(6.7f, 0, 0));
            for (float s = 1.5f; s < linkB.Length - 3f; s += 1.5f) l.Add(linkB.P(s));
            foreach (var (x, z) in new[] { (-9f, 1.6f), (-5f, 3.6f), (-0.6f, 4.6f), (4f, 4.4f), (9f, 2.6f), (13f, 0f) }) l.Add(GrottoAt
                + new Vector3(x, 0, z));
            for (float s = 1f; s < tunnel.Length - 3f; s += 1.5f) l.Add(tunnel.P(s));
            l.Add(new Vector3(5f, 0, 24f));
            l.Add(new Vector3(1.2f, 0, 17f));
            l.Add(new Vector3(0.6f, 0, 6f));
            return l;
        }

        public Vector3 World(Vector3 plan) => root.TransformPoint(plan);

        /// <summary>Where somebody looks who strolls through (yaw, pitch): ahead, but now and then at what there is to see beside the
        /// way.</summary>
        public (float yaw, float pitch) Gaze(Vector3 p, float ahead, float t)
        {
            float best = 0, yaw = ahead, pitch = -3f;
            void See(Vector3 what, float far, float k)
            {
                Vector3 d = what - p;
                float flat = new Vector2(d.x, d.z).magnitude, side = Mathf.DeltaAngle(ahead, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                if (flat > far || Mathf.Abs(side) > 78f) return;
                float w = k * (1f - flat / far) * Mathf.Clamp01((78f - Mathf.Abs(side)) / 20f);
                if (w <= best) return;
                best = w;
                float turn = Mathf.Clamp01(w * 3.2f);
                yaw = ahead + side * 0.82f * turn;
                pitch = Mathf.Lerp(-3f, -Mathf.Atan2(d.y - 1.62f, flat) * Mathf.Rad2Deg, turn);
            }
            foreach (var w in wins) See(w.at + Vector3.up * w.cy, 9.5f, 1f);
            See(DomeAt + Vector3.up * 5f, 14f, 0.8f);
            See(GrottoAt + new Vector3(1f, 5.2f, GrottoGlass), 21f, 1.3f);
            See(HallAt + new Vector3(0, 4.4f, 0), 12f, 0.7f);
            if (tunnel.Dist(p) < 2f && SharkBox(p + Vector3.up * 3f) < 0) return (ahead + 26f * Mathf.Sin(t * 0.55f), -14f - 7f
                * Mathf.Sin(t * 0.4f));
            return (yaw, pitch);
        }

        /// <summary>Good places for a picture (standing there, looking at that; plan coordinates).</summary>
        public List<(string name, Vector3 from, Vector3 to)> Views()
        {
            Vector3 V(float x, float z) => new Vector3(x, 0, z);
            Vector3 G(float x, float y, float z) => GrottoAt + new Vector3(x, y, z);
            Vector3 On(Way w, float s, float x = 0, float y = 0) => w.P(s) + w.Side(s) * x + Vector3.up * y;
            var wall = wins[2];
            return new List<(string, Vector3, Vector3)>
            {
                ("01_front", V(-5f, -27f), new Vector3(2f, 9.5f, -2f)), ("02_gate", V(0.4f, -13f), new Vector3(0, 3.8f, 6f)),
                ("03_hall", V(0.8f, 15.5f), new Vector3(-0.6f, 3.4f, 28f)), ("04_out", V(-1.6f, 18f), new Vector3(0, 2.4f, -4f)),
                ("05_gallery", On(gallery, 13f, -0.6f), On(gallery, 23f, 0.4f, 2.2f)),
                    ("06_wall", wall.at + wall.q * new Vector3(-1.4f, 0, -5.6f), wall.at + wall.q * new Vector3(0.3f, 2.1f, 0)),
                ("07_bend", On(gallery, 33f, 1f), On(gallery, 43f, -0.8f, 2.2f)),
                    ("08_turtles", wins[7].at + wins[7].q * new Vector3(1.6f, 0, -5.4f), wins[7].at + wins[7].q
                    * new Vector3(-0.2f, 2.2f, 0)),
                ("09_dark", deep.P(new Vector3(-11.4f, 0, Shore(-11.4f) + 2.6f)), deep.P(new Vector3(2f, 3f, 4.6f))),
                ("10_jellies", deep.P(new Vector3(1.6f, 0, Shore(1.6f) + 2.1f)), deep.P(new Vector3(-1.6f, 3.4f, DeepGlass))),
                ("11_lake", deep.P(new Vector3(9.2f, 0, 3.4f)), deep.P(new Vector3(-2f, 2.0f, -5f))),
                ("12_dome", DomeAt + new Vector3(-7.4f, 0, 1.0f), DomeAt + new Vector3(0, 5.0f, 0)),
                    ("13_dome", DomeAt + new Vector3(0.6f, 0, -7.4f), DomeAt + new Vector3(-1f, 7.4f, 0)),
                ("14_grotto", G(-10.5f, 0, 0.4f), G(3f, 4.6f, 10f)), ("15_grotto", G(0.6f, 0, -3.4f), G(0.2f, 5.0f, 10f)),
                    ("15b_giant", G(-1.0f, 0, 5.2f), G(1.6f, 5.4f, 12f)), ("16_fall", G(3.4f, 0, 2f), G(-11f, 5.4f, -5f)),
                ("17_tunnel", On(tunnel, tunnelIn - 2.5f), On(tunnel, tunnelIn + 9f, 0.4f, 3.2f)),
                    ("18_tunnel", On(tunnel, tunnelIn + 13f, -0.3f), On(tunnel, tunnelIn + 23f, 0.6f, 3.6f)),
                ("19_tunnel", On(tunnel, tunnelOut - 9f), On(tunnel, tunnelOut + 1f, 0, 2.4f)),
            };
        }

        // ------------------------------------------------------------------ the gate and the hall behind it
        IEnumerator Entrance()
        {
            var r = new System.Random(41);
            // an arch of hewn stone where the day ends
            var arch = new MB { keepFlush = true };
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 5; i++)
                    arch.RoundBox(new Vector3(side * (3.85f + Rn(r, -0.05f, 0.05f)), 0.33f + i * 0.66f, Threshold),
                        new Vector3(1.25f, 0.64f, 1.5f + Rn(r, -0.1f, 0.1f)), 0.09f,
                        Mats.Shade(Cc("b8a88e"), Rn(r, 0.88f, 1.06f)), 2);
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(4f, 176f, i / 12f);
                arch.Push(new Vector3(0, 3.2f, Threshold), Quaternion.Euler(0, 0, a));
                arch.RoundBox(new Vector3(3.85f, 0, 0), new Vector3(1.3f, 0.92f, i == 6 ? 1.8f : 1.5f), 0.09f,
                    Mats.Shade(Cc(i == 6 ? "cbb894" : "b8a88e"), Rn(r, 0.88f, 1.06f)), 2);
                arch.Pop();
            }
            Put(all, "Arch", arch, default, 0, RockMat(1.2f), false);
            Slabs(all, s => new Vector3(0, 0, -3.4f + s), 22f, 6.4f, "8f8578", "b0a490", r);
            // the day falls in
            Beam(all, new Vector3(0, 5.6f, -1.5f), new Vector3(0, 0.4f, 13f), Day, 92f, 27f, 95f);
            Lamp(all, new Vector3(0, 3.4f, 4.6f), Day, 7f, 5f);
            foreach (var (x, z, k) in new[] { (-3f, 9.5f, 1.8f), (3f, 12.5f, 1.8f), (-3f, 16f, 1.6f) }) Lantern(all,
                new Vector3(x, 0.05f, z), k);

            yield return null;
            // the hall
            var h = hall;
            Slabs(h, s => new Vector3(-10f + s, 0, -0.2f), 20f, 13.2f, "8a8074", "a89c8a", r, p => p.x * p.x / 100f + p.z * p.z / 46f < 1f);
            var desk = new MB { keepFlush = true };
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-38f, 38f, i / 6f);
                desk.Push(new Vector3(0, 0, 7.2f), Quaternion.Euler(0, a, 0));
                desk.RoundBox(new Vector3(0, 0.55f, -3.4f), new Vector3(0.8f, 1.0f, 0.5f), 0.05f,
                    Mats.Shade(Cc("7a5232"), i % 2 == 0 ? 1f : 0.9f), 1);
                desk.RoundBox(new Vector3(0, 1.08f, -3.42f), new Vector3(0.86f, 0.09f, 0.74f), 0.035f, Cc("c49a62"), 1);
                desk.Pop();
            }
            Put(h, "Desk", desk, default, 0, null, false);
            Solid(h, new Vector3(0, 0.6f, 4.0f), new Vector3(4.6f, 1.2f, 1.2f), 0);
            Visitor(h, 13, 0.4f, 5.3f, 180f);
            Board(h, "TICKETS", new Vector3(0, 0.62f, 3.5f), Quaternion.Euler(0, 180f, 0), new Vector2(1.7f, 0.5f), 0.3f);
            yield return null;
            Post(h, "START: CORAL WALL", new Vector3(-6.2f, 0, 3.5f), 150f);
            Post(h, "EXIT: SHARK TUNNEL", new Vector3(6.4f, 0, 3.1f), 205f);
            foreach (var (x, z, k) in new[] { (-7.6f, -2.9f, 1.8f), (7.6f, -2.9f, 1.8f), (-3.2f, 5.6f, 1.6f),
                (3.2f, 5.6f, 1.6f) }) Lantern(h, new Vector3(x, 0.05f, z), k);
            Lamp(h, new Vector3(0, 3.6f, 1.2f), Amber, 11f, 7f);
            Lamp(h, new Vector3(-6f, 3.4f, 0.4f), Amber, 8f, 3.4f);
            Lamp(h, new Vector3(6f, 3.4f, 0.4f), new Color(0.35f, 0.7f, 1f), 9f, 4f);
            Bones(h, new Vector3(0, 4.55f, -0.4f));
            Beam(h, new Vector3(0.5f, 0.6f, -6.2f), new Vector3(0.2f, 5f, 0f), new Color(1f, 0.86f, 0.66f), 80f, 13f, 34f);
            yield return null;
            Gems(h, new Vector3(-6f, 1.6f, 3f), new Vector3(-0.7f, -0.35f, 1f), "18c8b8", "7af0e0", new Color(0.2f, 0.95f, 0.85f), 11, 0.8f,
                r, 2.6f);
            Gems(h, new Vector3(6f, 1.6f, -2f), new Vector3(0.9f, -0.4f, -1f), "2a7cff", "8cc0ff", new Color(0.3f, 0.6f, 1f), 11, 0.8f, r,
                2.6f);
            yield return null;
            Visitor(h, 22, -1.0f, 2.6f, 8f);
            Visitor(h, 31, -1.9f, 2.0f, 24f);
            yield return null;
            Visitor(h, 35, 4.6f, -1.2f, -70f);
            yield return null;
            Stroller(h, 40, 1.15f, 0.2f, new Vector3(1.4f, 0.07f, -3f), new Vector3(1.2f, 0.07f, 17f), new Vector3(-2.6f, 0.07f, 22f),
                new Vector3(-7.5f, 0.07f, 25.4f));
        }

        /// <summary>A signpost.</summary>
        static void Post(Nook n, string text, Vector3 at, float yaw)
        {
            var mb = new MB { keepFlush = true };
            mb.Cylinder(Vector3.zero, 2.1f, 0.075f, 0.06f, 8, Cc("6b4a30"));
            mb.Sphere(new Vector3(0, 2.12f, 0), 0.09f, Cc("8a6440"), 6, 8);
            Put(n, "Post", mb, at, 0, null, false);
            var q = Quaternion.Euler(0, yaw, 0);
            Board(n, text, at + new Vector3(0, 1.72f, 0) + q * new Vector3(0, 0, 0.09f), q, new Vector2(0.3f + text.Length * 0.125f, 0.44f),
                0.27f);
            Solid(n, at + Vector3.up, new Vector3(0.25f, 2f, 0.25f), 0, true);
        }

        /// <summary>The skeleton of a whale under the roof of the hall.</summary>
        static void Bones(Nook n, Vector3 at)
        {
            var mb = new MB { keepFlush = true };
            Color32 bone = Cc("e6dcc4"), old = Cc("cfc2a4");
            var spine = new List<Vector3>();
            var thick = new List<float>();
            Vector3 S(float u) => new Vector3(Mathf.Lerp(3.2f, -6.2f, u), 0.45f * Mathf.Sin(u * 3.0f) - 0.35f * u * u, 0.5f
                * Mathf.Sin(u * 3.4f));
            for (int i = 0; i <= 30; i++)
            {
                spine.Add(S(i / 30f));
                thick.Add(Mathf.Lerp(0.15f, 0.035f, i / 30f));
            }
            mb.Tube(spine, thick, 7, old);
            for (int i = 1; i < 30; i++)
            {
                float u = i / 30f, k = 1f - 0.65f * u;
                mb.Sphere(S(u), new Vector3(0.1f, 0.2f * k + 0.03f, 0.2f * k + 0.03f), bone, 6, 8);
                mb.Tube(new[] { S(u), S(u) + new Vector3(-0.1f, 0.42f * k, 0) }, new[] { 0.05f, 0.025f }, 5, bone);
                if (i > 14) continue;
                float w = 1.15f * Mathf.Sin(Mathf.Lerp(0.75f, 2.7f, i / 14f)), h = 1.5f * Mathf.Sin(Mathf.Lerp(0.8f, 2.6f, i / 14f));
                foreach (float s in new[] { -1f, 1f })
                {
                    var rib = new List<Vector3>();
                    var q = new List<float>();
                    for (int m = 0; m <= 8; m++)
                    {
                        float a = m / 8f * 2.35f;
                        rib.Add(S(u) + new Vector3(-0.25f * a * 0.4f, -h * 0.5f * (1f - Mathf.Cos(a)), s * w * Mathf.Sin(a)));
                        q.Add(Mathf.Lerp(0.055f, 0.022f, m / 8f));
                    }
                    mb.Tube(rib, q, 5, bone);
                }
            }
            // the skull: a long beak, two jaws like bows
            mb.Sphere(new Vector3(3.75f, 0.1f, 0.05f), new Vector3(0.75f, 0.5f, 0.62f), bone, 9, 12);
            mb.Tube(new[] { new Vector3(4.1f, 0.12f, 0.05f), new Vector3(5.2f, -0.05f, 0.05f), new Vector3(6.3f, -0.42f, 0.05f) },
                new[] { 0.36f, 0.24f, 0.07f }, 8, bone);
            foreach (float s in new[] { -1f, 1f })
            {
                mb.Tube(new[] { new Vector3(3.6f, -0.35f, 0.05f + s * 0.55f), new Vector3(4.7f, -0.75f, 0.05f + s * 0.72f),
                    new Vector3(5.7f, -0.85f, 0.05f + s * 0.42f),
                    new Vector3(6.3f, -0.72f, 0.05f) }, new[] { 0.1f, 0.13f, 0.11f, 0.07f }, 7, old);
                mb.Sphere(new Vector3(3.95f, 0.18f, 0.05f + s * 0.5f), 0.17f, Cc("5a5040"), 7, 9);
                // flippers
                mb.Tube(new[] { S(0.09f) + new Vector3(0, -0.75f, s * 0.95f), S(0.12f) + new Vector3(-0.35f, -1.05f, s * 1.5f), S(0.16f)
                    + new Vector3(-0.8f, -1.2f, s * 1.95f) },
                    new[] { 0.08f, 0.07f, 0.03f }, 6, bone);
            }
            foreach (float x in new[] { 3.6f, -0.4f, -4.4f }) mb.Tube(new[] { new Vector3(x, 0.3f, 0.1f), new Vector3(x, 3.4f, 0.1f) },
                new[] { 0.016f, 0.016f }, 5, Cc("3c4248"));
            Put(n, "Bones", mb, at, 14f, null, false);
        }

        // ------------------------------------------------------------------ nine windows into the rock
        IEnumerator Gallery()
        {
            var r = new System.Random(4);
            float end = gallery.Length;
            Slabs(all, s => gallery.P(s + 2.6f), end - 3.4f, 4.4f, "8f8578", "a89c8a", r, p => !InHall(p));
            var tone = new[] { new Color(0.62f, 0.85f, 1f), new Color(0.7f, 0.92f, 1f), new Color(0.7f, 0.92f, 1f),
                new Color(0.66f, 0.95f, 0.92f), new Color(0.72f, 0.8f, 1f),
                new Color(0.7f, 0.72f, 1f), new Color(0.7f, 0.9f, 1f), new Color(0.68f, 0.95f, 0.98f), new Color(0.62f, 0.8f, 1f) };
            int id = 3;
            yield return null;
            foreach (var w in wins)
            {
                if (w.look >= 100) continue;
                bool big = w.size.x > 7f;
                float a = w.tankHalf.x - 1.3f, z = big ? 2.5f : 2.1f;
                var n = rooms[w.look] = new Nook(root, cave, w.name, w.at, w.yaw);
                Solid(n, new Vector3(0, w.cy, -0.05f), new Vector3(w.size.x + 0.4f, w.size.y + 0.4f, 0.3f), 0, false, Glazed);
                Pane(n, new Vector3(0, w.cy + 0.05f, 0), w.size, Haze(new Color(0.06f, 0.52f, 0.76f, 0.05f),
                    new Color(0.0f, 0.2f, 0.5f, 0.9f), 0.2f));
                yield return null;
                var tones = w.look % 3 == 0 ? Warm : w.look % 3 == 1 ? Reefy : Cool;
                if (w.look == 2 || w.look == 7) tones = Reefy;
                Reef(n, new Vector3(0, 2.2f, z - 0.3f), new Vector3(w.tankHalf.x - 0.6f, 1.45f, w.tankHalf.z - 1.1f), w.look == 1 ? 34 : big
                    ? 120 : 62, big ? 0.85f : 0.72f, r, tones);
                yield return null;
                var c = tone[w.look];
                foreach (float x in big ? new[] { -2.2f, 2.2f } : new[] { 0f })
                {
                    Beam(n, new Vector3(x, 4.95f, 1.9f), new Vector3(x, 0, 2.1f), c, 116f, 8f, 19f, new Vector3(4f, 1f, 3f), true);
                    Lamp(n, new Vector3(x, 3.4f, 1.05f), c, 5f, 3f, true);
                    Lamp(n, new Vector3(x, 1.9f, -1.7f - w.set), new Color(0.2f, 0.62f, 1f), 5.2f, 2.6f);
                    Shaft(n, new Vector3(x - 0.3f, 4.6f, 2f), new Vector3(x + 0.6f, 0.4f, 2f), 0.9f, 1.8f, new Color(0.6f, 0.9f, 1f), 0.13f,
                        9, r);
                }
                Lectern(n, w.name, new Vector3(w.size.x * 0.5f + 0.15f, 0, -1.75f - w.set));
                void Fish(string name, int k, float len, float y, float high, float speed, float at = 0f) =>
                    Shoal(n, name, k, len, new Vector3(at, y, z), a - Mathf.Abs(at), 0.85f, new Vector3(1.1f, high, 0.7f), speed, r);
                yield return null;
                switch (w.look)
                {
                    case 0:
                        Fish("Clownfish", 9, 0.36f, 1.7f, 0.5f, 0.45f);
                        Fish("Royal Gramma", 5, 0.32f, 2.4f, 0.4f, 0.5f);
                        Fish("Yellow Tang", 5, 0.42f, 3.0f, 0.3f, 0.6f);
                        break;
                    case 1:
                        Fish("Spotted Eagle Ray", 3, 1.25f, 2.7f, 0.5f, 0.55f);
                        Fish("Bamboo Shark", 2, 1.3f, 1.1f, 0.15f, 0.4f);
                        Fish("Pufferfish", 2, 0.5f, 1.8f, 0.3f, 0.3f);
                        Fish("Blue Damselfish", 12, 0.28f, 3.4f, 0.4f, 0.7f);
                        break;
                    case 2:
                        Fish("Yellow Tang", 12, 0.44f, 3.0f, 0.4f, 0.65f);
                        Fish("Blue Tang", 10, 0.5f, 2.0f, 0.5f, 0.7f);
                        Fish("Moorish Idol", 4, 0.55f, 1.9f, 0.4f, 0.5f);
                        Fish("Emperor Angelfish", 3, 0.65f, 1.5f, 0.2f, 0.4f);
                        break;
                    case 3:
                        Fish("Seahorse", 9, 0.42f, 2.0f, 0.7f, 0.14f);
                        Fish("Leafy Seadragon", 3, 0.62f, 2.6f, 0.4f, 0.16f);
                        Fish("Mandarin Dragonet", 4, 0.3f, 1.2f, 0.15f, 0.25f);
                        break;
                    case 4:
                        Fish("Lionfish", 4, 0.7f, 1.9f, 0.5f, 0.28f);
                        Fish("Picasso Triggerfish", 3, 0.5f, 2.7f, 0.3f, 0.5f);
                        break;
                    case 5:
                        Fish("Banggai Cardinal", 14, 0.34f, 2.3f, 0.6f, 0.4f);
                        Fish("Six-line Wrasse", 7, 0.3f, 1.5f, 0.3f, 0.6f);
                        Fish("Coral Beauty", 4, 0.38f, 3.0f, 0.3f, 0.5f);
                        break;
                    case 6:
                        Fish("Emperor Angelfish", 5, 0.68f, 2.1f, 0.5f, 0.45f);
                        Fish("Flame Angelfish", 7, 0.38f, 1.5f, 0.3f, 0.5f);
                        Fish("Copperband Butterfly", 6, 0.44f, 2.9f, 0.4f, 0.5f);
                        Fish("Green Chromis", 18, 0.28f, 3.5f, 0.3f, 0.75f);
                        break;
                    case 7:
                        Beast(n, SeaGiants.Turtle(1.25f), 1.25f, 0.02f, 1f, 0.16f, new Vector3(-0.3f, 2.8f, z), 2.9f, 0.8f, 0.25f, 1f, 0.45f,
                            14f);
                        Beast(n, SeaGiants.Turtle(0.8f), 0.8f, 0.02f, 1.2f, 0.12f, new Vector3(0.4f, 1.9f, z), 2.6f, 0.7f, 0.2f, 4f, 0.4f,
                            14f);
                        Fish("Yellow Tang", 8, 0.42f, 2.2f, 0.6f, 0.6f);
                        Fish("Blue Tang", 8, 0.46f, 1.6f, 0.4f, 0.65f);
                        break;
                    default:
                        Fish("Snowflake Moray", 2, 0.95f, 1.3f, 0.1f, 0.3f);
                        Fish("Blue Ribbon Eel", 2, 0.85f, 2.0f, 0.2f, 0.3f);
                        Fish("Firefish Goby", 7, 0.3f, 2.6f, 0.4f, 0.4f);
                        break;
                }
                foreach (float x in big ? new[] { -1.6f, -0.5f, 1.7f } : new[] { w.look % 2 == 0 ? -0.6f : 0.7f })
                {
                    if (r.NextDouble() > 0.86) continue;
                    yield return null;
                    Visitor(n, id += 3, x + Rn(r, -0.2f, 0.2f), -2.25f - w.set
                        + Rn(r, -0.25f, 0.25f), Rn(r, -14f, 14f));
                }
                yield return null;
            }
            for (float s = 8.6f; s < end - 2f; s += 4.6f)
                foreach (float side in new[] { -1f, 1f })
                {
                    var p = gallery.P(s + side) + gallery.Side(s + side) * (side * 3.35f);
                    bool glass = false;
                    foreach (var w in wins) glass |= Mathf.Abs(w.In(p).x) < w.size.x * 0.5f + 0.75f && Mathf.Abs(w.In(p).z) < 4f;
                    if (!glass) Lantern(all, p + Vector3.up * 0.05f, 1.7f);
                }
            yield return null;
            Gems(all, gallery.P(20f) + Vector3.up * 3.2f, gallery.Side(20f) + Vector3.up * 0.25f, "9a3cff", "d49cff",
                new Color(0.68f, 0.32f, 1f), 9, 0.65f, r, 2.2f);
            Gems(all, gallery.P(40.5f) + Vector3.up * 3.4f, -gallery.Side(40.5f) + Vector3.up * 0.3f, "18c8b8", "7af0e0",
                new Color(0.2f, 0.95f, 0.85f), 9, 0.65f, r, 2.2f);
            Vector3[] Line(Way w, float from, float to, float x, float y = 0.07f)
            {
                var l = new List<Vector3>();
                for (float s = from; from < to ? s < to : s > to; s += from < to ? 1.5f : -1.5f) l.Add(w.P(s) + w.Side(s) * x + Vector3.up
                    * y);
                return l.ToArray();
            }
            yield return null;
            Stroller(all, 44, 1.1f, 0.3f, Line(gallery, 5f, 40f, 1.1f));
            yield return null;
            Stroller(all, 51, 1.25f, 0.7f, Line(gallery, 22f, end - 1f, -1.2f));
            yield return null;
            Stroller(all, 57, 1.0f, 0.5f, Line(tunnel, 3f, tunnel.Length - 4f, 0.8f));
            yield return null;
            Stroller(all, 66, 1.2f, 0.1f, Line(tunnel, 6f, tunnel.Length - 6f, -0.9f));
        }

        static bool InHall(Vector3 p) => p.x * p.x / 100f + (p.z - HallAt.z) * (p.z - HallAt.z) / 46f < 1f;
        static bool InGrotto(Vector3 g) => g.x * g.x / 330f + g.z * g.z / 150f < 1f && g.z < 8.7f && g.z > -6.1f
            && new Vector2(g.x + 12.2f, g.z + 5.4f).magnitude > 4.2f;
        static bool InDome(Vector3 k) => k.x * k.x + k.z * k.z < 8.3f * 8.3f && k.x * k.x + k.z * k.z > 5.2f * 5.2f;

        // ------------------------------------------------------------------ the dark one: jellyfish, crystals, a lake
        IEnumerator DarkCave()
        {
            var r = new System.Random(21);
            var n = deep;
            Slabs(n, s => new Vector3(-13.4f + s, 0, Shore(-13.4f + s) + 3.1f), 26.8f, 3.3f, "55587a", "6c7092", r);
            yield return null;
            var lake = new MB { keepFlush = true };
            lake.QuadFace(new Vector3(-15f, -0.24f, -9.4f), new Vector3(-15f, -0.24f, 1.2f), new Vector3(15f, -0.24f, 1.2f),
                new Vector3(15f, -0.24f, -9.4f), Cc("12406a"));
            Put(n, "Lake", lake, default, 0, Mats.Toon(Color.white, null, true, 0.5f, 0.2f, "lake"), false);
            (string a, string f, Color light)[] tone = { ("ff4cc0", "ff9ae0", new Color(1f, 0.42f, 0.85f)),
                ("3c8cff", "8cc4ff", new Color(0.35f, 0.62f, 1f)),
                ("8a5cff", "c4a4ff", new Color(0.62f, 0.45f, 1f)) };
            Material jellyMat = Soft(0.42f);
            var shine = new MB { keepFlush = true };
            foreach (var w in wins)
            {
                if (w.look < 100) continue;
                int i = w.look - 100;
                var at = n.In(w.at);
                float ww = w.tankHalf.x - 0.5f, wh = w.tankHalf.y - 0.7f;
                // its light on the lake
                for (int k = 0; k < 34; k++)
                {
                    float far = Rn(r, 0f, 1f), z = -1.3f - far * 6f, x = at.x * (1f - far * 0.35f) + Rn(r, -1f, 1f) * ww
                        * (0.9f + far * 0.5f), wide = Rn(r, 0.16f, 0.6f), thin = Rn(r, 0.05f, 0.11f);
                    Color32 on = tone[i].light, off = tone[i].light;
                    on.a = (byte)(120 - 76 * far);
                    off.a = 0;
                    int v = shine.VertCount;
                    foreach (float dz in new[] { -thin, 0f, thin })
                        foreach (float dx in new[] { -1f, 0f, 1f })
                            shine.Vert(new Vector3(x + dx * wide, -0.22f, z + dz), Vector3.up, Vector2.zero, dx == 0 && dz == 0 ? on : off);
                    foreach (int q in new[] { v, v + 1, v + 3, v + 4 }) shine.Quad(q, q + 1, q + 4, q + 3);
                }
                yield return null;
                Pane(n, new Vector3(at.x, w.cy, DeepGlass), w.size, Haze(new Color(0.03f, 0.1f, 0.36f, 0.1f),
                    new Color(0.02f, 0.05f, 0.24f, 0.92f), 0.35f));
                Solid(n, new Vector3(at.x, w.cy, DeepGlass - 0.05f), new Vector3(w.size.x, w.size.y, 0.3f));
                var mesh = SeaGiants.Jellyfish(Cc(tone[i].a), Cc(tone[i].f), r).ToMesh("jelly");
                for (int k = 0; k < 8; k++)
                {
                    var j = Mats.MakeObj("Jelly", mesh, jellyMat, n.t, false);
                    j.layer = Layers.Wet;
                    float s = Rn(r, 0.24f, 0.48f) * (i == 1 ? 1.15f : 1f);
                    j.transform.localPosition = new Vector3(at.x + Rn(r, -0.75f, 0.75f) * ww, w.cy
                        + Mathf.Lerp(-0.62f, 0.82f, (k + 0.5f) / 8f) * wh, DeepGlass + Rn(r, 0.7f, 2.2f));
                    j.transform.localRotation = Quaternion.Euler(Rn(r, -16f, 16f), Rn(r, 0, 360f), Rn(r, -18f, 18f));
                    j.transform.localScale = new Vector3(s, s * 1.1f, s);
                    life.Drift(j.transform, 0.3f, Rn(r, 0f, 6.28f));
                    if (k % 3 == 2) yield return null;
                }
                Lamp(n, new Vector3(at.x, w.cy + 0.4f, DeepGlass + 1.5f), tone[i].light, 5f, 0.9f, true);
                Lamp(n, new Vector3(at.x, w.cy - 0.6f, DeepGlass - 2.6f), tone[i].light, 7.5f, 3.6f);
            }
            Put(n, "Shine", shine, default, 0, Mats.Particle(null, true), false);
            yield return null;
            Gems(n, new Vector3(-10.8f, 1.5f, 3f), new Vector3(-0.25f, -0.38f, 1f), "18c8b8", "7af0e0", new Color(0.2f, 0.95f, 0.85f), 13,
                1f, r);
            Gems(n, new Vector3(8.6f, 2.0f, 3.2f), new Vector3(0.3f, -0.8f, 1f), "9a3cff", "d49cff", new Color(0.68f, 0.32f, 1f), 14, 1f,
                r);
            Gems(n, new Vector3(1.8f, 5.4f, 3f), new Vector3(0.1f, 0.6f, 1f), "2a7cff", "8cc0ff", new Color(0.3f, 0.6f, 1f), 9, 1f, r);
            yield return null;
            Gems(n, new Vector3(-9.4f, 1.6f, -1.6f), new Vector3(0.1f, -1f, -0.2f), "ff4aac", "ff9cd4", new Color(1f, 0.36f, 0.75f), 9, 1f,
                r);
            Gems(n, new Vector3(7.2f, 1.6f, -2.4f), new Vector3(0f, -1f, -0.3f), "18c8b8", "7af0e0", new Color(0.2f, 0.95f, 0.85f), 10, 1f,
                r);
            Gems(n, new Vector3(0.5f, 2.4f, -4.5f), new Vector3(0.1f, -0.1f, -1f), "2a7cff", "8cc0ff", new Color(0.3f, 0.6f, 1f), 14, 1.2f,
                r);
            yield return null;
            // glow-worms on the roof
            var worms = new MB { keepFlush = true };
            for (int i = 0; i < 420; i++)
            {
                if (i % 60 == 59) yield return null;
                if (n.Hit(new Vector3(Rn(r, -12f, 12f), 4.5f, Rn(r, -7f, 5f)), new Vector3(Rn(r, -0.4f, 0.4f), 1f, Rn(r, -0.4f, 0.4f)), 8f,
                    out var p, out var nn))
                    worms.Sphere(p + nn * 0.03f, Rn(r, 0.014f, 0.034f), i % 5 == 0 ? Gl("7affc8") : Gl("3cb8ff"), 4, 6);
            }
            Material wormMat = Soft(1.1f);
            Put(n, "Worms", worms, default, 0, wormMat, false);
            yield return null;
            var posts = new List<Vector3>();
            for (float x = -11.5f; x <= 11.6f; x += 2.3f) posts.Add(new Vector3(x, 0.05f, Shore(x) + 1.45f));
            Rail(n, 0.95f, posts.ToArray());
            Fence(n, false, new Vector3(-14.5f, 0, Shore(-14.5f) + 1.4f), new Vector3(-11.4f, 0, Shore(-11.4f) + 1.45f));
            Fence(n, false, new Vector3(11.4f, 0, Shore(11.4f) + 1.45f), new Vector3(14.5f, 0, Shore(14.5f) + 1.4f));
            Lectern(n, "MOON JELLIES", new Vector3(-4.2f, 0, 4.6f));
            Lectern(n, "GLOW LAKE", new Vector3(2.0f, 0, Shore(2f) + 1.9f));
            yield return null;
            Visitor(n, 4, -6.6f, 4.3f, 6f);
            yield return null;
            Visitor(n, 16, -1.7f, 4.4f, 10f);
            yield return null;
            Visitor(n, 23, -0.6f, 4.2f, -8f);
            yield return null;
            Visitor(n, 10, 5.0f, 4.0f, -10f);
            yield return null;
            Visitor(n, 27, 7.4f, 1.1f, 170f);
            yield return null;
            // the way on
            Slabs(all, s => linkA.P(s + 1.6f), linkA.Length - 2f, 3.2f, "6c6c80", "84848e", r, p => !InDome(p - DomeAt));
            Lantern(all, linkA.P(4.5f) + linkA.Side(4.5f) * 2.1f + Vector3.up * 0.05f, 1.8f);
            Lantern(all, linkA.P(10f) - linkA.Side(10f) * 2.1f + Vector3.up * 0.05f, 1.8f);
            Gems(all, linkA.P(7f) + Vector3.up * 1.8f, -linkA.Side(7f) - Vector3.up * 0.3f, "18c8b8", "7af0e0",
                new Color(0.2f, 0.95f, 0.85f), 9, 0.7f, r, 2.4f);
        }

        // ------------------------------------------------------------------ the dome of kelp
        IEnumerator Dome()
        {
            var r = new System.Random(33);
            var n = dome;
            const float R = 4.2f, Y0 = 0.9f, Y1 = 12.7f;
            Slabs(n, s => new Vector3(-8.4f + s, 0, 0), 16.8f, 16.6f, "6e7468", "8b9080", r, InDome);
            yield return null;
            var haze = Haze(new Color(0.06f, 0.5f, 0.56f, 0.03f), new Color(0.0f, 0.24f, 0.34f, 0.85f), 0.1f);
            Curved(n, 48, 6, (float u, float v, bool water, out Vector3 nn) =>
            {
                float a = -u * Mathf.PI * 2f;
                nn = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                return nn * (water ? R - 0.06f : R) + Vector3.up * Mathf.Lerp(Y0, Y1, v);
            }, haze, false);
            Fence(n, true, Ring(Vector3.zero, R + 0.75f, 20));
            yield return null;
            MB stem = new MB { keepFlush = true }, leaf = new MB { keepFlush = true };
            for (int i = 0; i < 17; i++)
            {
                float a = i * 2.399f, rr = 3.1f * Mathf.Sqrt((i + 0.6f) / 17f);
                Kelp(stem, leaf, new Vector3(Mathf.Cos(a) * rr, Y0, Mathf.Sin(a) * rr), Rn(r, 8.5f, 11.4f), r);
            }
            yield return null;
            Put(n, "Kelp", stem, default, 0, null, false).layer = Layers.Wet;
            Put(n, "KelpLeaf", leaf, default, 0, Flora.Leafy(0.22f, 1.3f), false).layer = Layers.Wet;
            Reef(n, new Vector3(0, 2.6f, 0), new Vector3(3.2f, 0.9f, 3.2f), 60, 0.7f, r, Warm, p => new Vector2(p.x, p.z).magnitude < 3.7f);
            yield return null;
            void Fish(string name, int k, float len, float y, float high, float a, float speed) =>
                Shoal(n, name, k, len, new Vector3(0, y, 0), a, a, new Vector3(1.6f, high, 0.8f), speed, r);
            Fish("Green Chromis", 34, 0.38f, 5.8f, 1.8f, 3.4f, 0.8f);
            Fish("Flame Angelfish", 18, 0.5f, 3.4f, 1.1f, 3.5f, 0.55f);
            Fish("Yellow Tang", 18, 0.52f, 7.8f, 1.6f, 3.4f, 0.7f);
            Fish("Copperband Butterfly", 8, 0.55f, 2.4f, 0.4f, 3.5f, 0.4f);
            Beast(n, SeaGiants.Shark(2.3f, 0), 2.3f, 0.2f, 1f, 0f, new Vector3(0, 4.2f, 0), 2.7f, 2.7f, 0.3f, 0.5f, 0.75f, 10f);
            Beast(n, SeaGiants.Shark(1.9f, 0), 1.9f, 0.17f, 1.1f, 0f, new Vector3(0, 6.6f, 0), 2.6f, 2.6f, 0.4f, 3.4f, 0.7f, 10f);
            yield return null;
            // daylight from far above, into the water and past it
            Beam(n, new Vector3(0.3f, 25f, 0.4f), new Vector3(0, 0, 0), Day, 34f, 34f, 80f, null, true);
            Lamp(n, new Vector3(0, 10.6f, 0), new Color(0.8f, 1f, 0.85f), 8f, 3f, true);
            Lamp(n, new Vector3(0, 6f, 0), new Color(0.6f, 1f, 0.9f), 7f, 2.6f, true);
            Lamp(n, new Vector3(0, 2.6f, 0), new Color(0.5f, 0.95f, 1f), 6f, 3f, true);
            Beam(n, new Vector3(0.3f, 25f, 0.4f), new Vector3(0, 0, 0), Day, 27f, 34f, 160f);
            Shaft(n, new Vector3(0, 15.6f, 0), new Vector3(0.4f, 1.2f, 0.2f), 2.2f, 3.0f, new Color(0.8f, 1f, 0.8f), 0.14f, 14, r);
            foreach (var p in Ring(new Vector3(0, 2.9f, 0), 6.6f, 5)) Lamp(n, p, new Color(0.3f, 0.85f, 0.78f), 7f, 3.4f);
            foreach (var p in Ring(new Vector3(0, 9.4f, 0), 6.3f, 4)) Lamp(n, p, new Color(0.75f, 0.95f, 0.75f), 8f, 3.4f);
            var fern = new MB { keepFlush = true };
            for (int i = 0; i < 260; i++)
            {
                if (i % 50 == 49) yield return null;
                float a = Rn(r, 0f, 6.28f), y = Rn(r, 1.2f, 9f);
                var d = new Vector3(Mathf.Cos(a), Rn(r, -0.9f, 0.1f), Mathf.Sin(a));
                if (n.Hit(new Vector3(d.x * 6.3f, y, d.z * 6.3f), d, 6f, out var p, out var nn) && nn.y > 0.12f && p.y > 0.8f)
                    Flora.Fern(fern, r, p, (nn + Vector3.up).normalized, 7, Rn(r, 0.4f, 0.85f), Cc("3f7a34"), Cc("8cc84e"), 0.3f);
            }
            PutCells(n, "Ferns", fern, 6f, Flora.Leafy(0.08f, 3f));
            yield return null;
            foreach (float a in new[] { 60f, 150f, 235f, 330f }) Lantern(n, Quaternion.Euler(0, a, 0) * new Vector3(0, 0.05f, 7.7f), 1.5f);
            Lectern(n, "KELP FOREST", Quaternion.Euler(0, -112f, 0) * new Vector3(0, 0, 5.9f));
            yield return null;
            Visitor(n, 8, -5.2f, -3.4f, 56f);
            yield return null;
            Visitor(n, 29, -4.4f, -4.4f, 44f);
            yield return null;
            Visitor(n, 33, 3.4f, -5.4f, -30f);
            yield return null;
            Visitor(n, 47, 2.0f, 6.2f, 196f);
            yield return null;
            Slabs(all, s => linkB.P(s + 1.4f), linkB.Length - 2f, 3.2f, "7f7a74", "989088", r, p => !InDome(p - DomeAt)
                && !InGrotto(p - GrottoAt));
            Lantern(all, linkB.P(7f) + linkB.Side(7f) * 2.1f + Vector3.up * 0.05f, 1.8f);
            Lantern(all, linkB.P(14f) - linkB.Side(14f) * 2.1f + Vector3.up * 0.05f, 1.8f);
            Lantern(all, linkB.P(21f) + linkB.Side(21f) * 2.1f + Vector3.up * 0.05f, 1.8f);
            Gems(all, linkB.P(10.5f) + Vector3.up * 1.8f, linkB.Side(10.5f) - Vector3.up * 0.2f, "2a7cff", "8cc0ff",
                new Color(0.3f, 0.6f, 1f), 10, 0.75f, r, 2.6f);
        }

        // ------------------------------------------------------------------ the grotto with the giant tank
        IEnumerator Grotto()
        {
            var r = new System.Random(8);
            var n = grotto;
            Slabs(n, s => new Vector3(-18f + s, 0, 1.3f), 36f, 15f, "7f7a74", "989088", r, InGrotto);
            yield return null;
            Pane(n, new Vector3(0, 5.2f, GrottoGlass), new Vector2(31f, 12.6f),
                Haze(new Color(0.08f, 0.45f, 0.7f, 0.04f), new Color(0.015f, 0.17f, 0.4f, 0.9f), 0.085f));
            Solid(n, new Vector3(0, 5.2f, GrottoGlass + 0.05f), new Vector3(33f, 13f, 0.4f), 0, false, Glazed);
            yield return null;
            Reef(n, new Vector3(0, 3f, 14.5f), new Vector3(14f, 1.8f, 2.5f), 150, 1.15f, r, Reefy);
            yield return null;
            Reef(n, new Vector3(-6.6f, 5.4f, 17.6f), new Vector3(4.5f, 1f, 1.6f), 34, 1.0f, r, Warm);
            yield return null;
            Reef(n, new Vector3(9f, 5.0f, 19f), new Vector3(3.2f, 1f, 2f), 30, 1.0f, r, Cool);
            yield return null;
            // the whale shark, its neighbours
            Beast(n, SeaGiants.Shark(10.5f, 2), 10.5f, 0.7f, 0.35f, 0f, new Vector3(0, 8.0f, 18.2f), 10.5f, 3.4f, 0.5f, 1.2f, 1.5f, 5f);
            Beast(n, SeaGiants.Manta(4.6f), 4.6f, 0.05f, 0.5f, 0.03f, new Vector3(2f, 9.6f, 17.6f), 9.5f, 3.6f, 0.7f, 3.6f, 1.2f, 20f);
            Beast(n, SeaGiants.Manta(3.4f), 3.4f, 0.05f, 0.5f, 0.035f, new Vector3(-3f, 6.6f, 15.6f), 8f, 2.4f, 0.5f, 5.4f, 1.1f, 20f);
            Beast(n, SeaGiants.Shark(3.8f, 1), 3.8f, 0.3f, 0.8f, 0f, new Vector3(1f, 4.4f, 14.2f), 10f, 1.7f, 0.3f, 0.3f, 1.2f, 8f);
            Beast(n, SeaGiants.Shark(3.0f, 0), 3.0f, 0.26f, 1f, 0f, new Vector3(-1f, 5.6f, 14.4f), 11f, 2.0f, 0.4f, 2.6f, -1.3f, 8f);
            Beast(n, SeaGiants.Turtle(1.7f), 1.7f, 0.02f, 1f, 0.16f, new Vector3(3f, 3.4f, 13.2f), 7f, 1.0f, 0.4f, 4.4f, 0.6f, 14f);
            yield return null;
            Shoal(n, "Blue Tang", 26, 0.6f, new Vector3(3.5f, 4.6f, 14.6f), 6f, 1.8f, new Vector3(2.6f, 0.9f, 1.4f), 0.9f, r);
            yield return null;
            Shoal(n, "Yellow Tang", 20, 0.5f, new Vector3(-5f, 3.0f, 13.2f), 4.5f, 1.1f, new Vector3(2.2f, 0.6f, 1.0f), 0.8f, r);
            yield return null;
            Shoal(n, "Green Chromis", 40, 0.42f, new Vector3(-1f, 8.8f, 14.8f), 9f, 2.2f, new Vector3(3.6f, 0.8f, 1.6f), 1.1f, r);
            yield return null;
            foreach (float x in new[] { -10f, -3.4f, 3.4f, 10f })
            {
                Beam(n, new Vector3(x, 12.2f, 16f), new Vector3(x, 0, 17.0f), new Color(0.72f, 0.92f, 1f), 84f, 20f, 130f,
                    new Vector3(8f, 1f, 7f), true);
                Shaft(n, new Vector3(x - 0.8f, 11f, 16.4f), new Vector3(x + 1.6f, 0.6f, 16.4f), 1.6f, 3.4f, Blue, 0.11f, 9, r);
            }
            Lamp(n, new Vector3(-6f, 6.5f, 12.6f), Blue, 9f, 6f, true);
            Lamp(n, new Vector3(4f, 6.5f, 12.6f), Blue, 9f, 6f, true);
            foreach (float x in new[] { -8f, 0f, 8f }) Lamp(n, new Vector3(x, 4.5f, 6f), new Color(0.12f, 0.45f, 0.95f), 13f, 11f);

            // daylight through the hole in the roof, the water that comes in with it
            const float Px = -12.2f, Pz = -5.4f;
            Beam(n, new Vector3(-11.4f, 24f, -6.1f), new Vector3(-10.0f, 0, -4.2f), Day, 26f, 33f, 400f);
            Lamp(n, new Vector3(-10.9f, 15.5f, -5.9f), Day, 8f, 5f);
            Lamp(n, new Vector3(-11.8f, 9.4f, -4.4f), new Color(0.75f, 0.9f, 1f), 6f, 5f);
            Lamp(n, new Vector3(-10.4f, 3.0f, -3.6f), Day, 7f, 4f);
            Shaft(n, new Vector3(-11f, 16f, -5.8f), new Vector3(-9.6f, 0.2f, -4.2f), 1.5f, 2.7f, Day, 0.17f, 16, r);
            yield return null;
            var fall = new MB { keepFlush = true };
            for (int i = 0; i < 48; i++)
            {
                float x = Px + 0.3f + Rn(r, -1.7f, 1.7f), z = Pz - 0.5f + Rn(r, -0.6f, 0.6f), w = Rn(r, 0.04f, 0.12f), top = 17.5f;
                if (n.Hit(new Vector3(x, 4f, z), Vector3.up, 15f, out var roof, out _)) top = roof.y;
                var p = new List<Vector3> { new Vector3(x, top + 2.2f, z) };
                var q = new List<float> { w * 0.7f };
                float sway = Rn(r, 0f, 6.28f);
                for (int k = 0; k <= 10; k++)
                {
                    float t = k / 10f;
                    p.Add(new Vector3(x + Mathf.Sin(sway + t * 7f) * 0.06f, Mathf.Lerp(top - 0.6f, 0.1f, t * t * 0.6f + t * 0.4f), z + t
                        * 0.35f));
                    q.Add(w * Mathf.Lerp(0.95f, 1.35f, t) * (0.85f + 0.3f * Mathf.PerlinNoise(t * 5f, i * 1.7f)));
                }
                fall.Tube(p, q, 6, i % 4 == 0 ? Cc("e2f4fc") : i % 4 == 1 ? Cc("b4e0f4") : i % 4 == 2 ? Cc("8accea") : Cc("6cb8de"));
            }
            yield return null;
            for (int i = 0; i < 26; i++)
                fall.Sphere(new Vector3(Px - 0.4f + Rn(r, -1.6f, 1.6f), Rn(r, 0.05f, 0.35f), Pz - 0.2f + Rn(r, -0.8f, 0.8f)),
                    Rn(r, 0.08f, 0.2f), Cc("d8eef6"), 6, 8);
            fall.Disc(new Vector3(Px, 0.03f, Pz), 3.5f, 32, Vector3.up, Cc("3aa6c4"));
            Put(n, "Fall", fall, default, 0, null, false);
            yield return null;
            var rim = new MB { keepFlush = true };
            for (int i = 0; i < 26; i++)
            {
                float a = i * Mathf.PI * 2f / 26f;
                rim.Push(new Vector3(Px + Mathf.Cos(a) * 3.75f, 0.1f, Pz + Mathf.Sin(a) * 3.6f), Quaternion.Euler(0, Rn(r, 0, 360f), 0));
                PropArt.Rock(rim, new Vector3(0, -0.15f, 0), new Vector3(Rn(r, 0.7f, 1.1f), Rn(r, 0.45f, 0.8f), Rn(r, 0.6f, 0.9f)),
                    Cc("8c8478"), Cc("6a655e"), r, 0.12f);
                rim.Pop();
            }
            Put(n, "Rim", rim, default, 0, RockMat(1.15f), false);
            Fence(n, true, Ring(new Vector3(Px, 0, Pz), 4.1f, 16));
            life.Sound(Sfx.Source(10, n.t, new Vector3(Px, 1.5f, Pz), 4f, 30f), 0.5f);
            var fern = new MB { keepFlush = true };
            for (int i = 0; i < 90; i++)
            {
                if (i % 30 == 29) yield return null;
                var o = new Vector3(Px + Rn(r, -6f, 7f), 3.5f, Pz + Rn(r, -6f, 7f));
                if (new Vector2(o.x - Px, o.z - Pz).magnitude < 3.4f) continue;
                if (n.Hit(o, Vector3.down, 6f, out var p, out var nn) && nn.y > 0.3f
                    && (p.y > 0.4f || new Vector2(p.x - Px, p.z - Pz).magnitude < 4.6f))
                    Flora.Fern(fern, r, p, nn, 8, Rn(r, 0.45f, 0.95f), Cc("3f7a34"), Cc("8cc84e"), 0.3f);
            }
            PutCells(n, "Ferns", fern, 6f, Flora.Leafy(0.08f, 3f));

            yield return null;
            foreach (var (x, z, k) in new[] { (-7.6f, 7.4f, 2.0f), (13.4f, 4.4f, 2.2f), (-5.6f, -6.0f, 2.2f), (3.6f, -5.6f, 2.2f),
                (12.4f, -5.8f, 2.2f), (15.6f, 1.6f, 1.8f) })
                Lantern(n, new Vector3(x, 0.05f, z), k);
            Rail(n, 1.0f, new Vector3(-13.4f, 0.05f, 6.6f), new Vector3(-10.6f, 0.05f, 7.6f), new Vector3(-7.2f, 0.05f, 8.2f),
                new Vector3(-3.6f, 0.05f, 8.35f), new Vector3(0f, 0.05f, 8.35f),
                new Vector3(3.6f, 0.05f, 8.3f), new Vector3(7.2f, 0.05f, 8.2f), new Vector3(10.6f, 0.05f, 7.6f),
                    new Vector3(13.4f, 0.05f, 6.4f));
            Lectern(n, "THE BIG BLUE", new Vector3(-1.8f, 0, 7.8f));
            yield return null;
            // benches of hewn stone, two rows
            foreach (var (x, z) in new[] { (-5.4f, 1.0f), (0.6f, 1.0f), (6.6f, 1.0f), (-2.4f, -1.8f), (3.6f, -1.8f), (9.4f, -1.8f) })
            {
                var b = new MB { keepFlush = true };
                b.RoundBox(new Vector3(0, 0.44f, 0), new Vector3(2.8f, 0.16f, 0.62f), 0.06f, Cc("a39a8c"), 2);
                foreach (float s in new[] { -1f, 1f }) b.RoundBox(new Vector3(s * 0.95f, 0.2f, 0), new Vector3(0.4f, 0.42f, 0.5f), 0.07f,
                    Cc("857d72"), 2);
                Put(n, "Bench", b, new Vector3(x, 0.06f, z), Rn(r, -4f, 4f), RockMat(1.15f), false);
                Solid(n, new Vector3(x, 0.3f, z), new Vector3(2.8f, 0.5f, 0.6f));
            }
            int id = 1;
            foreach (var (x, z, yaw) in new[] { (-6.4f, 7.2f, 14f), (-5.3f, 7.4f, -6f), (-3.4f, 7.5f, 8f), (1.0f, 7.4f, 5f),
                (2.6f, 7.5f, -8f),
                (3.6f, 7.2f, 0f), (7.9f, 7.1f, -20f), (8.9f, 7.2f, -30f), (-8.6f, 4.2f, 24f) })
            {
                yield return null;
                Visitor(n, id++ * 2, x, z, yaw);
            }
            // on the steps, with the best view
            foreach (var (x, y, z, yaw) in new[] { (1.2f, 0.52f, -7.0f, -4f), (2.3f, 0.52f, -7.1f, 6f),
                (6.4f, 1.02f, -8.6f, -14f) })
            {
                yield return null;
                Visitor(n, id++ * 2, x, z, yaw, y);
            }
            yield return null;
            Stroller(n, 71, 1.05f, 0.4f, GrottoAt + new Vector3(-7f, 0.07f, 2.4f), GrottoAt + new Vector3(0f, 0.07f, 3.2f), GrottoAt
                + new Vector3(8f, 0.07f, 3.0f), GrottoAt + new Vector3(13f, 0.07f, 0.6f));
        }

        // ------------------------------------------------------------------ through the tank, under glass between ribs of rock
        IEnumerator Tunnel()
        {
            var r = new System.Random(12);
            var n = all;
            var w = tunnel;
            Slabs(n, s => w.P(s + 0.8f), w.Length - 1f, 3.4f, "7f8488", "98a0a4", r, p => !InHall(p) && !InGrotto(p - GrottoAt));
            yield return null;
            var haze = Haze(new Color(0.05f, 0.5f, 0.78f, 0.03f), new Color(0.0f, 0.2f, 0.5f, 0.9f), 0.062f);
            float s0 = tunnelIn - 1.5f, s1 = tunnelOut + 1.5f;
            Curved(n, 20, 64, (float u, float v, bool water, out Vector3 nn) =>
            {
                float s = Mathf.Lerp(s0, s1, v), a = Mathf.Lerp(-0.13f, Mathf.PI + 0.13f, u);
                Vector3 side = w.Side(s), d = side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                nn = -side * Mathf.Cos(a) - Vector3.up * Mathf.Abs(Mathf.Sin(a));
                return w.P(s) + Vector3.up * Sill + d * (VaultR + (water ? 0.09f : 0.03f));
            }, haze, true);
            bool Clear(Vector3 p) => Vault(p) > 0.5f;
            yield return null;
            Reef(n, SharkAt + new Vector3(0, 4.4f, 0), new Vector3(11f, 3.2f, 15f), 420, 1.05f, r, Reefy, Clear);
            yield return null;
            Reef(n, SharkAt + new Vector3(0, 4.4f, 0), new Vector3(11f, 3.2f, 15f), 160, 1.0f, r, Warm, Clear);
            yield return null;
            Vector3 At(float x, float y, float z) => SharkAt + new Vector3(x, y, z);
            Beast(n, SeaGiants.Shark(5.0f, 0), 5.0f, 0.42f, 0.8f, 0f, At(0, 5.0f, 1f), 7.6f, 11f, 0.7f, 0.4f, 1.5f, 10f);
            Beast(n, SeaGiants.Shark(4.0f, 1), 4.0f, 0.32f, 0.8f, 0f, At(-0.5f, 4.6f, 3f), 6.0f, 8.4f, 0.5f, 2.4f, -1.4f, 10f);
            Beast(n, SeaGiants.Shark(3.6f, 0), 3.6f, 0.3f, 1f, 0f, At(1f, 6.4f, -3f), 8.2f, 9f, 0.6f, 4.1f, 1.6f, 10f);
            Beast(n, SeaGiants.Shark(3.2f, 0), 3.2f, 0.28f, 1f, 0f, At(0f, 4.4f, 0f), 9.0f, 12.4f, 0.4f, 5.3f, 1.3f, 10f);
            Beast(n, SeaGiants.Manta(4.2f), 4.2f, 0.05f, 0.5f, 0.03f, At(0, 8.0f, 0), 6.4f, 9.6f, 0.8f, 1.6f, 1.3f, 20f);
            Beast(n, SeaGiants.Turtle(1.7f), 1.7f, 0.02f, 1f, 0.16f, At(0.5f, 4.5f, -2f), 5.2f, 7f, 0.5f, 3.2f, 0.8f, 14f);
            Beast(n, SeaGiants.Turtle(1.3f), 1.3f, 0.02f, 1.1f, 0.14f, At(-1f, 5.4f, 6f), 4.6f, 5f, 0.4f, 0.9f, -0.7f, 14f);
            yield return null;
            Shoal(n, "Yellow Tang", 24, 0.46f, At(-6f, 4.8f, 2f), 3.2f, 6f, new Vector3(2.2f, 0.8f, 1.6f), 0.9f, r);
            yield return null;
            Shoal(n, "Blue Tang", 26, 0.5f, At(5.6f, 4.9f, 2f), 3.2f, 7f, new Vector3(2.4f, 0.8f, 1.6f), 1.0f, r);
            yield return null;
            Shoal(n, "Green Chromis", 40, 0.4f, At(0f, 6.6f, 0f), 6f, 9f, new Vector3(3.6f, 0.9f, 2.4f), 1.2f, r);
            yield return null;
            var blue = new Color(0.62f, 0.88f, 1f);
            foreach (var (x, z) in new[] { (-6.5f, -11f), (3.5f, -10f), (-6f, -2f), (5f, -1f), (-6f, 7f), (4.5f, 8f), (0f, 13f) })
            {
                Beam(n, At(x, 11.9f, z), At(x, 0, z + 0.6f), new Color(0.84f, 0.95f, 1f), 98f, 19f, 108f, new Vector3(6f, 1f, 6f), true);
                Shaft(n, At(x - 0.8f, 11.5f, z + 1.4f), At(x + 1.2f, 1f, z + 1.4f), 1.5f, 3f, blue, 0.1f, 8, r);
            }
            for (float s = tunnelIn + 2f; s < tunnelOut; s += 6f) Lamp(n, w.P(s) + Vector3.up * 2.4f, new Color(0.42f, 0.74f, 1f), 6.5f,
                2.6f);
            foreach (var (x, z) in new[] { (-7f, 0f), (6f, 4f), (7f, -8f), (-5f, 11f) }) Lamp(n, At(x, 4.6f, z), new Color(0.8f, 0.94f, 1f),
                8f, 6f, true);
            bool lit = false;
            for (float s = 3.6f; s < w.Length - 5f; s += 3.7f)
            {
                if (s > tunnelIn - 1.6f && s < tunnelOut + 1.6f) continue;
                Lantern(n, w.P(s) + w.Side(s) * ((lit = !lit) ? 1.72f : -1.72f) + Vector3.up * 0.05f, 1.9f);
            }
            yield return null;
            // the seams of the glass, and little lights along both edges of the path
            MB strip = new MB { keepFlush = true }, dots = new MB { keepFlush = true };
            for (float s = tunnelIn + 1.7f; s < tunnelOut - 1f; s += 2.05f)
            {
                bool rock = false;
                foreach (float at in ribs) rock |= Mathf.Abs(at - s) < 0.7f;
                if (rock) continue;
                var l = new List<Vector3>();
                var q = new List<float>();
                Vector3 c = w.P(s) + Vector3.up * Sill, side = w.Side(s);
                for (int i = 0; i <= 22; i++)
                {
                    float a = Mathf.Lerp(-0.1f, Mathf.PI + 0.1f, i / 22f);
                    l.Add(c + (side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * (VaultR - 0.02f));
                    q.Add(0.034f);
                }
                strip.Tube(l, q, 6, Cc("8fb4c4"));
            }
            for (float s = tunnelIn - 2f; s < tunnelOut + 2f; s += 1.1f)
                foreach (float k in new[] { -1f, 1f }) dots.Sphere(w.P(s) + w.Side(s) * (k * 1.86f) + Vector3.up * 0.14f,
                    new Vector3(0.06f, 0.045f, 0.06f), Gl("ffb45a"), 6, 8);
            Put(n, "Strip", strip, default, 0, null, false);
            Put(n, "Dots", dots, default, 0, Soft(1.05f), false);
            yield return null;
            foreach (float k in new[] { -1f, 1f })
            {
                var l = new List<Vector3>();
                for (float s = tunnelIn - 1.5f; s < tunnelOut + 1.5f; s += 1.2f) l.Add(w.P(s) + w.Side(s) * (k * 2.12f));
                Fence(n, false, l.ToArray());
            }
            foreach (var (k, x, turn, look) in new[] { (0.16f, 1.2f, 60f, 5), (0.3f, -1.1f, -70f, 8), (0.34f, -1.2f, -50f, 12),
                (0.52f, 1.2f, 40f, 19), (0.72f, -1.1f, -90f, 26), (0.86f, 1.2f, 80f, 37) })
            {
                float s = Mathf.Lerp(tunnelIn, tunnelOut, k);
                var p = w.P(s) + w.Side(s) * x;
                yield return null;
                Visitor(n, look, p.x, p.z, Quaternion.LookRotation(w.T(s)).eulerAngles.y + turn);
            }
        }
    }
}
