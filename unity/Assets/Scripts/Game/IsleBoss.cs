using System.Collections.Generic;
using UnityEngine;
using static Data;
using static R;

// The fifteen guardians of the Lost Isles. Five body plans (crab, turtle, totem, pirate and serpent), each island with its own colours and trimmings.
public partial class Game
{
    static readonly string[] BNAME_ISLE = { "Driftwood Crab", "Coral Crab King", "Palm Tiki", "Elder Turtle", "Captain Bones", "Dune Scarab", "Bamboo Tiki", "Monkey Idol", "Temple Guardian", "Jade Turtle", "Skull Captain", "Lava Crab", "Stone Serpent", "Golden Idol", "King of the Lost City" };
    static readonly Abil[] ABIL_ISLE = {
        Ab("Falling coconuts","Coconuts drop all around you",0x9a6a3a,strikes:3.2f), Ab("Coral spikes","Hitting the guardian hurts you back",0xff7a6a,thorns:8), Ab("Sea breeze","Gusts push you away",0xbfe8ff,knock:7),
        Ab("Thick shell","Sometimes the guardian is invulnerable",0x7a9a5a,shield:13), Ab("Cannon fire","Cannonballs crash down often",0x4a4a52,strikes:2.3f), Ab("Sandstorm","Blowing sand slows you down",0xe8c078,slow:1),
        Ab("Jungle fever","Hot damp air hurts you over time",0x8ac850,dust:3), Ab("Banana rain","The jungle throws everything at you",0xffe04a,strikes:2.6f,slow:1), Ab("Rising tide","The current pulls you in",0x4ac8e0,pull:4), Ab("Jade blessing","Heals itself and gets invulnerable",0x5ae0a0,regen:.01f,shield:15),
        Ab("Cursed crew","A curse saps you while cannonballs fall",0xb0ffd0,dust:2.5f,strikes:3.5f), Ab("Lava pools","Burning heat and fiery strikes",0xff5a1a,scorch:6,strikes:3.5f), Ab("Crushing coils","Drags you in and strikes back",0xb8a878,pull:3.5f,thorns:9), Ab("Blinding gold","Shockwaves and invulnerable phases",0xffd84a,shield:12,knock:8),
        Ab("Curse of the lost city","Poison, strikes, healing and shockwaves",0x40ffe0,dust:3,strikes:3.5f,regen:.008f,knock:9) };

    void BuildIsleBoss(Boss B, District D, Transform root)
    {
        BbGeos(); int ri = D.ri; float sc = 1 + ri * .025f; var g = Sc.Group(0, 0, 0, root); g.Sc1(sc); B.mat = wld.SandMat(B.di);
        var bone = Kit.Flat(0xefe4c8, .7f); var gold = Kit.Flat(0xffcf4a, .25f, .8f); var dark = Kit.Flat(0x2a2018);
        Transform Arm(float x, float y, float z) { var a = Sc.Group(x, y, z, g); B.arms.Add(a); return a; }
        void Eye(Transform p, float x, float y, float z, float r) { Sc.Ball(r * 1.5f, mawMat, x, y, z - r * .6f, p); B.eyes.Add(Sc.Ball(r, eyeMat, x, y, z, p)); }
        void Limb(Transform p, Material m, Vector3 a, Vector3 b, float r0, float r1) { BbLimb(p, m, a, b, r1, r0, 9); Sc.Ball(r1 * 1.05f, m, b.x, b.y, b.z, p); }
        void Teeth(Transform p, float y, float z, float w, int n, float len, bool up) { for (int i = 0; i < n; i++) BbPoint(p, bbThorn, bone, V((i / (float)(n - 1) * 2 - 1) * w, y, z), V(0, up ? 1 : -1, .1f), len, 1.1f); }

        if (ri == 0 || ri == 1 || ri == 5 || ri == 11) // crabs, and a scarab from the dunes
        {
            int c0 = ri == 0 ? 0xb06a3a : ri == 1 ? 0xf0604a : ri == 5 ? 0x2a7a8a : 0x4a3a3c; var sh = Kit.Flat(c0, .55f, ri == 5 ? .5f : 0); var lt = Kit.Flat(ri == 0 ? 0xe8b080 : ri == 1 ? 0xffb8a0 : ri == 5 ? 0xffc04a : 0xff6a1a, .6f, 0, ri == 11 ? 0xc83800 : 0);
            Sc.Ball(1, sh, 0, 1.7f, 0, g, 2.3f, .95f, 1.6f); Sc.Ball(1, lt, 0, 1.4f, .15f, g, 2, .6f, 1.5f);
            for (int i = 0; i < 9; i++) { float a = (i - 4) * .36f; Sc.Ball(.2f, lt, Mathf.Sin(a) * 1.9f, 2.25f - Mathf.Abs(i - 4) * .12f, -Mathf.Cos(a) * .7f, g, 1, .6f, 1); }
            foreach (var s in new[] { -1, 1 })
            {
                Limb(g, sh, V(s * .5f, 2.2f, 1.1f), V(s * .65f, 3.1f, 1.35f), .13f, .1f); Eye(g, s * .65f, 3.2f, 1.42f, .22f);
                for (int i = 0; i < 4; i++) { float z = .8f - i * .55f; Limb(g, sh, V(s * 1.7f, 1.5f, z), V(s * 2.9f, 2, z * 1.4f), .2f, .15f); Limb(g, sh, V(s * 2.9f, 2, z * 1.4f), V(s * 3.4f, .05f, z * 1.7f), .15f, .05f); }
                var a = Arm(s * 1.8f, 1.8f, 1); Limb(a, sh, V(0, 0, 0), V(s * .9f, -.2f, .7f), .28f, .24f); float big = s > 0 ? 1.35f : 1; // one claw is always the bigger one
                Sc.Ball(.65f, sh, s * 1, 0, 1.4f, a, .8f * big, .65f * big, 1.1f * big); foreach (var q in new[] { -1, 1 }) BbPoint(a, bbSpike, lt, V(s * 1 + q * .28f * big, .05f, 1.85f), V(-q * .28f, 0, 1), .8f * big, .75f * big);
            }
            Sc.Ball(.5f, mawMat, 0, 1.45f, 1.5f, g, 1.2f, .4f, .4f); Teeth(g, 1.62f, 1.68f, .45f, 5, .5f, false);
            if (ri == 0) for (int i = 0; i < 4; i++) Limb(g, wld.beam, V(-1 + i * .7f, 2.4f, -.3f), V(-1.3f + i * .85f, 3.5f + i % 2 * .4f, -.7f), .14f, .06f); // a crown of driftwood
            if (ri == 1) for (int i = 0; i < 11; i++) { float a = i * TAU / 11; Limb(g, i % 2 == 0 ? lt : Kit.Flat(0xffb04a), V(Mathf.Sin(a) * .9f, 2.4f, Mathf.Cos(a) * .6f), V(Mathf.Sin(a) * 1.2f, 3.4f, Mathf.Cos(a) * .85f), .12f, .07f); }
            if (ri == 5) { BbPoint(g, bbSpike, lt, V(0, 2, 1.4f), V(0, .8f, 1), 1.3f, 1); Sc.Box(.06f, .06f, 2.4f, lt, 0, 2.62f, -.2f, g).Rot(.1f, 0, 0); }
            if (ri == 11) for (int i = 0; i < 12; i++) { float a = i * 2.4f, q = .4f + i % 4 * .35f; BbPoint(g, bbShard, BbGlow(0xff5a14), V(Mathf.Sin(a) * q * 1.3f, 2.45f - q * .25f, Mathf.Cos(a) * q * .8f - .2f), V(Mathf.Sin(a) * .5f, 1, Mathf.Cos(a) * .4f), .55f, .4f); }
            B.r = 2.9f * sc; B.hy = 3.4f * sc;
        }
        else if (ri == 3 || ri == 9) // turtles
        {
            var sk = Kit.Flat(ri == 3 ? 0x7a9a5a : 0x4ac08a, .7f); var sh = Kit.Flat(ri == 3 ? 0x6a5236 : 0x1f7a52, .45f, ri == 9 ? .3f : 0); var pl = Kit.Flat(ri == 3 ? 0x9a7a4a : 0x6af0b0, .4f, 0, ri == 9 ? 0x0c4a2c : 0);
            Sc.Ball(1, sh, 0, 1.6f, -.3f, g, 2.2f, 1.6f, 2.3f); Sc.Ball(1, bone, 0, 1.1f, -.2f, g, 2.05f, .55f, 2.25f); var c = V(0, 1.6f, -.3f); var rad = V(2.2f, 1.6f, 2.3f);
            foreach (var (n, y) in new[] { (1, 1f), (6, .78f), (10, .4f) }) for (int i = 0; i < n; i++) { float a = i * TAU / n, h = Mathf.Sqrt(1 - y * y); var d = V(Mathf.Sin(a) * h, y, Mathf.Cos(a) * h); var p = BbSurf(c, rad, d); var o = Sc.Ball(.52f, pl, p.x, p.y, p.z, g, 1, .28f, 1); o.localRotation = Quaternion.FromToRotation(Vector3.up, V(d.x / rad.x, d.y / rad.y, d.z / rad.z).normalized); }
            Limb(g, sk, V(0, 1.4f, 1.5f), V(0, 2.1f, 2.6f), .5f, .42f); var hd = Sc.Group(0, 2.3f, 2.9f, g); Sc.Ball(.7f, sk, 0, 0, 0, hd, 1, .85f, 1.15f); BbPoint(hd, bbSpike, bone, V(0, -.1f, .6f), V(0, -.5f, 1), .35f, .9f); Sc.Box(.7f, .08f, .5f, mawMat, 0, -.25f, .5f, hd); foreach (var s in new[] { -1, 1 }) Eye(hd, s * .4f, .2f, .55f, .16f);
            foreach (var s in new[] { -1, 1 }) { var a = Arm(s * 1.7f, 1.3f, 1.1f); Limb(a, sk, V(0, 0, 0), V(s * .8f, -.5f, .6f), .4f, .34f); Sc.Ball(.6f, sk, s * 1.1f, -.9f, .9f, a, .8f, .35f, 1.3f); for (int i = -1; i <= 1; i++) BbPoint(a, bbThorn, bone, V(s * 1.1f + i * .25f, -.95f, 1.5f), V(0, -.2f, 1), .7f, 1.4f); Limb(g, sk, V(s * 1.4f, 1.1f, -1.6f), V(s * 2, .3f, -2.2f), .42f, .36f); }
            if (ri == 3) for (int i = 0; i < 7; i++) { var p = BbSurf(c, rad, V(Mathf.Sin(i * .9f) * .5f, .86f, Mathf.Cos(i * .9f) * .5f)); Sc.Mesh(World.Blade(Vector3.zero, V(Mathf.Sin(i), 1.4f, Mathf.Cos(i)), .8f, .2f), Kit.Flat(0x4a9a3a), g).At(p.x, p.y, p.z); } // old enough to grow grass
            else for (int i = 0; i < 9; i++) { float a = i * TAU / 9; var p = BbSurf(c, rad, V(Mathf.Sin(a) * .55f, .83f, Mathf.Cos(a) * .55f)); BbPoint(g, bbShard, BbGlow(0x4affa0, .8f), p, p - c, .8f, .45f); }
            B.r = 2.7f * sc; B.hy = 3.6f * sc;
        }
        else if (ri == 4 || ri == 10) // pirates that never left
        {
            var coat = Kit.Flat(ri == 4 ? 0x8a2a2a : 0x1f3a4a); var hat = Kit.Flat(0x1c1a20); var trim = gold; if (ri == 10) bone = Kit.Flat(0xc8f0d8, .6f, 0, 0x1a4030);
            foreach (var s in new[] { -1, 1 }) { if (s < 0) { Limb(g, bone, V(-.45f, 1.9f, 0), V(-.6f, 1, .15f), .16f, .14f); Limb(g, bone, V(-.6f, 1, .15f), V(-.6f, .2f, 0), .14f, .12f); Sc.Box(.5f, .3f, .9f, hat, -.6f, .15f, .15f, g); } else { Limb(g, bone, V(.45f, 1.9f, 0), V(.6f, 1.1f, .1f), .16f, .14f); Sc.Cyl(.16f, .09f, 1.1f, wld.beam, .6f, .55f, .05f, g, 9); } }
            Sc.Box(1.5f, .3f, .8f, hat, 0, 1.95f, 0, g); Sc.Box(.4f, .34f, .1f, trim, 0, 1.95f, .42f, g); Limb(g, bone, V(0, 1.9f, 0), V(0, 3.5f, 0), .18f, .16f);
            for (int i = 0; i < 4; i++) foreach (var s in new[] { -1, 1 }) { float y = 2.4f + i * .28f, w = .72f + i * .06f; Limb(g, bone, V(0, y, -.1f), V(s * w, y - .05f, .15f), .08f, .08f); Limb(g, bone, V(s * w, y - .05f, .15f), V(s * .12f, y - .15f, .5f), .08f, .06f); }
            foreach (var s in new[] { -1, 1 }) { Sc.Box(.55f, 2.2f, .5f, coat, s * .95f, 2.5f, -.25f, g).Rot(0, 0, s * .1f); Sc.Box(.62f, .16f, .85f, trim, s * 1.05f, 3.6f, -.05f, g); Sc.Box(.5f, 1.2f, .2f, coat, s * .6f, 1.4f, -.45f, g).Rot(.15f, 0, s * .1f); } Sc.Box(1.9f, 2.3f, .2f, coat, 0, 2.5f, -.5f, g);
            var hd = Sc.Group(0, 4.15f, .1f, g); Sc.Ball(.62f, bone, 0, .1f, 0, hd, 1, 1, 1.05f); Sc.Box(.7f, .4f, .6f, bone, 0, -.45f, .15f, hd); Sc.Box(.72f, .06f, .62f, mawMat, 0, -.36f, .16f, hd); for (int i = -2; i <= 2; i++) Sc.Box(.03f, .28f, .02f, mawMat, i * .13f, -.38f, .47f, hd); BbPoint(hd, bbThorn, mawMat, V(0, -.12f, .62f), V(0, 1, 0), .5f, 1.5f);
            foreach (var s in new[] { -1, 1 }) Eye(hd, s * .25f, .1f, .55f, .13f); Sc.Cyl(1.05f, 1.05f, .1f, hat, 0, .5f, 0, hd, 20); Sc.Ball(.62f, hat, 0, .55f, 0, hd, 1, .9f, 1); for (int i = 0; i < 3; i++) { float a = i * TAU / 3 + Mathf.PI / 3; Sc.Box(1.5f, .5f, .08f, hat, Mathf.Sin(a) * .75f, .72f, Mathf.Cos(a) * .75f, hd).Rot(0, a, 0); } Sc.Ball(.16f, bone, 0, .78f, .84f, hd, 1, 1, .4f);
            var l = Arm(-1.15f, 3.4f, .1f); Limb(l, coat, V(0, 0, 0), V(-.35f, -1, .35f), .26f, .2f); Limb(l, bone, V(-.35f, -1, .35f), V(-.3f, -1.6f, 1), .13f, .11f); var hk = Sc.Mesh(Geo.Torus(.28f, .07f, 8, 18, 4.2f), Kit.Flat(0xc8d0d8, .25f, .9f), l); hk.At(-.3f, -1.75f, 1.35f); hk.Rot(0, Mathf.PI / 2, 0);
            var r = Arm(1.15f, 3.4f, .1f); Limb(r, coat, V(0, 0, 0), V(.35f, -1, .35f), .26f, .2f); Limb(r, bone, V(.35f, -1, .35f), V(.3f, -1.6f, 1), .13f, .11f); Sc.Box(.5f, .1f, .2f, trim, .3f, -1.6f, 1.15f, r); Sc.Box(.07f, .3f, 1.3f, Kit.Flat(0xd8e0e8, .2f, .9f), .3f, -1.5f, 1.85f, r); BbPoint(r, bbSpike, Kit.Flat(0xd8e0e8, .2f, .9f), V(.3f, -1.5f, 2.45f), V(0, .25f, 1), .4f, .4f);
            if (ri == 10) for (int i = 0; i < 6; i++) { float a = i * TAU / 6; BbPoint(g, bbShard, BbGlow(0x5affc0, 1), V(Mathf.Sin(a) * 1.7f, 1 + i % 3 * .8f, Mathf.Cos(a) * 1.7f), Vector3.up, .4f, .25f); } // ghost lights
            B.r = 1.9f * sc; B.hy = 5 * sc;
        }
        else if (ri == 12) // the serpent
        {
            var sk = Kit.Flat(0xa89a7a, .8f); var be = Kit.Flat(0x5a7a5a, .7f); float px = 0, py = 0, pz = 0;
            for (int i = 0; i < 40; i++) { float u = i / 39f, a = u * TAU * 2.6f, r = Mathf.Lerp(2.1f, .7f, u), y = .55f + u * 2.1f, x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r; if (i > 0) BbLimb(g, i % 4 == 0 ? be : sk, V(px, py, pz), V(x, y, z), .5f, .52f, 9); px = x; py = y; pz = z; if (i % 3 == 0) BbPoint(g, bbThorn, be, V(x, y + .4f, z), V(x * .3f, 1, z * .3f), .8f, 2); }
            Limb(g, sk, V(px, py, pz), V(0, 4, -.3f), .52f, .46f); Limb(g, sk, V(0, 4, -.3f), V(0, 4.7f, .6f), .46f, .42f); var hd = Sc.Group(0, 4.8f, 1, g); Sc.Ball(.7f, sk, 0, .1f, 0, hd, 1.05f, .7f, 1.4f); Sc.Ball(.55f, be, 0, -.35f, .15f, hd, 1.05f, .35f, 1.4f); Sc.Box(1, .16f, 1.2f, mawMat, 0, -.18f, .3f, hd);
            foreach (var s in new[] { -1, 1 }) { Eye(hd, s * .5f, .32f, .5f, .16f); BbPoint(hd, bbSpike, bone, V(s * .35f, -.1f, .85f), V(0, -1, .1f), .45f, .3f); BbPoint(hd, bbSpike, gold, V(s * .4f, .45f, -.4f), V(s * .5f, .7f, -1), .7f, .5f); var a = Arm(s * .5f, 4, 0); for (int i = 0; i < 5; i++) BbPoint(a, bbSpike, i % 2 == 0 ? be : gold, V(0, i * .22f - .5f, 0), V(s, .5f - i * .1f, -.15f), 1.05f - Mathf.Abs(i - 2) * .15f, .55f); } // the frill opens when it strikes
            foreach (var s in new[] { -1, 1 }) Limb(hd, Kit.Flat(0xd0304a), V(0, -.2f, 1.1f), V(s * .15f, -.25f, 1.9f), .04f, .02f);
            B.r = 2.7f * sc; B.hy = 5.4f * sc;
        }
        else // totems and idols of wood, bamboo, stone and gold
        {
            var m = Kit.Flat(ri == 2 ? 0x9a6a3a : ri == 6 ? 0x9ab84a : ri == 7 ? 0xa89a78 : ri == 8 ? 0x8a9a94 : ri == 13 ? 0xffc93c : 0xe0b84a, ri >= 13 ? .28f : .85f, ri >= 13 ? .7f : 0); var m2 = Kit.Flat(ri == 2 ? 0xe05a3a : ri == 6 ? 0x5a7a2a : ri == 7 ? 0x6a8a4a : ri == 8 ? 0x4ac0c0 : ri == 13 ? 0xc02040 : 0x2ac0b0, .6f); var glowC = ri == 8 ? 0x4affff : ri == 14 ? 0x40ffe0 : ri == 13 ? 0xff4060 : 0xffb040;
            foreach (var s in new[] { -1, 1 }) { Sc.Box(.95f, 1.1f, 1.2f, m, s * .75f, .55f, 0, g); Sc.Box(1.05f, .3f, 1.5f, m2, s * .75f, .15f, .1f, g); }
            Sc.Box(2.5f, 1.5f, 1.7f, m, 0, 1.8f, 0, g); Sc.Box(2.7f, .25f, 1.9f, m2, 0, 1.15f, 0, g); Sc.Cyl(.42f, .42f, .16f, BbGlow(glowC, 1), 0, 1.9f, .87f, g, 18).Rot(Mathf.PI / 2, 0, 0); for (int i = 0; i < 8; i++) { float a = i * TAU / 8; Sc.Box(.16f, .3f, .1f, m2, Mathf.Sin(a) * .62f, 1.9f + Mathf.Cos(a) * .62f, .88f, g).Rot(0, 0, -a); }
            var hd = Sc.Group(0, 3.5f, 0, g); Sc.Box(2.9f, 2.1f, 2, m, 0, 0, 0, hd); Sc.Box(3.1f, .4f, 2.2f, m, 0, .62f, .08f, hd); Sc.Box(.5f, .9f, .5f, m, 0, .05f, 1.15f, hd); Sc.Box(2, .65f, .2f, mawMat, 0, -.62f, .98f, hd);
            for (int i = 0; i < 6; i++) { Sc.Box(.24f, .24f, .15f, bone, -.75f + i * .3f, -.42f, 1.05f, hd); Sc.Box(.24f, .24f, .15f, bone, -.75f + i * .3f, -.84f, 1.05f, hd); } foreach (var s in new[] { -1, 1 }) { Eye(hd, s * .75f, .2f, 1.05f, .27f); Sc.Box(.8f, .16f, .2f, m2, s * .8f, .62f, 1.15f, hd).Rot(0, 0, s * .25f); Sc.Box(.35f, 1, .8f, m2, s * 1.6f, -.1f, 0, hd); }
            foreach (var s in new[] { -1, 1 }) { var a = Arm(s * 1.55f, 2.4f, .1f); Limb(a, m, V(0, 0, 0), V(s * .7f, -.6f, .5f), .36f, .32f); Limb(a, m, V(s * .7f, -.6f, .5f), V(s * .6f, -1.1f, 1.2f), .32f, .36f); Sc.Box(.9f, .8f, .9f, m, s * .6f, -1.2f, 1.4f, a); Sc.Box(1, .2f, 1, m2, s * .6f, -.85f, 1.35f, a); }
            if (ri == 2 || ri == 6) for (int i = 0; i < 14; i++) { float a = i * TAU / 14; Sc.Mesh(World.Blade(Vector3.zero, V(Mathf.Sin(a), .9f + i % 2 * .5f, Mathf.Cos(a)), 2, .5f), Kit.Flat(i % 3 == 0 && ri == 2 ? 0xe0b040 : 0x4a9a3a), hd).At(0, .9f, 0); } // a crown of palm leaves
            if (ri == 7) { foreach (var s in new[] { -1, 1 }) Sc.Ball(.65f, m, s * 1.75f, .35f, 0, hd, .5f, 1, 1); Sc.Ball(.9f, m2, 0, 1.05f, 0, hd, 1.3f, .35f, 1); Limb(g, m, V(0, 1.4f, -.9f), V(.9f, 1.8f, -1.8f), .2f, .16f); Limb(g, m, V(.9f, 1.8f, -1.8f), V(1, 3, -1.9f), .16f, .1f); } // big ears and a tail
            if (ri == 8) for (int i = 0; i < 8; i++) { float a = i * TAU / 8; Sc.Ball(.3f, m2, Mathf.Sin(a) * 1.3f, 1.05f, Mathf.Cos(a) * .9f, hd, 1, .7f, 1); Limb(hd, Kit.Flat(0x3a8a5a), V(Mathf.Sin(a) * 1.3f, 1, Mathf.Cos(a) * .9f), V(Mathf.Sin(a) * 1.65f, -.4f, Mathf.Cos(a) * 1.2f), .08f, .04f); } // kelp and shells from the deep
            if (ri >= 13) { Sc.Cyl(1.3f, 1.1f, .5f, gold, 0, 1.2f, 0, hd, 20); for (int i = 0; i < 10; i++) { float a = i * TAU / 10; BbPoint(hd, bbSpike, gold, V(Mathf.Sin(a) * 1.2f, 1.4f, Mathf.Cos(a) * 1.2f), V(Mathf.Sin(a) * .2f, 1, Mathf.Cos(a) * .2f), .55f + i % 2 * .35f, .55f); Sc.Ball(.13f, BbGlow(glowC, .9f), Mathf.Sin(a) * 1.28f, 1.2f, Mathf.Cos(a) * 1.28f, hd); } }
            if (ri == 14) { for (int i = 0; i < 9; i++) { float a = (i - 4) * .33f; BbPoint(g, bbSpike, i % 2 == 0 ? gold : m2, V(Mathf.Sin(a) * 1.6f, 3 + Mathf.Cos(a) * 1.4f, -1.1f), V(Mathf.Sin(a), Mathf.Cos(a), -.1f), 1.3f, .8f); } } // a fan of gold behind the king
            B.r = 2.3f * sc; B.hy = (ri == 14 ? 6.4f : ri == 13 ? 5.8f : 5.2f) * sc;
        }
    }
}
