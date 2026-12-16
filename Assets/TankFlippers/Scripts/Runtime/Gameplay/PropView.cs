using UnityEngine;

namespace TF
{
    /// <summary>Visual for a decor / equipment / misc prop with optional dirt volume.</summary>
    public class PropView : MonoBehaviour
    {
        public PM model;
        public bool broken;
        public MeshRenderer rend;
        public MeshFilter mf;
        public BoxCollider col;
        public DirtSurface dirt;
        float sway, swayAmp;

        public static PropView Create(PM m, Transform parent, bool broken = false, bool withDirt = true)
        {
            var go = new GameObject(m.ToString());
            go.transform.SetParent(parent, false);
            go.layer = Layers.Prop;
            var pv = go.AddComponent<PropView>();
            pv.Build(m, broken, withDirt);
            return pv;
        }

        public void Build(PM m, bool brk, bool withDirt)
        {
            model = m; broken = brk;
            var mesh = PropArt.Get(m, brk);
            if (mf == null)
            {
                var vis = new GameObject("Vis");
                vis.transform.SetParent(transform, false);
                vis.layer = gameObject.layer;
                mf = vis.AddComponent<MeshFilter>();
                rend = vis.AddComponent<MeshRenderer>();
                rend.sharedMaterial = IsPlant(m) ? Mats.VertexCullOff : Mats.Vertex;
                col = vis.AddComponent<BoxCollider>();
            }
            mf.sharedMesh = mesh;
            var b = mesh.bounds;
            col.center = b.center;
            col.size = Vector3.Max(b.size, Vector3.one * 0.03f);
            if (withDirt && dirt == null)
            {
                dirt = rend.gameObject.AddComponent<DirtSurface>();
                dirt.label = ItemDB.ByModel(m)?.name ?? m.ToString();
                Vector3 sz = b.size + Vector3.one * 0.02f;
                int Res(float v) => Mathf.Clamp(Mathf.RoundToInt(v * 90f), 4, 28);
                dirt.Setup(rend, b.min - Vector3.one * 0.01f, sz, Res(sz.x), Res(sz.y), Res(sz.z));
                dirt.MaskToMesh(mesh);
                dirt.owner = this;
            }
            swayAmp = IsPlant(m) ? 2.5f : 0f;
            sway = Random.value * 10f;
        }

        public static bool IsPlant(PM m) => m >= PM.JavaFern && m <= PM.CactusPlant || m == PM.PlasticPlant;

        void Update()
        {
            if (swayAmp > 0 && rend != null)
            {
                sway += Time.deltaTime;
                rend.transform.localRotation = Quaternion.Euler(Mathf.Sin(sway * 1.3f) * swayAmp, 0, Mathf.Sin(sway * 0.9f + 1f) * swayAmp);
            }
        }
    }
}
