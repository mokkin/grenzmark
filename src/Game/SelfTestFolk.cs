using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf „voelker“: Truppen und Siedlungen der Franken, Wikinger und Osmanen.</summary>
    sealed partial class SelfTest
    {
        async Task Hover(Vector2 p) { p *= Ui.Scale; Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Frames(2); }
        /// <summary>Mitte einer Kachel der Völkertafel.</summary>
        static Vector2 Tile(int i) { float w = Mathf.Min(1180, Ui.W - 24), h = 716, tall = (h - 56 - 68 - 48 - 8 - 16) / 3; return new Vector2((Ui.W - w) / 2 + 24, (Ui.H - h) / 2 + 56) + new Vector2(i % 3 * 136 + 64, i / 3 * (tall + 8) + tall / 2); }
        /// <summary>Völkertafel vor der Partie: ansehen, wählen, auslosen lassen.</summary>
        async Task Choosing(float cx)
        {
            bool Only(string n) => OS.GetEnvironment("NUR") is not string only || only == "" || only.Split(',').Any(n.Contains);
            await Gui(cx, 253); await Frames(4); await Shot("05-einzelspiel"); Check(await Offers("nur Eroberung"), "„nur Eroberung“ ist voreingestellt"); await Press("nur Eroberung"); Check(await Offers("600 Punkte"), "und lässt sich ändern"); await Press("Zurück"); await Press("Einzelspiel"); Check(await Offers("nur Eroberung"), "beim nächsten Mal steht sie wieder da"); Vector2 Button(int slot) => new Vector2(cx - 430 + 24 + 230 + 70, 195 + 60 + 38 * slot + 18); await Gui(Button(0).X, Button(0).Y); await Frames(3);
            string Named(int i) => "050-wahl-" + (i + 1) + "-" + Defs.FactionNames[i].ToLowerInvariant().Replace('ö', 'o'); for (int i = 0; i < 9; i++) if (Only(Named(i))) { await Hover(Tile(i)); int at = i; float t = App.Now; Check(await Until(() => Showpiece.Show((Faction)at, 0) >= 1, 20), $"Schaustück der {Defs.FactionNames[i]} nach {App.Now - t:0.0} s"); await Shot(Named(i)); }
            if (Only("zufall")) { await Hover(Tile(7) + new Vector2(0, 118)); await Until(() => false, .3f); await Shot("051-zufall"); }
            await Click(Tile(7) * Ui.Scale); await Frames(3); await Shot("052-gewaehlt"); Check(Options.Folk == 7, "die Wahl bleibt gemerkt"); for (int i = 2; i < 6; i++) await Gui(cx - 430 + 24 + 30 + 60, 195 + 60 + 38 * i + 18); await Frames(3); await Shot("053-gegner");
            async Task Take(Vector2 at) { await Gui(Button(1).X, Button(1).Y); await Frames(2); await Click(at * Ui.Scale); await Frames(2); }
            for (int i = 0; i < 9; i++) await Take(Tile(i)); await Shot("053-osmanen"); Check(App.I.Planned.Slots[1].Faction == Faction.Osmanen && Ui.Spills.Count == 0, "die Beschreibung jedes Volkes passt in ihre Zeile"); await Take(Tile(7) + new Vector2(0, 118));
            await Gui(cx + 430 - 130, 195 + 572 - 40); Check(await Until(() => App.I.Match != null, 20), "Partie gestartet"); var s = App.I.Match.Client.Setup; var folk = s.Slots.Where(q => q.Type >= SlotType.Human).Select(q => q.Faction).ToArray(); Check(s.Slots[0].Faction == Faction.Wikinger && s.Settled && folk.Length == 6 && folk.Distinct().Count() == 6, "Wikinger gegen fünf ausgeloste Völker: " + string.Join(", ", folk));
            App.Clean = false; float begin = App.Now; await Until(() => App.Now - begin > 2.2f, 8); await Shot("055-ansage"); var me = App.I.Match.P; foreach (var q in Enum.GetValues<Faction>()) { me.Faction = q; await Frames(2); } me.Faction = Faction.Wikinger;   // passt die Ansage bei jedem Volk?
            await Hover(new Vector2(100, 74)); await Shot("056-punkte"); await Tap(Key.F1); Hud.ShowTab(Hud.FolkTab); await Frames(4); await Until(() => Showpiece.Show(Faction.Wikinger, 0) >= 1, 20); await Shot("054-hilfe");
            await Tap(Key.F1); Check(await Until(() => Enumerable.Range(0, 9).All(f => f == 7 || !ModelCache.Has(Kind.Wonder, 0, (Faction)f)), 12) && ModelCache.Has(Kind.Wonder, 0, Faction.Wikinger), "nach dem Schließen bleibt nur das eigene Volk im Speicher");
        }
        async Task Folks()
        {
            var folk = new[] { Faction.Osmanen, Faction.Wikinger, Faction.Franken }; var s = new GameSetup { Seed = 5, Map = MapType.Heide, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = SlotType.Closed, Team = (byte)i };
            for (int i = 0; i < 3; i++) s.Slots[i] = new Slot { Type = i == 0 ? SlotType.Human : SlotType.Ai, Name = Defs.FactionNames[(int)folk[i]], Team = (byte)i, Faction = folk[i] };
            App.I.StartSolo(s); Check(await Until(() => App.I.Match != null, 20), "Partie mit Osmanen, Wikingern und Franken gestartet"); await Frames(8);
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; const float F = 1024; foreach (var p in w.Players) if (p.Active) { p.Era = 3; p.IsAi = false; }
            foreach (var p in w.Players) if (p.Id != m.Me && p.Active) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)p.Id, Ids = w.Units.Where(e => e.Owner == p.Id && e.Kind != Kind.Settler).Select(e => e.Id).ToArray() });
            var (ox, oy) = Cleared(w, 34); bool Only(string n) => OS.GetEnvironment("NUR") is not string only || only == "" || only.Split(',').Any(n.Contains);
            Entity U(Kind k, float x, float y, int owner, int hp = 0) { var u = w.AddUnit(k, owner, (int)((ox + x) * F), (int)((oy + y) * F)); if (hp > 0) u.MaxHp = u.Hp = hp; return u; }
            Entity[] Row(Kind k, int n, float x, float y, int owner, float dx, float dy, int hp = 0) => Enumerable.Range(0, n).Select(i => U(k, x + i * dx, y + i * dy, owner, hp)).ToArray();
            async Task Look(string name, float x, float y, float zoom, float yaw) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(5); await Shot(name); }
            async Task<bool> Run(Func<bool> until, int ticks, float speed = 1) { m.Client.Paused = false; m.Client.Speed = speed; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 60); m.Client.Paused = true; m.Client.Speed = 1; RenderingServer.RenderLoopEnabled = !lazy; return until(); }
            void Go(IEnumerable<Entity> l, Entity at) { var a = l.ToArray(); w.Execute(new Command { Type = Cmd.Attack, Player = (byte)a[0].Owner, Ids = a.Select(e => e.Id).ToArray(), Target = at.Id }); }
            void Away() { foreach (int p in new[] { 0, 1, 2 }) { var ids = w.Units.Where(e => e.Owner == p && e.IsMilitary).Select(e => e.Id).ToArray(); if (ids.Length > 0) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)p, Ids = ids }); } }

            var mid = GetViewport().GetVisibleRect().Size / 2; Input.ParseInputEvent(new InputEventMouseMotion { Position = mid, GlobalPosition = mid }); App.Clean = true; m.Log.Clear(); await Run(() => false, 30); await Frames(4);     // Maus weg vom Rand, sonst wandert die Karte

            if (Only("axt"))
            {
                var men = Row(Kind.Axeman, 6, 8, 8, 2, 0, .75f); var foe = Row(Kind.Swordsman, 6, 11.4f, 8, 1, 0, .75f, 900); foreach (var (a, b) in men.Zip(foe)) { Go(new[] { a }, b); Go(new[] { b }, a); }
                Check(await Run(() => w.Projectiles.Count(p => p.Source == Kind.Axeman && w.Tick > p.Born + 1) >= 3, 200), "die Äxte fliegen"); await Look("230-axtwurf", 9.7f, 9.9f, 7, 12); await Run(() => false, 24); await Look("231-axtwerfer", 9.4f, 9.9f, 5.5f, -28); Away(); await Run(() => false, 3);
            }
            if (Only("salve"))
            {
                var men = Row(Kind.Janissary, 7, 8, 8, m.Me, 0, .68f).Concat(Row(Kind.Janissary, 6, 7.3f, 8.3f, m.Me, 0, .68f)).ToArray(); var foe = Row(Kind.Swordsman, 9, 13.6f, 7.6f, 1, 0, .62f, 400); foreach (var u in men) Go(new[] { u }, foe[Array.IndexOf(men, u) % 9]);
                Check(await Run(() => men.Count(e => e.LastAttackTick > 0 && w.Tick - e.LastAttackTick <= 3) >= 4, 300), "eine Salve Musketen"); m.Client.Paused = false; await Until(() => men.Count(e => e.LastAttackTick > 0) > 9, 2); m.Client.Paused = true; await Look("232-salve", 9.6f, 10.2f, 8, 15); await Look("233-salve-nah", 8.2f, 9.6f, 5, -130);
                await Run(() => false, 45); await Look("234-laden", 7.9f, 9.8f, 4.6f, 60); Away(); await Run(() => false, 3);
            }
            if (Only("raserei"))
            {
                var men = Row(Kind.Berserker, 5, 8, 8, 1, 0, .8f); var foe = Row(Kind.Spearman, 6, 9.6f, 7.8f, 2, 0, .72f, 600); foreach (var u in men) { u.Hp = World.Raging(u) ? u.Hp : u.MaxHp * 45 / 100; Go(new[] { u }, foe[Array.IndexOf(men, u)]); } foreach (var u in foe) Go(new[] { u }, men[Math.Min(4, Array.IndexOf(foe, u))]);
                await Run(() => false, 50); Check(men.Any(World.Raging), "halbtote Berserker toben"); await Look("235-raserei", 8.7f, 9.7f, 6, 20); await Look("236-raserei-nah", 8.6f, 9.6f, 4, -60); Away(); await Run(() => false, 3);
            }
            // Je ein Dorf der drei Völker im Spiel: Wunder, Feste, Kloster, Markt und Höfe, dazwischen Leute und die Sondertruppe auf dem Marsch
            foreach (var (p, name) in new[] { (2, "franken"), (1, "wikinger"), (0, "osmanen") })
            {
                if (!Only("dorf-" + name)) continue; int placed = 0, wanted = 0;
                void Build(Kind k, int x, int y) { wanted++; for (int r = 0; r < 5; r++) for (int b = -r; b <= r; b++) for (int c = -r; c <= r; c++) if (Math.Max(Math.Abs(b), Math.Abs(c)) == r && w.CanPlace(p, k, ox + x + c, oy + y + b)) { w.AddBuilding(k, p, ox + x + c, oy + y + b, true); placed++; return; } }
                foreach (var (k, x, y) in new[] { (Kind.Wonder, 15, 17), (Kind.Fortress, 23, 18), (Kind.Hall, 8, 17), (Kind.Abbey, 3, 17), (Kind.Market, 13, 11), (Kind.Tavern, 18, 12), (Kind.Barracks, 23, 12), (Kind.Smithy, 9, 12), (Kind.Hut, 5, 13), (Kind.Hut, 6, 10), (Kind.Hut, 9, 8), (Kind.Hut, 18, 8), (Kind.Hut, 22, 8), (Kind.Hut, 28, 14), (Kind.Hut, 28, 18), (Kind.Tower, 31, 12), (Kind.Tower, 1, 14), (Kind.Field, 12, 7), (Kind.Wheat, 14, 7), (Kind.Wheat, 14, 4), (Kind.Mill, 11, 4), (Kind.Bakery, 21, 5) }) Build(k, x, y);
                var fields = w.Buildings.Where(b => b.Owner == p && b.Def.Tilled).ToArray(); var folkTroop = Showpiece.Own(folk[p]).troop; int seen = 0;
                foreach (var b in fields) { var man = U(Kind.Settler, b.TX - ox + 1, b.TY - oy - .4f, p); w.Execute(new Command { Type = Cmd.Gather, Player = (byte)p, Ids = new[] { man.Id }, Target = b.Id }); }
                foreach (var (x, y, tx, ty) in new[] { (12f, 10.3f, 17f, 10.4f), (17f, 10f, 12f, 9.9f), (21f, 11f, 21.4f, 15.6f), (7f, 12f, 12f, 15.4f), (16.4f, 15.6f, 8f, 15.8f), (26.5f, 15f, 21f, 16f) }) { var man = U(Kind.Settler, x, y, p); w.Execute(new Command { Type = Cmd.Move, Player = (byte)p, Ids = new[] { man.Id }, X = (int)((ox + tx) * F), Y = (int)((oy + ty) * F) }); }
                var march = new List<Entity>(); for (int i = 0; i < 12; i++) march.Add(U(folkTroop, 6 + .85f * (i / 2), 14.3f + .85f * (i % 2), p)); for (int i = 0; i < 4; i++) march.Add(U(Kind.Rider, 2.6f + 1.4f * (i / 2), 14.2f + 1.1f * (i % 2), p));
                foreach (var u in march) w.Execute(new Command { Type = Cmd.Move, Player = (byte)p, Ids = new[] { u.Id }, X = u.X + 12 * 1024, Y = u.Y }); await Run(() => ++seen < 0, 110); Check(placed == wanted, $"Dorf der {Defs.FactionNames[(int)folk[p]]}: {placed} von {wanted} Bauten stehen");
                await Look("24" + (7 - p) + "-dorf-" + name, 16.5f, 14.6f, 30, 0); await Look("24" + (7 - p) + "-dorf-" + name + "-nah", 15.5f, 14.4f, 14, -28); await Look("24" + (7 - p) + "-dorf-" + name + "-gasse", 12.5f, 12.4f, 8.5f, 24);
                // Wieder abtragen: Das nächste Dorf kommt auf denselben Platz
                bool Here(Entity e) => e.Owner == p && e.X >> 10 >= ox - 3 && e.X >> 10 < ox + 37 && e.Y >> 10 >= oy - 3 && e.Y >> 10 < oy + 37;
                foreach (var b in w.Buildings.Where(Here)) { b.Dead = true; for (int y = b.TY; y < b.TY + b.Size; y++) for (int x = b.TX; x < b.TX + b.Size; x++) { w.Occ[y * w.Size + x] = 0; w.Block[y * w.Size + x] = 0; } }
                foreach (var u in w.Units.Where(Here)) u.Dead = true; await Run(() => false, 3);
            }
            if (Only("feldschlacht"))
            {
                var guns = Row(Kind.Janissary, 9, 9, 10, 0, 0, .8f).Concat(Row(Kind.Janissary, 8, 8.1f, 10.4f, 0, 0, .8f)).ToArray(); var big = Row(Kind.Cannon, 3, 5.4f, 10.5f, 0, 0, 2.8f); var wild = Row(Kind.Berserker, 8, 19.4f, 10.2f, 1, 0, .85f).Concat(Row(Kind.Berserker, 7, 20.4f, 10.6f, 1, 0, .85f)).ToArray(); var axes = Row(Kind.Axeman, 7, 9.6f, 3.4f, 2, .85f, 0).Concat(Row(Kind.Lancer, 4, 10.4f, 1.8f, 2, 1.2f, 0)).ToArray();
                void March(Entity[] l, float x, float y) => w.Execute(new Command { Type = Cmd.AttackMove, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = (int)((ox + x) * F), Y = (int)((oy + y) * F) });
                March(wild, 9, 13); March(axes, 9.5f, 10); March(guns, 10.5f, 13); March(big, 6, 13); Check(await Run(() => wild.Any(e => e.LastAttackTick > 0) && guns.Count(e => e.LastAttackTick > 0) > 8, 500), "Berserker und Axtwerfer stürmen die Linie der Janitscharen"); await Look("250-feldschlacht", 11, 11.5f, 13, 18); await Run(() => false, 22); await Look("251-feldschlacht-nah", 10.4f, 12.4f, 8, -35); await Run(() => false, 40); await Look("252-feldschlacht", 10.5f, 11.5f, 10, 40); Away();
            }
        }
    }
}
