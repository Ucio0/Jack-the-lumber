using UnityEngine;
using static R;

// The Colossus: a giant who peeks over the base wall. Walk up to the wall near him and he rests his head on it, Levi hooks him in the face,
// he says "Is that Levi??" and runs off. One time only (until a rebirth or a hard reset), and it gives the TATAKAE achievement.
public partial class Game
{
    static readonly Vector3 COLP = new Vector3(40.3f, 0, -40.3f);                 // where he stands behind the base wall
    static readonly Vector3 COLI = new Vector3(-.7071f, 0, .7071f);         // from him towards the middle of the base
    static readonly Vector3 COLT = new Vector3(.7071f, 0, .7071f);          // along the wall: the way he runs
    Transform colHead, colHand, colFing, levG, levHook, levArmR; LineRenderer levRope; float colPuff;
    const float COLY = 27f;                                                 // his head height while he peeks over the wall

    void BuildColossus()
    {
        colHead = Sc.Group(0, 0, 0, eRoot);
        Material red = Kit.Flat(0xc4503c, .8f), dark = Kit.Flat(0x7a2a22, .85f), glow = Kit.Flat(0xe0884a, .6f, 0, 0xe0884a), tooth = Kit.Flat(0xf0e6d2, .5f), pit = Kit.Flat(0x140606, .9f);
        Sc.Ball(4.4f, red, 0, 0, 0, colHead, 1, 1.28f, 1.05f);                       // the skull
        Sc.Ball(3.5f, red, 0, -3.3f, 1.1f, colHead, 1.15f, .8f, .9f);                // jaw and cheeks
        Kit.Box(colHead, 7.2f, .9f, 1.3f, dark, 0, 2.5f, 3.9f).Rot(-.12f, 0, 0);     // heavy brow
        Kit.Box(colHead, 1.1f, 3.2f, 1.2f, dark, 0, .2f, 4.3f);                      // nose ridge
        foreach (int sd in new[] { -1, 1 })
        {
            Sc.Ball(.95f, pit, sd * 1.9f, 1.3f, 4.0f, colHead, 1.5f, .8f, .55f);       // eye sockets with a pale glint
            Sc.Ball(.32f, Kit.Flat(0xfff0c8, .4f, 0, 0xfff0c8), sd * 1.9f, 1.3f, 4.35f, colHead);
        }
        Kit.Box(colHead, 6.2f, 1.7f, .5f, pit, 0, -2.6f, 4.1f);                      // the open grin
        for (int i = 0; i < 11; i++) { Kit.Box(colHead, .46f, .8f, .3f, tooth, -2.5f + i * .5f, -2.2f, 4.4f); Kit.Box(colHead, .46f, .8f, .3f, tooth, -2.5f + i * .5f, -3.1f, 4.4f); }
        for (int i = 0; i < 16; i++)                                                  // glowing muscle streaks over the face and the sides of the skull
        {
            float a = (i / 15f - .5f) * 2.6f, y = Mathf.Sin(i * 2.1f) * 1.8f + 1;
            Kit.Box(colHead, .16f, 1.8f + (i % 3) * .7f, .1f, glow, Mathf.Sin(a) * 4.0f, y, Mathf.Cos(a) * 3.7f).RotY(a);
        }
        foreach (int sd in new[] { -1, 1 }) Sc.Ball(.8f, red, sd * 4.4f, -.3f, -.2f, colHead, .6f, 1.3f, .9f);   // ears
        // the body behind the wall: neck, wide shoulders, chest with glowing streaks and two arms hanging down (he is hidden below the wall)
        Kit.Box(colHead, 5, 6, 5, red, 0, -6.5f, -2.2f);                                                    // neck
        Kit.Box(colHead, 22, 7, 9, red, 0, -11, -4.5f); Kit.Box(colHead, 17, 34, 8.5f, red, 0, -28, -5);   // shoulders and chest
        foreach (int sd in new[] { -1, 1 })
        {
            Sc.Ball(4.6f, red, sd * 11.5f, -11, -4.5f, colHead);                                                 // shoulder joints
            Kit.Box(colHead, 4.6f, 30, 5, red, sd * 12.5f, -27, -4.5f);                                         // upper arms
            for (int i = 0; i < 5; i++) Kit.Box(colHead, .2f, 7 + (i % 2) * 3, .12f, glow, sd * (5 + i * 2.4f), -20 - (i % 3) * 2.5f, .1f);   // streaks on the chest
        }

        // his hand, gripping the top of the wall: local +z points over the wall towards the base, fingers curl down over the edge
        colHand = Sc.Group(0, 0, 0, eRoot); colHand.Vis(false); colFing = Sc.Group(0, 0, 0, colHand);
        Kit.Box(colHand, 7.4f, 2.2f, 7, red, 0, 0, -3.5f); Kit.Box(colHand, 5.4f, 3.6f, 16, red, 0, 1.6f, -14).Rot(-.18f, 0, 0);        // palm and forearm
        for (int i = 0; i < 4; i++)
        {
            var fg = Sc.Group(-2.7f + i * 1.8f, 0, 0, colHand); float L = i == 0 || i == 3 ? 4.6f : 5.4f;
            Kit.Box(fg, 1.6f, 1.5f, L, red, 0, 0, L / 2); var tip = Sc.Group(0, 0, L, fg); Kit.Box(tip, 1.5f, 1.3f, 2.6f, red, 0, 0, 1.3f); Kit.Box(tip, 1.2f, .2f, 2.2f, glow, 0, .75f, 1.3f);
            fg.name = "fg" + i; tip.name = "tip";
        }
        var th = Sc.Group(-4.4f, 0, -1, colHand); th.name = "thumb"; th.RotY(.7f); Kit.Box(th, 1.8f, 1.6f, 4.4f, red, 0, 0, 2.2f);
        // Levi: white trousers, brown jacket, green cape, black hair, two blades. Built life size and shown bigger
        levG = Sc.Group(0, 0, 0, eRoot); levG.Vis(false);
        Material brown = Kit.Flat(0x6b4a2a), white = Kit.Flat(0xeeeeee), grey = Kit.Flat(0x70757c, .4f, .6f), green = Kit.Flat(0x3b5a2a), skin = Kit.Flat(0xe8c4a4), hair = Kit.Flat(0x14141a), steel = Kit.Flat(0xd8dde2, .25f, .8f), boot = Kit.Flat(0x3a2a1c);
        foreach (int sd in new[] { -1, 1 }) { Kit.Box(levG, .2f, .5f, .3f, boot, sd * .12f, .25f, .03f); Kit.Box(levG, .2f, .55f, .22f, white, sd * .12f, .78f, 0); }
        Kit.Box(levG, .56f, .3f, .32f, grey, 0, 1.1f, -.04f); Kit.Box(levG, .12f, .12f, .5f, grey, -.34f, 1.1f, -.1f); Kit.Box(levG, .12f, .12f, .5f, grey, .34f, 1.1f, -.1f);   // the gear at his hips
        Kit.Box(levG, .56f, .66f, .3f, brown, 0, 1.5f, 0); Kit.Box(levG, .2f, .1f, .06f, white, 0, 1.78f, .16f);                    // jacket and cravat
        Kit.Box(levG, .74f, .95f, .05f, green, 0, 1.35f, -.24f).Rot(.2f, 0, 0); Kit.Box(levG, .2f, .2f, .02f, white, 0, 1.55f, -.28f).Rot(.2f, 0, 0);  // cape with the wings
        Sc.Ball(.2f, skin, 0, 2.0f, 0, levG, 1, 1.1f, 1); Sc.Ball(.215f, hair, 0, 2.06f, -.03f, levG, 1, .85f, 1.05f); Kit.Box(levG, .4f, .1f, .1f, hair, 0, 2.08f, .15f);
        foreach (int sd in new[] { -1, 1 })
        {
            var arm = Sc.Group(sd * .34f, 1.72f, 0, levG); Kit.Box(arm, .14f, .55f, .14f, brown, 0, -.27f, 0); Kit.Box(arm, .035f, .05f, 1.0f, steel, 0, -.55f, .42f);
            arm.Rot(-1.2f, 0, sd * .15f); if (sd > 0) levArmR = arm;
        }
        levHook = Sc.Group(0, 0, 0, eRoot); levHook.Vis(false);
        var metal = M.Std(0xc9d0d6, metal: .85f, rough: .3f);                                  // the same hook as yours, only bigger
        Sc.Mesh(Geo.Cone(.07f, .22f, 6), metal, levHook, false);
        var c = Sc.Mesh(Geo.Torus(.07f, .016f, 6, 12, Mathf.PI * 1.4f), metal, levHook, false); c.At(0, -.1f, 0); c.RotY(Mathf.PI / 2);
        levHook.Sc1(4);
        levRope = Sc.Group(0, 0, 0, eRoot).gameObject.AddComponent<LineRenderer>(); levRope.useWorldSpace = true; levRope.positionCount = 12; levRope.widthMultiplier = .12f; levRope.numCapVertices = 2;
        levRope.material = M.Std(0xb08a52, rough: .8f, doubleSide: true); levRope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; levRope.enabled = false;
        ColPose(COLY, 0, 0, 0, 0, 0);
    }

    // the hand: lifts in, slams down on the wall and grips (grip 0 open .. 1 shut), then lets go and rises away
    void ColHand(float lift, float along, float grip)
    {
        colHand.localPosition = COLP + COLI * 7.6f + COLT * along + V(0, 21 + lift, 0); colHand.localRotation = Quaternion.LookRotation(COLI);
        foreach (Transform c in colHand)
        {
            if (c.name.StartsWith("fg")) { c.localRotation = Quaternion.Euler(-8 + grip * 52, 0, 0); var tp = c.Find("tip"); if (tp != null) tp.localRotation = Quaternion.Euler(grip * 48, 0, 0); }
            else if (c.name == "thumb") c.localRotation = Quaternion.Euler(grip * 20, 40, 0);
        }
    }

    // where the head is: height, towards the base, along the wall, then nod / turn / tilt
    void ColPose(float y, float inward, float along, float pitch, float yaw, float roll)
    {
        colHead.localPosition = COLP + COLI * inward + COLT * along + V(0, y, 0);
        colHead.localRotation = Quaternion.LookRotation(COLI) * Quaternion.Euler(pitch, yaw, roll);
    }

    void ColossusTick(float dt)
    {
        if (colHead == null) return;
        bool done = State.Get(S.dx, "colossus") > 0, cut = ez != null && ez.kind == 8;
        // a hidden interaction: he only shows once you are near the edge of the base
        bool near = realm == "base" && hypot(me.x - COLP.x, me.z - COLP.z) < 45f, on = cut || (!done && near);
        colHead.Vis(on); if (!on) { colHand.Vis(false); levG.Vis(false); levHook.Vis(false); levRope.enabled = false; return; }
        if (ez != null && ez.kind == 8) return;
        // peeking over the wall: breathing slowly, puffing steam
        ColPose(COLY + Mathf.Sin(clock * .6f) * .5f, 0, Mathf.Sin(clock * .23f) * 1.2f, Mathf.Sin(clock * .5f) * 2, Mathf.Sin(clock * .31f) * 6, 0);
        colPuff -= dt; if (colPuff <= 0 && realm == "base") { colPuff = 1.4f; var tp = colHead.localPosition + V(0, 5.5f, 0); fx.Dust(tp.x, tp.y, tp.z, 6, 0xf2f2f2, 3.2f, 2.5f); }
        if (realm == "base" && ez == null && !menu && fishing == null && cine == null && !me.ko && hypot(me.x - COLP.x, me.z - COLP.z) < 21f)
        {
            hook = null; ez = new Ez { kind = 8, dur = 14.5f }; ezSub = ""; ezHint = null; Sfx("creak"); me.vx = me.vz = 0;
        }
    }

    // the cutscene, second by second
    void ColossusEz(Ez z, float dt)
    {
        float t = z.t;
        const float LOW = 2.6f, LEVI0 = 3.4f, FLY = 4.9f, HIT = 5.6f, REEL = 6.7f, RUN = 6.9f;
        // the head: lowers onto the wall, stares, gets hit and recoils, turns and runs along the wall
        float lo = Ph(t, 0, LOW), hitK = Mathf.Clamp01((t - HIT) / .9f), recoil = hitK > 0 ? Mathf.Sin(hitK * Mathf.PI) * (1 - hitK * .4f) : 0;
        float turn = Ph(t, RUN, RUN + .7f), rt = Mathf.Max(0, t - RUN), along = 4.5f * rt * rt + 3f * rt, away = Ph(t, RUN, RUN + 2f) * 10;
        float bob = rt > 0 ? Mathf.Abs(Mathf.Sin(rt * 6.5f)) * 1.1f : 0;
        float y = Mathf.Lerp(COLY, 25.5f, lo) + bob + Ph(t, RUN + 1, RUN + 3) * 4;
        ColPose(y, 2.5f * lo - 1.5f * recoil - away, along, 12 * lo - 12 * recoil, 90 * turn + Mathf.Sin(t * 20) * recoil * 6, Mathf.Sin(t * 14) * recoil * 4 * (1 - turn));
        if (!z.f1 && t > LOW) { z.f1 = true; Sfx("crash", .8f); me.shake = .5f; var p = COLP + COLI * 7.6f; fx.Dust(p.x, 20, p.z, 16, 0xb09a7a, 2, 3); fx.Wave(p.x, p.z, 0xb09a7a, 8); }
        if (t < LOW && Mathf.Repeat(t, .5f) < dt) Sfx("creak", .5f);
        if (rt > 0 && Mathf.Repeat(rt, .55f) < dt) { Sfx("crash", .35f); me.shake = Mathf.Max(me.shake, .15f); var h = colHead.localPosition; fx.Dust(h.x, 20, h.z, 8, 0xb09a7a, 2, 3); }
        if (t > 1 && Mathf.Repeat(t, 1.2f) < dt) { var tp = colHead.localPosition + V(0, 5.5f, 0); fx.Dust(tp.x, tp.y, tp.z, 5, 0xf2f2f2, 3.2f, 2.5f); }

        // the hand: reaches up out of sight, slams onto the wall top at the same time as the head settles, grips tight (trembles when he is hit), lets go to run
        float gl = 12 * (1 - Ph(t, .4f, LOW)) + Ph(t, RUN, RUN + 1.5f) * 16, gg = Ph(t, LOW - .8f, LOW + .5f) * (1 - Ph(t, RUN - .2f, RUN + .5f));
        colHand.Vis(t > .4f && t < RUN);   // the hand just vanishes when he runs ColHand(gl + Mathf.Sin(t * 40) * recoil * .25f, 9f + along * .6f * Ph(t, RUN, RUN + 1f), gg + Mathf.Sin(t * 30) * recoil * .06f);
        // the camera stays down in the base, looking up at him
        Vector3 rest = COLP + COLI * 2.5f + V(0, 25.5f, 0), B = V(COLP.x * .5f, 11, COLP.z * .5f) + COLT * 6;
        Vector3 dirH = (rest - B); dirH.y = 0; dirH.Normalize(); Vector3 right = Vector3.Cross(Vector3.up, dirH);
        Vector3 pos = Vector3.Lerp(Eye(), B, Smooth(t / 2f)) + V(0, Mathf.Sin(t * .8f) * .15f, 0);
        EzLook(pos, Vector3.Lerp(colHead.localPosition, Vector3.Lerp(rest, colHead.localPosition, Smooth((t - RUN) / 2f)), Smooth((t - 1f) / 1f)));

        // Levi comes swinging in from the left, fires his hook into the Colossus's face, reels in, then goes after him along the wall
        Vector3 L0 = B + dirH * 14 - right * 18 + V(0, -3, 0), L1 = B + dirH * 12 + right * 2 + V(0, 3.5f, 0);
        Vector3 hf = colHead.TransformPoint(V(1.4f, .2f, 4.5f));
        Vector3 lp, face = hf;
        if (t < FLY) lp = Vector3.Lerp(L0, L1, Smooth((t - LEVI0) / (FLY - LEVI0))) + V(0, Mathf.Sin(Mathf.Clamp01((t - LEVI0) / (FLY - LEVI0)) * Mathf.PI) * 1.8f, 0);
        else if (t < REEL) lp = Vector3.Lerp(L1, hf + (B - hf).normalized * 6 + V(0, 2, 0), Smooth((t - HIT) / (REEL - HIT)));
        else
        {   // after the titan, along the top of the wall, a little behind him and always on the base side
            float la = Mathf.Max(0, along - 9) * Mathf.Min(1, (t - REEL) / .6f); var fr = hf + (B - hf).normalized * 6 + V(0, 2, 0);
            Vector3 to = COLP + COLI * 9 + COLT * la + V(0, 17 + Mathf.Sin(t * 5) * .6f, 0);
            lp = Vector3.Lerp(fr, to, Smooth((t - REEL) / 1.2f));
        }
        bool levi = t > LEVI0 && lp.sqrMagnitude < 40000f;
        levG.Vis(levi); levG.localPosition = lp; levG.Sc1(2.2f);
        Vector3 vel = t < FLY ? (L1 - L0).normalized : t < REEL ? (hf - lp).normalized : COLT;
        levG.localRotation = Quaternion.LookRotation(vel, Vector3.up) * Quaternion.Euler(30, 0, 0);

        // the hook flies out of his hand to the face, then the rope stays tight while he reels in; later a second one swings him along the wall
        Vector3 hand = levG.TransformPoint(V(.34f, 1.2f, .9f)), anchor; float flown;
        if (t >= FLY && t < REEL + .3f) { flown = Mathf.Clamp01((t - FLY) / (HIT - FLY)); anchor = Vector3.Lerp(hand, face, flown); }
        else if (t >= REEL + .3f && levi) { flown = 1; anchor = lp + COLT * 14 + V(0, -.5f, 0); }
        else { flown = 0; anchor = hand; }
        bool rope = flown > 0 && levi; levRope.enabled = rope; levHook.Vis(rope);
        if (rope)
        {
            for (int i = 0; i < 12; i++) { float u = i / 11f; levRope.SetPosition(i, Vector3.Lerp(hand, anchor, u) + V(0, -Mathf.Sin(u * Mathf.PI) * (1 - flown) * 1.5f, 0)); }
            levHook.localPosition = anchor; levHook.localRotation = Quaternion.FromToRotation(Vector3.up, (anchor - hand).normalized);
        }
        if (!z.f2 && t > FLY) { z.f2 = true; Sfx("hookThrow"); }
        if (!z.f3 && t > HIT) { z.f3 = true; Sfx("crash"); Sfx("power", .6f); me.shake = .8f; HUD.Flash(.35f); fx.Flare(hf.x, hf.y, hf.z, 0xfff0c8, 7, .4f); fx.Dust(hf.x, hf.y, hf.z, 14, 0xe08060, 2, 3); }

        ezSub = t < HIT + .1f ? "" : t < 7.5f ? "Colossus: Is that Levi??" : t < 10 ? "Colossus: NOT AGAIN" : t < 13 ? "Levi: Give up on your dream and die" : "";
        if (t >= z.dur)
        {
            ez = null; ezSub = null; colHand.Vis(false); levG.Vis(false); levHook.Vis(false); levRope.enabled = false; S.dx["colossus"] = 1; S.dx["colossusSeen"] = 1; Sfx("power");
            HUD.Toast("TATAKAE! The Colossus ran off. Who was that guy?", 5); S.Save();
        }
    }
}
