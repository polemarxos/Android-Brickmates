using UnityEngine;

namespace Brickmates
{
    /// <summary>
    /// Power-up badges: a capsule with a symbol on it (no words), used for falling gifts, the HUD chips
    /// and the gift that flies into the HUD when caught. Symbols are drawn in a -1..1 box, y down.
    /// </summary>
    public partial class Game
    {
        public static readonly Color[] GiftCol =
        {
            H2("3DBE6E"), H2("9BC53D"), H2("3FA9F5"), H2("8E5CF0"), H2("E53950"), H2("FF7A1F"),
            H2("4A4A5C"), H2("2F80ED"), H2("E8A928"), H2("1FB5C9"), H2("D63AA0"), H2("E53935"),
        };

        Vector2 icC; float icS;
        Vector2 IP(float x, float y) => icC + V(x * icS, -y * icS);
        void IRect(float x, float y, float w, float h, float r, Color c, float rot = 0f) =>
            draw.Shape(IP(x, y), new Vector2(w * 0.5f * icS, h * 0.5f * icS), c, Draw.SRect, r * icS, rot: Up + rot);
        void ICirc(float x, float y, float r, Color c) => draw.Circle(IP(x, y), r * icS, c);
        void IRing(float x, float y, float r, float w, Color c) =>
            draw.Shape(IP(x, y), Vector2.one * (r + w * 0.5f) * icS, new Color(0, 0, 0, 0), Draw.SRect, (r + w * 0.5f) * icS, w * icS, 0f, Pat.None, 0.3f, c);
        void ILine(float x0, float y0, float x1, float y1, float w, Color c) => draw.Line(IP(x0, y0), IP(x1, y1), w * icS, c);
        void IStar(float x, float y, float r, Color c, float rot = 0f) => draw.Shape(IP(x, y), Vector2.one * r * icS, c, Draw.SStar, rot: Up + rot);

        /// <summary>A triangle with its tip at (x1,y1) pointing from (x0,y0).</summary>
        void ITri(float x0, float y0, float x1, float y1, float half, Color c)
        {
            var a = IP(x0, y0); var b = IP(x1, y1);
            var d = b - a;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
            draw.Shape((a + b) * 0.5f, new Vector2(half * icS, d.magnitude * 0.5f), c, Draw.STri, rot: ang);
        }

        void IArrow(float x0, float y, float x1, float head, float thick, Color c)
        {
            float d = Mathf.Sign(x1 - x0);
            ILine(x0, y, x1 - d * head * 0.9f, y, thick, c);
            ITri(x1 - d * head, y, x1, y, head * 0.8f, c);
        }

        /// <summary>The white symbol of a power-up. c = the badge colour (for details cut into the symbol).</summary>
        void GiftSymbol(int type, Vector2 at, float scale, Color c)
        {
            icC = at; icS = scale;
            var W = Color.white;
            var dark = Mul(c, 0.55f); dark.a = 1f;
            switch (type)
            {
                case Gift.Wide:
                    IRect(0f, 0.24f, 1.24f, 0.26f, 0.13f, W);
                    IArrow(-0.12f, -0.32f, -0.8f, 0.24f, 0.14f, W);
                    IArrow(0.12f, -0.32f, 0.8f, 0.24f, 0.14f, W);
                    break;
                case Gift.Shrink:
                    IRect(0f, 0f, 0.52f, 0.28f, 0.14f, W);
                    IArrow(-0.94f, 0f, -0.36f, 0.25f, 0.15f, W);
                    IArrow(0.94f, 0f, 0.36f, 0.25f, 0.15f, W);
                    break;
                case Gift.Sticky:
                    IRect(0f, 0.13f, 1.5f, 0.26f, 0.13f, W);
                    ICirc(0f, -0.36f, 0.34f, W);
                    float[] dx = { -0.5f, -0.12f, 0.3f, 0.6f }, dl = { 0.3f, 0.55f, 0.38f, 0.22f };
                    for (int i = 0; i < 4; i++) IRect(dx[i], 0.2f + dl[i] * 0.5f, 0.19f, dl[i], 0.095f, W);
                    break;
                case Gift.Slow:
                    IRect(0.02f, 0.385f, 1.55f, 0.15f, 0.075f, W);
                    ICirc(0.12f, -0.05f, 0.42f, W);
                    IRing(0.12f, -0.05f, 0.24f, 0.07f, c);
                    ICirc(0.12f, -0.05f, 0.07f, c);
                    ILine(-0.6f, 0.3f, -0.72f, -0.12f, 0.07f, W);
                    ILine(-0.6f, 0.3f, -0.55f, -0.14f, 0.07f, W);
                    ICirc(-0.72f, -0.14f, 0.07f, W);
                    ICirc(-0.55f, -0.16f, 0.07f, W);
                    break;
                case Gift.Multi:
                    ICirc(0f, -0.38f, 0.26f, W);
                    ICirc(-0.38f, 0.3f, 0.26f, W);
                    ICirc(0.38f, 0.3f, 0.26f, W);
                    break;
                case Gift.Laser:
                    IRect(0f, 0.58f, 1.5f, 0.26f, 0.13f, W);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        IRect(e * 0.45f, 0.34f, 0.26f, 0.3f, 0.05f, W);
                        draw.Soft(IP(e * 0.45f, -0.25f), new Vector2(0.24f, 0.55f) * icS, new Color(1f, 1f, 0.8f, 0.45f));
                        IRect(e * 0.45f, -0.22f, 0.2f, 0.78f, 0.1f, W);
                    }
                    IStar(-0.18f, -0.84f, 0.12f, W); IStar(0.02f, -0.7f, 0.1f, W); IStar(0.2f, -0.88f, 0.12f, W);
                    break;
                case Gift.Fire:
                    draw.Shape(IP(0.08f, 0.02f), new Vector2(0.52f, 0.6f) * icS, W, Draw.SEgg, rot: Up);
                    ITri(0.0f, -0.25f, 0.42f, -0.95f, 0.24f, W);
                    ITri(-0.2f, -0.2f, -0.32f, -0.78f, 0.18f, W);
                    ICirc(0.12f, 0.22f, 0.3f, Color.Lerp(c, W, 0.45f));
                    break;
                case Gift.Bomb:
                    ICirc(-0.08f, 0.15f, 0.56f, W);
                    IRect(0.3f, -0.42f, 0.3f, 0.24f, 0.05f, W, -30f);
                    ILine(0.36f, -0.5f, 0.58f, -0.76f, 0.08f, W);
                    IStar(0.64f, -0.82f, 0.22f, new Color(1f, 0.85f, 0.3f));
                    ICirc(-0.27f, -0.05f, 0.13f, Color.Lerp(c, W, 0.3f));
                    break;
                case Gift.Shield:
                    IRect(0f, -0.32f, 1.3f, 0.72f, 0.16f, W);
                    draw.Shape(IP(0f, 0.36f), new Vector2(0.65f, 0.48f) * icS, W, Draw.STri, rot: Up + 180f);
                    ILine(-0.26f, 0.0f, -0.05f, 0.22f, 0.12f, c);
                    ILine(-0.05f, 0.22f, 0.3f, -0.22f, 0.12f, c);
                    break;
                case Gift.Double:
                    IStar(-0.3f, 0.12f, 0.6f, new Color(1f, 1f, 1f, 0.55f));
                    IStar(0.22f, -0.02f, 0.74f, dark);
                    IStar(0.22f, -0.02f, 0.62f, W);
                    IStar(-0.7f, -0.62f, 0.14f, W); IStar(0.78f, 0.62f, 0.12f, W);
                    break;
                case Gift.Aim:
                    IRing(0f, 0f, 0.52f, 0.11f, W);
                    ILine(0.28f, 0f, 0.84f, 0f, 0.11f, W); ILine(-0.28f, 0f, -0.84f, 0f, 0.11f, W);
                    ILine(0f, 0.28f, 0f, 0.84f, 0.11f, W); ILine(0f, -0.28f, 0f, -0.84f, 0.11f, W);
                    ICirc(0f, 0f, 0.12f, W);
                    break;
                case Gift.Magnet:
                    for (int k = 0; k < 8; k++)
                    {
                        float a0 = Mathf.PI + k * Mathf.PI / 8f, a1 = a0 + Mathf.PI / 8f;
                        ILine(Mathf.Cos(a0) * 0.42f, -0.05f + Mathf.Sin(a0) * 0.42f, Mathf.Cos(a1) * 0.42f, -0.05f + Mathf.Sin(a1) * 0.42f, 0.32f, W);
                    }
                    for (int e = -1; e <= 1; e += 2)
                    {
                        IRect(e * 0.42f, 0.1f, 0.32f, 0.32f, 0f, W);
                        IRect(e * 0.42f, 0.4f, 0.32f, 0.28f, 0.03f, Mul(c, 0.5f));
                    }
                    break;
            }
        }

        /// <summary>
        /// A power-up capsule: thickness, cast shadow, glossy face, white rim (hazard stripes on Shrink) and symbol.
        /// r = half height (the capsule is 1.8 times as wide). squeeze scales the width (for the flying turn).
        /// </summary>
        void GiftCoin(int type, Vector2 at, float r, float alpha = 1f, float squeeze = 1f, bool shadow = true)
        {
            var c = GiftCol[Mathf.Clamp(type, 0, GiftCol.Length - 1)];
            bool bad = type == Gift.Shrink;
            float sq = Mathf.Max(0.15f, Mathf.Abs(squeeze));
            var half = new Vector2(r * 1.8f * sq, r);
            float rad = Mathf.Min(half.x, half.y);
            if (shadow) draw.Shape(at + V(0.14f, -0.2f), half, new Color(0, 0, 0, 0.32f * alpha), Draw.SRect, rad, 0f, 0.12f);
            draw.Soft(at, half * 2.1f, A(c, 0.32f * alpha, true));
            // thickness: darker copies below the face
            for (int k = 3; k >= 1; k--)
                draw.Shape(at + V(0f, -0.03f * k), half, A(Mul(c, 0.35f + 0.08f * (3 - k)), alpha, true), Draw.SRect, rad);
            // rim
            if (bad) draw.Shape(at, half, A(new Color(0.3f, 0.03f, 0.03f), alpha, true), Draw.SRect, rad, 0f, 0f, Pat.Diag, r * 0.3f, new Color(1f, 0.8f, 0.1f, 1f), Up);
            else draw.Shape(at, half, A(new Color(0.92f, 0.93f, 0.97f), alpha, true), Draw.SRect, rad, 0f, 0f, Pat.None, 0.3f, default, Up, 1f);
            var inner = half - Vector2.one * r * 0.14f;
            draw.Shape(at, inner, A(c, alpha, true), Draw.SRect, Mathf.Min(inner.x, inner.y), 0f, 0f, Pat.None, 0.3f, default, Up, 1.2f);
            if (sq > 0.35f && alpha > 0.05f)
            {
                GiftSymbol(type, at, r * 0.74f * Mathf.Min(1f, sq * 1.4f), c);
                draw.Soft(at + V(-half.x * 0.55f, r * 0.45f), new Vector2(r * 0.5f, r * 0.22f), new Color(1f, 1f, 1f, 0.6f * alpha));
            }
        }
    }
}
