using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    /// <summary>Gold, awards, emotes, and the look (theme + cosmetics) we swap with our mate online.</summary>
    public partial class Game
    {
        bool lostThisLevel;
        int goldPoints;               // points not yet turned into gold (10 gold per 1,000)

        void Award(List<Achievement> got)
        {
            if (got == null || shots) return;
            foreach (var a in got)
            {
                Toast("Award: " + a.name + "  +" + a.gold + " gold", 2.6f);
                Sfx.I.Play("catch", 1f, 1.2f);
            }
        }

        void LevelCleared()
        {
            if (shots) return;
            int gold = 20 + 5 * sim.level;
            if (sim.boss) gold *= 2;
            Save.Gold += gold;
            Toast("+" + gold + " gold", 2f);
            Award(Achievements.Add("clears"));
            if (sim.level >= Level.Count) Award(Achievements.Add("level50"));
            if (!lostThisLevel) Award(Achievements.Add("perfects"));
            Save.Flush();
        }

        /// <summary>Called every frame with the team points just scored.</summary>
        void AfterPoints(int gained)
        {
            if (shots) return;
            if (gained > 0)
            {
                goldPoints += gained;
                if (goldPoints >= 1000) { Save.Gold += 10 * (goldPoints / 1000); goldPoints %= 1000; }
                Award(Achievements.Check());
                Award(Achievements.Max("bestscore", sim.Total));
            }
            if (sim.lives >= 5) Award(Achievements.Max("lives5", 1));
        }

        // ------------------------------------------------------------------ the look we swap online
        void SendLook()
        {
            if (!net.Active) return;
            net.Send("T|" + th.Serialize());
            net.Send("C|" + Cos.Mine());
        }

        void ReadLook()
        {
            var t = Theme.Parse(net.partnerTheme);
            pth = t;
            if (net.partnerCos.Length > 0)
            {
                var p = net.partnerCos.Split(',');
                if (p.Length >= 4) pcos = p;
            }
        }

        string PartnerTitle()
        {
            if (mode == Mode.Solo) return "Computer";
            var c = Cos.Find(Pc(3));
            return c != null ? c.name : "";
        }

        // ------------------------------------------------------------------ emotes
        class Bubble { public string text; public float t; }
        readonly Bubble[] bubbles = { new Bubble(), new Bubble() };    // 0 me, 1 my mate
        bool emoteMenu;

        /// <summary>who: 0 me, 1 my mate (or Buddy).</summary>
        void Emote(int who, string text)
        {
            bubbles[who].text = text;
            bubbles[who].t = 2.4f;
            if (who == 1) Sfx.I.Play("gift", 0.6f, 1.4f);
        }

        void SendEmote(Cos c)
        {
            Emote(0, c.name);
            net.Send("E|" + c.name);
            emoteMenu = false;
            if (!shots) Award(Achievements.Add("emotes"));
        }

        void TickBubbles(float dt)
        {
            foreach (var b in bubbles) if (b.t > 0f) b.t -= dt;
        }

        // ------------------------------------------------------------------ quick join
        bool quickJoin;
        float quickT;

        void QuickJoinTick(float dt)
        {
            if (!quickJoin) return;
            quickT += dt;
            if (net.state == Net.St.Browsing)
            {
                var open = net.OpenRooms();
                if (open.Count > 0) { quickJoin = false; net.Join(open[0].code); onlineStep = 1; return; }
            }
            if (quickT > 5f || net.state == Net.St.Failed)
            {
                quickJoin = false;
                if (net.state != Net.St.Failed) Note("No open rooms right now. Make one, or wait here for one.");
            }
        }
    }
}
