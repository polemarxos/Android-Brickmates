using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Brickmates
{
    /// <summary>The theme editor, the style shop (cosmetics) and the awards list.</summary>
    public partial class Game
    {
        // ------------------------------------------------------------------ theme editor
        Theme ed;                     // the theme being edited (shown live in the preview)
        int edSlot;
        bool edNew;
        string pick;                  // colour being picked (field name, or "rows:N"), null = none
        string pickLabel = "";

        static readonly string[] BrickStyles = { "Plain", "Glow", "Outline", "Stripes", "Ribbon", "Pixel", "Soft", "Dark edge" };
        static readonly string[] PaddleStyles = { "Plain", "Glow", "Pixel", "Stripes", "Face", "Outline", "Dark edge", "Candy" };
        static readonly string[] Corners = { "Square", "Slight", "Round" };
        static readonly string[] Sizes = { "Thin", "Medium", "Thick" };
        static readonly string[] Gloss = { "Flat", "Soft", "Shiny" };

        void OpenEditor(int slot, Theme t, bool isNew)
        {
            ed = t;
            ed.custom = true; ed.fest = Fest.None; ed.slot = slot;
            if (isNew) ed.name = "My theme " + (slot + 1);
            if (ed.rows == null || ed.rows.Length < 6)
            {
                var r = new Color[6];
                for (int i = 0; i < 6; i++) r[i] = ed.rows != null && ed.rows.Length > 0 ? ed.rows[i % ed.rows.Length] : Color.white;
                ed.rows = r;
            }
            edSlot = slot; edNew = isNew; pick = null;
            screen = Scr.Editor; scroll = 0f;
            Sfx.I.Play("click", 0.5f);
        }

        Color GetC(string f)
        {
            if (f.StartsWith("rows:")) return ed.rows[int.Parse(f.Substring(5))];
            return (Color)typeof(Theme).GetField(f).GetValue(ed);
        }

        void SetC(string f, Color c)
        {
            if (f.StartsWith("rows:")) ed.rows[int.Parse(f.Substring(5))] = c;
            else typeof(Theme).GetField(f).SetValue(ed, c);
            if (f == "hudMe") ed.hudPartner = c;
            if (f == "bg" && ed.bg2.a <= 0f) ed.bg2 = c;
            // colours that follow the others
            ed.dim = Color.Lerp(ed.textMe, ed.bg, 0.35f);
            ed.meterBg = Color.Lerp(ed.hudMe, ed.textMe, 0.15f);
            ed.giftBg = ed.hudMe; ed.giftText = ed.textMe; ed.giftBorder = ed.textMe;
            if (ed.lineW > 0f) { ed.lineMe = Color.Lerp(ed.hudMe, ed.textMe, 0.4f); ed.linePartner = ed.lineMe; }
        }

        static T Next<T>(T v) where T : System.Enum
        {
            var all = (T[])System.Enum.GetValues(typeof(T));
            int i = System.Array.IndexOf(all, v);
            return all[(i + 1) % all.Length];
        }

        void ApplyBrickStyle(int k)
        {
            ed.bGlow = 0f; ed.bBorderW = 0f; ed.bPat = Pat.None; ed.bFixedFill = new Color(0, 0, 0, 0);
            bool light = Lum(ed.bg) > 0.5f;
            switch (k)
            {
                case 1: ed.bGlow = 0.2f; break;
                case 2: ed.bBorderW = 0.045f; ed.bBorder = light ? new Color(0.17f, 0.23f, 0.4f) : new Color(1, 1, 1, 0.85f); break;
                case 3: ed.bPat = Pat.Diag; ed.bPatScale = 0.3f; ed.bPatCol = new Color(1, 1, 1, 0.45f); break;
                case 4: ed.bPat = Pat.Ribbon; ed.bPatCol = new Color(1f, 0.91f, 0.63f); break;
                case 5: ed.bPat = Pat.Bevel; ed.bPatScale = 0.07f; ed.bRadius = 0f; break;
                case 6: ed.bPat = Pat.Shade; ed.bPatScale = 0.07f; ed.bPatCol = Color.black; break;
                case 7: ed.bFixedFill = Color.Lerp(ed.bg, Color.black, 0.25f); ed.bFixedFill.a = 1f; ed.bBorderW = 0.05f; ed.bGlow = 0.16f; break;
            }
        }

        void ApplyPaddleStyle(int k)
        {
            ed.padGlow = 0f; ed.padBorderW = 0f; ed.padPat = Pat.None; ed.padFixedFill = new Color(0, 0, 0, 0); ed.padRadius = 1f;
            switch (k)
            {
                case 1: ed.padGlow = 0.35f; break;
                case 2: ed.padPat = Pat.Bevel; ed.padPatScale = 0.06f; ed.padRadius = 0f; break;
                case 3: ed.padPat = Pat.VStripes; ed.padPatScale = 0.32f; ed.padPatCol = Color.white; break;
                case 4: ed.padPat = Pat.Face; ed.padPatCol = new Color(0.23f, 0.18f, 0.29f); break;
                case 5: ed.padBorderW = 0.05f; ed.padBorder = Lum(ed.bg) > 0.5f ? new Color(0.17f, 0.23f, 0.4f) : Color.white; ed.padRadius = 0.12f; break;
                case 6: ed.padFixedFill = new Color(0.17f, 0.17f, 0.2f); ed.padBorderW = 0.05f; ed.padGlow = 0.25f; ed.padRadius = 0.08f; break;
                case 7: ed.padPat = Pat.Diag; ed.padPatScale = 0.36f; ed.padPatCol = Color.white; break;
            }
        }

        void ApplyDeco(Deco d)
        {
            ed.deco = d;
            switch (d)
            {
                case Deco.Grid: ed.decoCol = ed.rows[0]; ed.decoCol2 = ed.rows[3]; break;
                case Deco.Stars: ed.decoCol = Color.white; ed.decoCol2 = ed.textMe; break;
                case Deco.Ruled: ed.decoCol = new Color(0.79f, 0.84f, 0.93f); ed.decoCol2 = new Color(0.91f, 0.63f, 0.63f); break;
                case Deco.Bubbles: ed.decoCol = new Color(0.7f, 0.94f, 1f, 0.45f); break;
                case Deco.Lava: ed.decoCol = new Color(0.23f, 0.07f, 0.04f); ed.decoCol2 = new Color(1f, 0.42f, 0.12f); break;
                case Deco.Snow: ed.decoCol = new Color(1, 1, 1, 0.7f); break;
                case Deco.Grass: ed.decoCol = new Color(0.61f, 0.8f, 0.42f); ed.decoCol2 = new Color(0.71f, 0.86f, 0.54f); break;
                case Deco.Moon: ed.decoCol = new Color(0.96f, 0.91f, 0.72f); break;
                case Deco.SunSand: ed.decoCol = new Color(1f, 0.85f, 0.29f); ed.decoCol2 = new Color(0.95f, 0.84f, 0.61f); break;
                case Deco.Hearts: ed.decoCol = ed.rows[2]; break;
                case Deco.Lanterns: ed.decoCol = new Color(0.91f, 0.7f, 0.23f); ed.decoCol2 = new Color(0.88f, 0.13f, 0.12f); break;
                case Deco.Frame: ed.decoCol = Color.Lerp(ed.bg, Color.white, 0.2f); break;
            }
        }

        static int Nearest(float v, float[] opts)
        {
            int best = 0;
            for (int i = 1; i < opts.Length; i++) if (Mathf.Abs(opts[i] - v) < Mathf.Abs(opts[best] - v)) best = i;
            return best;
        }

        void DrawEditor()
        {
            if (ed == null) { screen = Scr.Themes; return; }
            float top = VH * PreviewFrac;
            Box(new Rect(0, top, VW, VH - top), A(PanelOf(ed), 0.98f), 0);
            GUI.DrawTexture(new Rect(0, top - 30, VW, 30), shadeTex, ScaleMode.StretchToFill, true, 0f, new Color(1, 1, 1, 0.6f), 0f, 0f);
            float listTop = top + 150f;
            // keep taps on the fixed bar away from the scrolled list
            Vector2? barClick = null;
            if (click.HasValue && click.Value.y < listTop) { barClick = click; click = null; }

            float y = listTop + 20f - scroll;
            float x0 = 60f, w = VW - 120f, rh = 104f;
            var hf = HeadOf(ed);
            var main = MainOf(ed);

            void Section(string s)
            {
                if (y > listTop - 80 && y < VH) TxtS(new Rect(x0, y, w, 70), s, 42, main, TextAnchor.MiddleLeft, hf);
                y += 80f;
            }

            bool RowVisible() => y + rh > listTop && y < VH - safeBot;

            void ColourRow(string label, string field)
            {
                if (RowVisible())
                {
                    var r = new Rect(x0, y, w, rh - 14);
                    Card(r, A(ed.bg, 0.9f), 24, 5f);
                    Txt(new Rect(r.x + 30, r.y, r.width - 220, r.height), label, 36, ed.dim, TextAnchor.MiddleLeft, Body);
                    var sw = new Rect(r.xMax - 180, r.y + 14, 150, r.height - 28);
                    Card(sw, GetC(field), 18, 4f);
                    Frame(sw, A(Lum(ed.bg) > 0.5f ? Ink : Color.white, 0.35f), 3, 18);
                    if (Clicked(r)) { pick = field; pickLabel = label; }
                }
                y += rh;
            }

            void CycleRow(string label, string value, System.Action next)
            {
                if (RowVisible())
                {
                    var r = new Rect(x0, y, w, rh - 14);
                    Card(r, A(ed.bg, 0.9f), 24, 5f);
                    Txt(new Rect(r.x + 30, r.y, r.width * 0.5f, r.height), label, 36, ed.dim, TextAnchor.MiddleLeft, Body);
                    var vr = new Rect(r.xMax - 420, r.y + 10, 390, r.height - 20);
                    Card(vr, A(main, 0.9f), 34, 4f);
                    Txt(vr, value + "  ›", Fit(value + "  ›", hf, 34, 360), TextOn(main), TextAnchor.MiddleCenter, hf);
                    if (Clicked(r)) next();
                }
                y += rh;
            }

            if (pick == null)
            {
                Section("Colours");
                ColourRow("Background", "bg");
                ColourRow("Background edges", "bg2");
                for (int i = 0; i < 6; i++) ColourRow("Bricks " + (i + 1), "rows:" + i);
                ColourRow("Your paddle", "padMe");
                ColourRow("Mate's paddle (with Buddy)", "padPartner");
                ColourRow("Ball", "ballCol");
                ColourRow("Ball glow / outline", "ball2");
                ColourRow("Bars", "hudMe");
                ColourRow("Text", "textMe");
                ColourRow("Second text", "textPartner");
                ColourRow("Combo meter", "meterFill");
                ColourRow("Lives", "lifeCol");
                ColourRow("Scenery", "decoCol");
                ColourRow("Scenery 2", "decoCol2");
                y += 20;
                Section("Shapes and styles");
                CycleRow("Brick shape", ed.bShape.ToString(), () => ed.bShape = Next(ed.bShape));
                int bs = Mathf.Clamp(PlayerPrefs.GetInt("ed_bs", 0), 0, BrickStyles.Length - 1);
                CycleRow("Brick style", BrickStyles[bs], () => { bs = (bs + 1) % BrickStyles.Length; PlayerPrefs.SetInt("ed_bs", bs); ApplyBrickStyle(bs); });
                float[] cr = { 0f, 0.08f, 0.2f };
                int ci = Nearest(ed.bRadius, cr);
                CycleRow("Corners", Corners[ci], () => ed.bRadius = cr[(ci + 1) % 3]);
                int ps = Mathf.Clamp(PlayerPrefs.GetInt("ed_ps", 0), 0, PaddleStyles.Length - 1);
                CycleRow("Paddle style", PaddleStyles[ps], () => { ps = (ps + 1) % PaddleStyles.Length; PlayerPrefs.SetInt("ed_ps", ps); ApplyPaddleStyle(ps); });
                float[] sz = { 0.11f, 0.14f, 0.17f };
                int si = Nearest(ed.padH, sz);
                CycleRow("Paddle size", Sizes[si], () => ed.padH = sz[(si + 1) % 3]);
                CycleRow("Ball", ed.ball.ToString(), () => ed.ball = Next(ed.ball));
                CycleRow("Scenery", ed.deco.ToString(), () => ApplyDeco(Next(ed.deco)));
                int fi = Mathf.Max(0, System.Array.IndexOf(FontNames, ed.font));
                CycleRow("Font", FontNames[fi], () => ed.font = FontNames[(fi + 1) % FontNames.Length]);
                CycleRow("Lives icon", ed.life.ToString(), () => ed.life = Next(ed.life));
                float[] gl = { 0f, 0.55f, 1f };
                int gi = Nearest(ed.shade, gl);
                CycleRow("Shine", Gloss[gi], () => ed.shade = gl[(gi + 1) % 3]);
                y += 40;
                if (!edNew)
                {
                    if (RowVisible() && Btn(new Rect(x0, y, w, 110), "DELETE THEME", 2, 38))
                    {
                        Theme.DeleteCustom(edSlot);
                        ed = null; screen = Scr.Themes; scroll = 0f;
                        return;
                    }
                    y += 140;
                }
                scrollMax = Mathf.Max(0f, (y + scroll) - (VH - safeBot - 40f));
            }

            // fixed bar: name, cancel, save
            if (barClick.HasValue) click = barClick;
            var bar = new Rect(0, top, VW, 150);
            Box(bar, PanelOf(ed), 0);
            var nr = new Rect(40, top + 25, 500, 100);
            Card(nr, A(ed.bg, 0.95f), 30, 5f);
            Txt(new Rect(nr.x + 25, nr.y, nr.width - 50, nr.height), ed.name, Fit(ed.name, hf, 40, nr.width - 50), main, TextAnchor.MiddleLeft, hf);
            if (Clicked(nr))
            {
                kbFor = 1;
                TouchScreenKeyboard.hideInput = false;
                if (TouchScreenKeyboard.isSupported) kb = TouchScreenKeyboard.Open(ed.name, TouchScreenKeyboardType.Default, false, false, false, false, "Theme name", 18);
            }
            if (Btn(new Rect(560, top + 25, 220, 100), "CANCEL", 2, 34)) { ed = null; pick = null; screen = Scr.Themes; scroll = 0f; return; }
            if (Btn(new Rect(800, top + 25, 240, 100), "SAVE", 0, 40))
            {
                Theme.SaveCustom(edSlot, ed);
                Save.Theme = Theme.All.Length + edSlot;
                Save.Flush();
                Award(Achievements.Add("themes"));
                Note(ed.name + " saved and in use.");
                ed = null; pick = null; screen = Scr.Themes; scroll = 0f;
                return;
            }

            if (pick != null) Picker(top + 150f);
        }

        static Color[] palette;

        static Color[] Palette()
        {
            if (palette != null) return palette;
            float[] hues = { 0f, 28f, 50f, 120f, 165f, 195f, 225f, 270f, 320f };
            float[,] sv = { { 0.3f, 1f }, { 0.6f, 1f }, { 0.85f, 0.95f }, { 0.9f, 0.65f }, { 0.75f, 0.35f } };
            var l = new List<Color>();
            for (int r = 0; r < 5; r++)
                foreach (var h in hues) l.Add(Color.HSVToRGB(h / 360f, sv[r, 0], sv[r, 1]));
            for (int i = 0; i < 9; i++) { float v = 1f - i / 8f; l.Add(new Color(v, v, v)); }
            palette = l.ToArray();
            return palette;
        }

        void Picker(float y)
        {
            var r = new Rect(30, y + 10, VW - 60, VH - y - safeBot - 30);
            Card(r, A(PanelOf(ed), 0.99f), 34, 10f);
            Frame(r, MainOf(ed), 4, 34);
            TxtS(new Rect(r.x + 30, r.y + 15, r.width - 300, 80), pickLabel, 40, MainOf(ed), TextAnchor.MiddleLeft, HeadOf(ed));
            if (Btn(new Rect(r.xMax - 250, r.y + 15, 220, 90), "DONE", 1, 34)) { pick = null; return; }
            var pal = Palette();
            float cs = Mathf.Min((r.width - 60f) / 9f, (r.height - 140f) / 6f);
            float gx = r.x + (r.width - cs * 9f) * 0.5f, gy = r.y + 120f;
            var cur = GetC(pick);
            for (int i = 0; i < pal.Length; i++)
            {
                var cr = new Rect(gx + (i % 9) * cs + 6, gy + (i / 9) * cs + 6, cs - 12, cs - 12);
                Card(cr, pal[i], 20, 4f);
                bool sel = Mathf.Abs(pal[i].r - cur.r) + Mathf.Abs(pal[i].g - cur.g) + Mathf.Abs(pal[i].b - cur.b) < 0.02f;
                if (sel) Frame(new Rect(cr.x - 6, cr.y - 6, cr.width + 12, cr.height + 12), MainOf(ed), 6, 26);
                if (Clicked(cr)) { var c = pal[i]; c.a = cur.a > 0f ? cur.a : 1f; SetC(pick, c); }
            }
        }

        // ------------------------------------------------------------------ style shop
        int shopKind;
        void DrawStyle()
        {
            float top = VH * PreviewFrac;
            // what is being tried on, over the preview
            var pv = Cos.Preview != null ? Cos.Find(Cos.Preview) : null;
            if (pv != null)
            {
                string lab = "Trying on: " + pv.name;
                int ls = Fit(lab, Body, 36, VW - 160);
                float lw = TextW(lab, Body, ls) + 60f;
                var lr = new Rect((VW - lw) * 0.5f, top - 92f, lw, 64f);
                Card(lr, A(Panel, 0.92f), 32, 6f);
                Txt(lr, lab, ls, Main, TextAnchor.MiddleCenter, Body);
                if (pv.kind == Cos.Title || pv.kind == Cos.Emote)
                {
                    string big = pv.kind == Cos.Title ? pv.name : pv.name;
                    int bs = Fit(big, Head, 64, VW - 200);
                    float bw = TextW(big, Head, bs) + 90f;
                    var br = new Rect((VW - bw) * 0.5f, top * 0.5f - 60f, bw, 120f);
                    Card(br, A(th.hudMe, 0.95f), 60, 10f);
                    Frame(br, Main, 4, 60);
                    TxtS(br, big, bs, th.textMe, TextAnchor.MiddleCenter, Head);
                }
            }
            Box(new Rect(0, top, VW, VH - top), A(Panel, 0.98f), 0);
            GUI.DrawTexture(new Rect(0, top - 30, VW, 30), shadeTex, ScaleMode.StretchToFill, true, 0f, new Color(1, 1, 1, 0.6f), 0f, 0f);
            if (Btn(new Rect(40, safeTop + 30, 200, 100), "BACK", 2, 38)) { Go(Scr.Title); return; }
            GoldChip(VW - 40f, safeTop + 36f);

            // tabs
            float tw = (VW - 80f) / Cos.Kinds;
            for (int k = 0; k < Cos.Kinds; k++)
            {
                var r = new Rect(40 + k * tw + 4, top + 22, tw - 8, 90);
                bool on = k == shopKind;
                Card(r, on ? Main : A(Panel, 0.8f), 30, on ? 6f : 0f);
                if (!on) Frame(r, A(Main, 0.5f), 3, 30);
                Txt(r, Cos.KindNames[k], Fit(Cos.KindNames[k], Body, 34, tw - 20), on ? TextOn(Main) : Main, TextAnchor.MiddleCenter, Body);
                if (Clicked(r)) { shopKind = k; scroll = 0f; Cos.Preview = null; }
            }

            var items = Cos.OfKind(shopKind);
            float listTop = top + 130f;
            ClipBegin(listTop);
            float y = 10f - scroll;
            float cw = 470f, chh = 170f, gap = 20f, x0 = (VW - 2 * cw - gap) * 0.5f;
            string equipped = shopKind < Cos.Emote ? Cos.Equipped(shopKind) : null;
            bool lightPanel = Lum(Panel) > 0.5f;
            var strong = lightPanel ? Ink : Color.white;
            for (int i = 0; i < items.Count; i++)
            {
                var c = items[i];
                var r = new Rect(x0 + (i % 2) * (cw + gap), y + (i / 2) * (chh + gap), cw, chh);
                if (r.yMax < 0f || r.y > VH - listTop) continue;
                bool own = c.Owned, eq = c.id == equipped, trying = c.id == Cos.Preview;
                Card(r, eq ? A(Main, 0.95f) : Panel, 30, 8f);
                Frame(r, trying ? th.textPartner : A(Main, own ? 0.75f : 0.45f), trying ? 7f : eq ? 0f : 3f, 30);
                if (c.fest != Fest.None && !own)
                {
                    // seasonal items: a small badge in the event's colour
                    var et = Theme.All[Theme.IndexOf(c.fest)];
                    Box(new Rect(r.x + 10, r.y + 14, 12, r.height - 28), et.textMe, 6);
                }
                var tc = eq ? TextOn(Main) : own ? Main : A(strong, 0.92f);
                Txt(new Rect(r.x + 30, r.y + 18, r.width - 110, 70), c.name, Fit(c.name, Body, 42, r.width - 110), tc, TextAnchor.MiddleLeft, Body);
                bool canBuy = !own && c.price > 0;
                string st = eq ? "EQUIPPED"
                    : own ? (shopKind == Cos.Emote ? "Yours · use it with Hi! online" : "Tap to use")
                    : trying ? (canBuy ? (Save.Gold >= c.price ? "Tap again to buy · " + c.price.ToString("N0") : "Need " + (c.price - Save.Gold).ToString("N0") + " more gold") : c.HowToGet())
                    : c.HowToGet();
                var sc = eq ? TextOn(Main) : trying ? th.textPartner : A(strong, 0.78f);
                Txt(new Rect(r.x + 30, r.y + 95, r.width - 60, 54), st, Fit(st, Body, 34, r.width - 60), sc, TextAnchor.MiddleLeft, Body);
                if (canBuy)
                    GUI.DrawTexture(new Rect(r.xMax - 70, r.y + 24, 44, 44), Icon(LifeIcon.Coin), ScaleMode.ScaleToFit, true, 0f, new Color(1f, 0.8f, 0.25f), 0f, 0f);
                if (Clicked(r))
                {
                    if (own) { Cos.Preview = null; if (shopKind < Cos.Emote) { Cos.Equip(c); Save.Flush(); } }
                    else if (!trying) { Cos.Preview = c.id; Sfx.I.Play("click", 0.5f); }
                    else if (canBuy)
                    {
                        if (Save.Gold < c.price) Note("You need " + (c.price - Save.Gold).ToString("N0") + " more gold.");
                        else
                        {
                            Save.Gold -= c.price; Save.Own(c.id); Cos.Equip(c); Save.Flush();
                            Cos.Preview = null;
                            Sfx.I.Play("clear");
                            Award(Achievements.Add("bought"));
                        }
                    }
                    else Note(c.name + ": " + c.HowToGet());
                }
            }
            y += ((items.Count + 1) / 2) * (chh + gap);
            ClipEnd();
            scrollMax = Mathf.Max(0f, (y + scroll) - (VH - listTop - safeBot - 40f));
        }

        // ------------------------------------------------------------------ awards
        void DrawAwards()
        {
            Dim(0.93f);
            HoldHeaderClick();
            float y = safeTop + 190f - scroll, bx = 60f, bw = VW - 120f;
            Txt(new Rect(bx, y, bw, 60), Achievements.DoneCount() + " of " + Achievements.All.Length + " done · gold for every award", 32, th.dim);
            y += 80;
            foreach (var a in Achievements.All)
            {
                bool done = Achievements.Done(a.id);
                var r = new Rect(bx, y, bw, 175);
                if (r.yMax > 0 && r.y < VH)
                {
                    Card(r, done ? A(Main, 0.92f) : Panel, 28, 6f);
                    var tc = done ? TextOn(Main) : Main;
                    TxtS(new Rect(r.x + 30, r.y + 16, r.width - 260, 64), a.name, Fit(a.name, Head, 42, r.width - 260), tc, TextAnchor.MiddleLeft, Head);
                    Txt(new Rect(r.x + 30, r.y + 80, r.width - 260, 44), a.text, 32, done ? A(tc, 0.85f) : th.dim, TextAnchor.MiddleLeft, Body);
                    string reward = "+" + a.gold.ToString("N0") + " gold";
                    foreach (var c in Cos.All) if (c.ach == a.id) { reward += " · " + c.name; break; }
                    Txt(new Rect(r.xMax - 330, r.y + 16, 300, 64), reward, Fit(reward, Body, 32, 300), done ? tc : th.textPartner, TextAnchor.MiddleRight, Body);
                    long have = System.Math.Min(Achievements.Stat(a.stat), a.need);
                    var bar = new Rect(r.x + 30, r.y + 135, r.width - 60, 18);
                    Box(bar, done ? A(TextOn(Main), 0.25f) : th.meterBg, 9);
                    float k = a.need > 0 ? have / (float)a.need : 1f;
                    if (k > 0f) Box(new Rect(bar.x, bar.y, Mathf.Max(18, bar.width * k), bar.height), done ? TextOn(Main) : th.meterFill, 9);
                }
                y += 195;
            }
            scrollMax = Mathf.Max(0f, (y + scroll) - (VH - safeBot - 40f));
            Header("AWARDS", () => Go(Scr.Title));
        }

        // ------------------------------------------------------------------ seasonal reward tracks
        Fest trackFest = Fest.Christmas;

        void OpenTrack(Fest f)
        {
            trackFest = f == Fest.None ? Fest.Christmas : f;
            Go(Scr.Event);
        }

        void DrawTrack()
        {
            var f = trackFest;
            var et = Theme.All[Theme.IndexOf(f)];
            var ef = HeadOf(et);
            Box(new Rect(0, 0, VW, VH), A(et.bg, 0.95f), 0);
            HoldHeaderClick();
            float y = safeTop + 175f;
            // one tab per event
            var fs = new[] { Fest.Christmas, Fest.LunarNewYear, Fest.Valentine, Fest.Easter, Fest.Summer, Fest.Halloween };
            string[] shortN = { "Xmas", "New Year", "Valentine", "Easter", "Summer", "Halloween" };
            float tw = (VW - 60f) / fs.Length;
            for (int k = 0; k < fs.Length; k++)
            {
                var r = new Rect(30 + k * tw + 3, y, tw - 6, 80);
                var tt = Theme.All[Theme.IndexOf(fs[k])];
                bool on = fs[k] == f;
                Card(r, on ? tt.textMe : A(tt.hudMe, 0.9f), 26, on ? 5f : 0f);
                Txt(r, shortN[k], Fit(shortN[k], Body, 32, tw - 14), on ? TextOn(tt.textMe) : tt.dim, TextAnchor.MiddleCenter, Body);
                if (Clicked(r)) { trackFest = fs[k]; scroll = 0f; }
            }
            y += 105f;
            bool live = Festival.Current == f;
            int pts = live ? Festival.Points(f) : 0;
            string head = Festival.Name(f) + (live ? " · on now" : " · " + Festival.Dates(f));
            TxtS(new Rect(40, y, VW - 80, 70), head, Fit(head, ef, 48, VW - 80), MainOf(et), TextAnchor.MiddleCenter, ef);
            Txt(new Rect(40, y + 70, VW - 80, 50), live ? pts.ToString("N0") + " event points · " + Festival.StepsOwned(f) + " / 15 rewards" : Festival.StepsOwned(f) + " / 15 rewards earned · score points while it's on", 32, et.dim);
            y += 140f;
            float listTop = y;
            ClipBegin(listTop);
            y = 10f - scroll;
            for (int i = 0; i < Festival.Track.Length; i++)
            {
                var r = new Rect(50, y, VW - 100, 140);
                bool got = Festival.StepOwned(f, i);
                if (r.yMax > 0f && r.y < VH - listTop)
                {
                    bool themeStep = i == Festival.ThemeStep;
                    Card(r, got ? A(et.textMe, 0.95f) : A(et.hudMe, 0.95f), 28, 6f);
                    if (themeStep) Frame(r, et.meterFill, 6, 28);
                    var tc = got ? TextOn(et.textMe) : MainOf(et);
                    var nr = new Rect(r.x + 20, r.y + 25, 90, 90);
                    Card(nr, got ? A(TextOn(et.textMe), 0.2f) : et.meterBg, 45, 0f);
                    Txt(nr, (i + 1).ToString(), 40, tc, TextAnchor.MiddleCenter, Body);
                    string name; string kind;
                    if (themeStep) { name = et.name + " theme"; kind = "Theme"; }
                    else { var c = Cos.AtTier(f, i); name = c != null ? c.name : "?"; kind = c != null ? Cos.KindNames[c.kind].TrimEnd('s') : ""; }
                    TxtS(new Rect(r.x + 135, r.y + 14, r.width - 420, 70), name, Fit(name, ef, 42, r.width - 420), tc, TextAnchor.MiddleLeft, ef);
                    Txt(new Rect(r.x + 135, r.y + 80, r.width - 420, 44), kind, 32, got ? A(tc, 0.8f) : et.dim, TextAnchor.MiddleLeft, Body);
                    string right = got ? "EARNED" : Festival.Track[i].ToString("N0") + " pts";
                    Txt(new Rect(r.xMax - 300, r.y + 6, 270, r.height * 0.55f), right, 36, tc, TextAnchor.MiddleRight, Body);
                    if (!got && live)
                    {
                        float k = Mathf.Clamp01(pts / (float)Festival.Track[i]);
                        var bar = new Rect(r.xMax - 300, r.y + 90, 270, 18);
                        Box(bar, A(Color.Lerp(et.meterBg, et.textMe, 0.25f), 1f), 9);
                        if (k > 0f) Box(new Rect(bar.x, bar.y, Mathf.Max(16, bar.width * k), bar.height), et.meterFill, 8);
                    }
                }
                y += 160f;
            }
            ClipEnd();
            scrollMax = Mathf.Max(0f, (y + scroll) - (VH - listTop - safeBot - 40f));
            Header("EVENT REWARDS", () => Go(Scr.Title));
        }
    }
}
