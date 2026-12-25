using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The people in Dr. Molar's practice: patients who wait, one who has stopped waiting,
    /// a nurse with a drill and somebody on the
    /// phone. Every player sees them on their own (nothing goes over the net and nothing in the game depends on them).</summary>
    public class ClinicView : MonoBehaviour
    {
        class Guest
        {
            public CharRig rig;
            public float glance;
            public Vector3 look;
        }

        static readonly string[] Nurse = { "Open wide. Wider. Wider! ...That's your nose.", "You won't feel a thing. I will.",
            "Which one hurt again? ...Oops.",
            "This one looks expensive.", "Rinse, please. Not on me.", "Almost done! I say that to everybody." };
        static readonly string[] Victim = { "AAAAAAAARGH!", "AAAH! AAAH! AAAAAH!", "NOOOO! That was my tongue!",
            "AAAAAH! I haven't even sat down properly!" };
        static readonly string[] After = { "Ish it ower?", "I cand feel my fashe.", "Can I keep it?", "Wrong tooth..." };
        static readonly string[] Waiting = { "Did you hear that?!", "My tooth stopped hurting. I'm going home.", "I floss. Once a year.",
            "That fish has better teeth than me.", "This magazine is older than me.", "I'm number 94...", "Is it always this loud?" };
        static readonly string[] Desk = { "Dr. Molar's practice, please hold. Forever.", "The screaming? That's the radio.",
            "You have an appointment? How brave.",
            "No, we don't take teeth as payment.", "He'll see you shortly. Or longly." };
        static AudioClip whirr;

        readonly List<Guest> guests = new List<Guest>();
        Transform root;
        CharRig nurse, victim, desk;
        AudioSource drill;
        float t, next = 9f, chatT = 4f, deskT = 7f;
        int turn, step;
        /// <summary>0..1 how hard the drill is at it.</summary>
        float drilling;
        /// <summary>How long ago somebody screamed.</summary>
        float scream = 99f;
        System.Random r = new System.Random();
        Vector3 Head(CharRig g) => g.head != null ? g.head.position : g.transform.position + Vector3.up;

        public void Setup(Transform rt)
        {
            root = rt;
            int n = 0;
            foreach (int i in new[] { 1, 3, 6 })
            {
                Locations.WaitChair(i, out var p, out float yaw);
                var g = new Guest { rig = Figure("wait" + n, Crowd.Patient(n), p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.26f,
                    0.17f), yaw),
                    look = new Vector3(0.8f, 1.05f, -3.6f) };
                guests.Add(g);
                n++;
            }
            var c = Locations.DentChair;
            victim = Figure("victim", Crowd.Patient(3), c + new Vector3(0, 0.4f, -0.1f), 0);
            nurse = Figure("nurse", Crowd.Named(27), c + new Vector3(-0.72f, 0, -0.62f), 82);
            desk = Figure("desk", Crowd.Named(26), new Vector3(2.3f, 0.18f, 3.2f), 180);
        }

        CharRig Figure(string key, Person who, Vector3 pos, float yaw)
        {
            var go = new GameObject("Clinic_" + key);
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var rig = CharArt.Build(go.transform, CharArt.Of(who), Layers.Default);
            Sight.Add(go, 0.9f, 1.4f);
            return rig;
        }

        float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
        string One(string[] l) => l[r.Next(l.Length)];

        void Say(CharRig who, string text)
        {
            if (TownView.I != null) TownView.I.Say(who.transform, who.height, text);
            else Voice.Say(who, text, who.GetHashCode(), 0.8f);
        }

        void Update()
        {
            if (root == null || PlayerController.I == null) return;
            float dt = Time.deltaTime;
            t += dt;
            scream += dt;
            var me = root.InverseTransformPoint(PlayerController.I.transform.position);
            bool near = Mathf.Abs(me.x) < 11f && me.z > -13f && me.z < 13f;
            Treat(dt, near);
            if (near) Chat(dt, me);
            Whirr(near);
            var cam = PlayerController.Cam;
            desk.emote = (int)(t / 14f) % 3 == 1 ? 0 : 6;
            desk.hasLook = cam != null && Vector3.Distance(me, new Vector3(2.3f, 0, 2f)) < 3.2f;
            if (desk.hasLook) desk.lookAt = cam.transform.position;
            nurse.emote = drilling > 0.1f ? 4 : 0;
            nurse.hasLook = true;
            nurse.lookAt = Head(victim);
            Pose();
        }

        /// <summary>Somebody's appointment, over and over: chat, drill, scream, silence.</summary>
        void Treat(float dt, bool near)
        {
            next -= dt;
            drilling = Mathf.MoveTowards(drilling, step == 1 || step == 2 ? 1f : 0f, dt * 2f);
            if (next > 0f) return;
            step = (step + 1) % 5;
            switch (step)
            {
                case 1:
                    if (near) Say(nurse, One(Nurse));
                    next = R(3f, 4.5f);
                    break;
                case 2:
                    scream = 0f;
                    victim.expr = BodyArt.ExprShocked;
                    if (near) Say(victim, One(Victim));
                    next = R(2f, 3f);
                    break;
                case 3:
                    victim.expr = BodyArt.ExprDizzy;
                    next = R(2.5f, 4f);
                    break;
                case 4:
                    if (near) Say(victim, One(After));
                    next = R(4f, 6f);
                    break;
                default:
                    victim.expr = BodyArt.ExprNeutral;
                    next = R(14f, 26f);
                    break;
            }
        }

        void Chat(float dt, Vector3 me)
        {
            chatT -= dt;
            if (chatT <= 0f && me.z > -4f)
            {
                chatT = R(9f, 17f);
                Say(guests[turn++ % guests.Count].rig, scream < 6f && r.NextDouble() < 0.6 ? Waiting[0] : One(Waiting));
            }
            deskT -= dt;
            if (deskT <= 0f && Vector3.Distance(me, new Vector3(2.3f, 0, 2f)) < 4.5f)
            {
                deskT = R(16f, 28f);
                Say(desk, One(Desk));
            }
        }

        // ------------------------------------------------------------------ poses (NpcMotion does the rest)
        void Pose()
        {
            float fright = Mathf.Clamp01(1f - scream / 2.6f);
            for (int i = 0; i < guests.Count; i++) Sit(guests[i], i, fright);
            victim.emote = 5;
            victim.hasLook = false;
            var v = victim.npc;
            v.lying = true;
            v.seat = 0.27f;
            v.seatLean = -52f;
            v.pain = step == 2 ? 1f : drilling * 0.35f;
            // the drill works close to the mouth
            nurse.npc.workAt = nurse.transform.InverseTransformPoint(victim.head.TransformPoint(0, 0.1f, 0.3f));
        }

        void Sit(Guest g, int i, float fright)
        {
            var rig = g.rig;
            rig.emote = 5;
            rig.expr = fright > 0.05f ? BodyArt.ExprShocked : BodyArt.ExprNeutral;
            var n = rig.npc;
            n.seat = 0.28f;
            n.seatLean = -8f;
            n.fright = fright;
            n.soreCheek = i == 1;
            if (scream > 3f && t > g.glance)
            {
                // the fish, the neighbour, nothing at all
                g.glance = t + R(3f, 8f);
                int k = r.Next(4);
                g.look = k < 2 ? new Vector3(0.8f, 1.05f, -3.6f) : k == 2 ? new Vector3(0, 1.4f, 3.5f) : new Vector3(-2.4f, 0.5f, -0.5f);
                n.tap = r.NextDouble() < 0.5 ? 1f : 0f;
            }
            rig.hasLook = true;
            rig.lookAt = root.TransformPoint(fright > 0f ? new Vector3(-2.3f, 1.5f, -4.6f) : g.look);
        }

        // ------------------------------------------------------------------ the drill
        void Whirr(bool near)
        {
            if (drill == null)
            {
                if (!near) return;
                if (whirr == null) whirr = MakeWhirr();
                var go = new GameObject("Drill");
                go.transform.SetParent(root, false);
                go.transform.localPosition = Locations.DentChair + new Vector3(0, 1.2f, -0.7f);
                drill = go.AddComponent<AudioSource>();
                drill.clip = whirr;
                drill.loop = true;
                drill.spatialBlend = 1f;
                drill.rolloffMode = AudioRolloffMode.Linear;
                drill.minDistance = 1f;
                drill.maxDistance = 13f;
                drill.dopplerLevel = 0;
            }
            bool on = near && drilling > 0.02f;
            if (on && !drill.isPlaying) drill.Play();
            else if (!on && drill.isPlaying) drill.Stop();
            // it sinks into the tooth: lower and angrier
            drill.pitch = Mathf.Lerp(0.55f, step == 2 ? 0.86f + Mathf.Sin(t * 9f) * 0.05f : 1.12f, drilling);
            drill.volume = 0.17f * drilling * Options.MasterVol * Options.SfxVol;
        }

        static AudioClip MakeWhirr()
        {
            const int SR = 22050, N = SR; // one second, every part of it fits a whole number of times
            var d = new float[N];
            for (int i = 0; i < N; i++)
            {
                float x = i / (float)SR * Mathf.PI * 2f;
                float wob = 1f + 0.12f * Mathf.Sin(x * 23f);
                d[i] = (Mathf.Sin(x * 1480f) * 0.42f + Mathf.Sin(x * 2960f + Mathf.Sin(x * 60f) * 0.8f) * 0.24f + Mathf.Sin(x * 4441f) * 0.1f
                    + Mathf.Sin(x * 370f) * 0.12f) * wob;
            }
            var c = AudioClip.Create("dentist", N, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
