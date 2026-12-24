using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Tiere über mehrere Minuten beobachten: niemand läuft durch einen anderen hindurch, niemand steht im Wasser, Herden machen Platz.</summary>
    static void AnimalTests()
    {
        Console.WriteLine("Tiere"); long seen = 0, wet = 0, water = 0, cross = 0, pairs = 0, people = 0, soaked = 0; int least = int.MaxValue, jump = 0; double far = 0; string where = "";
        for (int i = 0; i < 8; i++)
        {
            var s = Setup(i % 2 == 0 ? 2 : 4, (uint)(40 + i), (MapType)(i % 4)); foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = i < 4 ? SlotType.Human : SlotType.Ai; s.PointLimit = 0; var w = new World(s); var land = new Terrain(w); var from = new Dictionary<int, (int, int)>(); foreach (var a in w.Animals) from[a.Id] = (a.X, a.Y); var last = new Dictionary<int, (int, int)>();
            for (int t = 0; t < 7200; t++)
            {
                w.Step(null); w.Events.Clear(); foreach (var a in w.Animals) if (a.Hp > 0) { if (last.TryGetValue(a.Id, out var o)) jump = Math.Max(jump, FMath.Dist(a.X, a.Y, o.Item1, o.Item2)); last[a.Id] = (a.X, a.Y); }
                if (t % 5 != 0) continue;
                for (int k = 0; k < w.Animals.Count; k++)
                {
                    var a = w.Animals[k]; if (a.Hp <= 0) continue; seen++; float x = a.X / 1024f, y = a.Y / 1024f; if (w.Ground[(a.Y >> 10) * w.Size + (a.X >> 10)] == Ground.Water) water++; if (land.Height(x, y) < Terrain.WaterLevel) wet++; far = Math.Max(far, FMath.Dist(a.X, a.Y, from[a.Id].Item1, from[a.Id].Item2) / 1024.0);
                    for (int j = k + 1; j < w.Animals.Count; j++) { var b = w.Animals[j]; if (b.Hp <= 0) continue; int d = FMath.Dist(a.X, a.Y, b.X, b.Y); if (d > 2048) continue; pairs++; if (d < (World.Girth(a.Kind) + World.Girth(b.Kind)) / 2 - 40) cross++; if (d < least) { least = d; where = $"{a.Kind} {a.Id} und {b.Kind} {b.Id} auf Karte {i}, Takt {t}"; } }
                }
                foreach (var u in w.Units) { people++; if (land.Height(u.X / 1024f, u.Y / 1024f) < Terrain.WaterLevel) soaked++; }
            }
        }
        Console.WriteLine($"  Info: {seen} Beobachtungen, {wet} im sichtbaren Wasser ({water} auf Wasserfeldern), {cross} von {pairs} Paaren ineinander, kleinster Abstand {least / 1024f:0.00} Felder ({where}), weiteste Strecke {far:0.0} Felder, größter Schritt {jump}; Leute im Wasser: {soaked} von {people}");
        Check(wet == 0, "kein Tier steht im Wasser"); Check(cross == 0, "kein Tier läuft durch ein anderes"); Check(jump < 220, "kein Tier springt"); Check(soaked == 0, "auch niemand sonst steht im Wasser");
        int through = 0; foreach (var (animal, who, count) in new[] { (Kind.Sheep, Kind.Settler, 1), (Kind.Sheep, Kind.Scout, 1), (Kind.Sheep, Kind.Swordsman, 6), (Kind.Sheep, Kind.Rider, 4), (Kind.Boar, Kind.Scout, 1) }) through += Herd(animal, who, count);
        Check(through == 0, "niemand läuft durch eine Herde hindurch: sie macht Platz"); Muster();
    }

    /// <summary>Auf vielen Karten zieht ein dichter Trupp aus Fußvolk und Reitern durch eine Herde, in der noch Siedler stehen: Auch eingeklemmte Tiere überrennt niemand, und niemand bleibt vor ihnen stecken.</summary>
    static void Muster()
    {
        int runs = 0, hits = 0, least = int.MaxValue, late = 0;
        for (int i = 0; i < 240; i++)
        {
            var s = Setup(2, (uint)(i * 7919 + 13), (MapType)(i % 4)); s.Slots[0].Type = s.Slots[1].Type = SlotType.Human; s.PointLimit = 0; var w = new World(s); w.Step(null); int hx = (int)(w.Players[0].StartX * 1024), hy = (int)(w.Players[0].StartY * 1024);
            Entity sheep = null; foreach (var a in w.Animals) if (a.Kind == Kind.Sheep && (sheep == null || FMath.Dist(a.X, a.Y, hx, hy) < FMath.Dist(sheep.X, sheep.Y, hx, hy))) sheep = a; if (sheep == null) continue;
            long cx = 0, cy = 0; int k = 0; foreach (var a in w.Animals) if (a.Kind == Kind.Sheep && FMath.Dist(a.X, a.Y, sheep.X, sheep.Y) < 6000) { cx += a.X; cy += a.Y; k++; } cx /= k; cy /= k;
            void Go(Entity u, long x, long y) => w.Execute(new Command { Type = Cmd.Move, Player = 0, Ids = new[] { u.Id }, X = (int)x, Y = (int)y });
            foreach (var u in w.Units.ToArray()) if (u.Owner == 0 && u.Kind == Kind.Settler && k-- > 1) Go(u, cx, cy); for (int t = 0; t < 120; t++) { w.Step(null); w.Events.Clear(); }
            var troop = new List<Entity>(); for (int j = 0; j < 8; j++) { int x = (int)cx - 5632 - j / 3 * 1126, y = (int)cy - 1126 + j % 3 * 1126; if (w.Paths.Passable(x >> 10, y >> 10, -1)) troop.Add(w.AddUnit(j < 6 ? Kind.Swordsman : Kind.Rider, 0, x, y)); }
            if (troop.Count < 5) continue; foreach (var u in troop) Go(u, cx + 7168, u.Y); runs++; bool hit = false; int took = 0;
            while (took < 900 && (took < 100 || troop.Exists(u => u.Moving))) { w.Step(null); w.Events.Clear(); took++; if (took < 240) foreach (var u in troop) foreach (var a in w.Animals) if (a.Hp > 0) { int d = FMath.Dist(u.X, u.Y, a.X, a.Y); least = Math.Min(least, d); if (d < 300) hit = true; } }
            if (hit) hits++; if (took >= 900) late++;
        }
        Console.WriteLine($"  Info: Trupp durch die Herde: {hits} von {runs} Zügen mit Berührung, kleinster Abstand {least / 1024f:0.00} Felder, {late} nach 45 s noch unterwegs");
        Check(runs > 120 && hits == 0, "auch ein dichter Trupp überrennt kein Tier"); Check(late * 20 <= runs, "und bleibt nicht vor der Herde stecken");
    }

    /// <summary>Leute ziehen sechzigmal kreuz und quer durch neun Tiere. Liefert, bei wie vielen Zügen jemand mitten in einem Tier war.</summary>
    static int Herd(Kind animal, Kind who, int count)
    {
        var s = Setup(2, 70, MapType.Heide); s.Slots[0].Type = s.Slots[1].Type = SlotType.Human; s.PointLimit = 0; var w = new World(s); w.Step(null); const int r = 7; int cx = 0, cy = 0;
        for (int y = 12; y < w.Size - 12 && cx == 0; y++) for (int x = 12; x < w.Size - 12 && cx == 0; x++) { bool free = true; for (int b = y - r; b <= y + r && free; b++) for (int a = x - r; a <= x + r && free; a++) free = w.Paths.Passable(a, b, -1); if (free) { cx = x; cy = y; } }
        foreach (var a in w.Animals) a.Dead = true; w.Step(null); for (int i = 0; i < 9; i++) w.AddAnimal(animal, cx - 2 + i % 3 * 2, cy - 2 + i / 3 * 2); var us = new List<Entity>(); for (int i = 0; i < count; i++) us.Add(w.AddUnit(who, 0, (cx - r) * 1024, (cy - count / 2 + i) * 1024));
        int hits = 0, least = int.MaxValue;
        for (int p = 0; p < 60; p++)
        {
            int side = p % 2 == 0 ? r : -r, along = p % 7 - 3; bool hit = false, across = p % 4 < 2; foreach (var u in us) { u.Order = Order.Move; u.Path = null; u.PathGoal = -1; u.Target = u.Fails = 0; u.DestX = (across ? cx + side : cx + along) * 1024 + 512; u.DestY = (across ? cy + along : cy + side) * 1024 + 512; }
            for (int t = 0; t < 500; t++)
            {
                w.Step(null); w.Events.Clear(); if (t > 20 && t < 400 && us.TrueForAll(u => !u.Moving)) t = 400;     // angekommen: noch 5 s stehen bleiben
                foreach (var u in us) foreach (var a in w.Animals) { int d = FMath.Dist(u.X, u.Y, a.X, a.Y); least = Math.Min(least, d); if (d < 300) hit = true; }
            }
            if (hit) hits++;
        }
        Console.WriteLine($"  Info: {count} × {Defs.Get(who).Name} durch 9 × {Defs.Get(animal).Name}: {hits} von 60 Zügen mit Berührung, kleinster Abstand {least / 1024f:0.00} Felder"); return hits;
    }
}
