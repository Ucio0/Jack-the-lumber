using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;
using Random = UnityEngine.Random;

// The companions. The dog fells trees with its tail, the boar head-butts rocks, the salamander bites
// herbs loose, and each carries its catch to the depot. The cat stays home and sleeps.
public partial class Game
{
    public class PetBody
    {
        public Transform g, bd, hd, tl, jaw, tongue, bed, carry;
        public List<Transform> legs = new List<Transform>(), ears = new List<Transform>(), eyes = new List<Transform>(), tail = new List<Transform>();
        public float x, z, ph, vx, vz, vy, y, yaw, ry, blink = 2, speed; public int via = -1; public bool driven;
    }
    PetBody pet; string petKind; float petT = 4, petHappy, petWake, petAct, petHit; Node petTarget;
    enum Act { Follow, Approach, Attack, Haul }
    Act petState; int petPhase, petRow; Dictionary<string, int> petLoad; float petExtra;
    public static string petFlew; // pets in a row while still in the air; 30 earns that animal its wings
    public static readonly Vector2 CAT_BED = new Vector2(-3.4f, 3.6f);
    public bool PetNear { get { return pet != null && pet.g.gameObject.activeSelf && hypot(pet.x - me.x, pet.z - me.z) < 3.4f && !menu; } }
    public bool CatAsleep { get { return petKind == "cat" && pet != null && pet.g.gameObject.activeSelf && petWake <= 0; } }
    public Vector3 PetPos { get { return pet == null ? Vector3.zero : new Vector3(pet.x, 0, pet.z); } }

    // ---------- bodies: big heads, big glossy eyes, stubby legs
    PetBody MkPet(string k)
    {
        var p = new PetBody(); p.g = Sc.Group(); p.bd = Sc.Group(0, 0, 0, p.g);
        int[] cols = k == "dog" ? new[] { 0xe8ac62, 0xfff0d2, 0x9a5f30 } : k == "cat" ? new[] { 0xc7ccd8, 0xfff4ee, 0x7d8496 }
            : k == "boar" ? new[] { 0x8a5c44, 0xf0b8a6, 0x4a3026 } : new[] { 0xff8a2a, 0xffe6a0, 0xffd21e };
        var fur = M.Std(cols[0], rough: k == "salamander" ? .35f : .92f); var light = M.Std(cols[1], rough: .9f); var dark = M.Std(cols[2], rough: .8f);
        var eye = M.Std(0x1a0f0a, rough: .08f); var wh = M.Basic(Color.white); var pink = M.Std(0xff8fa8, rough: .7f);
        Transform B(float r, Material m, float x, float y, float z, Transform par, float sx = 1, float sy = 1, float sz = 1) { return Sc.Ball(r, m, x, y, z, par, sx, sy, sz); }
        // an eye is a group so it can blink: dark ball and two glints
        void Eye(float x, float y, float z, float r)
        {
            var e = Sc.Group(x, y, z, p.hd); B(r, eye, 0, 0, 0, e, 1, 1.15f, .65f); B(r * .34f, wh, -r * .3f, r * .42f, r * .6f, e); B(r * .17f, wh, r * .32f, -r * .3f, r * .62f, e); p.eyes.Add(e);
        }
        float legH = k == "salamander" ? .13f : .2f;
        if (k == "salamander")
        {
            B(.24f, fur, 0, .24f, 0, p.bd, 1.05f, .72f, 1.55f); B(.2f, light, 0, .2f, .02f, p.bd, 1, .6f, 1.5f);
            for (int i = 0; i < 7; i++) B(.045f + (i % 3) * .012f, dark, (i % 2 == 0 ? 1 : -1) * (.07f + (i % 3) * .03f), .39f - (i % 3) * .012f, .24f - i * .085f, p.bd, 1, .35f, 1.2f);
            p.hd = Sc.Group(0, .34f, .38f, p.bd);
            B(.24f, fur, 0, .03f, .02f, p.hd, 1.22f, .85f, 1.05f);
            foreach (var s in new[] { -1, 1 }) { B(.11f, fur, s * .14f, .17f, .06f, p.hd); Eye(s * .15f, .19f, .15f, .078f); B(.045f, pink, s * .21f, -.01f, .2f, p.hd, 1, .6f, .4f); B(.012f, eye, s * .05f, .05f, .27f, p.hd); }
            p.jaw = Sc.Group(0, -.07f, .02f, p.hd); B(.2f, light, 0, -.02f, .06f, p.jaw, 1.15f, .38f, 1.05f);
            p.tongue = B(.05f, pink, 0, .02f, .2f, p.jaw, 1, .35f, 1.6f);
        }
        else
        {
            B(.3f, fur, 0, .4f, -.02f, p.bd, k == "boar" ? 1.15f : 1, .95f, k == "boar" ? 1.3f : 1.2f); B(.22f, light, 0, .33f, .08f, p.bd, .95f, .8f, 1.15f);
            p.hd = Sc.Group(0, .7f, .32f, p.bd); B(.3f, fur, 0, 0, 0, p.hd, 1.08f, .96f, .98f);
            foreach (var s in new[] { -1, 1 }) { Eye(s * .125f, .02f, .262f, .068f); B(.05f, pink, s * .21f, -.08f, .2f, p.hd, 1, .6f, .5f); }
        }
        if (k == "dog")
        {
            B(.13f, light, 0, -.11f, .24f, p.hd, 1.15f, .82f, 1); B(.048f, eye, 0, -.06f, .36f, p.hd, 1.25f, .85f, .8f); B(.012f, wh, -.015f, -.045f, .395f, p.hd);
            p.jaw = Sc.Group(0, -.16f, .2f, p.hd); B(.07f, light, 0, -.02f, .05f, p.jaw, 1.2f, .5f, 1.2f); p.tongue = B(.045f, pink, 0, -.01f, .13f, p.jaw, 1, .35f, 1.7f);
            foreach (var s in new[] { -1, 1 }) { var e = Sc.Group(s * .25f, .14f, -.02f, p.hd); B(.12f, dark, s * .03f, -.14f, 0, e, .65f, 1.45f, .5f); p.ears.Add(e); }
            B(.1f, light, 0, .12f, .24f, p.hd, .45f, 1.3f, .5f);
            Sc.Mesh(Geo.Torus(.17f, .028f, 8, 24), M.Std(0xd83a3a, rough: .5f), p.bd).At(0, .53f, .24f).Rot(Mathf.PI / 2 - .5f, 0, 0); B(.045f, M.Std(0xffd23f, rough: .25f, metal: .6f), 0, .46f, .39f, p.bd);
        }
        else if (k == "cat")
        {
            B(.085f, light, -.05f, -.1f, .265f, p.hd, 1, .8f, .8f); B(.085f, light, .05f, -.1f, .265f, p.hd, 1, .8f, .8f); B(.028f, pink, 0, -.065f, .335f, p.hd, 1.2f, .8f, .8f);
            foreach (var s in new[] { -1, 1 })
            {
                var e = Sc.Group(s * .18f, .22f, 0, p.hd); Sc.Mesh(Geo.Cone(.12f, .22f, 12), fur, e).At(0, .06f, 0); Sc.Mesh(Geo.Cone(.07f, .15f, 12), pink, e).At(0, .045f, .045f); e.Rot(0, 0, -s * .3f); p.ears.Add(e);
                for (int i = -1; i <= 1; i++) Sc.Box(.2f, .005f, .005f, wh, s * .22f, -.1f + i * .03f, .24f, p.hd).Rot(0, s * .5f, s * i * .18f);
            }
            for (int i = 0; i < 3; i++) B(.1f, dark, 0, .665f - i * .012f, .08f - i * .14f, p.bd, 1.6f, .16f, .35f);
            p.bed = Sc.Group(0, 0, 0, p.g); var cush = M.Std(0xc0435a, rough: .95f);
            Sc.Cyl(.62f, .66f, .08f, cush, 0, .04f, 0, p.bed, 28); Sc.Mesh(Geo.Torus(.58f, .11f, 10, 32), M.Std(0x8f2f45, rough: .95f), p.bed).At(0, .11f, 0).Rot(Mathf.PI / 2, 0, 0);
        }
        else if (k == "boar")
        {
            var sn = Sc.Mesh(Geo.Cylinder(.12f, .14f, .14f, 18), light, p.hd); sn.Rot(Mathf.PI / 2, 0, 0); sn.At(0, -.11f, .3f);
            foreach (var s in new[] { -1, 1 })
            {
                B(.024f, eye, s * .045f, -.11f, .375f, p.hd, .8f, 1.2f, .5f); Sc.Mesh(Geo.Cone(.028f, .11f, 10), light, p.hd).At(s * .14f, -.14f, .26f).Rot(0, 0, -s * .5f);
                var e = Sc.Group(s * .2f, .22f, -.02f, p.hd); Sc.Mesh(Geo.Cone(.1f, .18f, 12), dark, e).At(0, .05f, 0); e.Rot(0, 0, -s * .6f); p.ears.Add(e);
            }
            for (int i = 0; i < 6; i++) Sc.Mesh(Geo.Cone(.06f, .16f, 8), dark, p.bd).At(0, .7f - Mathf.Abs(i - 2) * .02f, .16f - i * .1f);
        }
        foreach (var (x, z) in new[] { (-.17f, .21f), (.17f, .21f), (-.17f, -.21f), (.17f, -.21f) })
        {
            var lizard = k == "salamander"; var l = Sc.Group(lizard ? x * 1.15f : x, legH + .04f, z, p.bd);
            if (lizard) { float s = Mathf.Sign(x); Sc.Cyl(.055f, .045f, .16f, fur, s * .06f, -.05f, 0, l, 10).Rot(0, 0, s * .9f); B(.06f, fur, s * .12f, -.12f, .02f, l, 1.1f, .55f, 1.2f); for (int i = -1; i <= 1; i++) B(.022f, light, s * .12f + i * .04f, -.13f, .085f, l); }
            else { Sc.Cyl(.078f, .065f, legH, k == "boar" ? dark : fur, 0, -legH * .45f, 0, l, 12); B(.08f, k == "boar" ? dark : light, 0, -legH - .005f, .025f, l, 1.05f, .65f, 1.25f); }
            p.legs.Add(l);
        }
        // the tail is a chain, so a wag ripples down it
        p.tl = Sc.Group(0, k == "salamander" ? .24f : .48f, k == "salamander" ? -.33f : -.36f, p.bd);
        var at = p.tl; int n = k == "boar" ? 2 : k == "salamander" ? 6 : 5;
        for (int i = 0; i < n; i++)
        {
            float len = k == "boar" ? .06f : k == "salamander" ? .12f : .09f, r = k == "salamander" ? .11f - i * .016f : k == "cat" ? .055f : k == "boar" ? .025f : .075f - i * .008f;
            var seg = Sc.Group(0, 0, i == 0 ? 0 : -len, at); B(r, k == "dog" && i == n - 1 ? light : k == "cat" && i == n - 1 ? dark : fur, 0, 0, -len * .5f, seg, 1, 1, Mathf.Max(1, len / Mathf.Max(.02f, r)));
            if (k == "salamander" && i % 2 == 0) B(r * .45f, dark, 0, r * .8f, -len * .5f, seg, 1, .5f, 1.4f);
            p.tail.Add(seg); at = seg;
        }
        if (k == "boar") B(.045f, dark, 0, 0, -.07f, at);
        p.carry = k == "boar" ? Sc.Group(0, .32f, 0, p.hd) : k == "salamander" ? Sc.Group(0, -.04f, .28f, p.hd) : Sc.Group(0, -.17f, .34f, p.hd);
        p.g.Sc1(k == "boar" ? 1.2f : k == "cat" ? .9f : k == "salamander" ? 1.05f : 1); p.x = me.x + 1.8f; p.z = me.z + 1.8f; return p;
    }

    public void PetIt()
    {
        if (pet == null || menu || !PetNear) return;
        if (petKind == "parrot") { PetParrot(); return; }
        petRow = pet.y > 0 || pet.vy > 0 ? petRow + 1 : 1;
        petHappy = 45; petWake = 8; S.pt++; pet.vy = 3;
        if (petRow == 30) { petFlew = petKind; CheckAch(); petFlew = null; }
        for (int i = 0; i < 3; i++) HUD.Floater("♥", Painter.Hex("#ff7a9a"), HUD.vw / 2 + rnd(-60, 60), HUD.vh * .5f + rnd(-20, 20), rnd(22, 34), -90, 1200, rnd(-20, 20));
        Sfx("collect"); if (S.pt % 10 == 1) HUD.Toast("Happy " + PETS[petKind].n.ToLower() + "! " + (petKind == "cat" ? "It purrs." : "It works faster for a while."), 3); S.Save();
    }

    // ---------- movement: eased velocity and smooth turning, through the gates like the crew
    float PetMove(float tx, float tz, float sp, float dt, float stop = 0)
    {
        var to = Route(pet.x, pet.z, ref pet.via, tx, tz); bool last = (to - new Vector2(tx, tz)).sqrMagnitude < .01f;
        float dx = to.x - pet.x, dz = to.y - pet.z, d = hypot(dx, dz), left = d - (last ? stop : 0);
        if (left > .05f) { float v = Mathf.Min(sp, 1.5f + left * (last ? 4 : 40)); pet.vx += (dx / d * v - pet.vx) * ease(9, dt); pet.vz += (dz / d * v - pet.vz) * ease(9, dt); pet.driven = true; }
        return hypot(tx - pet.x, tz - pet.z);
    }
    void PetFace(float tx, float tz) { pet.yaw = Mathf.Atan2(tx - pet.x, tz - pet.z); }
    void PetDrop()
    {
        petState = Act.Follow; petTarget = null; petLoad = null; petExtra = 0;
        if (pet != null) foreach (Transform c in pet.carry) Destroy(c.gameObject);
    }
    string PetRealm { get { return petKind == "dog" ? "wood" : petKind == "boar" ? "mine" : petKind == "salamander" ? "herb" : null; } }
    float PetDamage(string rl)
    {
        return .7f * (float)Rules.EdgeMul() * (1 + S.up[Data.ToolUp(rl)] * .8f) * (1 + Rules.Ab("dmg")) * (1 + Rules.GearDmg(rl)) * (1 + Rules.FgDmg(rl));
    }

    // what the pet picks up once its target gives way
    void PetTake(Node t)
    {
        var K = t.Kd; int n = DropCount(t); petLoad = new Dictionary<string, int> { { K.item, n } };
        petExtra = ITEMS[K.item].v * n * (DIST[t.d].val - 1);
        if (t.herb) HerbCut(t, false, true); else if (t.rock) Shatter(t, false, true); else { Fell(t); t.carried = true; }
        var c = pet.carry;
        if (t.herb) { var m = wld.HerbBundle(K.item); m.SetParent(c, false); m.At(0, 0, 0).Rot(0, 0, .5f); m.Sc1(.8f); }
        else if (t.rock) { for (int i = 0; i < 3; i++) { var m = Sc.Mesh(wld.chunk, FX.ItemMat(K.item), c); m.At(i == 2 ? 0 : (i * 2 - 1) * .1f, i == 2 ? .13f : 0, 0).Rot(i, i * 2, 0); m.Sc1(.95f); } }
        else { var m = Sc.Mesh(wld.logGeo, wld.logMat, c); m.Sc1(.55f); }
        petState = Act.Haul; Sfx("collect");
    }

    void PetTick(float dt)
    {
        string want = S.pet != null && PETS.ContainsKey(S.pet) ? S.pet : null;
        if (want != petKind) { PetDrop(); if (pet != null) { Destroy(pet.g.gameObject); pet = null; } petKind = want; petT = 3; petWake = 0; if (want != null) pet = want == "parrot" ? MkParrot() : MkPet(want); }
        if (pet == null) return;
        if (petKind == "cat") { CatTick(dt); return; }
        if (petKind == "parrot") { ParrotTick(dt); return; }
        float dm = hypot(pet.x - me.x, pet.z - me.z);
        if (dm > 40 && petState == Act.Follow) { pet.x = me.x + 2; pet.z = me.z + 2; }
        if (menu) return;
        if (petHappy > 0) petHappy -= dt; petT -= dt; petWake -= dt;
        bool works = realm == PetRealm;
        if (!works && petState != Act.Follow) PetDrop();
        float quick = petHappy > 0 ? 1.3f : 1;

        if (works && petState == Act.Follow && petT <= 0 && petWake <= 6)
        {
            Node best = null; float bd = 1e9f;
            foreach (var t in realm == "wood" ? wld.trees : realm == "herb" ? wld.herbs : wld.rocks)
            {
                if (t.state != "up" || !t.g.gameObject.activeSelf || !Open(t.d) || Blocked(t)) continue;
                float d = hypot(t.x - pet.x, t.z - pet.z) + hypot(t.x - me.x, t.z - me.z) * .6f; // stay around the player
                if (hypot(t.x - me.x, t.z - me.z) < 22 && d < bd) { bd = d; best = t; }
            }
            if (best != null) { petTarget = best; petState = Act.Approach; petPhase = 0; petAct = 0; } else petT = 1.5f;
        }
        float jawOpen = petKind == "dog" && petState == Act.Follow ? .25f + Mathf.Sin(clock * 9) * .08f : 0, headDip = 0, headOut = 0, wiggle = 0, crouch = 0;
        if (petState == Act.Approach || petState == Act.Attack)
        {
            var t = petTarget;
            if (t == null || t.state != "up" || !t.g.gameObject.activeSelf) { petState = Act.Follow; petT = .5f; }
            else
            {
                float dx = t.x - pet.x, dz = t.z - pet.z, d = hypot(dx, dz); if (d == 0) d = 1;
                float stand = petKind == "boar" ? 1.5f : petKind == "dog" ? 1.25f : .85f;
                if (petState == Act.Approach)
                {
                    if (PetMove(t.x, t.z, 7 * quick, dt, stand) < stand + .25f) { petState = Act.Attack; petPhase = 0; petAct = 0; petHit = 0; }
                }
                else
                {
                    petAct += dt * quick;
                    if (petKind == "dog")
                    {
                        // turn its back to the tree, then thump it with a wagging tail
                        pet.yaw = Mathf.Atan2(-dx, -dz);
                        if (petAct > .45f) { wiggle = 1; crouch = .06f; petHit += dt * quick; jawOpen = .35f; if (petHit > .55f) { petHit = 0; PetStrike(t, PetDamage("wood") * .7f, "chop"); } }
                    }
                    else if (petKind == "boar")
                    {
                        PetFace(t.x, t.z);
                        if (petPhase == 0) { PetMove(t.x - dx / d * 4.5f, t.z - dz / d * 4.5f, 4.5f * quick, dt); if (d > 3.8f || petAct > .9f) { petPhase = 1; petAct = 0; } }
                        else if (petPhase == 1) // paw the ground
                        {
                            headDip = .35f; crouch = .08f; pet.legs[0].Rot(-.7f + Mathf.Sin(clock * 22) * .6f, 0, 0);
                            if (Random.value < dt * 14) fx.Dust(pet.x, .15f, pet.z, 1, 0x9a9288, .5f, .2f);
                            if (petAct > .5f) { petPhase = 2; petAct = 0; }
                        }
                        else if (petPhase == 2)
                        {
                            headDip = .6f; pet.vx = dx / d * 13 * quick; pet.vz = dz / d * 13 * quick; pet.driven = true;
                            if (Random.value < dt * 30) fx.Dust(pet.x, .15f, pet.z, 2, 0xb0a890, .7f, .2f);
                            if (d < stand || petAct > .8f) { pet.vx = -dx / d * 5; pet.vz = -dz / d * 5; pet.vy = 1.8f; petPhase = 3; petAct = 0; me.shake = Mathf.Max(me.shake, .1f); fx.Wave(t.x, t.z, 0xe0d8c8, 2.2f); PetStrike(t, PetDamage("mine") * 1.8f, "pick"); }
                        }
                        else { headDip = -.2f; if (petAct > .45f) { petPhase = 0; petAct = 0; } }
                    }
                    else
                    {
                        // lunge, snap shut, tug
                        PetFace(t.x, t.z); float c = (petAct % .8f) / .8f;
                        headOut = c < .35f ? -.08f * c / .35f : c < .5f ? .3f : .3f * Mathf.Max(0, 1 - (c - .5f) / .5f);
                        jawOpen = c < .45f ? Mathf.Min(1, c / .25f) : 0; wiggle = c > .5f ? .5f : 0;
                        int bite = Mathf.FloorToInt((petAct + .4f) / .8f); if (bite > petPhase) { petPhase = bite; PetStrike(t, PetDamage("herb"), "snip"); }
                    }
                    if (petState == Act.Attack && t.hp <= 0 && t.state == "up") PetTake(t);
                    if (petState == Act.Attack && petKind != "boar" && d > stand + 1.2f) petState = Act.Approach;
                }
            }
        }
        else if (petState == Act.Haul)
        {
            jawOpen = petKind == "boar" ? 0 : .3f; headDip = petKind == "boar" ? -.1f : -.15f;
            if (PetMove(0, 0, 8 * quick, dt, 2.8f) < 3.6f)
            {
                long c = Rules.Pay(petLoad, petExtra); Earn(c); foreach (var kv in petLoad) S.mat[kv.Key] = State.Get(S.mat, kv.Key) + kv.Value; vil.Deliver(petLoad, new Vector2(pet.x, pet.z));
                HUD.Floater(PETS[petKind].n + " delivered +" + Rules.N(c), Painter.Hex("#ffd23f"), HUD.vw / 2, HUD.vh * .28f, 22, -40, 1800); Sfx("sell");
                PetDrop(); petT = petHappy > 0 ? .8f : 2.5f; pet.vy = 2.6f;
            }
        }
        if (petState == Act.Follow)
        {
            if (dm > 3.2f) PetMove(me.x, me.z, Mathf.Min(11, 2 + dm * 2), dt, 2.4f);
            else if (dm < 1.3f && dm > .01f) PetMove(pet.x + (pet.x - me.x), pet.z + (pet.z - me.z), 1.8f, dt);
            else if (hypot(pet.vx, pet.vz) < .4f) PetFace(me.x, me.z); // sit and look up at you
        }
        PetPose(dt, jawOpen, headDip, headOut, wiggle, crouch, petState == Act.Follow && hypot(pet.vx, pet.vz) < .3f && petWake <= 0 && petKind == "dog" ? 1 : 0);
    }
    void PetStrike(Node t, float dmg, string sound)
    {
        t.hp -= dmg; t.healT = 5; Sfx(sound, Near(t));
        float f0 = me.fovK, k0 = me.kick, s0 = me.stop;
        if (t.herb) HerbStrike(t, false); else Strike(t, false, pet.x, pet.z);
        me.fovK = f0; me.kick = k0; me.stop = s0;
    }

    void PetPose(float dt, float jawOpen, float headDip, float headOut, float wiggle, float crouch, float sit)
    {
        pet.x += pet.vx * dt; pet.z += pet.vz * dt; float drag = pet.driven ? 1 : Mathf.Exp(-6 * dt); pet.vx *= drag; pet.vz *= drag; pet.driven = false;
        float sp = hypot(pet.vx, pet.vz); pet.speed += (sp - pet.speed) * ease(10, dt);
        if (sp > .5f && petState != Act.Attack) pet.yaw = Mathf.Atan2(pet.vx, pet.vz);
        float go = Mathf.Clamp01(pet.speed / 3); pet.ph += dt * (6 + pet.speed * 1.5f);
        for (int i = 0; i < pet.legs.Count; i++)
        {
            if (petKind == "boar" && petState == Act.Attack && petPhase == 1 && i == 0) continue;
            float off = i == 0 || i == 3 ? 0 : Mathf.PI, sw = Mathf.Sin(pet.ph + off) * .75f * go;
            if (petKind == "salamander") pet.legs[i].Rot(sw * .3f, sw * .8f, 0); else pet.legs[i].Rot(sit > 0 && i > 1 ? -1.3f : sw, 0, 0);
        }
        if (pet.vy != 0 || pet.y > 0) { pet.vy -= 12 * dt; pet.y = Mathf.Max(0, pet.y + pet.vy * dt); if (pet.y == 0) pet.vy = 0; }
        float dy = pet.yaw - pet.ry; dy = Mathf.Atan2(Mathf.Sin(dy), Mathf.Cos(dy)); pet.ry += dy * ease(12, dt);
        float hop = petKind == "salamander" ? 0 : Mathf.Abs(Mathf.Sin(pet.ph)) * .07f * go;
        pet.g.At(pet.x, pet.y + hop, pet.z); pet.g.RotY(pet.ry);
        // body: breathing, leaning into turns, wiggling
        float breathe = 1 + Mathf.Sin(clock * (petHappy > 0 ? 7 : 2.6f)) * .02f;
        pet.bd.localScale = new Vector3(1, breathe, 1); pet.bd.At(wiggle * Mathf.Sin(clock * 17) * .05f, -crouch - sit * .03f, 0);
        pet.bd.Rot(-sit * .28f + (petKind == "dog" && wiggle > 0 ? .14f : 0) + Mathf.Cos(pet.ph * 2) * .04f * go,
            wiggle * Mathf.Sin(clock * 17) * .22f + (petKind == "salamander" ? Mathf.Sin(pet.ph) * .14f * go : 0), clamp(-dy * .2f * go, -.2f, .2f));
        float wagSpeed = wiggle > 0 ? 24 : petHappy > 0 ? 18 : petState != Act.Follow ? 12 : 5, wagAmp = wiggle > 0 ? .55f : petKind == "salamander" ? .22f + go * .1f : petHappy > 0 ? .45f : .25f;
        for (int i = 0; i < pet.tail.Count; i++) pet.tail[i].Rot(petKind == "dog" && i == 0 ? .75f - wiggle * .5f : petKind == "dog" ? .1f : petKind == "cat" ? .22f : 0, Mathf.Sin(clock * wagSpeed - i * .7f) * wagAmp, 0);
        pet.hd.localPosition = new Vector3(0, (petKind == "salamander" ? .34f : .7f) - headDip * .18f - hop * .4f, (petKind == "salamander" ? .38f : .32f) + headOut);
        float tilt = petHappy > 0 && petState == Act.Follow ? Mathf.Sin(clock * 3.5f) * .16f : Mathf.Sin(clock * .7f) * .05f;
        pet.hd.Rot(headDip * .7f + sit * .2f + (petHappy > 0 && petState == Act.Follow ? -.18f : 0), petState == Act.Follow ? Mathf.Sin(clock * .9f) * .14f * (1 - go) : 0, tilt);
        if (pet.jaw != null) pet.jaw.Rot(jawOpen * .7f, 0, 0);
        if (pet.tongue != null) pet.tongue.Vis(jawOpen > .1f && petState != Act.Haul);
        for (int i = 0; i < pet.ears.Count; i++) { var e = pet.ears[i]; float s = i == 0 ? -1 : 1; e.Rot(-go * .5f + Mathf.Sin(pet.ph * 2) * .15f * go, 0, s * (petKind == "dog" ? .25f + Mathf.Sin(pet.ph * 2) * .25f * go : petKind == "boar" ? -.6f : -.3f)); }
        pet.blink -= dt; if (pet.blink < -.12f) pet.blink = rnd(1.5f, 4.5f);
        foreach (var e in pet.eyes) e.Sc3(1, pet.blink < 0 ? .12f : 1, 1);
    }

    // the cat naps on its cushion at home; petting wakes it for a bit
    void CatTick(float dt)
    {
        pet.g.Vis(realm == "base"); pet.x = CAT_BED.x; pet.z = CAT_BED.y; pet.vx = pet.vz = 0;
        if (realm != "base" || menu) return;
        if (petHappy > 0) petHappy -= dt; petWake -= dt;
        bool awake = petWake > 0;
        if (pet.vy != 0 || pet.y > 0) { pet.vy -= 12 * dt; pet.y = Mathf.Max(0, pet.y + pet.vy * dt); if (pet.y == 0) pet.vy = 0; }
        if (awake) PetFace(me.x, me.z); else pet.yaw = 2.4f;
        float dy = pet.yaw - pet.ry; dy = Mathf.Atan2(Mathf.Sin(dy), Mathf.Cos(dy)); pet.ry += dy * ease(5, dt);
        pet.g.At(pet.x, pet.y, pet.z); pet.g.RotY(pet.ry); pet.bed.At(0, -pet.y / .9f, 0); pet.bed.RotY(-pet.ry);
        float br = Mathf.Sin(clock * 1.8f);
        pet.bd.At(0, awake ? .07f : -.05f, 0); pet.bd.localScale = new Vector3(1 + (awake ? 0 : br * .025f), 1 + br * (awake ? .012f : .05f), 1);
        for (int i = 0; i < pet.legs.Count; i++) { pet.legs[i].Rot(awake ? (i > 1 ? -1.3f : 0) : -1.45f, 0, 0); pet.legs[i].Sc3(1, awake ? 1 : .6f, 1); }
        pet.hd.localPosition = awake ? new Vector3(0, .72f, .3f) : new Vector3(.06f, .46f + br * .012f, .38f);
        pet.hd.Rot(awake ? -.1f : .3f, 0, awake ? Mathf.Sin(clock * 3) * .15f : .28f);
        for (int i = 0; i < pet.tail.Count; i++) pet.tail[i].Rot(i == 0 ? (awake ? .9f : 0) : awake ? .15f : 0, awake ? Mathf.Sin(clock * 3 - i * .6f) * .25f : .55f, 0);
        pet.blink -= dt; if (pet.blink < -.12f) pet.blink = rnd(1.5f, 4.5f);
        foreach (var e in pet.eyes) e.Sc3(1, awake && pet.blink >= 0 ? 1 : .1f, 1);
    }
}
