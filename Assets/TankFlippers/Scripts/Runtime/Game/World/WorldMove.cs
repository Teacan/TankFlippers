using UnityEngine;

namespace TF
{
    /// <summary>Moving a display tank that already stands in the shop (with everything in it: water, fish, decor, gear,
    /// dirt). The client shows a grid-snapped ghost and sends <see cref="Cmd.PlaceTank"/>; the server checks the spot
    /// with <see cref="TankMoveBlock"/> (the client runs the same check to colour the ghost) and replicates
    /// <see cref="Op.TankMove"/>. Everything in a tank is parented to its view, so moving the view moves it all.</summary>
    public partial class World
    {
        /// <summary>The shop's placement grid (metres) for tanks and for things set down on the floor.</summary>
        public const float Grid = 0.25f;

        public static Vector3 SnapGrid(Vector3 local) =>
            new Vector3(Mathf.Round(local.x / Grid) * Grid, local.y, Mathf.Round(local.z / Grid) * Grid);

        /// <summary>Why this tank can't stand at <paramref name="worldPos"/> turned to <paramref name="yaw"/> (null: it can).</summary>
        public string TankMoveBlock(TankRt t, Vector3 worldPos, float yaw)
        {
            if (t == null || !t.Display || locId != 0) return "Only display tanks in your shop can be moved";
            foreach (var kv in tiny) if (kv.Value.state == 3 && kv.Value.tank == t.id) return "Someone tiny is swimming in there!";
            var half = FootHalf(t.v.spec, yaw);
            var local = root.InverseTransformPoint(worldPos);
            var pa = info.placeArea;
            if (local.x - half.x < pa.min.x || local.x + half.x > pa.max.x || local.z - half.y < pa.min.z || local.z + half.y > pa.max.z)
                return "Tanks stand on the shop floor";
            if (info.BlocksDoor(local, Mathf.Max(half.x, half.y) + 0.15f)) return "Keep the doorway clear";
            foreach (var o in tanks.Values)
            {
                if (o == t || o.v == null) continue;
                var oh = FootHalf(o.v.spec, o.v.transform.localEulerAngles.y);
                var op = o.v.transform.localPosition;
                if (Mathf.Abs(op.x - local.x) < oh.x + half.x + 0.3f && Mathf.Abs(op.z - local.z) < oh.y + half.y + 0.3f)
                    return "Too close to another tank";
            }
            // shelves, counters, sofas, stations: anything solid in the footprint (things lying on the floor can be pushed aside)
            var rot = Quaternion.Euler(0, yaw + root.eulerAngles.y, 0);
            var c = worldPos + Vector3.up * 0.95f;
            foreach (var col in Physics.OverlapBox(c, new Vector3(half.x - 0.03f, 0.6f, half.y - 0.03f), rot,
                Layers.M(Layers.Default, Layers.Interact, Layers.Npc, Layers.PlayerBlock), QueryTriggerInteraction.Ignore))
            {
                if (col.transform.IsChildOf(t.v.transform) || (PropAt(col) is PropRt op2 && !Shelves.IsShelf(op2.def.model) && !RoomItems.IsUp(op2))
                    || col.GetComponentInParent<NetPlayer>() != null || col.GetComponentInParent<Npc>() != null)
                    continue;
                return "Something is in the way";
            }
            // (pictures on the wall behind it and lamps above it)
            float high = t.v.spec.size.y + t.v.baseY + 0.1f;
            return RoomPieceIn(new Bounds(new Vector3(local.x, high * 0.5f, local.z), new Vector3(half.x * 2f - 0.06f, high, half.y * 2f - 0.06f)));
        }

        void MoveTankCmd(ulong from, int tid, Vector3 worldPos, float yaw)
        {
            if (!tanks.TryGetValue(tid, out var t) || float.IsNaN(worldPos.x) || float.IsNaN(yaw)) return;
            var np = NetPlayer.Get(from);
            if (np == null || Vector3.Distance(np.transform.position, worldPos) > 9f) return;
            yaw = Mathf.Repeat(Mathf.Round(yaw / 90f) * 90f, 360f);
            var local = SnapGrid(root.InverseTransformPoint(worldPos));
            local.y = t.v.transform.localPosition.y;
            worldPos = root.TransformPoint(local);
            string why = TankMoveBlock(t, worldPos, yaw);
            if (why != null)
            {
                S_Toast(why + ".", ToastKind.Warn, from);
                S_Sound(SfxId.Error, worldPos + Vector3.up);
                return;
            }
            var old = t.v.transform.position;
            E(Op.TankMove).I(tid).V(local).F(yaw);
            Commit();
            S_Sound(SfxId.Clack, worldPos + Vector3.up * 0.5f);
            if (t.level > 0.2f) S_Sound(SfxId.Splash, worldPos + Vector3.up * 0.9f); // a little slosh as it's set down
            S_Fx(5, worldPos + Vector3.up * 0.3f, Vector3.up);
            if ((old - worldPos).sqrMagnitude > 0.01f && CountAlive(tid) > 0)
                S_Toast("Careful... the fish rode along. Tank moved.", ToastKind.Good, from);
            else S_Toast("Tank moved.", ToastKind.Good, from);
        }

        void ApplyTankMove(R r)
        {
            int id = r.I();
            var pos = r.V();
            float yaw = r.F();
            if (!tanks.TryGetValue(id, out var t) || t.v == null) return;
            t.v.transform.localPosition = pos;
            t.v.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            NavGrid.Invalidate();
            Physics.SyncTransforms();
        }
    }
}
