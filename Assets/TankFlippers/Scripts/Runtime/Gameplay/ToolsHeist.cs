using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    // The heist's doors and doorbell: pick a lock ([Hold E], a scratch every half second the residents may hear), kick a
    // door in ([Hold F], loud), open / shut / unlock from inside ([E]), ring the bell ([E]) to lure someone out.
    public partial class PlayerTools
    {
        float pickT, kickT, pickTick;
        int pickDoor = -1, kickDoor = -1;
        public const float KickHold = 0.8f;

        /// <summary>Prompts and input while aiming at a heist door or the doorbell. True when it handled the aim.</summary>
        bool HeistAim(float dt, bool handsFull)
        {
            var st = aimStation;
            var w = World.I;
            if (st == null || w == null || (st.kind != IK.HeistDoor && st.kind != IK.Doorbell)) return false;
            if (st.kind == IK.Doorbell)
            {
                targetName = "Doorbell";
                prompt = "[E] Ring the doorbell";
                prompt2 = "Someone comes out to see who it was, and the front door stands open behind them";
                if (In.Down(Key.E))
                {
                    Cmd(x => x.B(TF.Cmd.Heist).B(2));
                    if (vm) vm.Kick(0.15f);
                }
                return true;
            }
            int i = st.id;
            if (i < 0 || i >= w.info.heistDoors.Count) return true;
            var d = w.info.heistDoors[i];
            byte s = i < w.night.doors.Count ? w.night.doors[i] : World.DoorLocked;
            var dp = w.root.TransformPoint(d.pos);
            bool outside = Vector3.Dot(np.transform.position - dp, w.root.TransformDirection(d.Out)) > 0;
            string name = d.front ? "front door" : "garden door";
            targetName = d.front ? "Front door" : "Garden door";
            byte di = (byte)i;
            if (s != World.DoorLocked || !outside) { pickT = 0; kickT = 0; }
            switch (s)
            {
                case World.DoorBroken:
                    prompt = "Kicked in: it won't close any more";
                    return true;
                case World.DoorOpen:
                    prompt = "[E] Close the " + name;
                    if (In.Down(Key.E))
                    {
                        Cmd(x => x.B(TF.Cmd.Heist).B(4).B(di));
                        if (vm) vm.Grab();
                    }
                    return true;
                case World.DoorShut:
                    prompt = "[E] Open the " + name;
                    if (In.Down(Key.E))
                    {
                        Cmd(x => x.B(TF.Cmd.Heist).B(4).B(di));
                        if (vm) vm.Grab();
                    }
                    return true;
            }
            // locked
            if (!outside)
            {
                prompt = "[E] Unlock and open the " + name;
                if (In.Down(Key.E))
                {
                    Cmd(x => x.B(TF.Cmd.Heist).B(4).B(di));
                    if (vm) vm.Grab();
                }
                return true;
            }
            float need = d.front ? World.PickFront : World.PickGarden;
            prompt = handsFull ? "Locked. Put it down to pick the lock"
                : "[Hold E] Pick the lock" + (d.front ? " (a stubborn deadbolt)" : "");
            prompt2 = "[Hold F] Kick it in: the whole house will hear it";
            // picking: quiet-ish, slow
            if (!handsFull && In.Key(Key.E))
            {
                if (pickDoor != i)
                {
                    pickDoor = i;
                    pickT = 0;
                    pickTick = 0;
                }
                if (pickT >= 0)
                {
                    pickT += dt;
                    pickTick -= dt;
                    holdProgress = Mathf.Clamp01(pickT / need);
                    if (pickTick <= 0)
                    {
                        pickTick = 0.5f;
                        Cmd(x => x.B(TF.Cmd.Heist).B(3).B(di));
                        if (vm) vm.Kick(0.05f);
                    }
                    if (pickT >= need)
                    {
                        pickT = -99;
                        holdProgress = 0;
                        Cmd(x => x.B(TF.Cmd.Heist).B(0).B(di));
                        if (vm) vm.Grab();
                    }
                }
            }
            else pickT = 0;
            // kicking: instant, loud
            if (In.Key(Key.F))
            {
                if (kickDoor != i) { kickDoor = i; kickT = 0; }
                if (kickT >= 0)
                {
                    kickT += dt;
                    holdProgress = Mathf.Max(holdProgress, Mathf.Clamp01(kickT / KickHold));
                    if (kickT >= KickHold)
                    {
                        kickT = -99;
                        holdProgress = 0;
                        Cmd(x => x.B(TF.Cmd.Heist).B(1).B(di));
                        if (vm) vm.Kick(0.8f);
                        CamShake.Add(0.45f);
                    }
                }
            }
            else kickT = 0;
            return true;
        }
    }
}
