using System.Collections.Generic;
using UnityEngine;
using static UI;

// Two bench mini-games drawn inside the station dialog:
//  - gem cutter: click each rough spot of the stone as its ring closes, to cut it to a higher quality
//  - jeweller: stop the needle in the green zone to place each part of a ring or necklace
// Quality 0..100 is saved with the stone (State.cq) and the piece (Acc.q); 50 is the old flat bonus.
public static class Mini
{
    public static bool On { get { return mode != 0; } }
    public static bool Busy { get { return mode != 0 && !fin; } } // Esc and E must not abandon a paid craft
    public static void Reset() { mode = 0; }
    public static string QName(int q) { return q >= 90 ? "flawless" : q >= 70 ? "fine" : q >= 45 ? "good" : "rough"; }

    static State S { get { return Game.S; } }
    static readonly Color cream = Hex("#fff3dc"), mute2 = Hex("#d8cbb0"), accent = Hex("#eca352"), goldT = Hex("#ffd66b");
    static int mode; // 1 cut, 2 build
    static bool fin; static string gem, piece; static float t0; static int quality, gemQ;
    static readonly List<(Vector2 p, float t, string txt, Color c)> pops = new List<(Vector2, float, string, Color)>();

    // ---------- start
    // the caller has already taken the cost (Rules.Pays)
    public static void Cut(string kind)
    {
        mode = 1; fin = false; gem = kind; t0 = Time.unscaledTime; pops.Clear();
        var slots = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        for (int i = slots.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var t = slots[i]; slots[i] = slots[j]; slots[j] = t; }
        for (int i = 0; i < N; i++) { slot[i] = slots[i]; st[i] = 0; sc[i] = 0; }
    }
    public static void Build(string type, string stone)
    {
        mode = 2; fin = false; gem = stone; piece = type; t0 = Time.unscaledTime; pops.Clear();
        gemQ = TakeQ(stone); step = 0; bScore.Clear(); NewStep();
    }
    // the stone was already taken from the stock, so the stock still held n = count + 1 stones
    static int TakeQ(string k)
    {
        int n = S.cut[k] + 1, tot = State.Get(S.cq, k), q = tot <= 0 ? 50 : Mathf.Clamp(tot / n, 0, 100);
        S.cq[k] = Mathf.Max(0, tot - q); return q;
    }

    // ---------- draw
    public static void Draw(Event e)
    {
        Box(new Rect(0, 0, W, H), Hex("#0a0705e8"));
        float w = Mathf.Min(460, W * .94f), h = 410, x = (W - w) / 2, y = Mathf.Max(6, (H - h) / 2), inner = w - 36;
        Panel(new Rect(x, y, w, h), Hex("#1a140d"), Hex("#ffffff20"), 14);
        Text(new Rect(x + 18, y + 14, inner, 30), mode == 1 ? "Cutting the " + gem : "Building a " + piece, 22, cream, true, TextAnchor.UpperLeft, false, true);
        var gc = GemCol(gem); float cx = x + w / 2;
        string status;
        if (mode == 1) status = CutDraw(x, y, w, h, cx, gc); else status = BuildDraw(e, x, y, w, h, cx, gc, inner);
        Text(new Rect(x + 18, y + 46, inner, 20), mode == 1 ? "Click each rough spot just as its ring closes on it." : "Stop the needle in the green zone, or press Space.", 13, mute2);
        foreach (var p in pops.ToArray()) // floating words
        {
            float a = Time.unscaledTime - p.t; if (a > .8f) { pops.Remove(p); continue; }
            Text(new Rect(p.p.x - 60, p.p.y - 12 - a * 40, 120, 24), p.txt, 15, A(p.c, 1 - a / .8f), true, TextAnchor.MiddleCenter, false, false, true);
        }
        Text(new Rect(x + 18, y + h - 96, inner, 28), status, 18, fin ? goldT : cream, true, TextAnchor.MiddleCenter);
        if (fin && Btn(new Rect(x + 18, y + h - 58, inner, 40), "Back", accent, Hex("#1a1008"), 15, true, 8, null, true)) { mode = 0; Game.I.Sfx("buy"); }
    }
    static Color GemCol(string k) { return k == "emerald" ? Hex("#2fe07a") : Hex("#dff6ff"); }
    static void Diamond(Vector2 c, float side, Color col)
    {
        var m = GUI.matrix; GUIUtility.RotateAroundPivot(45, c);
        Box(new Rect(c.x - side / 2, c.y - side / 2, side, side), col, side * .12f); GUI.matrix = m;
    }
    static void Spark(Vector2 p, string t, Color c) { pops.Add((p, Time.unscaledTime, t, c)); }

    // ---------- gem cutter
    const int N = 8; const float APP = 1.1f;
    static readonly int[] slot = new int[N], st = new int[N], sc = new int[N]; // st: 0 waiting, 1 cut, 2 missed
    static string CutDraw(float x, float y, float w, float h, float cx, Color gc)
    {
        float now = Time.unscaledTime - t0, cy = y + 175; var c = new Vector2(cx, cy);
        int open = 0, sum = 0;
        for (int i = 0; i < N; i++)
        {
            float at = .8f + i * .95f, hit = at + APP; var pos = Bump(c, slot[i]);
            if (st[i] == 0 && now > hit + .4f) { st[i] = 2; sc[i] = 0; Spark(pos, "Missed", Hex("#ff8a7a")); Game.I.Sfx("deny"); }
            if (st[i] == 0) open++; sum += sc[i];
            if (st[i] == 1) continue;
            if (now < at) continue;
            var r = new Rect(pos.x - 20, pos.y - 20, 40, 40);
            Box(r, st[i] == 2 ? Hex("#4a3f36") : Hex("#8a7a68"), 20); Border(r, Hex("#00000066"), 2, 20);
            if (st[i] != 0) continue;
            float rad = Mathf.Lerp(62, 18, (now - at) / APP), cr = Mathf.Clamp(rad, 18, 62);
            Border(new Rect(pos.x - cr, pos.y - cr, cr * 2, cr * 2), A(Mathf.Abs(now - hit) < .22f ? goldT : cream, .9f), 3, cr);
            if (Click(r))
            {
                float err = Mathf.Abs(now - hit); int s = err < .1f ? 100 : err < .22f ? 70 : err < .4f ? 35 : 0;
                st[i] = s > 0 ? 1 : 2; sc[i] = s;
                Spark(pos, s == 100 ? "Perfect!" : s == 70 ? "Good" : s == 35 ? "Rough" : "Slip", s == 100 ? goldT : s > 0 ? cream : Hex("#ff8a7a"));
                if (s > 0) { Game.I.Sfx("buy"); Game.me.shake = Mathf.Max(Game.me.shake, .15f); }
            }
        }
        // the stone itself: dull while rough, bright when finished
        float lit = fin ? 1 : sum / (N * 100f) * .8f;
        Diamond(c, 78 + (fin ? 8 : 0), Color.Lerp(Color.Lerp(gc, new Color(.35f, .33f, .3f), .65f), gc, lit));
        if (fin || lit > .3f) Diamond(c + new Vector2(-14, -14), 16, new Color(1, 1, 1, fin ? .7f : .3f));
        if (!fin && open == 0 && now > .8f + (N - 1) * .95f)
        {
            fin = true; quality = Mathf.RoundToInt(sum / (float)N);
            S.cut[gem]++; S.cq[gem] = State.Get(S.cq, gem) + quality; S.Save(); Game.I.Sfx("power");
            FinishFx();
        }
        return fin ? "A " + QName(quality) + " " + gem + " (quality " + quality + "%)" : "Quality so far " + Mathf.RoundToInt(sum / (float)N) + "%";
    }
    static Vector2 Bump(Vector2 c, int slotIdx) { float a = slotIdx * Mathf.PI / 4 + .39f; return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 62; }

    // ---------- jeweller
    static int step; static float stepT, zc, zw, speed; static readonly List<float> bScore = new List<float>();
    static int Steps { get { return piece == "necklace" ? 5 : 3; } }
    static void NewStep() { stepT = Time.unscaledTime; zc = Random.Range(.25f, .75f); zw = Mathf.Lerp(.24f, .12f, step / (float)(Steps - 1)); speed = .8f + step * .12f; }
    static string BuildDraw(Event e, float x, float y, float w, float h, float cx, Color gc, float inner)
    {
        // the piece so far: beads for each placed step (gold when well placed), the stone last
        int arcs = Steps - 1; bool ring = piece == "ring"; var mid = new Vector2(cx, y + (ring ? 150 : 100));
        for (int a = 0; a < arcs && a < bScore.Count; a++) for (int b = 0; b < 4; b++)
        {
            Vector2 p; float u = (a * 4 + b + .5f) / (arcs * 4);
            if (ring) { float an = -Mathf.PI / 2 + u * Mathf.PI * 2; p = mid + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * 52; }
            else { float an = u * Mathf.PI; p = mid + new Vector2(-Mathf.Cos(an) * 120, Mathf.Sin(an) * 100); }
            float sloppy = (1 - bScore[a]) * 7; p += new Vector2(Mathf.Sin(a * 7 + b * 3) * sloppy, Mathf.Cos(a * 5 + b * 11) * sloppy);
            Box(new Rect(p.x - 7, p.y - 7, 14, 14), Color.Lerp(Hex("#8a7a5a"), Hex("#ffd23f"), bScore[a]), 7);
        }
        if (bScore.Count == Steps) { var sp = ring ? mid + new Vector2(0, -62) : mid + new Vector2(0, 124); Diamond(sp, ring ? 24 : 30, Color.Lerp(Color.Lerp(gc, Color.gray, .5f), gc, bScore[arcs])); }
        if (ring) Box(new Rect(mid.x - 4, mid.y - 4, 8, 8), Hex("#ffffff10"), 4);
        // the needle
        float by = y + 262; var bar = new Rect(x + 18, by, inner, 22);
        Box(bar, Hex("#2a2016"), 6); Border(bar, Hex("#ffffff30"), 1, 6);
        if (!fin)
        {
            var z = new Rect(bar.x + (zc - zw / 2) * inner, by, zw * inner, 22); Box(z, Hex("#55c878aa"), 5);
            float m = Mathf.PingPong((Time.unscaledTime - stepT) * speed, 1);
            Box(new Rect(bar.x + m * inner - 3, by - 4, 6, 30), Color.white, 3);
            string label = step == arcs ? "Set the stone" : "Place part " + (step + 1) + " of " + arcs;
            bool space = e.type == EventType.KeyDown && e.keyCode == KeyCode.Space; if (space) e.Use();
            if (Btn(new Rect(x + 18, y + h - 58, inner, 40), label, accent, Hex("#1a1008"), 15, true, 8, null, true) || space)
            {
                float d = Mathf.Abs(m - zc), s = Mathf.Clamp01(1 - d / (zw * 1.5f)); bScore.Add(s); step++;
                Spark(new Vector2(cx, by - 14), s > .85f ? "Perfect!" : s > .6f ? "Good" : "Sloppy", s > .85f ? goldT : s > .6f ? cream : Hex("#ff8a7a")); Game.I.Sfx("buy");
                if (step >= Steps)
                {
                    float sum = 0; foreach (var v in bScore) sum += v;
                    quality = Mathf.RoundToInt((gemQ + sum / Steps * 100) / 2);
                    S.acc.Add(new Acc { id = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + Random.value, t = piece, s = gem, q = quality });
                    S.Save(); Village.I.PaintSigns(); fin = true; FinishFx(); Game.I.Sfx("power");
                }
                else NewStep();
            }
            return label + " · stone is " + QName(gemQ);
        }
        return "A " + QName(quality) + " " + gem + " " + piece + " (quality " + quality + "%)";
    }

    static void FinishFx() { Game.me.shake = .5f; HUD.Flash(.4f); HUD.Toast("A " + QName(quality) + " " + gem + (mode == 2 ? " " + piece : "") + " is ready!", 3); }
}
