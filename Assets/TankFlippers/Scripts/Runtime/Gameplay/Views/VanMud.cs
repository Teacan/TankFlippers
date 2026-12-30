using UnityEngine;

namespace TF
{
    /// <summary>The mud on the shop van: its body, wheels and trailer share one material whose dirt follows <see cref="Meta.vanDirt"/>.
    /// In the car wash the brushes drag a line over it: foam behind them on the way out, clean paint on the way back.</summary>
    public static class VanMud
    {
        static Material mat;
        static float shown = -1;
        static int mode;
        static GameObject note;
        static readonly int Plane = Shader.PropertyToID("_DirtMin"), Mode = Shader.PropertyToID("_DirtSize"),
            Amount = Shader.PropertyToID("_DirtAmount");

        static Material Mat
        {
            get
            {
                if (mat != null) return mat;
                mat = new Material(Mats.Vertex) { name = "VanMud", hideFlags = HideFlags.DontUnloadUnusedAsset };
                mat.SetFloat("_DirtEnabled", 3f);
                mat.SetColor("_DirtColor", Mats.C32("7a5636"));
                mat.SetColor("_DirtColor2", Mats.C32("4e3622"));
                return mat;
            }
        }

        /// <summary>The van (or its trailer) has just been built: from now on it gets dirty.</summary>
        public static void Cover(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial == Mats.Vertex) r.sharedMaterial = Mat;
            shown = -1;
        }

        /// <summary>What somebody wrote on the back window with a finger.</summary>
        public static void WashMe(Transform van)
        {
            var t = Locations.Label(van, "WASH ME", new Vector3(0, 1.625f, -2.334f), 180, 0.3f, Mats.C32("1a2433"));
            t.transform.localRotation = Quaternion.Euler(0, 0, -3f);
            note = t.gameObject;
            note.SetActive(false);
        }

        public static void Tick(float dt)
        {
            if (Meta.I == null) return;
            float want = Meta.I.vanDirt;
            shown = shown < 0 ? want : Mathf.MoveTowards(shown, want, dt * 0.25f);
            Mat.SetFloat(Amount, shown);
            if (note != null && note.activeSelf != (shown > 0.7f && mode == 0)) note.SetActive(shown > 0.7f && mode == 0);
        }

        /// <summary>The brushes at work (1 = soaping on the way out, 2 = rinsing on the way back, 0 = done) at a place on their way.</summary>
        public static void Brushes(int m, Vector3 at, Vector3 way)
        {
            if (m == 0 && mode == 0) return;
            if (m == 0 && mode == 2) shown = 0;
            mode = m;
            Mat.SetVector(Mode, new Vector4(m, 0, 0, 0));
            Mat.SetVector(Plane, new Vector4(way.x, way.y, way.z, Vector3.Dot(way, at)));
        }
    }
}
