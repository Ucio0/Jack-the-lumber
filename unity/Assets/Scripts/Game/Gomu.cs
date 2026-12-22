using System.Collections.Generic;
using UnityEngine;
using static R;

// Gomu Gomu: a table with a plate of pink gum next to Lost Ratone. Press E to eat one: your arm stretches all the way around the table,
// you freak out about copyright and snap it back. The gum stays on the table, but you can only do it once per rebirth (a hard reset wipes it too).
public partial class Game
{
    static readonly Vector3 TBL = new Vector3(-27.2f, 0, -27.6f);
    const int GN = 28; // balls that make up the stretched arm
    Hero.Rig gomuHero; Transform gomuGum, gomuFist; Transform[] gomuArm; Vector2 gomuFrom; Material gomuPink;

    void BuildGomu()
    {
        var W_ = World.I; var g = Sc.Group(TBL.x, 0, TBL.z, eRoot); gomuPink = Kit.Flat(0xff7ac0, .35f);
        Kit.Box(g, 1.7f, .1f, 1f, W_.plank, 0, .9f, 0);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Kit.Box(g, .12f, .9f, .12f, W_.beam, sx * .75f, .45f, sz * .4f);
        Kit.Cyl(g, .4f, .4f, .04f, Kit.Flat(0xf4f0e6, .4f), 0, .97f, 0, 20);                                              // the plate
        for (int i = 0; i < 6; i++) { float a = i * 1.0472f; Sc.Ball(.1f, gomuPink, Mathf.Sin(a) * .24f, 1.05f, Mathf.Cos(a) * .24f, g); }   // pieces of gum in a ring
        Sc.Ball(.1f, gomuPink, 0, 1.16f, 0, g);
        Label.Make("Gomu Gomu", Sc.Group(0, 1.55f, 0, g), Vector3.zero, .6f);
    }

    static bool GomuReady { get { return State.Get(Game.S.dx, "gomu") == 0; } }

    void StartGomu()
    {
        gomuHero = Hero.Make(S.ch ?? new Dictionary<string, object>(), null); foreach (var t in gomuHero.tools) t.Vis(false);
        gomuFrom = new Vector2(me.x, me.z); gomuHero.root.At(me.x, 0, me.z).Sc1(HeroH());
        Color sk = Painter.Hex("#e0a97c"); try { var c = Overlay.CS(S.ch, "skin"); if (c != null) sk = Painter.Hex(c); } catch { }
        var sm = M.Std(Rgb(sk), rough: .8f);
        gomuArm = new Transform[GN]; for (int i = 0; i < GN; i++) { gomuArm[i] = Sc.Ball(.05f, sm, 0, 0, 0, eRoot); gomuArm[i].Vis(false); }
        gomuFist = Sc.Ball(.12f, sm, 0, 0, 0, eRoot); gomuFist.Vis(false);
        gomuGum = Sc.Ball(.1f, gomuPink, 0, 0, 0, eRoot); gomuGum.Vis(false);
        ez = new Ez { kind = 6, dur = 10.4f }; ezSub = ""; Sfx("creak");
    }

    // where the stretched arm is at 0..1 along its way: it flies out and spirals around the table
    Vector3 GomuPt(float a, Vector3 s0)
    {
        float th0 = Mathf.Atan2(s0.x - TBL.x, s0.z - TBL.z), th = th0 + a * 1.35f * TAU, rad = Mathf.Lerp(.9f, 1.55f, Smooth(a * 2.5f));
        var orb = new Vector3(TBL.x + Mathf.Sin(th) * rad, Mathf.Lerp(s0.y, 1.15f, Smooth(a * 5)) + Mathf.Sin(a * 30) * .05f * Smooth(a * 5), TBL.z + Mathf.Cos(th) * rad);
        return Vector3.Lerp(s0, orb, Smooth(Mathf.Clamp01(a * 6)));
    }

    void GomuTick(Ez z, float dt)
    {
        float t = z.t, hh = HeroH(); var r = gomuHero.root;
        var stand = new Vector2(TBL.x + 1.5f, TBL.z + 1.5f); float walk = Smooth(Mathf.Clamp01(t / 1.1f));
        float px = Mathf.Lerp(gomuFrom.x, stand.x, walk), pz = Mathf.Lerp(gomuFrom.y, stand.y, walk);
        float yawFace = Mathf.Atan2(TBL.x - stand.x, TBL.z - stand.y), yawWalk = Mathf.Atan2(stand.x - gomuFrom.x, stand.y - gomuFrom.y);
        float yaw = t < 1.1f ? Mathf.LerpAngle(yawWalk * Mathf.Rad2Deg, yawFace * Mathf.Rad2Deg, Mathf.Clamp01((t - .6f) / .5f)) * Mathf.Deg2Rad : yawFace;
        r.At(px, 0, pz).RotY(yaw); r.Sc1(hh);
        float step = t < 1.1f ? Mathf.Sin(t * 14) * .7f : 0; gomuHero.legL.localRotation = R.EulerXYZ(step, 0, 0); gomuHero.legR.localRotation = R.EulerXYZ(-step, 0, 0);
        System.Func<Vector3, Vector3> rot = v => new Vector3(v.x * Mathf.Cos(yaw) + v.z * Mathf.Sin(yaw), v.y, -v.x * Mathf.Sin(yaw) + v.z * Mathf.Cos(yaw));
        var s0 = new Vector3(px, 0, pz) + rot(gomuHero.armR.localPosition * hh);
        // the right arm: reaches for a piece of gum, brings it to the mouth, then goes slack while he chews
        float ang = t < 1.1f ? -.1f : t < 1.9f ? Mathf.Lerp(-.1f, -1.4f, Smooth((t - 1.1f) / .8f)) : t < 2.8f ? Mathf.Lerp(-1.4f, -2.3f, Smooth((t - 1.9f) / .9f)) : t < 3.5f ? Mathf.Lerp(-2.3f, -.3f, Smooth((t - 2.8f) / .7f)) : -.3f;
        float cheek = Mathf.Clamp01((t - 6.3f) / .3f) * (1 - Mathf.Clamp01((t - 9f) / .5f));
        gomuHero.armR.localRotation = R.EulerXYZ(ang, 0, -.08f);
        bool stretching = t >= 4.3f && t < 9f; gomuHero.armR.localScale = stretching ? Vector3.zero : Vector3.one;
        float lang = Mathf.Lerp(-.1f, -2.7f, cheek); if (t > 3.8f && t < 4.3f) lang = Mathf.Lerp(-.1f, -2.2f, Smooth((t - 3.8f) / .5f)); else if (t >= 4.3f && t < 6.3f) lang = -2.2f;
        gomuHero.armL.localRotation = R.EulerXYZ(lang, 0, .08f);
        float chew = t > 2.8f && t < 3.8f ? Mathf.Sin(t * 22) * .12f : 0, shake = t > 6.3f && t < 8f ? Mathf.Sin(t * 20) * .5f * cheek : 0;
        gomuHero.head.localRotation = R.EulerXYZ(chew, shake, 0);
        // the piece of gum in his hand
        float ga = Mathf.Min(ang, -1.2f); var gp = s0 + rot(new Vector3(0, -.8f * Mathf.Cos(ga), -.8f * Mathf.Sin(ga)) * hh);
        gomuGum.Vis(t > 1.5f && t < 2.8f); gomuGum.At(gp.x, gp.y, gp.z);
        if (!z.f2 && t > 2.4f) { z.f2 = true; Sfx("tick"); }
        if (!z.f1 && t > 3.9f) { z.f1 = true; Sfx("power"); HUD.Flash(.25f); fx.Flare(px, 1.4f, pz, 0xff7ac0, 3, .4f); }
        // the stretch
        float s = t < 4.3f ? 0 : t < 6.3f ? Smooth((t - 4.3f) / 2f) : t < 7.9f ? 1 : t < 8.8f ? 1 - Smooth((t - 7.9f) / .9f) : 0;
        bool show = s > .001f; for (int i = 0; i < GN; i++) { gomuArm[i].Vis(show); if (show) { var q = GomuPt(s * i / (GN - 1f), s0); gomuArm[i].At(q.x, q.y, q.z); } }
        gomuFist.Vis(show); if (show) { var q = GomuPt(s, s0); gomuFist.At(q.x, q.y, q.z); }
        if (!z.f3 && t > 6.3f) { z.f3 = true; Sfx("deny"); me.shake = .2f; }
        if (t > 8.8f && z.a0 == 0) { z.a0 = 1; Sfx("hookThrow", .6f); }
        ezSub = t < 1.2f ? "" : t < 2.8f ? "" : t < 3.8f ? "Mmm... chewy" : t < 6.3f ? "Gomu Gomu no..." : t < 8.8f ? "isn't this copy righted??" : t < 9.6f ? "" : "...forget I said anything.";
        var end = V(TBL.x + 5.6f, 3f, TBL.z + 1f); var look = V(TBL.x + .5f, 1.2f, TBL.z + .6f); EzLook(Vector3.Lerp(Eye(), end, Smooth(t / 1.2f)), look);
        if (t >= z.dur)
        {
            ez = null; ezSub = null; Destroy(gomuHero.root.gameObject); foreach (var a in gomuArm) Destroy(a.gameObject); Destroy(gomuFist.gameObject); Destroy(gomuGum.gameObject); gomuHero = null;
            S.dx["gomu"] = 1; S.Save();
        }
    }
}
