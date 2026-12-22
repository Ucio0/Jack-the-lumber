using System.Collections.Generic;
using UnityEngine;

// Drawing helpers for the IMGUI port of the web HUD and menus. Sizes are CSS pixels: the GUI
// matrix scales them so a 720 px tall window matches the web game's 600 px view.
public static class UI
{
    public static float s = 1, W = 1000, H = 600;
    static Font sans, serif;
    static readonly Dictionary<long, GUIStyle> styles = new Dictionary<long, GUIStyle>();
    static readonly Dictionary<long, Texture2D> grads = new Dictionary<long, Texture2D>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetUICache() { grads.Clear(); } // a second Play without a domain reload must not reuse destroyed materials (they draw pink)
    public static Texture2D white;

    public static void Begin()
    {
        if (white == null)
        {
            white = Texture2D.whiteTexture;
            sans = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            try { serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "DejaVu Serif", "Liberation Serif" }, 22); } catch { serif = null; }
            if (serif == null) serif = sans;
        }
        s = Mathf.Clamp(Screen.height / 720f, .6f, 3f);
        if (Screen.width / s < 640) s = Mathf.Max(.5f, Screen.width / 640f);
        W = Screen.width / s; H = Screen.height / s;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
    }

    public static Color Hex(string h) { return Painter.Hex(h); }
    public static Color A(Color c, float a) { c.a *= a; return c; }

    // ---------- boxes
    public static void Box(Rect r, Color fill, float rad = 0)
    {
        if (Event.current.type != EventType.Repaint || fill.a <= 0) return;
        GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0, fill, 0, rad);
    }
    public static void Border(Rect r, Color c, float w = 1, float rad = 0)
    {
        if (Event.current.type != EventType.Repaint || c.a <= 0) return;
        GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0, c, w, rad);
    }
    public static void Panel(Rect r, Color fill, Color border, float rad, float bw = 1) { Box(r, fill, rad); Border(r, border, bw, rad); }
    // vertical gradient
    public static void Grad(Rect r, Color top, Color bottom, float rad = 0)
    {
        if (Event.current.type != EventType.Repaint) return;
        long key = ((long)ColorUtility.ToHtmlStringRGBA(top).GetHashCode() << 32) ^ (uint)ColorUtility.ToHtmlStringRGBA(bottom).GetHashCode();
        if (!grads.TryGetValue(key, out var t))
        {
            t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++) t.SetPixel(0, y, Color.Lerp(bottom, top, y / 63f));
            t.Apply(); grads[key] = t;
        }
        GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true, 0, Color.white, 0, rad);
    }
    // horizontal gradient (pips, bars)
    public static void GradH(Rect r, Color left, Color right, float rad = 0)
    {
        if (Event.current.type != EventType.Repaint) return;
        long key = ~(((long)ColorUtility.ToHtmlStringRGBA(left).GetHashCode() << 32) ^ (uint)ColorUtility.ToHtmlStringRGBA(right).GetHashCode());
        if (!grads.TryGetValue(key, out var t))
        {
            t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < 64; x++) t.SetPixel(x, 0, Color.Lerp(left, right, x / 63f));
            t.Apply(); grads[key] = t;
        }
        GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true, 0, Color.white, 0, rad);
    }
    public static void Icon(Rect r, string key, float alpha = 1, bool grey = false)
    {
        if (Event.current.type != EventType.Repaint) return; var t = Icons.Get(key); if (t == null) return;
        GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true, 0, grey ? new Color(.55f, .55f, .55f, alpha) : new Color(1, 1, 1, alpha), 0, 0);
    }

    // ---------- text
    public static GUIStyle St(float size, bool bold = false, TextAnchor al = TextAnchor.UpperLeft, bool wrap = false, bool ser = false, float k = 0)
    {
        int fs = Mathf.Max(6, Mathf.RoundToInt(size * (k > 0 ? k : s)));
        long key = fs * 1000 + (bold ? 1 : 0) + (wrap ? 2 : 0) + (ser ? 4 : 0) + (int)al * 10;
        if (!styles.TryGetValue(key, out var st))
        {
            st = new GUIStyle { font = ser ? serif : sans, fontSize = fs, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = al, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow };
            st.normal.textColor = Color.white; styles[key] = st;
        }
        return st;
    }
    // the GUI matrix scales the rect; the font is sized for the screen, so draw text unscaled
    public static void Text(Rect r, string t, float size, Color c, bool bold = false, TextAnchor al = TextAnchor.UpperLeft, bool wrap = false, bool ser = false, bool shadow = false)
    {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(t)) return;
        var m = GUI.matrix; float k = m.m00; var p = m.MultiplyPoint3x4(new Vector3(r.x, r.y, 0)); var st = St(size, bold, al, wrap, ser, k); GUI.matrix = Matrix4x4.identity;
        var sr = new Rect(p.x, p.y, r.width * k, r.height * k);
        if (shadow) { st.normal.textColor = new Color(0, 0, 0, .8f * c.a); GUI.Label(new Rect(sr.x, sr.y + 1.2f * k, sr.width, sr.height), Strip(t), st); }
        st.normal.textColor = c; GUI.Label(sr, t, st);
        GUI.matrix = m;
    }
    static string Strip(string t) { return t.IndexOf('<') < 0 ? t : System.Text.RegularExpressions.Regex.Replace(t, "<color=[^>]*>|</color>", ""); }
    public static float TextW(string t, float size, bool bold = false, bool ser = false) { return St(size, bold, TextAnchor.UpperLeft, false, ser).CalcSize(new GUIContent(t)).x / s; }
    public static float TextH(string t, float size, float w, bool bold = false) { return St(size, bold, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(t), w * s) / s; }
    // outlined text (the canvas labels of the web game)
    public static void Outline(Rect r, string t, float size, Color c, Color o, float ow = 1.5f, bool bold = true, TextAnchor al = TextAnchor.MiddleCenter)
    {
        if (Event.current.type != EventType.Repaint) return;
        var m = GUI.matrix; float k = m.m00; var p = m.MultiplyPoint3x4(new Vector3(r.x, r.y, 0)); var st = St(size, bold, al, false, false, k); GUI.matrix = Matrix4x4.identity; var sr = new Rect(p.x, p.y, r.width * k, r.height * k);
        st.normal.textColor = o; float d = ow * k;
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; GUI.Label(new Rect(sr.x + Mathf.Cos(a) * d, sr.y + Mathf.Sin(a) * d, sr.width, sr.height), t, st); }
        st.normal.textColor = c; GUI.Label(sr, t, st); GUI.matrix = m;
    }

    // ---------- interaction
    public static float clickTop; // clicks above this line belong to a sticky header
    public static bool overUI;    // the pointer was over a button on the last frame (so a click there does not grab the mouse)
    public static bool Hover(Rect r) { return r.Contains(Event.current.mousePosition) && Event.current.mousePosition.y >= clickTop; }
    public static bool Click(Rect r, bool enabled = true)
    {
        var e = Event.current;
        if (e.type == EventType.Repaint && r.Contains(e.mousePosition)) overUI = true;
        if (enabled && e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition) && e.mousePosition.y >= clickTop) { e.Use(); return true; }
        return false;
    }

    // a pill button with text
    public static bool Pill(Rect r, string t, Color fill, Color fg, float size = 13, bool enabled = true, Color? border = null, bool bold = true)
    {
        var f = fill; if (enabled && Hover(r)) f = Color.Lerp(f, Color.white, .08f);
        Box(r, enabled ? f : A(f, .55f), r.height / 2); if (border.HasValue) Border(r, border.Value, 1, r.height / 2);
        Text(r, t, size, enabled ? fg : A(fg, .55f), bold, TextAnchor.MiddleCenter);
        return Click(r, enabled);
    }
    public static bool Btn(Rect r, string t, Color fill, Color fg, float size = 13, bool enabled = true, float rad = 8, Color? border = null, bool bold = false, TextAnchor al = TextAnchor.MiddleCenter)
    {
        var f = fill; if (enabled && Hover(r)) f = Color.Lerp(f, Color.white, .08f);
        Box(r, enabled ? f : A(f, .4f), rad); if (border.HasValue) Border(r, enabled ? border.Value : A(border.Value, .4f), 1, rad);
        Text(new Rect(r.x + 8, r.y, r.width - 16, r.height), t, size, enabled ? fg : A(fg, .5f), bold, al);
        return Click(r, enabled);
    }
    public static string N(long v) { return Rules.N(v); }
}
