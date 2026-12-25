using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Everybody who isn't a player in rows (-tf_test chars): the ones with a name, the passers-by, how they walk, what they do
    /// with
    /// their hands, how they sit, their faces. -tf_what cast,town,walk,ways,hits,sit,faces = only these.</summary>
    public static partial class TestBot
    {
        static Transform crowdRoot;

        static CharRig Stand(CharLook l, float x, float z, float yaw = 180f)
        {
            var h = new GameObject("C").transform;
            h.SetParent(crowdRoot, false);
            h.localPosition = new Vector3(x, 0, z);
            h.localRotation = Quaternion.Euler(0, yaw, 0);
            return CharArt.Build(h, l, 0);
        }

        /// <summary>A row of n, its picture, and away with it.</summary>
        static IEnumerator Row(string name, int n, float gap, System.Func<int, float, CharRig> make, float wait = 0.6f, float fov = 0f,
            float eye = 1.05f,
            float pitch = 3f, float yaw = 0f)
        {
            foreach (Transform t in crowdRoot) Object.Destroy(t.gameObject);
            yield return null;
            for (int i = 0; i < n; i++) make(i, (i - (n - 1) * 0.5f) * gap);
            Boot.Cam.fieldOfView = fov > 0 ? fov : 2f * Mathf.Atan(n * gap * 0.5f / 7f * 9f / 16f) * Mathf.Rad2Deg;
            var q = Quaternion.Euler(pitch, yaw, 0);
            Boot.Cam.transform.rotation = q;
            Boot.Cam.transform.position = new Vector3(0, eye, 0) - q * Vector3.forward * 7f;
            yield return new WaitForSeconds(wait);
            yield return Boot.Shot(name);
        }

        public static IEnumerator Chars(Transform world)
        {
            Boot.SetSky(Mats.Hex("8ab8e0"), Mats.Hex("c8e0f0"), Mats.Hex("506070"), 0, 0);
            Boot.SetLighting(new Color(1f, 0.96f, 0.9f), 1.25f, new Vector3(40, 160, 0), new Color(0.62f, 0.68f, 0.8f),
                new Color(0.4f, 0.38f, 0.34f));
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.SetParent(world, false);
            floor.transform.localScale = new Vector3(6, 1, 6);
            floor.GetComponent<MeshRenderer>().sharedMaterial = Mats.Toon(Mats.Hex("d8d0c4"));
            crowdRoot = new GameObject("Crowd").transform;
            crowdRoot.SetParent(world, false);
            string what = "," + Boot.Arg("what", "cast,town,walk,ways,hits,sit,faces") + ",";
            bool Is(string s) => what.Contains("," + s + ",");
            // everybody can be built, and how long that takes
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int tris = 0, most = 0, bad = 0;
            var all = new List<CharLook>();
            for (int i = 1; i <= Crowd.Looks; i++) all.Add(CharArt.NpcLook(i));
            for (int i = 0; i < Crowd.Count; i++) all.Add(CharArt.Of(Crowd.Citizen(i)));
            foreach (var l in all)
            {
                var r = Stand(l, 0, 40);
                int n = 0;
                foreach (var q in r.GetComponentsInChildren<SkinnedMeshRenderer>()) n += (int)q.sharedMesh.GetIndexCount(0) / 3;
                tris += n;
                most = Mathf.Max(most, n);
                if (r.palmR == null || r.head == null || r.face == null || r.height < 0.6f || r.height > 2.4f)
                {
                    bad++;
                    Log("odd body: " + l.npc.no);
                }
            }
            Log($"{all.Count} people in {clock.ElapsedMilliseconds} ms, {tris / all.Count} triangles each, at most {most}");
            foreach (var name in new[] { "Tourist", "Toddler", "Grandma", "Handy Hank", "Shopper" })
                for (int id = 1; id < 40; id++) if (Crowd.Pick(name, id) != Crowd.Pick(name, id)) bad++;
            var seen = new HashSet<Person>();
            for (int i = 0; i < 40; i++) if (!seen.Add(Crowd.Walker(i))) bad++;
            var one = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 20; i++) Stand(all[i], 0, 40);
            Log($"twenty more of the same in {one.ElapsedMilliseconds} ms");

            if (Is("cast"))
            {
                for (int k = 0; k < 3; k++) yield return Row("ch0_cast" + k, 9, 1.05f,
                    (i, x) => Stand(CharArt.NpcLook(1 + k * 9 + i), x, 0));
                yield return Row("ch0_with", 9, 1.05f, (i, x) => Stand(i % 2 == 0 ? CharArt.PlayerLook(i) : CharArt.NpcLook(i * 2), x, 0));
                for (int k = 0; k < 3; k++) yield return Row("ch0_side" + k, 9, 1.05f,
                    (i, x) => Stand(CharArt.NpcLook(1 + k * 9 + i), x, 0, 90f));
            }
            if (Is("town"))
                for (int k = 0; k * 10 < Crowd.Count; k++)
                    yield return Row("ch1_town" + k, Mathf.Min(10, Crowd.Count - k * 10), 0.92f,
                        (i, x) => Stand(CharArt.Of(Crowd.Citizen(k * 10 + i)), x, 0));
            if (Is("walk"))
            {
                // one of every way to walk, caught at eight moments of two steps, from the side and from the front
                var who = new List<CharLook>();
                foreach (Gait g in System.Enum.GetValues(typeof(Gait)))
                {
                    var l = all.Find(a => a.npc.gait == g);
                    if (l != null) who.Add(l);
                }
                foreach (var l in who)
                    for (int side = 0; side < 2; side++)
                        yield return Row("ch2_" + l.npc.gait + (side == 0 ? "_side" : "_front"), 8, 1.0f, (i, x) =>
                        {
                            var r = Stand(l, x, 0, side == 0 ? 90f : 180f);
                            r.speed = l.npc.gait == Gait.Shuffle ? 0.8f : l.npc.gait == Gait.Jog ? 2.6f : 1.4f;
                            r.npc.Skip(i / 8f);
                            return r;
                        }, 0.9f);
            }
            if (Is("ways"))
            {
                // every little thing hands do, on a slim one and on a round one
                var g = (Gesture[])System.Enum.GetValues(typeof(Gesture));
                foreach (int no in new[] { 14, 5, 101, 122 })
                    for (int k = 0; k * 7 < g.Length; k++)
                        yield return Row("ch3_" + no + "_" + k, 7, 1.15f, (i, x) =>
                        {
                            var r = Stand(no < 100 ? CharArt.NpcLook(no) : CharArt.Of(Crowd.Citizen(no - 100)), x, 0, 165f);
                            r.npc.Do(k * 7 + i < g.Length ? g[k * 7 + i] : Gesture.None);
                            return r;
                        }, 1.1f);
                int[] emotes = { 1, 2, 4, 6, 7, 10, 11 };
                foreach (int no in new[] { 4, 12, 102, 145 })
                    yield return Row("ch4_" + no, 8, 1.1f, (i, x) =>
                    {
                        var r = Stand(no < 100 ? CharArt.NpcLook(no) : CharArt.Of(Crowd.Citizen(no - 100)), x, 0, 160f);
                        if (i < 7) r.emote = emotes[i];
                        else r.talkT = 9f;
                        if (r.emote == 10) r.expr = BodyArt.ExprAngry;
                        if (r.emote == 6) NpcArt.Phone(r);
                        return r;
                    }, 1.1f);
                yield return Row("ch4_phone_back", 5, 1.1f, (i, x) =>
                {
                    var r = Stand(CharArt.Of(Crowd.Citizen(i * 5)), x, 0, 20f);
                    r.emote = 6;
                    NpcArt.Phone(r);
                    return r;
                }, 1.1f, 0, 1.6f, 14f);
            }
            if (Is("hits"))
                for (int kind = 0; kind < 5; kind++)
                    yield return Row("ch5_hit" + kind, 6, 1.2f, (i, x) =>
                    {
                        var r = Stand(CharArt.Of(Crowd.Citizen(i * 7 + kind)), x, 0, 165f);
                        r.react = kind;
                        r.reactAge = 0.15f + i * 0.35f;
                        r.reactFrom = Vector3.forward;
                        r.expr = kind == 0 ? BodyArt.ExprDizzy : kind < 3 ? BodyArt.ExprSputter : BodyArt.ExprShocked;
                        return r;
                    }, 0.25f);
            if (Is("sit"))
                yield return Row("ch6_sit", 7, 1.2f, (i, x) =>
                {
                    var r = Stand(CharArt.Of(i < 4 ? Crowd.Patient(i) : Crowd.Citizen(i * 6)), x, 0, 145f);
                    r.transform.parent.localPosition += Vector3.up * 0.3f;
                    r.emote = 5;
                    r.npc.seat = 0.28f;
                    r.npc.fright = i == 2 ? 1f : 0f;
                    r.npc.soreCheek = i == 1;
                    r.npc.lying = i == 3;
                    r.npc.pain = i == 3 ? 1f : 0f;
                    if (i == 3) r.npc.seatLean = -52f;
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    box.SetParent(r.transform.parent, false);
                    box.localPosition = new Vector3(0, 0.0f, -0.05f);
                    box.localScale = new Vector3(0.6f, 0.38f, 0.5f);
                    return r;
                }, 1.1f);
            if (Is("faces"))
            {
                for (int k = 0; k < 9; k++)
                    yield return Row("ch7_face" + k, 3, 0.75f, (i, x) => Stand(CharArt.NpcLook(1 + k * 3 + i), x, 0, 172f), 0.7f, 11f,
                        1.25f, 2f);
                foreach (int no in new[] { 4, 101, 122, 148 })
                    yield return Row("ch8_expr" + no, 8, 0.62f, (i, x) =>
                    {
                        var r = Stand(no < 100 ? CharArt.NpcLook(no) : CharArt.Of(Crowd.Citizen(no - 100)), x, 0, 175f);
                        r.expr = i;
                        return r;
                    }, 0.8f, 22f, no == 148 ? 0.95f : 1.25f, 2f);
            }
            Log(bad == 0 ? "CHARS OK" : "CHARS FAIL: " + bad);
            Application.Quit();
        }
    }
}
