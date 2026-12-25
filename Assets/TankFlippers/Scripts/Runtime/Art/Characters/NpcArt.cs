using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Puts everybody who isn't a player together: a named figure (N_Edna …) or a passer-by out of pieces (N_B_ body, N_F_ head,
    /// N_H_
    /// hair, N_C_ hat, N_W_ beard, N_G_ glasses), all made in Blender (Tools/blender/n_*.py). Each becomes one skinned mesh with its eyes
    /// in
    /// it, plus one small mesh for mouth and brows. Who they are stands in Crowd.cs, how they move in NpcMotion.cs.</summary>
    public static class NpcArt
    {
        // the paint of the kit (SLOTS and PAL in n_kit.py): uv.x of a vertex = its number here, uv.y = how much light gets there
        static readonly string[] Slots =
        {
            "skin", "blush", "nose", "hair", "beard", "top", "top2", "bottom", "bottom2", "shoe", "sole", "accent", "metal", "dark",
            "white", "hat", "hat2", "glass", "gold", "extra", "extra2", "sock", "glow", "lips", "hair2", "top3"
        };
        static readonly string[] Plain =
        {
            "f0c49c", "ec9f86", "eda98a", "6a4326", "6a4326", "4a90c8", "f2efe6", "3c4c6c", "2e3a54", "d8483c", "f2efe6", "ffb52e",
            "a8b4c0", "2a2630", "f6f3ea", "d8483c", "f2efe6", "b8e4f0", "f2bc3c", "58b070", "8c5a3c", "f2efe6", "7cffa0", "c8605c",
            "8a5a34", "2c5a86"
        };
        const int Skin = 0, Blush = 1, Hair = 3, Beard = 4;

        /// <summary>What everybody who looks the same shares.</summary>
        public sealed class Model
        {
            public Mesh mesh;
            public readonly List<string> bones = new List<string>();
            public readonly List<int> parent = new List<int>();
            /// <summary>Where the joints are in the resting pose, and the tips of the springy ones.</summary>
            public readonly List<Vector3> at = new List<Vector3>(), tip = new List<Vector3>();
            public readonly List<Vector3> scale = new List<Vector3>();
            public Vector3 neck;
            public float headK, top;
            public Trunk trunk;
            internal HeroArt.Face face;
            readonly Mesh[] faces = new Mesh[BodyArt.ExprTalk + 1];

            public int Bone(string n) => bones.IndexOf(n);

            public Mesh Face(int expr)
            {
                if (faces[expr] != null) return faces[expr];
                var mb = new MB();
                HeroArt.FaceMesh(mb, face, expr);
                Linear(mb);
                return faces[expr] = mb.ToMesh("face" + expr);
            }
        }

        /// <summary>How thick a body is at every height, so that hands lie on a belly and not in it.</summary>
        public sealed class Trunk
        {
            const float Step = 0.04f;
            readonly float[] front = new float[48], back = new float[48], side = new float[48];

            static int At(float y) => Mathf.Clamp(Mathf.FloorToInt(y / Step), 0, 47);

            public void Add(Vector3 p)
            {
                int i = At(p.y);
                side[i] = Mathf.Max(side[i], Mathf.Abs(p.x));
                if (Mathf.Abs(p.x) > 0.13f) return;
                front[i] = Mathf.Max(front[i], p.z);
                back[i] = Mathf.Min(back[i], p.z);
            }

            // (the thickest place round about: a hand is bigger than one slice)
            static float Round(float[] a, float y, float s)
            {
                int i = At(y);
                float m = 0;
                for (int k = -1; k <= 1; k++) m = Mathf.Max(m, a[Mathf.Clamp(i + k, 0, 47)] * s);
                return m * s;
            }

            public float Front(float y) => Round(front, y, 1f);
            public float Back(float y) => Round(back, y, -1f);
            public float Side(float y) => Round(side, y, 1f);
        }

        /// <summary>Colours as written -> as the shader takes them (what comes out of Blender already is).</summary>
        static MB Linear(MB mb)
        {
            for (int i = 0; i < mb.C.Count; i++)
            {
                var c = (Color)mb.C[i];
                float a = c.a;
                c = c.linear;
                c.a = a;
                mb.C[i] = c;
            }
            return mb;
        }

        static readonly Dictionary<Person, Model> models = new Dictionary<Person, Model>();

        /// <summary>The meshes while they are being joined.</summary>
        sealed class Mix
        {
            public readonly Model m = new Model();
            public readonly List<Vector3> V = new List<Vector3>(12000), N = new List<Vector3>(12000);
            public readonly List<Color32> C = new List<Color32>(12000);
            public readonly List<BoneWeight> W = new List<BoneWeight>(12000);
            public readonly List<int> T = new List<int>(48000);

            public int AddBone(string name, int parent, Vector3 at, Vector3 tip, Vector3? scale = null)
            {
                m.bones.Add(name);
                m.parent.Add(parent);
                m.at.Add(at);
                m.tip.Add(tip);
                m.scale.Add(scale ?? Vector3.one);
                return m.bones.Count - 1;
            }

            /// <summary>A model from Blender: a body as it is, a piece for the head on its joint (it grows with the head). pal = null: in
            /// its own
            /// colours.</summary>
            public Blend Add(string name, Color[] pal)
            {
                var b = BlendArt.Get(name);
                if (!b.Rigged) return b;
                bool body = b.Bone("Body") >= 0;
                float k = body ? 1f : m.headK;
                var o = body ? Vector3.zero : m.neck;
                var map = new int[b.bones.Length];
                for (int i = 0; i < map.Length; i++)
                {
                    map[i] = 0;
                    if (b.bones[i][0] == '@') continue;
                    int known = body ? -1 : b.bones[i] == "Head" ? m.Bone("Head") : -1;
                    map[i] = known >= 0 ? known
                        : AddBone(b.bones[i], b.parent[i] < 0 ? -1 : map[b.parent[i]], o + b.head[i] * k, o + b.tail[i] * k);
                }
                if (body)
                {
                    int h = b.Bone("Head");
                    m.neck = b.head[h];
                    m.headK = b.tail[h].y - b.head[h].y;
                }
                int st = V.Count;
                var v = b.mesh.vertices;
                var uv = b.mesh.uv;
                var col = b.mesh.colors32;
                for (int i = 0; i < v.Length; i++)
                {
                    V.Add(o + v[i] * k);
                    if (pal == null) { C.Add(col[i]); continue; }
                    var c = pal[Mathf.Clamp(Mathf.RoundToInt(uv[i].x), 0, pal.Length - 1)] * Mathf.Clamp01(uv[i].y);
                    c.a = col[i].a / 255f;
                    C.Add(c);
                }
                N.AddRange(b.mesh.normals);
                // (a weight of nothing may name a bone that isn't there)
                int To(int i) => i < map.Length ? map[i] : 0;
                foreach (var w in b.mesh.boneWeights)
                {
                    var q = w;
                    q.boneIndex0 = To(w.boneIndex0);
                    q.boneIndex1 = To(w.boneIndex1);
                    q.boneIndex2 = To(w.boneIndex2);
                    q.boneIndex3 = To(w.boneIndex3);
                    W.Add(q);
                }
                foreach (int t in b.mesh.triangles) T.Add(st + t);
                return b;
            }

            /// <summary>Something built in code round the origin of a bone.</summary>
            public void Add(MB mb, int bone)
            {
                int st = V.Count;
                var s = m.scale[bone];
                for (int i = 0; i < mb.V.Count; i++)
                {
                    V.Add(m.at[bone] + Vector3.Scale(mb.V[i], s));
                    N.Add(new Vector3(mb.N[i].x / s.x, mb.N[i].y / s.y, mb.N[i].z / s.z).normalized);
                    C.Add(mb.C[i]);
                    W.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                }
                foreach (int t in mb.Tris) T.Add(st + t);
            }

            public Model Done(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(V);
                mesh.SetNormals(N);
                mesh.SetColors(C);
                mesh.SetTriangles(T, 0);
                mesh.boneWeights = W.ToArray();
                var bp = new Matrix4x4[m.bones.Count];
                for (int i = 0; i < bp.Length; i++)
                    bp[i] = m.bones[i] == "Body" ? Matrix4x4.identity : Matrix4x4.TRS(m.at[i], Quaternion.identity, m.scale[i]).inverse;
                mesh.bindposes = bp;
                mesh.UploadMeshData(true);
                m.mesh = mesh;
                return m;
            }
        }

        static Color[] Palette(Person p)
        {
            var pal = new Color[Slots.Length];
            for (int i = 0; i < pal.Length; i++) pal[i] = Mats.Hex(Plain[i]);
            bool blush = false, nose = false;
            foreach (var s in p.pal.Split(' '))
            {
                int q = s.IndexOf('=');
                if (q < 0) continue;
                int i = Array.IndexOf(Slots, s.Substring(0, q));
                if (i < 0) { Debug.LogError("[TF] no such paint: " + s); continue; }
                pal[i] = Mats.Hex(s.Substring(q + 1));
                blush |= i == 1;
                nose |= i == 2;
            }
            // cheeks and nose are the same skin with more blood in it
            var red = Mats.Hex("e0504a");
            if (!blush) pal[1] = Color.Lerp(pal[0], red, 0.26f);
            if (!nose) pal[2] = Color.Lerp(pal[0], red, 0.15f);
            return pal;
        }

        static Model Make(Person p)
        {
            var x = new Mix();
            Blend headPiece;
            Color[] pal = null;
            if (p.model != null) headPiece = x.Add(p.model, null);
            else
            {
                pal = Palette(p);
                var lin = Array.ConvertAll(pal, c => c.linear);
                x.Add("N_B_" + p.body, lin);
                headPiece = x.Add("N_F_" + p.face, lin);
                foreach (var part in p.parts) x.Add("N_" + part, lin);
            }
            var m = x.m;
            m.trunk = new Trunk();
            for (int i = 0; i < x.V.Count; i++)
            {
                string b = m.bones[x.W[i].boneIndex0];
                if (b == "Body" || b == "Chest" || b.StartsWith("J_skirt")) m.trunk.Add(x.V[i]);
                if (x.V[i].y > m.top) m.top = x.V[i].y;
            }
            m.top = Mathf.Min(m.top, m.neck.y + 0.85f * m.headK);
            m.face = MakeFace(p, headPiece, x, pal);
            Eyes(x, m.face);
            return x.Done(p.model ?? "crowd");
        }

        /// <summary>The colour of a slot, read back from a figure that came with its own.</summary>
        static Color Paint(Blend b, int slot, Color or)
        {
            var uv = b.mesh.uv;
            var c = b.mesh.colors32;
            float best = 0;
            for (int i = 0; i < uv.Length; i++)
                if (Mathf.RoundToInt(uv[i].x) == slot && uv[i].y > best)
                {
                    best = uv[i].y;
                    or = ((Color)c[i] / best).gamma;
                }
            or.a = 1f;
            return or;
        }

        static HeroArt.Face MakeFace(Person p, Blend b, Mix x, Color[] pal)
        {
            var m = x.m;
            Color skin = pal != null ? pal[Skin] : Paint(b, Skin, Mats.Hex(Plain[Skin])),
                blush = pal != null ? pal[Blush] : Paint(b, Blush, Color.Lerp(skin, Mats.Hex("e0504a"), 0.26f)),
                hair = p.browC != null ? Mats.Hex(p.browC) : pal != null ? pal[Hair] : Paint(b, Hair, Mats.Hex(Plain[Hair]));
            // the front of the skin and of the beard in head space
            var map = new HeroArt.FaceMap(0.36f, 0, 0.2f);
            var beard = new HeroArt.FaceMap(0.36f, 0, 0.2f);
            bool hasBeard = false;
            void Front(Blend q)
            {
                var v = q.mesh.vertices;
                var uv = q.mesh.uv;
                var t = q.mesh.triangles;
                bool own = q.Bone("Body") >= 0;
                Vector3 P(int i) => own ? (v[i] - m.neck) / m.headK : v[i];
                for (int i = 0; i < t.Length; i += 3)
                {
                    int s = Mathf.RoundToInt(uv[t[i]].x);
                    if (s != Skin && s != Blush && s != Beard && Slots[s] != p.jaw) continue;
                    Vector3 a = P(t[i]), c = P(t[i + 1]), d = P(t[i + 2]);
                    if (a.y + c.y + d.y < -0.15f || a.z + c.z + d.z < 0.06f || Mathf.Abs(a.x) > 0.3f) continue;
                    if (s == Beard) { beard.Tri(a, c, d); hasBeard = true; }
                    else map.Tri(a, c, d);
                }
            }
            Front(b);
            if (p.model == null) foreach (var part in p.parts) if (part[0] == 'W') Front(BlendArt.Get("N_" + part));
            map.Done();
            int e = b.Bone("@eye"), o = b.Bone("@mouth");
            var f = new HeroArt.Face
            {
                skin = skin, brow = Mats.Shade(hair, hair.grayscale > 0.6f ? 0.86f : 0.8f),
                lip = p.lip != null ? Mats.Hex(p.lip) : Color.Lerp(Color.Lerp(skin, Color.black, 0.16f), Mats.Hex("d06060"), 0.3f),
                lid = p.lidC != null ? Mats.Hex(p.lidC) : Color.Lerp(skin, blush, 0.45f), iris = Mats.Hex(p.iris),
                ex = b.head[e].x, ey = b.head[e].y, rx = b.tail[e].x, ry = b.tail[e].y, eyeL = b.tail[e].z,
                my = b.head[o].y, mw = b.tail[o].x, eyeR = b.tail[o].z, sink = 0.36f,
                lidL = p.lid, lidR = p.lid + p.lidOdd, rollL = p.lidRoll, rollR = -p.lidRoll, mouth = p.mouth, lashes = p.lash,
                browR = p.brow, browIn = p.browIn, browOut = p.browOut, browGap = p.browUp, irisA = p.irisA, pupilA = p.irisA * 0.6f,
                    F = map.Z,
            };
            if (hasBeard) f.Fm = (u, w) => Mathf.Max(map.Z(u, w), beard.Z(u, w));
            return f;
        }

        static void Eyes(Mix x, HeroArt.Face f)
        {
            var m = x.m;
            float k = m.headK;
            int root = x.AddBone("Eyes", m.Bone("Head"), m.neck, m.neck);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, q = i == 0 ? f.eyeL : f.eyeR;
                var at = m.neck + new Vector3(s * f.ex, f.ey, f.F(s * f.ex, f.ey) - f.rz * f.sink) * k;
                var size = new Vector3(f.rx * q, f.ry * q, f.rz) * k;
                int eye = x.AddBone("Eye" + i, root, at, at, size);
                x.Add(Linear(HeroArt.EyeBall(8, 14)), eye);
                x.Add(Linear(HeroArt.EyePupil(f, 2, 14)), x.AddBone("Pupil" + i, eye, at, at, size));
                x.Add(Linear(HeroArt.EyeLid(f, s, 6, 14)), x.AddBone("Lid" + i, eye, at, at, size));
            }
        }

        // ------------------------------------------------------------------ one of them
        public static CharRig Build(Transform parent, CharLook l, int layer)
        {
            var p = l.npc;
            if (!models.TryGetValue(p, out var m) || m.mesh == null) models[p] = m = Make(p);
            var root = new GameObject("Char");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * p.size;
            root.layer = layer;
            var rig = root.AddComponent<CharRig>();
            rig.made = l;
            var jig = root.AddComponent<CharJiggle>();
            var bones = new Transform[m.bones.Count];
            for (int i = 0; i < bones.Length; i++)
            {
                string n = m.bones[i];
                bool eye = n.StartsWith("Pupil") || n.StartsWith("Lid");
                var t = new GameObject(n).transform;
                int up = m.parent[i];
                t.SetParent(up < 0 ? root.transform : bones[up], false);
                // (the body turns about the feet, like every other rig's; pupils and lids sit in the ball and take its size over)
                var a = n == "Body" ? Vector3.zero : m.at[i];
                var b = up < 0 || m.bones[up] == "Body" ? Vector3.zero : m.at[up];
                t.localPosition = eye ? Vector3.zero : a - b;
                t.localScale = eye ? Vector3.one : m.scale[i];
                t.gameObject.layer = layer;
                bones[i] = t;
                if (n.StartsWith("J_")) Spring(jig, t, n, m.tip[i] - m.at[i], up < 0 ? "" : m.bones[up]);
            }
            Transform B(string n)
            {
                int i = m.Bone(n);
                return i < 0 ? null : bones[i];
            }
            var smr = root.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = m.mesh;
            smr.bones = bones;
            smr.rootBone = root.transform;
            smr.sharedMaterial = Mats.Vertex;
            smr.quality = SkinQuality.Bone4;
            var bb = m.mesh.bounds;
            bb.Expand(new Vector3(0.7f, 0.5f, 0.8f));
            smr.localBounds = bb;
            rig.body = B("Body");
            rig.head = B("Head");
            rig.armL = B("ArmL");
            rig.armR = B("ArmR");
            rig.handL = B("HandL");
            rig.handR = B("HandR");
            rig.legL = B("LegL");
            rig.legR = B("LegR");
            rig.eyes = B("Eyes");
            rig.hip = m.at[m.Bone("LegR")].y;
            rig.height = m.top * p.size;
            rig.EyeY = (m.neck.y + m.face.ey * m.headK) * p.size;
            // markers in the hands: z points out of the palm, y along the fingers
            rig.palmR = Marker(rig.handR, "Palm", new Vector3(-0.036f, -0.075f, 0), Vector3.left);
            rig.fistR = Marker(rig.handR, "Fist", new Vector3(-0.034f, -0.1f, 0), Vector3.left);
            rig.palmL = Marker(rig.handL, "Palm", new Vector3(0.036f, -0.075f, 0), Vector3.right);
            var face = Mats.MakeObj("Face", m.Face(0), Mats.Vertex, rig.head);
            face.transform.localScale = Vector3.one * m.headK;
            face.layer = layer;
            var hf = root.AddComponent<HeroFace>();
            rig.face = hf;
            for (int i = 0; i < 2; i++)
            {
                hf.pupils[i] = B("Pupil" + i);
                hf.lids[i] = B("Lid" + i);
            }
            hf.lidOpen = new[] { m.face.lidL, m.face.lidR };
            hf.lidRoll = new[] { m.face.rollL, m.face.rollR };
            hf.cross = new[] { p.cross, -p.cross };
            rig.npc = new NpcMotion(rig, p, m, bones, face.GetComponent<MeshFilter>());
            rig.rends = root.GetComponentsInChildren<Renderer>(true);
            if (p.pale > 0) foreach (var r in rig.rends) r.material.SetFloat("_Pale", p.pale);
            return rig;
        }

        static Transform Marker(Transform hand, string name, Vector3 at, Vector3 outOf)
        {
            var t = new GameObject(name).transform;
            t.SetParent(hand, false);
            t.localPosition = at;
            t.localRotation = Quaternion.LookRotation(outOf, Vector3.down);
            return t;
        }

        /// <summary>A phone in the right hand, its picture towards the face (emote 6 holds it up).</summary>
        public static Transform Phone(CharRig rig)
        {
            if (phone == null)
            {
                var mb = new MB();
                mb.RoundBox(Vector3.zero, new Vector3(0.08f, 0.15f, 0.015f), 0.01f, new Color32(30, 30, 40, 255), 2);
                mb.Box(new Vector3(0, 0, 0.009f), new Vector3(0.068f, 0.13f, 0.002f), Mats.Glow(new Color32(120, 200, 255, 255)));
                phone = mb.ToMesh("phone");
            }
            var t = Mats.MakeObj("Phone", phone, Mats.Vertex, rig.palmR, false).transform;
            t.localPosition = new Vector3(0, 0.035f, 0.012f);
            return t;
        }

        static Mesh phone;

        /// <summary>"J_name:stiff:damp:most": what hangs on an arm hangs down whatever the arm does.</summary>
        static void Spring(CharJiggle jig, Transform t, string name, Vector3 tip, string on)
        {
            var q = name.Split(':');
            float F(int i) => q.Length > i ? float.Parse(q[i]) : 60f;
            bool arm = on.StartsWith("Hand") || on.StartsWith("Fore"), live = q[0].StartsWith("J_ten") || q[0].StartsWith("J_mist");
            bool hangs = arm && !live;
            jig.Add(t, tip, F(1), F(2), F(3), live ? 11f : 0f, 1.7f, t.GetSiblingIndex(), hangs);
        }
    }
}
