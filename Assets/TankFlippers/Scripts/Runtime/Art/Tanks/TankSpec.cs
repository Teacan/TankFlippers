using UnityEngine;

namespace TF
{
    public class TankSpec
    {
        public Vector3 size = new Vector3(1.0f, 0.5f, 0.45f); // inner glass box (w, h, d)
        public int frame;       // 0 black, 1 wood, 2 chrome, 3 gold ornate, 4 industrial, 5 neon scifi, 6 white modern
        public int stand = 1;   // 0 none, 1 wood cabinet, 2 metal stand, 3 ornate, 4 concrete plinth
        public float standHeight = 0.75f;
        public Water water = Water.Fresh;
        public int substrate;   // 0 gravel mix, 1 sand, 2 black, 3 neon, 4 white sand, 5 dark mud
        public int background;  // 0 none, 1 blue gradient, 2 rock wall, 3 black, 4 jungle, 5 space
        public int seed = 1;
        public bool glassBottomVisible;
        /// <summary>Footprint shape (TankShape: 0 classic box, bow front, round, hexagon, ...). Saved in the frame byte's high
        /// bits.</summary>
        public int shape;
        /// <summary>frame 7 = a sunken garden pond: stone edge instead of glass, opaque liner walls, no stand.</summary>
        public bool Pond => frame == 7;
        /// <summary>frame 8 = a pen of the Reef Nursery (SeaPen): it stands in the sea, glass in front and rock all round.</summary>
        public bool Pen => frame == SeaPen.Frame;
        /// <summary>Theme-park tanks: the whole tank (glass, frame, gravel, rocks, decor, fish, water) is a normal one scaled up by
        /// this factor (2..15, 0 = normal size). `size` and everything else in tank space stays in the usual aquarium
        /// measures, so dirt, fish and job logic work unchanged; a full-size person is to it what a tiny diver is to a
        /// living-room tank. Saved in the stand byte's high bits.</summary>
        public int big;
        public float K => big > 1 ? big : 1f;
        /// <summary>A vivarium's ground (VivShape: 0 = no pool, 1 shore in front, 2 at the side, 3 a brook, 4 an island) and whether its
        /// pool is brackish. Only together with Water.Land. Saved in the last byte of the spec.</summary>
        public int viv;
        public bool brack;
        /// <summary>The inner glass box in real metres.</summary>
        public Vector3 WorldSize => size * K;
    }
}
