using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A tube drawn along a list of world points, rebuilt every frame (hoses, siphon tubes).</summary>
    public class HoseLine : MonoBehaviour
    {
        readonly MB mb = new MB();
        readonly List<Vector3> pts = new List<Vector3>(256);
        readonly List<float> rad = new List<float>(256);
        Mesh mesh;
        MeshRenderer mr;
        public Color32 color = new Color32(60, 200, 110, 255);
        public float radius = 0.024f;
        /// <summary>Corrugated hose (gravel vac), and bulges of water running along it from the start to the end (0 = still).</summary>
        public bool ribbed;
        public float pulse;
        /// <summary>How far the water stands in it, from the start (0..1; below 0 = not shown), and where a fat gulp of it is just
        /// now.</summary>
        public float fill = -1f, slug = -1f;
        public Color32 water = new Color32(140, 214, 255, 255);
        readonly List<Color32> cols = new List<Color32>(256);

        public static HoseLine Create(string name, Transform parent, Color32 c, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<HoseLine>();
            h.color = c;
            h.radius = radius;
            h.mesh = new Mesh { name = name };
            h.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = h.mesh;
            h.mr = go.AddComponent<MeshRenderer>();
            h.mr.sharedMaterial = Mats.Vertex;
            return h;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        public void Hide() { if (mr != null && mr.enabled) mr.enabled = false; }

        /// <summary>Rebuilds the tube through the given world points, smoothed with a Catmull-Rom spline.</summary>
        public void Set(IList<Vector3> world, int seg = 6)
        {
            if (world.Count < 2) { Hide(); return; }
            if (!mr.enabled) mr.enabled = true;
            pts.Clear();
            rad.Clear();
            for (int i = 0; i < world.Count - 1; i++)
            {
                Vector3 p0 = world[Mathf.Max(0, i - 1)], p1 = world[i], p2 = world[i + 1], p3 = world[Mathf.Min(world.Count - 1, i + 2)];
                float len = (p2 - p1).magnitude;
                bool live = pulse > 0.01f || fill > 0;
                float step = ribbed ? 0.022f : live ? 0.03f : 0.12f;
                int steps = Mathf.Clamp(Mathf.CeilToInt(len / step), 1, ribbed || live ? 60 : 8);
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    pts.Add(transform.InverseTransformPoint(CatmullRom(p0, p1, p2, p3, t)));
                    if (pts.Count > 240) break;
                }
                if (pts.Count > 240) break;
            }
            pts.Add(transform.InverseTransformPoint(world[world.Count - 1]));
            // drop near-duplicate points (they break the tube frames)
            for (int i = pts.Count - 2; i >= 1; i--) if ((pts[i] - pts[i + 1]).sqrMagnitude < 1e-6f) pts.RemoveAt(i);
            if (pts.Count < 2) { Hide(); return; }
            float run = 0f, all = 0f;
            for (int i = 1; i < pts.Count && fill >= 0; i++) all += (pts[i] - pts[i - 1]).magnitude;
            cols.Clear();
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) run += (pts[i] - pts[i - 1]).magnitude;
                float r = radius * (ribbed && (i & 1) == 1 ? 0.84f : 1f);
                if (pulse > 0.01f)
                {
                    float w = Mathf.Max(0f, Mathf.Sin(run * 21f - Time.time * 15f));
                    r *= 1f + pulse * 0.34f * w * w * w;
                }
                if (fill >= 0)
                {
                    // the water shows through the hose, with a bow wave in front of it
                    float d = (run - slug * all) / 0.055f;
                    if (slug >= 0) r *= 1f + 0.85f * Mathf.Exp(-d * d);
                    cols.Add(Color32.Lerp(water, color, Mathf.Clamp01((run - fill * all) / 0.03f + 0.5f)));
                }
                rad.Add(r);
            }
            mb.Clear();
            mb.Tube(pts, rad, fill >= 0 ? Mathf.Max(seg, 9) : seg, color, true, fill >= 0 ? cols : null);
            mb.Fill(mesh);
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }

    /// <summary>The two water-trailer hoses (0 fresh, 1 salt). Whoever holds one drags it behind them: the hose
    /// lies on the floor along the way they walked (pulled taut around corners), has a fixed length, and winds
    /// back onto its reel when hung up. Ownership is replicated (World.hoseHolder); the path is simulated on
    /// every peer from the holder's position, so it needs no extra network traffic.</summary>
    public class Hoses : MonoBehaviour
    {
        public static Hoses I;

        class Line
        {
            public HoseLine view;
            public readonly List<Vector3> crumbs = new List<Vector3>(); // floor points from the reel to the holder
            public ulong holder = World.NoOne;
            public Vector3 lastFeet, end;
            public bool retracting;
            public float length, tugCd;
            public GameObject hanging;
        }

        readonly Line[] lines = { new Line(), new Line() };
        Transform root;
        LocInfo info;
        readonly List<Vector3> path = new List<Vector3>(128);
        static readonly int Mask = Layers.M(Layers.Default, Layers.Glass);

        public static void Build(Transform root, LocInfo info)
        {
            var go = new GameObject("Hoses");
            go.transform.SetParent(root, false);
            var h = go.AddComponent<Hoses>();
            h.root = root;
            h.info = info;
            var tr = root.Find("WaterTrailer");
            for (int i = 0; i < 2; i++)
            {
                h.lines[i].view = HoseLine.Create("Hose" + i, go.transform, (Color32)GearArt.HoseColors[i], 0.024f);
                h.lines[i].view.Hide();
                if (tr != null)
                {
                    var hn = tr.Find("HoseNozzle" + i);
                    if (hn != null) h.lines[i].hanging = hn.gameObject;
                }
            }
            I = h;
        }

        void OnDestroy() { if (I == this) I = null; }

        public float LengthOf(int i) => i >= 0 && i < 2 ? lines[i].length : 0;
        public float MaxLength => info != null ? info.hoseLen : 30f;

        Vector3 ReelOut(int i) => root.TransformPoint(info.hoseReels[i]);
        /// <summary>The side of the trailer the reels face (van-local +x).</summary>
        Vector3 ReelSide => root.TransformDirection(Quaternion.Euler(0, info.trailerYaw, 0) * Vector3.right);

        Vector3 Floor(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 3f, Mask, QueryTriggerInteraction.Ignore))
                return h.point + Vector3.up * 0.03f;
            return new Vector3(p.x, Locations.GroundY(info, root, p) + 0.03f, p.z);
        }

        static bool Clear(Vector3 a, Vector3 b)
        {
            var up = Vector3.up * 0.3f;
            return !Physics.Linecast(a + up, b + up, Mask, QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            var world = World.I;
            if (world == null || info == null || info.hoseReels == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < 2; i++)
            {
                var L = lines[i];
                ulong h = world.hoseHolder[i];
                var np = h != World.NoOne ? NetPlayer.Get(h) : null;
                if (h != L.holder)
                {
                    // picked up (or handed over): start a fresh path at the reel
                    if (np != null)
                    {
                        L.crumbs.Clear();
                        L.crumbs.Add(Floor(ReelOut(i) + ReelSide * 0.3f));
                        L.lastFeet = np.transform.position;
                        L.retracting = false;
                    }
                    else if (L.crumbs.Count > 0) { L.retracting = true; L.crumbs.Add(L.end); }
                    L.holder = h;
                }
                if (np != null) Hold(i, L, np, dt);
                else if (L.retracting) Retract(i, L, dt);
                else { L.view.Hide(); L.length = 0; }
                if (L.hanging != null)
                {
                    bool show = np == null && !L.retracting;
                    if (L.hanging.activeSelf != show) L.hanging.SetActive(show);
                }
            }
        }

        void Hold(int i, Line L, NetPlayer np, float dt)
        {
            var feet = Floor(np.transform.position);
            // string-pulling: drop corners we can now see past, add one where the way back got blocked
            while (L.crumbs.Count >= 2 && Clear(L.crumbs[L.crumbs.Count - 2], feet)) L.crumbs.RemoveAt(L.crumbs.Count - 1);
            if (!Clear(L.crumbs[L.crumbs.Count - 1], feet) && (L.lastFeet - L.crumbs[L.crumbs.Count - 1]).sqrMagnitude > 0.04f)
                L.crumbs.Add(Floor(L.lastFeet));
            if (L.crumbs.Count > 60) L.crumbs.RemoveAt(1);
            L.lastFeet = np.transform.position;
            // length along the floor
            float len = Vector3.Distance(ReelOut(i), L.crumbs[0]);
            for (int k = 1; k < L.crumbs.Count; k++) len += Vector3.Distance(L.crumbs[k - 1], L.crumbs[k]);
            float lastLeg = Vector3.Distance(L.crumbs[L.crumbs.Count - 1], feet);
            L.length = len + lastLeg;
            // the holder can't walk further than the hose reaches
            if (np.IsOwner && PlayerController.I != null)
            {
                float allowed = Mathf.Max(0.5f, info.hoseLen - len);
                PlayerController.I.SetLeash(L.crumbs[L.crumbs.Count - 1], allowed);
                L.tugCd -= dt;
                if (lastLeg > allowed - 0.05f && L.tugCd <= 0)
                {
                    L.tugCd = 1.2f;
                    Sfx.Play(SfxId.Tug, 0.6f);
                    CamShake.Add(0.12f);
                    HUD.Toast("The hose won't reach any further! (" + Mathf.RoundToInt(info.hoseLen) + " m)", ToastKind.Warn);
                }
            }
            // draw: reel -> floor -> path -> behind the holder -> up to the nozzle in their hand
            var hand = np.HoseHandPoint();
            var back = np.transform.position - np.transform.forward * 0.35f;
            path.Clear();
            var reel = ReelOut(i);
            path.Add(reel);
            path.Add(reel + Vector3.down * 0.25f + ReelSide * 0.12f);
            foreach (var c in L.crumbs) path.Add(c);
            var bf = Floor(back);
            if ((bf - path[path.Count - 1]).sqrMagnitude > 0.01f) path.Add(bf);
            path.Add(Vector3.Lerp(bf, hand, 0.5f) + Vector3.down * 0.15f - np.transform.forward * 0.1f);
            path.Add(hand);
            L.end = bf;
            L.view.Set(path);
        }

        void Retract(int i, Line L, float dt)
        {
            // the loose end slides back along the path to the reel
            float move = dt * 9f;
            while (move > 0 && L.crumbs.Count > 0)
            {
                var last = L.crumbs[L.crumbs.Count - 1];
                var to = L.crumbs.Count >= 2 ? L.crumbs[L.crumbs.Count - 2] : Floor(ReelOut(i));
                float d = Vector3.Distance(last, to);
                if (d <= move) { move -= d; L.crumbs.RemoveAt(L.crumbs.Count - 1); }
                else { L.crumbs[L.crumbs.Count - 1] = Vector3.MoveTowards(last, to, move); move = 0; }
            }
            if (L.crumbs.Count == 0)
            {
                L.retracting = false;
                L.view.Hide();
                L.length = 0;
                return;
            }
            path.Clear();
            var reel = ReelOut(i);
            path.Add(reel);
            path.Add(reel + Vector3.down * 0.25f + ReelSide * 0.12f);
            foreach (var c in L.crumbs) path.Add(c);
            L.view.Set(path);
        }
    }
}
