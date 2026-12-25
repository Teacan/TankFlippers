using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Shrunk into a terrarium: walking about, bagging droppings, getting out, being hunted, bitten and one arm short.
    /// (-tf_test terra -tf_what stroll, pictures ts*)</summary>
    public static partial class TestBot
    {
        static IEnumerator TerraStroll()
        {
            var w = World.I;
            ulong me = NetBoot.LocalId;
            var np = NetPlayer.Local;
            var pc = PlayerController.I;
            var pt = PlayerTools.I;
            var old = FirstTank();
            var pos = old.v.transform.position;
            float yaw = old.v.transform.eulerAngles.y;
            foreach (var f in new List<FishRt>(w.fish.Values)) if (f.c == FC.Tank && f.cid == old.id) w.S_RemoveFish(f);
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == old.id) w.S_RemoveProp(p);
            int oid = old.id;
            Cmd(x => x.B(TF.Cmd.SellTank).I(oid));
            yield return new WaitForSeconds(0.5f);
            var t = w.S_SpawnTank(ItemDB.CustomSpec(ItemDB.PackSpec(1.2f, 0.7f, 0.6f, 0, 1, BackArt.TreeFern, 0, true), 1),
                w.root.InverseTransformPoint(pos), yaw - w.root.eulerAngles.y, 0, 0, Water.Land, 5, 0, true);
            int tid = t.id;
            foreach (var (pm, x, z) in new[] { (PM.TCorkTunnel, -0.3f, -0.1f), (PM.TWaterBowl, 0.34f, 0.08f) })
                w.S_SpawnProp(ItemDB.ByModel(pm).id, t.v.LocalToWorld(new Vector3(x, t.v.baseY, z)), t.v.transform.rotation, false, tid);
            var rng = new System.Random(4);
            for (int i = 0; i < 3; i++) w.SpawnMess(t, rng);
            w.Flush();
            World.TestAppetite = 0f;
            yield return Settle(t, "Leopard Gecko", 2);
            // ---- in
            yield return StrollIn(t);
            Bk("shrunk and in: state " + w.TinyState(me) + ", size " + np.scale.ToString("0.00") + ", inside " + Inside(t),
                w.TinyState(me) == World.TinyLand && np.scale < 0.12f && Inside(t));
            yield return Boot.Shot("ts00_in");
            // ---- on foot
            var from = pc.transform.position;
            float walked = 0, top = from.y;
            bool stays = true;
            for (int leg = 0; leg < 4; leg++)
            {
                pc.Teleport(pc.transform.position, yaw + 180f + leg * 90f, 4f);
                In.FakeMove = new Vector2(0, 1f);
                var last = pc.transform.position;
                for (float q = 0; q < 1.1f; q += Time.deltaTime)
                {
                    yield return null;
                    walked += Vector3.Distance(Flat(last), Flat(pc.transform.position));
                    last = pc.transform.position;
                    stays &= Inside(t);
                }
                In.FakeMove = Vector2.zero;
                if (leg == 1) yield return Boot.Shot("ts01_walk");
            }
            float ground = pc.transform.position.y;
            yield return PressKey(UnityEngine.InputSystem.Key.Space, 0f);
            for (float q = 0; q < 0.8f; q += Time.deltaTime)
            {
                top = Mathf.Max(top, pc.transform.position.y);
                yield return null;
            }
            Bk("walked " + (walked * 100f).ToString("0") + " cm, jumped " + ((top - ground) * 100f).ToString("0.0") + " cm, stayed inside "
                + stays, walked > 0.4f && top - ground > 0.03f && stays);
            // ---- droppings into the bag
            int all = w.Mess(tid), bagged = 0;
            string said = "";
            foreach (var p in new List<PropRt>(w.props.Values))
            {
                if (p.tank != tid || !ItemDB.IsJunk(p.def.id)) continue;
                var at = p.T.position;
                var side = t.v.LocalToWorld(new Vector3(0, t.v.baseY, 0)) - at;
                side.y = 0;
                var stand = at + (side.sqrMagnitude > 0.0004f ? side.normalized : t.v.transform.forward) * 0.09f;
                yield return TinyLook(stand + Vector3.up * NetPlayer.EyeH * pc.TinyS, at);
                yield return new WaitForSeconds(0.25f);
                said = pt.prompt;
                if (bagged == 0) yield return Boot.Shot("ts02_bag_it");
                yield return PressKey(UnityEngine.InputSystem.Key.E);
                if (!w.props.ContainsKey(p.id)) bagged++;
            }
            Bk("droppings bagged: " + bagged + " of " + all + " ('" + said + "')", all > 0 && bagged == all && w.Mess(tid) == 0);
            // ---- out again, in one piece
            In.FakeHold = UnityEngine.InputSystem.Key.R;
            yield return new WaitForSeconds(1.7f);
            In.FakeHold = UnityEngine.InputSystem.Key.None;
            yield return new WaitForSeconds(1.2f);
            Bk("out by [R]: state " + w.TinyState(me) + ", size " + np.scale.ToString("0.00") + ", hurt " + w.HurtLeft(me).ToString("0"),
                w.TinyState(me) == 0 && np.scale > 0.98f && w.HurtLeft(me) <= 0f && !Inside(t));
            // ---- lunch
            World.TestAppetite = 1f;
            yield return StrollIn(t);
            bool hunted = false;
            float wait = 0;
            for (; wait < 40f && w.HurtLeft(me) <= 0f; wait += Time.deltaTime)
            {
                foreach (var f in w.fish.Values) if (f.c == FC.Tank && f.cid == tid && f.a.mind != null && f.a.mind.hunt > 0f)
                {
                    pc.LookAtPoint(f.v.transform.position);
                    if (hunted) break;
                    hunted = true;
                    yield return null;
                    yield return Boot.Shot("ts03_hunted");
                    break;
                }
                yield return null;
            }
            float left = w.HurtLeft(me);
            yield return new WaitForSeconds(0.35f);
            yield return Boot.Shot("ts04_chomp");
            yield return new WaitForSeconds(1.3f);
            Bk("hunted " + hunted + ", bitten after " + wait.ToString("0.0") + " s: state " + w.TinyState(me) + ", size "
                + np.scale.ToString("0.00") + ", arm back in " + left.ToString("0") + " s",
                hunted && left > World.HurtTime - 2f && w.TinyState(me) == 0 && np.scale > 0.98f && !Inside(t));
            World.TestAppetite = 0f;
            Bk("arm off: view " + HurtView.Mine + ", face " + np.rig.hurt + ", left arm drawn " + ArmDrawn(np), HurtView.Mine && np.rig.hurt
                && !ArmDrawn(np));
            yield return new WaitForSeconds(1.5f);
            yield return Boot.Shot("ts05_stump");
            // (into the room, with the back to the tank)
            var room = t.v.transform.TransformPoint(new Vector3(0, 0, 2.2f));
            room.y = w.root.position.y;
            yield return LookFrom(room, room + t.v.transform.forward + Vector3.up * NetPlayer.EyeH);
            yield return StrollSelfie(np, "ts06_outside");
            // ---- and it grows back (the clock runs faster meanwhile)
            Time.timeScale = 8f;
            for (float q = 0; q < World.HurtTime + 4f && w.HurtLeft(me) > 0f; q += Time.deltaTime) yield return null;
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.5f);
            Bk("grown back: view " + HurtView.Mine + ", face " + np.rig.hurt + ", left arm drawn " + ArmDrawn(np), !HurtView.Mine
                && !np.rig.hurt && ArmDrawn(np));
            World.TestAppetite = -1f;
        }

        /// <summary>The shrink ray at the tank, like a player on their own does it.</summary>
        static IEnumerator StrollIn(TankRt t)
        {
            yield return HandsFree();
            yield return FaceTank(t, 0.8f, 0f);
            PlayerTools.I.SetTool(ToolId.Shrink);
            yield return new WaitForSeconds(0.6f);
            int id = t.id;
            Cmd(x => x.B(TF.Cmd.Tiny).B(1).U(NetBoot.LocalId).I(id).F(0));
            yield return new WaitForSeconds(1.4f);
        }

        static bool Inside(TankRt t)
        {
            var p = t.v.WorldToLocal(PlayerController.I.transform.position);
            var s = t.v.spec.size;
            return Mathf.Abs(p.x) < s.x * 0.5f && Mathf.Abs(p.z) < s.z * 0.5f && p.y > t.v.glassBottom - 0.02f && p.y < t.v.glassBottom + s.y;
        }

        static bool ArmDrawn(NetPlayer np)
        {
            foreach (var r in np.rig.armL.GetComponentsInChildren<Renderer>()) if (r.enabled) return true;
            return false;
        }

        /// <summary>The own body the way others see it.</summary>
        static IEnumerator StrollSelfie(NetPlayer np, string shot)
        {
            var cam = PlayerController.Cam;
            int mask = cam.cullingMask;
            Carry.ShowSelf = true;
            foreach (var r in np.rig.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            cam.cullingMask = mask | (1 << Layers.LocalPlayer);
            PlayerController.CamOverride = true;
            ViewModel.I.hideModel = true;
            var body = np.transform;
            PlayerController.CamPos = body.position + body.forward * 1.5f - body.right * 0.7f + Vector3.up * 1.45f;
            PlayerController.CamRot = Quaternion.LookRotation(body.position + Vector3.up * 1.05f - PlayerController.CamPos);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot(shot);
            PlayerController.CamOverride = false;
            ViewModel.I.hideModel = false;
            cam.cullingMask = mask;
            foreach (var r in np.rig.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            Carry.ShowSelf = false;
        }
    }
}
