using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf „siedlung“: Felder, Mühle, Bäckerei, Brauhaus und Schenke in Betrieb, dazu Stimmung, Steuern und Verkauf über die Oberfläche.</summary>
    sealed partial class SelfTest
    {
        /// <summary>Probelauf „bau“: dieselben Gebäude nebeneinander in fünf Bauabschnitten, dazu Mauer, Tor, Palisade und Felder.</summary>
        async Task Sites()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; w.Players[m.Me].Era = 3; var (ox, oy) = Cleared(w, 26); App.Clean = true; m.Selection.Clear(); m.Log.Clear();
            var stages = new[] { 0, .2f, .45f, .7f, .93f }; int bad = 0; void B(Kind k, int x, int y, float done) { if (!w.CanPlace(m.Me, k, ox + x, oy + y)) { bad++; GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return; } var b = w.AddBuilding(k, m.Me, ox + x, oy + y, done >= 1); if (done < 1) b.Progress = (int)(b.Def.BuildTicks * done); }
            var rows = new[] { (Kind.Hut, 2), (Kind.Smithy, 5), (Kind.Barracks, 9), (Kind.Hall, 13), (Kind.Tower, 17), (Kind.Fortress, 20) }; foreach (var (k, y) in rows) for (int i = 0; i < stages.Length; i++) B(k, 1 + i * 5, y, stages[i]);
            async Task Look(string name, float x, float y, float zoom, float yaw = 0) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(12); await Shot(name); }
            async Task Let(int ticks) { m.Client.Paused = false; int t0 = w.Tick; await Until(() => w.Tick > t0 + ticks, 20); m.Client.Paused = true; } await Let(2); // Der Nebel lichtet sich erst mit dem nächsten Takt
            await Look("k0-ueberblick", 13, 11, 27); await Look("k1-huetten", 11, 4, 10); await Look("k2-kaserne", 9, 10, 8.5f); await Look("k3-halle", 14, 14, 9); await Look("k4-turm", 11, 18, 9); await Look("k5-feste", 14, 21.5f, 11);
            foreach (var b in w.Buildings.FindAll(b => b.Owner == m.Me && b.TX >= ox && b.TY >= oy && b.TX < ox + 26 && b.TY < oy + 26)) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)m.Me, Ids = new[] { b.Id } }); await Let(60);
            for (int x = 1; x < 11; x++) B(Kind.Wall, x, 8, (x - 1) / 10f); B(Kind.Gate, 12, 8, .5f); B(Kind.Bastion, 15, 8, .5f); B(Kind.Bastion, 18, 8, .85f); for (int x = 1; x < 11; x++) B(Kind.Palisade, x, 5, (x - 1) / 10f); for (int i = 0; i < 5; i++) B(Kind.Field, 1 + i * 4, 11, stages[i]); for (int i = 0; i < 5; i++) B(Kind.Wheat, 1 + i * 4, 15, stages[i]);
            await Let(2); await Look("k6-mauer", 6, 7.5f, 9); await Look("k7-tor", 15, 9, 9); await Look("k8-felder", 10, 14, 13); Check(bad == 0, $"alle Baustellen passen auf den Platz ({bad} nicht)");
        }
        async Task Town()
        {
            var m = App.I.Match; var w = m.W; var me = w.Players[m.Me]; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; me.Era = 3; var (ox, oy) = Cleared(w, 24);
            Entity B(Kind k, int x, int y) { var b = w.CanPlace(m.Me, k, ox + x, oy + y) ? w.AddBuilding(k, m.Me, ox + x, oy + y, true) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            Entity U(float x, float y) => w.AddUnit(Kind.Settler, m.Me, (int)((ox + x) * 1024), (int)((oy + y) * 1024));
            void Hire(Entity u, Entity b) => w.Execute(new Command { Type = Cmd.Gather, Player = (byte)m.Me, Ids = new[] { u.Id }, Target = b.Id });
            async Task Look(string name, float x, float y, float zoom, float yaw = 0) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(12); await Shot(name); }
            async Task<bool> Run(Func<bool> until, int ticks) { m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 90); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(2); return until(); }

            // Ein Dorf: hinten die Felder, in der Mitte Lager und Werkstätten, vorn die Schenke
            B(Kind.Depot, 11, 11); var mill = B(Kind.Mill, 7, 12); var bakery = B(Kind.Bakery, 14, 11); var brewery = B(Kind.Brewery, 17, 12); var tavern = B(Kind.Tavern, 11, 5);
            var fields = new[] { B(Kind.Wheat, 6, 16), B(Kind.Wheat, 8, 16), B(Kind.Wheat, 10, 16), B(Kind.Hopyard, 14, 16), B(Kind.Hopyard, 17, 16), B(Kind.Field, 20, 14) }; foreach (var (x, y) in new[] { (5, 9), (7, 6), (16, 7), (18, 5), (20, 9), (4, 13) }) B(Kind.Hut, x, y);
            for (int i = 0; i < fields.Length; i++) Hire(U(fields[i].TX - ox + 1, fields[i].TY - oy - .5f), fields[i]); Hire(U(8, 11), mill); Hire(U(14, 10), bakery); Hire(U(17, 11), brewery); for (int i = 0; i < 6; i++) U(9.5f + i * 1.1f, 3.4f + i % 2);
            foreach (var (r, n) in new[] { (Res.Grain, 60), (Res.Flour, 60), (Res.Hops, 60), (Res.Bread, 40), (Res.Beer, 60) }) me.Stock[(int)r] = n; me.Mood = 78; me.Merry = 90; me.Loaf = 60;
            Check(await Run(() => mill.Amount > 0 && bakery.Amount > 0 && brewery.Amount > 0 && w.WorkerOf(mill)?.Working == true && w.WorkerOf(bakery)?.Working == true && w.WorkerOf(brewery)?.Working == true, 700), "alle drei Werkstätten arbeiten"); await Run(() => false, 60); App.Clean = true; m.Selection.Clear(); m.Log.Clear(); await Wait(3);
            if (Film > 0)
            {
                Eye E(float x, float y, float zoom, float yaw) => new(ox + x, oy + y, zoom, yaw); int k = 0; foreach (var u in w.Units.FindAll(u => u.Owner == m.Me && u.Kind == Kind.Settler && u.Order == Order.Idle)) { w.Execute(new Command { Type = Cmd.Move, Player = (byte)m.Me, Ids = new[] { u.Id }, X = (int)((ox + (k % 2 == 0 ? 17.5f : 6.5f)) * 1024), Y = (int)((oy + 8.2f + k * .35f) * 1024) }); k++; }
                await Reel("dorf", 4.4f, E(13.5f, 11.5f, 20, -18), E(12.6f, 6.8f, 9.5f, 6)); if (!Wants("dorf")) await Run(() => false, 70);
                // Zur Ernte fangen alle drei Schnitter eben erst an, sonst gingen sie mit voller Garbe aus dem Bild
                if (Wants("ernte")) await Run(() => { var mowers = w.Units.FindAll(u => u.Owner == m.Me && u.Working && w.Get(u.Target)?.Kind == Kind.Wheat); foreach (var u in mowers) u.CarryAmount = 0; return mowers.Count >= 3; }, 500);
                await Reel("ernte", 4.8f, E(11.1f, 17.4f, 6.0f, 26), E(10.4f, 17.4f, 4.4f, -4)); await Reel("handwerk", 3, E(17.5f, 11.5f, 11, 14), E(15.6f, 11.2f, 9, 0)); return;
            }
            await Look("110-dorf", 12.5f, 11.5f, 21); await Look("111-schenke", 12.5f, 6.2f, 8); await Look("112-baeckerei", 15, 11.2f, 6.5f); await Look("113-brauhaus", 18, 12.2f, 6.5f); await Look("114-muehle", 8, 13, 8.5f, 12); await Look("115-weizen", 9, 16.5f, 8, -15); await Look("116-hopfen", 16.5f, 16.4f, 8, 15);
            await Usage();

            async Task Usage()
            {
                // Bedienung: Baumenü mit drei Seiten, Arbeit per Rechtsklick, Stimmungsfeld, Verkauf
                App.Clean = false; m.Rig.Yaw = 0; m.Rig.JumpTo(ox + 12.5f, oy + 8); m.Rig.Zoom(17); var hand = w.Units.Find(u => u.Owner == m.Me && u.Kind == Kind.Settler && u.Order == Order.Idle); m.Selection.Clear(); m.Selection.Add(hand); await Frames(6);
                await Tap(Key.B); await Frames(3); await Shot("117-baumenue"); await Tap(Key.R); Check(m.Placing == Kind.Mill, "Baumenü, Seite Versorgung: Taste R wählt die Mühle"); await Tap(Key.Escape); await Tap(Key.B); await Frames(2); await Tap(Key.E); Check(m.Placing == Kind.Wall, "Seite Burg: Taste E wählt die Mauer"); await Tap(Key.Escape); await Tap(Key.B); await Frames(2); await Tap(Key.Q); Check(m.Placing == Kind.Hut, "wieder vorn: Taste Q wählt die Hütte"); await Tap(Key.Escape);
                // Der Bäcker geht, ein anderer übernimmt per Rechtsklick
                var baker = w.WorkerOf(bakery); w.Execute(new Command { Type = Cmd.Move, Player = (byte)m.Me, Ids = new[] { baker.Id }, X = baker.X, Y = baker.Y - 2048 }); m.Client.Paused = false; await Until(() => w.WorkerOf(bakery) == null, 5); Check(w.WorkerOf(bakery) == null, "Werkstatt ohne Arbeiter");
                foreach (var kind in new[] { Kind.Wheat, Kind.Hopyard }) { var hands = w.Buildings.FindAll(b => b.Kind == kind && b.Owner == m.Me && w.WorkerOf(b) != null); if (hands.Count > 0) { var u = w.WorkerOf(hands[0]); w.Execute(new Command { Type = Cmd.Move, Player = (byte)m.Me, Ids = new[] { u.Id }, X = u.X, Y = u.Y - 3072 }); } } int crop = w.Buildings.FindAll(b => b.Owner == m.Me && b.Built && (b.Def.Tilled || b.Def.Crafts) && w.WorkerOf(b) == null).Count; Check(await Until(() => m.Hud.VacantCount == crop && crop > 0, 4), $"{crop} unbesetzte Arbeitsplätze tragen ein Schild"); m.Selection.Clear(); m.Selection.Add(bakery); await Wait(.6f); await Shot("118-werkstatt-leer");
                foreach (var (zoom, name) in new[] { (9f, "nah"), (40f, "fern") }) { m.Rig.JumpTo(ox + 12.5f, oy + 11); m.Rig.Zoom(zoom); m.Selection.Clear(); await Wait(.4f); await Shot("118-schilder-" + name); } m.Rig.JumpTo(ox + 12.5f, oy + 8); m.Rig.Zoom(17); await Frames(4);
                Vector2 Sign(Entity b) { for (float y = 0; y < 200; y += 3) { m.Rig.Project(m.View.PosOf(b, 1) + Vector3.Up * ModelCache.Height(b, m.W), out var p); p.Y -= y; if (m.Hud.SignAt(p) == b) return p; } return Vector2.Zero; }
                await Click(Sign(bakery)); Check(m.Selection.Count == 1 && m.Selection[0] == bakery, "ein Klick auf das Schild wählt die Bäckerei"); m.Hud.ShowVacant(); Check(m.Selection.Count == 1 && w.WorkerOf(m.Selection[0]) == null, "„Unbesetzt“ springt zu einem freien Arbeitsplatz"); m.Rig.JumpTo(ox + 12.5f, oy + 8); await Frames(4);
                m.Selection.Clear(); m.Selection.Add(hand); await Frames(2); await Click(Sign(bakery), MouseButton.Right); Check(await Until(() => w.WorkerOf(bakery) == hand, 6), "Rechtsklick auf das Schild der Bäckerei: der Siedler arbeitet dort"); await Frames(3); Check(m.Hud.VacantCount == crop - 1, "und das Schild ist weg");
                // Stimmungsfeld mit Taste L; Knöpfe für Steuern und Rationen
                await Tap(Key.L); await Frames(3); Check(m.Hud.ShowMood, "Taste L öffnet das Stimmungsfeld"); float bx = Ui.W - Hud.MoodW - 8 + 16 + 78, bw = (Hud.MoodW - 32 - 78 + 4) / 4f; await Gui(bx + bw * 2.5f, 76 + 12 + 36 + 18 + 26 + 14); Check(await Until(() => me.Tax == 2, 5), "Steuern auf mittel"); await Gui(bx + bw * 3.5f, 76 + 12 + 36 + 18 + 26 + 58 + 14); Check(await Until(() => me.Ration == 3, 5), "Rationen auf doppelt"); await Frames(6); await Shot("119-stimmung");
                Check(m.Selection.Count == 1 && m.Selection[0] == hand, "Klicks im Stimmungsfeld ändern die Auswahl nicht"); me.Stock[(int)Res.Bread] = 250; me.Stock[3] = 0; var market = B(Kind.Market, 1, 13) ?? B(Kind.Market, 20, 4); m.Selection.Clear(); m.Selection.Add(market); await Frames(4); await Shot("120-handelsplatz"); await Tap(m.Hud.KeyOf("Brot\n> Silber")); Check(await Until(() => me.Stock[(int)Res.Bread] <= 150 && me.Stock[3] >= w.GoodsYield(m.Me), 5), "Handelsplatz: 100 Brot verkauft"); await Tap(Key.Escape); Check(!m.Hud.ShowMood && !m.Hud.Modal, "Esc schließt zuerst das Stimmungsfeld");
                // Eine blühende Siedlung wächst von selbst, aus einer elenden gehen die Leute
                m.Client.Paused = true; me.Tax = 0; me.Mood = 92; me.Merry = 100; me.Loaf = 100; me.Fed = 100; me.Stock[0] = 900; me.Stock[(int)Res.Bread] = 300; me.Stock[(int)Res.Beer] = 200; int folk = w.SettlersOf(m.Me); m.Log.Clear(); GD.Print($"  Info: {folk} Siedler, Bevölkerung {me.Pop}/{me.PopCap}, Ziel {w.SwayOf(me).Goal}");
                Check(await Run(() => w.SettlersOf(m.Me) > folk, 1400), "bei bester Stimmung zieht ein Siedler zu"); var guest = w.Units.Find(u => u.Owner == m.Me && u.Fresh); if (guest != null) { m.Rig.JumpTo(guest.X * Util.F, guest.Y * Util.F); m.Rig.Zoom(10); m.Selection.Clear(); m.Selection.Add(guest); await Frames(12); await Shot("121-zuzug"); }
                me.Mood = 8; me.Tax = 3; me.Ration = 0; me.Merry = 0; me.Loaf = 0; Check(await Run(() => w.Units.Exists(u => u.Owner == m.Me && u.Order == Order.Leave), 1400), "im Elend geht jemand fort"); await Run(() => false, 50); var gone = w.Units.Find(u => u.Owner == m.Me && u.Order == Order.Leave); if (gone != null) { m.Rig.JumpTo(gone.X * Util.F, gone.Y * Util.F); m.Rig.Zoom(10); m.Selection.Clear(); m.Selection.Add(gone); m.Hud.ShowMood = true; await Frames(12); await Shot("122-weggang"); }
            }
        }
    }
}
