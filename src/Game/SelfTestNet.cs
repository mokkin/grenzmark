using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Net;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probeläufe fürs Spiel zu mehreren: „netzspiel“ als Gastgeber, „netzgast“ als Mitspieler, „netzzuschauer“ auf der Tribüne. Die anderen spielen im selben Programm mit, nur ohne Bild.</summary>
    sealed partial class SelfTest
    {
        readonly List<GameClient> mates = new List<GameClient>();
        public override void _Process(double dt) { foreach (var c in mates.ToArray()) c.Update(dt); }
        GameClient Mate(string name, ulong id, int port, bool watch = false, string token = "", GameServer server = null, SaveGame save = null) { var c = new GameClient("127.0.0.1", port, name, token, save) { Id = id, Watch = watch, Server = server }; mates.Add(c); return c; }
        /// <summary>Jemand geht, mit oder ohne Abschied.</summary>
        void Gone(GameClient c, bool crash) { mates.Remove(c); if (crash) c.Cut(); else c.Dispose(); }
        /// <summary>Drückt den Knopf mit dieser Aufschrift.</summary>
        async Task Press(string label)
        {
            Ui.Keys ??= new Dictionary<string, (Rect, bool)>(); await Frames(2); if (!Ui.Keys.TryGetValue(label, out var k)) { Check(false, $"Knopf „{label}“ fehlt; zu sehen sind: " + string.Join(" | ", Ui.Keys.Keys)); return; } if (!k.On) Check(false, $"Knopf „{label}“ ist gesperrt"); await Gui(k.At.x + k.At.width / 2, k.At.y + k.At.height / 2); await Frames(2);
        }
        async Task<bool> Offers(string label, float sec = 2) { Ui.Keys ??= new Dictionary<string, (Rect, bool)>(); return await Until(() => Ui.Keys.ContainsKey(label), sec); }
        static GameSetup Party(int humans, uint seed, params int[] teams)
        {
            var s = new GameSetup { Seed = seed, Map = MapType.Heide, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = i >= teams.Length ? new Slot { Type = SlotType.Closed, Team = (byte)i } : i < humans ? new Slot { Type = i == 0 ? SlotType.Human : SlotType.Open, Team = (byte)teams[i], Faction = (Faction)i } : new Slot { Type = SlotType.Ai, Name = "Computer " + (i + 1), Team = (byte)teams[i], Faction = (Faction)(i + 3), AiLevel = 1 }; return s;
        }
        bool Runs(GameClient c) => c.State == ClientState.Running && !c.CatchingUp;
        async Task<bool> Moves(int ticks, float sec = 20) { int t = M.W.Tick; return await Until(() => M.W.Tick >= t + ticks, sec); }
        async Task<bool> Stands(float sec = .6f) { await Until(() => false, .3f); int t = M.W.Tick; await Until(() => false, sec); return M.W.Tick == t && mates.All(c => c.World == null || c.State != ClientState.Running || c.World.Tick == t); }
        bool Same() => mates.All(c => !c.Desync) && !M.Client.Desync;
        void Quiet(float zoom = 17) { App.Clean = false; Sky.Fixed = Sky.Noon; var hall = M.W.Buildings.Find(b => b.Owner == M.Me && b.Kind == Kind.Hall); if (hall != null) { M.Rig.JumpTo(hall.X * Util.F, hall.Y * Util.F); M.Rig.Zoom(zoom); } }
        Entity Hall(int owner) => M.W.Buildings.Find(b => b.Owner == owner && b.Kind == Kind.Hall);

        /// <summary>Als Gastgeber: Warteraum mit Zuschauer, anhalten, Zeichen, Nachrichten ans Team, Abriss, verlassen und zurückkommen, speichern und gemeinsam fortsetzen.</summary>
        async Task Together(float cx)
        {
            Options.Name = "Konrad"; lazy = true; await Gui(cx, 253 + 58); await Press("Partie eröffnen"); Check(await Until(() => App.I.Client?.State == ClientState.Lobby && App.I.Client.Setup != null, 20) && App.I.Hosting, "Warteraum eröffnet"); int port = App.I.Client.Server.Port;
            App.I.Client.Configure(Party(3, 77, 0, 0, 1, 0, 1), Eyes.Later); var anna = Mate("Anna", 2, port); await Until(() => anna.Slot == 1, 5); var bo = Mate("Bo", 3, port); await Until(() => bo.Slot == 2, 5); var vera = Mate("Vera", 4, port, true); Check(await Until(() => App.I.Client.Audience.Length == 1, 5) && vera.Slot < 0 && anna.Slot == 1 && bo.Slot == 2, "zwei Gäste und eine Zuschauerin sind da");
            anna.SetReady(true); anna.Say("Ich bin so weit."); vera.Say("Ich schaue nur zu."); await Until(() => App.I.Client.Ready[1] && App.I.Client.Chat.Count > 1, 5); await Shot("400-warteraum"); await Hit("Zuschauer: 2 Minuten später", "Zuschauer: sofort"); Check(await Until(() => vera.Eyes == Eyes.Live, 3), "der Gastgeber erlaubt sofortiges Zusehen"); bo.SetReady(true); await Until(() => App.I.Client.Ready[2], 5); await Press("Spiel starten");
            Check(await Until(() => App.I.Match != null && mates.All(Runs), 30), "Partie läuft bei allen"); var signs = new List<(int By, Plea What)>(); anna.Ticked += () => { foreach (var e in anna.World.Events) if (e.Type == Ev.Signal) signs.Add((e.Player, (Plea)e.Other)); }; Quiet(); await Moves(60); var c = M.Client;

            // Anhalten: jeder darf, jeder darf weiterlaufen lassen, mit Vorwarnung
            anna.Pause(true); Check(await Until(() => c.Halted == Net.Halt.Asked, 3) && await Stands(), "Anna hält an, die Partie steht für alle"); await Shot("401-angehalten"); await Tap(Key.P); Check(await Until(() => c.GoesIn >= 0, 3), "P zählt herunter"); await Shot("402-gleich-weiter"); await Press("Doch noch warten (P)"); Check(await Until(() => c.GoesIn < 0, 3) && c.Halted == Net.Halt.Asked && c.HaltedBy == c.Slot, "und lässt sich noch aufhalten"); await Shot("403-selbst-angehalten");
            var man = M.W.Units.Find(u => u.Owner == M.Me && u.Kind == Kind.Settler); M.Rig.JumpTo(man.X * Util.F, man.Y * Util.F); await Frames(4); await Click(On(man)); Check(M.Selection.Contains(man), "während der Pause lässt sich auswählen"); int wasX = man.X, wasY = man.Y; await Click(On(man) + new Vector2(150, 70), MouseButton.Right); await Tap(Key.P); Check(await Until(() => c.Halted == Net.Halt.None, 6) && await Until(() => Math.Abs(man.X - wasX) + Math.Abs(man.Y - wasY) > 1500, 8), "was in der Pause befohlen wurde, gilt danach");
            await Tap(Key.Escape); await Frames(3); await Shot("404-menue"); int at = M.W.Tick; Check(await Until(() => M.W.Tick > at + 10, 5), "das Menü hält niemanden auf"); await Press("Partie anhalten (P)"); Check(!M.Hud.Modal && await Until(() => c.Halted == Net.Halt.Asked, 3), "anhalten geht auch dort"); await Tap(Key.Escape); await Frames(3); await Shot("405-menue-angehalten"); await Press("Partie fortsetzen (P)"); Check(await Until(() => c.Halted == Net.Halt.None, 6), "und weiterspielen ebenso");

            // Zeichen: Anna zeigt etwas, der Computer antwortet, dann zeigen wir selbst etwas
            Quiet(20); M.Log.Clear(); var home = Hall(M.Me); var foe = Hall(2); anna.Issue(new Command { Type = Cmd.Signal, X = home.X + 5000, Y = home.Y + 3000 }); Check(await Until(() => M.Flares.Count == 1, 5), "Annas Zeichen erscheint"); await Until(() => false, .7f); await Shot("406-zeichen"); await Until(() => signs.Count > 0, 3);
            anna.Issue(new Command { Type = Cmd.Signal, Target = foe.Id, X = foe.X, Y = foe.Y }); await Until(() => M.Flares.Any(f => f.What == Plea.Strike), 6); await Until(() => false, .8f); await Shot("407-angriff-am-rand"); Check(M.Log.Exists(l => l.Item1.StartsWith("Anna will hier angreifen")), "gemeldet: " + string.Join(" / ", M.Log.Select(l => l.Item1))); await Tap(Key.Space); await Frames(4); Check((M.Rig.Focus - new Vector2(foe.X, foe.Y) * Util.F).Length() < 6, "die Leertaste führt hin"); await Shot("408-angriff"); Quiet(20); M.Log.Clear();
            await Tap(Key.M); Check(M.Marking, "Taste M sucht eine Stelle"); await Hover(On(home) / Ui.Scale); await Shot("409-zeigen"); int n = signs.Count; await Click(On(home)); Check(!M.Marking && await Until(() => signs.Skip(n).Any(s => s.By == M.Me && s.What == Plea.Aid), 6), "ein Klick aufs eigene Haus bittet um Hilfe"); await Until(() => false, .6f); await Shot("410-hilfe"); await Until(() => false, 1); n = signs.Count; float map = Ui.W - Hud.MapR - 12; await Beacon_(); Check(M.Marking, "auch der Knopf an der Übersichtskarte tut es"); await Click(new Vector2(map - 40, Ui.H - Hud.MapR - 12) * Ui.Scale); Check(!M.Marking && await Until(() => signs.Count > n, 6), "und die Karte selbst nimmt das Zeichen an"); await Until(() => false, .5f); await Shot("411-karte");

            // Nachrichten: an alle oder nur an die eigene Seite; die Zuschauerin liest nur mit, was an alle geht
            anna.Say("Kommst du mit?", true); bo.Say("Das wird nichts!"); vera.Say("Wie spannend!"); await Until(() => false, .6f); await Tap(Key.Enter); await Frames(3); await Shot("412-an-alle"); await Tap(Key.Tab); await Type("Ja, gleich"); await Shot("413-ans-team"); int an = anna.Chat.Count, bn = bo.Chat.Count, vn = vera.Chat.Count; await Tap(Key.Enter); Check(await Until(() => anna.Chat.Count > an, 3) && anna.Chat[^1].text == "Ja, gleich" && anna.Chat[^1].to == 1, "Anna liest die Nachricht ans Team"); await Until(() => false, .3f); Check(bo.Chat.Count == bn && vera.Chat.Count == vn && !c.Chat.Any(q => q.text == "Wie spannend!"), "Bo und die Zuschauerin nicht, und Zurufe von der Tribüne kommen nicht herein");
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = true }); await Frames(2); await Tap(Key.Enter); Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = false }); await Frames(2); await Type("Los"); an = anna.Chat.Count; await Tap(Key.Enter); Check(await Until(() => anna.Chat.Count > an, 3) && anna.Chat[^1].to == 1, "Umschalt und Eingabe schreibt gleich ans Team");

            // Bos Verbindung reißt ab
            Quiet(); M.Log.Clear(); Gone(bo, true); Check(await Until(() => c.Halted == Net.Halt.Lost, 5) && await Stands(), "Bo ist fort, die Partie wartet"); await Shot("414-abgerissen"); await Press("Länger warten"); Check(await Until(() => c.Halted == Net.Halt.Asked && c.WaitsFor < 0, 3), "wir warten länger"); await Shot("415-laenger-warten"); bo = Mate("Bo", 3, port); Check(await Until(() => Runs(bo) && c.Missing == 0, 20) && bo.Slot == 2, "Bo ist zurück"); await Shot("416-wieder-da"); await Press("Weiterspielen (P)"); Check(await Until(() => c.Halted == Net.Halt.None, 6) && await Moves(40) && Same(), "es geht weiter, alle Welten gleich");

            // Speichern, verlassen: Anna führt weiter; über die Liste zurück auf den eigenen Platz
            M.Log.Clear(); await Tap(Key.F5); await Frames(4); Check(M.Log.Exists(l => l.Item1.StartsWith("Partie gespeichert")) && Directory.GetFiles(Records.Saves).Length == 1, "F5 speichert die Netzpartie"); await Tap(Key.Escape); await Press("Zum Hauptmenü"); Check(await Until(() => c.Successor >= 0, 3), "ein Nachfolger steht fest"); await Shot("417-verlassen"); int left = M.W.Tick; await Press("Ja, verlassen"); Check(App.I.Match == null, "zurück im Hauptmenü");
            Check(await Until(() => mates.All(q => q.State == ClientState.Running && q.Halted == Net.Halt.None && q.World.Tick > left + 60), 25) && anna.IsHost && anna.World.Players[0].IsAi, $"die anderen spielen bei Anna weiter, der Computer führt unsere Siedlung (Takt {left}, jetzt {anna.World.Tick})"); await Gui(cx, 253 + 58); bool listed = await Offers("Beitreten", 8); await Shot("418-liste"); if (listed) await Gui(cx - 430 + 748, 195 + 212); else App.I.Connect("127.0.0.1", anna.Server.Port); await Until(() => App.I.Match != null, 20); await Shot("419-einsteigen"); Check(await Until(() => App.I.Match != null && M.Arrived && !M.Client.CatchingUp, 30) && M.Me == 0 && await Until(() => !M.P.IsAi, 5), "wir sind zurück auf unserem Platz"); Check(await Moves(60) && Same(), "und alle Welten sind gleich"); Quiet(); await Shot("420-zurueck");

            // Alle gehen; später geht der Spielstand mit denselben Leuten weiter
            App.I.Leave(); foreach (var q in mates.ToArray()) Gone(q, false); await Frames(10); await Gui(cx, 253 + 58 * 2); await Frames(20); await Shot("421-spiel-laden"); await Press("Im Netz weiter"); Check(await Until(() => App.I.Match != null && M.Arrived && M.Hud.Gathering, 40), "der Spielstand ist offen und wartet auf die anderen"); c = M.Client; port = c.Server.Port; await Until(() => !c.CatchingUp, 10); await Shot("422-sammeln"); int cut = M.W.Tick;
            anna = Mate("Anna", 2, port); Check(await Until(() => Runs(anna) && c.Seats[1] == Seat.Here, 30) && anna.Slot == 1, "Anna findet auf ihren Platz zurück"); vera = Mate("Vera", 4, port, true); await Until(() => c.Audience.Length > 0, 10); anna.Say("Da bin ich wieder. Bo kommt heute nicht."); await Until(() => c.Chat.Count > 0, 3); await Tap(Key.Enter); await Type("Dann ohne ihn"); await Shot("423-sammeln-anna"); await Tap(Key.Enter); Check(await Until(() => anna.Chat.Count > 0 && anna.Chat[^1].text == "Dann ohne ihn", 3) && await Stands(), "solange lässt sich reden"); await Press("Ohne die Fehlenden fortsetzen"); Check(await Until(() => c.GoesIn >= 0, 3), "Countdown"); await Shot("424-gleich"); Check(await Until(() => c.Halted == Net.Halt.None && M.W.Tick > cut + 60, 15) && M.W.Players[2].IsAi && !M.W.Players[1].IsAi && Same(), "die Partie geht weiter, für Bo spielt der Computer"); Quiet(); await Shot("425-fortgesetzt"); App.I.Leave(); foreach (var q in mates.ToArray()) Gone(q, false);
            async Task Hit(params string[] labels) { foreach (string s in labels.Take(labels.Length - 1)) await Press(s); await Until(() => false, .3f); Check(await Offers(labels[^1]), "umgeschaltet auf „" + labels[^1] + "“"); }
            async Task Beacon_() => await Click(new Vector2(Ui.W - Hud.MapR * 2 - 28 + 17, Ui.H - Hud.BottomH - 44 + 17) * Ui.Scale);
        }

        /// <summary>Als Gast: Der Gastgeber hält an und verschwindet; einmal übernehmen wir, einmal eine andere.</summary>
        async Task Guest()
        {
            Options.Name = "Konrad"; lazy = true; foreach (bool heir in new[] { true, false })
            {
                bool raid = heir; var s = Party(4, 78, 0, 0, 0, 1, 1); if (raid) { s = new GameSetup { Seed = 5, Map = MapType.Flusstal, Waves = 20, Fury = 1, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = i == 0 ? SlotType.Human : i < 4 ? SlotType.Open : SlotType.Closed, Faction = (Faction)i }; }
                var own = new GameServer(s, "Annas Partie", true, 0); var anna = Mate("Anna", 2, own.Port, token: own.HostToken, server: own); await Until(() => anna.State == ClientState.Lobby, 5); var bo = heir ? null : Mate("Bo", 3, own.Port); if (bo != null) await Until(() => bo.Slot == 1, 5); App.I.Connect("127.0.0.1", own.Port); Check(await Until(() => App.I.Client?.State == ClientState.Lobby && App.I.Client.Setup != null, 10), "bei Anna im Warteraum"); if (heir) { bo = Mate("Bo", 3, own.Port); await Until(() => bo.Slot == 2, 5); } var cem = Mate("Cem", 5, own.Port); await Until(() => cem.Slot == 3, 5);
                bo.SetReady(true); cem.SetReady(true); await Press("Bereit melden"); await Until(() => anna.Ready.Count(r => r) >= 3, 5); anna.StartGame(); Check(await Until(() => App.I.Match != null && mates.All(Runs) && M.Arrived, 40), (raid ? "Überfälle zu viert" : "freie Partie") + " läuft"); var c = M.Client; Quiet(raid ? 24 : 17); await Moves(80); anna.Pause(true); Check(await Until(() => c.Halted == Net.Halt.Asked, 3) && await Stands(), "Anna hält an"); if (raid) await Shot("430-ueberfall-angehalten"); anna.Pause(false); await Until(() => c.Halted == Net.Halt.None, 6); await Moves(20);
                if (heir) { Gone(cem, true); await Until(() => c.Halted == Net.Halt.Lost, 5); anna.Pause(true); await Until(() => c.Halted == Net.Halt.Asked, 3); anna.Pause(false); await Until(() => c.Halted == Net.Halt.None, 6); cem = Mate("Cem", 5, own.Port); await Until(() => Runs(cem) && c.Seats[3] == Seat.Here, 15); await Moves(40); }
                int tick = M.W.Tick; string plate = heir ? "431-erbe" : "435-andere"; Check(c.Successor == (heir ? c.Slot : bo.Slot), "der Nachfolger steht fest"); if (heir) mates.Remove(bo); Gone(anna, true); if (heir) Gone(cem, true); Check(await Until(() => c.Seeking, 25), "die Verbindung zu Anna ist weg"); await Shot(plate + "-sucht");
                if (heir)
                {
                    Check(await Until(() => c.IsHost && !c.Seeking && c.Halted == Net.Halt.Heir, 30), "wir führen weiter und warten auf die anderen"); await Shot("432-wir-fuehren"); mates.Add(bo); Check(await Until(() => c.Seats[bo.Slot] == Seat.Here, 30), "Bo findet zu uns"); await Shot("433-bo-ist-da"); Check(await Until(() => c.Halted == Net.Halt.None, 40) || await Go(), "weiter ohne Anna und Cem"); async Task<bool> Go() { await Tap(Key.P); return await Until(() => c.Halted == Net.Halt.None, 6); }
                    Check(await Moves(60) && M.W.Tick > tick && Same() && M.W.Players[0].IsAi && App.I.Hosting, "die Überfälle gehen weiter, Annas Leute führt der Computer"); await Shot("434-weiter");
                }
                else { Check(await Until(() => c.Halted == Net.Halt.None && !c.Seeking && M.W.Tick > tick + 40, 45) && bo.IsHost && !c.IsHost && Same() && M.W.Players[0].IsAi, "bei Bo geht es weiter"); await Shot("436-bei-bo"); }
                App.I.Leave(); foreach (var q in mates.ToArray()) Gone(q, false); await Frames(20);
            }
        }

        /// <summary>Auf der Tribüne: zusehen, die Sicht wechseln, mitreden, einen Platz übernehmen, das Ende sehen.</summary>
        async Task Onlooker(float cx)
        {
            Options.Name = "Konrad"; lazy = true; var own = new GameServer(Party(2, 79, 0, 1, 0, 1), "Annas Partie", true, 0); var anna = Mate("Anna", 2, own.Port, token: own.HostToken, server: own); await Until(() => anna.State == ClientState.Lobby, 5); anna.Configure(anna.Setup, Eyes.Live); var bo = Mate("Bo", 3, own.Port); await Until(() => bo.Slot == 1, 5); var vera = Mate("Vera", 4, own.Port, true); await Until(() => vera.State == ClientState.Lobby, 5);
            App.I.Connect("127.0.0.1", own.Port, true); Check(await Until(() => App.I.Client?.State == ClientState.Lobby && App.I.Client.Setup != null && App.I.Client.Slot < 0, 10), "als Zuschauer im Warteraum"); await Shot("440-warteraum-zuschauer"); bo.SetReady(true); await Until(() => anna.Ready[1], 5); anna.StartGame(); Check(await Until(() => App.I.Match != null && M.Arrived, 30) && M.Live && M.Watching, "wir sehen zu"); var c = M.Client; Quiet(20); await Moves(200, 40); await Shot("441-zusehen");
            await Press(""); Check(!M.AllSeeing, "Sicht eines Spielers"); await Shot("442-sicht"); await Tap(Key.V); Check(M.AllSeeing, "V deckt wieder alles auf"); var hall = Hall(1); anna.Issue(new Command { Type = Cmd.Signal, X = hall.X, Y = hall.Y, Target = hall.Id }); Check(await Until(() => M.Flares.Count > 0, 5), "wer zusieht, sieht auch die Zeichen"); M.Rig.JumpTo(hall.X * Util.F, hall.Y * Util.F); await Until(() => false, .6f); await Shot("443-zeichen");
            int an = anna.Chat.Count, vn = vera.Chat.Count; vera.Say("Wer gewinnt?"); await Tap(Key.Enter); await Frames(3); await Type("Bo, glaube ich"); await Shot("444-reden"); await Tap(Key.Enter); Check(await Until(() => vera.Chat.Count >= vn + 2, 3) && anna.Chat.Count == an, "Zuschauer reden unter sich"); bo.Pause(true); Check(await Until(() => c.Halted == Net.Halt.Asked, 5), "Bo hält an"); await Shot("445-angehalten"); await Tap(Key.Escape); await Frames(3); await Shot("446-menue"); await Press("Weiter zusehen"); bo.Pause(false); await Until(() => c.Halted == Net.Halt.None, 6);
            Gone(bo, true); await Until(() => c.Halted == Net.Halt.Lost, 5); await Shot("447-abgerissen"); bo = Mate("Bo", 3, own.Port); Check(await Until(() => Runs(bo) && c.Halted == Net.Halt.None, 20), "Bo ist wieder da");
            // Einen Computer ablösen
            await Press("Mitspielen"); Check(await Until(() => !M.Live && M.Client.Slot >= 2 && M.Arrived && !M.Client.CatchingUp, 20) && await Until(() => !M.P.IsAi, 5) && !M.Watching, "wir haben den Platz eines Computers übernommen: " + (M.Me + 1)); Quiet(); await Moves(40); await Shot("448-mitgespielt"); Check(Same(), "alle Welten gleich"); App.I.Leave(); await Moves_(anna, 60);
            // Das Ende von der Tribüne aus
            App.I.Connect("127.0.0.1", own.Port, true); Check(await Until(() => App.I.Match != null, 20), "wieder auf der Tribüne"); await Shot("449-gleich"); Check(await Until(() => M.Arrived, 20), "angekommen"); foreach (var q in new[] { bo, anna }) if (q == bo) q.Issue(new Command { Type = Cmd.Resign }); var w = M.W; await Until(() => w.Players[1].Defeated, 10); foreach (var p in w.Players.Where(p => p.Active && p.IsAi && p.Team == 1)) foreach (var b in w.Buildings.Where(b => b.Owner == p.Id)) GD.Print("  Info: übrig " + b.Kind); await Shot("450-aufgegeben"); App.I.Leave(); foreach (var q in mates.ToArray()) Gone(q, false);
            async Task Moves_(GameClient q, int ticks) { int t = q.World.Tick; await Until(() => q.World.Tick > t + ticks, 10); }
        }
    }
}
