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
        float bornT;
        // the crust's lump as modelled on a flat pane, and the surfaces around it that it grows on to
        Vector3[] flatV, flatN, wrapV, wrapN;
        Mesh wrapMesh;
        float wrapS = -1f;
        struct Side { public Vector3 p, n; } // in this object's own frame
        readonly System.Collections.Generic.List<Side> sides = new System.Collections.Generic.List<Side>();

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
            v.bornT = Time.time;
            v.g = g;
            v.size = g.size;
            v.shownSize = g.size;
            var mesh = g.kind == World.Snail ? SnailMesh(rnd) : CrustMesh(rnd);
            var m = Mats.MakeObj("Mesh", mesh, Mats.Vertex, go.transform, true);
            v.body = m.transform;
            if (g.kind == World.Crust)
            {
                v.wrapMesh = mesh;
                v.flatV = mesh.vertices;
                v.flatN = mesh.normals;
                v.wrapV = new Vector3[v.flatV.Length];
                v.wrapN = new Vector3[v.flatV.Length];
            }
            v.spawnK = animate ? 0f : 1f;
            v.SetAxes(n);
            v.crawlA = (float)rnd.NextDouble() * 6.28f;
            v.crawlSpeed = (rnd.NextDouble() < 0.5 ? -1f : 1f) * (0.08f + (float)rnd.NextDouble() * 0.08f);
            v.Apply();
            return v;
        }

        void SetAxes(Vector3 n)
        {
            tangent = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            bitangent = Vector3.Cross(n, tangent);
            traced = false;
        }

        // ------------------------------------------------------------------ the crawl: a small loop traced on the real surface
        const int Loop = 14;
        readonly Vector3[] loopP = new Vector3[Loop], loopN = new Vector3[Loop]; // tank-local, relative to g.pos
        bool traced;
        float loopR;
        Vector3 fallTo, fallNrm;
        bool falling;

        /// <summary>Finds the loop a snail crawls along: on a flat pane a circle, on a rock it follows the bumps, and where there is
        /// no room for one it stays put.</summary>
        void Trace()
        {
            traced = true;
            var par = transform.parent;
            var w = World.I;
            var n = g.nrm.sqrMagnitude > 0.01f ? g.nrm.normalized : Vector3.up;
            for (int i = 0; i < Loop; i++) { loopP[i] = Vector3.zero; loopN[i] = n; }
            loopR = 0;
            if (par == null || w == null || !w.tanks.TryGetValue(g.tank, out var t) || t.v == null) return;
            float k = t.v.K;
            foreach (var r in new[] { 0.022f, 0.012f })
            {
                bool ok = true;
                for (int i = 0; i < Loop && ok; i++)
                {
                    float a = i / (float)Loop * Mathf.PI * 2f;
                    var o = g.pos + (tangent * Mathf.Cos(a) + bitangent * Mathf.Sin(a)) * r + n * 0.018f;
                    ok = w.TankRay(t, par.TransformPoint(o), -par.TransformDirection(n), 0.034f * k, out var p, out var pn);
                    if (!ok) break;
                    loopP[i] = par.InverseTransformPoint(p) - g.pos;
                    loopN[i] = par.InverseTransformDirection(pn).normalized;
                    ok = Vector3.Dot(loopN[i], n) > 0.35f && (i == 0 || (loopP[i] - loopP[i - 1]).magnitude < r * 0.9f);
                }
                if (ok && (loopP[0] - loopP[Loop - 1]).magnitude < r * 0.9f) { loopR = r; return; }
            }
            for (int i = 0; i < Loop; i++) { loopP[i] = Vector3.zero; loopN[i] = n; }
        }

        /// <summary>It lost its hold: tumbles down to the spot the server found for it.</summary>
        public void MoveTo(Vector3 pos, Vector3 nrm)
        {
            if (removeT >= 0) return;
            fallTo = pos;
            fallNrm = nrm.sqrMagnitude > 0.01f ? nrm.normalized : Vector3.up;
            falling = true;
            fallVel = Vector3.zero;
            var c = Centre;
            Fx.Scale = 0.3f;
            Fx.Bubbles(c, 3);
            Fx.Scale = 1f;
        }

        /// <summary>Centre for aiming (world).</summary>
        public Vector3 Centre =>
            body != null
                ? body.position
                    + transform.up * (g.kind == World.Snail ? 0.012f : 0.01f * shownSize) * Mathf.Max(1f, transform.lossyScale.x)
                : transform.position;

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
            Fx.Scale = 0.25f;
            Fx.Dust(c, transform.up, new Color(0.92f, 0.9f, 0.82f), 5);
            Fx.Scale = 1f;
            Sfx.At(SfxId.Clack, c, 0.5f, Random.Range(1.5f, 1.9f));
            if (chunk && g.kind == World.Crust)
            {
                int n = Random.Range(1, 3);
                for (int i = 0; i < n; i++)
                    CrustChunk.Spawn(c + Random.insideUnitSphere * 0.006f, transform.up,
                        (0.005f + Random.value * 0.006f) * (0.7f + shownSize * 0.5f));
            }
        }

        public void Remove()
        {
            if (removeT >= 0) return;
            removeT = 0;
            var c = Centre;
            transform.SetParent(transform.parent != null ? transform.parent.parent : null, true);
            if (g.kind == World.Snail)
            {
                fallVel = transform.up * 0.25f + Random.insideUnitSphere * 0.05f;
                spin = Random.insideUnitSphere * 360f;
                Sfx.At(SfxId.Pop, c, 0.7f, 1.9f);
                Fx.Scale = 0.3f;
                Fx.Bubbles(c, 6);
                Fx.Scale = 1f;
            }
            else
            {
                Fx.Scale = 0.3f;
                Fx.Dust(c, transform.up, new Color(0.92f, 0.9f, 0.82f), 12);
                Fx.Sparkle(c, 4);
                Fx.Scale = 1f;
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
                    fallVel += Vector3.down * 0.35f * dt;
                    fallVel *= 1f - 1.5f * dt;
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
            chipK = Mathf.MoveTowards(chipK, 0, dt * 2.4f);
            shownDmg = Mathf.Lerp(shownDmg, dmg, 1 - Mathf.Exp(-14f * dt));
            if (falling)
            {
                // sinks to the new spot, turning over on the way
                fallVel.y = Mathf.Min(0.5f, fallVel.y + 0.6f * dt);
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, fallTo, fallVel.y * dt);
                transform.localRotation = Quaternion.Slerp(transform.localRotation,
                    Quaternion.FromToRotation(transform.localRotation * Vector3.up, fallNrm) * transform.localRotation,
                    1 - Mathf.Exp(-6f * dt));
                if ((transform.localPosition - fallTo).sqrMagnitude < 1e-7f)
                {
                    falling = false;
                    SetAxes(fallNrm);
                    transform.localRotation =
                        Quaternion.FromToRotation(transform.localRotation * Vector3.up, fallNrm) * transform.localRotation;
                    Fx.Scale = 0.3f;
                    Fx.Dust(transform.position, transform.up, new Color(0.8f, 0.75f, 0.6f), 4);
                    Fx.Scale = 1f;
                }
            }
            else if (g.kind == World.Snail && pull <= 0.01f)
            {
                // crawl in a slow loop around the spot it was found at, facing where it goes
                if (!traced) Trace();
                crawlA = Mathf.Repeat(crawlA + crawlSpeed * dt, Mathf.PI * 2f);
                float u = crawlA / (Mathf.PI * 2f) * Loop;
                int i0 = (int)u % Loop, i1 = (i0 + 1) % Loop;
                float fr = u - (int)u;
                var off = Vector3.Lerp(loopP[i0], loopP[i1], fr);
                var nn = Vector3.Slerp(loopN[i0], loopN[i1], fr).normalized;
                var dir = loopR > 0 ? (loopP[i1] - loopP[i0]) * Mathf.Sign(crawlSpeed)
                    : -tangent * Mathf.Sin(crawlA) + bitangent * Mathf.Cos(crawlA);
                dir = Vector3.ProjectOnPlane(dir, nn);
                var inv = Quaternion.Inverse(transform.localRotation); // (tank-local → this object's frame)
                body.localPosition = inv * off;
                if (dir.sqrMagnitude > 1e-12f)
                    body.localRotation = Quaternion.Slerp(body.localRotation, inv * Quaternion.LookRotation(dir.normalized, nn),
                        1 - Mathf.Exp(-5f * dt));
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
            float jolt = 1f + chipK * 0.24f * Mathf.Cos((1f - chipK) * 21f);
            if (g.kind == World.Crust)
            {
                if (!traced && !falling && World.I != null && Time.time > bornT + 0.15f) FindSides();
                body.localScale = Vector3.one;
                Wrap(Mathf.Max(0.02f, s * jolt * k));
                return;
            }
            body.localScale =
                new Vector3((s * jolt + j.x) / Mathf.Sqrt(stretch), s * stretch * jolt, (s * jolt + j.z) / Mathf.Sqrt(stretch)) * k;
        }

        void OnDestroy() { if (wrapMesh != null) Destroy(wrapMesh); }

        public int SideCount => sides.Count;

        /// <summary>What the crust sits next to: the panes, the bed and the rocks within its reach (into a corner), and edges it
        /// could grow over. Feelers go out in eight directions just above the surface.</summary>
        void FindSides()
        {
            traced = true;
            sides.Clear();
            wrapS = -1f;
            var par = transform.parent;
            var w = World.I;
            if (par == null || w == null || !w.tanks.TryGetValue(g.tank, out var t) || t.v == null) return;
            float K = t.v.K;
            const float reach = 0.062f, up = 0.009f;
            void Add(Vector3 wp, Vector3 wn)
            {
                var s = new Side { p = transform.InverseTransformPoint(wp), n = transform.InverseTransformDirection(wn).normalized };
                if (s.n.y > 0.8f || s.n.y < -0.5f || sides.Count >= 4) return; // (bumps of the surface it sits on)
                foreach (var o in sides) if (Vector3.Dot(o.n, s.n) > 0.8f) return;
                sides.Add(s);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + 0.2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var o = transform.TransformPoint(new Vector3(0, up, 0));
                var wd = transform.TransformDirection(d);
                if (w.TankRay(t, o, wd, reach * K, out var p, out var n))
                {
                    // the gravel's pebbles point every which way: the bed as a whole is level
                    if (par.InverseTransformDirection(n).y > 0.35f) n = par.up;
                    if (Vector3.Dot(n, wd) < 0) Add(p, n);
                }
                else if (!w.TankRay(t, transform.TransformPoint(d * 0.034f + new Vector3(0, up, 0)), -transform.up, 0.03f * K, out _, out _)
                    && w.TankRay(t, transform.TransformPoint(d * 0.034f - new Vector3(0, up, 0)), -wd, 0.034f * K, out p, out n)
                    && Vector3.Dot(n, wd) > 0.5f)
                    Add(p, n); // nothing below: over the edge
            }
        }

        /// <summary>Bends the lump along the surfaces around it: a vertex walks from the middle outwards on the pane, and where the
        /// next pane (or an edge) comes, it walks on along that one. Nothing sticks through the glass.</summary>
        void Wrap(float s)
        {
            if (wrapMesh == null || Mathf.Abs(s - wrapS) < 0.002f) return;
            wrapS = s;
            for (int i = 0; i < flatV.Length; i++)
            {
                var v = flatV[i] * s;
                var n = flatN[i];
                var to = new Vector3(v.x, 0, v.z);
                float left = to.magnitude, h = Mathf.Max(0.0004f, v.y);
                var pos = Vector3.zero;
                var dir = left > 1e-6f ? to / left : Vector3.right;
                var up = Vector3.up;
                int skip = -1;
                for (int fold = 0; fold < 3 && left > 1e-6f; fold++)
                {
                    int hit = -1;
                    float best = left;
                    for (int k = 0; k < sides.Count; k++)
                    {
                        if (k == skip) continue;
                        float dn = Vector3.Dot(dir, sides[k].n);
                        if (Mathf.Abs(dn) < 0.05f) continue;
                        float at = Vector3.Dot(sides[k].p - pos, sides[k].n) / dn;
                        if (at >= -1e-5f && at < best) { best = Mathf.Max(0, at); hit = k; }
                    }
                    pos += dir * best;
                    left -= best;
                    if (hit < 0) break;
                    var q = Quaternion.FromToRotation(up, sides[hit].n);
                    dir = q * dir;
                    up = sides[hit].n;
                    n = q * n;
                    skip = hit;
                }
                wrapV[i] = pos + up * h;
                wrapN[i] = n;
            }
            wrapMesh.SetVertices(wrapV);
            wrapMesh.SetNormals(wrapN);
            wrapMesh.RecalculateBounds();
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t) * (1f - 2.2f * t * (1f - t));
        }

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
                mb.Tube(new System.Collections.Generic.List<Vector3> { a, Vector3.Lerp(a, b, 0.5f) + new Vector3(0, 0.001f, 0), b },
                    new[] { 0.0014f, 0.0011f, 0.0009f }, 5, skin);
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
                mb.Sphere(c, new Vector3(rr * (0.9f + (float)r.NextDouble() * 0.5f), rr * (0.45f + (float)r.NextDouble() * 0.35f),
                    rr * (0.9f + (float)r.NextDouble() * 0.5f)), cols[r.Next(cols.Length)], 5, 8);
            }
            // a few little crystals poking out
            int k = 2 + r.Next(0, 4);
            for (int i = 0; i < k; i++)
            {
                float a = (float)r.NextDouble() * 6.28f, d = (float)r.NextDouble() * 0.015f;
                mb.Push(new Vector3(Mathf.Cos(a) * d, 0.004f, Mathf.Sin(a) * d),
                    Quaternion.Euler((float)r.NextDouble() * 50f - 25f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 50f - 25f));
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
        Vector3 vel, spin;
        float t;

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
