using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum Sky : byte { Sunny, Cloudy, Fog, Rain }

    /// <summary>The town's clock and its weather. Both come from one number everybody shares, <see cref="Meta.hours"/> (hours since the
    /// midnight before day 1; the server's counts, World.TickClock). Light, sky and fog are worked out from it on every PC and handed to
    /// the shaders (TF_Outdoor.hlsl), which use them only under the open sky: in a room the light stays as its place set it.</summary>
    public static class DayTime
    {
        /// <summary>Game hours per real second: a day takes 24 minutes.</summary>
        public const float Pace = 1f / 60f;
        /// <summary>When the crew gets up.</summary>
        public const float Morning = 8f;

        /// <summary>Tests: a fixed hour / weather (-1 = as the clock says).</summary>
        public static float ForceHour = -1;
        public static int ForceSky = -1;
        /// <summary>How bright the day is outside (1 = as everywhere in the town).</summary>
        public static float Gain = 0.64f;

        public static float Hour => ForceHour >= 0 ? ForceHour : Meta.I != null ? Mathf.Repeat(Meta.I.hours, 24f) : 12f;
        /// <summary>A clock runs here: not on the title screen, not on the night jobs (they have a night of their own).</summary>
        public static bool Running => World.I != null && World.I.info != null && !Locations.IsNight(World.I.locId);

        /// <summary>0 by day, 1 when the street lamps are on.</summary>
        public static float Dark { get; private set; }
        public static float Rain { get; private set; }
        public static float Fog { get; private set; }
        public static float Clouds { get; private set; }
        /// <summary>Braking and steering on a wet road (1 = dry).</summary>
        public static float Grip => 1f - 0.28f * Rain;

        public static string Clock
        {
            get
            {
                int m = Mathf.FloorToInt(Hour * 60f / 5f) * 5;
                return m / 60 + ":" + (m % 60).ToString("00");
            }
        }

        public static string Glyph => Dark > 0.6f && Rain < 0.3f && Fog < 0.3f ? "night" : Rain > 0.3f ? "rain" : Fog > 0.3f ? "fog"
            : Clouds > 0.5f ? "cloud" : "sun";

        // ------------------------------------------------------------------ the clock
        /// <summary>The next morning at eight, seen from any hour.</summary>
        public static float NextMorning(float hours)
        {
            float day = Mathf.Floor(hours / 24f), h = hours - day * 24f;
            return (h < Morning - 1f ? day : day + 1f) * 24f + Morning;
        }

        /// <summary>Night jobs start late in the evening.</summary>
        public static float Tonight(float hours)
        {
            float day = Mathf.Floor(hours / 24f), h = hours - day * 24f;
            return h >= 22f || h < 4f ? hours : day * 24f + 22f;
        }

        // ------------------------------------------------------------------ the weather
        const float Spell = 3f;

        /// <summary>The weather of a spell of three hours; the first day is always fine.</summary>
        public static Sky SpellSky(int spell)
        {
            if (spell < 8) return Sky.Sunny;
            uint h = (uint)spell * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            float r = (h & 0xffff) / 65536f;
            bool early = spell % 8 == 1 || spell % 8 == 2; // (fog is a thing of the morning)
            return r < 0.2f ? Sky.Rain : r < 0.42f ? Sky.Cloudy : r < (early ? 0.62f : 0.45f) ? Sky.Fog : Sky.Sunny;
        }

        static void Weather(float hours)
        {
            float x = hours / Spell;
            int n = Mathf.FloorToInt(x);
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1f, x - n)); // (the last half hour turns into the next)
            Sky a = SpellSky(n), b = SpellSky(n + 1);
            if (ForceSky >= 0) { a = b = (Sky)ForceSky; }
            float Mix(System.Func<Sky, float> f) => Mathf.Lerp(f(a), f(b), k);
            Rain = Mix(s => s == Sky.Rain ? 1f : 0f);
            Fog = Mix(s => s == Sky.Fog ? 1f : 0f);
            Clouds = Mix(s => s == Sky.Sunny ? 0f : s == Sky.Cloudy ? 0.85f : 1f);
        }

        // ------------------------------------------------------------------ the light of an hour
        struct Key
        {
            public float h, sunK, stars, dark;
            public Color sun, sky, ground, top, hor, bot;
        }

        static Key K(float h, string sun, float sunK, string sky, string ground, string top, string hor, string bot, float stars, float dark) =>
            new Key { h = h, sunK = sunK, stars = stars, dark = dark, sun = Mats.Hex(sun), sky = Mats.Hex(sky), ground = Mats.Hex(ground),
                top = Mats.Hex(top), hor = Mats.Hex(hor), bot = Mats.Hex(bot) };

        // (noon = the light the town was built in)
        static readonly Key[] Keys =
        {
            K(0f, "9ca8d6", 0.3f, "46507a", "1e2236", "070b1c", "27345e", "0a0c16", 1f, 1f),
            K(4.8f, "9ca8d6", 0.3f, "4a547e", "22263a", "0c1430", "3a4674", "0e101c", 0.9f, 1f),
            K(6f, "ffb090", 0.55f, "8682ac", "4a4252", "47639f", "ffb892", "6a6070", 0.1f, 0.6f),
            K(7.5f, "ffe0ba", 1.1f, "a2aed0", "62564e", "5596e2", "f4e2d0", "8a98a8", 0f, 0f),
            K(10f, "fff0dc", 1.25f, "a8b8d8", "6a5a50", "4f9ae8", "cfe8ff", "8aa0b0", 0f, 0f),
            K(16.5f, "fff0dc", 1.25f, "a8b8d8", "6a5a50", "4f9ae8", "cfe8ff", "8aa0b0", 0f, 0f),
            K(18.3f, "ffd09a", 1.12f, "a89fbe", "6a5048", "4a86d4", "ffd6a6", "8a7a80", 0f, 0.05f),
            K(19.6f, "ff9860", 0.75f, "8a78aa", "4c3a48", "39488e", "ff966a", "5c4a60", 0.08f, 0.7f),
            K(20.7f, "948cc0", 0.32f, "565a88", "2a2a42", "151d44", "5e4c80", "1c1a2c", 0.6f, 1f),
            K(22f, "9ca8d6", 0.3f, "46507a", "1e2236", "070b1c", "27345e", "0a0c16", 1f, 1f),
            K(24f, "9ca8d6", 0.3f, "46507a", "1e2236", "070b1c", "27345e", "0a0c16", 1f, 1f),
        };

        static Key At(float h)
        {
            int i = 0;
            while (i < Keys.Length - 2 && Keys[i + 1].h <= h) i++;
            Key a = Keys[i], b = Keys[i + 1];
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.h, b.h, h));
            return new Key { h = h, sunK = Mathf.Lerp(a.sunK, b.sunK, k), stars = Mathf.Lerp(a.stars, b.stars, k), dark = Mathf.Lerp(a.dark, b.dark, k),
                sun = Color.Lerp(a.sun, b.sun, k), sky = Color.Lerp(a.sky, b.sky, k), ground = Color.Lerp(a.ground, b.ground, k),
                top = Color.Lerp(a.top, b.top, k), hor = Color.Lerp(a.hor, b.hor, k), bot = Color.Lerp(a.bot, b.bot, k) };
        }

        static Color Grey(Color c, float k, float bright)
        {
            float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            return Color.Lerp(c, new Color(g * 0.96f, g, g * 1.06f) * bright, k);
        }

        // ------------------------------------------------------------------ handing it to the shaders
        static readonly int day = Shader.PropertyToID("_TF_Day"), outSun = Shader.PropertyToID("_TF_OutSun"),
            outSky = Shader.PropertyToID("_TF_OutSky"), outGround = Shader.PropertyToID("_TF_OutGround"), tint = Shader.PropertyToID("_TF_OutTint"),
            fogCol = Shader.PropertyToID("_TF_FogCol"), horizon = Shader.PropertyToID("_TF_Horizon"), camOut = Shader.PropertyToID("_TF_CamOut"),
            lampN = Shader.PropertyToID("_TF_LampN");
        static bool on;

        /// <summary>No clock: the light is as the place set it.</summary>
        public static void Off()
        {
            Rain = Fog = Clouds = 0;
            Dark = 0;
            if (!on) return;
            on = false;
            Shader.SetGlobalVector(day, Vector4.zero);
            Shader.SetGlobalFloat(lampN, 0);
            Boot.ResetSun();
        }

        /// <summary>Every frame while a place is loaded.</summary>
        public static void Apply()
        {
            if (!Running) { Off(); return; }
            on = true;
            Weather(Meta.I.hours);
            float h = Hour;
            var k = At(h);
            float dull = Mathf.Max(Clouds * 0.75f, Fog, Rain);
            Dark = Mathf.Clamp01(k.dark + dull * 0.12f * (1f - k.dark));
            k.sun = Grey(k.sun, dull * 0.8f, 1f);
            k.sunK *= 1f - 0.45f * dull;
            k.sky = Grey(k.sky, dull * 0.6f, 1.06f);
            k.ground = Grey(k.ground, dull * 0.6f, 1.1f);
            k.top = Grey(k.top, dull * 0.85f, 1f - 0.12f * Rain);
            k.hor = Grey(k.hor, dull * 0.8f, 0.86f - 0.1f * Rain);
            k.top = Color.Lerp(k.top, k.hor, Mathf.Max(Fog * 0.9f, Rain * 0.7f, Clouds * 0.3f));

            // the sun goes round from the place's own noon: low and from the side in the evening, at night the moon comes back the same way
            float a = (h - 12f) / 24f * Mathf.PI * 2f;
            var e = Boot.SunEuler;
            float high = Mathf.Lerp(24f, Mathf.Clamp(e.x, 40f, 60f), 0.5f + 0.5f * Mathf.Cos(a * 2f));
            Boot.Sun.transform.rotation = Quaternion.Euler(high, e.y + 52f * Mathf.Sin(a), 0);
            Boot.SetSky(k.top, k.hor, k.bot, Mathf.Lerp(0.5f, 1f, Clouds), k.stars * (1f - dull));
            // (clouds are white at noon; they take the colour of the horizon in the evening, and grey on a dull day)
            Boot.SkyMat.SetColor("_CloudColor", Color.Lerp(Color.white, k.hor * 1.12f, Mathf.Max(Mathf.Min(1f, k.dark * 1.3f), dull * 0.9f)));
            float disc = Mathf.Clamp01(Mathf.Abs(k.stars - 0.35f) * 4f - 0.4f) * (1f - dull); // (it goes down as the sun and comes up as the moon)
            Boot.SetDisc(disc, k.sun, k.stars > 0.35f);

            var room = Boot.Sun.color.linear * Mathf.Max(0.02f, Boot.Sun.intensity);
            var o = k.sun.linear * (k.sunK * Gain);
            k.sky *= Gain;
            k.ground *= Gain;
            // (by day the ambient light is a plain number as everywhere else in the game; at night it goes down much further)
            k.sky = Color.Lerp(k.sky, k.sky.linear * 1.15f, k.dark);
            k.ground = Color.Lerp(k.ground, k.ground.linear * 1.15f, k.dark);
            Shader.SetGlobalVector(day, new Vector4(1, Dark, Rain, Mathf.Max(k.dark, dull * 0.65f)));
            Shader.SetGlobalVector(outSun, new Vector4(o.r / Mathf.Max(0.01f, room.r), o.g / Mathf.Max(0.01f, room.g), o.b / Mathf.Max(0.01f, room.b),
                Mathf.Clamp01(dull * 1.1f)));
            Shader.SetGlobalVector(outSky, k.sky);
            Shader.SetGlobalVector(outGround, k.ground);
            var noon = Keys[4];
            var lit = k.sky + o * 0.8f;
            var full = noon.sky + noon.sun.linear * (noon.sunK * 0.8f);
            Shader.SetGlobalVector(tint, new Vector4(lit.r / full.r, lit.g / full.g, lit.b / full.b, 1));
            var mist = k.hor.linear;
            Shader.SetGlobalVector(fogCol, new Vector4(mist.r, mist.g, mist.b, Fog * 0.036f + Rain * 0.0085f));
            Shader.SetGlobalVector(horizon, k.hor.linear);
            var cam = PlayerController.Cam != null ? PlayerController.Cam : Boot.Cam;
            Shader.SetGlobalFloat(camOut, cam != null && RoomMap.Inside(cam.transform.position) ? 0 : 1);
        }
    }
}
