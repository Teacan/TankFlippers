using UnityEngine;

namespace TF
{
    /// <summary>The vet's case: the lid with the chart swings up, and each remedy stands in its place until somebody takes it out. The
    /// prop's count says how it stands (World.CaseOpen, World.InCase).</summary>
    public class VetCaseView : MonoBehaviour
    {
        const float Open = -104f;
        static readonly Vector3 Hinge = new Vector3(0, 0.088f, -0.146f);
        /// <summary>Where each remedy stands (by illness; the same numbers in Tools/blender/p_vet.py).</summary>
        static readonly Vector3[] Spots =
        {
            Vector3.zero, new Vector3(0.148f, 0.03f, -0.066f), new Vector3(0.148f, 0.03f, 0.05f), new Vector3(0, 0.03f, 0.05f),
            new Vector3(0, 0.03f, -0.066f), new Vector3(-0.148f, 0.03f, -0.066f), new Vector3(-0.148f, 0.03f, 0.05f),
        };

        PropView pv;
        PropTag propTag;
        Transform lid;
        readonly Transform[] remedy = new Transform[(int)Ailment.Count];
        readonly float[] lift = new float[(int)Ailment.Count];
        float ang, vel;
        int state = -1;
        /// <summary>The remedy the local player looks at: it comes up a little. Set every frame.</summary>
        public int looked;

        public static void Attach(PropView pv)
        {
            if (pv.mf == null || pv.GetComponent<VetCaseView>() != null) return;
            pv.mf.sharedMesh = BlendArt.Mesh("VetCaseBody");
            var cv = pv.gameObject.AddComponent<VetCaseView>();
            cv.pv = pv;
            cv.lid = cv.Part("Lid", BlendArt.Mesh("VetCaseLid"), Hinge);
            for (int i = 1; i < cv.remedy.Length; i++)
                cv.remedy[i] = cv.Part("Remedy" + i, PropArt.Get(Ailments.Get((Ailment)i).remedy), Spots[i]);
        }

        Transform Part(string name, Mesh m, Vector3 at)
        {
            var go = new GameObject(name);
            go.layer = pv.mf.gameObject.layer;
            go.transform.SetParent(pv.mf.transform, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Vertex;
            return go.transform;
        }

        /// <summary>The middle of a remedy in its place.</summary>
        public Vector3 Spot(int n) => pv.mf.transform.TransformPoint(Spots[n] + Vector3.up * 0.055f);

        PropRt Prop()
        {
            if (propTag == null) propTag = GetComponent<PropTag>();
            if (propTag == null || World.I == null) return null;
            return World.I.props.TryGetValue(propTag.id, out var p) ? p : null;
        }

        void Update()
        {
            if (lid == null) return;
            float dt = Time.deltaTime;
            var p = Prop();
            int now = p != null ? p.count : 0;
            bool open = (now & 1) != 0;
            float want = open ? Open : 0f;
            if (state < 0) ang = want; // (the first look at it: no swinging)
            state = now;
            vel += ((want - ang) * 90f - vel * 12f) * dt;
            ang += vel * dt;
            if (ang > 0f)
            {
                ang = 0f;
                if (vel > 0) vel *= -0.3f;
            }
            lid.localRotation = Quaternion.Euler(ang, 0, 0);
            for (int i = 1; i < remedy.Length; i++)
            {
                bool there = (now & (1 << i)) == 0 && ang < -2f;
                if (remedy[i].gameObject.activeSelf != there) remedy[i].gameObject.SetActive(there);
                lift[i] = Mathf.Lerp(lift[i], looked == i ? 1f : 0f, 1f - Mathf.Exp(-14f * dt));
                remedy[i].localPosition = Spots[i] + Vector3.up * 0.03f * lift[i];
            }
            looked = 0;
        }
    }
}
