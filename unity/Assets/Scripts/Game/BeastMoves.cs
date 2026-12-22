using System.Collections.Generic;
using UnityEngine;
using static R;

// The signature move of each hunt beast (wolf howl, two-head double bite, bear ground slam, chain whip),
// stronger on the bosses, and the last boss splitting in two at half health.
public partial class Game
{
    float howlNext; static Geo linkGeo;

    bool MoveReady(Beast b, float d)
    {
        if (b.skill > 0 || b.wind > 0 || b.pounce > 0 || b.atkCD > 0) return false;
        if (b.tier == 1) return b.boss && d < 16 && !b.pack; // only the Pack Alpha howls; ordinary wolves never call others
        if (b.tier == 2) return d < Hunt.K[2].range * b.sc + .6f;
        if (b.tier == 3) return d < (b.boss ? 6 : 4);
        return b.tier == 4 && d > 2 && d < (b.boss ? 11 : 8);
    }
    float SlamR(Beast b) { return b.boss ? 6.5f : 4.2f; }
    float WhipLen(Beast b) { return b.boss ? 12 : 8.5f; }
    float[] WhipFan(Beast b) { return b.boss ? new[] { -.45f, 0, .45f } : new[] { 0f }; }
    void Mark(Beast b, float x, float z, float r, float life) { b.marks.Add(Telegraph(x, z, r, 0xff3a2a, life)); }

    void StartMove(Beast b, float toP)
    {
        b.move = b.tier; b.mt = 0; b.step = 0; b.tilt = 0; b.lift = 0; b.aim = toP;
        if (b.tier == 1) { howlNext = clock + 12; Sfx("howl"); }
        else if (b.tier == 2) Sfx("creak", .6f);
        else if (b.tier == 3) { Sfx("creak"); Mark(b, b.x, b.z, SlamR(b), b.boss ? 1.1f : 1); }
        else
        {
            Sfx("reel");
            foreach (float off in WhipFan(b))
                for (float s = 2; s <= WhipLen(b); s += 1.7f) Mark(b, b.x + Mathf.Sin(toP + off) * s, b.z + Mathf.Cos(toP + off) * s, .8f, b.boss ? .85f : .75f);
        }
    }

    void EndMove(Beast b)
    {
        if (b.move == 0) return;
        b.skill = b.move == 1 ? (b.boss ? 11 : 16) : b.move == 2 ? (b.boss ? 5 : 7) : b.move == 3 ? (b.boss ? 7 : 8) : (b.boss ? 5.5f : 7);
        b.move = 0; b.tilt = b.lift = 0; b.atkCD = Mathf.Max(b.atkCD, .7f);
        foreach (var m in b.marks) m.kill = true; b.marks.Clear();
        if (b.fx != null) { Destroy(b.fx.gameObject); b.fx = null; }
        if (b.head != null) { b.head.Rot(0, 0, 0); if (b.tier == 2) for (int i = 0; i < 2; i++) HeadLunge(b, i, 0); }
    }
    void HeadLunge(Beast b, int i, float k) { var h = b.head.GetChild(i); var p = h.localPosition; p.z = -.03f + k; h.localPosition = p; }

    // runs the move: it replaces the ordinary chase and bite while it lasts
    void MoveTick(Beast b, float dt, float d, float toP, ref float want, ref float sp, ref float turn)
    {
        b.mt += dt; want = toP; sp = 0; turn = 8;
        var K = Hunt.K[b.tier]; float reach = K.range * b.sc + .7f * b.sc;
        if (b.move == 1)
        {
            // nose to the sky, then the pack arrives
            float dur = b.boss ? 1.5f : 1.2f; turn = 2; b.tilt = -14 * Mathf.Min(1, b.mt * 4);
            if (b.mt >= dur) { CallPack(b); EndMove(b); }
        }
        else if (b.move == 2)
        {
            // one head snaps, then the other (the boss does it twice over)
            int snaps = b.boss ? 4 : 2; float next = .4f + b.step * .55f;
            sp = d > K.range * b.sc * .8f ? K.speed * .55f : 0;
            if (b.step < snaps && b.mt >= next)
            {
                if (d < reach && Mathf.Abs(WrapA(toP - b.ry)) < 1.1f) HuntHurt(b.dmg * (b.boss ? .6f : .75f), b.x, b.z, b.step == snaps - 1 ? 9 : 2);
                Sfx("snip"); b.step++;
            }
            for (int i = 0; i < 2; i++)
            {
                float k = 0;
                if (b.step > 0 && (b.step - 1) % 2 == i && b.mt - (.4f + (b.step - 1) * .55f) < .18f) k = .42f;
                else if (b.step < snaps && b.step % 2 == i && .4f + b.step * .55f - b.mt < .25f) k = -.12f;
                HeadLunge(b, i, k);
            }
            if (b.mt >= .4f + (snaps - 1) * .55f + .35f) EndMove(b);
        }
        else if (b.move == 3)
        {
            // rears up and brings both paws down: jump over the shockwave or get out of the ring
            float w = b.boss ? 1.1f : 1, R0 = SlamR(b), R1 = R0 * 1.4f; turn = 0;
            if (b.step == 0)
            {
                float k = Mathf.Min(1, b.mt / (w * .7f)); b.tilt = -32 * k; b.lift = .35f * b.sc * k;
                if (b.mt >= w) { b.step = 1; b.tilt = 9; b.lift = 0; Shockwave(b, d, R0); if (b.boss) Mark(b, b.x, b.z, R1, .7f); }
            }
            else
            {
                b.tilt = Mathf.Lerp(b.tilt, 0, dt * 6);
                if (b.boss && b.step == 1 && b.mt >= w + .7f) { b.step = 2; Shockwave(b, d, R1); }
                if (b.mt >= w + (b.boss ? 1.1f : .5f)) EndMove(b);
            }
        }
        else
        {
            // swings the broken chain along the marked line: it drags you in and holds you
            float w = b.boss ? .85f : .75f, L = WhipLen(b); want = b.aim; turn = 14;
            if (b.mt >= w)
            {
                if (b.fx == null) { MakeWhip(b); Sfx("hookThrow"); Sfx("crack"); }
                float u = b.mt - w, ext = u < .12f ? u / .12f : u < .4f ? 1 : Mathf.Max(0, 1 - (u - .4f) / .25f);
                PoseWhip(b, L * ext);
                if (b.step == 0 && u >= .1f) { b.step = 1; WhipHit(b, L); }
                if (u >= .65f) EndMove(b);
            }
        }
    }

    // limb poses, laid over the walk cycle
    void MovePose(Beast b)
    {
        if (b.move == 1 && b.head != null) b.head.Rot(-.85f * Mathf.Min(1, b.mt * 4), 0, 0);
        else if (b.move == 3 && b.step == 0) { float k = Mathf.Min(1, b.mt * 2); b.legs[0].Rot(-1f * k, 0, 0); b.legs[1].Rot(-1f * k, 0, 0); }
        else if (b.move == 4) b.legs[1].Rot(b.fx == null ? -1.3f * Mathf.Min(1, b.mt * 3) : -.6f, 0, 0);
    }

    void Shockwave(Beast b, float d, float r)
    {
        Sfx("crash"); fx.Wave(b.x, b.z, 0xffc890, r + 1); fx.Dust(b.x, .4f, b.z, 16, 0xa89068, 1.6f, r * .5f);
        if (d < r + 8) me.shake = Mathf.Max(me.shake, .45f);
        if (d < r && me.y < .8f) HuntHurt(b.dmg * 1.3f, b.x, b.z, 12);
    }

    void CallPack(Beast b)
    {
        foreach (var o in beasts) if (!o.dead && o.tier == 1 && hypot(o.x - b.x, o.z - b.z) < 30) { o.aggro = true; o.panic = 7; }
        int called = 0; foreach (var o in beasts) if (!o.dead && o.pack) called++;
        int n = Mathf.Min(b.boss ? 3 : 1, (b.boss ? 6 : 3) - called), made = 0, district = HuntDist(b.x, b.z);
        for (int tries = 0; tries < 30 && made < n; tries++)
        {
            float a = rnd(0, 6.28f), r = rnd(4, 9), x = b.x + Mathf.Sin(a) * r, z = b.z + Mathf.Cos(a) * r;
            if (HuntDist(x, z) != district || !HuntOpenAt(x, z) || HuntWater(x, z) || HuntBlocked(x, z, 1) || hypot(x - me.x, z - me.z) < 5) continue;
            var w = SpawnBeast(1, false, x, z); w.aggro = w.pack = true; w.ry = Mathf.Atan2(me.x - x, me.z - z); made++;
            fx.Dust(x, .4f, z, 6, 0xa89068, 1.2f, .7f);
        }
        if (made > 0) HUD.Toast("The pack answers the howl!", 2);
    }

    void MakeWhip(Beast b)
    {
        if (linkGeo == null) linkGeo = Geo.Torus(.17f, .045f, 6, 12);
        b.fx = Sc.Group(0, 0, 0, b.g); var steel = HM(0x8c9297); int n = Mathf.CeilToInt(WhipLen(b) / .27f);
        foreach (float off in WhipFan(b))
        {
            var lane = Sc.Group(0, 0, 0, b.fx).RotY(off);
            for (int i = 0; i < n; i++) Sc.Mesh(linkGeo, steel, lane).Sc1(1 / b.sc).Rot(i % 2 == 0 ? 1.5708f : 0, i % 2 == 0 ? 0 : 1.5708f, 0);
            Sc.Ball(1, HM(0x4a4e55), 0, 0, 0, lane, .28f / b.sc, .28f / b.sc, .28f / b.sc);
        }
        PoseWhip(b, 0);
    }
    void PoseWhip(Beast b, float len)
    {
        foreach (Transform lane in b.fx)
            for (int i = 0; i < lane.childCount; i++)
            {
                float k = Mathf.Min(1, i / (lane.childCount - 2f));
                lane.GetChild(i).At((1 - k) * .34f, Mathf.Lerp(1.3f, .6f / b.sc, k) + Mathf.Sin(k * 9 - b.mt * 30) * .25f * (1 - k) / b.sc, .5f + k * Mathf.Max(0, len / b.sc - .5f));
            }
    }
    void WhipHit(Beast b, float L)
    {
        float dx = me.x - b.x, dz = me.z - b.z;
        foreach (float off in WhipFan(b))
        {
            float a = b.aim + off, along = dx * Mathf.Sin(a) + dz * Mathf.Cos(a), side = Mathf.Abs(dx * Mathf.Cos(a) - dz * Mathf.Sin(a));
            if (along < 0 || along > L + .5f || side > .95f || me.y >= .8f || me.inv > 0 || me.ko) continue;
            HuntHurt(b.dmg * 1.2f, b.x, b.z, -12); me.rootT = b.boss ? 2 : 1.2f; HUD.Toast("The chain catches you!", 1.5f); break;
        }
    }

    // ---------- the last boss tears itself in two at half health; both halves must die
    Beast OtherBoss(Beast b) { foreach (var o in beasts) if (o != b && o.boss && !o.dead && o.tier == b.tier) return o; return null; }
    static bool CanSplit(Beast b) { return b.boss && b.tier == 4 && !b.split; }
    void SplitBoss(Beast b)
    {
        EndMove(b); b.split = true; b.wind = b.pounce = 0;
        float a = Mathf.Atan2(me.x - b.x, me.z - b.z) + Mathf.PI / 2, x = b.x, z = b.z;
        foreach (float off in new[] { 3.5f, -3.5f, 2, -2 })
        {
            float px = b.x + Mathf.Sin(a) * off, pz = b.z + Mathf.Cos(a) * off;
            if (HuntOpenAt(px, pz) && !HuntWater(px, pz) && !HuntBlocked(px, pz, 1)) { x = px; z = pz; break; }
        }
        var t = SpawnBeast(b.tier, true, x, z); t.split = true; t.aggro = true; t.ry = b.ry;
        t.hpMax = b.hpMax; b.hp = t.hp = b.hpMax * .5f; t.atkCD = 1.2f; b.atkCD = .6f; t.skill = 4;
        Sfx("shatter"); HUD.Flash(.5f); me.shake = Mathf.Max(me.shake, .5f);
        fx.Dust(b.x, 1.2f, b.z, 14, 0x60a040, 1.8f, 1.5f); fx.Dust(x, 1.2f, z, 14, 0x60a040, 1.8f, 1.5f); fx.Wave(b.x, b.z, 0x7cff3a, 6);
        HUD.Toast(Hunt.K[b.tier].boss + " splits in two!", 4);
    }
}
