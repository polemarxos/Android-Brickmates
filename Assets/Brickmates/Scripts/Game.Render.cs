using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    /// <summary>Draws the playfield in the current theme (bricks, paddles, balls, gifts, decorations).</summary>
    public partial class Game
    {
        struct Label { public Vector2 world; public string text; public Color col; public int size; }
        readonly List<Label> labels = new List<Label>();
        static readonly Color Steel = new Color(0.55f, 0.57f, 0.63f);

        // view space: x to the right and y up as the viewer sees it (the joined phone sees the field upside down)
        bool flipView;
        Vector2 V(float x, float y) => flipView ? new Vector2(-x, -y) : new Vector2(x, y);

        void RenderWorld(Sim s, int viewer)
        {
            labels.Clear();
            var t = th;
            flipView = screen == Scr.Play && viewer == 1;
            float fv = FieldHalfView;
            float hvw = cam.orthographicSize * cam.aspect + 0.5f;
            float time = Time.time;

            Decorations(t, fv, hvw, time);

            // twin links
            for (int k = 0; k < s.bricks.Count; k++)
            {
                var b = s.bricks[k];
                if (b.kind != Brick.Twin || !b.Alive || b.twin < k) continue;
                var o = s.bricks[b.twin];
                if (!o.Alive) continue;
                bool armed = b.armed > 0f || o.armed > 0f;
                var lc = armed ? new Color(1f, 1f, 1f, 0.85f) : new Color(t.dim.r, t.dim.g, t.dim.b, 0.35f);
                draw.Line(new Vector2(b.x + Level.BrickHalf.x, b.y), new Vector2(o.x - Level.BrickHalf.x, o.y), armed ? 0.06f : 0.035f, lc);
            }

            // bricks
            for (int k = 0; k < s.bricks.Count; k++)
            {
                var b = s.bricks[k];
                if (!b.Alive) continue;
                DrawBrick(t, b, time);
            }

            // boss
            if (s.boss && s.bossHp > 0)
            {
                var bc = new Vector2(s.bossX, 0f);
                var col = t.RowColour(2, 0);
                draw.Shape(bc, Sim.BossHalf, col, Draw.SRect, 0.25f, 0.07f, 0.35f, Pat.None, 0.3f, Color.white);
                for (int e = -1; e <= 1; e += 2)
                {
                    var eye = bc + V(e * 0.45f, 0.05f);
                    draw.Circle(eye, 0.17f, Color.white);
                    draw.Circle(eye + V(0, -0.03f), 0.08f, new Color(0.1f, 0.08f, 0.12f));
                }
                float f = s.bossHp / (float)Mathf.Max(1, s.bossMax);
                var hb = bc + V(0f, Sim.BossHalf.y + 0.28f);
                draw.Rect(hb, new Vector2(Sim.BossHalf.x, 0.07f), new Color(0, 0, 0, 0.45f), 0.07f);
                float w = Sim.BossHalf.x * f;
                draw.Rect(hb + V(-(Sim.BossHalf.x - w), 0f), new Vector2(w, 0.07f), t.meterFill, 0.07f);
            }

            // gifts
            foreach (var g in s.gifts)
            {
                var half = new Vector2(0.62f, 0.21f);
                float bw = t.giftBorder.a > 0f ? 0.04f : 0f;
                draw.Shape(g.p, half, t.giftBg, Draw.SRect, t.giftSquare ? 0.03f : 0.21f, bw, 0f, Pat.None, 0.3f, t.giftBorder);
                labels.Add(new Label { world = g.p, text = Gift.Names[g.type], col = t.giftText, size = 26 });
            }

            // paddles
            for (int i = 0; i < 2; i++)
            {
                var p = s.pad[i];
                float sd = Sim.PadSide(i);
                var col = i == viewer ? t.padMe : t.padPartner;
                var center = new Vector2(p.x, sd * (Sim.PadY - Sim.PadThick + t.padH));
                var half = new Vector2(p.Half, t.padH);
                bool fixedFill = t.padFixedFill.a > 0f;
                var fill = fixedFill ? t.padFixedFill : col;
                var c2 = fixedFill ? col : t.padBorderW > 0f ? t.padBorder : t.padPatCol;
                float glow = t.padGlow;
                float rot = t.padTilt ? (i == 0 ? 1.2f : -1f) : 0f;
                draw.Shape(center, half, fill, Draw.SRect, t.padRadius * t.padH, t.padBorderW, glow, t.padPat, t.padPatScale, c2, rot);
                if (p.sticky > 0)
                    draw.Rect(new Vector2(p.x, sd * (Sim.PadY - Sim.PadThick + 0.02f)), new Vector2(p.Half * 0.85f, 0.035f), new Color(t.meterFill.r, t.meterFill.g, t.meterFill.b, 0.9f), 0.035f);
            }

            // particles
            foreach (var q in particles)
            {
                float a = 1f - q.life / q.max;
                var c = q.c; c.a *= a;
                draw.Rect(q.p, new Vector2(q.size, q.size), c, t.bRadius > 0f ? q.size * 0.4f : 0f);
            }

            // balls
            foreach (var b in s.balls)
            {
                if (b.super > 0f) draw.Shape(b.p, new Vector2(Sim.BallR * 1.1f, Sim.BallR * 1.1f), t.meterFill, Draw.SRect, Sim.BallR * 1.1f, 0f, 0.7f);
                DrawBall(t, b.p, time);
                // aim hint while you hold the ball
                if (b.held && screen == Scr.Play && b.holder == viewer)
                {
                    float dir = -Sim.PadSide(b.holder);
                    for (int d = 1; d <= 5; d++)
                        draw.Circle(b.p + new Vector2(0f, dir * d * 0.45f), 0.05f, new Color(t.dim.r, t.dim.g, t.dim.b, 0.55f - d * 0.08f));
                }
            }
        }

        void DrawBrick(Theme t, Brick b, float time)
        {
            var pos = new Vector2(b.x, b.y);
            if (b.kind == Brick.Steel)
            {
                draw.Shape(pos, Level.BrickHalf, Steel, Draw.SRect, 0.05f, 0f, 0f, Pat.Bevel, 0.07f);
                draw.Circle(pos + new Vector2(-0.3f, 0f), 0.04f, new Color(0.35f, 0.36f, 0.42f));
                draw.Circle(pos + new Vector2(0.3f, 0f), 0.04f, new Color(0.35f, 0.36f, 0.42f));
                return;
            }
            var col = t.RowColour(b.row, b.col);
            if (b.flash > 0f) col = Color.Lerp(col, Color.white, b.flash / 0.15f * 0.6f);
            if (b.kind == Brick.Twin && b.armed > 0f) col = Color.Lerp(col, Color.white, 0.35f + 0.25f * Mathf.Sin(time * 20f));
            float rot = 0f;
            if (t.bTilt) rot = ((b.col * 7 + b.row * 3) % 7 - 3) * 0.6f;

            switch (t.bShape)
            {
                case BrickShape.Heart:
                    draw.Shape(pos + new Vector2(0f, 0.02f), new Vector2(0.3f, 0.25f), col, Draw.SHeart, 0f, 0f, 0f, Pat.None, 0.3f, default, flipView ? 180f : 0f);
                    break;
                case BrickShape.Egg:
                {
                    int fancy = (b.row * 5 + b.col * 3) % 5 == 2 ? (b.col + b.row) % 3 : -1;
                    var fill = fancy >= 0 ? Theme.EasterFancy[fancy, 0] : col;
                    var c2 = fancy >= 0 ? Theme.EasterFancy[fancy, 1] : Color.white;
                    draw.Shape(pos, new Vector2(0.22f, 0.43f), fill, Draw.SEgg, 0f, 0f, 0f, fancy >= 0 ? Pat.HStripes : Pat.None, 0.16f, c2, 90f);
                    // a little shine
                    draw.Shape(pos + new Vector2(-0.18f, 0.08f), new Vector2(0.07f, 0.035f), new Color(1f, 1f, 1f, 0.35f), Draw.SEllipse);
                    break;
                }
                case BrickShape.Pumpkin:
                    draw.Rect(pos + V(0f, 0.22f), new Vector2(0.035f, 0.07f), new Color(0.24f, 0.48f, 0.18f), 0.03f);
                    draw.Shape(pos, new Vector2(0.45f, 0.22f), col, Draw.SEllipse, 0f, 0f, 0f, Pat.None);
                    draw.Shape(pos, new Vector2(0.16f, 0.21f), new Color(0f, 0f, 0f, 0.12f), Draw.SEllipse);
                    break;
                case BrickShape.Lantern:
                    draw.Rect(pos + new Vector2(0f, 0.2f), new Vector2(0.22f, 0.035f), t.bBorder, 0.03f);
                    draw.Rect(pos + new Vector2(0f, -0.2f), new Vector2(0.22f, 0.035f), t.bBorder, 0.03f);
                    draw.Shape(pos, new Vector2(0.45f, 0.19f), col, Draw.SEllipse, 0f, t.bBorderW, 0f, Pat.None, 0.3f, t.bBorder);
                    break;
                default:
                {
                    bool fixedFill = t.bFixedFill.a > 0f;
                    var fill = fixedFill ? t.bFixedFill : col;
                    Color c2 = fixedFill ? col : t.bBorderW > 0f ? t.bBorder : t.bPatCol;
                    if (b.flash > 0f && fixedFill) fill = Color.Lerp(fill, col, b.flash / 0.15f);
                    draw.Shape(pos, Level.BrickHalf, fill, Draw.SRect, t.bRadius, t.bBorderW, t.bGlow, t.bPat, t.bPatScale, c2, rot);
                    break;
                }
            }
            // tough bricks have an inner ring until their first hit
            if (b.kind == Brick.Tough && b.hp >= 2)
                draw.Shape(pos, Level.BrickHalf - new Vector2(0.1f, 0.075f), new Color(0, 0, 0, 0), Draw.SRect, Mathf.Max(0f, t.bRadius - 0.05f), 0.035f, 0f, Pat.None, 0.3f, new Color(1f, 1f, 1f, 0.75f), rot);
            if (b.kind == Brick.Twin)
                draw.Circle(pos, 0.07f, new Color(1f, 1f, 1f, 0.85f));
        }

        void DrawBall(Theme t, Vector2 p, float time)
        {
            float r = Sim.BallR;
            var h = new Vector2(r, r);
            switch (t.ball)
            {
                case BallStyle.Glow:
                    draw.Shape(p, h, t.ball2, Draw.SRect, r, 0f, 0.5f);
                    draw.Circle(p, r * 0.85f, t.ballCol);
                    break;
                case BallStyle.Ring:
                case BallStyle.Outline:
                    draw.Shape(p, h, t.ballCol, Draw.SRect, r, 0.05f, 0f, Pat.None, 0.3f, t.ball2);
                    break;
                case BallStyle.Square:
                    draw.Rect(p, h, t.ballCol, 0f);
                    break;
                case BallStyle.Pearl:
                    draw.Shape(p, h, t.ballCol, Draw.SRect, r, 0f, 0f, Pat.Shade, r * 0.7f, t.ball2);
                    draw.Circle(p + V(-0.05f, 0.05f), 0.04f, new Color(1, 1, 1, 0.9f));
                    break;
                case BallStyle.Ghost:
                    draw.Shape(p, new Vector2(r * 1.05f, r * 1.2f), t.ballCol, Draw.SRect, r, 0f, 0.25f);
                    draw.Circle(p + V(-0.06f, 0.04f), 0.035f, t.ball2);
                    draw.Circle(p + V(0.06f, 0.04f), 0.035f, t.ball2);
                    break;
                case BallStyle.Beach:
                    draw.Shape(p, h * 1.15f, t.ballCol, Draw.SRect, r * 1.15f, 0.02f, 0f, Pat.Beach, 0.3f, t.ball2);
                    break;
                case BallStyle.Coin:
                    draw.Shape(p, h * 1.1f, t.ballCol, Draw.SRect, r * 1.1f, 0.03f, 0.15f, Pat.None, 0.3f, new Color(0.85f, 0.6f, 0.1f));
                    draw.Rect(p, new Vector2(0.05f, 0.05f), t.ball2, 0f);
                    break;
                default:
                    draw.Circle(p, r, t.ballCol);
                    break;
            }
        }

        void Decorations(Theme t, float fv, float hvw, float time)
        {
            switch (t.deco)
            {
                case Deco.Frame:
                    draw.Rect(new Vector2(-Sim.HalfW - 0.1f, 0f), new Vector2(0.1f, fv + 2f), t.decoCol);
                    draw.Rect(new Vector2(Sim.HalfW + 0.1f, 0f), new Vector2(0.1f, fv + 2f), t.decoCol);
                    break;
                case Deco.Ruled:
                    for (float y = -fv - 1f; y < fv + 1f; y += 0.5f)
                        draw.Rect(V(0f, y), new Vector2(hvw, 0.014f), t.decoCol);
                    draw.Rect(V(-Sim.HalfW + 0.35f, 0f), new Vector2(0.022f, fv + 2f), t.decoCol2);
                    break;
                case Deco.Bubbles:
                    for (int i = 0; i < 9; i++)
                    {
                        float x = Mathf.Sin(i * 12.9898f) * 4f, r = 0.07f + (i % 3) * 0.05f;
                        float y = Mathf.Repeat(i * 3.7f + time * (0.25f + (i % 3) * 0.1f), 2f * fv + 2f) - fv - 1f;
                        draw.Shape(V(x + Mathf.Sin(time + i) * 0.1f, y), new Vector2(r, r), new Color(0, 0, 0, 0), Draw.SRect, r, 0.018f, 0f, Pat.None, 0.3f, t.decoCol);
                    }
                    break;
                case Deco.Lava:
                    foreach (int sd in new[] { -1, 1 })
                    {
                        draw.Rect(new Vector2(0f, sd * (Sim.PadY + 1.05f)), new Vector2(hvw, 0.6f), t.decoCol);
                        draw.Shape(new Vector2(0f, sd * (Sim.PadY + 0.45f)), new Vector2(hvw, 0.025f), t.decoCol2, Draw.SRect, 0f, 0f, 0.5f);
                    }
                    break;
                case Deco.Snow:
                    for (int i = 0; i < 34; i++)
                    {
                        float x = Mathf.Sin(i * 78.233f) * hvw;
                        float y = fv + 1f - Mathf.Repeat(i * 1.37f + time * (0.35f + (i % 4) * 0.08f), 2f * fv + 2f);
                        draw.Circle(V(x + Mathf.Sin(time * 0.8f + i) * 0.25f, y), 0.035f + (i % 3) * 0.012f, t.decoCol);
                    }
                    break;
                case Deco.Grass:
                    draw.Shape(V(0f, -(Sim.PadY + 0.7f)), new Vector2(hvw, 0.32f), t.decoCol, Draw.SRect, 0f, 0f, 0f, Pat.VStripes, 0.24f, t.decoCol2);
                    break;
                case Deco.Moon:
                    draw.Shape(V(3.0f, fv - 1.6f), new Vector2(0.55f, 0.55f), t.decoCol, Draw.SRect, 0.55f, 0f, 0.6f);
                    break;
                case Deco.SunSand:
                    draw.Shape(V(-3.0f, fv - 1.5f), new Vector2(0.6f, 0.6f), t.decoCol, Draw.SRect, 0.6f, 0f, 0.5f);
                    draw.Rect(V(0f, -(Sim.PadY + 0.95f)), new Vector2(hvw, 0.55f), t.decoCol2);
                    draw.Rect(V(0f, -(Sim.PadY + 0.42f)), new Vector2(hvw, 0.05f), Color.white);
                    break;
            }
        }
    }
}
