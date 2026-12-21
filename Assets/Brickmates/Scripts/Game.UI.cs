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
        int onlineStep;               // 0 menu, 1 room, 2 typing a code, 3 room list
        string joinCode = "";
        TouchScreenKeyboard kb;
        int kbFor;                    // 0 player name, 1 theme name
        string note = ""; float noteT;
        Texture2D gloss, shadeTex;

        public static readonly string[] FontNames = { "Orbitron", "Baloo2", "PressStart2P", "PatrickHand", "Fredoka", "LilitaOne", "Bungee", "MountainsOfChristmas", "Nunito", "Pacifico", "Creepster", "Chewy" };

        void LoadFonts()
        {
            foreach (var n in FontNames)
            {
                var f = Resources.Load<Font>("Fonts/" + n);
                if (f != null) fonts[n] = f;
            }
            gloss = Ramp(0.22f, 0f);
            shadeTex = Ramp(0f, 0.28f);
        }

        /// <summary>A vertical ramp: white with alpha a at the top (gloss), or black with alpha b at the bottom (shade).</summary>
        static Texture2D Ramp(float a, float b)
        {
            var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            bool dark = b > 0f;
            for (int y = 0; y < 64; y++) t.SetPixel(0, y, new Color(dark ? 0f : 1f, dark ? 0f : 1f, dark ? 0f : 1f, dark ? Mathf.Lerp(0f, b, 1f - y / 63f) : Mathf.Lerp(0f, a, y / 63f)));
            t.Apply();
            return t;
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

        static readonly HashSet<string> Fancy = new HashSet<string> { "MountainsOfChristmas", "Creepster", "Pacifico", "PressStart2P" };

        /// <summary>Hard-to-read display fonts are only used for big text; smaller text uses the body font.</summary>
        Font Readable(Font f, int size)
        {
            if (f == null) return Body;
            if (size < 46 && Fancy.Contains(f.name)) return Body;
            return f;
        }

        void Txt(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, Font f = null, bool wrap = false)
        {
            var st = Style(Readable(f, size), size, a, wrap);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
        }

        /// <summary>Text with a soft drop shadow.</summary>
        void TxtS(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, Font f = null, bool wrap = false)
        {
            float o = Mathf.Max(2f, size * 0.06f);
            var sc = Lum(c) > 0.5f ? new Color(0f, 0f, 0f, 0.45f * c.a) : new Color(1f, 1f, 1f, 0.35f * c.a);
            Txt(new Rect(r.x + o * 0.4f, r.y + o, r.width, r.height), s, size, sc, a, f, wrap);
            Txt(r, s, size, c, a, f, wrap);
        }

        int Fit(string s, Font f, int size, float maxW)
        {
            while (size > 24 && Style(Readable(f, size), size, TextAnchor.MiddleCenter, false).CalcSize(new GUIContent(s)).x > maxW) size -= 2;
            return size;
        }

        float TextW(string s, Font f, int size) => Style(Readable(f, size), size, TextAnchor.MiddleCenter, false).CalcSize(new GUIContent(s)).x;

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

        /// <summary>A panel with a drop shadow and a soft gloss on top.</summary>
        void Card(Rect r, Color c, float radius, float shadow = 10f)
        {
            if (c.a <= 0f) return;
            if (shadow > 0f) Box(new Rect(r.x, r.y + shadow, r.width, r.height), new Color(0f, 0f, 0f, 0.28f * c.a), radius);
            Box(r, c, radius);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * 0.55f), gloss, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, c.a), 0f, radius);
        }

        static float Lum(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        static Color A(Color c, float a) { c.a = a; return c; }
        static readonly Color Ink = new Color(0.07f, 0.06f, 0.1f);

        Color PanelOf(Theme t) => Lum(t.bg) > 0.5f ? Color.Lerp(t.bg, Color.white, 0.65f) : Color.Lerp(t.bg, Color.white, 0.09f);
        Color Panel => PanelOf(th);
        Color TextOn(Color bg) => Lum(bg) > 0.55f ? Ink : Color.white;
        Color MainOf(Theme t) => Lum(t.bg) > 0.55f ? Color.Lerp(t.textMe, Ink, 0.2f) : t.textMe;
        Color Main => MainOf(th);

        // ---- clipped lists: content drawn inside never spills over tabs or headers above it
        Vector2? clipHeld;
        float clipTop;

        void ClipBegin(float top)
        {
            clipTop = top;
            clipHeld = null;
            if (click.HasValue)
            {
                if (click.Value.y < top) { clipHeld = click; click = null; }
                else click = click.Value - new Vector2(0f, top);
            }
            GUI.BeginGroup(new Rect(0f, top, VW, Mathf.Max(0f, VH - top)));
        }

        void ClipEnd()
        {
            GUI.EndGroup();
            if (click.HasValue) click = click.Value + new Vector2(0f, clipTop);
            else if (clipHeld.HasValue) click = clipHeld;
            clipHeld = null;
        }

        bool Clicked(Rect r)
        {
            if (click.HasValue && r.Contains(click.Value)) { click = null; Sfx.I.Play("click", 0.5f); return true; }
            return false;
        }

        /// <summary>kind 0 = main button, 1 = outlined, 2 = quiet.</summary>
        bool Btn(Rect r, string label, int kind = 1, int size = 44, bool enabled = true)
        {
            var main = Main;
            bool hot = enabled && down && r.Contains(mouse) && r.Contains(pressPos) && !dragging;
            float rad = Mathf.Min(r.height * 0.5f, th.bRadius <= 0f ? 6f : 38f);
            Color fill, text;
            if (kind == 0) { fill = main; text = TextOn(main); }
            else if (kind == 1) { fill = Panel; text = main; }
            else { fill = A(Panel, 0.75f); text = Color.Lerp(th.dim, main, 0.3f); }
            if (!enabled) { fill = A(fill, 0.35f); text = A(text, 0.45f); }
            var rr = hot ? new Rect(r.x, r.y + 5, r.width, r.height) : r;
            if (kind == 0 && enabled) Box(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 18), A(main, 0.18f), rad + 6);
            Card(rr, fill, rad, hot ? 3f : kind == 2 ? 6f : 10f);
            if (kind == 1) Frame(rr, A(main, 0.85f), 4f, rad);
            var f = Head;
            int size2 = Fit(label, f, size, r.width - 40f);
            if (kind == 0) TxtS(rr, label, size2, text, TextAnchor.MiddleCenter, f);
            else Txt(rr, label, size2, text, TextAnchor.MiddleCenter, f);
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
                    // a rounded, lit surface: bevel near the edge, light from the top left, a shiny spot
                    const float e = 0.02f, bev = 0.28f;
                    float gx = IconSdf(k, u + e, v) - IconSdf(k, u - e, v), gy = IconSdf(k, u, v + e) - IconSdf(k, u, v - e);
                    float inner = Mathf.Clamp01(-d / bev);
                    var n = new Vector3(gx, gy, 0f).normalized * (1f - inner) + new Vector3(0f, 0f, 1f) * inner;
                    n.Normalize();
                    float diff = Mathf.Clamp01(Vector3.Dot(n, new Vector3(-0.45f, 0.55f, 0.7f).normalized));
                    float lit = 0.45f + 0.6f * diff;
                    float spec = Mathf.Clamp01(1f - new Vector2(u + 0.3f, v - 0.38f).magnitude * 3.2f);
                    lit = Mathf.Min(1f, lit + spec * spec * 0.9f);
                    px[y * N + x] = new Color(lit, lit, lit, a);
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
                    float lim = Mathf.Lerp(0.42f, 0.95f, 1f - Mathf.Abs(seg) / (Mathf.PI / 5f));
                    return rr - lim;
                }
                case LifeIcon.Egg: { float rx = 0.66f * (1f + 0.15f * -v); return new Vector2(u / rx, v / 0.92f).magnitude - 1f; }
                case LifeIcon.Flame: { float rx = 0.62f * (1f - Mathf.Max(0f, v) * 0.75f); return new Vector2(u / Mathf.Max(0.08f, rx), (v + 0.1f) / 0.9f).magnitude - 1f; }
                case LifeIcon.Coin:
                {
                    float d = new Vector2(u, v).magnitude - 0.92f;
                    float hole = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - 0.26f;
                    return Mathf.Max(d, -hole);
                }
                case LifeIcon.Pumpkin: return Mathf.Min(new Vector2(u / 0.95f, (v + 0.1f) / 0.7f).magnitude - 1f, Mathf.Max(Mathf.Abs(u) - 0.09f, Mathf.Abs(v - 0.72f) - 0.2f));
                default: return new Vector2(u, v).magnitude - 0.85f;
            }
        }

        // ------------------------------------------------------------------ OnGUI
        void OnGUI()
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(gs, gs, 1f));
            PollKeyboard();
            // while the update panel is open, taps belong to it only
            var heldClick = click;
            if (UpdVisible) click = null;
            switch (screen)
            {
                case Scr.Title: DrawTitle(); break;
                case Scr.Levels: DrawLevels(); break;
                case Scr.Themes: DrawThemes(); break;
                case Scr.Online: DrawOnline(); break;
                case Scr.Settings: DrawSettings(); break;
                case Scr.Help: DrawHelp(); break;
                case Scr.Play: DrawPlay(); break;
                case Scr.Editor: DrawEditor(); break;
                case Scr.Style: DrawStyle(); break;
                case Scr.Awards: DrawAwards(); break;
                case Scr.Event: DrawTrack(); break;
            }
            if (screen != Scr.Play && toasts.Count > 0) DrawToasts(VH - safeBot - 420f);
            if (kb != null) KeyboardBox();
            if (UpdVisible) click = heldClick;
            DrawUpdate();
            if (noteT > 0f && Event.current.type == EventType.Repaint) noteT -= Time.unscaledDeltaTime;
            if (noteT > 0f)
            {
                var r = new Rect(80, VH - safeBot - 260, 920, 110);
                Card(r, A(Ink, 0.92f), 30);
                Txt(r, note, Fit(note, Body, 36, 860), Color.white, TextAnchor.MiddleCenter, Body);
            }
        }

        void Note(string s) { note = s; noteT = 2.8f; }

        void PollKeyboard()
        {
            if (kb == null) return;
            if (kb.status == TouchScreenKeyboard.Status.Done)
            {
                if (kbFor == 0) { Save.Name = kb.text; Save.Flush(); }
                else if (ed != null) { var n = Theme.Clean(kb.text); if (n.Length > 0) ed.name = n; }
                kb = null;
            }
            else if (kb.status != TouchScreenKeyboard.Status.Visible) kb = null;
        }

        /// <summary>While the phone keyboard is open, show what is being typed at the top of the screen.</summary>
        void KeyboardBox()
        {
            if (kb.status != TouchScreenKeyboard.Status.Visible) return;
            Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0f, 0.55f), 0);
            var r = new Rect(60, safeTop + 150f, VW - 120, 230);
            Card(r, Panel, 34, 10f);
            Frame(r, Main, 5, 34);
            string label = kbFor == 0 ? "Your name" : "Theme name";
            Txt(new Rect(r.x + 40, r.y + 20, r.width - 80, 60), label, 34, th.dim, TextAnchor.MiddleLeft, Body);
            string text = kb.text ?? "";
            bool caret = (Time.unscaledTime * 2f) % 2f < 1f;
            string shown = text + (caret ? "|" : " ");
            TxtS(new Rect(r.x + 40, r.y + 90, r.width - 80, 110), shown, Fit(shown, Body, 64, r.width - 80), Lum(Panel) > 0.5f ? Ink : Color.white, TextAnchor.MiddleLeft, Body);
        }

        void AskName()
        {
            kbFor = 0;
            TouchScreenKeyboard.hideInput = false;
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
            Box(new Rect(0, 0, VW, top + 130), A(th.bg, 1f), 0);
            GUI.DrawTexture(new Rect(0, top + 130, VW, 30), shadeTex, ScaleMode.StretchToFill, true, 0f, new Color(1, 1, 1, Lum(th.bg) > 0.5f ? 0.4f : 1f), 0f, 0f);
            if (Btn(new Rect(40, top + 15, 200, 100), "BACK", 2, 38)) back();
            TxtS(new Rect(260, top, 560, 130), title, Fit(title, Head, 64, 560), Main, TextAnchor.MiddleCenter, Head);
            return top + 150;
        }

        void GoldChip(float right, float y)
        {
            string g = Save.Gold.ToString("N0");
            float w = TextW(g, Head, 40) + 110f;
            var r = new Rect(right - w, y, w, 86);
            Card(r, A(Panel, 0.95f), 43, 6);
            GUI.DrawTexture(new Rect(r.x + 18, r.y + 18, 50, 50), Icon(LifeIcon.Coin), ScaleMode.ScaleToFit, true, 0f, new Color(1f, 0.8f, 0.25f), 0f, 0f);
            Txt(new Rect(r.x + 78, r.y, w - 90, 86), g, 40, Main, TextAnchor.MiddleLeft, Head);
        }

        // ------------------------------------------------------------------ title
        void DrawTitle()
        {
            Box(new Rect(0, 0, VW, VH), A(th.bg, 0.45f), 0);
            Box(new Rect(0, VH * 0.3f, VW, VH * 0.7f), A(th.bg, 0.5f), 0);
            GoldChip(VW - 40f, safeTop + 30f);
            var hf = Head;
            float y = safeTop + 150f;
            int size = Fit("BRICKMATES", hf, 160, 960);
            float w1 = TextW("BRICK", hf, size), w2 = TextW("MATES", hf, size);
            float x = (VW - w1 - w2) * 0.5f;
            float bounce = Mathf.Sin(Time.time * 2f) * 6f;
            // glow behind the logo
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f, o = 7f;
                Txt(new Rect(x + Mathf.Cos(a) * o, y + Mathf.Sin(a) * o + bounce, w1 + 4, 200), "BRICK", size, A(Main, 0.12f), TextAnchor.MiddleLeft, hf);
                Txt(new Rect(x + w1 + Mathf.Cos(a) * o, y + Mathf.Sin(a) * o - bounce, w2 + 4, 200), "MATES", size, A(th.textPartner, 0.12f), TextAnchor.MiddleLeft, hf);
            }
            TxtS(new Rect(x, y + bounce, w1 + 4, 200), "BRICK", size, Main, TextAnchor.MiddleLeft, hf);
            TxtS(new Rect(x + w1, y - bounce, w2 + 4, 200), "MATES", size, th.textPartner, TextAnchor.MiddleLeft, hf);
            Txt(new Rect(0, y + 190, VW, 60), "Co-op brick breaker for two", 42, th.dim);

            float bx = 140f, bw = VW - 280f, by = Mathf.Max(y + 320f, VH * 0.33f);
            if (Btn(new Rect(bx, by, bw, 145), "PLAY ONLINE", 0, 58))
            {
                if (Outdated) { updShown = true; Note("Update to " + upd.versionName + " to play online."); }
                else { Go(Scr.Online); onlineStep = 0; }
            }
            if (Btn(new Rect(bx, by + 170, bw, 130), "PLAY WITH BUDDY", 1, 48)) StartSolo(Save.LastLevel);
            Txt(new Rect(bx, by + 302, bw, 44), "Buddy is a computer partner · " + th.levelWord + " " + Save.LastLevel, 32, th.dim);
            float hw = (bw - 30f) * 0.5f;
            float ry = by + 360f;
            if (Btn(new Rect(bx, ry, hw, 115), "LEVELS", 1, 42)) { pickForRoom = false; Go(Scr.Levels); }
            if (Btn(new Rect(bx + hw + 30, ry, hw, 115), "THEMES", 1, 42)) Go(Scr.Themes);
            if (Btn(new Rect(bx, ry + 140, hw, 115), "STYLE", 1, 42)) { shopKind = 0; Go(Scr.Style); }
            if (Btn(new Rect(bx + hw + 30, ry + 140, hw, 115), "AWARDS " + Achievements.DoneCount() + "/" + Achievements.All.Length, 1, 38)) Go(Scr.Awards);
            if (Btn(new Rect(bx, ry + 280, hw, 95), "HOW TO PLAY", 2, 32)) Go(Scr.Help);
            if (Btn(new Rect(bx + hw + 30, ry + 280, hw, 95), "SETTINGS", 2, 32)) Go(Scr.Settings);

            float cardTop = ry + 410f;
            var f = Festival.Current;
            if (f != Fest.None)
            {
                float ch = 320f;
                float cy = Mathf.Max(cardTop, VH - safeBot - ch - 80f);
                EventCard(new Rect(70, cy, VW - 140, ch), f);
            }
            Txt(new Rect(0, VH - safeBot - 70, VW, 50), "Best " + Save.Best.ToString("N0") + "  ·  " + Save.Points.ToString("N0") + " points in total", 32, A(th.dim, 0.85f));
        }

        void EventCard(Rect r, Fest f)
        {
            int ti = Theme.IndexOf(f);
            var et = Theme.All[ti];
            // the card is drawn in the event's own colours
            Card(r, A(et.hudMe, 0.97f), 34);
            Frame(r, MainOf(et), 4, 34);
            var ef = HeadOf(et);
            string head = Festival.Name(f) + " event is on!";
            TxtS(new Rect(r.x + 40, r.y + 20, r.width - 80, 72), head, Fit(head, ef, 54, r.width - 80), MainOf(et), TextAnchor.MiddleLeft, ef);
            int pts = Festival.Points(f);
            bool owned = Save.EventThemeOwned(f);
            var end = Festival.EndOf(f, System.DateTime.Now);
            int steps = Festival.StepsOwned(f);
            string line = steps + " / 15 rewards: the " + et.name + " theme and 14 cosmetics. Score points by " + end.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture) + ".";
            Txt(new Rect(r.x + 40, r.y + 95, r.width - 80, 90), line, 32, et.dim, TextAnchor.UpperLeft, Body, true);
            var bar = new Rect(r.x + 40, r.y + 200, r.width - 80 - 250, 34);
            Box(bar, et.meterBg, 17);
            float k = Mathf.Clamp01(pts / (float)Festival.Track[Festival.Track.Length - 1]);
            if (k > 0f)
            {
                var fr = new Rect(bar.x, bar.y, Mathf.Max(34, bar.width * k), bar.height);
                Box(fr, et.meterFill, 17);
                GUI.DrawTexture(new Rect(fr.x, fr.y, fr.width, fr.height * 0.6f), gloss, ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 17);
            }
            int next = -1;
            for (int i = 0; i < Festival.Track.Length; i++) if (!Festival.StepOwned(f, i)) { next = i; break; }
            Txt(new Rect(bar.x, bar.y + 40, bar.width, 40), pts.ToString("N0") + " pts" + (next >= 0 ? " · next at " + Festival.Track[next].ToString("N0") : " · all earned!"), 32, et.dim, TextAnchor.MiddleLeft);
            if (Btn(new Rect(r.xMax - 250, r.y + 185, 210, 100), "REWARDS", 0, 34)) OpenTrack(f);
        }

        // ------------------------------------------------------------------ levels
        void DrawLevels()
        {
            Dim(0.93f);
            HoldHeaderClick();
            float top = safeTop + 180f;
            float y = top - scroll;
            float cw = 168f, chh = 150f, gap = 22f, x0 = (VW - (5 * cw + 4 * gap)) * 0.5f;
            if (pickForRoom) { Txt(new Rect(0, y, VW, 50), "Pick the level for your room", 36, th.dim); y += 70; }
            for (int w = 0; w < 5; w++)
            {
                int first = w * 10 + 1;
                TxtS(new Rect(x0, y, 900, 70), "World " + (w + 1) + " · " + Level.WorldName(first), 42, Main, TextAnchor.MiddleLeft, Head);
                y += 85;
                for (int i = 0; i < 10; i++)
                {
                    int n = first + i;
                    var r = new Rect(x0 + (i % 5) * (cw + gap), y + (i / 5) * (chh + gap), cw, chh);
                    bool open = n <= Save.MaxLevel;
                    bool cur = n == (pickForRoom ? hostLevel : Save.LastLevel);
                    var fill = cur ? Main : open ? Panel : A(Panel, 0.35f);
                    float rad = th.bRadius <= 0f ? 4 : 28;
                    Card(r, fill, rad, open ? 8f : 0f);
                    if (open && !cur) Frame(r, A(Main, 0.55f), 3, rad);
                    var tc = cur ? TextOn(Main) : open ? Main : A(th.dim, 0.45f);
                    TxtS(new Rect(r.x, r.y + (Level.IsBoss(n) ? -14 : 0), r.width, r.height), n.ToString(), 56, tc, TextAnchor.MiddleCenter, Head);
                    if (Level.IsBoss(n)) Txt(new Rect(r.x, r.yMax - 48, r.width, 36), "BOSS", 32, tc);
                    if (open && Clicked(r))
                    {
                        if (pickForRoom) { hostLevel = n; pickForRoom = false; screen = Scr.Online; net.UpdateInfo(n); }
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
            Dim(0.93f);
            HoldHeaderClick();
            float y = safeTop + 180f - scroll;
            float cw = 465f, chh = 340f, gap = 30f, x0 = (VW - 2 * cw - gap) * 0.5f;
            Txt(new Rect(x0, y, 960, 60), "Your look · online, your half of the field shows it", 32, th.dim, TextAnchor.MiddleLeft);
            y += 80;
            int count = 0;
            // event themes you own (or whose event is on now) come first, then the everyday themes
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Theme.All.Length; i++)
                {
                    var ti = Theme.All[i];
                    bool evUsable = ti.fest != Fest.None && ti.Usable;
                    if (pass == 0 ? !evUsable : ti.fest != Fest.None) continue;
                    ThemeCard(new Rect(x0 + (count % 2) * (cw + gap), y + (count / 2) * (chh + gap), cw, chh), i);
                    count++;
                }
            y += ((count + 1) / 2) * (chh + gap) + 20;

            TxtS(new Rect(x0, y, 960, 70), "Your own themes", 46, Main, TextAnchor.MiddleLeft, Head);
            y += 75;
            Txt(new Rect(x0, y, 960, 60), "Make up to " + Theme.Slots + " with the theme editor.", 32, th.dim, TextAnchor.UpperLeft, Body, true);
            y += 70;
            for (int k = 0; k < Theme.Slots; k++)
            {
                var r = new Rect(x0 + (k % 2) * (cw + gap), y + (k / 2) * (chh + gap), cw, chh);
                var t = Theme.Get(Theme.All.Length + k);
                if (t == null)
                {
                    Card(r, A(Panel, 0.6f), 30, 0f);
                    Frame(r, A(Main, 0.5f), 4, 30);
                    TxtS(new Rect(r.x, r.y, r.width, r.height - 40), "+", 120, Main, TextAnchor.MiddleCenter, Head);
                    Txt(new Rect(r.x, r.yMax - 100, r.width, 60), "NEW THEME", 36, Main, TextAnchor.MiddleCenter, Head);
                    if (Clicked(r)) OpenEditor(k, Theme.Current.Clone(), true);
                }
                else ThemeCard(r, Theme.All.Length + k);
            }
            y += ((Theme.Slots + 1) / 2) * (chh + gap) + 20;

            TxtS(new Rect(x0, y, 960, 70), "Seasonal event themes", 46, Main, TextAnchor.MiddleLeft, Head);
            y += 75;
            Txt(new Rect(x0, y, 960, 100), "During each event its theme is open to everyone. Each event has 15 rewards on its points track: the theme (at " + Festival.Goal.ToString("N0") + " points) and 14 cosmetics.", 32, th.dim, TextAnchor.UpperLeft, Body, true);
            y += 115;
            if (Btn(new Rect(x0, y, 960, 100), "SEE EVENT REWARDS", 1, 38)) OpenTrack(Festival.Current);
            y += 130;
            count = 0;
            for (int i = 0; i < Theme.All.Length; i++)
            {
                if (Theme.All[i].fest == Fest.None || Theme.All[i].Usable) continue;
                ThemeCard(new Rect(x0 + (count % 2) * (cw + gap), y + (count / 2) * (chh + gap), cw, chh), i);
                count++;
            }
            y += ((count + 1) / 2) * (chh + gap);
            scrollMax = Mathf.Max(0f, (y + scroll) - (VH - safeBot - 40f));
            Header("THEMES", () => Go(Scr.Title));
        }

        void ThemeCard(Rect r, int i)
        {
            var t = Theme.Get(i);
            bool inUse = Save.Theme == i && t.Usable;
            float rad = t.bRadius <= 0f ? 6f : 30f;
            Card(r, t.bg, rad);
            var b2 = t.bg2.a > 0f ? t.bg2 : t.bg;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * 0.5f), gloss, ScaleMode.StretchToFill, true, 0f, A(b2, 1f), 0f, rad);
            Frame(r, inUse ? t.textMe : A(t.dim, 0.35f), inUse ? 8f : 3f, rad);
            var hf = HeadOf(t);
            TxtS(new Rect(r.x + 24, r.y + 16, r.width - 48, 70), t.name, Fit(t.name, hf, 44, r.width - 48), t.textPartner, TextAnchor.MiddleLeft, hf);
            // a tiny field: partner paddle, bricks, ball, your paddle
            float cx = r.x + r.width * 0.5f;
            Card(new Rect(cx - 70, r.y + 98, 140, 20), t.padPartner, t.padRadius >= 1f ? 10 : 2, 4f);
            float bw = 56f, bh = 26f, g = 9f, bx0 = cx - (6 * bw + 5 * g) * 0.5f;
            for (int k = 0; k < 6; k++)
                for (int row = 0; row < 2; row++)
                {
                    var c = t.RowColour(row * 2 + k, 0);
                    var br = new Rect(bx0 + k * (bw + g), r.y + 138 + row * (bh + 9), bw, bh);
                    float brad = t.bRadius <= 0f ? 0 : t.bShape == BrickShape.Rect ? 7 : 13;
                    if (t.bFixedFill.a > 0f) { Card(br, t.bFixedFill, 6, 4f); Frame(br, c, 3, 6); }
                    else Card(br, c, brad, 4f);
                }
            Card(new Rect(cx + 40, r.y + 214, 24, 24), t.ballCol, t.ball == BallStyle.Square ? 0 : 12, 3f);
            Card(new Rect(cx - 75, r.y + 250, 150, 20), t.padMe, t.padRadius >= 1f ? 10 : 2, 4f);

            string status; bool locked = !t.Usable;
            if (inUse) status = "IN USE";
            else if (t.custom || t.fest == Fest.None || Save.EventThemeOwned(t.fest)) status = "Tap to use";
            else if (Festival.Current == t.fest) status = "Event on · " + Festival.Points(t.fest).ToString("N0") + " / " + Festival.Goal.ToString("N0");
            else status = Festival.Dates(t.fest);
            if (locked)
            {
                Box(r, A(Ink, 0.55f), rad);
                TxtS(new Rect(r.x, r.y + r.height * 0.5f - 70, r.width, 60), "LOCKED", 40, Color.white, TextAnchor.MiddleCenter, Head);
            }
            var sr = new Rect(r.x + 10, r.yMax - 62, r.width - 20, 50);
            if (t.custom)
            {
                var er = new Rect(r.xMax - 150, r.yMax - 82, 130, 66);
                Card(er, A(t.textMe, 0.95f), 33, 5f);
                Txt(er, "EDIT", 32, TextOn(t.textMe), TextAnchor.MiddleCenter, hf);
                if (Clicked(er)) { OpenEditor(t.slot, t.Clone(), false); return; }
                sr = new Rect(r.x + 20, r.yMax - 62, r.width - 190, 50);
            }
            Txt(sr, status, Fit(status, Body, 32, sr.width - 10), locked ? Color.white : t.dim, t.custom ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, Body);
            if (Clicked(r))
            {
                if (locked) OpenTrack(t.fest);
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
                if (onlineStep == 1 || onlineStep == 3) { net.Stop(); onlineStep = 0; quickJoin = false; }
                else if (onlineStep == 2) onlineStep = 0;
                else Go(Scr.Title);
            };
            if (onlineStep == 0)
            {
                Txt(new Rect(bx, y, bw, 120), "Play together on two phones. Make a room, find one in the list, or join a mate with their code.", 36, th.dim, TextAnchor.UpperCenter, Body, true);
                y += 140;
                Txt(new Rect(bx, y, bw - 300, 90), "You: " + Save.Name, 40, Main, TextAnchor.MiddleLeft, Body);
                if (Btn(new Rect(bx + bw - 280, y, 280, 90), "CHANGE", 2, 32)) AskName();
                y += 130;
                if (Btn(new Rect(bx, y, bw, 140), "QUICK JOIN", 0, 54)) { quickJoin = true; quickT = 0f; net.offline = shots; net.Browse(); onlineStep = 3; }
                y += 165;
                float hw = (bw - 30f) * 0.5f;
                if (Btn(new Rect(bx, y, hw, 125), "FIND ROOMS", 1, 42)) { quickJoin = false; net.offline = shots; net.Browse(); onlineStep = 3; }
                if (Btn(new Rect(bx + hw + 30, y, hw, 125), "JOIN BY CODE", 1, 42)) { joinCode = ""; onlineStep = 2; }
                y += 170;
                Box(new Rect(bx, y, bw, 4), A(th.dim, 0.25f), 2);
                y += 40;
                if (Btn(new Rect(bx, y, bw, 140), "CREATE ROOM", 1, 50)) { hostLevel = Save.LastLevel; net.offline = shots; net.Create(Save.PublicRooms, hostLevel); onlineStep = 1; }
                y += 160;
                var tr = new Rect(bx, y, bw, 100);
                Card(tr, A(Panel, 0.7f), 50, 0f);
                var half = new Rect(tr.x + 8, tr.y + 8, (tr.width - 16) * 0.5f, tr.height - 16);
                var half2 = new Rect(half.xMax, half.y, half.width, half.height);
                Card(Save.PublicRooms ? half : half2, Main, 42, 4f);
                Txt(half, "PUBLIC", 34, Save.PublicRooms ? TextOn(Main) : th.dim, TextAnchor.MiddleCenter, Head);
                Txt(half2, "PRIVATE", 34, !Save.PublicRooms ? TextOn(Main) : th.dim, TextAnchor.MiddleCenter, Head);
                if (Clicked(half)) Save.PublicRooms = true;
                if (Clicked(half2)) Save.PublicRooms = false;
                Txt(new Rect(bx, y + 115, bw, 90), Save.PublicRooms ? "Public rooms show in everyone's room list." : "Private rooms can only be joined with the code.", 32, A(th.dim, 0.85f), TextAnchor.UpperCenter, Body, true);
            }
            else if (onlineStep == 2) Keypad(y, bx, bw);
            else if (onlineStep == 3) RoomList(y, bx, bw);
            else Room(y, bx, bw);
            Header("PLAY ONLINE", back);
        }

        void RoomList(float y, float bx, float bw)
        {
            string dots = new string('.', 1 + (int)(Time.time * 2f) % 3);
            if (net.state == Net.St.Failed)
            {
                Txt(new Rect(bx, y + 100, bw, 200), net.error, 40, th.dim, TextAnchor.MiddleCenter, Body, true);
                if (Btn(new Rect(bx, y + 350, bw, 130), "BACK", 1, 44)) { net.Stop(); onlineStep = 0; }
                return;
            }
            TxtS(new Rect(bx, y, bw, 70), quickJoin ? "Finding a room" + dots : "Open rooms", 50, Main, TextAnchor.MiddleCenter, Head);
            y += 100;
            if (net.state == Net.St.Connecting) { Txt(new Rect(bx, y + 100, bw, 80), "Connecting" + dots, 40, th.dim); return; }
            var rooms = net.OpenRooms();
            if (rooms.Count == 0)
            {
                Txt(new Rect(bx, y + 40, bw, 160), "No open rooms right now. New ones appear here by themselves, or make your own.", 36, th.dim, TextAnchor.UpperCenter, Body, true);
                if (Btn(new Rect(bx, y + 240, bw, 130), "CREATE ROOM", 0, 48)) { hostLevel = Save.LastLevel; net.Create(Save.PublicRooms, hostLevel); onlineStep = 1; }
                return;
            }
            foreach (var r in rooms)
            {
                if (y > VH - safeBot - 200) break;
                var cr = new Rect(bx - 40, y, bw + 80, 180);
                Card(cr, Panel, 34);
                Frame(cr, A(Main, 0.4f), 3, 34);
                TxtS(new Rect(cr.x + 36, cr.y + 22, cr.width - 330, 70), r.name, Fit(r.name, Head, 46, cr.width - 330), Main, TextAnchor.MiddleLeft, Head);
                Txt(new Rect(cr.x + 36, cr.y + 92, cr.width - 330, 60), (r.title.Length > 0 ? r.title + "  ·  " : "") + "Level " + r.level + " · " + Level.WorldName(r.level), 32, th.dim, TextAnchor.MiddleLeft, Body);
                if (Btn(new Rect(cr.xMax - 270, cr.y + 35, 240, 110), "JOIN", 0, 44)) { net.Join(r.code); onlineStep = 1; return; }
                y += 205;
            }
        }

        void Keypad(float y, float bx, float bw)
        {
            Txt(new Rect(bx, y, bw, 60), "Type your mate's room code", 40, th.dim);
            y += 90;
            float bs = 150f, g = 26f, x0 = (VW - (4 * bs + 3 * g)) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x0 + i * (bs + g), y, bs, 170);
                Card(r, Panel, 24);
                Frame(r, A(Main, i == joinCode.Length ? 1f : 0.4f), i == joinCode.Length ? 6 : 3, 24);
                if (i < joinCode.Length) TxtS(r, joinCode[i].ToString(), 96, Main, TextAnchor.MiddleCenter, Head);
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
                    TxtS(new Rect(bx, y + 200, bw, 80), "Connecting" + dots, 48, Main, TextAnchor.MiddleCenter, Head);
                    break;
                case Net.St.Failed:
                case Net.St.Off:
                case Net.St.Browsing:
                    Txt(new Rect(bx, y + 100, bw, 200), net.error.Length > 0 ? net.error : "Not connected.", 40, th.dim, TextAnchor.MiddleCenter, Body, true);
                    if (Btn(new Rect(bx, y + 350, bw, 130), "BACK", 1, 44)) { net.Stop(); onlineStep = 0; }
                    break;
                case Net.St.Waiting:
                    if (net.host)
                    {
                        Txt(new Rect(bx, y, bw, 60), (net.pub ? "PUBLIC" : "PRIVATE") + " ROOM CODE", 40, th.dim, TextAnchor.MiddleCenter, Head);
                        var cr = new Rect(140, y + 70, VW - 280, 260);
                        Card(cr, Panel, 40);
                        TxtS(cr, net.code, 220, Main, TextAnchor.MiddleCenter, Head);
                        Txt(new Rect(bx, y + 360, bw, 120), net.pub ? "Your room is in the room list. A mate can also join with this code." : "Tell your mate to tap JOIN BY CODE and type this code.", 36, th.dim, TextAnchor.UpperCenter, Body, true);
                        TxtS(new Rect(bx, y + 490, bw, 70), "Waiting for a mate" + dots, 44, th.textPartner, TextAnchor.MiddleCenter, Head);
                        if (Btn(new Rect(bx, y + 620, bw, 120), "CANCEL", 2, 40)) { net.Stop(); onlineStep = 0; }
                    }
                    else TxtS(new Rect(bx, y + 200, bw, 80), "Joining room " + net.code + dots, 44, Main, TextAnchor.MiddleCenter, Head);
                    break;
                case Net.St.Lobby:
                {
                    var pt = pth ?? th;
                    var pf = HeadOf(pt);
                    // my mate's card, in their own theme
                    var mc = new Rect(80, y - 20, VW - 160, 230);
                    Card(mc, pt.hudMe, 36);
                    Frame(mc, MainOf(pt), 4, 36);
                    string head = net.host ? net.partner + " joined!" : "You're in " + net.partner + "'s room";
                    TxtS(new Rect(mc.x + 30, mc.y + 25, mc.width - 60, 100), head, Fit(head, pf, 64, mc.width - 60), MainOf(pt), TextAnchor.MiddleCenter, pf);
                    Txt(new Rect(mc.x + 30, mc.y + 130, mc.width - 60, 60), PartnerTitle() + (pth != null ? "  ·  theme: " + pth.name : ""), 32, pt.dim, TextAnchor.MiddleCenter, Body);
                    y += 250;
                    if (net.host)
                    {
                        string lv = th.levelWord + " " + hostLevel + " · " + Level.WorldName(hostLevel);
                        Txt(new Rect(bx, y, bw, 50), "Level to play", 32, th.dim);
                        if (Btn(new Rect(bx, y + 55, bw, 120), lv, 1, 42)) { pickForRoom = true; Go(Scr.Levels); }
                        if (Btn(new Rect(bx, y + 210, bw, 150), "START", 0, 62)) StartHosted(hostLevel, false);
                        if (Btn(new Rect(bx, y + 390, bw, 110), "LEAVE ROOM", 2, 38)) { net.Stop(); onlineStep = 0; }
                    }
                    else
                    {
                        Txt(new Rect(bx, y + 10, bw, 140), "Waiting for " + net.partner + " to pick a level and start" + dots, 40, th.dim, TextAnchor.UpperCenter, Body, true);
                        Txt(new Rect(bx, y + 170, bw, 120), "You play the top paddle, but your phone shows it at the bottom. Your half of the field shows your theme.", 32, A(th.dim, 0.8f), TextAnchor.UpperCenter, Body, true);
                        if (Btn(new Rect(bx, y + 340, bw, 110), "LEAVE ROOM", 2, 38)) { net.Stop(); onlineStep = 0; }
                    }
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ settings & help
        void DrawSettings()
        {
            Dim(0.93f);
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
            "Bricks you break sometimes drop a power-up capsule, and it flies to your MATE: wide, sticky, slow, multi ball, laser paddle, fireball, bomb, shield, x2 points, aim guide, magnet (the ball bends toward your paddle and power-ups come to you), or a nasty shrink (red, with a striped rim). The ones you have show above your bar, with a bar for the time left.",
            "Lives are always 3. A shield behind your paddle can save one miss, but nothing gives extra lives.",
            "Hit the ball in turns (you, mate, you...) to build the combo: up to x5 points. Fill the meter for a super ball that smashes through bricks.",
            "Tough bricks have little lights, one for each hit they can still take (2, 3 or 4 hits); they crack as you hit them. Grey steel bricks with rivets never break, and you don't need to break them to clear a level.",
            "Every 10th level has a boss. Online, your half of the field shows your theme and your mate's half shows theirs.",
            "Seasonal events (Christmas, Chinese New Year, Valentine's, Easter, Summer, Halloween) each have 15 rewards on a points track: the event theme and 14 cosmetics.",
            "Earn gold by clearing levels and scoring points, and from awards. Spend it in STYLE on ball trails, break effects, paddles and emotes.",
        };

        void DrawHelp()
        {
            Dim(0.93f);
            HoldHeaderClick();
            float y = safeTop + 190f - scroll, bx = 90f, bw = VW - 180f;
            foreach (var l in HelpLines)
            {
                float h = Style(Body, 38, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(l), bw - 60) + 50;
                Card(new Rect(bx, y, bw, h), Panel, 26, 6f);
                Txt(new Rect(bx + 30, y + 25, bw - 60, h - 50), l, 38, Main, TextAnchor.UpperLeft, Body, true);
                y += h + 24;
            }
            scrollMax = Mathf.Max(0f, (y + scroll) - (VH - safeBot - 40f));
            Header("HOW TO PLAY", () => Go(Scr.Title));
        }

        // ------------------------------------------------------------------ in game
        void DrawToasts(float toY)
        {
            var hf = Head;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var m = toasts[i];
                if (Event.current.type == EventType.Repaint) m.t += Time.unscaledDeltaTime;
                if (m.t > m.len) { toasts.RemoveAt(i); continue; }
                float a = Mathf.Clamp01((m.len - m.t) * 3f) * Mathf.Clamp01(m.t * 8f);
                float pop = 1f + 0.12f * Mathf.Clamp01(1f - m.t * 6f);
                int size = Fit(m.text, hf, (int)(52 * pop), 940);
                float w = TextW(m.text, hf, size) + 80f;
                var r = new Rect((VW - w) * 0.5f, toY, w, 100);
                Card(r, A(th.hudMe, 0.9f * a), 50, 8f);
                Frame(r, A(Main, 0.6f * a), 3, 50);
                TxtS(r, m.text, size, A(th.textMe, a), TextAnchor.MiddleCenter, hf);
                toY += 115f;
            }
        }

        void Bar(Rect r, Theme t, bool top)
        {
            Box(r, t.hudMe, 0);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * 0.6f), gloss, ScaleMode.StretchToFill, true, 0f, new Color(1, 1, 1, 0.7f), 0f, 0f);
            var lc = t.lineW > 0f ? (top ? t.linePartner : t.lineMe) : A(t.textMe, 0.35f);
            float lw = Mathf.Max(3f, t.lineW);
            if (top)
            {
                Box(new Rect(0, r.yMax - lw, VW, lw), lc, 0);
                GUI.DrawTexture(new Rect(0, r.yMax, VW, 26), shadeTex, ScaleMode.StretchToFill, true, 0f, new Color(1, 1, 1, 0.8f), 0f, 0f);
            }
            else Box(new Rect(0, r.y, VW, lw), lc, 0);
        }

        void DrawPlay()
        {
            var t = th;
            var hf = Head;
            int partner = 1 - me;
            var pt = split && pth != null ? pth : th;
            var pf = HeadOf(pt);
            // gift labels over the field
            foreach (var l in labels)
            {
                var gp = WorldToGui(l.world);
                TxtS(new Rect(gp.x - 110, gp.y - 30, 220, 60), l.text, l.size, l.col, TextAnchor.MiddleCenter, l.font ?? Body);
            }
            // emote bubbles over the paddles
            for (int w = 0; w < 2; w++)
            {
                var b = bubbles[w];
                if (b.t <= 0f) continue;
                int pi = w == 0 ? me : partner;
                var bt = w == 0 ? t : pt;
                var wp = WorldToGui(new Vector2(sim.pad[pi].x, Sim.PadSide(pi) * Sim.PadY));
                float a = Mathf.Clamp01(b.t * 3f);
                float bw = TextW(b.text, HeadOf(bt), 40) + 60f;
                float by = w == 0 ? wp.y - 170f : wp.y + 60f;
                var br = new Rect(Mathf.Clamp(wp.x - bw * 0.5f, 20, VW - 20 - bw), by, bw, 90);
                Card(br, A(Color.white, 0.95f * a), 45, 6f);
                Txt(br, b.text, 40, A(Ink, a), TextAnchor.MiddleCenter, HeadOf(bt));
            }

            // my mate's bar (top), in their theme
            Bar(new Rect(0, 0, VW, barTop), pt, true);
            float ty = safeTop + 18f;
            var ptc = split ? MainOf(pt) : t.textPartner;
            string ps = PartnerName + " · " + sim.score[partner].ToString("N0");
            TxtS(new Rect(40, ty, 520, 80), ps, Fit(ps, pf, 44, 520), ptc, TextAnchor.MiddleLeft, pf);
            Txt(new Rect(42, ty + 70, 520, 40), PartnerTitle(), 32, A(pt.dim, 0.95f), TextAnchor.MiddleLeft, Body);
            string lvl = t.levelWord + " " + sim.level;
            float lx = mode == Mode.Solo ? 570f : 450f;
            Txt(new Rect(lx, ty, VW - 170 - lx, 90), lvl, Fit(lvl, pf, 36, VW - 180 - lx), pt.dim, TextAnchor.MiddleRight, pf);
            var pr = new Rect(VW - 150, ty + 6, 110, 90);
            Card(pr, A(pt.dim, 0.22f), 26, 4f);
            Box(new Rect(pr.x + 38, pr.y + 25, 11, 40), pt.dim, 3);
            Box(new Rect(pr.x + 61, pr.y + 25, 11, 40), pt.dim, 3);
            if (Clicked(pr)) { paused = !paused; emoteMenu = false; }
            if (mode != Mode.Solo)
            {
                var er = new Rect(VW - 280, ty + 6, 115, 90);
                Card(er, A(t.textMe, 0.9f), 26, 4f);
                Txt(er, "Hi!", 36, TextOn(t.textMe), TextAnchor.MiddleCenter, hf);
                if (Clicked(er)) emoteMenu = !emoteMenu;
            }

            // my bar (bottom)
            float by0 = VH - barBot;
            Bar(new Rect(0, by0, VW, barBot), t, false);
            float my = by0 + 22f;
            string ms = "You · " + sim.score[me].ToString("N0");
            TxtS(new Rect(40, my, 420, 80), ms, Fit(ms, hf, 44, 420), t.textMe, TextAnchor.MiddleLeft, hf);
            var mt = Cos.Find(Cos.Equipped(Cos.Title));
            Txt(new Rect(42, my + 70, 420, 40), mt != null ? mt.name : "", 32, A(t.dim, 0.95f), TextAnchor.MiddleLeft, Body);
            var mr = new Rect(470, my + 30, 190, 26);
            Box(mr, t.meterBg, 13);
            float k = sim.Meter;
            if (k > 0f)
            {
                var fr = new Rect(mr.x, mr.y, Mathf.Max(26, mr.width * k), mr.height);
                Box(fr, t.meterFill, 13);
                GUI.DrawTexture(new Rect(fr.x, fr.y, fr.width, fr.height * 0.55f), gloss, ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 13);
                if (k >= 1f) Box(new Rect(fr.x - 6, fr.y - 6, fr.width + 12, fr.height + 12), A(t.meterFill, 0.25f + 0.2f * Mathf.Sin(Time.time * 12f)), 19);
            }
            TxtS(new Rect(672, my, 110, 86), "x" + sim.Mult, 40, Lum(t.meterFill) > 0.4f && Lum(t.hudMe) < 0.5f ? t.meterFill : t.textMe, TextAnchor.MiddleLeft, hf);
            var ic = Icon(t.life);
            for (int i = 0; i < Sim.Lives; i++)
            {
                bool has = i < sim.lives;
                var lr = new Rect(VW - 92 - (Sim.Lives - 1 - i) * 60, my + 20, 50, 50);
                GUI.DrawTexture(new Rect(lr.x + 3, lr.y + 6, lr.width, lr.height), ic, ScaleMode.ScaleToFit, true, 0f, new Color(0, 0, 0, has ? 0.4f : 0.2f), 0f, 0f);
                GUI.DrawTexture(lr, ic, ScaleMode.ScaleToFit, true, 0f, has ? t.lifeCol : new Color(0.25f, 0.25f, 0.3f, 0.6f), 0f, 0f);
            }

            // (power-up chips are drawn in the field: DrawChips)
            bool waiting = true;
            foreach (var b in sim.balls) if (!b.held) { waiting = false; break; }
            if (paused || sim.over || sim.cleared || waiting) DrawToasts(VH * 0.5f + 150f);

            if (emoteMenu) EmoteMenu();
            // panels
            if (partnerGone) PanelPartnerGone();
            else if (paused) PanelPause();
            else if (sim.cleared) PanelCleared();
            else if (sim.over) PanelOver();
            else if (mode == Mode.Guest && snapPaused) PanelMsg(PartnerName + " paused the game", null);
        }

        /// <summary>Small chips over my bar for the power-ups that are on.</summary>
        void PowerChips(float y)
        {
            var p = sim.pad[me];
            var l = new List<string>();
            if (p.laserT > 0f) l.Add(mode == Mode.Guest ? "LASER" : "LASER " + Mathf.CeilToInt(p.laserT));
            if (p.shield) l.Add("SHIELD");
            if (p.aimT > 0f) l.Add("AIM");
            if (p.magnetT > 0f) l.Add("MAGNET");
            if (p.shrinkT > 0f) l.Add("SHRINK");
            if (p.wideT > 0f) l.Add("WIDE");
            if (p.sticky > 0) l.Add("STICKY " + p.sticky);
            if (sim.fireT > 0f) l.Add("FIREBALL");
            if (sim.bombs > 0) l.Add("BOMB");
            if (sim.doubleT > 0f) l.Add("x2 POINTS");
            if (sim.slowT > 0f) l.Add("SLOW");
            float x = 30f;
            foreach (var s in l)
            {
                float w = TextW(s, Body, 30) + 44f;
                var r = new Rect(x, y, w, 58);
                Card(r, A(th.hudMe, 0.9f), 26, 4f);
                Frame(r, A(th.textMe, 0.6f), 2, 26);
                Txt(r, s, 32, th.textMe, TextAnchor.MiddleCenter, Body);
                x += w + 12f;
                if (x > VW - 150f) break;
            }
        }

        void EmoteMenu()
        {
            var owned = Cos.OfKind(Cos.Emote).FindAll(c => c.Owned);
            int rows = (owned.Count + 1) / 2;
            float w = 900f, h = 120f + rows * 120f;
            var r = new Rect((VW - w) * 0.5f, barTop + 30f, w, h);
            Card(r, A(Panel, 0.97f), 36);
            Frame(r, Main, 4, 36);
            Txt(new Rect(r.x, r.y + 15, r.width, 70), "Say to " + PartnerName, 36, th.dim, TextAnchor.MiddleCenter, Body);
            for (int i = 0; i < owned.Count; i++)
            {
                var br = new Rect(r.x + 30 + (i % 2) * 430, r.y + 95 + (i / 2) * 120, 410, 100);
                if (Btn(br, owned[i].name, 1, 38)) SendEmote(owned[i]);
            }
        }

        Rect PanelRect(float h)
        {
            Box(new Rect(0, 0, VW, VH), A(Ink, 0.5f), 0);
            var r = new Rect(90, (VH - h) * 0.5f, VW - 180, h);
            Card(r, Panel, 40, 14f);
            Frame(r, Main, 5, 40);
            return r;
        }

        void PanelMsg(string text, string sub)
        {
            var r = PanelRect(260);
            TxtS(new Rect(r.x + 30, r.y + 40, r.width - 60, 100), text, Fit(text, Head, 54, r.width - 60), Main, TextAnchor.MiddleCenter, Head);
            if (sub != null) Txt(new Rect(r.x + 30, r.y + 150, r.width - 60, 60), sub, 34, th.dim);
        }

        void PanelPause()
        {
            bool guest = mode == Mode.Guest;
            var r = PanelRect(guest ? 470 : 620);
            TxtS(new Rect(r.x, r.y + 30, r.width, 110), guest ? "MENU" : "PAUSED", 72, Main, TextAnchor.MiddleCenter, Head);
            float bx = r.x + 60, bw = r.width - 120, y = r.y + 170;
            if (Btn(new Rect(bx, y, bw, 120), guest ? "BACK TO GAME" : "RESUME", 0, 46)) paused = false;
            y += 145;
            if (!guest) { if (Btn(new Rect(bx, y, bw, 120), "RESTART LEVEL", 1, 40)) Retry(); y += 145; }
            if (Btn(new Rect(bx, y, bw, 110), guest ? "LEAVE GAME" : "MENU", 2, 38)) { if (guest) LeaveGame(); else QuitToMenu(); }
        }

        void PanelCleared()
        {
            var r = PanelRect(620);
            string title = sim.level >= Level.Count ? "YOU BEAT THEM ALL!" : th.levelWord.ToUpperInvariant() + " " + sim.level + " CLEAR!";
            TxtS(new Rect(r.x + 30, r.y + 30, r.width - 60, 120), title, Fit(title, Head, 70, r.width - 60), Main, TextAnchor.MiddleCenter, Head);
            Txt(new Rect(r.x, r.y + 150, r.width, 60), "Team score " + sim.Total.ToString("N0"), 40, th.dim);
            for (int i = 0; i < 3; i++)
            {
                bool lit = i < sim.lives;
                float s = 1f + (lit ? 0.08f * Mathf.Sin(Time.time * 4f + i) : 0f);
                var sr = new Rect(r.center.x - 135 + i * 100 - 35 * (s - 1f), r.y + 205, 70 * s, 70 * s);
                GUI.DrawTexture(sr, Icon(LifeIcon.Star), ScaleMode.ScaleToFit, true, 0f, lit ? new Color(1f, 0.82f, 0.25f) : A(th.dim, 0.3f), 0f, 0f);
            }
            float bx = r.x + 60, bw = r.width - 120, y = r.y + 300;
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
            TxtS(new Rect(r.x, r.y + 30, r.width, 120), "GAME OVER", 76, Main, TextAnchor.MiddleCenter, Head);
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
            TxtS(new Rect(r.x + 30, r.y + 30, r.width - 60, 120), mode == Mode.Guest ? "Lost the host" : who + " left", 60, Main, TextAnchor.MiddleCenter, Head);
            float bx = r.x + 60, bw = r.width - 120, y = r.y + 200;
            if (mode == Mode.Host)
            {
                if (Btn(new Rect(bx, y, bw, 130), "PLAY ON WITH BUDDY", 0, 44))
                {
                    net.Stop(); mode = Mode.Solo; sim.remote1 = false; sim.pad[1].ai = true; partnerGone = false; paused = false;
                    pth = null; pcos = BuddyCos;
                }
                if (Btn(new Rect(bx, y + 160, bw, 110), "MENU", 2, 38)) { net.Stop(); onlineStep = 0; mode = Mode.Solo; partnerGone = false; screen = Scr.Title; pth = null; pcos = BuddyCos; }
            }
            else
            {
                Txt(new Rect(bx, y, bw, 120), "The connection to " + who + " was lost.", 38, th.dim, TextAnchor.MiddleCenter, Body, true);
                if (Btn(new Rect(bx, y + 170, bw, 110), "MENU", 1, 40)) { partnerGone = false; LeaveGame(); }
            }
        }
    }
}
