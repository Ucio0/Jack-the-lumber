using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Data;
using static R;
using static UI;
using Random = UnityEngine.Random;

// The treasure finder: the detector, digging, chests and treasure maps on the Lost Isles.
public partial class Game
{
    public const int SHOVEL = 6; // tool number
    // what a dug up chest is worth: its colour, how often it comes and how much richer than a wooden one it is
    public class ChestKind { public string n; public int col; public float w, mul; }
    public static readonly ChestKind[] CHESTS = {
        new ChestKind { n = "Wooden chest", col = 0xc98d50, w = 70, mul = 1 }, new ChestKind { n = "Silver chest", col = 0xc8d8e8, w = 25, mul = 2.5f },
        new ChestKind { n = "Golden chest", col = 0xffd23f, w = 5, mul = 6 }, new ChestKind { n = "Captain's hoard", col = 0xffa62a, w = 0, mul = 6 } };

    // ---------- the detector: beeps faster and glows warmer the closer you are
    public static float detSig, detPulse; float beepT; int digsSinceMap; Node bigNode;
    public static float DetRange { get { return 8 + 1.5f * S.up["detect"]; } }
    public static Color DetCol { get { return detSig < .5f ? Color.Lerp(Painter.Hex("#4ab8ff"), Painter.Hex("#ffe14a"), detSig * 2) : Color.Lerp(Painter.Hex("#ffe14a"), Painter.Hex("#ff4a1e"), detSig * 2 - 1); } }
    void DetectorTick(float dt)
    {
        detPulse = Mathf.Max(0, detPulse - dt * 5); float want = 0;
        if (realm == "isle" && tool == SHOVEL && !menu && cine == null && bs == null)
        {
            float fx_ = -Mathf.Sin(me.yaw), fz = -Mathf.Cos(me.yaw);
            foreach (var t in wld.digs)
            {
                if (t.state != "up" || !Open(t.d) || Blocked(t)) continue;
                float dx = t.x - me.x, dz = t.z - me.z, d = hypot(dx, dz);
                if (t.found) { if (d < 2.6f) want = 1; continue; }
                float rng = DetRange * (t.big ? 1.6f : 1); if (d > rng) continue;
                if (d < 2.2f) { Find(t); want = 1; continue; }
                want = Mathf.Max(want, (1 - (d - 2.2f) / (rng - 2.2f)) * (.75f + .25f * (dx * fx_ + dz * fz) / d));
            }
            beepT -= dt;
            if (want > .01f && !(aimT != null && aimT.dig)) { if (beepT <= 0) { beepT = Mathf.Lerp(1.4f, .12f, Mathf.Pow(want, .8f)); detPulse = 1; Sfx("beep", want); } }
            else beepT = Mathf.Min(beepT, .25f);
        }
        detSig += (want - detSig) * ease(8, dt);
    }
    void Find(Node t)
    {
        t.found = true; wld.ShowDig(t); Sfx("found"); fx.Wave(t.x, t.z, 0xffe08a, t.big ? 4 : 2); fx.Dust(t.x, .15f, t.z, 4, 0xe8d4a0, .7f, .5f);
        HUD.Floater(t.big ? "X marks the spot!" : "Something is buried here", Painter.Hex("#ffe08a"), HUD.vw / 2, HUD.vh * .4f, t.big ? 30 : 20, -40, 1500);
    }
    // the ring round the crosshair, filling up and turning from cold to warm
    public static void DetRing()
    {
        if (realm != "isle" || detSig < .02f || menu || aimT != null) return;
        var c = DetCol; HUD.Ring(17 + detPulse * 2, 2.2f, detSig, new Color(1, 1, 1, .1f), UI.A(c, .55f + .4f * detPulse), detPulse);
    }

    // ---------- digging
    void DigTick(float dt, Action<Node, float, float> aim)
    {
        DetectorTick(dt); bool here = realm == "isle";
        for (int i = wld.digs.Count - 1; i >= 0; i--)
        {
            var t = wld.digs[i]; t.age += dt;
            if (t.state == "up")
            {
                if (!here) continue; if (t.found) aim(t, 2.7f, .6f);
                if (t.hp < t.max) wld.ShowDig(t); if (t.found) t.leaves.Sc1((t.big ? 1.9f : 1) * (1 + .12f * Mathf.Sin(clock * 3 + i)));
            }
            else if (t.state == "rising") // the find pops out of the hole, turning in the light
            {
                float u = Mathf.Min(1, t.age / .75f), e = 1 - (1 - u) * (1 - u); t.body.At(0, Mathf.Lerp(-.15f, 1.25f, e), 0); t.body.RotY(u * 7); t.body.Sc1(1.15f * (u > .8f ? Mathf.Max(.01f, 1 - (u - .8f) / .2f) : 1));
                if (u >= 1) { t.body.Vis(false); t.body.At(0, -.72f, 0); t.body.RotY(0); t.body.Sc1(1.15f); t.state = "stump"; t.age = 0; DigSpill(t); }
            }
            else if (t.state == "gone") { if (t.age > 6) { Del(t.g); wld.digs.RemoveAt(i); } }
            else if (t.state != "absorbed" && t.age > 20 / ((1 + S.up["tide"] * .3f) * (1 + S.pk["soil"] * .08f)) && (!here || Dist(t) > 8)) { t.lucky = Random.value < .001f; wld.GrowDig(t); }
        }
    }
    void DigStrike(Node t, bool lucky)
    {
        float power = lucky ? 1.7f : 1; me.fovK = Mathf.Max(me.fovK, power * .7f); me.kick = power * .8f; me.stop = lucky ? .1f : .06f; t.barT = t.healT = 3; t.bump = 1; wld.ShowDig(t);
        int sand = DIST[t.d].col; float dx = me.x - t.x, dz = me.z - t.z, l = Mathf.Max(.1f, hypot(dx, dz));
        fx.Dust(t.x, .25f, t.z, lucky ? 9 : 6, sand, .7f, .5f); fx.Burst(t.x, .2f, t.z, wld.SandMat(t.d), lucky ? 26 : 16, 2.6f); fx.Burst(t.x - dx / l * .6f, .3f, t.z - dz / l * .6f, wld.SandMat(t.d), 8, 3.2f); fx.Wave(t.x, t.z, lucky ? 0xffd23f : sand, lucky ? 1.8f : 1.1f);
        if (t.hp < t.max * .5f && Random.value < .5f) fx.Flare(t.x, .3f, t.z, t.Kd.col, .9f, .25f); // a glint of what is down there
    }
    public void DigOut(Node t, bool own = false, bool carried = false)
    {
        t.hp = 0; t.carried = carried; S.dug++; Advance(t); Sfx("digOut", Near(t));
        if (t.big) { t.state = "gone"; t.age = 0; wld.ShowDig(t); t.body.Vis(false); if (own) Reward(t); BigTreasure(t); return; }
        if (own) Reward(t);
        t.state = "rising"; t.age = 0; wld.ShowDig(t); t.body.Vis(!carried); if (carried) { t.state = "stump"; t.carried = false; return; }
        fx.Dust(t.x, .3f, t.z, 7, DIST[t.d].col, 1, .5f); fx.Flare(t.x, .7f, t.z, t.Kd.col, 2, .4f); fx.Burst(t.x, .5f, t.z, fx.sparkMat, 14, 3);
        if (!own) return;
        float f = S.up["fortune"] * .01f; if (Random.value < .06f + f) StartCoroutine(OpenChest(PickChest(), t));
        if (S.bigD != 0) return;
        digsSinceMap++; if (Random.value < 1 / 14f + f || digsSinceMap >= 30) MapPiece(t);
    }
    void DigSpill(Node t)
    {
        if (realm != "isle") return; if (Random.value < .04f) Gem(t.x, t.z);
        for (int i = DropCount(t); i > 0; i--) Spill(t.Kd.item, t.x + rnd(-.5f, .5f), rnd(.5f, .9f), t.z + rnd(-.5f, .5f), DIST[t.d].val);
    }

    // ---------- chests
    static int PickChest() { float r = Random.value * 100; return r < CHESTS[2].w ? 2 : r < CHESTS[2].w + CHESTS[1].w ? 1 : 0; }
    IEnumerator OpenChest(int kind, Node t)
    {
        var K = CHESTS[kind]; float x = t.x, z = t.z, sc = kind == 3 ? 1.55f : 1; var D = DIST[t.d]; string item = t.Kd.item;
        // the coins are yours the moment you find it, the show comes after
        int worth = Mathf.RoundToInt((kind == 3 ? 100 : 20) * (kind == 3 ? 1 : K.mul)); long c = Rules.Pay(new Dictionary<string, int> { { item, worth } }, ITEMS[item].v * worth * (D.val - 1)); c = (long)(c * (double)ParrotLoot); Earn(c);
        string dk = "c" + kind; bool first = State.Get(S.dx, dk) == 0; S.dx[dk] = State.Get(S.dx, dk) + 1; Book.Check(); S.Save();
        var g = wld.ChestModel(Mathf.Min(kind, 2), out var lid); g.Sc1(sc); g.RotY(Mathf.Atan2(me.x - x, me.z - z));
        var beam = Sc.Mesh(Geo.Cylinder(.75f, .3f, 5, 20, 1, true).Translate(0, 2.5f, 0), M.Basic(UI.A(Painter.Hex(K.col), .3f), transparent: true, additive: true, doubleSide: true, depthWrite: false), g, false); beam.At(0, .4f, 0); beam.Vis(false);
        Sfx("creak", .5f); float a = 0; bool open = false;
        const float UP = .8f, SHAKE = 1.35f, STAY = 4.2f, END = 4.8f;
        while (a < END && realm == "isle")
        {
            if (Overlay.Frozen) { yield return null; continue; }
            a += Time.deltaTime; float u = Mathf.Clamp01(a / UP), e = 1 - Mathf.Pow(1 - u, 3), sh = a > UP && a < SHAKE ? Mathf.Sin(a * 55) * .035f : 0;
            g.At(x + sh, Mathf.Lerp(-.9f, .12f, e) * sc, z); if (u < 1 && Random.value < .4f) fx.Dust(x + rnd(-.6f, .6f), .2f, z + rnd(-.6f, .6f), 2, D.col, .8f, .3f);
            if (a >= SHAKE && !open)
            {
                open = true; Sfx("chestOpen", kind); beam.Vis(true); fx.Flare(x, 1, z, K.col, 4 + kind, .6f); fx.Burst(x, .9f, z, fx.sparkMat, 40 + kind * 25, 6); fx.Wave(x, z, K.col, 4 + kind); HUD.Flash(.35f + kind * .12f); me.fovK = Mathf.Max(me.fovK, 1.5f + kind * .6f);
                int n = kind == 3 ? 24 : 5 + kind * 3; for (int i = 0; i < n; i++) Spill(item, x + rnd(-.9f, .9f), rnd(.9f, 1.4f), z + rnd(-.9f, .9f), D.val); for (int i = 0; i < (kind == 3 ? 8 : kind); i++) Spill("gem", x + rnd(-.8f, .8f), 1.3f, z + rnd(-.8f, .8f));
                HUD.Coins(c); HUD.Toast((first ? "New in your book: " : "") + K.n + "! " + Rules.N(c) + " coins inside", 5); HUD.Floater(K.n + "  +" + Rules.N(c), Painter.Hex(K.col), HUD.vw / 2, HUD.vh * .38f, 28 + kind * 4, -60, 2400);
            }
            if (open) { float o = Mathf.Clamp01((a - SHAKE) / .4f), b = o - 1; lid.Rot(-1.85f * (1 + 2.2f * b * b * b + 1.2f * b * b), 0, 0); beam.Sc3(1, 1, 1 * Mathf.Clamp01(STAY - a + .3f) + .001f); }
            if (a > STAY) g.Sc1(sc * Mathf.Max(.01f, 1 - (a - STAY) / (END - STAY)));
            yield return null;
        }
        Del(g);
    }

    // ---------- treasure maps: four pieces make a map, and its X is one big treasure
    void MapPiece(Node t)
    {
        digsSinceMap = 0; S.maps++; fx.Burst(t.x, .8f, t.z, fx.sparkMat, 24, 4);
        if (S.maps < 4) { Sfx("mapPiece", S.maps); HUD.Toast("You found a map piece! " + S.maps + " of 4", 4); HUD.Floater("MAP PIECE " + S.maps + "/4", Painter.Hex("#f0dca8"), HUD.vw / 2, HUD.vh * .34f, 30, -50, 2200); S.Save(); return; }
        S.maps = 0; PlaceBig(); Sfx("mapPiece", 4); Sfx("power"); HUD.Flash(.6f);
        HUD.Toast("The map is complete! Follow the X to " + DIST[Off() + S.bigD - 1].n, 7); HUD.Floater("THE MAP IS COMPLETE", Painter.Hex("#ffd23f"), HUD.vw / 2, HUD.vh * .34f, 36, -50, 2600); S.Save();
    }
    void PlaceBig()
    {
        int off = Data.First("isle"), n = Mathf.Clamp(S.lv["isle"] + 1, 1, Data.NR); if (n == Data.NR && !Rules.CanCorrupt("isle")) n--;
        S.bigD = 1 + Random.Range(0, n); S.bigS = Random.Range(1, 1000000); SyncBig();
    }
    // the big treasure in the world is the one the save says; also called after a rebirth, a reset and a new loop
    void SyncBig()
    {
        if (bigNode != null) { wld.digs.Remove(bigNode); if (aimT == bigNode) aimT = null; Del(bigNode.g); bigNode = null; }
        if (S.bigD == 0) return; if (S.bigD - 1 > S.lv["isle"]) { PlaceBig(); return; } // a new loop closed its district
        bigNode = wld.MakeDig(Data.First("isle") + S.bigD - 1, true); wld.digs.Add(bigNode); bigNode.g.Vis(realm == "isle" && Open(bigNode.d));
    }
    void BigTreasure(Node t)
    {
        S.bigD = S.bigS = 0; bigNode = null; S.dx["bigT"] = State.Get(S.dx, "bigT") + 1; Sfx("victory"); me.shake = Mathf.Max(me.shake, .3f); fx.Dust(t.x, .4f, t.z, 16, DIST[t.d].col, 1.8f, 1.2f); StartCoroutine(OpenChest(3, t));
    }
    public static Vector2? BigSpot { get { var b = I.bigNode; return b == null || b.state != "up" ? (Vector2?)null : new Vector2(b.x, b.z); } }
}

public partial class HUD
{
    // the parchment on the right: its pieces, or the whole map with the X and where you are
    static void MapCard()
    {
        if (Game.realm != "isle" || Event.current.type != EventType.Repaint) return; var S = Game.S; var big = Game.BigSpot; if (S.maps == 0 && !big.HasValue) return;
        const float w = 132, h = 132; var r = new Rect(UI.W - 8 - w, 240, w, h); Color ink = Hex("#5a3a1a"), paper = Hex("#ecd9a6");
        Text(new Rect(r.x - 20, r.yMax + 2, w + 20, 16), big.HasValue ? "Follow the X" : "Map pieces " + S.maps + "/4", 12, cream, true, TextAnchor.MiddleRight, false, false, true);
        if (!big.HasValue)
        {
            for (int i = 0; i < 4; i++)
            {
                var q = new Rect(r.x + i % 2 * w / 2 + 1, r.y + i / 2 * h / 2 + 1, w / 2 - 2, h / 2 - 2); bool own = i < S.maps; Box(q, own ? paper : Hex("#15100b88"), 4); Border(q, own ? ink : Hex("#ecd9a655"), 1, 4);
                if (own) for (int k = 0; k < 4; k++) Box(new Rect(q.x + 10 + k * 11, q.y + 24 + Mathf.Sin(k * 1.4f + i) * 9, 6, 3), UI.A(ink, .7f), 1); else Text(q, "?", 20, Hex("#ecd9a677"), true, TextAnchor.MiddleCenter);
            }
            return;
        }
        Box(r, paper, 6); Border(r, ink, 2, 6); var c = r.center; float k2 = 56 / Data.ROUT;
        void Round(float rad, Color fill, Color line) { var q = new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2); Box(q, fill, rad); Border(q, line, 1.5f, rad); }
        Round(58, Hex("#d8bd7c"), ink); Round(27 * k2, Hex("#ecd9a6"), UI.A(ink, .6f)); Box(new Rect(c.x - 3, c.y - 6, 6, 6), ink, 1);
        var me = Game.me; Vector2 P(float x, float z) { return new Vector2(c.x + x * k2, c.y + z * k2); }
        var b = P(big.Value.x, big.Value.y); var m = P(me.x, me.z);
        for (int i = 1; i < 9; i++) { var d = Vector2.Lerp(m, b, i / 9f); Box(new Rect(d.x - 1.5f, d.y - 1.5f, 3, 3), UI.A(ink, .75f), 1.5f); } // the dotted trail
        Outline(new Rect(b.x - 15, b.y - 15, 30, 30), "X", 20 + Mathf.Sin(Time.unscaledTime * 4) * 1.5f, Hex("#c8261a"), paper, 1.2f);
        Box(new Rect(m.x - 4, m.y - 4, 8, 8), ink, 4); Box(new Rect(m.x - 2.5f, m.y - 2.5f, 5, 5), Color.white, 2.5f);
    }
}
