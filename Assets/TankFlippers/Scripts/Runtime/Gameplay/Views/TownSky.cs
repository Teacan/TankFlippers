using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The town when it rains and when it gets dark: umbrellas go up, headlights go on.</summary>
    public partial class TownView
    {
        // ------------------------------------------------------------------ umbrellas
        static readonly string[] UmbrellaCols = { "e8504c", "2f8fd8", "f2b830", "3aa870", "8a5ad0", "30343c", "f07ab0", "f4f0e6" };
        static readonly Dictionary<int, Mesh> umbrellas = new Dictionary<int, Mesh>();

        static Mesh Umbrella(int kind)
        {
            if (umbrellas.TryGetValue(kind, out var m) && m != null) return m;
            var mb = new MB();
            Color32 a = Mats.C32(UmbrellaCols[kind]), b = kind % 3 == 0 ? Mats.C32("f8f4ea") : Mats.Shade(a, 0.86f), pole = Mats.C32("4a3a30");
            const int Ribs = 8;
            // the canopy: eight panels that sag between their ribs, seen from below as well
            for (int i = 0; i < Ribs; i++)
            {
                float a0 = i / (float)Ribs * Mathf.PI * 2f, a1 = (i + 1) / (float)Ribs * Mathf.PI * 2f, am = (a0 + a1) * 0.5f;
                Vector3 P(float ang, float r, float y) => new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                Color32 c = i % 2 == 0 ? a : b;
                Vector3 top = new Vector3(0, 0.98f, 0), i0 = P(a0, 0.3f, 0.92f), i1 = P(a1, 0.3f, 0.92f), o0 = P(a0, 0.56f, 0.74f), o1 = P(a1, 0.56f, 0.74f),
                    om = P(am, 0.5f, 0.765f);
                mb.QuadFace(top, i1, i0, top, c, true);
                mb.QuadFace(i0, i1, om, i0, c, true);
                mb.QuadFace(i0, om, o0, i0, c, true);
                mb.QuadFace(i1, o1, om, i1, c, true);
                mb.Sphere(o0, 0.012f, pole, 4, 5);
            }
            mb.Cylinder(new Vector3(0, -0.12f, 0), 1.14f, 0.011f, 0.011f, 6, pole);
            mb.Cylinder(new Vector3(0, -0.16f, 0), 0.13f, 0.02f, 0.02f, 8, Mats.C32("8a5a34"));
            return umbrellas[kind] = mb.ToMesh("umbrella" + kind);
        }

        /// <summary>Up when it starts to rain, one after the other; every fifth just gets wet.</summary>
        void UpdateUmbrella(Ped p, int i, float dt)
        {
            bool want = i % 5 != 4 && DayTime.Rain > 0.25f + 0.08f * (i % 7) && p.down <= 0;
            p.open = Mathf.MoveTowards(p.open, want ? 1f : 0f, dt * 2.5f);
            if (p.open <= 0)
            {
                if (p.umbrella != null && p.umbrella.activeSelf) Hold(p, false);
                return;
            }
            if (p.umbrella == null) p.umbrella = Mats.MakeObj("Umbrella", Umbrella(i % UmbrellaCols.Length), Mats.VertexCullOff, p.rig.transform.parent);
            if (!p.umbrella.activeSelf) Hold(p, true);
            // the hand in front of the shoulder, the pole upright and a little into the wind
            var hand = p.rig.fistR != null ? p.rig.fistR.position : p.rig.transform.position + Vector3.up * 1.05f;
            var t = p.umbrella.transform;
            t.position = hand;
            t.rotation = p.rig.transform.parent.rotation * Quaternion.Euler(6f + 2f * Mathf.Sin(this.t * 1.7f + i), 0, 8f);
            float k = Mathf.SmoothStep(0.12f, 1f, p.open);
            t.localScale = new Vector3(k, 1f, k);
        }

        static void Hold(Ped p, bool on)
        {
            p.umbrella.SetActive(on);
            p.rig.gripping = on;
            p.rig.armOverride = on;
            if (on) p.rig.armTarget = Quaternion.Euler(-78f, 14f, 0);
        }

        /// <summary>People are lent to the town (Folk): they give their umbrella back.</summary>
        void UmbrellasDown()
        {
            foreach (var p in peds) if (p.umbrella != null && p.rig != null) Hold(p, false);
        }

        /// <summary>Tests: how many umbrellas are up.</summary>
        public int UmbrellasUp()
        {
            int n = 0;
            foreach (var p in peds) if (p.umbrella != null && p.umbrella.activeSelf) n++;
            return n;
        }

        /// <summary>Tests: the open umbrella nearest to a point.</summary>
        public Transform NearestUmbrella(Vector3 at)
        {
            Transform best = null;
            foreach (var p in peds)
            {
                if (p.umbrella == null || !p.umbrella.activeSelf) continue;
                var u = p.umbrella.transform;
                if (best == null || (u.position - at).sqrMagnitude < (best.position - at).sqrMagnitude) best = u;
            }
            return best;
        }

        // ------------------------------------------------------------------ headlights
        /// <summary>Where the traffic's headlights are and which way they shine.</summary>
        public IEnumerable<(Vector3 p, Vector3 f)> Headlights()
        {
            foreach (var c in cars) if (c.tf != null) yield return (c.tf.position + c.tf.forward * (c.len * 0.5f) + Vector3.up * 0.7f, c.tf.forward);
        }
    }
}
