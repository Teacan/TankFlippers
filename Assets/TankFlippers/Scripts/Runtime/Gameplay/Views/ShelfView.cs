using UnityEngine;

namespace TF
{
    /// <summary>A shelf you put up: solid boards you can look between, a price tag on the rail under every ware, and the moment
    /// it jumps out of its flat pack.</summary>
    public class ShelfView : MonoBehaviour
    {
        PM model;
        PriceCard[] tags;
        Transform vis;
        float anim = 1f, tagT;
        const float BuildTime = 0.75f;

        public static ShelfView Attach(PropView pv, PM m)
        {
            var v = pv.gameObject.AddComponent<ShelfView>();
            v.model = m;
            v.vis = pv.mf.transform;
            // level furniture for walking, aiming and path finding (still found as a prop through its tag)
            pv.gameObject.layer = Layers.Default;
            v.vis.gameObject.layer = Layers.Default;
            var solids = ShelfArt.Solids(m);
            pv.col.center = solids[0].center;
            pv.col.size = solids[0].size;
            for (int i = 1; i < solids.Count; i++)
            {
                var b = v.vis.gameObject.AddComponent<BoxCollider>();
                b.center = solids[i].center;
                b.size = solids[i].size;
            }
            v.tags = new PriceCard[Shelves.Spots(m)];
            for (int k = 0; k < v.tags.Length; k++)
            {
                var s = Shelves.Spot(m, k);
                v.tags[k] = PriceCard.Make(v.vis, new Vector3(s.x, s.y - 0.03f, Shelves.RailZ(m) + 0.006f), 0.2f, 0.082f);
            }
            if (m == PM.ShelfTall)
                Locations.Label(v.vis, "FISH CARE", new Vector3(0, 1.655f, Shelves.Size(m).z * 0.5f - 0.002f), 0, 0.075f,
                    Mats.Hex("fff6d8"));
            if (World.I != null && World.I.JustAppeared)
            {
                v.anim = 0f;
                v.Pose(0f);
                Sfx.At(SfxId.Open, pv.transform.position, 0.8f, 1.2f);
            }
            return v;
        }

        static float Back(float k)
        {
            k = Mathf.Clamp01(k) - 1f;
            const float s = 2.2f;
            return k * k * ((s + 1) * k + s) + 1;
        }

        void Pose(float k)
        {
            float up = Back(k / 0.7f), wide = Back(Mathf.Clamp01((k - 0.12f) / 0.6f));
            vis.localScale = new Vector3(Mathf.LerpUnclamped(0.55f, 1f, wide), Mathf.Max(0.03f, Mathf.LerpUnclamped(0.05f, 1f, up)),
                Mathf.LerpUnclamped(0.5f, 1f, wide));
            vis.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * 22f) * 4f * (1f - k));
        }

        void Update()
        {
            if (anim < 1f)
            {
                float was = anim;
                anim = Mathf.Min(1f, anim + Time.deltaTime / BuildTime);
                Pose(anim);
                var p = transform.position;
                var s = Shelves.Size(model);
                if (was < 0.3f && anim >= 0.3f)
                {
                    Fx.Dust(p + Vector3.up * 0.1f, Vector3.up, new Color(0.85f, 0.75f, 0.58f), 14);
                    Sfx.At(SfxId.Screw, p, 0.8f, 1.3f);
                }
                if (was < 0.62f && anim >= 0.62f) Sfx.At(SfxId.Clack, p, 1f, 1.1f);
                if (anim >= 1f)
                {
                    vis.localScale = Vector3.one;
                    vis.localRotation = Quaternion.identity;
                    Fx.Sparkle(p + Vector3.up * s.y, 10);
                    Fx.Stars(p + Vector3.up * (s.y + 0.1f), 5);
                    Sfx.At(SfxId.Ding, p);
                }
            }
            tagT -= Time.deltaTime;
            if (tagT > 0) return;
            tagT = 0.3f;
            var w = World.I;
            var tag = GetComponent<PropTag>();
            if (w == null || tag == null || !w.props.TryGetValue(tag.id, out var me)) return;
            bool sells = Shelves.Sells(w, me);
            for (int k = 0; k < tags.Length; k++)
            {
                var p = Workshop.OnShelf(w, Shelves.SlotNo(me, k));
                tags[k].Show(sells ? PriceCard.For(p) : "");
            }
        }
    }
}
