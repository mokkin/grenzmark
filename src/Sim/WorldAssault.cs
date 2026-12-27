using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Wie die Haufen im Überfallmodus vorgehen: vom Kartenrand in Reih und Glied zum Sammelplatz, dort antreten und auf das Gerät warten, dann Sturm.
    /// Rammböcke gehen ans Tor, Türme und Mineure an die Mauer daneben, Geschütze und Schützen geben Deckung; ist eine Bresche da, wollen alle zum Burgherrn.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>So viel ihrer Kampfkraft in Prozent muss eine Schar noch haben, sonst flieht der Rest. In Ticks: so lange dauern Anmarsch und Antreten höchstens, so lange stürmt sie, ohne dass irgendwo etwas nachgibt; so lange lässt das Fußvolk dem Gerät Vorsprung.</summary>
        const int Broken = 25, MarchTicks = 1700, ArrayTicks = 800, Ready = 200, Stamina = 4800, Headway = 140;

        static bool Engineer(Entity e) => (e.Def.Tags & Tag.Siege) != 0;
        int Fighters(Warband b) { int s = 0; foreach (var e in b.Men) if (!Engineer(e)) s += Worth(e.Kind); return s; }

        void Spawn(Threat t)
        {
            var b = new Warband { Id = ++bandId, Player = t.Player, Spot = t.Spot, Ruse = t.Ruse, Since = Tick }; int want = t.Count, on = 0; foreach (var u in Units) if (Players[u.Owner].Raider) on++;
            // Steht die letzte Welle noch auf dem Feld, kommen auch hier weniger, dafür zähere
            int room = Math.Max(12, Math.Min(want, Swarm + 8 - on)); if (want > room) t.Thin(100 * want / room); int tough = t.Tough; var men = new List<Kind>(); foreach (var (k, n) in t.Troops) for (int i = 0; i < n; i++) men.Add(k);
            // Gerät steht vorn, denn es ist am langsamsten, dahinter Fußvolk und Schützen, zuletzt die Reiter
            int Row(Kind k) { var g = Defs.Get(k).Tags; return (g & Tag.Siege) != 0 ? 0 : k == Kind.Sapper ? 1 : k == Kind.Lord ? 3 : (g & Tag.Infantry) != 0 ? 2 : (g & Tag.Mounted) != 0 ? 5 : 4; }
            men.Sort((x, y) => { int d = Row(x).CompareTo(Row(y)); return d != 0 ? d : x.CompareTo(y); }); var (sx, sy) = Spots[t.Spot]; var (cx, cy) = Camps[t.Spot]; int heavy = men.FindAll(k => Row(k) == 0).Count; var spots = Formation(sx, sy, men.Count + 8 * heavy, Foe); spots.Sort((p, q) => { int d = Way(p).CompareTo(Way(q)); return d != 0 ? d : p.CompareTo(q); }); int Way((int X, int Y) p) => FMath.Dist(p.X * 16, p.Y * 16, cx * 16, cy * 16);
            // Rings um jedes Gerät bleibt ein Feld frei
            var used = new List<(int X, int Y, bool Wide)>(); (int X, int Y) Take(bool wide) { int i = Math.Max(0, spots.FindIndex(p => !used.Exists(q => Math.Max(Math.Abs(q.X - p.Item1), Math.Abs(q.Y - p.Item2)) < 1 + (q.Wide ? 1 : 0) + (wide ? 1 : 0)))); var (x, y) = spots[i]; spots.RemoveAt(i); used.Add((x, y, wide)); return (x, y); }
            for (int i = 0; i < men.Count; i++)
            {
                var (px, py) = Take(Row(men[i]) == 0); var u = AddUnit(men[i], t.Player, px * One + 512, py * One + 512); if (tough > 100) u.Hp = u.MaxHp = (int)((long)u.MaxHp * tough / 100); b.Men.Add(u); if (u.Kind == Kind.Lord) b.Chief = u.Id;
            }
            // In jeden Belagerungsturm steigt gleich eine Mannschaft
            var foot = b.Men.FindAll(e => (e.Def.Tags & Tag.Infantry) != 0 && e.Kind != Kind.Lord); var bows = b.Men.FindAll(e => (e.Def.Tags & Tag.Ranged) != 0);
            foreach (var tower in b.Men.FindAll(e => e.Kind == Kind.SiegeTower)) for (int i = 0; i < tower.Def.Crew; i++) { var from = i < 2 && bows.Count > 4 ? bows : foot; if (from.Count == 0) break; var u = from[from.Count - 1]; from.RemoveAt(from.Count - 1); Enter(u, tower); }
            b.Heads = b.Men.Count; b.Worth = Fighters(b); Bands.Add(b);
        }

        void StepBand(Warband b)
        {
            b.Men.RemoveAll(e => e.Dead || e.Owner != b.Player || e.Order == Order.Leave); if (b.Men.Count == 0) return;
            var chief = b.Chief == 0 ? null : Get(b.Chief); bool fallen = b.Chief != 0 && (chief == null || chief.Dead || chief.Owner != b.Player);
            if (fallen || Fighters(b) * 100 <= b.Worth * Broken) { Flee(b, fallen); return; }
            var (cx, cy) = Camps[b.Spot]; var men = b.Men.FindAll(e => e.Inside == 0); if (men.Count == 0) return; int age = Tick - b.Since;
            switch (b.Phase)
            {
                case Phase.March:
                    if (age < 20) return; if (age < 30) { Column(b, men, cx, cy); return; }
                    // Da ist, wer an seinem Platz steht oder schon beschossen wird; ein kleiner Haufen muss dichter heran als ein großer
                    int here = 0, near = Math.Min(12, 5 + RootUp(men.Count) * 3 / 4); foreach (var e in men) if (FMath.Dist(e.X, e.Y, cx * One, cy * One) < (e.Order == Order.Idle || e.Hp < e.MaxHp ? 12 : near) * One) here++;
                    if (here * 100 >= men.Count * 85 || age > MarchTicks) { b.Phase = Phase.Array; b.Since = Tick; } else if (age % 200 < 10) Column(b, men.FindAll(e => e.Order == Order.Idle && FMath.Dist(e.X, e.Y, cx * One, cy * One) > 12 * One), cx, cy);
                    break;
                case Phase.Array:
                    // Antreten; wer noch fehlt, bekommt etwas Zeit. Werden sie beschossen, warten sie nicht länger
                    bool all = men.TrueForAll(e => FMath.Dist(e.X, e.Y, cx * One, cy * One) < 13 * One && (e.Order == Order.Idle || !Engineer(e))), hit = men.FindAll(e => e.Hp < e.MaxHp).Count * 4 > men.Count; if (age < Ready && !hit || !all && !hit && age < ArrayTicks) return;
                    b.Phase = Phase.Storm; b.Since = b.Begun = Tick; b.Holes = gaps; Raise(Ev.Onset, cx * One, cy * One, b.Player, Kind.Lord); Storm(b, men, true);
                    break;
                case Phase.Storm:
                    if (b.Holes != gaps) { b.Holes = gaps; b.Since = Tick; }
                    // Kommt lange niemand durch oder stehen nur noch Schützen vor der Mauer, geben sie auf
                    if (age > Stamina || !b.Open && age > 600 && !b.Men.Exists(Opens)) { Flee(b, false); return; }
                    if (Tick % 80 < 10) Storm(b, men, false); break;
            }
        }
        /// <summary>Kann er eine verschlossene Burg öffnen oder übersteigen?</summary>
        static bool Opens(Entity e) => e.Def.Attack > 0 && e.Kind != Kind.BoltThrower && !(e.Def.Pierce && !e.Def.Cleaves) || e.Kind == Kind.SiegeTower;
        /// <summary>
        /// Schickt die Genannten an ihren Platz im Lager. Mit Blick auf die Burg stehen vorn Rammböcke und Türme, gleich dahinter der Heerführer und die Mineure, in der Mitte das Fußvolk in Formation,
        /// auf dem Flügel die Reiter und hinten die Geschütze.
        /// </summary>
        void Column(Warband b, List<Entity> men, int cx, int cy)
        {
            int side = b.Side, dx = side == 1 ? -1 : side == 3 ? 1 : 0, dy = side == 0 ? 1 : side == 2 ? -1 : 0, lead = 0, dig = 0, rear = 0; int Fan(int i) => (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
            var line = b.Men.FindAll(e => e.Inside == 0); var foot = line.FindAll(e => !Engineer(e) && (e.Def.Tags & Tag.Mounted) == 0 && e.Id != b.Chief); int front = 1 + RootUp(foot.Count) * 43 / 100; bool rams = line.Exists(Breaker), chief = b.Chief != 0;
            // Rammböcke und Türme fahren nur hin: Am Ende eines Angriffsmarschs stiege die Mannschaft eines Turms aus
            void Go(Entity e, int ahead, int right) => Tell(b, new List<Entity> { e }, Breaker(e) ? Cmd.Move : Cmd.AttackMove, cx + dx * ahead - dy * right, cy + dy * ahead + dx * right);
            foreach (var e in line)
            {
                bool on = men.Contains(e); if (e.Id == b.Chief) { if (on) Go(e, front, 0); }
                else if (Breaker(e)) { if (on) Go(e, front + 2 + lead / 5 * 3, Fan(lead % 5) * 3); lead++; }
                else if (e.Kind == Kind.Sapper) { if (on) Go(e, front, Fan(dig + (chief ? 1 : 0)) * 3 / 2); dig++; }
                else if (Engineer(e)) { int row = rear / 5; if (on) Go(e, rams || row % 2 == 1 ? -front - 1 - row / (rams ? 1 : 2) * 3 : front + 2 + row / 2 * 3, Fan(rear % 5) * 3); rear++; }
            }
            var march = foot.FindAll(men.Contains); if (march.Count > 3) Tell(b, march, Cmd.Form, 0, 0, null, (byte)(b.Ruse == Ruse.Bows ? Ranks.Loose : b.Ruse == Ruse.Host ? Ranks.Box : Ranks.Line)); Tell(b, march, Cmd.AttackMove, cx, cy);
            // Das Fußvolk folgt dem Gerät, statt es zu überholen: Sonst stünde es am Lager schon im Weg, und die Rammböcke müssten durch seine Reihen nach vorn
            if (rams) { int slow = int.MaxValue; foreach (var e in line) if (Breaker(e)) slow = Math.Min(slow, SpeedOf(e)); foreach (var e in march) if (e.Squad != null) e.Squad.Drag = slow; }
            var horse = men.FindAll(e => e.Inside == 0 && !Engineer(e) && (e.Def.Tags & Tag.Mounted) != 0); int wing = foot.Count == 0 ? 0 : 3 + front; if (horse.Count > 3) Tell(b, horse, Cmd.Form, 0, 0, null, (byte)Ranks.Wedge); Tell(b, horse, Cmd.AttackMove, cx - dy * wing, cy + dx * wing);
        }
        /// <summary>Gerät, das dem Fußvolk den Weg bahnt.</summary>
        static bool Breaker(Entity e) => e.Kind == Kind.Ram || e.Kind == Kind.SiegeTower;
        void Tell(Warband b, List<Entity> men, Cmd what, int x, int y, Entity target = null, byte arg = 0)
        {
            if (men.Count > 0) Execute(new Command { Type = what, Player = (byte)b.Player, Ids = men.ConvertAll(e => e.Id).ToArray(), X = x * One + 512, Y = y * One + 512, Target = target == null ? 0 : target.Id, Arg = arg });
        }

        void Storm(Warband b, List<Entity> men, bool start)
        {
            // Wohin? Zum Burgherrn oder zu dem Bauwerk, in dem er steckt
            var lord = Lord; int gx = KeepX, gy = KeepY; if (lord != null) { gx = lord.X >> 10; gy = lord.Y >> 10; }
            int side = b.Side, front = KeepR + 1, dx = side == 1 ? 1 : side == 3 ? -1 : 0, dy = side == 0 ? -1 : side == 2 ? 1 : 0; (int, int) Before(int far) => (KeepX + dx * (front + far), KeepY + dy * (front + far));
            var (cx, cy) = Camps[b.Spot]; bool was = b.Open, rose = b.Ramp; Paths.Find(cx, cy, KeepX - 3, KeepY - 3, KeepX + 2, KeepY + 2, 0, Foe, out b.Open); b.Ramp = b.Men.Exists(e => e.Kind == Kind.SiegeTower && e.RampAt >= 0);
            bool turned = b.Open != was || b.Ramp && !rose; bool idle(Entity e) => start || turned || e.Order == Order.Idle || e.Order == Order.Move && e.Auto;
            var foot = new List<Entity>(); var bows = new List<Entity>(); var horse = new List<Entity>(); var guns = new List<Entity>(); var aid = new List<Entity>();
            foreach (var e in men)
            {
                if (e.Climb > 0 || !idle(e)) continue;
                if (e.Kind == Kind.Ram) { if (b.Open && e.Order == Order.Idle || e.Order == Order.Idle || start) Batter(b, e, dx, dy, gx, gy); }
                else if (e.Kind == Kind.SiegeTower) { if (e.Order == Order.Idle || start) Tell(b, new List<Entity> { e }, Cmd.AttackMove, gx, gy); }
                else if (e.Kind == Kind.Sapper) { if (b.Open) foot.Add(e); else if (e.Order == Order.Idle || start) Dig(b, e, dx, dy); }
                else if (Engineer(e)) guns.Add(e); else if (e.Kind == Kind.Healer) aid.Add(e); else if (e.Id == b.Chief && !b.Open && Tick - b.Since < 1200) continue;
                else if ((e.Def.Tags & Tag.Mounted) != 0) horse.Add(e); else if (e.Def.Pierce && !e.Def.Cleaves) bows.Add(e); else foot.Add(e);
            }
            // Rammböcke und Türme fahren voraus, die anderen folgen mit Abstand
            if (!b.Open && Tick - b.Begun < Headway && men.Exists(Breaker)) { if (foot.Count > 3 && start) Tell(b, foot, Cmd.Form, 0, 0, null, (byte)Ranks.Line); return; }
            var (fx, fy) = Before(5); var (hx, hy) = Before(8);
            // In Reih und Glied an die Mauer; durch Bresche und über Fallbrücke drängt jeder für sich
            bool gap = b.Open || b.Ramp; if (gap && (turned || start)) { Tell(b, foot, Cmd.Form, 0, 0, null, (byte)Ranks.None); Tell(b, bows, Cmd.Form, 0, 0, null, (byte)Ranks.None); } else if (foot.Count > 3 && start) Tell(b, foot, Cmd.Form, 0, 0, null, (byte)Ranks.Line);
            Tell(b, foot, Cmd.AttackMove, gx, gy); Tell(b, guns, Cmd.AttackMove, b.Open ? gx : hx, b.Open ? gy : hy); Tell(b, aid, Cmd.AttackMove, b.Open ? gx : hx, b.Open ? gy : hy);
            // Schützen bleiben vor der Mauer, bis ein Weg hineinführt, und schießen auf alles, was sich darauf zeigt
            if (gap) Tell(b, bows, Cmd.AttackMove, gx, gy); else Tell(b, bows.FindAll(e => FMath.Dist(e.X, e.Y, fx * One, fy * One) > 6 * One), Cmd.Move, fx, fy);
            // Reiter plündern erst, was draußen steht
            if (horse.Count > 0) { var prey = b.Open ? null : Prey(horse[0]); if (prey != null) Tell(b, horse, Cmd.AttackMove, prey.X >> 10, prey.Y >> 10); else Tell(b, horse, Cmd.AttackMove, gx, gy); }
        }
        /// <summary>Rammbock: ans Tor auf seiner Seite, sonst an das nächste, was im Weg steht; ist schon alles offen, zur Feste.</summary>
        void Batter(Warband b, Entity e, int dx, int dy, int gx, int gy)
        {
            Entity best = null; int bd = int.MaxValue, x = KeepX * One + dx * KeepR * One, y = KeepY * One + dy * KeepR * One;
            if (!b.Open) foreach (var o in Buildings) if (o.Kind == Kind.Gate && !o.Dead && Hostile(b.Player, o.Owner)) { int d = FMath.Dist(o.X, o.Y, x, y) * 2 + FMath.Dist(o.X, o.Y, e.X, e.Y) / 4; foreach (var u in b.Men) if (u != e && u.Kind == Kind.Ram && u.Target == o.Id) d += 3 * One; if (d < bd && d < 24 * One) { bd = d; best = o; } }
            if (best != null) Tell(b, new List<Entity> { e }, Cmd.Attack, best.TX, best.TY, best); else Tell(b, new List<Entity> { e }, Cmd.AttackMove, gx, gy);
        }
        /// <summary>Mineur: an ein Mauerstück oder eine Bastion ein Stück neben dem Tor.</summary>
        void Dig(Warband b, Entity e, int dx, int dy)
        {
            Entity best = null; int bd = int.MaxValue, off = (b.Spot % 2 == 0 ? -1 : 1) * 6, x = KeepX + dx * KeepR + (dx == 0 ? off : 0), y = KeepY + dy * KeepR + (dy == 0 ? off : 0);
            foreach (var o in Buildings) if (!o.Dead && o.Built && Undermines(o.Kind) && o.Kind != Kind.Fortress && Hostile(b.Player, o.Owner)) { int d = FMath.Dist(o.X, o.Y, x * One, y * One); if (d < bd) { bd = d; best = o; } }
            if (best != null) Tell(b, new List<Entity> { e }, Cmd.Attack, best.TX, best.TY, best); else Tell(b, new List<Entity> { e }, Cmd.AttackMove, KeepX, KeepY);
        }
        /// <summary>Nächste Beute vor den Mauern: Siedler bei der Arbeit, Lager und Häuser.</summary>
        Entity Prey(Entity e)
        {
            Entity best = null; int bd = 45 * One; bool Outside(Entity o) => Math.Max(Math.Abs(o.X - KeepX * One), Math.Abs(o.Y - KeepY * One)) > (KeepR + 2) * One;
            foreach (var u in Units) if (!u.Dead && !u.IsMilitary && Hostile(e.Owner, u.Owner) && Outside(u)) { int d = FMath.Dist(u.X, u.Y, e.X, e.Y); if (d < bd) { bd = d; best = u; } }
            foreach (var o in Buildings) if (!o.Dead && !Rampart(o.Kind) && !o.Def.Work && Hostile(e.Owner, o.Owner) && Outside(o) && (o.Isle == 0 || o.Isle == IsleOf(e))) { int d = FMath.Dist(o.X, o.Y, e.X, e.Y) + 4 * One; if (d < bd) { bd = d; best = o; } }
            return best;
        }
        /// <summary>Der Haufen ist geschlagen: Wer noch lebt, läuft zum Kartenrand.</summary>
        void Flee(Warband b, bool leaderless)
        {
            if (leaderless) Raise(Ev.Herald, 0, 0, -1, Kind.Lord, $"Der Heerführer von {Players[b.Player].Name} ist gefallen. Seine Leute fliehen.");
            foreach (var e in b.Men)
            {
                if (e.Inside != 0) { if (Get(e.Inside) is Entity dig && dig.Kind == Kind.Tunnel) dig.Crew.Remove(e); else continue; Leave(e, e.X, e.Y, false); }
                if (!Verge(e.X, e.Y, RegionAt(e.X >> 10, e.Y >> 10), out int x, out int y)) { x = Spots[b.Spot].X; y = Spots[b.Spot].Y; }
                Forget(e); SetOrder(e, Order.Leave, 0, x * One + 512, y * One + 512); e.WorkAcc = 0;
            }
            b.Men.Clear();
        }
    }
}
