using System;
using System.Collections.Generic;
using UnityEngine;

// Game data, copied from the web game's tables (KINDS, ROCKS, RAW, DIST, ITEMS, SHOP).
public class Kind { public string n, item; public float hp; public int drops; public int bark, col; }

public class District
{
    public string n; public bool rock; public int k, ri; public string rl;
    public int goal, val, reward; public float hp;
    public int tint = -1, col = -1, vein = -1; public float size = 1;
}

public class ShopItem { public string g, k, n, d; public int c; public float m; public int max; }

public static class Data
{
    public const int NR = 15;
    public const float SEC = 360f / NR, HALF = SEC / 2, ROUT = 65, GWD = 5.4f;

    public static readonly Kind[] KINDS = {
        new Kind{n="Pine",hp=3,drops=3,item="pine",bark=0x8a6a52},
        new Kind{n="Oak",hp=8,drops=4,item="oak",bark=0x5e4c3a},
        new Kind{n="Birch",hp=5,drops=3,item="birch",bark=0xffffff}};
    public static readonly Kind[] ROCKS = {
        new Kind{n="Stone",hp=4,drops=3,item="stone",col=0x8d9094},
        new Kind{n="Coal",hp=8,drops=3,item="coal",col=0x4a4a4e},
        new Kind{n="Iron",hp=14,drops=3,item="iron",col=0x8a7a6c},
        new Kind{n="Crystal",hp=20,drops=2,item="gem",col=0x6a7290}};

    // name, rock?, kind, extras (tint, size, col, vein)
    static readonly object[][] RAW = {
        new object[]{"Pine Grove",0,0}, new object[]{"Stone Quarry",1,0}, new object[]{"Birch Meadow",0,2,"tint",0xb8e060}, new object[]{"Oak Wood",0,1}, new object[]{"Clay Banks",1,0,"col",0xa5623f},
        new object[]{"Coal Pit",1,1}, new object[]{"Willow Fen",0,2,"tint",0x7fd08a,"size",1.1f}, new object[]{"Frost Firs",0,0,"tint",0xdcefff}, new object[]{"Granite Cliffs",1,0,"col",0xb59a98}, new object[]{"Iron Ridge",1,2},
        new object[]{"Maple Heights",0,1,"tint",0xff7a3a}, new object[]{"Amber Pines",0,0,"tint",0xffb048,"size",1.1f}, new object[]{"Copper Hills",1,2,"col",0xb8683c}, new object[]{"Salt Flats",1,0,"col",0xe8e2d4}, new object[]{"Crystal Cavern",1,3},
        new object[]{"Cherry Grove",0,2,"tint",0xff9ac8}, new object[]{"Ancient Oaks",0,1,"tint",0xff8a58,"size",1.25f}, new object[]{"Obsidian Fields",1,1,"col",0x2c2236}, new object[]{"Golden Birches",0,2,"tint",0xffd23f,"size",1.2f}, new object[]{"Dragon's Vein",1,2,"vein",0xff3a28,"col",0x4a2c28},
        new object[]{"Redwood Ridge",0,0,"tint",0xd8785a,"size",1.3f}, new object[]{"Slate Falls",1,0,"col",0x59657a}, new object[]{"Moonlit Birches",0,2,"tint",0xbcd0ff,"size",1.1f}, new object[]{"Sulfur Springs",1,1,"col",0x9a8a2a}, new object[]{"Emerald Vale",0,1,"tint",0x40e08a,"size",1.2f},
        new object[]{"Mithril Deep",1,2,"col",0x8fb8d8}, new object[]{"Spirit Willows",0,2,"tint",0xc8a0ff,"size",1.3f}, new object[]{"Ruby Hollow",1,3,"col",0x8a3048}, new object[]{"World Tree Grove",0,1,"tint",0xfff0a0,"size",1.5f}, new object[]{"Heart of the Mountain",1,2,"vein",0xffe040,"col",0x2a2a3a}};

    public static readonly District[] DIST = Build();
    static District[] Build()
    {
        var l = new List<District>();
        foreach (var rl in new[] { "wood", "mine" })
        {
            int ri = 0;
            foreach (var r in RAW)
            {
                bool rock = (int)r[1] == 1; if (rock != (rl == "mine")) continue;
                float H = 4f * Mathf.Pow(1.4f, ri) * (rock ? 1.15f : 1f);
                int k = (int)r[2];
                var d = new District { n = (string)r[0], rock = rock, k = k, ri = ri, rl = rl, goal = 14 + ri * 4, hp = H / (rock ? ROCKS : KINDS)[k].hp, val = 2 + 3 * ri, reward = 50 * (2 + 3 * ri) };
                for (int i = 3; i + 1 < r.Length; i += 2)
                {
                    var key = (string)r[i];
                    if (key == "tint") d.tint = (int)r[i + 1]; else if (key == "col") d.col = (int)r[i + 1]; else if (key == "vein") d.vein = (int)r[i + 1]; else if (key == "size") d.size = (float)r[i + 1];
                }
                l.Add(d); ri++;
            }
        }
        return l.ToArray();
    }

    public static readonly Dictionary<string, (string n, int v, bool ore)> ITEMS = new Dictionary<string, (string, int, bool)> {
        {"pine",("Pine",1,false)},{"oak",("Oak",1,false)},{"birch",("Birch",1,false)},{"stone",("Stone",1,true)},{"coal",("Coal",1,true)},{"iron",("Iron",1,true)},{"gem",("Gem",1,true)}};

    public static readonly ShopItem[] SHOP = {
        new ShopItem{g="Tools",k="axe",n="Sharper axe",d="Axe hits harder",c=30,m=1.8f},
        new ShopItem{g="Tools",k="pick",n="Tempered pickaxe",d="Pickaxe hits harder",c=30,m=1.8f},
        new ShopItem{g="Tools",k="swing",n="Quick hands",d="Swing 10% faster",c=60,m=1.9f,max=10},
        new ShopItem{g="Tools",k="luck",n="Lucky strike",d="8% more chance of a double hit",c=120,m=2,max=8},
        new ShopItem{g="Tools",k="bonus",n="Rich veins",d="10% more chance of an extra drop",c=100,m=1.9f,max=10},
        new ShopItem{g="Character",k="bag",n="Bigger backpack",d="Carry 6 more items",c=20,m=1.6f},
        new ShopItem{g="Character",k="boots",n="Trail boots",d="Walk faster",c=40,m=1.8f,max=10},
        new ShopItem{g="Character",k="reach",n="Long arms",d="Gather items from farther away",c=45,m=1.8f,max=8},
        new ShopItem{g="Character",k="grapcd",n="Quick winch",d="Grapple cooldown 0.35s shorter",c=300,m=2.2f,max=5},
        new ShopItem{g="Character",k="grapr",n="Long cable",d="Grapple range +5",c=250,m=2,max=6},
        new ShopItem{g="Character",k="luckorb",n="Four-leaf clover",d="Power-ups appear more often",c=150,m=2,max=6},
        new ShopItem{g="Character",k="long",n="Lasting charm",d="Power-ups last 15% longer",c=130,m=2,max=8},
        new ShopItem{g="Trade and land",k="saw",n="Better saw blade",d="Wood sells for 25% more",c=90,m=1.9f},
        new ShopItem{g="Trade and land",k="cart",n="Delivery cart",d="Sells a full backpack for you, keeping 50% (+12.5% per level)",c=220,m=2.4f,max=4},
        new ShopItem{g="Trade and land",k="smelt",n="Ore smelter",d="Stone, coal and iron sell for 25% more",c=90,m=1.9f},
        new ShopItem{g="Trade and land",k="seeds",n="Forester's seeds",d="Trees grow back sooner",c=60,m=1.8f,max=12},
        new ShopItem{g="Trade and land",k="geo",n="Prospector's survey",d="Rocks come back sooner",c=60,m=1.8f,max=12},
        new ShopItem{g="Helpers",k="train",n="Helper training",d="Helpers move and work 20% faster",c=400,m=2.2f,max=8}};

    // seasons and realm lighting
    public class Season { public string n, e; public Vector3 hor, zen; public float cov; public int fog; public float dens, sun; public Vector3 grass; public int part; public float psz, pv, sway; }
    public static readonly Season[] SEAS = {
        new Season{n="Spring",e="🌸",hor=new Vector3(.90f,.78f,.72f),zen=new Vector3(.26f,.46f,.78f),cov=.52f,fog=0xb4b89c,dens=.9f,sun=3.5f,grass=new Vector3(1.3f,1.5f,.9f),part=0xffb8d0,psz=.2f,pv=.8f,sway=1.1f},
        new Season{n="Summer",e="☀️",hor=new Vector3(.86f,.70f,.52f),zen=new Vector3(.20f,.40f,.80f),cov=.60f,fog=0xac9c88,dens=.9f,sun=3.9f,grass=new Vector3(1,1,1),part=0xfff2a0,psz=.09f,pv=-.15f,sway=.4f},
        new Season{n="Autumn",e="🍂",hor=new Vector3(.95f,.60f,.36f),zen=new Vector3(.32f,.32f,.50f),cov=.38f,fog=0xb48a64,dens=1.1f,sun=3.0f,grass=new Vector3(2.4f,1.3f,.4f),part=0xe0782a,psz=.26f,pv=1.1f,sway=1.5f},
        new Season{n="Winter",e="❄️",hor=new Vector3(.80f,.84f,.90f),zen=new Vector3(.44f,.52f,.64f),cov=.2f,fog=0xc4ccd4,dens=1.6f,sun=2.3f,grass=new Vector3(0,0,0),part=0xffffff,psz=.17f,pv=1.5f,sway=.7f}};
    public class Env { public int fog; public float dens; public int floor; public float sun; }
    public static readonly Dictionary<string, Env> ENV = new Dictionary<string, Env> {
        {"base",new Env{fog=0xb8a890,dens=.012f,floor=0xffffff,sun=3.4f}},
        {"wood",new Env{fog=0xac9c88,dens=.015f,floor=0xffffff,sun=3.4f}},
        {"mine",new Env{fog=0x8c7c70,dens=.019f,floor=0x8a8078,sun=2.7f}}};
    // leaf colour per kind per season
    public static readonly Vector3[][] LEAFK = {
        new[]{new Vector3(1.1f,1.25f,.9f),new Vector3(1,1,1),new Vector3(1.2f,.9f,.6f),new Vector3(5,5.5f,6.3f)},
        new[]{new Vector3(1.5f,1.9f,.9f),new Vector3(1,1,1),new Vector3(5,1.9f,.3f),new Vector3(1,1,1)},
        new[]{new Vector3(1.4f,1.6f,.9f),new Vector3(1,1,1),new Vector3(4.6f,3,.3f),new Vector3(1,1,1)}};
}

// The saved state (only what the ported parts use so far).
public class State
{
    public long run, life;
    public Dictionary<string, int> mat = new Dictionary<string, int>();
    public int coins, houses, pl, br, necklaces, rings;
    public Dictionary<string, int> made = new Dictionary<string, int> { { "wood", 0 }, { "stone", 0 }, { "gem", 0 }, { "iron", 0 } };
    public int rebirths;
    public int total, mined;
    public float extra;
    public string rl = "base";
    public Dictionary<string, int> lv = new Dictionary<string, int> { { "wood", 0 }, { "mine", 0 } };
    public Dictionary<string, int> pg = new Dictionary<string, int> { { "wood", 0 }, { "mine", 0 } };
    public Dictionary<string, int> inv = new Dictionary<string, int> { { "pine", 0 }, { "oak", 0 }, { "birch", 0 }, { "stone", 0 }, { "coal", 0 }, { "iron", 0 }, { "gem", 0 } };
    public Dictionary<string, int> up = new Dictionary<string, int>();
    public Dictionary<string, int> pk = new Dictionary<string, int>();
    public string cls = "";
    public State() { foreach (var s in Data.SHOP) up[s.k] = 0; foreach (var k in new[] { "wblood", "wcrit", "wharvest", "wmarket", "wbounty", "mblood", "mcrit", "mharvest", "mmarket", "mbounty", "gold", "head", "meals", "beds", "soil", "feet", "dream" }) pk[k] = 0; }
    string RK { get { return Game.realm == "mine" ? "mine" : "wood"; } }
    public int level { get { return lv[RK]; } set { lv[RK] = value; } }
    public int prog { get { return pg[RK]; } set { pg[RK] = value; } }
    public int Bag() { int n = 0; foreach (var v in inv.Values) n += v; return n; }
    public int Cap() { return 12 + up["bag"] * 6; }
}
