using UnityEngine;

namespace TF
{
    /// <summary>Visual for a decor / equipment / misc prop with optional dirt volume.</summary>
    public class PropView : MonoBehaviour
    {
        public PM model;
        public MeshRenderer rend;
        public MeshFilter mf;
        public BoxCollider col;
        /// <summary>A piece of an aquascape is touched on its own shape, not on a box round it (a wave of stone is mostly gaps).</summary>
        public MeshCollider hull;

        public void SetCol(bool on)
        {
            if (hull != null) hull.enabled = on;
            else if (col != null) col.enabled = on;
        }

        public DirtSurface dirt;
        float sway, swayAmp;

        public static PropView Create(PM m, Transform parent, bool broken = false, bool withDirt = true)
        {
            var go = new GameObject(m.ToString());
            go.transform.SetParent(parent, false);
            go.layer = Layers.Prop;
            var pv = go.AddComponent<PropView>();
            pv.Build(m, broken, withDirt);
            return pv;
        }

        public void Build(PM m, bool brk, bool withDirt)
        {
            model = m;
            var mesh = PropArt.Get(m, brk);
            if (mf == null)
            {
                var vis = new GameObject("Vis");
                vis.transform.SetParent(transform, false);
                vis.layer = gameObject.layer;
                mf = vis.AddComponent<MeshFilter>();
                rend = vis.AddComponent<MeshRenderer>();
                rend.sharedMaterial = PropArt.Mat(m);
                col = vis.AddComponent<BoxCollider>();
            }
            mf.sharedMesh = mesh;
            var b = mesh.bounds;
            col.center = b.center;
            col.size = Vector3.Max(b.size, Vector3.one * 0.03f);
            if (PropArt.IsNatural(m) && hull == null)
            {
                hull = rend.gameObject.AddComponent<MeshCollider>();
                hull.sharedMesh = BlendArt.Hull(m.ToString());
                col.enabled = false;
            }
            if (Shelves.IsShelf(m) && GetComponent<ShelfView>() == null) ShelfView.Attach(this, m);
            if (withDirt && dirt == null && m != PM.Creation) // a creation gets its dirt once its parts are known
            {
                dirt = rend.gameObject.AddComponent<DirtSurface>();
                dirt.label = ItemDB.ByModel(m)?.name ?? m.ToString();
                Vector3 sz = b.size + Vector3.one * 0.02f;
                int Res(float v) => Mathf.Clamp(Mathf.RoundToInt(v * 90f), 4, 28);
                dirt.Setup(rend, b.min - Vector3.one * 0.01f, sz, Res(sz.x), Res(sz.y), Res(sz.z));
                dirt.MaskToMesh(mesh);
                if (PropArt.IsNatural(m)) dirt.finish = 0.1f; // (a thousand leaves: nobody should have to hunt for the last speck)
            }
            if (m == PM.Bucket && water == null) water = BucketWater(transform);
            if (m == PM.CleanTable && GetComponent<CleanTableView>() == null) CleanTableView.Attach(this);
            if (m == PM.FishBag) BagView.Attach(this);
            if (m == PM.CritterBox) BoxView.Attach(this);
            if (PropArt.HasLid(m)) ChestView.Attach(this, m, brk);
            if (m == PM.VetCase) VetCaseView.Attach(this);
            swayAmp = IsPlant(m) && !Stiff(m) && !PropArt.IsNatural(m) ? 2.5f : 0f;
            sway = Random.value * 10f;
        }

        /// <summary>Glued-together decor: one mesh from the parts' models, then a dirt volume fitted to it.</summary>
        public void BuildCreation(System.Collections.Generic.List<Part> parts, int id)
        {
            var mb = new MB();
            bool plant = false, nat = false;
            foreach (var pt in parts)
            {
                var d = ItemDB.Get(pt.item);
                if (d == null || d.model == PM.Creation) continue;
                plant |= IsPlant(d.model);
                nat |= PropArt.IsNatural(d.model);
                mb.Append(PropArt.Get(d.model, false), Matrix4x4.TRS(pt.pos, pt.rot, Vector3.one * d.scale),
                    new Color32(255, 255, 255, 255));
            }
            mb.keepFlush |= nat; // (leaves by the thousand: nothing to compare face by face)
            var mesh = mb.ToMesh("creation_" + id);
            mf.sharedMesh = mesh;
            if (nat) rend.sharedMaterial = NatArt.Still;
            else if (plant) rend.sharedMaterial = Mats.VertexCullOff;
            var b = mesh.bounds;
            col.center = b.center;
            col.size = Vector3.Max(b.size, Vector3.one * 0.03f);
            if (dirt == null)
            {
                dirt = rend.gameObject.AddComponent<DirtSurface>();
                dirt.label = Workshop.CreationName(parts);
                Vector3 sz = b.size + Vector3.one * 0.02f;
                int Res(float v) => Mathf.Clamp(Mathf.RoundToInt(v * 90f), 4, 28);
                dirt.Setup(rend, b.min - Vector3.one * 0.01f, sz, Res(sz.x), Res(sz.y), Res(sz.z));
                dirt.MaskToMesh(mesh);
            }
        }

        Transform water;
        float waterShown = -1;
        int propId = -1;
        bool wStarted;
        Vector3 wLastPos, wLastVel;
        Vector2 wTilt, wTiltVel;

        /// <summary>The bucket's water: a disc drawn with the tank water shader (depth-tinted, foam rim). Its height
        /// follows how full the bucket is (<see cref="PropRt.count"/> = percent), it stays level and sloshes.</summary>
        static Transform BucketWater(Transform parent)
        {
            var mb = new MB();
            const int seg = 28;
            const float r = 1f;
            int c0 = mb.Vert(Vector3.zero, Vector3.up, new Vector2(0.5f, 0.5f), new Color32(255, 255, 255, 255));
            for (int i = 0; i <= seg; i++)
            {
                float a = (float)i / seg * Mathf.PI * 2f;
                mb.Vert(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), Vector3.up, new Vector2(0f, 0.5f),
                    new Color32(255, 255, 255, 255)); // uv.x = 0 at the rim: foam ring
            }
            for (int i = 0; i < seg; i++) mb.Tri(c0, c0 + 2 + i, c0 + 1 + i);
            var mat = Mats.Water();
            mat.renderQueue = 3000;
            mat.SetColor(Mats._ShallowColor, new Color(0.38f, 0.78f, 0.9f, 0.34f));
            mat.SetColor(Mats._DeepColor, new Color(0.06f, 0.4f, 0.58f, 0.7f));
            var go = Mats.MakeObj("BucketWater", mb.ToMesh("bucket_water"), mat, parent, false);
            go.layer = Layers.Water;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        /// <summary>Fill height of the bucket's water (local y) for a fill fraction: the inner wall runs from
        /// (r 0.125, y 0.02) to (r 0.155, y 0.305).</summary>
        public static float BucketWaterY(float k) => Mathf.Lerp(0.03f, 0.285f, Mathf.Clamp01(k));

        void UpdateBucket(float dt)
        {
            if (propId < 0)
            {
                var tag = GetComponent<PropTag>();
                if (tag != null) propId = tag.id;
            }
            float want = 0;
            bool flying = false;
            if (World.I != null && propId >= 0 && World.I.props.TryGetValue(propId, out var p))
            {
                want = Mathf.Clamp01(p.count / 100f);
                flying = p.flying;
            }
            if (flying) want = 0;
            waterShown = waterShown < 0 ? want : Mathf.MoveTowards(waterShown, want, dt * (want < waterShown ? 2.5f : 0.6f));
            bool vis = waterShown > 0.02f;
            if (water.gameObject.activeSelf != vis) water.gameObject.SetActive(vis);
            var wp = transform.position;
            if (!wStarted) { wLastPos = wp; wStarted = true; }
            var vel = (wp - wLastPos) / Mathf.Max(dt, 1e-4f);
            wLastPos = wp;
            var acc = Vector3.ClampMagnitude((vel - wLastVel) / Mathf.Max(dt, 1e-4f), 40f);
            wLastVel = vel;
            var target = new Vector2(acc.x, acc.z) * 0.9f;
            wTiltVel += ((target - wTilt) * 60f - wTiltVel * 4.5f) * dt;
            wTilt += wTiltVel * dt;
            wTilt = Vector2.ClampMagnitude(wTilt, 11f);
            if (!vis) return;
            float h = BucketWaterY(waterShown);
            float r = (0.125f + 0.03f * (h - 0.02f) / 0.285f) * 0.985f;
            water.position = transform.TransformPoint(new Vector3(0, h, 0));
            water.rotation = Quaternion.Euler(wTilt.y, 0, -wTilt.x) * Quaternion.Euler(0, transform.eulerAngles.y, 0);
            water.localScale = new Vector3(r, 1, r);
        }

        public static bool IsPlant(PM m) => m >= PM.JavaFern && m <= PM.CactusPlant || m == PM.PlasticPlant
            || m >= PM.TBromeliad && m <= PM.TSavannaGrass || m >= PM.S_JavaFern && m <= PM.S_MMiniChristmas
            || m >= PM.S_Cattail && m <= PM.S_GiantPad;

        static bool Stiff(PM m) => m == PM.TBarrelCactus || m == PM.TPricklyPear || m == PM.TJade || m == PM.TAloe || m == PM.TSnakePlant
            || m == PM.TMoss;

        void Update()
        {
            if (water != null) UpdateBucket(Time.deltaTime);
            if (swayAmp > 0 && rend != null)
            {
                sway += Time.deltaTime;
                rend.transform.localRotation = Quaternion.Euler(Mathf.Sin(sway * 1.3f) * swayAmp, 0, Mathf.Sin(sway * 0.9f + 1f) * swayAmp);
            }
        }
    }
}
