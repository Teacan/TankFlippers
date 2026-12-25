using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>A fingerprint of everything the game makes in code: models, tools, people, fish, tanks, sounds, icons and every place.
    /// Run it before and after a change that must not change anything (tidying up, splitting files) and compare the two print.txt.
    /// Lines that differ between two runs of the same build move or are left to chance (fish, walkers): ignore those.</summary>
    public static partial class TestBot
    {
        static readonly SortedDictionary<string, uint> prints = new SortedDictionary<string, uint>(StringComparer.Ordinal);

        static uint Mix(uint h, uint v) => (h ^ v) * 16777619u;
        static uint Mix(uint h, float v) => Mix(h, (uint)BitConverter.SingleToInt32Bits(v));
        static uint Mix(uint h, Vector3 v) => Mix(Mix(Mix(h, v.x), v.y), v.z);

        static uint PrintOf(Mesh m)
        {
            uint h = 2166136261u;
            if (m == null) return h;
            if (!m.isReadable) return Mix(h, (uint)m.vertexCount);
            foreach (var v in m.vertices) h = Mix(h, v);
            foreach (var n in m.normals) h = Mix(h, n);
            foreach (var u in m.uv) h = Mix(Mix(h, u.x), u.y);
            foreach (var c in m.colors32) h = Mix(h, (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24));
            for (int s = 0; s < m.subMeshCount; s++) foreach (int i in m.GetIndices(s)) h = Mix(h, (uint)i);
            return h;
        }

        static uint PrintOf(Texture2D t)
        {
            uint h = 2166136261u;
            if (t == null) return h;
            h = Mix(Mix(h, (uint)t.width), (uint)t.height);
            if (t.isReadable) foreach (var c in t.GetPixels32()) h = Mix(h, (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24));
            return h;
        }

        static uint PrintOf(AudioClip a)
        {
            uint h = 2166136261u;
            if (a == null) return h;
            var d = new float[a.samples * a.channels];
            if (a.GetData(d, 0)) foreach (float v in d) h = Mix(h, v);
            return h;
        }

        /// <summary>All meshes below something, with where they are (seen from `root`, to the centimetre).</summary>
        static uint PrintOf(Transform t, Transform root)
        {
            uint sum = 0;
            foreach (var f in t.GetComponentsInChildren<MeshFilter>(true))
            {
                var p = root.InverseTransformPoint(f.transform.position) * 100f;
                var h = Mix(Mix(Mix(PrintOf(f.sharedMesh), (uint)Mathf.RoundToInt(p.x)), (uint)Mathf.RoundToInt(p.y)),
                    (uint)Mathf.RoundToInt(p.z));
                sum += h;
            }
            foreach (var c in t.GetComponentsInChildren<BoxCollider>(true)) sum += Mix(Mix(2166136261u, c.size), c.center);
            return sum;
        }

        static void Print(string key, Func<uint> make)
        {
            uint h;
            try { h = make(); }
            catch (Exception e) { h = 0; Log("no print of " + key + ": " + e.GetType().Name); }
            prints[key] = prints.TryGetValue(key, out uint old) ? old + h : h;
        }

        static void Print(string key, GameObject go)
        {
            Print(key, () => PrintOf(go.transform, go.transform));
            UnityEngine.Object.DestroyImmediate(go);
        }

        static IEnumerator PrintArt()
        {
            foreach (PM m in Enum.GetValues(typeof(PM)))
            {
                Print("model " + m, () => PrintOf(PropArt.Get(m)));
                Print("model " + m + " broken", () => PrintOf(PropArt.Get(m, true)));
                if (PropArt.HasLid(m))
                    Print("model " + m + " lid", () => PrintOf(PropArt.ChestLid(m, false)) + PrintOf(PropArt.ChestBody(m, false)));
            }
            yield return null;
            foreach (PieceKind k in Enum.GetValues(typeof(PieceKind)))
                Print("bench " + k, () => PrintOf(BenchArt.Piece(k)) + PrintOf(BenchArt.Grime(k)) + PrintOf(BenchArt.Damage(k)));
            for (int tier = 1; tier <= 3; tier++)
                foreach (ToolId t in Enum.GetValues(typeof(ToolId)))
                    foreach (bool hand in new[] { false, true })
                    {
                        var on = new GameObject("Tool");
                        try { ToolArt.Build(t, on.transform, hand, tier); }
                        catch (Exception e) { Log("tool " + t + ": " + e.GetType().Name); }
                        Print("tool " + t + " " + tier + (hand ? " hand" : ""), on);
                    }
            int named = CharArt.PlayerCount + Crowd.Looks;
            for (int i = 0; i < named + Crowd.Count; i++)
            {
                var on = new GameObject("Body");
                CharArt.Build(on.transform, i < CharArt.PlayerCount ? CharArt.PlayerLook(i)
                    : CharArt.Of(i < named ? Crowd.Named(i - CharArt.PlayerCount + 1) : Crowd.Citizen(i - named)), 0);
                Print("body " + i, on);
                if (i % 10 == 0) yield return null;
            }
            foreach (var s in FishDB.All)
            {
                Print("fish " + s.name, () => PrintOf(FishArt.Get(s).mesh));
                Print("fish " + s.name + " skin", () => PrintOf(FishArt.Get(s).body.mainTexture as Texture2D));
            }
            yield return null;
            for (int i = 0; i < 90; i++)
            {
                bool land = BackArt.IsLand(i % BackArt.Count);
                var on = new GameObject("Tank");
                var spec = new TankSpec
                {
                    size = new Vector3(1f, 0.5f, 0.45f), stand = i % 3, standHeight = 0.7f, frame = i % 4, background = i % BackArt.Count,
                    substrate = i % 48, seed = 3 + i, water = land ? Water.Land : Water.Fresh, shape = land ? 0 : i / 7 % 8
                };
                try { TankView.Build(on.transform, spec, Vector3.zero, 0, 90 + i); }
                catch (Exception e) { Log("tank " + i + ": " + e.GetType().Name); }
                Print("tank " + i.ToString("00"), on);
                if (i % 6 == 0) yield return null;
            }
            foreach (var part in ShopLooks.All)
                foreach (var l in part)
                    Print("look " + l.name, () => PrintOf(LookTex.Get(l, 128)));
            foreach (string f in new[] { "clips", "loopClips" })
            {
                int n = 0;
                foreach (var a in (AudioClip[])typeof(Sfx).GetField(f, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))
                    Print("sound " + f + " " + n++, () => PrintOf(a));
            }
            Print("sound music", () => PrintOf(Music.Loop(0)) + PrintOf(Music.Loop(6)));
            yield return null;
            foreach (string g in (string[])typeof(IconPainter).GetField("All",
                BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public).GetValue(null))
                Print("icon " + g, () => PrintOf(IconPainter.Glyph(g).texture));
            foreach (var s in RadioDB.Songs) Print("cover " + s.title, () => PrintOf(IconPainter.Cover(s).texture));
        }

        static void PrintPlace(int loc)
        {
            var root = World.I.root;
            foreach (Transform c in root)
            {
                if (c.name != "Town")
                {
                    Print("place " + loc.ToString("00") + " " + c.name, () => PrintOf(c, root));
                    continue;
                }
                foreach (Transform d in c) Print("place " + loc.ToString("00") + " Town/" + d.name, () => PrintOf(d, root));
            }
        }

        public static IEnumerator Print()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(0);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            World.I.TestHoldNpc = true;
            if (Boot.Arg("what", "art") == "art") yield return PrintArt();
            else
            {
                int from = int.Parse(Boot.Arg("from", "0")), to = int.Parse(Boot.Arg("to", "18"));
                Meta.I.xp = 30000;
                var rng = new System.Random(5);
                if (from == 0) PrintPlace(0);
                for (int loc = Mathf.Max(1, from); loc <= to; loc++)
                {
                    if (!Locations.IsDayJob(loc)) continue;
                    Meta.I.board.Insert(0, Jobs.Make(loc, rng, Meta.I.Level));
                    Cmd(w => w.B(TF.Cmd.AcceptJob).I(0));
                    yield return new WaitForSeconds(0.3f);
                    Cmd(w => w.B(TF.Cmd.Travel).I(1));
                    yield return new WaitForSeconds(2f);
                    PrintPlace(loc);
                }
            }
            var o = new StringBuilder();
            foreach (var kv in prints) o.Append(kv.Key).Append(' ').Append(kv.Value.ToString("x8")).Append('\n');
            File.WriteAllText(Path.Combine(Boot.Arg("shotdir", "."), "print.txt"), o.ToString());
            Log("prints " + prints.Count + "  PRINT OK");
            Application.Quit();
        }
    }
}
