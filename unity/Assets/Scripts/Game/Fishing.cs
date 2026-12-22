using System.Collections.Generic;
using UnityEngine;
using static R;
using static UI;

// Fishing: a lake in the base with a pier and a fisherman. Keep the cursor on the green zone to land the fish,
// watch the catch close-up, then sell it. Ported from the "fishing" part of index.html.
// All positions are in the web game's coordinates (see Sc.Root).
public class Rarity { public string n; public int col; public float rate, p, zone, speed, gain, loss; }
public class Species { public string n, top, bel, fin, pat, mk, mk2, ext = ""; public int r; public float lo, hi, len, hh; }

public static class Fish
{
    public static readonly Vector2 LAKE = new Vector2(30, 16), HUT = new Vector2(18.5f, 21);
    public const float RAD = 8;
    public const int BAG = 40;
    public static readonly Vector2 BOB = new Vector2(LAKE.x + 1.5f, LAKE.y + 1f); // out in the middle of the lake, well away from the pier

    // grass and undergrowth keep off the water and the hut
    public static bool Covers(float x, float z) { return hypot(x - LAKE.x, z - LAKE.y) < RAD + 2.2f || hypot(x - HUT.x, z - HUT.y) < 3; }

    static Rarity Ra(string n, int col, float rate, float p, float zone, float speed, float gain, float loss) { return new Rarity { n = n, col = col, rate = rate, p = p, zone = zone, speed = speed, gain = gain, loss = loss }; }
    public static readonly Rarity[] RAR = {
        Ra("Common",0xc9d2da,8,58,.30f,.55f,.30f,.12f), Ra("Uncommon",0x6fe58f,14,26,.25f,.75f,.26f,.14f), Ra("Rare",0x58b4ff,28,11,.20f,1,.22f,.16f),
        Ra("Epic",0xc07bff,60,4.2f,.16f,1.3f,.19f,.18f), Ra("Legendary",0xffb52e,140,.8f,.125f,1.65f,.17f,.2f) };

    static Species Sp(string n, int r, float lo, float hi, float len, float hh, string top, string bel, string fin, string pat, string mk, string mk2 = null, string ext = "")
    { return new Species { n = n, r = r, lo = lo, hi = hi, len = len, hh = hh, top = top, bel = bel, fin = fin, pat = pat, mk = mk, mk2 = mk2 ?? mk, ext = ext }; }
    public static readonly Species[] ALL = {
        Sp("Minnow",0,.05f,.3f,.24f,.26f,"#7f8d76","#dfe2cf","#cdbb9a","stripe","#4b5a4455"),
        Sp("Perch",0,.2f,1.2f,.36f,.34f,"#6f8a3a","#e8dca2","#d8662a","bands","#2b3912aa",null,"spike"),
        Sp("Roach",0,.2f,1,.34f,.3f,"#8da0ad","#f0f3f1","#e0553a","scales","#ffffff40"),
        Sp("Trout",1,.8f,3.5f,.56f,.24f,"#8a8f5a","#f2e9c9","#bba46a","spots","#2a1d12","#d83a2a"),
        Sp("Bream",1,1,4,.5f,.48f,"#a5895a","#f2e2b4","#6a5538","scales","#3a2c1a55"),
        Sp("Golden Carp",1,2,8,.66f,.34f,"#c8902c","#f6dc90","#e8b04a","scales","#7a521655",null,"whisk"),
        Sp("Pike",2,4,14,.98f,.2f,"#4e6d2c","#dedca0","#6c7d3c","bands","#d8d27a88",null,"snout"),
        Sp("Salmon",2,3,12,.88f,.27f,"#7d8fa0","#f4c4b0","#c27b64","spots","#1a1a22"),
        Sp("Catfish",2,5,18,.92f,.28f,"#4d4a46","#a9a090","#3a3835","spots","#2a2825",null,"whisk"),
        Sp("Golden Koi",3,6,20,.94f,.32f,"#ffa22b","#fff0d8","#ffd08a","patches","#e8382a","#ffffff"),
        Sp("Electric Eel",3,7,22,1.45f,.1f,"#27463a","#e2a42c","#4ad8ff","glowlines","#4af0ffcc",null,"glow"),
        Sp("Armoured Sturgeon",3,20,45,1.35f,.2f,"#56667a","#dcd8c8","#8a96a4","scales","#00000033",null,"spike,snout,whisk"),
        Sp("Dragon Koi",4,30,70,1.5f,.3f,"#d8221a","#ffcf70","#ff8a3a","patches","#ffb02a","#fff3c8","whisk,horn,crown,glow"),
        Sp("Abyss Angler",4,40,100,1.3f,.5f,"#10183a","#3a2a6a","#6a3ad8","spots","#6ae8ff",null,"lure,spike,glow"),
        Sp("Aurora Leviathan",4,60,120,1.7f,.28f,"#27c8d8","#d8a0ff","#8af0ff","glowlines","#ffffffaa",null,"crown,whisk,glow"),
        Sp("Golden Marlin",4,25,60,1.6f,.3f,"#ffc928","#fff4c0","#ffe070","scales","#b8861e66",null,"crown,glow"),
        Sp("Whale",0,4,12,.8f,.4f,"#3e3e48","#c9c9d4","#2a2a32","glowlines","#ff6a20dd",null,"glow") }; // the rare golden catch and the whale (Common difficulty, the fisherman has seen it before) (appended last so old saves keep their fish)
    const int GOLDEN_FISH = 15; public const int WHALE = 16;

    public static string Kg(float w) { return (w < 10 ? w.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : w.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)) + " kg"; }
    public static long Price(int i, float w) { return (long)Mathf.Max(1, Mathf.Round(w * RAR[ALL[i].r].rate * Rules.Boost())); }
    public static (int i, float w) Roll()
    {
        // every rod level makes each step up in rarity more likely; every repeat of a species makes it 20% less likely (down to 10%) so the missing ones come sooner
        int lv = Game.S.up["rod"]; var odds = new float[RAR.Length]; float sum = 0; var per = new int[RAR.Length];
        for (int k = 0; k < odds.Length; k++) sum += odds[k] = RAR[k].p * (1 + .15f * lv * k);
        for (int k = 0; k < ALL.Length; k++) if (k != GOLDEN_FISH && k != WHALE) per[ALL[k].r]++;
        var w8 = new float[ALL.Length]; float tot = 0;
        for (int k = 0; k < ALL.Length; k++)
        {
            float b = k == WHALE ? (State.Get(Game.S.dx, "whaleCaught") > 0 ? 0 : .01f) : k == GOLDEN_FISH ? .015f : .975f * odds[ALL[k].r] / sum / per[ALL[k].r];
            w8[k] = b * Mathf.Max(.1f, Mathf.Pow(.8f, State.Get(Game.S.fishDex, k.ToString()))); tot += w8[k];
        }
        float x = Random.value * tot; int i = 0; for (; i < ALL.Length - 1; i++) { x -= w8[i]; if (x < 0) break; }
        var f = ALL[i];
        if (i == WHALE) return (WHALE, Mathf.Round(f.lo + (f.hi - f.lo) * Random.value));
        if (i == GOLDEN_FISH) return (GOLDEN_FISH, Mathf.Round((f.lo + (f.hi - f.lo) * Mathf.Pow(Random.value, 1.6f)) * 10) / 10);
        float w = f.lo + (f.hi - f.lo) * Mathf.Pow(Random.value, 1.6f), q = w < 10 ? 100 : 10;
        return (i, Mathf.Round(w * q) / q);
    }

    // ---------- models: shared shapes, one material set per species
    public class Body { public Transform g, tail; public float L, H, W; }
    static Geo ball, cone3, cone4, cone5, cone6, cone8, bead, rod;
    static readonly Dictionary<int, Material[]> mats = new Dictionary<int, Material[]>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetFishCache() { mats.Clear(); } // a second Play without a domain reload must not reuse destroyed materials (they draw pink)
    static Material eyeW, eyeB, crownM, lureM;

    static Texture2D Skin(Species sp)
    {
        const int w = 256, h = 128; var p = new Painter(w, h);
        p.LinearRectV(0, h, 0, 0, w, h, new[] { 0f, .52f, .8f, 1f }, new[] { Painter.Hex(sp.top), Painter.Hex(sp.top), Painter.Hex(sp.bel), Painter.Hex(sp.bel) });
        Color mk = Painter.Hex(sp.mk), mk2 = Painter.Hex(sp.mk2);
        switch (sp.pat)
        {
            case "bands": for (float x = 0; x < w; x += w / 20f) p.FillRect(x, 0, w / 52f, h * .64f, mk); break;
            case "spots": for (int i = 0; i < 110; i++) { float r = rnd(1, 3); p.Ellipse(rnd(0, w), rnd(0, h * .7f), r, r, 0, i % 5 != 0 ? mk : mk2); } break;
            case "scales":
                for (int y = 0; y < h * .8f; y += 9) for (float x = (y / 9 % 2) * 6; x < w; x += 12)
                    { var path = new List<Vector2>(); for (int k = 0; k <= 6; k++) { float a = k / 6f * Mathf.PI; path.Add(new Vector2(x + Mathf.Cos(a) * 6, y + Mathf.Sin(a) * 6)); } p.Stroke(path, 1, mk); }
                break;
            case "patches": for (int i = 0; i < 26; i++) p.Ellipse(rnd(0, w), rnd(0, h * .65f), rnd(7, 21), rnd(5, 13), rnd(0, 3), i % 3 != 0 ? mk : mk2); break;
            case "stripe": p.FillRect(0, h * .45f, w, h * .07f, mk); for (int x = 0; x < w; x += 14) p.FillRect(x, h * .3f, 4, h * .1f, mk2); break;
            case "glowlines": for (float x = 0; x < w; x += w / 16f) p.FillRect(x, h * .2f, w / 64f, h * .5f, mk); break;
        }
        p.Mottle(new[] { 16, 64 }, .22f);
        return Tex.Make(p);
    }

    public static Body Make(int idx, float wt, Transform parent = null)
    {
        if (ball == null)
        {
            ball = Geo.Sphere(.5f, 24, 16); bead = Geo.Sphere(1, 10, 8); rod = Geo.Cylinder(1, .6f, 1, 5);
            cone3 = Geo.Cone(1, 1, 3); cone4 = Geo.Cone(1, 1, 4); cone5 = Geo.Cone(1, 1, 5); cone6 = Geo.Cone(1, 1, 6); cone8 = Geo.Cone(1, 1, 8);
            eyeW = M.Std(0xffffff, rough: .2f); eyeB = M.Std(0x050505, rough: .2f); crownM = M.Std(0xffc83a, metal: .8f, rough: .25f, emissive: 0x4a3000); lureM = M.Std(0xfff2a0, emissive: 0xffe070);
        }
        var sp = ALL[idx]; var ex = sp.ext; bool glows = ex.Contains("glow");
        if (!mats.TryGetValue(idx, out var m))
        {
            var tx = Skin(sp); var fin = Painter.Hex(sp.fin); var top = Painter.Hex(sp.top);
            var skin = glows ? M.Std(map: tx, rough: .3f, metal: .1f, emissive: 0xffffff, emissiveMap: tx, emissiveIntensity: .42f) : M.Std(map: tx, rough: .34f, metal: .14f);
            var fm = M.Std(Hx(fin), rough: .55f, doubleSide: true);
            mats[idx] = m = new[] { skin, fm, M.Std(Hx(top), rough: .4f) };
        }
        Material body = m[0], finM = m[1], nose = m[2];
        float t = sp.hi > sp.lo ? clamp((wt - sp.lo) / (sp.hi - sp.lo), 0, 1) : .5f, L = sp.len * (.72f + .56f * t), H = L * sp.hh, W = Mathf.Max(H * .55f, .035f);
        var g = Sc.Group(0, 0, 0, parent);
        Sc.Mesh(ball, body, g, false).Sc3(L, H, W);
        var tail = Sc.Group(-L * .45f, 0, 0, g);
        float tr = Mathf.Max(H * .72f, .03f);
        Sc.Mesh(cone3, finM, tail, false).At(-L * .14f, 0, 0).Rot(0, 0, -Mathf.PI / 2).Sc3(tr, L * .32f, tr * .2f);
        float dr = Mathf.Max(H * .3f, .02f);
        Sc.Mesh(cone4, finM, g, false).At(-L * .04f, H * .55f, 0).Sc3(dr, H * .55f, dr * .16f);
        float er = Mathf.Max(H * .09f, .011f);
        foreach (var s in new[] { -1, 1 })
        {
            Sc.Mesh(bead, finM, g, false).At(L * .2f, -H * .16f, s * W * .52f).Rot(s * .5f, 0, -.35f).Sc3(L * .1f, H * .04f, H * .2f);
            Sc.Mesh(bead, eyeW, g, false).At(L * .35f, H * .1f, s * W * .36f).Sc1(er);
            Sc.Mesh(bead, eyeB, g, false).At(L * .36f, H * .1f, s * (W * .36f + er * .55f)).Sc1(er * .6f);
        }
        if (ex.Contains("whisk")) foreach (var s in new[] { -1, 1 }) foreach (var k in new[] { 0, 1 })
                    Sc.Mesh(rod, finM, g, false).At(L * .52f, -H * .12f - k * H * .08f, s * W * .22f).Rot(s * .7f, 0, Mathf.PI / 2 + (k == 1 ? .3f : -.1f)).Sc3(.005f, L * .24f, .005f);
        if (ex.Contains("horn")) { float r = Mathf.Max(H * .09f, .012f); Sc.Mesh(cone6, finM, g, false).At(L * .42f, H * .5f, 0).Rot(0, 0, -1.15f).Sc3(r, L * .2f, r); }
        if (ex.Contains("crown")) for (int i = 0; i < 5; i++) { float r = Mathf.Max(H * .05f, .01f); Sc.Mesh(cone5, crownM, g, false).At(L * .3f, H * .5f + (2 - Mathf.Abs(i - 2)) * H * .04f, (i - 2) * W * .14f).Sc3(r, H * .3f, r); }
        if (ex.Contains("snout")) Sc.Mesh(cone8, nose, g, false).At(L * .58f, -H * .04f, 0).Rot(0, 0, -Mathf.PI / 2).Sc3(H * .26f, L * .2f, H * .2f);
        if (ex.Contains("spike")) for (int i = 0; i < 8; i++)
            {
                float x = L * (.32f - i * .085f), y = H * .5f * Mathf.Sqrt(Mathf.Max(.05f, 1 - Mathf.Pow(x / (L * .5f), 2))), r = Mathf.Max(H * .06f, .01f);
                Sc.Mesh(cone5, finM, g, false).At(x, y, 0).Rot(0, 0, .25f).Sc3(r, H * .3f, r);
            }
        if (ex.Contains("lure"))
        {
            Sc.Mesh(rod, eyeB, g, false).At(L * .38f, H * .7f, 0).Rot(0, 0, -.9f).Sc3(.006f, L * .34f, .006f);
            Sc.Mesh(bead, lureM, g, false).At(L * .52f, H * .9f, 0).Sc1(Mathf.Max(H * .08f, .015f));
        }
        return new Body { g = g, tail = tail, L = L, H = H, W = W };
    }
    static int Hx(Color c) { Color32 k = c; return k.r << 16 | k.g << 8 | k.b; }
}

// ---------- the lake, pier, fisherman's hut and the life in the water
public partial class Village
{
    Transform lake, bobber; Material water;
    class Jumper { public Fish.Body f; public float t, x, z, dx, dz, yaw; }
    readonly List<Jumper> jumpers = new List<Jumper>();
    float jumpT = 4, bobW;

    void Lake()
    {
        lake = Sc.Group(); W.baseObjs.Add(lake);
        float lx = Fish.LAKE.x, lz = Fish.LAKE.y, R_ = Fish.RAD; var beam = W.beam; var plank = W.plank;
        var sand = Sc.Mesh(Geo.Circle(R_ + 1.7f, 56).RotateX(-Mathf.PI / 2), M.Std(map: Tex.Cloth("#b3996a")), lake, false); sand.At(lx, .03f, lz);
        // flowing water (the world root is mirrored on Z, so the shader gets -z): drifting ripples, sun glints, a sky tint and a foam line at the shore (see Shaders/Water.shader)
        water = new Material(M.Sh("TT/Water")); water.SetVector("_Center", new Vector4(lx, -lz, 0, R_)); water.SetVector("_Flow", new Vector4(.35f, .12f, 0, 0));
        Sc.Mesh(Geo.Circle(R_, 56).RotateX(-Mathf.PI / 2), water, lake, false).At(lx, .07f, lz);
        var rock = Geo.Dodecahedron(1);
        for (int i = 0; i < 30; i++)
        {
            float a = i / 30f * TAU + rnd(-.08f, .08f), r = R_ + rnd(.1f, .9f);
            Sc.Mesh(rock, W.stoneWall, lake).At(lx + Mathf.Cos(a) * r, .12f, lz + Mathf.Sin(a) * r).Rot(rnd(0, 3), rnd(0, 3), 0).Sc3(rnd(.25f, .6f), rnd(.18f, .4f), rnd(.25f, .55f));
        }
        // reeds and lily pads, but not where the pier goes in
        var reed = M.Std(0x4d7a30); var cat = M.Std(0x5a3a22); var pad = M.Std(0x3f7a34); var lily = M.Std(0xff9ab8, rough: .5f);
        for (int i = 0; i < 34; i++)
        {
            float a = rnd(0, TAU); if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180)) < 23) continue;
            float r = R_ + rnd(-.5f, .7f), x = lx + Mathf.Cos(a) * r, z = lz + Mathf.Sin(a) * r;
            for (int k = 0; k < 3; k++)
            {
                float h = rnd(.9f, 1.6f), cx = x + rnd(-.2f, .2f), cz = z + rnd(-.2f, .2f);
                Sc.Cyl(.012f, .02f, h, reed, cx, h / 2, cz, lake, 6).Rot(rnd(-.12f, .12f), 0, rnd(-.12f, .12f));
                if (k == 0) Sc.Cyl(.03f, .03f, .22f, cat, cx, h + .02f, cz, lake, 6);
            }
        }
        for (int i = 0; i < 14; i++)
        {
            float a = rnd(0, TAU), r = rnd(1, R_ - 1.2f); if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180)) < 29 && r > R_ - 3.5f) continue;
            float x = lx + Mathf.Cos(a) * r, z = lz + Mathf.Sin(a) * r;
            Sc.Cyl(.32f, .32f, .012f, pad, x, .085f, z, lake, 14); if (i % 3 == 0) Sc.Ball(.07f, lily, x + .05f, .12f, z, lake);
        }
        // pier
        float px = lx - R_ + 1.8f;
        Sc.Box(5.4f, .1f, 1.7f, plank, px, .2f, lz, lake);
        foreach (var dz in new[] { -.75f, .75f }) foreach (var dx in new[] { -2.4f, -.8f, .8f, 2.4f }) Sc.Cyl(.07f, .08f, .5f, beam, px + dx, .02f, lz + dz, lake, 8);
        foreach (var dz in new[] { -.82f, .82f }) { Sc.Box(5.4f, .06f, .06f, beam, px, .85f, lz + dz, lake); foreach (var dx in new[] { -2.6f, 0, 2.6f }) Sc.Cyl(.05f, .05f, .7f, beam, px + dx, .55f, lz + dz, lake, 8); }
        Sc.Cyl(.06f, .07f, 1.7f, beam, px + 2.7f, 1, lz - .8f, lake); Sc.Box(.2f, .26f, .2f, W.glow, px + 2.7f, 1.95f, lz - .8f, lake); Sc.Cyl(.02f, .18f, .12f, W.black, px + 2.7f, 2.14f, lz - .8f, lake);
        bobber = Sc.Group(Fish.BOB.x, .09f, Fish.BOB.y, lake);
        Sc.Ball(.1f, M.Std(0xf4f0e6, rough: .4f), 0, 0, 0, bobber); Sc.Ball(.075f, M.Std(0xd8321f, rough: .4f), 0, .05f, 0, bobber); Sc.Cyl(.008f, .008f, .2f, W.black, 0, .2f, 0, bobber, 5);
        bobber.gameObject.SetActive(false);
        // the fisherman's hut: counter, awning, a rack of fish, barrels and himself
        float hx = Fish.HUT.x, hz = Fish.HUT.y; var hut = Sc.Group(hx, 0, hz, lake); var cloth = M.Std(map: Tex.Cloth("#2b5a6e"));
        Sc.Box(2.8f, .12f, .9f, plank, 0, .95f, .5f, hut); foreach (var s in new[] { -1, 1 }) Sc.Box(.14f, .95f, .8f, beam, s * 1.3f, .47f, .5f, hut);
        foreach (var s in new[] { -1, 1 }) foreach (var z in new[] { -1f, .9f }) Sc.Cyl(.08f, .09f, 2.6f, beam, s * 1.65f, 1.3f, z, hut, 8);
        Sc.Box(3.7f, .1f, 2.5f, cloth, 0, 2.68f, -.05f, hut).Rot(.12f, 0, 0);
        Sc.Box(3, .03f, .03f, beam, 0, 2.25f, -.9f, hut);
        var show = new[] { (0, 0f), (6, .7f), (7, 1.2f), (2, .3f), (3, .45f) };
        for (int k = 0; k < show.Length; k++)
        {
            var (i, t) = show[k]; var sp = Fish.ALL[i]; var f = Fish.Make(i, sp.lo + (sp.hi - sp.lo) * t, hut);
            f.g.Rot(0, 0, -Mathf.PI / 2).At(-1.2f + k * .6f, 2.2f - f.L * .5f, -.9f);
        }
        foreach (var s in new[] { -1, 1 }) Sc.Cyl(.25f, .22f, .42f, beam, s * 1.7f, .21f, 1.3f, hut, 12);
        BuildFisherman(hut);
        Kit.Board(hut, "WHENTOFISH", 0, 3.15f, 1.0f, .7f);

        STATIONS.Add(new Station { id = "fish", x = px + .3f, z = lz, r = 1.9f, n = "Fish in the lake" }); // out on the pier
        STATIONS.Add(new Station { id = "fsell", x = hx, z = hz + 1.9f, r = 3, n = "Whentofish: sell your fish" });
        var ringM = M.Basic(new Color(1, .82f, .25f, .35f), transparent: true);
        foreach (var q in STATIONS) if (q.id == "fish" || q.id == "fsell") Sc.Mesh(Geo.Ring(1.15f, 1.27f, 40), ringM, lake, false).Rot(-Mathf.PI / 2, 0, 0).At(q.x, .05f, q.z);
    }

    // the fisherman (Whentofish): a tall bald faceted head, huge staring eyes, purple shirt, orange apron, a pistol aimed at you and a big fish held up in the other hand
    void BuildFisherman(Transform hut)
    {
        var man = Sc.Group(.2f, 0, -.1f, hut); var skin = Kit.Flat(0xd6b088, .95f); var skinD = Kit.Flat(0xb8906a, .95f); var shirt = Kit.Flat(0x34348c, .9f); var apron = Kit.Flat(0xe8832a, .9f); var strap = Kit.Flat(0x2a2a44, .9f);
        var dark = Kit.Flat(0x14141a, .6f); var white = Kit.Flat(0xfafafc, .3f); var gun = Kit.Flat(0x2a2c34, .35f, .6f);
        System.Func<Geo, Material, Transform, Transform> Facet = (g, m, par) => Sc.Mesh(g.Flat(), m, par);   // flat shaded, low poly
        foreach (int sd in new[] { -1, 1 }) { Kit.Box(man, .2f, .85f, .22f, Kit.Flat(0x2a2a3a), sd * .14f, .43f, 0); Kit.Box(man, .2f, .1f, .32f, dark, sd * .14f, .05f, .05f); }
        Kit.Box(man, .62f, .62f, .34f, shirt, 0, 1.12f, 0);                                                                                 // purple shirt
        Kit.Box(man, .48f, .66f, .06f, apron, 0, .98f, .19f); Kit.Box(man, .48f, .34f, .06f, apron, 0, 1.4f, .19f);                          // orange apron with a bib
        foreach (int sd in new[] { -1, 1 }) { Kit.Box(man, .08f, .36f, .06f, strap, sd * .18f, 1.58f, .17f).Rot(0, 0, sd * -.18f); Kit.Box(man, .08f, .06f, .36f, strap, sd * .2f, 1.7f, 0); }
        Kit.Box(man, .15f, .26f, .15f, skin, 0, 1.58f, 0);                                                                                  // neck
        var head = Sc.Group(0, 1.98f, .02f, man); var hm = Facet(Geo.Sphere(.3f, 9, 7), skin, head); hm.Sc3(.82f, 1.5f, .82f);                // tall bald peanut head
        foreach (int sd in new[] { -1, 1 })
        {
            Facet(Geo.Sphere(.135f, 7, 5), white, head).At(sd * .115f, .12f, .21f); Facet(Geo.Sphere(.036f, 5, 4), dark, head).At(sd * .105f, .12f, .335f);    // huge round eyes, tiny pupils
            Kit.Box(head, .06f, .13f, .05f, skinD, sd * .245f, -.02f, 0);                                                                                      // ears
            Kit.Box(head, .13f, .02f, .03f, skinD, sd * .12f, .27f, .22f).Rot(0, 0, sd * -.15f);                                                              // heavy brows
        }
        Facet(Geo.Cone(.05f, .16f, 4), skinD, head).At(0, -.04f, .27f).Rot(1.7f, 0, 0);                                                                       // nose
        Kit.Box(head, .2f, .035f, .03f, Kit.Flat(0x4a1818), 0, -.2f, .21f); Kit.Box(head, .15f, .022f, .03f, white, 0, -.18f, .22f);                       // gritted teeth
        // right arm: pistol pointed straight at whoever comes to sell
        var ar = Sc.Group(-.38f, 1.4f, 0, man); ar.Rot(-1.45f, 0, .08f); Kit.Box(ar, .17f, .38f, .17f, shirt, 0, -.19f, 0); var fo = Sc.Group(0, -.38f, 0, ar); Kit.Box(fo, .15f, .34f, .15f, shirt, 0, -.17f, 0); Kit.Box(fo, .12f, .13f, .12f, skin, 0, -.4f, 0);
        Kit.Box(fo, .055f, .3f, .075f, gun, 0, -.55f, .04f); Kit.Box(fo, .05f, .075f, .15f, gun, 0, -.46f, -.06f); Kit.Box(fo, .02f, .02f, .02f, dark, 0, -.7f, .06f);
        // left arm: lifts a big fish up beside his head
        var al = Sc.Group(.38f, 1.4f, 0, man); al.Rot(0, 0, 2.0f); Kit.Box(al, .17f, .38f, .17f, shirt, 0, -.19f, 0); var fl = Sc.Group(0, -.38f, 0, al); fl.Rot(0, 0, 1.0f); Kit.Box(fl, .15f, .34f, .15f, shirt, 0, -.17f, 0); Kit.Box(fl, .13f, .13f, .13f, skin, 0, -.4f, 0);
        var fish = Sc.Group(.8f, 1.95f, .12f, man); fish.Rot(0, 0, -.12f); var tan = Kit.Flat(0xb8a07c, .8f); var tanD = Kit.Flat(0x6a5a46, .8f);
        Facet(Geo.Sphere(.4f, 9, 7), tan, fish).Sc3(.24f, 1, .42f); Facet(Geo.Cone(.07f, .34f, 5), tan, fish).At(0, .55f, 0);                              // long body and pointed snout
        Kit.Box(fish, .04f, .24f, .22f, tanD, 0, -.5f, 0).Rot(0, 0, .5f); Kit.Box(fish, .04f, .24f, .22f, tanD, 0, -.5f, 0).Rot(0, 0, -.5f);               // forked tail
        Kit.Box(fish, .03f, .3f, .16f, tanD, .08f, .05f, .1f).Rot(0, 0, -.4f); Facet(Geo.Sphere(.03f, 5, 4), dark, fish).At(.07f, .36f, .15f);              // fin and eye
    }

    void Splash(float x, float z, float size) { FX.I.Wave(x, z, 0xffffff, size); Game.I.Sfx("splash"); }

    // shimmering water, the bobber and fish jumping now and then
    void LakeTick(float dt)
    {
        if (Game.realm != "base") { foreach (var j in jumpers) UnityEngine.Object.Destroy(j.f.g.gameObject); jumpers.Clear(); bobber.Vis(false); return; }
        float clock = Game.clock;
        var fg = Game.fishing; bobber.Vis(fg != null && fg.bobOn);
        if (fg != null)
        {
            bool bite = fg.bite; bobW -= dt; bobber.localPosition = fg.bob;
            if (bobW <= 0 && fg.bobOn && fg.tc >= 1.45f) { bobW = bite ? .45f : 1.7f; FX.I.Wave(Fish.BOB.x, Fish.BOB.y, 0xcfeaff, bite ? 1.1f : .7f); }
        }
        var me = Game.me;
        if (!Game.menu && Game.cine == null && hypot(me.x - Fish.LAKE.x, me.z - Fish.LAKE.y) < 40 && (jumpT -= dt) <= 0)
        {
            jumpT = rnd(3.5f, 9); int i = new[] { 0, 1, 3, 5 }[UnityEngine.Random.Range(0, 4)]; var sp = Fish.ALL[i];
            float a = rnd(0, TAU), r = rnd(0, Fish.RAD - 3.2f), da = rnd(0, TAU);
            var j = new Jumper { f = Fish.Make(i, rnd(sp.lo, sp.hi), lake), x = Fish.LAKE.x + Mathf.Cos(a) * r, z = Fish.LAKE.y + Mathf.Sin(a) * r, dx = Mathf.Cos(da) * 2.4f, dz = Mathf.Sin(da) * 2.4f, yaw = -da };
            jumpers.Add(j); Splash(j.x, j.z, 1.3f);
        }
        for (int i = jumpers.Count - 1; i >= 0; i--)
        {
            var j = jumpers[i]; j.t += dt / 1.15f; float u = Mathf.Min(1, j.t);
            j.f.g.At(j.x + j.dx * u, .1f + Mathf.Sin(u * Mathf.PI) * 1.15f, j.z + j.dz * u).Rot(0, j.yaw, .85f * Mathf.Cos(u * Mathf.PI));
            j.f.tail.RotY(Mathf.Sin(j.t * 30) * .5f);
            if (j.t >= 1) { Splash(j.x + j.dx, j.z + j.dz, 1.5f); UnityEngine.Object.Destroy(j.f.g.gameObject); jumpers.RemoveAt(i); }
        }
    }
}

// ---------- the cast, the mini game, the fish flying in, the catch close-up and the fisherman's shop
public partial class Game
{
    // t: wait for a bite; tc: time since the cast began; reel: time since the fish was hooked (-1 = not yet)
    public class Angling { public bool bite, bobOn; public float t, tc, reel = -1, pos = .15f, vel, zc = .5f, zt = .5f, rt, prog = .3f, age, w; public int i; public Vector3 bob; public bool was, hooked, missed; public float on, click; public int combo, mile; }
    public static Angling fishing;
    const float CAST_END = 1.45f, REEL_END = .85f;

    // you, the rod and the line while fishing; the camera stands behind your shoulder
    class Angler { public Hero.Rig av; public Transform rod, line; public Fish.Body fish; public Vector2 at, f, right; public float hh; public Vector3 camFrom, lookFrom, camTo, lookTo, look; public bool cast, splashed; }
    // the Better fishing rod upgrade: a wider green zone, a quicker bite and a quicker catch
    static float Zone(Rarity r) { return r.zone * (1 + .1f * S.up["rod"]); }
    Angler angler; Vector3 fishCamP; Quaternion fishCamQ;
    static Geo rodGeo, lineGeo; static Material rodM, lineM, reelM;

    class CatchShot { public Hero.Rig av; public Fish.Body fish; public Species sp; public Vector2 at, f; public Vector3 look0; public float a0, a1, r1, y1, scale, hh; public bool pop; public string title; }
    CatchShot shot;

    public void StartFishing()
    {
        if (fishing != null || cine != null) return;
        if (S.fish.Count >= Fish.BAG) { HUD.Toast("Your fish bucket is full. Sell your fish to Whentofish first.", 3); Sfx("deny"); return; }
        fishing = new Angling { t = rnd(1.6f, 4) * (1 - .08f * S.up["rod"]) }; menu = true;
        me.vx = me.vz = 0; FaceTo(Fish.BOB.x, Fish.BOB.y); me.pitch = -.2f; me.swing = 0; MakeAngler(); Sfx("step");
    }
    public void StopFishing() { fishing = null; DropAngler(); }

    void MakeAngler()
    {
        if (rodGeo == null)
        {
            rodGeo = Geo.Cylinder(.35f, 1, 1, 6); lineGeo = Geo.Cylinder(1, 1, 1, 4);
            rodM = M.Std(0x8a5a2c, rough: .6f); lineM = M.Std(0xf4efe2, rough: .5f, emissive: 0x555555); reelM = M.Std(0xaab2b8, metal: .8f, rough: .3f);
        }
        var f = new Vector2(-Mathf.Sin(me.yaw), -Mathf.Cos(me.yaw)); var right = new Vector2(Mathf.Cos(me.yaw), -Mathf.Sin(me.yaw)); float hh = HeroH();
        var av = Hero.Make(S.ch ?? new Dictionary<string, object>(), null); foreach (var t in av.tools) t.Vis(false);
        av.root.At(me.x, 0, me.z).RotY(Mathf.Atan2(f.x, f.y)); av.root.Sc1(hh);
        // the rod: a tapering pole along +z from the hand, with a cork grip and a small reel
        var rod = Sc.Group(0, 0, 0, av.root);
        Sc.Mesh(rodGeo, rodM, rod, false).At(0, 0, .95f).Rot(Mathf.PI / 2, 0, 0).Sc3(.028f, 2.3f, .028f);
        Sc.Mesh(rodGeo, lineM, rod, false).At(0, 0, -.06f).Rot(Mathf.PI / 2, 0, 0).Sc3(.04f, .24f, .04f);
        Sc.Mesh(lineGeo, reelM, rod, false).At(0, -.075f, .18f).Rot(0, 0, Mathf.PI / 2).Sc3(.06f, .05f, .06f);
        var line = Sc.Mesh(lineGeo, lineM, null, false); line.Vis(false);
        var at = new Vector2(me.x, me.z); Vector3 Off_(float ahead, float side, float up) { return V(at.x + f.x * ahead + right.x * side, up, at.y + f.y * ahead + right.y * side); }
        var eye = V(me.x, 1.7f * hh + me.y, me.z);
        angler = new Angler { av = av, rod = rod, line = line, at = at, f = f, right = right, hh = hh,
            camFrom = eye, lookFrom = eye + V(f.x * 4, -.8f, f.y * 4), camTo = Off_(-2.7f, -1.7f, 2.7f), lookTo = Off_(5f, 2.2f, .7f) };
        angler.look = angler.lookFrom; fishCamP = camP; fishCamQ = camQ;
    }
    void DropAngler()
    {
        if (angler == null) return;
        if (angler.av != null) Destroy(angler.av.root.gameObject); // takes the rod and the fish with it
        Destroy(angler.line.gameObject); angler = null;
    }

    static float Smooth(float a, float b, float t) { float u = clamp((t - a) / (b - a), 0, 1); return u * u * (3 - 2 * u); }
    // where a point of the hero's own space is in the world
    Vector3 FromHero(Angler a, Vector3 p) { return a.av.root.localPosition + a.av.root.localRotation * (p * a.hh); }
    Vector3 ToHero(Angler a, Vector3 p) { return Quaternion.Inverse(a.av.root.localRotation) * (p - a.av.root.localPosition) / a.hh; }

    // sets the arms and the rod (lift in radians above straight ahead); returns the rod tip in the world
    Vector3 Pose(Angler a, float arm, float lift)
    {
        a.av.armR.localRotation = R.EulerXYZ(arm, 0, -.08f); a.av.armL.localRotation = R.EulerXYZ(arm * .75f, 0, .08f);
        var hand = a.av.armR.localPosition + a.av.armR.localRotation * V(0, -.67f, 0);
        a.rod.localPosition = hand; a.rod.localRotation = R.EulerXYZ(-lift, 0, 0);
        return FromHero(a, hand + a.rod.localRotation * V(0, 0, 2.1f));
    }
    void Line(Angler a, Vector3 from, Vector3 to)
    {
        var d = to - from; float len = d.magnitude; a.line.Vis(len > .05f);
        a.line.localPosition = (from + to) * .5f; a.line.localRotation = Quaternion.FromToRotation(Vector3.up, d / Mathf.Max(.001f, len)); a.line.localScale = V(.006f, len, .006f);
    }
    void FishCam(Vector3 p, Vector3 look)
    {
        var d = look - p; if (d.sqrMagnitude < 1e-6f) return;
        fishCamP = p; fishCamQ = Quaternion.LookRotation(-d.normalized, Vector3.up);
    }

    void FishTick(float dt)
    {
        var g = fishing; var a = angler; if (g == null || a == null) return; me.vx = me.vz = 0;
        float into = Smooth(0, .5f, g.tc += dt); var cam_ = Vector3.Lerp(a.camFrom, a.camTo, into); a.look = Vector3.Lerp(a.lookFrom, a.lookTo, into);
        if (g.reel >= 0) { ReelTick(g, a, dt, cam_); return; }
        var water = V(Fish.BOB.x, .09f, Fish.BOB.y);

        if (g.tc < CAST_END)
        {   // swing the rod back over the shoulder, flick it forward and let the bobber fly
            float back = Smooth(.05f, .5f, g.tc), flick = Smooth(.55f, .72f, g.tc);
            var tip = Pose(a, Mathf.Lerp(Mathf.Lerp(-.8f, -2.9f, back), -1.15f, flick), Mathf.Lerp(Mathf.Lerp(.6f, 2.3f, back), .25f, flick));
            if (!a.cast && g.tc > .62f) { a.cast = true; Sfx("hookThrow"); }
            float u = clamp((g.tc - .64f) / (CAST_END - .64f), 0, 1);
            g.bobOn = true; g.bob = a.cast ? Vector3.Lerp(tip, water, u) + V(0, Mathf.Sin(u * Mathf.PI) * 2.8f, 0) : tip + V(0, -.25f, 0);
            Line(a, tip, g.bob); FishCam(cam_, a.look); return;
        }
        if (!a.splashed) { a.splashed = true; Sfx("splash"); fx.Wave(Fish.BOB.x, Fish.BOB.y, 0xffffff, 1.3f); fx.Burst(Fish.BOB.x, .15f, Fish.BOB.y, fx.sparkMat, 8, 1.5f); }

        float shake = g.bite ? Mathf.Sin(clock * 23) * .07f : Mathf.Sin(clock * 1.7f) * .02f;
        var end = Pose(a, -1.15f + shake * .6f, (g.bite ? .12f : .38f) + shake);
        g.bob = water + V(0, Mathf.Sin(clock * 2.4f) * .012f - (g.bite ? .04f + Mathf.Abs(Mathf.Sin(clock * 13)) * .07f : 0), 0);
        Line(a, end, g.bob); FishCam(cam_, a.look);

        if (!g.bite)
        {
            if ((g.t -= dt) > 0) return;
            var q = Fish.Roll(); g.i = q.i; g.w = q.w; g.bite = true; g.rt = 0; Sfx("splash"); Sfx("power"); Sfx("perfect", 2); HUD.Flash(.18f);
            fx.Wave(Fish.BOB.x, Fish.BOB.y, Fish.RAR[Fish.ALL[g.i].r].col, 2); fx.Burst(Fish.BOB.x, .2f, Fish.BOB.y, fx.sparkMat, 14, 2.5f); return;
        }
        var R_ = Fish.RAR[Fish.ALL[g.i].r]; g.age += dt;
        bool hold = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W), down = Input.GetKey(KeyCode.S);
        g.vel = clamp(g.vel + (hold ? 3.6f : down ? -4.6f : -2.7f) * dt, -1.5f, 1.7f); g.pos += g.vel * dt;
        if (g.pos < 0) { g.pos = 0; g.vel = Mathf.Max(0, -g.vel * .3f); }
        if (g.pos > 1) { g.pos = 1; g.vel = Mathf.Min(0, -g.vel * .3f); }
        if ((g.rt -= dt) <= 0) { g.zt = rnd(Zone(R_) / 2, 1 - Zone(R_) / 2); g.rt = rnd(.45f, 1.3f) / R_.speed; }
        g.zc = Mathf.MoveTowards(g.zc, g.zt, .42f * R_.speed * dt);
        bool on = Mathf.Abs(g.pos - g.zc) <= Zone(R_) / 2;
        g.prog = clamp(g.prog + (on ? R_.gain * (1 + .12f * S.up["rod"]) : -R_.loss) * dt, 0, 1);
        FishJuice(g, on, hold || down, Painter.Hex(R_.col), dt);
        if (g.prog >= 1) { FishCheer(g); Landed(g); }
        else if (g.prog <= 0 && g.age > .8f) { StopFishing(); HUD.Toast("The fish got away...", 2.5f); Sfx("deny"); }
    }

    // the catch is yours from this moment, even if the animation is skipped
    void Landed(Angling g)
    {
        S.fish.Add(new Vector2(g.i, g.w)); S.fishN++;
        string k = g.i.ToString(); S.fishDex[k] = State.Get(S.fishDex, k) + 1; if (g.i == Fish.WHALE) S.dx["whaleCaught"] = 1; // the whale is a one-time catch until the next rebirth or hard reset
        S.fishBest[k] = Mathf.Max(State.Get(S.fishBest, k), Mathf.RoundToInt(g.w * 100));
        S.Save();
        g.reel = 0; g.bobOn = false;
        var a = angler; a.fish = Fish.Make(g.i, g.w, a.av.root); a.fish.g.Vis(false);
        Sfx("splash"); Sfx("hookHit"); fx.Wave(Fish.BOB.x, Fish.BOB.y, 0xffffff, 2.2f); fx.Burst(Fish.BOB.x, .3f, Fish.BOB.y, fx.sparkMat, 24, 3.5f); fx.Dust(Fish.BOB.x, .2f, Fish.BOB.y, 8, 0xcfeaff, 1, .6f);
    }

    // a hard pull on the rod and the fish shoots out of the lake into your hands
    void ReelTick(Angling g, Angler a, float dt, Vector3 cam_)
    {
        g.reel += dt; float yank = Smooth(0, .18f, g.reel), grab = Smooth(.5f, REEL_END, g.reel);
        var tip = Pose(a, Mathf.Lerp(Mathf.Lerp(-1.15f, -2.3f, yank), -1.5f, grab), Mathf.Lerp(.2f, 1.5f, yank));
        float u = clamp((g.reel - .08f) / (REEL_END - .16f), 0, 1), k = u * u * (1.6f - .6f * u); // slow out of the water, then fast
        var from = ToHero(a, V(Fish.BOB.x, .1f, Fish.BOB.y)); var to = V(0, 1.44f, .68f);
        var p = Vector3.Lerp(from, to, k) + V(0, Mathf.Sin(k * Mathf.PI) * 1.9f, 0);
        var body = a.fish; body.g.Vis(g.reel > .08f); body.g.localPosition = p;
        body.g.Rot(0, Mathf.Sin(u * 9) * .3f * (1 - u), (1 - u) * (1 - u) * 7); body.g.Sc1(Mathf.Min(1, 1.2f / body.L)); body.tail.RotY(Mathf.Sin(g.reel * 40) * .6f);
        var world = FromHero(a, p);
        if (u < 1) { Line(a, tip, world); if (Random.value < dt * 40) fx.Burst(world.x, world.y, world.z, fx.sparkMat, 2, 1); } else a.line.Vis(false);
        a.rod.Vis(g.reel < .66f);
        FishCam(cam_, Vector3.Lerp(a.look, world, .45f * Mathf.Sin(u * Mathf.PI) + .25f * u));
        if (g.reel >= REEL_END) StartCatch(g.i, g.w);
    }

    // the camera swings round, as for a guardian, to a close-up of you holding the fish
    void StartCatch(int idx, float w)
    {
        var a = angler; var sp = Fish.ALL[idx]; var at = a.at; var f = a.f; float hh = a.hh;
        a.rod.Vis(false); var body = a.fish; float scale = Mathf.Min(1, 1.2f / body.L);
        var look = fishCamP - (fishCamQ * Vector3.forward) * 4; // CamLook turns the camera the other way round
        shot = new CatchShot { av = a.av, fish = body, sp = sp, at = at, f = f, a0 = Mathf.Atan2(fishCamP.x - at.x, fishCamP.z - at.y), a1 = Mathf.Atan2(f.x, f.y),
            r1 = hypot(fishCamP.x - at.x, fishCamP.z - at.y), y1 = fishCamP.y, look0 = look, scale = scale, hh = hh, title = sp.n + " · " + Fish.Kg(w) };
        cine = new Cine { dur = 5.2f, fish = true, camPos = fishCamP, camRot = fishCamQ };
        a.av = null; DropAngler(); fishing = null; // the shot owns the hero now
        fx.Flare(at.x + f.x * .68f * hh, 1.44f * hh, at.y + f.y * .68f * hh, 0xffffff, 1.2f, .25f); Sfx("collect"); Sfx("creak");
    }

    public string CatchTitle { get { return shot != null ? shot.title : ""; } }
    public string CatchRank { get { return shot != null ? Fish.RAR[shot.sp.r].n + " catch" : ""; } }
    public Color CatchColor { get { return shot != null ? Painter.Hex(Fish.RAR[shot.sp.r].col) : Color.white; } }
    void CatchEnd() { if (shot != null) Destroy(shot.av.root.gameObject); shot = null; }

    void CatchTick(float dt)
    {
        var c = cine; var s = shot; if (c == null || !c.fish || s == null || menu) return;
        c.t += dt; me.inv = 1; me.vx = me.vz = 0;
        float u = Mathf.Min(1, c.t / c.dur), e = Smooth(0, 2, c.t),
              a = s.a0 + Mathf.DeltaAngle(s.a0 * Mathf.Rad2Deg, s.a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad * e + (c.t > 2 ? Mathf.Sin((c.t - 2) * .9f) * .22f : 0),
              rr = Mathf.Lerp(s.r1, 2 - .15f * Mathf.Min(1, Mathf.Max(0, c.t - 2) / 3), e), cy = Mathf.Lerp(s.y1, 1.65f * s.hh, e), shake = c.t > 1.2f && c.t < 1.55f ? .03f : 0;
        float hop = Mathf.Max(0, 1 - c.t / .45f); // the fish settles into your hands
        s.fish.g.Sc1(s.scale * (1 + Mathf.Sin(c.t * 22) * .16f * hop));
        s.fish.g.At(0, 1.44f + Mathf.Sin(c.t * 3) * .025f, .68f).Rot(0, 0, Mathf.Sin(c.t * 7) * .1f * (1 - u * .6f));
        s.fish.tail.RotY(Mathf.Sin(c.t * 15) * .55f * (1 - u * .7f));
        float arm = -1.5f + Mathf.Sin(c.t * 3) * .04f + Mathf.Sin(c.t * 14) * .18f * hop; s.av.armL.localRotation = R.EulerXYZ(arm, 0, .1f); s.av.armR.localRotation = R.EulerXYZ(arm, 0, -.1f);
        var R_ = Fish.RAR[s.sp.r]; float px = s.at.x + s.f.x * .68f * s.hh, pz = s.at.y + s.f.y * .68f * s.hh, py = 1.44f * s.hh;
        if (!s.pop && c.t > 1.2f)
        {
            s.pop = true; c.ttlT = 0; Sfx("crash", .4f); Sfx("power"); fx.Flare(px, py, pz, R_.col, 2 + s.sp.r * .8f, .5f); fx.Wave(s.at.x, s.at.y, R_.col, 2.5f + s.sp.r);
            fx.Burst(px, py, pz, fx.sparkMat, 10 + s.sp.r * 6, 3); fx.Dust(s.at.x, .3f, s.at.y, 6, 0xcfe4f0, 1.2f, 1.2f); HUD.Flash(.35f);
        }
        if (c.ttlT >= 0) c.ttlT += dt;
        if (s.pop && Random.value < dt * (4 + s.sp.r * 3)) fx.Burst(px + rnd(-.5f, .5f), py + rnd(-.3f, .5f), pz + rnd(-.5f, .5f), fx.sparkMat, 2, 1.2f);
        var target = Vector3.Lerp(s.look0, V(s.at.x + s.f.x * .3f, 1.55f * s.hh, s.at.y + s.f.y * .3f), e);
        CamLook(V(s.at.x + Mathf.Sin(a) * rr + Mathf.Sin(c.t * 53) * shake, cy + Mathf.Sin(c.t * 61) * shake, s.at.y + Mathf.Cos(a) * rr), target);
        if (c.t >= c.dur) { var sp = s.sp; var title = s.title; EndCine(); HUD.Toast("Caught: " + title + " (" + Fish.RAR[sp.r].n + ") - sell it to Whentofish", 4); if (sp == Fish.ALL[Fish.WHALE]) { ez = new Ez { kind = 4, dur = 5f }; ezSub = ""; Sfx("creak"); } }
    }

    // ---------- the mini game's card: where it sits (screen units), shared by the drawing and the sparks
    static Rect FishCard() { float h = Mathf.Min(360, UI.H * .58f); return new Rect(UI.W * .69f, (UI.H - h) / 2, 148, h); }
    static Rect FishTrack(Rect c) { return new Rect(c.x + 16, c.y + 42, 66, c.height - 58); }

    // a handful of sparks flying out of a point of the screen
    static void Sparks(float x, float y, Color c, int n, float spread)
    {
        for (int i = 0; i < n; i++) HUD.Floater(Random.value < .5f ? "✦" : "●", c, x + Random.Range(-6f, 6f), y + Random.Range(-6f, 6f), Random.Range(9f, 17f), Random.Range(-spread, spread * .6f), Random.Range(380f, 700f), Random.Range(-spread, spread));
    }

    // sounds, splashes and sparks that reward keeping the cursor on the green zone
    void FishJuice(Angling g, bool on, bool hold, Color col, float dt)
    {
        var card = FishCard(); var tr = FishTrack(card); float cy = tr.y + (1 - g.pos) * (tr.height - 14) + 7;
        if (on)
        {
            if (!g.was) { Sfx("tick"); g.hooked = true; Sparks(tr.center.x, cy, Hex("#b6ffc8"), 6, 60); }
            g.on += dt;
            if (g.on >= .6f * (g.combo + 1))
            {
                g.combo++; Sfx("collect", g.combo);
                HUD.Floater("x" + (g.combo + 1), Color.Lerp(Color.white, col, .5f), card.x - 26, cy, 18 + Mathf.Min(12, g.combo * 2), -60, 700);
                Sparks(tr.center.x, cy, col, 4 + Mathf.Min(8, g.combo), 80); fx.Wave(Fish.BOB.x, Fish.BOB.y, Fish.RAR[Fish.ALL[g.i].r].col, .8f + Mathf.Min(1.2f, g.combo * .15f));
            }
            if (Random.value < dt * 14) Sparks(tr.center.x + Random.Range(-28f, 28f), cy, Hex("#fff3a8"), 1, 40);
            if (Random.value < dt * 7) fx.Burst(Fish.BOB.x, .15f, Fish.BOB.y, fx.sparkMat, 3, 1.4f);
        }
        else
        {
            if (g.was) { Sfx("deny"); if (g.combo > 0) HUD.Floater("combo lost", Hex("#ff8a7a"), card.x - 40, cy, 14, 30, 600); }
            g.on = 0; g.combo = 0;
            if (g.hooked) g.missed = true;
        }
        g.was = on;
        if ((g.click -= dt) <= 0 && (on || hold)) { g.click = on ? .085f : .17f; Sfx("reel"); }
        if (g.mile < 3 && g.prog >= .25f * (g.mile + 2)) g.mile++; // the first quarter is where you start
        else return;
        Sfx("bonus", g.mile * 2); HUD.Flash(.1f); HUD.Floater(g.mile == 3 ? "Almost!" : g.mile == 2 ? "Great!" : "Nice!", Hex("#ffd23f"), card.center.x, card.y - 14, 22, -40, 800);
        fx.Dust(Fish.BOB.x, .2f, Fish.BOB.y, 5, 0xcfeaff, .7f, .5f);
    }

    void FishCheer(Angling g)
    {
        var R_ = Fish.RAR[Fish.ALL[g.i].r]; var col = Painter.Hex(R_.col); var card = FishCard(); int r = Fish.ALL[g.i].r;
        HUD.Flash(.3f + r * .08f); Sfx(r >= 2 ? "jackpot" : "achieve");
        Sparks(card.center.x, card.center.y, col, 22 + r * 6, 220); Sparks(UI.W / 2, UI.H * .4f, Hex("#fff3a8"), 14, 240);
        HUD.Floater("CAUGHT!", col, UI.W / 2, UI.H * .34f, 38 + r * 4, -50, 1100);
        if (!g.missed) { HUD.Floater("PERFECT!", Hex("#ffd23f"), UI.W / 2, UI.H * .44f, 30, -40, 1300); Sfx("perfect", 4); }
    }

    // ---------- drawing (called from the HUD)
    public void DrawFishing()
    {
        var g = fishing; var cream = Hex("#ffe9bd");
        if (g.reel >= 0) return; // the fish is on its way: nothing on screen but the throw
        float time = Time.unscaledTime;
        Text(new Rect(0, UI.H * .9f, UI.W, 20), "Esc to stop", 14, cream, true, TextAnchor.MiddleCenter, false, false, true);
        if (!g.bite)
        {
            Text(new Rect(0, UI.H * .13f, UI.W, 30), g.tc < CAST_END ? "Casting..." : "Waiting for a bite" + new string('.', 1 + (int)(time * 2.5f) % 3), 22, cream, true, TextAnchor.MiddleCenter, false, true, true);
            return;
        }
        var R_ = Fish.RAR[Fish.ALL[g.i].r]; var col = Painter.Hex(R_.col);
        float zone = Zone(R_), pop = Mathf.Max(0, 1 - g.age / .35f), beat = .5f + .5f * Mathf.Sin(time * 11);
        bool on = Mathf.Abs(g.pos - g.zc) <= zone / 2;
        Text(new Rect(0, UI.H * .12f, UI.W, 50), "A BITE!", 34 + pop * 20 + beat * 2, Color.Lerp(Color.white, col, beat), true, TextAnchor.MiddleCenter, false, true, true);
        Text(new Rect(20, UI.H * .12f + 52, UI.W - 40, 22), "Hold the mouse, Space or W to go up, S to go down", 15, cream, true, TextAnchor.MiddleCenter, false, false, true);

        // the card slides in, and trembles while the fish is pulling away
        var card = FishCard(); card.x += pop * pop * 80 + (on || g.age < .8f ? 0 : Mathf.Sin(time * 47) * 2.5f);
        Box(new Rect(card.x - 5, card.y - 5, card.width + 10, card.height + 10), A(col, on ? .18f + .16f * beat : .08f), 22);
        Panel(card, Hex("#0d1620e6"), col, 18, on ? 3 : 2);
        Text(new Rect(card.x, card.y + 10, card.width, 24), g.combo > 0 ? "COMBO x" + (g.combo + 1) : on ? "Hold it!" : "Catch it!", g.combo > 0 ? 17 + Mathf.Min(5, g.combo) : 15, on ? Hex("#b6ffc8") : cream, true, TextAnchor.MiddleCenter, false, false, true);

        var tr = FishTrack(card); Grad(tr, Hex("#2b78a8"), Hex("#081c30"), 12);
        for (int i = 0; i < 9; i++) { float u = Mathf.Repeat(time * (.12f + i * .017f) + i * .37f, 1), d = 3 + i % 3 * 2; Box(new Rect(tr.x + 6 + Mathf.Repeat(i * 23.7f, tr.width - 16) + Mathf.Sin(time * 2 + i) * 3, tr.yMax - 8 - u * (tr.height - 16), d, d), A(Color.white, .22f), d / 2); }
        var z = new Rect(tr.x, tr.y + (1 - g.zc - zone / 2) * tr.height, tr.width, zone * tr.height);
        if (on) Box(new Rect(z.x - 4, z.y - 4, z.width + 8, z.height + 8), A(Hex("#6aff96"), .2f + .2f * beat), 12);
        Grad(z, Hex(on ? "#7dffa4dd" : "#3fe06a77"), Hex(on ? "#22b455dd" : "#1f8a4477"), 9); Border(z, Hex("#c8ffd8"), 2, 9);
        float fs = Mathf.Min(38, z.height); Icon(new Rect(z.center.x - fs / 2 + Mathf.Sin(time * 7) * 5, z.center.y - fs / 2, fs, fs), "fish");
        var cur = new Rect(tr.x - 5, tr.y + (1 - g.pos) * (tr.height - 14), tr.width + 10, 14);
        Box(new Rect(cur.x - 3, cur.y - 3, cur.width + 6, cur.height + 6), A(on ? Hex("#fff3a8") : Color.white, on ? .45f : .18f), 10);
        Box(cur, on ? Hex("#ffe35a") : Color.white, 7); Box(new Rect(cur.x + 8, cur.y + 3, cur.width - 16, 3), A(Color.white, .8f), 2);

        var pr = new Rect(tr.xMax + 16, tr.y, 34, tr.height); Box(pr, Hex("#000000aa"), 12);
        var pc = g.prog < .5f ? Color.Lerp(Hex("#ff5a3f"), Hex("#ffd23f"), g.prog * 2) : Color.Lerp(Hex("#ffd23f"), Hex("#5dff7a"), g.prog * 2 - 1);
        var fill = new Rect(pr.x + 3, pr.yMax - 3 - (pr.height - 6) * g.prog, pr.width - 6, (pr.height - 6) * g.prog);
        Grad(fill, Color.Lerp(pc, Color.white, .35f), pc, 9);
        if (fill.height > 6) Box(new Rect(fill.x, fill.y, fill.width, 4), A(Color.white, .5f + .4f * beat), 2);
        for (int i = 1; i < 4; i++) Box(new Rect(pr.x + 4, pr.yMax - 3 - (pr.height - 6) * i / 4f, pr.width - 8, 2), A(Color.white, .3f));
        Text(new Rect(pr.x - 6, pr.yMax - pr.height / 2 - 10, pr.width + 12, 20), Mathf.RoundToInt(g.prog * 100) + "%", 13, Color.white, true, TextAnchor.MiddleCenter, false, false, true);
    }
}

public static partial class Menu
{
    static void Sell(int rarity)
    {
        long c = 0; int n = 0;
        S.fish.RemoveAll(q => { int i = (int)q.x; if (rarity >= 0 && Fish.ALL[i].r != rarity) return false; c += Fish.Price(i, q.y); n++; return true; });
        if (n == 0) return;
        Game.Earn(c); HUD.Toast("Sold " + n + " fish for " + Rules.N(c) + " gold", 3); Game.I.Sfx("sell", n); HUD.Coins(c); S.Save();
    }

    static void FishShop(Event e)
    {
        float w = Mathf.Min(460, UI.W * .94f), x = (UI.W - w) / 2, inner = w - 36;
        var tot = new long[5]; var cnt = new int[5]; var kg = new float[5]; long all = 0;
        foreach (var q in S.fish) { int i = (int)q.x, r = Fish.ALL[i].r; long v = Fish.Price(i, q.y); tot[r] += v; cnt[r]++; kg[r] += q.y; all += v; }
        int rows = 0; for (int r = 0; r < 5; r++) if (cnt[r] > 0) rows++; if (S.fish.Count > 1) rows++;
        float h = 18 + 32 + 40 + Mathf.Max(1, rows) * 50 + 30 + Fish.ALL.Length * 18 + 12 + 40 + 18;
        if (e.type == EventType.ScrollWheel) { stScroll = Mathf.Clamp(stScroll + e.delta.y * 22, 0, Mathf.Max(0, h + 20 - H)); e.Use(); }
        float y = h + 20 < H ? (H - h) / 2 : 10 - stScroll;
        Panel(new Rect(x, y, w, h), Hex("#1a140d"), Hex("#ffffff20"), 14);
        float yy = y + 18;
        Text(new Rect(x + 18, yy, inner, 30), "Whentofish", 22, cream, true, TextAnchor.UpperLeft, false, true); yy += 32;
        Text(new Rect(x + 18, yy, inner, 36), "Fish bucket " + S.fish.Count + "/" + Fish.BAG + " · fish caught " + S.fishN + " · species found " + S.fishDex.Count + "/" + Fish.ALL.Length + ". Heavier fish are worth more gold.", 12, mute2, false, TextAnchor.UpperLeft, true); yy += 40;
        bool Row(string title, Color col, string sub, string label)
        {
            Box(new Rect(x + 18, yy, inner, 1), Hex("#ffffff18"));
            Text(new Rect(x + 18, yy + 7, inner - 100, 20), title, 15, col, true);
            Text(new Rect(x + 18, yy + 28, inner - 100, 18), sub, 12, mute2);
            bool hit = Btn(new Rect(x + 18 + inner - 90, yy + 9, 90, 32), label, Hex("#2a2016"), cream, 15, true, 8, Hex("#ffffff30"));
            yy += 50; return hit;
        }
        int sell = -2;
        for (int r = 4; r >= 0; r--) if (cnt[r] > 0 && Row(Fish.RAR[r].n + " fish x" + cnt[r], Painter.Hex(Fish.RAR[r].col), Fish.Kg(kg[r]) + " in total · worth " + Rules.N(tot[r]) + " gold", "Sell")) sell = r;
        if (S.fish.Count > 1 && Row("Sell all fish", cream, "All " + S.fish.Count + " fish for " + Rules.N(all) + " gold", "Sell all")) sell = -1;
        if (S.fish.Count == 0) { Text(new Rect(x + 18, yy + 8, inner, 36), "Your bucket is empty. Walk to the pier and press E to fish.", 13, cream, false, TextAnchor.UpperLeft, true); yy += 50; }
        Text(new Rect(x + 18, yy + 6, inner, 22), "Fish log", 15, cream, true); yy += 30;
        for (int i = 0; i < Fish.ALL.Length; i++)
        {
            var f = Fish.ALL[i]; string k = i.ToString(); int got = State.Get(S.fishDex, k);
            Text(new Rect(x + 18, yy, inner, 18), got > 0 ? f.n + " (" + Fish.RAR[f.r].n + ") · caught " + got + " · biggest " + Fish.Kg(State.Get(S.fishBest, k) / 100f) : "??? (" + Fish.RAR[f.r].n + ")", 12, got > 0 ? Painter.Hex(Fish.RAR[f.r].col) : Hex("#777777"));
            yy += 18;
        }
        yy += 12;
        if (Btn(new Rect(x + 18, yy, inner, 40), "Close (Esc)", accent, Hex("#1a1008"), 15, true, 8, null, true)) CloseStation();
        if (sell > -2) Sell(sell);
    }
}
