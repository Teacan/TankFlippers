using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Terrarium families in your hands: the incubator (eggs in, dial, young ones out), and holding an animal out to a shy
    /// customer.</summary>
    public partial class PlayerTools
    {
        // ------------------------------------------------------------------ the incubator
        /// <summary>The incubator whose dial you are turning.</summary>
        int hatchId = -1;
        /// <summary>You are turning it right now (the mouse belongs to the dial).</summary>
        bool hatchHeld;

        void NestCmd(byte sub, int id, byte v = 0) => Cmd(w => w.B(TF.Cmd.Nest).B(sub).I(id).B(v));

        /// <summary>A nest in hand, an incubator in front of you.</summary>
        void EggsToIncubator(PropRt held)
        {
            var h = Hatchery.Of(aimProp);
            targetName = "Incubator";
            prompt = h.hatched ? "Occupied: take the young ones out first" : h.n > 0 ? "There are eggs in it already" : "[E] Put the eggs under the dome";
            if (h.n > 0 || !In.Down(Key.E)) return;
            NestCmd(0, aimProp.id);
            if (vm) vm.Grab();
        }

        /// <summary>Empty hands at the incubator.</summary>
        void LookAtIncubator(float dt, World world)
        {
            var p = aimProp;
            var h = Hatchery.Of(p);
            targetName = "Incubator";
            if (h.hatched)
            {
                prompt = "[E] Take the young ones out";
                prompt2 = "Hatched: " + World.Babies(h);
                if (In.Down(Key.E))
                {
                    NestCmd(2, p.id);
                    if (vm) vm.Grab();
                }
                return;
            }
            prompt = "[Hold LMB] and move the mouse: turn the dial";
            prompt2 = h.n == 0 ? "Empty. Eggs from your terrariums go in here   [F] Pick it up" : EggText(h) + "   [F] Pick it up";
            if (In.Down(Key.F) && !hatchHeld)
            {
                int id = p.id;
                Cmd(w => w.B(TF.Cmd.Hold).I(id));
                Sfx.Play(SfxId.Pick, 0.5f);
                if (vm) vm.Grab();
                return;
            }
            if (!In.LMBDown) return;
            hatchId = p.id;
            hatchHeld = true;
            dialTurn = 0;
            dialWas = h.dial;
            dialGood = h.n > 0 && h.Mood == 0;
        }

        static string EggText(Hatchery h)
        {
            string how = h.Mood == 0 ? "<color=#8cff5a>They wobble: just right</color>"
                : h.Off < 0 ? h.Mood == 1 ? "<color=#8fc8ff>They shiver a bit: warmer</color>" : "<color=#8fc8ff>They're freezing: much warmer!</color>"
                : h.Mood == 1 ? "<color=#ffb08a>They sweat a bit: cooler</color>" : "<color=#ff8a6a>They're boiling: much cooler!</color>";
            int left = h.NightsLeft;
            return Nests.Name(h.kids, h.n) + ", " + (left == 1 ? "hatch tomorrow" : left + " more nights") + ". " + how;
        }

        /// <summary>The dial follows the mouse as long as [LMB] is down.</summary>
        bool HatchDial(float dt)
        {
            if (!hatchHeld) return false;
            if (!World.I.props.TryGetValue(hatchId, out var p) || p.v == null || !In.LMB || p.holder != World.NoOne)
            {
                if (p != null) SendHatch(p);
                hatchHeld = false;
                return false;
            }
            var h = Hatchery.Of(p);
            aimProp = p;
            targetName = "Incubator";
            float to = Mathf.Round(Mathf.Clamp(dialWas + dialTurn * 0.4f, Hatchery.Min, Hatchery.Max) * 2f) * 0.5f;
            if (Mathf.Abs(to - h.dial) > 0.01f)
            {
                h.dial = to;
                p.count = h.Count;
                Sfx.Play(SfxId.Click, 0.35f, Mathf.Lerp(0.8f, 1.5f, Mathf.InverseLerp(Hatchery.Min, Hatchery.Max, to)));
                bool good = h.n > 0 && h.Mood == 0;
                if (good && !dialGood)
                {
                    Sfx.Play(SfxId.Ding, 0.45f);
                    var view = p.v.GetComponent<IncubatorView>();
                    if (view != null) Fx.Sparkle(view.Middle, 8);
                }
                dialGood = good;
            }
            prompt = h.dial.ToString("0.0") + " °C";
            prompt2 = h.n > 0 ? EggText(h) : "Nobody in there yet";
            dialSend -= dt;
            if (dialSend <= 0) SendHatch(p);
            return true;
        }

        void SendHatch(PropRt p)
        {
            dialSend = 0.2f;
            NestCmd(1, p.id, (byte)Mathf.RoundToInt((Hatchery.Of(p).dial - Hatchery.Min) * 2f));
        }

        // ------------------------------------------------------------------ shy customers
        float petSend;
        int petNpc = -1;
        /// <summary>You are holding somebody out to a customer (the arm goes forward).</summary>
        public bool Petting => petNpc >= 0;

        /// <summary>The glove in front of a customer who is looking for a friend.</summary>
        void ShyOffer(World world, int inHand, float dt)
        {
            var s = world.shy;
            if (s == null || !s.here || s.state >= 2 || aimNpc == null || aimNpc.id != s.npc) return;
            string want = Shy.Names[(int)s.want];
            if (inHand == 0)
            {
                prompt = "Dreams of " + want + ": take a calm one out of its terrarium";
                return;
            }
            var a = world.FishIn(FC.Net, (int)NetBoot.LocalId)[0];
            if (a.a.sp.critter == null || a.a.state == FishState.Dead) return;
            float far = Vector3.Distance(new Vector3(np.transform.position.x, 0, np.transform.position.z),
                new Vector3(aimNpc.transform.position.x, 0, aimNpc.transform.position.z));
            if (Shy.Of(a.a.sp) != s.want) prompt = "Dreams of " + want + ", not of this one";
            else if (far > World.PetReach) prompt = "Step closer. Slowly!";
            else
            {
                bool on = In.Key(Key.E);
                prompt = s.tense ? on ? "It tenses up: LET GO of [E]!" : "Wait until it has calmed down"
                    : on ? "Good. Stand still, and let go when it tenses up"
                    : s.nerves > 0.45f ? "Give it a moment to calm down"
                    : "[Hold E] Hold the " + a.a.sp.name + " out to them";
                prompt2 = a.a.sp.name + ": " + Shy.Temper(a.a.sp) + (prompt2.Length > 0 ? "   " + prompt2 : "");
                if (on)
                {
                    petNpc = s.npc;
                    if ((petSend -= dt) <= 0f)
                    {
                        petSend = 0.15f;
                        SendPet(true);
                    }
                    petSeen = Time.time;
                    return;
                }
            }
            StopPet();
        }

        float petSeen;

        void SendPet(int npc, bool on) => Cmd(w => w.B(TF.Cmd.Pet).I(npc).Bo(on));
        void SendPet(bool on) => SendPet(petNpc, on);

        void StopPet()
        {
            if (petNpc < 0) return;
            SendPet(false);
            petNpc = -1;
            petSend = 0;
        }

        /// <summary>Looked away, put the glove down, opened a menu: the animal comes back to you.</summary>
        void PetWatch() { if (petNpc >= 0 && Time.time - petSeen > 0.05f) StopPet(); }
    }
}
