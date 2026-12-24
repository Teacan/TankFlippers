using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>A fish bag you can see into: thin clear plastic, the water inside staying level and sloshing while it is
    /// carried, and the fish (up to four little stand-ins) swimming round in it. The prop's own mesh keeps its bounds
    /// (collider, carry grips); only its material changes and two children are added.</summary>
    public class BagView : MonoBehaviour
    {
        PropView pv;
        int propId = -1;
        Mesh waterMesh;
        Transform water;
        Vector3[] basePos, baseN, pos, nrm;
        Vector3 lastPos, lastVel;
        Vector2 tilt, tiltVel;
        bool started;
        readonly List<FishView> minis = new List<FishView>();
        int shownSp = int.MinValue, shownN = -1;
        static Material plastic, waterMat;
        const float R = 0.069f;
        static readonly Vector3 Ctr = new Vector3(0, 0.078f, 0);
        const float FillY = 0.118f; // bag-local height of the water line
        const int Lat = 8, Lon = 14;

        public static void Attach(PropView pv)
        {
            if (pv.GetComponent<BagView>() != null) return;
            var b = pv.gameObject.AddComponent<BagView>();
            b.pv = pv;
            b.Build();
        }

        void Build()
        {
            if (plastic == null)
            {
                plastic = Mats.Glass();
                plastic.name = "BagPlastic";
                plastic.SetColor("_Tint", new Color(0.86f, 0.95f, 1f, 0.09f));
                plastic.SetColor("_EdgeColor", new Color(1f, 1f, 1f, 0f));
                plastic.renderQueue = 3002;
            }
            if (waterMat == null)
            {
                waterMat = Mats.Water();
                waterMat.name = "BagWater";
                waterMat.renderQueue = 3001;
                waterMat.SetColor(Mats._ShallowColor, new Color(0.55f, 0.86f, 0.96f, 0.26f));
                waterMat.SetColor(Mats._DeepColor, new Color(0.18f, 0.55f, 0.76f, 0.5f));
                waterMat.SetColor("_FoamColor", new Color(0.9f, 1f, 1f, 0.6f));
                waterMat.SetFloat("_WaveAmp", 0f);
            }
            pv.rend.sharedMaterial = plastic;
            pv.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // the knot stays solid yellow (the glass would wash it out)
            var kb = new MB();
            kb.Torus(new Vector3(0, 0.17f, 0), 0.0128f, 0.0046f, 8, 4, new Color32(255, 208, 32, 255));
            var knot = Mats.MakeObj("Knot", kb.ToMesh("bag_knot"), Mats.Vertex, pv.rend.transform, true);
            knot.layer = pv.rend.gameObject.layer;

            // the water: a ball whose top is cut flat by a level, sloshing plane (rebuilt every frame, ~130 verts)
            int n = (Lat + 1) * (Lon + 1);
            basePos = new Vector3[n];
            baseN = new Vector3[n];
            pos = new Vector3[n];
            nrm = new Vector3[n];
            var uvs = new Vector2[n];
            var cols = new Color32[n];
            for (int y = 0; y <= Lat; y++)
            {
                float v = (float)y / Lat, th = v * Mathf.PI;
                for (int x = 0; x <= Lon; x++)
                {
                    float ph = (float)x / Lon * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    int i = y * (Lon + 1) + x;
                    basePos[i] = Ctr + d * R;
                    baseN[i] = d;
                    uvs[i] = new Vector2(0.5f, 0.5f);
                    cols[i] = new Color32(255, 255, 255, 0);
                }
            }
            var tris = new List<int>();
            for (int y = 0; y < Lat; y++)
                for (int x = 0; x < Lon; x++)
                {
                    int a = y * (Lon + 1) + x, b = a + Lon + 1;
                    tris.Add(a);
                    tris.Add(a + 1);
                    tris.Add(b + 1);
                    tris.Add(a);
                    tris.Add(b + 1);
                    tris.Add(b);
                }
            waterMesh = new Mesh { name = "bag_water" };
            waterMesh.MarkDynamic();
            waterMesh.vertices = basePos;
            waterMesh.normals = baseN;
            waterMesh.uv = uvs;
            waterMesh.colors32 = cols;
            waterMesh.SetTriangles(tris, 0);
            waterMesh.bounds = new Bounds(Ctr, Vector3.one * R * 2.2f);
            var wgo = Mats.MakeObj("BagWater", waterMesh, waterMat, pv.rend.transform, false);
            wgo.layer = Layers.Water;
            water = wgo.transform;
        }

        void LateUpdate()
        {
            if (water == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            if (propId < 0)
            {
                var tag = GetComponent<PropTag>();
                if (tag != null) propId = tag.id;
            }
            PropRt p = null;
            if (World.I != null && propId >= 0) World.I.props.TryGetValue(propId, out p);
            if (p != null && (p.content != shownSp || Mathf.Max(1, p.count) != shownN)) MakeMinis(p.content, Mathf.Max(1, p.count));
            bool flying = p != null && p.flying;

            // slosh: the water lags behind the bag's motion like a damped pendulum
            var wp = transform.position;
            if (!started)
            {
                lastPos = wp;
                lastVel = Vector3.zero;
                started = true;
            }
            var vel = (wp - lastPos) / dt;
            lastPos = wp;
            var acc = Vector3.ClampMagnitude((vel - lastVel) / dt, 40f);
            lastVel = vel;
            if (flying) acc = Vector3.zero;
            var target = new Vector2(acc.x, acc.z) * 1.4f;
            tiltVel += ((target - tilt) * 75f - tiltVel * 5.5f) * dt;
            tilt += tiltVel * dt;
            tilt = Vector2.ClampMagnitude(tilt, 24f);
            // in world space: the plane through the water line, tilted against the push
            var planeN = Quaternion.Euler(tilt.y, 0, -tilt.x) * Vector3.up;
            var planeP = pv.rend.transform.TransformPoint(new Vector3(0, FillY, 0));
            var toLocal = water.worldToLocalMatrix;
            var toWorld = water.localToWorldMatrix;
            var nLocal = toLocal.MultiplyVector(planeN).normalized;
            for (int i = 0; i < basePos.Length; i++)
            {
                var w = toWorld.MultiplyPoint3x4(basePos[i]);
                float above = Vector3.Dot(w - planeP, planeN);
                if (above > 0)
                {
                    pos[i] = toLocal.MultiplyPoint3x4(w - planeN * above);
                    nrm[i] = nLocal;
                }
                else { pos[i] = basePos[i]; nrm[i] = baseN[i]; }
            }
            waterMesh.vertices = pos;
            waterMesh.normals = nrm;

            // the fish swim round below the water line (or tumble, mid-throw)
            for (int k = 0; k < minis.Count; k++)
            {
                var f = minis[k];
                if (f == null) continue;
                float sp = 1.3f + k * 0.37f, ang = Time.time * sp + k * 2.1f;
                float rr = 0.028f + 0.008f * Mathf.Sin(Time.time * 0.7f + k);
                float y = Mathf.Lerp(0.035f, 0.095f, 0.5f + 0.5f * Mathf.Sin(Time.time * 0.9f + k * 1.7f));
                f.transform.localPosition = new Vector3(Mathf.Cos(ang) * rr, y, Mathf.Sin(ang) * rr);
                f.transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f + k) * 12f, -ang * Mathf.Rad2Deg, 0);
                f.swimSpeed01 = flying ? 1f : 0.45f;
                f.flopping = false;
            }
        }

        void MakeMinis(int sp, int n)
        {
            foreach (var f in minis) if (f != null) Destroy(f.gameObject);
            minis.Clear();
            shownSp = sp;
            shownN = n;
            var s = FishDB.Get(sp);
            if (s == null) return;
            float mul = Mathf.Min(1f, 0.05f / Mathf.Max(0.01f, s.length));
            for (int k = 0; k < Mathf.Min(n, 4); k++)
            {
                var f = FishView.Create(s, pv.rend.transform, mul * (0.85f + 0.08f * k));
                foreach (var c in f.GetComponentsInChildren<Collider>()) Destroy(c); // never caught by an aim ray
                f.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                minis.Add(f);
            }
        }
    }
}
