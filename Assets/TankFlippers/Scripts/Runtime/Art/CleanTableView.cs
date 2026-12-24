using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The unfolded cleaning table's moving parts: X legs, the suitcase lid as a backboard and the ring-light
    /// magnifier unfold when it appears; a brass gimbal (fork + two rings) holds whatever sits on the turntable.</summary>
    public class CleanTableView : MonoBehaviour
    {
        Transform vis, legs, lid, lamp, fork, outer, inner;
        Light lampLight;
        MeshFilter forkMf, outerMf, innerMf;
        float anim = 1f, findT;
        PropRt table, item;
        int shownR = -1;
        static readonly Dictionary<int, (Mesh fork, Mesh outer, Mesh inner)> gimbals = new Dictionary<int, (Mesh, Mesh, Mesh)>();
        static readonly Vector3 LegPivot = new Vector3(0, 0.82f, 0), LidPivot = new Vector3(0, 0.86f, 0.31f),
            LampPivot = new Vector3(0.42f, 0.862f, 0.2f);

        public static CleanTableView Attach(PropView pv)
        {
            var v = pv.gameObject.AddComponent<CleanTableView>();
            v.vis = pv.mf.transform;
            v.legs = Part("Legs", PropArt.TableLegs(), v.vis, LegPivot);
            v.lid = Part("Lid", PropArt.TableLid(), v.vis, LidPivot);
            v.lamp = Part("Lamp", PropArt.TableLamp(), v.vis, LampPivot);
            v.fork = Part("GimbalFork", null, v.vis, Vector3.zero);
            v.forkMf = v.fork.GetComponent<MeshFilter>();
            v.outer = Part("GimbalOuter", null, v.vis, Vector3.zero);
            v.outerMf = v.outer.GetComponent<MeshFilter>();
            v.inner = Part("GimbalInner", null, v.outer, Vector3.zero);
            v.innerMf = v.inner.GetComponent<MeshFilter>();
            var lg = new GameObject("LampLight");
            lg.transform.SetParent(v.lamp, false);
            lg.transform.localPosition = PropArt.LampHead + new Vector3(0, -0.05f, 0);
            v.lampLight = lg.AddComponent<Light>();
            v.lampLight.type = LightType.Point;
            v.lampLight.range = 1.4f;
            v.lampLight.intensity = 0f;
            v.lampLight.color = new Color(1f, 0.95f, 0.85f);
            v.lampLight.shadows = LightShadows.None;
            v.lampLight.renderMode = LightRenderMode.ForcePixel;
            v.fork.gameObject.SetActive(false);
            v.outer.gameObject.SetActive(false);
            if (World.I != null && World.I.JustAppeared) { v.anim = 0f; Sfx.Play(SfxId.Open, 0.7f, 0.8f); }
            v.Pose(v.anim);
            return v;
        }

        static Transform Part(string name, Mesh mesh, Transform parent, Vector3 pos)
        {
            var go = Mats.MakeObj(name, mesh, Mats.Vertex, parent);
            go.layer = parent.gameObject.layer;
            go.transform.localPosition = pos;
            return go.transform;
        }

        static float Ease(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));

        static float Back(float k)
        {
            k = Mathf.Clamp01(k);
            float s = 1.9f;
            k -= 1;
            return k * k * ((s + 1) * k + s) + 1;
        }

        /// <summary>k = 0: still folded in the case on the floor; 1: fully set up.</summary>
        void Pose(float k)
        {
            float rise = Back(Ease(k, 0f, 0.42f));
            vis.localPosition = new Vector3(0, -(0.82f - 0.12f) * (1f - rise), 0);
            legs.localScale = new Vector3(1, Mathf.Lerp(0.14f, 1f, rise), 1);
            float lk = Back(Ease(k, 0.3f, 0.72f));
            lid.localRotation = Quaternion.Euler(Mathf.LerpUnclamped(-88f, 8f, lk), 0, 0);
            float mk = Back(Ease(k, 0.55f, 1f));
            lamp.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(-82f, 0f, mk));
            lamp.localScale = Vector3.one * Mathf.Max(0.01f, Ease(k, 0.5f, 0.6f));
        }

        void Update()
        {
            if (anim < 1f)
            {
                float was = anim;
                anim = Mathf.Min(1f, anim + Time.deltaTime / 1.15f);
                Pose(anim);
                if (was < 0.32f && anim >= 0.32f) Sfx.Play(SfxId.Place, 0.5f, 1.3f);
                if (was < 0.6f && anim >= 0.6f) Sfx.Play(SfxId.Screw, 0.35f, 1.4f);
                if (anim >= 1f) Fx.Sparkle(transform.position + Vector3.up * 0.95f);
            }
            var w = World.I;
            if (w == null) return;
            findT -= Time.deltaTime;
            if (findT <= 0 || (item != null && (item.v == null || item.holder != World.NoOne)))
            {
                findT = 0.2f;
                if (table == null)
                {
                    var tag = GetComponent<PropTag>();
                    if (tag != null) w.props.TryGetValue(tag.id, out table);
                }
                item = table != null ? Workshop.TableItem(w, table) : null;
            }
            bool has = item != null && item.v != null && anim >= 1f;
            fork.gameObject.SetActive(has);
            outer.gameObject.SetActive(has);
            lampLight.intensity = Mathf.MoveTowards(lampLight.intensity, has ? 1.3f : 0f, Time.deltaTime * 3f);
            if (!has) return;
            float R = Workshop.Radius(item) * 0.95f + 0.025f;
            int rk = Mathf.Clamp(Mathf.RoundToInt(R * 100), 4, 60);
            if (rk != shownR)
            {
                shownR = rk;
                var g = Gimbal(rk);
                forkMf.sharedMesh = g.fork;
                outerMf.sharedMesh = g.outer;
                innerMf.sharedMesh = g.inner;
            }
            // the rings sit around the object's centre; the inner one turns with it like a gyroscope
            var c = item.T.position + item.T.rotation * Workshop.MeshCentre(item);
            var lc = vis.InverseTransformPoint(c);
            outer.localPosition = lc;
            float R0 = shownR / 100f, cy = Workshop.Turntable.y + 0.03f + (R0 - 0.025f) / 0.95f * 0.92f;
            fork.localPosition = new Vector3(lc.x, lc.y - cy, lc.z);
            var rel = Quaternion.Inverse(vis.rotation) * item.T.rotation;
            var e = rel.eulerAngles;
            outer.localRotation = Quaternion.Euler(0, e.y, 0);
            fork.localRotation = Quaternion.Euler(0, e.y, 0);
            inner.localRotation = Quaternion.Euler(e.x, 0, 0);
        }

        /// <summary>Fork from the turntable up to two pivot pins, an outer ring around the vertical and a thinner inner one.</summary>
        static (Mesh fork, Mesh outer, Mesh inner) Gimbal(int rk)
        {
            if (gimbals.TryGetValue(rk, out var g)) return g;
            float R = rk / 100f;
            Color32 brass = Mats.C32("c89a40"), gold = Mats.C32("e8c060"), dark = Mats.C32("5a4a2a");
            float top = Workshop.Turntable.y, cy = top + 0.03f + (R - 0.025f) / 0.95f * 0.92f;
            var f = new MB();
            f.Cylinder(new Vector3(0, top, 0), 0.012f, 0.05f, 0.045f, 14, dark);
            foreach (var x in new[] { -1f, 1f })
            {
                f.Box(new Vector3(x * (R + 0.012f) * 0.5f, top + 0.016f, 0), new Vector3((R + 0.012f), 0.012f, 0.018f), brass);
                f.Cylinder(new Vector3(x * (R + 0.012f), top + 0.01f, 0), cy - top - 0.01f, 0.007f, 0.006f, 8, brass);
                f.Sphere(new Vector3(x * (R + 0.012f), cy, 0), 0.012f, gold, 5, 8);
            }
            // the fork is built around the origin (pins at height cy), the view moves it under the object's centre
            var fork = f.ToMesh("gimbal_fork_" + rk);
            var o = new MB();
            o.Push(Vector3.zero, Quaternion.Euler(90, 0, 0));
            o.Torus(Vector3.zero, R, 0.0055f, 40, 5, brass);
            o.Pop();
            var outer = o.ToMesh("gimbal_outer_" + rk);
            var i = new MB();
            i.Push(Vector3.zero, Quaternion.Euler(0, 0, 90));
            i.Torus(Vector3.zero, R * 0.9f, 0.004f, 40, 5, gold);
            i.Pop();
            foreach (var y in new[] { -1f, 1f }) i.Sphere(new Vector3(0, y * R * 0.9f, 0), 0.008f, gold, 4, 6);
            var inner = i.ToMesh("gimbal_inner_" + rk);
            g = (fork, outer, inner);
            gimbals[rk] = g;
            return g;
        }
    }
}
