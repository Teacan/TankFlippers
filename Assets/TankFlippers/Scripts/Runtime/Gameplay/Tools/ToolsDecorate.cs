using UnityEngine;

namespace TF
{
    // The decorate view: holding a decoration or a plant and aiming into a tank, the camera zooms in a little, the panes
    // fade away and the decoration itself floats over the gravel exactly where (and how) it will stand. [Q/R] or the
    // scroll wheel turn it in 15° steps, [LMB] sets it down. Local only: the others see it in your hands as always.
    public partial class PlayerTools
    {
        float decoK, decoYaw, decoLastHold;
        bool decoWas, decoFov, decoSnap;
        int decoSet = -1;
        int decoFrame = -10;
        TankView decoWant, decoFaded;
        bool placeOn;
        Vector3 placePos;
        Quaternion placeRot;
        int placeProp = -1;
        public const float DecoZoom = 0.8f, DecoFade = 0.93f;

        /// <summary>The held decoration is being placed (it stands in the tank, the carry arms are off).</summary>
        public bool Placing => placeOn;

        /// <summary>HoldPoint for the local player's held prop while it's being placed.</summary>
        public bool PlacePose(PropRt p, out Vector3 pos, out Quaternion rot)
        {
            pos = placePos;
            rot = placeRot;
            return placeOn && p != null && p.id == placeProp && p.holder == NetBoot.LocalId;
        }

        static bool Decorates(PropRt held) => held != null && (held.def.cat == ItemCat.Decor || held.def.cat == ItemCat.Plant);

        /// <summary>From the held update, every frame: deco = aiming into a tank with a decoration. Moves the placement point
        /// onto the visible gravel (not the bed's flat collider), turns it and shows the decoration there.</summary>
        // a scape's piece shows its good side
        float DecoStart(PropRt held) => Mathf.Round((np.yaw + np.holdYaw) / 15f) * 15f + (PropArt.IsNatural(held.def.model) ? 180f : 0f);

        /// <summary>A piece of an aquascape aimed at one that already stands there: does the gravel behind the crosshair have a place for
        /// it?</summary>
        bool ScapeBed(PropRt held, TankRt t, ref Vector3 pp)
        {
            if (t == null || t.v == null || PlayerController.Cam == null || !Decorates(held) || !PropArt.IsNatural(held.def.model))
                return false;
            var tv = t.v;
            var ct = PlayerController.Cam.transform;
            var o = tv.WorldToLocal(ct.position);
            var d = tv.transform.InverseTransformDirection(ct.forward);
            if (d.y > -0.05f) return false;
            var lp = Vector3.zero;
            for (int k = 0; k < 5; k++)
            {
                float tr = (tv.BedY(lp.x, lp.z) - o.y) / d.y;
                if (tr <= 0 || tr > 3.4f) return false;
                lp = o + d * tr;
                lp.x = Mathf.Clamp(lp.x, -tv.spec.size.x, tv.spec.size.x);
                lp.z = Mathf.Clamp(lp.z, -tv.spec.size.z, tv.spec.size.z);
            }
            var inner = tv.spec.size * 0.5f;
            if (Mathf.Abs(lp.x) > inner.x + 0.03f || Mathf.Abs(lp.z) > inner.z + 0.12f) return false;
            lp.x = Mathf.Clamp(lp.x, -inner.x + 0.04f, inner.x - 0.04f);
            lp.z = Mathf.Clamp(lp.z, -inner.z + 0.04f, inner.z - 0.04f);
            var at = lp;
            float ly = (decoWas ? decoYaw : DecoStart(held)) - tv.transform.eulerAngles.y;
            if (!Scapes.Snap(World.I, t, held, ref at, ref ly, decoWas && decoSnap ? 0.19f : 0.15f)) return false;
            pp = tv.LocalToWorld(lp);
            return true;
        }

        void DecorateAim(bool deco, TankRt t, bool onBed, PropRt held, ref Vector3 pp, ref Quaternion prot)
        {
            if (!deco || t == null || t.v == null)
            {
                placeOn = false;
                decoWas = false;
                return;
            }
            var tv = t.v;
            bool nat = PropArt.IsNatural(held.def.model);
            if (!decoWas)
            {
                decoYaw = DecoStart(held);
                decoLastHold = np.holdYaw;
                decoSnap = false;
            }
            decoWas = true;
            decoYaw += np.holdYaw - decoLastHold;
            decoLastHold = np.holdYaw;
            float sc = In.Scroll;
            if (sc > 0.01f) { decoYaw += 15f; Sfx.Play(SfxId.Click, 0.25f, 1.3f); }
            else if (sc < -0.01f) { decoYaw -= 15f; Sfx.Play(SfxId.Click, 0.25f, 1.1f); }
            prot = Quaternion.Euler(0, decoYaw, 0);
            var lp = tv.WorldToLocal(pp);
            if (onBed && PlayerController.Cam != null)
            {
                // walk the view ray onto the height of the gravel's surface (the collider is a flat box)
                var ct = PlayerController.Cam.transform;
                var o = tv.WorldToLocal(ct.position);
                var d = tv.transform.InverseTransformDirection(ct.forward);
                if (d.y < -0.05f)
                    for (int k = 0; k < 5; k++)
                    {
                        float h = tv.BedY(lp.x, lp.z);
                        float tr = (h - o.y) / d.y;
                        if (tr <= 0) break;
                        lp = o + d * tr;
                    }
                lp.y = tv.BedY(lp.x, lp.z) - 0.003f;
            }
            var inner = tv.spec.size * 0.5f; // the server clamps the same way
            lp.x = Mathf.Clamp(lp.x, -inner.x + 0.04f, inner.x - 0.04f);
            lp.z = Mathf.Clamp(lp.z, -inner.z + 0.04f, inner.z - 0.04f);
            if (nat)
            {
                float ty = tv.transform.eulerAngles.y, ly = decoYaw - ty;
                bool was = decoSnap;
                decoSet = Scapes.SetOf(held.def.model);
                decoSnap = onBed && Scapes.Snap(World.I, t, held, ref lp, ref ly, was ? 0.19f : 0.15f);
                if (decoSnap)
                {
                    prot = Quaternion.Euler(0, ly + ty, 0);
                    if (!was) { Sfx.Play(SfxId.Click, 0.5f, 0.85f); PadCursor.Rumble(0.2f, 0.08f); }
                }
                Scapes.Keep(held.def, tv, ref lp, ly);
                if (tv.Viv)
                {
                    if (onBed)
                        lp.y = tv.StandY(held.def.model, held.def.scale, lp.x, lp.z, prot.eulerAngles.y - ty, tv.BedY(lp.x, lp.z) - 0.006f);
                }
                else if (Rides.Buoyant(held.def.model)
                    && t.level > 0.1f) lp.y = tv.FloatLocal - Rides.Draft(held.def.model) * held.def.scale;
                else if (onBed) lp.y = tv.BedY(lp.x, lp.z) - 0.006f;
            }
            else { decoSnap = false; decoSet = -1; }
            lp.y = Mathf.Max(lp.y, tv.baseY - 0.02f);
            pp = tv.LocalToWorld(lp);
            placeOn = true;
            placeProp = held.id;
            placePos = pp;
            placeRot = prot;
            decoWant = tv;
            decoFrame = Time.frameCount;
        }

        /// <summary>Every frame: blend the zoom and the glass fade in while placing, out afterwards.</summary>
        void DecorateTick(float dt)
        {
            bool busy = Inspecting || AtTable || AtBench;
            bool want = !busy && decoWant != null && decoFrame >= Time.frameCount - 1;
            if (!want && decoFrame < Time.frameCount - 1) placeOn = false;
            if (busy) { decoK = 0; decoFov = false; }
            else
            {
                decoK = Mathf.MoveTowards(decoK, want ? 1f : 0f, dt * (want ? 3.2f : 4.5f));
                float e = Mathf.SmoothStep(0f, 1f, decoK);
                if (e > 0.0001f) { PlayerController.FovMul = Mathf.Lerp(1f, DecoZoom, e); decoFov = true; }
                else if (decoFov) { PlayerController.FovMul = 1f; decoFov = false; }
            }
            var tv = want ? decoWant : decoFaded;
            if (decoFaded != null && decoFaded != tv) decoFaded.SetGlassFade(0);
            decoFaded = tv;
            if (tv != null)
            {
                float e = Mathf.SmoothStep(0f, 1f, decoK);
                tv.SetGlassFade(e * DecoFade);
                if (e <= 0.0001f) { tv.SetGlassFade(0); decoFaded = null; }
            }
            if (!want) decoWant = null;
        }

        void EndDecorate()
        {
            if (decoFaded != null) decoFaded.SetGlassFade(0);
            decoFaded = null;
            decoWant = null;
            placeOn = false;
            decoK = 0;
        }
    }
}
