using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    /// <summary>Menus and the in-game bars, drawn with IMGUI in a 1080-wide virtual screen.</summary>
    public partial class Game
    {
        readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
        readonly Dictionary<LifeIcon, Texture2D> icons = new Dictionary<LifeIcon, Texture2D>();
        int onlineStep;               // 0 menu, 1 room, 2 typing a code
        string joinCode = "";
        TouchScreenKeyboard kb;
        string note = ""; float noteT;

        static readonly string[] FontNames = { "Orbitron", "Baloo2", "PressStart2P", "PatrickHand", "Fredoka", "LilitaOne", "Bungee", "MountainsOfChristmas", "Nunito", "Pacifico", "Creepster", "Chewy" };

        void LoadFonts()
        {
            foreach (var n in FontNames)
            {
                var f = Resources.Load<Font>("Fonts/" + n);
                if (f != null) fonts[n] = f;
            }
        }

        Font Body => fonts.TryGetValue("Nunito", out var f) ? f : null;
        Font HeadOf(Theme t) => fonts.TryGetValue(t.font, out var f) ? f : Body;
        Font Head => HeadOf(th);

        GUIStyle Style(Font f, int size, TextAnchor a, bool wrap)
        {
            string k = (f != null ? f.name : "-") + size + a + wrap;
            if (!styles.TryGetValue(k, out var st))
            {
                st = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, alignment = a, wordWrap = wrap, clipping = TextClipping.Overflow, richText = false };
                st.padding = new RectOffset(0, 0, 0, 0); st.margin = new RectOffset(0, 0, 0, 0);
                styles[k] = st;
            }
            return st;
        }

        void Txt(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, Font f = null, bool wrap = false)
        {
            var st = Style(f ?? Body, size, a, wrap);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
        }

        int Fit(string s, Font f, int size, float maxW)
        {
            while (size > 14 && Style(f, size, TextAnchor.MiddleCenter, false).CalcSize(new GUIContent(s)).x > maxW) size -= 3;
            return size;
        }

        float TextW(string s, Font f, int size) => Style(f, size, TextAnchor.MiddleCenter, false).CalcSize(new GUIContent(s)).x;

        static void Box(Rect r, Color c, float radius)
        {
            if (c.a <= 0f) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
        }

        static void Frame(Rect r, Color c, float width, float radius)
        {
            if (c.a <= 0f || width <= 0f) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, width, radius);
        }

        static float Lum(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        static Color A(Color c, float a) { c.a = a; return c; }
        static readonly Color Ink = new Color(0.07f, 0.06f, 0.1f);

        Color Panel => Lum(th.bg) > 0.5f ? Color.Lerp(th.bg, Color.white, 0.6f) : Color.Lerp(th.bg, Color.white, 0.07f);
        Color TextOn(Color bg) => Lum(bg) > 0.55f ? Ink : Color.white;
        Color Main => Lum(th.bg) > 0.55f ? Color.Lerp(th.textMe, Ink, 0.2f) : th.textMe;

        bool Clicked(Rect r)
        {
            if (click.HasValue && r.Contains(click.Value)) { click = null; Sfx.I.Play("click", 0.5f); return true; }
            return false;
        }

        /// <summary>kind 0 = main button, 1 = outlined, 2 = quiet.</summary>
        bool Btn(Rect r, string label, int kind = 1, int size = 44, bool enabled = true)
        {
            var main = Main;
            bool hot = down && r.Contains(mouse) && r.Contains(pressPos) && !dragging;
            float rad = Mathf.Min(r.height * 0.5f, th.bRadius <= 0f ? 6f : 36f);
            Color fill, text;
            if (kind == 0) { fill = main; text = TextOn(main); }
            else if (kind == 1) { fill = Panel; text = main; }
            else { fill = A(Panel, 0.6f); text = th.dim; }
            if (!enabled) { fill = A(fill, 0.35f); text = A(text, 0.45f); }
            if (hot) fill = Color.Lerp(fill, kind == 0 ? Color.white : main, 0.22f);
            Box(r, fill, rad);
            if (kind == 1) Frame(r, A(main, 0.85f), 4f, rad);
            var f = Head;
            Txt(r, label, Fit(label, f, size, r.width - 40f), text, TextAnchor.MiddleCenter, f);
            return enabled && Clicked(r);
        }

        Texture2D Icon(LifeIcon k)
        {
            if (icons.TryGetValue(k, out var tex)) return tex;
            const int N = 64;
            tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float d = IconSdf(k, u, v);
                    float a = Mathf.Clamp01(0.5f - d * N * 0.5f);
                    px[y * N + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            icons[k] = tex;
            return tex;
        }

        static float IconSdf(LifeIcon k, float u, float v)
        {
            switch (k)
            {
                case LifeIcon.Heart:
                {
                    float s = 1.75f; float px = Mathf.Abs(u) / s * 1.15f, py = (v + 0.85f) / s;
                    if (py + px > 1f) return (new Vector2(px - 0.25f, py - 0.75f).magnitude - 0.3536f) * s;
                    float a = new Vector2(px, py - 1f).sqrMagnitude, m = 0.5f * Mathf.Max(px + py, 0f);
                    float b = new Vector2(px - m, py - m).sqrMagnitude;
                    return Mathf.Sqrt(Mathf.Min(a, b)) * Mathf.Sign(px - py) * s;
                }
                case LifeIcon.Star:
                {
                    float ang = Mathf.Atan2(u, v), rr = new Vector2(u, v).magnitude;
                    float seg = Mathf.Repeat(ang, Mathf.PI * 2f / 5f) - Mathf.PI / 5f;
                    float lim = Mathf.Lerp(0.95f, 0.42f, Mathf.Abs(seg) / (Mathf.PI / 5f) < 1f ? 1f - Mathf.Abs(seg) / (Mathf.PI / 5f) : 0f);
                    lim = Mathf.Lerp(0.42f, 0.95f, 1f - Mathf.Abs(seg) / (Mathf.PI / 5f));
                    return rr - lim;
                }
                case LifeIcon.Egg: { float rx = 0.66f * (1f + 0.15f * -v); return new Vector2(u / rx, v / 0.92f).magnitude - 1f; }
                case LifeIcon.Flame: { float rx = 0.62f * (1f - 0.45f * -v * 0.5f - 0.2f * v); return new Vector2(u / Mathf.Max(0.1f, rx * (1f - Mathf.Max(0f, -v) * 0.6f)), v / 0.95f).magnitude - 1f; }
                case LifeIcon.Coin:
                {
                    float d = new Vector2(u, v).magnitude - 0.92f;
                    float hole = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - 0.26f;
                    return Mathf.Max(d, -hole);
                }
                case LifeIcon.Pumpkin: return Mathf.Min(new Vector2(u / 0.95f, (v - 0.12f) / 0.7f).magnitude - 1f, Mathf.Max(Mathf.Abs(u) - 0.09f, Mathf.Abs(v + 0.75f) - 0.2f));
                default: return new Vector2(u, v).magnitude - 0.85f;
            }
        }

        // ------------------------------------------------------------------ OnGUI
        void OnGUI()
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(gs, gs, 1f));
            PollKeyboard();
            switch (screen)
            {
                case Scr.Title: DrawTitle(); break;
                case Scr.Levels: DrawLevels(); break;
                case Scr.Themes: DrawThemes(); break;
                case Scr.Online: DrawOnline(); break;
                case Scr.Settings: DrawSettings(); break;
                case Scr.Help: DrawHelp(); break;
                case Scr.Play: DrawPlay(); break;
            }
            if (noteT > 0f && Event.current.type == EventType.Repaint) noteT -= Time.unscaledDeltaTime;
            if (noteT > 0f)
            {
                var r = new Rect(80, VH - safeBot - 260, 920, 110);
                Box(r, A(Ink, 0.88f), 30);
                Txt(r, note, Fit(note, Body, 36, 860), Color.white, TextAnchor.MiddleCenter, Body);
            }
        }

        void Note(string s) { note = s; noteT = 2.8f; }

        void PollKeyboard()
        {
            if (kb == null) return;
            if (kb.status == TouchScreenKeyboard.Status.Done) { Save.Name = kb.text; Save.Flush(); kb = null; }
            else if (kb.status != TouchScreenKeyboard.Status.Visible) kb = null;
        }

        void AskName()
        {
            if (TouchScreenKeyboard.isSupported) kb = TouchScreenKeyboard.Open(Save.Name, TouchScreenKeyboardType.Default, false, false, false, false, "Your name", 14);
            else Note("Names can be changed on the phone.");
        }

        void Dim(float a) => Box(new Rect(0, 0, VW, VH), A(th.bg, a), 0);

        Vector2? headerClick;

        /// <summary>Keeps a tap on the header away from the content scrolled under it.</summary>
        void HoldHeaderClick()
        {
            headerClick = null;
            if (click.HasValue && click.Value.y < safeTop + 160f) { headerClick = click; click = null; }
        }

        float Header(string title, System.Action back)
        {
            if (headerClick.HasValue) { click = headerClick; headerClick = null; }
            float top = safeTop + 30f;
            Box(new Rect(0, 0, VW, top + 130), A(th.bg, 0.96f), 0);
            if (Btn(new Rect(40, top + 15, 200, 100), "BACK", 2, 38)) back();
            Txt(new Rect(260, top, 560, 130), title, Fit(title, Head, 64, 560), Main, TextAnchor.MiddleCenter, Head);
            return top + 150;
        }

        // ------------------------------------------------------------------ title
        void DrawTitle()
        {
            Dim(0.62f);
            var hf = Head;
            float y = safeTop + 110f;
            int size = Fit("BRICKMATES", hf, 150, 960);
            float w1 = TextW("BRICK", hf, size), w2 = TextW("MATES", hf, size);
            float x = (VW - w1 - w2) * 0.5f;
            Txt(new Rect(x, y, w1 + 4, 200), "BRICK", size, Main, TextAnchor.MiddleLeft, hf);
            Txt(new Rect(x + w1, y, w2 + 4, 200), "MATES", size, th.textPartner, TextAnchor.MiddleLeft, hf);
            Txt(new Rect(0, y + 190, VW, 60), "Co-op brick breaker for two", 42, th.dim);

            float bx = 150f, bw = VW - 300f, by = Mathf.Max(y + 330f, VH * 0.36f);
            if (Btn(new Rect(bx, by, bw, 140), "PLAY ONLINE", 0, 56)) { Go(Scr.Online); onlineStep = 0; }
            if (Btn(new Rect(bx, by + 165, bw, 130), "PLAY WITH BUDDY", 1, 48)) StartSolo(Save.LastLevel);
            Txt(new Rect(bx, by + 298, bw, 44), "Buddy is a computer partner · " + th.levelWord + " " + Save.LastLevel, 30, th.dim);
            float hw = (bw - 30f) * 0.5f;
            if (Btn(new Rect(bx, by + 360, hw, 120), "LEVELS", 1, 42)) { pickForRoom = false; Go(Scr.Levels); }
            if (Btn(new Rect(bx + hw + 30, by + 360, hw, 120), "THEMES", 1, 42)) Go(Scr.Themes);
            if (Btn(new Rect(bx, by + 505, hw, 100), "HOW TO PLAY", 2, 34)) Go(Scr.Help);
            if (Btn(new Rect(bx + hw + 30, by + 505, hw, 100), "SETTINGS", 2, 34)) Go(Scr.Settings);

            float cardTop = by + 640f;
            var f = Festival.Current;
            if (f != Fest.None)
            {
                float ch = 330f;
                float cy = Mathf.Max(cardTop, VH - safeBot - ch - 90f);
                EventCard(new Rect(80, cy, VW - 160, ch), f);
            }
            Txt(new Rect(0, VH - safeBot - 80, VW, 50), "Best " + Save.Best.ToString("N0") + "  ·  " + Save.Points.ToString("N0") + " points in total", 30, A(th.dim, 0.85f));
        }

        void EventCard(Rect r, Fest f)
        {
            int ti = Theme.IndexOf(f);
            var et = Theme.All[ti];
            Box(r, A(Panel, 0.97f), 34);
            Frame(r, Main, 4, 34);
            Txt(new Rect(r.x + 40, r.y + 22, r.width - 80, 70), Festival.Name(f) + " event is on!", Fit(Festival.Name(f) + " event is on!", Head, 52, r.width - 80), Main, TextAnchor.MiddleLeft, Head);
            int pts = Festival.Points(f);
            bool owned = Save.EventThemeOwned(f);
            var end = Festival.EndOf(f, System.DateTime.Now);
            string line = owned ? "The " + et.name + " theme is yours for good."
                : "Score " + Festival.Goal.ToString("N0") + " points by " + end.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture) + " to keep the " + et.name + " theme.";
            Txt(new Rect(r.x + 40, r.y + 95, r.width - 80, 90), line, 32, th.dim, TextAnchor.UpperLeft, Body, true);
            var bar = new Rect(r.x + 40, r.y + 200, r.width - 80 - 250, 34);
            Box(bar, th.meterBg, 17);
            float k = owned ? 1f : Mathf.Clamp01(pts / (float)Festival.Goal);
            if (k > 0f) Box(new Rect(bar.x, bar.y, Mathf.Max(34, bar.width * k), bar.height), th.meterFill, 17);
            Txt(new Rect(bar.x, bar.y + 40, bar.width, 40), owned ? "Unlocked" : pts.ToString("N0") + " / " + Festival.Goal.ToString("N0"), 28, th.dim, TextAnchor.MiddleLeft);
            bool inUse = Save.Theme == ti;
            if (Btn(new Rect(r.xMax - 250, r.y + 185, 210, 100), inUse ? "IN USE" : "USE IT", inUse ? 2 : 0, 36, !inUse)) Save.Theme = ti;
        }

        // ------------------------------------------------------------------ levels
        void DrawLevels()
        {
            Dim(0.94f);
            HoldHeaderClick();
            float top = safeTop + 180f;
            float y = top - scroll;
            float cw = 168f, chh = 150f, gap = 22f, x0 = (VW - (5 * cw + 4 * gap)) * 0.5f;
            if (pickForRoom) { Txt(new Rect(0, y, VW, 50), "Pick the level for your room", 36, th.dim); y += 70; }
            for (int w = 0; w < 5; w++)
            {
                int first = w * 10 + 1;
                Txt(new Rect(x0, y, 900, 70), "World " + (w + 1) + " · " + Level.WorldName(first), 40, Main, TextAnchor.MiddleLeft, Head);
                y += 85;
                for (int i = 0; i < 10; i++)
                {
                    int n = first + i;
                    var r = new Rect(x0 + (i % 5) * (cw + gap), y + (i / 5) * (chh + gap), cw, chh);
                    bool open = n <= Save.MaxLevel;
                    bool cur = n == (pickForRoom ? hostLevel : Save.LastLevel);
                    var fill = cur ? Main : open ? Panel : A(Panel, 0.35f);
                    Box(r, fill, th.bRadius <= 0f ? 4 : 26);
                    if (open && !cur) Frame(r, A(Main, 0.6f), 3, th.bRadius <= 0f ? 4 : 26);
                    var tc = cur ? TextOn(Main) : open ? Main : A(th.dim, 0.45f);
                    Txt(new Rect(r.x, r.y + (Level.IsBoss(n) ? -14 : 0), r.width, r.height), n.ToString(), 54, tc, TextAnchor.MiddleCenter, Head);
                    if (Level.IsBoss(n)) Txt(new Rect(r.x, r.yMax - 48, r.width, 36), "BOSS", 24, tc);
                    if (open && Clicked(r))
                    {
                        if (pickForRoom) { hostLevel = n; pickForRoom = false; screen = Scr.Online; }
                        else StartSolo(n);
                    }
                    else if (!open && Clicked(r)) Note("Clear " + th.levelWord + " " + (n - 1) + " to open this one.");
                }
                y += 2 * chh + gap + 50;
            }
            scrollMax = Mathf.Max(0f, (y + scroll) - (VH - safeBot - 40f));
            Header("LEVELS", () => Go(pickForRoom ? Scr.Online : Scr.Title));
        }

        // ------------------------------------------------------------------ themes
        void DrawThemes()
        {
            Dim(0.94f);
            HoldHeaderClick();
            float y = safeTop + 180f - scroll;
            float cw = 465f, chh = 330f, gap = 30f, x0 = (VW - 2 * cw - gap) * 0.5f;
            Txt(new Rect(x0, y, 960, 60), "Your look · your mate picks their own", 34, th.dim, TextAnchor.MiddleLeft);
            y += 80;
            int count = 0;
            for (int i = 0; i < Theme.All.Length; i++)
            {
                if (Theme.All[i].fest != Fest.None) continue;
                ThemeCard(new Rect(x0 + (count % 2) * (cw + gap), y + (count / 2) * (chh + gap), cw, chh), i);
                count++;
            }
            y += ((count + 1) / 2) * (chh + gap) + 20;
            Txt(new Rect(x0, y, 960, 70), "Seasonal event themes", 46, Main, TextAnchor.MiddleLeft, Head);
            y += 75;
            Txt(new Rect(x0, y, 960, 100), "During each event its theme is open to everyone. Score " + Festival.Goal.ToString("N0") + " points while it's on to keep it for good. Events come back every year.", 30, th.dim, TextAnchor.UpperLeft, Body, true);
            y += 120;
            count = 0;
            for (int i = 0; i < Theme.All.Length; i++)
            {
                if (Theme.All[i].fest == Fest.None) continue;
                ThemeCard(new Rect(x0 + (count % 2) * (cw + gap), y + (count / 2) * (chh + gap), cw, chh), i);
                count++;
            }
            y += ((count + 1) / 2) * (chh + gap);
            scrollMax = Mathf.Max(0f, (y + scroll) - (VH - safeBot - 40f));
            Header("THEMES", () => Go(Scr.Title));
        }

        void ThemeCard(Rect r, int i)
        {
            var t = Theme.All[i];
            bool inUse = Save.Theme == i && t.Usable;
            float rad = t.bRadius <= 0f ? 6f : 30f;
            Box(r, t.bg, rad);
            Frame(r, inUse ? t.textMe : A(t.dim, 0.35f), inUse ? 8f : 3f, rad);
            var hf = HeadOf(t);
            Txt(new Rect(r.x + 24, r.y + 18, r.width - 48, 70), t.name, Fit(t.name, hf, 44, r.width - 48), t.textPartner, TextAnchor.MiddleLeft, hf);
            // a tiny field: partner paddle, bricks, ball, your paddle
            float cx = r.x + r.width * 0.5f;
            Box(new Rect(cx - 70, r.y + 100, 140, 18), t.padPartner, t.padRadius >= 1f ? 9 : 2);
            float bw = 56f, bh = 26f, g = 9f, bx0 = cx - (6 * bw + 5 * g) * 0.5f;
            for (int k = 0; k < 6; k++)
                for (int row = 0; row < 2; row++)
                {
                    var c = t.RowColour(row * 2 + k, 0);
                    if (t.bFixedFill.a > 0f) { Box(new Rect(bx0 + k * (bw + g), r.y + 136 + row * (bh + 8), bw, bh), t.bFixedFill, 6); Frame(new Rect(bx0 + k * (bw + g), r.y + 136 + row * (bh + 8), bw, bh), c, 3, 6); }
                    else Box(new Rect(bx0 + k * (bw + g), r.y + 136 + row * (bh + 8), bw, bh), c, t.bRadius <= 0f ? 0 : t.bShape == BrickShape.Rect ? 7 : 13);
                }
            Box(new Rect(cx + 40, r.y + 208, 22, 22), t.ballCol, t.ball == BallStyle.Square ? 0 : 11);
            Box(new Rect(cx - 75, r.y + 242, 150, 18), t.padMe, t.padRadius >= 1f ? 9 : 2);

            string status; bool locked = !t.Usable;
            if (inUse) status = "IN USE";
            else if (t.fest == Fest.None || Save.EventThemeOwned(t.fest)) status = "Tap to use";
            else if (Festival.Current == t.fest) status = "Event on · " + Festival.Points(t.fest).ToString("N0") + " / " + Festival.Goal.ToString("N0");
            else status = Festival.Dates(t.fest);
            if (locked)
            {
                Box(r, A(Ink, 0.55f), rad);
                Txt(new Rect(r.x, r.y + r.height * 0.5f - 70, r.width, 60), "LOCKED", 40, Color.white, TextAnchor.MiddleCenter, Head);
            }
            var sr = new Rect(r.x + 10, r.yMax - 64, r.width - 20, 50);
            Txt(sr, status, Fit(status, Body, 30, r.width - 30), locked ? Color.white : t.dim, TextAnchor.MiddleCenter, Body);
            if (Clicked(r))
            {
                if (locked) Note(t.name + ": comes back " + Festival.Dates(t.fest) + ".");
                else Save.Theme = i;
            }
        }

        // ------------------------------------------------------------------ online
        void DrawOnline()
        {
            Dim(0.86f);
            HoldHeaderClick();
            float y = safeTop + 200f;
            float bx = 120f, bw = VW - 240f;
            System.Action back = () =>
            {
                if (onlineStep == 1) { net.Stop(); onlineStep = 0; }
                else if (onlineStep == 2) onlineStep = 0;
                else Go(Scr.Title);
            };
            if (onlineStep == 0)
            {
                Txt(new Rect(bx, y, bw, 160), "Play together on two phones: one of you makes a room, the other joins with its 4-digit code.", 38, th.dim, TextAnchor.UpperCenter, Body, true);
                y += 190;
                Txt(new Rect(bx, y, bw, 60), "Your name: " + Save.Name, 40, Main, TextAnchor.MiddleCenter, Body);
                if (Btn(new Rect(VW * 0.5f - 140, y + 70, 280, 90), "CHANGE", 2, 32)) AskName();
                y += 220;
                if (Btn(new Rect(bx, y, bw, 140), "CREATE ROOM", 0, 52)) { hostLevel = Save.LastLevel; net.offline = shots; net.Create(); onlineStep = 1; }
                if (Btn(new Rect(bx, y + 170, bw, 140), "JOIN ROOM", 1, 52)) { joinCode = ""; onlineStep = 2; }
                Txt(new Rect(bx, y + 340, bw, 100), "You both need the internet. The room maker picks the level.", 32, A(th.dim, 0.8f), TextAnchor.UpperCenter, Body, true);
            }
            else if (onlineStep == 2) Keypad(y, bx, bw);
            else Room(y, bx, bw);
            Header("PLAY ONLINE", back);
        }

        void Keypad(float y, float bx, float bw)
        {
            Txt(new Rect(bx, y, bw, 60), "Type your mate's room code", 40, th.dim);
            y += 90;
            float bs = 150f, g = 26f, x0 = (VW - (4 * bs + 3 * g)) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x0 + i * (bs + g), y, bs, 170);
                Box(r, Panel, 24);
                Frame(r, A(Main, i == joinCode.Length ? 1f : 0.4f), i == joinCode.Length ? 6 : 3, 24);
                if (i < joinCode.Length) Txt(r, joinCode[i].ToString(), 96, Main, TextAnchor.MiddleCenter, Head);
            }
            y += 220;
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "DEL", "0", "JOIN" };
            float kw = 250f, kh = 130f, kg = 24f, kx = (VW - (3 * kw + 2 * kg)) * 0.5f;
            for (int i = 0; i < 12; i++)
            {
                var r = new Rect(kx + (i % 3) * (kw + kg), y + (i / 3) * (kh + kg), kw, kh);
                string k = keys[i];
                if (k == "JOIN")
                {
                    if (Btn(r, k, 0, 44, joinCode.Length == 4)) { net.Join(joinCode); onlineStep = 1; }
                }
                else if (k == "DEL") { if (Btn(r, k, 2, 38) && joinCode.Length > 0) joinCode = joinCode.Substring(0, joinCode.Length - 1); }
                else if (Btn(r, k, 1, 60) && joinCode.Length < 4) joinCode += k;
            }
        }

        void Room(float y, float bx, float bw)
        {
            string dots = new string('.', 1 + (int)(Time.time * 2f) % 3);
            switch (net.state)
            {
                case Net.St.Connecting:
                    Txt(new Rect(bx, y + 200, bw, 80), "Connecting" + dots, 48, Main, TextAnchor.MiddleCenter, Head);
                    break;
                case Net.St.Failed:
                case Net.St.Off:
                    Txt(new Rect(bx, y + 100, bw, 200), net.error.Length > 0 ? net.error : "Not connected.", 40, th.dim, TextAnchor.MiddleCenter, Body, true);
                    if (Btn(new Rect(bx, y + 350, bw, 130), "BACK", 1, 44)) { net.Stop(); onlineStep = 0; }
                    break;
                case Net.St.Waiting:
                    if (net.host)
                    {
                        Txt(new Rect(bx, y, bw, 60), "ROOM CODE", 40, th.dim, TextAnchor.MiddleCenter, Head);
                        Txt(new Rect(0, y + 60, VW, 260), net.code, 230, Main, TextAnchor.MiddleCenter, Head);
                        Txt(new Rect(bx, y + 340, bw, 120), "Tell your mate to tap JOIN ROOM and type this code.", 38, th.dim, TextAnchor.UpperCenter, Body, true);
                        Txt(new Rect(bx, y + 480, bw, 70), "Waiting for your mate" + dots, 42, th.textPartner, TextAnchor.MiddleCenter, Head);
                        if (Btn(new Rect(bx, y + 620, bw, 120), "CANCEL", 2, 40)) { net.Stop(); onlineStep = 0; }
                    }
                    else Txt(new Rect(bx, y + 200, bw, 80), "Joining room " + net.code + dots, 44, Main, TextAnchor.MiddleCenter, Head);
                    break;
                case Net.St.Lobby:
                    if (net.host)
                    {
                        Txt(new Rect(bx, y, bw, 100), net.partner + " joined!", Fit(net.partner + " joined!", Head, 70, bw), th.textPartner, TextAnchor.MiddleCenter, Head);
                        Txt(new Rect(bx, y + 110, bw, 60), "Room " + net.code, 34, th.dim);
                        string lv = th.levelWord + " " + hostLevel + " · " + Level.WorldName(hostLevel);
                        Txt(new Rect(bx, y + 210, bw, 50), "Level to play", 32, th.dim);
                        if (Btn(new Rect(bx, y + 265, bw, 120), lv, 1, 42)) { pickForRoom = true; Go(Scr.Levels); }
                        if (Btn(new Rect(bx, y + 420, bw, 150), "START", 0, 60)) StartHosted(hostLevel, false);
                        if (Btn(new Rect(bx, y + 600, bw, 110), "LEAVE ROOM", 2, 38)) { net.Stop(); onlineStep = 0; }
                    }
                    else
                    {
                        Txt(new Rect(bx, y, bw, 100), "You're in " + net.partner + "'s room", Fit("You're in " + net.partner + "'s room", Head, 64, bw), th.textPartner, TextAnchor.MiddleCenter, Head);
                        Txt(new Rect(bx, y + 140, bw, 140), "Waiting for " + net.partner + " to pick a level and start" + dots, 40, th.dim, TextAnchor.UpperCenter, Body, true);
                        Txt(new Rect(bx, y + 300, bw, 120), "You play the top paddle, but your phone shows it at the bottom.", 32, A(th.dim, 0.8f), TextAnchor.UpperCenter, Body, true);
                        if (Btn(new Rect(bx, y + 480, bw, 110), "LEAVE ROOM", 2, 38)) { net.Stop(); onlineStep = 0; }
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ settings & help
        void DrawSettings()
        {
            Dim(0.94f);
            HoldHeaderClick();
            float y = safeTop + 200f, bx = 120f, bw = VW - 240f;
            if (Btn(new Rect(bx, y, bw, 130), "Sound: " + (Save.Sound ? "ON" : "OFF"), 1, 44)) { Save.Sound = !Save.Sound; Sfx.I.ApplySettings(); Save.Flush(); }
            if (Btn(new Rect(bx, y + 160, bw, 130), "Vibration: " + (Save.Vibrate ? "ON" : "OFF"), 1, 44))
            {
                Save.Vibrate = !Save.Vibrate; Save.Flush();
#if UNITY_ANDROID && !UNITY_EDITOR
                if (Save.Vibrate) Handheld.Vibrate();
#endif
            }
            Txt(new Rect(bx, y + 330, bw, 60), "Name: " + Save.Name, 40, Main);
            if (Btn(new Rect(bx, y + 400, bw, 120), "CHANGE NAME", 2, 38)) AskName();
            Txt(new Rect(bx, y + 580, bw, 400),
                "Fonts: Orbitron, Baloo 2, Press Start 2P, Patrick Hand, Fredoka, Lilita One, Bungee, Nunito, Pacifico and Creepster (SIL Open Font License); Chewy and Mountains of Christmas (Apache License 2.0).\n\nBrickmates " + Application.version,
                28, A(th.dim, 0.8f), TextAnchor.UpperCenter, Body, true);
            Header("SETTINGS", () => Go(Scr.Title));
        }

        static readonly string[] HelpLines =
        {
            "You and your mate each have a paddle: one at the bottom, one at the top. The bricks are in the middle.",
            "Drag anywhere to move your paddle. Tap to serve when you hold the ball.",
            "You share 3 lives. If the ball gets past either paddle, the team loses one.",
            "Bricks you break sometimes drop a gift, and it flies to your MATE: wide paddle, sticky paddle, slow ball, multi ball or an extra life.",
            "Hit the ball in turns (you, mate, you...) to build the combo: up to x5 points. Fill the meter for a super ball that smashes through bricks.",
            "Twin bricks are linked by a line: hit both within 1.5 seconds. Double-ringed bricks take two hits; grey steel never breaks.",
            "Every 10th level has a boss. Online, each of you picks your own theme.",
        };

        void DrawHelp()
        {
            Dim(0.94f);
            HoldHeaderClick();
            float y = safeTop + 190f - scroll, bx = 90f, bw = VW - 180f;
            foreach (var l in HelpLines)
            {
                float h = Style(Body, 38, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(l), bw - 60) + 50;
                Box(new Rect(bx, y, bw, h), Panel, 26);
                Txt(new Rect(bx + 30, y + 25, bw - 60, h - 50), l, 38, Main, TextAnchor.UpperLeft, Body, true);
                y += h + 24;
            }
            scrollMax = Mathf.Max(0f, (y + scroll) - (VH - safeBot - 40f));
            Header("HOW TO PLAY", () => Go(Scr.Title));
        }

        // ------------------------------------------------------------------ in game
        void DrawPlay()
        {
            var t = th;
            var hf = Head;
            int partner = 1 - me;
            // gift labels over the field
            foreach (var l in labels)
            {
                var gp = WorldToGui(l.world);
                Txt(new Rect(gp.x - 100, gp.y - 30, 200, 60), l.text, l.size, l.col, TextAnchor.MiddleCenter, Body);
            }

            // partner bar (top)
            Box(new Rect(0, 0, VW, barTop), t.hudPartner, 0);
            if (t.lineW > 0f) Box(new Rect(0, barTop - t.lineW, VW, t.lineW), t.linePartner, 0);
            float ty = safeTop + 25f;
            string ps = PartnerName + " · " + sim.score[partner].ToString("N0");
            Txt(new Rect(40, ty, 620, 90), ps, Fit(ps, hf, 44, 620), t.textPartner, TextAnchor.MiddleLeft, hf);
            string lvl = t.levelWord + " " + sim.level;
            Txt(new Rect(560, ty, 330, 90), lvl, Fit(lvl, hf, 36, 330), t.dim, TextAnchor.MiddleRight, hf);
            var pr = new Rect(VW - 150, ty + 2, 110, 86);
            Box(pr, A(t.dim, 0.18f), 24);
            Box(new Rect(pr.x + 38, pr.y + 24, 11, 38), t.dim, 3);
            Box(new Rect(pr.x + 61, pr.y + 24, 11, 38), t.dim, 3);
            if (Clicked(pr))
            {
                if (mode == Mode.Guest) paused = !paused;   // a joined phone only opens its own menu
                else paused = !paused;
            }

            // my bar (bottom)
            float by = VH - barBot;
            Box(new Rect(0, by, VW, barBot), t.hudMe, 0);
            if (t.lineW > 0f) Box(new Rect(0, by, VW, t.lineW), t.lineMe, 0);
            float my = by + 30f;
            string ms = "You · " + sim.score[me].ToString("N0");
            Txt(new Rect(40, my, 420, 90), ms, Fit(ms, hf, 44, 420), t.textMe, TextAnchor.MiddleLeft, hf);
            var mr = new Rect(470, my + 34, 190, 22);
            Box(mr, t.meterBg, 11);
            float k = sim.Meter;
            if (k > 0f) Box(new Rect(mr.x, mr.y, Mathf.Max(22, mr.width * k), mr.height), t.meterFill, 11);
            Txt(new Rect(670, my, 110, 90), "x" + sim.Mult, 36, t.meterFill.a > 0 && Lum(t.meterFill) > 0.4f && Lum(t.hudMe) < 0.5f ? t.meterFill : t.textMe, TextAnchor.MiddleLeft, hf);
            var ic = Icon(t.life);
            for (int i = 0; i < Mathf.Min(sim.lives, 5); i++)
                GUI.DrawTexture(new Rect(VW - 90 - i * 58, my + 24, 44, 44), ic, ScaleMode.ScaleToFit, true, 0f, t.lifeCol, 0f, 0f);

            // messages
            float toY = VH * 0.5f + 140f;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var m = toasts[i];
                if (Event.current.type == EventType.Repaint) m.t += Time.unscaledDeltaTime;
                if (m.t > m.len) { toasts.RemoveAt(i); continue; }
                float a = Mathf.Clamp01((m.len - m.t) * 3f) * Mathf.Clamp01(m.t * 8f);
                int size = Fit(m.text, hf, 52, 960);
                float w = TextW(m.text, hf, size) + 70f;
                var r = new Rect((VW - w) * 0.5f, toY, w, 100);
                Box(r, A(t.hudMe, 0.85f * a), 50);
                Txt(r, m.text, size, A(t.textMe, a), TextAnchor.MiddleCenter, hf);
                toY += 115f;
            }

            // panels
            if (partnerGone) PanelPartnerGone();
            else if (paused) PanelPause();
            else if (sim.cleared) PanelCleared();
            else if (sim.over) PanelOver();
            else if (mode == Mode.Guest && snapPaused) PanelMsg(PartnerName + " paused the game", null);
        }

        Rect PanelRect(float h)
        {
            Box(new Rect(0, 0, VW, VH), A(Ink, 0.45f), 0);
            var r = new Rect(90, (VH - h) * 0.5f, VW - 180, h);
            Box(r, Panel, 40);
            Frame(r, Main, 5, 40);
            return r;
        }

        void PanelMsg(string text, string sub)
        {
            var r = PanelRect(260);
            Txt(new Rect(r.x + 30, r.y + 40, r.width - 60, 100), text, Fit(text, Head, 54, r.width - 60), Main, TextAnchor.MiddleCenter, Head);
            if (sub != null) Txt(new Rect(r.x + 30, r.y + 150, r.width - 60, 60), sub, 34, th.dim);
        }

        void PanelPause()
        {
            bool guest = mode == Mode.Guest;
            var r = PanelRect(guest ? 470 : 620);
            Txt(new Rect(r.x, r.y + 30, r.width, 110), guest ? "MENU" : "PAUSED", 72, Main, TextAnchor.MiddleCenter, Head);
            float bx = r.x + 60, bw = r.width - 120, y = r.y + 170;
            if (Btn(new Rect(bx, y, bw, 120), guest ? "BACK TO GAME" : "RESUME", 0, 46)) paused = false;
            y += 145;
            if (!guest) { if (Btn(new Rect(bx, y, bw, 120), "RESTART LEVEL", 1, 40)) Retry(); y += 145; }
            if (Btn(new Rect(bx, y, bw, 110), guest ? "LEAVE GAME" : "MENU", 2, 38)) { if (guest) LeaveGame(); else QuitToMenu(); }
        }

        void PanelCleared()
        {
            var r = PanelRect(600);
            string title = sim.level >= Level.Count ? "YOU BEAT THEM ALL!" : th.levelWord.ToUpperInvariant() + " " + sim.level + " CLEAR!";
            Txt(new Rect(r.x + 30, r.y + 30, r.width - 60, 120), title, Fit(title, Head, 70, r.width - 60), Main, TextAnchor.MiddleCenter, Head);
            Txt(new Rect(r.x, r.y + 150, r.width, 60), "Team score " + sim.Total.ToString("N0"), 40, th.dim);
            float bx = r.x + 60, bw = r.width - 120, y = r.y + 260;
            if (mode == Mode.Guest)
            {
                Txt(new Rect(bx, y, bw, 120), "Waiting for " + PartnerName + "...", 40, th.textPartner, TextAnchor.MiddleCenter, Body, true);
                if (Btn(new Rect(bx, y + 170, bw, 110), "LEAVE GAME", 2, 38)) LeaveGame();
                return;
            }
            if (sim.level < Level.Count && Btn(new Rect(bx, y, bw, 130), "NEXT LEVEL", 0, 50)) NextLevel();
            if (Btn(new Rect(bx, y + 160, bw, 110), "MENU", 2, 38)) QuitToMenu();
        }

        void PanelOver()
        {
            var r = PanelRect(600);
            Txt(new Rect(r.x, r.y + 30, r.width, 120), "GAME OVER", 76, Main, TextAnchor.MiddleCenter, Head);
            Txt(new Rect(r.x, r.y + 150, r.width, 60), "Team score " + sim.Total.ToString("N0"), 40, th.dim);
            float bx = r.x + 60, bw = r.width - 120, y = r.y + 260;
            if (mode == Mode.Guest)
            {
                Txt(new Rect(bx, y, bw, 120), "Waiting for " + PartnerName + "...", 40, th.textPartner, TextAnchor.MiddleCenter, Body, true);
                if (Btn(new Rect(bx, y + 170, bw, 110), "LEAVE GAME", 2, 38)) LeaveGame();
                return;
            }
            if (Btn(new Rect(bx, y, bw, 130), "TRY AGAIN", 0, 50)) Retry();
            if (Btn(new Rect(bx, y + 160, bw, 110), "MENU", 2, 38)) QuitToMenu();
        }

        void PanelPartnerGone()
        {
            var r = PanelRect(560);
            string who = net.partner.Length > 0 ? net.partner : "Your mate";
            Txt(new Rect(r.x + 30, r.y + 30, r.width - 60, 120), mode == Mode.Guest ? "Lost the host" : who + " left", 60, Main, TextAnchor.MiddleCenter, Head);
            float bx = r.x + 60, bw = r.width - 120, y = r.y + 200;
            if (mode == Mode.Host)
            {
                if (Btn(new Rect(bx, y, bw, 130), "PLAY ON WITH BUDDY", 0, 44))
                {
                    net.Stop(); mode = Mode.Solo; sim.remote1 = false; sim.pad[1].ai = true; partnerGone = false; paused = false;
                }
                if (Btn(new Rect(bx, y + 160, bw, 110), "MENU", 2, 38)) { net.Stop(); onlineStep = 0; mode = Mode.Solo; partnerGone = false; screen = Scr.Title; }
            }
            else
            {
                Txt(new Rect(bx, y, bw, 120), "The connection to " + who + " was lost.", 38, th.dim, TextAnchor.MiddleCenter, Body, true);
                if (Btn(new Rect(bx, y + 170, bw, 110), "MENU", 1, 40)) { partnerGone = false; LeaveGame(); }
            }
        }
    }
}
