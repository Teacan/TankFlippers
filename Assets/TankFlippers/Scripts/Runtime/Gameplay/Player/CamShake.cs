using UnityEngine;

namespace TF
{
    /// <summary>Knocks and rumble: anything may add to it, the camera and the gamepad feel it.</summary>
    public static class CamShake
    {
        public static float trauma;

        public static void Add(float t)
        {
            trauma = Mathf.Clamp01(trauma + t * Options.Shake);
            PadCursor.Rumble(t * 1.6f * Mathf.Max(0.35f, Options.Shake));
        }

        public static Vector3 Offset(float dt, out Vector3 rot)
        {
            trauma = Mathf.Max(0, trauma - dt * 1.6f);
            float s = trauma * trauma;
            float t = Time.time * 25f;
            rot = new Vector3((Mathf.PerlinNoise(t, 1) - 0.5f) * 6f, (Mathf.PerlinNoise(t, 2) - 0.5f) * 6f,
                (Mathf.PerlinNoise(t, 3) - 0.5f) * 8f) * s;
            return new Vector3(Mathf.PerlinNoise(t, 4) - 0.5f, Mathf.PerlinNoise(t, 5) - 0.5f, 0) * 0.12f * s;
        }
    }
}
