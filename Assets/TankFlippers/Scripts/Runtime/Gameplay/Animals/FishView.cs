using UnityEngine;

namespace TF
{
    /// <summary>Client-side fish visual. Position/heading are driven externally (simulation or network interpolation).</summary>
    public class FishView : MonoBehaviour
    {
        public FishSpecies species;
        public Renderer rend;
        public float size = 1f;
        public float swimSpeed01 = 0.3f;   // 0 idle .. 1 dashing
        public bool flopping;              // out of water
        public bool dead;
        public float pale;                 // sickness
        public float highlight;
        public float puff;                 // puffer inflate 0..1
        public bool viewModel;             // drawn on top (local player's net)
        /// <summary>A land animal in a net, a carrier or a box: it doesn't walk, a snake lies coiled up.</summary>
        public bool held;
        /// <summary>In a vivarium's pool: 5 = this animal swims, 6 = it runs across the water.</summary>
        public byte wet;
        /// <summary>The local player looks at this one (treatment): fades by itself, set it every frame.</summary>
        public float glow;
        SymptomView symptoms;
        Ailment ill;
        float illK, itchT = 2f;
        CritterView crit;
        MaterialPropertyBlock mpb;
        FishArt.FishVisual vis;
        float phase, flopT, curSpeed;
        public Transform model;
        /// <summary>Slower tail beats for the big ones (giant tanks).</summary>
        public float rate = 1f;

        public static FishView Create(FishSpecies s, Transform parent, float sizeMul = 1f)
        {
            var go = new GameObject("Fish_" + s.name);
            go.transform.SetParent(parent, false);
            go.layer = Layers.Fish;
            var fv = go.AddComponent<FishView>();
            fv.Init(s, sizeMul);
            return fv;
        }

        public void Init(FishSpecies s, float sizeMul)
        {
            species = s;
            vis = FishArt.Get(s);
            var m = new GameObject("Model");
            m.transform.SetParent(transform, false);
            m.layer = Layers.Fish;
            model = m.transform;
            size = s.length * sizeMul;
            model.localScale = Vector3.one * size;
            if (s.critter != null)
            {
                crit = CritterView.Attach(this, s, size);
                rend = crit.smr;
                mpb = new MaterialPropertyBlock();
                var cb = m.AddComponent<SphereCollider>();
                cb.isTrigger = true;
                float ex = 1f / model.localScale.x;
                cb.radius = Mathf.Clamp(size * 0.35f, 0.03f, 0.12f) * ex;
                cb.center = new Vector3(0, crit.Tall * 0.5f * ex, 0);
                return;
            }
            m.AddComponent<MeshFilter>().sharedMesh = vis.mesh;
            rend = m.AddComponent<MeshRenderer>();
            rend.sharedMaterials = vis.Mats;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var col = m.AddComponent<SphereCollider>();
            col.radius = 0.35f;
            col.isTrigger = true;
            mpb = new MaterialPropertyBlock();
            phase = Random.value * 10f;
        }

        /// <summary>A patient's symptoms: `cure` 0 = badly ill, 1 = healthy again.</summary>
        public void SetIll(Ailment a, float cure)
        {
            ill = cure >= 1f ? Ailment.None : a;
            illK = 1f - cure;
            if (ill == Ailment.None)
            {
                if (symptoms != null) Destroy(symptoms.gameObject);
                symptoms = null;
                return;
            }
            if (symptoms == null) symptoms = SymptomView.Attach(this, ill);
            symptoms.Set(cure);
        }

        /// <summary>Weak bones make it tremble.</summary>
        Vector3 Shiver() => ill != Ailment.Bone || dead ? Vector3.zero
            : new Vector3(Mathf.Sin(Time.time * 47f), 0, Mathf.Sin(Time.time * 39f + 1f)) * 0.0011f * illK * Mathf.Clamp01(Mathf.Sin(Time.time * 0.9f + species.id) + 0.6f);

        /// <summary>White spot itches: now and then it rolls over and rubs its side.</summary>
        float Itch(float dt)
        {
            if (ill != Ailment.Ich || dead) return 0f;
            itchT -= dt;
            if (itchT < -0.7f) itchT = Random.Range(2.5f, 7f);
            return itchT < 0f ? Mathf.Sin(-itchT / 0.7f * Mathf.PI * 3f) * 55f * Mathf.Clamp01(illK * 1.5f) : 0f;
        }

        float nomT;

        /// <summary>Just swallowed a bite: a little lunge and a full-cheeks pulse.</summary>
        public void Nom()
        {
            nomT = 1f;
            if (crit != null) crit.Nom();
        }

        /// <summary>The patches keep their own colour, whatever colour the animal has.</summary>
        void Paint()
        {
            mpb.SetFloat(Mats._Pale, 0f);
            symptoms.Follow(mpb);
        }

        void Update()
        {
            if (rend == null) return;
            float dt = Time.deltaTime;
            glow = Mathf.MoveTowards(glow, 0f, dt * 5f);
            float lit = Mathf.Max(highlight, glow * (0.75f + 0.25f * Mathf.Sin(Time.time * 7f))), wan = dead ? 1f : Mathf.Max(pale, illK * (ill == Ailment.None ? 0f : 0.3f));
            if (crit != null)
            {
                crit.Tick(dt);
                rend.GetPropertyBlock(mpb);
                mpb.SetFloat(Mats._Pale, wan);
                mpb.SetFloat(Mats._Highlight, lit);
                mpb.SetFloat(Mats._ViewModel, viewModel ? 1f : 0f);
                rend.SetPropertyBlock(mpb);
                if (symptoms != null) Paint();
                model.localRotation = Quaternion.Slerp(model.localRotation, dead ? Quaternion.Euler(0, 0, 180f)
                    : Quaternion.Euler(0, crit.Turn, 0), dt * (crit.Turn != 0 ? 14f : 4f));
                model.localPosition = Vector3.Lerp(model.localPosition, dead ? Vector3.up * crit.Tall * 0.9f : Vector3.zero, dt * 4f)
                    + Shiver();
                return;
            }
            curSpeed = Mathf.Lerp(curSpeed, swimSpeed01, dt * 4f);
            float amp = vis.swimAmp * (dead ? 0f : flopping ? 2.2f : Mathf.Lerp(0.6f, 1.5f, curSpeed));
            float spd = flopping ? 22f : Mathf.Lerp(5f, 16f, curSpeed) * rate;
            phase += dt * (flopping ? 1 : 0);
            rend.GetPropertyBlock(mpb);
            mpb.SetFloat(Mats._SwimAmp, amp);
            mpb.SetFloat(Mats._SwimFreq, vis.swimFreq);
            mpb.SetFloat(Mats._SwimSpeed, spd);
            mpb.SetFloat(Mats._SwimPhase, phase);
            mpb.SetFloat(Mats._FlapAmp, dead ? 0 : vis.flap);
            mpb.SetFloat(Mats._Pale, wan);
            mpb.SetFloat(Mats._Highlight, lit);
            mpb.SetFloat(Mats._ViewModel, viewModel ? 1f : 0f);
            rend.SetPropertyBlock(mpb);
            if (symptoms != null) Paint();

            // flop / dead poses
            if (flopping && !dead)
            {
                flopT += dt;
                float hop = Mathf.Abs(Mathf.Sin(flopT * 9f)) * 0.04f;
                model.localPosition = new Vector3(0, hop + size * 0.12f, 0);
                model.localRotation = Quaternion.Euler(0, Mathf.Sin(flopT * 5f) * 25f, 90f + Mathf.Sin(flopT * 13f) * 15f);
            }
            else if (dead)
            {
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(0, 0, 180f), dt * 2f);
                model.localPosition = Vector3.Lerp(model.localPosition, Vector3.zero, dt * 2f);
            }
            else
            {
                model.localPosition = Vector3.Lerp(model.localPosition, Vector3.zero, dt * 6f);
                float bank = Itch(dt);
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(0, 0, bank), dt * 6f);
            }
            bool puffer = species != null && species.behave == Behave.Puffer;
            if (puffer || nomT > 0)
            {
                nomT = Mathf.Max(0, nomT - dt * 4f);
                float k = Mathf.Sin(nomT * Mathf.PI);
                model.localScale = Vector3.Scale(Vector3.one * size * (puffer ? 1f + puff * 0.8f : 1f),
                    new Vector3(1f + k * 0.16f, 1f + k * 0.12f, 1f - k * 0.07f));
                if (!flopping && !dead && species != null) model.localPosition = new Vector3(0, 0, k * species.length * 0.1f);
            }
        }
    }
}
