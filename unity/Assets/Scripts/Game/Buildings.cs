using System;
using System.Collections.Generic;
using UnityEngine;
using static R;
using static Kit;

// The base buildings: every one has its own shape. Front faces +z.
public partial class Village
{
    Transform carriage, flywheel, craneArm, rope, boulder, ram; readonly List<Transform> cogs = new List<Transform>(); Transform grind;
    class Keeper { public Transform g, arm0, arm1, tool, leg0, leg1; public float speed, hit; public bool grind, climb, sniff, look; public Transform head; public float baseZ; }
    readonly List<Keeper> keepers = new List<Keeper>();

    Transform At(float x, float z) { return Sc.Group(x, 0, z); }
    Transform Box(Transform p, float w, float h, float d, Material m, float x, float y, float z) { return Sc.Box(w, h, d, m, x, y, z, p); }
    Transform Cyl(Transform p, float r1, float r2, float h, Material m, float x, float y, float z, int seg = 14) { return Sc.Cyl(r1, r2, h, m, x, y, z, p, seg); }

    // a hand tool held at the end of an arm (the hired workers use this)
    public void ToolIn(Transform arm, string kind)
    {
        var t = Sc.Group(0, -.66f, 0, arm);
        Sc.Cyl(.018f, .022f, .62f, W.beam, 0, 0, .22f, t, 8).Rot(Mathf.PI / 2, 0, 0);
        if (kind == "axe") Box(t, .035f, .19f, .11f, W.iron, 0, -.06f, .5f);
        else if (kind == "pick") // the head sits across the haft, both points curving back towards the hand
        {
            Box(t, .05f, .1f, .07f, W.iron, 0, 0, .5f);
            foreach (var s in new[] { -1, 1 }) Sc.Mesh(Geo.Cone(.033f, .22f, 8), W.iron, t).At(0, s * .14f, .47f).Rot(s > 0 ? -.3f : Mathf.PI + .3f, 0, 0);
        }
        else if (kind == "sickle")
        { // a short tang and a hooked blade lying flat, curling in towards the body so the cut is a pull
            Sc.Cyl(.032f, .028f, .07f, W.iron, 0, 0, .46f, t, 10).Rot(Mathf.PI / 2, 0, 0);
            var a = Sc.Mesh(Geo.Extrude(Hands.SickleShape(1, -1), .02f, .004f, .004f, 2).Translate(0, 0, -.01f), W.iron, t); a.At(0, 0, .47f); a.Rot(Mathf.PI / 2, 0, 0); a.Sc3(.95f, .95f, 1);
        }
        else if (kind == "shovel") { Sc.Mesh(Geo.Extrude(Hands.ShovelShape(), .018f, .005f, .005f, 2).Translate(0, 0, -.009f).RotateX(Mathf.PI / 2), W.iron, t).At(0, 0, .46f); Box(t, .12f, .03f, .03f, W.beam, 0, 0, -.09f); t.Rot(.85f, 0, 0); } // it points down from the hand, into the ground
        else Box(t, .09f, .09f, .16f, W.iron, 0, 0, .52f);
    }

    // ---------- sawmill: log platform, open timber shed, big blade, wheel that drives it
    void Sawmill()
    {
        var g = At(SAW.x, SAW.y); var beam = W.beam; var roof = Shingle("#3f7f86");
        for (float z = -1.5f; z <= 1.4f; z += .29f) Box(g, 5f, .1f, .27f, W.plank, 0, .05f, z);
        foreach (var z in new[] { -1.65f, 1.55f }) Sc.Mesh(Geo.Cylinder(.14f, .14f, 5.3f, 10).RotateZ(Mathf.PI / 2), new[] { W.barkMats[0], W.stumpTop, W.stumpTop }, g).At(0, .12f, z);
        foreach (var sx in new[] { -1, 1 })
        {
            foreach (var sz in new[] { -1, 1 }) { Box(g, .3f, 2.8f, .3f, beam, sx * 1.9f, 1.4f, sz * 1.15f); Box(g, .44f, .22f, .44f, W.stoneWall, sx * 1.9f, .2f, sz * 1.15f); Box(g, .12f, .8f, .12f, beam, sx * 1.55f, 2.35f, sz * 1.15f).Rot(0, 0, sx * .75f); }
            Box(g, .2f, .2f, 2.7f, beam, sx * 1.9f, 2.8f, 0);
        }
        for (float x = -1.6f; x <= 1.7f; x += .42f) Box(g, .38f, 1.5f, .08f, W.plank, x, .85f + rnd(-.04f, .04f), -1.2f);
        Gable(g, 0, 2.85f, 0, 2.9f, 4.2f, 1.1f, roof, 0x8a6238, true);
        // saw table with a sliding log carriage
        Box(g, 3.4f, .14f, .8f, W.plank, 0, .85f, 0); foreach (var s in new[] { -1, 1 }) Box(g, .18f, .8f, .7f, beam, s * 1.4f, .45f, 0);
        foreach (var s in new[] { -1, 1 }) Box(g, 3.4f, .05f, .07f, W.iron, 0, .94f, s * .3f);
        blade = Saw(g, .58f, .2f, 1.05f, 0);
        flywheel = Sc.Group(2.45f, .95f, .55f, g);
        Sc.Mesh(Geo.Torus(.72f, .08f, 8, 28), beam, flywheel);
        for (int i = 0; i < 4; i++) Box(flywheel, 1.44f, .09f, .07f, beam, 0, 0, 0).Rot(0, 0, i * Mathf.PI / 4);
        for (int i = 0; i < 10; i++) { float a = i / 10f * TAU; Box(flywheel, .28f, .06f, .22f, W.plank, Mathf.Cos(a) * .78f, Mathf.Sin(a) * .78f, 0).Rot(0, 0, a); }
        Box(g, 2.2f, .05f, .05f, W.black, 1.35f, 1.25f, .5f).Rot(0, 0, -.18f);
        // logs waiting, planks done, sawdust, chopping block
        LogPile(g, -3f, -.2f, 3, 1.9f, true);
        Planks(g, 2.3f, .02f, -1.3f, 9);
        foreach (var (x, z, s) in new[] { (.5f, .65f, 1f), (-.2f, .75f, .7f), (.9f, -.6f, .8f) }) Sc.Mesh(Geo.Cone(.42f, .3f, 9), Flat(0xd9b374, 1), g).At(x, .24f, z).Sc1(s);
        Stump(g, -1.9f, 1.95f);
        foreach (var s in new[] { -1, 1 }) Box(g, .1f, .9f, .1f, beam, 2.2f, .4f, 1.7f + s * .15f).Rot(s * .5f, 0, 0);
        Sc.Mesh(Geo.Cylinder(.18f, .18f, 1.4f, 12).RotateZ(Mathf.PI / 2), new[] { W.barkMats[0], W.stumpTop, W.stumpTop }, g).At(2.2f, .85f, 1.7f);
        Emblem(g, "saw", 0, 3.45f, 1.85f);
        sawSign = Board(g, "SAWMILL", 0, 2.35f, 1.9f);

        workLog = Sc.Mesh(W.logGeo, W.logMat); workLog.Vis(false); for (int i = 0; i < 3; i++) { var wp = Box(null, .9f, .07f, .3f, W.plank, 0, 0, 0); wp.Vis(false); workPlanks.Add(wp); }
        rideLog = Sc.Mesh(W.logGeo, W.logMat); ridePlank = Box(null, .9f, .07f, .3f, W.plank, 0, 0, 0);
    }

    // ---------- brickworks: stone works with a timber crane, crushing block and kiln
    void Brickworks()
    {
        var g = At(KILN.x, KILN.y); var beam = W.beam;
        Stones(g, .5f, -1.2f, 3.6f, .9f, 2f);
        Walls(g, .5f, .9f, -1.2f, 3.4f, 1.2f, 1.8f, 0xb89a78);
        Gable(g, .5f, 2.1f, -1.2f, 2.2f, 3.6f, 1f, Shingle("#8a5a30"), 0xb89a78, true);
        // kiln mouth with a brick arch, and its chimney
        var brick = Flat(0xa5482e);
        Box(g, 1.2f, .95f, .5f, brick, .9f, .47f, -.05f); Box(g, .75f, .55f, .1f, W.black, .9f, .34f, .18f);
        fire = Box(null, .6f, .4f, .1f, W.glow, KILN.x + .9f, .3f, KILN.y + .24f);
        for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI; Box(g, .24f, .16f, .2f, brick, .9f + Mathf.Cos(a) * .48f, .6f + Mathf.Sin(a) * .35f, .2f).Rot(0, 0, a); }
        Chimney(g, 1.8f, .9f, -1.7f, 2.8f);
        // blue porch roof over the door side
        ArchDoor(g, -.5f, -.22f, .7f, 1.3f);
        Gable(g, -.5f, 1.75f, .05f, 1.2f, .7f, .5f, Shingle("#2f62b0"), 0xb89a78);
        // crane: mast, arm with counterweight, cogs, and the hammer stone on its rope
        Box(g, .26f, 4.2f, .26f, beam, -2.4f, 2.1f, -.9f);
        foreach (var k in new[] { -1, 1 }) Box(g, .14f, 2.4f, .14f, beam, -2.4f + k * .5f, 1f, -.9f).Rot(0, 0, k * .4f);
        craneArm = Sc.Group(-2.4f, 4.15f, -.9f, g);
        var arm = Sc.Group(0, 0, 0, craneArm); arm.RotY(-Mathf.Atan2(.9f, .8f));
        Box(arm, 2.2f, .2f, .2f, beam, .6f, 0, 0); Box(arm, .5f, .5f, .4f, W.stoneWall, -.55f, -.05f, 0);
        cogs.Add(Cog(g, .34f, -2.4f, 3.45f, -.7f)); cogs.Add(Cog(g, .22f, -1.93f, 3.2f, -.7f));
        rope = Box(null, .04f, 1, .04f, W.leather, 0, 0, 0);
        boulder = Sc.Mesh(Geo.Dodecahedron(.42f), Flat(0x8d877c, .98f)); ram = Box(null, .3f, .14f, .3f, W.iron, 0, 0, 0);
        // press table and finished stock
        Box(g, 1.4f, .14f, .9f, W.stoneWall, -1.6f, .78f, 0); foreach (var s in new[] { -1, 1 }) Box(g, .16f, .75f, .8f, beam, -1.6f + s * .55f, .37f, 0);
        Box(g, 2f, .07f, .8f, W.plank, 2.9f, .035f, .7f);
        Sc.Mesh(Geo.Dodecahedron(.35f), Flat(0x827d75, .98f), g).At(-3.1f, .25f, .4f); Sc.Mesh(Geo.Dodecahedron(.25f), Flat(0x9a958b, .98f), g).At(-2.7f, .18f, .9f);
        Barrel(g, 2.7f, -.9f, .9f);
        Emblem(g, "kiln", .9f, 2.7f, .4f);
        kilnSign = Board(g, "BRICKWORKS", .9f, 1.85f, .4f, .7f);
        CraneAt(0);
    }

    // hang the stone on its rope; drop 0 = raised, 1 = resting on the press
    void CraneAt(float drop)
    {
        float sway = drop > 0 ? 0 : Mathf.Sin(Game.clock * 1.3f) * .07f;
        float x = KILN.x - 1.6f + sway, z = KILN.y, top = 4.1f, y = Mathf.Lerp(2.5f, 1.3f, drop);
        rope.At(x - sway / 2, (top + y) / 2, z); rope.Sc3(1, top - y, 1);
        boulder.At(x, y, z); ram.At(x, y + .42f, z);
    }

    // ---------- house builder: a house going up, open rafters and a hoist
    void Builder()
    {
        var g = At(HB.x, HB.y); var beam = W.beam;
        Stones(g, 0, -1f, 4f, .5f, 2.2f);
        Walls(g, -.9f, .5f, -1f, 2.1f, 1.9f, 2f, 0xe6d3ac);
        Window(g, -.9f, 1.5f, .06f);
        // the half finished wing: studs, bare rafters and a few tiles
        foreach (var x in new[] { .35f, 1.15f, 1.95f }) foreach (var z in new[] { -2f, 0f }) Box(g, .14f, 1.9f, .14f, beam, x, 1.45f, z);
        foreach (var z in new[] { -2f, 0f }) Box(g, 1.75f, .13f, .13f, beam, 1.15f, 2.4f, z);
        foreach (var x in new[] { -1.9f, -.9f, .1f, 1.1f, 2f }) foreach (var k in new[] { -1, 1 }) Box(g, .1f, .1f, 1.55f, beam, x, 2.9f, -1f + k * .62f).Rot(k * .7f, 0, 0);
        Cyl(g, .07f, .07f, 4.2f, beam, .05f, 3.4f, -1f, 8).Rot(0, 0, Mathf.PI / 2);
        Box(g, 2.1f, .09f, 1.6f, Shingle("#c4472c"), -.95f, 2.92f, -.37f).Rot(.7f, 0, 0);
        Box(g, 2.1f, .09f, 1.6f, Shingle("#c4472c"), -.95f, 2.92f, -1.63f).Rot(-.7f, 0, 0);
        // ladder, hoist, bench with a model house
        foreach (var k in new[] { -1, 1 }) Box(g, .07f, 2.9f, .07f, beam, 1.5f + k * .24f, 1.35f, .5f).Rot(-.32f, 0, 0);
        for (int i = 0; i < 8; i++) Box(g, .5f, .05f, .05f, beam, 1.5f, .25f + i * .33f, .95f - i * .11f);
        Box(g, .16f, 3.9f, .16f, beam, 2.45f, 1.95f, -.4f); Box(g, 1.1f, .12f, .12f, beam, 2.05f, 3.85f, -.4f); Box(g, .025f, 1.5f, .025f, W.leather, 1.6f, 3.1f, -.4f); Box(g, .5f, .2f, .3f, W.plank, 1.6f, 2.3f, -.4f);
        Box(g, 1.7f, .12f, .85f, W.plank, -.7f, .9f, .8f); foreach (var s in new[] { -1, 1 }) Box(g, .12f, .85f, .7f, beam, -.7f + s * .7f, .43f, .8f);
        Box(g, .5f, .26f, .36f, W.linen, -.8f, 1.09f, .8f); Gable(Sc.Group(-.8f, 1.22f, .8f, g), 0, 0, 0, .26f, .2f, .18f, Flat(0xc4472c), 0xe6d3ac).Sc1(1);
        Planks(g, 2.5f, 0, .9f, 8);
        for (int i = 0; i < 14; i++) Box(g, .3f, .14f, .16f, Flat(0xa5482e), -2.7f + (i % 4) * .32f, .08f + (i / 4) * .15f, .5f + (i / 4) % 2 * .05f);
        Emblem(g, "house", -.9f, 3.05f, .5f);
        houseSign = Board(g, "HOUSE BUILDER", -.7f, .45f, 1.3f, .65f);
    }

    // ---------- blacksmith: purple slate, dormer tower, open furnace under a lean-to
    void Forge()
    {
        var g = At(14, 10); g.Sc1(1.2f); var beam = W.beam; var roof = Shingle("#56365a");
        Stones(g, 0, -1.3f, 3.4f, .6f, 2.2f);
        Walls(g, 0, .6f, -1.3f, 3.2f, 1.7f, 2f, 0xe4d2b4);
        Gable(g, 0, 2.3f, -1.3f, 2f, 3.3f, 1.3f, roof, 0xe4d2b4, true);
        Walls(g, 0, 2.9f, -.9f, 1.3f, 1.1f, 1f, 0xe4d2b4); Window(g, 0, 3.5f, -.37f, 0x8a3a22);
        Hip(g, 0, 4f, -.9f, 1.7f, 1.4f, .7f, roof);
        ArchDoor(g, .55f, -.27f, .75f, 1.45f); Window(g, -.8f, 1.45f, -.27f, 0x8a3a22);
        Chimney(g, -1.2f, 2.4f, -1.9f, 1.8f);
        // furnace lean-to
        Box(g, 1.3f, 1.2f, 1f, W.stoneWall, 2.35f, .6f, -1.2f); Box(g, .75f, .5f, .08f, W.black, 2.35f, .75f, -.68f); Box(g, .6f, .34f, .1f, W.glow, 2.35f, .66f, -.66f);
        Box(g, .9f, .4f, .8f, W.stoneWall, 2.35f, 1.4f, -1.3f); Box(g, .45f, 1.8f, .45f, W.stoneWall, 2.35f, 2.4f, -1.45f);
        foreach (var z in new[] { -1.8f, .1f }) Box(g, .16f, 2.1f, .16f, beam, 3.15f, 1.05f, z);
        Box(g, 1.9f, .1f, 2.5f, Shingle("#7a4a30"), 2.5f, 2.2f, -.8f).Rot(0, 0, -.22f);
        // anvil, quench barrel, grindstone
        Cyl(g, .24f, .3f, .5f, beam, 1.7f, .25f, .4f); Box(g, .62f, .18f, .3f, W.iron, 1.7f, .68f, .4f); Box(g, .24f, .12f, .2f, W.iron, 1.7f, .55f, .4f); Sc.Mesh(Geo.Cone(.09f, .26f, 8), W.iron, g).At(2.14f, .68f, .4f).Rot(0, 0, -Mathf.PI / 2);
        Barrel(g, 2.8f, .5f, .85f);
        Box(g, .7f, .1f, .4f, W.plank, -1.5f, .7f, .3f); foreach (var s in new[] { -1, 1 }) Box(g, .09f, .7f, .35f, beam, -1.5f + s * .28f, .35f, .3f);
        Sc.Mesh(Geo.Cylinder(.3f, .3f, .1f, 20).RotateX(Mathf.PI / 2), W.stoneWall, g).At(-1.5f, 1f, .3f);
        Emblem(g, "forge", 0, 2.55f, .15f);
        Board(g, "FORGE", -.55f, 1.95f, .15f, .62f);
    }

    // ---------- jeweller: tall curved blue roof, crystal lamps and a window display
    void Jeweller()
    {
        var g = At(GEM.x, GEM.y); var beam = W.beam; var roof = Shingle("#2f5fae");
        Stones(g, 0, -2.2f, 4.2f, .5f, 2f);
        Walls(g, 0, .5f, -2.2f, 3.8f, 2f, 1.8f, 0xd9c6d8);
        // two stacked gables make the swooping roof
        Gable(g, -.5f, 2.5f, -2.2f, 2.6f, 2f, 1.9f, roof, 0xd9c6d8);
        Gable(g, -.5f, 3.6f, -2.2f, 1.2f, 1.6f, 1.7f, roof, 0xd9c6d8);
        Gable(g, 1.25f, 2.45f, -2.1f, 1.6f, 1.7f, 1f, roof, 0xd9c6d8);
        Window(g, -.5f, 3.2f, -1.14f, 0, .9f);
        Sc.Mesh(Geo.Torus(.17f, .045f, 8, 20, Mathf.PI * 1.35f), W.gold, g).At(-.5f, 5.65f, -.85f).Rot(0, 0, 1.3f);
        // open front with a velvet counter
        Box(g, 3.5f, 1.7f, .08f, Flat(0x2a1a4a, .9f), 0, 1.55f, -1.25f);
        Box(g, 3.4f, .1f, .9f, W.plank, 0, .95f, .5f); Box(g, 3.3f, .02f, .75f, M.Std(map: Tex.Cloth("#2a1a4a")), 0, 1.01f, .5f);
        foreach (var s in new[] { -1, 1 }) { Box(g, .14f, .95f, .8f, beam, s * 1.55f, .47f, .5f); Box(g, .16f, 2.3f, .16f, beam, s * 1.85f, 1.15f, .1f); }
        Box(g, 3.9f, .09f, 1.6f, roof, 0, 2.45f, -.55f).Rot(.2f, 0, 0);
        foreach (var s in new[] { -1, 1 })
        {
            Box(g, .3f, 1.3f, .3f, W.stoneWall, s * 2.35f, .65f, .1f); Box(g, .42f, .14f, .42f, beam, s * 2.35f, 1.36f, .1f);
            Crystal(g, s * 2.35f, 1.4f, .1f, .24f, s < 0 ? 0x46d8ff : 0xc478ff);
        }
        Emblem(g, "gem", 1.3f, 3f, -1.1f);
        gemSign = Board(g, "JEWELLER", 0, 2.85f, .35f);
    }

    // ---------- gem cutter: round stone tower with a copper spire and a grinding wheel
    void Cutter()
    {
        var g = At(CUT.x, CUT.y); var beam = W.beam;
        Cyl(g, 1.35f, 1.5f, 2.6f, W.stoneWall, 0, 1.3f, -1.2f, 12);
        Cyl(g, 1.55f, 1.55f, .16f, beam, 0, 2.66f, -1.2f, 12);
        Cyl(g, 1.2f, 1.2f, .8f, Plaster(0xd7e0d4), 0, 3.1f, -1.2f, 12);
        for (int i = 0; i < 12; i++) { float a = i / 12f * TAU; Box(g, .1f, .8f, .1f, beam, Mathf.Sin(a) * 1.2f, 3.1f, -1.2f + Mathf.Cos(a) * 1.2f); }
        Sc.Mesh(Geo.Cylinder(.05f, 1.75f, 2f, 12), Shingle("#2f8f76"), g).At(0, 4.5f, -1.2f);
        Crystal(g, 0, 5.4f, -1.2f, .22f, 0x2fe07a);
        Window(g, 0, 3.1f, .02f, 0, .8f); ArchDoor(g, -.55f, .26f, .7f, 1.35f); Window(g, .7f, 1.6f, .2f, 0, .8f);
        foreach (var (x, z, s, c) in new[] { (-1.9f, -.6f, .35f, 0x2fe07a), (1.85f, -.9f, .45f, 0x46d8ff), (2.1f, -.1f, .22f, 0xff4f6d) }) { Sc.Mesh(Geo.Dodecahedron(s), Flat(0x77736c, .98f), g).At(x, s * .4f, z); Crystal(g, x, s * .7f, z, s * .6f, c); }
        // cutting bench
        Box(g, 2f, .12f, .8f, W.plank, .5f, .85f, 1f); foreach (var s in new[] { -1, 1 }) Box(g, .12f, .82f, .65f, beam, .5f + s * .85f, .42f, 1f);
        grind = Sc.Group(1f, 1.2f, 1f, g); Sc.Mesh(Geo.Cylinder(.3f, .3f, .1f, 20).RotateX(Mathf.PI / 2), W.stoneWall, grind); Box(grind, .5f, .05f, .12f, W.iron, 0, 0, 0);
        foreach (var (dx, c) in new[] { (-.2f, 0x2fe07a), (.35f, 0xdff6ff) }) Sc.Mesh(Geo.Octahedron(.14f), M.Std(c, emissive: c, emissiveIntensity: .5f, metal: .2f, rough: .1f), g).At(dx, 1.06f, 1f);
        Emblem(g, "cut", 0, 2.65f, .34f);
        Board(g, "GEM CUTTER", 0, 1.9f, .45f, .65f);
    }

    // ---------- carve bench: a sculptor's log cabin with a mossy roof and stone blocks
    void Carver()
    {
        var g = At(CARVE.x, CARVE.y); var beam = W.beam; var bark = new[] { W.barkMats[0], W.stumpTop, W.stumpTop };
        for (int i = 0; i < 7; i++)
        {
            float y = .16f + i * .3f;
            foreach (var z in new[] { -2.2f, -.6f }) Sc.Mesh(Geo.Cylinder(.17f, .17f, 3.4f, 10).RotateZ(Mathf.PI / 2), bark, g).At(0, y, z);
            foreach (var x in new[] { -1.45f, 1.45f }) Sc.Mesh(Geo.Cylinder(.17f, .17f, 2f, 10).RotateX(Mathf.PI / 2), bark, g).At(x, y + .14f, -1.4f);
        }
        Gable(g, 0, 2.15f, -1.4f, 3f, 1.9f, 1.4f, Shingle("#54702e"), 0x9a7650);
        ArchDoor(g, -.6f, -.4f, .7f, 1.35f); Window(g, .65f, 1.35f, -.4f, 0x7a4a24);
        Box(g, 2.4f, .12f, .9f, W.plank, 0, .9f, .4f); foreach (var s in new[] { -1, 1 }) Box(g, .14f, .9f, .7f, beam, s * 1f, .45f, .4f);
        var marble = Flat(0xcac6bc, .6f);
        Cyl(g, .2f, .24f, .5f, marble, -.5f, 1.2f, .4f, 9); Sc.Ball(.18f, marble, -.5f, 1.6f, .4f, g); Box(g, .34f, .34f, .34f, W.stoneWall, .55f, 1.13f, .4f).RotY(.6f);
        Box(g, .06f, .5f, .06f, beam, .1f, .99f, .5f).Rot(0, 0, 1.4f); Box(g, .2f, .1f, .12f, W.iron, .35f, 1.03f, .5f);
        Box(g, .6f, 1.1f, .6f, marble, -2.3f, .55f, .1f).RotY(.3f); Sc.Ball(.26f, marble, -2.3f, 1.3f, .1f, g);
        Box(g, .55f, .4f, .5f, W.stoneWall, -1.9f, .2f, .9f).RotY(-.4f);
        Emblem(g, "carve", 0, 2.75f, -.02f);
        Board(g, "CARVE BENCH", 0, 2.1f, .02f, .7f);
        CarvingTable(new Vector2(CARVE.x + 3.4f, CARVE.y + .8f));
    }

    // ---------- gambling house: red lacquer, curled gold corners and a lantern tower
    void Gambling()
    {
        var G = new Vector2(12, -26);
        var g = At(G.x, G.y); var beam = W.beam; var lacquer = Flat(0x9a2a22, .45f); var roof = Shingle("#8e2a26"); var cream = 0xead9b8;
        Stones(g, 0, -2.8f, 4f, .5f, 2.4f); for (int i = 0; i < 3; i++) Box(g, 1.3f, .14f, .3f, W.stoneWall, 0, .07f + i * .14f, -1.05f - i * .28f);
        Box(g, 3f, 1.7f, 1.7f, Plaster(cream), 0, 1.35f, -2.9f); Box(g, 1f, 1.4f, .08f, W.black, 0, 1.2f, -2.02f);
        foreach (var x in new[] { -1.6f, -.65f, .65f, 1.6f }) { Cyl(g, .12f, .14f, 1.9f, lacquer, x, 1.45f, -1.85f, 12); Cyl(g, .2f, .22f, .18f, W.gold, x, .6f, -1.85f, 12); }
        Hip(g, 0, 2.4f, -2.7f, 4.4f, 3f, .8f, roof, .45f);
        Box(g, 2.2f, 1f, 1.3f, Plaster(cream), 0, 3.5f, -2.8f); foreach (var x in new[] { -1.05f, 0, 1.05f }) Box(g, .14f, 1f, .1f, lacquer, x, 3.5f, -2.12f);
        foreach (var x in new[] { -.52f, .52f }) Window(g, x, 3.5f, -2.12f, 0, .85f);
        Hip(g, 0, 4f, -2.8f, 3.1f, 2.2f, 1f, roof, .1f);
        Sc.Ball(.16f, W.gold, 0, 5.1f, -2.8f, g);
        foreach (var s in new[] { -1, 1 }) { Box(g, .02f, .4f, .02f, W.black, s * 1.9f, 2.2f, -1.4f); Sc.Ball(.2f, M.Std(0xff5a2a, emissive: 0xc02a10, emissiveIntensity: .8f), s * 1.9f, 1.85f, -1.4f, g, 1, 1.2f, 1); }
        // the table: green felt, dice and chips
        Cyl(g, .9f, 1.0f, .08f, M.Std(0x1d6b3a, Tex.Cloth("#1d6b3a")), 0, .92f, 0); Cyl(g, .1f, .14f, .9f, beam, 0, .45f, 0);
        Cyl(g, .95f, .95f, .1f, W.plank, 0, .86f, 0); Cyl(g, .4f, .5f, .08f, beam, 0, .04f, 0);
        foreach (var (dx, dz, c) in new[] { (-.4f, .1f, 0xd8452f), (-.44f, .12f, 0xf2c230), (.35f, -.3f, 0xf2c230), (.45f, .2f, 0x2a6ad8) }) Cyl(g, .1f, .1f, .04f, Flat(c, .5f), dx, 1.0f + (dx < -.42f ? .04f : 0), dz, 12);
        Box(g, .16f, .16f, .16f, W.linen, .1f, 1.04f, .1f).RotY(.5f); Box(g, .16f, .16f, .16f, W.linen, -.1f, 1.04f, -.15f).RotY(1.1f);
        Emblem(g, "gamble", 0, 2.95f, -1.05f);
        Board(g, "GAMBLING", 0, 2.15f, -1.15f, .7f);
        STATIONS.Add(new Station { id = "gamble", x = G.x, z = G.y + 1.8f, r = 3.2f, n = "Gambling table" });
    }

    // ---------- gear: an outfitter's shop with a striped awning and dressed stands
    void Gear()
    {
        var P = new Vector2(-14, 9);
        var g = At(P.x, P.y); g.Sc1(1.2f); var beam = W.beam; var cream = 0xd8c9a8;
        Stones(g, 0, -1.7f, 3.6f, .4f, 1.8f);
        Walls(g, 0, .4f, -1.7f, 3.4f, 2.2f, 1.6f, cream);
        Box(g, 3.7f, .14f, 1.9f, beam, 0, 2.66f, -1.7f);
        Walls(g, 0, 2.7f, -1.75f, 2.6f, .9f, 1.3f, cream);
        Gable(g, 0, 3.6f, -1.75f, 2.6f, 1.4f, 1.3f, Shingle("#c9762a"), cream);
        Window(g, 0, 3.15f, -1.08f, 0x2f5a44, .8f);
        Box(g, 2.5f, 1.6f, .08f, W.black, 0, 1.2f, -.9f);
        Awning(g, 0, 2.35f, -.9f, 3.2f, Flat(0xa02a22), Flat(0xe8ddc4));
        foreach (var (dx, shirt, cap) in new[] { (-.85f, W.plaidRed, 0xd8452f), (.85f, W.plaidGreen, 0xf2c230) })
        {
            Cyl(g, .04f, .04f, 1.1f, beam, dx, .55f, -.3f, 8); Box(g, .62f, .7f, .32f, shirt, dx, 1.35f, -.3f);
            Sc.Ball(.17f, W.linen, dx, 1.88f, -.3f, g); Cyl(g, .14f, .2f, .14f, Flat(cap, .5f), dx, 2.05f, -.3f);
            foreach (var s in new[] { -1, 1 }) Box(g, .18f, .16f, .28f, W.leather, dx + s * .14f, .09f, .35f);
        }
        Crate(g, -2.1f, 0, -.9f); Barrel(g, 2.1f, -.9f, .9f);
        Emblem(g, "gear", 0, 4.3f, -.8f);
        Board(g, "GEAR", 0, 2.75f, -.02f, .65f);
        STATIONS.Add(new Station { id = "gear", x = P.x, z = P.y + 2, r = 2.6f, n = "Gear" });
    }

    // ---------- the 8 homes, in three styles. Each part pops in on its own when the house is built
    void Home(House h, int style, int hi)
    {
        var g = h.g; var beam = W.beam;
        Func<Transform> part = () => { var q = Sc.Group(0, 0, 0, g); h.parts.Add(q); return q; };
        int cream = style == 1 ? 0xf2ead8 : 0xe6c99a;
        var roof = Shingle(style == 0 ? "#c4432c" : style == 1 ? "#2f9a94" : "#d8822c");
        var f = part(); Stones(f, 0, 0, 3.3f, .5f, 2.7f); Box(f, 1.1f, .14f, .4f, W.stoneWall, 0, .07f, 1.5f);
        var w = part(); Walls(w, 0, .5f, 0, 3f, 1.7f, 2.4f, cream);
        if (style == 0)
        {
            // red tiles, tall front gable and a low side wing
            Gable(part(), -.25f, 2.2f, 0, 2.5f, 2.5f, 1.8f, roof, cream);
            Gable(part(), .95f, 2.2f, -.2f, 1.6f, 1.4f, .9f, roof, cream, true);
            var a = part(); Window(a, -.25f, 2.85f, 1.24f, 0, .7f);
            Chimney(part(), 1.2f, 2.3f, -.75f, 1.6f);
        }
        else if (style == 1)
        {
            // teal two storey house with a jettied upper floor and balcony
            var up = part(); Box(up, 3.4f, .16f, 2.8f, beam, 0, 2.27f, 0); Walls(up, 0, 2.35f, -.1f, 3.1f, 1.2f, 2.4f, cream);
            foreach (var x in new[] { -.8f, .8f }) Window(up, x, 2.95f, 1.13f, 0x7a4a24, .85f);
            Gable(part(), 0, 3.55f, -.1f, 2.6f, 3.1f, 1.35f, roof, cream, true);
            var rail = part(); for (float x = -1.6f; x <= 1.65f; x += .32f) Box(rail, .06f, .45f, .06f, beam, x, 2.57f, 1.34f); Box(rail, 3.4f, .08f, .1f, beam, 0, 2.82f, 1.34f);
            Chimney(part(), -1.1f, 3.6f, -.8f, 1.2f);
        }
        else
        {
            // orange twin gables with a raised middle chimney block
            var a = part(); Gable(a, -.82f, 2.2f, 0, 1.5f, 2.4f, 1.35f, roof, cream); Window(a, -.82f, 2.65f, 1.24f, 0, .65f);
            var b = part(); Gable(b, .82f, 2.2f, -.1f, 1.5f, 2.2f, 1.35f, roof, cream); Window(b, .82f, 2.65f, 1.04f, 0, .65f);
            var t = part(); Box(t, .7f, 2.1f, .9f, W.stoneWall, 0, 3f, -.6f); Box(t, .85f, .14f, 1.05f, beam, 0, 4.1f, -.6f); foreach (var x in new[] { -.16f, .16f }) Cyl(t, .09f, .11f, .34f, Flat(0x8a4a30), x, 4.3f, -.6f, 8);
        }
        var front = part(); ArchFrame(front);
        var door = Sc.Group(-.45f, 0, 1.3f, g); Box(door, .9f, 1.5f, .08f, W.plank, .45f, 1.25f, 0); foreach (var x in new[] { .2f, .45f, .7f }) Box(door, .03f, 1.5f, .1f, beam, x, 1.25f, 0); Box(door, .07f, .07f, .07f, W.gold, .76f, 1.2f, .08f);
        h.parts.Add(door); h.door = door;
        var shutter = new[] { 0x3f6b52, 0x8a3a22, 0x2f4f7a }[hi % 3];
        foreach (var sx in new[] { -1, 1 })
        {
            var win = part(); Window(win, sx * .98f, 1.45f, 1.25f, shutter, .9f);
            Box(win, .56f, .14f, .18f, W.plank, sx * .98f, 1.0f, 1.34f); for (int k = 0; k < 5; k++) Sc.Ball(.05f, Flat(new[] { 0xd8452f, 0xf2c230, 0xf4efe2, 0xff8aa8 }[(k + hi) % 4], .6f), sx * .98f - .2f + k * .1f, 1.1f, 1.36f, win);
        }
        var yard = part(); if (hi % 3 == 0) Barrel(yard, 1.75f, 1.1f, .75f); else if (hi % 3 == 1) { Crate(yard, 1.8f, 0, .9f, .45f); Crate(yard, 1.75f, .45f, .9f, .32f); } else LogPile(yard, 1.8f, .2f, 2, 1f, true);
    }
    void ArchFrame(Transform p)
    {
        for (int i = 0; i <= 6; i++) { float a = i / 6f * Mathf.PI; Box(p, .22f, .16f, .14f, W.stoneWall, Mathf.Cos(a) * .55f, 2.02f + Mathf.Sin(a) * .2f, 1.3f).Rot(0, 0, a); }
        foreach (var k in new[] { -1, 1 }) Box(p, .14f, 1.55f, .14f, W.stoneWall, k * .55f, 1.25f, 1.3f);
    }

    // ---------- the two sellers out in the realms: a lumberjack and a miner who keep working
    void Sellers()
    {
        foreach (var (list, mine) in new[] { (W.dWood, false), (W.dMine, true) })
        {
            var root = Sc.Group(); list.Add(root);
            var p = W.Person(mine ? W.linen : W.plaidRed, mine ? "helmet" : "beanie"); p.SetParent(root, false); p.At(0, 0, -4.45f);
            var arms = new List<Transform>(); foreach (Transform c in p) if (c.name == "g" && Mathf.Abs(c.localPosition.y - 1.43f) < .01f) arms.Add(c);
            // braces, beard and gloves
            foreach (var s in new[] { -1, 1 }) Box(p, .06f, .56f, .04f, mine ? W.leather : W.black, s * .11f, 1.24f, .17f);
            if (!mine) Sc.Ball(.1f, W.hair, 0, 1.62f, .08f, p, 1.1f, 1.2f, .7f);
            if (!mine)
            {   // Ripper the jack: broad chest, boulder shoulders and thick arms
                Sc.Ball(.27f, W.plaidRed, 0, 1.22f, 0, p, 1.3f, .95f, .8f);
                foreach (var s in new[] { -1, 1 }) { Sc.Ball(.14f, W.plaidRed, s * .31f, 1.46f, 0, p); arms[s < 0 ? 0 : 1].Sc3(1.45f, 1, 1.45f); }
                p.Sc1(1.12f);
                Label.Make("Ripper the jack", p, new Vector3(0, 2.2f, 0), .55f);
            }
            else
            {   // Rocky the dwarf: short and stout with a big red beard
                var red = Kit.Flat(0xb5521d, .9f); var redD = Kit.Flat(0x8f3e14, .9f);
                Sc.Ball(.125f, red, 0, 1.6f, .085f, p, 1.2f, 1.25f, .75f); Sc.Ball(.075f, redD, 0, 1.45f, .1f, p, .9f, 1.7f, .6f);                          // a neat full beard with a pointed tuft
                foreach (var sd in new[] { -1, 1 }) { Box(p, .09f, .03f, .03f, red, sd * .05f, 1.7f, .14f).Rot(0, 0, sd * -.15f); Box(p, .06f, .035f, .03f, red, sd * .045f, 1.66f, .15f).Rot(0, 0, sd * .35f); }   // brows and moustache
                Sc.Ball(.035f, W.skin, 0, 1.69f, .15f, p, 1, 1.1f, 1);                                                                                  // round nose
                p.Sc3(1.15f, .78f, 1.15f);
                Label.Make("Rocky", p, new Vector3(0, 2.4f, 0), .55f);
            }
            var tool = Sc.Group(0, -.66f, 0, arms[1]);
            if (mine) tool.Vis(false);
            Cyl(tool, .022f, .026f, .7f, W.beam, 0, 0, .26f, 8).Rot(Mathf.PI / 2, 0, 0);
            if (mine) { var a = Sc.Mesh(Geo.Torus(.22f, .03f, 8, 20, 2.2f), W.iron, tool); a.At(0, 0, .36f); a.Rot(0, -Mathf.PI / 2, -1.1f); }
            else Box(tool, .045f, .24f, .15f, W.iron, 0, -.08f, .58f);
            // what they work on, on the counter in front of them
            if (mine) { for (int i = 0; i < 3; i++) Sc.Mesh(Geo.Dodecahedron(.34f), W.stoneWall, root).At(1.2f + i * .6f, .24f * (i + 1) - .27f, -4.45f).Sc3(1, .8f, 1); }   // three rocks for Rocky to climb
            else Sc.Mesh(Geo.Cylinder(.17f, .17f, .34f, 12), new[] { W.barkMats[0], W.stumpTop, W.stumpTop }, root).At(.3f, 1.17f, -3.55f);
            keepers.Add(new Keeper { g = p, arm0 = arms[0], arm1 = arms[1], leg0 = p.GetChild(0), leg1 = p.GetChild(1), speed = mine ? 3.6f : 3f, hit = mine ? .96f : .94f, climb = mine });
        }
        HerbSeller(); IsleSeller();
    }

    // Esco behind the bar of Esco's Bar (the herb hut): a stocky man with thick dark wavy hair, a big moustache, heavy brows and an open white collar under a brown jacket.
    // Three lines of crushed herbs lie on the bar (green, blue, white) and he leans down to smell one after another, forever.
    void HerbSeller()
    {
        var root = Sc.Group(); W.dHerb.Add(root);
        var jacket = M.Std(map: Tex.Cloth("#7a6552")); var shirt = M.Std(0xf2efe6, rough: .8f); var hairM = M.Std(0x1c120c, rough: .9f); var skin = W.skin;
        var p = W.Person(jacket, "none"); p.SetParent(root, false); float baseZ = -4.5f; p.At(0, 0, baseZ); p.Sc3(1.08f, 1f, 1.08f);
        var arms = new List<Transform>(); Transform head = null;
        foreach (Transform c in p) { if (c.name == "g" && Mathf.Abs(c.localPosition.y - 1.43f) < .01f) arms.Add(c); if (Mathf.Abs(c.localPosition.y - 1.73f) < .01f) head = c; }
        // open collar: a white shirt front with a skin V, lapels and a collar
        Box(p, .2f, .5f, .03f, shirt, 0, 1.17f, .165f); Box(p, .09f, .22f, .035f, skin, 0, 1.36f, .17f).Rot(0, 0, 0);
        foreach (var sd in new[] { -1, 1 })
        {
            Box(p, .1f, .3f, .035f, jacket, sd * .13f, 1.2f, .17f).Rot(0, 0, sd * .12f);
            Box(p, .1f, .06f, .04f, shirt, sd * .08f, 1.5f, .15f).Rot(0, 0, sd * -.5f);
        }
        // a brand new head, built bigger so the face reads: full round face, heavy-lidded eyes under thick brows, broad nose, a big thick moustache and dark wavy hair
        head.gameObject.SetActive(false);
        var h = Sc.Group(0, 1.75f, 0, p); h.Sc1(1.35f); head = h;
        var skinD = M.Std(0xb98a68, rough: .9f); var white = M.Std(0xf4f4f0, rough: .5f); var dark = M.Std(0x120c08, rough: .5f); var lip = M.Std(0x8a4a3c, rough: .7f);
        Sc.Ball(.13f, skin, 0, 0, 0, h, 1.0f, 1.12f, 1.0f); Sc.Ball(.12f, skin, 0, -.06f, .015f, h, 1.04f, .8f, .96f);                               // skull and a full jaw
        foreach (var sd in new[] { -1, 1 })
        {
            Sc.Ball(.058f, skin, sd * .085f, -.045f, .07f, h, 1, 1, .8f); Sc.Ball(.03f, skin, sd * .13f, -.005f, 0, h, .5f, 1, .8f);                  // cheeks and ears
            Sc.Ball(.027f, white, sd * .05f, .02f, .108f, h, 1.25f, .75f, .5f); Sc.Ball(.015f, dark, sd * .05f, .02f, .124f, h, 1, 1, .5f);            // eyes
            Box(h, .075f, .03f, .035f, skin, sd * .05f, .04f, .113f);                                                                                 // heavy upper lids
            Box(h, .08f, .024f, .03f, hairM, sd * .054f, .068f, .112f).Rot(0, 0, sd * -.14f);                                                        // thick dark brows
            Box(h, .035f, .1f, .04f, hairM, sd * .122f, -.005f, .05f);                                                                                // sideburns
            Box(h, .05f, .05f, .03f, hairM, sd * .07f, -.07f, .118f).Rot(0, 0, sd * .5f);                                                            // moustache wings
            Box(h, .03f, .06f, .028f, hairM, sd * .085f, -.09f, .108f);                                                                              // drooping ends
            Sc.Ball(.007f, dark, sd * .015f, -.043f, .15f, h);                                                                                         // nostrils
        }
        Sc.Ball(.033f, skin, 0, -.012f, .125f, h, 1, 1.35f, 1.1f); Sc.Ball(.03f, skinD, 0, -.04f, .14f, h, 1.25f, .9f, 1);                          // broad nose
        Box(h, .15f, .045f, .03f, hairM, 0, -.064f, .128f); Box(h, .07f, .012f, .02f, lip, 0, -.1f, .122f);                                           // the big moustache over a small mouth
        Sc.Mesh(Geo.Sphere(.145f, 24, 12, 0, TAU, 0, Mathf.PI * .6f), hairM, h).At(0, .02f, -.02f).Rot(-.3f, 0, 0).Sc3(1.06f, 1.06f, 1.1f);               // thick dark hair, pushed back off the forehead
        Sc.Ball(.12f, hairM, 0, -.01f, -.07f, h, 1.05f, 1.1f, .9f);
        foreach (var fx_ in new[] { -.09f, -.03f, .03f, .09f }) Sc.Ball(.045f, hairM, fx_, .1f - Mathf.Abs(fx_) * .3f, .085f, h, 1.3f, .6f, 1);       // wavy fringe above the brows
        // three lines of crushed herbs along the bar: green, blue and white
        var line = new[] { M.Std(0x5fd04a, emissive: 0x1a5a10, rough: .9f), M.Std(0x4aa8ff, emissive: 0x104a90, rough: .9f), M.Std(0xf4f4ee, emissive: 0x505050, rough: .9f) };
        for (int i = 0; i < 3; i++)
        {
            float x = -.7f + i * .7f;
            Box(root, .46f, .014f, .035f, line[i], x, .99f, -3.5f);   // runs left to right, the way he slides along it
            for (int k = 0; k < 7; k++) Sc.Ball(.012f, line[i], x + rnd(-.25f, .25f), .985f, -3.5f + rnd(-.05f, .05f), root);
        }
        keepers.Add(new Keeper { g = p, arm0 = arms[0], arm1 = arms[1], head = head, sniff = true, baseZ = baseZ });
    }

    // Coral, who buys treasure on the Lost Isles: a tanned old sailor with a headscarf, white braids and gold earrings
    void IsleSeller()
    {
        var root = Sc.Group(); W.dIsle.Add(root); var gold = Kit.Flat(0xffcf4a, .25f, .8f); var scarf = Kit.Flat(0xd8432e); var white = Kit.Flat(0xf2ede2, .9f); var tan = M.Std(0xb5794e, rough: .85f); var dark = Kit.Flat(0x1a120c, .4f);
        var p = W.Person(M.Std(map: Tex.Cloth("#2f8a94")), "none"); p.SetParent(root, false); p.At(0, 0, -4.45f); var arms = new List<Transform>(); Transform old = null;
        foreach (Transform c in p) { if (c.name == "g" && Mathf.Abs(c.localPosition.y - 1.43f) < .01f) arms.Add(c); if (Mathf.Abs(c.localPosition.y - 1.73f) < .01f) old = c; }
        if (old != null) old.gameObject.SetActive(false);
        var h = Sc.Group(0, 1.75f, 0, p); h.Sc1(1.25f); Sc.Ball(.13f, tan, 0, 0, 0, h, .98f, 1.1f, 1); Sc.Ball(.026f, tan, 0, -.015f, .13f, h, 1, 1.2f, 1.1f); Box(h, .06f, .012f, .02f, Kit.Flat(0x8a3a30), 0, -.07f, .12f);
        foreach (var s in new[] { -1, 1 })
        {
            Sc.Ball(.024f, white, s * .047f, .02f, .11f, h, 1.2f, .8f, .5f); Sc.Ball(.013f, dark, s * .047f, .02f, .123f, h); Box(h, .055f, .014f, .02f, white, s * .05f, .058f, .115f).Rot(0, 0, -s * .12f);
            Sc.Mesh(Geo.Torus(.022f, .005f, 6, 16), gold, h).At(s * .13f, -.055f, .01f).Rot(0, Mathf.PI / 2, 0); for (int i = 0; i < 5; i++) Sc.Ball(.03f - i * .002f, white, s * (.115f + i * .006f), -.07f - i * .045f, .03f + i * .006f, h); // two braids
        }
        Sc.Mesh(Geo.Sphere(.142f, 24, 12, 0, TAU, 0, Mathf.PI * .5f), scarf, h).At(0, .035f, -.012f).Rot(-.22f, 0, 0); Sc.Ball(.035f, scarf, 0, .03f, -.15f, h); foreach (var s in new[] { -1, 1 }) Box(h, .04f, .13f, .012f, scarf, s * .025f, -.04f, -.165f).Rot(.2f, 0, s * .25f);
        for (int i = -3; i <= 3; i++) Sc.Ball(.022f, i % 2 == 0 ? gold : white, i * .035f, 1.45f - (9 - i * i) * .008f, .15f, p); // a string of shells
        var coin = Sc.Group(0, -.72f, .04f, arms[1]); Cyl(coin, .055f, .055f, .012f, gold, 0, 0, 0, 18);
        // her best finds laid out on the counter
        int k = 0; foreach (var it in new[] { "coins", "vase", "idol" }) { var m = W.LootPiece(it); m.SetParent(root, false); m.At(-1.15f + k * .42f, .99f, -3.65f); m.Sc1(.5f); k++; }
        keepers.Add(new Keeper { g = p, arm0 = arms[0], arm1 = arms[1], head = h, tool = coin, look = true });
    }

    void KeeperTick()
    {
        foreach (var v in keepers)
        {
            if (v.climb)
            {   // Rocky walks to three rocks, climbs them slowly, then climbs back down, again and again
                float T = Game.clock % 20.1f, x = 0, y = 0, face = 1.5708f; bool mv = false, top = false;
                // waypoints: x, rock height, seconds to get there
                float[,] w = { { .75f, 0, 2.2f }, { 1.2f, .24f, 1.8f }, { 1.8f, .48f, 1.8f }, { 2.4f, .72f, 1.8f }, { 2.4f, .72f, 2.4f }, { 1.8f, .48f, 1.8f }, { 1.2f, .24f, 1.8f }, { .75f, 0, 1.8f }, { 0, 0, 2.2f }, { 0, 0, 2.5f } };
                float px = 0, py = 0, t = T; x = 0; y = 0;
                for (int k = 0; k < w.GetLength(0); k++)
                {
                    float dur = w[k, 2];
                    if (t < dur) { float uu = Mathf.SmoothStep(0, 1, t / dur); x = Mathf.Lerp(px, w[k, 0], uu); y = Mathf.Lerp(py, w[k, 1], uu); mv = Mathf.Abs(w[k, 0] - px) > .01f || Mathf.Abs(w[k, 1] - py) > .01f; top = k == 4; if (k >= 5 && k <= 8) face = -1.5708f; if (k == 9) face = 0; if (k == 3 || k == 4) face = 1.5708f; if (mv && w[k, 1] != py) y += Mathf.Sin(uu * Mathf.PI) * .1f; break; }
                    t -= dur; px = w[k, 0]; py = w[k, 1];
                }
                v.g.localPosition = new Vector3(x, y, v.g.localPosition.z); v.g.localRotation = Quaternion.Euler(0, face * Mathf.Rad2Deg, 0);
                float sw = mv ? Mathf.Sin(Game.clock * 5) * .6f : 0;
                v.leg0.localRotation = R.EulerXYZ(sw, 0, 0); v.leg1.localRotation = R.EulerXYZ(-sw, 0, 0);
                float pump = top ? Mathf.Sin(Game.clock * 9) * .25f : 0; v.arm0.localRotation = R.EulerXYZ(top ? -2.8f + pump : -sw * .6f, 0, top ? -.3f : -.08f); v.arm1.localRotation = R.EulerXYZ(top ? -2.8f - pump : sw * .6f, 0, top ? .3f : .08f);
                continue;
            }
            if (v.sniff)
            {   // every line in turn: slide over it, lean down, a long sniff along it, straighten up, head back and rub the nose
                float T = Game.clock % 18f, t = T % 6f; int li = (int)(T / 6f), prev = (li + 2) % 3; float[] lx = { -.7f, 0, .7f };
                float x = t < 1 ? Mathf.Lerp(lx[prev], lx[li], Mathf.SmoothStep(0, 1, t)) : lx[li];
                float lean = t < 1 ? 0 : t < 2 ? Mathf.SmoothStep(0, 1, t - 1) : t < 3.4f ? 1 : t < 4.2f ? 1 - Mathf.SmoothStep(0, 1, (t - 3.4f) / .8f) : 0;
                float slide = t > 2 && t < 3.4f ? Mathf.Lerp(-.2f, .2f, (t - 2) / 1.4f) : t >= 3.4f ? .2f : -.2f; if (lean <= 0) slide = 0;
                float tilt = t > 4.2f ? Mathf.Sin(Mathf.Clamp01((t - 4.2f) / 1.8f) * Mathf.PI) : 0;
                v.g.localPosition = new Vector3(x + slide * lean, -.3f * lean, v.baseZ); v.g.localRotation = Quaternion.Euler(30 * lean, 0, 0);
                v.head.localRotation = Quaternion.Euler(-24 * tilt + (t > 2 && t < 3.4f ? Mathf.Sin(t * 22) * 3 : 0) - 8 * lean, Mathf.Sin(t * 26) * 5 * tilt, 0);
                v.arm0.localRotation = R.EulerXYZ(-1.2f, 0, -.1f);
                v.arm1.localRotation = Quaternion.Slerp(R.EulerXYZ(-1.2f, 0, .1f), R.EulerXYZ(-2.4f, 0, .5f), tilt);
                continue;
            }
            if (v.look)
            {   // she tosses a coin, catches it and holds it up to the light
                float T = Game.clock % 7f, toss = T < 1.1f ? Mathf.Sin(T / 1.1f * Mathf.PI) : 0, up = T > 2 && T < 6 ? Mathf.SmoothStep(0, 1, Mathf.Min(T - 2, 6 - T) / .7f) : 0;
                v.arm1.localRotation = R.EulerXYZ(-1.15f - up * 1.15f, 0, .12f - up * .3f); v.arm0.localRotation = R.EulerXYZ(-.95f + Mathf.Sin(Game.clock * 1.3f) * .04f, 0, -.12f);
                v.tool.At(0, -.72f, .04f + toss * .75f); v.tool.Rot(T < 1.1f ? T * 22 : 1.2f, up * Mathf.Sin(T * 2.4f) * .7f, 0);
                v.head.Rot(-.3f * up - toss * .3f, Mathf.Sin(T * 1.8f) * .16f * up, Mathf.Sin(Game.clock * .8f) * .05f);
                continue;
            }
            if (v.grind)
            {   // round and round: the pestle stays upright in the bowl while the arm circles
                float a = Game.clock * v.speed;
                v.arm1.localRotation = R.EulerXYZ(-1.3f + Mathf.Sin(a) * .07f, 0, .06f + Mathf.Cos(a) * .1f);
                v.tool.localRotation = Quaternion.Inverse(v.arm1.localRotation);
                v.arm0.localRotation = R.EulerXYZ(-1.0f, 0, -.35f + Mathf.Sin(a * .5f) * .03f);
                v.g.localPosition = new Vector3(v.g.localPosition.x, Mathf.Abs(Mathf.Sin(a)) * .012f, v.g.localPosition.z);
                continue;
            }
            // slow lift, quick strike
            float u = (Game.clock * v.speed / TAU) % 1, s = u < .75f ? Mathf.SmoothStep(0, 1, u / .75f) : 1 - (u - .75f) / .25f;
            // the swing stops where the blade meets the top of the log or rock
            v.arm1.localRotation = R.EulerXYZ(-v.hit - s * (2.35f - v.hit), 0, .08f);
            v.arm0.localRotation = R.EulerXYZ(-.45f - s * .5f, 0, -.08f);
        }
    }
}
