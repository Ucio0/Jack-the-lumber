using UnityEngine;
using static UI;

// The chop rhythm of the Forest, the Mine and the Herb Wilds: every hit adds a step, each step swings 2% faster and
// plays one note higher. It waits a while when you stop, then fades one step at a time. Never saved, never costs anything.
public partial class Game
{
    public const int RHYMAX = 15;
    const float RHYHOLD = 4, RHYFADE = .5f;
    static int rhy, rhyFull; static float rhyT, rhyShow, rhyPulse;
    static bool RhyRealm => realm == "wood" || realm == "mine" || realm == "herb";
    public static float RhySpeed => 1 + .02f * rhy;
    public static float RhyGlow => Mathf.Clamp01((rhyShow - (RHYMAX - 1)) * 1.2f); // only the full rhythm glows
    public static Color RhyCol => realm == "mine" ? Painter.Hex("#9fdcff") : realm == "herb" ? Painter.Hex("#b6f08a") : Painter.Hex("#ffcf70");
    // at full rhythm every tenth hit is a sure lucky one
    static bool RhyLucky => rhy >= RHYMAX && rhyFull % 10 == 9;

    static void RhyHit()
    {
        // past the top the tune wanders over the high notes instead of repeating the last one
        int[] tune = { 14, 12, 13, 11, 12, 10, 11, 13, 12, 14 };
        int note = rhy < RHYMAX ? rhy : tune[rhyFull % 10];
        if (rhy < RHYMAX) rhy++; else rhyFull++;
        rhyT = RHYHOLD; rhyPulse = 1;
        Snd.Play(realm == "mine" ? "rhyMetal" : realm == "herb" ? "rhyPluck" : "rhyWood", note);
    }
    static void RhyReset() { rhy = rhyFull = 0; rhyT = rhyShow = rhyPulse = 0; }
    static void RhyTick(float dt)
    {
        rhyPulse = Mathf.Max(0, rhyPulse - dt * 4); rhyShow = Mathf.MoveTowards(rhyShow, rhy, dt * 5);
        if (rhy == 0 || menu || cine != null) return;
        if ((rhyT -= dt) <= 0) { rhy--; rhyFull = 0; rhyT = RHYFADE; }
    }
    // the thin ring around the crosshair that fills up with the rhythm
    public static void RhyRing()
    {
        if (!RhyRealm || rhyShow <= .02f || menu) return;
        float a = Mathf.Min(1, rhyShow) * .75f; HUD.Ring(17 + rhyPulse * 1.5f, 1.8f, rhyShow / RHYMAX, new Color(1, 1, 1, .1f * Mathf.Min(1, rhyShow)), UI.A(RhyCol, a), RhyGlow);
    }
}

public partial class HUD
{
    // a ring around the middle of the screen, filled clockwise from the top; glow adds a soft edge
    public static void Ring(float r, float w, float fill, Color back, Color col, float glow)
    {
        if (Event.current.type != EventType.Repaint) return;
        var c = new Vector2(Screen.width, Screen.height) * .5f; const int N = 72;
        GL.PushMatrix(); GlMat().SetPass(0); GL.LoadPixelMatrix(); GL.Begin(GL.TRIANGLES);
        void Arc(float r0, float r1, float to, Color c0, Color c1)
        {
            int n = Mathf.CeilToInt(N * to);
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)N * Mathf.PI * 2, a1 = Mathf.Min(to, (i + 1) / (float)N) * Mathf.PI * 2;
                Vector2 d0 = new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)) * s, d1 = new Vector2(Mathf.Sin(a1), Mathf.Cos(a1)) * s;
                Vector2 p0 = c + d0 * r0, p1 = c + d0 * r1, p2 = c + d1 * r1, p3 = c + d1 * r0;
                GL.Color(c0); GL.Vertex3(p0.x, p0.y, 0); GL.Color(c1); GL.Vertex3(p1.x, p1.y, 0); GL.Vertex3(p2.x, p2.y, 0);
                GL.Color(c0); GL.Vertex3(p0.x, p0.y, 0); GL.Color(c1); GL.Vertex3(p2.x, p2.y, 0); GL.Color(c0); GL.Vertex3(p3.x, p3.y, 0);
            }
        }
        fill = Mathf.Clamp01(fill); var clear = new Color(col.r, col.g, col.b, 0); var soft = new Color(col.r, col.g, col.b, col.a * (.18f + .3f * glow));
        Arc(r, r + w, 1, back, back);
        Arc(r - 3.5f, r, fill, clear, soft); Arc(r, r + w, fill, col, col); Arc(r + w, r + w + 3.5f, fill, soft, clear);
        GL.End(); GL.PopMatrix();
    }
}
