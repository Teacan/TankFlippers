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
        TextMeshPro nameTag;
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
            n.id = id;
            n.kind = kind;
            n.look = look;
            n.npcName = name;
            n.goal = pos;
            // (somebody without a look of their own is whoever goes with their name: the same person on every PC)
            n.rig = CharArt.Build(go.transform, CharArt.Of(look > 0 ? Crowd.Named(look) : Crowd.Pick(name, id)), Layers.Default);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0);
            col.height = 1.8f;
            col.radius = 0.3f;
            go.layer = Layers.Npc;
            var it = go.AddComponent<Interact>();
            it.kind = IK.Customer;
            it.id = id;
            // the name, close above the hair (what they say is a label on the screen: UI/Hud/SpeechLabels.cs)
            n.nameTag = MakeText(go.transform, new Vector3(0, n.rig.height + 0.13f, 0), 1.35f, new Color(1, 1, 1, 0.85f));
            n.nameTag.text = name;
            // "watching" eye icon
            var mb = new MB();
            mb.Sphere(Vector3.zero, new Vector3(0.16f, 0.1f, 0.02f), 8, 12, Mats.Glow(new Color32(255, 255, 255, 255)));
            mb.Sphere(new Vector3(0, 0, -0.02f), new Vector3(0.06f, 0.06f, 0.01f), 6, 8, Mats.Glow(new Color32(20, 20, 30, 255)));
            mb.Sphere(new Vector3(0, 0, 0.02f), new Vector3(0.06f, 0.06f, 0.01f), 6, 8, Mats.Glow(new Color32(20, 20, 30, 255)));
            var eye = Mats.MakeObj("WatchEye", mb.ToMesh("eye"), Mats.Vertex, go.transform, false);
            eye.transform.localPosition = new Vector3(0, n.rig.height + 0.34f, 0);
            n.eyeIcon = eye.transform;
            eye.SetActive(false);
            // phone prop in hand for "busy" customers
            if (kind == 0 && n.rig.palmR != null)
            {
                n.phone = NpcArt.Phone(n.rig);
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
            bubbleT = 4.5f;
            SpeechLabels.Say(transform, rig.height, npcName, s, kind != 1 || mood == 3);
            Voice.Say(rig, s, id * 31 + look, 0.9f, mood == 3 ? Face.Angry : reactT > 0 ? face : Face.Neutral);
        }

        // ------------------------------------------------------------------ reactions (hit by a tool / thrown prop)
        public Face face;
        public float reactT;

        public float wet;              // 0..1: darker and shinier after a soaking, dries over ~25 s
        float wetShown = -1, dripT, spitT;
        MaterialPropertyBlock mpb;
        Transform stars;
        static Mesh starMesh;

        public void React(NpcHit kind, Vector3 dir, Face f, string line)
        {
            face = f;
            reactT = 2.2f;
            if (!string.IsNullOrEmpty(line)) Say(line);
            if (f == Face.Angry || f == Face.Dizzy) mood = 3;
            if (kind == NpcHit.Spray || kind == NpcHit.Wash)
            {
                wet = Mathf.Min(1f, wet + (kind == NpcHit.Wash ? 0.7f : 0.45f));
                dripT = 0;
            }
            if (rig != null)
            {
                rig.react = (int)kind;
                rig.reactAge = 0;
                // where the hit came from, in the rig's frame (dir points from the crew member at the NPC)
                var from = rig.transform.InverseTransformDirection(-dir);
                from.y = 0;
                rig.reactFrom = from.sqrMagnitude > 1e-4f ? from.normalized : Vector3.forward;
                if (kind == NpcHit.Bonk)
                    Fx.Stars(rig.head != null ? rig.head.position + Vector3.up * 0.4f : transform.position + Vector3.up * 1.9f, 10);
            }
        }

        /// <summary>Wet look (darker, glossier) plus drips; dizzy stars circling the head; spitting water.</summary>
        void ReactFx(float dt)
        {
            if (rig == null) return;
            wet = Mathf.Max(0, wet - dt / 25f);
            if (Mathf.Abs(wet - wetShown) > 0.02f || (wet == 0 && wetShown > 0))
            {
                wetShown = wet;
                if (mpb == null) mpb = new MaterialPropertyBlock();
                foreach (var r in rig.rends)
                {
                    if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_Pale")) continue;
                    if (wet <= 0) { r.SetPropertyBlock(null); continue; }
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(0.76f, 0.8f, 0.92f), wet));
                    mpb.SetColor("_SpecColor2", new Color(1, 1, 1, 0.25f + 0.6f * wet));
                    r.SetPropertyBlock(mpb);
                }
            }
            if (wet > 0.15f && (dripT -= dt) <= 0)
            {
                dripT = Mathf.Lerp(0.5f, 0.08f, wet);
                float h = rig.height;
                var p = transform.position
                    + transform.rotation * new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.5f, 1f) * h,
                        Random.Range(-0.12f, 0.15f));
                Fx.Drip(p, new Color(0.6f, 0.85f, 1f, 0.8f), 1);
            }
            if (face == Face.Sputter && reactT > 0 && rig.head != null && (spitT -= dt) <= 0)
            {
                spitT = Random.Range(0.25f, 0.6f);
                Fx.Spray(rig.head.TransformPoint(0.01f, 0.08f, 0.24f), rig.head.forward + Vector3.up * 0.25f, 3);
            }
            bool dizzy = face == Face.Dizzy && reactT > 0 && rig.head != null;
            if (dizzy && stars == null) stars = MakeStars();
            if (stars != null)
            {
                if (stars.gameObject.activeSelf != dizzy) stars.gameObject.SetActive(dizzy);
                if (dizzy)
                {
                    stars.position = rig.head.TransformPoint(0, 0.5f, 0);
                    stars.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 2f) * 10f, Time.time * 220f, 0);
                    stars.localScale = Vector3.one * Mathf.Clamp01(reactT / 0.4f);
                }
            }
        }

        Transform MakeStars()
        {
            if (starMesh == null)
            {
                var mb = new MB();
                for (int k = 0; k < 3; k++)
                {
                    float a = k * Mathf.PI * 2f / 3f;
                    var c = new Vector3(Mathf.Cos(a) * 0.2f, Mathf.Sin(a * 2f) * 0.025f, Mathf.Sin(a) * 0.2f);
                    var pts = new System.Collections.Generic.List<Vector3>();
                    for (int i = 0; i <= 10; i++)
                    {
                        float b = i / 10f * Mathf.PI * 2f, r = i % 2 == 0 ? 0.05f : 0.022f;
                        pts.Add(c + Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 0) * new Vector3(Mathf.Sin(b) * r, Mathf.Cos(b) * r, 0));
                    }
                    mb.FlatFan(pts, c, Mats.Glow(new Color32(255, 250, 200, 255)), Mats.Glow(new Color32(255, 200, 40, 255)),
                        Vector3.forward);
                }
                starMesh = mb.ToMesh("dizzy_stars");
            }
            var go = Mats.MakeObj("DizzyStars", starMesh, Mats.Vertex, transform, false);
            return go.transform;
        }

        readonly System.Collections.Generic.List<Vector3> path = new System.Collections.Generic.List<Vector3>();
        Vector3 pathGoal = Vector3.positiveInfinity;
        float pathRetry;
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // ------------------------------------------------------------------ manners: they never push a player about
        const float Personal = 0.85f; // closer than this to a player and they make room
        float excuseCd, asideT;
        Vector3 asideDir;
        int roundSide;
        static readonly string[] Excuses = { "Oh, excuse me!", "Don't mind me.", "Sorry, sorry!", "After you!", "Oops, in your way.",
            "I'll just... over here." };

        /// <summary>A player on this NPC's floor who takes up room (not tiny, not in the van).</summary>
        static bool InTheWay(NetPlayer np, Vector3 pos, out Vector3 d)
        {
            d = Vector3.zero;
            if (np == null || World.I == null || World.I.TinyState(np.OwnerClientId) != 0) return false;
            d = np.transform.position - pos;
            if (Mathf.Abs(d.y) > 1.2f) return false;
            d.y = 0;
            return true;
        }

        /// <summary>The direction to walk in: straight on, or round a player who stands in the way. Zero = wait.</summary>
        Vector3 Around(Vector3 pos, Vector3 dir)
        {
            if (RoundCart(pos, dir, out var past)) return past;
            NetPlayer block = null;
            Vector3 bd = Vector3.zero;
            float near = 1.35f;
            foreach (var np in NetPlayer.All)
                if (InTheWay(np, pos, out var d) && d.magnitude < near && Vector3.Dot(d.normalized, dir) > 0.35f)
                {
                    near = d.magnitude;
                    block = np;
                    bd = d;
                }
            if (block == null) { roundSide = 0; return dir; }
            var side = Vector3.Cross(Vector3.up, bd.normalized);
            if (roundSide == 0) roundSide = Vector3.Dot(side, dir) >= 0 ? 1 : -1;
            for (int k = 0; k < 2; k++)
            {
                // along a circle round the player, leaning outwards when too close
                var way = (side * roundSide - bd.normalized * Mathf.Clamp(1.05f - near, -0.3f, 0.6f)).normalized;
                if (NavGrid.Clear(pos, pos + way * 0.45f)) { pathGoal = Vector3.positiveInfinity; return way; }
                roundSide = -roundSide;
            }
            return Vector3.zero;
        }

        /// <summary>A player stands exactly where they want to go, and they are nearly there: near enough (they used to walk round and round).</summary>
        bool SpotTaken(Vector3 pos)
        {
            if (Flat(goal - pos).magnitude > 1.7f) return false;
            foreach (var np in NetPlayer.All)
                if (InTheWay(np, goal, out var d) && d.magnitude < 0.6f) return true;
            return false;
        }

        /// <summary>A golf cart stands in the way: along it, on the side that leads on.</summary>
        bool RoundCart(Vector3 pos, Vector3 dir, out Vector3 way)
        {
            way = dir;
            var cd = CartDrive.I;
            if (cd == null || !cd.InWay(pos + dir * 0.5f, out _) || cd.InWay(pos, out _)) return false;
            if (roundSide == 0) roundSide = 1;
            for (int k = 0; k < 2; k++)
            {
                foreach (var a in new[] { 40f, 80f, 120f })
                {
                    way = Quaternion.Euler(0, a * roundSide, 0) * dir;
                    if (cd.InWay(pos + way * 0.5f, out _) || !NavGrid.Clear(pos, pos + way * 0.45f)) continue;
                    pathGoal = Vector3.positiveInfinity;
                    return true;
                }
                roundSide = -roundSide;
            }
            way = Vector3.zero;
            return true;
        }

        /// <summary>A cart comes (or stands on their toes): to the side with them, quickly.</summary>
        bool DodgeCart(float dt)
        {
            if (CartDrive.I == null || !CartDrive.I.InWay(transform.position, out var side)) return false;
            var go = side;
            if (!NavGrid.Clear(transform.position, transform.position + go * 0.45f)) go = Quaternion.Euler(0, 60f, 0) * side;
            if (!NavGrid.Clear(transform.position, transform.position + go * 0.45f)) go = Quaternion.Euler(0, -60f, 0) * side;
            if (!NavGrid.Clear(transform.position, transform.position + go * 0.45f)) return false;
            transform.position += go * (2.9f * dt);
            pathGoal = Vector3.positiveInfinity;
            return true;
        }

        /// <summary>A player walks right up to (or into) them: they take a step out of the way. Returns the speed walked at.</summary>
        float StepAside(float dt)
        {
            excuseCd -= dt;
            asideT -= dt;
            if (DodgeCart(dt)) return 2.9f;
            Vector3 away = Vector3.zero;
            float near = Personal;
            foreach (var np in NetPlayer.All)
                if (InTheWay(np, transform.position, out var d) && d.magnitude < near)
                {
                    near = d.magnitude;
                    away = d.sqrMagnitude > 1e-4f ? -d.normalized : transform.right;
                }
            if (near >= Personal)
            {
                if (asideT < -0.2f) asideDir = Vector3.zero;
                return 0;
            }
            if (asideDir == Vector3.zero || Vector3.Dot(asideDir, away) < 0.1f
                || !NavGrid.Clear(transform.position, transform.position + asideDir * 0.3f))
            {
                // straight back if there's room, else off to a side
                asideDir = Vector3.zero;
                foreach (var a in new[] { 0f, 40f, -40f, 75f, -75f })
                {
                    var c = Quaternion.Euler(0, a, 0) * away;
                    if (NavGrid.Clear(transform.position, transform.position + c * 0.45f)) { asideDir = c; break; }
                }
                if (asideDir == Vector3.zero) return 0; // boxed in: the player simply squeezes past
            }
            asideT = 0.3f;
            pathGoal = Vector3.positiveInfinity;
            float v = Mathf.Lerp(0.8f, 3.2f, Mathf.InverseLerp(Personal, 0.35f, near));
            transform.position += asideDir * v * dt;
            if (excuseCd <= 0 && near < 0.6f && bubbleT <= 0 && mood != 3)
            {
                excuseCd = 14f + Random.value * 12f;
                Say(Excuses[Random.Range(0, Excuses.Length)]);
            }
            return Mathf.Max(0.6f, v * 0.7f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (reactT > 0)
            {
                reactT -= dt;
                if (reactT <= 0) face = Face.Neutral;
            }
            if (rig != null)
            {
                rig.expr = (int)(face == Face.Neutral && mood == 3 ? Face.Angry : face);
                if (reactT > 0) rig.reactAge += dt; else rig.react = -1;
            }
            ReactFx(dt);
            var pos = transform.position;
            // walk round walls and furniture: a path is planned whenever the goal changes
            if ((goal - pathGoal).sqrMagnitude > 0.0001f || pathRetry > 0 && (pathRetry -= dt) <= 0)
            {
                pathGoal = goal;
                pathRetry = 0;
                if (!NavGrid.Find(pos, goal, path))
                {
                    path.Clear();
                    pathRetry = 1.5f;
                    // spawned or pushed into the furniture: step out to the nearest free spot first, then plan again
                    if (NavGrid.Stuck(pos))
                    {
                        var o = NavGrid.FreeSpot(pos, 2f);
                        if ((o - pos).sqrMagnitude > 0.0001f) { path.Add(o); pathRetry = 0.6f; }
                    }
                }
            }
            while (path.Count > 1 && Flat(path[0] - pos).magnitude < 0.12f) path.RemoveAt(0);
            var next = path.Count > 0 ? path[0] : pos;
            var to = next - pos;
            to.y = 0;
            float speed = 0;
            if (to.magnitude > 0.08f && reactT < 1.1f && !SpotTaken(pos)) // stand still for the first second of a reaction
            {
                speed = mood == 3 || World.I != null && World.I.shy is ShyRt sc && sc.npc == id && sc.state == 3 ? 2.6f : 1.3f;
                var way = Around(pos, to.normalized);
                if (way == Vector3.zero) speed = 0; // someone is in the way and there's no way round: wait
                else
                {
                    transform.position = pos + way * Mathf.Min(speed * dt, to.magnitude);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-8 * dt));
                }
            }
            if (reactT < 1.1f) speed = Mathf.Max(speed, StepAside(dt));
            pos = transform.position;
            rig.speed = speed;
            // look at nearest player when watching or angry
            Transform target = null;
            float best = 12f;
            foreach (var np in NetPlayer.All)
            {
                float d = Vector3.Distance(np.transform.position, pos);
                if (d < best) { best = d; target = np.transform; }
            }
            bool watching = mood == 1 || mood == 3;
            if (target != null && (watching || best < 2.5f || mood == 2))
            {
                rig.hasLook = true;
                rig.lookAt = target.position + Vector3.up * 1.5f;
                if (mood == 2 && World.I != null) rig.hasLook = false;
                if (watching && speed == 0)
                {
                    var d = target.position - pos;
                    d.y = 0;
                    if (d.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-4 * dt));
                }
            }
            else rig.hasLook = false;
            rig.emote = reactT > 0 ? 0 : mood == 0 && kind == 0 && speed == 0 ? 6 : mood == 3 ? 10 : 0;
            if (World.I != null) World.I.ShyPose(this, speed, dt);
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
                if (nameTag)
                {
                    nameTag.transform.rotation = face;
                    // fade out up close so it never sits across the face, and while the crosshair label already names them
                    float a = Mathf.Clamp01((Vector3.Distance(cam.transform.position, nameTag.transform.position) - 1.1f) / 0.9f) * 0.85f;
                    if (PhotoMode.On || PlayerTools.I != null && PlayerTools.I.targetName == npcName || SpeechLabels.Busy(transform)) a = 0;
                    if (Mathf.Abs(nameTag.color.a - a) > 0.01f) nameTag.color = new Color(1, 1, 1, a);
                }
                if (eyeIcon) eyeIcon.rotation = face;
            }
            bubbleT -= dt;
            if (mood == 3 && bubbleT <= 0) mood = 1;
        }
    }
}
