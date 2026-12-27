using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Wachen auf der Mauer bleiben oben, Rammböcke davor: 0 verteidigt eine Burg mit Treppe (9,13) und Tor (9,4), 1 greift von Norden an.</summary>
    static void GuardTests()
    {
        Console.WriteLine("Wachen und Rammböcke"); const int F = 1024; World w = null; int ox = 0, oy = 0; bool dbg = Environment.GetEnvironmentVariable("DBG") != null;
        void Fresh(bool gate = true, bool stair = true, int rules = GameSetup.Latest)
        {
            var s = Setup(2, 5, MapType.Freiland); s.PointLimit = 0; s.Rules = rules; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; w = new World(s);
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 9999; } const int n = 32; ox = oy = w.Size / 2 - n / 2;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) if (e.X >> 10 >= ox && e.X >> 10 < ox + n && e.Y >> 10 >= oy && e.Y >> 10 < oy + n) e.Dead = true; w.Markers.RemoveAll(e => e.Dead);
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int t = (oy + b) * w.Size + ox + a; w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; }
            for (int i = 4; i <= 14; i++) { if (i != 9 || !gate) B(Kind.Wall, i, 4); B(Kind.Wall, i, 14); if (i > 4 && i < 14) { B(Kind.Wall, 4, i); B(Kind.Wall, 14, i); } }
            if (gate) B(Kind.Gate, 9, 4); if (stair) B(Kind.Stair, 9, 13); Step(2);
        }
        Entity B(Kind k, int x, int y, int owner = 0) => w.AddBuilding(k, owner, ox + x, oy + y, true);
        // Gegnerische Heilkundige sind hier nur Köder: Sie bekehren niemanden
        Entity U(Kind k, int x, int y, int owner = 1) { var e = w.AddUnit(k, owner, (ox + x) * F + 512, (oy + y) * F + 512); if (k == Kind.Healer && owner == 1) e.Devout = int.MaxValue; return e; }
        Entity Top(Kind k, int x, int y, int owner = 0) { var u = U(k, x, y, owner); u.Up = true; return u; }
        Entity Tough(Entity e, int hp = 99999) { e.MaxHp = e.Hp = hp; return e; }
        void Order(IEnumerable<Entity> who, Cmd c, int x, int y, int target = 0) { var l = who.ToArray(); w.Execute(new Command { Type = c, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = (ox + x) * F + 512, Y = (oy + y) * F + 512, Target = target }); }
        void Go(Entity e, Cmd c, int x, int y, int target = 0) => Order(new[] { e }, c, x, y, target);
        bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { w.Step(null); if (done != null && done()) return true; } return done == null; }
        bool At(Entity e, int x, int y) => e.X >> 10 == ox + x && e.Y >> 10 == oy + y;
        bool Inside(Entity e) => e.X >> 10 >= ox + 4 && e.X >> 10 <= ox + 14 && e.Y >> 10 >= oy + 4 && e.Y >> 10 <= oy + 14;
        Entity Piece(int x, int y) => w.Get(w.Occ[(oy + y) * w.Size + ox + x]);
        string Where(IEnumerable<Entity> l) => string.Join(" ", l.Select(e => $"{(e.X >> 10) - ox},{(e.Y >> 10) - oy}{(e.Up ? "o" : "")}"));

        // Angriff von oben: Wer nicht herankommt, rückt auf dem Wehrgang nach und steigt nicht hinab
        Fresh(); var bows = Enumerable.Range(4, 11).Select(x => Top(Kind.Archer, x, 14)).Concat(new[] { Top(Kind.Archer, 4, 6), Top(Kind.Archer, 14, 6) }).ToArray(); var ram = Tough(U(Kind.Healer, 9, 18)); bool all = true;
        Order(bows, Cmd.Attack, 0, 0, ram.Id); for (int i = 0; i < 1200; i++) { w.Step(null); all &= bows.All(b => b.Up); if (dbg && i % 60 == 0) Console.WriteLine($"{i}: {Where(bows)} | {string.Join(" ", bows.Select(b => $"{b.Order}{(b.Auto ? "a" : "")}{w.Tick - b.LastAttackTick}/{b.SpotX - ox},{b.SpotY - oy}"))}"); } Check(all, "Bogenschützen auf der Mauer bleiben beim Angriff oben: " + Where(bows)); Check(bows.All(b => w.Tick - b.LastAttackTick < 200), "und alle kommen zum Schuss");
        // Das Ziel zieht sich zurück
        Fresh(); bows = Enumerable.Range(6, 6).Select(x => Top(Kind.Archer, x, 14)).ToArray(); var foe = Tough(U(Kind.Spearman, 9, 19)); Order(bows, Cmd.Attack, 0, 0, foe.Id); Step(100); Go(foe, Cmd.Move, 9, 30); all = true; for (int i = 0; i < 900; i++) { w.Step(null); all &= bows.All(b => b.Up); }
        Check(all, "läuft das Ziel davon, setzt ihm niemand nach: " + Where(bows)); Go(foe, Cmd.Move, 9, 18); int hp = foe.Hp; Step(500); Check(foe.Hp < hp, "kommt es wieder, wird es weiter beschossen");
        // Von selbst
        Fresh(); bows = Enumerable.Range(6, 6).Select(x => Top(Kind.Crossbow, x, 14)).ToArray(); foe = Tough(U(Kind.Archer, 9, 20)); Go(foe, Cmd.Attack, 0, 0, bows[2].Id); all = true; for (int i = 0; i < 900; i++) { w.Step(null); if (i == 300) Go(foe, Cmd.Move, 9, 28); if (i == 600) Go(foe, Cmd.Move, 9, 20); all &= bows.All(b => b.Up); } Check(all, "auch ohne Befehl bleiben Wachen oben: " + Where(bows));

        // Gruppen: Alle Plätze liegen auf der Seite, auf die geklickt wurde
        Fresh(); bows = Enumerable.Range(4, 11).Select(x => Top(Kind.Archer, x, 14)).ToArray(); Order(bows, Cmd.Move, 11, 12); Step(1500); Check(bows.All(b => !b.Up && Inside(b)), "ins Burginnere geschickt, landet niemand draußen: " + Where(bows));
        int Astray(int rules) { Fresh(rules: rules); var l = Enumerable.Range(5, 8).SelectMany(x => new[] { U(Kind.Spearman, x, 9, 0), U(Kind.Archer, x, 8, 0), U(Kind.Crossbow, x, 7, 0) }).ToArray(); Order(l, Cmd.Move, 11, 13); Step(1800); return l.Count(e => !Inside(e)); }
        int before = Astray(1), after = Astray(2); Check(before > 0 && after == 0, $"24 Mann dicht hinter die Mauer geschickt: {after} stehen davor (früher {before})"); Entity[] men;
        Fresh(); men = Enumerable.Range(6, 6).SelectMany(x => new[] { U(Kind.Spearman, x, 20), U(Kind.Archer, x, 21) }).ToArray(); Order(men, Cmd.Move, 9, 16); Step(900); Check(men.All(m => m.Y >> 10 > oy + 14), "Plätze vor der Mauer bleiben davor: " + Where(men));

        // Hinunter geht es, wenn man will: über Treppe und Tor, das Seil nur ohne andere Wahl
        Fresh(); var one = Top(Kind.Archer, 8, 14); Go(one, Cmd.Move, 8, 20); bool rope = false; Check(Step(2500, () => { rope |= !one.Up && one.Climb > 0; return At(one, 8, 20); }) && !rope, "hinausgeschickt, geht der Schütze über Treppe und Tor");
        Fresh(false, false); one = Top(Kind.Archer, 8, 14); Go(one, Cmd.Move, 8, 20); Check(Step(900, () => At(one, 8, 20)), "ohne Tor lässt er sich am Seil hinab");
        // Ausfall: Nahkämpfer verlassen die Mauer nur auf Befehl und kehren danach auf ihren Posten zurück
        Fresh(); var sword = Tough(Top(Kind.Swordsman, 7, 14)); foe = U(Kind.Archer, 7, 18); Tough(foe, 60); Go(sword, Cmd.Attack, 0, 0, foe.Id); Check(Step(3000, () => foe.Dead), "ein Schwertkämpfer von der Mauer erreicht den Feind vor der Burg"); Check(Step(3000, () => sword.Up && At(sword, 7, 14)), "und steht danach wieder auf seinem Posten: " + Where(new[] { sword }));
        Fresh(); sword = Top(Kind.Swordsman, 7, 14); foe = Tough(U(Kind.Archer, 7, 18)); all = true; for (int i = 0; i < 600; i++) { w.Step(null); all &= sword.Up; } Check(all, "ohne Befehl steigt er niemandem nach");
        // Außer Reichweite: warten, dann zurück auf den Posten und wieder wachsam sein
        Fresh(); bows = new[] { Top(Kind.Archer, 4, 7), Top(Kind.Archer, 14, 7) }; foe = Tough(U(Kind.Spearman, 9, 26)); Order(bows, Cmd.Attack, 0, 0, foe.Id); int north = 0; for (int i = 0; i < 900; i++) { w.Step(null); north = Math.Max(north, bows.Min(b => (b.Y >> 10) - oy)); }
        Check(north >= 13 && At(bows[0], 4, 7) && At(bows[1], 14, 7) && bows.All(b => b.Up), $"unerreichbares Ziel: Sie rücken ihm auf der Mauer entgegen (bis Reihe {north}) und gehen dann zurück: " + Where(bows)); var sly = Tough(U(Kind.Spearman, 9, 26)); Order(bows, Cmd.Attack, 0, 0, sly.Id); Step(200); var near = Tough(U(Kind.Spearman, 4, 17)); hp = near.Hp; Step(200); Check(near.Hp < hp, "wer dabei in Reichweite kommt, wird beschossen");
        // Heiler
        Fresh(); var nun = Top(Kind.Healer, 8, 14); var hurt = Tough(U(Kind.Spearman, 8, 19, 0), 200); hurt.Hp = 50; all = true; for (int i = 0; i < 600; i++) { w.Step(null); all &= nun.Up; } Check(all, "Heilkundige klettern nicht zu Verwundeten hinaus"); var mate = Top(Kind.Archer, 11, 14); mate.Hp = 10; Check(Step(600, () => mate.Hp > 20) && nun.Up, "versorgen aber, wer mit ihnen oben steht");

        // Rammbock: steht gerade vor der Mauer, der Rumpf frei davor (0,77 Felder lang), der Kopf trifft sie eben
        double Gap(Entity r) => (r.Y - (oy + 15) * F) / 1024.0;      // Abstand der Mitte von der Nordwand
        (double, double, int) Watch(int ticks, params Entity[] rams) { double lo = 99, hi = 0; int blows = 0; for (int i = 0; i < ticks; i++) { w.Step(null); foreach (var r in rams) if (!r.Dead && r.LastAttackTick == w.Tick - 1) { blows++; lo = Math.Min(lo, Gap(r)); hi = Math.Max(hi, Gap(r)); } } return (lo, hi, blows); }
        void Hard() { foreach (var b in w.Buildings) { b.MaxHp = b.Hp = 999999; } }
        Fresh(); Hard(); ram = U(Kind.Ram, 7, 24); Go(ram, Cmd.Attack, 0, 0, Piece(9, 14).Id); var (lo, hi, blows) = Watch(1500, ram); Check(blows > 10 && lo > 1.25 && hi < 1.42 && Math.Abs(ram.X - (ox + 9) * F - 512) < 100, $"der Rammbock hält Abstand zur Mauer ({lo:0.00}–{hi:0.00} Felder, {blows} Stöße) und steht gerade davor");
        Fresh(); Hard(); ram = U(Kind.Ram, 9, 15); ram.Y = (oy + 15) * F + 60; Go(ram, Cmd.Attack, 0, 0, Piece(9, 14).Id); (lo, _, blows) = Watch(400, ram); Check(blows > 2 && lo > 1.25, $"steht er zu dicht, rollt er erst zurück ({lo:0.00})");
        Fresh(); Hard(); ram = U(Kind.Ram, 9, 22); men = Enumerable.Range(0, 14).Select(i => Tough(U(Kind.Spearman, 6 + i % 7, 23 + i / 7))).ToArray(); Order(men.Append(ram), Cmd.AttackMove, 9, 9); (lo, hi, blows) = Watch(1500, ram); Check(blows > 6 && lo > 1.25 && hi < 1.45, $"auch im Gedränge schiebt ihn niemand in die Mauer ({lo:0.00}–{hi:0.00}, {blows} Stöße)");
        // Zu dritt an einer Bresche, der vierte sucht sich eine andere Stelle
        int Breach(int count, int rules) { Fresh(rules: rules); var l = Enumerable.Range(0, count).Select(i => U(Kind.Ram, 6 + 2 * i, 21)).ToArray(); var t = Piece(9, 14); Order(l, Cmd.Attack, 0, 0, t.Id); int t0 = w.Tick; return Step(4000, () => t.Dead) ? w.Tick - t0 : -1; }
        Fresh(); Hard(); var trio = Enumerable.Range(0, 4).Select(i => U(Kind.Ram, 6 + 2 * i, 21)).ToArray(); Order(trio, Cmd.Attack, 0, 0, Piece(9, 14).Id); (lo, hi, blows) = Watch(1200, trio); double tight = 99; foreach (var a in trio) foreach (var b in trio) if (a.Id < b.Id) tight = Math.Min(tight, Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2)) / 1024);
        Check(trio.All(r => w.Tick - r.LastAttackTick < 100) && lo > 1.25 && tight > .9, $"vier Rammböcke stoßen Schulter an Schulter ({tight:0.00} Felder auseinander, {lo:0.00}–{hi:0.00} vor der Mauer): " + Where(trio));
        int now3 = Breach(3, 2), old3 = Breach(3, 1), now1 = Breach(1, 2), old1 = Breach(1, 1); Check(now3 > 0 && now3 < old3 * 5 / 4 && now1 > 0 && now1 < old1 * 5 / 4, $"Bresche zu dritt nach {now3 / 20.0:0} s (früher {old3 / 20.0:0}), allein nach {now1 / 20.0:0} s (früher {old1 / 20.0:0})");
        // Ziel hinter der Mauer: Er rammt die Mauer, statt hineinzufahren, und zieht dann durch die Bresche
        (double, int, bool, int) Hunt(int rules)
        {
            Fresh(rules: rules); var hut = B(Kind.Hut, 8, 9); ram = Tough(U(Kind.Ram, 9, 24)); Go(ram, Cmd.Attack, 0, 0, hut.Id); double nearest = 99; bool whole = true; int went = 0, t0 = w.Tick;
            for (int i = 0; i < 5000 && !hut.Dead; i++) { w.Step(null); whole &= w.Buildings.Count(b => b.Kind == Kind.Wall) >= 39; if (whole) nearest = Math.Min(nearest, Gap(ram)); if (ram.LastAttackTick == w.Tick - 1 && ram.Target == hut.Id) went++; } return (nearest, went, hut.Dead, w.Tick - t0);
        }
        var (nearest, went, down, took) = Hunt(2); var was = Hunt(1); Check(nearest > 1.2 && went > 0 && down, $"ein Haus hinter der Mauer: erst die Mauer (nächster Abstand {nearest:0.00}, früher {was.Item1:0.00}), dann das Haus ({went} Stöße, früher {was.Item2}; nach {took / 20} s, früher {was.Item4 / 20})");
        // Enge: Wo der Platz nicht reicht, stößt er trotzdem
        Fresh(); Hard(); for (int i = 2; i <= 16; i++) if (i != 2) B(Kind.Palisade, i, 16, 1); ram = U(Kind.Ram, 2, 15); Go(ram, Cmd.Attack, 0, 0, Piece(9, 14).Id); (_, _, blows) = Watch(1500, ram); Check(blows > 5, $"in einer Gasse von einem Feld stößt er trotzdem ({blows} Stöße)");
        Fresh(); Hard(); for (int i = 3; i <= 15; i++) B(Kind.Moat, i, 15); Step(1); ram = U(Kind.Ram, 9, 20); Go(ram, Cmd.Attack, 0, 0, Piece(9, 14).Id); (_, _, blows) = Watch(900, ram); Check(blows == 0, "über einen Graben hinweg trifft er nicht");
        // Fahren und Abstellen
        Fresh(); Hard(); ram = U(Kind.Ram, 1, 16); Go(ram, Cmd.Move, 19, 16); double close = 99; for (int i = 0; i < 1200; i++) { w.Step(null); if (ram.X > (ox + 5) * F && ram.X < (ox + 14) * F) close = Math.Min(close, Gap(ram)); } Check(ram.X >> 10 >= ox + 18 && close > .9, $"fährt er an der Mauer entlang, hält er Abstand ({close:0.00})");
        Fresh(); Hard(); var train = new[] { U(Kind.Ram, 7, 22), U(Kind.Catapult, 9, 22), U(Kind.Cannon, 11, 22), U(Kind.SiegeTower, 13, 22), U(Kind.BoltThrower, 5, 22) }; Order(train, Cmd.Move, 9, 15); Step(1500); tight = 99; foreach (var a in train) foreach (var b in train) if (a.Id < b.Id) tight = Math.Min(tight, Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2)) / 1024);
        Check(train.All(e => Gap(e) > 1.2) && tight > 1.5, $"Geräte parken neben der Mauer und nebeneinander ({train.Min(Gap):0.00} vor der Mauer, {tight:0.00} auseinander): " + Where(train));
        Fresh(); Hard(); train = new[] { U(Kind.Ram, 7, 22), U(Kind.Catapult, 9, 22), U(Kind.SiegeTower, 13, 22) }; Order(train, Cmd.Move, 9, 14); Step(1500); Check(train.All(e => Gap(e) > 1.2 && Gap(e) < 5), $"auf die Mauer selbst geschickt, halten sie davor an ({train.Min(Gap):0.00}): " + Where(train));
        // Marsch auf ein Haus in der geschlossenen Burg: Der Turm legt dort an, wo er herkommt
        foreach (var (px, py, name) in new[] { (9, 25, "Norden"), (25, 9, "Osten"), (9, -5, "Süden"), (-6, 9, "Westen") })
        {
            Fresh(false); Hard(); B(Kind.Hut, 8, 9); var tower = Tough(U(Kind.SiegeTower, px, py)); Go(tower, Cmd.AttackMove, 9, 9); bool docks = Step(2400, () => tower.RampAt >= 0); int dx = (tower.X >> 10) - ox, dy = (tower.Y >> 10) - oy;
            Check(docks && (py > 20 ? dy == 15 : py < 0 ? dy == 3 : px > 20 ? dx == 15 : dx == 3), $"ein Belagerungsturm aus {name} legt auf seiner Seite an: {dx},{dy}");
        }
        Fresh(); ram = U(Kind.Ram, 9, 9, 0); Go(ram, Cmd.Move, 9, 1); Check(Step(1500, () => At(ram, 9, 1)), "durchs eigene Tor kommt er weiterhin");
        uint Again() { Fresh(); var l = Enumerable.Range(0, 3).Select(i => U(Kind.Ram, 6 + 2 * i, 21)).Concat(Enumerable.Range(0, 8).Select(i => U(Kind.Spearman, 5 + i, 23))).ToArray(); var g = Enumerable.Range(5, 9).Select(x => Top(Kind.Archer, x, 14)).ToArray(); Order(l, Cmd.AttackMove, 9, 9); Step(300); Order(g, Cmd.Attack, 0, 0, l[1].Id); Step(1500); return w.Checksum(); }
        Check(Again() == Again(), "Sturm und Abwehr laufen auf jedem Rechner gleich ab");
    }
}
