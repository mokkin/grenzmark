using System;
using System.IO;
using System.Linq;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Gebäude drehen: Schauseite, Ausgang und Arbeitsplatz, dazu Sammelpunkte und Spielstände aus Fassung 0.9.</summary>
    static void FacingTests()
    {
        const int F = 1024; World w = null; int ox = 0, oy = 0; string[] names = { "Osten", "Westen", "Norden", "Süden" }; float[] yaws = { 90, 270, 0, 180 };
        void Fresh(int rules = GameSetup.Latest)
        {
            var s = Setup(2, 5, MapType.Freiland); s.PointLimit = 0; s.Rules = rules; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; w = new World(s);
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 9999; } const int n = 26; ox = oy = w.Size / 2 - n / 2;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) if (e.X >> 10 >= ox && e.X >> 10 < ox + n && e.Y >> 10 >= oy && e.Y >> 10 < oy + n) e.Dead = true; w.Markers.RemoveAll(e => e.Dead); w.Nodes.RemoveAll(e => e.Dead);
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int t = (oy + b) * w.Size + ox + a; w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; }
            for (int i = 0; i < 4; i++) w.AddBuilding(Kind.Hut, 0, w.Players[0].StartX - 6 + 3 * i, w.Players[0].StartY - 7, true);
        }
        Entity U(Kind k, int x, int y) => w.AddUnit(k, 0, (ox + x) * F + 512, (oy + y) * F + 512); Entity At(int x, int y) => w.Get(w.Occ[(oy + y) * w.Size + ox + x]);
        Entity B(Kind k, int x, int y, int wish = -1) => w.AddBuilding(k, 0, ox + x, oy + y, true, wish);
        void Build(Entity who, Kind k, int x, int y, int target) => w.Execute(new Command { Type = Cmd.Build, Player = 0, Ids = new[] { who.Id }, X = ox + x, Y = oy + y, Arg = (byte)k, Target = target, Append = true });
        void Rally(Entity[] who, int x, int y, int target = 0) => w.Execute(new Command { Type = Cmd.Rally, Player = 0, Ids = who.Select(e => e.Id).ToArray(), X = x, Y = y, Target = target });
        bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { w.Step(null); w.Events.Clear(); if (done != null && done()) return true; } return done == null; }
        // Liegt dieser Punkt vor der genannten Seite des Gebäudes?
        bool Before(Entity b, int side, int x, int y) { x >>= 10; y >>= 10; return side == 0 ? x >= b.TX + b.Size : side == 1 ? x < b.TX : side == 2 ? y >= b.TY + b.Size : y < b.TY; }

        Console.WriteLine("Schauseite");
        {
            Fresh(); var mason = U(Kind.Settler, 12, 12); var spots = new[] { (4, 4), (18, 4), (4, 18), (18, 18) }; for (int d = 0; d < 4; d++) Build(mason, Kind.Barracks, spots[d].Item1, spots[d].Item2, d + 1); var four = spots.Select(s => At(s.Item1, s.Item2)).ToArray();
            Check(four.All(b => b != null) && Enumerable.Range(0, 4).All(d => four[d].Facing == d), "Kasernen schauen dorthin, wohin der Baubefehl sie dreht"); for (int i = 0; i < 4; i++) { four[i].Built = true; four[i].Hp = four[i].MaxHp; four[i].Progress = four[i].Def.BuildTicks; }
            foreach (var b in four) w.Execute(new Command { Type = Cmd.Train, Player = 0, Ids = new[] { b.Id }, Arg = (byte)Kind.Spearman }); int known = w.Units.Max(u => u.Id); var seen = new int[4]; Step(500, () => { foreach (var u in w.Units) if (u.Id > known) { known = u.Id; for (int d = 0; d < 4; d++) if (FMath.Dist(u.X, u.Y, four[d].X, four[d].Y) < 4 * F) seen[d] = Before(four[d], d, u.X, u.Y) ? 1 : -1; } return seen.All(s => s != 0); });
            for (int d = 0; d < 4; d++) Check(seen[d] == 1, "Schauseite " + names[d] + ": Der Speerträger tritt vorn heraus");
            Fresh(); mason = U(Kind.Settler, 12, 12); int row = 0; foreach (int odd in new[] { 0, -1, 5, 77, int.MinValue, int.MaxValue }) Build(mason, Kind.Hut, 2 + 4 * row++, 3, odd); Check(Enumerable.Range(0, 6).All(i => At(2 + 4 * i, 3) is { Facing: World.South }), "Ohne Wunsch und bei unsinnigen Werten schauen Häuser nach Süden");
            var turns = Enumerable.Range(0, 4).Select(i => i == 0 ? 3 : World.Clockwise(i == 1 ? 3 : i == 2 ? 1 : 2)).ToArray(); Check(turns.SequenceEqual(new[] { 3, 1, 2, 0 }) && World.Clockwise(0) == 3, "Drehen geht im Uhrzeigersinn: Süden, Westen, Norden, Osten und wieder Süden");
            // Vorn zugebaut: Dann eben an einer anderen Seite, aber niemand bleibt drinnen
            Fresh(); var hemmed = B(Kind.Barracks, 10, 10, 0); for (int i = 9; i < 14; i++) B(Kind.Wall, 13, i); w.Execute(new Command { Type = Cmd.Train, Player = 0, Ids = new[] { hemmed.Id }, Arg = (byte)Kind.Spearman }); int last = w.Units.Max(u => u.Id); Check(Step(500, () => w.Units.Exists(u => u.Id > last)), "Mauer direkt vor der Tür: Der Speerträger nimmt eine andere Seite");
        }
        {
            // Wer auf einem neuen Bauplatz steht, geht hinaus, ohne die Wasserecke daneben zu streifen
            int wet = 0, dry = 0, tries = 0; for (int way = 0; way < 4; way++) for (int k = 0; k < 25; k++)
                {
                    // Er steht auf der Hausecke, ringsum Wasser; frei ist nur das Feld schräg daneben
                    Fresh(); int dx = way % 2 == 0 ? -1 : 1, dy = way < 2 ? -1 : 1, cx = dx < 0 ? 10 : 11, cy = dy < 0 ? 10 : 11; foreach (var (a, b) in new[] { (cx + dx, cy), (cx, cy + dy), (cx + dx, cy + dy), (cx - dx, cy + dy) }) { int t = (oy + b) * w.Size + ox + a; w.Ground[t] = Ground.Water; w.Block[t] = 1; }
                    var man = w.AddUnit(Kind.Crossbow, 0, (ox + cx) * F + 100 + 200 * (k % 5), (oy + cy) * F + 100 + 200 * (k / 5)); w.AddBuilding(Kind.Hut, 0, ox + 10, oy + 10, false); tries++;
                    for (int i = 0; i < 80; i++) { w.Step(null); if (w.Ground[(man.Y >> 10) * w.Size + (man.X >> 10)] == Ground.Water) { wet++; break; } } if (w.Occ[(man.Y >> 10) * w.Size + (man.X >> 10)] == 0) dry++;
                }
            Check(wet == 0 && dry == tries, $"Vom neuen Bauplatz am Ufer geht man trockenen Fußes herunter ({tries} Lagen, {wet} im Wasser, {dry} draußen)");
        }
        Console.WriteLine("Werkstätten");
        foreach (var k in new[] { Kind.Mill, Kind.Bakery, Kind.Brewery })
        {
            // Zu sehen ist der Handwerker am Ofen oder Kessel des gedrehten Modells; das klappt nur, wenn sein Feld gleich davor liegt (WorldView.AtBench)
            int good = 0; string far = ""; for (int d = 0; d < 4; d++)
            {
                Fresh(); w.Players[0].Stock[(int)Defs.Get(k).In] = 300; var depot = B(Kind.Depot, 6, 12); var shop = B(k, 12, 12, d); var man = U(Kind.Settler, 10, 10); w.Execute(new Command { Type = Cmd.Gather, Player = 0, Ids = new[] { man.Id }, Target = shop.Id }); bool works = Step(900, () => man.Working); Step(20);
                Models.Bench(k, out var at, out _, out _); double a = yaws[d] * Math.PI / 180, x = shop.X / 1024.0 + at.X * Math.Cos(a) + at.Z * Math.Sin(a), y = shop.Y / 1024.0 - at.X * Math.Sin(a) + at.Z * Math.Cos(a), off = Math.Pow(x - man.X / 1024.0, 2) + Math.Pow(y - man.Y / 1024.0, 2);
                if (works && off < 3.2 && Before(shop, d, man.X, man.Y)) good++; else far += $" {names[d]}: arbeitet {works}, Abstand {Math.Sqrt(off):0.00}";
            }
            Check(good == 4, Defs.Get(k).Name + ": Arbeitsplatz liegt in jeder Richtung an der Schauseite" + far);
        }
        Console.WriteLine("Bauten, die sich anpassen");
        {
            Fresh(); for (int i = 4; i < 12; i++) { B(Kind.Wall, i, 12); if (i > 4) B(Kind.Wall, 4, i); } var foot = U(Kind.Settler, 8, 8); Check(w.StairFacing(0, ox + 5, oy + 11) >= 0 && w.StairFacing(0, ox + 5, oy + 11, 1) == 1 && w.StairFacing(0, ox + 5, oy + 11, 2) == 2, "Treppe im Mauerwinkel: Der Spieler wählt, welche Mauer sie erklimmt");
            Check(w.StairFacing(0, ox + 5, oy + 11, 0) == w.StairFacing(0, ox + 5, oy + 11), "Wo keine Mauer steht, bleibt es beim Vorschlag"); Build(foot, Kind.Stair, 5, 11, 2); Check(At(5, 11) is { Kind: Kind.Stair, Facing: 1 }, "und so wird sie gebaut");
            float Yaw(Entity e) => Models.Shape(w, e).yaw; Fresh(); Check(Yaw(B(Kind.Gate, 4, 4)) == 0 && Yaw(B(Kind.Gate, 7, 4, 0)) == 90 && Yaw(B(Kind.Gate, 10, 4, 2)) == 0, "Ein einzelnes Tor steht, wie man es dreht"); B(Kind.Wall, 13, 8); B(Kind.Wall, 15, 8); Check(Yaw(B(Kind.Gate, 14, 8, 0)) == 0, "in der Mauer richtet es sich nach ihr");
            for (int i = 4; i < 9; i++) B(Kind.Wall, i, 14); Check(Models.Shape(w, B(Kind.Cauldron, 9, 14, 2)).form >> 10 == 2 && Models.Shape(w, B(Kind.Cauldron, 10, 14, 3)).form >> 10 == 3 && Models.Shape(w, B(Kind.Cauldron, 11, 14, 1)).form >> 10 != 1, "Ein Pechkessel hängt zur gewünschten Seite, aber nie über der eigenen Mauer");
            for (int i = 2; i < 9; i++) if (i != 5) B(Kind.Moat, i, 20); Check(Yaw(B(Kind.Drawbridge, 5, 20, 2)) == 0, "Die Zugbrücke schlägt nach Wunsch auf"); w.Get(w.Occ[(oy + 20) * w.Size + ox + 5]).Wish = 3; Check(Yaw(At(5, 20)) == 180, "oder zur anderen Seite"); w.Get(w.Occ[(oy + 20) * w.Size + ox + 5]).Wish = 0; Check(Yaw(At(5, 20)) % 180 == 0, "aber nie den Graben entlang");
        }
        {
            var s = Setup(2, 5, MapType.Inseln); foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; w = new World(s); int corners = 0, wrong = 0, lone = 0; var one = (x: 0, y: 0, a: -1, b: -1);
            for (int y = 0; y < w.Size; y++) for (int x = 0; x < w.Size; x++)
                {
                    if (!w.Quay(x, y, out int own)) { for (int d = 0; d < 4; d++) if (w.Quay(x, y, out _, d)) wrong++; continue; }
                    var fit = Enumerable.Range(0, 4).Where(d => w.Quay(x, y, out int f, d) && f == d).ToArray(); if (!fit.Contains(own)) wrong++; if (fit.Length > 1) { corners++; one = (x, y, fit[0], fit[1]); } else { lone++; for (int d = 0; d < 4; d++) if (!w.Quay(x, y, out int f, d) || f != own) wrong++; }
                }
            Check(corners > 0 && lone > 0 && wrong == 0, $"Hafen: an {corners} Uferecken lässt sich die Seeseite wählen, an {lone} Plätzen gibt es nur eine"); foreach (int d in new[] { one.a, one.b }) { var port = w.AddBuilding(Kind.Harbor, 0, one.x, one.y, true, d); Check(port.Facing == d, "Hafen schaut nach " + names[d]); w.Execute(new Command { Type = Cmd.Delete, Player = 0, Ids = new[] { port.Id } }); w.Step(null); }
        }
        Console.WriteLine("Sammelpunkt");
        {
            Fresh(); var a = B(Kind.Barracks, 4, 4); var b = B(Kind.Range, 12, 4); int X = (ox + 9) * F + 512, Y = (oy + 18) * F + 512; Rally(new[] { a, b }, X, Y); Check(a.HasRally && b.HasRally && a.RallyX == X && b.RallyY == Y, "gilt für alle ausgewählten Gebäude");
            w.Execute(new Command { Type = Cmd.Train, Player = 0, Ids = new[] { a.Id }, Arg = (byte)Kind.Spearman }); int last = w.Units.Max(u => u.Id); Check(Step(1200, () => w.Units.Exists(u => u.Id > last && FMath.Dist(u.X, u.Y, X, Y) < F)), "Neue gehen dorthin");
            Rally(new[] { a, b }, b.X, b.Y, b.Id); Check(!a.HasRally && !b.HasRally, "Auf eines davon gezeigt: aufgehoben"); Rally(new[] { a }, X, Y); Rally(new[] { a }, b.X, b.Y, b.Id); Check(a.HasRally && a.RallyTarget == b.Id && !b.HasRally, "Ein anderes Gebäude ist ein gewöhnliches Ziel");
            Fresh(1); a = B(Kind.Barracks, 4, 4); Rally(new[] { a }, a.X, a.Y, a.Id); Check(a.HasRally && a.RallyTarget == a.Id, "In Spielständen aus 0.9 gilt die alte Regel");
        }
        Console.WriteLine("Spielstände");
        {
            byte[] Bytes(int rules) { var g = new SaveGame { Setup = Setup(2, 3, MapType.Heide), Slot = 1 }; g.Setup.Rules = rules; g.Turns.Add(new System.Collections.Generic.List<Command> { new Command { Type = Cmd.Build, X = 5, Target = 2 } }); var ms = new MemoryStream(); g.Write(ms, rules); return ms.ToArray(); }
            var now = Bytes(GameSetup.Latest); var old = Bytes(1); Check(BitConverter.ToInt32(now, 4) == Protocol.Version && BitConverter.ToInt32(old, 4) == Protocol.Oldest, "Am Anfang der Datei steht, wie sie aufgebaut ist"); var back = SaveGame.Read(new MemoryStream(now)); Check(back.Setup.Rules == GameSetup.Latest && back.Turns[0][0].Target == 2, "Neuer Stand: neue Regeln, Richtung bleibt erhalten");
            Check(SaveGame.Read(new MemoryStream(old)).Setup.Rules == 1, "Stand aus 0.9: Regeln von damals"); now[4] = 7; bool refused = false; try { SaveGame.Read(new MemoryStream(now)); } catch (InvalidDataException) { refused = true; } Check(refused, "Noch ältere werden abgelehnt");
        }
        Console.WriteLine("Computergegner");
        {
            var s = Setup(2, 9, MapType.Heide); s.PointLimit = 0; w = new World(s); for (int i = 0; i < 9000; i++) { w.Step(null); w.Events.Clear(); } int right = 0, off = 0; var sides = new int[4];
            foreach (var b in w.Buildings) { if (b.Owner < 0 || b.Kind == Kind.Hall || !World.Turns(b.Kind) || World.Fitted(b.Kind) || b.Kind == Kind.Brazier) continue; var p = w.Players[b.Owner]; int want = World.Toward(b.X, b.Y, p.StartX * F + 512, p.StartY * F + 512); if (b.Facing == want) right++; else off++; sides[b.Facing]++; }
            Check(right > 12 && off == 0 && sides.Count(n => n > 0) > 2, $"wendet seine Häuser der Markthalle zu ({right} Häuser, nach {string.Join(", ", names.Select((n, i) => n + " " + sides[i]))})");
        }
    }
}
