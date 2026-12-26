using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>At a golf cart: getting in with empty hands, putting things on one of its two decks with full ones.</summary>
    public partial class PlayerTools
    {
        void LookAtCart()
        {
            int i = aimStation.id;
            if (CartDrive.I == null || i >= CartDrive.I.Count) return;
            int load = World.I.CartLoad(i);
            targetName = CartArt.Names[i % CartArt.Keeper] + " cart";
            prompt = "[E] " + CartDrive.I.EnterPrompt(i);
            prompt2 = load > 0 ? load + (load == 1 ? " thing" : " things") + " on its decks"
                : "Two decks for your things: walk up with something in your hands";
            if (!In.Down(Key.E) && !In.Down(Key.F)) return;
            CartDrive.I.RequestSeat(i);
        }

        /// <summary>Something in the hands: the ring shows the spot where it will stand, on the deck you look at.</summary>
        void LoadCart(PropRt held, in Aim aim)
        {
            int i = aimStation.id;
            if (CartDrive.I == null || i >= CartDrive.I.Count) return;
            var deck = CartDrive.I.Deck(i);
            var hit = aim.hitN ? aim.hn.point : aimPoint;
            var at = deck.InverseTransformPoint(hit);
            string why = World.CartRefuses(held);
            int spot = why != "" ? -1 : World.I.CartSpot(i, held, at, out why);
            marker.gameObject.SetActive(spot >= 0);
            if (spot < 0) prompt = why;
            else
            {
                marker.SetPositionAndRotation(deck.TransformPoint(CartArt.Spot(spot) + Vector3.up * 0.02f), deck.rotation);
                prompt = "[E] Put it on the " + (CartArt.Upper(spot) ? "upper" : "lower") + " deck";
            }
            prompt2 = "[RMB] Throw   [G] Drop";
            if ((In.Down(Key.E) || In.LMBDown) && spot >= 0)
            {
                Cmd(w => w.B(TF.Cmd.CartPut).B((byte)i).V(at));
                if (vm) vm.Grab();
            }
            else if (In.RMBDown)
            {
                int id = held.id;
                var v = PlayerController.Cam.transform.forward * 8.5f + Vector3.up * 1.5f;
                var from = held.T.position;
                Cmd(w => w.B(TF.Cmd.Throw).I(id).V(from).V(v));
                if (vm) vm.Kick(0.6f);
            }
        }
    }
}
