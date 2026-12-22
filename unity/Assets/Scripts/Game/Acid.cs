using System.Collections.Generic;
using UnityEngine;
using static R;

// Poison attacks drawn with the pixel-art acid splash (Resources/Effects/acid_splash.bytes, 8 columns of
// 96x72 frames): the flying drop, the splash it leaves as a pool, and the little splashes of poison gas.
public partial class Game
{
    const float ACID_F = .07f; const int ACID_N = 27;
    static Texture2D[] acid; static Texture2D acidDrop;
    class Splash { public Spr s; public float t, step; public Texture2D[] frames; }
    readonly List<Splash> splashes = new List<Splash>(); float gasT;

    static Texture2D PixelTex(int w, int h, Color[] px, int x, int y, int pw, int ph)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels(new Color[w * h]); t.SetPixels(x, y, pw, ph, px); t.Apply(); return t;
    }
    static bool AcidLoad()
    {
        if (acid != null && acid[0] != null) return true;
        var file = Resources.Load<TextAsset>("Effects/acid_splash"); if (file == null) return false;
        var sheet = new Texture2D(2, 2); sheet.LoadImage(file.bytes); // raw bytes, so import settings can't blur or resize it
        acid = new Texture2D[ACID_N];
        // each frame sits in the top half of a square, so its ground line is the sprite's centre and nothing sinks under the floor
        for (int i = 0; i < ACID_N; i++) acid[i] = PixelTex(144, 144, sheet.GetPixels(i % 8 * 96, sheet.height - (i / 8 + 1) * 72, 96, 72), 24, 72, 96, 72);
        acidDrop = PixelTex(26, 26, sheet.GetPixels(96 + 34, sheet.height - 55, 26, 26), 0, 0, 26, 26);
        Destroy(sheet); return true;
    }
    static Spr AcidSprite(Texture map, float x, float y, float z, float metres, Transform parent = null)
    {
        var s = Spr.Make(map, false, true, parent); s.color = Color.white; s.t.localPosition = V(x, y, z); s.size = metres / .7265f; return s;
    }
    // a splash standing on the ground; width is how wide the whole frame is
    static Spr AcidGround(float x, float z, float width) { return AcidLoad() ? AcidSprite(acid[2], x, .05f, z, width * 1.5f) : null; }
    // splash, then bubbling while the pool lasts, then it drains away before `end`
    static void AcidPoolFrame(Spr s, float t, float end)
    {
        if (s == null) return;
        int f = 2 + (int)(t / ACID_F), drain = ACID_N - 17;
        if (t > end - drain * ACID_F) f = 17 + Mathf.Min(drain - 1, (int)((t - (end - drain * ACID_F)) / ACID_F));
        else if (f > 16) f = 9 + (f - 9) % 8;
        s.Frame(acid[f]);
    }

    // poison gas: small splashes bubbling up around you
    static bool Poisonous(Abil a) { return a.n == "Spore cloud" || a.n == "Sulfur fumes" || a.n == "Corruption" || a.n == "Sulphur gas" || a.n == "Heart's fury" || a.n == "Spore bloom" || a.n == "Viper venom"; }
    void GasSplashes(float dt)
    {
        if ((gasT -= dt) > 0) return;
        gasT = rnd(.35f, .6f);
        float a = rnd(0, 6.28f), r = rnd(1.8f, 5.5f);
        var s = AcidGround(me.x + Mathf.Sin(a) * r, me.z + Mathf.Cos(a) * r, rnd(1.4f, 2.4f));
        if (s != null) splashes.Add(new Splash { s = s, frames = acid, step = ACID_F, t = 2 * ACID_F });
    }
    void SplashTick(float dt)
    {
        for (int i = splashes.Count - 1; i >= 0; i--)
        {
            var o = splashes[i]; o.t += dt; int f = (int)(o.t / o.step);
            if (f >= o.frames.Length) { o.s.Kill(); splashes.RemoveAt(i); } else o.s.Frame(o.frames[f]);
        }
    }
    void SplashClear() { foreach (var o in splashes) o.s.Kill(); splashes.Clear(); }
}
