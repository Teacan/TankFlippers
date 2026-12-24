using UnityEngine;

namespace TF
{
    /// <summary>Feeding the fish with bare hands: [E] at a tank gets the food tin out, the arm shakes it over the water.</summary>
    public partial class PlayerTools
    {
        Feeding feed;

        public void FeedAnim(Feeding f) { feed = f; }

        /// <summary>Where the flakes leave the local player's tin (world).</summary>
        public Vector3 FeedMouth(Vector3 fallback) =>
            wt != null && (wt.tool == WorldTool.FoodTinId || wt.tool == WorldTool.FoodTubId) && wt.gameObject.activeSelf
                ? wt.model.TransformPoint(0, 0.06f, 0)
                : fallback;

        /// <summary>Asks the server for a meal, poured in on the side of the tank the player stands at.</summary>
        void FeedTank(TankRt t)
        {
            var tv = t.v;
            var inner = tv.Inner;
            var me = tv.transform.InverseTransformPoint(origin());
            var ap = tv.transform.InverseTransformPoint(aimPoint);
            var p = new Vector3(Mathf.Clamp(Mathf.Lerp(me.x, ap.x, 0.6f), -inner.x * 0.36f, inner.x * 0.36f), tv.WaterTopLocal,
                Mathf.Clamp(me.z, -inner.z * 0.12f, inner.z * 0.12f));
            int tid = t.id;
            Cmd(w => w.B(TF.Cmd.Feed).I(tid).V(p));
        }

        /// <summary>Plays the shaking arm while a meal of ours is being poured (hands free, still looking after the tank).</summary>
        void FeedUpdate(Transform cam)
        {
            if (feed == null) return;
            if (!feed.Shaking || tool != ToolId.Hands || Held != null && Held.def.cat != ItemCat.Care || Carrying >= 0 || engaged)
            {
                feed = null;
                return;
            }
            EnsureWorldTool(feed.InLand ? WorldTool.FoodTubId : WorldTool.FoodTinId);
            wt.Show(true);
            var sh = Shoulder(cam);
            feed.TinPose(sh, 1.05f, out var p, out var q);
            wt.model.SetPositionAndRotation(p, q);
            wt.PoseArm(sh, Vector3.up);
            engaged = true;
        }
    }
}
