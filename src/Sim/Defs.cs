using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Vier Rohstoffe, mit denen bezahlt wird, dann die Waren der Versorgung: Sie liegen im selben Lager, lassen sich aber nur weiterverarbeiten, verzehren oder verkaufen.</summary>
    public enum Res : byte { Food, Wood, Stone, Silver, Grain, Flour, Bread, Hops, Beer, None = 255 }

    /// <summary>Alle Entitätstypen. Die Zahlenwerte sind Teil des Netzwerkprotokolls und der Spielstände.</summary>
    public enum Kind : byte
    {
        None = 0,
        // Einheiten
        Settler = 1, Scout, Spearman, Swordsman, Archer, Rider, Catapult,
        Healer, Ram, Thresher, Hammerer, HorseArcher, Harpooner, Cataphract, Stalker,
        Crossbow, Lancer, BoltThrower, Cannon, SiegeTower, Sapper,
        // Schiffe
        FishingBoat, Ferry, Cog, FireShip, ThunderCog, Longship, Dromon,
        TradeCart,
        // Sondertruppen der Franken, Wikinger und Osmanen; Drekkar ist das Drachenschiff
        Axeman, Berserker, Janissary, Drekkar,
        /// <summary>Überfallmodus: Burgherr der Verteidiger, bei den Angreifern ihr Heerführer. Lässt sich nicht ausbilden.</summary>
        Lord,
        // Gebäude
        Hall = 40, Hut, Depot, Field, Barracks, Range, Stable, Workshop, Smithy, Tower, Wall, Gate, Market, Fortress,
        // Burgbau
        Palisade, Stair, Bastion, Cauldron, Moat, Drawbridge, Trap, Pitch, Brazier,
        // Belagerung: legen Mineure an, nicht im Baumenü
        Tunnel,
        // Versorgung
        Wheat, Hopyard, Mill, Bakery, Brewery, Tavern,
        // Am und im Wasser
        Harbor, Weir,
        /// <summary>Kloster: verwahrt Reliquien. Wunder: je Volk ein eigenes Bauwerk, siehe Defs.WonderNames.</summary>
        Abbey, Wonder,
        // Umgebung
        Tree = 80, Berries, StoneRock, SilverRock, Shoal, ShoreFish, Marker,
        // Tiere
        Sheep, Deer, Boar,
        /// <summary>Liegt frei herum, wird getragen oder ruht in einem Kloster, siehe World.Relics.</summary>
        Relic
    }

    /// <summary>Zu welcher Gruppe eine Art gehört; so stehen die Zahlenwerte nur in der Aufzählung.</summary>
    public static class Kinds
    {
        public static bool Mobile(this Kind k) => k > Kind.None && k < Kind.Hall;
        public static bool Structure(this Kind k) => k >= Kind.Hall && k < Kind.Tree;
        public static bool Scenery(this Kind k) => k >= Kind.Tree && k < Kind.Marker;
        public static bool Beast(this Kind k) => k >= Kind.Sheep && k <= Kind.Boar;
        /// <summary>Vorkommen im Wasser.</summary>
        public static bool Fishy(this Kind k) => k == Kind.Shoal || k == Kind.ShoreFish;
    }

    /// <summary>Neun Völker des Mittelalters. Die Zahlenwerte stehen in Spielständen, neue kommen hinten an.</summary>
    public enum Faction : byte { Boehmen, Sachsen, Mongolen, Normannen, Byzantiner, Schotten, Franken, Wikinger, Osmanen }

    [Flags]
    public enum Tag { None = 0, Infantry = 1, Mounted = 2, Ranged = 4, Siege = 8, Building = 16, Worker = 32, Healer = 64, Ship = 128 }

    public enum Tech : byte
    {
        None = 0, Era2, Era3, Blades1, Blades2, Armor1, Armor2, Arrows1, Arrows2, Tools1, Tools2, Masonry,
        Horseshoes, Breeding, Windlass, Drill, Pikes, Powder, Frames, Herbs, Ladders,
        Nets, Hull, Rigging,
        Caravan, Pilgrims,
        // Vierte Epoche und dritte Stufen
        Era4, Blades3, Armor3, Arrows3, Tools3, Masonry2, Barding, Levy, Champions, Arbalest, Paladins, Elite, SiegeCraft, Fleet, Keeps,
        // Kloster: schneller und aus größerer Entfernung bekehren; eigene Leute lassen sich schwerer bekehren
        Fervor, Resolve
    }

    public struct Cost
    {
        public int Food, Wood, Stone, Silver;
        public Cost(int f, int w, int s = 0, int g = 0) { Food = f; Wood = w; Stone = s; Silver = g; }
        public int this[int i] => i == 0 ? Food : i == 1 ? Wood : i == 2 ? Stone : Silver;
        public Cost Percent(int p) => new Cost(Food * p / 100, Wood * p / 100, Stone * p / 100, Silver * p / 100);
    }

    public sealed class Def
    {
        public Kind Kind;
        public string Name = "", Info = "";
        public Tag Tags;
        public Cost Cost;
        public int BuildTicks;
        public int Hp;
        public int Era = 1;
        public int Attack, Armor, PierceArmor;
        public bool Pierce;
        public bool Cleaves;       // Fernkämpfer, dessen Wurf wie ein Hieb wirkt: zählt gegen Nahkampfrüstung, geschärfte Klingen statt besserer Pfeile
        public int Range;          // Festkomma, 1024 = ein Feld
        public int MinRange;
        public int Cooldown;       // Ticks
        public int Speed;          // Festkomma pro Tick
        public int Sight = 6;      // Felder
        public int Splash;         // Festkomma-Radius
        public Tag BonusVs; public int Bonus;
        public bool Lob;           // Geschoss mit Flächenwirkung am Einschlag (Steinwerfer, Donnerrohr)
        public bool Skewer;        // Bolzen trifft alle Feinde auf seiner Bahn
        public int Penetrate = 1;  // Teiler für die Rüstung des Ziels
        public int Volley = 1;     // Pfeile je Salve
        public int Crew;           // so viele Leute passen hinein (Belagerungsturm, Stollen, Schiff, Wachturm, Feste)
        public Tech Needs;         // zusätzlich nötige Forschung
        public int Food;           // Nahrung, die ein erlegtes Tier liefert
        public int Pop;            // Bevölkerungsverbrauch
        public int Housing;        // bereitgestellter Wohnraum
        public Res Grows = Res.None;                       // Feld: was der eine Bauer hier erntet
        public Res In = Res.None, Out = Res.None;          // Werkstatt: macht aus In ...
        public int Craft;                                  // ... in so vielen Ticks je Stück Out
        public int Guests;         // Schenke: so viele Leute bekommen hier ihr Bier
        public int Size = 1;       // Kantenlänge bei Gebäuden
        public Kind[] Trains = Array.Empty<Kind>();
        public Tech[] Techs = Array.Empty<Tech>();
        public bool IsBuilding => (Tags & Tag.Building) != 0;
        public bool IsUnit => Kind.Mobile();
        public bool IsAnimal => Kind.Beast();
        public bool IsShip => (Tags & Tag.Ship) != 0;
        public bool IsDropOff;
        /// <summary>Feld, Werkstatt; beide beschäftigen genau einen Siedler.</summary>
        public bool Tilled => Grows != Res.None;
        public bool Crafts => Craft > 0;
        public bool Deck;          // oben begehbar: Mauer, Tor, Bastion, Pechkessel
        public bool Work;          // Erdwerk ohne Aufbau: kein Ziel für Geschosse, versperrt höchstens den Weg
        public bool Line;          // wird durch Ziehen in einer Linie gebaut
        public bool Arrows;        // verschießt Pfeile oder Bolzen, die sich am Feuerkorb entzünden lassen
        public bool Wooden;        // brennt: Brandpfeile richten Schaden an
        public int Only = -1;      // nur für dieses Volk
        public int Turn;           // Schiff: Wendung je Tick, 1024 = einmal rundum
        public int Length;         // Schiff: Länge des Rumpfes in Festkomma, für den Abstand zu anderen; er ist zwei Fünftel so breit
    }

    public sealed class TechDef
    {
        public Tech Tech, Requires;
        public string Name = "", Info = "";
        public Cost Cost;
        public int Ticks;
        public int Era = 1;
    }

    public static class Defs
    {
        public const int One = 1024;
        public const int TicksPerSecond = 20;
        public const int MaxPop = 120;
        public const int CarryMax = 10;
        /// <summary>Lagerplätze je Spieler: vier Rohstoffe, fünf Waren.</summary>
        public const int Goods = 9;

        static readonly Dictionary<Kind, Def> map = new Dictionary<Kind, Def>();
        static readonly Dictionary<Tech, TechDef> techs = new Dictionary<Tech, TechDef>();
        public static IEnumerable<Def> All => map.Values;
        public static Def Get(Kind k) => map[k];
        public static bool Exists(Kind k) => map.ContainsKey(k);
        public static TechDef Get(Tech t) => techs[t];
        public static bool Exists(Tech t) => techs.ContainsKey(t);

        public static readonly Kind[] Buildable =
        {
            Kind.Hut, Kind.Depot, Kind.Field, Kind.Barracks, Kind.Range, Kind.Stable, Kind.Smithy, Kind.Workshop, Kind.Market, Kind.Harbor, Kind.Abbey, Kind.Hall, Kind.Wonder
        };
        /// <summary>Zweite Seite des Baumenüs: was die Leute satt und zufrieden macht. Der Acker steht auf beiden Seiten.</summary>
        public static readonly Kind[] Supply =
        {
            Kind.Field, Kind.Wheat, Kind.Mill, Kind.Bakery, Kind.Hopyard, Kind.Brewery, Kind.Tavern
        };
        /// <summary>Dritte Seite des Baumenüs: alles, was zu einer Burg gehört.</summary>
        public static readonly Kind[] Castle =
        {
            Kind.Palisade, Kind.Wall, Kind.Gate, Kind.Stair, Kind.Tower, Kind.Bastion, Kind.Cauldron, Kind.Fortress, Kind.Moat, Kind.Drawbridge, Kind.Trap, Kind.Pitch, Kind.Brazier
        };

        /// <summary>Was Fischerkähne auf dem Wasser anlegen.</summary>
        public static readonly Kind[] Afloat = { Kind.Weir };

        public static readonly string[] FactionNames = { "Böhmen", "Sachsen", "Mongolen", "Normannen", "Byzantiner", "Schotten", "Franken", "Wikinger", "Osmanen" };
        public static readonly string[] FactionInfo =
        {
            "Nahrung und Holz +15 %. Einzigartig: Dreschflegler.",
            "Stein und Silber +20 %, Fußtruppen +10 % Leben. Einzigartig: Hammerträger.",
            "Berittene 10 % schneller und günstiger. Einzigartig: Bogenreiter.",
            "Bogenschützen +1 Reichweite, Türme −25 %. Einzigartig: Harpunier, Langschiff.",
            "Heilung doppelt so schnell, besserer Tauschkurs. Einzigartig: Kataphrakt, Dromone.",
            "Gebäude kosten 15 % weniger Holz. Einzigartig: Dickichtjäger.",
            "Berittene +15 % Leben, Festen −25 %. Einzigartig: Axtwerfer.",
            "Fußtruppen 10 % schneller, Schiffe −20 %. Einzigartig: Berserker, Drachenschiff.",
            "Ausbildung 15 % schneller, Pulverwaffen −20 % und ohne Forschung. Einzigartig: Janitschar."
        };
        /// <summary>Das Wunder jedes Volkes, nach einem Bauwerk seiner Zeit.</summary>
        public static readonly string[] WonderNames = { "Veitsdom zu Prag", "Kaiserpfalz zu Goslar", "Palast von Karakorum", "Abtei Mont-Saint-Michel", "Hagia Sophia", "Wasserburg Caerlaverock", "Pfalzkapelle zu Aachen", "Stabkirche zu Borgund", "Üç-Şerefeli-Moschee zu Edirne" };
        /// <summary>Herrscher und Heerführer, nach denen Computergegner heißen; ohne Beinamen mit Artikel, damit „Wunder von …“ stimmt.</summary>
        public static readonly string[][] Rulers =
        {
            new[] { "Jan Žižka", "König Ottokar", "König Wenzel", "König Johann" }, new[] { "Kaiser Otto", "König Heinrich", "Herzog Widukind", "Markgraf Gero" }, new[] { "Dschingis Khan", "Batu Khan", "Kublai Khan", "Ögedei Khan" },
            new[] { "Herzog Wilhelm", "Robert Guiskard", "Herzog Rollo", "König Roger" }, new[] { "Kaiser Basileios", "Kaiser Alexios", "Kaiserin Irene", "Kaiser Justinian" }, new[] { "William Wallace", "Robert Bruce", "König Malcolm", "König David" },
            new[] { "Kaiser Karl", "Karl Martell", "König Chlodwig", "König Pippin" }, new[] { "Harald Blauzahn", "Ragnar Lodbrok", "Erik Blutaxt", "König Knut" }, new[] { "Sultan Murad", "Sultan Mehmed", "Sultan Osman", "Sultan Orhan" }
        };
        public static readonly string[] EraNames = { "", "Siedlung", "Mark", "Reich", "Großreich" };
        public static readonly string[] ResNames = { "Nahrung", "Holz", "Stein", "Silber", "Weizen", "Mehl", "Brot", "Hopfen", "Bier" };

        static void Add(Def d) => map[d.Kind] = d;
        static void Add(TechDef d) => techs[d.Tech] = d;
        static int Sec(int s) => s * TicksPerSecond;
        static int Tiles(int tenths) => tenths * One / 10;

        static Defs()
        {
            // ---- Einheiten ----
            Add(new Def { Kind = Kind.Settler, Name = "Siedler", Info = "Sammelt Rohstoffe, errichtet Gebäude und bessert sie aus, ebenso Geschütze und Belagerungsgerät. Gegen Truppen kaum eine Hilfe, aber mit Axt und Hacke zerlegen mehrere zusammen ein unbewachtes Geschütz.", Tags = Tag.Worker, Cost = new Cost(50, 0), BuildTicks = Sec(16), Hp = 40, Attack = 3, Range = Tiles(6), Cooldown = 30, Speed = 56, Pop = 1, Sight = 6 });
            Add(new Def { Kind = Kind.Scout, Name = "Späher", Info = "Schnell, große Sichtweite, kaum Kampfkraft.", Tags = Tag.Mounted, Cost = new Cost(70, 0), BuildTicks = Sec(18), Hp = 55, Attack = 3, PierceArmor = 2, Range = Tiles(7), Cooldown = 36, Speed = 112, Pop = 1, Sight = 10 });
            Add(new Def { Kind = Kind.Spearman, Name = "Speerträger", Info = "Günstig, stark gegen Berittene.", Tags = Tag.Infantry, Cost = new Cost(40, 25), BuildTicks = Sec(15), Hp = 55, Attack = 5, Range = Tiles(9), Cooldown = 36, Speed = 62, Pop = 1, BonusVs = Tag.Mounted, Bonus = 12 });
            Add(new Def { Kind = Kind.Swordsman, Name = "Schildkämpfer", Info = "Robuste Fußtruppe, gut gegen Speerträger und Gebäude.", Tags = Tag.Infantry, Cost = new Cost(55, 0, 0, 25), BuildTicks = Sec(18), Hp = 80, Era = 2, Attack = 9, Armor = 2, PierceArmor = 1, Range = Tiles(6), Cooldown = 36, Speed = 58, Pop = 1, BonusVs = Tag.Building, Bonus = 4 });
            Add(new Def { Kind = Kind.Archer, Name = "Bogenschütze", Info = "Fernkämpfer, stark gegen langsame Fußtruppen.", Tags = Tag.Ranged, Cost = new Cost(0, 35, 0, 30), BuildTicks = Sec(18), Hp = 38, Attack = 5, Pierce = true, Range = Tiles(50), Cooldown = 38, Speed = 60, Pop = 1, Sight = 8, BonusVs = Tag.Infantry, Bonus = 1 });
            Add(new Def { Kind = Kind.Rider, Name = "Lanzenreiter", Info = "Schnelle Sturmtruppe gegen Schützen und Belagerungsgerät.", Tags = Tag.Mounted, Cost = new Cost(70, 0, 0, 55), BuildTicks = Sec(24), Hp = 110, Era = 2, Attack = 10, Armor = 1, PierceArmor = 3, Range = Tiles(8), Cooldown = 38, Speed = 98, Pop = 2, Sight = 8, BonusVs = Tag.Ranged | Tag.Siege, Bonus = 4 });
            Add(new Def { Kind = Kind.Catapult, Name = "Steinwerfer", Info = "Flächenschaden, zerlegt Gebäude. Braucht Begleitschutz.", Tags = Tag.Siege, Cost = new Cost(0, 150, 0, 110), BuildTicks = Sec(36), Hp = 90, Era = 3, Attack = 38, PierceArmor = 6, Range = Tiles(85), MinRange = Tiles(20), Cooldown = 100, Speed = 40, Splash = Tiles(12), Lob = true, Pop = 3, Sight = 9, BonusVs = Tag.Building, Bonus = 70 });
            Add(new Def { Kind = Kind.Crossbow, Name = "Armbrustschütze", Info = "Lädt langsam, aber der Bolzen halbiert jede Rüstung. Stark gegen Gepanzerte.", Tags = Tag.Ranged, Cost = new Cost(0, 45, 0, 45), BuildTicks = Sec(22), Hp = 48, Era = 2, Attack = 11, Pierce = true, Penetrate = 2, Armor = 1, Range = Tiles(46), Cooldown = 66, Speed = 54, Pop = 1, Sight = 8 });
            Add(new Def { Kind = Kind.Lancer, Name = "Panzerreiter", Info = "Schwere Reiterei auf geharnischtem Pferd, überrennt Fußtruppen. Speere und Armbrüste fürchtet sie.", Tags = Tag.Mounted, Cost = new Cost(110, 0, 0, 105), BuildTicks = Sec(34), Hp = 175, Era = 3, Attack = 13, Armor = 4, PierceArmor = 5, Range = Tiles(9), Cooldown = 42, Speed = 82, Pop = 3, Sight = 7, BonusVs = Tag.Infantry, Bonus = 3 });
            Add(new Def { Kind = Kind.BoltThrower, Name = "Bolzenwerfer", Info = "Schwere Standarmbrust: der Bolzen durchschlägt alle Feinde auf seiner Bahn. Schwach gegen Gebäude.", Tags = Tag.Siege, Cost = new Cost(0, 110, 0, 80), BuildTicks = Sec(30), Hp = 75, Era = 2, Attack = 15, Pierce = true, Skewer = true, PierceArmor = 5, Range = Tiles(72), MinRange = Tiles(15), Cooldown = 70, Speed = 42, Pop = 2, Sight = 9 });
            Add(new Def { Kind = Kind.Cannon, Name = "Donnerrohr", Info = "Pulvergeschütz mit der größten Reichweite. Bricht Mauern in wenigen Schüssen, feuert aber sehr langsam.", Tags = Tag.Siege, Cost = new Cost(0, 130, 0, 220), BuildTicks = Sec(44), Hp = 85, Era = 3, Needs = Tech.Powder, Attack = 52, PierceArmor = 6, Range = Tiles(100), MinRange = Tiles(25), Cooldown = 150, Speed = 34, Splash = Tiles(8), Lob = true, Pop = 4, Sight = 10, BonusVs = Tag.Building, Bonus = 150 });

            Add(new Def { Kind = Kind.Healer, Name = "Heilkundige", Info = "Versorgt verletzte Verbündete in der Nähe und bekehrt feindliche Leute: Redet er lange genug auf sie ein, wechseln sie die Seite. Danach braucht er eine Zeit der Andacht. Trägt Reliquien ins Kloster.", Tags = Tag.Healer, Cost = new Cost(40, 0, 0, 60), BuildTicks = Sec(24), Hp = 35, Era = 2, Range = Tiles(30), Cooldown = 10, Speed = 58, Pop = 1, Sight = 8 });
            Add(new Def { Kind = Kind.Ram, Name = "Rammbock", Info = "Kaum von Pfeilen zu stoppen, reißt Tore und Mauern ein. Wehrlos gegen Nahkämpfer.", Tags = Tag.Siege, Cost = new Cost(0, 140, 0, 50), BuildTicks = Sec(30), Hp = 190, Era = 2, Attack = 3, PierceArmor = 60, Range = Tiles(8), Cooldown = 70, Speed = 36, Pop = 3, BonusVs = Tag.Building, Bonus = 75 });
            Add(new Def { Kind = Kind.SiegeTower, Name = "Belagerungsturm", Info = "Bringt bis zu 8 Fußsoldaten geschützt an die Mauer: Fallbrücke hinab, und sie stürmen den Wehrgang. Danach dient er allen eigenen Fußtruppen als Aufgang. Bis zu 3 Schützen feuern von der Plattform. Gräben halten ihn auf.", Tags = Tag.Siege, Cost = new Cost(0, 180, 0, 60), BuildTicks = Sec(36), Hp = 280, Era = 2, PierceArmor = 60, Speed = 28, Pop = 3, Sight = 8, Crew = 8 });
            Add(new Def { Kind = Kind.Sapper, Name = "Mineur", Info = "Gräbt 3 bis 8 Felder vor Mauern, Toren und Türmen einen Stollen und bringt sie von unten zum Einsturz. Mehrere graben schneller. Ein Graben oder Wasser auf dem Weg flutet den Stollen.", Tags = Tag.Infantry, Cost = new Cost(45, 30, 0, 20), BuildTicks = Sec(18), Hp = 50, Era = 2, Attack = 4, Range = Tiles(6), Cooldown = 36, Speed = 58, Pop = 1, BonusVs = Tag.Building, Bonus = 8 });
            // Je Volk eine Spezialtruppe
            Add(new Def { Kind = Kind.Thresher, Only = (int)Faction.Boehmen, Name = "Dreschflegler", Info = "Bauernaufgebot mit weit ausholendem Kriegsflegel: trifft mehrere Gegner zugleich.", Tags = Tag.Infantry, Cost = new Cost(60, 30), BuildTicks = Sec(16), Hp = 65, Era = 2, Attack = 6, Range = Tiles(9), Cooldown = 40, Speed = 62, Splash = Tiles(9), Pop = 1 });
            Add(new Def { Kind = Kind.Hammerer, Only = (int)Faction.Sachsen, Name = "Hammerträger", Info = "Gepanzerter Bergmann, zertrümmert Rüstungen und Gebäude. Langsam.", Tags = Tag.Infantry, Cost = new Cost(75, 0, 0, 50), BuildTicks = Sec(24), Hp = 115, Era = 2, Attack = 14, Armor = 4, PierceArmor = 2, Range = Tiles(7), Cooldown = 52, Speed = 46, Pop = 1, BonusVs = Tag.Building, Bonus = 14 });
            Add(new Def { Kind = Kind.HorseArcher, Only = (int)Faction.Mongolen, Name = "Bogenreiter", Info = "Schießt vom Sattel und ist schneller als jede Fußtruppe.", Tags = Tag.Mounted | Tag.Ranged, Cost = new Cost(50, 40, 0, 50), BuildTicks = Sec(26), Hp = 65, Era = 2, Attack = 6, Pierce = true, PierceArmor = 1, Range = Tiles(38), Cooldown = 42, Speed = 92, Pop = 2, Sight = 8 });
            Add(new Def { Kind = Kind.Harpooner, Only = (int)Faction.Normannen, Name = "Harpunier", Info = "Schwere Wurfspieße auf kurze Entfernung, gefürchtet bei Reitern.", Tags = Tag.Ranged, Cost = new Cost(45, 45), BuildTicks = Sec(18), Hp = 60, Era = 2, Attack = 9, Pierce = true, Armor = 1, PierceArmor = 1, Range = Tiles(28), Cooldown = 50, Speed = 60, Pop = 1, BonusVs = Tag.Mounted, Bonus = 8 });
            Add(new Def { Kind = Kind.Cataphract, Only = (int)Faction.Byzantiner, Name = "Kataphrakt", Info = "Schwer gerüsteter Leibgardist zu Pferd mit Streitkolben. Teuer und kaum aufzuhalten.", Tags = Tag.Mounted, Cost = new Cost(90, 0, 0, 90), BuildTicks = Sec(32), Hp = 160, Era = 2, Attack = 12, Armor = 3, PierceArmor = 4, Range = Tiles(8), Cooldown = 42, Speed = 84, Pop = 3, Sight = 7 });
            Add(new Def { Kind = Kind.Stalker, Only = (int)Faction.Schotten, Name = "Dickichtjäger", Info = "Flinker Plänkler, jagt gegnerische Schützen und Belagerungsgerät.", Tags = Tag.Ranged, Cost = new Cost(35, 50), BuildTicks = Sec(16), Hp = 42, Era = 2, Attack = 4, Pierce = true, PierceArmor = 4, Range = Tiles(45), Cooldown = 34, Speed = 74, Pop = 1, Sight = 10, BonusVs = Tag.Ranged | Tag.Siege, Bonus = 5 });
            Add(new Def { Kind = Kind.Axeman, Only = (int)Faction.Franken, Name = "Axtwerfer", Info = "Schleudert schwere Wurfäxte auf kurze Entfernung. Sie wirken wie ein Hieb: Schilde und Wämser gegen Pfeile helfen wenig, und geschärfte Klingen machen sie noch gefährlicher.", Tags = Tag.Infantry, Cost = new Cost(55, 0, 0, 30), BuildTicks = Sec(18), Hp = 62, Era = 2, Attack = 8, Pierce = true, Cleaves = true, Armor = 1, PierceArmor = 1, Range = Tiles(30), Cooldown = 40, Speed = 62, Pop = 1, Sight = 7 });
            Add(new Def { Kind = Kind.Berserker, Only = (int)Faction.Wikinger, Name = "Berserker", Info = "Kämpft mit zwei Äxten. Seine Wunden schließen sich von selbst, sogar mitten im Gefecht. Unter halbem Leben packt ihn die Raserei: Er schlägt anderthalbmal so hart zu.", Tags = Tag.Infantry, Cost = new Cost(65, 0, 0, 30), BuildTicks = Sec(19), Hp = 78, Era = 2, Attack = 10, Armor = 1, PierceArmor = 1, Range = Tiles(6), Cooldown = 34, Speed = 64, Pop = 1 });
            Add(new Def { Kind = Kind.Janissary, Only = (int)Faction.Osmanen, Name = "Janitschar", Info = "Leibwächter des Sultans mit Luntenrohr: Ein Schuss trifft härter als jeder Bolzen und durchschlägt Rüstungen. Das Laden dauert seine Zeit.", Tags = Tag.Ranged, Cost = new Cost(55, 0, 0, 55), BuildTicks = Sec(22), Hp = 52, Era = 2, Attack = 24, Pierce = true, Penetrate = 3, Range = Tiles(52), Cooldown = 100, Speed = 58, Pop = 1, Sight = 8 });

            // ---- Schiffe ----
            Add(new Def { Kind = Kind.FishingBoat, Name = "Fischerkahn", Info = "Holt Fischschwärme auf offenem Wasser ein und bringt den Fang zum Hafen. Setzt Fischreusen.", Tags = Tag.Worker | Tag.Ship, Cost = new Cost(0, 70), BuildTicks = Sec(16), Hp = 55, PierceArmor = 1, Speed = 62, Turn = 16, Length = Tiles(15), Pop = 1, Sight = 7 });
            Add(new Def { Kind = Kind.Ferry, Name = "Lastkahn", Info = "Bringt bis zu 10 Einheiten über das Wasser, auch Reiter und Belagerungsgerät. Bis zu 3 Schützen an Bord schießen mit. Sinkt er fern vom Ufer, ertrinken alle.", Tags = Tag.Ship, Cost = new Cost(0, 110), BuildTicks = Sec(20), Hp = 130, Armor = 1, PierceArmor = 3, Speed = 72, Turn = 10, Length = Tiles(25), Pop = 1, Sight = 7, Crew = 10 });
            Add(new Def { Kind = Kind.Cog, Name = "Kriegskogge", Info = "Hochbordiges Segelschiff mit Schützen in den Kastellen. Hält Abstand und ist gegen Brander im Vorteil.", Tags = Tag.Ship, Cost = new Cost(0, 100, 0, 45), BuildTicks = Sec(26), Hp = 150, Era = 2, Attack = 8, Pierce = true, Volley = 2, Armor = 1, PierceArmor = 3, Range = Tiles(60), Cooldown = 40, Speed = 70, Turn = 9, Length = Tiles(24), Pop = 2, Sight = 9 });
            Add(new Def { Kind = Kind.FireShip, Name = "Brander", Info = "Mit Pech und Reisig beladen: legt sich längsseits an Schiffe, Häfen und Ufertürme und geht in Flammen auf. Verheerend, aber nur einmal.", Tags = Tag.Ship, Cost = new Cost(0, 80, 0, 50), BuildTicks = Sec(20), Hp = 60, Era = 2, Attack = 110, PierceArmor = 2, Range = Tiles(16), Cooldown = 20, Speed = 90, Turn = 13, Length = Tiles(17), Splash = Tiles(24), Pop = 1, Sight = 8, BonusVs = Tag.Building, Bonus = 130 });
            Add(new Def { Kind = Kind.ThunderCog, Name = "Donnerkogge", Info = "Schweres Schiff mit Donnerrohr an Deck: zerschlägt Häfen, Türme und Mauern von See aus. Langsam und auf Geleitschutz angewiesen.", Tags = Tag.Ship, Cost = new Cost(0, 190, 0, 210), BuildTicks = Sec(42), Hp = 190, Era = 3, Needs = Tech.Powder, Attack = 46, Armor = 1, PierceArmor = 4, Range = Tiles(95), MinRange = Tiles(25), Cooldown = 140, Speed = 54, Turn = 7, Length = Tiles(27), Splash = Tiles(8), Lob = true, Pop = 3, Sight = 10, BonusVs = Tag.Building, Bonus = 110 });
            Add(new Def { Kind = Kind.Longship, Only = (int)Faction.Normannen, Name = "Langschiff", Info = "Schnelles Drachenboot: Die Mannschaft schleudert Wurfspieße, und bis zu 6 Krieger fahren mit und landen an jedem Ufer.", Tags = Tag.Ship, Cost = new Cost(0, 95, 0, 40), BuildTicks = Sec(22), Hp = 140, Era = 2, Attack = 9, Pierce = true, Volley = 2, Armor = 1, PierceArmor = 2, Range = Tiles(42), Cooldown = 40, Speed = 92, Turn = 13, Length = Tiles(26), Pop = 2, Sight = 9, Crew = 6 });
            Add(new Def { Kind = Kind.Dromon, Only = (int)Faction.Byzantiner, Name = "Dromone", Info = "Rudergaleere mit Griechischem Feuer: Ein Flammenstrahl auf kurze Entfernung verbrennt Schiffe, Häfen und alles aus Holz.", Tags = Tag.Ship, Cost = new Cost(0, 110, 0, 75), BuildTicks = Sec(28), Hp = 185, Era = 2, Attack = 7, Armor = 1, PierceArmor = 3, Range = Tiles(28), Cooldown = 16, Speed = 76, Turn = 11, Length = Tiles(27), Splash = Tiles(9), Pop = 2, Sight = 8 });
            Add(new Def { Kind = Kind.Drekkar, Only = (int)Faction.Wikinger, Name = "Drachenschiff", Info = "Größtes aller Langschiffe, mit vergoldetem Drachenhaupt. Drei Speere je Salve, und bis zu 10 Krieger fahren mit und landen an jedem Ufer.", Tags = Tag.Ship, Cost = new Cost(0, 135, 0, 65), BuildTicks = Sec(28), Hp = 185, Era = 2, Attack = 9, Pierce = true, Volley = 3, Armor = 1, PierceArmor = 2, Range = Tiles(42), Cooldown = 42, Speed = 88, Turn = 11, Length = Tiles(30), Pop = 2, Sight = 9, Crew = 10 });
            Add(new Def { Kind = Kind.Lord, Name = "Burgherr", Info = "Mit ihm steht und fällt die Burg: Stirbt er, ist alles verloren. Er kämpft für drei, und seine Wunden schließen sich mit der Zeit. In der Feste ist er am sichersten. Jeder Verteidiger darf ihm befehlen.", Tags = Tag.Infantry, Hp = 280, Attack = 15, Armor = 3, PierceArmor = 3, Range = Tiles(8), Cooldown = 32, Speed = 60, Sight = 8 });

            // ---- Gebäude ----
            Add(new Def { Kind = Kind.Hall, Name = "Markthalle", Crew = 15, Info = "Zentrum der Siedlung: bildet Siedler aus, nimmt Rohstoffe an, erforscht Epochen. Bis zu 15 Leute zu Fuß finden darin Schutz.", Tags = Tag.Building, Cost = new Cost(0, 350, 200), BuildTicks = Sec(90), Hp = 1800, Era = 2, Attack = 6, Pierce = true, Range = Tiles(65), Cooldown = 40, PierceArmor = 8, Armor = 2, Housing = 10, Size = 4, Sight = 9, IsDropOff = true, Trains = new[] { Kind.Settler, Kind.Scout, Kind.Healer }, Techs = new[] { Tech.Era2, Tech.Era3, Tech.Era4, Tech.Herbs } });
            Add(new Def { Kind = Kind.Hut, Name = "Hütte", Info = "Wohnraum für 8 Einheiten.", Tags = Tag.Building, Cost = new Cost(0, 40), BuildTicks = Sec(18), Hp = 350, PierceArmor = 6, Housing = 8, Size = 2, Sight = 4 });
            Add(new Def { Kind = Kind.Depot, Name = "Lagerhaus", Info = "Abgabestelle für alle Rohstoffe, erforscht Werkzeuge.", Tags = Tag.Building, Cost = new Cost(0, 90), BuildTicks = Sec(22), Hp = 450, PierceArmor = 6, Size = 2, Sight = 5, IsDropOff = true, Techs = new[] { Tech.Tools1, Tech.Tools2, Tech.Tools3 } });
            Add(new Def { Kind = Kind.Field, Name = "Acker", Info = "Kohl und Rüben: unerschöpfliche, aber langsame Nahrungsquelle für einen Siedler.", Tags = Tag.Building, Cost = new Cost(0, 60), BuildTicks = Sec(12), Hp = 150, Size = 2, Sight = 2, Grows = Res.Food });
            Add(new Def { Kind = Kind.Barracks, Name = "Kaserne", Info = "Bildet Fußtruppen aus.", Tags = Tag.Building, Cost = new Cost(0, 150), BuildTicks = Sec(35), Hp = 1000, PierceArmor = 7, Size = 3, Trains = new[] { Kind.Spearman, Kind.Swordsman, Kind.Thresher, Kind.Hammerer, Kind.Axeman, Kind.Berserker }, Techs = new[] { Tech.Pikes, Tech.Drill, Tech.Levy, Tech.Champions } });
            Add(new Def { Kind = Kind.Range, Name = "Schießstand", Info = "Bildet Bogen- und Armbrustschützen aus.", Tags = Tag.Building, Cost = new Cost(0, 160), BuildTicks = Sec(35), Hp = 900, PierceArmor = 7, Size = 3, Trains = new[] { Kind.Archer, Kind.Crossbow, Kind.Harpooner, Kind.Stalker, Kind.Janissary }, Techs = new[] { Tech.Windlass, Tech.Arbalest } });
            Add(new Def { Kind = Kind.Stable, Name = "Reiterhof", Info = "Bildet Berittene aus.", Tags = Tag.Building, Cost = new Cost(0, 175), BuildTicks = Sec(38), Hp = 1000, Era = 2, PierceArmor = 7, Size = 3, Trains = new[] { Kind.Scout, Kind.Rider, Kind.Lancer, Kind.HorseArcher, Kind.Cataphract }, Techs = new[] { Tech.Horseshoes, Tech.Breeding, Tech.Barding, Tech.Paladins } });
            Add(new Def { Kind = Kind.Workshop, Name = "Werkhof", Info = "Baut Belagerungsgerät und Geschütze, bildet Mineure aus. Bessert eigenes Gerät aus, das danebensteht.", Tags = Tag.Building, Cost = new Cost(0, 200, 0, 80), BuildTicks = Sec(45), Hp = 1000, Era = 2, PierceArmor = 7, Size = 3, Trains = new[] { Kind.Ram, Kind.SiegeTower, Kind.Sapper, Kind.BoltThrower, Kind.Catapult, Kind.Cannon }, Techs = new[] { Tech.Ladders, Tech.Frames, Tech.Powder, Tech.SiegeCraft } });
            Add(new Def { Kind = Kind.Market, Name = "Handelsplatz", Info = "Tauscht Rohstoffe gegen Silber und umgekehrt. Schickt Handelskarren zu den Handelsplätzen deiner Verbündeten, notfalls zu einem zweiten eigenen.", Tags = Tag.Building, Cost = new Cost(0, 150), BuildTicks = Sec(32), Hp = 700, Era = 2, PierceArmor = 6, Size = 3, Trains = new[] { Kind.TradeCart }, Techs = new[] { Tech.Caravan } });
            Add(new Def { Kind = Kind.Smithy, Name = "Schmiede", Info = "Verbessert Waffen und Rüstungen.", Tags = Tag.Building, Cost = new Cost(0, 140), BuildTicks = Sec(32), Hp = 900, PierceArmor = 7, Size = 2, Techs = new[] { Tech.Blades1, Tech.Blades2, Tech.Blades3, Tech.Armor1, Tech.Armor2, Tech.Armor3, Tech.Arrows1, Tech.Arrows2, Tech.Arrows3, Tech.Masonry, Tech.Masonry2 } });
            Add(new Def { Kind = Kind.Tower, Name = "Wachturm", Crew = 5, Info = "Beschießt Feinde in Reichweite. Bis zu 5 Leute zu Fuß passen hinein: Schützen schießen von oben mit, alle anderen reichen Pfeile zu. Steht er in der Mauer, führt der Wehrgang hindurch.", Tags = Tag.Building, Cost = new Cost(0, 40, 110), BuildTicks = Sec(38), Hp = 800, Era = 2, Attack = 8, Pierce = true, Range = Tiles(75), Cooldown = 36, Armor = 2, PierceArmor = 9, Size = 1, Sight = 10 });
            Add(new Def { Kind = Kind.Wall, Name = "Mauer", Info = "Versperrt den Weg. Fußtruppen steigen über eine Mauertreppe oder durch einen Wachturm hinauf: Schützen auf der Mauer schießen weiter und sind besser gedeckt.", Deck = true, Line = true, Tags = Tag.Building, Cost = new Cost(0, 0, 6), BuildTicks = Sec(7), Hp = 900, Armor = 6, PierceArmor = 12, Size = 1, Sight = 2 });
            Add(new Def { Kind = Kind.Gate, Name = "Tor", Info = "Durchgang nur für dich und Verbündete. Oben begehbar wie die Mauer.", Deck = true, Tags = Tag.Building, Cost = new Cost(0, 10, 25), BuildTicks = Sec(16), Hp = 1000, Armor = 5, PierceArmor = 12, Size = 1, Sight = 3 });

            Add(new Def { Kind = Kind.Fortress, Name = "Feste", Crew = 12, Info = "Mächtigstes Bollwerk: verschießt Salven, bietet Wohnraum und bildet die Spezialtruppe deines Volkes aus. Fasst bis zu 12 Leute, auch Berittene; Schützen schießen von oben mit. Steht sie in der Mauer, führt der Wehrgang hindurch.", Tags = Tag.Building, Cost = new Cost(0, 250, 450), BuildTicks = Sec(110), Hp = 3400, Era = 3, Attack = 9, Pierce = true, Volley = 3, Range = Tiles(85), Cooldown = 44, Armor = 5, PierceArmor = 11, Housing = 15, Size = 4, Sight = 12, Trains = new[] { Kind.Thresher, Kind.Hammerer, Kind.HorseArcher, Kind.Harpooner, Kind.Cataphract, Kind.Stalker, Kind.Axeman, Kind.Berserker, Kind.Janissary }, Techs = new[] { Tech.Elite, Tech.Keeps } });

            // ---- Glaube und Ruhm ----
            Add(new Def { Kind = Kind.Abbey, Name = "Kloster", Info = "Bildet Heilkundige aus und verwahrt Reliquien: Jede bringt laufend Silber und hebt die Stimmung. Wer alle Reliquien der Karte lange genug hütet, gewinnt.", Tags = Tag.Building, Cost = new Cost(0, 175, 60), BuildTicks = Sec(40), Hp = 1100, Era = 2, Armor = 1, PierceArmor = 8, Size = 3, Sight = 7, Trains = new[] { Kind.Healer }, Techs = new[] { Tech.Herbs, Tech.Pilgrims, Tech.Fervor, Tech.Resolve } });
            Add(new Def { Kind = Kind.Wonder, Name = "Wunder", Info = "Das größte Bauwerk deines Volkes. Steht es sechs Minuten lang, hat deine Seite gewonnen. Alle erfahren davon und sehen, wo es steht.", Tags = Tag.Building, Cost = new Cost(0, 1000, 1000, 1000), BuildTicks = Sec(1500), Hp = 5000, Era = 4, Armor = 4, PierceArmor = 14, Size = 5, Sight = 10 });
            Add(new Def { Kind = Kind.TradeCart, Name = "Handelskarren", Info = "Pendelt zwischen deinem Handelsplatz und dem eines Verbündeten und bringt Silber heim, je weiter der Weg, desto mehr. Zwischen zwei eigenen Handelsplätzen halb so viel. Wehrlos.", Tags = Tag.Worker | Tag.Mounted, Cost = new Cost(0, 100, 0, 40), BuildTicks = Sec(26), Hp = 80, Era = 2, PierceArmor = 2, Speed = 70, Pop = 1, Sight = 6 });
            Add(new Def { Kind = Kind.Relic, Name = "Reliquie", Info = "Ein Schrein mit heiligen Gebeinen. Heilkundige tragen ihn ins Kloster, dort bringt er laufend Silber und hebt die Stimmung.", Hp = 1 });

            // ---- Versorgung ----
            Add(new Def { Kind = Kind.Wheat, Name = "Weizenfeld", Info = "Ein Siedler erntet hier Weizen für die Mühle. Zwei Felder lasten eine Mühle aus.", Tags = Tag.Building, Cost = new Cost(0, 50), BuildTicks = Sec(12), Hp = 150, Size = 2, Sight = 2, Grows = Res.Grain });
            Add(new Def { Kind = Kind.Hopyard, Name = "Hopfengarten", Info = "Ein Siedler zieht hier Hopfen für das Brauhaus.", Tags = Tag.Building, Cost = new Cost(0, 75), BuildTicks = Sec(14), Hp = 150, Era = 2, Size = 2, Sight = 2, Grows = Res.Hops });
            Add(new Def { Kind = Kind.Mill, Name = "Mühle", Info = "Ein Müller holt Weizen aus dem Lager, mahlt ihn und bringt Mehl zurück.", Tags = Tag.Building, Cost = new Cost(0, 120, 20), BuildTicks = Sec(28), Hp = 550, PierceArmor = 6, Size = 2, Sight = 4, In = Res.Grain, Out = Res.Flour, Craft = 13 });
            Add(new Def { Kind = Kind.Bakery, Name = "Bäckerei", Info = "Ein Bäcker macht aus Mehl Brot. Ein Brot gibt drei Rationen, also dreimal so viel wie eine Nahrung, und hebt die Stimmung.", Tags = Tag.Building, Cost = new Cost(0, 90, 40), BuildTicks = Sec(26), Hp = 650, PierceArmor = 6, Size = 2, Sight = 4, In = Res.Flour, Out = Res.Bread, Craft = 13 });
            Add(new Def { Kind = Kind.Brewery, Name = "Brauhaus", Info = "Ein Brauer macht aus Hopfen Bier. Ausgeschenkt wird es in der Schenke.", Tags = Tag.Building, Cost = new Cost(0, 130, 40), BuildTicks = Sec(30), Hp = 700, Era = 2, PierceArmor = 6, Size = 2, Sight = 4, In = Res.Hops, Out = Res.Beer, Craft = 13 });
            Add(new Def { Kind = Kind.Tavern, Name = "Schenke", Info = "Schenkt Bier aus dem Lager an 40 Leute aus und hebt damit die Stimmung. Braucht keinen Siedler.", Tags = Tag.Building, Cost = new Cost(0, 130, 20), BuildTicks = Sec(30), Hp = 700, Era = 2, PierceArmor = 6, Size = 3, Sight = 5, Guests = 40 });

            // ---- Am und im Wasser ----
            Add(new Def { Kind = Kind.Harbor, Name = "Hafen", Info = "Baut Schiffe, nimmt Fang und Rohstoffe an und bessert eigene Schiffe in der Nähe aus. Muss am Ufer eines größeren Gewässers stehen.", Tags = Tag.Building, Cost = new Cost(0, 150), BuildTicks = Sec(35), Hp = 1100, PierceArmor = 7, Size = 3, Sight = 8, IsDropOff = true, Trains = new[] { Kind.FishingBoat, Kind.Ferry, Kind.Cog, Kind.FireShip, Kind.ThunderCog, Kind.Longship, Kind.Dromon, Kind.Drekkar }, Techs = new[] { Tech.Nets, Tech.Hull, Tech.Rigging, Tech.Fleet } });
            Add(new Def { Kind = Kind.Weir, Name = "Fischreuse", Info = "Pfähle und Netze im Wasser: unerschöpfliche Nahrungsquelle für einen Fischerkahn, der sie auch setzt.", Tags = Tag.Building, Cost = new Cost(0, 80), BuildTicks = Sec(14), Hp = 120, Size = 2, Sight = 2, Grows = Res.Food });

            // ---- Burgbau ----
            Add(new Def { Kind = Kind.Palisade, Name = "Palisade", Info = "Zaun aus angespitzten Stämmen. Schnell und billig errichtet, hält aber keinem ernsten Angriff stand. Nicht begehbar.", Tags = Tag.Building, Cost = new Cost(0, 4), BuildTicks = Sec(4), Hp = 280, Armor = 2, PierceArmor = 10, Size = 1, Sight = 2, Line = true });
            Add(new Def { Kind = Kind.Stair, Name = "Mauertreppe", Info = "Aufgang für Fußtruppen auf Mauer, Tor und Bastion. Muss innen direkt an die Mauer gebaut werden. Wer sie erreicht, kann hinauf, auch der Feind.", Tags = Tag.Building, Cost = new Cost(0, 10, 15), BuildTicks = Sec(10), Hp = 600, Armor = 4, PierceArmor = 12, Size = 1, Sight = 2 });
            Add(new Def { Kind = Kind.Bastion, Name = "Bastion", Info = "Breiter Geschützturm für die Mauerlinie, oben begehbar. Schützen darauf treffen am weitesten.", Tags = Tag.Building, Cost = new Cost(0, 60, 170), BuildTicks = Sec(55), Hp = 1900, Era = 2, Attack = 7, Pierce = true, Range = Tiles(75), Cooldown = 34, Armor = 5, PierceArmor = 12, Size = 2, Sight = 10, Deck = true });
            Add(new Def { Kind = Kind.Cauldron, Name = "Pechkessel", Info = "Mauerstück mit Kessel: gießt siedendes Pech auf alle Feinde am Fuß der Mauer.", Tags = Tag.Building, Cost = new Cost(0, 25, 25, 15), BuildTicks = Sec(20), Hp = 1000, Era = 2, Attack = 40, Range = Tiles(14), Cooldown = Sec(9), Splash = Tiles(12), Armor = 6, PierceArmor = 12, Size = 1, Sight = 4, Deck = true });
            Add(new Def { Kind = Kind.Moat, Name = "Graben", Info = "Hält alle auf, auch Rammböcke und Reiter. Fußtruppen können ihn unter Beschuss zuschütten. Kostet nur Arbeit.", Tags = Tag.Building, BuildTicks = Sec(9), Hp = 220, Size = 1, Sight = 1, Work = true, Line = true });
            Add(new Def { Kind = Kind.Drawbridge, Name = "Zugbrücke", Info = "Übergang über den eigenen Graben, nur für dich und Verbündete. Wird auf ein fertiges Grabenstück gesetzt.", Tags = Tag.Building, Cost = new Cost(0, 40), BuildTicks = Sec(14), Hp = 500, Armor = 3, PierceArmor = 12, Size = 1, Sight = 3 });
            Add(new Def { Kind = Kind.Trap, Name = "Fallgrube", Info = "Für Gegner unsichtbar, nur Späher erkennen sie aus der Nähe. Der erste Feind darauf bricht ein und stürzt auf Pfähle, wer dicht dabei ist, ebenfalls. Danach ist sie verbraucht.", Tags = Tag.Building, Cost = new Cost(0, 25), BuildTicks = Sec(10), Hp = 60, Attack = 70, Size = 1, Sight = 1, Work = true });
            Add(new Def { Kind = Kind.Pitch, Name = "Pechfeld", Info = "Mit Pech getränkter Boden. Brennt auf Befehl, oder von selbst, wenn mindestens drei Feinde darauf vorrücken und Schützen, Türme oder Bastionen in der Nähe sind. Feuer trifft auch eigene Leute.", Tags = Tag.Building, Cost = new Cost(0, 10, 0, 3), BuildTicks = Sec(5), Hp = 60, Era = 2, Attack = 7, Size = 1, Sight = 1, Work = true, Line = true });
            Add(new Def { Kind = Kind.Brazier, Name = "Feuerkorb", Info = "Bogen- und Armbrustschützen, Bolzenwerfer, Türme und Bastionen im Umkreis von 4 Feldern verschießen Brandpfeile: stärker gegen Belagerungsgerät und Bauten aus Holz. Mit Rechtsklick auf ein Pechfeld schießen sie es in Brand.", Tags = Tag.Building, Cost = new Cost(0, 15, 5), BuildTicks = Sec(7), Hp = 140, Armor = 1, PierceArmor = 8, Era = 2, Size = 1, Sight = 4 });

            Add(new Def { Kind = Kind.Tunnel, Name = "Stolleneingang", Info = "Von hier graben Mineure unter die Mauer. Wird der Eingang zerstört, ist der Stollen verloren.", Tags = Tag.Building, BuildTicks = 1, Hp = 160, PierceArmor = 6, Size = 1, Sight = 3, Crew = 5 });

            foreach (var k in new[] { Kind.Archer, Kind.Crossbow, Kind.HorseArcher, Kind.BoltThrower, Kind.Hall, Kind.Tower, Kind.Bastion, Kind.Fortress }) map[k].Arrows = true;
            foreach (var k in new[] { Kind.Hut, Kind.Depot, Kind.Barracks, Kind.Range, Kind.Stable, Kind.Workshop, Kind.Market, Kind.Palisade, Kind.Drawbridge, Kind.Tunnel, Kind.Mill, Kind.Brewery, Kind.Tavern, Kind.Harbor, Kind.Weir }) map[k].Wooden = true;
            foreach (var d in map.Values) if (d.IsShip) d.Wooden = true;
            foreach (var k in new[] { Kind.Tower, Kind.Bastion, Kind.Fortress }) { map[k].BonusVs |= Tag.Ship; map[k].Bonus = 3; }

            // ---- Tiere ----
            Add(new Def { Kind = Kind.Sheep, Name = "Schaf", Info = "Zahm. Siedler holen sich hier schnell Nahrung.", Hp = 8, Food = 100, Speed = 40 });
            Add(new Def { Kind = Kind.Deer, Name = "Rotwild", Info = "Flieht, sobald jemand zu nahe kommt. Siedler jagen es mit Wurfspießen.", Hp = 24, Food = 140, Speed = 96 });
            Add(new Def { Kind = Kind.Boar, Name = "Wildschwein", Info = "Viel Nahrung, aber es wehrt sich. Zu dritt oder zu viert jagen!", Hp = 88, Food = 320, Attack = 7, Range = Tiles(6), Cooldown = 34, Speed = 66 });

            // ---- Umgebung ----
            Add(new Def { Kind = Kind.Tree, Name = "Baum", Info = "Holz", Hp = 100 });
            Add(new Def { Kind = Kind.Berries, Name = "Beerenstrauch", Info = "Nahrung", Hp = 150 });
            Add(new Def { Kind = Kind.StoneRock, Name = "Steinbruch", Info = "Stein", Hp = 350 });
            Add(new Def { Kind = Kind.SilverRock, Name = "Silberader", Info = "Silber", Hp = 450 });
            Add(new Def { Kind = Kind.Shoal, Name = "Fischschwarm", Info = "Nahrung, nur für Fischerkähne", Hp = 350 });
            Add(new Def { Kind = Kind.ShoreFish, Name = "Uferfische", Info = "Nahrung, auch für Siedler am Ufer", Hp = 200 });
            Add(new Def { Kind = Kind.Marker, Name = "Markstein", Info = "Nur eigene Krieger in der Nähe: der Stein wird eingenommen. Bringt Silber und Siegpunkte.", Hp = 1, Sight = 5 });

            // ---- Forschung ----
            Add(new TechDef { Tech = Tech.Era2, Name = "Epoche: Mark", Info = "Schaltet Schildkämpfer, Armbrust, Spezialtruppe, Reiterhof, Werkhof, Handelsplatz, Wachturm, Kriegsschiffe und weitere Markthallen frei.", Cost = new Cost(400, 0, 0, 100), Ticks = Sec(60) });
            Add(new TechDef { Tech = Tech.Era3, Requires = Tech.Era2, Era = 2, Name = "Epoche: Reich", Info = "Schaltet Panzerreiter, Steinwerfer, Schießpulver, die Feste und Meisterstufen frei.", Cost = new Cost(700, 0, 0, 400), Ticks = Sec(80) });
            Add(new TechDef { Tech = Tech.Blades1, Name = "Geschärfte Klingen", Info = "Nahkampfangriff +2", Cost = new Cost(120, 0, 0, 40), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Blades2, Requires = Tech.Blades1, Era = 3, Name = "Gefalteter Stahl", Info = "Nahkampfangriff +3", Cost = new Cost(260, 0, 0, 180), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Armor1, Name = "Lederwams", Info = "Rüstung +1/+1 für alle Krieger", Cost = new Cost(130, 0, 0, 40), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Armor2, Requires = Tech.Armor1, Era = 3, Name = "Schuppenpanzer", Info = "Rüstung +2/+2 für alle Krieger", Cost = new Cost(280, 0, 0, 170), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Arrows1, Name = "Befiederte Pfeile", Info = "Schützen, Türme und Hallen: Angriff +1, Reichweite +0,5", Cost = new Cost(80, 60, 0, 40), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Arrows2, Requires = Tech.Arrows1, Era = 3, Name = "Stahlspitzen", Info = "Schützen, Türme und Hallen: Angriff +2, Reichweite +0,5", Cost = new Cost(180, 120, 0, 170), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Tools1, Name = "Bessere Werkzeuge", Info = "Sammeln +15 %", Cost = new Cost(100, 80), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Tools2, Requires = Tech.Tools1, Era = 2, Name = "Tragegestelle", Info = "Sammeln +15 %, Siedler tragen 5 mehr", Cost = new Cost(180, 160), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Herbs, Era = 2, Name = "Kräuterkunde", Info = "Alle Leute erholen sich außerhalb von Kämpfen von selbst.", Cost = new Cost(160, 0, 0, 90), Ticks = Sec(40) });
            Add(new TechDef { Tech = Tech.Pikes, Era = 2, Name = "Langspieße", Info = "Speerträger: Leben +15, Angriff +2, Schaden gegen Berittene +8", Cost = new Cost(150, 100, 0, 40), Ticks = Sec(40) });
            Add(new TechDef { Tech = Tech.Drill, Era = 2, Name = "Waffendrill", Info = "Kaserne, Schießstand, Reiterhof, Werkhof und Feste bilden 25 % schneller aus.", Cost = new Cost(250, 0, 0, 120), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Windlass, Era = 2, Name = "Spannwinden", Info = "Schützen schießen 15 % schneller.", Cost = new Cost(0, 180, 0, 110), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Horseshoes, Era = 2, Name = "Hufbeschlag", Info = "Berittene +10 % Tempo", Cost = new Cost(150, 0, 0, 70), Ticks = Sec(40) });
            Add(new TechDef { Tech = Tech.Breeding, Requires = Tech.Horseshoes, Era = 3, Name = "Zuchtauslese", Info = "Berittene +25 Leben", Cost = new Cost(260, 0, 0, 130), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Frames, Era = 2, Name = "Verstärkte Rahmen", Info = "Belagerungsgerät +30 % Leben", Cost = new Cost(0, 220, 0, 100), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Powder, Era = 3, Name = "Schießpulver", Info = "Schaltet Donnerrohr und Donnerkogge frei.", Cost = new Cost(0, 200, 0, 300), Ticks = Sec(60) });
            Add(new TechDef { Tech = Tech.Ladders, Era = 2, Name = "Sturmleitern", Info = "Fußtruppen (Speerträger, Schildkämpfer, Spezialfußvolk) ersteigen feindliche Mauern ohne Treppe.", Cost = new Cost(60, 180, 0, 60), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Nets, Name = "Schleppnetze", Info = "Fischerkähne fangen 30 % mehr und laden 10 mehr.", Cost = new Cost(60, 120), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Hull, Era = 2, Name = "Geteerter Rumpf", Info = "Schiffe: Leben +25 %, Rüstung +1/+1", Cost = new Cost(0, 180, 0, 90), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Rigging, Era = 2, Name = "Neue Takelage", Info = "Schiffe fahren 12 % schneller und wenden besser.", Cost = new Cost(0, 150, 0, 80), Ticks = Sec(40) });
            Add(new TechDef { Tech = Tech.Era4, Requires = Tech.Era3, Era = 3, Name = "Epoche: Großreich", Info = "Schaltet die dritten Stufen der Schmiede, die Meisterstufen aller Truppen, den Ausbau der Festungen und das Wunder frei.", Cost = new Cost(1000, 0, 0, 700), Ticks = Sec(110) });
            Add(new TechDef { Tech = Tech.Blades3, Requires = Tech.Blades2, Era = 4, Name = "Damaszener Stahl", Info = "Nahkampfangriff +4", Cost = new Cost(420, 0, 0, 300), Ticks = Sec(65) });
            Add(new TechDef { Tech = Tech.Armor3, Requires = Tech.Armor2, Era = 4, Name = "Plattenrüstung", Info = "Rüstung +2/+2 für alle Krieger", Cost = new Cost(440, 0, 0, 300), Ticks = Sec(65) });
            Add(new TechDef { Tech = Tech.Arrows3, Requires = Tech.Arrows2, Era = 4, Name = "Panzerbrecher", Info = "Schützen, Türme und Hallen: Angriff +2, Reichweite +0,5", Cost = new Cost(280, 200, 0, 280), Ticks = Sec(65) });
            Add(new TechDef { Tech = Tech.Tools3, Requires = Tech.Tools2, Era = 3, Name = "Schubkarren", Info = "Sammeln +15 %, Siedler tragen weitere 5 mehr", Cost = new Cost(280, 260), Ticks = Sec(55) });
            Add(new TechDef { Tech = Tech.Masonry2, Requires = Tech.Masonry, Era = 4, Name = "Dombauhütte", Info = "Gebäude: weitere +30 % Leben, Rüstung +1/+1", Cost = new Cost(0, 250, 250), Ticks = Sec(60) });
            Add(new TechDef { Tech = Tech.Barding, Requires = Tech.Horseshoes, Era = 3, Name = "Rossharnisch", Info = "Berittene: Rüstung +1/+2", Cost = new Cost(220, 0, 0, 160), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Levy, Requires = Tech.Drill, Era = 4, Name = "Werbeoffiziere", Info = "Kaserne, Schießstand, Reiterhof, Werkhof und Feste bilden 60 statt 25 % schneller aus.", Cost = new Cost(400, 0, 0, 250), Ticks = Sec(60) });
            Add(new TechDef { Tech = Tech.Champions, Era = 4, Name = "Fechtmeister", Info = "Speerträger und Schildkämpfer: Leben +20, Angriff +2", Cost = new Cost(400, 0, 0, 250), Ticks = Sec(65) });
            Add(new TechDef { Tech = Tech.Arbalest, Requires = Tech.Windlass, Era = 4, Name = "Stahlbögen", Info = "Bogen- und Armbrustschützen: Leben +12, Angriff +2", Cost = new Cost(300, 200, 0, 250), Ticks = Sec(65) });
            Add(new TechDef { Tech = Tech.Paladins, Requires = Tech.Breeding, Era = 4, Name = "Ritterschlag", Info = "Lanzen- und Panzerreiter: Leben +35, Angriff +3", Cost = new Cost(500, 0, 0, 350), Ticks = Sec(70) });
            Add(new TechDef { Tech = Tech.Elite, Era = 4, Name = "Leibgarde", Info = "Spezialtruppe deines Volkes: Leben +30 %, Angriff +3", Cost = new Cost(500, 0, 0, 400), Ticks = Sec(70) });
            Add(new TechDef { Tech = Tech.SiegeCraft, Requires = Tech.Frames, Era = 4, Name = "Büchsenmeister", Info = "Belagerungsgerät: Angriff +25 %, Geschütze reichen 1 Feld weiter", Cost = new Cost(0, 400, 0, 300), Ticks = Sec(65) });
            Add(new TechDef { Tech = Tech.Fleet, Requires = Tech.Hull, Era = 4, Name = "Kriegsflotte", Info = "Kriegsschiffe: Leben +20 %, Angriff +2", Cost = new Cost(0, 400, 0, 250), Ticks = Sec(65) });
            Add(new TechDef { Tech = Tech.Keeps, Era = 4, Name = "Wehrtürme", Info = "Türme, Bastionen, Festen und Hallen: Angriff +3, Reichweite +1", Cost = new Cost(0, 300, 300), Ticks = Sec(60) });
            Add(new TechDef { Tech = Tech.Caravan, Era = 2, Name = "Karawanen", Info = "Handelskarren fahren 40 % schneller, und von Hilfslieferungen an Verbündete geht nur halb so viel verloren.", Cost = new Cost(150, 0, 0, 150), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Fervor, Era = 3, Name = "Inbrunst", Info = "Heilkundige bekehren schneller und aus anderthalb Feldern größerer Entfernung.", Cost = new Cost(180, 0, 0, 200), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Resolve, Era = 3, Name = "Standhaftigkeit", Info = "Deine Leute lassen sich viel schwerer bekehren.", Cost = new Cost(220, 0, 0, 100), Ticks = Sec(40) });
            Add(new TechDef { Tech = Tech.Pilgrims, Era = 3, Name = "Pilgerwege", Info = "Reliquien bringen anderthalbmal so viel Silber.", Cost = new Cost(200, 0, 0, 120), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Masonry, Era = 2, Name = "Behauener Stein", Info = "Gebäude +25 % Leben", Cost = new Cost(0, 150, 100), Ticks = Sec(45) });
        }
    }
}
