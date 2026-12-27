using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

/// <summary>Freies Feld von 40 mal 40 in der Mitte einer Karte, zwei oder mehr Spieler von Hand geführt: zum Ausprobieren einzelner Regeln.</summary>
sealed class Meadow
{
    const int F = 1024; public readonly World W; public readonly int X, Y; public readonly List<SimEvent> Seen = new List<SimEvent>();
    public Meadow(int rules = GameSetup.Latest, int players = 2, Action<GameSetup> with = null)
    {
        var s = Program.Setup(players, 5, MapType.Freiland); s.PointLimit = 0; s.Rules = rules; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; with?.Invoke(s); W = new World(s);
        for (int i = 0; i < players; i++) { W.Players[i].Era = 4; for (int k = 0; k < 4; k++) W.Players[i].Stock[k] = 9999; } const int n = 40; X = Y = W.Size / 2 - n / 2;
        foreach (var l in new[] { W.Nodes, W.Markers, W.Animals }) foreach (var e in l) if (e.X >> 10 >= X && e.X >> 10 < X + n && e.Y >> 10 >= Y && e.Y >> 10 < Y + n) e.Dead = true; W.Markers.RemoveAll(e => e.Dead);
        for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int t = (Y + b) * W.Size + X + a; W.Occ[t] = 0; W.Block[t] = 0; W.Ground[t] = Ground.Grass; } Step(2);
    }
    public Entity B(Kind k, int x, int y, int owner = 0, bool built = true) => W.AddBuilding(k, owner, X + x, Y + y, built);
    public Entity U(Kind k, int x, int y, int owner = 0) => W.AddUnit(k, owner, (X + x) * F + 512, (Y + y) * F + 512);
    public Entity[] Row(Kind k, int n, int x, int y, int owner = 0) => Enumerable.Range(0, n).Select(i => U(k, x + i % 8, y + i / 8, owner)).ToArray();
    public Entity Node(Kind k, int x, int y) => W.AddNode(k, X + x, Y + y);
    public static Entity Tough(Entity e, int hp = 99999) { e.MaxHp = e.Hp = hp; return e; }
    /// <summary>Bleibt stehen, wo er ist.</summary>
    public static Entity Stay(Entity e) { e.Watch = Watch.Hold; e.PostX = e.X; e.PostY = e.Y; return e; }
    public void Order(IEnumerable<Entity> who, Cmd c, int x = 0, int y = 0, int target = 0, int arg = 0, bool chain = false)
    { var l = who.ToArray(); W.Execute(new Command { Type = c, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = (X + x) * F + 512, Y = (Y + y) * F + 512, Target = target, Arg = (byte)arg, Append = chain }); }
    public void Go(Entity e, Cmd c, int x = 0, int y = 0, int target = 0, int arg = 0, bool chain = false) => Order(new[] { e }, c, x, y, target, arg, chain);
    public void Build(IEnumerable<Entity> who, Kind k, int x, int y, bool chain = false) { var l = who.ToArray(); W.Execute(new Command { Type = Cmd.Build, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = X + x, Y = Y + y, Arg = (byte)k, Append = chain }); }
    public void Say(int player, Cmd c, int arg = 0) => W.Execute(new Command { Type = c, Player = (byte)player, Ids = new int[0], Arg = (byte)arg });
    public bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { W.Events.Clear(); W.Step(null); Seen.AddRange(W.Events); if (done != null && done()) return true; } return done == null; }
    public double Off(Entity e, double x, double y) => Math.Sqrt(Math.Pow(e.X / 1024.0 - X - x - .5, 2) + Math.Pow(e.Y / 1024.0 - Y - y - .5, 2));
}
