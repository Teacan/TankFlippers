using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>Where a first-person tool model wants the wrist (a child named "Wrist"), and how closed the hand is.</summary>
    public class HandPose : MonoBehaviour
    {
        public float curl = 0.85f, thumb = 0.7f;
    }

    /// <summary>A first-person arm: shoulder → elbow → wrist solved with two-bone IK, a tapered sleeve on each
    /// bone, a round elbow and a hand whose fingers open and close smoothly. Hand meshes are built per quantized
    /// finger pose and shared through a cache, so animating the fingers costs nothing after the first frames.</summary>
    public class ArmRig : MonoBehaviour
    {
        public const float UpperLen = 0.38f, ForeLen = 0.35f, HandScale = 1.12f;
        public bool right = true;
        Transform upper, fore, elbow, hand;
        MeshFilter handMf;
        Color32 skin, shirt;
        bool hero;
        float curl = 0.3f, thumb = 0.3f, tCurl = 0.3f, tThumb = 0.3f;
        int builtKey = -1;
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static ArmRig Create(string name, Transform parent, CharLook look, bool right, Material mat, int layer = -1)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<ArmRig>();
            r.right = right;
            r.shirt = (Color32)look.shirt;
            r.skin = look.HandC;
            r.hero = look.hero >= 0;
            var foreC = look.ForeC;
            // sleeves with a little shape: upper arm full at the shoulder, a fold above the elbow; the forearm
            // sleeve bunches up below the elbow and narrows towards the cuff
            r.upper = Tube("Upper", go.transform, r.shirt, mat,
                new[] { 0f, 0.2f, 0.55f, 0.82f, 0.9f, 1f }, new[] { 0.05f, 0.052f, 0.048f, 0.045f, 0.047f, 0.044f },
                new[] { 1f, 1f, 0.97f, 0.9f, 1f, 0.95f });
            // sleeves rolled up: a bare forearm, full below the elbow, slim at the wrist
            r.fore = Tube("Fore", go.transform, foreC, mat,
                new[] { 0f, 0.12f, 0.3f, 0.62f, 0.88f, 1f }, new[] { 0.036f, 0.04f, 0.039f, 0.032f, 0.027f, 0.026f },
                new[] { 0.93f, 1f, 1f, 0.98f, 0.96f, 0.95f });
            // elbow + the rolled-up cuff, aligned with the forearm every frame
            var eb = new MB();
            eb.Sphere(Vector3.zero, 0.043f, r.shirt, 8, 12);
            eb.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
            eb.Cylinder(new Vector3(0, -0.01f, 0), 0.075f, 0.047f, 0.044f, 14, Mats.Shade(r.shirt, 0.92f), false);
            eb.Torus(new Vector3(0, 0.065f, 0), 0.042f, 0.012f, 16, 6, Mats.Shade(r.shirt, 1.05f)); // rolled edge
            eb.Torus(new Vector3(0, 0.035f, 0), 0.045f, 0.01f, 16, 6, Mats.Shade(r.shirt, 0.86f));  // fold
            eb.Pop();
            r.elbow = Mats.MakeObj("Elbow", eb.ToMesh("arm_elbow"), mat, go.transform, false).transform;
            var h = Mats.MakeObj("Hand", null, mat, go.transform, false);
            r.handMf = h.GetComponent<MeshFilter>();
            r.hand = h.transform;
            r.RebuildHand(true);
            if (layer >= 0) Mats.SetLayerRecursive(go, layer);
            foreach (var rr in go.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        /// <summary>A unit-length bone sleeve along +z (scaled to the bone length), radius and shade per station.</summary>
        static Transform Tube(string name, Transform parent, Color32 c, Material mat, float[] z, float[] r, float[] shade)
        {
            var mb = new MB();
            var path = new List<Vector3>();
            var rad = new List<float>();
            var cols = new List<Color32>();
            for (int i = 0; i < z.Length; i++)
            {
                path.Add(new Vector3(0, 0, z[i]));
                rad.Add(r[i]);
                cols.Add(Mats.Shade(c, shade[i]));
            }
            mb.Tube(path, rad, 14, c, false, cols);
            return Mats.MakeObj(name, mb.ToMesh("arm_" + name), mat, parent, false).transform;
        }

        public void Show(bool on) { if (gameObject.activeSelf != on) gameObject.SetActive(on); }

        /// <summary>Finger pose to ease towards: 0 = open flat hand, 1 = tight fist.</summary>
        public void SetHand(float fingers, float thumbCurl)
        {
            tCurl = Mathf.Clamp01(fingers);
            tThumb = Mathf.Clamp01(thumbCurl);
        }

        public void SnapHand()
        {
            curl = tCurl;
            thumb = tThumb;
            RebuildHand();
        }

        void RebuildHand(bool force = false)
        {
            int qc = Mathf.RoundToInt(curl * 20f), qt = Mathf.RoundToInt(thumb * 10f);
            int key = qc * 16 + qt;
            if (!force && key == builtKey) return;
            builtKey = key;
            string ck = (hero ? "H" : "") + (right ? "R" : "L") + skin.r + "." + skin.g + "." + skin.b + "|" + shirt.r + "." + shirt.g + "."
                + shirt.b + "|" + key;
            if (!cache.TryGetValue(ck, out var mesh) || mesh == null)
            {
                var mb = new MB();
                if (hero) HeroArt.Hand(mb, Vector3.zero, Quaternion.identity, HandScale, qc / 20f, skin, right, qt / 10f);
                else BodyArt.Hand(mb, Vector3.zero, Quaternion.identity, HandScale, qc / 20f, skin, right, null, qt / 10f);
                mesh = mb.ToMesh("hand_" + ck);
                cache[ck] = mesh;
            }
            handMf.sharedMesh = mesh;
        }

        /// <summary>Hand-local point a closed hand holds (where a handle passes through).</summary>
        public static Vector3 FistCentre => BodyArt.FistCentre * HandScale;

        /// <summary>Places the hand (wrist at `wrist`, fingers along handRot's +z, back of the hand along +y) and bends
        /// the arm from the shoulder to it; the elbow points along `elbowHint`. Out of reach the arm straightens
        /// and stretches a little rather than letting go of the hand.</summary>
        public void Pose(Vector3 shoulder, Vector3 wrist, Quaternion handRot, Vector3 elbowHint)
        {
            float dt = Time.deltaTime;
            // a shrunk player's arms
            float s = transform.lossyScale.x;
            if (s <= 1e-4f) s = 1f;
            curl = Mathf.MoveTowards(curl, tCurl, dt * 6f);
            thumb = Mathf.MoveTowards(thumb, tThumb, dt * 6f);
            RebuildHand();
            hand.SetPositionAndRotation(wrist, handRot);
            var wristBack = wrist - handRot * Vector3.forward * 0.012f * s; // the forearm ends inside the wrist
            var d = wristBack - shoulder;
            float L = d.magnitude;
            var dn = L > 1e-5f ? d / L : Vector3.forward;
            float a = UpperLen * s, b = ForeLen * s;
            Vector3 el;
            if (L > a + b)
            {
                // out of reach: the shoulder comes forward first (the body leans in), only then does the arm stretch
                float slide = Mathf.Min(L - (a + b), 0.2f * s);
                shoulder += dn * slide;
                L -= slide;
            }
            if (L >= a + b - 0.003f * s) el = shoulder + dn * (a * L / (a + b));
            else
            {
                float lc = Mathf.Max(L, Mathf.Abs(a - b) + 0.03f * s);
                float cosA = Mathf.Clamp((a * a + lc * lc - b * b) / (2f * a * lc), -1f, 1f);
                float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
                var h = Vector3.ProjectOnPlane(elbowHint, dn);
                if (h.sqrMagnitude < 1e-6f) h = Vector3.ProjectOnPlane(Vector3.down, dn);
                h.Normalize();
                el = shoulder + (dn * cosA + h * sinA) * a;
            }
            Bone(upper, shoulder, el, s);
            Bone(fore, el, wristBack, s);
            var fd = wristBack - el;
            elbow.SetPositionAndRotation(el, Quaternion.LookRotation(fd.sqrMagnitude > 1e-6f ? fd : dn));
        }

        static void Bone(Transform t, Vector3 from, Vector3 to, float s)
        {
            var d = to - from;
            float l = d.magnitude;
            t.SetPositionAndRotation(from, Quaternion.LookRotation(l > 1e-5f ? d / l : Vector3.forward));
            t.localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, l / s));
        }

        /// <summary>The usual first-person elbow direction: down and out to the side of the arm, a little back.</summary>
        public static Vector3 ElbowHint(Transform cam, bool right) =>
            cam != null ? cam.TransformDirection(new Vector3(right ? 0.8f : -0.8f, -1f, -0.25f)) : Vector3.down;
    }
}
