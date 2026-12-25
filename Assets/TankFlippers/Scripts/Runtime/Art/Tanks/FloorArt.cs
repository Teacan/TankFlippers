using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>One tank floor of the catalogue.</summary>
    public class FloorDef
    {
        public string name, desc;
        public int price, level;
        /// <summary>Packed as a sack (0), a rolled-up mat (1) or a crate (2).</summary>
        public int pack;
        /// <summary>The bed under everything: coarse = a bed of stones of radius `pr` (`density` 0 = just the shadow), otherwise fine
        /// sand or soil with a little grit. `cols` = the stones' colours, the common ones first.</summary>
        public bool coarse;
        public float pr, density;
        public Color32[] cols;
        /// <summary>The three colours of the bag and the dust.</summary>
        public Color a, b, c;
        /// <summary>Made in Blender for terrariums: the repeating relief in Resources/Terra. Null = an aquarium's.</summary>
        public string tile;
        /// <summary>Clay balls for drainage show through the glass under this one (rainforest floors are built in layers).</summary>
        public bool wet;
        /// <summary>A real texture (one of NatArt.Solids), how bright and how many repeats per metre. Null = drawn like everything
        /// else.</summary>
        public string nat;
        public float natTint = 1f, natK = 5f;

        public FloorDef Nat(string t, float tint, float k)
        {
            nat = t;
            natTint = tint;
            natK = k;
            return this;
        }

        public FloorDef Tile(string t, bool wet = false)
        {
            tile = t;
            this.wet = wet;
            return this;
        }

        public FloorDef(string n, int price, int level, int pack, bool coarse, float pr, float density, string cols, string d)
        {
            name = n;
            this.price = price;
            this.level = level;
            this.pack = pack;
            this.coarse = coarse;
            this.pr = pr;
            this.density = density;
            desc = d;
            var h = cols.Split(' ');
            this.cols = new Color32[h.Length];
            for (int i = 0; i < h.Length; i++) this.cols[i] = Mats.C32(h[i]);
            a = this.cols[0];
            b = this.cols[1 % h.Length];
            c = this.cols[2 % h.Length];
        }
    }

    /// <summary>What covers the bottom of a tank (TankSpec.substrate): gravels and sands (TankView lays their stones), and on top of
    /// that moss, grass, leaves, shells, tiles ... See docs/BACKDROPS.md. Saved by position: new ones go at the END (63 at most).</summary>
    public static class FloorArt
    {
        public const int Mix = 0, Sand = 1, Black = 2, Neon = 3, White = 4, Soil = 5, Coral = 6, Cobbles = 7, RedSand = 8, Lava = 9, Litter = 10, Moss = 11, Grass = 12,
            Clover = 13, Shells = 14, Slate = 15, Bark = 16, Marbles = 17, Seagrass = 18, Tiles = 19, Zen = 20, Glacier = 21, Gold = 22,
            Planks = 23,
            // terrariums only (from `Land` on)
            Land = 24, Coco = 24, Desert = 25, Sphagnum = 26, Forest = 27, CorkChips = 28, Mud = 29, Beech = 30, Carpet = 31, Paper = 32,
            Leca = 33,
            // aquascapes: real textures (TF_Natural)
            AquaSand = 34, GardenSand = 35, AquaSoil = 36, Brook = 37, BlackEarth = 38;
        /// <summary>Is it a terrarium's floor?</summary>
        public static bool IsLand(int i) => i >= Land && i <= Leca || i == BlackEarth;

        public static readonly FloorDef[] All =
        {
            new FloorDef("River Gravel", 12, 0, 0, true, 0.0105f, 1f, "b3905f 96754e cdb68c 79624a a59680 ddd0b6 8a5233 6c6963", "Pebbles in every shade of brown. The one everybody starts with."),
            new FloorDef("Fine Sand", 12, 0, 0, false, 0.0048f, 0.2f, "f0dfb4 e2cd98 d6bd86 f8eccb c9a96e", "Soft and golden. Gets everywhere. Everywhere."),
            new FloorDef("Black Gravel", 15, 0, 0, true, 0.0105f, 1f, "2c2d33 232428 3a3b43 4b4d57 1b1b1f 5e606b", "Makes any fish look expensive."),
            new FloorDef("Neon Gravel", 15, 0, 0, true, 0.0105f, 1f, "ff4fa0 40d0ff b0ff40 ffb52e a86bff ff6f5c", "Straight from 1994."),
            new FloorDef("White Sand", 18, 0, 0, false, 0.0048f, 0.2f, "f7f6f0 e9e7de ffffff dcd9cd efe6d8", "Coral sand, blindingly white."),
            new FloorDef("Plant Soil", 18, 0, 0, false, 0.0048f, 0.34f, "4c3a29 3b2a1b 5d4933 6f573c 2f2116", "Dark, rich and full of whatever plants like."),
            new FloorDef("Crushed Coral", 24, 1, 0, true, 0.0078f, 1f, "fff4e6 f6dcc8 f4b8b0 ffffff eec8a0 e89a9a", "Broken bits of an old reef: sticks, stars and little shells."),
            new FloorDef("River Cobbles", 28, 1, 0, true, 0.0105f, 1f, "9a9284 7e786c b4ab98 6a655e", "Big round stones, polished by a river that had the time."),
            new FloorDef("Red Canyon Sand", 24, 2, 0, false, 0.0052f, 0.1f, "d0622c b84c20 de7436 96381c f0a060", "Laterite red, blown into ripples."),
            new FloorDef("Lava Grit", 34, 5, 0, true, 0.0095f, 1f, "3a343e 27232a 4c444e 5e3a34 1c1a20", "Black pumice with a few bits that never cooled down."),
            new FloorDef("Leaf Litter", 26, 2, 0, false, 0.005f, 0.2f, "5a3e26 46301c 6e4e30 7e5c38", "Autumn on the bottom of a jungle stream: leaves, twigs and seed pods."),
            new FloorDef("Moss Carpet", 38, 3, 1, false, 0.005f, 0.15f, "2c4a1e 223a18 3a5a26", "Cushion next to cushion. Snails pay rent for this."),
            new FloorDef("Grass Carpet", 38, 3, 1, false, 0.005f, 0.1f, "2c4a1c 24401a 3a5a22", "A lawn. Under water. No, you may not mow it."),
            new FloorDef("Clover Carpet", 42, 4, 1, false, 0.005f, 0.06f, "24421c 1c3618 2f5222", "Three leaves each. One of them has four."),
            new FloorDef("Shell Bed", 36, 3, 0, false, 0.005f, 0.24f, "f2e0bc e2cca0 fbeed2 d2b88a", "Empty snail shells on sand. Somebody is going to move in."),
            new FloorDef("Slate Chips", 30, 2, 0, true, 0.0105f, 0f, "3a4656 2a3442 4c5a6c", "Flat, sharp-looking and very grown-up."),
            new FloorDef("Bark and Twigs", 26, 1, 0, true, 0.0105f, 0f, "4a3020 36220f 5e4028", "The forest floor, minus the ticks."),
            new FloorDef("Glass Marbles", 45, 4, 0, true, 0.0105f, 0f, "3a4a6a 2c3a56 4c5e84", "Breeders use them to keep eggs safe. We just like them."),
            new FloorDef("Seagrass Meadow", 48, 5, 1, false, 0.0048f, 0.2f, "f4ead0 e6d8b4 fff8e4 d6c69c", "Long ribbons on white sand. Looks like it is waving at you."),
            new FloorDef("Temple Tiles", 60, 6, 2, false, 0.005f, 0.2f, "c8b48a b09a70 dccaa2", "Somebody's palace floor, with a fish in the middle."),
            new FloorDef("Raked Zen Sand", 40, 4, 0, false, 0.0046f, 0.05f, "ece6d8 dcd4c2 f8f4ea", "Combed into rings round three quiet stones. Breathe."),
            new FloorDef("Glacier Gravel", 44, 5, 0, true, 0.0115f, 1f, "cfeaf6 a8d6ee f2fbff 8cc0e2 dcdff2", "Clear blue pebbles and shards of ice that will not melt."),
            new FloorDef("Pirate Gold", 95, 7, 0, false, 0.005f, 0.24f, "e8b850 cc922c f6d078 b07820", "Coins, gems and one crown. All of it chocolate, legally speaking."),
            new FloorDef("Ship Deck", 52, 5, 2, false, 0.005f, 0.2f, "d8c090 c4a874 ecd8ac", "Old planks with sand blowing over them. Mind the hole."),
            new FloorDef("Coconut Fibre", 10, 0, 0, false, 0.004f, 0f, "6a4426 53341c 86603a", "Ground coconut husk. Keeps moisture, smells of holidays, gets everywhere.").Tile("TFCoco"),
            new FloorDef("Desert Mix", 12, 0, 0, false, 0.004f, 0f, "d29a5c b87a40 e8bd84", "Sand and clay, baked hard with a few cracks. Dig here.").Tile("TFDesert"),
            new FloorDef("Sphagnum Moss", 22, 2, 1, false, 0.004f, 0f, "7a9a3c 5c7a2a a2b858", "A soft, wet green mattress. Frogs file it under 'luxury'.").Tile("TFSphagnum", true),
            new FloorDef("Forest Floor", 24, 2, 0, false, 0.004f, 0f, "5a3c24 3c2818 8a5a30", "Soil, leaves, twigs and a cleaning crew of springtails. It cleans itself. Well, half.").Tile("TFForest",
                true),
            new FloorDef("Cork Chips", 14, 0, 0, false, 0.004f, 0f, "b07c50 8a5c38 d0a478", "Coarse bark chips. Snakes swim through them, sort of.").Tile("TFCork"),
            new FloorDef("Jungle Mud", 18, 2, 0, false, 0.004f, 0f, "4e3a2a 382818 6e5238", "Squelches. Comes with footprints already in it.").Tile("TFMud", true),
            new FloorDef("Beech Chips", 12, 0, 0, false, 0.004f, 0f, "dcb888 c49a68 f0d8b0", "Pale, dry and tidy. The floor of people who iron their socks.").Tile("TFBeech"),
            new FloorDef("Terrarium Carpet", 16, 1, 1, false, 0.004f, 0f, "4a8a4a 38703a 6aa85e", "Green, flat, washable. Your lizard's idea of golf.").Tile("TFCarpet"),
            new FloorDef("Paper Towels", 4, 0, 1, false, 0.004f, 0f, "f0ede4 d8d4c8 ffffff", "For quarantine and for people who gave up. Printed with little geckos.").Tile("TFPaper"),
            new FloorDef("Clay Balls", 16, 1, 0, false, 0.004f, 0f, "b06a44 8a4c2e cc8a62", "Drainage you can see. Rolls under the sofa, lives there now.").Tile("TFLeca"),
            new FloorDef("Aquascape Sand", 32, 2, 0, false, 0.0048f, 0f, "efe3cc dccdb0 fbf3e2", "Pale, fine and expensive. The sand in all the photos.").Nat("sand", 1.42f, 5f),
            new FloorDef("Garden Sand", 40, 3, 0, false, 0.0048f, 0f, "e6d6b8 cfbd9a f6ead2", "Raked in long, calm lines. Fish ruin it, you rake it again. That is the point.").Nat("sand", 1.25f, 5f),
            new FloorDef("Aqua Soil", 34, 2, 0, false, 0.0048f, 0f, "4a3426 382618 5e4634", "Dark brown grains full of plant food. Smells like success and swamp.").Nat("soil", 1.25f, 5f),
            new FloorDef("Brook Gravel", 28, 1, 0, false, 0.0048f, 0f, "b48a54 8e6a3c d6ae74", "Honey-coloured gravel straight out of a forest stream.").Nat("gravel", 1.25f, 4f),
            new FloorDef("Black Earth", 26, 2, 0, false, 0.004f, 0f, "3a2a20 281c14 4e3a2c", "Rich, dark and crumbly. Everything grows in it, including rumours.").Nat("soil", 0.95f, 4.4f),
        };
        public static int Count => All.Length;
        public static FloorDef Get(int i) => i >= 0 && i < All.Length ? All[i] : All[0];

        /// <summary>Does this floor suit fresh / salt water? (moss, soil and leaves don't grow in the sea, coral and seagrass only
        /// there)</summary>
        public static bool Fits(int i, Water w) => w == Water.Land || IsLand(i) ? w == Water.Land && IsLand(i)
            : w == Water.Salt ? !(i == Soil || i == AquaSoil || i == Brook || i == Litter || i == Moss || i == Grass || i == Clover || i == Bark)
            : !(i == Coral || i == Seagrass);

        static Color32 C(string h) => Mats.C32(h);
        static Color32 Sh(Color32 c, float k) => Flora.Shade(c, k);

        /// <summary>Everything a floor is dressed with; `leaf` sways.</summary>
        public sealed class Bed
        {
            public MB solid, leaf;
            public Func<float, float, float> hf;
            public float y0, sx, sz;
            /// <summary>Behind bent glass: `shape` = the outline and sx, sz the box round it (null = the tank is a box); `core` = the inner
            /// box, where the one big thing of a floor belongs.</summary>
            public BedShape shape;
            public Vector2 core;
            /// <summary>Square metres of floor.</summary>
            public float Area => sx * sz * (shape != null ? shape.fill : 1f);
            /// <summary>How far it is to the nearest glass.</summary>
            public float Room(float x, float z) => shape != null ? shape.Room(x, z)
                : Mathf.Min(sx * 0.5f - Mathf.Abs(x), sz * 0.5f - Mathf.Abs(z));
            public System.Random r;
            /// <summary>Feature size: 1 in a normal tank.</summary>
            public float q;
            public float swayAmp;
            public float R() => (float)r.NextDouble();
            public float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            public Vector3 At(float x, float z, float lift = 0) => new Vector3(x, y0 + hf(x, z) + lift, z);

            public Vector3 Nrm(float x, float z)
            {
                const float e = 0.012f;
                return new Vector3(hf(x - e, z) - hf(x + e, z), 2 * e, hf(x, z - e) - hf(x, z + e)).normalized;
            }

            /// <summary>One piece = one spot of dirt: everything added since the marks looks at the point it stands on.</summary>
            public void Own(int s0, int l0, float x, float z)
            {
                var uv = new Vector2(x, z);
                for (int i = s0; i < solid.VertCount; i++) solid.UV[i] = uv;
                for (int i = l0; i < leaf.VertCount; i++) leaf.UV[i] = uv;
            }

            /// <summary>A jittered grid of pieces `cell` apart, `margin` off the glass. Never more than `max`: in a big tank they get
            /// bigger instead (`k` tells how much).</summary>
            public void Scatter(float cell, float prob, float margin, int max, Action<float, float, float> put)
            {
                cell *= q;
                float k = 1f, n = Area / (cell * cell) * prob;
                if (n > max) { k = Mathf.Sqrt(n / max); cell *= k; }
                margin *= q * k;
                int gx = Mathf.Max(1, Mathf.RoundToInt((sx - margin * 2f) / cell)), gz = Mathf.Max(1, Mathf.RoundToInt((sz - margin * 2f) / cell));
                float cx = (sx - margin * 2f) / gx, cz = (sz - margin * 2f) / gz;
                for (int j = 0; j < gz; j++)
                    for (int i = 0; i < gx; i++)
                    {
                        float x = -sx * 0.5f + margin + (i + 0.5f + (j & 1) * 0.25f + R(-0.4f, 0.4f)) * cx, z = -sz * 0.5f + margin + (j + 0.5f + R(-0.42f, 0.42f)) * cz;
                        if (R() > prob) continue;
                        x = Mathf.Clamp(x, -sx * 0.5f + margin, sx * 0.5f - margin);
                        z = Mathf.Clamp(z, -sz * 0.5f + margin, sz * 0.5f - margin);
                        if (shape != null && !shape.Keep(ref x, ref z, margin)) continue;
                        int s0 = solid.VertCount, l0 = leaf.VertCount;
                        put(x, z, k * q);
                        Own(s0, l0, x, z);
                    }
            }
        }

        /// <summary>A floor with a real texture: its material (the mesh's colours only tint it, see NatTint).</summary>
        public static Material NatMat(int type) { var d = Get(type); return NatArt.Solid(d.nat, d.natK, 1.12f, 0.45f); }

        /// <summary>Colour of a bed point: half grey = the texture as it is; soft drifts of lighter and darker.</summary>
        public static Color32 NatTint(FloorDef d, float x, float z, int seed)
        {
            float n = Tex.Fbm(x * 7f + 7f, z * 7f + 3f, seed + 5, 3), k = 127f * d.natTint * (0.86f + 0.3f * n);
            byte v = (byte)Mathf.Clamp(k, 0f, 255f);
            return new Color32(v, v, v, 255);
        }

        /// <summary>A flat piece of it (shop pictures), drawn with NatMat.</summary>
        public static Mesh NatSample(int type, float sx, float sz)
        {
            var d = Get(type);
            var rel = Relief(type, sx, sz, 5, 0.7f, out float st);
            var mb = new MB { keepFlush = true };
            mb.Grid(Vector3.zero, new Vector2(sx, sz), rel != null ? 60 : 24, rel != null ? 60
                : 20, new Color32(128, 128, 128, 255), (x, z) => (rel != null ? rel(x, z) : 0) + 0.004f * Mathf.Sin(x * 31f + type) * Mathf.Cos(z * 27f), (x, z) => NatTint(d, x, z, 5));
            return mb.ToMesh("natsample" + type);
        }

        /// <summary>A slab of floor for the models you buy (tray, sack window, crate, mat): `sx` by `sz`, its top round y = 0. Leaves are
        /// in it too, so it is one solid mesh.</summary>
        public static Mesh Sample(int type, float sx, float sz)
        {
            type = Mathf.Clamp(type, 0, Count - 1);
            if (All[type].tile != null) return TerraFloor.Sample(type, sx, sz);
            string key = type + "_" + Mathf.RoundToInt(sx * 1000) + "_" + Mathf.RoundToInt(sz * 1000);
            if (samples.TryGetValue(key, out var done) && done != null) return done;
            var def = Get(type);
            var mb = new MB { keepFlush = true };
            var r = new System.Random(type * 7 + 11);
            float R() => (float)r.NextDouble();
            var cols = def.cols;
            const float q = 0.7f;
            var relief = Relief(type, sx, sz, 5, q, out float gs);
            Color32 deep = Color32.Lerp(cols[1], new Color32(24, 20, 22, 255), type == Neon ? 0.72f : 0.55f);
            float Hf(float x, float z) => (def.coarse ? -0.004f : 0f) + (relief != null ? relief(x, z) : 0.004f * Mathf.Sin(x * 31f + type) * Mathf.Cos(z * 27f));
            float amp = (type == Zen ? 0.0036f : 0.0058f) * q;
            mb.Grid(Vector3.zero, new Vector2(sx, sz), relief != null ? Mathf.RoundToInt(sx / gs) : 16, relief != null ? Mathf.RoundToInt(sz / gs) : 12, deep, Hf, (x, z) => def.coarse ? deep
                : relief != null ? Color32.Lerp(Color32.Lerp(cols[1], cols[cols.Length - 1], 0.5f), cols[2], Mathf.Clamp01(0.5f + Hf(x, z) / amp * 0.55f))
                : Color32.Lerp(cols[1], cols[0], Mathf.Clamp01(Tex.Fbm(x * 40f, z * 40f, 3, 2) * 1.6f - 0.3f)));
            if (def.density > 0)
            {
                float pr = def.pr * (def.coarse ? 1.15f : 1f), cell = 1.62f * pr;
                int gx = Mathf.Max(1, Mathf.FloorToInt(sx / cell)), gz = Mathf.Max(1, Mathf.FloorToInt(sz / cell));
                for (int j = 0; j < gz; j++)
                    for (int i = 0; i < gx; i++)
                    {
                        if (R() > def.density) continue;
                        float a = pr * (0.72f + R() * 0.5f), x = ((i + 0.5f + (R() - 0.5f) * 0.8f) / gx - 0.5f) * (sx - pr * 2f), z = ((j + 0.5f + (R() - 0.5f) * 0.8f) / gz - 0.5f) * (sz - pr * 2f);
                        TankView.Stone(mb, new Vector3(x, Hf(x, z) + a * 0.1f, z), new Vector3(a * (1f + R() * 0.5f), a * (def.coarse ? 0.75f : 0.5f), a),
                            new Vector3(R() * 26f - 13f, R() * 360f, R() * 26f - 13f), r, Vector3.up, cols);
                    }
            }
            if (type > Soil)
            {
                var bed = new Bed { solid = mb, leaf = new MB { keepFlush = true }, hf = (x, z) => def.coarse ? Hf(x, z) : relief != null ? 0 : Hf(x, z), y0 = 0, sx = sx, sz = sz, core = new Vector2(sx, sz), q = q,
                    r = new System.Random(type * 5 + 3) };
                Dress(type, bed, 5);
                if (bed.leaf.VertCount > 0)
                {
                    var m = bed.leaf.ToMesh("l");
                    var cs = m.colors32;
                    for (int i = 0; i < cs.Length; i++) cs[i].a = 255;
                    m.colors32 = cs;
                    mb.Append(m, Matrix4x4.identity, new Color32(255, 255, 255, 255));
                }
            }
            return samples[key] = mb.ToMesh("floorsample");
        }

        static readonly Dictionary<string, Mesh> samples = new Dictionary<string, Mesh>();

        /// <summary>Extra height of the bed's own surface: ripples and rake marks (null = none). `step` = the grid it needs.</summary>
        public static Func<float, float, float> Relief(int type, float sx, float sz, int seed, float q, out float step)
        {
            step = 0.03f;
            if (type == RedSand)
            {
                step = 0.0105f * q;
                return (x, z) => 0.0058f * q * Mathf.Sin((z + 0.03f * Mathf.Sin(x * 9f + seed) + 0.018f * Mathf.Sin(x * 23f)) / (0.0088f * q)) * Mathf.SmoothStep(0.15f, 0.6f,
                    Tex.Fbm(x * 4f + 9f, z * 4f, seed + 2, 2) + 0.12f);
            }
            if (type == Zen)
            {
                step = 0.0075f * q;
                var st = ZenStones(sx, sz, seed, q);
                return (x, z) =>
                {
                    float best = 9f, r = 0;
                    foreach (var s in st)
                    {
                        float d = Mathf.Sqrt((x - s.x) * (x - s.x) + (z - s.y) * (z - s.y)) - s.z;
                        if (d < best) { best = d; r = s.z; }
                    }
                    float w = 0.0165f * q;
                    bool ring = best < 0.075f * q + r * 0.8f;
                    if (best < 0) return 0;
                    return 0.0036f * q * Mathf.Sin((ring ? best : z) / w * 6.2832f);
                };
            }
            if (type == GardenSand) // long raked lines that bend round something that isn't there
            {
                step = 0.0068f * q;
                float w = 0.0175f * q, a = seed % 7 * 0.9f;
                return (x, z) => 0.0030f * q * Mathf.Sin((z + 0.055f * q * Mathf.Sin(x / q * 5.2f + a) + 0.02f * q * Mathf.Sin(x / q * 11f + a * 2f)) / w * 6.2832f) * Mathf.SmoothStep(0.12f, 0.42f,
                    Tex.Fbm(x * 3.1f + seed, z * 3.1f + 5f, seed, 2));
            }
            return null;
        }

        static List<Vector3> ZenStones(float sx, float sz, int seed, float q)
        {
            var r = new System.Random(seed + 77);
            float f(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var o = new List<Vector3>();
            int n = Mathf.Clamp(Mathf.RoundToInt(sx / (0.38f * q)), 1, 7);
            for (int i = 0; i < n; i++) o.Add(new Vector3((i + f(0.3f, 0.7f)) / n * sx - sx * 0.5f, f(-0.24f, 0.2f) * sz, f(0.032f, 0.055f) * q));
            return o;
        }

        /// <summary>Lays the pieces of floor `type` onto the finished bed.</summary>
        public static void Dress(int type, Bed b, int seed)
        {
            var s = b.solid;
            var l = b.leaf;
            var r = b.r;
            b.swayAmp = 0.012f * b.q;
            switch (type)
            {
                case Coral: DressCoral(b, l, r); break;
                case Cobbles: DressCobbles(b, s, r); break;
                case RedSand: DressRedSand(b, s, l, r); break;
                case Lava: DressLava(b, s, r); break;
                case Litter: LeafLitter(b); break;
                case Moss: DressMoss(b, seed, s, l, r); break;
                case Grass: DressGrass(b, seed, l, r); break;
                case Clover: CloverField(b, seed); break;
                case Shells: DressShells(b, s, l, r); break;
                case Slate: DressSlate(b, s, r); break;
                case Bark: DressBark(b, s, r); break;
                case Marbles: MarbleBed(b); break;
                case Seagrass: DressSeagrass(b, seed, s, l, r); break;
                case Tiles: TempleFloor(b); break;
                case Zen: DressZen(b, seed, s, l, r); break;
                case Glacier: DressGlacier(b, s); break;
                case Gold: Treasure(b); break;
                case Planks: Deck(b); break;
            }
        }

        static void DressCoral(Bed b, MB l, System.Random r)
        {
            // (into the leaf mesh: it gets no ink, and with a full alpha nothing sways)
            b.Scatter(0.034f, 0.85f, 0.022f, 520, (x, z, k) =>
            {
                var c = Flora.Pick(r, C("fff0dc"), C("f49a8c"), C("f07a80"), C("ffd098"), C("ffffff"), C("d88ab0"));
                var p = b.At(x, z, 0.0035f * k);
                var d = Quaternion.Euler(0, b.R(0, 360), 0) * Vector3.forward;
                float t = b.R(), w = b.R(0.8f, 1.2f) * k;
                var dk = Sh(c, 0.78f);
                if (t < 0.55f)
                {
                    Flora.Limb(l, new List<Vector3> { p - d * (0.012f * w), p + Vector3.up * (0.003f * w), p + d * (0.016f * w) + Vector3.up * (0.001f * w) }, 0.0046f * w, 0.0034f * w, dk, c,
                        7);
                    for (int i = 0; i < 2; i++)
                    {
                        var e = Quaternion.Euler(0, i == 0 ? 55 : -50, 0) * d;
                        var o = p + d * ((i * 8 - 3) * 0.001f * w);
                        Flora.Limb(l, new List<Vector3> { o, o + (e + Vector3.up * 0.5f) * (0.013f * w) }, 0.0038f * w, 0.0026f * w, dk, Flora.Mix(c, C("ffffff"), 0.4f), 6);
                    }
                }
                else if (t < 0.75f) Flora.Scallop(l, p, Vector3.up + d * b.R(-0.4f, 0.4f), d, b.R(0.018f, 0.026f) * k, Sh(c, 1.05f), Sh(c, 0.72f));
                else if (t < 0.92f) Flora.SnailShell(l, p + Vector3.up * (0.004f * k), d, b.R(0.022f, 0.032f) * k, c, Sh(c, 0.7f));
                else Flora.Starfish(l, p + Vector3.up * (0.002f * k), Vector3.up, b.R(0.017f, 0.024f) * k, C("ff7a4a"), b.R(0, 3));
            });
        }

        static void DressCobbles(Bed b, MB s, System.Random r)
        {
            foreach (var pass in new[] { new Vector3(0.105f, 0.046f, 0.85f), new Vector3(0.06f, 0.026f, 0.9f), new Vector3(0.038f, 0.0155f, 0.75f) })
                b.Scatter(pass.x, pass.z, pass.y * 1.35f, 330, (x, z, k) =>
                {
                    float a = pass.y * k * b.R(0.75f, 1.2f);
                    var c = Flora.Pick(r, C("8f9298"), C("b3a690"), C("6e6a68"), C("c9bda6"), C("9a7f68"), C("78858f"), C("dcd6ca"));
                    c = Sh(c, b.R(0.9f, 1.08f));
                    var q = Quaternion.Euler(b.R(-9, 9), b.R(0, 360), b.R(-9, 9));
                    s.Push(b.At(x, z, a * 0.1f), q);
                    Pebble(s, new Vector3(a * b.R(1f, 1.3f), a * b.R(0.5f, 0.66f), a), c, b.R() < 0.35f ? Flora.Mix(c, C("fff8ea"), 0.7f) : Sh(c, 0.97f), a > 0.03f ? 9 : 6, a > 0.03f ? 14 : 9,
                        r);
                    s.Pop();
                });
        }

        static void DressRedSand(Bed b, MB s, MB l, System.Random r)
        {
            b.Scatter(0.17f, 0.42f, 0.04f, 60, (x, z, k) =>
            {
                if (b.R() < 0.6f)
                {
                    float a = b.R(0.012f, 0.03f) * k;
                    Flora.Rock(s, r, b.At(x, z, a * 0.2f), new Vector3(a * 1.3f, a * 0.8f, a), b.R(0, 360), Flora.Pick(r, C("e08a4a"), C("c8602c"), C("f0b070")), C("7a2c18"));
                }
                else Flora.Tuft(l, r, b.At(x, z, -0.002f), Vector3.up, 11, 0.05f * k, 0.0046f * k, 0.8f, C("a8842c"), C("ffe88a"), 0.8f);
            });
        }

        static void DressLava(Bed b, MB s, System.Random r)
        {
            b.Scatter(0.075f, 0.3f, 0.02f, 170, (x, z, k) =>
            {
                float a = b.R(0.008f, 0.014f) * k;
                Flora.Rock(s, r, b.At(x, z, a * 0.35f), new Vector3(a * 1.2f, a, a), b.R(0, 360), Mats.Glow(C(b.R() < 0.5f ? "ff7a1e" : "ff4a12")), Mats.Glow(C("a82008")), 6);
            });
            b.Scatter(0.16f, 0.4f, 0.04f, 60, (x, z, k) =>
            {
                float a = b.R(0.018f, 0.034f) * k;
                Flora.Rock(s, r, b.At(x, z, a * 0.2f), new Vector3(a * 1.2f, a * 0.9f, a), b.R(0, 360), C("5a5260"), C("1c181e"), 8, 0.3f);
            });
        }

        static void DressMoss(Bed b, int seed, MB s, MB l, System.Random r)
        {
            foreach (var pass in new[] { new Vector4(0.062f, 0.042f, 1f, 480), new Vector4(0.036f, 0.021f, 0.8f, 620) })
                b.Scatter(pass.x, pass.z, 0.016f, (int)pass.w, (x, z, k) =>
                {
                    float a = pass.y * k * b.R(0.75f, 1.2f), hh = a * b.R(0.42f, 0.62f), id = Tex.Fbm(x / (0.2f * k) + 4f, z / (0.2f * k), seed + 3, 2);
                    var c = Sh(id < 0.42f ? C("3f9a38") : id < 0.52f ? C("62ba3c") : id < 0.6f ? C("9adc4a") : C("c2ec5c"), b.R(0.88f, 1.1f));
                    var p = b.At(x, z, -0.003f * k);
                    float room = b.Room(x, z);
                    a = Mathf.Min(a, room * 0.92f);
                    Flora.Cushion(s, r, p, Vector3.up, a, hh, c, Flora.Mix(C("143a1a"), c, 0.35f), a > 0.03f * k ? 11 : 8);
                    for (int i = 0; i < (a > 0.03f * k ? 5 : 2); i++)
                    {
                        float an = b.R(0, 6.28f), e = b.R(0.1f, 0.8f);
                        Flora.Tuft(l, r, p + new Vector3(Mathf.Cos(an) * e * a, hh * Mathf.Sqrt(1 - e * e) * 0.94f, Mathf.Sin(an) * e * a), Vector3.up, 4, b.R(0.01f, 0.018f) * k, 0.0042f * k,
                            0.8f, Sh(c, 0.85f), Sh(c, 1.25f), 0.25f);
                    }
                    if (b.R() < 0.05f) for (int i = 0; i < 5; i++)
                    {
                        var o = p + new Vector3(b.R(-0.4f, 0.4f) * a, hh * 0.85f, b.R(-0.4f, 0.4f) * a);
                        float ln = b.R(0.018f, 0.032f) * k;
                        var bd = new Vector3(b.R(-0.006f, 0.006f), 0, b.R(-0.006f, 0.006f)) * k;
                        Flora.Blade(l, o, Vector3.up, Vector3.right, ln, 0.0024f * k, bd, C("8a3a22"), C("d8603a"), 0.4f, 2);
                        l.Sphere(o + Vector3.up * (ln * 0.88f) + bd, 0.0046f * k, Flora.Loose(C("ff7a3a"), 0.4f), 4, 6);
                    }
                });
            b.Scatter(0.24f, 0.35f, 0.04f, 26, (x, z, k) =>
            {
                float a = b.R(0.018f, 0.03f) * k;
                Flora.Rock(s, r, b.At(x, z, a * 0.4f), new Vector3(a * 1.2f, a, a), b.R(0, 360), C("a8b0b4"), C("4a5256"), 8, 0.2f, 0.7f, C("7cc840"));
            });
        }

        static void DressGrass(Bed b, int seed, MB l, System.Random r)
        {
            b.swayAmp = 0.014f * b.q;
            b.Scatter(0.0142f, 1f, 0.005f, 2700, (x, z, k) =>
            {
                float n = Tex.Fbm(x * 5f, z * 5f + 3f, seed + 4, 2), ln = (0.034f + 0.05f * n) * k;
                var tip = Flora.Mix(C("8ed84a"), C("d8f070"), b.R() * b.R() + (n - 0.5f));
                for (int i = 0; i < 2; i++)
                {
                    var ac = Quaternion.Euler(0, b.R(0, 180), 0) * Vector3.right;
                    Flora.Blade(l, b.At(Mathf.Clamp(x + b.R(-0.005f, 0.005f) * k, -b.sx * 0.5f + 0.004f, b.sx * 0.5f - 0.004f), z, -0.003f), Vector3.up, ac, ln * b.R(0.65f, 1.1f), 0.0058f * k,
                        new Vector3(b.R(-0.35f, 0.35f), 0, b.R(-0.35f, 0.35f)) * ln, C("2f7a26"), Sh(tip, b.R(0.85f, 1.05f)), 0.9f, 3);
                }
            });
            b.Scatter(0.13f, 0.5f, 0.03f, 60, (x, z, k) =>
            {
                float ln = b.R(0.045f, 0.075f) * k;
                var bd = new Vector3(b.R(-0.02f, 0.02f), 0, b.R(-0.02f, 0.02f)) * k;
                int f = r.Next(4);
                Flora.Blade(l, b.At(x, z), Vector3.up, Vector3.right, ln, 0.0028f * k, bd, C("3f8a2a"), C("6ab83c"), 0.9f);
                Flora.Flower(l, b.At(x, z, ln * 0.88f) + bd, Vector3.up + new Vector3(b.R(-0.4f, 0.4f), 0, 0.5f), b.R(0.009f, 0.014f) * k, f < 2 ? 9
                    : 5, C(f < 2 ? "ffffff" : f == 2 ? "ffd23a" : "c08aff"), C(f == 2 ? "f09a20" : "ffc928"), 0.9f);
            });
        }

        static void DressShells(Bed b, MB s, MB l, System.Random r)
        {
                b.Scatter(0.052f, 0.62f, 0.026f, 300, (x, z, k) =>
                {
                    var d = Quaternion.Euler(0, b.R(0, 360), 0) * Vector3.forward;
                    var p = b.At(x, z, 0.004f * k);
                    float t = b.R();
                    var c = Flora.Pick(r, C("f2d8b0"), C("e8b088"), C("fff0dc"), C("d89a78"), C("e8c8d8"));
                    if (t < 0.62f) Spiral(s, p, d, b.R(0.014f, 0.026f) * k, c, Sh(c, 0.68f));
                    else if (t < 0.8f) Flora.SnailShell(s, p + Vector3.up * (0.004f * k), d, b.R(0.03f, 0.046f) * k, c, Sh(c, 0.72f));
                    else Flora.Scallop(s, p, Vector3.up + d * b.R(-0.5f, 0.5f), d, b.R(0.022f, 0.034f) * k, C("ffd0c0"), C("d87a78"));
                });
                // the one that is taken
            {
                float x = b.R(-0.2f, 0.2f) * b.core.x, z = b.R(0.12f, 0.3f) * b.core.y, k = b.q * 1.25f;
                int s0 = s.VertCount, l0 = l.VertCount;
                var p = b.At(x, z, 0.004f);
                Spiral(s, p, new Vector3(0.6f, 0, 0.8f), 0.03f * k, C("f0a868"), C("a8583a"));
                foreach (int e in new[] { -1, 1 })
                {
                    var o = p + new Vector3(0.022f + e * 0.004f, 0.012f, 0.024f - e * 0.004f) * k;
                    s.Tube(new[] { p + new Vector3(0.016f, 0.004f, 0.018f) * k, o }, new[] { 0.0016f * k, 0.0013f * k }, 5, C("e86a4a"));
                    s.Sphere(o, 0.0046f * k, C("ffffff"), 6, 8);
                    s.Sphere(o + new Vector3(0.0018f, 0.0006f, 0.0026f) * k, 0.0024f * k, C("14121a"), 5, 6);
                    s.Sphere(p + new Vector3(0.026f + e * 0.008f, 0.002f, 0.028f - e * 0.008f) * k, new Vector3(0.006f, 0.0036f, 0.005f) * k, 5, 7, C("f07a55"));
                }
                b.Own(s0, l0, x, z);
            }
        }

        static void DressSlate(Bed b, MB s, System.Random r)
        {
            foreach (var pass in new[] { new Vector3(0.037f, 0.036f, 1f), new Vector3(0.031f, 0.03f, 1f), new Vector3(0.034f, 0.019f, 0.8f) })
                b.Scatter(pass.x, pass.z, pass.y * 0.75f, 760, (x, z, k) =>
                {
                    float a = pass.y * k * b.R(0.8f, 1.35f);
                    var c = Sh(Flora.Pick(r, C("5a7494"), C("43566f"), C("7e96ae"), C("38475c"), C("6a7f86"), C("9a6a50")), b.R(0.88f, 1.12f));
                    Flora.Block(s, r, b.At(x, z, b.R(0.002f, 0.008f) * k), new Vector3(a, a * b.R(0.55f, 0.95f), b.R(0.005f, 0.0085f) * k),
                        Quaternion.Euler(-90f + b.R(-13, 13), b.R(0, 360), 0), c, 0.24f, 0.86f, 0.7f);
                });
        }

        static void DressBark(Bed b, MB s, System.Random r)
        {
            for (int pass = 0; pass < 2; pass++) b.Scatter(0.032f, 1f, 0.022f, 700, (x, z, k) =>
            {
                float a = b.R(0.024f, 0.048f) * k;
                var c = Sh(Flora.Pick(r, C("8a5a34"), C("a8703f"), C("6a4226"), C("c08a54"), C("7a4a30")), b.R(0.86f, 1.12f));
                Flora.Block(s, r, b.At(x, z, b.R(0.002f, 0.009f) * k), new Vector3(a, a * b.R(0.36f, 0.62f), b.R(0.005f, 0.009f) * k), Quaternion.Euler(-90f + b.R(-15, 15), b.R(0, 360), 0), c,
                    0.3f, 0.82f, 0.66f);
            });
            b.Scatter(0.11f, 0.6f, 0.05f, 70, (x, z, k) =>
            {
                var d = Quaternion.Euler(0, b.R(0, 360), 0) * Vector3.forward;
                var p = b.At(x, z, 0.012f * k);
                float ln = b.R(0.03f, 0.05f) * k;
                Flora.Limb(s, new List<Vector3> { p - d * ln, p + new Vector3(b.R(-0.006f, 0.006f), 0.004f, b.R(-0.006f, 0.006f)) * k, p + d * ln }, 0.0042f * k, 0.0026f * k, C("9a6a40"),
                    C("d8b080"), 6);
                if (b.R() < 0.6f)
                {
                    var q = Quaternion.Euler(0, 42, 0) * d;
                    Flora.Limb(s, new List<Vector3> { p, p + (q + Vector3.up * 0.3f) * (ln * 0.55f) }, 0.003f * k, 0.002f * k, C("9a6a40"), C("d8b080"), 5);
                }
            });
            b.Scatter(0.2f, 0.5f, 0.03f, 30, (x, z, k) =>
            {
                if (b.R() < 0.55f) for (int i = 0; i < 3; i++)
                    Flora.Mushroom(s, b.At(x, z, 0.004f) + new Vector3(b.R(-0.014f, 0.014f), 0, b.R(-0.014f, 0.014f)) * k, new Vector3(b.R(-0.3f, 0.3f), 1, b.R(-0.3f, 0.3f)),
                        b.R(0.016f, 0.03f) * k, C("f4ead2"), C(i == 1 ? "f28a3a" : "e0453a"), C("fff6e0"), r);
                else Flora.Cushion(s, r, b.At(x, z, 0.004f), Vector3.up, 0.026f * k, 0.014f * k, C("74c43c"), C("1f5a24"));
            });
        }

        static void DressSeagrass(Bed b, int seed, MB s, MB l, System.Random r)
        {
            b.swayAmp = 0.03f * b.q;
            b.Scatter(0.044f, 0.85f, 0.012f, 330, (x, z, k) =>
            {
                float n = Tex.Fbm(x * 3.2f + 5f, z * 3.2f, seed + 6, 2) + (0.2f - 0.34f * (z / b.core.y + 0.5f));
                if (n < 0.3f) return;
                float ln = Mathf.Lerp(0.05f, 0.15f, Mathf.InverseLerp(0.3f, 0.6f, n)) * k;
                int m = 7 + r.Next(4);
                for (int i = 0; i < m; i++)
                {
                    var ac = Quaternion.Euler(0, b.R(0, 180), 0) * Vector3.right;
                    float xx = Mathf.Clamp(x + b.R(-0.012f, 0.012f) * k, -b.sx * 0.5f + 0.006f, b.sx * 0.5f - 0.006f);
                    Flora.Blade(l, b.At(xx, Mathf.Clamp(z + b.R(-0.011f, 0.011f) * k, -b.sz * 0.5f + 0.006f, b.sz * 0.5f - 0.006f), -0.008f), Vector3.up, ac, ln * b.R(0.6f, 1.2f), 0.0056f * k,
                        new Vector3(b.R(0.05f, 0.45f), 0, b.R(-0.2f, 0.2f)) * ln, C("2a7a3a"), Sh(Flora.Mix(C("6ac84a"), C("c8e85a"), b.R()), b.R(0.85f, 1.05f)), 0.95f, 5);
                }
            });
            b.Scatter(0.15f, 0.4f, 0.03f, 40, (x, z, k) =>
            {
                var d = Quaternion.Euler(0, b.R(0, 360), 0) * Vector3.forward;
                if (b.R() < 0.5f) Flora.Scallop(s, b.At(x, z, 0.003f * k), Vector3.up + d * 0.2f, d, 0.024f * k, C("ffd8c8"), C("e08a88"));
                else Flora.Starfish(s, b.At(x, z, 0.003f * k), Vector3.up, 0.02f * k, C("ff8a3a"), b.R(0, 3));
            });
        }

        static void DressZen(Bed b, int seed, MB s, MB l, System.Random r)
        {
            foreach (var p in ZenStones(b.core.x, b.core.y, seed, b.q))
            {
                int s0 = s.VertCount, l0 = l.VertCount;
                float a = p.z;
                Flora.Rock(s, r, b.At(p.x, p.y, a * 0.45f), new Vector3(a * 1.12f, a * b.R(0.9f, 1.5f), a), b.R(0, 360), C("7e8288"), C("33363c"), 9, 0.16f);
                Flora.Cushion(s, r, b.At(p.x + a * 0.8f, p.y + a * 0.5f, 0), Vector3.up, a * 0.62f, a * 0.3f, C("74c43c"), C("1f5a24"));
                b.Own(s0, l0, p.x, p.y);
            }
        }

        static void DressGlacier(Bed b, MB s)
        {
            b.Scatter(0.115f, 0.6f, 0.045f, 80, (x, z, k) =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float h = b.R(0.028f, 0.056f) * k * (i == 0 ? 1.3f : 0.75f), a = h * b.R(0.15f, 0.2f);
                    s.Push(b.At(x, z, -0.004f), Quaternion.Euler(b.R(-34, 34), b.R(0, 360), b.R(-34, 34)));
                    var c = Mats.Glow(C(i == 1 ? "a8ecff" : "5ac8ff"));
                    c.a = 225;
                    s.Cylinder(Vector3.zero, h, a * 0.86f, a, 6, c, false);
                    s.Cone(new Vector3(0, h, 0), a * 1.7f, a, 6, Flora.Mix(c, C("ffffff"), 0.5f), false);
                    s.Pop();
                }
            });
        }

        /// <summary>A smooth pebble with a stripe round it.</summary>
        static void Pebble(MB mb, Vector3 rad, Color32 c, Color32 band, int lat, int lon, System.Random r)
        {
            // (the sphere's verts are in the pushed space already: use their order)
            int st = mb.VertCount;
            mb.Sphere(Vector3.zero, rad, lat, lon, c);
            float o = Flora.R(r, -0.4f, 0.4f), w = Flora.R(r, 0.1f, 0.22f), ph = Flora.R(r) * 6f;
            for (int i = st; i < mb.VertCount; i++)
            {
                int row = (i - st) / (lon + 1), col = (i - st) % (lon + 1);
                float a = col * Mathf.PI * 2f / lon, y = Mathf.Cos(Mathf.PI * row / lat);
                float v = Mathf.Sin(a + ph) * Mathf.Sin(Mathf.PI * row / lat) * 0.7f + y * 0.7f;
                mb.C[i] = Mathf.Abs(v - o) < w ? band : Sh(c, 0.88f + 0.16f * Mathf.Abs(y));
            }
        }

        /// <summary>A coiled snail shell lying on its side.</summary>
        static void Spiral(MB mb, Vector3 at, Vector3 dir, float size, Color32 a, Color32 b)
        {
            dir.y = 0;
            dir.Normalize();
            var up = Vector3.up;
            var side = Vector3.Cross(up, dir);
            var p = new List<Vector3>();
            var rr = new List<float>();
            var c = new List<Color32>();
            const int n = 17;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, an = t * 13f, d = size * (0.72f * Mathf.Pow(1f - t, 1.15f));
                p.Add(at + (dir * Mathf.Cos(an) + side * Mathf.Sin(an)) * d + up * (size * (0.1f + 0.62f * t)));
                rr.Add(size * (0.4f * (1f - t) + 0.05f));
                c.Add((i & 1) == 0 ? a : b);
            }
            mb.Tube(p, rr, 7, a, true, c);
            mb.Push(p[0], Quaternion.LookRotation(side * -1f, up));
            mb.Sphere(Vector3.zero, new Vector3(size * 0.3f, size * 0.3f, size * 0.16f), 5, 8, C("4a2c24"));
            mb.Pop();
        }

        static void LeafLitter(Bed b)
        {
            var s = b.solid;
            var l = b.leaf;
            var r = b.r;
            void Fallen(Vector3 p, float yaw, float ln, float wd, Color32 c, float tip)
            {
                // a dry leaf: lies flat, curls up at the edges, a pale rib down the middle
                var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                var sd = Vector3.Cross(Vector3.up, d);
                int st = l.VertCount;
                const int n = 5;
                var rib = Flora.Mix(c, C("ffe8b8"), 0.45f);
                var lean = Quaternion.AngleAxis(tip, sd);
                d = lean * d;
                var up = Vector3.Cross(d, sd);
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, w = i == n ? 0.0006f : wd * 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.05f, 1f, t), 0.8f));
                    var o = p + d * (ln * (t - 0.5f)) + up * (ln * 0.13f * (2f * t - 1f) * (2f * t - 1f));
                    l.Vert(o - sd * w + up * (w * 0.34f), (up + sd * 0.35f).normalized, Vector2.zero, Sh(c, 0.92f));
                    l.Vert(o, up, Vector2.zero, rib);
                    l.Vert(o + sd * w + up * (w * 0.34f), (up - sd * 0.35f).normalized, Vector2.zero, c);
                }
                for (int i = 0; i < n; i++)
                {
                    int a = st + i * 3;
                    for (int k = 0; k < 2; k++)
                    {
                        l.Quad(a + k, a + k + 3, a + k + 4, a + k + 1);
                        l.Quad(a + k, a + k + 1, a + k + 4, a + k + 3);
                    }
                }
            }
            Color32[] cs = { C("c8743a"), C("a8562c"), C("e0a04a"), C("8a4a2a"), C("d8883a"), C("b8442c"), C("caa05a"), C("7a5a34") };
            for (int pass = 0; pass < 3; pass++) b.Scatter(0.05f, 0.85f, 0.034f, 380, (x, z, k) =>
            {
                float ln = b.R(0.05f, 0.085f) * k;
                Fallen(b.At(x, z, (0.003f + pass * 0.0045f) * k), b.R(0, 360), ln, ln * b.R(0.34f, 0.55f), Sh(Flora.Pick(r, cs), b.R(0.85f, 1.12f)), b.R(-15, 15));
            });
            b.Scatter(0.13f, 0.7f, 0.06f, 60, (x, z, k) =>
            {
                var d = Quaternion.Euler(0, b.R(0, 360), 0) * Vector3.forward;
                var p = b.At(x, z, 0.014f * k);
                float ln = b.R(0.035f, 0.055f) * k;
                Flora.Limb(s, new List<Vector3> { p - d * ln, p + new Vector3(b.R(-0.008f, 0.008f), 0.004f, b.R(-0.008f, 0.008f)) * k, p + d * ln }, 0.0042f * k, 0.0024f * k, C("6a452a"), C("a87c50"),
                    6);
            });
            b.Scatter(0.15f, 0.55f, 0.03f, 50, (x, z, k) =>
            {
                float a = b.R(0.008f, 0.012f) * k;
                var p = b.At(x, z, 0.014f * k);
                s.Push(p, Quaternion.Euler(b.R(50, 110), b.R(0, 360), 0));
                if (b.R() < 0.6f)
                {
                    s.Sphere(Vector3.zero, new Vector3(a, a * 1.35f, a), 7, 10, C("c88a4a"));
                    s.Sphere(new Vector3(0, a * 0.62f, 0), new Vector3(a * 1.12f, a * 0.72f, a * 1.12f), 5, 10, C("7a5230"));
                    s.Cylinder(new Vector3(0, a * 1.2f, 0), a * 0.6f, a * 0.16f, a * 0.12f, 5, C("5a3a22"));
                }
                else for (int i = 0; i < 6; i++)
                {
                    float an = i * 1.047f;
                    s.Sphere(new Vector3(Mathf.Cos(an) * a * 0.7f, 0, Mathf.Sin(an) * a * 0.7f), new Vector3(a * 0.5f, a * 1.2f, a * 0.5f), 5, 6, i % 2 == 0 ? C("9a6a3c") : C("b8854c"));
                }
                s.Pop();
            });
        }

        static void CloverField(Bed b, int seed)
        {
            var l = b.leaf;
            var r = b.r;
            int lucky = 60 + r.Next(200), no = 0;
            b.Scatter(0.0215f, 1f, 0.01f, 1500, (x, z, k) =>
            {
                no++;
                bool four = no == lucky;
                float ln = (0.012f + 0.028f * Tex.Fbm(x * 6f, z * 6f, seed + 4, 2) + (four ? 0.02f : 0f)) * k * b.R(0.8f, 1.2f), rad = b.R(0.0115f, 0.0165f) * k * (four ? 1.35f : 1f);
                var bd = new Vector3(b.R(-0.4f, 0.4f), 0, b.R(-0.4f, 0.4f)) * ln;
                var p = b.At(x, z, -0.002f);
                var top = p + Vector3.up * ln + bd;
                var c = four ? C("ffe04a") : Sh(Flora.Mix(C("3f9a3a"), C("86d050"), b.R()), b.R(0.88f, 1.08f));
                float w = 0.6f, a0 = b.R(0, 6.28f);
                Flora.Blade(l, p, Vector3.up, Vector3.right, ln, 0.0026f * k, bd, C("2f6a2a"), C("6aa84a"), w, 2);
                int m = four ? 4 : 3;
                for (int i = 0; i < m; i++)
                {
                    float an = a0 + i * Mathf.PI * 2f / m;
                    var d = new Vector3(Mathf.Cos(an), 0.16f, Mathf.Sin(an));
                    var sd = new Vector3(-Mathf.Sin(an), 0, Mathf.Cos(an));
                    int st = l.VertCount;
                    var cc = Flora.Loose(c, w);
                    var pale = Flora.Loose(Flora.Mix(c, C("e8ffd0"), 0.45f), w);
                    var n = (Vector3.up * 1.2f - d * 0.25f).normalized;
                    // a heart: the notch at its outer end, a pale chevron across
                    l.Vert(top, n, Vector2.zero, Flora.Loose(Sh(c, 0.8f), w));
                    l.Vert(top + (d * 0.62f - sd * 0.42f) * rad, n, Vector2.zero, pale);
                    l.Vert(top + (d * 1.12f - sd * 0.44f) * rad, n, Vector2.zero, cc);
                    l.Vert(top + d * (0.95f * rad), n, Vector2.zero, cc);
                    l.Vert(top + (d * 1.12f + sd * 0.44f) * rad, n, Vector2.zero, cc);
                    l.Vert(top + (d * 0.62f + sd * 0.42f) * rad, n, Vector2.zero, pale);
                    for (int t = 1; t < 5; t++) { l.Tri(st, st + t, st + t + 1); l.Tri(st, st + t + 1, st + t); }
                }
            });
            b.Scatter(0.1f, 0.5f, 0.03f, 90, (x, z, k) =>
            {
                float ln = b.R(0.04f, 0.06f) * k;
                var bd = new Vector3(b.R(-0.012f, 0.012f), 0, b.R(-0.012f, 0.012f)) * k;
                var p = b.At(x, z);
                Flora.Blade(l, p, Vector3.up, Vector3.right, ln, 0.0026f * k, bd, C("4a8a3a"), C("8ac05a"), 0.8f);
                var t = p + Vector3.up * (ln * 0.96f) + bd;
                bool pink = b.R() < 0.35f;
                l.Sphere(t, new Vector3(0.0085f, 0.0075f, 0.0085f) * k, 5, 8, Flora.Loose(C(pink ? "f4a8d0" : "ffffff"), 0.8f));
                l.Sphere(t + Vector3.down * (0.003f * k), new Vector3(0.0092f, 0.005f, 0.0092f) * k, 4, 8, Flora.Loose(C(pink ? "d870a8" : "e4ecc8"), 0.8f));
            });
        }

        /// <summary>Radius of a glass marble (in a huge tank they are bigger instead of more).</summary>
        public static float MarbleR(float area, float q)
        {
            float a = 0.0155f * q, n = area / (3.46f * a * a);
            return n > 620 ? a * Mathf.Sqrt(n / 620f) : a;
        }

        static void MarbleBed(Bed b)
        {
            var s = b.solid;
            float a = MarbleR(b.Area, b.q);
            Color32[] glass = { C("1e86f0"), C("f0385c"), C("30c058"), C("ffaa14"), C("8a4cf0"), C("16c4c0"), C("ff6a1e"), C("d8ecff") },
                eye = { C("ffffff"), C("fff2a0"), C("1c3a8a"), C("ffffff"), C("ffe8ff"), C("0f5a7a"), C("fff6d0"), C("ff4a6a") };
            void One(Vector3 p, float rad)
            {
                int c = b.r.Next(8), st = s.VertCount;
                const int lat = 7, lon = 10;
                s.Push(p, Quaternion.Euler(b.R(0, 360), b.R(0, 360), b.R(0, 360)));
                s.Sphere(Vector3.zero, Vector3.one * rad, lat, lon, glass[c]);
                s.Pop();
                for (int i = st; i < s.VertCount; i++)
                {
                    int row = (i - st) / (lon + 1), col = (i - st) % (lon + 1) % lon;
                    int w = (col + row) % 10;
                    s.C[i] = w == 0 || w == 1 ? eye[c] : w == 5 ? Flora.Mix(glass[c], C("ffffff"), 0.35f) : Sh(glass[c], 0.92f);
                    s.UV[i] = new Vector2(p.x, p.z);
                }
            }
            // one column against a pane: under the marble on top as many as it takes to stand on the glass bottom
            void Under(float x, float z)
            {
                float gap = b.hf(x, z) - a * 1.25f;
                int n = Mathf.CeilToInt(gap / (a * 1.9f) - 0.15f);
                for (int k = 0; k < n; k++) One(new Vector3(x, b.y0 + a + gap * k / n, z), a * 0.98f);
            }
            float mx = b.sx * 0.5f - a - 0.0015f, mz = b.sz * 0.5f - a - 0.0015f;
            int gx = Mathf.Max(1, Mathf.FloorToInt(mx / a)), gz = Mathf.Max(1, Mathf.FloorToInt(mz * 2f / (a * 1.74f)));
            for (int j = 0; j <= gz; j++) for (int i = 0; i <= gx; i++)
            {
                float x = -mx + 2f * mx * (i + (j & 1) * 0.5f) / (gx + 0.5f), z = -mz + 2f * mz * j / gz;
                if (b.shape != null && b.shape.Room(x, z) < a * 2.3f) continue; // (the row along the glass comes below)
                One(b.At(x, z, -a * 0.25f + b.R(-0.08f, 0.08f) * a), a * b.R(0.93f, 1f));
            }
            // pressed against the panes, layer under layer
            if (b.shape != null)
            {
                var loop = TankShape.Offset(b.shape.o, -a - 0.0015f);
                float len = BedShape.Length(loop);
                int m = Mathf.Max(4, Mathf.RoundToInt(len / (2f * a)));
                for (int i = 0; i < m; i++)
                {
                    var p = BedShape.Along(loop, len * i / m, out _);
                    One(b.At(p.x, p.y, -a * 0.25f), a);
                    Under(p.x, p.y);
                }
                return;
            }
            for (int side = 0; side < 4; side++)
            {
                float len = (side < 2 ? mx : mz) * 2f;
                int m = Mathf.Max(1, Mathf.RoundToInt(len / (2f * a)));
                for (int i = 0; i <= m; i++)
                {
                    float al = -len * 0.5f + len * i / m;
                    Under(side < 2 ? al : side == 2 ? -mx : mx, side == 0 ? mz : side == 1 ? -mz : al);
                }
            }
        }

        static void TempleFloor(Bed b)
        {
            var s = b.solid;
            var r = b.r;
            float t = 0.082f * b.q;
            if (b.Area / (t * t) > 420) t *= Mathf.Sqrt(b.Area / (t * t) / 420f);
            int nx = Mathf.Max(3, Mathf.RoundToInt(b.sx / t)), nz = Mathf.Max(2, Mathf.RoundToInt(b.sz / t));
            if ((nx & 1) == 0) nx++;
            float tx = b.sx / nx, tz = b.sz / nz;
            Color32[] stone = { C("dcc89a"), C("cbb584"), C("e8d8b0"), C("bba878"), C("a9ac84") };
            float mr = Mathf.Min(b.core.x, b.core.y) * 0.3f;
            float mz = b.core.y * 0.06f;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    // sand where one is missing
                    float x = (i + 0.5f) * tx - b.sx * 0.5f, z = (j + 0.5f) * tz - b.sz * 0.5f;
                    int s0 = s.VertCount, l0 = b.leaf.VertCount;
                    float room = b.shape != null ? b.shape.Room(x, z) : 1f;
                    if (room < -t * 0.75f) continue;
                    bool medal = new Vector2(x, z - mz).magnitude < mr + t * 0.3f;
                    if (!medal && b.R() < 0.09f) continue;
                    var c = Sh(((i + j) & 1) == 0 ? Flora.Pick(r, stone) : Flora.Mix(Flora.Pick(r, stone), C("8a6a4a"), 0.28f), b.R(0.93f, 1.06f));
                    if (i == 0 || j == 0 || i == nx - 1 || j == nz - 1 || room < t * 0.7f) c = Sh(Flora.Mix(c, C("2f8a8a"), 0.62f), b.R(0.9f, 1.05f));
                    Flora.Block(s, r, b.At(x, z, 0.0005f * b.q), new Vector3(tx * 0.95f, tz * 0.95f, 0.015f * b.q),
                        Quaternion.FromToRotation(Vector3.up, b.Nrm(x, z)) * Quaternion.Euler(-90f + (medal ? 0 : b.R(-1.6f, 1.6f)), 0, medal ? 0 : b.R(-1.6f, 1.6f)), c, 0.03f, 0.85f, 0.7f);
                    b.Own(s0, l0, x, z);
                    if (!medal && b.R() < 0.2f)
                    {
                        float ex = x + tx * 0.5f, ez = z + b.R(-0.4f, 0.4f) * tz;
                        if (b.Room(ex, ez) > 0.03f * b.q)
                        {
                            s0 = s.VertCount;
                            Flora.Cushion(s, r, b.At(ex, ez, 0.007f * b.q), Vector3.up, 0.019f * b.q, 0.009f * b.q, C("74c43c"), C("1f5a24"));
                            b.Own(s0, l0, ex, ez);
                        }
                    }
                }
            // the mosaic: rings of little stones round a fish
            {
                float top = 0.0098f * b.q;
                var l = b.leaf;
              void Bit(float x, float z, float a, Color32 c, float yaw)
              {
                  int q0 = l.VertCount;
                  l.Push(b.At(x, z + mz, top), Quaternion.FromToRotation(Vector3.up, b.Nrm(x, z + mz)) * Quaternion.Euler(0, yaw, 0));
                  l.Box(Vector3.zero, new Vector3(a, 0.0034f * b.q, a), Sh(c, b.R(0.86f, 1.1f)));
                  l.Pop();
                  b.Own(s.VertCount, q0, x, z + mz);
              }
              float g = mr / 14.5f;
                for (int ring = 0; ring < 4; ring++)
                {
                    float rad = mr * (0.98f - ring * 0.074f);
                    int m = Mathf.RoundToInt(6.283f * rad / (g * 1.12f));
                    for (int k = 0; k < m; k++)
                    {
                        float an = k * 6.2832f / m;
                        Bit(Mathf.Cos(an) * rad, Mathf.Sin(an) * rad, g * 0.94f, ring == 1 || ring == 2
                            ? ((k + ring * 2) % 6 < 3 ? C("fff4dc") : C("f0a820"))
                            : C(ring == 0 ? "145a80" : "1a9a9a"), -an * 57.3f);
                    }
                }
              // a fat goldfish looking right (-x), seen by somebody standing at the front glass
              for (int i = -11; i <= 11; i++) for (int j = -11; j <= 11; j++)
              {
                  // u to the viewer's right, v up
                  float x = i * g * 0.98f, z = j * g * 0.98f;
                  if (x * x + z * z > mr * mr * 0.47f) continue;
                  float u = -x / mr, v = -z / mr;
                  float bx =
                      u - 0.09f;
                  bool body = bx * bx / 0.115f + v * v / 0.055f < 1f, tail = u < -0.2f && u > -0.58f && Mathf.Abs(v) < (-0.14f - u) * 0.85f && Mathf.Abs(v) > (-0.42f - u) * 0.9f,
                      fin = v > 0.18f && v < 0.36f && u > -0.12f && u < 0.2f && v < 0.42f - Mathf.Abs(u - 0.02f);
                  float ex = u - 0.25f, ey = v - 0.07f, er = ex * ex + ey * ey;
                  Bit(x, z, g * 0.9f, body && er < 0.0022f ? C("14121a")
                      : body && er < 0.0105f ? C("ffffff")
                      : body
                          ? (v < -0.08f ? C("ffc24a") : Mathf.Abs(u + 0.06f) < 0.035f ? C("fff0d8") : C("f4601e"))
                      : tail || fin ? C("e03a1a")
                      : (i + j * 2) % 7 == 0 ? C("e8fbff")
                      : C("7ccfdc"), 0);
              }
            }
        }

        static void Treasure(Bed b)
        {
            var s = b.solid;
            var r = b.r;
            Color32 g = C("ffb414"), g2 = C("d07c0c"), g3 = C("ffd040");
            void Coin(Vector3 p, float a, Quaternion q)
            {
                s.Push(p, q);
                s.Cylinder(new Vector3(0, -a * 0.11f, 0), a * 0.22f, a, a, 14, Sh(g2, b.R(0.95f, 1.1f)), false);
                s.Disc(new Vector3(0, a * 0.112f, 0), a, 14, Vector3.up, g3);
                s.Disc(new Vector3(0, a * 0.13f, 0), a * 0.8f, 14, Vector3.up, g);
                s.Disc(new Vector3(0, a * 0.15f, 0), a * 0.42f, 5, Vector3.up, g2);
                s.Pop();
            }
            for (int pass = 0; pass < 3; pass++)
                b.Scatter(0.034f, pass < 2 ? 0.95f
                    : 0.5f, 0.018f, 380, (x, z, k) => Coin(b.At(x, z, (0.0035f + pass * 0.004f) * k), b.R(0.0105f, 0.0145f) * k, Quaternion.Euler(b.R(-24, 24), b.R(0, 360), b.R(-24, 24))));
            b.Scatter(0.1f, 0.7f, 0.025f, 80, (x, z, k) =>
            {
                float a = b.R(0.011f, 0.017f) * k;
                if (b.R() < 0.25f)
                {
                    for (int i = 0; i < 5; i++) s.Sphere(b.At(x + b.R(-0.02f, 0.02f) * k, z + b.R(-0.012f, 0.012f) * k, 0.01f * k), 0.0062f * k, C("fff6ee"), 6, 8);
                    return;
                }
                var c = Mats.Glow(Flora.Pick(r, C("f01840"), C("1490f0"), C("10b850"), C("8a30f0")));
                c.a = 236;
                s.Push(b.At(x, z, a * 0.75f), Quaternion.Euler(b.R(-28, 28), b.R(0, 360), b.R(-28, 28)));
                s.Cylinder(new Vector3(0, 0, 0), a * 0.5f, a, a * 0.62f, 8, Flora.Mix(c, C("ffffff"), 0.25f), true);
                s.Push(Vector3.zero, Quaternion.Euler(180, 0, 0));
                s.Cone(Vector3.zero, a * 1.1f, a, 8, c, false);
                s.Pop();
                s.Pop();
            });
            // stacks, and somebody's crown
            b.Scatter(0.26f, 0.6f, 0.03f, 16, (x, z, k) =>
            {
                int n = 3 + r.Next(6);
                for (int i = 0; i < n; i++) Coin(b.At(x + b.R(-0.0015f, 0.0015f) * k, z + b.R(-0.0015f, 0.0015f) * k, (0.008f + i * 0.0034f) * k), 0.0135f * k, Quaternion.Euler(0, b.R(0, 360), 0));
            });
            {
                float x = b.core.x * b.R(-0.28f, 0.28f), z = b.core.y * b.R(0.05f, 0.22f), k = b.q;
                int s0 = s.VertCount;
                s.Push(b.At(x, z, 0.012f * k), Quaternion.Euler(16, b.R(0, 360), -12));
                float a = 0.034f * k;
                s.Cylinder(Vector3.zero, a * 0.6f, a, a * 1.06f, 18, g, false);
                s.Cylinder(Vector3.zero, a * 0.6f, a * 0.92f, a * 0.98f, 18, C("a8283a"), true);
                s.Torus(new Vector3(0, a * 0.06f, 0), a * 1.02f, a * 0.1f, 20, 6, g3);
                s.Torus(new Vector3(0, a * 0.6f, 0), a * 1.05f, a * 0.08f, 20, 6, g3);
                for (int i = 0; i < 7; i++)
                {
                    float an = i * 0.8976f;
                    var p = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * a * 1.04f;
                    s.Cone(p + Vector3.up * (a * 0.58f), a * 0.72f, a * 0.27f, 7, g, false);
                    s.Sphere(p + Vector3.up * (a * 1.32f), a * 0.12f, C(i % 2 == 0 ? "ff3a5a" : "38c0ff"), 6, 8);
                }
                s.Pop();
                b.Own(s0, b.leaf.VertCount, x, z);
            }
        }

        static void Deck(Bed b)
        {
            var s = b.solid;
            var r = b.r;
            float t = 0.066f * b.q;
            if (b.sz / t > 26) t = b.sz / 26f;
            int nz = Mathf.Max(3, Mathf.RoundToInt(b.sz / t));
            t = b.sz / nz;
            Color32[] pal = { C("a8784a"), C("8f6238"), C("bd8c5a"), C("7c5532"), C("94805a") };
            float hx = b.core.x * b.R(0.12f, 0.28f), hz = b.core.y * 0.12f, hr = Mathf.Min(0.11f * b.q, b.core.y * 0.2f);
            for (int j = 0; j < nz; j++)
            {
                float z = (j + 0.5f) * t - b.sz * 0.5f, x = -b.sx * 0.5f + 0.002f;
                var bn = b.Nrm(0, z);
                float tilt = Mathf.Atan2(bn.z, bn.y) * Mathf.Rad2Deg;
                float cut = hr * hr - (z - hz) * (z - hz), hw = cut > 0 ? Mathf.Sqrt(cut) : 0;
                while (x < b.sx * 0.5f - 0.01f)
                {
                    float len = Mathf.Min(b.R(0.24f, 0.62f) * b.q, b.sx * 0.5f - 0.002f - x);
                    if (b.sx * 0.5f - (x + len) < 0.07f * b.q) len = b.sx * 0.5f - 0.002f - x;
                    float x1 = x + len;
                    var c = Sh(Flora.Pick(r, pal), b.R(0.86f, 1.1f));
                    void Piece(float a, float e, bool torn)
                    {
                        if (e - a < 0.02f * b.q) return;
                        int s0 = s.VertCount;
                        int m = Mathf.Max(1, Mathf.CeilToInt((e - a) / (0.16f * b.q)));
                        float y = 0;
                        for (int i = 0; i <= m; i++) y = Mathf.Max(y, b.hf(Mathf.Lerp(a, e, i / (float)m), z));
                        y -= 0.0025f * b.q;
                        Flora.Block(s, r, new Vector3((a + e) * 0.5f, b.y0 + y, z), new Vector3((e - a) * 0.99f, t * 0.95f, 0.014f * b.q), Quaternion.Euler(tilt - 90f, 0, 0), c, torn ? 0.12f : 0.03f,
                            0.84f, 0.62f);
                        foreach (float n in new[] { a + 0.012f * b.q, e - 0.012f * b.q }) foreach (int k in new[] { -1, 1 })
                            s.Sphere(new Vector3(n, b.y0 + y + 0.007f * b.q, z + k * t * 0.24f), new Vector3(0.0032f, 0.0016f, 0.0032f) * b.q, 4, 6, C("4a4644"));
                        for (int i = s0; i < s.VertCount; i++) s.UV[i] = new Vector2(s.V[i].x, z);
                    }
                    if (hw > 0 && x < hx + hw && x1 > hx - hw)
                    {
                        Piece(x, Mathf.Min(x1, hx - hw + b.R(-0.02f, 0.02f) * b.q), true);
                        Piece(Mathf.Max(x, hx + hw + b.R(-0.02f, 0.02f) * b.q), x1, true);
                    }
                    else Piece(x, x1, false);
                    x = x1;
                }
            }
            // what is under the deck: nobody knows
            {
                int s0 = s.VertCount;
                var ring = new List<Vector3>[2];
                for (int k = 0; k < 2; k++)
                {
                    ring[k] = new List<Vector3>();
                    for (int i = 0; i <= 24; i++)
                    {
                        float an = i * Mathf.PI / 12f, rr = hr * (k == 0 ? 1.02f : 1.3f) * (1f + 0.05f * Mathf.Sin(an * 5f));
                        ring[k].Add(b.At(Mathf.Clamp(hx + Mathf.Cos(an) * rr, -b.sx * 0.5f + 0.004f, b.sx * 0.5f - 0.004f),
                            Mathf.Clamp(hz + Mathf.Sin(an) * rr, -b.sz * 0.5f + 0.004f, b.sz * 0.5f - 0.004f), k == 0 ? 0.0032f
                                : 0.0008f));
                    }
                }
              int mid = s.Vert(b.At(hx, hz, 0.0045f), Vector3.up, Vector2.zero, C("0a0810")), p0 = s.VertCount;
                for (int k = 0; k < 2; k++) foreach (var v in ring[k]) s.Vert(v, Vector3.up, Vector2.zero, k == 0 ? C("120e18") : C("5a4634"));
              for (int i = 0; i < 24; i++)
              {
                  s.Tri(mid, p0 + i + 1, p0 + i);
                  s.Quad(p0 + i, p0 + i + 1, p0 + i + 26, p0 + i + 25);
              }
                b.Own(s0, b.leaf.VertCount, hx, hz);
            }
            // drifts of sand on the boards, a rope, and two eyes in the hole
            b.Scatter(0.2f, 0.5f, 0.05f, 40, (x, z, k) =>
            {
                if ((x - hx) * (x - hx) + (z - hz) * (z - hz) < hr * hr * 2f) return;
                Flora.Cushion(s, r, b.At(x, z, 0.002f * k), Vector3.up, b.R(0.03f, 0.055f) * k, 0.009f * k, C("ecd8ac"), C("d8c090"), 13);
            });
            {
                int s0 = s.VertCount;
                float cx = -b.core.x * 0.24f, cz = b.core.y * 0.2f, k = b.q;
                for (int i = 0; i < 3; i++) s.Torus(b.At(cx, cz, (0.013f + i * 0.0085f) * k), (0.036f - i * 0.004f) * k, 0.0052f * k, 20, 6, Sh(C("d8b878"), i == 1 ? 0.9f : 1f));
                b.Own(s0, b.leaf.VertCount, cx, cz);
              s0 = s.VertCount;
                foreach (int e in new[] { -1, 1 })
                {
                    var p = b.At(hx + e * 0.016f * k, hz, -0.002f * k);
                    s.Sphere(p, 0.0135f * k, Mats.Glow(C("fff0a8")), 8, 10);
                    s.Sphere(p + new Vector3(0, 0.008f, 0.008f) * k, 0.0062f * k, C("14121a"), 6, 8);
                }
                b.Own(s0, b.leaf.VertCount, hx, hz);
            }
        }
    }
}
