using System.Collections.Generic;
using UnityEngine;
using static Data;

// Temporary HUD: goal, coins, bag, toasts, floaters, prompt and a simple shop.
// The full web HUD (panels, bars, minimap, stations) is ported in the village batch.
public class HUD : MonoBehaviour
{
    static string toast; static float toastT, flashA;
    public static string prompt; public static bool shop;
    static readonly List<(string s, Color c, float y, float t, float x)> floaters = new List<(string, Color, float, float, float)>();
    Vector2 scroll; GUIStyle big, mid, small, box;

    public static void Toast(string s, float t) { toast = s; toastT = t; }
    public static void Flash(float a) { flashA = Mathf.Max(flashA, a * .5f); }
    public static void Floater(string s, Color c, float y = .47f) { floaters.Add((s, c, y, 0, Random.Range(-50f, 50f))); }

    void Styles()
    {
        if (big != null) return;
        big = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        mid = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
        small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        box = new GUIStyle(GUI.skin.box);
    }
    static void Shadow(Rect r, string s, GUIStyle st, Color c)
    {
        var o = st.normal.textColor; st.normal.textColor = new Color(0, 0, 0, .7f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
        st.normal.textColor = c; GUI.Label(r, s, st); st.normal.textColor = o;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime; toastT -= dt; flashA = Mathf.Max(0, flashA - dt * 2);
        for (int i = floaters.Count - 1; i >= 0; i--) { var f = floaters[i]; f.t += dt; if (f.t > .9f) floaters.RemoveAt(i); else floaters[i] = f; }
    }

    void OnGUI()
    {
        Styles(); var S = Game.S; float W = Screen.width, H = Screen.height;
        if (flashA > 0) { GUI.color = new Color(1, 1, 1, flashA); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = Color.white; }
        // goal
        string goal;
        if (Game.realm == "base") goal = "Your base\nPortals lead to the Forest and the Mine";
        else
        {
            var nm = Game.realm == "mine" ? "Mine" : "Forest";
            if (S.level > NR - 1) goal = nm + " fully cleared\nRebirth to push further";
            else { var D = DIST[Game.Off() + S.level]; goal = nm + " " + (S.level + 1) + "/" + NR + " · " + D.n + "\n" + (D.rock ? "Break rocks " : "Fell trees ") + S.prog + " / " + D.goal + " · reward " + D.reward; }
        }
        Shadow(new Rect(16, 12, 600, 50), goal, mid, Color.white);
        Shadow(new Rect(16, 62, 400, 24), "Coins " + S.coins + "    Bag " + S.Bag() + " / " + S.Cap(), mid, Painter.Hex("#ffd23f"));
        Shadow(new Rect(W / 2 - 10, H / 2 - 12, 20, 24), "+", big, Color.white);
        if (!string.IsNullOrEmpty(prompt)) Shadow(new Rect(0, H * .72f, W, 30), prompt, big, Color.white);
        if (toastT > 0 && toast != null) Shadow(new Rect(0, H * .2f, W, 30), toast, big, Painter.Hex("#ffe9bd"));
        foreach (var f in floaters) { var c = f.c; c.a = 1 - f.t / .9f; Shadow(new Rect(W / 2 - 150 + f.x, H * f.y - f.t * 70, 300, 30), f.s, big, c); }
        if (Cursor.lockState != CursorLockMode.Locked && !shop) Shadow(new Rect(0, H * .5f + 30, W, 30), "Click to play · WASD move · mouse look · 1/2 tools · E interact", big, new Color(1, 1, 1, .8f));

        if (!shop) return;
        GUILayout.BeginArea(new Rect(W / 2 - 260, H / 2 - 220, 520, 440), box);
        GUILayout.Label("Shop · Coins " + S.coins, mid);
        scroll = GUILayout.BeginScrollView(scroll);
        foreach (var it in SHOP)
        {
            int lv = S.up[it.k]; bool maxed = it.max > 0 && lv >= it.max; int cost = Mathf.RoundToInt(it.c * Mathf.Pow(it.m, lv));
            GUILayout.BeginHorizontal();
            GUILayout.Label(it.n + " (" + lv + (it.max > 0 ? "/" + it.max : "") + ")\n" + it.d, small, GUILayout.Width(360));
            GUI.enabled = !maxed && S.coins >= cost;
            if (GUILayout.Button(maxed ? "Max" : cost + " coins", GUILayout.Height(34))) { S.coins -= cost; S.up[it.k] = lv + 1; }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        if (GUILayout.Button("Close (Esc)")) shop = false;
        GUILayout.EndArea();
    }
}
