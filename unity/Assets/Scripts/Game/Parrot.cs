using System.Collections.Generic;
using UnityEngine;
using static R;
using static Data;
using Random = UnityEngine.Random;

// The parrot: 10% more treasure while it is with you. It never walks: it circles you and now and then sits on your shoulder.
public partial class Game
{
    public const string PARROT_ACH = "Did you see any treasures from up there?";
    public static float ParrotLoot { get { return S.pet == "parrot" ? 1.1f : 1; } }
    // it only joins somebody who already has every other companion
    public static bool ParrotReady { get { foreach (var k in PETS.Keys) if (k != "parrot" && State.Get(S.pets, k) == 0) return false; return true; } }

    enum Par { Fly, Land, Sit }
    Par par; float parT, parA, parY, parFold, parFlap, parBank; readonly Transform[] parWing = new Transform[2], parRoll = new Transform[2];
    PetBody MkParrot()
    {
        var p = new PetBody(); p.g = Sc.Group(); p.bd = Sc.Group(0, 0, 0, p.g);
        Material red = M.Std(0xe0301e, rough: .75f), yel = M.Std(0xffc928, rough: .75f, doubleSide: true), blue = M.Std(0x1f6ad8, rough: .7f, doubleSide: true), redD = M.Std(0xc02418, rough: .8f, doubleSide: true), white = M.Std(0xf6efe4, rough: .8f), horn = M.Std(0x2a2624, rough: .35f), eye = M.Std(0x140c08, rough: .08f), glint = M.Basic(Color.white), foot = M.Std(0x5a5450, rough: .8f);
        Transform B(float r, Material m, float x, float y, float z, Transform par_, float sx = 1, float sy = 1, float sz = 1) { return Sc.Ball(r, m, x, y, z, par_, sx, sy, sz); }
        B(.1f, red, 0, 0, 0, p.bd, .95f, 1.05f, 1.45f); B(.085f, red, 0, .035f, .08f, p.bd); B(.07f, yel, 0, .03f, -.07f, p.bd, 1.1f, .8f, 1.2f);
        p.hd = Sc.Group(0, .115f, .14f, p.bd); B(.082f, red, 0, 0, 0, p.hd, .95f, 1, 1.05f);
        foreach (var s in new[] { -1, 1 }) { B(.05f, white, s * .038f, 0, .035f, p.hd, .8f, 1, .9f); var e = Sc.Group(s * .071f, .017f, .04f, p.hd); B(.017f, eye, 0, 0, 0, e); B(.006f, glint, s * .009f, .008f, .009f, e); p.eyes.Add(e); }
        // the hooked beak: a thick upper half bending over a small lower one
        B(.04f, white, 0, .004f, .075f, p.hd, .8f, .9f, 1); Sc.Mesh(World.Stick(V(0, .0f, .09f), V(0, -.05f, .118f), .028f, .006f), horn, p.hd); p.jaw = Sc.Group(0, -.03f, .06f, p.hd); B(.022f, horn, 0, -.006f, .02f, p.jaw, .9f, .7f, 1.2f);
        for (int i = 0; i < 3; i++) Sc.Mesh(World.Blade(V(0, .06f, -.02f - i * .015f), V((i - 1) * .3f, 1, -.7f), .07f, .025f), redD, p.hd);
        // wings: red shoulders, a yellow band and long blue flight feathers
        for (int w = 0; w < 2; w++)
        {
            float s = w == 0 ? -1 : 1; var o = parWing[w] = Sc.Group(s * .075f, .05f, .03f, p.bd); var r = parRoll[w] = Sc.Group(0, 0, 0, o); B(.05f, red, s * .06f, 0, 0, r, 1.7f, .35f, 1.1f);
            for (int i = 0; i < 5; i++) Sc.Mesh(World.Blade(V(s * (.03f + i * .035f), .008f, .02f), V(s * (.35f + i * .12f), 0, -1), .15f, .06f), redD, r);
            for (int i = 0; i < 5; i++) Sc.Mesh(World.Blade(V(s * (.06f + i * .04f), .003f, -.01f), V(s * (.4f + i * .2f), 0, -1), .2f, .055f), yel, r);
            for (int i = 0; i < 7; i++) Sc.Mesh(World.Blade(V(s * (.07f + i * .035f), -.002f, 0), V(s * (.3f + i * .26f), 0, -1), .24f + i * .022f, .05f), blue, r);
        }
        p.tl = Sc.Group(0, .01f, -.13f, p.bd); for (int i = 0; i < 5; i++) Sc.Mesh(World.Blade(Vector3.zero, V((i - 2) * .1f, -.05f - i % 2 * .04f, -1), .42f - Mathf.Abs(i - 2) * .07f, .045f), i % 2 == 0 ? redD : blue, p.tl);
        foreach (var s in new[] { -1, 1 }) { var l = Sc.Group(s * .04f, -.09f, 0, p.bd); Sc.Cyl(.011f, .011f, .05f, foot, 0, -.01f, 0, l, 6); for (int i = -1; i <= 1; i++) Sc.Mesh(World.Stick(V(0, -.035f, 0), V(i * .02f, -.042f, .045f), .008f, .004f), foot, l); p.legs.Add(l); }
        p.carry = Sc.Group(0, 0, 0, p.g); p.g.Sc1(1.15f); p.x = me.x + 1; p.z = me.z + 1; parY = 5; par = Par.Fly; parT = 12; parFold = 0; return p;
    }

    // where it sits: on your left shoulder, out of the way of the crosshair behind you
    Vector3 Shoulder { get { float h = HeroH(); return new Vector3(me.x - Mathf.Cos(me.yaw) * .235f * h, me.y + 1.535f * h + .13f, me.z + Mathf.Sin(me.yaw) * .235f * h); } }
    void ParrotTick(float dt)
    {
        if (petHappy > 0) petHappy -= dt; petWake -= dt; parT -= dt; var sh = Shoulder; var pos = new Vector3(pet.x, parY, pet.z); var was = pos;
        if ((pos - sh).sqrMagnitude > 900) pos = was = sh + Vector3.up * 3; // you went through a portal
        if (par == Par.Fly)
        {
            parA += dt * (petHappy > 0 ? 1.5f : 1); float r = 2.35f + Mathf.Sin(clock * .37f) * .45f;
            var to = new Vector3(me.x + Mathf.Sin(parA) * r, me.y + 2.35f + Mathf.Sin(clock * .8f) * .35f, me.z + Mathf.Cos(parA) * r); pos = Vector3.Lerp(pos, to, ease(3.2f, dt));
            if (parT <= 0) { if (hook == null && me.y <= .05f && bs == null && cine == null) { par = Par.Land; parT = 4; } else parT = 3; }
        }
        else if (par == Par.Land)
        {
            float d = Vector3.Distance(pos, sh); pos = Vector3.MoveTowards(pos, sh + Vector3.up * Mathf.Clamp(d - .25f, 0, .5f), (2.2f + d * 2.5f + hypot(me.vx, me.vz)) * dt); // glides in from above
            if (d < .12f) { par = Par.Sit; parT = rnd(25, 45); } else if (parT <= 0) { par = Par.Fly; parT = 10; }
        }
        else { pos = sh; if (parT <= 0 || bs != null) TakeOff(rnd(30, 60)); }
        bool sit = par == Par.Sit; var v = dt > 0 ? (pos - was) / dt : Vector3.zero; pet.x = pos.x; parY = pos.y; pet.z = pos.z; pet.vx = pet.vz = 0;
        float sp = hypot(v.x, v.z); if (sit) pet.yaw = me.yaw + Mathf.PI; else if (sp > .3f) pet.yaw = Mathf.Atan2(v.x, v.z);
        float dy = pet.yaw - pet.ry; dy = Mathf.Atan2(Mathf.Sin(dy), Mathf.Cos(dy)); pet.ry = sit ? pet.ry + dy * ease(20, dt) : pet.ry + dy * ease(7, dt);
        parFold += ((sit ? 1 : 0) - parFold) * ease(9, dt); parBank += (clamp(-dy * .9f, -.5f, .5f) * (sit ? 0 : 1) - parBank) * ease(5, dt);
        // a few beats, then a short glide; it beats hard while climbing or landing
        bool glide = par == Par.Fly && v.y < .4f && Mathf.Repeat(clock, 3.4f) > 2.2f; parFlap += dt * (par == Par.Land ? 19 : 13); float beat = glide ? .16f : Mathf.Sin(parFlap) * .85f + .1f;
        pet.g.At(pos.x, pos.y + (sit || glide ? 0 : -Mathf.Sin(parFlap) * .025f), pos.z); pet.g.RotY(pet.ry); pet.g.Vis(!me.ko);
        pet.bd.Vis(!sit || third && cine == null); // from your own eyes a bird on your shoulder is only a red blur
        float dance = petHappy > 0 ? Mathf.Sin(clock * 6) : 0; pet.bd.Rot(Mathf.Lerp(par == Par.Land ? -.5f : clamp(-v.y * .1f, -.3f, .3f), -.75f, parFold), 0, parBank + dance * .12f * parFold); pet.bd.At(0, .02f * Mathf.Abs(dance) * parFold, 0);
        for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; parWing[i].At(s * (.075f + .02f * parFold), .05f, .03f); parWing[i].Rot(0, s * .2f * parFold, s * beat * (1 - parFold)); parRoll[i].Rot(0, 0, s * -1.35f * parFold); parRoll[i].Sc3(Mathf.Lerp(1, .6f, parFold), 1, Mathf.Lerp(1, .85f, parFold)); }
        foreach (var l in pet.legs) l.Rot(Mathf.Lerp(1.1f, .75f, parFold), 0, 0); pet.tl.Rot(-.05f + parFold * .15f + Mathf.Sin(clock * 2) * .04f, 0, 0);
        // the head stays level and looks about
        float look = sit ? Mathf.Sin(Mathf.Floor(clock * .7f) * 2.4f) * .7f : 0; parLook += (look - parLook) * ease(9, dt); pet.hd.Rot(.7f * parFold + dance * .18f, parLook, sit ? parLook * .25f : 0); pet.jaw.Rot(petHappy > 43.6f ? .3f + .3f * Mathf.Sin(clock * 26) : 0, 0, 0);
        pet.blink -= dt; if (pet.blink < -.1f) pet.blink = rnd(1.5f, 4.5f); foreach (var e in pet.eyes) e.Sc3(1, pet.blink < 0 ? .1f : 1, 1);
    }
    float parLook, parPet = -9;
    void TakeOff(float air) { par = Par.Fly; parT = air; parA = Mathf.Atan2(pet.x - me.x, pet.z - me.z); fx.Burst(pet.x, parY, pet.z, Kit.Flat(0xe0301e), 4, 1.2f); }
    // E: off your shoulder and round you, or a pat while it flies past. Thirty in a row earn the hidden achievement
    void PetParrot()
    {
        if (par != Par.Fly) TakeOff(rnd(30, 50)); else parT = Mathf.Max(parT, 10);
        petRow = clock - parPet < 1 ? petRow + 1 : 1; parPet = clock; // in a row, like the other pets: a second without a pat starts over
        petHappy = 45; S.pt++; Sfx("squawk"); if (petRow == 30) { petFlew = "parrot"; CheckAch(); petFlew = null; }
        for (int i = 0; i < 3; i++) HUD.Floater("♥", Painter.Hex("#ff7a9a"), HUD.vw / 2 + rnd(-60, 60), HUD.vh * .5f + rnd(-20, 20), rnd(22, 34), -90, 1200, rnd(-20, 20));
        if (S.pt % 10 == 1) HUD.Toast("Happy parrot! It flies a few rounds for you.", 3); S.Save();
    }
}
