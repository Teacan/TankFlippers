using UnityEngine;

namespace TF
{
    /// <summary>One wallpaper or floor you can buy for the shop.</summary>
    public class ShopLook
    {
        public string name, desc;
        public int price, level;
        public Motif motif;
        public Color a, b, c;
        /// <summary>Metres one repeat covers.</summary>
        public float tile;
        /// <summary>Colour of skirting, window frames and door frames that goes with it (walls only).</summary>
        public Color trim;
        public float gloss;
    }

    /// <summary>The shop's interior: four surfaces (walls and floor of the sales room, walls and floor of the workshop at the
    /// back), each with its own catalogue. What is bought and what is up lives in <see cref="Meta.look"/> /
    /// <see cref="Meta.lookOwned"/>; index 0 is what Barnaby left behind.</summary>
    public static class ShopLooks
    {
        public const int SalesWall = 0, SalesFloor = 1, BackWall = 2, Parts = 4;
        public static readonly string[] PartNames = { "Shop walls", "Shop floor", "Back walls", "Back floor" };

        static ShopLook L(string name, int price, int level, Motif m, string a, string b, string c, float tile, string trim, float gloss, string desc) =>
            new ShopLook { name = name, price = price, level = level, motif = m, a = Mats.Hex(a), b = Mats.Hex(b), c = Mats.Hex(c), tile = tile, trim = Mats.Hex(trim), gloss = gloss, desc = desc };

        static ShopLook[][] all;
        public static ShopLook[][] All => all ??= new[]
        {
            new[]
            {
                L("Barnaby's Waves", 0, 0, Motif.None, "bfe6e8", "9fd4d8", "9fd4d8", 0.91f, "2f8fb0", 0, "He put it up himself in 1974. Mostly straight."),
                L("Bubble Bath", 80, 1, Motif.Bubbles, "bfe9f2", "dcf6fa", "5fbcd6", 1.5f, "3f9fc0", 0, "Bubbles all the way up. Popping not included."),
                L("School's Out", 120, 1, Motif.FishSchool, "fdf1d8", "3fa7c4", "ff7f5a", 1.5f, "2f8fa8", 0, "Eleven fish swim right. One had other plans."),
                L("Captain's Stripe", 160, 2, Motif.Stripes, "f6f1e4", "2f4f86", "e8b548", 1.35f, "2b4676", 0, "Makes any shop look seaworthy. And slimmer."),
                L("Coral Garden", 200, 2, Motif.Coral, "fdeee4", "ff8f86", "f2a65a", 1.5f, "e07a72", 0, "Pink, frilly and not at all endangered."),
                L("Grumpy Puffers", 240, 3, Motif.Puffers, "ffe9a8", "f0a63c", "ef7f4e", 1.3f, "c9782a", 0, "They judge your prices so your customers don't have to."),
                L("Kelp Forest", 280, 3, Motif.Kelp, "d3ecd2", "3f8f62", "ffffff", 1.4f, "3d7d58", 0, "Sways if you look at it long enough. Please sit down."),
                L("Retro '87", 320, 4, Motif.Retro, "fbe3ea", "2fb5b0", "ff6f91", 1.4f, "3aa7a4", 0, "The arcade closed. The wallpaper refused."),
                L("Mermaid Scales", 420, 5, Motif.Scales, "3aa6a8", "7a6fc4", "f0d58a", 1.1f, "2f7f8c", 0, "Ethically sourced. She had plenty."),
                L("Starry Deep", 520, 6, Motif.Stars, "1f2f5c", "3b5aa6", "ffe08a", 1.7f, "31497f", 0, "The night sky, or the deep sea. Nobody has checked."),
                L("Old Money Damask", 700, 7, Motif.Damask, "1f5a4c", "2f7a66", "e0b95c", 1.1f, "8a6a34", 0, "For shops that say 'purveyor'. The fish are kissing."),
                L("Treasure Map", 900, 8, Motif.Map, "f0dcae", "d9b878", "7a5232", 2.1f, "8a5f38", 0, "X marks the spot. The spot is behind the shelf."),
            },
            new[]
            {
                L("Old Checker", 0, 0, Motif.None, "e8e0d0", "c8bca8", "888888", 0.77f, "ffffff", 0.2f, "Has seen a lot of spilled water. Tells no one."),
                L("Honey Planks", 90, 1, Motif.Planks, "e2ae68", "cf9450", "8f5c2c", 1.6f, "ffffff", 0.05f, "Warm boards that creak only when a customer can hear."),
                L("Pool Tiles", 130, 1, Motif.PoolTiles, "7fd6e4", "4fb8d2", "eafafc", 1.5f, "ffffff", 0.25f, "No running, no diving, no lifeguard."),
                L("Diner Checker", 170, 2, Motif.Checker, "f4f1ea", "d8464a", "e8e2d8", 1.6f, "ffffff", 0.25f, "Comes with a sudden craving for milkshakes."),
                L("Terrazzo", 220, 3, Motif.Terrazzo, "f3eee4", "ff9a86", "5fb7b2", 1.4f, "ffffff", 0.2f, "Crumbs, but on purpose."),
                L("Honeycomb Tiles", 260, 3, Motif.Hexagons, "f5efe2", "f2b84b", "cfc4ae", 1.3f, "ffffff", 0.2f, "Six sides. The bees took us to court and lost."),
                L("Beach Sand", 300, 4, Motif.Sand, "f3dfae", "e2c488", "ff9d7a", 1.9f, "ffffff", 0f, "Looks like sand, doesn't end up in your socks."),
                L("Herringbone Oak", 380, 5, Motif.Herringbone, "c98d54", "a86d3a", "6d4424", 1.5f, "ffffff", 0.08f, "Named after a fish. Of course we carry it."),
                L("Ocean Carpet", 420, 5, Motif.Carpet, "2f6f9a", "5aa8cf", "f0d58a", 1.8f, "ffffff", 0f, "Soft waves underfoot. Spill something and it's authentic."),
                L("Koi Pond", 650, 7, Motif.Koi, "2f8f9c", "56b8bc", "ff7a3c", 2.4f, "ffffff", 0.3f, "They follow your steps. That's the rumour, anyway."),
                L("Doubloons", 900, 8, Motif.Coins, "ffd65a", "e8a62e", "ffffff", 1.6f, "ffffff", 0.3f, "Swim in money. Walking will do."),
            },
            new[]
            {
                L("Bare Plaster", 0, 0, Motif.None, "d8d0c4", "c8bcb0", "c8bcb0", 0.91f, "6a5a4a", 0, "Beige. It was on sale."),
                L("Raw OSB", 60, 1, Motif.Osb, "e8c88e", "cfa45e", "f3dfb4", 1.4f, "8a6a42", 0, "Unfinished on purpose. That's what we tell people."),
                L("Pegboard", 110, 2, Motif.Pegboard, "d8b07a", "c79a60", "4a3422", 1.2f, "6f5236", 0, "Holes for a thousand tools. You own nine."),
                L("Loft Brick", 160, 2, Motif.Brick, "c4694c", "a9523a", "d9cdbd", 1.3f, "4a4440", 0, "Instantly doubles the price of your coffee."),
                L("Subway Tile", 220, 3, Motif.Subway, "f4f6f4", "8fd0cc", "bcc8c6", 1.2f, "4f8f92", 0.25f, "Wipes clean. You of all people will love that."),
                L("Corrugated Steel", 260, 4, Motif.Corrugated, "b4c0c8", "b8683c", "ffffff", 1.4f, "5f6a74", 0.2f, "Sounds wonderful in the rain. Shame about the roof."),
                L("Blueprints", 380, 5, Motif.Blueprint, "2c5f9e", "ffd46a", "dcecff", 1.8f, "24497c", 0, "Barnaby's inventions. Two of them worked."),
                L("Ship's Hull", 520, 6, Motif.Hull, "5f8a94", "4a727e", "b8623a", 1.9f, "39545e", 0.15f, "Riveting."),
            },
            new[]
            {
                L("Cold Concrete", 0, 0, Motif.None, "8a8a8a", "6a6a6a", "6a6a6a", 0.77f, "ffffff", 0.05f, "Grey, cold and honest."),
                L("Rough Planks", 70, 1, Motif.RoughPlanks, "b98a5a", "9c7044", "4e3522", 1.6f, "ffffff", 0f, "Every splinter has a story. You'll hear them all."),
                L("Anti-Slip Green", 110, 2, Motif.AntiSlip, "4f8f68", "3c7453", "f2c230", 1.6f, "ffffff", 0f, "Rated for workshops, wet docks and clumsy friends."),
                L("Rubber Studs", 150, 2, Motif.Studs, "3c4652", "4f5c6a", "ffffff", 1.2f, "ffffff", 0.1f, "Every dropped fish bounces."),
                L("Checker Plate", 210, 3, Motif.CheckerPlate, "aab4bc", "d3dade", "ffffff", 1.2f, "ffffff", 0.3f, "Clank, clank, clank. You're a professional now."),
                L("Drain Grating", 260, 4, Motif.Grating, "98a4ac", "c8d2d8", "ff8a4a", 1.4f, "ffffff", 0.2f, "Water goes down. So do screws. All of them."),
                L("Blue Epoxy", 340, 5, Motif.Epoxy, "2f6fa8", "4f9fd0", "bfe6ff", 2.2f, "ffffff", 0.45f, "So shiny you can check your moustache in it."),
                L("Paint Party", 420, 6, Motif.Paint, "e9e4da", "ff6f6a", "3fa7d8", 2.0f, "ffffff", 0.1f, "Someone had a great time. Someone else had to sell it."),
            },
        };

        public static ShopLook Get(int part, int idx)
        {
            var l = All[part];
            return idx >= 0 && idx < l.Length ? l[idx] : l[0];
        }

        /// <summary>The picture on the card.</summary>
        public static Texture2D Swatch(int part, int idx)
        {
            var l = Get(part, idx);
            if (l.motif != Motif.None) return LookTex.Get(l, 256);
            return part == SalesWall ? Tex.Wallpaper(l.a, l.b, 3, 1)
                : part == BackWall ? Tex.Wallpaper(l.a, l.b, 0, 1)
                : part == SalesFloor ? Tex.Tiles(l.a, l.b, l.c, 4, true)
                : Tex.Noisy(l.a, l.b, 3f, 7, "concrete");
        }

        static readonly int[] shown = new int[Parts];

        /// <summary>Puts what's up in the shop into a room style (0 = sales room, 1 = the back).</summary>
        public static void Style(RoomStyle st, int room)
        {
            int w = Meta.I.look[room * 2], f = Meta.I.look[room * 2 + 1];
            var wl = Get(room * 2, w);
            var fl = Get(room * 2 + 1, f);
            shown[room * 2] = w;
            shown[room * 2 + 1] = f;
            st.trim = wl.trim;
            st.wallLook = wl.motif == Motif.None ? null : wl;
            st.floorLook = fl.motif == Motif.None ? null : fl;
        }

        /// <summary>Someone changed the wallpaper or the floor: repaint the rooms where they stand (every peer).</summary>
        public static void Refresh(LocInfo info)
        {
            if (info == null || info.lookRooms[0] == null) return;
            bool any = false;
            for (int room = 0; room < 2; room++)
            {
                if (shown[room * 2] == Meta.I.look[room * 2] && shown[room * 2 + 1] == Meta.I.look[room * 2 + 1]) continue;
                bool wall = shown[room * 2] != Meta.I.look[room * 2];
                var go = info.lookRooms[room];
                if (go == null) continue;
                EnvArt.Repaint(go, info.lookStyles[room], () => Style(info.lookStyles[room], room));
                any = true;
                var c = go.transform.TransformPoint(new Vector3(0, wall ? 1.6f : 0.1f, room == 0 ? 0f : -7.7f));
                for (int i = 0; i < 6; i++)
                {
                    var p = go.transform.TransformPoint(new Vector3(-6.2f + i * 2.5f, wall ? 1.2f + 0.7f * (i % 3) : 0.15f, room == 0
                        ? (wall ? -4.6f : -3f + (i * 37 % 7))
                        : (wall ? -9.8f : -9.5f + (i * 13 % 4))));
                    Fx.Sparkle(p, 5);
                    if (!wall) Fx.Dust(p, Vector3.up, new Color(0.9f, 0.86f, 0.78f), 5);
                }
                Sfx.At(SfxId.Whoosh, c, 1f, 0.8f);
                Sfx.At(SfxId.Ding, c, 0.8f);
            }
            if (any) CamShake.Add(0.08f);
        }
    }

    public partial class World
    {
        void BuyLook(ulong from, int part, int idx)
        {
            if (part >= ShopLooks.Parts || idx >= ShopLooks.All[part].Length) return;
            var m = Meta.I;
            var l = ShopLooks.All[part][idx];
            if (m.look[part] == idx) return;
            if ((m.lookOwned[part] & (1 << idx)) == 0)
            {
                if (l.level > m.Level) { S_Toast("Requires level " + l.level + ".", ToastKind.Warn, from); return; }
                int cost = m.Price(l.price);
                if (m.money < cost) { S_Toast("Not enough money!", ToastKind.Bad, from); return; }
                m.money -= cost;
                S_Stat(Stat.Spent, cost);
                m.lookOwned[part] |= 1 << idx;
                S_Toast(l.name + (locId == 0 ? " is up! Looking good." : " will be up when you get home."), ToastKind.Money);
            }
            else S_Toast(l.name + " is back up.", ToastKind.Good);
            m.look[part] = (byte)idx;
            S_Meta();
        }
    }
}
