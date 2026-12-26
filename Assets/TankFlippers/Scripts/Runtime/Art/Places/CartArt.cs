using UnityEngine;

namespace TF
{
    /// <summary>The zoo's golf carts: the Blender parts (Tools/blender/z_cart.py) put together, their coats, and the measures of seats
    /// and decks (the same numbers as in the model).</summary>
    public static class CartArt
    {
        /// <summary>Zebra, giraffe, tiger, panda, and the one the keepers drive.</summary>
        public const int Keeper = 4, Coats = 5;
        static readonly string[] Skins = { "", "_giraffe", "_tiger", "_panda", "_keeper" };
        public static readonly string[] Names = { "Zebra", "Giraffe", "Tiger", "Panda", "Keeper" };

        public const float Front = 0.93f, Rear = -0.82f, WheelR = 0.235f, Track = 0.52f, Wheelbase = Front - Rear;
        public const float Low = 0.56f, High = 1.27f, DeckBack = -1.52f, DeckFront = -0.5f, DeckHalf = 0.56f;
        /// <summary>How tall a thing may be to go under the upper deck.</summary>
        public const float Under = 0.66f;

        /// <summary>Where feet go when somebody sits (the figure's hips are 27 cm above them): driver, passenger.</summary>
        public static readonly Vector3[] Seats = { new Vector3(-0.275f, 0.42f, -0.17f), new Vector3(0.275f, 0.42f, -0.17f) };
        static readonly Vector3 Hub = new Vector3(-0.28f, 0.945f, 0.45f);

        /// <summary>Everything of a cart that moves.</summary>
        public class Rig
        {
            public Transform tf, body, hat, tail, steer;
            public readonly Transform[] wheels = new Transform[4];
            public Quaternion steerRest;
        }

        static GameObject Part(string name, string mesh, Material m, Transform parent, Vector3 at)
        {
            var go = Mats.MakeObj(name, BlendArt.Mesh(mesh), m, parent);
            go.transform.localPosition = at;
            return go;
        }

        /// <summary>A cart standing at its origin, nose +z. Without colliders.</summary>
        public static Rig Build(Transform parent, int coat, string name)
        {
            var rig = new Rig();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            rig.tf = go.transform;
            rig.body = new GameObject("Body").transform;
            rig.body.SetParent(rig.tf, false);
            Part("Frame", "ZCart", Mats.Vertex, rig.body, Vector3.zero);
            var skin = Mats.Toon(Color.white, BlendArt.Tex("ZCartSkin" + Skins[coat]), false, 0.16f, 0.12f, "cart");
            Part("Skin", "ZCartSkin", skin, rig.body, Vector3.zero);
            rig.hat = Part("Hat", "ZCartHat" + coat, Mats.Vertex, rig.body, new Vector3(0, 1.96f, 0.62f)).transform;
            rig.tail = Part("Tail", "ZCartTail" + coat, Mats.Vertex, rig.body, new Vector3(0, 0.5f, -1.55f)).transform;
            rig.steer = Part("Steer", "ZCartSteer", Mats.Vertex, rig.body, Hub).transform;
            for (int i = 0; i < 4; i++)
            {
                // 0, 1 = front left, front right; 2, 3 = the back ones. The model's outside is +x
                float s = i % 2 == 0 ? -1f : 1f;
                var hub = new GameObject("Wheel" + i).transform;
                hub.SetParent(rig.tf, false);
                hub.localPosition = new Vector3(s * Track, WheelR, i < 2 ? Front : Rear);
                var w = Part("Tyre", "ZCartWheel", Mats.Vertex, hub, Vector3.zero).transform;
                w.localRotation = Quaternion.Euler(0, s < 0 ? 180f : 0f, 0);
                w.localScale = Vector3.one * WheelR;
                rig.wheels[i] = hub;
            }
            return rig;
        }

        /// <summary>Wheels, steering wheel, ears and tail for this moment: `roll` degrees rolled, `steer` degrees to the right.</summary>
        public static void Pose(Rig r, float roll, float steer, float wag, float ears)
        {
            for (int i = 0; i < 4; i++)
                r.wheels[i].localRotation = Quaternion.Euler(0, i < 2 ? steer : 0f, 0) * Quaternion.Euler(roll, 0, 0);
            // the wheel turns round its own axis, which leans back towards the driver
            r.steer.localRotation = Quaternion.AngleAxis(-steer * 3.4f, Quaternion.Euler(-35f, 0, 0) * Vector3.up);
            r.tail.localRotation = Quaternion.Euler(ears * 0.6f, wag, 0);
            r.hat.localRotation = Quaternion.Euler(-ears, 0, wag * 0.16f);
        }

        // ------------------------------------------------------------------ where things stand on it
        /// <summary>0-3 the lower deck, 4-7 the upper one (four small things each), 8 / 9 = one big thing has a deck to itself.</summary>
        public const int Spots = 10;
        public static bool Upper(int spot) => spot >= 4 && spot < 8 || spot == 9;

        public static Vector3 Spot(int spot)
        {
            float y = Upper(spot) ? High : Low, mid = (DeckBack + DeckFront) * 0.5f;
            if (spot >= 8) return new Vector3(0, y, mid);
            return new Vector3(spot % 2 == 0 ? -0.27f : 0.27f, y, mid + (spot % 4 < 2 ? 0.245f : -0.245f));
        }

        /// <summary>May both be used at once?</summary>
        public static bool Clash(int a, int b) => a == b || Upper(a) == Upper(b) && (a >= 8 || b >= 8);

        /// <summary>How far the thing reaches and how it has to be turned to lie well: its size on the deck (x across, z along).</summary>
        public static Vector3 Measure(PropRt p, out bool turned)
        {
            var b = p.v.mf != null && p.v.mf.sharedMesh != null ? p.v.mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.3f);
            var s = b.size * p.T.localScale.x;
            // (the decks are a little wider than long)
            turned = s.z > s.x + 0.02f;
            return turned ? new Vector3(s.z, s.y, s.x) : s;
        }

        public static bool Big(Vector3 size) => size.x > 0.6f || size.z > 0.56f;
    }
}
