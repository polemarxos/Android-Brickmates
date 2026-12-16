using System.Collections;
using System.IO;
using UnityEngine;

namespace Brickmates
{
    /// <summary>
    /// Screenshots taken by the build server: the desktop build is started with "-shots &lt;folder&gt;",
    /// plays itself (both paddles on autopilot) in every theme, saves JPGs and quits. Nothing goes online.
    /// </summary>
    public partial class Game
    {
        bool shots;

        static string ShotsDir()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-shots") return a[i + 1];
            return null;
        }

        void Start()
        {
            string dir = ShotsDir();
            if (dir == null) return;
            shots = true;
            StartCoroutine(ShotsRun(dir));
        }

        IEnumerator Capture(string dir, string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToJPG(88));
            Destroy(tex);
            Debug.Log("[Brickmates] Screenshot " + name + " " + Screen.width + "x" + Screen.height);
        }

        IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (screen == Scr.Play)
                {
                    sim.pad[0].ai = true;
                    sim.god = true;
                    if (sim.cleared || sim.over) { sim.Start(sim.level); sim.god = true; }
                }
                yield return null;
            }
        }

        static readonly int[] ShotLevels = { 7, 3, 12, 5, 9, 14, 21, 10, 6, 4, 18, 11, 8 };

        IEnumerator ShotsRun(string dir)
        {
            Time.captureFramerate = 30;
            Save.SeenHelp = true;
            Save.Sound = false;
            Save.MaxLevel = 23;
            Save.LastLevel = 7;
            Save.Theme = 0;
            yield return Frames(90);
            yield return Capture(dir, "1.jpg");

            for (int i = 0; i < Theme.All.Length; i++)
            {
                Save.Theme = i;
                th = Theme.Current;
                if (th != Theme.All[i]) { Festival.Force = Theme.All[i].fest; th = Theme.Current; }
                StartSolo(ShotLevels[i % ShotLevels.Length]);
                yield return Frames(170);
                string name = "t_" + Theme.All[i].id + ".jpg";
                yield return Capture(dir, name);
                if (i < 3) File.Copy(Path.Combine(dir, name), Path.Combine(dir, (i + 2) + ".jpg"), true);
                Festival.Force = null;
            }

            Save.Theme = 0;
            screen = Scr.Themes; scroll = 0f;
            yield return Frames(20);
            yield return Capture(dir, "5.jpg");

            screen = Scr.Levels; scroll = 0f; pickForRoom = false;
            yield return Frames(20);
            yield return Capture(dir, "6.jpg");

            screen = Scr.Online; onlineStep = 1;
            net.offline = true; net.Create();
            yield return Frames(20);
            yield return Capture(dir, "7.jpg");
            net.Stop();

            // the title while a seasonal event is on
            Festival.Force = Fest.Christmas;
            Save.Theme = Theme.IndexOf(Fest.Christmas);
            screen = Scr.Title;
            yield return Frames(60);
            yield return Capture(dir, "festtitle.jpg");

            Debug.Log("[Brickmates] Screenshots done");
            Application.Quit();
        }
    }
}
