using System.Collections.Generic;
using UnityEngine;
using static R;

// The look of the Great Hunt: a jungle with a river, a bridge, ruins, a totem and a hunter's market where spare loot is sold.
public partial class Game
{
    public static readonly List<Vector3> huntSolid = new List<Vector3>(); // x = x, y = radius, z = z
    const float BRIDGE_X = 6, MARKET_Z = -9;
    public static float RiverZ(float x) { return 22 + 4 * Mathf.Sin(x * .09f); }
    public static bool HuntWater(float x, float z) { return Mathf.Abs(z - RiverZ(x)) < 3.1f && Mathf.Abs(x - BRIDGE_X) > 1.7f; }
    public static bool HuntBlocked(float x, float z, float pad = 0) { if (HuntWater(x, z)) return true; foreach (var s in huntSolid) if (hypot(x - s.x, z - s.z) < s.y + pad) return true; return false; }

    void BuildJungle()
    {
        huntSolid.Clear(); var rng = new System.Random(11); System.Func<float, float, float> R_ = (a, b) => a + (float)rng.NextDouble() * (b - a);
        var root = Sc.Group(0, 0, 0, huntRoot);
        Material wood = HM(0x6b4a2c), wood2 = HM(0x8a6238), dkwood = HM(0x4a3320), stone = HM(0x8a8f7a), moss = HM(0x5f7a48), mud = HM(0x6a5a3c);
        Material[] leaf = { HM(0x2f7a34), HM(0x3d9440), HM(0x25632c), HM(0x4fa84a) };
        // river, wider mud banks under the water
        var water = M.Std(0x2f86b0, rough: .2f, emissive: 0x0c3a52);
        for (float x = -62; x < 62; x += 3)
        {
            float z0 = RiverZ(x), z1 = RiverZ(x + 3), ang = Mathf.Atan2(3, z1 - z0), len = hypot(3, z1 - z0) + .5f, mx = x + 1.5f, mz = (z0 + z1) / 2;
            Sc.Box(8.6f, .05f, len, mud, mx, .015f, mz, root).RotY(ang);
            Sc.Box(6.5f, .06f, len, water, mx, .04f, mz, root).RotY(ang);
        }
        for (int i = 0; i < 24; i++) { float x = R_(-55, 55); if (Mathf.Abs(x - BRIDGE_X) < 3) continue; float z = RiverZ(x) + R_(-2.3f, 2.3f); Sc.Cyl(.55f, .55f, .02f, leaf[1], x, .09f, z, root, 10); if (i % 3 == 0) Sc.Ball(1, HM(0xf08ac0), x + .1f, .13f, z, root, .13f, .1f, .13f); }
        // the bridge
        float bz = RiverZ(BRIDGE_X);
        Sc.Box(3.3f, .16f, 9f, wood, BRIDGE_X, .14f, bz, root);
        for (int i = 0; i < 9; i++) Sc.Box(3.1f, .05f, .9f, i % 2 == 0 ? wood2 : dkwood, BRIDGE_X, .25f, bz - 4 + i * 1f, root);
        foreach (int sd in new[] { -1, 1 })
        {
            Sc.Box(.1f, .1f, 9f, wood2, BRIDGE_X + sd * 1.55f, 1f, bz, root); Sc.Box(.1f, .1f, 9f, wood2, BRIDGE_X + sd * 1.55f, .55f, bz, root);
            for (int k = 0; k < 4; k++) Sc.Cyl(.09f, .1f, 1.15f, dkwood, BRIDGE_X + sd * 1.55f, .6f, bz - 4.2f + k * 2.8f, root, 8);
        }
        // trees
        int placed = 0, guard = 0;
        while (placed < 80 && guard++ < 600)
        {
            float a = R_(0, 6.28f), r = R_(10, 56), x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
            if (Mathf.Abs(z - RiverZ(x)) < 6 && Mathf.Abs(x - BRIDGE_X) < 7.5f) continue; if (Mathf.Abs(z - RiverZ(x)) < 4.8f) continue;
            if (hypot(x, z - MARKET_Z) < 9 || hypot(x + 31, z + 27) < 10 || hypot(x - 29, z + 19) < 5) continue;
            bool tooClose = false; foreach (var s in huntSolid) if (hypot(x - s.x, z - s.z) < 3.2f) { tooClose = true; break; }
            if (tooClose) continue; placed++;
            var g = Sc.Group(x, 0, z, root); float h = R_(5, 9), sc = R_(.85f, 1.3f); g.Sc1(sc); g.RotY(R_(0, 6.28f));
            if (placed % 5 == 0)
            { // palm
                Sc.Cyl(.2f, .3f, h * .9f, wood2, 0, h * .45f, 0, g, 8).Rot(.07f, 0, .05f);
                for (int f = 0; f < 7; f++) { var fr = Sc.Group(0, h * .9f, 0, g); fr.RotY(f * .9f); Sc.Box(.55f, .05f, 3.2f, leaf[f % 4], 0, .1f, 1.5f, fr).Rot(-.45f, 0, 0); }
                Sc.Ball(1, HM(0x6b4a2c), .2f, h * .88f, .1f, g, .18f, .18f, .18f);
            }
            else
            {
                Sc.Cyl(.3f, .5f, h, wood, 0, h / 2, 0, g, 10);
                for (int k = 0; k < 3; k++) Sc.Cyl(.05f, .22f, 1.2f, wood, Mathf.Sin(k * 2.1f) * .45f, .5f, Mathf.Cos(k * 2.1f) * .45f, g, 6).Rot(Mathf.Cos(k * 2.1f) * .4f, 0, -Mathf.Sin(k * 2.1f) * .4f);
                Sc.Ball(1, leaf[0], 0, h + .6f, 0, g, 3.2f, 1.3f, 3.2f); Sc.Ball(1, leaf[1], 1.2f, h + 1.4f, .6f, g, 2.2f, 1.1f, 2.2f); Sc.Ball(1, leaf[2], -1.3f, h + .9f, -.8f, g, 2.4f, 1.1f, 2.4f);
                for (int k = 0; k < 3; k++) { float vx = R_(-2, 2), vz = R_(-2, 2); Sc.Cyl(.025f, .025f, 3f, leaf[3], vx, h - 1f, vz, g, 5); }
            }
            huntSolid.Add(new Vector3(x, .7f * sc, z));
        }
        // undergrowth, flowers and mossy rocks
        for (int i = 0; i < 90; i++)
        {
            float x = R_(-56, 56), z = R_(-56, 56); if (hypot(x, z) > 57 || hypot(x, z - MARKET_Z) < 6 || Mathf.Abs(z - RiverZ(x)) < 3.6f) continue;
            if (i % 3 == 0) { var g = Sc.Group(x, 0, z, root); for (int f = 0; f < 5; f++) { var fr = Sc.Group(0, .1f, 0, g); fr.RotY(f * 1.26f); Sc.Box(.22f, .03f, 1.3f, leaf[f % 4], 0, .35f, .55f, fr).Rot(-.7f, 0, 0); } }
            else if (i % 3 == 1) Sc.Ball(1, leaf[i % 4], x, .3f, z, root, R_(.5f, 1f), R_(.35f, .6f), R_(.5f, 1f));
            else { Sc.Cyl(.02f, .02f, .5f, leaf[1], x, .25f, z, root, 5); Sc.Ball(1, HM(new[] { 0xf2c230, 0xe84a8a, 0xff7a2a, 0xf0f0ff }[i % 4]), x, .55f, z, root, .15f, .12f, .15f); }
        }
        for (int i = 0; i < 16; i++)
        {
            float x = R_(-54, 54), z = R_(-54, 54); if (hypot(x, z) < 8 || hypot(x, z) > 56 || Mathf.Abs(z - RiverZ(x)) < 5 || hypot(x, z - MARKET_Z) < 7 || hypot(x + 31, z + 27) < 9) continue;
            float s = R_(.9f, 1.8f); Sc.Ball(1, i % 2 == 0 ? moss : HM(0x7a7f74), x, s * .45f, z, root, s, s * .75f, s * .9f); Sc.Ball(1, moss, x + .2f, s * .95f, z, root, s * .7f, s * .22f, s * .7f);
            huntSolid.Add(new Vector3(x, s * .9f, z));
        }
        for (int i = 0; i < 8; i++)
        {
            float x = R_(-50, 50), z = R_(-50, 50); if (hypot(x, z) < 8 || Mathf.Abs(z - RiverZ(x)) < 5 || hypot(x, z - MARKET_Z) < 7) continue;
            var g = Sc.Group(x, 0, z, root); g.RotY(R_(0, 3.14f)); Sc.Cyl(.38f, .42f, 4.2f, wood, 0, .38f, 0, g, 9).Rot(1.5708f, 0, 0); Sc.Ball(1, moss, 0, .75f, .3f, g, .5f, .15f, 1.2f);
        }
        // ruined temple
        {
            var g = Sc.Group(-31, 0, -27, root);
            for (int k = 0; k < 6; k++) { float a = k * 1.047f, px = Mathf.Sin(a) * 5, pz = Mathf.Cos(a) * 5, h = k % 3 == 1 ? 2.1f : 4.6f; Sc.Cyl(.6f, .7f, h, stone, px, h / 2, pz, g, 10); Sc.Ball(1, moss, px, h * .6f, pz, g, .75f, .5f, .75f); huntSolid.Add(new Vector3(-31 + px, .85f, -27 + pz)); }
            Sc.Box(3f, .9f, 1.6f, stone, 0, .45f, 0, g); Sc.Box(2.2f, .3f, 1f, HM(0xc9b46a), 0, 1.05f, 0, g); Sc.Box(4f, .3f, 5f, stone, 0, .15f, 0, g).Sc3(1, 1, 1);
            Sc.Box(5.6f, .8f, .9f, stone, 0, 4.9f, 5, g).Rot(0, 0, .05f); Sc.Box(4f, .7f, .9f, stone, 1f, .35f, -3.2f, g).Rot(0, .4f, .12f);
            huntSolid.Add(new Vector3(-31, 1.7f, -27));
        }
        // totem pole
        {
            var g = Sc.Group(29, 0, -19, root); int[] cols = { 0xc8442a, 0x2f86b0, 0xf2c230, 0x4fa84a, 0xc8442a };
            for (int k = 0; k < 5; k++) { Sc.Box(.9f, .95f, .9f, HM(cols[k]), 0, .5f + k * .95f, 0, g); Sc.Box(.5f, .12f, .05f, dkwood, 0, .6f + k * .95f, .46f, g); Sc.Ball(1, HM(0xffffff), -.2f, .7f + k * .95f, .46f, g, .08f, .08f, .05f); Sc.Ball(1, HM(0xffffff), .2f, .7f + k * .95f, .46f, g, .08f, .08f, .05f); }
            Sc.Box(3f, .15f, .15f, dkwood, 0, 4.1f, 0, g); huntSolid.Add(new Vector3(29, .7f, -19));
        }
        // hunter's market: sell spare loot here
        {
            var g = Sc.Group(0, 0, MARKET_Z, root); Material red = HM(0xb8442a), cream = HM(0xe8dcc0);
            foreach (int sx in new[] { -2, 2 }) foreach (int sz in new[] { -1, 1 }) Sc.Box(.16f, 2.5f, .16f, wood2, sx * 1.1f * 1f + sx * .1f, 1.25f, sz * 1.3f, g);
            Sc.Box(4.4f, .9f, 1.3f, wood, 0, .45f, -.6f, g); Sc.Box(4.6f, .1f, 1.5f, wood2, 0, .95f, -.6f, g);
            for (int k = 0; k < 6; k++) Sc.Box(.9f, .1f, 3.2f, k % 2 == 0 ? red : cream, -2.25f + k * .9f, 2.55f, 0, g).Rot(.18f, 0, 0);
            Sc.Box(4.4f, 1.9f, .1f, dkwood, 0, 1.4f, -1.3f, g);
            int[] pel = { 0xa87848, 0x7c8088, 0xd9822b, 0x5a3a24 };
            for (int k = 0; k < 4; k++) { Sc.Box(.6f, 1f, .06f, HM(pel[k]), -1.5f + k * 1f, 1.5f, -1.22f, g).Rot(0, 0, (k % 2 == 0 ? .05f : -.05f)); }
            foreach (int sx in new[] { -2, 2 }) { Sc.Cyl(.4f, .4f, .8f, wood, sx * 2.9f, .4f, -.6f, g, 10); Sc.Box(.8f, .6f, .8f, wood2, sx * 2.9f, 1.1f, .8f, g); }
            var s = Kit.Board(g, "HUNTER'S MARKET", 0, 3.1f, 1.3f); s.text = "Sell your spare loot here";
            foreach (float px in new[] { -1.5f, 0, 1.5f }) huntSolid.Add(new Vector3(px, .9f, MARKET_Z - .7f));
            huntSolid.Add(new Vector3(-2.9f, .6f, MARKET_Z - .6f)); huntSolid.Add(new Vector3(2.9f, .6f, MARKET_Z - .6f));
        }
    }

    // ---------- the market: sells loot you do not need for the armor you can still craft or for a few meals
    long HuntSellValue(bool apply)
    {
        if (realm != "hunt" || hypot(me.x, me.z - MARKET_Z) > 5.8f) return 0;
        long total = 0; float refD = Mathf.Pow(Mathf.Max(1, HuntDmg(false)), .8f);
        for (int t = 0; t < Hunt.K.Length; t++)
        {
            int keepH = 0, keepB = 0; for (int s = 0; s < 3; s++) if (Hunt.Get("a" + s + "_" + t) == 0) { keepH += Hunt.CostHide(s); keepB += Hunt.CostBone(s); }
            int sh = Mathf.Max(0, Hunt.Get("h" + t) - keepH), sb = Mathf.Max(0, Hunt.Get("b" + t) - keepB), sm = Mathf.Max(0, Hunt.Get("m" + t) - 6);
            total += Mathf.RoundToInt((sh * .5f + sb * .35f + sm * .25f) * Hunt.K[t].coin * refD);
            if (apply) { Hunt.Add("h" + t, -sh); Hunt.Add("b" + t, -sb); Hunt.Add("m" + t, -sm); }
        }
        if (apply && total > 0) { Earn(total); HUD.Toast("Sold your spare loot", 2.5f); Sfx("sell", 5); HUD.Coins(total); HUD.Floater("+" + total + " coins", Painter.Hex("#ffd23f"), HUD.vw / 2, HUD.vh * .55f, 40, -90, 1600); S.Save(); }
        return total;
    }
}
