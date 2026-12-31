using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Round the houses: lawns, trees, house fronts, yards, the loading zone, street lamps.</summary>
    public static partial class Locations
    {
        /// <param name="hole">root-local x/z rect left open in the lawn (a sunken pond goes there).</param>
        static void Outside(Transform root, Vector3 center, Vector2 size, Color grassA, Color grassB, System.Random rng, bool trees = true,
            bool night = false, Rect? hole = null)
        {
            var mb = new MB();
            var pieces = new List<Bounds>();
            if (hole == null) pieces.Add(new Bounds(center + new Vector3(0, -0.06f, 0), new Vector3(size.x, 0.1f, size.y)));
            else
            {
                var h = hole.Value;
                float x0 = center.x - size.x * 0.5f, x1 = center.x + size.x * 0.5f, z0 = center.z - size.y * 0.5f,
                    z1 = center.z + size.y * 0.5f;
                void Piece(float ax, float bx, float az, float bz)
                {
                    if (bx - ax > 0.001f && bz - az > 0.001f)
                        pieces.Add(new Bounds(new Vector3((ax + bx) * 0.5f, -0.06f, (az + bz) * 0.5f),
                            new Vector3(bx - ax, 0.1f, bz - az)));
                }
                Piece(x0, x1, h.yMax, z1);
                Piece(x0, x1, z0, h.yMin);
                Piece(x0, h.xMin, h.yMin, h.yMax);
                Piece(h.xMax, x1, h.yMin, h.yMax);
            }
            if (lotClip.HasValue)
                for (int i = pieces.Count - 1; i >= 0; i--)
                {
                    var pc = pieces[i];
                    var cr = ClipLot(Rect.MinMaxRect(pc.min.x, pc.min.z, pc.max.x, pc.max.z));
                    if (cr.width < 0.01f || cr.height < 0.01f) { pieces.RemoveAt(i); continue; }
                    pieces[i] = new Bounds(new Vector3(cr.center.x, pc.center.y, cr.center.y), new Vector3(cr.width, pc.size.y, cr.height));
                }
            foreach (var pc in pieces) mb.Box(pc.center, pc.size, new Color32(255, 255, 255, 255));
            var g = Mats.MakeObj("Ground", mb.ToMesh("ground"), Mats.Behind(GrassMat(grassA, grassB), 24), root);
            foreach (var pc in pieces)
            {
                var bc = g.AddComponent<BoxCollider>();
                bc.center = pc.center;
                bc.size = pc.size;
            }
            // road (in town the town's street runs past instead)
            if (!lotClip.HasValue)
            {
                var road = new MB();
                road.Box(center + new Vector3(0, -0.005f, size.y * 0.5f - 3f), new Vector3(size.x, 0.01f, 5f), C("5a5a64"));
                for (float x = -size.x * 0.5f + 1; x < size.x * 0.5f; x += 3f)
                    road.Box(center + new Vector3(x, 0.001f, size.y * 0.5f - 3f), new Vector3(1.4f, 0.01f, 0.15f), C("f0f0e0"));
                EnvArt.Obj("Road", road, root, Vector3.zero, 0, false);
            }
            if (trees)
            {
                for (int i = 0; i < 14; i++)
                {
                    float x = center.x + ((float)rng.NextDouble() - 0.5f) * size.x;
                    float z = center.z + ((float)rng.NextDouble() - 0.5f) * size.y;
                    if (Mathf.Abs(x - center.x) < size.x * 0.32f && Mathf.Abs(z - center.z) < size.y * 0.32f) continue;
                    if (InsideRoom(x, z)) continue;
                    if (z > center.z + size.y * 0.5f - 6f) continue;
                    if (!TreeOk(x, z)) { rng.NextDouble(); continue; }
                    TreeObj(root, Tree(rng, night), new Vector3(x, 0, z), (float)rng.NextDouble() * 360);
                }
            }
        }

        static Material GrassMat(Color grassA, Color grassB)
        {
            if (lotClip.HasValue) { grassA = H("6fc05a"); grassB = H("58a848"); } // on a town lot: the same lawn as all round it
            var tex = Tex.Noisy(grassA, grassB, 6f, 11, "grass" + ColorUtility.ToHtmlStringRGB(grassA));
            var m = Mats.Toon(Color.white, tex, false, 0.1f, 0.02f, "grass" + ColorUtility.ToHtmlStringRGB(grassA));
            m.SetTextureScale(Mats._BaseMap, new Vector2(0.5f, 0.5f));
            lawns.Add(m);
            return m;
        }

        static readonly HashSet<Material> lawns = new HashSet<Material>();

        /// <summary>Does something grow on this ground: 1 a lawn, 2 wild land, 3 the far hills (nothing), 0 it isn't ground at
        /// all.</summary>
        public static int LawnKind(Material m) => m == landTex ? 2 : m == landFlat ? 3 : m == landMown || lawns.Contains(m) ? 1 : 0;

        /// <summary>Extra lawn (with a collider) around the lot so the world doesn't end behind the house.</summary>
        static void Ground(Transform root, Rect r, Color grassA, Color grassB)
        {
            r = ClipLot(r);
            if (r.width < 0.05f || r.height < 0.05f) return;
            var mb = new MB();
            mb.Box(new Vector3(r.center.x, -0.06f, r.center.y), new Vector3(r.width, 0.1f, r.height), new Color32(255, 255, 255, 255));
            var g = Mats.MakeObj("GroundX", mb.ToMesh("groundx"), Mats.Behind(GrassMat(grassA, grassB), 24), root);
            g.AddComponent<BoxCollider>();
        }

        /// <summary>A tree in a yard or along a street: a Pandazole broadleaf or pine where the pack is imported,
        /// else a procedural one. Takes exactly one number from `rng` either way (same layout on every peer).</summary>
        public static MB Tree(System.Random rng, bool dark = false)
        {
            var r = new System.Random(rng.Next());
            var pk = NatureArt.Tree(r.NextDouble() < 0.22 ? NatureArt.Kind.Pine : NatureArt.Kind.Round, r, dark, 0.78f);
            if (pk != null) return pk;
            rng = r;
            var mb = new MB();
            float h = 2.2f + (float)rng.NextDouble() * 1.6f;
            mb.Cylinder(Vector3.zero, h * 0.55f, 0.16f, 0.11f, 8, C("7a5234"));
            Color32 leaf = dark ? C("2e5a48") : (rng.NextDouble() < 0.5 ? C("5fb84a") : C("7ac850"));
            mb.Sphere(new Vector3(0, h * 0.62f, 0), new Vector3(1.1f, 0.9f, 1.1f) * (0.8f + (float)rng.NextDouble() * 0.3f), leaf, 7, 10);
            mb.Sphere(new Vector3(0.35f, h * 0.82f, 0.1f), new Vector3(0.7f, 0.6f, 0.7f), Mats.Shade(leaf, 1.12f), 6, 9);
            mb.Sphere(new Vector3(-0.3f, h * 0.75f, -0.2f), new Vector3(0.6f, 0.55f, 0.6f), Mats.Shade(leaf, 0.92f), 6, 9);
            return mb;
        }

        /// <summary>A tree as its own object with a trunk collider (the crown doesn't block anyone).</summary>
        static GameObject TreeObj(Transform root, MB mb, Vector3 pos, float yaw, string name = "Tree")
        {
            var go = EnvArt.Obj(name, mb, root, pos, yaw, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1f, 0);
            bc.size = new Vector3(0.4f, 2f, 0.4f);
            return go;
        }

        /// <summary>Lawn grass that is always there, clumps from the nature pack (without it the <see cref="Meadow"/> round the player
        /// does it all).
        /// One number from `rng` either way.</summary>
        static void Tufts(Transform root, string name, System.Random rng, Rect area, int count, Color32 tb, Color32 tt,
            System.Func<float, float, bool> ok)
        {
            var r = new System.Random(rng.Next());
            var pk = NatureArt.Lawn(r, area, count / 3, ok);
            if (pk != null) Mats.MakeObj(name, pk.ToMesh(name), Mats.Vertex, root, false);
        }

        public static MB TrashBin(Color32 c)
        {
            var mb = new MB();
            mb.Cylinder(Vector3.zero, 0.7f, 0.24f, 0.28f, 14, c);
            mb.Cylinder(new Vector3(0, 0.7f, 0), 0.06f, 0.3f, 0.3f, 14, Mats.Shade(c, 0.8f));
            mb.Torus(new Vector3(0, 0.82f, 0), 0.08f, 0.015f, 10, 5, Mats.Shade(c, 0.7f), 0.5f);
            return mb;
        }

        /// <summary>Finds a flat, free patch beside the path in front of the client's door and paints a loading zone
        /// on it (yellow border, corner chevrons, hatching, LOADING ZONE). Every peer finds the same spot: it runs on
        /// the freshly built, identical level geometry before any prop exists.</summary>
        static void LoadingZone(Transform root, LocInfo info, Rect? lot)
        {
            if (info.hasLoadZone) // the place has chosen its own
            {
                LoadPad(root, info.loadZone, info.loadZoneYaw, new Vector2(1.35f, 0.95f));
                return;
            }
            Physics.SyncTransforms();
            var door = info.spawns[0];
            door.y = 0;
            var inward = Quaternion.Euler(0, info.spawnYaw, 0) * Vector3.forward;
            var outward = -inward;
            var right = new Vector3(outward.z, 0, -outward.x);
            // prefer the side the van is on (shorter walk with the boxes)
            var toVan = info.van - door;
            toVan.y = 0;
            float vanSide = Vector3.Dot(toVan, right) >= 0 ? 1f : -1f;
            var half = new Vector3(1.35f, 0.45f, 0.95f);
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(0, yaw + root.eulerAngles.y, 0);
            float[] outD = { 2.8f, 3.8f, 2.0f, 4.8f, 6.0f };
            float[] sideD = { 2.6f, -2.6f, 3.6f, -3.6f, 1.9f, -1.9f, 4.8f, -4.8f };
            foreach (var d in outD)
                foreach (var so in sideD)
                {
                    var c = door + outward * d + right * (so * vanSide);
                    if (lot.HasValue
                        && !(c.x > lot.Value.xMin + 1.6f && c.x < lot.Value.xMax - 1.6f && c.z > lot.Value.yMin + 1.6f
                            && c.z < lot.Value.yMax - 1.6f))
                        continue;
                    var wc = root.TransformPoint(c);
                    if (!Physics.Raycast(wc + Vector3.up * 1.2f, Vector3.down, out var g0, 2.5f, Layers.World,
                        QueryTriggerInteraction.Ignore))
                        continue;
                    float gy = g0.point.y;
                    if (Mathf.Abs(gy - root.position.y) > 0.4f) continue;
                    if (Physics.CheckBox(new Vector3(wc.x, gy + 0.75f, wc.z), half, rot,
                        Layers.M(Layers.Default, Layers.Glass, Layers.Interact, Layers.PlayerBlock), QueryTriggerInteraction.Ignore))
                        continue;
                    bool ok = true;
                    foreach (var cx in new[] { -1f, 0f, 1f })
                        foreach (var cz in new[] { -1f, 1f })
                        {
                            var cp = new Vector3(wc.x, 0, wc.z) + rot * new Vector3(cx * half.x, 0, cz * half.z);
                            if (!Physics.Raycast(new Vector3(cp.x, gy + 1.2f, cp.z), Vector3.down, out var g, 2f, Layers.World,
                                QueryTriggerInteraction.Ignore) || Mathf.Abs(g.point.y - gy) > 0.08f)
                                ok = false;
                            var lc = root.InverseTransformPoint(cp);
                            foreach (var rr in roomRects)
                                if (lc.x > rr.xMin + 1.6f && lc.x < rr.xMax - 1.6f && lc.z > rr.yMin + 1.6f && lc.z < rr.yMax - 1.6f)
                                    ok = false; // indoors
                        }
                    if (!ok || OverVan(info, c, yaw, half)) continue;
                    c.y = gy - root.position.y;
                    info.hasLoadZone = true;
                    info.loadZone = c;
                    info.loadZoneYaw = yaw;
                    LoadPad(root, c, yaw, new Vector2(half.x, half.z));
                    return;
                }
        }

        /// <summary>True when the zone would overlap the van's parking box (the driven van is not built yet when the
        /// level is, so the physics test above can't see it).</summary>
        static bool OverVan(LocInfo info, Vector3 c, float yaw, Vector3 half)
        {
            var toVan = Quaternion.Inverse(Quaternion.Euler(0, info.vanYaw, 0));
            var zr = Quaternion.Euler(0, yaw, 0);
            for (int ix = -2; ix <= 2; ix++)
                for (int iz = -1; iz <= 1; iz++)
                {
                    var p = toVan * (c + zr * new Vector3(ix * half.x * 0.5f, 0, iz * half.z) - info.van);
                    if (Mathf.Abs(p.x) < 1.5f && Mathf.Abs(p.z) < 3.1f) return true;
                }
            var fromZone = Quaternion.Inverse(zr);
            foreach (var cx in new[] { -1.5f, 1.5f })
                foreach (var cz in new[] { -3.1f, 0f, 3.1f })
                {
                    var p = fromZone * (info.van + Quaternion.Euler(0, info.vanYaw, 0) * new Vector3(cx, 0, cz) - c);
                    if (Mathf.Abs(p.x) < half.x && Mathf.Abs(p.z) < half.z) return true;
                }
            return false;
        }

        static void LoadPad(Transform root, Vector3 c, float yaw, Vector2 half)
        {
            var mb = new MB();
            Color32 yel = C("ffc82e"), dark = C("2c2f38");
            const float lw = 0.09f, y = 0.026f, th = 0.012f; // (on a driveway, too)
            // a dark painted bed, the yellow border, then diagonal hatching across it
            mb.Box(new Vector3(0, y - 0.004f, 0), new Vector3(half.x * 2f, th, half.y * 2f), dark);
            mb.Box(new Vector3(0, y, half.y - lw * 0.5f), new Vector3(half.x * 2f, th, lw), yel);
            mb.Box(new Vector3(0, y, -half.y + lw * 0.5f), new Vector3(half.x * 2f, th, lw), yel);
            mb.Box(new Vector3(half.x - lw * 0.5f, y, 0), new Vector3(lw, th, half.y * 2f), yel);
            mb.Box(new Vector3(-half.x + lw * 0.5f, y, 0), new Vector3(lw, th, half.y * 2f), yel);
            float inX = half.x - lw * 1.6f, inZ = half.y - lw * 1.6f;
            for (float x = -inX - inZ * 2f; x < inX + inZ * 2f; x += 0.42f)
            {
                // a 45° stripe from (x, -inZ) to (x + 2 inZ, inZ), clipped to the bed in x
                float x0 = x, z0 = -inZ, x1 = x + 2f * inZ, z1 = inZ;
                if (x0 < -inX) { z0 += (-inX - x0) * (z1 - z0) / (x1 - x0); x0 = -inX; }
                if (x1 > inX) { z1 -= (x1 - inX) * (z1 - z0) / (x1 - x); x1 = inX; }
                if (x1 - x0 < 0.05f) continue;
                var mid = new Vector3((x0 + x1) * 0.5f, y + 0.001f, (z0 + z1) * 0.5f);
                float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
                float ang = Mathf.Atan2(x1 - x0, z1 - z0) * Mathf.Rad2Deg;
                mb.Push(Matrix4x4.TRS(mid, Quaternion.Euler(0, ang, 0), Vector3.one));
                mb.Box(Vector3.zero, new Vector3(0.07f, th, len), Mats.Shade(yel, 0.86f));
                mb.Pop();
            }
            var go = EnvArt.Obj("LoadingZone", mb, root, c, yaw, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the words along the edge nearest the house, read by someone walking out of the door
            var lbl = Label(root, "LOADING ZONE", c + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.03f, -half.y - 0.22f), yaw, 0.2f,
                H("ffc82e"));
            lbl.transform.localRotation = Quaternion.Euler(90, yaw, 0);
        }

        static void Spawns(LocInfo info, Vector3 at, float yaw)
        {
            info.spawnYaw = yaw;
            var right = Quaternion.Euler(0, yaw + 90, 0) * Vector3.forward;
            // host stands at the centre (in front of the door), others fan out beside them
            float[] side = { 0f, 0.9f, -0.9f, 1.8f };
            for (int i = 0; i < 4; i++) info.spawns[i] = at + right * side[i];
        }

        /// <param name="doorX">x of the front door (the wall-0 opening offset; rooms are centred on x = 0).</param>
        static void HouseFront(Transform root, LocInfo info, System.Random rng, float roomD, Color grassA, Color grassB, bool night = false,
            float doorX = 0, int yard = 0)
        {
            var hmin = lastMin;
            var hmax = lastMax;
            if (Scenic) night = false;
            if (nightMode)
            {
                night = true;
                grassA = H("2e5040");
                grassB = H("264636");
            }
            Outside(root, new Vector3(0, 0, roomD * 0.5f + 6f), new Vector2(46, 18 + roomD), grassA, grassB, rng, true, night);
            float vanX = doorX > 1.5f ? doorX - 4.6f : -3.2f;
            info.van = new Vector3(vanX, 0, roomD * 0.5f + 5.5f);
            info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            // the crew arrives on the path in front of the door, looking straight at it
            Spawns(info, new Vector3(doorX, 0.05f, roomD * 0.5f + 2.6f), 180);
            // trash next to the van: dump junk on the way out
            info.trashPos = new Vector3(vanX - 2.6f, 0, roomD * 0.5f + 3.6f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            float lawnZ0 = roomD * 0.5f + 6f - (9f + roomD * 0.5f), lawnZ1 = roomD * 0.5f + 6f + (9f + roomD * 0.5f);
            Yard(root, info, rng, hmin, hmax, Rect.MinMaxRect(-23, lawnZ0, 23, lawnZ1), roomD + 12f, grassA, grassB, night, doorX, yard);
        }

        /// <summary>Kerb appeal: sidewalks, a path, a driveway, hedges, street lights and the neighbours across the road.</summary>
        /// <param name="yard">0 residential, 1 commercial, 2 rural, 3 coastal (the sea across the road)</param>
        static void Yard(Transform root, LocInfo info, System.Random rng, Vector3 hmin, Vector3 hmax, Rect lawn, float roadZ, Color grassA,
            Color grassB, bool night, float doorX, int yard)
        {
            var r = new System.Random(rng.Next());
            const float L = 40f;
            bool tm = lotClip.HasValue; // on a town lot: the town's street, sidewalks and neighbours are already there
            float front = hmax.z + 0.16f, walk0 = tm ? roadZ - RoadNet.Clear : roadZ - 4.3f, far1 = roadZ + 4.3f, back = hmin.z - 14f;
            info.driveArea = Rect.MinMaxRect(-L + 2f, back + 2f, L - 2f, roadZ + 3.2f);
            float farEnd = yard == 3 ? far1 + 0.4f : roadZ + 30f;
            // the world goes on past the lot: lawn either side, behind the house and across the road
            Ground(root, Rect.MinMaxRect(-L, back, lawn.xMin, lawn.yMax), grassA, grassB);
            Ground(root, Rect.MinMaxRect(lawn.xMax, back, L, lawn.yMax), grassA, grassB);
            Ground(root, Rect.MinMaxRect(lawn.xMin, back, lawn.xMax, lawn.yMin), grassA, grassB);
            Ground(root, Rect.MinMaxRect(-L, lawn.yMax, L, farEnd), grassA, grassB);
            var mb = new MB();
            Color32 conc = C("c9c5bd"), joint = C("a9a59d"), curb = C("dedad2"), pave = C("d2cab8");
            if (!tm) foreach (var x0 in new[] { -L, lawn.xMax })
            {
                float x1 = x0 < 0 ? lawn.xMin : L;
                mb.Box(new Vector3((x0 + x1) * 0.5f, -0.005f, roadZ), new Vector3(x1 - x0, 0.01f, 5f), C("5a5a64"));
                for (float x = x0 + 1f; x < x1 - 0.7f; x += 3f)
                    mb.Box(new Vector3(x, 0.001f, roadZ), new Vector3(1.4f, 0.01f, 0.15f), C("f0f0e0"));
            }
            if (!tm) foreach (var sg in new[] { -1f, 1f })
            {
                float zc = roadZ + sg * 3.46f, zk = roadZ + sg * 2.55f;
                mb.Box(new Vector3(0, 0.012f, zc), new Vector3(2 * L, 0.045f, 1.68f), conc);
                for (float x = -L + 0.8f; x < L; x += 1.6f) mb.Box(new Vector3(x, 0.036f, zc), new Vector3(0.025f, 0.004f, 1.68f), joint);
                mb.Box(new Vector3(0, 0.025f, zk), new Vector3(2 * L, 0.09f, 0.14f), curb);
            }
            // driveway under the van and trailer, out to the road
            float vx = info.van.x, vz = info.van.z, d0 = vx - 1.4f, d1 = vx + 1.4f, padX = vx + 2.7f;
            Color32 slab = C("b8b4ac");
            if (tm)
            {
                // (ahead of the van and round to its left, or beside the path where that is in the way)
                SiteDrive(siteNow, out float dx, out float half);
                d0 = dx - half;
                d1 = padX = dx + half;
                if (doorX < d0 + 0.8f) d0 = Mathf.Max(d0, doorX + 0.7f);
                // the inside of the bend
                float cz = vz + 1.5f, cut = Mathf.Min(1.6f, walk0 - cz - 0.4f);
                if (cut > 0.3f)
                    mb.QuadFace(new Vector3(d0 + 0.01f, 0.019f, cz - 0.01f), new Vector3(d0 - cut, 0.019f, cz - 0.01f),
                        new Vector3(d0 - cut * 0.35f, 0.019f, cz + cut * 0.35f), new Vector3(d0 + 0.01f, 0.019f, cz + cut), slab);
            }
            mb.Box(new Vector3((vx - 7.5f + padX) * 0.5f, 0.004f, vz), new Vector3(padX - vx + 7.5f, 0.03f, 3.0f), slab);
            if (walk0 - vz - 1.5f > 0.1f)
                mb.Box(new Vector3((d0 + d1) * 0.5f, 0.004f, (vz + 1.5f + walk0) * 0.5f),
                    new Vector3(d1 - d0, 0.03f, walk0 - vz - 1.5f), slab);
            for (float x = vx - 7.3f; x < padX - 0.1f; x += 2.0f)
                mb.Box(new Vector3(x, 0.02f, vz), new Vector3(0.025f, 0.004f, 3.0f), joint);
            if (tm) for (float z = vz + 1.5f; z < walk0 - 0.6f; z += 2f)
                mb.Box(new Vector3((d0 + d1) * 0.5f, 0.02f, z), new Vector3(d1 - d0, 0.004f, 0.025f), joint);
            // stepping-stone path from the door to the sidewalk
            for (float z = front + 0.7f; z < walk0 - 0.25f; z += 0.62f)
                for (int k = -1; k <= 1; k += 2)
                {
                    if (tm && z > vz - 1.75f && (z < vz + 1.75f || doorX > d0))
                    {
                        for (int skip = 0; skip < 3; skip++) r.NextDouble(); // (the rest of the yard stays as it was)
                        continue;
                    }
                    mb.Push(new Vector3(doorX + k * 0.31f + ((float)r.NextDouble() - 0.5f) * 0.06f, 0.008f, z),
                        Quaternion.Euler(0, ((float)r.NextDouble() - 0.5f) * 8f, 0));
                    mb.Box(Vector3.zero, new Vector3(0.56f, 0.04f, 0.52f), Mats.Shade(pave, 0.9f + (float)r.NextDouble() * 0.15f));
                    mb.Pop();
                }
            if (yard <= 1)
            {
                Color32 leaf = yard == 0 ? C("4a8a3a") : C("3a7a3a");
                float gap = yard == 0 ? 1.05f : 1.75f, hz = front + 0.42f;
                foreach (var (x0, x1) in new[] { (hmin.x + 0.25f, doorX - gap), (doorX + gap, hmax.x - 0.25f) })
                {
                    if (x1 - x0 < 0.8f) continue;
                    EnvArt.Obj("Hedge", HouseArt.Hedge(x1 - x0, yard == 0 ? 0.62f : 0.5f, 0.55f, r, leaf), root,
                        new Vector3((x0 + x1) * 0.5f, 0, hz), 0, false, HouseArt.HedgeMat);
                    if (yard == 0) HouseArt.Flowers(mb, new Vector3((x0 + x1) * 0.5f, 0, hz + 0.5f), x1 - x0 - 0.2f, 0.3f, r);
                }
            }
            if (yard == 0)
            {
                Color32[] boxes = { C("2a4a8a"), C("c83a2a"), C("2a2a30"), C("3a6a3a"), C("f4f0e8") };
                EnvArt.Obj("Mailbox", HouseArt.Mailbox(boxes[r.Next(boxes.Length)]), root,
                    new Vector3(doorX + (tm ? -1.35f : 1.0f), 0, walk0 - 0.4f), 0,
                    false);
                EnvArt.Obj("Gnome", Gnome(r), root, new Vector3(doorX - 1.5f, 0, front + 1.5f), 160f, false);
            }
            if (yard == 1)
            {
                foreach (var k in new[] { -1.35f, 1.35f })
                    EnvArt.Obj("Planter", HouseArt.Planter(r, C("5a6a78")), root, new Vector3(doorX + k, 0, front + 0.8f), 0, false);
                EnvArt.Obj("Bench", HouseArt.Bench(C("b08050")), root, new Vector3(doorX + 2.4f, 0, front + (tm ? 2.4f : 3.2f)), -90);
            }
            if (tm) SiteFence(root, siteNow, doorX);
            else if (yard == 0 || yard >= 2)
                foreach (var fx in new[] { -13.5f, 13.5f })
                {
                    if (Mathf.Abs(fx) < Mathf.Max(Mathf.Abs(hmin.x), Mathf.Abs(hmax.x)) + 0.6f) continue;
                    float z0 = front - 0.4f, z1 = walk0 - 0.3f;
                    var f = yard == 0 ? PicketFence(z1 - z0, C("f4f0e8")) : HouseArt.RailFence(z1 - z0, C("9a7a5a"));
                    EnvArt.Obj("Fence", f, root, new Vector3(fx, 0, (z0 + z1) * 0.5f), 90);
                }
            // street lights along both sidewalks (lit after dark)
            if (yard != 2 && !tm)
            {
                for (float x = -L + 6f; x < L - 4f; x += 12.5f)
                {
                    float xx = x + ((float)r.NextDouble() - 0.5f) * 1.5f;
                    if (Mathf.Abs(xx - doorX) < 1.8f || Mathf.Abs(xx - vx) < 2.2f) xx += 3.4f;
                    EnvArt.Obj("Streetlight", HouseArt.StreetLight(night), root, new Vector3(xx, 0, walk0 + 0.3f), 0, false);
                    if (night && Mathf.Abs(xx) < 17f) StreetGlow(root, new Vector3(xx, 3.9f, walk0 + 1.3f));
                }
                if (yard != 3) for (float x = -L + 12f; x < L - 4f; x += 12.5f)
                    EnvArt.Obj("Streetlight", HouseArt.StreetLight(night), root, new Vector3(x, 0, far1 - 0.3f), 180, false);
            }
            // across the road
            if (tm) { }
            else if (yard <= 1)
            {
                Color32 leaf = C("4a8a3a");
                for (int i = 0; i < 6; i++)
                {
                    float x = -32f + i * 12.8f + ((float)r.NextDouble() - 0.5f) * 2f, z = far1 + 4.5f + (float)r.NextDouble() * 1.5f;
                    EnvArt.Obj("Neighbor", HouseArt.NeighborHouse(r, night, out float ndx), root, new Vector3(x, 0, z), 180);
                    float dx = x - ndx;
                    for (float pz = far1 + 0.35f; pz < z - 0.85f; pz += 0.62f)
                        mb.Box(new Vector3(dx, 0.008f, pz), new Vector3(1.0f, 0.04f, 0.5f),
                            Mats.Shade(pave, 0.92f + (float)r.NextDouble() * 0.1f));
                    foreach (var k in new[] { -1f, 1f })
                        EnvArt.Obj("Hedge", HouseArt.Hedge(2.0f, 0.55f, 0.5f, r, leaf), root, new Vector3(dx + k * 1.9f, 0, z - 0.5f), 0,
                            false, HouseArt.HedgeMat);
                    for (int t = 0; t < 2; t++)
                        TreeObj(root, Tree(r, night),
                            new Vector3(x + ((float)r.NextDouble() - 0.5f) * 9f, 0, z + 9f + (float)r.NextDouble() * 8f),
                            (float)r.NextDouble() * 360);
                }
            }
            else if (yard == 2)
            {
                var crops = new MB();
                for (int row = 0; row < 9; row++)
                {
                    float z = far1 + 1.8f + row * 1.3f;
                    crops.Box(new Vector3(0, 0.0f, z), new Vector3(2 * L - 4, 0.06f, 0.75f), C("6a4a30"));
                    for (float x = -L + 2.5f; x < L - 2.5f; x += 0.9f)
                        crops.Box(new Vector3(x + (row % 2) * 0.45f, 0.17f, z), new Vector3(0.32f, 0.3f, 0.32f),
                            Mats.Shade(C("6ab840"), 0.85f + (float)r.NextDouble() * 0.3f));
                }
                EnvArt.Obj("Crops", crops, root, Vector3.zero, 0, false);
                EnvArt.Obj("FieldFence", HouseArt.RailFence(2 * L - 2, C("9a7a5a")), root, new Vector3(0, 0, far1 + 0.6f), 0);
                var silo = new MB();
                silo.Cylinder(Vector3.zero, 9f, 2.0f, 2.0f, 20, C("c8ccd0"));
                silo.Sphere(new Vector3(0, 9f, 0), new Vector3(2.0f, 1.3f, 2.0f), C("a8acb0"), 8, 20);
                for (int k = 1; k < 9; k++) silo.Torus(new Vector3(0, k, 0), 2.01f, 0.03f, 24, 3, C("9aa0a8"));
                EnvArt.Obj("Silo", silo, root, new Vector3(22f, 0, far1 + 19f), 0);
                EnvArt.Obj("Silo", silo, root, new Vector3(27f, 0, far1 + 21f), 0);
                foreach (var hp in new[] { new Vector3(-10.5f, 0, front + 3f), new Vector3(-11.2f, 0, front + 4.4f),
                    new Vector3(10.8f, 0, front + 2.6f) })
                    EnvArt.Obj("Hay", HouseArt.HayBale(), root, hp, (float)r.NextDouble() * 360f);
            }
            else
            {
                var beach = new MB();
                beach.Box(new Vector3(0, -0.2f, far1 + 3.2f), new Vector3(2 * L, 0.42f, 5.6f), night ? C("8a8068") : C("e0d0a0"));
                for (int i = 0; i < 40; i++)
                {
                    float x = -L + (float)r.NextDouble() * 2 * L, s = 0.3f + (float)r.NextDouble() * 0.7f;
                    beach.Sphere(new Vector3(x, 0, far1 + 5.8f + (float)r.NextDouble() * 0.6f), new Vector3(s * 1.3f, s * 0.8f, s),
                        Mats.Shade(C("5a5a60"), 0.8f + (float)r.NextDouble() * 0.4f), 4, 6);
                }
                EnvArt.Obj("Beach", beach, root, Vector3.zero, 0, false);
                var sea = new MB();
                sea.Box(new Vector3(0, -0.4f, far1 + 66f), new Vector3(240f, 0.1f, 120f), night ? C("16304a") : C("2a6a8a"));
                Mats.MakeObj("Sea", sea.ToMesh("sea"), Mats.Toon(Color.white, null, false, 0.15f, 0.5f, "sea"), root, false);
            }
            // trees in the extra lawn around the lot
            for (int i = 0; i < 18; i++)
            {
                float x = ((float)r.NextDouble() * 2 - 1) * (L - 2), z = back + 2 + (float)r.NextDouble() * (walk0 - back - 4);
                if (x > lawn.xMin + 1 && x < lawn.xMax - 1 && z > lawn.yMin) continue;
                if (InsideRoom(x, z)) continue;
                if (!TreeOk(x, z)) { r.NextDouble(); continue; }
                TreeObj(root, Tree(r, night), new Vector3(x, 0, z), (float)r.NextDouble() * 360);
            }
            EnvArt.Obj("Yard", mb, root, Vector3.zero, 0, false);
            // grass tufts on the front lawn (off the path, driveway and beds)
            // unlit (the outline pass would ink every thin blade black), coloured like the sunlit lawn
            Color32 tb = Mats.Shade((Color32)grassB, night ? 0.9f : 1.05f), tt = Mats.Shade((Color32)grassA, night ? 1.1f : 1.38f);
            // (on a town lot a few clumps all over it, so that front and back are one lawn)
            float tx = tm ? Mathf.Min(-lotClip.Value.xMin, lotClip.Value.xMax) - 0.6f : 22f;
            var clumps = Rect.MinMaxRect(-tx, tm ? lotClip.Value.yMin + 0.6f : front, tx, walk0 - (tm ? 0.6f : 0.1f));
            Tufts(root, "Tufts", r, clumps, tm ? 540 : 900,
                tb, tt, (x, z) =>
                (Mathf.Abs(x - doorX) > 0.85f || z < front) && !(x > vx - 7.6f && x < padX + 0.1f && Mathf.Abs(z - vz) < 1.7f)
                    && !(x > d0 - 0.2f - Mathf.Clamp01(vz + 3.1f - z) * 1.5f && x < d1 + 0.2f && z > vz)
                    && !(z < front + 1.1f && z > hmin.z - 0.4f && x > hmin.x - 0.4f && x < hmax.x + 0.4f) && !InsideRoom(x, z)
                    || (z > front + 1.1f && Mathf.Abs(x) > 14f));
            if (yard != 3 && !tm)
            {
                Tufts(root, "Tufts2", r, Rect.MinMaxRect(-L, far1 + 0.3f, L, far1 + 4f), 260, tb, tt, (x, z) => true);
            }
        }

        static void StreetGlow(Transform root, Vector3 pos)
        {
            if (Scenic) return;
            var go = new GameObject("StreetGlow");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = H("ffd8a0");
            l.range = 11f;
            l.intensity = 1.6f;
            l.shadows = LightShadows.None;
        }
    }
}
