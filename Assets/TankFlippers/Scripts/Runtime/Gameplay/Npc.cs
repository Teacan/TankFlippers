using TMPro;
using UnityEngine;

namespace TF
{
    /// <summary>What a crew member just did to an NPC.</summary>
    public enum NpcHit : byte { Bonk, Spray, Wash, Shove, FishSlap }
    /// <summary>NPC face expressions (mouth / brows / eyes poses).</summary>
    public enum Face : byte { Neutral, Shocked, Angry, Laugh, Sputter, Dizzy }

    /// <summary>Customer / shopper. Server sets goal + mood, every peer walks it there locally.</summary>
    public class Npc : MonoBehaviour
    {
        public int id, kind, look;
        public string npcName;
        public Vector3 goal;
        public byte mood;          // 0 idle/busy, 1 watching, 2 browsing, 3 angry
        public CharRig rig;
        TextMeshPro bubble, nameTag;
        Transform eyeIcon, phone;
        float bubbleT;
        float watchPulse;

        public static Npc Create(Transform root, int id, int kind, Vector3 pos, float yaw, int look, string name)
        {
            var go = new GameObject("NPC_" + id + "_" + name);
            go.transform.SetParent(root, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var n = go.AddComponent<Npc>();
            n.id = id; n.kind = kind; n.look = look; n.npcName = name; n.goal = pos;
            n.rig = CharArt.Build(go.transform, CharArt.NpcLook(look, id * 31 + (kind == 1 ? Random.Range(0, 1000) : 0)), Layers.Default);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0); col.height = 1.8f; col.radius = 0.3f;
            go.layer = Layers.Interact;
            var it = go.AddComponent<Interact>(); it.kind = IK.Customer; it.id = id;
            // name tag + speech bubble
            n.nameTag = MakeText(go.transform, new Vector3(0, n.rig.height + 0.35f, 0), 1.6f, new Color(1, 1, 1, 0.85f));
            n.nameTag.text = name;
            n.bubble = MakeText(go.transform, new Vector3(0, n.rig.height + 0.7f, 0), 2.2f, Color.white);
            n.bubble.text = "";
            // "watching" eye icon
            var mb = new MB();
            mb.Sphere(Vector3.zero, new Vector3(0.16f, 0.1f, 0.02f), 8, 12, Mats.Glow(new Color32(255, 255, 255, 255)));
            mb.Sphere(new Vector3(0, 0, -0.02f), new Vector3(0.06f, 0.06f, 0.01f), 6, 8, Mats.Glow(new Color32(20, 20, 30, 255)));
            mb.Sphere(new Vector3(0, 0, 0.02f), new Vector3(0.06f, 0.06f, 0.01f), 6, 8, Mats.Glow(new Color32(20, 20, 30, 255)));
            var eye = Mats.MakeObj("WatchEye", mb.ToMesh("eye"), Mats.Vertex, go.transform, false);
            eye.transform.localPosition = new Vector3(0, n.rig.height + 0.62f, 0);
            n.eyeIcon = eye.transform;
            eye.SetActive(false);
            // phone prop in hand for "busy" customers
            if (kind == 0 && n.rig.handR != null)
            {
                var pm = new MB();
                pm.RoundBox(Vector3.zero, new Vector3(0.08f, 0.15f, 0.015f), 0.01f, new Color32(30, 30, 40, 255), 2);
                pm.Box(new Vector3(0, 0, 0.009f), new Vector3(0.068f, 0.13f, 0.002f), Mats.Glow(new Color32(120, 200, 255, 255)));
                var ph = Mats.MakeObj("Phone", pm.ToMesh("phone"), Mats.Vertex, n.rig.handR, false);
                ph.transform.localPosition = new Vector3(0, -0.05f, 0.05f);
                ph.transform.localRotation = Quaternion.Euler(-60, 0, 0);
                n.phone = ph.transform;
            }
            return n;
        }

        static TextMeshPro MakeText(Transform parent, Vector3 pos, float size, Color c)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<TextMeshPro>();
            t.font = UIKit.Title;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = c;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = new Vector2(2.6f, 1f);
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(20, 20, 40, 255);
            return t;
        }

        public void Say(string s)
        {
            if (bubble == null) return;
            bubble.text = s;
            bubbleT = 4.5f;
            Sfx.At(SfxId.Talk, transform.position + Vector3.up * 1.6f);
        }

        // ------------------------------------------------------------------ reactions (hit by a tool / thrown prop)
        public Face face;
        public NpcHit reactKind;
        public float reactT;
        Vector3 reactDir;

        public void React(NpcHit kind, Vector3 dir, Face f, string line)
        {
            reactKind = kind; reactDir = dir; face = f; reactT = 2.2f;
            if (!string.IsNullOrEmpty(line)) Say(line);
            if (f == Face.Angry || f == Face.Dizzy) mood = 3;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (reactT > 0) { reactT -= dt; if (reactT <= 0) face = Face.Neutral; }
            var pos = transform.position;
            var to = goal - pos; to.y = 0;
            float speed = 0;
            if (to.magnitude > 0.08f)
            {
                speed = mood == 3 ? 2.4f : 1.3f;
                var step = to.normalized * Mathf.Min(speed * dt, to.magnitude);
                transform.position = pos + step;
                var rot = Quaternion.LookRotation(to.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1 - Mathf.Exp(-8 * dt));
            }
            rig.speed = speed;
            // look at nearest player when watching or angry
            Transform target = null; float best = 12f;
            foreach (var np in NetPlayer.All)
            {
                float d = Vector3.Distance(np.transform.position, pos);
                if (d < best) { best = d; target = np.transform; }
            }
            bool watching = mood == 1 || mood == 3;
            if (target != null && (watching || best < 2.5f || mood == 2))
            {
                rig.hasLook = true; rig.lookAt = target.position + Vector3.up * 1.5f;
                if (mood == 2 && World.I != null) { rig.hasLook = false; }
                if (watching && speed == 0)
                {
                    var d = target.position - pos; d.y = 0;
                    if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-4 * dt));
                }
            }
            else rig.hasLook = false;
            rig.emote = mood == 0 && kind == 0 && speed == 0 ? 6 : mood == 3 ? 8 : 0;
            if (phone) phone.gameObject.SetActive(rig.emote == 6);
            if (eyeIcon)
            {
                eyeIcon.gameObject.SetActive(mood == 1 || mood == 3);
                watchPulse += dt * 6;
                eyeIcon.localScale = Vector3.one * (1f + Mathf.Sin(watchPulse) * 0.12f) * (mood == 3 ? 1.5f : 1f);
            }
            var cam = Camera.main;
            if (cam)
            {
                var face = Quaternion.LookRotation(cam.transform.forward);
                if (bubble) bubble.transform.rotation = face;
                if (nameTag) nameTag.transform.rotation = face;
                if (eyeIcon) eyeIcon.rotation = face;
            }
            if (bubbleT > 0)
            {
                bubbleT -= dt;
                if (bubbleT <= 0 && bubble) bubble.text = "";
            }
            if (mood == 3 && bubbleT <= 0) mood = 1;
        }
    }
}
