using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    public enum TrailStyle { None, Comet, Bubbles, Pixels, Sparkle, Stars, Hearts, Flames, Rainbow, Ribbon, Ghost, Dots, Petals, Snow }
    public enum SkinStyle { Theme, Shape, Rainbow, Galaxy }
    public enum BallSkin { Theme, Sphere, Beach, Coin, Eight, Heart, Egg, Eye, Lined, Star, Disco }

    /// <summary>
    /// Cosmetics: ball trails, break effects, paddle skins, ball skins, titles and emotes. Each is free,
    /// bought with gold, earned with an award, unlocked by lifetime points, or earned on a seasonal
    /// event's points track. Your mate sees yours online.
    /// </summary>
    public class Cos
    {
        public const int Trail = 0, Effect = 1, Skin = 2, Ball = 3, Title = 4, Emote = 5, Kinds = 6;
        public static readonly string[] KindNames = { "Trails", "Effects", "Paddles", "Balls", "Titles", "Emotes" };

        public string id, name;
        public int kind, price;          // price in gold, 0 = not sold
        public string ach;               // award that unlocks it
        public long pts;                 // lifetime points that unlock it
        public bool free;
        public Fest fest = Fest.None;    // seasonal: earned on that event's points track
        public int tier = -1;            // step on the event track (0..14)

        // looks
        public int style;                // TrailStyle / particle style / SkinStyle / BallSkin
        public Color c1, c2;
        public Pat pat = Pat.None;
        public float scale = 0.3f, glow, border, shade = 1f;

        public bool Owned => free || Save.Owns(id) || (pts > 0 && Save.Points >= pts) || (ach != null && Achievements.Done(ach));

        public string HowToGet()
        {
            if (Owned) return "";
            if (fest != Fest.None) return Festival.Name(fest) + " event · " + Festival.Track[tier].ToString("N0") + " pts";
            if (price > 0) return price.ToString("N0") + " gold";
            if (ach != null) { var a = Achievements.Find(ach); return a != null ? "Award: " + a.name : ""; }
            if (pts > 0) return "Reach " + pts.ToString("N0") + " points";
            return "";
        }

        static Color H(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static Color H(string h, float a) { var c = H(h); c.a = a; return c; }

        // ---- builders
        static Cos Tr(string id, string name, TrailStyle st, string a, string b = null) => new Cos { id = id, name = name, kind = Trail, style = (int)st, c1 = a == null ? default : H(a), c2 = b == null ? default : H(b) };
        static Cos Fx(string id, string name, int st, string a = null, string b = null) => new Cos { id = id, name = name, kind = Effect, style = st, c1 = a == null ? default : H(a), c2 = b == null ? default : H(b) };
        static Cos Sk(string id, string name, string fill, Pat pat = Pat.None, string c2 = null, float glow = 0f, float border = 0f, float scale = 0.3f, SkinStyle st = SkinStyle.Shape)
            => new Cos { id = id, name = name, kind = Skin, style = (int)st, c1 = fill == null ? default : H(fill), c2 = c2 == null ? default : H(c2), pat = pat, glow = glow, border = border, scale = scale };
        static Cos Bl(string id, string name, BallSkin st, string a = null, string b = null, Pat pat = Pat.None, float glow = 0f)
            => new Cos { id = id, name = name, kind = Ball, style = (int)st, c1 = a == null ? default : H(a), c2 = b == null ? default : H(b), pat = pat, glow = glow };
        static Cos Ti(string id, string name) => new Cos { id = id, name = name, kind = Title };
        static Cos Em(string id, string name) => new Cos { id = id, name = name, kind = Emote };

        static Cos Free(Cos c) { c.free = true; return c; }
        static Cos Gold(Cos c, int g) { c.price = g; return c; }
        static Cos Ach(Cos c, string a) { c.ach = a; return c; }
        static Cos Pts(Cos c, long p) { c.pts = p; return c; }

        // particle styles used by break effects
        public const int FxPieces = 0, FxConfetti = 1, FxStars = 2, FxHearts = 3, FxSparks = 4, FxBubbles = 5, FxFireworks = 6, FxPetals = 8, FxSnow = 9, FxCoins = 10, FxPixels = 11;

        static readonly List<Cos> all = new List<Cos>
        {
            // ---------------- trails
            Free(Tr("tr_none", "No trail", TrailStyle.None, null)),
            Gold(Tr("tr_comet", "Comet", TrailStyle.Comet, null), 200),
            Gold(Tr("tr_bubbles", "Bubbles", TrailStyle.Bubbles, "FFFFFF"), 300),
            Gold(Tr("tr_pixels", "Pixels", TrailStyle.Pixels, null), 300),
            Gold(Tr("tr_sparkle", "Sparkle", TrailStyle.Sparkle, "FFF2A0", "FFFFFF"), 450),
            Gold(Tr("tr_ribbon", "Silk Ribbon", TrailStyle.Ribbon, "FF6FA8", "6FD3FF"), 500),
            Gold(Tr("tr_dots", "Neon Dots", TrailStyle.Dots, "22E3FF", "FF4FD0"), 350),
            Gold(Tr("tr_ghost", "Afterimage", TrailStyle.Ghost, "FFFFFF"), 600),
            Gold(Tr("tr_petals", "Petal Breeze", TrailStyle.Petals, "FFB7CE", "FFFFFF"), 550),
            Pts(Tr("tr_stars", "Stars", TrailStyle.Stars, "FFD84A"), 25000),
            Gold(Tr("tr_hearts", "Hearts", TrailStyle.Hearts, "FF5A80"), 450),
            Ach(Tr("tr_flames", "Flames", TrailStyle.Flames, "FF4010", "FFD030"), "boss5"),
            Pts(Tr("tr_rainbow", "Rainbow", TrailStyle.Rainbow, null), 100000),

            // ---------------- break effects
            Free(Fx("fx_squares", "Pieces", FxPieces)),
            Gold(Fx("fx_confetti", "Confetti", FxConfetti), 250),
            Gold(Fx("fx_stars", "Stars", FxStars), 350),
            Gold(Fx("fx_hearts", "Hearts", FxHearts), 350),
            Gold(Fx("fx_pixels", "Pixel Pop", FxPixels), 300),
            Gold(Fx("fx_coins", "Coin Shower", FxCoins, "FFD35C", "FFB01F"), 600),
            Gold(Fx("fx_petals", "Blossom", FxPetals, "FFB7CE", "FFFFFF"), 450),
            Gold(Fx("fx_sparks", "Sparks", FxSparks), 500),
            Ach(Fx("fx_bubbles", "Bubbles", FxBubbles), "gift50"),
            Pts(Fx("fx_fireworks", "Fireworks", FxFireworks), 250000),

            // ---------------- paddle skins
            Free(new Cos { id = "sk_theme", name = "Theme paddle", kind = Skin, style = (int)SkinStyle.Theme }),
            Gold(Sk("sk_zebra", "Zebra", "FFFFFF", Pat.VStripes, "15151A", scale: 0.22f), 500),
            Gold(Sk("sk_tiger", "Tiger", "FF9A2E", Pat.VStripes, "1A1410", scale: 0.26f), 600),
            Gold(Sk("sk_candy", "Candy cane", "FFFFFF", Pat.Diag, "E53935", scale: 0.32f), 600),
            Gold(Sk("sk_camo", "Camo", "5E7A3A", Pat.Diag, "3A4A22", scale: 0.5f), 500),
            Gold(Sk("sk_wood", "Wood", "B5793F", Pat.HStripes, "8F5A2A", scale: 0.09f), 450),
            Gold(Sk("sk_bubblegum", "Bubblegum", "FF8FC8", Pat.Face, "8A1E5A"), 550),
            Gold(Sk("sk_neontube", "Neon tube", "FFFFFF", Pat.None, "39FF9E", glow: 0.45f, border: 0.05f), 900),
            Gold(Sk("sk_ice", "Ice", "BFEFFF", Pat.None, "FFFFFF", glow: 0.35f, border: 0.035f), 800),
            Gold(Sk("sk_chrome", "Chrome", "C9CED6", Pat.Bevel, "7D848F", border: 0.025f, scale: 0.06f), 1000),
            Gold(Sk("sk_lava", "Molten", "2B2B33", Pat.None, "FF6A1F", glow: 0.3f, border: 0.05f), 1100),
            Gold(Sk("sk_gold", "Gold", "F2C14E", Pat.Bevel, "B8860B", glow: 0.28f, border: 0.025f, scale: 0.06f), 1500),
            Ach(Sk("sk_galaxy", "Galaxy", "1B1340", Pat.None, "B49CFF", glow: 0.3f, border: 0.035f, st: SkinStyle.Galaxy), "level50"),
            Pts(new Cos { id = "sk_rainbow", name = "Rainbow", kind = Skin, style = (int)SkinStyle.Rainbow }, 500000),

            // ---------------- ball skins
            Free(Bl("bl_theme", "Theme ball", BallSkin.Theme)),
            Gold(Bl("bl_pearl", "Pearl", BallSkin.Sphere, "F4F0FF", "C9C2E8"), 300),
            Gold(Bl("bl_eight", "Eight ball", BallSkin.Eight, "15151A", "FFFFFF"), 450),
            Gold(Bl("bl_tennis", "Tennis ball", BallSkin.Lined, "D4F542", "FFFFFF", Pat.Ribbon), 400),
            Gold(Bl("bl_basket", "Basketball", BallSkin.Lined, "F08A2E", "2A1A10", Pat.Ribbon), 400),
            Gold(Bl("bl_moon", "Moon", BallSkin.Sphere, "E8E4D8", "B8B4A8", glow: 0.3f), 600),
            Gold(Bl("bl_disco", "Disco ball", BallSkin.Disco, "D8DCE6", "FFFFFF"), 800),
            Gold(Bl("bl_eye", "Eyeball", BallSkin.Eye, "FFFFFF", "2E9BD8"), 700),
            Ach(Bl("bl_star", "Star", BallSkin.Star, "FFD84A"), "combo24"),
            Pts(Bl("bl_sun", "Little sun", BallSkin.Sphere, "FFD84A", "FF8A1F", glow: 0.6f), 50000),

            // ---------------- titles
            Free(Ti("ti_rookie", "Rookie")),
            Ach(Ti("ti_buddy", "Brick Buddy"), "clear10"),
            Ach(Ti("ti_combo", "Combo King"), "combo24"),
            Ach(Ti("ti_boss", "Boss Breaker"), "boss5"),
            Ach(Ti("ti_gift", "Gift Giver"), "gift50"),
            Ach(Ti("ti_perfect", "Untouchable"), "perfect10"),
            Ach(Ti("ti_online", "Globetrotter"), "online10"),
            Ach(Ti("ti_legend", "Legend"), "level50"),
            Ach(Ti("ti_shield", "Guardian"), "shields"),
            Gold(Ti("ti_wall", "Wall Breaker"), 800),
            Gold(Ti("ti_paddle", "Paddle Pro"), 800),
            Gold(Ti("ti_ace", "Ace"), 1500),
            Pts(Ti("ti_million", "Millionaire"), 1000000),

            // ---------------- emotes
            Free(Em("em_nice", "Nice!")),
            Free(Em("em_thanks", "Thanks!")),
            Free(Em("em_sorry", "Sorry!")),
            Gold(Em("em_go", "Go go go!"), 150),
            Gold(Em("em_wow", "Wow!"), 150),
            Gold(Em("em_haha", "Haha!"), 150),
            Gold(Em("em_letsgo", "Let's go!"), 200),
            Gold(Em("em_mine", "Mine!"), 200),
            Gold(Em("em_yours", "Yours!"), 200),
            Gold(Em("em_close", "That was close!"), 250),
            Gold(Em("em_gg", "GG!"), 300),
            Ach(Em("em_love", "Best mate ever!"), "online1"),
        };

        // ---------------- seasonal: 14 cosmetics per event, earned on its points track
        // (the event theme is the 15th reward, at step 10)
        static void Season(Fest f, params Cos[] items)
        {
            int[] steps = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 12, 13, 14 };
            for (int i = 0; i < items.Length && i < steps.Length; i++) { items[i].fest = f; items[i].tier = steps[i]; all.Add(items[i]); }
        }

        static Cos()
        {
            Season(Fest.Christmas,
                Ti("ev_xmas_ti1", "Elf"),
                Tr("ev_xmas_tr1", "Snowfall", TrailStyle.Snow, "FFFFFF"),
                Fx("ev_xmas_fx1", "Snow Burst", FxSnow, "FFFFFF", "CFE8FF"),
                Sk("ev_xmas_sk1", "Candy Cane", "FFFFFF", Pat.Diag, "D32F2F", scale: 0.3f),
                Em("ev_xmas_em", "Merry Christmas!"),
                Bl("ev_xmas_bl1", "Snowball", BallSkin.Sphere, "FFFFFF", "CFE0EA"),
                Tr("ev_xmas_tr2", "Candy Stripe", TrailStyle.Dots, "D32F2F", "FFFFFF"),
                Fx("ev_xmas_fx2", "Gift Wrap", FxConfetti, "D32F2F", "1E8A4C"),
                Sk("ev_xmas_sk2", "Gingerbread", "A0612E", Pat.HStripes, "FFF4E0", scale: 0.12f),
                Bl("ev_xmas_bl2", "Ornament", BallSkin.Lined, "C62828", "FFD54F", Pat.HStripes),
                Tr("ev_xmas_tr3", "Tinsel", TrailStyle.Sparkle, "FFD54F", "43A047"),
                Sk("ev_xmas_sk3", "Pine", "1E6B45", Pat.None, "FFFFFF", glow: 0.25f, border: 0.03f),
                Fx("ev_xmas_fx3", "Jingle Bells", FxCoins, "FFD54F", "FFF59D"),
                Ti("ev_xmas_ti2", "Santa's Helper"));

            Season(Fest.Easter,
                Ti("ev_east_ti1", "Spring Bloom"),
                Tr("ev_east_tr1", "Petals", TrailStyle.Petals, "F7B2C4", "FFFFFF"),
                Fx("ev_east_fx1", "Eggshell", FxPieces, "C8202F", "FFFFFF"),
                Sk("ev_east_sk1", "Basket", "B07A45", Pat.VStripes, "C99560", scale: 0.3f),
                Em("ev_east_em", "Christos Anesti!"),
                Bl("ev_east_bl1", "Red Egg", BallSkin.Egg, "C8202F"),
                Tr("ev_east_tr2", "Painted Eggs", TrailStyle.Dots, "C8202F", "FFD84A"),
                Fx("ev_east_fx2", "Flower Burst", FxPetals, "FFFFFF", "FFD84A"),
                Sk("ev_east_sk2", "Red Egg", "C8202F", Pat.HStripes, "FFD84A", scale: 0.12f),
                Bl("ev_east_bl2", "Golden Egg", BallSkin.Egg, "FFC93A"),
                Tr("ev_east_tr3", "Butterflies", TrailStyle.Sparkle, "FFE27A", "9FE0D0"),
                Sk("ev_east_sk3", "Meadow", "6AA84F", Pat.VStripes, "8FCB6B", scale: 0.2f),
                Fx("ev_east_fx3", "Spring Rain", FxBubbles, "9FD8F0"),
                Ti("ev_east_ti2", "Egg Cracker"));

            Season(Fest.Valentine,
                Ti("ev_val_ti1", "Sweetheart"),
                Tr("ev_val_tr1", "Love Hearts", TrailStyle.Hearts, "FF4F6E"),
                Fx("ev_val_fx1", "Heart Burst", FxHearts, "FF4F6E", "FFB3C8"),
                Sk("ev_val_sk1", "Rose", "D81B60", Pat.None, "FF8FB0", glow: 0.35f),
                Em("ev_val_em", "Love you, mate!"),
                Bl("ev_val_bl1", "Heart", BallSkin.Heart, "FF4F6E"),
                Tr("ev_val_tr2", "Cupid's Ribbon", TrailStyle.Ribbon, "FF8FB0", "FFFFFF"),
                Fx("ev_val_fx2", "Rose Petals", FxPetals, "E53950", "FF8FB0"),
                Sk("ev_val_sk2", "Chocolate", "5D3A1E", Pat.Bevel, "3A2210", scale: 0.06f),
                Bl("ev_val_bl2", "Pink Pearl", BallSkin.Sphere, "FFC2D6", "FF8FB0"),
                Tr("ev_val_tr3", "Kisses", TrailStyle.Petals, "FF4F6E", "FFB3C8"),
                Sk("ev_val_sk3", "Cupid", "FFB3C8", Pat.Diag, "FFFFFF", scale: 0.3f),
                Fx("ev_val_fx3", "Love Confetti", FxConfetti, "FF4F6E", "FFFFFF"),
                Ti("ev_val_ti2", "Cupid"));

            Season(Fest.Halloween,
                Ti("ev_hal_ti1", "Ghoul"),
                Tr("ev_hal_tr1", "Ghostly", TrailStyle.Ghost, "E8E0FF"),
                Fx("ev_hal_fx1", "Pumpkin Smash", FxPieces, "FF8A1F", "3E7A2E"),
                Sk("ev_hal_sk1", "Pumpkin", "FF8A1F", Pat.None, "FFB060", glow: 0.35f),
                Em("ev_hal_em", "Boo!"),
                Bl("ev_hal_bl1", "Eyeball", BallSkin.Eye, "FFFFFF", "C62828"),
                Tr("ev_hal_tr2", "Bat Swarm", TrailStyle.Dots, "1A1028", "8A4FE0"),
                Fx("ev_hal_fx2", "Slime", FxBubbles, "7CFF6B"),
                Sk("ev_hal_sk2", "Bones", "EDE6D6", Pat.VStripes, "2B1F3D", scale: 0.18f),
                Bl("ev_hal_bl2", "Jack-o'-lantern", BallSkin.Lined, "FF8A1F", "B85A10", Pat.VStripes),
                Tr("ev_hal_tr3", "Witch Fire", TrailStyle.Flames, "39D353", "B6FF8C"),
                Sk("ev_hal_sk3", "Cauldron", "1E2A1E", Pat.None, "7CFF6B", glow: 0.3f, border: 0.04f),
                Fx("ev_hal_fx3", "Spooky Sparks", FxSparks, "8A4FE0", "FF8A1F"),
                Ti("ev_hal_ti2", "Pumpkin King"));

            Season(Fest.LunarNewYear,
                Ti("ev_lny_ti1", "Lucky Star"),
                Tr("ev_lny_tr1", "Lucky Coins", TrailStyle.Dots, "FFD35C", "E0201E"),
                Fx("ev_lny_fx1", "Gold Rain", FxCoins, "FFD35C", "FFB01F"),
                Sk("ev_lny_sk1", "Red Lantern", "D32F2F", Pat.None, "FFD35C", glow: 0.25f, border: 0.04f),
                Em("ev_lny_em", "Happy New Year!"),
                Bl("ev_lny_bl1", "Gold Coin", BallSkin.Coin, "FFD35C", "8C1414"),
                Tr("ev_lny_tr2", "Dragon", TrailStyle.Ribbon, "E0201E", "FFD35C"),
                Fx("ev_lny_fx2", "Firecrackers", FxFireworks, "E0201E", "FFD35C"),
                Sk("ev_lny_sk2", "Jade", "3FA672", Pat.Bevel, "2A7A52", scale: 0.06f),
                Bl("ev_lny_bl2", "Jade Ball", BallSkin.Sphere, "5CC28E", "2A7A52"),
                Tr("ev_lny_tr3", "Firecracker", TrailStyle.Sparkle, "FF4A2A", "FFD35C"),
                Sk("ev_lny_sk3", "Dragon Scale", "B71C1C", Pat.Diag, "FFD35C", scale: 0.24f),
                Fx("ev_lny_fx3", "Red Envelopes", FxConfetti, "E0201E", "FFD35C"),
                Ti("ev_lny_ti2", "Dragon Dancer"));

            Season(Fest.Summer,
                Ti("ev_sum_ti1", "Beach Bum"),
                Tr("ev_sum_tr1", "Sunshine", TrailStyle.Sparkle, "FFD84A", "FFFFFF"),
                Fx("ev_sum_fx1", "Splash", FxBubbles, "4FC3F7"),
                Sk("ev_sum_sk1", "Surfboard", "3FA9F5", Pat.Ribbon, "FFFFFF"),
                Em("ev_sum_em", "Surf's up!"),
                Bl("ev_sum_bl1", "Beach Ball", BallSkin.Beach, "FF5A5A", "3FA9F5"),
                Tr("ev_sum_tr2", "Wave", TrailStyle.Ribbon, "3FA9F5", "FFFFFF"),
                Fx("ev_sum_fx2", "Seashells", FxPetals, "FFD3B6", "F7B2C4"),
                Sk("ev_sum_sk2", "Watermelon", "E84A5F", Pat.None, "3E9C4B", border: 0.06f),
                Bl("ev_sum_bl2", "Watermelon", BallSkin.Lined, "3E9C4B", "1F5E2A", Pat.VStripes),
                Tr("ev_sum_tr3", "Bubbles", TrailStyle.Bubbles, "FFFFFF"),
                Sk("ev_sum_sk3", "Lifeguard", "E53935", Pat.HStripes, "FFFFFF", scale: 0.12f),
                Fx("ev_sum_fx3", "Sunburst", FxStars, "FFD84A", "FF8A1F"),
                Ti("ev_sum_ti2", "Sun Chaser"));
        }

        public static IReadOnlyList<Cos> All => all;

        public static Cos Find(string id)
        {
            foreach (var c in all) if (c.id == id) return c;
            return null;
        }

        public static List<Cos> OfKind(int k) => all.FindAll(c => c.kind == k);

        /// <summary>The 14 cosmetics of an event, by track step.</summary>
        public static Cos AtTier(Fest f, int tier)
        {
            foreach (var c in all) if (c.fest == f && c.tier == tier) return c;
            return null;
        }

        static readonly string[] Defaults = { "tr_none", "fx_squares", "sk_theme", "bl_theme", "ti_rookie" };

        /// <summary>The equipped item of a kind (trail, effect, skin, ball, title).</summary>
        public static string Equipped(int kind)
        {
            if (kind >= Defaults.Length) return "";
            string id = PlayerPrefs.GetString("equip_" + kind + "_v2", PlayerPrefs.GetString(kind <= 2 ? "equip_" + kind : "-", Defaults[kind]));
            var c = Find(id);
            return c != null && c.Owned && c.kind == kind ? id : Defaults[kind];
        }

        /// <summary>An item being tried on in the style shop (not owned yet); shown instead of the equipped one.</summary>
        public static string Preview;

        /// <summary>What to draw for a kind: the item being tried on in the shop, else the equipped one.</summary>
        public static string Look(int kind)
        {
            if (Preview != null) { var c = Find(Preview); if (c != null && c.kind == kind) return Preview; }
            return Equipped(kind);
        }

        public static void Equip(Cos c) { if (c.kind < Emote) PlayerPrefs.SetString("equip_" + c.kind + "_v2", c.id); }

        /// <summary>What we send to our mate: trail, effect, skin, title, ball.</summary>
        public static string Mine() => Equipped(Trail) + "," + Equipped(Effect) + "," + Equipped(Skin) + "," + Equipped(Title) + "," + Equipped(Ball);
    }

    public class Achievement
    {
        public string id, name, text, stat;
        public long need;
        public int gold;
    }

    /// <summary>Awards with gold, counted on this phone (team play counts for both of you).</summary>
    public static class Achievements
    {
        static Achievement A(string id, string name, string text, string stat, long need, int gold)
            => new Achievement { id = id, name = name, text = text, stat = stat, need = need, gold = gold };

        public static readonly Achievement[] All =
        {
            A("clear1", "First Clear", "Clear a level", "clears", 1, 50),
            A("clear10", "Brick Buddies", "Clear 10 levels", "clears", 10, 200),
            A("clear25", "Wrecking Crew", "Clear 25 levels", "clears", 25, 400),
            A("level50", "Grand Finale", "Beat level 50", "level50", 1, 2000),
            A("boss1", "Boss Fight", "Beat a boss", "bosses", 1, 150),
            A("boss5", "Boss Breaker", "Beat 5 bosses", "bosses", 5, 500),
            A("combo8", "Super Ball", "Fill the combo meter", "supers", 1, 100),
            A("combo24", "Combo King", "Hit 24 times in turns without a miss", "bestchain", 24, 400),
            A("gift10", "Gift Catcher", "Catch 10 gifts", "gifts", 10, 100),
            A("gift50", "Gift Giver", "Catch 50 gifts", "gifts", 50, 300),
            A("multi", "Ball Storm", "Catch a multi ball", "multis", 1, 50),
            A("bricks100", "Smash", "Break 100 bricks", "bricks", 100, 50),
            A("bricks1000", "Demolition", "Break 1,000 bricks", "bricks", 1000, 200),
            A("bricks10000", "Brick Storm", "Break 10,000 bricks", "bricks", 10000, 1000),
            A("perfect1", "Clean Run", "Clear a level without losing a life", "perfects", 1, 100),
            A("perfect10", "Untouchable", "Clear 10 levels without losing a life", "perfects", 10, 500),
            A("online1", "Mates", "Play an online game", "online", 1, 100),
            A("online10", "Globetrotter", "Play 10 online games", "online", 10, 400),
            A("host1", "Host", "Host an online game", "hosted", 1, 50),
            A("pts10k", "10K", "Reach 10,000 points in total", "points", 10000, 100),
            A("pts100k", "100K", "Reach 100,000 points in total", "points", 100000, 500),
            A("pts1m", "Millionaire", "Reach 1,000,000 points in total", "points", 1000000, 3000),
            A("score5k", "High Score", "Score 5,000 as a team in one game", "bestscore", 5000, 200),
            A("shields", "Saved!", "Let a shield save the ball", "shields", 1, 150),
            A("editor1", "Designer", "Make your own theme", "themes", 1, 100),
            A("shop1", "Shopper", "Buy a cosmetic", "bought", 1, 50),
            A("event1", "Festive", "Unlock an event theme", "events", 1, 500),
            A("emote1", "Chatty", "Send an emote to your mate", "emotes", 1, 50),
        };

        public static Achievement Find(string id) { foreach (var a in All) if (a.id == id) return a; return null; }

        public static long Stat(string s) => s == "points" ? Save.Points : long.Parse(PlayerPrefs.GetString("st_" + s, "0"));
        public static bool Done(string id) => PlayerPrefs.GetInt("ach_" + id, 0) == 1;
        public static int DoneCount() { int n = 0; foreach (var a in All) if (Done(a.id)) n++; return n; }

        /// <summary>Adds to a counter; returns the awards that were just earned.</summary>
        public static List<Achievement> Add(string stat, long n = 1)
        {
            if (stat != "points") PlayerPrefs.SetString("st_" + stat, (Stat(stat) + n).ToString());
            return Check();
        }

        /// <summary>Raises a "best" counter to at least v.</summary>
        public static List<Achievement> Max(string stat, long v)
        {
            if (v > Stat(stat)) PlayerPrefs.SetString("st_" + stat, v.ToString());
            return Check();
        }

        public static List<Achievement> Check()
        {
            var got = new List<Achievement>();
            foreach (var a in All)
            {
                if (Done(a.id) || Stat(a.stat) < a.need) continue;
                PlayerPrefs.SetInt("ach_" + a.id, 1);
                Save.Gold += a.gold;
                got.Add(a);
            }
            if (got.Count > 0) Save.Flush();
            return got;
        }
    }
}
