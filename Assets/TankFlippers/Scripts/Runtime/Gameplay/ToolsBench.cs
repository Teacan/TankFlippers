using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Working at the repair bench: the view looks down on the mat, the mouse moves your hand over the pieces.
    /// Hold LMB on the device to unscrew its pieces one by one, hold LMB and rub to scrub a piece, RMB throws a piece in
    /// the scrap bin, LMB on a glowing pad fits a new one from the Spare Parts Kit, LMB on a clean piece puts it back on
    /// (the next one glows). Everyone can work at the bench at once.</summary>
    public partial class PlayerTools
    {
        public bool AtBench { get; private set; }
        bool benchScrubNow;
        Vector2 benchCursor;
        float benchHold, benchSendT, benchScrubAcc, benchAutoT, benchSquishT;
        int benchScrubPiece = -1;
        Vector3 benchLast;
        bool benchLastValid;
        /// <summary>Test hooks: aim the hand at a bench piece (-1 = the mouse decides) and frames spent scrubbing.</summary>
        public int benchAim = -1;
        public int benchScrubs;
        const float UnscrewTime = 0.5f, ScrubRate = 0.8f;

        public void BeginBench() => StartBench();
        public void EndBench() => StopBench();

        void StartBench()
        {
            var w = World.I;
            if (w == null || !w.HasBench || w.bench.prop < 0) return;
            if (Inspecting) StopInspect();
            if (AtTable) StopTable();
            AtBench = true;
            benchCursor = new Vector2(0, -4f);
            benchHold = 0;
            inspLook = Vector2.zero;
            benchLastValid = false;
            var pc = PlayerController.I;
            if (pc != null)
            {
                var spot = w.BenchPoint(new Vector3(0, 0, 0.95f));
                spot.y = pc.transform.position.y;
                float yaw = (w.BenchRot * Quaternion.Euler(0, 180f, 0)).eulerAngles.y;
                bool free = !Physics.CheckCapsule(spot + Vector3.up * 0.45f, spot + Vector3.up * 1.4f, 0.28f, Layers.World,
                    QueryTriggerInteraction.Ignore);
                if (free && Vector3.Distance(spot, pc.transform.position) < 3.5f) pc.Teleport(spot, yaw, 35f);
            }
            Sfx.Play(SfxId.Click, 0.4f, 1.2f);
        }

        void StopBench()
        {
            if (!AtBench) return;
            FlushBenchScrub();
            AtBench = false;
            benchScrubNow = false;
            PlayerController.ViewOn = false;
            PlayerController.Frozen = false;
            PlayerController.FovMul = 1f;
            lastValid = false;
            if (BenchView.I != null) { BenchView.I.hover = BenchView.I.hint = -1; BenchView.I.Jiggle(-1, 0); }
        }

        /// <summary>Starts bench work once the device we just put down shows up on it.</summary>
        void BenchAutoStart(PropRt held, float dt)
        {
            if (benchAutoT <= 0 || AtBench) return;
            benchAutoT -= dt;
            var w = World.I;
            if (w != null && w.bench.prop >= 0 && held == null && BenchView.I != null) { benchAutoT = 0; StartBench(); }
        }

        void FlushBenchScrub()
        {
            if (benchScrubPiece >= 0 && benchScrubAcc > 0.0005f)
            {
                int i = benchScrubPiece;
                float a = benchScrubAcc;
                Cmd(w => w.B(TF.Cmd.Bench).B(2).I(i).F(a));
            }
            benchScrubAcc = 0;
            benchSendT = 0.1f;
        }

        void BenchCmd(byte sub, int a) => Cmd(w => w.B(TF.Cmd.Bench).B(sub).I(a).F(0));

        bool BenchUpdate(float dt)
        {
            var w = World.I;
            var bv = BenchView.I;
            var b = w != null ? w.bench : null;
            var pcon = PlayerController.I;
            if (b == null || b.prop < 0 || In.Blocked || bv == null || pcon == null || !Bench.Near(pcon.transform.position, w.BenchPos))
            {
                StopBench();
                return false;
            }
            if (In.Down(Key.E) || In.Down(Key.Escape) || In.Down(Key.F)) { StopBench(); return false; }
            var cam = PlayerController.Cam.transform;
            engaged = true;
            if (vm != null) vm.hideModel = true;
            if (leftArm != null) leftArm.Show(false);
            PlayerController.Frozen = true;
            PlayerController.FovMul = Mathf.Clamp(48f / Mathf.Max(30f, Options.Fov), 0.45f, 1f); // a close, focused view of the mat
            var eye = w.BenchPoint(Bench.Eye);
            PlayerController.ViewOn = true;
            PlayerController.ViewPos = eye;
            PlayerController.ViewRot = Quaternion.LookRotation(w.BenchPoint(Bench.LookAt) - eye, Vector3.up);

            // ---- the hand: the mouse moves it over the bench
            float yi = Options.InvertY ? -1f : 1f;
            benchCursor += inspLook * 0.5f;
            inspLook = Vector2.zero;
            benchCursor.x = Mathf.Clamp(benchCursor.x, -36f, 36f);
            benchCursor.y = Mathf.Clamp(benchCursor.y, -22f, 18f);
            var dir = Quaternion.AngleAxis(benchCursor.x, cam.up) * Quaternion.AngleAxis(-benchCursor.y * yi, cam.right) * cam.forward;
            if (benchAim >= 0 && benchAim < b.pieces.Count)
                dir = (bv.PieceCentre(benchAim)
                    + w.BenchRot * new Vector3(Mathf.Sin(Time.time * 9f) * 0.025f, 0, Mathf.Cos(Time.time * 7f) * 0.015f)
                    - cam.position).normalized;
            var ray = new Ray(cam.position, dir);
            int hov = bv.Pick(ray, out var hp, out bool pad);
            if (hov == -1)
            {
                // nothing under the hand: it hovers over the mat
                var plane = new Plane(w.BenchRot * Vector3.up, w.BenchPoint(Vector3.up * (Bench.Top + 0.03f)));
                hp = plane.Raycast(ray, out float pd) && pd < 3f ? ray.GetPoint(pd) : cam.position + dir * 1.1f;
            }
            bv.hover = hov;
            var hn = w.BenchRot * Vector3.up;

            int top = Bench.TopPiece(b);
            string block = Bench.AssembleBlock(b);
            int next = block == null ? Bench.NextFit(b) : -1;
            bv.hint = b.stage == 1 ? top : next;
            var dev = w.props.TryGetValue(b.prop, out var dp) ? dp.def.name : "Device";
            targetName = dev;
            targetClean = Bench.Clean01(b);
            int kits = Meta.I.supplies[1];
            int fitted = 0;
            for (int i = 1; i < b.pieces.Count; i++) if (b.pieces[i].state == Bench.Fitted) fitted++;
            prompt2 = "[Mouse] Move your hand   [E] Step away   Spare Parts Kits: " + kits + (b.kit ? " (one open)" : "") +
                      (b.stage == 2 && block == null ? "   Back together: " + fitted + "/" + (b.pieces.Count - 1) : "");

            var pc = hov >= 0 ? b.pieces[hov] : null;
            float dirt = hov >= 0 ? bv.Dirt(hov) : 0f;
            bool attached = pc != null && pc.state != Bench.OnMat && !pad;
            bool scrubbing = false, unscrew = false;
            prompt = b.stage == 1 ? "[Hold LMB] on the " + dev + " to unscrew it" : block ?? "Put it back together: [LMB] the glowing part";

            if (b.stage == 1 && top >= 0 && attached)
            {
                // ---- taking it apart, top piece first
                unscrew = true;
                prompt = "[Hold LMB] Unscrew the " + Bench.Name(b.pieces[top].kind).ToLowerInvariant();
                if (In.LMB)
                {
                    if (benchHold <= 0 && benchHold > -0.01f) Sfx.Play(SfxId.Unscrew, 0.5f, 0.9f + top * 0.06f);
                    benchHold += dt;
                    bv.Jiggle(top, Mathf.Clamp01(benchHold / UnscrewTime));
                    if (benchHold >= UnscrewTime)
                    {
                        BenchCmd(1, 0);
                        benchHold = -0.15f;
                        bv.Jiggle(-1, 0);
                        CamShake.Add(0.04f);
                    }
                }
                else
                {
                    benchHold = Mathf.Min(benchHold, 0f) + dt;
                    if (benchHold > 0) benchHold = 0;
                    bv.Jiggle(top, 0);
                }
            }
            else
            {
                benchHold = 0;
                bv.Jiggle(-1, 0);
                if (pc != null && !pad && dirt >= Bench.CleanDirt)
                {
                    // ---- scrubbing
                    prompt = "[Hold LMB] Scrub the " + Bench.Name(pc.kind).ToLowerInvariant() + " (" + Mathf.RoundToInt(dirt * 100)
                        + "% grime)";
                    if (In.LMB)
                    {
                        float speed = benchLastValid ? (hp - benchLast).magnitude / Mathf.Max(dt, 0.001f) : 0f;
                        float amt = dt * ScrubRate * Mathf.Clamp01(0.3f + speed / 0.35f);
                        if (benchScrubPiece != hov) { FlushBenchScrub(); benchScrubPiece = hov; }
                        benchScrubAcc += amt;
                        bv.Predict(hov, amt);
                        scrubbing = true;
                        benchScrubs++;
                        benchSquishT -= dt;
                        if (benchSquishT <= 0)
                        {
                            benchSquishT = 0.22f;
                            Sfx.Play(SfxId.Squish, 0.35f, 0.9f + Random.value * 0.3f);
                            Fx.Foam(hp, hn, 2);
                        }
                        if (bv.Dirt(hov) < Bench.CleanDirt) { FlushBenchScrub(); Sfx.Play(SfxId.Sparkle, 0.5f, 1.2f); }
                    }
                }
                else if (pc != null && pad)
                {
                    prompt = "[LMB] Fit a new " + Bench.Name(pc.kind).ToLowerInvariant()
                        + (b.kit ? " (kit open)" : " (uses a Spare Parts Kit: " + kits + " left)");
                    if (In.LMBDown) BenchCmd(4, hov);
                }
                else if (pc != null && pc.state == Bench.OnMat)
                {
                    bool seen = pc.bad && dirt <= Bench.RevealDirt;
                    string nm = Bench.Name(pc.kind);
                    targetName = seen ? "<color=#ff5a5a>" + nm + ": " + Bench.Defect(pc.kind) + "!</color>"
                        : nm + (pc.fresh ? ": brand new" : ": looks fine");
                    prompt = (seen ? "[RMB] Into the scrap bin with it" : "[LMB] Put it back on   [RMB] Scrap it");
                    if (In.LMBDown)
                    {
                        if (block != null) { HUD.Toast(block + ".", ToastKind.Info); Sfx.Play(SfxId.Bonk, 0.3f); }
                        else BenchCmd(5, hov);
                    }
                    if (In.RMBDown) BenchCmd(3, hov);
                }
                else if (hov == -2)
                {
                    int miss = Bench.Missing(b);
                    targetName = "Spare Parts Kit" + (kits > 0 ? "s (" + kits + ")" : ": none left!");
                    prompt = miss >= 0 ? "[LMB] Fit a new " + Bench.Name(b.pieces[miss].kind).ToLowerInvariant()
                        : "New parts for everything you scrap";
                    if (miss >= 0 && In.LMBDown) BenchCmd(4, miss);
                }
                else if (hov == -3) { targetName = "Scrap bin"; prompt = "[RMB] on a bad part throws it in here"; }
                else if (attached && b.stage == 2 && block == null && next >= 0)
                    prompt = "[LMB] the glowing " + Bench.Name(b.pieces[next].kind).ToLowerInvariant() + " to put it back on";
            }
            benchScrubNow = scrubbing;
            if (!scrubbing) { benchLastValid = false; }
            else { benchLast = hp; benchLastValid = true; }
            benchSendT -= dt;
            if (benchSendT <= 0) FlushBenchScrub();

            // ---- the hand brush follows the cursor
            EnsureWorldTool(WorldTool.HandBrushId);
            wt.Show(true);
            var sh = Shoulder(cam);
            float press = scrubbing ? 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 5f, 3.1f) : unscrew && In.LMB ? 0.5f : 0f;
            wt.PoseHandBrush(hp, hn, sh, press);
            wt.PoseArm(sh, wt.model.TransformDirection(GearArt.HandBrushAxis));
            return scrubbing || (unscrew && In.LMB);
        }
    }
}
