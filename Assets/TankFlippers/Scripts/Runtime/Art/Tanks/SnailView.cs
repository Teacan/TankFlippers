using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // a snail somebody has got hold of: it leans and stretches after the hand, its foot comes loose bit by bit with strings of slime in
    // between,
    // its eyes pop, and when it lets go it is flung through the tank
    public partial class GrowthView
    {
        Quaternion bodyRot = Quaternion.identity;
        Vector3 tugWant, tugNow, tugVel; // which way it is pulled, in this object's own frame, 0..1 long
        float tugT = -9f, looseWant, looseNow, scare;
        Vector3 fling;
        float flingT = -9f;
        Vector3? suckInto;
        MeshFilter slime;
        Mesh slimeMesh;
        MB slimeMb;
        readonly Transform[] eyes = new Transform[2];
        Transform mouth;

        /// <summary>Somebody has it by the shell this frame. `dir` = which way they pull (world, 0..1 long), `loose` = how much of its
        /// foot is
        /// off already.</summary>
        public void Tug(Vector3 dir, float loose)
        {
            tugWant = Vector3.zero;
            if (dir.sqrMagnitude > 1e-6f) tugWant = transform.InverseTransformDirection(dir.normalized) * Mathf.Min(1f, dir.magnitude);
            looseWant = Mathf.Max(looseWant, loose);
            tugT = Time.time;
        }

        /// <summary>A part of its foot came off: a jolt and drops of slime.</summary>
        public void Peel()
        {
            chipK = 0.7f;
            scare = 1f;
            var c = Centre;
            Fx.Scale = 0.22f;
            Fx.Drip(c, new Color(0.8f, 0.9f, 0.62f, 0.9f), 5);
            Fx.Bubbles(c, 3);
            Fx.Scale = 1f;
        }

        /// <summary>Which way it flies when it comes off. `into` = it is sucked in there.</summary>
        public void Fling(Vector3 dir, Vector3? into = null)
        {
            fling = dir;
            flingT = Time.time;
            suckInto = into;
        }

        void SnailTug(float dt)
        {
            bool held = Time.time - tugT < 0.12f;
            if (!held)
            {
                tugWant = Vector3.zero;
                RemoteTug();
            }
            // a spring with little damping: let go of it and it wobbles like jelly
            tugVel += ((tugWant - tugNow) * 420f - tugVel * (held ? 26f : 9f)) * Mathf.Min(dt, 0.03f);
            tugNow += tugVel * Mathf.Min(dt, 0.03f);
            looseNow = Mathf.Lerp(looseNow, looseWant, 1 - Mathf.Exp(-12f * dt));
            scare = Mathf.MoveTowards(scare, held ? 0.65f : 0f, dt * 1.2f);
            Eyes(dt);
        }

        /// <summary>Another player has hold of it: only where they aim is sent, the to and fro is made up.</summary>
        void RemoteTug()
        {
            if (NetPlayer.All.Count < 2 || World.I == null) return;
            foreach (var p in NetPlayer.All)
            {
                if (p == null || p.IsOwner || !p.usingTool || World.I.TinyState(p.OwnerClientId) != World.TinyTank) continue;
                if ((p.AimPoint - Centre).sqrMagnitude > 0.0006f * Mathf.Max(1f, transform.lossyScale.x)) continue;
                var to = (p.EyePos - Centre).normalized;
                var rock = Vector3.Cross(transform.up, to).normalized * Mathf.Sin(Time.time * 11f) + to * 0.4f;
                tugWant = transform.InverseTransformDirection(rock.normalized) * 0.9f;
                looseWant = Mathf.Min(0.7f, looseWant + Time.deltaTime * 0.25f);
                return;
            }
        }

        /// <summary>The pose of a snail that is pulled at: the shell goes with the hand, the foot stays where it sticks.</summary>
        void SnailPose(float s, float k)
        {
            float m = Mathf.Min(1.2f, tugNow.magnitude);
            var side = new Vector3(tugNow.x, 0, tugNow.z);
            float up = Mathf.Max(0, tugNow.y);
            var lean = Quaternion.identity;
            if (side.sqrMagnitude > 1e-8f)
                lean = Quaternion.AngleAxis(Mathf.Min(1f, side.magnitude) * (20f + 34f * looseNow),
                    Vector3.Cross(Vector3.up, side).normalized);
            body.localRotation = lean * bodyRot;
            float stretch = 1f + Mathf.Max(pull * 0.6f, m * (0.3f + 0.75f * looseNow)) + looseNow * 0.12f;
            float shake = m > 0.75f ? (m - 0.75f) * 0.2f : 0;
            var j = Random.insideUnitSphere * (0.08f * pull + shake);
            float jolt = 1f + chipK * 0.24f * Mathf.Cos((1f - chipK) * 21f);
            body.localScale = new Vector3((s * jolt + j.x) / Mathf.Sqrt(stretch), s * stretch * jolt,
                (s * jolt + j.z) / Mathf.Sqrt(stretch)) * k;
            tugLift = side * (0.007f * looseNow) + Vector3.up * (0.005f * looseNow * (0.4f + up));
            Slime();
        }

        Vector3 tugLift, crawlAt;

        // ------------------------------------------------------------------ slime
        const int Strings = 7;

        /// <summary>Strings between what it sat on and the parts of its foot that are off already.</summary>
        void Slime()
        {
            bool on = looseNow > 0.03f && (Time.time - tugT < 0.5f || tugNow.sqrMagnitude > 0.003f);
            if (!on)
            {
                if (slime != null && slime.gameObject.activeSelf) slime.gameObject.SetActive(false);
                return;
            }
            if (slime == null)
            {
                slimeMb = new MB { keepFlush = true };
                slimeMesh = new Mesh { name = "slime" };
                slimeMesh.MarkDynamic();
                slime = Mats.MakeObj("Slime", slimeMesh, Mats.Clear, transform, false).GetComponent<MeshFilter>();
            }
            slime.gameObject.SetActive(true);
            slimeMb.Clear();
            var wet = new Color32(214, 236, 176, 205);
            var path = new List<Vector3>(5);
            var rad = new float[5];
            var under = new Vector3(tugNow.x, 0, tugNow.z);
            for (int i = 0; i < Strings; i++)
            {
                // (the side you pull away from lets go first)
                float a = i * Mathf.PI * 2f / Strings + 0.4f;
                var foot = new Vector3(Mathf.Cos(a) * 0.0068f, 0.0022f, Mathf.Sin(a) * 0.0165f + 0.002f);
                var from = crawlAt + bodyRot * new Vector3(foot.x * 1.15f, 0.0003f, foot.z * 1.08f);
                var to = body.localPosition + body.localRotation * Vector3.Scale(foot, body.localScale);
                float off = (to - from).magnitude;
                if (off < 0.0022f) continue;
                float thin = Mathf.Clamp(0.0012f - off * 0.028f, 0.00035f, 0.0011f);
                path.Clear();
                for (int p = 0; p < 5; p++)
                {
                    float f = p / 4f, belly = Mathf.Sin(f * Mathf.PI);
                    path.Add(Vector3.Lerp(from, to, f) - under.normalized * (belly * off * 0.12f));
                    rad[p] = Mathf.Lerp(thin * 2.1f, thin, belly);
                }
                slimeMb.Tube(path, rad, 5, wet, false);
            }
            slimeMb.Fill(slimeMesh);
        }

        // ------------------------------------------------------------------ the face
        /// <summary>Eyes on stalks that follow whoever comes near, and grow with the horror of it. Only made for a diver in the same
        /// tank.</summary>
        void Eyes(float dt)
        {
            var cam = PlayerController.Cam;
            if (eyes[0] == null)
            {
                if (cam == null || World.I == null) return;
                var me = World.I.TinyOf(NetBoot.LocalId);
                if (me == null || me.state != World.TinyTank || me.tank != g.tank) return;
                for (int i = 0; i < 2; i++)
                {
                    eyes[i] = Mats.MakeObj("Eye", EyeMesh, Mats.Vertex, body, false).transform;
                    eyes[i].localPosition = new Vector3(i == 0 ? -0.0062f : 0.0062f, 0.0192f, 0.0262f);
                }
                mouth = Mats.MakeObj("Mouth", MouthMesh, Mats.Vertex, body, false).transform;
                mouth.localPosition = new Vector3(0, 0.0066f, 0.0222f);
            }
            if (cam == null) return;
            var to = body.InverseTransformPoint(cam.transform.position) - new Vector3(0, 0.019f, 0.026f);
            var look = to.magnitude < 0.4f ? Quaternion.LookRotation(to.normalized, Vector3.up) : Quaternion.identity;
            float big = 1f + scare * 0.95f + Mathf.Sin(Time.time * 31f) * 0.05f * scare;
            for (int i = 0; i < 2; i++)
            {
                eyes[i].localRotation = Quaternion.Slerp(eyes[i].localRotation, look, 1 - Mathf.Exp(-9f * dt));
                // (the body is stretched, an eye stays round)
                var bs = body.localScale;
                eyes[i].localScale = new Vector3(big / Mathf.Max(0.2f, bs.x), big / Mathf.Max(0.2f, bs.y), big / Mathf.Max(0.2f, bs.z));
            }
            mouth.localScale = Vector3.one * Mathf.Max(0.001f, scare);
        }

        static Mesh eyeMesh, mouthMesh;

        static Mesh EyeMesh
        {
            get
            {
                if (eyeMesh != null) return eyeMesh;
                var mb = new MB { keepFlush = true };
                mb.Sphere(Vector3.zero, 0.0027f, H("fbfaf2"), 8, 12);
                mb.Sphere(new Vector3(0, 0, 0.0019f), new Vector3(0.0014f, 0.0014f, 0.0015f), H("17171d"), 8, 14);
                mb.Sphere(new Vector3(0.0005f, 0.0006f, 0.0032f), 0.0004f, H("ffffff"), 4, 6);
                return eyeMesh = mb.ToMesh("snail_eye");
            }
        }

        static Mesh MouthMesh
        {
            get
            {
                if (mouthMesh != null) return mouthMesh;
                var mb = new MB { keepFlush = true };
                mb.Sphere(Vector3.zero, new Vector3(0.0019f, 0.0025f, 0.001f), H("4a1a1e"), 6, 10);
                mb.Sphere(new Vector3(0, -0.0012f, 0.0004f), new Vector3(0.0012f, 0.0008f, 0.0008f), H("e07a80"), 5, 8);
                return mouthMesh = mb.ToMesh("snail_mouth");
            }
        }

        // ------------------------------------------------------------------ off it comes
        TankView home;

        void PopOff(Vector3 c)
        {
            float K = Mathf.Max(1f, transform.lossyScale.x);
            bool tugged = Time.time - flingT < 1.2f;
            var dir = tugged && fling.sqrMagnitude > 1e-4f ? (fling.normalized + transform.up * 0.5f).normalized : transform.up;
            fallVel = dir * (tugged ? 0.62f : 0.25f) * K + Random.insideUnitSphere * 0.05f * K;
            spin = Random.insideUnitSphere * (tugged ? 760f : 360f);
            if (slime != null) slime.gameObject.SetActive(false);
            SlimeSpot.Leave(home, transform.localPosition + transform.localRotation * crawlAt, transform.localRotation * bodyRot);
            scare = 1f;
            Sfx.At(SfxId.Pop, c, 0.8f, 1.5f);
            Sfx.At(SfxId.Squeak, c, 0.4f, 1.9f);
            Fx.Scale = 0.3f * K;
            Fx.Bubbles(c, tugged ? 12 : 6);
            Fx.Drip(c, new Color(0.8f, 0.9f, 0.62f, 0.9f), tugged ? 9 : 3);
            Fx.Scale = 1f;
        }

        /// <summary>In free flight: it bounces off the glass and the floor, trailing bubbles, and is gone when it comes to rest.</summary>
        void Fly(float dt)
        {
            float K = Mathf.Max(1f, transform.lossyScale.x);
            if (suckInto.HasValue)
            {
                // into the nozzle, long and thin
                transform.position = Vector3.MoveTowards(transform.position, suckInto.Value, dt * 0.5f * K);
                float k = Mathf.Clamp01(1f - removeT / 0.22f);
                transform.localScale = new Vector3(k * 0.7f, 0.4f + k, k * 0.7f) * k;
                if (removeT > 0.22f) Destroy(gameObject);
                return;
            }
            fallVel += Vector3.down * (0.3f * K * dt);
            fallVel *= 1f - Mathf.Clamp01(1.3f * dt);
            var p = transform.position + fallVel * dt;
            if (home != null)
            {
                var l = home.WorldToLocal(p);
                var v = home.transform.InverseTransformDirection(fallVel);
                float hx = home.spec.size.x * 0.5f - 0.016f, hz = home.spec.size.z * 0.5f - 0.016f, y = home.BedY(l.x, l.z) + 0.012f;
                bool hit = false;
                if (Mathf.Abs(l.x) > hx) { l.x = Mathf.Sign(l.x) * hx; hit = v.x * l.x > 0; v.x *= hit ? -0.65f : 1f; }
                if (Mathf.Abs(l.z) > hz) { l.z = Mathf.Sign(l.z) * hz; hit |= v.z * l.z > 0; v.z *= v.z * l.z > 0 ? -0.65f : 1f; }
                if (l.y < y) { l.y = y; hit |= v.y < -0.03f; v.y = Mathf.Abs(v.y) * 0.5f; spin *= 0.6f; }
                if (hit)
                {
                    p = home.LocalToWorld(l);
                    fallVel = home.transform.TransformDirection(v);
                    if (fallVel.magnitude > 0.05f * K) Sfx.At(SfxId.Clack, p, 0.3f, Random.Range(1.6f, 2f));
                }
                p = home.LocalToWorld(l);
            }
            transform.position = p;
            transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
            if (Random.value < dt * 14f)
            {
                Fx.Scale = 0.18f * K;
                Fx.Bubbles(p, 1);
                Fx.Scale = 1f;
            }
            float left = Mathf.Clamp01((2.6f - removeT) * 3f);
            transform.localScale = Vector3.one * left;
            if (removeT < 2.6f) return;
            Fx.Scale = 0.3f * K;
            Fx.Bubbles(p, 7);
            Fx.Scale = 1f;
            Destroy(gameObject);
        }
    }

    /// <summary>What a snail leaves behind: a wet print of its foot that dries up.</summary>
    public class SlimeSpot : MonoBehaviour
    {
        static Mesh mesh;
        float t;

        public static void Leave(TankView v, Vector3 at, Quaternion rot)
        {
            if (v == null) return;
            if (mesh == null)
            {
                var mb = new MB { keepFlush = true };
                var c = new Color32(210, 232, 170, 130);
                var rnd = new System.Random(5);
                mb.Sphere(new Vector3(0, 0, 0.001f), new Vector3(0.0085f, 0.0007f, 0.0175f), c, 5, 16);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 0.9f;
                    mb.Sphere(new Vector3(Mathf.Cos(a) * 0.012f, 0, Mathf.Sin(a) * 0.02f), new Vector3(1f, 0.35f, 1f)
                        * (0.0012f + (float)rnd.NextDouble() * 0.0012f), c, 4, 8);
                }
                mesh = mb.ToMesh("slime_spot");
            }
            var go = Mats.MakeObj("SlimeSpot", mesh, Mats.Clear, v.transform, false);
            go.transform.localPosition = at;
            go.transform.localRotation = rot;
            go.AddComponent<SlimeSpot>();
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t < 0.12f ? 0.6f + t / 0.12f * 0.55f : t < 0.25f ? 1.15f - (t - 0.12f) : 1f;
            k *= 1f - Mathf.Clamp01((t - 3.5f) / 1.5f);
            transform.localScale = new Vector3(k, 1f, k);
            if (t > 5f) Destroy(gameObject);
        }
    }
}
