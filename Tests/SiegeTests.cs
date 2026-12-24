using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Belagerungstürme und Mineure, jede Regel an einer kleinen gestellten Lage: 0 verteidigt, 1 greift an.</summary>
    static void SiegeTests()
    {
        Console.WriteLine("Belagerung"); const int F = 1024; World w = null; int ox = 0, oy = 0;
        void Fresh(bool ladders = false)
        {
            var s = Setup(2, 5, MapType.Freiland); s.PointLimit = 0; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; w = new World(s);
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 9999; } w.Players[1].Techs[(int)Tech.Ladders] = ladders; const int n = 28; ox = oy = w.Size / 2 - n / 2;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) if (e.X >> 10 >= ox && e.X >> 10 < ox + n && e.Y >> 10 >= oy && e.Y >> 10 < oy + n) e.Dead = true; w.Markers.RemoveAll(e => e.Dead);
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int t = (oy + b) * w.Size + ox + a; w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; }
        }
        Entity B(Kind k, int x, int y, int owner = 0) => w.AddBuilding(k, owner, ox + x, oy + y, true);
        Entity U(Kind k, int x, int y, int owner = 1) => w.AddUnit(k, owner, (ox + x) * F + 512, (oy + y) * F + 512);
        Entity[] Men(Kind k, int count, int x, int y, int owner = 1) => Enumerable.Range(0, count).Select(i => U(k, x + i, y, owner)).ToArray();
        void Order(IEnumerable<Entity> who, Cmd c, int x, int y, int target = 0) { var l = who.ToArray(); w.Execute(new Command { Type = c, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = (ox + x) * F + 512, Y = (oy + y) * F + 512, Target = target }); }
        void Go(Entity e, Cmd c, int x, int y, int target = 0) => Order(new[] { e }, c, x, y, target);
        bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { w.Step(null); if (done != null && done()) return true; } return done == null; }
        bool At(Entity e, int x, int y) => e.X >> 10 == ox + x && e.Y >> 10 == oy + y;
        Entity Piece(int x, int y) => w.Get(w.Occ[(oy + y) * w.Size + ox + x]);
        void Ring(Kind k, int a = 4, int b = 14) { for (int i = a; i <= b; i++) { B(k, i, a); B(k, i, b); if (i > a && i < b) { B(k, a, i); B(k, b, i); } } }
        // Ein besetzter Turm vor der Nordmauer
        Entity Tower(int swords, int bows, int x = 9, int y = 21) { var t = U(Kind.SiegeTower, x, y); var men = Men(Kind.Swordsman, swords, x - 3, y + 2).Concat(Men(Kind.Archer, bows, x - 3, y + 3)).ToArray(); if (men.Length > 0) { Order(men, Cmd.Board, x, y, t.Id); Step(400, () => t.Crew.Count == men.Length); } return t; }

        // Einsteigen, Platz, Aussteigen
        Fresh(); int pop = w.Players[1].Pop; var tower = U(Kind.SiegeTower, 9, 20); var crowd = Men(Kind.Swordsman, 10, 5, 23).Concat(new[] { U(Kind.Settler, 9, 22), U(Kind.Rider, 11, 21) }).ToArray(); Order(crowd, Cmd.Board, 9, 20, tower.Id); Step(500);
        Check(tower.Crew.Count == 8 && tower.Crew.All(c => c.Kind == Kind.Swordsman && c.Inside == tower.Id && !w.Units.Contains(c)), $"acht Schwertkämpfer passen in den Turm ({tower.Crew.Count}), Siedler und Reiter bleiben draußen"); Check(w.Players[1].Pop == pop + 10 + 1 + Defs.Get(Kind.Rider).Pop + Defs.Get(Kind.SiegeTower).Pop, $"Insassen zählen weiter zur Bevölkerung ({w.Players[1].Pop})");
        int slow = w.SpeedOf(tower); tower.Crew.ForEach(c => { }); Check(slow > tower.Def.Speed, $"Besatzung schiebt mit an (Tempo {slow} statt {tower.Def.Speed})"); Go(tower, Cmd.Move, 14, 20); Check(Step(900, () => At(tower, 14, 20)), "besetzter Turm fährt"); Go(tower, Cmd.Unload, 0, 0); Step(200); Check(tower.Crew.Count == 0 && crowd.All(c => w.Units.Contains(c) && c.Inside == 0 && !c.Up && c.Hp == c.MaxHp), "alle steigen unverletzt wieder aus");
        Fresh(); tower = U(Kind.SiegeTower, 8, 20); var second = U(Kind.SiegeTower, 13, 20); crowd = Men(Kind.Swordsman, 12, 5, 23); Order(crowd, Cmd.Board, 8, 20, tower.Id); Step(500); Check(tower.Crew.Count == 8 && second.Crew.Count == 4, $"wer nicht hineinpasst, steigt in den nächsten Turm ({tower.Crew.Count} und {second.Crew.Count})");

        // Anlegen und Übertreten, ohne Sturmleitern
        Fresh(); Ring(Kind.Wall); var guard = U(Kind.Archer, 9, 14, 0); guard.Up = true; guard.MaxHp = guard.Hp = 60; tower = Tower(5, 3); Check(tower.Crew.Count == 8, "fünf Schwertkämpfer und drei Schützen sind an Bord"); var crew = tower.Crew.ToArray(); Go(tower, Cmd.Attack, 9, 14, Piece(9, 14).Id);
        Check(Step(1200, () => tower.Bridge == World.BridgeTicks), "der Turm legt an der Mauer an"); Check(At(tower, 9, 15) && tower.Facing == 3 && w.Ramp[(oy + 15) * w.Size + ox + 9] != 0, "gerade davor, die Brücke zur Mauer"); Step(120); Check(crew.Count(c => c.Kind == Kind.Swordsman && c.Up && c.Inside == 0) == 5, "alle Schwertkämpfer sind auf der Mauer: " + crew.Count(c => c.Kind == Kind.Swordsman && c.Up && c.Inside == 0));
        Check(tower.Crew.Count == 3 && tower.Crew.All(c => c.Kind == Kind.Archer), "drei Schützen bleiben oben im Turm"); Check(Step(400, () => guard.Dead), "sie erschlagen den Wächter"); var late = U(Kind.Spearman, 12, 22); Go(late, Cmd.Move, 11, 11); Check(Step(900, () => At(late, 11, 11) && !late.Up), "Fußvolk zu Fuß steigt durch den Turm über die Mauer in die Burg");
        var peasant = U(Kind.Settler, 10, 22); Go(peasant, Cmd.Move, 9, 9); Step(700); Check(peasant.Y >> 10 > oy + 14, "Siedler nicht"); var own = U(Kind.Spearman, 9, 11, 0); Go(own, Cmd.Move, 9, 20); Step(500); Check(own.Y >> 10 < oy + 15, "Verteidiger kommen nicht durch den fremden Turm hinaus");
        Go(tower, Cmd.Unload, 0, 0); Step(200); Check(tower.Crew.Count == 0 && crew.Where(c => c.Kind == Kind.Archer).All(c => c.Up), "„Aussteigen“ schickt am angelegten Turm auch die Schützen auf die Mauer"); Go(tower, Cmd.Move, 9, 21); Step(10); Check(w.Ramp[(oy + 15) * w.Size + ox + 9] == 0 && tower.Bridge > 0 && At(tower, 9, 15), "vor dem Wegfahren hebt sich die Brücke"); Check(Step(700, () => At(tower, 9, 21) && tower.Bridge == 0), "dann fährt der Turm davon");
        var inside = U(Kind.Swordsman, 9, 14); inside.Up = true; Go(inside, Cmd.Move, 9, 9); Check(Step(500, () => At(inside, 9, 9) && !inside.Up), "wer oben ist, seilt sich innen ab");

        // Angriffsmarsch: Turm und Mineure finden selbst, was im Weg steht
        Fresh(); Ring(Kind.Wall); var goal = B(Kind.Hut, 8, 8); tower = Tower(6, 2); crew = tower.Crew.ToArray(); Go(tower, Cmd.AttackMove, 9, 9); Check(Step(1500, () => tower.Bridge == World.BridgeTicks), "im Angriffsmarsch legt der Turm von selbst an"); Check(Step(1500, () => goal.Hp < goal.MaxHp), "und die Besatzung zieht weiter zum Ziel");
        Fresh(); goal = B(Kind.Hut, 8, 8); tower = Tower(6, 2); crew = tower.Crew.ToArray(); Go(tower, Cmd.AttackMove, 9, 12); Check(Step(1500, () => tower.Crew.Count == 0), "ohne Mauer im Weg steigen am Ziel alle aus"); Check(Step(900, () => goal.Hp < goal.MaxHp), "und kämpfen dort");

        // Schützen auf der Plattform
        Fresh(); tower = Tower(0, 3); var mark = U(Kind.Spearman, 9, 16, 0); mark.MaxHp = mark.Hp = 2000; Step(300); int three = 2000 - mark.Hp; Fresh(); tower = Tower(0, 6); mark = U(Kind.Spearman, 9, 16, 0); mark.MaxHp = mark.Hp = 2000; Step(300); int six = 2000 - mark.Hp; Check(three > 0 && Math.Abs(six - three) <= three / 4, $"drei Schützen feuern vom Turm, mehr haben oben keinen Platz ({three} und {six} Schaden)");

        // Graben hält den Turm auf, bis ihn jemand zuschüttet
        Fresh(); Ring(Kind.Wall); Ring(Kind.Moat, 3, 15); Step(1); tower = Tower(4, 0); Check(!w.DockSpot(tower, Piece(9, 14), out _, out _, out _), "ein Graben vor der Mauer hält den Turm auf"); Go(tower, Cmd.AttackMove, 9, 9); var diggers = Men(Kind.Spearman, 4, 8, 19); Order(diggers, Cmd.AttackMove, 9, 9); Check(Step(3000, () => tower.Bridge == World.BridgeTicks), "ist er zugeschüttet, legt der Turm an");

        // Zerstörung mit Besatzung
        Fresh(); tower = Tower(5, 3); crew = tower.Crew.ToArray(); tower.Hp = 1; var ram = U(Kind.Swordsman, 9, 19, 0); Go(ram, Cmd.Attack, 0, 0, tower.Id); Check(Step(300, () => tower.Dead), "ein Turm lässt sich zerschlagen"); Step(2); Check(crew.All(c => w.Units.Contains(c) && c.Inside == 0 && c.Hp < c.MaxHp && c.Hp > 0), "die Besatzung rettet sich verletzt hinaus");
        Fresh(); Ring(Kind.Wall); tower = Tower(5, 0); Go(tower, Cmd.Attack, 9, 14, Piece(9, 14).Id); Step(1200, () => tower.Bridge == World.BridgeTicks); int at = (oy + 15) * w.Size + ox + 9; bool open = w.Ramp[at] != 0; w.Execute(new Command { Type = Cmd.Delete, Player = 1, Ids = new[] { tower.Id } }); Step(3); Check(open && tower.Dead && w.Ramp[at] == 0, "mit dem Turm verschwindet der Übergang");

        // Mineure
        int Dig(int men, Kind what = Kind.Wall) { Fresh(); if (what == Kind.Wall) Ring(Kind.Wall); else B(what, 8, 13); Step(1); var team = Men(Kind.Sapper, men, 8, 21); Order(team, Cmd.Attack, 9, 14, Piece(9, 14).Id); var t = Piece(9, 14); int t0 = w.Tick; return Step(4000, () => t.Dead || t.Hp <= t.MaxHp - World.CaveIn) ? w.Tick - t0 : -1; }
        int one = Dig(1); Check(one > 0, $"ein Mineur bringt die Mauer in {one / 20.0:0} s zum Einsturz"); Step(5); Check(Piece(9, 14) == null && Piece(8, 14) == null && Piece(10, 14) == null && Piece(6, 14) != null, "samt den Nachbarstücken, weiter weg bleibt sie stehen"); Check(w.Units.Count(u => u.Kind == Kind.Sapper) == 1 && !w.Buildings.Exists(b => b.Kind == Kind.Tunnel), "der Mineur kommt heil heraus, der Eingang verschwindet");
        int trio = Dig(3); Check(trio > 0 && trio < one * 3 / 4, $"drei graben schneller: {trio / 20.0:0} s"); int keep = Dig(1, Kind.Bastion); Check(keep > 0, "auch Bastionen lassen sich untergraben");
        Fresh(); Ring(Kind.Wall); var sapper = U(Kind.Sapper, 9, 21); Go(sapper, Cmd.Attack, 9, 14, Piece(9, 14).Id); Check(Step(900, () => w.Buildings.Exists(b => b.Kind == Kind.Tunnel)), "ein Stolleneingang entsteht"); var dig = w.Buildings.Find(b => b.Kind == Kind.Tunnel); Check(dig.TX == ox + 9 && dig.TY - oy - 14 >= World.MineMin && dig.Crew.Contains(sapper) && !w.Units.Contains(sapper), $"{dig.TY - oy - 14} Felder vor der Mauer, der Mineur steckt darin");
        w.Players[1].Defeated = false; Step(400); int reach = w.Reach(dig); Check(reach > 0, $"der Stollen wächst ({reach / 1024.0:0.0} Felder)"); int stands = w.Buildings.Count(b => b.Kind == Kind.Wall); B(Kind.Moat, 9, 15); bool flood = false; Step(3000, () => { flood |= w.Events.Exists(e => e.Type == Ev.Flood); w.Events.Clear(); return dig.Dead; }); Step(3); Check(flood && w.Units.Contains(sapper) && sapper.Hp < sapper.MaxHp && w.Buildings.Count(b => b.Kind == Kind.Wall) == stands, "ein Graben auf seinem Weg flutet den Stollen, die Mauer steht noch");
        Fresh(); Ring(Kind.Wall); Ring(Kind.Moat, 3, 15); Step(1); sapper = U(Kind.Sapper, 9, 21); Check(!w.MineSpot(sapper, Piece(9, 14), out _, out _), "unter einem Graben hindurch gräbt niemand");
        Fresh(); Ring(Kind.Wall); sapper = U(Kind.Sapper, 9, 21); Go(sapper, Cmd.Attack, 9, 14, Piece(9, 14).Id); Step(900, () => w.Buildings.Exists(b => b.Kind == Kind.Tunnel)); dig = w.Buildings.Find(b => b.Kind == Kind.Tunnel); dig.Hp = 1; var sortie = U(Kind.Swordsman, 9, 18, 0); Go(sortie, Cmd.Attack, 0, 0, dig.Id); Check(Step(300, () => dig.Dead), "ein Ausfall zerstört den Eingang"); Step(2); Check(w.Units.Contains(sapper) && sapper.Hp < sapper.MaxHp, "und treibt den Mineur hinaus");
        Fresh(); Ring(Kind.Wall); goal = B(Kind.Hut, 8, 8); crowd = Men(Kind.Sapper, 2, 8, 24); Order(crowd, Cmd.AttackMove, 9, 9); Check(Step(3000, () => w.Buildings.Count(b => b.Kind == Kind.Wall) < 40), "im Angriffsmarsch graben Mineure von selbst"); Check(Step(1500, () => goal.Hp < goal.MaxHp), "und ziehen durch die Bresche weiter");
        Fresh(); goal = B(Kind.Hut, 8, 8); sapper = U(Kind.Sapper, 9, 14); Go(sapper, Cmd.Attack, 0, 0, goal.Id); Step(200); int hits = goal.MaxHp - goal.Hp; var spear = U(Kind.Spearman, 9, 14); Fresh(); goal = B(Kind.Hut, 8, 8); spear = U(Kind.Spearman, 9, 14); Go(spear, Cmd.Attack, 0, 0, goal.Id); Step(200); Check(hits > (goal.MaxHp - goal.Hp) * 2, $"mit der Hacke gegen Häuser: {hits} statt {goal.MaxHp - goal.Hp}");

        // Im Stollen versteckt heißt nicht besiegt; Besiegte verschwinden auch aus Türmen
        Fresh(); Ring(Kind.Wall); sapper = U(Kind.Sapper, 9, 21); Go(sapper, Cmd.Attack, 9, 14, Piece(9, 14).Id); Step(900, () => sapper.Inside != 0); foreach (var e in w.Units) if (e.Owner == 1) e.Dead = true; Step(30); int alive = w.Players[1].Pop; Check(!w.Players[1].Defeated && alive >= 1, "wer noch Leute im Stollen hat, ist nicht besiegt");

        // Gedränge: Viele wollen denselben Aufgang hinauf oder hinunter und dürfen sich nicht gegenseitig aufhalten
        string Rush(string way, int men, int limit, out bool ok)
        {
            Fresh(way == "Leitern"); Ring(Kind.Wall); if (way.StartsWith("Treppe")) B(Kind.Stair, 9, 13); Entity t = null; bool down = way == "Seil" || way == "Turm hinab", both = way == "Gegenverkehr" || way == "Wachen im Weg", gap = way == "Durchgang", mixed = way == "Treppe beidseits"; Step(1);
            if (gap) { w.Execute(new Command { Type = Cmd.Delete, Player = 0, Ids = new[] { Piece(9, 14).Id } }); Step(2); }
            if (way == "Wachen im Weg") { for (int i = 0; i < 5; i++) { var g = U(Kind.Archer, 7 + i, 14); g.Up = true; } Step(20); }
            if (way == "Turm" || way == "Turm hinab") { t = Tower(1, 0); Go(t, Cmd.Attack, 9, 14, Piece(9, 14).Id); Step(1200, () => t.Bridge == World.BridgeTicks); Step(60); }
            var all = new List<Entity>(); for (int i = 0; i < men; i++) { var u = mixed ? U(Kind.Swordsman, 6 + i % 7, i % 2 == 0 ? 14 : 10) : gap ? U(Kind.Swordsman, 7 + i / 2 % 5, i % 2 == 0 ? 11 - i / 10 : 17 + i / 10) : down || both ? U(Kind.Swordsman, both ? i % 2 == 0 ? 5 : 13 : 6 + i % 7, 14) : U(Kind.Swordsman, 6 + i % 7, way == "Treppe" ? 11 - i / 7 : 19 + i / 7); u.Up = down || both || mixed && i % 2 == 0; u.MaxHp = u.Hp = 9999; all.Add(u); }
            if (!down && !both && !gap && !way.StartsWith("Treppe")) for (int i = 0; i < 4; i++) { var f = U(Kind.Spearman, 7 + i + i / 2, 16, 0); f.MaxHp = f.Hp = 9999; }
            if (gap) { foreach (int side in new[] { 0, 1 }) Order(all.Where((u, i) => i % 2 == side), Cmd.Move, 9, side == 0 ? 19 : 9); } else foreach (var u in all) if (mixed) Go(u, Cmd.Move, u.X >> 10 == ox + 9 ? 8 : (u.X >> 10) - ox, u.Up ? 9 : 14); else if (both) Go(u, Cmd.Move, u.X >> 10 == ox + 5 ? 13 : 5, 14); else Go(u, Cmd.Move, 9, down ? 19 : 14); int t0 = w.Tick;
            bool There(Entity u) => mixed ? u.Up == (all.IndexOf(u) % 2 == 1) : gap ? all.IndexOf(u) % 2 == 0 ? u.Y >> 10 > oy + 15 : u.Y >> 10 < oy + 13 : both ? Math.Abs((u.X >> 10) - (u.DestX >> 10)) <= 2 && u.Up : down ? !u.Up && u.Climb == 0 : u.Up; ok = Step(limit * 20, () => all.All(There)); return $"{way}, {men} Mann: {all.Count(There)} nach {(w.Tick - t0) / 20.0:0} s";
        }
        foreach (var (way, men, limit) in new[] { ("Turm", 6, 12), ("Turm", 30, 30), ("Leitern", 6, 15), ("Leitern", 30, 25), ("Treppe", 14, 30), ("Seil", 12, 20), ("Turm hinab", 12, 20), ("Gegenverkehr", 10, 30), ("Wachen im Weg", 4, 20), ("Durchgang", 12, 25), ("Durchgang", 30, 40), ("Treppe beidseits", 12, 40) }) { string what = Rush(way, men, limit, out bool ok); Check(ok, "im Gedränge " + what); }

        // Wiederholbarkeit
        uint Play() { Fresh(true); Ring(Kind.Wall); B(Kind.Stair, 9, 13); for (int i = 0; i < 5; i++) Go(U(Kind.Archer, 7 + i, 9, 0), Cmd.Move, 7 + i, 14); for (int i = 0; i < 3; i++) U(Kind.Swordsman, 7 + i, 10, 0); B(Kind.Hut, 11, 7); var a = Tower(5, 3, 7, 21); var b = Tower(6, 2, 12, 21); Order(new[] { a, b }, Cmd.AttackMove, 9, 9); Order(Men(Kind.Sapper, 4, 16, 19), Cmd.Attack, 14, 9, Piece(14, 9).Id); Order(Men(Kind.Spearman, 6, 5, 22), Cmd.AttackMove, 9, 9); Step(1800); return w.Checksum(); }
        Check(Play() == Play(), "die Belagerung läuft auf jedem Rechner gleich ab");
    }
}
