using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;

// Throwing the tool (G) and the grappling hook (3) from index.html.
public partial class Game
{
    // x, y, z: where the hook is; fly/flyT: the throw out; taut: rope sag (0 slack, 1 tight); hb/pb: the worker or pet it is stuck to
    public class Hook { public float x, y, z, stand, t, fly, flyT, taut, rs, d0, size; public bool boss; public Helper hb; public PetBody pb; }
    class Thrown { public Transform g, inner; public Vector3 v; public float life, spin; public bool pick, back; public int tool; public int phase; public float pt; public HashSet<object> got = new HashSet<object>(); }
    public static Hook hook; public static float hookCD, hookMax = 3, throwCD, throwMax = 1.65f; float hookBoss;
    readonly List<Thrown> thrown = new List<Thrown>();
    public static bool fling; // after a hook release you keep your momentum until you land
    Transform hookHead; LineRenderer hookRope; Material metalMat; const int ROPE = 14;
    // the camera in web coordinates, kept from the last frame
    Vector3 camP; Quaternion camQ = Quaternion.identity;
    Vector3 CamDir() { return camQ * Vector3.back; }

    float HookRange() { return 22 + S.up["grapr"] * 5; }
    float HookCool() { return Mathf.Max(1, 3 - S.up["grapcd"] * .35f); }
    // distance along the ray to an upright cylinder (side or top), infinity when it misses
    static float RayCyl(Vector3 o, Vector3 d, float cx, float cz, float r, float y0, float y1)
    {
        float a = d.x * d.x + d.z * d.z, px = o.x - cx, pz = o.z - cz, b = px * d.x + pz * d.z, disc = b * b - a * (px * px + pz * pz - r * r);
        if (a < 1e-6f || disc < 0) return float.PositiveInfinity;
        float l = (-b - Mathf.Sqrt(disc)) / a; if (l < 0) return float.PositiveInfinity;
        float y = o.y + d.y * l; if (y >= y0 && y <= y1) return l;
        if (d.y < 0 && y > y1) { float top = (y1 - o.y) / d.y; if (hypot(px + d.x * top, pz + d.z * top) <= r) return top; }
        return float.PositiveInfinity;
    }

    // distance along the ray to an upright ellipsoid (radius r sideways, ry up and down), infinity when it misses
    static float RayBlob(Vector3 o, Vector3 d, float cx, float cy, float cz, float r, float ry)
    {
        float k = r / Mathf.Max(.01f, ry); // squash y so the ellipsoid is a sphere
        var p = new Vector3(o.x - cx, (o.y - cy) * k, o.z - cz); var q = new Vector3(d.x, d.y * k, d.z);
        float a = q.sqrMagnitude, b = Vector3.Dot(p, q), c = p.sqrMagnitude - r * r, disc = b * b - a * c;
        if (a < 1e-6f || disc < 0) return float.PositiveInfinity;
        float l = (-b - Mathf.Sqrt(disc)) / a; return l < 0 ? float.PositiveInfinity : l;
    }

    void ToolsInit()
    {
        if (hookRope != null) return;
        metalMat = M.Std(0xc9d0d6, metal: .85f, rough: .3f);
        hookRope = Sc.Group().gameObject.AddComponent<LineRenderer>(); hookRope.useWorldSpace = false; hookRope.positionCount = ROPE;
        hookRope.widthMultiplier = .035f; hookRope.numCapVertices = 2; hookRope.material = M.Std(0xb08a52, rough: .8f, doubleSide: true); hookRope.generateLightingData = true;
        hookRope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        hookHead = Sc.Group(); Sc.Mesh(Geo.Cone(.07f, .22f, 6), metalMat, hookHead, false);
        var c = Sc.Mesh(Geo.Torus(.07f, .016f, 6, 12, Mathf.PI * 1.4f), metalMat, hookHead, false); c.At(0, -.1f, 0); c.RotY(Mathf.PI / 2);
        hookRope.enabled = false; hookHead.Vis(false);
    }

    public void Grapple()
    {
        if (menu || cine != null || me.stun > 0 || hook != null) return; ToolsInit();
        if (hookCD > 0) { Sfx("deny"); return; }
        // the hook goes exactly where the crosshair points: the nearest thing the view ray really touches.
        // The camera is posed again right now, so a mouse move in this same frame is already counted
        PoseCam();
        Vector3 d = CamDir(), o = camP; float R_ = HookRange(), near = R_ + Vector3.Distance(camP, eyeP), minL = third ? Vector3.Distance(camP, eyeP) + .6f : 1.5f; Hook best = null;
        System.Func<float, float, float, float, float, Hook> cand = (x, z, r, y0, y1) =>
        {
            float l = RayCyl(o, d, x, z, r, y0, y1); if (l >= near || l < minL) return null;
            near = l; var q = o + d * l; return best = new Hook { x = q.x, y = q.y, z = q.z, stand = .5f };
        };
        // a crown is a rounded blob, not a tall drum: the ray must really cross the leaves
        System.Func<float, float, float, float, float, Hook> blob = (x, z, r, y0, y1) =>
        {
            float l = RayBlob(o, d, x, (y0 + y1) / 2, z, r, (y1 - y0) / 2); if (l >= near || l < minL) return null;
            near = l; var q = o + d * l; return best = new Hook { x = q.x, y = q.y, z = q.z, stand = .5f };
        };
        Hook h;
        if (bs != null && !bs.dead && (h = cand(bs.x, bs.z, bs.r, 0, bs.hy * 1.4f)) != null) { h.boss = true; h.stand = 1.2f; }
        if (realm != "base") foreach (var t in wld.NodesOf(realm)) if (!t.dig && t.state == "up" && t.g.gameObject.activeSelf && Open(t.d) && Allowed(t.x, t.z))
        {
            if (t.herb) { cand(t.x, t.z, .4f * t.s, 0, 1.4f * t.s); continue; }
            if (t.rock) { var b = t.bodyBounds(); cand(t.x, t.z, Mathf.Min(b.extents.x, b.extents.z), 0, b.max.y); continue; }
            cand(t.x, t.z, new[] { .32f, .55f, .22f }[t.k] * t.s, 0, 6 * t.s); // trunk
            if (t.leaves.gameObject.activeSelf) blob(t.x, t.z, new[] { .8f, 1.7f, .85f }[t.k] * t.s, new[] { 3.4f, 4f, 4.4f }[t.k] * t.s, new[] { 8f, 7f, 8f }[t.k] * t.s); // crown
        }
        // buildings: the village in the base, the camp and depot elsewhere (same shapes the player bumps into)
        System.Action<float, float, float> bld = (cx, cz, r) => cand(cx, cz, r * .9f, 0, 3.2f);
        if (realm == "base") vil.Collide(bld); else if (realm == "hunt") { foreach (var sd in huntSolid) bld(sd.x, sd.z, sd.y / .9f * .9f); foreach (var ht in huntTrees) { cand(ht.x, ht.z, .4f * ht.sc, 0, ht.h * ht.sc); if (ht.palm) blob(ht.x, ht.z, 1.6f * ht.sc, ht.h * .85f * ht.sc, ht.h * 1.05f * ht.sc); else blob(ht.x, ht.z, 2.6f * ht.sc, (ht.h - .4f) * ht.sc, (ht.h + 2f) * ht.sc); } } else { foreach (var x in new[] { -1.8f, 0, 1.8f }) bld(x, -3.8f, 1.3f); if (realm == "isle") foreach (var sd in World.isleSolid) if (Allowed(sd.x, sd.z)) bld(sd.x, sd.z, sd.y); }
        // pets and workers: you fly to them, and the hook follows them while they move
        if (pet != null && petKind != "parrot" && pet.g.gameObject.activeSelf && (h = cand(pet.x, pet.z, .35f, 0, .9f)) != null) { h.pb = pet; h.stand = 1.2f; }
        foreach (var w in helpers) if (w.g.gameObject.activeInHierarchy && (h = cand(w.x, w.z, .32f, 0, 1.95f)) != null) { h.hb = w; h.stand = 1.2f; }
        if (d.y < -.05f) { float l = o.y / -d.y; if (l < near && l > minL) { float gx = o.x + d.x * l, gz = o.z + d.z * l; if (Allowed(gx, gz)) best = new Hook { x = gx, y = 0, z = gz, stand = .3f }; } }
        if (best == null) return; // nothing in reach, e.g. aiming at the sky
        best.flyT = Mathf.Clamp(Vector3.Distance(o, V(best.x, best.y, best.z)) / 60, .1f, .35f);
        me.insp = 0; drop = false; hook = best; Sfx("hookThrow"); hookCD = hookMax = HookCool(); Sfx("creak"); HUD.Flash(.15f);
    }
    public static bool drop; // after letting go in the air you fall straight down, with no steering until you land
    // Space while hooked: let go. In the air that stops you dead sideways and gravity does the rest
    public void HookCancel()
    {
        if (hook == null) return; hook = null; Sfx("step");
        if (me.y <= 0) return;
        me.vx = me.vz = 0; me.vy = Mathf.Min(me.vy, 0); fling = false; drop = true;
    }
    // rope from the hand to the hook: sags and wiggles while slack, pulls straight once it bites
    void HookVis(Hook h, float p)
    {
        var hand = third ? eyeP + camQ * V(.3f, -.45f, -.35f) : camP + camQ * V(.35f, -.3f, -.6f); var end = V(h.x, h.y, h.z); if (p < 1) end = Vector3.Lerp(hand, end, p);
        var dir = end - hand; float L = dir.magnitude; if (L < .01f) L = .01f; dir /= L;
        var side = Vector3.Cross(dir, Vector3.up); if (side.sqrMagnitude < 1e-4f) side = Vector3.right; side.Normalize();
        float slack = 1 - h.taut, sag = slack * Mathf.Min(1.2f, L * .12f), wav = slack * Mathf.Min(.25f, L * .03f);
        for (int i = 0; i < ROPE; i++)
        {
            float u = i / (float)(ROPE - 1), env = Mathf.Sin(Mathf.PI * u);
            hookRope.SetPosition(i, hand + dir * (L * u) + Vector3.down * (sag * env) + side * (wav * env * Mathf.Sin(u * 9 - clock * 22)));
        }
        hookHead.localPosition = end; hookHead.localRotation = Quaternion.FromToRotation(Vector3.up, dir); hookRope.enabled = true; hookHead.Vis(true);
    }
    void HookStep(float dt)
    {
        var h = hook;
        if (h.fly < h.flyT)
        {
            h.fly += dt; me.vx *= .85f; me.vz *= .85f; float p = Mathf.Min(1, h.fly / h.flyT); HookVis(h, 1 - (1 - p) * (1 - p) * (1 - p));
            if (h.fly >= h.flyT) { Sfx("hookHit"); me.shake = Mathf.Max(me.shake, .15f); }
            return;
        }
        h.taut = Mathf.Min(1, h.taut + dt * 7); if ((h.rs -= dt) <= 0) { h.rs = .11f; Sfx("reel"); }
        h.t += dt;
        if (h.pb != null || h.hb != null)
        {   // stuck to someone: follow them, let go if they are gone
            if ((h.pb != null && h.pb != pet) || (h.hb != null && (!helpers.Contains(h.hb) || !h.hb.g.gameObject.activeInHierarchy))) { hook = null; return; }
            h.x = h.pb != null ? h.pb.x : h.hb.x; h.z = h.pb != null ? h.pb.z : h.hb.z;
        }
        HookVis(h, 1);
        float tx = h.x, tz = h.z, ty = Mathf.Max(0, Mathf.Min(8, h.y - 1.5f)), dx = tx - me.x, dz = tz - me.z, dh = hypot(dx, dz);
        if (h.d0 == 0) h.d0 = Mathf.Max(1, dh);
        // glide: speed ramps up, path arcs over the middle of the trip; velocity is eased so turns and stops are smooth
        float prog = 1 - Mathf.Clamp01(dh / h.d0), dy = ty + 1.6f * Mathf.Sin(Mathf.PI * prog) * Mathf.Clamp01(h.d0 / 12) - me.y, len = hypot(dh, dy);
        if (len <= h.stand + .6f || h.t > 1.8f)
        {   // arrive: keep some of the swing so it flows into walking
            hook = null; me.vx *= .45f; me.vz *= .45f; me.vy = h.y > 1 ? 3 : Mathf.Max(me.vy * .5f, 0); fling = me.y > 0; if (h.boss) hookBoss = 1.6f; return;
        }
        float sp = Mathf.Min(34, 10 + 60 * h.t) * Mathf.Min(1, .35f + len / 6), k = ease(14, dt);
        var want = V(dx, dy, dz) / len * sp; if (dh < h.stand) want.x = want.z = 0;
        me.vx += (want.x - me.vx) * k; me.vz += (want.z - me.vz) * k; me.vy += (want.y - me.vy) * k;
        if (!Allowed(me.x + me.vx * dt, me.z + me.vz * dt)) { hook = null; me.vx = me.vz = 0; me.vy = Mathf.Min(me.vy, 0); return; }
        me.y = Mathf.Max(0, me.y + me.vy * dt); me.fovK = Mathf.Max(me.fovK, 2);
    }
    public void ThrowTool()
    {
        if (menu || cine != null || realm == "base") return; ToolsInit();
        if (throwCD > 0 || me.equip < .5f) { if (throwCD > 0) Sfx("deny"); return; }
        me.insp = 0; bool pick = tool == 1, sickle = tool == SICKLE, shovel = tool == SHOVEL; var g = Sc.Group(); var inner = Sc.Group(0, 0, 0, g);
        Sc.Cyl(.03f, .035f, .9f, wld.beam, 0, 0, 0, inner, 8);
        var metal = hands.head; // the thrown tool is the same metal as the one in your hand
        if (pick)
        {
            Sc.Box(.1f, .12f, .14f, metal, 0, .44f, 0, inner);
            foreach (var side in new[] { 1, -1 }) // front and back arm, each drooping into a sharp point
            {
                Sc.Box(.07f, .085f, .3f, metal, 0, .43f, side * .2f, inner).Rot(side * .2f, 0, 0);
                Sc.Mesh(Geo.Cone(.042f, .2f, 8), hands.tipped ? hands.trim : metal, inner).At(0, .375f, side * .435f).Rot(side * (Mathf.PI / 2 + .25f), 0, 0);
            }
        }
        else if (shovel)
        {
            var bl = Sc.Mesh(Geo.Extrude(Hands.ShovelShape(), .024f, .006f, .006f, 2).Translate(0, 0, -.012f), metal, inner); bl.At(0, .36f, 0); bl.Rot(0, Mathf.PI / 2, 0).Sc1(1.25f);
            if (hands.tipped) { var ed = Sc.Mesh(Geo.Extrude(Hands.ShovelShape(true), .034f, .005f, .005f, 2).Translate(0, 0, -.017f), hands.trim, inner); ed.At(0, .36f, 0); ed.Rot(0, Mathf.PI / 2, 0).Sc1(1.25f); }
        }
        else if (sickle)
        {
            var bl = Sc.Mesh(Geo.Extrude(Hands.SickleShape(1), .024f, .006f, .006f, 2).Translate(0, 0, -.012f), metal, inner); bl.At(0, .4f, 0); bl.Rot(0, Mathf.PI / 2, 0).Sc3(1.15f, 1.15f, 1);
            if (hands.tipped) { var ed = Sc.Mesh(Geo.Extrude(Hands.SickleShape(.4f, 1, false), .034f, .005f, .005f, 2).Translate(0, 0, -.017f), hands.trim, inner); ed.At(0, .4f, 0); ed.Rot(0, Mathf.PI / 2, 0).Sc3(1.15f, 1.15f, 1); }
        }
        else
        {
            Sc.Box(.05f, .34f, .4f, metal, 0, .34f, .2f, inner);
            if (hands.tipped) Sc.Box(.058f, .36f, .09f, hands.trim, 0, .34f, .38f, inner);
        }
        PoseCam(); var d = CamDir(); var p = eyeP + d * .9f; p.y -= .22f; g.localPosition = p;
        thrown.Add(new Thrown { g = g, inner = inner, v = d * 30, life = 2, pick = pick, tool = shovel ? SHOVEL : tool == SICKLE ? SICKLE : pick ? 1 : 0 });
        throwCD = 1.65f / (1 + S.up["swing"] * .1f) / (1 + S.up["thrcd"] * .08f) / (Rules.Buff("coffee") ? 1.6f : 1); throwMax = throwCD; me.equip = -.35f; me.kick = 1; Sfx("chop");
    }

    void ThrowTick(float dt)
    {
        throwCD = Mathf.Max(0, throwCD - dt); hookCD = Mathf.Max(0, hookCD - dt); hookBoss = Mathf.Max(0, hookBoss - dt);
        if (hook == null && hookRope != null && hookRope.enabled) { hookRope.enabled = false; hookHead.Vis(false); }
        for (int i = thrown.Count - 1; i >= 0; i--)
        {
            var o = thrown[i]; var pos = o.g.localPosition; var prev = pos; o.life -= dt;
            // boomerang: after the first hit the tool carries on past the target, then swings round and flies home straight back through it
            if (o.phase == 1) { o.pt -= dt; o.v *= Mathf.Exp(-5f * dt); if (o.pt <= 0) { o.phase = 2; o.back = true; o.got.Clear(); o.life = 3; } }
            else if (o.phase == 2) { var to = new Vector3(me.x, 1.2f, me.z) - pos; o.v = to.normalized * 32; }
            else o.v.y -= 7 * dt;
            pos += o.v * dt; o.g.localPosition = pos;
            if (o.v.sqrMagnitude > 1e-6f) o.g.localRotation = Quaternion.LookRotation(o.v); o.spin += dt * 22; o.inner.localRotation = EulerXYZ(o.spin, 0, 0);
            float dmg = Damage(o.tool == SHOVEL ? "isle" : o.tool == SICKLE ? "herb" : o.pick ? "mine" : "wood", false) * 2.2f * (1 + S.up["thrdmg"] * .15f); bool hit = false; int n = o.phase == 1 ? 0 : Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(prev, pos) / .6f));
            for (int k = 1; k <= n && !hit; k++)
            {
                var q = Vector3.Lerp(prev, pos, k / (float)n);
                if (bs != null && !bs.dead && !o.got.Contains(bs) && ToolOf(bs) == o.tool && hypot(q.x - bs.x, q.z - bs.z) < bs.r + .4f && q.y < bs.hy * 1.5f && q.y > 0)
                { hit = true; o.got.Add(bs); bs.hp -= dmg; BossHit(bs, false, dmg); HUD.Floater(Mathf.Round(dmg).ToString(), Painter.Hex("#ffe08a"), HUD.vw / 2, HUD.vh * .4f, 30, -50, 700); if (bs.hp <= 0) BossDie(); break; }
                foreach (var m in minions) if (!o.got.Contains(m) && hypot(q.x - m.x, q.z - m.z) < 1 && q.y < 1.4f) { hit = true; o.got.Add(m); MinionDie(m); break; }
                if (realm == "hunt" && o.tool == 0 && !o.pick) foreach (var bt in beasts) if (!bt.dead && !o.got.Contains(bt) && hypot(q.x - bt.x, q.z - bt.z) < bt.radius + .4f && q.y < bt.eye * 2 + .5f && q.y > 0) { hit = true; o.got.Add(bt); HuntStrike(bt, 2f); break; }
                if (hit) break;
                var list = realm == "wood" ? wld.trees : realm == "mine" ? wld.rocks : realm == "herb" ? wld.herbs : realm == "isle" ? wld.digs : null; if (list == null) continue;
                foreach (var t in list)
                    if (!o.got.Contains(t) && ToolOf(t) == o.tool && (!t.dig || t.found && q.y < .9f) && t.state == "up" && t.g.gameObject.activeSelf && Open(t.d) && !Blocked(t) && hypot(t.x - q.x, t.z - q.z) < (t.rock ? 1.3f : .8f * t.s) + (o.phase == 2 ? .35f : 0) && q.y < (t.rock ? 1.8f : t.herb ? 2.2f : 6))
                    {
                        hit = true; o.got.Add(t); t.hp -= dmg * .5f; t.healT = 3; Sfx(t.dig ? "dig" : t.rock ? "pick" : t.herb ? "snip" : "chop"); // a throw is 1.1x a swing on trees, rocks and herbs, 2.2x on enemies
                        if (t.dig) { DigStrike(t, false); if (t.hp <= 0) DigOut(t, true); }
                        else if (t.herb) { HerbStrike(t, false); if (t.hp <= 0) HerbCut(t, true); }
                        else { Strike(t, false, q.x, q.z); if (t.hp <= 0) { if (t.rock) Shatter(t); else Fell(t, true); } }
                        break;
                    }
            }
            if (hit && S.up["boom"] > 0) { if (o.phase == 0) { o.phase = 1; o.pt = .18f; o.life = 3; hit = false; } else if (o.phase == 2) hit = false; }
            if (hit || (pos.y < .15f && o.phase == 0) || o.life <= 0 || (o.back && hypot(pos.x - me.x, pos.z - me.z) < 1.2f))
            {
                if (!hit && pos.y < .15f) { fx.Dust(pos.x, .2f, pos.z, 3, 0xa89068, .6f, .2f); Sfx("step"); }
                Del(o.g); thrown.RemoveAt(i);
            }
        }
    }
}
