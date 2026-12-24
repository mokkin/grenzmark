using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Tiere über mehrere Minuten beobachten: niemand läuft durch einen anderen hindurch, niemand steht im Wasser.</summary>
    static void AnimalTests()
    {
        Console.WriteLine("Tiere"); long seen = 0, wet = 0, water = 0, cross = 0, pairs = 0, people = 0, soaked = 0; int least = int.MaxValue; double far = 0; string where = "";
        for (int i = 0; i < 8; i++)
        {
            var s = Setup(i % 2 == 0 ? 2 : 4, (uint)(40 + i), (MapType)(i % 4)); foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = i < 4 ? SlotType.Human : SlotType.Ai; s.PointLimit = 0; var w = new World(s); var land = new Terrain(w); var from = new Dictionary<int, (int, int)>(); foreach (var a in w.Animals) from[a.Id] = (a.X, a.Y);
            for (int t = 0; t < 7200; t++)
            {
                w.Step(null); w.Events.Clear(); if (t % 5 != 0) continue;
                for (int k = 0; k < w.Animals.Count; k++)
                {
                    var a = w.Animals[k]; if (a.Hp <= 0) continue; seen++; float x = a.X / 1024f, y = a.Y / 1024f; if (w.Ground[(a.Y >> 10) * w.Size + (a.X >> 10)] == Ground.Water) water++; if (land.Height(x, y) < Terrain.WaterLevel) wet++; far = Math.Max(far, FMath.Dist(a.X, a.Y, from[a.Id].Item1, from[a.Id].Item2) / 1024.0);
                    for (int j = k + 1; j < w.Animals.Count; j++) { var b = w.Animals[j]; if (b.Hp <= 0) continue; int d = FMath.Dist(a.X, a.Y, b.X, b.Y); if (d > 2048) continue; pairs++; if (d < (World.Girth(a.Kind) + World.Girth(b.Kind)) / 2 - 40) cross++; if (d < least) { least = d; where = $"{a.Kind} {a.Id} und {b.Kind} {b.Id} auf Karte {i}, Takt {t}"; } }
                }
                foreach (var u in w.Units) { people++; if (land.Height(u.X / 1024f, u.Y / 1024f) < Terrain.WaterLevel) soaked++; }
            }
        }
        Console.WriteLine($"  Info: {seen} Beobachtungen, {wet} im sichtbaren Wasser ({water} auf Wasserfeldern), {cross} von {pairs} Paaren ineinander, kleinster Abstand {least / 1024f:0.00} Felder ({where}), weiteste Strecke {far:0.0} Felder; Leute im Wasser: {soaked} von {people}");
        Check(wet == 0, "kein Tier steht im Wasser"); Check(cross == 0, "kein Tier läuft durch ein anderes"); Check(soaked == 0, "auch niemand sonst steht im Wasser");
    }
}
