using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf „drehen“: Gebäude mit Taste und Maus ausrichten, Sammelpunkte setzen und aufheben. „seiten“: alle Gebäude in vier Richtungen.</summary>
    sealed partial class SelfTest
    {
        async Task Sides()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; w.Players[m.Me].Era = 3; var (ox, oy) = Cleared(w, 30); App.Clean = true; m.Selection.Clear(); m.Log.Clear(); int bad = 0;
            async Task Look(string name, float x, float y, float zoom, float yaw = 45) { if (OS.GetEnvironment("NUR") is { Length: > 0 } only && !name.Contains(only)) return; m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(12); await Shot(name); }
            async Task Let(int ticks) { m.Client.Paused = false; int t0 = w.Tick; await Until(() => w.Tick > t0 + ticks, 20); m.Client.Paused = true; }
            var kinds = new List<Kind>(); foreach (var k in Defs.Buildable) if (World.Turns(k) && !World.Fitted(k) && k != Kind.Weir) kinds.Add(k); int page = 0;
            // Je Bild vier Gebäude, jedes in allen vier Richtungen, in der üblichen Ansicht
            for (int at = 0; at < kinds.Count; at += 4)
            {
                foreach (var b in w.Buildings.FindAll(b => b.Owner == m.Me && b.TX >= ox && b.TY >= oy && b.TX < ox + 30 && b.TY < oy + 30)) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)m.Me, Ids = new[] { b.Id } }); await Let(50); int y = 8; float widest = 0;
                for (int i = at; i < Math.Min(at + 4, kinds.Count); i++) { int s = Defs.Get(kinds[i]).Size; for (int d = 0; d < 4; d++) { int x = 8 + d * 4; if (w.CanPlace(m.Me, kinds[i], ox + x, oy + y)) { var b = w.AddBuilding(kinds[i], m.Me, ox + x, oy + y, true, d); if (b.Facing != d) bad++; } else bad++; } y += s + 1; widest = Math.Max(widest, s); }
                await Let(2); await Look($"130-seiten-{page}", 15, (8 + y) * .5f, 19); await Look($"131-seiten-{page}", 15, (8 + y) * .5f, 19, 225); page++;
            }
            Check(bad == 0, $"alle Gebäude stehen in allen vier Richtungen ({kinds.Count} Arten, {bad} Fehler)");
        }
        async Task Turning()
        {
            var m = App.I.Match; var w = m.W; var me = w.Players[m.Me]; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; me.Era = 3; var (ox, oy) = Cleared(w, 28); for (int i = 0; i < 4; i++) me.Stock[i] = 6000; m.Log.Clear();
            async Task Look(string name, float x, float y, float zoom, float yaw = 45) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(12); await Shot(name); }
            async Task Let(int ticks) { m.Client.Paused = false; int t0 = w.Tick; await Until(() => w.Tick > t0 + ticks, 20); m.Client.Paused = true; await Frames(2); }
            async Task<bool> Soon(Func<bool> f, float sec = 5) { m.Client.Paused = false; bool ok = await Until(f, sec); m.Client.Paused = true; await Frames(2); return ok; }
            Entity B(Kind k, int x, int y, int wish = -1) => w.CanPlace(m.Me, k, ox + x, oy + y) ? w.AddBuilding(k, m.Me, ox + x, oy + y, true, wish) : null; Entity At(Kind k, int x, int y) => w.Buildings.Find(b => b.Kind == k && b.TX == ox + x && b.TY == oy + y && b.Owner == m.Me);
            Vector2 Px(float x, float y) { m.Rig.Project(Util.At(ox + x, m.View.Land.Height(ox + x, oy + y), oy + y), out var p); return p; }
            async Task Move(Vector2 p) { Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Frames(3); }
            async Task Press(Vector2 p, bool down, MouseButton b = MouseButton.Left) { Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = down }); await Frames(3); }
            async Task Key2(Key k) { Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = true }); await Frames(1); await Tap(k); Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = false }); await Frames(1); }
            var man = w.AddUnit(Kind.Settler, m.Me, (ox + 20) * 1024, (oy + 4) * 1024); await Let(2); void Pick(Entity e) { m.Selection.Clear(); m.Selection.Add(e); } m.Rig.Yaw = 45; m.Rig.JumpTo(ox + 13, oy + 11); m.Rig.Zoom(19); await Frames(6);

            // Taste R: im Uhrzeigersinn, mit Umschalt zurück; gebaut wird, wie die Vorschau steht
            Pick(man); m.BeginPlace(Kind.Barracks); await Move(Px(9.5f, 9.5f)); Check(m.Placing == Kind.Barracks && m.Side == World.South, "Vorschau der Kaserne blickt zuerst nach Süden"); Check(m.TurnHint != null, "Hinweis: " + m.TurnHint);
            await Tap(Key.R); await Frames(2); Check(m.Side == 1, "Taste R dreht nach Westen"); await Tap(Key.R); await Tap(Key.R); await Frames(2); Check(m.Side == 0, "nach dreimal R blickt sie nach Osten"); await Key2(Key.R); await Frames(8); Check(m.Side == 2, "Umschalt+R dreht zurück nach Norden"); await Tap(Key.R); await Frames(12); await Shot("140-drehen-taste");
            await Click(Px(9.5f, 9.5f)); Check(await Soon(() => At(Kind.Barracks, 8, 8) != null) && At(Kind.Barracks, 8, 8).Facing == 0, "Kaserne steht mit der Tür nach Osten"); var camp = At(Kind.Barracks, 8, 8);
            // Ziehen: Die Vorderseite folgt dem Zeiger, Loslassen baut
            Pick(man); m.BeginPlace(Kind.Smithy); await Move(Px(15, 9)); Check(m.Side == 0, "die Richtung gilt auch für das nächste Gebäude"); await Press(Px(15, 9), true); Check(At(Kind.Smithy, 14, 8) == null, "gedrückt halten baut noch nicht"); await Move(Px(12.4f, 9)); Check(m.Side == 1, "nach links gezogen: Westen"); await Move(Px(15, 11.8f)); Check(m.Side == 2, "nach oben gezogen: Norden"); await Move(Px(15, 5.8f)); await Frames(10); Check(m.Side == 3, "nach unten gezogen: Süden"); await Shot("141-drehen-ziehen");
            await Press(Px(15, 5.8f), false); Check(await Soon(() => At(Kind.Smithy, 14, 8) != null) && At(Kind.Smithy, 14, 8).Facing == 3, "Schmiede steht dort, wo gedrückt wurde, und blickt nach Süden");
            // Abbrechen mit der rechten Taste, auch mitten im Ziehen
            Pick(man); m.BeginPlace(Kind.Hut); await Move(Px(20, 9)); await Press(Px(20, 9), true); await Press(Px(20, 9), true, MouseButton.Right); await Press(Px(20, 9), false, MouseButton.Right); await Press(Px(20, 9), false); await Let(8); Check(m.Placing == Kind.None && At(Kind.Hut, 19, 8) == null, "Rechtsklick beim Ziehen bricht ab");
            // Belegter Platz: rot, kein Bau
            Pick(man); m.BeginPlace(Kind.Hut); await Move(Px(9.5f, 9.5f)); await Tap(Key.R); await Frames(8); await Shot("142-belegt"); int huts = w.Buildings.FindAll(b => b.Owner == m.Me && b.Kind == Kind.Hut).Count; await Click(Px(9.5f, 9.5f)); await Let(8); Check(w.Buildings.FindAll(b => b.Owner == m.Me && b.Kind == Kind.Hut).Count == huts, "auf belegtem Platz wird nicht gebaut"); await Tap(Key.Escape); Check(m.Placing == Kind.None, "Esc bricht ab");
            // Ohne Bauauftrag bleibt R die Taste des vierten Befehls
            Pick(man); await Tap(Key.R); Check(m.Placing != Kind.None, "ohne Bauauftrag wählt R wie bisher ein Gebäude: " + m.Placing); await Tap(Key.Escape);
            // Treppe in der Ecke zweier Mauern: R wechselt die Mauer
            for (int i = 4; i < 12; i++) B(Kind.Wall, i, 20); for (int i = 14; i < 20; i++) B(Kind.Wall, 4, i); await Let(2); Pick(man); m.Rig.JumpTo(ox + 8, oy + 17); await Frames(4); m.BeginPlace(Kind.Stair); await Move(Px(5.5f, 19.5f)); int first = m.Side; string hint = m.TurnHint; await Tap(Key.R); await Frames(8); Check(m.Side != first && (first == 1 || first == 2) && (m.Side == 1 || m.Side == 2), $"Treppe in der Ecke: von Seite {first} zu {m.Side} ({hint})"); int second = m.Side; await Shot("143-treppe"); await Click(Px(5.5f, 19.5f)); Check(await Soon(() => At(Kind.Stair, 5, 19) != null) && At(Kind.Stair, 5, 19).Facing == second, "Treppe lehnt an der gewählten Mauer");
            Pick(man); m.BeginPlace(Kind.Stair); await Move(Px(9.5f, 19.5f)); first = m.Side; await Tap(Key.R); await Frames(3); Check(m.Side == first && first == 2, "an nur einer Mauer bleibt sie: " + m.TurnHint); await Tap(Key.Escape);
            Pick(man); m.BeginPlace(Kind.Gate); await Move(Px(16.5f, 17.5f)); await Tap(Key.R); await Frames(8); await Shot("144-tor"); await Click(Px(16.5f, 17.5f)); Check(await Soon(() => At(Kind.Gate, 16, 17) != null), "freistehendes Tor gedreht gebaut");
            Pick(man); m.BeginPlace(Kind.Gate); await Move(Px(7.5f, 20.5f)); GD.Print("  Info: Tor in der Mauer: " + m.TurnHint); await Tap(Key.Escape);

            // Sammelpunkt: Fahne mit Weg, auch über das Ziel hinaus nutzbar, auf dem Gebäude selbst aufgehoben
            foreach (var b in w.Buildings) if (b.Owner == m.Me && !b.Built) { b.Built = true; b.Progress = b.Def.BuildTicks; b.Hp = b.MaxHp; } await Let(2); Pick(camp); m.Rig.JumpTo(ox + 13, oy + 10); await Frames(20); await Shot("145-ohne-sammelpunkt");
            await Click(Px(18, 6), MouseButton.Right); Check(await Soon(() => camp.HasRally) && Math.Abs(camp.RallyX - (ox + 18) * 1024) < 300, "Rechtsklick setzt den Sammelpunkt"); m.Client.Paused = false; await Wait(1.2f); m.Client.Paused = true; await Shot("146-sammelpunkt"); m.Selection.Clear(); await Frames(20); await Shot("147-nicht-ausgewaehlt");
            Pick(camp); await Tap(Key.Q); m.Client.Speed = 4; Entity fresh = null; bool out_ = await Soon(() => (fresh = w.Units.Find(u => u.Owner == m.Me && u.Kind == camp.Def.Trains[0])) != null, 60); if (out_) { float dx = fresh.X / 1024f - ox - 9.5f, dy = fresh.Y / 1024f - oy - 9.5f; Check(dx > 1.2f && Math.Abs(dy) < 2.6f, $"Neue treten vor die Tür im Osten ({dx:0.0}|{dy:0.0})"); } else Check(false, "Ausbildung abgeschlossen"); bool near_ = out_ && await Soon(() => FMath.Dist(fresh.X, fresh.Y, camp.RallyX, camp.RallyY) < 1500 || fresh.Order == Order.Attack || fresh.Dead, 30); Check(near_, "und gehen zur Fahne" + (out_ ? $" ({fresh.Order}, {fresh.X / 1024f - ox:0.0}|{fresh.Y / 1024f - oy:0.0}, Ziel {w.Get(fresh.Target)?.Def.Name ?? "keins"})" : "")); m.Client.Speed = 1;
            var smithy = At(Kind.Smithy, 14, 8); await Click(On(smithy, .5f), MouseButton.Right); Check(await Soon(() => camp.RallyTarget == smithy.Id) && camp.RallyY < (oy + 8) * 1024, "auf ein Haus geklickt: Sammelpunkt vor dessen Tür"); m.Client.Paused = false; await Wait(1f); m.Client.Paused = true; await Shot("148-vor-der-tuer");
            await Click(On(camp, .8f), MouseButton.Right); Check(await Soon(() => !camp.HasRally), "Rechtsklick auf die Kaserne selbst hebt ihn auf"); await Frames(10); await Shot("149-aufgehoben");
            // Mehrere Gebäude gemeinsam, eines davon am Baum
            var stable = B(Kind.Stable, 14, 13, 1); var range = B(Kind.Range, 8, 3, 2); await Let(2); m.Selection.Clear(); m.Selection.AddRange(new[] { camp, stable, range }); await Frames(3); await Click(Px(20, 11), MouseButton.Right); Check(await Soon(() => camp.HasRally && stable.HasRally && range.HasRally), "drei Gebäude mit gemeinsamem Sammelpunkt"); m.Client.Paused = false; await Wait(1f); m.Client.Paused = true; await Shot("150-gemeinsam"); await Click(On(stable, .8f), MouseButton.Right); Check(await Soon(() => !camp.HasRally && !stable.HasRally && !range.HasRally), "gemeinsam aufgehoben");
            var hall = w.Buildings.Find(b => b.Owner == m.Me && b.Kind == Kind.Hall); Pick(hall); m.Rig.JumpTo(hall.X * Util.F, hall.Y * Util.F); m.Rig.Zoom(20); await Frames(8); Entity tree = null; float near = 1e9f; foreach (var n in w.Nodes) if (n.Kind == Kind.Tree) { float d = new Vector2(n.X - hall.X, n.Y - hall.Y).Length(); if (d < near) { near = d; tree = n; } } m.Rig.JumpTo((hall.X + tree.X) * Util.F / 2, (hall.Y + tree.Y) * Util.F / 2); await Frames(6); await Click(On(tree, .5f), MouseButton.Right); Check(await Soon(() => hall.HasRally && hall.RallyTarget == tree.Id), "Markthalle: Sammelpunkt am Baum"); m.Client.Paused = false; await Wait(1f); m.Client.Paused = true; await Shot("151-am-wald"); Sky.Fixed = .8f; await Frames(6); await Shot("152-nachts"); Sky.Fixed = Sky.Noon;
            // Banner beim Platzieren, ohne Pause
            Pick(man); m.Rig.JumpTo(ox + 13, oy + 10); await Frames(2); m.BeginPlace(Kind.Tavern); m.Client.Paused = false; await Move(Px(20, 7)); await Frames(6); Check(m.TurnHint != null, "Hinweis beim Platzieren: " + m.TurnHint); await Shot("154-hinweis"); await Tap(Key.Escape); m.Client.Paused = true;
            // Karte drehen: Knöpfe und Nordmarke an der Übersichtskarte, Tasten, Strg + Mausrad
            async Task Wheel(MouseButton b) { var p = Px(15, 10); await Move(p); Input.ParseInputEvent(new InputEventKey { Keycode = Key.Ctrl, PhysicalKeycode = Key.Ctrl, Pressed = true }); await Frames(1); Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = true }); Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = false }); await Frames(2); Input.ParseInputEvent(new InputEventKey { Keycode = Key.Ctrl, PhysicalKeycode = Key.Ctrl, Pressed = false }); await Frames(1); }
            async Task<bool> Aims(float deg) => await Until(() => Math.Abs(m.Rig.Yaw - deg) < .3f, 8); await Move(new Vector2(Ui.W * .5f, Ui.H * .4f) * Ui.Scale); var there = m.Rig.Focus; var c = new Vector2(Ui.W - 130, Ui.H - 126); m.Selection.Clear();
            await Gui(Ui.W - 237, Ui.H - 24); Check(await Aims(90), $"Knopf links dreht die Karte um 45 Grad ({m.Rig.Yaw:0})"); await Gui(Ui.W - 237, Ui.H - 24); Check(await Aims(135), $"noch einmal: {m.Rig.Yaw:0}"); Check((m.Rig.Focus - there).Length() < .01f, "der Blick bleibt an seinem Ort"); await Shot("155-gedreht"); await Gui(Ui.W - 23, Ui.H - 24); Check(await Aims(90), $"Knopf rechts dreht zurück ({m.Rig.Yaw:0})");
            var north = c + new Vector2(0, -(118 * 1.41f * .5f + 9)).Rotated(Mathf.DegToRad(-m.Rig.Yaw)); await Gui(north.X, north.Y); Check(await Aims(45) && !m.Rig.Askew, "Klick auf das N rückt die Ansicht gerade"); float dist = m.Rig.Distance; await Wheel(MouseButton.WheelUp); await Wheel(MouseButton.WheelUp); Check(await Aims(75) && Math.Abs(m.Rig.Distance - dist) < .1f, $"Strg + Mausrad dreht, ohne zu zoomen ({m.Rig.Yaw:0})");
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Period, PhysicalKeycode = Key.Period, Pressed = true }); await Until(() => m.Rig.Yaw < 20, 8); Input.ParseInputEvent(new InputEventKey { Keycode = Key.Period, PhysicalKeycode = Key.Period, Pressed = false }); await Frames(20); Check(m.Rig.Yaw < 20, $"Taste Punkt dreht ({m.Rig.Yaw:0})"); await Tap(Key.Home); Check(await Aims(45), "Pos1 rückt gerade"); m.Rig.Yaw = 700; await Tap(Key.Home); Check(await Aims(765), "auf dem kürzesten Weg"); m.Rig.Yaw = 45;
            foreach (int yaw in new[] { 135, 225, 315 }) await Look("156-ansicht-" + yaw, 12, 12, 24, yaw); App.Clean = true; foreach (var (ex, ey, yaw) in new[] { (.5f, .5f, 225), (w.Size - .5f, .5f, 135), (w.Size - .5f, w.Size - .5f, 45), (.5f, w.Size - .5f, 315) }) await Look("157-rand-" + yaw, ex - ox, ey - oy, 26, yaw); App.Clean = false; m.Rig.Yaw = 45; m.Hud.ShowHelp = true; await Frames(3); await Shot("158-hilfe"); m.Hud.ShowHelp = false; Pick(hall); m.Rig.JumpTo(ox + 13, oy + 10); await Frames(3);
            // Vom Kartenbild aus: Rechtsklick in die Mitte der Übersichtskarte
            await Click(new Vector2(Ui.W - 131, Ui.H - 126) * Ui.Scale, MouseButton.Right); Check(await Soon(() => hall.RallyTarget != tree.Id && Math.Abs(hall.RallyX / 1024f - w.Size * .5f) < w.Size * .12f), "Sammelpunkt über die Übersichtskarte"); await Frames(4); await Shot("153-uebersicht");
        }
    }
}
