using System.Collections.Generic;
using UnityEngine;
using static UI;

// Fishing at the lake in your Base: five rarities, fifteen fish, each with its own size, weight and look.
//  - press E on the pier, wait for a bite, then hold the mouse or Space to raise the cursor and keep it on the green zone
//  - the bar fills while you are on the zone and drains while you are off it; rarer fish move faster and have a smaller zone
//  - a catch plays a close-up of you holding the fish (Game.FishCatch)
//  - the fisherman beside the lake buys the fish; heavier fish pay more
public static class FishData
{
    public class Rar { public string n, hex; public int rate; public float p, z, sp, gain, loss; }
    public class Sp { public string n, top, bel, fin, pat, mk, mk2, ext; public int r; public float wmin, wmax, len, hh; }
    public const int BAGMAX = 40;

    // rate: gold per kg. p: chance in percent. z: height of the green zone. sp: how fast the fish moves. gain, loss: bar change per second on and off the zone
    public static readonly Rar[] RAR = {
        new Rar { n = "Common", hex = "#c9d2da", rate = 8, p = 58, z = .30f, sp = .55f, gain = .30f, loss = .12f },
        new Rar { n = "Uncommon", hex = "#6fe58f", rate = 14, p = 26, z = .25f, sp = .75f, gain = .26f, loss = .14f },
        new Rar { n = "Rare", hex = "#58b4ff", rate = 28, p = 11, z = .20f, sp = 1f, gain = .22f, loss = .16f },
        new Rar { n = "Epic", hex = "#c07bff", rate = 60, p = 4.2f, z = .16f, sp = 1.3f, gain = .19f, loss = .18f },
        new Rar { n = "Legendary", hex = "#ffb52e", rate = 140, p = .8f, z = .125f, sp = 1.65f, gain = .17f, loss = .20f },
    };

    static Sp F(string n, int r, float w0, float w1, float len, float hh, string top, string bel, string fin, string pat, string mk = null, string mk2 = null, string ext = "")
    {
        return new Sp { n = n, r = r, wmin = w0, wmax = w1, len = len, hh = hh, top = top, bel = bel, fin = fin, pat = pat, mk = mk, mk2 = mk2, ext = ext };
    }
    public static readonly Sp[] FISH = {
        F("Minnow", 0, .05f, .3f, .24f, .26f, "#7f8d76", "#dfe2cf", "#cdbb9a", "stripe", "#4b5a4455"),
        F("Perch", 0, .2f, 1.2f, .36f, .34f, "#6f8a3a", "#e8dca2", "#d8662a", "bands", "#2b3912aa", null, "spike"),
        F("Roach", 0, .2f, 1f, .34f, .30f, "#8da0ad", "#f0f3f1", "#e0553a", "scales", "#ffffff40"),
        F("Trout", 1, .8f, 3.5f, .56f, .24f, "#8a8f5a", "#f2e9c9", "#bba46a", "spots", "#2a1d12", "#d83a2a"),
        F("Bream", 1, 1f, 4f, .50f, .48f, "#a5895a", "#f2e2b4", "#6a5538", "scales", "#3a2c1a55"),
        F("Golden Carp", 1, 2f, 8f, .66f, .34f, "#c8902c", "#f6dc90", "#e8b04a", "scales", "#7a521655", null, "whisk"),
        F("Pike", 2, 4f, 14f, .98f, .20f, "#4e6d2c", "#dedca0", "#6c7d3c", "bands", "#d8d27a88", null, "snout"),
        F("Salmon", 2, 3f, 12f, .88f, .27f, "#7d8fa0", "#f4c4b0", "#c27b64", "spots", "#1a1a22"),
        F("Catfish", 2, 5f, 18f, .92f, .28f, "#4d4a46", "#a9a090", "#3a3835", "spots", "#2a2825", null, "whisk"),
        F("Golden Koi", 3, 6f, 20f, .94f, .32f, "#ffa22b", "#fff0d8", "#ffd08a", "patches", "#e8382a", "#ffffff"),
        F("Electric Eel", 3, 7f, 22f, 1.45f, .10f, "#27463a", "#e2a42c", "#4ad8ff", "glowlines", "#4af0ffcc", null, "glow"),
        F("Armoured Sturgeon", 3, 20f, 45f, 1.35f, .20f, "#56667a", "#dcd8c8", "#8a96a4", "scales", "#00000033", null, "spike,snout,whisk"),
        F("Dragon Koi", 4, 30f, 70f, 1.5f, .30f, "#d8221a", "#ffcf70", "#ff8a3a", "patches", "#ffb02a", "#fff3c8", "whisk,horn,crown,glow"),
        F("Abyss Angler", 4, 40f, 100f, 1.3f, .50f, "#10183a", "#3a2a6a", "#6a3ad8", "spots", "#6ae8ff", null, "lure,spike,glow"),
        F("Aurora Leviathan", 4, 60f, 120f, 1.7f, .28f, "#27c8d8", "#d8a0ff", "#8af0ff", "glowlines", "#ffffffaa", null, "crown,whisk,glow"),
    };

    public static Color Col(int rarity) { return Painter.Hex(RAR[rarity].hex); }
    public static int HexInt(string s) { return System.Convert.ToInt32(s.TrimStart('#').Substring(0, 6), 16); }
    public static string Kg(float w) { return (w < 10 ? w.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : w.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)) + " kg"; }
    public static int Price(int i, float w) { return Mathf.Max(1, Mathf.RoundToInt(w * RAR[FISH[i].r].rate * Rules.Boost())); }
    public static string Pack(int i, float w) { return i + ":" + Mathf.RoundToInt(w * 1000); }
    public static bool Parse(string s, out int i, out float w)
    {
        i = 0; w = 0; if (s == null) return false; var p = s.Split(':'); if (p.Length != 2) return false;
        if (!int.TryParse(p[0], out i) || !int.TryParse(p[1], out int g)) return false;
        w = g / 1000f; return i >= 0 && i < FISH.Length && w > 0;
    }
    // pick a fish by rarity, then a species of that rarity; heavy ones are rarer inside a species
    public static void Roll(out int idx, out float w)
    {
        float x = Random.value * 100; int r = 0; for (; r < RAR.Length - 1; r++) { x -= RAR[r].p; if (x < 0) break; }
        var list = new List<int>(); for (int i = 0; i < FISH.Length; i++) if (FISH[i].r == r) list.Add(i);
        idx = list[Random.Range(0, list.Count)]; var f = FISH[idx];
        w = Mathf.Round((f.wmin + (f.wmax - f.wmin) * Mathf.Pow(Random.value, 1.6f)) * 100) / 100f;
    }
}

public static class Fishing
{
    static State S { get { return Game.S; } }
    static readonly Color cream = Hex("#fff3dc"), mute2 = Hex("#d8cbb0"), accent = Hex("#eca352"), goldT = Hex("#ffd66b");
    // 0 idle, 1 waiting for a bite, 2 reeling, 3 the fish got away
    static int phase; static float wait, age, pos, vel, zh, zc, zt, rt, prog; static int idx; static float weight; static FishData.Rar rar;
    public static bool Busy { get { return phase == 1 || phase == 2; } }

    public static bool Begin()
    {
        if (S.fbag.Count >= FishData.BAGMAX) { HUD.Toast("Your fish bucket is full. Sell your fish to the fisherman first.", 3); Game.I.Sfx("deny"); return false; }
        Cast(); return true;
    }
    static void Cast()
    {
        phase = 1; wait = Random.Range(1.6f, 4f); if (Lake.I != null) Lake.I.Bob("cast");
    }
    public static void Cancel() { if (phase == 0) return; phase = 0; if (Lake.I != null) Lake.I.Bob("off"); }

    // the physics run once per frame (Draw runs for every GUI event)
    public static void Tick(float dt)
    {
        if (phase == 1)
        {
            if ((wait -= dt) > 0) return;
            FishData.Roll(out idx, out weight); rar = FishData.RAR[FishData.FISH[idx].r];
            phase = 2; age = 0; pos = .15f; vel = 0; zh = rar.z; zc = zt = .5f; rt = 0; prog = .3f;
            if (Lake.I != null) Lake.I.Bob("bite"); Game.I.Sfx("power"); return;
        }
        if (phase != 2) return;
        bool up = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space); age += dt;
        vel = Mathf.Clamp(vel + (up ? 3.6f : -2.7f) * dt, -1.5f, 1.7f); pos += vel * dt;
        if (pos < 0) { pos = 0; vel = Mathf.Max(0, -vel * .3f); }
        if (pos > 1) { pos = 1; vel = Mathf.Min(0, -vel * .3f); }
        if ((rt -= dt) <= 0) { zt = Random.Range(zh / 2, 1 - zh / 2); rt = Random.Range(.45f, 1.3f) / rar.sp; }
        float mv = .42f * rar.sp * dt, df = zt - zc; zc += Mathf.Abs(df) < mv ? df : Mathf.Sign(df) * mv;
        bool on = Mathf.Abs(pos - zc) <= zh / 2; prog = Mathf.Clamp01(prog + (on ? rar.gain : -rar.loss) * dt);
        if (prog >= 1) Win(); else if (prog <= 0 && age > .8f) Lose();
    }
    static void Win()
    {
        int i = idx; float w = weight; phase = 0; if (Lake.I != null) Lake.I.Bob("off");
        S.fbag.Add(FishData.Pack(i, w)); S.fn++;
        string k = i.ToString(); S.fdex[k] = State.Get(S.fdex, k) + 1; S.fbest[k] = Mathf.Max(State.Get(S.fbest, k), Mathf.RoundToInt(w * 1000));
        S.Save(); Menu.CloseStation(); Game.I.FishCatch(i, w);
    }
    static void Lose()
    {
        phase = 3; if (Lake.I != null) Lake.I.Bob("off"); Game.I.Sfx("lose");
    }

    // ---------- the dialog
    public static void Draw(Event e)
    {
        Box(new Rect(0, 0, W, H), Hex("#0a070580"));
        float w = Mathf.Min(420, W * .94f), h = 470, x = (W - w) / 2, y = Mathf.Max(6, (H - h) / 2), inner = w - 36;
        var edge = phase == 2 ? FishData.Col(FishData.FISH[idx].r) : Hex("#ffffff20");
        Panel(new Rect(x, y, w, h), Hex("#1a140d"), edge, 14, phase == 2 ? 3 : 1);
        Text(new Rect(x + 18, y + 14, inner, 30), "Fishing", 22, cream, true, TextAnchor.UpperLeft, false, true);
        string msg = phase == 1 ? "Waiting for a bite" + new string('.', 1 + (int)(Time.unscaledTime * 2.5f) % 3) : phase == 2 ? "Hold the mouse or Space to raise the cursor. Keep it on the green zone!" : "The fish got away...";
        Text(new Rect(x + 18, y + 46, inner, 40), msg, 14, phase == 3 ? Hex("#ff8a7a") : mute2, false, TextAnchor.UpperLeft, true);
        // the bar: the green zone follows the fish, the white cursor is yours
        float bx = x + w / 2 - 50, by = y + 98, bw = 64, bh = 290;
        Box(new Rect(bx - 6, by - 6, bw + 12, bh + 12), Hex("#ffffff14"), 10);
        Box(new Rect(bx, by, bw, bh), phase == 2 ? Hex("#10344f") : Hex("#0c1f2e"), 8);
        if (phase == 2)
        {
            float zt0 = by + bh * (1 - (zc + zh / 2)), zhp = bh * zh; bool on = Mathf.Abs(pos - zc) <= zh / 2;
            Box(new Rect(bx, zt0, bw, zhp), on ? Hex("#3fe06acc") : Hex("#3fe06a77"), 6); Border(new Rect(bx, zt0, bw, zhp), Hex("#b6ffc8"), 2, 6);
            float fs = Mathf.Min(34, zhp - 4); Icon(new Rect(bx + bw / 2 - fs / 2, zt0 + zhp / 2 - fs / 2, fs, fs), "fish");
            float cy = by + (bh - 14) * (1 - pos); Box(new Rect(bx - 4, cy, bw + 8, 14), Color.white, 5);
            // progress
            var pr = new Rect(bx + bw + 14, by, 16, bh); Box(pr, Hex("#00000080"), 8);
            float ph = bh * prog; if (ph > 1) Box(new Rect(pr.x, pr.yMax - ph, pr.width, ph), prog > .66f ? Hex("#8ee86a") : prog > .33f ? goldT : Hex("#ff8a4a"), 8);
        }
        else if (phase == 1) Icon(new Rect(bx + 8, by + bh / 2 - 24, 48, 48), "fish", .6f);
        float yy = y + h - 58;
        if (phase == 3)
        {
            float bwid = (inner - 8) / 2;
            if (Btn(new Rect(x + 18, yy, bwid, 40), "Cast again", accent, Hex("#1a1008"), 15, true, 8, null, true)) { if (S.fbag.Count >= FishData.BAGMAX) { HUD.Toast("Your fish bucket is full.", 2.5f); Game.I.Sfx("deny"); } else { Cast(); Game.I.Sfx("step"); } }
            if (Btn(new Rect(x + 26 + bwid, yy, bwid, 40), "Stop (Esc)", Hex("#2a2016"), cream, 15, true, 8, Hex("#ffffff30"), true)) Menu.CloseStation();
        }
        else if (Btn(new Rect(x + 18, yy, inner, 40), "Stop (Esc)", Hex("#2a2016"), cream, 15, true, 8, Hex("#ffffff30"), true)) Menu.CloseStation();
    }
}
