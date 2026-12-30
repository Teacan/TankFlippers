using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>The Soapy Whale car wash: the van gets dirty on the road, the wash cleans it, and clients tip a clean one.</summary>
    public partial class World
    {
        public const int WashPrice = 12;
        public const float WashTime = 7.8f;
        /// <summary>As dirty as a van may be and still count as clean.</summary>
        public const float CleanVan = 0.3f;
        const float MuddyAfter = 2400f; // metres of dry road from spotless to filthy

        /// <summary>Seconds into the wash that is running (-1 = the brushes are at rest). Runs on every PC.</summary>
        public float washClock = -1;
        public bool Washing => washClock >= 0;
        float washStill;
        bool washSeen;
        Vector3 washAt;

        /// <summary>Is a van standing there in the bay? 0 = no, 1 = near it or crooked, 2 = right between the walls.</summary>
        public int InBay(Vector3 pos, float yaw)
        {
            if (info == null || !info.hasWash) return 0;
            var l = Quaternion.Euler(0, -info.washYaw, 0) * (root.InverseTransformPoint(pos) - info.wash);
            if (Mathf.Abs(l.x) > 4f || Mathf.Abs(l.z) > 9.5f) return 0;
            float off = Mathf.Abs(Mathf.DeltaAngle(yaw - root.eulerAngles.y, info.washYaw));
            off = Mathf.Min(off, 180f - off);
            return Mathf.Abs(l.x) < 1.25f && Mathf.Abs(l.z) < 3.4f && off < 22f ? 2 : 1;
        }

        /// <summary>Every PC counts along; the server starts and ends it.</summary>
        void TickWash(float dt)
        {
            if (Washing)
            {
                washClock += dt;
                if (washClock < WashTime) return;
                washClock = -1;
                if (IsServer) WashDone();
                return;
            }
            if (!IsServer || !InTown || info == null || !info.hasWash) return;
            int at = vanSeat[0] != NoOne ? InBay(vanPos, vanYaw) : 0;
            if (at != 2)
            {
                washStill = 0;
                if (at == 0) washSeen = false;
                return;
            }
            washStill = (vanPos - washAt).sqrMagnitude > 0.004f ? 0 : washStill + dt;
            washAt = vanPos;
            if (washSeen || washStill < 0.7f) return;
            washSeen = true;
            WashStart();
        }

        void WashStart()
        {
            if (Meta.I.vanDirt < 0.05f)
            {
                S_Toast("The van is spotless already. Come back with some mud on it!", ToastKind.Info, vanSeat[0]);
                return;
            }
            if (Meta.I.money < WashPrice)
            {
                S_Toast("A wash costs $" + WashPrice + ". No money, no bubbles.", ToastKind.Bad, vanSeat[0]);
                return;
            }
            Meta.I.money -= WashPrice;
            S_Stat(Stat.Spent, WashPrice);
            E(Op.Wash);
            Commit();
            S_Sound(SfxId.Cash, vanPos + Vector3.up);
            S_Meta();
        }

        void WashDone()
        {
            Meta.I.vanDirt = 0;
            S_Stat(Stat.Washes);
            S_Meta();
        }

        /// <summary>The van has rolled so many metres; a wet road is a dirty road.</summary>
        void VanRolled(float metres)
        {
            if (Washing || metres > 30f) return;
            Meta.I.vanDirt = Mathf.Clamp01(Meta.I.vanDirt + metres / MuddyAfter * (1f + 1.6f * DayTime.Rain));
        }

        /// <summary>What the client thinks of the van in the driveway: a clean one earns a small tip.</summary>
        public int CleanTip(JobOffer j, StringBuilder sb)
        {
            int tip = 0;
            if (Meta.I.vanDirt < CleanVan)
            {
                tip = Mathf.Max(5, Mathf.RoundToInt(j.pay * 0.06f));
                sb.Append("<color=#7ff0ff>\"What a clean van!\" Tip: +$" + tip + "</color>\n");
            }
            else if (Meta.I.vanDirt > 0.8f)
                sb.Append("<color=#c8a070>\"Is that mud on my driveway?\" No tip. (The Soapy Whale is next to the gas station.)</color>\n");
            Meta.I.vanDirt = Mathf.Clamp01(Meta.I.vanDirt + 0.05f);
            return tip;
        }
    }
}
