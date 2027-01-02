using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Deterministische Spielwelt. Keine Gleitkommazahlen, keine Unity-Abhängigkeit:
    /// gleiche Startdaten + gleiche Befehle ergeben auf jedem Rechner denselben Zustand.
    /// </summary>
    public sealed partial class World
    {
        const int One = Defs.One;
        public readonly GameSetup Setup;
        /// <summary>Stand der Regeln, nach denen gerade gespielt wird, siehe GameSetup.Rules. Setzt man eine ältere Partie fort, steigt er auf den heutigen, siehe <see cref="Renew"/>.</summary>
        public int Rules { get; private set; }
        public readonly int Size;
        public readonly Ground[] Ground;
        public readonly byte[] Block, Deck;
        public readonly int[] Occ;
        public readonly Player[] Players = new Player[GameSetup.MaxPlayers];
        public readonly List<Entity> Units = new List<Entity>(), Buildings = new List<Entity>(), Nodes = new List<Entity>(), Markers = new List<Entity>();
        public readonly List<Projectile> Projectiles = new List<Projectile>();
        public readonly int[] TeamPoints = new int[GameSetup.MaxPlayers];
        public readonly List<SimEvent> Events = new List<SimEvent>();
        public int Tick;
        public int WinnerTeam = -1;
        public bool Over => WinnerTeam >= 0;
        public readonly Pathfinder Paths;

        readonly Dictionary<int, Entity> byId = new Dictionary<int, Entity>();
        readonly Rng rng;
        readonly Ai[] ais = new Ai[GameSetup.MaxPlayers];
        readonly List<Entity>[] cells;
        readonly int cellN;
        int nextId = 1;

        public World(GameSetup setup)
        {
            Setup = setup; setup.Unite(); Rules = setup.Rules;
            Size = setup.Raid ? MapGen.CastleSize(setup.ActiveCount) : (setup.ActiveCount <= 2 ? 72 : setup.ActiveCount <= 4 ? 92 : 120) + (setup.Map == MapType.Freiland ? 16 : setup.Maritime ? 28 : 0);
            Ground = new Ground[Size * Size]; Block = new byte[Size * Size]; Deck = new byte[Size * Size]; Ramp = new byte[Size * Size]; queue = new byte[Size * Size]; free = new int[Size * Size]; Occ = new int[Size * Size];
            Paths = new Pathfinder(Size, Block, Deck, Ramp, queue); Sea = new byte[Size * Size]; Seaways = new Pathfinder(Size, Sea, new byte[Size * Size], new byte[Size * Size], new byte[Size * Size]);
            cellN = Size / 4 + 1;
            cells = new List<Entity>[cellN * cellN];
            for (int i = 0; i < cells.Length; i++) cells[i] = new List<Entity>();
            rng = new Rng(setup.Seed);
            for (int i = 0; i < Players.Length; i++)
            {
                var s = setup.Slots[i];
                Players[i] = new Player
                {
                    Id = i, Name = s.Name, Faction = s.Faction, Team = s.Team, Active = s.Type >= SlotType.Human,
                    IsAi = s.Type == SlotType.Ai, AiLevel = s.AiLevel, Defeated = s.Type < SlotType.Human,
                    Stock = setup.Raid ? new[] { 400, 400, 250, 150, 0, 0, 0, 0, 0 } : new[] { 250, 250, 100, 50, 0, 0, 0, 0, 0 }
                };
                ais[i] = new Ai(this, Players[i]);
            }
            if (setup.Raid) Foes();
            MapGen.Generate(this, rng); Survey(); if (setup.Raid) MapGen.Hoard(this); else { MapGen.Stock(this); if (Rules > 3) MapGen.Hallow(this); } Recount();
        }

        // ------------------------------------------------------------ Zugriff
        public Entity Get(int id) => id != 0 && byId.TryGetValue(id, out var e) ? e : null;
        public bool InMap(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size;
        public int TeamOf(int owner) => owner < 0 ? -1 : Players[owner].Team;
        public bool Hostile(int a, int b) => a >= 0 && b >= 0 && Players[a].Team != Players[b].Team;
        void Raise(Ev t, int x, int y, int player = -1, Kind k = Kind.None, string text = null, int other = -1)
        { if (Events.Count < 2000) Events.Add(new SimEvent { Type = t, X = x, Y = y, Player = player, Kind = k, Text = text, Other = other }); }

        // ------------------------------------------------------------ Werte je Spieler
        public Cost CostOf(int player, Kind k)
        {
            var d = Defs.Get(k); var f = Players[player].Faction;
            if (f == Faction.Mongolen && (d.Tags & Tag.Mounted) != 0) return d.Cost.Percent(90);
            if (f == Faction.Normannen && k == Kind.Tower) return d.Cost.Percent(75);
            if (f == Faction.Schotten && d.IsBuilding) { var c = d.Cost; c.Wood = c.Wood * 85 / 100; return c; }
            if (f == Faction.Franken && k == Kind.Fortress) return d.Cost.Percent(75);
            if (f == Faction.Wikinger && d.IsShip) return d.Cost.Percent(80);
            if (f == Faction.Osmanen && d.Needs == Tech.Powder) return d.Cost.Percent(80);
            return d.Cost;
        }
        /// <summary>Darf dieses Volk die Einheit überhaupt ausbilden?</summary>
        public bool Knows(int player, Kind k) { int o = Defs.Get(k).Only; return o < 0 || o == (int)Players[player].Faction; }
        /// <summary>Ist die zusätzlich nötige Forschung abgeschlossen?</summary>
        public bool Learned(int player, Kind k) { var t = Defs.Get(k).Needs; return t == Tech.None || Players[player].Has(t); }
        public const int TradeLot = 100;
        public int TradeYield(int player) => Players[player].Faction == Faction.Byzantiner ? 85 : 70;
        /// <summary>Erlös für hundert Brote oder Biere in Silber.</summary>
        public int GoodsYield(int player) => 2 * TradeYield(player);
        public static bool Sellable(Res r) => r == Res.Bread || r == Res.Beer;
        public int MaxHpOf(int player, Def d)
        {
            if (player < 0) return d.Hp;
            var p = Players[player]; int hp = d.Hp;
            if (d.IsBuilding && p.Has(Tech.Masonry)) hp = hp * 125 / 100;
            if (d.IsBuilding && p.Has(Tech.Masonry2)) hp = hp * 130 / 100;
            if (d.IsShip && p.Has(Tech.Hull)) hp = hp * 125 / 100;
            if (k(Tag.Infantry) && p.Faction == Faction.Sachsen) hp = hp * 110 / 100;
            if (k(Tag.Mounted) && p.Faction == Faction.Franken) hp = hp * 115 / 100;
            if (k(Tag.Mounted) && p.Has(Tech.Breeding)) hp += 25;
            if (k(Tag.Siege) && p.Has(Tech.Frames)) hp = hp * 130 / 100;
            if (d.Kind == Kind.Spearman && p.Has(Tech.Pikes)) hp += 15;
            var master = MasteryOf(d);
            if (master != Tech.None && p.Has(master)) hp = master == Tech.Champions ? hp + 20 : master == Tech.Arbalest ? hp + 12 : master == Tech.Paladins ? hp + 35 : master == Tech.Elite ? hp * 130 / 100 : master == Tech.Fleet ? hp * 120 / 100 : hp;
            bool k(Tag t) => (d.Tags & t) != 0;
            return hp;
        }
        /// <summary>Meisterstufe der vierten Epoche, von der diese Art etwas hat.</summary>
        public static Tech MasteryOf(Def d) => d.Kind == Kind.Spearman || d.Kind == Kind.Swordsman ? Tech.Champions : d.Kind == Kind.Archer || d.Kind == Kind.Crossbow ? Tech.Arbalest : d.Kind == Kind.Rider || d.Kind == Kind.Lancer ? Tech.Paladins
            : d.IsShip ? d.Attack > 0 && d.Kind != Kind.FireShip ? Tech.Fleet : Tech.None : d.Only >= 0 ? Tech.Elite : (d.Tags & Tag.Siege) != 0 && d.Attack > 0 ? Tech.SiegeCraft : d.IsBuilding && d.Attack > 0 && d.Pierce ? Tech.Keeps : Tech.None;
        /// <summary>Trägt diese Einheit die Zeichen der Meisterstufe?</summary>
        public bool Veteran(Entity e) { var t = MasteryOf(e.Def); return t != Tech.None && e.Owner >= 0 && Players[e.Owner].Has(t); }
        public int SpeedOf(Entity e)
        {
            if (e.IsAnimal) return e.Auto ? e.Def.Speed : e.Def.Speed * 3 / 10;     // grasend oder auf der Flucht
            if (e.Kind == Kind.SiegeTower) return e.Def.Speed * (100 + 4 * e.Crew.Count) / 100;     // die Insassen schieben mit
            if (e.IsShip) return Players[e.Owner].Has(Tech.Rigging) ? e.Def.Speed * 112 / 100 : e.Def.Speed;
            if (e.Relic != 0) return e.Def.Speed * 4 / 5;      // der Schrein ist schwer
            if ((e.Def.Tags & Tag.Mounted) == 0) return (e.Def.Tags & Tag.Infantry) != 0 && Players[e.Owner].Faction == Faction.Wikinger ? e.Def.Speed * 110 / 100 : e.Def.Speed;
            var p = Players[e.Owner]; if (e.Kind == Kind.TradeCart && p.Has(Tech.Caravan)) return e.Def.Speed * (140 + (p.Faction == Faction.Mongolen ? 10 : 0) + (p.Has(Tech.Horseshoes) ? 10 : 0)) / 100;
            return e.Def.Speed * (100 + (p.Faction == Faction.Mongolen ? 10 : 0) + (p.Has(Tech.Horseshoes) ? 10 : 0)) / 100;
        }
        public int CooldownOf(Entity e) => (e.Def.Tags & Tag.Ranged) != 0 && Players[e.Owner].Has(Tech.Windlass) ? e.Def.Cooldown * 85 / 100 : e.Def.Cooldown;
        public int AttackOf(Entity e)
        {
            var p = Players[e.Owner]; int a = e.Def.Attack;
            if (e.Def.Pierce && !e.Def.Cleaves) a += (p.Has(Tech.Arrows1) ? 1 : 0) + (p.Has(Tech.Arrows2) ? 2 : 0) + (p.Has(Tech.Arrows3) ? 2 : 0);
            else if (e.IsMilitary && (e.Def.Tags & (Tag.Siege | Tag.Ship)) == 0) a += (p.Has(Tech.Blades1) ? 2 : 0) + (p.Has(Tech.Blades2) ? 3 : 0) + (p.Has(Tech.Blades3) ? 4 : 0);
            if (e.Kind == Kind.Spearman && p.Has(Tech.Pikes)) a += 2;
            var master = MasteryOf(e.Def); if (master != Tech.None && p.Has(master)) a = master == Tech.SiegeCraft ? a * 125 / 100 : a + (master == Tech.Champions || master == Tech.Arbalest || master == Tech.Fleet ? 2 : 3);
            return Raging(e) ? a * 3 / 2 : a;
        }
        /// <summary>Ein Berserker gerät in Raserei, sobald er die Hälfte seines Lebens verloren hat.</summary>
        public static bool Raging(Entity e) => e.Kind == Kind.Berserker && e.Hp * 2 < e.MaxHp;
        public int ArmorOf(Entity e, bool pierce)
        {
            int a = pierce ? e.Def.PierceArmor : e.Def.Armor;
            if (e.IsShip) return a + (Players[e.Owner].Has(Tech.Hull) ? 1 : 0);
            if (e.IsBuilding) return a + (e.Owner >= 0 && !e.Def.Work && Players[e.Owner].Has(Tech.Masonry2) ? 1 : 0);
            if (e.Owner >= 0 && e.IsMilitary) a += (Players[e.Owner].Has(Tech.Armor1) ? 1 : 0) + (Players[e.Owner].Has(Tech.Armor2) ? 2 : 0) + (Players[e.Owner].Has(Tech.Armor3) ? 2 : 0) + ((e.Def.Tags & Tag.Mounted) != 0 && Players[e.Owner].Has(Tech.Barding) ? pierce ? 2 : 1 : 0);
            if (pierce && e.Up) a += 3;     // Zinnen
            return a;
        }
        public int RangeOf(Entity e)
        {
            int r = e.Def.Range;
            if (e.Def.Pierce)
            {
                var p = Players[e.Owner];
                if (!e.Def.Cleaves) r += (p.Has(Tech.Arrows1) ? One / 2 : 0) + (p.Has(Tech.Arrows2) ? One / 2 : 0) + (p.Has(Tech.Arrows3) ? One / 2 : 0);
                if (e.Kind == Kind.Archer && p.Faction == Faction.Normannen) r += One;
                if (e.Up) r += HeightBonus(e);
            }
            if (e.Owner >= 0 && MasteryOf(e.Def) is Tech t && (t == Tech.Keeps || t == Tech.SiegeCraft && r > 2 * One) && Players[e.Owner].Has(t)) r += One;
            return r;
        }
        public int CarryCap(int player) => Defs.CarryMax + (Players[player].Has(Tech.Tools2) ? 5 : 0) + (Players[player].Has(Tech.Tools3) ? 5 : 0);
        /// <summary>Was diese Einheit laden kann; Fischerkähne fassen mehr als ein Siedler trägt.</summary>
        public int CarryCap(Entity e) => !e.IsShip ? CarryCap(e.Owner) : 2 * Defs.CarryMax + (Players[e.Owner].Has(Tech.Nets) ? 10 : 0);
        int GatherPercent(int player, Res r, bool afloat = false)
        {
            var p = Players[player];
            int v = 100 + (p.Has(Tech.Tools1) ? 15 : 0) + (p.Has(Tech.Tools2) ? 15 : 0) + (p.Has(Tech.Tools3) ? 15 : 0) + (afloat && p.Has(Tech.Nets) ? 30 : 0);
            if (p.Faction == Faction.Boehmen && (r == Res.Food || r == Res.Wood || r == Res.Grain || r == Res.Hops)) v += 15;
            if (p.Faction == Faction.Sachsen && (r == Res.Stone || r == Res.Silver)) v += 20;
            return v * Vigor(player) / 100;
        }
        public bool CanPay(int player, Cost c)
        { var s = Players[player].Stock; return s[0] >= c.Food && s[1] >= c.Wood && s[2] >= c.Stone && s[3] >= c.Silver; }
        void Pay(int player, Cost c, int sign = -1)
        { for (int i = 0; i < 4; i++) Players[player].Stock[i] += sign * c[i]; }
        public bool TechAvailable(int player, Tech t)
        {
            var p = Players[player]; var d = Defs.Get(t);
            if (p.Has(t) || Rules < 4 && t >= Tech.Caravan || Rules < 7 && t >= Tech.Fervor || p.Era < d.Era || d.Requires != Tech.None && !p.Has(d.Requires)) return false;
            foreach (var b in Buildings)
                if (b.Owner == player && b.Queue != null) foreach (var q in b.Queue) if (q.Tech == t) return false;
            return true;
        }

        // ------------------------------------------------------------ Entfernungen
        /// <summary>Abstand Einheit → Ziel: Rand des Feldrechtecks bzw. Körper der Zieleinheit.</summary>
        public int DistTo(int x, int y, Entity t)
        {
            if (t.IsUnit || t.IsAnimal) return Math.Max(0, FMath.Dist(x, y, t.X, t.Y) - 360);
            int s = t.Size * One, cx = FMath.Clamp(x, t.TX * One, t.TX * One + s), cy = FMath.Clamp(y, t.TY * One, t.TY * One + s);
            return FMath.Dist(x, y, cx, cy);
        }

        // ------------------------------------------------------------ Erzeugen/Entfernen
        /// <summary>Fische zählen ab hier: So verschieben sie auf Karten ohne Meer keine einzige andere Nummer.</summary>
        int nextFish = 1000000000;
        internal Entity AddNode(Kind k, int tx, int ty)
        {
            var e = NewEntity(k, -1, tx * One + One / 2, ty * One + One / 2, k.Fishy() ? nextFish++ : 0);
            e.TX = tx; e.TY = ty; e.Amount = e.Def.Hp;
            Occ[ty * Size + tx] = e.Id; Block[ty * Size + tx] = 1;
            (k == Kind.Marker ? Markers : Nodes).Add(e); return e;
        }
        Entity NewEntity(Kind k, int owner, int x, int y, int id = 0)
        {
            var d = Defs.Get(k);
            var e = new Entity { Id = id != 0 ? id : nextId++, Kind = k, Def = d, Owner = owner, X = x, Y = y, PX = x, PY = y, DestX = x, DestY = y, HomeX = x, HomeY = y };
            e.Hp = e.MaxHp = MaxHpOf(owner, d); if (d.Crew > 0 && (Rules > (k == Kind.Hall ? 6 : 2) || !Manned(k))) e.Crew = new List<Entity>();
            byId[e.Id] = e;
            return e;
        }
        internal Entity AddUnit(Kind k, int owner, int x, int y) { var e = NewEntity(k, owner, x, y); Units.Add(e); return e; }
        internal Entity AddBuilding(Kind k, int owner, int tx, int ty, bool built, int wish = -1)
        {
            var d = Defs.Get(k);
            var e = NewEntity(k, owner, tx * One + d.Size * One / 2, ty * One + d.Size * One / 2);
            e.TX = tx; e.TY = ty; e.Built = built; e.Progress = built ? d.BuildTicks : 0;
            if (!built) e.Hp = Math.Max(1, e.MaxHp / 10);
            if (TrainsOf(k).Length + TechsOf(k).Length > 0) e.Queue = new List<QueueItem>();
            Buildings.Add(e); e.Isle = Footing(tx, ty, d.Size); if (Breaches.Count > 0) Breaches.RemoveAll(q => q.X >= tx && q.Y >= ty && q.X < tx + d.Size && q.Y < ty + d.Size);
            e.Wish = wish; e.Facing = Math.Max(0, FaceOf(owner, k, tx, ty, wish)); if (k == Kind.Weir && wish < 0) e.Facing = e.Id % 4;
            SetBlock(e);
            for (int y = ty; y < ty + d.Size; y++) for (int x = tx; x < tx + d.Size; x++) Occ[y * Size + x] = e.Id;
            if (Wharf(k)) MarkSea();
            Evict();
            return e;
        }
        /// <summary>Tiere laufen von einem jetzt versperrten Feld hinunter, Leute treten von selbst beiseite (<see cref="Aside"/>).</summary>
        void Evict()
        {
            foreach (var u in Animals)
                if (!u.Dead && !Paths.Passable(u.X >> 10, u.Y >> 10, -1))
                {
                    if (u.Hp > 0) { Vacate(u); continue; }
                    FindFree(u.X >> 10, u.Y >> 10, 1, u.X, u.Y, -1, out int fx, out int fy);
                    u.X = u.HomeX = fx * One + One / 2; u.Y = u.HomeY = fy * One + One / 2; u.TX = fx; u.TY = fy; Rest(u);
                }
        }
        void SetBlock(Entity b)
        {
            byte v = b.Def.Tilled || b.Kind == Kind.Trap || b.Kind == Kind.Pitch || b.Kind == Kind.Moat && !b.Built ? (byte)0 : (b.Kind == Kind.Gate || b.Kind == Kind.Drawbridge) && b.Built ? (byte)(10 + TeamOf(b.Owner)) : (byte)1;
            byte up = !b.Built ? (byte)0 : b.Def.Deck ? (byte)1 : b.Kind == Kind.Stair ? (byte)(2 + b.Facing) : (byte)0; bool keep = Rules > 8 && b.Built && Keeps(b.Kind);
            for (int y = b.TY; y < b.TY + b.Size; y++) for (int x = b.TX; x < b.TX + b.Size; x++) { Block[y * Size + x] = Ground[y * Size + x] == Sim.Ground.Water ? (byte)1 : v; int i = y * Size + x; Deck[i] = keep ? Inner(b, x, y) : !b.Built && Deck[i] == 1 ? (byte)1 : up; }
        }
        internal void PlaceStart(int p, int tx, int ty)
        {
            Players[p].StartX = tx; Players[p].StartY = ty;
            AddBuilding(Kind.Hall, p, tx - 2, ty - 2, true);
            for (int i = 0; i < 4; i++) AddUnit(Kind.Settler, p, (tx - 2 + i) * One + One / 2, (ty + 3) * One + One / 2);
            AddUnit(Kind.Scout, p, (tx + 3) * One + One / 2, (ty + 3) * One + One / 2);
        }
        /// <summary>Nächstes begehbares Feld um ein Quadrat, bevorzugt in Richtung (px,py). home: nur Felder dieser Fläche und nur gleich nebenan.</summary>
        bool FindFree(int tx, int ty, int size, int px, int py, int team, out int fx, out int fy, int home = 0)
        {
            fx = tx; fy = ty;
            for (int r = 1; r < (home != 0 ? 2 : 14); r++)
            {
                long best = long.MaxValue;
                for (int y = ty - r; y < ty + size + r; y++) for (int x = tx - r; x < tx + size + r; x++)
                    {
                        if (x != tx - r && x != tx + size + r - 1 && y != ty - r && y != ty + size + r - 1) continue;
                        if (!Paths.Passable(x, y, team) || home != 0 && region[y * Size + x] != home) continue;
                        long dx = x * One + 512 - px, dy = y * One + 512 - py, d = dx * dx + dy * dy;
                        if (d < best) { best = d; fx = x; fy = y; }
                    }
                if (best != long.MaxValue) return true;
            }
            return false;
        }

        public bool CanPlace(int player, Kind k, int tx, int ty)
        {
            int s = Defs.Get(k).Size; if (!Offers(k) || Hallowed(tx, ty, s)) return false;
            if (k == Kind.Drawbridge) { var m = InMap(tx, ty) ? Get(Occ[ty * Size + tx]) : null; return m != null && m.Kind == Kind.Moat && m.Built && m.Owner == player; }
            if (k == Kind.Stair && StairFacing(player, tx, ty) < 0) return false;
            if (Wharf(k)) return k == Kind.Harbor ? Quay(tx, ty, out _) : Stakes(tx, ty);
            for (int y = ty; y < ty + s; y++) for (int x = tx; x < tx + s; x++)
                    if (!InMap(x, y) || Ground[y * Size + x] == Sim.Ground.Water || Occ[y * Size + x] != 0) return false;
            return true;
        }

        /// <summary>Liegt auf diesem Platz eine Reliquie?</summary>
        bool Hallowed(int tx, int ty, int s) { foreach (var r in Relics) if (r.Inside == 0 && r.TX >= tx && r.TY >= ty && r.TX < tx + s && r.TY < ty + s) return true; return false; }
        void Clear(Entity e) { for (int y = e.TY; y < e.TY + e.Size; y++) for (int x = e.TX; x < e.TX + e.Size; x++) { Occ[y * Size + x] = 0; Block[y * Size + x] = Ground[y * Size + x] == Sim.Ground.Water ? (byte)1 : (byte)0; Deck[y * Size + x] = 0; } if (Wharf(e.Kind)) MarkSea(); }
        internal void Kill(Entity e, int by)
        {
            if (e.Dead) return;
            e.Dead = true; e.Hp = 0; bool ruin = e.Kind == Kind.Wonder && e.Built;
            if (e.IsBuilding) { Clear(e); if (e.Def.Deck || Rampart(e.Kind) || Rules > 8 && Keeps(e.Kind)) gaps++; Fallen(e); if (Setup.Raid && e.Built && Bulwark(e.Kind) && by >= 0 && Players[by].Raider) Breaches.Add((e.TX, e.TY, e.Kind, e.Wish)); }
            if (e.Crew != null) { CloseRamp(e); if (e.Crew.Count > 0) wrecked.Add((e, by)); }
            if (e.Owner >= 0)
            {
                if (!e.Def.Work) { Players[e.Owner].Losses++; if (by >= 0 && by != e.Owner) Players[by].Kills++; }
                if (e.Kind == Kind.Settler && by >= 0 && by != e.Owner) Mourn(Players[e.Owner]);
                if (e.Kind == Kind.Drawbridge && e.Built) opened.Add(e);
                if (e.Queue != null) foreach (var q in e.Queue) Pay(e.Owner, q.Paid, 1);
                if (Relics.Count > 0) Yield(e); if (by >= 0) Plunder(e, by); if (ruin && !Over) Raise(Ev.WonderLost, e.X, e.Y, e.Owner, Kind.Wonder, $"Das Wunder von {Players[e.Owner].Name} ist gefallen.");
            }
            if (!e.Def.Work) Raise(e.IsBuilding ? Ev.Collapse : e.IsShip ? Ev.Sink : Ev.Death, e.X, e.Y, e.Owner, e.Kind);
        }

        // ------------------------------------------------------------ Takt
        internal string Report(int player) => ais[player].Report;
        public void Step(List<Command> commands)
        {
            if (commands != null) foreach (var c in commands) Execute(c);
            Paths.Effort = Seaways.Effort = 0;
            if (Tick % 20 == 0) { MarkRegions(); CountQueues(); }
            foreach (var c in cells) c.Clear();
            foreach (var u in Units) { u.PX = u.X; u.PY = u.Y; u.Moving = false; u.Working = false; cells[(u.Y >> 12) * cellN + (u.X >> 12)].Add(u); }
            foreach (var a in ais) if (a.P.IsAi && !a.P.Defeated && !a.P.Raider) a.Think();
            if (Setup.Raid) StepRaid();
            if (Rules > 4) StepSquads();
            // Reihum beginnen, damit bei vielen Wegsuchen niemand dauerhaft leer ausgeht
            searches = 0;
            int count = Units.Count, first = count == 0 ? 0 : Tick * 7 % count;
            for (int i = 0; i < count; i++) { var u = Units[(first + i) % count]; if (!u.Dead && u.Inside == 0) StepUnit(u); }
            if (boarded) { Units.RemoveAll(u => u.Inside != 0); boarded = false; }
            Separate();
            foreach (var e in Animals) { e.PX = e.X; e.PY = e.Y; e.Moving = false; if (!e.Dead) StepAnimal(e); e.TX = e.X >> 10; e.TY = e.Y >> 10; }
            if (Tick % 30 == 0) { foreach (var u in Units) Knit(u); foreach (var b in Buildings) Knit(b); }
            if (Tick % 60 == 0)
                foreach (var u in Units)
                    if (!u.Dead && u.Hp < u.MaxHp && u.Order != Order.Attack && (u.Def.Tags & (Tag.Siege | Tag.Ship)) == 0 && Players[u.Owner].Has(Tech.Herbs)) u.Hp++;
            for (int i = 0; i < Buildings.Count; i++) if (!Buildings[i].Dead) StepBuilding(Buildings[i]);
            StepProjectiles();
            if (Tick % 20 == 0) StepMarkers();
            if (Rules > 3) StepGlory();
            if (Tick % 20 == 10) StepMood();
            Cleanup();
            Recount();
            if (Tick % 20 == 10) CheckVictory();
            Tick++;
        }

        /// <summary>Die Wunden der Berserker und des Burgherrn schließen sich von selbst, auch mitten im Kampf, an Bord und hinter Mauern.</summary>
        static void Knit(Entity e) { if ((e.Kind == Kind.Berserker || e.Kind == Kind.Lord) && !e.Dead && e.Hp < e.MaxHp) e.Hp++; if (e.Crew != null) foreach (var c in e.Crew) Knit(c); }

        readonly List<Entity> opened = new List<Entity>();     // zerstörte Zugbrücken: darunter liegt wieder der Graben
        void Cleanup()
        {
            if (wrecked.Count > 0) Spill();
            foreach (var u in Units) if (u.Dead) byId.Remove(u.Id);
            foreach (var u in Buildings) if (u.Dead) byId.Remove(u.Id);
            foreach (var u in Nodes) if (u.Dead) byId.Remove(u.Id);
            foreach (var u in Animals) if (u.Dead) byId.Remove(u.Id);
            Units.RemoveAll(e => e.Dead); Buildings.RemoveAll(e => e.Dead); Nodes.RemoveAll(e => e.Dead); Animals.RemoveAll(e => e.Dead);
            foreach (var b in opened) if (Occ[b.TY * Size + b.TX] == 0 && !Players[b.Owner].Defeated) AddBuilding(Kind.Moat, b.Owner, b.TX, b.TY, true);
            opened.Clear();
        }
        void Recount()
        {
            foreach (var p in Players) { p.Pop = 0; p.PopCap = 0; }
            void Add(Entity e) { if (e.IsUnit) Players[e.Owner].Pop += e.Def.Pop; if (e.Crew != null) foreach (var c in e.Crew) Players[c.Owner].Pop += c.Def.Pop; }
            foreach (var u in Units) Add(u);
            foreach (var b in Buildings)
            {
                // Halten mehrere zusammen eine Burg, bietet die Feste allen Wohnraum, nicht nur dem, dem sie gehört
                Add(b); if (!b.Built) continue; if (!Setup.Raid || b.Kind != Kind.Fortress) Players[b.Owner].PopCap += b.Def.Housing; else foreach (var p in Players) if (p.Active && !p.Raider) p.PopCap += b.Def.Housing;
            }
            foreach (var p in Players) p.PopCap = Math.Min(p.PopCap, Defs.MaxPop);
        }

        void StepMarkers()
        {
            var strength = new int[GameSetup.MaxPlayers];
            foreach (var m in Markers)
            {
                Array.Clear(strength, 0, strength.Length);
                int lead = -1, teams = 0;
                foreach (var u in Units)
                    if (u.IsMilitary && !u.IsShip && u.Kind != Kind.Scout && u.Kind != Kind.Healer && FMath.Dist(u.X, u.Y, m.X, m.Y) < 4 * One)
                        if (!Players[u.Owner].Raider && !(Players[u.Owner].IsAi && Skill.Of(Players[u.Owner].AiLevel).Peaceful))   // friedliche Gegner und Angriffswellen lassen Marksteine frei
                    { if (strength[TeamOf(u.Owner)]++ == 0) { teams++; lead = u.Owner; } }
                if (teams == 1 && TeamOf(lead) != TeamOf(m.Owner))
                {
                    int team = TeamOf(lead);
                    if (m.CaptureTeam != team) { m.CaptureTeam = team; m.Capture = 0; }
                    m.CaptureBy = lead;
                    m.Capture += 6 + 2 * Math.Min(strength[team], 5);
                    if (m.Capture >= 100)
                    {
                        m.Owner = lead; m.Capture = 0; m.CaptureTeam = -1;
                        Raise(Ev.Captured, m.X, m.Y, lead, Kind.Marker, Players[lead].Name + " hält jetzt einen Markstein.");
                    }
                }
                else if (teams == 0 && m.Capture > 0) m.Capture = Math.Max(0, m.Capture - 5);
                if (m.Owner >= 0 && Tick % 60 == 0)
                {
                    Players[m.Owner].Stock[3] += 2;
                    TeamPoints[TeamOf(m.Owner)]++;
                }
            }
        }

        void CheckVictory()
        {
            foreach (var p in Players)
            {
                if (p.Defeated || p.Raider) continue;
                bool alive = false;
                foreach (var u in Units) if (u.Owner == p.Id && u.Kind != Kind.Scout && u.Kind != Kind.FishingBoat && !(u.Kind == Kind.Ferry && u.Crew.Count == 0) && u.Kind != Kind.TradeCart) { alive = true; break; }
                if (!alive) foreach (var b in Buildings) if (b.Owner == p.Id && b.Built && (Musters(b) || b.Crew != null && b.Crew.Count > 0) || b.Owner != p.Id && b.Crew != null && b.Crew.Exists(c => c.Owner == p.Id)) { alive = true; break; }
                if (!alive) Retire(p);
            }
            if (Setup.Raid) return;     // dort entscheiden Burgherr und Wellen, siehe StepRaid
            // Steht der Sieger fest, geht das Leben weiter: Wer noch steht, spielt, die anderen sehen zu
            if (Over) return;
            int team = -1, count = 0, initial = 0;
            for (int t = 0; t < GameSetup.MaxPlayers; t++)
            {
                bool any = false, was = false;
                foreach (var p in Players) if (p.Active && p.Team == t) { was = true; any |= !p.Defeated; }
                if (was) initial++;
                if (any) { count++; team = t; }
            }
            if (count == 1 && initial > 1) Win(team, Triumph.Conquest);
            else if (count == 0 && initial > 0) Win(99, Triumph.Conquest);     // niemand übrig
            if (!Over && Setup.PointLimit > 0 && initial > 1)
            {
                int best = -1, top = 0; bool tie = false;
                for (int t = 0; t < GameSetup.MaxPlayers; t++)
                    if (TeamPoints[t] > top) { top = TeamPoints[t]; best = t; tie = false; } else if (TeamPoints[t] == top) tie = true;
                if (top >= Setup.PointLimit && !tie) Win(best, Triumph.Points);
            }
        }
        void Defeat(Player p)
        {
            p.Defeated = true;
            foreach (var e in Units) if (e.Owner == p.Id) Kill(e, -1);
            foreach (var e in Buildings) if (e.Owner == p.Id) Kill(e, -1);
            foreach (var m in Markers) if (m.Owner == p.Id) m.Owner = -1;
            Raise(Ev.Info, 0, 0, p.Id, Kind.None, p.Name + " ist besiegt.");
        }

        /// <summary>Prüfsumme über den gesamten spielrelevanten Zustand, zum Erkennen von Abweichungen im Netzwerk.</summary>
        public uint Checksum()
        {
            uint h = 2166136261;
            void M(int v) { h = (h ^ (uint)v) * 16777619; h ^= h >> 13; }
            M(Tick); M((int)rng.State); M(nextId); if (Rules > 8) M(Rules);
            foreach (var p in Players) { foreach (int s in p.Stock) M(s); M(p.Era); M(p.Pop); M(p.Defeated ? 1 : 0); M(p.IsAi ? 1 : 0); M(p.Mood); M(p.Tax * 4 + p.Ration); M(p.Fed); M(p.Loaf); M(p.Merry); M(p.Grief); M(p.Drift); M(p.Appetite); M(p.Thirst); M(p.Purse); M(p.Crumbs); }
            void Crew(Entity e) { if (e.Crew != null) foreach (var c in e.Crew) { M(c.Id); M(c.Hp); M(c.NextAttack); } }
            foreach (var e in Units) { M(e.Id); M(e.X); M(e.Y); M(e.Hp); M((int)e.Order); M(e.Target); M(e.CarryAmount); M((int)e.Carry); M(e.WorkAcc); M(e.Up ? 1000 : e.Climb); M(e.Bridge); if (e.IsShip) { M(e.Course); M(e.Pace); } Crew(e); if (e.Watch != Watch.None) { M((int)e.Watch); M(e.PostX); M(e.PostY); M(e.WardX); M(e.WardY); M(e.WardR); } if (e.Duty != Order.Idle) M((int)e.Duty * 100000 + e.DutyAt % 100000); if (e.Relic != 0) M(e.Relic); if (e.Home != 0) { M(e.Home); M(e.Partner); } }
            foreach (var e in Buildings) { M(e.Id); M(e.Hp); M(e.Progress); M(e.Burn); M(e.WorkAcc); M(e.Amount); M(e.FieldWorker); M(e.Queue == null ? 0 : e.Queue.Count); Crew(e); if (e.Door > -2) M(e.Door * 2 + (e.Above ? 1 : 0)); if (Rules > 1) { M(e.Facing); if (e.HasRally) { M(e.RallyX); M(e.RallyY); M(e.RallyTarget); } } if (e.Term != 0) M(e.Term); }
            foreach (var e in Nodes) M(e.Id * 1000 + e.Amount);
            foreach (var e in Animals) { M(e.Id); M(e.X); M(e.Y); M(e.Hp); M(e.Amount); M(e.Target); }
            foreach (var e in Markers) { M(e.Owner); M(e.Capture); }
            foreach (int t in TeamPoints) M(t);
            if (Rules > 3) { foreach (var r in Relics) { M(r.X); M(r.Y); M(r.Inside); } M(RelicTeam); M(RelicTerm); }
            if (Rules > 4)
            {
                foreach (var e in Units) { if (e.Ranks != Ranks.None) M((int)e.Ranks * 10000 + e.Front); if (e.Plan != null) { M(e.Plan.Count * 1000 + e.Waited); foreach (var n in e.Plan) { M((int)n.Type); M(n.X); M(n.Y); M(n.Target); } } }
                foreach (var s in Squads) { M(s.X); M(s.Y); M(s.Face); M(s.Men.Count); }
            }
            M(Projectiles.Count);
            if (Rules > 6)
            {
                foreach (var p in Players) M((p.Alarm ? 1 : 0) + (p.Eager ? 2 : 0));
                foreach (var e in Units) { M(e.Owner); if (e.Devout > Tick) M(e.Devout); if (e.Sway != 0) M(e.Sway * 16 + e.SwayBy); if (e.Fled) M((int)e.Job * 100000 + e.JobAt % 100000); }
                if (Setup.Raid) { M(Wave); M(WaveAt); M(Survived); M(LordId); M((int)dice.State); foreach (var t in Threats) M(t.Spot * 1000 + t.Count); foreach (var b in Bands) M(b.Id * 10000 + (int)b.Phase * 1000 + b.Men.Count); }
            }
            if (Rules > 7) { M(beacons); foreach (var p in Players) M(p.Pointed); }
            return h;
        }
    }
}
