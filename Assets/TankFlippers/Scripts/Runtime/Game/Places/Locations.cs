using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TF
{
    public static partial class Locations
    {
        public static readonly List<LocDef> Defs = new List<LocDef>
        {
            new LocDef { id = 0, name = "Barnaby's Bubbles", blurb = "Your aquarium shop. Home sweet home.", client = "", level = 1 },
            new LocDef
                { id = 1, name = "Grandma Edna's Apartment", blurb = "A cosy flat that smells of biscuits. The goldfish are 30 years old.",
                    client = "Grandma Edna", level = 1, water = Water.Fresh, look = 1 },
            new LocDef { id = 2, name = "Dorm Room 4B", blurb = "A student's nano tank. Contains fish, socks and regret.",
                client = "Kevin (Student)", level = 1, water = Water.Fresh, look = 2 },
            new LocDef { id = 3, name = "Dr. Molar's Dental Office", blurb = "The waiting room tank. Patients stare at it while screaming.",
                client = "Dr. Molar", level = 2, water = Water.Fresh, look = 3 },
            new LocDef { id = 4, name = "Pemberton House", blurb = "Suburban family, two tanks, three kids, zero cleaning.",
                client = "Mrs. Pemberton", level = 2, water = Water.Fresh, look = 4 },
            new LocDef { id = 5, name = "Sushi Zen", blurb = "A restaurant with a saltwater tank. The fish are VERY nervous.",
                client = "Chef Takumi", level = 3, water = Water.Salt, look = 5 },
            new LocDef { id = 6, name = "Villa Goldfinch", blurb = "Old money, gold frames, rare fish. Don't touch the statues.",
                client = "Lady Goldfinch", level = 4, water = Water.Fresh, look = 6 },
            new LocDef { id = 7, name = "Dr. Kraken's Basement Lab", blurb = "Glowing tanks. Strange fish. Do not read the labels.",
                client = "Dr. Kraken", level = 5, water = Water.Salt, look = 7 },
            new LocDef { id = 8, name = "BigFin Fish Farm", blurb = "Industrial breeding tanks. Lots of fish, lots of muck.",
                client = "Farmer Bertha", level = 6, water = Water.Fresh, look = 8 },
            new LocDef { id = 9, name = "Oceanarium City Aquarium", blurb = "The big leagues. A public reef display with a crowd watching.",
                client = "Curator Ines", level = 7, water = Water.Salt, look = 9 },
            new LocDef { id = 10, name = "Haunted Lighthouse", blurb = "The keeper vanished in 1887. His tank did not.",
                client = "The Keeper (?)", level = 8, water = Water.Salt, look = 10 },
            new LocDef
                { id = 11, name = "Splashtopia Mega Tank", blurb = "The theme park's legendary mega tank. Home of the Leviathan Guppy.",
                    client = "Gillbert Sharkowitz", level = 9, water = Water.Salt, look = 11 },
            new LocDef
                { id = 12, name = "The Hendersons' Backyard",
                    blurb = "A garden pond behind a suburban house. Gnomes, a barbecue and a LOT of leaves.", client = "Dave Henderson",
                    level = 2, water = Water.Fresh, look = 12 },
            new LocDef
                { id = 13, name = "Tanaka Koi Garden",
                    blurb = "A serene koi garden with stone lanterns. The koi are older than you and twice as calm.",
                    client = "Mrs. Tanaka", level = 5, water = Water.Fresh, look = 13 },
            new LocDef { id = 14, name = "Moon Lake Nature Reserve", blurb = "A protected lake. No fishing. Especially not at night.",
                client = "Ranger Rick", level = 3, water = Water.Fresh, look = 14 },
            new LocDef { id = 15, name = "Villa Goldfinch (at night)", blurb = "The lights are on, the doors are locked. Somebody's home.",
                client = "Lady Goldfinch", level = 3, water = Water.Fresh, look = 6 },
            // the big clients (Coast Road): a manor with a grand hall, the zoo's aquarium house, the Sea Life centre
            new LocDef
                { id = 16, name = "Castellane Manor",
                    blurb = "A manor on the coast. A marble hall, a library gallery and a tank the length of a bus.",
                    client = "Baroness Castellane", level = 7, water = Water.Fresh, look = 17 },
            new LocDef
                { id = 17, name = "Wildwood Zoo",
                    blurb = "Past the elephants, left at the penguins: the Rainforest House, with a flooded forest tank, a Lake Malawi wall and a lot of school trips.",
                    client = "Keeper Moss", level = 9, water = Water.Fresh, look = 18 },
            new LocDef
                { id = 18, name = "Sea Life Bay",
                    blurb = "The aquarium in the mountain: windows into the rock, a cave of jellyfish, a dome of kelp, a tunnel through the sharks. You clean these tanks from the inside.",
                    client = "Director Marlow", level = 11, water = Water.Salt, look = 19 },
        };

        public static LocDef Def(int id) => id >= 0 && id < Defs.Count ? Defs[id] : Defs[0];
        /// <summary>Outdoor garden-pond jobs (no outside glass to wipe, pond fish).</summary>
        public static bool IsPond(int id) => id == 12 || id == 13;
        /// <summary>Night-job locations (lake poaching, fish heist).</summary>
        public static bool IsNight(int id) => id == 14 || id == 15;
        /// <summary>The big venues (16-18): bigger buildings, bigger tanks, better pay.</summary>
        public static bool IsVenue(int id) => id >= 16 && id <= 18;
        /// <summary>Day-job locations: 1-13 and the venues.</summary>
        public static bool IsDayJob(int id) => id >= 1 && id <= 13 || IsVenue(id);
        /// <summary>Sea Life Bay: a tank so big it is never drained, re-stocked or rebuilt (no deep tasks, no gear swaps).</summary>
        public static bool Massive(int id) => id == 18;
        /// <summary>Set while building a night variant of a day location (lights become moonlight).</summary>
        static bool nightMode;

        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));
        static Color H(string h) => Mats.Hex(h);

        public static LocInfo Build(int loc, int seed, Transform root)
        {
            FinishKeep();
            var rng = new System.Random(seed * 31 + loc);
            roomRects.Clear();
            roomLights.Clear();
            roomLamps.Clear();
            var info = new LocInfo { name = Def(loc).name };
            scenery = 0;
            lotClip = null;
            activeSite = 0;
            treeKeepOut.Clear();
            lotOff = Vector3.zero;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            switch (loc)
            {
                case 0: Shop(root, info, rng); info.townFrame = root; break;
                case 14: Lake(root, info, rng); break;
                case 15:
                    nightMode = true;
                    Villa(root, info, rng);
                    nightMode = false;
                    Halls(loc, root);
                    Dress(loc, root, info);
                    HeistExtras(info);
                    break;
                default:
                    if (InTownSite(loc)) BuildJobInTown(loc, rng, root, info);
                    else BuildSite(loc, rng, root, info);
                    break;
            }
            HideTown();
            DressTanks(loc, info);
            if (IsDayJob(loc)) LoadingZone(root, info, InTownSite(loc) ? SiteLotLocal(loc) : (Rect?)null);
            Debug.Log("[TF] Built location " + loc + " in " + sw.ElapsedMilliseconds + " ms" + (info.town ? " (in town)" : ""));
            if (!info.trailerParked) (info.trailerSpot, info.trailerSpotYaw) = (info.van, info.vanYaw);
            info.hoseReels = new[] { TrailerReel(info.trailerSpot, info.trailerSpotYaw, 0),
                TrailerReel(info.trailerSpot, info.trailerSpotYaw, 1) };
            info.trailerYaw = info.trailerSpotYaw;
            if (info.driveArea.width < 1f) info.driveArea = new Rect(info.van.x - 28f, info.van.z - 22f, 56f, 44f);
            float far = 0;
            foreach (var ts in info.tankSlots) far = Mathf.Max(far, Vector3.Distance(ts.pos, info.hoseReels[0]));
            if (loc == 0)
            {
                var pa = info.placeArea;
                foreach (var cx in new[] { pa.min.x, pa.max.x }) foreach (var cz in new[] { pa.min.z, pa.max.z })
                    far = Mathf.Max(far, Vector3.Distance(new Vector3(cx, 0, cz), info.hoseReels[0]));
            }
            info.hoseLen = Mathf.Clamp(far * 1.6f + 10f, 26f, 75f);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if ((r.name.Contains("Lamp") || r.name.Contains("Chandelier")) && r.GetComponentInParent<Scenery>(true) == null)
                    roomLamps.Add(r);
            return info;
        }

        // ------------------------------------------------------------------ shared pieces
        /// <summary>Footprints of every room built this location, so outdoor trees never grow indoors.</summary>
        static readonly List<Rect> roomRects = new List<Rect>();

        static Vector3 lastMin, lastMax;

        static GameObject Room(Transform root, Vector3 min, Vector3 max, RoomStyle st, List<Vector4> openings = null,
            List<Vector4> windows = null)
        {
            lastMin = min;
            lastMax = max;
            roomRects.Add(Rect.MinMaxRect(min.x + lotOff.x - 1.6f, min.z + lotOff.z - 1.6f, max.x + lotOff.x + 1.6f,
                max.z + lotOff.z + 1.6f));
            return EnvArt.Room(root, min, max, st, openings, windows);
        }

        public static bool InsideRoom(float x, float z)
        {
            foreach (var r in roomRects) if (r.Contains(new Vector2(x, z))) return true;
            return false;
        }

        public static GameObject Van(Transform root, Vector3 pos, float yaw)
        {
            if (Scenic) return null; // scenery: the one real van is wherever its crew parked it
            var go = EnvArt.Obj("Van", VanArt.Build(false), root, pos, yaw, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1.16f, 0.23f);
            bc.size = new Vector3(2.02f, 2.32f, 5.08f);
            // wheels are their own objects so they can roll and steer (VanDrive)
            int wi = 0;
            foreach (var wz in new[] { VanArt.WheelZF, VanArt.WheelZR })
                foreach (var sd in new[] { -1, 1 })
                {
                    var wm = new MB();
                    VanArt.Wheel(wm, sd);
                    var w = Mats.MakeObj("Wheel" + wi++, wm.ToMesh("vanwheel"), Mats.Vertex, go.transform);
                    w.transform.localPosition = new Vector3(sd * VanArt.WheelX, VanArt.WheelR, wz);
                }
            VanMud.Cover(go);
            VanMud.WashMe(go.transform);
            var it = go.AddComponent<Interact>();
            it.kind = IK.Van;
            VanLettering(go.transform);
            WaterTrailer(root, pos, yaw);
            return go;
        }

        /// <summary>The free field on each side of the van for the shop's name: between two seams, clear of handle, stripes and door track.
        /// (side, z middle, width, y bottom, y top)</summary>
        public static readonly (float side, float z, float w, float y0, float y1)[] VanFields =
            { (1f, 0.43f, 0.94f, 0.92f, 1.86f), (-1f, 0.03f, 1.3f, 0.92f, 1.86f) };

        /// <summary>The name in two lines and what we do below it, each line exactly as wide as the block, the block in the middle of its
        /// field.</summary>
        static void VanLettering(Transform van)
        {
            var lines = new[] { ("BARNABY'S", "1a6a90"), ("BUBBLES", "1a6a90"), ("cleaning · fixing · flipping", "3a4a5a") };
            foreach (var f in VanFields)
            {
                var t = new TextMeshPro[3];
                var cap = new float[3];
                float total = 0, gap = f.w * 0.075f;
                for (int i = 0; i < 3; i++)
                {
                    t[i] = Label(van, lines[i].Item1, Vector3.zero, f.side * 90f, 1f, H(lines[i].Item2));
                    t[i].alignment = TextAlignmentOptions.Capline;
                    cap[i] = FitLine(t[i], f.w);
                    total += cap[i] + (i > 0 ? gap : 0);
                }
                float y = (f.y0 + f.y1 + total) * 0.5f;
                for (int i = 0; i < 3; i++)
                {
                    t[i].transform.localPosition = new Vector3(f.side * 1.012f, y - cap[i] * 0.5f, f.z);
                    y -= cap[i] + gap;
                }
            }
        }

        // ------------------------------------------------------------------ water trailer (hitched behind the van)
        /// <summary>Root-local point where a hose leaves its reel.</summary>
        public static Vector3 TrailerReel(Vector3 vanPos, float vanYaw, int idx) =>
            vanPos + Quaternion.Euler(0, vanYaw, 0) * GearArt.ReelOut(idx);

        static void WaterTrailer(Transform root, Vector3 vanPos, float vanYaw)
        {
            var mb = new MB();
            GearArt.Trailer(mb);
            var tr = EnvArt.Obj("WaterTrailer", mb, root, vanPos, vanYaw, false);
            VanMud.Cover(tr);
            var bc = tr.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1.2f, GearArt.TrailerZ);
            bc.size = new Vector3(1.9f, 1.8f, 3.0f);
            var hitch = tr.AddComponent<BoxCollider>();
            hitch.center = new Vector3(0, 0.5f, -2.75f);
            hitch.size = new Vector3(0.3f, 0.3f, 1.0f);
            for (int i = 0; i < 2; i++)
            {
                float z = GearArt.TankZ(i);
                string word = i == 0 ? "FRESH" : "SALT";
                Color lc = i == 0 ? H("e8fff4") : H("eaf4ff");
                // the word lies round the barrel, in the field between the two upper bands
                foreach (float s in new[] { 1f, -1f })
                {
                    var t = Label(tr.transform, word, new Vector3(s * 0.672f, 1.65f, z), s * 90f, 1f, lc);
                    t.alignment = TextAlignmentOptions.Capline;
                    FitLine(t, 1.02f, 0.27f);
                    Wrap(t, 0.672f);
                }
                // grab zone (separate from the trailer collider so the aim ray finds it)
                var grab = new GameObject("HoseReel" + i);
                grab.transform.SetParent(tr.transform, false);
                grab.transform.localPosition = new Vector3(GearArt.ReelX + 0.08f, GearArt.ReelY - 0.05f, z);
                grab.layer = Layers.Interact;
                var gc = grab.AddComponent<BoxCollider>();
                gc.size = new Vector3(0.5f, 0.95f, 0.95f);
                var gi = grab.AddComponent<Interact>();
                gi.kind = IK.Hose;
                gi.id = i;
                // the nozzle hanging on its hook while the hose is rolled up
                var nm = new MB();
                GearArt.HangingNozzle(nm, i);
                var nz = Mats.MakeObj("HoseNozzle" + i, nm.ToMesh("hosenozzle" + i), Mats.Vertex, tr.transform);
                nz.transform.localPosition = new Vector3(GearArt.ReelX, GearArt.ReelY, z);
            }
        }

        /// <summary>Text as wide as "width", but its capitals no taller than "maxCap" (metres). Returns the height of the
        /// capitals.</summary>
        static float FitLine(TextMeshPro t, float width, float maxCap = 99f)
        {
            float full = Mathf.Max(0.01f, t.GetPreferredValues(t.text).x), size = t.fontSize * width / full;
            var fi = t.font.faceInfo;
            float cap = fi.capLine / fi.pointSize * fi.scale * 0.1f;
            t.fontSize = Mathf.Min(size, maxCap / Mathf.Max(0.001f, cap));
            return cap * t.fontSize;
        }

        /// <summary>Words stay on their board: as big as planned, but never wider than "width" (the shop's name can be long).</summary>
        public static TextMeshPro FitSign(TextMeshPro t, float width, float size)
        {
            t.fontSize = size * 10f;
            float w = t.GetPreferredValues(t.text).x;
            if (w > width) t.fontSize *= width / w;
            return t;
        }

        /// <summary>Bends a label round an upright cylinder of this radius (its middle stays where it is).</summary>
        static void Wrap(TextMeshPro t, float r)
        {
            t.OnPreRenderText += info =>
            {
                for (int m = 0; m < info.materialCount; m++)
                {
                    var mi = info.meshInfo[m];
                    for (int i = 0; i < mi.vertexCount; i++)
                    {
                        var p = mi.vertices[i];
                        float a = p.x / r;
                        mi.vertices[i] = new Vector3(Mathf.Sin(a) * r, p.y, p.z + r - Mathf.Cos(a) * r);
                    }
                }
            };
            t.ForceMeshUpdate();
        }

        static Material labelMat;
        public static TextMeshPro Label(Transform parent, string text, Vector3 localPos, float yaw, float size, Color col,
            bool glow = false)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, yaw + 180f, 0); // TMP reads from behind its +Z
            var t = go.AddComponent<TextMeshPro>();
            t.font = UIKit.Title;
            // one-sided: no mirrored word from behind
            if (labelMat == null)
            {
                labelMat = new Material(t.font.material) { name = "WorldLabel" };
                labelMat.SetFloat("_CullMode", 2f);
            }
            t.fontSharedMaterial = labelMat;
            t.text = text;
            t.fontSize = size * 10f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = col;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(8, 2);
            if (glow) t.fontMaterial.EnableKeyword("GLOW_ON");
            return t;
        }

        static void Station(Transform root, IK kind, MB mb, Vector3 pos, float yaw, string label = null, Color? lc = null)
        {
            var go = EnvArt.Obj(kind.ToString(), mb, root, pos, yaw);
            var it = go.AddComponent<Interact>();
            it.kind = kind;
            go.layer = Layers.Interact;
            if (label != null)
            {
                var b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
                Label(go.transform, label, new Vector3(0, b.max.y + 0.25f, 0), 0, 0.22f, lc ?? Color.white);
            }
        }

        /// <summary>A shop sign on a facade (board + text, optional neon glow).</summary>
        static void FacadeSign(Transform root, string text, Vector3 pos, Vector2 size, Color32 bg, Color32 edge, Color textC,
            float textSize, bool glow = false)
        {
            var mb = new MB();
            mb.RoundBox(Vector3.zero, new Vector3(size.x, size.y, 0.08f), 0.03f, bg, 1);
            mb.Box(new Vector3(0, 0, -0.01f), new Vector3(size.x + 0.08f, size.y + 0.08f, 0.06f), edge);
            var go = EnvArt.Obj("FacadeSign", mb, root, pos, 0, false);
            Label(go.transform, text, new Vector3(0, 0, 0.045f), 0, textSize, textC, glow);
        }

        static void Lights(Color sun, float intensity, Vector3 euler, Color sky, Color ground, Color top, Color hor, Color bot,
            float clouds = 0.5f, float stars = 0f)
        {
            if (Scenic) return;
            if (nightMode)
            {
                sun = H("7a8ad0");
                intensity = 0.5f;
                euler = new Vector3(30, 210, 0);
                sky = H("4a5684");
                ground = H("1e2234");
                top = H("060a18");
                hor = H("2a365c");
                bot = H("0a0c16");
                clouds = 0.25f;
                stars = 1f;
            }
            Boot.SetLighting(sun, intensity, euler, sky, ground);
            Boot.SetSky(top, hor, bot, clouds, stars);
        }

        static void PointLight(Transform root, Vector3 pos, Color c, float range, float intensity)
        {
            if (Scenic) return;
            var go = new GameObject("PointLight");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            roomLights.Add((l, intensity));
        }

        // ------------------------------------------------------------------ room lights + light switch
        static readonly List<(Light l, float on)> roomLights = new List<(Light, float)>();
        static readonly List<Renderer> roomLamps = new List<Renderer>();
        static float lightsK = 1f, lightsTarget = 1f;
        static readonly MaterialPropertyBlock lampMpb = new MaterialPropertyBlock();
        static readonly int _GlowStrength = Shader.PropertyToID("_GlowStrength");

        /// <summary>A wall switch for the room lights: off, the room goes dim and the tank LEDs carry the scene.</summary>
        static void LightSwitch(Transform root, Vector3 pos, float yaw)
        {
            if (Scenic) return;
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0, 0.008f), new Vector3(0.09f, 0.13f, 0.016f), 0.006f, C("f4f0e8"));
            mb.RoundBox(new Vector3(0, 0, 0.02f), new Vector3(0.032f, 0.055f, 0.014f), 0.006f, C("e0d8cc"));
            mb.Box(new Vector3(0, -0.045f, 0.017f), new Vector3(0.012f, 0.006f, 0.002f), G("ffd040"));
            Station(root, IK.LightSwitch, mb, pos, yaw);
        }

        /// <summary>Switch every room light of the loaded location (and the bulbs in the lamp models).</summary>
        public static void SetRoomLights(bool on, bool instant)
        {
            lightsTarget = on ? 1f : 0f;
            if (instant) lightsK = lightsTarget;
            if (instant) ApplyLights();
        }

        /// <summary>Called every frame by World: fades the room lights after a switch flick.</summary>
        public static void TickLights(float dt)
        {
            if (Mathf.Approximately(lightsK, lightsTarget)) return;
            // a quick flicker on the way up, like a fluorescent tube catching
            lightsK = Mathf.MoveTowards(lightsK, lightsTarget, dt * (lightsTarget > lightsK ? 3f : 6f));
            ApplyLights();
        }

        static void ApplyLights()
        {
            float k = lightsK;
            if (lightsTarget > 0.5f && k < 0.98f && Mathf.Sin(Time.time * 60f) > 0.3f) k *= 0.35f;
            roomLights.RemoveAll(x => x.l == null);
            foreach (var (l, on) in roomLights) l.intensity = on * Mathf.Lerp(0.04f, 1f, k);
            roomLamps.RemoveAll(r => r == null);
            foreach (var r in roomLamps)
            {
                r.GetPropertyBlock(lampMpb);
                lampMpb.SetFloat(_GlowStrength, Mathf.Lerp(0.1f, 2.5f, k));
                r.SetPropertyBlock(lampMpb);
            }
            int loc = World.I != null ? World.I.locId : -1;
            // a dark house: just the moon through the windows and the tank LEDs
            if (loc == Jobs.HeistLoc) Boot.SetDim(Mathf.Lerp(0.22f, 1f, k));
            else if (!IsNight(loc)) Boot.SetDim(Mathf.Lerp(0f, 1f, k));      // (out on the lake the moon stays up)
        }
    }
}
