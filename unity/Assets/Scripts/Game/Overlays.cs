using System;
using System.Collections.Generic;
using UnityEngine;
using static UI;

// The full-screen dialogs of index.html that sit above the game: Settings, the class picker and
// the character creator with its turning 3D preview.
public static class Overlay
{
    public static string open; // "settings", "class", "creator"
    public static bool Any { get { return open != null; } }
    static float scroll, contentH;
    static readonly Color cream = Hex("#fff3dc"), mute = Hex("#d8cbb0"), accent = Hex("#eca352"), ink = Hex("#1a1008");

    public static void Draw()
    {
        var e = Event.current;
        if (open == "settings") SettingsPanel(e);
        else if (open == "class") ClassPanel();
        else if (open == "creator") CreatorPanel(e);
        else if (open == "mirror") MirrorPanel(e);
        else if (open == "start") StartPanel(e);
        else if (open == "pause") PausePanel(e);
    }
    // the world stands still behind the start menu, the pause menu and the settings opened from either
    public static bool Frozen { get { return open == "start" || open == "pause" || (open == "settings" && back != null); } }
    static string back; static int openFrame = -1;
    static void Wheel(Event e, float view)
    {
        if (e.type == EventType.ScrollWheel) { scroll = Mathf.Clamp(scroll + e.delta.y * 22, 0, Mathf.Max(0, contentH - view)); e.Use(); }
        scroll = Mathf.Clamp(scroll, 0, Mathf.Max(0, contentH - view));
    }
    static void Show(string what) { open = what; scroll = 0; Cursor.lockState = CursorLockMode.None; Menu.Toggle(false); Menu.CloseStation(); }

    // ---------- shared widgets
    static float Seg(float x, float y, float w, IList<(string label, string icon, bool on, Action act)> items, float size = 13)
    {
        float cx = x, rowH = size * 1.4f + 12 + 2, h = rowH;
        foreach (var it in items)
        {
            float bw = TextW(it.label, size, it.on) + 20 + (it.icon != null ? size + 4 : 0) + 2;
            if (cx + bw > x + w && cx > x) { cx = x; y += rowH + 5; h += rowH + 5; }
            var r = new Rect(cx, y, bw, rowH);
            Box(r, it.on ? accent : Hex("#ffffff0d"), 8); Border(r, it.on ? accent : Hex("#ffffff22"), 1, 8);
            float tx = r.x + 10; if (it.icon != null) { Icon(new Rect(tx, r.y + (rowH - size) / 2, size, size), it.icon); tx += size + 4; }
            Text(new Rect(tx, r.y, bw, rowH), it.label, size, it.on ? ink : cream, it.on, TextAnchor.MiddleLeft);
            if (Click(r)) it.act();
            cx += bw + 5;
        }
        return h;
    }
    static string dragId;
    static float Slider(string id, Rect r, float v)
    {
        var e = Event.current; float tx = r.x + 8, tw = r.width - 16;
        if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { dragId = id; e.Use(); }
        if (dragId == id && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown || e.type == EventType.Used)) v = Mathf.Clamp01((e.mousePosition.x - tx) / tw);
        if (e.rawType == EventType.MouseUp && dragId == id) { dragId = null; changed = id; }
        float cy = r.y + r.height / 2;
        Box(new Rect(tx, cy - 3, tw, 6), Hex("#ffffff30"), 3); Box(new Rect(tx, cy - 3, tw * v, 6), accent, 3);
        Box(new Rect(tx + tw * v - 8, cy - 8, 16, 16), accent, 8); Border(new Rect(tx + tw * v - 8, cy - 8, 16, 16), Hex("#ffffffcc"), 1, 8);
        return v;
    }
    static string changed;
    static bool Button(Rect r, string t, Color bg, Color border, Color fg, bool bold = false, float size = 15, TextAnchor al = TextAnchor.MiddleCenter)
    {
        Box(r, Hover(r) ? Color.Lerp(bg, Color.white, .06f) : bg, 6); Border(r, border, 1, 6);
        Text(new Rect(r.x + 12, r.y, r.width - 24, r.height), t, size, fg, bold, al);
        return Click(r);
    }
    static GUIStyle fieldSt;
    static string Field(Rect r, string v, int max)
    {
        Box(r, Hex("#00000088"), 8); Border(r, Hex("#ffffff30"), 1, 8);
        if (fieldSt == null) { fieldSt = new GUIStyle(St(16, true)) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip }; fieldSt.normal.textColor = fieldSt.focused.textColor = fieldSt.hover.textColor = cream; }
        fieldSt.fontSize = Mathf.RoundToInt(16 * s);
        var m = GUI.matrix; var p = m.MultiplyPoint3x4(new Vector3(r.x + 10, r.y, 0)); GUI.matrix = Matrix4x4.identity;
        GUI.SetNextControlName("cname");
        var nv = GUI.TextField(new Rect(p.x, p.y, (r.width - 20) * s, r.height * s), v ?? "", max, fieldSt); GUI.matrix = m;
        if (string.IsNullOrEmpty(nv) && GUI.GetNameOfFocusedControl() != "cname") Text(new Rect(r.x + 10, r.y, r.width - 20, r.height), "Enter a name", 16, Hex("#fff3dc66"), true, TextAnchor.MiddleLeft);
        return nv;
    }
    // ================= settings
    static string kbWait; static float hardT = -9;
    public static void OpenSettings(string from = null) { back = from; Show("settings"); kbWait = null; }
    static readonly (string k, string n)[] SL = { ("master", "Master volume"), ("music", "Music"), ("amb", "Ambience"), ("fx", "Combat & breaking"), ("ui", "Rewards & interface") };
    static float lastH = 600;
    static void SettingsPanel(Event e)
    {
        if (kbWait != null && e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
        {
            if (e.keyCode != KeyCode.Escape && e.keyCode != KeyCode.Tab) { Settings.Bind(kbWait, e.keyCode); }
            kbWait = null; e.Use(); return;
        }
        if (kbWait == null && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Close(); e.Use(); return; }
        Box(new Rect(0, 0, W, H), back == "start" ? Hex("#0a0705f4") : Hex("#0a0705e8"));
        contentH = lastH + 20; Wheel(e, H);
        float w = Mathf.Min(440, W * .92f), x = (W - w) / 2, y0 = Mathf.Max(10, (H - lastH) / 2) - scroll, y = y0 + 18, inner = w - 36, ix = x + 18;
        { Box(new Rect(x, y0, w, lastH), Hex("#1a140d"), 14); Border(new Rect(x, y0, w, lastH), Hex("#ffffff20"), 1, 14); }
        Text(new Rect(ix, y, inner, 30), "Settings", 22, cream, true, TextAnchor.MiddleLeft, false, true); y += 31 + 10;
        foreach (var (k, n) in SL)
        {
            float v = k == "master" ? Settings.master : k == "music" ? Settings.music : k == "amb" ? Settings.amb : k == "fx" ? Settings.fx : Settings.ui;
            Text(new Rect(ix, y, 110, 24), n, 14, cream, false, TextAnchor.MiddleLeft);
            float nv = Slider(k, new Rect(ix + 118, y, inner - 118 - 48, 24), v);
            Text(new Rect(ix + inner - 40, y, 40, 24), Mathf.RoundToInt(nv * 100) + "%", 14, mute, false, TextAnchor.MiddleRight);
            if (nv != v) { if (k == "master") Settings.master = nv; else if (k == "music") Settings.music = nv; else if (k == "amb") Settings.amb = nv; else if (k == "fx") Settings.fx = nv; else Settings.ui = nv; Settings.Apply(); Settings.Save(); }
            if (changed == k) { changed = null; Snd.Play(k == "fx" ? "chop" : k == "ui" ? "buy" : k == "amb" ? "bird" : "power"); }
            y += 24 + 8;
        }
        Text(new Rect(ix, y, inner, 20), "Season", 15, accent, true); y += 22;
        var segs = new List<(string, string, bool, Action)> { ("Auto", null, Settings.season == "auto", () => { Settings.season = "auto"; Settings.Save(); }) };
        string[] sn = { "Spring", "Summer", "Autumn", "Winter" }, si = { "spring", "summer", "autumn", "winter" };
        for (int i = 0; i < 4; i++) { int ii = i; segs.Add((sn[i], si[i], Settings.season == i.ToString(), () => { Settings.season = ii.ToString(); Settings.Save(); })); }
        y += Seg(ix, y + 8, inner, segs) + 16;
        string sm = "Auto changes the season every 200 seconds, so a full year takes about 13 minutes.";
        float th = TextH(sm, 13, inner); Text(new Rect(ix, y - 8, inner, th), sm, 13, mute, false, TextAnchor.UpperLeft, true); y += th + 2;
        sm = "Small bonus of the current season: Spring +5% walking speed, Summer +5% damage, Autumn +5% coins from sales, Winter +10 max health."; th = TextH(sm, 13, inner); Text(new Rect(ix, y, inner, th), sm, 13, Hex("#a6e08a"), false, TextAnchor.UpperLeft, true); y += th + 2;
        Text(new Rect(ix, y + 10, inner, 20), "Keys", 15, accent, true); y += 32;
        sm = "Click a key box, then press the new key. Esc cancels."; th = TextH(sm, 13, inner); Text(new Rect(ix, y, inner, th), sm, 13, mute, false, TextAnchor.UpperLeft, true); y += th;
        var kb = new List<(string, string, bool, Action)>();
        foreach (var a in Settings.ACTIONS) { var aa = a; kb.Add((Settings.KBN[a] + ": " + (kbWait == a ? "press a key" : Settings.KeyName(a)), null, kbWait == a, () => kbWait = aa)); }
        y += Seg(ix, y + 8, inner, kb) + 16;
        if (Button(new Rect(ix, y + 10, inner, 40), "Reset keys", Hex("#221d17"), Hex("#3d3528"), cream)) { Settings.ResetKeys(); kbWait = null; }
        y += 50;
        {
            if (Button(new Rect(ix, y + 10, inner, 40), Settings.free ? "Test: unlock everything  ON" : "Test: unlock everything  OFF", Settings.free ? Hex("#3a3216") : Hex("#221d17"), Settings.free ? accent : Hex("#3d3528"), Hex("#ffd66b"))) { Settings.SetFree(!Settings.free); Game.I.Sfx(Settings.free ? "power" : "deny"); }
            string fm = "While this is on, every upgrade, craft and hire is free, every district is open, and you can press T to spawn the guardian of the district you stand in (no progress is saved from those fights). Turn it off and your real gold and materials come back and every price is the normal one again.";
            float fh = TextH(fm, 13, inner); Text(new Rect(ix, y + 54, inner, fh), fm, 13, mute, false, TextAnchor.UpperLeft, true); y += 54 + fh - 48;
        }
        y += 50;
        if (Button(new Rect(ix, y + 10, inner, 40), "Edit character" + (Game.S.LooksWait() > 0 ? " (wait " + State.Mmss(Game.S.LooksWait()) + ")" : ""), Hex("#221d17"), Hex("#3d3528"), cream)) { back = null; OpenCreator(false); }
        y += 50;
        if (Button(new Rect(ix, y + 10, inner, 40), "Change class" + (Game.S.ClsWait() > 0 ? " (wait " + State.Mmss(Game.S.ClsWait()) + ")" : ""), Hex("#221d17"), Hex("#3d3528"), cream)) { back = null; OpenClass(true); }
        y += 50;
        {
            float dy = y + 14; string ds = "Erases everything: both realms, workers, relics, cosmetics, prestige points and rebirths. This cannot be undone.";
            float dh = TextH(ds, 13, inner - 20); var dr = new Rect(ix, dy, inner, 10 + 20 + 6 + dh + 6 + 40 + 10);
            Border(dr, Hex("#ff6a5055"), 1, 10);
            Text(new Rect(ix + 10, dy + 10, inner - 20, 20), "Hard reset", 15, accent, true);
            Text(new Rect(ix + 10, dy + 36, inner - 20, dh), ds, 13, mute, false, TextAnchor.UpperLeft, true);
            bool armed = Time.realtimeSinceStartup - hardT < 5;
            if (Button(new Rect(ix + 10, dy + 42 + dh, inner - 20, 40), armed ? "Click again to erase everything" : "Hard reset", Hex("#5a1a12"), Hex("#ff6a50"), cream, false, 15, TextAnchor.MiddleLeft))
            { if (armed) { hardT = -9; back = null; open = null; Game.I.HardReset(); } else hardT = Time.realtimeSinceStartup; }
            y = dr.yMax;
        }
        if (Button(new Rect(ix, y + 12, inner, 40), "Close", accent, accent, ink, true)) Close();
        y += 52 + 18;
        if (e.type == EventType.Repaint) lastH = y - y0;
    }
    static void Close()
    {
        kbWait = null;
        if (back == null) { open = null; return; }
        var b = back; back = null; if (b == "start") OpenStart(); else OpenPause();
    }

    // ================= start menu and pause menu
    static Texture2D menuBg; static bool menuBgTried;
    public static void OpenStart() { back = null; Show("start"); openFrame = Time.frameCount; }
    public static void OpenPause() { back = null; Show("pause"); openFrame = Time.frameCount; Game.S.Save(); }
    // Esc in the pause menu; ignored on the frame the menu opened (the same key press opened it)
    public static void EscPause() { if (open == "pause" && Time.frameCount != openFrame) open = null; }
    static void QuitGame()
    {
        Game.S.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        OpenStart(); HUD.Toast("You can close this tab to exit", 4); // a web page cannot close itself
#else
        Application.Quit();
#endif
    }
    static bool MenuBtn(Rect r, string t, bool primary)
    {
        bool hov = Hover(r);
        Box(new Rect(r.x, r.y + 3, r.width, r.height), Hex("#00000066"), 12);
        Box(r, primary ? (hov ? Hex("#f4b868") : accent) : (hov ? Hex("#3a3022f2") : Hex("#241c12ee")), 12);
        Border(r, primary ? Hex("#ffe2a8") : (hov ? accent : Hex("#ffffff30")), primary ? 2 : 1, 12);
        Text(r, t, 21, primary ? ink : cream, true, TextAnchor.MiddleCenter, false, true);
        return Click(r);
    }
    static void StartPanel(Event e)
    {
        if (!menuBgTried) { menuBgTried = true; menuBg = Resources.Load<Texture2D>("Menu/animals"); }
        if (menuBg != null)
        {   // the picture covers the whole screen, cropped rather than stretched
            if (e.type == EventType.Repaint)
            {
                float a = menuBg.width / (float)menuBg.height, rw = W, rh = W / a; if (rh < H) { rh = H; rw = H * a; }
                GUI.DrawTexture(new Rect((W - rw) / 2, (H - rh) / 2, rw, rh), menuBg, ScaleMode.StretchToFill, false);
            }
            Grad(new Rect(0, 0, W, H), Hex("#00000030"), Hex("#000000a0"));
        }
        else Grad(new Rect(0, 0, W, H), Hex("#2a2010"), Hex("#0b0805"));
        Text(new Rect(0, H * .14f + 3, W, 70), "Timber trail", 62, Hex("#000000aa"), true, TextAnchor.MiddleCenter, false, true);
        Text(new Rect(0, H * .14f, W, 70), "Timber trail", 62, Hex("#fff3dc"), true, TextAnchor.MiddleCenter, false, true);
        Text(new Rect(0, H * .14f + 66, W, 24), "Jack the Lumber", 18, Hex("#ffe19a"), true, TextAnchor.MiddleCenter, false, true, true);
        float bw = Mathf.Min(300, W * .8f), bx = (W - bw) / 2, by = Mathf.Max(H * .42f, 170), bh = 56, gap = 14;
        if (MenuBtn(new Rect(bx, by, bw, bh), "Start", true)) { open = null; Game.I.Sfx("buy"); Game.I.BeginPlay(); }
        if (MenuBtn(new Rect(bx, by + bh + gap, bw, bh), "Settings", false)) OpenSettings("start");
        if (MenuBtn(new Rect(bx, by + (bh + gap) * 2, bw, bh), "Exit", false)) QuitGame();
    }
    static void PausePanel(Event e)
    {
        Box(new Rect(0, 0, W, H), Hex("#00000099")); // Esc is read once per frame in Game.Inputs, so the key never closes and reopens it
        float w = Mathf.Min(340, W * .9f), h = 372, x = (W - w) / 2, y = Mathf.Max(10, (H - h) / 2);
        Panel(new Rect(x, y, w, h), Hex("#1a140d"), Hex("#ffffff28"), 16, 1);
        Text(new Rect(x, y + 18, w, 36), "Paused", 28, cream, true, TextAnchor.MiddleCenter, false, true);
        float bw = w - 48, bx = x + 24, by = y + 74;
        if (MenuBtn(new Rect(bx, by, bw, 54), "Resume", true)) open = null;
        if (MenuBtn(new Rect(bx, by + 68, bw, 54), "Settings", false)) OpenSettings("pause");
        if (MenuBtn(new Rect(bx, by + 136, bw, 54), "Exit game", false)) QuitGame();
        Text(new Rect(x, y + h - 40, w, 20), "Esc to resume", 13, mute, false, TextAnchor.MiddleCenter);
    }

    // ================= class picker
    static bool clsChange;
    public static void OpenClass(bool change)
    {
        int w = Game.S.ClsWait(); if (change && w > 0) { HUD.Toast("You can change your class again in " + State.Mmss(w), 4); return; }
        clsChange = change; Show("class");
    }
    static void ClassPanel()
    {
        var e = Event.current;
        Grad(new Rect(0, 0, W, H), Hex("#2a2010f7"), Hex("#0b0805fb"));
        if (clsChange && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { open = null; e.Use(); return; }
        contentH = lastC + 24; Wheel(e, H);
        float w = Mathf.Min(620, W - 24), x = (W - w) / 2, y0 = Mathf.Max(12, (H - lastC) / 2) - scroll, y = y0;
        Text(new Rect(x, y, w, 36), "Choose your trade", 26, cream, true, TextAnchor.MiddleCenter, false, true); y += 36 + 6;
        string p = "You can visit every realm later. Each realm has its own levels, helpers and skill tree, and your Base ties them together.";
        float ph = TextH(p, 15, w); Text(new Rect(x, y, w, ph), p, 15, Hex("#cfc4ae"), false, TextAnchor.UpperCenter, true); y += ph + 16;
        int cols = Mathf.Max(1, Mathf.FloorToInt((w + 12) / (230 + 12))); float cw = (w - 12 * (cols - 1)) / cols;
        var cards = new[] {
            ("axe", "Lumberjack", "Fell trees in the Forest realm", "Axe damage +15% · wood sells for 10% more", "lumberjack"),
            ("pick", "Miner", "Break rocks in the Mine realm", "Pickaxe damage +15% · ore sells for 10% more", "miner"),
            ("deer", "Skinner", "Hunt beasts in the Great Hunt for pelts, bones and meat", "Hunt damage +15% · craft armor and food from your kills", "skinner"),
            ("herb", "Botanist", "Cut herbs with a sickle in the Herb Wilds", Game.S.herbOpen != 0 ? "Sickle damage +15% · herbs sell for 10% more" : "Locked for now", Game.S.herbOpen != 0 ? "botanist" : null),
            ("map", "Treasure finder", "Find buried treasure on the Lost Isles with a detector and a shovel", "Shovel damage +15% · treasures sell for 10% more", "finder") };
        for (int i = 0; i < cards.Length; i += cols)
        {
            float rowH = 0;
            for (int j = i; j < Mathf.Min(cards.Length, i + cols); j++) rowH = Mathf.Max(rowH, CardH(cards[j].Item5 == null, cw));
            for (int j = i; j < Mathf.Min(cards.Length, i + cols); j++)
            {
                var c = cards[j]; bool soon = c.Item5 == null; var r = new Rect(x + (j - i) * (cw + 12), y, cw, rowH);
                bool hov = !soon && Hover(r); if (hov) r.y -= 2;
                float a = soon ? .5f : 1;
                Grad(r, A(Hex("#ffffff10"), a), A(Hex("#ffffff05"), a), 16); Border(r, hov ? accent : A(Hex("#ffffff22"), a), 1, 16);
                float es = soon ? 28 : 46, cy = r.y + (rowH - CardH(soon, cw)) / 2 + (soon ? 10 : 18);
                Icon(new Rect(r.center.x - es / 2, cy, es, es), c.Item1, a, soon); cy += es + 6;
                float bs = soon ? 16 : 20; Text(new Rect(r.x, cy, cw, bs * 1.4f), c.Item2, bs, A(Hex("#ffe19a"), a), true, TextAnchor.MiddleCenter, false, true); cy += bs * 1.4f + 6;
                float sh = TextH(c.Item3, 13, cw - 28); Text(new Rect(r.x + 14, cy, cw - 28, sh), c.Item3, 13, A(mute, a), false, TextAnchor.UpperCenter, true); cy += sh + 6;
                float ih = TextH(c.Item4, 13, cw - 28); Text(new Rect(r.x + 14, cy, cw - 28, ih), c.Item4, 13, A(Hex(soon ? "#ffd66b" : "#8ee86a"), a), false, TextAnchor.UpperCenter, true);
                if (!soon && Click(r)) { open = null; Game.I.PickClass(c.Item5); }
            }
            y += rowH + 12;
        }
        if (clsChange) { if (Button(new Rect(x, y + 4, w, 40), "Cancel", Hex("#221d17"), Hex("#3d3528"), cream, false, 15, TextAnchor.MiddleLeft)) open = null; y += 48; }
        if (e.type == EventType.Repaint) lastC = y - y0;
    }
    static float lastC = 560;
    static float CardH(bool soon, float cw) { return soon ? 10 + 28 + 6 + 22 + 6 + 18 + 6 + 18 + 10 : 18 + 46 + 6 + 28 + 6 + TextH("Fell trees in the Forest realm", 13, cw - 28) + 6 + TextH("Pickaxe damage +15% · ore sells for 10% more", 13, cw - 28) + 18; }

    // ================= mirror in the base: look at yourself
    public static void OpenMirror() { if (Game.S.ch == null) return; Show("mirror"); Hero.Build(Game.S.ch); }
    static void MirrorPanel(Event e)
    {
        Box(new Rect(0, 0, W, H), Hex("#0a0705f2"));
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { open = null; e.Use(); return; }
        float w = Mathf.Min(420, W * .94f), h = 267 + 220, x = (W - w) / 2, y = Mathf.Max(10, (H - h) / 2), ix = x + 16, inner = w - 32;
        Box(new Rect(x, y, w, h), Hex("#1a140d"), 14); Border(new Rect(x, y, w, h), Hex("#ffffff20"), 1, 14);
        Text(new Rect(ix, y + 14, inner, 30), "Mirror", 22, cream, true, TextAnchor.MiddleLeft, false, true);
        var pr = new Rect(x + (w - 200) / 2, y + 50, 200, 267);
        if (heroBg == null) { var p = new Painter(100, 134); p.RadialRect(50, 53.6f, 0, 90, 0, 0, 100, 134, new[] { 0f, 1f }, new[] { Hex("#4a3a28"), Hex("#1a120a") }); heroBg = p.ToTexture(true, false, false); }
        if (e.type == EventType.Repaint) { GUI.DrawTexture(pr, heroBg, ScaleMode.StretchToFill, true, 0, Color.white, 0, 12); if (Hero.rt != null) GUI.DrawTexture(pr, Hero.rt, ScaleMode.StretchToFill, true, 0, Color.white, 0, 12); Border(pr, Hex("#d8cbb0"), 3, 12); }
        string nm = CS(Game.S.ch, "name") ?? ""; Text(new Rect(ix, y + 50 + 267 + 6, inner, 24), nm, 16, Hex("#ffe19a"), true, TextAnchor.MiddleCenter);
        float by = y + 50 + 267 + 36, bw = (inner - 8) / 2;
        int lw = Game.S.LooksWait();
        if (Button(new Rect(ix, by, bw, 42), lw > 0 ? "Looks (" + State.Mmss(lw) + ")" : "Change looks", Hex("#ffffff10"), Hex("#ffffff22"), cream)) { if (lw > 0) HUD.Toast("You can change your looks again in " + State.Mmss(lw), 4); else OpenCreator(false); }
        if (Button(new Rect(ix + bw + 8, by, bw, 42), "Close", accent, accent, ink, true)) open = null;
    }

    // ================= character creator
    public static readonly string[] HAIRS = { "Bald", "Short", "Long", "Mohawk", "Ponytail" }, HCOL = { "#2a1a10", "#5a3720", "#a56a2b", "#d8b25a", "#b8b8b8", "#a8341a", "#2d4a8a" };
    public static readonly Dictionary<string, string[]> SKINS = new Dictionary<string, string[]> {
        { "human", new[] { "#f1c9a5", "#e0a97c", "#c98d5f", "#9a6340", "#6b4128" } }, { "elf", new[] { "#f4dcc8", "#e8c9a6", "#d6b48c", "#cfd6e8" } },
        { "orc", new[] { "#6f9a4a", "#5a8a3c", "#7ea35a", "#4f6f3a", "#8a9a62" } }, { "dwarf", new[] { "#e9b995", "#d59a6e", "#b87a52", "#f0c8ae" } } };
    public static readonly Dictionary<string, float> RACEH = new Dictionary<string, float> { { "human", 1 }, { "orc", 1.08f }, { "dwarf", .82f }, { "elf", 1.05f } }, RACEW = new Dictionary<string, float> { { "human", 1 }, { "orc", 1.25f }, { "dwarf", 1.2f }, { "elf", .85f } };
    public class Ch { public string name = "", g = "m", race = "human", skin, hc; public int hair = 1; public bool beard; public float h = 50; }
    static Ch cc; static bool cEdit, heroDirty;
    public static void OpenCreator(bool first)
    {
        int wt = Game.S.LooksWait(); if (!first && wt > 0) { HUD.Toast("You can change your looks again in " + State.Mmss(wt), 4); return; }
        cEdit = !first; var c = Game.S.ch;
        cc = c != null ? new Ch { name = CS(c, "name"), g = CS(c, "g") ?? "m", race = CS(c, "race") ?? "human", skin = CS(c, "skin"), hair = (int)CF(c, "hair", 1), hc = CS(c, "hc"), beard = c.TryGetValue("beard", out var b) && b is bool bb && bb, h = CF(c, "h", 50) }
            : new Ch { skin = SKINS["human"][1], hc = HCOL[1] };
        if (!SKINS.ContainsKey(cc.race)) cc.race = "human"; if (cc.skin == null) cc.skin = SKINS[cc.race][0]; if (cc.hc == null) cc.hc = HCOL[1];
        Show("creator"); heroDirty = true;
    }
    public static string CS(Dictionary<string, object> d, string k) { return d.TryGetValue(k, out var v) ? v as string : null; }
    public static float CF(Dictionary<string, object> d, string k, float def) { return d.TryGetValue(k, out var v) && v is double x ? (float)x : def; }
    static Dictionary<string, object> Final()
    {
        string nm = (cc.name ?? "").Trim(); if (nm == "") nm = Rules.NAMES_[UnityEngine.Random.Range(0, Rules.NAMES_.Length)];
        return new Dictionary<string, object> { { "name", nm }, { "g", cc.g }, { "race", cc.race }, { "skin", cc.skin }, { "hair", (double)cc.hair }, { "hc", cc.hc }, { "beard", cc.beard }, { "h", (double)cc.h }, { "hh", (double)(RACEH[cc.race] * (.92f + cc.h / 100 * .16f)) } };
    }
    static Texture2D heroBg;
    static void CreatorPanel(Event e)
    {
        Box(new Rect(0, 0, W, H), Hex("#0a0705f2"));
        contentH = lastK + 20; Wheel(e, H);
        float w = Mathf.Min(640, W * .94f), x = (W - w) / 2, y0 = Mathf.Max(10, (H - lastK) / 2) - scroll, inner = w - 32, ix = x + 16, y = y0 + 16;
        Box(new Rect(x, y0, w, lastK), Hex("#1a140d"), 14); Border(new Rect(x, y0, w, lastK), Hex("#ffffff20"), 1, 14);
        Text(new Rect(ix, y, inner, 30), "Create your character", 22, cream, true, TextAnchor.MiddleLeft, false, true); y += 31 + 10;
        bool wide = inner >= 200 + 16 + 230; float px = wide ? ix : ix + (inner - 200) / 2, fx = wide ? ix + 216 : ix, fw = wide ? inner - 216 : inner, fy = wide ? y : y + 267 + 16;
        // preview
        var pr = new Rect(px, y, 200, 267);
        if (heroBg == null) { var p = new Painter(100, 134); p.RadialRect(50, 53.6f, 0, 90, 0, 0, 100, 134, new[] { 0f, 1f }, new[] { Hex("#4a3a28"), Hex("#1a120a") }); heroBg = p.ToTexture(true, false, false); }
        if (e.type == EventType.Repaint) { GUI.DrawTexture(pr, heroBg, ScaleMode.StretchToFill, true, 0, Color.white, 0, 12); if (Hero.rt != null) GUI.DrawTexture(pr, Hero.rt, ScaleMode.StretchToFill, true, 0, Color.white, 0, 12); }
        // fields
        float cy = fy;
        Text(new Rect(fx, cy, fw, 16), Spaced("Name"), 12, mute, false); cy += 18;
        cc.name = Field(new Rect(fx, cy, fw, 38), cc.name, 16); cy += 38 + 9;
        cy = Fld(fx, cy, fw, "Body", new List<(string, string, bool, Action)> { ("Male", null, cc.g == "m", () => { cc.g = "m"; heroDirty = true; }), ("Female", null, cc.g == "f", () => { cc.g = "f"; if (cc.hair < 2) cc.hair = 2; heroDirty = true; }) });
        var races = new List<(string, string, bool, Action)>(); foreach (var kv in Data.RACES) { var k = kv.Key; races.Add((kv.Value.n, null, cc.race == k, () => { cc.race = k; cc.skin = SKINS[k][0]; heroDirty = true; })); }
        cy = Fld(fx, cy, fw, "Race", races, 9 - 9);
        { string d = Data.RACES[cc.race].n + ": " + Data.RACES[cc.race].d; float dh = TextH(d, 12, fw); Text(new Rect(fx, cy - 5, fw, dh), d, 12, mute, false, TextAnchor.UpperLeft, true); cy += dh + 4; }
        cy = Swatches(fx, cy, fw, "Skin", SKINS[cc.race], cc.skin, v => { cc.skin = v; heroDirty = true; });
        var hs = new List<(string, string, bool, Action)>(); for (int i = 0; i < HAIRS.Length; i++) { int ii = i; hs.Add((HAIRS[i], null, cc.hair == i, () => { cc.hair = ii; heroDirty = true; })); }
        cy = Fld(fx, cy, fw, "Hair", hs);
        cy = Swatches(fx, cy, fw, "Hair colour", HCOL, cc.hc, v => { cc.hc = v; heroDirty = true; });
        Text(new Rect(fx, cy, fw, 16), Spaced("Height"), 12, mute, false); cy += 18;
        float nh = Slider("chh", new Rect(fx - 8, cy, fw + 16, 24), cc.h / 100f) * 100; if (Mathf.Abs(nh - cc.h) > .01f) { cc.h = Mathf.Round(nh); heroDirty = true; } cy += 24 + 9;
        if (cc.g != "f")
        {
            var cr = new Rect(fx, cy, fw, 22); var bx = new Rect(fx, cy + 3, 16, 16); Box(bx, cc.beard ? accent : Hex("#00000088"), 3); Border(bx, Hex("#ffffff55"), 1, 3);
            if (cc.beard) Text(bx, "✓", 13, ink, true, TextAnchor.MiddleCenter);
            Text(new Rect(fx + 24, cy, fw - 24, 22), "Beard", 14, cream, false, TextAnchor.MiddleLeft);
            if (Click(cr)) { cc.beard = !cc.beard; heroDirty = true; }
            cy += 22 + 9;
        }
        y = Mathf.Max(wide ? y + 267 : fy - 16, cy) + 12;
        float bw = (inner - 8) / 2;
        if (Button(new Rect(ix, y, bw, 42), "Randomize", Hex("#ffffff10"), Hex("#ffffff22"), cream)) Randomize();
        if (Button(new Rect(ix + bw + 8, y, bw, 42), Game.S.ch != null ? "Save" : "Begin", accent, accent, ink, true))
        {
            if (Game.S.ch != null) Game.S.chT = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); Game.S.ch = Final(); open = null; Game.I.ApplyHero(); Game.S.Save();
            if (string.IsNullOrEmpty(Game.S.cls)) OpenClass(false); else HUD.Toast("Welcome, " + CS(Game.S.ch, "name") + "!", 3);
        }
        y += 42 + 16;
        if (e.type == EventType.Repaint) lastK = y - y0;
        if (heroDirty && e.type == EventType.Repaint) { heroDirty = false; Hero.Build(Final()); }
    }
    static float lastK = 560;
    static string Spaced(string t) { var sb = new System.Text.StringBuilder(); foreach (var ch in t.ToUpperInvariant()) { sb.Append(ch); sb.Append('\u200A'); } return sb.ToString(); }
    static float Fld(float x, float y, float w, string label, List<(string, string, bool, Action)> items, float after = 9)
    {
        Text(new Rect(x, y, w, 16), Spaced(label), 12, mute, false); y += 18;
        y += Seg(x, y, w, items) + 4 + after; return y;
    }
    static float Swatches(float x, float y, float w, string label, string[] cols, string cur, Action<string> set)
    {
        Text(new Rect(x, y, w, 16), Spaced(label), 12, mute, false); y += 18;
        float cx = x;
        foreach (var c in cols)
        {
            if (cx + 30 > x + w) { cx = x; y += 37; }
            var r = new Rect(cx, y, 30, 30); bool on = c == cur;
            if (on) Box(new Rect(r.x - 2, r.y - 2, 34, 34), accent, 17);
            Box(r, on ? Color.white : Hex("#ffffff33"), 15); Box(new Rect(r.x + 2, r.y + 2, 26, 26), Hex(c), 13);
            if (Click(r)) set(c);
            cx += 37;
        }
        return y + 30 + 4 + 9;
    }
    static void Randomize()
    {
        var rs = new List<string>(Data.RACES.Keys); string r = rs[UnityEngine.Random.Range(0, rs.Count)];
        T Pk<T>(T[] a) { return a[UnityEngine.Random.Range(0, a.Length)]; }
        cc.g = Pk(new[] { "m", "f" }); cc.race = r; cc.skin = Pk(SKINS[r]); cc.hair = Pk(new[] { 1, 2, 3, 4, 0 }); cc.hc = Pk(HCOL); cc.h = UnityEngine.Random.Range(0, 100);
        cc.beard = cc.g == "m" && UnityEngine.Random.value < .4f; cc.name = Rules.NAMES_[UnityEngine.Random.Range(0, Rules.NAMES_.Length)]; heroDirty = true;
    }
}

// The creator's turning character, built like buildHero() and drawn by its own camera into a texture.
public static class Hero
{
    public const int LAYER = 30;
    public static RenderTexture rt; static Camera cam; static Transform root, g; static float ry = .5f;
    static int HexI(string h) { var c = Painter.Hex(h); return (Mathf.RoundToInt(c.r * 255) << 16) | (Mathf.RoundToInt(c.g * 255) << 8) | Mathf.RoundToInt(c.b * 255); }
    static void Setup()
    {
        if (cam != null) return;
        var rg = new GameObject("Hero"); rg.transform.position = new Vector3(0, -500, 0); rg.transform.localScale = new Vector3(1, 1, -1); root = rg.transform;
        rt = new RenderTexture(480, 640, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        var cg = new GameObject("Hero camera"); cam = cg.AddComponent<Camera>(); cam.fieldOfView = 28; cam.nearClipPlane = .1f; cam.farClipPlane = 50; cam.cullingMask = 1 << LAYER;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.targetTexture = rt; cam.aspect = .75f; cam.allowHDR = false;
        cg.transform.position = new Vector3(0, 1.05f - 500, -5.2f); cg.transform.LookAt(new Vector3(0, .92f - 500, 0));
        var dl = new GameObject("Hero light").AddComponent<Light>(); dl.type = LightType.Directional; dl.color = Painter.Hex(0xfff0d8); dl.intensity = 2.2f * .6f; dl.cullingMask = 1 << LAYER; dl.shadows = LightShadows.None;
        dl.transform.rotation = Quaternion.LookRotation(-new Vector3(2, 3, -4).normalized);
        var fl = new GameObject("Hero fill").AddComponent<Light>(); fl.type = LightType.Directional; fl.color = Painter.Hex(0xffeedd); fl.intensity = .55f; fl.cullingMask = 1 << LAYER; fl.shadows = LightShadows.None;
        fl.transform.rotation = Quaternion.LookRotation(Vector3.down + Vector3.forward * .3f);
    }
    public static void Tick(bool on)
    {
        if (cam == null) { if (!on) return; Setup(); }
        cam.enabled = on; if (!on || g == null) return;
        ry += .012f * 60 * Time.unscaledDeltaTime; g.localRotation = R.EulerXYZ(0, ry, 0);
    }
    public static void Build(Dictionary<string, object> ch)
    {
        Setup(); if (g != null) UnityEngine.Object.Destroy(g.gameObject);
        var rig = Make(ch, root); g = rig.root; g.localRotation = R.EulerXYZ(0, ry, 0);
        g.Sc1(Overlay.CF(ch, "hh", 1));
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LAYER;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rig.armR.localRotation = R.EulerXYZ(-.25f, 0, -.1f); rig.armL.localRotation = R.EulerXYZ(0, 0, .08f); rig.tools[0].Vis(true);
    }

    // the character's parts that the third person view animates
    public class Rig { public Transform root, legL, legR, armL, armR, head; public Transform[] tools = new Transform[4]; }
    // The hero: a plaid shirt, suspenders, denim and boots on rounded limbs like the village people, shaped by the creator
    // (race, body, skin, hair, beard). It faces +z. parent null puts it in the world.
    public static Rig Make(Dictionary<string, object> ch, Transform parent, Material metal = null)
    {
        var W = World.I; var rig = new Rig();
        string skinS = Overlay.CS(ch, "skin") ?? "#e0a97c", hcS = Overlay.CS(ch, "hc") ?? "#5a3720", race = Overlay.CS(ch, "race") ?? "human", gen = Overlay.CS(ch, "g") ?? "m";
        if (!Overlay.RACEW.ContainsKey(race)) race = "human";
        int hair = (int)Overlay.CF(ch, "hair", 1); bool beard = ch.TryGetValue("beard", out var bv) && bv is bool bb && bb;
        var sk = M.Std(HexI(skinS), rough: .6f); var hm = M.Std(HexI(hcS), rough: .8f);
        var dark = M.Std(0x1a1008, rough: .5f); var white = M.Std(0xf4efe2, rough: .35f); var lip = M.Std(0x8a4a3c, rough: .6f); var wood = M.Std(0x8a5a2c, rough: .7f);
        bool fem = gen == "f"; float bw = Overlay.RACEW[race] * (fem ? .9f : 1);
        if (metal == null) metal = M.Std(0xaab2b8, metal: .8f, rough: .3f);
        var g = Sc.Group(0, 0, 0, parent); rig.root = g;
        // legs: denim, a boot shaft, the boot and a dark sole
        foreach (var s in new[] { -1, 1 })
        {
            var leg = Sc.Group(s * .12f * bw, .92f, 0, g);
            Sc.Cyl(.105f, .08f, .78f, W.denim, 0, -.39f, 0, leg); Sc.Cyl(.092f, .092f, .16f, W.leather, 0, -.72f, 0, leg);
            Sc.Box(.17f, .12f, .31f, W.leather, 0, -.84f, .06f, leg); Sc.Box(.172f, .03f, .32f, dark, 0, -.905f, .06f, leg);
            if (s < 0) rig.legL = leg; else rig.legR = leg;
        }
        // torso: a shirt with a belt, a brass buckle and suspenders
        var prof = new[] { new Vector2(.001f, 0), new Vector2(.19f, .01f), new Vector2(.18f, .16f), new Vector2(.23f, .42f), new Vector2(.25f, .54f), new Vector2(.17f, .63f), new Vector2(.07f, .67f) };
        var torso = Sc.Mesh(Geo.Lathe(prof, 24), W.plaidRed, g); torso.At(0, .89f, 0); torso.Sc3(bw * (fem ? .95f : 1), 1, .68f);
        Sc.Cyl(.195f, .195f, .07f, W.leather, 0, .93f, 0, g, 24).Sc3(bw * (fem ? .95f : 1), 1, .7f); Sc.Box(.07f, .06f, .02f, W.gold, 0, .93f, .14f, g);
        foreach (var s in new[] { -1, 1 }) Sc.Box(.04f, .5f, .02f, W.leather, s * .1f * bw, 1.2f, .165f, g).Rot(-.12f, 0, s * .05f);
        // arms: sleeves rolled to the elbow, bare forearms and hands
        foreach (var s in new[] { -1, 1 })
        {
            var arm = Sc.Group(s * (.27f * bw + .02f), 1.43f, 0, g);
            Sc.Ball(.1f, W.plaidRed, 0, 0, 0, arm); Sc.Cyl(.088f, .07f, .34f, W.plaidRed, 0, -.17f, 0, arm); Sc.Cyl(.076f, .076f, .05f, W.linen, 0, -.34f, 0, arm, 16);
            Sc.Cyl(.062f, .048f, .3f, sk, 0, -.5f, 0, arm); Sc.Ball(.058f, sk, 0, -.67f, 0, arm, .95f, 1.2f, .85f);
            if (s < 0) rig.armL = arm; else rig.armR = arm;
        }
        // the tools, held in the right hand (one shows at a time)
        {
            var hold = Sc.Group(0, -.67f, 0, rig.armR);
            Transform T(int i) { var t = Sc.Group(0, 0, 0, hold); rig.tools[i] = t; Sc.Cyl(.02f, .026f, .8f, wood, 0, 0, .3f, t, 8).Rot(Mathf.PI / 2, 0, 0); return t; }
            var ta = T(0); Sc.Box(.04f, .2f, .14f, metal, 0, -.07f, .66f, ta);
            var tp = T(1); Sc.Box(.05f, .1f, .07f, metal, 0, 0, .66f, tp);
            foreach (var s in new[] { -1, 1 }) Sc.Mesh(Geo.Cone(.035f, .24f, 8), metal, tp).At(0, s * .15f, .64f).Rot(s > 0 ? -.3f : Mathf.PI + .3f, 0, 0);
            var ts = T(2); var a = Sc.Mesh(Geo.Torus(.15f, .016f, 6, 18, 3.9f), metal, ts); a.At(0, -.13f, .7f); a.Rot(0, Mathf.PI / 2, -.5f);
            tp.Vis(false); ts.Vis(false);
            var td = T(3); Sc.Mesh(Geo.Extrude(Hands.ShovelShape(), .02f, .005f, .005f, 2).Translate(0, 0, -.01f).RotateX(Mathf.PI / 2), metal, td).At(0, 0, .66f); td.Vis(false);
        }
        // head: face, ears for the race, nose, eyes, brows and mouth
        Sc.Cyl(.07f, .08f, .12f, sk, 0, 1.6f, 0, g);
        var head = Sc.Group(0, 1.76f, 0, g); rig.head = head;
        Sc.Ball(.15f, sk, 0, 0, 0, head, .96f, 1.08f, 1); Sc.Ball(.03f, sk, 0, -.012f, .15f, head, .9f, 1.1f, 1.2f);
        foreach (var s in new[] { -1, 1 })
        {
            Sc.Ball(.026f, white, s * .056f, .025f, .132f, head, 1, 1, .5f); Sc.Ball(.015f, dark, s * .056f, .025f, .142f, head);
            Sc.Box(.06f, .016f, .02f, hm, s * .056f, .065f, .138f, head).Rot(0, 0, -s * .12f);
            if (race == "elf") Sc.Mesh(Geo.Cone(.04f, .22f, 8), sk, head).At(s * .15f, .05f, 0).Rot(0, 0, -s * 1.25f);
            else if (race == "orc") { Sc.Mesh(Geo.Cone(.045f, .13f, 8), sk, head).At(s * .15f, .04f, 0).Rot(0, 0, -s * 1.1f); Sc.Mesh(Geo.Cone(.02f, .07f, 6), white, head).At(s * .06f, -.085f, .13f); }
            else Sc.Ball(.045f, sk, s * .14f, 0, 0, head, .5f, 1, .8f);
        }
        Sc.Box(.06f, .012f, .01f, lip, 0, -.07f, .138f, head);
        if (hair > 0)
        {
            Sc.Ball(.162f, hm, 0, .03f, -.035f, head, 1, .92f, 1);
            if (hair == 2) Sc.Ball(.15f, hm, 0, -.2f, -.075f, head, 1, 1.9f, .75f);
            if (hair == 3) Sc.Box(.05f, .15f, .3f, hm, 0, .18f, -.03f, head);
            if (hair == 4) { Sc.Cyl(.045f, .025f, .32f, hm, 0, -.08f, -.2f, head).Rot(.55f, 0, 0); Sc.Ball(.04f, dark, 0, .04f, -.17f, head); }
        }
        if (gen == "m" && (beard || race == "dwarf"))
        {
            Sc.Ball(.13f, hm, 0, -.1f, .05f, head, 1.05f, 1.15f, .85f); Sc.Ball(.05f, hm, 0, -.045f, .14f, head, 1.8f, .5f, .7f);
            if (race == "dwarf") Sc.Box(.2f, .26f, .1f, hm, 0, -.26f, .1f, head);
        }
        return rig;
    }
}
