using System.Collections.Generic;
using UnityEngine;
using static R;

// Two surprises in the base: a ballista with Daniel in it, and a streamer whose game is not coming out right.
// Also the little cutscene machine they share, which the hunt bosses use for their entrance.
public partial class Game
{
    class Ez { public int kind; public float t, dur; public Vector3 cam; public Quaternion rot; public Beast boss; public bool f1, f2, f3; public float a0, a1, acc; public string key; }
    static Ez ez; public static bool ezActive { get { return ez != null; } }
    public static string ezSub, ezTitle;
    Transform eRoot, eRail, balStr, balLimbL, balLimbR, danG, danTag, xqG, xqChair, xqHead, xqMouth, xqShL, xqShR, xqElL, xqElR, xqScreen;
    Label danLabel, xqBubble; Material scrOn, scrOff;
    float babbleT = 2, balAnim = -1, xqPh, xqTalk, rageT, danPh; bool easterBuilt;
    Transform ratG, ratBody, ratFlash; Label ratLabel; float ratHop, ratBoom = -1; List<(Transform m, Vector3 v)> ratBits = new List<(Transform, Vector3)>(); static readonly Vector3 RAT = new Vector3(-31, 0, -28);
    // Gold, the half gold half cockroach who lost his master
    Transform goG, goBody, goPoster; Label goLabel; float goPh; public static string ezHint;
    static readonly Vector3 GOLD = new Vector3(-27, 0, -25);
    Vector3 danPos, danVel; float danSpin; bool danFly;
    static readonly Vector3 BAL = new Vector3(-20, 0, 20), XQ = new Vector3(-30, 0, 29);
    static readonly string[] BABBLE = { "STORM IT", "MERGE!!", "git it", "MAKE IT WORK", "WHY WON'T IT WORK", "the AI is not making my vision", "one more prompt", "git push --force", "MERGE IT ALREADY", "REVERT IT", "it's ONE line", "storm it, merge, git it", "I'm making a masterpiece", "WHAT IS THIS CODE", "asdjkfhgjk!!", "make IT WORK!!", "that's not what I asked", "this is unplayable", "COMPILE", "chat is it just me" };

    static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }
    void EzLook(Vector3 p, Vector3 target) { var d = target - p; if (d.sqrMagnitude < 1e-6f) d = Vector3.forward; ez.cam = p; ez.rot = Quaternion.LookRotation(-d.normalized, Vector3.up); }
    Vector3 Eye() { return V(me.x, 1.7f * HeroH() + me.y, me.z); }

    // ---------- building both
    void BuildEaster()
    {
        easterBuilt = true; var W_ = World.I; eRoot = Sc.Group(); wld.baseObjs.Add(eRoot);
        Material wood = W_.plank, beam = W_.beam, iron = W_.iron, rope = Kit.Flat(0xb08a52), skin = Kit.Flat(0xe0a37a), black = Kit.Flat(0x1a1a1e);
        // ---- the ballista
        var bg = Sc.Group(BAL.x, 0, BAL.z, eRoot); bg.RotY(Mathf.Atan2(-1, .35f));
        Kit.Box(bg, 2.6f, .2f, 3.2f, wood, 0, .62f, 0); Kit.Box(bg, .3f, 1f, .3f, beam, 0, 1.1f, .1f); Kit.Box(bg, .3f, 1f, 1.8f, beam, 0, .85f, .2f).Rot(.0f, 0, 0);
        foreach (int sx in new[] { -1, 1 }) { Kit.Cyl(bg, .62f, .62f, .16f, wood, sx * 1.4f, .62f, .2f, 18).Rot(0, 0, 1.5708f); Kit.Cyl(bg, .12f, .12f, .26f, iron, sx * 1.4f, .62f, .2f, 8).Rot(0, 0, 1.5708f); }
        var rail = Sc.Group(0, 1.55f, .1f, bg); rail.Rot(-1.15f, 0, 0); eRail = rail;
        Kit.Box(rail, .3f, .22f, 3.8f, beam, 0, 0, .4f); Kit.Box(rail, .55f, .06f, 2.8f, wood, 0, .13f, .5f); Kit.Box(rail, .55f, .3f, .5f, beam, 0, 0, -.9f);
        foreach (int sd in new[] { -1, 1 })
        {
            var limb = Sc.Group(sd * .3f, 0, -.9f, rail); limb.RotY(sd * -.35f); Kit.Box(limb, 1.5f, .16f, .22f, wood, sd * .75f, 0, 0); Kit.Box(limb, .1f, .2f, .26f, iron, sd * 1.5f, 0, 0);
            if (sd < 0) balLimbL = limb; else balLimbR = limb;
        }
        balStr = Kit.Box(rail, 3.0f, .04f, .04f, rope, 0, .02f, -.75f);
        // ---- Daniel, lying along the rail with his hard hat first
        danG = Sc.Group(0, .3f, -.3f, rail); danG.localRotation = Quaternion.AngleAxis(180, new Vector3(0, 1, 1).normalized); danG.Sc1(.9f);
        var gr = Kit.Flat(0x7fc83a); var grd = Kit.Flat(0x5fa82a); var wh = Kit.Flat(0xf4f4ee); var hel = Kit.Flat(0x4aa8e8);
        foreach (int sd in new[] { -1, 1 }) {
            Kit.Box(danG, .09f, .6f, .09f, gr, sd * .18f, .3f, 0); Kit.Box(danG, .22f, .06f, .3f, grd, sd * .18f, .03f, .06f);   // thin legs, big flat feet
            Kit.Box(danG, .08f, .5f, .08f, gr, sd * .5f, 1.0f, 0).Rot(0, 0, sd * .25f); Sc.Ball(.07f, grd, sd * .56f, .74f, 0, danG);  // long thin arms, little hands
            Sc.Cyl(.01f, .05f, .16f, wh, sd * .22f, 1.62f, 0, danG, 6).Rot(0, 0, sd * -.3f);  // tiny horns
        }
        Sc.Ball(.46f, gr, 0, 1.0f, 0, danG, 1, 1.05f, 1);                        // round body that is all head
        Sc.Ball(.2f, wh, 0, 1.08f, .36f, danG, 1, 1, .7f); Sc.Ball(.1f, Kit.Flat(0x4a8a6a), 0, 1.08f, .46f, danG); Sc.Ball(.05f, black, 0, 1.08f, .52f, danG); // one big eye
        Kit.Box(danG, .3f, .03f, .06f, black, 0, .76f, .42f);                      // smile
        Kit.Box(danG, .05f, .04f, .04f, wh, -.05f, .74f, .43f); Kit.Box(danG, .05f, .04f, .04f, wh, .05f, .74f, .43f);
        Sc.Ball(.37f, hel, 0, 1.4f, 0, danG, 1, .62f, 1); Kit.Box(danG, .76f, .05f, .76f, Kit.Flat(0x2f78b8), 0, 1.3f, 0); // cute little helmet with rim
        Sc.Ball(.06f, Kit.Flat(0xffc928), 0, 1.68f, 0, danG); Kit.Box(danG, .08f, .25f, .02f, Kit.Flat(0xffffff), 0, 1.5f, .36f); // top stud and shine stripe
        danTag = Sc.Group(BAL.x, 3.1f, BAL.z, eRoot); danLabel = Label.Make("Daniel", danTag, Vector3.zero, .7f);
        // ---- the streamer at his desk, in the far corner
        xqG = Sc.Group(XQ.x, 0, XQ.z, eRoot); xqG.RotY(Mathf.Atan2(-XQ.x * -1, -XQ.z * -1)); // faces the wall behind his screen
        Kit.Box(xqG, 2.8f, .1f, 1.2f, wood, 0, .78f, 1.05f); foreach (int sx in new[] { -1, 1 }) Kit.Box(xqG, .1f, .75f, 1f, beam, sx * 1.3f, .38f, 1.05f);
        Kit.Box(xqG, .5f, .06f, .3f, black, 0, .84f, 1.2f); Kit.Box(xqG, .12f, .4f, .1f, black, 0, 1.05f, 1.35f);
        Kit.Box(xqG, 1.3f, .75f, .08f, black, 0, 1.45f, 1.4f);
        scrOn = M.Std(0x1a2a46, emissive: 0x3aa0ff, emissiveIntensity: 1.1f); scrOff = M.Std(0x0a0a0c);
        xqScreen = Kit.Box(xqG, 1.18f, .63f, .02f, scrOn, 0, 1.45f, 1.355f);
        for (int i = 0; i < 6; i++) { float w = .3f + (i % 3) * .22f; Kit.Box(xqG, w, .03f, .015f, Kit.Flat(0xc8f0ff, .5f, 0, 0x88c8ff), -.52f + w / 2, 1.7f - i * .1f, 1.333f); } // lines of text kept inside the screen
        Kit.Box(xqG, .75f, .04f, .26f, Kit.Flat(0x222228), 0, .84f, .75f); Kit.Box(xqG, .12f, .04f, .18f, Kit.Flat(0x222228), .6f, .84f, .78f);
        // a computer tower on the desk instead of the loose chips
        Kit.Box(xqG, .32f, .62f, .5f, Kit.Flat(0x1c1c24, .5f, .4f), -1.0f, 1.14f, 1.2f); Kit.Box(xqG, .26f, .05f, .02f, Kit.Flat(0x08080c), -1.0f, 1.34f, .94f); Kit.Box(xqG, .26f, .05f, .02f, Kit.Flat(0x08080c), -1.0f, 1.26f, .94f);
        Kit.Box(xqG, .05f, .05f, .02f, Kit.Flat(0x27c24a, .4f, 0, 0x27c24a), -1.1f, 1.08f, .94f); Kit.Box(xqG, .08f, .08f, .02f, Kit.Flat(0x3a3a46, .4f, .5f), -.92f, 1.0f, .94f);
        Kit.Box(xqG, .02f, .4f, .36f, Kit.Flat(0x3aa0ff, .3f, 0, 0x3aa0ff), -.84f, 1.12f, 1.2f); // glowing side window
        xqChair = Sc.Group(0, 0, 0, xqG);
        Kit.Box(xqChair, .8f, .1f, .8f, black, 0, .55f, 0); Kit.Box(xqChair, .8f, .95f, .12f, Kit.Flat(0x8a1a1a), 0, 1.05f, -.4f); Kit.Cyl(xqChair, .06f, .06f, .5f, iron, 0, .3f, 0, 8);
        for (int i = 0; i < 5; i++) { var a = i * 1.2566f; Kit.Box(xqChair, .5f, .05f, .08f, iron, Mathf.Sin(a) * .25f, .08f, Mathf.Cos(a) * .25f).RotY(a); }
        Kit.Box(xqChair, .8f, .85f, .5f, Kit.Flat(0x2a4fc8), 0, 1.0f, -.05f); Kit.Box(xqChair, .36f, .3f, .02f, Kit.Flat(0xf4f4f0), 0, 1.05f, .21f); Kit.Box(xqChair, .2f, .1f, .02f, Kit.Flat(0x2a4fc8), 0, 1.05f, .22f); Kit.Box(xqChair, .6f, .2f, .5f, Kit.Flat(0x2a3a5a), 0, .66f, .15f);
        // sitting wrong: knees pulled up to the chest, feet on the seat
        foreach (int sd in new[] { -1, 1 })
        {
            Kit.Box(xqChair, .22f, .55f, .22f, Kit.Flat(0x2a3a5a), sd * .2f, .93f, .3f).Rot(.38f, 0, 0); Kit.Box(xqChair, .2f, .62f, .2f, Kit.Flat(0x2a3a5a), sd * .2f, .88f, .27f).Rot(.51f, 0, 0);
            Kit.Box(xqChair, .22f, .1f, .32f, black, sd * .2f, .64f, .12f); Sc.Ball(.11f, Kit.Flat(0x2a3a5a), sd * .2f, 1.17f, .42f, xqChair);
        }
        xqHead = Sc.Group(0, 1.65f, -.05f, xqChair); Sc.Ball(.26f, Kit.Flat(0xf2dccf), 0, 0, 0, xqHead, 1, 1.1f, 1);
        Sc.Ball(.27f, Kit.Flat(0xe8c860), 0, .09f, -.04f, xqHead, 1, .7f, 1.05f); Sc.Ball(.2f, Kit.Flat(0xe0d070), 0, -.12f, .08f, xqHead, 1, .55f, .8f);
        foreach (int hs in new[] { -1, 0, 1 }) { Kit.Box(xqHead, .09f, .2f, .09f, Kit.Flat(0xf0e090), hs * .15f, .3f, .02f).Rot(.3f, 0, hs * -.5f); Kit.Box(xqHead, .08f, .16f, .08f, Kit.Flat(0xf0e090), hs * .12f, .2f, .22f).Rot(-.6f, 0, hs * .3f); }   // messy bleached tufts
        foreach (int sd in new[] { -1, 1 }) { Kit.Box(xqHead, .12f, .025f, .03f, Kit.Flat(0xb89a50), sd * .09f, .11f, .25f).Rot(0, 0, sd * .25f); Kit.Box(xqHead, .1f, .025f, .02f, Kit.Flat(0xb8a0b0), sd * .09f, -.02f, .24f); }  // heavy brows and tired eye bags
        Kit.Box(xqHead, .56f, .04f, .04f, Kit.Flat(0x16161c), 0, .22f, 0);  // headphone band
        Kit.Box(xqHead, .03f, .03f, .3f, Kit.Flat(0x16161c), -.3f, -.07f, .15f); Sc.Ball(.04f, Kit.Flat(0x16161c), -.3f, -.07f, .3f, xqHead);  // mic arm
        foreach (int sd in new[] { -1, 1 }) { Sc.Ball(.04f, Kit.Flat(0xffffff), sd * .09f, .04f, .23f, xqHead); Sc.Ball(.02f, black, sd * .09f, .04f, .26f, xqHead); Kit.Cyl(xqHead, .09f, .09f, .06f, black, sd * .27f, 0, 0, 10).Rot(0, 0, 1.5708f); }
        Kit.Box(xqHead, .56f, .05f, .05f, black, 0, .26f, 0); xqMouth = Kit.Box(xqHead, .1f, .03f, .03f, Kit.Flat(0x5a1818), 0, -.1f, .25f);
        xqShL = Sc.Group(-.4f, 1.3f, -.05f, xqChair); xqShR = Sc.Group(.4f, 1.3f, -.05f, xqChair);
        foreach (var sh in new[] { xqShL, xqShR }) { Kit.Box(sh, .22f, .42f, .22f, Kit.Flat(0x2a4fc8), 0, -.2f, 0); var el = Sc.Group(0, -.4f, 0, sh); Kit.Box(el, .16f, .42f, .16f, Kit.Flat(0xf2dccf), 0, -.2f, 0); Sc.Ball(.09f, Kit.Flat(0xf2dccf), 0, -.44f, 0, el); if (sh == xqShL) xqElL = el; else xqElR = el; }
        xqBubble = Label.Make(" ", xqHead, new Vector3(0, .75f, 0), .6f); xqBubble.Set("", Color.white);
        Label.Make("Streamer", xqHead, new Vector3(0, 1.15f, 0), .45f);
        BuildGomu(); BuildColossus();
    }

    public static void EasterCollide(System.Action<float, float, float> push)
    {
        push(BAL.x, BAL.z, 1.7f); push(TBL.x - .4f, TBL.z, .65f); push(TBL.x + .4f, TBL.z, .65f);
        push(XQ.x, XQ.z, .8f); var d = new Vector2(-XQ.x, -XQ.z); // the desk sits on the wall side of him
        float a = Mathf.Atan2(XQ.x, XQ.z); push(XQ.x + Mathf.Sin(a) * 1.15f, XQ.z + Mathf.Cos(a) * 1.15f, 1.0f); push(XQ.x + Mathf.Sin(a) * 1.15f + Mathf.Cos(a) * 1.0f, XQ.z + Mathf.Cos(a) * 1.15f - Mathf.Sin(a) * 1.0f, .9f); push(XQ.x + Mathf.Sin(a) * 1.15f - Mathf.Cos(a) * 1.0f, XQ.z + Mathf.Cos(a) * 1.15f + Mathf.Sin(a) * 1.0f, .9f);
    }

    // ---------- every frame
    void EasterTick(float dt)
    {
        if (!easterBuilt && wld != null) BuildEaster(); if (!easterBuilt) return;
        eRoot.Vis(realm == "base");   // built lazily, so it may be made while you stand in another realm: the NPCs belong to the base only
        if (ratG == null) BuildRat();
        RatTick(dt);
        if (goG == null) BuildRoach(); RoachTick(dt);
        ratHop = Mathf.Max(0, ratHop - dt); ratBody.At(0, Mathf.Abs(Mathf.Sin(ratHop * 14)) * .25f * Mathf.Min(1, ratHop), 0); ratG.RotY(Mathf.Atan2(me.x - RAT.x, me.z - RAT.z) * (hypot(me.x - RAT.x, me.z - RAT.z) < 10 ? 1 : 0) + Mathf.Sin(clock * .8f) * .2f);
        ColossusTick(dt);
        if (ez != null) EzTick(dt);
        bool daniel = S.daniel == 0; if (daniel && danFly && ez == null) { danFly = false; danG.SetParent(eRail, false); danG.localRotation = Quaternion.AngleAxis(180, new Vector3(0, 1, 1).normalized); danG.Sc1(.9f); danG.localPosition = new Vector3(0, .3f, -.3f); }
        if (ez == null || ez.kind != 1) { danG.Vis(daniel); danTag.Vis(daniel); }
        danPh += dt; if (daniel && !danFly) danG.localPosition = new Vector3(0, .3f + Mathf.Sin(danPh * 2) * .015f, -.3f);
        if (balAnim >= 0) { balAnim += dt; float p = balAnim < .5f ? balAnim / .5f : Mathf.Max(0, 1 - (balAnim - .5f) / .15f); BalPull(p); if (balAnim > .7f) { balAnim = -1; BalPull(0); } }
        // the streamer: always at it, always shouting at the screen
        xqPh += dt * (16 + rageT * 12); rageT = Mathf.Max(0, rageT - dt); if (Random.value < dt * .25f) rageT = 1.2f;
        bool fin = ez != null && ez.kind == 2 && ez.t > 1.8f;
        if (!fin)
        {
            xqShL.Rot(-.95f + Mathf.Sin(xqPh * 1.3f) * .3f, 0, 0); xqShR.Rot(-.95f + Mathf.Cos(xqPh * 1.1f) * .3f, 0, 0);
            xqElL.Rot(-.6f + Mathf.Sin(xqPh * 2.1f) * .35f, 0, 0); xqElR.Rot(-.6f + Mathf.Cos(xqPh * 1.9f) * .35f, 0, 0);
            xqHead.localRotation = Quaternion.Euler(Mathf.Sin(clock * 7) * 4 * (1 + rageT * 2), Mathf.Sin(clock * 3.1f) * 14 * (1 + rageT), Mathf.Sin(clock * 9) * 3);
        }
        float dx = hypot(me.x - XQ.x, me.z - XQ.z); xqTalk -= dt; babbleT -= dt;
        if (babbleT <= 0 && (ez == null || ez.kind != 2))
        {
            babbleT = rnd(1.6f, 3.4f); xqTalk = rnd(1.1f, 2.2f); xqBubble.Set(BABBLE[Random.Range(0, BABBLE.Length)], rageT > 0 ? Painter.Hex("#ff8a7a") : Color.white);
            if (realm == "base" && dx < 26) Sfx("babble", Mathf.Clamp01(1 - dx / 26f));
        }
        if (xqTalk <= 0 && xqBubble != null && (ez == null || ez.kind != 2)) xqBubble.Set("", Color.white);
        if (xqTalk > 0 || fin) xqMouth.Sc3(1, 1 + Mathf.Abs(Mathf.Sin(clock * 14)) * 5, 1); else xqMouth.Sc3(1, 1, 1);
    }
    // after a CowRed he swells up, goes off like a firework and stays gone until the next rebirth or a hard reset
    void RatTick(float dt)
    {
        bool gone = State.Get(S.dx, "ratGone") > 0 && ratBoom < 0;
        if (!gone && ratBoom < 0 && !ratBody.gameObject.activeSelf) { ratBody.Vis(true); ratBody.Sc1(1); ratLabel.anchor.Vis(true); } // back after a rebirth
        if (ratBoom >= 0)
        {
            ratBoom += dt;
            if (ratBoom < .7f) { float k = ratBoom / .7f; ratBody.Sc3(1 + k * .9f, 1 + k * 1.1f, 1 + k * .9f); ratBody.At(Mathf.Sin(ratBoom * 70) * .03f * k, 0, 0); }
            else if (ratBody.gameObject.activeSelf)
            {
                ratBody.Vis(false); ratLabel.anchor.Vis(false); Sfx("crash"); Sfx("shatter"); ratFlash.Vis(true); HUD.Flash(.25f);
                var fur = Kit.Flat(0x8a8d94, .9f); var pink = Kit.Flat(0xf0a8b0); var fire = M.Basic(new Color(1, .62f, .15f), false, true);
                for (int i = 0; i < 26; i++)
                {
                    var m = Sc.Ball(rnd(.05f, .12f), i % 3 == 0 ? pink : i % 3 == 1 ? fur : fire, RAT.x, .3f, RAT.z, eRoot);
                    ratBits.Add((m, new Vector3(rnd(-4, 4), rnd(3, 8), rnd(-4, 4))));
                }
            }
            float u = ratBoom - .7f;
            if (u >= 0)
            {
                ratFlash.Sc1(.3f + u * 9).At(RAT.x, .5f, RAT.z); if (u > .35f) ratFlash.Vis(false);
                for (int i = ratBits.Count - 1; i >= 0; i--)
                {
                    var b = ratBits[i]; var v = b.v; v.y -= 18 * dt; ratBits[i] = (b.m, v);
                    var p = b.m.position + v * dt; if (p.y < .05f) { p.y = .05f; v = new Vector3(v.x * .4f, -v.y * .3f, v.z * .4f); ratBits[i] = (b.m, v); }
                    b.m.position = p;
                }
                if (u > 1.8f) { foreach (var b in ratBits) Del(b.m); ratBits.Clear(); ratBoom = -1; gone = true; }
            }
        }
        ratG.Vis(!gone && (ratBoom >= 0 || State.Get(S.dx, "ratGone") == 0));
    }
    // a little lost rat in the far corner of the base
    void BuildRat()
    {
        ratG = Sc.Group(RAT.x, 0, RAT.z, eRoot); ratBody = Sc.Group(0, 0, 0, ratG);
        var fur = Kit.Flat(0x8a8d94, .9f); var pink = Kit.Flat(0xf0a8b0); var dark = Kit.Flat(0x15151a);
        Sc.Ball(.2f, fur, 0, .2f, 0, ratBody, 1, .9f, 1.5f); Sc.Ball(.13f, fur, 0, .24f, .34f, ratBody); Sc.Cyl(.0f, .06f, .14f, fur, 0, .22f, .5f, ratBody, 8).Rot(1.5708f, 0, 0);
        Sc.Ball(.04f, pink, 0, .22f, .6f, ratBody);
        foreach (int sx in new[] { -1, 1 }) { Sc.Ball(.06f, pink, sx * .1f, .36f, .3f, ratBody, 1, 1, .4f); Sc.Ball(.022f, dark, sx * .055f, .28f, .44f, ratBody); Sc.Cyl(.03f, .03f, .06f, pink, sx * .1f, .03f, .15f, ratBody, 6); }
        var tail = Sc.Cyl(.012f, .03f, .5f, pink, 0, .12f, -.42f, ratBody, 6); tail.Rot(1.2f, 0, 0);
        ratFlash = Sc.Ball(1, M.Basic(new Color(1, .75f, .3f, .7f), true, true), RAT.x, .5f, RAT.z, eRoot); ratFlash.Vis(false);
        ratLabel = Label.Make("Lost Ratone", Sc.Group(0, .95f, 0, ratG), Vector3.zero, .6f);
    }
    // a thin limb from point a to point b (local to par)
    static Transform RoachLimb(Transform par, Vector3 a, Vector3 b, float r, Material m)
    {
        var mid = (a + b) / 2; var t = Sc.Cyl(r, r, (b - a).magnitude, m, mid.x, mid.y, mid.z, par, 6);
        t.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized); return t;
    }
    // Gold: a real cockroach, flat oval body with a head, six jointed legs and long feelers. The left half is shiny gold, the right half is plain cockroach brown.
    // The front legs are raised and hold a poster of his master.
    void BuildRoach()
    {
        goG = Sc.Group(GOLD.x, 0, GOLD.z, eRoot); goBody = Sc.Group(0, 0, 0, goG); goBody.Sc1(1.7f);
        var gold = Kit.Flat(0xffc928, .25f, 1f, 0x4a3200); var roach = Kit.Flat(0x5a2e12, .45f); var dark = Kit.Flat(0x15151a); var paper = Kit.Flat(0xf4eedc);
        foreach (int sd in new[] { -1, 1 })
        {
            var m = sd < 0 ? gold : roach; var edge = sd < 0 ? Kit.Flat(0xe0a800, .3f, 1f) : Kit.Flat(0x3a1c08, .5f);
            Sc.Ball(.16f, m, sd * .075f, .16f, -.06f, goBody, .55f, .5f, 1.7f);      // abdomen
            Sc.Ball(.12f, edge, sd * .06f, .2f, .17f, goBody, .6f, .5f, .95f);       // shield behind the head
            Sc.Ball(.065f, m, sd * .035f, .15f, .35f, goBody, .6f, .8f, .9f);        // head
            Sc.Ball(.022f, dark, sd * .06f, .19f, .38f, goBody);                     // eye
            // feelers
            Vector3 p0 = V(sd * .03f, .17f, .4f), p1 = V(sd * .1f, .3f, .62f), p2 = V(sd * .2f, .34f, .9f), p3 = V(sd * .3f, .3f, 1.15f);
            RoachLimb(goBody, p0, p1, .006f, m); RoachLimb(goBody, p1, p2, .005f, m); RoachLimb(goBody, p2, p3, .004f, m);
            // four walking legs: hip, knee, foot
            foreach (float lz in new[] { .12f, -.1f })
            {
                Vector3 h = V(sd * .1f, .14f, lz), k = V(sd * .24f, .26f, lz + (lz > 0 ? .06f : -.08f)), f = V(sd * .34f, 0, lz + (lz > 0 ? .12f : -.2f));
                RoachLimb(goBody, h, k, .014f, m); RoachLimb(goBody, k, f, .01f, m);
            }
            // front leg: raised to hold the poster
            Vector3 fh = V(sd * .08f, .18f, .26f), fk = V(sd * .2f, .3f, .36f), fhand = V(sd * .22f, .45f, .5f);
            RoachLimb(goBody, fh, fk, .014f, m); RoachLimb(goBody, fk, fhand, .011f, m); Sc.Ball(.018f, m, fhand.x, fhand.y, fhand.z, goBody);
        }
        goPoster = Sc.Group(0, .45f, .52f, goBody);
        Kit.Box(goPoster, .46f, .6f, .012f, paper, 0, 0, 0);
        Kit.Box(goPoster, .38f, .5f, .012f, M.Std(0xffffff, Resources.Load<Texture2D>("Menu/poster"), rough: .9f), 0, 0, .008f);
        goPoster.Vis(false);
        goLabel = Label.Make("Gold", Sc.Group(0, .95f, 0, goG), Vector3.zero, .6f);
    }
    void RoachTick(float dt)
    {
        bool here = State.Get(S.dx, "goldGone") == 0 || (ez != null && ez.kind == 7);
        goG.Vis(here); if (!here) return;
        goPh += dt;
        if (ez == null || ez.kind != 7) goG.RotY(Mathf.Atan2(me.x - GOLD.x, me.z - GOLD.z) * (hypot(me.x - GOLD.x, me.z - GOLD.z) < 10 ? 1 : 0) + Mathf.Sin(clock * .7f) * .15f);
        goBody.At(0, Mathf.Abs(Mathf.Sin(goPh * 3)) * .01f, 0);
    }
    void BalPull(float p) { balStr.localPosition = new Vector3(0, .02f, -.75f - p * .9f); balLimbL.RotY(.35f - p * .3f); balLimbR.RotY(-.35f + p * .3f); }

    void EasterPrompt()
    {
        if (realm != "base" || menu || ez != null || !easterBuilt) return;
        if (hypot(me.x - BAL.x, me.z - BAL.z) < 3.4f) HUD.prompt = S.daniel == 0 ? "Press E: shoot Daniel from the ballista" : "Press E: fire the ballista";
        else if (State.Get(S.dx, "ratGone") == 0 && ratBoom < 0 && hypot(me.x - RAT.x, me.z - RAT.z) < 2.6f) HUD.prompt = Rules.Buff("coffee") ? "Press E: give Lost Ratone a CowRed" : "Press E: pet Lost Ratone";
        else if (State.Get(S.dx, "goldGone") == 0 && hypot(me.x - GOLD.x, me.z - GOLD.z) < 2.6f) HUD.prompt = "Press E: talk to Gold";
        else if (GomuReady && hypot(me.x - TBL.x, me.z - TBL.z) < 2.7f) HUD.prompt = "Press E: eat the Gomu Gomu";
        else if (State.Get(S.dx, "mods") == 0 && hypot(me.x - XQ.x, me.z - XQ.z) < 3.4f) HUD.prompt = "Press E: turn off his computer";
    }
    bool EasterInteract()
    {
        if (realm != "base" || menu || ez != null || !easterBuilt) return false;
        bool ratHere = State.Get(S.dx, "ratGone") == 0 && ratBoom < 0;
        if (hypot(me.x - BAL.x, me.z - BAL.z) < 3.4f)
        {
            if (S.daniel == 0) { ez = new Ez { kind = 1, dur = 8f }; danFly = false; ezSub = ""; Sfx("creak"); }
            else { balAnim = 0; Sfx("creak"); HUD.Toast("Something is missing...", 3); }
            return true;
        }
        if (ratHere && hypot(me.x - RAT.x, me.z - RAT.z) < 2.6f)
        {
            ratHop = 1.6f; Sfx("power");
            if (Rules.Buff("coffee")) { Rules.buffs.Remove("coffee"); S.dx["ratone"] = 1; S.dx["ratGone"] = 1; ratBoom = 0; ratHop = 0; HUD.Toast("Lost Ratone: *squeak!* ...W ad xdd", 4); S.Save(); }
            else HUD.Toast(State.Get(S.dx, "ratone") > 0 ? "Lost Ratone is vibrating happily" : "Lost Ratone eyes your drink... he wants a CowRed", 3);
            return true;
        }
        if (State.Get(S.dx, "goldGone") == 0 && hypot(me.x - GOLD.x, me.z - GOLD.z) < 2.6f)
        {
            ez = new Ez { kind = 7, dur = 11f, a0 = Mathf.Atan2(me.x - GOLD.x, me.z - GOLD.z) }; ezSub = "Gold: Have you seen my master?"; ezHint = null; goG.RotY(ez.a0); goPoster.Vis(false); Sfx("power");
            return true;
        }
        if (GomuReady && hypot(me.x - TBL.x, me.z - TBL.z) < 2.7f && !(ratHere && hypot(me.x - RAT.x, me.z - RAT.z) < hypot(me.x - TBL.x, me.z - TBL.z))) { StartGomu(); return true; }
        if (State.Get(S.dx, "mods") == 0 && hypot(me.x - XQ.x, me.z - XQ.z) < 3.4f) { ez = new Ez { kind = 2, dur = 9.4f }; ezSub = ""; babbleT = 99; xqBubble.Set("", Color.white); return true; }
        return false;
    }

    // ---------- the cutscenes: 1 Daniel, 2 the streamer, 3 a hunt boss rising
    void EzTick(float dt)
    {
        var z = ez; z.t += dt; float t = z.t; me.vx = me.vz = 0; me.swing = 0;
        if (z.kind == 1)
        {
            Vector3 dirH = new Vector3(-Mathf.Sin(1.2f), 0, -Mathf.Cos(1.2f)); dirH = new Vector3(Mathf.Sin(Mathf.Atan2(-1, .35f)), 0, Mathf.Cos(Mathf.Atan2(-1, .35f)));
            if (t >= 1.3f && t < 2.6f) { if (!z.f2) { z.f2 = true; Sfx("creak"); } BalPull(Smooth((t - 1.3f) / 1.3f)); }
            if (t >= 2.6f && !z.f1)
            {
                z.f1 = true; danFly = true; BalPull(0); Sfx("hookThrow"); Sfx("crash", .6f); me.shake = .5f;
                danPos = new Vector3(BAL.x + dirH.x * .3f, 2.2f, BAL.z + dirH.z * .3f); float th = 1.15f; danVel = new Vector3(dirH.x * Mathf.Cos(th), Mathf.Sin(th), dirH.z * Mathf.Cos(th)) * 42f;
                danG.SetParent(eRoot, false); danG.At(danPos.x, danPos.y, danPos.z); fx.Flare(danPos.x, danPos.y, danPos.z, 0xfff0c8, 5, .4f); fx.Dust(danPos.x, .3f, danPos.z, 12, 0xb09a7a, 1.5f, 2);
            }
            if (danFly) { danVel.y -= 6 * dt; danPos += danVel * dt; danSpin += dt * 10; danG.At(danPos.x, danPos.y, danPos.z); danG.Rot(danSpin, danSpin * .5f, 0); }
            Vector3 start = Eye(), side = V(BAL.x + 5f, 2.4f, BAL.z - 8.5f), pos = Vector3.Lerp(start, side, Smooth(t / 1.3f));
            EzLook(pos, danFly ? danPos : V(BAL.x, 1.9f, BAL.z));
            ezSub = t < 1.3f ? "" : t < 2.0f ? "Daniel: Is this safe?" : t < 2.6f ? "Daniel: ...guys?" : t < 6.2f ? "AAAAAAAAAAAAAAAAH!" : "Daniel has left the map.";
            if (t > 6.2f && danG.gameObject.activeSelf) danG.Vis(false);
            if (t >= z.dur)
            {
                ez = null; ezSub = null; S.daniel = 1; Rules.buffs["p_morale"] = 300; HUD.Toast("Morale up! Your workers are 5% faster and stronger for 5 minutes", 6); Sfx("power"); S.Save();
                danTag.Vis(false);
            }
        }
        else if (z.kind == 2)
        {
            Vector3 head = V(XQ.x, 1.75f, XQ.z); var fd = new Vector3(-XQ.x, 0, -XQ.z).normalized; Vector3 end = head + fd * 1.3f + V(0, -.05f, 0);
            float k = Smooth(t / 1.8f), creep = Mathf.Max(0, t - 1.8f) * .05f; var pos = Vector3.Lerp(Eye(), end, k) - fd * (k >= 1 ? creep : 0);
            float shake = t > 6.4f ? Mathf.Min(1, (t - 6.4f) / 2) * .06f : 0; pos += V(Mathf.Sin(t * 70) * shake, Mathf.Sin(t * 83) * shake, Mathf.Sin(t * 61) * shake);
            EzLook(pos, head); xqScreen.GetComponent<Renderer>().sharedMaterial = t > .4f ? scrOff : scrOn;
            float sw = Smooth((t - .6f) / .9f); xqChair.RotY(sw * Mathf.PI);
            if (t > 1.8f) { xqShL.Rot(-.2f, 0, 0); xqShR.Rot(-.2f, 0, 0); xqElL.Rot(-.3f, 0, 0); xqElR.Rot(-.3f, 0, 0); xqHead.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 30) * 2, 0); }
            ezSub = t < 2.0f ? "" : t < 3.4f ? "whatdidyoudo" : t < 4.8f ? "whatdidyoudo??" : t < 6.5f ? "iwasmakingamasterpiece!" : t < 8.3f ? "mods, behead this guy" : "";
            if (t > 2.0f && Mathf.Repeat(t, 1.4f) < .05f) Sfx("babble", .8f);
            if (!z.f1 && t > 8.1f) { z.f1 = true; Sfx("crash"); HUD.Flash(1f); HUD.Hurt(); }
            if (t >= z.dur)
            {
                ez = null; ezSub = null; xqChair.RotY(0); xqScreen.GetComponent<Renderer>().sharedMaterial = scrOn; babbleT = 3;
                S.dx["mods"] = 1; me.hp = me.hpMax; me.vx = me.vz = 0; Travel("base", true); HUD.Toast("MODS! You got banned from the village. You wake up at the base", 6); S.Save();
            }
        }
        else if (z.kind == 7)
        {   // Gold shows a poster of his master, the camera swings across the base to the streamer, then back to Gold who thanks you and leaves
            var fw = new Vector3(Mathf.Sin(z.a0), 0, Mathf.Cos(z.a0));
            Vector3 pc = V(GOLD.x, .9f, GOLD.z) + fw * .88f, end = pc + fw * 1.0f, eye = Eye(), streamer = V(XQ.x, 1.7f, XQ.z), gold = V(GOLD.x, .5f, GOLD.z);
            Vector3 pos, look;
            if (t < 3.5f) { pos = Vector3.Lerp(eye, end, Smooth(t / 1.5f)); look = pc; }
            else if (t < 5.0f) { float k = Smooth((t - 3.5f) / 1.5f); pos = Vector3.Lerp(end, eye, k); look = Vector3.Lerp(pc, streamer, k); }
            else if (t < 7.4f) { pos = eye; look = streamer; }
            else { pos = eye; look = Vector3.Lerp(streamer, gold, Smooth((t - 7.4f) / 1.3f)); }
            EzLook(pos, look);
            ezSub = t < 1.3f ? "Gold: Have you seen my master?" : t < 3.5f ? "Gold: Have you seen my master?" : t < 5.0f ? "" : t < 7.4f ? "He's over there." : "Gold: Thank you!";
            if (!z.f1 && t > 1.0f) { z.f1 = true; goPoster.Vis(true); }
            if (!z.f2 && t > 9.4f) { z.f2 = true; goBody.Vis(false); goPoster.Vis(false); goLabel.anchor.Vis(false); Sfx("shatter"); fx.Flare(GOLD.x, .5f, GOLD.z, 0xffd060, 4, .5f); fx.Dust(GOLD.x, .3f, GOLD.z, 14, 0xffd060, 1.2f, 1.5f); }
            if (t > 10.6f)
            {
                goBody.Vis(true); goLabel.anchor.Vis(true); goPoster.Vis(false);
                ez = null; ezSub = null; S.dx["gold"] = 1; S.dx["goldGone"] = 1; HUD.Toast("Gold found his master. He is very grateful", 4); S.Save();
            }
        }
        else if (z.kind == 5) BrewTick(z, dt);
        else if (z.kind == 6) GomuTick(z, dt);
        else if (z.kind == 8) ColossusEz(z, dt);
        else if (z.kind == 4)
        {   // the whale is landed: close up on the fisherman's face
            Vector3 head = V(Fish.HUT.x + .2f, 1.95f, Fish.HUT.y - .08f), end = head + V(0, -.02f, 1.05f - Mathf.Max(0, t - 1.2f) * .03f);
            EzLook(Vector3.Lerp(Eye(), end, Smooth(t / 1.2f)), head);
            ezSub = t < 1.4f ? "" : t < 4.4f ? "Whentofish: That looks familiar..." : "";
            if (!z.f1 && t > 1.4f) { z.f1 = true; Sfx("creak"); }
            if (t >= z.dur) { ez = null; ezSub = null; S.dx["whale"] = 1; S.Save(); }
        }
        else if (z.kind == 3)
        {
            var B = z.boss; var K = Hunt.K[B.tier]; float u = Mathf.Min(1, t / z.dur), e = Smooth(u);
            z.acc += dt * (30 + 50 * u); // dust kicked up around the rising beast
            while (z.acc >= 1) { z.acc--; fx.Dust(B.x + rnd(-B.radius, B.radius), .3f, B.z + rnd(-B.radius, B.radius), 1, 0xa89068, 1.2f, .6f); }
            float gu = clamp((u - .1f) / .78f, 0, 1), x1 = gu - 1, gs = gu >= 1 ? 1 : 1 + 2.7f * x1 * x1 * x1 + 1.7f * x1 * x1;
            B.g.Sc1(B.sc * Mathf.Max(.02f, gs)); B.ry = z.a0 + (1 - gu) * 1.4f; Pose(B, 0, 0, -(1 - Mathf.Min(1, gs)) * B.eye * .5f);
            if (!z.f1 && u > .3f) { z.f1 = true; fx.Wave(B.x, B.z, 0xb8e090, B.radius + 9); Sfx("creak"); }
            if (!z.f2 && t > 2.55f) { z.f2 = true; Sfx("crash"); fx.Flare(B.x, B.eye * .8f, B.z, 0xffe0b0, 8, .5f); fx.Wave(B.x, B.z, 0xffffff, B.radius + 7); fx.Dust(B.x, .5f, B.z, 14, 0xb09a7a, 2, 2.5f); ezTitle = K.boss; }
            float R0 = B.radius * 3.4f + 8, R1 = B.radius * 1.9f + 4, rr = R0 + (R1 - R0) * e, ang = z.t * -.25f + z.a1;
            var pos = V(B.x + Mathf.Sin(ang) * rr, 2 + (B.eye * .8f - 2) * e, B.z + Mathf.Cos(ang) * rr);
            EzLook(pos, V(B.x, Mathf.Max(1, B.eye * .9f * Mathf.Min(1, gs)), B.z));
            if (t >= z.dur) { ez = null; ezTitle = null; B.cine = false; B.g.Sc1(B.sc); me.inv = 1.5f; HUD.Flash(.5f); HUD.Toast("Defeat " + K.boss + "!", 3); }
        }
    }
    public void StartBossIntro(Beast b)
    {
        b.cine = true; var a = Mathf.Atan2(me.x - b.x, me.z - b.z);
        ez = new Ez { kind = 3, dur = 3.4f, boss = b, a0 = a }; ez.a1 = a + .3f; ezSub = null; ezTitle = null; Sfx("creak"); me.vx = me.vz = 0;
    }

    // the screen bars and lines of a cutscene
    public static void EzHud()
    {
        if (ez == null) return; float W = UI.W, H = UI.H;
        UI.Box(new Rect(0, 0, W, H * .12f), Color.black); UI.Box(new Rect(0, H * .88f, W, H * .12f + 1), Color.black);
        if (!string.IsNullOrEmpty(ezSub)) { UI.Text(new Rect(0, H * .76f + 2, W, 40), ezSub, 30, new Color(0, 0, 0, .9f), true, TextAnchor.MiddleCenter); UI.Text(new Rect(0, H * .76f, W, 40), ezSub, 30, Color.white, true, TextAnchor.MiddleCenter); }
        if (!string.IsNullOrEmpty(ezHint)) { UI.Text(new Rect(0, H * .68f + 2, W, 40), ezHint, 28, new Color(0, 0, 0, .9f), true, TextAnchor.MiddleCenter); UI.Text(new Rect(0, H * .68f, W, 40), ezHint, 28, Painter.Hex("#ffd9a0"), true, TextAnchor.MiddleCenter); }
        if (ez.kind == 3 && ezTitle != null) { UI.Text(new Rect(0, H * .62f + 3, W, 70), ezTitle, 54, new Color(0, 0, 0, .9f), true, TextAnchor.MiddleCenter, false, true); UI.Text(new Rect(0, H * .62f, W, 70), ezTitle, 54, Painter.Hex("#ffd9a0"), true, TextAnchor.MiddleCenter, false, true); }
    }
}
