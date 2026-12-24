using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Client view of the repair bench: the device's pieces, flying between the device, their spot on the mat,
    /// the scrap bin and the Spare Parts Kit; their gunk shrinking as they're scrubbed; sparks and scorch marks on the
    /// bad ones once they're clean enough to see.</summary>
    public class BenchView : MonoBehaviour
    {
        public static BenchView I;

        class PV
        {
            public GameObject go;
            public Transform t;
            public MeshRenderer mr;
            public MaterialPropertyBlock mpb;
            public MeshFilter grimeMf;
            public GameObject dmg;
            public Transform pad;
            public PieceKind kind;
            public byte state = 255;
            public int grimeLevel = -1;
            public Vector3 from;
            public Quaternion rfrom;
            public float flyT = 1f, flyDur = 0.5f, arc, spin;
            public float pred = 2f, predT, fxT;
            public bool landSound;
            public Bounds bounds;
        }

        readonly List<PV> list = new List<PV>();
        World w;
        int propId = -1;
        EquipType eq;
        byte fails;
        /// <summary>Set by the worker every frame: the piece under the hand and the one to fit next (glows).</summary>
        public int hover = -1, hint = -1;
        int jiggleIdx = -1;
        float jiggleK;

        public static void Ensure(World w)
        {
            if (I == null)
            {
                var go = new GameObject("BenchView");
                I = go.AddComponent<BenchView>();
                I.w = w;
            }
            I.Sync();
        }

        public static void Remove()
        {
            if (I == null) return;
            Destroy(I.gameObject);
            I = null;
        }

        void OnDestroy() { if (I == this) I = null; }

        public void Jiggle(int i, float k) { jiggleIdx = i; jiggleK = k; }

        /// <summary>Local prediction for the worker's own scrubbing (the server's numbers catch up a moment later).</summary>
        public void Predict(int i, float amount)
        {
            if (i < 0 || i >= list.Count) return;
            var p = list[i];
            float cur = Dirt(i);
            // held until the server's number catches up (see Update)
            p.pred = Mathf.Max(0, cur - amount);
            p.predT = 3f;
        }

        public float Dirt(int i)
        {
            var b = w.bench;
            if (i < 0 || i >= b.pieces.Count || i >= list.Count) return 0;
            float d = b.pieces[i].dirt;
            var p = list[i];
            return p.predT > 0 ? Mathf.Min(d, p.pred) : d;
        }

        Vector3 WP(Vector3 local) => w.BenchPoint(local);
        Quaternion WR(Quaternion local) => w.BenchRot * local;

        void Sync()
        {
            var b = w.bench;
            if (b.prop < 0) return;
            if (b.prop != propId || list.Count != b.pieces.Count)
            {
                foreach (var p in list) if (p.go != null) Destroy(p.go);
                list.Clear();
                propId = b.prop;
                eq = w.props.TryGetValue(b.prop, out var pr) ? pr.def.equip : EquipType.Filter;
                fails = b.fails;
                for (int i = 0; i < b.pieces.Count; i++) list.Add(Make(b.pieces[i].kind));
            }
            if (b.fails != fails)
            {
                fails = b.fails;
                CamShake.Add(0.35f);
                Fx.Smoke(WP(Bench.Device) + Vector3.up * 0.12f, 6);
            }
            for (int i = 0; i < list.Count; i++)
            {
                var pc = b.pieces[i];
                var p = list[i];
                if (pc.state == p.state) continue;
                byte was = p.state;
                p.state = pc.state;
                Target(i, out var to, out var rto);
                if (was == 255)
                {
                    p.t.SetPositionAndRotation(WP(to), WR(rto));
                    p.flyT = 1f;
                    continue;
                }
                p.from = p.t.position;
                p.rfrom = p.t.rotation;
                p.flyT = 0f;
                p.spin = 0f;
                p.landSound = true;
                if (was == Bench.Scrapped && pc.state == Bench.OnMat)
                {
                    p.from = WP(Bench.Kit + Vector3.up * 0.08f);
                    p.rfrom = WR(Quaternion.Euler(0, 40, 0));
                    p.flyDur = 0.55f;
                    p.arc = 0.18f;
                    p.t.localScale = Vector3.one;
                }
                else if (was == Bench.Fitted && pc.state == Bench.OnMat)
                {
                    p.flyDur = 0.85f;
                    p.arc = 0.42f;
                    p.spin = 540f * (i % 2 == 0 ? 1 : -1);
                }
                else if (pc.state == Bench.Scrapped)
                {
                    p.flyDur = 0.5f;
                    p.arc = 0.26f;
                    p.spin = 260f;
                    p.landSound = false;
                }
                else if (pc.state == Bench.Fitted) { p.flyDur = 0.34f; p.arc = 0.1f; }
                else
                {
                    p.flyDur = 0.55f;
                    p.arc = 0.22f;
                    Sfx.At(SfxId.Whoosh, p.from, 0.35f);
                }
            }
        }

        PV Make(PieceKind k)
        {
            var p = new PV { kind = k, mpb = new MaterialPropertyBlock() };
            var mesh = BenchArt.Piece(k);
            p.go = Mats.MakeObj("Piece_" + k, mesh, Mats.Vertex, transform);
            p.go.layer = Layers.Prop;
            p.t = p.go.transform;
            p.mr = p.go.GetComponent<MeshRenderer>();
            p.bounds = mesh.bounds;
            var g = Mats.MakeObj("Grime", null, Mats.Vertex, p.t, false);
            g.layer = Layers.Prop;
            p.grimeMf = g.GetComponent<MeshFilter>();
            p.dmg = Mats.MakeObj("Damage", BenchArt.Damage(k), Mats.Vertex, p.t, false);
            p.dmg.layer = Layers.Prop;
            p.dmg.SetActive(false);
            var pad = Mats.MakeObj("Pad", BenchArt.Pad(), Mats.Vertex, transform, false);
            pad.layer = Layers.Prop;
            p.pad = pad.transform;
            pad.SetActive(false);
            return p;
        }

        void Target(int i, out Vector3 pos, out Quaternion rot)
        {
            var b = w.bench;
            var pc = b.pieces[i];
            var lay = Bench.Layout(eq);
            var def = lay[Mathf.Min(i, lay.Length - 1)];
            switch (pc.state)
            {
                case Bench.OnMat:
                    {
                        pos = Bench.Slot(i);
                        float yaw = (list[i].bounds.size.x > 0.2f ? 90f : 0f) + ((i * 37) % 17 - 8);
                        rot = Quaternion.Euler(0, yaw, 0);
                        return;
                    }
                case Bench.Scrapped:
                    pos = Bench.Scrap + new Vector3(((i * 13) % 7 - 3) * 0.012f, 0.03f, 0);
                    rot = Quaternion.Euler(0, i * 50f, 20f);
                    return;
                default:
                    pos = Bench.Device + def.at;
                    rot = Quaternion.Euler(def.euler);
                    return;
            }
        }

        static float Ease(float t) => 1f - (1f - t) * (1f - t);

        void Update()
        {
            if (w == null || w.bench.prop < 0 || !w.HasBench) return;
            var b = w.bench;
            float dt = Time.deltaTime;
            for (int i = 0; i < list.Count && i < b.pieces.Count; i++)
            {
                var p = list[i];
                var pc = b.pieces[i];
                Target(i, out var tl, out var rl);
                var to = WP(tl);
                var rto = WR(rl);
                if (p.flyT < 1f)
                {
                    p.flyT = Mathf.Min(1f, p.flyT + dt / p.flyDur);
                    float e = Ease(p.flyT);
                    var pos = Vector3.Lerp(p.from, to, e) + Vector3.up * p.arc * 4f * p.flyT * (1f - p.flyT);
                    var rot = Quaternion.Slerp(p.rfrom, rto, e) * Quaternion.Euler(p.spin * (1f - e), p.spin * 0.6f * (1f - e), 0);
                    p.t.SetPositionAndRotation(pos, rot);
                    if (pc.state == Bench.Scrapped) p.t.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, e);
                    if (p.flyT >= 1f)
                    {
                        if (pc.state == Bench.Scrapped) p.go.SetActive(false);
                        else if (p.landSound)
                        {
                            Sfx.At(SfxId.Clack, to, 0.45f);
                            Fx.Dust(to, Vector3.up, new Color(0.7f, 0.66f, 0.6f), 3);
                            if (pc.fresh && pc.state == Bench.OnMat) Fx.Sparkle(to + Vector3.up * 0.03f, 6);
                        }
                    }
                }
                else
                {
                    if (pc.state == Bench.Scrapped) { if (p.go.activeSelf) p.go.SetActive(false); }
                    else
                    {
                        if (!p.go.activeSelf) p.go.SetActive(true);
                        p.t.localScale = Vector3.one;
                        float jk = i == jiggleIdx ? jiggleK : 0f;
                        var pos = to + Vector3.up * (jk * 0.02f);
                        var rot = rto * Quaternion.Euler(0, Mathf.Sin(Time.time * 45f) * jk * 7f, 0);
                        if (jk > 0) rot *= Quaternion.Euler(0, jk * 140f, 0);
                        p.t.SetPositionAndRotation(pos, rot);
                    }
                }

                // gunk, tint, damage, glow
                p.predT -= dt;
                if (p.predT > 0 && pc.dirt <= p.pred + 0.005f) p.predT = 0; // the server caught up: no snap back to old grime
                float d = Dirt(i);
                int lvl = d < Bench.CleanDirt ? 0 : Mathf.Clamp(Mathf.CeilToInt(d * 6f), 1, 6);
                if (lvl != p.grimeLevel)
                {
                    p.grimeLevel = lvl;
                    p.grimeMf.sharedMesh = lvl == 0 ? null : GrimeAt(p.kind, lvl);
                }
                bool reveal = pc.bad && d <= Bench.RevealDirt && pc.state != Bench.Scrapped;
                if (p.dmg.activeSelf != reveal) p.dmg.SetActive(reveal);
                float hl = i == hover ? 0.75f : i == hint ? 0.3f + 0.25f * Mathf.Sin(Time.time * 6f) : 0f;
                var tint = Color.Lerp(Color.white, new Color(0.62f, 0.55f, 0.42f), Mathf.Clamp01(d) * 0.85f);
                if (pc.fresh) tint = Color.Lerp(tint, new Color(1.08f, 1.08f, 1.12f), 0.6f);
                p.mr.GetPropertyBlock(p.mpb);
                p.mpb.SetColor(Mats._BaseColor, tint);
                p.mpb.SetFloat(Mats._Highlight, hl);
                p.mr.SetPropertyBlock(p.mpb);
                if (reveal && pc.state == Bench.OnMat && p.flyT >= 1f)
                {
                    p.fxT -= dt;
                    if (p.fxT <= 0)
                    {
                        var at = p.t.TransformPoint(p.bounds.center + Vector3.up * p.bounds.extents.y);
                        if (Bench.Sparky(p.kind))
                        {
                            Fx.Sparkle(at, 3);
                            Sfx.At(SfxId.Click, at, 0.25f);
                            p.fxT = 0.7f + Random.value * 0.9f;
                        }
                        else p.fxT = 99f;
                        if (Bench.Look(p.kind) == DefectLook.Scorch) Fx.Smoke(at, 1);
                    }
                }
                // a glowing "+" pad where a scrapped piece is missing
                bool pad = pc.state == Bench.Scrapped && p.flyT >= 1f;
                if (p.pad.gameObject.activeSelf != pad) p.pad.gameObject.SetActive(pad);
                if (pad)
                {
                    float s = (i == hover ? 1.25f : 1f) * (1f + 0.08f * Mathf.Sin(Time.time * 5f + i));
                    p.pad.SetPositionAndRotation(WP(Bench.Slot(i) + Vector3.up * 0.001f), w.BenchRot);
                    p.pad.localScale = Vector3.one * s;
                }
            }
        }

        static readonly Dictionary<int, Mesh> grimeLv = new Dictionary<int, Mesh>();

        /// <summary>The gunk mesh shrunk to a dirt level (1..6): each blob shrinks about its own middle.</summary>
        static Mesh GrimeAt(PieceKind k, int lvl)
        {
            int key = (int)k * 8 + lvl;
            if (grimeLv.TryGetValue(key, out var m)) return m;
            var full = BenchArt.Grime(k);
            if (lvl >= 6) { grimeLv[key] = full; return full; }
            var v = full.vertices;
            var tr = full.triangles;
            var cols = full.colors32;
            var nrm = full.normals;
            // blobs are separate sphere islands: shrink each island toward its centroid
            var island = new int[v.Length];
            for (int i = 0; i < island.Length; i++) island[i] = -1;
            var parent = new int[v.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x)
            {
                while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; }
                return x;
            }
            for (int t = 0; t < tr.Length; t += 3)
            {
                int a = Find(tr[t]), b2 = Find(tr[t + 1]), c = Find(tr[t + 2]);
                parent[b2] = a;
                parent[Find(c)] = a;
            }
            var sum = new Dictionary<int, Vector3>();
            var cnt = new Dictionary<int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                int r = Find(i);
                sum[r] = (sum.TryGetValue(r, out var s0) ? s0 : Vector3.zero) + v[i];
                cnt[r] = (cnt.TryGetValue(r, out var c0) ? c0 : 0) + 1;
            }
            float k2 = Mathf.Lerp(0.3f, 1f, lvl / 6f);
            var nv = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                int r = Find(i);
                var c = sum[r] / cnt[r];
                nv[i] = c + (v[i] - c) * k2;
            }
            m = new Mesh { name = "grime_" + k + "_" + lvl };
            m.vertices = nv;
            m.normals = nrm;
            m.colors32 = cols;
            m.triangles = tr;
            m.RecalculateBounds();
            grimeLv[key] = m;
            return m;
        }

        /// <summary>The piece under a ray: index, or -2 the Spare Parts Kit, -3 the scrap bin, -1 nothing.
        /// <paramref name="pad"/> is true for the glowing spot of a missing piece.</summary>
        public int Pick(Ray ray, out Vector3 hit, out bool pad)
        {
            hit = Vector3.zero;
            pad = false;
            int best = -1;
            float bestD = 99f;
            var b = w.bench;
            for (int i = 0; i < list.Count && i < b.pieces.Count; i++)
            {
                var p = list[i];
                var pc = b.pieces[i];
                if (pc.state == Bench.Scrapped)
                {
                    if (p.flyT < 1f) continue;
                    var c = WP(Bench.Slot(i));
                    if (TestBox(ray, c + Vector3.up * 0.015f, w.BenchRot, new Vector3(0.17f, 0.04f, 0.17f), out float dp) && dp < bestD)
                    {
                        bestD = dp;
                        best = i;
                        pad = true;
                        hit = ray.GetPoint(dp);
                    }
                    continue;
                }
                var bd = p.bounds;
                var size = Vector3.Max(bd.size * 1.1f, Vector3.one * 0.035f);
                if (TestBox(ray, p.t.TransformPoint(bd.center), p.t.rotation, size, out float d) && d < bestD)
                {
                    // pieces inside the device lose to the ones on top of it
                    bool inside = pc.state != Bench.OnMat && i > 0 && Bench.TopPiece(b) >= 0 && i != Bench.TopPiece(b);
                    if (inside && best >= 0) continue;
                    bestD = d;
                    best = i;
                    pad = false;
                    hit = ray.GetPoint(d);
                }
            }
            if (best >= 0) return best;
            if (TestBox(ray, WP(Bench.Kit + Vector3.up * Bench.KitSize.y * 0.5f), w.BenchRot, Bench.KitSize, out float dk))
            {
                hit = ray.GetPoint(dk);
                return -2;
            }
            if (TestBox(ray, WP(Bench.Scrap + Vector3.up * Bench.ScrapSize.y * 0.5f), w.BenchRot, Bench.ScrapSize, out float ds))
            {
                hit = ray.GetPoint(ds);
                return -3;
            }
            return -1;
        }

        static bool TestBox(Ray ray, Vector3 centre, Quaternion rot, Vector3 size, out float dist)
        {
            var inv = Quaternion.Inverse(rot);
            var lr = new Ray(inv * (ray.origin - centre), inv * ray.direction);
            return new Bounds(Vector3.zero, size).IntersectRay(lr, out dist);
        }

        /// <summary>World centre of piece <paramref name="i"/> (for effects and tests).</summary>
        public Vector3 PieceCentre(int i) => i >= 0 && i < list.Count ? list[i].t.TransformPoint(list[i].bounds.center)
            : transform.position;
    }
}
