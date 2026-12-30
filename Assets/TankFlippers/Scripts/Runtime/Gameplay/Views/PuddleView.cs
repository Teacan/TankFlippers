using UnityEngine;

namespace TF
{
    /// <summary>A puddle of spilled water on the floor: a flat, wobbly-edged blob drawn with the water shader. It grows
    /// to its size when water is added, shrinks while it is mopped up or dries, and makes a running player slip.</summary>
    public class PuddleView : MonoBehaviour
    {
        float radius, shown;
        bool drying;
        static float slipCd;
        static int slipFrame;
        static Material mat, mud;

        public static PuddleView Create(Transform parent, int id, bool dirty = false)
        {
            var mb = new MB();
            // wobbly outline from the id, so every peer draws the same puddle
            var rng = new System.Random(id * 7919 + 13);
            const int seg = 30;
            var white = new Color32(255, 255, 255, 255);
            float ph1 = (float)rng.NextDouble() * 6.28f, ph2 = (float)rng.NextDouble() * 6.28f, ph3 = (float)rng.NextDouble() * 6.28f;
            int c0 = mb.Vert(Vector3.zero, Vector3.up, new Vector2(0.5f, 0.5f), white);
            for (int i = 0; i <= seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                float r = 1f + 0.14f * Mathf.Sin(a * 2f + ph1) + 0.09f * Mathf.Sin(a * 3f + ph2) + 0.05f * Mathf.Sin(a * 5f + ph3);
                // uv.x = 0 at the rim: foam edge
                mb.Vert(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), Vector3.up, new Vector2(0f, 0.5f), white);
            }
            for (int i = 0; i < seg; i++) mb.Tri(c0, c0 + 2 + i, c0 + 1 + i);
            if (mat == null)
            {
                mat = Mats.Water();
                mat.renderQueue = 3001;
                mat.SetColor(Mats._ShallowColor, new Color(0.6f, 0.85f, 0.95f, 0.38f));
                mat.SetColor(Mats._DeepColor, new Color(0.3f, 0.6f, 0.78f, 0.55f));
                mat.SetColor("_FoamColor", new Color(0.92f, 1f, 1f, 0.55f));
                mat.SetFloat("_WaveAmp", 0f);
            }
            if (mud == null)
            {
                mud = Mats.Water();
                mud.renderQueue = 3001;
                mud.SetColor(Mats._ShallowColor, new Color(0.52f, 0.46f, 0.26f, 0.6f));
                mud.SetColor(Mats._DeepColor, new Color(0.3f, 0.27f, 0.14f, 0.8f));
                mud.SetColor("_FoamColor", new Color(0.72f, 0.7f, 0.5f, 0.6f));
                mud.SetFloat("_WaveAmp", 0f);
            }
            var go = Mats.MakeObj("Puddle_" + id, mb.ToMesh("puddle"), dirty ? mud : mat, parent, false);
            go.layer = Layers.Water;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pv = go.AddComponent<PuddleView>();
            go.transform.localRotation = Quaternion.Euler(0, rng.Next(360), 0);
            go.transform.localScale = new Vector3(0.001f, 1, 0.001f);
            return pv;
        }

        /// <summary>Position (root-local, on the floor) and target radius.</summary>
        public void Set(Vector3 localPos, float r)
        {
            transform.localPosition = localPos + Vector3.up * 0.006f;
            radius = r;
            drying = false;
        }

        /// <summary>Mopped up or dried out: shrinks away, then removes itself.</summary>
        public void Dry() { drying = true; radius = 0; }

        void Update()
        {
            float dt = Time.deltaTime;
            shown = Mathf.MoveTowards(shown, radius, dt * (radius > shown ? 1.6f : 0.6f) * Mathf.Max(0.3f, Mathf.Abs(radius - shown) * 4f));
            float s = Mathf.Max(0.001f, shown);
            transform.localScale = new Vector3(s, 1, s);
            if (drying && shown <= 0.002f) { Destroy(gameObject); return; }
            if (!drying) Slip(dt);
        }

        /// <summary>The local player running through a puddle may slip (a little hop and a yelp, never a fall through the floor).</summary>
        void Slip(float dt)
        {
            var pc = PlayerController.I;
            if (pc == null || shown < 0.15f) return;
            if (slipFrame != Time.frameCount) { slipFrame = Time.frameCount; slipCd -= dt; }
            var p = pc.transform.position;
            var d = p - transform.position;
            d.y = 0;
            if (Mathf.Abs(p.y - transform.position.y) > 0.3f || d.magnitude > shown * 0.85f) return;
            if (slipCd > 0 || pc.Speed < 4.2f || VanDrive.Seated || CartDrive.Seated) return;
            if (Random.value > dt * 3.5f) return;
            slipCd = 4f;
            var fwd = pc.transform.forward;
            fwd.y = 0;
            pc.Knock(fwd.normalized * 2.4f + Vector3.up * 2.6f);
            CamShake.Add(0.35f);
            Sfx.At(SfxId.Splash, p, 0.7f, 1.3f);
            Fx.Splash(p + Vector3.up * 0.05f, Vector3.up, 10);
            HUD.Toast("Whoa! Slippery floor. Mop that puddle up!", ToastKind.Warn);
        }
    }
}
