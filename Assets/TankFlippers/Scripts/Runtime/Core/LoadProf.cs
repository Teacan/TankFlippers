using System.Diagnostics;
using System.Text;

namespace TF
{
    /// <summary>Where the time goes while a location is built (one log line per trip: "[TF] Load ...").</summary>
    public static class LoadProf
    {
        static readonly Stopwatch sw = new Stopwatch();
        static double last;
        static readonly StringBuilder sb = new StringBuilder();
        static bool on;
        /// <summary>Totals over all meshes built since Begin.</summary>
        public static double meshMs, fightMs;
        public static int meshes, verts;
        /// <summary>Totals since the game began: dirt masks and fish models made for the first time.</summary>
        public static double maskMs, fishMs;
        public static double Clock => UnityEngine.Time.realtimeSinceStartupAsDouble * 1000.0;
        public static double Now => sw.Elapsed.TotalMilliseconds;
        /// <summary>The slow steps of the build behind the title screen (tests print them): what, how long.</summary>
        public static readonly System.Collections.Generic.List<(string what, float ms)> slow =
            new System.Collections.Generic.List<(string, float)>();

        public static void Begin()
        {
            sw.Restart();
            last = 0;
            sb.Clear();
            on = true;
            meshMs = fightMs = 0;
            meshes = verts = 0;
        }

        public static void Mark(string what)
        {
            if (!on) return;
            double t = sw.Elapsed.TotalMilliseconds;
            if (t - last >= 4) sb.Append(' ').Append(what).Append(' ').Append((int)(t - last));
            last = t;
        }

        public static void End(string what)
        {
            if (!on) return;
            on = false;
            UnityEngine.Debug.Log("[TF] Load " + what + ": " + (int)sw.Elapsed.TotalMilliseconds + " ms |" + sb + " | meshes " + meshes
                + ", " + verts / 1000 + "k verts, upload " + (int)meshMs + " ms, z-fight pass " + (int)fightMs + " ms");
        }
    }
}
