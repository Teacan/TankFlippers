using UnityEngine;

namespace TF
{
    /// <summary>The Soapy Whale at work: the gantry rolls over the van and back, its brushes spin, suds fly, and whoever stands in
    /// the way gets washed too. Also the spray behind the van's wheels on a wet road.</summary>
    public partial class TownView
    {
        const float GantryHome = 5.0f;
        Transform bay, gantry, brushTop;
        readonly Transform[] brushSide = new Transform[2];
        readonly GameObject[] bayLamp = new GameObject[2];
        float brushSpin, sudsT, scrubT, rinsedT, sprayRoadT;
        bool wasWashing;

        void BuildWash()
        {
            if (!info.hasWash) return;
            bay = new GameObject("WashBay").transform;
            bay.SetParent(root, false);
            bay.localPosition = info.wash;
            bay.localRotation = Quaternion.Euler(0, info.washYaw, 0);
            gantry = Mats.MakeObj("Gantry", WashArt.Gantry(), Mats.Vertex, bay).transform;
            gantry.localPosition = new Vector3(0, 0, GantryHome);
            for (int i = 0; i < 2; i++)
            {
                brushSide[i] = Mats.MakeObj("Brush" + i, WashArt.Brush(), Mats.Vertex, gantry).transform;
                brushSide[i].localPosition = new Vector3(i == 0 ? -1.85f : 1.85f, 0.25f, 0);
            }
            var arm = new GameObject("TopBrush").transform;
            arm.SetParent(gantry, false);
            arm.localPosition = new Vector3(1.1f, 2.95f, 0);
            arm.localRotation = Quaternion.Euler(0, 0, 90f);
            brushTop = Mats.MakeObj("Brush", WashArt.Brush(), Mats.Vertex, arm).transform;
            // the light over the way out: green = drive in, red = stop here
            var cols = new[] { Mats.C32("ff3a2a"), Mats.C32("3aff6a") };
            for (int k = 0; k < 2; k++)
            {
                var mb = new MB();
                mb.Disc(Vector3.zero, 0.2f, 18, Vector3.back, Mats.Glow(cols[k]));
                mb.Disc(new Vector3(0, 0, 0.002f), 0.27f, 18, Vector3.back, Mats.C32("1a1c24"));
                bayLamp[k] = Mats.MakeObj("BayLamp" + k, mb.ToMesh("baylamp"), Mats.Vertex, bay, false);
                bayLamp[k].transform.localPosition = new Vector3(0, WashArt.High + 0.06f, WashArt.HalfL - 0.21f);
            }
        }

        /// <summary>How high the van (or its trailer) is at this distance from its middle, forward = +.</summary>
        static float VanTop(float z) => z > 2.75f || z < -6.8f ? 0.9f : z > 2.1f ? 1.15f : z > 1.2f ? Mathf.Lerp(2.05f, 1.3f, (z - 1.2f) / 0.9f)
            : z > -2.4f ? 2.25f : z > -3.2f ? 1.0f : 2.0f;

        void UpdateWash(float dt)
        {
            WheelSpray(dt);
            if (bay == null) return;
            var van = VanDrive.I;
            float c = w.washClock;
            bool on = w.Washing && van != null;
            int there = van != null && VanDrive.I != null ? w.InBay(van.Pos, van.Yaw) : 0;
            bayLamp[0].SetActive(there == 2 || on);
            bayLamp[1].SetActive(!(there == 2 || on));
            // out to the entrance with soap, a moment's rest, home again with water
            float k = !on || c < 0.7f ? 0 : c < 3.8f ? (c - 0.7f) / 3.1f : c < 4.1f ? 1f : c < 7.2f ? 1f - (c - 4.1f) / 3.1f : 0;
            int pass = !on ? 0 : c < 3.95f ? 1 : 2;
            float gz = Mathf.Lerp(GantryHome, -GantryHome, k);
            gantry.localPosition = new Vector3(0, 0, Mathf.MoveTowards(gantry.localPosition.z, gz, dt * 5f));
            gz = gantry.localPosition.z;
            float lz = 99f;
            if (van != null)
            {
                var vp = bay.InverseTransformPoint(van.Pos);
                float way = Vector3.Dot(bay.InverseTransformDirection(Quaternion.Euler(0, van.Yaw, 0) * Vector3.forward), Vector3.forward);
                lz = (gz - vp.z) * Mathf.Sign(way);
            }
            bool over = on && lz < 2.9f && lz > -6.9f;
            float side = over ? (lz < -2.4f && lz > -3.2f ? 1.25f : 1.5f) : 1.85f, top = on ? VanTop(lz) + 0.42f : 2.95f;
            float ease = 1 - Mathf.Exp(-7f * dt);
            for (int i = 0; i < 2; i++)
            {
                var p = brushSide[i].localPosition;
                p.x = Mathf.Lerp(p.x, i == 0 ? -side : side, ease);
                brushSide[i].localPosition = p;
                brushSide[i].localRotation = Quaternion.Euler(0, (i == 0 ? 1 : -1) * brushSpin, 0);
            }
            var arm = brushTop.parent;
            arm.localPosition = new Vector3(1.1f, Mathf.Lerp(arm.localPosition.y, top, ease), 0);
            brushTop.localRotation = Quaternion.Euler(0, brushSpin, 0);
            if (on) brushSpin = Mathf.Repeat(brushSpin + dt * 620f, 360f);
            VanMud.Brushes(pass, gantry.position, bay.forward);
            if (on) Suds(dt, pass, over, arm.localPosition.y);
            if (wasWashing && !on) WashedNow();
            wasWashing = on;
        }

        void Suds(float dt, int pass, bool over, float topY)
        {
            sudsT -= dt;
            scrubT -= dt;
            if (PlayerController.Cam == null || (PlayerController.Cam.transform.position - bay.position).sqrMagnitude > 60f * 60f) return;
            if (sudsT <= 0)
            {
                sudsT = 0.045f;
                float u = Random.value;
                Vector3 p, n;
                if (u < 0.55f)
                {
                    float s = Random.value < 0.5f ? -1f : 1f;
                    p = new Vector3(s * 1.12f, Random.Range(0.4f, 2.2f), Random.Range(-0.3f, 0.3f));
                    n = new Vector3(s, 0.4f, 0);
                }
                else
                {
                    p = new Vector3(Random.Range(-1f, 1f), topY - 0.4f, Random.Range(-0.3f, 0.3f));
                    n = Vector3.up;
                }
                p = gantry.TransformPoint(p);
                n = bay.TransformDirection(n);
                if (pass == 1) { Fx.Foam(p, n, over ? 5 : 2); if (Random.value < 0.35f) Fx.Bubbles(p, 3); }
                else Fx.Splash(p, n, over ? 6 : 3);
            }
            if (scrubT <= 0)
            {
                scrubT = pass == 1 ? 0.26f : 0.34f;
                Sfx.At(pass == 1 ? (Random.value < 0.3f ? SfxId.Squeak : SfxId.Bubble) : SfxId.Splash, gantry.position + Vector3.up, 0.35f,
                    0.8f + Random.value * 0.5f);
            }
            ScrubMe();
        }

        /// <summary>Standing in the bay on foot: the brushes don't mind.</summary>
        void ScrubMe()
        {
            var me = PlayerController.I;
            if (me == null || VanDrive.Seated || Time.time - rinsedT < 0.8f) return;
            var l = gantry.InverseTransformPoint(me.transform.position);
            if (Mathf.Abs(l.x) > 2.3f || Mathf.Abs(l.z) > 0.9f || l.y > 2.5f || l.y < -0.5f) return;
            rinsedT = Time.time;
            me.Knock(bay.TransformDirection(new Vector3(l.x >= 0 ? 2f : -2f, 2.5f, l.z >= 0 ? 5f : -5f)));
            Fx.Foam(me.transform.position + Vector3.up * 1.4f, Vector3.up, 14);
            Fx.Bubbles(me.transform.position + Vector3.up * 1.5f, 10);
            Sfx.At(SfxId.Squeak, me.transform.position + Vector3.up, 0.6f, 1.4f);
            HUD.Toast("Behind the ears, too!", ToastKind.Info);
        }

        /// <summary>The brushes are home: she shines.</summary>
        void WashedNow()
        {
            var van = VanDrive.I;
            if (van == null || PlayerController.I == null) return;
            for (int i = 0; i < 9; i++)
            {
                var p = van.Pos + Quaternion.Euler(0, van.Yaw, 0) * new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(0.7f, 2.4f),
                    Random.Range(-2.3f, 2.6f));
                Fx.Sparkle(p, 3);
            }
            Sfx.At(SfxId.Sparkle, van.Pos + Vector3.up, 0.8f, 1f);
            if (VanDrive.Seated || (PlayerController.I.transform.position - van.Pos).sqrMagnitude < 20f * 20f)
                HUD.Toast("Squeaky clean! Clients tip a clean van.", ToastKind.Good);
        }

        /// <summary>Tyres on a wet road throw up water.</summary>
        void WheelSpray(float dt)
        {
            sprayRoadT -= dt;
            var van = VanDrive.I;
            if (van == null || sprayRoadT > 0 || DayTime.Rain < 0.25f || Mathf.Abs(van.Speed) < 5f) return;
            sprayRoadT = 0.07f;
            var q = Quaternion.Euler(0, van.Yaw, 0);
            float s = Random.value < 0.5f ? -1f : 1f;
            Fx.Splash(van.Pos + q * new Vector3(s * 0.95f, 0.12f, -1.7f), q * new Vector3(s * 0.5f, 0.8f, -Mathf.Sign(van.Speed)), 3);
        }
    }
}
