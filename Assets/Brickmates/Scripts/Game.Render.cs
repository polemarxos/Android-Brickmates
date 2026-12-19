using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    /// <summary>
    /// Draws the playfield: background and scenery per theme, the frame, bricks with light and shadow,
    /// paddles (with skins), balls (with trails), gifts and effects. Online, each half of the field is
    /// drawn in the theme of the player whose half it is.
    /// </summary>
    public partial class Game
    {
        struct Label { public Vector2 world; public string text; public Color col; public int size; public Font font; }
        readonly List<Label> labels = new List<Label>();
        static readonly Color SteelCol = new Color(0.58f, 0.6f, 0.67f);
        static readonly Color Black = new Color(0, 0, 0, 1);
        readonly List<Brick> brickOrder = new List<Brick>();
        static readonly System.Comparison<Brick> ByYDesc = (a, b) => b.y.CompareTo(a.y);

        Theme pth;                                  // my mate's theme (online), else mine
        string[] pcos = BuddyCos;                   // my mate's trail, effect, skin, title
        static readonly string[] BuddyCos = { "tr_comet", "fx_squares", "sk_theme", "ti_rookie" };
        bool split, shotSplit;
        int viewerNow;

        // view space: x to the right and y up as the viewer sees it (the joined phone sees the field upside down)
        bool flipView;
        Vector2 V(float x, float y) => flipView ? new Vector2(-x, -y) : new Vector2(x, y);
        float Up => flipView ? 180f : 0f;           // rotation that keeps "up" up for this viewer

        static Color A(Color c, float a, bool _) { c.a = a; return c; }
        static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        static float L(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        static Color Bg2(Theme t) => t.bg2.a > 0f ? t.bg2 : (L(t.bg) > 0.5f ? Mul(t.bg, 0.9f) : Color.Lerp(t.bg, Color.white, 0.08f));

        /// <summary>The theme that owns world height y (my half or my mate's).</summary>
        Theme ThemeAt(float y, int col = 0)
        {
            if (!split) return th;
            float mine = viewerNow == 0 ? -1f : 1f;
            float s = y * mine;
            if (Mathf.Abs(s) < 0.01f) return col < Level.Cols / 2 ? th : pth;
            return s > 0f ? th : pth;
        }

        void RenderWorld(Sim s, int viewer)
        {
            labels.Clear();
            viewerNow = viewer;
            flipView = screen == Scr.Play && viewer == 1;
            split = (screen == Scr.Play && mode != Mode.Solo && pth != null) || shotSplit;
            var pt = split ? pth : th;
            float fv = FieldHalfView;
            float hvh = cam.orthographicSize + 1f;
            float hvw = cam.orthographicSize * cam.aspect + 0.6f;
            float time = Time.time;

            // ---- background: gradients from the centre to both ends, then scenery
            if (!split)
            {
                Background(th, hvw, hvh, 0f);
                Scenery(th, false, -hvh, hvh, fv, hvw, time, true);
            }
            else
            {
                // my half at the bottom of my screen, my mate's at the top, each with its own scenery
                Background(th, hvw, hvh, -1f);
                Background(pt, hvw, hvh, 1f);
                Scenery(th, false, -hvh, 0f, fv, hvw, time, false);
                Scenery(pt, true, -hvh, 0f, fv, hvw, time, false);
            }

            // ---- frame: rails, centre line or seam, vignette
            Frame(fv, hvw, hvh, time);

            // bricks: shadows first, then the bricks (far rows first, so nearer bricks cover the sides of farther ones)
            brickOrder.Clear(); brickOrder.AddRange(s.bricks); brickOrder.Sort(ByYDesc);
            int nb = brickOrder.Count;
            for (int pass = 0; pass < 2; pass++)
                for (int j = 0; j < nb; j++)
                {
                    var b = brickOrder[flipView ? nb - 1 - j : j];
                    if (!b.Alive) continue;
                    float z = DropZ(b, viewer, out float fa);
                    if (fa <= 0f) continue;
                    DrawBrick(ThemeAt(b.y, b.col), b, time, pass == 0, z, fa);
                }

            // boss
            if (s.boss && s.bossHp > 0) DrawBoss(s, time);

            // gifts: power-up capsules
            foreach (var g in s.gifts)
            {
                float bob = Mathf.Sin(time * 6f + g.p.x) * 0.03f;
                GiftCoin(g.type, g.p + new Vector2(0f, bob), 0.33f, 1f, 1f, true);
            }

            // paddles
            for (int i = 0; i < 2; i++)
            {
                bool mine = i == viewer;
                var t = mine ? th : (split ? pt : th);
                string skin = mine ? Cos.Look(Cos.Skin) : (split ? Pc(2) : (screen == Scr.Play ? "sk_theme" : "sk_theme"));
                DrawPaddle(t, s.pad[i], i, mine || split, skin, time);
            }

            PowerUps(s, viewer, time);

            // particles
            DrawParticles();

            // balls with their trails
            UpdateTrails(s);
            foreach (var b in s.balls)
            {
                var t = ThemeAt(b.p.y);
                string trail = b.owner < 0 ? "tr_none" : b.owner == viewer ? Cos.Look(Cos.Trail) : (mode == Mode.Solo && screen == Scr.Play ? BuddyCos[0] : split ? Pc(0) : "tr_none");
                if (screen != Scr.Play) trail = Cos.Look(Cos.Trail);
                if (s.fireT > 0f) trail = "tr_flames";
                DrawTrail(b, trail, t, time);
                if (s.fireT > 0f) draw.Soft(b.p, Vector2.one * (0.8f + 0.1f * Mathf.Sin(time * 25f)), new Color(1f, 0.45f, 0.1f, 0.75f));
                if (b.super > 0f)
                {
                    float pulse = 1f + 0.15f * Mathf.Sin(time * 18f);
                    draw.Soft(b.p, Vector2.one * 0.75f * pulse, A(t.meterFill, 0.7f, true));
                }
                draw.Shape(b.p + V(0.16f, -0.28f), new Vector2(0.21f, 0.17f), A(Black, L(t.bg) > 0.5f ? 0.2f : 0.38f, true), Draw.SEllipse, 0f, 0f, 0.1f);
                DrawBall(t, b.p, time, viewer, b.owner < 0 ? (b.held ? b.holder : -1) : b.owner);
                if (s.bombs > 0 && !b.held)
                {
                    draw.Shape(b.p, Vector2.one * 0.26f, new Color(0, 0, 0, 0), Draw.SRect, 0.26f, 0.05f, 0f, Pat.None, 0.3f, new Color(0.15f, 0.12f, 0.12f));
                    var sp = b.p + V(0.12f, 0.2f);
                    draw.Soft(sp, Vector2.one * (0.18f + 0.06f * Mathf.Sin(time * 40f)), new Color(1f, 0.8f, 0.3f, 0.9f));
                }
                // aim hint while you hold the ball
                if (b.held && screen == Scr.Play && b.holder == viewer)
                {
                    float dir = -Sim.PadSide(b.holder);
                    for (int d = 1; d <= 6; d++)
                        draw.Circle(b.p + new Vector2(0f, dir * d * 0.42f), 0.055f - d * 0.004f, A(t.textMe, 0.65f - d * 0.09f, true));
                }
            }

            if (screen == Scr.Play)
            {
                DrawClearWave(hvw, fv);
                if (lossT > 0f) draw.Soft(new Vector2(0f, lossSide * (fv + 0.5f)), new Vector2(hvw * 1.5f, 3.2f), new Color(1f, 0.12f, 0.12f, 0.6f * lossT / 0.7f));
                DrawChips();
                DrawFlyers();
            }
        }

        /// <summary>Shields, laser cannons and shots, aim guide, magnet.</summary>
        void PowerUps(Sim s, int viewer, float time)
        {
            for (int i = 0; i < 2; i++)
            {
                var p = s.pad[i];
                float sd = Sim.PadSide(i);
                var t = ThemeAt(sd);
                var c = Color.Lerp(t.textMe, Color.white, 0.3f);
                if (p.shield)
                {
                    float a = 0.65f + 0.25f * Mathf.Sin(time * 6f);
                    var sy = new Vector2(0f, sd * Sim.ShieldY);
                    draw.Soft(sy, new Vector2(Sim.HalfW * 1.1f, 0.35f), A(c, 0.35f * a, true));
                    draw.Shape(sy, new Vector2(Sim.HalfW, 0.035f), A(c, a, true), Draw.SRect, 0.035f, 0f, 0.3f);
                }
                if (p.laserT > 0f)
                {
                    float py = sd * (Sim.PadY - Sim.PadThick - 0.1f);
                    for (int e = -1; e <= 1; e += 2)
                        draw.Shape(new Vector2(p.x + e * p.Half * 0.8f, py), new Vector2(0.06f, 0.14f), new Color(0.85f, 0.88f, 0.95f), Draw.SRect, 0.04f, 0.02f, 0.15f, Pat.None, 0.3f, A(c, 1f, true), Up, 1f);
                }
                if (p.magnetT > 0f)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float ph = Mathf.Repeat(time * 1.5f + k / 3f, 1f);
                        float r = 0.3f + ph * 1.2f;
                        draw.Shape(new Vector2(p.x, sd * (Sim.PadY - 0.2f)), new Vector2(r, r * 0.5f), new Color(0, 0, 0, 0), Draw.SEllipse, 0f, 0.045f, 0.06f, Pat.None, 0.3f, A(GiftCol[Gift.Magnet], 0.9f * (1f - ph), true));
                    }
                    // the pull: dots running from the ball to the paddle, and a glow on the ball
                    var mc = GiftCol[Gift.Magnet];
                    foreach (var b in s.balls)
                    {
                        if (b.held || Mathf.Sign(b.v.y) != Mathf.Sign(sd) || b.p.y * sd < 0.3f) continue;
                        var a1 = new Vector2(p.x, sd * (Sim.PadY - Sim.PadThick));
                        for (int d = 0; d < 9; d++)
                        {
                            float u = (d + Mathf.Repeat(time * 3f, 1f)) / 9f;
                            var dc = Color.Lerp(mc, Color.white, 0.35f);
                            draw.Soft(Vector2.Lerp(b.p, a1, u), Vector2.one * 0.16f, A(mc, 0.35f * (1f - u * 0.6f), true));
                            draw.Circle(Vector2.Lerp(b.p, a1, u), 0.065f, A(dc, 0.5f + 0.45f * (1f - u), true));
                        }
                        draw.Soft(b.p, Vector2.one * 0.7f, A(mc, 0.75f, true));
                    }
                }
                // aim guide: only for your own paddle, on your own screen
                if (p.aimT > 0f && i == viewer)
                    foreach (var b in s.balls)
                    {
                        if (b.held || Mathf.Sign(b.v.y) != Mathf.Sign(sd) || b.v.sqrMagnitude < 0.01f) continue;
                        var q = b.p; var v = b.v.normalized;
                        float face = sd * (Sim.PadY - Sim.PadThick - Sim.BallR);
                        float w = Sim.HalfW - Sim.BallR, step = 0.35f;
                        for (int n = 0; n < 90; n++)
                        {
                            q += v * step;
                            if (q.x < -w) { q.x = -2f * w - q.x; v.x = -v.x; }
                            if (q.x > w) { q.x = 2f * w - q.x; v.x = -v.x; }
                            if ((sd < 0 && q.y <= face) || (sd > 0 && q.y >= face)) break;
                            if (n % 2 == 0) draw.Circle(q, 0.045f, A(c, 0.55f, true));
                        }
                        draw.Shape(new Vector2(q.x, face), Vector2.one * 0.22f, new Color(0, 0, 0, 0), Draw.SRect, 0.22f, 0.04f, 0.2f, Pat.None, 0.3f, A(c, 0.9f, true));
                    }
            }
            foreach (var sh in s.shots)
            {
                var t = ThemeAt(Sim.PadSide(sh.owner));
                var c = Color.Lerp(t.textMe, Color.white, 0.5f);
                draw.Soft(sh.p, new Vector2(0.18f, 0.4f), A(c, 0.5f, true));
                draw.Shape(sh.p, new Vector2(0.035f, 0.2f), Color.white, Draw.SRect, 0.035f, 0f, 0.15f);
            }
        }

        string Pc(int k) => pcos != null && k < pcos.Length ? pcos[k] : k < BuddyCos.Length ? BuddyCos[k] : "bl_theme";

        // ------------------------------------------------------------------ background
        /// <summary>Gradient from the centre (bg) to the far end (bg2). side: 0 both ends, -1 my end only, 1 the other end.</summary>
        void Background(Theme t, float hvw, float hvh, float side)
        {
            var c = t.bg; var e = Bg2(t);
            if (side <= 0f) draw.Grad(V(0f, -hvh * 0.5f), new Vector2(hvw * 1.2f, hvh * 0.5f + 0.02f), flipView ? e : c, flipView ? c : e);
            if (side >= 0f) draw.Grad(V(0f, hvh * 0.5f), new Vector2(hvw * 1.2f, hvh * 0.5f + 0.02f), flipView ? c : e, flipView ? e : c);
        }

        void Frame(float fv, float hvw, float hvh, float time)
        {
            float x = Sim.HalfW + 0.09f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                // rails along both sides, each half in its own theme
                for (int h = -1; h <= 1; h += 2)
                {
                    var t = ThemeAt(h * 1f);
                    var rc = A(Color.Lerp(t.dim, t.textMe, 0.35f), 0.55f, true);
                    var mid = new Vector2(sd * x, h * (fv + 1f) * 0.5f);
                    draw.Soft(mid, new Vector2(0.35f, (fv + 1f) * 0.55f), A(rc, 0.18f, true));
                    draw.Shape(mid, new Vector2(0.045f, (fv + 1f) * 0.5f), rc, Draw.SRect, 0.04f, 0f, 0.12f);
                }
            }
            if (split)
            {
                // glowing seam where the two themes meet
                float k = 0.5f + 0.5f * Mathf.Sin(time * 2.2f);
                var c = Color.Lerp(th.textMe, pth.textMe, k);
                draw.Soft(Vector2.zero, new Vector2(hvw * 1.1f, 0.5f), A(c, 0.35f, true));
                draw.Shape(Vector2.zero, new Vector2(hvw, 0.03f), A(c, 0.95f, true), Draw.SRect, 0.03f, 0f, 0.35f);
                for (int i = 0; i < 6; i++)
                {
                    float px = Mathf.Repeat(time * 1.6f + i * 1.7f, hvw * 2f) - hvw;
                    draw.Soft(new Vector2(px, 0f), new Vector2(0.35f, 0.12f), A(Color.white, 0.6f, true));
                }
            }
            else
            {
                // faint dashed centre line, like a table tennis net
                var lc = A(th.dim, L(th.bg) > 0.5f ? 0.16f : 0.12f, true);
                for (float px = -Sim.HalfW + 0.25f; px < Sim.HalfW; px += 0.6f)
                    draw.Rect(new Vector2(px, 0f), new Vector2(0.15f, 0.018f), lc, 0.018f);
            }
            // vignette: darker corners pull the eye to the middle
            float va = L(th.bg) > 0.5f ? 0.1f : 0.32f;
            foreach (var cy in new[] { -1f, 1f })
                foreach (var cx in new[] { -1f, 1f })
                    draw.Soft(new Vector2(cx * hvw, cy * hvh), new Vector2(hvw * 1.1f, hvh * 0.55f), A(Black, va, true));
        }

        // ------------------------------------------------------------------ scenery per theme
        /// <summary>
        /// Draws a theme's scenery in its owner's frame (other = my mate's frame, upside down for me),
        /// keeping only what lies between yMin and yMax in that frame. both = scenery at both ends.
        /// </summary>
        void Scenery(Theme t, bool other, float yMin, float yMax, float fv, float hvw, float time, bool both)
        {
            bool keep = flipView;
            if (other) flipView = !flipView;
            float[] ends = both ? new[] { -1f, 1f } : new[] { -1f };
            float far = fv + 1.5f;
            switch (t.deco)
            {
                case Deco.Grid:
                    foreach (float e in ends)
                    {
                        float hz = e * 3.3f;
                        draw.Soft(V(0f, hz), new Vector2(hvw * 1.3f, 1.3f), A(t.decoCol, 0.3f, true));
                        draw.Rect(V(0f, hz), new Vector2(hvw, 0.025f), A(t.decoCol, 0.75f, true), 0.02f);
                        for (int i = -9; i <= 9; i++)
                        {
                            var a = V(i * 0.28f, hz); var b = V(i * 2.1f, e * far);
                            draw.Line(a, b, 0.03f, A(t.decoCol, 0.22f, true));
                        }
                        float sc = Mathf.Repeat(time * 0.35f, 1f);
                        for (int i = 0; i < 9; i++)
                        {
                            float k = (i + sc) / 9f, d = k * k * (far - 3.3f);
                            draw.Rect(V(0f, hz + e * d), new Vector2(hvw * 1.2f, 0.012f + k * 0.02f), A(t.decoCol2, 0.12f + k * 0.28f, true));
                        }
                    }
                    break;

                case Deco.Bokeh:
                    for (int i = 0; i < 16; i++)
                    {
                        float x = Mathf.Sin(i * 12.99f) * hvw, r = 0.5f + (i % 4) * 0.28f;
                        float y = Mathf.Repeat(i * 2.37f + time * 0.12f * (1 + i % 3), 2f * far) - far;
                        if (y < yMin || y > yMax) continue;
                        draw.Soft(V(x + Mathf.Sin(time * 0.3f + i) * 0.4f, y), Vector2.one * r, A(t.rows[i % t.rows.Length], 0.32f, true));
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        float x = Mathf.Sin(i * 7.31f) * hvw * 0.9f, y = Mathf.Sin(i * 3.17f) * far;
                        if (y < yMin || y > yMax) continue;
                        float tw = 0.5f + 0.5f * Mathf.Sin(time * 3f + i * 2f);
                        draw.Shape(V(x, y), Vector2.one * (0.07f + 0.05f * tw), A(Color.white, 0.8f * tw, true), Draw.SStar);
                    }
                    break;

                case Deco.Stars:
                    for (int i = 0; i < 70; i++)
                    {
                        float x = Mathf.Sin(i * 91.7f) * hvw, y = Mathf.Sin(i * 37.3f + 1f) * far;
                        if (y < yMin || y > yMax) continue;
                        float tw = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(time * (0.8f + i % 5 * 0.3f) + i));
                        float sz = i % 9 == 0 ? 0.06f : 0.03f;
                        draw.Rect(V(x, y), Vector2.one * sz, A(i % 7 == 0 ? t.decoCol2 : t.decoCol, tw, true));
                        if (i % 9 == 0) { draw.Rect(V(x, y), new Vector2(sz * 2.4f, sz * 0.35f), A(t.decoCol, tw * 0.6f, true)); draw.Rect(V(x, y), new Vector2(sz * 0.35f, sz * 2.4f), A(t.decoCol, tw * 0.6f, true)); }
                    }
                    // a pixel planet far away
                    foreach (float e in ends)
                    {
                        if (e > 0f && both) continue;
                        var pc = V(-2.6f, e * 5.6f);
                        draw.Rect(pc, new Vector2(0.75f, 0.75f), H2("3A2F6B"));
                        draw.Rect(pc + V(-0.18f, 0.18f), new Vector2(0.42f, 0.42f), H2("54479A"));
                        draw.Rect(pc, new Vector2(1.25f, 0.08f), H2("8A5ED6"));
                    }
                    // scanlines
                    for (float y = -far; y < far; y += 0.16f)
                        if (y >= yMin && y <= yMax) draw.Rect(V(0f, y), new Vector2(hvw, 0.018f), new Color(0f, 0f, 0f, 0.13f));
                    break;

                case Deco.Ruled:
                    for (float y = -far - 1f; y < far + 1f; y += 0.5f)
                        if (y >= yMin && y <= yMax) draw.Rect(V(0f, y), new Vector2(hvw, 0.014f), t.decoCol);
                    draw.Rect(V(-Sim.HalfW + 0.35f, (Mathf.Max(yMin, -far) + Mathf.Min(yMax, far)) * 0.5f), new Vector2(0.022f, (Mathf.Min(yMax, far) - Mathf.Max(yMin, -far)) * 0.5f), t.decoCol2);
                    // pencil doodles near the ends
                    foreach (float e in ends)
                    {
                        var pen = new Color(0.3f, 0.35f, 0.5f, 0.35f);
                        draw.Shape(V(3.2f, e * 4.6f), Vector2.one * 0.32f, new Color(0, 0, 0, 0), Draw.SStar, 0f, 0.025f, 0f, Pat.None, 0.3f, pen);
                        draw.Shape(V(-2.8f, e * 5.4f), Vector2.one * 0.28f, new Color(0, 0, 0, 0), Draw.SRect, 0.28f, 0.025f, 0f, Pat.None, 0.3f, pen);
                        draw.Shape(V(-2.8f, e * 5.4f), Vector2.one * 0.14f, new Color(0, 0, 0, 0), Draw.SRect, 0.14f, 0.025f, 0f, Pat.None, 0.3f, pen);
                        draw.Shape(V(2.2f, e * 5.9f), new Vector2(0.25f, 0.21f), new Color(0, 0, 0, 0), Draw.SHeart, 0f, 0.025f, 0f, Pat.None, 0.3f, new Color(0.85f, 0.4f, 0.4f, 0.4f), Up);
                    }
                    break;

                case Deco.Bubbles:
                    // light from the surface
                    foreach (float e in ends)
                        for (int i = 0; i < 5; i++)
                        {
                            float x = -3.5f + i * 1.8f + Mathf.Sin(time * 0.4f + i) * 0.3f;
                            draw.Soft(V(x, e * (far - 2.5f)), new Vector2(0.45f, 4f), A(H2("7FE3E0"), 0.09f, true), (flipView ? 180f : 0f) + e * (12f + i * 4f));
                        }
                    // seaweed swaying at the sides
                    foreach (float e in ends)
                        for (int sd = -1; sd <= 1; sd += 2)
                            for (int k = 0; k < 7; k++)
                            {
                                float y = e * (far - 0.2f - k * 0.42f);
                                float x = sd * (hvw - 0.5f) + Mathf.Sin(time * 1.4f + k * 0.6f + sd) * 0.12f * k;
                                draw.Shape(V(x, y), new Vector2(0.13f, 0.26f), H2(k % 2 == 0 ? "1F7A5C" : "2A9A72"), Draw.SEllipse);
                            }
                    for (int i = 0; i < 14; i++)
                    {
                        float x = Mathf.Sin(i * 12.9898f) * (hvw - 0.6f), r = 0.06f + (i % 3) * 0.05f;
                        float y = Mathf.Repeat(i * 3.7f + time * (0.4f + (i % 3) * 0.15f), 2f * far) - far;
                        if (y < yMin || y > yMax) continue;
                        draw.Shape(V(x + Mathf.Sin(time * 1.5f + i) * 0.1f, y), Vector2.one * r, new Color(1, 1, 1, 0.08f), Draw.SRect, r, 0.018f, 0f, Pat.None, 0.3f, t.decoCol);
                    }
                    break;

                case Deco.Candy:
                    for (float y = -far; y < far; y += 1.3f)
                        for (float x = -hvw; x < hvw; x += 1.3f)
                        {
                            float yy = y + ((Mathf.RoundToInt(x / 1.3f) & 1) == 0 ? 0f : 0.65f);
                            if (yy < yMin || yy > yMax) continue;
                            draw.Circle(V(x, yy), 0.24f, new Color(1f, 1f, 1f, 0.045f));
                        }
                    for (int i = 0; i < 34; i++)
                    {
                        float x = Mathf.Sin(i * 41.3f) * hvw, y = Mathf.Sign(Mathf.Sin(i * 3.1f)) * (3.4f + Mathf.Abs(Mathf.Sin(i * 17.7f)) * (far - 3.4f));
                        if (y < yMin || y > yMax) continue;
                        draw.Rect(V(x, y), new Vector2(0.11f, 0.035f), A(t.rows[i % t.rows.Length], 0.75f, true), 0.035f);
                        // (rotated sprinkles)
                        draw.Shape(V(x + 0.4f, y + 0.3f), new Vector2(0.11f, 0.035f), A(t.rows[(i + 2) % t.rows.Length], 0.75f, true), Draw.SRect, 0.035f, rot: i * 37f);
                    }
                    break;

                case Deco.Lava:
                    foreach (float e in ends)
                    {
                        draw.Soft(V(0f, e * (Sim.PadY + 1.2f)), new Vector2(hvw * 1.4f, 2.2f), A(t.decoCol2, 0.35f, true));
                        draw.Rect(V(0f, e * (Sim.PadY + 1.25f)), new Vector2(hvw, 0.75f), t.decoCol);
                        draw.Shape(V(0f, e * (Sim.PadY + 0.5f)), new Vector2(hvw, 0.03f), t.decoCol2, Draw.SRect, 0f, 0f, 0.5f);
                        for (int i = 0; i < 8; i++)
                        {
                            float x = -hvw + i * 1.3f + Mathf.Sin(time * 0.8f + i) * 0.2f;
                            draw.Soft(V(x, e * (Sim.PadY + 0.95f)), new Vector2(0.5f, 0.18f), A(H2("FFB03D"), 0.45f + 0.25f * Mathf.Sin(time * 2f + i), true));
                        }
                    }
                    // embers rising from the lava
                    for (int i = 0; i < 40; i++)
                    {
                        float e = (both ? (i % 2 == 0 ? 1f : -1f) : -1f);
                        float k = Mathf.Repeat(i * 0.137f + time * (0.12f + (i % 5) * 0.03f), 1f);
                        float y = e * (far - k * (far - 1.2f));
                        if (y < yMin || y > yMax) continue;
                        float x = Mathf.Sin(i * 23.1f) * hvw + Mathf.Sin(time * 1.2f + i) * 0.3f;
                        float a = Mathf.Sin(k * Mathf.PI);
                        draw.Shape(V(x, y), Vector2.one * (0.035f + (i % 3) * 0.015f), A(i % 3 == 0 ? H2("FFD25C") : t.decoCol2, a, true), Draw.SRect, 0.05f, 0f, 0.12f);
                    }
                    break;

                case Deco.Snow:
                    foreach (float e in ends)
                    {
                        // pine trees with snow at the ends
                        for (int i = 0; i < 7; i++)
                        {
                            float x = -hvw + 0.3f + i * (hvw * 2f / 6.5f), s = 0.75f + (i * 7 % 5) * 0.12f;
                            float by = e * (far - 0.3f);
                            for (int l = 0; l < 3; l++)
                            {
                                var c = V(x, by - e * (l * 0.45f + 0.5f) * s);
                                draw.Shape(c, new Vector2((0.62f - l * 0.13f) * s, 0.36f * s), H2(l == 2 ? "1B5E45" : "134A36"), Draw.STri, 0f, rot: e > 0 ? (flipView ? 0f : 180f) : Up);
                            }
                        }
                        // string of lights
                        for (int i = 0; i < 14; i++)
                        {
                            float x = -hvw + 0.4f + i * (hvw * 2f / 13f);
                            float y = e * (far - 3.1f - 0.35f * Mathf.Sin(i * 0.9f));
                            var cc = new[] { "FF4040", "FFD040", "40D070", "4FA0FF" }[i % 4];
                            float tw = 0.6f + 0.4f * Mathf.Sin(time * 3f + i * 1.3f);
                            draw.Soft(V(x, y), Vector2.one * 0.35f, A(H2(cc), 0.45f * tw, true));
                            draw.Circle(V(x, y), 0.07f, H2(cc));
                        }
                    }
                    for (int i = 0; i < 44; i++)
                    {
                        float x = Mathf.Sin(i * 78.233f) * hvw;
                        float y = far - Mathf.Repeat(i * 1.37f + time * (0.35f + (i % 4) * 0.08f), 2f * far);
                        if (y < yMin || y > yMax) continue;
                        draw.Circle(V(x + Mathf.Sin(time * 0.8f + i) * 0.25f, y), 0.035f + (i % 3) * 0.014f, t.decoCol);
                    }
                    break;

                case Deco.Grass:
                    foreach (float e in ends)
                    {
                        // clouds
                        for (int i = 0; i < 2; i++)
                        {
                            float x = Mathf.Repeat(time * 0.15f + i * 4.5f + (e > 0 ? 2f : 0f), hvw * 2f + 3f) - hvw - 1.5f;
                            var c = V(x, e * (4.2f + i * 1.1f));
                            draw.Soft(c, new Vector2(1.3f, 0.45f), new Color(1, 1, 1, 0.9f));
                            draw.Soft(c + V(0.4f, 0.22f), new Vector2(0.8f, 0.45f), new Color(1, 1, 1, 0.9f));
                        }
                        // grass and flowers
                        draw.Shape(V(0f, e * (Sim.PadY + 0.75f)), new Vector2(hvw, 0.38f), t.decoCol, Draw.SRect, 0f, 0f, 0f, Pat.VStripes, 0.22f, t.decoCol2, Up);
                        for (int i = 0; i < 9; i++)
                        {
                            float x = -hvw + 0.5f + i * (hvw * 2f / 8.5f);
                            var fc = V(x, e * (Sim.PadY + 0.55f + (i % 2) * 0.2f));
                            var pc = new[] { "FFFFFF", "FFD84A", "F7B2C4", "C9B6F2" }[i % 4];
                            for (int k = 0; k < 5; k++)
                            {
                                float a = k * Mathf.PI * 0.4f;
                                draw.Circle(fc + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.09f, 0.07f, H2(pc));
                            }
                            draw.Circle(fc, 0.06f, H2("E8B33A"));
                        }
                    }
                    break;

                case Deco.Hearts:
                    for (int i = 0; i < 18; i++)
                    {
                        float x = Mathf.Sin(i * 51.1f) * hvw, r = 0.18f + (i % 4) * 0.12f;
                        float y = Mathf.Repeat(i * 1.9f + time * (0.25f + (i % 3) * 0.1f), 2f * far) - far;
                        if (y < yMin || y > yMax) continue;
                        draw.Shape(V(x + Mathf.Sin(time + i) * 0.3f, y), new Vector2(r, r * 0.85f), A(t.decoCol, 0.12f + (i % 3) * 0.05f, true), Draw.SHeart, rot: Up + Mathf.Sin(time + i) * 12f);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float x = Mathf.Sin(i * 9.1f) * hvw, y = Mathf.Sin(i * 4.3f) * far;
                        if (y < yMin || y > yMax) continue;
                        draw.Soft(V(x, y), Vector2.one * 1.2f, A(t.rows[i % t.rows.Length], 0.12f, true));
                    }
                    break;

                case Deco.Moon:
                    foreach (float e in ends)
                    {
                        // fog banks and tombstones at the ends
                        for (int i = 0; i < 4; i++)
                        {
                            float x = Mathf.Repeat(time * 0.25f * (i % 2 == 0 ? 1 : -1) + i * 2.5f, hvw * 2f + 4f) - hvw - 2f;
                            draw.Soft(V(x, e * (far - 1.6f - (i % 2) * 0.6f)), new Vector2(2.6f, 0.6f), new Color(0.75f, 0.7f, 0.9f, 0.13f));
                        }
                        for (int i = 0; i < 5; i++)
                        {
                            float x = -hvw + 0.8f + i * (hvw * 2f / 5f);
                            float hgt = 0.35f + (i % 3) * 0.08f;
                            var c = V(x, e * (far - 0.1f - hgt));
                            draw.Shape(c, new Vector2(0.26f, hgt), H2("2B1F3D"), Draw.SRect, 0.24f, rot: e > 0 ? (flipView ? 0f : 180f) : Up);
                        }
                    }
                    if (!both || true)
                    {
                        float my = both ? far - 2.6f : -(far - 3.2f);
                        if (my >= yMin && my <= yMax)
                        {
                            var mc = V(2.7f, my);
                            draw.Soft(mc, Vector2.one * 2.2f, A(t.decoCol, 0.25f, true));
                            draw.Circle(mc, 0.85f, t.decoCol);
                            draw.Circle(mc + V(-0.25f, 0.2f), 0.17f, Mul(t.decoCol, 0.88f));
                            draw.Circle(mc + V(0.3f, -0.25f), 0.12f, Mul(t.decoCol, 0.9f));
                        }
                    }
                    // bats flapping across
                    for (int i = 0; i < 3; i++)
                    {
                        float x = Mathf.Repeat(time * (0.7f + i * 0.2f) + i * 3f, hvw * 2f + 2f) - hvw - 1f;
                        float y = (both ? (i == 1 ? -1f : 1f) : -1f) * (4.3f + i * 0.7f) + Mathf.Sin(time * 2f + i) * 0.25f;
                        if (y < yMin || y > yMax) continue;
                        float flap = Mathf.Sin(time * 14f + i) * 25f;
                        var bc = V(x, y);
                        var bat = H2("0E0818");
                        draw.Shape(bc, new Vector2(0.09f, 0.11f), bat, Draw.SEllipse);
                        draw.Shape(bc + V(-0.2f, 0.02f), new Vector2(0.2f, 0.08f), bat, Draw.SEllipse, rot: Up + flap);
                        draw.Shape(bc + V(0.2f, 0.02f), new Vector2(0.2f, 0.08f), bat, Draw.SEllipse, rot: Up - flap);
                    }
                    break;

                case Deco.Lanterns:
                    foreach (float e in ends)
                        for (int sd = -1; sd <= 1; sd += 2)
                            for (int k = 0; k < 2; k++)
                            {
                                float sway = Mathf.Sin(time * 1.3f + k + sd) * 6f;
                                float x = sd * (hvw - 0.7f - k * 1.1f);
                                float top = e * (far + 0.5f), y = e * (far - 1.4f - k * 0.9f);
                                draw.Line(V(x, top), V(x, y), 0.025f, A(t.decoCol, 0.8f, true));
                                var lc = V(x, y);
                                draw.Soft(lc, Vector2.one * 0.9f, A(H2("FF6A3D"), 0.4f, true));
                                draw.Rect(lc + V(0f, 0.36f), new Vector2(0.2f, 0.05f), t.decoCol, 0.04f);
                                draw.Rect(lc + V(0f, -0.36f), new Vector2(0.2f, 0.05f), t.decoCol, 0.04f);
                                draw.Shape(lc, new Vector2(0.42f, 0.34f), t.decoCol2, Draw.SEllipse, 0f, 0.03f, 0f, Pat.None, 0.3f, t.decoCol, Up + sway, 0.8f);
                                draw.Rect(lc + V(0f, -0.55f), new Vector2(0.03f, 0.15f), t.decoCol);
                            }
                    for (int i = 0; i < 24; i++)
                    {
                        float x = Mathf.Sin(i * 61.7f) * hvw, y = Mathf.Sin(i * 29.3f + 2f) * far;
                        if (y < yMin || y > yMax || Mathf.Abs(y) < 2.8f) continue;
                        float tw = Mathf.Abs(Mathf.Sin(time * 2f + i));
                        draw.Shape(V(x, y), Vector2.one * (0.05f + tw * 0.06f), A(t.decoCol, tw, true), Draw.SStar);
                    }
                    break;

                case Deco.SunSand:
                    foreach (float e in ends)
                    {
                        draw.Rect(V(0f, e * (Sim.PadY + 1.5f)), new Vector2(hvw, 0.7f), t.decoCol2);
                        // sea with little waves between the sand and the field
                        draw.Grad(V(0f, e * (Sim.PadY + 0.62f)), new Vector2(hvw, 0.2f), flipView ^ (e > 0) ? H2("2E9FD8") : H2("5CC6EE"), flipView ^ (e > 0) ? H2("5CC6EE") : H2("2E9FD8"));
                        for (int i = 0; i < 9; i++)
                        {
                            float x = Mathf.Repeat(i * 1.2f + time * 0.5f, hvw * 2f) - hvw;
                            draw.Rect(V(x, e * (Sim.PadY + 0.62f)), new Vector2(0.22f, 0.025f), new Color(1, 1, 1, 0.75f), 0.025f);
                        }
                        for (int i = 0; i < 2; i++)
                        {
                            float x = Mathf.Repeat(time * 0.2f + i * 4f + (e > 0 ? 1.5f : 0f), hvw * 2f + 3f) - hvw - 1.5f;
                            var c = V(x, e * (4.4f + i * 1.2f));
                            draw.Soft(c, new Vector2(1.2f, 0.42f), new Color(1, 1, 1, 0.95f));
                            draw.Soft(c + V(-0.35f, 0.2f), new Vector2(0.7f, 0.42f), new Color(1, 1, 1, 0.95f));
                        }
                    }
                    {
                        float sy = both ? far - 2.4f : -(far - 3.4f);
                        if (sy >= yMin && sy <= yMax)
                        {
                            var sc = V(-2.7f, sy);
                            for (int i = 0; i < 10; i++)
                            {
                                float a = time * 12f + i * 36f;
                                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                                draw.Shape(sc + dir * 1.15f, new Vector2(0.14f, 0.26f), A(t.decoCol, 0.75f, true), Draw.STri, rot: a - 90f);
                            }
                            draw.Soft(sc, Vector2.one * 2.2f, A(t.decoCol, 0.4f, true));
                            draw.Circle(sc, 0.8f, t.decoCol);
                        }
                    }
                    break;

                case Deco.Petals:
                    // cherry branches at the ends, petals drifting across
                    foreach (float e in ends)
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            var root = V(sd * (hvw + 0.2f), e * (far - 0.6f));
                            var tip = V(sd * (hvw - 3.2f), e * (far - 1.9f));
                            draw.Line(root, tip, 0.12f, t.decoCol2);
                            draw.Line(Vector2.Lerp(root, tip, 0.5f), Vector2.Lerp(root, tip, 0.5f) + V(-sd * 0.4f, -e * 0.9f), 0.07f, t.decoCol2);
                            for (int k = 0; k < 9; k++)
                            {
                                var bp = Vector2.Lerp(root, tip, k / 8f) + V(Mathf.Sin(k * 2.3f) * 0.35f, Mathf.Cos(k * 1.7f) * 0.3f);
                                draw.Soft(bp, Vector2.one * 0.45f, A(t.decoCol, 0.45f, true));
                                draw.Circle(bp, 0.13f, Color.Lerp(t.decoCol, Color.white, (k % 3) * 0.25f));
                            }
                        }
                    for (int i = 0; i < 26; i++)
                    {
                        float x = Mathf.Repeat(Mathf.Sin(i * 17.3f) * hvw + time * (0.3f + i % 3 * 0.12f), hvw * 2f) - hvw;
                        float y = far - Mathf.Repeat(i * 1.13f + time * (0.25f + (i % 4) * 0.07f), 2f * far);
                        if (y < yMin || y > yMax) continue;
                        draw.Shape(V(x, y), new Vector2(0.09f, 0.055f), A(Color.Lerp(t.decoCol, Color.white, (i % 3) * 0.3f), 0.85f, true), Draw.SEllipse, rot: time * 80f + i * 40f);
                    }
                    break;

                case Deco.Space:
                    for (int i = 0; i < 5; i++)
                    {
                        float x = Mathf.Sin(i * 3.7f) * hvw * 0.8f, y = Mathf.Sin(i * 5.1f + 1f) * far * 0.9f;
                        if (y < yMin || y > yMax) continue;
                        draw.Soft(V(x, y), new Vector2(3.2f, 2f), A(i % 2 == 0 ? t.decoCol : t.decoCol2, 0.13f, true), i * 30f);
                    }
                    for (int i = 0; i < 80; i++)
                    {
                        float x = Mathf.Sin(i * 91.7f) * hvw, y = Mathf.Sin(i * 37.3f + 1f) * far;
                        if (y < yMin || y > yMax) continue;
                        float tw = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(time * (0.6f + i % 5 * 0.25f) + i));
                        draw.Circle(V(x, y), 0.02f + (i % 7 == 0 ? 0.025f : 0f), new Color(1f, 1f, 1f, tw));
                    }
                    foreach (float e in ends)
                    {
                        // a ringed planet and a small moon
                        var pc = V(-2.4f, e * (far - 2.6f));
                        draw.Soft(pc, Vector2.one * 2f, A(t.decoCol, 0.25f, true));
                        draw.Shape(pc, Vector2.one * 0.95f, H2("6A4FC8"), Draw.SRect, 0.95f, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                        draw.Shape(pc, new Vector2(1.6f, 0.28f), new Color(0, 0, 0, 0), Draw.SEllipse, 0f, 0.07f, 0f, Pat.None, 0.3f, A(t.decoCol2, 0.8f, true), Up + e * 12f);
                        draw.Shape(V(3.1f, e * (far - 1.6f)), Vector2.one * 0.32f, H2("C9C6D8"), Draw.SRect, 0.32f, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    }
                    break;

                case Deco.Jungle:
                    foreach (float e in ends)
                    {
                        // hanging vines with leaves
                        for (int i = 0; i < 7; i++)
                        {
                            float x = -hvw + 0.4f + i * (hvw * 2f / 6.5f);
                            float len = 1.6f + (i * 37 % 5) * 0.4f;
                            float sway = Mathf.Sin(time * 0.9f + i) * 0.15f;
                            var top = V(x, e * (far + 0.3f)); var bot = V(x + sway, e * (far + 0.3f - len));
                            draw.Line(top, bot, 0.05f, Mul(t.decoCol, 0.8f));
                            for (int k = 1; k < 5; k++)
                            {
                                var lp = Vector2.Lerp(top, bot, k / 5f);
                                draw.Shape(lp + V((k % 2 == 0 ? 0.13f : -0.13f), 0f), new Vector2(0.16f, 0.07f), Color.Lerp(t.decoCol, t.decoCol2, (k % 3) * 0.3f), Draw.SEllipse, rot: Up + (k % 2 == 0 ? 30f : -30f));
                            }
                        }
                        // carved stones at the edge
                        for (int i = 0; i < 6; i++)
                            draw.Shape(V(-hvw + 0.7f + i * (hvw * 2f / 5.5f), e * (far - 0.15f)), new Vector2(0.62f, 0.32f), H2("33402A"), Draw.SRect, 0.06f, 0f, 0f, Pat.Bevel, 0.07f, default, Up);
                    }
                    for (int i = 0; i < 16; i++)
                    {
                        float x = Mathf.Sin(i * 5.7f + time * 0.3f) * hvw * 0.9f, y = Mathf.Sin(i * 2.9f + time * 0.2f) * far * 0.8f;
                        if (y < yMin || y > yMax) continue;
                        float tw = Mathf.Abs(Mathf.Sin(time * 2.5f + i * 1.3f));
                        draw.Soft(V(x, y), Vector2.one * 0.3f, A(t.decoCol2, 0.5f * tw, true));
                        draw.Circle(V(x, y), 0.03f, A(t.decoCol2, tw, true));
                    }
                    break;

                case Deco.Aurora:
                    foreach (float e in ends)
                    {
                        for (int i = 0; i < 7; i++)
                        {
                            float x = -hvw + i * (hvw * 2f / 6f);
                            float y = e * (far - 2.4f + Mathf.Sin(time * 0.6f + i * 0.9f) * 0.5f);
                            draw.Soft(V(x, y), new Vector2(1.2f, 2.2f), A(i % 2 == 0 ? t.decoCol : t.decoCol2, 0.22f, true), Up + Mathf.Sin(time * 0.5f + i) * 15f);
                        }
                        // ice crystals at the edge
                        for (int i = 0; i < 9; i++)
                        {
                            float x = -hvw + 0.3f + i * (hvw * 2f / 8.5f), hgt = 0.35f + (i * 7 % 4) * 0.18f;
                            draw.Shape(V(x, e * (far - hgt)), new Vector2(0.24f, hgt), A(Color.Lerp(Color.white, H2("9CD6F5"), (i % 3) * 0.35f), 0.9f, true), Draw.STri, 0f, 0f, 0.1f, rot: e > 0 ? (flipView ? 0f : 180f) : Up);
                        }
                    }
                    for (int i = 0; i < 20; i++)
                    {
                        float x = Mathf.Sin(i * 23.3f) * hvw, y = far - Mathf.Repeat(i * 1.7f + time * 0.2f, 2f * far);
                        if (y < yMin || y > yMax) continue;
                        draw.Shape(V(x, y), Vector2.one * 0.06f, new Color(1, 1, 1, 0.8f), Draw.SStar, rot: time * 60f + i * 30f);
                    }
                    break;

                case Deco.Leaves:
                    for (int i = 0; i < 26; i++)
                    {
                        float x = Mathf.Sin(i * 51.7f) * hvw + Mathf.Sin(time * 0.8f + i) * 0.6f;
                        float y = far - Mathf.Repeat(i * 1.31f + time * (0.3f + (i % 4) * 0.08f), 2f * far);
                        if (y < yMin || y > yMax) continue;
                        var lc = t.rows[i % t.rows.Length];
                        var lp = V(x, y);
                        draw.Shape(lp, new Vector2(0.16f, 0.08f), A(lc, 0.85f, true), Draw.SEllipse, rot: time * 70f * (i % 2 == 0 ? 1 : -1) + i * 33f);
                        draw.Line(lp - new Vector2(0.1f, 0f), lp + new Vector2(0.1f, 0f), 0.012f, A(t.decoCol2, 0.6f, true));
                    }
                    foreach (float e in ends)
                        for (int i = 0; i < 12; i++)
                        {
                            float x = -hvw + 0.2f + i * (hvw * 2f / 11.5f);
                            draw.Shape(V(x, e * (far - 0.1f)), new Vector2(0.45f, 0.3f), A(t.rows[i % t.rows.Length], 0.9f, true), Draw.SEllipse, 0f, 0f, 0f, Pat.None, 0.3f, default, Up, 0.6f);
                        }
                    break;

                case Deco.Toy:
                    for (float y = -far; y < far; y += 0.9f)
                    {
                        if (y < yMin || y > yMax) continue;
                        for (float x = -hvw; x < hvw; x += 0.9f)
                            draw.Shape(V(x, y), Vector2.one * 0.24f, A(Color.white, 0.25f, true), Draw.SRect, 0.24f, 0.03f, 0f, Pat.None, 0.3f, A(t.decoCol, 1f, true));
                    }
                    // a few stray toy blocks at the ends
                    foreach (float e in ends)
                        for (int i = 0; i < 4; i++)
                        {
                            var bc = V(-3.3f + i * 2.2f, e * (far - 0.9f - (i % 2) * 0.5f));
                            draw.Shape(bc, new Vector2(0.5f, 0.3f), t.rows[(i * 2 + 1) % t.rows.Length], Draw.SRect, 0.05f, 0f, 0f, Pat.Studs, 0.3f, A(Color.white, 0.35f, true), Up + (i - 1.5f) * 8f, 1f);
                        }
                    break;
            }
            flipView = keep;
        }

        static Color H2(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        // ------------------------------------------------------------------ bricks
        /// <summary>The basic outline of a brick in this theme (for its shadow and its sides).</summary>
        void BrickPrim(Theme t, Brick b, out int shape, out Vector2 half, out float radius, out float rot)
        {
            radius = 0f; rot = Up;
            switch (t.bShape)
            {
                case BrickShape.Heart: shape = Draw.SHeart; half = new Vector2(0.3f, 0.25f); break;
                case BrickShape.Egg: shape = Draw.SEgg; half = new Vector2(0.22f, 0.43f); rot = 90f; break;
                case BrickShape.Lantern: shape = Draw.SEllipse; half = new Vector2(0.45f, 0.19f); break;
                case BrickShape.Pumpkin: shape = Draw.SEllipse; half = new Vector2(0.45f, 0.22f); break;
                default:
                    shape = Draw.SRect; half = Level.BrickHalf; radius = t.bRadius;
                    if (t.bTilt) rot += ((b.col * 7 + b.row * 3) % 7 - 3) * 0.6f;
                    break;
            }
            if (b.kind == Brick.Steel) { shape = Draw.SRect; half = Level.BrickHalf; radius = 0.05f; rot = Up; }
        }

        static float Hs(int n) { unchecked { uint h = (uint)n * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xffff) / 65536f; } }

        /// <summary>
        /// A brick as a solid block: cast shadow (shadow pass), then its sides seen a little from the middle of
        /// the field, the top face, and details (rivets on steel, lights and cracks on tough bricks, scorch).
        /// z = height while it drops in at the start, fa = its alpha.
        /// </summary>
        void DrawBrick(Theme t, Brick b, float time, bool shadow, float z = 0f, float fa = 1f)
        {
            var pos = new Vector2(b.x, b.y);
            bool light = L(t.bg) > 0.5f;
            BrickPrim(t, b, out int shp, out var half0, out float rad, out float prot);
            float fl = Mathf.Clamp01(b.flash / 0.15f);                 // 1 just hit .. 0
            float wob = fl > 0f ? Mathf.Sin((1f - fl) * 26f) * fl : 0f;
            float zs = 1f + z * 0.45f;
            float S = zs * (1f + fl * 0.08f);
            var hz = half0 * S;
            prot += wob * 7f;
            pos += V(wob * 0.04f, 0f);
            if (shadow)
            {
                float so = 1f + z * 2.5f;
                var sc = A(Black, (light ? 0.2f : 0.42f) * fa / (1f + z), true);
                draw.Shape(pos + V(0.16f * so, -0.3f * so), hz, sc, shp, rad * S, 0f, 0.12f + z * 0.1f, rot: prot);
                return;
            }
            bool steel = b.kind == Brick.Steel;
            var col = steel ? SteelCol : t.RowColour(b.row, b.col);
            var sideSrc = steel ? SteelCol : (t.bFixedFill.a > 0f ? t.bFixedFill : col);
            // the sides: a few darker copies from the base up to the top face
            // (round bricks - eggs, pumpkins, lanterns - stay round: no straight sides)
            bool block = steel || t.bShape == BrickShape.Rect || t.bShape == BrickShape.Heart;
            if (block)
            {
                var dv = new Vector2(-b.x * 0.018f, -b.y * 0.03f) + V(0f, -0.2f);
                var sTop = Mul(sideSrc, light ? 0.74f : 0.58f); sTop.a = fa;
                var sBase = Mul(sideSrc, light ? 0.5f : 0.3f); sBase.a = fa;
                for (int i = 5; i >= 1; i--)
                {
                    float k = i / 5f;
                    draw.Shape(pos + dv * k, hz, Color.Lerp(sTop, sBase, k), shp, rad * S, rot: prot);
                }
                // a dark edge where the top meets the sides
                draw.Shape(pos, hz + Vector2.one * 0.014f, A(Black, 0.4f * fa, true), shp, rad * S + 0.014f, rot: prot);
            }
            else draw.Shape(pos + V(0.03f, -0.07f), hz * 0.98f, A(Black, (light ? 0.18f : 0.3f) * fa, true), shp, rad * S, 0f, 0.05f, rot: prot);

            float sh = t.shade;
            if (steel)
            {
                var sc = Color.Lerp(SteelCol, Color.white, fl * 0.8f); sc.a = fa;
                draw.Shape(pos, hz, sc, Draw.SRect, 0.05f * S, 0f, 0f, Pat.HStripes, 0.045f, new Color(1f, 1f, 1f, 0.12f), Up, 0.9f);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        var rp = pos + new Vector2(sx * 0.37f, sy * 0.13f) * S;
                        draw.Circle(rp + V(0.01f, -0.015f), 0.042f * S, A(Black, 0.45f * fa, true));
                        draw.Shape(rp, Vector2.one * 0.038f * S, A(new Color(0.85f, 0.87f, 0.92f), fa, true), Draw.SRect, 0.038f * S, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    }
                draw.Rect(pos + V(0f, 0.05f) * S, new Vector2(0.14f, 0.014f) * S, A(Black, 0.3f * fa, true), 0.01f);
                draw.Rect(pos + V(0f, -0.05f) * S, new Vector2(0.14f, 0.014f) * S, A(Black, 0.3f * fa, true), 0.01f);
                if (fl > 0f) draw.Soft(pos, hz * 1.8f, new Color(1f, 1f, 1f, 0.6f * fl));
                return;
            }
            if (b.flash > 0f) col = Color.Lerp(col, Color.white, fl * 0.7f);
            if (b.kind == Brick.Twin && b.armed > 0f) col = Color.Lerp(col, Color.white, 0.35f + 0.25f * Mathf.Sin(time * 20f));
            col.a *= fa;
            float rot = prot;

            switch (t.bShape)
            {
                case BrickShape.Heart:
                    draw.Shape(pos + new Vector2(0f, 0.02f), new Vector2(0.3f, 0.25f) * S, col, Draw.SHeart, 0f, 0f, 0f, Pat.None, 0.3f, default, rot, sh);
                    break;
                case BrickShape.Egg:
                {
                    int fancy = (b.row * 5 + b.col * 3) % 5 == 2 ? (b.col + b.row) % 3 : -1;
                    var fill = fancy >= 0 ? Theme.EasterFancy[fancy, 0] : col;
                    var c2 = fancy >= 0 ? Theme.EasterFancy[fancy, 1] : Color.white;
                    fill.a = fa;
                    draw.Shape(pos, new Vector2(0.22f, 0.43f) * S, fill, Draw.SEgg, 0f, 0f, 0f, fancy >= 0 ? Pat.HStripes : Pat.Sphere, fancy >= 0 ? 0.16f : 0.3f, c2, rot);
                    break;
                }
                case BrickShape.Pumpkin:
                    draw.Rect(pos + V(0f, 0.23f) * S, new Vector2(0.035f, 0.075f) * S, A(new Color(0.24f, 0.48f, 0.18f), fa, true), 0.03f);
                    draw.Shape(pos, new Vector2(0.45f, 0.22f) * S, col, Draw.SEllipse, 0f, 0f, 0f, Pat.None, 0.3f, default, rot, sh);
                    draw.Shape(pos, new Vector2(0.15f, 0.21f) * S, new Color(0f, 0f, 0f, 0.14f * fa), Draw.SEllipse);
                    draw.Shape(pos + new Vector2(-0.27f, 0f) * S, new Vector2(0.06f, 0.18f) * S, new Color(0f, 0f, 0f, 0.1f * fa), Draw.SEllipse);
                    draw.Shape(pos + new Vector2(0.27f, 0f) * S, new Vector2(0.06f, 0.18f) * S, new Color(0f, 0f, 0f, 0.1f * fa), Draw.SEllipse);
                    break;
                case BrickShape.Lantern:
                    draw.Soft(pos, new Vector2(0.75f, 0.45f) * S, A(col, 0.3f * fa, true));
                    draw.Rect(pos + new Vector2(0f, 0.2f) * S, new Vector2(0.22f, 0.04f) * S, A(t.bBorder, fa, true), 0.03f);
                    draw.Rect(pos + new Vector2(0f, -0.2f) * S, new Vector2(0.22f, 0.04f) * S, A(t.bBorder, fa, true), 0.03f);
                    draw.Shape(pos, new Vector2(0.45f, 0.19f) * S, col, Draw.SEllipse, 0f, t.bBorderW, 0f, Pat.None, 0.3f, t.bBorder, rot, sh);
                    draw.Rect(pos, new Vector2(0.02f, 0.17f) * S, A(t.bBorder, 0.6f * fa, true));
                    break;
                default:
                {
                    bool fixedFill = t.bFixedFill.a > 0f;
                    var fill = fixedFill ? t.bFixedFill : col;
                    Color c2 = fixedFill ? col : t.bBorderW > 0f ? t.bBorder : t.bPatCol;
                    if (b.flash > 0f && fixedFill) fill = Color.Lerp(fill, col, fl);
                    fill.a = fa;
                    draw.Shape(pos, hz, fill, Draw.SRect, t.bRadius * S, t.bBorderW, t.bGlow, t.bPat, t.bPatScale, c2, rot, Mathf.Max(sh, 0.6f));
                    // specular glint on the top left corner
                    draw.Soft(pos + V(-hz.x * 0.72f, hz.y * 0.5f), new Vector2(0.11f, 0.07f), new Color(1f, 1f, 1f, (light ? 0.35f : 0.55f) * fa));
                    break;
                }
            }

            if (b.kind == Brick.Tough)
            {
                bool rectish = t.bShape == BrickShape.Rect;
                if (rectish)
                {
                    // a raised armour plate in the middle
                    var ph = hz - new Vector2(0.075f, 0.065f) * S;
                    draw.Shape(pos + V(0f, -0.012f), ph, A(Black, 0.25f * fa, true), Draw.SRect, Mathf.Max(0.02f, t.bRadius - 0.05f) * S, rot: rot);
                    var pc = Mul(t.bFixedFill.a > 0f ? t.bFixedFill : col, 0.86f); pc.a = fa;
                    draw.Shape(pos + V(0f, 0.008f), ph, pc, Draw.SRect, Mathf.Max(0.02f, t.bRadius - 0.05f) * S, 0f, 0f, Pat.None, 0.3f, default, rot, 0.5f);
                }
                // one light per hit left
                int n = Mathf.Clamp(b.maxHp, 2, 4);
                float gap = 0.19f * S, x0 = -(n - 1) * gap * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    var gp = pos + V(x0 + i * gap, 0f);
                    if (i < b.hp)
                    {
                        float tw = 0.85f + 0.15f * Mathf.Sin(time * 5f + i + b.col);
                        draw.Soft(gp, Vector2.one * 0.17f * S, new Color(1f, 0.95f, 0.7f, 0.6f * tw * fa));
                        draw.Circle(gp + V(0f, -0.012f), 0.068f * S, A(Black, 0.35f * fa, true));
                        draw.Shape(gp, Vector2.one * 0.064f * S, new Color(1f, 0.95f, 0.72f, fa), Draw.SRect, 0.064f * S, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    }
                    else
                    {
                        draw.Circle(gp, 0.058f * S, A(Black, 0.5f * fa, true));
                        draw.Circle(gp + V(0f, -0.016f), 0.04f * S, new Color(1f, 1f, 1f, 0.08f * fa));
                    }
                }
                // cracks grow with each hit
                int cracks = Mathf.Clamp(b.maxHp - b.hp, 0, 3);
                for (int c = 0; c < cracks; c++)
                {
                    int seed = b.col * 31 + b.row * 17 + c * 101 + Mathf.RoundToInt(b.y * 10f) * 7;
                    var q = pos + new Vector2((Hs(seed) - 0.5f) * 0.6f, (Hs(seed + 1) - 0.5f) * 0.22f) * S;
                    for (int arm = 0; arm < 3; arm++)
                    {
                        float ang = Hs(seed + 2 + arm) * Mathf.PI * 2f;
                        var p0 = q;
                        for (int seg = 0; seg < 3; seg++)
                        {
                            var p1 = p0 + new Vector2(Mathf.Cos(ang) * 0.075f, Mathf.Sin(ang) * 0.045f) * S;
                            p1.x = Mathf.Clamp(p1.x, pos.x - hz.x + 0.03f, pos.x + hz.x - 0.03f);
                            p1.y = Mathf.Clamp(p1.y, pos.y - hz.y + 0.03f, pos.y + hz.y - 0.03f);
                            draw.Line(p0, p1, 0.02f, A(Black, 0.42f * fa, true));
                            p0 = p1;
                            ang += (Hs(seed + 7 + arm * 3 + seg) - 0.5f) * 1.4f;
                        }
                    }
                }
            }
            if (b.kind == Brick.Twin)
            {
                draw.Soft(pos, Vector2.one * 0.25f, new Color(1f, 1f, 1f, 0.5f * fa));
                draw.Circle(pos, 0.075f, new Color(1f, 1f, 1f, 0.95f * fa));
            }
            // laser scorch marks
            if (scorch.TryGetValue(b, out var sl))
                foreach (var o in sl)
                {
                    draw.Soft(pos + o * S, new Vector2(0.14f, 0.08f), new Color(0.05f, 0.03f, 0.02f, 0.55f * fa));
                    draw.Circle(pos + o * S, 0.025f, new Color(0.1f, 0.06f, 0.03f, 0.7f * fa));
                }
        }

        void DrawBoss(Sim s, float time)
        {
            var bc = new Vector2(s.bossX, 0f);
            var t = th;
            var col = t.RowColour(2, 0);
            float wob = 1f + 0.03f * Mathf.Sin(time * 5f);
            draw.Soft(bc, Sim.BossHalf * 2.2f, A(col, 0.35f, true));
            draw.Shape(bc + V(0.08f, -0.12f), Sim.BossHalf, A(Black, 0.35f, true), Draw.SRect, 0.3f, 0f, 0.12f);
            draw.Shape(bc, Sim.BossHalf * wob, col, Draw.SRect, 0.3f, 0.07f, 0.3f, Pat.None, 0.3f, Color.white, Up, 1f);
            for (int e = -1; e <= 1; e += 2)
            {
                var eye = bc + V(e * 0.45f, 0.05f);
                float blink = Mathf.Repeat(time, 3.2f) < 0.12f ? 0.2f : 1f;
                draw.Shape(eye, new Vector2(0.19f, 0.19f * blink), Color.white, Draw.SEllipse);
                if (blink > 0.5f) draw.Circle(eye + V(Mathf.Sin(time) * 0.05f, -0.03f), 0.085f, new Color(0.1f, 0.08f, 0.12f));
                draw.Line(eye + V(-0.2f, 0.27f + e * 0.04f), eye + V(0.2f, 0.27f - e * 0.04f), 0.05f, new Color(0.1f, 0.08f, 0.12f));
            }
            float f = s.bossHp / (float)Mathf.Max(1, s.bossMax);
            var hb = bc + V(0f, Sim.BossHalf.y + 0.3f);
            draw.Rect(hb, new Vector2(Sim.BossHalf.x, 0.08f), new Color(0, 0, 0, 0.5f), 0.08f);
            float w = Sim.BossHalf.x * f;
            draw.Shape(hb + V(-(Sim.BossHalf.x - w), 0f), new Vector2(w, 0.08f), t.meterFill, Draw.SRect, 0.08f, 0f, 0.15f);
        }

        // ------------------------------------------------------------------ paddles and skins
        void DrawPaddle(Theme t, Paddle p, int i, bool own, string skin, float time)
        {
            float sd = Sim.PadSide(i);
            float ph = Mathf.Max(t.padH, 0.15f);
            var col = own ? t.padMe : t.padPartner;
            // squash and pulse when the ball hits it
            float hit = Mathf.Clamp01(padHit[i] / 0.25f);
            var center = new Vector2(p.x, sd * (Sim.PadY - Sim.PadThick + ph) + sd * hit * 0.05f);
            var half = new Vector2(p.Half * (1f + 0.1f * hit), ph * (1f - 0.3f * hit));
            float rot = Up + (t.padTilt ? (i == 0 ? 1.2f : -1f) : 0f);
            bool lightBg = L(t.bg) > 0.5f;
            var glowC = skin == "sk_theme" ? col : Color.white;
            // light pool on the floor, cast shadow, then a thick body under the top face
            draw.Soft(center, new Vector2(p.Half + 0.9f, 0.75f) * (1f + hit * 0.35f), A(glowC, 0.2f + 0.3f * hit, true));
            draw.Shape(center + V(0.18f, -0.3f), half, A(Black, lightBg ? 0.18f : 0.4f, true), Draw.SRect, t.padRadius * half.y, 0f, 0.14f, rot: rot);
            var bodyTop = Mul(col, lightBg ? 0.62f : 0.45f); bodyTop.a = 1f;
            var bodyBase = Mul(col, lightBg ? 0.4f : 0.2f); bodyBase.a = 1f;
            for (int k = 4; k >= 1; k--)
                draw.Shape(center + V(0f, -0.045f * k), half, Color.Lerp(bodyTop, bodyBase, k / 4f), Draw.SRect, t.padRadius * half.y, rot: rot);
            draw.Shape(center + V(0f, -0.09f), new Vector2(half.x, 0.018f), A(Color.Lerp(col, Color.white, 0.3f), 0.85f, true), Draw.SRect, 0.018f, 0f, 0.08f, rot: rot);
            draw.Shape(center, half + Vector2.one * 0.014f, A(Black, 0.4f, true), Draw.SRect, t.padRadius * half.y + 0.014f, rot: rot);
            float r = half.y;
            ph = half.y;
            var sk = Cos.Find(skin);
            var ss = sk != null ? (SkinStyle)sk.style : SkinStyle.Theme;
            if (p.shrinkT > 0f) draw.Soft(center, new Vector2(p.Half + 0.3f, 0.4f), new Color(1f, 0.2f, 0.2f, 0.35f + 0.2f * Mathf.Sin(time * 12f)));
            switch (ss)
            {
                case SkinStyle.Shape:
                    draw.Shape(center, half, sk.c1, Draw.SRect, r, sk.border, sk.glow, sk.pat, sk.scale, sk.c2, rot, 1f);
                    break;
                case SkinStyle.Galaxy:
                    draw.Shape(center, half, sk.c1, Draw.SRect, r, sk.border, sk.glow, Pat.None, 0.3f, sk.c2, rot, 0.7f);
                    for (int k = 0; k < 6; k++)
                    {
                        float x = Mathf.Repeat(k * 0.37f + time * 0.15f, 1f) * 2f - 1f;
                        draw.Circle(center + new Vector2(x * p.Half * 0.85f, Mathf.Sin(k * 3.3f) * ph * 0.4f), 0.025f, new Color(1, 1, 1, 0.9f));
                    }
                    break;
                case SkinStyle.Rainbow:
                {
                    string[] rc = { "FF4F4F", "FF9F45", "FFD84A", "4CCB8F", "3FA9F5", "B07CF0" };
                    draw.Shape(center, half, Color.white, Draw.SRect, r, 0f, 0.25f);
                    float seg = p.Half * 2f / 6f;
                    for (int k = 0; k < 6; k++)
                        draw.Shape(center + new Vector2(-p.Half + seg * (k + 0.5f), 0f), new Vector2(seg * 0.5f + 0.005f, ph * 0.98f), H2(rc[k]), Draw.SRect, k == 0 || k == 5 ? r : 0f, 0f, 0f, Pat.None, 0.3f, default, Up, 0.8f);
                    break;
                }
                default:
                {
                    bool fixedFill = t.padFixedFill.a > 0f;
                    var fill = fixedFill ? t.padFixedFill : col;
                    var c2 = fixedFill ? col : t.padBorderW > 0f ? t.padBorder : t.padPatCol;
                    draw.Shape(center, half, fill, Draw.SRect, t.padRadius * ph, t.padBorderW, t.padGlow, t.padPat, t.padPatScale, c2, rot, t.shade);
                    break;
                }
            }
            if (hit > 0f) draw.Shape(center, half, new Color(1f, 1f, 1f, 0.45f * hit), Draw.SRect, t.padRadius * half.y, 0f, 0.25f * hit, rot: rot);
            if (p.sticky > 0)
                draw.Shape(new Vector2(p.x, sd * (Sim.PadY - Sim.PadThick + 0.02f)), new Vector2(p.Half * 0.85f, 0.04f), t.meterFill, Draw.SRect, 0.04f, 0f, 0.2f);
        }

        // ------------------------------------------------------------------ balls and trails
        void DrawBall(Theme t, Vector2 p, float time, int viewer, int owner)
        {
            float r = 0.2f;
            var h = new Vector2(r, r);
            string id = screen != Scr.Play || owner == viewer || (owner < 0 && !split) ? Cos.Look(Cos.Ball) : split ? Pc(4) : "bl_theme";
            var sk = Cos.Find(id);
            if (sk != null && sk.style != (int)BallSkin.Theme) { DrawBallSkin(sk, p, time); return; }
            switch (t.ball)
            {
                case BallStyle.Glow:
                    draw.Soft(p, Vector2.one * 0.65f, A(t.ball2, 0.6f, true));
                    draw.Shape(p, h, t.ballCol, Draw.SRect, r, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    break;
                case BallStyle.Ring:
                case BallStyle.Outline:
                    draw.Shape(p, h, t.ballCol, Draw.SRect, r, 0.05f, 0f, Pat.Sphere, 0.3f, t.ball2, Up);
                    break;
                case BallStyle.Square:
                    draw.Rect(p, h * 0.95f, t.ballCol, 0f);
                    draw.Rect(p + V(-0.06f, 0.06f), h * 0.3f, new Color(1, 1, 1, 0.8f), 0f);
                    break;
                case BallStyle.Pearl:
                    draw.Soft(p, Vector2.one * 0.45f, new Color(1, 1, 1, 0.25f));
                    draw.Shape(p, h, t.ballCol, Draw.SRect, r, 0f, 0f, Pat.Sphere, 0.3f, t.ball2, Up);
                    break;
                case BallStyle.Ghost:
                    draw.Soft(p, Vector2.one * 0.5f, new Color(1, 1, 1, 0.25f));
                    draw.Shape(p, new Vector2(r * 1.05f, r * 1.2f), t.ballCol, Draw.SRect, r, 0f, 0f, Pat.None, 0.3f, default, Up, 0.5f);
                    draw.Shape(p + V(-0.07f, 0.04f), new Vector2(0.035f, 0.05f), t.ball2, Draw.SEllipse);
                    draw.Shape(p + V(0.07f, 0.04f), new Vector2(0.035f, 0.05f), t.ball2, Draw.SEllipse);
                    draw.Shape(p + V(0f, -0.07f), new Vector2(0.04f, 0.03f), t.ball2, Draw.SEllipse);
                    break;
                case BallStyle.Beach:
                    draw.Shape(p, h * 1.15f, t.ballCol, Draw.SRect, r * 1.15f, 0.02f, 0f, Pat.Beach, 0.3f, t.ball2, Up + Time.time * 200f);
                    draw.Circle(p + V(-0.07f, 0.08f), 0.05f, new Color(1, 1, 1, 0.7f));
                    break;
                case BallStyle.Coin:
                    draw.Soft(p, Vector2.one * 0.5f, A(t.ballCol, 0.4f, true));
                    draw.Shape(p, h * 1.1f, t.ballCol, Draw.SRect, r * 1.1f, 0.035f, 0f, Pat.Sphere, 0.3f, new Color(0.85f, 0.6f, 0.1f), Up);
                    draw.Rect(p, new Vector2(0.05f, 0.05f), t.ball2, 0f);
                    break;
                default:
                    draw.Shape(p, h, t.ballCol, Draw.SRect, r, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    break;
            }
        }

        readonly Dictionary<Ball, List<Vector2>> trails = new Dictionary<Ball, List<Vector2>>();
        readonly List<Ball> trailGone = new List<Ball>();

        void UpdateTrails(Sim s)
        {
            trailGone.Clear();
            foreach (var k in trails.Keys) if (!s.balls.Contains(k)) trailGone.Add(k);
            foreach (var k in trailGone) trails.Remove(k);
            foreach (var b in s.balls)
            {
                if (!trails.TryGetValue(b, out var l)) { l = new List<Vector2>(); trails[b] = l; }
                if (b.held) { l.Clear(); continue; }
                if (l.Count > 0 && (l[l.Count - 1] - b.p).sqrMagnitude > 4f) l.Clear();
                l.Add(b.p);
                if (l.Count > 16) l.RemoveAt(0);
            }
        }

        void DrawBallSkin(Cos c, Vector2 p, float time)
        {
            float r = 0.2f;
            var h = new Vector2(r, r);
            switch ((BallSkin)c.style)
            {
                case BallSkin.Sphere:
                    if (c.glow > 0f) draw.Soft(p, Vector2.one * (0.4f + c.glow), A(c.c2, 0.6f, true));
                    draw.Shape(p, h, c.c1, Draw.SRect, r, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    break;
                case BallSkin.Beach:
                    draw.Shape(p, h * 1.1f, c.c1, Draw.SRect, r * 1.1f, 0.02f, 0f, Pat.Beach, 0.3f, c.c2, Up + time * 200f);
                    draw.Circle(p + V(-0.07f, 0.08f), 0.05f, new Color(1, 1, 1, 0.7f));
                    break;
                case BallSkin.Coin:
                    draw.Soft(p, Vector2.one * 0.5f, A(c.c1, 0.4f, true));
                    draw.Shape(p, h * 1.1f, c.c1, Draw.SRect, r * 1.1f, 0.035f, 0f, Pat.Sphere, 0.3f, Mul(c.c1, 0.75f), Up);
                    draw.Rect(p, new Vector2(0.05f, 0.05f), c.c2, 0f);
                    break;
                case BallSkin.Eight:
                    draw.Shape(p, h, c.c1, Draw.SRect, r, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    draw.Circle(p + V(0.03f, 0.04f), 0.09f, c.c2);
                    draw.Shape(p + V(0.03f, 0.04f), new Vector2(0.03f, 0.045f), c.c1, Draw.SEllipse);
                    break;
                case BallSkin.Heart:
                    draw.Shape(p, h * 1.15f, c.c1, Draw.SHeart, 0f, 0f, 0.15f, Pat.None, 0.3f, default, Up, 1f);
                    break;
                case BallSkin.Egg:
                    draw.Shape(p, new Vector2(r * 0.85f, r * 1.1f), c.c1, Draw.SEgg, 0f, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    break;
                case BallSkin.Eye:
                {
                    draw.Shape(p, h, c.c1, Draw.SRect, r, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    var look = V(Mathf.Sin(time * 1.7f) * 0.04f, Mathf.Cos(time * 1.3f) * 0.04f);
                    draw.Circle(p + look, 0.09f, c.c2);
                    draw.Circle(p + look, 0.045f, new Color(0.05f, 0.05f, 0.08f));
                    draw.Circle(p + look + V(-0.025f, 0.03f), 0.018f, Color.white);
                    break;
                }
                case BallSkin.Lined:
                    draw.Shape(p, h, c.c1, Draw.SRect, r, 0f, 0f, c.pat, 0.12f, c.c2, Up + (c.pat == Pat.Ribbon ? 30f : 0f), 1f);
                    break;
                case BallSkin.Star:
                    draw.Soft(p, Vector2.one * 0.45f, A(c.c1, 0.5f, true));
                    draw.Shape(p, h * 1.3f, c.c1, Draw.SStar, 0f, 0f, 0.1f, Pat.None, 0.3f, default, time * 120f, 1f);
                    break;
                case BallSkin.Disco:
                    draw.Shape(p, h, c.c1, Draw.SRect, r, 0f, 0f, Pat.Sphere, 0.3f, default, Up);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 1.047f + time * 2f, tw = Mathf.Abs(Mathf.Sin(time * 6f + k * 1.7f));
                        var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.11f;
                        draw.Rect(q, Vector2.one * 0.025f, A(c.c2, tw, true), 0f);
                        if (tw > 0.9f) draw.Shape(q, Vector2.one * 0.09f, A(Color.white, (tw - 0.9f) * 9f, true), Draw.SStar);
                    }
                    break;
                default:
                    draw.Circle(p, r, c.c1);
                    break;
            }
        }

        void DrawTrail(Ball b, string trail, Theme t, float time)
        {
            var cs = Cos.Find(trail);
            if (cs == null || cs.style == (int)TrailStyle.None) return;
            if (!trails.TryGetValue(b, out var l) || l.Count < 2) return;
            var c1 = cs.c1.a > 0f ? cs.c1 : (t.ballCol == Color.white ? t.textMe : t.ballCol);
            var c2 = cs.c2.a > 0f ? cs.c2 : c1;
            int n = l.Count;
            for (int i = 0; i < n - 1; i++)
            {
                float k = (i + 1f) / n;                // 0 old .. 1 new
                var p = l[i];
                var ci = i % 2 == 0 ? c1 : c2;
                switch ((TrailStyle)cs.style)
                {
                    case TrailStyle.Comet: draw.Circle(p, 0.19f * k, A(c1, 0.55f * k, true)); break;
                    case TrailStyle.Bubbles: if (i % 3 == 0) draw.Shape(p + new Vector2(Mathf.Sin(i * 2.1f) * 0.12f, 0f), Vector2.one * 0.09f * (0.5f + k), new Color(1, 1, 1, 0.05f), Draw.SRect, 0.09f, 0.02f, 0f, Pat.None, 0.3f, A(c1, 0.7f * k, true)); break;
                    case TrailStyle.Pixels: if (i % 2 == 0) draw.Rect(p, Vector2.one * 0.08f * k + Vector2.one * 0.02f, A(t.RowColour(i, 0), 0.9f * k, true), 0f); break;
                    case TrailStyle.Sparkle: if (i % 2 == 0) draw.Shape(p + new Vector2(Mathf.Sin(i * 7.7f + time * 9f), Mathf.Cos(i * 5.3f)) * 0.1f, Vector2.one * 0.1f * k, A(i % 4 == 0 ? c1 : c2, k, true), Draw.SStar, rot: time * 200f); break;
                    case TrailStyle.Stars: if (i % 3 == 0) draw.Shape(p, Vector2.one * 0.16f * k, A(c1, k, true), Draw.SStar, 0f, 0f, 0.1f, rot: i * 30f); break;
                    case TrailStyle.Snow: if (i % 2 == 0) draw.Shape(p + new Vector2(Mathf.Sin(i * 3.3f), Mathf.Cos(i * 2.1f)) * 0.08f, Vector2.one * 0.08f * (0.5f + k), A(c1, k, true), Draw.SStar, rot: time * 90f + i * 20f); break;
                    case TrailStyle.Hearts: if (i % 3 == 0) draw.Shape(p, Vector2.one * 0.14f * k, A(c1, k, true), Draw.SHeart, rot: Up); break;
                    case TrailStyle.Flames:
                    {
                        var d = (l[i + 1] - p).normalized;
                        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
                        draw.Shape(p, new Vector2(0.13f, 0.2f) * (0.4f + k), A(Color.Lerp(c1, c2, k), 0.75f * k, true), Draw.SEgg, 0f, 0f, 0.1f, rot: ang + 180f);
                        break;
                    }
                    case TrailStyle.Rainbow: draw.Circle(p, 0.17f * (0.5f + 0.5f * k), A(Color.HSVToRGB(Mathf.Repeat(i * 0.07f + time * 0.5f, 1f), 0.75f, 1f), 0.8f * k, true)); break;
                    case TrailStyle.Ribbon: draw.Line(p, l[i + 1], 0.06f + 0.14f * k, A(ci, 0.85f * k, true)); break;
                    case TrailStyle.Ghost: if (i % 3 == 0) draw.Circle(p, 0.19f, A(c1, 0.22f * k, true)); break;
                    case TrailStyle.Dots: if (i % 2 == 0) draw.Circle(p, 0.06f + 0.06f * k, A(i % 4 == 0 ? c1 : c2, 0.95f * k, true)); break;
                    case TrailStyle.Petals: if (i % 2 == 0) draw.Shape(p + new Vector2(Mathf.Sin(i * 4.1f), Mathf.Cos(i * 2.7f)) * 0.1f, new Vector2(0.07f, 0.04f) * (0.6f + k), A(ci, k, true), Draw.SEllipse, rot: time * 150f + i * 40f); break;
                }
            }
        }

        // ------------------------------------------------------------------ particles
        void DrawParticles()
        {
            foreach (var q in particles)
            {
                float k = q.life / q.max, a = 1f - k;
                var c = q.c; c.a *= a;
                float rot = q.rot + q.spin * q.life;
                switch (q.style)
                {
                    case 1: draw.Shape(q.p, new Vector2(q.size * 1.4f, q.size * 0.6f), c, Draw.SRect, 0f, rot: rot); break;
                    case 2: draw.Shape(q.p, Vector2.one * q.size * 1.8f, c, Draw.SStar, 0f, 0f, 0.05f, rot: rot); break;
                    case 3: draw.Shape(q.p, Vector2.one * q.size * 1.6f, c, Draw.SHeart, rot: Up); break;
                    case 4: draw.Line(q.p, q.p - q.v * 0.05f, 0.03f, c); draw.Soft(q.p, Vector2.one * 0.12f, A(c, c.a * 0.6f, true)); break;
                    case 5: draw.Shape(q.p, Vector2.one * q.size * 1.5f, new Color(1, 1, 1, 0.04f * a), Draw.SRect, q.size * 1.5f, 0.02f, 0f, Pat.None, 0.3f, c); break;
                    case 6: draw.Soft(q.p, Vector2.one * q.size * 3f, A(c, c.a * 0.5f, true)); draw.Circle(q.p, q.size * 0.6f, c); break;
                    case 7: // ring flash
                    {
                        float r = 0.2f + k * 0.9f;
                        draw.Shape(q.p, Vector2.one * r, new Color(0, 0, 0, 0), Draw.SRect, r, 0.05f * a, 0f, Pat.None, 0.3f, c);
                        break;
                    }
                    case 8: draw.Shape(q.p, new Vector2(q.size * 1.3f, q.size * 0.7f), c, Draw.SEllipse, rot: rot); break;
                    case 9: draw.Shape(q.p, Vector2.one * q.size * 1.5f, c, Draw.SStar, rot: rot); break;
                    case 10: draw.Shape(q.p, Vector2.one * q.size * 1.3f, c, Draw.SRect, q.size * 1.3f, q.size * 0.3f, 0.05f, Pat.None, 0.3f, Mul(c, 0.7f), 0f, 1f); break;
                    case 11: draw.Rect(q.p, Vector2.one * q.size * 1.1f, c, 0f); break;
                    case 12: case 13: case 14: case 15: case 16: case 17: DrawFxParticle(q, k, a, c, rot); break;
                    default: draw.Shape(q.p, new Vector2(q.size, q.size), c, Draw.SRect, q.size * 0.3f, rot: rot); break;
                }
            }
        }
    }
}
