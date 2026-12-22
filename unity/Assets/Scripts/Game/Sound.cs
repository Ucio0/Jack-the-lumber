using UnityEngine;
using static R;

// The synthesized sounds and the generative music of index.html (sfx, bossMusic, musicTick).
public static class Snd
{
    static int bus = Synth.UI;
    static void T(float f, float dur, float vol, string type = "sine", float to = 0, float delay = 0) { if (Synth.I != null) Synth.I.Tone(f, dur, vol, Synth.Wave(type), to, delay, bus); }
    static void H(float f, float dur, float vol, string type = "lowpass", float delay = 0, float q = 1) { if (Synth.I != null) Synth.I.Hiss(f, dur, vol, type, delay, q, bus); }
    static void P(float f, float dur, float vol, float delay = 0) { if (Synth.I != null) Synth.I.Pad(f, dur, vol, delay); }

    // the recorded version of a sound; true means it replaces the synthesized one
    static bool Rec(string n, float v)
    {
        float k = rnd(.92f, 1.08f), n1 = Mathf.Clamp01(v);
        switch (n)
        {
            case "chop": Clips.Var("chop", .9f, k); Clips.One("chopleaf", .22f, k); return true;
            case "pick": Clips.Var("pick", .9f, k); Clips.One("clang", .18f, rnd(1.2f, 1.5f)); return true;
            case "snip": return Clips.Var("snip", .8f, k);
            case "creak": return Clips.Var("creak", .7f * n1, rnd(.9f, 1.1f));
            case "crash": Clips.Var("crash", n1, rnd(.85f, 1.05f)); Clips.One("rumble", .45f * n1, rnd(.9f, 1.1f)); return true;
            case "shatter": Clips.Var("shatter", n1, k); Clips.Var("crash", .6f * n1, rnd(1f, 1.2f)); return true;
            case "hookThrow": return Clips.Var("whoosh", .7f, rnd(1f, 1.25f));
            case "hookHit": return Clips.One("clang", .7f, rnd(.9f, 1.1f));
            case "reel": return Clips.One("reel", .3f, rnd(.9f, 1.3f));
            case "collect": return Clips.One("coin", .55f, .95f + Mathf.Min(v, 14) * .03f, "ui");
            case "sell": Clips.One("coins_1", .9f, 1, "ui"); return false;
            case "buy": Clips.One("coins_2", .9f, 1, "ui"); return false;
            case "power": return Clips.One("upgrade", .8f, 1, "ui");
            case "bonus": return Clips.Var("pop", .8f, .9f + Mathf.Min(v, 8) * .06f, "ui");
            case "achieve": Clips.One("done", .7f, 1, "ui"); return false;
            case "deny": return Clips.One("deny", .7f, 1, "ui");
            case "jackpot": Clips.One("cheer", .8f, 1, "ui"); return false;
            case "splash": return Clips.Var("splash", .8f, k);
            case "chisel": Clips.One("chisel", .8f, k); return false;
            case "carve": return Clips.Var("carve", .7f, k);
            case "crack": return Clips.One("crack", .9f, k);
            case "anvil": Clips.One("clang", .8f, rnd(.75f, .9f)); return false;
            case "bird": return Clips.Var("bird", .5f, rnd(.9f, 1.25f), "amb");
            case "step":
            {
                string sfx = Game.realm == "mine" ? "stepm" : Game.realm == "base" ? "stepw" : (World.I != null && World.I.seaIdx == 3) ? "steps" : "stepg";
                return Clips.Var(sfx, .5f, rnd(.92f, 1.1f), "amb");
            }
        }
        return false;
    }

    public static void Play(string name, float v = 1)
    {
        if (Rec(name, v)) return;
        switch (name)
        {
            case "chop": { bus = Synth.FX; float k = rnd(.9f, 1.12f); H(1100 * k, .11f, .8f); T(170 * k, .14f, .6f, "triangle", 70); H(3200, .04f, .25f, "highpass"); break; }
            case "pick": { bus = Synth.FX; float k = rnd(.95f, 1.06f); T(2100 * k, .16f, .12f, "square", 2050 * k); T(3150 * k, .22f, .12f); T(190, .09f, .4f, "triangle", 80); H(2500, .06f, .45f, "bandpass"); break; }
            case "creak": bus = Synth.FX; T(190, 1.2f, .09f * v, "sawtooth", 55); for (int i = 0; i < 7; i++) H(1800, .05f, .3f * v, "bandpass", i * i * .022f, 6); break;
            case "crash": bus = Synth.FX; H(420, 1, 1 * v); T(95, .6f, .7f * v, "sine", 35); H(2600, .7f, .18f * v, "highpass", .04f); break;
            case "shatter": bus = Synth.FX; H(900, .45f, .9f * v, "bandpass", 0, .7f); T(120, .3f, .6f * v, "triangle", 45); for (int i = 0; i < 9; i++) H(rnd(1500, 4500), .05f, .35f * v, "bandpass", rnd(.02f, .4f), 5); break;
            case "hookThrow": bus = Synth.FX; H(2600, .18f, .4f, "bandpass", 0, 2); T(420, .22f, .1f, "sawtooth", 1500); break;
            case "hookHit": bus = Synth.FX; T(1900, .12f, .25f, "square", 1500); T(700, .12f, .3f, "triangle", 260); H(3200, .05f, .3f, "highpass"); break;
            case "reel": bus = Synth.FX; T(260, .05f, .07f, "square", 190); H(2200, .03f, .1f, "bandpass", 0, 3); break;
            case "collect": { bus = Synth.UI; float f = 520 * Mathf.Pow(2, Mathf.Min(v, 14) / 12); T(f, .09f, .22f, "sine", f * 1.5f); T(f * 2, .12f, .1f, "triangle", f * 2, .05f); break; }
            case "sell": bus = Synth.UI; H(3000, .05f, .4f, "highpass"); T(1319, .5f, .22f, "triangle", 1319, .06f); T(1760, .7f, .22f, "triangle", 1760, .15f); for (int i = 0; i < Mathf.Min(14, 4 + v); i++) { float r = rnd(2200, 4200); T(r, .09f, .08f, "sine", rnd(2200, 4200), .2f + i * .055f); } break;
            case "buy": bus = Synth.UI; { float[] fs = { 523, 659, 784, 1047 }; for (int i = 0; i < 4; i++) T(fs[i], .22f, .2f, "triangle", fs[i], i * .07f); } break;
            case "power": bus = Synth.UI; T(300, .5f, .22f, "sawtooth", 1500); { float[] fs = { 784, 988, 1319 }; for (int i = 0; i < 3; i++) T(fs[i], .3f, .18f, "sine", fs[i], .12f + i * .09f); } break;
            case "bonus": bus = Synth.UI; { float[] fs = { 660, 880, 1175 }; for (int i = 0; i < 3; i++) { float q = fs[i] * Mathf.Pow(2, Mathf.Min(v, 8) / 12); T(q, .16f, .16f, "triangle", q, i * .05f); } } break;
            case "slot": bus = Synth.UI; T(rnd(900, 1300), .04f, .16f, "square", 700); H(4000, .02f, .12f, "highpass"); break;
            case "jackpot": bus = Synth.UI; { float[] fs = { 523, 659, 784, 1047, 1319, 1568, 2093 }; for (int i = 0; i < fs.Length; i++) { T(fs[i], .3f, .2f, "triangle", fs[i], i * .07f); T(fs[i] * 2, .2f, .08f, "sine", fs[i] * 2, i * .07f + .02f); } for (int i = 0; i < 26; i++) { T(rnd(2400, 4200), .09f, .1f, "sine", rnd(2000, 3000), .3f + i * .05f); H(6000, .03f, .07f, "highpass", .3f + i * .05f); } T(70, .5f, .5f, "sine", 40); } break;
            case "lose": bus = Synth.UI; { float[] fs = { 392, 370, 349, 330 }; for (int i = 0; i < 4; i++) T(fs[i], i == 3 ? .9f : .32f, .22f, "sawtooth", fs[i] * (i == 3 ? .85f : 1), i * .34f); T(55, .8f, .5f, "sine", 30); H(300, .4f, .35f, "lowpass"); } break;
            // crafting benches; v = how long the clean streak is, so good play climbs in pitch
            case "chisel": { bus = Synth.FX; float k = rnd(.92f, 1.1f) * Mathf.Pow(2, Mathf.Min(v, 12) / 24); T(1500 * k, .07f, .2f, "square", 900 * k); H(3200 * k, .06f, .5f, "bandpass", 0, 2); T(160, .08f, .35f, "triangle", 70); break; }
            case "carve": { bus = Synth.FX; float k = rnd(.9f, 1.1f) * Mathf.Pow(2, Mathf.Min(v, 12) / 24); H(900 * k, .12f, .7f, "bandpass", 0, 1.5f); T(320 * k, .1f, .4f, "triangle", 120); H(2600, .04f, .2f, "highpass", .05f); break; }
            case "crack": bus = Synth.FX; H(1700, .1f, .8f, "bandpass", 0, 4); H(700, .3f, .6f, "lowpass", .03f); T(120, .25f, .5f, "sawtooth", 45); break;
            case "anvil": bus = Synth.FX; T(1760, .5f, .2f, "triangle", 1750); T(2640, .35f, .1f, "sine", 2630); T(200, .09f, .5f, "triangle", 80); H(4000, .03f, .35f, "highpass"); break;
            case "perfect": { bus = Synth.UI; float q = Mathf.Pow(2, Mathf.Min(v, 8) / 12); float[] fs = { 1047, 1319, 1568 }; for (int i = 0; i < 3; i++) T(fs[i] * q, .25f, .2f, "sine", fs[i] * q, i * .06f); break; }
            case "achieve": bus = Synth.UI; { float[] fs = { 784, 988, 1175, 1568 }; for (int i = 0; i < 4; i++) { T(fs[i], i == 3 ? .8f : .18f, .22f, "triangle", fs[i], i * .1f); T(fs[i] * 2, .3f, .07f, "sine", fs[i] * 2, i * .1f + .03f); } H(7000, .25f, .1f, "highpass", .34f); } break;
            case "tick": bus = Synth.UI; T(820, .03f, .06f, "square", 700); break;
            case "deny": bus = Synth.UI; T(150, .12f, .2f, "square", 110); break;
            case "bird": { bus = Synth.AMB; float f = rnd(2400, 3800); for (int i = 0; i < 3; i++) T(f * rnd(.9f, 1.15f), .09f, .035f, "sine", f * rnd(.8f, 1.3f), i * .13f); break; }
            case "babble": { bus = Synth.FX; float vol = Mathf.Clamp01(v) * .22f, f = rnd(150, 260); int n = Random.Range(5, 9); for (int i = 0; i < n; i++) { float ff = f * rnd(.8f, 1.5f); T(ff, rnd(.05f, .09f), vol, i % 3 == 0 ? "sawtooth" : "square", ff * rnd(.8f, 1.3f), i * .085f); } H(1800, .08f, vol * 1.2f, "bandpass", 0, 2); break; }
            case "step": Step(); break;
            case "splash": bus = Synth.FX; H(1500, .28f, .3f, "bandpass", 0, 1.2f); T(320, .12f, .12f, "sine", 110); break;
            case "snip": { bus = Synth.FX; float k = rnd(.92f, 1.1f); H(4200 * k, .09f, .5f, "highpass"); H(2400 * k, .07f, .35f, "bandpass", .02f, 2); T(900 * k, .08f, .1f, "triangle", 420); break; }
        }
    }
    static void Step()
    {
        bus = Synth.AMB; int st = 1; // walking sound is always the soft thud
        if (st == 1) { T(rnd(70, 90), .09f, .5f, "sine", 45); H(rnd(300, 450), .06f, .12f); return; }
        if (st == 2) { T(rnd(260, 320), .05f, .18f, "triangle", 200); T(rnd(500, 600), .03f, .08f); return; }
        if (st == 3) { H(rnd(900, 1300), .05f, .2f, "bandpass", 0, 2); H(rnd(1800, 2400), .04f, .1f, "bandpass", .04f, 2); return; }
        int sea = World.I != null ? World.I.seaIdx : 1;
        if (Game.realm == "mine") { H(2200, .05f, .16f, "bandpass", 0, 3); T(rnd(300, 420), .04f, .1f, "square"); }
        else if (sea == 3) { H(rnd(3200, 4800), .07f, .16f, "bandpass", 0, 2); H(rnd(2000, 3000), .1f, .1f, "bandpass", .05f, 2); }
        else if (sea == 2) { H(rnd(2800, 4200), .14f, .13f, "bandpass", 0, 1.2f); H(1500, .1f, .08f, "bandpass", .04f); }
        else if (sea == 0) { H(rnd(350, 550), .09f, .15f, "lowpass"); H(rnd(1800, 2400), .04f, .05f, "bandpass"); }
        else H(rnd(500, 900), .08f, .12f);
    }

    // ---------- music: slow pads that follow the realm, and a driving loop during boss fights
    static float musicT = 1.2f, bossT, birdT = 4; static int chordI, bossBeat;
    public static void Tick(float dt)
    {
        if ((birdT -= dt) <= 0) { birdT = rnd(3, 9); Play("bird"); }
        if ((bossT -= dt) <= 0) { bossT = .26f; BossMusic(); }
        if ((musicT -= dt) <= 0) { musicT = 7.5f; MusicTick(); }
    }
    static bool Quiet { get { return Synth.muted || Settings.music <= 0 || !Application.isFocused; } }
    static void BossMusic()
    {
        var b = Game.bs; if (Quiet || b == null || b.dead) return; bus = Synth.MUSIC;
        float root = b.rock ? 73.4f : 82.4f; int[] pat = { 0, 0, 3, 0, 5, 0, 3, 7 }; int i = bossBeat++ % 8; float f = root * Mathf.Pow(2, pat[i] / 12f);
        T(f, .26f, .14f, "sawtooth", f * .97f); if (i % 2 == 0) T(62, .18f, .5f, "sine", 38); if (i % 4 == 2) H(1800, .12f, .3f, "bandpass", 0, 1.5f); H(6000, .04f, .08f, "highpass");
        if (i == 0) { P(root, 3, .06f); P(root * 1.5f, 3, .04f); }
        if (b.enraged) T(f * 2, .12f, .06f, "square");
    }
    static void MusicTick()
    {
        if (Quiet || (Game.bs != null && !Game.bs.dead)) return;
        string r = Game.realm; int[] sc = r == "mine" ? new[] { 0, 3, 5, 7, 10 } : r == "herb" ? new[] { 0, 2, 4, 6, 9 } : new[] { 0, 2, 4, 7, 9 }; float root = r == "mine" ? 110 : r == "wood" ? 146.8f : 130.8f;
        int prog = new[] { 0, 3, 1, 4, 2 }[chordI++ % 5];
        for (int k = 0; k < 3; k++) { int n = sc[(prog + k * 2) % 5] + (prog + k * 2 >= 5 ? 12 : 0); P(root * Mathf.Pow(2, n / 12f), 9, .05f, k * .35f); }
        P(root / 2, 10, .06f);
        if (Random.value < .7f) { int n = sc[Random.Range(0, 5)] + 12; P(root * 2 * Mathf.Pow(2, n / 12f), 3.5f, .03f, rnd(1, 5)); }
    }
}
