using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The zoo animals made in Blender (Tools/blender/z_zoo.py): their skeletons, and the poses ZooView asks for. They are
    /// about one unit long (birds: tall); the pens scale them to their real size.</summary>
    public static partial class ZooArt
    {
        /// <summary>The skeleton of a Blender animal: every bone at rest has no rotation, so turning one is turning it about the
        /// animal's own axes (x = nod, y = turn, z = roll).</summary>
        public class Bones
        {
            public Transform hips, chest, neck, head, earL, earR, wingL, wingR;
            public Transform[] tail;
            /// <summary>Front left, front right, hind left, hind right (birds and sea lions: only two): from the hip, from the knee, the
            /// foot.</summary>
            public Transform[] leg, shin, foot;
            /// <summary>A peacock's train, folded and open.</summary>
            public Transform train, fan;
            public Vector3 hipsAt, haunch;
            public SkinnedMeshRenderer smr;
        }

        /// <summary>Which model a kind is, and how it moves: walking speed, turning, swing of the legs, room it needs, how far neck and
        /// head go down to the grass.</summary>
        class Spec
        {
            public string model;
            public string[] coats = { "" };
            public float speed, turn, amp, radius, graze, nod, legLen, height, length = 1f;
        }

        static readonly Dictionary<Kind, Spec> specs = new Dictionary<Kind, Spec>
        {
            { Kind.Rhino, new Spec { model = "ZRhino", speed = 0.5f, turn = 40, amp = 17, radius = 0.5f, graze = 26, nod = 14,
                legLen = 0.21f, height = 0.45f } },
            { Kind.Tiger, new Spec { model = "ZTiger", speed = 0.62f, turn = 95, amp = 25, radius = 0.42f, graze = 24, nod = 14,
                legLen = 0.29f, height = 0.5f } },
            { Kind.Bear, new Spec { model = "ZBear", speed = 0.5f, turn = 70, amp = 23, radius = 0.45f, graze = 30, nod = 24,
                legLen = 0.28f, height = 0.5f } },
            { Kind.Capybara, new Spec { model = "ZCapybara", speed = 0.45f, turn = 80, amp = 24, radius = 0.42f, graze = 24, nod = 18,
                legLen = 0.19f, height = 0.43f } },
            { Kind.Goat, new Spec { model = "ZGoat", coats = new[] { "", "_dark", "_brown" }, speed = 0.75f, turn = 130, amp = 24,
                radius = 0.42f, graze = 84, nod = -28,
                legLen = 0.36f, height = 0.8f } },
            { Kind.Sheep, new Spec { model = "ZSheep", speed = 0.5f, turn = 90, amp = 22, radius = 0.45f, graze = 66, nod = -12,
                legLen = 0.32f, height = 0.68f } },
            { Kind.Llama, new Spec { model = "ZLlama", coats = new[] { "", "_brown", "_dark" }, speed = 0.62f, turn = 90, amp = 20,
                radius = 0.42f, graze = 112, nod = -58,
                legLen = 0.45f, height = 1.2f } },
            { Kind.RedPanda, new Spec { model = "ZRedPanda", speed = 0.55f, turn = 140, amp = 26, radius = 0.38f, graze = 24, nod = 12,
                legLen = 0.2f, height = 0.42f } },
            { Kind.Kangaroo, new Spec { model = "ZKangaroo", speed = 1.9f, turn = 170, amp = 0, radius = 0.42f, graze = 30, nod = 22,
                legLen = 0.32f, height = 1f } },
            { Kind.KangarooMum, new Spec { model = "ZKangarooMum", speed = 1.6f, turn = 150, amp = 0, radius = 0.42f, graze = 24, nod = 20,
                legLen = 0.32f, height = 1f } },
            { Kind.Ostrich, new Spec { model = "ZOstrich", coats = new[] { "", "_grey" }, speed = 1.0f, turn = 120, amp = 27,
                radius = 0.32f, graze = 128, nod = -34,
                legLen = 0.42f, height = 1f, length = 0.6f } },
            { Kind.Peacock, new Spec { model = "ZPeacock", speed = 0.5f, turn = 100, amp = 26, radius = 0.4f, graze = 84, nod = -20,
                legLen = 0.2f, height = 0.65f } },
            { Kind.Peahen, new Spec { model = "ZPeacock", coats = new[] { "_hen" }, speed = 0.55f, turn = 130, amp = 26, radius = 0.35f,
                graze = 84, nod = -20, legLen = 0.2f,
                height = 0.65f } },
            { Kind.Duck, new Spec { model = "ZDuck", coats = new[] { "", "_hen", "_chick" }, speed = 0.6f, turn = 110, amp = 24,
                radius = 0.5f, graze = 70, nod = 10, legLen = 0.24f,
                height = 0.76f } },
            { Kind.SeaLion, new Spec { model = "ZSeaLion", coats = new[] { "", "_pup" }, speed = 0.4f, turn = 60, amp = 20, radius = 0.5f,
                legLen = 0.16f, height = 0.5f } }
        };

        /// <summary>How high the back of a kind is where one would sit (carousel).</summary>
        public static float Back(Kind k) => k == Kind.Elephant ? 2.7f
            : k == Kind.Giraffe ? 2.35f
            : k == Kind.Zebra ? 1.3f
            : k == Kind.Kangaroo ? 0.5f
            : k == Kind.Ostrich ? 0.72f
            : k == Kind.Rhino || k == Kind.Tiger || k == Kind.Capybara ? 0.42f : 0.5f;

        public static bool FromBlender(Kind k) => specs.ContainsKey(k);

        /// <summary>Speed, turning, leg swing and room of a Blender animal of size 1.</summary>
        public static (float speed, float turn, float amp, float radius) Moves(Kind k)
        {
            var s = specs[k];
            return (s.speed, s.turn, s.amp, s.radius);
        }

        public static void Graze(Kind k, out float neck, out float head)
        {
            neck = specs[k].graze;
            head = specs[k].nod;
        }

        /// <summary>Kinds with no jaw, trunk or separate meshes: one skinned mesh on a skeleton.</summary>
        static void FromFile(Rig g, Transform body, int coat)
        {
            var s = specs[g.kind];
            var bl = BlendArt.Get(s.model);
            g.legLen = s.legLen;
            g.length = s.length;
            g.height = s.height;
            if (bl.bones == null) return;
            var root = new GameObject("Skeleton").transform;
            root.SetParent(body, false);
            var bone = new Transform[bl.bones.Length];
            for (int i = 0; i < bone.Length; i++)
            {
                var t = new GameObject(bl.bones[i]).transform;
                t.SetParent(bl.parent[i] < 0 ? root : bone[bl.parent[i]], false);
                t.localPosition = bl.parent[i] < 0 ? bl.head[i] : bl.head[i] - bl.head[bl.parent[i]];
                bone[i] = t;
            }
            var smr = root.gameObject.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = bl.mesh;
            smr.bones = bone;
            smr.rootBone = root;
            smr.quality = SkinQuality.Bone2;
            smr.sharedMaterial = Coat(s.model, s.coats[(uint)coat % s.coats.Length]);
            var bb = bl.mesh.bounds;
            smr.localBounds = new Bounds(bb.center, Vector3.one * bb.size.magnitude * 1.2f);
            Transform B(string n)
            {
                int i = bl.Bone(n);
                return i < 0 ? null : bone[i];
            }
            var b = new Bones { smr = smr, hips = B("hips"), chest = B("chest"), neck = B("neck"), head = B("head"), earL = B("earL"),
                earR = B("earR"),
                wingL = B("wingL"), wingR = B("wingR") };
            var tail = new List<Transform>();
            for (int i = 1; i < 6 && B("tail" + i) != null; i++) tail.Add(B("tail" + i));
            b.tail = tail.ToArray();
            var legs = new List<Transform>();
            var shins = new List<Transform>();
            var feet = new List<Transform>();
            foreach (var n in new[] { "fL", "fR", "hL", "hR" })
            {
                if (B(n + "1") == null) continue;
                legs.Add(B(n + "1"));
                shins.Add(B(n + "2"));
                feet.Add(B(n + "3"));
            }
            b.leg = legs.ToArray();
            b.shin = shins.ToArray();
            b.foot = feet.ToArray();
            b.hipsAt = (b.hips != null && b.hips.parent == root ? b.hips : b.chest).localPosition;
            int hind = bl.Bone("hL1");
            b.haunch = hind >= 0 ? new Vector3(0, bl.head[hind].y, bl.head[hind].z) : b.hipsAt;
            g.bl = b;
            g.head = b.head;
            if (g.kind == Kind.Peacock)
            {
                var rump = new Vector3(0, 0.31f, -0.12f) - bl.head[bl.Bone("hips")];
                b.train = Hang("Train", "ZPeaTrain", b.hips, rump);
                b.fan = Hang("Fan", "ZPeaFan", b.hips, rump + new Vector3(0, 0.02f, 0.0f));
                b.fan.localScale = Vector3.zero;
            }
        }

        static Material Coat(string model, string coat)
        {
            var t = BlendArt.Tex(model + coat);
            return Mats.Toon(Color.white, t != null ? t : BlendArt.Tex(model), false, 0.12f, 0.1f, "zoo");
        }

        static Transform Hang(string name, string mesh, Transform parent, Vector3 at)
        {
            // (feathers are seen from both sides)
            var t = Mats.MakeObj(name, BlendArt.Mesh(mesh), Mats.Toon(Color.white, null, true, 0.08f, 0.12f, "feathers"), parent).transform;
            t.localPosition = at;
            return t;
        }

        // ------------------------------------------------------------------ poses
        /// <summary>A step of one leg: `s` = where in its circle (-1 in front .. 1 behind), `lift` = 0 on the ground .. 1 up.</summary>
        static void Leg(Bones b, int i, float swing, float lift, float fold)
        {
            b.leg[i].localRotation = Quaternion.Euler(swing - lift * 13f - fold, 0, 0);
            b.shin[i].localRotation = Quaternion.Euler(lift * 44f, 0, 0);
        }

        /// <summary>Four legs at `w` (radians), `a` degrees of swing; `lie` folds them away.</summary>
        public static void Walk(Rig g, float w, float a, float lie)
        {
            var b = g.bl;
            int n = b.leg.Length;
            for (int i = 0; i < n; i++)
            {
                float o = n == 2 ? i * 0.5f : i == 0 ? 0f : i == 1 ? 0.5f : i == 2 ? 0.75f : 0.25f;
                float q = w + o * Mathf.PI * 2f, s = Mathf.Sin(q) * a, lift = Mathf.Max(0, -Mathf.Cos(q)) * Mathf.Clamp01(a / 14f);
                if (lie <= 0.001f) { Leg(b, i, s, lift, 0); continue; }
                bool front = i < 2 && n > 2;
                b.leg[i].localRotation = Quaternion.Euler(Mathf.Lerp(s, front ? -76f : -66f, lie), 0, lie * (i % 2 == 0 ? 7f : -7f));
                b.shin[i].localRotation = Quaternion.Euler(Mathf.Lerp(lift * 44f, front ? -10f : 128f, lie), 0, 0);
            }
        }

        /// <summary>Neck and head: `down` 0..1 to the grass, `turn` degrees to the side.</summary>
        public static void Look(Rig g, float pitch, float turn, float tilt, float down)
        {
            Graze(g.kind, out float n, out float h);
            var b = g.bl;
            float side = turn * (1f - down * 0.7f);
            b.neck.localRotation = Quaternion.Euler(n * down + pitch * 0.4f, side * 0.45f, tilt * 0.3f);
            b.head.localRotation = Quaternion.Euler(h * down + pitch * 0.6f, side * 0.55f, tilt * 0.7f);
        }

        public static void Tail(Rig g, float swing, float lift)
        {
            var t = g.bl.tail;
            for (int i = 0; i < t.Length; i++)
                t[i].localRotation = Quaternion.Euler(i == 0 ? lift : lift * 0.25f, swing * (0.6f + 0.4f * i), 0);
        }

        public static void Ears(Rig g, float l, float r)
        {
            if (g.bl.earL == null) return;
            g.bl.earL.localRotation = Quaternion.Euler(0, l, -l * 0.5f);
            g.bl.earR.localRotation = Quaternion.Euler(0, -r, r * 0.5f);
        }

        /// <summary>A kangaroo's leap: `u` 0 = crouched on the ground, 0..1 through the air; `idle` sits it up.</summary>
        public static void Hop(Rig g, float air, float crouch)
        {
            var b = g.bl;
            for (int i = 2; i < 4; i++)
            {
                // stretched out behind at the start of the leap, swung forward for the landing
                b.leg[i].localRotation = Quaternion.Euler(air * 58f - crouch * 12f, 0, 0);
                b.shin[i].localRotation = Quaternion.Euler(-air * 34f + crouch * 16f, 0, 0);
                b.foot[i].localRotation = Quaternion.Euler(air * 42f - crouch * 4f, 0, 0);
            }
        }
    }
}
