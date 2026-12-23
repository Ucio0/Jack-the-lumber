using System;
using System.Collections.Generic;
using UnityEngine;

// Game data, copied from the web game's tables (KINDS, ROCKS, RAW, DIST, ITEMS, SHOP).
public class Kind { public string n, item; public float hp; public int drops; public int bark, col; }

public class District
{
    // the numbers of the first round; past it they grow by formula (see Endless.cs)
    public string bn; public bool rock; public int k, ri; public string rl;
    public int goal0, val0, reward0; public float hp0;
    int L { get { return Rules.Loop(rl); } }
    double Past(double g) { int c = Data.Count(rl); return Math.Pow(g, L * c + ri - c + 1); } // growth since the last district of the first round
    District Last { get { return Data.DIST[Data.First(rl) + Data.Count(rl) - 1]; } }
    public string n { get { return L > 0 ? Rules.LoopName(rl) + " " + bn : bn; } }
    public int num { get { return L * Data.Count(rl) + ri + 1; } }
    public int goal { get { return Rules.Twist(rl, 3) ? goal0 * 3 / 2 : goal0; } }
    public float val { get { return L > 0 ? (float)(Last.val0 * Past(Rules.CoinGrow(rl))) : val0; } }
    public long reward { get { return L > 0 ? Rules.Sat(Last.reward0 * Past(Rules.CoinGrow(rl)) * (Rules.Twist(rl, 3) ? 2 : 1)) : reward0; } }
    public float hp { get { return L > 0 ? (float)(Last.hp0 * Last.Kd.hp * Past(Rules.HpGrow(rl)) / Kd.hp) : hp0; } }
    public bool herb, dig;
    public Kind Kd { get { return Data.KindOf(rock, herb, k, dig); } }
    public string mat; public int tint = -1, col = -1, vein = -1; public float size = 1;
}

public class ShopItem { public string g, k, n, d; public int c; public float m; public int max; }

public static partial class Data
{
    public const int NR = 15;
    public const float ROUT = 65, GWD = 5.4f;
    public const int NH = 10; // the herb realm has fewer, wider and tougher districts
    public static readonly string[] REALMS = { "wood", "mine", "herb", "isle" };
    public static int Count(string rl) { return rl == "herb" ? NH : NR; }
    public static int First(string rl) { return rl == "isle" ? 2 * NR + NH : rl == "herb" ? 2 * NR : rl == "mine" ? NR : 0; }
    public static float Sec(string rl) { return 360f / Count(rl); }
    public static Kind KindOf(bool rock, bool herb, int k, bool dig = false) { return (dig ? LOOT : herb ? HERBS : rock ? ROCKS : KINDS)[k]; }

    // one herb per herb district, in unlocking order; col = bloom colour, bark = stem colour
    public static readonly Kind[] HERBS = {
        new Kind{n="Thyme",hp=6,drops=3,item="thyme",col=0xc89ad8,bark=0x6a7a4a},
        new Kind{n="Chicory",hp=8,drops=3,item="chicory",col=0x6aa0ff,bark=0x5a7a3a},
        new Kind{n="Coneflower",hp=10,drops=3,item="coneflower",col=0xe0569a,bark=0x4a7a38},
        new Kind{n="Silkweed",hp=12,drops=3,item="silkweed",col=0xf0d8e0,bark=0x7a9a5a},
        new Kind{n="Wire Fiber",hp=16,drops=3,item="wirefiber",col=0xd8c060,bark=0x8a8a4a},
        new Kind{n="Frost Hemp",hp=18,drops=3,item="hemp",col=0x8fd0ff,bark=0x4a7a8a},
        new Kind{n="Fungus",hp=20,drops=3,item="fungus",col=0xd86a3a,bark=0xe8dcc0},
        new Kind{n="Viper's Bugloss",hp=24,drops=3,item="bugloss",col=0x6a4ae0,bark=0x4a6a3a},
        new Kind{n="Firebloom",hp=28,drops=3,item="firebloom",col=0xff3a20,bark=0x6a8a3a},
        new Kind{n="Wild Ginseng",hp=34,drops=2,item="ginseng",col=0xffe08a,bark=0xc8a06a}};
    static readonly string[] HERB_DN = { "Thyme Slopes", "Chicory Meadow", "Coneflower Field", "Silkweed Marsh", "Wire Thicket", "Frost Hemp Rows", "Fungus Hollow", "Bugloss Heights", "Firebloom Badlands", "Ginseng Shrine" };
    // what differs between the three classes, by realm: perk prefix, tool upgrade and class name
    public static string Pre(string rl) { return rl == "isle" ? "i" : rl == "mine" ? "m" : rl == "herb" ? "h" : "w"; }
    public static string ToolUp(string rl) { return rl == "isle" ? "shovel" : rl == "mine" ? "pick" : rl == "herb" ? "sickle" : "axe"; }
    public static string ClassOf(string rl) { return rl == "isle" ? "finder" : rl == "mine" ? "miner" : rl == "herb" ? "botanist" : rl == "hunt" ? "skinner" : "lumberjack"; }
    public static string RealmOf(string cls) { return cls == "finder" ? "isle" : cls == "miner" ? "mine" : cls == "botanist" ? "herb" : cls == "skinner" ? "hunt" : "wood"; }
    public static bool IsHerb(string item) { foreach (var k in HERBS) if (k.item == item) return true; return false; }
    public static bool IsLoot(string item) { foreach (var k in LOOT) if (k.item == item) return true; return false; }
    // the class name as people read it
    public static string ClsName(string c) { return c == "finder" ? "treasure finder" : c; }

    // what lies buried on the Lost Isles; col = its colour
    public static readonly Kind[] LOOT = {
        new Kind{n="Old Coins",hp=3,drops=3,item="coins",col=0xd9a83a},
        new Kind{n="Pearls",hp=4,drops=3,item="pearl",col=0xf2ece4},
        new Kind{n="Amber",hp=6,drops=3,item="amber",col=0xff9a2a},
        new Kind{n="Ancient Vase",hp=8,drops=3,item="vase",col=0xc8683c},
        new Kind{n="Jade Idol",hp=10,drops=3,item="jade",col=0x3fb87a},
        new Kind{n="Silver Mask",hp=12,drops=3,item="mask",col=0xc8d2da},
        new Kind{n="Golden Idol",hp=14,drops=3,item="idol",col=0xffc93c},
        new Kind{n="Royal Crown",hp=18,drops=3,item="crown",col=0xffd23f}};
    // the fifteen isles: name, what is buried there, the scenery (see IsleWorld.cs) and the colour of the sand
    static readonly object[][] ISLES = {
        new object[]{"Driftwood Beach",0,"beach",0xf0dcae}, new object[]{"Coral Cove",1,"coral",0xf6e0c8}, new object[]{"Palm Shore",0,"palm",0xf0d8a0}, new object[]{"Turtle Sands",1,"beach",0xf4e4b8}, new object[]{"Shipwreck Bay",1,"wreck",0xdcc8a0},
        new object[]{"Amber Dunes",2,"dune",0xeebc70}, new object[]{"Bamboo Jungle",3,"jungle",0xb8a468}, new object[]{"Monkey Ruins",3,"ruins",0xc0ac78}, new object[]{"Sunken Temple",5,"ruins",0xb0b090}, new object[]{"Jade Falls",4,"jungle",0xa0a868},
        new object[]{"Skull Rock",6,"wreck",0xc8bca8}, new object[]{"Volcano Beach",2,"ash",0x6a6060}, new object[]{"Serpent Ruins",5,"ruins",0xb8a888}, new object[]{"Golden Lagoon",6,"palm",0xffdc88}, new object[]{"The Lost City",7,"city",0xd8c49a}};
    // pale sand in full sun glares: no channel goes above a sunlit, slightly damp beach
    static int Sand(int c) { int r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, m = Mathf.Max(r, g, b), k = Mathf.Min(255, 208 * 255 / m); return r * k / 255 << 16 | g * k / 255 << 8 | b * k / 255; }
    public static string IsleTheme(int ri) { return (string)ISLES[ri][2]; }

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
        new object[]{"Pine Grove",0,0}, new object[]{"Stone Quarry",1,0}, new object[]{"Birch Meadow",0,2,"tint",0xb8e060}, new object[]{"Oak Wood",0,1}, new object[]{"Clay Banks",1,0,"col",0xa5623f,"mat","clay"},
        new object[]{"Coal Pit",1,1,"mat","coal"}, new object[]{"Willow Fen",0,2,"tint",0x7fd08a,"size",1.1f}, new object[]{"Frost Firs",0,0,"tint",0xdcefff}, new object[]{"Granite Cliffs",1,0,"col",0xb59a98,"mat","granite"}, new object[]{"Iron Ridge",1,2,"mat","iron"},
        new object[]{"Maple Heights",0,1,"tint",0xff7a3a}, new object[]{"Amber Pines",0,0,"tint",0xffb048,"size",1.1f}, new object[]{"Copper Hills",1,2,"col",0xb8683c,"mat","copper"}, new object[]{"Salt Flats",1,0,"col",0xe8e2d4,"mat","salt"}, new object[]{"Crystal Cavern",1,3,"mat","diamond"},
        new object[]{"Cherry Grove",0,2,"tint",0xff9ac8}, new object[]{"Ancient Oaks",0,1,"tint",0xff8a58,"size",1.25f}, new object[]{"Obsidian Fields",1,1,"col",0x2c2236,"mat","obsidian"}, new object[]{"Golden Birches",0,2,"tint",0xffd23f,"size",1.2f}, new object[]{"Dragon's Vein",1,2,"vein",0xff3a28,"col",0x4a2c28,"mat","iron"},
        new object[]{"Redwood Ridge",0,0,"tint",0xd8785a,"size",1.3f}, new object[]{"Slate Falls",1,0,"col",0x59657a,"mat","slate"}, new object[]{"Moonlit Birches",0,2,"tint",0xbcd0ff,"size",1.1f}, new object[]{"Sulfur Springs",1,1,"col",0x9a8a2a,"mat","sulfur"}, new object[]{"Emerald Vale",0,1,"tint",0x40e08a,"size",1.2f},
        new object[]{"Mithril Deep",1,2,"col",0x8fb8d8,"mat","mithril"}, new object[]{"Spirit Willows",0,2,"tint",0xc8a0ff,"size",1.3f}, new object[]{"Ruby Hollow",1,3,"col",0x8a3048,"mat","ruby"}, new object[]{"World Tree Grove",0,1,"tint",0xfff0a0,"size",1.5f}, new object[]{"Heart of the Mountain",1,2,"vein",0xffe040,"col",0x2a2a3a,"mat","emerald"}};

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
                float H = 8f * Mathf.Pow(1.19f, ri) * (rock ? 1.15f : 1f);
                int k = (int)r[2];
                var d = new District { bn = (string)r[0], rock = rock, k = k, ri = ri, rl = rl, goal0 = 14 + ri * 4, hp0 = H / (rock ? ROCKS : KINDS)[k].hp, val0 = 2 + 3 * ri, reward0 = 50 * (2 + 3 * ri) };
                for (int i = 3; i + 1 < r.Length; i += 2)
                {
                    var key = (string)r[i];
                    if (key == "tint") d.tint = (int)r[i + 1]; else if (key == "col") d.col = (int)r[i + 1]; else if (key == "vein") d.vein = (int)r[i + 1]; else if (key == "size") d.size = (float)r[i + 1]; else if (key == "mat") d.mat = (string)r[i + 1];
                }
                l.Add(d); ri++;
            }
        }
        for (int i = 0; i < NH; i++)
            l.Add(new District { bn = HERB_DN[i], herb = true, k = i, ri = i, rl = "herb", goal0 = 24 + i * 8, hp0 = 14f * Mathf.Pow(1.42f, i) / HERBS[i].hp, val0 = 8 + 6 * i, reward0 = 200 * (2 + 3 * i) });
        for (int i = 0; i < NR; i++) // after the herbs, so the relics in older saves keep their places
            l.Add(new District { bn = (string)ISLES[i][0], dig = true, k = (int)ISLES[i][1], col = Sand((int)ISLES[i][3]), ri = i, rl = "isle", goal0 = 8 + i * 2, hp0 = 8f * Mathf.Pow(1.19f, i) / LOOT[(int)ISLES[i][1]].hp, val0 = 4 + 4 * i, reward0 = 50 * (2 + 3 * i) });
        return l.ToArray();
    }

    public static readonly Dictionary<string, (string n, int v, bool ore)> ITEMS = new Dictionary<string, (string, int, bool)> {
        {"pine",("Pine",1,false)},{"oak",("Oak",1,false)},{"birch",("Birch",1,false)},{"stone",("Stone",1,true)},{"coal",("Coal",1,true)},{"iron",("Iron",1,true)},{"gem",("Gem",1,true)},
        {"clay",("Clay",1,true)},{"granite",("Granite",1,true)},{"copper",("Copper",2,true)},{"salt",("Salt",1,true)},{"obsidian",("Obsidian",2,true)},{"slate",("Slate",1,true)},{"sulfur",("Sulfur",2,true)},{"mithril",("Mithril",3,true)},
        {"thyme",("Thyme",1,false)},{"chicory",("Chicory",1,false)},{"coneflower",("Coneflower",2,false)},{"silkweed",("Silkweed",2,false)},{"wirefiber",("Wire Fiber",2,false)},{"hemp",("Frost Hemp",3,false)},{"fungus",("Fungus",3,false)},{"bugloss",("Bugloss",4,false)},{"firebloom",("Firebloom",4,false)},{"ginseng",("Wild Ginseng",6,false)},
        {"coins",("Old Coins",1,false)},{"pearl",("Pearls",1,false)},{"amber",("Amber",1,false)},{"vase",("Ancient Vase",1,false)},{"jade",("Jade Idol",2,false)},{"mask",("Silver Mask",2,false)},{"idol",("Golden Idol",2,false)},{"crown",("Royal Crown",3,false)}};
    // districts whose material is a gem: it counts as a Gem in the stockpile
    public static readonly HashSet<string> GEMS = new HashSet<string> { "diamond", "emerald", "ruby" };

    public static readonly ShopItem[] SHOP = {
        new ShopItem{g="Tools",k="axe",n="Sharper axe",d="Axe hits harder",c=30,m=1.8f},
        new ShopItem{g="Tools",k="pick",n="Tempered pickaxe",d="Pickaxe hits harder",c=30,m=1.8f},
        new ShopItem{g="Tools",k="sickle",n="Honed sickle",d="Sickle cuts harder",c=30,m=1.8f},
        new ShopItem{g="Tools",k="shovel",n="Stronger shovel",d="Shovel digs deeper",c=30,m=1.8f},
        new ShopItem{g="Tools",k="detect",n="Better detector",d="Picks up treasure from 1.5 m farther away",c=200,m=1.9f,max=8},
        new ShopItem{g="Tools",k="rod",n="Better fishing rod",d="Wider green zone, faster catches and more rare fish",c=250,m=2.2f,max=5},
        new ShopItem{g="Tools",k="swing",n="Quick hands",d="Swing 10% faster",c=60,m=1.9f,max=10},
        new ShopItem{g="Tools",k="luck",n="Lucky strike",d="8% more chance of a double hit",c=120,m=2,max=8},
        new ShopItem{g="Tools",k="bonus",n="Rich veins",d="10% more chance of an extra drop",c=100,m=1.9f,max=10},
        new ShopItem{g="Tools",k="thrdmg",n="Heavier throws",d="Thrown tools hit 15% harder per level",c=200,m=2,max=8},
        new ShopItem{g="Tools",k="thrcd",n="Quick throw",d="Throw cooldown 8% shorter per level",c=200,m=2,max=8},
        new ShopItem{g="Tools",k="boom",n="Boomerang throw",d="Thrown tool flies back and hits once more",c=2000,m=1,max=1},
        new ShopItem{g="Character",k="bag",n="Bigger backpack",d="Carry 6 more items",c=20,m=1.6f},
        new ShopItem{g="Character",k="boots",n="Trail boots",d="Walk faster",c=40,m=1.8f,max=10},
        new ShopItem{g="Character",k="reach",n="Long arms",d="Gather items from farther away",c=45,m=1.8f,max=8},
        new ShopItem{g="Character",k="hp",n="Tough hide",d="More health. Each level adds a slice of a boss hit from your furthest district, so it never makes you invincible",c=150,m=1.9f,max=10},
        new ShopItem{g="Character",k="grapcd",n="Quick winch",d="Grapple cooldown 0.35s shorter",c=300,m=2.2f,max=5},
        new ShopItem{g="Character",k="grapr",n="Long cable",d="Grapple range +5",c=250,m=2,max=6},
        new ShopItem{g="Character",k="luckorb",n="Four-leaf clover",d="Power-ups appear more often",c=150,m=2,max=6},
        new ShopItem{g="Character",k="long",n="Lasting charm",d="Power-ups last 15% longer",c=130,m=2,max=8},
        new ShopItem{g="Trade and land",k="saw",n="Better saw blade",d="Wood sells for 25% more",c=900,m=1.9f},
        new ShopItem{g="Trade and land",k="cart",n="Delivery cart",d="Sells a full backpack for you, keeping 50% (+12.5% per level)",c=220,m=2.4f,max=4},
        new ShopItem{g="Trade and land",k="smelt",n="Ore smelter",d="Stone, coal and iron sell for 25% more",c=1200,m=1.9f},
        new ShopItem{g="Trade and land",k="press",n="Herb drying racks",d="Herbs sell for 25% more",c=1500,m=1.9f},
        new ShopItem{g="Trade and land",k="compost",n="Rich compost",d="Herbs grow back sooner",c=60,m=1.8f,max=12},
        new ShopItem{g="Trade and land",k="satchel",n="Herbalist's satchel",d="6% more chance of an extra herb",c=400,m=2,max=10},
        new ShopItem{g="Trade and land",k="antique",n="Antique dealer",d="Treasures sell for 25% more",c=1500,m=1.9f},
        new ShopItem{g="Trade and land",k="tide",n="Fresh tides",d="New treasure gets buried sooner",c=60,m=1.8f,max=12},
        new ShopItem{g="Trade and land",k="fortune",n="Fortune's favour",d="1% more chance of a chest and of a map piece",c=400,m=2,max=10},
        new ShopItem{g="Trade and land",k="seeds",n="Forester's seeds",d="Trees grow back sooner",c=60,m=1.8f,max=12},
        new ShopItem{g="Trade and land",k="geo",n="Prospector's survey",d="Rocks come back sooner",c=60,m=1.8f,max=12},
        new ShopItem{g="Helpers",k="train",n="Helper training",d="Helpers move and work 20% faster",c=400,m=2.2f,max=8},
        new ShopItem{g="Helpers",k="crewpay",n="Crew wages",d="Helpers earn 8% more per level",c=250,m=2,max=10},
        new ShopItem{g="Helpers",k="carry",n="Carry capacity",d="Workers carry 3 more loads before walking back to sell",c=500,m=2.2f,max=6},
        new ShopItem{g="Helpers",k="crewstr",n="Crew strength",d="Helpers get 5% stronger per level",c=300,m=2,max=10},
        // only in endless: 25 levels per loop (see Rules.Limit)
        new ShopItem{g="Endless",k="e_edge",n="Endless edge",d="25% more damage to trees, rocks, herbs, buried treasure and guardians, and it multiplies",c=60000,m=1.3f,max=1},
        new ShopItem{g="Endless",k="e_trade",n="Endless trade",d="Everything sells for 10% more, and it multiplies",c=90000,m=1.45f,max=1},
        new ShopItem{g="Endless",k="e_crew",n="Endless crew",d="Workers bring in 15% more, and it multiplies",c=75000,m=1.4f,max=1}};

    // seasons and realm lighting
    public class Season { public string n, e; public Vector3 hor, zen; public float cov; public int fog; public float dens, sun; public Vector3 grass; public int part; public float psz, pv, sway; public string b; }
    public static readonly Season[] SEAS = {
        new Season{b="+5% walking speed",n="Spring",e="🌸",hor=new Vector3(.90f,.78f,.72f),zen=new Vector3(.26f,.46f,.78f),cov=.52f,fog=0xb4b89c,dens=.9f,sun=3.5f,grass=new Vector3(1.3f,1.5f,.9f),part=0xffb8d0,psz=.12f,pv=.8f,sway=1.1f},
        new Season{b="+5% damage",n="Summer",e="☀️",hor=new Vector3(.86f,.70f,.52f),zen=new Vector3(.20f,.40f,.80f),cov=.60f,fog=0xac9c88,dens=.9f,sun=3.9f,grass=new Vector3(1,1,1),part=0xfff2a0,psz=.09f,pv=-.15f,sway=.4f},
        new Season{b="+5% coins from sales",n="Autumn",e="🍂",hor=new Vector3(.95f,.60f,.36f),zen=new Vector3(.32f,.32f,.50f),cov=.38f,fog=0xb48a64,dens=1.1f,sun=3.0f,grass=new Vector3(2.4f,1.3f,.4f),part=0xe0782a,psz=.15f,pv=1.1f,sway=1.5f},
        new Season{b="+10 max health",n="Winter",e="❄️",hor=new Vector3(.62f,.67f,.74f),zen=new Vector3(.34f,.42f,.54f),cov=.2f,fog=0x9aa6b4,dens=1.15f,sun=2.0f,grass=new Vector3(0,0,0),part=0xdbe4ee,psz=.09f,pv=1.3f,sway=.7f}};
    public class Env { public int fog; public float dens; public int floor; public float sun; }
    public static readonly Dictionary<string, Env> ENV = new Dictionary<string, Env> {
        {"base",new Env{fog=0xb8a890,dens=.012f,floor=0xffffff,sun=3.4f}},
        {"wood",new Env{fog=0xac9c88,dens=.015f,floor=0xffffff,sun=3.4f}},
        {"mine",new Env{fog=0x8c7c70,dens=.019f,floor=0x8a8078,sun=2.7f}},
        {"herb",new Env{fog=0x8aa884,dens=.017f,floor=0xb8e0a0,sun=3.1f}},
        {"hunt",new Env{fog=0x86a584,dens=.016f,floor=0x9cc87c,sun=3.1f}},
        {"isle",new Env{fog=0x9ab0b8,dens=.0095f,floor=0xd4cec4,sun=3.1f}}};
    // leaf colour per kind per season
    public static readonly Vector3[][] LEAFK = {
        new[]{new Vector3(1.1f,1.25f,.9f),new Vector3(1,1,1),new Vector3(1.2f,.9f,.6f),new Vector3(2.1f,2.4f,2.8f)},
        new[]{new Vector3(1.5f,1.9f,.9f),new Vector3(1,1,1),new Vector3(5,1.9f,.3f),new Vector3(1,1,1)},
        new[]{new Vector3(1.4f,1.6f,.9f),new Vector3(1,1,1),new Vector3(4.6f,3,.3f),new Vector3(1,1,1)}};
}

