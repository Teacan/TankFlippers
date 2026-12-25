using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Treatment jobs, the player's side: open the vet's case and take a remedy, examine the patients, give the remedy.</summary>
    public partial class PlayerTools
    {
        const float ExamineTime = 1.1f;

        /// <summary>Empty hands at the vet's case.</summary>
        void LookAtCase(in Aim aim)
        {
            var box = aimProp;
            int id = box.id;
            targetName = box.def.name;
            if (In.Down(Key.F))
            {
                Cmd(w => w.B(TF.Cmd.Vet).B(4).I(id));
                if (vm) vm.Kick(0.3f);
            }
            if (!World.CaseOpen(box))
            {
                prompt = "[F] Open the case";
                prompt2 = "[E] Pick it up and take it along";
                if (In.Down(Key.E))
                {
                    Cmd(w => w.B(TF.Cmd.Hold).I(id));
                    Sfx.Play(SfxId.Pick, 0.5f);
                    if (vm) vm.Grab();
                }
                return;
            }
            // you bend down to read the labels
            if (PlayerController.I != null) PlayerController.I.LeanTo = aimPoint;
            var view = box.v.GetComponent<VetCaseView>();
            int n = 0;
            float best = 0.075f;
            for (int i = 1; view != null && i < (int)Ailment.Count; i++)
            {
                if (!World.InCase(box, i)) continue;
                float miss = OffRay(aim, view.Spot(i));
                if (miss < best) { best = miss; n = i; }
            }
            if (n == 0)
            {
                prompt = "Look at a bottle to take it out";
                prompt2 = "The chart in the lid says which one is for what   [F] Close the case";
                return;
            }
            view.looked = n;
            var d = Ailments.Get((Ailment)n);
            targetName = d.brew;
            prompt = "[E] Take the " + d.C + d.brew + "</color>";
            prompt2 = "For " + Ailments.Word(d.who, 2) + " with " + d.name.ToLowerInvariant() + "   [F] Close the case";
            if (In.Down(Key.E))
            {
                byte k = (byte)n;
                Cmd(w => w.B(TF.Cmd.Vet).B(1).I(id).B(k));
                if (vm) vm.Grab();
            }
        }

        /// <summary>How far a point is from the line of sight, in metres (huge if it is behind you or out of reach).</summary>
        static float OffRay(in Aim aim, Vector3 p)
        {
            float along = Vector3.Dot(p - aim.origin, aim.dir);
            return along <= 0 || along > aim.reach + 0.3f ? 99f : Vector3.Distance(aim.origin + aim.dir * along, p);
        }

        /// <summary>Empty hands at a tank with patients nobody has looked at yet.</summary>
        bool Examine(float dt, World world, TankRt t)
        {
            var ill = world.Patients(FC.Tank, t.id, out int all, out int unseen, out _, out _);
            if (ill == Ailment.None || unseen == 0) return false;
            string who = all + " " + Ailments.Word(Ailments.Get(ill).who, all);
            prompt = "[Hold E] Examine the patients";
            prompt2 = who + (all == 1 ? " doesn't" : " don't") + " look well";
            cardTank = t;
            foreach (var f in world.fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.Sick) f.v.glow = 0.45f;
            if (!In.Key(Key.E))
            {
                eHold = 0;
                holdProgress = 0;
                return true;
            }
            if (eHoldProp != -7 - t.id) { eHoldProp = -7 - t.id; eHold = 0; }
            eHold += dt;
            holdProgress = Mathf.Max(0, eHold / ExamineTime);
            if (eHold >= ExamineTime)
            {
                int tid = t.id;
                Cmd(w => w.B(TF.Cmd.Vet).B(0).B((byte)FC.Tank).I(tid));
                eHold = -99;
                holdProgress = 0;
            }
            return true;
        }

        /// <summary>One line under the prompt: what the patients in this tank still need.</summary>
        static string VetText(World world, TankRt t)
        {
            var ill = world.Patients(FC.Tank, t.id, out int all, out int unseen, out int waiting, out int well);
            if (ill == Ailment.None) return "";
            var d = Ailments.Get(ill);
            if (unseen > 0) return all + " patients: examine them with empty hands [Hold E]";
            if (well == all) return "Everybody is healthy again";
            bool gone = world.CauseGone(t, ill);
            if (waiting > 0)
                return d.name + ": " + (all == 1 ? "it " : d.who == Patient.Fish ? "they " : waiting + " of " + all + " still ")
                    + (all == 1 || waiting == 1 && d.who != Patient.Fish ? "needs the " : "need the ")
                    + d.C + d.brew + "</color>" + (gone ? "" : ", then " + d.todo);
            return gone ? "Getting better..." : d.stuck;
        }

        /// <summary>Holding a remedy at the case, a tank, a bucket or a carrier. True = nothing else to do with it here.</summary>
        bool RemedyUpdate(PropRt held, in Aim aim, World world)
        {
            var brew = Ailments.CuredBy(held.def.model);
            if (brew == Ailment.None) return false;
            var d = Ailments.Get(brew);
            int id = held.id;
            if (aimProp != null && aimProp.def.model == PM.VetCase && aimProp.holder == World.NoOne)
            {
                int box = aimProp.id;
                bool open = World.CaseOpen(aimProp);
                prompt = open ? "[E] Put the " + d.brew + " back" : "[F] Open the case";
                if (open ? In.Down(Key.E) : In.Down(Key.F)) Cmd(w => w.B(TF.Cmd.Vet).B((byte)(open ? 2 : 4)).I(box));
                return true;
            }
            var c = FC.Tank;
            int cid = aimTank != null ? aimTank.id : -1;
            if (aimProp != null && ItemDB.IsBucket(aimProp.def.model) && aimProp.holder == World.NoOne)
            {
                c = FC.Bucket;
                cid = aimProp.id;
            }
            if (cid < 0) return false;
            cardTank = c == FC.Tank ? aimTank : null;
            prompt2 = (c == FC.Tank ? VetText(world, aimTank) : "") + "   [G] Drop";
            if (world.Patients(c, cid, out int all, out _, out int waiting, out _) == brew && waiting == 0)
            {
                prompt = all == 1 ? "This patient has had its " + d.brew : "Everybody has had the " + d.brew;
                return true;
            }
            FishRt one = null;
            if (d.who == Patient.Fish)
            {
                if (c == FC.Tank && aimTank.Dry)
                {
                    prompt = "That goes into water. There is none in here.";
                    return true;
                }
                prompt = "[E] Give the " + d.C + d.brew + "</color> to the whole " + (c == FC.Tank ? "tank" : "bucket");
            }
            else
            {
                one = PatientNear(world, c, cid, aim);
                if (one == null) { prompt = "Aim at the animal you want to treat"; return true; }
                one.v.glow = 1f;
                prompt = "[E] Give the " + d.C + d.brew + "</color> to the " + one.a.sp.name;
            }
            if (In.Down(Key.E))
            {
                int uid = one != null ? one.a.uid : -1;
                Cmd(w => w.B(TF.Cmd.Vet).B(3).I(id).B((byte)c).I(cid).I(uid));
                if (vm) vm.Kick(0.45f);
            }
            return true;
        }

        /// <summary>The land animal nearest to the crosshair; patients that still wait for their remedy first. Generous: they
        /// move.</summary>
        static FishRt PatientNear(World world, FC c, int cid, in Aim aim)
        {
            FishRt best = null;
            float bs = 1e9f;
            foreach (var f in world.fish.Values)
            {
                if (f.c != c || f.cid != cid || f.a.state == FishState.Dead || f.a.sp.critter == null || f.v == null) continue;
                bool waits = f.Sick && !f.dosed;
                if (waits) f.v.glow = Mathf.Max(f.v.glow, 0.35f);
                float miss = c == FC.Tank ? OffRay(aim, f.v.transform.position + Vector3.up * 0.02f) : 0f;
                if (miss > 0.4f) continue;
                miss += waits ? 0f : 0.25f;
                if (miss < bs) { bs = miss; best = f; }
            }
            return best;
        }
    }
}
