using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    /// <summary>
    /// Cosmetics: ball trails, break effects, paddle skins, titles and emotes. Each is free, bought with
    /// gold, earned with an achievement or unlocked by lifetime points. Your mate sees yours online.
    /// </summary>
    public class Cos
    {
        public const int Trail = 0, Effect = 1, Skin = 2, Title = 3, Emote = 4;
        public static readonly string[] KindNames = { "Trails", "Effects", "Paddles", "Titles", "Emotes" };

        public string id, name;
        public int kind, price;          // price in gold, 0 = not sold
        public string ach;               // achievement that unlocks it
        public long pts;                 // lifetime points that unlock it
        public bool free;

        public bool Owned => free || Save.Owns(id) || (pts > 0 && Save.Points >= pts) || (ach != null && Achievements.Done(ach));

        public string HowToGet()
        {
            if (Owned) return "";
            if (price > 0) return price.ToString("N0") + " gold";
            if (ach != null) { var a = Achievements.Find(ach); return a != null ? "Award: " + a.name : ""; }
            if (pts > 0) return "Reach " + pts.ToString("N0") + " points";
            return "";
        }

        static Cos C(string id, string name, int kind, int price = 0, string ach = null, long pts = 0, bool free = false)
            => new Cos { id = id, name = name, kind = kind, price = price, ach = ach, pts = pts, free = free };

        public static readonly Cos[] All =
        {
            C("tr_none", "No trail", Trail, free: true),
            C("tr_comet", "Comet", Trail, 200),
            C("tr_bubbles", "Bubbles", Trail, 300),
            C("tr_pixels", "Pixels", Trail, 300),
            C("tr_sparkle", "Sparkle", Trail, 450),
            C("tr_stars", "Stars", Trail, pts: 25000),
            C("tr_hearts", "Hearts", Trail, ach: "twin25"),
            C("tr_flames", "Flames", Trail, ach: "boss5"),
            C("tr_rainbow", "Rainbow", Trail, pts: 100000),

            C("fx_squares", "Pieces", Effect, free: true),
            C("fx_confetti", "Confetti", Effect, 250),
            C("fx_stars", "Stars", Effect, 350),
            C("fx_hearts", "Hearts", Effect, 350),
            C("fx_sparks", "Sparks", Effect, 500),
            C("fx_bubbles", "Bubbles", Effect, ach: "gift50"),
            C("fx_fireworks", "Fireworks", Effect, pts: 250000),

            C("sk_theme", "Theme paddle", Skin, free: true),
            C("sk_zebra", "Zebra", Skin, 500),
            C("sk_candy", "Candy cane", Skin, 600),
            C("sk_ice", "Ice", Skin, 800),
            C("sk_chrome", "Chrome", Skin, 1000),
            C("sk_gold", "Gold", Skin, 1500),
            C("sk_galaxy", "Galaxy", Skin, ach: "level50"),
            C("sk_rainbow", "Rainbow", Skin, pts: 500000),

            C("ti_rookie", "Rookie", Title, free: true),
            C("ti_buddy", "Brick Buddy", Title, ach: "clear10"),
            C("ti_combo", "Combo King", Title, ach: "combo24"),
            C("ti_boss", "Boss Breaker", Title, ach: "boss5"),
            C("ti_twin", "Twin Master", Title, ach: "twin25"),
            C("ti_gift", "Gift Giver", Title, ach: "gift50"),
            C("ti_perfect", "Untouchable", Title, ach: "perfect10"),
            C("ti_online", "Globetrotter", Title, ach: "online10"),
            C("ti_legend", "Legend", Title, ach: "level50"),
            C("ti_million", "Millionaire", Title, pts: 1000000),

            C("em_nice", "Nice!", Emote, free: true),
            C("em_thanks", "Thanks!", Emote, free: true),
            C("em_sorry", "Sorry!", Emote, free: true),
            C("em_go", "Go go go!", Emote, 150),
            C("em_wow", "Wow!", Emote, 150),
            C("em_haha", "Haha!", Emote, 150),
            C("em_letsgo", "Let's go!", Emote, 200),
            C("em_gg", "GG!", Emote, 300),
            C("em_love", "Best mate ever!", Emote, ach: "online1"),
        };

        public static Cos Find(string id)
        {
            foreach (var c in All) if (c.id == id) return c;
            return null;
        }

        public static List<Cos> OfKind(int k) => new List<Cos>(System.Array.FindAll(All, c => c.kind == k));

        static readonly string[] Defaults = { "tr_none", "fx_squares", "sk_theme", "ti_rookie" };

        /// <summary>The equipped item of a kind (trail, effect, skin, title).</summary>
        public static string Equipped(int kind)
        {
            string id = PlayerPrefs.GetString("equip_" + kind, Defaults[kind]);
            var c = Find(id);
            return c != null && c.Owned ? id : Defaults[kind];
        }

        public static void Equip(Cos c) { if (c.kind < 4) PlayerPrefs.SetString("equip_" + c.kind, c.id); }

        /// <summary>What we send to our mate: trail, effect, skin, title.</summary>
        public static string Mine() => Equipped(Trail) + "," + Equipped(Effect) + "," + Equipped(Skin) + "," + Equipped(Title);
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
            A("twin1", "Twins", "Break a twin pair", "twins", 1, 50),
            A("twin25", "Twin Master", "Break 25 twin pairs", "twins", 25, 300),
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
            A("lives5", "Full House", "Have 5 lives at once", "lives5", 1, 150),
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
