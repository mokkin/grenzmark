using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    public enum Res : byte { Food, Wood, Stone, Silver, None = 255 }

    /// <summary>Alle Entitätstypen. Die Zahlenwerte sind Teil des Netzwerkprotokolls und der Spielstände.</summary>
    public enum Kind : byte
    {
        None = 0,
        // Einheiten
        Settler = 1, Scout, Spearman, Swordsman, Archer, Rider, Catapult,
        Healer, Ram, Thresher, Hammerer, HorseArcher, Harpooner, SunRider, Stalker,
        // Gebäude
        Hall = 20, Hut, Depot, Field, Barracks, Range, Stable, Workshop, Smithy, Tower, Wall, Gate, Market,
        // Umgebung
        Tree = 50, Berries, StoneRock, SilverRock, Marker
    }

    public enum Faction : byte { Talweber, Eisenklamm, Steppenwacht, Nebelkueste, Sonnenhof, Waldsassen }

    [Flags]
    public enum Tag { None = 0, Infantry = 1, Mounted = 2, Ranged = 4, Siege = 8, Building = 16, Worker = 32, Healer = 64 }

    public enum Tech : byte
    {
        None = 0, Era2, Era3, Blades1, Blades2, Armor1, Armor2, Arrows1, Arrows2, Tools1, Tools2, Masonry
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
        public int Range;          // Festkomma, 1024 = ein Feld
        public int MinRange;
        public int Cooldown;       // Ticks
        public int Speed;          // Festkomma pro Tick
        public int Sight = 6;      // Felder
        public int Splash;         // Festkomma-Radius
        public Tag BonusVs; public int Bonus;
        public int Pop;            // Bevölkerungsverbrauch
        public int Housing;        // bereitgestellter Wohnraum
        public int Size = 1;       // Kantenlänge bei Gebäuden
        public Kind[] Trains = Array.Empty<Kind>();
        public Tech[] Techs = Array.Empty<Tech>();
        public bool IsBuilding => (Tags & Tag.Building) != 0;
        public bool IsUnit => (byte)Kind > 0 && (byte)Kind < 20;
        public bool IsDropOff;
        public int Only = -1;      // nur für dieses Volk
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

        static readonly Dictionary<Kind, Def> map = new Dictionary<Kind, Def>();
        static readonly Dictionary<Tech, TechDef> techs = new Dictionary<Tech, TechDef>();
        public static IEnumerable<Def> All => map.Values;
        public static Def Get(Kind k) => map[k];
        public static bool Exists(Kind k) => map.ContainsKey(k);
        public static TechDef Get(Tech t) => techs[t];
        public static bool Exists(Tech t) => techs.ContainsKey(t);

        public static readonly Kind[] Buildable =
        {
            Kind.Hut, Kind.Depot, Kind.Field, Kind.Barracks, Kind.Range, Kind.Stable,
            Kind.Smithy, Kind.Workshop, Kind.Market, Kind.Tower, Kind.Wall, Kind.Gate, Kind.Hall
        };

        public static readonly string[] FactionNames = { "Talweber", "Eisenklamm", "Steppenwacht", "Nebelküste", "Sonnenhof", "Waldsassen" };
        public static readonly string[] FactionInfo =
        {
            "Nahrung und Holz +15 %. Spezialtruppe: Dreschflegler.",
            "Stein und Silber +20 %, Fußtruppen +10 % Leben. Spezialtruppe: Hammerträger.",
            "Berittene 10 % schneller und günstiger. Spezialtruppe: Bogenreiter.",
            "Bogenschützen +1 Reichweite, Türme −25 %. Spezialtruppe: Harpunier.",
            "Heilung doppelt so schnell, besserer Tauschkurs. Spezialtruppe: Sonnenreiter.",
            "Gebäude kosten 15 % weniger Holz. Spezialtruppe: Dickichtjäger."
        };
        public static readonly string[] EraNames = { "", "Siedlung", "Mark", "Reich" };
        public static readonly string[] ResNames = { "Nahrung", "Holz", "Stein", "Silber" };

        static void Add(Def d) => map[d.Kind] = d;
        static void Add(TechDef d) => techs[d.Tech] = d;
        static int Sec(int s) => s * TicksPerSecond;
        static int Tiles(int tenths) => tenths * One / 10;

        static Defs()
        {
            // ---- Einheiten ----
            Add(new Def { Kind = Kind.Settler, Name = "Siedler", Info = "Sammelt Rohstoffe und errichtet Gebäude.", Tags = Tag.Worker, Cost = new Cost(50, 0), BuildTicks = Sec(16), Hp = 40, Attack = 3, Range = Tiles(6), Cooldown = 30, Speed = 56, Pop = 1, Sight = 6 });
            Add(new Def { Kind = Kind.Scout, Name = "Späher", Info = "Schnell, große Sichtweite, kaum Kampfkraft.", Tags = Tag.Mounted, Cost = new Cost(70, 0), BuildTicks = Sec(18), Hp = 55, Attack = 3, PierceArmor = 2, Range = Tiles(7), Cooldown = 36, Speed = 112, Pop = 1, Sight = 10 });
            Add(new Def { Kind = Kind.Spearman, Name = "Speerträger", Info = "Günstig, stark gegen Berittene.", Tags = Tag.Infantry, Cost = new Cost(40, 25), BuildTicks = Sec(15), Hp = 55, Attack = 5, Range = Tiles(9), Cooldown = 36, Speed = 62, Pop = 1, BonusVs = Tag.Mounted, Bonus = 12 });
            Add(new Def { Kind = Kind.Swordsman, Name = "Schildkämpfer", Info = "Robuste Fußtruppe, gut gegen Speerträger und Gebäude.", Tags = Tag.Infantry, Cost = new Cost(55, 0, 0, 25), BuildTicks = Sec(18), Hp = 80, Era = 2, Attack = 9, Armor = 2, PierceArmor = 1, Range = Tiles(6), Cooldown = 36, Speed = 58, Pop = 1, BonusVs = Tag.Building, Bonus = 4 });
            Add(new Def { Kind = Kind.Archer, Name = "Bogenschütze", Info = "Fernkämpfer, stark gegen langsame Fußtruppen.", Tags = Tag.Ranged, Cost = new Cost(0, 35, 0, 30), BuildTicks = Sec(18), Hp = 38, Attack = 5, Pierce = true, Range = Tiles(50), Cooldown = 38, Speed = 60, Pop = 1, Sight = 8, BonusVs = Tag.Infantry, Bonus = 1 });
            Add(new Def { Kind = Kind.Rider, Name = "Lanzenreiter", Info = "Schnelle Sturmtruppe gegen Schützen und Belagerungsgerät.", Tags = Tag.Mounted, Cost = new Cost(70, 0, 0, 55), BuildTicks = Sec(24), Hp = 110, Era = 2, Attack = 10, Armor = 1, PierceArmor = 3, Range = Tiles(8), Cooldown = 38, Speed = 98, Pop = 2, Sight = 8, BonusVs = Tag.Ranged | Tag.Siege, Bonus = 4 });
            Add(new Def { Kind = Kind.Catapult, Name = "Steinwerfer", Info = "Flächenschaden, zerlegt Gebäude. Braucht Begleitschutz.", Tags = Tag.Siege, Cost = new Cost(0, 150, 0, 110), BuildTicks = Sec(36), Hp = 90, Era = 3, Attack = 38, PierceArmor = 6, Range = Tiles(85), MinRange = Tiles(20), Cooldown = 100, Speed = 40, Splash = Tiles(12), Pop = 3, Sight = 9, BonusVs = Tag.Building, Bonus = 70 });

            Add(new Def { Kind = Kind.Healer, Name = "Heilkundige", Info = "Versorgt verletzte Verbündete in der Nähe, kämpft nicht.", Tags = Tag.Healer, Cost = new Cost(40, 0, 0, 60), BuildTicks = Sec(24), Hp = 35, Era = 2, Range = Tiles(30), Cooldown = 10, Speed = 58, Pop = 1, Sight = 8 });
            Add(new Def { Kind = Kind.Ram, Name = "Rammbock", Info = "Kaum von Pfeilen zu stoppen, reißt Tore und Mauern ein. Wehrlos gegen Nahkämpfer.", Tags = Tag.Siege, Cost = new Cost(0, 140, 0, 50), BuildTicks = Sec(30), Hp = 190, Era = 2, Attack = 3, PierceArmor = 60, Range = Tiles(8), Cooldown = 70, Speed = 36, Pop = 3, BonusVs = Tag.Building, Bonus = 75 });
            // Je Volk eine Spezialtruppe
            Add(new Def { Kind = Kind.Thresher, Only = (int)Faction.Talweber, Name = "Dreschflegler", Info = "Bauernaufgebot mit weit ausholendem Flegel: trifft mehrere Gegner zugleich.", Tags = Tag.Infantry, Cost = new Cost(60, 30), BuildTicks = Sec(16), Hp = 65, Era = 2, Attack = 6, Range = Tiles(9), Cooldown = 40, Speed = 62, Splash = Tiles(9), Pop = 1 });
            Add(new Def { Kind = Kind.Hammerer, Only = (int)Faction.Eisenklamm, Name = "Hammerträger", Info = "Gepanzerter Bergmann, zertrümmert Rüstungen und Gebäude. Langsam.", Tags = Tag.Infantry, Cost = new Cost(75, 0, 0, 50), BuildTicks = Sec(24), Hp = 115, Era = 2, Attack = 14, Armor = 4, PierceArmor = 2, Range = Tiles(7), Cooldown = 52, Speed = 46, Pop = 1, BonusVs = Tag.Building, Bonus = 14 });
            Add(new Def { Kind = Kind.HorseArcher, Only = (int)Faction.Steppenwacht, Name = "Bogenreiter", Info = "Schießt vom Sattel und ist schneller als jede Fußtruppe.", Tags = Tag.Mounted | Tag.Ranged, Cost = new Cost(50, 40, 0, 50), BuildTicks = Sec(26), Hp = 65, Era = 2, Attack = 6, Pierce = true, PierceArmor = 1, Range = Tiles(38), Cooldown = 42, Speed = 92, Pop = 2, Sight = 8 });
            Add(new Def { Kind = Kind.Harpooner, Only = (int)Faction.Nebelkueste, Name = "Harpunier", Info = "Schwere Wurfspieße auf kurze Entfernung, gefürchtet bei Reitern.", Tags = Tag.Ranged, Cost = new Cost(45, 45), BuildTicks = Sec(18), Hp = 60, Era = 2, Attack = 9, Pierce = true, Armor = 1, PierceArmor = 1, Range = Tiles(28), Cooldown = 50, Speed = 60, Pop = 1, BonusVs = Tag.Mounted, Bonus = 8 });
            Add(new Def { Kind = Kind.SunRider, Only = (int)Faction.Sonnenhof, Name = "Sonnenreiter", Info = "Schwer gerüstete Leibgarde. Teuer und kaum aufzuhalten.", Tags = Tag.Mounted, Cost = new Cost(90, 0, 0, 90), BuildTicks = Sec(32), Hp = 160, Era = 2, Attack = 12, Armor = 3, PierceArmor = 4, Range = Tiles(8), Cooldown = 42, Speed = 84, Pop = 3, Sight = 7 });
            Add(new Def { Kind = Kind.Stalker, Only = (int)Faction.Waldsassen, Name = "Dickichtjäger", Info = "Flinker Plänkler, jagt gegnerische Schützen und Belagerungsgerät.", Tags = Tag.Ranged, Cost = new Cost(35, 50), BuildTicks = Sec(16), Hp = 42, Era = 2, Attack = 4, Pierce = true, PierceArmor = 4, Range = Tiles(45), Cooldown = 34, Speed = 74, Pop = 1, Sight = 10, BonusVs = Tag.Ranged | Tag.Siege, Bonus = 5 });

            // ---- Gebäude ----
            Add(new Def { Kind = Kind.Hall, Name = "Markhalle", Info = "Zentrum der Siedlung: bildet Siedler aus, nimmt Rohstoffe an, erforscht Epochen.", Tags = Tag.Building, Cost = new Cost(0, 350, 200), BuildTicks = Sec(90), Hp = 1800, Era = 2, Attack = 6, Pierce = true, Range = Tiles(65), Cooldown = 40, PierceArmor = 8, Armor = 2, Housing = 10, Size = 4, Sight = 9, IsDropOff = true, Trains = new[] { Kind.Settler, Kind.Scout, Kind.Healer }, Techs = new[] { Tech.Era2, Tech.Era3 } });
            Add(new Def { Kind = Kind.Hut, Name = "Hütte", Info = "Wohnraum für 8 Einheiten.", Tags = Tag.Building, Cost = new Cost(0, 40), BuildTicks = Sec(18), Hp = 350, PierceArmor = 6, Housing = 8, Size = 2, Sight = 4 });
            Add(new Def { Kind = Kind.Depot, Name = "Lagerhaus", Info = "Abgabestelle für alle Rohstoffe, erforscht Werkzeuge.", Tags = Tag.Building, Cost = new Cost(0, 90), BuildTicks = Sec(22), Hp = 450, PierceArmor = 6, Size = 2, Sight = 5, IsDropOff = true, Techs = new[] { Tech.Tools1, Tech.Tools2 } });
            Add(new Def { Kind = Kind.Field, Name = "Acker", Info = "Unerschöpfliche, aber langsame Nahrungsquelle für einen Siedler.", Tags = Tag.Building, Cost = new Cost(0, 60), BuildTicks = Sec(12), Hp = 150, Size = 2, Sight = 2 });
            Add(new Def { Kind = Kind.Barracks, Name = "Kaserne", Info = "Bildet Fußtruppen aus.", Tags = Tag.Building, Cost = new Cost(0, 150), BuildTicks = Sec(35), Hp = 1000, PierceArmor = 7, Size = 3, Trains = new[] { Kind.Spearman, Kind.Swordsman, Kind.Thresher, Kind.Hammerer } });
            Add(new Def { Kind = Kind.Range, Name = "Schießstand", Info = "Bildet Bogenschützen aus.", Tags = Tag.Building, Cost = new Cost(0, 160), BuildTicks = Sec(35), Hp = 900, PierceArmor = 7, Size = 3, Trains = new[] { Kind.Archer, Kind.Harpooner, Kind.Stalker } });
            Add(new Def { Kind = Kind.Stable, Name = "Reiterhof", Info = "Bildet Berittene aus.", Tags = Tag.Building, Cost = new Cost(0, 175), BuildTicks = Sec(38), Hp = 1000, Era = 2, PierceArmor = 7, Size = 3, Trains = new[] { Kind.Scout, Kind.Rider, Kind.HorseArcher, Kind.SunRider } });
            Add(new Def { Kind = Kind.Workshop, Name = "Werkhof", Info = "Baut Belagerungsgerät.", Tags = Tag.Building, Cost = new Cost(0, 200, 0, 80), BuildTicks = Sec(45), Hp = 1000, Era = 2, PierceArmor = 7, Size = 3, Trains = new[] { Kind.Ram, Kind.Catapult } });
            Add(new Def { Kind = Kind.Market, Name = "Handelsplatz", Info = "Tauscht Rohstoffe gegen Silber und umgekehrt.", Tags = Tag.Building, Cost = new Cost(0, 150), BuildTicks = Sec(32), Hp = 700, Era = 2, PierceArmor = 6, Size = 3 });
            Add(new Def { Kind = Kind.Smithy, Name = "Schmiede", Info = "Verbessert Waffen und Rüstungen.", Tags = Tag.Building, Cost = new Cost(0, 140), BuildTicks = Sec(32), Hp = 900, PierceArmor = 7, Size = 2, Techs = new[] { Tech.Blades1, Tech.Blades2, Tech.Armor1, Tech.Armor2, Tech.Arrows1, Tech.Arrows2, Tech.Masonry } });
            Add(new Def { Kind = Kind.Tower, Name = "Wachturm", Info = "Beschießt Feinde in Reichweite.", Tags = Tag.Building, Cost = new Cost(0, 40, 110), BuildTicks = Sec(38), Hp = 800, Era = 2, Attack = 8, Pierce = true, Range = Tiles(75), Cooldown = 36, Armor = 2, PierceArmor = 9, Size = 1, Sight = 10 });
            Add(new Def { Kind = Kind.Wall, Name = "Mauer", Info = "Versperrt den Weg.", Tags = Tag.Building, Cost = new Cost(0, 0, 6), BuildTicks = Sec(7), Hp = 900, Armor = 6, PierceArmor = 12, Size = 1, Sight = 2 });
            Add(new Def { Kind = Kind.Gate, Name = "Tor", Info = "Durchgang nur für dich und Verbündete.", Tags = Tag.Building, Cost = new Cost(0, 10, 25), BuildTicks = Sec(16), Hp = 1000, Armor = 5, PierceArmor = 12, Size = 1, Sight = 3 });

            // ---- Umgebung ----
            Add(new Def { Kind = Kind.Tree, Name = "Baum", Info = "Holz", Hp = 100 });
            Add(new Def { Kind = Kind.Berries, Name = "Beerenstrauch", Info = "Nahrung", Hp = 150 });
            Add(new Def { Kind = Kind.StoneRock, Name = "Steinbruch", Info = "Stein", Hp = 350 });
            Add(new Def { Kind = Kind.SilverRock, Name = "Silberader", Info = "Silber", Hp = 450 });
            Add(new Def { Kind = Kind.Marker, Name = "Markstein", Info = "Nur eigene Krieger in der Nähe: der Stein wird eingenommen. Bringt Silber und Siegpunkte.", Hp = 1, Sight = 5 });

            // ---- Forschung ----
            Add(new TechDef { Tech = Tech.Era2, Name = "Epoche: Mark", Info = "Schaltet Schildkämpfer, Spezialtruppe, Reiterhof, Werkhof, Handelsplatz, Wachturm und weitere Markhallen frei.", Cost = new Cost(400, 0, 0, 100), Ticks = Sec(60) });
            Add(new TechDef { Tech = Tech.Era3, Requires = Tech.Era2, Era = 2, Name = "Epoche: Reich", Info = "Schaltet Steinwerfer und Meisterstufen frei.", Cost = new Cost(700, 0, 0, 400), Ticks = Sec(80) });
            Add(new TechDef { Tech = Tech.Blades1, Name = "Geschärfte Klingen", Info = "Nahkampfangriff +2", Cost = new Cost(120, 0, 0, 40), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Blades2, Requires = Tech.Blades1, Era = 3, Name = "Gefalteter Stahl", Info = "Nahkampfangriff +3", Cost = new Cost(260, 0, 0, 180), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Armor1, Name = "Lederwams", Info = "Rüstung +1/+1 für alle Krieger", Cost = new Cost(130, 0, 0, 40), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Armor2, Requires = Tech.Armor1, Era = 3, Name = "Schuppenpanzer", Info = "Rüstung +2/+2 für alle Krieger", Cost = new Cost(280, 0, 0, 170), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Arrows1, Name = "Befiederte Pfeile", Info = "Schützen, Türme und Hallen: Angriff +1, Reichweite +0,5", Cost = new Cost(80, 60, 0, 40), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Arrows2, Requires = Tech.Arrows1, Era = 3, Name = "Stahlspitzen", Info = "Schützen, Türme und Hallen: Angriff +2, Reichweite +0,5", Cost = new Cost(180, 120, 0, 170), Ticks = Sec(50) });
            Add(new TechDef { Tech = Tech.Tools1, Name = "Bessere Werkzeuge", Info = "Sammeln +15 %", Cost = new Cost(100, 80), Ticks = Sec(35) });
            Add(new TechDef { Tech = Tech.Tools2, Requires = Tech.Tools1, Era = 2, Name = "Tragegestelle", Info = "Sammeln +15 %, Siedler tragen 5 mehr", Cost = new Cost(180, 160), Ticks = Sec(45) });
            Add(new TechDef { Tech = Tech.Masonry, Era = 2, Name = "Behauener Stein", Info = "Gebäude +25 % Leben", Cost = new Cost(0, 150, 100), Ticks = Sec(45) });
        }
    }
}
