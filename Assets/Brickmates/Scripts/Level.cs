using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    public class Brick
    {
        public const int Normal = 0, Tough = 1, Steel = 2, Twin = 3;
        public float x, y;
        public int row, col, kind, hp, twin = -1;
        public float armed, flash;
        public bool Alive => hp != 0;
        public bool Breakable => kind != Steel;
    }

    /// <summary>
    /// 50 levels in 5 worlds, made from patterns. Bricks sit in the middle of the field so both players
    /// get the same chances; every level is mirror-symmetric left to right. Every 10th level has a boss.
    /// </summary>
    public static class Level
    {
        public const int Count = 50, Cols = 8;
        public const float CellW = 1.0f, CellH = 0.5f;
        public static readonly Vector2 BrickHalf = new Vector2(0.47f, 0.22f);

        static readonly string[] Worlds = { "Starter Yard", "Twin Town", "Steel Works", "Rush Hour", "Grand Finale" };
        public static string WorldName(int level) => Worlds[Mathf.Clamp((level - 1) / 10, 0, 4)];
        public static bool IsBoss(int level) => level % 10 == 0;
        public static int BossHp(int level) => 16 + 6 * (level / 10);

        static int Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (int)(h & 0x7fffffff);
            }
        }

        static bool Pattern(int p, int c, int r, int R, int level)
        {
            int m = Mathf.Min(c, Cols - 1 - c);                 // 0 = edge column, 3 = centre
            float mr = Mathf.Abs(r - (R - 1) * 0.5f);            // distance from the middle row
            switch (p)
            {
                case 0: return true;
                case 1: return (c + r) % 2 == 0 || m == 3;
                case 2: return (3 - m) + mr * 1.3f <= 4.2f;
                case 3: return r == 0 || r == R - 1 || m == 0 || mr < 0.6f;
                case 4: return m != 1;
                case 5: return (3 - m) >= mr * 1.1f - 0.6f;
                case 6: return r % 2 == 0 || m == 3;
                case 7: return (m + r) % 3 != 0;
                case 8: return mr >= 1f || m >= 2;
                default: return Hash(m, r, level) % 4 != 0;
            }
        }

        public static List<Brick> Build(int level, out bool boss)
        {
            var list = new List<Brick>();
            boss = IsBoss(level);
            if (boss)
            {
                // two short walls guard the boss in the middle
                int n = 0;
                foreach (float y0 in new[] { 2.1f, -2.1f })
                    for (int r = 0; r < 2; r++)
                        for (int c = 0; c < Cols; c++)
                        {
                            int m = Mathf.Min(c, Cols - 1 - c);
                            if (r == 1 && m == 0) continue;
                            float y = y0 + (y0 > 0 ? r : -r) * CellH;
                            int kind = (level >= 30 && m == 3 && r == 0) ? Brick.Steel : (level >= 20 && r == 0) ? Brick.Tough : Brick.Normal;
                            list.Add(Make(c, y, n++ % 6, kind));
                        }
                return list;
            }

            int R = Mathf.Min(10, 5 + (level - 1) / 5);
            int pat = (level - 1) % 10;
            float top = (R - 1) * 0.5f * CellH;
            int world = (level - 1) / 10;
            for (int r = 0; r < R; r++)
                for (int c = 0; c < Cols; c++)
                {
                    if (!Pattern(pat, c, r, R, level)) continue;
                    int m = Mathf.Min(c, Cols - 1 - c);
                    int h = Hash(m, r, level * 7 + 1);
                    int kind = Brick.Normal;
                    float tough = Mathf.Min(0.4f, Mathf.Max(0f, (level - 3) * 0.025f));
                    if ((h % 1000) / 1000f < tough) kind = Brick.Tough;
                    if (level >= 12 && m == 3 - (r % 2) && (r == 1 || r == R - 2) && h % 3 == 0) kind = Brick.Steel;
                    list.Add(Make(c, top - r * CellH, r * 6 / R, kind));
                }

            // twins: mirror pairs on one row, hit both within 1.5 s to break them
            int twins = level >= 3 ? Mathf.Min(4, 1 + level / 8) : 0;
            var used = new HashSet<int>();
            for (int t = 0, tries = 0; t < twins && tries < 60; tries++)
            {
                int k = Hash(t, tries, level) % list.Count;
                var b = list[k];
                if (b.col >= Cols / 2 || b.kind == Brick.Steel || used.Contains(k)) continue;
                int j = list.FindIndex(o => o.col == Cols - 1 - b.col && Mathf.Abs(o.y - b.y) < 0.01f);
                if (j < 0 || used.Contains(j) || list[j].kind == Brick.Steel || Mathf.Abs(b.col - list[j].col) < 2) continue;
                b.kind = Brick.Twin; b.hp = 1; b.twin = j;
                list[j].kind = Brick.Twin; list[j].hp = 1; list[j].twin = k;
                used.Add(k); used.Add(j);
                t++;
            }
            // keep the row colours, but never let a world look the same twice
            foreach (var b in list) b.row = (b.row + world) % 6;
            return list;
        }

        static Brick Make(int c, float y, int row, int kind)
        {
            return new Brick
            {
                col = c, x = -((Cols - 1) * 0.5f) * CellW + c * CellW, y = y, row = row, kind = kind,
                hp = kind == Brick.Steel ? -1 : kind == Brick.Tough ? 2 : 1,
            };
        }

        public static float BallSpeed(int level) => Mathf.Min(12f, 8.2f + level * 0.08f);
    }
}
