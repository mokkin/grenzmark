using System.Collections.Generic;
using System.IO;

namespace Grenzmark.Sim
{
    public enum MapType : byte { Flusstal, Hochwald, Heide, Freiland,
        /// <summary>Seekarten: ein Meer in der Mitte mit einer Insel darin; ein Festland ringsum von See umgeben; jeder auf seiner eigenen Insel.</summary>
        Binnenmeer, Kueste, Inseln }
    public enum SlotType : byte { Closed, Open, Human, Ai }

    public sealed class Slot
    {
        public SlotType Type = SlotType.Closed;
        public string Name = "";
        public Faction Faction;
        public byte Team;
        public byte AiLevel = Skill.Normal;   // siehe Skill
        public void Write(BinaryWriter w)
        { w.Write((byte)Type); w.Write(Name); w.Write((byte)Faction); w.Write(Team); w.Write(AiLevel); }
        public static Slot Read(BinaryReader r)
        {
            var s = new Slot { Type = (SlotType)r.ReadByte(), Name = r.ReadString(), Faction = (Faction)r.ReadByte(), Team = r.ReadByte(), AiLevel = r.ReadByte() };
            if (s.Type > SlotType.Ai || (int)s.Faction >= Defs.FactionNames.Length && s.Faction != GameSetup.Lot || s.Team >= GameSetup.MaxPlayers || s.AiLevel >= Skill.Count || s.Name.Length > 32) throw new InvalidDataException("Ungültiger Spielerplatz");
            return s;
        }
    }

    /// <summary>Alles, woraus jeder Rechner dieselbe Startwelt erzeugt. Platznummer = Spielernummer.</summary>
    public sealed class GameSetup
    {
        public const int MaxPlayers = 8;
        public uint Seed = 1;
        public MapType Map;
        public int PointLimit = 1000;      // 0 = nur Eroberung
        /// <summary>
        /// Stand der Spielregeln: 1 = Fassung 0.9, 2 = 0.9.1 (Gebäude lassen sich drehen, Wachen bleiben oben), 3 = 0.9.2 (Besatzung in Türmen und Festen, wehrhafte Siedler, Stellung halten, Gebiet bewachen), 4 = 0.10 (Reliquien, Handelskarren, Wunder), 5 = 0.11 (Formationen, angestellte Befehle, Patrouille, Hilfslieferungen), 6 = 0.12 (Franken, Wikinger, Osmanen), 7 = 0.14 (Überfallmodus, Bekehren, Sturmglocke), 8 = 0.15 (Computer folgen den Zeichen ihrer Mitstreiter), 9 = 0.17 (Wehrgang durch Türme und Festen, Siedler bessern Belagerungsgerät aus). Neue Partien spielen alle nach dem neuesten;
        /// nur ein älterer Spielstand setzt ihn herab, damit er sich beim Laden genauso wiederholt, wie er gespielt wurde. Geht er danach weiter, gelten ab dort die neuen, siehe World.Renew.
        /// </summary>
        public const int Latest = 9; public int Rules = Latest;
        /// <summary>Wunder und der Besitz aller Reliquien entscheiden die Partie, wenn sie lange genug währen. Voreingestellt aus: Dann zählt nur die Eroberung.</summary>
        public bool Glory;
        /// <summary>Überfallmodus: So viele Angriffswellen sind zu überstehen, 0 = freies Spiel, <see cref="Endless"/> = bis der Burgherr fällt. Fury: Stärke der Angreifer, 0 leicht bis 3 meisterlich.</summary>
        public byte Waves, Fury = 1; public const byte Endless = 255, Furies = 4;
        /// <summary>Alle halten gemeinsam eine Burg gegen Angriffswellen, siehe World.StepRaid. Höchstens so viele Verteidiger; die Plätze der Angreifer kommen dazu.</summary>
        public bool Raid => Waves > 0; public const int MaxDefenders = 5;
        /// <summary>Im Überfallmodus gehören alle zusammen und stehen an Land; andere Wege zum Sieg gibt es dann nicht.</summary>
        public void Unite() { if (!Raid) return; Glory = false; PointLimit = 0; if (Maritime) Map = MapType.Flusstal; foreach (var s in Slots) s.Team = 0; }
        /// <summary>Platzhalter für ein zufälliges Volk. Gilt nur im Warteraum, beim Start wird ausgelost.</summary>
        public const Faction Lot = (Faction)255;
        /// <summary>Steht jedes Volk fest? Vorher lässt sich keine Welt erzeugen.</summary>
        public bool Settled => System.Array.TrueForAll(Slots, s => s.Faction != Lot);
        /// <summary>Lost die zufälligen Völker aus, jedes höchstens einmal und keines, das schon jemand spielt.</summary>
        public void DrawLots(System.Random r)
        {
            var free = new List<Faction>(); for (int f = 0; f < Defs.FactionNames.Length; f++) if (!System.Array.Exists(Slots, s => s.Type >= SlotType.Human && s.Faction == (Faction)f)) free.Add((Faction)f);
            foreach (var s in Slots) if (s.Faction == Lot) { if (s.Type < SlotType.Human) { s.Faction = 0; continue; } int i = r.Next(free.Count); s.Faction = free[i]; free.RemoveAt(i); }
        }
        /// <summary>Gibt jedem „Computer 3“ den Namen eines Herrschers seines Volkes, keinen zweimal. Wer schon anders heißt, behält seinen Namen.</summary>
        public void Crown(System.Random r)
        {
            foreach (var s in Slots)
            {
                if (s.Type != SlotType.Ai || !s.Name.StartsWith("Computer")) continue; var l = Defs.Rulers[(int)s.Faction]; int at = r.Next(l.Length);
                for (int k = 0; k < l.Length; k++) { string name = l[(at + k) % l.Length]; if (System.Array.Exists(Slots, o => o.Type >= SlotType.Human && o.Name == name)) continue; s.Name = name; break; }
            }
        }
        /// <summary>Karte mit offenem Meer.</summary>
        public bool Maritime => Map >= MapType.Binnenmeer;
        public Slot[] Slots = { new Slot(), new Slot(), new Slot(), new Slot(), new Slot(), new Slot(), new Slot(), new Slot() };

        /// <param name="rules">Aufbau der Daten: Ältere Fassungen kannten nur, was es damals schon gab. Seit 9 steht der Stand der Regeln, mit dem die Partie begann, selbst darin.</param>
        public void Write(BinaryWriter w, int rules = Latest)
        {
            w.Write(Seed); w.Write((byte)Map); w.Write(PointLimit); if (rules > 3) w.Write(Glory); if (rules > 6) { w.Write(Waves); w.Write(Fury); } if (rules > 8) w.Write((byte)Rules);
            foreach (var s in Slots) s.Write(w);
        }
        public static GameSetup Read(BinaryReader r, int rules = Latest)
        {
            var g = new GameSetup { Seed = r.ReadUInt32(), Map = (MapType)r.ReadByte(), PointLimit = r.ReadInt32() };
            if (rules > 3) g.Glory = r.ReadBoolean(); if (rules > 6) { g.Waves = r.ReadByte(); g.Fury = r.ReadByte(); } g.Rules = rules > 8 ? r.ReadByte() : rules;
            if (g.Map > MapType.Inseln || g.PointLimit < 0 || g.Fury >= Furies || g.Rules < 1 || g.Rules > Latest) throw new InvalidDataException("Ungültige Spieleinstellungen");
            for (int i = 0; i < MaxPlayers; i++) g.Slots[i] = Slot.Read(r);
            return g;
        }
        /// <summary>Liest die Startdaten einer Partie: Darin steht jedes Volk fest, und im Überfallmodus bleibt Platz für die Angreifer.</summary>
        public static GameSetup Begun(BinaryReader r, int rules = Latest) { var g = Read(r, rules); if (!g.Settled || g.Raid && g.ActiveCount > MaxDefenders) throw new InvalidDataException("Ungültige Spieleinstellungen"); g.Unite(); return g; }
        public int ActiveCount { get { int n = 0; foreach (var s in Slots) if (s.Type >= SlotType.Human) n++; return n; } }
    }

    public enum Cmd : byte
    {
        Move, AttackMove, Attack, Gather, Build, Assist, Train, Research, CancelQueue, Rally, Stop, Delete, Resign, ToAi, ToHuman, Trade, Ignite,
        /// <summary>In einen Belagerungsturm oder Stollen steigen; alle Insassen aussteigen lassen.</summary>
        Board, Unload,
        /// <summary>Steuern und Rationen: Arg = Stufe 0 bis 3, ohne Ids.</summary>
        Tax, Ration,
        /// <summary>Stellung halten: Arg 1 = ein, 0 = aus. Gebiet bewachen: X, Y = Mitte, Arg = Umkreis in Feldern.</summary>
        Hold, Guard,
        /// <summary>Formation einnehmen: Arg = Ranks. Patrouille zwischen hier und X, Y. Rohstoffe an Verbündete: Arg = Rohstoff, Target = Spieler, X = Menge, ohne Ids.</summary>
        Form, Patrol, Tribute,
        /// <summary>Sturmglocke: Arg 1 = läuten, 0 = Entwarnung, ohne Ids. Überfallmodus: Arg 1 = die nächste Welle darf kommen, 0 = doch nicht, ohne Ids.</summary>
        Bell, Summon,
        /// <summary>Zeichen auf der Karte für die eigene Seite: X, Y = wohin, Target = worauf gezeigt wurde oder 0, ohne Ids. Siehe World.Point.</summary>
        Signal,
        /// <summary>Ab hier gelten die Regeln von Stand Arg, ohne Ids. Kommt vom Gastgeber, wenn eine Partie aus einer älteren Fassung weitergeht, siehe World.Renew.</summary>
        Renew
    }

    public sealed class Command
    {
        public Cmd Type;
        public byte Player;
        public int[] Ids = System.Array.Empty<int>();
        public int X, Y;           // Festkomma; bei Build: Felder
        public int Target;         // Nummer des Ziels; bei Build: gewünschte Schauseite + 1, 0 = wie es sich ergibt; bei Move und AttackMove: Blickrichtung der Truppe am Ziel + 1, 0 = wie sie marschiert
        public byte Arg;           // Kind, Tech oder Index
        public bool Append;        // hinten anstellen, siehe World.Links

        public void Write(BinaryWriter w)
        {
            w.Write((byte)Type); w.Write(Player); w.Write((ushort)Ids.Length);
            foreach (int i in Ids) w.Write(i);
            w.Write(X); w.Write(Y); w.Write(Target); w.Write(Arg); w.Write(Append);
        }
        public static Command Read(BinaryReader r)
        {
            var c = new Command { Type = (Cmd)r.ReadByte(), Player = r.ReadByte() };
            int n = r.ReadUInt16();
            if (c.Type > Cmd.Renew || n > 400) throw new InvalidDataException("Ungültiger Befehl");
            c.Ids = new int[n];
            for (int i = 0; i < n; i++) c.Ids[i] = r.ReadInt32();
            c.X = r.ReadInt32(); c.Y = r.ReadInt32(); c.Target = r.ReadInt32(); c.Arg = r.ReadByte(); c.Append = r.ReadBoolean();
            return c;
        }
        public static void WriteList(BinaryWriter w, List<Command> l) { w.Write((ushort)l.Count); foreach (var c in l) c.Write(w); }
        public static List<Command> ReadList(BinaryReader r)
        {
            int n = r.ReadUInt16();
            var l = new List<Command>();
            for (int i = 0; i < n; i++) l.Add(Read(r));
            return l;
        }
    }

    public static class FMath
    {
        /// <summary>Richtung eines Vektors: 0 = +x, 256 = +y, 512 = −x, 768 = −y; auf rund ein Viertelgrad genau.</summary>
        public static int Angle(int dx, int dy)
        {
            if (dx == 0 && dy == 0) return 0; long ax = System.Math.Abs((long)dx), ay = System.Math.Abs((long)dy), r = System.Math.Min(ax, ay) * 1024 / System.Math.Max(ax, ay);
            int a = (int)((128 * r + r * (1024 - r) * 89 / 2048 + 512) >> 10); if (ay > ax) a = 256 - a; if (dx < 0) a = 512 - a; if (dy < 0) a = 1024 - a; return a & 1023;
        }
        /// <summary>Kürzeste Drehung von a nach b, −512 bis 511.</summary>
        public static int Turn(int a, int b) => ((b - a + 512) & 1023) - 512;
        /// <summary>Sinus mal 1024 eines Winkels von 0 bis 1023, nach Bhaskara auf zwei Tausendstel genau.</summary>
        public static int Sin(int a) { a &= 1023; int x = a & 511, q = x * (512 - x), v = (int)(16384L * q / (5 * 512 * 512 - 4 * q)); return a >= 512 ? -v : v; }
        public static int Cos(int a) => Sin(a + 256);
        public static int Sqrt(long v)
        {
            if (v <= 0) return 0;
            long r = 0, bit = 1L << 62;
            while (bit > v) bit >>= 2;
            while (bit != 0)
            {
                if (v >= r + bit) { v -= r + bit; r = (r >> 1) + bit; } else r >>= 1;
                bit >>= 2;
            }
            return (int)r;
        }
        public static int Dist(int ax, int ay, int bx, int by) { long dx = ax - bx, dy = ay - by; return Sqrt(dx * dx + dy * dy); }
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
    }

    public sealed class Rng
    {
        public uint State;
        public Rng(uint seed) { State = seed * 2654435761u ^ 0x9E3779B9u; if (State == 0) State = 1; }
        public uint Next() { State ^= State << 13; State ^= State >> 17; State ^= State << 5; return State; }
        public int Range(int a, int b) => a + (int)(Next() % (uint)(b - a));
    }
}
