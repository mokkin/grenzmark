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
        /// <summary>Völkertafel vor der Partie: ansehen, wählen, auslosen lassen.</summary>
        async Task Choosing(float cx)
        {
            bool Only(string n) => OS.GetEnvironment("NUR") is not string only || only == "" || only.Split(',').Any(n.Contains); async Task Hover(Vector2 p) { p *= Ui.Scale; Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Frames(2); }
            await Gui(cx, 253); await Frames(4); await Shot("05-einzelspiel"); Vector2 Button(int slot) => new Vector2(cx - 430 + 24 + 230 + 70, 195 + 60 + 38 * slot + 18); await Gui(Button(0).X, Button(0).Y); await Frames(3);
            float w = Mathf.Min(1180, Ui.W - 24), h = 716, tall = (h - 56 - 68 - 48 - 8 - 16) / 3; var o = new Vector2((Ui.W - w) / 2 + 24, (Ui.H - h) / 2 + 56); Vector2 Tile(int i) => o + new Vector2(i % 3 * 136 + 64, i / 3 * (tall + 8) + tall / 2);
            string Named(int i) => "050-wahl-" + (i + 1) + "-" + Defs.FactionNames[i].ToLowerInvariant().Replace('ö', 'o'); for (int i = 0; i < 9; i++) if (Only(Named(i))) { await Hover(Tile(i)); int at = i; float t = App.Now; Check(await Until(() => Showpiece.Show((Faction)at, 0) >= 1, 20), $"Schaustück der {Defs.FactionNames[i]} nach {App.Now - t:0.0} s"); await Shot(Named(i)); }
            if (Only("zufall")) { await Hover(o + new Vector2(200, h - 56 - 68 - 24)); await Until(() => false, .3f); await Shot("051-zufall"); }
            await Click(Tile(7) * Ui.Scale); await Frames(3); await Shot("052-gewaehlt"); Check(Options.Folk == 7, "die Wahl bleibt gemerkt"); for (int i = 2; i < 6; i++) await Gui(cx - 430 + 24 + 30 + 60, 195 + 60 + 38 * i + 18); await Frames(3); await Shot("053-gegner");
            await Gui(cx + 430 - 130, 195 + 572 - 40); Check(await Until(() => App.I.Match != null, 20), "Partie gestartet"); var s = App.I.Match.Client.Setup; var folk = s.Slots.Where(q => q.Type >= SlotType.Human).Select(q => q.Faction).ToArray(); Check(s.Slots[0].Faction == Faction.Wikinger && s.Settled && folk.Length == 6 && folk.Distinct().Count() == 6, "Wikinger gegen fünf ausgeloste Völker: " + string.Join(", ", folk));
            await Frames(10); await Tap(Key.F1); Hud.ShowTab(9); await Frames(4); await Until(() => Showpiece.Show(Faction.Wikinger, 0) >= 1, 20); await Shot("054-hilfe");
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
        }
    }
}
