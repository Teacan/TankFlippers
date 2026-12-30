using UnityEngine;

namespace TF
{
    /// <summary>A map of the ground that says where there is a room and how high it is: the shaders ask it whether a point lies under the
    /// open sky (TF_Outside), the rain and the sounds ask it here. Built once per loaded place from the rooms themselves.</summary>
    public static class RoomMap
    {
        static Texture2D tex;
        static Vector2[] cells;
        static Vector4 rect; // corner x / z, texels per metre, texels per side
        static readonly int rooms = Shader.PropertyToID("_TF_Rooms"), roomsRect = Shader.PropertyToID("_TF_RoomsRect");
        /// <summary>Rooms on the map (tests).</summary>
        public static int Count { get; private set; }

        public static void Build(Transform root)
        {
            var all = root.GetComponentsInChildren<RoomWalls>(true);
            Count = all.Length;
            Vector2 lo = Vector2.one * float.MaxValue, hi = Vector2.one * float.MinValue;
            var c = new Vector3[4];
            foreach (var r in all)
            {
                Corners(r, c);
                foreach (var p in c)
                {
                    lo = Vector2.Min(lo, new Vector2(p.x, p.z));
                    hi = Vector2.Max(hi, new Vector2(p.x, p.z));
                }
            }
            if (all.Length == 0) lo = hi = Vector2.zero;
            lo -= Vector2.one;
            hi += Vector2.one;
            float span = Mathf.Max(hi.x - lo.x, hi.y - lo.y);
            float per = Mathf.Min(6f, 1536f / span);
            int n = Mathf.Max(4, Mathf.CeilToInt(span * per));
            rect = new Vector4(lo.x, lo.y, per, n);
            cells = new Vector2[n * n];
            for (int i = 0; i < cells.Length; i++) cells[i] = new Vector2(1, -1);
            foreach (var r in all)
            {
                Corners(r, c);
                float y0 = r.transform.TransformPoint(r.min).y - 0.12f, y1 = r.transform.TransformPoint(r.max).y + 0.12f;
                int x0 = n, x1 = 0, z0 = n, z1 = 0;
                foreach (var p in c)
                {
                    x0 = Mathf.Min(x0, Mathf.FloorToInt((p.x - lo.x) * per));
                    x1 = Mathf.Max(x1, Mathf.CeilToInt((p.x - lo.x) * per));
                    z0 = Mathf.Min(z0, Mathf.FloorToInt((p.z - lo.y) * per));
                    z1 = Mathf.Max(z1, Mathf.CeilToInt((p.z - lo.y) * per));
                }
                var inv = r.transform.worldToLocalMatrix;
                for (int z = Mathf.Max(0, z0); z < Mathf.Min(n, z1); z++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(n, x1); x++)
                    {
                        var p = inv.MultiplyPoint3x4(new Vector3(lo.x + (x + 0.5f) / per, 0, lo.y + (z + 0.5f) / per));
                        if (p.x < r.min.x || p.x > r.max.x || p.z < r.min.z || p.z > r.max.z) continue;
                        var v = cells[z * n + x];
                        cells[z * n + x] = v.y < v.x ? new Vector2(y0, y1) : new Vector2(Mathf.Min(v.x, y0), Mathf.Max(v.y, y1));
                    }
            }
            if (tex != null) Object.Destroy(tex);
            tex = new Texture2D(n, n, TextureFormat.RGFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "RoomMap" };
            tex.SetPixelData(cells, 0);
            tex.Apply(false, true);
            Shader.SetGlobalTexture(rooms, tex);
            Shader.SetGlobalVector(roomsRect, rect);
        }

        static void Corners(RoomWalls r, Vector3[] c)
        {
            var t = r.transform;
            c[0] = t.TransformPoint(r.min);
            c[1] = t.TransformPoint(new Vector3(r.max.x, r.min.y, r.min.z));
            c[2] = t.TransformPoint(new Vector3(r.min.x, r.min.y, r.max.z));
            c[3] = t.TransformPoint(new Vector3(r.max.x, r.min.y, r.max.z));
        }

        /// <summary>Is this point in a room?</summary>
        public static bool Inside(Vector3 p)
        {
            if (cells == null) return false;
            int n = (int)rect.w, x = Mathf.FloorToInt((p.x - rect.x) * rect.z), z = Mathf.FloorToInt((p.z - rect.y) * rect.z);
            if (x < 0 || z < 0 || x >= n || z >= n) return false;
            var v = cells[z * n + x];
            return p.y > v.x && p.y < v.y;
        }
    }
}
