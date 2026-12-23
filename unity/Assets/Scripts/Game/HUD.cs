using System.Collections.Generic;
using UnityEngine;
using static Data;
using static UI;

// The in-game HUD of index.html: wallet chips, goal card, realm bar, power-ups, minimap, crosshair,
// health bars, prompt, toast, backpack line, the corner buttons, the hotbar and floating rewards.
public partial class HUD : MonoBehaviour
{
    public static HUD I;
    static string toast = "Loading the forest…"; static float toastT = 2, toastA = 1, flashA, flashT = 9, popT = 9;
    public static string prompt, bossPrompt; static long lastCoins = -1;
    class Fl { public string s; public Color c; public float x, y, size, dy, dx, dur, t; }
    static readonly List<Fl> floaters = new List<Fl>();
    static Texture2D flashTex; static Material glMat;

    public static float vw { get { return UI.W; } }
    public static float vh { get { return UI.H; } }
    public static void Toast(string s, float t = 2.5f) { toast = s; toastT = t; toastA = 1; }
    public static void Flash(float a) { flashA = a; flashT = 0; }
    static readonly Queue<(string icon, string name, long coins)> pops = new Queue<(string, string, long)>(); static float achT = 9; const float ACHDUR = 3;
    public static void AchPop(string icon, string name, long coins) { pops.Enqueue((icon, name, coins)); }
    static void AchBanner()
    {
        if (achT >= ACHDUR || pops.Count == 0) return;
        var p = pops.Peek(); float inK = Mathf.Clamp01(achT / .25f), a = Mathf.Min(inK, Mathf.Clamp01((ACHDUR - achT) / .35f));
        float w = Mathf.Max(360, TextW(p.name, 20, true, true) + 130), x = (W - w) / 2, y = (Menu.Open ? H - 74 : H - 250) + (1 - inK) * 40; // under the dialogs when one is open
        Box(new Rect(x - 6, y - 6, w + 12, 76), new Color(1, .8f, .25f, a * (.18f + .12f * Mathf.Sin(achT * 9))), 22);
        Box(new Rect(x, y, w, 64), new Color(.1f, .07f, .03f, .94f * a), 16); Border(new Rect(x, y, w, 64), new Color(1, .84f, .42f, a), 2, 16);
        var c = new Vector2(x + 42, y + 32);
        for (int i = 0; i < 9; i++) { float ang = i * Mathf.PI * 2 / 9 + achT * 2, r = 30 + 7 * Mathf.Sin(achT * 7 + i), sz = 5 + 3 * Mathf.Sin(achT * 11 + i * 2); Box(new Rect(c.x + Mathf.Cos(ang) * r - sz / 2, c.y + Mathf.Sin(ang) * r - sz / 2, sz, sz), new Color(1, .93f, .6f, a), sz / 2); }
        Icon(new Rect(c.x - 20, c.y - 20, 40, 40), p.icon, a);
        float glint = x + (achT * 1.1f % 1.4f) * w; if (glint < x + w - 30) Box(new Rect(glint, y + 3, 24, 58), new Color(1, 1, 1, .08f * a), 8);
        Text(new Rect(x + 80, y + 8, w - 92, 16), "ACHIEVEMENT UNLOCKED  ·  +" + Rules.N(p.coins) + " coins", 12, A(gold, a), true);
        Text(new Rect(x + 80, y + 28, w - 92, 28), p.name, 20, A(cream, a), true, TextAnchor.UpperLeft, false, true, true);
    }
    // a little show when a potion is brewed (bottle pops up and bubbles) or drunk (bottle tips back, glow and sparkles); kept low on the screen
    static string potKey; static bool potDrink; static float potT = 9;
    public static void Potion(string key, bool drink) { potKey = key; potDrink = drink; potT = 0; }
    static void PotionAnim()
    {
        float dur = potDrink ? 2.4f : 1.3f; if (potT >= dur || potKey == null || !BUFFS.ContainsKey(potKey)) return;
        float u = potT / dur, fade = Mathf.Clamp01((1 - u) / .25f); var c = Painter.Hex(BUFFS[potKey].c); float cx = W / 2, by = H - 150;
        if (potDrink)
        {
            // the bottle rises to the middle of the screen, tips toward the mouth, the potion level drops with each gulp, then it lowers and the screen glows
            float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / .25f)), tip = Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - .25f) / .2f)), away = Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - .8f) / .2f));
            float gulp = Mathf.Clamp01((u - .45f) / .33f); float level = 1 - gulp; float jig = (u > .45f && u < .78f) ? Mathf.Sin(u * 80) * 2f : 0;
            float hx = cx + 40 - tip * 20, hy = Mathf.Lerp(H + 120, H * .62f, rise) - tip * 30 + away * 220 + jig, ang = -tip * 55, bw = 70, bh = 120;
            var m0 = GUI.matrix; GUIUtility.RotateAroundPivot(ang, new Vector2(hx, hy));
            Box(new Rect(hx - bw / 2 - 3, hy - bh / 2, bw + 6, bh), A(new Color(.85f, .95f, 1f), .35f * fade), 22);                                // glass body
            float lh = (bh - 18) * level; Box(new Rect(hx - bw / 2 + 4, hy + bh / 2 - 6 - lh, bw - 8, lh), A(c, .95f * fade), 18);                   // the potion, dropping
            Box(new Rect(hx - 16, hy - bh / 2 - 34, 32, 38), A(new Color(.85f, .95f, 1f), .4f * fade), 8);                                         // neck
            Box(new Rect(hx - 13, hy - bh / 2 - 48, 26, 18), A(Painter.Hex("#c8a070"), fade), 4);                                                  // cork pulled out
            Border(new Rect(hx - bw / 2 - 3, hy - bh / 2, bw + 6, bh), A(Color.white, .6f * fade), 2, 22);
            GUI.matrix = m0;
            if (gulp > 0 && gulp < 1)
            {
                float gp = Mathf.Repeat(gulp * 3, 1);                                                                                              // three gulps
                float r = 16 + gp * 44; Border(new Rect(cx - r, H - 46 - r * .4f, r * 2, r * .8f), A(Color.Lerp(c, Color.white, .4f), (1 - gp) * .7f), 3, r * .4f);
            }
            float glow = Mathf.Sin(Mathf.Clamp01((u - .5f) / .5f) * Mathf.PI) * .22f;
            if (glow > 0) { var gc = A(c, glow); Box(new Rect(0, 0, W, 22), gc, 0); Box(new Rect(0, H - 22, W, 22), gc, 0); Box(new Rect(0, 0, 22, H), gc, 0); Box(new Rect(W - 22, 0, 22, H), gc, 0); }
            if (u > .8f) { float iu = (u - .8f) / .2f; Icon(new Rect(cx - 36, H * .45f - iu * 50 - 36, 72, 72), potKey, (1 - iu) * .9f + .1f * fade); }   // the buff icon floats up
            for (int i = 0; i < 8; i++)
            {
                float t = Mathf.Clamp01((u - .6f) / .4f); if (t <= 0) break; float an = i * 0.78f + 1.1f, r = 20 + t * 50 + i % 3 * 8, sz = 5 - t * 3;
                Box(new Rect(cx + Mathf.Cos(an) * r - sz / 2, H - 70 - t * 60 + Mathf.Sin(an) * r * .4f - sz / 2, sz, sz), A(Color.Lerp(c, Color.white, .5f), (1 - t) * .8f), 2);
            }
        }
        else
        {
            // brewed: the bottle pops up with a little bounce, bubbles float up from it
            float pop = Mathf.Clamp01(u / .25f), sc = pop < 1 ? Mathf.Sin(pop * Mathf.PI * .5f) * 1.25f : 1 + Mathf.Sin(Mathf.Clamp01((u - .25f) / .2f) * Mathf.PI) * .08f, y = by - Mathf.Clamp01(u / .6f) * 14, sz0 = 52 * sc;
            Icon(new Rect(cx - sz0 / 2, y - sz0 / 2, sz0, sz0), potKey, fade);
            for (int i = 0; i < 8; i++)
            {
                float t = Mathf.Repeat(u * 1.6f + i * .13f, 1), bx = cx + Mathf.Sin(i * 2.1f + u * 5) * (14 + i % 3 * 6), bs = 4 + i % 3 * 2;
                Box(new Rect(bx - bs / 2, y - 18 - t * 55, bs, bs), A(c, (1 - t) * .85f * fade), bs / 2);
            }
        }
    }
    static float hurtT = 9, bossGhost = 1; static Texture2D hurtTex;
    public static void Hurt() { hurtT = 0; }
    // floater(text,color,x,y,size,dy,dur,dx) from the web game; dur in milliseconds
    public static void Floater(string s, Color c, float x, float y, float size, float dy, float dur = 900, float dx = 0)
    {
        if (floaters.Count > 50) floaters.RemoveAt(0);
        floaters.Add(new Fl { s = s, c = c, x = x, y = y, size = size, dy = dy, dx = dx, dur = dur / 1000f, t = 0 });
    }
    public static void Coins(long n) { for (int i = 0; i < Mathf.Min(22, 6 + n / 6f); i++) I.StartCoroutine(Later(i * .028f, () => Floater("●", Hex("#ffd23f"), vw / 2 + Random.Range(-60f, 60f), vh * .62f + Random.Range(-30f, 30f), Random.Range(16f, 28f), -vh * .55f, Random.Range(600f, 1100f), vw * .38f))); }
    public static System.Collections.IEnumerator Later(float t, System.Action a) { yield return new WaitForSecondsRealtime(t); a(); }

    void Awake() { I = this; }
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if ((toastT -= dt) <= 0) toastA = Mathf.Max(0, toastA - dt / .4f);
        float pt0 = potT; flashT += dt; popT += dt; hurtT += dt; potT += dt;
        if (potDrink && potKey != null) foreach (var gt in new[] { .5f, .6f, .7f }) if (pt0 / 2.4f < gt && potT / 2.4f >= gt) { Snd.Play("splash", .5f); Snd.Play("tick", .6f); if (gt < .55f) Floater("*slurp*", Hex("#cfe8ff"), W / 2, H * .66f, 30, -50, 1100); }
        if (pops.Count > 0) { if (achT >= ACHDUR) { achT = 0; Snd.Play("achieve"); } else if ((achT += Mathf.Min(dt, .1f)) >= ACHDUR) pops.Dequeue(); }
        foreach (var f in floaters) f.t += dt; floaters.RemoveAll(f => f.t >= f.dur);
        if (Game.S.coins != lastCoins) { if (lastCoins >= 0) popT = 0; lastCoins = Game.S.coins; }
    }

    static readonly Color chipBg = Hex("#15100bdd"), chipLine = Hex("#ffe2a866"), cream = Hex("#fff3c8"), mute = Hex("#d8cbb0"), gold = Hex("#ffd23f");

    void OnGUI()
    {
        GUI.depth = 10; Begin(); if (Event.current.type == EventType.Repaint) overUI = false; var S = Game.S; var g = Game.I; if (g == null || World.I == null) return;
        if (Overlay.Any) { Overlay.Draw(); return; }
        if (Menu.Open) { Menu.Draw(); AchBanner(); PotionAnim(); return; }
        if (Event.current.type == EventType.Repaint && flashT < .35f) { if (flashTex == null) flashTex = MakeFlash(); GUI.DrawTexture(new Rect(0, 0, W, H), flashTex, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, flashA * (1 - flashT / .35f)), 0, 0); }
        if (Event.current.type == EventType.Repaint && hurtT < .56f) { if (hurtTex == null) hurtTex = MakeHurt(); GUI.DrawTexture(new Rect(0, 0, W, H), hurtTex, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, .95f * (1 - hurtT / .56f)), 0, 0); }
        if (Game.ezActive) { Game.EzHud(); Floaters(); return; }
        if (Game.cine != null) { if (Game.cine.loop) LoopBars(); else CineBars(); Floaters(); return; }
        if (Game.fishing != null) { g.DrawFishing(); Floaters(); return; }
        Names(); Bars(); Floaters(); BossBar(); PlayerHp(); PotionAnim();
        Wallet(S); Goal(S); Realms(S); if (Game.realm == "hunt") Hunt.Overlay(); Buffs(S); Map(S);
        Box(new Rect(W / 2 - 3, H / 2 - 3, 6, 6), Hex("#ffffffcc"), 3); Game.RhyRing(); Game.DetRing(); MapCard();
        if (!string.IsNullOrEmpty(prompt) && !Menu.Open)
        {
            var r = new Rect(40, H - 140 - 28, W - 80, 28);
            Text(new Rect(r.x, r.y + 2, r.width, r.height), prompt, 20, new Color(0, 0, 0, .9f), true, TextAnchor.MiddleCenter);
            Text(r, prompt, 20, gold, true, TextAnchor.MiddleCenter);
            float tw = TextW(prompt, 20, true); if (Click(new Rect(W / 2 - tw / 2, r.y, tw, r.height)) && !g.BenchPrompt) g.Interact(); // benches need the E key
        }
        if (bossPrompt != null && !Menu.Open) { Text(new Rect(40, H - 196 + 2, W - 80, 28), bossPrompt, 24, new Color(0, 0, 0, .9f), true, TextAnchor.MiddleCenter); Text(new Rect(40, H - 196, W - 80, 28), bossPrompt, 24, gold, true, TextAnchor.MiddleCenter); }
        if (Game.LoopReady && bossPrompt == null) EndlessButton();
        if (toastA > 0 && toast != null) Text(new Rect(40, H - 100 - 26, W - 80, 26), toast, 18, A(Color.white, toastA), true, TextAnchor.MiddleCenter, false, false, true);
        Text(new Rect(12, H - 74 - 20, W - 24, 20), PackInfo(S), 14, Color.white, true, TextAnchor.MiddleCenter, false, false, true);
        Corner(S); Hotbar(); ToolButtons(); AchBanner();
        if (g.PetNear)
        {
            var r = new Rect(W / 2 + HotHalf + 74, H - 8 - 60, 58, 60); Box(r, Hex("#3a1626dd"), 8); Border(r, Hex("#ff8fb0"), 2, 8);
            Text(new Rect(r.x + 5, r.y + 2, 20, 14), "E", 11, Hex("#ffb3c8"), true); Text(new Rect(r.x, r.y + 14, 58, 30), "Pet", 11, Color.white, true, TextAnchor.MiddleCenter);
            if (Click(r)) g.PetIt();
        }
    }

    static Material GlMat()
    {
        if (glMat == null) { glMat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave }; glMat.SetInt("_SrcBlend", 5); glMat.SetInt("_DstBlend", 10); glMat.SetInt("_Cull", 0); glMat.SetInt("_ZWrite", 0); glMat.SetInt("_ZTest", 8); }
        return glMat;
    }

    static Texture2D MakeFlash()
    {
        var p = new Painter(128, 128); var c = Hex("#ffd36b");
        p.RadialRect(64, 64, 0, 90.5f, 0, 0, 128, 128, new[] { 0f, .3f, 1f }, new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 0), c });
        return p.ToTexture(true, false, false);
    }

    static Texture2D MakeHurt()
    {
        var p = new Painter(128, 128); var c = Hex("#e22010dd");
        p.RadialRect(64, 64, 0, 90.5f, 0, 0, 128, 128, new[] { 0f, .35f, 1f }, new[] { new Color(c.r, c.g, c.b, 0), new Color(c.r, c.g, c.b, 0), c });
        return p.ToTexture(true, false, false);
    }

    // ---------- boss fights: the cinematic bars, the guardian's health and the player's HP
    static void CineBars()
    {
        var c = Game.cine; var B = Game.bs; if (B == null && !c.fish) return;
        Box(new Rect(0, 0, W, H * .12f), Color.black); Box(new Rect(0, H * .88f, W, H * .12f + 1), Color.black);
        float a = c.ttlT < 0 ? 0 : Mathf.Min(1, c.ttlT / .6f); if (a <= 0) return;
        float sz = Mathf.Clamp(W * .06f, 26, 46), y = H * .84f - sz * 1.3f;
        string over = c.fish ? Game.I.CatchRank : "District " + B.D.num + " guardian · " + B.D.n, name = c.fish ? Game.I.CatchTitle : B.name;
        Text(new Rect(0, y - 20, W, 16), Spaced(over), 12, A(c.fish ? Game.I.CatchColor : Hex("#ff9a7a"), a), true, TextAnchor.MiddleCenter);
        Text(new Rect(0, y + 2, W, sz * 1.3f), name, sz, new Color(0, 0, 0, .8f * a), true, TextAnchor.MiddleCenter, false, true);
        Text(new Rect(0, y, W, sz * 1.3f), name, sz, A(Hex("#fff3dc"), a), true, TextAnchor.MiddleCenter, false, true);
    }
    // every guardian of the realm is beaten: a pulsing button under the crosshair area, worked by the L key (or a click when the mouse is free)
    static void EndlessButton()
    {
        bool test = Settings.free; string t = test ? "Test: press L to preview the next loop" : "Press L to make it ENDLESS"; float sz = test ? 14 : 24, pulse = test ? 0 : .5f + .5f * Mathf.Sin(Time.unscaledTime * 3.5f);
        float w = TextW(t, sz, true) + 56, h = test ? 30 : 48; var r = new Rect(W / 2 - w / 2, H - (test ? 190 : 214), w, h);
        if (!test) Box(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), A(gold, .12f + .16f * pulse), 30);
        Box(r, Hex("#15100bee"), h / 2); Border(r, A(gold, .55f + .45f * pulse), 2, h / 2); Text(r, t, sz, gold, true, TextAnchor.MiddleCenter);
        if (!test) Text(new Rect(0, r.y - 30, W, 20), "Every guardian here is beaten. The districts start over, tougher and richer", 14, Color.white, true, TextAnchor.MiddleCenter, false, false, true);
        if (Click(r)) Game.I.StartLoop();
    }
    static void LoopBars()
    {
        Box(new Rect(0, 0, W, H * .1f), Color.black); Box(new Rect(0, H * .9f, W, H * .1f + 1), Color.black);
        float a = Mathf.Clamp01(Game.loopTitle / .5f); if (a <= 0) return;
        string rl = Game.realm; int l = Rules.Loop(rl); float sz = Mathf.Clamp(W * .07f, 30, 60), y = H * .3f, pop = 1 + .4f * (1 - a) * (1 - a); var L = Rules.LookOf(rl); if (L == null) return;
        Text(new Rect(0, y - 26, W, 20), Spaced("Endless · from district " + (l * Data.Count(rl) + 1)), 14, A(gold, a), true, TextAnchor.MiddleCenter);
        string t = "LOOP " + (l + 1) + " · " + Rules.LoopName(rl).ToUpperInvariant();
        Text(new Rect(0, y + 3, W, sz * 1.4f), t, sz * pop, new Color(0, 0, 0, .8f * a), true, TextAnchor.MiddleCenter, false, true);
        Text(new Rect(0, y, W, sz * 1.4f), t, sz * pop, A(Color.Lerp(Painter.Hex(L.leaf), Color.white, .35f), a), true, TextAnchor.MiddleCenter, false, true);
        Text(new Rect(0, y + sz * 1.5f, W, 24), "New twist: " + Rules.TwistText(l), 18, A(Color.white, a), true, TextAnchor.MiddleCenter, false, false, true);
    }
    static string Spaced(string t) { var sb = new System.Text.StringBuilder(); foreach (var ch in t.ToUpperInvariant()) { sb.Append(ch); sb.Append('\u2009'); } return sb.ToString(); }
    static void BossBar()
    {
        var B = Game.bs; if (B == null || B.cine || B.dead) { bossGhost = 1; return; }
        float w = Mathf.Max(170, Mathf.Min(300, W - 520)), h = 44; var r = new Rect(W / 2 - w / 2, 8, w, h);
        Panel(r, Hex("#15100bdd"), Hex("#ff8a6a77"), 8);
        Text(new Rect(r.x + 10, r.y + 6, w - 20, 16), B.D.n + " · " + B.name, 13, Hex("#ffd0c0"), true, TextAnchor.MiddleCenter);
        float k = Mathf.Max(0, B.hp / B.max); if (Event.current.type == EventType.Repaint) bossGhost = Mathf.Max(k, bossGhost - Time.unscaledDeltaTime * .3f);
        var br = new Rect(r.x + 10, r.y + 26, w - 20, 12); Box(br, Hex("#000000bb"), 4);
        if (bossGhost > 0) Box(new Rect(br.x, br.y, br.width * bossGhost, br.height), Color.white, 4);
        if (k > 0) Grad(new Rect(br.x, br.y, br.width * k, br.height), Hex("#ff8a70"), Hex("#c8261a"), 4);
    }
    static float hpShown = 1;
    static void PlayerHp()
    {
        var me = Game.me; if (!(Game.bs != null || me.hp < me.hpMax)) return;
        float w = Mathf.Min(150, W * .28f), h = 38; var r = new Rect(8, H - 10 - h, w, h);
        Panel(r, Hex("#15100bdd"), Hex("#ffffff30"), 8);
        Text(new Rect(r.x + 8, r.y + 4, w - 16, 14), "HP", 11, Hex("#ffb0a0"), true);
        float k = Mathf.Clamp01(me.hp / me.hpMax); if (Event.current.type == EventType.Repaint) hpShown += (k - hpShown) * Mathf.Min(1, Time.unscaledDeltaTime / .15f * 2);
        var br = new Rect(r.x + 8, r.y + 22, w - 16, 12); Box(br, Hex("#000000bb"), 4);
        if (hpShown > 0) Grad(new Rect(br.x, br.y, br.width * hpShown, br.height), Hex("#a6f06a"), Hex("#3f9e2c"), 4);
    }
    // throw (G) and grappling hook (3) beside the hotbar, with a cooldown shade
    static void ToolButtons()
    {
        float off = HotHalf + 10;
        if (Game.realm != "base") ToolButton(new Rect(W / 2 + off, H - 8 - 60, 58, 60), "Throw", Game.tool == 1 ? "pick" : Game.tool == Game.SICKLE ? "sickle" : Game.tool == Game.SHOVEL ? "shovel" : "axe", Settings.KeyName("throw"), Game.throwMax > 0 ? Game.throwCD / Game.throwMax : 0, () => Game.I.ThrowTool());
        ToolButton(new Rect(W / 2 - off - 58, H - 8 - 60, 58, 60), "Hook", "hook", Settings.KeyName("hook"), Game.hookMax > 0 ? Game.hookCD / Game.hookMax : 0, () => Game.I.Grapple());
    }
    static void ToolButton(Rect r, string name, string ic, string key, float cd, System.Action act)
    {
        Box(r, Hex("#14100bcc"), 8); Border(r, Hex("#ffffff30"), 2, 8);
        Text(new Rect(r.x + 5, r.y + 2, 20, 14), key, 11, Hex("#ffd66b"), true);
        Icon(new Rect(r.x + 14, r.y + 8, 30, 30), ic);
        Text(new Rect(r.x, r.y + 40, r.width, 14), name, 10, Color.white, false, TextAnchor.MiddleCenter);
        if (cd > 0) { float hh = r.height * Mathf.Clamp01(cd); Box(new Rect(r.x, r.yMax - hh, r.width, hh), Hex("#000000bb"), 8); }
        if (Click(r)) act();
    }

    // ---------- floating rewards
    public static string relicIcon = "sword"; static float flyT = -1;
    public static void RelicFly() { flyT = 0; }
    static void RelicFlyDraw()
    {
        if (flyT < 0) return; flyT += Time.unscaledDeltaTime; float p = flyT / 1.9f;
        if (p >= 1) { flyT = -1; return; }
        float s = p < .35f ? Mathf.Lerp(0, 1.7f, p / .35f) : p < .6f ? 1.7f : Mathf.Lerp(1.7f, .35f, (p - .6f) / .4f);
        float u = p < .6f ? 0 : (p - .6f) / .4f, r = 56 * s;
        var gc = GUI.color; GUI.color = new Color(0, 0, 0, .5f * Mathf.Clamp01(1 - u) * Mathf.Clamp01(p / .15f)); GUI.DrawTexture(new Rect(0, 0, vw, vh), Texture2D.whiteTexture); GUI.color = gc;
        float x = Mathf.Lerp(vw / 2, vw - 60, u), y = Mathf.Lerp(vh * .45f, 40, u);
        UI.Icon(new Rect(x - r, y - r, r * 2, r * 2), relicIcon);
    }

    // a finished carving pops off in the middle of the screen like a relic, then flies to the corner
    static string artKey; static float artT = -1;
    public static void ArtFly(string key) { artKey = key; artT = 0; }
    public static void ArtFlyDraw()
    {
        if (artT < 0 || Event.current.type != EventType.Repaint) return; artT += Time.unscaledDeltaTime; float p = artT / 1.9f;
        if (p >= 1) { artT = -1; return; }
        float s = p < .35f ? Mathf.Lerp(0, 1.7f, p / .35f) : p < .6f ? 1.7f : Mathf.Lerp(1.7f, .35f, (p - .6f) / .4f);
        float u = p < .6f ? 0 : (p - .6f) / .4f, r = 56 * s;
        float x = Mathf.Lerp(vw / 2, vw - 60, u), y = Mathf.Lerp(vh * .45f, 40, u);
        Mini.DrawShape(new Rect(x - r, y - r, r * 2, r * 2), artKey, Mini.ShapeCol(artKey));
    }

    static void Floaters()
    { RelicFlyDraw(); if (!Mini.On) ArtFlyDraw();
        foreach (var f in floaters)
        {
            float k = f.t / f.dur; float e = 1 - Mathf.Pow(1 - k, 2.2f); // roughly cubic-bezier(.2,.7,.4,1)
            float x, y, sc, a;
            if (e < .18f) { float u = e / .18f; x = f.x + f.dx * .3f * u; y = f.y + f.dy * .35f * u; sc = Mathf.Lerp(.4f, 1.25f, u); a = u; }
            else { float u = (e - .18f) / .82f; x = Mathf.Lerp(f.x + f.dx * .3f, f.x + f.dx, u); y = Mathf.Lerp(f.y + f.dy * .35f, f.y + f.dy, u); sc = Mathf.Lerp(1.25f, 1, u); a = 1 - u; }
            float sz = f.size * sc; var r = new Rect(x - 300, y - sz, 600, sz * 2);
            Text(new Rect(r.x, r.y + 1.5f, r.width, r.height), f.s, sz, new Color(0, 0, 0, .8f * a), true, TextAnchor.MiddleCenter);
            Text(r, f.s, sz, A(f.c, a), true, TextAnchor.MiddleCenter);
        }
    }

    // ---------- wallet
    static float Chip(float x, string icon, string text, bool full = false, float pop = 0, Color? tc = null, float ts = 17)
    {
        float tw = TextW(text, ts, true), w = 6 + 24 + 7 + tw + 14, h = 32;
        var r = new Rect(x, 8, w, h); var m = GUI.matrix;
        if (pop > 0) GUIUtility.ScaleAroundPivot(Vector2.one * (1 + pop), r.center * s);
        Box(r, full ? Hex("#3a140ddd") : chipBg, h / 2); Border(r, full ? Hex("#ff6a50") : chipLine, 1, h / 2);
        Icon(new Rect(x + 6, 12, 24, 24), icon);
        Text(new Rect(x + 37, 8, tw + 4, h), text, ts, tc ?? (full ? Hex("#ff9a80") : cream), true, TextAnchor.MiddleLeft);
        GUI.matrix = m; return w;
    }
    static void Wallet(State S)
    {
        float x = 8, pop = popT < .35f ? Mathf.Sin(popT / .35f * Mathf.PI) * .14f : 0;
        x += Chip(x, "coin", N(S.coins), false, pop) + 6;
        x += Chip(x, "bag", S.Bag() + "/" + S.Cap(), S.Bag() >= S.Cap()) + 6;
        if (Income.PerMin > 0) x += Chip(x, "up", N(Income.PerMin) + "/min", false, 0, mute, 13) + 6;
        if (S.pet != null && PETS.ContainsKey(S.pet)) x += Chip(x, PETS[S.pet].i, S.pet == "cat" ? "+5% crew" : S.pet == "dog" ? "fells trees" : S.pet == "salamander" ? "picks herbs" : S.pet == "parrot" ? "+10% treasure" : "rams rocks") + 6;
        int si = World.I.seaIdx; Chip(x, new[] { "spring", "summer", "autumn", "winter" }[si], SEAS[si].n, false, 0, mute, 13);
    }

    // ---------- goal card
    static float goalBot = 110, realmBot = 156;   // the cards below start under the ones above, so nothing overlaps
    static void Goal(State S)
    {
        float w = Mathf.Min(230, W * .55f), x = 8, y = 50; string b, sm; float prog = -1; string ic = null;
        if (Game.realm == "hunt") { goalBot = y + Hunt.GoalCard(x, y, w); return; }
        string nm = Game.realm == "mine" ? "Mine" : Game.realm == "herb" ? "Herb Wilds" : Game.realm == "isle" ? "Lost Isles" : "Forest"; int NR = Game.Cnt();
        if (Game.realm == "base") { ic = "home"; b = "Your base"; sm = "The portals lead to the other realms"; }
        else
        {
            var D = DIST[Game.Off() + Mathf.Min(S.level, NR - 1)];
            if (S.level > NR - 1) { ic = "trophy"; b = nm + " fully cleared"; sm = "Press L to make it ENDLESS, or rebirth"; }
            else if (S.prog >= D.goal) { ic = "sword"; b = nm + " " + D.num + " · " + D.n; sm = "Defeat the guardian to open the next district"; }
            else { b = nm + " " + D.num + (Rules.Loop(Game.realm) > 0 ? "" : "/" + NR) + " · " + D.n; sm = (D.dig ? "Dig up treasures " : D.rock ? "Break rocks " : D.herb ? "Cut herbs " : "Fell trees ") + S.prog + " / " + D.goal + " · reward " + N(D.reward) + (Rules.Best(Game.realm) > Data.Count(Game.realm) ? " · record " + Rules.Best(Game.realm) : ""); prog = S.prog / (float)D.goal; }
        }
        float iw = ic != null ? 20 : 0, hb = TextH(b, 14, w - 20 - iw, true), hs = TextH(sm, 11, w - 20, true), h = 6 + hb + hs + (prog >= 0 ? 12 : 0) + 6;
        var r = new Rect(x, y, w, h); goalBot = r.yMax; Panel(r, Hex("#15100bd9"), Hex("#ffe2a855"), 8);
        if (ic != null) Icon(new Rect(x + 10, y + 6, 16, 16), ic);
        Text(new Rect(x + 10 + iw, y + 5, w - 20 - iw, hb), b, 14, Color.white, true, TextAnchor.UpperLeft, true, false, true);
        Text(new Rect(x + 10, y + 5 + hb, w - 20, hs), sm, 11, mute, true, TextAnchor.UpperLeft, true);
        if (prog >= 0) { var br = new Rect(x + 10, y + 5 + hb + hs + 4, w - 20, 8); Box(br, Hex("#000000bb"), 4); if (prog > 0) Grad(new Rect(br.x, br.y, br.width * Mathf.Clamp01(prog), 8), Hex("#ffe070"), Hex("#d99112"), 4); }
    }

    // ---------- realm bar
    static void Realms(State S)
    {
        float x = 8, y = goalBot + 6; realmBot = y + 36;
        foreach (var (r, ic, nm) in new[] { ("base", "home", "Base"), ("wood", "tree", "Forest"), ("mine", "pick", "Mine"), ("herb", "herb", "Herbs"), ("isle", "map", "Isles"), ("hunt", "deer", "Hunt") })
        {
            if (r == "herb" && S.herbOpen == 0) continue;
            if (r == "hunt" && S.cls != "skinner" && Hunt.Get("seen") == 0 && !Settings.free) continue;
            string sub = r == "hunt" ? (Hunt.All() ? "Cleared" : "Tier " + (Hunt.Cur() + 1)) : r == "base" ? "Home" : S.lv[r] >= Data.Count(r) ? "Cleared" : "Level " + (Rules.Depth(r) + 1);
            float tw = TextW(nm, 12) + 16, w = Mathf.Max(tw, TextW(sub, 10)) + 18, h = 36; var rr = new Rect(x, y, w, h); bool on = r == Game.realm;
            if (on) Box(new Rect(rr.x - 3, rr.y - 3, rr.width + 6, rr.height + 6), Hex("#ffc43b22"), 11);
            Box(rr, on ? Hex("#3a2a10e6") : Hex("#14100bd9"), 8); Border(rr, on ? Hex("#ffd66b") : Hex("#ffffff30"), 1, 8);
            Icon(new Rect(x + w / 2 - tw / 2, y + 4, 14, 14), ic);
            Text(new Rect(x + w / 2 - tw / 2 + 16, y + 3, tw, 16), nm, 12, Color.white, false, TextAnchor.MiddleLeft);
            Text(new Rect(x, y + 18, w, 14), sub, 10, mute, false, TextAnchor.MiddleCenter);
            if (Click(rr) && !Menu.Open) Game.I.Travel(r);
            x += w + 5;
        }
    }

    // ---------- power-ups
    static string b0(string k) { return BUFFS[k].d; } // what the power-up does, shown beside its timer
    static void Buffs(State S)
    {
        // compact chips stacked down the left edge, clear of the screen centre
        float x = 8, y = realmBot + 8, h = 22, maxY = H - 170;
        foreach (var kv in Rules.buffs)
        {
            var b = BUFFS[kv.Key]; string t1 = Mathf.CeilToInt(kv.Value) + "s" + (string.IsNullOrEmpty(b0(kv.Key)) ? "" : " · " + b0(kv.Key));
            float w = 6 + 16 + 4 + TextW(t1, 11, true) + 8;
            if (y + h > maxY && y > realmBot + 8) { y = realmBot + 8; x += 70; }
            var r = new Rect(x, y, w, h); var c = Painter.Hex(b.c);
            Box(r, Hex("#1a140de6"), 8); Border(r, c, 1, 8);
            Icon(new Rect(x + 6, y + 3, 16, 16), b.i);
            Text(new Rect(x + 26, y + 2, w, 16), t1, 11, Color.white, true);
            float frac = Mathf.Min(1, kv.Value / (b.t * (1 + S.up["long"] * .15f)));
            Box(new Rect(x + 2, y + h - 3, (w - 4) * frac, 2), c, 1);
            y += h + 3;
        }
    }

    // ---------- backpack line
    static string PackInfo(State S)
    {
        int n = S.Bag(); bool full = n >= S.Cap(); var l = new List<string>();
        foreach (var kv in S.inv) if (kv.Value > 0) l.Add(ITEMS[kv.Key].n + " " + kv.Value);
        string next = ""; ShopItem best = null; long bc = 0;
        foreach (var s in SHOP) { if (S.up[s.k] >= Rules.Limit(s)) continue; long c = Rules.Price(s); if (best == null || c < bc) { best = s; bc = c; } }
        if (best != null) next = " · Next: " + best.n + (bc <= S.coins ? " (ready!)" : " in " + N(bc - S.coins));
        return "Backpack " + n + "/" + S.Cap() + (l.Count > 0 ? " · " + string.Join(", ", l) : "") + (full ? " · full, go to the market" : "") + " · " + N(S.coins) + " coins" + next;
    }

    // ---------- buttons in the right column
    static void Corner(State S)
    {
        int can = 0; foreach (var s in SHOP) if (S.up[s.k] < Rules.Limit(s) && S.coins >= Rules.Price(s)) can++;
        Color bg = Hex("#1a140dcc");
        string o = "Upgrades (Tab)" + (can > 0 ? " · " + can + " affordable" : "");
        float w = TextW(o, 13) + 24; if (Btn(new Rect(W - 8 - w, 136, w, 26), o, bg, Color.white, 13, true, 6)) Menu.Toggle(true);
        string f = "Full screen"; w = TextW(f, 13) + 20; if (Btn(new Rect(W - 8 - w, 170, w, 26), f, bg, Color.white, 13, true, 6)) Screen.fullScreen = !Screen.fullScreen;
        string m = Synth.muted ? "Sound off" : "Sound on"; w = TextW(m, 13) + 20; if (Btn(new Rect(W - 8 - w, 204, w, 26), m, bg, Color.white, 13, true, 6)) Settings.ToggleMute();
    }

    // ---------- hotbar
    static readonly (string nm, string key, int slot, string fg)[] TOOLBAR = { ("Axe", "axe", 0, "a"), ("Pickaxe", "pick", 1, "p"), ("Sickle", "sickle", Game.SICKLE, "s"), ("Shovel", "shovel", Game.SHOVEL, "d") };
    static float HotHalf { get { return ((Game.S.herbOpen != 0 ? 4 : 3) * 63 - 5) / 2f; } }
    static void Hotbar()
    {
        float w = 58, h = 60, gap = 5, x0 = W / 2 - HotHalf, y = H - 8 - h; int i = -1;
        foreach (var (nm, key, slot, fg) in TOOLBAR)
        {
            if (slot == Game.SICKLE && Game.S.herbOpen == 0) continue; i++;
            var r = new Rect(x0 + i * (w + gap), y, w, h); bool on = Game.tool == slot;
            if (on) Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Hex("#ffc43b33"), 12);
            Box(r, on ? Hex("#3a2a10e6") : Hex("#14100bcc"), 8); Border(r, on ? Hex("#ffd66b") : Hex("#ffffff30"), 2, 8);
            Text(new Rect(r.x + 5, r.y + 2, 20, 14), Settings.KeyName(key), 11, Hex("#ffd66b"), true);
            Icon(new Rect(r.x + 17, r.y + 6, 24, 24), key);
            int tier = Mathf.Clamp(Game.S.fg[fg], 0, Data.FG.Length - 1); var F = Data.FG[tier]; // what the tool is made of
            Text(new Rect(r.x, r.y + 31, w, 13), F.n.Replace("Runed ", ""), 10, Painter.Hex(F.col), true, TextAnchor.MiddleCenter);
            Text(new Rect(r.x, r.y + 44, w, 13), nm, 10, Color.white, false, TextAnchor.MiddleCenter);
            if (Click(r) && !Menu.Open) Game.I.Select(slot);
        }
    }

    // ---------- health bars over what you are working on
    // worker names, drawn as screen text so they stay sharp at any distance
    static void Names()
    {
        var cam = Game.I.cam; if (cam == null) return;
        void Tag(Vector3 at, string text, Color c, float size)
        {
            var sp = cam.WorldToScreenPoint(R.W(at)); if (sp.z < 0 || sp.z > 34) return;
            float fs = Mathf.Round(size * Mathf.Clamp(9 / Mathf.Max(1, sp.z), .75f, 1.25f));
            Text(new Rect(sp.x / s - 100, (Screen.height - sp.y) / s - fs, 200, fs + 6), text, fs, c, true, TextAnchor.MiddleCenter, false, false, true);
        }
        foreach (var b in Game.helpers)
            if (b.g.gameObject.activeSelf) Tag(new Vector3(b.x, 2.2f, b.z), b.w.n, Hex(b.w.c == "miner" ? "#ffd9a0" : b.w.c == "botanist" ? "#e0c8ff" : b.w.c == "finder" ? "#ffe9a0" : "#c8f0b0"), 16);
        if (Game.I.CatAsleep) for (int i = 0; i < 3; i++)
            { float u = (Game.clock * .5f + i / 3f) % 1; var p = Game.I.PetPos; Tag(new Vector3(p.x + u * .4f, .8f + u * .9f, p.z), "z", new Color(.85f, .9f, 1, 1 - u), 12 + u * 10); }
    }
    static void Bars()
    {
        var cam = Game.I.cam; if (cam == null) return;
        var list = new List<Node>(); var aim = Game.aimT; if (aim != null && (aim.boss || aim.minion)) aim = null; if (aim != null) list.Add(aim);
        foreach (var l in World.I.all) foreach (var t in l) if (t.barT > 0 && t != aim && t.state == "up" && t.g.gameObject.activeSelf && list.Count < 3) list.Add(t);
        foreach (var t in list)
        {
            if (t.state != "up") continue;
            float max = t.max, r = Mathf.Clamp01(t.hp / max);
            var sp = cam.WorldToScreenPoint(R.W(new Vector3(t.x, t.dig ? 1.1f : t.rock ? 1.75f : t.herb ? 1.9f : 2.15f, t.z))); if (sp.z < 0) continue;
            float x = Mathf.Clamp(sp.x / s, 100, W - 100), y = Mathf.Clamp((Screen.height - sp.y) / s, 150, Mathf.Max(150, H * .42f));
            float jolt = t.bump > .3f ? Mathf.Sin(Game.clock * 80) * 6 * t.bump : 0;
            int need = Game.ToolOf(t); string note = t == aim && Game.tool != need ? "Equip the " + (need == 1 ? "pickaxe (" + Settings.KeyName("pick") : need == Game.SHOVEL ? "shovel (" + Settings.KeyName("shovel") : need == Game.SICKLE ? "sickle (" + Settings.KeyName("sickle") : "axe (" + Settings.KeyName("axe")) + ")" : "";
            float bw = 176, bh = 5 + 16 + 3 + 11 + (note != "" ? 16 : 0) + 6; var rect = new Rect(x + jolt - bw / 2, y - bh, bw, bh);
            var m = GUI.matrix; float sc = 1 + t.bump * .16f; GUIUtility.ScaleAroundPivot(new Vector2(sc, sc), new Vector2(x + jolt, y) * s);
            Panel(rect, Hex("#15100bd9"), Hex("#ffe2a855"), 8);
            Text(new Rect(rect.x + 8, rect.y + 4, bw - 16, 16), t.Kd.n, 13, Color.white, true, TextAnchor.MiddleLeft, false, false, true);
            Text(new Rect(rect.x + 8, rect.y + 4, bw - 16, 16), Num(Mathf.Max(0, Mathf.Ceil(t.hp * 10) / 10)) + " / " + Num(max), 13, mute, true, TextAnchor.MiddleRight);
            var br = new Rect(rect.x + 8, rect.y + 23, bw - 16, 11); Box(br, Hex("#000000bb"), 3);
            Box(new Rect(br.x, br.y, br.width * t.ghost, br.height), Color.white, 3);
            if (r > 0) Grad(new Rect(br.x, br.y, br.width * r, br.height), Hex(r > .6f ? "#a6f06a" : r > .3f ? "#ffe070" : "#ff8a70"), Hex(r > .6f ? "#3f9e2c" : r > .3f ? "#d99112" : "#c8261a"), 3);
            for (float sx = 19; sx < br.width; sx += 20) Box(new Rect(br.x + sx, br.y, 1, br.height), Hex("#00000088"));
            if (note != "") Text(new Rect(rect.x, br.yMax + 1, bw, 16), note, 12, gold, true, TextAnchor.MiddleCenter);
            GUI.matrix = m;
        }
    }
    static string Num(float v) { return v.ToString("0.##########", System.Globalization.CultureInfo.InvariantCulture); }
    // health bar timers and the white "ghost" that trails the fill
    public static void BarTick(float dt)
    {
        var aim = Game.aimT;
        foreach (var l in World.I.all) foreach (var t in l)
            {
                if (t.barT > 0) t.barT -= dt;
                if (t.barT > 0 || t == aim) { float r = Mathf.Clamp01(t.hp / t.max); t.ghost = Mathf.Max(r, t.ghost - (t.bump > .35f ? 0 : dt * .9f)); t.bump *= Mathf.Exp(-4 * dt); }
            }
    }

    // ---------- minimap (the 240 px canvas, shown at 120 css px)
    static void Map(State S)
    {
        if (Event.current.type != EventType.Repaint) return;
        var me = Game.me; float z = 3, cx = W - 8 - 60, cy = 8 + 60, cs = Mathf.Cos(me.yaw), sn = Mathf.Sin(me.yaw);
        // canvas units (240 px) relative to the centre, rotated like ctx.rotate(me.yaw), to screen pixels
        Vector2 Scr(float px, float py) { float rx = px * cs - py * sn, ry = px * sn + py * cs; return new Vector2((cx + rx * .5f) * s, Screen.height - (cy + ry * .5f) * s); }
        Vector2 Fix(float px, float py) { return new Vector2((cx + px * .5f) * s, Screen.height - (cy + py * .5f) * s); }
        Vector2 Clip(Vector2 p) { float d = p.magnitude; if (d > 116) p *= 116 / d; return Scr(p.x, p.y); }
        GL.PushMatrix(); GlMat().SetPass(0); GL.LoadPixelMatrix();
        GL.Begin(GL.TRIANGLES);
        void Tri(Vector2 a, Vector2 b, Vector2 c, Color col) { GL.Color(col); GL.Vertex3(a.x, a.y, 0); GL.Vertex3(b.x, b.y, 0); GL.Vertex3(c.x, c.y, 0); }
        void Disc(Vector2 c0, float r, Color col)
        {
            float rr = r * .5f * s;
            for (int i = 0; i < 20; i++) { float a0 = i / 20f * Mathf.PI * 2, a1 = (i + 1) / 20f * Mathf.PI * 2; Tri(c0, c0 + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * rr, c0 + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * rr, col); }
        }
        Disc(Fix(0, 0), 118, Hex("#ffffff88")); Disc(Fix(0, 0), 116, Hex("#122016c0"));
        if (Game.realm != "base" && Game.realm != "hunt")
            for (int i = 0; i < Game.Cnt(); i++)
            {
                float a = Mathf.PI / 2 - World.GateAngle(i), ox = -me.x * z, oz = -me.z * z, h = Data.Sec(Game.realm) / 2 * Mathf.Deg2Rad;
                var col = !Game.Open(i + Game.Off()) ? Hex("#5a141499") : i == S.level ? Hex("#ffd23f33") : Hex("#5ac85a22");
                Vector2 P(float aa, float rr) { return new Vector2(ox + Mathf.Cos(aa) * rr, oz + Mathf.Sin(aa) * rr); }
                for (int u = 0; u < 8; u++) for (int v = 0; v < 6; v++)
                    {
                        float a0 = a - h + 2 * h * u / 8, a1 = a - h + 2 * h * (u + 1) / 8, r0 = Mathf.Lerp(27 * z, ROUT * z, v / 6f), r1 = Mathf.Lerp(27 * z, ROUT * z, (v + 1) / 6f);
                        var p00 = P(a0, r0); var p01 = P(a0, r1); var p10 = P(a1, r0); var p11 = P(a1, r1);
                        if (p00.magnitude > 130 && p01.magnitude > 130 && p10.magnitude > 130 && p11.magnitude > 130) continue;
                        Tri(Clip(p00), Clip(p10), Clip(p11), col); Tri(Clip(p00), Clip(p11), Clip(p01), col);
                    }
            }
        bool In(float px, float py) { return px * px + py * py < 116 * 116; }
        void Dot(float wx, float wz, string col, float r) { float px = (wx - me.x) * z, py = (wz - me.z) * z; if (In(px, py)) Disc(Scr(px, py), r, Hex(col)); }
        void Sq(float px, float py, Color c, float half) { Tri(Scr(px - half, py - half), Scr(px + half, py - half), Scr(px + half, py + half), c); Tri(Scr(px - half, py - half), Scr(px + half, py + half), Scr(px - half, py + half), c); }
        string[] tc = { "#3f8a55", "#6f9a30", "#d5e06a" }, rc = { "#b9bec4", "#111111", "#ff8c3a", "#6fe0ff" };
        foreach (var t in World.I.trees) if (t.state == "up" && t.g.gameObject.activeSelf) Dot(t.x, t.z, tc[t.k], 5);
        foreach (var t in World.I.rocks) if (t.state == "up" && t.g.gameObject.activeSelf) { float px = (t.x - me.x) * z, py = (t.z - me.z) * z; if (In(px, py)) Sq(px, py, Hex(rc[t.k]), 3); }
        foreach (var t in World.I.herbs) if (t.state == "up" && t.g.gameObject.activeSelf) Dot(t.x, t.z, "#" + t.Kd.col.ToString("x6"), 4);
        foreach (var t in World.I.digs) if (t.found && !t.big && t.state == "up" && t.g.gameObject.activeSelf) Dot(t.x, t.z, "#ffd23f", 5); // only what the detector already found
        foreach (var l in Game.logs) Dot(l.m.localPosition.x, l.m.localPosition.z, "#c08a54", 3);
        foreach (var b in Game.helpers) if (b.g.gameObject.activeSelf) Dot(b.x, b.z, "#ffffff", 4);
        // the sawmill and orbs stick to the rim when far away
        void Rim(float wx, float wz, Color col, bool sq)
        {
            float dx = (wx - me.x) * z, dz = (wz - me.z) * z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > 104) { dx *= 104 / d; dz *= 104 / d; }
            if (sq) Sq(dx, dz, col, 10); else Disc(Scr(dx, dz), 8, col);
        }
        Rim(0, -3.4f, Hex("#ff8a2a"), true);
        if (Game.realm != "base" && S.level < Game.Cnt()) { var q = World.Polar(World.GateAngle(S.level), 44); Rim(q.x, q.y, Hex("#ffe14a"), false); }
        if (Game.realm == "isle" && Game.BigSpot is Vector2 bg) Rim(bg.x, bg.y, Hex("#ff4030"), true);
        foreach (var o in Game.orbs) Rim(o.x, o.z, Painter.Hex(BUFFS[o.type].c), false);
        Tri(Fix(0, -13), Fix(8, 8), Fix(-8, 8), Color.white);
        GL.End(); GL.PopMatrix();
    }
}
