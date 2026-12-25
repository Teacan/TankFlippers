using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The wet half: what goes where for each piece of gear, and all hoses, pipes and air lines.</summary>
    public sealed partial class TankLines
    {
        static Color32 Hx(string h) => Mats.C32(h);

        Vector3 Slot(EquipType t) => v.slots[(int)t].localPosition;

        /// <summary>A point of a device (its own space) in tank space.</summary>
        Vector3 On(PropView pv, float x, float y, float z) => transform.InverseTransformPoint(pv.transform.TransformPoint(new Vector3(x, y,
            z)));

        void TankGear()
        {
            PlaceStrip();
            var filter = Gear(EquipType.Filter);
            var pump = Gear(EquipType.AirPump);
            // over the rim, the ones furthest to the right first: so no cable crosses another
            var up = new List<(Vector3 at, float up, Color32 c, float under)>();
            var heater = Gear(EquipType.Heater);
            if (heater != null)
            {
                if (v.Land)
                    up.Add((On(heater, 0, 0.006f, heater.model == PM.THeatLamp ? -0.1f : heater.model == PM.TCeramicHeater ? -0.105f
                        : -0.108f), 0,
                        heater.model == PM.TCeramicHeater ? Hx("d8dce0") : Black, 0));
                else up.Add((On(heater, 0, heater.model == PM.HeaterTitan ? 0.335f : 0.295f, 0), rimTop - 0.01f, Black, 0));
            }
            var light = Gear(EquipType.Light);
            if (light != null)
            {
                if (v.Land)
                    up.Add((On(light, 0.46f, 0.026f, light.model == PM.TSunDeck ? -0.074f : light.model == PM.TUVTwin ? -0.055f : -0.031f),
                        0, Black, 0));
                else up.Add((On(light, 0.44f, 0.02f, -0.058f), 0, Black, 0));
            }
            if (filter != null)
            {
                if (filter.model == PM.FilterHOB) up.Add((On(filter, 0.05f, 0.01f, -0.02f), 0, Black, 0.115f));
                else if (filter.model == PM.TMistSystem) up.Add((On(filter, 0.02f, 0.004f, -0.012f), 0, Black, 0.12f));
                else if (filter.model == PM.TRainMaker) up.Add((On(filter, 0.03f, 0.02f, -0.012f), 0, Black, 0.12f));
            }
            var skim = Gear(EquipType.Skimmer);
            if (skim != null) up.Add((On(skim, -0.03f, 0.345f, 0), rimTop - 0.01f, Black,
                filter != null && filter.model == PM.FilterHOB ? 0.13f : 0));
            if (v.Land && pump != null) up.Add((On(pump, 0.01f, 0.004f, -0.01f), 0, Black, 0.12f));
            up.Sort((a, b) => b.at.x.CompareTo(a.at.x));
            foreach (var (at, h, c, under) in up) Power(at, h, c, under);

            if (skim != null) SkimmerAir(skim);
            if (filter != null)
            {
                if (filter.model == PM.FilterCanister) Canister(filter, 0.012f, 0.085f, 0.33f, 0.035f, Hx("9fd8c0"), Hx("2f8f7c"));
                else if (filter.model == PM.FilterTurbo) Canister(filter, 0.016f, 0.1f, 0.3f, 0.045f, Hx("454b54"), Hx("ffb020"));
                else if (filter.model == PM.TMistSystem) MistLine(On(filter, 0.062f, 0.118f, 0.09f), Hx("2b2f38"));
                else if (filter.model == PM.TRainMaker) MistLine(On(filter, 0.05f, 0.118f, 0.088f), Hx("5a6a78"));
            }
            if (pump != null)
            {
                if (v.Land) PoolLines(pump);
                else AirLine(pump);
            }
            Strip();
        }

        // ------------------------------------------------------------------ canister and turbo
        /// <summary>An outside filter on the floor: the intake pipe with its strainer sucks near the bottom, the clean water comes back
        /// through a
        /// spray bar right under the surface. Both go over the side of the tank (or over the back, if it stands there).</summary>
        void Canister(PropView pv, float r, float half, float portY, float portZ, Color32 hose, Color32 ring)
        {
            var at = FloorSpot(pv, new Vector3(half, 0.17f, half), out int side);
            pv.transform.localPosition = pv.transform.parent.InverseTransformPoint(transform.TransformPoint(at));
            var s = v.spec.size;
            float full = v.glassBottom + s.y * 0.92f, over = rimTop + r + 0.012f, low = v.baseY + 0.05f;
            float barY = Mathf.Max(low + 0.06f, full - 0.045f), barL = Mathf.Min(0.42f, s.x * 0.42f);
            // where they cross the rim: points on it, the way out and the way along
            Vector3 outw = side == 0 ? Vector3.back : new Vector3(side, 0, 0);
            float inX = side == 0 ? Mathf.Clamp(at.x, -hx + 0.06f, hx - 0.06f) : side * (hx - 0.03f - r);
            for (int i = 0; i < 2; i++)
            {
                bool back = i == 1; // (0 sucks, 1 pumps back)
                Vector3 rim, inside;
                if (side == 0)
                {
                    float x = inX + (back ? 0.05f + r : -0.02f);
                    rim = new Vector3(x, 0, BackAt(x));
                    inside = new Vector3(x, 0, InFront(x, r, low, full));
                }
                else
                {
                    float z = InFront(inX, r, low, full) + (back ? 0.045f + r * 2f : 0.004f);
                    rim = new Vector3(side * (SideAt(z) + 0.02f), 0, z);
                    inside = new Vector3(inX, 0, z);
                }
                var port = at + new Vector3(0, portY, back ? portZ : -portZ);
                var away = rim + outw * (r + 0.012f);
                Vector3 H(Vector3 p, float y) => new Vector3(p.x, y, p.z);
                var p = new List<Vector3> { port, port + Vector3.up * 0.07f };
                float gb = v.glassBottom + 0.05f;
                if (gb > portY + 0.18f)
                {
                    // clear of the stand's edge, then up along the glass
                    var clear = away + outw * (outline != null ? 0.05f : 0.03f);
                    p.Add(H(clear, gb - 0.12f));
                    p.Add(H(away, gb + 0.05f));
                }
                else p.Add(H(away, Mathf.Max(gb + 0.05f, portY + 0.12f)));
                p.Add(H(away, over));
                p.Add(H(inside, over));
                if (!back)
                {
                    p.Add(H(inside, low + 0.07f));
                    Line(p, r, hose, 0.05f, 8);
                    // the strainer
                    var foot = H(inside, low);
                    Cyl(foot, foot + Vector3.up * 0.085f, r + 0.006f, Black);
                    for (int k = 0; k < 4; k++) mb.Torus(foot + Vector3.up * (0.012f + k * 0.018f), r + 0.007f, 0.0022f, 10, 4, Grey);
                }
                else
                {
                    var along = side == 0 ? new Vector3(at.x > 0 ? -1 : 1, 0, 0) : new Vector3(-side, 0, 0);
                    var bar = H(inside, barY);
                    p.Add(bar);
                    p.Add(bar + along * 0.04f);
                    Line(p, r, hose, 0.035f, 8);
                    var end = bar + along * barL;
                    Cyl(bar + along * 0.035f, end, r * 0.95f, ring);
                    Cyl(end - along * 0.012f, end + along * 0.004f, r + 0.003f, Black);
                    for (float d = 0.075f; d < barL - 0.03f; d += 0.03f)
                        mb.Box(bar + along * d + new Vector3(0, -0.002f, r * 0.95f), new Vector3(0.007f, 0.007f, 0.003f), Black);
                }
                // couplings at the filter, a holder on the rim
                Cyl(port - Vector3.up * 0.004f, port + Vector3.up * 0.03f, r + 0.005f, ring);
                Clip(H(rim + (inside - rim).normalized * 0.01f, rimTop + 0.006f), side == 0 ? new Vector3(r * 2f + 0.012f, 0.012f, 0.036f)
                    : new Vector3(0.036f, 0.012f, r * 2f + 0.012f));
            }
            // its cable: down at the back, along the floor behind the stand
            var cord = at + new Vector3(0, 0.05f, -half);
            FloorPower(cord, new Vector3(at.x, Floor, at.z - half - 0.03f), Black);
        }

        // ------------------------------------------------------------------ air
        /// <summary>From the pump up behind the glass, over the rim, down to the stone the bubbles come from. The check valve keeps the
        /// water from
        /// running back into the pump in a power cut.</summary>
        void AirLine(PropView pump)
        {
            const float r = 0.0046f;
            var nip = On(pump, 0, 0.034f, -0.044f);
            var stone = v.bubbles != null ? v.bubbles.transform.localPosition : new Vector3(hx - 0.1f, v.baseY + 0.02f, -hz + 0.06f);
            float x = Mathf.Max(0, stone.x - 0.035f), off = 0.02f, full = v.glassBottom + v.spec.size.y * 0.92f;
            float zi = InFront(x, r, stone.y, full), bz = Mathf.Min(behindZ - 0.012f, BackAt(x) - 0.05f);
            var p = new List<Vector3> { nip, nip + new Vector3(0, 0, -0.03f), new Vector3(nip.x, 0.03f, Mathf.Min(bz, nip.z - 0.05f)),
                new Vector3(x, 0.03f, Mathf.Min(bz, nip.z - 0.05f)) };
            if (stand > 0.1f) p.Add(new Vector3(x, stand - 0.03f, bz));
            p.Add(new Vector3(x, v.glassBottom + 0.06f, BackAt(x) - off));
            p.Add(new Vector3(x, rimTop + 0.012f, BackAt(x) - off));
            p.Add(new Vector3(x, rimTop + 0.012f, zi));
            p.Add(new Vector3(x, stone.y + 0.03f, zi));
            p.Add(new Vector3(stone.x - 0.024f, stone.y + 0.004f, stone.z));
            p.Add(new Vector3(stone.x - 0.014f, stone.y + 0.002f, stone.z));
            Line(p, r, Air, 0.03f);
            Cyl(new Vector3(stone.x - 0.016f, stone.y, stone.z), new Vector3(stone.x + 0.018f, stone.y, stone.z), 0.0105f, Hx("5f86b8"));
            // check valve
            float vy = v.glassBottom + v.spec.size.y * 0.5f, vz = BackAt(x) - off;
            Cyl(new Vector3(x, vy, vz), new Vector3(x, vy + 0.022f, vz), 0.0095f, Hx("e8f4f0"));
            Cyl(new Vector3(x, vy + 0.022f, vz), new Vector3(x, vy + 0.034f, vz), 0.0095f, Hx("2f8f7c"));
            Clip(new Vector3(x, rimTop + 0.007f, BackAt(x) + 0.01f), new Vector3(0.018f, 0.011f, 0.03f));
            // suction cups hold it to the glass
            foreach (float k in new[] { 0.3f, 0.72f })
                mb.Sphere(new Vector3(x, Mathf.Lerp(stone.y, full, k), zi - 0.002f), new Vector3(0.0095f, 0.0095f, 0.0065f), 5, 8,
                    Hx("dff2f4"));
        }

        /// <summary>A skimmer breathes: a thin hose up to the rim, with a little red tap to set how much air it gets.</summary>
        void SkimmerAir(PropView skim)
        {
            const float r = 0.0042f;
            var a = On(skim, 0.052f, 0.04f, 0.05f);
            float x = a.x + 0.03f, z = InFront(x, r, a.y, top);
            var p = new List<Vector3> { a, new Vector3(x, a.y + 0.02f, a.z), new Vector3(x, a.y + 0.08f, z),
                new Vector3(x, rimTop + 0.03f, z),
                new Vector3(x, rimTop + 0.03f, z - 0.03f) };
            Line(p, r, Air, 0.02f);
            Cyl(new Vector3(x, rimTop + 0.03f, z - 0.03f), new Vector3(x, rimTop + 0.03f, z - 0.05f), 0.008f, Hx("d8402c"));
            Clip(new Vector3(x, rimTop + 0.007f, -hz - 0.004f), new Vector3(0.016f, 0.012f, 0.03f));
        }

        // ------------------------------------------------------------------ terrariums and vivariums
        /// <summary>One nozzle is not a rainforest: the line goes on under the lid, along the back, with a nozzle every hand and a
        /// half.</summary>
        void MistLine(Vector3 from, Color32 c)
        {
            const float r = 0.0042f;
            float y = top - 0.012f, end = (v.Land && Gear(EquipType.AirPump) != null ? Slot(EquipType.AirPump).x - 0.09f : hx - 0.05f);
            float z = Mathf.Max(from.z, -hz + 0.03f);
            if (end < from.x + 0.12f) return;
            Line(new List<Vector3> { from, new Vector3(from.x + 0.03f, y, z), new Vector3(end, y, z) }, r, c, 0.02f);
            int n = Mathf.Max(1, Mathf.RoundToInt((end - from.x) / 0.32f));
            for (int i = 1; i <= n; i++)
            {
                var q = new Vector3(Mathf.Lerp(from.x, end, i / (float)n), y, z);
                mb.RoundBox(q, new Vector3(0.018f, 0.014f, 0.014f), 0.004f, c, 1);
                var d = new Vector3(0, -0.8f, 0.6f);
                Cyl(q, q + d * 0.022f, 0.0062f, c);
                Cyl(q + d * 0.02f, q + d * 0.027f, 0.0036f, Hx("8fe0ff"));
            }
        }

        /// <summary>The pump behind the glass draws from the pool and lets the water out on top of the waterfall (or back into the
        /// pool).</summary>
        void PoolLines(PropView pump)
        {
            bool big = pump.model == PM.TRiverPump;
            float r = big ? 0.0115f : 0.0085f, r2 = big ? 0.0092f : 0.0062f;
            // (dark: they belong to the rocks, not to the picture)
            Color32 pipe = big ? Hx("34423f") : Hx("3a4450"), hose = pipe;
            // the wet spot nearest to the pump
            var a = On(pump, big ? -0.028f : -0.022f, 0.125f, big ? 0.078f : 0.074f);
            float line = v.PoolTopAt(1f), best = 1e9f;
            var wet = v.PoolDeep;
            for (int i = 0; i <= 24; i++) for (int j = 0; j <= 24; j++)
            {
                float x = Mathf.Lerp(-hx + 0.05f, hx - 0.05f, i / 24f), z = Mathf.Lerp(-hz + 0.05f, hz - 0.05f, j / 24f);
                if (v.BedY(x, z) > line - 0.03f || z < InFront(x, r + 0.012f, line - 0.05f, line)) continue;
                float d = Mathf.Abs(x - a.x) * 1.3f + z + hz;
                if (d < best) { best = d; wet = new Vector3(x, 0, z); }
            }
            float bed = v.BedY(wet.x, wet.z), zf = InFront(a.x, r, line, top),
                side = Mathf.Max(a.x, Mathf.Min(hx - r - 0.012f, a.x + 0.06f));
            var p = new List<Vector3> { a, new Vector3(a.x, top - 0.02f, a.z), new Vector3(side, top - 0.06f, Mathf.Max(a.z, zf)) };
            // (down the corner, along the ground at the side, into the water)
            float ground = Mathf.Max(line, v.BedY(side, zf)) + r + 0.004f;
            for (int i = 0; i <= 6; i++) ground = Mathf.Max(ground, v.BedY(side, Mathf.Lerp(zf, wet.z, i / 6f)) + r + 0.004f);
            if (wet.z - zf > 0.05f || Mathf.Abs(wet.x - side) > 0.05f)
            {
                p.Add(new Vector3(side, ground, Mathf.Max(a.z, zf)));
                p.Add(new Vector3(side, ground, wet.z));
                p.Add(new Vector3(wet.x, ground, wet.z));
            }
            else wet = new Vector3(side, 0, Mathf.Max(a.z, zf));
            float footY = Mathf.Min(bed + 0.008f, line - 0.03f);
            p.Add(new Vector3(wet.x, footY + 0.02f, wet.z));
            Line(p, r, pipe, 0.03f, 8);
            Cyl(new Vector3(wet.x, footY, wet.z), new Vector3(wet.x, footY + 0.03f, wet.z), r + 0.006f, Hx("20262e"));

            // the other way: up and over to the rocks
            var b = On(pump, big ? 0.037f : 0.034f, 0.125f, big ? 0.08f : 0.078f);
            FallView fall = null;
            foreach (var f in v.decorRoot.GetComponentsInChildren<FallView>())
                if (f.enabled && (fall == null || f.Spring.y > fall.Spring.y)) fall = f;
            p = new List<Vector3> { b };
            float y2 = top - 0.03f;
            Vector3 to;
            if (fall != null)
            {
                to = transform.InverseTransformPoint(fall.transform.TransformPoint(fall.Spring));
                float zb = Mathf.Min(Mathf.Max(InFront(to.x, r2, to.y, top), b.z), Mathf.Max(to.z - 0.02f, b.z));
                p.Add(new Vector3(b.x, y2, b.z));
                p.Add(new Vector3(b.x, y2, zb));
                p.Add(new Vector3(to.x, y2, zb));
                p.Add(new Vector3(to.x, to.y + 0.03f, zb));
                p.Add(to + Vector3.up * 0.012f);
            }
            else
            {
                // no rocks: it splashes straight into the pool
                to = new Vector3(Mathf.Clamp(wet.x - 0.05f, -hx + 0.04f, hx - 0.04f), line + 0.03f, wet.z);
                float zb = Mathf.Max(b.z, InFront(b.x, r2, line, top));
                p.Add(new Vector3(b.x, y2, b.z));
                p.Add(new Vector3(b.x, y2 - 0.02f, zb));
                p.Add(new Vector3(b.x, ground + 0.02f, zb));
                p.Add(new Vector3(to.x, ground + 0.02f, wet.z - 0.02f));
                p.Add(to);
            }
            Line(p, r2, hose, 0.03f, 8);
        }

        // ------------------------------------------------------------------ garden ponds
        /// <summary>Outdoors the power comes from a post on the lawn behind the pond, over cables that lie in the grass.</summary>
        void PondLines()
        {
            var filter = Gear(EquipType.Filter);
            var pump = Gear(EquipType.AirPump);
            float Lawn(Vector3 p)
            {
                var w = v.transform.TransformPoint(new Vector3(p.x, top + 0.6f, p.z));
                return Physics.Raycast(w, Vector3.down, out var h, 3f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)
                    ? v.transform.InverseTransformPoint(h.point).y : top - 0.1f;
            }
            float fx = Slot(EquipType.Filter).x, px = Slot(EquipType.AirPump).x;
            var post = new Vector3((fx + px) * 0.5f, 0, -hz - 0.75f);
            post.y = Lawn(post);
            Color32 body = Hx("3e4a40"), lid = Hx("566656");
            mb.RoundBox(post + Vector3.up * 0.16f, new Vector3(0.075f, 0.34f, 0.075f), 0.014f, body, 2);
            mb.RoundBox(post + Vector3.up * 0.335f, new Vector3(0.095f, 0.024f, 0.095f), 0.01f, lid, 2);
            for (int k = 0; k < 2; k++)
            {
                var pv = k == 0 ? filter : pump;
                float e = k == 0 ? -1 : 1, sy = post.y + 0.22f;
                // a socket with a flap on each side
                mb.RoundBox(new Vector3(post.x + e * 0.04f, sy, post.z), new Vector3(0.014f, 0.056f, 0.05f), 0.005f, lid, 1);
                if (pv == null) continue;
                bool uv = pv.model == PM.PondFilterUV;
                var a = k == 0 ? On(pv, uv ? 0.14f : 0.1f, 0.06f, -0.16f) : On(pv, pv.model == PM.PondAirPumpPro ? 0.05f : 0.04f, 0.05f,
                    pv.model == PM.PondAirPumpPro
                    ? -0.14f : -0.12f);
                var q = new Vector3(post.x + e * 0.075f, sy, post.z);
                var p = new List<Vector3> { a, a + new Vector3(0, -0.01f, -0.05f) };
                for (int i = 1; i <= 5; i++)
                {
                    // (down to the lawn and over it, not in a dead straight line)
                    float t = i / 5f;
                    var g = Vector3.Lerp(new Vector3(a.x, 0, -hz - 0.4f), new Vector3(q.x + e * 0.05f, 0, q.z), t);
                    g.z += Mathf.Sin(t * Mathf.PI * 2f) * 0.035f;
                    g.y = Lawn(g) + 0.008f;
                    p.Add(g);
                }
                p.Add(new Vector3(q.x + e * 0.03f, sy - 0.05f, q.z));
                p.Add(q);
                Line(p, 0.006f, Black, 0.08f);
                mb.RoundBox(new Vector3(post.x + e * 0.062f, sy, post.z), new Vector3(0.036f, 0.03f, 0.03f), 0.008f, Black, 1);
            }
        }
    }
}
