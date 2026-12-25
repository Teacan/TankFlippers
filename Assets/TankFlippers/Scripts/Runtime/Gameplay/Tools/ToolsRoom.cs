using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Hands and room decoration: the piece you carry shows itself in full size where it would hang or stand, and what you can do
    /// with one that is up (<see cref="World.RoomSpot"/>, <see cref="RoomView"/>).</summary>
    public partial class PlayerTools
    {
        int roomFrame, roomFor = -1;
        float roomTurn;
        bool roomTurned, roomIsOk;
        Transform roomGhost;
        MeshFilter roomMf;
        Mesh roomOk, roomBad;
        PM roomModel;

        /// <summary>Tests: where the piece in your hands would go right now, and why not.</summary>
        public Vector3 roomAt;
        public string roomWhy;

        /// <summary>A piece of room decoration in your hands. True: it took the frame.</summary>
        bool RoomUpdate(PropRt held)
        {
            var w = World.I;
            if (held.def.cat != ItemCat.Room)
            {
                if (roomGhost != null) EndRoomGhost();
                return false;
            }
            if (w.locId != 0 || aimStation != null) return false; // (the sell bin, the trash, the van)
            var it = RoomItems.Get(held.def.model);
            bool wall = it.mount == Mount.Wall;
            if (roomFor != held.id)
            {
                roomFor = held.id;
                roomTurn = 0;
                roomTurned = false;
                EndRoomGhost();
            }
            float step = wall ? 2.5f : 15f;
            if (In.Down(Key.Q)) { roomTurn -= step; roomTurned = true; }
            if (In.Down(Key.R)) { roomTurn += step; roomTurned = true; }
            if (wall) roomTurn = Mathf.Clamp(roomTurn, -15f, 15f);
            if (In.Down(Key.V))
            {
                GridOn = !GridOn;
                HUD.Toast(GridOn ? "Grid on [V]" : "Grid off [V]", ToastKind.Info);
            }
            var cam = PlayerController.Cam.transform;
            float roll = wall ? roomTurn : 0f, yaw = wall ? 0f : np.yaw - w.root.eulerAngles.y + 180f + roomTurn;
            string why = World.RoomSpot(it.m, w.root.InverseTransformPoint(cam.position), w.root.InverseTransformDirection(cam.forward),
                ref yaw, roll, roomTurned, GridOn, out var at);
            bool seen = why == null;
            if (seen) why = w.RoomBlock(it.m, at, yaw, roll);
            bool ok = why == null;
            roomAt = at;
            roomWhy = why;
            if (seen) ShowRoomGhost(it, w, at, World.RoomRot(yaw, roll), ok);
            marker.gameObject.SetActive(false);
            prompt = ok ? it.mount == Mount.Wall || it.mount == Mount.Ceiling ? "[LMB] Hang it up here"
                : it.mount == Mount.Rug ? "[LMB] Roll it out here" : "[LMB] Stand it here" : why;
            prompt2 = (wall ? "[Q/R] Straighten or tilt it" : "[Q/R] Turn") + "   [RMB] Throw   [G] Put it down"
                + (GridOn ? "   [V] Grid off" : "   [V] Grid on");
            if (In.LMBDown || In.Down(Key.F))
            {
                if (ok)
                {
                    int id = held.id;
                    Cmd(x => x.B(TF.Cmd.Room).B(0).I(id).V(at).F(yaw).F(roll));
                    if (vm) vm.Kick(0.5f);
                }
                else Sfx.Play(SfxId.Error, 0.5f);
            }
            else if (In.RMBDown)
            {
                int id = held.id;
                var v = cam.forward * 8.5f + Vector3.up * 1.5f;
                var from = held.T.position;
                Cmd(x => x.B(TF.Cmd.Throw).I(id).V(from).V(v));
                if (vm) vm.Kick(0.6f);
            }
            return true;
        }

        void ShowRoomGhost(RoomItem it, World w, Vector3 at, Quaternion rot, bool ok)
        {
            if (roomGhost == null || roomModel != it.m)
            {
                EndRoomGhost();
                var mesh = PropArt.Get(it.m);
                roomModel = it.m;
                roomOk = Edges(mesh.bounds, new Color32(20, 225, 95, 255));
                roomBad = Edges(mesh.bounds, new Color32(255, 40, 45, 255));
                var go = Mats.MakeObj("RoomGhost", mesh, PropArt.Mat(it.m), w.root, false);
                roomGhost = go.transform;
                roomMf = Mats.MakeObj("Edges", roomOk, Mats.Clear, roomGhost, false).GetComponent<MeshFilter>();
                roomIsOk = true;
                go.AddComponent<RoomGhost>();
            }
            roomFrame = Time.frameCount;
            roomGhost.localPosition = at + rot * Vector3.forward * (it.mount == Mount.Wall ? 0.004f : 0f)
                + Vector3.up * (it.mount == Mount.Rug || it.mount == Mount.Floor ? 0.004f : 0f);
            roomGhost.localRotation = rot;
            if (roomIsOk == ok) return;
            roomIsOk = ok;
            roomMf.sharedMesh = ok ? roomOk : roomBad;
        }

        /// <summary>The twelve edges of a box.</summary>
        static Mesh Edges(Bounds b, Color32 c)
        {
            var mb = new MB { keepFlush = true };
            float t = Mathf.Clamp(b.size.magnitude * 0.011f, 0.011f, 0.03f);
            var e = b.extents + Vector3.one * t;
            foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 })
            {
                mb.Box(b.center + new Vector3(0, i * e.y, k * e.z), new Vector3(e.x * 2f + t, t, t), c);
                mb.Box(b.center + new Vector3(i * e.x, 0, k * e.z), new Vector3(t, e.y * 2f + t, t), c);
                mb.Box(b.center + new Vector3(i * e.x, k * e.y, 0), new Vector3(t, t, e.z * 2f + t), c);
            }
            return mb.ToMesh("roomedges");
        }

        void EndRoomGhost()
        {
            if (roomGhost != null) Destroy(roomGhost.gameObject);
            if (roomOk != null) Destroy(roomOk);
            if (roomBad != null) Destroy(roomBad);
            roomGhost = null;
            roomOk = roomBad = null;
        }

        class RoomGhost : MonoBehaviour
        {
            void LateUpdate()
            {
                var pt = I;
                if (pt == null) { Destroy(gameObject); return; }
                if (Time.frameCount - pt.roomFrame > 2) pt.EndRoomGhost();
            }
        }

        /// <summary>Empty hands on a piece that is up. True: it took the frame.</summary>
        bool RoomHands(float dt)
        {
            if (aimProp == null || !RoomItems.IsUp(aimProp)) return false;
            var it = RoomItems.Get(aimProp.def.model);
            targetName = it.name;
            string verb = RoomView.Verb(it.m);
            prompt = verb != null ? "[E] " + verb : "";
            prompt2 = it.mount == Mount.Rug ? "[Hold F] Roll it up" : "[Hold F] Take it down";
            if (verb != null && In.Down(Key.E))
            {
                int id = aimProp.id;
                Cmd(x => x.B(TF.Cmd.Room).B(2).I(id));
                if (vm) vm.Kick(0.3f);
            }
            if (In.Key(Key.F))
            {
                if (eHoldProp != aimProp.id) { eHoldProp = aimProp.id; eHold = 0; }
                eHold += dt;
                holdProgress = eHold / 0.6f;
                if (eHold >= 0.6f)
                {
                    int id = aimProp.id;
                    Cmd(x => x.B(TF.Cmd.Room).B(1).I(id));
                    eHold = -1f;
                    holdProgress = 0;
                    if (vm) vm.Grab();
                }
            }
            else { eHold = 0; holdProgress = 0; }
            return true;
        }
    }
}
