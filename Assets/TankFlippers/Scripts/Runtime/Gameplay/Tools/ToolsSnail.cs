using UnityEngine;

namespace TF
{
    /// <summary>Getting a snail off: grab it, rock it from side to side until its foot is loose, and it pops off the way you last
    /// pulled.</summary>
    public partial class PlayerTools
    {
        /// <summary>The snail in your grip (-1 none).</summary>
        int snailId = -1;
        public static bool SnailHeld => I != null && I.snailId >= 0;
        /// <summary>How far and which way your hand is pulling (-1..1 each): the view model follows.</summary>
        public static Vector2 SnailPull { get; private set; }
        /// <summary>For tests: how loose the one in your grip is (0..1).</summary>
        public float SnailLoose => snailId >= 0 ? snailOff : 0f;

        const float SnailMax = 11f, SnailEnough = 6.2f; // degrees the mouse would have turned you
        Vector2 snailTug, snailSide;
        float snailOff, snailHard, snailSfx;
        int snailRocks;

        /// <summary>One rock to the other side loosens this much of its foot.</summary>
        static float SnailStep(ToolId t) => t == ToolId.Pickaxe ? 0.34f : t == ToolId.Brush ? 0.25f : 0.2f;

        void LetSnailGo()
        {
            if (snailId < 0) return;
            snailId = -1;
            SnailPull = Vector2.zero;
            Sfx.Play(SfxId.Squish, 0.25f, 1.5f);
        }

        /// <summary>The growth in your grip, as long as you hold on and don't swim away.</summary>
        GrowthRt SnailInGrip(Vector3 eye, float U)
        {
            if (snailId < 0) return null;
            if (In.LMB && World.I.growths.TryGetValue(snailId, out var g) && g.v != null && (g.v.Centre - eye).magnitude < 0.26f * U)
                return g;
            LetSnailGo();
            return null;
        }

        /// <summary>The mouse pulls at the snail instead of turning the view (which only follows a little).</summary>
        Vector2 SnailLook(Vector2 d)
        {
            snailTug = Vector2.ClampMagnitude(snailTug + new Vector2(d.x, Options.InvertY ? -d.y : d.y), SnailMax);
            return d * 0.05f;
        }

        void SnailWork(GrowthRt g, Transform cam, float U, float dt)
        {
            var v = g.v;
            if (snailId != g.id)
            {
                snailId = g.id;
                snailTug = snailSide = Vector2.zero;
                snailOff = snailHard = 0;
                snailRocks = 0;
                Sfx.Play(SfxId.Squish, 0.45f, 1.7f);
                CamShake.Add(0.04f);
            }
            tinyWorkId = g.id;
            snailTug *= Mathf.Exp(-3f * dt); // it pulls back
            float m = snailTug.magnitude;
            SnailPull = snailTug / SnailMax;
            var dir = m > 0.01f ? snailTug / m : Vector2.zero;
            // over to the other side = a rock; just leaning on it in one direction works too, only slower
            snailHard = m > SnailEnough * 1.15f ? snailHard + dt : 0;
            bool turn = m > SnailEnough && (snailSide == Vector2.zero || Vector2.Dot(dir, snailSide) < 0.3f);
            if (turn || snailHard > 1.1f)
            {
                snailSide = dir;
                snailHard = 0;
                Loosen(g, SnailStep(tool), cam, dir);
            }
            else if (m > SnailEnough * 0.8f && (snailSfx -= dt) <= 0)
            {
                snailSfx = 0.28f;
                Sfx.At(SfxId.Tug, v.Centre, 0.22f, 1.3f + snailOff * 0.8f);
            }
            var pull = cam.right * SnailPull.x + cam.up * SnailPull.y;
            v.Tug(pull - cam.forward * (0.25f + 0.45f * Mathf.Min(1f, m / SnailMax) + 0.25f * snailOff), snailOff);
            aimPoint = v.Centre;
            holdProgress = Mathf.Clamp(snailOff, 0.03f, 1f);
            targetName = "Snail";
            prompt = snailRocks == 0 ? "Rock it from side to side!" : snailOff < 0.7f ? "It's coming loose!" : "One more!";
            prompt2 = "";
            if (tool == ToolId.Brush) PoseTinyTool(v.Centre + pull * (0.012f * U), (cam.position - v.Centre).normalized, cam, U);
        }

        void Loosen(GrowthRt g, float step, Transform cam, Vector2 dir)
        {
            snailRocks++;
            snailOff = Mathf.Min(1f, snailOff + step);
            g.v.Peel();
            g.v.Fling(cam.right * dir.x + cam.up * dir.y - cam.forward * 0.35f);
            Sfx.At(SfxId.Squeak, g.v.Centre, 0.3f, 1.3f + snailOff * 0.7f);
            Sfx.At(SfxId.Squish, g.v.Centre, 0.4f, 1.2f + snailOff * 0.5f);
            CamShake.Add(0.05f + 0.05f * snailOff);
            int gid = g.id;
            Cmd(w => w.B(TF.Cmd.Tiny).B(7).U(0).I(gid).F(step + 0.001f));
        }

        /// <summary>The vac just swallows it: longer and longer, and thup.</summary>
        void SnailVac(GrowthRt g, float rate, Transform cam, float U, float dt)
        {
            if (tinyWorkId != g.id) { tinyWorkId = g.id; tinyWorkT = 0; snailOff = 0; }
            tinyWorkT += dt * rate;
            snailOff = Mathf.Min(1f, snailOff + dt * rate * 0.5f);
            var mouth = g.v.Centre + (cam.position - g.v.Centre).normalized * (0.035f * U);
            g.v.Tug((mouth - g.v.Centre).normalized * Mathf.Clamp01(0.4f + snailOff), snailOff);
            g.v.Fling(mouth - g.v.Centre, mouth);
            PoseTinyTool(mouth, (cam.position - g.v.Centre).normalized, cam, U);
            holdProgress = snailOff;
            while (tinyWorkT >= 0.5f)
            {
                tinyWorkT -= 0.5f;
                int gid = g.id;
                Cmd(w => w.B(TF.Cmd.Tiny).B(7).U(0).I(gid).F(0.25f));
                Sfx.Play(SfxId.Pump, 0.4f, 1.5f + snailOff * 0.8f);
                g.v.Peel();
            }
        }
    }
}
