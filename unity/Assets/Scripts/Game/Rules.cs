using System;
using System.Collections.Generic;
using UnityEngine;

// Tables from the outer script of index.html: perks, power-ups, cosmetics, carvings, forge tiers,
// gear sets, pets, achievements and relics.
public class Perk { public string k, b, i, n; public Func<int, string> d; public int max, c, g; public string req; }
public class Buff { public string n, i, d; public int c; public float t; }
public class CosItem { public string id, n; public int cost, col, col2; }
public class Carving { public string k, n, d; public int pl, g; public string bk; public float bv; }
public class Tier { public string n; public int col, em, gem; public float dmg, luck, x; public (string r, int n)[] c; }
public class GearPiece { public string sl, n, i, d; }
public class GearSet { public string n, i, t; public GearPiece[] p; }
public class Pet { public string n, i, d; public int c; }

public static partial class Data
{
    public static readonly Perk[] PERKS = {
        new Perk{k="wblood",b="wood",i="axe",n="Woodcutter's blood",d=l=>"+"+l*8+"% axe damage",max=10,c=1,g=1},
        new Perk{k="wcrit",b="wood",i="target",n="Heavy swing",d=l=>"+"+l*3+"% chance of a double hit on trees",max=8,c=2,g=1,req="wblood"},
        new Perk{k="wharvest",b="wood",i="log",n="Rich timber",d=l=>"+"+l*4+"% chance of an extra log",max=8,c=2,g=2,req="wcrit"},
        new Perk{k="wmarket",b="wood",i="saw",n="Timber baron",d=l=>"Wood sells for "+l*15+"% more",max=8,c=2,g=2,req="wharvest"},
        new Perk{k="wbounty",b="wood",i="trophy",n="Forest bounty",d=l=>"+"+l*25+"% forest district rewards",max=8,c=3,g=2,req="wmarket"},
        new Perk{k="mblood",b="mine",i="pick",n="Miner's grit",d=l=>"+"+l*8+"% pickaxe damage",max=10,c=1,g=1},
        new Perk{k="mcrit",b="mine",i="burst",n="Vein sense",d=l=>"+"+l*3+"% chance of a double hit on rocks",max=8,c=2,g=1,req="mblood"},
        new Perk{k="mharvest",b="mine",i="gem",n="Rich seams",d=l=>"+"+l*4+"% chance of an extra ore",max=8,c=2,g=2,req="mcrit"},
        new Perk{k="mmarket",b="mine",i="scales",n="Ore broker",d=l=>"Ore and gems sell for "+l*15+"% more",max=8,c=2,g=2,req="mharvest"},
        new Perk{k="mbounty",b="mine",i="trophy",n="Mine bounty",d=l=>"+"+l*25+"% mine district rewards",max=8,c=3,g=2,req="mmarket"},
        new Perk{k="hblood",b="herb",i="sickle",n="Green thumb",d=l=>"+"+l*8+"% sickle damage",max=10,c=1,g=1},
        new Perk{k="hcrit",b="herb",i="target",n="Clean cut",d=l=>"+"+l*3+"% chance of a double hit on herbs",max=8,c=2,g=1,req="hblood"},
        new Perk{k="hharvest",b="herb",i="herb",n="Full bloom",d=l=>"+"+l*4+"% chance of an extra herb",max=8,c=2,g=2,req="hcrit"},
        new Perk{k="hmarket",b="herb",i="scales",n="Apothecary",d=l=>"Herbs sell for "+l*15+"% more",max=8,c=2,g=2,req="hharvest"},
        new Perk{k="hbounty",b="herb",i="trophy",n="Wild bounty",d=l=>"+"+l*25+"% herb district rewards",max=8,c=3,g=2,req="hmarket"},
        new Perk{k="iblood",b="isle",i="shovel",n="Strong back",d=l=>"+"+l*8+"% shovel damage",max=10,c=1,g=1},
        new Perk{k="icrit",b="isle",i="target",n="Sure scoop",d=l=>"+"+l*3+"% chance of a double hit when digging",max=8,c=2,g=1,req="iblood"},
        new Perk{k="iharvest",b="isle",i="bag",n="Deep pockets",d=l=>"+"+l*4+"% chance of an extra treasure",max=8,c=2,g=2,req="icrit"},
        new Perk{k="imarket",b="isle",i="scales",n="Collector",d=l=>"Treasures sell for "+l*15+"% more",max=8,c=2,g=2,req="iharvest"},
        new Perk{k="ibounty",b="isle",i="trophy",n="Island bounty",d=l=>"+"+l*25+"% island district rewards",max=8,c=3,g=2,req="imarket"},
        new Perk{k="gold",b="village",i="coin",n="Golden touch",d=l=>"+"+l*15+"% coins from every sale",max=10,c=1,g=1},
        new Perk{k="head",b="village",i="gift",n="Head start",d=l=>"Begin each run with "+l*150+" coins",max=8,c=1,g=1,req="gold"},
        new Perk{k="meals",b="village",i="stew",n="Hearty meals",d=l=>"Helpers work "+l*8+"% faster",max=10,c=1,g=1,req="head"},
        new Perk{k="beds",b="village",i="bed",n="Cozy beds",d=l=>"+"+l+" helper bed"+(l==1?"":"s")+" once a house stands",max=4,c=3,g=2,req="meals"},
        new Perk{k="soil",b="time",i="seeds",n="Fertile soil",d=l=>"Trees, rocks, herbs and buried treasure come back, and hunted beasts return, "+l*8+"% faster",max=8,c=1,g=1},
        new Perk{k="feet",b="time",i="shoe",n="Fleet feet",d=l=>"Walk "+l*5+"% faster",max=6,c=2,g=1,req="soil"},
        new Perk{k="dream",b="time",i="moon",n="Sleepless village",d=l=>"+"+l*25+"% helper earnings while you are elsewhere",max=4,c=3,g=2,req="feet"},
        new Perk{k="wages",b="village",i="coin",n="Crew contracts",d=l=>"Helpers earn "+l*6+"% more",max=8,c=2,g=3,req="beds"},
        new Perk{k="night",b="time",i="moon",n="Night watch",d=l=>"Helpers rest "+l*10+"% faster",max=6,c=2,g=2,req="feet"}};
    public static readonly Dictionary<string, (string n, string i, string d)> BR = new Dictionary<string, (string, string, string)> {
        {"wood",("Lumberjack","axe","Forest realm")},{"mine",("Miner","pick","Mine realm")},{"herb",("Botanist","sickle","Herb realm")},{"isle",("Treasure finder","shovel","Lost Isles")},{"village",("Base","home","Village and wealth")},{"time",("Time","hourglass","Growth, travel and rest")}};
    public static readonly Dictionary<string, Buff> BUFFS = new Dictionary<string, Buff> {
        {"coffee",new Buff{n="CowRed",c=0xe01818,t=15,i="coffee",d="Swing twice as fast"}},
        {"axe",new Buff{n="Communism",c=0xffd23f,t=12,i="pw_tools",d="Damage x2"}},
        {"magnet",new Buff{n="North Pool",c=0x4aa8ff,t=20,i="pw_magnet",d="Loot flies to you"}},
        {"double",new Buff{n="Tax Evasion",c=0x66e055,t=25,i="pw_double",d="Sales pay x2"}},
        // brewed at the alchemy bench, never dropped as power-ups (their keys start with p_)
        {"p_might",new Buff{n="Thyme draught",c=0xff6a4a,t=180,i="p_might",d="+50% tool damage"}},
        {"p_swift",new Buff{n="Chicory tonic",c=0x4aa8ff,t=180,i="p_swift",d="+30% walk and +25% swing speed"}},
        {"p_luck",new Buff{n="Lucky nectar",c=0x66e055,t=180,i="p_luck",d="+20% lucky hits"}},
        {"p_f0",new Buff{n="Venison jerky",c=0xd9a066,t=240,i="food_jerky",d="+15% walking speed"}},
        {"p_f1",new Buff{n="Wolf stew",c=0xb9bcc2,t=240,i="food_stew",d="+20% damage"}},
        {"p_f2",new Buff{n="Tiger steak",c=0xd9822b,t=240,i="food_steak",d="+25% max health"}},
        {"p_f3",new Buff{n="Bear roast",c=0x7a5538,t=240,i="food_roast",d="Less damage taken, heals over time"}},
        {"p_f4",new Buff{n="Mutant feast",c=0x9bff4a,t=240,i="food_feast",d="Damage, health and armor"}},
        {"p_morale",new Buff{n="High morale",c=0xffd23f,t=300,i="people",d="Workers are 5% faster and stronger"}},
        {"p_ward",new Buff{n="Hempskin salve",c=0x9ab0c0,t=180,i="p_ward",d="Take half damage"}},
        {"p_bloom",new Buff{n="Bountiful brew",c=0xd86a3a,t=180,i="p_bloom",d="+50% chance of an extra drop"}},
        {"p_gold",new Buff{n="Golden syrup",c=0xffd23f,t=180,i="p_gold",d="Sales pay 50% more"}},
        {"p_crew",new Buff{n="Firebloom cordial",c=0xff3a20,t=180,i="p_crew",d="Helpers work 50% faster"}},
        {"p_elixir",new Buff{n="Ginseng elixir",c=0xffe08a,t=240,i="p_elixir",d="Every potion at once"}}};
    public static readonly string[] COSK = { "tool", "glove", "roof", "lamp" };
    public static readonly Dictionary<string, (string n, CosItem[] items)> COS = new Dictionary<string, (string, CosItem[])> {
        {"tool",("Tool finish",new[]{new CosItem{id="steel",n="Steel",cost=0,col=0xaab2b8},new CosItem{id="bronze",n="Bronze +5% dmg",cost=2500,col=0xc58a4a},new CosItem{id="gilded",n="Gilded +5% dmg +5% speed",cost=9000,col=0xe2bd4a},new CosItem{id="ruby",n="Ruby +10% dmg +5% speed",cost=25000,col=0xd8343c},new CosItem{id="frost",n="Frostsilver +10% dmg +10% speed",cost=60000,col=0x8fd8ff}})},
        {"glove",("Gloves",new[]{new CosItem{id="leather",n="Leather",cost=0,col=0xffffff},new CosItem{id="ember",n="Ember",cost=3000,col=0xff8a6a},new CosItem{id="forest",n="Forest",cost=8000,col=0x86d686},new CosItem{id="midnight",n="Midnight",cost=20000,col=0x8a96ff}})},
        {"roof",("House roofs",new[]{new CosItem{id="terra",n="Terracotta",cost=0,col=0xffffff},new CosItem{id="slate",n="Slate grey",cost=5000,col=0x8a94a8},new CosItem{id="moss",n="Mossy green",cost=12000,col=0x7aa860},new CosItem{id="royal",n="Royal blue",cost=30000,col=0x5a78d8}})},
        {"lamp",("Lantern glow",new[]{new CosItem{id="warm",n="Warm amber",cost=0,col=0xff9a2a,col2=0xc89050},new CosItem{id="moon",n="Moonlight",cost=4000,col=0x70a8ff,col2=0x90b0d8},new CosItem{id="jade",n="Jade",cost=10000,col=0x40e080,col2=0x70c890},new CosItem{id="rose",n="Rose",cost=25000,col=0xff70a8,col2=0xd890a8}})}};
    public static readonly Dictionary<string, (float dmg, float spd)> TOOLB = new Dictionary<string, (float, float)> { { "bronze", (.05f, 0) }, { "gilded", (.05f, .05f) }, { "ruby", (.1f, .05f) }, { "frost", (.1f, .1f) } };
    // one carving for every pet, plus three more animals; each one gives a different passive
    public static readonly Carving[] ART = {
        new Carving{k="dog",n="Dog carving",pl=6,g=200,d="+4% walk speed",bk="walk",bv=.04f},
        new Carving{k="cat",n="Cat carving",pl=8,g=300,d="+6% helper speed",bk="help",bv=.06f},
        new Carving{k="boar",n="Boar carving",pl=12,g=600,d="+6% damage",bk="dmg",bv=.06f},
        new Carving{k="salamander",n="Salamander carving",pl=15,g=900,d="+5% lucky hits",bk="luck",bv=.05f},
        new Carving{k="eagle",n="Eagle carving",pl=18,g=1200,d="+5% coins from sales",bk="sell",bv=.05f},
        new Carving{k="stag",n="Stag carving",pl=22,g=1600,d="+8% max health",bk="hp",bv=.08f},
        new Carving{k="turtle",n="Turtle carving",pl=26,g=2200,d="+10% backpack space",bk="bag",bv=.10f},
        new Carving{k="bingbong",n="Bing Bong carving",pl=30,g=3000,d="+5% damage",bk="dmg",bv=.05f}};
    public static readonly int[] PSEQ = { 1, 3, 8, 15, 28, 40 };
    public static readonly Dictionary<string, Pet> PETS = new Dictionary<string, Pet> {
        {"dog",new Pet{n="Dog",i="dog",c=800,d="Thumps trees down with its tail in the Forest and carries the logs to the depot."}},
        {"cat",new Pet{n="Cat",i="cat",c=3000,d="Sleeps on its cushion at your Base. All workers are 5% faster."}},
        {"boar",new Pet{n="Boar",i="boar",c=12000,d="Charges rocks in the Mine and carries the ore to the depot."}},
        {"salamander",new Pet{n="Salamander",i="salamander",c=30000,d="Bites herbs loose in the Herb Wilds and carries them to the depot."}},
        {"parrot",new Pet{n="Parrot",i="parrot",c=10000,d="Flies around you and sometimes sits on your shoulder. You find 10% more treasure. Only joins once you own every other companion."}}};
    public static readonly Dictionary<string, string> GN = new Dictionary<string, string> { { "Tools", "Tools" }, { "Character", "Adventurer" }, { "Trade and land", "Trade & land" }, { "Helpers", "Village" } };
    public static readonly Tier[] FG = {
        new Tier{n="Stone",col=0xaab2b8,em=0x111111,gem=0,dmg=0,luck=0,x=0},
        new Tier{n="Iron",col=0xc4c9cf,em=0x111111,gem=0,dmg=.08f,luck=.02f,x=.03f,c=new[]{("wood",40),("stone",40),("gold",400),("acorns",0)}},
        new Tier{n="Steel",col=0x9fb8d0,em=0x1a2a3a,gem=0,dmg=.16f,luck=.04f,x=.06f,c=new[]{("wood",120),("coal",60),("iron",40),("gold",3000),("acorns",0)}},
        new Tier{n="Runed Bronze",col=0xc98a4a,em=0x3a2008,gem=0x3fe0ff,dmg=.26f,luck=.07f,x=.10f,c=new[]{("wood",300),("stone",250),("iron",150),("gold",20000),("acorns",2)}},
        new Tier{n="Golden",col=0xffd23f,em=0x5a4000,gem=0xff4aa0,dmg=.38f,luck=.10f,x=.14f,c=new[]{("wood",700),("coal",400),("iron",300),("gem",40),("gold",120000),("acorns",5)}},
        new Tier{n="Emberfall",col=0xff6a2a,em=0xff3a00,gem=0xffe14a,dmg=.55f,luck=.14f,x=.20f,c=new[]{("wood",1500),("iron",900),("gem",150),("gold",800000),("acorns",12)}},
        new Tier{n="Corrupted",col=0xff00cc,em=0x00ffee,gem=0x00ffee,dmg=.80f,luck=.20f,x=.30f,c=new[]{("wood",3000),("stone",3000),("coal",2000),("iron",2000),("gem",400),("gold",6000000),("acorns",30)}}};
    public static readonly Dictionary<string, GearSet> GEAR = new Dictionary<string, GearSet> {
        {"lj",new GearSet{n="Lumberjack set",i="axe",t="trees",p=new[]{new GearPiece{sl="hat",n="Lumberjack's Cap",i="cap",d="+3% lucky hits"},new GearPiece{sl="shirt",n="Lumberjack's Flannel",i="shirt",d="+12 max HP"},new GearPiece{sl="shoes",n="Lumberjack's Boots",i="boots",d="+5% walk speed"}}}},
        {"mn",new GearSet{n="Miner set",i="pick",t="rocks",p=new[]{new GearPiece{sl="hat",n="Miner's Helmet",i="helmet",d="+3% lucky hits"},new GearPiece{sl="shirt",n="Miner's Overalls",i="vest",d="+12 max HP"},new GearPiece{sl="shoes",n="Miner's Boots",i="boots",d="+5% walk speed"}}}},
        {"bt",new GearSet{n="Botanist set",i="sickle",t="herbs",p=new[]{new GearPiece{sl="hat",n="Botanist's Straw Hat",i="cap",d="+3% lucky hits"},new GearPiece{sl="shirt",n="Botanist's Apron",i="vest",d="+12 max HP"},new GearPiece{sl="shoes",n="Botanist's Sandals",i="boots",d="+5% walk speed"}}}},
        {"tf",new GearSet{n="Finder set",i="shovel",t="buried treasure",p=new[]{new GearPiece{sl="hat",n="Finder's Sun Hat",i="cap",d="+3% lucky hits"},new GearPiece{sl="shirt",n="Finder's Vest",i="vest",d="+12 max HP"},new GearPiece{sl="shoes",n="Finder's Boots",i="boots",d="+5% walk speed"}}}}};
    public static readonly string[] RELIC_N = { "Fang", "Signet", "Bracer", "Charm", "Boots", "Pendant" };
    public static readonly (string k, string d, string i, float v)[] RELIC_T = { ("dmg", "+5% damage", "sword", .05f), ("sell", "+5% sell price", "coin", .05f), ("swing", "+5% swing speed", "bolt", .05f), ("drop", "+4% extra drop chance", "clover", .04f), ("walk", "+4% walk speed", "shoe", .04f), ("crew", "+5% crew work speed", "worker", .05f) };
    public static readonly Dictionary<string, (string n, string d, Dictionary<string, float> b)> RACES = new Dictionary<string, (string, string, Dictionary<string, float>)> {
        {"human",("Human","+5% sell price",new Dictionary<string,float>{{"sell",.05f}})},
        {"orc",("Orc","+8% damage",new Dictionary<string,float>{{"dmg",.08f}})},
        {"dwarf",("Dwarf","+6% damage, +4% extra drops",new Dictionary<string,float>{{"dmg",.06f},{"drop",.04f}})},
        {"elf",("Elf","+7% walk speed, +5% swing speed",new Dictionary<string,float>{{"walk",.07f},{"swing",.05f}})}};
    public static readonly Dictionary<string, string> UIC = new Dictionary<string, string> { { "rod", "rod" }, { "e_edge", "sword" }, { "e_trade", "moneybag" }, { "e_crew", "people" },
        {"axe","axe"},{"pick","pick"},{"swing","bolt"},{"luck","target"},{"bonus","gem"},{"bag","bag"},{"boots","boots"},{"hp","heart"},{"reach","magnet"},{"luckorb","clover"},{"grapcd","hook"},{"grapr","chain"},
        {"long","hourglass"},{"sickle","sickle"},{"press","herb"},{"compost","seeds"},{"satchel","bag"},{"shovel","shovel"},{"detect","detector"},{"antique","moneybag"},{"tide","hourglass"},{"fortune","map"},{"saw","saw"},{"cart","cart"},{"smelt","flame"},{"seeds","seeds"},{"geo","compass"},{"beaver","beard"},{"mole","worker"},{"train","scroll"},{"thrdmg","sword"},{"thrcd","hourglass"},{"boom","burst"},{"crewpay","coin"},{"crewstr","worker"},{"carry","crate"}};
    public const int HOUSEMAX = 8, HCMAX = 6, WMAX = 16, SMAX = 12;
    public static readonly int[] FIB = { 0, 1, 1, 2, 3, 5, 8, 13, 21, 34, 55, 89, 144, 233, 377, 610, 987, 1597, 2584, 4181, 6765 };

    // achievements: name, description, test, reward
    static readonly Dictionary<string, string> ACH_ICON = new Dictionary<string, string> {
        {"First cut","tree"},{"Lumberjack","axe"},{"Forester","tree"},{"Woodland hero","log"},{"Pebble pusher","stone"},{"Quarryman","pick"},{"Deep miner","gem"},{"Rock hound","iron"},
        {"Pocket money","coin"},{"First sale","cart"},{"Merchant","moneybag"},{"Tycoon","trophy"},{"Millionaire","trophy"},{"Hired hand","worker"},{"Crew boss","people"},{"Five axes","axe"},{"Five picks","pick"},
        {"Homeowner","home"},{"Village","people"},{"Fifth house","home"},{"Full village","trophy"},{"Jeweller's friend","ring"},{"Forged","anvil"},{"Gear up","cap"},{"Full kit","shirt"},{"Pet owner","dog"},
        {"When the pigs fly","flyboar"},{"Well there goes one life","flycat"},{"What the dog doin","flydog"},{"THEY CAN DO THAT?","flysalamander"},{"where is Daniel?","o7"},{"MODS!","mop"},{"W ad xdd","ratone"},{"almost... but different","almost"},{"one pieceᵒᶠ ᵍᵘᵐ","strawhat"},{"TATAKAE","tatakae"},
        {"Green fingers","herb"},{"Herbalist","sickle"},{"Master alchemist","cauldron"},{"Treasure hunter","shovel"},{"Gold fever","coin"},{"X marks the spot","map"},{"Island legend","trophy"},{"Weed whacker","thyme"},{"Meadow reaper","sickle"},{"First blood","target"},{"Hunter","deer"},{"Big game hunter","scales"},{"Alpha down","sword"},{"Master of the Great Hunt","trophy"},{"Treasure hound","detector"},{"Lost and found","idol"},{"Chest raider","chest"},{"Island hopper","map"},
        {"Did you see any treasures from up there?","cloudchest"},{"Pathfinder","compass"},{"Trailblazer","boots"},{"Halfway there","map"},{"Deep delver","compass"},{"Valley master","trophy"},{"Reborn","acorn"},{"Master angler","fish"},{"When to fish","whale"},{"Relic hunter","urn"},{"Rebirth three times","acorn"},{"Acorn hoarder","acorn"}};
    public static bool HiddenAch(string n) { return n == "When the pigs fly" || n == "Well there goes one life" || n == "What the dog doin" || n == "THEY CAN DO THAT?" || n == "where is Daniel?" || n == "MODS!" || n == "W ad xdd" || n == "almost... but different" || n == "one pieceᵒᶠ ᵍᵘᵐ" || n == "TATAKAE" || n == Game.PARROT_ACH; }
    public static string AchIcon(string n) { string k; return ACH_ICON.TryGetValue(n, out k) ? k : "trophy"; }
    public static readonly (string n, string d, Func<State, bool> ok, int c)[] ACH = {
        ("First cut","Fell 1 tree",S=>S.total>=1,25),("Lumberjack","Fell 50 trees",S=>S.total>=50,100),("Forester","Fell 300 trees",S=>S.total>=300,600),
        ("Pebble pusher","Break 1 rock",S=>S.mined>=1,25),("Quarryman","Break 40 rocks",S=>S.mined>=40,150),("Deep miner","Break 200 rocks",S=>S.mined>=200,800),
        ("Pocket money","Earn 1,000 coins in total",S=>S.life>=1000,50),("Merchant","Earn 25,000 coins in total",S=>S.life>=25000,500),("Tycoon","Earn 1,000,000 coins in total",S=>S.life>=1000000,10000),
        ("Hired hand","Hire a worker",S=>Rules.Staff()>=1,100),("Crew boss","Employ 6 workers",S=>Rules.Staff()>=6,1500),("Homeowner","Build a house",S=>S.houses>=1,100),("Village","Build 4 houses",S=>S.houses>=4,1000),
        ("Jeweller's friend","Sell 5 gems or iron",S=>S.made["gem"]+S.made["iron"]>=5,300),("Pathfinder","Clear 3 districts",S=>Rules.Cl()>=3,200),("Trailblazer","Clear 10 districts",S=>Rules.Cl()>=10,3000),("Halfway there","Clear 15 districts",S=>Rules.Cl()>=15,12000),("Deep delver","Clear 22 districts",S=>Rules.Cl()>=22,25000),
        ("Valley master","Clear all 30 districts",S=>Rules.Cl()>=30,100000),("Reborn","Rebirth once",S=>S.rebirths>=1,500),
        ("Woodland hero","Fell 1,000 trees",S=>S.total>=1000,2500),("Rock hound","Break 1,000 rocks",S=>S.mined>=1000,4000),("First sale","Earn 100 coins in total",S=>S.life>=100,20),("Millionaire","Earn 10,000,000 coins in total",S=>S.life>=10000000,50000),
        ("Fifth house","Build 5 houses",S=>S.houses>=5,600),("Full village","Build all 8 houses",S=>S.houses>=8,3000),("Forged","Forge your first axe or pickaxe",S=>S.fg["a"]+S.fg["p"]>=1,400),("Gear up","Find your first gear piece",S=>S.gear.Count>=1,500),
        ("Pet owner","Adopt a companion",S=>S.pets.Count>=1,300),("Relic hunter","Collect 5 relics",S=>S.bk.Count>=5,2000),("Acorn hoarder","Hold 10 prestige points at once",S=>S.acorns>=10,1500),("Rebirth three times","Rebirth 3 times",S=>S.rebirths>=3,5000),
        // keep new ones at the end: saves remember achievements by their place in this list
        ("When the pigs fly","Pet your boar 30 times in a row, sending it flying",S=>Game.petFlew=="boar",1000),
        ("Well there goes one life","Pet your cat 30 times in a row, sending it flying",S=>Game.petFlew=="cat",1000),
        ("What the dog doin","Pet your dog 30 times in a row, sending it flying",S=>Game.petFlew=="dog",1000),
        ("Green fingers","Cut 1 herb",S=>S.picked>=1,100),("Herbalist","Cut 500 herbs",S=>S.picked>=500,5000),("Master alchemist","Clear all 10 herb districts",S=>Rules.Depth("herb")>=10,250000),
        ("THEY CAN DO THAT?","Pet your salamander 30 times in a row, sending it flying",S=>Game.petFlew=="salamander",1000),
        ("Master angler","Catch every kind of fish",S=>S.fishDex.Count>=Fish.ALL.Length,25000),
        ("where is Daniel?","Shoot Daniel from the ballista",S=>S.daniel>0||State.Get(S.dx,"danielDone")>0,1000),
        ("MODS!","Turn off the streamer's computer",S=>State.Get(S.dx,"mods")>0,1000),
        ("When to fish","Catch the whale",S=>State.Get(S.dx,"whale")>0,5000),
        ("W ad xdd","Give a CowRed to the lost rat",S=>State.Get(S.dx,"ratone")>0,3000),
        ("one pieceᵒᶠ ᵍᵘᵐ","Eat the Gomu Gomu",S=>State.Get(S.dx,"gomu")>0,3000),
        ("almost... but different","Help Gold find his master",S=>State.Get(S.dx,"gold")>0,3000),
        ("TATAKAE","Get close to the wall and see who looks over it",S=>State.Get(S.dx,"colossusSeen")>0,3000),
        ("Treasure hunter","Dig up 1 treasure",S=>S.dug>=1,100),("Gold fever","Dig up 300 treasures",S=>S.dug>=300,5000),("X marks the spot","Follow a full map to a big treasure",S=>State.Get(S.dx,"bigT")>0,5000),
        ("Island legend","Clear all 15 island districts",S=>Rules.Depth("isle")>=15,250000),
        (Game.PARROT_ACH,"Pet your parrot 30 times in a row",S=>Game.petFlew=="parrot",1000),
        // herbs, the hunt and the treasure isles, the same way the forest and the mine count trees and rocks
        ("Weed whacker","Cut 50 herbs",S=>S.picked>=50,300),("Meadow reaper","Cut 2,000 herbs",S=>S.picked>=2000,15000),
        ("First blood","Hunt your first beast",S=>HuntKills()>=1,100),("Hunter","Hunt 50 beasts",S=>HuntKills()>=50,1000),("Big game hunter","Hunt 300 beasts",S=>HuntKills()>=300,8000),
        ("Alpha down","Defeat the first hunt boss",S=>Hunt.Beaten(0),2000),("Master of the Great Hunt","Defeat every hunt boss",S=>Hunt.All(),50000),
        ("Treasure hound","Dig up 50 treasures",S=>S.dug>=50,800),("Lost and found","Dig up 1,000 treasures",S=>S.dug>=1000,20000),
        ("Chest raider","Open 10 treasure chests",S=>ChestsOpened()>=10,3000),("Island hopper","Clear 5 island districts",S=>Rules.Depth("isle")>=5,10000)};
    static int HuntKills() { int n = 0; for (int i = 0; i < Hunt.K.Length; i++) n += Hunt.Get("k" + i); return n; }
    static int ChestsOpened() { int n = 0; for (int k = 0; k < 4; k++) n += State.Get(Game.S.dx, "c" + k); return n; }
}

// The bonus and cost formulas, word for word from index.html.
public static partial class Rules
{
    static State S { get { return Game.S; } }
    public static readonly Dictionary<string, float> buffs = new Dictionary<string, float>();
    public static bool Buff(string k) { return buffs.ContainsKey(k); }

    public static float RaceB(string k) { if (S.ch == null || !(S.ch.TryGetValue("race", out var r) && r is string rs) || !Data.RACES.ContainsKey(rs)) return 0; return Data.RACES[rs].b.TryGetValue(k, out var v) ? v : 0; }
    public static float Ab(string k)
    {
        float v = RaceB(k); int ti = Array.FindIndex(Data.RELIC_T, t => t.k == k); if (ti < 0) return v;
        int c = 0; foreach (var kv in S.bk) if (kv.Value != 0 && int.TryParse(kv.Key, out var g) && g % 6 == ti) c++;
        return v + c * Data.RELIC_T[ti].v;
    }
    public static float ArtB(string k) { float a = 0; foreach (var x in Data.ART) if (State.Get(S.art, x.k) != 0 && x.bk == k) a += x.bv * ArtQ(x); return a; }
    // carving quality 0..100 scales the bonus x0.75 .. x1.25; carvings made before the mini-game count as 50
    public static int ArtQuality(Carving x) { return S.cq.TryGetValue("art_" + x.k, out var q) ? q : 50; }
    public static float ArtQ(Carving x) { return .75f + .5f * ArtQuality(x) / 100f; }
    public static string ArtText(Carving x) { return "+" + Mathf.Round(x.bv * ArtQ(x) * 1000) / 10 + System.Text.RegularExpressions.Regex.Replace(x.d, @"^\+\d+(\.\d+)?", ""); }
    public static float AccV(Acc p) { return (p.t == "necklace" ? .12f : .06f) * (.75f + .5f * p.q / 100f); } // quality 0..100: x0.75 .. x1.25
    public static float BonusDmg() { float a = ArtB("dmg") + ModSum("me", "dmg"); foreach (var p in S.acc) if (p.on == "me" && p.s == "diamond") a += AccV(p); return a; }
    public static float BonusLuck() { float a = ArtB("luck") + ModSum("me", "luck"); foreach (var p in S.acc) if (p.on == "me" && p.s == "emerald") a += AccV(p) * .8f; return a; }
    public static float BonusWalk() { return ArtB("walk") + ModSum("me", "walk"); }
    public static float BonusSwing() { return ModSum("me", "spd"); }
    // ---- accessory modifiers: rolled when a piece is crafted, stored as "dmg:3.4,spd:2.1" (percent)
    public static readonly (string k, string n, float lo, float hi)[] ACCMOD = { ("dmg", "damage", 2, 6), ("spd", "swing speed", 2, 5), ("luck", "lucky hits", 1, 4), ("walk", "walk speed", 2, 5) };
    public static string RollMods(string type, int q)
    {
        var pool = new List<(string k, string n, float lo, float hi)>(ACCMOD); var l = new List<string>(); int n = type == "necklace" ? 3 : 2; float scale = (type == "necklace" ? 1.6f : 1f) * (.6f + .8f * q / 100f);
        for (int i = 0; i < n && pool.Count > 0; i++) { int j = UnityEngine.Random.Range(0, pool.Count); var m = pool[j]; pool.RemoveAt(j); float v = Mathf.Round(Mathf.Lerp(m.lo, m.hi, UnityEngine.Random.value) * scale * 10) / 10f; l.Add(m.k + ":" + v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)); }
        return string.Join(",", l);
    }
    public static float Mod(Acc p, string k)
    {
        if (string.IsNullOrEmpty(p.mods)) return 0;
        foreach (var part in p.mods.Split(',')) { var kv = part.Split(':'); if (kv.Length == 2 && kv[0] == k && float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) return v / 100f; }
        return 0;
    }
    public static float ModSum(string who, string k) { float a = 0; foreach (var p in S.acc) if (p.on == who) a += Mod(p, k); return a; }
    public static string AccText(Acc p)
    {
        var l = new List<string>(); float b = AccV(p) * (p.s == "emerald" ? .8f : 1);
        l.Add("+" + Mathf.Round(b * 1000) / 10 + "% " + (p.s == "diamond" ? "damage" : "lucky hits"));
        foreach (var m in ACCMOD) { float v = Mod(p, m.k); if (v > 0) l.Add("+" + Mathf.Round(v * 1000) / 10 + "% " + m.n); }
        return string.Join(", ", l);
    }
    // put a piece on a wearer ("me" or a worker id): 2 rings and 1 necklace each. A full slot gives up its first piece. Pressing it again takes it off.
    public static void AccEquip(Acc p, string who)
    {
        if (p.on == who) { p.on = null; return; }
        int lim = p.t == "necklace" ? 1 : 2; var on = S.acc.FindAll(q => q.on == who && q.t == p.t && q != p);
        while (on.Count >= lim) { on[0].on = null; on.RemoveAt(0); }
        p.on = who;
    }
    public static string CosEq(string c) { return S.cosEq.TryGetValue(c, out var v) ? v : Data.COS[c].items[0].id; }
    public static CosItem CosNow(string c) { var id = CosEq(c); foreach (var it in Data.COS[c].items) if (it.id == id) return it; return Data.COS[c].items[0]; }
    public static float ToolB(int i) { return S.cosEq.TryGetValue("tool", out var id) && Data.TOOLB.TryGetValue(id, out var b) ? (i == 0 ? b.dmg : b.spd) : 0; }
    public static bool GOn(string set, string sl) { return State.Get(S.gear, set + "_" + sl) != 0 && State.Get(S.geq, set + "_" + sl) != 0; }
    public static bool SetOn(string set) { return GOn(set, "hat") && GOn(set, "shirt") && GOn(set, "shoes"); }
    // only one gear set can be worn
    public static void TakeOffOther(string set) { foreach (var kv in Data.GEAR) if (kv.Key != set) foreach (var p in kv.Value.p) S.geq[kv.Key + "_" + p.sl] = 0; }
    // small bonus of the current season: spring walking speed, summer damage, autumn sales, winter health
    public static int Sea() { return World.I != null ? World.I.seaIdx : 1; }
    public static float GearDmg(string rl) { return (SetOn(rl == "isle" ? "tf" : rl == "herb" ? "bt" : rl == "mine" ? "mn" : "lj") ? .10f : 0) + (Sea() == 1 ? .05f : 0); }
    static int Fg(string rl) { return State.Get(S.fg, rl == "isle" ? "d" : rl == "herb" ? "s" : rl == "mine" ? "p" : "a"); }
    static Tier F(string rl) { return Data.FG[Mathf.Clamp(Fg(rl), 0, Data.FG.Length - 1)]; }
    public static float FgDmg(string rl) { return F(rl).dmg; }
    public static float FgX(string rl) { return F(rl).x; }
    static bool Any(string sl) { return GOn("lj", sl) || GOn("mn", sl) || GOn("bt", sl) || GOn("tf", sl); }
    public static float Lk(string rl) { return F(rl).luck + (Any("hat") ? .03f : 0) + Pot("p_luck", .2f); }
    public static int HideHp() { int best = Mathf.Max(0, Mathf.Max(Depth("isle"), Mathf.Max(Depth("wood"), Depth("mine"))) - 1); return S.up["hp"] * Mathf.RoundToInt(6 * (1 + .1f * best)); }
    public static int GearHp() { return HideHp() + (Any("shirt") ? 12 : 0) + (Sea() == 3 ? 10 : 0) + Mathf.RoundToInt(ArtB("hp") * 100); }
    public static float GearWalk() { return (Any("shoes") ? .05f : 0) + (Sea() == 0 ? .05f : 0) + Pot("p_swift", .3f) + Pot("p_f0", .15f); }
    public static bool CanCorrupt(string rl) { return Fg(rl) >= 6; }
    public static float Hs() { return 1 + .35f * S.rebirths; }
    public static int AchN() { return S.ach.Count; }
    public static float Boost() { return (Sea() == 2 ? 1.05f : 1) * (1 + ArtB("sell")) * (1 + S.pk["gold"] * .15f) * (1 + AchN() * .02f) * (1 + Ab("sell")) * (float)TradeMul(); }
    public static int Pending() { return (int)Math.Min(2000000000, Math.Floor(Math.Sqrt(S.run / 100.0) * (1 + EndlessBonus()))); }
    public static int Cl() { int n = 0; foreach (var r in Data.REALMS) n += Mathf.Min(Data.Count(r), Depth(r)); return n; } // different districts cleared; Depth counts the endless ones too
    public static int Staff() { return S.wk.Count; }

    // ---------- crew
    public static readonly string[] NAMES_ = { "Alder", "Bram", "Cora", "Dov", "Elm", "Fenn", "Gus", "Hale", "Ivo", "Juno", "Kit", "Lark", "Mabel", "Nell", "Orrin", "Pip", "Quill", "Rue", "Sorrel", "Tamsin", "Ulf", "Vera", "Wren", "Yarrow", "Ziva", "Birch", "Clay", "Dunn", "Edda", "Flint", "Gwen", "Hob", "Ines", "Jory", "Knut", "Lena", "Moss", "Nico", "Opal", "Pike" };
    public static readonly string[][] TRAITS = { new[] { "Early riser", "Recovers energy 50% faster" }, new[] { "Iron lungs", "Works 30% longer between rests" }, new[] { "Quick learner", "Gains proficiency 50% faster" }, new[] { "Sprinter", "Walks 20% faster" } };
    public static long HireCost() { return 100L * Data.FIB[Mathf.Min(S.wk.Count + 4, Data.FIB.Length - 1)]; }
    public static long StatCost(int l) { return 30L * Data.FIB[Mathf.Min(l + 4, Data.FIB.Length - 1)]; }
    public static Worker MkW(string c, int ri = 0)
    {
        int Sm() { return 1 + UnityEngine.Random.Range(0, 3); }
        var taken = new HashSet<string>(); foreach (var w in S.wk) taken.Add(w.n);
        var pool = new List<string>(); foreach (var n in NAMES_) if (!taken.Contains(n)) pool.Add(n);
        return new Worker { id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + UnityEngine.Random.Range(0, 1000000), n = pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : "Worker " + (S.wk.Count + 1), c = c, d = ri, str = Sm(), spd = Sm(), end = Sm(), tr = UnityEngine.Random.Range(0, 4) };
    }
    public static string Wrl(Worker w) { return w.c == "finder" ? "isle" : w.c == "miner" ? "mine" : w.c == "botanist" ? "herb" : "wood"; }
    public static int ProfLv(Worker w, int ri) { return Mathf.Min(10, Mathf.FloorToInt(Mathf.Sqrt(w.Px(ri) / 3))); }
    // seconds of work a full energy bar lasts
    public static float WorkSeconds(Worker w) { return (30 + w.end * 5) * (w.tr == 1 ? 1.3f : 1); }
    public static float DutyOf(Worker w, float bf) { float mw = WorkSeconds(w), rt = (bf * 14 + (1 - bf) * 45) / (w.tr == 0 ? 1.5f : 1); return mw / (mw + rt); }
    public static float WkRate(Worker w, int ri, float bf)
    {
        return (float)(CrewVal(Wrl(w), ri) * CrewMul()) * .09f * (1 + .1f * (w.str - 1) + RoofB(2) + S.up["crewstr"] * .05f) * (1 + .07f * ProfLv(w, ri)) * DutyOf(w, bf) * (1 + Pot("p_morale", .05f)) * Boost() * (1 + S.up["train"] * .2f + S.pk["meals"] * .08f + RoofB(0)) * (1 + S.pk["dream"] * .25f) * (1 + RoofB(1)) * (1 + S.up["crewpay"] * .08f) * (1 + S.pk["wages"] * .06f) * (1 + Ab("crew")) * (1 + Pot("p_crew", .5f)) * (S.pet == "cat" ? 1.05f : 1);
    }
    static readonly Dictionary<string, float[]> GLOVB = new Dictionary<string, float[]> { { "leather", new float[] { 0, 0 } }, { "ember", new float[] { .05f, 0 } }, { "forest", new float[] { .05f, .03f } }, { "midnight", new float[] { .1f, .05f } } };
    static readonly Dictionary<string, float[]> ROOFB = new Dictionary<string, float[]> { { "terra", new float[] { 0, 0, 0, 0 } }, { "slate", new float[] { .05f, .05f, 0, .1f } }, { "moss", new float[] { .08f, .08f, .05f, .15f } }, { "royal", new float[] { .12f, .12f, .1f, .2f } } };
    static readonly Dictionary<string, float[]> LAMPB = new Dictionary<string, float[]> { { "warm", new float[] { 0, 0, 0, 0 } }, { "moon", new float[] { .05f, .05f, 0, .1f } }, { "jade", new float[] { .08f, .08f, .05f, .15f } }, { "rose", new float[] { .12f, .12f, .1f, .2f } } };
    static float CosB(Dictionary<string, float[]> t, string slot, int i) { string id; if (!S.cosEq.TryGetValue(slot, out id) || !t.ContainsKey(id)) return 0; return t[id][i]; }
    // what an equipped cosmetic gives, as text for the Cosmetics tab
    public static string CosDesc(string slot, string id)
    {
        string P(float v) { return "+" + Mathf.Round(v * 100) + "%"; }
        if (slot == "glove") { var g = GLOVB.TryGetValue(id, out var a) ? a : null; return g == null || g[0] + g[1] == 0 ? "No bonus" : P(g[0]) + " swing speed" + (g[1] > 0 ? ", " + P(g[1]) + " damage" : ""); }
        var t = slot == "roof" ? ROOFB : slot == "lamp" ? LAMPB : null; if (t == null || !t.TryGetValue(id, out var b) || b[0] + b[1] + b[2] + b[3] == 0) return "No bonus";
        return P(b[0] + b[1]) + " crew work speed" + (b[2] > 0 ? ", " + P(b[2]) + " crew strength" : "") + ", " + P(b[3]) + " rest recovery";
    }
    public static float GloveB(int i) { return CosB(GLOVB, "glove", i); }
    public static float RoofB(int i) { return CosB(ROOFB, "roof", i) + CosB(LAMPB, "lamp", i); }
    public static float BonusHelp(Worker w) { float a = ArtB("help") + S.hc * .04f; foreach (var p in S.acc) if (p.on == w.Id) a += AccV(p) + Mod(p, "dmg") + Mod(p, "spd") + .5f * (Mod(p, "walk") + Mod(p, "luck")); return a; }
    // what the crew earned while the game was closed (at most two hours)
    public static (long c, float sec) Away(float sec)
    {
        if (S.wk.Count == 0 || sec < 60) return (0, 0); sec = Mathf.Min(sec, 7200); float bf = Mathf.Min(1, Beds() / (float)S.wk.Count); double c = 0;
        foreach (var w in S.wk) { int ri = Mathf.Min(w.d, S.lv[Wrl(w)]); { double wc = WkRate(w, ri, bf) * sec * .9f; c += wc; w.earned += wc; } w.AddPx(ri, sec * .02f); }
        long r = (long)Math.Round(c); Game.Earn(r); return (r, sec);
    }
    public static int Beds() { int h = Mathf.Min(Data.HOUSEMAX, S.houses); return h > 0 ? (2 + S.hc / 2) * h + S.pk["beds"] : 0; }
    public static int Pseq(int n) { return n < Data.PSEQ.Length ? Data.PSEQ[n] : Mathf.RoundToInt(Data.PSEQ[5] * Mathf.Pow(1.5f, n - 5)); }
    public static int Pcost(Perk q) { return Pseq(S.pk[q.k]) * q.c; }
    public static long Price(ShopItem s) { return Sat(Math.Ceiling(s.c * Math.Pow(s.m, S.up[s.k]))); }
    public static int bulk = 1; // 1, 10 or 0 for max
    public static (int n, long cost) Plan(ShopItem s)
    {
        int lv = S.up[s.k], n = 0; long coins = S.coins, cost = 0; int want = bulk == 0 ? 1000000000 : bulk, top = Limit(s);
        while (n < want && lv < top) { long c = Sat(Math.Ceiling(s.c * Math.Pow(s.m, lv))); if (c > coins) break; coins -= c; cost += c; lv++; n++; }
        return (n, cost);
    }
    public static bool Buy(ShopItem s) { var p = Plan(s); if (p.n == 0) return false; S.coins -= p.cost; S.up[s.k] += p.n; return true; }
    // buy every upgrade of a category that you can afford, one level at a time, always the cheapest first
    public static (int n, long cost) BuyAll(string group)
    {
        int n = 0; long spent = 0;
        while (true)
        {
            ShopItem best = null; long bp = 0;
            foreach (var s in Data.SHOP) { if (s.g != group || S.up[s.k] >= Limit(s)) continue; long c = Price(s); if (c <= S.coins && (best == null || c < bp)) { best = s; bp = c; } }
            if (best == null) break; S.coins -= bp; S.up[best.k]++; n++; spent += bp;
        }
        return (n, spent);
    }
    public static string Cost2(ShopItem s) { var p = Plan(s); return p.n > 1 ? "×" + p.n + " · " + N(p.cost) + " coins" : N(Price(s)) + " coins"; }
    // numbers from a billion up are shortened the same way everywhere (prices, coin counter, rewards): 564B, 1.2T, 3.4Qa
    public static string N(long v)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        if (v > -1000000000L && v < 1000000000L) return v.ToString("#,0", ci);
        string[] u = { "B", "T", "Qa", "Qi" }; double d = System.Math.Abs((double)v) / 1e9; int i = 0;
        while (d >= 1000 && i < u.Length - 1) { d /= 1000; i++; }
        return (v < 0 ? "-" : "") + (d >= 100 ? d.ToString("0", ci) : d.ToString("0.#", ci)) + u[i];
    }

    // pay for a district sale
    public static long Pay(Dictionary<string, int> inv, float extra = 0)
    {
        bool ore = false, herb = false, loot = false; int n = 0; foreach (var kv in inv) { if (kv.Value > 0 && Data.IsHerb(kv.Key)) herb = true; else if (kv.Value > 0 && Data.IsLoot(kv.Key)) loot = true; else if (Data.ITEMS[kv.Key].ore) ore = true; n += kv.Value; }
        // any herbs in the pack sell it as a herb load; an empty ore entry must not turn it into an ore sale
        if (herb) loot = false; if (herb || loot) ore = false;
        return Sat(Math.Round((double)(n + extra) * (1 + S.up[loot ? "antique" : herb ? "press" : ore ? "smelt" : "saw"] * .25f) * (1 + S.pk[loot ? "imarket" : herb ? "hmarket" : ore ? "mmarket" : "wmarket"] * .15f) * (S.cls == (loot ? "finder" : herb ? "botanist" : ore ? "miner" : "lumberjack") ? 1.1f : 1) * (Buff("double") ? 2 : 1) * (1 + Pot("p_gold", .5f)) * Boost()));
    }

    // ---------- materials (stations and forge)
    public static int WoodN() { return State.Get(S.mat, "pine") + State.Get(S.mat, "oak") + State.Get(S.mat, "birch"); }
    public static long Hv(string k)
    {
        switch (k) { case "gold": return S.coins; case "pl": return S.pl; case "br": return S.br; case "wood": return WoodN(); case "acorns": return S.acorns; case "emerald": return S.cut["emerald"]; case "diamond": return S.cut["diamond"]; default: return State.Get(S.mat, k); }
    }
    public static bool Can((string k, int n)[] c) { foreach (var x in c) if (Hv(x.k) < x.n) return false; return true; }
    public static readonly Dictionary<string, string> NM = new Dictionary<string, string> { { "pl", "planks" }, { "br", "bricks" }, { "gold", "gold" }, { "wood", "wood" }, { "stone", "stone" }, { "gem", "gems" }, { "iron", "iron" }, { "emerald", "emerald" }, { "diamond", "diamond" }, { "coal", "coal" }, { "acorns", "prestige points" }, { "thyme", "thyme" }, { "chicory", "chicory" }, { "coneflower", "coneflower" }, { "silkweed", "silkweed" }, { "wirefiber", "wire fiber" }, { "hemp", "frost hemp" }, { "fungus", "fungus" }, { "bugloss", "bugloss" }, { "firebloom", "firebloom" }, { "ginseng", "wild ginseng" }, { "coins", "old coins" }, { "pearl", "pearls" }, { "amber", "amber" }, { "vase", "ancient vases" }, { "jade", "jade idols" }, { "mask", "silver masks" }, { "idol", "golden idols" }, { "crown", "royal crowns" } };
    public static string Cs((string k, int n)[] c) { var l = new List<string>(); foreach (var x in c) l.Add(N(x.n) + " " + NM[x.k]); return string.Join(", ", l); }
    public static void Pays((string k, int n)[] c)
    {
        foreach (var (k, n) in c)
        {
            if (k == "gold") S.coins -= n; else if (k == "pl") S.pl -= n; else if (k == "br") S.br -= n; else if (k == "acorns") S.acorns -= n;
            else if (k == "emerald" || k == "diamond") S.cut[k] -= n;
            else if (k == "wood") { int l = n; foreach (var w in new[] { "pine", "oak", "birch" }) { int t = Mathf.Min(l, State.Get(S.mat, w)); S.mat[w] = State.Get(S.mat, w) - t; l -= t; } }
            else S.mat[k] = State.Get(S.mat, k) - n;
        }
    }
    public static (string k, int n)[] HCost(int n) { return new[] { ("pl", Mathf.RoundToInt(12 * Mathf.Pow(1.7f, n))), ("br", Mathf.RoundToInt(8 * Mathf.Pow(1.7f, n))), ("gold", Mathf.RoundToInt(300 * Mathf.Pow(2, n))) }; }
    public static (string k, int n)[] HcCost(int l) { return new[] { ("pl", Mathf.RoundToInt(20 * Mathf.Pow(1.8f, l))), ("br", Mathf.RoundToInt(14 * Mathf.Pow(1.8f, l))), ("gold", Mathf.RoundToInt(500 * Mathf.Pow(2.2f, l))) }; }
}
