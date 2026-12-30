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

        /// <summary>A chest's lid moves by itself (null = this is no chest).</summary>
        [System.NonSerialized] public ChestView chest;

        /// <summary>What a ray meets on the model as it stands there now, lid and all.</summary>
        public bool Ray(Vector3 o, Vector3 d, float max, out Vector3 p, out Vector3 n)
        {
            bool hit = MeshRay.Cast(mf.sharedMesh, mf.transform, o, d, max, out p, out n);
            var lid = chest != null ? chest.LidFilter : null;
            if (lid == null || !MeshRay.Cast(lid.sharedMesh, lid.transform, o, d, hit ? Vector3.Distance(o, p) : max, out var lp, out var ln))
                return hit;
            p = lp;
            n = ln;
            return true;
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
            travel = m == PM.Bucket && World.Travel;
            var mesh = PropArt.Get(travel ? PM.TCarryTank : m, brk);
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
                dirt.MaskToMesh(PropArt.HasLid(m) && PropArt.ChestShut(m, brk) is Mesh shut ? shut : mesh);
                if (PropArt.IsNatural(m)) dirt.finish = 0.1f; // (a thousand leaves: nobody should have to hunt for the last speck)
            }
            if (m == PM.Bucket && water == null) water = BucketWater(transform, travel);
            if (travel && panes == null) panes = TravelGlass(rend.transform);
            if (m == PM.CleanTable && GetComponent<CleanTableView>() == null) CleanTableView.Attach(this);
            if (m == PM.FishBag) BagView.Attach(this);
            if (m == PM.CritterBox) BoxView.Attach(this);
            if (m == PM.TDustpan) PanView.Attach(this);
            if (m == PM.TCarrier && panes == null) panes = CarrierPanes(rend.transform);
            if (PropArt.HasLid(m)) ChestView.Attach(this, m, brk);
            if (m == PM.VetCase) VetCaseView.Attach(this);
            if (m == PM.EggNest) NestView.Attach(this);
            if (m == PM.Incubator) IncubatorView.Attach(this);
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

        Transform water, panes;
        /// <summary>The upgraded bucket: a little tank with a handle.</summary>
        bool travel;

        /// <summary>The clear windows of the critter carrier: nobody hops out through a gap.</summary>
        static Transform CarrierPanes(Transform parent)
        {
            var mb = new MB { keepFlush = true };
            var c = new Color32(214, 238, 240, 70);
            mb.Box(new Vector3(0, 0.103f, 0.1125f), new Vector3(0.31f, 0.094f, 0.002f), c);
            mb.Box(new Vector3(0, 0.103f, -0.1125f), new Vector3(0.31f, 0.094f, 0.002f), c);
            mb.Box(new Vector3(0.1665f, 0.103f, 0), new Vector3(0.002f, 0.094f, 0.2f), c);
            mb.Box(new Vector3(-0.1665f, 0.103f, 0), new Vector3(0.002f, 0.094f, 0.2f), c);
            var go = Mats.MakeObj("Panes", mb.ToMesh("carrier_panes"), Mats.Clear, parent, false);
            return go.transform;
        }

        /// <summary>The four panes of the travel tank.</summary>
        static Transform TravelGlass(Transform parent)
        {
            var mb = new MB { keepFlush = true };
            var c = new Color32(206, 236, 244, 58);
            mb.Box(new Vector3(0, 0.16f, 0.106f), new Vector3(0.3f, 0.25f, 0.003f), c);
            mb.Box(new Vector3(0, 0.16f, -0.106f), new Vector3(0.3f, 0.25f, 0.003f), c);
            mb.Box(new Vector3(0.156f, 0.16f, 0), new Vector3(0.003f, 0.25f, 0.2f), c);
            mb.Box(new Vector3(-0.156f, 0.16f, 0), new Vector3(0.003f, 0.25f, 0.2f), c);
            return Mats.MakeObj("Glass", mb.ToMesh("travel_glass"), Mats.Clear, parent, false).transform;
        }

        float waterShown = -1;
        int propId = -1;
        bool wStarted;
        Vector3 wLastPos, wLastVel;
        Vector2 wTilt, wTiltVel;

        /// <summary>The bucket's water: a disc drawn with the tank water shader (depth-tinted, foam rim). Its height
        /// follows how full the bucket is (<see cref="PropRt.count"/> = percent), it stays level and sloshes.</summary>
        static Transform BucketWater(Transform parent, bool square)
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
            if (square) Square(mb);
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

        /// <summary>The round disc of water pulled out to a rectangle.</summary>
        static void Square(MB mb)
        {
            for (int i = 0; i < mb.V.Count; i++)
            {
                var p = mb.V[i];
                float m = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z));
                if (m > 1e-4f) mb.V[i] = p / m;
            }
        }

        void UpdateBucket(float dt)
        {
            if (travel != World.Travel)
            {
                // just bought: the same bucket, a size better
                Destroy(water.gameObject);
                water = null;
                if (panes != null) Destroy(panes.gameObject);
                panes = null;
                Build(PM.Bucket, false, false);
                return;
            }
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
            if (travel)
            {
                water.position = transform.TransformPoint(new Vector3(0, h, 0));
                water.rotation = Quaternion.Euler(wTilt.y * 0.5f, 0, -wTilt.x * 0.5f) * Quaternion.Euler(0, transform.eulerAngles.y, 0);
                water.localScale = new Vector3(0.154f, 1, 0.104f);
                return;
            }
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
