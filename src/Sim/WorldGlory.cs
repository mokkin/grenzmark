using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Reliquien und Wunder: Heilkundige tragen Reliquien ins Kloster, dort bringen sie Silber und heben die Stimmung.
    /// Wer alle hat oder ein Wunder vollendet, gewinnt nach einer Frist, die jeder auf der Karte sieht. Ab den Regeln 4.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>So lange muss ein Wunder stehen, so lange müssen alle Reliquien in Klöstern einer Seite ruhen (sechs und acht Minuten).</summary>
        public const int WonderTicks = 6 * 1200, RelicTicks = 8 * 1200;
        /// <summary>Wirkung auf die Stimmung: je Reliquie, höchstens; eigenes Wunder.</summary>
        public const int RelicMood = 3, RelicMoodMax = 9, WonderMood = 8;
        /// <summary>Silber je Reliquie und Minute.</summary>
        public const int RelicSilver = 30;
        public readonly List<Entity> Relics = new List<Entity>();
        /// <summary>Seite, die gerade alle Reliquien hütet, und der Tick, an dem sie damit gewinnt.</summary>
        public int RelicTeam = -1, RelicTerm;
        public Triumph WonBy;

        // ------------------------------------------------------------ Was dieser Stand der Regeln anbietet
        static readonly Kind[] onlySettlers = { Kind.Settler }, nobody = Array.Empty<Kind>();
        static readonly Tech[] onlyEras = { Tech.Era2, Tech.Era3, Tech.Era4 }, oldRites = { Tech.Herbs, Tech.Pilgrims };
        /// <summary>Bis zu den Regeln 3 endete die Forschung mit der Takelage.</summary>
        static readonly Tech[][] early = Early();
        static Tech[][] Early() { var l = new Tech[256][]; foreach (var d in Defs.All) l[(int)d.Kind] = Array.FindAll(d.Techs, t => t < Tech.Caravan); return l; }
        /// <summary>Was dieses Gebäude ausbildet und erforscht. Seit es Klöster gibt, kommen Heilkundige und Kräuterkunde von dort statt aus der Markthalle.</summary>
        public Kind[] TrainsOf(Kind k) => Setup.Rules > 3 ? k == Kind.Hall ? onlySettlers : Defs.Get(k).Trains : k == Kind.Market ? nobody : Defs.Get(k).Trains;
        public Tech[] TechsOf(Kind k) => Setup.Rules > 3 ? k == Kind.Hall ? onlyEras : k == Kind.Abbey && Setup.Rules < 7 ? oldRites : Defs.Get(k).Techs : early[(int)k];
        /// <summary>Kann ein Spieler mit diesem Gebäude noch einmal auf die Beine kommen?</summary>
        bool Musters(Entity b) => b.Kind != Kind.Market && b.Kind != Kind.Abbey && TrainsOf(b.Kind).Length > 0;
        /// <summary>Gibt es dieses Gebäude in dieser Partie überhaupt?</summary>
        public bool Offers(Kind k) => k != Kind.Abbey && k != Kind.Wonder || Setup.Rules > 3 && (k != Kind.Wonder || Setup.Glory);
        /// <summary>Wunder des Spielers, fertig oder im Bau; jeder baut höchstens eins zur gleichen Zeit.</summary>
        public Entity WonderOf(int player) { if (Setup.Rules > 3) foreach (var b in Buildings) if (b.Kind == Kind.Wonder && b.Owner == player && !b.Dead) return b; return null; }

        // ------------------------------------------------------------ Reliquien
        internal Entity AddRelic(int tx, int ty) { var r = NewEntity(Kind.Relic, -1, tx * One + 512, ty * One + 512); r.TX = tx; r.TY = ty; Relics.Add(r); return r; }
        bool RelicOn(int tx, int ty) { foreach (var r in Relics) if (r.Inside == 0 && r.TX == tx && r.TY == ty) return true; return false; }
        /// <summary>So viele Reliquien ruhen in diesem Kloster.</summary>
        public int RelicsIn(Entity abbey) { int n = 0; foreach (var r in Relics) if (r.Inside == abbey.Id) n++; return n; }
        /// <summary>So viele Reliquien ruhen in den Klöstern dieses Spielers.</summary>
        public int RelicsOf(int player) { int n = 0; foreach (var r in Relics) if (r.Inside != 0 && Get(r.Inside) is Entity b && b.IsBuilding && b.Owner == player) n++; return n; }
        /// <summary>Wirkung von Reliquien und Wunder auf die Stimmung.</summary>
        int FaithOf(int player) { if (Setup.Rules < 4) return 0; var w = WonderOf(player); return Math.Min(RelicMoodMax, RelicMood * RelicsOf(player)) + (w != null && w.Built ? WonderMood : 0); }
        /// <summary>Spenden der Pilger je Sekunde, in 120steln Silber.</summary>
        int AlmsOf(Player p) => Relics.Count == 0 ? 0 : RelicsOf(p.Id) * RelicSilver * 2 * (p.Has(Tech.Pilgrims) ? 150 : 100) / 100;

        /// <summary>Der Nächste, der die Hände frei hat, holt die Reliquie; die anderen machen weiter wie bisher.</summary>
        void SendFor(List<Entity> group, Entity relic)
        {
            if (relic.Inside != 0) return; Entity best = null; int bd = int.MaxValue;
            foreach (var e in group) if (e.Kind == Kind.Healer && e.Relic == 0) { int d = FMath.Dist(e.X, e.Y, relic.X, relic.Y); if (d < bd) { bd = d; best = e; } }
            if (best != null) SetOrder(best, Order.Fetch, relic.Id, relic.X, relic.Y);
        }
        void StepFetch(Entity e)
        {
            var r = Get(e.Target); if (r == null || r.Inside != 0 || e.Relic != 0) { SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            if (FMath.Dist(e.X, e.Y, r.X, r.Y) > 760 || e.Up) { if (Walk(e, r.TX, r.TY, r.TX, r.TY, 0, r.X, r.Y, 0) && !e.PathComplete && ++e.Fails > 40) SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            e.Relic = r.Id; r.Inside = e.Id; r.Term = 1; Raise(Ev.Relic, e.X, e.Y, e.Owner, Kind.Healer, Players[e.Owner].Name + " hat eine Reliquie aufgenommen.");
            var home = AbbeyFor(e); if (home != null) SetOrder(e, Order.Enshrine, home.Id, home.X, home.Y); else SetOrder(e, Order.Idle, 0, e.X, e.Y);
        }
        /// <summary>Nächstes erreichbares Kloster, möglichst ein eigenes, sonst das eines Verbündeten.</summary>
        internal Entity AbbeyFor(Entity e)
        {
            Entity best = null; int bd = int.MaxValue;
            foreach (var b in Buildings)
            {
                if (b.Kind != Kind.Abbey || !b.Built || b.Dead || TeamOf(b.Owner) != TeamOf(e.Owner) || Nautical && b.Isle != IsleOf(e)) continue;
                int d = DistTo(e.X, e.Y, b) + (b.Owner == e.Owner ? 0 : 1000 * One); if (d < bd) { bd = d; best = b; }
            }
            return best;
        }
        void StepEnshrine(Entity e)
        {
            var r = Get(e.Relic); if (r == null) { e.Relic = 0; SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            var b = Get(e.Target); if (b == null || b.Dead || !b.Built || b.Kind != Kind.Abbey) { b = AbbeyFor(e); if (b == null) SetOrder(e, Order.Idle, 0, e.X, e.Y); else SetOrder(e, Order.Enshrine, b.Id, b.X, b.Y); return; }
            if (DistTo(e.X, e.Y, b) > TouchRange) { if (Approach(e, b) && !e.PathComplete && ++e.Fails > 40) SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            e.Relic = 0; r.Inside = b.Id; Keep(r, b); SetOrder(e, Order.Idle, 0, e.X, e.Y);
            Raise(Ev.Relic, b.X, b.Y, b.Owner, Kind.Abbey, Players[b.Owner].Name + " verwahrt eine Reliquie im Kloster.");
        }
        static void Keep(Entity r, Entity by) { r.X = r.PX = by.X; r.Y = r.PY = by.Y; r.TX = by.X >> 10; r.TY = by.Y >> 10; }
        /// <summary>Legt eine Reliquie auf dem nächsten freien Feld ab; auf See treibt sie an Land.</summary>
        void LayDown(Entity r, int x, int y)
        {
            r.Inside = 0; int cx = FMath.Clamp(x >> 10, 0, Size - 1), cy = FMath.Clamp(y >> 10, 0, Size - 1);
            for (int d = 0; d < Size; d++)
            {
                long best = long.MaxValue; int fx = 0, fy = 0;
                for (int b = cy - d; b <= cy + d; b++) for (int a = cx - d; a <= cx + d; a++)
                    {
                        if (Math.Max(Math.Abs(a - cx), Math.Abs(b - cy)) != d || !Paths.Passable(a, b, -1) || RelicOn(a, b) || Landlocked(a, b)) continue;
                        long dx = a * One + 512 - x, dy = b * One + 512 - y, l = dx * dx + dy * dy; if (l < best) { best = l; fx = a; fy = b; }
                    }
                if (best == long.MaxValue) continue;
                bool here = fx == x >> 10 && fy == y >> 10; r.TX = fx; r.TY = fy; r.X = r.PX = here ? x : fx * One + 512; r.Y = r.PY = here ? y : fy * One + 512; return;
            }
        }
        /// <summary>Winzige Lücke zwischen Bäumen oder Mauern, aus der niemand etwas holen könnte.</summary>
        bool Landlocked(int tx, int ty) { int id = region == null ? 0 : region[ty * Size + tx]; return id != 0 && regionSize[id] < 12; }
        /// <summary>Wer eine Reliquie trägt, verliert sie; ein Kloster gibt alle frei.</summary>
        void Yield(Entity e)
        {
            if (e.Relic != 0) { var r = Get(e.Relic); e.Relic = 0; if (r != null) LayDown(r, e.X, e.Y); Raise(Ev.Relic, e.X, e.Y, e.Owner, Kind.Relic, "Eine Reliquie von " + Players[e.Owner].Name + " liegt am Boden."); }
            if (e.Kind != Kind.Abbey) return; bool any = false; Doorstep(e, out int x, out int y); x = (e.X * 2 + x) / 3; y = (e.Y * 2 + y) / 3;
            foreach (var r in Relics) if (r.Inside == e.Id) { any = true; LayDown(r, x, y); }
            if (any) Raise(Ev.Relic, e.X, e.Y, e.Owner, Kind.Relic, "Die Reliquien aus dem Kloster von " + Players[e.Owner].Name + " liegen frei.");
        }

        // ------------------------------------------------------------ Fristen
        static readonly int[] notice = { 3600, 1200, 600, 200 };
        void StepGlory()
        {
            foreach (var r in Relics) if (r.Inside != 0) { var by = Get(r.Inside); if (by == null) LayDown(r, r.X, r.Y); else Keep(r, by); }
            if (Tick % 20 != 0 || !Setup.Glory || Over) return;
            foreach (var b in Buildings)
            {
                if (b.Kind != Kind.Wonder || !b.Built || b.Dead) continue; int left = b.Term - Tick;
                if (left <= 0) { Win(TeamOf(b.Owner), Triumph.Wonder); return; }
                Remind(left, b.X, b.Y, b.Owner, Kind.Wonder);
            }
            int team = -1; Entity seat = null;
            foreach (var r in Relics) { var b = Get(r.Inside); int t = b != null && b.IsBuilding ? TeamOf(b.Owner) : -1; if (t < 0 || team >= 0 && t != team) { team = -1; break; } team = t; seat = b; }
            if (Relics.Count < 3) team = -1;
            if (team != RelicTeam)
            {
                if (RelicTeam >= 0) Raise(Ev.Glory, 0, 0, -1, Kind.Relic, "Die Frist der Reliquien ist gebrochen.");
                RelicTeam = team; RelicTerm = Tick + RelicTicks;
                if (team >= 0) Raise(Ev.Glory, seat.X, seat.Y, seat.Owner, Kind.Relic, SideOf(team, seat.Owner) + " alle Reliquien und gewinnt in acht Minuten.");
            }
            else if (team >= 0) { int left = RelicTerm - Tick; if (left <= 0) Win(team, Triumph.Relics); else Remind(left, seat.X, seat.Y, seat.Owner, Kind.Relic); }
        }
        /// <summary>„Anna hütet“ oder, bei Verbündeten, „Die Seite von Anna hütet“.</summary>
        string SideOf(int team, int owner) { int n = 0; foreach (var p in Players) if (p.Active && p.Team == team) n++; return (n > 1 ? "Die Seite von " : "") + Players[owner].Name + " hütet"; }
        void Remind(int left, int x, int y, int owner, Kind what)
        {
            foreach (int at in notice) if (left == at || left < at && left + 20 > at) { string rest = at >= 1200 ? at / 1200 + (at == 1200 ? " Minute" : " Minuten") : at / 20 + " Sekunden"; Raise(Ev.Glory, x, y, owner, what, what == Kind.Wonder ? $"Noch {rest}, dann entscheidet das Wunder von {Players[owner].Name}." : $"Noch {rest}, dann entscheiden die Reliquien."); }
        }
        void Win(int team, Triumph how) { WinnerTeam = team; WonBy = how; }
        /// <summary>Das Wunder ist vollendet: Ab jetzt läuft die Frist.</summary>
        void Crown(Entity b) { b.Term = Tick + WonderTicks; Raise(Ev.WonderDone, b.X, b.Y, b.Owner, Kind.Wonder, $"{Players[b.Owner].Name} hat ein Wunder vollendet: {Defs.WonderNames[(int)Players[b.Owner].Faction]}. Steht es in sechs Minuten noch, ist die Partie entschieden."); }
    }
}
