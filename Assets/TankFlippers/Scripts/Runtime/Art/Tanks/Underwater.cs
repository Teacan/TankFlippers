using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TF
{
    /// <summary>What a tiny diver sees and hears in a tank: a full-screen pass (TF_Underwater: fog over the in-water
    /// part of each view ray, caustics, light shafts, the surface from below), drifting specks around the camera and
    /// a low-pass filter on everything heard. The pass is a renderer feature added at runtime (so the renderer asset
    /// in the repo stays as it is) and switched on only while the local player is under water.</summary>
    public class Underwater : MonoBehaviour
    {
        public static Underwater I;
        /// <summary>0..1: how far the look has faded in (tests read it).</summary>
        public static float Amount => I != null ? I.blend : 0f;
        public static bool PassActive => feat != null && feat.isActive;

        static FullScreenPassRendererFeature feat;
        static ScriptableRendererData featOwner;
        Material mat;
        ParticleSystem motes;
        AudioLowPassFilter lowPass;
        float blend;
        static readonly int idW2L = Shader.PropertyToID("_UW_W2L"), idMin = Shader.PropertyToID("_UW_Min"),
            idMax = Shader.PropertyToID("_UW_Max"),
            idDeep = Shader.PropertyToID("_UW_Deep"), idShallow = Shader.PropertyToID("_UW_Shallow"),
            idLed = Shader.PropertyToID("_UW_Led"),
            idParams = Shader.PropertyToID("_UW_Params"), idDensity = Shader.PropertyToID("_Density");
        static readonly int idDeepC = Shader.PropertyToID("_DeepColor"), idShallowC = Shader.PropertyToID("_ShallowColor"),
            idMurkC = Shader.PropertyToID("_MurkColor"),
            idMurk = Shader.PropertyToID("_Murk"), idLit = Shader.PropertyToID("_Lit"), idLedC = Shader.PropertyToID("_LedColor");

        public static void Ensure(Camera cam)
        {
            if (I != null || cam == null) return;
            I = cam.gameObject.AddComponent<Underwater>();
        }

        void Start()
        {
            var sh = Resources.Load<Shader>("Shaders/TF_Underwater");
            if (sh == null) { Debug.LogWarning("[Underwater] shader missing"); return; }
            mat = new Material(sh) { name = "TF_UnderwaterMat", hideFlags = HideFlags.DontSave };
            AddFeature(mat);
            lowPass = gameObject.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = 22000f;
            lowPass.lowpassResonanceQ = 1.1f;
            lowPass.enabled = false;
        }

        static void AddFeature(Material m)
        {
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null) return;
            var list = asset.rendererDataList;
            for (int i = 0; i < list.Length; i++)
            {
                var rd = list[i];
                if (rd == null) continue;
                // only the default renderer draws the game camera
                feat = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feat.name = "TF Underwater";
                feat.hideFlags = HideFlags.DontSave;
                feat.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
                feat.requirements = ScriptableRenderPassInput.Depth;
                feat.fetchColorBuffer = true;
                feat.passMaterial = m;
                feat.SetActive(false);
                rd.rendererFeatures.Add(feat);
                rd.SetDirty();
                featOwner = rd;
                break;
            }
        }

        void OnDestroy()
        {
            // in the editor the renderer asset is the real one: take the runtime feature out again
            if (featOwner != null && feat != null) { featOwner.rendererFeatures.Remove(feat); featOwner.SetDirty(); }
            if (feat != null) Destroy(feat);
            feat = null;
            featOwner = null;
            if (I == this) I = null;
        }

        TankView LocalTank()
        {
            if (!PlayerController.Underwater || World.I == null) return null;
            var me = World.I.TinyOf(NetBoot.LocalId);
            if (me == null || me.state != World.TinyTank) return null;
            return World.I.tanks.TryGetValue(me.tank, out var t) && t.v != null ? t.v : null;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            var tv = LocalTank();
            bool on = tv != null;
            blend = Mathf.MoveTowards(blend, tv != null ? 1f : 0f, dt * 2.5f);
            if (feat != null && feat.isActive != on) feat.SetActive(on);
            if (lowPass != null)
            {
                bool lp = blend > 0.01f;
                if (lowPass.enabled != lp) lowPass.enabled = lp;
                lowPass.cutoffFrequency = Mathf.Lerp(22000f, 800f, Mathf.Sqrt(blend));
            }
            UpdateMotes(tv);
            if (!on || mat == null) return;

            // the shader works in metres: a giant tank's frame without its scale, the water box and the patterns scaled up instead
            float K = tv.K;
            var half = tv.spec.size * 0.5f * K;
            Shader.SetGlobalMatrix(idW2L, K > 1f ? Matrix4x4.TRS(tv.transform.position, tv.transform.rotation, Vector3.one).inverse
                : tv.transform.worldToLocalMatrix);
            Shader.SetGlobalVector(idMin, new Vector4(-half.x, tv.glassBottom * K, -half.z + tv.backInset * K, 0));
            Shader.SetGlobalVector(idMax, new Vector4(half.x, tv.WaterTopLocal * K, half.z, 0));
            var wm = tv.waterMat;
            Color deep = new Color(0.05f, 0.36f, 0.45f), shallow = new Color(0.4f, 0.82f, 0.85f), murkC = new Color(0.3f, 0.46f, 0.3f),
                led = Color.white;
            float murk = 0f, ledOn = 1f;
            if (wm != null)
            {
                deep = wm.GetColor(idDeepC);
                shallow = wm.GetColor(idShallowC);
                murkC = wm.GetColor(idMurkC);
                murk = wm.GetFloat(idMurk);
                ledOn = wm.GetFloat(idLit);
                led = wm.GetColor(idLedC);
            }
            // the water material's colours are thin washes over the room; under water they become the whole world
            deep = new Color(deep.r * 0.75f, deep.g * 0.8f, deep.b * 0.85f);
            shallow = new Color(Mathf.Lerp(shallow.r, 0.35f, 0.3f), shallow.g * 0.9f, shallow.b * 0.9f);
            deep = Color.Lerp(deep, murkC * 0.55f, murk);
            shallow = Color.Lerp(shallow, murkC, murk * 0.85f);
            float lit = Mathf.Clamp01(0.3f + 0.7f * Mathf.Max(ledOn, Boot.RoomLight * 0.75f));
            Shader.SetGlobalVector(idDeep, deep);
            Shader.SetGlobalVector(idShallow, shallow);
            Shader.SetGlobalVector(idLed, new Vector4(led.r, led.g, led.b, lit));
            Shader.SetGlobalVector(idParams, new Vector4(murk, K, 0.9f, K > 1f ? 1.3f : 1.7f));
            mat.SetFloat(idDensity, K > 1f ? 0.85f : 1.35f); // (per metre of a normal tank: the shader divides it by the pattern scale)
        }

        void UpdateMotes(TankView tv)
        {
            if (motes == null)
            {
                var go = new GameObject("UnderwaterMotes");
                go.transform.SetParent(transform, false);
                motes = go.AddComponent<ParticleSystem>();
                motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = motes.main;
                main.playOnAwake = false;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 400;
                main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.0005f, 0.003f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.0006f, 0.0018f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 1f, 0.95f, 0.55f),
                    new Color(0.75f, 0.9f, 0.7f, 0.35f));
                main.gravityModifier = 0f;
                var em = motes.emission;
                em.rateOverTime = 70f;
                var sh = motes.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.scale = new Vector3(0.3f, 0.18f, 0.3f);
                var noise = motes.noise;
                noise.enabled = true;
                noise.strength = 0.004f;
                noise.frequency = 0.6f;
                noise.scrollSpeed = 0.2f;
                var col = motes.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                          new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.7f),
                              new GradientAlphaKey(0, 1) });
                col.color = g;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = Mats.Particle(Tex.SoftCircle, false);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.minParticleSize = 0f;
            }
            float ms = tv != null && tv.Giant ? World.FullU * 0.75f : 1f; // a full-size diver: bigger specks over a bigger space
            if (tv != null && Mathf.Abs(motes.transform.localScale.x - ms) > 0.01f)
            {
                motes.Clear();
                motes.transform.localScale = Vector3.one * ms;
                var mm = motes.main;
                mm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            bool want = tv != null && blend > 0.5f;
            if (want && !motes.isPlaying) motes.Play();
            else if (!want && motes.isPlaying) motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
