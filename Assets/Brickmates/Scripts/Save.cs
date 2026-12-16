using UnityEngine;

namespace Brickmates
{
    /// <summary>Everything the game keeps on the phone (PlayerPrefs).</summary>
    public static class Save
    {
        public static bool Sound { get => PlayerPrefs.GetInt("sound", 1) == 1; set => PlayerPrefs.SetInt("sound", value ? 1 : 0); }
        public static bool Vibrate { get => PlayerPrefs.GetInt("vibrate", 1) == 1; set => PlayerPrefs.SetInt("vibrate", value ? 1 : 0); }

        /// <summary>The theme in use, as an index for Theme.Get (stored by id, so new themes never shift it).</summary>
        public static int Theme
        {
            get
            {
                string id = PlayerPrefs.GetString("themeid", "");
                if (id.Length == 0 && PlayerPrefs.HasKey("theme"))
                {
                    // 0.1/0.2 saved an index: 13 built-in themes, then the 5 slots
                    string[] old = { "neon", "pastel", "pixel", "notebook", "ocean", "candy", "lava", "christmas", "easter", "valentine", "halloween", "lunar", "summer" };
                    int i = PlayerPrefs.GetInt("theme", 0);
                    id = i >= 0 && i < old.Length ? old[i] : "custom" + (i - old.Length);
                    PlayerPrefs.SetString("themeid", id);
                }
                int k = Brickmates.Theme.IndexOfId(id);
                return k < 0 ? 0 : k;
            }
            set
            {
                var t = Brickmates.Theme.Get(value);
                if (t != null) PlayerPrefs.SetString("themeid", t.id);
            }
        }

        /// <summary>Highest level you can play (1–50).</summary>
        public static int MaxLevel { get => Mathf.Clamp(PlayerPrefs.GetInt("maxlevel", 1), 1, Level.Count); set => PlayerPrefs.SetInt("maxlevel", Mathf.Clamp(value, 1, Level.Count)); }
        public static int LastLevel { get => Mathf.Clamp(PlayerPrefs.GetInt("lastlevel", 1), 1, Level.Count); set => PlayerPrefs.SetInt("lastlevel", value); }

        public static long Points { get => long.Parse(PlayerPrefs.GetString("points", "0")); set => PlayerPrefs.SetString("points", value.ToString()); }
        public static int Best { get => PlayerPrefs.GetInt("best", 0); set => PlayerPrefs.SetInt("best", value); }
        public static bool SeenHelp { get => PlayerPrefs.GetInt("seenhelp", 0) == 1; set => PlayerPrefs.SetInt("seenhelp", value ? 1 : 0); }

        public static string Id
        {
            get
            {
                string id = PlayerPrefs.GetString("pid", "");
                if (id.Length < 8)
                {
                    const string abc = "abcdefghijkmnpqrstuvwxyz23456789";
                    var sb = new System.Text.StringBuilder();
                    var r = new System.Random();
                    for (int i = 0; i < 10; i++) sb.Append(abc[r.Next(abc.Length)]);
                    id = sb.ToString();
                    PlayerPrefs.SetString("pid", id);
                    PlayerPrefs.Save();
                }
                return id;
            }
        }

        public static string Name
        {
            get
            {
                string n = PlayerPrefs.GetString("name", "");
                if (n.Length == 0) { n = "Player " + Random.Range(1000, 9999); PlayerPrefs.SetString("name", n); }
                return n;
            }
            set
            {
                string n = (value ?? "").Replace("|", "").Replace(";", "").Trim();
                if (n.Length > 14) n = n.Substring(0, 14);
                if (n.Length > 0) PlayerPrefs.SetString("name", n);
            }
        }

        /// <summary>Event themes you have unlocked for good.</summary>
        public static bool EventThemeOwned(Fest f) => PlayerPrefs.GetInt("evtheme_" + (int)f, 0) == 1;
        public static void OwnEventTheme(Fest f) => PlayerPrefs.SetInt("evtheme_" + (int)f, 1);

        public static int Gold { get => PlayerPrefs.GetInt("gold", 0); set => PlayerPrefs.SetInt("gold", Mathf.Max(0, value)); }
        public static bool Owns(string id) => PlayerPrefs.GetInt("own_" + id, 0) == 1;
        public static void Own(string id) => PlayerPrefs.SetInt("own_" + id, 1);

        /// <summary>Make new rooms public (listed) or private (code only).</summary>
        public static bool PublicRooms { get => PlayerPrefs.GetInt("pubrooms", 1) == 1; set => PlayerPrefs.SetInt("pubrooms", value ? 1 : 0); }

        public static void Flush() => PlayerPrefs.Save();
    }
}
