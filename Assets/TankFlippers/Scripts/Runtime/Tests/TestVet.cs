using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Treatment jobs (docs/VET.md): -tf_test vet (-tf_from 1 -tf_to 6 = which illnesses): when they turn up, then one whole job
    /// per illness with the crosshair and the keys. Two players: TF_MODE=vet Tools/lan.sh.</summary>
    public static partial class TestBot
    {
        public static IEnumerator Vet()
        {
            backsOk = true;
            Options.Name = "Tester";
            Options.Char = TestChar(2);
            Session.Delete(9);
            Session.Host(9, false);
            yield return WaitGame();
            World.I.TestHoldNpc = true;
            Meta.I.tutorialDone = true;
            int from = int.Parse(Boot.Arg("from", "1")), to = int.Parse(Boot.Arg("to", "6"));
            if (from == 1) yield return VetBoard();
            Meta.I.xp = 20000;
            Meta.I.story |= 7 * 1024;
            World.I.S_Meta();
            for (int i = from; i <= to; i++) yield return VetJob((Ailment)i);
            Log(backsOk ? "VET OK" : "VET FAIL");
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Which level brings which jobs, and are all of them possible.</summary>
        static IEnumerator VetBoard()
        {
            var m = Meta.I;
            int story = m.story, xp = m.xp, day = m.day;
            m.xp = 6500;
            int early = 0;
            for (int i = 0; i < 60; i++)
            {
                Jobs.GenerateBoard(m, new System.Random(i));
                foreach (var j in m.board) if (j.Ill != Ailment.None) early++;
            }
            Bk("level " + m.Level + ": " + early + " treatment jobs on 60 boards", m.Level == 7 && early == 0);
            World.I.S_Meta();
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.GoPublic(1);
            yield return new WaitForSeconds(0.5f);
            foreach (var s in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>()) s.verticalNormalizedPosition = 0f;
            yield return new WaitForSeconds(0.3f);
            yield return Boot.Shot("vt_locked");
            Phone.I.Close();
            for (int k = 0; k < 3; k++)
            {
                m.xp = new[] { 6600, 9000, 12000 }[k];
                int msgs = m.inbox.Count;
                Jobs.GenerateBoard(m, new System.Random(k + 5));
                int hit = 0, off = 0, days = 0;
                foreach (var j in m.board) if (j.Ill != Ailment.None && (int)Ailments.Get(j.Ill).who == k) hit++;
                bool letter = m.inbox.Count > msgs;
                for (int i = 0; i < 100; i++)
                {
                    Jobs.GenerateBoard(m, new System.Random(i * 7 + k));
                    foreach (var j in m.board)
                    {
                        if (j.Ill == Ailment.None) continue;
                        days++;
                        if ((int)Ailments.Get(j.Ill).who > k) off++;
                    }
                }
                Bk("level " + m.Level + ": letter " + letter + ", " + hit + " new kind on the first board, " + days
                    + " on 100 more, too early " + off,
                    m.Level == VetJobs.Levels[k] && letter && hit == 1 && days > 50 && days < 100 && off == 0);
            }
            // every offer must have patients
            int bad = 0, viv = 0, scapes = 0;
            var pay = new Vector2(99999, 0);
            for (int i = 0; i < 600; i++)
            {
                var j = VetJobs.Make(i % 3, new System.Random(i), 8 + i % 6);
                var d = Ailments.Get(j.Ill);
                pay = new Vector2(Mathf.Min(pay.x, j.pay), Mathf.Max(pay.y, j.pay));
                if (j.Viv) viv++;
                if (Scapes.For(j) >= 0) scapes++;
                bool ok = (int)d.who == i % 3 && Jobs.Order(j)[0] == (int)Task.Treat && j.Viv == (i % 3 == 2)
                    && (j.water == Water.Fresh) == (i % 3 == 0)
                    && Locations.Def(j.loc).level <= 8 + i % 6 && !j.Night;
                if (i % 3 == 2)
                {
                    int n = 0;
                    foreach (var who in Scapes.All[Scapes.For(j)].fish) if (Ailments.Fits(j.Ill, FishDB.ByName(who))) n++;
                    ok &= n > 0;
                }
                if (!ok)
                {
                    bad++;
                    if (bad < 4) Log("odd offer " + i + ": " + j.Ill + " loc " + j.loc + " viv " + j.Viv + " water " + j.water);
                }
            }
            Bk("600 offers, " + bad + " impossible, " + viv + " vivariums, " + scapes + " finished landscapes, $" + pay.x + " to $" + pay.y,
                bad == 0);
            string news = VetJobs.News(7, 9);
            Bk("level-up news from 7 to 9: " + news.Replace('\n', ' '),
                news.Contains("aquariums") && news.Contains("terrariums") && !news.Contains("vivariums"));
            m.xp = xp;
            m.story = story;
            m.day = day;
        }

        /// <summary>Look at a point from a spot on the floor, from where the eye really ends up.</summary>
        static IEnumerator AimAt(Vector3 stand, Vector3 target)
        {
            yield return LookFrom(stand, target);
            // (something in the way pushes you aside: aim again from where you really are)
            for (int i = 0; i < 4; i++)
            {
                var cam = PlayerController.Cam.transform;
                if (Vector3.Angle(cam.forward, target - cam.position) < 0.7f) break;
                var body = PlayerController.I.transform.position;
                yield return LookFrom(body, target - (cam.position - body - Vector3.up * NetPlayer.EyeH));
            }
        }

        /// <summary>A free spot to stand at the vet's case: in front of it, or as far round as the other deliveries make you go.</summary>
        static Vector3 AtCase(PropRt box)
        {
            var f = box.T.forward;
            f.y = 0;
            f = f.normalized * 0.75f;
            var first = Vector3.zero;
            for (int i = 0; i < 12; i++)
            {
                var s = box.T.position + Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 30f, 0) * f;
                s.y = World.I.root.position.y + 0.02f;
                if (i == 0) first = s;
                bool free = true;
                Vector3 feet = s + Vector3.up * 0.45f, head = s + Vector3.up * 1.4f;
                foreach (var c in Physics.OverlapCapsule(feet, head, 0.34f, ~0, QueryTriggerInteraction.Ignore))
                    if (c.GetComponentInParent<NetPlayer>() == null) free = false;
                if (free) return s;
            }
            return first;
        }

        static string VetState(World w, TankRt t)
        {
            var ill = w.Patients(FC.Tank, t.id, out int all, out int unseen, out int waiting, out int well);
            return ill + ": " + all + " patients, unseen " + unseen + ", waiting " + waiting + ", well " + well;
        }

        static IEnumerator VetJob(Ailment ill)
        {
            var w = World.I;
            var pt = PlayerTools.I;
            var d = Ailments.Get(ill);
            string tag = "vt" + (int)ill + "_";
            var rng = new System.Random(40 + (int)ill + int.Parse(Boot.Arg("seed", "0")));
            var j = VetJobs.Make((int)d.who, rng, 11, ill, int.Parse(Boot.Arg("loc", ill == Ailment.Bone ? "1" : "0")));
            Meta.I.board.Insert(0, j);
            w.S_Meta();
            Phone.Open();
            yield return new WaitForSeconds(0.3f);
            Phone.I.GoPublic(1);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot(tag + "0_offer");
            Phone.I.Close();
            Log("==== " + d.name + ": " + j.title + " at " + Locations.Def(j.loc).name + ", $" + j.pay + ", scape " + Scapes.For(j) + " / "
                + j.blurb);
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.8f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4f);
            HUD.CloseAllPopups();
            w = World.I;
            pt = PlayerTools.I;
            w.TestHoldNpc = true;
            pt.SetTool(ToolId.Hands);
            float P(Task t) => Meta.I.prog[(int)t];
            string Prog()
            {
                string s = "";
                foreach (int t in Jobs.Order(j))
                    s += Jobs.TaskShortName(t, j.loc, j.water) + " " + Mathf.RoundToInt(P((Task)t) * 100) + "%, ";
                return s;
            }
            int cured0 = Meta.I.Get(Stat.Cured);
            var sick = new List<TankRt>();
            foreach (var t in w.tanks.Values)
            {
                if (w.Patients(FC.Tank, t.id, out int all, out _, out _, out _) == ill && all > 0) sick.Add(t);
                Log("tank " + t.id + ": " + w.CountFish(FC.Tank, t.id) + " animals, " + VetState(w, t) + ", murk " + t.murk.ToString("0.00")
                    + (t.Land ? ", " + Clim(t) : ""));
            }
            var box = FindProp(p => p.def.model == PM.VetCase);
            Bk("arrived: " + sick.Count + " of " + w.tanks.Count + " tanks with patients, the case is " + (box != null ? "here" : "MISSING")
                + ", " + Prog()
                + "done " + Mathf.RoundToInt(w.JobCompletion() * 100) + "%",
                sick.Count > 0 && box != null && w.JobCompletion() < 0.4f && P(Task.Treat) < 0.01f);
            if (sick.Count == 0 || box == null) yield break;
            // ---- the patients
            yield return VetPics(sick[0], tag + "1");
            // ---- the case: [F] opens it
            int id = box.id;
            yield return AimAt(AtCase(box), box.T.position + Vector3.up * 0.1f);
            string shut = pt.prompt;
            yield return PressKey(UnityEngine.InputSystem.Key.F);
            Bk("the case: '" + shut + "', open " + World.CaseOpen(box), World.CaseOpen(box));
            yield return new WaitForSeconds(0.9f);
            var view = box.v.GetComponent<VetCaseView>();
            if (ill == Ailment.Ich) yield return Boot.Shot(tag + "2_case");
            // ---- the wrong one first
            var wrong = (Ailment)(((int)ill) % ((int)Ailment.Count - 1) + 1);
            yield return TakeRemedy(box, view, wrong);
            var held = w.HeldBy(NetBoot.LocalId);
            Bk("took the " + (held != null ? held.def.name : "nothing"), held != null && held.def.id == ItemDB.Remedy(wrong));
            var t0 = sick[0];
            yield return FaceTank(t0, 0.7f, 0f);
            string pr = pt.prompt;
            yield return PressKey(UnityEngine.InputSystem.Key.E);
            w.Patients(FC.Tank, t0.id, out _, out int un, out int wait, out _);
            Bk("the wrong medicine: '" + pr + "', still waiting " + wait, wait > 0);
            yield return AimAt(AtCase(box), box.T.position + Vector3.up * 0.1f);
            pr = pt.prompt;
            yield return PressKey(UnityEngine.InputSystem.Key.E);
            Bk("put it back: '" + pr + "'", w.HeldBy(NetBoot.LocalId) == null && World.InCase(box, (int)wrong));
            yield return HandsFree();
            // ---- the examination
            foreach (var t in sick)
            {
                yield return FaceTank(t, 0.7f, 0f);
                pr = pt.prompt;
                In.FakeHold = UnityEngine.InputSystem.Key.E;
                yield return new WaitForSeconds(0.6f);
                if (t == t0 && ill == Ailment.Shed) yield return Boot.Shot(tag + "3_examine");
                yield return new WaitForSeconds(1f);
                In.FakeHold = UnityEngine.InputSystem.Key.None;
                w.Patients(FC.Tank, t.id, out _, out un, out _, out _);
                Bk("examined: '" + pr + "', unseen " + un, un == 0 && pr.Contains("Examine"));
                if (t == t0) yield return Boot.Shot(tag + "4_diagnosis");
                HUD.CloseAllPopups();
            }
            // ---- the right one
            yield return AimAt(AtCase(box), box.T.position + Vector3.up * 0.1f);
            yield return TakeRemedy(box, view, ill);
            held = w.HeldBy(NetBoot.LocalId);
            Bk("took the " + (held != null ? held.def.name : "nothing"), held != null && held.def.id == ItemDB.Remedy(ill));
            foreach (var t in sick)
            {
                int presses = 0;
                for (; presses < 25; presses++)
                {
                    w.Patients(FC.Tank, t.id, out _, out _, out wait, out _);
                    if (wait == 0) break;
                    FishRt who = null;
                    foreach (var f in w.fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.Sick && !f.dosed)
                    {
                        who = f;
                        break;
                    }
                    if (d.who == Patient.Fish) yield return FaceTank(t, 0.7f, 0f);
                    else
                    {
                        var lp = t.v.WorldToLocal(who.v.transform.position);
                        var stand = t.v.transform.TransformPoint(new Vector3(lp.x, 0, t.v.spec.size.z * 0.5f + 0.6f));
                        stand.y = w.root.position.y;
                        yield return LookFrom(stand, who.v.transform.position);
                    }
                    pr = pt.prompt;
                    if (presses == 0 && t == t0) yield return Boot.Shot(tag + "5_give");
                    In.FakeKey = UnityEngine.InputSystem.Key.E;
                    In.FakeKeyFrame = Time.frameCount + 1;
                    yield return new WaitForSeconds(0.3f);
                    if (presses == 0 && t == t0) yield return Boot.Shot(tag + "6_given");
                }
                w.Patients(FC.Tank, t.id, out int all, out _, out wait, out _);
                Bk("tank " + t.id + " treated with " + presses + " presses ('" + pr + "'), waiting " + wait,
                    wait == 0 && presses <= all + 6);
            }
            yield return HandsFree();
            Log("after the medicine: " + Prog());
            // ---- does it stop at 60 % while the cause is there?
            bool gone = w.CauseGone(t0, ill);
            float s0 = Time.time;
            yield return WaitFor(() => MinCure(w, t0) >= World.DoseOnly - 0.01f, 40f);
            float took = Time.time - s0;
            yield return new WaitForSeconds(2f);
            Bk("the cause " + (gone ? "is gone" : "is still there") + ": cure " + MinCure(w, t0).ToString("0.00") + " after "
                + took.ToString("0") + " s",
                gone || Mathf.Abs(MinCure(w, t0) - World.DoseOnly) < 0.02f);
            yield return FaceTank(t0, 0.8f, 0f);
            yield return Boot.Shot(tag + "7_stuck");
            Log("line at the tank: '" + pt.prompt2 + "'");
            // ---- the cause
            foreach (var t in new List<TankRt>(w.tanks.Values)) yield return PutRight(w, t, j);
            yield return WaitFor(() => w.JobCompletion() > 0.99f, 60f);
            foreach (var t in sick) Log("tank " + t.id + ": " + VetState(w, t) + ", cause gone " + w.CauseGone(t, ill));
            yield return VetPics(t0, tag + "8");
            Bk("end: " + Prog() + "done " + Mathf.RoundToInt(w.JobCompletion() * 100) + "%", w.JobCompletion() > 0.99f);
            int money = Meta.I.money, cured;
            Cmd(x => x.B(TF.Cmd.Travel).I(0));
            yield return new WaitForSeconds(4f);
            yield return Boot.Shot(tag + "9_paid");
            cured = Meta.I.Get(Stat.Cured) - cured0;
            Bk("home (" + World.I.locId + "), earned $" + (Meta.I.money - money) + ", cured " + cured,
                World.I.locId == 0 && Meta.I.money > money && cured > 0
                    && FindProp(p => Ailments.IsVets(p.def.model)) == null);
            HUD.CloseAllPopups();
        }

        static float MinCure(World w, TankRt t)
        {
            float m = 1f;
            foreach (var f in w.fish.Values)
                if (f.c == FC.Tank && f.cid == t.id && f.ill != Ailment.None && f.a.state != FishState.Dead) m = Mathf.Min(m, f.cure);
            return m;
        }

        static IEnumerator TakeRemedy(PropRt box, VetCaseView view, Ailment a)
        {
            yield return AimAt(AtCase(box), view.Spot((int)a));
            string s = PlayerTools.I.prompt;
            if (a == Ailment.Bone || a == Ailment.Fungus)
            {
                yield return new WaitForSeconds(0.3f);
                yield return Boot.Shot("vt_take" + (int)a);
            }
            yield return PressKey(UnityEngine.InputSystem.Key.E);
            Log("in the case: '" + s + "' from " + (PlayerController.I.transform.position - box.T.position).ToString("0.00"));
        }

        /// <summary>The patients: the whole tank, then the worst one close up, from the side.</summary>
        static IEnumerator VetPics(TankRt t, string shot)
        {
            var w = World.I;
            yield return FaceTank(t, Mathf.Max(0.75f, t.v.spec.size.x * 0.5f), 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot(shot + "_tank");
            FishRt f = null;
            foreach (var g in w.fish.Values)
                if (g.c == FC.Tank && g.cid == t.id && g.ill != Ailment.None && g.a.state != FishState.Dead
                    && (f == null || g.a.sp.length > f.a.sp.length))
                    f = g;
            if (f == null) yield break;
            foreach (var p in t.v.panes) if (p != null) p.gameObject.SetActive(false);
            var cam = PlayerController.Cam;
            bool on = PlayerController.I.enabled;
            PlayerController.I.enabled = false;
            float len = Mathf.Max(0.05f, f.a.sp.length);
            for (int i = 0; i < 2; i++)
            {
                var at = f.v.transform.position;
                var dir = (t.v.transform.forward * -0.9f + Vector3.down * (i == 0 ? 0.25f : 0.7f) + t.v.transform.right * 0.3f).normalized;
                cam.transform.position = at - dir * Mathf.Clamp(len * 2.1f, 0.12f, 1.2f);
                cam.transform.rotation = Quaternion.LookRotation(dir);
                yield return Boot.Shot(shot + "_close" + i);
            }
            cam.transform.localPosition = Vector3.zero; // (back into the player's head)
            cam.transform.localRotation = Quaternion.identity;
            PlayerController.I.enabled = on;
            foreach (var p in t.v.panes) if (p != null) p.gameObject.SetActive(true);
        }

        /// <summary>Everything else there is to do in this tank, the short way (other tests do it by hand).</summary>
        static IEnumerator PutRight(World w, TankRt t, JobOffer j)
        {
            int tid = t.id;
            yield return FaceTank(t, 0.8f, 0f);
            if (j.Has(Task.Equip)) foreach (var p in new List<PropRt>(w.props.Values))
                if (p.def.cat == ItemCat.Equipment && p.tank == tid && p.broken)
                {
                    int id = p.id;
                    var slot = p.def.equip;
                    Cmd(x => x.B(TF.Cmd.Unmount).I(id));
                    yield return new WaitForSeconds(0.3f);
                    yield return HandsFree();
                    foreach (var b in new List<PropRt>(w.props.Values)) if (b.def.id == ItemDB.Package)
                    {
                        int bid = b.id;
                        PlayerController.I.Teleport(b.T.position + new Vector3(0, 0, 0.8f), 180, 30);
                        yield return new WaitForSeconds(0.15f);
                        Cmd(x => x.B(TF.Cmd.Open).I(bid).F(0));
                        yield return new WaitForSeconds(0.3f);
                    }
                    yield return FaceTank(t, 0.8f, 0f);
                    var fresh = FindProp(q => q.def.cat == ItemCat.Equipment && q.def.equip == slot && q.tank < 0 && !q.broken);
                    if (fresh == null) { Bk("no new " + slot + " anywhere", false); continue; }
                    int nid = fresh.id;
                    w.TestPut(fresh, PlayerController.I.transform.position + Vector3.right * 0.4f);
                    Cmd(x => x.B(TF.Cmd.Hold).I(nid));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(x => x.B(TF.Cmd.Install).I(nid).I(tid));
                    yield return new WaitForSeconds(0.3f);
                    Bk("new " + fresh.def.name + " in tank " + fresh.tank, fresh.tank == tid);
                    yield return HandsFree();
                }
            if (j.Has(Task.WaterChange) && !t.Dry && t.murk > World.ClearWater)
            {
                float m0 = t.murk;
                int rounds = 0;
                for (; rounds < 5 && t.murk > World.ClearWater; rounds++)
                {
                    for (float q = 0; q < 6f && t.level > 0.45f; q += 0.1f)
                    {
                        Cmd(x => x.B(TF.Cmd.Water).I(tid).F(-0.05f).B((byte)Water.Fresh));
                        yield return new WaitForSeconds(0.1f);
                    }
                    yield return Fill(t, false, 0.95f);
                    yield return FaceTank(t, 0.8f, 0f);
                }
                Bk("water changed " + rounds + "x: murk " + m0.ToString("0.00") + " to " + t.murk.ToString("0.00") + ", level "
                    + t.level.ToString("0.00"),
                    t.murk <= World.ClearWater);
            }
            foreach (var p in new List<PropRt>(w.props.Values)) if (p.tank == tid && ItemDB.IsJunk(p.def.id)) w.S_RemoveProp(p);
            for (int i = 0; i < 4; i++) if (t.v.panes[i] != null)
            {
                t.v.panes[i].ClearLayer(0);
                t.v.panes[i].ClearLayer(1);
            }
            if (t.v.gravel != null) t.v.gravel.ClearLayer(-1);
            if (t.v.backDirt != null) t.v.backDirt.ClearLayer(-1);
            foreach (var p in w.props.Values) if (p.tank == tid && p.v.dirt != null) p.v.dirt.ClearLayer(-1);
            if (!t.Land || !j.Has(Task.Climate)) yield break;
            w.ClimateWant(t, out _, out float wh, out _, out _, out _, out _);
            for (int i = 0; i < 40 && t.hum < wh; i++)
            {
                var at = t.v.LocalToWorld(new Vector3(0, t.v.baseY + 0.1f, 0));
                Cmd(x => x.B(TF.Cmd.Mist).I(tid).V(at));
                yield return new WaitForSeconds(0.1f);
            }
        }

        // ---------------- two players: the host is at the job already when the guest joins; the guest opens the case, examines, treats
        static string VetSums(World w)
        {
            string s = "";
            foreach (var t in w.tanks.Values) s += t.id + " " + VetState(w, t) + " | ";
            long k = 0;
            foreach (var f in w.fish.Values)
                k += f.a.uid * (((int)f.ill + 1) * 7 + (f.examined ? 3 : 0) + (f.dosed ? 5 : 0)) + (f.Sick ? 100 : 0);
            var box = FindProp(p => p.def.model == PM.VetCase);
            return s + k + " case " + (box != null ? box.count : -1) + " props " + w.props.Count;
        }

        public static IEnumerator VetHost()
        {
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            Meta.I.xp = 20000;
            Meta.I.story |= 7 * 1024;
            Meta.I.board.Insert(0, VetJobs.Make(2, new System.Random(3), 11, Ailment.RedLeg));
            World.I.S_Meta();
            yield return new WaitForSeconds(0.3f);
            Cmd(x => x.B(TF.Cmd.AcceptJob).I(0));
            yield return new WaitForSeconds(0.5f);
            Cmd(x => x.B(TF.Cmd.Travel).I(1));
            yield return new WaitForSeconds(4f);
            var w = World.I;
            w.TestHoldNpc = true;
            HUD.CloseAllPopups();
            float t0 = 0;
            while (NetPlayer.All.Count < 2 && t0 < 60) { t0 += Time.deltaTime; yield return null; }
            var box = FindProp(p => p.def.model == PM.VetCase);
            yield return AimAt(AtCase(box) + box.T.right * 1.1f + box.T.forward * 0.5f, box.T.position);
            t0 = 0;
            while (!World.CaseOpen(box) && t0 < 40f) { t0 += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot("vh0_case");
            TankRt t = null;
            foreach (var q in w.tanks.Values) if (w.Patients(FC.Tank, q.id, out int n, out _, out _, out _) != Ailment.None && n > 0) t = q;
            yield return FaceTank(t, 1.6f, 0f, 0.9f);
            t0 = 0;
            int left = 1;
            while (left > 0 && t0 < 60f)
            {
                t0 += Time.deltaTime;
                w.Patients(FC.Tank, t.id, out _, out _, out left, out _);
                yield return null;
            }
            yield return Boot.Shot("vh1_treated");
            yield return WaitFor(() => MinCure(w, t) >= World.DoseOnly - 0.01f, 40f);
            yield return new WaitForSeconds(3f);
            Log("host: " + VetState(w, t) + (left == 0 && MinCure(w, t) > 0.5f ? "  VETHOST OK" : "  VETHOST FAIL"));
            Log("host sums " + VetSums(w));
            yield return new WaitForSeconds(4f);
            Session.Leave(false);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        public static IEnumerator VetJoin()
        {
            Options.Name = "ClientCleo";
            Options.Char = TestChar(1);
            yield return new WaitForSeconds(16f);
            Session.Join("127.0.0.1");
            yield return WaitGame(40);
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            var w = World.I;
            var pt = PlayerTools.I;
            pt.SetTool(ToolId.Hands);
            var ill = Meta.I.job != null ? Meta.I.job.Ill : Ailment.None;
            var box = FindProp(p => p.def.model == PM.VetCase);
            TankRt t = null;
            foreach (var q in w.tanks.Values) if (w.Patients(FC.Tank, q.id, out int n, out _, out _, out _) != Ailment.None && n > 0) t = q;
            Log("client: job " + ill + ", case " + (box != null) + ", patients " + (t != null ? VetState(w, t) : "none"));
            if (box == null || t == null)
            {
                Log("VETJOIN FAIL");
                Application.Quit();
                yield break;
            }
            yield return AimAt(AtCase(box), box.T.position + Vector3.up * 0.1f);
            yield return PressKey(UnityEngine.InputSystem.Key.F);
            yield return new WaitForSeconds(3.5f);
            yield return FaceTank(t, 0.7f, 0f);
            In.FakeHold = UnityEngine.InputSystem.Key.E;
            yield return new WaitForSeconds(1.8f);
            In.FakeHold = UnityEngine.InputSystem.Key.None;
            yield return Boot.Shot("vj0_diagnosis");
            HUD.CloseAllPopups();
            yield return TakeRemedy(box, box.v.GetComponent<VetCaseView>(), ill);
            yield return new WaitForSeconds(0.4f);
            var held = w.HeldBy(NetBoot.LocalId);
            int left = 1;
            for (int i = 0; i < 20 && left > 0; i++)
            {
                FishRt who = null;
                foreach (var f in w.fish.Values) if (f.c == FC.Tank && f.cid == t.id && f.Sick && !f.dosed)
                {
                    who = f;
                    break;
                }
                if (who == null) break;
                var lp = t.v.WorldToLocal(who.v.transform.position);
                var stand = t.v.transform.TransformPoint(new Vector3(lp.x, 0, t.v.spec.size.z * 0.5f + 0.6f));
                stand.y = w.root.position.y;
                yield return LookFrom(stand, who.v.transform.position);
                yield return PressKey(UnityEngine.InputSystem.Key.E);
                w.Patients(FC.Tank, t.id, out _, out _, out left, out _);
            }
            yield return Boot.Shot("vj1_treated");
            Log("client: held " + (held != null ? held.def.name : "nothing") + ", " + VetState(w, t)
                + (held != null && Ailments.CuredBy(held.def.model) == ill && left == 0 ? "  VETJOIN OK" : "  VETJOIN FAIL"));
            string s = "";
            float t1 = 0;
            while (NetGame.I != null && World.I != null && t1 < 60f && t.v != null)
            {
                t1 += 0.25f;
                s = VetSums(w);
                yield return new WaitForSeconds(0.25f);
            }
            Log("client sums " + s);
            Application.Quit();
        }
    }
}
