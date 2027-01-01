using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Terrarium hands: the spray bottle (in the hotbar only where there is a terrarium) and the dry critter carrier.</summary>
    public partial class PlayerTools
    {
        float mistCd;

        /// <summary>What the prompts call this tank.</summary>
        public static string TankWord(TankRt t) => t.Viv ? "Vivarium"
            : t.Land ? "Terrarium"
            : t.Pen ? t.v.title
            : t.shop ? "Display tank"
            : t.v.spec.Pond ? "Pond"
            : "Tank";

        /// <summary>[Hold LMB] squirts about three times a second: every squirt is a bit of rain.</summary>
        bool MistUpdate(Vector3 origin, Vector3 dir, float dt)
        {
            mistCd -= dt;
            var cam = PlayerController.Cam.transform;
            bool near = aimTank != null && aimTank.v != null && aimTank.v.DistTo(origin) < 2.6f;
            if (aimTank != null)
            {
                targetName = TankWord(aimTank);
                prompt2 = TankInfo(aimTank);
                if (!aimTank.Land) prompt = "That one is wet enough already";
                else if (!near) prompt = "Step closer to the " + TankWord(aimTank).ToLowerInvariant();
                else
                {
                    World.I.ClimateWant(aimTank, out _, out _, out _, out _, out float h0, out float h1);
                    prompt = aimTank.hum < h0 ? "[Hold LMB] Spray: it's too dry in there"
                        : aimTank.hum > h1 + 2f ? "Damp enough. Let it dry a bit"
                        : "[Hold LMB] Spray (it's just right)";
                }
            }
            else if (aimPlayer != null && aimPlayer != np)
            {
                targetName = aimPlayer.PlayerName;
                prompt = "[LMB] Bad crew member! Psst";
            }
            else if (aimNpc != null) { targetName = aimNpc.npcName; prompt = "[LMB] Psst"; }
            if (!In.LMB) return false;
            if (mistCd > 0) return true;
            mistCd = 0.32f;
            if (vm) vm.Pump();
            var from = vm != null && vm.nozzle != null ? vm.nozzle.position : cam.position + cam.forward * 0.45f + cam.right * 0.12f;
            Squirt(from, dir);
            if (near && aimTank.Land)
            {
                int tid = aimTank.id;
                var at = aimPoint;
                Cmd(w => w.B(TF.Cmd.Mist).I(tid).V(at));
                var tv = aimTank.v;
                var c = tv.WorldToLocal(aimPoint);
                var inn = tv.Inner * 0.5f;
                c = new Vector3(Mathf.Clamp(c.x, -inn.x * 0.8f, inn.x * 0.8f), tv.baseY + tv.Inner.y * 0.55f,
                    Mathf.Clamp(c.z, -inn.z * 0.6f, inn.z * 0.6f));
                MistInside(tv, c);
            }
            else if (gagCd <= 0 && aimPlayer != null && aimPlayer != np && Vector3.Distance(origin, aimPlayer.transform.position) < 2.6f)
            {
                gagCd = 1.2f;
                ulong id = aimPlayer.OwnerClientId;
                Cmd(w => w.B(TF.Cmd.Shove).U(id).F(0.3f));
            }
            else if (gagCd <= 0 && aimNpc != null && Vector3.Distance(origin, aimNpc.transform.position) < 2.6f)
            {
                gagCd = 1.2f;
                NpcGag(aimNpc, NpcHit.Shove);
            }
            return true;
        }

        /// <summary>One squirt out of the nozzle (every screen).</summary>
        public static void Squirt(Vector3 from, Vector3 dir)
        {
            Fx.Mist(from + dir * 0.05f, dir * 1.5f, 5);
            Fx.Spray(from, dir * 2.6f, 3);
            Sfx.At(SfxId.Whoosh, from, 0.22f, Random.Range(2.1f, 2.4f));
        }

        /// <summary>The cloud on the other side of the glass, and drops that run off the leaves.</summary>
        public static void MistInside(TankView tv, Vector3 c)
        {
            for (int i = 0; i < 3; i++)
                Fx.Mist(tv.LocalToWorld(
                    c + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.05f, 0.1f), Random.Range(-0.08f, 0.05f))),
                    Vector3.down * 0.25f, 2);
            for (int i = 0; i < 2; i++)
                Fx.Drip(tv.LocalToWorld(c + new Vector3(Random.Range(-0.16f, 0.16f), 0, Random.Range(-0.1f, 0.1f))),
                    new Color(0.78f, 0.93f, 1f, 0.85f), 1);
        }

        /// <summary>The carrier in hand at a tank. True when it has something to say.</summary>
        void CarrierAtTank(PropRt held)
        {
            int n = World.I.CountFish(FC.Bucket, held.id);
            if (n == 0) { prompt = "The carrier is empty: grab somebody with the glove first"; return; }
            var who = World.I.FishIn(FC.Bucket, held.id)[0].a.sp;
            if (!aimTank.Land && aimTank.level > 0.05f)
            {
                prompt = "They can't swim! Take them to a terrarium";
                return;
            }
            prompt = "[E] Let " + (n == 1 ? "the " + who.name : "all " + n + " animals") + " out in here";
            int id = held.id, tid = aimTank.id;
            if (In.Down(Key.E))
            {
                Cmd(w => w.B(TF.Cmd.Bucket).B(1).I(id).I(tid));
                if (vm) vm.Kick(0.5f);
            }
        }

        // ------------------------------------------------------------------ the thermostat and the doors
        TankRt dialTank;
        float dialTurn, dialWas, dialSend;
        bool dialGood;

        /// <summary>The round dial at the top left of a terrarium: hold [LMB] and move the mouse until the needle sits in the
        /// green.</summary>
        bool DialUpdate(float dt)
        {
            var world = World.I;
            var t = dialTank;
            if (t == null)
            {
                if (aimTank == null || !aimTank.Land || aimTank.v == null || !aimTank.v.HasDoors || aimTank.doors) return false;
                if ((aimPoint - aimTank.v.GaugeWorld).magnitude > aimTank.v.GaugeRadius * 1.35f) return false;
                t = aimTank;
            }
            if (dialTank != null && (!In.LMB || t.v == null || !world.tanks.ContainsKey(t.id)))
            {
                SendDial(t);
                dialTank = null;
                return false;
            }
            targetName = "Thermostat";
            cardTank = t;
            var lamp = world.EquipIn(t, EquipType.Heater);
            bool any = world.ClimateWant(t, out _, out _, out float t0, out float t1, out _, out _);
            string wants = any ? "Perfect: " + Mathf.RoundToInt(t0) + (t1 - t0 > 1f ? "–" + Mathf.RoundToInt(t1) : "") + " °C"
                : "Nobody home yet";
            prompt2 = "Set to " + t.dial.ToString("0.#") + " °C, now " + Mathf.RoundToInt(t.temp) + " °C.   " + wants;
            if (lamp == null || lamp.broken)
            {
                prompt = lamp == null ? "No heat lamp on the lid: nothing to turn up" : "The heat lamp is broken: fix it first";
                return true;
            }
            prompt = "[Hold LMB] and move the mouse: turn the thermostat";
            if (dialTank == null)
            {
                if (!In.LMBDown) return true;
                dialTank = t;
                dialTurn = 0;
                dialWas = t.dial;
                dialGood = any && t.dial >= t0 && t.dial <= t1;
            }
            float to = Mathf.Round(Mathf.Clamp(dialWas + dialTurn * 0.4f, World.DialMin, World.DialMax) * 2f) * 0.5f;
            if (Mathf.Abs(to - t.dial) > 0.01f)
            {
                t.dial = to;
                Sfx.Play(SfxId.Click, 0.35f, Mathf.Lerp(0.8f, 1.5f, Mathf.InverseLerp(World.DialMin, World.DialMax, to)));
                bool good = any && to >= t0 && to <= t1;
                if (good && !dialGood)
                {
                    Sfx.Play(SfxId.Ding, 0.45f);
                    Fx.Sparkle(t.v.GaugeWorld, 8);
                }
                dialGood = good;
            }
            dialSend -= dt;
            if (dialSend <= 0) SendDial(t);
            return true;
        }

        void SendDial(TankRt t)
        {
            dialSend = 0.2f;
            int id = t.id;
            byte b = (byte)Mathf.RoundToInt(t.dial * 5f);
            Cmd(w => w.B(TF.Cmd.Dial).I(id).B(b));
        }

        /// <summary>[R] opens and shuts the doors of the terrarium you look at.</summary>
        void DoorOffer()
        {
            if (aimTank == null || !aimTank.Land || aimTank.v == null || !aimTank.v.HasDoors) return;
            prompt2 = (string.IsNullOrEmpty(prompt2) ? "" : prompt2 + "   ") + (aimTank.doors ? "[R] Shut the doors"
                : "[R] Open the doors");
            if (!In.Down(Key.R)) return;
            int id = aimTank.id;
            bool open = !aimTank.doors;
            Cmd(w => w.B(TF.Cmd.Door).I(id).Bo(open));
            if (vm) vm.Grab();
        }

        string CarrierText(PropRt c)
        {
            var l = World.I.FishIn(FC.Bucket, c.id);
            if (l.Count == 0) return "Empty: grab animals with the glove and put them in";
            var names = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var f in l) { names.TryGetValue(f.a.sp.name, out int k); names[f.a.sp.name] = k + 1; }
            string s = "";
            int shown = 0;
            foreach (var kv in names)
            {
                if (shown++ == 3) { s += ", ..."; break; }
                s += (s == "" ? "" : ", ") + (kv.Value > 1 ? kv.Value + "x " : "") + kv.Key;
            }
            return "Inside: " + s;
        }
    }
}
