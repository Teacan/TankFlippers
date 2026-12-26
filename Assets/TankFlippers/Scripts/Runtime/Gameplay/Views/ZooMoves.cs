using System.Collections.Generic;
using UnityEngine;
using Kind = TF.ZooArt.Kind;

namespace TF
{
    /// <summary>How the zoo animals made in Blender move (ZooView decides where they go): gaits, grazing, a bear that stands up and
    /// waves, a peacock that opens its fan, hopping kangaroos, sea lions with a ball, capybaras in their hot tub, ducks in a row.</summary>
    public partial class ZooView
    {
        // ------------------------------------------------------------------ on four legs, or two
        void Animal(Beast b, float dt, float time, float lie, float down, float w, float idle, Vector3? guest, bool close)
        {
            var g = b.g;
            if (g.kind == Kind.Kangaroo || g.kind == Kind.KangarooMum)
            {
                Kangaroo(b, dt, time, down, idle, close);
                return;
            }
            float drop = lie * 0.66f * g.legLen, bob = Mathf.Abs(Mathf.Sin(w * 2f)) * 0.014f * b.blend,
                breath = Mathf.Sin(time * 1.4f) * 0.004f;
            ZooArt.Walk(g, w, b.amp * b.blend, lie);
            g.body.localPosition = new Vector3(0, bob - drop + breath, 0);
            g.body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(w) * 1.5f * b.blend);
            float nod = Mathf.Sin(w * 2f) * 2.5f * b.blend, chew = down * Mathf.Sin(time * 5f) * 3f, tilt = Mathf.Sin(time * 0.6f) * 4f;
            ZooArt.Look(g, nod + chew - lie * 6f, b.act + idle, tilt, down);
            float flick = Mathf.Max(0, Mathf.Sin(time * 0.9f) - 0.82f) * 5.5f;
            ZooArt.Ears(g, flick * 34f * Mathf.Abs(Mathf.Sin(time * 15f)), Mathf.Max(0, Mathf.Sin(time * 0.7f + 2f) - 0.85f) * 170f);
            ZooArt.Tail(g, Mathf.Sin(time * 1.7f) * 15f + Mathf.Sin(w) * 5f * b.blend, Mathf.Sin(time * 1.1f) * 5f);
            switch (g.kind)
            {
                case Kind.Tiger:
                    if (b.cool < 0)
                    {
                        if (close) Sfx.At(SfxId.Roar, g.tf.position + Vector3.up, 0.5f, 1.12f);
                        b.cool = R(18f, 38f);
                    }
                    break;
                case Kind.Bear: StandUp(b, dt, time, close && lie < 0.05f && !b.walking); break;
                case Kind.Goat:
                case Kind.Sheep:
                    if (b.cool < 0)
                    {
                        if (close) Sfx.At(SfxId.Squeak, g.tf.position + Vector3.up * 0.8f, 0.22f, g.kind == Kind.Goat ? 0.62f : 0.5f);
                        b.cool = R(7f, 22f);
                    }
                    break;
                case Kind.Peacock:
                case Kind.Peahen:
                case Kind.Ostrich:
                case Kind.Duck: Feathers(b, dt, time, w, down, close); break;
            }
        }

        /// <summary>A guest at the fence: the bear gets up on its hind legs and waves.</summary>
        void StandUp(Beast b, float dt, float time, bool greets)
        {
            if (b.cool < 0 && greets && b.stand <= 0) { b.standT = R(4f, 7f); b.cool = R(16f, 30f); }
            b.standT -= dt;
            b.stand = Mathf.MoveTowards(b.stand, b.standT > 0 && greets ? 1f : 0f, dt * 1.1f);
            if (b.stand <= 0) return;
            var g = b.g;
            float s = Mathf.SmoothStep(0, 1, b.stand);
            var up = Quaternion.Euler(-72f * s, 0, 0);
            var hip = g.bl.haunch;
            g.body.localRotation = up;
            g.body.localPosition = hip - up * hip + Vector3.up * (0.02f * s);
            for (int i = 2; i < 4; i++) g.bl.leg[i].localRotation = Quaternion.Euler(70f * s, 0, 0);
            float wave = Mathf.Sin(time * 7f) * 26f * s;
            g.bl.leg[0].localRotation = Quaternion.Euler(18f * s, 0, 12f * s);
            g.bl.shin[0].localRotation = Quaternion.Euler(-30f * s, 0, 0);
            g.bl.leg[1].localRotation = Quaternion.Euler(-66f * s, 0, (-34f + wave) * s);
            g.bl.shin[1].localRotation = Quaternion.Euler(-24f * s, 0, wave * 0.5f);
            g.bl.neck.localRotation = Quaternion.Euler(34f * s, 0, 0);
            g.bl.head.localRotation = Quaternion.Euler(34f * s, 0, Mathf.Sin(time * 1.6f) * 8f);
        }

        void Feathers(Beast b, float dt, float time, float w, float down, bool close)
        {
            var g = b.g;
            // birds nod with every step
            float peck = Mathf.Sin(w * 2f) * 7f * b.blend;
            g.bl.neck.localRotation *= Quaternion.Euler(peck, 0, 0);
            g.bl.head.localRotation *= Quaternion.Euler(-peck, 0, 0);
            float flap = Mathf.Max(0, Mathf.Sin(time * 0.37f) - 0.93f) * 14f, wing = flap * (24f + Mathf.Sin(time * 24f) * 26f);
            if (g.kind == Kind.Ostrich) wing += b.blend * 10f;
            if (g.bl.wingL != null)
            {
                g.bl.wingL.localRotation = Quaternion.Euler(0, 0, wing);
                g.bl.wingR.localRotation = Quaternion.Euler(0, 0, -wing);
            }
            if (g.kind == Kind.Duck) g.body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(w) * 8f * b.blend);
            if (g.bl.fan == null) return;
            // the peacock: shows off for whoever stands close, and for the hens every now and then
            if (b.cool < 0 && b.fan <= 0 && !b.walking)
            {
                b.fanT = R(7f, 13f);
                b.cool = close ? R(20f, 34f) : R(28f, 60f);
                b.t = Mathf.Max(b.t, b.fanT + 1f);
                b.downTo = 0;
                if (close) Sfx.At(SfxId.Squeak, g.tf.position + Vector3.up, 0.3f, 0.7f);
            }
            b.fanT -= dt;
            b.fan = Mathf.MoveTowards(b.fan, b.fanT > 0 ? 1f : 0f, dt * 0.9f);
            float f = Mathf.SmoothStep(0, 1, b.fan), shake = Mathf.Sin(time * 38f) * 1.3f * f;
            g.bl.fan.gameObject.SetActive(b.fan > 0.01f);
            g.bl.train.gameObject.SetActive(b.fan < 0.35f);
            g.bl.fan.localScale = new Vector3(Mathf.Lerp(0.12f, 1.15f, f), 1.15f * Mathf.Lerp(0.8f, 1f, f), 1.15f);
            g.bl.fan.localRotation = Quaternion.Euler(Mathf.Lerp(-96f, -12f, f), 0, shake);
            if (f > 0.5f) g.tf.localRotation = Quaternion.Euler(0, b.yaw + Mathf.Sin(time * 0.8f) * 22f, 0);
        }

        /// <summary>Where in its leap a kangaroo is: 0..1 through the air, 0 while it gathers itself.</summary>
        static float Leap(float phase)
        {
            float c = Mathf.Repeat(phase, 1f);
            return c < 0.7f ? c / 0.7f : 0f;
        }

        void Kangaroo(Beast b, float dt, float time, float down, float idle, bool close)
        {
            var g = b.g;
            float u = Leap(b.phase), hop = b.blend * 4f * u * (1f - u), away = b.blend * Mathf.Sin(u * Mathf.PI),
                crouch = b.blend * (u <= 0f ? 1f : 0f);
            b.soft = Mathf.Lerp(b.soft, crouch, 1f - Mathf.Exp(-14f * dt));
            ZooArt.Hop(g, away * (1f - u * 0.5f), b.soft);
            g.body.localPosition = new Vector3(0, hop * 0.34f - b.soft * 0.035f + Mathf.Sin(time * 1.4f) * 0.004f, 0);
            g.body.localRotation = Quaternion.Euler(b.blend * 16f - away * 8f, 0, 0);
            var bl = g.bl;
            float scratch = Mathf.Clamp01((Mathf.Sin(time * 0.5f) - 0.6f) * 5f) * (1f - b.blend) * (1f - down);
            bl.chest.localRotation = Quaternion.Euler(down * 52f, 0, 0);
            bl.leg[0].localRotation = Quaternion.Euler(b.blend * 14f - down * 46f, 0, 0);
            bl.leg[1].localRotation = Quaternion.Euler(b.blend * 14f - down * 46f - scratch * 34f, 0, 0);
            bl.shin[1].localRotation = Quaternion.Euler(scratch * (-40f + Mathf.Sin(time * 15f) * 22f), 0, 0);
            ZooArt.Look(g, -b.blend * 12f + Mathf.Sin(time * 1.3f) * 3f, b.act + idle, Mathf.Sin(time * 0.7f) * 5f, down);
            float ear = Mathf.Round(Mathf.Sin(time * 0.9f) * 1.4f) * 26f;
            ZooArt.Ears(g, Mathf.Max(0, ear), Mathf.Max(0, -ear));
            // the tail swings against the leap
            for (int i = 0; i < bl.tail.Length; i++)
                bl.tail[i].localRotation = Quaternion.Euler(i == 0 ? -away * 26f : away * 9f, Mathf.Sin(time * 1.2f + i) * 3f, 0);
        }

        // ------------------------------------------------------------------ up in the branches (red pandas)
        void Resting(Beast b, float time, float scratch)
        {
            var g = b.g;
            float lie = 0.75f + 0.1f * Mathf.Sin(time * 0.8f);
            ZooArt.Walk(g, 0, 0, lie);
            g.body.localPosition = Vector3.down * (0.6f * g.legLen * lie);
            g.body.localRotation = Quaternion.identity;
            ZooArt.Look(g, Mathf.Sin(time * 1.1f) * 4f, Mathf.Round(Mathf.Sin(time * 0.6f) * 1.6f) * 30f, scratch * 14f, 0);
            ZooArt.Ears(g, scratch * 30f * Mathf.Abs(Mathf.Sin(time * 14f)), 0);
            ZooArt.Tail(g, Mathf.Sin(time * 0.9f) * 20f, 14f);
            g.tf.localPosition = b.pos;
            g.tf.localRotation = Quaternion.Euler(0, b.yaw, 0);
        }

        void Climbing(Beast b, Vector3 way, float k)
        {
            var g = b.g;
            float up = Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, s = Mathf.Sin(k * Mathf.PI);
            ZooArt.Walk(g, k * Mathf.PI * 2f * Mathf.Max(1f, Mathf.Round(way.magnitude * 1.6f)), 30f, 0);
            g.body.localPosition = Vector3.zero;
            g.body.localRotation = Quaternion.Euler(-up * Mathf.Clamp01(s * 2f), 0, 0);
            ZooArt.Look(g, 0, 0, 0, 0);
            ZooArt.Tail(g, Mathf.Sin(k * 9f) * 14f, 8f);
        }

        // ------------------------------------------------------------------ in the water
        /// <summary>Sea lions: long loops behind the glass, and a leap out of the water now and then.</summary>
        void Cruise(Beast b, float dt, float time, bool close)
        {
            var g = b.g;
            var bl = g.bl;
            float rx = b.area.width * 0.5f - 0.7f, rz = b.area.height * 0.5f - 0.7f, a = time * 2.6f / Mathf.Max(1f, (rx + rz) * 0.5f);
            Vector3 P(float q) => new Vector3(b.area.center.x + Mathf.Cos(q) * rx * (0.74f + 0.26f * Mathf.Sin(q * 0.37f + b.ph)),
                b.y + 0.18f * Mathf.Sin(q * 2.1f + b.ph),
                b.area.center.y + Mathf.Sin(q) * rz * (0.74f + 0.26f * Mathf.Cos(q * 0.53f + b.ph)));
            b.cool -= dt;
            if (b.cool < 0) { b.hop = 0; b.cool = R(9f, 22f); }
            float up = 0, pitch = 0;
            if (b.hop >= 0)
            {
                float was = b.hop;
                b.hop += dt / 1.5f;
                up = 6.4f * b.hop * (1f - b.hop);
                pitch = Mathf.Lerp(-52f, 52f, b.hop);
                if (live && close)
                    foreach (var at in new[] { 0.16f, 0.84f })
                        if (was < at && b.hop >= at)
                        {
                            Fx.Splash(g.tf.position + Vector3.up * 0.2f, Vector3.up, 9);
                            Sfx.At(SfxId.Splash, g.tf.position, 0.4f, 1.1f);
                        }
                if (b.hop >= 1f) b.hop = -1f;
            }
            var p = P(a);
            var d = P(a + 0.05f) - p;
            b.pos = p + Vector3.up * up;
            g.tf.localPosition = b.pos;
            g.tf.localRotation = Quaternion.LookRotation(d) * Quaternion.Euler(pitch + 14f, 0, Mathf.Sin(a * 1.7f) * 26f);
            // stretched out: the neck forward, a wave from the hips to the flippers
            float s = Mathf.Sin(time * 5f);
            bl.neck.localRotation = Quaternion.Euler(44f, 0, 0);
            bl.head.localRotation = Quaternion.Euler(6f, Mathf.Sin(time * 0.9f) * 16f, 0);
            bl.hips.localRotation = Quaternion.Euler(-10f + s * 8f, 0, 0);
            bl.tail[0].localRotation = Quaternion.Euler(-6f + Mathf.Sin(time * 5f - 0.8f) * 12f, 0, 0);
            bl.tail[1].localRotation = Quaternion.Euler(Mathf.Sin(time * 5f - 1.6f) * 16f, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                bl.leg[i].localRotation = Quaternion.Euler(0, side * 14f, side * (12f + Mathf.Sin(time * 2.4f) * 26f));
                bl.shin[i].localRotation = Quaternion.Euler(0, 0, side * Mathf.Sin(time * 2.4f - 0.7f) * 18f);
            }
        }

        /// <summary>A sea lion on its rock: with a ball it balances it, throws it up and claps for itself; without one it suns
        /// itself.</summary>
        void Perform(Beast b, float dt, float time, Vector3? guest, bool close)
        {
            var g = b.g;
            var bl = g.bl;
            float c = Mathf.Repeat(time, 9.5f), up = 0, clap = 0;
            bool star = b.prop != null;
            if (star)
            {
                if (c > 4.6f && c < 6.0f) up = 4f * ((c - 4.6f) / 1.4f) * (1f - (c - 4.6f) / 1.4f);
                clap = c > 6.4f && c < 8.6f ? 1f : 0f;
            }
            else clap = close && c > 6f && c < 7.5f ? 1f : 0f;
            b.act = Mathf.MoveTowards(b.act, clap, dt * 4f);
            float sway = Mathf.Sin(time * 2.1f) * 5f, nose = star ? -38f - up * 9f : -6f + Mathf.Sin(time * 0.6f) * 9f;
            if (guest.HasValue && close && !star)
            {
                var d = guest.Value - b.pos;
                b.yaw = Mathf.MoveTowardsAngle(b.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 40f * dt);
            }
            g.tf.localPosition = b.pos;
            g.tf.localRotation = Quaternion.Euler(0, b.yaw + (star ? Mathf.Sin(time * 0.7f) * 10f : 0), 0);
            g.body.localPosition = Vector3.up * (Mathf.Sin(time * 1.5f) * 0.004f + Mathf.Abs(Mathf.Sin(time * 9f)) * 0.012f * b.act);
            bl.neck.localRotation = Quaternion.Euler(nose * 0.4f, sway, 0);
            bl.head.localRotation = Quaternion.Euler(nose * 0.6f, star ? sway : Mathf.Sin(time * 0.45f) * 34f, sway * 0.6f);
            bl.tail[0].localRotation = Quaternion.Euler(-4f + Mathf.Sin(time * 1.3f) * 5f, 0, 0);
            bl.tail[1].localRotation = Quaternion.Euler(-10f + Mathf.Sin(time * 2.2f) * 12f - b.act * 14f, 0, 0);
            float beat = Mathf.Sin(time * 11f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                bl.leg[i].localRotation = Quaternion.Euler(-34f * b.act, 0, s * b.act * (8f + beat * 20f));
                bl.shin[i].localRotation = Quaternion.Euler(-26f * b.act, 0, s * b.act * beat * 12f);
            }
            if (b.act > 0.8f && close && beat > 0.95f && b.hop < 0)
            {
                Sfx.At(SfxId.Bonk, g.tf.position, 0.16f, 1.6f);
                b.hop = 0;
            }
            if (beat < 0) b.hop = -1f;
            if (!star) return;
            var tip = bl.head.TransformPoint(new Vector3(0, 0.03f, 0.16f));
            b.prop.position = tip + Vector3.up * (0.17f + up * 1.7f) + g.tf.right * (Mathf.Sin(time * 3.3f) * 0.012f);
            b.prop.rotation = Quaternion.Euler(up * 300f + time * 40f, time * 90f, 0);
        }

        /// <summary>Capybaras in hot water: nothing happens, and that is the point.</summary>
        void Soak(Beast b, float time, Vector3? guest, bool close)
        {
            var g = b.g;
            float look = 0;
            if (close)
            {
                var d = guest.Value - b.pos;
                look = Mathf.Clamp(Mathf.DeltaAngle(b.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), -55f, 55f);
            }
            b.act = Mathf.Lerp(b.act, look, 0.02f);
            g.tf.localPosition = b.pos + Vector3.up * Mathf.Sin(time * 0.9f) * 0.012f;
            g.tf.localRotation = Quaternion.Euler(0, b.yaw, 0);
            ZooArt.Walk(g, 0, 0, 1f);
            ZooArt.Look(g, -14f + Mathf.Sin(time * 0.5f) * 2f, b.act, 0, 0);
            float flick = Mathf.Max(0, Mathf.Sin(time * 0.8f) - 0.9f) * 9f;
            ZooArt.Ears(g, flick * 40f * Mathf.Abs(Mathf.Sin(time * 16f)), flick * 22f);
        }

        /// <summary>Ducks: one swims where it likes, the others follow the tail in front of them; now and then one stands on its
        /// head.</summary>
        void Paddle(Beast b, float dt, float time)
        {
            var g = b.g;
            Vector3 to;
            if (b.leader != null)
            {
                // (a chain: everybody a duck's length behind the next)
                var f = b.leader;
                to = f.pos - Quaternion.Euler(0, f.yaw, 0) * Vector3.forward * (0.34f * (f.g.tf.localScale.y + g.tf.localScale.y) + 0.12f)
                    - b.pos;
            }
            else
            {
                b.t -= dt;
                to = b.goal - b.pos;
                to.y = 0;
                if (to.magnitude < 0.5f || b.t <= 0)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        b.goal = Spot(b);
                        if (!Blocked(b, b.pos, b.goal)) break;
                    }
                    b.t = 25f;
                }
            }
            to.y = 0;
            float dist = to.magnitude, want = dist > 0.02f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : b.yaw;
            float sp = b.leader == null ? 0.42f : Mathf.Clamp(dist * 1.6f, 0f, 0.85f);
            b.yaw = Mathf.MoveTowardsAngle(b.yaw, want, (b.leader == null ? 50f : 190f) * dt * Mathf.Clamp01(dist * 4f));
            b.pos += Quaternion.Euler(0, b.yaw, 0) * Vector3.forward
                * (sp * dt * Mathf.Clamp01(1.3f - Mathf.Abs(Mathf.DeltaAngle(b.yaw, want)) / 80f));
            b.cool -= dt;
            if (b.cool < 0 && b.leader == null) { b.fanT = R(2f, 3.5f); b.cool = R(12f, 26f); }
            b.fanT -= dt;
            b.fan = Mathf.MoveTowards(b.fan, b.fanT > 0 ? 1f : 0f, dt * 2.6f);
            float dip = Mathf.SmoothStep(0, 1, b.fan), s = Mathf.Sin(time * 9f);
            g.tf.localPosition = b.pos + Vector3.up * (Mathf.Sin(time * 1.7f) * 0.008f);
            g.tf.localRotation = Quaternion.Euler(0, b.yaw, Mathf.Sin(time * 1.3f) * 3f);
            // tail up, head down
            g.body.localRotation = Quaternion.Euler(dip * 78f, 0, dip * Mathf.Sin(time * 8f) * 7f);
            g.body.localPosition = new Vector3(0, dip * 0.12f, dip * -0.24f);
            g.bl.leg[0].localRotation = Quaternion.Euler(s * 30f, 0, 0);
            g.bl.leg[1].localRotation = Quaternion.Euler(-s * 30f, 0, 0);
            ZooArt.Look(g, Mathf.Sin(time * 2f) * 3f, Mathf.Round(Mathf.Sin(time * 0.5f + b.ph) * 1.4f) * 24f * (1f - dip), 0, 0);
            if (b.leader == null && b.cool > 6f && b.cool < 6f + dt && live && Near(b, 14f))
                Sfx.At(SfxId.Squeak, g.tf.position, 0.25f, 0.55f);
        }

        /// <summary>Round and round under the roof of the aviary.</summary>
        void Fly(Beast b, float time)
        {
            float rx = b.area.width * 0.5f - 0.6f, a = time * 0.8f * (b.ph > 30f ? 1f : -1f);
            Vector3 P(float q) => new Vector3(b.area.center.x + Mathf.Cos(q) * rx * (0.7f + 0.3f * Mathf.Sin(q * 0.41f + b.ph)),
                b.y + 0.5f * Mathf.Sin(q * 1.3f + b.ph),
                b.area.center.y + Mathf.Sin(q) * rx * (0.7f + 0.3f * Mathf.Cos(q * 0.57f + b.ph)));
            var p = P(a);
            var d = P(a + (b.ph > 30f ? 0.06f : -0.06f)) - p;
            b.pos = p;
            b.g.tf.localPosition = p;
            // flapping for a while, then gliding
            float glide = Mathf.Clamp01((Mathf.Sin(time * 0.7f) - 0.3f) * 4f), f = Mathf.Sin(time * 17f) * 44f * (1f - glide) + 6f;
            b.g.tf.localRotation =
                Quaternion.LookRotation(d) * Quaternion.Euler(58f, 0, 0) * Quaternion.Euler(0, 0, b.ph > 30f ? -14f : 14f);
            b.g.armL.localRotation = Quaternion.Euler(0, 0, -78f + f);
            b.g.armR.localRotation = Quaternion.Euler(0, 0, 78f - f);
            b.g.head.localRotation = Quaternion.Euler(-44f, 0, 0);
        }

        float steamT;
        void Steaming(float dt, Vector3? guest)
        {
            steamT -= dt;
            if (steamT > 0 || !live || !guest.HasValue || steams.Count == 0) return;
            steamT = 0.16f;
            var p = steams[r.Next(steams.Count)];
            if ((guest.Value - p).sqrMagnitude > 40f * 40f) return;
            Fx.Smoke(root.TransformPoint(p + new Vector3(R(-1.2f, 1.2f), 0.1f, R(-0.8f, 0.8f))));
        }

        bool Near(Beast b, float dist)
        {
            var cam = PlayerController.Cam;
            return cam != null && (cam.transform.position - b.g.tf.position).sqrMagnitude < dist * dist;
        }

        // ------------------------------------------------------------------ the bear and the salmon
        /// <summary>A salmon that leaps up the little fall in front of a bear, again and again. Sometimes it doesn't come down.</summary>
        class Leaper
        {
            public Transform tf;
            public Vector3 from, to;
            public float ph;
            public Beast bear;
            public bool caught;
            public int round = -1;
        }

        readonly List<Leaper> leapers = new List<Leaper>();

        public void Salmon(Vector3 from, Vector3 to, Beast bear)
        {
            var mb = new MB();
            Color32 pink = Mats.C32("f08a7a"), back = Mats.C32("5a7a8a");
            mb.Sphere(Vector3.zero, new Vector3(0.075f, 0.11f, 0.32f), pink, 9, 14);
            mb.Sphere(new Vector3(0, 0.035f, 0), new Vector3(0.066f, 0.088f, 0.3f), back, 8, 12);
            mb.Push(new Vector3(0, 0, -0.36f), Quaternion.identity);
            foreach (var s in new[] { -1f, 1f })
            {
                mb.Push(Vector3.zero, Quaternion.Euler(s * 36f, 0, 0));
                mb.Sphere(new Vector3(0, 0, -0.08f), new Vector3(0.014f, 0.045f, 0.12f), back, 5, 8);
                mb.Pop();
            }
            mb.Pop();
            foreach (var s in new[] { -1f, 1f }) mb.Sphere(new Vector3(s * 0.066f, 0.03f, 0.22f), 0.02f, Mats.C32("1c1a22"), 5, 7);
            var tf = Mats.MakeObj("Salmon", mb.ToMesh("salmon"), Mats.Vertex, pen).transform;
            leapers.Add(new Leaper { tf = tf, from = from + Shift, to = to + Shift, ph = R(0, 5f), bear = bear });
        }

        void Salmons()
        {
            foreach (var l in leapers)
            {
                float c = (t + l.ph) / 4.6f;
                int round = Mathf.FloorToInt(c);
                float u = (c - round) * 4.6f / 1.25f;
                if (round != l.round) { l.round = round; l.caught = l.bear != null && r.NextDouble() < 0.4; }
                bool mouth = l.caught && u > 0.52f && u < 3.0f;
                l.tf.gameObject.SetActive(u < 1f || mouth);
                if (mouth)
                {
                    // crosswise between the teeth
                    var h = l.bear.g.bl.head;
                    l.tf.position = h.TransformPoint(new Vector3(0, -0.07f, 0.23f));
                    l.tf.rotation = h.rotation * Quaternion.Euler(0, 90f, Mathf.Sin(t * 22f) * 14f * Mathf.Clamp01(2.4f - u));
                }
                else if (u < 1f)
                {
                    var p = Vector3.Lerp(l.from, l.to, u);
                    l.tf.localPosition = p + Vector3.up * (4f * u * (1f - u) * 1.35f);
                    var d = (l.to - l.from) + Vector3.up * ((1f - 2f * u) * 5.4f);
                    l.tf.localRotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, Mathf.Sin(t * 26f) * 16f, 0);
                }
                if (l.bear != null) l.bear.stand = u < 1.1f ? Mathf.Clamp01(u * 2f) : 0f;
            }
        }

        /// <summary>The bear in the brook: watches the fall, snaps when the fish is up.</summary>
        void Fisher(Beast b, float dt, float time)
        {
            var g = b.g;
            b.act = Mathf.Lerp(b.act, b.stand, 1f - Mathf.Exp(-9f * dt));
            g.tf.localPosition = b.pos;
            g.tf.localRotation = Quaternion.Euler(0, b.yaw, 0);
            ZooArt.Walk(g, 0, 0, 0);
            g.body.localPosition = Vector3.up * (Mathf.Sin(time * 1.4f) * 0.004f);
            float snap = Mathf.Sin(Mathf.Clamp01(b.act) * Mathf.PI);
            ZooArt.Look(g, 14f - b.act * 44f + snap * 8f, Mathf.Sin(time * 0.7f) * 10f * (1f - b.act), 0, 0);
            g.bl.leg[1].localRotation = Quaternion.Euler(-snap * 62f, 0, 0);
            g.bl.shin[1].localRotation = Quaternion.Euler(-snap * 20f, 0, 0);
            ZooArt.Ears(g, Mathf.Max(0, Mathf.Sin(time * 0.9f) - 0.9f) * 200f, 0);
        }
    }
}
