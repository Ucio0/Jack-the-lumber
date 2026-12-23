using UnityEngine;
using static R;

// The shovel in the right hand and the treasure detector in the left.
public partial class Hands
{
    public Transform shovelHead; Transform det, coil; Material coilM; float detUp;

    // a round-pointed blade growing up from its shoulders; edge = only the strip along the cutting tip
    public static Shape2 ShovelShape(bool edge = false)
    {
        if (edge) return new Shape2().MoveTo(-.088f, .13f).QuadTo(-.08f, .215f, 0, .262f).QuadTo(.08f, .215f, .088f, .13f).LineTo(.07f, .135f).QuadTo(.062f, .2f, 0, .238f).QuadTo(-.062f, .2f, -.07f, .135f).LineTo(-.088f, .13f);
        return new Shape2().MoveTo(-.075f, 0).LineTo(-.085f, .1f).QuadTo(-.085f, .205f, 0, .255f).QuadTo(.085f, .205f, .085f, .1f).LineTo(.075f, 0).LineTo(-.075f, 0);
    }
    void Shovel()
    {
        shovelHead = Sc.Group(0, 0, 0, axe); var h = Sc.Group(0, 0, 0, shovelHead); h.RotY(-Mathf.PI / 2); // the hand is turned a quarter round the haft, so turn the blade back
        void Part(Geo g, Material m, float x, float y, float z) { Sc.Mesh(g, m, h, false).At(x, y, z); }
        Part(Geo.Extrude(ShovelShape(), .018f, .006f, .006f, 2).Translate(0, 0, -.009f), head, 0, .45f, 0);
        var e = Sc.Mesh(Geo.Extrude(ShovelShape(true), .026f, .005f, .005f, 2).Translate(0, 0, -.013f), trim, h, false); e.At(0, .45f, 0); edges[4] = e;
        var c = Sc.Mesh(Geo.Extrude(ShovelShape(), .026f, .01f, .01f, 2).Translate(0, 0, -.013f), trim, h, false); c.At(0, .45f, 0); coats[3] = c;
        Part(Geo.Cylinder(.02f, .032f, .15f, 14), head, 0, .48f, .008f); // the socket running down the blade
        var wood = handle.GetComponent<MeshRenderer>().sharedMaterial; var grip = Sc.Mesh(Geo.Torus(.05f, .013f, 8, 20), wood, h, false); grip.At(0, -.26f, 0);
        shovelHead.Vis(false);
    }
    void ShovelPose(float narrow, float amt, float up, float down, float raise, float clock)
    {
        // held low and level, drawn back, then pushed down into the sand
        var me = Game.me; axe.At(.25f * narrow + Mathf.Sin(me.bob) * .018f * amt - down * .11f + up * .03f + me.swayX, -.27f - Mathf.Abs(Mathf.Cos(me.bob)) * .02f * amt + up * .07f - down * .05f + Mathf.Sin(clock * 1.7f) * .006f - raise * .5f - me.swayY, -.52f + up * .1f - down * .2f);
        axe.localRotation = Quaternion.AngleAxis((.2f + down * .1f) * Mathf.Rad2Deg, Vector3.up) * R.EulerXYZ(-1.42f + up * .22f - down * .5f + raise * .9f, Mathf.PI / 2, 0);
    }

    // a ring coil on a bent pole with a little box and a lamp by the grip
    void Detector(World W)
    {
        det = Sc.Group(0, 0, 0, root); var pole = M.Std(0x3a4048, metal: .6f, rough: .35f); var shell = M.Std(0x6e5a34, metal: .4f, rough: .5f); coilM = M.Std(0x4ab8ff, emissive: 0xffffff, rough: .3f);
        void Add(Geo g, Material m, float x, float y, float z, float rx = 0) { var o = Sc.Mesh(g, m, det, false); o.At(x, y, z); o.Rot(rx, 0, 0); }
        Transform Bar(Vector3 a, Vector3 b, float r0, float r1, Material m) { var o = Sc.Mesh(World.Stick(a, b, r0, r1), m, det, false); return o; }
        Bar(V(0, .02f, .1f), V(0, -.24f, -.62f), .012f, .01f, pole); Add(Geo.Box(.04f, .028f, .065f), shell, 0, .02f, -.075f, .35f); Add(Geo.Sphere(.008f, 12, 8), coilM, 0, .038f, -.085f);
        coil = Sc.Group(0, -.25f, -.68f, det); Sc.Mesh(Geo.Torus(.1f, .017f, 10, 32).RotateX(Mathf.PI / 2), shell, coil, false); Sc.Mesh(Geo.Torus(.066f, .009f, 8, 28).RotateX(Mathf.PI / 2), coilM, coil, false); Sc.Mesh(Geo.Box(.2f, .008f, .02f), pole, coil, false);
        // the left hand and sleeve
        Add(Geo.Sphere(.05f, 20, 14).Scale(.9f, .85f, 1.15f), glove, 0, -.004f, .03f); for (int i = 0; i < 4; i++) Add(Geo.Sphere(.018f, 10, 8).Scale(1.3f, 1, 1), glove, .02f, .024f - i * .002f, .062f - i * .03f);
        Bar(V(-.01f, -.02f, .06f), V(-.12f, -.13f, .22f), .045f, .052f, heroSkin); Bar(V(-.1f, -.11f, .19f), V(-.3f, -.32f, .5f), .066f, .09f, W.plaidRed); det.Vis(false);
    }
    void DetectorPose(float dt, float narrow, float amt, float down, float clock)
    {
        bool on = Game.realm == "isle" && Game.me.insp <= 0 && Game.tool == Game.SHOVEL && Game.bs == null && Game.hook == null; detUp += ((on ? 1 : 0) - detUp) * ease(9, dt); det.Vis(detUp > .02f); if (detUp <= .02f) return;
        var me = Game.me; bool digging = me.swing > 0; float sweep = digging ? -.12f : Mathf.Sin(clock * 1.5f) * .07f;
        det.At(-.27f * narrow + me.swayX - Mathf.Sin(me.bob) * .014f * amt, -.24f - (1 - detUp) * .5f - Mathf.Abs(Mathf.Sin(me.bob)) * .016f * amt - (digging ? .07f : 0) - me.swayY, -.46f); det.Rot(.02f, sweep, 0); coil.Rot(-.05f, 0, 0);
        var c = Game.DetCol; float k = Game.detSig < .02f ? .15f : .35f + .4f * Game.detSig + 1.3f * Game.detPulse; coilM.SetColor("_Color", c); coilM.SetColor("_EmissionColor", c * k);
    }
}
