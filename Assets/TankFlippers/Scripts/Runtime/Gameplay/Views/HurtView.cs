using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>One arm short (bitten off in a terrarium): the left arm is gone, a cartoon bone looks out, it drips,
    /// and the face says what it
    /// feels like. After a while: pop, a new one. Runs on every peer for every player; your own stump is in view too.</summary>
    public class HurtView : MonoBehaviour
    {
        /// <summary>You yourself have no left hand right now.</summary>
        public static bool Mine;
        static readonly Color Blood = new Color(0.8f, 0.07f, 0.12f), Oil = new Color(0.1f, 0.09f, 0.13f);
        static Mesh spotMesh;
        static Material spotMat;

        class Spot { public Transform t; public float age, size; }
        static readonly List<Spot> spots = new List<Spot>();

        NetPlayer np;
        readonly List<Renderer> arm = new List<Renderer>();
        Transform own;
        float age, dripT, spotT, sobT = 6f;
        Color wet;

        /// <summary>Every frame, for each player.</summary>
        public static void Tick(NetPlayer np, float dt)
        {
            if (np.rig == null || np.rig.armL == null) return;
            float left = World.I != null ? World.I.HurtLeft(np.OwnerClientId) : 0f;
            if (np.hurt == null)
            {
                if (left <= 0f) return;
                np.hurt = Make(np);
            }
            if (left > 0f) np.hurt.Step(dt, left);
            else np.hurt.Heal();
        }

        static HurtView Make(NetPlayer np)
        {
            var rig = np.rig;
            var go = Mats.MakeObj("Stump", BlendArt.Mesh("TStump"), Mats.Vertex, rig.armL.parent);
            go.layer = np.IsOwner ? Layers.LocalPlayer : Layers.Player;
            go.transform.localPosition = rig.armL.localPosition + new Vector3(-0.012f, -0.012f, 0);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(-0.82f, -0.42f, 0.38f));
            go.transform.localScale = Vector3.one * 1.12f;
            if (np.IsOwner) go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            var v = go.AddComponent<HurtView>();
            v.np = np;
            v.wet = rig.made != null && rig.made.robot ? Oil : Blood;
            foreach (var r in rig.armL.GetComponentsInChildren<Renderer>(true)) if (r.enabled)
            {
                r.enabled = false;
                v.arm.Add(r);
            }
            rig.hurt = true;
            if (np.IsOwner) Mine = true;
            Voice.Say(rig, "Aaaah! Ow ow ow my arm!", (int)np.OwnerClientId * 17 + 3, 1f);
            for (int i = 0; i < 3; i++) Fx.Drip(go.transform.position + Random.insideUnitSphere * 0.05f, v.wet, 6);
            Fx.Dust(go.transform.position, go.transform.up, v.wet, 8);
            return v;
        }

        /// <summary>Your own stump, low on the left: a bit of sleeve, the rest is history.</summary>
        void MakeOwn()
        {
            var vm = ViewModel.I;
            if (vm == null) return;
            var look = CharArt.PlayerLook(np.CharId);
            var mb = new MB();
            Color32 skin = look.ForeC, sleeve = (Color32)look.shirt;
            mb.Cylinder(new Vector3(0, -0.2f, 0), 0.13f, 0.062f, 0.058f, 18, sleeve);
            mb.Cylinder(new Vector3(0, -0.075f, 0), 0.07f, 0.05f, 0.05f, 18, skin);
            BlendArt.Put(mb, "TStump", Vector3.zero, Quaternion.identity, 0.96f);
            var go = Mats.MakeObj("MyStump", mb.ToMesh("mystump"), ToolArt.ViewModelMat, vm.transform);
            Mats.SetLayerRecursive(go, Layers.ViewModel);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            own = go.transform;
        }

        void Step(float dt, float left)
        {
            age += dt;
            np.rig.hurt = true;
            var tip = transform.position + transform.up * 0.06f * np.scale;
            if (np.IsOwner)
            {
                if (own == null) MakeOwn();
                if (own != null)
                {
                    bool show = !UIState.PhoneOpen && !Carry.ShowSelf;
                    if (own.gameObject.activeSelf != show) own.gameObject.SetActive(show);
                    // it comes up to be looked at in horror, then hangs there throbbing
                    float look = 1f - Mathf.SmoothStep(0f, 1f, (age - 1.6f) / 1.2f), beat = Mathf.Abs(Mathf.Sin(age * 4.2f));
                    beat *= beat * beat;
                    float shake = 0.004f * (1f + look * 2f);
                    own.localPosition = Vector3.Lerp(new Vector3(-0.29f, -0.235f, 0.43f), new Vector3(-0.16f, -0.12f, 0.42f), look)
                        + new Vector3(Mathf.Sin(age * 31f), Mathf.Sin(age * 27f), 0) * shake;
                    own.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(0.24f, 0.78f, 0.3f - look * 0.25f));
                    own.localScale = Vector3.one * (1f + beat * 0.03f);
                    tip = own.position + own.up * 0.03f * np.scale;
                }
            }
            float calm = Mathf.Clamp01(age / 14f);
            dripT -= dt;
            if (dripT <= 0f)
            {
                dripT = Mathf.Lerp(0.05f, 0.42f, calm) * Random.Range(0.7f, 1.3f);
                float was = Fx.Scale;
                Fx.Scale = np.scale;
                Fx.Drip(tip, wet, calm < 0.25f ? 3 : 1);
                Fx.Scale = was;
            }
            spotT -= dt;
            if (spotT <= 0f)
            {
                spotT = Mathf.Lerp(0.16f, 1.1f, calm);
                var from = np.transform.position + np.transform.rotation * new Vector3(-0.3f, 0.6f, 0.15f) * np.scale
                    + new Vector3(Random.Range(-0.1f, 0.1f), 0, Random.Range(-0.1f, 0.1f)) * np.scale;
                if (Physics.Raycast(from, Vector3.down, out var h, 2.5f, Layers.World, QueryTriggerInteraction.Ignore) && h.normal.y > 0.8f)
                    Drop(h.point, wet, Random.Range(0.02f, 0.055f) * np.scale);
            }
            sobT -= dt;
            if (sobT <= 0f && left > 4f)
            {
                sobT = Random.Range(7f, 12f);
                Voice.Say(np.rig, Random.value < 0.5f ? "Ow." : "Ouch ouch.", (int)np.OwnerClientId * 17 + 3, 0.5f);
            }
        }

        /// <summary>A small red spot on the floor that dries up by itself.</summary>
        static void Drop(Vector3 at, Color c, float size)
        {
            if (spotMesh == null)
            {
                var mb = new MB();
                var white = new Color32(255, 255, 255, 255);
                int c0 = mb.Vert(Vector3.zero, Vector3.up, Vector2.zero, white);
                for (int i = 0; i <= 18; i++)
                {
                    float a = i / 18f * Mathf.PI * 2f, r = 1f + 0.13f * Mathf.Sin(a * 3f + 1f) + 0.08f * Mathf.Sin(a * 5f);
                    mb.Vert(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), Vector3.up, Vector2.zero, white);
                }
                for (int i = 0; i < 18; i++) mb.Tri(c0, c0 + 2 + i, c0 + 1 + i);
                spotMesh = mb.ToMesh("spot");
                spotMat = Mats.Toon(Blood);
            }
            spots.RemoveAll(s => s.t == null);
            Spot sp = null;
            if (spots.Count >= 40)
            {
                sp = spots[0];
                spots.RemoveAt(0);
            }
            else
            {
                var g = Mats.MakeObj("Spot", spotMesh, spotMat, null, false);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.AddComponent<Dry>();
                sp = new Spot { t = g.transform };
            }
            sp.age = 0f;
            sp.size = size;
            sp.t.position = at + Vector3.up * (0.0035f + spots.Count * 0.00004f);
            sp.t.rotation = Quaternion.Euler(0, Random.value * 360f, 0);
            sp.t.localScale = Vector3.zero;
            sp.t.GetComponent<Dry>().s = sp;
            spots.Add(sp);
        }

        class Dry : MonoBehaviour
        {
            public Spot s;

            void Update()
            {
                s.age += Time.deltaTime;
                float k = Mathf.Min(1f, s.age * 7f) * Mathf.Clamp01((22f - s.age) / 5f);
                transform.localScale = new Vector3(s.size * k, 1f, s.size * k);
                if (s.age > 22f) Destroy(gameObject);
            }
        }

        /// <summary>Pop: a brand-new arm.</summary>
        void Heal()
        {
            Fx.Sparkle(transform.position, 14);
            Sfx.At(SfxId.Pop, transform.position, 0.9f, 1.3f);
            if (np.IsOwner) HUD.Toast("Pop! Your arm grew back. Good as new.", ToastKind.Good);
            np.hurt = null;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            foreach (var r in arm) if (r != null) r.enabled = true;
            if (np != null && np.rig != null) np.rig.hurt = false;
            if (own != null) Destroy(own.gameObject);
            if (np != null && np.IsOwner) Mine = false;
        }
    }
}
