using System.Collections;
using UnityEngine;

namespace TF
{
    /// <summary>Scene entry point. Lives on the only GameObject in the Main scene.</summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot I;
        public Transform world;

        void Awake()
        {
            if (I != null) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            // The game is in English: "$4,321" and "1.5" on every PC, not "$4.321" / "1,5" from the Windows region.
            // (Saves and options are binary / PlayerPrefs, so nothing stored depends on the culture.)
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = inv;
            System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = inv;
            System.Threading.Thread.CurrentThread.CurrentCulture = inv;
            System.Threading.Thread.CurrentThread.CurrentUICulture = inv;
            Options.Load();
            Boot.SetupRendering();
            Options.ApplyDisplay(!Boot.HasArg("test"));
            Locations.TownJobs = Boot.Arg("townjobs", "1") != "0";
            world = new GameObject("World").transform;
            UIKit.EnsureEventSystem();
            Sfx.Init();
            VoiceChat.Create();
            Menus.Create();
            Meta.OnChanged += Trophies.Check;
            PadCursor.Ensure(gameObject);
            Application.runInBackground = true;
        }

        void Update()
        {
            Boot.UpdateOutlineScale();
        }

        IEnumerator Start()
        {
            string test = Boot.Arg("test");
            if (test == null && int.TryParse(Boot.Arg("visit", ""), out int visit) && visit > 0)
            {
                yield return TestBot.Visit(visit);
                yield break;
            }
            if (test == null && Boot.HasArg("cave"))
            {
                yield return TestBot.CaveTrial();
                yield break;
            }
            switch (test)
            {
                case "showcase": yield return RunShowcase(true); break;
                case "fish": yield return RunFishGallery(); break;
                case "decor": yield return TestBot.DecorTest(); break;
                case "jobtown": yield return TestBot.JobTown(); break;
                case "loadtime": yield return TestBot.LoadTime(); break;
                case "feedback": yield return TestBot.Feedback(); break;
                case "angling": yield return TestBot.Angling(); break;
                case "rack": yield return TestBot.RackTest(); break;
                case "carry": yield return TestBot.CarryTest(); break;
                case "windows": yield return TestBot.WindowsTest(); break;
                case "packs": yield return TestBot.PacksTest(); break;
                case "chars": yield return TestBot.Chars(world); break;
                case "folk": yield return TestBot.Townsfolk(); break;
                case "talk": yield return TestBot.Talking(); break;
                case "heroes": yield return RunHeroGallery(); break;
                case "title": yield return TestBot.Title(); break;
                case "radio": yield return TestBot.RadioTest(); break;
                case "radiohost": yield return TestBot.RadioLan(true); break;
                case "radiojoin": yield return TestBot.RadioLan(false); break;
                case "pick": yield return TestBot.Pick(); break;
                case "play": yield return TestBot.Play(); break;
                case "inspect": yield return TestBot.Inspect(); break;
                case "fixes": yield return TestBot.Fixes(); break;
                case "faces": yield return TestBot.Faces(); break;
                case "pond": yield return TestBot.Pond(); break;
                case "bugs2": yield return TestBot.Bugs2(); break;
                case "cleanfeel": yield return TestBot.CleanFeel(); break;
                case "fishlife": yield return TestBot.FishLife(); break;
                case "lighting": yield return TestBot.Lighting(); break;
                case "perks": yield return TestBot.PerksTest(); break;
                case "workshop": yield return TestBot.WorkshopTest(); break;
                case "fishbay": yield return TestBot.FishBayTest(); break;
                case "setup": yield return TestBot.SetupTest(); break;
                case "night": yield return TestBot.NightTest(); break;
                case "dirt": yield return TestBot.Dirt(); break;
                case "zfight": yield return ZFight.Run(); break;
                case "care": yield return TestBot.CareTest(); break;
                case "toollook": yield return TestBot.ToolLook(); break;
                case "looks": yield return TestBot.LooksTest(); break;
                case "backs": yield return TestBot.Backs(world); break;
                case "lines": yield return TestBot.Lines(world); break;
                case "terra": yield return TestBot.Terra(transform); break;
                case "scape": yield return TestBot.Scape(transform); break;
                case "viv": yield return TestBot.Viv(transform); break;
                case "perf": yield return TestBot.Perf(); break;
                case "vansign": yield return TestBot.VanSign(); break;
                case "vet": yield return TestBot.Vet(); break;
                case "wish": yield return TestBot.WishTest(); break;
                case "sky": yield return TestBot.SkyTest(); break;
                case "traffic": yield return TestBot.TrafficTest(); break;
                case "roads": yield return TestBot.RoadsTest(); break;
                case "plots": yield return TestBot.PlotsTest(); break;
                case "breed": yield return TestBot.BreedTest(); break;
                case "nest": yield return TestBot.NestTest(); break;
                case "nesthost": yield return TestBot.NestHost(); break;
                case "nestjoin": yield return TestBot.NestJoin(); break;
                case "penhost": yield return TestBot.PenHost(); break;
                case "penjoin": yield return TestBot.PenJoin(); break;
                case "breedhost": yield return TestBot.BreedHost(); break;
                case "breedjoin": yield return TestBot.BreedJoin(); break;
                case "traffichost": yield return TestBot.TrafficHost(); break;
                case "trafficjoin": yield return TestBot.TrafficJoin(); break;
                case "skyhost": yield return TestBot.SkyHost(); break;
                case "skyjoin": yield return TestBot.SkyJoin(); break;
                case "wishhost": yield return TestBot.WishHost(); break;
                case "wishjoin": yield return TestBot.WishJoin(); break;
                case "vethost": yield return TestBot.VetHost(); break;
                case "vetjoin": yield return TestBot.VetJoin(); break;
                case "voice": yield return TestBot.VoiceTest(); break;
                case "voicehost": yield return TestBot.VoiceHost(); break;
                case "voicejoin": yield return TestBot.VoiceJoin(); break;
                case "vivhost": yield return TestBot.VivHost(); break;
                case "vivjoin": yield return TestBot.VivJoin(); break;
                case "scapehost": yield return TestBot.ScapeHost(); break;
                case "scapejoin": yield return TestBot.ScapeJoin(); break;
                case "terrahost": yield return TestBot.TerraHost(); break;
                case "terrajoin": yield return TestBot.TerraJoin(); break;
                case "putup": yield return TestBot.PutUp(); break;
                case "lakehost": yield return TestBot.LakeHost(); break;
                case "lakejoin": yield return TestBot.LakeJoin(); break;
                case "backhost": yield return TestBot.BackHost(); break;
                case "backjoin": yield return TestBot.BackJoin(); break;
                case "tanklife": yield return TestBot.TankLife(); break;
                case "putback": yield return TestBot.PutBack(); break;
                case "arms": yield return TestBot.Arms(); break;
                case "handclean": yield return TestBot.HandClean(); break;
                case "host": yield return TestBot.Host(); break;
                case "join": yield return TestBot.Join(); break;
                case "shop": yield return TestBot.Shop(); break;
                case "move": yield return TestBot.TankMove(); break;
                case "saveload": yield return TestBot.SaveLoad(); break;
                case "oldsaves": yield return TestBot.OldSaves(); break;
                case "tour": yield return TestBot.Tour(); break;
                case "models": yield return TestBot.ExportModels(); break;
                case "room": yield return TestBot.RoomTest(); break;
                case "roomhost": yield return TestBot.RoomHost(); break;
                case "roomjoin": yield return TestBot.RoomJoin(); break;
                case "dress": yield return TestBot.DressTest(); break;
                case "rooms": yield return TestBot.RoomsTest(); break;
                case "houses": yield return TestBot.Houses(); break;
                case "venues": yield return TestBot.Venues(); break;
                case "zoo": yield return TestBot.Zoo(); break;
                case "zootown": yield return TestBot.ZooTown(); break;
                case "nursery": yield return TestBot.NurseryTest(); break;
                case "cavewalk": yield return TestBot.CaveWalk(); break;
                case "cart": yield return TestBot.Cart(); break;
                case "carthost": yield return TestBot.CartHost(); break;
                case "cartjoin": yield return TestBot.CartJoin(); break;
                case "photo": yield return TestBot.PhotoTest(); break;
                case "meadow": yield return TestBot.MeadowTest(); break;
                case "terrain": yield return TestBot.Terrain(); break;
                case "look": yield return TestBot.LookTown(); break;
                case "park": yield return TestBot.Park(); break;
                case "toolhost": yield return TestBot.ToolHost(); break;
                case "fivehost": yield return TestBot.FiveHost(); break;
                case "fivejoin": yield return TestBot.FiveJoin(); break;
                case "print": yield return TestBot.Print(); break;
                case "fivecharshost": TestBot.FiveChars(); yield return TestBot.FiveHost(); break;
                case "fivecharsjoin": TestBot.FiveChars(); yield return TestBot.FiveJoin(); break;
                case "tooljoin": yield return TestBot.ToolJoin(); break;
                case "parkhost": yield return TestBot.ParkHost(); break;
                case "parkjoin": yield return TestBot.ParkJoin(); break;
                case "heist": yield return TestBot.Heist(); break;
                case "decorate": yield return TestBot.Decorate(); break;
                case "ui": yield return TestBot.Ui(); break;
                case "hud": yield return TestBot.Hud(); break;
                case "netui": yield return TestBot.NetUi(); break;
                case "progression": yield return TestBot.Progression(); break;
                case "tools": yield return TestBot.ToolsBuy(); break;
                case "selltank": yield return TestBot.SellTank(); break;
                case "caught": yield return TestBot.Caught(); break;
                case "water": yield return TestBot.WaterTest(); break;
                case "hostquit": yield return TestBot.HostQuit(); break;
                case "joinquit": yield return TestBot.JoinQuit(); break;
                case "pad": yield return TestBot.PadTest(); break;
                case "town": yield return TestBot.TownTest(); break;
                case "shapes": yield return TestBot.ShapesTest(); break;
                case "swim": yield return TestBot.Swim(); break;
                case "cars": yield return TestBot.Cars(); break;
                case "sign": yield return TestBot.SignTest(); break;
                case "outline": yield return TestBot.OutlineTest(); break;
                case "bench": yield return TestBot.BenchTest(); break;
                case "shrink": yield return TestBot.ShrinkTest(); break;
                case "ride": yield return TestBot.RideTest(); break;
                case "shrinkhost": yield return TestBot.ShrinkHost(); break;
                case "shrinkjoin": yield return TestBot.ShrinkJoin(); break;
                case "mp4host": yield return TestBot.Mp4Host(); break;
                case "mp4client": yield return TestBot.Mp4Client(); break;
                default:
                    Menus.ShowTitle();
                    yield return new WaitForSecondsRealtime(1.2f);
                    // while the menu is open: get the town ready in small bites, so starting a game doesn't have to
                    while (!Session.InGame && Locations.Warm(5f)) yield return null;
                    break;
            }
        }

        IEnumerator RunShowcase(bool auto)
        {
            Boot.SetSky(Mats.Hex("5aa0e8"), Mats.Hex("cfe8ff"), Mats.Hex("8aa0b0"), 0.5f, 0);
            Boot.SetLighting(new Color(1f, 0.93f, 0.82f), 1.3f, new Vector3(40, 60, 0), new Color(0.62f, 0.66f, 0.78f),
                new Color(0.4f, 0.34f, 0.3f));
            var lt = Showcase.BuildLivingRoom(world, 7, Boot.HasArg("dirty"));
            var tv = lt.tank;
            Vector3 front = tv.transform.TransformPoint(new Vector3(0.1f, tv.glassBottom + 0.3f, 1.25f));
            Boot.Cam.transform.position = front + Vector3.up * 0.25f;
            Boot.Cam.transform.LookAt(tv.transform.TransformPoint(new Vector3(0, tv.glassBottom + 0.25f, 0)));
            if (!auto) yield break;
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot(Boot.Arg("shotname", "showcase"));
            Boot.Cam.transform.position = tv.transform.TransformPoint(new Vector3(1.6f, 1.6f, 2.6f));
            Boot.Cam.transform.LookAt(tv.transform.TransformPoint(new Vector3(0, 0.8f, 0)));
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot(Boot.Arg("shotname", "showcase") + "_wide");
            Application.Quit();
        }

        /// <summary>-tf_test heroes: the eight playable characters: line-up front / back / side, a portrait each, all
        /// expressions, walking, sitting, waving, holding a tool, swimming (hr_*).</summary>
        IEnumerator RunHeroGallery()
        {
            Boot.SetSky(Mats.Hex("8ab8e0"), Mats.Hex("c8e0f0"), Mats.Hex("506070"), 0, 0);
            Boot.SetLighting(new Color(1f, 0.96f, 0.9f), 1.25f, new Vector3(40, 160, 0), new Color(0.62f, 0.68f, 0.8f),
                new Color(0.4f, 0.38f, 0.34f));
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.SetParent(world, false);
            floor.transform.localScale = new Vector3(6, 1, 3);
            floor.GetComponent<MeshRenderer>().sharedMaterial = Mats.Toon(Mats.Hex("d8d0c4"));
            int only = int.Parse(Boot.Arg("only", "-1")), from = int.Parse(Boot.Arg("from", "0")),
                N = Mathf.Min(CharArt.PlayerCount, int.Parse(Boot.Arg("to", "99")) + 1) - from;
            float wide = Mathf.Max(6.4f, N * 1.08f); // distance that fits the whole line-up
            var rigs = new System.Collections.Generic.List<CharRig>();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < N; i++)
            {
                var holder = new GameObject("H" + i).transform;
                holder.SetParent(world, false);
                holder.localPosition = new Vector3((i - (N - 1) * 0.5f) * 1.15f, 0, 0);
                rigs.Add(CharArt.Build(holder, CharArt.PlayerLook(from + i), 0));
            }
            int verts = 0;
            foreach (var mf in world.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null)
                verts += mf.sharedMesh.vertexCount;
            Debug.Log("[TFTest] heroes built in " + sw.ElapsedMilliseconds + " ms, " + verts / N + " verts each");
            void Turn(float yaw)
            {
                foreach (var r in rigs) r.transform.parent.localRotation = Quaternion.Euler(0, yaw, 0);
            }
            var cam = Boot.Cam.transform;
            Boot.Cam.fieldOfView = 34;
            void View(Vector3 at, float dist, float yaw, float pitch)
            {
                cam.rotation = Quaternion.Euler(pitch, yaw, 0);
                cam.position = at - cam.forward * dist;
            }
            Turn(180);
            View(new Vector3(0, 0.86f, 0), wide, 0, 5);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("hr_front");
            if (only < 0)
            {
                Turn(0);
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("hr_back");
                Turn(100);
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("hr_side");
            }
            // portraits: three quarters, close
            Turn(180 - 24);
            for (int i = 0; i < N; i++)
            {
                if (only >= 0 && from + i != only) continue;
                var p = rigs[i].transform.parent.position;
                View(p + Vector3.up * rigs[i].height * 0.5f, 3.25f, 0, 6);
                yield return new WaitForSeconds(0.35f);
                yield return Boot.Shot("hr_p" + (from + i));
                View(p + Vector3.up * (rigs[i].head.position.y + 0.2f), 1.5f, 0, 4);
                yield return new WaitForSeconds(0.2f);
                yield return Boot.Shot("hr_q" + (from + i));
            }
            Turn(180);
            if (only < 0)
            {
                // expressions: the line-up from chest height, shot in two halves
                foreach (var r in rigs) r.react = 3;
                for (int e = 0; e < BodyArt.ExprCount; e++)
                {
                    foreach (var r in rigs) { r.expr = e; r.reactAge = 1.6f; }
                    // four at a time
                    for (int k = 0; k * 4 < N; k++)
                    {
                        View(new Vector3((k * 4 + 1.5f - (N - 1) * 0.5f) * 1.15f, 1.12f, 0), 4.6f, 0, 2);
                        yield return new WaitForSeconds(0.3f);
                        yield return Boot.Shot("hr_e" + e + (char)('a' + k));
                    }
                }
                foreach (var r in rigs) { r.react = -1; r.expr = 0; }
                View(new Vector3(0, 0.86f, 0), wide, 0, 5);
                Turn(130);
                foreach (var r in rigs) r.speed = 3f;
                yield return new WaitForSeconds(1.1f);
                yield return Boot.Shot("hr_walk1");
                yield return new WaitForSeconds(0.17f);
                yield return Boot.Shot("hr_walk2");
                foreach (var r in rigs) r.speed = 0;
                Turn(140);
                foreach (var r in rigs) r.emote = 5;
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("hr_sit");
                Turn(180);
                foreach (var r in rigs) { r.emote = 1; r.emoteT = 0; }
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("hr_wave");
                foreach (var r in rigs) { r.emote = 2; r.emoteT = 0; }
                yield return new WaitForSeconds(0.85f);
                yield return Boot.Shot("hr_dance");
                Turn(150);
                foreach (var r in rigs)
                {
                    r.emote = 0;
                    r.gripping = true;
                    r.armOverride = true;
                    r.armTarget = Quaternion.Euler(-75, 0, 0);
                    ToolArt.BuildHandModel(ToolId.Sponge, r.handR);
                }
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("hr_tool");
                foreach (var r in rigs)
                {
                    r.gripping = false;
                    r.armOverride = false;
                    r.swim = 1;
                    r.speed = 0.7f;
                    float piv = r.height * 0.54f;
                    r.transform.localRotation = Quaternion.Euler(75, 0, 0);
                    r.transform.localPosition = Vector3.up * (piv + 0.3f) - r.transform.localRotation * Vector3.up * piv;
                }
                Turn(100);
                yield return new WaitForSeconds(1.2f);
                yield return Boot.Shot("hr_swim");
            }
            Application.Quit();
        }

        IEnumerator RunFishGallery()
        {
            Boot.SetSky(Mats.Hex("203040"), Mats.Hex("406080"), Mats.Hex("101820"), 0, 0);
            Boot.SetLighting(Color.white, 1.2f, new Vector3(30, 150, 0), new Color(0.6f, 0.65f, 0.8f), new Color(0.35f, 0.32f, 0.3f));
            int page = int.Parse(Boot.Arg("page", "0"));
            int per = 36, morph = int.Parse(Boot.Arg("morph", "0")); // (-tf_morph 1-4: everybody in that colour)
            for (int p = page; p * per < FishDB.Count; p++)
            {
                foreach (Transform t in world) Destroy(t.gameObject);
                yield return null;
                Showcase.BuildFishGallery(world, p * per, per, morph);
                Boot.Cam.transform.position = new Vector3(0, 1.05f, -1.45f);
                Boot.Cam.transform.rotation = Quaternion.identity;
                Boot.Cam.fieldOfView = 50;
                yield return new WaitForSeconds(0.8f);
                yield return Boot.Shot("fish_" + p + (morph > 0 ? "_" + (Morph)morph : ""));
            }
            Application.Quit();
        }
    }
}
