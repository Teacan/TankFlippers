
namespace TF
{
    public static class Layers
    {
        public const int Default = 0;
        public const int Glass = 8;
        public const int Water = 9;
        public const int Player = 10;
        public const int Fish = 11;
        public const int Prop = 12;
        public const int ViewModel = 13;
        public const int Interact = 14;
        public const int LocalPlayer = 15;
        /// <summary>Invisible walls only players bump into (e.g. over a pond): no aim ray, prop or fish hits them.</summary>
        public const int PlayerBlock = 16;
        /// <summary>Customers, shoppers, visitors: aimed at like everything else, but they never push a player about.</summary>
        public const int Npc = 17;
        /// <summary>What stands or swims behind the glass of the cave (<see cref="SeaCave"/>): the lamps in there light only this, and
        /// those of the visitors' side only the rest.</summary>
        public const int Wet = 20;

        public static int M(params int[] layers)
        {
            int m = 0;
            foreach (var l in layers) m |= 1 << l;
            return m;
        }

        /// <summary>Everything the player physically collides with.</summary>
        public static int Solid => M(Default, Glass, Prop, Player, Interact, Npc);
        /// <summary>What tools aim at.</summary>
        public static int Aim => M(Default, Glass, Prop, Interact, Player, Npc);
        public static int AimNoGlass => M(Default, Prop, Interact, Player, Npc);
        /// <summary>Static level geometry: walls, floors, furniture, glass (what nothing may pass through).</summary>
        public static int World => M(Default, Glass);
        /// <summary>What a dropped or landing prop can rest on.</summary>
        public static int Ground => M(Default, Glass, Prop, Interact, Npc);
    }
}
