using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>What somebody tiny does in a terrarium: bag droppings, keep an eye on the residents, get out again. (Scrubbing works like a
    /// diver's, see TinyUpdate.)</summary>
    public partial class PlayerTools
    {
        const float GetOut = 1.2f;

        /// <summary>True = nothing else to do this frame.</summary>
        bool LandUpdate(TankRt tank, Vector3 o, Vector3 d, float dt)
        {
            var w = World.I;
            // who is after you?
            string hungry = null;
            float near = 0.45f;
            foreach (var f in w.fish.Values)
            {
                if (f.c != FC.Tank || f.cid != tank.id || f.v == null || f.a.sp.critter == null || World.Appetite(f.a.sp) < 0.05f) continue;
                float q = Vector3.Distance(f.v.transform.position, np.transform.position) - f.a.sp.length * 0.4f;
                if (q < near) { near = q; hungry = f.a.sp.name; }
            }
            int mess = w.Mess(tank.id);
            prompt2 = (mess > 0 ? mess + (mess == 1 ? " dropping" : " droppings") + " left" : "No droppings left")
                + (hungry != null ? "   Careful, the " + hungry + " is close!" : "") + "   [Hold R] Get out";
            if (In.G(Key.R))
            {
                growHoldT += dt;
                prompt = "Climbing out... " + Mathf.RoundToInt(Mathf.Clamp01(growHoldT / GetOut) * 100) + "%";
                if (growHoldT >= GetOut)
                {
                    growHoldT = -99f;
                    Cmd(c => c.B(TF.Cmd.Tiny).B(5).U(0).I(0).F(0));
                }
                return true;
            }
            growHoldT = 0;
            // the nearest dropping you look at (or nearly step in)
            PropRt best = null;
            float score = 1f;
            foreach (var p in w.props.Values)
            {
                if (p.tank != tank.id || p.v == null || !ItemDB.IsJunk(p.def.id)) continue;
                var to = p.T.position - o;
                float dist = Vector3.Distance(p.T.position, np.transform.position);
                if (dist > 0.17f) continue;
                float q = 1f - Vector3.Dot(to.normalized, d) + dist * 1.5f;
                if (q < score) { score = q; best = p; }
            }
            if (best == null) return false;
            targetName = best.def.name;
            prompt = "[E] Bag it";
            aimPoint = best.T.position;
            if (!In.Down(Key.E)) return tool == ToolId.Hands && !In.LMB;
            int id = best.id;
            var at = best.T.position;
            Cmd(c => c.B(TF.Cmd.Tiny).B(13).U(0).I(id).F(0));
            if (vm != null) vm.Grab();
            Fx.Scale = 0.2f;
            Fx.Dust(at, Vector3.up, new Color(0.42f, 0.29f, 0.16f), 6);
            Fx.Scale = 1f;
            return true;
        }
    }
}
