using UnityEngine;

namespace TF
{
    /// <summary>The fish-shaped plaque by the shop's door: OPEN on one side, CLOSED on the other, [E] turns it (Meta.closed). One hangs
    /// inside and one outside, and the neon in the window goes with them.</summary>
    public class ShopSign : MonoBehaviour
    {
        static readonly int _GlowStrength = Shader.PropertyToID("_GlowStrength"), _BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color GlassOff = new Color(0.42f, 0.4f, 0.46f);
        Transform plaque;
        MeshRenderer neon;
        MaterialPropertyBlock mpb;
        bool closed;
        /// <summary>How far it has turned (0 = OPEN, 1 = CLOSED), how it dangles on its cord after that, and the neon's light.</summary>
        float turn, sway, swayV, lit = -1f, flick;

        public bool SaysClosed => turn > 0.5f;

        /// <summary>`at` = the nail in the wall, `yaw` = the way its front looks.</summary>
        public static ShopSign Hang(Transform root, Vector3 at, float yaw)
        {
            var go = new GameObject("OpenSign") { layer = Layers.Interact };
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Mats.MakeObj("Nail", BlendArt.Mesh("TSignNail"), Mats.Vertex, go.transform);
            var s = go.AddComponent<ShopSign>();
            s.plaque = Mats.MakeObj("Plaque", BlendArt.Mesh("TShopSign"), Mats.Vertex, go.transform).transform;
            Word(s.plaque, "OPEN", 0);
            Word(s.plaque, "CLOSED", 180);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, -0.24f, 0.05f);
            bc.size = new Vector3(0.78f, 0.6f, 0.1f);
            go.AddComponent<Interact>().kind = IK.OpenSign;
            return s;
        }

        static void Word(Transform t, string text, float yaw)
        {
            var at = Quaternion.Euler(0, yaw, 0) * new Vector3(0, -0.262f, 0.0245f);
            Locations.Label(t, text, at, yaw, text.Length > 4 ? 0.085f : 0.115f, Mats.C32("fff6e0"));
        }

        /// <summary>OPEN in glass tubes, in the shop window.</summary>
        public static ShopSign Neon(Transform root, Vector3 at)
        {
            var go = Mats.MakeObj("OpenNeon", BlendArt.Mesh("TNeonOpen"), Mats.Vertex, root, false);
            go.transform.localPosition = at;
            var s = go.AddComponent<ShopSign>();
            s.neon = go.GetComponent<MeshRenderer>();
            return s;
        }

        void Start()
        {
            closed = Meta.I != null && Meta.I.closed;
            turn = closed ? 1f : 0f;
        }

        void Update()
        {
            if (Meta.I == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (closed != Meta.I.closed)
            {
                closed = Meta.I.closed;
                flick = 0.9f;
            }
            if (neon != null) { Glow(dt); return; }
            float to = closed ? 1f : 0f;
            if (turn != to)
            {
                turn = Mathf.MoveTowards(turn, to, dt * 2.4f);
                if (turn == to) swayV += 210f; // dropped back on its nail
            }
            swayV += (-sway * 130f - swayV * 3.2f) * dt;
            sway += swayV * dt;
            float k = Mathf.SmoothStep(0, 1, turn), off = Mathf.Sin(k * Mathf.PI);
            // lifted off the wall while it turns, or it would go through it
            plaque.localPosition = new Vector3(0, off * 0.05f, 0.03f + off * 0.36f);
            plaque.localRotation = Quaternion.Euler(0, k * 180f, (closed ? -1f : 1f) * sway);
        }

        void Glow(float dt)
        {
            flick = Mathf.Max(0, flick - dt);
            // it stutters before it burns
            float want = closed ? 0f : flick > 0 && Mathf.Repeat(flick * 11f, 1f) < 0.45f ? 0.15f : 1f;
            if (Mathf.Approximately(want, lit)) return;
            lit = want;
            mpb ??= new MaterialPropertyBlock();
            mpb.SetFloat(_GlowStrength, lit * 4f);
            mpb.SetColor(_BaseColor, Color.Lerp(GlassOff, Color.white, lit));
            neon.SetPropertyBlock(mpb);
        }
    }
}
