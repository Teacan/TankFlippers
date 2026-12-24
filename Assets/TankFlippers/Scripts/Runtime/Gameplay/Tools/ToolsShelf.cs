using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Hands and shelves: the ghost of a flat pack about to be put up, stocking a shelf, using a piece of fish care on
    /// your own tank, packing an empty shelf away.</summary>
    public partial class PlayerTools
    {
        int shelfFrame, shelfFor = -1;
        float shelfTurn;
        bool shelfTurned;
        Transform shelfGhost;
        MeshFilter shelfMf;
        Mesh shelfOk, shelfBad;
        PM shelfModel;
        bool shelfIsOk;

        /// <summary>The shelf (one you put up) you are looking at, directly or through a ware on it.</summary>
        PropRt AimShelf() => aimProp == null || aimProp.holder != World.NoOne ? null
            : Shelves.IsShelf(aimProp.def.model) ? aimProp
            : Shelves.HostOf(World.I, aimProp);

        /// <summary>A flat-packed shelf in your hands: a ghost shows where it would stand. True: it took the frame.</summary>
        bool ShelfBoxUpdate(PropRt held)
        {
            var w = World.I;
            if (!Shelves.IsBox(held.def.model))
            {
                if (shelfGhost != null) EndShelfGhost();
                return false;
            }
            if (w.locId != 0) { prompt2 = "Take it to your shop and put it up there"; return false; }
            if (aimStation != null) return false; // the sell bin, the trash...
            var m = Shelves.ShelfOf(held.def.model);
            if (shelfFor != held.id)
            {
                shelfFor = held.id;
                shelfTurn = 0;
                shelfTurned = false;
                EndShelfGhost();
            }
            if (In.Down(Key.Q)) { shelfTurn -= 90; shelfTurned = true; }
            if (In.Down(Key.R)) { shelfTurn += 90; shelfTurned = true; }
            var cam = PlayerController.Cam.transform;
            float floorY = w.root.position.y;
            Vector3 at;
            var ray = new Ray(cam.position, cam.forward);
            if (new Plane(Vector3.up, new Vector3(0, floorY, 0)).Raycast(ray, out float d) && d < 4.6f) at = ray.GetPoint(d);
            else
            {
                var f = cam.forward;
                f.y = 0;
                at = transform.position + (f.sqrMagnitude > 0.001f ? f.normalized : transform.forward) * 2.6f;
                at.y = floorY;
            }
            var local = w.root.InverseTransformPoint(at);
            // from the sales room you can't build through the wall into the back room (and the other way round)
            var me = w.root.InverseTransformPoint(transform.position);
            if (me.z > -5f && me.z < 5f) local.z = Mathf.Clamp(local.z, -4.99f, 4.99f);
            else if (me.z < -5.2f) local.z = Mathf.Clamp(local.z, -10.19f, -5.21f);
            local.x = Mathf.Clamp(local.x, -6.99f, 6.99f);
            if (GridOn)
            {
                local.x = Mathf.Round(local.x / 0.125f) * 0.125f;
                local.z = Mathf.Round(local.z / 0.125f) * 0.125f;
            }
            local.y = 0;
            float yaw = np.yaw - w.root.eulerAngles.y + 180f + shelfTurn;
            World.SnapShelf(m, ref local, ref yaw, shelfTurned);
            at = w.root.TransformPoint(local);
            string why = w.ShelfBlock(m, at, yaw);
            bool ok = why == null;
            if (shelfGhost == null || shelfModel != m)
            {
                EndShelfGhost();
                var s = Shelves.Size(m);
                shelfModel = m;
                shelfOk = GhostMesh(new Vector2(s.x, s.z) * 0.5f, s.y, new Color32(110, 255, 150, 255));
                shelfBad = GhostMesh(new Vector2(s.x, s.z) * 0.5f, s.y, new Color32(255, 90, 80, 255));
                var go = Mats.MakeObj("ShelfGhost", shelfOk, Mats.Vertex, w.root, false);
                shelfMf = go.GetComponent<MeshFilter>();
                shelfIsOk = true;
                shelfGhost = go.transform;
                go.AddComponent<ShelfGhost>();
            }
            shelfFrame = Time.frameCount;
            shelfGhost.position = at + Vector3.up * 0.004f;
            shelfGhost.rotation = w.root.rotation * Quaternion.Euler(0, yaw, 0);
            if (shelfIsOk != ok) { shelfIsOk = ok; shelfMf.sharedMesh = ok ? shelfOk : shelfBad; }
            marker.gameObject.SetActive(false);
            prompt = ok ? "[LMB] Put the shelf up here" : why;
            prompt2 = (local.z > -5.1f ? "" : "Storage only: customers don't come back here\n")
                + "[Q/R] Turn   [RMB] Throw   [G] Drop the box";
            if (In.LMBDown || In.Down(Key.F))
            {
                if (ok)
                {
                    int id = held.id;
                    Cmd(x => x.B(TF.Cmd.SetShelf).I(id).V(at).F(yaw));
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

        void EndShelfGhost()
        {
            if (shelfGhost != null) Destroy(shelfGhost.gameObject);
            if (shelfOk != null) Destroy(shelfOk);
            if (shelfBad != null) Destroy(shelfBad);
            shelfGhost = null;
            shelfOk = shelfBad = null;
        }

        class ShelfGhost : MonoBehaviour
        {
            void LateUpdate()
            {
                var pt = I;
                if (pt == null) { Destroy(gameObject); return; }
                if (Time.frameCount - pt.shelfFrame > 2) pt.EndShelfGhost();
            }
        }

        /// <summary>Holding something and looking at a shelf you put up: [E] stocks it. True: the prompt is taken.</summary>
        bool StockUpdate(PropRt held)
        {
            var sh = AimShelf();
            if (sh == null) return false;
            var w = World.I;
            if (!Workshop.Shelvable(held)) { prompt = "That doesn't go on a shelf"; return true; }
            bool sells = Shelves.Sells(w, sh);
            int price = Workshop.ShelfPrice(held);
            string nm = Workshop.Name(held);
            prompt = !sells ? "[E] Put the " + nm + " on the shelf"
                : held.def.cat == ItemCat.Care ? "[E] Put the " + nm + " up for sale ($" + price + " a piece)"
                : price > 0 ? "[E] Put the " + nm + " up for sale ($" + price + ")"
                : "[E] Put it on the shelf (" + (held.broken ? "broken: won't sell" : "won't sell") + ")";
            if (In.Down(Key.E))
            {
                int hid = held.id, code = Shelves.CodeBase + sh.id;
                var at = aimPoint;
                Cmd(x => x.B(TF.Cmd.Shelve).I(hid).I(code).V(at));
                if (vm) vm.Kick(0.3f);
            }
            return true;
        }

        /// <summary>Empty hands on a shelf you put up. True: it took the frame.</summary>
        bool ShelfHands(float dt)
        {
            if (aimProp == null || !Shelves.IsShelf(aimProp.def.model)) return false;
            var w = World.I;
            int used = Shelves.Used(w, aimProp), n = Shelves.Spots(aimProp.def.model);
            bool sells = Shelves.Sells(w, aimProp);
            targetName = aimProp.def.name + "  " + used + "/" + n;
            if (used > 0)
            {
                prompt = sells ? "Customers buy what's on it. Keep it stocked!" : "Storage shelf";
                prompt2 = "Empty it to pack it away";
                eHold = 0;
                holdProgress = 0;
                return true;
            }
            prompt = sells ? "Hold a tray of fish care (AquaMart > Care) and press [E] to sell it here"
                : "Storage: hold something and press [E]";
            prompt2 = "[Hold F] Pack the shelf back into its box";
            if (In.Key(Key.F))
            {
                if (eHoldProp != aimProp.id) { eHoldProp = aimProp.id; eHold = 0; }
                eHold += dt;
                holdProgress = eHold / 0.7f;
                if (eHold >= 0.7f)
                {
                    int id = aimProp.id;
                    Cmd(x => x.B(TF.Cmd.PackShelf).I(id));
                    eHold = -1f;
                    holdProgress = 0;
                    if (vm) vm.Grab();
                }
            }
            else { eHold = 0; holdProgress = 0; }
            return true;
        }

        /// <summary>Holding a care tray at one of your own tanks: use a piece yourself.</summary>
        bool CareAtTank(PropRt held)
        {
            if (held.def.cat != ItemCat.Care || aimTank == null || aimTank.v == null || !aimTank.shop) return false;
            string left = " (" + Shelves.Units(held) + " left)";
            if (held.def.land != aimTank.Land && !aimTank.Viv)
            {
                prompt = held.def.name + (aimTank.Land ? " is for fish" : " is for land animals");
                return true;
            }
            switch (held.def.use)
            {
                case CareUse.Feed: prompt = "[E] Feed them " + held.def.name + left; break;
                case CareUse.Heal: prompt = (held.def.land ? "[E] Treat the poorly animals" : "[E] Treat the poorly fish") + left; break;
                case CareUse.Clear: prompt = "[E] Clear up the water" + left; break;
                case CareUse.Test: prompt = "[E] Test the water" + left; break;
                default: prompt = "Put it on a shelf: customers love it"; return true;
            }
            if (In.Down(Key.E))
            {
                int id = held.id, tid = aimTank.id;
                var at = aimTank.v.WorldToLocal(aimPoint);
                Cmd(x => x.B(TF.Cmd.CareUse).I(id).I(tid).V(at));
                if (vm) vm.Kick(0.4f);
            }
            return true;
        }
    }
}
