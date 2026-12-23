using System.Collections;
using System.IO;
using UnityEngine;

namespace Brickmates
{
    /// <summary>
    /// Trailer footage, taken by the build server only (branch "video"): the desktop build is started with
    /// "-video &lt;folder&gt;", plays a short staged tour with both paddles on autopilot and saves every frame
    /// (30 a second) as a JPG, every sound it plays (frame, name, volume, pitch) and the start of each scene.
    /// The sounds themselves are saved once as WAV files, so the trailer can be given the game's real sound.
    /// </summary>
    public partial class Game
    {
        public static StreamWriter VideoSfxLog;
        public static int VideoFrame;
        StreamWriter videoMarks;
        bool videoRecording;
        string videoDir;

        bool VideoStart()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-video")
                {
                    videoDir = a[i + 1];
                    Directory.CreateDirectory(Path.Combine(videoDir, "frames"));
                    shots = true;
                    Time.captureFramerate = 30;
                    VideoSfxLog = new StreamWriter(Path.Combine(videoDir, "sfx.txt"));
                    videoMarks = new StreamWriter(Path.Combine(videoDir, "marks.txt"));
                    Sfx.I.DumpClips(Path.Combine(videoDir, "sounds"));
                    videoRecording = true;
                    StartCoroutine(VideoCapture());
                    StartCoroutine(VideoTour());
                    return true;
                }
            return false;
        }

        void Mark(string name)
        {
            videoMarks.WriteLine(VideoFrame + " " + name);
            videoMarks.Flush();
        }

        IEnumerator VideoCapture()
        {
            var wait = new WaitForEndOfFrame();
            Texture2D tex = null;
            while (videoRecording)
            {
                yield return wait;
                if (!videoRecording) break;
                if (tex == null || tex.width != Screen.width || tex.height != Screen.height)
                {
                    if (tex != null) Destroy(tex);
                    tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                }
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(videoDir, "frames", "f" + VideoFrame.ToString("00000") + ".jpg"), tex.EncodeToJPG(90));
                VideoFrame++;
            }
        }

        IEnumerator Secs(float s) => Frames(Mathf.RoundToInt(s * 30f));

        IEnumerator Scene(string mark, int themeIndex, int level, float secs)
        {
            Save.Theme = themeIndex;
            var t = Theme.Get(themeIndex);
            Festival.Force = t.Usable ? (Fest?)null : t.fest;
            th = Theme.Current;
            StartSolo(level);
            Mark(mark);
            yield return Secs(secs);
        }

        IEnumerator VideoTour()
        {
            Save.SeenHelp = true;
            Save.Sound = true;
            Sfx.I.ApplySettings();
            Save.MaxLevel = 23;
            Save.LastLevel = 7;
            Save.Theme = 0;
            Save.Gold = 1250;
            th = Theme.Current;
            yield return Frames(20);

            Mark("title");
            screen = Scr.Title;
            yield return Secs(2.5f);

            // two paddles, bricks in the middle (Buddy plays the top one)
            yield return Scene("play", 0, 7, 7f);

            // combo: the 8th turn in a row fires the super ball
            yield return Scene("super", Theme.IndexOfId("ocean"), 12, 1.5f);
            Mark("super_on");
            for (int f = 0; f < 120; f++)
            {
                foreach (var b in sim.balls) b.super = 3.5f;
                sim.pad[0].ai = true; sim.god = true;
                yield return null;
            }

            // power-ups: laser, fireball, wide paddle, multi ball
            yield return Scene("power", Theme.IndexOfId("candy"), 8, 0.8f);
            Mark("power_on");
            for (int f = 0; f < 150; f++)
            {
                sim.pad[0].laserT = 5f; sim.pad[0].wideT = 3f; sim.fireT = 3f; sim.pad[1].magnetT = 3f;
                if (f == 20 && sim.balls.Count > 0)
                {
                    var b0 = sim.balls[0];
                    sim.balls.Add(new Ball { p = b0.p, v = new Vector2(-b0.v.x + 1.5f, b0.v.y), owner = b0.owner });
                    sim.balls.Add(new Ball { p = b0.p, v = new Vector2(b0.v.x - 1.5f, -b0.v.y), owner = b0.owner });
                }
                sim.pad[0].ai = true; sim.god = true;
                if (sim.cleared || sim.over) { sim.Start(sim.level); sim.god = true; }
                yield return null;
            }

            // themes
            yield return Scene("theme_sakura", Theme.IndexOfId("sakura"), 5, 3f);
            yield return Scene("theme_space", Theme.IndexOfId("space"), 21, 3f);
            yield return Scene("theme_pixel", Theme.IndexOfId("pixel"), 9, 3f);

            // online: each half of the field in its player's theme
            Save.Theme = 0; th = Theme.Current; Festival.Force = null;
            StartSolo(9); shotSplit = true; pth = Theme.All[5];
            Mark("online");
            yield return Secs(4f);
            shotSplit = false; pth = null;

            // a boss level
            yield return Scene("boss", Theme.IndexOfId("lava"), 10, 4f);

            // level cleared
            yield return Scene("clear", Theme.IndexOfId("neon"), 14, 1.5f);
            Mark("clear_on");
            ClearWave();
            Sfx.I.Play("clear");
            yield return Secs(2f);

            Festival.Force = null;
            Save.Theme = 0; th = Theme.Current;
            screen = Scr.Themes; scroll = 0f;
            Mark("themes");
            yield return Secs(2.5f);
            Mark("done");

            videoRecording = false;
            yield return null;
            VideoSfxLog.Close(); VideoSfxLog = null;
            videoMarks.Close();
            Debug.Log("[Brickmates] Video done, frames: " + VideoFrame);
            Application.Quit();
        }
    }
}
