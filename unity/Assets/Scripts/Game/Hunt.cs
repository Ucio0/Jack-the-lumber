using System.Collections.Generic;
using UnityEngine;
using static R;
using static UI;

// The Skinner class and its realm, the Great Hunt: one big free-roaming district full of animals.
// Deer run away, wolves fight back once hit, tigers and bears attack on sight and the last tier is a
// tiger-bear mutant. Killing 20 of a tier lets you call its boss; beating the boss lets the next beast spawn.
// Beasts drop pelts, bones and meat that are crafted into armor (health + less damage taken) and foods (timed buffs).
// Every animal is built from simple shapes, so no art assets are needed.

public class Beast
{
    public int tier; public bool boss, dead, aggro;
    public Transform g, head, tail; public Transform[] legs;
    public float barT, x, z, ry, hp, hpMax, dmg, sc = 1, radius = .6f, eye = 1, hitT, atkCD, wind, pounce, pounceCD, panic, stam = 5, tired, wanderT, wanderA = -99, ph, deadT, seed, speedNow;
}

public static class Hunt
{
    public class Kind
    {
        public string n, pl, boss, pelt, bone, meat;
        public int col, col2, mode;      // mode 0 runs away, 1 fights back once hit, 2 attacks on sight
        public float bw, bh, bl, leg, hits, dmg, speed, range, wind, cd, sight, coin;
    }
    public static readonly Kind[] K = {
        new Kind{n="Deer",pl="deer",boss="The Stag King",pelt="Deer pelt",bone="Antler",meat="Venison",col=0xa87848,col2=0xe3cfa8,mode=0,bw=.26f,bh=.28f,bl=.58f,leg=.72f,hits=4,dmg=14,speed=3.9f,range=1.6f,wind=.45f,cd=1.4f,sight=15,coin=12},
        new Kind{n="Wolf",pl="wolves",boss="The Pack Alpha",pelt="Wolf pelt",bone="Wolf fang",meat="Wolf meat",col=0x7c8088,col2=0xb9bcc2,mode=1,bw=.24f,bh=.27f,bl=.55f,leg=.46f,hits=8,dmg=9,speed=6.6f,range=1.5f,wind=.35f,cd=1.1f,sight=18,coin=40},
        new Kind{n="Tiger",pl="tigers",boss="The Great Tiger",pelt="Tiger pelt",bone="Tiger bone",meat="Tiger meat",col=0xd9822b,col2=0xf2e2c0,mode=2,bw=.36f,bh=.4f,bl=.85f,leg=.55f,hits=12,dmg=13,speed=6.2f,range=1.9f,wind=.45f,cd=1.6f,sight=24,coin=140},
        new Kind{n="Bear",pl="bears",boss="The Elder Bear",pelt="Bear pelt",bone="Bear claw",meat="Bear meat",col=0x5a3a24,col2=0x7a5538,mode=2,bw=.6f,bh=.65f,bl=.92f,leg=.5f,hits=20,dmg=24,speed=4.8f,range=2.4f,wind=.7f,cd=2.0f,sight=22,coin=420},
        new Kind{n="Mutant",pl="mutant beasts",boss="The Abomination",pelt="Mutant hide",bone="Mutant spike",meat="Mutant flesh",col=0x6b2f5f,col2=0xd9822b,mode=2,bw=.62f,bh=.68f,bl=1.05f,leg=.65f,hits=32,dmg=30,speed=6.8f,range=2.5f,wind=.5f,cd=1.3f,sight=30,coin=1400}};

    // ---- saved counters live in S.hunt: k# kills, boss# beaten, h#/b#/m# pelts, bones, meat, a<slot>_<tier> armor owned
    public static int Get(string k) { return State.Get(Game.S.hunt, k); }
    public static void Add(string k, int n) { Game.S.hunt[k] = Get(k) + n; }
    public static bool Beaten(int t) { return Get("boss" + t) > 0; }
    public static int Done() { int c = 0; while (c < K.Length && Beaten(c)) c++; return c; }   // bosses beaten in a row
    public static int Cur() { return Mathf.Min(Done(), K.Length - 1); }                      // the tier being hunted now
    public static bool All() { return Done() >= K.Length; }

    // ---- armor: hood, vest, boots in five tiers; the best owned piece of each slot is worn
    public static readonly string[] SLOT = { "Hood", "Vest", "Boots" }, SLOTI = { "cap", "vest", "boots" }, SETN = { "Deerskin", "Wolfskin", "Tigerskin", "Bearskin", "Mutant" };
    static readonly float[] PCT = { .03f, .05f, .07f, .09f, .12f }, HPT = { 10, 20, 35, 55, 80 }, SW = { .8f, 1.4f, .8f };
    public static int Best(int slot) { for (int t = K.Length - 1; t >= 0; t--) if (Get("a" + slot + "_" + t) > 0) return t; return -1; }
    public static float ArmorPct(int slot, int t) { return PCT[t] * SW[slot]; }
    public static int ArmorHpOf(int slot, int t) { return Mathf.RoundToInt(HPT[t] * SW[slot] * (slot == 1 ? 1.1f : 1)); }
    public static float Reduction()
    {
        float r = 0; for (int s = 0; s < 3; s++) { int b = Best(s); if (b >= 0) r += ArmorPct(s, b); }
        r += Rules.Pot("p_f3", .10f) + Rules.Pot("p_f4", .08f); return Mathf.Min(r, .45f);   // never invincible
    }
    public static int ArmorHp() { int h = 0; for (int s = 0; s < 3; s++) { int b = Best(s); if (b >= 0) h += ArmorHpOf(s, b); } return h; }
    public static string ArmorName(int slot, int t) { return SETN[t] + " " + SLOT[slot].ToLowerInvariant(); }
    public static int CostHide(int slot) { return new[] { 4, 7, 5 }[slot]; }
    public static int CostBone(int slot) { return new[] { 2, 4, 3 }[slot]; }
    public static long CostCoin(int slot, int t) { return Mathf.RoundToInt(new[] { 60f, 250, 900, 3200, 11000 }[t] * SW[slot]); }
    public static bool CanCraft(int slot, int t) { return Get("h" + t) >= CostHide(slot) && Get("b" + t) >= CostBone(slot) && Game.S.coins >= CostCoin(slot, t); }
    public static string CostText(int slot, int t) { return CostHide(slot) + " " + K[t].pelt + " · " + CostBone(slot) + " " + K[t].bone + " · " + Rules.N(CostCoin(slot, t)) + " coins"; }
    public static void Craft(int slot, int t)
    {
        if (!CanCraft(slot, t) || Get("a" + slot + "_" + t) > 0) return;
        Add("h" + t, -CostHide(slot)); Add("b" + t, -CostBone(slot)); Game.S.coins -= CostCoin(slot, t); Game.S.hunt["a" + slot + "_" + t] = 1;
        HUD.Toast("Crafted " + ArmorName(slot, t) + ". " + (Best(slot) == t ? "Now worn" : "A better piece is worn already"), 3); Game.I.Sfx("sell"); Game.S.Save();
    }

    // ---- foods: cooked from meat, a timed buff each
    public static readonly string[] FOODN = { "Venison jerky", "Wolf stew", "Tiger steak", "Bear roast", "Mutant feast" };
    public static readonly string[] FOODD = { "+15% walking speed", "+20% damage", "+25% max health", "-10% damage taken and heals over time", "+15% damage, +15% max health, -8% damage taken" };
    public static readonly string[] FOODI = { "boots", "sword", "heart", "stew", "burst" };
    public static int FoodMeat(int t) { return 3; }
    public static bool CanCook(int t) { return Get("m" + t) >= FoodMeat(t) && Get("b" + t) >= (t > 0 ? 1 : 0); }
    public static void Cook(int t)
    {
        if (!CanCook(t)) return;
        Add("m" + t, -FoodMeat(t)); if (t > 0) Add("b" + t, -1);
        Rules.buffs["p_f" + t] = 240; HUD.Toast("You ate " + FOODN[t] + ": " + FOODD[t] + " for 4 minutes", 4); Game.I.Sfx("power"); Game.S.Save();
    }

    // ---- HUD
    public static void GoalCard(float x, float y, float w)
    {
        int c = Cur(); var k = K[c]; bool all = All(); int kills = Get("k" + c); var boss = Game.huntBoss;
        string b = "The Great Hunt", sm; float prog = -1;
        if (all) sm = "Every beast conquered. Hunt for loot";
        else if (boss != null && !boss.dead) sm = "Defeat " + k.boss;
        else if (kills >= 20) sm = "Press T in the " + Game.HDIR[c] + " district to call " + k.boss;
        else { sm = "Hunt " + k.pl + (c > 0 ? " in the " + Game.HDIR[c] + " district " : " ") + kills + " / 20 for the boss call"; prog = kills / 20f; }
        string loot = "Pelts " + Get("h" + c) + " · bones " + Get("b" + c) + " · meat " + Get("m" + c) + " · armor -" + Mathf.RoundToInt(Reduction() * 100) + "%";
        float hb = TextH(b, 14, w - 20, true), hs = TextH(sm, 11, w - 20, true), hl = TextH(loot, 10, w - 20, false), h = 6 + hb + hs + hl + (prog >= 0 ? 12 : 0) + 8;
        var r = new Rect(x, y, w, h); Panel(r, Hex("#15100bd9"), Hex("#ffe2a855"), 8);
        Text(new Rect(x + 10, y + 5, w - 20, hb), b, 14, Color.white, true, TextAnchor.UpperLeft, true, false, true);
        Text(new Rect(x + 10, y + 5 + hb, w - 20, hs), sm, 11, Hex("#d8c9a8"), true, TextAnchor.UpperLeft, true);
        float yy = y + 5 + hb + hs;
        if (prog >= 0) { var br = new Rect(x + 10, yy + 4, w - 20, 8); Box(br, Hex("#000000bb"), 4); if (prog > 0) Grad(new Rect(br.x, br.y, br.width * Mathf.Clamp01(prog), 8), Hex("#ffe070"), Hex("#d99112"), 4); yy += 12; }
        Text(new Rect(x + 10, yy + 2, w - 20, hl), loot, 10, Hex("#a8c8a0"), false, TextAnchor.UpperLeft, true);
    }
    // the boss bar at the top and a small health bar on the beast under your crosshair
    public static void Overlay()
    {
        var bs = Game.huntBoss;
        if (bs != null && !bs.dead)
        {
            float w = Mathf.Min(420, UI.W * .7f), x = (UI.W - w) / 2, y = 14;
            Text(new Rect(x, y, w, 20), K[bs.tier].boss, 16, Color.white, true, TextAnchor.MiddleCenter, false, true, true);
            var br = new Rect(x, y + 22, w, 12); Box(br, Hex("#000000bb"), 5); Grad(new Rect(br.x, br.y, br.width * Mathf.Clamp01(bs.hp / bs.hpMax), br.height), Hex("#ff7a5a"), Hex("#b02a1a"), 5);
        }
        var cam = Game.I.cam; if (cam == null) return;
        foreach (var b in Game.beasts)
        {
            if (b.dead || b.barT <= 0 || b == bs) continue;
            var sp = cam.WorldToScreenPoint(R.W(new Vector3(b.x, b.eye * (b.tier == 0 ? 1.9f : 1.5f) + .5f * b.sc, b.z))); if (sp.z < 0 || sp.z > 45) continue;
            float w = Mathf.Clamp(70 / Mathf.Max(1, sp.z * .12f), 46, 90), x = sp.x / UI.s - w / 2, y = (Screen.height - sp.y) / UI.s;
            Text(new Rect(x - 20, y - 15, w + 40, 14), K[b.tier].n, 11, Color.white, true, TextAnchor.MiddleCenter, false, false, true);
            var br = new Rect(x, y, w, 7); Box(br, Hex("#000000bb"), 3); Grad(new Rect(br.x, br.y, br.width * Mathf.Clamp01(b.hp / b.hpMax), br.height), Hex("#ff7a5a"), Hex("#b02a1a"), 3);
        }
    }
}

public partial class Game
{
    public static readonly List<Beast> beasts = new List<Beast>(); public static Beast huntBoss, aimB;
    Transform huntRoot; float hSpawnT, hGateT; static readonly Dictionary<string, Material> hMats = new Dictionary<string, Material>();

    static Material HM(int c, int em = 0)
    {
        string k = c + "_" + em; Material m; if (!hMats.TryGetValue(k, out m) || m == null) { m = em != 0 ? M.Std(c, emissive: em) : M.Std(c); hMats[k] = m; } return m;
    }

    // ---------- building an animal out of shapes (it faces +z)
    void BuildBeast(Beast b)
    {
        var K = Hunt.K[b.tier]; float s = b.boss ? 1.7f : 1f; b.sc = s;
        var g = Sc.Group(0, 0, 0, huntRoot); b.g = g; g.Sc1(s);
        Material fur = HM(K.col), fur2 = HM(K.col2), dark = HM(0x241a14);
        float bw = K.bw, bh = K.bh, bl = K.bl, lg = K.leg, y0 = lg + bh * .85f;
        b.radius = Mathf.Max(bw * 1.3f, bl * .75f) * s; b.eye = y0 * s;
        Sc.Ball(1, fur, 0, y0, 0, g, bw, bh, bl);
        Sc.Ball(1, fur2, 0, y0 - bh * .38f, 0, g, bw * .9f, bh * .65f, bl * .88f);
        bool deer = b.tier == 0, bearish = b.tier >= 3, cat = b.tier == 2 || b.tier == 4;
        // neck and head
        float hy = deer ? y0 + bh * 2.0f : y0 + bh * .35f, hz = deer ? bl * 1.05f : bl * .98f, hr = deer ? .17f : Mathf.Max(.17f, bh * .5f);
        if (deer) Sc.Cyl(.08f, .13f, bh * 1.9f, fur, 0, y0 + bh * 1.15f, bl * .9f, g).Rot(.5f, 0, 0);
        else Sc.Ball(1, fur, 0, y0 + bh * .1f, bl * .75f, g, bw * .75f, bh * .75f, bw * .9f);
        var head = Sc.Group(0, hy, hz, g); b.head = head;
        Sc.Ball(1, fur, 0, 0, 0, head, hr, hr * .95f, hr * 1.15f);
        Sc.Box(hr * .85f, hr * .7f, hr * 1.2f, bearish ? fur2 : fur2, 0, -hr * .2f, hr * 1.05f, head);
        Sc.Ball(1, dark, 0, -hr * .05f, hr * 1.68f, head, hr * .2f, hr * .16f, hr * .16f);
        foreach (int sd in new[] { -1, 1 })
        {
            Sc.Cyl(0, hr * .38f, hr * .85f, fur, sd * hr * .6f, hr * .95f, -hr * .25f, head);
            Sc.Ball(1, b.tier == 4 ? HM(0xff2a2a, 0xff2a2a) : dark, sd * hr * .5f, hr * .22f, hr * .8f, head, hr * .14f, hr * .14f, hr * .14f);
            if (deer) { float ax = sd * hr * .4f; Sc.Cyl(.012f, .022f, .55f, HM(0xcbb68a), ax, hr * 1.6f, -hr * .3f, head).Rot(0, 0, -sd * .45f); Sc.Cyl(.01f, .016f, .28f, HM(0xcbb68a), ax + sd * .12f, hr * 2.0f, -hr * .1f, head).Rot(.5f, 0, -sd * .9f); }
            if (b.tier == 4) { Sc.Cyl(0, .06f, .5f, HM(0xe8dcc0), sd * hr * .55f, hr * 1.2f, hr * .1f, head).Rot(.5f, 0, -sd * .5f); Sc.Ball(1, HM(0xff2a2a, 0xff2a2a), sd * hr * .3f, hr * .5f, hr * .85f, head, hr * .1f, hr * .1f, hr * .1f); }
            if (b.tier >= 1 && b.tier != 3) Sc.Cyl(0, .02f, .1f, HM(0xf4f0e0), sd * hr * .3f, -hr * .5f, hr * 1.55f, head).Rot(3.14f, 0, 0);
        }
        // tail
        var tail = Sc.Group(0, y0 + bh * .3f, -bl * .95f, g); b.tail = tail;
        if (deer || b.tier == 3) Sc.Ball(1, deer ? fur2 : fur, 0, 0, -.05f, tail, .08f, .1f, .1f);
        else Sc.Cyl(.035f, .06f, bl * .9f, fur, 0, -.1f, -bl * .35f, tail).Rot(-1.25f, 0, 0);
        if (b.tier == 2 || b.tier == 4) for (int i = 0; i < 3; i++) Sc.Cyl(.04f, .062f, .05f, dark, 0, -.1f - i * .06f, -bl * (.2f + i * .17f), tail).Rot(-1.25f, 0, 0);
        // stripes
        if (cat) for (float zz = -bl * .72f; zz <= bl * .72f; zz += bl * .27f) { float r = Mathf.Sqrt(Mathf.Max(0, 1 - (zz / bl) * (zz / bl))); Sc.Ball(1, b.tier == 4 ? fur2 : dark, 0, y0, zz, g, bw * r * 1.012f, bh * r * 1.012f, .04f); }
        // bear hump, mutant spikes
        if (bearish) Sc.Ball(1, fur, 0, y0 + bh * .55f, bl * .35f, g, bw * .8f, bh * .6f, bl * .45f);
        if (b.tier == 4) for (int i = 0; i < 7; i++) { float zz = -bl * .7f + i * bl * .22f; float r = Mathf.Sqrt(Mathf.Max(0, 1 - (zz / bl) * (zz / bl))); Sc.Cyl(0, .09f, .38f + (i % 2) * .16f, HM(0x9bff4a, 0x4fa020), 0, y0 + bh * r + .12f + (bearish && i > 2 && i < 5 ? bh * .5f : 0), zz, g); }
        // legs hang from pivots so they can swing
        b.legs = new Transform[4]; float lr = Mathf.Max(.05f, bw * .2f), ll = lg + .12f;
        for (int i = 0; i < 4; i++)
        {
            var pv = Sc.Group((i % 2 == 0 ? -1 : 1) * bw * .62f, ll, (i < 2 ? 1 : -1) * bl * .55f, g); b.legs[i] = pv;
            Sc.Cyl(lr, lr * .72f, ll, i < 2 || deer ? fur : fur, 0, -ll / 2, 0, pv);
            Sc.Box(lr * 1.7f, .07f, lr * 2.3f, dark, 0, -ll + .035f, lr * .5f, pv);
        }
    }

    Beast SpawnBeast(int tier, bool boss, float x, float z)
    {
        var K = Hunt.K[tier]; var b = new Beast { tier = tier, boss = boss, x = x, z = z, ry = rnd(0, 6.28f), seed = rnd(0, 100), wanderT = rnd(0, 3) };
        float refD = HuntDmg(false); b.hpMax = b.hp = K.hits * Mathf.Pow(Mathf.Max(1, refD), .6f) * (boss ? 7f : 1f);
        b.dmg = K.dmg * (boss ? 1.5f : 1f) * Mathf.Pow(Mathf.Max(1, me.hpMax / 100f), .6f);
        BuildBeast(b); beasts.Add(b); Pose(b, 0, 0); return b;
    }
    void Pose(Beast b, float roll, float pitch, float lift = 0)
    {
        b.g.localPosition = new Vector3(b.x, lift, b.z);
        b.g.localRotation = Quaternion.AngleAxis(b.ry * Mathf.Rad2Deg, Vector3.up) * Quaternion.Euler(pitch, 0, roll);
    }
    void HuntClear() { foreach (var b in beasts) if (b.g != null) Destroy(b.g.gameObject); beasts.Clear(); huntBoss = null; aimB = null; }

    // ---------- damage
    float HuntDmg(bool lucky)
    {
        float d = Damage("wood", lucky) / (S.cls == "lumberjack" ? 1.15f : 1) * (S.cls == "skinner" ? 1.15f : 1);
        return d * (1 + Rules.Pot("p_f1", .20f) + Rules.Pot("p_f4", .15f));
    }
    void HuntHurt(float d, float fx_, float fz, float kb = 8)
    {
        if (me.inv > 0 || me.ko) return;
        d = Mathf.Max(1, Mathf.Round(d * (1 - Hunt.Reduction()) * (1 - Rules.Pot("p_ward", .5f))));
        me.hp -= d; me.hurtT = 0; me.inv = .45f; me.shake = Mathf.Max(me.shake, .4f); HUD.Hurt(); Sfx("deny");
        float dx = me.x - fx_, dz = me.z - fz, l = hypot(dx, dz); if (l == 0) l = 1; me.vx += dx / l * kb; me.vz += dz / l * kb;
        HUD.Floater("-" + d, Painter.Hex("#ff5a4a"), HUD.vw / 2, HUD.vh * .55f, 30, -60, 800);
        if (me.hp <= 0) me.ko = true;
    }
    void HuntStrike(Beast b, float mul = 1)
    {
        bool lucky = Random.value < Rules.Lk("wood") + Rules.BonusLuck() + S.up["luck"] * .08f;
        float dmg = HuntDmg(lucky) * mul; b.hp -= dmg; b.hitT = .22f; b.barT = 6; me.shake = lucky ? .24f : .13f; Sfx("chop");
        HUD.Floater((lucky ? "LUCKY! " : "") + "-" + (Mathf.Round(dmg * 10) / 10).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), lucky ? Painter.Hex("#ffd23f") : Color.white, HUD.vw / 2 + rnd(-50, 50), HUD.vh * .47f, lucky ? 28 : 18, -70, 800);
        fx.Dust(b.x, b.eye, b.z, 5, 0xa03030, .45f, .5f);
        float dx = b.x - me.x, dz = b.z - me.z, l = hypot(dx, dz); if (l == 0) l = 1; if (!b.boss) { b.x += dx / l * .35f; b.z += dz / l * .35f; }
        b.aggro = true; b.panic = 7;
        foreach (var o in beasts) if (o != b && !o.dead && o.tier == b.tier && hypot(o.x - b.x, o.z - b.z) < 16) { o.aggro = true; o.panic = 5; }
        if (b.hp <= 0) BeastDie(b);
    }
    void BeastDie(Beast b)
    {
        b.dead = true; b.deadT = 0; var K = Hunt.K[b.tier]; Sfx("collect");
        float refD = Mathf.Max(1, HuntDmg(false)); long coin = Mathf.RoundToInt(K.coin * Mathf.Pow(refD, .8f) * (b.boss ? 10 : 1) * (S.cls == "skinner" ? 1.1f : 1));
        Earn(coin); HUD.Floater("+" + Rules.N(coin), Painter.Hex("#ffe38a"), HUD.vw / 2 + rnd(-40, 40), HUD.vh * .56f, 24, -90, 1100);
        int h = b.boss ? 5 : 1, bo = b.boss ? 4 : (Random.value < .45f ? 1 : 0), m = b.boss ? 3 : (Random.value < .7f ? 1 : 0) + (Random.value < .2f ? 1 : 0);
        Hunt.Add("h" + b.tier, h); if (bo > 0) Hunt.Add("b" + b.tier, bo); if (m > 0) Hunt.Add("m" + b.tier, m);
        string txt = "+" + h + " " + K.pelt + (bo > 0 ? ", +" + bo + " " + K.bone : "") + (m > 0 ? ", +" + m + " " + K.meat : "");
        HUD.Floater(txt, Painter.Hex("#c8e8b0"), HUD.vw / 2, HUD.vh * .62f, 16, -50, 1500);
        if (b.boss)
        {
            Hunt.Add("boss" + b.tier, 1);
            if (b.tier + 1 < Hunt.K.Length) HUD.Toast(K.boss + " is defeated! " + Hunt.K[b.tier + 1].pl + " now roam the hunt", 7); else HUD.Toast(K.boss + " is defeated! The Great Hunt is yours", 7);
            HUD.Flash(.6f); Sfx("power");
        }
        else { int before = Hunt.Get("k" + b.tier); Hunt.Add("k" + b.tier, 1); if (before == 19 && !Hunt.Beaten(b.tier)) { HUD.Toast("20 " + K.pl + " hunted! Press T to call " + K.boss, 7); Sfx("bonus", 3); } }
        if (b == huntBoss) huntBoss = null;
        S.Save();
    }
    void HuntCallBoss()
    {
        int c = Hunt.Cur(); if (Hunt.All() || huntBoss != null || Hunt.Beaten(c) || Hunt.Get("k" + c) < 20) return;
        if (HuntDist(me.x, me.z) != c) { HUD.Toast("Go to the " + HDIR[c] + " district to call " + Hunt.K[c].boss, 4); return; }
        float fx_ = -Mathf.Sin(me.yaw), fz = -Mathf.Cos(me.yaw), x = me.x + fx_ * 15, z = me.z + fz * 15;
        if (HuntDist(x, z) != c || HuntBlocked(x, z, 1.5f)) { var sp = HuntSpot(c); x = sp.x; z = sp.y; }
        var b = SpawnBeast(c, true, x, z); b.aggro = true; huntBoss = b; b.ry = Mathf.Atan2(me.x - x, me.z - z);
        HUD.Toast(Hunt.K[c].boss + " charges out of the wild!", 4); HUD.Flash(.5f); Sfx("power"); me.shake = .6f;
    }
    string HuntPrompt()
    {
        int c = Hunt.Cur(); if (Hunt.All() || huntBoss != null || Hunt.Beaten(c) || Hunt.Get("k" + c) < 20 || menu || HuntDist(me.x, me.z) != c) return null;
        return "press T to call " + Hunt.K[c].boss;
    }

    // ---------- the swing: auto aims at the animal nearest your crosshair
    void HuntSwing(float dt, float was)
    {
        if (aimB != null && tool != 0 && !menu && denyT <= 0) { denyT = 2.5f; Sfx("deny"); HUD.Toast("Animals can only be hurt with the axe. Switch to it", 3); }
        if (aimB != null && tool == 0 && !menu && me.stun <= 0)
        {
            if (me.stop > 0) me.stop -= dt; else me.swing += dt * (Rules.Buff("coffee") ? 2.1f : 1.4f) * (1 + S.up["swing"] * .1f) * (1 + Rules.ToolB(1)) * (1 + Rules.GloveB(0)) * (1 + Rules.Ab("swing")) * (1 + Rules.Pot("p_swift", .25f));
            if (Mathf.Floor(me.swing - .68f) > Mathf.Floor(was - .68f)) { var t = aimB; if (t != null && !t.dead) HuntStrike(t); }
        }
        else me.swing = 0;
    }

    // ---------- every frame in the Great Hunt
    void HuntTick(float dt, float fwx, float fwz)
    {
        if (realm != "hunt") { if (beasts.Count > 0) HuntClear(); if (huntRoot != null) huntRoot.Vis(false); return; }
        if (huntRoot == null) { huntRoot = Sc.Group(); BuildJungle(); } huntRoot.Vis(true);
        if (Hunt.Get("seen") == 0) Hunt.Add("seen", 1);
        aimB = null; float best = 1e9f;
        foreach (var b in beasts)
        {
            if (b.dead) continue;
            float dx = b.x - me.x, dz = b.z - me.z, d = hypot(dx, dz); if (d < .01f) d = .01f;
            if (d >= 2.9f + b.radius * .8f || me.pitch <= -1.2f || me.pitch >= 1) continue;
            float off = Mathf.Acos(clamp((dx * fwx + dz * fwz) / d, -1, 1)), a = off - Mathf.Atan(b.radius * 1.05f / d);
            if (a < .03f && off < best) { aimB = b; best = off; }
        }
        if (menu || cine != null) return;
        // regeneration over time from a hearty meal
        if (Rules.Pot("p_f3", 1) > 0 && me.hp < me.hpMax) me.hp = Mathf.Min(me.hpMax, me.hp + me.hpMax * .015f * dt);
        // keep every open district populated: deer in the middle, one kind of beast in each compass district
        int cur = Hunt.Cur();
        for (int d = 1; d <= 4; d++) if (huntGate[d] != null) huntGate[d].Vis(!Hunt.Beaten(d - 1));
        if ((hGateT -= dt) <= 0 && HuntDist(me.x, me.z) == 0)
            for (int d = 1; d <= 4; d++) if (!Hunt.Beaten(d - 1)) { var sp = HuntSpot(d) * (25.3f / 42f); if (hypot(me.x - sp.x, me.z - sp.y) < 5) { hGateT = 6; HUD.Toast("Thorns block the bridge to the " + HDIR[d] + ". Defeat " + Hunt.K[d - 1].boss + " first", 4); Sfx("deny"); break; } }
        if ((hSpawnT -= dt) <= 0)
        {
            hSpawnT = .6f; var cnt = new int[5]; foreach (var b in beasts) if (!b.dead && !b.boss) cnt[b.tier]++;
            for (int d = 0; d <= Mathf.Min(cur, 4); d++)
            {
                if (cnt[d] >= (d == 0 ? 8 : 6)) continue;
                for (int tries = 0; tries < 12; tries++)
                {
                    float a = rnd(0, 6.28f), r = rnd(5, 60), px = Mathf.Sin(a) * r, pz = Mathf.Cos(a) * r;
                    if (HuntDist(px, pz) != d || HuntBlocked(px, pz, 1.2f) || hypot(px - me.x, pz - me.z) < 12) continue;
                    SpawnBeast(d, false, px, pz); if (d == 1) { SpawnBeast(1, false, px + rnd(-2, 2), pz + rnd(-2, 2)); }
                    break;
                }
                break;
            }
        }
        for (int i = beasts.Count - 1; i >= 0; i--)
        {
            var b = beasts[i]; BeastTick(b, dt);
            if (b.dead && b.deadT > 1.2f) { if (b.g != null) Destroy(b.g.gameObject); beasts.RemoveAt(i); }
            else if (!b.boss && !b.dead && hypot(b.x - me.x, b.z - me.z) > 80) { Destroy(b.g.gameObject); beasts.RemoveAt(i); }
        }
    }

    static bool BeastBlocked(Beast b, float x, float z) { return HuntDist(x, z) != b.tier || HuntBlocked(x, z, .4f); }
    static float WrapA(float a) { return Mathf.Repeat(a + Mathf.PI, Mathf.PI * 2) - Mathf.PI; }
    void BeastTick(Beast b, float dt)
    {
        var K = Hunt.K[b.tier];
        if (b.dead) { b.deadT += dt; float p = Mathf.Min(1, b.deadT / .45f); Pose(b, p * 85, 0, -p * .1f); return; }
        float ox = b.x, oz = b.z; b.hitT -= dt; b.barT -= dt; b.atkCD -= dt; b.pounceCD -= dt; b.panic -= dt; b.wanderT -= dt;
        float dx = me.x - b.x, dz = me.z - b.z, d = hypot(dx, dz), toP = Mathf.Atan2(dx, dz);
        int mode = b.boss ? 2 : K.mode; float sp = 0, want = b.ry, turn = 7;
        float rng = K.range * b.sc;
        if (mode == 0)
        {
            // deer: run when you come close or after a hit, tire out, then calm down
            bool scared = d < K.sight || b.panic > 0;
            if (b.tired > 0) { b.tired -= dt; if (b.tired <= 0) b.stam = 3; }
            if (scared)
            {
                want = toP + Mathf.PI + Mathf.Sin(clock * 1.7f + b.seed) * .55f;
                b.stam -= dt; if (b.stam <= 0 && b.tired <= 0) b.tired = 3.5f; sp = K.speed * (b.tired > 0 ? .5f : 1) * (1 + .15f * Mathf.Sin(clock * 5 + b.seed)); turn = 9;
            }
            else { b.stam = Mathf.Min(6, b.stam + dt * .8f); sp = WanderSp(b, ref want, K.speed * .25f); }
        }
        else
        {
            bool hunt = mode == 2 ? d < K.sight * (b.boss ? 1.5f : 1) : b.aggro;
            if (b.boss) hunt = true;
            if (hunt)
            {
                if (b.wind > 0)
                {
                    b.wind -= dt; want = toP; sp = 0; turn = 14;
                    if (b.head != null) b.head.localPosition = new Vector3(0, b.head.localPosition.y, Mathf.Lerp(b.head.localPosition.z, K.bl * 1.25f, dt * 14));
                    if (b.wind <= 0) { if (d < rng + .7f * b.sc) HuntHurt(b.dmg, b.x, b.z, 7 + (b.tier >= 3 ? 5 : 0)); b.atkCD = K.cd; }
                }
                else if (b.pounce > 0)
                {
                    b.pounce -= dt; sp = K.speed * 2.3f; want = b.ry; if (d < 1.5f * b.sc) { HuntHurt(b.dmg * 1.15f, b.x, b.z, 10); b.pounce = 0; b.atkCD = K.cd; }
                }
                else
                {
                    want = toP; sp = d > rng * .8f ? K.speed : 0; turn = 8;
                    if (d < rng && b.atkCD <= 0) b.wind = K.wind;
                    else if ((b.tier == 2 || b.tier == 4) && d > 3.5f && d < 8 && b.pounceCD <= 0 && b.atkCD <= 0 && Mathf.Abs(WrapA(toP - b.ry)) < .3f) { b.pounce = .38f; b.pounceCD = 4; }
                }
            }
            else sp = WanderSp(b, ref want, K.speed * .25f);
        }
        b.ry += WrapA(want - b.ry) * Mathf.Min(1, dt * turn);
        if (sp > 0) { float nx = b.x + Mathf.Sin(b.ry) * sp * dt, nz = b.z + Mathf.Cos(b.ry) * sp * dt; if (!BeastBlocked(b, nx, nz)) { b.x = nx; b.z = nz; } else if (!BeastBlocked(b, nx, b.z)) b.x = nx; else if (!BeastBlocked(b, b.x, nz)) b.z = nz; else { b.ry += (b.seed % 2 < 1 ? 1 : -1) * 1.1f; b.wanderT = 0; b.wanderA = -99; } }
        if (HuntDist(b.x, b.z) != b.tier || HuntWater(b.x, b.z)) { b.x = ox; b.z = oz; }
        float pd = hypot(b.x - me.x, b.z - me.z), minD = .7f * b.sc + .25f; if (pd < minD && pd > 0) { b.x = me.x + (b.x - me.x) / pd * minD; b.z = me.z + (b.z - me.z) / pd * minD; }
        if (b.head != null && b.wind <= 0) b.head.localPosition = new Vector3(0, b.head.localPosition.y, Mathf.Lerp(b.head.localPosition.z, b.tier == 0 ? K.bl * 1.05f : K.bl * .98f, dt * 8));
        // legs swing with speed, the whole body hops a little when hit
        b.speedNow = Mathf.Lerp(b.speedNow, sp, dt * 10); b.ph += b.speedNow * dt * 2.1f / Mathf.Max(.6f, b.sc * .8f); float amp = Mathf.Min(.9f, b.speedNow * .13f);
        for (int i = 0; i < 4; i++) b.legs[i].Rot(Mathf.Sin(b.ph + (i % 2 == 0 ? 0 : Mathf.PI) + (i >= 2 ? Mathf.PI : 0)) * amp, 0, 0);
        if (b.tail != null) b.tail.Rot(0, Mathf.Sin(clock * 3 + b.seed) * .3f, 0);
        Pose(b, b.hitT > 0 ? Mathf.Sin(b.hitT * 40) * 6 : 0, b.wind > 0 ? -8 : b.pounce > 0 ? 20 : 0, Mathf.Abs(Mathf.Sin(b.ph)) * Mathf.Min(.08f, b.speedNow * .012f));
    }
    float WanderSp(Beast b, ref float want, float spd)
    {
        if (b.wanderT <= 0) { b.wanderT = rnd(2, 5); b.wanderA = Random.value < .45f ? -99 : rnd(0, 6.28f); }
        if (hypot(b.x, b.z) > 58) b.wanderA = Mathf.Atan2(-b.x, -b.z);
        if (b.wanderA < -50) return 0; want = b.wanderA; return spd;
    }
}

// the Hunt tab of the Workshop: craft armor, cook food
public static partial class Menu
{
    static void HuntTab()
    {
        int c = Hunt.Cur();
        Note("Hunt beasts in the Great Hunt realm. Their pelts and bones make armor, the meat makes food. Armor adds health and cuts damage taken, up to -" + 45 + "%. Wearing now: -" + Mathf.RoundToInt(Hunt.Reduction() * 100) + "% damage taken, +" + Hunt.ArmorHp() + " health.", 14);
        string loot = ""; for (int t = 0; t < Hunt.K.Length; t++) if (Hunt.Get("h" + t) + Hunt.Get("b" + t) + Hunt.Get("m" + t) > 0) loot += (loot == "" ? "" : "   ") + Hunt.K[t].n + ": " + Hunt.Get("h" + t) + " pelts, " + Hunt.Get("b" + t) + " bones, " + Hunt.Get("m" + t) + " meat";
        if (loot != "") Note(loot, 10);
        Sec("Armor", "the best piece of each slot is worn");
        Card Ac(int i)
        {
            int t = i / 3, s = i % 3; bool own = Hunt.Get("a" + s + "_" + t) > 0, worn = Hunt.Best(s) == t;
            return new Card { icon = Hunt.SLOTI[s], nm = Hunt.ArmorName(s, t), ds = "-" + Mathf.Round(Hunt.ArmorPct(s, t) * 1000) / 10f + "% damage taken · +" + Hunt.ArmorHpOf(s, t) + " health", cost = own ? (worn ? "Worn" : "Owned") : Hunt.CostText(s, t), maxed = own, disabled = !own && !Hunt.CanCraft(s, t), lockDim = !own && Hunt.Get("h" + t) + Hunt.Get("k" + t) == 0 && t > Hunt.Cur() };
        }
        Grid(15, 300, (i, w) => CardH(Ac(i), w), (i, r) => { if (DrawCard(Ac(i), r)) Hunt.Craft(i % 3, i / 3); });
        Sec("Kitchen", "each meal lasts 4 minutes");
        Card Fc(int t) { return new Card { icon = Hunt.FOODI[t], nm = Hunt.FOODN[t], ds = Hunt.FOODD[t] + (Rules.Buff("p_f" + t) ? " · active " + Mathf.CeilToInt(Rules.buffs["p_f" + t]) + "s" : ""), cost = Hunt.FoodMeat(t) + " " + Hunt.K[t].meat + (t > 0 ? " · 1 " + Hunt.K[t].bone : ""), disabled = !Hunt.CanCook(t), lockDim = t > c && Hunt.Get("m" + t) == 0 }; }
        Grid(5, 300, (i, w) => CardH(Fc(i), w), (i, r) => { if (DrawCard(Fc(i), r)) Hunt.Cook(i); });
    }
}
