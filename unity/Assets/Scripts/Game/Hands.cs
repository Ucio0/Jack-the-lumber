using System.Collections.Generic;
using UnityEngine;
using static R;

// The gloved hand and tool drawn on top of the world by a second camera (the web game's
// `hands` scene and `hcam`). Everything here is in that scene's own three.js space.
public partial class Hands
{
    public const int LAYER = 31;
    public Transform root, axe, handle, axeHead, pickHead, sickleHead; public Transform[] props = new Transform[3];
    public Material head, glove, heroSkin; public Camera cam;
    public static Hands I;

    // The sickle outline, shared by the hand, the thrown tool and the crew's tool. The blade starts as a short tang, runs up and curls round
    // into a hook that narrows to a point; the sharp edge is the inside of the curl. frac < 1 gives only the strip along that edge,
    // sign -1 mirrors it. The tang starts at the origin and the shape grows up the y axis.
    public static Shape2 SickleShape(float frac = 1f, float sign = 1f, bool tang = true)
    {
        const float Ro = .15f, w0 = .02f, wm = .036f, yc = .06f, sweep = 3.75f; const int N = 28;
        var sh = new Shape2(); float cx = Ro, cy = yc; bool first = true;
        System.Action<float, float> to = (x, y) => { x *= sign; if (first) { sh.MoveTo(x, y); first = false; } else sh.LineTo(x, y); };
        System.Func<float, float> w = t => (w0 + wm * Mathf.Sin(Mathf.Min(1, t * 1.6f) * Mathf.PI / 2)) * (1 - Mathf.Pow(t, 2.2f));
        if (tang) to(0, 0);
        for (int i = 0; i <= N; i++) { float t = i / (float)N, a = Mathf.PI - t * sweep, ri = Ro - w(t), r = ri + w(t) * frac; to(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r); }
        for (int i = N - 1; i >= 0; i--) { float t = i / (float)N, a = Mathf.PI - t * sweep, ri = Ro - w(t); to(cx + Mathf.Cos(a) * ri, cy + Mathf.Sin(a) * ri); }
        if (tang) to(w0, 0);
        return sh;
    }

    public Hands(World W, Camera main)
    {
        I = this;
        var go = new GameObject("Hands (three.js space)"); root = go.transform; root.position = new Vector3(0, -500, 0); root.localScale = new Vector3(1, 1, -1);
        var cg = new GameObject("Hands camera"); cg.transform.position = root.position; cg.transform.rotation = Quaternion.identity; // three camera looks -z: +z once mirrored
        cam = cg.AddComponent<Camera>(); cam.fieldOfView = 55; cam.nearClipPlane = .02f; cam.farClipPlane = 10; cam.cullingMask = 1 << LAYER;
        cam.clearFlags = CameraClearFlags.Depth; cam.depth = main.depth + 1; cam.allowHDR = true; cam.allowMSAA = true;
        var hl = new GameObject("Hands light").AddComponent<Light>(); hl.type = LightType.Directional; hl.color = C(0xffcc90); hl.intensity = 1.7f; hl.cullingMask = 1 << LAYER; hl.shadows = LightShadows.None;
        hl.transform.rotation = Quaternion.LookRotation(R.W(-V(.4f, 1, .6f)));

        axe = Sc.Group(0, 0, 0, root);
        var wood = M.Std(0xd9a868, Tex.bark, rough: .6f); head = M.Std(0xaab2b8, metal: .8f, rough: .3f, emissive: 0x111111);
        handle = Sc.Mesh(Geo.Cylinder(.022f, .028f, .72f, 14), wood, axe, false); handle.At(0, .14f, 0);
        for (int i = 0; i < 3; i++) props[i] = Sc.Group(0, .14f, 0, axe);
        {
            Material red = M.Std(0xb8231c, rough: .35f, metal: .4f), steel2 = M.Std(0xd5dade, rough: .25f, metal: .9f), brass = M.Std(0xc79a3e, rough: .28f, metal: .9f), dark = M.Std(0x1b2a33, rough: .1f, metal: .6f);
            System.Func<Transform, Geo, Material, float, float, float, Transform> add = (g, geo, m, x, y, z) => { var o = Sc.Mesh(geo, m, g, false); o.At(x, y, z); return o; };
            add(props[0], Geo.Torus(.085f, .032f, 14, 28, Mathf.PI), red, 0, 0, 0).Rot(0, 0, Mathf.PI);
            foreach (var s in new[] { -1, 1 }) add(props[0], Geo.Cylinder(.032f, .032f, .08f, 16), steel2, s * .085f, .04f, 0);
            add(props[1], Geo.Cylinder(.065f, .065f, .2f, 24), red, 0, 0, 0); add(props[1], Geo.Cylinder(.068f, .068f, .035f, 24), steel2, 0, .11f, 0); add(props[1], Geo.Cylinder(.04f, .045f, .05f, 20), dark, 0, .15f, 0);
            add(props[2], Geo.Cylinder(.045f, .04f, .17f, 24), brass, 0, -.02f, 0); add(props[2], Geo.Cylinder(.058f, .055f, .14f, 24), brass, 0, .13f, 0); add(props[2], Geo.Cylinder(.05f, .05f, .01f, 24), dark, 0, .205f, 0);
        }
        axeHead = Sc.Group(0, 0, 0, axe); pickHead = Sc.Group(0, 0, 0, axe); sickleHead = Sc.Group(0, 0, 0, axe);
        {
            var sh = new Shape2().MoveTo(-.06f, -.045f).LineTo(.03f, -.04f).QuadTo(.1f, -.06f, .14f, -.11f).QuadTo(.19f, 0, .14f, .11f).QuadTo(.1f, .05f, .03f, .04f).LineTo(-.06f, .045f);
            var m = Sc.Mesh(Geo.Extrude(sh, .035f, .008f, .008f, 2).Translate(0, 0, -.018f), head, axeHead, false); m.At(0, .45f, 0); m.Rot(0, Mathf.PI / 2, 0);
            var pk = new Shape2().MoveTo(-.24f, -.085f).QuadTo(-.12f, .05f, 0, .055f).QuadTo(.12f, .05f, .24f, -.085f).QuadTo(.11f, 0, 0, -.005f).QuadTo(-.11f, 0, -.24f, -.085f);
            var q = Sc.Mesh(Geo.Extrude(pk, .035f, .008f, .008f, 2).Translate(0, 0, -.018f), head, pickHead, false); q.At(0, .46f, 0); q.Rot(0, Mathf.PI / 2, 0);
            pickHead.Vis(false);
            // from level 2 up: a polished edge, two bands of the metal on the handle and a glint
            trim = M.Std(0xffffff, metal: .7f, rough: .08f, emissive: 0x222222);
            var es = new Shape2().MoveTo(.095f, -.072f).LineTo(.142f, -.116f).QuadTo(.198f, 0, .142f, .116f).LineTo(.095f, .072f).QuadTo(.128f, 0, .095f, -.072f);
            var e1 = Sc.Mesh(Geo.Extrude(es, .046f, .007f, .007f, 2).Translate(0, 0, -.023f), trim, axeHead, false); e1.At(0, .45f, 0); e1.Rot(0, Mathf.PI / 2, 0);
            edges = new Transform[5]; edges[0] = e1; int n = 1;
            // the sickle: a short tang and a hooked blade whose sharp edge is the inside of the curl
            var sk = SickleShape(1); var se = SickleShape(.4f, 1, false);
            var sm = Sc.Mesh(Geo.Extrude(sk, .022f, .006f, .006f, 2).Translate(0, 0, -.011f), head, sickleHead, false); sm.At(0, .45f, 0); sm.Rot(0, Mathf.PI / 2, 0);
            var e3 = Sc.Mesh(Geo.Extrude(se, .03f, .005f, .005f, 2).Translate(0, 0, -.015f), trim, sickleHead, false); e3.At(0, .45f, 0); e3.Rot(0, Mathf.PI / 2, 0); edges[3] = e3;
            var c3 = Sc.Mesh(Geo.Extrude(sk, .03f, .01f, .01f, 2).Translate(0, 0, -.015f), trim, sickleHead, false); c3.At(0, .45f, 0); c3.Rot(0, Mathf.PI / 2, 0);
            var ferrule = Sc.Mesh(Geo.Cylinder(.034f, .03f, .075f, 14), head, sickleHead, false); ferrule.At(0, .46f, 0);
            coats = new Transform[4]; coats[2] = c3;
            // cosmetic finish coats: the same outlines a little fatter, so the finish covers the whole head instead of a strip
            var cA = Sc.Mesh(Geo.Extrude(sh, .045f, .012f, .012f, 2).Translate(0, 0, -.0225f), trim, axeHead, false); cA.At(0, .45f, 0); cA.Rot(0, Mathf.PI / 2, 0); coats[0] = cA;
            var cP = Sc.Mesh(Geo.Extrude(pk, .045f, .012f, .012f, 2).Translate(0, 0, -.0225f), trim, pickHead, false); cP.At(0, .46f, 0); cP.Rot(0, Mathf.PI / 2, 0); coats[1] = cP;
            sickleHead.Vis(false);
            foreach (var s in new[] { -1, 1 }) // the outer third of each pick arm
            {
                var ps = new Shape2().MoveTo(s * .125f, .036f).QuadTo(s * .2f, -.005f, s * .252f, -.096f).QuadTo(s * .18f, -.028f, s * .112f, -.004f).LineTo(s * .125f, .036f);
                var e2 = Sc.Mesh(Geo.Extrude(ps, .046f, .007f, .007f, 2).Translate(0, 0, -.023f), trim, pickHead, false); e2.At(0, .46f, 0); e2.Rot(0, Mathf.PI / 2, 0); edges[n++] = e2;
            }
            bands = new[] { Sc.Mesh(Geo.Cylinder(.028f, .028f, .03f, 14), head, axe, false), Sc.Mesh(Geo.Cylinder(.032f, .032f, .03f, 14), head, axe, false) };
            bands[0].At(0, .36f, 0); bands[1].At(0, -.19f, 0);
            Shovel();
            glint = Sc.Group(0, 0, 0, axe); var gl = M.Basic(new Color(1, 1, 1, .9f), transparent: true);
            Sc.Mesh(Geo.Box(.004f, .075f, .004f), gl, glint, false); Sc.Mesh(Geo.Box(.004f, .004f, .075f), gl, glint, false);
        }
        // one gloved hand with jointed fingers wrapped round the handle
        {
            var gp = new Painter(128, 128); gp.FillRect(0, 0, 128, 128, "#808080"); gp.Speck(1400, new[] { "#00000040", "#ffffff20" }, 2, 3); gp.Mottle(new[] { 16, 64 }, .35f);
            var gt = Tex.Make(gp, new Vector2(2, 2));
            glove = M.Std(map: Tex.Cloth("#7a4f2a"), normal: Tex.Normals(gp, gt, 1.5f), rough: .55f); var stitch = M.Std(map: Tex.Cloth("#3d2614"), rough: .6f);
            var hand = Sc.Group(0, .03f, 0, axe);
            System.Func<Geo, Material, Transform> part = (geo, m) => Sc.Mesh(geo, m, hand, false);
            System.Action<Vector3[], float> finger = (pts, r) =>
            {
                var c = new CatmullRom(pts); part(Geo.Tube(c, 24, r, 12), glove);
                foreach (var u in new[] { 0f, .34f, .67f, 1f }) { var j = part(Geo.Sphere(r * (u == 1 ? 1 : 1.07f), 12, 10), u > 0 && u < 1 ? stitch : glove); j.localPosition = c.PointAt(u); }
            };
            System.Func<float, float, float, Vector3> at = (deg, y, rad) => V(Mathf.Cos(deg * Mathf.PI / 180) * rad, y, Mathf.Sin(deg * Mathf.PI / 180) * rad);
            for (int i = 0; i < 4; i++) { float y = .052f - i * .031f, r = .0155f - (i == 3 ? .002f : 0); finger(new[] { at(35, y - .006f, .046f), at(-15, y, .047f), at(-75, y + .002f, .043f), at(-135, y, .04f), at(-185, y - .004f, .037f) }, r); }
            finger(new[] { at(70, -.045f, .05f), at(105, -.005f, .047f), at(150, .035f, .043f), at(200, .055f, .04f) }, .019f);
            var palm = part(Geo.Sphere(.052f, 24, 18), glove); palm.At(.033f, 0, .03f); palm.Sc3(.75f, 1.3f, .95f);
            var dir = V(.38f, -.72f, .58f).normalized; var bas = V(.038f, -.012f, .038f);
            System.Action<float, float, float, float, Material> seg = (r1, r2, from, len, m) =>
            {
                var o = part(Geo.Cylinder(r1, r2, len, 24), m); o.localPosition = bas + dir * (from + len / 2); o.localRotation = Quaternion.FromToRotation(V(0, -1, 0), dir);
            };
            seg(.043f, .047f, 0, .085f, glove); seg(.053f, .055f, .075f, .05f, stitch); seg(.049f, .058f, .12f, .08f, heroSkin = M.Std(0xbd8462, rough: .65f)); seg(.07f, .072f, .19f, .045f, W.plaidRed); seg(.066f, .098f, .23f, .5f, W.plaidRed);
        }
        Detector(W); SetLayer(root);
    }
    // forge tier look: head colour, emissive and the gem set into tiers 3 and up
    Shader origHeadShader; Material gemM; Transform[] gems, edges, bands, coats; Transform glint;
    public Material trim; public bool tipped; // the glazed tip
    public void Look(int tier, Color col, int em, int gem, bool showGem, Color? finish)
    {
        if (gemM == null)
        {
            gemM = M.Std(0xffffff, emissive: 0xffffff, emissiveIntensity: 1.6f); gems = new Transform[4]; int i = 0;
            foreach (var (h, y) in new[] { (axeHead, .52f), (pickHead, .53f), (sickleHead, .51f), (shovelHead, .47f) }) { var o = Sc.Mesh(Geo.Octahedron(.03f), gemM, h, false); o.localPosition = new Vector3(0, y, h == sickleHead ? .04f : 0); o.gameObject.layer = LAYER; gems[i++] = o; }
        }
        // higher levels are smoother and glow a little in their own colour
        // the last forge tier (Corrupted) glitches like the corrupted districts, only calmer and in fine cells
        if (origHeadShader == null) origHeadShader = head.shader;
        Shader want = tier >= 6 ? M.Sh("TT/Glitch") : origHeadShader; if (want != null && head.shader != want) head.shader = want;
        if (tier >= 6) { head.SetFloat("_Cell", 9); head.SetFloat("_Jit", 0); }
        head.SetColor("_Color", col); head.SetColor("_EmissionColor", C(em) + col * (tier > 0 ? .06f + .025f * tier : 0));
        head.SetFloat("_Glossiness", Mathf.Min(.95f, .7f + .05f * tier));
        // a bought finish glazes the tip in its own colour and the rest stays the forged metal
        var tip = finish ?? Color.Lerp(col, Color.white, .6f); tipped = finish.HasValue || tier > 0;
        trim.SetColor("_Color", tip); trim.SetColor("_EmissionColor", tip * (finish.HasValue ? .22f : .35f)); trim.SetFloat("_Glossiness", .93f);
        bool corr = tier >= 6; // a corrupted head keeps glitching under a cosmetic: the finish only coats the cutting edge, so the corruption stays visible
        foreach (var e in edges) e.Vis(tipped && (!finish.HasValue || corr)); foreach (var c in coats) c.Vis(finish.HasValue && !corr); foreach (var b in bands) b.Vis(tier > 0 && handle.gameObject.activeSelf);
        float cycle = Game.clock % 2.2f, k = tier > 0 && handle.gameObject.activeSelf && cycle < .35f ? Mathf.Sin(cycle / .35f * Mathf.PI) : 0;
        glint.Vis(k > 0); glint.Sc1(Mathf.Max(.001f, k)); glint.localPosition = axeHead.gameObject.activeSelf ? new Vector3(0, .5f, -.16f) : new Vector3(0, .42f, -.2f);
        gemM.SetColor("_Color", C(gem)); gemM.SetColor("_EmissionColor", C(gem) * 1.6f);
        foreach (var g in gems) g.Vis(showGem);
    }
    // the full chop rhythm lights the metal softly, on top of the forge look (called right after Look, which sets it back)
    public void Glow(Color c, float k)
    {
        if (k <= 0) return; k *= .85f + .15f * Mathf.Sin(Game.clock * 5);
        head.SetColor("_EmissionColor", head.GetColor("_EmissionColor") + c * (.28f * k)); trim.SetColor("_EmissionColor", trim.GetColor("_EmissionColor") + c * (.5f * k));
    }
    static void SetLayer(Transform t) { t.gameObject.layer = LAYER; foreach (Transform c in t) SetLayer(c); }

    float dig;
    // the swing pose, sway and bob from frame() in index.html
    public void Pose(float dt, int tool, float amt)
    {
        var me = Game.me; float clock = Game.clock;
        float p = me.swing % 1; System.Func<float, float> io = u => u * u * (3 - 2 * u); float want = 0;
        if (me.swing != 0) want = p < .5f ? -io(p / .5f) : p < .68f ? -1 + 2 * Mathf.Pow((p - .5f) / .18f, 3) : p < .76f ? 1 - Mathf.Sin((p - .68f) / .08f * Mathf.PI) * .12f : 1 - io((p - .76f) / .24f);
        me.pose += (want - me.pose) * ease(me.swing != 0 ? 45 : 12, dt); float a = me.pose;
        me.swayX += (clamp((me.yaw - me.ly) * 1.6f, -.09f, .09f) - me.swayX) * ease(10, dt); me.swayY += (clamp((me.pitch - me.lp) * 1.6f, -.07f, .07f) - me.swayY) * ease(10, dt); me.ly = me.yaw; me.lp = me.pitch;
        me.equip = Mathf.Min(1, me.equip + dt * 3.6f);
        float raise = Mathf.Pow(1 - me.equip, 3), narrow = Mathf.Min(1, cam.aspect), up = Mathf.Max(0, -a), down = Mathf.Max(0, a);
        axe.At(.3f * narrow + Mathf.Sin(me.bob) * .018f * amt - down * .17f + up * .05f + me.swayX, -.235f - Mathf.Abs(Mathf.Cos(me.bob)) * .022f * amt + up * .085f - down * .04f + Mathf.Sin(clock * 1.7f) * .006f - raise * .5f - me.swayY, -.66f + up * .06f - down * .07f);
        axe.Rot(-.35f + up * .62f - down * .78f + raise * .9f, -.25f + me.swayX * 1.4f - down * .12f, .28f - up * .3f + down * .52f);
        if (tool == Game.SICKLE)
        {
            // a flat sweep from right to left instead of the overhead chop
            axe.At(.3f * narrow + up * .2f - down * .42f + Mathf.Sin(me.bob) * .018f * amt + me.swayX, -.22f - Mathf.Abs(Mathf.Cos(me.bob)) * .022f * amt - down * .03f + Mathf.Sin(clock * 1.7f) * .006f - raise * .5f, -.66f - down * .1f + up * .06f);
            axe.Rot(-.5f - down * .5f + up * .2f + raise * .9f, -.35f - up * .7f + down * 1.1f, .35f - up * .5f + down * 1.0f);
        }
        dig += ((tool == Game.SICKLE && me.swing != 0 ? 1 : 0) - dig) * ease(14, dt);
        if (tool == Game.SICKLE && dig > .01f)
        {
            // digging: the blade goes down and circles the plant once per cut
            float g = (p - .68f) * TAU, cs = Mathf.Cos(g), sn = Mathf.Sin(g), bite = Mathf.Exp(-g * g * 3);
            var at = new Vector3(.1f * narrow + cs * .22f + me.swayX, -.22f + sn * .05f - bite * .05f, -.56f + sn * .13f);
            var turn = R.EulerXYZ(-1.72f + sn * .22f - bite * .2f, .25f - cs * .45f, cs * .45f);
            axe.localPosition = Vector3.Lerp(axe.localPosition, at, dig); axe.localRotation = Quaternion.Slerp(axe.localRotation, turn, dig);
        }
        if (tool == Game.SHOVEL) ShovelPose(narrow, amt, up, down, raise, clock); DetectorPose(dt, narrow, amt, down, clock);
        if (me.insp > 0 && (tool < 2 || tool == Game.SICKLE || tool == Game.SHOVEL))
        {
            float q = 1 - me.insp / 2.4f, e2 = Mathf.Sin(Mathf.Min(1, q) * Mathf.PI), e3 = e2 * e2 * (3 - 2 * e2);
            axe.At((.3f - .12f * e3) * narrow, -.235f + .1f * e3, -.66f + .1f * e3);
            axe.Rot(-.35f - .25f * e3, -.25f + e3 * (.5f + Mathf.Sin(q * TAU * 1.5f) * .35f), .28f - .2f * e3 + e3 * Mathf.Sin(q * TAU) * .15f);
        }
        axeHead.Vis(tool == 0); pickHead.Vis(tool == 1); sickleHead.Vis(tool == Game.SICKLE); shovelHead.Vis(tool == Game.SHOVEL); handle.Vis(tool < 2 || tool == Game.SICKLE || tool == Game.SHOVEL);
        for (int i = 0; i < 3; i++) props[i].Vis(tool == i + 2);
    }
}
