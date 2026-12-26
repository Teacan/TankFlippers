using UnityEngine;

namespace TF
{
    /// <summary>The boom of a cart gate in the zoo: up for anybody who comes on foot or in a golf cart, down for the van. Every screen for
    /// itself; seen from the town (a zoo nobody is in) it stays down.</summary>
    public class CartBoom : MonoBehaviour
    {
        Transform gate;
        BoxCollider bar;
        bool live;
        float open, want, checkT;

        /// <summary>How far it is up (0..1; tests).</summary>
        public float Open01 => open;

        public void Setup(Transform gateT, bool isLive)
        {
            gate = gateT;
            live = isLive;
            var c = new GameObject("BoomCol") { layer = Layers.PlayerBlock };
            c.transform.SetParent(gate, false);
            bar = c.AddComponent<BoxCollider>();
            bar.center = new Vector3(0, 0.8f, 0.32f);
            bar.size = new Vector3(Locations.LaneHalf * 2f, 1.6f, 0.2f);
            enabled = live;
        }

        bool Somebody()
        {
            foreach (var np in NetPlayer.All)
            {
                if (np == null || World.I != null && World.I.VanSeatOf(np.OwnerClientId) >= 0) continue;
                var d = gate.InverseTransformPoint(np.transform.position);
                if (Mathf.Abs(d.x) < 3.5f && Mathf.Abs(d.z) < 6.5f) return true;
            }
            return false;
        }

        void Update()
        {
            checkT -= Time.deltaTime;
            if (checkT <= 0)
            {
                checkT = 0.1f;
                float w = Somebody() ? 1f : 0f;
                if (w > want) Sfx.At(SfxId.Click, gate.position + Vector3.up, 0.5f, 0.7f);
                want = w;
                bar.enabled = want < 0.5f;
            }
            if (Mathf.Approximately(open, want)) return;
            open = Mathf.MoveTowards(open, want, Time.deltaTime * 2.4f);
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.SmoothStep(0, 1, open) * 82f);
        }
    }
}
