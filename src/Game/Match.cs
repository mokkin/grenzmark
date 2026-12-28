using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Eine laufende Partie: Auswahl, Eingaben und Befehle des lokalen Spielers.</summary>
    sealed partial class Match : Node3D
    {
        public GameClient Client; public World W; public WorldView View; public CameraRig Rig; public Hud Hud;
        public int Me; public bool Solo;
        public readonly List<Entity> Selection = new List<Entity>();
        public Kind Placing = Kind.None; public bool AttackMode, GuardMode;
        public Vector2 DragStart; public bool Dragging;
        public readonly List<(string text, float at, Color color)> Log = new List<(string, float, Color)>();
        public Player P => W.Players[Me];
        readonly List<int>[] groups = new List<int>[10];
        Vector2 alarmAt; bool hasAlarm; float lastClick = -1; int lastClickId, lastGroup = -1; float lastGroupAt;
        int idleIndex, hallIndex, chatSeen; bool wasOver, wasDefeated, desyncTold;

        /// <param name="old">Die Darstellung, die diese ablöst: nach einem Sprung in der Zeit, im Netz auch, wenn die Welt neu aufgebaut oder der eigene Platz ein anderer ist.</param>
        public void Init(GameClient c, bool solo, Camera3D cam, Match old = null)
        {
            Client = c; W = c.World; Solo = solo; bool same = old != null && old.Watching && Watching; Me = same ? old.Me : c.Slot >= 0 ? c.Slot : Array.Find(W.Players, p => p.Active && !p.Raider).Id; foreach (var p in W.Players) ModelCache.Raiding[p.Id] = p.Raider; before = Options.Best(W.Setup.Fury);
            if (!Replay) { witness = new Witness(W.Setup, W.Size, Watching ? -1 : W.TeamOf(Me)); witness.Look(W); }
            View = new WorldView(); AddChild(View); View.Init(c, Me);
            Rig = new CameraRig { Cam = cam }; Rig.Limit = W.Size; Rig.JumpTo(P.StartX, P.StartY); if (old != null && !same) { if (old.Me == Me) Rig = old.Rig; Log.AddRange(old.Log); }
            Hud = new Hud(this);
            ghostOk = Util.Lit(new Color(.6f, 1.4f, .75f)); ghostBad = Util.Lit(new Color(1.6f, .3f, .25f));
            for (int i = 0; i < 10; i++) groups[i] = new List<int>();
            chatSeen = old == null && !Replay ? 0 : c.Chat.Count; renewed = old != null; c.Ticked += OnTick; if (!Watching) return;
            if (same) Inherit(old); wasDefeated = true; wasOver = Replay; View.Regard(Me, AllSeeing, Eyes); if (Replay && old == null) Note("Wiederholung: Die Leiste oben führt durch die Partie. F1 zeigt die Tasten.", Colors.White);
        }
        /// <summary>Diese Darstellung löst eine andere derselben Partie ab.</summary>
        bool renewed;
        /// <summary>Der Verlauf ist nachgerechnet: Jetzt erst ist zu sehen, wie es steht.</summary>
        void Arrive()
        {
            Arrived = true; if (Replay) return; View.Caught(Watching ? null : witness); if (Watching) { View.Regard(Me, AllSeeing, Eyes); wasOver = W.Over; if (!renewed) Note("Du siehst zu. Ein Klick in die Tabelle unten links zeigt, wie es einem Spieler geht. F1 zeigt die Tasten.", Colors.White); return; }
            witness = null;
            // Spielstand einer schon entschiedenen Partie: gleich weiterspielen oder zusehen
            if (W.Over || P.Defeated) { wasOver = W.Over; wasDefeated = P.Defeated; View.Vision.RevealAll = true; } if (renewed) return;
            Note(W.Tick < 200 ? "Willkommen in der Grenzmark! F1 zeigt die Steuerung." : "Willkommen zurück in der Grenzmark!", Colors.White); if (W.Setup.Raid && !W.Over && !P.Defeated) Briefing();
            if (W.Setup.Maritime && !W.Over && !P.Defeated && !W.Buildings.Exists(b => b.Owner == Me && b.Kind == Kind.Harbor)) Note(W.Setup.Map == MapType.Inseln ? "Jeder lebt auf seiner eigenen Insel. Ein Hafen am Ufer baut Kähne und Schiffe." : "Im Meer gibt es reiche Fischgründe. Ein Hafen am Ufer baut die Kähne dazu.", new Color(.75f, .9f, 1));
        }
        /// <summary>Der bisherige Verlauf ist einmal nachgerechnet, die Partie also zu sehen.</summary>
        public bool Arrived { get; private set; } Witness witness;
        /// <summary>Beim Zusehen: was jede Seite schon gesehen hat.</summary>
        public Witness Eyes => Replay ? Client.Past.Eyes : witness;
        public override void _ExitTree() { if (Client != null) Client.Ticked -= OnTick; }
        public void Note(string s, Color c)
        {
            // Zweimal dasselbe hintereinander steht nur einmal da
            if (c.Luminance < .45f) c = c.Lerp(Colors.White, .45f); if (Log.Count > 0 && Log[^1].Item1 == s) Log.RemoveAt(Log.Count - 1); Log.Add((s, App.Now, c)); if (Log.Count > 5) Log.RemoveAt(0);
        }

        /// <summary>Wo gekämpft wird und wann es dort zuletzt krachte.</summary>
        readonly List<(Vector2 At, float Seen)> frays = new List<(Vector2, float)>();
        /// <summary>Ein Angriff an dieser Stelle: Ist er neu? Wo schon gekämpft wird, schlägt erst nach einer Weile Ruhe wieder jemand Alarm, auch wenn es an mehreren Seiten zugleich losgeht.</summary>
        bool Fray(Vector2 at)
        {
            const float Wide = 14, Calm = 15; int i = frays.FindIndex(f => (f.At - at).Length() < Wide); if (i >= 0 && App.Now - frays[i].Seen <= Calm) { frays[i] = (frays[i].At, App.Now); return false; }
            if (App.Now - alarmTime < 3) return false; if (i >= 0) frays.RemoveAt(i); frays.Add((at, App.Now)); if (frays.Count > 12) frays.RemoveAt(0); return true;
        }
        /// <summary>Steht die Kamera schon beim letzten Angriff, geht es reihum zu den anderen Stellen, an denen gerade gekämpft wird.</summary>
        void Onward()
        {
            if ((Rig.Focus - alarmAt).Length() > 3) return; var hot = frays.FindAll(f => App.Now - f.Seen < 20); if (hot.Count == 0) return; int at = 0; for (int i = 1; i < hot.Count; i++) if ((hot[i].At - alarmAt).Length() < (hot[at].At - alarmAt).Length()) at = i;
            alarmAt = (hot[at].At - alarmAt).Length() < 3 ? hot[(at + 1) % hot.Count].At : hot[at].At;
        }

        void OnTick()
        {
            if (witness != null && W.Tick % Witness.Glance == 0) witness.Look(W); if (Client.CatchingUp) return;
            // Räder knarren, im Stollen wird gegraben
            foreach (var u in W.Units) if (u.Moving && (u.Def.Tags & Tag.Siege) != 0 && (W.Tick + u.Id * 17) % 46 == 0 && View.Vision.Visible(u.X, u.Y)) From(u.X, u.Y, Sfx.Creak, u.Kind == Kind.SiegeTower ? .55f : .3f);
            // Halbtot geschlagen gerät der Berserker in Raserei
            foreach (var u in W.Units) if (u.Kind == Kind.Berserker) { if (!World.Raging(u)) mad.Remove(u.Id); else if (mad.Add(u.Id) && View.Vision.Visible(u.X, u.Y)) From(u.X, u.Y, Sfx.Roar, .75f); }
            // Vor der Schenke klappern Krüge, dazu leise eine Laute
            foreach (var b in W.Buildings) if (b.Def.Guests > 0 && b.Built && W.Players[b.Owner].Merry > 20 && (W.Tick + b.Id * 31) % 190 == 0 && View.Vision.Visible(b.X, b.Y)) From(b.X, b.Y, Sfx.Tavern, .5f);
            Bustle();
            foreach (var b in W.Buildings) if (b.Kind == Kind.Tunnel && (W.Tick + b.Id * 7) % 27 == 0 && View.Vision.Visible(b.X, b.Y)) From(b.X, b.Y, Sfx.Dig, b.WorkAcc < 100 * World.MineStart ? .4f : .16f);
            // Auf See: Der Rumpf ächzt, Riemen tauchen ein, in der Werft schlagen die Holzhämmer
            if (W.Nautical)
            {
                foreach (var u in W.Units)
                {
                    if (!u.IsShip || u.Inside != 0) continue; bool rowed = u.Kind == Kind.Longship || u.Kind == Kind.Dromon || u.Kind == Kind.Drekkar; if ((W.Tick + u.Id * 37) % (u.Moving ? 130 : 260) != 0 && !(rowed && u.Moving && (W.Tick + u.Id * 5) % 32 == 0) || !View.Vision.Visible(u.X, u.Y)) continue;
                    From(u.X, u.Y, rowed && (W.Tick + u.Id * 5) % 32 == 0 ? Sfx.Oars : Sfx.Timber, u.Kind == Kind.FishingBoat ? .25f : .5f);
                }
                foreach (var b in W.Buildings) if (b.Kind == Kind.Harbor && b.Built && b.Queue.Count > 0 && b.Queue[0].Kind != Kind.None && (W.Tick + b.Id * 11) % 36 == 0 && View.Vision.Visible(b.X, b.Y)) From(b.X, b.Y, Sfx.Mallet, .4f);
            }
            foreach (var e in W.Events)
            {
                float x = e.X * Util.F, z = e.Y * Util.F, vol = Loud(x, z, out float side); bool seen = View.Vision.Visible(e.X, e.Y), mine = e.Player == Me && !Watching;
                void Hear(Sfx s, float v) => Sound.I.Play(s, v, side, true);
                if (seen && vol > .1f && e.Player >= 0 && e.Kind != Kind.Settler && (e.Type == Ev.Hit || e.Type == Ev.Shot)) Music.I.Fight(.03f);
                switch (e.Type)
                {
                    case Ev.Hit: if (seen) { Hear(!Defs.Get(e.Kind).Lob ? Sfx.Clash : View.Afloat(x, z) ? Sfx.Splash : Sfx.Boulder, vol * .7f); if (Defs.Get(e.Kind).Lob) View.Impact(x, z, e.Kind == Kind.Cannon || e.Kind == Kind.ThunderCog); else View.Sparks(x, z, e.Kind); } break;
                    case Ev.Shot: if (seen) { if (e.Kind == Kind.Cannon || e.Kind == Kind.ThunderCog) { Hear(Sfx.Cannon, vol); View.Muzzle(e.X, e.Y); } else if (e.Kind == Kind.Janissary) { Hear(Sfx.Musket, vol * .8f); View.Volley(e.X, e.Y); } else Hear(e.Kind == Kind.Axeman ? Sfx.Hurl : Sfx.Bow, vol * .6f); } break;
                    case Ev.Death: if (seen) Hear(e.Kind == Kind.Sheep ? Sfx.Bleat : e.Kind == Kind.Boar ? Sfx.Grunt : Sfx.Death, vol * .7f); break;
                    case Ev.Collapse: if (seen) Hear(Sfx.Collapse, vol); break;
                    case Ev.Chop: if (seen) Hear(e.Kind == Kind.StoneRock || e.Kind == Kind.SilverRock ? Sfx.Dig : e.Kind == Kind.Harbor ? Sfx.Mallet : Sfx.Chop, vol * .35f); if (seen && Rig.Distance < 30) View.Chips(x, z, e.Kind); break;
                    case Ev.Built: if (mine) { Sound.I.Play(Sfx.Built, .7f); if (!Defs.Get(e.Kind).Line && e.Kind != Kind.Wonder) Note(Defs.Get(e.Kind).Name + " fertiggestellt.", Colors.White); } break;
                    case Ev.Trained: if (mine) Sound.I.Play(Sfx.Ready, .5f); break;
                    case Ev.Researched: if (mine) { Sound.I.Play(Sfx.Research, .9f); Note(e.Text, new Color(.7f, 1, .8f)); } break;
                    case Ev.Captured: Sound.I.Play(Sfx.Capture, .9f); Note(e.Text, Util.Ink(e.Player)); break;
                    case Ev.Info: Note(e.Text, Util.Ink(e.Player)); break;
                    case Ev.Trapped: View.Sprung(e.X, e.Y); if (seen) Hear(Sfx.Trap, vol); if (mine) Note("Eine Fallgrube hat zugeschnappt!", new Color(1, .85f, .5f)); break;
                    case Ev.Fire: if (seen && App.Now - fireAt > .9f) { fireAt = App.Now; Hear(Sfx.Ignite, vol); if (mine) Note("Das Pech brennt!", new Color(1, .7f, .3f)); } break;
                    case Ev.Pour: if (seen) { Hear(Sfx.Pour, vol); View.Poured(x, z); } break;
                    case Ev.Bridge: View.Landed(e.X, e.Y); if (seen) Hear(Sfx.Slam, vol); break;
                    case Ev.Rumble:
                        if (seen) { Hear(Sfx.Rumble, vol * .7f); View.Tremor(x, z); } if (!mine || App.Now - tremorAt < 24) break; tremorAt = App.Now; Note("Der Boden unter deiner Mauer bebt: Feinde graben einen Stollen! (Leertaste)", new Color(1, .5f, .35f)); Sound.I.Play(Sfx.Alarm, .7f); alarmAt = new Vector2(x, z); hasAlarm = true; alarmTime = App.Now; break;
                    case Ev.CaveIn: if (seen) { Hear(Sfx.CaveIn, vol); View.CavedIn(x, z); Rig.Shake(vol); } if (mine) Note("Ein Stollen ist unter deiner Mauer eingestürzt!", new Color(1, .5f, .35f)); break;
                    case Ev.Flood: if (seen) { Hear(Sfx.Flood, vol); View.Flooded(x, z); } if (mine) Note("Wasser bricht in deinen Stollen! Die Mineure retten sich hinaus.", new Color(.6f, .85f, 1)); break;
                    case Ev.Catch: if (seen) { Hear(Sfx.Net, vol * (e.Kind == Kind.FishingBoat ? .45f : .2f)); View.Caught(x, z, e.Kind == Kind.FishingBoat); } break;
                    case Ev.Embark: if (seen) Hear(Sfx.Embark, vol * .6f); break;
                    case Ev.Sink: if (seen && e.Kind != Kind.FireShip) Hear(Sfx.Sink, e.Kind == Kind.FishingBoat ? vol * .55f : vol); if (mine) Note(Defs.Get(e.Kind).Name + " gesunken.", new Color(1, .6f, .45f)); break;
                    case Ev.Flame: if (seen) { Hear(Sfx.Siphon, vol * .7f); View.Flame(e.X, e.Y, e.Player); Music.I.Fight(.03f); } break;
                    case Ev.Blast: if (seen) { Hear(Sfx.Blast, vol); View.Exploded(x, z); Rig.Shake(vol); } break;
                    case Ev.Craft: if (seen) Hear(e.Kind == Kind.Mill ? Sfx.Mill : e.Kind == Kind.Bakery ? Sfx.Oven : Sfx.Brew, vol * .4f); break;
                    case Ev.Hunger: if (mine && App.Now - hungerAt > 45) { hungerAt = App.Now; Note("Deine Leute hungern: Es fehlt Nahrung oder Brot. (L)", new Color(1, .6f, .45f)); Sound.I.Play(Sfx.Gloom, .7f); } break;
                    case Ev.Leave: if (mine) { if (App.Now - leaveAt > 20) { leaveAt = App.Now; Note("Unzufriedene Siedler verlassen dich. (L)", new Color(1, .6f, .45f)); Sound.I.Play(Sfx.Gloom, .7f); } } break;
                    case Ev.Arrive: if (mine) { Note(newcomers++ == 0 ? "Ein Siedler zieht zu: Es hat sich herumgesprochen, wie gut es sich hier lebt." : "Ein Siedler zieht zu.", new Color(.75f, 1, .7f)); Sound.I.Play(Sfx.Bell, .5f); } break;
                    case Ev.Attacked:
                        if (mine) Music.I.Fight(e.Kind == Kind.Settler ? .06f : .15f); if (Live && Fray(new Vector2(x, z))) { alarmTime = App.Now; Point(x, z); }
                        if (!mine || Mathf.Abs(x - Rig.Focus.X) < 14 && Mathf.Abs(z - Rig.Focus.Y) < 14) break;
                        if (Fray(new Vector2(x, z))) { Note((Defs.Get(e.Kind).IsBuilding ? "Deine Siedlung wird" : "Deine Leute werden") + " angegriffen! (Leertaste)", new Color(1, .5f, .35f)); Sound.I.Play(Sfx.Alarm, .7f); alarmTime = App.Now; Point(x, z); }
                        break;
                    default: Tidings(e, x, z, seen, mine, vol, side); break;
                }
            }
        }
        readonly HashSet<int> mad = new HashSet<int>(); float alarmTime = -99, fireAt = -9, tremorAt = -99, hungerAt = -99, leaveAt = -99; int newcomers;
        /// <summary>Wie laut etwas an diesem Ort klingt und von welcher Seite.</summary>
        float Loud(float x, float z, out float side)
        {
            float vol = Util.Clamp01(1.25f - (new Vector2(x, z) - Rig.Focus).Length() / 26) * Util.Clamp01(26 / Rig.Distance);
            side = 0; if (vol > 0 && Rig.Project(new Vector3(x, 0, -z), out var on)) side = on.X / GetViewport().GetVisibleRect().Size.X * 2 - 1; return vol;
        }
        void From(int x, int y, Sfx s, float v) { float vol = Loud(x * Util.F, y * Util.F, out float side); if (vol > 0) Sound.I.Play(s, vol * v, side, true); }

        float shore, shoreSide, shoreAt;
        /// <summary>Wie viel Meer liegt im Bild und auf welcher Seite? Danach richten sich Brandung und Möwen.</summary>
        void Coast(float dt)
        {
            if (!W.Setup.Maritime || (shoreAt -= dt) > 0) return; shoreAt = .4f; int wet = 0, all = 0; float sum = 0, r = Rig.Distance * .16f, yaw = Mathf.DegToRad(Rig.Yaw), s = Mathf.Sin(yaw), c = Mathf.Cos(yaw);
            for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++) { int x = Mathf.FloorToInt(Rig.Focus.X + (i * c + j * s) * r), y = Mathf.FloorToInt(Rig.Focus.Y + (j * c - i * s) * r); all++; if (W.InMap(x, y) && !View.Land.Water(x, y)) continue; wet++; sum += i / 3f; }
            shore = wet / (float)all; shoreSide = wet == 0 ? 0 : sum / wet;
        }

        float drag; int dragging; static bool dragTold;
        /// <summary>Ein Bild: Eingaben auswerten, Darstellung nachführen.</summary>
        public void Frame(float dt)
        {
            if (W == null) return;
            // Ruckelt das Bild länger, steht einmal da, wo man es umstellt
            drag = Mathf.Lerp(drag, Mathf.Min(dt, .25f), .02f); if (!dragTold && drag > .055f && Options.Detail > 0 && !Options.Probing && ++dragging > 150) { dragTold = true; Note("Ruckelt das Bild? Unter Menü → Optionen läuft „Grafik: " + (Options.Detail > 1 ? "mittel“" : "niedrig“") + " flüssiger.", Ui.Gold); }
            Selection.RemoveAll(e => e.Dead || !View.Shown(e));
            if (Client.Chat.Count > chatSeen)
                for (; chatSeen < Client.Chat.Count; chatSeen++)
                { Note(App.Spoken(Client.Chat[chatSeen], q => W.Players[q].Name, out var ink), ink); Sound.I.Play(Sfx.Chat); }
            if (Client.Desync && !desyncTold) { desyncTold = true; Note("Die Spielstände weichen voneinander ab. Diese Partie ist nicht mehr zuverlässig.", new Color(1, .35f, .3f)); }
            if (Client.CatchingUp && !Arrived) { } else if (W.Over && !wasOver) { wasOver = true; View.Vision.RevealAll = true; Hud.ShowEnd = true; if (Watching) AllSeeing = true; bool won = Watching || W.WinnerTeam == P.Team; if ((won || !wasDefeated) && !Music.I.Finale(won)) Sound.I.Play(won ? Sfx.Win : Sfx.Lose); }
            if (Arrived && P.Defeated && !wasDefeated && !W.Over) { wasDefeated = true; View.Vision.RevealAll = true; Hud.ShowEnd = true; if (!Music.I.Finale(false)) Sound.I.Play(Sfx.Lose); }

            if (Client.CatchingUp && (!Arrived || Replay)) return; if (!Arrived) Arrive(); News();
            bool typing = Hud.Typing, over = Hud.MouseOver, modal = Hud.Modal;
            Rig.Tick(dt, !typing && !modal, !over && !modal);
            if (!typing) Keys(modal);
            if (!modal) if (Marking) Pointing(over); else if (Watching) WatchMouse(over); else Mouse(over);
            Ghost(over || modal); Foreshow(); View.Planned = GuardMode && !modal && (Warding || !over) ? new Vector3(wardAt.X, wardAt.Y, Warding ? WardSize : World.GuardUsual) : null;
            ulong began = Time.GetTicksUsec(); View.Focus = Rig.Focus; View.Distance = Rig.Distance; View.Tick(dt, Client.Alpha, Selection); Coast(dt); Sound.I.Nature(dt, Rig.Distance, shore, shoreSide); App.ViewMs += (Time.GetTicksUsec() - began) / 1000.0;
        }

        // ------------------------------------------------------------ Befehle
        public void Issue(Cmd t, int target = 0, int x = 0, int y = 0, byte arg = 0, bool append = false, Predicate<Entity> who = null)
        {
            var ids = new List<int>();
            foreach (var e in Selection) if (W.Commands(Me, e) && (who == null || who(e))) ids.Add(e.Id);
            if (ids.Count == 0) return;
            Client.Issue(new Command { Type = t, Ids = ids.ToArray(), Target = target, X = x, Y = y, Arg = arg, Append = append });
        }
        public void Train(Kind k)
        {
            var c = W.CostOf(Me, k);
            if (!W.CanPay(Me, c)) { Denied("Nicht genug Rohstoffe."); return; }
            if (P.Pop + Defs.Get(k).Pop > P.PopCap) Note(P.PopCap >= Defs.MaxPop ? "Bevölkerungsgrenze erreicht." : "Es fehlt Wohnraum: Baue Hütten.", new Color(1, .8f, .4f));
            Issue(Cmd.Train, arg: (byte)k); Sound.I.Play(Sfx.Click);
        }
        public void Research(Tech t)
        {
            if (!W.CanPay(Me, Defs.Get(t).Cost)) { Denied("Nicht genug Rohstoffe."); return; }
            Issue(Cmd.Research, arg: (byte)t); Sound.I.Play(Sfx.Click);
        }
        public void Trade(int from, int to)
        {
            if (P.Stock[from] < World.TradeLot) { Denied("Dafür brauchst du " + World.TradeLot + " " + Defs.ResNames[from] + "."); return; }
            Issue(Cmd.Trade, arg: (byte)(from * 4 + to)); Sound.I.Play(Sfx.Click);
        }
        /// <summary>Schickt einem Verbündeten Rohstoffe.</summary>
        public void Aid(Player to, int res, int amount)
        {
            if (P.Stock[res] < amount) { Denied("Dafür brauchst du " + amount + " " + Defs.ResNames[res] + "."); return; }
            Client.Issue(new Command { Type = Cmd.Tribute, Target = to.Id, Arg = (byte)res, X = amount }); Sound.I.Play(Sfx.Coins, .6f); Note($"{amount} {Defs.ResNames[res]} gehen an {to.Name}, {amount * (100 - W.AidLoss(Me)) / 100} kommen an.", Golden);
        }
        /// <summary>Brot oder Bier am Handelsplatz verkaufen.</summary>
        public void Sell(Res r)
        {
            if (P.Stock[(int)r] < World.TradeLot) { Denied("Dafür brauchst du " + World.TradeLot + " " + Defs.ResNames[(int)r] + "."); return; }
            Issue(Cmd.Trade, arg: (byte)(16 + (int)r)); Sound.I.Play(Sfx.Click);
        }
        public void BeginPlace(Kind k)
        {
            if (!W.CanPay(Me, W.CostOf(Me, k))) { Denied("Nicht genug Rohstoffe."); return; }
            Drop(); Placing = k; bend = k == Kind.Weir ? Mathf.PosMod(W.Tick * 7 + idleIndex, 4) : -1; Sound.I.Play(Sfx.Click);
        }
        public void Denied(string why) { Note(why, new Color(1, .6f, .5f)); Sound.I.Play(Sfx.Denied); }

        void Keys(bool modal)
        {
            if (In.Pressed(Key.Escape)) { if (Marking) Marking = false; else if (GuardMode || Choosing || aligning) Drop(); else if (Hud.ShowAid && !modal) Hud.ShowAid = false; else if (Hud.ShowMood && !modal) Hud.ShowMood = false; else Hud.ToggleMenu(); return; }
            if (In.Pressed(Key.F1)) Hud.ShowHelp = !Hud.ShowHelp;
            if (modal) return; if (!Replay && (In.Pressed(Key.Enter) || In.Pressed(Key.KpEnter))) { Hud.OpenChat(Shift); return; } if (Watching) { WatchKeys(); return; }
            if (In.Pressed(Key.P) || In.Pressed(Key.Pause)) Hold();
            if (Solo)
            {
                if (In.Pressed(Key.KpAdd) || In.Pressed(Key.Plus)) Client.Speed = Mathf.Min(4, Client.Speed * 2);
                if (In.Pressed(Key.KpSubtract) || In.Pressed(Key.Minus)) Client.Speed = Mathf.Max(.5f, Client.Speed / 2);
            }
            if (In.Pressed(Key.F5)) App.I.SaveGame(); if (In.Pressed(Key.M)) BeginMark();
            if (In.Pressed(Key.Space) && hasAlarm) { Onward(); Rig.JumpTo(alarmAt.X, alarmAt.Y); }
            if (In.Pressed(Key.Backtab) || In.Pressed(Key.Tab) && Shift) Hud.ShowVacant(); else if (In.Pressed(Key.Tab)) SelectIdle(); if (In.Pressed(Key.L)) { Hud.ShowMood = !Hud.ShowMood; Sound.I.Play(Sfx.Click); }
            if (In.Pressed(Key.H)) if (Shift && W.Lord != null) SeekLord(); else Cycle(W.Buildings.FindAll(b => b.Owner == Me && b.Kind == Kind.Hall), ref hallIndex); if (In.Pressed(Key.O)) Toll();
            if (In.Pressed(Key.Delete)) DeleteSelected();
            for (int i = 0; i < 10; i++)
            {
                if (!In.Pressed(Key.Key0 + i)) continue;
                if (In.Ctrl) { groups[i].Clear(); foreach (var e in Selection) if (W.Commands(Me, e)) groups[i].Add(e.Id); if (groups[i].Count > 0) Note("Gruppe " + i + " gesetzt.", Colors.White); }
                else
                {
                    if (!Shift) Selection.Clear();
                    foreach (int id in groups[i]) { var e = W.Get(id); if (e != null && e.Inside != 0) e = W.Get(e.Inside); if (e != null && !Selection.Contains(e)) Selection.Add(e); }     // Insassen: ihr Turm
                    if (lastGroup == i && App.Now - lastGroupAt < .35f && Selection.Count > 0) Rig.JumpTo(Selection[0].X * Util.F, Selection[0].Y * Util.F);
                    lastGroup = i; lastGroupAt = App.Now;
                }
            }
            // Beim Platzieren gehört R dem Drehen, sonst ist es die Taste des dritten Befehlsfelds
            if (Placing != Kind.None && World.Turns(Placing) && In.Pressed(Key.R) && !In.Ctrl) Rotate(Shift); else Hud.Hotkeys();
        }
        static bool Shift => In.Shift;
        bool Idle(Entity u) => u.Owner == Me && (u.Def.Tags & Tag.Worker) != 0 && u.Order == Order.Idle && u.Inside == 0 && !u.Fled;
        public int IdleCount { get { int n = 0; foreach (var u in W.Units) if (Idle(u)) n++; return n; } }
        public void SelectIdle() => Cycle(W.Units.FindAll(Idle), ref idleIndex);
        void Cycle(List<Entity> l, ref int i)
        {
            if (l.Count == 0) return;
            var e = l[i++ % l.Count]; Selection.Clear(); Selection.Add(e); Rig.JumpTo(e.X * Util.F, e.Y * Util.F);
        }
        public void DeleteSelected()
        {
            // Zur Sicherheit immer nur eines auf einmal, außer mit Umschalt
            var own = Selection.FindAll(e => e.Owner == Me && e.Kind != Kind.Lord);
            if (own.Count == 0) { if (Selection.Exists(e => e.Kind == Kind.Lord && W.Commands(Me, e))) Denied("Den Burgherrn schickt niemand fort."); return; }
            if (Shift) Issue(Cmd.Delete, who: own.Contains); else { int id = own[0].Id; Issue(Cmd.Delete, who: e => e.Id == id); }
        }

        // ------------------------------------------------------------ Maus
        /// <summary>Was liegt unter dem Zeiger? Einheiten nach Bildschirmabstand, Gebäude über die Sichtlinie.</summary>
        Entity Pick(Vector2 m)
        {
            if (Hud.SignAt(m) is Entity place) return place;
            Entity best = null; float bd = 1e9f, reach = Mathf.Max(18, App.Size.Y * .9f / Rig.Distance);
            foreach (var u in W.Units)
            {
                if (!View.Shown(u) || !Rig.Project(View.PosOf(u, Client.Alpha) + Vector3.Up * .45f, out var s)) continue;
                float d = (s - m).Length(); if (u.Kind == Kind.SiegeTower && Rig.Project(View.PosOf(u, Client.Alpha) + Vector3.Up * 2.3f, out var top)) { var axis = top - s; d = (s + axis * Util.Clamp01((m - s).Dot(axis) / axis.LengthSquared()) - m).Length() * .7f; }     // der Turm auf ganzer Höhe
                else if (u.IsShip)
                {
                    float c = u.Course * Mathf.Tau / 1024; var half = new Vector3(Mathf.Cos(c), 0, -Mathf.Sin(c)) * (u.Def.Length * Util.F * .42f); var mid = View.PosOf(u, Client.Alpha) + Vector3.Up * .3f;
                    if (Rig.Project(mid + half, out var bow) && Rig.Project(mid - half, out var stern)) { var keel = stern - bow; d = (bow + keel * Util.Clamp01((m - bow).Dot(keel) / Mathf.Max(1, keel.LengthSquared())) - m).Length() * .8f; }
                }
                if (d < reach && d < bd) { bd = d; best = u; }
            }
            foreach (var a in W.Animals)
            {
                if (!View.Shown(a) || !Rig.Project(View.PosOf(a, Client.Alpha) + Vector3.Up * .3f, out var s)) continue;
                float d = (s - m).Length();
                if (d < reach * .9f && d < bd) { bd = d; best = a; }
            }
            if (best != null) return best;
            foreach (var r in W.Relics)
            {
                if (!View.Shown(r) || !Rig.Project(View.PosOf(r, 1) + Vector3.Up * .5f, out var s)) continue; float d = (s - m).Length(); if (d < reach * 1.1f && d < bd) { bd = d; best = r; }
            }
            if (best != null) return best;
            for (float h = W.Buildings.Exists(b => b.Kind == Kind.Wonder) ? 6 : 3.2f; h >= 0; h -= .2f)
            {
                if (!Rig.Ground(m, out var p, h)) continue;
                int x = Mathf.FloorToInt(p.X), z = Mathf.FloorToInt(p.Y);
                if (!W.InMap(x, z)) continue;
                var e = W.Get(W.Occ[z * W.Size + x]);
                if (e != null && ModelCache.Height(e, W) * .85f >= h && View.Vision.Explored(x, z) && View.Shown(e) && Slender(e, p, h)) return e;
            }
            return null;
        }

        /// <summary>Ein Wunder läuft nach oben schmal zu: Wer neben den Türmen in den Himmel klickt, meint etwas anderes.</summary>
        bool Slender(Entity e, Vector2 p, float h)
        {
            if (e.Kind != Kind.Wonder) return true; float near = Mathf.Max(Mathf.Abs(p.X - e.X * Util.F), Mathf.Abs(p.Y - e.Y * Util.F)); return near < e.Size * .5f * (1.12f - h / ModelCache.Height(e, W));
        }

        /// <summary>Kartenpunkt unter dem Zeiger; auf Mauern und Bastionen der Punkt auf dem Wehrgang.</summary>
        bool Aim(Vector2 m, Entity t, out Vector2 g)
        {
            if (t == null || !t.IsBuilding || !t.Def.Deck) return Rig.Ground(m, out g);
            if (!Rig.Ground(m, out g, Models.DeckOf(t.Kind))) return false; g = new Vector2(Mathf.Clamp(g.X, t.TX + .1f, t.TX + t.Size - .1f), Mathf.Clamp(g.Y, t.TY + .1f, t.TY + t.Size - .1f)); return true;
        }
        void Mouse(bool over)
        {
            if (Rig.Spinning) return; var m = In.Mouse; bool left = In.Down(MouseButton.Left), up = In.Up(MouseButton.Left);
            if (GuardMode) { Survey(m, left && !over, up, over); return; } if (chained && !Shift) AttackMode = PatrolMode = chained = false; if (Aligned(m)) return;
            if (left && !over)
            {
                if (Placing != Kind.None) StartPlace(m);
                else if (AttackMode || PatrolMode)
                {
                    var t = Pick(m); if (!Aim(m, t, out var g)) return; if (AttackMode && Aligns(t)) { Align(g, m, t, true, MouseButton.Left); Aligned(m); } else Strike(g, t); return;
                }
                else { Dragging = true; DragStart = m; }
            }
            if (wallDrag && up) { FinishWall(m); return; }
            if (holding) { if (up) { holding = false; Settle(held); return; } Pull(m); }
            if (Dragging && up) { Dragging = false; if ((m - DragStart).Length() > 8) BoxSelect(DragStart, m); else ClickSelect(m); }
            if (In.Down(MouseButton.Right) && !over)
            {
                if (Choosing) { Drop(); return; }
                var hit = Pick(m); if (!Aim(m, hit, out var g)) return; if (Aligns(hit)) { Align(g, m, hit, false, MouseButton.Right); Aligned(m); } else Context(g, hit);
            }
        }
        static int Fix(float v) => Mathf.RoundToInt(v * Defs.One);

        /// <summary>Rechtsklick auf Ort oder Ziel; auch von der Übersichtskarte aufgerufen.</summary>
        public void Context(Vector2 g, Entity t)
        {
            if (Watching || Selection.Count == 0 || !W.Commands(Me, Selection[0])) return;
            if (Selection.TrueForAll(e => e.IsBuilding)) { Muster(g, t); return; }
            // Wer hier zupacken kann: Fische und Reusen sind Sache der Kähne, Uferfische holen auch Siedler, am Hafen haben alle zu tun
            Predicate<Entity> hand = e => t.Kind == Kind.Shoal || t.Kind == Kind.Weir ? e.Kind == Kind.FishingBoat : e.Kind == Kind.Settler || e.Kind == Kind.FishingBoat && t.Kind == Kind.ShoreFish || e.IsShip && t.Kind == Kind.Harbor, rest = e => e.IsUnit && !hand(e);
            // In den eigenen Turm oder Stollen, an Bord des eigenen Schiffs, in Türme, Festen und Hallen der Verbündeten
            if (t != null && (t.Owner == Me || W.Shares(t, Me)) && t.Def.Crew > 0 && Selection.Exists(e => W.Boards(e, t)))
            {
                // An einem beschädigten Turm bessern Siedler erst aus; wer etwas trägt, liefert es an der Halle nur ab
                bool posts = World.Manned(t.Kind); bool Mends(Entity e) => posts && e.Kind == Kind.Settler && (t.Hp < t.MaxHp || t.Kind == Kind.Hall && t.Owner == Me && e.CarryAmount > 0); if (posts) Crowded(t, Selection.FindAll(e => W.Boards(e, t) && !Mends(e)).Count);
                else if (World.Room(t) <= 0) Note(t.Kind == Kind.Tunnel ? "Im Stollen ist kein Platz mehr." : t.IsShip ? "An Bord ist kein Platz mehr." : "Der Turm ist voll besetzt.", Hint); Bid(Cmd.Board, t.Id, who: e => W.Boards(e, t) && !Mends(e)); Bid(Cmd.Assist, t.Id, who: Mends); Bid(Cmd.Move, 0, Fix(g.X), Fix(g.Y), who: e => e.IsUnit && e != t && !W.Boards(e, t));
                View.Ping(g, false); Sound.I.Play(Sfx.Order, .45f); return;
            }
            bool hostile = t != null && W.Hostile(Me, t.Owner) && t.Kind != Kind.Marker && t.Kind != Kind.Trap && t.Kind != Kind.Pitch;
            // Brandpfeile auf ein Pechfeld: Schützen am Feuerkorb schießen, alle anderen gehen hin
            if (t != null && t.Kind == Kind.Pitch && t.Built && t.Burn == 0 && Selection.Exists(e => e.IsUnit && W.Lit(e))) { Bid(Cmd.Attack, t.Id, who: e => W.Lit(e)); hostile = true; }
            else if (hostile)
            {
                // Beladene Schiffe setzen ihre Leute an Land, die dort gleich angreifen
                bool Lands(Entity e) => e.IsShip && e.Crew != null && e.Crew.Count > 0 && !t.IsShip; Bid(Cmd.Unload, 0, Fix(g.X), Fix(g.Y), 2, who: Lands); Bid(Cmd.Attack, t.Id, who: e => !Lands(e)); Advise(t);
            }
            else
            {
                bool work = true;
                if (Pious(t, ref rest)) { }
                else if (t != null && t.Yields != Res.None && t.Owner < 0) { if (t.Kind == Kind.Shoal && !Selection.Exists(hand)) Note("So weit draußen fischt nur ein Fischerkahn.", Hint); Bid(Cmd.Gather, t.Id, who: hand); }
                else if (t != null && t.IsBuilding && t.Built && (t.Def.Tilled || t.Def.Crafts) && t.Owner == Me && t.Hp >= t.MaxHp) { if ((t.Def.Crafts || t.Kind == Kind.Weir) && Taken(t)) Note("Hier arbeitet schon jemand.", Hint); Bid(Cmd.Gather, t.Id, who: hand); }
                else if (t != null && t.IsBuilding && t.Owner >= 0 && !W.Hostile(Me, t.Owner) && (!t.Built || t.Hp < t.MaxHp || !t.Def.Deck && !t.Def.Work && t.Kind != Kind.Drawbridge && t.Kind != Kind.Stair)) Bid(Cmd.Assist, t.Id, who: hand);
                else if (t != null && t.IsUnit && W.TeamOf(t.Owner) == P.Team && Selection.Exists(e => e.Kind == Kind.Healer)) { Bid(Cmd.Assist, t.Id, who: e => e.Kind == Kind.Healer); rest = e => e.IsUnit && e.Kind != Kind.Healer; }
                else work = false;
                if (work) Bid(Cmd.Move, 0, Fix(g.X), Fix(g.Y), who: rest); else { Bid(Cmd.Move, 0, Fix(g.X), Fix(g.Y), who: e => e.IsUnit); Stranded(W.IsleAt(Mathf.FloorToInt(g.X), Mathf.FloorToInt(g.Y))); }
            }
            View.Ping(g, hostile); Sound.I.Play(Sfx.Order, .45f);
        }

        /// <summary>Setzt den Sammelpunkt aller ausgewählten Gebäude, die jemanden ausbilden. Auf eines davon selbst geklickt, wird er aufgehoben.</summary>
        void Muster(Vector2 g, Entity t)
        {
            var from = Selection.FindAll(e => e.Owner == Me && W.TrainsOf(e.Kind).Length > 0); if (from.Count == 0) return; bool Makes(Entity e) => from.Contains(e);
            if (from.Contains(t)) { if (from.Exists(e => e.HasRally)) Note(from.Count == 1 ? "Sammelpunkt aufgehoben: Neue warten vor der Tür." : "Sammelpunkte aufgehoben: Neue warten vor der Tür.", Hint); Issue(Cmd.Rally, t.Id, t.X, t.Y, who: Makes); Sound.I.Play(Sfx.Click); return; }
            // Durch Wände geht niemand: Bei einem Haus trifft man sich vor dessen Tür
            if (t != null && !W.Hostile(Me, t.Owner) && WorldView.Solid(t)) g = View.Threshold(t, from[0].Kind == Kind.Harbor);
            Issue(Cmd.Rally, t != null ? t.Id : 0, Fix(g.X), Fix(g.Y), who: Makes); View.Ping(g, false); Sound.I.Play(Sfx.Order, .45f);
        }

        /// <summary>Ist die Werkstatt besetzt und auch keine zweite gleicher Art in der Nähe frei?</summary>
        bool Taken(Entity t) => W.WorkerOf(t) is Entity u && !Selection.Contains(u) && Selection.Exists(e => e.Kind == u.Kind) && !W.Buildings.Exists(b => b != t && b.Kind == t.Kind && b.Owner == Me && b.Built && W.WorkerOf(b) == null && FMath.Dist(b.X, b.Y, t.X, t.Y) < World.Nearby);
        static readonly Color Hint = new Color(1, .8f, .4f);
        /// <summary>Weist darauf hin, dass zu diesem Land nur ein Schiff führt. false: Jemand kommt zu Fuß hin.</summary>
        bool Stranded(int isle)
        {
            if (!W.Nautical || isle == 0) return false; var men = Selection.FindAll(e => e.IsUnit && !e.IsShip); if (men.Count == 0 || men.Exists(e => W.IsleOf(e) == isle)) return false;
            Note("Dorthin führt kein Landweg. Ein Lastkahn bringt deine Leute hinüber.", Hint); return true;
        }
        /// <summary>Sagt, warum ein Ziel nicht zu erreichen ist, ein Turm hier nicht anlegen oder ein Stollen hier nicht beginnen kann.</summary>
        void Advise(Entity t)
        {
            // Über die Uferlinie hinweg treffen nur Schützen, Geschütze und Feuer
            if (Preach(t)) return; bool afloat = Selection.Exists(e => e.IsShip);
            if ((afloat || t.IsShip) && !Selection.Exists(e => World.Hits(e, t) || e.IsShip && e.Crew != null && e.Crew.Count > 0 && !t.IsShip))
            { Note(!afloat ? "Schiffe treffen nur Schützen, Geschütze und andere Schiffe." : Selection.Exists(e => e.Kind == Kind.FireShip) ? "Der Brander kann nur Schiffe und Bauten am Ufer anstecken." : "Dieses Schiff trägt keine Waffen.", Hint); return; }
            if (!t.IsShip && !Selection.Exists(e => e.IsUnit && !e.IsShip && (e.Def.Pierce || e.Def.Lob)) && Stranded(W.IsleOf(t)) || !t.Built) return; var tower = Selection.Find(e => e.Kind == Kind.SiegeTower); var miner = Selection.Find(e => e.Kind == Kind.Sapper);
            if (tower != null && t.Def.Deck && !W.DockSpot(tower, t, out _, out _, out _)) Note("Hier kommt der Turm nicht an die Mauer. Gräben davor müssen erst zugeschüttet werden.", Hint);
            if (miner != null && World.Undermines(t.Kind) && !W.MineSpot(miner, t, out _, out _)) Note("Hier lässt sich kein Stollen graben: Wasser davor oder kein freier Platz. Die Mineure greifen zur Hacke.", Hint);
        }
        /// <summary>Sagt, wenn nicht alle hineinpassen. Wer übrig bleibt, geht in weitere eigene Türme daneben.</summary>
        void Crowded(Entity t, int men)
        {
            int room = 0; foreach (var b in W.Buildings) if (World.Manned(b.Kind) && b.Owner == t.Owner && b.Built && b.Crew != null && (b == t || FMath.Dist(b.X, b.Y, t.X, t.Y) < 14 * Defs.One)) room += World.Room(b);
            if (men > room) Note(room <= 0 ? t.Kind == Kind.Tower ? "Der Wachturm ist voll besetzt." : t.Kind == Kind.Hall ? "Die Markthalle ist voll." : "Die Feste ist voll besetzt." : $"Platz ist nur für {room}, die Übrigen bleiben draußen.", Hint);
        }
        /// <summary>Ruft Schützen ohne Auftrag aus der Nähe in die ausgewählten Wachtürme und Festen. Wer auf der Mauer oder in einem Gebiet Wache steht, bleibt dort.</summary>
        public void ManPosts()
        {
            var called = new HashSet<int>(); foreach (var t in Selection.FindAll(e => e.Owner == Me && World.Manned(e.Kind) && e.Crew != null))
            {
                int room = World.Room(t); foreach (var u in W.Units) if (u.Order == Order.Board && u.Target == t.Id) room--;
                var men = W.Units.FindAll(u => u.Def.Pierce && W.Boards(u, t) && !u.Up && u.Watch == Watch.None && u.Order != Order.Board && (u.Order != Order.Attack || u.Auto) && !called.Contains(u.Id) && FMath.Dist(u.X, u.Y, t.X, t.Y) < 16 * Defs.One); men.Sort((a, b) => FMath.Dist(a.X, a.Y, t.X, t.Y).CompareTo(FMath.Dist(b.X, b.Y, t.X, t.Y)));
                if (men.Count > room) men.RemoveRange(Mathf.Max(0, room), men.Count - Mathf.Max(0, room)); if (men.Count == 0) continue; foreach (var u in men) called.Add(u.Id); Client.Issue(new Command { Type = Cmd.Board, Ids = men.ConvertAll(u => u.Id).ToArray(), Target = t.Id });
            }
            if (called.Count == 0) Denied("Keine freien Schützen in der Nähe oder kein Platz mehr."); else Sound.I.Play(Sfx.Order, .5f);
        }

        // ------------------------------------------------------------ Gebiet bewachen
        public bool Warding; public int WardSize = World.GuardUsual; Vector2 wardAt, wardFrom;
        public void BeginGuard() { Drop(); GuardMode = true; WardSize = World.GuardUsual; Sound.I.Play(Sfx.Click); }
        /// <summary>Gebiet aussuchen: Ein Klick setzt die Mitte, mit gedrückter Taste folgt der Umkreis dem Zeiger.</summary>
        void Survey(Vector2 m, bool left, bool up, bool over)
        {
            if (In.Down(MouseButton.Right) || !Selection.Exists(e => W.Commands(Me, e) && World.Watches(e))) { GuardMode = Warding = false; return; }
            if (!Warding) { if (over || !Aim(m, Pick(m), out var g)) return; wardAt = g; if (!left) return; Warding = true; wardFrom = m; }
            WardSize = (m - wardFrom).Length() > 10 && Rig.Ground(m, out var q) ? Mathf.Clamp(Mathf.RoundToInt((q - wardAt).Length()), World.GuardMin, World.GuardMax) : World.GuardUsual; if (up) Assign(wardAt, WardSize);
        }
        public void Assign(Vector2 at, int size)
        {
            GuardMode = Warding = false; Bid(Cmd.Guard, 0, Fix(at.X), Fix(at.Y), (byte)size, who: World.Watches); View.Ping(at, false); Sound.I.Play(Sfx.Order, .5f);
        }
        /// <summary>Ruft Fußvolk aus der Nähe in die ausgewählten Türme: drei Schützen für die Plattform, sonst Nahkämpfer.</summary>
        public void ManTowers()
        {
            var called = new HashSet<int>(); foreach (var t in Selection.FindAll(e => e.Owner == Me && e.Kind == Kind.SiegeTower))
            {
                int room = World.Room(t), bows = World.Platform; foreach (var c in t.Crew) if (c.Def.Pierce) bows--; foreach (var u in W.Units) if (u.Order == Order.Board && u.Target == t.Id) { room--; if (u.Def.Pierce) bows--; }
                var men = W.Units.FindAll(u => W.Boards(u, t) && u.Order != Order.Board && u.Order != Order.Mine && u.Kind != Kind.Sapper && u.Kind != Kind.Healer && !called.Contains(u.Id) && FMath.Dist(u.X, u.Y, t.X, t.Y) < 16 * Defs.One); men.Sort((a, b) => FMath.Dist(a.X, a.Y, t.X, t.Y).CompareTo(FMath.Dist(b.X, b.Y, t.X, t.Y)));
                var ids = new List<int>(); foreach (var u in men) { if (ids.Count >= room) break; if (u.Def.Pierce && bows-- <= 0) continue; ids.Add(u.Id); called.Add(u.Id); }
                if (ids.Count > 0) Client.Issue(new Command { Type = Cmd.Board, Ids = ids.ToArray(), Target = t.Id });
            }
            if (called.Count == 0) Denied("Kein freies Fußvolk in der Nähe oder kein Platz im Turm."); else Sound.I.Play(Sfx.Order, .5f);
        }
        /// <summary>Ruft Krieger ohne Auftrag aus der Nähe an Bord der ausgewählten Schiffe. Der Kahn kommt ihnen ans Ufer entgegen.</summary>
        public void Embark()
        {
            var called = new HashSet<int>(); foreach (var t in Selection.FindAll(e => e.Owner == Me && e.IsShip && e.Crew != null))
            {
                int room = World.Room(t); foreach (var u in W.Units) if (u.Order == Order.Board && u.Target == t.Id) room--;
                var men = W.Units.FindAll(u => W.Boards(u, t) && u.IsMilitary && u.Order == Order.Idle && !u.Up && !called.Contains(u.Id) && FMath.Dist(u.X, u.Y, t.X, t.Y) < 18 * Defs.One); men.Sort((a, b) => FMath.Dist(a.X, a.Y, t.X, t.Y).CompareTo(FMath.Dist(b.X, b.Y, t.X, t.Y)));
                if (room <= 0 || men.Count == 0) continue; if (men.Count > room) men.RemoveRange(room, men.Count - room); foreach (var u in men) called.Add(u.Id); Client.Issue(new Command { Type = Cmd.Board, Ids = men.ConvertAll(u => u.Id).ToArray(), Target = t.Id });
            }
            if (called.Count == 0) Denied("Keine freien Krieger in der Nähe oder kein Platz an Bord."); else Sound.I.Play(Sfx.Order, .5f);
        }

        void ClickSelect(Vector2 m)
        {
            var e = Pick(m);
            bool twice = e != null && e.Id == lastClickId && App.Now - lastClick < .35f;
            lastClick = App.Now; lastClickId = e == null ? 0 : e.Id;
            if (twice && e.Owner == Me)
            {
                Selection.Clear();
                foreach (var o in e.IsUnit ? W.Units : W.Buildings)
                {
                    if (o.Owner != Me || o.Kind != e.Kind) continue;
                    if (Rig.Project(View.PosOf(o, 1), out var s) && s.X > 0 && s.Y > 0 && s.X < App.Size.X && s.Y < App.Size.Y) Selection.Add(o);
                }
                return;
            }
            if (Shift && e != null && W.Commands(Me, e) && Selection.TrueForAll(o => W.Commands(Me, o) && o.IsUnit == e.IsUnit)) { if (!Selection.Remove(e)) Selection.Add(e); return; }
            Selection.Clear();
            if (e != null) { Selection.Add(e); Sound.I.Play(Sfx.Click, .5f); if (e.Hp > 0 && e.IsAnimal && e.Kind != Kind.Deer) Sound.I.Play(e.Kind == Kind.Sheep ? Sfx.Bleat : Sfx.Grunt, .5f); }
        }
        void BoxSelect(Vector2 a, Vector2 b)
        {
            var r = Rect.MinMax(a, b);
            if (!Shift) Selection.Clear(); else Selection.RemoveAll(e => !W.Commands(Me, e) || !e.IsUnit);
            foreach (var u in W.Units)
            {
                if (!W.Commands(Me, u) || Selection.Contains(u)) continue;
                if (Rig.Project(View.PosOf(u, Client.Alpha) + Vector3.Up * .4f, out var s) && r.Contains(s)) Selection.Add(u);
            }
            // Der Burgherr zieht nicht aus Versehen mit in die Schlacht: Ihn fasst der Rahmen nur, wenn er allein darin steht
            if (Selection.Count > 1) Selection.RemoveAll(u => u.Kind == Kind.Lord);
        }
    }
}
