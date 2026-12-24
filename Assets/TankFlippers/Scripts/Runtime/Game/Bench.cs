using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Every loose piece a device on the repair bench comes apart into.</summary>
    public enum PieceKind : byte
    {
        FilterBox, Motor, Impeller, Sponge, Seal, IntakeTube, Lid,
        GlassTube, Coil, Thermostat, SuctionCups, HeaterCap, Cable,
        LightBar, Board, LedStrip, Lens,
        PumpBox, Magnet, Diaphragm, Valve, PumpLid,
        SkimBody, SkimCup
    }

    public enum DefectLook : byte { None, Crack, Scorch, Tear }

    /// <summary>One piece of the device on the bench (server state, replicated whole via <see cref="Op.Bench"/>).</summary>
    public class BenchPiece
    {
        public PieceKind kind;
        public float dirt;          // 0 clean .. 1 caked
        public bool bad, fresh;     // bad = the reason it's broken; fresh = straight out of a Spare Parts Kit
        public byte state;          // Bench.OnDevice / OnMat / Scrapped / Fitted
    }

    public class BenchState
    {
        public int prop = -1;
        /// <summary>0 empty, 1 taking it apart, 2 cleaning / sorting / putting it back together.</summary>
        public byte stage;
        public bool kit;            // a Spare Parts Kit is open for this device
        public readonly List<BenchPiece> pieces = new List<BenchPiece>();
        /// <summary>Bumped on every failed power test (clients play the bang).</summary>
        public byte fails;
    }

    /// <summary>Repair bench rules and layout, shared by server and clients. A device on the bench comes apart into
    /// pieces (piece 0, the housing, stays put): unscrew them one by one, scrub each clean (the dirt hides what's
    /// broken), throw the bad ones in the scrap bin, fit new ones from a Spare Parts Kit and put it back together in
    /// order. A bad piece put back in fails the power test and the lot bursts apart again.</summary>
    public static class Bench
    {
        public const byte OnDevice = 0, OnMat = 1, Scrapped = 2, Fitted = 3;
        /// <summary>A piece counts as clean below this much dirt.</summary>
        public const float CleanDirt = 0.12f;
        /// <summary>Dirt below this shows what's wrong with a piece.</summary>
        public const float RevealDirt = 0.3f;
        public const float Top = 0.92f;
        /// <summary>Where the device's housing sits (bench local).</summary>
        public static readonly Vector3 Device = new Vector3(0f, Top, -0.1f);
        public static readonly Vector3 Scrap = new Vector3(0.8f, Top, -0.2f), Kit = new Vector3(-0.8f, Top, -0.2f);
        public static readonly Vector3 ScrapSize = new Vector3(0.28f, 0.13f, 0.2f), KitSize = new Vector3(0.3f, 0.11f, 0.2f);
        public static readonly Vector3 Eye = new Vector3(0f, 1.62f, 0.95f), LookAt = new Vector3(0f, Top, 0.02f);
        const float Reach = 3.5f;

        public struct PieceDef { public PieceKind k; public Vector3 at; public Vector3 euler; }
        static PieceDef P(PieceKind k, float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) =>
            new PieceDef { k = k, at = new Vector3(x, y, z), euler = new Vector3(rx, ry, rz) };

        static readonly Dictionary<EquipType, PieceDef[]> layouts = new Dictionary<EquipType, PieceDef[]>
        {
            { EquipType.Filter,
                new[] { P(PieceKind.FilterBox, 0, 0, 0), P(PieceKind.Motor, 0, 0.012f, 0), P(PieceKind.Impeller, 0, 0.058f, 0),
                    P(PieceKind.Sponge, 0, 0.088f, 0), P(PieceKind.Seal, 0, 0.165f, 0), P(PieceKind.IntakeTube, -0.08f, 0, 0.1f, -90),
                    P(PieceKind.Lid, 0, 0.172f, 0) } },
            { EquipType.Heater,
                new[] { P(PieceKind.GlassTube, 0, 0, 0), P(PieceKind.Coil, 0.02f, 0.01f, 0), P(PieceKind.Thermostat, -0.08f, 0.016f, 0),
                    P(PieceKind.SuctionCups, 0, 0.01f, -0.04f), P(PieceKind.HeaterCap, 0.165f, 0, 0), P(PieceKind.Cable, 0.27f, 0, 0) } },
            { EquipType.Light,
                new[] { P(PieceKind.LightBar, 0, 0, 0), P(PieceKind.Board, 0, 0.005f, 0), P(PieceKind.LedStrip, 0, 0.013f, 0),
                    P(PieceKind.Lens, 0, 0.032f, 0), P(PieceKind.Cable, 0.23f, 0, 0) } },
            { EquipType.AirPump,
                new[] { P(PieceKind.PumpBox, 0, 0, 0), P(PieceKind.Magnet, -0.035f, 0.008f, 0), P(PieceKind.Diaphragm, 0.035f, 0.008f, 0),
                    P(PieceKind.Valve, 0.035f, 0.02f, 0), P(PieceKind.PumpLid, 0, 0.064f, 0), P(PieceKind.Cable, 0.15f, 0, 0) } },
            { EquipType.Skimmer,
                new[] { P(PieceKind.SkimBody, 0, 0, 0), P(PieceKind.Motor, 0.11f, 0, 0), P(PieceKind.Impeller, 0.11f, 0.046f, 0),
                    P(PieceKind.Seal, 0, 0.222f, 0), P(PieceKind.SkimCup, 0, 0.228f, 0), P(PieceKind.IntakeTube, -0.1f, 0, 0, -90) } },
        };

        public static PieceDef[] Layout(EquipType t) => layouts.TryGetValue(t, out var l) ? l : layouts[EquipType.Filter];

        /// <summary>Mat spot for piece <paramref name="i"/> (1..): a row along the front edge of the bench.</summary>
        public static Vector3 Slot(int i)
        {
            int s = Mathf.Clamp(i - 1, 0, 5);
            return new Vector3(-0.65f + s * 0.26f, Top + 0.004f, 0.25f);
        }

        public static string Name(PieceKind k)
        {
            switch (k)
            {
                case PieceKind.FilterBox: return "Filter housing";
                case PieceKind.Motor: return "Motor";
                case PieceKind.Impeller: return "Impeller";
                case PieceKind.Sponge: return "Filter sponge";
                case PieceKind.Seal: return "Rubber seal";
                case PieceKind.IntakeTube: return "Intake tube";
                case PieceKind.Lid: return "Lid";
                case PieceKind.GlassTube: return "Glass tube";
                case PieceKind.Coil: return "Heating coil";
                case PieceKind.Thermostat: return "Thermostat";
                case PieceKind.SuctionCups: return "Suction cups";
                case PieceKind.HeaterCap: return "Dial cap";
                case PieceKind.Cable: return "Power cable";
                case PieceKind.LightBar: return "Light housing";
                case PieceKind.Board: return "Driver board";
                case PieceKind.LedStrip: return "LED strip";
                case PieceKind.Lens: return "Lens";
                case PieceKind.PumpBox: return "Pump housing";
                case PieceKind.Magnet: return "Magnet";
                case PieceKind.Diaphragm: return "Diaphragm";
                case PieceKind.Valve: return "Valve";
                case PieceKind.PumpLid: return "Pump lid";
                case PieceKind.SkimBody: return "Skimmer body";
                case PieceKind.SkimCup: return "Collection cup";
            }
            return k.ToString();
        }

        public static string Defect(PieceKind k)
        {
            switch (k)
            {
                case PieceKind.Motor: return "BURNT WINDING";
                case PieceKind.Impeller: return "SNAPPED BLADE";
                case PieceKind.Sponge: return "CRUMBLING FOAM";
                case PieceKind.Seal: return "SPLIT SEAL";
                case PieceKind.IntakeTube: return "CRACKED TUBE";
                case PieceKind.Lid: case PieceKind.PumpLid: return "CRACKED LID";
                case PieceKind.Coil: return "BURNT-OUT COIL";
                case PieceKind.Thermostat: return "FRIED THERMOSTAT";
                case PieceKind.SuctionCups: return "PERISHED RUBBER";
                case PieceKind.HeaterCap: return "CRACKED CAP";
                case PieceKind.Cable: return "CHEWED CABLE";
                case PieceKind.Board: return "BLOWN CAPACITOR";
                case PieceKind.LedStrip: return "DEAD LEDS";
                case PieceKind.Lens: return "CRACKED LENS";
                case PieceKind.Magnet: return "CRACKED MAGNET";
                case PieceKind.Diaphragm: return "TORN DIAPHRAGM";
                case PieceKind.Valve: return "STUCK VALVE";
                case PieceKind.SkimCup: return "CRACKED CUP";
            }
            return "BROKEN";
        }

        public static DefectLook Look(PieceKind k)
        {
            switch (k)
            {
                case PieceKind.Motor: case PieceKind.Coil: case PieceKind.Thermostat: case PieceKind.Board: case PieceKind.LedStrip:
                    return DefectLook.Scorch;
                case PieceKind.Sponge: case PieceKind.Seal: case PieceKind.SuctionCups: case PieceKind.Cable: case PieceKind.Diaphragm:
                    return DefectLook.Tear;
            }
            return DefectLook.Crack;
        }

        /// <summary>Electrical pieces spark when they're bad.</summary>
        public static bool Sparky(PieceKind k) => k == PieceKind.Motor || k == PieceKind.Board || k == PieceKind.Cable
            || k == PieceKind.Coil || k == PieceKind.Thermostat || k == PieceKind.LedStrip;

        // ------------------------------------------------------------------ rules (pure: server and client prompts agree)
        /// <summary>The piece the next unscrew takes off (-1 = all off).</summary>
        public static int TopPiece(BenchState b)
        {
            for (int i = b.pieces.Count - 1; i >= 1; i--) if (b.pieces[i].state == OnDevice) return i;
            return -1;
        }

        /// <summary>The piece that goes back on next (-1 = none left on the mat).</summary>
        public static int NextFit(BenchState b)
        {
            for (int i = 1; i < b.pieces.Count; i++) if (b.pieces[i].state == OnMat) return i;
            return -1;
        }

        public static int Missing(BenchState b)
        {
            for (int i = 1; i < b.pieces.Count; i++) if (b.pieces[i].state == Scrapped) return i;
            return -1;
        }

        public static int Grimiest(BenchState b)
        {
            int best = -1;
            float d = CleanDirt;
            for (int i = 0; i < b.pieces.Count; i++) if (b.pieces[i].state != Scrapped && b.pieces[i].dirt > d)
            {
                d = b.pieces[i].dirt;
                best = i;
            }
            return best;
        }

        /// <summary>Why the device can't go back together yet (null = it can).</summary>
        public static string AssembleBlock(BenchState b)
        {
            if (b.stage < 2) return "Take it apart first";
            int m = Missing(b);
            if (m >= 0) return "The " + Name(b.pieces[m].kind).ToLowerInvariant() + " is missing: fit a new one from the Spare Parts Kit";
            int g = Grimiest(b);
            if (g >= 0) return "Clean every part first (the " + Name(b.pieces[g].kind).ToLowerInvariant() + " is still grimy)";
            return null;
        }

        public static float Clean01(BenchState b)
        {
            if (b.pieces.Count == 0) return 1f;
            float s = 0;
            int n = 0;
            foreach (var p in b.pieces) if (p.state != Scrapped) { s += 1f - Mathf.Clamp01(p.dirt / 0.9f); n++; }
            return n > 0 ? s / n : 1f;
        }

        public static bool Near(Vector3 player, Vector3 benchPos) => Vector3.Distance(player, benchPos) < Reach;
    }
}
