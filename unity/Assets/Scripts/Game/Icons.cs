using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Painted stand-ins for the emoji and SVG icons of the web HUD (Unity's text can't draw colour emoji).
// Each icon is drawn on a 32 x 32 grid, painted at 64 x 64.
public static class Icons
{
    static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetIconsCache() { cache.Clear(); } // a second Play without a domain reload must not reuse destroyed materials (they draw pink)
    static Painter g; const float K = 2;

    public static Texture2D Get(string key)
    {
        if (key == null) return null;
        if (cache.TryGetValue(key, out var t)) return t;
        if (key == "coffee")
        {
            var can = Resources.Load<Texture2D>("Menu/cowred");
            if (can != null) { cache[key] = can; return can; }
        }
        if (key == "ratone")
        {
            var rat = Resources.Load<Texture2D>("Menu/ratone");
            if (rat != null) { cache[key] = rat; return rat; }
        }
        if (key == "almost")
        {
            var fr = Resources.Load<Texture2D>("Menu/almost");
            if (fr != null) { cache[key] = fr; return fr; }
        }
        if (key == "tatakae")
        {
            var lv = Resources.Load<Texture2D>("Menu/tatakae");
            if (lv != null) { cache[key] = lv; return lv; }
        }
        if (key == "strawhat")
        {
            var flag = Resources.Load<Texture2D>("Menu/strawhat");
            if (flag != null) { cache[key] = flag; return flag; }
        }
        if (key.StartsWith("pw_"))
        {
            var art = Resources.Load<Texture2D>("Menu/" + key); // the power-up pictures
            if (art != null) { cache[key] = art; return art; }
        }
        g = new Painter(64, 64);
        try { Paint(key); } catch (Exception e) { Debug.LogWarning("icon " + key + ": " + e.Message); }
        t = g.ToTexture(true, false, true); t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 1;
        cache[key] = t; return t;
    }

    // ---------- a tiny path language: M x y, L x y, Q cx cy x y, Z (absolute, 32 grid)
    // returns one point list per subpath (each M starts a new one)
    static List<List<Vector2>> P(string d)
    {
        var tok = System.Text.RegularExpressions.Regex.Replace(d.Replace(",", " "), "([A-Za-z])", " $1 ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var all = new List<List<Vector2>>(); List<Vector2> l = null; int i = 0; char cmd = 'M';
        float N() { return float.Parse(tok[i++], CultureInfo.InvariantCulture) * K; }
        while (i < tok.Length)
        {
            if (char.IsLetter(tok[i][0])) { cmd = char.ToUpperInvariant(tok[i++][0]); if (cmd == 'Z') continue; }
            else if (cmd == 'Z') { i++; continue; }
            if (cmd == 'M') { l = new List<Vector2>(); all.Add(l); l.Add(new Vector2(N(), N())); cmd = 'L'; }
            else if (cmd == 'L') { if (l == null) { l = new List<Vector2>(); all.Add(l); } l.Add(new Vector2(N(), N())); }
            else if (cmd == 'Q') { if (l == null) { l = new List<Vector2>(); all.Add(l); } var c = new Vector2(N(), N()); var e = new Vector2(N(), N()); Painter.Quad(l, c, e, 10); }
            else i++;
        }
        return all;
    }
    static Color C(string h) { return Painter.Hex(h); }
    static void F(string d, string c) { foreach (var l in P(d)) if (l.Count > 2) g.Fill(l, C(c)); }
    static void S(string d, float w, string c) { foreach (var l in P(d)) if (l.Count > 1) g.Stroke(l, w * K, C(c)); }
    static void E(float x, float y, float rx, float ry, string c, float rot = 0) { g.Ellipse(x * K, y * K, rx * K, ry * K, rot, C(c)); }
    static void O(float x, float y, float r, float w, string c) { var l = new List<Vector2>(); for (int i = 0; i <= 40; i++) { float a = i / 40f * Mathf.PI * 2; l.Add(new Vector2((x + Mathf.Cos(a) * r) * K, (y + Mathf.Sin(a) * r) * K)); } g.Stroke(l, w * K, C(c)); }
    // a chest full of gold in a 32 grid, moved to x, y and scaled
    static void Chest(float x, float y, float k)
    {
        void B(float a, float b, float w, float h, float r, string c) { Rr(x + a * k, y + b * k, w * k, h * k, r * k, c); }
        B(4, 3, 24, 11, 5, "#8a4a22"); B(6, 6, 20, 8, 2, "#3a1c0c"); for (int i = 0; i < 7; i++) E(x + (8 + i * 2.7f) * k, y + (13 - i % 2 * 2) * k, 2.4f * k, 1.9f * k, i % 2 == 0 ? "#ffd23f" : "#ffe98a");
        B(3, 14, 26, 14, 1.5f, "#a55c2c"); B(3, 14, 26, 2.4f, 1, "#ffcf4a"); B(6.5f, 14, 2.6f, 14, 0, "#ffcf4a"); B(23, 14, 2.6f, 14, 0, "#ffcf4a"); B(13.5f, 16, 5, 6, 1, "#ffcf4a"); E(x + 16 * k, y + 18.6f * k, 1.1f * k, 1.3f * k, "#3a1c0c");
    }
    static void Rr(float x, float y, float w, float h, float r, string c)
    {
        r = Mathf.Min(r, Mathf.Min(w, h) / 2); var l = new List<Vector2>();
        void Arc(float cx, float cy, float a0) { for (int i = 0; i <= 6; i++) { float a = a0 + i / 6f * Mathf.PI / 2; l.Add(new Vector2((cx + Mathf.Cos(a) * r) * K, (cy + Mathf.Sin(a) * r) * K)); } }
        Arc(x + w - r, y + r, -Mathf.PI / 2); Arc(x + w - r, y + h - r, 0); Arc(x + r, y + h - r, Mathf.PI / 2); Arc(x + r, y + r, Mathf.PI);
        g.Fill(l, C(c));
    }
    static void Star(float x, float y, float r0, float r1, int n, string c, float rot = 0)
    {
        var l = new List<Vector2>(); for (int i = 0; i < n * 2; i++) { float a = rot + i * Mathf.PI / n, r = i % 2 == 0 ? r1 : r0; l.Add(new Vector2((x + Mathf.Cos(a) * r) * K, (y + Mathf.Sin(a) * r) * K)); }
        g.Fill(l, C(c));
    }

    static void Bottle(string liquid)
    {
        Rr(12.5f, 2, 7, 5, 1.5f, "#8a5a32"); Rr(12, 6, 8, 8, 1, "#cfe0e8"); E(16, 21, 11, 10, "#cfe0e8"); E(16, 22, 9, 7.8f, liquid); E(12.5f, 19, 2, 3, "#ffffff");
    }
    static void Paint(string k)
    {
        switch (k)
        {
            case "axe": S("M5 27 L21 8", 3.5f, "#c99255"); F("M17 3 Q26 3 28 13 L22 16 L13 8 Z", "#cfd8de"); S("M17 3 Q26 3 28 13", 1.2f, "#ffffff"); break;
            case "pick": S("M6 28 L20 9", 3.5f, "#c99255"); F("M6 6 Q20 -2 28 18 Q19 9 6 6 Z", "#cfd8de"); S("M6 6 Q20 -2 28 18", 2, "#cfd8de"); break;
            case "coin":
                E(16, 16, 14, 14, "#7a4a05"); E(16, 16, 12.5f, 12.5f, "#ffc928"); E(13, 12, 7, 6, "#fff3a8"); E(16, 16, 9.3f, 9.3f, "#ffc928"); O(16, 16, 9.3f, 1.4f, "#b8780a");
                S("M16 10 L16 22", 1.7f, "#8a5606"); S("M19 12.5 Q16 10.5 13.2 12.5 Q12 15 16 16 Q20 17 18.8 19.6 Q16 21.5 13 19.6", 1.7f, "#8a5606"); break;
            case "bag":
                S("M10 13 L10 10 Q10 5 16 5 Q22 5 22 10 L22 13", 2.6f, "#7a4a24"); Rr(5, 11, 22, 18, 5.5f, "#4a2a10"); Rr(6.5f, 12.5f, 19, 15, 4.5f, "#c27a3a");
                Rr(10, 17.5f, 12, 7.5f, 2, "#4a2a10"); Rr(11, 18.5f, 10, 5.5f, 1.6f, "#e9a65e"); S("M16 18 L16 21", 1.4f, "#4a2a10"); break;
            case "bolt": F("M19 2 L6 18 L14.5 18 L12 30 L26 12 L17.5 12 Z", "#ffd23f"); S("M19 2 L6 18 L14.5 18", 1, "#fff3a8"); break;
            case "target": E(16, 16, 13, 13, "#e0443a"); E(16, 16, 9.5f, 9.5f, "#ffffff"); E(16, 16, 6, 6, "#e0443a"); E(16, 16, 2.6f, 2.6f, "#ffffff"); S("M16 16 L28 4", 2, "#5a3a1a"); F("M25 2 L30 2 L30 7 Z", "#e8e0d0"); break;
            case "gem": case "diamond": F("M8 6 L24 6 L30 13 L16 29 L2 13 Z", k == "gem" ? "#5fd8ff" : "#d8f4ff"); F("M8 6 L12 13 L2 13 Z", "#b8f0ff"); F("M24 6 L20 13 L30 13 Z", "#3aa8d8"); F("M12 13 L20 13 L16 29 Z", k == "gem" ? "#9ae8ff" : "#ffffff"); S("M2 13 L30 13", 1, "#ffffff"); break;
            case "emerald": F("M10 4 L22 4 L28 10 L28 22 L22 28 L10 28 L4 22 L4 10 Z", "#1f9a4a"); F("M11 9 L21 9 L23 11 L23 21 L21 23 L11 23 L9 21 L9 11 Z", "#46d27a"); F("M11 9 L21 9 L16 14 Z", "#9af0b8"); break;
            case "boots": case "shoe":
                if (k == "boots") { F("M9 3 L19 3 L19 17 Q27 18 29 23 L29 27 L7 27 Q8 15 9 3 Z", "#8a5a32"); Rr(6, 25, 24, 4, 1.5f, "#3a2412"); S("M10 8 L18 8 M10 12 L18 12", 1.2f, "#d8b080"); }
                else { F("M3 20 Q5 12 11 12 Q15 16 20 15 Q28 16 30 22 L30 25 L3 25 Z", "#3a8ae0"); Rr(2, 23, 29, 4, 1.5f, "#f2f2f2"); S("M12 14 L14 18 M15 14 L17 17", 1.2f, "#ffffff"); }
                break;
            case "heart": F("M16 29 Q2 19 3 10 Q4 3 10.5 3 Q14.5 3 16 8 Q17.5 3 21.5 3 Q28 3 29 10 Q30 19 16 29 Z", "#d8323a"); F("M9 6 Q6 7 6 11 Q8 8 11 8 Z", "#ff9a9a"); break;
            case "magnet": case "pw_magnet": S("M8 5 L8 16 Q8 25 16 25 Q24 25 24 16 L24 5", 7, "#e0443a"); S("M4 6.5 L12 6.5 M20 6.5 L28 6.5", 5, "#e8edf0"); break;
            case "clover": foreach (var (x, y) in new[] { (11f, 11f), (21f, 11f), (11f, 21f), (21f, 21f) }) E(x, y, 6.2f, 6.2f, "#3fae4a"); E(16, 16, 3, 3, "#2a8a36"); S("M18 20 Q22 26 27 30", 2.2f, "#2a8a36"); break;
            case "hook": S("M16 3 L16 18 Q16 27 9 27 Q4 27 4 21", 3.2f, "#b8c2ca"); F("M1 22 L4 16 L7 22 Z", "#b8c2ca"); E(16, 4, 3, 3, "#8a6a42"); S("M16 1 Q20 -2 24 2", 1.6f, "#b08a52"); break;
            case "chain": O(11, 16, 6.5f, 3, "#a8b2ba"); O(21, 16, 6.5f, 3, "#d0d8de"); break;
            case "hourglass": F("M8 4 L24 4 L16 16 Z", "#cfe6f2"); F("M8 28 L24 28 L16 16 Z", "#cfe6f2"); F("M11 9 L21 9 L16 15 Z", "#e8b85a"); F("M9 27 L23 27 L16 20 Z", "#e8b85a"); Rr(6, 2, 20, 3, 1, "#8a5a32"); Rr(6, 27, 20, 3, 1, "#8a5a32"); break;
            case "saw": F("M3 10 L26 10 L28 20 L3 20 Z", "#d5dde2"); for (int i = 0; i < 8; i++) F($"M{4 + i * 3} 20 L{5.5f + i * 3} 23 L{7 + i * 3} 20 Z", "#aab4ba"); Rr(23, 7, 7, 15, 3, "#b8622a"); E(26.5f, 14.5f, 1.6f, 3.5f, "#5a2a10"); break;
            case "cart": Rr(5, 9, 22, 12, 2, "#b8783a"); S("M5 13 L27 13 M5 17 L27 17", 1, "#7a4a1a"); S("M27 11 L31 6", 2, "#7a4a1a"); E(10, 24, 4, 4, "#3a2a1a"); E(22, 24, 4, 4, "#3a2a1a"); E(10, 24, 1.5f, 1.5f, "#c8a070"); E(22, 24, 1.5f, 1.5f, "#c8a070"); break;
            case "flame": F("M16 2 Q26 12 25 20 Q24 30 16 30 Q7 30 7 20 Q7 14 12 9 Q12 15 15 16 Q13 8 16 2 Z", "#ff6a1a"); F("M16 14 Q22 20 21 24 Q20 28 16 28 Q12 28 12 24 Q12 20 16 14 Z", "#ffd23f"); break;
            case "seeds": S("M16 29 L16 14", 2.4f, "#3f8a2a"); F("M16 16 Q6 16 5 7 Q14 6 16 16 Z", "#5ac83a"); F("M16 13 Q26 13 27 4 Q18 3 16 13 Z", "#7ae04a"); E(16, 29, 8, 2.4f, "#6a4a2a"); break;
            case "compass": E(16, 16, 13, 13, "#c8a060"); E(16, 16, 10.5f, 10.5f, "#f4ecd8"); F("M16 5 L19 16 L13 16 Z", "#e0443a"); F("M16 27 L19 16 L13 16 Z", "#4a5a6a"); E(16, 16, 1.6f, 1.6f, "#3a2a1a"); break;
            case "scroll": Rr(7, 6, 18, 20, 1, "#f0dca8"); E(7, 7, 3, 3, "#c8a868"); E(25, 25, 3, 3, "#c8a868"); S("M11 11 L21 11 M11 15 L21 15 M11 19 L18 19", 1.2f, "#8a6a3a"); break;
            case "log": case "wood": Rr(3, 10, 22, 13, 4, "#7a5232"); S("M6 13 L20 13 M7 19 L22 19", 1, "#4a2e18"); E(25, 16.5f, 5, 6.5f, "#d8a868"); O(25, 16.5f, 3, .8f, "#8a5a32"); O(25, 16.5f, 1.3f, .8f, "#8a5a32"); break;
            case "flyboar": case "flycat": case "flydog": case "flysalamander":
            {   // the animal with wings
                F("M14 15 Q8 1 0 3 Q3 7 1 9 Q5 11 3 14 Q7 16 6 19 Q11 19 15 20 Z", "#ffffff"); F("M18 15 Q24 1 32 3 Q29 7 31 9 Q27 11 29 14 Q25 16 26 19 Q21 19 17 20 Z", "#ffffff");
                S("M3 6 L12 14 M5 12 L12 16 M29 6 L20 14 M27 12 L20 16", .8f, "#a8bcd0");
                var wings = g; g = new Painter(64, 64); Paint(k.Substring(3)); var face = g; g = wings; g.Draw(face, 12, 16, 40, 40); break;
            }
            case "haft": S("M16 7 L16 30", 2.6f, "#9a6a38"); S("M16 24 L16 30", 3.2f, "#5a3a1e"); break;
            case "axehead": F("M11 5 L18 5 Q22 4 26 1 Q31 9 26 17 Q22 14 18 13 L11 13 Z", "#ffffff"); break;
            case "axeedge": S("M26 2 Q30 9 26 16", 1.2f, "#ffffff"); break;
            case "pickhead": F("M1 15 Q8 3 16 3 Q24 3 31 15 Q23 9 16 10 Q9 9 1 15 Z", "#ffffff"); break;
            case "pickedge": S("M2 13.5 Q9 4 16 4 Q23 4 30 13.5", .9f, "#ffffff"); break;
            case "sickle": S("M11 30 L15 19", 3.6f, "#c99255"); F("M13 20 Q4 5 17 2 Q29 2 30 17 Q25 7 17 7 Q10 8 16 19 Z", "#cfd8de"); S("M30 17 Q25 7 17 7 Q10 8 16 19", 1.1f, "#ffffff"); break;
            case "sicklehead": F("M15 11 Q6 0 18 0 Q30 1 30 14 Q25 5 18 5 Q11 5 17 11 Z", "#ffffff"); break;
            case "sickleedge": S("M30 14 Q25 5 18 5 Q11 5 17 11", .9f, "#ffffff"); break;
            case "shovel": S("M7 26 L18 15", 2.8f, "#c99255"); S("M3.5 26.5 L8.5 30", 2.8f, "#8a5a32"); F("M14.5 13.5 L20 19 Q27 17 29.5 3.5 Q16 5 14.5 13.5 Z", "#cfd8de"); S("M18 15.5 L24.5 8.5", 1.4f, "#8f9aa4"); S("M20 19 Q27 17 29.5 3.5", 1, "#ffffff"); break;
            case "shovelhead": F("M10 13 L10 7 Q10.5 1.5 16 0 Q21.5 1.5 22 7 L22 13 L18 13 L18 16 L14 16 L14 13 Z", "#ffffff"); break;
            case "shoveledge": S("M10.4 7 Q11 2 16 .6 Q21 2 21.6 7", 1.1f, "#ffffff"); break;
            case "detector": S("M27 3 L13 21", 2.2f, "#4a5058"); Rr(20, 5, 8, 6, 1.5f, "#e8a02a"); O(10.5f, 24, 6.5f, 2.6f, "#e8a02a"); O(10.5f, 24, 3, 1.3f, "#4ab8ff"); break;
            case "idol": F("M9 4 L23 4 L25 17 L22 20 L22 29 L10 29 L10 20 L7 17 Z", "#e0b040"); E(12.5f, 11, 2.2f, 2.6f, "#c02040"); E(19.5f, 11, 2.2f, 2.6f, "#c02040"); Rr(11, 16, 10, 3, .8f, "#5a3a10"); S("M10 24 L22 24", 1.4f, "#9a7020"); break;
            case "chest": Chest(0, 0, 1); break;
            case "cloudchest": // a treasure chest riding on a cloud
                Rr(0, 0, 32, 32, 7, "#3f8fd8"); E(7, 24, 6.5f, 5, "#dcecf8"); E(25, 24, 6.5f, 5, "#dcecf8"); E(16, 25.5f, 11, 5, "#eef6fc"); Chest(7.5f, 3.5f, .54f); E(9.5f, 21.5f, 5, 3.6f, "#ffffff"); E(22, 21.5f, 5.5f, 3.8f, "#ffffff"); E(15.5f, 22.8f, 6, 3.4f, "#ffffff"); Star(26, 6, 1, 3, 4, "#ffe9a0"); Star(5, 8, .8f, 2.2f, 4, "#ffe9a0"); break;
            case "parrot": F("M12 20 Q9 26 6 31 L10 30 L12 31.5 Q15 26 17 22 Z", "#1f6ad8"); F("M20 3 Q11 2 10 11 Q8 19 13 24 Q21 23 23 13 Q26 4 20 3 Z", "#e0301e"); F("M10.5 11 Q17 10 18 16 Q18 21 13 25 Q8 19 10.5 11 Z", "#ffc928"); F("M10 15 Q15 15 16 19 Q15 23 11.5 26 Q8.5 21 10 15 Z", "#1f6ad8"); E(20.5f, 7.5f, 3.4f, 3.2f, "#f6efe4"); E(20.8f, 7.2f, 1.2f, 1.3f, "#140c08"); F("M23 5 Q29 5.5 28 12.5 Q26 10.5 23 10.5 Z", "#2a2624"); break;
            case "cauldron": S("M9 27 L6 31 M23 27 L26 31", 2.4f, "#3a3f46"); E(16, 21, 12, 9, "#4a5058"); E(16, 14, 12, 4, "#2a2e34"); E(16, 14, 9.5f, 2.8f, "#4aff8a"); O(12, 9, 2.4f, 1.2f, "#8affb0"); O(19, 6, 1.8f, 1, "#8affb0"); O(22, 10, 1.3f, .9f, "#8affb0"); break;
            case "p_might": Bottle("#ff6a4a"); break;
            case "p_swift": Bottle("#4aa8ff"); break;
            case "p_luck": Bottle("#66e055"); break;
            case "p_ward": Bottle("#9ab0c0"); break;
            case "p_bloom": Bottle("#d86a3a"); break;
            case "p_gold": Bottle("#ffd23f"); break;
            case "p_crew": Bottle("#ff3a20"); break;
            case "p_elixir": Bottle("#ffe08a"); Star(24, 8, 1.5f, 6, 4, "#ffffff", 0); break;
            case "thyme": S("M16 30 L16 6 M16 22 L8 14 M16 18 L24 10", 1.6f, "#6a7a4a"); foreach (var (a, b) in new[] { (16f, 6f), (12f, 11f), (20f, 14f), (8f, 14f), (24f, 10f), (12f, 22f), (20f, 24f) }) E(a, b, 2.6f, 2, "#8fbc6a"); O(16, 4, 2, 1.4f, "#c89ad8"); O(25, 8, 2, 1.4f, "#c89ad8"); O(7, 12, 2, 1.4f, "#c89ad8"); break;
            case "chicory": S("M16 30 L16 14", 2, "#5a7a3a"); for (int i = 0; i < 10; i++) E(16 + 7 * Mathf.Cos(i * .628f), 11 + 7 * Mathf.Sin(i * .628f), 5, 1.7f, "#6aa0ff", i * 36); E(16, 11, 3, 3, "#3a4ac0"); break;
            case "coneflower": S("M16 30 L16 16", 2.2f, "#4a7a38"); F("M13 12 Q6 14 4 24 Q10 22 14 15 Z M19 12 Q26 14 28 24 Q22 22 18 15 Z M15 14 L13 26 L19 26 L17 14 Z", "#e0569a"); E(16, 10, 7, 6.5f, "#b8641c"); E(16, 8, 4, 3, "#e8942a"); break;
            case "silkweed": S("M10 30 L16 18", 2.2f, "#7a9a5a"); F("M15 20 Q6 12 14 2 Q24 10 15 20 Z", "#8fae6a"); O(21, 12, 4, 2, "#f4f0ea"); O(25, 7, 3, 1.6f, "#ffffff"); O(24, 17, 3, 1.6f, "#f0d8e0"); break;
            case "wirefiber": S("M16 30 Q4 20 8 6 M16 30 Q14 16 20 3 M16 30 Q28 22 26 8", 1.6f, "#d8c060"); S("M8 6 Q12 2 11 8 M20 3 Q25 3 22 8 M26 8 Q30 10 25 13", 1.2f, "#f0dc80"); F("M12 30 L5 22 L16 27 L27 22 L20 30 Z", "#8a8a4a"); break;
            case "hemp": S("M16 30 L16 18", 2, "#4a7a8a"); foreach (var a in new[] { -90f, -55f, -125f, -15f, -165f, 20f, 160f }) { float r = a * Mathf.Deg2Rad, len = a == -90 ? 8 : a == 20 || a == 160 ? 4 : 6.5f; E(16 + len * Mathf.Cos(r), 18 + len * Mathf.Sin(r), len, 1.7f, "#8fd0ff", a); } break;
            case "fungus": Rr(13, 15, 6, 14, 3, "#e8dcc0"); F("M3 17 Q4 3 16 3 Q28 3 29 17 Q16 21 3 17 Z", "#d86a3a"); O(10, 11, 2.4f, 1.6f, "#fff0d8"); O(19, 8, 2, 1.4f, "#fff0d8"); O(23, 14, 1.8f, 1.2f, "#fff0d8"); break;
            case "bugloss": S("M16 30 L16 8", 2, "#4a6a3a"); for (int i = 0; i < 11; i++) E(16 + (i % 2 == 0 ? -1 : 1) * (1 + i * .45f), 4 + i * 1.9f, 2.6f, 2.2f, i % 3 == 0 ? "#9a6ae0" : "#6a4ae0"); E(16, 3, 2, 2.4f, "#8a5ae8"); break;
            case "firebloom": S("M16 30 Q10 18 7 9 M16 30 L16 6 M16 30 Q22 18 25 9", 1.8f, "#6a8a3a"); E(7, 7, 2.4f, 5, "#ff3a20", -20); E(16, 5, 2.6f, 5, "#ff5a20"); E(25, 7, 2.4f, 5, "#ff3a20", 20); E(16, 4, 1.2f, 2.4f, "#ffd23f"); break;
            case "ginseng": F("M13 12 Q12 20 8 24 Q6 28 3 29 Q10 29 13 24 Q15 26 14 31 Q18 28 18 23 Q22 25 26 30 Q25 22 21 20 Q20 16 19 12 Z", "#d8ac6a"); S("M16 12 L16 6", 1.4f, "#3f8a34"); E(11, 8, 5, 2.4f, "#4fb04a", 20); E(21, 8, 5, 2.4f, "#4fb04a", -20); O(16, 4, 2.4f, 1.6f, "#e02a2a"); break;
            case "rod": S("M4 29 L27 4", 2.4f, "#b8783a"); S("M4 29 L9 23.5", 4.4f, "#5a3a1e"); E(11, 24, 3.4f, 3.4f, "#cfd8de"); E(11, 24, 1.2f, 1.2f, "#5a6a74"); S("M27 4 Q30 14 26 22", 1, "#f4efe2"); E(26, 23, 2.6f, 2.6f, "#f4f0e6"); E(26, 21.6f, 2.6f, 1.6f, "#d8321f"); break;
            case "fish": F("M2 16 Q10 5 21 11 L30 6 L27 16 L30 26 L21 21 Q10 27 2 16 Z", "#4ab8e8"); F("M4 17 Q11 24 20 20 Q12 19 4 17 Z", "#d8f4ff"); F("M11 9 Q15 3 19 10 Z", "#2a7ab0"); E(8, 14, 2, 2, "#ffffff"); E(8, 14, 1, 1, "#101820"); S("M13 11 Q16 16 13 21", 1.2f, "#2a7ab0"); break;
            case "whale": F("M3 18 Q4 8 14 8 Q24 8 28 16 Q29 24 20 26 Q8 28 3 18 Z", "#4a4a56"); F("M6 20 Q14 25 26 21 Q16 28 6 20 Z", "#d4d4de"); F("M18 9 Q17 3 22 1 Q22 6 24 10 Z", "#2e2e38"); E(9, 14, 1.8f, 1.8f, "#ffffff"); E(9, 14, .9f, .9f, "#101820"); S("M12 12 L14 15 L13 18 M18 12 L19 15", 1.2f, "#ff7a2a"); break;
            case "trophy": F("M8 4 L24 4 L23 13 Q22 19 16 20 Q10 19 9 13 Z", "#ffc928"); O(7, 9, 3.5f, 1.8f, "#e0a810"); O(25, 9, 3.5f, 1.8f, "#e0a810"); Rr(14, 19, 4, 6, 1, "#e0a810"); Rr(9, 25, 14, 4, 1, "#8a5a32"); E(13, 8, 2, 3, "#fff3a8"); break;
            case "burst": Star(16, 16, 6, 14, 8, "#ff8a1a", .2f); Star(16, 16, 4, 9, 8, "#ffd23f", .6f); break;
            case "scales": S("M16 4 L16 27 M5 9 L27 9", 2, "#c8a040"); S("M5 9 L2 18 M5 9 L8 18 M27 9 L24 18 M27 9 L30 18", 1, "#8a7030"); F("M1 18 L9 18 Q5 23 1 18 Z", "#e0b850"); F("M23 18 L31 18 Q27 23 23 18 Z", "#e0b850"); Rr(10, 26, 12, 3, 1, "#8a7030"); break;
            case "gift": Rr(4, 12, 24, 17, 2, "#e0443a"); Rr(3, 9, 26, 6, 1.5f, "#f05a4a"); Rr(14, 9, 4, 20, 0, "#ffd23f"); E(12, 7, 4, 2.6f, "#ffd23f", .5f); E(20, 7, 4, 2.6f, "#ffd23f", -.5f); break;
            case "stew": F("M3 14 L29 14 Q28 27 16 27 Q4 27 3 14 Z", "#8a5a32"); E(16, 14, 13, 3, "#c86a2a"); E(12, 13.5f, 2, 1, "#f0c860"); E(19, 14, 2, 1, "#6ab040"); S("M10 10 Q8 7 10 4 M16 10 Q14 7 16 3 M22 10 Q20 7 22 4", 1.4f, "#e8e0d8"); break;
            case "deer": S("M10 10 L7 3 M7 6 L4 4 M10 7 L12 3 M20 10 L23 3 M23 6 L26 4 M20 7 L18 3", 1.6f, "#8a5a32"); E(15, 13, 5, 4.5f, "#b07a42"); E(9, 11, 2.5f, 1.4f, "#b07a42", -.5f); E(21, 11, 2.5f, 1.4f, "#b07a42", .5f); E(15, 16, 2.5f, 2, "#e8d0b0"); E(15, 15, 1.2f, .9f, "#2a1a10"); E(12.5f, 12, 1, 1, "#1a1008"); E(17.5f, 12, 1, 1, "#1a1008"); Rr(10, 19, 10, 9, 4, "#b07a42"); break;
            case "herb": S("M16 30 L16 10", 2, "#3f8a3a"); F("M16 22 Q6 22 4 13 Q13 13 16 22 Z", "#4fb04a"); F("M16 18 Q26 18 28 9 Q19 9 16 18 Z", "#5ec456"); F("M16 12 Q11 9 12 2 Q19 5 16 12 Z", "#7ad86a"); break;
            case "map": F("M3 7 L11 4 L21 7 L29 4 L29 25 L21 28 L11 25 L3 28 Z", "#e8d6a8"); S("M11 4 L11 25 M21 7 L21 28", 1.2f, "#b89a62"); S("M6 21 Q10 14 15 17 Q19 20 23 13", 1.4f, "#8a5a32"); S("M22 9 L26 13 M26 9 L22 13", 1.8f, "#c8261a"); break;
            case "bed": Rr(2, 15, 28, 7, 1.5f, "#c87a3a"); Rr(4, 12, 24, 5, 2, "#e8e0f0"); Rr(4, 10, 8, 5, 2, "#ffffff"); Rr(14, 11, 14, 6, 2, "#5a7ad8"); Rr(2, 8, 3, 18, 1, "#8a5a32"); Rr(27, 13, 3, 13, 1, "#8a5a32"); break;
            case "moon": F("M20 3 Q8 5 8 16 Q8 27 20 29 Q28 28 30 22 Q18 26 15 16 Q14 7 20 3 Z", "#ffe070"); break;
            case "home": F("M3 15 L16 4 L29 15 Z", "#c8442a"); Rr(6, 14, 20, 15, 1, "#f0dcc0"); Rr(13, 19, 6, 10, 1, "#8a5a32"); Rr(20, 17, 4, 4, .5f, "#7ac8f0"); break;
            case "tree": Rr(14, 22, 4, 8, 1, "#7a5232"); F("M16 2 L26 14 L6 14 Z", "#2e7a3a"); F("M16 8 L28 22 L4 22 Z", "#3f9a4a"); break;
            case "coffee": Rr(6, 12, 16, 15, 3, "#ffffff"); O(24, 18, 3.5f, 2, "#ffffff"); E(14, 13, 7, 2, "#6a3a1a"); S("M10 9 Q8 6 10 3 M15 9 Q13 6 15 2 M20 9 Q18 6 20 3", 1.4f, "#e8e0d8"); E(14, 28, 11, 2, "#d8d0c8"); break;
            case "tools": case "pw_tools": S("M6 26 L24 8", 3, "#c99255"); S("M26 26 L8 8", 3, "#c99255"); F("M2 9 Q8 1 16 4 Q9 6 7 12 Z", "#ffd23f"); Rr(20, 3, 10, 8, 1.5f, "#ffd23f"); break;
            case "moneybag": case "pw_double": F("M10 6 L22 6 L19 11 Q29 16 28 24 Q27 30 16 30 Q5 30 4 24 Q3 16 13 11 Z", "#c8a050"); S("M11 9 L21 9", 2, "#8a6a2a"); E(16, 21, 5, 5, "#66e055"); S("M16 17 L16 25", 1.4f, "#2a6a1a"); break;
            case "food_jerky": S("M5 8 Q16 3 27 8", 5.5f, "#7a2e22"); S("M5 16 Q16 11 27 16", 5.5f, "#8f3a2a"); S("M5 24 Q16 19 27 24", 5.5f, "#7a2e22"); S("M7 7 Q16 3 25 7", 1.2f, "#c47a58"); S("M7 15 Q16 11 25 15", 1.2f, "#d08a64"); S("M7 23 Q16 19 25 23", 1.2f, "#c47a58"); E(12, 9, 1.2f, .8f, "#f0d8c0"); E(20, 17, 1.2f, .8f, "#f0d8c0"); break;
            case "food_stew": F("M3 15 L29 15 Q28 29 16 29 Q4 29 3 15 Z", "#8a6a4a"); S("M4 17 Q16 21 28 17", 1.4f, "#6a4e34"); E(16, 15, 13, 4.2f, "#b06a2c"); E(10, 15, 3, 2, "#d49060"); E(20, 14.5f, 3.4f, 2.2f, "#d49060"); E(15, 16, 1.4f, 1, "#6aa04a"); F("M22 5 L26 5 L24 11 Z", "#f4f0e4"); S("M10 11 Q8 8 10 5 M15 10 Q13 7 15 4", 1.4f, "#e8eef2"); break;
            case "food_steak": F("M4 15 Q5 5 17 6 Q29 7 28 17 Q26 27 14 27 Q3 25 4 15 Z", "#c8553a"); S("M4 15 Q5 5 17 6 Q29 7 28 17 Q26 27 14 27 Q3 25 4 15", 2.2f, "#f0c8a0"); S("M9 10 L19 22 M14 8 L24 19 M7 17 L13 25", 1.6f, "#7a2a1a"); E(21, 13, 3.4f, 3.4f, "#f4ead8"); E(21, 13, 1.4f, 1.4f, "#d8c8a8"); break;
            case "food_roast": E(14, 18, 12, 9.5f, "#7a4a2a"); E(12, 14, 7.5f, 3.4f, "#a8683a"); E(18, 21, 6, 3, "#5a3218"); S("M9 18 Q14 15 19 19 M8 23 Q14 21 20 24", 1.2f, "#3a2010"); S("M22 12 L29 6", 3.4f, "#f4ead8"); E(29.5f, 5, 2.4f, 2.4f, "#f4ead8"); E(30.5f, 8.5f, 2.2f, 2.2f, "#f4ead8"); S("M6 29 L10 27 M16 29 L20 27", 1.4f, "#6a5a4a"); break;
            case "food_feast": E(16, 25, 14, 4, "#cfd8de"); E(16, 25, 11, 2.6f, "#aeb8c0"); E(16, 19, 10, 7.5f, "#4fb830"); E(13, 16, 6, 3.4f, "#9bff4a"); E(20, 21, 4, 2.6f, "#2f8a1a"); F("M16 2 L19.5 12 L12.5 12 Z", "#efe6c0"); F("M7 9 L10 15 L5 15 Z", "#efe6c0"); F("M25 9 L27.5 15 L22.5 15 Z", "#efe6c0"); E(11, 21, 1.2f, 1.2f, "#e8ffb0"); E(22, 17, 1, 1, "#e8ffb0"); break;
            case "sword": F("M24 3 L29 3 L29 8 L13 24 L8 19 Z", "#d5dde2"); S("M6 16 L16 26", 3, "#c8a040"); S("M10 22 L4 28", 3.2f, "#7a4a24"); E(3.5f, 28.5f, 2, 2, "#c8a040"); break;
            case "worker": E(16, 21, 9, 9, "#e09a6a"); F("M5 15 Q6 4 16 4 Q26 4 27 15 Z", "#ffc928"); Rr(3, 14, 26, 3, 1.5f, "#e0a810"); E(12.5f, 21, 1.2f, 1.6f, "#3a2a1a"); E(19.5f, 21, 1.2f, 1.6f, "#3a2a1a"); S("M13 25 Q16 27 19 25", 1.2f, "#7a3a1a"); break;
            case "beard": E(16, 14, 9, 9, "#e09a6a"); F("M7 15 Q8 30 16 30 Q24 30 25 15 Q20 20 16 20 Q12 20 7 15 Z", "#8a4a1a"); F("M6 12 Q8 3 16 3 Q24 3 26 12 Z", "#c8442a"); break;
            case "o7": E(11, 9, 4.3f, 4.3f, "#f0d2a8"); S("M11 14 L11 23 M11 23 L8 30 M11 23 L15 30", 2.8f, "#8a8f96"); S("M11 16 L20 12 L17 5", 2.8f, "#8a8f96"); F("M7 8 Q8 4 11 4 Q14 4 15 8 Z", "#3a6ab8"); break;
            case "mop": S("M25 3 L13 21", 3, "#8a5a32"); F("M5 21 Q9 18 15 21 L19 29 Q11 33 4 29 Z", "#3fbf4a"); S("M7 24 L6 31 M10 24 L10 32 M13 24 L14 31 M16 25 L17 30", 1.6f, "#2a8a34"); break;
            case "cap": F("M5 18 Q5 6 16 6 Q27 6 27 18 Z", "#c8442a"); S("M9 10 L23 10 M7 14 L25 14", 1, "#7a1a1a"); F("M2 18 L30 18 Q31 22 22 21 L2 21 Z", "#8a2a1a"); break;
            case "helmet": F("M4 20 Q4 5 16 5 Q28 5 28 20 Z", "#ffc928"); Rr(2, 19, 28, 4, 2, "#e0a810"); E(16, 11, 4, 3.5f, "#fff8d0"); E(16, 11, 2.4f, 2, "#ffffff"); break;
            case "shirt": F("M10 4 L22 4 L30 10 L26 15 L23 13 L23 29 L9 29 L9 13 L6 15 L2 10 Z", "#c8442a"); S("M9 12 L23 12 M9 20 L23 20 M14 4 L14 29 M19 4 L19 29", 1.4f, "#7a1a1a"); break;
            case "vest": F("M10 4 L22 4 L26 9 L26 29 L6 29 L6 9 Z", "#3a6ab8"); Rr(9, 14, 14, 9, 1, "#5a8ad8"); S("M11 4 L11 14 M21 4 L21 14", 2.2f, "#ffc928"); S("M6 24 L26 24", 2, "#ffd23f"); break;
            case "dog": E(8, 12, 4, 8, "#6a3a1a", .3f); E(24, 12, 4, 8, "#6a3a1a", -.3f); E(16, 17, 10, 10, "#c8803a"); E(16, 22, 6, 5, "#e8c090"); E(12, 15, 1.6f, 2, "#2a1a0a"); E(20, 15, 1.6f, 2, "#2a1a0a"); E(16, 20, 2.4f, 1.8f, "#2a1a0a"); break;
            case "cat": F("M6 4 L13 11 L6 16 Z", "#8a8a92"); F("M26 4 L19 11 L26 16 Z", "#8a8a92"); E(16, 18, 11, 10, "#a8a8b0"); E(11.5f, 17, 2.2f, 2.6f, "#9ad850"); E(20.5f, 17, 2.2f, 2.6f, "#9ad850"); E(11.5f, 17, .7f, 2, "#1a1a1a"); E(20.5f, 17, .7f, 2, "#1a1a1a"); F("M14.5 21 L17.5 21 L16 23 Z", "#ff9ab0"); S("M4 21 L11 22 M28 21 L21 22 M4 24 L11 23 M28 24 L21 23", .7f, "#ffffff"); break;
            case "salamander": E(5, 24, 4, 3, "#ff8a2a"); E(27, 24, 4, 3, "#ff8a2a"); E(16, 19, 12, 9, "#ff8a2a"); E(9, 11, 5, 5, "#ff8a2a"); E(23, 11, 5, 5, "#ff8a2a"); E(9, 11, 2.6f, 3, "#1a0f0a"); E(23, 11, 2.6f, 3, "#1a0f0a"); E(9.8f, 10, 1, 1, "#ffffff"); E(23.8f, 10, 1, 1, "#ffffff"); E(16, 23, 7, 3.5f, "#ffe6a0"); E(13, 16, 1.8f, 1.4f, "#ffd21e"); E(19, 14, 1.4f, 1.2f, "#ffd21e"); break;
            case "boar": F("M5 6 L11 11 L6 14 Z", "#5a3a2a"); F("M27 6 L21 11 L26 14 Z", "#5a3a2a"); E(16, 17, 12, 10, "#7a5040"); E(16, 22, 6, 4.5f, "#d89a8a"); E(14, 22, 1.2f, 1.6f, "#5a2a2a"); E(18, 22, 1.2f, 1.6f, "#5a2a2a"); E(11, 15, 1.5f, 1.5f, "#1a0a0a"); E(21, 15, 1.5f, 1.5f, "#1a0a0a"); F("M9 23 L7 18 L10 22 Z", "#ffffff"); F("M23 23 L25 18 L22 22 Z", "#ffffff"); break;
            case "acorn": E(16, 19, 9, 11, "#c8803a"); E(13, 18, 3, 5, "#e0a060"); F("M5 13 Q6 5 16 5 Q26 5 27 13 Z", "#6a4422"); S("M8 9 L24 9", 1, "#8a5a32"); S("M16 5 L18 1", 2, "#6a4422"); break;
            case "urn": F("M10 4 L22 4 L21 8 Q29 13 26 22 Q24 29 16 29 Q8 29 6 22 Q3 13 11 8 Z", "#c87a3a"); S("M7 14 L25 14 M6 20 L26 20", 1.6f, "#ffd23f"); Rr(9, 3, 14, 3, 1, "#8a4a1a"); break;
            case "palette": E(16, 16, 14, 12, "#e8c890"); E(9, 12, 2.6f, 2.6f, "#e0443a"); E(15, 8, 2.6f, 2.6f, "#ffd23f"); E(22, 10, 2.6f, 2.6f, "#3fae4a"); E(10, 20, 2.6f, 2.6f, "#3a8ae0"); E(21, 20, 3, 3, "#a8885a"); break;
            case "people": E(11, 10, 4.5f, 4.5f, "#e09a6a"); E(22, 11, 4, 4, "#c8805a"); F("M2 29 Q3 17 11 17 Q19 17 20 29 Z", "#3a6ab8"); F("M15 29 Q16 18 22 18 Q29 18 30 29 Z", "#c8442a"); break;
            case "anvil": F("M3 9 L27 9 Q29 9 29 12 L22 15 L22 20 L26 26 L6 26 L10 20 L10 15 Q3 14 3 9 Z", "#5a6068"); S("M3 9 L27 9", 1.4f, "#a8b0b8"); E(22, 5, 3, 2, "#ff9a3a"); break;
            case "up": F("M16 3 L28 16 L21 16 L21 29 L11 29 L11 16 L4 16 Z", "#5ac85a"); S("M16 3 L28 16 L21 16", 1, "#a8f0a0"); break;
            case "spring": for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5 - Mathf.PI / 2; E(16 + Mathf.Cos(a) * 7, 16 + Mathf.Sin(a) * 7, 5.5f, 4.5f, "#ffb8d0", a); } E(16, 16, 3.5f, 3.5f, "#ffd23f"); break;
            case "summer": Star(16, 16, 9, 15, 12, "#ffb020"); E(16, 16, 9, 9, "#ffd23f"); break;
            case "autumn": F("M16 2 L19 9 L26 6 L23 14 L30 16 L22 20 L24 27 L16 23 L8 27 L10 20 L2 16 L9 14 L6 6 L13 9 Z", "#e0782a"); S("M16 12 L16 31", 1.6f, "#8a3a1a"); break;
            case "winter": for (int i = 0; i < 3; i++) { float a = i * Mathf.PI / 3; float cx = Mathf.Cos(a) * 13, cy = Mathf.Sin(a) * 13; S($"M{16 - cx} {16 - cy} L{16 + cx} {16 + cy}", 2.2f, "#cfefff"); } O(16, 16, 4, 1.6f, "#cfefff"); break;
            case "stone": F("M4 22 Q3 12 11 8 Q19 4 25 10 Q30 16 27 24 Q16 28 4 22 Z", "#9aa0a6"); F("M9 12 Q15 8 21 10 Q15 12 9 12 Z", "#c8ccd0"); break;
            case "coal": F("M4 22 Q3 12 11 8 Q19 4 25 10 Q30 16 27 24 Q16 28 4 22 Z", "#2a2a2e"); E(13, 13, 2, 1.4f, "#6a6a72"); E(21, 18, 1.6f, 1.2f, "#5a5a62"); break;
            case "iron": F("M3 22 L8 12 L28 12 L29 22 Z", "#8a9097"); F("M8 12 L28 12 L25 16 L6 16 Z", "#c8d0d6"); break;
            case "lock": Rr(7, 14, 18, 15, 2, "#c8a040"); O(16, 13, 5.5f, 2.6f, "#a8b0b8"); E(16, 21, 2, 2, "#5a4010"); break;
            case "plank": for (int i = 0; i < 3; i++) { Rr(3, 6 + i * 8, 26, 6.5f, 1.5f, i == 1 ? "#d9a866" : "#c99255"); S($"M{6 + i * 3} {9 + i * 8} L{26 - i * 2} {9 + i * 8}", .8f, "#8a5a2c"); } break;
            case "crate": Rr(3, 11, 26, 18, 2, "#b8814a"); S("M3 17 L29 17 M3 23 L29 23", 1.2f, "#7a5430"); S("M5 12 L27 28 M27 12 L5 28", 1, "#8f6238"); Rr(3, 11, 26, 18, 2, "#00000000"); F("M16 1 L23 8 L18.5 8 L18.5 11 L13.5 11 L13.5 8 L9 8 Z", "#ffd23f"); break;
            case "bricks": for (int r = 0; r < 3; r++) for (int c = 0; c < 2; c++) Rr(3 + c * 13 + (r % 2) * 6.5f - (r % 2) * 0, 6 + r * 7.5f, 12, 6, 1, r == 1 ? "#a8452a" : "#c0532f"); break;
            case "chisel": S("M7 27 L19 15", 4, "#b8783a"); F("M17 17 L27 4 L29 6 L21 21 Z", "#cfd8de"); F("M4 28 L10 28 L10 30 L4 30 Z", "#8a8a8a"); break;
            case "ring": O(16, 20, 8, 3, "#f2c230"); F("M11 10 L21 10 L24 5 L16 1 L8 5 Z", "#5fd8ff"); F("M8 5 L24 5 L21 10 L11 10 Z", "#b8f0ff"); break;
            case "necklace": case "necklace_emerald": S("M4 4 Q16 30 28 4", 2, "#f2c230"); F("M16 20 L21 25 L16 31 L11 25 Z", "#46d27a"); break;
            case "necklace_diamond": S("M4 4 Q16 30 28 4", 2, "#f2c230"); F("M16 20 L21 25 L16 31 L11 25 Z", "#8fe8ff"); F("M16 20 L18.5 22.5 L16 25 L13.5 22.5 Z", "#ffffff"); break;
            case "ring_diamond": O(16, 20, 8, 3, "#f2c230"); F("M11 10 L21 10 L24 5 L16 1 L8 5 Z", "#5fd8ff"); F("M8 5 L24 5 L21 10 L11 10 Z", "#b8f0ff"); break;
            case "ring_emerald": O(16, 20, 8, 3, "#f2c230"); F("M10 3 L22 3 L24 8 L22 12 L10 12 L8 8 Z", "#3fc46a"); F("M12 5 L20 5 L21 8 L20 10 L12 10 L11 8 Z", "#8ff0b0"); break;
            case "cutter": F("M8 6 L24 6 L30 13 L16 29 L2 13 Z", "#5fd8ff"); S("M2 13 L30 13 M8 6 L12 13 L16 29 M24 6 L20 13 L16 29", 1, "#ffffff"); S("M22 28 L30 20", 3, "#c99255"); break;
            default: E(16, 16, 11, 11, "#ffffff40"); break;
        }
    }
}
