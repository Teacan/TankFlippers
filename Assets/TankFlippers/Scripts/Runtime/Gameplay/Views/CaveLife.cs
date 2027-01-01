using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Everything that moves in the cave (<see cref="SeaCave"/>): fish on their rounds, jellyfish, people strolling about. It also
    /// decides what is drawn: the rooms lie one behind the other in a ring, so nobody ever sees further than the next one.</summary>
    public sealed class CaveLife : MonoBehaviour
    {
        public const byte Front = 7, Peak = 8;
        /// <summary>Nobody sees further than this inside, and this far from the gate its people and lamps can be seen.</summary>
        const float Far = 50f, Outdoors = 170f;
        public SeaCave cave;

        struct Thing { public Vector3 c; public float r; public Renderer mr; public Light lamp; public GameObject go; public byte zone;
            public bool on; }
        sealed class Group { public float a, b, speed, th; }
        struct Round { public Transform t; public Quaternion turn; public Vector3 c; public float a, b, wave, lag, bank; public Group g;
            public int thing; }
        struct Jelly { public Transform t; public Vector3 c, size; public float ph, rise; public int thing; }
        sealed class Stroll { public Transform t; public CharRig rig; public Vector3[] p; public float s, v, dir, rest, len;
            public int thing; }

        readonly List<Thing> things = new List<Thing>();
        readonly List<Round> rounds = new List<Round>();
        readonly List<Jelly> jellies = new List<Jelly>();
        readonly List<Stroll> strolls = new List<Stroll>();
        readonly List<(AudioSource s, float vol)> sounds = new List<(AudioSource, float)>();
        readonly HashSet<Renderer> own = new HashSet<Renderer>();
        Vector3 last = Vector3.one * 1e6f;
        Color sky, ground;
        bool lit, within;
        (Color sun, float k, Color sky, Color ground, float dim) place;
        Transform placeOf;
        /// <summary>The camera is in the cave.</summary>
        public bool Within => within;
        /// <summary>How many things are drawn now, and how many there are (tests).</summary>
        public int Drawn { get; private set; }
        public int Count => things.Count;

        static readonly (Color sky, Color ground)[] Light =
        {
            (new Color(0.11f, 0.11f, 0.14f), new Color(0.065f, 0.06f, 0.058f)),
                (new Color(0.085f, 0.1f, 0.15f), new Color(0.06f, 0.055f, 0.06f)),
            (new Color(0.09f, 0.09f, 0.19f), new Color(0.05f, 0.04f, 0.1f)), (new Color(0.09f, 0.14f, 0.14f),
                new Color(0.05f, 0.065f, 0.05f)),
            (new Color(0.07f, 0.1f, 0.17f), new Color(0.04f, 0.045f, 0.065f)),
                (new Color(0.08f, 0.13f, 0.2f), new Color(0.045f, 0.06f, 0.085f)),
        };

        /// <summary>Which room a point is in: 0 gate and hall, 1 gallery, 2 dark cave, 3 dome, 4 grotto, 5 tunnel.</summary>
        public static byte Zone(Vector3 p)
        {
            if (p.z < 37f && Mathf.Abs(p.x) < 13.5f) return 0;
            if (p.x > 25f || p.x > 13f && p.z < 42f) return 5;
            if (p.z < 57.5f && p.x < -20f || p.z < 41f && p.x < 0f) return 1;
            if (p.x < -29f && p.z < 84.5f) return 2;
            if (p.z > 81f && p.x < -15f || p.x < -17.5f && p.z > 61f) return 3;
            return 4;
        }

        // ------------------------------------------------------------------ who joins in
        int Join(GameObject go, Vector3 c, float r)
        {
            foreach (var m in go.GetComponentsInChildren<Renderer>(true)) own.Add(m);
            things.Add(new Thing { c = c, r = r, go = go, zone = Zone(c), on = true });
            return things.Count - 1;
        }

        Vector3 Here(Vector3 world) => transform.InverseTransformPoint(world);

        public void Guest(Transform t)
        {
            var c = Here(t.position);
            int k = Join(t.gameObject, c + Vector3.up, 1.2f);
            if (c.z > 0) return;
            var th = things[k];
            th.zone = Front;
            things[k] = th;
        }

        public void Walk(Transform t, CharRig rig, Vector3[] line, float speed, float start)
        {
            float len = 0;
            var c = Vector3.zero;
            for (int i = 0; i < line.Length; i++)
            {
                c += line[i] / line.Length;
                if (i > 0) len += (line[i] - line[i - 1]).magnitude;
            }
            float r = 2f;
            foreach (var p in line) r = Mathf.Max(r, (p - c).magnitude + 2f);
            strolls.Add(new Stroll { t = t, rig = rig, p = line, s = start * len, v = speed, dir = 1f, len = len,
                thing = Join(t.gameObject, c, r) });
        }

        readonly Dictionary<int, Group> groups = new Dictionary<int, Group>();

        /// <summary>Something that swims round `c` (in the frame of `room`), a wide and b deep. Everybody with the same `shoal` stays
        /// together (0 = on its own).</summary>
        public void Swim(Transform t, Transform room, Vector3 c, float a, float b, float wave, float start, float speed, float bank,
            int shoal = 0)
        {
            Group g = null;
            if (shoal != 0) groups.TryGetValue(shoal, out g);
            if (g == null)
            {
                g = new Group { a = a, b = b, speed = speed, th = shoal != 0 ? 0f : start };
                if (shoal != 0) groups[shoal] = g;
                all.Add(g);
            }
            var o = Here(room.TransformPoint(c));
            rounds.Add(new Round { t = t, turn = room.localRotation, c = o, a = a, b = b, wave = wave, lag = shoal != 0 ? start : 0f,
                bank = bank, g = g,
                thing = Join(t.gameObject, o, Mathf.Max(a, b) + 1f) });
            t.SetParent(transform, true);
        }

        readonly List<Group> all = new List<Group>();

        public void Drift(Transform t, float rise, float phase)
        {
            jellies.Add(new Jelly { t = t, c = t.localPosition, size = t.localScale, ph = phase, rise = rise,
                thing = Join(t.gameObject, Here(t.position), 1.5f) });
        }

        public void Sound(AudioSource s, float vol) { if (s != null) sounds.Add((s, vol)); }

        /// <summary>The rock and all that stands still.</summary>
        public void Still(GameObject go, Bounds b, byte zone) =>
            things.Add(new Thing { c = b.center, r = b.extents.magnitude, mr = go.GetComponent<Renderer>(), zone = zone, on = true });

        /// <summary>Everything under the root that nobody has spoken for yet: things and lamps.</summary>
        public IEnumerator Collect(HashSet<GameObject> done)
        {
            var mrs = GetComponentsInChildren<Renderer>(true);
            yield return null;
            int n = 0;
            foreach (var m in mrs)
            {
                if (m == null || own.Contains(m) || done.Contains(m.gameObject)) continue;
                var b = Local(m);
                things.Add(new Thing { c = b.center, r = b.extents.magnitude, mr = m, zone = b.center.z < 0.5f ? Front : Zone(b.center), on = true });
                if (++n % 100 == 0) yield return null;
            }
            foreach (var l in GetComponentsInChildren<UnityEngine.Light>(true))
            {
                var c = Here(l.transform.position);
                things.Add(new Thing { c = c, r = l.range, lamp = l, zone = c.z < 1.5f ? Front : Zone(c), on = true });
            }
            last = Vector3.one * 1e6f;
        }

        /// <summary>Its box in the frame of the cave (which may stand turned round).</summary>
        Bounds Local(Renderer m)
        {
            var b = m.localBounds;
            var t = transform.worldToLocalMatrix * m.transform.localToWorldMatrix;
            Vector3 c = t.MultiplyPoint3x4(b.center), e = b.extents, x = t.MultiplyVector(new Vector3(e.x, 0, 0)),
                y = t.MultiplyVector(new Vector3(0, e.y, 0)), z = t.MultiplyVector(new Vector3(0, 0, e.z));
            return new Bounds(c, 2f * new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)));
        }

        readonly HashSet<GameObject> hidden = new HashSet<GameObject>();

        /// <summary>Takes a thing out of the picture for good, or gives it back (the painted water where a real tank stands now).</summary>
        public void Hide(GameObject go, bool hide)
        {
            if (hide) hidden.Add(go);
            else hidden.Remove(go);
            go.SetActive(!hide);
        }

        public void ShowAll()
        {
            foreach (var go in hidden) if (go != null) go.SetActive(true);
            hidden.Clear();
        }

        // ------------------------------------------------------------------ what is in sight
        void Look(Vector3 eye)
        {
            bool outside = !within, near = outside && eye.sqrMagnitude < Outdoors * Outdoors && eye.z < 24f;
            byte here = Zone(eye);
            Drawn = 0;
            for (int i = 0; i < things.Count; i++)
            {
                var t = things[i];
                bool on;
                if (t.zone == Peak) on = outside;
                // (the rock face is seen from everywhere, its people and lamps only from nearby)
                else if (t.zone == Front) on = outside ? near || t.mr != null && t.r > 4f : here == 0;
                else if (outside) on = near && t.zone == 0 && (t.c - eye).magnitude - t.r < Far + 30f;
                else
                {
                    int d = Mathf.Abs(t.zone - here);
                    // (rock and lamps also two rooms on: through a gap one sees that far)
                    float far = t.go == null && d != 3 ? Far + 32f : d <= 1 || d == 5 ? Far : 0f;
                    on = far > 0 && (t.c - eye).magnitude - t.r < far;
                }
                if (on) Drawn++;
                if (on == t.on) continue;
                t.on = on;
                if (t.mr != null) t.mr.enabled = on;
                if (t.lamp != null) t.lamp.enabled = on;
                if (t.go != null) t.go.SetActive(on);
                things[i] = t;
            }
        }

        void LateUpdate()
        {
            var cam = PlayerController.Cam != null ? PlayerController.Cam : Boot.Cam;
            if (cam == null) return;
            var eye = Here(cam.transform.position);
            bool inside = SeaCave.InRooms(eye);
            if ((eye - last).sqrMagnitude > 1f || inside != within)
            {
                last = eye;
                if (inside != within) Cross(cam, inside);
                Look(eye);
            }
            foreach (var (s, vol) in sounds) if (s != null) s.volume = vol * Options.MasterVol * Options.SfxVol;
            if (!within) return;
            var want = Light[Zone(eye)];
            float k = lit ? 1f - Mathf.Exp(-2.2f * Time.deltaTime) : 1f;
            if (lit && Mathf.Abs(sky.b - want.sky.b) + Mathf.Abs(sky.r - want.sky.r) + Mathf.Abs(sky.g - want.sky.g) < 0.002f) return;
            lit = true;
            sky = Color.Lerp(sky, want.sky, k);
            ground = Color.Lerp(ground, want.ground, k);
            Boot.SetLighting(new Color(0.75f, 0.88f, 1f), 0.05f, Boot.SunEuler, sky, ground);
        }

        /// <summary>Through the arch: in there the light is the cave's own, and nothing of the town is drawn behind the rock. Out here it is
        /// again what the place had (unless that is a different place by now).</summary>
        void Cross(Camera cam, bool inside)
        {
            within = inside;
            var here = World.I != null ? World.I.root : null;
            if (inside)
            {
                place = Boot.Lighting;
                placeOf = here;
                lit = false;
            }
            else if (here == placeOf) Boot.Lighting = place;
            cam.farClipPlane = inside ? 190f : Boot.Far;
        }

        void OnDisable()
        {
            if (!within) return;
            within = false;
            last = Vector3.one * 1e6f;
            var cam = PlayerController.Cam != null ? PlayerController.Cam : Boot.Cam;
            if (cam != null) cam.farClipPlane = Boot.Far;
        }

        void Update()
        {
            // (behind the title screen there is time; in the game it takes a little of every frame until it is done)
            if (!cave.Done) cave.Tick(World.I != null && World.I.synced ? 3f : 9f);
            float dt = Time.deltaTime, now = Time.time;
            foreach (var g in all)
            {
                float s = Mathf.Sin(g.th) * g.a, c = Mathf.Cos(g.th) * g.b;
                g.th += dt * g.speed / Mathf.Max(0.4f, Mathf.Sqrt(s * s + c * c));
            }
            foreach (var r in rounds)
            {
                if (!things[r.thing].on) continue;
                float th = r.g.th + r.lag + (r.lag != 0 ? 0.12f * Mathf.Sin(now * 0.7f + r.lag * 40f) : 0f), way = Mathf.Sign(r.g.speed);
                float s = Mathf.Sin(th), c = Mathf.Cos(th);
                var p = new Vector3(c * r.a, Mathf.Sin(th * 2f + r.lag * 3f) * r.wave, s * r.b);
                var d = new Vector3(-s * r.a, Mathf.Cos(th * 2f + r.lag * 3f) * 2f * r.wave, c * r.b) * way;
                if (d.sqrMagnitude < 1e-6f) continue;
                r.t.localPosition = r.c + r.turn * p;
                r.t.localRotation = r.turn * Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, r.bank * way);
            }
            foreach (var j in jellies)
            {
                if (!things[j.thing].on) continue;
                float beat = Mathf.Sin(now * 1.9f + j.ph * 7f), wide = 1f + 0.07f * beat;
                j.t.localPosition = j.c + new Vector3(Mathf.Sin(now * 0.21f + j.ph) * 0.18f, Mathf.Sin(now * 0.16f + j.ph * 3f) * j.rise
                    + beat * 0.03f,
                    Mathf.Cos(now * 0.18f + j.ph * 2f) * 0.12f);
                j.t.localScale = new Vector3(j.size.x * wide, j.size.y / wide, j.size.z * wide);
            }
            foreach (var w in strolls)
            {
                if (!things[w.thing].on) continue;
                bool go = (w.rest -= dt) <= 0;
                if (go) w.s += w.v * w.dir * dt;
                if (w.s <= 0 && w.dir < 0 || w.s >= w.len && w.dir > 0)
                {
                    w.dir = -w.dir;
                    w.rest = 2.5f + Mathf.Repeat(w.len * 7.3f + now, 3f);
                }
                float at = Mathf.Clamp(w.s, 0, w.len);
                int i = 0;
                while (i + 2 < w.p.Length && at > (w.p[i + 1] - w.p[i]).magnitude) at -= (w.p[i + 1] - w.p[i++]).magnitude;
                var leg = w.p[i + 1] - w.p[i];
                w.t.position = transform.TransformPoint(w.p[i] + leg.normalized * at);
                var look = transform.rotation * Quaternion.LookRotation(leg * w.dir);
                w.t.rotation = go ? Quaternion.Slerp(w.t.rotation, look, 1f - Mathf.Exp(-6f * dt)) : w.t.rotation;
                w.rig.speed = go ? w.v : 0f;
            }
        }
    }
}
