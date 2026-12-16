using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    public class Ball
    {
        public Vector2 p, v;
        public int owner = -1;       // paddle that hit it last
        public bool held;
        public int holder;
        public float holdOff, holdT, super;
    }

    public class Gift
    {
        public const int Wide = 0, Sticky = 1, Slow = 2, Multi = 3, Life = 4;
        public static readonly string[] Names = { "WIDE", "STICKY", "SLOW", "MULTI", "+1 LIFE" };
        public Vector2 p;
        public int type, to;
    }

    public class Paddle
    {
        public float x, target, wideT;
        public int sticky, taps, tapsSeen;
        public bool ai;
        public float aiErr, aiThink;
        // where the paddle was lately (for a remote player whose position arrives a little late)
        public readonly float[] hx = new float[16];
        public readonly float[] ht = new float[16];
        public int hn;

        public float Half => Sim.PadHalf * (wideT > 0f ? 1.5f : 1f);

        public void Remember(float t, float px)
        {
            hx[hn % 16] = px; ht[hn % 16] = t; hn++;
        }
    }

    public struct Ev
    {
        public const int PaddleHit = 0, BrickHit = 1, Break = 2, Steel = 3, TwinArm = 4, TwinBreak = 5, GiftDrop = 6, GiftCatch = 7,
            LifeLost = 8, Super = 9, Clear = 10, Over = 11, BossHit = 12, Wall = 13, BossDown = 14, Launch = 15, GiftMiss = 16;
        public int seq, type, a, o;      // o = player whose ball it was (-1 none)
        public float x, y;
    }

    /// <summary>
    /// The game itself. Paddle 0 is at the bottom (the host, or you when playing with Buddy),
    /// paddle 1 at the top. Only the host (or a solo game) runs this; a joined phone just draws
    /// the snapshots the host sends.
    /// </summary>
    public class Sim
    {
        public const float HalfW = 4.5f, PadY = 7.0f, OutY = 8.2f, BallR = 0.17f, PadHalf = 0.95f, PadThick = 0.15f;
        public static readonly Vector2 BossHalf = new Vector2(1.35f, 0.42f);

        public int level = 1;
        public List<Brick> bricks = new List<Brick>();
        public List<Ball> balls = new List<Ball>();
        public List<Gift> gifts = new List<Gift>();
        public Paddle[] pad = { new Paddle(), new Paddle() };
        public int lives = 3, chain, lastHitter = -1;
        public int[] score = new int[2];
        public float slowT, time;
        public bool boss, cleared, over, god, remote1;
        public float bossX, bossT;
        public int bossHp, bossMax;
        public readonly List<Ev> events = new List<Ev>();
        public int evSeq;
        public int pointsGained;     // points scored since last read (for the event and lifetime totals)
        System.Random rng = new System.Random();

        public int Mult => 1 + Mathf.Min(chain, 8) / 2;
        public float Meter => balls.Exists(b => b.super > 0f) ? 1f : (chain % 8) / 8f;
        public int Total => score[0] + score[1];

        public void Start(int lv, int keepLives = -1)
        {
            level = lv;
            bricks = Level.Build(lv, out boss);
            balls.Clear(); gifts.Clear();
            cleared = over = false;
            chain = 0; lastHitter = -1; slowT = 0f;
            if (keepLives > 0) lives = keepLives; else { lives = 3; score[0] = score[1] = 0; }
            bossMax = bossHp = boss ? Level.BossHp(lv) : 0;
            bossX = 0f; bossT = 0f;
            foreach (var p in pad) { p.wideT = 0f; p.sticky = 0; p.x = p.target = 0f; }
            Serve(rng.Next(2));
        }

        void Serve(int who)
        {
            balls.Add(new Ball { held = true, holder = who, holdOff = 0f, holdT = 0f, p = new Vector2(pad[who].x, PadSide(who) * (PadY - PadThick - BallR - 0.02f)) });
        }

        public static float PadSide(int i) => i == 0 ? -1f : 1f;

        void Emit(int type, float x, float y, int a = 0, int o = -1)
        {
            events.Add(new Ev { seq = ++evSeq, type = type, x = x, y = y, a = a, o = o });
            if (events.Count > 24) events.RemoveAt(0);
        }

        float Speed => Level.BallSpeed(level) * (slowT > 0f ? 0.72f : 1f);

        public void Launch(Ball b)
        {
            if (!b.held) return;
            b.held = false;
            float ang = (b.holdOff / pad[b.holder].Half) * 40f + (float)(rng.NextDouble() - 0.5) * 24f;
            ang = Mathf.Clamp(ang, -50f, 50f) * Mathf.Deg2Rad;
            b.v = new Vector2(Mathf.Sin(ang), -PadSide(b.holder) * Mathf.Cos(ang)) * Speed;
            b.owner = b.holder;
            Emit(Ev.Launch, b.p.x, b.p.y, b.holder);
        }

        /// <summary>A tap from player i: launches or releases the ball they hold.</summary>
        public void Tap(int i)
        {
            foreach (var b in balls) if (b.held && b.holder == i) Launch(b);
        }

        public void Step(float dt)
        {
            if (cleared || over) return;
            time += dt;
            if (slowT > 0f) slowT -= dt;
            for (int i = 0; i < 2; i++)
            {
                var p = pad[i];
                if (p.wideT > 0f) p.wideT -= dt;
                if (p.ai) Ai(i, dt);
                if (p.taps != p.tapsSeen) { p.tapsSeen = p.taps; Tap(i); }
                float lim = HalfW - p.Half;
                p.target = Mathf.Clamp(p.target, -lim, lim);
                p.x = Mathf.MoveTowards(p.x, p.target, 34f * dt);
                p.x = Mathf.Clamp(p.x, -lim, lim);
            }
            if (boss && bossHp > 0)
            {
                bossT += dt;
                bossX = Mathf.Sin(bossT * (0.55f + level * 0.004f)) * (HalfW - BossHalf.x - 0.3f);
            }
            foreach (var b in bricks) { if (b.armed > 0f) b.armed -= dt; if (b.flash > 0f) b.flash -= dt; }

            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.004f), 1, 12);
            float h = dt / n;
            for (int s = 0; s < n; s++)
                for (int k = balls.Count - 1; k >= 0; k--) StepBall(balls[k], h);

            for (int k = balls.Count - 1; k >= 0; k--)
            {
                var b = balls[k];
                if (Mathf.Abs(b.p.y) > OutY)
                {
                    balls.RemoveAt(k);
                    if (balls.Count == 0) LoseLife(b.p.y < 0 ? 0 : 1);
                }
            }
            StepGifts(dt);

            if (!cleared && !over)
            {
                bool left = false;
                foreach (var b in bricks) if (b.Alive && b.Breakable) { left = true; break; }
                if (boss) left = bossHp > 0;
                if (!left)
                {
                    cleared = true;
                    int bonus = 500 + 100 * lives;
                    score[0] += bonus / 2; score[1] += bonus - bonus / 2;
                    pointsGained += bonus;
                    Emit(Ev.Clear, 0, 0);
                }
            }
        }

        void LoseLife(int side)
        {
            chain = 0;
            gifts.Clear();
            if (!god) lives--;
            Emit(Ev.LifeLost, 0, PadSide(side) * PadY, side);
            if (lives <= 0) { over = true; Emit(Ev.Over, 0, 0); return; }
            Serve(side);
        }

        void StepBall(Ball b, float dt)
        {
            if (b.held)
            {
                var hp = pad[b.holder];
                b.holdOff = Mathf.Clamp(b.holdOff, -hp.Half * 0.8f, hp.Half * 0.8f);
                b.p = new Vector2(hp.x + b.holdOff, PadSide(b.holder) * (PadY - PadThick - BallR - 0.02f));
                b.holdT += dt;
                // a stuck ball lets go by itself; a serve too, so nobody waits for ever
                if (b.holdT > (b.owner >= 0 ? 2.5f : 4f)) Launch(b);
                return;
            }
            if (b.super > 0f) b.super -= dt;

            // keep the speed and never let the ball travel too flat
            float sp = Speed;
            var v = b.v;
            if (Mathf.Abs(v.y) < sp * 0.32f) v.y = Mathf.Sign(v.y == 0f ? 1f : v.y) * sp * 0.32f;
            v = v.normalized * Mathf.MoveTowards(v.magnitude, sp, 6f * dt);
            b.v = v;
            b.p += b.v * dt;

            // side walls
            if (b.p.x < -HalfW + BallR && b.v.x < 0f) { b.p.x = -HalfW + BallR; b.v.x = -b.v.x; Emit(Ev.Wall, b.p.x, b.p.y); }
            if (b.p.x > HalfW - BallR && b.v.x > 0f) { b.p.x = HalfW - BallR; b.v.x = -b.v.x; Emit(Ev.Wall, b.p.x, b.p.y); }

            // paddles
            for (int i = 0; i < 2; i++)
            {
                float sd = PadSide(i);
                bool toward = sd < 0 ? b.v.y < 0f : b.v.y > 0f;
                if (!toward) continue;
                float face = sd * (PadY - PadThick);
                float depth = sd < 0 ? face - (b.p.y - BallR) : (b.p.y + BallR) - face;
                if (depth < 0f || depth > PadThick * 2f + 0.25f) continue;
                if (!HitsPaddle(i, b.p.x, out float px)) continue;
                var p = pad[i];
                float off = Mathf.Clamp((b.p.x - px) / (p.Half + BallR), -1f, 1f);
                float ang = off * 60f * Mathf.Deg2Rad;
                b.v = new Vector2(Mathf.Sin(ang), -sd * Mathf.Cos(ang)) * Speed;
                b.p.y = face - sd * BallR;
                if (lastHitter >= 0 && lastHitter != i)
                {
                    chain++;
                    if (chain % 8 == 0) { b.super = 3.5f; Emit(Ev.Super, b.p.x, b.p.y, i); }
                }
                lastHitter = i;
                b.owner = i;
                Emit(Ev.PaddleHit, b.p.x, b.p.y, i);
                if (p.sticky > 0)
                {
                    p.sticky--;
                    b.held = true; b.holder = i; b.holdOff = b.p.x - p.x; b.holdT = 0f;
                }
                return;
            }

            // boss
            if (boss && bossHp > 0)
            {
                var bc = new Vector2(bossX, 0f);
                if (Collide(b, bc, BossHalf, true))
                {
                    int dmg = b.super > 0f ? 3 : 1;
                    bossHp = Mathf.Max(0, bossHp - dmg);
                    Add(b.owner, 20 * Mult);
                    Emit(bossHp == 0 ? Ev.BossDown : Ev.BossHit, b.p.x, b.p.y, 0, b.owner);
                    return;
                }
            }

            // bricks (one per step)
            for (int k = 0; k < bricks.Count; k++)
            {
                var br = bricks[k];
                if (!br.Alive) continue;
                bool pierce = b.super > 0f && br.Breakable && br.kind != Brick.Twin;
                if (!Collide(b, new Vector2(br.x, br.y), Level.BrickHalf, !pierce)) continue;
                HitBrick(k, b);
                return;
            }
        }

        /// <summary>Is the ball over paddle i? For a remote player, any spot they were at in the last 0.3 s counts.</summary>
        bool HitsPaddle(int i, float bx, out float px)
        {
            var p = pad[i];
            float reach = p.Half + BallR + 0.04f;
            px = p.x;
            if (Mathf.Abs(bx - p.x) <= reach) return true;
            if (i == 1 && remote1)
            {
                float best = float.MaxValue;
                for (int k = 0; k < Mathf.Min(p.hn, 16); k++)
                {
                    if (time - p.ht[k] > 0.3f) continue;
                    float dd = Mathf.Abs(bx - p.hx[k]);
                    if (dd < best) { best = dd; px = p.hx[k]; }
                }
                if (best <= reach + 0.1f) return true;
            }
            return false;
        }

        /// <summary>Circle against a box: pushes the ball out and bounces it when bounce is on.</summary>
        bool Collide(Ball b, Vector2 c, Vector2 half, bool bounce)
        {
            float dx = b.p.x - c.x, dy = b.p.y - c.y;
            float qx = Mathf.Clamp(dx, -half.x, half.x), qy = Mathf.Clamp(dy, -half.y, half.y);
            float ex = dx - qx, ey = dy - qy;
            if (ex * ex + ey * ey > BallR * BallR) return false;
            if (!bounce) return true;
            float px = half.x + BallR - Mathf.Abs(dx), py = half.y + BallR - Mathf.Abs(dy);
            if (px < py)
            {
                b.p.x += Mathf.Sign(dx) * px;
                if (Mathf.Sign(b.v.x) != Mathf.Sign(dx)) b.v.x = -b.v.x;
            }
            else
            {
                b.p.y += Mathf.Sign(dy) * py;
                if (Mathf.Sign(b.v.y) != Mathf.Sign(dy)) b.v.y = -b.v.y;
            }
            return true;
        }

        void Add(int who, int pts)
        {
            if (who < 0) who = 0;
            score[who] += pts;
            pointsGained += pts;
        }

        void HitBrick(int k, Ball b)
        {
            var br = bricks[k];
            br.flash = 0.15f;
            if (br.kind == Brick.Steel) { Emit(Ev.Steel, br.x, br.y); return; }
            if (br.kind == Brick.Twin)
            {
                var mate = br.twin >= 0 ? bricks[br.twin] : null;
                if (mate != null && mate.Alive && mate.armed > 0f)
                {
                    br.hp = 0; mate.hp = 0;
                    Add(b.owner, 100 * Mult);
                    Emit(Ev.TwinBreak, (br.x + mate.x) * 0.5f, br.y, k, b.owner);
                    MaybeGift(br, b, 0.5f);
                }
                else { br.armed = 1.5f; Emit(Ev.TwinArm, br.x, br.y, k); }
                return;
            }
            br.hp--;
            if (br.hp > 0) { Emit(Ev.BrickHit, br.x, br.y, k, b.owner); return; }
            Add(b.owner, 10 * Mult);
            Emit(Ev.Break, br.x, br.y, k, b.owner);
            MaybeGift(br, b, 0.13f);
        }

        void MaybeGift(Brick br, Ball b, float chance)
        {
            if (rng.NextDouble() > chance || gifts.Count >= 4) return;
            // gifts fly to your mate: the player who did NOT hit this ball
            int to = b.owner < 0 ? rng.Next(2) : 1 - b.owner;
            double r = rng.NextDouble();
            int type = r < 0.27 ? Gift.Wide : r < 0.48 ? Gift.Sticky : r < 0.69 ? Gift.Slow : r < 0.93 ? Gift.Multi : Gift.Life;
            gifts.Add(new Gift { p = new Vector2(br.x, br.y), type = type, to = to });
            Emit(Ev.GiftDrop, br.x, br.y, to);
        }

        void StepGifts(float dt)
        {
            for (int k = gifts.Count - 1; k >= 0; k--)
            {
                var g = gifts[k];
                float sd = PadSide(g.to);
                g.p.y += sd * 4.2f * dt;
                var p = pad[g.to];
                float face = sd * (PadY - PadThick);
                if (Mathf.Abs(g.p.y) >= Mathf.Abs(face) - 0.2f && Mathf.Abs(g.p.y) <= PadY + 0.3f && Mathf.Abs(g.p.x - p.x) <= p.Half + 0.35f)
                {
                    Apply(g);
                    Emit(Ev.GiftCatch, g.p.x, g.p.y, g.to * 8 + g.type);
                    gifts.RemoveAt(k);
                }
                else if (Mathf.Abs(g.p.y) > OutY) { gifts.RemoveAt(k); Emit(Ev.GiftMiss, g.p.x, g.p.y, g.to); }
            }
        }

        void Apply(Gift g)
        {
            var p = pad[g.to];
            switch (g.type)
            {
                case Gift.Wide: p.wideT = 12f; break;
                case Gift.Sticky: p.sticky = 3; break;
                case Gift.Slow: slowT = 10f; break;
                case Gift.Life: lives = Mathf.Min(5, lives + 1); break;
                case Gift.Multi:
                    var src = balls.FindAll(x => !x.held);
                    if (src.Count == 0) src = balls;
                    foreach (var b in src.ToArray())
                    {
                        if (balls.Count >= 6) break;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var v = Quaternion.Euler(0, 0, 25f * s) * (b.held ? new Vector2(0f, -PadSide(b.holder)) * Speed : b.v);
                            balls.Add(new Ball { p = b.p, v = v, owner = b.owner, super = b.super });
                        }
                    }
                    break;
            }
        }

        // ---------------- computer partner ----------------
        void Ai(int i, float dt)
        {
            var p = pad[i];
            float sd = PadSide(i);
            p.aiThink -= dt;
            // the ball coming to us that arrives first
            Ball best = null; float bestT = float.MaxValue;
            foreach (var b in balls)
            {
                if (b.held) { if (b.holder == i) { best = b; bestT = -1f; } continue; }
                if (Mathf.Sign(b.v.y) != Mathf.Sign(sd)) continue;
                float t = (sd * (PadY - PadThick) - b.p.y) / b.v.y;
                if (t >= 0f && t < bestT) { bestT = t; best = b; }
            }
            float goal;
            if (best != null && bestT < 0f)
            {
                // holding the ball: aim a little, then serve
                goal = Mathf.Sin(time * 1.3f + i) * 1.5f;
                if (best.holdT > 0.9f) Launch(best);
            }
            else if (best != null)
            {
                float x = best.p.x + best.v.x * bestT;
                // fold the path back into the walls
                float w = HalfW - BallR, period = 4f * w;
                float m = Mathf.Repeat(x + w, period);
                x = m < 2f * w ? m - w : 3f * w - m;
                if (p.aiThink <= 0f)
                {
                    p.aiThink = 0.6f;
                    p.aiErr = (float)(rng.NextDouble() - 0.5) * p.Half * 0.9f;
                    if (rng.NextDouble() < 0.04) p.aiErr = (rng.NextDouble() < 0.5 ? -1f : 1f) * (p.Half + 0.6f);
                }
                goal = x + p.aiErr;
            }
            else
            {
                // nothing coming: catch a gift heading our way, else drift to the middle
                goal = 0f;
                foreach (var g in gifts) if (g.to == i) { goal = g.p.x; break; }
            }
            p.target = Mathf.MoveTowards(p.target, goal, 11f * dt);
        }
    }
}
