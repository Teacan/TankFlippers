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
        CritterView crit;
        MaterialPropertyBlock mpb;
        FishArt.FishVisual vis;
        float phase, flopT, curSpeed, push, lastYaw, turn;
        bool yawKnown;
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

        float nomT;

        /// <summary>Just swallowed a bite: a little lunge and a full-cheeks pulse.</summary>
        public void Nom()
        {
            nomT = 1f;
            if (crit != null) crit.Nom();
        }

        /// <summary>The beat of the tail follows the way through the water: a fish gets about two thirds of its length further with every
        /// beat, beats hard to get going and glides with a still body when it slows down. It bends into its turns.</summary>
        void Swim(float dt, out float amp, out float bend)
        {
            float was = curSpeed;
            curSpeed = Mathf.Lerp(curSpeed, swimSpeed01, 1f - Mathf.Exp(-5f * dt));
            float yaw = transform.eulerAngles.y, d = yawKnown && dt > 0f ? Mathf.DeltaAngle(lastYaw, yaw) / dt : 0f;
            lastYaw = yaw;
            yawKnown = true;
            turn = Mathf.Lerp(turn, Mathf.Clamp(d, -400f, 400f), 1f - Mathf.Exp(-7f * dt));
            float gain = dt > 0f ? (curSpeed - was) / dt : 0f;
            push = Mathf.Lerp(push, Mathf.Clamp01(0.55f + gain * 2.2f + Mathf.Abs(turn) * 0.002f), 1f - Mathf.Exp(-6f * dt));
            amp = bend = 0f;
            if (dead) return;
            if (flopping)
            {
                amp = vis.swimAmp * 2.2f;
                phase = Mathf.Repeat(phase + 22f * dt, Mathf.PI * 4f);
                return;
            }
            amp = vis.swimAmp * Mathf.Lerp(0.3f, 1.5f, Mathf.Clamp01(curSpeed * 1.1f)) * Mathf.Lerp(0.35f, 1.15f, push);
            bend = vis.bend * Mathf.Clamp(turn / 200f, -1f, 1f);
            float L = Mathf.Max(0.03f, species.length), way = curSpeed * 1.6f * Mathf.Clamp(species.length * 1.6f, 0.06f,
                0.5f) * species.speed;
            float beat = Mathf.Clamp(Mathf.PI * 2f * way / (0.66f * L), 2.6f, 21f) * Mathf.Lerp(0.6f, 1.1f, push) * rate;
            phase = Mathf.Repeat(phase + beat * dt, Mathf.PI * 4f); // (4 pi: the wings of a ray beat half as fast)
        }

        void Update()
        {
            if (rend == null) return;
            float dt = Time.deltaTime;
            if (crit != null)
            {
                crit.Tick(dt);
                rend.GetPropertyBlock(mpb);
                mpb.SetFloat(Mats._Pale, dead ? 1f : pale);
                mpb.SetFloat(Mats._Highlight, highlight);
                mpb.SetFloat(Mats._ViewModel, viewModel ? 1f : 0f);
                rend.SetPropertyBlock(mpb);
                model.localRotation = Quaternion.Slerp(model.localRotation, dead ? Quaternion.Euler(0, 0, 180f)
                    : Quaternion.Euler(0, crit.Turn, 0), dt * (crit.Turn != 0 ? 14f : 4f));
                model.localPosition = Vector3.Lerp(model.localPosition, dead ? Vector3.up * crit.Tall * 0.9f : Vector3.zero, dt * 4f);
                return;
            }
            Swim(dt, out float amp, out float bend);
            rend.GetPropertyBlock(mpb);
            mpb.SetFloat(Mats._SwimAmp, amp);
            mpb.SetFloat(Mats._SwimFreq, vis.swimFreq);
            mpb.SetFloat(Mats._SwimSpeed, 0f);
            mpb.SetFloat(Mats._SwimPhase, phase);
            mpb.SetFloat(Mats._SwimBend, bend);
            mpb.SetFloat(Mats._FlapAmp, dead ? 0 : vis.flap);
            mpb.SetFloat(Mats._Pale, dead ? 1f : pale);
            mpb.SetFloat(Mats._Highlight, highlight);
            mpb.SetFloat(Mats._ViewModel, viewModel ? 1f : 0f);
            rend.SetPropertyBlock(mpb);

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
                float bank = Mathf.Clamp(-turn * 0.075f, -14f, 14f);
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(0, 0, bank), 1f - Mathf.Exp(-6f * dt));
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
