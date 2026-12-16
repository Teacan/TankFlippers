using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    public class TankSlot { public TankSpec spec; public Vector3 pos; public float yaw; }

    public class LocInfo
    {
        public string name;
        public Vector3[] spawns = new Vector3[4];
        public float spawnYaw;
        public Vector3 van; public float vanYaw;
        public List<TankSlot> tankSlots = new List<TankSlot>();
        public Vector3 customerPos; public float customerYaw; public int customerLook;
        public Vector3 bucketPos, trashPos, deliveryPos, sellPos, benchPos;
        public Bounds placeArea;
        /// <summary>Root-local zones (doorways) where no tank may stand.</summary>
        public List<Bounds> keepClear = new List<Bounds>();
        /// <summary>Moves a tank footprint (root-local centre, half width) sideways out of any keep-clear zone.</summary>
        public Vector3 ClearOfDoors(Vector3 pos, float half)
        {
            foreach (var b in keepClear)
            {
                var e = b; e.Expand(new Vector3(half * 2f, 0, half * 2f));
                if (!e.Contains(new Vector3(pos.x, b.center.y, pos.z))) continue;
                float left = e.min.x - 0.05f, right = e.max.x + 0.05f;
                pos.x = Mathf.Abs(pos.x - left) < Mathf.Abs(pos.x - right) ? left : right;
            }
            return pos;
        }
        public bool BlocksDoor(Vector3 pos, float half)
        {
            foreach (var b in keepClear) { var e = b; e.Expand(new Vector3(half * 2f, 0, half * 2f)); if (e.Contains(new Vector3(pos.x, b.center.y, pos.z))) return true; }
            return false;
        }
        public int music;
        public Vector3 shopperDoor, shopperInside;
        /// <summary>Water trailer hose reels (root-local): [0] fresh, [1] salt. hoseLen = how far a hose unrolls.</summary>
        public Vector3[] hoseReels;
        public float hoseLen = 30f;
    }

    public class LocDef
    {
        public int id; public string name, blurb, client; public int level; public Water water; public int look;
        public bool salt => water == Water.Salt;
    }

    public enum IK : byte { Van, SellBin, Bench, Trash, Customer, Computer, Door, SupplyShelf, Bed, Hose }

    public class Interact : MonoBehaviour
    {
        public IK kind; public int id;
        public string Prompt
        {
            get
            {
                switch (kind)
                {
                    case IK.Van: return World.I != null && World.I.locId == 0 ? "Van: travel to a job" : "Van: finish job & drive home";
                    case IK.SellBin: return "Sell bin: drop items or fish to sell";
                    case IK.Bench: return "Repair bench: put a broken part here";
                    case IK.Trash: return "Trash: throw junk away";
                    case IK.Customer: return "Talk";
                    case IK.Computer: return "Shop computer: order supplies";
                    case IK.SupplyShelf: return "Supply shelf";
                    case IK.Bed: return "Sleep until tomorrow";
                    case IK.Hose: return id == 1 ? "Grab the SALT water hose" : "Grab the FRESH water hose";
                    default: return "Use";
                }
            }
        }
    }

    public static class Locations
    {
        public static readonly List<LocDef> Defs = new List<LocDef>
        {
            new LocDef { id = 0, name = "Barnaby's Bubbles", blurb = "Your aquarium shop. Home sweet home.", client = "", level = 1 },
            new LocDef { id = 1, name = "Grandma Edna's Apartment", blurb = "A cosy flat that smells of biscuits. The goldfish are 30 years old.", client = "Grandma Edna", level = 1, water = Water.Fresh, look = 1 },
            new LocDef { id = 2, name = "Dorm Room 4B", blurb = "A student's nano tank. Contains fish, socks and regret.", client = "Kevin (Student)", level = 1, water = Water.Fresh, look = 2 },
            new LocDef { id = 3, name = "Dr. Molar's Dental Office", blurb = "The waiting room tank. Patients stare at it while screaming.", client = "Dr. Molar", level = 2, water = Water.Fresh, look = 3 },
            new LocDef { id = 4, name = "Pemberton House", blurb = "Suburban family, two tanks, three kids, zero cleaning.", client = "Mrs. Pemberton", level = 2, water = Water.Fresh, look = 4 },
            new LocDef { id = 5, name = "Sushi Zen", blurb = "A restaurant with a saltwater tank. The fish are VERY nervous.", client = "Chef Takumi", level = 3, water = Water.Salt, look = 5 },
            new LocDef { id = 6, name = "Villa Goldfinch", blurb = "Old money, gold frames, rare fish. Don't touch the statues.", client = "Lady Goldfinch", level = 4, water = Water.Fresh, look = 6 },
            new LocDef { id = 7, name = "Dr. Kraken's Basement Lab", blurb = "Glowing tanks. Strange fish. Do not read the labels.", client = "Dr. Kraken", level = 5, water = Water.Salt, look = 7 },
            new LocDef { id = 8, name = "BigFin Fish Farm", blurb = "Industrial breeding tanks. Lots of fish, lots of muck.", client = "Farmer Bertha", level = 6, water = Water.Fresh, look = 8 },
            new LocDef { id = 9, name = "Oceanarium City Aquarium", blurb = "The big leagues. A public reef display with a crowd watching.", client = "Curator Ines", level = 7, water = Water.Salt, look = 9 },
            new LocDef { id = 10, name = "Haunted Lighthouse", blurb = "The keeper vanished in 1887. His tank did not.", client = "The Keeper (?)", level = 8, water = Water.Salt, look = 10 },
            new LocDef { id = 11, name = "Splashtopia Mega Tank", blurb = "The theme park's legendary mega tank. Home of the Leviathan Guppy.", client = "Gillbert Sharkowitz", level = 9, water = Water.Salt, look = 11 },
        };

        public static LocDef Def(int id) => id >= 0 && id < Defs.Count ? Defs[id] : Defs[0];

        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));
        static Color H(string h) => Mats.Hex(h);

        public static LocInfo Build(int loc, int seed, Transform root)
        {
            var rng = new System.Random(seed * 31 + loc);
            roomRects.Clear();
            var info = new LocInfo { name = Def(loc).name };
            switch (loc)
            {
                case 0: Shop(root, info, rng); break;
                case 1: Edna(root, info, rng); break;
                case 2: Dorm(root, info, rng); break;
                case 3: Dentist(root, info, rng); break;
                case 4: Pemberton(root, info, rng); break;
                case 5: Sushi(root, info, rng); break;
                case 6: Villa(root, info, rng); break;
                case 7: Lab(root, info, rng); break;
                case 8: Farm(root, info, rng); break;
                case 9: Oceanarium(root, info, rng); break;
                case 10: Lighthouse(root, info, rng); break;
                default: Splashtopia(root, info, rng); break;
            }
            info.hoseReels = new[] { TrailerReel(info.van, info.vanYaw, 0), TrailerReel(info.van, info.vanYaw, 1) };
            float far = 0;
            foreach (var ts in info.tankSlots) far = Mathf.Max(far, Vector3.Distance(ts.pos, info.hoseReels[0]));
            if (loc == 0)
            {
                var pa = info.placeArea;
                foreach (var cx in new[] { pa.min.x, pa.max.x }) foreach (var cz in new[] { pa.min.z, pa.max.z }) far = Mathf.Max(far, Vector3.Distance(new Vector3(cx, 0, cz), info.hoseReels[0]));
            }
            info.hoseLen = Mathf.Clamp(far * 1.6f + 10f, 26f, 75f);
            return info;
        }

        // ------------------------------------------------------------------ shared pieces
        /// <summary>Footprints of every room built this location, so outdoor trees never grow indoors.</summary>
        static readonly List<Rect> roomRects = new List<Rect>();

        static GameObject Room(Transform root, Vector3 min, Vector3 max, RoomStyle st, List<Vector4> openings = null, List<Vector4> windows = null)
        {
            roomRects.Add(Rect.MinMaxRect(min.x - 1.6f, min.z - 1.6f, max.x + 1.6f, max.z + 1.6f));
            return EnvArt.Room(root, min, max, st, openings, windows);
        }

        static bool InsideRoom(float x, float z)
        {
            foreach (var r in roomRects) if (r.Contains(new Vector2(x, z))) return true;
            return false;
        }
        static void Outside(Transform root, Vector3 center, Vector2 size, Color grassA, Color grassB, System.Random rng, bool trees = true, bool night = false)
        {
            var mb = new MB();
            mb.Box(center + new Vector3(0, -0.06f, 0), new Vector3(size.x, 0.1f, size.y), new Color32(255, 255, 255, 255));
            var tex = Tex.Noisy(grassA, grassB, 6f, 11, "grass" + ColorUtility.ToHtmlStringRGB(grassA));
            var m = Mats.Toon(Color.white, tex, false, 0.1f, 0.02f, "grass" + ColorUtility.ToHtmlStringRGB(grassA));
            m.SetTextureScale(Mats._BaseMap, new Vector2(0.5f, 0.5f));
            var g = Mats.MakeObj("Ground", mb.ToMesh("ground"), m, root);
            g.AddComponent<BoxCollider>();
            // road
            var road = new MB();
            road.Box(center + new Vector3(0, -0.005f, size.y * 0.5f - 3f), new Vector3(size.x, 0.01f, 5f), C("5a5a64"));
            for (float x = -size.x * 0.5f + 1; x < size.x * 0.5f; x += 3f) road.Box(center + new Vector3(x, 0.001f, size.y * 0.5f - 3f), new Vector3(1.4f, 0.01f, 0.15f), C("f0f0e0"));
            EnvArt.Obj("Road", road, root, Vector3.zero, 0, false);
            if (trees)
            {
                for (int i = 0; i < 14; i++)
                {
                    float x = center.x + ((float)rng.NextDouble() - 0.5f) * size.x;
                    float z = center.z + ((float)rng.NextDouble() - 0.5f) * size.y;
                    if (Mathf.Abs(x - center.x) < size.x * 0.32f && Mathf.Abs(z - center.z) < size.y * 0.32f) continue;
                    if (InsideRoom(x, z)) continue;
                    if (z > center.z + size.y * 0.5f - 6f) continue;
                    EnvArt.Obj("Tree", Tree(rng, night), root, new Vector3(x, 0, z), (float)rng.NextDouble() * 360);
                }
            }
        }

        public static MB Tree(System.Random rng, bool dark = false)
        {
            var mb = new MB();
            float h = 2.2f + (float)rng.NextDouble() * 1.6f;
            mb.Cylinder(Vector3.zero, h * 0.55f, 0.16f, 0.11f, 8, C("7a5234"));
            Color32 leaf = dark ? C("2e5a48") : (rng.NextDouble() < 0.5 ? C("5fb84a") : C("7ac850"));
            mb.Sphere(new Vector3(0, h * 0.62f, 0), new Vector3(1.1f, 0.9f, 1.1f) * (0.8f + (float)rng.NextDouble() * 0.3f), leaf, 7, 10);
            mb.Sphere(new Vector3(0.35f, h * 0.82f, 0.1f), new Vector3(0.7f, 0.6f, 0.7f), Mats.Shade(leaf, 1.12f), 6, 9);
            mb.Sphere(new Vector3(-0.3f, h * 0.75f, -0.2f), new Vector3(0.6f, 0.55f, 0.6f), Mats.Shade(leaf, 0.92f), 6, 9);
            return mb;
        }

        public static GameObject Van(Transform root, Vector3 pos, float yaw)
        {
            var mb = new MB();
            Color32 body = C("f4f0e4"), stripe = C("2fb8d8"), dark = C("2a2a34"), glass = C("a8d8ec");
            mb.RoundBox(new Vector3(0, 1.15f, 0), new Vector3(2.0f, 1.7f, 4.6f), 0.18f, body, 3);
            mb.RoundBox(new Vector3(0, 0.75f, 2.45f), new Vector3(1.96f, 0.9f, 0.5f), 0.15f, body, 3);
            mb.Box(new Vector3(0, 0.95f, 0), new Vector3(2.02f, 0.28f, 4.4f), stripe);
            mb.Box(new Vector3(0, 1.62f, 1.75f), new Vector3(1.8f, 0.6f, 0.9f), glass);
            mb.Box(new Vector3(1.005f, 1.55f, 1.5f), new Vector3(0.02f, 0.5f, 0.8f), glass);
            mb.Box(new Vector3(-1.005f, 1.55f, 1.5f), new Vector3(0.02f, 0.5f, 0.8f), glass);
            mb.Box(new Vector3(0, 0.45f, 2.72f), new Vector3(1.9f, 0.25f, 0.1f), dark);
            mb.Box(new Vector3(0.7f, 0.82f, 2.71f), new Vector3(0.3f, 0.15f, 0.05f), G("fff4c0"));
            mb.Box(new Vector3(-0.7f, 0.82f, 2.71f), new Vector3(0.3f, 0.15f, 0.05f), G("fff4c0"));
            mb.Box(new Vector3(0.75f, 1.0f, -2.31f), new Vector3(0.2f, 0.3f, 0.05f), G("ff4030"));
            mb.Box(new Vector3(-0.75f, 1.0f, -2.31f), new Vector3(0.2f, 0.3f, 0.05f), G("ff4030"));
            // fish logo on the side
            mb.Sphere(new Vector3(1.03f, 1.45f, -0.6f), new Vector3(0.05f, 0.32f, 0.5f), C("ff8a2a"), 6, 10);
            mb.Cone(new Vector3(1.03f, 1.45f, -1.05f), 0.0f, 0.3f, 6, C("ff8a2a"));
            mb.Sphere(new Vector3(-1.03f, 1.45f, 0.6f), new Vector3(0.05f, 0.32f, 0.5f), C("ff8a2a"), 6, 10);
            // ladder & hose reel on roof
            mb.Box(new Vector3(0, 2.05f, -0.5f), new Vector3(0.6f, 0.08f, 2.6f), C("9aa0a8"));
            mb.Torus(new Vector3(0, 2.25f, 0.9f), 0.25f, 0.07f, 16, 6, C("40c060"));
            foreach (var wz in new[] { 1.6f, -1.5f })
                foreach (var wx in new[] { 0.95f, -0.95f })
                {
                    mb.Push(new Vector3(wx, 0.38f, wz), Quaternion.Euler(0, 0, 90));
                    mb.Cylinder(new Vector3(0, -0.14f, 0), 0.28f, 0.38f, 0.38f, 14, dark);
                    mb.Cylinder(new Vector3(0, -0.15f, 0), 0.3f, 0.2f, 0.2f, 10, C("c8c8d0"));
                    mb.Pop();
                }
            var go = EnvArt.Obj("Van", mb, root, pos, yaw);
            var it = go.AddComponent<Interact>(); it.kind = IK.Van;
            Label(go.transform, "BARNABY'S BUBBLES", new Vector3(1.04f, 1.1f, 0.2f), 90, 0.32f, H("1a6a90"));
            Label(go.transform, "BARNABY'S BUBBLES", new Vector3(-1.04f, 1.1f, -0.2f), -90, 0.32f, H("1a6a90"));
            WaterTrailer(root, pos, yaw);
            return go;
        }

        // ------------------------------------------------------------------ water trailer (hitched behind the van)
        /// <summary>Root-local point where a hose leaves its reel.</summary>
        public static Vector3 TrailerReel(Vector3 vanPos, float vanYaw, int idx) => vanPos + Quaternion.Euler(0, vanYaw, 0) * GearArt.ReelOut(idx);

        static void WaterTrailer(Transform root, Vector3 vanPos, float vanYaw)
        {
            var mb = new MB();
            GearArt.Trailer(mb);
            var tr = EnvArt.Obj("WaterTrailer", mb, root, vanPos, vanYaw, false);
            var bc = tr.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.2f, GearArt.TrailerZ); bc.size = new Vector3(1.9f, 1.8f, 3.0f);
            var hitch = tr.AddComponent<BoxCollider>(); hitch.center = new Vector3(0, 0.5f, -2.75f); hitch.size = new Vector3(0.3f, 0.3f, 1.0f);
            for (int i = 0; i < 2; i++)
            {
                float z = GearArt.TankZ(i);
                string word = i == 0 ? "FRESH" : "SALT";
                Color lc = i == 0 ? H("e8fff4") : H("eaf4ff");
                Label(tr.transform, word, new Vector3(0.68f, 1.62f, z + 0.22f), 90, 0.34f, lc);
                Label(tr.transform, word, new Vector3(-0.68f, 1.62f, z - 0.22f), -90, 0.34f, lc);
                Label(tr.transform, i == 0 ? "~ fresh water ~" : "~ salt water ~", new Vector3(GearArt.ReelX + 0.18f, GearArt.ReelY + 0.5f, z), 90, 0.13f, GearArt.HoseColors[i] * 1.2f);
                // grab zone (separate from the trailer collider so the aim ray finds it)
                var grab = new GameObject("HoseReel" + i);
                grab.transform.SetParent(tr.transform, false);
                grab.transform.localPosition = new Vector3(GearArt.ReelX + 0.08f, GearArt.ReelY - 0.05f, z);
                grab.layer = Layers.Interact;
                var gc = grab.AddComponent<BoxCollider>(); gc.size = new Vector3(0.5f, 0.95f, 0.95f);
                var gi = grab.AddComponent<Interact>(); gi.kind = IK.Hose; gi.id = i;
                // the nozzle hanging on its hook while the hose is rolled up
                var nm = new MB();
                GearArt.HangingNozzle(nm, i);
                var nz = Mats.MakeObj("HoseNozzle" + i, nm.ToMesh("hosenozzle" + i), Mats.Vertex, tr.transform);
                nz.transform.localPosition = new Vector3(GearArt.ReelX, GearArt.ReelY, z);
            }
        }

        public static TextMeshPro Label(Transform parent, string text, Vector3 localPos, float yaw, float size, Color col, bool glow = false)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw + 180f, 0); // TMP reads from behind its +Z
            var t = go.AddComponent<TextMeshPro>();
            t.font = UIKit.Title;
            t.text = text;
            t.fontSize = size * 10f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = col;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(8, 2);
            if (glow) { t.fontMaterial.EnableKeyword("GLOW_ON"); }
            return t;
        }

        static void Station(Transform root, IK kind, MB mb, Vector3 pos, float yaw, string label = null, Color? lc = null)
        {
            var go = EnvArt.Obj(kind.ToString(), mb, root, pos, yaw);
            var it = go.AddComponent<Interact>(); it.kind = kind;
            go.layer = Layers.Interact;
            if (label != null)
            {
                var b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
                Label(go.transform, label, new Vector3(0, b.max.y + 0.25f, 0), 0, 0.22f, lc ?? Color.white);
            }
        }

        public static MB TrashBin(Color32 c)
        {
            var mb = new MB();
            mb.Cylinder(Vector3.zero, 0.7f, 0.24f, 0.28f, 14, c);
            mb.Cylinder(new Vector3(0, 0.7f, 0), 0.06f, 0.3f, 0.3f, 14, Mats.Shade(c, 0.8f));
            mb.Torus(new Vector3(0, 0.82f, 0), 0.08f, 0.015f, 10, 5, Mats.Shade(c, 0.7f), 0.5f);
            return mb;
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
        static void HouseFront(Transform root, LocInfo info, System.Random rng, float roomD, Color grassA, Color grassB, bool night = false, float doorX = 0)
        {
            Outside(root, new Vector3(0, 0, roomD * 0.5f + 6f), new Vector2(46, 18 + roomD), grassA, grassB, rng, true, night);
            float vanX = doorX > 1.5f ? doorX - 4.6f : -3.2f;
            info.van = new Vector3(vanX, 0, roomD * 0.5f + 5.5f); info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            // the crew arrives on the path in front of the door, looking straight at it
            Spawns(info, new Vector3(doorX, 0.05f, roomD * 0.5f + 2.6f), 180);
            info.bucketPos = new Vector3(doorX + (doorX > 1.5f ? -1.4f : 1.4f), 0, roomD * 0.5f - 1.0f);
            // trash next to the van: dump junk on the way out
            info.trashPos = new Vector3(vanX - 2.6f, 0, roomD * 0.5f + 3.6f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
        }

        static void Lights(Color sun, float intensity, Vector3 euler, Color sky, Color ground, Color top, Color hor, Color bot, float clouds = 0.5f, float stars = 0f)
        {
            Boot.SetLighting(sun, intensity, euler, sky, ground);
            Boot.SetSky(top, hor, bot, clouds, stars);
        }

        static void PointLight(Transform root, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ 0: the shop
        static void Shop(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0dc"), 1.25f, new Vector3(48, 35, 0), H("a8b8d8"), H("6a5a50"), H("4f9ae8"), H("cfe8ff"), H("8aa0b0"));
            // sales floor 14 x 10, back room 14 x 5 behind (-z)
            var st = new RoomStyle { wallA = H("bfe6e8"), wallB = H("9fd4d8"), wallPattern = 3, floorA = H("e8e0d0"), floorB = H("c8bca8"), floorType = 4, height = 3.4f, trim = H("2f8fb0") };
            Room(root, new Vector3(-7, 0, -5), new Vector3(7, 0, 5), st,
                // wall 1 (-z) runs from +x to -x, so offset -4.5 puts the back door at x = +4.5, lined up with the
                // back room's door (its wall 0 runs -x to +x) and the delivery pad behind it
                new List<Vector4> { new Vector4(0, 0, 2.2f, 2.6f), new Vector4(1, -4.5f, 1.4f, 2.3f) },
                new List<Vector4> { new Vector4(0, -4.2f, 3.6f, 1.6f), new Vector4(0, 4.2f, 3.6f, 1.6f) });
            var back = new RoomStyle { wallA = H("d8d0c4"), wallB = H("c8bcb0"), wallPattern = 0, floorA = H("8a8a8a"), floorB = H("6a6a6a"), floorType = 2, height = 3.0f, trim = H("6a5a4a") };
            Room(root, new Vector3(-7, 0, -10.2f), new Vector3(7, 0, -5.2f), back,
                new List<Vector4> { new Vector4(0, 4.5f, 1.4f, 2.3f) }, null);
            Outside(root, new Vector3(0, 0, 8.5f), new Vector2(50, 22), H("6fc05a"), H("58a848"), rng);
            // shop sign over the door
            var sign = EnvArt.Obj("ShopSign", EnvArt.Sign("", new Vector2(5.2f, 1.0f), C("2f8fb0"), C("ffd040")), root, new Vector3(0, 3.0f, 5.15f), 0, false);
            Label(sign.transform, Meta.I.shopName.ToUpper(), new Vector3(0, 0.05f, 0.04f), 0, 0.6f, H("fff8e0"));
            // counter with register
            var counter = EnvArt.Obj("Counter", EnvArt.Counter(3.0f, C("2f8fb0"), C("f0e8d8")), root, new Vector3(4.6f, 0, 2.6f), -90);
            var reg = new MB();
            reg.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.45f, 0.24f, 0.35f), 0.03f, C("3a3a44"));
            reg.Box(new Vector3(0, 0.3f, -0.05f), new Vector3(0.36f, 0.18f, 0.02f), G("40e0a0"));
            EnvArt.Obj("Register", reg, root, new Vector3(4.6f, 0.95f, 2.4f), -90);
            // computer for ordering
            Station(root, IK.Computer, EnvArt.Desk(C("8a6a4a"), true), new Vector3(5.6f, 0, -3.6f), -90, "SHOP PC", H("40e0ff"));
            // decor
            EnvArt.Obj("Plant1", EnvArt.PottedPlant(rng, 1.2f), root, new Vector3(-6.3f, 0, 4.3f), 0);
            EnvArt.Obj("Plant2", EnvArt.PottedPlant(rng, 1.0f), root, new Vector3(6.3f, 0, 4.3f), 0);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(3.0f, 2.0f), C("2f8fb0"), C("ffd040")), root, new Vector3(0, 0, 3.5f), 0, false);
            // stocked shelving along the left wall + an island in the middle of the floor
            EnvArt.Obj("ShelfL1", EnvArt.ProductShelf(new Vector3(2.4f, 2.0f, 0.5f), C("2f8fb0"), 4, rng), root, new Vector3(-6.7f, 0, 1.95f), 90);
            EnvArt.Obj("ShelfL2", EnvArt.ProductShelf(new Vector3(2.4f, 2.0f, 0.5f), C("2f8fb0"), 4, rng), root, new Vector3(-6.7f, 0, -0.65f), 90);
            EnvArt.Obj("Island1", EnvArt.ProductShelf(new Vector3(2.0f, 1.3f, 0.45f), C("ff8a2a"), 3, rng), root, new Vector3(-2.6f, 0, 0.75f), 0);
            EnvArt.Obj("Island2", EnvArt.ProductShelf(new Vector3(2.0f, 1.3f, 0.45f), C("ff8a2a"), 3, rng), root, new Vector3(-2.6f, 0, 0.25f), 180);
            // posters + decor on the walls
            EnvArt.Obj("Poster1", EnvArt.FishPoster(new Vector2(1.0f, 1.3f), C("ffd040"), C("ff6a3a")), root, new Vector3(-2.5f, 1.9f, -4.97f), 0, false);
            EnvArt.Obj("Poster2", EnvArt.FishPoster(new Vector2(1.0f, 1.3f), C("2fb8e0"), C("ffd040")), root, new Vector3(2.5f, 1.9f, -4.97f), 0, false);
            EnvArt.Obj("Poster3", EnvArt.FishPoster(new Vector2(0.8f, 1.0f), C("ff4fa0"), C("40d0ff")), root, new Vector3(6.97f, 1.9f, 0.4f), -90, false);
            EnvArt.Obj("Bench", EnvArt.Sofa(C("ff8a2a"), 1.6f), root, new Vector3(3.2f, 0, 4.3f), 180);
            EnvArt.Obj("Lamp1", EnvArt.Lamp(C("ffd040")), root, new Vector3(1.9f, 0, 4.5f), 0);
            for (int i = 0; i < 3; i++) EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f0f0e0")), root, new Vector3(-4 + i * 4, 3.4f, 0), 0, false);
            PointLight(root, new Vector3(-4, 3.0f, 0), H("fff0d8"), 9, 0.9f);
            PointLight(root, new Vector3(4, 3.0f, 0), H("fff0d8"), 9, 0.9f);
            PointLight(root, new Vector3(0, 2.6f, -7.7f), H("ffe8c8"), 10, 1.0f);
            var pic = EnvArt.Obj("Barnaby", EnvArt.Painting(new Vector2(0.8f, 1.0f), 77), root, new Vector3(-6.92f, 1.8f, -2.5f), 90, false);
            // back room: repair bench, sell bin, shelves, delivery
            info.benchPos = new Vector3(-4.5f, 0, -9.4f);
            var bench = new MB();
            bench.Box(new Vector3(0, 0.88f, 0), new Vector3(2.2f, 0.08f, 0.9f), C("b08050"));
            foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -0.38f, 0.38f }) bench.Box(new Vector3(x, 0.44f, z), new Vector3(0.08f, 0.88f, 0.08f), C("5a5a64"));
            bench.Box(new Vector3(0, 1.5f, -0.42f), new Vector3(2.2f, 1.1f, 0.05f), C("8a7a6a"));
            for (int i = 0; i < 6; i++) bench.Box(new Vector3(-0.9f + i * 0.35f, 1.6f, -0.37f), new Vector3(0.05f, 0.3f, 0.04f), C("a0a0aa"));
            bench.Cylinder(new Vector3(0.7f, 0.92f, 0.1f), 0.5f, 0.02f, 0.02f, 6, C("5a5a64"));
            bench.Sphere(new Vector3(0.7f, 1.42f, 0.1f), 0.08f, G("fff0b0"));
            Station(root, IK.Bench, bench, info.benchPos, 0, "REPAIR BENCH", H("ffd040"));
            info.sellPos = new Vector3(-0.5f, 0, -9.3f);
            var bin = new MB();
            bin.Box(new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.9f, 0.9f), C("40a060"));
            bin.Box(new Vector3(0, 0.91f, 0), new Vector3(1.1f, 0.02f, 0.7f), C("204830"));
            bin.Box(new Vector3(0, 0.6f, 0.455f), new Vector3(0.6f, 0.25f, 0.01f), C("ffd040"));
            Station(root, IK.SellBin, bin, info.sellPos, 0, "SELL $", H("b0ffb0"));
            EnvArt.Obj("Shelf1", EnvArt.Shelf(new Vector3(2.4f, 2.2f, 0.5f), C("8a8a94"), 4, rng, false), root, new Vector3(3.5f, 0, -9.9f), 0);
            EnvArt.Obj("Crate1", EnvArt.Crate(new Vector3(0.7f, 0.6f, 0.7f), C("b08850")), root, new Vector3(5.8f, 0, -6.2f), 20);
            EnvArt.Obj("Crate2", EnvArt.Crate(new Vector3(0.6f, 0.5f, 0.6f), C("a07840")), root, new Vector3(5.9f, 0.6f, -6.2f), 50);
            EnvArt.Obj("Barrel", EnvArt.Barrel(C("2f8fb0")), root, new Vector3(-6.3f, 0, -6.0f), 0);
            info.deliveryPos = new Vector3(4.5f, 0, -7.2f);
            var pad = new MB();
            pad.Box(new Vector3(0, 0.005f, 0), new Vector3(2.0f, 0.01f, 1.6f), C("ffd040"));
            pad.Box(new Vector3(0, 0.008f, 0), new Vector3(1.8f, 0.01f, 1.4f), C("3a3a44"));
            EnvArt.Obj("DeliveryPad", pad, root, info.deliveryPos, 0, false);
            Label(root, "DELIVERIES", info.deliveryPos + new Vector3(0, 0.02f, 0.95f), 0, 0.2f, H("ffd040")).transform.localRotation = Quaternion.Euler(90, 180, 0); // reads from the door
            info.bucketPos = new Vector3(2.2f, 0, -6.0f);
            info.trashPos = new Vector3(-6.2f, 0, -8.0f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            // van & spawn
            info.van = new Vector3(-6.5f, 0, 9.5f); info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(0, 0.05f, 2.2f), 180);
            info.placeArea = new Bounds(new Vector3(-1.0f, 0, -0.5f), new Vector3(11.5f, 4, 8.5f));
            info.keepClear.Add(new Bounds(new Vector3(4.5f, 1, -4.0f), new Vector3(1.9f, 4, 2.2f)));   // back-room door
            info.keepClear.Add(new Bounds(new Vector3(0f, 1, 4.0f), new Vector3(2.8f, 4, 2.2f)));      // front door
            info.shopperDoor = new Vector3(0, 0, 8.0f);
            info.shopperInside = new Vector3(0, 0, 3.0f);
            info.music = 0;
        }

        // ------------------------------------------------------------------ 1: Grandma Edna
        static void Edna(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("ffe8c8"), 1.2f, new Vector3(40, 60, 0), H("b0b0c8"), H("6a5040"), H("5aa0e8"), H("ffe0c0"), H("9aa0a0"));
            var st = new RoomStyle { wallA = H("f0d8d8"), wallB = H("e0b8c0"), wallPattern = 1, floorA = H("9a6a4a"), floorB = H("6a4630"), floorType = 0 };
            float D = 7;
            Room(root, new Vector3(-3.5f, 0, -D / 2), new Vector3(3.5f, 0, D / 2), st, new List<Vector4> { new Vector4(0, 1.6f, 1.1f, 2.2f) }, new List<Vector4> { new Vector4(2, 0, 1.6f, 1.2f) });
            HouseFront(root, info, rng, D, H("7cc860"), H("62b050"), false, 1.6f);
            EnvArt.Obj("Sofa", EnvArt.Sofa(C("c86a8a"), 2.0f), root, new Vector3(0.4f, 0, 1.9f), 180);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(2.4f, 1.6f), C("8a4a6a"), C("f0c870")), root, new Vector3(0.4f, 0, 0.4f), 0, false);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(0.7f, 0.45f, 0.7f), C("8a5a34"), true), root, new Vector3(0.4f, 0, 0.5f), 0);
            EnvArt.Obj("Lamp", EnvArt.Lamp(C("f4d0a0")), root, new Vector3(-2.9f, 0, 2.9f), 0);
            EnvArt.Obj("Shelf", EnvArt.Shelf(new Vector3(1.0f, 1.8f, 0.35f), C("7a4a2a"), 4, rng), root, new Vector3(2.8f, 0, -1.0f), -90);
            EnvArt.Obj("Painting", EnvArt.Painting(new Vector2(0.7f, 0.5f), 3), root, new Vector3(1.6f, 1.7f, -3.42f), 0, false);
            EnvArt.Obj("Painting2", EnvArt.Painting(new Vector2(0.5f, 0.6f), 5), root, new Vector3(-3.42f, 1.6f, -1.6f), 90, false);
            EnvArt.Obj("Chair", EnvArt.Chair(C("c86a8a")), root, new Vector3(-2.4f, 0, 0.8f), 120);
            EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f8e0c0")), root, new Vector3(0, 2.8f, 0), 0, false);
            PointLight(root, new Vector3(0, 2.4f, 0), H("ffe0c0"), 7, 0.8f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(0.9f, 0.5f, 0.4f), frame = 1, stand = 1, standHeight = 0.7f, substrate = 0, background = 1, seed = rng.Next() }, pos = new Vector3(-1.0f, 0, -3.05f), yaw = 0 });
            info.customerPos = new Vector3(1.0f, 0, 2.0f); info.customerYaw = 200; info.customerLook = 1;
            info.music = 1;
        }

        // ------------------------------------------------------------------ 2: Dorm
        static void Dorm(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("e8e0ff"), 0.9f, new Vector3(25, 120, 0), H("9090b8"), H("4a4050"), H("2a3a6a"), H("e08a6a"), H("5a5060"), 0.3f, 0.2f);
            var st = new RoomStyle { wallA = H("c8d8a8"), wallB = H("a8b888"), wallPattern = 0, floorA = H("6a6a8a"), floorB = H("4a4a6a"), floorType = 3, height = 2.6f };
            float D = 5;
            Room(root, new Vector3(-2.5f, 0, -D / 2), new Vector3(2.5f, 0, D / 2), st, new List<Vector4> { new Vector4(0, 1.3f, 1.0f, 2.1f) }, new List<Vector4> { new Vector4(2, 0.5f, 1.2f, 1.0f) });
            HouseFront(root, info, rng, D, H("5aa048"), H("4a8a3a"), false, 1.3f);
            EnvArt.Obj("Bed", EnvArt.Bed(C("5a7ac8"), C("4a3a2a")), root, new Vector3(-1.4f, 0, 0.3f), 90);
            EnvArt.Obj("Desk", EnvArt.Desk(C("9a7a5a"), true), root, new Vector3(1.7f, 0, -0.4f), -90);
            EnvArt.Obj("Chair", EnvArt.Chair(C("e04040")), root, new Vector3(1.1f, 0, -0.4f), 90);
            for (int i = 0; i < 9; i++)
            {
                var can = new MB(); can.Cylinder(Vector3.zero, 0.12f, 0.033f, 0.033f, 8, rng.NextDouble() < 0.5 ? C("40e060") : C("e04080"));
                EnvArt.Obj("Can", can, root, new Vector3(((float)rng.NextDouble() - 0.5f) * 4f, 0, ((float)rng.NextDouble() - 0.5f) * 3.5f), 0, false);
            }
            EnvArt.Obj("Pizza", EnvArt.Crate(new Vector3(0.45f, 0.05f, 0.45f), C("e8c890")), root, new Vector3(0.2f, 0, 1.3f), 17, false);
            EnvArt.Obj("Poster", EnvArt.Painting(new Vector2(0.6f, 0.9f), 11), root, new Vector3(0.8f, 1.6f, -2.42f), 0, false);
            PointLight(root, new Vector3(0.5f, 2.2f, 0), H("d0c0ff"), 6, 0.9f);
            PointLight(root, new Vector3(1.6f, 1.0f, -0.4f), H("40ff80"), 2.5f, 0.6f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(0.6f, 0.4f, 0.35f), frame = 5, stand = 2, standHeight = 0.75f, substrate = 3, background = 5, seed = rng.Next() }, pos = new Vector3(0.6f, 0, -2.1f), yaw = 0 });
            info.customerPos = new Vector3(-1.2f, 0.45f, 0.4f); info.customerYaw = 160; info.customerLook = 2;
            info.music = 2;
        }

        // ------------------------------------------------------------------ 3: Dentist
        static void Dentist(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("ffffff"), 1.3f, new Vector3(50, 20, 0), H("c0d0e0"), H("708090"), H("6ab0f0"), H("e0f4ff"), H("a0b0c0"));
            var st = new RoomStyle { wallA = H("e8f4f4"), wallB = H("d0e8e8"), wallPattern = 3, floorA = H("e0e8ec"), floorB = H("b8c8d0"), floorType = 1, height = 2.9f, trim = H("40b0c0") };
            float D = 8;
            Room(root, new Vector3(-4.5f, 0, -D / 2), new Vector3(4.5f, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 1.6f, 2.3f) }, new List<Vector4> { new Vector4(0, -2.8f, 2.0f, 1.3f) });
            HouseFront(root, info, rng, D, H("78c868"), H("60b058"));
            for (int i = 0; i < 5; i++) EnvArt.Obj("Chair" + i, EnvArt.Chair(C("40b0c0")), root, new Vector3(-3.9f, 0, -2f + i * 0.75f), 90);
            for (int i = 0; i < 4; i++) EnvArt.Obj("ChairR" + i, EnvArt.Chair(C("40b0c0")), root, new Vector3(3.9f, 0, -1.5f + i * 0.75f), -90);
            EnvArt.Obj("Desk", EnvArt.Counter(2.4f, C("ffffff"), C("40b0c0")), root, new Vector3(2.2f, 0, 2.8f), 180);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(0.9f, 0.4f, 0.5f), C("e0e0e0")), root, new Vector3(-2.5f, 0, 0), 90);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.3f), root, new Vector3(-4.0f, 0, 3.4f), 0);
            var tooth = new MB(); tooth.Sphere(new Vector3(0, 0.25f, 0), new Vector3(0.25f, 0.22f, 0.18f), C("ffffff"));
            tooth.Capsule(new Vector3(-0.1f, 0.05f, 0), 0.25f, 0.07f, C("ffffff")); tooth.Capsule(new Vector3(0.1f, 0.05f, 0), 0.25f, 0.07f, C("ffffff"));
            EnvArt.Obj("ToothSign", tooth, root, new Vector3(-2.0f, 2.0f, -3.9f), 0, false);
            EnvArt.Obj("CeilLamp1", EnvArt.CeilingLamp(C("ffffff")), root, new Vector3(-2, 2.9f, 0), 0, false);
            EnvArt.Obj("CeilLamp2", EnvArt.CeilingLamp(C("ffffff")), root, new Vector3(2, 2.9f, 0), 0, false);
            PointLight(root, new Vector3(0, 2.5f, 0), H("f0f8ff"), 9, 0.9f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.6f, 0.6f, 0.45f), frame = 6, stand = 2, standHeight = 0.7f, substrate = 4, background = 1, seed = rng.Next() }, pos = new Vector3(0.8f, 0, -3.6f), yaw = 0 });
            info.customerPos = new Vector3(2.2f, 0, 3.4f); info.customerYaw = 180; info.customerLook = 3;
            info.music = 1;
        }

        // ------------------------------------------------------------------ 4: Pemberton House
        static void Pemberton(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0d0"), 1.3f, new Vector3(45, 70, 0), H("b0c0d8"), H("6a5a40"), H("5aa0f0"), H("d8ecff"), H("90a0a8"));
            var st = new RoomStyle { wallA = H("f4e8c8"), wallB = H("e0d0a8"), wallPattern = 2, floorA = H("b88a5a"), floorB = H("8a603a"), floorType = 0, height = 2.8f };
            float D = 9;
            Room(root, new Vector3(-5, 0, -D / 2), new Vector3(5, 0, D / 2), st, new List<Vector4> { new Vector4(0, 2.5f, 1.2f, 2.2f) }, new List<Vector4> { new Vector4(0, -2, 2.4f, 1.3f), new Vector4(2, 0, 2.0f, 1.3f) });
            HouseFront(root, info, rng, D, H("80d068"), H("68b858"), false, 2.5f);
            EnvArt.Obj("Sofa", EnvArt.Sofa(C("5a8ac8"), 2.6f), root, new Vector3(0, 0, 1.6f), 180);
            EnvArt.Obj("TV", EnvArt.TV(1.4f), root, new Vector3(0, 0, -4.2f), 0);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(3.0f, 2.2f), C("c86a3a"), C("f0e0a0")), root, new Vector3(0, 0, -0.5f), 0, false);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(1.2f, 0.42f, 0.6f), C("8a5a34")), root, new Vector3(0, 0, 0.2f), 0);
            EnvArt.Obj("Shelf", EnvArt.Shelf(new Vector3(1.2f, 2.0f, 0.4f), C("8a5a34"), 4, rng), root, new Vector3(4.6f, 0, 2.5f), -90);
            for (int i = 0; i < 6; i++)
            {
                var toy = new MB(); toy.RoundBox(Vector3.up * 0.06f, Vector3.one * 0.12f, 0.03f, rng.NextDouble() < 0.5 ? C("ff4040") : C("40a0ff"));
                EnvArt.Obj("Toy", toy, root, new Vector3(((float)rng.NextDouble() - 0.5f) * 7f, 0, ((float)rng.NextDouble() - 0.5f) * 6f), (float)rng.NextDouble() * 90, false);
            }
            EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f8e8c0")), root, new Vector3(0, 2.8f, 0), 0, false);
            PointLight(root, new Vector3(0, 2.4f, 0), H("fff0d0"), 9, 0.8f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.2f, 0.55f, 0.45f), frame = 0, stand = 1, standHeight = 0.72f, substrate = 0, background = 4, seed = rng.Next() }, pos = new Vector3(-4.55f, 0, -1.4f), yaw = 90 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(0.7f, 0.45f, 0.4f), frame = 1, stand = 1, standHeight = 0.8f, substrate = 1, background = 1, seed = rng.Next() }, pos = new Vector3(3.0f, 0, -4.1f), yaw = 0 });
            info.customerPos = new Vector3(-1.0f, 0, 1.6f); info.customerYaw = 200; info.customerLook = 4;
            info.music = 1;
        }

        // ------------------------------------------------------------------ 5: Sushi Zen
        static void Sushi(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("ffd8a8"), 0.7f, new Vector3(20, 200, 0), H("8070a0"), H("4a3020"), H("1a1a40"), H("f08a5a"), H("3a3040"), 0.2f, 0.6f);
            var st = new RoomStyle { wallA = H("e8dcc0"), wallB = H("c8b890"), wallPattern = 4, floorA = H("5a3a24"), floorB = H("3a2418"), floorType = 0, height = 3.0f, trim = H("2a1a10") };
            float D = 9;
            Room(root, new Vector3(-5, 0, -D / 2), new Vector3(5, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 1.4f, 2.3f) }, new List<Vector4> { new Vector4(0, -3, 2.2f, 1.2f), new Vector4(0, 3, 2.2f, 1.2f) });
            HouseFront(root, info, rng, D, H("5a8a48"), H("4a7a3a"), true);
            EnvArt.Obj("Bar", EnvArt.Counter(5.0f, C("3a2418"), C("e8d8b0")), root, new Vector3(0, 0, -1.5f), 0);
            for (int i = 0; i < 6; i++)
            {
                var stool = new MB(); stool.Cylinder(Vector3.zero, 0.7f, 0.04f, 0.04f, 6, C("2a2a2a")); stool.Cylinder(new Vector3(0, 0.7f, 0), 0.06f, 0.2f, 0.2f, 12, C("c83a2a"));
                EnvArt.Obj("Stool", stool, root, new Vector3(-2.2f + i * 0.9f, 0, -0.7f), 0);
            }
            for (int i = 0; i < 3; i++)
            {
                var lan = new MB(); lan.Sphere(Vector3.zero, new Vector3(0.22f, 0.3f, 0.22f), G("ff6a3a")); lan.Cylinder(new Vector3(0, 0.28f, 0), 0.6f, 0.01f, 0.01f, 4, C("2a2a2a"));
                EnvArt.Obj("Lantern", lan, root, new Vector3(-3 + i * 3, 2.2f, 1.5f), 0, false);
                PointLight(root, new Vector3(-3 + i * 3, 2.0f, 1.5f), H("ff9a5a"), 5, 1.0f);
            }
            EnvArt.Obj("Table1", EnvArt.Table(new Vector3(1.0f, 0.4f, 0.8f), C("3a2418")), root, new Vector3(-3.2f, 0, 2.4f), 0);
            EnvArt.Obj("Table2", EnvArt.Table(new Vector3(1.0f, 0.4f, 0.8f), C("3a2418")), root, new Vector3(3.2f, 0, 2.4f), 0);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(2.0f, 0.7f, 0.55f), frame = 0, stand = 4, standHeight = 0.6f, substrate = 4, background = 2, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(0, 0, -3.9f), yaw = 0 });
            info.customerPos = new Vector3(1.8f, 0, -2.6f); info.customerYaw = 160; info.customerLook = 5;
            info.music = 3;
        }

        // ------------------------------------------------------------------ 6: Villa
        static void Villa(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff4e0"), 1.35f, new Vector3(55, 40, 0), H("c0c0d8"), H("7a6a50"), H("5ab0ff"), H("e8f4ff"), H("b0b8c0"));
            var st = new RoomStyle { wallA = H("f8f0e0"), wallB = H("e8d8b8"), wallPattern = 2, floorA = H("f0ece4"), floorB = H("2a2a2a"), floorType = 4, height = 4.0f, trim = H("d4aa3a") };
            float D = 12;
            Room(root, new Vector3(-7, 0, -D / 2), new Vector3(7, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 2.2f, 3.0f) }, new List<Vector4> { new Vector4(0, -4, 2.6f, 2.0f), new Vector4(0, 4, 2.6f, 2.0f), new Vector4(2, 0, 3f, 2f), new Vector4(3, 0, 3f, 2f) });
            HouseFront(root, info, rng, D, H("78d060"), H("60b850"));
            EnvArt.Obj("Sofa1", EnvArt.Sofa(C("8a2a4a"), 2.6f), root, new Vector3(-3.5f, 0, 2.5f), 180);
            EnvArt.Obj("Sofa2", EnvArt.Sofa(C("8a2a4a"), 2.6f), root, new Vector3(3.5f, 0, 2.5f), 180);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(5f, 3f), C("8a2a4a"), C("d4aa3a")), root, new Vector3(0, 0, 0.5f), 0, false);
            for (int i = 0; i < 2; i++)
            {
                var col = new MB(); col.Cylinder(Vector3.zero, 4f, 0.25f, 0.22f, 14, C("f8f4ec")); col.Box(new Vector3(0, 0.1f, 0), new Vector3(0.6f, 0.2f, 0.6f), C("e8e0d0"));
                EnvArt.Obj("Column", col, root, new Vector3(i == 0 ? -2.6f : 2.6f, 0, -4.2f), 0);
            }
            var statue = new MB(); statue.Box(new Vector3(0, 0.5f, 0), new Vector3(0.6f, 1f, 0.6f), C("e8e0d0")); statue.Sphere(new Vector3(0, 1.4f, 0), new Vector3(0.35f, 0.5f, 0.3f), C("d4aa3a"), 8, 12);
            EnvArt.Obj("Statue", statue, root, new Vector3(-6.0f, 0, -4.8f), 0);
            EnvArt.Obj("Painting", EnvArt.Painting(new Vector2(1.6f, 1.1f), 21), root, new Vector3(-4f, 2.2f, -5.92f), 0, false);
            EnvArt.Obj("Chandelier", EnvArt.CeilingLamp(C("f4d470")), root, new Vector3(0, 4.0f, 0.5f), 0, false);
            PointLight(root, new Vector3(0, 3.4f, 0.5f), H("fff0c8"), 12, 1.1f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(2.4f, 0.8f, 0.7f), frame = 3, stand = 3, standHeight = 0.65f, substrate = 4, background = 1, seed = rng.Next() }, pos = new Vector3(0, 0, -5.3f), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(0.8f, 0.5f, 0.45f), frame = 3, stand = 3, standHeight = 0.8f, substrate = 1, background = 1, seed = rng.Next() }, pos = new Vector3(6.4f, 0, 0.5f), yaw = -90 });
            info.customerPos = new Vector3(3.5f, 0, 2.4f); info.customerYaw = 200; info.customerLook = 6;
            info.music = 4;
        }

        // ------------------------------------------------------------------ 7: Lab
        static void Lab(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("8060c0"), 0.35f, new Vector3(30, 10, 0), H("403060"), H("201830"), H("0a0a20"), H("302050"), H("100818"), 0.1f, 0.9f);
            var st = new RoomStyle { wallA = H("5a6a6a"), wallB = H("4a5858"), wallPattern = 0, floorA = H("4a4a50"), floorB = H("3a3a40"), floorType = 2, height = 3.0f, trim = H("2a2a30") };
            float D = 10;
            Room(root, new Vector3(-6, 0, -D / 2), new Vector3(6, 0, D / 2), st, new List<Vector4> { new Vector4(0, 4, 1.2f, 2.2f) }, null);
            HouseFront(root, info, rng, D, H("3a5a3a"), H("2a4a30"), true, 4.0f);
            for (int i = 0; i < 5; i++) EnvArt.Obj("Pipe" + i, EnvArt.Pipe(new Vector3(-6, 2.6f - i * 0.12f, -4.8f + i * 0.3f), new Vector3(6, 2.6f - i * 0.12f, -4.8f + i * 0.3f), 0.06f, C("6a7a6a")), root, Vector3.zero, 0, false);
            EnvArt.Obj("Desk", EnvArt.Desk(C("3a3a40"), true), root, new Vector3(4.6f, 0, 1.0f), -90);
            for (int i = 0; i < 4; i++)
            {
                var jar = new MB(); jar.Cylinder(Vector3.zero, 0.5f, 0.15f, 0.15f, 12, G("40ff80")); jar.Cylinder(new Vector3(0, 0.5f, 0), 0.05f, 0.16f, 0.16f, 12, C("4a4a50"));
                jar.Sphere(new Vector3(0, 0.25f, 0), 0.08f, C("e0e0c0"));
                EnvArt.Obj("Jar", jar, root, new Vector3(-5.2f + i * 0.5f, 0.9f, 3.8f), 0, false);
            }
            EnvArt.Obj("JarShelf", EnvArt.Shelf(new Vector3(2.4f, 0.9f, 0.5f), C("3a3a40"), 1, rng, false), root, new Vector3(-4.5f, 0, 4.0f), 180);
            PointLight(root, new Vector3(-4.5f, 1.6f, 3.6f), H("40ff80"), 4, 1.2f);
            PointLight(root, new Vector3(0, 2.6f, 0), H("a080ff"), 10, 0.8f);
            PointLight(root, new Vector3(4, 2.0f, -3), H("ff40a0"), 6, 0.8f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.6f, 0.8f, 0.6f), frame = 5, stand = 4, standHeight = 0.5f, substrate = 5, background = 5, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(-2.0f, 0, -4.4f), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.0f, 0.9f, 0.6f), frame = 4, stand = 4, standHeight = 0.5f, substrate = 3, background = 3, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(2.4f, 0, -4.4f), yaw = 0 });
            info.customerPos = new Vector3(3.8f, 0, 1.0f); info.customerYaw = 250; info.customerLook = 7;
            info.music = 5;
        }

        // ------------------------------------------------------------------ 8: Farm
        static void Farm(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff8e8"), 1.2f, new Vector3(50, 80, 0), H("b0b8c8"), H("6a6050"), H("70b0f0"), H("e0f0ff"), H("a0a8b0"));
            var st = new RoomStyle { wallA = H("c8ccd0"), wallB = H("b0b4b8"), wallPattern = 0, floorA = H("7a7a80"), floorB = H("5a5a60"), floorType = 2, height = 5.0f, trim = H("4a6a8a") };
            float D = 16;
            Room(root, new Vector3(-9, 0, -D / 2), new Vector3(9, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 4.0f, 3.6f) }, new List<Vector4> { new Vector4(2, 0, 6f, 1.4f), new Vector4(3, 0, 6f, 1.4f) });
            HouseFront(root, info, rng, D, H("8ad070"), H("70b860"));
            for (int i = 0; i < 6; i++) EnvArt.Obj("Barrel" + i, EnvArt.Barrel(i % 2 == 0 ? C("2f6fb0") : C("e0a030")), root, new Vector3(-8.2f, 0, -6 + i * 1.0f), 0);
            for (int i = 0; i < 4; i++) EnvArt.Obj("Crate" + i, EnvArt.Crate(new Vector3(0.9f, 0.8f, 0.9f), C("b08850")), root, new Vector3(8.0f, 0, -5 + i * 1.2f), i * 13);
            EnvArt.Obj("Pipe", EnvArt.Pipe(new Vector3(-9, 4.2f, -6), new Vector3(9, 4.2f, -6), 0.12f, C("4a6a8a")), root, Vector3.zero, 0, false);
            for (int i = 0; i < 4; i++) EnvArt.Obj("Lamp" + i, EnvArt.CeilingLamp(C("e0e0e0")), root, new Vector3(-6 + i * 4, 5.0f, 0), 0, false);
            PointLight(root, new Vector3(-4, 4.2f, -2), H("fff8e8"), 12, 1.0f);
            PointLight(root, new Vector3(4, 4.2f, -2), H("fff8e8"), 12, 1.0f);
            for (int i = 0; i < 3; i++)
                info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(2.2f, 0.8f, 0.8f), frame = 4, stand = 2, standHeight = 0.6f, substrate = 5, background = 0, seed = rng.Next() }, pos = new Vector3(-5.2f + i * 5.2f, 0, -5.8f), yaw = 0 });
            info.customerPos = new Vector3(5.0f, 0, 3.0f); info.customerYaw = 200; info.customerLook = 8;
            info.music = 1;
        }

        // ------------------------------------------------------------------ 9: Oceanarium
        static void Oceanarium(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("a0c8ff"), 0.6f, new Vector3(40, 30, 0), H("4060a0"), H("203048"), H("2a60b0"), H("9ad0ff"), H("405060"));
            var st = new RoomStyle { wallA = H("1a3a5a"), wallB = H("16304c"), wallPattern = 0, floorA = H("2a3a4a"), floorB = H("1a2a3a"), floorType = 1, height = 6.0f, trim = H("40c0ff") };
            float D = 16;
            Room(root, new Vector3(-10, 0, -D / 2), new Vector3(10, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 3.0f, 3.0f) }, null);
            HouseFront(root, info, rng, D, H("78c868"), H("60b058"));
            for (int i = 0; i < 4; i++)
            {
                var bench = new MB(); bench.Box(new Vector3(0, 0.4f, 0), new Vector3(2.4f, 0.1f, 0.5f), C("c8a070")); bench.Box(new Vector3(-1, 0.2f, 0), new Vector3(0.1f, 0.4f, 0.4f), C("5a5a64")); bench.Box(new Vector3(1, 0.2f, 0), new Vector3(0.1f, 0.4f, 0.4f), C("5a5a64"));
                EnvArt.Obj("Bench" + i, bench, root, new Vector3(-5 + (i % 2) * 10, 0, 1.5f + (i / 2) * 2.5f), 0);
            }
            EnvArt.Obj("Railing", EnvArt.Railing(14f, C("40c0ff")), root, new Vector3(0, 0, -3.6f), 0);
            PointLight(root, new Vector3(0, 4.5f, -5), H("60b0ff"), 14, 1.3f);
            PointLight(root, new Vector3(-7, 3f, 3), H("80d0ff"), 9, 0.7f);
            PointLight(root, new Vector3(7, 3f, 3), H("80d0ff"), 9, 0.7f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(5.0f, 1.6f, 1.4f), frame = 2, stand = 4, standHeight = 0.5f, substrate = 4, background = 2, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(-2.5f, 0, -6.6f), yaw = 0 });
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.4f, 1.2f, 1.0f), frame = 2, stand = 4, standHeight = 0.5f, substrate = 1, background = 3, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(5.5f, 0, -6.6f), yaw = 0 });
            info.customerPos = new Vector3(6.0f, 0, 3.5f); info.customerYaw = 200; info.customerLook = 9;
            info.music = 4;
        }

        // ------------------------------------------------------------------ 10: Lighthouse
        static void Lighthouse(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("8090c0"), 0.4f, new Vector3(25, 300, 0), H("40486a"), H("1a1a2a"), H("0a1020"), H("3a4a70"), H("101420"), 0.6f, 1f);
            var st = new RoomStyle { wallA = H("8a7a6a"), wallB = H("6a5a4a"), wallPattern = 0, floorA = H("5a4030"), floorB = H("3a2818"), floorType = 0, height = 3.2f, trim = H("2a1a10") };
            float D = 8;
            Room(root, new Vector3(-4, 0, -D / 2), new Vector3(4, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 1.2f, 2.2f) }, new List<Vector4> { new Vector4(2, 0, 1f, 1f) });
            HouseFront(root, info, rng, D, H("4a6050"), H("3a5040"), true);
            EnvArt.Obj("Chair", EnvArt.Chair(C("4a3020")), root, new Vector3(2.5f, 0, 1.5f), 220);
            EnvArt.Obj("Table", EnvArt.Table(new Vector3(0.8f, 0.7f, 0.8f), C("4a3020"), true), root, new Vector3(2.0f, 0, 0.6f), 0);
            for (int i = 0; i < 5; i++)
            {
                var candle = new MB(); candle.Cylinder(Vector3.zero, 0.15f, 0.025f, 0.025f, 8, C("f0e8d0")); candle.Sphere(new Vector3(0, 0.18f, 0), new Vector3(0.015f, 0.03f, 0.015f), G("ffc040"));
                EnvArt.Obj("Candle", candle, root, new Vector3(1.8f + i * 0.08f, 0.71f, 0.5f + (i % 2) * 0.15f), 0, false);
            }
            PointLight(root, new Vector3(2, 1.2f, 0.6f), H("ffb040"), 5, 1.4f);
            PointLight(root, new Vector3(-2, 2.5f, -2), H("6080ff"), 6, 0.5f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(1.4f, 0.7f, 0.5f), frame = 3, stand = 3, standHeight = 0.65f, substrate = 5, background = 3, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(-1.5f, 0, -3.55f), yaw = 0 });
            info.customerPos = new Vector3(2.5f, 0, 1.5f); info.customerYaw = 220; info.customerLook = 10;
            info.music = 5;
        }

        // ------------------------------------------------------------------ 11: Splashtopia
        static void Splashtopia(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0d8"), 1.3f, new Vector3(55, 50, 0), H("c0d0f0"), H("7a6a60"), H("40a8ff"), H("ffe8f8"), H("a0b0c0"), 0.7f);
            var st = new RoomStyle { wallA = H("ffd8f0"), wallB = H("ffb8e0"), wallPattern = 3, floorA = H("40c8e0"), floorB = H("ffd040"), floorType = 4, height = 8.0f, trim = H("ff60a0") };
            float D = 20;
            Room(root, new Vector3(-12, 0, -D / 2), new Vector3(12, 0, D / 2), st, new List<Vector4> { new Vector4(0, 0, 4f, 4f) }, null);
            HouseFront(root, info, rng, D, H("80e070"), H("68c858"));
            for (int i = 0; i < 8; i++)
            {
                var b = new MB(); b.Sphere(Vector3.zero, new Vector3(0.4f, 0.5f, 0.4f), i % 3 == 0 ? C("ff4080") : i % 3 == 1 ? C("40c0ff") : C("ffd040")); b.Cylinder(new Vector3(0, -2f, 0), 1.6f, 0.005f, 0.005f, 3, C("ffffff"));
                EnvArt.Obj("Balloon", b, root, new Vector3(-10 + i * 2.8f, 5.5f + (i % 2), 6f), 0, false);
            }
            EnvArt.Obj("Railing", EnvArt.Railing(20f, C("ff60a0")), root, new Vector3(0, 0, -3.2f), 0);
            PointLight(root, new Vector3(0, 6f, -6), H("ffffff"), 18, 1.3f);
            info.tankSlots.Add(new TankSlot { spec = new TankSpec { size = new Vector3(9.0f, 3.0f, 3.0f), frame = 5, stand = 4, standHeight = 0.6f, substrate = 4, background = 2, seed = rng.Next(), water = Water.Salt }, pos = new Vector3(0, 0, -7.2f), yaw = 0 });
            info.customerPos = new Vector3(7.0f, 0, 2.0f); info.customerYaw = 200; info.customerLook = 11;
            info.music = 4;
        }
    }
}
