using System.Collections.Generic;
using UnityEngine;
using static R;

// The look of the Great Hunt: a jungle with a river, a bridge, ruins, a totem and a hunter's market where spare loot is sold.
public partial class Game
{
    public static readonly List<Vector3> huntSolid = new List<Vector3>(); // x = x, y = radius, z = z
    const float MARKET_Z = -9; static Transform huntSellerHead;
    // five districts: the deer meadow in the middle (inside a square moat) and one wedge per compass side, each reached by a single bridge
    const float MOAT = 22, MOAT_W = 2.8f, OUTER = 25;
    public static readonly string[] HDIR = { "centre", "north", "east", "south", "west" };
    public static int HuntDist(float x, float z)
    {
        float ax = Mathf.Abs(x), az = Mathf.Abs(z); if (Mathf.Max(ax, az) < OUTER) return 0;
        if (az >= ax) return z > 0 ? 1 : 3; return x > 0 ? 2 : 4;
    }
    public static bool HuntOpenAt(float x, float z) { int d = HuntDist(x, z); return d == 0 || Settings.free || Hunt.Beaten(d - 1); } // the test switch opens every hunt district
    public static bool HuntWater(float x, float z)
    {
        float ax = Mathf.Abs(x), az = Mathf.Abs(z), ch = Mathf.Max(ax, az);
        if (Mathf.Abs(ch - MOAT) < MOAT_W) { if (az >= ax ? ax < 1.7f : az < 1.7f) return false; return true; }
        if (ch > MOAT - MOAT_W && Mathf.Abs(ax - az) / 1.4142f < MOAT_W) return true;
        return false;
    }
    public static bool HuntWaterNear(float x, float z, float m)
    {
        if (HuntWater(x, z)) return true;
        for (int i = 0; i < 8; i++) { float a = i * .785f; if (HuntWater(x + Mathf.Sin(a) * m, z + Mathf.Cos(a) * m)) return true; }
        return false;
    }
    public static bool HuntBlocked(float x, float z, float pad = 0) { if (HuntWater(x, z)) return true; foreach (var s in huntSolid) if (hypot(x - s.x, z - s.z) < s.y + pad) return true; return false; }
    public static Vector2 HuntSpot(int d) { return d == 1 ? new Vector2(0, 42) : d == 2 ? new Vector2(42, 0) : d == 3 ? new Vector2(0, -42) : d == 4 ? new Vector2(-42, 0) : Vector2.zero; }
    public static readonly Transform[] huntGate = new Transform[5];
    public class HTree { public float x, z, sc, h; public bool palm; }
    public static readonly List<HTree> huntTrees = new List<HTree>();

    void BuildJungle()
    {
        huntSolid.Clear(); huntTrees.Clear(); var rng = new System.Random(11); System.Func<float, float, float> R_ = (a, b) => a + (float)rng.NextDouble() * (b - a);
        var root = Sc.Group(0, 0, 0, huntRoot);
        Material wood = HM(0x6b4a2c), wood2 = HM(0x8a6238), dkwood = HM(0x4a3320), stone = HM(0x8a8f7a), moss = HM(0x5f7a48), mud = HM(0x6a5a3c);
        Material[] leaf = { HM(0x2f7a34), HM(0x3d9440), HM(0x25632c), HM(0x4fa84a) };
        // the square moat and the four diagonal rivers that wall the compass districts off from each other
        var water = new Material(M.Sh("TT/Water")); water.SetVector("_Flow", new Vector4(.5f, .5f, 0, 0)); // flowing river water
        void Strip(float cx, float cz, float w, float len, float ang)
        {
            Sc.Box(w + 3f, .05f, len + .4f, mud, cx, .015f, cz, root).RotY(ang); Sc.Box(w, .06f, len, water, cx, .04f, cz, root).RotY(ang);
        }
        float side = 2 * (MOAT + MOAT_W);
        Strip(0, MOAT, MOAT_W * 2, side, 1.5708f); Strip(0, -MOAT, MOAT_W * 2, side, 1.5708f); Strip(MOAT, 0, MOAT_W * 2, side, 0); Strip(-MOAT, 0, MOAT_W * 2, side, 0);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Strip(sx * 34f, sz * 34f, MOAT_W * 2, 36f, sx * sz > 0 ? .7854f : -.7854f);
        for (int i = 0; i < 40; i++)
        {
            float t = R_(-24, 24), px, pz; int sd = i % 4; float o = R_(-2.2f, 2.2f);
            if (sd == 0) { px = t; pz = MOAT + o; } else if (sd == 1) { px = t; pz = -MOAT + o; } else if (sd == 2) { px = MOAT + o; pz = t; } else { px = -MOAT + o; pz = t; }
            if (!HuntWater(px, pz)) continue; Sc.Cyl(.55f, .55f, .02f, leaf[1], px, .09f, pz, root, 10); if (i % 3 == 0) Sc.Ball(1, HM(0xf08ac0), px + .1f, .13f, pz, root, .13f, .1f, .13f);
        }
        // four bridges, one per side; an overgrown thorn wall closes each one until the guardian before it falls
        Material thorn = HM(0x2c4a22);
        for (int d = 1; d <= 4; d++)
        {
            float bx = d == 2 ? MOAT : d == 4 ? -MOAT : 0, bz = d == 1 ? MOAT : d == 3 ? -MOAT : 0; 
            var br = Sc.Group(bx, 0, bz, root); br.RotY(d == 2 ? 1.5708f : d == 4 ? -1.5708f : d == 3 ? 3.1416f : 0f);
            Sc.Box(3.3f, .16f, 9f, wood, 0, .14f, 0, br);
            for (int i = 0; i < 9; i++) Sc.Box(3.1f, .05f, .9f, i % 2 == 0 ? wood2 : dkwood, 0, .25f, -4 + i * 1f, br);
            foreach (int sd in new[] { -1, 1 })
            {
                Sc.Box(.1f, .1f, 9f, wood2, sd * 1.55f, 1f, 0, br); Sc.Box(.1f, .1f, 9f, wood2, sd * 1.55f, .55f, 0, br);
                for (int k = 0; k < 4; k++) Sc.Cyl(.09f, .1f, 1.15f, dkwood, sd * 1.55f, .6f, -4.2f + k * 2.8f, br, 8);
            }
            var gate = Sc.Group(0, 0, 3.3f, br); huntGate[d] = gate; // the outer end of the bridge, facing its district
            Sc.Box(3.3f, 2.6f, .5f, thorn, 0, 1.3f, 0, gate);
            for (int k = 0; k < 9; k++) Sc.Cyl(0, .09f, .9f, HM(0x5a3a24), -1.5f + k * .375f, 2.9f + (k % 2) * .2f, 0, gate, 5);
            Sc.Ball(1, HM(0xff3a6a, 0x801030), 0, 1.5f, .3f, gate, .25f, .25f, .25f);
        }
        // trees
        int placed = 0, guard = 0;
        while (placed < 90 && guard++ < 1500)
        {
            float a = R_(0, 6.28f), r = R_(8, 60), x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
            if (HuntWaterNear(x, z, 4.2f) || Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > 60) continue; if (Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < 3.5f && Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > 14) continue;
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < OUTER && placed > 18 && rng.NextDouble() < .6) continue;
            if (hypot(x, z - MARKET_Z) < 9 || hypot(x + 44, z + 14) < 10 || hypot(x - 29, z + 19) < 5) continue;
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
            huntSolid.Add(new Vector3(x, .7f * sc, z)); huntTrees.Add(new HTree { x = x, z = z, sc = sc, h = h, palm = placed % 5 == 0 });
        }
        // undergrowth, flowers and mossy rocks
        for (int i = 0; i < 90; i++)
        {
            float x = R_(-60, 60), z = R_(-60, 60); if (hypot(x, z) > 60 || hypot(x, z - MARKET_Z) < 6 || HuntWaterNear(x, z, 1.8f)) continue;
            if (i % 3 == 0) { var g = Sc.Group(x, 0, z, root); for (int f = 0; f < 5; f++) { var fr = Sc.Group(0, .1f, 0, g); fr.RotY(f * 1.26f); Sc.Box(.22f, .03f, 1.3f, leaf[f % 4], 0, .35f, .55f, fr).Rot(-.7f, 0, 0); } }
            else if (i % 3 == 1) Sc.Ball(1, leaf[i % 4], x, .3f, z, root, R_(.5f, 1f), R_(.35f, .6f), R_(.5f, 1f));
            else { Sc.Cyl(.02f, .02f, .5f, leaf[1], x, .25f, z, root, 5); Sc.Ball(1, HM(new[] { 0xf2c230, 0xe84a8a, 0xff7a2a, 0xf0f0ff }[i % 4]), x, .55f, z, root, .15f, .12f, .15f); }
        }
        for (int i = 0; i < 16; i++)
        {
            float x = R_(-54, 54), z = R_(-54, 54); if (hypot(x, z) < 8 || hypot(x, z) > 58 || (Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < 4.5f && Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > 14) || HuntWaterNear(x, z, 3f) || hypot(x, z - MARKET_Z) < 7 || hypot(x + 44, z + 14) < 9) continue;
            float s = R_(.9f, 1.8f); Sc.Ball(1, i % 2 == 0 ? moss : HM(0x7a7f74), x, s * .45f, z, root, s, s * .75f, s * .9f); Sc.Ball(1, moss, x + .2f, s * .95f, z, root, s * .7f, s * .22f, s * .7f);
            huntSolid.Add(new Vector3(x, s * .9f, z));
        }
        for (int i = 0; i < 8; i++)
        {
            float x = R_(-50, 50), z = R_(-50, 50); if (hypot(x, z) < 8 || HuntWaterNear(x, z, 3f) || hypot(x, z - MARKET_Z) < 7) continue;
            var g = Sc.Group(x, 0, z, root); g.RotY(R_(0, 3.14f)); Sc.Cyl(.38f, .42f, 4.2f, wood, 0, .38f, 0, g, 9).Rot(1.5708f, 0, 0); Sc.Ball(1, moss, 0, .75f, .3f, g, .5f, .15f, 1.2f);
        }
        // ruined temple
        {
            var g = Sc.Group(-44, 0, -14, root);
            for (int k = 0; k < 6; k++) { float a = k * 1.047f, px = Mathf.Sin(a) * 5, pz = Mathf.Cos(a) * 5, h = k % 3 == 1 ? 2.1f : 4.6f; Sc.Cyl(.6f, .7f, h, stone, px, h / 2, pz, g, 10); Sc.Ball(1, moss, px, h * .6f, pz, g, .75f, .5f, .75f); huntSolid.Add(new Vector3(-44 + px, .85f, -14 + pz)); }
            Sc.Box(3f, .9f, 1.6f, stone, 0, .45f, 0, g); Sc.Box(2.2f, .3f, 1f, HM(0xc9b46a), 0, 1.05f, 0, g); Sc.Box(4f, .3f, 5f, stone, 0, .15f, 0, g).Sc3(1, 1, 1);
            Sc.Box(5.6f, .8f, .9f, stone, 0, 4.9f, 5, g).Rot(0, 0, .05f); Sc.Box(4f, .7f, .9f, stone, 1f, .35f, -3.2f, g).Rot(0, .4f, .12f);
            huntSolid.Add(new Vector3(-44, 1.7f, -14));
        }
        // totem pole
        {
            var g = Sc.Group(29, 0, -19, root); int[] cols = { 0xc8442a, 0x2f86b0, 0xf2c230, 0x4fa84a, 0xc8442a };
            for (int k = 0; k < 5; k++) { Sc.Box(.9f, .95f, .9f, HM(cols[k]), 0, .5f + k * .95f, 0, g); Sc.Box(.5f, .12f, .05f, dkwood, 0, .6f + k * .95f, .46f, g); Sc.Ball(1, HM(0xffffff), -.2f, .7f + k * .95f, .46f, g, .08f, .08f, .05f); Sc.Ball(1, HM(0xffffff), .2f, .7f + k * .95f, .46f, g, .08f, .08f, .05f); }
            Sc.Box(3f, .15f, .15f, dkwood, 0, 4.1f, 0, g); huntSolid.Add(new Vector3(29, .7f, -19));
        }
        // hunter's market: built like the lumber camp and ore depot, a timber lodge with a plank counter and a shingle roof
        {
            var W_ = World.I; var g = Sc.Group(0, 0, MARKET_Z, root); var roofM = Kit.Shingle("#8a3a2a"); Material pk = W_.plank, bm = W_.beam, sw = W_.stoneWall, ir = W_.iron;
            for (float zz = -1.5f; zz <= 1f; zz += .29f) Kit.Box(g, 5f, .08f, .27f, pk, 0, .04f, zz);
            foreach (var sx in new[] { -1, 1 })
            {
                foreach (var zz in new[] { -1.4f, .9f }) { Kit.Box(g, .3f, 2.7f, .3f, bm, sx * 2.2f, 1.35f, zz); Kit.Box(g, .42f, .24f, .42f, sw, sx * 2.2f, .14f, zz); }
                Kit.Box(g, .14f, 1f, .14f, bm, sx * 1.82f, 2.3f, .9f).Rot(0, 0, sx * .8f);
                Kit.Box(g, .22f, .22f, 2.6f, bm, sx * 2.2f, 2.72f, -.25f);
            }
            for (float x = -1.9f; x <= 1.95f; x += .42f) Kit.Box(g, .38f, 1.9f, .09f, pk, x, 1f + rnd(-.05f, .05f), -1.45f);
            Kit.Gable(g, 0, 2.8f, -.25f, 2.9f, 4.8f, 1.15f, roofM, 0x8a6238, true);
            Kit.Box(g, 3.6f, .14f, .9f, pk, 0, .9f, .5f); foreach (var sx in new[] { -1, 1 }) Kit.Box(g, .2f, .85f, .7f, bm, sx * 1.6f, .43f, .5f);
            // pelts pinned to the back wall, a drying rack with meat, a bone pile and barrels
            int[] pel = { 0xa87848, 0x7c8088, 0xd9822b, 0x5a3a24, 0x6b2f5f };
            for (int k = 0; k < 5; k++) { Kit.Box(g, .55f, .95f, .04f, Kit.Flat(pel[k]), -1.6f + k * .8f, 1.35f, -1.38f).Rot(0, 0, (k % 2 == 0 ? .04f : -.05f)); Kit.Box(g, .4f, .7f, .045f, Kit.Flat(pel[k] ^ 0x202020), -1.6f + k * .8f, 1.3f, -1.37f); }
            Kit.Box(g, .08f, .08f, 1.6f, bm, -3.0f, 1.6f, 0f); foreach (var zz in new[] { -.8f, .8f }) Kit.Box(g, .1f, 1.7f, .1f, bm, -3.0f, .85f, zz);
            for (int k = 0; k < 4; k++) { Sc.Ball(1, Kit.Flat(0xb83a3a), -3.0f, 1.3f, -.6f + k * .4f, g, .09f, .2f, .09f); Kit.Box(g, .02f, .25f, .02f, bm, -3.0f, 1.5f, -.6f + k * .4f); }
            for (int k = 0; k < 6; k++) Kit.Cyl(g, .035f, .035f, .42f, Kit.Flat(0xe8dcc0), 3.0f + rnd(-.25f, .25f), .06f + (k / 3) * .08f, -.4f + (k % 3) * .3f, 6).Rot(0, rnd(0, 3), 1.5708f);
            Models.Place("barrel", 2.9f, 0, 1.2f, 1.15f, rnd(0, 6.28f), g); Models.Place("barrel", 3.5f, 0, .5f, 1.15f, rnd(0, 6.28f), g); Models.Place("lantern", 1.45f, .99f, .55f, 1, rnd(-.5f, .5f), g);
            // the hunter who buys your loot, standing behind the counter
            var sl = Sc.Group(0, 0, -.35f, g); Material lea = Kit.Flat(0x6b4a2c), skn = Kit.Flat(0xe0a37a), hat = Kit.Flat(0x4a5a2a);
            Kit.Box(sl, .2f, .8f, .22f, Kit.Flat(0x3a3a2a), -.14f, .4f, 0); Kit.Box(sl, .2f, .8f, .22f, Kit.Flat(0x3a3a2a), .14f, .4f, 0); Kit.Box(sl, .55f, .7f, .3f, Kit.Flat(0x8a8a6a), 0, 1.15f, 0); Kit.Box(sl, .58f, .5f, .32f, lea, 0, 1.1f, .01f);
            Kit.Box(sl, .16f, .6f, .16f, skn, -.38f, 1.1f, .1f).Rot(-.5f, 0, 0); Kit.Box(sl, .16f, .6f, .16f, skn, .38f, 1.1f, .1f).Rot(-.5f, 0, 0);
            huntSellerHead = Sc.Group(0, 1.62f, 0, sl); Sc.Ball(.2f, skn, 0, 0, 0, huntSellerHead); Sc.Ball(.2f, Kit.Flat(0x5a3a1a), 0, -.12f, .06f, huntSellerHead, 1, .6f, .8f);
            Sc.Cyl(.3f, .3f, .04f, hat, 0, .16f, 0, huntSellerHead, 12); Sc.Cyl(.17f, .2f, .18f, hat, 0, .26f, 0, huntSellerHead, 12); Kit.Box(huntSellerHead, .05f, .1f, .02f, Kit.Flat(0xe8dcc0), .13f, .3f, .13f).Rot(0, 0, -.3f);
            Sc.Ball(.03f, Kit.Flat(0x111111), -.07f, .03f, .18f, huntSellerHead); Sc.Ball(.03f, Kit.Flat(0x111111), .07f, .03f, .18f, huntSellerHead);
            Label.Make("Hunter", huntSellerHead, new Vector3(0, .65f, 0), .6f); var s = Kit.Board(g, "HUNTER'S MARKET", 0, 2.3f, 1.65f); s.text = "Sell your spare loot here";
            Kit.Emblem(g, "gear", 0, 3.45f, 1.55f);
            foreach (float px in new[] { -1.4f, 0, 1.4f }) huntSolid.Add(new Vector3(px, .9f, MARKET_Z + .5f));
            foreach (int sx in new[] { -1, 1 }) { huntSolid.Add(new Vector3(sx * 2.2f, .4f, MARKET_Z - 1.4f)); huntSolid.Add(new Vector3(sx * 2.2f, .4f, MARKET_Z + .9f)); }
            huntSolid.Add(new Vector3(-3.0f, .7f, MARKET_Z)); huntSolid.Add(new Vector3(2.9f, .6f, MARKET_Z + 1.2f)); huntSolid.Add(new Vector3(3.5f, .6f, MARKET_Z + .5f));
        }
    }

    // ---------- the market: sells loot you do not need for the armor you can still craft or for a few meals
    void HuntSellerTick()
    {
        if (huntSellerHead == null || realm != "hunt") return;
        float ty = Mathf.Atan2(me.x, me.z - MARKET_Z); huntSellerHead.localRotation = Quaternion.AngleAxis(Mathf.Clamp(Mathf.DeltaAngle(0, ty * Mathf.Rad2Deg), -50, 50), Vector3.up);
    }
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
