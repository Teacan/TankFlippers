using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>The shop's placement grid: moving a display tank that already stands (a ghost of its footprint snaps
    /// to the 25 cm grid, green where it fits, red with the reason where it doesn't) and grid-snapping things you set
    /// down on the shop floor. [V] turns the floor grid off and on.</summary>
    public partial class PlayerTools
    {
        public static bool GridOn = true;
        int moveTank = -1, moveFrame;
        float moveYaw, moveHoldT;
        Vector3 moveAt;
        Transform moveGhost, gridViz;
        MeshFilter ghostMf;
        Mesh ghostOk, ghostBad;
        bool ghostIsOk;
        int gridFrame;

        public void TestBeginMove(TankRt t) => BeginMove(t);

        /// <summary>Empty hands, aiming at a display tank in the shop: [Hold F] picks it up for moving.</summary>
        bool MoveOffer(TankRt t, float dt)
        {
            var w = World.I;
            if (w == null || w.locId != 0 || !t.Display) return false;
            prompt2 = Lines(prompt2, "[Hold F] Move this tank");
            if (In.Key(Key.F))
            {
                moveHoldT += dt;
                holdProgress = moveHoldT / 0.5f;
                if (moveHoldT >= 0.5f)
                {
                    moveHoldT = 0;
                    holdProgress = 0;
                    BeginMove(t);
                    return true;
                }
            }
            else moveHoldT = 0;
            return false;
        }

        void BeginMove(TankRt t)
        {
            EndMove();
            moveTank = t.id;
            moveFrame = Time.frameCount;
            moveYaw = Mathf.Repeat(Mathf.Round(t.v.transform.localEulerAngles.y / 90f) * 90f, 360f);
            moveAt = t.v.transform.position;
            var half = World.FootHalf(t.v.spec, 0);
            float h = t.v.spec.standHeight + t.v.spec.size.y + 0.12f;
            ghostOk = GhostMesh(half, h, new Color32(110, 255, 150, 255));
            ghostBad = GhostMesh(half, h, new Color32(255, 90, 80, 255));
            var go = Mats.MakeObj("TankGhost", ghostOk, Mats.Vertex, World.I.root, false);
            ghostMf = go.GetComponent<MeshFilter>();
            ghostIsOk = true;
            moveGhost = go.transform;
            go.AddComponent<MoveGhost>();
            Sfx.Play(SfxId.Pick, 0.6f, 0.8f);
        }

        public void EndMove()
        {
            moveTank = -1;
            if (moveGhost != null) Destroy(moveGhost.gameObject);
            if (ghostOk != null) Destroy(ghostOk);
            if (ghostBad != null) Destroy(ghostBad);
            moveGhost = null;
            ghostOk = ghostBad = null;
        }

        /// <summary>Runs instead of the hands while a tank is being moved (true: it took the frame).</summary>
        bool MoveUpdate(PropRt held)
        {
            var w = World.I;
            if (held != null || w == null || w.locId != 0 || !w.tanks.TryGetValue(moveTank, out var t) || t.v == null
                || PlayerController.Cam == null)
            {
                EndMove();
                return false;
            }
            moveFrame = Time.frameCount;
            if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
            targetName = "Moving the tank";
            if (In.Down(Key.Q)) moveYaw -= 90;
            if (In.Down(Key.R)) moveYaw += 90;
            moveYaw = Mathf.Repeat(moveYaw, 360f);
            var cam = PlayerController.Cam.transform;
            float floorY = w.root.TransformPoint(t.v.transform.localPosition).y;
            var ray = new Ray(cam.position, cam.forward);
            if (new Plane(Vector3.up, new Vector3(0, floorY, 0)).Raycast(ray, out float d) && d < 6.5f) moveAt = ray.GetPoint(d);
            else
            {
                var f = cam.forward;
                f.y = 0;
                if (f.sqrMagnitude > 0.001f) moveAt = transform.position + f.normalized * 3.2f;
                moveAt.y = floorY;
            }
            var local = World.SnapGrid(w.root.InverseTransformPoint(moveAt));
            local.y = t.v.transform.localPosition.y;
            var at = w.root.TransformPoint(local);
            string why = w.TankMoveBlock(t, at, moveYaw);
            bool ok = why == null;
            moveGhost.position = at + Vector3.up * 0.004f;
            moveGhost.rotation = Quaternion.Euler(0, moveYaw + w.root.eulerAngles.y, 0);
            if (ghostIsOk != ok) { ghostIsOk = ok; ghostMf.sharedMesh = ok ? ghostOk : ghostBad; }
            ShowGrid(at);
            prompt = ok ? "[LMB] Set the tank down here" : why;
            prompt2 = "[Q/R] Turn   [RMB] Cancel" + (w.CountAlive(t.id) > 0 ? "   (the fish ride along)" : "");
            if (In.LMBDown)
            {
                if (ok)
                {
                    int tid = t.id;
                    float y = moveYaw;
                    Cmd(x => x.B(TF.Cmd.PlaceTank).I(tid).V(at).F(y));
                    EndMove();
                    if (vm) vm.Grab();
                }
                else Sfx.Play(SfxId.Error, 0.5f);
            }
            else if (In.RMBDown) { EndMove(); Sfx.Play(SfxId.Click, 0.4f); }
            return true;
        }

        /// <summary>Snaps a spot on the shop floor to the grid (and turns to 15° steps). False where the grid doesn't apply.</summary>
        bool GridSnap(ref Vector3 p, ref Quaternion rot, RaycastHit hit)
        {
            var w = World.I;
            if (!GridOn || w == null || w.locId != 0 || w.info == null || hit.normal.y < 0.9f) return false;
            var local = w.root.InverseTransformPoint(p);
            var pa = w.info.placeArea;
            if (Mathf.Abs(local.y) > 0.06f || local.x < pa.min.x || local.x > pa.max.x || local.z < pa.min.z || local.z > pa.max.z)
                return false;
            var s = World.SnapGrid(local);
            p = w.root.TransformPoint(s);
            float y = Mathf.Round(rot.eulerAngles.y / 15f) * 15f;
            rot = Quaternion.Euler(0, y, 0);
            ShowGrid(p);
            return true;
        }

        /// <summary>A 3 x 3 m patch of the floor grid round a snapped spot (hidden again the frame nobody asks for it).</summary>
        void ShowGrid(Vector3 at)
        {
            var w = World.I;
            if (gridViz == null)
            {
                var mb = new MB();
                var c = Mats.Glow(new Color32(150, 230, 255, 255));
                const int n = 6;
                const float lw = 0.008f, y = 0.003f;
                for (int i = -n; i <= n; i++)
                {
                    float o = i * World.Grid, len = (n * 2) * World.Grid;
                    float wdt = i % 4 == 0 ? lw * 2f : lw;
                    mb.Box(new Vector3(o, y, 0), new Vector3(wdt, 0.002f, len), c);
                    mb.Box(new Vector3(0, y, o), new Vector3(len, 0.002f, wdt), c);
                }
                var go = Mats.MakeObj("FloorGrid", mb.ToMesh("floorgrid"), Mats.Vertex, w.root, false);
                go.AddComponent<MoveGhost>().grid = true;
                gridViz = go.transform;
            }
            gridViz.gameObject.SetActive(true);
            gridViz.position = at;
            gridViz.rotation = Quaternion.Euler(0, w.root.eulerAngles.y, 0);
            gridFrame = Time.frameCount;
        }

        /// <summary>The ghost: the footprint on the floor, corner posts, the top rim and an arrow out of the front glass.</summary>
        static Mesh GhostMesh(Vector2 half, float h, Color32 col)
        {
            var mb = new MB();
            var c = Mats.Glow(col);
            float t = 0.035f;
            foreach (var y in new[] { 0.01f, h })
            {
                mb.Box(new Vector3(0, y, half.y), new Vector3(half.x * 2f, t, t), c);
                mb.Box(new Vector3(0, y, -half.y), new Vector3(half.x * 2f, t, t), c);
                mb.Box(new Vector3(half.x, y, 0), new Vector3(t, t, half.y * 2f), c);
                mb.Box(new Vector3(-half.x, y, 0), new Vector3(t, t, half.y * 2f), c);
            }
            foreach (var x in new[] { -half.x, half.x })
                foreach (var z in new[] { -half.y, half.y })
                    mb.Box(new Vector3(x, h * 0.5f, z), new Vector3(t, h, t), c);
            // the front (the glass people look through) gets an arrow on the floor
            mb.Box(new Vector3(0, 0.01f, half.y + 0.22f), new Vector3(0.05f, t, 0.3f), c);
            mb.Push(new Vector3(0, 0.01f, half.y + 0.4f), Quaternion.Euler(0, 45, 0));
            mb.Box(new Vector3(0, 0, 0), new Vector3(0.05f, t, 0.18f), c);
            mb.Pop();
            mb.Push(new Vector3(0, 0.01f, half.y + 0.4f), Quaternion.Euler(0, -45, 0));
            mb.Box(new Vector3(0, 0, 0), new Vector3(0.05f, t, 0.18f), c);
            mb.Pop();
            return mb.ToMesh("tankghost");
        }

        /// <summary>Hides the grid / drops the ghost once nobody updates it (tool switched, menu opened, player gone).</summary>
        class MoveGhost : MonoBehaviour
        {
            public bool grid;

            void LateUpdate()
            {
                var pt = I;
                if (pt == null) { Destroy(gameObject); return; }
                if (grid)
                {
                    if (Time.frameCount - pt.gridFrame > 1) gameObject.SetActive(false);
                    return;
                }
                if (Time.frameCount - pt.moveFrame > 2) pt.EndMove();
            }
        }
    }
}
