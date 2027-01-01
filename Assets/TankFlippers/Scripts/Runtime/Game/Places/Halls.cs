using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What stands in the middle of the big halls where the work is (the villa's fountain, the lab's tube, the farm's tubs, the
    /// octopus slide, …) and in the staff rooms of the ocean park. Called after a place was built, just before <see cref="Dress"/>.
    /// Draws no number from the shared seed. Models: Tools/blender/h_halls.py, h_halls2.py. Check: `-tf_test rooms`.</summary>
    public static partial class Locations
    {
        /// <summary>One solid part of a piece, in its own space: middle x and z, width, depth, height, from which height on.</summary>
        static GameObject Solid(this GameObject go, float x, float z, float w, float d, float h, float y = 0)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(x, y + h * 0.5f, z);
            bc.size = new Vector3(w, h, d);
            return go;
        }

        /// <summary>A round solid part: three boxes make a hexagon.</summary>
        static GameObject Round(this GameObject go, float x, float z, float r, float h, float y = 0)
        {
            for (int i = 0; i < 3; i++)
            {
                var c = new GameObject("Round");
                c.transform.SetParent(go.transform, false);
                c.transform.localPosition = new Vector3(x, y + h * 0.5f, z);
                c.transform.localRotation = Quaternion.Euler(0, i * 60f, 0);
                c.AddComponent<BoxCollider>().size = new Vector3(r * 1.9f, h, r * 1.1f);
            }
            return go;
        }

        static void Halls(int loc, Transform root)
        {
            switch (loc)
            {
                case 6:
                case 15: VillaHall(root); break;
                case 7: LabHall(root); break;
                case 8: FarmHall(root); break;
                case 9: OceanHall(root); break;
                case 10: LightHall(root); break;
                case 11: SplashHall(root); break;
                case 16: ManorHall(root); break;
                case 17: ZooHall(root); break;
            }
        }

        // ------------------------------------------------------------------ the pieces with the shape of what is solid about them
        static GameObject Piano(Transform root, float x, float z, float yaw) =>
            Piece(root, "HPiano", new Vector3(x, 0, z), yaw).Solid(0, 0.1f, 1.5f, 1.45f, 1.0f).Solid(-0.35f, -0.85f, 0.75f, 0.6f, 1.0f)
                .Solid(0, 1.2f, 0.74f, 0.34f, 0.52f);

        static GameObject Dining(Transform root, float x, float z, float yaw) =>
            Piece(root, "HDining", new Vector3(x, 0, z), yaw).Solid(0, 0, 2.66f, 1.08f, 0.78f).Solid(0, 0.8f, 2.12f, 0.46f, 1.15f)
                .Solid(0, -0.8f, 2.12f, 0.46f, 1.15f);

        /// <summary>A wing chair with its footstool; `old` = the mended one.</summary>
        static GameObject Armchair(Transform root, float x, float z, float yaw, bool old = false) =>
            Piece(root, old ? "HArmchairB" : "HArmchair", new Vector3(x, 0, z), yaw).Solid(0, 0, 0.94f, 0.82f, 1.2f)
                .Solid(0, 0.82f, 0.56f, 0.4f, 0.39f);

        static GameObject Sub(Transform root, float x, float z, float yaw) =>
            Piece(root, "HSub", new Vector3(x, 0, z), yaw).Solid(-0.05f, 0, 2.7f, 1.4f, 1.65f).Solid(1.35f, 0.45f, 0.4f, 0.6f, 1.1f);

        /// <summary>The round desk; its open side is local -z.</summary>
        static GameObject InfoDesk(Transform root, float x, float z, float yaw, float s)
        {
            var go = Piece(root, "HInfo", new Vector3(x, 0, z), yaw, s).Round(0, 0, 0.32f, 1.8f);
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Deg2Rad * (-35f + i * 41.5f);
                var c = new GameObject("Desk");
                c.transform.SetParent(go.transform, false);
                c.transform.localPosition = new Vector3(Mathf.Cos(a) * 1.3f, 0.52f, Mathf.Sin(a) * 1.3f);
                c.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                c.AddComponent<BoxCollider>().size = new Vector3(0.42f, 1.05f, 0.98f);
            }
            return go;
        }

        static GameObject Gifts(Transform root, float x, float z, float yaw) =>
            Piece(root, "HGifts", new Vector3(x, 0, z), yaw).Round(0, 0, 0.76f, 2.0f);

        static GameObject FryPool(Transform root, float x, float z, float yaw) =>
            Piece(root, "HTub", new Vector3(x, 0, z), yaw).Round(0, 0, 1.15f, 0.86f).Solid(1.2f, -0.1f, 0.2f, 0.2f, 1.9f)
                .Solid(-1.2f, -0.1f, 0.2f, 0.2f, 1.9f);

        static GameObject Pallet(Transform root, float x, float z, float yaw) =>
            Piece(root, "HPallet", new Vector3(x, 0, z), yaw).Solid(0, 0, 1.24f, 1.04f, 1.12f);

        static GameObject Packing(Transform root, float x, float z, float yaw) =>
            Piece(root, "HPacking", new Vector3(x, 0, z), yaw).Solid(0, 0, 2.3f, 0.8f, 1.05f);

        static GameObject LabIsland(Transform root, float x, float z, float yaw) =>
            Piece(root, "HLabBench", new Vector3(x, 0, z), yaw).Solid(0, 0, 2.4f, 0.95f, 1.2f);

        static GameObject Bottles(Transform root, float x, float z, float yaw) =>
            Piece(root, "HBottles", new Vector3(x, 0, z), yaw).Solid(0.03f, 0, 1.95f, 0.5f, 1.1f);

        static GameObject Server(Transform root, float x, float z, float yaw) =>
            Piece(root, "HServer", new Vector3(x, 0, z), yaw).Solid(0, 0, 0.95f, 0.72f, 1.95f);

        // ------------------------------------------------------------------ the big rooms of the fine houses (Wing in Houses.cs)
        /// <summary>What goes into a kitchen, bedroom or bathroom that is wider than usual. `doorR` = the door is in the right half,
        /// `end` = the room has a side window.</summary>
        static void BigRoom(Transform root, RoomKind kind, float x0, float x1, float z0, float z1, bool doorR, bool end)
        {
            float w = x1 - x0;
            switch (kind)
            {
                case RoomKind.Kitchen:
                    if (w < 5f) break;
                    Piece(root, "HIsland", new Vector3((x0 + x1) * 0.5f, 0, z0 + 2.15f), 0).Solid(0, 0, 1.84f, 0.9f, 0.95f)
                        .Solid(0, 0.62f, 1.2f, 0.36f, 0.66f);
                    break;
                case RoomKind.Bedroom:
                    if (w < 5f || end) break;
                    Piece(root, "HDresser", new Vector3(x0 + 0.26f, 0, z0 + 1.7f), 90).Solid(0, 0, 1.24f, 0.48f, 0.8f)
                        .Solid(0, 0.58f, 0.4f, 0.4f, 0.45f);
                    Armchair(root, x1 - 0.66f, z0 + 1.5f, -25);
                    if (w < 7f) break;
                    Piece(root, "HCart", new Vector3(x1 - 0.3f, 0, z0 + 3.1f), -90).Solid(0, 0, 0.95f, 0.5f, 1.0f);
                    Armchair(root, x0 + 1.75f, z1 - 0.75f, 150);
                    break;
                case RoomKind.Bath:
                    // (the basin's side: left if the door is in the left half)
                    float s = doorR ? x1 - 0.21f : x0 + 0.21f;
                    Piece(root, "HLinen", new Vector3(s, 0, z0 + 1.35f), doorR ? -90 : 90, 1f, Box(1.0f, 1.75f, 0.4f));
                    if (w < 5f) break;
                    Piece(root, "HLounger", new Vector3(doorR ? x0 + 1.06f : x1 - 1.06f, 0, z0 + 3.35f), doorR ? 90 : -90)
                        .Solid(0, 0.05f, 0.74f, 1.9f, 0.6f);
                    break;
            }
        }

        // ------------------------------------------------------------------ 6: the villa
        static void VillaHall(Transform root)
        {
            Piece(root, "HFountain", new Vector3(0, 0, -1.7f), 0).Round(0, 0, 0.97f, 0.47f).Round(0, 0, 0.42f, 1.2f);
            Dining(root, -4.9f, -0.55f, 90);
            Piano(root, 4.7f, -2.35f, -35);
            Piece(root, "HCart", new Vector3(3.3f, 0, 5.55f), 180).Solid(0, 0, 0.95f, 0.5f, 1.0f);
            Armchair(root, -6.15f, 3.55f, 100);
        }

        // ------------------------------------------------------------------ 7: Dr. Kraken's lab
        static void LabHall(Transform root)
        {
            Piece(root, "HTube", new Vector3(0.5f, 0, 0.35f), 40).Round(0, 0, 0.84f, 2.7f);
            LabIsland(root, -2.9f, -0.95f, 180);
            Piece(root, "HMech", new Vector3(-1.75f, 0, 2.95f), 8).Solid(-0.05f, 0, 2.3f, 0.86f, 1.4f);
            Server(root, -5.63f, -3.05f, 90);
            Plate(root, "PROJECT MACKEREL\nDO NOT PET", new Vector3(-0.85f, 0.95f, 4.93f), 180, new Vector2(1.5f, 0.42f), C("ffd23a"), Ink,
                0.12f);
            PointLight(root, new Vector3(0.5f, 1.6f, 1.8f), H("50d0ff"), 5f, 1.2f);
            PointLight(root, new Vector3(-2.9f, 1.9f, -0.4f), H("ffe8c0"), 3.5f, 0.8f);
        }

        // ------------------------------------------------------------------ 8: the fish farm
        static void FarmHall(Transform root)
        {
            FryPool(root, -6.0f, 0.7f, 0);
            FryPool(root, -3.2f, 0.7f, 0);
            FryPool(root, 1.5f, 0.8f, 0);
            Pallet(root, 5.7f, -0.7f, 12);
            Piece(root, "HSorter", new Vector3(-5.1f, 0, 4.3f), 0).Solid(0, 0, 4.2f, 0.78f, 0.95f).Solid(-0.1f, 0, 0.5f, 0.96f, 1.72f)
                .Solid(1.1f, 0.95f, 1.75f, 0.52f, 0.5f);
            Piece(root, "HForklift", new Vector3(4.6f, 0, 6.0f), 18).Solid(-0.5f, 0, 1.3f, 1.12f, 2.0f).Solid(0.75f, 0, 0.9f, 0.86f, 0.62f,
                0.44f);
            Packing(root, 8.55f, 1.75f, -90);
            Pallet(root, 8.15f, 4.35f, -90);
            Pallet(root, 7.95f, 5.75f, 80);
            Plate(root, "SMALL · MEDIUM · CHONK", new Vector3(-5.1f, 2.9f, 7.99f), 180, new Vector2(3.3f, 0.42f), C("ffd23a"), Ink, 0.24f);
        }

        // ------------------------------------------------------------------ 9: the oceanarium
        static void OceanHall(Transform root)
        {
            Piece(root, "HTouch", new Vector3(0, 0, 2.7f), 0).Solid(0, 0, 2.9f, 2.0f, 0.55f);
            InfoDesk(root, 5.4f, 6.2f, 180, 0.85f);
            Gifts(root, -7.7f, -0.7f, 100);
            Sub(root, 8.35f, -0.1f, 100);
            Plate(root, "HMS UNSINKABLE\n(SANK 1974, 1975, 1981)", new Vector3(9.99f, 3.5f, 0.3f), -90, new Vector2(2.7f, 0.62f),
                C("40c0ff"),
                H("0e2c44"), 0.18f);
        }

        // ------------------------------------------------------------------ 10: the lighthouse
        static void LightHall(Transform root)
        {
            Piece(root, "HLens", new Vector3(-1.15f, 0, -0.45f), 35).Round(0, 0, 0.66f, 1.95f);
            PointLight(root, new Vector3(-0.6f, 1.3f, 0.5f), H("ffe8b0"), 4.5f, 1.3f);
            Armchair(root, -3.1f, 1.95f, 105, true);
            Piece(root, "HCargo", new Vector3(3.5f, 0, -1.4f), -90).Solid(-0.42f, 0, 0.8f, 0.8f, 0.78f).Solid(0.42f, -0.1f, 0.62f, 0.62f,
                0.8f)
                .Solid(-0.46f, -0.04f, 0.5f, 0.5f, 0.48f, 0.77f);
            Piece(root, "HChart", new Vector3(2.0f, 0, 3.52f), 180).Solid(0, 0, 1.5f, 0.78f, 0.95f).Solid(0.98f, 0, 0.3f, 0.3f, 0.7f);
            WovenRug(root, "persian", 2.3f, new Vector3(2.0f, 0, 0.95f), 90);
        }

        // ------------------------------------------------------------------ 11: Splashtopia
        static void SplashHall(Transform root)
        {
            Piece(root, "HSlide", new Vector3(-6.6f, 0, 2.3f), -78).Round(-0.5f, 0, 0.95f, 3.1f).Solid(1.0f, 0, 1.3f, 0.8f, 1.6f)
                .Round(2.15f, 0, 0.97f, 0.28f);
            Piece(root, "HDuck", new Vector3(0.7f, 0, 1.9f), -12).Round(0, -0.05f, 1.0f, 2.3f);
            Piece(root, "HPicnic", new Vector3(5.2f, 0, 6.9f), 0).Round(0, 0, 0.64f, 0.75f);
            Piece(root, "HPicnic", new Vector3(-3.0f, 0, 7.0f), 30).Round(0, 0, 0.64f, 0.75f);
            Piece(root, "HPicnic", new Vector3(8.6f, 0, 4.9f), 50).Round(0, 0, 0.64f, 0.75f);
            Piece(root, "HIceCart", new Vector3(11.3f, 0, 5.1f), -90).Solid(0, 0, 1.5f, 0.86f, 1.0f).Solid(0, -0.32f, 1.4f, 0.1f, 2.0f);
            for (int i = 0; i < 3; i++)
                Piece(root, "HLounger", new Vector3(10.85f, 0, -0.9f + i * 1.45f), -90).Solid(0, 0.05f, 0.74f, 1.9f, 0.6f);
            Piece(root, "HLinen", new Vector3(-11.79f, 0, 3.3f), 90, 1f, Box(1.0f, 1.75f, 0.4f));
            Piece(root, "RRings", new Vector3(-11.4f, 0, -0.9f), 90, 1f, Box(1.4f, 1.0f, 0.8f));
            Piece(root, "RRings", new Vector3(4.6f, 0, -0.9f), 25, 1f, Box(1.4f, 1.0f, 0.8f));
            // behind the railing: lunch for what lives in the tank, and what keeps 80,000 litres clean
            Pallet(root, 8.1f, -6.4f, -8);
            Piece(root, "RSacks", new Vector3(-8.4f, 0, -6.8f), 80, 1f, Box(1.3f, 0.66f, 0.95f));
            Piece(root, "RPumps", new Vector3(-11.55f, 0, -6.6f), 90, 1f, Box(2.6f, 1.75f, 0.84f));
            Piece(root, "RPumps", new Vector3(11.55f, 0, -7.7f), -90, 1f, Box(2.6f, 1.75f, 0.84f));
            Plate(root, "HOLD YOUR BREATH.\nDO NOT HOLD THE OCTOPUS.", new Vector3(-11.99f, 4.6f, 2.4f), 90, new Vector2(4.4f, 0.95f),
                C("ff60a0"), Color.white, 0.28f);
        }

        // ------------------------------------------------------------------ 16: Castellane Manor
        static void ManorHall(Transform root)
        {
            Piano(root, 7.2f, 5.3f, -150);
            Dining(root, 6.3f, -0.4f, 90);
            Armchair(root, -9.3f, -2.7f, 70);
            Armchair(root, -9.3f, -0.7f, 110);
            Piece(root, "HCart", new Vector3(10.55f, 0, 2.9f), -90).Solid(0, 0, 0.95f, 0.5f, 1.0f);
        }

        // ------------------------------------------------------------------ 17: the Rainforest House
        static void ZooHall(Transform root)
        {
            Piece(root, "HTreeSeat", new Vector3(-7.4f, 0, 0.5f), -35).Round(0, 0, 0.45f, 3.4f).Round(0, 0, 1.38f, 0.48f);
            Piece(root, "HTreeSeat", new Vector3(8.5f, 0, -2.7f), 200).Round(0, 0, 0.45f, 3.4f).Round(0, 0, 1.38f, 0.48f);
            Piece(root, "HClass", new Vector3(7.2f, 0, 2.7f), 20).Round(0, 0, 0.68f, 0.53f).Round(0, 0, 1.1f, 0.38f);
            Gifts(root, -3.6f, 6.6f, 0);
            Piece(root, "HPicnic", new Vector3(3.5f, 0, 6.5f), 15).Round(0, 0, 0.64f, 0.75f);
            Piece(root, "HEggs", new Vector3(-10.2f, 0, 6.4f), 165).Solid(0, 0, 2.0f, 0.68f, 1.05f);
            Plate(root, "WHOSE EGG IS THIS?", new Vector3(-10.2f, 0, 6.4f) + Quaternion.Euler(0, 165, 0) * new Vector3(0, 0.98f, -0.258f),
                165,
                new Vector2(1.7f, 0.2f), C("ffd23a"), Ink, 0.13f);
        }
    }
}
