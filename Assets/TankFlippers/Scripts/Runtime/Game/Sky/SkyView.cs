using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What the sky does round the local player: the rain and its sound, and the light of the street lamps and headlights nearest
    /// to the camera (twelve at most; the shaders work them out themselves, TF_Lamps).</summary>
    public class SkyView : MonoBehaviour
    {
        World w;
        Material near, far, halo;
        Mesh halos;
        GameObject rain;
        float pickT;
        const int Max = 12, Street = 7;
        static readonly Vector4[] at = new Vector4[Max], col = new Vector4[Max], dir = new Vector4[Max];
        static readonly int lampAt = Shader.PropertyToID("_TF_LampAt"), lampCol = Shader.PropertyToID("_TF_LampCol"),
            lampDir = Shader.PropertyToID("_TF_LampDir"), lampN = Shader.PropertyToID("_TF_LampN"), amount = Shader.PropertyToID("_Amount");
        readonly List<(float d, Vector3 p, Vector3 f)> found = new List<(float, Vector3, Vector3)>();
        /// <summary>Lights handed to the shaders this frame (tests).</summary>
        public static int Lit { get; private set; }

        public static void Attach(World world)
        {
            var go = new GameObject("SkyView");
            go.transform.SetParent(world.root, false);
            var v = go.AddComponent<SkyView>();
            v.w = world;
            v.Halos();
        }

        void OnDestroy()
        {
            Sfx.Loop(10, false, 0, 1);
            if (near != null) Destroy(near);
            if (far != null) Destroy(far);
            if (halo != null) Destroy(halo);
            if (halos != null) Destroy(halos);
            Shader.SetGlobalFloat(lampN, 0);
        }

        void LateUpdate()
        {
            if (w == null || PlayerController.Cam == null) return;
            var cam = PlayerController.Cam.transform.position;
            DoRain(cam);
            DoLamps(cam);
        }

        /// <summary>A glow round every street lamp, all in one mesh (the shader turns them to the camera and hides them by day).</summary>
        void Halos()
        {
            var l = w.info.lamps;
            if (l.Count == 0) return;
            var v = new Vector3[l.Count * 4];
            var uv = new Vector2[l.Count * 4];
            var tri = new int[l.Count * 6];
            for (int i = 0; i < l.Count; i++)
            {
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = l[i]; uv[i * 4 + k] = new Vector2(k & 1, k >> 1); }
                int a = i * 4, t = i * 6;
                (tri[t], tri[t + 1], tri[t + 2], tri[t + 3], tri[t + 4], tri[t + 5]) = (a, a + 1, a + 2, a + 1, a + 3, a + 2);
            }
            halos = new Mesh { name = "halos", vertices = v, uv = uv, triangles = tri };
            halos.RecalculateBounds();
            halo = new Material(Resources.Load<Shader>("Shaders/TF_Halo"));
            Mats.MakeObj("Halos", halos, halo, transform, false);
        }

        // ------------------------------------------------------------------ rain
        static Mesh streaks;

        /// <summary>2,200 streaks that know only where in the box they are; the shader lets them fall and wraps the box round the camera.</summary>
        static Mesh Streaks()
        {
            if (streaks != null) return streaks;
            const int N = 2200;
            var rng = new System.Random(5);
            var v = new Vector3[N * 4];
            var uv = new Vector2[N * 4];
            var tri = new int[N * 6];
            for (int i = 0; i < N; i++)
            {
                var p = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble());
                for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; uv[i * 4 + k] = new Vector2(k & 1, k >> 1); }
                int a = i * 4, t = i * 6;
                (tri[t], tri[t + 1], tri[t + 2], tri[t + 3], tri[t + 4], tri[t + 5]) = (a, a + 1, a + 2, a + 1, a + 3, a + 2);
            }
            streaks = new Mesh { name = "rain", vertices = v, uv = uv, triangles = tri, bounds = new Bounds(Vector3.zero, Vector3.one * 40f) };
            return streaks;
        }

        void DoRain(Vector3 cam)
        {
            float r = DayTime.Rain;
            if (r > 0.01f && rain == null)
            {
                var sh = Resources.Load<Shader>("Shaders/TF_Rain");
                near = new Material(sh);
                far = new Material(sh);
                far.SetVector("_Box", new Vector4(34, 16, 13, 0.02f));
                far.SetColor("_Color", new Color(0.86f, 0.92f, 1f, 0.36f));
                rain = new GameObject("Rain");
                rain.transform.SetParent(transform, false);
                Mats.MakeObj("Near", Streaks(), near, rain.transform, false);
                Mats.MakeObj("Far", Streaks(), far, rain.transform, false);
            }
            if (rain != null)
            {
                if (rain.activeSelf != r > 0.01f) rain.SetActive(r > 0.01f);
                // (goes with the camera, so that no other camera, such as the interface's, draws it as well)
                rain.transform.SetPositionAndRotation(cam, Quaternion.identity);
                near.SetFloat(amount, r);
                far.SetFloat(amount, r);
            }
            bool inside = RoomMap.Inside(cam);
            Sfx.Loop(10, r > 0.02f, r * (inside ? 0.1f : 0.34f), inside ? 0.55f : 1f);
        }

        // ------------------------------------------------------------------ lamps
        void DoLamps(Vector3 cam)
        {
            float dark = DayTime.Dark;
            int n = 0;
            if (dark > 0.05f && DayTime.Running)
            {
                // the nearest street lamps; the last one fades in and out, so none ever pops
                found.Clear();
                foreach (var p in w.info.lamps)
                {
                    var q = w.root.TransformPoint(p);
                    float d = (q - cam).magnitude;
                    if (d < 60f) found.Add((d, q, Vector3.down));
                }
                found.Sort((a, b) => a.d.CompareTo(b.d));
                float cut = found.Count > Street ? found[Street].d : 60f;
                for (int i = 0; i < found.Count && n < Street; i++)
                    Add(ref n, found[i].p, 12.5f, new Color(1f, 0.7f, 0.36f) * (2.1f * dark), Vector3.down, 0.18f, (cut - found[i].d) / (0.2f * cut));
                // headlights: the crew's van and the nearest cars
                var van = VanDrive.I;
                if (van != null)
                {
                    var f = Quaternion.Euler(0, van.Yaw, 0) * Vector3.forward;
                    Add(ref n, van.Pos + f * 2.5f + Vector3.up * 0.95f, 24f, new Color(1f, 0.93f, 0.74f) * (2.6f * dark), f + Vector3.down * 0.16f, 0.74f, 1);
                }
                if (TownView.I != null)
                {
                    found.Clear();
                    foreach (var (p, f) in TownView.I.Headlights())
                    {
                        float d = (p + f * 5f - cam).magnitude;
                        if (d < 45f) found.Add((d, p, f));
                    }
                    found.Sort((a, b) => a.d.CompareTo(b.d));
                    int room = Max - n;
                    cut = found.Count > room ? found[room].d : 45f;
                    for (int i = 0; i < found.Count && n < Max; i++)
                        Add(ref n, found[i].p, 15f, new Color(1f, 0.92f, 0.72f) * (2f * dark), found[i].f + Vector3.down * 0.2f, 0.76f,
                            (cut - found[i].d) / (0.25f * cut));
                }
            }
            Lit = n;
            Shader.SetGlobalFloat(lampN, n);
            if (n == 0) return;
            Shader.SetGlobalVectorArray(lampAt, at);
            Shader.SetGlobalVectorArray(lampCol, col);
            Shader.SetGlobalVectorArray(lampDir, dir);
        }

        static void Add(ref int n, Vector3 p, float reach, Color c, Vector3 way, float cone, float k)
        {
            if (n >= Max || k <= 0) return;
            way.Normalize();
            at[n] = new Vector4(p.x, p.y, p.z, reach);
            col[n] = c * Mathf.Clamp01(k);
            dir[n] = new Vector4(way.x, way.y, way.z, cone);
            n++;
        }
    }
}
