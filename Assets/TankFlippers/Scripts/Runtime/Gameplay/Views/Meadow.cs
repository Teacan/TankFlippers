using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TF
{
    /// <summary>Grass, high grass and wild flowers round the player, wherever the ground is a lawn. Nobody plants them: the graphics
    /// card draws a map of the ground from above (where is it green, how high, what lies on it), and the plants stand wherever that
    /// map is free. So a new lawn, path or house needs no line in here. The same spot always grows the same plant. Every peer for
    /// itself, only for the eye.</summary>
    public class Meadow : MonoBehaviour
    {
        public static Meadow I;
        /// <summary>Off: no grass (tests compare).</summary>
        public static bool On = true;

        // ------------------------------------------------------------------ what lies about in this place
        struct Piece
        {
            public Mesh mesh;
            public int sub;
            public Matrix4x4 at;
            public Bounds b;
            /// <summary>The lawn it is (else null = it covers one); water counts however deep it lies.</summary>
            public Material lawn;
            public bool water;
        }

        const int N = 448;
        const float Size = 112f, Px = Size / N;
        readonly List<Piece> pieces = new List<Piece>();
        static readonly Dictionary<Material, Material> lawnMats = new Dictionary<Material, Material>();
        static Shader shader;
        static Material cover, coverWater;
        RenderTexture lawnRT, coverRT;
        CommandBuffer cmd;

        // ------------------------------------------------------------------ the map (the last one that came back)
        Color[] lawn, lawnIn;
        Color32[] over, overIn;
        Vector2 mapAt, askedAt;
        bool have, asking;
        float asked;

        // ------------------------------------------------------------------ the plants
        struct Plant
        {
            public Vector4 place, tint;
        }

        class Bed
        {
            public Mesh mesh;
            public Material mat;
            public GraphicsBuffer data, args;
            public readonly List<Plant> plants = new List<Plant>();
            /// <summary>Metres: fades in between x and y, out between z and w.</summary>
            public Vector4 fade;
        }

        const int Most = 12000;
        Bed shortA, shortB, wide, tallA, tallB, fern;
        Bed[] flowers, beds;
        Vector3 grownAt = Vector3.one * 1e9f;
        static readonly Vector4[] walkers = new Vector4[8];
        static readonly float[] NearR = { 8f, 12f, 16f, 20f }, FarR = { 17f, 26f, 36f, 44f };
        int quality = -1;

        public static void Grow(Transform root)
        {
            if (!On || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supportsComputeShaders) return;
            var m = root.gameObject.AddComponent<Meadow>();
            m.Collect(root);
            if (SeaCave.I != null && SeaCave.I.MountainDone) m.Also(SeaCave.I.Ground);
        }

        /// <summary>Something has been put on the ground later on: no grass there from now on.</summary>
        public void Also(IEnumerable<MeshRenderer> more)
        {
            foreach (var r in more) if (r != null) Take(r);
            asking = have = false;
            asked = -999f;
            askedAt = Vector2.one * 1e8f;
        }

        /// <summary>How many plants stand there now (tests).</summary>
        public int Count
        {
            get
            {
                int n = 0;
                if (beds != null) foreach (var b in beds) n += b.plants.Count;
                return n;
            }
        }

        /// <summary>Tests: the map is in and planted; ms the last planting took.</summary>
        public bool Ready => have && !asking && grownAt.x < 1e8f;
        public float Cost, AskCost;
        public int Pieces => pieces.Count;

        /// <summary>Tests: how many plants stand on the asphalt of a street.</summary>
        public int OnHard(LocInfo info)
        {
            int n = 0;
            if (beds == null || info.roads == null) return 0;
            foreach (var b in beds) foreach (var p in b.plants)
            {
                var at = World.I.root.InverseTransformPoint(p.place);
                bool hit = false;
                foreach (var e in info.roads.edges)
                    for (int i = 0; i + 1 < e.pts.Length && !hit; i++)
                    {
                        Vector2 a = new Vector2(e.pts[i].x, e.pts[i].z), d = new Vector2(e.pts[i + 1].x, e.pts[i + 1].z) - a,
                            q = new Vector2(at.x, at.z);
                        float k = Mathf.Clamp01(Vector2.Dot(q - a, d) / Mathf.Max(0.001f, d.sqrMagnitude));
                        hit = (q - a - d * k).magnitude < RoadNet.Half - 0.3f && Mathf.Abs(at.y - e.pts[i].y) < 2f;
                    }
                if (hit) n++;
            }
            return n;
        }

        public int Tall => tallA == null ? 0 : tallA.plants.Count + tallB.plants.Count;

        void Collect(Transform root)
        {
            I = this;
            if (shader == null) shader = Resources.Load<Shader>("Shaders/TF_Grass");
            var van = root.Find("Van");
            var trailer = root.Find("WaterTrailer");
            var cave = SeaCave.I != null ? SeaCave.I.root : null;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var t = r.transform;
                if (r.enabled && !(cave != null && t.IsChildOf(cave)) && !(van != null && t.IsChildOf(van))
                    && !(trailer != null && t.IsChildOf(trailer))) Take(r);
            }
        }

        void Take(MeshRenderer r)
        {
            var f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) return;
            // (grass may stand between flowers and toadstools; the bushes count once)
            var many = r.GetComponent<Detail>();
            if (many != null && many.lod != Detail.Near && !many.solid) return;
            var mats = r.sharedMaterials;
            for (int s = 0; s < mats.Length && s < f.sharedMesh.subMeshCount; s++)
            {
                var m = mats[s];
                if (m == null) continue;
                int kind = Locations.LawnKind(m);
                if (kind == 3) continue; // the far hills
                pieces.Add(new Piece { mesh = f.sharedMesh, sub = s, at = r.transform.localToWorldMatrix, b = r.bounds,
                    lawn = kind > 0 ? LawnMat(m, kind) : null,
                    water = m.shader == Mats.WaterShader });
            }
        }

        static Material LawnMat(Material m, int kind)
        {
            if (lawnMats.TryGetValue(m, out var l) && l != null) return l;
            l = new Material(shader) { name = "LawnMap" };
            l.SetTexture(Mats._BaseMap, m.GetTexture(Mats._BaseMap));
            l.SetTextureScale(Mats._BaseMap, m.GetTextureScale(Mats._BaseMap));
            l.SetColor(Mats._BaseColor, m.GetColor(Mats._BaseColor));
            l.SetFloat("_Mown", kind == 1 ? 1 : 0);
            return lawnMats[m] = l;
        }

        void Prepare()
        {
            lawnRT = new RenderTexture(N, N, 24, RenderTextureFormat.ARGBFloat) { name = "Lawn", filterMode = FilterMode.Point };
            coverRT = new RenderTexture(N, N, 0, RenderTextureFormat.ARGB32) { name = "Cover", filterMode = FilterMode.Point };
            cmd = new CommandBuffer { name = "Meadow map" };
            if (cover == null)
            {
                cover = new Material(shader) { name = "Cover" };
                cover.SetFloat("_Above", 0.7f);
                coverWater = new Material(shader) { name = "CoverWater" };
                coverWater.SetFloat("_Above", 60f);
            }
            Bed B(string name, float foot = 0.84f, float tip = 1.34f)
            {
                var mesh = BlendArt.Mesh(name);
                var b = new Bed { mesh = mesh, mat = new Material(shader) { name = name },
                    data = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Most, 32),
                    args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, GraphicsBuffer.IndirectDrawIndexedArgs.size) };
                b.mat.SetBuffer("_Plants", b.data);
                b.mat.SetVector("_Blade", new Vector4(foot, tip));
                b.mat.SetVector("_Shade", new Vector4(0.52f, 0.56f, 0.78f, 0.48f));
                return b;
            }
            shortA = B("NGrassA");
            shortB = B("NGrassB");
            wide = B("NGrassA");
            tallA = B("NTallA", 0.56f, 1.3f);
            tallB = B("NTallB", 0.56f, 1.3f);
            fern = B("NFern");
            flowers = new[] { B("NDaisy"), B("NPoppy"), B("NCornflower"), B("NButtercup") };
            beds = new[] { shortA, shortB, wide, tallA, tallB, fern, flowers[0], flowers[1], flowers[2], flowers[3] };
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            if (lawnRT != null) lawnRT.Release();
            if (coverRT != null) coverRT.Release();
            if (cmd != null) cmd.Release();
            if (beds != null) foreach (var b in beds)
            {
                b.data.Release();
                b.args.Release();
                Destroy(b.mat);
            }
        }

        // ------------------------------------------------------------------ the map
        void Ask(Vector3 at)
        {
            if (lawnRT == null) Prepare();
            asking = true;
            asked = Time.unscaledTime;
            float t0 = Time.realtimeSinceStartup;
            askedAt = new Vector2(Mathf.Floor(at.x) - Size * 0.5f, Mathf.Floor(at.z) - Size * 0.5f);
            var area = new Bounds(new Vector3(askedAt.x + Size * 0.5f, at.y, askedAt.y + Size * 0.5f), new Vector3(Size, 400f, Size));
            cmd.Clear();
            cmd.SetGlobalVector("_MeadowMap", new Vector4(askedAt.x, askedAt.y, Size, at.y));
            cmd.SetRenderTarget(lawnRT);
            cmd.ClearRenderTarget(true, true, new Color(-9999f, 0, 0, 0));
            foreach (var p in pieces) if (p.lawn != null && p.b.Intersects(area)) cmd.DrawMesh(p.mesh, p.at, p.lawn, p.sub, 1);
            cmd.SetRenderTarget(coverRT);
            cmd.ClearRenderTarget(false, true, Color.clear);
            cmd.SetGlobalTexture("_Lawn", lawnRT);
            foreach (var p in pieces) if (p.lawn == null && p.b.Intersects(area)) cmd.DrawMesh(p.mesh, p.at, p.water ? coverWater : cover,
                p.sub, 2);
            Graphics.ExecuteCommandBuffer(cmd);
            AskCost = (Time.realtimeSinceStartup - t0) * 1000f;
            lawnIn = null;
            overIn = null;
            var where = askedAt;
            AsyncGPUReadback.Request(lawnRT, 0, q => Got(q, where, true));
            AsyncGPUReadback.Request(coverRT, 0, q => Got(q, where, false));
        }

        void Got(AsyncGPUReadbackRequest q, Vector2 where, bool ground)
        {
            if (this == null || where != askedAt) return;
            if (q.hasError) { asking = false; return; }
            if (ground) lawnIn = q.GetData<Color>().ToArray();
            else overIn = q.GetData<Color32>().ToArray();
            if (lawnIn == null || overIn == null) return;
            lawn = lawnIn;
            over = overIn;
            mapAt = where;
            have = true;
            asking = false;
            grownAt = Vector3.one * 1e9f;
        }

        /// <summary>What the map says about a spot: green and nothing on it?</summary>
        bool Look(float x, float z, out Color c)
        {
            int ix = (int)((x - mapAt.x) / Px), iz = (int)((z - mapAt.y) / Px);
            if (ix < 0 || iz < 0 || ix >= N || iz >= N) { c = default; return false; }
            int k = iz * N + ix;
            c = lawn[k];
            return c.r > -900f && over[k].r < 128;
        }

        bool Free(float x, float z, float r) => Look(x - r, z, out _) && Look(x + r, z, out _) && Look(x, z - r, out _) && Look(x, z + r,
            out _);

        // ------------------------------------------------------------------ planting
        static uint Mix(int x, int z, uint salt)
        {
            uint h = (uint)x * 374761393u + (uint)z * 668265263u + salt * 2246822519u;
            h = (h ^ h >> 13) * 1274126177u;
            return h ^ h >> 16;
        }

        static float F(ref uint h)
        {
            h = h * 1664525u + 1013904223u;
            return (h >> 8) / 16777216f;
        }

        static void Add(Bed b, Vector3 p, float turn, float size, Color g)
        {
            if (b.plants.Count >= Most) return;
            float r = g.g >= 2f ? g.g - 2f : g.g;
            b.plants.Add(new Plant { place = new Vector4(p.x, p.y, p.z, turn), tint = new Vector4(r, g.b, g.a, size) });
        }

        void Plants(Vector3 eye)
        {
            foreach (var b in beds) b.plants.Clear();
            float near = NearR[quality], far = FarR[quality];
            const float Slack = 3.5f;
            // the short grass: dense close by, wider apart further out
            Scatter(eye, 0.35f, near + Slack, 0f, 11, (Vector3 p, Color g, ref uint h) =>
            {
                if (!Free(p.x, p.z, 0.14f)) return;
                bool mown = g.g >= 2f;
                Add(F(ref h) < 0.5f ? shortA : shortB, p, F(ref h) * 6.28f, (mown ? 0.55f : 0.8f) + F(ref h) * 0.5f, g);
            });
            Scatter(eye, 0.78f, far + Slack, near * 0.62f, 23, (Vector3 p, Color g, ref uint h) =>
            {
                if (!Free(p.x, p.z, 0.2f)) return;
                Add(wide, p, F(ref h) * 6.28f, (g.g >= 2f ? 1.05f : 1.45f) + F(ref h) * 0.5f, g);
            });
            // the high grass: in patches out in the wild, and where no mower gets to: along walls, fences and trees
            Scatter(eye, 0.5f, far + Slack, 0f, 37, (Vector3 p, Color g, ref uint h) =>
            {
                float luck = F(ref h);
                if (g.g < 2f)
                {
                    float patch = Mathf.PerlinNoise(p.x * 0.055f + 311f, p.z * 0.055f + 97f);
                    if (patch < 0.5f || luck > (patch - 0.47f) * 6f || !Free(p.x, p.z, 0.4f)) return;
                    Add(F(ref h) < 0.55f ? tallA : tallB, p, F(ref h) * 6.28f, 0.65f + (patch - 0.5f) * 1.6f + F(ref h) * 0.35f, g);
                }
                else if (luck < 0.45f && Free(p.x, p.z, 0.18f) && !Free(p.x, p.z, 0.62f))
                    Add(tallB, p, F(ref h) * 6.28f, 0.4f + F(ref h) * 0.32f, g);
            });
            // flowers: one kind at a time, in drifts
            Scatter(eye, 0.8f, far + Slack, 0f, 53, (Vector3 p, Color g, ref uint h) =>
            {
                float luck = F(ref h), drift = Mathf.PerlinNoise(p.x * 0.09f + 41f, p.z * 0.09f + 503f);
                if (luck > (g.g < 2f ? 0.05f + Mathf.Max(0, drift - 0.52f) * 1.9f : 0.03f + Mathf.Max(0,
                    drift - 0.6f) * 0.7f) || !Free(p.x, p.z, 0.25f)) return;
                float kind = Mathf.PerlinNoise(p.x * 0.03f + 700f, p.z * 0.03f + 12f) * 1.5f - 0.25f + (F(ref h) - 0.5f) * 0.5f;
                Add(flowers[Mathf.Clamp((int)(kind * 4f), 0, 3)], p, F(ref h) * 6.28f, 1f + F(ref h) * 0.5f, g);
            });
            // a fern here and there where nobody mows
            Scatter(eye, 2.6f, far + Slack, 0f, 71, (Vector3 p, Color g, ref uint h) =>
            {
                if (g.g < 2f && F(ref h) < 0.16f && Free(p.x, p.z, 0.5f)) Add(fern, p, F(ref h) * 6.28f, 0.75f + F(ref h) * 0.5f, g);
            });
            var all = new Vector4(-2f, -1f, far - 7f, far);
            shortA.fade = shortB.fade = new Vector4(-2f, -1f, near - 5f, near);
            wide.fade = new Vector4(near * 0.66f, near, far - 7f, far);
            tallA.fade = tallB.fade = fern.fade = all;
            foreach (var f in flowers) f.fade = all;
            foreach (var b in beds)
            {
                if (b.plants.Count == 0) continue;
                b.data.SetData(b.plants);
                b.mat.SetVector("_Fade", b.fade);
                b.args.SetData(new[] { new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = b.mesh.GetIndexCount(0),
                    instanceCount = (uint)b.plants.Count } });
            }
        }

        delegate void Sow(Vector3 p, Color ground, ref uint luck);

        /// <summary>One try per square of a grid that never moves, inside the ring `r0`..`r1` round the eye.</summary>
        void Scatter(Vector3 eye, float step, float r1, float r0, uint salt, Sow sow)
        {
            int x0 = Mathf.FloorToInt((eye.x - r1) / step), x1 = Mathf.CeilToInt((eye.x + r1) / step);
            int z0 = Mathf.FloorToInt((eye.z - r1) / step), z1 = Mathf.CeilToInt((eye.z + r1) / step);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    uint h = Mix(x, z, salt);
                    float px = (x + F(ref h)) * step, pz = (z + F(ref h)) * step;
                    float d2 = (px - eye.x) * (px - eye.x) + (pz - eye.z) * (pz - eye.z);
                    if (d2 > r1 * r1 || d2 < r0 * r0 || !Look(px, pz, out var g)) continue;
                    sow(new Vector3(px, g.r, pz), g, ref h);
                }
        }

        // ------------------------------------------------------------------ every frame
        void LateUpdate()
        {
            var cam = PlayerController.Cam;
            if (cam == null || pieces.Count == 0) return;
            var eye = cam.transform.position;
            if (quality != Options.Quality)
            {
                quality = Mathf.Clamp(Options.Quality, 0, 3);
                grownAt = Vector3.one * 1e9f;
            }
            float slack = Size * 0.5f - FarR[quality] - 4f;
            var mid = have ? mapAt + Vector2.one * Size * 0.5f : Vector2.one * 1e9f;
            bool stale = Mathf.Max(Mathf.Abs(mid.x - eye.x), Mathf.Abs(mid.y - eye.z)) > slack;
            if (stale && (!asking || Time.unscaledTime - asked > 2f)) Ask(eye);
            if (!have) return;
            var moved = eye - grownAt;
            moved.y = 0;
            if (moved.sqrMagnitude > 9f)
            {
                grownAt = eye;
                float t0 = Time.realtimeSinceStartup;
                Plants(eye);
                Cost = (Time.realtimeSinceStartup - t0) * 1000f;
            }
            Walkers();
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Draw;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

        /// <summary>Right before the world camera draws (also when a picture is taken in between: tests, photo mode).</summary>
        void Draw(ScriptableRenderContext context, Camera cam)
        {
            if (!On || !have || beds == null || cam != PlayerController.Cam) return;
            foreach (var b in beds)
            {
                if (b.plants.Count == 0) continue;
                b.mat.SetVectorArray("_Walkers", walkers);
                var rp = new RenderParams(b.mat) { worldBounds = new Bounds(grownAt, Vector3.one * 130f),
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = true, layer = Layers.Default, camera = cam };
                Graphics.RenderMeshIndirect(rp, b.mesh, b.args);
            }
        }

        /// <summary>Feet and wheels press the grass aside.</summary>
        static void Walkers()
        {
            int n = 0;
            foreach (var p in NetPlayer.All)
            {
                if (p == null || n >= 5) continue;
                var at = p.transform.position;
                walkers[n++] = new Vector4(at.x, at.y, at.z, (CartDrive.I != null && World.I != null && World.I.CartSeatOf(p.OwnerClientId) >= 0 ? 1.3f : 0.55f)
                    * Mathf.Clamp(p.scale, 0.05f, 1f));
            }
            var w = World.I;
            if (w != null && w.root != null)
            {
                var f = Quaternion.Euler(0, w.vanYaw, 0) * Vector3.forward;
                for (float k = -1.5f; k < 2f; k += 1.5f)
                {
                    var at = w.vanPos + f * k;
                    walkers[n++] = new Vector4(at.x, at.y, at.z, 1.7f);
                }
            }
            while (n < 8) walkers[n++] = Vector4.zero;
        }
    }
}
