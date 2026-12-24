using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Working at the cleaning table: the camera leans in over the turntable, the object floats in a brass
    /// gimbal under a ring light. RMB turns it freely, A/D spin the turntable, W/S tilt it, Space spins it like a
    /// pottery wheel, the mouse moves the brush and LMB scrubs, about twice as fast as cleaning in the hands.</summary>
    public partial class PlayerTools
    {
        bool tableScrubNow;
        float tableFoamT;
        public bool AtTable { get; private set; }
        int tableId = -1, tableItemId = -1, tableAutoFor = -1;
        float tableAutoT, tableZoom = 1f, tableSendT;
        Quaternion tableRot = Quaternion.identity;   // object rotation relative to the table
        bool tableSpin, tableDirty;
        Vector2 tableCursor;
        Vector3 tableLastLocal;
        bool tableLastValid;
        public int tableHits;
        /// <summary>Scrub strength at the table compared with cleaning in the hands.</summary>
        public const float TableBoost = 1.8f;

        PropRt TableProp => World.I != null && World.I.props.TryGetValue(tableId, out var p) ? p : null;
        PropRt TableItemProp => World.I != null && World.I.props.TryGetValue(tableItemId, out var p) ? p : null;

        /// <summary>Test hooks.</summary>
        public void BeginTable(PropRt table, PropRt item) => StartTable(table, item);
        public void EndTable() => StopTable();

        public void TableInput(float spinDegrees, float tiltDegrees)
        {
            var t = TableProp;
            if (t == null) return;
            tableRot = Quaternion.Euler(tiltDegrees, 0, 0) * Quaternion.Euler(0, spinDegrees, 0) * tableRot;
            tableDirty = true;
        }

        public void SetTableSpin(bool on) => tableSpin = on;

        void StartTable(PropRt table, PropRt item)
        {
            if (Inspecting) StopInspect();
            AtTable = true;
            tableId = table.id;
            tableItemId = item.id;
            tableRot = Quaternion.Inverse(table.T.rotation) * item.T.rotation;
            tableZoom = 1f;
            tableCursor = Vector2.zero;
            tableSpin = false;
            tableLastValid = false;
            tableDirty = false;
            inspLook = Vector2.zero;
            // step up to the front of the table (if there's room), facing it
            var pc = PlayerController.I;
            if (pc != null)
            {
                var spot = table.T.TransformPoint(new Vector3(0, 0, -0.8f));
                spot.y = pc.transform.position.y;
                bool free = !Physics.CheckCapsule(spot + Vector3.up * 0.45f, spot + Vector3.up * 1.4f, 0.28f, Layers.World,
                    QueryTriggerInteraction.Ignore);
                if (free && Vector3.Distance(spot, pc.transform.position) < 3.5f) pc.Teleport(spot, table.T.eulerAngles.y, 35f);
                else pc.LookAtPoint(Workshop.HoldCentre(table, item));
            }
            Sfx.Play(SfxId.Click, 0.4f, 1.3f);
        }

        void StopTable()
        {
            if (!AtTable) return;
            SendTableTurn(true);
            AtTable = false;
            PlayerController.ViewOn = false;
            PlayerController.Frozen = false;
            PlayerController.FovMul = 1f;
            lastValid = false;
            tableId = tableItemId = -1;
            if (leftArm != null) leftArm.Show(false);
        }

        void SendTableTurn(bool force)
        {
            var t = TableProp;
            var it = TableItemProp;
            if (t == null || it == null || !tableDirty) return;
            if (!force && tableSendT > 0) return;
            tableSendT = 0.16f;
            tableDirty = false;
            var rot = t.T.rotation * tableRot;
            var pos = Workshop.PivotFor(it, Workshop.HoldCentre(t, it), rot);
            int id = it.id;
            Cmd(w => w.B(TF.Cmd.TableTurn).I(id).V(pos).Q(rot));
        }

        void LateUpdate() { if (AtTable) PoseTableItem(); }

        /// <summary>Local pose of the object in the gimbal (after network updates, so the worker never sees it jitter back).</summary>
        void PoseTableItem()
        {
            var t = TableProp;
            var it = TableItemProp;
            if (t == null || it == null || it.holder != World.NoOne) return;
            var rot = t.T.rotation * tableRot;
            it.T.SetPositionAndRotation(Workshop.PivotFor(it, Workshop.HoldCentre(t, it), rot), rot);
        }

        /// <summary>Starts work mode once the object we just put on a table shows up in its gimbal.</summary>
        void TableAutoStart(PropRt held, float dt)
        {
            if (tableAutoFor < 0 || AtTable) return;
            tableAutoT -= dt;
            World.I.props.TryGetValue(tableAutoFor, out var tp);
            if (tableAutoT <= 0 || tp == null) { tableAutoFor = -1; return; }
            if (held != null) return;
            var it = Workshop.TableItem(World.I, tp);
            if (it != null) { tableAutoFor = -1; StartTable(tp, it); }
        }

        bool TableUpdate(float dt)
        {
            var table = TableProp;
            var item = TableItemProp;
            if (table == null || item == null || item.holder != World.NoOne || table.holder != World.NoOne || In.Blocked || item.v == null
                || item.v.mf == null)
            { StopTable(); return false; }
            var cam = PlayerController.Cam.transform;
            var ds = item.v.dirt;
            engaged = true;
            tableScrubNow = false;
            if (vm != null) vm.hideModel = true;
            PlayerController.Frozen = true;
            PlayerController.FovMul = 1f;
            targetName = Workshop.Name(item);
            targetClean = ds != null ? ds.Clean01 : 1f;
            // the ring light shows every speck
            if (ds != null)
            {
                if (highlighted != ds)
                {
                    if (highlighted) highlighted.SetHighlight(0);
                    highlighted = ds;
                }
                ds.SetHighlight(0.6f);
            }
            if (leftArm != null) leftArm.Show(false);
            if (In.Down(Key.E) || In.Down(Key.Escape) || In.Down(Key.F)) { StopTable(); return false; }
            if (In.Down(Key.Q))
            {
                int id = item.id;
                StopTable();
                Cmd(w => w.B(TF.Cmd.Hold).I(id));
                Sfx.Play(SfxId.Pick, 0.5f);
                return false;
            }

            // ---- the view: leaning in over the turntable, distance by the object's size
            float R = Workshop.Radius(item);
            var centre = Workshop.HoldCentre(table, item);
            float sc = In.Scroll;
            if (sc > 0.1f) tableZoom = Mathf.Max(0.55f, tableZoom * 0.9f);
            else if (sc < -0.1f) tableZoom = Mathf.Min(1.6f, tableZoom * 1.1f);
            float dist = Mathf.Clamp(0.2f + R * 2.3f, 0.3f, 1.1f) * tableZoom;
            var back = table.T.rotation * new Vector3(0, 0.55f, -1f).normalized;
            PlayerController.ViewOn = true;
            PlayerController.ViewPos = centre + back * dist;
            PlayerController.ViewRot = Quaternion.LookRotation(-back, Vector3.up);

            // ---- turning: RMB trackball in view space, A/D spin, W/S tilt, Space = turntable motor
            var look = inspLook;
            inspLook = Vector2.zero;
            bool turning = In.RMB;
            var vUp = PlayerController.ViewRot * Vector3.up;
            var vRight = PlayerController.ViewRot * Vector3.right;
            var world = table.T.rotation * tableRot;
            var before = world;
            float yi = Options.InvertY ? -1f : 1f;
            if (turning) world = Quaternion.AngleAxis(-look.x * 1.7f, vUp) * Quaternion.AngleAxis(look.y * 1.7f * yi, vRight) * world;
            if (In.Key(Key.A)) world = Quaternion.AngleAxis(120f * dt, table.T.up) * world;
            if (In.Key(Key.D)) world = Quaternion.AngleAxis(-120f * dt, table.T.up) * world;
            if (In.Key(Key.W)) world = Quaternion.AngleAxis(90f * dt, vRight) * world;
            if (In.Key(Key.S)) world = Quaternion.AngleAxis(-90f * dt, vRight) * world;
            if (In.Down(Key.Space)) { tableSpin = !tableSpin; Sfx.Play(SfxId.Click, 0.4f, tableSpin ? 1.4f : 0.9f); }
            if (tableSpin) world = Quaternion.AngleAxis(75f * dt, table.T.up) * world;
            if (Quaternion.Angle(before, world) > 0.01f) tableDirty = true;
            tableRot = Quaternion.Inverse(table.T.rotation) * world;
            PoseTableItem();
            tableSendT -= dt;
            SendTableTurn(false);

            // ---- brush cursor: the mouse moves it over the object (sliding along the edge while scrubbing)
            var mesh = item.v.mf.sharedMesh;
            var vis = item.v.mf.transform;
            Vector3 DirAt(Vector2 c) => Quaternion.AngleAxis(c.x, cam.up) * Quaternion.AngleAxis(-c.y * yi, cam.right) * cam.forward;
            bool HitAt(Vector2 c) => MeshRay.Cast(mesh, vis, cam.position, DirAt(c), 3f, out _, out _);
            if (!turning)
            {
                float camDist = Vector3.Distance(cam.position, centre);
                float lim = Mathf.Atan2(R * 1.2f, Mathf.Max(0.1f, camDist)) * Mathf.Rad2Deg + 2f;
                var prev = tableCursor;
                tableCursor = Vector2.ClampMagnitude(tableCursor + look * 0.5f, lim);
                if (In.LMB && tableLastValid && tableCursor != prev && !HitAt(tableCursor))
                {
                    var cx = new Vector2(tableCursor.x, prev.y);
                    var cy = new Vector2(prev.x, tableCursor.y);
                    tableCursor = HitAt(cx) ? cx : HitAt(cy) ? cy : prev;
                }
            }
            var dir = DirAt(tableCursor);
            bool hit = MeshRay.Cast(mesh, vis, cam.position, dir, 3f, out var hp, out var hn);
            bool scrub = In.LMB && hit && !turning && ds != null;

            EnsureWorldTool(WorldTool.HandBrushId);
            wt.Show(true);
            var sh = Shoulder(cam);
            if (hit)
            {
                // rub speed in the object's own frame: a spinning object under a still brush counts as scrubbing
                var local = ds != null ? ds.ToLocal(hp) : vis.InverseTransformPoint(hp);
                if (scrub && tableLastValid)
                    contactSpeed = Mathf.Lerp(contactSpeed, (local - tableLastLocal).magnitude / Mathf.Max(dt, 0.001f),
                        1 - Mathf.Exp(-14f * dt));
                else if (!scrub) contactSpeed = 0;
                tableLastLocal = local;
                tableLastValid = scrub;
                wt.PoseHandBrush(hp, hn, sh, scrub ? ScrubPress() : 0f);
            }
            else
            {
                tableLastValid = false;
                contactSpeed = 0;
                wt.PoseHandBrush(cam.position + dir * (Vector3.Distance(cam.position, centre) * 0.85f), -dir, sh, 0f);
            }
            wt.PoseArm(sh, wt.model.TransformDirection(GearArt.HandBrushAxis));

            prompt = scrub ? "Scrub! Move the mouse" + (tableSpin ? " (or hold still: it spins)" : "")
                : turning ? "Turning it in the gimbal"
                : "[Hold LMB] Scrub   [Hold RMB] Turn it   [A/D] Spin   [W/S] Tilt";
            prompt2 = "[Space] Turntable " + (tableSpin ? "ON" : "off") + "   [Wheel] Zoom   [Q] Take it   [E] Done";
            if (!scrub) { lastValid = false; return turning; }
            tableHits++;
            tableScrubNow = true;
            int got = HandScrub(ds, hp, hn, R, TableBoost, 1.15f, dt);
            if (got > 0)
            {
                tableFoamT -= dt;
                if (tableFoamT <= 0)
                {
                    tableFoamT = 0.18f;
                    Fx.Foam(hp + hn * 0.01f, hn, 2);
                    if (Random.value < 0.35f) Sfx.Play(SfxId.Squish, 0.22f, 1.2f + Random.value * 0.3f);
                }
            }
            return true;
        }
    }
}
