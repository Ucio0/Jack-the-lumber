using System.Collections.Generic;
using UnityEngine;

// The settings of index.html (SET): volumes per bus, season, walking sound and key bindings.
// Saved apart from the game in PlayerPrefs "timber-trail-v1-set"; the mute switch in "timber-trail-v1-mute".
public static class Settings
{
    const string KEY = "timber-trail-v1-set", MUTE = "timber-trail-v1-mute";
    public static float master = .2f, music = .5f, amb = .7f, fx = .9f, ui = .8f;
    public static string season = "auto"; public static int steps = 1;
    public static readonly string[] ACTIONS = { "fwd", "back", "left", "right", "axe", "pick", "throw", "hook", "inspect", "sickle", "shovel" };
    public static readonly Dictionary<string, string> KBN = new Dictionary<string, string> { { "fwd", "Forward" }, { "back", "Back" }, { "left", "Left" }, { "right", "Right" }, { "axe", "Axe" }, { "pick", "Pickaxe" }, { "throw", "Throw" }, { "hook", "Hook" }, { "inspect", "Inspect" }, { "sickle", "Sickle" }, { "shovel", "Shovel" } };
    public static readonly Dictionary<string, KeyCode> KB0 = new Dictionary<string, KeyCode> { { "fwd", KeyCode.W }, { "back", KeyCode.S }, { "left", KeyCode.A }, { "right", KeyCode.D }, { "axe", KeyCode.Alpha1 }, { "pick", KeyCode.Alpha2 }, { "throw", KeyCode.F }, { "sickle", KeyCode.Alpha3 }, { "shovel", KeyCode.Alpha4 }, { "hook", KeyCode.Q }, { "inspect", KeyCode.G } };
    public static readonly Dictionary<string, KeyCode> KB = new Dictionary<string, KeyCode>(KB0);
    static bool loaded;
    // Test switch, not saved: while on, every cost can be paid (gold, planks, bricks, stone, herbs, anything). The real balances are
    // put aside when it goes on, never saved while it is on, and come back when it goes off, so every price is the normal one again.
    public static bool free;
    class Bal
    {
        public long coins; public int acorns, pl, br; public Dictionary<string, int> mat, cut;
        public static Bal Of(State S) { return new Bal { coins = S.coins, acorns = S.acorns, pl = S.pl, br = S.br, mat = new Dictionary<string, int>(S.mat), cut = new Dictionary<string, int>(S.cut) }; }
        public void To(State S)
        {
            S.coins = coins; S.acorns = acorns; S.pl = pl; S.br = br;
            S.mat.Clear(); foreach (var kv in mat) S.mat[kv.Key] = kv.Value;
            foreach (var k in new List<string>(S.cut.Keys)) S.cut[k] = cut.TryGetValue(k, out var c) ? c : 0;
        }
    }
    static Bal real;
    public static void SetFree(bool on)
    {
        var S = Game.S; if (on == free || S == null) return;
        if (on) { real = Bal.Of(S); free = true; TopUp(S); }
        else { free = false; if (real != null) real.To(S); real = null; S.Save(); if (Rules.testLp.Count > 0) { Rules.testLp.Clear(); Game.I.ReLoop(); } }
    }
    // called every frame while the switch is on
    public static void TopUp(State S)
    {
        if (!free) return;
        S.coins = 1000000000000000L; S.acorns = 999999; S.pl = 999999; S.br = 999999;
        foreach (var k in Data.ITEMS.Keys) S.mat[k] = 999999;
        foreach (var k in new List<string>(S.cut.Keys)) S.cut[k] = 9999;
    }
    public static void Gift(long c) { if (real != null) real.coins += c; } // a reward earned while the switch is on goes to the real balance
    // run a save with the real balances in place
    public static void Real(State S, System.Action act)
    {
        if (!free || real == null) { act(); return; }
        var now = Bal.Of(S); real.To(S);
        try { act(); } finally { now.To(S); }
    }

    public static void Load()
    {
        if (loaded) return; loaded = true;
        try
        {
            if (Json.Read(PlayerPrefs.GetString(KEY, "{}")) is Dictionary<string, object> d)
            {
                float F(string k, float def) { return d.TryGetValue(k, out var v) && v is double x ? Mathf.Clamp01((float)x) : def; }
                master = F("master", master); music = F("music", music); amb = F("amb", amb); fx = F("fx", fx); ui = F("ui", ui);
                if (d.TryGetValue("season", out var s)) season = s is double sd ? ((int)sd).ToString() : s as string ?? "auto";
                if (d.TryGetValue("steps", out var st) && st is double sv) steps = (int)sv;
                if (d.TryGetValue("keys", out var ks) && ks is Dictionary<string, object> kd)
                    foreach (var kv in kd) if (KB.ContainsKey(kv.Key) && kv.Value is string name && System.Enum.TryParse(name, out KeyCode kc)) KB[kv.Key] = kc;
                // old saves had throw on G and inspect on F: move them to the new keys
                if (KB["throw"] == KeyCode.G && KB["inspect"] == KeyCode.F) { KB["throw"] = KeyCode.F; KB["inspect"] = KeyCode.G; }
                // old saves had hook on 3 (and no sickle key, or sickle on 4): move them too, unless Q is already taken
                if (KB["hook"] == KeyCode.Alpha3 && !new List<KeyCode>(KB.Values).Contains(KeyCode.Q)) { KB["hook"] = KeyCode.Q; if (KB["sickle"] == KeyCode.Alpha4) KB["sickle"] = KeyCode.Alpha3; }
                // saves from before the shovel: 4 may already do something else
                foreach (var a in ACTIONS) if (a != "shovel" && KB[a] == KB["shovel"]) { KB["shovel"] = KeyCode.Alpha5; break; }
            }
        }
        catch { }
        Synth.muted = PlayerPrefs.GetInt(MUTE, 0) == 1;
        Apply();
    }
    public static void Save()
    {
        var keys = new Dictionary<string, object>(); foreach (var kv in KB) keys[kv.Key] = kv.Value.ToString();
        PlayerPrefs.SetString(KEY, Json.Write(new Dictionary<string, object> { { "master", master }, { "music", music }, { "amb", amb }, { "fx", fx }, { "ui", ui }, { "season", season }, { "steps", steps }, { "keys", keys } }));
        PlayerPrefs.Save();
    }
    public static void Apply() { Synth.master = master; Synth.bus[Synth.MUSIC] = music; Synth.bus[Synth.AMB] = amb; Synth.bus[Synth.FX] = fx; Synth.bus[Synth.UI] = ui; }
    public static void ToggleMute() { Synth.muted = !Synth.muted; PlayerPrefs.SetInt(MUTE, Synth.muted ? 1 : 0); PlayerPrefs.Save(); }

    public static KeyCode Key(string action) { return KB.TryGetValue(action, out var k) ? k : KeyCode.None; }
    public static bool Down(string action) { return Input.GetKeyDown(Key(action)); }
    public static bool Held(string action) { return Input.GetKey(Key(action)); }
    public static void Bind(string action, KeyCode k)
    {
        foreach (var a in ACTIONS) if (a != action && KB[a] == k) KB[a] = KB[action];
        KB[action] = k; Save();
    }
    public static void ResetKeys() { foreach (var kv in KB0) KB[kv.Key] = kv.Value; Save(); }
    public static string KeyName(KeyCode k)
    {
        string s = k.ToString();
        if (s.StartsWith("Alpha")) return s.Substring(5);
        if (s.StartsWith("Keypad")) return "Num " + s.Substring(6);
        switch (k)
        {
            case KeyCode.UpArrow: return "↑"; case KeyCode.DownArrow: return "↓"; case KeyCode.LeftArrow: return "←"; case KeyCode.RightArrow: return "→";
            case KeyCode.LeftShift: return "Shift L"; case KeyCode.RightShift: return "Shift R"; case KeyCode.LeftControl: return "Ctrl L"; case KeyCode.RightControl: return "Ctrl R";
            case KeyCode.LeftAlt: return "Alt L"; case KeyCode.RightAlt: return "Alt R";
        }
        return s;
    }
    public static string KeyName(string action) { return KeyName(Key(action)); }
}
