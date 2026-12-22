using UnityEngine;
using static R;

// The rock bosses' boulder toss, drawn with the pixel-art sheet (Resources/Effects/boulder_toss.bytes,
// 8 columns of 80x56 frames): the boulder held overhead and in flight, then the impact and its rubble.
public partial class Game
{
    static Texture2D boulder; static Texture2D[] rubble; Spr heldRock;

    static bool BoulderLoad()
    {
        if (boulder != null) return true;
        var file = Resources.Load<TextAsset>("Effects/boulder_toss"); if (file == null) return false;
        var sheet = new Texture2D(2, 2); sheet.LoadImage(file.bytes); // raw bytes, so import settings can't blur or resize it
        boulder = PixelTex(16, 16, sheet.GetPixels(0, sheet.height - 32, 16, 16), 0, 0, 16, 16);
        // frames 6 to 20 are the hit; the ground line (48 px down, 50 px across) goes to the centre of a square
        rubble = new Texture2D[15];
        for (int i = 0; i < rubble.Length; i++) { int f = i + 6; rubble[i] = PixelTex(128, 128, sheet.GetPixels(f % 8 * 80, sheet.height - (f / 8 + 1) * 56, 80, 56), 14, 56, 80, 56); }
        Destroy(sheet); return true;
    }
    static Spr BoulderSprite(float x, float y, float z, float metres, Transform parent = null)
    {
        return BoulderLoad() ? AcidSprite(boulder, x, y, z, metres, parent) : null;
    }
    void BoulderHit(float x, float z)
    {
        if (!BoulderLoad()) return;
        splashes.Add(new Splash { s = AcidSprite(rubble[0], x, .05f, z, 5.6f * 1.6f), frames = rubble, step = .065f });
        Sfx("crash", .6f);
    }
    // while a rock boss winds up, the boulder hangs above its head
    void HeldRockTick()
    {
        bool holding = bs != null && !bs.dead && !bs.cine && bs.rock && bs.att != null && bs.att.type == "throw" && bs.att.n == 0;
        if (!holding) { DropHeldRock(); return; }
        if (heldRock == null) heldRock = BoulderSprite(bs.x, 0, bs.z, 1.9f);
        if (heldRock != null) heldRock.t.localPosition = V(bs.x, HeldRockY(), bs.z);
    }
    float HeldRockY() { return bs.hy * 1.25f + .6f; }
    void DropHeldRock() { if (heldRock != null) { heldRock.Kill(); heldRock = null; } }
}
