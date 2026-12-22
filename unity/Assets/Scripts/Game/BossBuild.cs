using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// Boss bodies, one of a kind per district. Every guardian is made of its district's own tree or rock,
// and the further the district the more it mutates: bigger, more parts, branches, leaves, toxic growths
// (trees) or gems, spikes, cracks and extra heads (rocks). Five body plans are mixed with the
// mutation level, so no two of the 30 bosses look the same. Stats and abilities are not touched here.
public partial class Game
{
    static readonly Dictionary<int, Material> bbMats = new Dictionary<int, Material>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetBossBuildCache() { bbMats.Clear(); } // a second Play without a domain reload must not reuse destroyed materials (they draw pink)
    static Geo bbShard, bbThorn, bbSpike;
    static readonly float[] BB_MID = { 5.6f, 5.3f, 6f };

    // toxic glow of the tree bosses, from none (first districts) through green and teal to violet and pink
    static readonly int[] TOX = { 0, 0, 0x7aff4a, 0x88ff40, 0xa0ff30, 0xc0ff30, 0xe0e030, 0xa0ff80, 0x40ffa0, 0x30ffd0, 0x40c8ff, 0x8060ff, 0xb040ff, 0xe040ff, 0xff40d0 };
    // gem colour of the rock bosses per rock district (0 = plain stone, no gems)
    static readonly int[] GEMC = { 0, 0xffb060, 0xff7a20, 0xffa0b8, 0xc84a2a, 0x30d0a0, 0xf0f8ff, 0x4fe0ff, 0xa060ff, 0xff3a28, 0x4a80ff, 0xf0e040, 0xaad8ff, 0xff2050, 0xffe040 };
    static readonly int[] GEMC2 = { 0, 0xffe0a0, 0xffd060, 0xff5080, 0xff9060, 0x80ffd0, 0xa0d8ff, 0xb0f8ff, 0xff80ff, 0xffb040, 0xa0c0ff, 0xffa030, 0xffffff, 0xff90a0, 0xffffff };

    static Material BbGlow(int col, float k = 1.6f)
    {
        int key = col * 31 + (int)(k * 10); Material m;
        if (!bbMats.TryGetValue(key, out m) || m == null) { m = M.Std(col, rough: .15f, metal: .2f, emissive: col, emissiveIntensity: k); bbMats[key] = m; }
        return m;
    }
    static void BbGeos()
    {
        if (bbShard != null) return;
        bbShard = Geo.Icosahedron(.5f).Scale(.6f, 1.5f, .6f);
        bbThorn = Geo.Cone(.07f, .5f, 5).Translate(0, .25f, 0); bbSpike = Geo.Cone(.35f, 1.6f, 6).Translate(0, .8f, 0);
    }
    static Transform BbLimb(Transform p, Material mat, Vector3 a, Vector3 b, float rTop, float rBot, int seg = 7)
    {
        var d = b - a; float len = Mathf.Max(.01f, d.magnitude);
        var t = Sc.Cyl(rTop, rBot, len, mat, (a.x + b.x) / 2, (a.y + b.y) / 2, (a.z + b.z) / 2, p, seg);
        t.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized); return t;
    }
    Transform BbLeaf(Transform p, int k, Material leaf, Vector3 pos, float sc, int v)
    {
        var gr = Sc.Group(pos.x, pos.y, pos.z, p); gr.Sc1(sc); gr.RotY(v * 1.7f);
        var m = Sc.Mesh(wld.foliageGeo[k][v & 1], leaf, gr, false); m.At(0, -BB_MID[k], 0); return gr;
    }
    static Transform BbPoint(Transform p, Geo geo, Material mat, Vector3 pos, Vector3 dir, float len, float w)
    {
        var t = Sc.Mesh(geo, mat, p, false); t.At(pos.x, pos.y, pos.z); t.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized); t.Sc3(w, len, w); return t;
    }
    static Vector3 BbDir(System.Random rg, float minY, float maxY, float zMin = -1, float zMax = 1)
    {
        for (int i = 0; i < 30; i++)
        {
            var d = new Vector3((float)rg.NextDouble() * 2 - 1, (float)rg.NextDouble() * 2 - 1, (float)rg.NextDouble() * 2 - 1);
            if (d.sqrMagnitude < .05f || d.sqrMagnitude > 1) continue; d.Normalize();
            if (d.y >= minY && d.y <= maxY && d.z >= zMin && d.z <= zMax) return d;
        }
        return new Vector3(0, 1, 0);
    }
    static Vector3 BbSurf(Vector3 c, Vector3 rad, Vector3 d) { return c + new Vector3(d.x * rad.x, d.y * rad.y, d.z * rad.z); }

    // ---------- tree guardians
    // face and eyes, built once per head; the eye balls go to B.eyes so they flash and grow when enraged
    void BbTreeHead(Boss B, Transform parent, Vector3 pos, float sc, Material bark, bool plain)
    {
        var hd = Sc.Group(pos.x, pos.y, pos.z, parent); hd.Sc1(sc);
        Sc.Ball(.64f, bark, 0, 0, 0, hd, 1, 1.15f, .92f);
        foreach (var x in new[] { -1f, 1f })
        {
            Sc.Ball(.18f, mawMat, x * .26f, .2f, .5f, hd, 1.1f, 1, .5f); B.eyes.Add(Sc.Ball(.1f, eyeMat, x * .26f, .2f, .56f, hd));
            Sc.Box(.42f, .1f, .12f, bark, x * .27f, .42f, .52f, hd).Rot(0, 0, -x * .35f);
        }
        var nose = Sc.Mesh(Geo.Cone(.1f, .34f, 6), bark, hd); nose.At(0, .02f, .68f); nose.Rot(Mathf.PI / 2, 0, 0);
        if (plain) return;
        Sc.Box(.5f, .1f, .08f, mawMat, 0, -.3f, .56f, hd); for (int i = -2; i <= 2; i++) Sc.Box(.05f, .09f, .05f, wld.plaster, i * .095f, -.25f, .6f, hd);
    }

    void BuildTreeBoss(Boss B, District D, Transform g)
    {
        BbGeos(); int ri = D.ri, k = D.k; float m = ri / 14f; var rg = new System.Random(4000 + ri * 131 + k * 17);
        float F(float a, float b) { return a + (float)rg.NextDouble() * (b - a); }
        var bark = wld.barkMats[k]; var leaf = wld.LeafFor(D); int tc = TOX[ri]; var tox = tc != 0 ? BbGlow(tc, 1.7f) : null;
        // body plans: width, height, arm length, arm thickness, head size, leg height, head forward lean
        float[][] plan = { new[] { 1.25f, 1f, 2.4f, .3f, .7f, 1f, 0f }, new[] { .9f, 1.5f, 2.9f, .24f, .6f, 1.4f, 0f }, new[] { 1.2f, .95f, 3.4f, .34f, .75f, .8f, .5f }, new[] { 1.45f, 1.1f, 2.2f, .36f, .65f, .9f, 0f }, new[] { 1f, 1.25f, 2.7f, .28f, .8f, 1.2f, .1f } };
        var P = plan[ri % 5]; float W = P[0] * F(.93f, 1.07f), H = P[1] * F(.93f, 1.07f), armL = P[2] * F(.93f, 1.07f) * (1 + m * .25f), armT = P[3] * (1 + m * .2f), hs = P[4] * 1.4f * (1 + m * .12f), legH = P[5], fwd = P[6];
        float u = 1.9f * D.size * Mathf.Lerp(.92f, 1.22f, m); var body = Sc.Group(0, 0, 0, g); body.Sc1(u);
        float y0 = legH + 1.2f * H, yt = y0 + 1.15f * H, shY = y0 + .85f * H, shX = 1.2f * W + .1f; var tRad = new Vector3(1.3f * W, 1.15f * H, 1.05f);

        // legs (four from district 7 on) with claws, roots creeping out from district 8
        foreach (var sx in new[] { -1f, 1f })
        {
            float hx = sx * .62f * W; BbLimb(body, bark, V(hx, legH + .4f, 0), V(hx * 1.2f, .15f, .1f), .4f, .3f, 9);
            Sc.Ball(.42f, bark, hx * 1.2f, .18f, .3f, body, 1, .5f, 1.3f);
            for (int c = -1; c <= 1; c++) BbPoint(body, bbThorn, wld.plaster, V(hx * 1.2f + c * .17f, .15f, .8f), V(0, .15f, 1), .4f, 1);
            if (ri >= 6) { BbLimb(body, bark, V(hx * .8f, legH + .5f, -.4f), V(hx * 1.5f, .12f, -1.1f), .32f, .24f, 8); Sc.Ball(.32f, bark, hx * 1.5f, .15f, -1.1f, body, 1, .5f, 1.2f); }
        }
        for (int i = 0; i < Mathf.Max(0, ri - 5); i++) { float a = i / (float)Mathf.Max(1, ri - 5) * TAU + F(0, .5f), l = F(2.4f, 3.6f); BbLimb(body, bark, V(Mathf.Cos(a) * .8f, .35f, Mathf.Sin(a) * .8f), V(Mathf.Cos(a) * l, .05f, Mathf.Sin(a) * l), .3f, .04f, 6); }

        // torso, with a glowing toxic core once the district is poisoned
        var tor = Sc.Mesh(Geo.Icosahedron(1).Scale(tRad.x, tRad.y, tRad.z), bark, body); tor.At(0, y0, 0); tor.RotY(F(0, 1));
        if (tox != null) Sc.Ball(.2f + .16f * m, tox, 0, y0 - .1f * H, 1.0f, body, 1, 1, .55f); else Sc.Ball(.3f, mawMat, .3f * W, y0 - .2f, .95f, body, 1, 1.4f, .4f);
        // shoulders, head
        foreach (var sx in new[] { -1f, 1f }) Sc.Ball(.55f + .1f * W, bark, sx * shX * .9f, shY + .1f, 0, body, 1, .8f, 1);
        float hy = yt + .35f * hs; var headPos = V(0, hy, .25f + fwd);
        BbTreeHead(B, body, headPos, hs, bark, false);
        if (ri >= 11) B.eyes.Add(Sc.Ball(.08f * hs, BbGlow(tc, 2.4f), 0, hy + .55f * hs, .25f + fwd + .5f * hs, body));
        if (ri >= 12) BbTreeHead(B, body, V(-shX * .8f, shY + .9f, .1f), hs * .55f, bark, true);

        // arms with fists, claws and thorns
        foreach (var sx in new[] { -1f, 1f })
        {
            var pv = Sc.Group(sx * shX, shY, .05f, body); B.arms.Add(pv);
            Sc.Cyl(armT * .85f, armT, armL, bark, 0, -armL / 2, 0, pv, 9); Sc.Ball(armT * 1.6f, bark, 0, -armL - .05f, .15f, pv, 1, .9f, 1.1f);
            for (int c = -1; c <= 1; c++) BbPoint(pv, bbThorn, wld.plaster, V(c * .16f, -armL - .05f, .2f), V(0, -1, .2f), .9f, 1);
            if (ri >= 4) for (int i = 0; i < ri / 2; i++) BbPoint(pv, bbThorn, tox != null && i % 2 == 0 ? tox : bark, V(sx * armT * .9f, -F(.3f, armL - .3f), F(-.1f, .1f)), V(sx * 1.2f, 1, 0), F(.7f, 1.2f), 1);
            if (ri >= 6) BbPoint(pv, bbShard, tox, V(sx * .1f, -armL * .45f, -armT), V(0, .4f, -1), F(.9f, 1.5f), 1);
        }
        // small extra arms from district 10 on
        if (ri >= 9) foreach (var sx in new[] { -1f, 1f })
            {
                var a0 = V(sx * 1.0f * W, y0 - .5f * H, .6f); BbLimb(body, bark, a0, a0 + V(sx * 1.1f, -.9f, .9f), .2f, .15f, 7); Sc.Ball(.28f, bark, a0.x + sx * 1.1f, a0.y - .9f, a0.z + .9f, body);
            }

        // antlers and branches, with leaves on the tips; the bigger the mutation the more of both
        int nb = 2 + ri / 2 + (ri % 5 == 4 ? 2 : 0), leaves = 1 + ri;
        for (int i = 0; i < nb; i++)
        {
            float side = i % 2 == 0 ? -1 : 1, spread = F(.3f, 1.1f) + i * .06f, len = F(1.1f, 2.1f) * (1 + m * .8f);
            var a0 = V(side * .25f * hs, hy + .55f * hs, headPos.z - .1f); var a1 = a0 + V(side * spread * len * .6f, len * F(.7f, 1f), F(-.5f, .3f) * len);
            BbLimb(body, bark, a0, a1, .035f + .01f * ri * .3f, .09f);
            var tw = Vector3.Lerp(a0, a1, F(.45f, .7f)); var tt = tw + V(side * len * .4f, len * .35f, F(-.2f, .2f)); BbLimb(body, bark, tw, tt, .02f, .05f, 5);
            if (leaves > 0 && (i < leaves)) { BbLeaf(body, k, leaf, a1, .16f + m * .1f, i); leaves--; if (i % 2 == 0 && leaves > 0) { BbLeaf(body, k, leaf, tt, .12f + m * .08f, i + 1); leaves--; } }
        }
        // remaining leaf tufts on shoulders, back and the crown plan
        while (leaves > 0)
        {
            var d = BbDir(rg, -.1f, 1, -1, .4f); BbLeaf(body, k, leaf, BbSurf(V(0, y0, 0), tRad * 1.05f, d), F(.16f, .26f) + m * .12f, leaves); leaves--;
        }
        if (ri % 5 == 3) BbLeaf(body, k, leaf, V(0, hy + .9f * hs, headPos.z), .5f + m * .3f, 0);
        // trees growing out of the back (from district 5 on, a second from district 9)
        for (int i = 0; i < (ri >= 8 ? 2 : ri >= 4 ? 1 : 0); i++)
        {
            float sx = i == 0 ? -.35f : .5f; var b0 = V(sx * W, y0 + .6f, -.9f); var b1 = V(sx * W * 1.8f, y0 + 2.8f + i * .8f + m, -1.5f);
            BbLimb(body, bark, b0, b1, .2f, .4f, 8); BbLeaf(body, k, leaf, b1 + V(0, .15f, 0), .38f + m * .25f, i + 3);
        }
        // toxicity: mushrooms, glowing crystals and drifting spores
        if (tox != null)
        {
            for (int i = 0; i < Mathf.Max(0, ri - 2); i++)
            {
                var d = BbDir(rg, .1f, 1, -1, .6f); var p = BbSurf(V(0, y0, 0), tRad, d); float q = F(.8f, 1.5f);
                var capM = BbGlow(i % 3 == 0 ? tc : i % 3 == 1 ? 0xff8a30 : 0xffe0c0, i % 3 == 0 ? 1.4f : .5f);
                Sc.Cyl(.04f * q, .05f * q, .3f * q, wld.plaster, p.x, p.y + .12f, p.z, body, 6); Sc.Ball(.14f * q, capM, p.x, p.y + .3f * q, p.z, body, 1, .55f, 1);
            }
            for (int i = 0; i < Mathf.Max(0, (ri - 3) * 4 / 5); i++)
            {
                var d = BbDir(rg, .2f, 1, -1, .2f); var p = BbSurf(V(0, y0, 0), tRad, d * .95f); BbPoint(body, bbShard, tox, p, d + V(0, .4f, 0), F(.8f, 1.6f) * (1 + m * .6f), F(.8f, 1.3f));
            }
            for (int i = 0; i < Mathf.Max(0, ri - 6); i++)
            {
                float a = F(0, TAU), r = F(2.2f, 3.4f); Sc.Ball(F(.07f, .13f), BbGlow(tc, 2.2f), Mathf.Cos(a) * r, F(.8f, hy + 1), Mathf.Sin(a) * r, body);
            }
        }
        B.r = 1.7f * u * (.75f + .25f * W); B.hy = (yt + .3f) * u;
    }

    // ---------- rock guardians
    void BbRockHead(Boss B, Transform parent, Vector3 pos, float hs, Material mat, bool teeth)
    {
        var hd = Sc.Group(pos.x, pos.y, pos.z, parent); Sc.Mesh(wld.boulder, mat, hd).Sc1(hs);
        foreach (var x in new[] { -1f, 1f })
        {
            B.eyes.Add(Sc.Ball(.13f * hs, eyeMat, x * .33f * hs, .08f * hs, .7f * hs, hd));
            Sc.Box(.5f * hs, .13f * hs, .2f * hs, mat, x * .33f * hs, .3f * hs, .68f * hs, hd).Rot(0, 0, -x * .3f);
        }
        if (!teeth) return;
        Sc.Box(.7f * hs, .15f * hs, .12f * hs, mawMat, 0, -.3f * hs, .7f * hs, hd); for (int i = -3; i <= 3; i++) Sc.Box(.06f * hs, .12f * hs, .07f * hs, wld.plaster, i * .095f * hs, -.26f * hs, .76f * hs, hd);
    }

    void BuildRockBoss(Boss B, District D, Transform g, Material mat)
    {
        BbGeos(); int ri = D.ri, k = D.k; float m = ri / 14f; var rg = new System.Random(9000 + ri * 211 + k * 29);
        float F(float a, float b) { return a + (float)rg.NextDouble() * (b - a); }
        int gc = GEMC[ri], gc2 = GEMC2[ri]; Material gm = gc != 0 ? BbGlow(gc, 1.5f) : null, gm2 = gc != 0 ? BbGlow(gc2, 1.3f) : null;
        // body plans: torso w,h,d, torso y, head size, head y, head z, arm x, arm y, fist size, arm length
        float[][] plan = { new[] { 3.6f, 3f, 3.2f, 2.8f, 1.5f, 5.5f, .4f, 3.3f, 4.2f, 1.3f, 1f }, new[] { 2.8f, 4f, 2.8f, 3.4f, 1.2f, 6.7f, .3f, 2.9f, 5f, 1.2f, 1.25f }, new[] { 4.2f, 2.6f, 3.6f, 2.5f, 1.35f, 4.7f, 1.7f, 3.8f, 3.7f, 1.7f, 1.2f }, new[] { 3.4f, 2.2f, 3f, 1.9f, 1.2f, 6.3f, .3f, 2.7f, 4.4f, 1.4f, 1f }, new[] { 3f, 3.4f, 2.7f, 3f, 1.7f, 5.8f, .6f, 2.8f, 4.2f, 1.1f, 1.1f } };
        var P = plan[ri % 5]; float tw = P[0] * F(.94f, 1.06f), th = P[1] * F(.94f, 1.06f), td = P[2] * F(.94f, 1.06f), ty = P[3], hs = P[4] * (1 + m * .15f), hY = P[5], hZ = P[6], aX = P[7], aY = P[8], fist = P[9] * (1 + m * .3f), aL = P[10] * (1 + m * .2f);
        float v = D.size * Mathf.Lerp(.9f, 1.4f, m); var body = Sc.Group(0, 0, 0, g); body.Sc1(v);
        var tRad = V(tw * .5f, th * .5f, td * .5f); Material vein = D.vein >= 0 ? wld.hotVein : k < wld.veinMats.Length && wld.veinMats[k] != null ? wld.veinMats[k] : wld.gemMat;

        // legs and feet
        foreach (var sx in new[] { -1f, 1f })
        {
            Sc.Mesh(wld.boulder, mat, body).Sc3(1.35f, 1.5f, 1.3f).At(sx * 1.3f, 1.0f, 0);
            Sc.Mesh(wld.boulder, mat, body).Sc3(1.5f, .8f, 1.7f).At(sx * 1.4f, .35f, .5f);
        }
        // torso (stacked from two boulders on the tower plans), vein overlay on the ore districts
        var tor = Sc.Mesh(wld.boulder, mat, body); tor.Sc3(tw, th, td); tor.At(0, ty, 0); tor.RotY(F(0, 1));
        if (ri % 5 == 3) { var up = Sc.Mesh(wld.boulder, mat, body); up.Sc3(tw * .8f, th * 1.05f, td * .85f); up.At(0, ty + 2.2f, 0); }
        if (k > 0) Sc.Mesh(wld.veinGeo, vein, tor, false);
        // shoulders and arms
        foreach (var sx in new[] { -1f, 1f })
        {
            Sc.Mesh(wld.boulder, mat, body).Sc3(1.6f + m * .5f, 1.3f + m * .3f, 1.5f).At(sx * aX * .9f, aY + 1f, 0);
            var pv = Sc.Group(sx * aX, aY, .2f, body); B.arms.Add(pv);
            var a = Sc.Mesh(wld.boulder, mat, pv); a.Sc3(1, 1.7f * aL, 1); a.At(0, -1.5f * aL, .2f);
            var fs = Sc.Mesh(wld.boulder, mat, pv); fs.Sc1(fist); fs.At(0, -3.2f * aL, .5f);
            if (gm != null && ri >= 4) BbPoint(pv, bbShard, gm, V(sx * .3f, -3.4f * aL, .6f + fist * .5f), V(sx * .5f, -.3f, 1), F(.7f, 1.2f), 1);
        }
        // head, a spiked crown from district 5 on, horns from district 9
        var hp = V(0, hY, hZ); BbRockHead(B, body, hp, hs, mat, true);
        if (ri % 5 == 4 || ri >= 5) for (int i = 0; i < 3 + ri / 2; i++)
            {
                float a = i / (float)(3 + ri / 2) * TAU + .3f; var d = V(Mathf.Cos(a) * .55f, 1, Mathf.Sin(a) * .55f - .2f);
                BbPoint(body, bbSpike, gm != null && i % 2 == 0 ? gm : mat, hp + V(Mathf.Cos(a) * .6f * hs, .75f * hs, Mathf.Sin(a) * .6f * hs - .1f), d, F(.5f, .9f) * hs, .8f);
            }
        if (ri >= 8) foreach (var sx in new[] { -1f, 1f }) BbPoint(body, bbSpike, mat, hp + V(sx * .95f * hs, .5f * hs, 0), V(sx * 1.2f, 1.3f, -.2f), 1.3f * hs, 1.1f);
        // extra heads and extra small arms
        if (ri >= 9) BbRockHead(B, body, V(-aX * .8f, aY + 1.5f, .3f), hs * .55f, mat, false);
        if (ri >= 13) BbRockHead(B, body, V(aX * .8f, aY + 1.5f, .3f), hs * .5f, mat, false);
        if (ri >= 6) foreach (var sx in new[] { -1f, 1f })
            {
                var q = Sc.Mesh(wld.boulder, mat, body); q.Sc3(.6f, 1.1f, .6f); q.At(sx * tw * .52f, ty - th * .2f, td * .35f); q.Rot(0, 0, -sx * .5f);
                Sc.Mesh(wld.boulder, mat, body).Sc1(.7f).At(sx * tw * .62f, ty - th * .5f, td * .5f);
            }
        // back spikes made of the district's own stone
        for (int i = 0; i < ri; i++) { var d = BbDir(rg, .1f, 1, -1, -.1f); BbPoint(body, bbSpike, mat, BbSurf(V(0, ty, 0), tRad, d * .9f), d, F(.6f, 1.3f) * (1 + m * .6f), F(.7f, 1.2f)); }
        // gems: grow on the shoulders, back, head and chest, more of them the further the district
        if (gm != null)
        {
            int ng = ri + (ri >= 7 ? 3 : 0);
            for (int i = 0; i < ng; i++)
            {
                Vector3 c, rad; var d = BbDir(rg, -.2f, 1); int zone = i % 4; float sx = i % 2 == 0 ? -1 : 1;
                if (zone == 0) { c = V(sx * aX * .9f, aY + 1f, 0); rad = V(1.1f, .9f, 1f); }
                else if (zone == 1) { c = V(0, ty, 0); rad = tRad; d = BbDir(rg, 0, 1, -1, -.05f); }
                else if (zone == 2) { c = hp; rad = V(.8f, .8f, .8f) * hs; d = BbDir(rg, .3f, 1); }
                else { c = V(0, ty, 0); rad = tRad; d = BbDir(rg, -.1f, .9f, .3f, 1); }
                BbPoint(body, bbShard, i % 3 == 2 ? gm2 : gm, BbSurf(c, rad, d * .92f), d, F(.7f, 1.5f) * (1 + m * .9f), F(.8f, 1.4f));
            }
            // glowing cracks and heart gem on the chest
            if (ri >= 3) for (int i = 0; i < 3 + ri; i++)
                {
                    var d = BbDir(rg, -.5f, .7f, .35f, 1); var p = BbSurf(V(0, ty, 0), tRad, d * 1.0f);
                    var cr = Sc.Box(.09f, F(.5f, 1.1f), .07f, gm, p.x, p.y, p.z, body); cr.Rot(0, 0, F(0, Mathf.PI));
                }
            if (ri >= 6) Sc.Ball(.55f + m * .25f, gm, 0, ty, td * .5f - .05f, body, 1, 1, .6f);
        }
        // loose boulders orbiting the guardian
        for (int i = 0; i < 1 + ri / 2; i++)
        {
            float a = F(0, TAU), r = F(4.6f, 6.8f); var b = Sc.Mesh(wld.boulder, i % 3 == 2 && gm != null ? gm : mat, body, false); b.Sc1(F(.18f, .42f)); b.At(Mathf.Cos(a) * r, F(1f, 6f), Mathf.Sin(a) * r); b.Rot(F(0, 3), F(0, 3), 0);
        }
        B.r = tw * .94f * v; B.hy = hY * .84f * v;
    }
}
