using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The electric half of a tank: every cable goes over the rim, tidily along it to the back corner, down, through a drip loop
    /// and into
    /// a power strip on the side of the stand; its own cable ends in a socket in the nearest wall (or in the floor).</summary>
    public sealed partial class TankLines
    {
        int plugs;
        // the strip: on the side of the stand (the middle of it) or lying on the floor; the corner the cables go down
        bool onFloor;
        Vector3 strip;
        float stripL, cornerX, behindZ;
        const int Holes = 6;
        const float Step = 0.045f;

        void PlaceStrip()
        {
            onFloor = outline != null || stand < 0.42f;
            cornerX = outline != null ? hx * 0.72f : hx + 0.012f;
            // (a pool pump hangs in that corner)
            if (v.Land && Gear(EquipType.AirPump) != null) cornerX = Mathf.Min(cornerX,
                v.slots[(int)EquipType.AirPump].localPosition.x - 0.07f);
            behindZ = outline != null ? BackAt(cornerX) - 0.05f : -hz - 0.072f;
            stripL = 0.3f;
            if (onFloor) strip = new Vector3(ext.x + 0.13f, 0, -hz + (stand > 0 ? 0.3f : 0.16f));
            else strip = new Vector3(hx + 0.044f, Mathf.Clamp(stand * 0.6f, 0.22f, 0.62f), -hz + 0.022f);
        }

        /// <summary>The k-th plug: where the cable goes in.</summary>
        Vector3 PlugAt(int k) => onFloor ? strip + new Vector3(-0.012f, 0.047f, stripL * 0.5f - 0.05f - k * Step)
            : strip + new Vector3(0.03f, stripL * 0.5f - 0.05f - k * Step, -0.014f);

        /// <summary>A cable from a device on or in the tank. `up`: first straight up to this height, then back over the rim.</summary>
        void Power(Vector3 from, float up, Color32 c, float under = 0f)
        {
            int k = plugs++;
            if (k >= Holes) return;
            const float off = 0.004f + Wire;
            float y = top + 0.012f - k * 0.0115f - under, xk = cornerX - k * 0.0115f, x = from.x;
            var p = new List<Vector3> { from };
            float over = rimTop + Wire + 0.003f;
            if (up > from.y + 0.01f) p.Add(new Vector3(x, up, from.z));
            if (from.z > BackAt(x))
            {
                p.Add(new Vector3(x, Mathf.Max(over, from.y), Mathf.Min(from.z - 0.01f, BackAt(x) + 0.03f)));
                p.Add(new Vector3(x, over, BackAt(x) - off));
            }
            else p.Add(new Vector3(x, from.y, BackAt(x) - off));
            Behind(p, x, xk, y, off);
            // down the corner, past the edge of the stand
            p.Add(new Vector3(xk, v.glassBottom + 0.01f, BackAt(xk) - off));
            p.Add(new Vector3(xk, Mathf.Max(stand - 0.05f, 0.1f), behindZ));
            Rise(p, k, xk, false);
            Line(p, Wire, c, 0.035f);
            Plug(k);
        }

        /// <summary>A cable from a device on the floor.</summary>
        void FloorPower(Vector3 from, Vector3 down, Color32 c)
        {
            int k = plugs++;
            if (k >= Holes) return;
            var p = new List<Vector3> { from, down };
            // (behind the tank, not through the stand)
            if (down.x < ext.x) p.Add(new Vector3(down.x, Floor, behindZ - 0.008f * (k % 3)));
            Rise(p, k, 0, true);
            Line(p, Wire, c, 0.05f);
            Plug(k);
        }

        /// <summary>The last bit into the strip: from above with a drip loop (water that runs down a cable drops off at its lowest point
        /// and never
        /// gets to the plug), from the floor straight up.</summary>
        void Rise(List<Vector3> p, int k, float xk, bool low)
        {
            var e = PlugAt(k);
            if (onFloor)
            {
                float z = behindZ - 0.008f * k, x = strip.x - 0.055f - 0.009f * (Holes - k);
                if (!low) p.Add(new Vector3(xk, Floor, z));
                if (!low || p[p.Count - 1].z < e.z) p.Add(new Vector3(x, Floor, low ? p[p.Count - 1].z : z));
                p.Add(new Vector3(x, Floor, e.z));
                p.Add(new Vector3(strip.x - 0.045f, 0.03f, e.z));
                p.Add(e);
                return;
            }
            float back = strip.z - 0.075f - 0.004f * (k % 2);
            if (low)
            {
                p.Add(new Vector3(e.x + 0.004f, Floor, back));
                p.Add(new Vector3(e.x + 0.004f, e.y - 0.02f, back));
            }
            else
            {
                float y = e.y - 0.085f;
                p.Add(new Vector3(xk, y, behindZ));
                p.Add(new Vector3(e.x, y, Mathf.Min(behindZ, back)));
                p.Add(new Vector3(e.x, y + 0.03f, back));
            }
            p.Add(new Vector3(e.x, e.y, back + 0.02f));
            p.Add(e);
        }

        void Plug(int k)
        {
            var e = PlugAt(k);
            if (onFloor) mb.RoundBox(e + new Vector3(0.012f, -0.006f, 0), new Vector3(0.034f, 0.03f, 0.027f), 0.007f, Black, 1);
            else mb.RoundBox(e + new Vector3(-0.004f, 0, 0.014f), new Vector3(0.028f, 0.027f, 0.034f), 0.007f, Black, 1);
        }

        void Strip()
        {
            if (plugs == 0) return;
            Color32 shade = Mats.C32("c3cad2"), red = Mats.C32("e8402c");
            float half = stripL * 0.5f;
            Vector3 cord;
            if (onFloor)
            {
                mb.RoundBox(strip + new Vector3(0, 0.014f, 0), new Vector3(0.056f, 0.028f, stripL), 0.01f, White, 2);
                for (int k = plugs; k < Holes; k++)
                    mb.Cylinder(strip + new Vector3(0, 0.026f, half - 0.05f - k * Step), 0.0035f, 0.017f, 0.017f, 12, shade);
                mb.RoundBox(strip + new Vector3(0, 0.029f, half - 0.018f), new Vector3(0.024f, 0.008f, 0.016f), 0.003f, red, 1);
                cord = strip + new Vector3(0, 0.014f, half);
            }
            else
            {
                mb.RoundBox(strip, new Vector3(0.028f, stripL, 0.056f), 0.01f, White, 2);
                for (int k = plugs; k < Holes; k++)
                {
                    mb.Push(strip + new Vector3(0.0125f, half - 0.05f - k * Step, 0), Quaternion.Euler(0, 0, -90));
                    mb.Cylinder(Vector3.zero, 0.0035f, 0.017f, 0.017f, 12, shade);
                    mb.Pop();
                }
                mb.RoundBox(strip + new Vector3(0.015f, half - 0.018f, 0), new Vector3(0.008f, 0.016f, 0.024f), 0.003f, red, 1);
                cord = strip + new Vector3(0, -half, 0.012f);
            }
            // the bundle at the corner is held together
            if (!onFloor && plugs > 1)
            {
                float w = 0.0115f * Mathf.Min(plugs, 4) + 0.01f;
                Clip(new Vector3(cornerX - w * 0.5f + 0.009f, v.glassBottom + v.spec.size.y * 0.5f, BackAt(cornerX) - 0.008f),
                    new Vector3(w, 0.014f, 0.016f));
            }
            Socket(cord);
        }

        // ------------------------------------------------------------------ the socket
        void Socket(Vector3 cord)
        {
            var p = new List<Vector3> { cord };
            Vector3 foot = onFloor ? cord + new Vector3(0, 0, 0.03f) : new Vector3(cord.x, Floor, cord.z);
            if (onFloor) foot.y = Floor;
            p.Add(foot);
            if (Outlet(foot, out var w, out var inw))
            {
                Told += " wall socket";
                // straight to the wall, along its foot, up to the socket
                var t = v.transform;
                Vector3 n = t.InverseTransformDirection(inw), at = t.InverseTransformPoint(w);
                n.y = 0;
                n.Normalize();
                if (n.x > 0.5f)
                {
                    // (a wall on the left: along behind the stand)
                    foot.z = behindZ - 0.035f;
                    p.Add(foot);
                }
                float d = Vector3.Dot(foot - at, n);
                var near = foot - n * (d - 0.038f);
                near.y = Floor;
                // (round the stand, not through it)
                if (onFloor && n.z > 0.5f) p.Add(new Vector3(strip.x + 0.05f, Floor, foot.z));
                if (onFloor && n.z > 0.5f) near.x = strip.x + 0.05f;
                p.Add(near);
                p.Add(new Vector3(at.x, Floor, at.z) + n * 0.038f);
                p.Add(new Vector3(at.x, at.y - 0.06f, at.z) + n * 0.034f);
                p.Add(new Vector3(at.x, at.y - 0.012f, at.z) + n * 0.03f);
                Line(p, Wire * 1.15f, White, 0.05f);
                mb.Push(at, Quaternion.LookRotation(n, Vector3.up));
                mb.RoundBox(new Vector3(0, 0, 0.004f), new Vector3(0.086f, 0.086f, 0.012f), 0.005f, White, 2);
                mb.RoundBox(new Vector3(0, 0, 0.022f), new Vector3(0.038f, 0.038f, 0.03f), 0.01f, Black, 2);
                mb.Pop();
                return;
            }
            Told += " floor socket";
            // nothing near: a socket in the floor, the way halls and shops have them
            var box = new Vector3(foot.x + 0.02f, 0, -hz - 0.16f);
            p.Add(new Vector3(foot.x + 0.02f, Floor, box.z + 0.09f));
            p.Add(box + new Vector3(0, 0.022f, 0.02f));
            Line(p, Wire * 1.15f, White, 0.05f);
            mb.Cylinder(box, 0.009f, 0.062f, 0.058f, 18, Grey);
            mb.RoundBox(box + new Vector3(0, 0.02f, 0), new Vector3(0.036f, 0.03f, 0.036f), 0.009f, Black, 2);
        }

        /// <summary>The best spot for a socket in the walls round the tank (world), 25 cm up, clear of doors.</summary>
        bool Outlet(Vector3 foot, out Vector3 at, out Vector3 inward)
        {
            at = inward = default;
            float best = 2.6f;
            var t = v.transform;
            Vector3 mid = t.TransformPoint(new Vector3(0, 0.5f, 0)), from = t.TransformPoint(foot);
            foreach (var room in RoomWalls.All)
            {
                if (room == null || !room.Inside(mid)) continue;
                var rt = room.transform;
                var q = rt.InverseTransformPoint(from);
                foreach (var w in room.sides)
                {
                    if (w.up.y < 0.5f) continue;
                    float s = Vector3.Dot(q - w.a, w.dir), so = Mathf.Clamp(s, 0.12f, w.len - 0.12f);
                    foreach (var h in w.holes)
                        if (h.z < 0.4f && so > h.x - 0.14f && so < h.y + 0.14f) so = so - h.x < h.y - so ? h.x - 0.15f : h.y + 0.15f;
                    if (so < 0.1f || so > w.len - 0.1f) continue;
                    var n = q - w.a - w.dir * s;
                    n.y = 0;
                    float d = n.magnitude;
                    if (d < 0.01f) continue;
                    n = rt.TransformDirection(n / d);
                    // (behind it or next to it, never across the room in front)
                    var local = t.InverseTransformDirection(n);
                    float cost = d + Mathf.Abs(so - s) + (local.z < -0.3f ? 9f : 0f) + (local.x > 0.5f ? 1.2f + 2f * hx : 0f);
                    if (cost >= best) continue;
                    best = cost;
                    var foot0 = w.a + w.dir * so;
                    foot0.y = q.y;
                    at = rt.TransformPoint(foot0) + Vector3.up * 0.25f;
                    inward = n;
                }
            }
            return best < 2.6f;
        }
    }
}
