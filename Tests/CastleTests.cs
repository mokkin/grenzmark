using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Burgbau: jede Regel an einer kleinen gestellten Lage auf freiem Feld.</summary>
    static void CastleTests()
    {
        Console.WriteLine("Burgbau"); const int F = 1024; World w = null; int ox = 0, oy = 0;
        // Leeres Feld ohne Computer: 0 verteidigt, 1 greift an
        void Fresh(bool ladders = false)
        {
            var s = Setup(2, 5, MapType.Freiland); s.PointLimit = 0; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; w = new World(s);
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 9999; } w.Players[1].Techs[(int)Tech.Ladders] = ladders; const int n = 24; ox = oy = w.Size / 2 - n / 2;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) if (e.X >> 10 >= ox && e.X >> 10 < ox + n && e.Y >> 10 >= oy && e.Y >> 10 < oy + n) e.Dead = true; w.Markers.RemoveAll(e => e.Dead);
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int t = (oy + b) * w.Size + ox + a; w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; }
        }
        Entity B(Kind k, int x, int y, int owner = 0) => w.AddBuilding(k, owner, ox + x, oy + y, true);
        Entity U(Kind k, int x, int y, int owner = 0) => w.AddUnit(k, owner, (ox + x) * F + 512, (oy + y) * F + 512);
        void Go(Entity e, Cmd c, int x, int y, int target = 0) => w.Execute(new Command { Type = c, Player = (byte)e.Owner, Ids = new[] { e.Id }, X = (ox + x) * F + 512, Y = (oy + y) * F + 512, Target = target });
        bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { w.Step(null); if (done != null && done()) return true; } return done == null; }
        bool At(Entity e, int x, int y) => e.X >> 10 == ox + x && e.Y >> 10 == oy + y;
        // Geschlossener Ring von (4,4) bis (14,14), Treppe innen an der Nordseite
        List<Entity> Ring(Kind k, int a = 4, int b = 14) { var l = new List<Entity>(); for (int i = a; i <= b; i++) { l.Add(B(k, i, a)); l.Add(B(k, i, b)); if (i > a && i < b) { l.Add(B(k, a, i)); l.Add(B(k, b, i)); } } return l; }

        Fresh(); Ring(Kind.Wall); var stair = B(Kind.Stair, 9, 13); Check(stair.Facing == 2, "Treppe steigt zur Mauer hin an");
        var bow = U(Kind.Archer, 9, 9); var knight = U(Kind.Rider, 8, 9); Go(bow, Cmd.Move, 6, 14); Check(Step(900, () => bow.Up && At(bow, 6, 14)), "Schütze geht über die Treppe auf die Mauer"); Check(w.RangeOf(bow) > bow.Def.Range + F, "von oben größere Reichweite");
        Go(knight, Cmd.Move, 6, 14); Step(300); Check(!knight.Up, "Reiter bleiben unten"); Go(bow, Cmd.Move, 14, 6); Check(Step(1200, () => bow.Up && At(bow, 14, 6)), "Schütze folgt dem Wehrgang um die Ecken"); Go(bow, Cmd.Move, 9, 9); Check(Step(1500, () => !bow.Up && At(bow, 9, 9)), "und kommt über die Treppe wieder herunter");
        var men = new[] { U(Kind.Spearman, 8, 8), U(Kind.Archer, 10, 8), U(Kind.Settler, 9, 8), U(Kind.Swordsman, 11, 8) }; w.Execute(new Command { Type = Cmd.Move, Player = 0, Ids = men.Select(m => m.Id).ToArray(), X = (ox + 9) * F + 512, Y = (oy + 14) * F + 512 }); Step(900); Check(men.All(m => m.Up) && men.Select(m => m.X >> 10).Distinct().Count() == 4, "eine Gruppe verteilt sich auf der Mauer");

        // Nahkämpfer unten kommen nicht an die Verteidiger, sondern brechen die Mauer
        Fresh(); var ring = Ring(Kind.Wall); B(Kind.Stair, 9, 13); bow = U(Kind.Archer, 9, 9); Go(bow, Cmd.Move, 9, 14); Step(600); Check(bow.Up, "Schütze steht oben"); var sword = U(Kind.Swordsman, 9, 19, 1); int hp = bow.Hp; Go(sword, Cmd.Attack, 0, 0, bow.Id); sword.MaxHp = sword.Hp = 9999; Step(700); Check(bow.Hp == hp && !sword.Up, "Nahkämpfer erreichen die Mauerkrone nicht"); Check(ring.Exists(b => b.Hp < b.MaxHp), "sie schlagen stattdessen auf die Mauer ein");
        foreach (var b in ring) if (b.TX == ox + 9 && b.TY == oy + 14) { b.Hp = 1; } Check(Step(900, () => !bow.Up), "bricht das Mauerstück, stürzt der Schütze ab"); Check(bow.Hp <= hp - 25 || bow.Dead, "und verletzt sich dabei");

        // Sturmleitern
        Fresh(true); Ring(Kind.Wall); var foe = U(Kind.Swordsman, 9, 20, 1); var goal = B(Kind.Hut, 8, 8); Go(foe, Cmd.Move, 9, 14); Check(Step(700, () => foe.Up), "mit Sturmleitern kommt Fußvolk von außen auf die Mauer"); Go(foe, Cmd.Move, 11, 11); Check(Step(700, () => !foe.Up && At(foe, 11, 11)), "und innen wieder hinunter");
        Fresh(true); Ring(Kind.Wall); var def = U(Kind.Archer, 9, 9); B(Kind.Stair, 9, 13); Go(def, Cmd.Move, 9, 14); Step(500); foe = U(Kind.Swordsman, 9, 20, 1); foe.MaxHp = foe.Hp = 500; Go(foe, Cmd.Attack, 0, 0, def.Id); Check(Step(1500, () => def.Dead), "Leiterstürmer schlagen Schützen auf der Mauer");
        Fresh(true); Ring(Kind.Wall); var rider = U(Kind.Rider, 9, 20, 1); Go(rider, Cmd.Move, 9, 9); Step(600); Check(!rider.Up && rider.Y >> 10 > oy + 14, "Reiter helfen Leitern nicht");

        // Graben und Zugbrücke
        Fresh(); Ring(Kind.Moat); rider = U(Kind.Rider, 9, 20, 1); Go(rider, Cmd.Move, 9, 9); Step(600); Check(rider.Y >> 10 > oy + 14, "Graben hält Reiter auf"); var moat = w.Get(w.Occ[(oy + 14) * w.Size + ox + 9]); sword = U(Kind.Swordsman, 10, 18, 1); goal = B(Kind.Hut, 8, 8);
        Go(sword, Cmd.Attack, 0, 0, goal.Id); Check(Step(1500, () => w.Buildings.Count(b => b.Kind == Kind.Moat) < 40), "Fußvolk schüttet den Graben zu"); Check(Step(1500, () => goal.Hp < goal.MaxHp), "und zieht hinüber");
        Fresh(); Ring(Kind.Moat); Check(!w.CanPlace(0, Kind.Drawbridge, ox + 9, oy + 9) && w.CanPlace(0, Kind.Drawbridge, ox + 9, oy + 14) && !w.CanPlace(1, Kind.Drawbridge, ox + 9, oy + 14), "Zugbrücke nur auf dem eigenen Graben"); var smith = U(Kind.Settler, 9, 12);
        w.Execute(new Command { Type = Cmd.Build, Player = 0, Ids = new[] { smith.Id }, X = ox + 9, Y = oy + 14, Arg = (byte)Kind.Drawbridge }); Check(Step(900, () => w.Buildings.Exists(b => b.Kind == Kind.Drawbridge && b.Built)), "Zugbrücke gebaut"); knight = U(Kind.Rider, 9, 10); Go(knight, Cmd.Move, 9, 18); Check(Step(500, () => At(knight, 9, 18)), "eigene Reiter reiten hinüber"); rider = U(Kind.Rider, 12, 18, 1); rider.Def.ToString(); Go(rider, Cmd.Move, 9, 10); Step(400); Check(rider.Y >> 10 > oy + 14, "fremde nicht");
        var bridge = w.Buildings.Find(b => b.Kind == Kind.Drawbridge); w.Execute(new Command { Type = Cmd.Delete, Player = 0, Ids = new[] { bridge.Id } }); Step(3); Check(w.Buildings.Count(b => b.Kind == Kind.Moat) == 40, "unter der zerstörten Brücke liegt wieder der Graben");

        // Das Gerüst der Zugbrücke steht auf der Burgseite und der Pechkessel hängt nach außen, egal wo der eigene Startplatz liegt
        foreach (int side in new[] { 1, -1 })
        {
            Fresh(); for (int x = 4; x < 15; x++) { if (x != 9) B(Kind.Moat, x, 9); B(x == 9 ? Kind.Gate : x == 7 ? Kind.Cauldron : Kind.Wall, x, 9 + 2 * side); } B(Kind.Hut, 9, side > 0 ? 14 : 3); var span = B(Kind.Drawbridge, 9, 9);
            var pot = w.Get(w.Occ[(oy + 9 + 2 * side) * w.Size + ox + 7]); string where = side > 0 ? "Burg im Norden" : "Burg im Süden";
            Check(Grenzmark.Art.Models.Shape(w, span).yaw == (side > 0 ? 180 : 0), where + ": Zugbrücke öffnet sich zum Vorfeld"); Check(Grenzmark.Art.Models.Shape(w, pot).form >> 10 == (side > 0 ? 3 : 2), where + ": Pechkessel hängt nach außen");
        }

        // Fallgrube und Pech
        Fresh(); B(Kind.Trap, 9, 9); var own = U(Kind.Spearman, 9, 12); Go(own, Cmd.Move, 9, 6); Step(400); Check(own.Hp == own.MaxHp && w.Buildings.Exists(b => b.Kind == Kind.Trap), "eigene Leute gehen über die Fallgrube"); foe = U(Kind.Spearman, 9, 12, 1); foe.MaxHp = foe.Hp = 100; own.Dead = true; Go(foe, Cmd.Move, 9, 5); Step(400); Check(foe.Hp == 30 && !w.Buildings.Exists(b => b.Kind == Kind.Trap), "der Feind bricht ein, die Falle ist verbraucht");
        Fresh(); for (int i = 6; i < 12; i++) B(Kind.Pitch, i, 9); var group = Enumerable.Range(0, 4).Select(i => U(Kind.Spearman, 6 + i, 9, 1)).ToArray(); Step(60); Check(group.All(u => u.Hp == u.MaxHp), "Pech ohne Schützen in der Nähe bleibt ruhig"); var tower = B(Kind.Tower, 9, 3); Check(Step(200, () => w.Buildings.Exists(b => b.Burn > 0)), "mit einem Turm daneben fängt es Feuer"); Step(60); Check(w.Buildings.FindAll(b => b.Burn > 0).Count >= 5, "das Feuer springt über"); Check(group.All(u => u.Dead || u.Hp < u.MaxHp), "wer darin steht, verbrennt sich"); Step(400); Check(!w.Buildings.Exists(b => b.Kind == Kind.Pitch), "danach ist es ausgebrannt");
        Fresh(); var pitch = B(Kind.Pitch, 9, 9); own = U(Kind.Spearman, 9, 9); w.Execute(new Command { Type = Cmd.Ignite, Player = 1, Ids = new[] { pitch.Id } }); Check(pitch.Burn == 0, "Fremde können es nicht anzünden"); w.Execute(new Command { Type = Cmd.Ignite, Player = 0, Ids = new[] { pitch.Id } }); Step(30); Check(own.Hp < own.MaxHp, "Feuer trifft auch eigene Leute");
        Fresh(); for (int i = 4; i < 15; i++) B(i == 9 ? Kind.Cauldron : Kind.Wall, i, 9); foe = U(Kind.Swordsman, 9, 11, 1); foe.MaxHp = foe.Hp = 500; Go(foe, Cmd.Attack, 0, 0, w.Get(w.Occ[(oy + 9) * w.Size + ox + 9]).Id); Step(300); Check(foe.Hp <= 460 && foe.Hp >= 380, "Pechkessel gießt am Mauerfuß: " + (500 - foe.Hp));
        var far = U(Kind.Ram, 9, 16, 1); Step(200); Check(far.Hp == far.MaxHp, "aber nicht weiter weg");

        // Siedler am äußersten Rand des übereck liegenden Nachbarfelds: muss heranrücken statt für immer zu warten
        foreach (var (sx, sy) in new[] { (30, 30), (30, 994), (994, 30) })
        {
            Fresh(); var mason = U(Kind.Settler, 9, 9); mason.X = (ox + 9) * F + sx; mason.Y = (oy + 9) * F + sy; int tx = sx < 512 ? 10 : 8, ty = sy < 512 ? 10 : 8;
            w.Execute(new Command { Type = Cmd.Build, Player = 0, Ids = new[] { mason.Id }, X = ox + tx, Y = oy + ty, Arg = (byte)Kind.Palisade }); Check(Step(900, () => w.Buildings.Exists(b => b.Kind == Kind.Palisade && b.TX == ox + tx && b.TY == oy + ty && b.Built)), $"Siedler übereck am Feldrand ({sx}|{sy}) baut die Palisade");
        }

        // Gedränge auf dem Wehrgang: Man weicht längs der Mauer aus und steht nie in den Zinnen
        {
            Fresh(); Ring(Kind.Wall); var watch = new List<Entity>(); foreach (var (x, y, c) in new[] { (9, 14, 5), (4, 14, 3), (14, 8, 4) }) for (int i = 0; i < c; i++) { var u = U(Kind.Archer, x, y); u.Up = true; watch.Add(u); }
            Step(200); int least = int.MaxValue; foreach (var a in watch) foreach (var b in watch) if (a != b) least = Math.Min(least, FMath.Dist(a.X, a.Y, b.X, b.Y)); bool Clear(int at, int lo, int hi) => at >= lo * F + 340 && at <= hi * F + F - 340;
            Check(watch.All(u => u.Up && Clear(u.X, ox + 4, ox + 14) && Clear(u.Y, oy + 4, oy + 14) && ((u.X >> 10) == ox + 4 || (u.X >> 10) == ox + 14 || Clear(u.Y, oy + 14, oy + 14)) && ((u.Y >> 10) == oy + 4 || (u.Y >> 10) == oy + 14 || Clear(u.X, ox + 14, ox + 14) || Clear(u.X, ox + 4, ox + 4))), "Gedränge schiebt niemanden in die Zinnen");
            Check(least > 480, "und die Wachen verteilen sich längs der Mauer (kleinster Abstand " + least * 100 / F + " % eines Felds)");
        }

        // Dichtes Gebüsch mit einem Loch in der Mitte: die Sträucher rund um das Loch sind unerreichbar, die am Rand nicht
        {
            Fresh(); B(Kind.Depot, 11, 2); for (int y = 7; y < 18; y++) for (int x = 6; x < 17; x++) if (x != 11 || y != 13) w.AddNode(Kind.Berries, ox + x, oy + y);
            var picker = U(Kind.Settler, 11, 5); w.Execute(new Command { Type = Cmd.Gather, Player = 0, Ids = new[] { picker.Id }, Target = w.Occ[(oy + 12) * w.Size + ox + 11] });
            Check(Step(2400, () => w.Players[0].Stock[0] > 9999), "Siedler weicht von einem unerreichbaren Strauch auf einen erreichbaren aus"); Check(picker.Order != Order.Idle, "und bleibt bei der Arbeit");
        }

        // Feuerkorb und Brandpfeile
        int Volley(bool fire, Kind what, int ticks) { Fresh(); if (fire) B(Kind.Brazier, 7, 7); var a = U(Kind.Archer, 9, 7); var t = Defs.Get(what).IsUnit ? U(what, 9, 11, 1) : B(what, 9, 11, 1); a.NextAttack = 0; Go(a, Cmd.Attack, 0, 0, t.Id); int before = t.Hp; Step(ticks); return before - t.Hp; }
        int ram0 = Volley(false, Kind.Ram, 150), ram1 = Volley(true, Kind.Ram, 150), pal0 = Volley(false, Kind.Palisade, 150), pal1 = Volley(true, Kind.Palisade, 150), wall0 = Volley(false, Kind.Wall, 150), wall1 = Volley(true, Kind.Wall, 150); Check(ram1 >= ram0 * 4 && ram0 > 0, $"Brandpfeile gegen Rammbock: {ram1} statt {ram0}"); Check(pal1 >= pal0 * 3 && pal0 > 0, $"gegen Palisade: {pal1} statt {pal0}"); Check(wall1 == wall0, "gegen Stein keine Wirkung");
        Fresh(); B(Kind.Brazier, 7, 7); pitch = B(Kind.Pitch, 9, 11); var cold = U(Kind.Archer, 13, 12); bow = U(Kind.Archer, 9, 7); Check(w.Lit(bow) && !w.Lit(cold), "nur Schützen in der Nähe haben Feuer"); Go(cold, Cmd.Attack, 0, 0, pitch.Id); Step(80); Check(pitch.Burn == 0 && cold.Order == Order.Idle, "ohne Feuerkorb brennt das Pech nicht"); Go(bow, Cmd.Attack, 0, 0, pitch.Id); Check(Step(80, () => pitch.Burn > 0), "Brandpfeil entzündet das eigene Pechfeld"); Step(10); Check(bow.Order == Order.Idle, "danach ist der Schütze wieder frei");
        Fresh(); B(Kind.Brazier, 7, 7, 1); pitch = B(Kind.Pitch, 9, 11); own = U(Kind.Spearman, 9, 11); own.MaxHp = own.Hp = 900; bow = U(Kind.Archer, 9, 7, 1); Go(bow, Cmd.Attack, 0, 0, own.Id); Check(Step(80, () => pitch.Burn > 0), "feindliche Brandpfeile zünden mein Pech"); Check(!w.Lit(U(Kind.Archer, 8, 8)), "am fremden Feuerkorb entzündet niemand Pfeile");

        // Bauen durch Siedler, Palisade, Rüstung
        Fresh(); smith = U(Kind.Settler, 9, 9); foreach (var (k, x) in new[] { (Kind.Palisade, 5), (Kind.Wall, 7), (Kind.Trap, 9), (Kind.Pitch, 11), (Kind.Moat, 13), (Kind.Bastion, 15), (Kind.Cauldron, 18) }) w.Execute(new Command { Type = Cmd.Build, Player = 0, Ids = new[] { smith.Id }, X = ox + x, Y = oy + 11, Arg = (byte)k, Append = true });
        w.Execute(new Command { Type = Cmd.Build, Player = 0, Ids = new[] { smith.Id }, X = ox + 2, Y = oy + 2, Arg = (byte)Kind.Stair }); Check(!w.Buildings.Exists(b => b.Kind == Kind.Stair), "Treppe ohne Mauer wird abgelehnt"); Check(Step(5000, () => w.Buildings.Count(b => b.Owner == 0 && b.Built && b.TY == oy + 11) == 7), "Siedler errichten alle Teile nacheinander");
        // Neue Leute kommen dort heraus, wo es weitergeht: südlich der Kaserne liegt nur eine ummauerte Nische
        bool Niche(bool rally)
        {
            Fresh(); var yard = B(Kind.Barracks, 9, 9); for (int x = 8; x <= 12; x++) B(Kind.Wall, x, 7); B(Kind.Wall, 8, 8); B(Kind.Wall, 12, 8); B(Kind.Hut, 1, 20); B(Kind.Hut, 4, 20); if (rally) { yard.HasRally = true; yard.RallyX = (ox + 10) * F + 512; yard.RallyY = (oy + 8) * F + 512; }
            w.Execute(new Command { Type = Cmd.Train, Player = 0, Ids = new[] { yard.Id }, Arg = (byte)Kind.Spearman }); Entity fresh = null; Step(1200, () => (fresh = w.Units.Find(u => u.Owner == 0 && u.Kind == Kind.Spearman)) != null); return fresh != null && fresh.Y >> 10 == oy + 8 && fresh.X >> 10 > ox + 8 && fresh.X >> 10 < ox + 12;
        }
        Check(!Niche(false), "neue Leute verlassen die Kaserne ins Freie, nicht in eine Nische"); Check(Niche(true), "liegt der Sammelpunkt in der Nische, kommen sie dort heraus");
        // Wiederholbarkeit: gleicher Ablauf, gleiche Prüfsumme
        uint Play() { Fresh(true); Ring(Kind.Wall); B(Kind.Stair, 9, 13); for (int i = 5; i < 14; i++) B(Kind.Pitch, i, 17); for (int i = 0; i < 6; i++) Go(U(Kind.Archer, 7 + i, 9), Cmd.Move, 7 + i, 14); for (int i = 0; i < 14; i++) Go(U(i % 3 == 0 ? Kind.Ram : Kind.Swordsman, 4 + i, 21, 1), Cmd.AttackMove, 9, 9); Step(1500); return w.Checksum(); }
        Check(Play() == Play(), "Sturm auf die Burg läuft auf jedem Rechner gleich ab");
    }
}
