using System;
using System.Collections.Generic;
using UnityEngine;

// The hunt wolf, the two-headed tiger, the skull bear and the last horror, each with a boss version. Each part of the body is one smooth skin wrapped round a handful of soft blobs
// (so shoulders, necks and jaws flow into each other), coloured point by point, with fur, teeth, claws, spikes and scales on top.
// Every part is sculpted once and then shared by all beasts of that kind. Same rig as the other animals: head, tail, legs, knees.
public partial class Game
{
    class BeastParts { public Geo body, bodyShine, head, headShine, eyes, upF, loF, loShineF, upB, loB, loShineB, upShine, tail, tailShine; }
    static readonly Dictionary<string, BeastParts> beastParts = new Dictionary<string, BeastParts>();
    static Vector3 P3(float x, float y, float z) { return new Vector3(x, y, z); }
    static Color Rgb8(int h) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1); }
    static Color Mix(Color a, Color b, float k) { return Color.Lerp(a, b, Mathf.Clamp01(k)); }

    // ---------- the wolf: shaggy, hunched, a blood-soaked snarl full of jagged teeth
    static BeastParts WolfParts(bool boss)
    {
        BeastParts w; string key = boss ? "wolfB" : "wolf"; if (beastParts.TryGetValue(key, out w)) return w;
        w = new BeastParts(); beastParts[key] = w;
        Color fur = Rgb8(boss ? 0x2e2627 : 0x6e5549), back = Rgb8(boss ? 0x0f0c0e : 0x332823), pale = Rgb8(boss ? 0x5c4a48 : 0x9a8272), blood = Rgb8(0x8e1c16), gore = Rgb8(0x4a0806), tooth = Rgb8(0xe9ddb8), claw = Rgb8(0x1d1712);
        // body: deep chest and a high ruff of muscle over the shoulders, narrow waist, strong haunches
        var s = new Sculpt();
        s.Ell(0, .74f, .24f, .24f, .29f, .3f); s.Ell(0, .68f, -.06f, .19f, .21f, .34f); s.Ell(0, .69f, -.36f, .21f, .23f, .23f);
        s.Ell(0, .9f, .2f, .2f, .19f, .25f); s.Cap(P3(0, .8f, .3f), P3(0, .84f, .56f), .2f, .13f);
        foreach (int sd in new[] { -1, 1 }) { s.Ell(sd * .15f, .7f, .32f, .12f, .2f, .15f); s.Ell(sd * .14f, .66f, -.32f, .11f, .19f, .17f); }
        System.Func<Vector3, Vector3, Color> coat = (p, n) =>
        {
            var c = Mix(fur, back, (p.y - .82f) * 6 + n.y * .5f); c = Mix(c, pale, (.6f - p.y) * 7 - n.y * .3f + Mathf.Max(0, p.z - .42f) * 3);
            c = Mix(c, blood, (p.z - .42f) * 5 + (.78f - p.y) * 4 - 1.1f + Sculpt.Noise(p * 17) * .9f);
            return c * (.86f + .28f * Sculpt.Noise(p * 31));
        };
        w.body = s.Skin(.026f, coat);
        s.Fur(w.body, 2100, .085f, p => p.z > .1f && p.y > .68f ? 1.55f : 1, P3(0, -.55f, -1), .0105f, 7);   // the mane is longest
        if (boss) for (int i = 0; i < 6; i++) { var q = s.Top(0, .4f - i * .14f, 2f); float len = .28f - Mathf.Abs(i - 1.5f) * .03f; s.Spike(w.body, q - P3(0, .03f, 0), q + P3(0, len, -len * .8f), .042f, tooth); }
        // head: heavy brow, long muzzle, jaws wide open
        var h = new Sculpt();
        h.Cap(P3(0, -.01f, -.2f), P3(0, 0, -.02f), .14f, .13f); h.Ell(0, .02f, .02f, .15f, .13f, .14f);
        h.Cap(P3(0, .015f, .08f), P3(0, -.005f, .29f), .09f, .055f);                                  // upper jaw
        h.Cap(P3(0, -.11f, .04f), P3(0, -.19f, .24f), .07f, .035f);                                   // lower jaw, dropped
        foreach (int sd in new[] { -1, 1 })
        {
            h.Ell(sd * .085f, -.035f, .02f, .075f, .085f, .09f); h.Ell(sd * .06f, .085f, .1f, .06f, .035f, .055f);   // cheek and brow
            h.Cap(P3(sd * .085f, .09f, -.04f), P3(sd * .15f, .25f, -.09f), .055f, .006f);              // ear
            h.Cap(P3(sd * .1f, -.03f, -.01f), P3(sd * .05f, -.13f, .08f), .035f, .025f);               // corner of the mouth
            h.Cut(sd * .052f, .048f, .15f, .033f);                                                     // eye socket
        }
        System.Func<Vector3, Vector3, Color> face = (p, n) =>
        {
            var c = Mix(fur, back, (p.y - .04f) * 9 - Mathf.Abs(p.x) * 3);
            c = Mix(c, pale, Mathf.Abs(p.x) * 14 - 1.3f - Mathf.Abs(p.y) * 4);
            float soak = (p.z - .1f) * 6 - Mathf.Max(0, p.y - .0f) * 22 + Sculpt.Noise(p * 23) * 2.6f - 1.5f; c = Mix(c, Mix(blood, gore, Sculpt.Noise(p * 41) * 1.6f - .4f), soak);
            if (p.y < -.02f && p.z > .02f && n.y * (p.y > -.09f ? -1 : 1) > .25f) c = gore;            // inside the mouth
            c = Mix(c, gore, 1 - (new Vector3(Mathf.Abs(p.x) - .055f, p.y - .048f, p.z - .14f).magnitude - .025f) * 38);
            return c * (.85f + .3f * Sculpt.Noise(p * 37));
        };
        w.head = h.Skin(.014f, face);
        h.Fur(w.head, 500, .058f, p => p.z > .04f ? 0 : 1.5f - Mathf.Max(0, p.z) * 6, P3(0, -.4f, -1), .0085f, 11);
        h.Ball(w.head, P3(0, .012f, .345f), .03f, claw);
        foreach (int sd in new[] { -1, 1 })
        {
            h.Spike(w.head, P3(sd * .045f, -.035f, .29f), P3(sd * .05f, -.13f, .31f), .015f, tooth);   // fangs
            h.Spike(w.head, P3(sd * .032f, -.19f, .25f), P3(sd * .04f, -.11f, .275f), .012f, tooth);
            for (int i = 0; i < 6; i++)
            {
                float z = .11f + i * .028f, j = Sculpt.Noise(P3(i, sd, 3));
                h.Spike(w.head, P3(sd * (.072f - i * .006f), -.042f, z), P3(sd * (.082f - i * .006f), -.08f - j * .025f, z + .008f), .009f, tooth);
                h.Spike(w.head, P3(sd * (.055f - i * .004f), -.11f - i * .014f, z - .01f), P3(sd * (.066f - i * .004f), -.065f - i * .014f + j * .015f, z - .004f), .008f, tooth);
            }
            for (int i = 0; i < 3; i++) h.Spike(w.head, P3(sd * .012f * i, -.05f, .318f), P3(sd * .012f * i, -.078f, .32f), .006f, tooth);
            var str = blood * 1.15f; h.Tube(w.head, P3(sd * .05f, -.11f, .28f), P3(sd * .045f, -.29f - .03f * sd, .26f), .0035f, .001f, str);   // drool
        }
        h.Tube(w.head, P3(0, -.15f, .05f), P3(0, -.165f, .22f), .032f, .018f, Rgb8(0x9c2f35));       // tongue
        foreach (int sd in new[] { -1, 1 }) h.Ball(w.eyes ?? (w.eyes = new Geo { idx = new List<int>() }), P3(sd * .05f, .046f, .137f), .022f, Color.white);
        // legs: thick at the shoulder, thin wrists, big paws with dark claws, the front ones red
        for (int f = 0; f < 2; f++)
        {
            bool front = f == 0;
            var u = new Sculpt(); u.Ell(0, -.02f, 0, .085f, .15f, front ? .1f : .13f); u.Cap(P3(0, -.05f, 0), P3(0, -.28f, front ? -.02f : -.05f), .075f, .048f);
            var up = u.Skin(.018f, coat.At(P3(0, .54f, front ? .3f : -.3f))); u.Fur(up, 220, .065f, p => 1, P3(0, -1, -.5f), .009f, 3 + f);
            var l = new Sculpt(); l.Cap(P3(0, 0, front ? -.02f : -.05f), P3(0, -.21f, 0), .048f, .037f); l.Ell(0, -.235f, .04f, .072f, .045f, .085f);
            for (int t = -1; t <= 1; t++) l.Ell(t * .042f, -.248f, .1f, .026f, .025f, .04f);
            var lo = l.Skin(.012f, (p, n) => { var c = Mix(fur, pale, (-p.y - .05f) * 4); if (front) c = Mix(c, blood, (-p.y - .11f) * 9 + Sculpt.Noise(p * 29) * 1.3f - .7f); return c * (.85f + .3f * Sculpt.Noise(p * 41)); });
            l.Fur(lo, 55, .05f, p => p.y > -.16f ? 1 : 0, P3(0, -.7f, -1), .01f, 19 + f);
            for (int t = -1; t <= 1; t++) l.Spike(lo, P3(t * .042f, -.245f, .128f), P3(t * .046f, -.272f, .172f), .011f, claw);
            if (front) { w.upF = up; w.loF = lo; } else { w.upB = up; w.loB = lo; }
        }
        // a big bushy tail hanging low
        var tl = new Sculpt(); tl.Cap(P3(0, 0, .02f), P3(0, -.16f, -.22f), .06f, .1f); tl.Cap(P3(0, -.16f, -.22f), P3(0, -.42f, -.4f), .1f, .025f);
        w.tail = tl.Skin(.022f, (p, n) => Mix(fur, back, -p.z * 2.4f - .1f + n.y * .5f) * (.85f + .3f * Sculpt.Noise(p * 29)));
        tl.Fur(w.tail, 520, .11f, p => 1, P3(0, -.5f, -1), .011f, 23);
        return w;
    }

    // ---------- the tiger: two heads, striped, with a shimmering scale armour, spikes down its back and hooked claws
    static BeastParts TigerParts(bool boss)
    {
        BeastParts w; string key = boss ? "tigerB" : "tiger"; if (beastParts.TryGetValue(key, out w)) return w;
        w = new BeastParts(); beastParts[key] = w;
        Color orange = Rgb8(boss ? 0xb8380f : 0xd9731f), dark = Rgb8(boss ? 0x5e150a : 0xa8480f), black = Rgb8(0x14100d), white = Rgb8(boss ? 0xd8c4b4 : 0xf1e8d6), tooth = Rgb8(0xefe6c4), horn = Rgb8(0x6f9a96), tongue = Rgb8(0xb34a55), maw = Rgb8(0x4a1114);
        Color[] gem = boss ? new[] { Rgb8(0x6a1fb0), Rgb8(0xc0208a), Rgb8(0x3a1a78), Rgb8(0xff3a78), Rgb8(0x4a20c8), Rgb8(0x8a1050) }
                           : new[] { Rgb8(0x1f9a86), Rgb8(0x2b78c4), Rgb8(0x6d46b8), Rgb8(0x2fae5a), Rgb8(0x8a3f9e), Rgb8(0x13808f) };
        System.Func<float, Color> scaleCol = v => { float x = Mathf.Repeat(v, 1) * gem.Length; int i = (int)x % gem.Length; return Color.Lerp(gem[i], gem[(i + 1) % gem.Length], x - (int)x); };
        // stripes: wavy black bands across the body, thinner toward the belly
        System.Func<float, float, float, float> stripe = (along, around, wid) =>
        {
            float v = along * 34 + Mathf.Sin(around * 13 + along * 9) * 1.3f + Sculpt.Noise(new Vector3(along * 11, around * 11, 5)) * 1.5f;
            return Mathf.Clamp01((Mathf.Sin(v) - wid) * 5);
        };
        System.Func<Vector3, Vector3, Color> coat = (p, n) =>
        {
            var c = Mix(orange, dark, (p.y - 1f) * 5 + Sculpt.Noise(p * 8) * .5f - .2f);
            c = Mix(c, white, -n.y * 2.2f - .7f + (.66f - p.y) * 5);
            c = Mix(c, black, stripe(p.z, p.y + Mathf.Abs(p.x) * .4f, .45f));
            return c * (.9f + .2f * Sculpt.Noise(p * 39));
        };
        var s = new Sculpt();
        s.Ell(0, .83f, .36f, .36f, .39f, .38f); s.Ell(0, .75f, -.08f, .28f, .28f, .48f); s.Ell(0, .8f, -.52f, .31f, .33f, .32f);
        s.Ell(0, 1.04f, .28f, .27f, .24f, .34f);
        foreach (int sd in new[] { -1, 1 })
        {
            s.Cap(P3(sd * .13f, .93f, .42f), P3(sd * .27f, .98f, .76f), .2f, .14f);                    // two necks
            s.Ell(sd * .24f, .77f, .46f, .16f, .28f, .2f); s.Ell(sd * .22f, .72f, -.46f, .15f, .27f, .23f);
        }
        w.body = s.Skin(.032f, coat);
        s.Fur(w.body, 500, .065f, p => p.y < .72f ? 1.3f : .6f, P3(0, -.4f, -1), .014f, 5);
        w.bodyShine = new Geo { idx = new List<int>() };
        // scales: a plated saddle over the shoulders and back, patches on the flanks and hips
        s.Scales(w.body, w.bodyShine, .062f, p => p.y > 1.05f - Mathf.Max(0, p.z) * .08f && Mathf.Abs(p.x) < .2f + Mathf.Max(0, p.z) * .2f && p.z < .62f
            || Sculpt.Noise(p * 6.5f) > .74f && p.y > .66f && p.z < .5f, p => scaleCol(p.z * .9f + p.y * .7f + Sculpt.Noise(p * 9) * .35f), P3(0, -.25f, -1));
        for (int i = 0; i < 13; i++)
        {
            float z = .5f - i * .095f; var b = s.Top(0, z, 1.6f); float len = (.09f + .1f * Mathf.Sin(Mathf.Clamp01((i + 1) / 9f) * Mathf.PI)) * (boss ? 2 : 1);
            s.Spike(w.bodyShine, b - P3(0, .02f, 0), b + P3(0, len, -len * .9f), .04f, scaleCol(i * .13f));
            if (i < 8) foreach (int sd in new[] { -1, 1 }) { var q = s.Top(sd * .11f, z - .03f, 1.6f); s.Spike(w.bodyShine, q - P3(0, .02f, 0), q + P3(sd * len * .25f, len * .55f, -len * .6f), .027f, scaleCol(i * .13f + .4f)); }
        }
        // one head (both necks use it): broad skull, white muzzle and cheeks, open fanged mouth
        var h = new Sculpt();
        h.Cap(P3(0, -.03f, -.24f), P3(0, -.01f, -.04f), .15f, .15f); h.Ell(0, .02f, 0, .18f, .16f, .15f);
        h.Ell(0, -.035f, .14f, .105f, .07f, .09f); h.Cap(P3(0, .04f, .08f), P3(0, -.005f, .2f), .065f, .05f);
        h.Cap(P3(0, -.13f, .02f), P3(0, -.175f, .15f), .08f, .045f);                                   // lower jaw
        foreach (int sd in new[] { -1, 1 })
        {
            h.Ell(sd * .14f, -.045f, -.01f, .085f, .1f, .08f); h.Ell(sd * .045f, -.04f, .19f, .058f, .045f, .045f);   // ruff and whisker pad
            h.Ell(sd * .075f, .1f, .09f, .07f, .035f, .055f);
            h.Ell(sd * .125f, .155f, -.04f, .06f, .065f, .03f);                                        // round ear
            h.Cap(P3(sd * .11f, -.05f, -.02f), P3(sd * .06f, -.15f, .06f), .04f, .03f);
            h.Cut(sd * .065f, .048f, .145f, .03f);
        }
        System.Func<Vector3, Vector3, Color> face = (p, n) =>
        {
            float ax = Mathf.Abs(p.x); var c = orange; var e = new Vector3(ax - .068f, p.y - .05f, p.z - .14f);
            c = Mix(c, white, Mathf.Max(Mathf.Max((-p.y - .02f) * 22, 1 - (e - P3(.005f, .045f, 0)).magnitude * 24), (p.z - .15f) * 25 - (p.y - .0f) * 45));
            float brow = Mathf.Sin(ax * 110 + p.y * 30) * Mathf.Clamp01((p.y - .07f) * 30), side = Mathf.Sin(p.y * 75 - ax * 25 + p.z * 20) * Mathf.Clamp01((ax - .1f) * 30);
            c = Mix(c, black, Mathf.Max((brow - .35f) * 4, (side - .45f) * 4)); c = Mix(c, black, (stripe(p.z, p.y, .55f)) * Mathf.Clamp01(-p.z * 20 - .5f));
            c = Mix(c, black, 1 - (e.magnitude - .03f) * 70);
            if (ax > .1f && p.y > .16f && p.z > -.035f) c = white * .9f;                              // inside the ear
            if (p.y < -.065f && p.z > 0 && n.y * (p.y > -.11f ? -1 : 1) > .25f) c = maw;
            return c * (.9f + .2f * Sculpt.Noise(p * 45));
        };
        w.head = h.Skin(.015f, face);
        h.Fur(w.head, 260, .06f, p => p.z > .02f || p.y > .08f ? 0 : 1.4f, P3(0, -.6f, -1), .012f, 31);
        h.Ball(w.head, P3(0, .012f, .238f), .032f, Rgb8(0x8a3b3e));
        foreach (int sd in new[] { -1, 1 })
        {
            h.Spike(w.head, P3(sd * .052f, -.068f, .195f), P3(sd * .055f, -.155f, .2f), .017f, tooth);
            h.Spike(w.head, P3(sd * .045f, -.17f, .155f), P3(sd * .048f, -.1f, .18f), .013f, tooth);
            for (int i = 0; i < 4; i++)
            {
                float z = .1f + i * .022f;
                h.Spike(w.head, P3(sd * .078f, -.08f, z), P3(sd * .08f, -.105f, z), .008f, tooth);
                h.Spike(w.head, P3(sd * .055f, -.14f - i * .007f, z - .005f), P3(sd * .058f, -.112f - i * .007f, z - .005f), .007f, tooth);
            }
            for (int i = 0; i < 4; i++) { var b = P3(sd * .075f, -.035f - i * .012f, .2f - i * .012f); h.Tube(w.head, b, b + P3(sd * .14f, -.015f * i, -.01f), .0022f, .0006f, white); }   // whiskers
        }
        for (int i = -2; i <= 2; i++) h.Spike(w.head, P3(i * .017f, -.078f, .215f), P3(i * .017f, -.098f, .216f), .007f, tooth);
        h.Tube(w.head, P3(0, -.14f, .03f), P3(0, -.14f, .14f), .036f, .026f, tongue);
        w.headShine = new Geo { idx = new List<int>() };
        if (boss) foreach (int sd in new[] { -1, 1 }) { var a = P3(sd * .085f, .13f, .02f); var m = P3(sd * .17f, .25f, -.07f); h.Tube(w.headShine, a, m, .036f, .024f, horn); h.Spike(w.headShine, m, P3(sd * .19f, .38f, -.01f), .024f, horn); }
        h.Scales(w.head, w.headShine, .032f, p => p.y < -.03f && p.z < .06f && p.z > -.06f && Mathf.Abs(p.x) > .09f, p => scaleCol(p.y * 4 + p.z * 3), P3(0, -.3f, -1));
        foreach (int sd in new[] { -1, 1 }) h.Ball(w.eyes ?? (w.eyes = new Geo { idx = new List<int>() }), P3(sd * .064f, .048f, .133f), .022f, Color.white);
        // legs: heavy, striped, scaled at the shoulder and wrist, huge paws with long curved claws
        for (int f = 0; f < 2; f++)
        {
            bool front = f == 0;
            var u = new Sculpt(); u.Ell(0, -.02f, 0, .13f, .2f, front ? .14f : .18f); u.Cap(P3(0, -.06f, 0), P3(0, -.31f, front ? -.02f : -.05f), .115f, .085f);
            System.Func<Vector3, Vector3, Color> legCoat = (p, n) => Mix(Mix(orange, black, stripe(p.y + p.z * .3f, p.x + p.z, .5f)), white, p.x * 0 - n.y - .6f);
            var up = u.Skin(.022f, legCoat);
            var us = new Geo { idx = new List<int>() }; if (front) u.Scales(up, us, .05f, p => p.z > .02f || Sculpt.Noise(p * 9) > .7f, p => scaleCol(p.y + p.z), P3(0, -1, -.2f));
            var l = new Sculpt(); l.Cap(P3(0, 0, front ? -.02f : -.05f), P3(0, -.22f, .01f), .085f, .072f); l.Ell(0, -.235f, .06f, .125f, .065f, .13f);
            for (int t = 0; t < 4; t++) l.Ell((t - 1.5f) * .058f, -.248f, .155f, .034f, .042f, .055f);
            var lo = l.Skin(.015f, (p, n) => Mix(Mix(orange, black, stripe(p.y, p.x + p.z, .6f) * Mathf.Clamp01((p.y + .18f) * 20)), white, (p.z - .13f) * 12) * (.9f + .2f * Sculpt.Noise(p * 39)));
            var ls = new Geo { idx = new List<int>() };
            if (front) l.Scales(lo, ls, .036f, p => p.z > .03f && p.y > -.21f && p.y < -.05f, p => scaleCol(p.y * 2 + p.x), P3(0, -1, 0));
            for (int t = 0; t < 4; t++)
            {
                float x = (t - 1.5f) * .058f;
                l.Spike(ls, P3(x, -.232f, .19f), P3(x * 1.08f, -.232f, .25f), .019f, horn); l.Spike(ls, P3(x * 1.08f, -.232f, .248f), P3(x * 1.12f, -.278f, .275f), .011f, horn);
            }
            if (front) { w.upF = up; w.upShine = us; w.loF = lo; w.loShineF = ls; } else { w.upB = up; w.loB = lo; w.loShineB = ls; }
        }
        // a long striped tail that ends in plates and spikes
        var tl = new Sculpt(); Vector3 t0 = P3(0, 0, .03f), t1 = P3(0, -.2f, -.3f), t2 = P3(0, -.22f, -.55f), t3 = P3(0, -.05f, -.72f);
        tl.Cap(t0, t1, .09f, .06f); tl.Cap(t1, t2, .06f, .052f); tl.Cap(t2, t3, .052f, .03f);
        w.tail = tl.Skin(.018f, (p, n) => Mix(orange, black, Mathf.Clamp01((Mathf.Sin(p.z * 46) - .3f) * 4)));
        w.tailShine = new Geo { idx = new List<int>() };
        tl.Scales(w.tail, w.tailShine, .034f, p => p.z < -.45f, p => scaleCol(p.z * 3), P3(0, .2f, -1));
        foreach (var d in new[] { P3(0, .12f, -.06f), P3(.09f, .05f, -.08f), P3(-.09f, .05f, -.08f), P3(0, .03f, -.14f) }) tl.Spike(w.tailShine, t3, t3 + d, .022f, horn);
        return w;
    }

    // ---------- the bear: bare, scarred grey hide over a huge hump, a skull for a face and long black shag underneath
    static BeastParts BearParts(bool boss)
    {
        BeastParts w; string key = boss ? "bearB" : "bear"; if (beastParts.TryGetValue(key, out w)) return w;
        w = new BeastParts(); beastParts[key] = w;
        Color hide = Rgb8(boss ? 0x3f3a39 : 0x6a625c), bruise = Rgb8(boss ? 0x221a1c : 0x463b39), shag = Rgb8(0x141112), blood = Rgb8(0x4e0c0a), bone = Rgb8(0xcbbfa6), boneD = Rgb8(0x7d6c58), hole = Rgb8(0x0c0807), tooth = Rgb8(0xe2d6b4);
        float gore = boss ? .5f : .66f;
        System.Func<Vector3, Vector3, Color> skin = (p, n) =>
        {
            var c = Mix(hide, bruise, (Sculpt.Noise(p * 6) - .42f) * 3);
            c = Mix(c, bruise * .75f, (Mathf.Sin(p.y * 46 + p.z * 17 + Sculpt.Noise(p * 9) * 5) - .75f) * 2);      // wrinkles
            c = Mix(c, blood, (Sculpt.Noise(p * 5.3f + new Vector3(7, 2, 9)) - gore) * 9 * Mathf.Clamp01(Sculpt.Noise(p * 21) * 2 - .4f));
            c = Mix(c, shag, (.62f - p.y) * 5 + Sculpt.Noise(p * 13) - .5f);
            return c * (.85f + .3f * Sculpt.Noise(p * 33));
        };
        var s = new Sculpt { soft = .15f };
        s.Ell(0, 1.07f, .26f, .46f, .5f, .46f); s.Ell(0, 1.34f, .14f, .33f, .28f, .38f);                  // chest and hump
        s.Ell(0, .91f, -.22f, .36f, .36f, .46f); s.Ell(0, .95f, -.6f, .42f, .43f, .36f);
        s.Cap(P3(0, 1.08f, .46f), P3(0, .98f, .8f), .24f, .14f);
        foreach (int sd in new[] { -1, 1 }) { s.Ell(sd * .3f, 1.05f, .42f, .19f, .36f, .23f); s.Ell(sd * .3f, .88f, -.56f, .18f, .32f, .25f); s.Ell(sd * .2f, 1.3f, .34f, .14f, .14f, .2f); }
        w.body = s.Skin(.04f, skin);
        s.Fur(w.body, 3000, .27f, p => p.y < .84f || p.z < -.66f && p.y < 1.2f ? 1 : p.y < .98f ? .45f : 0, P3(0, -1, -.2f), .006f, 51);   // hanging shag
        s.Fur(w.body, 900, .12f, p => p.y > 1.28f && p.z < .4f || p.z < -.75f ? 1 : 0, P3(0, -.35f, -1), .005f, 53);
        w.bodyShine = new Geo { idx = new List<int>() };
        if (boss)
        {
            // the old one is coming apart: ribs bared through the flanks and a ridge of broken bone over the hump
            foreach (int sd in new[] { -1, 1 }) for (int i = 0; i < 5; i++)
            {
                float z = .18f - i * .13f; var prev = P3(0, 0, 0);
                for (int k = 0; k <= 6; k++) { float a = .15f + k * .28f; var p = s.Side(sd, 1.02f + Mathf.Cos(a) * .3f, z - k * .012f) + P3(sd * .012f, 0, 0); if (k > 0) s.Tube(w.body, prev, p, .024f, .022f, bone); prev = p; }
            }
            for (int i = 0; i < 9; i++) { float z = .5f - i * .14f; var q = s.Top((i % 2 - .5f) * .12f, z, 2.2f); float len = .2f + .16f * Sculpt.Noise(P3(i * 3, 1, 2)); s.Spike(w.body, q - P3(0, .04f, 0), q + P3((i % 3 - 1) * .08f, len, -len * .6f), .05f, bone); }
        }
        // the head: a bare skull with empty sockets, a long snout and a hanging jaw
        var h = new Sculpt();
        h.Cap(P3(0, .03f, -.22f), P3(0, .02f, -.06f), .13f, .15f); h.Ell(0, .06f, .02f, .17f, .14f, .16f);
        h.Cap(P3(0, .04f, .1f), P3(0, -.05f, .38f), .105f, .062f);
        foreach (int sd in new[] { -1, 1 })
        {
            h.Cap(P3(sd * .13f, -.01f, .02f), P3(sd * .07f, -.07f, .2f), .045f, .03f);                 // cheekbone
            h.Ell(sd * .075f, .14f, .1f, .07f, .045f, .07f);
            h.Cap(P3(sd * .1f, -.06f, -.04f), P3(sd * .058f, -.19f, .08f), .034f, .027f); h.Cap(P3(sd * .058f, -.19f, .08f), P3(sd * .018f, -.21f, .3f), .027f, .022f);   // jaw
            h.Cut(sd * .085f, .062f, .155f, .052f);                                                    // eye socket
            h.Cut(sd * .15f, -.005f, .08f, .05f);
            h.Cut(sd * .03f, -.015f, .43f, .03f);                                                      // nose holes
        }
        System.Func<Vector3, Vector3, Color> skull = (p, n) =>
        {
            var c = Mix(bone, boneD, (Sculpt.Noise(p * 14) - .4f) * 2.5f - n.y * .3f);
            float ax = Mathf.Abs(p.x); c = Mix(c, hole, 1 - (new Vector3(ax - .085f, p.y - .062f, p.z - .14f).magnitude - .045f) * 45);
            c = Mix(c, hole, 1 - (new Vector3(ax - .03f, p.y + .015f, p.z - .42f).magnitude - .028f) * 55);
            c = Mix(c, hide, (-p.z - .02f) * 14);                                                      // hide still on the back of the neck
            c = Mix(c, blood, (Sculpt.Noise(p * 17 + new Vector3(3, 5, 1)) - (boss ? .5f : .62f)) * 7);
            if (Sculpt.Noise(new Vector3(p.x * 60, p.y * 22, p.z * 22)) > .8f) c = c * .6f;            // cracks
            return c;
        };
        w.head = h.Skin(.016f, skull);
        h.Fur(w.head, 120, .2f, p => p.z < -.08f ? 1 : 0, P3(0, -.8f, -.6f), .009f, 57);
        foreach (int sd in new[] { -1, 1 })
        {
            h.Spike(w.head, P3(sd * .046f, -.08f, .37f), P3(sd * .05f, -.2f, .375f), .021f, tooth);
            h.Spike(w.head, P3(sd * .026f, -.2f, .29f), P3(sd * .032f, -.09f, .33f), .018f, tooth);
            for (int i = 0; i < 7; i++)
            {
                float z = .14f + i * .033f, x = sd * (.085f - i * .007f);
                h.Spike(w.head, P3(x, -.075f - i * .004f, z), P3(x * 1.05f, -.122f - i * .004f, z), .012f, tooth);
                h.Spike(w.head, P3(x * .7f, -.19f, z - .01f), P3(x * .85f, -.145f, z - .01f), .01f, tooth);
            }
            if (boss) { var a = P3(sd * .12f, .15f, -.02f); var m = P3(sd * .26f, .3f, -.08f); var e = P3(sd * .3f, .46f, .04f); h.Tube(w.head, a, m, .045f, .03f, boneD); h.Spike(w.head, m, e, .03f, bone); }
        }
        for (int i = -2; i <= 2; i++) h.Spike(w.head, P3(i * .019f, -.085f, .425f), P3(i * .02f, -.125f, .428f), .009f, tooth);
        foreach (int sd in new[] { -1, 1 }) h.Ball(w.eyes ?? (w.eyes = new Geo { idx = new List<int>() }), P3(sd * .08f, .062f, .125f), .017f, Color.white);
        // thick legs that disappear into curtains of hair
        for (int f = 0; f < 2; f++)
        {
            bool front = f == 0; float lu = front ? .34f : .3f, ll = front ? .32f : .28f;
            var u = new Sculpt(); u.Ell(0, -.02f, 0, .19f, .27f, front ? .2f : .24f); u.Cap(P3(0, -.08f, 0), P3(0, -lu, 0), .155f, .12f);
            var up = u.Skin(.03f, skin.At(P3(0, front ? .66f : .58f, front ? .46f : -.54f))); u.Fur(up, 650, .25f, p => p.y < -.08f || p.z < -.08f ? 1 : 0, P3(0, -1, -.25f), .006f, 61 + f);
            var l = new Sculpt(); l.Cap(P3(0, 0, 0), P3(0, -ll + .08f, .02f), .12f, .1f); l.Ell(0, -ll + .065f, .09f, .15f, .075f, .18f);
            for (int t = 0; t < 4; t++) l.Ell((t - 1.5f) * .068f, -ll + .05f, .23f, .038f, .04f, .06f);
            var lo = l.Skin(.022f, (p, n) => Mix(shag, bruise, (p.z - .14f) * 9) * (.8f + .4f * Sculpt.Noise(p * 37)));
            l.Fur(lo, 700, .19f, p => p.y > -ll + .13f ? 1 : 0, P3(0, -1, -.15f), .0055f, 67 + f);
            for (int t = 0; t < 4; t++) { float x = (t - 1.5f) * .068f; l.Spike(lo, P3(x, -ll + .05f, .27f), P3(x * 1.1f, -ll + .004f, boss ? .42f : .36f), .022f, boss ? bone : Rgb8(0x2a2320)); }
            if (front) { w.upF = up; w.loF = lo; } else { w.upB = up; w.loB = lo; }
        }
        var tl = new Sculpt(); tl.Cap(P3(0, 0, .06f), P3(0, -.08f, -.12f), .12f, .07f);
        w.tail = tl.Skin(.03f, (p, n) => shag * (.8f + .4f * Sculpt.Noise(p * 37)));
        tl.Fur(w.tail, 400, .25f, p => 1, P3(0, -1, -.5f), .006f, 71);
        return w;
    }

    // ---------- the last tier: a flayed, starved thing on long arms, a horse-like skull with lamp eyes, spines and boils down its back
    static BeastParts HorrorParts(bool boss)
    {
        BeastParts w; string key = boss ? "horrorB" : "horror"; if (beastParts.TryGetValue(key, out w)) return w;
        w = new BeastParts(); beastParts[key] = w;
        Color meat = Rgb8(boss ? 0x8c1a16 : 0x6e2420), deep = Rgb8(boss ? 0x1c0608 : 0x2a1112), rot = Rgb8(boss ? 0x231a1c : 0x3b2e2a), flesh = Rgb8(0x9c6b58), bone = Rgb8(0xc7a684), boneD = Rgb8(0x8a6650), hole = Rgb8(0x120807), boil = Rgb8(boss ? 0xa82018 : 0x7c2a26), tooth = Rgb8(0xd9c59a);
        // raw muscle in long fibres, with patches of dead skin still stuck on
        System.Func<Vector3, Vector3, Color> raw = (p, n) =>
        {
            float fibre = Mathf.Sin((p.x + p.y * .35f) * 105 + p.z * 22 + Sculpt.Noise(p * 7) * 6);
            var c = Mix(meat, deep, fibre * 1.6f - .5f);
            c = Mix(c, rot, (Sculpt.Noise(p * 5.5f + new Vector3(2, 8, 4)) - .52f) * 9);
            return c * (.85f + .3f * Sculpt.Noise(p * 31));
        };
        var s = new Sculpt();
        s.Ell(0, 1.28f, .34f, .34f, .32f, .3f); s.Ell(0, 1.5f, .18f, .24f, .2f, .28f);                      // ribcage and high shoulders
        s.Cap(P3(0, 1.25f, .2f), P3(0, .86f, -.36f), .19f, .11f);                                          // a starved waist
        s.Ell(0, .84f, -.46f, .24f, .19f, .2f); s.Cap(P3(0, 1.4f, .46f), P3(0, 1.48f, .9f), .15f, .095f);   // hips and the long neck
        foreach (int sd in new[] { -1, 1 })
        {
            s.Ell(sd * .27f, 1.24f, .46f, .15f, .2f, .15f); s.Ell(sd * .25f, .84f, -.46f, .12f, .15f, .14f);
            for (int i = 0; i < 4; i++) s.Cap(P3(sd * .1f, 1.44f - i * .07f, .34f - i * .11f), P3(sd * .31f, 1.12f - i * .06f, .42f - i * .13f), .036f, .022f);   // ribs
        }
        w.body = s.Skin(.028f, raw);
        var rng = new System.Random(boss ? 9 : 4); System.Func<float> r = () => (float)rng.NextDouble();
        for (int i = 0; i < 75; i++)                                                                        // boils over the back and hips
        {
            float x = (r() - .5f) * .44f, z = i < 55 ? .42f - r() * .5f : -.36f - r() * .22f; var q = s.Top(x, z, 2.4f); float rad = .022f + r() * .034f;
            s.Ball(w.body, q - P3(0, rad * .3f, 0), rad, boil * (.7f + r() * .6f));
        }
        int spines = boss ? 20 : 13;
        for (int i = 0; i < spines; i++)                                                                    // long bone spines
        {
            float k = i / (float)(spines - 1), z = .66f - k * .86f; var q = s.Top((r() - .5f) * .16f, z, 2.4f);
            float len = (.16f + .3f * Mathf.Sin(k * Mathf.PI * .9f + .25f)) * (boss ? 1.45f : 1) * (.8f + r() * .4f);
            s.Spike(w.body, q - P3(0, .04f, 0), q + P3((r() - .5f) * .2f, len * .8f, -len * .7f), boss ? .032f : .024f, bone);
        }
        for (int i = 0; i < 12; i++) { var q = s.Top(0, -.02f - i * .045f, 2.4f); s.Ball(w.body, q - P3(0, .012f, 0), .032f, boneD); }   // the knuckles of its spine
        for (int i = 0; i < 26; i++)                                                                        // shreds hanging off it
        {
            float x = (r() - .5f) * .3f, z = .6f - r() * 1.1f; var from = P3(x, 1.5f, z); var q = s.Bottom(x, z, .3f); if (q.y > 1.9f) continue;
            s.Tube(w.body, q + P3(0, .04f, 0), q - P3((r() - .5f) * .05f, .07f + r() * .15f, .02f), .014f, .001f, i % 2 == 0 ? rot : deep, 4);
        }
        // the head: a long bare skull with a fixed grin
        var h = new Sculpt();
        h.Cap(P3(0, 0, -.2f), P3(0, .02f, -.05f), .08f, .1f); h.Ell(0, .06f, 0, .14f, .12f, .12f);
        h.Cap(P3(0, .04f, .07f), P3(0, -.22f, .27f), .095f, .058f);                                          // the long face, angled down
        foreach (int sd in new[] { -1, 1 })
        {
            h.Ell(sd * .085f, .08f, .08f, .06f, .045f, .06f);
            h.Cap(P3(sd * .085f, -.03f, -.02f), P3(sd * .045f, -.25f, .15f), .034f, .026f); h.Cap(P3(sd * .045f, -.25f, .15f), P3(sd * .012f, -.3f, .26f), .026f, .022f);
            h.Cut(sd * .075f, .025f, .125f, .042f);
            h.Cut(sd * .026f, -.17f, .325f, .022f);
        }
        System.Func<Vector3, Vector3, Color> skull = (p, n) =>
        {
            var c = Mix(bone, boneD, (Sculpt.Noise(p * 13) - .45f) * 3); float ax = Mathf.Abs(p.x);
            c = Mix(c, hole, 1 - (new Vector3(ax - .075f, p.y - .025f, p.z - .11f).magnitude - .038f) * 50);
            c = Mix(c, hole, 1 - (new Vector3(ax - .026f, p.y + .17f, p.z - .32f).magnitude - .022f) * 60);
            c = Mix(c, raw(p, n), (-p.z - .03f) * 15);
            if (Sculpt.Noise(new Vector3(p.x * 55, p.y * 20, p.z * 25)) > .78f) c = c * .55f;
            return c;
        };
        w.head = h.Skin(.014f, skull);
        for (int i = -4; i <= 4; i++)
        {
            float x = i * .014f, z = .325f - i * i * .0028f;
            h.Spike(w.head, P3(x, -.232f, z), P3(x, -.276f, z + .004f), .008f, tooth); h.Spike(w.head, P3(x, -.31f, z - .02f), P3(x, -.268f, z - .012f), .007f, tooth);
        }
        foreach (int sd in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float k = i / 6f; var a = P3(sd * (.085f - k * .03f), -.09f - k * .11f, .13f + k * .17f); h.Spike(w.head, a, a + P3(sd * .004f, -.05f, .004f), .008f, tooth); }
        if (boss) foreach (int sd in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { var a = P3(sd * (.07f + i * .01f), .14f - i * .02f, -.03f - i * .05f); h.Spike(w.head, a, a + P3(sd * (.12f + i * .03f), .24f - i * .04f, -.14f), .024f, bone); }
        var eyes = w.eyes = new Geo { idx = new List<int>() };
        foreach (int sd in new[] { -1, 1 }) { h.Ball(eyes, P3(sd * .074f, .025f, .102f), .025f, Color.white); if (boss) h.Ball(eyes, P3(sd * .045f, .115f, .085f), .016f, Color.white); }
        // long bony limbs with knotted joints and big splayed hands
        for (int f = 0; f < 2; f++)
        {
            bool front = f == 0; float lu = front ? .56f : .42f, ll = front ? .52f : .34f;
            var u = new Sculpt(); var elbow = P3(0, -lu, front ? -.04f : .02f);
            u.Ell(0, -.03f, 0, .09f, .13f, .11f); u.Cap(P3(0, -.04f, front ? 0 : .02f), elbow, front ? .066f : .085f, .034f); u.Ell(elbow.x, elbow.y, elbow.z, .058f, .065f, .058f);
            var up = u.Skin(.02f, raw.At(P3(front ? .2f : .1f, front ? 1.1f : .7f, 0)));
            var l = new Sculpt(); var wrist = P3(0, -ll + .11f, front ? .03f : -.05f);
            l.Cap(P3(0, 0, elbow.z), wrist, .045f, .036f); l.Cap(P3(0, -.04f, elbow.z), P3(0, -ll * .45f, (elbow.z + wrist.z) / 2), .064f, .034f);
            l.Ell(wrist.x, wrist.y, wrist.z, .05f, .05f, .05f); l.Ell(0, -ll + .055f, wrist.z + .06f, .085f, .042f, .085f);
            for (int t = 0; t < 4; t++) { float x = (t - 1.5f) * .062f; l.Cap(P3(x * .6f, -ll + .06f, wrist.z + .08f), P3(x * 1.3f, -ll + .035f, wrist.z + .2f - Mathf.Abs(t - 1.5f) * .02f), .03f, .019f); }
            var lo = l.Skin(.014f, (p, n) => Mix(raw(p, n), flesh, (-p.y - ll + .2f) * 8));
            for (int t = 0; t < 4; t++) { float x = (t - 1.5f) * .062f * 1.3f, z = wrist.z + .2f - Mathf.Abs(t - 1.5f) * .02f; l.Spike(lo, P3(x, -ll + .035f, z), P3(x * 1.1f, -ll + .004f, z + (boss ? .11f : .065f)), .015f, tooth); }
            if (front) { w.upF = up; w.loF = lo; } else { w.upB = up; w.loB = lo; }
        }
        var tl = new Sculpt(); var t1 = P3(0, -.22f, -.24f); var t2 = P3(0, -.55f, -.34f);
        tl.Cap(P3(0, 0, .04f), t1, .055f, .03f); tl.Cap(t1, t2, .03f, .012f);
        w.tail = tl.Skin(.014f, raw);
        for (int i = 1; i < 6; i++) { float k = i / 6f; var p = Vector3.Lerp(P3(0, 0, 0), t1, k); tl.Spike(w.tail, p, p + P3(0, .08f, -.09f), .014f, bone); }
        return w;
    }

    // ---------- put a sculpted beast together on the usual animal rig
    static Material FurMat { get { Material m; if (!hMats.TryGetValue("fur", out m) || m == null) hMats["fur"] = m = M.Std(0xffffff, rough: .95f, vcol: true); return m; } }
    static Material ShineMat { get { Material m; if (!hMats.TryGetValue("shine", out m) || m == null) hMats["shine"] = m = M.Std(0xffffff, rough: .22f, metal: .55f, vcol: true, emissive: 0x0a1418); return m; } }
    static void Part(Geo g, Material m, Transform p) { if (g != null && g.pos.Count > 0) Sc.Mesh(g, m, p); }

    // how each kind hangs on the rig: tiers 1 to 4 (wolf, two-headed tiger, skull bear, the last horror)
    struct Frame { public float bw, bh, bl, lu, lg, luB, lgB, hy, ty, tz, hipX, hipF, hipB; }
    void BuildHunter(Beast b)
    {
        var K = Hunt.K[b.tier]; int t = b.tier; bool boss = b.boss; float s = boss ? 1.7f : 1f; b.sc = s;
        var W = t == 1 ? WolfParts(boss) : t == 2 ? TigerParts(boss) : t == 3 ? BearParts(boss) : HorrorParts(boss);
        var F = t == 1 ? new Frame { bw = .21f, bh = .25f, bl = .56f, lu = .27f, lg = .54f, luB = .27f, lgB = .54f, hy = .86f, ty = .74f, tz = -.52f, hipX = .15f, hipF = .31f, hipB = -.28f }
              : t == 2 ? new Frame { bw = .32f, bh = .34f, bl = .8f, lu = .3f, lg = .57f, luB = .3f, lgB = .57f, hy = 1.02f, ty = .9f, tz = -.76f, hipX = .26f, hipF = .44f, hipB = -.4f }
              : t == 3 ? new Frame { bw = .5f, bh = .55f, bl = .88f, lu = .34f, lg = .66f, luB = .3f, lgB = .58f, hy = .98f, ty = .95f, tz = -.86f, hipX = .34f, hipF = .46f, hipB = -.54f }
              :          new Frame { bw = .55f, bh = .6f, bl = 1f, lu = .56f, lg = 1.08f, luB = .42f, lgB = .76f, hy = 1.5f, ty = .95f, tz = -.66f, hipX = .34f, hipF = .5f, hipB = -.46f };
        var g = Sc.Group(0, 0, 0, huntRoot); b.g = g; g.Sc1(s);
        float y0 = (t == 4 ? .97f : F.lgB + F.bh * .55f);
        b.radius = Mathf.Max(F.bw * 1.3f, F.bl * .75f) * s; b.eye = (y0 + F.bh * .6f) * s;
        Part(W.body, FurMat, g); Part(W.bodyShine, ShineMat, g);
        // head. The game pushes this group forward before a bite, so both tiger heads hang in one group
        var head = Sc.Group(0, F.hy, K.bl * .98f, g); b.head = head;
        var eyeM = t == 1 ? (boss ? HM(0xff2a12, 0xe01800) : HM(0xf4f0c0, 0xa8a060)) : t == 2 ? (boss ? HM(0xff40a0, 0xd02070) : HM(0xd8f050, 0x708018))
                 : t == 3 ? (boss ? HM(0xff1808, 0xe00800) : HM(0x9a1008, 0x500400)) : (boss ? HM(0x7cff3a, 0x50e010) : HM(0xf6ee40, 0xc0a800));
        foreach (int sd in t == 2 ? new[] { -1, 1 } : new[] { 0 })
        {
            var one = Sc.Group(sd * .27f, sd * .012f, t == 2 ? -.03f : .02f, head);
            if (t == 2) one.Rot(0, sd * .2f, -sd * .06f); else one.Sc1(t == 1 ? 1.1f : 1f);
            Part(W.head, FurMat, one); Part(W.headShine, ShineMat, one); Part(W.eyes, eyeM, one);
            if (t == 2) foreach (int e in new[] { -1, 1 }) Sc.Box(.007f, .03f, .006f, HM(0x0a0a06), e * .064f, .048f, .156f, one);   // slit pupils
        }
        var tail = Sc.Group(0, F.ty, F.tz, g); b.tail = tail; Part(W.tail, FurMat, tail); Part(W.tailShine, ShineMat, tail);
        b.legs = new Transform[4]; b.knees = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            int side = i % 2 == 0 ? -1 : 1; bool front = i < 2;
            var hip = Sc.Group(side * F.hipX, front ? F.lg : F.lgB, front ? F.hipF : F.hipB, g); b.legs[i] = hip;
            Part(front ? W.upF : W.upB, FurMat, hip); if (front) Part(W.upShine, ShineMat, hip);
            var knee = Sc.Group(0, -(front ? F.lu : F.luB), 0, hip); b.knees[i] = knee; Part(front ? W.loF : W.loB, FurMat, knee); Part(front ? W.loShineF : W.loShineB, ShineMat, knee);
            if (t == 4 && front && (boss || side > 0)) Shackle(knee, F.lg - F.lu, side);
        }
        if (!boss) return;
        var ringC = t == 1 ? new Color(1, .3f, .1f, .3f) : t == 2 ? new Color(1, .2f, .6f, .3f) : t == 3 ? new Color(.8f, .05f, .05f, .34f) : new Color(.45f, 1, .15f, .3f);
        Sc.Mesh(Geo.Circle(F.bl * 1.7f, 36), M.Basic(ringC, true, true, true, null, false, false), g, false).At(0, .05f, 0).Rot(-1.5708f, 0, 0);
    }
    // the broken chain the last horror drags from its wrist
    void Shackle(Transform knee, float length, int side)
    {
        var steel = HM(0x8c9297); float foot = -length;
        Sc.Mesh(Geo.Torus(.085f, .022f, 8, 18), steel, knee).At(0, foot + .14f, .01f).Rot(1.5708f, 0, 0);
        Vector3 from = P3(side * .085f, foot + .13f, .01f), to = P3(side * .34f, foot + .025f, -.12f);
        for (int i = 0; i < 12; i++)
        {
            float k = i / 11f; var p = Vector3.Lerp(from, to, k); p.y = Mathf.Max(foot + .025f, Mathf.Lerp(from.y, to.y, k * 1.7f)); if (i > 7) { p.z -= (i - 7) * .045f; p.x -= side * (i - 7) * .012f; }
            Sc.Mesh(Geo.Torus(.032f, .009f, 6, 12), steel, knee).At(p.x, p.y, p.z).Rot(i % 2 == 0 ? 1.5708f : .2f, i * .2f, side * .6f);
        }
    }
}

// A little sculpting kit: soft blobs melted into one smooth skin, plus spikes, tubes, fur and scales stuck onto it.
public class Sculpt
{
    struct Blob { public Vector3 a, b, r; public float ra, rb; public bool cap, cut; }
    readonly List<Blob> blobs = new List<Blob>();
    public void Ell(float x, float y, float z, float rx, float ry, float rz) { blobs.Add(new Blob { a = new Vector3(x, y, z), r = new Vector3(rx, ry, rz) }); }
    public void Cap(Vector3 a, Vector3 b, float ra, float rb) { blobs.Add(new Blob { a = a, b = b, ra = ra, rb = rb, cap = true }); }
    public void Cut(float x, float y, float z, float r) { blobs.Add(new Blob { a = new Vector3(x, y, z), r = new Vector3(r, r, r), cut = true }); }

    public float soft = .045f;
    float Dist(Vector3 p)
    {
        float d = 10;
        foreach (var o in blobs)
        {
            float e;
            if (o.cap) { var ab = o.b - o.a; float t = Mathf.Clamp01(Vector3.Dot(p - o.a, ab) / ab.sqrMagnitude); e = (p - o.a - ab * t).magnitude - Mathf.Lerp(o.ra, o.rb, t); }
            else { var q = p - o.a; var k = new Vector3(q.x / o.r.x, q.y / o.r.y, q.z / o.r.z); float k0 = k.magnitude, k1 = new Vector3(k.x / o.r.x, k.y / o.r.y, k.z / o.r.z).magnitude; e = k1 > 1e-6f ? k0 * (k0 - 1) / k1 : -Mathf.Min(o.r.x, Mathf.Min(o.r.y, o.r.z)); }
            if (o.cut) d = Mathf.Max(d, -e);
            else { float h = Mathf.Clamp01(.5f + .5f * (d - e) / soft); d = Mathf.Lerp(d, e, h) - soft * h * (1 - h); }
        }
        return d;
    }
    Vector3 Grad(Vector3 p)
    {
        const float E = .004f;
        return new Vector3(Dist(p + new Vector3(E, 0, 0)) - Dist(p - new Vector3(E, 0, 0)), Dist(p + new Vector3(0, E, 0)) - Dist(p - new Vector3(0, E, 0)), Dist(p + new Vector3(0, 0, E)) - Dist(p - new Vector3(0, 0, E))).normalized;
    }

    // surface nets: one point in every grid cell the surface passes through, joined across every crossed grid edge
    public Geo Skin(float cell, System.Func<Vector3, Vector3, Color> paint)
    {
        Vector3 lo = new Vector3(9, 9, 9), hi = new Vector3(-9, -9, -9);
        foreach (var o in blobs)
        {
            if (o.cut) continue;
            var ex = o.cap ? new Vector3(1, 1, 1) * Mathf.Max(o.ra, o.rb) : o.r;
            lo = Vector3.Min(lo, o.a - ex); hi = Vector3.Max(hi, o.a + ex);
            if (o.cap) { lo = Vector3.Min(lo, o.b - ex); hi = Vector3.Max(hi, o.b + ex); }
        }
        lo -= new Vector3(1, 1, 1) * cell * 2.5f; hi += new Vector3(1, 1, 1) * cell * 2.5f;
        int nx = Mathf.CeilToInt((hi.x - lo.x) / cell) + 1, ny = Mathf.CeilToInt((hi.y - lo.y) / cell) + 1, nz = Mathf.CeilToInt((hi.z - lo.z) / cell) + 1;
        var val = new float[nx, ny, nz]; var id = new int[nx, ny, nz];
        // only the blocks near the surface are worked out point by point: far from it every point is simply inside or outside
        const int B = 4; float near = cell * B * 1.8f;
        for (int bi = 0; bi < nx; bi += B) for (int bj = 0; bj < ny; bj += B) for (int bk = 0; bk < nz; bk += B)
        {
            float mid = Dist(lo + new Vector3(bi + 1.5f, bj + 1.5f, bk + 1.5f) * cell); bool far = Mathf.Abs(mid) > near;
            for (int i = bi; i < Mathf.Min(nx, bi + B); i++) for (int j = bj; j < Mathf.Min(ny, bj + B); j++) for (int k = bk; k < Mathf.Min(nz, bk + B); k++)
                val[i, j, k] = far ? mid : Dist(lo + new Vector3(i, j, k) * cell);
        }
        var g = new Geo { idx = new List<int>(), col = new List<Color>() };
        for (int i = 0; i < nx - 1; i++) for (int j = 0; j < ny - 1; j++) for (int k = 0; k < nz - 1; k++)
        {
            var sum = new Vector3(); int n = 0;
            for (int e = 0; e < 12; e++)
            {
                int axis = e / 4, u = e & 1, v = (e >> 1) & 1;
                int ax = axis == 0 ? 0 : u, ay = axis == 1 ? 0 : axis == 0 ? u : v, az = axis == 2 ? 0 : v;
                int bx = axis == 0 ? 1 : ax, by = axis == 1 ? 1 : ay, bz = axis == 2 ? 1 : az;
                float a = val[i + ax, j + ay, k + az], b = val[i + bx, j + by, k + bz];
                if ((a < 0) == (b < 0)) continue;
                float t = a / (a - b); sum += new Vector3(ax + (bx - ax) * t, ay + (by - ay) * t, az + (bz - az) * t); n++;
            }
            if (n == 0) continue;
            var p = lo + (new Vector3(i, j, k) + sum * (1f / n)) * cell; var nn = Grad(p);
            id[i, j, k] = Add(g, p, nn, paint(p, nn)) + 1;
        }
        for (int i = 1; i < nx - 1; i++) for (int j = 1; j < ny - 1; j++) for (int k = 1; k < nz - 1; k++)
        {
            bool inside = val[i, j, k] < 0;
            if (inside != val[i + 1, j, k] < 0) Quad(g, id[i, j - 1, k - 1], id[i, j, k - 1], id[i, j, k], id[i, j - 1, k]);
            if (inside != val[i, j + 1, k] < 0) Quad(g, id[i - 1, j, k - 1], id[i, j, k - 1], id[i, j, k], id[i - 1, j, k]);
            if (inside != val[i, j, k + 1] < 0) Quad(g, id[i - 1, j - 1, k], id[i, j - 1, k], id[i, j, k], id[i - 1, j, k]);
        }
        return g;
    }
    static void Quad(Geo g, int a, int b, int c, int d) { if (a == 0 || b == 0 || c == 0 || d == 0) return; Tri(g, a - 1, b - 1, c - 1); Tri(g, a - 1, c - 1, d - 1); }
    // wind every triangle to face the way its normals point
    static void Tri(Geo g, int a, int b, int c)
    {
        var f = Vector3.Cross(g.pos[b] - g.pos[a], g.pos[c] - g.pos[a]);
        if (Vector3.Dot(f, g.nrm[a] + g.nrm[b] + g.nrm[c]) < 0) { int t = b; b = c; c = t; }
        g.idx.Add(a); g.idx.Add(b); g.idx.Add(c);
    }
    static int Add(Geo g, Vector3 p, Vector3 n, Color c)
    {
        if (g.col == null) g.col = new List<Color>();
        g.pos.Add(p); g.nrm.Add(n); g.uv.Add(Vector2.zero); g.col.Add(c.linear); return g.pos.Count - 1; // vertex colours are used as they are, so hand them over in linear
    }

    // a tapering round stick from a to b; r1 = 0 gives a sharp point
    public void Tube(Geo g, Vector3 a, Vector3 b, float r0, float r1, Color c, int sides = 6)
    {
        var d = (b - a).normalized; var u = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(d, u);
        int s = g.pos.Count;
        for (int i = 0; i < sides; i++)
        {
            float t = i * R.TAU / sides; var o = u * Mathf.Cos(t) + v * Mathf.Sin(t);
            Add(g, a + o * r0, o, c); Add(g, b + o * r1, o, c);
        }
        for (int i = 0; i < sides; i++) { int p = s + i * 2, q = s + (i + 1) % sides * 2; Tri(g, p, q, p + 1); Tri(g, q, q + 1, p + 1); }
    }
    public void Spike(Geo g, Vector3 a, Vector3 b, float r, Color c) { Tube(g, a, b, r, 0, c); }
    public void Ball(Geo g, Vector3 p, float r, Color c)
    {
        const int W = 12, H = 8; int s = g.pos.Count;
        for (int j = 0; j <= H; j++) for (int i = 0; i <= W; i++)
        {
            float a = j * Mathf.PI / H, b = i * R.TAU / W; var n = new Vector3(Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Cos(b));
            Add(g, p + n * r, n, c);
        }
        for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { int q = s + j * (W + 1) + i; Tri(g, q, q + W + 1, q + 1); Tri(g, q + 1, q + W + 1, q + W + 2); }
    }

    // points spread evenly over the skin
    static List<int> Spread(Geo skin, float gap, int seed, int verts)
    {
        var order = new List<int>(verts); for (int i = 0; i < verts; i++) order.Add(i);
        var rng = new System.Random(seed); for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = order[i]; order[i] = order[j]; order[j] = t; }
        var picked = new List<int>();
        foreach (var i in order)
        {
            bool ok = true; foreach (var k in picked) if ((skin.pos[i] - skin.pos[k]).sqrMagnitude < gap * gap) { ok = false; break; }
            if (ok) picked.Add(i);
        }
        return picked;
    }
    // tufts of fur lying along the body, each in the colour of the skin under it
    public void Fur(Geo skin, int count, float len, System.Func<Vector3, float> amount, Vector3 flow, float thick, int seed)
    {
        int verts = skin.pos.Count; var rng = new System.Random(seed);
        for (int k = 0; k < count; k++)
        {
            int i = rng.Next(verts); var p = skin.pos[i]; var n = skin.nrm[i]; float a = amount(p); if (a <= 0) continue;
            var f = flow - n * Vector3.Dot(flow, n); var dir = (f.normalized + n * .5f).normalized;
            float l = len * a * (.6f + .8f * (float)rng.NextDouble()); var col = skin.col[i].gamma * (.8f + .45f * (float)rng.NextDouble()); col.a = 1;
            Tube(skin, p - n * .006f, p + dir * l, thick * Mathf.Sqrt(a), 0, col, 3);
        }
    }
    // overlapping plates lying on the skin where the test says so
    public void Scales(Geo skin, Geo into, float size, System.Func<Vector3, bool> where, System.Func<Vector3, Color> colour, Vector3 flow)
    {
        int verts = skin.pos.Count;
        foreach (var i in Spread(skin, size * .62f, 41, verts))
        {
            var p = skin.pos[i]; if (!where(p)) continue; var n = skin.nrm[i];
            var f = (flow - n * Vector3.Dot(flow, n)).normalized; var side = Vector3.Cross(n, f);
            var col = colour(p); var lift = n * size * .1f; var head = p - f * size * .55f + lift; var tail = p + f * size * .7f + n * size * .42f; var mid = p + n * size * .36f;
            Vector3 l = p - side * size * .5f + lift, r = p + side * size * .5f + lift;
            Facet(into, head, l, mid, n, col * 1.1f); Facet(into, head, mid, r, n, col * .85f); Facet(into, l, tail, mid, n, col); Facet(into, mid, tail, r, n, col * .7f);
        }
    }
    static void Facet(Geo g, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color col)
    {
        var n = Vector3.Cross(b - a, c - a).normalized; if (Vector3.Dot(n, outward) < 0) n = n * -1; col.a = 1;
        int s = Add(g, a, n, col); Add(g, b, n, col); Add(g, c, n, col); Tri(g, s, s + 1, s + 2);
    }
    // the top of the skin above (x, ·, z), coming down from a height
    public Vector3 Top(float x, float z, float from) { var p = new Vector3(x, from, z); for (int i = 0; i < 200; i++) { float d = Dist(p); if (d < .003f) break; p.y -= Mathf.Max(.003f, d * .7f); if (p.y < 0) break; } return p; }

    public Vector3 Bottom(float x, float z, float from) { var p = new Vector3(x, from, z); for (int i = 0; i < 200; i++) { float d = Dist(p); if (d < .003f) return p; p.y += Mathf.Max(.003f, d * .7f); if (p.y > 2.4f) break; } return new Vector3(x, 9, z); }
    public Vector3 Side(int side, float y, float z) { var p = new Vector3(side * 1.2f, y, z); for (int i = 0; i < 200; i++) { float d = Dist(p); if (d < .003f) break; p.x -= side * Mathf.Max(.003f, d * .7f); if (p.x * side < 0) break; } return p; }

    public static float Noise(Vector3 p)
    {
        int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z); float fx = p.x - x, fy = p.y - y, fz = p.z - z;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
        System.Func<int, int, int, float> h = (a, b, c) => { unchecked { uint n = (uint)(a * 374761393 + b * 668265263 + c * 1274126177); n = (n ^ (n >> 13)) * 1274126177u; return (n & 1023) / 1023f; } };
        return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(h(x, y, z), h(x + 1, y, z), fx), Mathf.Lerp(h(x, y + 1, z), h(x + 1, y + 1, z), fx), fy),
                          Mathf.Lerp(Mathf.Lerp(h(x, y, z + 1), h(x + 1, y, z + 1), fx), Mathf.Lerp(h(x, y + 1, z + 1), h(x + 1, y + 1, z + 1), fx), fy), fz);
    }
}

static class CoatShift
{
    // the same coat, seen from a part that hangs at another place on the body
    public static System.Func<Vector3, Vector3, Color> At(this System.Func<Vector3, Vector3, Color> coat, Vector3 at) { return (p, n) => coat(p + at, n); }
}
