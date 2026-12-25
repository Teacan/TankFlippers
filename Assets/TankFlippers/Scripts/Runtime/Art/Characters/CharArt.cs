using UnityEngine;

namespace TF
{
    /// <summary>The names, colours and looks of the twelve players, and the one way to build anybody (`Build`).</summary>
    public static class CharArt
    {
        public const int PlayerCount = 12;
        public static readonly string[] PlayerNames = { "Finn Waddle", "Coral Reyes", "Gus \"Barnacle\" Bob", "B.L.U.B.", "Axel Lotl",
            "Kevin the Shark", "Major Bubbles", "Olga Eightarms",
            "Spike Urchin", "Dusa Drift", "Duke Quackers", "Lou Lantern" };
        public static readonly string[] PlayerBlurbs =
        {
            "Surfer dude. Has never been on time. Has never been stressed.",
            "Punk diver. Talks to fish. Fish talk back (allegedly).",
            "Old sea dog. Has a story for every barnacle.",
            "Bio-Logical Underwater Butler. The fish is the pilot.",
            "Axolotl on a gap year. Loses things. Mostly arms. They grow back.",
            "100% real shark. Please ignore the zipper.",
            "Used to be a tank ornament. Climbed out in 1987. Still has the price tag.",
            "Eight arms, zero patience. Do NOT walk on her wet floor.",
            "Street urchin. Literally. Free hugs, at your own risk.",
            "Jellyfish. No bones, no brain, no stress.",
            "Rubber duck from the rough side of the tub. Squeaks when nervous.",
            "Deep-sea detective. Brings his own lamp. His partner is in the pocket.",
        };
        public static readonly Color[] PlayerColors = { Mats.Hex("ff8a2a"), Mats.Hex("ff4fa0"), Mats.Hex("ffd040"), Mats.Hex("40d0ff"),
            Mats.Hex("b48cff"), Mats.Hex("5c8dff"), Mats.Hex("48d890"), Mats.Hex("ff6450"),
            Mats.Hex("b8e23c"), Mats.Hex("6af0dc"), Mats.Hex("ff5a4c"), Mats.Hex("d8a860") };

        /// <summary>A character id that is safe to index with (they come over the network and from saved options).</summary>
        public static int Clamp(int ch) => Mathf.Clamp(ch, 0, PlayerCount - 1);

        /// <summary>The playable characters: colours here, bodies in Heroes.cs / HeroesStreet.cs (HeroArt).</summary>
        public static CharLook PlayerLook(int i)
        {
            CharLook l;
            switch (i)
            {
                case 0:
                    l = new CharLook { skin = Mats.Hex("eba878"), shirt = Mats.Hex("25b8c8"), pants = Mats.Hex("f5e2b4"),
                        hair = Mats.Hex("f7cf5e"), accent = Mats.Hex("ff8a2a"), shoes = Mats.Hex("8a5a34"), eye = Mats.Hex("3f93e8"),
                        top = 0 };
                    break;
                case 1:
                    l = new CharLook { skin = Mats.Hex("cd9066"), shirt = Mats.Hex("34344e"), pants = Mats.Hex("34344e"),
                        hair = Mats.Hex("ff4fa0"), accent = Mats.Hex("22dcc0"), shoes = Mats.Hex("22dcc0"), eye = Mats.Hex("38b070"),
                        top = 3 };
                    break;
                case 2:
                    l = new CharLook { skin = Mats.Hex("f3b896"), shirt = Mats.Hex("ffcb38"), pants = Mats.Hex("2c3c62"),
                        hair = Mats.Hex("fbf8f2"), accent = Mats.Hex("2c3c62"), shoes = Mats.Hex("d9553a"), eye = Mats.Hex("4a86d0"),
                        top = 1 };
                    break;
                case 3:
                    l = new CharLook { skin = Mats.Hex("b8c4d0"), shirt = Mats.Hex("e2eaf0"), pants = Mats.Hex("5b6b80"),
                        hair = Mats.Hex("40d0ff"), accent = Mats.Hex("3cccff"), shoes = Mats.Hex("e2eaf0"), hand = Mats.Hex("9fb0c0"),
                        fore = Mats.Hex("6b7b90"), robot = true };
                    break;
                case 4:
                    l = new CharLook { skin = Mats.Hex("ffc6d2"), shirt = Mats.Hex("9c7cec"), pants = Mats.Hex("3ecbb4"),
                        hair = Mats.Hex("ee4a80"), accent = Mats.Hex("b48cff"), shoes = Mats.Hex("ffc6d2"), eye = Mats.Hex("5a2a5a"),
                        top = 2 };
                    break;
                case 5:
                    l = new CharLook { skin = Mats.Hex("ffd9c2"), shirt = Mats.Hex("5f88c4"), pants = Mats.Hex("5f88c4"),
                        hair = Mats.Hex("8a5030"), accent = Mats.Hex("5c8dff"), shoes = Mats.Hex("f04848"), fore = Mats.Hex("5f88c4"),
                        eye = Mats.Hex("6a8a3a"), top = 3 };
                    break;
                case 6:
                    l = new CharLook { skin = Mats.Hex("f0b090"), shirt = Mats.Hex("8cb453"), pants = Mats.Hex("8cb453"),
                        hair = Mats.Hex("e8803a"), accent = Mats.Hex("e0aa44"), shoes = Mats.Hex("6a707e"), hand = Mats.Hex("a0623c"),
                        fore = Mats.Hex("8cb453"), eye = Mats.Hex("4a90c0"), top = 3 };
                    break;
                case 7:
                    l = new CharLook { skin = Mats.Hex("ea6c56"), shirt = Mats.Hex("2fa49c"), pants = Mats.Hex("2fa49c"),
                        hair = Mats.Hex("7c52d4"), accent = Mats.Hex("ff6450"), shoes = Mats.Hex("ff9ac0"), hand = Mats.Hex("ffd93c"),
                        eye = Mats.Hex("f0b030"), top = 0 };
                    break;
                case 8:
                    l = new CharLook { skin = Mats.Hex("cfb0f2"), shirt = Mats.Hex("bfe23a"), pants = Mats.Hex("4a4270"),
                        hair = Mats.Hex("4c2f86"), accent = Mats.Hex("b8e23c"), shoes = Mats.Hex("f8f4ea"), hand = Mats.Hex("a883e0"),
                        fore = Mats.Hex("f8f4ea"), eye = Mats.Hex("f0a828"), top = 0 };
                    break;
                case 9:
                    l = new CharLook { skin = Mats.Hex("ffdbe4"), shirt = Mats.Hex("5a5ce0"), pants = Mats.Hex("f0dfb8"),
                        hair = Mats.Hex("62dcd8"), accent = Mats.Hex("ff7ab8"), shoes = Mats.Hex("ff7ab8"), fore = Mats.Hex("5a5ce0"),
                        eye = Mats.Hex("2ab0a8"), top = 2 };
                    break;
                case 10:
                    l = new CharLook { skin = Mats.Hex("ffd42e"), shirt = Mats.Hex("d8302c"), pants = Mats.Hex("d8302c"),
                        hair = Mats.Hex("fdfeff"), accent = Mats.Hex("ff4668"), shoes = Mats.Hex("ff8a24"), fore = Mats.Hex("d8302c"),
                        eye = Mats.Hex("6a4020"), top = 2 };
                    break;
                default:
                    l = new CharLook { skin = Mats.Hex("4f9c98"), shirt = Mats.Hex("d8ac68"), pants = Mats.Hex("4c4a60"),
                        hair = Mats.Hex("6e4c3c"), accent = Mats.Hex("d8a860"), shoes = Mats.Hex("7a5240"), fore = Mats.Hex("d8ac68"),
                        eye = Mats.Hex("f0d038"), top = 1 };
                    break;
            }
            l.hero = Clamp(i);
            return l;
        }

        /// <summary>Somebody from town: look > 0 = one with a name (Crowd.Named), 0 = the seed-th passer-by.</summary>
        public static CharLook NpcLook(int look, int seed = 0) => Of(look > 0 ? Crowd.Named(look) : Crowd.Walker(seed));

        public static CharLook Of(Person p)
        {
            float tall = p.body == "Toddler" ? 0.62f : p.body == "Kid" ? 0.74f : p.old ? 0.9f : 1f;
            return new CharLook { npc = p, height = tall * p.size, belly = p.belly, beard = p.beard, high = p.high, old = p.old };
        }

        public static CharRig Build(Transform parent, CharLook l, int layer)
        {
            if (l.npc != null) return NpcArt.Build(parent, l, layer);
            var rig = HeroArt.Build(parent, l, layer);
            rig.made = l;
            return rig;
        }

        // ---------------------------------------------------------------- body
        internal struct Ring
        {
            public float y, hw, dF, dB, ex;

            public Ring(float y, float hw, float dF, float dB, float ex = 2.5f)
            {
                this.y = y;
                this.hw = hw;
                this.dF = dF;
                this.dB = dB;
                this.ex = ex;
            }
        }

        /// <summary>A smooth body section lofted through superellipse rings (rounded-square cross sections with separate
        /// front and back depth). Each band between two rings gets its own colour and can be pushed out (belt, coat), and
        /// normals come from the whole grid so colour seams don't show as shading seams.</summary>
        internal static void Loft(MB mb, Ring[] r, Color32[] bandC, float[] inflate, int seg = 22, bool capBottom = false)
        {
            int n = r.Length;
            var P = new Vector3[n, seg + 1];
            for (int j = 0; j < n; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = (float)i / seg * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), sn = Mathf.Sin(a), e = 2f / r[j].ex;
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * r[j].hw;
                    float z = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), e) * (sn > 0 ? r[j].dF : r[j].dB);
                    P[j, i] = new Vector3(x, r[j].y, z);
                }
            var Nn = new Vector3[n, seg + 1];
            for (int j = 0; j < n; j++)
                for (int i = 0; i <= seg; i++)
                {
                    int ip = i == seg ? 1 : i + 1, im = i == 0 ? seg - 1 : i - 1;
                    var tu = P[j, ip] - P[j, im];
                    var tv = P[Mathf.Min(n - 1, j + 1), i] - P[Mathf.Max(0, j - 1), i];
                    var nn = Vector3.Cross(tv, tu).normalized;
                    if (nn.sqrMagnitude < 0.5f) nn = new Vector3(P[j, i].x, 0, P[j, i].z).normalized;
                    Nn[j, i] = nn;
                }
            for (int j = 0; j < n - 1; j++)
            {
                int st = mb.V.Count;
                float inf = inflate != null ? inflate[j] : 0f;
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i <= seg; i++)
                        mb.Vert(P[j + k, i] + Nn[j + k, i] * inf, Nn[j + k, i], new Vector2((float)i / seg, j + k), bandC[j]);
                for (int i = 0; i < seg; i++) mb.Quad(st + i, st + seg + 1 + i, st + seg + 2 + i, st + i + 1);
            }
            // a ledge wherever a pushed-out band ends, or one looks into the gap behind it
            for (int j = 0; inflate != null && j < n; j++)
            {
                float below = j > 0 ? inflate[j - 1] : 0f, above = j < n - 1 ? inflate[j] : 0f;
                if (Mathf.Abs(below - above) < 1e-4f) continue;
                bool up = below > above;
                var c = up ? bandC[j - 1] : bandC[j];
                var ln = up ? Vector3.up : Vector3.down;
                int st = mb.V.Count;
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i <= seg; i++)
                        mb.Vert(P[j, i] + Nn[j, i] * (k == 0 ? Mathf.Min(below, above) : Mathf.Max(below, above)), ln,
                            new Vector2((float)i / seg, j), c);
                for (int i = 0; i < seg; i++)
                {
                    int a = st + i, b = a + seg + 1;
                    if (up) mb.Quad(a, a + 1, b + 1, b); else mb.Quad(a, b, b + 1, a + 1);
                }
            }
            if (capBottom)
            {
                int st = mb.V.Count;
                var cc = new Vector3(0, r[0].y, (r[0].dF - r[0].dB) * 0.3f);
                mb.Vert(cc, Vector3.down, Vector2.zero, bandC[0]);
                for (int i = 0; i <= seg; i++) mb.Vert(P[0, i], Vector3.down, Vector2.zero, bandC[0]);
                for (int i = 0; i < seg; i++) mb.Tri(st, st + 1 + i, st + 2 + i);
            }
        }
    }
}
