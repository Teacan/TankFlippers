using UnityEngine;

namespace TF
{
    /// <summary>The boombox on the shop counter: [E] = next song. Its speakers pump with the beat, notes float out of it
    /// while it plays, and it hops a little when the bass gets going.</summary>
    public class RadioProp : MonoBehaviour
    {
        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));
        Transform[] cones;
        Transform needle;
        Transform[] notes;
        float[] noteT;
        Vector3[] noteDir;
        int lastBeat;
        Vector3 home;
        Quaternion homeR;

        /// <summary>The case (origin bottom centre, front = +Z), 52 cm wide.</summary>
        public static MB Case()
        {
            var mb = new MB();
            mb.RoundBox(new Vector3(0, 0.15f, 0), new Vector3(0.52f, 0.27f, 0.15f), 0.035f, C("ff5a5f"));
            mb.RoundBox(new Vector3(0, 0.236f, 0.004f), new Vector3(0.47f, 0.062f, 0.152f), 0.02f, C("fff0dc"));     // the dial panel
            mb.RoundBox(new Vector3(0, 0.243f, 0.079f), new Vector3(0.27f, 0.032f, 0.008f), 0.004f, G("ffd98a"));       // lit dial
            for (int i = 0; i < 9; i++)
                mb.Box(new Vector3(-0.11f + i * 0.0275f, 0.25f, 0.0838f), new Vector3(0.0035f, i % 2 == 0 ? 0.014f : 0.009f, 0.001f),
                    C("6a4030"));
            mb.RoundBox(new Vector3(0, 0.118f, 0.074f), new Vector3(0.13f, 0.09f, 0.012f), 0.012f, C("2c3350"));      // tape door
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Push(new Vector3(s * 0.157f, 0.125f, 0.07f), Quaternion.Euler(90, 0, 0));
                mb.Cylinder(Vector3.zero, 0.018f, 0.088f, 0.084f, 28, C("fff0dc"));
                mb.Cylinder(new Vector3(0, 0.018f, 0), 0.001f, 0.074f, 0.074f, 28, C("1e2238"));
                mb.Pop();
                // tape reels
                mb.Push(new Vector3(s * 0.03f, 0.12f, 0.0805f), Quaternion.Euler(90, 0, 0));
                mb.Cylinder(Vector3.zero, 0.003f, 0.017f, 0.017f, 14, C("e8eef8"));
                mb.Pop();
                // knobs
                mb.Push(new Vector3(s * 0.197f, 0.243f, 0.078f), Quaternion.Euler(90, 0, 0));
                mb.Cylinder(Vector3.zero, 0.02f, 0.019f, 0.016f, 16, C("22b8a8"));
                mb.Pop();
                mb.RoundBox(new Vector3(s * 0.19f, 0.012f, 0), new Vector3(0.06f, 0.024f, 0.12f), 0.008f, C("2c3350"));
                mb.RoundBox(new Vector3(s * 0.2f, 0.315f, -0.01f), new Vector3(0.03f, 0.08f, 0.035f), 0.01f, C("2c3350"));
            }
            mb.RoundBox(new Vector3(0, 0.358f, -0.01f), new Vector3(0.43f, 0.034f, 0.04f), 0.015f, C("2c3350"));      // handle
            return mb;
        }

        public static void Attach(GameObject go)
        {
            var r = go.AddComponent<RadioProp>();
            Transform Part(string n, MB mb, Vector3 at, Quaternion q)
            {
                var o = Mats.MakeObj(n, mb.ToMesh(n), Mats.Vertex, go.transform);
                o.transform.localPosition = at;
                o.transform.localRotation = q;
                o.layer = go.layer;
                return o.transform;
            }
            r.cones = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var c = new MB();
                c.Cylinder(Vector3.zero, 0.011f, 0.066f, 0.05f, 24, C("49517a"));
                c.Sphere(new Vector3(0, 0.011f, 0), new Vector3(0.026f, 0.012f, 0.026f), 8, 16, C("ffd040"));
                r.cones[i] = Part("Cone", c, new Vector3((i * 2 - 1) * 0.157f, 0.125f, 0.0895f), Quaternion.Euler(90, 0, 0));
            }
            var nd = new MB();
            nd.Box(Vector3.zero, new Vector3(0.005f, 0.028f, 0.002f), C("e02a3a"));
            r.needle = Part("Needle", nd, new Vector3(0, 0.243f, 0.086f), Quaternion.identity);
            // (antenna: a thin rod from the back corner, a ball on top)
            var an = new MB();
            an.Cylinder(Vector3.zero, 0.3f, 0.0045f, 0.0035f, 8, C("d8dee8"));
            an.Sphere(new Vector3(0, 0.305f, 0), 0.011f, C("ffd040"), 8, 10);
            Part("Antenna", an, new Vector3(0.215f, 0.27f, -0.05f), Quaternion.Euler(-12, 0, -32));
            string[] cols = { "ffd040", "2ee6d6", "ff7ac8", "8cff5a", "ff8a3a" };
            r.notes = new Transform[5];
            r.noteT = new float[5];
            r.noteDir = new Vector3[5];
            for (int i = 0; i < r.notes.Length; i++)
            {
                var m = new MB();
                var col = G(cols[i]);
                m.Sphere(new Vector3(-0.02f, 0, 0), new Vector3(0.022f, 0.016f, 0.011f), 8, 12, col);
                m.Box(new Vector3(-0.001f, 0.036f, 0), new Vector3(0.006f, 0.075f, 0.006f), col);
                if (i % 2 == 0)
                {
                    m.Sphere(new Vector3(0.035f, 0.006f, 0), new Vector3(0.022f, 0.016f, 0.011f), 8, 12, col);
                    m.Box(new Vector3(0.054f, 0.042f, 0), new Vector3(0.006f, 0.075f, 0.006f), col);
                    m.Box(new Vector3(0.0265f, 0.074f, 0), new Vector3(0.061f, 0.014f, 0.0062f), col);
                }
                else m.Box(new Vector3(0.012f, 0.062f, 0), new Vector3(0.026f, 0.012f, 0.0062f), col);
                r.notes[i] = Part("Note", m, Vector3.zero, Quaternion.identity);
                r.notes[i].gameObject.SetActive(false);
                r.noteT[i] = -1;
            }
        }

        void Start() { home = transform.localPosition; homeR = transform.localRotation; }

        void Update()
        {
            float dt = Time.deltaTime, pulse = Radio.Pulse, bass = Radio.Playing ? Radio.Bar(2, 24) : 0;
            float k = 1 + 0.16f * Mathf.Max(pulse * 0.8f, bass);
            foreach (var c in cones) c.localScale = new Vector3(k, 1 + 1.6f * (k - 1) * 6f, k);
            transform.localPosition = home + Vector3.up * (0.012f * pulse * bass);
            transform.localRotation = homeR * Quaternion.Euler(0, 0, Mathf.Sin(Radio.Beats * Mathf.PI) * 1.1f * bass);
            float station = Radio.HasSong ? new[] { -0.03f, 0.04f, -0.095f, 0.11f }[Radio.Now.station & 3] : 0;
            var np = needle.localPosition;
            np.x = Mathf.MoveTowards(np.x, station, dt * 0.35f);
            needle.localPosition = np;
            // a note every other beat
            int beat = Mathf.FloorToInt(Radio.Beats);
            if (Radio.Playing && Radio.Pos > 0 && beat != lastBeat && (beat & 1) == 0)
                for (int i = 0; i < notes.Length; i++)
                    if (noteT[i] < 0)
                    {
                        noteT[i] = 0;
                        notes[i].gameObject.SetActive(true);
                        noteDir[i] = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.2f, 0.28f), Random.Range(0.02f, 0.1f));
                        notes[i].localPosition = new Vector3((Random.value < 0.5f ? -1 : 1) * 0.157f, 0.2f, 0.12f);
                        break;
                    }
            lastBeat = beat;
            var cam = Boot.Cam;
            for (int i = 0; i < notes.Length; i++)
            {
                if (noteT[i] < 0) continue;
                noteT[i] += dt / 2.2f;
                if (noteT[i] >= 1)
                {
                    noteT[i] = -1;
                    notes[i].gameObject.SetActive(false);
                    continue;
                }
                float u = noteT[i];
                notes[i].localPosition += (noteDir[i] + new Vector3(Mathf.Cos(u * 9f + i) * 0.12f, 0, 0)) * dt;
                notes[i].localScale = Vector3.one * (Mathf.Min(1, u * 6f) * Mathf.Min(1, (1 - u) * 3f) * 1.25f);
                if (cam != null)
                    notes[i].rotation =
                        Quaternion.LookRotation(notes[i].position - cam.transform.position) * Quaternion.Euler(0, 0,
                            Mathf.Sin(u * 11f + i) * 16f);
            }
        }
    }
}
