using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using static Data;
using static UI;

// The Workshop dialog (tabs Upgrades, Cosmetics, Crew, Relics, Prestige) and the
// village station dialogs, drawn like the web game's #menu and #station panels.
public static partial class Menu
{
    public static bool work; public static string station; static string tab = "up";
    public static bool Open { get { return work || station != null; } }
    static float scroll, contentH, stScroll, stH; static float rbArm = -10;
    static State S { get { return Game.S; } }
    static bool Base { get { return Game.realm == "base"; } }

    static readonly Color cream = Hex("#fff3dc"), mute = Hex("#b5ab97"), mute2 = Hex("#d8cbb0"), accent = Hex("#eca352"), goldT = Hex("#ffd66b"), green = Hex("#8ee86a"), secC = Hex("#d9b97a");

    public static void Toggle(bool open)
    {
        if (station != null) return;
        work = open; if (open) { Cursor.lockState = CursorLockMode.None; scroll = 0; }
    }
    public static void OpenStation(string id) { if (id == "mirror") { Overlay.OpenMirror(); return; } if ((id == "gear" || id == "forge") && !Game.I.AtBench(id)) return; station = id; stScroll = 0; Cursor.lockState = CursorLockMode.None; }
    public static void CloseStation() { station = null; Mini.Reset(); forgeHits = 0; forgeDone = null; }
    static void Done() { S.Save(); Village.I.Refresh(); }

    public static void Draw()
    {
        var e = Event.current;
        if (work) Workshop(e);
        if (station != null) Station(e);
    }

    // ================= workshop
    static float hdrH = 58, x0, cw, sy;
    static void Workshop(Event e)
    {
        if (Mini.On) { Mini.Draw(e); return; } // the accessory crafting mini game plays over the workshop
        Grad(new Rect(0, 0, W, H), Hex("#2b2114f2"), Hex("#0f0b07f5"));
        cw = Mathf.Min(980, W) - 32; x0 = (W - cw) / 2;
        if (e.type == EventType.ScrollWheel) { scroll = Mathf.Clamp(scroll + e.delta.y * 22, 0, Mathf.Max(0, contentH - (H - hdrH))); e.Use(); }
        scroll = Mathf.Clamp(scroll, 0, Mathf.Max(0, contentH - (H - hdrH)));
        sy = hdrH - scroll; float top = sy;
        UI.clickTop = hdrH;
        switch (tab)
        {
            case "up": Upgrades(); break;
            case "co": Cosmetics(); break;
            case "cr": Crew(); Companions(); break;
            case "ac": Accessories(); break;
            case "rl": Relics(); break;
            case "bk": BookTab(); break;
            case "hu": HuntTab(); break;
            case "pr": Prestige(); break;
        }
        contentH = sy - top + 24; UI.clickTop = 0;
        Header();
    }
    static bool Hit(Rect r, bool enabled = true) { return Click(r, enabled); }
    static bool Vis(Rect r) { return r.yMax > hdrH - 4 && r.y < H; }

    static void Header()
    {
        float inner = Mathf.Min(948, W - 32), hx = (W - inner) / 2;
        string[][] tabs = { new[] { "up", "up", "Upgrades", "" }, new[] { "co", "palette", "Cosmetics", "" }, new[] { "cr", "people", "Crew", "" }, new[] { "ac", "ring", "Accessories", S.acc.Count > 0 ? "· " + S.acc.Count : "" }, new[] { "bk", "scroll", "Book", Book.DoneCount() > 0 ? "· " + Book.DoneCount() : "" }, new[] { "rl", "urn", "Relics", RelicN() > 0 ? "· " + RelicN() : "" }, new[] { "pr", "acorn", "Prestige", S.acorns > 0 ? "· " + S.acorns : "" } };
        if (S.cls == "skinner" || Hunt.Get("seen") > 0 || Settings.free) { var tl = new System.Collections.Generic.List<string[]>(tabs); tl.Insert(3, new[] { "hu", "deer", "Hunt", "" }); tabs = tl.ToArray(); }
        float tabsW = 6; foreach (var t in tabs) tabsW += TabW(t) + 4;
        string coins = N(S.coins); float chipW = 12 + 16 + 6 + TextW(coins, 15, true) + 12;
        string bulkT = "Buy " + (Rules.bulk == 0 ? "max" : "×" + Rules.bulk); float bulkW = TextW("Buy max", 15, true) + 28, // room is kept on every tab so nothing moves
             closeW = TextW("Close · Tab", 15, true) + 28;
        float titleW = TextW("Workshop", 22, true, true) + 16, need = titleW + tabsW + 10 + chipW + 10 + bulkW + 10 + closeW;
        bool two = need > inner; hdrH = two ? 104 : 58;
        Box(new Rect(0, 0, W, hdrH), Hex("#14100aee")); Box(new Rect(0, hdrH - 1, W, 1), Hex("#ffffff14"));
        float y = 12, x = hx;
        Text(new Rect(x, y, titleW, 34), "Workshop", 22, cream, true, TextAnchor.MiddleLeft, false, true);
        float tx = two ? hx : x + titleW, ty = two ? 58 : y;
        // right side
        float rx = hx + inner - closeW;
        if (Pill(new Rect(rx, y, closeW, 34), "Close · Tab", accent, Hex("#25170a"), 15)) Toggle(false);
        rx -= bulkW + 10; if (tab == "up") { if (Pill(new Rect(rx, y, bulkW, 34), bulkT, Hex("#221d17"), Hex("#efe8da"), 15, true, Hex("#4a4030"))) Rules.bulk = Rules.bulk == 1 ? 10 : Rules.bulk == 10 ? 0 : 1; }
        rx -= chipW + 10; var cr = new Rect(rx, y, chipW, 34); Box(cr, Hex("#ffffff10"), 17); Border(cr, Hex("#ffffff18"), 1, 17);
        Icon(new Rect(rx + 12, y + 9, 16, 16), "coin"); Text(new Rect(rx + 34, y, chipW, 34), coins, 15, Hex("#ffe9a8"), true, TextAnchor.MiddleLeft);
        // tabs
        var nav = new Rect(tx, ty, tabsW, 34); Box(nav, Hex("#ffffff0d"), 17);
        float bx = tx + 3;
        foreach (var t in tabs)
        {
            float w = TabW(t); var r = new Rect(bx, ty + 3, w, 28); bool on = tab == t[0];
            if (on) Box(r, accent, 14); else if (Hover(r)) Box(r, Hex("#ffffff0a"), 14);
            Icon(new Rect(bx + 12, ty + 9, 16, 16), t[1]);
            Text(new Rect(bx + 32, ty + 3, w - 32, 28), t[2] + (t[3] != "" ? " " + t[3] : ""), 14, on ? Hex("#25170a") : mute, true, TextAnchor.MiddleLeft);
            if (Click(r)) { tab = t[0]; scroll = 0; }
            bx += w + 4;
        }
    }
    static float TabW(string[] t) { return 32 + TextW(t[0] == "pr" ? t[2] + " · 000" : t[2] + (t[3] != "" ? " " + t[3] : ""), 14, true) + 14; }
    static int RelicN() { int n = 0; foreach (var v in S.bk.Values) if (v != 0) n++; return n; }

    // ---------- layout pieces
    static void Sec(string t, string em = null, string btn = null, Action act = null, bool btnOn = true)
    {
        sy += 22; var st = t.ToUpperInvariant(); string spaced = string.Join("\u200a", st.ToCharArray());
        float w = TextW(spaced, 12, true); Text(new Rect(x0, sy, w + 4, 16), spaced, 12, secC, true, TextAnchor.MiddleLeft);
        float ex = x0 + w + 8; if (em != null) { Text(new Rect(ex, sy, 300, 16), em, 12, mute, false, TextAnchor.MiddleLeft); ex += TextW(em, 12) + 8; }
        float bw = btn != null ? TextW(btn, 13, true) + 26 : 0;
        GradH(new Rect(ex, sy + 8, x0 + cw - ex - (bw > 0 ? bw + 8 : 0), 1), A(secC, .33f), A(secC, 0));
        if (btn != null && Pill(new Rect(x0 + cw - bw, sy - 6, bw, 28), btn, btnOn ? accent : Hex("#221d17"), btnOn ? Hex("#25170a") : mute, 13, btnOn, Hex("#4a4030"))) act();
        sy += 16 + 10;
    }
    static void Note(string t, float mt = 14)
    {
        sy += mt; float h = TextH(t, 13, cw - 28) + 20; var r = new Rect(x0, sy, cw, h);
        if (Vis(r)) { Panel(r, Hex("#ffffff0c"), Hex("#ffffff18"), 12); Text(new Rect(x0 + 14, sy + 10, cw - 28, h - 20), t, 13, mute2, false, TextAnchor.UpperLeft, true); }
        sy += h;
    }
    static int Cols(float min, float gap = 10) { return Mathf.Max(1, Mathf.FloorToInt((cw + gap) / (min + gap))); }
    static void Grid(int n, float min, Func<int, float, float> hOf, Action<int, Rect> draw, float gap = 10)
    {
        int cols = Cols(min, gap); float colW = (cw - gap * (cols - 1)) / cols;
        for (int i = 0; i < n; i += cols)
        {
            float rh = 0; for (int j = i; j < Mathf.Min(n, i + cols); j++) rh = Mathf.Max(rh, hOf(j, colW));
            for (int j = i; j < Mathf.Min(n, i + cols); j++) { var r = new Rect(x0 + (j - i) * (colW + gap), sy, colW, rh); if (Vis(r)) draw(j, r); }
            sy += rh + gap;
        }
        if (n > 0) sy -= gap;
    }

    // the .up card: icon tile, name, description, pips and a cost pill
    class Card { public string icon, nm, ds, cost; public int pips = -1, lv; public bool levelText, maxed, no, disabled, lockDim, grey; public Color? swatch; }
    // huge prices (level 50+) would squeeze the card text, so numbers from a billion up are shortened: 564T
    static string CT(string t)
    {
        if (t == null) return null;
        return System.Text.RegularExpressions.Regex.Replace(t, @"\d{1,3}(,\d{3}){3,}", m =>
        {
            double v = double.Parse(m.Value.Replace(",", "")); string[] u = { "M", "B", "T", "Qa", "Qi" }; int i = 0; v /= 1e6;
            while (v >= 1000 && i < u.Length - 1) { v /= 1000; i++; }
            return (v >= 100 ? v.ToString("0") : v.ToString("0.#")) + u[i];
        });
    }
    static float CostW(Card c) { if (c.cost == null) return 0; return c.no ? 96 : TextW(CT(c.cost), 13, true) + 22; }
    static float CardH(Card c, float w)
    {
        float tw = w - 24 - 46 - 12 - (c.cost != null ? CostW(c) + 12 : 0);
        float h = TextH(c.nm, 14, tw, true) + 2 + TextH(c.ds, 12, tw) + (c.pips >= 0 || c.levelText ? 3 + 8 : 0);
        if (c.no && c.cost != null) h = Mathf.Max(h, TextH(c.cost, 11, 76) + 12);
        return Mathf.Max(46, h) + 22;
    }
    static bool DrawCard(Card c, Rect r)
    {
        bool hover = !c.disabled && Hover(r);
        var rr = hover ? new Rect(r.x, r.y - 2, r.width, r.height) : r; float a = c.lockDim ? .5f : 1;
        if (hover) Grad(rr, Hex("#eca35222"), Hex("#eca3520a"), 14); else Grad(rr, Hex("#ffffff0c"), Hex("#ffffff05"), 14);
        Border(rr, hover ? Hex("#eca352aa") : Hex("#ffffff14"), 1, 14);
        var ib = new Rect(rr.x + 12, rr.y + rr.height / 2 - 23, 46, 46); Box(ib, A(Hex(c.lockDim ? "#ffd66b22" : "#ffffff16"), a), 12); Border(ib, A(Hex("#ffffff18"), a), 1, 12);
        if (c.swatch.HasValue)
        {
            var sw = c.swatch.Value; var sr = new Rect(ib.center.x - 13, ib.center.y - 13, 26, 26);
            Box(new Rect(sr.x - 5, sr.y - 5, 36, 36), A(sw, .25f), 18); Box(sr, sw, 13); Border(sr, Hex("#ffffff55"), 2, 13);
        }
        else Icon(new Rect(ib.x + 11, ib.y + 11, 24, 24), c.icon, a * (c.disabled ? .85f : 1), c.grey || (c.disabled && c.lockDim));
        float cwid = c.cost != null ? CostW(c) : 0, tx = rr.x + 12 + 46 + 12, tw = rr.width - (tx - rr.x) - 12 - (cwid > 0 ? cwid + 12 : 0);
        float hn = TextH(c.nm, 14, tw, true), hd = TextH(c.ds, 12, tw), th = hn + 2 + hd + (c.pips >= 0 || c.levelText ? 11 : 0), ty = rr.y + rr.height / 2 - th / 2;
        Text(new Rect(tx, ty, tw, hn), c.nm, 14, A(cream, a), true, TextAnchor.UpperLeft, true);
        Text(new Rect(tx, ty + hn + 2, tw, hd), c.ds, 12, A(mute, a), false, TextAnchor.UpperLeft, true);
        float py = ty + hn + 2 + hd + 3;
        if (c.levelText) Text(new Rect(tx, py - 3, 100, 14), "Level " + c.lv, 11, secC, true, TextAnchor.MiddleLeft);
        else if (c.pips > 0) for (int i = 0; i < c.pips; i++) { var p = new Rect(tx + i * 12, py, 9, 5); if (i < c.lv) GradH(p, goldT, accent, 3); else Box(p, Hex("#ffffff1c"), 3); }
        if (c.cost != null)
        {
            var cr = new Rect(rr.xMax - 12 - cwid, rr.y + rr.height / 2 - 14, cwid, 28); float ca = c.disabled && !c.maxed ? .55f : 1;
            if (c.no) Text(new Rect(cr.x - 4, rr.y, cr.width + 8, rr.height), c.cost, 11, mute, false, TextAnchor.MiddleCenter, true);
            else
            {
                var col = c.maxed ? green : goldT; Box(cr, A(new Color(0, 0, 0, .25f), ca), 14); Border(cr, A(col, .2f * ca), 1, 14);
                Text(cr, CT(c.cost), 13, A(col, ca), true, TextAnchor.MiddleCenter);
            }
        }
        return Hit(r, !c.disabled);
    }

    // ---------- upgrades
    static void Upgrades()
    {
        var groups = new List<string>(); foreach (var s in SHOP) if (!groups.Contains(s.g) && (s.g != "Endless" || Rules.MaxLoop() > 0)) groups.Add(s.g);
        foreach (var gname in groups)
        {
            string gg = gname; bool any = Array.Exists(SHOP, q => q.g == gg && S.up[q.k] < Rules.Limit(q) && S.coins >= Rules.Price(q));
            Sec(GN.TryGetValue(gname, out var gn) ? gn : gname, null, "Buy all available", () =>
            {
                var r = Rules.BuyAll(gg); if (r.n == 0) return; Game.I.Sfx("buy"); S.Save(); HUD.Toast("Bought " + r.n + (r.n == 1 ? " upgrade" : " upgrades") + " for " + Rules.N(r.cost) + " coins");
            }, any);
            var items = Array.FindAll(SHOP, s => s.g == gname && (S.herbOpen != 0 || (s.k != "sickle" && s.k != "press" && s.k != "compost" && s.k != "satchel"))); var cards = new Card[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var s = items[i]; int lv = S.up[s.k]; int lim = Rules.Limit(s); bool done = lv >= lim, pip = s.max > 0 && lim <= 12;
                cards[i] = new Card { icon = UIC.TryGetValue(s.k, out var ic) ? ic : null, nm = s.n, ds = s.d, pips = pip ? lim : -1, levelText = !pip, lv = lv, maxed = done, cost = done ? "Maxed" : Rules.Cost2(s), disabled = done || S.coins < Rules.Price(s) };
            }
            Grid(items.Length, 270, (i, w) => CardH(cards[i], w), (i, r) => { if (DrawCard(cards[i], r) && Rules.Buy(items[i])) { Game.I.Sfx("buy"); S.Save(); } });
        }
        if (S.herbOpen != 0)
        {
            Sec("Your potions", "Brew them at the Alchemy bench");
            var keys = POTIONS.Select(p => p.k).ToArray();
            Card Pc(int i) { var k = keys[i]; var b = BUFFS[k]; int have = State.Get(S.pot, k); bool on = Rules.Buff(k); return new Card { icon = k, nm = b.n, ds = b.d, cost = have > 0 ? "Drink (" + have + ")" + (on ? " · working" : "") : "None bottled", disabled = have == 0 }; }
            Grid(keys.Length, 270, (i, w) => CardH(Pc(i), w), (i, r) => { if (DrawCard(Pc(i), r) && Rules.Drink(keys[i])) Game.I.Sfx("power"); });
        }
        { int own = 0; foreach (var q in ART) if (State.Get(S.art, q.k) != 0) own++; Sec("Carvings", own + "/" + ART.Length); }
        Grid(ART.Length, 270, (i, w) => 54, (i, r) =>
        {
            var q = ART[i]; bool done = State.Get(S.art, q.k) != 0; float a = done ? 1 : .5f;
            Box(r, done ? Hex("#d9a35a14") : Hex("#ffffff07"), 12); Border(r, done ? Hex("#d9a35a66") : A(Hex("#ffffff14"), a), 1, 12);
            var ib = new Rect(r.x + 11, r.y + r.height / 2 - 17, 34, 34); Box(ib, A(Hex("#ffffff10"), a), 10);
            if (done) Mini.DrawShape(new Rect(ib.x + 5, ib.y + 5, 24, 24), q.k, Mini.ShapeCol(q.k)); else Text(ib, "?", 18, A(Color.white, .5f), true, TextAnchor.MiddleCenter);
            Text(new Rect(r.x + 55, r.y + 9, r.width - 64, 18), done ? q.n + " · " + Mini.QName(Rules.ArtQuality(q)) : "Not carved yet", 13, A(cream, a), true);
            Text(new Rect(r.x + 55, r.y + 27, r.width - 64, 18), done ? Rules.ArtText(q) : "Carve it at the carve bench: " + q.d, 12, A(mute, a), false, TextAnchor.UpperLeft, true);
        });
        Sec("Achievements", Rules.AchN() + "/" + ACH.Length + " · +" + Rules.AchN() * 2 + "% coins");
        Grid(ACH.Length, 270, (i, w) => 54, (i, r) =>
        {
            bool done = S.ach.ContainsKey(i.ToString()); float a = done ? 1 : .5f; var a2 = ACH[i]; bool hid = !done && Data.HiddenAch(a2.n);
            Box(r, done ? Hex("#8ee86a12") : Hex("#ffffff07"), 12); Border(r, done ? Hex("#8ee86a66") : A(Hex("#ffffff14"), a), 1, 12);
            var ib = new Rect(r.x + 11, r.y + r.height / 2 - 17, 34, 34); Box(ib, A(Hex("#ffffff10"), a), 10); Icon(new Rect(ib.x + 7, ib.y + 7, 20, 20), hid ? "lock" : Data.AchIcon(a2.n), a, !done);
            Text(new Rect(r.x + 55, r.y + 9, r.width - 64, 18), hid ? "Hidden achievement" : a2.n, 13, A(cream, a), true);
            Text(new Rect(r.x + 55, r.y + 27, r.width - 64, 18), hid ? "???" : a2.d + " · +" + N(a2.c) + " coins", 12, A(mute, a), false, TextAnchor.UpperLeft, true);
        });
    }

    // ---------- cosmetics
    static void Cosmetics()
    {
        
        foreach (var c in COSK)
        {
            Sec(COS[c].n); var items = COS[c].items;
            Card Mk(int i)
            {
                var it = items[i]; bool eq = Rules.CosEq(c) == it.id, own = it.cost == 0 || S.cosOwn.ContainsKey(c + ":" + it.id);
                return new Card { swatch = Painter.Hex(it.col), nm = it.n, ds = (c == "tool" ? "" : Rules.CosDesc(c, it.id) + " · ") + (eq ? "Equipped" : own ? "Owned" : "Costs " + N(it.cost) + " coins"), cost = eq ? "Equipped" : own ? "Equip" : N(it.cost) + " coins", maxed = eq, disabled = eq || (!own && S.coins < it.cost) };
            }
            Grid(items.Length, 270, (i, w) => CardH(Mk(i), w), (i, r) =>
            {
                if (!DrawCard(Mk(i), r)) return; var it = items[i]; string id = c + ":" + it.id;
                if (Rules.CosEq(c) == it.id) return;
                if (it.cost > 0 && !S.cosOwn.ContainsKey(id)) { if (S.coins < it.cost) return; S.coins -= it.cost; S.cosOwn[id] = 1; }
                S.cosEq[c] = it.id; if (c == "tool") Game.me.insp = 2.4f; Game.I.CosApply(); Game.I.Sfx("buy"); S.Save();
            });
        }
    }

    // ---------- accessories: rings and necklaces for you and every worker (2 rings and 1 necklace each)
    static string accType = "ring", accMetal = "iron", accStone = "emerald", accWho = "me";
    static readonly (string k, string n, int bonus, (string k, int n)[] extra)[] METALS = { ("iron", "Iron", 0, new (string, int)[0]), ("steel", "Steel", 12, new[] { ("coal", 3) }), ("gold", "Gold", 25, new[] { ("gold", 3000) }) };
    static void Chips(string label, string[] ids, string[] names, string cur, Action<string> pick)
    {
        sy += 6; float x = x0 + 96, h = 30; Text(new Rect(x0, sy + 4, 92, 22), label, 12, mute, true, TextAnchor.MiddleLeft);
        for (int i = 0; i < ids.Length; i++)
        {
            float bw = TextW(names[i], 13, true) + 26; if (x + bw > x0 + cw) { x = x0 + 96; sy += h + 4; }
            var r = new Rect(x, sy, bw, h); bool on = ids[i] == cur;
            if (Vis(r) && Pill(r, names[i], on ? accent : Hex("#221d17"), on ? Hex("#25170a") : cream, 13, true, Hex("#4a4030"))) pick(ids[i]);
            x += bw + 6;
        }
        sy += h + 4;
    }
    static (string k, string n, int bonus, (string k, int n)[] extra) Metal() { foreach (var m in METALS) if (m.k == accMetal) return m; return METALS[0]; }
    static (string k, int n)[] AccCost()
    {
        bool neck = accType == "necklace"; var c = new List<(string k, int n)> { (accStone, 1), ("iron", neck ? 3 : 1), ("gold", neck ? 300 : 150) };
        foreach (var e in Metal().extra) { int n = e.n * (neck ? 2 : 1), at = c.FindIndex(q => q.k == e.k); if (at >= 0) c[at] = (e.k, c[at].n + n); else c.Add((e.k, n)); }
        return c.ToArray();
    }
    static int StoneQ() { int n = S.cut[accStone], tot = State.Get(S.cq, accStone); return tot <= 0 ? 50 : Mathf.Clamp(tot / Mathf.Max(1, n), 0, 100); }
    static float MetalMul() { return accMetal == "gold" ? 1f : accMetal == "steel" ? .9f : .8f; }
    static void CraftAcc()
    {
        var cost = AccCost(); if (!Base || !Rules.Can(cost)) { Game.I.Sfx("deny"); return; }
        int tot = State.Get(S.cq, accStone), sq = StoneQ(); Rules.Pays(cost); S.cq[accStone] = Mathf.Max(0, tot - sq); S.Save();
        Mini.Build(accType, accStone, MetalMul(), accMetal); // the stone and band are paid: now the build mini game decides the quality
    }
    static void Accessories()
    {
        var ids = new List<string> { "me" }; var names = new List<string> { "You" }; foreach (var w in S.wk) { ids.Add(w.Id); names.Add(w.n); }
        if (!ids.Contains(accWho)) accWho = "me";
        Sec("Wearer", "each one wears 2 rings and 1 necklace");
        Chips("Give to", ids.ToArray(), names.ToArray(), accWho, v => accWho = v);
        int rings = S.acc.FindAll(p => p.on == accWho && p.t == "ring").Count, necks = S.acc.FindAll(p => p.on == accWho && p.t == "necklace").Count;
        Note("Rings " + rings + "/2 · Necklace " + necks + "/1. Press a piece below to put it on the chosen wearer; press it again to take it off. A full slot gives up its oldest piece.", 6);
        Sec("Craft a piece", Base ? "better materials make better quality" : "visit your Base to craft");
        Chips("Piece", new[] { "ring", "necklace" }, new[] { "Ring", "Necklace" }, accType, v => accType = v);
        var mi = new List<string>(); var mn = new List<string>(); foreach (var m in METALS) { mi.Add(m.k); mn.Add(m.n + " band"); }
        Chips("Band", mi.ToArray(), mn.ToArray(), accMetal, v => accMetal = v);
        Chips("Stone", new[] { "emerald", "diamond" }, new[] { "Emerald (" + S.cut["emerald"] + ")", "Diamond (" + S.cut["diamond"] + ")" }, accStone, v => accStone = v);
        var cost = AccCost(); int hi = Mathf.Min(100, Mathf.RoundToInt((StoneQ() * .2f + 80) * MetalMul()) + 5); bool can = Base && Rules.Can(cost);
        var cd = new Card { icon = accType + "_" + accStone, nm = "Craft " + (accType == "ring" ? "a ring" : "a necklace") + " with " + accStone + " and a " + Metal().n.ToLower() + " band", ds = "Costs " + Rules.Cs(cost) + ". Play the build mini game: this band and stone reach up to " + hi + "% quality. It gains random modifiers when it is made.", cost = "Craft", disabled = !can, lockDim = !can };
        Grid(1, 270, (i, w) => CardH(cd, w), (i, r) => { if (DrawCard(cd, r)) CraftAcc(); });
        var list = new List<Acc>(S.acc); list.Sort((a, b) => b.q.CompareTo(a.q));
        Sec("Your accessories", list.Count + " owned");
        if (list.Count == 0) Note("Nothing crafted yet. Cut a stone at the Gem cutter, then craft a ring or a necklace above.", 0);
        string Who(Acc p) { if (p.on == null) return "not worn"; if (p.on == "me") return "worn by you"; var w = S.wk.Find(x => x.Id == p.on); return "worn by " + (w != null ? w.n : "a helper"); }
        Card Ac(Acc p)
        {   // a piece somebody else wears is greyed out and cannot be pressed, so it is never taken off by accident
            bool other = p.on != null && p.on != accWho; string wn = p.on == "me" ? "you" : other ? (S.wk.Find(x => x.Id == p.on) is Worker ww ? ww.n : "a helper") : "";
            return new Card { icon = p.t + "_" + p.s, nm = Mini.QName(p.q) + " " + p.s + " " + p.t + " · " + p.q + "%", ds = Rules.AccText(p) + " · " + Who(p), cost = other ? "Worn by - " + wn : p.on == accWho ? "Take off" : "Equip", no = other, disabled = other, lockDim = other, grey = other };
        }
        Grid(list.Count, 330, (i, w) => CardH(Ac(list[i]), w), (i, r) => { if (DrawCard(Ac(list[i]), r) && !(list[i].on != null && list[i].on != accWho)) { Rules.AccEquip(list[i], accWho); Game.I.Sfx("buy"); S.Save(); } });
    }

    // ---------- crew (hiring arrives with the crew batch)
    static void Crew()
    {
        int n = S.wk.Count, beds = Rules.Beds(); long k = Rules.HireCost(); bool full = n >= WMAX, nob = !full && n >= beds;
        Note((Base ? "" : "Visit your Base to train. ") + "Beds " + Mathf.Min(n, beds) + "/" + beds + (n > beds ? " · build more houses so everyone can sleep" : "") + " · Crew " + n + "/" + WMAX, 14);
        sy += 14;
        var hire = new[] { ("lumberjack", "axe", "Hire a lumberjack", "Fells trees in the Forest"), ("miner", "pick", "Hire a miner", "Breaks rocks in the Mine"), ("finder", "shovel", "Hire a treasure finder", "Digs up treasure on the Lost Isles") };
        if (S.herbOpen != 0) hire = hire.Append(("botanist", "sickle", "Hire a botanist", "Cuts herbs in the Herb Wilds")).ToArray();
        Card Hc(int i) { var h = hire[i]; return new Card { icon = h.Item2, nm = h.Item3, ds = h.Item4 + " · next hire costs more each time", cost = full ? "Crew full" : nob ? "No free bed" : N(k) + " coins", maxed = full, disabled = full || nob || S.coins < k }; }
        Grid(hire.Length, 270, (i, w) => CardH(Hc(i), w), (i, r) => { if (DrawCard(Hc(i), r)) Game.I.Hire(hire[i].Item1); });
        // send a whole class to one district
        sy += 8; float bx = x0;
        foreach (var (c, rl, lab) in new[] { ("lumberjack", "wood", "Send all lumberjacks"), ("miner", "mine", "Send all miners"), ("botanist", "herb", "Send all botanists"), ("finder", "isle", "Send all treasure finders") })
        {
            if (rl == "herb" && S.herbOpen == 0) continue;
            int mx = Mathf.Min(Data.Count(rl) - 1, S.lv[rl]); if (!bulkSel.ContainsKey(c)) bulkSel[c] = 0; bulkSel[c] = Mathf.Clamp(bulkSel[c], 0, mx);
            string dn = DIST[Data.First(rl) + bulkSel[c]].num + ". " + DIST[Data.First(rl) + bulkSel[c]].n; float sw = Mathf.Max(150, TextW(dn, 14, true) + 56), bw = TextW(lab, 14, true) + 26;
            if (bx + sw + bw + 6 > x0 + cw) { bx = x0; sy += 40; }
            int v = Stepper(new Rect(bx, sy, sw, 32), dn, bulkSel[c], mx, true); bulkSel[c] = v; bx += sw + 6;
            if (Btn(new Rect(bx, sy, bw, 32), lab, Hex("#ffffff10"), cream, 14, true, 10, Hex("#ffffff14"), true))
            {
                var l = S.wk.FindAll(w => w.c == c); foreach (var w in l) w.d = v;
                HUD.Toast(l.Count + " " + c + "s sent to " + DIST[Data.First(rl) + v].n, 3); Game.I.Sfx("step"); S.Save();
            }
            bx += bw + 12;
        }
        sy += 32;
        crewBest = null; float bestR = 0, sumR = 0; foreach (var w in S.wk) { float r = CoinRate(w); sumR += r; if (r > bestR) { bestR = r; crewBest = w; } }
        if (crewBest != null) Note("The crew earns about " + N(Mathf.RoundToInt(sumR)) + " coins a minute. Best earner: " + crewBest.n + " with about " + N(Mathf.RoundToInt(bestR)) + ".");
        foreach (var w in S.wk.ToArray()) WorkerCard(w);
    }
    static readonly Dictionary<string, int> bulkSel = new Dictionary<string, int>();
    // a select box stand-in: arrows step through the choices
    static int Stepper(Rect r, string label, int v, int max, bool enabled)
    {
        Box(r, Hex("#00000088"), 8); Border(r, Hex("#ffffff22"), 1, 8);
        Text(new Rect(r.x + 26, r.y, r.width - 52, r.height), label, 14, enabled ? cream : A(cream, .5f), true, TextAnchor.MiddleCenter);
        var l = new Rect(r.x, r.y, 26, r.height); var rr = new Rect(r.xMax - 26, r.y, 26, r.height);
        Text(l, "◀", 12, enabled && v > 0 ? goldT : A(mute, .5f), true, TextAnchor.MiddleCenter); Text(rr, "▶", 12, enabled && v < max ? goldT : A(mute, .5f), true, TextAnchor.MiddleCenter);
        if (Click(l, enabled && v > 0)) { v--; Game.I.Sfx("step"); }
        if (Click(rr, enabled && v < max)) { v++; Game.I.Sfx("step"); }
        return v;
    }
    static Worker crewBest;
    // about what a worker brings in per minute at its district
    static float CoinRate(Worker w) { return Rules.WkRate(w, Mathf.Min(w.d, S.lv[Rules.Wrl(w)]), Mathf.Min(1, Rules.Beds() / (float)Mathf.Max(1, S.wk.Count))) * 60; }
    static void WorkerCard(Worker w)
    {
        sy += 12; string rl = Rules.Wrl(w); int mx = Mathf.Min(Data.Count(rl) - 1, S.lv[rl]), ri = Mathf.Min(w.d, mx), off = Data.First(rl);
        int pl = Rules.ProfLv(w, ri); float px = w.Px(ri), lo = pl * pl * 3, hi = (pl + 1) * (pl + 1) * 3;
        string trait = "Trait: " + Rules.TRAITS[w.tr][0] + " · " + Rules.TRAITS[w.tr][1] + " · " + (w.c == "miner" || w.c == "finder" ? "digs" : w.c == "botanist" ? "gathers" : "chops") + " " + (1 + .1f * (w.str - 1)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "× speed";
        float inner = cw - 28; int barCols = inner >= 368 ? 2 : 1; float trH = TextH(trait, 12, inner);
        float h = 12 + 32 + 8 + 16 + 8 + (barCols == 2 ? 16 : 40) + 8 + 32 + 8 + 46 + 8 + trH + 38 + 12; var r = new Rect(x0, sy, cw, h);
        if (Vis(r))
        {
            Grad(r, Hex("#ffffff0c"), Hex("#ffffff05"), 14); Border(r, Hex("#ffffff14"), 1, 14);
            float y = r.y + 12, x = r.x + 14;
            Icon(new Rect(x, y + 6, 20, 20), w.c == "miner" ? "pick" : w.c == "botanist" ? "sickle" : w.c == "finder" ? "shovel" : "axe");
            w.n = NameField(new Rect(x + 28, y, 130, 32), w.n);
            float cx = x + 28 + 138;
            foreach (var (t, lvChip) in new[] { (w.c == "miner" ? "Miner" : w.c == "botanist" ? "Botanist" : w.c == "finder" ? "Treasure finder" : "Lumberjack", false), (Mathf.RoundToInt(w.tot) + " jobs done", true), ("~" + N(Mathf.RoundToInt(CoinRate(w))) + "/min" + (w == crewBest && S.wk.Count > 1 ? " · best" : ""), true), (N((long)w.earned) + " earned", true) })
            { float tw = TextW(t, 11, true) + 16; var cr = new Rect(cx, y + 6, tw, 20); Box(cr, Hex("#ffffff14"), 10); Text(cr, t, 11, goldT, true, TextAnchor.MiddleCenter); cx += tw + 8; }
            y += 40; Text(new Rect(x, y, inner, 16), string.IsNullOrEmpty(w.st) ? "Ready to work" : w.st, 12, mute2); y += 24;
            float bw = barCols == 2 ? (inner - 8) / 2 : inner;
            for (int i = 0; i < 2; i++)
            {
                var br = new Rect(x + (barCols == 2 ? i * (bw + 8) : 0), y + (barCols == 2 ? 0 : i * 24), bw, 16); Box(br, Hex("#00000099"), 8);
                float f = i == 0 ? Mathf.Clamp01(w.en / 100) : pl >= 10 ? 1 : Mathf.Clamp01((px - lo) / (hi - lo));
                if (f > 0) Grad(new Rect(br.x, br.y, br.width * f, br.height), Hex(i == 0 ? "#a6f06a" : "#f2c25c"), Hex(i == 0 ? "#3f9e2c" : "#b8741a"), 8);
                string t = i == 0 ? "Energy " + Mathf.RoundToInt(w.en) + "%" : "Proficiency " + pl + (pl >= 10 ? " (max)" : "") + " · " + DIST[off + ri].n;
                Text(new Rect(br.x, br.y + 1, br.width, br.height), t, 10, Color.black, true, TextAnchor.MiddleCenter); Text(br, t, 10, Color.white, true, TextAnchor.MiddleCenter);
            }
            y += (barCols == 2 ? 16 : 40) + 8;
            int nd = Stepper(new Rect(x, y, inner, 32), "District " + DIST[off + ri].num + " · " + DIST[off + ri].n, ri, mx, true);
            if (nd != ri) { w.d = nd; S.Save(); }
            y += 40; float sw = (inner - 12) / 3;
            int si = 0;
            foreach (var (sk, lab) in new[] { ("str", "Strength"), ("spd", "Speed"), ("end", "Stamina") })
            {
                int l = sk == "str" ? w.str : sk == "spd" ? w.spd : w.end; long c = Rules.StatCost(l); bool en = Base && l < SMAX && S.coins >= c;
                var sr = new Rect(x + si * (sw + 6), y, sw, 46); bool hov = en && Hover(sr);
                Box(sr, A(Hex("#ffffff0d"), en ? 1 : .5f), 10); Border(sr, hov ? Hex("#eca352aa") : A(Hex("#ffffff1c"), en ? 1 : .5f), 1, 10);
                Text(new Rect(sr.x, sr.y + 6, sr.width, 18), lab + " " + l + (l >= SMAX ? " (max)" : ""), 13, A(accent, en ? 1 : .5f), true, TextAnchor.MiddleCenter);
                Text(new Rect(sr.x, sr.y + 24, sr.width, 16), l >= SMAX ? "Maxed" : N(c) + " coins", 12, A(cream, en ? 1 : .5f), false, TextAnchor.MiddleCenter);
                if (Click(sr))
                {
                    if (!Base) { HUD.Toast("Visit your Base to train workers.", 3); Game.I.Sfx("deny"); }
                    else if (l >= SMAX || S.coins < c) Game.I.Sfx("deny");
                    else { S.coins -= c; if (sk == "str") w.str++; else if (sk == "spd") w.spd++; else w.end++; Game.I.Sfx("buy"); S.Save(); }
                }
                si++;
            }
            y += 54; Text(new Rect(x, y, inner, trH), trait, 12, mute, false, TextAnchor.UpperLeft, true);
            // letting someone go takes two presses
            bool sure = fireAsk == w && Time.unscaledTime < fireUntil; string fl = sure ? "Press again to fire" : "Fire"; float fw = TextW(fl, 13, true) + 28;
            if (Btn(new Rect(r.xMax - 14 - fw, y + trH + 8, fw, 28), fl, Hex(sure ? "#c8261a" : "#ff8a7022"), Hex(sure ? "#ffffff" : "#ff9a85"), 13, true, 9, Hex("#ff8a7066"), true))
            {
                if (sure) { fireAsk = null; Game.I.Fire(w); }
                else { fireAsk = w; fireUntil = Time.unscaledTime + 3; Game.I.Sfx("step"); }
            }
        }
        sy += h;
    }
    static Worker fireAsk; static float fireUntil;
    static GUIStyle nameSt;
    static string NameField(Rect r, string v)
    {
        Box(r, Hex("#00000088"), 8); Border(r, Hex("#ffffff22"), 1, 8);
        if (nameSt == null) { nameSt = new GUIStyle(St(14, true)) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip }; nameSt.normal.textColor = nameSt.focused.textColor = nameSt.hover.textColor = cream; }
        nameSt.fontSize = Mathf.RoundToInt(14 * UI.s);
        var m = GUI.matrix; var p = m.MultiplyPoint3x4(new Vector3(r.x + 8, r.y, 0)); GUI.matrix = Matrix4x4.identity;
        var nv = GUI.TextField(new Rect(p.x, p.y, (r.width - 16) * UI.s, r.height * UI.s), v ?? "", 14, nameSt); GUI.matrix = m;
        return nv;
    }

    // ---------- gear and forge
    static readonly Dictionary<string, string> RN = new Dictionary<string, string> { { "wood", "Wood" }, { "stone", "Stone" }, { "coal", "Coal" }, { "iron", "Iron" }, { "gem", "Gems" }, { "gold", "Coins" }, { "acorns", "Prestige points" } };
    static void Companions()
    {
        Sec("Companions");
        foreach (var kv in PETS)
        {
            if (kv.Key == "salamander" && S.herbOpen == 0) continue;
            var k = kv.Key; var p = kv.Value; bool own = State.Get(S.pets, k) != 0, on = S.pet == k, need = k == "parrot" && !own && !Game.ParrotReady;
            string bt = own ? (on ? "Send home" : "Call") : need ? "Needs all other pets" : Base ? "Adopt · " + N(p.c) : "Adopt at Base"; float bw = TextW(bt, 14, true) + 26, tw = cw - 24 - 44 - 20 - bw;
            float h = Mathf.Max(44, 18 + TextH(p.d, 12, tw)) + 24; var r = new Rect(x0, sy, cw, h);
            if (Vis(r))
            {
                Panel(r, Hex("#ffffff08"), on ? Hex("#ff8fb0") : Hex("#ffffff14"), 14);
                Icon(new Rect(r.x + 12 + 7, r.y + h / 2 - 15, 30, 30), p.i);
                Text(new Rect(r.x + 66, r.y + 12, tw, 18), p.n + (on ? " · with you" : ""), 14, Hex("#efe8da"), true);
                Text(new Rect(r.x + 66, r.y + 30, tw, h - 36), p.d, 12, mute2, false, TextAnchor.UpperLeft, true);
                bool en = own || (!need && Base && S.coins >= p.c); var br = new Rect(r.xMax - 12 - bw, r.y + h / 2 - 17, bw, 34);
                if (Btn(br, bt, Hex("#f0a04b"), Hex("#241505"), 14, en, 10, null, true))
                {
                    if (own) { S.pet = S.pet == k ? null : k; Game.I.Sfx("step"); S.Save(); }
                    else if (!need && Base && S.coins >= p.c) { S.coins -= p.c; S.pets[k] = 1; S.pet = k; Game.I.Sfx("power"); HUD.Toast(p.n + (k == "cat" ? " adopted! It naps at your Base." : k == "parrot" ? " adopted! Press " + "F3 to see it on your shoulder, and E to pet it." : " adopted! It follows you now."), 4); S.Save(); }
                }
            }
            sy += h + 8;
        }
        sy -= 8;
        Note("Press E (or the Pet button) when your companion is close. A petted companion works faster for 45 seconds. Petted " + S.pt + " times.");
    }

    // ---------- relics
    static string MastLine(int c)
    {
        int lv = Rules.MastLv(c); string s = "Mastery " + lv + (lv >= Rules.MASTMAX ? " (max)" : " · " + N(c) + "/" + N(Rules.MastNeed(lv + 1)));
        return lv > 0 ? s + "\n" + Rules.MastText(lv) : s;
    }
    static void BookTab()
    {
        Book.Check(); var secs = Book.All();
        int allGot = 0, allN = 0; foreach (var q in secs) { allN += q.items.Count; allGot += q.items.FindAll(e => e.ok).Count; }
        Note("Everything you find is logged here. Gathering a kind yourself raises its mastery: more damage and extra drops on that kind, kept through prestige. Finish a section for +3% damage, for good. Now +" + Mathf.RoundToInt(Book.Bonus() * 100) + "% from " + Book.DoneCount() + " of " + secs.Count + " sections. Found " + allGot + " of " + allN + " things, " + (allN - allGot) + " left to find. Golden finds: " + State.Get(S.dx, "g"));
        foreach (var s in secs)
        {
            int got = s.items.FindAll(e => e.ok).Count; Sec(s.title, got + "/" + s.items.Count + (s.Done ? " · done, +3% damage" : " · " + (s.items.Count - got) + " left"));
            Card Mk(int i) { var e = s.items[i]; return new Card { icon = e.ok ? e.icon : "lock", nm = e.ok ? e.n : "???", ds = !e.ok ? "Not found yet" : e.mast ? MastLine(e.c) : e.c > 0 ? "Found " + N(e.c) : "Found", grey = !e.ok, lockDim = !e.ok }; }
            Grid(s.items.Count, 200, (i, w) => CardH(Mk(i), w), (i, r) => DrawCard(Mk(i), r));
        }
    }
    static void Relics()
    {
        var parts = new List<string>(); foreach (var t in RELIC_T) parts.Add("<b>+" + Mathf.RoundToInt(Rules.Ab(t.k) * 100) + "%</b> " + System.Text.RegularExpressions.Regex.Replace(t.d, @"^\+\d+% ", ""));
        Note("Relics are earned the first time you defeat a district guardian and stay forever, even after rebirth.\n" + string.Join(" · ", parts));
        foreach (var (rl, title) in new[] { ("wood", "Forest guardians"), ("mine", "Mine guardians"), ("herb", "Herb Wilds guardians"), ("isle", "Lost Isles guardians") })
        {
            if (rl == "herb" && S.herbOpen == 0) continue;
            Sec(title); int off = Data.First(rl);
            Card Mk(int i) { int gi = off + i; bool own = State.Get(S.bk, gi.ToString()) != 0; var t = RELIC_T[gi % 6]; return new Card { icon = own ? t.i : "lock", nm = own ? Game.RelicName(gi) : "Locked relic", ds = own ? t.d : "Defeat the " + DIST[gi].bn + " guardian", grey = !own, lockDim = !own }; }
            Grid(Data.Count(rl), 270, (i, w) => CardH(Mk(i), w), (i, r) => DrawCard(Mk(i), r));
        }
    }

    // ================= gear building: one set at a time
    static bool CloseBtn(Rect r) { return Btn(r, "Close · E", accent, Hex("#25170a"), 15, true, 10, null, true); }
    static void GearStation()
    {
        Box(new Rect(0, 0, W, H), Hex("#0a0705e8"));
        float w = Mathf.Min(1180, W * .96f), h = 420, x = (W - w) / 2, y = Mathf.Max(8, (H - h) / 2), cardW = (w - 36 - 12 * (GEAR.Count - 1)) / GEAR.Count;
        Panel(new Rect(x, y, w, h), Hex("#1a140d"), Hex("#ffffff20"), 14);
        Text(new Rect(x + 18, y + 14, w - 36, 28), "Gear", 22, cream, true, TextAnchor.UpperLeft, false, true);
        Text(new Rect(x + 18, y + 44, w - 36, 18), "You can wear one set at a time. Pieces drop while you work.", 12, mute2);
        int i = 0;
        foreach (var kv in GEAR)
        {
            var k = kv.Key; var G = kv.Value; float cx = x + 18 + i++ * (cardW + 12), cy = y + 70; int own = 0, worn = 0;
            foreach (var p in G.p) { if (State.Get(S.gear, k + "_" + p.sl) != 0) own++; if (Rules.GOn(k, p.sl)) worn++; }
            var card = new Rect(cx, cy, cardW, 284); Grad(card, Hex("#ffffff0c"), Hex("#ffffff05"), 14); Border(card, worn > 0 ? accent : Hex("#ffffff14"), worn > 0 ? 2 : 1, 14);
            Icon(new Rect(cx + 12, cy + 13, 18, 18), G.i); Text(new Rect(cx + 36, cy + 12, cardW - 48, 22), G.n, 16, Hex("#ffe19a"), true, TextAnchor.MiddleLeft, false, true);
            Text(new Rect(cx + 12, cy + 40, cardW - 24, 34), "All 3: +10% damage to " + G.t + " and their bosses" + (Rules.SetOn(k) ? " · ACTIVE" : ""), 12, Rules.SetOn(k) ? green : mute2, false, TextAnchor.UpperLeft, true);
            float py = cy + 78;
            foreach (var p in G.p)
            {
                string id = k + "_" + p.sl; bool has = State.Get(S.gear, id) != 0, eq = Rules.GOn(k, p.sl); var pr = new Rect(cx + 10, py, cardW - 20, 46);
                Box(pr, Hex("#00000066"), 10); Border(pr, eq ? green : Hex("#ffffff14"), 1, 10); float a = has ? 1 : .55f;
                if (has) Icon(new Rect(pr.x + 10, pr.y + 11, 24, 24), p.i); else Text(new Rect(pr.x + 10, pr.y, 24, 46), "?", 22, A(Color.white, .5f), true, TextAnchor.MiddleCenter);
                Text(new Rect(pr.x + 44, pr.y + 6, pr.width - 50, 18), has ? p.n : "Not found yet", 13, A(cream, a), true);
                Text(new Rect(pr.x + 44, pr.y + 24, pr.width - 50, 16), has ? p.d + (eq ? " · worn" : "") : k == "bt" && S.herbOpen == 0 ? "Unlock the Botanist first" : "Drops from " + G.t, 11, A(mute2, a));
                if (Hit(pr, has)) { if (eq) S.geq[id] = 0; else { Rules.TakeOffOther(k); S.geq[id] = 1; } Game.I.Sfx("step"); S.Save(); }
                py += 52;
            }
            bool all = own > 0 && worn == own;
            var br = new Rect(cx + 10, cy + 240, cardW - 20, 34);
            if (Btn(br, own == 0 ? "No pieces yet" : all ? "Wearing this set" : "Wear this set", all ? Hex("#2c4a22") : accent, all ? green : Hex("#25170a"), 14, own > 0 && !all, 10, null, true))
            { Rules.TakeOffOther(k); foreach (var p in G.p) if (State.Get(S.gear, k + "_" + p.sl) != 0) S.geq[k + "_" + p.sl] = 1; Game.I.Sfx("power"); S.Save(); }
        }
        if (CloseBtn(new Rect(x + 18, y + h - 54, w - 36, 40))) CloseStation();
    }

    // ================= forge: hammer the tool into its next material
    const int STRIKES = 5; static string forgeK = "a", forgeDone; static int forgeHits; static float forgeT = -9, forgeDoneT;
    static void Turned(Vector2 pivot, float angle, Action draw)
    {
        var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, angle), Vector3.one) * Matrix4x4.Translate(-(Vector3)pivot); draw(); GUI.matrix = m;
    }
    static void Tinted(Rect r, string key, Color c)
    {
        if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, Icons.Get(key), ScaleMode.ScaleToFit, true, 0, c, 0, 0);
    }
    static void ForgeStation()
    {
        Box(new Rect(0, 0, W, H), Hex("#0a0705e8"));
        float w = Mathf.Min(520, W * .94f), h = 500, x = (W - w) / 2, y = Mathf.Max(4, (H - h) / 2), inner = w - 36;
        Panel(new Rect(x, y, w, h), Hex("#1a120c"), Hex("#ff8a3040"), 14);
        Text(new Rect(x + 18, y + 14, inner, 28), "Forge", 22, cream, true, TextAnchor.UpperLeft, false, true);
        int tab = 0, tabs = S.herbOpen != 0 ? 4 : 3;
        foreach (var (k, nm) in new[] { ("a", "Axe"), ("p", "Pickaxe"), ("s", "Sickle"), ("d", "Shovel") })
        {
            if (k == "s" && tabs < 4) continue;
            var tr = new Rect(x + w - 18 - tabs * 94 + 4 + tab++ * 94, y + 12, 90, 30); bool on = forgeK == k;
            if (Btn(tr, nm, on ? accent : Hex("#ffffff12"), on ? Hex("#25170a") : mute, 14, true, 10, null, true)) { forgeK = k; forgeHits = 0; forgeDone = null; }
        }
        int t = S.fg[forgeK]; var F = FG[t]; var Nx = t + 1 < FG.Length ? FG[t + 1] : null; string tool = forgeK == "a" ? "Axe" : forgeK == "p" ? "Pickaxe" : forgeK == "d" ? "Shovel" : "Sickle";
        Text(new Rect(x + 18, y + 50, inner, 20), Nx != null ? F.n + " (level " + (t + 1) + ")  →  " + Nx.n + " (level " + (t + 2) + ")" : F.n + " · highest level", 15, Hex("#ffe19a"), true, TextAnchor.MiddleCenter);
        if (Nx != null) Text(new Rect(x + 18, y + 70, inner, 16), "+" + Mathf.RoundToInt(Nx.dmg * 100) + "% damage · +" + Mathf.RoundToInt(Nx.luck * 100) + "% lucky hits · +" + Mathf.RoundToInt(Nx.x * 100) + "% extra drops" + (t + 1 == 6 ? " · opens the corrupted district" : ""), 12, mute2, false, TextAnchor.MiddleCenter);

        // the anvil, the tool on it and the hammer
        var stage = new Rect(x + 18, y + 92, inner, 220); Grad(stage, Hex("#0d0805"), Hex("#3a1806"), 12);
        float age = Time.unscaledTime - forgeT, jolt = age < .2f ? Mathf.Sin(age * 90) * 5 * (1 - age * 5) : 0, mid = stage.center.x + jolt, base_ = stage.yMax - 8;
        Box(new Rect(mid - 100, base_ - 70, 200, 26), Hex("#565c66"), 4); Box(new Rect(mid - 100, base_ - 70, 200, 5), Hex("#8b929c"), 3);
        Box(new Rect(mid + 100, base_ - 66, 34, 14), Hex("#565c66"), 7); Box(new Rect(mid - 36, base_ - 44, 72, 30), Hex("#3c4148")); Box(new Rect(mid - 66, base_ - 14, 132, 14), Hex("#4a5058"), 4);
        // the tool lies on the anvil; it glows hotter with each strike and turns into the new metal
        var metal = Painter.Hex(F.col);
        if (Nx != null && forgeHits > 0) metal = Color.Lerp(Color.Lerp(metal, Hex("#ff7a20"), .75f), Painter.Hex(Nx.col), Mathf.Max(0, forgeHits - 2) / (float)STRIKES);
        float shine = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3);
        var toolR = new Rect(mid - 55, base_ - 70 - 100, 110, 110); // lying flat, blade edge on the anvil
        Turned(toolR.center, 90, () =>
        {
            var hr = new Rect(toolR.x, toolR.y, toolR.width, toolR.height);
            Tinted(hr, "haft", Color.white); Tinted(hr, forgeK == "a" ? "axehead" : forgeK == "p" ? "pickhead" : forgeK == "d" ? "shovelhead" : "sicklehead", metal);
            if (t > 0 || forgeDone != null) Tinted(hr, forgeK == "a" ? "axeedge" : forgeK == "p" ? "pickedge" : forgeK == "d" ? "shoveledge" : "sickleedge", new Color(1, 1, 1, .35f + .45f * shine));
        });
        // hammer: rests raised, slams down on a strike
        if (Nx != null)
        {
            float angle = age < .09f ? Mathf.Lerp(5, -22, age / .09f) : Mathf.Lerp(-22, 5, (age - .09f) / .3f);
            var pivot = new Vector2(mid + 96, base_ - 184);
            Turned(pivot, angle, () => { Box(new Rect(pivot.x - 72, pivot.y - 4, 78, 8), Hex("#9a6a38"), 4); Box(new Rect(pivot.x - 91, pivot.y - 19, 22, 38), Hex("#6a707a"), 4); Box(new Rect(pivot.x - 91, pivot.y - 19, 22, 6), Hex("#aab2bc"), 3); });
        }
        if (age < .45f) // sparks
            for (int i = 0; i < 18; i++)
            {
                float a = -Mathf.PI * (i + .5f) / 18, sp = 120 + (i * 53 % 90), k = age / .45f;
                Box(new Rect(mid + Mathf.Cos(a) * sp * k - 2, base_ - 134 + Mathf.Sin(a) * sp * k + 90 * k * k, 4, 4), new Color(1, .75f + .25f * (i % 2), .2f, 1 - k), 2);
            }
        if (forgeDone != null && Time.unscaledTime - forgeDoneT < 3)
        {
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + Time.unscaledTime; Icon(new Rect(toolR.center.x + Mathf.Cos(a) * 95 - 8, toolR.center.y + Mathf.Sin(a) * 50 - 8, 16, 16), "burst", .6f + .4f * shine); }
            Text(new Rect(stage.x, stage.y + 8, stage.width, 26), forgeDone + "!", 20, goldT, true, TextAnchor.MiddleCenter, false, true, true);
        }
        for (int i = 0; i < STRIKES && Nx != null; i++) Box(new Rect(stage.x + 12 + i * 18, stage.y + 12, 12, 12), i < forgeHits ? goldT : Hex("#ffffff20"), 6);

        float yy = stage.yMax + 10;
        if (Nx != null)
        {
            float rx = x + 18;
            foreach (var (r, n) in Nx.c)
            {
                if (n <= 0) continue;
                string s = RN[r] + " " + N(Math.Min(Rules.Hv(r), n)) + " / " + N(n); float cw2 = TextW(s, 12) + 18;
                if (rx + cw2 > x + 18 + inner) { rx = x + 18; yy += 26; }
                var cr = new Rect(rx, yy, cw2, 22); Box(cr, Hex("#ffffff10"), 11); Text(cr, s, 12, Rules.Hv(r) >= n ? green : Hex("#ff9a80"), false, TextAnchor.MiddleCenter); rx += cw2 + 6;
            }
            bool ok = Rules.Can(Nx.c) && Base;
            var br = new Rect(x + 18, y + h - 102, inner, 40);
            string label = !ok ? "Gather the materials first" : forgeHits == 0 ? "Strike! Forge the " + Nx.n + " " + tool : "Strike! " + (STRIKES - forgeHits) + " to go";
            bool hit = Btn(br, label, ok ? accent : Hex("#ffffff14"), ok ? Hex("#1a1008") : Hex("#aaaaaa"), 15, ok, 10, null, true) || (ok && Click(stage));
            if (hit && age > .16f)
            {
                forgeT = Time.unscaledTime; forgeHits++; forgeDone = null; Game.I.Sfx("anvil");
                if (forgeHits >= STRIKES) { forgeHits = 0; forgeDone = Nx.n + " " + tool; forgeDoneT = Time.unscaledTime; Game.I.Craft(forgeK); Snd.Play("perfect", 6); }
            }
        }
        if (CloseBtn(new Rect(x + 18, y + h - 52, inner, 38))) CloseStation();
    }

    // ---------- prestige
    static string PerkText(Perk q, int lv) { return q.d(Mathf.Max(1, lv)) + (lv > 0 ? "" : " per level"); }
    // top: icon, name, level; middle: what it does; bottom: a full-width price button
    static bool PerkCard(Perk q, Rect r, float nameH, int lv, bool done, bool lck, string cost, bool can)
    {
        bool hover = can && Hover(r); float a = lck ? .5f : 1;
        if (hover) Grad(r, Hex("#eca35222"), Hex("#eca3520a"), 14); else Grad(r, Hex("#ffffff0c"), Hex("#ffffff05"), 14);
        Border(r, hover ? Hex("#eca352aa") : done ? Hex("#8ee86a55") : Hex("#ffffff14"), 1, 14);
        var ib = new Rect(r.x + 12, r.y + 12, 34, 34); Box(ib, A(Hex("#ffffff16"), a), 10); Icon(new Rect(ib.x + 7, ib.y + 7, 20, 20), q.i, a, lck);
        Text(new Rect(r.x + 56, r.y + 12, r.width - 68, nameH), q.n, 14, A(cream, a), true, TextAnchor.UpperLeft, true);
        float pw = Mathf.Min(10, (r.width - 68) / q.max);
        for (int i = 0; i < q.max; i++) { var p = new Rect(r.x + 56 + i * pw, r.y + 12 + nameH + 5, pw - 3, 5); if (i < lv) GradH(p, goldT, accent, 3); else Box(p, Hex("#ffffff1c"), 3); }
        float ty = r.y + 12 + Mathf.Max(34, nameH + 14) + 6;
        Text(new Rect(r.x + 12, ty, r.width - 24, r.yMax - 44 - ty), PerkText(q, lv), 12, A(mute, a), false, TextAnchor.UpperLeft, true);
        var cr = new Rect(r.x + 12, r.yMax - 36, r.width - 24, 26); var col = done ? green : can ? goldT : mute;
        Box(cr, can ? A(goldT, hover ? .28f : .16f) : new Color(0, 0, 0, .25f), 13); Border(cr, A(col, .3f), 1, 13);
        Text(cr, cost, 12, col, true, TextAnchor.MiddleCenter);
        return Hit(r, can);
    }
    static void Prestige()
    {
        if (!Base) Note("Prestige points can be spent anywhere.");
        sy += 16;
        {
            int pend = Rules.Pending(); bool ok = Rules.Cl() >= 3 && pend >= 1; bool armed = Time.unscaledTime - rbArm < 5;
            string bt = armed ? "Tap again to confirm" : Rules.Cl() < 3 ? "Clear 3 districts first" : ok ? "Rebirth · +" + pend + " prestige points" : "Earn more coins this run";
            string d = "Start over with a tougher valley that pays more, and bank prestige points to spend on the tree below. You keep only your prestige points and achievements; everything else starts over. Rebirths so far: " + S.rebirths + "." + (Rules.EndlessBonus() > 0 ? " Endless districts add +" + Mathf.RoundToInt(Rules.EndlessBonus() * 100) + "% points, with extra for every one past your record." : "") + (REALMS.Any(q => Rules.Best(q) > Data.Count(q)) ? " Deepest: " + string.Join(", ", REALMS.Where(q => Rules.Best(q) > 0).Select(q => (q == "wood" ? "Forest " : q == "mine" ? "Mine " : "Herbs ") + Rules.Best(q))) + "." : "");
            float bw = TextW("Rebirth · +9999 prestige points", 15, true) + 30, tw = cw - 32 - 30 - 16 - bw - 16, h = Mathf.Max(60, 22 + TextH(d, 13, tw)) + 28; var r = new Rect(x0, sy, cw, h);
            if (Vis(r))
            {
                Grad(r, Hex("#3a2a0cdd"), Hex("#1d1508dd"), 14); Border(r, Hex("#ffd66b55"), 1, 14);
                Box(new Rect(r.x + 14, r.y + h / 2 - 20, 40, 40), Hex("#ffc94d22"), 20); Icon(new Rect(r.x + 16, r.y + h / 2 - 17, 34, 34), "acorn");
                Text(new Rect(r.x + 62, r.y + 14, tw, 22), "Rebirth", 16, Hex("#ffe19a"), true, TextAnchor.UpperLeft, false, true);
                Text(new Rect(r.x + 62, r.y + 36, tw, h - 40), d, 13, mute2, false, TextAnchor.UpperLeft, true);
                var br = new Rect(r.xMax - 16 - bw, r.y + h / 2 - 20, bw, 40); bool en = ok;
                if (en) Grad(br, goldT, Hex("#e9a63a"), 10); else Box(br, Hex("#ffffff12"), 10);
                Text(br, bt, 15, en ? Hex("#2a1a02") : mute, true, TextAnchor.MiddleCenter);
                if (Hit(br, en)) { if (armed) { rbArm = -10; Game.I.Rebirth(); } else rbArm = Time.unscaledTime; }
            }
            sy += h;
        }
        Sec("Prestige tree", S.acorns + " to spend");
        var branches = new List<string>(); foreach (var q in PERKS) if (!branches.Contains(q.b) && (q.b != "herb" || S.herbOpen != 0)) branches.Add(q.b);
        int cols = Mathf.Max(1, Mathf.FloorToInt((cw + 14) / (210 + 14))); float colW = (cw - 14 * (cols - 1)) / cols; float rowTop = sy, rowMax = sy;
        // room for the longest name and text any level can show, so nothing moves when you buy
        float nameH = 0, textH = 0;
        foreach (var q in PERKS)
        {
            nameH = Mathf.Max(nameH, TextH(q.n, 14, colW - 68, true));
            textH = Mathf.Max(textH, Mathf.Max(TextH(PerkText(q, 0), 12, colW - 24), TextH(PerkText(q, q.max), 12, colW - 24)));
        }
        float cardH = 12 + Mathf.Max(34, nameH + 14) + 6 + textH + 8 + 26 + 10;
        for (int bi = 0; bi < branches.Count; bi++)
        {
            int c = bi % cols; if (c == 0 && bi > 0) { rowTop = rowMax + 14; }
            float bx = x0 + c * (colW + 14), y = rowTop; var B = BR[branches[bi]];
            Icon(new Rect(bx, y + 2, 20, 20), B.i);
            string spaced = string.Join("\u200a", B.n.ToUpperInvariant().ToCharArray());
            Text(new Rect(bx + 28, y, colW - 28, 16), spaced, 13, secC, true); Text(new Rect(bx + 28, y + 16, colW - 28, 14), B.d, 11, mute); y += 38;
            bool first = true;
            foreach (var q in PERKS)
            {
                if (q.b != branches[bi]) continue;
                int lv = S.pk[q.k]; bool done = lv >= q.max, lck = q.req != null && S.pk[q.req] == 0; int cost = Rules.Pcost(q);
                string reqN = lck ? Array.Find(PERKS, x => x.k == q.req).n : null;
                                if (!first) { var ln = new Rect(bx + 34 - 1.5f, y, 3, 16); if (!lck) Grad(ln, goldT, accent, 2); else Box(ln, Hex("#ffffff1c"), 2); y += 16; }
                first = false; var r = new Rect(bx, y, colW, cardH);
                if (Vis(r) && PerkCard(q, r, nameH, lv, done, lck, done ? "Maxed" : lck ? "Needs " + reqN : "Buy · " + cost + (cost == 1 ? " point" : " points"), !done && !lck && S.acorns >= cost))
                {
                    if (!(lv >= q.max || S.acorns < cost || lck)) { S.acorns -= cost; S.pk[q.k]++; Game.I.Sfx("buy"); S.Save(); }
                }
                y += cardH;
            }
            rowMax = Mathf.Max(rowMax, y);
        }
        sy = rowMax;
    }


    // ---------- gambling table: roulette, pick Red or Black, 50% x2 the bet, 50% lose it
    static int gSt, gPick, gLast, gTgt, gStreak; static long gBet; static bool gWon; static float gT, gPos, gEnd; static string gMsg = "Pick Red or Black, then a bet. Win and it doubles, lose and it is gone.";
    const float CELL = 64, SPIN = 4.2f;
    static readonly Color rouRed = Hex("#c0302a"), rouBlk = Hex("#1b1714");
    static void Gamble(Event ev)
    {
        Box(new Rect(0, 0, W, H), Hex("#0a0705e8"));
        float age = Time.unscaledTime - gT;
        if (gSt == 1)
        {
            float k = Mathf.Min(1, age / SPIN); gPos = gEnd * (1 - Mathf.Pow(1 - k, 4)); // fast start, long slow crawl
            int cellNow = Mathf.FloorToInt(gPos / CELL); if (cellNow != gLast) { gLast = cellNow; Snd.Play("slot"); }
            if (age >= SPIN)
            {
                gSt = 2; gT = Time.unscaledTime; age = 0; // the gold already changed hands when the bet was placed
                if (gWon) { gStreak++; Snd.Play("jackpot"); Game.I.Sfx("sell"); HUD.Flash(1); HUD.Coins(gBet); gMsg = (gPick == 0 ? "RED" : "BLACK") + "! YOU WIN +" + N(gBet) + " gold!" + (gStreak > 1 ? "  Streak x" + gStreak : ""); Game.me.shake = 1f; }
                else { gStreak = 0; Snd.Play("lose"); Game.me.shake = .8f; gMsg = (gPick == 0 ? "BLACK" : "RED") + "... you lost " + N(gBet) + " gold"; }
            }
        }
        long shown = gSt == 1 ? S.coins - (gWon ? gBet : -gBet) : S.coins; // no spoilers while it spins
        float w = Mathf.Min(520, W * .94f), x = (W - w) / 2, h = 380, y = (H - h) / 2, inner = w - 36;
        if (gSt == 2 && !gWon) x += Mathf.Sin(age * 60) * Mathf.Max(0, 10 * (1 - age * 1.6f)); // lose: the panel shudders
        float pulse = gSt == 2 && gWon ? .5f + .5f * Mathf.Sin(age * 14) : 0;
        Panel(new Rect(x, y, w, h), gSt == 2 ? (gWon ? Color.Lerp(Hex("#3a2c08"), Hex("#6a5010"), pulse) : Hex("#2a0f0c")) : Hex("#1a140d"), gSt == 2 ? (gWon ? goldT : Hex("#ff4a3a")) : Hex("#ffffff20"), 14, gSt == 2 ? 3 : 1);
        Text(new Rect(x + 18, y + 12, inner, 30), "Roulette", 22, cream, true, TextAnchor.UpperLeft, false, true);
        Text(new Rect(x + 18, y + 42, inner, 20), "You have " + N(shown) + " gold · 50% win x2, 50% lose the bet", 13, mute2);
        // the strip: red and black cells slide past the gold pointer
        float sx = x + 18, sw = inner, sy = y + 72, sh = 76, cx = sx + sw / 2;
        Box(new Rect(sx - 4, sy - 4, sw + 8, sh + 8), Hex("#ffffff18"), 8);
        for (int i = Mathf.Max(0, Mathf.FloorToInt((gPos - sw / 2) / CELL)); i * CELL - gPos < sw / 2 + CELL; i++)
        {
            float l = cx - gPos + i * CELL - CELL / 2, r = l + CELL - 3; l = Mathf.Max(l, sx); r = Mathf.Min(r, sx + sw); if (r - l < 2) continue;
            bool red = i % 2 == 0; bool hit = gSt == 2 && i == gTgt;
            Box(new Rect(l, sy, r - l, sh), red ? rouRed : rouBlk, 4);
            if (hit) Box(new Rect(l, sy, r - l, sh), new Color(1, 1, 1, .25f + .25f * Mathf.Sin(age * 16)), 4);
        }
        Box(new Rect(cx - 2, sy - 10, 4, sh + 20), goldT, 2); Box(new Rect(cx - 9, sy - 14, 18, 10), goldT, 3);
        if (gSt == 2 && gWon) for (int k = 0; k < 28; k++) { float a = k * 2.4f, d = 40 + age * (120 + k * 6), al = Mathf.Clamp01(1.4f - age); Box(new Rect(cx + Mathf.Cos(a) * d - 5, sy + sh / 2 + Mathf.Sin(a) * d * .7f - 5 + age * 60, 10, 10), k % 3 == 0 ? new Color(1, .3f, .25f, al) : new Color(1, .82f, .25f, al), 5); }
        if (gSt == 2 && !gWon) Box(new Rect(x, y, w, h), new Color(.8f, 0, 0, Mathf.Clamp01(.35f - age * .25f)), 14);
        if (gSt == 2 && gWon) Box(new Rect(x, y, w, h), new Color(1, .85f, .3f, Mathf.Clamp01(.6f - age * .4f)), 14);
        float ts = gSt == 2 && gWon ? 18 + 6 * Mathf.Max(0, 1 - age * 2) : 18;
        Text(new Rect(x + 18, y + 160, inner, 30), gSt == 1 ? "Spinning..." : gMsg, ts, gSt == 2 ? (gWon ? goldT : Hex("#ff8a7a")) : cream, true, TextAnchor.MiddleCenter);
        // colour pick
        float py = y + 200, pw = (inner - 8) / 2;
        for (int c = 0; c < 2; c++)
            if (Btn(new Rect(x + 18 + c * (pw + 8), py, pw, 40), c == 0 ? "RED" : "BLACK", c == 0 ? rouRed : rouBlk, cream, 16, gSt != 1, 8, gPick == c ? goldT : Hex("#ffffff30"), true)) { gPick = c; Game.I.Sfx("step"); }
        // bet = spin
        float by = y + 252, bw = (inner - 16) / 3;
        var opts = new[] { ("Bet 10%", shown / 10), ("Bet half", shown / 2), ("Bet ALL", shown) };
        for (int i = 0; i < 3; i++)
        {
            long bet = opts[i].Item2; bool ok = gSt != 1 && bet >= 1;
            if (Btn(new Rect(x + 18 + i * (bw + 8), by, bw, 44), opts[i].Item1 + (bet >= 1 ? "\n" + N(bet) : ""), Hex("#2a2016"), ok ? cream : mute, 14, ok, 8, Hex("#ffffff30"), true))
            {
                gBet = bet; gWon = UnityEngine.Random.value < .5f; gSt = 1; gT = Time.unscaledTime; gLast = -1; Game.I.Sfx("buy");
                S.coins += gWon ? bet : -bet; S.Save(); // settled now, so closing the table or the game cannot dodge a loss
                int landRed = (gPick == 0) == gWon ? 0 : 1; // landing cell parity: even = red, odd = black
                gTgt = 36 + UnityEngine.Random.Range(0, 6) * 2 + landRed; gEnd = gTgt * CELL + UnityEngine.Random.Range(-.3f, .3f) * CELL; gPos = 0;
            }
            else if (gSt != 1 && bet < 1 && Click(new Rect(x + 18 + i * (bw + 8), by, bw, 44))) Game.I.Sfx("deny");
        }
        if (Btn(new Rect(x + 18, y + h - 58, inner, 40), "Close (Esc)", accent, Hex("#1a1008"), 15, gSt != 1, 8, null, true)) { gSt = 0; CloseStation(); }
    }

    // ================= stations
    static void Station(Event e)
    {
        if (station == "gamble") { Gamble(e); return; }
        if (station == "fsell") { FishShop(e); return; }
        if (station == "gear") { GearStation(); return; }
        if (station == "forge") { ForgeStation(); return; }
        if (Mini.On) { Mini.Draw(e); return; }
        Box(new Rect(0, 0, W, H), Hex("#0a0705e8"));
        float w = Mathf.Min(520, W * .94f), x = (W - w) / 2, inner = w - 36;
        var rows = new List<(string t, string d, (string k, int n)[] cost, Action fn, string label, string plain)>();
        string title = ""; string intro = null;
        switch (station)
        {
            case "alchemy":
                title = "Alchemy bench"; intro = "Brew potions from the herbs you have sold. Drink a bottle here or from the Upgrades tab (Tab).";
                foreach (var p in POTIONS)
                {
                    var key = p.k; var b = BUFFS[key]; int have = State.Get(S.pot, key);
                    rows.Add(("Brew " + b.n, b.d + " for " + (int)(b.t / 60) + " min. Bottles: " + have, p.cost, () => Game.I.StartBrew(key), "Brew", null));
                    if (have > 0) rows.Add(("Drink " + b.n, "You have " + have + (Rules.Buff(key) ? ". Already working." : "."), null, () => { Rules.Drink(key); HUD.Toast(b.n + " · " + b.d, 3); Game.I.Sfx("power"); }, "Drink", null));
                }
                break;
            case "orders":
                title = "Village orders"; intro = "Villagers pay about double for materials from your stockpile, which is everything you have sold at a depot. Every fifth order pays twice as much" + (Rules.OrderDouble() ? ", and the next one does!" : ". Filled so far: " + S.ordN + ".");
                foreach (var od in S.ord)
                {
                    var o = od; var f = Rules.FOLK[o.who % Rules.FOLK.Length];
                    if (o.wait > 0) { rows.Add((null, null, null, null, null, "The next villager comes by in " + Mathf.CeilToInt(o.wait) + "s.")); continue; }
                    rows.Add((f.n + " pays " + Rules.N(Rules.OrderPay(o)) + " coins", f.n + " " + f.why + ". You have " + Rules.N(Rules.Hv(o.k)) + " " + Rules.NM[o.k] + ".", new[] { (o.k, o.n) }, () => Rules.OrderDone(o), "Deliver", null));
                    rows.Add(("Turn " + f.n + " away", "Someone else comes by in a minute.", null, () => Rules.OrderSkip(o), "Skip", null));
                }
                break;
            case "saw":
                title = "Sawmill";
                foreach (int n in new[] { 1, 10, Mathf.Max(1, Rules.WoodN() / 2) }) { int nn = n; rows.Add(("Refine planks x" + nn, "Wood is sawn into planks (2 wood each). You have " + S.pl + " planks and " + Rules.WoodN() + " wood.", new[] { ("wood", 2 * nn) }, () => { S.pl += nn; Village.I.Work("saw"); }, "Refine", null)); }
                break;
            case "house":
                title = "House builder"; intro = "Houses need planks (sawmill) and bricks (brickworks). You have " + S.pl + " planks and " + S.br + " bricks.";
                { int n = S.houses; if (n < HOUSEMAX) rows.Add(("Build house " + (n + 1) + " of " + HOUSEMAX, "Gives helpers beds. Each house costs far more than the last.", Rules.HCost(n), () => { S.houses++; Village.I.HouseBuilt(n); HUD.Toast("House " + (n + 1) + " is built!", 4); }, "Build", null)); else rows.Add((null, null, null, null, null, "All " + HOUSEMAX + " houses are built.")); }
                if (S.hc < HCMAX) rows.Add(("Upgrade house comfort " + S.hc + " → " + (S.hc + 1), "Helpers rest 30% faster, work 4% faster and every second level adds a bed per house.", Rules.HcCost(S.hc), () => { S.hc++; HUD.Toast("Houses are now comfort level " + S.hc, 3); }, "Upgrade", null));
                else rows.Add((null, null, null, null, null, "Houses are at maximum comfort."));
                break;
            case "kiln":
                title = "Brickworks";
                foreach (int n in new[] { 1, 10, Mathf.Max(1, State.Get(S.mat, "stone") / 2) }) { int nn = n; rows.Add(("Refine bricks x" + nn, "Stone is fired into bricks (2 stone each). You have " + S.br + " bricks and " + State.Get(S.mat, "stone") + " stone.", new[] { ("stone", 2 * nn) }, () => { S.br += nn; Village.I.Work("kiln"); }, "Refine", null)); }
                break;
            case "cut":
                title = "Gem cutter"; intro = "Cut raw gems into stones. You have " + State.Get(S.mat, "gem") + " raw gems, " + S.cut["emerald"] + " emeralds, " + S.cut["diamond"] + " diamonds.";
                rows.Add(("Cut an emerald", "Boosts luck when worn. Cut it by hand: better cuts mean better jewellery.", new[] { ("gem", 1), ("gold", 60) }, () => Mini.Cut("emerald"), "Cut", null));
                rows.Add(("Cut a diamond", "Boosts damage when worn.", new[] { ("gem", 2), ("gold", 150) }, () => Mini.Cut("diamond"), "Cut", null));
                break;
            case "carve":
                title = "Carve bench";
                foreach (var a in ART) { var aa = a; if (State.Get(S.art, a.k) != 0) rows.Add((null, null, null, null, null, a.n + " carved: " + a.d)); else rows.Add(("Carve: " + a.n, a.d, new[] { ("pl", a.pl), ("gold", a.g) }, () => Mini.Carve(aa), "Carve", null)); }
                break;
            case "gem":
                title = "Jeweller"; intro = "You have " + State.Get(S.mat, "gem") + " gems, " + State.Get(S.mat, "iron") + " iron. Necklaces give 12%, rings 6%. Emeralds add luck, diamonds add damage; on helpers either one makes them faster.";
                foreach (var st in new[] { "emerald", "diamond" })
                {
                    var s2 = st;
                    rows.Add(("Necklace with " + st, "", new[] { ("gem", 3), ("iron", 3), ("gold", 300) }, () => Mini.Build("necklace", s2), "Craft", null));
                    rows.Add(("Ring with " + st, "", new[] { ("gem", 1), ("iron", 1), ("gold", 150) }, () => Mini.Build("ring", s2), "Craft", null));
                }
                break;
        }
        // measure
        float h = 18 + 32;
        if (intro != null) h += TextH(intro, 12, inner) + 4;
        foreach (var r in rows) h += RowH(r.t, r.d, r.cost, r.plain, inner);
        if (station == "gem") h += S.acc.Count * 50;
        h += 12 + 40 + 18;
        if (e.type == EventType.ScrollWheel) { stScroll = Mathf.Clamp(stScroll + e.delta.y * 22, 0, Mathf.Max(0, h + 20 - H)); e.Use(); }
        float y = h + 20 < H ? (H - h) / 2 : 10 - stScroll;
        var card = new Rect(x, y, w, h); Panel(card, Hex("#1a140d"), Hex("#ffffff20"), 14);
        float yy = y + 18; Icon(new Rect(x + 18, yy, 30, 30), station == "saw" ? "saw" : station == "house" ? "home" : station == "kiln" ? "bricks" : station == "cut" ? "cutter" : station == "carve" ? "chisel" : station == "alchemy" ? "cauldron" : station == "orders" ? "scroll" : "ring");
        Text(new Rect(x + 56, yy, inner - 38, 30), title, 22, cream, true, TextAnchor.UpperLeft, false, true); yy += 32;
        if (intro != null) { float ih = TextH(intro, 12, inner); Text(new Rect(x + 18, yy, inner, ih), intro, 12, mute2, false, TextAnchor.UpperLeft, true); yy += ih + 4; }
        foreach (var r in rows)
        {
            float rh = RowH(r.t, r.d, r.cost, r.plain, inner); Box(new Rect(x + 18, yy, inner, 1), Hex("#ffffff18"));
            if (r.plain != null) Text(new Rect(x + 18, yy + 8, inner, rh - 16), r.plain, 15, cream, false, TextAnchor.UpperLeft, true);
            else
            {
                float bw = TextW(r.label, 15) + 22 + 24, tw = inner - bw - 10 - 28, th = TextH(r.t, 15, tw, true);
                Icon(new Rect(x + 18, yy + 8, 22, 22), RowIcon(r.t));
                Text(new Rect(x + 46, yy + 8, tw, th), r.t, 15, cream, true, TextAnchor.UpperLeft, true);
                float cy = yy + 8 + th + 4;
                if (!string.IsNullOrEmpty(r.d)) { float dh = TextH(r.d, 12, tw); Text(new Rect(x + 46, cy, tw, dh), r.d, 12, mute2, false, TextAnchor.UpperLeft, true); cy += dh + 4; }
                if (r.cost != null) DrawCost(x + 46, cy, tw, r.cost);
                bool ok = r.cost == null || Rules.Can(r.cost);
                if (Btn(new Rect(x + 18 + inner - bw, yy + 8, bw, 32), r.label, Hex("#2a2016"), cream, 15, ok, 8, Hex("#ffffff30")))
                { if (r.cost != null) Rules.Pays(r.cost); r.fn(); Game.I.Sfx("buy"); Done(); }
                else if (!ok && Click(new Rect(x + 18 + inner - bw, yy + 8, bw, 32))) Game.I.Sfx("deny");
                Icon(new Rect(x + 18 + inner - bw + 8, yy + 14, 20, 20), ActIcon(r.label), ok ? 1 : .5f);
            }
            yy += rh;
        }
        if (station == "gem")
            foreach (var p in S.acc.ToArray())
            {
                Box(new Rect(x + 18, yy, inner, 1), Hex("#ffffff18"));
                var holder = p.on != null && p.on != "me" ? S.wk.Find(w => w.Id == p.on) : null;
                string who = p.on == "me" ? "worn by you" : p.on != null ? "worn by " + (holder != null ? holder.n : "a helper") : "unworn";
                Icon(new Rect(x + 18, yy + 15, 18, 18), p.s == "emerald" ? "emerald" : "diamond");
                string bt = p.on == "me" ? "Take off" : "Wear"; float bw = TextW(bt, 15) + 22, gw = S.wk.Count > 0 ? TextW("Give to…", 15) + 22 : 0;
                Text(new Rect(x + 42, yy + 8, inner - 34 - bw - gw - 12, 32), p.s + " " + p.t + " · " + Mini.QName(p.q) + " · " + who, 15, cream, true, TextAnchor.MiddleLeft);
                // the web game's "Give to…" list: each press hands it to the next helper
                if (gw > 0 && Btn(new Rect(x + 18 + inner - bw - gw - 6, yy + 9, gw, 32), "Give to…", Hex("#2a2016"), cream, 15, true, 8, Hex("#ffffff30")))
                {
                    int cur = holder != null ? S.wk.IndexOf(holder) : -1; var nw = S.wk[(cur + 1) % S.wk.Count];
                    Rules.AccEquip(p, nw.Id); Game.I.Sfx("buy"); S.Save();
                }
                if (Btn(new Rect(x + 18 + inner - bw, yy + 9, bw, 32), bt, Hex("#2a2016"), cream, 15, true, 8, Hex("#ffffff30")))
                {
                    Rules.AccEquip(p, "me");
                    Game.I.Sfx("buy"); S.Save();
                }
                yy += 50;
            }
        yy += 12;
        if (Btn(new Rect(x + 18, yy, inner, 40), "Close (Esc)", accent, Hex("#1a1008"), 15, true, 8, null, true)) CloseStation();
    }
    static string CostIcon(string k)
    {
        switch (k) { case "pl": return "plank"; case "br": return "bricks"; case "gold": return "coin"; case "wood": return "log"; case "acorns": return "acorn"; default: return k; }
    }
    static string ActIcon(string label)
    {
        switch (label) { case "Build": return "home"; case "Upgrade": return "up"; case "Cut": case "Carve": return "chisel"; case "Craft": return "ring"; case "Brew": return "cauldron"; case "Drink": return "p_elixir"; case "Deliver": return "coin"; case "Skip": return "hourglass"; default: return "anvil"; }
    }
    static float CostH((string k, int n)[] cost, float w)
    {
        float cx = 0, lines = 1;
        foreach (var c in cost) { float cw = 20 + TextW(Rules.N(c.n) + " " + Rules.NM[c.k], 12) + 12; if (cx > 0 && cx + cw > w) { lines++; cx = 0; } cx += cw; }
        return lines * 20;
    }
    static void DrawCost(float x, float y, float w, (string k, int n)[] cost)
    {
        float cx = 0, cy = y;
        foreach (var c in cost)
        {
            string t = Rules.N(c.n) + " " + Rules.NM[c.k]; float cw = 20 + TextW(t, 12) + 12;
            if (cx > 0 && cx + cw > w) { cx = 0; cy += 20; }
            bool have = Rules.Hv(c.k) >= c.n;
            Icon(new Rect(x + cx, cy, 16, 16), CostIcon(c.k));
            Text(new Rect(x + cx + 20, cy, cw - 20, 16), t, 12, have ? mute2 : Hex("#ff8a7a"), false, TextAnchor.MiddleLeft);
            cx += cw;
        }
    }
    static string RowIcon(string t)
    {
        foreach (var p in POTIONS) if (t.EndsWith(BUFFS[p.k].n)) return p.k;
        if (station == "orders") return "people";
        if (t.StartsWith("Necklace")) return "necklace"; if (t.StartsWith("Ring")) return "ring"; if (t.StartsWith("Refine planks")) return "plank"; if (t.StartsWith("Refine bricks")) return "bricks"; if (t.StartsWith("Build house")) return "home"; if (t.StartsWith("Upgrade")) return "up";
        if (t.StartsWith("Cut an emerald") || t.Contains("emerald")) return "emerald"; if (t.StartsWith("Cut a diamond") || t.Contains("diamond")) return "diamond";
        return "chisel";
    }
    static float RowH(string t, string d, (string k, int n)[] cost, string plain, float inner)
    {
        if (plain != null) return 16 + TextH(plain, 15, inner);
        float bw = 114, tw = inner - bw - 10 - 28;
        return 16 + Mathf.Max(34, TextH(t, 15, tw, true) + (!string.IsNullOrEmpty(d) ? 4 + TextH(d, 12, tw) : 0) + (cost != null ? 4 + CostH(cost, tw) : 0));
    }
}
