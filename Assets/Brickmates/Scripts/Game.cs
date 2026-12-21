using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Brickmates
{
    public enum Scr { Title, Levels, Themes, Online, Play, Settings, Help, Editor, Style, Awards, Event }
    public enum Mode { Solo, Host, Guest }

    /// <summary>
    /// Brickmates: co-op brick breaker for two. One paddle at the bottom, one at the top, shared lives,
    /// bricks in the middle. Everything (scene, art, sounds) is made in code.
    /// </summary>
    public partial class Game : MonoBehaviour
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        Camera cam;
        Draw draw;
        public Scr screen = Scr.Title;
        public Mode mode = Mode.Solo;
        Sim sim = new Sim();
        readonly Sim demo = new Sim();
        readonly Net net = new Net();
        Theme th;
        int me;                       // my paddle: 0 bottom, 1 top (a joined phone)
        bool paused, partnerGone;
        float sendT, toastClock;
        int lastEvSeq, guestTaps, guestTapsSent;
        int hostLevel = 1;            // level the host will start online
        bool pickForRoom;             // the level list was opened from the online lobby
        long lastTotal;
        float snapAge;
        bool snapPaused;
        int snapState;

        // layout (virtual pixels: the screen is always 1080 wide)
        float gs = 1f, VW = 1080f, VH = 1920f, barTop = 150f, barBot = 160f, ppu = 100f, safeTop, safeBot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Game>() == null) new GameObject("Brickmates").AddComponent<Game>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = false;
            cam = Camera.main;
            if (cam == null) { var go = new GameObject("Main Camera") { tag = "MainCamera" }; cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = -10f; cam.farClipPlane = 10f;
            cam.transform.position = new Vector3(0, 0, -5f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
            gameObject.AddComponent<Sfx>();
            draw = new Draw();
            LoadFonts();
            th = Theme.Current;
            demo.pad[0].ai = demo.pad[1].ai = true;
            demo.god = true;
            demo.Start(Random.Range(1, 10));
            Save.Name.ToString();
            if (Festival.Current != Fest.None)
            {
                int ti = Theme.IndexOf(Festival.Current);
                // an event that just started: show it off once
                string k = "evseen_" + (int)Festival.Current + "_" + System.DateTime.Now.Year;
                if (ti >= 0 && PlayerPrefs.GetInt(k, 0) == 0) { PlayerPrefs.SetInt(k, 1); Save.Theme = ti; th = Theme.Current; }
            }
        }

        void OnApplicationPause(bool p)
        {
            if (p) { Save.Flush(); if (screen == Scr.Play && mode != Mode.Guest) paused = true; }
        }

        void OnApplicationQuit() { net.Stop(); Save.Flush(); }

        // ------------------------------------------------------------------ main loop
        void Update()
        {
            th = screen == Scr.Editor && ed != null ? ed : Theme.Current;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Layout();
            PointerUpdate();
            KeyboardUpdate();
            UpdateTick();

            if (screen != Scr.Play)
            {
                demo.Step(dt);
                if (screen == Scr.Style || screen == Scr.Editor || screen == Scr.Title)
                    foreach (var e in demo.events)
                    {
                        if (e.type == Ev.Break && e.a >= 0 && e.a < demo.bricks.Count)
                        {
                            var db = demo.bricks[e.a];
                            BreakFx(new Vector2(e.x, e.y), th.RowColour(db.row, db.col), 8, 0);
                            Shards(new Vector2(e.x, e.y), th.RowColour(db.row, db.col), 8);
                            Flash(new Vector2(e.x, e.y), th.RowColour(db.row, db.col));
                        }
                    }
                demo.events.Clear();
                if (demo.cleared || demo.over) demo.Start(Random.Range(1, 30));
            }

            net.Tick(dt, screen == Scr.Play);
            NetMessages();

            if (screen == Scr.Play)
            {
                PlayInput();
                bool frozen = paused || partnerGone;
                SlowMoTick(dt);
                if (mode == Mode.Guest) GuestStep(dt, slowMo);
                else if (!frozen) sim.Step(dt * slowMo);
                if (mode == Mode.Host) HostSend(dt);
                Feedback();
                Points();
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            else Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Particles(dt);
            TickBubbles(dt);
            QuickJoinTick(dt);
            toastClock += dt;
        }

        const float PreviewFrac = 0.44f;

        void LateUpdate()
        {
            if (screen == Scr.Editor && ed != null) th = ed;
            cam.backgroundColor = th.bg;
            draw.Clear();
            bool play = screen == Scr.Play;
            RenderWorld(play ? sim : demo, play ? me : 0);
            draw.Submit(cam);
        }

        /// <summary>Works out the bars and the camera so the field fits between them.</summary>
        void Layout()
        {
            gs = Screen.width / 1080f;
            VW = 1080f; VH = Screen.height / gs;
            var sa = Screen.safeArea;
            safeTop = (Screen.height - sa.yMax) / gs;
            safeBot = sa.y / gs;
            barTop = 140f + safeTop;
            barBot = 150f + safeBot;
            float avail = VH - barTop - barBot;
            float fieldCenter = barTop + avail * 0.5f;
            if (screen == Scr.Editor || screen == Scr.Style)
            {
                // a small live preview above the editor panel
                avail = VH * PreviewFrac - safeTop - 20f;
                fieldCenter = safeTop + 10f + avail * 0.5f;
            }
            ppu = Mathf.Min(1080f / 9.4f, avail / 16.8f);
            cam.orthographicSize = VH * 0.5f / ppu;
            bool flip = screen == Scr.Play && me == 1;
            float diff = (VH * 0.5f - fieldCenter) / ppu;
            var sh = shake > 0f ? Random.insideUnitCircle * shake : Vector2.zero;
            cam.transform.position = new Vector3(sh.x, (flip ? diff : -diff) + sh.y, -5f);
            cam.transform.rotation = Quaternion.Euler(0, 0, flip ? 180f : 0f);
        }

        float FieldHalfView => (VH - barTop - barBot) * 0.5f / ppu;

        Vector2 WorldToGui(Vector2 w)
        {
            var s = cam.WorldToScreenPoint(new Vector3(w.x, w.y, 0f));
            return new Vector2(s.x / gs, (Screen.height - s.y) / gs);
        }

        // ------------------------------------------------------------------ pointer (buttons, drag, paddle)
        Vector2 mouse, pressPos;
        bool down, pressed, released, dragging, tapField;
        Vector2? click;
        float scroll, scrollMax;

        void PointerUpdate()
        {
            click = null; pressed = released = false;
            mouse = new Vector2(Input.mousePosition.x / gs, (Screen.height - Input.mousePosition.y) / gs);
            if (Input.GetMouseButtonDown(0)) { down = true; pressed = true; pressPos = mouse; dragging = false; }
            if (down && Input.GetMouseButton(0))
            {
                if (!dragging && (mouse - pressPos).magnitude > 28f) dragging = true;
                if (dragging && screen != Scr.Play) scroll = Mathf.Clamp(scroll - (mouse.y - lastMouse.y), 0f, scrollMax);
            }
            if (down && Input.GetMouseButtonUp(0))
            {
                down = false; released = true;
                if (!dragging) click = mouse;
            }
            lastMouse = mouse;
        }
        Vector2 lastMouse;

        void KeyboardUpdate()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            switch (screen)
            {
                case Scr.Play:
                    if (mode == Mode.Guest) LeaveGame();
                    else paused = !paused;
                    break;
                case Scr.Title: Application.Quit(); break;
                case Scr.Levels: Go(pickForRoom ? Scr.Online : Scr.Title); break;
                case Scr.Online: net.Stop(); joinCode = ""; onlineStep = 0; Go(Scr.Title); break;
                default: Go(Scr.Title); break;
            }
        }

        void Go(Scr s)
        {
            screen = s;
            scroll = 0f;
            Cos.Preview = null;
            Sfx.I.Play("click", 0.5f);
        }

        void PlayInput()
        {
            if (paused || sim.cleared || sim.over || partnerGone) return;
            if (mode == Mode.Guest && (snapState != 0 || snapPaused)) return;
            bool inField = mouse.y > barTop && mouse.y < VH - barBot + 40f;
            if (pressed && inField) tapField = true;
            if (down && (inField || !pressed))
            {
                // the paddle sits under your finger
                float wx = (mouse.x - VW * 0.5f) / ppu;
                if (me == 1) wx = -wx;
                sim.pad[me].target = wx;
                if (mode == Mode.Guest) sim.pad[1].x = Mathf.Clamp(wx, -(Sim.HalfW - sim.pad[1].Half), Sim.HalfW - sim.pad[1].Half);
            }
            if (released && tapField && !dragging)
            {
                if (mode == Mode.Guest) guestTaps++;
                else sim.Tap(me);
            }
            if (released) tapField = false;
        }

        // ------------------------------------------------------------------ starting and leaving games
        void StartSolo(int level)
        {
            mode = Mode.Solo; me = 0;
            pth = null; pcos = BuddyCos;
            sim = new Sim();
            sim.pad[1].ai = true;
            sim.Start(level);
            BeginPlay();
        }

        void StartHosted(int level, bool keepLives)
        {
            mode = Mode.Host; me = 0;
            int lives = sim.lives;
            int[] keep = { sim.score[0], sim.score[1] };
            if (!keepLives) { sim = new Sim(); if (!shots) { Award(Achievements.Add("online")); Award(Achievements.Add("hosted")); } }
            sim.remote1 = true;
            sim.pad[1].ai = false;
            sim.Start(level, keepLives ? lives : -1);
            if (keepLives) { sim.score[0] = keep[0]; sim.score[1] = keep[1]; }
            net.Send("S|" + level);
            net.UpdateInfo(level);
            BeginPlay();
        }

        void BeginPlay()
        {
            Save.LastLevel = sim.level;
            lastEvSeq = sim.evSeq;
            lastTotal = sim.Total;
            paused = partnerGone = false;
            lostThisLevel = false;
            emoteMenu = false;
            particles.Clear(); toasts.Clear();
            screen = Scr.Play;
            ResetFx();
            DropRange(sim);
            Toast(th.levelWord + " " + sim.level + " · " + Level.WorldName(sim.level), 2.2f, true);
            if (Level.IsBoss(sim.level)) Toast("BOSS! Hit it " + sim.bossMax + " times", 2.2f, true);
            if (!Save.SeenHelp) { Save.SeenHelp = true; Toast("Drag to move · tap to serve", 3.5f, true); }
        }

        void NextLevel()
        {
            int nx = Mathf.Min(Level.Count, sim.level + 1);
            if (mode == Mode.Host) StartHosted(nx, true);
            else
            {
                int lives = sim.lives; int[] keep = { sim.score[0], sim.score[1] };
                sim.Start(nx, lives);
                sim.score[0] = keep[0]; sim.score[1] = keep[1];
                BeginPlay();
            }
        }

        void Retry()
        {
            if (mode == Mode.Host) StartHosted(sim.level, false);
            else StartSolo(sim.level);
        }

        void QuitToMenu()
        {
            if (mode == Mode.Host) { net.Send("L"); screen = Scr.Online; onlineStep = 1; }
            else if (mode == Mode.Guest) { screen = Scr.Online; onlineStep = 1; }
            else screen = Scr.Title;
            paused = false;
            Save.Flush();
        }

        void LeaveGame()
        {
            net.Stop();
            pth = null; pcos = BuddyCos;
            onlineStep = 0;
            mode = Mode.Solo;
            screen = Scr.Title;
            paused = false;
        }

        // ------------------------------------------------------------------ online
        void NetMessages()
        {
            while (net.Poll(out string m))
            {
                if (m == "joined") { Sfx.I.Play("catch"); SendLook(); continue; }
                if (m == "look") { ReadLook(); continue; }
                if (m.StartsWith("E|")) { Emote(1, m.Substring(2)); continue; }
                if (m == "left" || m == "lost")
                {
                    if (screen == Scr.Play && mode == Mode.Host) { partnerGone = true; Sfx.I.Play("lose"); }
                    else if (screen == Scr.Play && mode == Mode.Guest) { partnerGone = true; net.Stop(); }
                    continue;
                }
                if (mode == Mode.Host || (net.host && screen != Scr.Play))
                {
                    if (m.StartsWith("I|"))
                    {
                        var p = m.Split('|');
                        if (p.Length >= 3 && float.TryParse(p[1], NumberStyles.Float, Inv, out float x) && int.TryParse(p[2], out int taps))
                        {
                            sim.pad[1].target = x;
                            sim.pad[1].Remember(sim.time, x);
                            if (taps != sim.pad[1].taps) sim.pad[1].taps = taps;
                        }
                    }
                    continue;
                }
                // guest
                if (m.StartsWith("S|"))
                {
                    int lv = int.Parse(m.Substring(2));
                    if (screen != Scr.Play && !shots) Award(Achievements.Add("online"));
                    mode = Mode.Guest; me = 1;
                    sim = new Sim();
                    sim.Start(lv);
                    sim.balls.Clear();
                    lastEvSeq = 0; snapState = 0; snapPaused = false;
                    lastTotal = 0;
                    BeginPlay();
                    lastEvSeq = int.MaxValue; // set from the first snapshot
                }
                else if (m.StartsWith("P|") && mode == Mode.Guest && screen == Scr.Play) ApplySnapshot(m);
                else if (m == "L" && mode == Mode.Guest) { screen = Scr.Online; onlineStep = 1; }
            }
        }

        static string F(float v) => v.ToString("0.###", Inv);
        static int PadFlags(Paddle p) => (p.laserT > 0f ? 1 : 0) + (p.shield ? 2 : 0) + (p.aimT > 0f ? 4 : 0) + (p.magnetT > 0f ? 8 : 0);
        static void SetFlags(Paddle p, int f)
        {
            p.laserT = (f & 1) != 0 ? 1f : 0f; p.shield = (f & 2) != 0; p.aimT = (f & 4) != 0 ? 1f : 0f; p.magnetT = (f & 8) != 0 ? 1f : 0f;
        }

        void HostSend(float dt)
        {
            sendT += dt;
            if (sendT < 0.05f) return;
            sendT = 0f;
            var sb = new StringBuilder(512);
            int st = sim.cleared ? 1 : sim.over ? 2 : 0;
            sb.Append("P|").Append(st).Append('|').Append(paused || partnerGone ? 1 : 0).Append('|').Append(sim.lives).Append('|')
              .Append(sim.score[0]).Append(',').Append(sim.score[1]).Append('|').Append(sim.chain).Append('|')
              .Append(F(sim.pad[0].x)).Append(',').Append(F(sim.pad[0].Half)).Append(',').Append(F(sim.pad[1].Half)).Append(',').Append(sim.pad[1].sticky).Append(',').Append(PadFlags(sim.pad[0])).Append(',').Append(PadFlags(sim.pad[1])).Append('|');
            for (int i = 0; i < sim.balls.Count; i++)
            {
                var b = sim.balls[i];
                if (i > 0) sb.Append(';');
                sb.Append(F(b.p.x)).Append(',').Append(F(b.p.y)).Append(',').Append(F(b.v.x)).Append(',').Append(F(b.v.y)).Append(',')
                  .Append((b.held ? 1 : 0) + (b.super > 0f ? 2 : 0) + (b.holder == 1 ? 4 : 0) + (b.owner == 0 ? 8 : 0) + (b.owner == 1 ? 16 : 0));
            }
            sb.Append('|');
            foreach (var br in sim.bricks)
                sb.Append(br.hp < 0 ? 'X' : (br.kind == Brick.Twin && br.armed > 0f && br.hp > 0) ? 'A' : (char)('0' + Mathf.Clamp(br.hp, 0, 9)));
            sb.Append('|');
            for (int i = 0; i < sim.gifts.Count; i++)
            {
                var g = sim.gifts[i];
                if (i > 0) sb.Append(';');
                sb.Append(F(g.p.x)).Append(',').Append(F(g.p.y)).Append(',').Append(g.type).Append(',').Append(g.to);
            }
            sb.Append('|').Append(F(sim.bossX)).Append(',').Append(sim.bossHp).Append('|');
            int from = Mathf.Max(0, sim.events.Count - 10);
            for (int i = from; i < sim.events.Count; i++)
            {
                var e = sim.events[i];
                if (i > from) sb.Append(';');
                sb.Append(e.seq).Append(',').Append(e.type).Append(',').Append(F(e.x)).Append(',').Append(F(e.y)).Append(',').Append(e.a).Append(',').Append(e.o);
            }
            sb.Append('|').Append(sim.level).Append('|').Append(sim.slowT > 0f ? 1 : 0);
            sb.Append('|').Append(F(sim.fireT)).Append(',').Append(F(sim.doubleT)).Append(',').Append(sim.bombs).Append('|');
            for (int i = 0; i < sim.shots.Count; i++)
            {
                var sh = sim.shots[i];
                if (i > 0) sb.Append(';');
                sb.Append(F(sh.p.x)).Append(',').Append(F(sh.p.y)).Append(',').Append(sh.dir > 0f ? 1 : 0).Append(',').Append(sh.owner);
            }
            net.Send(sb.ToString());
        }

        void GuestStep(float realDt, float slow)
        {
            snapAge += realDt;
            float dt = realDt * slow;
            // the ball keeps moving between snapshots
            foreach (var b in sim.balls)
            {
                if (b.held) continue;
                b.p += b.v * dt;
                // blend in the last correction over ~0.1 s instead of jumping
                var step = b.corr * Mathf.Min(1f, realDt * 14f);
                b.p += step; b.corr -= step;
                if (b.p.x < -Sim.HalfW + Sim.BallR && b.v.x < 0f) { b.p.x = -Sim.HalfW + Sim.BallR; b.v.x = -b.v.x; }
                if (b.p.x > Sim.HalfW - Sim.BallR && b.v.x > 0f) { b.p.x = Sim.HalfW - Sim.BallR; b.v.x = -b.v.x; }
            }
            foreach (var g in sim.gifts) g.p.y += Sim.PadSide(g.to) * 4.2f * dt;
            foreach (var sh in sim.shots) sh.p.y += sh.dir * 16f * dt;
            foreach (var br in sim.bricks) if (br.flash > 0f) br.flash -= dt;
            sim.pad[0].x = Mathf.MoveTowards(sim.pad[0].x, sim.pad[0].target, 30f * dt);
            if (sim.boss) sim.bossX = Mathf.Lerp(sim.bossX, bossTarget, 12f * dt);
            sendT += realDt;
            if (sendT >= 0.05f)
            {
                sendT = 0f;
                net.Send("I|" + F(sim.pad[1].target) + "|" + guestTaps);
            }
            if (snapAge > 6f && !partnerGone) { partnerGone = true; }
        }
        float bossTarget;

        void ApplySnapshot(string m)
        {
            var p = m.Split('|');
            if (p.Length < 14) return;
            bool first = lastEvSeq == int.MaxValue;
            try
            {
                snapAge = 0f;
                snapState = int.Parse(p[1]);
                snapPaused = p[2] == "1";
                sim.lives = int.Parse(p[3]);
                var sc = p[4].Split(',');
                sim.score[0] = int.Parse(sc[0]); sim.score[1] = int.Parse(sc[1]);
                sim.chain = int.Parse(p[5]);
                var pd = p[6].Split(',');
                sim.pad[0].target = Pf(pd[0]);
                sim.pad[0].wideT = Pf(pd[1]) > Sim.PadHalf * 1.2f ? 1f : 0f;
                sim.pad[1].wideT = Pf(pd[2]) > Sim.PadHalf * 1.2f ? 1f : 0f;
                sim.pad[1].sticky = int.Parse(pd[3]);
                if (pd.Length > 5) { SetFlags(sim.pad[0], int.Parse(pd[4])); SetFlags(sim.pad[1], int.Parse(pd[5])); }
                sim.pad[0].shrinkT = Pf(pd[1]) < Sim.PadHalf * 0.8f ? 1f : 0f;
                sim.pad[1].shrinkT = Pf(pd[2]) < Sim.PadHalf * 0.8f ? 1f : 0f;

                var bl = p[7].Length == 0 ? new string[0] : p[7].Split(';');
                bool sameCount = bl.Length == sim.balls.Count;
                if (!sameCount) { sim.balls.Clear(); for (int i = 0; i < bl.Length; i++) sim.balls.Add(new Ball()); }
                for (int i = 0; i < bl.Length; i++)
                {
                    var f = bl[i].Split(',');
                    var b = sim.balls[i];
                    var np = new Vector2(Pf(f[0]), Pf(f[1]));
                    b.v = new Vector2(Pf(f[2]), Pf(f[3]));
                    int fl = int.Parse(f[4]);
                    b.held = (fl & 1) != 0; b.super = (fl & 2) != 0 ? 1f : 0f; b.holder = (fl & 4) != 0 ? 1 : 0; b.owner = (fl & 8) != 0 ? 0 : (fl & 16) != 0 ? 1 : -1;
                    // a little ahead of the snapshot (it is ~50 ms old), blended so the ball doesn't jump
                    if (!b.held) np += b.v * 0.05f;
                    // where the ball will be after the correction still pending: compare with that
                    var shown = b.p + b.corr;
                    if (!sameCount || b.held || (np - shown).magnitude > 1.5f) { b.p = np; b.corr = Vector2.zero; }
                    else b.corr = np - b.p;
                    if (b.held && b.holder == 1) b.p.x = sim.pad[1].x + Mathf.Clamp(np.x - sim.pad[1].x, -0.8f, 0.8f);
                }

                string hp = p[8];
                for (int i = 0; i < sim.bricks.Count && i < hp.Length; i++)
                {
                    var br = sim.bricks[i];
                    char c = hp[i];
                    if (c == 'X') br.hp = -1;
                    else if (c == 'A') { br.hp = 1; br.armed = 1f; }
                    else { int v = c - '0'; if (v != br.hp && v > 0) br.flash = 0.15f; br.hp = v; br.armed = 0f; }
                }

                sim.gifts.Clear();
                if (p[9].Length > 0)
                    foreach (var gs_ in p[9].Split(';'))
                    {
                        var f = gs_.Split(',');
                        sim.gifts.Add(new Gift { p = new Vector2(Pf(f[0]), Pf(f[1])), type = int.Parse(f[2]), to = int.Parse(f[3]) });
                    }
                var bo = p[10].Split(',');
                bossTarget = Pf(bo[0]);
                sim.bossHp = int.Parse(bo[1]);

                if (p[11].Length > 0)
                {
                    int maxSeq = 0;
                    foreach (var es in p[11].Split(';'))
                    {
                        var f = es.Split(',');
                        var e = new Ev { seq = int.Parse(f[0]), type = int.Parse(f[1]), x = Pf(f[2]), y = Pf(f[3]), a = int.Parse(f[4]), o = f.Length > 5 ? int.Parse(f[5]) : -1 };
                        maxSeq = Mathf.Max(maxSeq, e.seq);
                        if (lastEvSeq == int.MaxValue) continue;
                        if (e.seq > lastEvSeq) OnEvent(e);
                    }
                    lastEvSeq = lastEvSeq == int.MaxValue ? maxSeq : Mathf.Max(lastEvSeq, maxSeq);
                }
                else if (lastEvSeq == int.MaxValue) lastEvSeq = 0;
                sim.slowT = p.Length > 13 && p[13] == "1" ? 1f : 0f;
                if (p.Length > 15)
                {
                    var gl = p[14].Split(',');
                    sim.fireT = Pf(gl[0]); sim.doubleT = Pf(gl[1]); sim.bombs = int.Parse(gl[2]);
                    sim.shots.Clear();
                    if (p[15].Length > 0)
                        foreach (var ss in p[15].Split(';'))
                        {
                            var f = ss.Split(',');
                            sim.shots.Add(new Shot { p = new Vector2(Pf(f[0]), Pf(f[1])), dir = f[2] == "1" ? 1f : -1f, owner = int.Parse(f[3]) });
                        }
                }
                sim.cleared = snapState == 1; sim.over = snapState == 2;
                if (first) { lastTotal = sim.Total; wasCleared = sim.cleared; }
            }
            catch (System.Exception e) { Debug.LogWarning("[Brickmates] bad snapshot: " + e.Message); }
        }

        static float Pf(string s) => float.Parse(s, NumberStyles.Float, Inv);

        // ------------------------------------------------------------------ events → sound, shakes, particles, messages
        void Feedback()
        {
            if (mode == Mode.Guest) return;   // a joined phone gets its events from the snapshots
            foreach (var e in sim.events) if (e.seq > lastEvSeq) OnEvent(e);
            lastEvSeq = sim.evSeq;
            bool justCleared = sim.cleared && !wasCleared;
            if (justCleared) { Save.MaxLevel = Mathf.Max(Save.MaxLevel, sim.level + 1); Save.Flush(); }
            wasCleared = sim.cleared;
        }
        bool wasCleared;

        string PartnerName => mode == Mode.Solo ? "Buddy" : net.partner.Length > 0 ? net.partner : "Your mate";

        void OnEvent(Ev e)
        {
            var pos = new Vector2(e.x, e.y);
            switch (e.type)
            {
                case Ev.PaddleHit:
                    Sfx.I.Play("paddle", 0.9f, 1f + Mathf.Min(sim.chain, 12) * 0.04f);
                    Sfx.I.Play("boing", 0.35f, Random.Range(0.95f, 1.1f));
                    if (e.a == 0 || e.a == 1) padHit[e.a] = 0.25f;
                    Ring(pos, A(th.textMe, 0.9f), 1.2f);
                    Sparks(pos, th.textMe, 5, false, 0.7f);
                    if (e.a == me) Haptics.Pulse(12);
                    Award(Achievements.Max("bestchain", sim.chain));
                    break;
                case Ev.BrickHit:
                    Sfx.I.Play("brick", 0.7f, Random.Range(0.95f, 1.08f));
                    Sfx.I.Play("chip", 0.6f, Random.Range(0.9f, 1.15f));
                    Shards(pos, BrickColour(e.a), 3, 0.6f);
                    Sparks(pos, Color.white, 4, false, 0.8f);
                    Ring(pos, new Color(1, 1, 1, 0.8f));
                    break;
                case Ev.Break:
                    Sfx.I.Play("break", 0.9f, Random.Range(0.92f, 1.1f));
                    Sfx.I.Play("shards", 0.5f, Random.Range(0.9f, 1.15f));
                    Shards(pos, BrickColour(e.a), 12);
                    BreakFx(pos, BrickColour(e.a), 8, e.o); Flash(pos, BrickColour(e.a)); Shake(0.06f);
                    Award(Achievements.Add("bricks"));
                    break;
                case Ev.Steel:
                    Sfx.I.Play("clang", 0.7f, Random.Range(0.94f, 1.06f));
                    if (e.a >= 0 && e.a < sim.bricks.Count) sim.bricks[e.a].flash = 0.15f;
                    Sparks(pos, new Color(1f, 0.75f, 0.35f), 12, true);
                    Ring(pos, Color.white, 1.3f);
                    break;
                case Ev.TwinArm: Sfx.I.Play("twin", 0.8f); break;
                case Ev.TwinBreak:
                    Sfx.I.Play("twinbreak"); BreakFx(pos + new Vector2(-1f, 0), Color.white, 18, e.o); BreakFx(pos + new Vector2(1f, 0), Color.white, 18, e.o); Shake(0.14f);
                    Award(Achievements.Add("twins")); Award(Achievements.Add("bricks", 2));
                    if (mode == Mode.Solo && Random.value < 0.5f) Emote(1, "Nice!");
                    break;
                case Ev.GiftDrop: Sfx.I.Play("gift", 0.7f); break;
                case Ev.GiftCatch:
                {
                    int to = e.a / 16, type = e.a % 16;
                    Sfx.I.Play("catch");
                    if (to == me && type >= 0 && type < Gift.Count) { Fly(type, pos); Sfx.I.Play("whoosh", 0.35f, 1.6f); }
                    Burst(pos, Color.white, 10, 2);
                    if (to == me) { Haptics.Pulse(25); Award(Achievements.Add("gifts")); if (type == Gift.Multi) Award(Achievements.Add("multis")); }
                    break;
                }
                case Ev.LifeLost:
                    Sfx.I.Play("lose");
                    Sfx.I.Play("shatter", 0.8f);
                    Shards(new Vector2(e.x, e.y), Color.white, 14, 1.2f);
                    Sparks(new Vector2(e.x, e.y), new Color(1f, 0.4f, 0.4f), 10, true);
                    lossT = 0.7f; lossSide = Mathf.Sign(e.y);
                    Haptics.Pulse(70);
                    Shake(0.3f);
                    lostThisLevel = true;
                    if (mode == Mode.Solo && e.a == 1) Emote(1, "Sorry!");
                    break;
                case Ev.Super:
                    Sfx.I.Play("super"); Haptics.Pulse(40); Shake(0.12f); Burst(pos, th.meterFill, 20, 2);
                    Award(Achievements.Add("supers"));
                    if (mode == Mode.Solo && Random.value < 0.5f) Emote(1, "Wow!");
                    break;
                case Ev.Clear: Sfx.I.Play("clear"); Sfx.I.Play("whoosh", 0.6f); ClearWave(); LevelCleared(); break;
                case Ev.Over: Sfx.I.Play("over"); break;
                case Ev.BossHit: Sfx.I.Play("boss", 0.9f); BreakFx(pos, th.RowColour(2, 0), 8, e.o); Flash(pos, Color.white); Shake(0.1f); break;
                case Ev.BossDown: Sfx.I.Play("twinbreak"); Burst(new Vector2(sim.bossX, 0), th.RowColour(2, 0), 40, 6); Shake(0.35f); Award(Achievements.Add("bosses")); break;
                case Ev.Wall: Sfx.I.Play("wall", 0.6f); break;
                case Ev.Launch: toasts.RemoveAll(m => m.start); break;
                case Ev.ShieldSave:
                    Sfx.I.Play("steel", 1f, 0.8f); Burst(pos, th.textMe, 18, 4); Shake(0.15f);
                    Award(Achievements.Add("shields"));
                    break;
                case Ev.Bomb:
                    Sfx.I.Play("boom", 1f);
                    Shockwave(pos, new Color(1f, 0.6f, 0.2f));
                    Shards(pos, new Color(0.35f, 0.3f, 0.3f), 14, 1.5f);
                    Sparks(pos, new Color(1f, 0.6f, 0.2f), 18, true, 1.3f);
                    Burst(pos, new Color(1f, 0.6f, 0.2f), 14, 6); Shake(0.35f); Haptics.Pulse(50);
                    break;
                case Ev.LaserShot:
                {
                    Sfx.I.Play("zap", 0.4f, Random.Range(0.95f, 1.05f));
                    int pi = Mathf.Clamp(e.a, 0, 1);
                    float hw = sim.pad[pi].Half * 0.8f;
                    var mc = Color.Lerp(th.textMe, Color.white, 0.4f);
                    Muzzle(new Vector2(e.x - hw, e.y), mc); Muzzle(new Vector2(e.x + hw, e.y), mc);
                    break;
                }
                case Ev.LaserHit:
                    Scorch(e.a, e.x, e.y);
                    Sparks(pos, new Color(1f, 0.8f, 0.4f), 4, false, 0.6f);
                    break;
            }
        }

        Color BrickColour(int k) => k >= 0 && k < sim.bricks.Count ? th.RowColour(sim.bricks[k].row, sim.bricks[k].col) : Color.white;

        /// <summary>Team points go to the lifetime total and to the seasonal event.</summary>
        void Points()
        {
            int gained;
            if (mode == Mode.Guest)
            {
                long tot = sim.Total;
                gained = (int)Mathf.Max(0, tot - lastTotal);
                lastTotal = tot;
                if (sim.cleared && !wasCleared) Save.MaxLevel = Mathf.Max(Save.MaxLevel, sim.level + 1);
                wasCleared = sim.cleared;
            }
            else { gained = sim.pointsGained; sim.pointsGained = 0; }
            AfterPoints(gained);
            if (gained <= 0 || shots) return;
            Save.Points += gained;
            if (sim.Total > Save.Best) Save.Best = sim.Total;
            var got = Festival.AddPoints(gained);
            foreach (var g in got)
            {
                Toast(Festival.Name(Festival.Current) + " reward: " + g + "!", 3f);
                Sfx.I.Play("clear");
                if (g.StartsWith("the ")) Award(Achievements.Add("events"));
            }
        }

        // ------------------------------------------------------------------ messages in the middle of the screen
        // While a ball is in play no message is shown: level-start messages show only before the serve
        // (and are dropped when the ball is served); others (awards, gold, event rewards) wait for the end of the level.
        class ToastMsg { public string text; public float t, len; public bool start; }
        readonly List<ToastMsg> toasts = new List<ToastMsg>();
        void Toast(string s, float len, bool start = false)
        {
            if (toasts.Count > 0 && toasts[toasts.Count - 1].text == s) { toasts[toasts.Count - 1].t = 0f; return; }
            toasts.Add(new ToastMsg { text = s, len = len, start = start });
            if (toasts.Count > 4) toasts.RemoveAt(0);
        }

        // ------------------------------------------------------------------ particles
        struct Part { public Vector2 p, v; public float life, max, size, rot, spin, z, vz; public Color c; public int style; }
        readonly List<Part> particles = new List<Part>();

        /// <summary>style: 0 pieces, 1 confetti, 2 stars, 3 hearts, 4 sparks, 5 bubbles, 6 fireworks, 7 ring flash, 8 petals, 9 snow, 10 coins, 11 pixels.</summary>
        void Burst(Vector2 at, Color c, int n, int style = 0, Cos tint = null)
        {
            if (style == 6) n *= 2;
            for (int i = 0; i < n && particles.Count < 480; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), sp = Random.Range(1.5f, 5.5f) * (style == 4 || style == 6 ? 1.6f : 1f);
                var col = c;
                if (style == 1 || style == 6) col = Color.HSVToRGB(Random.value, 0.7f, 1f);
                if (style == 3) col = Color.Lerp(new Color(1f, 0.3f, 0.5f), Color.white, Random.Range(0f, 0.3f));
                if (style == 2) col = Color.Lerp(new Color(1f, 0.85f, 0.3f), Color.white, Random.Range(0f, 0.5f));
                if (style == 5) col = Color.Lerp(c, Color.white, 0.6f);
                if (style == 9) col = Color.white;
                if (style == 10) col = new Color(1f, 0.82f, 0.3f);
                if (tint != null && tint.c1.a > 0f) col = (i % 2 == 0 || tint.c2.a <= 0f) ? tint.c1 : tint.c2;
                particles.Add(new Part
                {
                    p = at + Random.insideUnitCircle * 0.2f, v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp,
                    life = 0f, max = Random.Range(0.4f, 0.8f) * (style == 6 ? 1.4f : 1f), size = Random.Range(0.045f, 0.1f),
                    rot = Random.Range(0f, 360f), spin = Random.Range(-500f, 500f), c = col, style = style,
                });
            }
        }

        void Flash(Vector2 at, Color c) => particles.Add(new Part { p = at, life = 0f, max = 0.35f, c = c, style = 7 });

        void Particles(float dt)
        {
            float grav = GravY;
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var q = particles[i];
                q.life += dt; q.p += q.v * dt;
                if (q.style == 12 || q.style == 17) StepPart(ref q, dt, grav); else q.v *= 1f - 3f * dt;
                if (q.style == 5) q.v += new Vector2(0f, 1.2f) * dt;
                if (q.life >= q.max) particles.RemoveAt(i); else particles[i] = q;
            }
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.2f);
            for (int i = 0; i < 2; i++) if (padHit[i] > 0f) padHit[i] -= dt;
        }

        float shake;
        void Shake(float a) { shake = Mathf.Min(0.35f, Mathf.Max(shake, a)); }

        Cos EffectOf(int owner)
        {
            string id = owner == me || (screen != Scr.Play) ? Cos.Look(Cos.Effect) : mode == Mode.Solo ? "fx_squares" : Pc(1);
            return Cos.Find(id) ?? Cos.Find("fx_squares");
        }

        /// <summary>A break burst in the style of the player whose ball it was.</summary>
        void BreakFx(Vector2 at, Color c, int n, int owner)
        {
            var fx = EffectOf(owner);
            Burst(at, c, n, fx.style, fx);
        }
    }
}
