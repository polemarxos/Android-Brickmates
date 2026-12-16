using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Brickmates
{
    public enum BrickShape { Rect, Heart, Egg, Pumpkin, Lantern }
    public enum Pat { None = 0, Diag = 1, Ribbon = 2, HStripes = 3, VStripes = 4, Bevel = 5, Beach = 6, Shade = 7, Face = 8, Sphere = 9, Studs = 10 }
    public enum BallStyle { Plain, Glow, Ring, Outline, Square, Pearl, Ghost, Beach, Coin }
    public enum LifeIcon { Dot, Heart, Star, Egg, Flame, Coin, Pumpkin, Pearl }
    public enum Deco { None, Frame, Ruled, Bubbles, Lava, Snow, Grass, Moon, SunSand, Grid, Bokeh, Stars, Hearts, Lanterns, Candy, Petals, Space, Jungle, Aurora, Leaves, Toy }

    /// <summary>One look for the whole game (colours, shapes, fonts). Each player picks their own.</summary>
    public class Theme
    {
        public string id, name, font, levelWord = "Level";
        public Fest fest = Fest.None;
        public Color bg2;                      // background colour at the two ends of the field (centre = bg)
        public float shade = 1f;               // how much light and gloss on bricks and paddles
        public Color bg, hudMe, hudPartner, lineMe, linePartner;
        public float lineW;
        public Color textMe, textPartner, dim, meterBg, meterFill;
        public Color[] rows;
        public bool cellColours;               // colour by (row + column) instead of by row

        public BrickShape bShape = BrickShape.Rect;
        public float bRadius = 0.08f, bBorderW, bGlow, bPatScale = 0.3f;
        public Color bBorder;
        public Color bFixedFill;               // a > 0: every brick this colour, row colour goes to the border and glow
        public Pat bPat = Pat.None;
        public Color bPatCol = Color.white;
        public bool bTilt;

        public Color padMe, padPartner, padPatCol = Color.white, padBorder, padFixedFill;
        public float padH = 0.13f, padRadius = 1f, padGlow, padBorderW, padPatScale = 0.3f;
        public Pat padPat = Pat.None;
        public bool padTilt;

        public BallStyle ball = BallStyle.Plain;
        public Color ballCol = Color.white, ball2 = Color.white;

        public Color giftBg, giftText, giftBorder;
        public bool giftSquare;
        public LifeIcon life = LifeIcon.Dot;
        public Color lifeCol;
        public Deco deco = Deco.None;
        public Color decoCol, decoCol2;

        public Color RowColour(int row, int col) => rows[((cellColours ? row + col : row) % rows.Length + rows.Length) % rows.Length];

        static Color H(string h)
        {
            ColorUtility.TryParseHtmlString(h[0] == '#' ? h : "#" + h, out var c);
            return c;
        }
        static Color H(string h, float a) { var c = H(h); c.a = a; return c; }
        static Color[] Hs(params string[] h) { var r = new Color[h.Length]; for (int i = 0; i < h.Length; i++) r[i] = H(h[i]); return r; }

        public bool Usable => custom || fest == Fest.None || Save.EventThemeOwned(fest) || Festival.Current == fest;

        public static readonly Theme[] All =
        {
            new Theme
            {
                id = "neon", bg2 = H("1E0B40"), shade = 0.55f, deco = Deco.Grid, decoCol = H("FF4FD0"), decoCol2 = H("22E3FF"), name = "Neon glow", font = "Orbitron", levelWord = "LVL",
                bg = H("0A0A18"), hudMe = H("0A0A18"), hudPartner = H("0A0A18"), lineMe = H("2A2950"), linePartner = H("2A2950"), lineW = 3,
                textMe = H("22E3FF"), textPartner = H("FF4FD0"), dim = H("A9A6D9"), meterBg = H("24234A"), meterFill = H("FFD84F"),
                rows = Hs("FF4FD0", "B25CFF", "5C7CFF", "22E3FF", "7CFF6B", "FFD84F"),
                bRadius = 0.06f, bGlow = 0.2f,
                padMe = H("22E3FF"), padPartner = H("FF4FD0"), padH = 0.1f, padGlow = 0.35f,
                ball = BallStyle.Glow, ballCol = Color.white, ball2 = H("22E3FF"),
                giftBg = H("0A0A18"), giftText = H("7CFF6B"), giftBorder = H("7CFF6B"),
                life = LifeIcon.Dot, lifeCol = H("FF4F6E"),
            },
            new Theme
            {
                id = "pastel", bg2 = H("FFE1EC"), shade = 0.8f, deco = Deco.Bokeh, name = "Cute pastel", font = "Baloo2",
                bg = H("FFF6EC"), hudMe = H("E2F5EC"), hudPartner = H("FFE7D6"),
                textMe = H("2F7A5A"), textPartner = H("C2562B"), dim = H("6E5A7E"), meterBg = H("FFFFFF"), meterFill = H("F7C948"),
                rows = Hs("F7B2C4", "C9B6F2", "A8C8F7", "9FE0D0", "C8E89A", "FFD98A"),
                bRadius = 0.17f, bPat = Pat.Shade, bPatScale = 0.07f, bPatCol = H("3B2E4A"),
                padMe = H("8FD9B6"), padPartner = H("FFB38A"), padH = 0.17f, padPat = Pat.Face, padPatCol = H("3B2E4A"),
                ball = BallStyle.Ring, ballCol = Color.white, ball2 = H("3B2E4A"),
                giftBg = Color.white, giftText = H("2F7A5A"), giftBorder = H("8FD9B6"),
                life = LifeIcon.Heart, lifeCol = H("F28CA8"),
            },
            new Theme
            {
                id = "pixel", bg2 = H("2E2556"), shade = 0f, name = "Pixel retro", font = "PressStart2P", levelWord = "LV",
                bg = H("1C1A2E"), hudMe = H("2A2744"), hudPartner = H("2A2744"),
                textMe = H("4AC8FF"), textPartner = H("FF7A9C"), dim = H("B9B4D6"), meterBg = H("4A4668"), meterFill = H("FFCD4A"),
                rows = Hs("E8455A", "F08A3E", "F2C94C", "4FBF6B", "3E8EDE", "8A5ED6"),
                bRadius = 0f, bPat = Pat.Bevel, bPatScale = 0.07f,
                padMe = H("4AC8FF"), padPartner = H("FF7A9C"), padH = 0.15f, padRadius = 0f, padPat = Pat.Bevel, padPatScale = 0.06f,
                ball = BallStyle.Square, ballCol = H("F4F1E8"),
                giftBg = H("3FBF6B"), giftText = H("0F2A18"), giftSquare = true,
                life = LifeIcon.Heart, lifeCol = H("FF5A6E"),
                deco = Deco.Stars, decoCol = H("F4F1E8"), decoCol2 = H("4AC8FF"),
            },
            new Theme
            {
                id = "notebook", bg2 = H("EFE8D3"), shade = 0.3f, name = "Notebook doodle", font = "PatrickHand", levelWord = "page",
                bg = H("FBF8EF"), hudMe = H("FBF8EF"), hudPartner = H("FBF8EF"), lineMe = H("C9D7EE"), linePartner = H("C9D7EE"), lineW = 3,
                textMe = H("1F6B8A"), textPartner = H("B3402F"), dim = H("4A5680"), meterBg = H("E6E1D3"), meterFill = H("2B3A67"),
                rows = Hs("F6B9A8", "F9D88B", "C5E3A6", "A8D8E8", "C9B8E8", "F5C2D8"),
                bRadius = 0.08f, bBorderW = 0.045f, bBorder = H("2B3A67"), bTilt = true,
                padMe = H("A8D8E8"), padPartner = H("F6B9A8"), padH = 0.16f, padRadius = 0.12f, padBorderW = 0.05f, padBorder = H("2B3A67"), padTilt = true,
                ball = BallStyle.Outline, ballCol = H("FFE27A"), ball2 = H("2B3A67"),
                giftBg = H("FBF8EF"), giftText = H("2E6E47"), giftBorder = H("3C8A5A"),
                life = LifeIcon.Heart, lifeCol = H("F2A0A0"),
                deco = Deco.Ruled, decoCol = H("C9D7EE"), decoCol2 = H("E8A0A0"),
            },
            new Theme
            {
                id = "ocean", bg2 = H("021627"), name = "Deep ocean", font = "Fredoka", levelWord = "Depth",
                bg = H("062C45"), hudMe = H("04223A"), hudPartner = H("04223A"),
                textMe = H("7FE3E0"), textPartner = H("FF9E7A"), dim = H("9CC9DD"), meterBg = H("0D3D5C"), meterFill = H("FFD66B"),
                rows = Hs("FF7A8A", "FF9E7A", "FFC46B", "6BE3B5", "5CC8F0", "B49CFF"),
                bRadius = 0.2f, bPat = Pat.Shade, bPatScale = 0.07f, bPatCol = H("000000"),
                padMe = H("7FE3E0"), padPartner = H("FF9E7A"), padH = 0.16f, padBorderW = 0.04f, padBorder = H("FFFFFF", 0.6f),
                ball = BallStyle.Pearl, ballCol = H("F4F0FF"), ball2 = H("C9C2E8"),
                giftBg = H("0B3A52"), giftText = H("7FE3E0"), giftBorder = H("7FE3E0"),
                life = LifeIcon.Pearl, lifeCol = H("F4F0FF"),
                deco = Deco.Bubbles, decoCol = H("B4F0FF", 0.45f),
            },
            new Theme
            {
                id = "candy", bg2 = H("1E0F0C"), deco = Deco.Candy, name = "Candy shop", font = "LilitaOne", levelWord = "Jar",
                bg = H("3A2320"), hudMe = H("2A1816"), hudPartner = H("2A1816"), lineMe = H("5EC8FF"), linePartner = H("FF6FA8"), lineW = 4,
                textMe = H("7FD4FF"), textPartner = H("FF8FBF"), dim = H("E8CFC0"), meterBg = H("4E302B"), meterFill = H("FFE066"),
                rows = Hs("FF5C7A", "FF9F45", "FFE066", "7EE0A3", "5EC8FF", "C38BFF"),
                bRadius = 0.1f, bPat = Pat.Diag, bPatScale = 0.3f, bPatCol = H("FFFFFF", 0.45f),
                padMe = H("5EC8FF"), padPartner = H("FF6FA8"), padH = 0.15f, padPat = Pat.VStripes, padPatScale = 0.32f, padPatCol = Color.white,
                ball = BallStyle.Outline, ballCol = H("FFE066"), ball2 = Color.white,
                giftBg = H("7EE0A3"), giftText = H("1F4A30"),
                life = LifeIcon.Dot, lifeCol = H("FF5C7A"),
            },
            new Theme
            {
                id = "lava", bg2 = H("4A1206"), shade = 0.6f, name = "Lava cave", font = "Bungee", levelWord = "CAVE",
                bg = H("160C0A"), hudMe = H("221310"), hudPartner = H("221310"),
                textMe = H("FF8A3D"), textPartner = H("FFB03D"), dim = H("C9A898"), meterBg = H("3A2620"), meterFill = H("FFD25C"),
                rows = Hs("FF3B1F", "FF6A1F", "FF8A3D", "FFB03D", "FFD25C", "FFE9A0"),
                bRadius = 0.08f, bFixedFill = H("2E2626"), bBorderW = 0.05f, bGlow = 0.16f,
                padMe = H("FF6A1F"), padPartner = H("FFB03D"), padFixedFill = H("2B2B33"), padH = 0.14f, padRadius = 0.08f, padBorderW = 0.05f, padGlow = 0.25f,
                ball = BallStyle.Glow, ballCol = H("FFD25C"), ball2 = H("FF6A1F"),
                giftBg = H("3A2A12"), giftText = H("FFD25C"), giftBorder = H("FFD25C"),
                life = LifeIcon.Flame, lifeCol = H("FF6A1F"),
                deco = Deco.Lava, decoCol = H("3A130A"), decoCol2 = H("FF6A1F"),
            },
            // ---- seasonal event themes ----
            new Theme
            {
                id = "christmas", bg2 = H("071A33"), name = "Christmas", font = "MountainsOfChristmas", fest = Fest.Christmas,
                bg = H("0D2A22"), hudMe = H("0A2019"), hudPartner = H("0A2019"), lineMe = H("1E8A4C"), linePartner = H("C8202F"), lineW = 4,
                textMe = H("8EE3A8"), textPartner = H("FF7A85"), dim = H("CFE3D8"), meterBg = H("143A2E"), meterFill = H("FFE9A0"),
                rows = Hs("C8202F", "1E8A4C", "2F6FD6", "C8202F", "1E8A4C", "8A3FC8"), cellColours = true,
                bRadius = 0.04f, bPat = Pat.Ribbon, bPatCol = H("FFE9A0"),
                padMe = H("1E8A4C"), padPartner = H("C8202F"), padH = 0.15f, padPat = Pat.Diag, padPatScale = 0.36f, padPatCol = Color.white,
                ball = BallStyle.Pearl, ballCol = Color.white, ball2 = H("CFE0EA"),
                giftBg = H("FFE9A0"), giftText = H("5A3B00"),
                life = LifeIcon.Star, lifeCol = H("FFE9A0"),
                deco = Deco.Snow, decoCol = H("FFFFFF", 0.7f),
            },
            new Theme
            {
                id = "easter", bg2 = H("BFE3F7"), name = "Orthodox Easter", font = "Nunito", fest = Fest.Easter,
                bg = H("EEF6E4"), hudMe = H("FBE9D9"), hudPartner = H("FBE9D9"),
                textMe = H("2F6B1F"), textPartner = H("A8202C"), dim = H("6B5A48"), meterBg = H("FFFFFF"), meterFill = H("E8B33A"),
                rows = Hs("C8202F"),
                bShape = BrickShape.Egg,
                padMe = H("B07A45"), padPartner = H("9A6A3A"), padH = 0.17f, padRadius = 0.5f, padPat = Pat.VStripes, padPatScale = 0.3f, padPatCol = H("C99560"),
                ball = BallStyle.Outline, ballCol = H("FFD84A"), ball2 = Color.white,
                giftBg = Color.white, giftText = H("2F6B1F"), giftBorder = H("6AA84F"),
                life = LifeIcon.Egg, lifeCol = H("C8202F"),
                deco = Deco.Grass, decoCol = H("9CCB6B"), decoCol2 = H("B6DC8A"),
            },
            new Theme
            {
                id = "valentine", bg2 = H("651339"), deco = Deco.Hearts, decoCol = H("FF8FB0"), name = "Valentine's", font = "Pacifico", fest = Fest.Valentine,
                bg = H("3A0E22"), hudMe = H("2A0918"), hudPartner = H("2A0918"),
                textMe = H("FF7A8F"), textPartner = H("FF8FB0"), dim = H("E6B8C8"), meterBg = H("4A1430"), meterFill = H("FFD27A"),
                rows = Hs("E8364F", "FF5C8A", "FF8FB0", "FFB3C8", "F06292", "C2185B"),
                bShape = BrickShape.Heart,
                padMe = H("E8364F"), padPartner = H("FF8FB0"), padH = 0.14f, padGlow = 0.3f,
                ball = BallStyle.Glow, ballCol = Color.white, ball2 = H("FF8FB0"),
                giftBg = H("FFE6EE"), giftText = H("8A1E44"),
                life = LifeIcon.Heart, lifeCol = H("FF4F6E"),
            },
            new Theme
            {
                id = "halloween", bg2 = H("33184F"), name = "Halloween", font = "Creepster", fest = Fest.Halloween, levelWord = "NIGHT",
                bg = H("1A1028"), hudMe = H("120A1C"), hudPartner = H("120A1C"),
                textMe = H("FF9A3D"), textPartner = H("B98CFF"), dim = H("C9B8DD"), meterBg = H("2A1A3A"), meterFill = H("8EE39E"),
                rows = Hs("FF8A1F", "FF6A00", "8A4FE0", "FF8A1F", "3FAF5A", "FF6A00"),
                bShape = BrickShape.Pumpkin,
                padMe = H("FF8A1F"), padPartner = H("8A4FE0"), padH = 0.13f, padGlow = 0.35f,
                ball = BallStyle.Ghost, ballCol = H("F3F0FF"), ball2 = H("1A1028"),
                giftBg = H("3FAF5A"), giftText = H("0E2A15"),
                life = LifeIcon.Pumpkin, lifeCol = H("FF8A1F"),
                deco = Deco.Moon, decoCol = H("F4E9B8"),
            },
            new Theme
            {
                id = "lunar", bg2 = H("4E0606"), deco = Deco.Lanterns, decoCol = H("E8B33A"), decoCol2 = H("E0201E"), name = "Chinese New Year", font = "Fredoka", fest = Fest.LunarNewYear,
                bg = H("8C1414"), hudMe = H("6E0E0E"), hudPartner = H("6E0E0E"), lineMe = H("E8B33A"), linePartner = H("E8B33A"), lineW = 4,
                textMe = H("FFD35C"), textPartner = H("FFE79A"), dim = H("F3D9B0"), meterBg = H("5A0A0A"), meterFill = H("FFD35C"),
                rows = Hs("E0201E", "FF4A2A", "E0201E", "FF7A1F", "E0201E", "FFB01F"),
                bShape = BrickShape.Lantern, bBorderW = 0.03f, bBorder = H("E8B33A"),
                padMe = H("E8B33A"), padPartner = H("D89A20"), padH = 0.14f, padRadius = 0.06f, padBorderW = 0.04f, padBorder = H("FFE79A"),
                ball = BallStyle.Coin, ballCol = H("FFD35C"), ball2 = H("8C1414"),
                giftBg = H("FFD35C"), giftText = H("6E0E0E"), giftSquare = true,
                life = LifeIcon.Coin, lifeCol = H("FFD35C"),
            },
            new Theme
            {
                id = "summer", bg2 = H("E2F7FF"), name = "Summer", font = "Chewy", fest = Fest.Summer, levelWord = "Beach",
                bg = H("8ED6F2"), hudMe = Color.white, hudPartner = Color.white,
                textMe = H("0B6BA8"), textPartner = H("D6402A"), dim = H("3E5C68"), meterBg = H("DDEFF7"), meterFill = H("FFC21A"),
                rows = Hs("FF5A5A", "FF9F45", "FFD84A", "4CCB8F", "3FA9F5", "B07CF0"),
                bRadius = 0.14f, bBorderW = 0.05f, bBorder = Color.white,
                padMe = H("3FA9F5"), padPartner = H("FF7A59"), padH = 0.16f, padPat = Pat.Ribbon, padPatCol = Color.white,
                ball = BallStyle.Beach, ballCol = H("FF5A5A"), ball2 = H("3FA9F5"),
                giftBg = Color.white, giftText = H("0B6B4A"),
                life = LifeIcon.Star, lifeCol = H("FF7A59"),
                deco = Deco.SunSand, decoCol = H("FFD84A"), decoCol2 = H("F2D79B"),
            },
            // ---- more themes (0.3.0), always available
            new Theme
            {
                id = "sakura", name = "Sakura garden", font = "Baloo2", bg2 = H("F5CFE0"), shade = 0.8f,
                bg = H("FFF0F5"), hudMe = H("FFE3EC"), hudPartner = H("FFE3EC"),
                textMe = H("B0306A"), textPartner = H("3A7D5C"), dim = H("8A5A6E"), meterBg = H("FFFFFF"), meterFill = H("FF7FA8"),
                rows = Hs("FFB7CE", "FF8FB1", "F7C6D9", "C8E6C9", "A5D6A7", "FFE0B2"),
                bRadius = 0.2f,
                padMe = H("FF8FB1"), padPartner = H("7CC08A"), padH = 0.15f,
                ball = BallStyle.Pearl, ballCol = Color.white, ball2 = H("F7C6D9"),
                giftBg = Color.white, giftText = H("B0306A"), giftBorder = H("FF8FB1"),
                life = LifeIcon.Heart, lifeCol = H("FF7FA8"),
                deco = Deco.Petals, decoCol = H("FFB7CE"), decoCol2 = H("6B4A3A"),
            },
            new Theme
            {
                id = "space", name = "Deep space", font = "Orbitron", levelWord = "SECTOR", bg2 = H("2C0F52"), shade = 0.7f,
                bg = H("0B0F2A"), hudMe = H("070A1E"), hudPartner = H("070A1E"), lineMe = H("2A3270"), linePartner = H("2A3270"), lineW = 3,
                textMe = H("7FD8FF"), textPartner = H("FFB86B"), dim = H("9AA3D9"), meterBg = H("1E2550"), meterFill = H("7FD8FF"),
                rows = Hs("7FD8FF", "9D8CFF", "FF8CD9", "FFB86B", "FFE27A", "8CFFC1"),
                bRadius = 0.1f, bGlow = 0.12f,
                padMe = H("7FD8FF"), padPartner = H("FFB86B"), padH = 0.12f, padGlow = 0.3f,
                ball = BallStyle.Glow, ballCol = Color.white, ball2 = H("9D8CFF"),
                giftBg = H("141A40"), giftText = H("FFE27A"), giftBorder = H("FFE27A"),
                life = LifeIcon.Star, lifeCol = H("FFE27A"),
                deco = Deco.Space, decoCol = H("9D8CFF"), decoCol2 = H("FF8CD9"),
            },
            new Theme
            {
                id = "jungle", name = "Jungle temple", font = "LilitaOne", levelWord = "Ruin", bg2 = H("04140B"), shade = 0.8f,
                bg = H("123A23"), hudMe = H("0B2416"), hudPartner = H("0B2416"),
                textMe = H("B6E36B"), textPartner = H("FFC857"), dim = H("9CC1A0"), meterBg = H("1C4A2C"), meterFill = H("FFC857"),
                rows = Hs("A99A76", "BDAE86", "8CAB62", "6E9C52", "D4B262", "B08A5A"),
                bRadius = 0.04f, bPat = Pat.Bevel, bPatScale = 0.06f,
                padMe = H("B6E36B"), padPartner = H("FFC857"), padH = 0.15f, padRadius = 0.3f,
                ball = BallStyle.Outline, ballCol = H("FFC857"), ball2 = H("7A5A20"),
                giftBg = H("1C4A2C"), giftText = H("FFC857"), giftBorder = H("FFC857"),
                life = LifeIcon.Coin, lifeCol = H("FFC857"),
                deco = Deco.Jungle, decoCol = H("2E7D32"), decoCol2 = H("C6FF6B"),
            },
            new Theme
            {
                id = "ice", name = "Ice cave", font = "Fredoka", levelWord = "Cave", bg2 = H("8EC6E6"),
                bg = H("E3F5FF"), hudMe = H("F4FBFF"), hudPartner = H("F4FBFF"),
                textMe = H("1E6A9A"), textPartner = H("7A4FB0"), dim = H("4F7A94"), meterBg = H("FFFFFF"), meterFill = H("4FC3F7"),
                rows = Hs("B3E5FC", "81D4FA", "4FC3F7", "B39DDB", "80DEEA", "E1F5FE"),
                bRadius = 0.12f, bBorderW = 0.03f, bBorder = H("FFFFFF", 0.8f),
                padMe = H("4FC3F7"), padPartner = H("B39DDB"), padH = 0.15f, padGlow = 0.2f,
                ball = BallStyle.Pearl, ballCol = Color.white, ball2 = H("B3E5FC"),
                giftBg = Color.white, giftText = H("1E6A9A"), giftBorder = H("4FC3F7"),
                life = LifeIcon.Star, lifeCol = H("4FC3F7"),
                deco = Deco.Aurora, decoCol = H("7CFFCB"), decoCol2 = H("B39DDB"),
            },
            new Theme
            {
                id = "autumn", name = "Autumn forest", font = "Chewy", levelWord = "Trail", bg2 = H("E6C397"), shade = 0.8f,
                bg = H("F7E9D2"), hudMe = H("FBEFDC"), hudPartner = H("FBEFDC"),
                textMe = H("A2461F"), textPartner = H("5E7A2A"), dim = H("7A5A40"), meterBg = H("FFFFFF"), meterFill = H("E07A2E"),
                rows = Hs("D9532E", "E9832F", "F2B33D", "B5652F", "8C3B2A", "C9A04A"),
                bRadius = 0.14f,
                padMe = H("A2461F"), padPartner = H("5E7A2A"), padH = 0.15f,
                ball = BallStyle.Outline, ballCol = H("F2B33D"), ball2 = H("7A3A1A"),
                giftBg = Color.white, giftText = H("A2461F"), giftBorder = H("E07A2E"),
                life = LifeIcon.Heart, lifeCol = H("D9532E"),
                deco = Deco.Leaves, decoCol = H("E9832F"), decoCol2 = H("6B4A2A"),
            },
            new Theme
            {
                id = "toy", name = "Toy blocks", font = "LilitaOne", levelWord = "Box", bg2 = H("C4D6F3"),
                bg = H("EDF3FF"), hudMe = Color.white, hudPartner = Color.white,
                textMe = H("E53935"), textPartner = H("1E88E5"), dim = H("5A6A80"), meterBg = H("E3ECF7"), meterFill = H("FDD835"),
                rows = Hs("E53935", "FB8C00", "FDD835", "43A047", "1E88E5", "8E24AA"),
                bRadius = 0.05f, bPat = Pat.Studs, bPatCol = H("FFFFFF", 0.35f),
                padMe = H("E53935"), padPartner = H("1E88E5"), padH = 0.17f, padRadius = 0.2f, padPat = Pat.Studs, padPatCol = H("FFFFFF", 0.35f),
                ball = BallStyle.Outline, ballCol = H("FDD835"), ball2 = H("333333"),
                giftBg = H("FDD835"), giftText = H("333333"), giftSquare = true,
                life = LifeIcon.Heart, lifeCol = H("E53935"),
                deco = Deco.Toy, decoCol = H("C9D8F2"),
            },
        };

        public static int IndexOf(Fest f)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].fest == f) return i;
            return -1;
        }

        /// <summary>The theme to use now: the saved one, unless it is an event theme you can no longer use.</summary>
        public static Theme Current
        {
            get
            {
                var t = Get(Save.Theme);
                return t != null && t.Usable ? t : All[0];
            }
        }

        // ---------------- your own themes (theme editor) ----------------
        public const int Slots = 5;
        public bool custom;
        public int slot = -1;
        static Theme[] customs;

        public static int Count => All.Length + Slots;

        /// <summary>Index of a theme by id (built-in or "custom0".."custom4"), -1 if none.</summary>
        public static int IndexOfId(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].id == id) return i;
            if (id != null && id.StartsWith("custom") && int.TryParse(id.Substring(6), out int k) && k >= 0 && k < Slots) return All.Length + k;
            return -1;
        }

        /// <summary>Built-in themes first, then your 5 slots (null when a slot is empty).</summary>
        public static Theme Get(int i)
        {
            if (i >= 0 && i < All.Length) return All[i];
            LoadCustoms();
            int k = i - All.Length;
            return k >= 0 && k < Slots ? customs[k] : null;
        }

        static void LoadCustoms()
        {
            if (customs != null) return;
            customs = new Theme[Slots];
            for (int k = 0; k < Slots; k++)
            {
                string s = PlayerPrefs.GetString("ctheme_" + k, "");
                if (s.Length == 0) continue;
                var t = Parse(s);
                if (t != null) { t.custom = true; t.slot = k; t.id = "custom" + k; customs[k] = t; }
            }
        }

        public static void SaveCustom(int k, Theme t)
        {
            LoadCustoms();
            t.custom = true; t.slot = k; t.id = "custom" + k; t.fest = Fest.None;
            customs[k] = t;
            PlayerPrefs.SetString("ctheme_" + k, t.Serialize());
            PlayerPrefs.Save();
        }

        public static void DeleteCustom(int k)
        {
            LoadCustoms();
            customs[k] = null;
            PlayerPrefs.DeleteKey("ctheme_" + k);
            if (Save.Theme == All.Length + k) Save.Theme = 0;
            PlayerPrefs.Save();
        }

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static bool Skip(string n) => n == "id" || n == "fest" || n == "custom" || n == "slot";
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGBA(c);

        /// <summary>Every look setting as text ("name=value;..."), to save a theme or send it to your mate.</summary>
        public string Serialize()
        {
            var sb = new StringBuilder(1024);
            foreach (var f in typeof(Theme).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (Skip(f.Name)) continue;
                object v = f.GetValue(this);
                string s;
                if (v == null) continue;
                if (f.FieldType == typeof(Color)) s = Hex((Color)v);
                else if (f.FieldType == typeof(Color[])) { var a = (Color[])v; var parts = new string[a.Length]; for (int i = 0; i < a.Length; i++) parts[i] = Hex(a[i]); s = string.Join(",", parts); }
                else if (f.FieldType == typeof(float)) s = ((float)v).ToString("0.###", Inv);
                else if (f.FieldType == typeof(string)) s = Clean((string)v);
                else s = v.ToString();
                sb.Append(f.Name).Append('=').Append(s).Append(';');
            }
            return sb.ToString();
        }

        public static string Clean(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder();
            foreach (char ch in s) if (ch != ';' && ch != '=' && ch != '|' && ch != ',' && ch != '\n') sb.Append(ch);
            string r = sb.ToString().Trim();
            return r.Length > 18 ? r.Substring(0, 18) : r;
        }

        /// <summary>Reads a theme back; anything missing or broken keeps the Neon value.</summary>
        public static Theme Parse(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return null;
            var t = new Theme();
            CopyFrom(All[0], t);
            t.id = "custom"; t.fest = Fest.None;
            foreach (var part in spec.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string n = part.Substring(0, eq), v = part.Substring(eq + 1);
                var f = typeof(Theme).GetField(n, BindingFlags.Public | BindingFlags.Instance);
                if (f == null || Skip(n)) continue;
                try
                {
                    if (f.FieldType == typeof(Color)) { if (ColorUtility.TryParseHtmlString("#" + v, out var c)) f.SetValue(t, c); }
                    else if (f.FieldType == typeof(Color[]))
                    {
                        var ps = v.Split(',');
                        var cs = new System.Collections.Generic.List<Color>();
                        foreach (var p in ps) if (ColorUtility.TryParseHtmlString("#" + p, out var c)) cs.Add(c);
                        if (cs.Count > 0) f.SetValue(t, cs.ToArray());
                    }
                    else if (f.FieldType == typeof(float)) f.SetValue(t, float.Parse(v, NumberStyles.Float, Inv));
                    else if (f.FieldType == typeof(bool)) f.SetValue(t, bool.Parse(v));
                    else if (f.FieldType == typeof(int)) f.SetValue(t, int.Parse(v));
                    else if (f.FieldType == typeof(string)) f.SetValue(t, Clean(v));
                    else if (f.FieldType.IsEnum) f.SetValue(t, System.Enum.Parse(f.FieldType, v));
                }
                catch { }
            }
            return t;
        }

        static void CopyFrom(Theme a, Theme b)
        {
            foreach (var f in typeof(Theme).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var v = f.GetValue(a);
                if (v is Color[] arr) v = (Color[])arr.Clone();
                f.SetValue(b, v);
            }
        }

        public Theme Clone()
        {
            var t = new Theme();
            CopyFrom(this, t);
            return t;
        }

        /// <summary>Easter eggs: mostly dyed red, a few painted with stripes.</summary>
        public static readonly Color[,] EasterFancy =
        {
            { H("C8202F"), H("FFD84A") }, { H("6AA84F"), Color.white }, { H("7A9CE0"), Color.white },
        };
    }
}
