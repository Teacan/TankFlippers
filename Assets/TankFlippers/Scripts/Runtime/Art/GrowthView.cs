using UnityEngine;

namespace TF
{
    /// <summary>A snail or a lump of lime crust inside a tank. Snails crawl around their spot; crust just sits there
    /// and grows. Only a shrunk diver gets them off (pull / chip).</summary>
    public class GrowthView : MonoBehaviour
    {
        public GrowthRt g;
        Transform body;
        float spawnK, removeT = -1, pull, chipK, size, shownSize, dmg, shownDmg;
        float crawlA, crawlSpeed;
        Vector3 tangent, bitangent;
        Vector3 fallVel, spin;
        byte removeHow;

        static Color32 H(string h) => Mats.C32(h);

        public static GrowthView Create(GrowthRt g, TankView tv, bool animate)
        {
            var go = new GameObject((g.kind == World.Snail ? "Snail_" : "Crust_") + g.id);
            go.transform.SetParent(tv.transform, false);
            var n = g.nrm.sqrMagnitude > 0.01f ? g.nrm.normalized : Vector3.up;
            go.transform.localPosition = g.pos;
            var rnd = new System.Random(g.id * 7919 + g.tank);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
            var v = go.AddComponent<GrowthView>();
            v.g = g; v.size = g.size; v.shownSize = g.size;
            var mesh = g.kind == World.Snail ? SnailMesh(rnd) : CrustMesh(rnd);
            var m = Mats.MakeObj("Mesh", mesh, Mats.Vertex, go.transform, true);
            v.body = m.transform;
            v.spawnK = animate ? 0f : 1f;
            v.tangent = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            v.bitangent = Vector3.Cross(n, v.tangent);
            v.crawlA = (float)rnd.NextDouble() * 6.28f;
            v.crawlSpeed = (rnd.NextDouble() < 0.5 ? -1f : 1f) * (0.08f + (float)rnd.NextDouble() * 0.08f);
            v.Apply();
            return v;
        }

        /// <summary>Centre for aiming (world).</summary>
        public Vector3 Centre => body != null ? body.position + transform.up * (g.kind == World.Snail ? 0.012f : 0.01f * shownSize) * Mathf.Max(1f, transform.lossyScale.x) : transform.position;
        public float Radius => (g.kind == World.Snail ? 0.026f : 0.018f + 0.03f * shownSize) * Mathf.Max(1f, transform.lossyScale.x);

        public void SetSize(float s) { size = s; }

        /// <summary>Someone tugs at it this frame (0..1 how far along).</summary>
        public void Pull(float k) { pull = Mathf.Max(pull, Mathf.Clamp01(k)); }

        /// <summary>A chip knocked off (client prediction: crumbs, a jolt, the lump gets smaller; `chunk` = a piece
        /// of crust flies off and sinks).</summary>
        public void Chip(float amount = 0.5f, bool chunk = false)
        {
            chipK = 1f;
            dmg += amount;
            var c = Centre;
            Fx.Scale = 0.25f; Fx.Dust(c, transform.up, new Color(0.92f, 0.9f, 0.82f), 5); Fx.Scale = 1f;
            Sfx.At(SfxId.Clack, c, 0.5f, Random.Range(1.5f, 1.9f));
            if (chunk && g.kind == World.Crust)
            {
                int n = Random.Range(1, 3);
                for (int i = 0; i < n; i++) CrustChunk.Spawn(c + Random.insideUnitSphere * 0.006f, transform.up, (0.005f + Random.value * 0.006f) * (0.7f + shownSize * 0.5f));
            }
        }

        public void Remove(byte how)
        {
            if (removeT >= 0) return;
            removeT = 0; removeHow = how;
            var c = Centre;
            transform.SetParent(transform.parent != null ? transform.parent.parent : null, true);
            if (g.kind == World.Snail)
            {
                fallVel = transform.up * 0.25f + Random.insideUnitSphere * 0.05f;
                spin = Random.insideUnitSphere * 360f;
                Sfx.At(SfxId.Pop, c, 0.7f, 1.9f);
                Fx.Scale = 0.3f; Fx.Bubbles(c, 6); Fx.Scale = 1f;
            }
            else
            {
                Fx.Scale = 0.3f; Fx.Dust(c, transform.up, new Color(0.92f, 0.9f, 0.82f), 12); Fx.Sparkle(c, 4); Fx.Scale = 1f;
                Sfx.At(SfxId.Gravel, c, 0.7f, 1.6f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (removeT >= 0)
            {
                removeT += dt;
                if (g.kind == World.Snail)
                {
                    // tumbles away and sinks
                    fallVel += Vector3.down * 0.35f * dt; fallVel *= 1f - 1.5f * dt;
                    transform.position += fallVel * dt;
                    transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
                    transform.localScale = Vector3.one * Mathf.Clamp01(1.6f - removeT);
                    if (removeT > 1.6f) Destroy(gameObject);
                }
                else
                {
                    transform.localScale = Vector3.one * Mathf.Max(0, 1f - removeT * 6f);
                    if (removeT > 0.2f) Destroy(gameObject);
                }
                return;
            }
            spawnK = Mathf.MoveTowards(spawnK, 1f, dt * 1.5f);
            shownSize = Mathf.Lerp(shownSize, size, 1 - Mathf.Exp(-3f * dt));
            chipK = Mathf.MoveTowards(chipK, 0, dt * 6f);
            shownDmg = Mathf.Lerp(shownDmg, dmg, 1 - Mathf.Exp(-14f * dt));
            if (g.kind == World.Snail && pull <= 0.01f)
            {
                // crawl in a slow loop around the spot it was found at, facing where it goes
                crawlA += crawlSpeed * dt;
                const float r = 0.022f;
                var off = (tangent * Mathf.Cos(crawlA) + bitangent * Mathf.Sin(crawlA)) * r;
                var dir = (-tangent * Mathf.Sin(crawlA) + bitangent * Mathf.Cos(crawlA)) * Mathf.Sign(crawlSpeed);
                body.localPosition = transform.InverseTransformDirection(transform.parent != null ? transform.parent.TransformDirection(off) : off);
                var dl = transform.InverseTransformDirection(transform.parent != null ? transform.parent.TransformDirection(dir) : dir);
                dl.y = 0;
                if (dl.sqrMagnitude > 1e-6f) body.localRotation = Quaternion.LookRotation(dl.normalized, Vector3.up);
            }
            Apply();
            pull = Mathf.MoveTowards(pull, 0, dt * 2f);
        }

        void Apply()
        {
            float k = Ease(spawnK);
            float s = g.kind == World.Snail ? 1f : 0.45f + 0.75f * shownSize;
            // every chunk hacked off leaves less of the lump (down to a stub before it breaks away)
            if (g.kind == World.Crust) s *= Mathf.Lerp(1f, 0.32f, Mathf.Clamp01(shownDmg / World.GrowthHp(World.Crust, size)));
            // pulled: the snail stretches off the glass and wobbles; crust jolts when chipped
            float stretch = 1f + pull * 0.6f;
            var j = pull > 0.01f ? Random.insideUnitSphere * 0.08f * pull : Vector3.zero;
            float jolt = 1f + chipK * 0.15f;
            body.localScale = new Vector3((s * jolt + j.x) / Mathf.Sqrt(stretch), s * stretch * jolt, (s * jolt + j.z) / Mathf.Sqrt(stretch)) * k;
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t) * (1f - 2.2f * t * (1f - t)); }

        // ------------------------------------------------------------------ art (origin on the surface, +y away from it, +z forward)
        static Mesh SnailMesh(System.Random r)
        {
            var mb = new MB();
            bool pale = r.NextDouble() < 0.5;
            var skin = pale ? H("e8dcc0") : H("6a6258");
            var shellA = r.NextDouble() < 0.33 ? H("c98a3a") : r.NextDouble() < 0.5 ? H("3a2a1c") : H("e8c860");
            var shellB = r.NextDouble() < 0.5 ? H("5a3418") : H("f0e0b0");
            // foot and head
            mb.Sphere(new Vector3(0, 0.004f, 0.002f), new Vector3(0.008f, 0.0045f, 0.019f), skin, 6, 10);
            mb.Sphere(new Vector3(0, 0.007f, 0.017f), 0.0055f, skin, 6, 8);
            // tentacles with eyes
            for (int s = -1; s <= 1; s += 2)
            {
                var a = new Vector3(0.0028f * s, 0.009f, 0.019f);
                var b = new Vector3(0.0062f * s, 0.019f, 0.026f);
                mb.Tube(new System.Collections.Generic.List<Vector3> { a, Vector3.Lerp(a, b, 0.5f) + new Vector3(0, 0.001f, 0), b }, new[] { 0.0014f, 0.0011f, 0.0009f }, 5, skin);
                mb.Sphere(b, 0.0016f, H("1a1a20"), 4, 6);
            }
            // spiral shell: a big whorl and smaller ones winding up to the tip
            var shellC = new Vector3(0, 0.014f, -0.005f);
            mb.Sphere(shellC, new Vector3(0.011f, 0.011f, 0.013f), shellA, 8, 12);
            mb.Push(shellC, Quaternion.Euler(0, 0, 90));
            mb.Torus(Vector3.zero, 0.0105f, 0.0016f, 18, 5, shellB);
            mb.Torus(new Vector3(0, 0.0055f, 0), 0.0072f, 0.0015f, 16, 5, shellB);
            mb.Pop();
            mb.Sphere(shellC + new Vector3(0.008f, 0.002f, 0), new Vector3(0.0065f, 0.0065f, 0.0075f), shellA, 6, 8);
            mb.Sphere(shellC + new Vector3(0.0125f, 0.003f, 0), 0.0035f, shellB, 5, 6);
            return mb.ToMesh("snail");
        }

        static Mesh CrustMesh(System.Random r)
        {
            var mb = new MB();
            Color32[] cols = { H("ece8dc"), H("d4cfbf"), H("bab39c"), H("e6e0c8"), H("a39c86") };
            int n = 5 + r.Next(0, 4);
            for (int i = 0; i < n; i++)
            {
                float a = (float)r.NextDouble() * 6.28f, d = (float)r.NextDouble() * 0.022f;
                var c = new Vector3(Mathf.Cos(a) * d, 0.002f, Mathf.Sin(a) * d);
                float rr = 0.007f + (float)r.NextDouble() * 0.009f * (1f - d / 0.03f);
                mb.Sphere(c, new Vector3(rr * (0.9f + (float)r.NextDouble() * 0.5f), rr * (0.45f + (float)r.NextDouble() * 0.35f), rr * (0.9f + (float)r.NextDouble() * 0.5f)), cols[r.Next(cols.Length)], 5, 8);
            }
            // a few little crystals poking out
            int k = 2 + r.Next(0, 4);
            for (int i = 0; i < k; i++)
            {
                float a = (float)r.NextDouble() * 6.28f, d = (float)r.NextDouble() * 0.015f;
                mb.Push(new Vector3(Mathf.Cos(a) * d, 0.004f, Mathf.Sin(a) * d), Quaternion.Euler((float)r.NextDouble() * 50f - 25f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 50f - 25f));
                mb.Cone(Vector3.zero, 0.006f + (float)r.NextDouble() * 0.006f, 0.0022f, 5, H("f8f6ee"));
                mb.Pop();
            }
            return mb.ToMesh("crust");
        }
    }

    /// <summary>A piece of lime crust hacked off by a tiny diver: flies off the surface, tumbles and sinks, then fades.</summary>
    public class CrustChunk : MonoBehaviour
    {
        static Mesh mesh;
        Vector3 vel, spin; float t;

        public static void Spawn(Vector3 p, Vector3 n, float size)
        {
            if (mesh == null)
            {
                var mb = new MB();
                var rng = new System.Random(77);
                PropArt.Rock(mb, Vector3.zero, new Vector3(1f, 0.7f, 0.85f), Mats.C32("ece6d4"), Mats.C32("c8c0a8"), rng, 0.45f);
                mesh = mb.ToMesh("crust_chunk");
            }
            var go = Mats.MakeObj("CrustChunk", mesh, Mats.Vertex, null, false);
            go.transform.position = p;
            go.transform.rotation = Random.rotation;
            go.transform.localScale = Vector3.one * size;
            var c = go.AddComponent<CrustChunk>();
            c.vel = (n * 0.12f + Random.insideUnitSphere * 0.07f + Vector3.up * 0.03f);
            c.spin = Random.insideUnitSphere * 540f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            // water: a quick burst away from the lump, then a slow tumbling sink
            vel += Vector3.down * 0.12f * dt;
            vel *= 1f - Mathf.Clamp01(3.2f * dt);
            transform.position += vel * dt;
            transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
            spin *= 1f - Mathf.Clamp01(1.5f * dt);
            if (t > 2.2f) transform.localScale *= 1f - Mathf.Clamp01(4f * dt);
            if (t > 3f) Destroy(gameObject);
        }
    }
}
