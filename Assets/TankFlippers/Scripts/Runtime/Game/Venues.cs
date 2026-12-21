using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // ====================================================================== the big venues (16 manor, 17 zoo, 18 Sea Life)
    // The late game: bigger buildings with bigger tanks. Castellane Manor has a marble hall with a six-metre tank and a
    // library gallery up a staircase; the Wildwood Zoo's rainforest house has a garage-sized flooded forest tank and
    // school trips wandering about; Sea Life Bay's main tank is 14 m long and 4.6 m tall, cleaned from the floor and from a
    // steel catwalk that runs round its top half. Visitors (LocInfo.visitSpots) potter between the tanks.
    public static partial class Locations
    {
        // ------------------------------------------------------------------ galleries, stairs and railings
        /// <summary>A solid gallery floor (Default layer: props rest on it, the aim ray stops at it). <paramref name="r"/> is
        /// root-local x/z; the underside stays above 2 m, so people walk (and NavGrid plans) under it.</summary>
        static void Slab(Transform root, string name, Rect r, float top, Color32 floorC, Color32 bodyC, Color32 trimC)
        {
            const float T = 0.3f;
            var mb = new MB();
            float cx = r.center.x, cz = r.center.y;
            mb.Box(new Vector3(cx, top - 0.025f, cz), new Vector3(r.width, 0.05f, r.height), floorC);
            mb.Box(new Vector3(cx, top - 0.05f - (T - 0.05f) * 0.5f, cz), new Vector3(r.width - 0.02f, T - 0.05f, r.height - 0.02f), bodyC);
            // a moulding round the edge
            mb.Box(new Vector3(cx, top - T + 0.04f, cz), new Vector3(r.width + 0.06f, 0.08f, r.height + 0.06f), trimC);
            var go = EnvArt.Obj(name, mb, root, Vector3.zero, 0, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(cx, top - T * 0.5f, cz); bc.size = new Vector3(r.width, T, r.height);
        }

        /// <summary>A steel catwalk: grating bars with real gaps (you see the glass through it from below), on
        /// <see cref="Layers.PlayerBlock"/>, so only players stand on it: aim rays, props and fish pass through.
        /// <paramref name="glassEdge"/>: the side facing tank glass (0 +z, 1 -z, 2 -x, 3 +x, -1 none) gets a low edge bar
        /// only, so the band of glass level with the deck stays in sight.</summary>
        static void Catwalk(Transform root, string name, Rect r, float top, Color32 steel, Color32 bar, int glassEdge = -1)
        {
            var mb = new MB();
            float cx = r.center.x, cz = r.center.y, w = r.width, d = r.height;
            const float bh = 0.045f; // bar height
            // edge frame (low on the glass side)
            float FH(int e) => e == glassEdge ? 0.05f : 0.14f;
            mb.Box(new Vector3(cx, top - FH(0) * 0.5f, r.yMax - 0.03f), new Vector3(w, FH(0), 0.06f), steel);
            mb.Box(new Vector3(cx, top - FH(1) * 0.5f, r.yMin + 0.03f), new Vector3(w, FH(1), 0.06f), steel);
            mb.Box(new Vector3(r.xMin + 0.03f, top - FH(2) * 0.5f, cz), new Vector3(0.06f, FH(2), d), steel);
            mb.Box(new Vector3(r.xMax - 0.03f, top - FH(3) * 0.5f, cz), new Vector3(0.06f, FH(3), d), steel);
            // bearing bars across the short side, cross rods along the long side
            bool alongZ = d <= w;
            float span = alongZ ? w : d, len = alongZ ? d : w;
            int nb = Mathf.FloorToInt(span / 0.11f);
            for (int i = 1; i < nb; i++)
            {
                float s = -span * 0.5f + i * span / nb;
                if (alongZ) mb.Box(new Vector3(cx + s, top - bh * 0.5f, cz), new Vector3(0.03f, bh, len - 0.1f), bar);
                else mb.Box(new Vector3(cx, top - bh * 0.5f, cz + s), new Vector3(len - 0.1f, bh, 0.03f), bar);
            }
            int nc = Mathf.Max(1, Mathf.FloorToInt(len / 0.55f));
            for (int i = 1; i < nc; i++)
            {
                float s = -len * 0.5f + i * len / nc;
                if (alongZ) mb.Box(new Vector3(cx, top - bh * 0.6f, cz + s), new Vector3(w - 0.1f, bh * 0.5f, 0.02f), bar);
                else mb.Box(new Vector3(cx + s, top - bh * 0.6f, cz), new Vector3(0.02f, bh * 0.5f, d - 0.1f), bar);
            }
            // two beams underneath along the long side (kept above 2.1 m)
            for (int k = -1; k <= 1; k += 2)
            {
                if (alongZ) mb.Box(new Vector3(cx, top - 0.15f, cz + k * d * 0.3f), new Vector3(w, 0.2f, 0.08f), steel);
                else mb.Box(new Vector3(cx + k * w * 0.3f, top - 0.15f, cz), new Vector3(0.08f, 0.2f, d), steel);
            }
            EnvArt.Obj(name, mb, root, Vector3.zero, 0, false);
            var col = new GameObject(name + "Col") { layer = Layers.PlayerBlock };
            col.transform.SetParent(root, false);
            col.transform.localPosition = new Vector3(cx, top - 0.1f, cz);
            col.AddComponent<BoxCollider>().size = new Vector3(w, 0.2f, d);
        }

        /// <summary>A straight flight of stairs from <paramref name="foot"/> (root-local floor point, the front edge of the
        /// bottom step) climbing along <paramref name="yaw"/> to <paramref name="rise"/>. Solid steps (Default: NPCs and props
        /// see them, nobody walks under) plus a smooth ramp over the step noses for players (PlayerBlock), so walking up
        /// doesn't judder step by step. Returns the run (horizontal length).</summary>
        static float Stairs(Transform root, string name, Vector3 foot, float yaw, float width, float rise, float tread, Color32 treadC, Color32 bodyC)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(rise / 0.18f));
            float h = rise / n, run = tread * n;
            var t = new GameObject(name).transform;
            t.SetParent(root, false); t.localPosition = foot; t.localRotation = Quaternion.Euler(0, yaw, 0);
            var mb = new MB();
            for (int i = 0; i < n; i++)
            {
                float top = (i + 1) * h, z0 = i * tread;
                mb.Box(new Vector3(0, (top - 0.04f) * 0.5f, z0 + tread * 0.5f), new Vector3(width, top - 0.04f, tread), bodyC);
                mb.Box(new Vector3(0, top - 0.02f, z0 + tread * 0.5f - 0.015f), new Vector3(width + 0.03f, 0.04f, tread + 0.03f), treadC);
            }
            var go = Mats.MakeObj(name + "Steps", mb.ToMesh(name), Mats.Vertex, t);
            for (int i = 0; i < n; i++)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, (i + 1) * h * 0.5f, i * tread + tread * 0.5f); bc.size = new Vector3(width, (i + 1) * h, tread);
            }
            // the ramp: its top face runs through the step noses, from (z 0, y h) to (z (n-1) tread, y rise)
            float L = (n - 1) * tread, ang = Mathf.Atan2(rise - h, L) * Mathf.Rad2Deg;
            var a = new Vector3(0, h, 0); var b = new Vector3(0, rise, L);
            var nrm = new Vector3(0, Mathf.Cos(ang * Mathf.Deg2Rad), -Mathf.Sin(ang * Mathf.Deg2Rad));
            var ramp = new GameObject(name + "Ramp") { layer = Layers.PlayerBlock };
            ramp.transform.SetParent(t, false);
            ramp.transform.localPosition = (a + b) * 0.5f - nrm * 0.05f;
            ramp.transform.localRotation = Quaternion.Euler(-ang, 0, 0);
            ramp.AddComponent<BoxCollider>().size = new Vector3(width, 0.1f, Vector3.Distance(a, b) + 0.1f);
            return run;
        }

        /// <summary>A railing from a to b (root-local; sloped along a stair or level along a gallery edge): posts, a handrail,
        /// glass panels on level runs (balusters on slopes or when <paramref name="glass"/> is false) and a player-only
        /// collider, so nobody walks off the edge but aim rays and thrown things pass.</summary>
        static void Rail(Transform root, Vector3 a, Vector3 b, bool glass, Color32 metal)
        {
            float len = Vector3.Distance(a, b);
            if (len < 0.05f) return;
            var mb = new MB();
            bool sloped = Mathf.Abs(b.y - a.y) > 0.05f;
            int posts = Mathf.Max(1, Mathf.CeilToInt(len / 1.3f));
            for (int i = 0; i <= posts; i++) mb.Cylinder(Vector3.Lerp(a, b, i / (float)posts), 1.0f, 0.028f, 0.028f, 8, metal);
            mb.Tube(new[] { a + Vector3.up * 1.02f, b + Vector3.up * 1.02f }, new[] { 0.035f, 0.035f }, 10, metal);
            if (!glass || sloped)
            {
                int nb = Mathf.Max(2, Mathf.FloorToInt(len / 0.14f));
                for (int i = 1; i < nb; i++) mb.Cylinder(Vector3.Lerp(a, b, i / (float)nb) + Vector3.up * 0.06f, 0.92f, 0.011f, 0.011f, 6, metal);
                mb.Tube(new[] { a + Vector3.up * 0.06f, b + Vector3.up * 0.06f }, new[] { 0.02f, 0.02f }, 8, metal);
            }
            EnvArt.Obj("Rail", mb, root, Vector3.zero, 0, false);
            if (glass && !sloped)
            {
                var pane = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(pane.GetComponent<Collider>());
                pane.name = "RailGlass";
                pane.transform.SetParent(root, false);
                pane.transform.localPosition = (a + b) * 0.5f + Vector3.up * 0.53f;
                var flat = new Vector3(b.x - a.x, 0, b.z - a.z).normalized;
                pane.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(flat, Vector3.up));
                pane.transform.localScale = new Vector3(len - 0.06f, 0.9f, 1);
                var gm = Mats.Glass();
                gm.SetColor("_Tint", new Color(0.7f, 0.9f, 1f, 0.14f));
                pane.GetComponent<MeshRenderer>().sharedMaterial = gm;
            }
            var col = new GameObject("RailCol") { layer = Layers.PlayerBlock };
            col.transform.SetParent(root, false);
            col.transform.localPosition = (a + b) * 0.5f + Vector3.up * 0.6f;
            col.transform.localRotation = Quaternion.LookRotation(b - a);
            col.AddComponent<BoxCollider>().size = new Vector3(0.1f, 1.2f, len);
        }

        /// <summary>A rainforest plant: a clump of big leaves on bent stems (monstera / banana / fern by kind).</summary>
        static MB JunglePlant(System.Random r, float h, int kind)
        {
            var mb = new MB();
            int leaves = kind == 2 ? 14 : 7 + r.Next(0, 4);
            for (int i = 0; i < leaves; i++)
            {
                float yaw = i * (360f / leaves) + (float)r.NextDouble() * 25f, k = 0.65f + (float)r.NextDouble() * 0.35f;
                Color32 c = Mats.Shade(kind == 1 ? C("5aa040") : C("3a8a3a"), 0.8f + (float)r.NextDouble() * 0.35f);
                var q = Quaternion.Euler(0, yaw, 0);
                var top = q * new Vector3(0, h * k, h * 0.28f * k);
                mb.Tube(new[] { Vector3.zero, q * new Vector3(0, h * k * 0.6f, h * 0.06f), top }, new[] { 0.025f, 0.02f, 0.012f }, 5, C("4a7a30"));
                mb.Push(top, q * Quaternion.Euler(kind == 2 ? 55 : 35, 0, 0));
                if (kind == 1) mb.Sphere(new Vector3(0, 0, h * 0.25f * k), new Vector3(0.12f * h, 0.012f, 0.34f * h * k), c, 4, 10);
                else if (kind == 2) mb.Sphere(new Vector3(0, 0, h * 0.18f * k), new Vector3(0.05f * h, 0.01f, 0.26f * h * k), c, 3, 8);
                else mb.Sphere(new Vector3(0, 0, h * 0.16f * k), new Vector3(0.2f * h * k, 0.014f, 0.2f * h * k), c, 4, 10);
                mb.Pop();
            }
            return mb;
        }

        /// <summary>Lianas hanging from the ceiling between two x positions (root-local), leaves along them.</summary>
        static void Vines(Transform root, System.Random r, float x0, float x1, float z, float ceil, int n)
        {
            var mb = new MB();
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (i + (float)r.NextDouble() * 0.6f) / n), drop = 1.2f + (float)r.NextDouble() * 2.2f;
                float zz = z + ((float)r.NextDouble() - 0.5f) * 1.2f;
                var path = new List<Vector3>(); var rad = new List<float>();
                for (int k = 0; k <= 6; k++)
                {
                    float f = k / 6f;
                    path.Add(new Vector3(x + Mathf.Sin(f * 3f + i) * 0.15f, ceil - f * drop, zz + Mathf.Cos(f * 2.5f + i) * 0.1f));
                    rad.Add(Mathf.Lerp(0.025f, 0.012f, f));
                }
                mb.Tube(path, rad, 5, C("5a7a3a"));
                for (int k = 1; k <= 6; k++)
                {
                    var p = path[k];
                    mb.Sphere(p + new Vector3(((float)r.NextDouble() - 0.5f) * 0.16f, 0, ((float)r.NextDouble() - 0.5f) * 0.16f), new Vector3(0.1f, 0.02f, 0.07f), Mats.Shade(C("4a9a3a"), 0.8f + (float)r.NextDouble() * 0.3f), 3, 6);
                }
            }
            EnvArt.Obj("Vines", mb, root, Vector3.zero, 0, false);
        }

        // ------------------------------------------------------------------ 16: Castellane Manor
        static void Manor(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff2dc"), 1.3f, new Vector3(50, 35, 0), H("c4c4dc"), H("7a6a50"), H("5aa8f8"), H("eef6ff"), H("b4bcc4"));
            var r = new System.Random(rng.Next()); // decoration draws from its own stream
            const float D = 16, W = 11, Hh = 5.0f, GalTop = 2.6f;
            var st = new RoomStyle { wallA = H("f4ecdc"), wallB = H("e0cfac"), wallPattern = 2, floorA = H("f2eee6"), floorB = H("2a2a2e"), floorType = 4, height = Hh, trim = H("d4aa3a") };
            st.ext = new ExtStyle { wall = 2, wallC = H("efe4cf"), trim = H("fffaf0"), roof = 2, roofTex = 1, roofC = H("4e5e6e"), shutter = H("2a4a5a"), chimney = true, portico = true, door = H("3a2a1a"), plinth = H("b0a690"), pitch = 22f, number = "25", plain = 2, doorLeaf = true };
            // behind the hall: kitchen (with a garden door), the Baroness's bedroom, a marble bathroom
            var wing = new[] { new WingRoom(RoomKind.Kitchen, -10.6f, -4.2f, -8.0f, true), new WingRoom(RoomKind.Bedroom, -4.0f, 4.6f, 3.9f), new WingRoom(RoomKind.Bath, 4.8f, 10.6f, 7.7f) };
            Wing(root, info, -D / 2, 5.0f, 3.2f, st.ext, new WingLook
            {
                units = C("1e2e3e"), worktop = C("f0ece4"), tile = C("f4f0ea"), kitchenWall = H("f4efe4"), kitchenWall2 = H("e0d6c4"), kitchenFloorA = H("f0ece4"), kitchenFloorB = H("2a2a2e"),
                bathWall = H("f4f0ea"), bathWall2 = H("dcd2c2"), bathFloorA = H("f4f2ee"), bathFloorB = H("bcae98"), tub = C("fbfaf6"), vanity = C("1e2e3e"),
                bedWall = H("e8dccc"), bedWall2 = H("d0bc98"), bedPattern = 2, carpetA = H("2a3a6a"), carpetB = H("1e2a50"), sheet = C("2a3a6a"), bedWood = C("3a2414"), wardrobe = C("4a2e1a"), trim = H("d4aa3a"),
            }, wing, 1616);
            var open = new List<Vector4> { new Vector4(0, 0, 2.2f, 3.2f) };
            WingDoors(open, -W, W, wing);
            // tall windows on the right half of the front (the stairs climb the left half) and down the right side
            var win = new List<Vector4> { new Vector4(0, 4.6f, 1.6f, 2.6f), new Vector4(0, 8.4f, 1.6f, 2.6f), new Vector4(3, -5.2f, 1.6f, 2.6f), new Vector4(3, 3.6f, 1.6f, 2.6f) };
            Room(root, new Vector3(-W, 0, -D / 2), new Vector3(W, 0, D / 2), st, open, win);
            HouseFront(root, info, rng, D, H("74cc5c"), H("5eb44e"), false, 0, 0);

            Color32 marble = C("f4f0ea"), gold = C("d4aa3a"), wood = C("4a2e1a"), carpet = C("7a1e2e");
            // ---- the library gallery: along the left wall, reached by a staircase up the front wall
            float run = Stairs(root, "ManorStairs", new Vector3(-2.5f, 0, D / 2 - 0.8f), -90, 1.5f, GalTop, 0.37f, carpet, marble);
            float stairTopX = -2.5f - run;
            const float galX = -8.6f, galZ0 = -5.0f, stairZ0 = D / 2 - 1.55f;
            Slab(root, "Gallery", Rect.MinMaxRect(-W + 0.03f, galZ0, galX, D / 2 - 0.03f), GalTop, C("6a4a2e"), C("f0e8d8"), gold);
            Slab(root, "Landing", Rect.MinMaxRect(galX, stairZ0, stairTopX, D / 2 - 0.03f), GalTop, C("6a4a2e"), C("f0e8d8"), gold);
            Rail(root, new Vector3(galX, GalTop, galZ0), new Vector3(galX, GalTop, stairZ0), false, gold);
            Rail(root, new Vector3(-W + 0.05f, GalTop, galZ0), new Vector3(galX, GalTop, galZ0), false, gold);
            Rail(root, new Vector3(galX, GalTop, stairZ0), new Vector3(stairTopX, GalTop, stairZ0), false, gold);
            Rail(root, new Vector3(-2.5f, 0, stairZ0), new Vector3(stairTopX, GalTop, stairZ0), false, gold);
            // books up there and down below, a reading chair and a globe on the gallery
            for (int i = 0; i < 5; i++)
            {
                float z = galZ0 + 1.15f + i * 2.25f;
                EnvArt.Obj("GalShelf" + i, EnvArt.Shelf(new Vector3(2.0f, 2.1f, 0.4f), wood, 5, r, true), root, new Vector3(-W + 0.22f, GalTop, z), 90);
                if (i < 4) EnvArt.Obj("LibShelf" + i, EnvArt.Shelf(new Vector3(2.0f, 2.0f, 0.4f), wood, 5, r, true), root, new Vector3(-W + 0.22f, 0, galZ0 + 1.6f + i * 2.25f), 90);
            }
            EnvArt.Obj("ReadChair", EnvArt.Sofa(C("2a4a3a"), 1.0f), root, new Vector3(-9.4f, GalTop, -3.4f), 0, false);
            {
                var globe = new MB(); globe.Cylinder(Vector3.zero, 0.7f, 0.04f, 0.03f, 8, wood); globe.Sphere(new Vector3(0, 0.95f, 0), 0.3f, C("3a7aa8")); globe.Torus(new Vector3(0, 0.95f, 0), 0.33f, 0.015f, 18, 6, gold);
                EnvArt.Obj("Globe", globe, root, new Vector3(-9.3f, GalTop, 3.2f), 30, false);
            }
            // ---- the hall: columns, sofas facing the grand tank, chandeliers, statues, paintings
            foreach (var cp in new[] { new Vector3(-5.2f, 0, -4.6f), new Vector3(5.2f, 0, -4.6f), new Vector3(5.2f, 0, 4.4f), new Vector3(-5.2f, 0, 4.4f) })
            {
                var col = new MB(); col.Box(new Vector3(0, 0.12f, 0), new Vector3(0.7f, 0.24f, 0.7f), C("e8e0d0")); col.Cylinder(new Vector3(0, 0.24f, 0), Hh - 0.6f, 0.27f, 0.24f, 16, marble);
                col.Box(new Vector3(0, Hh - 0.24f, 0), new Vector3(0.66f, 0.36f, 0.66f), C("e8e0d0")); col.Box(new Vector3(0, Hh - 0.4f, 0), new Vector3(0.58f, 0.05f, 0.58f), gold);
                EnvArt.Obj("Column", col, root, cp, 0);
            }
            EnvArt.Obj("Sofa1", EnvArt.Sofa(C("2a3a6a"), 2.8f), root, new Vector3(-2.4f, 0, 1.6f), 180);
            EnvArt.Obj("Sofa2", EnvArt.Sofa(C("2a3a6a"), 2.8f), root, new Vector3(2.4f, 0, 1.6f), 180);
            EnvArt.Obj("CoffeeTable", EnvArt.Table(new Vector3(1.6f, 0.42f, 0.8f), wood), root, new Vector3(0, 0, 0.2f), 0);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(7f, 4.4f), carpet, gold), root, new Vector3(0, 0, 0.4f), 0, false);
            EnvArt.Obj("HallRug", EnvArt.Rug(new Vector2(2.2f, 3.4f), carpet, gold), root, new Vector3(0, 0, 5.9f), 0, false);
            foreach (var lp in new[] { new Vector3(0, Hh, 0.4f), new Vector3(0, Hh, -4.6f), new Vector3(6.5f, Hh, 2f) })
            {
                var ch = new MB();
                ch.Cylinder(new Vector3(0, -0.5f, 0), 0.5f, 0.012f, 0.012f, 4, gold);
                ch.Torus(new Vector3(0, -0.85f, 0), 0.55f, 0.03f, 20, 6, gold);
                ch.Torus(new Vector3(0, -1.05f, 0), 0.32f, 0.025f, 16, 6, gold);
                for (int k = 0; k < 10; k++) { float a = k / 10f * Mathf.PI * 2f; ch.Sphere(new Vector3(Mathf.Cos(a) * 0.55f, -0.78f, Mathf.Sin(a) * 0.55f), 0.06f, G("fff0c0"), 5, 6); }
                for (int k = 0; k < 16; k++) { float a = k / 16f * Mathf.PI * 2f; ch.Sphere(new Vector3(Mathf.Cos(a) * 0.5f, -1.0f, Mathf.Sin(a) * 0.5f), new Vector3(0.02f, 0.06f, 0.02f), C("e8f4ff"), 3, 4); }
                EnvArt.Obj("Chandelier", ch, root, lp, 0, false);
            }
            PointLight(root, new Vector3(0, 3.9f, 0.4f), H("fff0c8"), 16, 1.15f);
            PointLight(root, new Vector3(0, 3.9f, -4.6f), H("fff0c8"), 10, 0.8f);
            PointLight(root, new Vector3(-9.8f, 4.4f, 1.0f), H("ffe4b0"), 8, 0.7f);
            PointLight(root, new Vector3(6.5f, 3.9f, 2f), H("fff0c8"), 9, 0.6f);
            foreach (var sx in new[] { -9.6f, 9.6f })
            {
                var statue = new MB(); statue.Box(new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.9f, 0.6f), C("e8e0d0")); statue.Box(new Vector3(0, 0.92f, 0), new Vector3(0.66f, 0.06f, 0.66f), gold);
                statue.Sphere(new Vector3(0, 1.45f, 0), new Vector3(0.28f, 0.48f, 0.24f), marble, 8, 12); statue.Sphere(new Vector3(0, 2.05f, 0), 0.16f, marble, 8, 10);
                EnvArt.Obj("Statue", statue, root, new Vector3(sx, 0, -6.6f), sx < 0 ? 30 : -30);
            }
            EnvArt.Obj("Painting1", EnvArt.Painting(new Vector2(2.6f, 1.3f), 161), root, new Vector3(0, 3.75f, -D / 2 + 0.06f), 0, false);
            EnvArt.Obj("Painting2", EnvArt.Painting(new Vector2(1.4f, 1.1f), 162), root, new Vector3(W - 0.06f, 3.5f, 1.2f), -90, false);
            EnvArt.Obj("Painting3", EnvArt.Painting(new Vector2(1.2f, 1.5f), 163), root, new Vector3(6.6f, 2.2f, D / 2 - 0.06f), 180, false);
            EnvArt.Obj("Plant1", EnvArt.PottedPlant(r, 1.5f, C("e8e0d0")), root, new Vector3(9.8f, 0, 6.8f), 0);
            EnvArt.Obj("Plant2", EnvArt.PottedPlant(r, 1.5f, C("e8e0d0")), root, new Vector3(1.9f, 0, 7.0f), 0);
            {
                // a grand piano by the windows
                var pi = new MB();
                pi.RoundBox(new Vector3(0, 0.82f, 0), new Vector3(1.5f, 0.3f, 1.9f), 0.12f, C("141418"), 2);
                pi.Box(new Vector3(0, 0.74f, 1.02f), new Vector3(1.4f, 0.08f, 0.22f), C("f8f8f4"));
                for (int k = 0; k < 3; k++) pi.Cylinder(new Vector3(k == 0 ? -0.6f : k == 1 ? 0.6f : 0, 0, k == 2 ? -0.75f : 0.75f), 0.67f, 0.05f, 0.04f, 8, C("141418"));
                pi.Box(new Vector3(-0.45f, 1.3f, -0.1f), new Vector3(0.02f, 0.9f, 1.6f), C("141418"));
                EnvArt.Obj("Piano", pi, root, new Vector3(7.2f, 0, 5.4f), -150);
            }
            // ---- the tanks: the grand tank along the back wall, a round column tank, a bow front by the window
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(6.0f, 2.0f, 1.4f), frame = 3, stand = 3, standHeight = 0.55f, substrate = 4, background = 1, seed = rng.Next() }, pos = new Vector3(0, 0, -6.95f), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.3f, 2.2f, 1.3f), frame = 2, stand = 4, standHeight = 0.35f, substrate = 1, background = 0, shape = 2, seed = rng.Next() }, pos = new Vector3(-6.0f, 0, 1.0f), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(2.2f, 0.9f, 0.7f), frame = 1, stand = 1, standHeight = 0.8f, substrate = 0, background = 1, shape = 1, seed = rng.Next() }, pos = new Vector3(10.2f, 0, -1.0f), yaw = -90 });
            info.customerPos = new Vector3(2.6f, 0, 3.4f); info.customerYaw = 200; info.customerLook = 17;
            info.roam.AddRange(new[] { new Vector3(-2.2f, 0, 3.2f), new Vector3(6.2f, 0, 4.0f), new Vector3(-9.7f, 0, 2.0f), new Vector3(3.4f, 0, -3.6f), new Vector3(8.6f, 0, -4.8f), new Vector3(0, 0, 5.4f) });
            info.music = 4;
        }

        // ------------------------------------------------------------------ 17: Wildwood Zoo, the rainforest house
        static void ZooHouse(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff4dc"), 1.2f, new Vector3(52, 60, 0), H("b8c8b0"), H("5a5a40"), H("68b0f0"), H("e8f4f0"), H("a0a890"));
            var r = new System.Random(rng.Next());
            const float D = 20, W = 14, Hh = 6f;
            var st = new RoomStyle { wallA = H("2f4c36"), wallB = H("28422e"), wallPattern = 0, floorA = H("8a826e"), floorB = H("6e6856"), floorType = 1, height = Hh, trim = H("6a5a3a"), wainscot = 1 };
            st.ext = new ExtStyle { wall = 3, wallC = H("7a5a3a"), trim = H("e8dcc0"), roof = 2, roofTex = 2, roofC = H("3a6a4a"), door = H("3a6a4a"), plinth = H("6a6a5a"), pitch = 18f, number = "71" };
            var open = new List<Vector4> { new Vector4(0, 0, 3.0f, 3.2f) };
            var win = new List<Vector4> { new Vector4(0, -6f, 2.4f, 2.6f), new Vector4(0, 6f, 2.4f, 2.6f), new Vector4(0, -11f, 2.0f, 2.6f), new Vector4(0, 11f, 2.0f, 2.6f),
                new Vector4(2, -5f, 2.4f, 2.6f), new Vector4(2, 7.5f, 2.0f, 2.6f), new Vector4(3, 4.5f, 2.4f, 2.6f), new Vector4(3, -6.5f, 2.0f, 2.6f) };
            Room(root, new Vector3(-W, 0, -D / 2), new Vector3(W, 0, D / 2), st, open, win);
            HouseFront(root, info, rng, D, H("6ac458"), H("54ac48"), false, 0, 1);
            FacadeSign(root, "WILDWOOD ZOO", new Vector3(0, 4.3f, D / 2 + 0.22f), new Vector2(9.0f, 1.1f), C("2e5a34"), C("c8a050"), H("f8f0d0"), 0.85f);
            Label(root, "RAINFOREST HOUSE", new Vector3(0, 3.55f, D / 2 + 0.3f), 0, 0.42f, H("e8dcb0"));
            // ---- inside: the flooded forest tank fills the back wall, a Lake Malawi wall tank, a hex pillar, an Amazon tank
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(8.0f, 2.4f, 2.2f), frame = 0, stand = 4, standHeight = 0.35f, substrate = 1, background = 4, seed = rng.Next() }, pos = new Vector3(0, 0, -8.5f), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(3.6f, 1.6f, 1.2f), frame = 6, stand = 2, standHeight = 0.7f, substrate = 4, background = 2, seed = rng.Next() }, pos = new Vector3(-13.15f, 0, 2.5f), yaw = 90 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.8f, 2.2f, 1.8f), frame = 2, stand = 4, standHeight = 0.3f, substrate = 1, background = 0, shape = 3, seed = rng.Next() }, pos = new Vector3(0, 0, 1.5f), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(2.4f, 1.0f, 0.8f), frame = 1, stand = 1, standHeight = 0.8f, substrate = 5, background = 4, seed = rng.Next() }, pos = new Vector3(13.4f, 0, -2.0f), yaw = -90 });
            Label(root, "THE FLOODED FOREST", new Vector3(0, 3.75f, -D / 2 + 0.08f), 0, 0.5f, H("f0e4b0"));
            Label(root, "LAKE MALAWI", new Vector3(-W + 0.08f, 2.75f, 2.5f), 90, 0.3f, H("f0e4b0"));
            Label(root, "AMAZON", new Vector3(W - 0.08f, 2.4f, -2.0f), -90, 0.3f, H("f0e4b0"));
            // jungle: big plants in the corners and along the walls, vines from the ceiling, a log and some rocks
            var plantSpots = new[] { new Vector3(-12.6f, 0, -8.6f), new Vector3(12.6f, 0, -8.6f), new Vector3(-12.6f, 0, 8.4f), new Vector3(12.6f, 0, 8.4f), new Vector3(-5.6f, 0, -7.0f), new Vector3(5.6f, 0, -7.0f), new Vector3(-13.0f, 0, -4.2f), new Vector3(13.0f, 0, 3.0f), new Vector3(-3.6f, 0, 8.8f), new Vector3(3.6f, 0, 8.8f) };
            for (int i = 0; i < plantSpots.Length; i++)
            {
                var pm = JunglePlant(r, 1.4f + (float)r.NextDouble() * 1.2f, i % 3);
                var pot = new MB(); pot.Cylinder(Vector3.zero, 0.5f, 0.42f, 0.5f, 14, C("6a4a32")); pot.Cylinder(new Vector3(0, 0.46f, 0), 0.04f, 0.47f, 0.47f, 14, C("3a2a1a"));
                pot.Add(pm, new Vector3(0, 0.48f, 0), (float)r.NextDouble() * 360f);
                { var pbc = EnvArt.Obj("JunglePlant" + i, pot, root, plantSpots[i], 0, false).AddComponent<BoxCollider>(); pbc.center = new Vector3(0, 0.5f, 0); pbc.size = new Vector3(0.9f, 1.0f, 0.9f); }
            }
            Vines(root, r, -W + 1f, W - 1f, -4.5f, Hh, 14);
            Vines(root, r, -W + 1f, W - 1f, 4.5f, Hh, 10);
            {
                var log = new MB();
                log.Push(Vector3.zero, Quaternion.Euler(0, 0, 90)); log.Cylinder(new Vector3(0, -1.2f, 0), 2.4f, 0.32f, 0.26f, 12, C("6a4a2e")); log.Pop();
                log.Sphere(new Vector3(0.9f, 0.3f, 0), new Vector3(0.3f, 0.1f, 0.28f), C("4a8a3a"), 4, 8);
                EnvArt.Obj("Log", log, root, new Vector3(-6.8f, 0.3f, 6.6f), 15);
            }
            foreach (var bp in new[] { new Vector3(-3.2f, 0, -4.2f), new Vector3(3.2f, 0, -4.2f) })
                EnvArt.Obj("Bench", HouseArt.Bench(C("7a5a3a")), root, bp, 180);
            EnvArt.Obj("Desk", EnvArt.Desk(C("6a4a2a"), true), root, new Vector3(9.0f, 0, 7.0f), 180);
            Label(root, "INFO", new Vector3(9.0f, 2.3f, 7.4f), 180, 0.35f, H("f0e4b0"));
            {
                // a boardwalk across the floor from the door to the flooded forest
                var bw = new MB();
                for (float z = D / 2 - 0.4f; z > -6.6f; z -= 0.3f) if (z > 3.3f || z < -0.3f) bw.Box(new Vector3(0, 0.02f, z), new Vector3(2.4f, 0.04f, 0.26f), Mats.Shade(C("8a6a44"), 0.9f + (float)r.NextDouble() * 0.15f));
                EnvArt.Obj("Boardwalk", bw, root, Vector3.zero, 0, false);
            }
            PointLight(root, new Vector3(0, 5.0f, -5.5f), H("e8ffd8"), 16, 1.1f);
            PointLight(root, new Vector3(0, 5.0f, 4.0f), H("fff4dc"), 16, 0.9f);
            PointLight(root, new Vector3(-11.5f, 3.0f, 2.5f), H("a0d8ff"), 7, 0.6f);
            PointLight(root, new Vector3(11.5f, 3.0f, -2.0f), H("ffe0a0"), 7, 0.5f);
            info.customerPos = new Vector3(9.0f, 0, 7.9f); info.customerYaw = 180; info.customerLook = 18;
            info.visitSpots.AddRange(new[] { new Vector3(-3.0f, 0, -5.6f), new Vector3(2.6f, 0, -5.8f), new Vector3(0, 0, -4.6f), new Vector3(-10.4f, 0, 2.6f), new Vector3(-10.6f, 0, 0.6f),
                new Vector3(2.8f, 0, 3.6f), new Vector3(-2.6f, 0, 0.0f), new Vector3(10.6f, 0, -2.0f), new Vector3(0, 0, 7.0f), new Vector3(-6.0f, 0, 4.2f), new Vector3(6.0f, 0, -1.0f) });
            info.visitors = 6;
            info.music = 2;
        }

        // ------------------------------------------------------------------ 18: Sea Life Bay
        static void SeaLife(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("d8ecff"), 0.9f, new Vector3(45, 30, 0), H("6080b0"), H("203048"), H("3a80d0"), H("bce4ff"), H("405060"));
            var r = new System.Random(rng.Next());
            const float D = 26, W = 16, Hh = 8.5f, Top = 2.4f;
            var st = new RoomStyle { wallA = H("123048"), wallB = H("0e283e"), wallPattern = 0, floorA = H("1e2e3e"), floorB = H("16242f"), floorType = 1, height = Hh, trim = H("40c8e0"), wainscot = 0 };
            st.ext = new ExtStyle { wall = 2, wallC = H("eef4f6"), trim = H("2a8ab0"), roof = 1, parapet = 1.0f, door = H("1a6a9a"), plinth = H("7a8a94"), canopy = false, number = "47" };
            var open = new List<Vector4> { new Vector4(0, 0, 4.0f, 3.6f) };
            var win = new List<Vector4> { new Vector4(0, -10f, 3.0f, 2.6f), new Vector4(0, 10f, 3.0f, 2.6f), new Vector4(0, -5.4f, 2.0f, 2.6f), new Vector4(0, 5.4f, 2.0f, 2.6f) };
            Room(root, new Vector3(-W, 0, -D / 2), new Vector3(W, 0, D / 2), st, open, win);
            HouseFront(root, info, rng, D, H("72c464"), H("5cac54"), false, 0, 1);
            FacadeSign(root, "SEA LIFE BAY", new Vector3(0, 6.2f, D / 2 + 0.22f), new Vector2(12.0f, 1.8f), C("1a6a9a"), C("40c8e0"), Color.white, 1.35f);
            {
                // a wave mural along the base of the facade
                var wv = new MB();
                for (int i = 0; i < 64; i++)
                {
                    float x = -W - 0.2f + i * 0.51f;
                    if (Mathf.Abs(x) < 2.3f) continue; // the door
                    wv.Sphere(new Vector3(x, 0.95f + Mathf.Sin(i * 0.9f) * 0.12f, D / 2 + 0.16f), new Vector3(0.32f, 0.3f, 0.02f), i % 2 == 0 ? C("2a8ab0") : C("40c8e0"), 5, 8);
                }
                EnvArt.Obj("Waves", wv, root, Vector3.zero, 0, false);
            }
            // ---- the main tank: 14 x 4.6 x 4 m of ocean behind one front pane, a rock wall at the back
            const float tz = -10.6f, tw = 14f, td = 4f;
            float front = tz + td * 0.5f, side = tw * 0.5f;
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(tw, 4.6f, td), frame = 0, stand = 4, standHeight = 0.4f, substrate = 4, background = 2, water = Water.Salt, seed = rng.Next() }, pos = new Vector3(0, 0, tz), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.2f, 2.0f, 1.2f), frame = 5, stand = 4, standHeight = 0.4f, substrate = 3, background = 0, shape = 2, water = Water.Salt, seed = rng.Next() }, pos = new Vector3(12.9f, 0, 5.8f), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(2.6f, 0.45f, 1.3f), frame = 4, stand = 2, standHeight = 0.55f, substrate = 1, background = 0, water = Water.Salt, seed = rng.Next() }, pos = new Vector3(-13.1f, 0, 5.8f), yaw = 90 });
            Label(root, "THE BIG BLUE", new Vector3(0, 6.3f, -D / 2 + 0.08f), 0, 0.7f, H("bcecff"), true);
            Label(root, "JELLIES", new Vector3(W - 0.08f, 3.1f, 5.8f), -90, 0.3f, H("ffb8f0"), true);
            Label(root, "TOUCH POOL", new Vector3(-W + 0.08f, 2.2f, 5.8f), 90, 0.32f, H("bcecff"));
            // ---- the catwalk round the top half of the glass: in front, down both sides, stairs up at both ends
            Color32 steel = C("5a6470"), bar = C("7a8490"), chrome = C("c8d0d8"), stone = C("8a96a0");
            float gap = 0.15f, fz0 = front + gap, fz1 = front + 3.0f, sx0 = side + gap, sx1 = side + 3.3f, back = -D / 2 + 0.05f;
            Catwalk(root, "CatwalkFront", Rect.MinMaxRect(-sx1, fz0, sx1, fz1), Top, steel, bar, 1);
            Catwalk(root, "CatwalkL", Rect.MinMaxRect(-sx1, back, -sx0, fz0), Top, steel, bar, 3);
            Catwalk(root, "CatwalkR", Rect.MinMaxRect(sx0, back, sx1, fz0), Top, steel, bar, 2);
            float stairX = sx1 + 0.2f + 0.85f, stairFoot = fz1 + 5.2f;
            float run = 0;
            foreach (var sg in new[] { -1f, 1f })
            {
                run = Stairs(root, sg < 0 ? "StairsL" : "StairsR", new Vector3(sg * stairX, 0, stairFoot), 180, 1.7f, Top, 0.4f, C("6a7480"), C("2a3644"));
                float sTop = stairFoot - run;
                float lx0 = sg < 0 ? -(stairX + 0.95f) : sx1, lx1 = sg < 0 ? -sx1 : stairX + 0.95f;
                Catwalk(root, sg < 0 ? "LandingL" : "LandingR", Rect.MinMaxRect(lx0, fz0, lx1, Mathf.Max(fz1, sTop)), Top, steel, bar);
                float outer = sg * (stairX + 0.95f);
                Rail(root, new Vector3(sg * sx1, Top, fz0), new Vector3(outer, Top, fz0), true, chrome);              // landing front
                Rail(root, new Vector3(outer, Top, fz0), new Vector3(outer, Top, Mathf.Max(fz1, sTop)), true, chrome); // landing side
                Rail(root, new Vector3(sg * sx1, Top, back + 0.05f), new Vector3(sg * sx1, Top, fz0), true, chrome);  // side section outer edge
                foreach (var ex in new[] { stairX - 0.85f, stairX + 0.85f })                                         // both sides of the flight
                    Rail(root, new Vector3(sg * ex, 0, stairFoot), new Vector3(sg * ex, Top, sTop), false, chrome);
            }
            Rail(root, new Vector3(-sx1, Top, fz1), new Vector3(sx1, Top, fz1), true, chrome); // the front section's back edge
            // pillars under the catwalk (Default: people walk round them)
            var pil = new MB();
            foreach (var px in new[] { -sx1 + 0.15f, -5f, 0f, 5f, sx1 - 0.15f }) pil.Cylinder(new Vector3(px, 0, fz1 - 0.15f), Top - 0.2f, 0.09f, 0.09f, 10, steel);
            foreach (var sg in new[] { -1f, 1f }) foreach (var pz in new[] { back + 0.25f, (back + fz0) * 0.5f }) pil.Cylinder(new Vector3(sg * (sx1 - 0.15f), 0, pz), Top - 0.2f, 0.09f, 0.09f, 10, steel);
            var pgo = EnvArt.Obj("CatwalkPillars", pil, root, Vector3.zero, 0, false);
            foreach (var px in new[] { -sx1 + 0.15f, -5f, 0f, 5f, sx1 - 0.15f }) { var bc = pgo.AddComponent<BoxCollider>(); bc.center = new Vector3(px, Top * 0.5f, fz1 - 0.15f); bc.size = new Vector3(0.22f, Top, 0.22f); }
            foreach (var sg in new[] { -1f, 1f }) foreach (var pz in new[] { back + 0.25f, (back + fz0) * 0.5f }) { var bc = pgo.AddComponent<BoxCollider>(); bc.center = new Vector3(sg * (sx1 - 0.15f), Top * 0.5f, pz); bc.size = new Vector3(0.22f, Top, 0.22f); }
            foreach (var sg in new[] { -1f, 1f })
            {
                var gan = new MB();
                foreach (var ex in new[] { -0.9f, 0.9f }) gan.Cylinder(new Vector3(ex, 0, 0), 3.0f, 0.045f, 0.045f, 8, steel);
                gan.Box(new Vector3(0, 2.72f, 0), new Vector3(1.9f, 0.38f, 0.04f), C("ffd23f"));
                gan.Box(new Vector3(0, 2.72f, 0.025f), new Vector3(1.8f, 0.3f, 0.01f), C("1e2630"));
                EnvArt.Obj("StaffSign", gan, root, new Vector3(sg * stairX, 0, stairFoot + 0.25f), 0, false);
                Label(root, "STAFF: GLASS CLEANING", new Vector3(sg * stairX, 2.72f, stairFoot + 0.285f), 0, 0.17f, H("ffd23f"));
            }
            // ---- the whale hanging from the ceiling
            {
                var wh = new MB();
                Color32 skin = C("4a6a8a"), belly = C("c8d4dc");
                wh.Push(new Vector3(-1.0f, 6.5f, 3.2f), Quaternion.Euler(0, 105, -4));
                wh.Sphere(Vector3.zero, new Vector3(1.5f, 1.25f, 4.2f), skin, 12, 18);
                wh.Sphere(new Vector3(0, -0.35f, 0.6f), new Vector3(1.3f, 0.95f, 3.4f), belly, 10, 16);
                wh.Sphere(new Vector3(0, 0.1f, -4.0f), new Vector3(0.72f, 0.6f, 1.9f), skin, 8, 12);
                foreach (var sg in new[] { -1f, 1f })
                {
                    wh.Push(new Vector3(sg * 0.85f, 0.15f, -5.85f), Quaternion.Euler(0, sg * 20f, 0));
                    wh.Sphere(Vector3.zero, new Vector3(1.0f, 0.08f, 0.5f), skin, 6, 10);
                    wh.Pop();
                    wh.Push(new Vector3(sg * 1.3f, -0.55f, 1.4f), Quaternion.Euler(0, sg * -25f, sg * -30f));
                    wh.Sphere(new Vector3(sg * 0.9f, 0, 0), new Vector3(1.2f, 0.07f, 0.4f), skin, 6, 10);
                    wh.Pop();
                    wh.Sphere(new Vector3(sg * 1.06f, 0.08f, 2.85f), 0.12f, C("1a1a22"), 6, 8);
                    wh.Cylinder(new Vector3(0, 0.9f, sg * 2.2f), 2.0f, 0.012f, 0.012f, 4, C("2a2a30"));
                }
                for (int k = -3; k <= 3; k++) wh.Box(new Vector3(k * 0.16f, -1.2f, 2.0f), new Vector3(0.04f, 0.05f, 2.0f), C("e8eef2"));
                wh.Pop();
                EnvArt.Obj("Whale", wh, root, Vector3.zero, 0, false);
            }
            // ---- benches facing the glass, the ticket desk, plush whales for sale, blue light
            foreach (var bx in new[] { -4.2f, 4.2f }) EnvArt.Obj("Bench", HouseArt.Bench(C("3a4a5a")), root, new Vector3(bx, 0, fz1 + 3.0f), 180);
            EnvArt.Obj("Bench3", HouseArt.Bench(C("3a4a5a")), root, new Vector3(0, 0, fz1 + 4.6f), 180);
            EnvArt.Obj("TicketDesk", EnvArt.Counter(3.2f, C("1a6a9a"), C("e8eef2")), root, new Vector3(9.4f, 0, 10.6f), 180);
            Label(root, "TICKETS", new Vector3(9.4f, 2.4f, 11.2f), 180, 0.4f, H("bcecff"), true);
            {
                var plush = new MB();
                for (int k = 0; k < 9; k++)
                {
                    var p = new Vector3(-1.1f + (k % 3) * 1.1f, 0.175f + (k / 3) * 0.653f, 0.05f);
                    Color32 pc = k % 3 == 0 ? C("5a8ac0") : k % 3 == 1 ? C("f08aa0") : C("f0c040");
                    plush.Sphere(p, new Vector3(0.2f, 0.14f, 0.13f), pc, 6, 8); plush.Sphere(p + new Vector3(0.2f, 0.04f, 0), new Vector3(0.05f, 0.1f, 0.03f), pc, 4, 6);
                }
                plush.Add(EnvArt.Shelf(new Vector3(3.4f, 2.0f, 0.4f), C("e8eef2"), 3, r, false), Vector3.zero, 0);
                EnvArt.Obj("GiftShelf", plush, root, new Vector3(-W + 0.22f, 0, 10.4f), 90);
            }
            {
                // floor lights along the path to the big blue
                var fl = new MB();
                for (int k = 0; k < 12; k++) foreach (var sg in new[] { -1f, 1f }) fl.Cylinder(new Vector3(sg * 1.6f, 0, D / 2 - 1.5f - k * 1.0f), 0.02f, 0.06f, 0.06f, 8, G("60d8ff"));
                EnvArt.Obj("FloorLights", fl, root, Vector3.zero, 0, false);
            }
            {
                // a whale tail breaking the lawn out front
                var tail = new MB();
                tail.Cylinder(Vector3.zero, 0.35f, 1.1f, 1.2f, 18, stone);
                tail.Cylinder(new Vector3(0, 0.35f, 0), 1.5f, 0.3f, 0.16f, 12, C("3a5a7a"));
                foreach (var sg in new[] { -1f, 1f })
                {
                    tail.Push(new Vector3(0, 1.85f, 0), Quaternion.Euler(0, 0, sg * -28f));
                    tail.Sphere(new Vector3(sg * 0.72f, 0, 0), new Vector3(0.82f, 0.26f, 0.07f), C("3a5a7a"), 6, 10);
                    tail.Pop();
                }
                EnvArt.Obj("WhaleTail", tail, root, new Vector3(9.5f, 0, D / 2 + 4.2f), 15);
            }
            PointLight(root, new Vector3(0, 4.5f, front + 2.5f), H("60c0ff"), 20, 1.3f);
            PointLight(root, new Vector3(0, 7.0f, 4.0f), H("d8ecff"), 20, 1.0f);
            PointLight(root, new Vector3(12.0f, 3.0f, 5.8f), H("ff9ae8"), 8, 0.9f);
            PointLight(root, new Vector3(-12.0f, 3.0f, 5.8f), H("60d8ff"), 8, 0.7f);
            PointLight(root, new Vector3(0, 3.6f, front + 0.9f), H("a0e0ff"), 9, 0.6f);
            info.customerPos = new Vector3(9.4f, 0, 11.5f); info.customerYaw = 180; info.customerLook = 19;
            info.visitSpots.AddRange(new[] { new Vector3(-5f, 0, fz1 + 1.2f), new Vector3(0, 0, fz1 + 1.4f), new Vector3(5f, 0, fz1 + 1.0f), new Vector3(-2.5f, 0, fz1 + 4.5f), new Vector3(2.5f, 0, fz1 + 5.5f),
                new Vector3(11.0f, 0, 4.6f), new Vector3(-11.2f, 0, 4.4f), new Vector3(0, 0, 8.0f), new Vector3(-7f, 0, 6f), new Vector3(6f, 0, 3f),
                new Vector3(-3f, 0, front + 0.75f), new Vector3(4f, 0, front + 0.75f) });
            info.visitors = 8;
            info.music = 4;
        }
    }
}
