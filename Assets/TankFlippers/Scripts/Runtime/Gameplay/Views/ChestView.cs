using UnityEngine;

namespace TF
{
    /// <summary>The hinged lid of a treasure chest. The prop's count says how it stands (0 as bought: ajar, 1 wide open,
    /// 2 shut; Cmd.Chest toggles it). The Bubbling Treasure Chest burps: under water its lid pops up now and then and
    /// lets out a gush of bubbles.</summary>
    public class ChestView : MonoBehaviour
    {
        const float Ajar = -35f, Open = -108f, Shut = 0f;
        PropView pv;
        Transform lid;
        PropTag propTag;
        float ang = Ajar, vel, burpT, burpK;
        int lastState = -1;

        public static void Attach(PropView pv, PM m, bool broken)
        {
            var body = PropArt.ChestBody(m, broken);
            var lidMesh = PropArt.ChestLid(m, broken);
            if (body == null || lidMesh == null || pv.mf == null) return;
            pv.mf.sharedMesh = body;
            var cv = pv.GetComponent<ChestView>();
            if (cv == null) cv = pv.gameObject.AddComponent<ChestView>();
            cv.pv = pv;
            if (cv.lid == null)
            {
                var go = new GameObject("Lid");
                go.layer = pv.mf.gameObject.layer;
                go.transform.SetParent(pv.mf.transform, false);
                go.transform.localPosition = PropArt.ChestHinge(m);
                cv.LidFilter = go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Vertex;
                cv.lid = go.transform;
            }
            cv.LidFilter.sharedMesh = lidMesh;
            pv.chest = cv;
            cv.box = lidMesh.bounds;
            cv.box.Expand(0.008f);
            if (pv.dirt != null)
            {
                pv.dirt.mapper = cv.OnBody;
                pv.dirt.Also(cv.lid.GetComponent<Renderer>(), PropArt.ChestHinge(m));
            }
            cv.lid.localRotation = Quaternion.Euler(cv.ang, 0, 0);
            cv.burpT = Random.Range(4f, 10f);
        }

        public MeshFilter LidFilter { get; private set; }
        Bounds box;

        /// <summary>The dirt was made for the chest with its lid shut: a spot on the lid, however far it is open, is the same spot
        /// there.</summary>
        Vector3 OnBody(Vector3 world)
        {
            var q = lid.InverseTransformPoint(world);
            return box.Contains(q) ? q + lid.localPosition : pv.mf.transform.InverseTransformPoint(world);
        }

        /// <summary>For tests: the lid at this angle, right now.</summary>
        public void Set(float a)
        {
            ang = a;
            lid.localRotation = Quaternion.Euler(a, 0, 0);
        }

        PropRt Prop()
        {
            if (propTag == null) propTag = GetComponent<PropTag>();
            if (propTag == null || World.I == null) return null;
            return World.I.props.TryGetValue(propTag.id, out var p) ? p : null;
        }

        void Update()
        {
            if (lid == null) return;
            float dt = Time.deltaTime;
            var p = Prop();
            int state = p != null ? p.count : 0;
            float target = state == 1 ? Open : state == 2 ? Shut : Ajar;
            // the first look at a chest snaps; after that a change swings (and rattles out a few coins of sparkle)
            if (lastState < 0) { lastState = state; ang = target; }
            else if (state != lastState)
            {
                lastState = state;
                vel += state == 1 ? -260f : 160f;
                if (state == 1)
                {
                    Fx.Scale = 0.35f;
                    Fx.Sparkle(lid.position + Vector3.up * 0.03f, 6);
                    Fx.Scale = 1f;
                }
            }
            // the Bubbling Treasure Chest: under water it burps every so often (unless someone opened it wide)
            bool wet = false;
            if (pv != null && pv.model == PM.TreasureChest && p != null && p.tank >= 0 && p.holder == World.NoOne
                && World.I.tanks.TryGetValue(p.tank, out var t) && t.v != null)
                wet = t.v.InsideWater(lid.position, 0.005f);
            if (wet && state != 1)
            {
                burpT -= dt;
                if (burpT <= 0)
                {
                    burpT = Random.Range(8f, 14f);
                    burpK = 1f;
                    vel -= 220f;
                    var mouth = lid.position + lid.forward * 0.05f + Vector3.up * 0.02f;
                    Fx.Scale = 0.4f;
                    Fx.Bubbles(mouth, 14);
                    Fx.Scale = 1f;
                    Sfx.At(SfxId.Bubble, mouth, 0.35f, 0.7f);
                }
            }
            else if (wet && Random.value < dt * 0.6f)
            {
                Fx.Scale = 0.3f;
                Fx.Bubbles(lid.position + Vector3.up * 0.04f, 1);
                Fx.Scale = 1f;
            }
            burpK = Mathf.MoveTowards(burpK, 0f, dt * 1.6f);
            float want = Mathf.Min(target, Mathf.Lerp(target, -62f, burpK));
            // a damped spring: the lid swings, overshoots a little and settles
            vel += ((want - ang) * 90f - vel * 11f) * dt;
            ang += vel * dt;
            // slams on the rim
            if (ang > 2f)
            {
                ang = 2f;
                if (vel > 0) vel *= -0.35f;
            }
            lid.localRotation = Quaternion.Euler(ang, 0, 0);
        }
    }
}
