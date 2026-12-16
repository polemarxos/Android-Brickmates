using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    /// <summary>
    /// Extra animation: 3D shards, impact rings and sparks, shockwaves, slow motion on a lost ball,
    /// the level-clear wave, bricks dropping in at the start, power-ups flying into the HUD,
    /// laser muzzle flashes and scorch marks.
    /// </summary>
    public partial class Game
    {
        // particle styles added here: 12 shard (fake 3D), 13 impact ring, 14 shockwave, 15 muzzle flash, 16 dust puff, 17 falling spark
        float GravY => me == 1 && screen == Scr.Play ? 1f : -1f;   // "down" on this phone, in world y

        /// <summary>Little 3D chips that fly up, spin, fall back, bounce once and fade.</summary>
        void Shards(Vector2 at, Color c, int n, float power = 1f)
        {
            for (int i = 0; i < n && particles.Count < 480; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), sp = Random.Range(1.2f, 4.2f) * power;
                var col = Color.Lerp(c, i % 3 == 0 ? Color.white : Color.black, Random.Range(0f, 0.25f));
                col.a = 1f;
                particles.Add(new Part
                {
                    p = at + new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.15f, 0.15f)),
                    v = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f) * sp,
                    z = Random.Range(0f, 0.15f), vz = Random.Range(2.5f, 5.5f) * power,
                    life = 0f, max = Random.Range(0.75f, 1.15f), size = Random.Range(0.045f, 0.1f),
                    rot = Random.Range(0f, 360f), spin = Random.Range(-720f, 720f), c = col, style = 12,
                });
            }
        }

        void Sparks(Vector2 at, Color c, int n, bool fall, float speed = 1f)
        {
            for (int i = 0; i < n && particles.Count < 480; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), sp = Random.Range(3f, 8f) * speed;
                particles.Add(new Part
                {
                    p = at, v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp,
                    life = 0f, max = Random.Range(0.18f, fall ? 0.55f : 0.32f), size = 0.04f,
                    c = Color.Lerp(c, Color.white, Random.Range(0.2f, 0.7f)), style = fall ? 17 : 4,
                });
            }
        }

        void Ring(Vector2 at, Color c, float size = 1f) => particles.Add(new Part { p = at, life = 0f, max = 0.28f, size = size, c = c, style = 13 });
        void Shockwave(Vector2 at, Color c) => particles.Add(new Part { p = at, life = 0f, max = 0.6f, size = 1f, c = c, style = 14 });
        void Muzzle(Vector2 at, Color c) => particles.Add(new Part { p = at, life = 0f, max = 0.12f, size = 1f, c = c, rot = Random.Range(0f, 72f), style = 15 });
        void Puff(Vector2 at, Color c) => particles.Add(new Part { p = at, life = 0f, max = 0.4f, size = 1f, c = c, style = 16 });

        /// <summary>Moves the 3D shards and falling sparks (called from Particles).</summary>
        static void StepPart(ref Part q, float dt, float grav)
        {
            if (q.style == 12)
            {
                q.vz -= 14f * dt; q.z += q.vz * dt;
                if (q.z < 0f) { q.z = 0f; if (q.vz < -1f) { q.vz = -q.vz * 0.35f; q.v *= 0.5f; q.spin *= 0.5f; } else q.vz = 0f; }
                q.v *= 1f - 1.5f * dt;
            }
            else if (q.style == 17) q.v += new Vector2(0f, grav * 14f) * dt;
        }

        void DrawFxParticle(Part q, float k, float a, Color c, float rot)
        {
            switch (q.style)
            {
                case 12:
                {
                    float zs = 1f + q.z * 0.35f;
                    var half = new Vector2(q.size * 1.5f, q.size) * zs;
                    float fade = k > 0.7f ? (1f - k) / 0.3f : 1f;
                    // shadow on the floor, further away the higher the chip flies
                    draw.Shape(q.p + V(0.06f + q.z * 0.18f, -0.08f - q.z * 0.3f), half, new Color(0, 0, 0, 0.35f * fade), Draw.SRect, q.size * 0.3f, 0f, 0.03f, rot: rot);
                    var under = Mul(q.c, 0.5f); under.a = fade;
                    draw.Shape(q.p + V(0f, -0.03f * zs), half, under, Draw.SRect, q.size * 0.3f, rot: rot);
                    var top = q.c; top.a = fade;
                    draw.Shape(q.p, half, top, Draw.SRect, q.size * 0.3f, 0f, 0f, Pat.None, 0.3f, default, rot, 1f);
                    break;
                }
                case 13:
                {
                    float r = (0.08f + k * 0.5f) * q.size;
                    draw.Shape(q.p, new Vector2(r, r * 0.8f), new Color(0, 0, 0, 0), Draw.SEllipse, 0f, 0.045f * (1f - k) + 0.01f, 0f, Pat.None, 0.3f, A(c, a, true));
                    break;
                }
                case 14:
                {
                    float e = 1f - (1f - k) * (1f - k);
                    float r = 0.3f + e * 3.2f;
                    draw.Soft(q.p, Vector2.one * r * 1.1f, A(c, 0.25f * a, true));
                    draw.Shape(q.p, new Vector2(r, r * 0.85f), new Color(0, 0, 0, 0), Draw.SEllipse, 0f, 0.18f * a + 0.02f, 0.25f, Pat.None, 0.3f, A(Color.Lerp(c, Color.white, 0.5f), a, true));
                    if (k < 0.3f) draw.Soft(q.p, Vector2.one * (1.4f - k * 2f), new Color(1f, 1f, 0.9f, 0.8f * (1f - k / 0.3f)));
                    break;
                }
                case 15:
                    draw.Soft(q.p, Vector2.one * 0.55f, A(c, 0.7f * a, true));
                    draw.Shape(q.p, Vector2.one * (0.26f - 0.1f * k), A(Color.white, a, true), Draw.SStar, rot: rot);
                    break;
                case 16:
                {
                    float r = 0.35f + k * 0.5f;
                    draw.Shape(q.p, new Vector2(r, r * 0.45f), new Color(0, 0, 0, 0), Draw.SEllipse, 0f, 0.07f, 0.1f, Pat.None, 0.3f, A(c, 0.45f * a, true));
                    break;
                }
                case 17:
                    draw.Line(q.p, q.p - q.v * 0.03f, 0.035f, c);
                    draw.Soft(q.p, Vector2.one * 0.1f, A(c, c.a * 0.7f, true));
                    break;
            }
        }

        // ------------------------------------------------------------------ slow motion when the last ball is lost
        float slowMo = 1f;
        bool slowWas;
        float lossT, lossSide;

        float SlowTarget(Sim s)
        {
            if (s.over || s.cleared || s.balls.Count != 1) return 1f;
            var b = s.balls[0];
            if (b.held) return 1f;
            float side = Mathf.Sign(b.p.y);
            if (s.pad[side < 0f ? 0 : 1].shield) return 1f;
            if (Mathf.Abs(b.p.y) < Sim.PadY - Sim.PadThick + 0.15f || b.v.y * side <= 0f) return 1f;
            return 0.25f;
        }

        void SlowMoTick(float dt)
        {
            float target = screen == Scr.Play && !paused ? SlowTarget(sim) : 1f;
            slowMo = Mathf.MoveTowards(slowMo, target, dt * (target < slowMo ? 8f : 3f));
            bool slow = target < 1f;
            if (slow && !slowWas) Sfx.I.Play("slowmo", 0.7f);
            slowWas = slow;
            if (lossT > 0f) lossT -= dt;
        }

        // ------------------------------------------------------------------ level clear wave
        float clearT = -1f;

        void ClearWave()
        {
            clearT = 0f;
            float fv = FieldHalfView;
            for (int s = -1; s <= 1; s += 2)
            {
                Burst(new Vector2(s * 4f, -fv * 0.6f * -GravY), Color.white, 24, 1);
                Burst(new Vector2(s * 4f, fv * 0.6f * -GravY), Color.white, 16, 1);
            }
        }

        void DrawClearWave(float hvw, float fv)
        {
            if (clearT < 0f) return;
            clearT += Time.deltaTime;
            if (clearT > 1.3f) { clearT = -1f; return; }
            float k = Mathf.Clamp01(clearT / 1.1f);
            float e = k * k * (3f - 2f * k);
            float y = Mathf.Lerp(-fv - 1f, fv + 1f, e);
            float a = Mathf.Sin(k * Mathf.PI);
            draw.Soft(V(0f, y), new Vector2(hvw * 1.5f, 1.4f), new Color(1f, 1f, 1f, 0.35f * a));
            draw.Shape(V(0f, y), new Vector2(hvw, 0.035f), new Color(1f, 1f, 1f, 0.95f * a), Draw.SRect, 0.035f, 0f, 0.3f);
            if (Random.value < 0.6f) Burst(V(Random.Range(-Sim.HalfW, Sim.HalfW), y), Color.white, 1, 2);
        }

        // ------------------------------------------------------------------ power-ups flying into the HUD
        class Flyer { public int type; public Vector2 from; public float t; }
        readonly List<Flyer> flyers = new List<Flyer>();
        readonly List<int> chipType = new List<int>();
        readonly List<float> chipFrac = new List<float>();

        void BuildChips()
        {
            chipType.Clear(); chipFrac.Clear();
            var p = sim.pad[me];
            bool g = mode == Mode.Guest;
            if (p.laserT > 0f) AddChip(Gift.Laser, g ? 1f : p.laserT / 8f);
            if (p.shield) AddChip(Gift.Shield, 1f);
            if (p.aimT > 0f) AddChip(Gift.Aim, g ? 1f : p.aimT / 10f);
            if (p.magnetT > 0f) AddChip(Gift.Magnet, g ? 1f : p.magnetT / 15f);
            if (p.shrinkT > 0f) AddChip(Gift.Shrink, g ? 1f : p.shrinkT / 8f);
            if (p.wideT > 0f) AddChip(Gift.Wide, g ? 1f : p.wideT / 12f);
            if (p.sticky > 0) AddChip(Gift.Sticky, p.sticky / 3f);
            if (sim.fireT > 0f) AddChip(Gift.Fire, sim.fireT / 6f);
            if (sim.bombs > 0) AddChip(Gift.Bomb, 1f);
            if (sim.doubleT > 0f) AddChip(Gift.Double, sim.doubleT / 10f);
            if (sim.slowT > 0f) AddChip(Gift.Slow, g ? 1f : sim.slowT / 10f);
        }

        void AddChip(int type, float f) { chipType.Add(type); chipFrac.Add(Mathf.Clamp01(f)); }

        Vector2 GuiToWorld(Vector2 g)
        {
            var w = cam.ScreenToWorldPoint(new Vector3(g.x * gs, Screen.height - g.y * gs, 0f));
            return new Vector2(w.x, w.y);
        }

        float ChipR => 34f / ppu;
        Vector2 ChipPos(int i) => GuiToWorld(new Vector2(30f + 40f + i * 90f, VH - barBot - 56f));

        /// <summary>The power-ups that are on, as small coins over my bar, each with a ring of dots for the time left.</summary>
        void DrawChips()
        {
            BuildChips();
            for (int i = 0; i < chipType.Count; i++)
            {
                int type = chipType[i];
                bool flying = false;
                foreach (var f in flyers) if (f.type == type) { flying = true; break; }
                if (flying) continue;
                var at = ChipPos(i);
                float r = ChipR;
                draw.Circle(at + V(0f, -0.03f), r * 1.32f, new Color(0f, 0f, 0f, 0.45f));
                const int N = 12;
                int lit = Mathf.CeilToInt(chipFrac[i] * N - 0.001f);
                for (int d = 0; d < N; d++)
                {
                    float ang = Mathf.PI * 0.5f - d * Mathf.PI * 2f / N;
                    var dp = at + V(Mathf.Cos(ang), Mathf.Sin(ang)) * r * 1.18f;
                    draw.Circle(dp, r * 0.09f, d < lit ? Color.Lerp(GiftCol[type], Color.white, 0.55f) : new Color(1f, 1f, 1f, 0.15f));
                }
                bool low = chipFrac[i] < 0.25f && chipFrac[i] < 1f;
                float blink = low ? 0.55f + 0.45f * Mathf.Sin(Time.time * 14f) : 1f;
                GiftCoin(type, at, r, blink, 1f, false);
            }
        }

        void Fly(int type, Vector2 from)
        {
            if (type == Gift.Multi) { Ring(from, Color.white, 1.6f); return; }
            flyers.Add(new Flyer { type = type, from = from, t = 0f });
        }

        void DrawFlyers()
        {
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                var f = flyers[i];
                f.t += Time.deltaTime / 0.6f;
                BuildChips();
                int slot = chipType.IndexOf(f.type);
                if (slot < 0) { flyers.RemoveAt(i); continue; }
                var to = ChipPos(slot);
                if (f.t >= 1f)
                {
                    flyers.RemoveAt(i);
                    Ring(to, Color.Lerp(GiftCol[f.type], Color.white, 0.4f), 1.4f);
                    Burst(to, GiftCol[f.type], 8, 2);
                    Sfx.I.Play("pop", 0.7f);
                    continue;
                }
                float k = f.t, e = 1f - (1f - k) * (1f - k);
                var ctrl = (f.from + to) * 0.5f + V(-1.5f, 2.2f);
                var p = Vector2.Lerp(Vector2.Lerp(f.from, ctrl, e), Vector2.Lerp(ctrl, to, e), e);
                float r = Mathf.Lerp(0.42f, ChipR, e) * (1f + 0.35f * Mathf.Sin(k * Mathf.PI));
                GiftCoin(f.type, p, r, 1f, Mathf.Cos(k * Mathf.PI * 4f), true);
            }
        }

        // ------------------------------------------------------------------ bricks dropping in at the start
        float dropT0 = -100f;
        readonly HashSet<Brick> landed = new HashSet<Brick>();
        float landSoundT;
        float dropTop, dropBot;

        void StartDrop() { dropT0 = Time.time; landed.Clear(); }

        void DropRange(Sim s)
        {
            dropTop = -99f; dropBot = 99f;
            foreach (var b in s.bricks) { dropTop = Mathf.Max(dropTop, b.y); dropBot = Mathf.Min(dropBot, b.y); }
        }

        /// <summary>Height of a brick above the field while it drops in (0 = landed), alpha in a. Hidden while a == 0.</summary>
        float DropZ(Brick b, int viewer, out float a)
        {
            a = 1f;
            if (screen != Scr.Play || Time.time - dropT0 > 4f) return 0f;
            float rows = (viewer == 1 ? b.y - dropBot : dropTop - b.y) / Level.CellH;
            float delay = rows * 0.075f + Mathf.Abs(b.col - 3.5f) * 0.012f;
            float t = (Time.time - dropT0 - delay) / 0.5f;
            if (t <= 0f) { a = 0f; return 2.2f; }
            a = Mathf.Clamp01(t * 4f);
            if (t < 0.7f) { float u = 1f - t / 0.7f; return 2.2f * u * u; }
            if (landed.Add(b))
            {
                Puff(new Vector2(b.x, b.y), A(th.textMe, 0.8f));
                if (Time.time - landSoundT > 0.05f) { landSoundT = Time.time; Sfx.I.Play("land", 0.45f, 0.9f + rows * 0.04f); }
            }
            if (t < 1f) return 0.1f * Mathf.Sin(Mathf.PI * (t - 0.7f) / 0.3f);
            return 0f;
        }

        // ------------------------------------------------------------------ laser scorch marks
        readonly Dictionary<Brick, List<Vector2>> scorch = new Dictionary<Brick, List<Vector2>>();

        void Scorch(int k, float x, float y)
        {
            if (k < 0 || k >= sim.bricks.Count) return;
            var b = sim.bricks[k];
            if (!scorch.TryGetValue(b, out var l)) { l = new List<Vector2>(); scorch[b] = l; }
            if (l.Count >= 3) l.RemoveAt(0);
            l.Add(new Vector2(Mathf.Clamp(x - b.x, -0.38f, 0.38f), Mathf.Clamp(y - b.y, -0.14f, 0.14f) * 0.5f));
        }

        // ------------------------------------------------------------------ paddle squash
        readonly float[] padHit = new float[2];

        void ResetFx()
        {
            flyers.Clear(); scorch.Clear(); clearT = -1f; lossT = 0f; slowMo = 1f; slowWas = false;
            padHit[0] = padHit[1] = 0f;
            StartDrop();
        }
    }
}
