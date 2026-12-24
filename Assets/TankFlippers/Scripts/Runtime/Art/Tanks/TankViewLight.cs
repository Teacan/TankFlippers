using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The lamp in the hood.</summary>
    public partial class TankView
    {
        // ------------------------------------------------------------------ runtime state
        // ------------------------------------------------------------------ LED hood light
        /// <summary>The light bar (a model one metre long) lies across the rim from side to side: exactly as long as the tank is
        /// wide where it lies, never over the edge. `o` = the outline of an unusual shape.</summary>
        static Vector3 LightScale(Vector3 s, List<Vector2> o)
        {
            float d = Mathf.Clamp(s.z / 0.45f, 0.6f, 2.5f), half = s.x * 0.5f;
            if (o != null)
            {
                float e = 0.08f * d;
                half = Mathf.Min(TankShape.HalfWidth(o, -e), Mathf.Min(TankShape.HalfWidth(o, 0), TankShape.HalfWidth(o, e)));
            }
            return new Vector3(half * 2f + 0.03f, 1, d);
        }

        Light led;
        Texture2D[] ledCookies;
        Renderer screen;
        float screenLit = -1f;
        MaterialPropertyBlock screenMpb;
        static readonly int _EmissionColor = Shader.PropertyToID("_EmissionColor");
        bool ledOn, ledKnown;
        Color ledCol = Color.white;
        float ledK = 1f, ledShown = -1f, ledFlick;
        static readonly int _Lit = Shader.PropertyToID("_Lit"), _LedColor = Shader.PropertyToID("_LedColor");

        /// <summary>Whether a working LED is plugged into this tank (World derives it from the equipment).</summary>
        public void SetLed(bool on, Color c, float k)
        {
            if (!ledKnown) { ledKnown = true; ledShown = on ? 1f : 0f; } // already on when you arrive
            else if (on && !ledOn) ledFlick = 0.35f;                     // plugged in: a little start-up flicker
            ledOn = on;
            if (on) { ledCol = c; ledK = k; }
        }

        public bool LedOn => ledOn;
        /// <summary>A glowing coral grows in here: the water never goes fully dark.</summary>
        public bool plantGlow;
        // test switches
        public static bool NoCookie;
        public static float LedBoost = 1f;

        void UpdateLed()
        {
            if (spec.Pond || !ledKnown) return; // ponds are lit by the sky
            float target = ledOn ? 1f : 0f;
            if (ledShown < 0) ledShown = target;
            ledShown = Mathf.MoveTowards(ledShown, target, Time.deltaTime * (ledOn ? 2.5f : 4f));
            float shown = ledShown;
            if (ledFlick > 0) { ledFlick -= Time.deltaTime; shown *= (Mathf.Sin(ledFlick * 70f) > -0.2f ? 1f : 0.15f); }
            float depth = spec.size.y + 0.02f;
            if (shown > 0.001f && led == null)
            {
                var go = new GameObject("LedLight");
                go.transform.SetParent(transform, false);
                float up = Giant ? depth * 0.5f : 0f; // (a floodlight high above a giant tank)
                go.transform.localPosition = new Vector3(0, glassBottom + depth + up, 0);
                go.transform.localRotation = Quaternion.Euler(90, 0, 0);
                led = go.AddComponent<Light>();
                led.type = LightType.Spot;
                led.shadows = LightShadows.None;
                led.renderMode = LightRenderMode.ForcePixel;
                led.spotAngle = TankLight.SpotAngle(spec.size, depth + up);
                led.innerSpotAngle = led.spotAngle * 0.8f;
                led.range = (depth + up + 0.35f) * K;
                ledCookies = TankLight.Cookies(spec.size);
            }
            if (led != null)
            {
                bool on = shown > 0.001f;
                if (led.enabled != on) led.enabled = on;
                // inverse-square falloff: scale with depth so a deep tank's gravel gets as much light as a nano's
                // the toon shader caps distance falloff at 1 and side faces get a third: in a dark room the LED has
                // to carry the whole tank
                led.intensity =
                    shown * ledK * Mathf.Lerp(3.6f, 1.4f, Boot.RoomLight) * LedBoost * (Giant ? depth * 0.5f * K * depth * 0.5f * K : 1f); // (falloff doesn't scale with the tank)
                led.color = ledCol;
                led.cookie = NoCookie ? null : ledCookies[(int)(Time.time * 9f + index * 3) % TankLight.Frames];
            }
            if (screen != null && screenLit != shown)
            {
                // the light screen behind the glass goes on and off with the lamp
                screenLit = shown;
                if (screenMpb == null) screenMpb = new MaterialPropertyBlock();
                screenMpb.SetColor(_EmissionColor, Color.Lerp(ledCol, Color.white, 0.6f) * (shown * 0.62f));
                screen.SetPropertyBlock(screenMpb);
            }
            if (waterMat != null)
            {
                float lit = plantGlow ? Mathf.Max(shown, 0.6f) : shown;
                waterMat.SetFloat(_Lit, lit);
                var glow = ledCol * shown * ledK;
                if (plantGlow) glow += new Color(0.5f, 0.25f, 0.8f) * 0.6f * (1f - shown * 0.5f);
                waterMat.SetColor(_LedColor, glow);
            }
        }
    }
}
