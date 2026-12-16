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

        IEnumerator Play(string dir, string name, int themeIndex, int level, int frames = 170)
        {
            Save.Theme = themeIndex;
            var t = Theme.Get(themeIndex);
            if (!t.Usable) Festival.Force = t.fest;
            th = Theme.Current;
            StartSolo(level);
            yield return Frames(frames);
            yield return Capture(dir, name);
            Festival.Force = null;
        }

        IEnumerator ShotsRun(string dir)
        {
            Time.captureFramerate = 30;
            Save.SeenHelp = true;
            Save.Sound = false;
            Save.MaxLevel = 23;
            Save.LastLevel = 7;
            Save.Theme = 0;
            Save.Gold = 1250;
            yield return Frames(90);
            yield return Capture(dir, "1.jpg");

            for (int i = 0; i < Theme.All.Length; i++)
            {
                string name = "t_" + Theme.All[i].id + ".jpg";
                yield return Play(dir, name, i, ShotLevels[i % ShotLevels.Length]);
                if (i < 3) File.Copy(Path.Combine(dir, name), Path.Combine(dir, (i + 2) + ".jpg"), true);
            }

            // online look: each half in its player's theme (here Buddy stands in for the mate)
            shotSplit = true;
            pth = Theme.All[5];
            Save.Theme = 0; th = Theme.Current;
            StartSolo(9); shotSplit = true; pth = Theme.All[5];
            yield return Frames(170);
            yield return Capture(dir, "split1.jpg");
            Festival.Force = Fest.Christmas;
            Save.Theme = Theme.IndexOf(Fest.Christmas); th = Theme.Current;
            StartSolo(13); shotSplit = true; pth = Theme.All[1];
            yield return Frames(170);
            yield return Capture(dir, "split2.jpg");
            Festival.Force = null;
            shotSplit = false; pth = null;

            // cosmetics: rainbow trail, gold paddle, confetti
            foreach (var id in new[] { "tr_rainbow", "sk_gold", "fx_confetti", "bl_disco" }) { Save.Own(id); Cos.Equip(Cos.Find(id)); }
            yield return Play(dir, "cosmetics.jpg", 4, 6);
            foreach (var id in new[] { "ev_xmas_tr2", "ev_xmas_sk1", "ev_xmas_fx1", "ev_xmas_bl2" }) { Save.Own(id); Cos.Equip(Cos.Find(id)); }
            yield return Play(dir, "cosmetics2.jpg", Theme.IndexOfId("space"), 11);
            foreach (var id in new[] { "tr_none", "sk_theme", "fx_squares", "bl_theme" }) Cos.Equip(Cos.Find(id));

            // power-ups on: lasers, shield and aim guide on my paddle, magnet on Buddy's, a fireball
            Save.Theme = 0; th = Theme.Current;
            StartSolo(8);
            for (int f = 0; f < 120; f++)
            {
                sim.pad[0].laserT = 5f; sim.pad[0].shield = true; sim.pad[0].aimT = 5f; sim.pad[1].magnetT = 5f; sim.fireT = 3f;
                sim.pad[0].ai = true; sim.god = true;
                yield return null;
            }
            yield return Capture(dir, "powerups.jpg");

            Save.Theme = 0;
            screen = Scr.Themes; scroll = 0f;
            yield return Frames(20);
            yield return Capture(dir, "5.jpg");

            screen = Scr.Levels; scroll = 0f; pickForRoom = false;
            yield return Frames(20);
            yield return Capture(dir, "6.jpg");

            screen = Scr.Online; onlineStep = 0;
            yield return Frames(20);
            yield return Capture(dir, "7.jpg");

            net.offline = true; net.Create(true, 7); onlineStep = 1;
            yield return Frames(20);
            yield return Capture(dir, "8.jpg");
            net.Stop();
            net.offline = true; net.Browse(); onlineStep = 3;
            yield return Frames(20);
            yield return Capture(dir, "rooms.jpg");
            net.Stop(); onlineStep = 0;

            var et = Theme.All[4].Clone();
            et.rows[0] = new Color(1f, 0.4f, 0.6f);
            OpenEditor(0, et, true);
            yield return Frames(60);
            yield return Capture(dir, "9.jpg");
            ed = null;

            screen = Scr.Style; shopKind = 0; scroll = 0f;
            yield return Frames(60);
            yield return Capture(dir, "10.jpg");

            screen = Scr.Style; shopKind = Cos.Ball; scroll = 0f;
            yield return Frames(30);
            yield return Capture(dir, "balls.jpg");

            // scrolled lists: nothing may be drawn over tabs, headers or the preview
            shopKind = Cos.Trail; scroll = 700f;
            yield return Frames(10);
            yield return Capture(dir, "shop_scrolled.jpg");
            screen = Scr.Themes; scroll = 1400f;
            yield return Frames(10);
            yield return Capture(dir, "themes_scrolled.jpg");
            screen = Scr.Levels; scroll = 700f; pickForRoom = false;
            yield return Frames(10);
            yield return Capture(dir, "levels_scrolled.jpg");
            screen = Scr.Help; scroll = 300f;
            yield return Frames(10);
            yield return Capture(dir, "help.jpg");
            screen = Scr.Settings; scroll = 0f;
            yield return Frames(10);
            yield return Capture(dir, "settings.jpg");

            screen = Scr.Awards; scroll = 0f;
            yield return Frames(20);
            yield return Capture(dir, "11.jpg");
            scroll = 1500f;
            yield return Frames(10);
            yield return Capture(dir, "awards_scrolled.jpg");

            Festival.Force = Fest.Christmas;
            Save.Own("ev_xmas_ti1"); Save.Own("ev_xmas_tr1"); Save.Own("ev_xmas_fx1");
            OpenTrack(Fest.Christmas);
            yield return Frames(20);
            yield return Capture(dir, "track.jpg");
            scroll = 900f;
            yield return Frames(10);
            yield return Capture(dir, "track_scrolled.jpg");
            trackFest = Fest.Halloween; scroll = 0f;
            yield return Frames(10);
            yield return Capture(dir, "track_halloween.jpg");
            Festival.Force = null;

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
