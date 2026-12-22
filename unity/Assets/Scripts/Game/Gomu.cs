using System.Collections.Generic;
using UnityEngine;
using static R;

// Gomu Gomu: a table with a plate of pink gum next to Lost Ratone. Press E to eat one: your arm stretches all the way around the table,
// you freak out about copyright and snap it back. The gum stays on the table, but you can only do it once per rebirth (a hard reset wipes it too).
public partial class Game
{
    static readonly Vector3 TBL = new Vector3(-27.2f, 0, -27.6f);
    Hero.Rig gomuHero; Transform gomuGum, gomuFist; GumArm gomuArm; Vector2 gomuFrom; Material gomuPink;

    void BuildGomu()
    {
        var W_ = World.I; var g = Sc.Group(TBL.x, 0, TBL.z, eRoot); gomuPink = Kit.Flat(0xff7ac0, .35f);
        Kit.Box(g, 1.7f, .1f, 1f, W_.plank, 0, .9f, 0);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Kit.Box(g, .12f, .9f, .12f, W_.beam, sx * .75f, .45f, sz * .4f);
        Kit.Cyl(g, .4f, .4f, .04f, Kit.Flat(0xf4f0e6, .4f), 0, .97f, 0, 20);                                              // the plate
        for (int i = 0; i < 6; i++) { float a = i * 1.0472f; Sc.Ball(.1f, gomuPink, Mathf.Sin(a) * .24f, 1.05f, Mathf.Cos(a) * .24f, g); }   // pieces of gum in a ring
        Sc.Ball(.1f, gomuPink, 0, 1.16f, 0, g);
        Label.Make("Gomu Gomu", Sc.Group(0, 1.55f, 0, g), Vector3.zero, .6f);
    }

    static bool GomuReady { get { return Settings.free || State.Get(Game.S.dx, "gomu") == 0; } } // the test switch lets you eat it again

    void StartGomu()
    {
        gomuHero = Hero.Make(S.ch ?? new Dictionary<string, object>(), null); foreach (var t in gomuHero.tools) t.Vis(false);
        gomuFrom = new Vector2(me.x - TBL.x, me.z - TBL.z); gomuHero.root.At(me.x, 0, me.z).Sc1(HeroH()); gomuHero.root.Vis(false);
        Color sk = Painter.Hex("#e0a97c"); try { var c = Overlay.CS(S.ch, "skin"); if (c != null) sk = Painter.Hex(c); } catch { }
        var sm = M.Std(Rgb(sk), rough: .6f);
        gomuArm = new GumArm(sm, eRoot);
        // the fist: a palm, four curled fingers and a thumb. It faces +z
        gomuFist = Sc.Group(0, 0, 0, eRoot); Sc.Ball(.07f, sm, 0, 0, 0, gomuFist, 1, .95f, .95f);
        for (int i = 0; i < 4; i++) Sc.Ball(.025f, sm, -.045f + i * .03f, .005f, .056f, gomuFist, .72f, 1.7f, 1);
        Sc.Ball(.022f, sm, -.02f, -.045f, .055f, gomuFist, 1.9f, .85f, .9f); gomuFist.Vis(false);
        gomuGum = Sc.Ball(.1f, gomuPink, 0, 0, 0, eRoot); gomuGum.Vis(false);
        ez = new Ez { kind = 6, dur = 11.6f }; ezSub = ""; Sfx("creak");
    }

    // 0..1 between two moments, eased
    static float Ph(float t, float a, float b) { return Smooth((t - a) / (b - a)); }

    // He walks up, tosses a piece of gum in his mouth, blows a bubble, steps back, pulls his arm far behind him and fires it:
    // the fist flies round the table and comes back to stop right in front of his face. Then it all snaps back.
    void GomuTick(Ez z, float dt)
    {
        const float GRAB = 1.6f, MOUTH = 2.5f, POP = 4.1f, WIND = 4.9f, FIRE = 5.9f, THERE = 6.9f, SNAP = 9.2f, BACK = 9.55f;
        float t = z.t, hh = HeroH(); var r = gomuHero.root; r.Vis(t > .22f);

        // where he stands, walking round the table and never through it
        Vector2 eat = new Vector2(-.3f, 1.1f), far = new Vector2(-.6f, 1.95f), p;
        if (t < 1.1f)
        {
            float w = Ph(t, 0, 1.1f), a0 = Mathf.Atan2(gomuFrom.x, gomuFrom.y) * Mathf.Rad2Deg, a1 = Mathf.Atan2(eat.x, eat.y) * Mathf.Rad2Deg, an = Mathf.LerpAngle(a0, a1, w) * Mathf.Deg2Rad;
            float rad = Mathf.Lerp(gomuFrom.magnitude, eat.magnitude, w) + Mathf.Sin(w * Mathf.PI) * .35f * Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(a0, a1)) / 60);
            p = new Vector2(Mathf.Sin(an), Mathf.Cos(an)) * rad;
        }
        else p = Vector2.Lerp(eat, far, Ph(t, 4.25f, 4.85f));
        float face = Mathf.Atan2(-far.x, -far.y), twist = .5f * Ph(t, WIND, WIND + .5f) - .75f * Ph(t, FIRE, FIRE + .12f) + .25f * Ph(t, FIRE + .3f, THERE);
        float yaw = t < 1.1f ? Mathf.LerpAngle(Mathf.Atan2(-gomuFrom.x, -gomuFrom.y) * Mathf.Rad2Deg, face * Mathf.Rad2Deg, Ph(t, .2f, 1.1f)) * Mathf.Deg2Rad : face + twist;
        var fwd = V(Mathf.Sin(face), 0, Mathf.Cos(face));

        // squash and stretch of the whole body: when the bubble pops, when he fires and when the arm slams home
        float sq = GumArm.Boing(t - POP, .16f) - GumArm.Boing(t - FIRE, .12f) + GumArm.Boing(t - BACK, .2f);
        var sc = V(hh * (1 + sq * .6f), hh * (1 - sq), hh * (1 + sq * .6f)); var at = V(TBL.x + p.x, 0, TBL.z + p.y);
        float lean = -.2f * Ph(t, WIND, FIRE - .2f) + .38f * Ph(t, FIRE, FIRE + .12f) - .36f * Ph(t, THERE - .12f, THERE + .05f) + .18f * Ph(t, THERE + .5f, THERE + 1);
        r.localPosition = at; r.localRotation = R.EulerXYZ(0, yaw, 0) * R.EulerXYZ(lean, 0, 0); r.localScale = sc;
        System.Func<Vector3, Vector3> world = v => at + r.localRotation * Vector3.Scale(v, sc); // from his space to the base
        float walkK = t < 1.1f ? 1 : t > 4.25f && t < 4.85f ? .6f : 0, step = Mathf.Sin(t * 13) * .6f * walkK, stance = .3f * Ph(t, WIND - .1f, WIND + .3f) * (1 - Ph(t, 10, 10.4f));
        gomuHero.legL.localRotation = R.EulerXYZ(step - stance - lean, 0, 0); gomuHero.legR.localRotation = R.EulerXYZ(-step + stance - lean, 0, 0);

        // the piece of gum: off the plate, up in his hand, tossed into the mouth, then blown into a bubble
        float ang = -.1f - 1.05f * Ph(t, 1.0f, GRAB) - .55f * Ph(t, GRAB, 2f) - .5f * Ph(t, 2f, 2.15f) + 2.1f * Ph(t, MOUTH, 3.1f);
        gomuHero.armR.localRotation = R.EulerXYZ(ang, 0, -.08f);
        var palm = world(gomuHero.armR.localPosition + gomuHero.armR.localRotation * V(0, -.74f, 0)); var mouth = world(V(0, 1.69f, .17f)); bool bubble = t > 3.2f && t < POP;
        gomuGum.Vis(t > GRAB && t < MOUTH || bubble);
        if (bubble) { float b = .02f + .17f * Ph(t, 3.2f, POP - .1f) + Mathf.Sin(t * 30) * .004f; gomuGum.localPosition = mouth + r.localRotation * V(0, 0, b * hh); gomuGum.Sc1(b * 10 * hh); }
        else { float u = Mathf.Clamp01((t - 2.1f) / (MOUTH - 2.1f)); gomuGum.localPosition = Vector3.Lerp(palm, mouth, u) + V(0, Mathf.Sin(u * Mathf.PI) * .35f, 0); gomuGum.Sc1(.75f * hh); }
        if (!z.f2 && t > MOUTH) { z.f2 = true; Sfx("tick"); }
        if (!z.f1 && t > POP) { z.f1 = true; Sfx("power"); HUD.Flash(.25f); fx.Flare(mouth.x, mouth.y, mouth.z, 0xff7ac0, 2.4f, .35f); }

        // the rubber arm: the sleeve stays on him and everything below the cuff is one stretchy tube
        bool gum = t >= WIND && t < 10.7f; for (int i = 3; i <= 4; i++) gomuHero.armR.GetChild(i).Vis(!gum); // the plain forearm and hand
        gomuArm.Vis(gum); gomuFist.Vis(gum);
        if (gum)
        {
            float rest = .33f * hh, cuff = .34f * hh; var sh = world(gomuHero.armR.localPosition); var down = r.localRotation * R.EulerXYZ(-.1f, 0, -.08f) * V(0, -1, 0);
            var back = (r.localRotation * V(.25f, .1f, -1)).normalized; Vector3 tb = V(TBL.x, 0, TBL.z), end = at + fwd * .5f * hh + V(0, 1.66f * hh, 0);
            gomuArm.Aim(sh, cuff, tb, end); Vector3 dir; bool loop = false; float len;
            if (t < FIRE)
            {   // wind up: the fist creeps further and further behind him and trembles under the pull
                float u = Ph(t, WIND, WIND + .35f), pull = Ph(t, WIND + .2f, FIRE - .15f);
                dir = GumArm.Turn(down, back, u) + V(0, Mathf.Sin(t * 70), Mathf.Cos(t * 57)) * .008f * pull; len = rest + 1.5f * pull;
            }
            else if (t < FIRE + .07f) { float u = (t - FIRE) / .07f; dir = GumArm.Turn(back, gomuArm.dir, u); len = Mathf.Lerp(rest + 1.5f, rest, u); }
            else if (t < BACK)
            {
                float u = Mathf.Clamp01((t - FIRE - .07f) / (THERE - FIRE - .07f)), s = 1 - Mathf.Pow(1 - u, 2.6f);
                if (t > SNAP) s = 1 - Mathf.Pow((t - SNAP) / (BACK - SNAP), 2.4f);
                dir = gomuArm.dir; loop = true; len = Mathf.Lerp(rest, gomuArm.total, s) - .3f * Mathf.Max(0, GumArm.Boing(t - THERE, 1));
                len -= .12f * Ph(t, SNAP - .35f, SNAP) * (t < SNAP ? 1 : 0); // a last tug before it lets go
            }
            else { dir = GumArm.Turn(gomuArm.dir, down, Ph(t, BACK + .35f, 10.6f)); len = rest * (1 + GumArm.Boing(t - BACK, .8f)); }
            dir.Normalize();
            float wob = t < FIRE ? 0 : t < THERE ? .05f : t < SNAP ? .015f + .09f * Mathf.Exp(-2.4f * (t - THERE)) : .1f;
            gomuArm.Shape(sh + dir * cuff, dir, len, loop, hh, wob, t, t > THERE ? (t - THERE) * 5 % 9 : -9);
            gomuHero.armR.localRotation = Quaternion.FromToRotation(V(0, -1, 0), Quaternion.Inverse(r.localRotation) * dir);
            gomuFist.localPosition = gomuArm.tip; gomuFist.Sc1(hh * (1 + .7f * gomuArm.stretch)); if (gomuArm.tipDir.sqrMagnitude > .5f) gomuFist.localRotation = Quaternion.LookRotation(gomuArm.tipDir, Mathf.Abs(gomuArm.tipDir.y) > .95f ? fwd : Vector3.up);
        }
        if (!z.f3 && t > FIRE) { z.f3 = true; Sfx("hookThrow"); Sfx("crash", .25f); fx.Dust(at.x, .15f, at.z, 8, 0xb09a7a, 1, 1.2f); }
        if (z.a0 == 0 && t > THERE) { z.a0 = 1; Sfx("deny"); }
        if (z.a0 == 1 && t > SNAP) { z.a0 = 2; Sfx("hookThrow"); }
        if (z.a0 == 2 && t > BACK) { z.a0 = 3; Sfx("hookHit"); fx.Dust(at.x, .15f, at.z, 8, 0xb09a7a, 1, 1.2f); }

        // the camera: close while he eats, wide for the shot, close on his face for the line, wide again for the snap
        Vector3 wide = V(TBL.x + 2.7f, 2.35f, TBL.z - .8f), wideL = V(TBL.x - .45f, 1.05f, TBL.z + .85f), near = V(TBL.x + 1.5f, 1.85f, TBL.z - .35f), nearL = V(TBL.x - .25f, 1.35f, TBL.z + .85f);
        Vector3 shot = V(TBL.x + .95f, 1.95f, TBL.z + .55f), shotL = V(TBL.x - .5f, 1.52f, TBL.z + 1.75f);
        float k1 = Ph(t, 4.3f, 5.3f), k2 = Ph(t, THERE + .25f, THERE + .8f) * (1 - Ph(t, SNAP - .75f, SNAP - .2f));
        var cp = Vector3.Lerp(Vector3.Lerp(near, wide, k1), shot, k2); var cl = Vector3.Lerp(Vector3.Lerp(nearL, wideL, k1), shotL, k2);
        float jolt = .07f * (GumArm.Kick(t - FIRE) + .6f * GumArm.Kick(t - THERE) + GumArm.Kick(t - BACK));
        cp += V(Mathf.Sin(t * 71), Mathf.Sin(t * 89), Mathf.Cos(t * 63)) * jolt; EzLook(Vector3.Lerp(Eye(), cp, Ph(t, 0, 1.2f)), cl);

        // left arm and head: braced while he aims, arm flung out and a look at the camera when it hits him
        float shock = Ph(t, THERE + .35f, THERE + .7f) * (1 - Ph(t, SNAP - .3f, SNAP));
        float lang = -.1f - 1.3f * Ph(t, WIND, WIND + .4f) + 1.7f * Ph(t, FIRE, FIRE + .15f) - .4f * Ph(t, THERE, THERE + .3f); gomuHero.armL.localRotation = R.EulerXYZ(Mathf.Lerp(lang, -.5f, shock), 0, Mathf.Lerp(.08f, -1.1f, shock));
        var toCam = Quaternion.Inverse(r.localRotation) * (cp - at); float look = Mathf.Clamp(Mathf.Atan2(toCam.x, toCam.z), -1.1f, 1.1f);
        float chew = t > MOUTH && t < 3.2f ? Mathf.Sin(t * 22) * .1f : 0;
        gomuHero.head.localRotation = R.EulerXYZ(chew - .25f * Ph(t, 2.1f, 2.3f) * (1 - Ph(t, MOUTH, MOUTH + .15f)), look * shock + Mathf.Sin(t * 24) * .06f * shock, 0);

        ezSub = t < MOUTH ? "" : t < POP ? "Mmm... chewy" : t < WIND ? "" : t < FIRE ? "Gomu Gomu no..." : t < THERE + .35f ? "PISTOL!!" : t < SNAP ? "isn't this copy righted??" : t < 10f ? "" : "...forget I said anything.";
        if (t >= z.dur)
        {
            ez = null; ezSub = null; Destroy(gomuHero.root.gameObject); gomuArm.Remove(); gomuArm = null; Destroy(gomuFist.gameObject); Destroy(gomuGum.gameObject); gomuHero = null;
            S.dx["gomu"] = 1; CheckAch(); S.Save();
        }
    }
}

// One continuous rubber tube, rebuilt every frame: straight from the cuff, or round the table and back.
class GumArm
{
    const int N = 110, RAD = 12;
    readonly Vector3[] c = new Vector3[N + 1], v = new Vector3[(N + 1) * (RAD + 1)], n = new Vector3[(N + 1) * (RAD + 1)];
    readonly Mesh mesh; readonly Transform tf;
    public Vector3 dir, tip, tipDir; public float total, stretch; // dir and total: where the long way round starts and how long it is
    Vector3 a0, mid, last; float th1, sweep, side, l1, l2, l3; const float ROUND = 1.2f, HIGH = 1.13f; // the loop clears the corners of the table and floats just over its top

    public GumArm(Material m, Transform parent)
    {
        var go = new GameObject("gum arm"); tf = go.transform; tf.SetParent(parent, false); mesh = new Mesh(); mesh.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m;
        var ix = new List<int>(); for (int j = 1; j <= N; j++) for (int i = 1; i <= RAD; i++) { int a = (RAD + 1) * (j - 1) + i - 1, b = (RAD + 1) * j + i - 1; ix.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 }); }
        mesh.vertices = v; mesh.normals = n; mesh.uv = new Vector2[v.Length]; mesh.SetTriangles(ix, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400);
        tf.Vis(false);
    }
    public void Vis(bool on) { tf.Vis(on); }
    public void Remove() { Object.Destroy(mesh); Object.Destroy(tf.gameObject); }

    // a springy ring-out that starts at t = 0
    public static float Boing(float t, float amp) { return t < 0 ? 0 : amp * Mathf.Exp(-6 * t) * Mathf.Cos(t * 26); }
    public static float Kick(float t) { return t < 0 ? 0 : Mathf.Exp(-9 * t); }
    // swing one direction to another, passing below when they are opposite
    public static Vector3 Turn(Vector3 a, Vector3 b, float k) { var d = Vector3.Lerp(a, b, k) + new Vector3(0, -.6f * Mathf.Sin(k * Mathf.PI) * Mathf.Clamp01(-Vector3.Dot(a, b)), 0); return d.normalized; }

    // plan the way round: a straight line that touches the circle round the table, along the circle, and straight off it to the end point
    public void Aim(Vector3 sh, float cuff, Vector3 table, Vector3 end)
    {
        mid = table; last = end; Vector2 s = new Vector2(sh.x - table.x, sh.z - table.z), e = new Vector2(end.x - table.x, end.z - table.z);
        float ts = Mathf.Atan2(s.x, s.y), te = Mathf.Atan2(e.x, e.y), ds = Mathf.Max(ROUND + .02f, s.magnitude), de = Mathf.Max(ROUND + .02f, e.magnitude);
        side = Mathf.DeltaAngle(te * Mathf.Rad2Deg, ts * Mathf.Rad2Deg) >= 0 ? 1 : -1; // leave on the shoulder's side, come back on the other
        th1 = ts + side * Mathf.Acos(ROUND / ds); float th2 = te - side * Mathf.Acos(ROUND / de); sweep = Mathf.Repeat(side * (th2 - th1), R.TAU);
        var p1 = new Vector3(table.x + Mathf.Sin(th1) * ROUND, sh.y, table.z + Mathf.Cos(th1) * ROUND); dir = (p1 - sh).normalized; a0 = sh + dir * cuff;
        l1 = (p1 - a0).magnitude; l2 = sweep * ROUND; l3 = new Vector2(end.x - table.x - Mathf.Sin(th2) * ROUND, end.z - table.z - Mathf.Cos(th2) * ROUND).magnitude; total = l1 + l2 + l3;
    }
    static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }
    Vector3 Way(float d)
    {
        if (d < l1) { var p = a0 + dir * d; p.y = Mathf.Lerp(a0.y, HIGH, Ease(d / l1)); return p; }
        float th = th1 + side * Mathf.Min(d - l1, l2) / ROUND; var q = new Vector3(mid.x + Mathf.Sin(th) * ROUND, HIGH, mid.z + Mathf.Cos(th) * ROUND); if (d <= l1 + l2) return q;
        float u = (d - l1 - l2) / l3; var o = Vector3.LerpUnclamped(q, last, u); o.y = Mathf.Lerp(HIGH, last.y, Ease(u)); return o;
    }

    // build the tube: len long, thin in the middle and full at the cuff and the wrist, with waves (wob) and a bulge that runs along it
    public void Shape(Vector3 from, Vector3 d0, float len, bool loop, float size, float wob, float time, float bulge)
    {
        Centre(from, d0, len, loop, wob, time);
        Vector3 T = (c[1] - c[0]).normalized, U = Vector3.Cross(T, Mathf.Abs(T.y) > .9f ? Vector3.right : Vector3.up).normalized;
        for (int i = 0; i <= N; i++)
        {
            T = (c[Mathf.Min(N, i + 1)] - c[Mathf.Max(0, i - 1)]).normalized; U = (U - T * Vector3.Dot(U, T)).normalized; var B = Vector3.Cross(T, U); // carried along, so it never twists
            float rad = Radius(len * i / N, len, size, bulge);
            for (int j = 0; j <= RAD; j++) { float a = j / (float)RAD * R.TAU; int k = i * (RAD + 1) + j; n[k] = -Mathf.Cos(a) * U + Mathf.Sin(a) * B; v[k] = c[i] + n[k] * rad; }
        }
        tip = c[N]; tipDir = T; mesh.vertices = v; mesh.normals = n;
    }
    public Vector3[] Centre(Vector3 from, Vector3 d0, float len, bool loop, float wob, float time)
    {
        len = Mathf.Max(.05f, len); stretch = Mathf.Clamp01((len - .35f) / 3.5f);
        for (int i = 0; i <= N; i++) { float d = len * i / N; c[i] = loop ? Way(d) : from + d0 * d; }
        if (wob <= 0) return c;
        float amp = wob * Mathf.Clamp01(len / 2); Vector3 prev = c[0];
        for (int i = 1; i < N; i++)
        {
            float d = len * i / N, w = amp * Mathf.Sin(Mathf.PI * i / N); var t = (c[i + 1] - prev).normalized; prev = c[i]; var sideV = new Vector3(t.z, 0, -t.x);
            c[i] += Vector3.up * (w * Mathf.Sin(d * 2.4f - time * 27)) + sideV * (w * .7f * Mathf.Sin(d * 1.7f + time * 21));
        }
        return c;
    }
    public float Radius(float d, float len, float size, float bulge)
    {
        float full = .06f, thin = Mathf.Lerp(full, .044f, stretch), b = (d - bulge) / .22f;
        return size * (thin + (full - thin) * Mathf.Min(1, Mathf.Exp(-d / .3f) + Mathf.Exp(-(len - d) / .22f)) + .02f * Mathf.Exp(-b * b));
    }
}
