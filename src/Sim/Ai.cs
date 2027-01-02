using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Computergegner. Läuft als Teil der Simulation auf jedem Rechner identisch, spielt mit denselben Befehlen und Preisen wie Menschen.</summary>
    sealed partial class Ai
    {
        const int One = Defs.One;
        public readonly Player P;
        Skill S => Skill.Of(P.AiLevel);
        readonly World w;
        int wave = 0, nextAttack, trainTurn;
        bool attacking;
        int attackTarget;

        public Ai(World world, Player p) { w = world; P = p; }

        readonly List<Entity> workers = new List<Entity>(), army = new List<Entity>(), mine = new List<Entity>();

        public void Think()
        {
            int interval = S.Interval;
            if ((w.Tick + P.Id * 5) % interval != 0) return;
            workers.Clear(); army.Clear(); mine.Clear(); boats.Clear(); ferries.Clear(); fleet.Clear(); away.Clear(); bearers.Clear(); carts.Clear(); aboard = 0; isle = w.IsleAt(P.StartX, P.StartY);
            // Wer in einem Turm oder Stollen steckt, zählt zum Heer, nimmt aber keine Befehle an
            foreach (var u in w.Units) if (u.Owner == P.Id && !u.Dead) { if (u.Kind == Kind.Settler) { if (u.Order != Order.Leave) workers.Add(u); } else if (u.IsShip) Afloat(u); else if (u.Kind != Kind.Scout && u.Kind != Kind.Lord && !Aloof(u)) { if (Naval && w.IsleOf(u) != isle) { away.Add(u); continue; } army.Add(u); if (u.Crew != null) army.AddRange(u.Crew); } }
            indoors = 0; bool late = w.Rules > 6;
            foreach (var b in w.Buildings) if (b.Owner == P.Id && !b.Dead) { mine.Add(b); if (b.Crew != null) if (!late) army.AddRange(b.Crew); else foreach (var c in b.Crew) if (c.Kind == Kind.Settler) indoors += c.Owner == P.Id ? 1 : 0; else if (c.Owner == P.Id && c.Kind != Kind.Lord) army.Add(c); }
            if (P.Alarm) w.Execute(new Command { Type = Cmd.Bell, Player = (byte)P.Id, Ids = new int[0] });      // Hier hat vorher ein Mensch geläutet; der Computer bringt seine Leute selbst in Sicherheit
            if (Raid) { Omens(); Heed(); Defend(); return; }
            Watch(); Omens(); Heed();
            if (S.Clever) Scan();
            Economy();
            Govern();
            Save();
            Construct();
            Castle();
            Military();
            Devotion();
            Trade();
            Aid();
            Seafaring();
            Scout();
        }

        /// <summary>Siedler, die gerade in der Halle oder einem Turm Schutz suchen.</summary>
        int indoors;
        /// <summary>Stärkstes feindliches Heer in Köpfen; Siedler, die gerade vor Angreifern in Deckung gehen, samt Ende der Flucht.</summary>
        int foes; readonly Dictionary<int, int> hiding = new Dictionary<int, int>(); readonly int[] tally = new int[GameSetup.MaxPlayers];
        /// <summary>Nur kluge Gegner: kennen die Stärke der anderen und bringen bedrohte Siedler zur Halle in Sicherheit.</summary>
        void Scan()
        {
            Array.Clear(tally, 0, tally.Length); foes = 0; var raiders = new List<Entity>(); var hall = First(Kind.Hall);
            foreach (var u in w.Units)
            {
                if (u.Dead || !u.IsMilitary || u.IsShip || u.Kind == Kind.Scout || !w.Hostile(P.Id, u.Owner)) continue; tally[u.Owner] += u.Def.Pop + (u.Crew == null ? 0 : u.Crew.Count); foes = Math.Max(foes, tally[u.Owner]);
                // Vor Geschützen ohne Geleit läuft niemand davon, die nehmen sich die Siedler vor
                if (hall != null && FMath.Dist(u.X, u.Y, hall.X, hall.Y) < 26 * One && (w.Rules < 3 || (u.Def.Tags & Tag.Siege) == 0)) raiders.Add(u);
            }
            if (raiders.Count == 0 || hall == null) return;
            foreach (var u in workers)
            {
                if (hiding.TryGetValue(u.Id, out int until) && until > w.Tick) continue; Entity near = null; int nd = 5 * One; foreach (var r in raiders) { int d = FMath.Dist(u.X, u.Y, r.X, r.Y); if (d < nd) { nd = d; near = r; } }
                if (near == null) continue;
                // Hinter die Halle, vom Angreifer aus gesehen
                int dx = hall.X - near.X, dy = hall.Y - near.Y, l = Math.Max(1, FMath.Dist(0, 0, dx, dy)); hiding[u.Id] = w.Tick + 200;
                Do(Cmd.Move, u, 0, hall.X + (int)((long)dx * 4 * One / l), hall.Y + (int)((long)dy * 4 * One / l));
            }
        }
        bool Hiding(Entity u) => u.Fled || (S.Clever || Raid) && hiding.TryGetValue(u.Id, out int until) && until > w.Tick;

        void Do(Cmd t, Entity e, int target = 0, int x = 0, int y = 0, byte arg = 0) =>
            w.Execute(new Command { Type = t, Player = (byte)P.Id, Ids = new[] { e.Id }, Target = target, X = x, Y = y, Arg = arg });

        int Count(Kind k, bool builtOnly = false) { int n = 0; foreach (var b in mine) if (b.Kind == k && (b.Built || !builtOnly)) n++; return n; }
        Entity First(Kind k) { foreach (var b in mine) if (b.Kind == k && b.Built) return b; return null; }
        bool Pending(Kind k) { foreach (var b in mine) if (b.Kind == k && !b.Built) return true; return false; }

        // ---------------------------------------------------- Wirtschaft
        void Economy()
        {
            // Kluge Gegner stocken die Siedler erst weiter auf, wenn das Heer mithält
            int target = S.Clever && P.Era > 1 && army.Count < Math.Max(12, foes) ? Math.Min(S.Workers, 28) : S.Workers;
            foreach (var h in mine)
                if (h.Kind == Kind.Hall && h.Built && h.Queue.Count < 2 && workers.Count + indoors + h.Queue.Count < target && !(S.Clever && P.Era == 1 && workers.Count >= 20 && !danger && w.TechAvailable(P.Id, Tech.Era2)) && !(Rising && workers.Count >= 22 && !Spare(w.CostOf(P.Id, Kind.Settler)))) { Do(Cmd.Train, h, 0, 0, 0, (byte)Kind.Settler); }

            var on = new int[4]; hands = workers.Count; Staff();
            foreach (var u in workers) if (Bound(u)) hands--; else if ((u.Order == Order.Gather || u.Order == Order.Return) && u.Carry != Res.None) on[(int)u.Carry]++;
            foreach (var b in boats) if (b.Order == Order.Gather || b.Order == Order.Return) { on[0]++; hands++; }
            spread = on;
            // Gewünschte Verteilung in Prozent: Nahrung, Holz, Stein, Silber
            int[] want = P.Era == 1 ? new[] { 48, 38, 4, 10 } : P.Era == 2 ? new[] { 44, 27, 7, 22 } : Count(Kind.Fortress) == 0 ? new[] { 36, 24, 14, 26 } : new[] { 40, 26, 6, 28 };
            if (P.Era == 1 && workers.Count >= 14) want = new[] { 60, 24, 4, 12 };     // Vorrat für den Epochenwechsel
            if (Naval) want[1] = want[1] * 3 / 2;      // Schiffe und Häfen sind aus Holz
            if (WantsStone) want[2] = Math.Max(want[2], 12);
            want[0] += Mouths * 100 / Harvest / Math.Max(1, hands);     // Alle wollen essen, auch das Heer
            for (int i = 0; i < 4; i++) if (P.Stock[i] > 700) want[i] /= 3;

            // Ab "mittel" wird nachgesteuert: Knappes stärker, Überfluss schwächer
            if (S.Learns)
                for (int i = 0; i < 4; i++)
                {
                    if (P.Stock[i] < 90 && (i < 2 || P.Era > 1)) want[i] = want[i] * 8 / 5; else if (P.Stock[i] > 420) want[i] /= 2;
                    if (P.Era == 1 && (i == 2 && P.Stock[2] > 140 || i == 3 && P.Stock[3] > 180)) want[i] = 1;
                }
            if (Modern && S.Learns && P.Era > 1) Steer(want); Hoard(want); hungry = false;
            foreach (var u in workers) if (u.Order == Order.Idle && !Hiding(u)) { int r = Lacking(want, on); bool ok = Assign(u, r); if (!ok && r == 0) hungry = true; if (ok || Assign(u, 1) || Assign(u, 3)) on[(int)u.Carry]++; }
            // Gelegentlich einen Siedler umverteilen
            if (w.Tick % 200 < 60 && workers.Count > 6)
            {
                int lack = Lacking(want, on), over = -1, worst = 0;
                for (int i = 0; i < 4; i++) { int d = on[i] * 100 - want[i] * hands; if (d > worst) { worst = d; over = i; } }
                if (over >= 0 && worst > 250)
                    foreach (var u in workers) if (u.Order == Order.Gather && (int)u.Carry == over && u.CarryAmount == 0) { if (!Assign(u, lack) && lack == 0) hungry = true; break; }
            }
        }
        /// <summary>Es fehlt an Plätzen für Leute, die Nahrung holen sollen.</summary>
        bool hungry;
        /// <summary>Siedler, die nicht in der Warenkette stecken; was ein Bauer je Minute einbringt; Rationen je Minute, die nicht aus Brot bestehen.</summary>
        int hands; const int Harvest = 25; int Mouths => P.Pop * World.RationHalves[P.Ration] / 2 * (100 - P.Loaf) / 100;
        /// <summary>Müller, Bäcker, Brauer und wer Weizen oder Hopfen erntet.</summary>
        static bool Bound(Entity u) => u.Order == Order.Work || (u.Order == Order.Gather || u.Order == Order.Return) && u.Carry != Res.None && u.Carry > Res.Silver;
        int Lacking(int[] want, int[] on)
        {
            int best = 0, bd = int.MinValue;
            for (int i = 0; i < 4; i++) { int d = want[i] * (hands + 1) - on[i] * 100; if (d > bd) { bd = d; best = i; } }
            return best;
        }
        bool Assign(Entity u, int res)
        {
            Entity n = null;
            if (res == 0) n = Near(Kind.Sheep, 12) ?? Near(Kind.Berries, 12) ?? Near(Kind.Deer, 13) ?? w.FindNode(P.Id, Kind.Field, u.X, u.Y, 30 * One, u.X, u.Y, 0);
            else n = Near(res == 1 ? Kind.Tree : res == 2 ? Kind.StoneRock : Kind.SilverRock, 40);
            if (n == null) return false;
            Do(Cmd.Gather, u, n.Id);
            return true;
        }
        /// <summary>Vorkommen mit dem kürzesten Weg zu einer Abgabestelle.</summary>
        Entity Near(Kind k, int range)
        {
            Entity best = null; int bd = range * One;
            foreach (var b in mine)
            {
                if (!b.Built || !b.Def.IsDropOff) continue;
                var n = w.FindNode(P.Id, k, b.X, b.Y, range * One, b.X, b.Y, 0);
                if (n == null || Raid && !Within(n) && Perilous(n.X >> 10, n.Y >> 10)) continue;
                int d = w.DistTo(n.X, n.Y, b);
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        // ---------------------------------------------------- Bauen
        void Construct()
        {
            var hall = First(Kind.Hall);
            int n = workers.Count;
            if (n == 0) return;
            int open = 0; foreach (var b in mine) if (!b.Built && !Ringwork(b.Kind)) open++;

            // Verwaiste Baustellen fortsetzen
            foreach (var b in mine)
            {
                if (b.Built || Ringwork(b.Kind) || Raid && Perilous(b.TX, b.TY)) continue;
                bool manned = false;
                foreach (var u in workers) if (u.Order == Order.Build && u.Target == b.Id) { manned = true; break; }
                if (!manned) { var u = Builder(b.X, b.Y); if (u != null) Do(Cmd.Assist, u, b.Id); }
            }
            Patchwork(hall);
            if (S.Clever && P.Era == 1 && n >= 14) Research(hall, Tech.Era2);
            // Der Epochenwechsel wartet nicht, bis alles andere gebaut ist
            if (Modern && P.Era == 2 && S.Era >= 3 && n >= 16 && army.Count >= 6 && !danger) Research(hall, Tech.Era3);
            if (open >= S.Sites) return;

            int cx = hall != null ? hall.X >> 10 : P.StartX, cy = hall != null ? hall.Y >> 10 : P.StartY;
            if (hall == null && P.Era >= 2 && !Pending(Kind.Hall)) { if (Place(Kind.Hall, cx, cy, 3)) return; }
            if (waiting > 0 && Count(Kind.Workshop) == 0) { Place(Kind.Workshop, cx, cy, 7); return; }      // Das Heer wartet auf Belagerungsgerät
            if (P.PopCap < Defs.MaxPop && P.PopCap - P.Pop < 4 + P.Pop / 8 && !Pending(Kind.Hut)) { Place(Kind.Hut, cx, cy, 6); return; }
            if ((waiting > 0 || Modern && Storming && w.Tick / 1200 % 2 == 0 && Count(Kind.Workshop, true) > 0) && P.Stock[1] < w.CostOf(P.Id, Kind.SiegeTower)[1]) return;
            if (Naval && Dock()) return;
            if (Modern && Monument(cx, cy)) return;

            // Lager an weit entfernten Vorkommen
            if (n >= 6 && !Pending(Kind.Depot))
            {
                foreach (var k in new[] { Kind.Tree, Kind.SilverRock, Kind.StoneRock })
                {
                    if (k == Kind.StoneRock && n < 14) continue;
                    var node = Near(k, 40);
                    if (node == null) continue;
                    var drop = w.NearestDropOff(P.Id, node.X, node.Y);
                    int far = drop == null ? 0 : w.DistTo(node.X, node.Y, drop); if (far <= 5 * One) continue;
                    // Das neue Lager muss deutlich näher am Vorkommen liegen als das alte; findet sich dort kein Platz, bleibt es beim alten
                    if (Place(Kind.Depot, node.X >> 10, node.Y >> 10, 1, far > 8 * One ? 5 : 3) || !w.CanPay(P.Id, w.CostOf(P.Id, Kind.Depot))) return;
                }
            }
            int fields = Count(Kind.Field), wantFields = Near(Kind.Berries, 12) != null ? Math.Max(0, n - 12) / 3 : hands * 45 / 100 + Mouths / Harvest;
            if (Naval) wantFields = P.Stock[0] > 500 ? 0 : Math.Max(0, wantFields - boats.Count * 3 / 2);
            // Erst der Schießstand, dann weitere Felder, sonst frisst der Ackerbau alles Holz auf
            if (S.Clever && n >= 14 && P.Stock[0] > 180 && Count(Kind.Range) == 0) { Place(Kind.Range, cx, cy, 6); return; }
            int sown = 0; foreach (var b in mine) if (b.Kind == Kind.Field && !b.Built) sown++;
            if ((fields < wantFields || S.Learns && hungry && fields < n * 6 / 10) && sown < (S.Clever ? 2 : 1)) { Place(Kind.Field, cx, cy, 3); return; }

            if (n >= 9 && Count(Kind.Barracks) == 0) { Place(Kind.Barracks, cx, cy, 6); return; }
            if (n >= 14 && Count(Kind.Range) == 0) { Place(Kind.Range, cx, cy, 6); return; }
            if (n >= 16 && P.Era == 1) { Research(hall, Tech.Era2); if (S.Learns) return; }
            if (n >= 16 && Count(Kind.Smithy) == 0) { Place(Kind.Smithy, cx, cy, 6); return; }
            if (S.Clever && P.Era >= 2 && P.Stock[3] + P.Stock[2] > 350 && Math.Min(P.Stock[0], P.Stock[1]) < 100 && Count(Kind.Market) == 0) { if (P.Stock[1] >= 150) Place(Kind.Market, cx, cy, 7); return; }
            if (P.Era >= 2 && walled && S.Storm > 0 && army.Count >= 8 && Count(Kind.Workshop) == 0) { Place(Kind.Workshop, cx, cy, 7); return; }
            if (Raid && S.Learns && P.Era >= 2 && n >= 14 && Count(Kind.Tower) < S.Towers + 1 && !Pending(Kind.Tower) && P.Stock[2] > 170 && Turret()) return;
            if (!Raid && Modern && S.Learns && P.Era >= 2 && n >= 16 && army.Count >= 6 && Count(Kind.Tower) == 0 && !Islands) { Place(Kind.Tower, cx + (w.Size / 2 - cx) / 5, cy + (w.Size / 2 - cy) / 5, 0); if (P.Stock[2] < 400) return; }
            if (Modern && P.Era >= 2 && !S.Peaceful && n >= 16 && army.Count >= 6 && Count(Kind.Abbey) == 0) { Place(Kind.Abbey, cx, cy, 6); return; }
            if (P.Era >= 2 && Count(Kind.Stable) == 0) { Place(Kind.Stable, cx, cy, 7); return; }
            if (Modern && S.Learns && P.Era >= 2 && n >= 18 && army.Count >= 6 && Count(Kind.Market) == 0 && Allied) { Place(Kind.Market, cx, cy, 6); return; }
            if (Provide(cx, cy)) return;
            if (!Raid && P.Era >= 2 && Count(Kind.Tower) < S.Towers && P.Stock[2] > 150) { var port = Islands ? First(Kind.Harbor) : null; if (port != null) Place(Kind.Tower, port.TX, port.TY, 3); else Place(Kind.Tower, cx + (w.Size / 2 - cx) / 4, cy + (w.Size / 2 - cy) / 4, 1); return; }
            if (P.Era == 2 && army.Count >= 8 && S.Era >= 3) Research(hall, Tech.Era3);
            if (Modern && P.Era == 3 && army.Count >= 12 && n >= 20 && S.Era >= 4 && Rooted) Research(hall, Tech.Era4);
            if (!Raid && P.Era >= 2 && n >= 22 && Count(Kind.Hall) < S.Halls && !Pending(Kind.Hall) && !danger) { var spot = Near(Kind.SilverRock, 40) ?? Near(Kind.Tree, 40); if (spot != null && Place(Kind.Hall, spot.X >> 10, spot.Y >> 10, 3)) return; }
            if (P.Era >= 2 && army.Count >= 8 && Count(Kind.Workshop) == 0) { Place(Kind.Workshop, cx, cy, 7); return; }
            if (P.Era >= 2 && n >= 24 && Count(Kind.Market) == 0) { Place(Kind.Market, cx, cy, 7); return; }
            if (!Raid && P.Era >= 3 && n >= 20 && Count(Kind.Fortress) == 0) { if (Place(Kind.Fortress, cx + (w.Size / 2 - cx) / 6, cy + (w.Size / 2 - cy) / 6, 2)) return; if (Modern && w.Tick % 400 < S.Interval && Place(Kind.Fortress, cx, cy, 6)) return; }
            int plenty = S.Clever ? 320 : 500;
            foreach (var k in new[] { Kind.Barracks, Kind.Range, Kind.Stable }) if (P.Stock[1] > plenty && Count(k) < (S.Learns ? Math.Max(S.Camps, k == Kind.Stable ? 1 : 2) : 1) && !Pending(k)) { Place(k, cx, cy, 7); return; }

            Study(hall);
        }
        /// <summary>Forscht der Reihe nach, was für das eigene Heer und die Arbeit etwas bringt.</summary>
        void Study(Entity hall)
        {
            if (S.Learns)
            {
                Research(First(Kind.Depot), Tech.Tools1); Research(First(Kind.Depot), Tech.Tools2);
                if (army.Count > 5)
                    foreach (var t in new[] { Tech.Blades1, Tech.Armor1, Tech.Arrows1, Tech.Armor2, Tech.Blades2, Tech.Arrows2 }) Research(First(Kind.Smithy), t);
                if (Modern && P.Era >= 3) Mastery();
                if (army.Count > 9)
                {
                    foreach (var t in new[] { Tech.Pikes, Tech.Drill }) Research(First(Kind.Barracks), t);
                    foreach (var t in new[] { Tech.Horseshoes, Tech.Breeding }) Research(First(Kind.Stable), t);
                    foreach (var t in new[] { Tech.Powder, Tech.Frames }) Research(First(Kind.Workshop), t);
                    Research(First(Kind.Range), Tech.Windlass); if (P.Era >= 2 && w.Tick % 600 < S.Interval && FoeWalled()) Research(First(Kind.Workshop), Tech.Ladders); if (!Modern && P.Era >= 2 && hall != null && hall.Queue.Count == 0) Research(hall, Tech.Herbs);
                }
            }
        }
        /// <summary>
        /// Rücklagen für große Vorhaben: nächste Epoche, Feste, Schießpulver. Truppen und kleinere Forschungen
        /// dürfen sie nicht angreifen, außer bei Gefahr und in jeder dritten Minute, damit das Heer nicht ausblutet.
        /// </summary>
        readonly int[] keep = new int[4]; bool danger;
        void Save()
        {
            Array.Clear(keep, 0, 4); void Need(Cost c) { for (int i = 0; i < 4; i++) keep[i] = Math.Max(keep[i], c[i]); }
            // Das Heer wartet auf sein Belagerungsgerät: Holz dafür zurücklegen
            if (waiting > 0 && !danger) Need(w.CostOf(P.Id, Count(Kind.Workshop) == 0 ? Kind.Workshop : Kind.SiegeTower));
            if (Aspires && w.Tick / 1200 % 4 != 3) Need(w.CostOf(P.Id, Kind.Wonder));
            if (Naval && !danger && workers.Count >= 10) { if (Count(Kind.Harbor) == 0) Need(w.CostOf(P.Id, Kind.Harbor)); else if (ferries.Count < wantFerries) Need(w.CostOf(P.Id, Kind.Ferry)); }
            if (Modern && Storming) { Need(w.CostOf(P.Id, Kind.SiegeTower)); return; }
            if (!S.Learns || danger || army.Count < (Modern ? 6 : 8) || w.Tick / 1200 % 3 == 2) return;
            if (P.Era == 2 && workers.Count >= 18) Need(Defs.Get(Tech.Era3).Cost);
            if (Modern && P.Era == 3 && workers.Count >= 22 && army.Count >= 12 && Rooted) Need(Defs.Get(Tech.Era4).Cost);
            if (P.Era == 3)
            {
                if (Count(Kind.Fortress) == 0 && !Raid) Need(w.CostOf(P.Id, Kind.Fortress));
                if (!P.Has(Tech.Powder) && Count(Kind.Workshop, true) > 0) Need(Defs.Get(Tech.Powder).Cost);
            }
        }
        bool Spare(Cost c) { for (int i = 0; i < 4; i++) if (c[i] > 0 && keep[i] > 0 && P.Stock[i] - c[i] < keep[i]) return false; return true; }
        void Research(Entity b, Tech t)
        { if (t != Tech.Era2 && t != Tech.Era3 && t != Tech.Era4 && t != Tech.Powder && !Spare(Defs.Get(t).Cost)) return; if (b != null && b.Queue != null && b.Queue.Count < 3 && w.TechAvailable(P.Id, t)) Do(Cmd.Research, b, 0, 0, 0, (byte)t); }

        /// <summary>Beschädigtes Gerät, das zu Hause steht, lässt er herrichten.</summary>
        void Patchwork(Entity hall)
        {
            if (w.Rules < 9 || !S.Clever || hall == null || danger) return; int on = 0; foreach (var u in workers) if (u.Order == Order.Repair) on++;
            foreach (var t in army)
            {
                if (on > 1) return; if (!World.Mendable(t) || t.Hp * 5 > t.MaxHp * 4 || t.Inside != 0 || t.Order == Order.Attack || FMath.Dist(t.X, t.Y, hall.X, hall.Y) > 22 * One || w.Lacking(t, P.Id) >= 0 || workers.Exists(u => u.Order == Order.Repair && u.Target == t.Id)) continue;
                var h = Builder(t.X, t.Y); if (h == null) return; Do(Cmd.Assist, h, t.Id); on++;
            }
        }
        Entity Builder(int x, int y)
        {
            Entity best = null; int bd = int.MaxValue;
            foreach (var u in workers)
            {
                if (u.Order == Order.Build || u.Order == Order.Repair || Bound(u)) continue;
                int d = FMath.Dist(u.X, u.Y, x, y) + (u.CarryAmount > 0 ? 3 * One : 0);
                if (d < bd) { bd = d; best = u; }
            }
            return best;
        }
        bool Place(Kind k, int cx, int cy, int minR, int maxR = 40)
        {
            if (Defs.Get(k).Era > P.Era || !w.CanPay(P.Id, w.CostOf(P.Id, k))) return false;
            if (Raid) return Lodge(k, cx, cy, minR, maxR);
            int s = Defs.Get(k).Size, home = w.RegionAt(P.StartX, P.StartY);
            for (int r = minR; r < minR + 16 && r <= maxR; r++)
                for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++)
                    {
                        if (Math.Abs(x - cx) != r && Math.Abs(y - cy) != r) continue;
                        if (!w.CanPlace(P.Id, k, x, y) || !w.Borders(x, y, s, home) || !Clearance(x, y, s) || !Defs.Get(k).Tilled && Severs(x, y, s)) continue;
                        var u = Builder(x * One, y * One);
                        if (u == null) return false;
                        Do(Cmd.Build, u, Front(x, y, s), x, y, (byte)k);
                        return true;
                    }
            return false;
        }
        /// <summary>Gewünschte Schauseite für den Baubefehl: Häuser wenden sich der Markthalle zu.</summary>
        int Front(int x, int y, int s) => w.Rules < 2 ? 0 : 1 + World.Toward(2 * x + s, 2 * y + s, 2 * P.StartX + 1, 2 * P.StartY + 1);
        /// <summary>Rundherum ein freies Feld lassen, damit die Siedlung begehbar bleibt.</summary>
        bool Clearance(int tx, int ty, int s)
        {
            for (int y = ty - 1; y <= ty + s; y++) for (int x = tx - 1; x <= tx + s; x++)
                {
                    if (!w.InMap(x, y)) return false;
                    var o = w.Get(w.Occ[y * w.Size + x]);
                    if (o != null && (o.IsBuilding || o.Kind != Kind.Tree && !o.Kind.Fishy()) || OnRing(x, y)) return false;
                }
            return true;
        }

        int[] mark, line; int stamp;
        /// <summary>
        /// Würde ein Haus hier einen Durchgang versperren, etwa zwischen Wald und Wasser oder vor dem eigenen Tor? Dann zerfiele das
        /// freie Land ringsum in mehrere Stücke. Winzige Lücken zwischen Bäumen zählen nicht, solange dort niemand steht.
        /// </summary>
        bool Severs(int tx, int ty, int s)
        {
            const int Far = 9; int n = w.Size, parts = 0; mark ??= new int[n * n]; line ??= new int[n * n]; stamp++;
            int x0 = Math.Max(0, tx - Far), y0 = Math.Max(0, ty - Far), x1 = Math.Min(n - 1, tx + s - 1 + Far), y1 = Math.Min(n - 1, ty + s - 1 + Far), tail = 0;
            void Go(int x, int y) { if (x < x0 || y < y0 || x > x1 || y > y1 || x >= tx && y >= ty && x < tx + s && y < ty + s) return; int t = y * n + x; if (mark[t] == stamp || w.Block[t] == 1) return; mark[t] = stamp; line[tail++] = t; }
            for (int y = ty - 1; y <= ty + s; y++) for (int x = tx - 1; x <= tx + s; x++)
                {
                    tail = 0; Go(x, y); for (int i = 0; i < tail; i++) { int a = line[i] % n, b = line[i] / n; Go(a + 1, b); Go(a - 1, b); Go(a, b + 1); Go(a, b - 1); }
                    if (tail == 0) continue; if (tail > 3) { if (++parts > 1) return true; continue; }
                    foreach (var u in w.Units) if (u.Owner == P.Id) for (int i = 0; i < tail; i++) if (line[i] == (u.Y >> 10) * n + (u.X >> 10)) return true;
                }
            return false;
        }

        // ---------------------------------------------------- Militär
        void Military()
        {
            // Für den Epochenwechsel sparen
            bool saving = P.Era == 1 && S.Learns && (S.Clever ? workers.Count >= 10 && !danger && army.Count >= Math.Max(5, foes * 4 / 5) : workers.Count >= 16 && army.Count >= 5);
            bool siege = Besiege(); Recruit(saving, siege); if (army.Count == 0) { attacking = false; return; }

            // Verteidigen geht vor
            Entity threat = null; int td = int.MaxValue;
            foreach (var u in w.Units)
            {
                if (!w.Hostile(P.Id, u.Owner) || u.Kind == Kind.Scout || u.IsShip) continue;
                foreach (var b in mine) { int d = w.DistTo(u.X, u.Y, b); if (d < (Ringwork(b.Kind) ? 3 : 7) * One && d < td) { td = d; threat = u; } }
            }
            danger = threat != null; if (danger) alarm = w.Tick; else if (w.Tick - alarm > 400) foreach (var b in mine) if (World.Manned(b.Kind) && b.Crew != null && b.Crew.Count > 0 && !b.Empty) Do(Cmd.Unload, b);
            if (S.Peaceful && threat == null) { attacking = false; Gather(); return; }
            // Mineure vor der eigenen Mauer: Der Eingang muss weg, bevor sie einstürzt
            var burrow = threat == null || td > 5 * One ? Burrow() : null;
            if (burrow != null) { danger = true; foreach (var u in army) if (!Train(u) && u.Order != Order.Attack && FMath.Dist(u.X, u.Y, burrow.X, burrow.Y) < 40 * One) Do(Cmd.Attack, u, burrow.Id); attacking = false; return; }
            if (threat != null)
            {
                Plead(threat);
                foreach (var u in army) if (u.Kind == Kind.SiegeTower && u.Crew.Count > 0 && u.Order == Order.Idle) Do(Cmd.Unload, u);
                ManTowers(threat);
                foreach (var u in army) if (u.Kind != Kind.SiegeTower && u.Inside == 0 && !(u.Order == Order.Board && w.Get(u.Target) is Entity post && World.Manned(post.Kind)) && (u.Order == Order.Idle || u.Order == Order.Move || u.Order == Order.Board || u.Order == Order.AttackMove && FMath.Dist(u.X, u.Y, threat.X, threat.Y) > 12 * One)) Do(Cmd.AttackMove, u, 0, threat.X, threat.Y);
                attacking = false;
                return;
            }

            if (Follow()) return;
            // Auf der eigenen Insel ist nichts zu holen: Dann geht es nur übers Wasser weiter, siehe Expedition
            if (Naval && PickGoal() == null) { attacking = false; Gather(); return; }
            int need = Strength(urgent);
            // Das eigene Wunder oder alle Reliquien beisammen: Jetzt wird nur noch gehütet, was da ist
            if (treasure != null && !urgent) { attacking = false; Gather(); return; }
            if (!attacking && army.Count >= need && (urgent || w.Tick >= nextAttack && w.Tick >= S.Calm * 1200) && (!S.Clever || urgent || army.Count >= foes || army.Count >= S.Army * 3 / 4))
            {
                // Geht es gegen eine Burg, steigen zuerst Leute in die Türme
                if (S.Storm > 0 && walled && Enclosed(PickGoal()) && (!Equipped() || !Aboard())) { Gather(); return; }
                attacking = true; wave++; attackTarget = 0; begun = w.Tick; boarding = 0; held = false;
            }
            if (attacking && (army.Count <= need / (S.Clever ? 2 : 4) || S.Clever && !urgent && Outmatched())) { attacking = false; nextAttack = w.Tick + 20 * 60; Gather(); return; }
            if (!attacking) { Gather(); return; }

            // Abwechselnd Marksteine sichern und gegnerische Siedlungen angreifen
            var goal = w.Get(attackTarget);
            bool done = goal == null || goal.Dead || goal.Kind == Kind.Marker && w.TeamOf(goal.Owner) == P.Team || urgent && goal != menace && Walkable(menace);
            if (done) { goal = PickGoal(); attackTarget = goal == null ? 0 : goal.Id; }
            if (goal == null) { attacking = false; return; }
            // Marksteine sind gesichert, jetzt geht es gegen die Burg: Der Belagerungszug steht noch zu Hause, also erst sammeln
            if (done && w.Tick - begun > 200 && Enclosed(goal) && (!Equipped() || army.Exists(u => u.Kind == Kind.SiegeTower && u.Crew.Count == 0 && u.Order == Order.Idle && FMath.Dist(u.X, u.Y, RallyX, RallyY) < 12 * One))) { attacking = false; nextAttack = w.Tick + 200; foreach (var u in army) if (u.Inside == 0 && u.Order != Order.Attack) Do(Cmd.AttackMove, u, 0, RallyX, RallyY); return; }
            bool hold = Holding(goal), again = done || hold != held; held = hold;
            // Vor einem Markstein bleibt die Truppe in ihrer Aufstellung stehen, an ein Gebäude muss sie heran
            var troop = new List<Entity>(); int loose = Drilled && goal.Kind == Kind.Marker ? 7 : 3;
            foreach (var u in army)
            {
                if (u.Inside != 0 || u.Order == Order.Dock || u.Order == Order.Unload || u.Order == Order.Mine || u.Order == Order.Board || Train(u) && goal.Kind == Kind.Marker || Recruiting(u)) continue; bool wait = hold && u.Kind != Kind.SiegeTower; int gx = wait ? stageX : goal.X, gy = wait ? stageY : goal.Y;
                if (u.Order == Order.Idle && FMath.Dist(u.X, u.Y, gx, gy) > (wait ? 7 : loose) * One || again && u.Order != Order.Attack) { if (Drilled && World.Ranked(u)) troop.Add(u); else Do(Cmd.AttackMove, u, 0, gx, gy); }
            }
            // Vor einer Burg stürmt jeder vom Sammelpunkt aus für sich: Wer erst antritt, kommt nach den Türmen an und lässt sie allein
            March(troop, hold ? stageX : goal.X, hold ? stageY : goal.Y, Drilled && Enclosed(goal) ? 24 : 14);
        }
        /// <summary>Bildet Truppen und Heilkundige aus und tauscht, wovon zu viel da ist.</summary>
        void Recruit(bool saving, bool siege)
        {
            if (!saving && army.Count + Abroad < S.Army)
                foreach (var b in mine)
                {
                    if (siege && b.Kind == Kind.Workshop || !b.Built || b.Queue == null || b.Queue.Count > 1 || b.Kind == Kind.Hall || b.Kind == Kind.Harbor || b.Kind == Kind.Market || b.Kind == Kind.Abbey || b.Def.Trains.Length == 0) continue;
                    // Reihum durch alles, was Volk und Epoche hergeben
                    var can = new List<Kind>();
                    foreach (var t in b.Def.Trains) if (t != Kind.Scout && t != Kind.SiegeTower && t != Kind.Sapper && w.Knows(P.Id, t) && w.Learned(P.Id, t) && Defs.Get(t).Era <= P.Era) can.Add(t);
                    if (can.Count == 0) continue;
                    var k = S.Clever && ++trainTurn % 4 != 0 ? Best(can) : can[trainTurn++ % can.Count];
                    if ((Defs.Get(k).Tags & Tag.Siege) != 0) { int c = 0, all = 0; foreach (var u in army) if ((u.Def.Tags & Tag.Siege) != 0 && u.Kind != Kind.SiegeTower) { all++; if (u.Kind == k) c++; } if (c >= 2 || all >= 5) continue; }
                    if (!Spare(w.CostOf(P.Id, k))) continue;
                    Do(Cmd.Train, b, 0, 0, 0, (byte)k);
                }
            var home = First(Kind.Hall);
            if (Modern) Clergy(); else if (home != null && P.Era >= 2 && army.Count >= 10 && home.Queue.Count == 0)
            { int c = 0; foreach (var u in army) if (u.Kind == Kind.Healer) c++; if (c < 2) Do(Cmd.Train, home, 0, 0, 0, (byte)Kind.Healer); }
            // Überschüsse auf dem Handelsplatz eintauschen
            var market = First(Kind.Market);
            if (market != null)
            {
                foreach (var r in new[] { Res.Bread, Res.Beer }) if (P.Stock[(int)r] > 2 * World.TradeLot) Do(Cmd.Trade, market, 0, 0, 0, (byte)(16 + (int)r));
                int hi = 0, lo = 0;
                for (int i = 1; i < 4; i++) { if (P.Stock[i] > P.Stock[hi]) hi = i; if (P.Stock[i] < P.Stock[lo]) lo = i; }
                if (P.Stock[hi] > (S.Clever ? 260 : 500) + keep[hi] && P.Stock[lo] < 100 || Modern && Barter(out hi, out lo))
                { if (hi != 3) Do(Cmd.Trade, market, 0, 0, 0, (byte)(hi * 4 + 3)); else Do(Cmd.Trade, market, 0, 0, 0, (byte)(12 + lo)); }
            }
        }
        /// <summary>Zuletzt stand ein Feind vor der Siedlung. Solange das so ist und noch etwas länger, bleiben die Türme besetzt.</summary>
        int alarm;
        /// <summary>Schützen in der Nähe beziehen die Wachtürme und die Feste, wenn der Feind darauf zukommt.</summary>
        void ManTowers(Entity threat)
        {
            if (!S.Learns || w.Rules < 3) return;
            foreach (var b in mine)
            {
                if (!World.Manned(b.Kind) || b.Kind == Kind.Hall || !b.Built || b.Crew == null || FMath.Dist(b.X, b.Y, threat.X, threat.Y) > 16 * One) continue;
                int room = World.Room(b); foreach (var u in army) if (u.Order == Order.Board && u.Target == b.Id) room--;
                foreach (var u in army) { if (room <= 0) break; if (!u.Def.Pierce || u.Up || u.Order == Order.Board || !w.Boards(u, b) || w.DistTo(u.X, u.Y, b) > 9 * One) continue; Do(Cmd.Board, u, b.Id); room--; }
            }
        }
        /// <summary>Truppe mit den besten Aussichten gegen das, was die Feinde im Feld haben.</summary>
        Kind Best(List<Kind> can)
        {
            Kind best = can[0]; int bs = int.MinValue;
            foreach (var k in can)
            {
                var d = Defs.Get(k); int score = 0, foes = 0;
                foreach (var u in w.Units)
                {
                    if (!w.Hostile(P.Id, u.Owner) || u.Kind == Kind.Settler || u.Kind == Kind.TradeCart || u.Kind == Kind.Scout || u.IsShip) continue; foes++;
                    if ((d.BonusVs & u.Def.Tags) != 0) score += 100 + d.Bonus * 6; if ((u.Def.BonusVs & d.Tags) != 0) score -= 60 + u.Def.Bonus * 5; if (d.Penetrate > 1 && u.Def.Armor >= 2) score += 80;
                }
                if (foes > 0) score /= foes; int have = 0; foreach (var u in army) if (u.Kind == k) have++;
                score += d.Hp * d.Attack / Math.Max(10, d.Cooldown) + d.Armor * 8 - have * 100 / Math.Max(8, army.Count); if (score > bs) { bs = score; best = k; }
            }
            return best;
        }
        /// <summary>Steht dem Heer im Feld eine deutliche Übermacht gegenüber?</summary>
        bool Outmatched()
        {
            int ax = 0, ay = 0; foreach (var u in army) { ax += u.X; ay += u.Y; } ax /= army.Count; ay /= army.Count; int us = 0, them = 0;
            foreach (var u in w.Units) if (!u.Dead && u.Kind != Kind.Settler && u.Kind != Kind.Scout && FMath.Dist(u.X, u.Y, ax, ay) < 11 * One) { int v = u.Def.Pop * (20 + u.Hp * 80 / Math.Max(1, u.Def.Hp)) + (u.Crew == null ? 0 : u.Crew.Count * 100); if (w.Hostile(P.Id, u.Owner)) them += v; else if (w.TeamOf(u.Owner) == P.Team) us += v; }
            // Türme, Halle und Bastionen schießen mit
            foreach (var b in w.Buildings) if (b.Built && !b.Dead && b.Def.Attack > 0 && !b.Def.Work && FMath.Dist(b.X, b.Y, ax, ay) < 10 * One) { int v = 120 * Math.Max(1, (int)b.Def.Volley); if (w.Hostile(P.Id, b.Owner)) them += v; else if (w.TeamOf(b.Owner) == P.Team) us += v; }
            return them > 300 && them * 10 > us * 17;
        }
        Entity PickGoal()
        {
            if (menace != null && Walkable(menace)) return menace; int ax = 0, ay = 0;
            foreach (var u in army) { ax += u.X; ay += u.Y; }
            ax /= army.Count; ay /= army.Count;
            Entity best = null; int bd = int.MaxValue;
            foreach (var m in w.Markers)
                if (w.TeamOf(m.Owner) != P.Team && Walkable(m)) { int d = FMath.Dist(ax, ay, m.X, m.Y); if (d < bd) { bd = d; best = m; } }
            int held = 0; foreach (var m in w.Markers) if (w.TeamOf(m.Owner) == P.Team) held++;
            if (best != null && held < 3) return best;
            Entity foe = null; bd = int.MaxValue;
            foreach (var b in w.Buildings)
                if (w.Hostile(P.Id, b.Owner) && Walkable(b) && !World.Rampart(b.Kind) && !b.Def.Tilled && b.Kind != Kind.Tunnel) { int d = FMath.Dist(ax, ay, b.X, b.Y) + (b.Kind == Kind.Bastion || b.Kind == Kind.Brazier || b.Kind == Kind.Cauldron ? 60 * One : 0); if (d < bd) { bd = d; foe = b; } }
            if (foe != null || best != null) return foe ?? best;
            // Alle Häuser liegen in Trümmern, doch der Gegner lebt noch: die letzten Leute suchen
            foreach (var u in w.Units) if (w.Hostile(P.Id, u.Owner) && u.Kind != Kind.Scout && !u.Dead && Walkable(u)) { int d = FMath.Dist(ax, ay, u.X, u.Y); if (d < bd) { bd = d; foe = u; } }
            return foe;
        }
        /// <summary>Kommt das Heer zu Fuß dorthin? Auf Landkarten immer.</summary>
        bool Walkable(Entity goal) => !Naval || w.IsleOf(goal) == isle;
        int RallyX => treasure != null ? Before(treasure.X, treasure.Y).x : (P.StartX * 4 + w.Size / 2) * One / 5;
        int RallyY => treasure != null ? Before(treasure.X, treasure.Y).y : (P.StartY * 4 + w.Size / 2) * One / 5;
        /// <summary>Fünf Felder vor einem Bauwerk, zur Kartenmitte hin.</summary>
        (int x, int y) Before(int x, int y) { int mid = w.Size * One / 2, d = Math.Max(1, FMath.Dist(x, y, mid, mid)); return (x + (int)((long)(mid - x) * 5 * One / d), y + (int)((long)(mid - y) * 5 * One / d)); }
        void Gather()
        {
            int gx = RallyX, gy = RallyY; Withdraw(gx, gy);
            var troop = new List<Entity>(); foreach (var u in army) if (u.Order == Order.Idle && u.Inside == 0 && FMath.Dist(u.X, u.Y, gx, gy) > 7 * One && !Guarding(u)) { if (Drilled) troop.Add(u); else Do(Cmd.AttackMove, u, 0, gx, gy); } March(troop, gx, gy);
        }
        bool Guarding(Entity u)
        {
            foreach (var m in w.Markers) if (m.Owner == P.Id && FMath.Dist(u.X, u.Y, m.X, m.Y) < 5 * One) return S.Learns && u.Id % 4 == 0;
            return false;
        }

        void Scout()
        {
            foreach (var u in w.Units)
                if (u.Owner == P.Id && u.Kind == Kind.Scout && u.Order == Order.Idle)
                {
                    int s = w.Tick / 200 + u.Id;
                    int x = 6 + (s * 37) % (w.Size - 12), y = 6 + (s * 53) % (w.Size - 12);
                    Do(Cmd.Move, u, 0, x * One, y * One);
                }
        }
    }
}
