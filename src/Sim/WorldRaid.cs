using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Womit ein Haufen der Angreifer in die Burg will; beim Großangriff mit allem zugleich und dem Heerführer an der Spitze.</summary>
    public enum Ruse : byte { Foot, Bows, Horse, Rams, Ladders, Towers, Sappers, Stones, Host }
    /// <summary>Was ein Haufen gerade tut: anrücken, vor der Burg antreten und auf die Langsamen warten, stürmen.</summary>
    public enum Phase : byte { March, Array, Storm }

    /// <summary>Ein Haufen der nächsten Welle: wer ihn führt, von welcher Stelle am Kartenrand er kommt und woraus er besteht.</summary>
    public sealed class Threat
    {
        public int Player, Spot, Worth; public Ruse Ruse; public readonly List<(Kind Kind, int Count)> Troops = new List<(Kind, int)>();
        /// <summary>Himmelsrichtung, aus der er kommt, siehe World.SideNames.</summary>
        public int Side => Spot / 2;
        public int Count { get { int n = 0; foreach (var t in Troops) n += t.Count; return n; } }
        /// <summary>Leben jedes Einzelnen in Prozent: Kämen mehr, als aufs Feld passen, sind es weniger, dafür zähere.</summary>
        public int Tough = 100;
        internal void Thin(int tough) { Tough = Tough * tough / 100; for (int i = 0; i < Troops.Count; i++) Troops[i] = (Troops[i].Kind, Math.Max(1, Troops[i].Count * 100 / tough)); }
    }
    /// <summary>Ein Haufen auf dem Feld. Worth: Kampfwert beim Aufbruch, Zahl der Köpfe; Chief: Nummer des Heerführers, wenn einer dabei ist.</summary>
    public sealed class Warband
    {
        public int Id, Player, Spot, Worth, Heads, Chief; public Ruse Ruse; public Phase Phase; public int Since; public readonly List<Entity> Men = new List<Entity>();
        /// <summary>Vom Sammelplatz bis zur Feste steht der Weg offen; Ramp: ein Turm hat angelegt; Holes: Stand der Durchlässe, als zuletzt etwas nachgab; Begun: Beginn des Sturms.</summary>
        public bool Open; internal bool Ramp; internal int Holes, Begun; public int Side => Spot / 2;
    }

    /// <summary>
    /// Überfallmodus: Alle halten gemeinsam eine Burg gegen Angriffswellen, die von Mal zu Mal stärker werden. Stirbt der Burgherr, ist sie verloren;
    /// ist die letzte Welle abgewehrt, haben alle gewonnen. Wie die Haufen kämpfen, steht in WorldAssault. Ab den Regeln 7.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Seite der Angreifer. Ihre Spieler belegen Plätze, die sonst niemand hat.</summary>
        public const int Foe = GameSetup.MaxPlayers - 1;
        public static readonly string[] SideNames = { "Süden", "Osten", "Norden", "Westen" };
        public static readonly string[] FuryNames = { "leicht", "mittel", "schwer", "meisterlich" };
        public static readonly string[] RuseNames = { "Fußvolk", "Schützen", "Reiterei", "Rammböcke", "Sturmleitern", "Belagerungstürme", "Mineure", "Geschütze", "Großangriff" };
        /// <summary>Sekunden bis zur ersten Welle und Atempause nach jeder abgewehrten, je Stärke. So lange lässt sich die nächste höchstens Zeit, und so früh wird sie angesagt.</summary>
        static readonly int[] Respite = { 360, 300, 270, 240 }, Breath = { 150, 125, 112, 100 }; const int Longest = 360; internal const int Notice = 45, Hurry = 12;
        /// <summary>Sekunden bis zur ersten Welle.</summary>
        public static int FirstWave(int fury) => Respite[fury];
        /// <summary>Kampfkraft einer Welle in Prozent, je Stärke.</summary>
        static readonly int[] Might = { 62, 100, 122, 148 };
        /// <summary>So viele Angreifer stehen höchstens zugleich auf dem Feld; was darüber geht, macht sie zäher.</summary>
        const int Swarm = 150;

        /// <summary>Mitte der Burg und Abstand der Ringmauer davon; Stellen am Kartenrand, von denen Angreifer kommen, und wo sie antreten.</summary>
        public int KeepX { get; internal set; } public int KeepY { get; internal set; } public int KeepR { get; internal set; } public (int X, int Y)[] Spots { get; internal set; } public (int X, int Y)[] Camps { get; internal set; }
        internal int LordId; public Entity Lord => Get(LordId);
        /// <summary>Zahl der Wellen, die schon kamen; Tick, an dem die nächste kommt, 0 = keine mehr. Abgewehrt: Wellen, von denen niemand mehr auf dem Feld steht.</summary>
        public int Wave, WaveAt, Survived;
        /// <summary>Woraus die nächste Welle besteht und wer gerade angreift.</summary>
        public readonly List<Threat> Threats = new List<Threat>(); public readonly List<Warband> Bands = new List<Warband>();
        Rng dice; int bandId; Ruse lastRuse; int lastSide = -1; bool fighting, dire; int woundAt;
        /// <summary>Steht die letzte Welle noch auf dem Feld? So lange lässt sich keine weitere rufen: Sonst kämen viele auf einmal, und weil nicht alle Platz hätten, bliebe ihnen die Hälfte weg.</summary>
        public bool Embattled => fighting;

        /// <summary>Was die Angreifer aus der Befestigung gebrochen haben und noch niemand ersetzt hat; Wish: Schauseite wie Entity.Wish.</summary>
        public readonly List<(int X, int Y, Kind Kind, int Wish)> Breaches = new List<(int, int, Kind, int)>();
        /// <summary>Teile der Burg, die nach einem Angriff wieder aufzubauen sind.</summary>
        static bool Bulwark(Kind k) => k == Kind.Wall || k == Kind.Gate || k == Kind.Bastion || k == Kind.Stair || k == Kind.Brazier || k == Kind.Palisade;

        /// <summary>Bis zu drei Völker, die sonst niemand spielt, führen die Angriffe an.</summary>
        void Foes()
        {
            dice = new Rng(Setup.Seed ^ 0x0BE51E6E); var free = new List<Faction>(); for (int f = 0; f < Defs.FactionNames.Length; f++) if (!Array.Exists(Players, p => p.Active && p.Faction == (Faction)f)) free.Add((Faction)f);
            for (int i = Players.Length - 1, left = 3; i >= 0 && left > 0; i--)
            {
                var p = Players[i]; if (p.Active) continue; left--; int at = dice.Range(0, free.Count); p.Faction = free[at]; free.RemoveAt(at); var l = Defs.Rulers[(int)p.Faction]; p.Name = l[dice.Range(0, l.Length)];
                p.Team = Foe; p.Active = p.IsAi = p.Raider = true; p.Defeated = false; p.AiLevel = Setup.Fury + 1; Array.Clear(p.Stock, 0, p.Stock.Length);
            }
        }
        int Defenders { get { int n = 0; foreach (var p in Players) if (p.Active && !p.Raider && !p.Defeated) n++; return n; } }
        /// <summary>Stärke der Welle in Rohstoffen, die das Heer gekostet hätte.</summary>
        public int Strength(int wave) { int k = wave - 1; return (int)((390L + 210 * k + 26 * k * k) * Throng[FMath.Clamp(Defenders, 1, GameSetup.MaxDefenders)] / 100 * Might[Setup.Fury] / 100); }
        /// <summary>Wellen gegen so viele Verteidiger, in Prozent der Wellen gegen einen. Im Hof wird es mit jedem enger, deshalb kommt für jeden weiteren weniger dazu; gemessen mit gleich starken Computern.</summary>
        static readonly int[] Throng = { 100, 100, 165, 210, 235, 250 };
        /// <summary>Kampfwert einer Einheit: was sie kostet.</summary>
        public static int Worth(Kind k) { if (k == Kind.Lord) return 500; var c = Defs.Get(k).Cost; return Math.Max(1, c.Food + c.Wood + c.Silver); }

        void StepRaid()
        {
            if (Tick == 0) { WaveAt = Respite[Setup.Fury] * 20; Plan(); }
            var lord = Lord; if (!Over && (lord == null || lord.Dead)) { Win(Foe, Triumph.Slain); Raise(Ev.Lord, 0, 0, -1, Kind.None, "Der Burgherr ist gefallen. Die Burg ist verloren."); }
            for (int i = 0; i < Bands.Count; i++) if ((Tick + Bands[i].Id * 3) % 10 == 0) StepBand(Bands[i]);
            Bands.RemoveAll(b => b.Men.Count == 0); if (Tick % 20 != 5) return;
            if (fighting && Bands.Count == 0) Settle();
            if (Over || WaveAt == 0) return;
            // Wollen alle, die selbst spielen, kommt die nächste Welle früher; dafür gibt es Silber
            bool keen = false, wait = false; foreach (var p in Players) if (p.Active && !p.Raider && !p.Defeated && !p.IsAi) { keen |= p.Eager; wait |= !p.Eager; }
            if (keen && !wait && !fighting && WaveAt - Tick > Hurry * 20)
            {
                int early = (WaveAt - Tick) / 20 - Hurry; WaveAt = Tick + Hurry * 20; foreach (var p in Players) if (p.Active && !p.Raider && !p.Defeated) p.Stock[3] += early;
                Raise(Ev.Herald, 0, 0, -1, Kind.None, $"Die nächste Welle ist gerufen und kommt gleich. Für den Mut gibt es {early} Silber.");
            }
            int left = WaveAt - Tick; if (left <= Notice * 20 && left > Notice * 20 - 20) { var (x, y) = Spots[Threats[0].Spot]; Raise(Ev.Herald, x * One, y * One, Threats[0].Player, Kind.None, $"In {Notice} Sekunden kommt Welle {Wave + 1} aus dem {Whence()}."); }
            if (left > 0) return;
            foreach (var p in Players) p.Eager = false; Wave++; fighting = true; string from = Whence(); Learn(Wave); foreach (var t in Threats) Spawn(t);
            { var t = Threats[0]; var (x, y) = Spots[t.Spot]; Raise(Ev.Onset, x * One, y * One, t.Player, t.Troops[0].Kind, $"Welle {Wave} rückt an, aus dem {from}: {(t.Ruse == Ruse.Host ? "Großangriff unter " + Players[t.Player].Name : Players[t.Player].Name + " schickt " + RuseText[(int)t.Ruse])}."); }
            Threats.Clear(); if (Wave == Setup.Waves) { WaveAt = 0; return; }
            WaveAt = Tick + Longest * 20; Plan();
        }
        static readonly string[] RuseText = { "Fußvolk", "Schützen", "Reiter", "Rammböcke", "Fußvolk mit Sturmleitern", "Belagerungstürme", "Mineure", "Geschütze", "alles, was er hat" };
        /// <summary>„Osten“ oder „Osten und Norden“.</summary>
        string Whence() { var l = new List<int>(); foreach (var t in Threats) if (!l.Contains(t.Side)) l.Add(t.Side); string s = ""; for (int i = 0; i < l.Count; i++) s += (i == 0 ? "" : i == l.Count - 1 ? " und " : ", ") + SideNames[l[i]]; return s; }

        /// <summary>Von dieser Welle steht niemand mehr: Beute verteilen, Atem holen oder feiern.</summary>
        void Settle()
        {
            fighting = false; Survived = Wave; if (Over) return; int silver = 40 + 12 * Wave, stone = 30 + 8 * Wave; foreach (var p in Players) if (p.Active && !p.Raider && !p.Defeated) { p.Stock[3] += silver; p.Stock[2] += stone; p.Mood = Math.Min(100, p.Mood + 4); }
            if (Wave == Setup.Waves) { Raise(Ev.Repelled, 0, 0, -1, Kind.None, "Die letzte Welle ist abgewehrt. Die Burg hat gehalten."); Win(0, Triumph.Held); return; }
            WaveAt = Math.Min(WaveAt, Tick + (Breath[Setup.Fury] + (Wave % 5 == 0 ? 40 : 0)) * 20); Raise(Ev.Repelled, 0, 0, -1, Kind.None, $"Welle {Wave} ist abgewehrt. Beute für jeden: {silver} Silber und {stone} Stein.");
        }

        // ------------------------------------------------------------ Was als Nächstes kommt
        /// <summary>Wie weit die Angreifer sind: Die Stärke rückt alles ein wenig vor oder zurück.</summary>
        int Ripe(int wave) => wave + (Setup.Fury == 0 ? -1 : Setup.Fury - 1);
        int EraOf(int wave) { int r = Ripe(wave); return r < 3 ? 1 : r < 8 ? 2 : r < 14 ? 3 : 4; }
        /// <summary>Lost die nächste Welle aus: Seiten, Anführer, Mittel und Truppen.</summary>
        void Plan()
        {
            int wave = Wave + 1, ripe = Ripe(wave), many = Defenders, sides = wave % 5 == 0 ? wave < 15 ? 2 : 3 : wave < 4 ? 1 : dice.Range(1, wave < 9 ? 3 : 4); if (many > 2 && wave > 2) sides++; sides = Math.Min(sides, 4); Threats.Clear();
            var lead = new List<Player>(); foreach (var p in Players) if (p.Raider) lead.Add(p); int first = dice.Range(0, lead.Count), side = dice.Range(0, 4); if (side == lastSide) side = (side + 1 + dice.Range(0, 3)) % 4; lastSide = side;
            int turn = dice.Range(0, 2) * 2 - 1, whole = Strength(wave), rest = whole;
            for (int i = 0; i < sides; i++)
            {
                // Der erste Haufen ist der stärkste
                int part = i == sides - 1 ? rest : whole / sides * (i == 0 ? 120 : 95) / 100; rest -= part; var t = new Threat { Player = lead[(first + i) % lead.Count].Id, Spot = (side + 4 + turn * i) % 4 * 2 + dice.Range(0, 2), Ruse = wave % 5 == 0 && i == 0 ? Ruse.Host : Draw(ripe) };
                Compose(t, part, wave); Threats.Add(t);
            }
            int all = 0; foreach (var t in Threats) all += t.Count; if (all > Swarm) foreach (var t in Threats) t.Thin(all * 100 / Swarm);
        }
        Ruse Draw(int ripe)
        {
            var l = new List<Ruse> { Ruse.Foot }; if (ripe > 1) l.Add(Ruse.Bows); if (ripe > 2) { l.Add(Ruse.Rams); l.Add(Ruse.Rams); } if (ripe > 3) { l.Add(Ruse.Horse); l.Add(Ruse.Ladders); } if (ripe > 5) l.Add(Ruse.Sappers); if (ripe > 6) { l.Add(Ruse.Towers); l.Add(Ruse.Stones); l.Remove(Ruse.Foot); }
            if (l.Count > 2) l.RemoveAll(r => r == lastRuse); return lastRuse = l[dice.Range(0, l.Count)];
        }
        /// <summary>Anteile in Prozent: Fußvolk, Schützen, Reiter, Rammböcke, Türme, Mineure, Geschütze, Heilkundige.</summary>
        static readonly int[][] Mix =
        {
            new[] { 72, 28, 0, 0, 0, 0, 0, 0 }, new[] { 34, 66, 0, 0, 0, 0, 0, 0 }, new[] { 0, 0, 100, 0, 0, 0, 0, 0 }, new[] { 46, 22, 0, 32, 0, 0, 0, 0 }, new[] { 74, 26, 0, 0, 0, 0, 0, 0 },
            new[] { 48, 27, 0, 0, 25, 0, 0, 0 }, new[] { 48, 30, 0, 0, 0, 22, 0, 0 }, new[] { 38, 22, 0, 0, 0, 0, 40, 0 }, new[] { 34, 20, 13, 11, 7, 3, 9, 3 }
        };
        /// <summary>Sondertruppen der Völker nach ihrer Kampfweise.</summary>
        static readonly Kind[] OwnFoot = { Kind.Thresher, Kind.Hammerer, Kind.None, Kind.None, Kind.None, Kind.None, Kind.None, Kind.Berserker, Kind.None }, OwnBows = { Kind.None, Kind.None, Kind.None, Kind.Harpooner, Kind.None, Kind.Stalker, Kind.Axeman, Kind.None, Kind.Janissary }, OwnHorse = { Kind.None, Kind.None, Kind.HorseArcher, Kind.None, Kind.Cataphract, Kind.None, Kind.None, Kind.None, Kind.None };
        internal void Compose(Threat t, int budget, int wave)
        {
            int ripe = Ripe(wave), era = EraOf(wave), f = (int)Players[t.Player].Faction; var mix = (int[])Mix[(int)t.Ruse].Clone(); t.Worth = budget;
            // Ohne Gerät käme niemand durchs Tor: Ab der dritten Welle ist immer ein Rammbock dabei, wo sonst nichts hilft
            if ((t.Ruse == Ruse.Foot || t.Ruse == Ruse.Bows) && ripe > 2) { mix[3] = 14; mix[t.Ruse == Ruse.Foot ? 0 : 1] -= 14; }
            if (t.Ruse == Ruse.Horse && era < 2) { mix[0] = 100; mix[2] = 0; } if (t.Ruse == Ruse.Host) budget -= Worth(Kind.Lord) / 2;
            int spare = 0; int Give(Kind k, int worth, int least = 0) { if (k == Kind.None || worth <= 0) return worth; int one = Worth(k), n = Math.Max(least, worth / one); if (n == 0) return worth; int i = t.Troops.FindIndex(q => q.Kind == k); if (i < 0) t.Troops.Add((k, n)); else t.Troops[i] = (k, t.Troops[i].Count + n); return worth - n * one; }
            int Share(int i) => budget * mix[i] / 100;
            // Kleine Haufen bringen beim Großangriff nur mit, was auch Leute hat, die es begleiten
            spare += Give(Kind.Ram, Share(3), 1); spare += Give(Kind.SiegeTower, Share(4), budget > 1400 || t.Ruse == Ruse.Towers ? 1 : 0); spare += Give(Kind.Sapper, Share(5), t.Ruse == Ruse.Sappers ? 3 : 0);
            // Geschütze: erst Bolzenwerfer, dann Steinwerfer, zuletzt Donnerrohre
            int guns = Share(6); if (guns > 0 && t.Ruse == Ruse.Host && budget < 1100) spare += guns; else if (guns > 0) { if (era < 3) spare += Give(Kind.BoltThrower, guns, 1); else { int heavy = guns * 3 / 4; spare += Give(ripe > 11 && dice.Range(0, 2) == 0 ? Kind.Cannon : Kind.Catapult, heavy, 1) + Give(Kind.BoltThrower, guns - heavy); } }
            int horse = Share(2); if (horse > 0) { int own = OwnHorse[f] != Kind.None ? horse * 40 / 100 : 0; horse -= own; int heavy = era > 2 ? horse / 2 : 0; spare += Give(OwnHorse[f], own) + Give(Kind.Lancer, heavy) + Give(Kind.Rider, horse - heavy); }
            spare += Give(Kind.Healer, era > 1 ? Share(7) : 0);
            int bows = Share(1); if (bows > 0) { int own = era > 1 && OwnBows[f] != Kind.None ? bows * 35 / 100 : 0; bows -= own; int cross = era > 1 ? bows * 45 / 100 : 0; spare += Give(OwnBows[f], own) + Give(Kind.Crossbow, cross) + Give(Kind.Archer, bows - cross); }
            int foot = Math.Max(0, Share(0)) + (t.Ruse == Ruse.Horse ? 0 : spare); if (foot > 0) { int own = era > 1 && OwnFoot[f] != Kind.None ? foot * 35 / 100 : 0; foot -= own; int shields = era > 1 ? foot * (era > 2 ? 65 : 50) / 100 : 0; foot += Give(OwnFoot[f], own) + Give(Kind.Swordsman, shields) - shields; Give(Kind.Spearman, foot, t.Troops.Count == 0 ? 3 : 0); }
            if (t.Ruse == Ruse.Host) t.Troops.Insert(0, (Kind.Lord, 1));
        }
        /// <summary>Mit jeder Welle sind die Angreifer besser gerüstet.</summary>
        void Learn(int wave)
        {
            int ripe = Ripe(wave), era = EraOf(wave);
            foreach (var p in Players)
            {
                if (!p.Raider) continue; p.Era = era; p.Mood = 50; void T(int from, params Tech[] l) { if (ripe >= from) foreach (var t in l) p.Techs[(int)t] = true; }
                T(3, Tech.Era2); T(5, Tech.Blades1, Tech.Arrows1); T(6, Tech.Armor1); T(7, Tech.Pikes); T(8, Tech.Era3, Tech.Frames, Tech.Horseshoes); T(10, Tech.Blades2, Tech.Arrows2, Tech.Windlass); T(11, Tech.Armor2, Tech.Powder); T(13, Tech.Barding, Tech.Breeding); T(14, Tech.Era4, Tech.Champions, Tech.Arbalest); T(16, Tech.Blades3, Tech.Arrows3, Tech.Elite); T(18, Tech.Armor3, Tech.Paladins, Tech.SiegeCraft);
                // Leitern bringt nur mit, wer damit stürmen will
                p.Techs[(int)Tech.Ladders] = Threats.Exists(t => t.Player == p.Id && (t.Ruse == Ruse.Ladders || t.Ruse == Ruse.Host && ripe > 8));
            }
        }

        // ------------------------------------------------------------ Verteidiger
        /// <summary>Warnt alle, wenn es dem Burgherrn ans Leben geht, aber nicht bei jedem Hieb.</summary>
        void Imperil(Entity t)
        {
            if (Over || t.Id != LordId && (t.Crew == null || t.Hp * 2 > t.MaxHp)) return; var lord = Lord; if (lord == null || lord.Dead || t != lord && lord.Inside != t.Id) return; bool grave = t != lord ? t.Hp * 4 < t.MaxHp : t.Hp * 3 < t.MaxHp;
            if (Tick < woundAt - (grave && !dire ? 400 : 0)) return; woundAt = Tick + 600; dire = grave; Raise(Ev.Lord, t.X, t.Y, -1, t.Kind, t != lord ? grave ? "Das Bauwerk, in dem der Burgherr sitzt, fällt gleich!" : "Das Bauwerk, in dem der Burgherr sitzt, wankt." : grave ? "Der Burgherr ist schwer verwundet!" : "Der Burgherr wird angegriffen!");
        }
        /// <summary>Den Burgherrn darf jeder Verteidiger führen, auch wenn er in der Feste eines anderen sitzt.</summary>
        public bool Commands(int player, Entity e) => e.Owner == player || e.Kind == Kind.Lord && e.Owner >= 0 && Players[e.Owner].Team == Players[player].Team;
        /// <summary>Wer aufgibt oder nichts mehr hat, dessen Leute, Bauten und Vorräte übernimmt ein anderer Verteidiger, lieber ein Mensch als der Computer. null: Es ist keiner mehr da.</summary>
        Player Heir(Player p) { Player best = null; foreach (var o in Players) if (o != p && o.Active && !o.Raider && !o.Defeated && (best == null || best.IsAi && !o.IsAi)) best = o; return best; }
        void Retire(Player p) { var heir = Setup.Raid ? Heir(p) : null; if (heir == null) Defeat(p); else Bequeath(p, heir); }
        void Bequeath(Player p, Player heir)
        {
            p.Defeated = true; p.Alarm = p.Eager = false;
            foreach (var l in new[] { Units, Buildings }) foreach (var e in l)
                {
                    if (e.Dead || e.Owner == p.Id && e.Queue != null && Return(e)) continue; if (e.Owner == p.Id) Own(e, heir.Id); if (e.Crew != null) foreach (var c in e.Crew) if (c.Owner == p.Id) Own(c, heir.Id);
                }
            bool Return(Entity b) { foreach (var q in b.Queue) Pay(p.Id, q.Paid, 1); b.Queue.Clear(); b.HasRally = false; return false; }
            for (int i = 0; i < p.Stock.Length; i++) { heir.Stock[i] += p.Stock[i]; p.Stock[i] = 0; } foreach (var m in Markers) if (m.Owner == p.Id) m.Owner = heir.Id;
            Raise(Ev.Info, 0, 0, p.Id, Kind.None, $"{p.Name} scheidet aus. {heir.Name} übernimmt Leute, Gebäude und Vorräte.");
        }
        /// <summary>Wechselt den Besitzer; das Leben bleibt im selben Verhältnis zum Höchstwert.</summary>
        void Own(Entity e, int player)
        {
            e.Owner = player; int now = MaxHpOf(player, e.Def); if (now != e.MaxHp) { e.Hp = Math.Max(1, (int)((long)e.Hp * now / e.MaxHp)); e.MaxHp = now; }
        }
    }
}
