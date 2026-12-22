using System.Collections.Generic;
using UnityEngine;
using static UI;

// Two bench mini-games drawn inside the station dialog:
//  - gem cutter and carve bench: chip the excess rock or wood away to reveal the gem or carving hidden inside; clean cuts mean higher quality.
//    Every 4 clean strikes in a row give a strike back
//  - jeweller: stop the needle in the green zone to place each part of a ring or necklace; the gold middle is a perfect hit
// Fine work pays back part of the gold cost, flawless work pays back more than it cost.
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
    static bool fin; static string gem, piece, bMetal = "iron"; static float bMul = 1; static float t0; static int quality, gemQ;
    static readonly List<(Vector2 p, float t, string txt, Color c)> pops = new List<(Vector2, float, string, Color)>();

    // ---------- start
    // the caller has already taken the cost (Rules.Pays)
    public static void Cut(string kind) { price = kind == "emerald" ? 60 : 150; ChipStart(kind, 1); }
    public static void Carve(Carving c) { art = c; price = c.g; ChipStart(c.k, 3); }
    // mul: the band caps the quality (iron 80%, steel 90%, gold 100% of a perfect build)
    public static void Build(string type, string stone, float mul = 1, string metal = "iron")
    {
        bMul = mul; bMetal = metal;
        mode = 2; fin = false; gem = stone; piece = type; t0 = Time.unscaledTime; pops.Clear();
        price = type == "ring" ? 150 : 300; ResetFx(); gemQ = TakeQ(stone); step = 0; bScore.Clear(); NewStep();
    }
    // the stone was already taken from the stock, so the stock still held n = count + 1 stones
    static int TakeQ(string k)
    {
        int n = S.cut[k] + 1, tot = State.Get(S.cq, k), q = tot <= 0 ? 50 : Mathf.Clamp(tot / n, 0, 100);
        S.cq[k] = Mathf.Max(0, tot - q); return q;
    }

    // ---------- rewards and juice
    static int price, streak, bestStreak, bonus; static float shakeAt, shakeK, flashAt, lastTick; static Color flashC;
    static void ResetFx() { streak = bestStreak = bonus = 0; shakeAt = flashAt = -9; lastTick = 0; }
    static void Hit(float shake, Color flash) { shakeAt = flashAt = Time.unscaledTime; shakeK = shake; flashC = flash; }
    static int Reward(int q) { return q >= 90 ? price * 3 / 2 + bestStreak * price / 50 : q >= 70 ? price / 2 : q >= 45 ? price / 5 : 0; }
    static void Pay()
    {
        bonus = Reward(quality); if (bonus > 0) Game.Earn(bonus);
        Game.I.Sfx(quality >= 90 ? "jackpot" : quality >= 45 ? "power" : "lose");
        if (bonus > 0) HUD.Floater("Craft bonus +" + N(bonus) + " gold", goldT, HUD.vw / 2, HUD.vh * .3f, 26, -60, 2200);
    }
    // quality so far as a bar, with the marks where each reward starts
    static void QBar(Rect r, float q)
    {
        Box(r, Hex("#2a2016"), 6);
        var col = q >= 90 ? goldT : q >= 70 ? Hex("#8ee86a") : q >= 45 ? accent : Hex("#ff8a7a");
        if (q > 0) Box(new Rect(r.x, r.y, r.width * Mathf.Clamp01(q / 100), r.height), col, 6);
        foreach (var (at, name) in new[] { (45, "good"), (70, "fine"), (90, "flawless") })
        {
            float px = r.x + r.width * at / 100f; Box(new Rect(px - 1, r.y - 2, 2, r.height + 4), A(Color.white, .7f));
            Text(new Rect(px - 40, r.yMax + 2, 80, 16), name, 11, q >= at ? goldT : mute2, q >= at, TextAnchor.MiddleCenter);
        }
    }
    static string RewardLine(int q) { return fin ? (bonus > 0 ? "Craft bonus: +" + N(bonus) + " gold" : "No bonus this time. Reach good for one.") : q >= 45 ? (mode == 2 ? "Worth +" + N(Reward(q)) + " gold so far" : "Finish now for +" + N(Reward(q)) + " gold") : "Reach good to earn a gold bonus"; }
    static void Banner(float cx, float y)
    {
        float age = Time.unscaledTime - t0; int stars = quality >= 90 ? 3 : quality >= 70 ? 2 : quality >= 45 ? 1 : 0;
        for (int i = 0; i < 3; i++)
        {
            bool on = i < stars && age > i * .25f; float sz = on ? 26 + 10 * Mathf.Clamp01(1 - (age - i * .25f) * 4) : 18;
            Diamond(new Vector2(cx + (i - 1) * 44, y), sz, on ? goldT : Hex("#3a3024"));
        }
    }

    // ---------- draw
    public static void Draw(Event e)
    {
        Box(new Rect(0, 0, W, H), Hex("#0a0705e8"));
        float w = Mathf.Min(460, W * .94f), h = mode == 2 ? 480 : 540, x = (W - w) / 2, y = Mathf.Max(6, (H - h) / 2), inner = w - 36;
        Panel(new Rect(x, y, w, h), Hex("#1a140d"), Hex("#ffffff20"), 14);
        Text(new Rect(x + 18, y + 14, inner, 30), mode == 1 ? "Cutting the " + gem : mode == 3 ? "Carving: " + art.n : "Building a " + piece, 22, cream, true, TextAnchor.UpperLeft, false, true);
        var gc = mode == 3 ? ShapeCol(art.k) : GemCol(gem); float cx = x + w / 2;
        string status;
        if (mode != 2) status = ChipDraw(x, y, w, h, cx, gc); else status = BuildDraw(e, x, y, w, h, cx, gc, inner);
        Text(new Rect(x + 18, y + 46, inner, 20), mode == 2 ? "Stop the needle in the green zone, or press Space." : mode == 3 ? "Chip away the extra wood, keep the carving inside." : "Chip away the extra rock, keep the gem inside.", 13, mute2);
        foreach (var p in pops.ToArray()) // floating words
        {
            float a = Time.unscaledTime - p.t; if (a > .8f) { pops.Remove(p); continue; }
            Text(new Rect(p.p.x - 60, p.p.y - 12 - a * 40, 120, 24), p.txt, 15, A(p.c, 1 - a / .8f), true, TextAnchor.MiddleCenter, false, false, true);
        }
        Text(new Rect(x + 18, y + h - 118, inner, 28), status, 18, fin ? goldT : cream, true, TextAnchor.MiddleCenter);
        Text(new Rect(x + 18, y + h - 90, inner, 22), RewardLine(fin ? quality : LiveQ), 14, bonus > 0 || LiveQ >= 45 ? goldT : mute2, true, TextAnchor.MiddleCenter);
        if (mode == 3 && fin) HUD.ArtFlyDraw();
        if (fin && Btn(new Rect(x + 18, y + h - 58, inner, 40), "Back", accent, Hex("#1a1008"), 15, true, 8, null, true)) { mode = 0; Game.I.Sfx("buy"); }
    }
    static Color GemCol(string k) { return k == "emerald" ? Hex("#2fe07a") : Hex("#dff6ff"); }
    static void Diamond(Vector2 c, float side, Color col)
    {
        var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(new Vector3(c.x, c.y, 0), Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.Translate(new Vector3(-c.x, -c.y, 0)); // rotate about c in GUI space (the GUI matrix is scaled)
        Box(new Rect(c.x - side / 2, c.y - side / 2, side, side), col, side * .12f); GUI.matrix = m;
    }
    static void Spark(Vector2 p, string t, Color c) { pops.Add((p, Time.unscaledTime, t, c)); }

    // ---------- gem cutter and carve bench: chip the block away, keep the shape hidden inside
    const int G = 16; const float CS = 14;
    static Carving art; static bool fine;
    static readonly bool[,] rock = new bool[G, G], shape = new bool[G, G], cracked = new bool[G, G];
    static int strikes, shapeCells, excessCells, removedExcess, crackedN;
    static readonly List<(Vector2 p, Vector2 v, float t, Color c)> deb = new List<(Vector2, Vector2, float, Color)>();
    public static Color ShapeCol(string k)
    {
        switch (k) { case "bingbong": return Hex("#bfe832"); case "emerald": return Hex("#2fe07a"); case "diamond": return Hex("#dff6ff"); case "dog": return Hex("#c8803a"); case "cat": return Hex("#a8a8b0"); case "boar": return Hex("#7a5040"); case "salamander": return Hex("#ff8a2a"); case "eagle": return Hex("#7a5a3a"); case "stag": return Hex("#9a6a44"); case "turtle": return Hex("#4f8a3a"); default: return Hex("#b89870"); }
    }
    // silhouettes on a -1..1 square: gems are cut shapes, carvings are simple animal and totem outlines
    public static bool InShape(string k, float u, float v)
    {
        switch (k)
        {
            case "diamond": return Mathf.Abs(u) + Mathf.Abs(v) <= .82f;
            case "emerald": return Mathf.Abs(u) <= .62f && Mathf.Abs(v) <= .86f && Mathf.Abs(u) + Mathf.Abs(v) <= 1.2f;
            default: // the animals, drawn from the front like the pet icons
            {
                float au = Mathf.Abs(u);
                bool E(float cu, float cv, float ru, float rv) { return (au - cu) * (au - cu) / (ru * ru) + (v - cv) * (v - cv) / (rv * rv) <= 1; }
                switch (k)
                {
                    case "dog": return E(0, .1f, .6f, .75f) || E(.72f, -.15f, .22f, .52f);
                    case "cat": return E(0, .25f, .72f, .62f) || (v >= -.95f && v <= -.15f && Mathf.Abs(au - .45f) <= .33f * (v + .95f) / .8f);
                    case "boar": return E(0, .1f, .9f, .7f) || (v >= -.85f && v <= -.3f && Mathf.Abs(au - .6f) <= .28f * (v + .85f) / .55f) || (v > .6f && v <= .95f && Mathf.Abs(au - .48f) <= .09f);
                    case "salamander": return (au <= .26f && v >= -.55f && v <= .3f) || (v > .3f && v <= .98f && au <= .26f * (1 - (v - .3f) / .7f)) || E(0, -.68f, .3f, .28f) || (au >= .2f && au <= .85f && ((v >= -.45f && v <= -.2f) || (v >= .2f && v <= .45f)));
                    case "eagle": return (au >= .18f && au <= .97f && Mathf.Abs(v - (-.35f + .9f * (au - .2f))) <= .24f) || (au <= .22f && v >= -.55f && v <= .95f) || E(0, -.7f, .22f, .22f);
                    case "stag": { float bx = .2f + .6f * ((-.15f - v) / .8f); return E(0, .4f, .38f, .55f) || (au >= .38f && au <= .7f && v >= -.1f && v <= .05f) || (v <= -.1f && v >= -.95f && (Mathf.Abs(au - bx) <= .09f || (v >= -.8f && v <= -.45f && Mathf.Abs(au - (bx - .3f)) <= .07f))); }
                    case "bingbong": return E(0, .08f, .68f, .6f) || E(.42f, .72f, .13f, .28f) || E(.2f, .85f, .2f, .14f) || E(.78f, -.1f, .16f, .32f) || (v <= -.5f && v >= -.82f && au <= .3f - (-.5f - v) * .3f);
                    case "turtle": return E(0, .1f, .68f, .72f) || E(0, -.78f, .2f, .2f) || E(.7f, -.35f, .2f, .2f) || E(.7f, .55f, .2f, .2f) || (au <= .07f && v >= .8f && v <= .98f);
                    default: return u * u + v * v <= .6f;
                }
            }
        }
    }
    public static void DrawShape(Rect r, string k, Color c)
    {
        float cs = r.width / G;
        for (int j = 0; j < G; j++) for (int i = 0; i < G; i++)
            if (InShape(k, (i + .5f) / G * 2 - 1, (j + .5f) / G * 2 - 1)) Box(new Rect(r.x + i * cs, r.y + j * cs, cs + .6f, cs + .6f), Cell(k, i, j, c));
    }
    // eyes, nose and bands, so a carving reads as that animal
    public static Color? Detail(string k, int i, int j)
    {
        float u = Mathf.Abs((i + .5f) / G * 2 - 1), v = (j + .5f) / G * 2 - 1;
        Color dark = Hex("#2a1a10"), light = Hex("#f4e6c8");
        bool At(float cu, float cv, float ru, float rv) { return Mathf.Abs(u - cu) <= ru && Mathf.Abs(v - cv) <= rv; }
        switch (k)
        {
            case "dog": if (At(.3f, -.1f, .09f, .1f) || At(0, .38f, .15f, .1f)) return dark; if (u > .55f) return Hex("#6a3a1a"); if (At(0, .4f, .3f, .3f)) return Hex("#e8c090"); return null;
            case "cat": if (At(.34f, .12f, .03f, .1f) || At(.0f, .3f, .0f, .0f)) return dark; if (At(.34f, .12f, .1f, .12f)) return Hex("#9ad850"); if (At(0, .38f, .07f, .05f)) return Hex("#ff9ab0"); return null;
            case "boar": if (At(.4f, -.05f, .08f, .08f) || At(.12f, .4f, .05f, .07f)) return dark; if (At(0, .4f, .38f, .28f)) return Hex("#d89a8a"); if (v > .62f && u >= .38f && u <= .6f) return Color.white; return null;
            case "salamander": if (At(.16f, -.78f, .07f, .07f)) return dark; if (At(0, -.15f, .1f, .08f) || At(0, .25f, .1f, .08f)) return Hex("#ffd21e"); return null;
            case "eagle": if (At(.1f, -.72f, .04f, .04f)) return dark; if (At(0, -.52f, .07f, .07f)) return Hex("#f2b230"); if (v < -.5f && u < .25f) return light; if (v > .5f && u < .25f) return light; return null;
            case "stag": if (At(.2f, .25f, .06f, .07f) || At(0, .85f, .12f, .08f)) return dark; if (v < -.1f) return Hex("#e8d4a0"); return null;
            case "bingbong": if (v <= -.5f) return u < .1f ? Hex("#2a4fd8") : Hex("#d83a2a"); if (At(.46f, -.02f, .07f, .12f)) return dark; if (At(.42f, 0, .2f, .26f)) return Hex("#f6f2b4"); if (At(0, .15f, .13f, .07f)) return Hex("#f08a1e"); return null;
            case "turtle": if (At(.1f, -.82f, .04f, .04f)) return dark; if (u * u / .46f + (v - .1f) * (v - .1f) / .52f <= 1 && ((At(0, .1f, .04f, .5f)) || (At(.25f, .1f, .25f, .04f)))) return Hex("#c8e6a0"); return null;
            default: return null;
        }
    }
    static Color Cell(string k, int i, int j, Color c) { return Detail(k, i, j) ?? Color.Lerp(c * 1.12f, c * .72f, (i + j) / (2f * G)).WithA(1); }
    static Color WithA(this Color c, float a) { c.a = a; return c; }
    static float Hs(int i, int j) { return Mathf.Abs(Mathf.Sin(i * 12.9898f + j * 78.233f) * 43758.55f) % 1f; }
    static void ChipStart(string key, int md)
    {
        mode = md; fin = false; gem = key; t0 = Time.unscaledTime; pops.Clear(); deb.Clear(); ResetFx(); fine = false; strikes = 26; shapeCells = excessCells = removedExcess = crackedN = 0;
        for (int j = 0; j < G; j++) for (int i = 0; i < G; i++)
        {
            rock[i, j] = true; cracked[i, j] = false; shape[i, j] = InShape(key, (i + .5f) / G * 2 - 1, (j + .5f) / G * 2 - 1);
            if (shape[i, j]) shapeCells++; else excessCells++;
        }
    }
    static void Strike(int hx, int hy, Rect gr)
    {
        int r = fine ? 0 : 1, hurt = 0, took = 0; strikes--;
        for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
        {
            int i = hx + dx, j = hy + dy; if (i < 0 || j < 0 || i >= G || j >= G || !rock[i, j]) continue;
            rock[i, j] = false; var cp = new Vector2(gr.x + (i + .5f) * CS, gr.y + (j + .5f) * CS);
            if (shape[i, j]) { cracked[i, j] = true; crackedN++; hurt++; } else { removedExcess++; took++; }
            for (int k = 0; k < 5; k++) deb.Add((cp, new Vector2(Random.Range(-70f, 70f), Random.Range(-90f, -10f)), Time.unscaledTime, mode == 3 ? Hex("#8a5a30") : Hex("#8a8680")));
        }
        var top = new Vector2(gr.x + (hx + .5f) * CS, gr.y + hy * CS);
        if (hurt > 0)
        {
            streak = 0; Spark(top, "Cracked!", Hex("#ff8a7a")); Game.I.Sfx("crack"); Hit(9, Hex("#ff3a2a"));
        }
        else if (took == 0) Spark(top, "Nothing there", mute2);
        else
        {
            streak++; bestStreak = Mathf.Max(bestStreak, streak); Game.I.Sfx(mode == 3 ? "carve" : "chisel", streak); Hit(3, Color.clear);
            Spark(top, took >= 9 ? "Great cut!" : streak > 1 ? "Clean x" + streak : "Clean", took >= 9 || streak >= 4 ? goldT : cream);
            if (streak % 4 == 0) { strikes++; Spark(top + new Vector2(0, -20), "+1 strike", Hex("#8ee86a")); Game.I.Sfx("perfect", streak / 4); }
        }
        // everything spare is gone: finish on the spot
        if (strikes <= 0 || removedExcess >= excessCells) FinishChip();
    }
    static float Clean { get { return excessCells > 0 ? removedExcess / (float)excessCells : 1; } }
    static int LiveQ { get { if (mode == 2) return fin ? quality : BuildQ(bScore.Count); return Mathf.Clamp(Mathf.RoundToInt(100 * Clean * (1 - 1.5f * crackedN / (float)shapeCells)), 0, 100); } }
    // four fifths come from the hits (each part is worth 80 / Steps), one fifth from the stone, and three perfect hits in a row add 5.
    // Perfect hits on any stone reach two stars, and on a decent stone three
    static int BuildQ(int parts) { float sum = 0; for (int i = 0; i < parts; i++) sum += bScore[i]; return Mathf.Min(100, Mathf.RoundToInt((gemQ * .2f + sum * 80 / Steps) * bMul) + (bestStreak >= 3 ? 5 : 0)); }
    static void FinishChip()
    {
        fin = true; quality = Mathf.Max(3, LiveQ); t0 = Time.unscaledTime;
        if (mode == 1) { S.cut[gem]++; S.cq[gem] = State.Get(S.cq, gem) + quality; }
        else { S.art[art.k] = 1; Village.I.Refresh(); S.cq["art_" + art.k] = quality; HUD.ArtFly(art.k); HUD.Floater(art.n, goldT, HUD.vw / 2, HUD.vh * .55f, 28, -40, 3200); }
        Pay(); S.Save(); FinishFx();
    }
    static string ChipDraw(float x, float y, float w, float h, float cx, Color gc)
    {
        float jolt = Mathf.Max(0, 1 - (Time.unscaledTime - shakeAt) / .18f) * shakeK;
        float left = mode == 3 ? x + w - 24 - G * CS : cx - G * CS / 2; // carving: the picture to copy sits on the left
        var gr = new Rect(left + Mathf.Sin(Time.unscaledTime * 90) * jolt, y + 72 + Mathf.Cos(Time.unscaledTime * 77) * jolt, G * CS, G * CS); var mp = Event.current.mousePosition; int hx = -1, hy = -1;
        if (!fin && gr.Contains(mp)) { hx = (int)((mp.x - gr.x) / CS); hy = (int)((mp.y - gr.y) / CS); }
        if (!fin && hx >= 0 && strikes > 0 && Click(gr)) Strike(hx, hy, gr);
        Box(new Rect(gr.x - 6, gr.y - 6, gr.width + 12, gr.height + 12), Hex("#0d0906"), 10);
        for (int j = 0; j < G; j++) for (int i = 0; i < G; i++)
        {
            var cr = new Rect(gr.x + i * CS, gr.y + j * CS, CS, CS); Color c;
            if (rock[i, j])
            {
                bool edge = (i > 0 && !rock[i - 1, j]) || (j > 0 && !rock[i, j - 1]); float hs = Hs(i, j);
                if (mode == 3) { float gn = .86f + .14f * Mathf.Sin(j * 1.9f + hs * 3); c = new Color(.55f * gn, .37f * gn, .2f * gn); }
                else { float g = .36f + .13f * hs; c = new Color(g, g * .97f, g * .92f); }
                if (edge) c = Color.Lerp(c, Color.white, .16f);
                if (shape[i, j]) c = Color.Lerp(c, mode == 3 ? Hex("#ffe7a8") : gc, mode == 3 ? .38f : .2f); // the hidden shape shows through the block
            }
            else if (cracked[i, j]) c = Hex("#5a2a22");
            else if (shape[i, j] && mode == 3) c = Cell(art.k, i, j, gc);
            else if (shape[i, j]) { c = Color.Lerp(gc * 1.12f, gc * .72f, (i + j) / (2f * G)); if ((i + j) % 5 == 0) c = Color.Lerp(c, Color.white, .15f); c.a = 1; }
            else c = Hex("#16100b");
            Box(cr, c);
        }
        if (mode == 3)
        {
            // a bright line round the part to keep
            var line = A(Hex("#ffd23f"), .75f + .25f * Mathf.Sin(Time.unscaledTime * 4));
            for (int j = 0; j < G; j++) for (int i = 0; i < G; i++)
            {
                if (!shape[i, j]) continue; float px = gr.x + i * CS, py = gr.y + j * CS;
                if (i == 0 || !shape[i - 1, j]) Box(new Rect(px - 1, py - 1, 2, CS + 2), line);
                if (i == G - 1 || !shape[i + 1, j]) Box(new Rect(px + CS - 1, py - 1, 2, CS + 2), line);
                if (j == 0 || !shape[i, j - 1]) Box(new Rect(px - 1, py - 1, CS + 2, 2), line);
                if (j == G - 1 || !shape[i, j + 1]) Box(new Rect(px - 1, py + CS - 1, CS + 2, 2), line);
            }
            var pv = new Rect(x + 18, y + 72 - 6, gr.x - x - 36, gr.height + 12);
            Panel(pv, Hex("#ffffff0c"), Hex("#ffd23f55"), 10);
            Text(new Rect(pv.x, pv.y + 10, pv.width, 20), "Carve this", 14, goldT, true, TextAnchor.MiddleCenter);
            float side = pv.width - 20; DrawShape(new Rect(pv.x + 10, pv.y + 40, side, side), art.k, gc);
            Text(new Rect(pv.x + 8, pv.y + 48 + side, pv.width - 16, pv.height - side - 52), "Cut away everything outside the gold line.", 12, mute2, false, TextAnchor.UpperCenter, true);
        }
        float fa = 1 - (Time.unscaledTime - flashAt) / .25f; if (fa > 0 && flashC.a > 0) Border(new Rect(gr.x - 8, gr.y - 8, gr.width + 16, gr.height + 16), A(flashC, fa), 5, 10);
        if (hx >= 0 && strikes > 0) { int r = fine ? 0 : 1; Border(new Rect(gr.x + (hx - r) * CS, gr.y + (hy - r) * CS, (2 * r + 1) * CS, (2 * r + 1) * CS), A(Color.white, .8f), 2); }
        foreach (var d in deb.ToArray()) // flying chips
        {
            float a = Time.unscaledTime - d.t; if (a > .6f) { deb.Remove(d); continue; }
            var p = d.p + d.v * a + new Vector2(0, 260 * a * a); Box(new Rect(p.x - 2.5f, p.y - 2.5f, 5, 5), A(d.c, 1 - a / .6f));
        }
        float by = y + 304;
        if (!fin)
        {
            float bw = (w - 36 - 16) / 3;
            if (Btn(new Rect(x + 18, by, bw, 34), "Chunk", fine ? Hex("#2a2016") : accent, fine ? cream : Hex("#1a1008"), 14, true, 8, null, true)) fine = false;
            if (Btn(new Rect(x + 18 + bw + 8, by, bw, 34), "Fine", fine ? accent : Hex("#2a2016"), fine ? Hex("#1a1008") : cream, 14, true, 8, null, true)) fine = true;
            if (Btn(new Rect(x + 18 + 2 * (bw + 8), by, bw, 34), "Finish", Hex("#2a2016"), cream, 14, true, 8, Hex("#ffffff30"), true)) FinishChip();
        }
        QBar(new Rect(x + 40, y + 352, w - 80, 14), fin ? quality : LiveQ);
        if (fin) Banner(cx, y + 318);
        string nm = mode == 3 ? art.n : gem;
        return fin ? "A " + QName(quality) + " " + nm + " (quality " + quality + "%)" : "Strikes " + strikes + " · cleared " + Mathf.RoundToInt(Clean * 100) + "%" + (crackedN > 0 ? " · cracked " + crackedN : "") + (streak > 1 ? " · streak " + streak : "");
    }

    // ---------- jeweller
    static int step; static float stepT, zc, zw, speed; static readonly List<float> bScore = new List<float>();
    static int Steps { get { return piece == "necklace" ? 5 : 3; } }
    static void NewStep() { stepT = Time.unscaledTime; zc = Random.Range(.25f, .75f); zw = Mathf.Lerp(.24f, .12f, step / (float)(Steps - 1)); speed = .8f + step * .12f; lastTick = 0; }
    static string BuildDraw(Event e, float x, float y, float w, float h, float cx, Color gc, float inner)
    {
        // the piece: a continuous band (ring) or chain (necklace) of overlapping links, one section per placed step,
        // with the setting for the stone drawn from the start: top of the ring, bottom of the chain
        int arcs = Steps - 1; bool ring = piece == "ring"; var mid = new Vector2(cx, y + (ring ? 150 : 96));
        int per = ring ? 16 : 10; float gap = .3f; // ring: angle left open for the setting
        Vector2 At(float u)
        {
            if (ring) { float an = -Mathf.PI / 2 + gap + u * (Mathf.PI * 2 - 2 * gap); return mid + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * 52; }
            float an2 = u * Mathf.PI; return mid + new Vector2(-Mathf.Cos(an2) * 120, Mathf.Sin(an2) * 96);
        }
        var sp = ring ? mid + new Vector2(0, -52) : mid + new Vector2(0, 96 + 20); // the stone sits on the band / hangs from the chain
        for (int a = 0; a < arcs; a++) for (int b = 0; b < per; b++)
        {
            var p = At((a * per + b + .5f) / (arcs * per)); bool done = a < bScore.Count;
            if (!done) { Box(new Rect(p.x - 3, p.y - 3, 6, 6), Hex("#ffffff14"), 3); continue; } // faint guide where the next part goes
            float sloppy = (1 - bScore[a]) * 4; p += new Vector2(Mathf.Sin(a * 7 + b * 3) * sloppy, Mathf.Cos(a * 5 + b * 11) * sloppy);
            var col = Color.Lerp(Hex("#8a7a5a"), Hex("#ffd23f"), bScore[a]); if (b % 2 == 1) col = Color.Lerp(col, Color.white, .18f); // alternate links read as a chain
            Box(new Rect(p.x - 6.5f, p.y - 6.5f, 13, 13), col, 6.5f); Border(new Rect(p.x - 6.5f, p.y - 6.5f, 13, 13), A(Color.black, .3f), 1, 6.5f);
        }
        float ss = ring ? 24 : 30;
        if (!ring) { Box(new Rect(sp.x - 2, sp.y - 24, 4, 12), Hex("#ffd23f"), 2); Box(new Rect(sp.x - 5, sp.y - 30, 10, 10), Hex("#ffd23f"), 5); } // bail joining the stone to the chain
        Diamond(sp, ss + 10, bScore.Count == Steps ? Hex("#ffd23f") : Hex("#6a5a3a")); // the mount, with its prongs
        foreach (var pr in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) }) Box(new Rect(sp.x + pr.x * (ss * .78f) - 2.5f, sp.y + pr.y * (ss * .78f) - 2.5f, 5, 5), bScore.Count == Steps ? Hex("#fff0b0") : Hex("#8a7a5a"), 2.5f);
        if (bScore.Count == Steps) Diamond(sp, ss, Color.Lerp(Color.Lerp(gc, Color.gray, .5f), gc, bScore[arcs]));
        else Diamond(sp, ss - 6, Hex("#00000055"));
        // the needle
        float by = y + 262; var bar = new Rect(x + 18, by, inner, 22);
        Box(bar, Hex("#2a2016"), 6); Border(bar, Hex("#ffffff30"), 1, 6);
        float lit = 1 - (Time.unscaledTime - flashAt) / .3f; if (lit > 0) Border(new Rect(bar.x - 4, bar.y - 4, bar.width + 8, bar.height + 8), A(flashC, lit), 4, 8);
        if (!fin)
        {
            var z = new Rect(bar.x + (zc - zw / 2) * inner, by, zw * inner, 22); Box(z, Hex("#55c878aa"), 5);
            float travel = (Time.unscaledTime - stepT) * speed, m = Mathf.PingPong(travel, 1);
            if (e.type == EventType.Repaint && Mathf.Floor(travel) > lastTick) { lastTick = Mathf.Floor(travel); Game.I.Sfx("tick"); }
            Box(new Rect(bar.x + (zc - zw * .25f) * inner, by, zw * .5f * inner, 22), goldT, 4); // the perfect middle
            Box(new Rect(bar.x + m * inner - 3, by - 4, 6, 30), Color.white, 3);
            string label = step == arcs ? "Set the stone" : "Place part " + (step + 1) + " of " + arcs;
            bool space = e.type == EventType.KeyDown && e.keyCode == KeyCode.Space; if (space) e.Use();
            if (Btn(new Rect(x + 18, y + h - 58, inner, 40), label, accent, Hex("#1a1008"), 15, true, 8, null, true) || space)
            {
                float d = Mathf.Abs(m - zc), s = d <= zw * .25f ? 1 : Mathf.Clamp01(1 - d / (zw * 1.5f)); bool perfect = s >= 1;
                streak = perfect ? streak + 1 : 0; bestStreak = Mathf.Max(bestStreak, streak);
                bScore.Add(s); step++;
                Spark(new Vector2(cx, by - 14), perfect ? (streak > 1 ? "Perfect x" + streak + "!" : "Perfect!") : s > .6f ? "Good" : s > .25f ? "Sloppy" : "Missed!", perfect ? goldT : s > .6f ? cream : Hex("#ff8a7a"));
                Game.I.Sfx("anvil"); if (perfect) Game.I.Sfx("perfect", streak); else if (s <= .25f) Game.I.Sfx("crack");
                Hit(perfect ? 7 : 3, perfect ? goldT : s > .6f ? Hex("#8ee86a") : Hex("#ff3a2a"));
                for (int k = 0; k < (perfect ? 22 : 8); k++) deb.Add((new Vector2(bar.x + m * inner, by), new Vector2(Random.Range(-110f, 110f), Random.Range(-150f, -30f)), Time.unscaledTime, perfect ? goldT : Hex("#c9bfa8")));
                if (step >= Steps)
                {
                    quality = BuildQ(Steps);
                    S.acc.Add(new Acc { id = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + Random.value, t = piece, s = gem, q = quality, mt = bMetal, mods = Rules.RollMods(piece, quality) });
                    fin = true; t0 = Time.unscaledTime; Pay(); S.Save(); Village.I.PaintSigns(); FinishFx();
                }
                else NewStep();
            }
            Flying(); QBar(new Rect(x + 40, y + 304, inner - 44, 14), LiveQ);
            return label + " · " + QName(gemQ) + " stone, best " + Mathf.Min(100, Mathf.RoundToInt(gemQ * .2f + 85)) + "%";
        }
        Flying(); QBar(new Rect(x + 40, y + 304, inner - 44, 14), quality); Banner(cx, y + 270);
        return "A " + QName(quality) + " " + gem + " " + piece + " (quality " + quality + "%)";
    }

    static void Flying() // sparks off the hammer, and the bar flashing with the result
    {
        foreach (var d in deb.ToArray())
        {
            float a = Time.unscaledTime - d.t; if (a > .6f) { deb.Remove(d); continue; }
            var p = d.p + d.v * a + new Vector2(0, 260 * a * a); Box(new Rect(p.x - 2.5f, p.y - 2.5f, 5, 5), A(d.c, 1 - a / .6f), 2.5f);
        }
    }
    static void FinishFx() { Game.me.shake = .5f; HUD.Flash(.4f); HUD.Toast(mode == 3 ? "A " + QName(quality) + " " + art.n + " is carved: " + Rules.ArtText(art) : "A " + QName(quality) + " " + gem + (mode == 2 ? " " + piece : "") + " is ready!", 3); }
}
