using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What hangs on the walls and stands in the corners of every place with work in it: pictures (<see cref="PictureArt"/>) and
    /// the
    /// shop's own curiosities (<see cref="RoomItems"/>), room by room. Nothing here draws a number from the shared seed. Check:
    /// `-tf_test dress` (nothing over a door, a window, a sign or another piece).</summary>
    public static partial class Locations
    {
        const int Front = 0, Back = 1, Left = 2, Right = 3;

        /// <summary>One room while it is being dressed. Walls as seen from the root: front +z, back -z, left -x, right +x; `at` = x or
        /// z.</summary>
        class Dresser
        {
            public Transform root;
            public float x0, x1, z0, z1, h;

            void Wall(int side, float at, float y, out Vector3 p, out Quaternion q)
            {
                const float gap = 0.004f;
                p = side == Front ? new Vector3(at, y, z1 - gap) : side == Back ? new Vector3(at, y, z0 + gap)
                    : side == Left ? new Vector3(x0 + gap, y, at) : new Vector3(x1 - gap, y, at);
                q = Quaternion.Euler(0, side == Front ? 180 : side == Back ? 0 : side == Left ? 90 : -90, 0);
            }

            /// <summary>A picture; `high` = its own height without the frame.</summary>
            public Dresser Pic(int side, float at, float y, string name, float high, Frame f)
            {
                Wall(side, at, y, out var p, out var q);
                HangPicture(root, name, high, f, p, q);
                return this;
            }

            /// <summary>A piece that hangs on a wall.</summary>
            public Dresser On(int side, float at, float y, PM m, float s = 1f)
            {
                Wall(side, at, y, out var p, out var q);
                Set(m, p, q, s);
                return this;
            }

            /// <summary>A piece on the floor. Solid, unless it stands where nobody walks.</summary>
            public Dresser Stand(PM m, float x, float z, float yaw, float s = 1f, float y = 0, bool solid = true)
            {
                var go = Set(m, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), s);
                if (!solid) return this;
                var b = PropArt.Get(m).bounds;
                var core = RoomView.Core(m);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = core.x > 0 ? new Vector3(0, b.center.y, 0) : b.center;
                bc.size = core.x > 0 ? new Vector3(core.x, b.size.y, core.y) : b.size;
                return this;
            }

            /// <summary>A piece that hangs from the ceiling.</summary>
            public Dresser Ceil(PM m, float x, float z, float yaw, float s = 1f)
            {
                Set(m, new Vector3(x, h, z), Quaternion.Euler(0, yaw, 0), s);
                return this;
            }

            GameObject Set(PM m, Vector3 p, Quaternion q, float s)
            {
                var go = Mats.MakeObj("Dress_" + m, PropArt.Get(m), PropArt.Mat(m), root);
                go.transform.localPosition = p;
                go.transform.localRotation = q;
                go.transform.localScale = Vector3.one * s;
                if (!Scenic) RoomView.Bring(go, m);
                return go;
            }
        }

        static void HangPicture(Transform root, string name, float high, Frame f, Vector3 p, Quaternion q)
        {
            var go = Mats.MakeObj("Dress_" + name, PictureArt.Picture(name, high, f), PictureArt.Mat, root);
            go.transform.localPosition = p;
            go.transform.localRotation = q;
        }

        /// <summary>A woven rug (persian, koi, wave, stripe, mat) of any width.</summary>
        static void WovenRug(Transform root, string name, float width, Vector3 p, float yaw = 0)
        {
            var go = Mats.MakeObj("Dress_rug" + name, PictureArt.Rug("rug" + name, width), PictureArt.Mat, root);
            go.transform.localPosition = p;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        static void Dress(int loc, Transform root, LocInfo info)
        {
            Dresser Hall(float x, float z, float h) => new Dresser { root = root, x0 = -x, x1 = x, z0 = -z, z1 = z, h = h };
            Dresser In(RoomKind k)
            {
                foreach (var r in info.wing)
                    if (r.kind == k) return new Dresser { root = root, x0 = r.min.x, x1 = r.max.x, z0 = r.min.z, z1 = r.max.z,
                        h = r.max.y };
                return null;
            }
            switch (loc)
            {
                case 1: DressEdna(Hall(3.5f, 3.5f, 2.8f), In(RoomKind.Kitchen)); break;
                case 2: DressDorm(Hall(2.5f, 2.5f, 2.6f)); break;
                case 3: DressDentist(Hall(4.5f, 4f, 2.9f), In(RoomKind.Surgery), In(RoomKind.XRay), In(RoomKind.Toilet)); break;
                case 4: DressPemberton(Hall(5f, 4.5f, 2.8f)); break;
                case 5: DressSushi(Hall(5f, 4.5f, 3f), In(RoomKind.SushiKitchen), In(RoomKind.Toilet), In(RoomKind.Tatami)); break;
                case 6:
                case 15: DressVilla(Hall(7f, 6f, 4f)); break;
                case 7: DressLab(Hall(6f, 5f, 3f), In(RoomKind.Specimens), In(RoomKind.Theatre), In(RoomKind.Console)); break;
                case 8: DressFarm(Hall(9f, 8f, 5f), In(RoomKind.Hatchery), In(RoomKind.FeedStore), In(RoomKind.Office)); break;
                case 9: DressOcean(Hall(10f, 8f, 6f), In(RoomKind.Pumps), In(RoomKind.SickBay), In(RoomKind.Divers)); break;
                case 10: DressLight(Hall(4f, 4f, 3.2f), In(RoomKind.Galley), In(RoomKind.Stairs), In(RoomKind.Cabin)); break;
                case 12:
                case 13:
                    DressPond(loc == 13, In(RoomKind.Kitchen), In(RoomKind.Living), In(RoomKind.Bedroom), In(RoomKind.Bath));
                    break;
                case 16: DressManor(Hall(11f, 8f, 5f)); break;
                case 17: DressZoo(Hall(14f, 10f, 6f)); break;
                case 18: DressPark(root); break;
                default:
                    DressSplash(Hall(12f, 10f, 8f), In(RoomKind.Lockers), In(RoomKind.Showers), In(RoomKind.Snacks), In(RoomKind.FirstAid));
                    break;
            }
        }

        // ------------------------------------------------------------------ homes
        static void DressEdna(Dresser d, Dresser kitchen)
        {
            d.Pic(Front, -1.5f, 1.72f, "goldies", 0.42f, Frame.Wood).Pic(Front, -2.45f, 1.95f, "stilllife", 0.38f, Frame.Gilt)
                .Pic(Front, -0.55f, 1.74f, "family", 0.42f, Frame.Wood).Pic(Front, 0.38f, 1.72f, "stitch", 0.34f, Frame.Wood)
                .Pic(Left, -1.9f, 1.68f, "lilies", 0.5f, Frame.White).On(Left, 1.95f, 1.62f, PM.QPlates)
                .Pic(Right, 0.95f, 1.66f, "anemones", 0.6f, Frame.Gilt).On(Right, 2.3f, 1.9f, PM.QCuckoo)
                .Pic(Back, -1.07f, 1.98f, "pond", 0.4f, Frame.Wood).Pic(Back, 1.32f, 1.6f, "keeper", 0.55f, Frame.Wood)
                .Stand(PM.QMonstera, 2.76f, 2.82f, 180);
            kitchen.Pic(Front, -1.48f, 1.66f, "fins", 0.4f, Frame.Bare).On(Right, -6.4f, 1.62f, PM.QPlates);
        }

        static void DressDorm(Dresser d)
        {
            d.Pic(Front, -1.3f, 1.6f, "metal", 0.8f, Frame.Bare).Pic(Front, -0.6f, 1.64f, "bmovie", 0.8f, Frame.Tape)
                .Pic(Front, 0.12f, 1.58f, "surf", 0.8f, Frame.Bare).Pic(Right, 1.75f, 1.56f, "jazz", 0.8f, Frame.Tape)
                .Pic(Right, 1.02f, 1.5f, "hang", 0.6f, Frame.Bare).On(Right, -0.35f, 1.95f, PM.QNeonWave)
                .Pic(Right, -1.65f, 1.6f, "lost", 0.36f, Frame.Tape).Pic(Left, -1.45f, 1.62f, "rex", 0.5f, Frame.Tape)
                .Pic(Left, 1.75f, 1.55f, "banana", 0.36f, Frame.Tape).Pic(Back, -0.42f, 1.62f, "starry", 0.46f, Frame.Bare)
                .Stand(PM.QSurf, -2.12f, 2.24f, 180);
        }

        static void DressPemberton(Dresser d)
        {
            d.Pic(Back, -0.3f, 1.98f, "evolution", 0.34f, Frame.Black).Pic(Back, -2.32f, 1.7f, "family", 0.44f, Frame.Wood)
                .Pic(Back, -1.55f, 1.72f, "whale", 0.5f, Frame.White).Pic(Back, 2.4f, 1.8f, "anemones", 0.5f, Frame.White)
                .Pic(Back, 3.3f, 1.84f, "mondrian", 0.42f, Frame.White).Pic(Right, -2.3f, 1.68f, "kiss", 0.66f, Frame.Gilt)
                .On(Right, -0.55f, 1.75f, PM.QTrinkets).Pic(Right, 0.75f, 1.2f, "crayon", 0.28f, Frame.Tape)
                .Pic(Right, 1.25f, 1.5f, "lost", 0.36f, Frame.Tape).Pic(Left, -3.2f, 1.66f, "stitch", 0.38f, Frame.Wood)
                .On(Left, 2.1f, 1.85f, PM.QOars).Pic(Front, 0.05f, 1.7f, "pond", 0.5f, Frame.Wood)
                .Pic(Front, 1.12f, 1.7f, "stilllife", 0.42f, Frame.Wood).Stand(PM.QCoats, 3.62f, 4.15f, 180)
                .Stand(PM.QPalm, -4.2f, 3.75f, 180).Stand(PM.QGlobe, -4.45f, -3.95f, 30);
        }

        static void DressVilla(Dresser d)
        {
            d.Pic(Back, 0, 2.78f, "watch", 1.05f, Frame.Gilt).Pic(Back, -3.3f, 1.95f, "lady", 0.9f, Frame.Gilt)
                .Pic(Back, -2.05f, 1.95f, "rider", 0.9f, Frame.Gilt).Pic(Back, 3.25f, 1.9f, "pearl", 0.8f, Frame.Gilt)
                .Pic(Back, 6.0f, 1.95f, "baroness", 0.9f, Frame.Gilt).Pic(Left, -3.1f, 2.05f, "adam", 0.8f, Frame.Gilt)
                .Pic(Left, 3.2f, 1.95f, "kiss", 0.8f, Frame.Gilt).Pic(Right, -3.6f, 1.95f, "admiral", 0.85f, Frame.Gilt)
                .Pic(Right, -2.4f, 1.95f, "vincent", 0.7f, Frame.Wood).Pic(Right, 3.2f, 1.95f, "lion", 0.9f, Frame.Gilt)
                .On(Right, 2.3f, 1.95f, PM.QSconce).On(Right, 4.1f, 1.95f, PM.QSconce).Pic(Front, -1.88f, 1.9f, "mona", 0.7f, Frame.Gilt)
                .Pic(Front, 1.88f, 1.9f, "anemones", 0.7f, Frame.Gilt).Stand(PM.QNeptune, -6.25f, -5.1f, 45)
                .Stand(PM.QPalm, -6.2f, 5.2f, 180).Stand(PM.QPalm, 6.1f, 5.1f, 90).Stand(PM.QGrandClock, 6.78f, -4.9f, -90);
        }

        static void DressManor(Dresser d)
        {
            d.Pic(Back, 0, 3.86f, "watch", 1.3f, Frame.Gilt).Pic(Back, -5.35f, 2.5f, "rider", 1.3f, Frame.Gilt)
                .Pic(Back, 5.8f, 2.6f, "kiss", 0.95f, Frame.Gilt).Pic(Back, 9.6f, 3.35f, "admiral", 1.1f, Frame.Gilt)
                .Pic(Right, 1.6f, 2.95f, "adam", 0.95f, Frame.Gilt).Pic(Right, 3.35f, 2.2f, "lion", 0.9f, Frame.Gilt)
                .Pic(Right, -6.1f, 2.1f, "mona", 0.95f, Frame.Gilt).Pic(Front, 6.5f, 2.4f, "baroness", 1.25f, Frame.Gilt)
                .Pic(Front, 2.75f, 2.35f, "pearl", 0.95f, Frame.Gilt).Stand(PM.QGrandClock, -6.95f, -7.78f, 0)
                .Stand(PM.QNeptune, -9.7f, -6.7f, 30).Stand(PM.QNeptune, 9.7f, -6.7f, -30)
                .Stand(PM.QGlobe, -9.3f, 3.2f, 30, 1.25f, 2.6f, false);
        }

        static void DressPond(bool koi, Dresser kitchen, Dresser living, Dresser bed, Dresser bath)
        {
            if (koi)
            {
                kitchen.Pic(Left, -7.3f, 1.65f, "fishchart", 0.9f, Frame.Poster).Pic(Right, -8.3f, 1.65f, "menu", 0.8f, Frame.Bare);
                living.Pic(Left, -8.7f, 1.6f, "wave", 0.55f, Frame.Black).Pic(Right, -9.45f, 1.7f, "carp", 0.95f, Frame.Bare)
                    .Pic(Right, -5.35f, 1.65f, "pond", 0.46f, Frame.Black).Ceil(PM.QLanterns, 1.7f, -7.2f, 0);
                bed.Pic(Right, -6.5f, 1.8f, "lilies", 0.55f, Frame.Black).Pic(Left, -7.45f, 1.65f, "frogking", 0.4f, Frame.Wood);
            }
            else
            {
                kitchen.Pic(Left, -7.3f, 1.65f, "goldies", 0.42f, Frame.Wood).On(Right, -8.3f, 1.65f, PM.QPlates);
                living.Pic(Back, 0, 2.05f, "pond", 0.55f, Frame.Wood).Pic(Right, -7.5f, 1.66f, "lilies", 0.46f, Frame.White)
                    .Pic(Right, -5.35f, 1.65f, "frogking", 0.5f, Frame.Gilt).On(Left, -7.55f, 1.75f, PM.QBass);
                bed.Pic(Right, -6.5f, 1.8f, "wave", 0.55f, Frame.Wood).Pic(Left, -7.45f, 1.65f, "stitch", 0.36f, Frame.Wood);
            }
            bath.Pic(Left, -9.3f, 1.65f, koi ? "whale" : "splash", 0.6f, Frame.Black);
        }

        // ------------------------------------------------------------------ shops, practices, labs
        static void DressDentist(Dresser d, Dresser surgery, Dresser xray, Dresser wc)
        {
            d.Pic(Left, -2.35f, 1.8f, "brush", 0.8f, Frame.Poster).Pic(Left, 0.72f, 1.78f, "eyechart", 0.6f, Frame.Bare)
                .Pic(Left, 1.72f, 1.9f, "anatomy", 0.44f, Frame.Black).Pic(Left, 3.0f, 1.8f, "rex", 0.5f, Frame.White)
                .Pic(Left, 3.0f, 1.2f, "crayon", 0.28f, Frame.Tape).Pic(Right, 1.4f, 1.9f, "teamwork", 0.42f, Frame.Black)
                .Pic(Right, 2.5f, 1.75f, "lion", 0.62f, Frame.Wood).On(Front, 2.35f, 2.2f, PM.QFishClock);
            surgery.Pic(Right, -7.55f, 1.65f, "scream", 0.5f, Frame.Black);
            xray.Pic(Left, -7.3f, 1.65f, "blueprint", 0.34f, Frame.Black);
            wc.Pic(Left, -7.4f, 1.6f, "fins", 0.42f, Frame.Bare);
        }

        static void DressSushi(Dresser d, Dresser kitchen, Dresser wc, Dresser tatami)
        {
            d.Pic(Back, 0, 2.12f, "wave", 0.75f, Frame.Black).Pic(Back, -1.75f, 1.7f, "carp", 0.95f, Frame.Bare)
                .Pic(Back, 4.66f, 1.7f, "carp", 0.95f, Frame.Bare).Pic(Back, -4.25f, 1.7f, "menu", 0.8f, Frame.Poster)
                .Pic(Left, -1.6f, 1.72f, "lilies", 0.6f, Frame.Black).Pic(Left, 0.5f, 1.72f, "storm", 0.6f, Frame.Black)
                .Pic(Left, 2.4f, 1.72f, "fishchart", 0.95f, Frame.Poster).Pic(Right, 2.4f, 1.72f, "carp", 1.1f, Frame.Bare)
                .Pic(Right, 0.4f, 1.72f, "pond", 0.6f, Frame.Black).Pic(Right, -1.6f, 1.72f, "harbour", 0.9f, Frame.Poster)
                .Ceil(PM.QLanterns, -4.0f, -0.5f, 0).Ceil(PM.QLanterns, 4.0f, -0.5f, 0).Stand(PM.QVase, -4.55f, 4.1f, 135);
            kitchen.Pic(Front, -1.65f, 1.62f, "menu", 0.75f, Frame.Bare).On(Front, -0.6f, 1.6f, PM.QPlates);
            wc.Pic(Left, -7.2f, 1.62f, "banana", 0.4f, Frame.Black);
            tatami.Pic(Right, -7.1f, 1.55f, "whale", 0.5f, Frame.Black);
        }

        static void DressLab(Dresser d, Dresser specimens, Dresser theatre, Dresser console)
        {
            d.Pic(Front, -4.5f, 1.88f, "anatomy", 0.5f, Frame.Bare).Pic(Front, -2.35f, 1.75f, "evolution", 0.44f, Frame.Black)
                .Pic(Front, -0.85f, 1.7f, "landchart", 0.95f, Frame.Poster).Pic(Front, 0.4f, 1.7f, "blueprint", 0.55f, Frame.Black)
                .Pic(Front, 1.5f, 1.7f, "cycle", 0.6f, Frame.Black).Pic(Front, 2.55f, 1.6f, "lost", 0.4f, Frame.Tape)
                .Pic(Left, -2.0f, 1.65f, "scream", 0.72f, Frame.Black).Pic(Left, -0.5f, 1.65f, "map", 0.5f, Frame.Black)
                .Pic(Left, 1.0f, 1.65f, "starry", 0.6f, Frame.Black).Pic(Left, 2.45f, 1.65f, "bmovie", 0.85f, Frame.Poster)
                .Pic(Right, 1.0f, 1.9f, "teamwork", 0.45f, Frame.Black).Pic(Right, 2.3f, 1.62f, "eyechart", 0.6f, Frame.Bare)
                .Pic(Right, -0.75f, 1.65f, "rex", 0.6f, Frame.Black).Pic(Right, -2.2f, 1.68f, "fishchart", 0.95f, Frame.Poster)
                .Stand(PM.QHelmet, -5.5f, -0.5f, 90);
            specimens.Pic(Front, -5.15f, 1.62f, "whale", 0.5f, Frame.Black).Pic(Front, -2.6f, 1.62f, "hang", 0.7f, Frame.Bare);
            theatre.Pic(Front, -0.95f, 1.62f, "brush", 0.75f, Frame.Poster).Pic(Left, -7.4f, 1.68f, "popart", 0.5f, Frame.Black);
            console.Pic(Back, 4.98f, 1.82f, "jazz", 0.8f, Frame.Bare).Pic(Left, -7.1f, 1.72f, "eotm", 0.42f, Frame.Wood)
                .Pic(Right, -8.1f, 1.62f, "mona", 0.5f, Frame.Gilt).Pic(Front, 2.9f, 1.62f, "metal", 0.8f, Frame.Bare);
        }

        static void DressFarm(Dresser d, Dresser hatchery, Dresser feed, Dresser office)
        {
            d.Pic(Back, -6.3f, 2.25f, "farm", 1.0f, Frame.Wood).Pic(Back, 0, 2.25f, "gothic", 1.1f, Frame.Wood)
                .Pic(Back, 5.0f, 2.25f, "fishchart", 1.1f, Frame.Poster).Pic(Back, -4.3f, 2.2f, "keeper", 0.8f, Frame.Wood)
                .Pic(Front, 2.95f, 1.85f, "eotm", 0.6f, Frame.Wood).On(Front, 4.05f, 1.72f, PM.QCork)
                .Pic(Front, 5.6f, 1.9f, "harbour", 1.1f, Frame.Poster).Pic(Front, 7.4f, 1.9f, "lilies", 0.85f, Frame.Wood)
                .Pic(Front, -3.1f, 1.9f, "zoo", 1.1f, Frame.Poster).On(Front, -4.9f, 1.95f, PM.QOars)
                .Pic(Front, -6.9f, 1.95f, "enamel", 0.9f, Frame.Enamel).On(Left, 5.5f, 2.05f, PM.QSwordfish)
                .Pic(Right, 4.6f, 1.9f, "frogking", 0.7f, Frame.Gilt).Pic(Right, 6.0f, 1.9f, "storm", 0.7f, Frame.Wood)
                .Pic(Left, 0, 3.5f, "evolution", 1.0f, Frame.Bare).Pic(Right, 0, 3.5f, "map", 1.2f, Frame.Bare)
                .Stand(PM.QCactus, 8.35f, 7.4f, 210).Stand(PM.QFeeder, 2.62f, 7.7f, 180);
            hatchery.Pic(Front, -7.7f, 1.62f, "anatomy", 0.55f, Frame.Black).Pic(Front, -6.3f, 1.65f, "family", 0.46f, Frame.Wood)
                .Pic(Front, -4.9f, 1.65f, "goldies", 0.46f, Frame.Wood);
            feed.Pic(Front, -0.9f, 1.65f, "bay", 0.85f, Frame.Poster).Pic(Front, 0.5f, 1.62f, "cycle", 0.5f, Frame.Black)
                .Pic(Right, -9.4f, 1.62f, "lost", 0.4f, Frame.Tape);
            office.Pic(Right, -10.2f, 1.72f, "pond", 0.55f, Frame.Wood).Pic(Front, 4.5f, 1.65f, "splash", 0.85f, Frame.Poster)
                .On(Front, 5.75f, 1.62f, PM.QCork).On(Right, -11.35f, 2.2f, PM.QFishClock, 0.7f);
        }

        static void DressOcean(Dresser d, Dresser pumps, Dresser sick, Dresser divers)
        {
            d.Pic(Front, -3.35f, 2.3f, "bay", 1.6f, Frame.Poster).Pic(Front, -5.35f, 2.4f, "fishchart", 1.8f, Frame.Poster)
                .Pic(Front, -7.75f, 2.3f, "whale", 1.55f, Frame.White).Pic(Front, 3.35f, 2.3f, "dive", 1.6f, Frame.Poster)
                .Pic(Front, 5.95f, 2.4f, "evolution", 1.05f, Frame.Black).Pic(Front, 8.55f, 2.3f, "harbour", 1.6f, Frame.Poster)
                .On(Left, -1.6f, 2.1f, PM.QPorthole, 1.5f).On(Left, 0.2f, 2.1f, PM.QPorthole, 1.5f)
                .Pic(Left, 2.4f, 2.2f, "anatomy", 1.0f, Frame.Black).On(Left, 4.7f, 2.15f, PM.QLifeRing, 1.4f)
                .Pic(Right, -1.0f, 2.2f, "wave", 1.2f, Frame.White).Pic(Right, 1.6f, 2.2f, "map", 1.1f, Frame.Wood)
                .On(Right, 4.0f, 2.15f, PM.QLifeRing, 1.4f).Ceil(PM.QWhale, 0, 2.6f, 90, 1.8f).Stand(PM.QCutout, -8.55f, 6.2f, 145)
                .Stand(PM.QAnchor, 8.85f, 6.85f, 225, 1.3f).Stand(PM.QBubble, -2.25f, 7.55f, 0).Stand(PM.QBubble, 2.25f, 7.55f, 0);
            pumps.Pic(Front, -6.95f, 1.65f, "blueprint", 0.6f, Frame.Black).Pic(Front, -5.55f, 1.65f, "cycle", 0.6f, Frame.Black);
            sick.Pic(Left, -10.6f, 1.7f, "teamwork", 0.55f, Frame.Black).Pic(Front, -1.2f, 1.7f, "eyechart", 0.7f, Frame.Bare)
                .Pic(Front, 0.1f, 1.7f, "landchart", 0.95f, Frame.Poster).Pic(Front, 1.3f, 1.7f, "anemones", 0.65f, Frame.White);
            divers.Pic(Right, -10.9f, 1.72f, "surf", 1.1f, Frame.Poster).On(Front, 6.75f, 1.7f, PM.QHooks)
                .Pic(Front, 5.1f, 1.7f, "storm", 0.6f, Frame.Wood);
        }

        static void DressLight(Dresser d, Dresser galley, Dresser stairs, Dresser cabin)
        {
            d.Pic(Front, -2.75f, 1.74f, "storm", 0.66f, Frame.Wood).On(Front, -1.35f, 1.7f, PM.QLifeRing)
                .Pic(Front, 1.35f, 1.7f, "keeper", 0.75f, Frame.Wood).Pic(Front, 2.7f, 1.7f, "map", 0.65f, Frame.Wood)
                .On(Left, -2.35f, 1.85f, PM.QNet).On(Left, 2.3f, 1.75f, PM.QOars).Pic(Right, -2.5f, 1.7f, "starry", 0.65f, Frame.Wood)
                .On(Right, -1.3f, 2.25f, PM.QPorthole).On(Right, 0.35f, 1.7f, PM.QBooks).Pic(Right, 2.0f, 1.7f, "vincent", 0.65f,
                    Frame.Wood)
                .Pic(Back, -1.5f, 2.08f, "admiral", 0.6f, Frame.Gilt).On(Back, 1.6f, 1.75f, PM.QTrinkets)
                .Ceil(PM.QShip, -1.6f, 2.3f, 90).Stand(PM.QAnchor, 3.35f, 3.4f, 225).Stand(PM.QHelmet, -3.5f, 3.45f, 135);
            galley.Pic(Right, -5.5f, 1.68f, "stilllife", 0.38f, Frame.Wood).On(Front, -1.8f, 1.85f, PM.QCuckoo);
            stairs.Pic(Left, -5.5f, 1.68f, "whale", 0.5f, Frame.Black);
            cabin.Pic(Back, 2.36f, 1.8f, "pearl", 0.66f, Frame.Gilt).Pic(Right, -5.3f, 1.66f, "lilies", 0.44f, Frame.Wood);
        }

        static void DressSplash(Dresser d, Dresser lockers, Dresser showers, Dresser snacks, Dresser aid)
        {
            d.Pic(Front, -3.5f, 2.6f, "splash", 1.9f, Frame.Poster).Pic(Front, -5.6f, 2.6f, "surf", 1.9f, Frame.Poster)
                .Pic(Front, -7.7f, 2.6f, "dive", 1.9f, Frame.Poster).On(Front, -10.2f, 2.8f, PM.QNeonWave, 2f)
                .Pic(Front, 3.5f, 2.6f, "bay", 1.9f, Frame.Poster).Pic(Front, 5.6f, 2.6f, "harbour", 1.9f, Frame.Poster)
                .Pic(Front, 7.95f, 2.6f, "popart", 1.7f, Frame.White).On(Front, 10.4f, 2.8f, PM.QNeonFish, 2f)
                .Pic(Left, -0.5f, 2.6f, "wave", 1.8f, Frame.White).On(Left, 2.2f, 2.4f, PM.QLifeRing, 1.6f)
                .Pic(Right, -0.5f, 2.6f, "whale", 1.8f, Frame.White).On(Right, 2.2f, 2.4f, PM.QLifeRing, 1.6f)
                .Pic(Right, 4.6f, 2.6f, "evolution", 1.1f, Frame.Black).Stand(PM.QSurf, -11.72f, 4.2f, 90).Stand(PM.QSurf, -11.72f, 5.1f,
                    90)
                .Stand(PM.QSurf, -11.72f, 6.0f, 90).Stand(PM.QCutout, 10.2f, 8.2f, 215, 1.15f).Stand(PM.QPuffbag, -10.6f, 8.6f, 140, 1.2f)
                .Stand(PM.QPuffbag, -8.9f, 9.1f, 170, 1.2f).Stand(PM.QFlamingo, -2.75f, 9.4f, 160).Stand(PM.QFlamingo, 2.75f, 9.4f, 200)
                .Ceil(PM.QMirrorBall, 0, 2.5f, 0, 2.2f);
            lockers.Pic(Back, -7.52f, 1.85f, "metal", 1.05f, Frame.Poster).Pic(Front, -8.6f, 1.68f, "fins", 0.75f, Frame.Bare)
                .On(Front, -7.35f, 1.65f, PM.QHooks);
            showers.Pic(Front, -4.1f, 1.68f, "lilies", 0.6f, Frame.White).Pic(Front, -2.6f, 1.65f, "teamwork", 0.5f, Frame.White)
                .Pic(Front, -1.35f, 1.65f, "frogking", 0.5f, Frame.White);
            snacks.Pic(Front, 1.1f, 1.68f, "jazz", 0.9f, Frame.Poster).Pic(Front, 2.4f, 1.68f, "menu", 0.85f, Frame.Poster)
                .On(Front, 3.9f, 1.8f, PM.QNeonFish).Stand(PM.QArcade, 5.94f, -12.75f, -90);
            aid.Pic(Right, -13.6f, 1.75f, "brush", 0.9f, Frame.Poster).Pic(Front, 8.1f, 1.68f, "hang", 0.9f, Frame.Poster)
                .Pic(Front, 10.9f, 1.66f, "eyechart", 0.6f, Frame.Bare);
        }

        // ------------------------------------------------------------------ zoo and park
        static void DressZoo(Dresser d)
        {
            d.Pic(Front, 2.65f, 2.5f, "zoo", 1.5f, Frame.Poster).Pic(Front, -2.7f, 2.5f, "lion", 1.4f, Frame.Gilt)
                .Pic(Left, -1.6f, 2.3f, "landchart", 1.5f, Frame.Poster).Pic(Right, 0.75f, 2.3f, "fishchart", 1.5f, Frame.Poster)
                .Pic(Front, 8.6f, 2.5f, "frogking", 1.1f, Frame.Gilt).Pic(Right, -7.7f, 1.75f, "eotm", 0.46f, Frame.Wood)
                .Pic(Back, -9.75f, 2.2f, "family", 0.44f, Frame.Wood);
        }

        static void DressPark(Transform root)
        {
            var hall = new Dresser { root = root, x0 = -26f, x1 = 26f, z0 = -38.5f, z1 = 2f, h = 17f };
            hall.Pic(Front, 19.3f, 3.4f, "dive", 3.4f, Frame.Poster).Pic(Front, -19.3f, 3.4f, "bay", 3.4f, Frame.Poster)
                .Pic(Front, 23.2f, 3.4f, "fishchart", 3.4f, Frame.Poster).Pic(Front, -23.2f, 3.4f, "landchart", 3.4f, Frame.Poster);
            var tunnel = new Dresser { root = root, x0 = -56f, x1 = -28f, z0 = -38.5f, z1 = 2f, h = 11.5f };
            tunnel.Pic(Front, -51.5f, 3.2f, "surf", 3.0f, Frame.Poster).Pic(Front, -32.5f, 3.2f, "bmovie", 3.0f, Frame.Poster);
        }
    }
}
