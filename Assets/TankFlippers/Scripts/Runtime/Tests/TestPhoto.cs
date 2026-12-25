using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    // The photo mode ([K]).
    public static partial class TestBot
    {
        /// <summary>-tf_test photo: opens it, flies, goes through filters, shapes, blur, poses and faces, saves pictures (looks at size and
        /// content), stops the time, leaves and checks that everything is as before (ph_* = the screen, TankFlippers_* = the
        /// saved pictures): PHOTO OK / FAIL.</summary>
        public static IEnumerator PhotoTest()
        {
            Options.Name = "Tester";
            Options.Char = TestChar(1);
            Session.Delete(5);
            Session.Host(5, false);
            yield return WaitGame();
            Meta.I.tutorialDone = true;
            yield return new WaitForSeconds(1.5f);
            HUD.CloseAllPopups();
            bool ok = true;
            void Check(string what, bool good) { ok &= good; Log(what + (good ? "  OK" : "  FAIL")); }
            PhotoMode.Folder = Boot.ShotDir;
            var cam = PlayerController.Cam;
            // the meadow on the hill, the town below
            var at = new Vector3(9f, 0, 196f);
            at.y = Locations.GroundY(World.I.info, World.I.root, at);
            yield return LookFrom(at, at + new Vector3(1f, 1.2f, 12f));
            int mask = cam.cullingMask;
            var hud = HUD.I.canvas;
            In.FakeKey = Key.K;
            In.FakeKeyFrame = Time.frameCount + 1;
            yield return null;
            yield return null;
            Check("[K] opens it", PhotoMode.On);
            if (!PhotoMode.On) { Log("PHOTO FAIL"); Application.Quit(1); yield break; }
            Check("the screen is empty", !hud.enabled);
            Check("you can be seen", (cam.cullingMask & 1 << Layers.LocalPlayer) != 0 && (cam.cullingMask & 1 << Layers.ViewModel) == 0);
            var p = PhotoMode.I;
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("ph_bar");
            // fly round to the front
            p.Place(at + new Vector3(0.9f, 1.5f, 2.7f), at + new Vector3(0, 1.25f, 0));
            p.Next(PhotoMode.Pose, 1);
            yield return new WaitForSeconds(0.7f);
            string[] files = new string[8];
            int n = 0;
            IEnumerator Take(string what, int w, int h)
            {
                PhotoMode.LastFile = "";
                In.FakeLMBFrame = Time.frameCount + 1;
                float t0 = Time.realtimeSinceStartup;
                while (PhotoMode.LastFile == "" && Time.realtimeSinceStartup - t0 < 15f) yield return null;
                string f = PhotoMode.LastFile;
                if (f == "") { Check(what + ": saved", false); yield break; }
                var tex = new Texture2D(2, 2);
                tex.LoadImage(File.ReadAllBytes(f));
                var a = tex.GetPixel(tex.width / 2, tex.height / 4);
                var b = tex.GetPixel(tex.width / 2, tex.height * 9 / 10);
                Check(what + ": " + tex.width + "x" + tex.height + " in " + (Time.realtimeSinceStartup - t0).ToString("F1") + " s, below "
                    + ColorUtility.ToHtmlStringRGBA(a) + ", above " + ColorUtility.ToHtmlStringRGBA(b),
                    Mathf.Abs(tex.width - w) <= 2 && Mathf.Abs(tex.height - h) <= 2 && a.a > 0.99f && a != b);
                Object.Destroy(tex);
                string to = Path.Combine(Path.GetDirectoryName(f), "photo" + n + ".png");
                if (File.Exists(to)) File.Delete(to);
                File.Move(f, to);
                files[n++] = to;
            }
            yield return Take("4K", 3840, 2160);
            p.set[PhotoMode.Size].at = 0;
            p.Next(PhotoMode.Shape, 2);
            p.Next(PhotoMode.Face, 1);
            p.Next(PhotoMode.Blur, 1);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("ph_square");
            yield return Take("square, soft blur", 1080, 1080);
            p.Next(PhotoMode.Shape, -1);
            p.Next(PhotoMode.Blur, 1);
            p.Next(PhotoMode.Filter, 1);
            yield return new WaitForSeconds(0.8f);
            yield return Take("wide, sunny, strong blur", 1920, 823);
            p.Next(PhotoMode.Shape, -1);
            p.Next(PhotoMode.Blur, 1);
            for (int i = 2; i <= 7; i++)
            {
                p.Next(PhotoMode.Filter, 1);
                p.Next(PhotoMode.Face, 1);
                yield return new WaitForSeconds(0.35f);
                yield return Boot.Shot("ph_f" + i);
            }
            // the time stands still, the camera doesn't
            p.Next(PhotoMode.Stop, 1);
            float t = Time.time;
            for (int i = 0; i < 10; i++) yield return null;
            Check("time stands still", Time.time - t < 0.001f && Time.timeScale == 0);
            var was = cam.transform.position;
            In.FakeHold = Key.Space;
            for (int i = 0; i < 20; i++) yield return null;
            In.FakeHold = Key.None;
            Check("the camera still flies: " + (cam.transform.position - was).ToString("F2"), cam.transform.position.y - was.y > 0.2f);
            In.FakeKeyFrame = Time.frameCount + 1;
            yield return null;
            yield return null;
            yield return null;
            Check("[K] leaves it", !PhotoMode.On && Time.timeScale == 1f);
            Check("everything is back", hud.enabled && cam.cullingMask == mask && cam.transform.localPosition == Vector3.zero
                && !Carry.ShowSelf);
            Check("your own head is not in the way", PhotoMode.Hidden);
            yield return new WaitForSeconds(0.5f);
            yield return Boot.Shot("ph_after");
            Log(ok ? "PHOTO OK" : "PHOTO FAIL");
            Application.Quit(ok ? 0 : 1);
        }
    }
}
