using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Wachtürme und Festen als Teil der Mauer, ab den Regeln 9. Oben führt an jeder Seite, an der ein Wehrgang liegt, eine Tür hinaus, unten eine einzige, und zwar zum Hof; dazwischen liegt eine Treppe.
    /// So läuft der Wehrgang durch sie hindurch, und die Besatzung kommt auch von der Mauer hinein und auf sie hinaus. Fremden bleiben sie verschlossen.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Ticks für die Treppe im Turm.</summary>
        public const int SpiralTicks = 20;
        static int[] DX => Pathfinder.DX; static int[] DY => Pathfinder.DY;
        /// <summary>Bauten, durch die der Wehrgang führt.</summary>
        public static bool Keeps(Kind k) => k == Kind.Tower || k == Kind.Fortress;
        /// <summary>Schließt an diesen Turm ein Wehrgang an?</summary>
        public static bool Tied(Entity b) => b.Door > -2;

        /// <summary>Was die Wegsuche über ein Feld im Turm wissen muss: wem er gehört und ob hier unten die Tür liegt. Bei der Feste ist sie zwei Felder breit.</summary>
        byte Inner(Entity b, int x, int y)
        {
            int d = b.Door, n = b.Size - 1, off = d == 0 || d == 1 ? y - b.TY : x - b.TX; bool here = d >= 0 && (n == 0 || (d == 0 ? x == b.TX + n : d == 1 ? x == b.TX : d == 2 ? y == b.TY + n : y == b.TY) && off > 0 && off < n);
            return Pathfinder.KeepOf(TeamOf(b.Owner), here ? d : -1);
        }
        /// <summary>Ist vor der Mitte dieser Seite Platz zum Gehen?</summary>
        bool Clear(Entity b, int d)
        {
            int team = TeamOf(b.Owner), n = b.Size; if (n == 1) return Paths.Passable(b.TX + DX[d], b.TY + DY[d], team);
            for (int i = 1; i < n - 1; i++) { var (x, y) = Beside(b, d, i); if (Paths.Passable(x, y, team)) return true; } return false;
        }
        /// <summary>Feld neben dem Bauwerk: Seite und wie weit daran entlang.</summary>
        static (int, int) Beside(Entity b, int d, int i) => (d == 0 ? b.TX + b.Size : d == 1 ? b.TX - 1 : b.TX + i, d == 2 ? b.TY + b.Size : d == 3 ? b.TY - 1 : b.TY + i);

        /// <summary>Sucht die Seite, an der unten die Tür liegt. Läuft einmal je Sekunde: Mauern, Häuser und Bäume ringsum kommen und gehen.</summary>
        void Hang(Entity b) { int door = DoorOf(b); if (door != b.Door) { b.Door = door; SetBlock(b); } }
        /// <summary>Türseite dieses Bauwerks, auch eines, das erst geplant ist: -2 frei stehend, -1 in der Mauer ohne Platz zum Hof, sonst die Richtung.</summary>
        public int DoorOf(Entity b)
        {
            int n = b.Size, door = -2; for (int d = 0; d < 4 && door == -2; d++) for (int i = 0; i < n; i++) { var (x, y) = Beside(b, d, i); if (Paths.Deck(x, y) == 1) { door = -1; break; } }
            if (door == -1)
            {
                Yard(b); long best = 0;
                for (int d = 0; d < (n == 1 ? 8 : 4); d++)
                {
                    // Übereck nur in der Mauerecke, wo zu beiden Seiten etwas anschließt
                    if (!Clear(b, d) || d > 3 && (Clear(b, DX[d] > 0 ? 0 : 1) || Clear(b, DY[d] > 0 ? 2 : 3))) continue;
                    long s = d == b.Wish ? long.MaxValue : (long)(b.HomeX - b.X) * DX[d] + (long)(b.HomeY - b.Y) * DY[d]; if (s > best) { best = s; door = d; }
                }
            }
            return door;
        }
        /// <summary>Wo ist innen? Die Mitte der eigenen Häuser im Umkreis, sonst der Startplatz; steht danach in HomeX, HomeY.</summary>
        void Yard(Entity b)
        {
            long x = 0, y = 0; int n = 0;
            foreach (var o in Buildings) if (!o.Dead && o.Owner == b.Owner && !o.Def.Deck && !o.Def.Work && !o.Def.Tilled && !Rampart(o.Kind) && !Keeps(o.Kind) && Math.Abs(o.TX - b.TX) < 15 && Math.Abs(o.TY - b.TY) < 15) { x += o.X; y += o.Y; n++; }
            var p = Players[b.Owner]; b.HomeX = n > 0 ? (int)(x / n) : p.StartX * One + 512; b.HomeY = n > 0 ? (int)(y / n) : p.StartY * One + 512;
        }
        /// <summary>Richtung, in die man das Bauwerk unten verlässt.</summary>
        void Outward(Entity b, out int dx, out int dy)
        {
            if (b.Door >= 0) { dx = DX[b.Door]; dy = DY[b.Door]; return; }
            int d = b.Door == -1 ? Toward(b.X, b.Y, b.HomeX, b.HomeY) : b.Facing; dx = SX[d]; dy = SY[d];
        }

        // ------------------------------------------------------------ Unterwegs
        /// <summary>Die Treppe im Turm: unten durch die Tür hinein, drinnen hinauf und oben hinaus, oder umgekehrt. true, sobald er oben ist.</summary>
        bool Spiral(Entity e, int x, int y, bool up)
        {
            int cx = e.X >> 10, cy = e.Y >> 10; if (!up) { x = cx * One + 512; y = cy * One + 512; }
            else if (x >> 10 != cx && y >> 10 != cy)
            {
                // Übereck stoßen beiderseits Mauern an: genau durch die Ecke, ohne eine von ihnen zu streifen
                int sx = x > e.X ? 1 : -1, sy = y > e.Y ? 1 : -1, bx = Math.Max(x >> 10, cx) * One, by = Math.Max(y >> 10, cy) * One; const int Slit = 40; e.Working = true;
                if (e.X != bx - sx * Slit || e.Y != by - sy * Slit) { Glide(e, bx - sx * Slit, by - sy * Slit, SpeedOf(e)); return false; } e.X = bx + sx * Slit; e.Y = by + sy * Slit; e.Moving = true; return false;
            }
            if (e.X != x || e.Y != y) { Glide(e, x, y, SpeedOf(e)); if (e.X != x || e.Y != y) return false; }
            // Hinab läuft der Zähler von selbst zurück, und erst unten geht es weiter
            if (!up) { e.Up = false; e.Climb = 2 * SpiralTicks; return false; }
            if (++e.Climb < SpiralTicks) return false; e.Climb = 0; e.Up = true; return true;
        }
        /// <summary>Steht unten im Turm: Wer unterwegs ist, geht weiter, alle anderen treten durch die Tür hinaus. false, wenn er weitergehen soll.</summary>
        bool Doorway(Entity e, int tx, int ty)
        {
            if (e.Path != null && e.PathPos < e.Path.Count && e.Order != Order.Idle && e.Order != Order.Attack) return false; var b = Get(Occ[ty * Size + tx]); if (b == null) return false;
            int x = tx, y = ty; if (b.Door >= 0 && Paths.Passable(tx + DX[b.Door], ty + DY[b.Door], TeamOf(e.Owner))) { x += DX[b.Door]; y += DY[b.Door]; } else if (!FindFree(b.TX, b.TY, b.Size, e.X, e.Y, TeamOf(e.Owner), out x, out y)) return false;
            e.Path = null; MoveTo(e, x * One + 512, y * One + 512); return true;
        }
        /// <summary>Niemand bleibt mitten im Turm stehen: Wer dort haltmacht, gehört zur Besatzung. Ist kein Platz mehr, tritt er hinaus auf den Wehrgang, sonst vor die Tür.</summary>
        void Linger(Entity e)
        {
            var b = Get(Occ[(e.Y >> 10) * Size + (e.X >> 10)]); if (b == null) return; if (Boards(e, b) && Room(b) > 0) { Enter(e, b); return; }
            if (Gallery(b, e.X >> 10, e.Y >> 10, out _, out _, out int x, out int y)) { SetOrder(e, Order.Move, 0, x * One + 512, y * One + 512); return; }
            Outward(b, out int dx, out int dy); if (FindFree(b.TX, b.TY, b.Size, b.X + dx * 4 * One, b.Y + dy * 4 * One, TeamOf(e.Owner), out x, out y)) SetOrder(e, Order.Move, 0, x * One + 512, y * One + 512);
        }

        // ------------------------------------------------------------ Hinein und hinaus
        /// <summary>Wer in einen Turm will, der noch gebaut wird, wartet davor, bis er fertig ist.</summary>
        public bool Awaits(Entity e, Entity b) => Rules > 8 && b != null && !b.Dead && !b.Built && Manned(b.Kind) && b.Crew != null && e.Inside == 0 && (b.Owner == e.Owner || Shares(b, e.Owner)) && Suits(e, b);
        /// <summary>Hinein: von unten, sobald er davorsteht, vom Wehrgang aus durch die Tür oben. Was kürzer ist, findet die Wegsuche heraus.</summary>
        void StepIn(Entity e, Entity b)
        {
            if (!e.Up && e.Climb == 0 && DistTo(e.X, e.Y, b) <= TouchRange)
            {
                if (b.Built) Enter(e, b); else { e.Path = null; if (e.IsMilitary && (Tick + e.Id) % 8 == 0) Engage(e, false); } return;
            }
            if (!Walk(e, b.TX, b.TY, b.TX + b.Size - 1, b.TY + b.Size - 1, 1, -1, -1, 2)) return;
            if (e.Up && b.Built && Occ[(e.Y >> 10) * Size + (e.X >> 10)] == b.Id) Enter(e, b); else if (!e.PathComplete && ++e.Fails > 60) SetOrder(e, Order.Idle, 0, e.X, e.Y);
        }
        /// <summary>Das Feld des Wehrgangs (gx, gy), das an dieses Bauwerk anschließt und dem gewünschten Punkt am nächsten liegt, und das Feld dahinter im Turm (ix, iy).</summary>
        bool Gallery(Entity b, int tx, int ty, out int ix, out int iy, out int gx, out int gy)
        {
            long best = long.MaxValue; ix = iy = gx = gy = -1;
            for (int d = 0; d < 4; d++) for (int i = 0; i < b.Size; i++)
                {
                    var (x, y) = Beside(b, d, i); if (Paths.Deck(x, y) != 1) continue; long q = (long)(x - tx) * (x - tx) + (long)(y - ty) * (y - ty) + (Portal(x, y) ? 1 : 0); if (q < best) { best = q; gx = x; gy = y; ix = x - SX[d]; iy = y - SY[d]; }
                }
            return gx >= 0;
        }
        /// <summary>Kommt die Besatzung von hier auf einen Wehrgang hinaus?</summary>
        public bool Sallies(Entity b) => Rules > 8 && Keeps(b.Kind) && b.Built && Tied(b);
        /// <summary>Merkt sich, wo auf dem Wehrgang die Besatzung stehen soll: an der gewünschten Stelle, sonst gleich neben dem Turm.</summary>
        bool Aloft(Entity b, int x, int y)
        {
            x >>= 10; y >>= 10; if (!Gallery(b, b.X >> 10, b.Y >> 10, out _, out _, out int gx, out int gy)) return false;
            if (Paths.Deck(x, y) == 1) { gx = x; gy = y; } b.SpotX = gx; b.SpotY = gy; return true;
        }
        /// <summary>Einer tritt oben auf den Wehrgang hinaus und geht an seinen Platz. false, wenn dort keiner mehr anschließt.</summary>
        bool StepUp(Entity b, Entity u)
        {
            if (ClimbOf(u) == Climb.None || Paths.Deck(b.SpotX, b.SpotY) != 1 || !Gallery(b, b.SpotX, b.SpotY, out int ix, out int iy, out _, out _)) return false;
            b.Crew.Remove(u); Leave(u, ix * One + 512, iy * One + 512, true); var spots = DeckSpots(b.SpotX, b.SpotY, b.Crew.Count + 1, TeamOf(u.Owner)); var (x, y) = spots[b.Crew.Count % spots.Count]; SetOrder(u, Order.Move, 0, x * One + 512, y * One + 512); return true;
        }

        // ------------------------------------------------------------ In die Mauer gesetzt
        /// <summary>Was sich in eine Mauer setzen lässt, die schon steht.</summary>
        public static bool Inserts(Kind k) => Keeps(k) || k == Kind.Gate || k == Kind.Bastion || k == Kind.Cauldron;
        /// <summary>
        /// Darf der Bau hier an die Stelle eigener Mauern und Palisaden treten? Sie gehen in ihm auf; bis er fertig ist, trägt die alte Mauer weiter den Wehrgang.
        /// Eine Mauer ersetzt auch Palisaden. Wo eine Treppe anlehnt, geht es nur, wenn sie danach noch irgendwohin führt, also nicht mit Turm oder Feste.
        /// </summary>
        public bool Recasts(int player, Kind k, int tx, int ty)
        {
            if (Rules < 9 || !Inserts(k) && k != Kind.Wall) return false; int s = Defs.Get(k).Size, old = 0; if (Hallowed(tx, ty, s)) return false;
            for (int y = ty; y < ty + s; y++) for (int x = tx; x < tx + s; x++)
                {
                    if (!InMap(x, y) || Ground[y * Size + x] == Sim.Ground.Water) return false; int id = Occ[y * Size + x]; if (id == 0) continue;
                    var o = Get(id); if (o == null || o.Owner != player || o.Kind != Kind.Palisade && (o.Kind != Kind.Wall || k == Kind.Wall) || Keeps(k) && Leans(x, y)) return false; old++;
                }
            return old > 0;
        }
        /// <summary>Führt eine Treppe auf dieses Feld hinauf?</summary>
        public bool Leans(int tx, int ty) { for (int d = 0; d < 4; d++) { int x = tx - SX[d], y = ty - SY[d]; if (InMap(x, y) && Get(Occ[y * Size + x]) is Entity o && o.Kind == Kind.Stair && o.Facing == d) return true; } return false; }
        /// <summary>Nimmt die alten Mauerstücke vom Platz, den Wehrgang aber noch nicht. Liefert, wie viel sie noch aushielten: So fest steht der Neubau von Anfang an.</summary>
        int Absorb(Kind k, int tx, int ty)
        {
            int s = Defs.Get(k).Size, firm = int.MaxValue; if (Rules < 9 || k != Kind.Wall && !Inserts(k)) return 0;
            for (int y = ty; y < ty + s; y++) for (int x = tx; x < tx + s; x++) if (Get(Occ[y * Size + x]) is Entity o) { if (!o.Built) Refund(o); firm = Math.Min(firm, o.Hp); o.Dead = true; Occ[y * Size + x] = 0; }
            return firm == int.MaxValue ? 0 : firm;
        }
        /// <summary>Was für den unfertigen Rest eines Gebäudes schon bezahlt war, kommt zurück.</summary>
        void Refund(Entity b) => Pay(b.Owner, CostOf(b.Owner, b.Kind).Percent(100 - 100 * b.Progress / Math.Max(1, b.Def.BuildTicks)), 1);
        /// <summary>Ein Neubau in der Mauer wird aufgegeben, bevor er fertig ist: Die Mauer darunter steht noch. false, wenn da keine war.</summary>
        bool Restore(Entity b)
        {
            if (Rules < 9 || b.Built || !b.IsBuilding) return false; var old = new List<(int, int)>(); for (int y = b.TY; y < b.TY + b.Size; y++) for (int x = b.TX; x < b.TX + b.Size; x++) if (Deck[y * Size + x] == 1) old.Add((x, y)); if (old.Count == 0) return false;
            b.Dead = true; Clear(b); foreach (var (x, y) in old) { var w = AddBuilding(Kind.Wall, b.Owner, x, y, true); w.Hp = Math.Min(w.MaxHp, b.Hp); } return true;
        }

        /// <summary>Führt zu diesem Stück Mauer irgendwo eine Treppe, ein Turm oder ein angelegter Belagerungsturm hinauf?</summary>
        public bool Ascends(int tx, int ty, int team)
        {
            var l = new List<(int, int)> { (tx, ty) }; var seen = new HashSet<int> { ty * Size + tx };
            for (int i = 0; i < l.Count; i++)
            {
                var (x, y) = l[i]; if (Paths.Indoors(x, y) && Get(Occ[y * Size + x]) is Entity b && b.Door >= 0) return true;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + SX[d], ny = y + SY[d], k = Paths.Deck(nx, ny); if (k == 2 + (d ^ 1) || Paths.Ramp(nx, ny, d ^ 1, team)) return true;
                    if ((k == 1 || Paths.Indoors(nx, ny) && Paths.Treads(nx, ny, team)) && seen.Add(ny * Size + nx)) l.Add((nx, ny));
                }
            }
            return false;
        }

        // ------------------------------------------------------------ Ältere Partien
        /// <summary>
        /// Hebt eine laufende Partie auf neuere Regeln: Wer einen alten Spielstand fortsetzt, bekommt alles, was seither dazukam. Aufzeichnungen laufen nach ihren eigenen Regeln,
        /// denn dort steht dieser Befehl nur, wenn er auch gespielt wurde.
        /// </summary>
        void Renew(int to)
        {
            if (to <= Rules || to > GameSetup.Latest) return; Rules = to;
            foreach (var b in Buildings)
            {
                if (b.Dead) continue; if (b.Crew == null && b.Def.Crew > 0) b.Crew = new List<Entity>();
                if (b.Queue == null && TrainsOf(b.Kind).Length + TechsOf(b.Kind).Length > 0) b.Queue = new List<QueueItem>(); if (Keeps(b.Kind)) { b.Wish = -1; SetBlock(b); }     // bisher stand hier immer eine Schauseite, auch wenn niemand eine gewählt hatte
            }
        }
    }
}
