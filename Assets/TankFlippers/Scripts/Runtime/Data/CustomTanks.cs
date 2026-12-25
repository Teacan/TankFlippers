using UnityEngine;

namespace TF
{
    /// <summary>Custom tanks: what Glass Act can build, its price, and how a whole tank fits into one number.</summary>
    public static partial class ItemDB
    {
        // ---------------------------------------------------------------- custom tanks (Glass Act)
        /// <summary>Sizes come in 5 cm steps. The limits are only what fits through the shop and under its ceiling.</summary>
        public const float CustomStep = 0.05f, CustomBase = 0.2f;
        public const float CustomWMin = 0.3f, CustomWMax = 6.0f, CustomHMin = 0.25f, CustomHMax = 2.5f, CustomDMin = 0.25f,
            CustomDMax = 3.0f;
        public static readonly string[] FrameNames = { "Matte Black", "Oak Wood", "Chrome", "Gold Ornate", "Industrial", "Neon Sci-Fi",
            "White Modern" };
        public static readonly string[] StandNames = { "No Stand", "Wood Cabinet", "Metal Stand", "Ornate Stand", "Concrete Plinth" };
        // the packed format counts 5 cm steps from the smallest size, then frame, stand, shape and backdrop
        const uint PackW = 115, PackH = 46, PackD = 56, PackF = 7, PackS = 5, PackShapes = 8, PackB = 25;

        /// <summary>Custom tank options packed into one int (the `content` of a tank box; -1 = none). Bit 31 marks this format: a mixed
        /// number of width, height, depth (5 cm steps from the smallest size), frame, stand, shape and backdrop, 2.07 of the 2.14
        /// billion values used (a 26th backdrop or a 9th shape needs a new way). It is NEGATIVE: compare with -1, never with 0.
        /// Bit 30 marks the second format (six backdrops), values without both the first one: both still unpack.</summary>
        public static int PackSpec(float w, float h, float d, int frame, int stand, int bg, int shape, bool land = false, int viv = 0)
        {
            if (land && viv > 0)
            {
                uint S5(float v, uint n) => (uint)Mathf.Clamp(Mathf.RoundToInt((v - LandMin) / LandStep), 0, (int)n - 1);
                uint v5 = (uint)Mathf.Clamp(viv - 1, 0, (int)VivK - 1);
                v5 = v5 * LandB + (bg < BackArt.Land || bg > BackArt.SavannaPic ? 0u
                    : (uint)Mathf.Clamp(bg - BackArt.Land + 1, 0, (int)LandB - 1));
                v5 = v5 * PackS + (uint)Mathf.Clamp(stand, 0, 4);
                v5 = v5 * PackF + (uint)Mathf.Clamp(frame, 0, 6);
                v5 = v5 * LandD + S5(Mathf.Max(d, VivD), LandD);
                v5 = v5 * LandH + S5(Mathf.Max(h, VivH), LandH);
                v5 = v5 * LandW + S5(Mathf.Max(w, VivW), LandW);
                return (int)(v5 | 1u << 28);
            }
            if (land)
            {
                uint S2(float v, uint n) => (uint)Mathf.Clamp(Mathf.RoundToInt((v - LandMin) / LandStep), 0, (int)n - 1);
                uint v4 = bg < BackArt.Land || bg > BackArt.SavannaPic ? 0u : (uint)Mathf.Clamp(bg - BackArt.Land + 1, 0, (int)LandB - 1);
                v4 = v4 * PackShapes + (uint)Mathf.Clamp(shape, 0, TankShape.Count - 1);
                v4 = v4 * PackS + (uint)Mathf.Clamp(stand, 0, 4);
                v4 = v4 * PackF + (uint)Mathf.Clamp(frame, 0, 6);
                v4 = v4 * LandD + S2(d, LandD);
                v4 = v4 * LandH + S2(h, LandH);
                v4 = v4 * LandW + S2(w, LandW);
                return (int)(v4 | 1u << 29);
            }
            uint St(float v, float min, uint n) => (uint)Mathf.Clamp(Mathf.RoundToInt((v - min) / CustomStep), 0, (int)n - 1);
            uint v3 = bg >= (int)PackB ? 0u : (uint)Mathf.Max(bg, 0); // (the films and screens come as panels only)
            v3 = v3 * PackShapes + (uint)Mathf.Clamp(shape, 0, TankShape.Count - 1);
            v3 = v3 * PackS + (uint)Mathf.Clamp(stand, 0, 4);
            v3 = v3 * PackF + (uint)Mathf.Clamp(frame, 0, 6);
            v3 = v3 * PackD + St(d, CustomDMin, PackD);
            v3 = v3 * PackH + St(h, CustomHMin, PackH);
            v3 = v3 * PackW + St(w, CustomWMin, PackW);
            return unchecked((int)(v3 | 0x80000000u));
        }

        // terrariums: 10 cm steps from 30 cm, bare glass or one of the land walls (room for 47 of them). Bit 29 without bit 30 and 31 marks
        // them.
        public const float LandMin = 0.3f, LandStep = 0.1f;
        const uint LandW = 58, LandH = 23, LandD = 28, LandB = 48;
        public static bool IsLandSpec(int packed) => packed > 0 && (packed & 1 << 30) == 0 && (packed & 1 << 29) != 0;
        /// <summary>Vivariums (fifth format): like a terrarium, straight panes only, with one of the four shores (VivShape) in place of the
        /// shape. Bit 28 without the three above it.</summary>
        public static bool IsVivSpec(int packed) => packed > 0 && packed >> 28 == 1;
        public const float VivW = 0.6f, VivH = 0.4f, VivD = 0.4f;
        const uint VivK = 4;

        public static int VivOf(int packed) =>
            IsVivSpec(packed) ? 1 + (int)((uint)(packed & 0xfffffff) / (LandW * LandH * LandD * PackF * PackS * LandB) % VivK)
                : 0;

        public static void UnpackSpec(int packed, out float w, out float h, out float d, out int frame, out int stand, out int bg,
            out int shape)
        {
            if (packed < 0)
            {
                uint v3 = unchecked((uint)packed) & 0x7fffffffu;
                uint Next(uint n)
                {
                    uint r = v3 % n;
                    v3 /= n;
                    return r;
                }
                w = CustomWMin + Next(PackW) * CustomStep;
                h = CustomHMin + Next(PackH) * CustomStep;
                d = CustomDMin + Next(PackD) * CustomStep;
                frame = (int)Next(PackF);
                stand = (int)Next(PackS);
                shape = Mathf.Min((int)Next(PackShapes), TankShape.Count - 1);
                bg = Mathf.Min((int)v3, BackArt.Count - 1);
            }
            else if (IsVivSpec(packed))
            {
                uint v5 = (uint)packed & 0xfffffffu;
                uint Nv(uint n)
                {
                    uint r = v5 % n;
                    v5 /= n;
                    return r;
                }
                w = LandMin + Nv(LandW) * LandStep;
                h = LandMin + Nv(LandH) * LandStep;
                d = LandMin + Nv(LandD) * LandStep;
                frame = (int)Nv(PackF);
                stand = (int)Nv(PackS);
                shape = 0;
                int wl = (int)Nv(LandB);
                bg = wl == 0 ? 0 : Mathf.Min(BackArt.Land - 1 + wl, BackArt.Count - 1);
            }
            else if (IsLandSpec(packed))
            {
                uint v4 = (uint)packed & 0x1fffffffu;
                uint Nx(uint n)
                {
                    uint r = v4 % n;
                    v4 /= n;
                    return r;
                }
                w = LandMin + Nx(LandW) * LandStep;
                h = LandMin + Nx(LandH) * LandStep;
                d = LandMin + Nx(LandD) * LandStep;
                frame = (int)Nx(PackF);
                stand = (int)Nx(PackS);
                shape = Mathf.Min((int)Nx(PackShapes), TankShape.Count - 1);
                bg = v4 == 0 ? 0 : Mathf.Min(BackArt.Land - 1 + (int)v4, BackArt.Count - 1);
            }
            else if ((packed & 1 << 30) != 0)
            {
                w = CustomBase + (packed & 127) * CustomStep;
                h = CustomBase + (packed >> 7 & 63) * CustomStep;
                d = CustomBase + (packed >> 13 & 63) * CustomStep;
                frame = Mathf.Clamp(packed >> 19 & 7, 0, 6);
                int sb = Mathf.Clamp(packed >> 22 & 31, 0, 29);
                stand = sb / 6;
                bg = sb % 6;
                shape = Mathf.Clamp(packed >> 27 & 7, 0, TankShape.Count - 1);
            }
            else
            {
                // first format (2026-12-17 morning): 10 cm / 5 cm steps from 60 x 40 x 35 cm
                w = 0.6f + Mathf.Clamp(packed & 31, 0, 18) * 0.1f;
                h = 0.4f + Mathf.Clamp(packed >> 5 & 15, 0, 10) * 0.05f;
                d = 0.35f + Mathf.Clamp(packed >> 9 & 15, 0, 9) * 0.05f;
                frame = Mathf.Clamp(packed >> 13 & 7, 0, 6);
                stand = Mathf.Clamp(packed >> 16 & 7, 0, 4);
                bg = Mathf.Clamp(packed >> 19 & 7, 0, 5);
                shape = 0;
            }
            w = Mathf.Clamp(w, CustomWMin, CustomWMax);
            h = Mathf.Clamp(h, CustomHMin, CustomHMax);
            d = Mathf.Clamp(d, CustomDMin, CustomDMax);
        }

        public static TankSpec CustomSpec(int packed, int seed)
        {
            UnpackSpec(packed, out float w, out float h, out float d, out int frame, out int stand, out int bg, out int shape);
            var s = new TankSpec { seed = seed };
            s.size = new Vector3(w, h, d);
            s.frame = frame;
            s.stand = stand;
            s.background = bg;
            s.shape = shape;
            float sh = stand == 0 ? 0f : stand == 4 ? 0.5f : stand == 3 ? 0.62f : 0.72f;
            // tall tanks get a lower stand: the shop ceiling is 3.4 m
            s.standHeight = stand == 0 ? 0f : Mathf.Clamp(3.25f - h - 0.06f, 0.25f, sh);
            s.water = Water.Fresh;
            s.substrate = 0;
            if (IsLandSpec(packed) || IsVivSpec(packed))
            {
                s.water = Water.Land;
                s.substrate = TerraSets.FloorFor(bg);
                s.viv = VivOf(packed);
            }
            return s;
        }

        /// <summary>The spec of whatever a tank box holds (a stock tank or a custom build).</summary>
        public static TankSpec BoxSpec(int item, int content, int seed) => item == CustomTank ? CustomSpec(content, seed)
            : TankSpecFor(content, seed);

        public static float Litres(TankSpec s) => TankShape.Litres(s.shape, s.size);

        public static int CustomPrice(int packed)
        {
            var s = CustomSpec(packed, 1);
            float l = Litres(s);
            float p = 60f + Mathf.Min(l, 1000f) * 0.75f + Mathf.Max(0f, l - 1000f) * 0.4f;
            float[] fm = { 1f, 1.1f, 1.2f, 1.6f, 1.1f, 1.3f, 1.1f };
            int[] sp = { 0, 40, 30, 140, 90 };
            var ext = TankShape.Extents(s.shape, s.size);
            float standScale = Mathf.Max(1f, ext.x * ext.y * 4f / 0.5f);  // big footprints need big stands
            p = p * fm[s.frame] * TankShape.PriceMul[s.shape] + sp[s.stand] * Mathf.Sqrt(standScale) + BackArt.Get(s.background).price;
            if (s.viv > 0) p = p * 1.25f + 60f; // (a waterproof floor and a shore)
            return Mathf.Max(50, Mathf.RoundToInt(p / 5f) * 5);
        }

        /// <summary>Seconds Glass Act needs to build it.</summary>
        public static float CustomBuildTime(int packed) => Mathf.Clamp(30f + Litres(CustomSpec(packed, 1)) / 40f, 30f, 150f);

        public static string CustomName(int packed)
        {
            var s = CustomSpec(packed, 1);
            string shape = s.shape == 0 ? "" : TankShape.Names[s.shape] + " ";
            return Mathf.RoundToInt(s.size.x * 100) + "x" + Mathf.RoundToInt(s.size.y * 100) + "x" + Mathf.RoundToInt(s.size.z * 100)
                + " cm " + shape + FrameNames[s.frame]
                + (s.viv > 0 ? " vivarium" : s.water == Water.Land ? " terrarium" : " tank");
        }

        public static bool IsJunk(int id) => id == Boot || id == Can || id == Sock || id == Droppings || id == ShedSkin || id == Dustpan;

        public static TankSpec TankSpecFor(int item, int seed)
        {
            var s = new TankSpec { seed = seed };
            if (item == TankNano)
            {
                s.size = new Vector3(0.6f, 0.45f, 0.4f);
                s.frame = 6;
                s.stand = 2;
                s.standHeight = 0.8f;
                s.substrate = 1;
                s.background = 1;
            }
            else if (item == TankBig)
            {
                s.size = new Vector3(1.8f, 0.7f, 0.6f);
                s.frame = 2;
                s.stand = 1;
                s.standHeight = 0.6f;
                s.substrate = 0;
                s.background = 2;
            }
            else if (item == TankTerra)
            {
                s.size = new Vector3(0.6f, 0.45f, 0.45f);
                s.frame = 0;
                s.stand = 2;
                s.standHeight = 0.8f;
                s.substrate = FloorArt.Coco;
                s.background = BackArt.Cork;
                s.water = Water.Land;
            }
            else if (item == TankDesert)
            {
                s.size = new Vector3(1.2f, 0.5f, 0.55f);
                s.frame = 1;
                s.stand = 1;
                s.standHeight = 0.7f;
                s.substrate = FloorArt.Desert;
                s.background = BackArt.Ledges;
                s.water = Water.Land;
            }
            else if (item == TankRain)
            {
                s.size = new Vector3(0.7f, 1.0f, 0.55f);
                s.frame = 0;
                s.stand = 1;
                s.standHeight = 0.6f;
                s.substrate = FloorArt.Forest;
                s.background = BackArt.JungleWall;
                s.water = Water.Land;
            }
            else if (item == TankPalace)
            {
                s.size = new Vector3(1.8f, 0.95f, 0.7f);
                s.frame = 1;
                s.stand = 1;
                s.standHeight = 0.55f;
                s.substrate = FloorArt.Sphagnum;
                s.background = BackArt.LostCity;
                s.water = Water.Land;
            }
            else if (item == TankBrook)
            {
                s.size = new Vector3(0.9f, 0.6f, 0.5f);
                s.frame = 0;
                s.stand = 1;
                s.standHeight = 0.7f;
                s.substrate = FloorArt.Forest;
                s.background = BackArt.TreeFern;
                s.water = Water.Land;
                s.viv = VivShape.Front;
            }
            else if (item == TankSwamp)
            {
                s.size = new Vector3(1.2f, 0.65f, 0.55f);
                s.frame = 1;
                s.stand = 1;
                s.standHeight = 0.68f;
                s.substrate = FloorArt.Mud;
                s.background = BackArt.Fig;
                s.water = Water.Land;
                s.viv = VivShape.Side;
                s.brack = true;
            }
            else if (item == TankShores)
            {
                s.size = new Vector3(2.0f, 1.0f, 0.75f);
                s.frame = 0;
                s.stand = 1;
                s.standHeight = 0.5f;
                s.substrate = FloorArt.Forest;
                s.background = BackArt.JungleWall;
                s.water = Water.Land;
                s.viv = VivShape.Valley;
            }
            else if (item == TankReef)
            {
                s.size = new Vector3(2.0f, 0.8f, 0.7f);
                s.frame = 5;
                s.stand = 3;
                s.standHeight = 0.55f;
                s.substrate = 4;
                s.background = 3;
                s.water = Water.Salt;
            }
            else
            {
                s.size = new Vector3(1.1f, 0.55f, 0.45f);
                s.frame = 0;
                s.stand = 1;
                s.standHeight = 0.72f;
                s.substrate = 0;
                s.background = 1;
            }
            return s;
        }
    }
}
