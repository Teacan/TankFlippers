using UnityEngine;

namespace TF
{
    /// <summary>The dustpan: what was swept onto it lies in it as a heap. The same heap is used while somebody sweeps
    /// (<see cref="WorldTool.PoseSweep"/>).</summary>
    public class PanView : MonoBehaviour
    {
        PropView pv;
        int propId = -1, shownSub = -1;
        Transform heap;

        public static void Attach(PropView pv)
        {
            if (pv.GetComponent<PanView>() == null) pv.gameObject.AddComponent<PanView>().pv = pv;
        }

        /// <summary>A heap of floor `sub` (gravel, sand, soil) for a pan; size it with <see cref="Fill"/>.</summary>
        public static Transform Heap(Transform pan, int sub)
        {
            var (a, b, c) = TankView.SubstrateColors(sub);
            var mb = new MB { keepFlush = true };
            mb.Sphere(new Vector3(0, 0.002f, 0), new Vector3(0.094f, 0.03f, 0.066f), a, 9, 18);
            var rng = new System.Random(11 + sub);
            for (int i = 0; i < 90; i++)
            {
                float u = (float)rng.NextDouble() * Mathf.PI * 2f, k = Mathf.Sqrt((float)rng.NextDouble()) * 0.98f;
                float y = 0.03f * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)) + 0.002f, r = 0.0045f + 0.005f * (float)rng.NextDouble();
                mb.Sphere(new Vector3(Mathf.Cos(u) * k * 0.094f, y, Mathf.Sin(u) * k * 0.066f), new Vector3(r, r * 0.8f, r),
                    i % 3 == 0 ? a : i % 3 == 1 ? b : c, 4, 6);
            }
            var h = Mats.MakeObj("Heap", mb.ToMesh("pan_heap"), Mats.Vertex, pan, false).transform;
            h.localPosition = new Vector3(0, 0.008f, -0.012f);
            return h;
        }

        public static void Fill(Transform heap, float k)
        {
            bool on = k > 0.02f;
            if (heap.gameObject.activeSelf != on) heap.gameObject.SetActive(on);
            float w = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(k));
            heap.localScale = new Vector3(w, Mathf.Lerp(0.35f, 1.15f, Mathf.Clamp01(k)), w);
        }

        void LateUpdate()
        {
            if (propId < 0)
            {
                var tag = GetComponent<PropTag>();
                if (tag != null) propId = tag.id;
            }
            if (World.I == null || propId < 0 || !World.I.props.TryGetValue(propId, out var p)) return;
            // its owner is sweeping with it right now: then it is drawn in the tank
            var np = p.holder != World.NoOne ? NetPlayer.Get(p.holder) : null;
            bool away = np != null && np.tool == (int)WorldTool.BroomId && np.toolEngaged;
            if (pv.rend.enabled == away) pv.rend.enabled = !away;
            int sub = Mathf.Max(0, p.content);
            if (sub != shownSub)
            {
                shownSub = sub;
                if (heap != null) Destroy(heap.gameObject);
                heap = Heap(pv.rend.transform, sub);
            }
            Fill(heap, away ? 0f : p.count / 100f);
        }
    }
}
