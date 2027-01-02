using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Türme, Festen und Belagerungsgerät: besetzen, auf den Wehrgang schicken, ausbessern. Dazu sagt der Mauszeiger, was ein Rechtsklick hier bewirkt.</summary>
    sealed partial class Match
    {
        // ------------------------------------------------------------ Was unter dem Zeiger liegt
        /// <summary>Ziel eines Befehls. Eigene Leute, für die die Auswahl nichts tun kann, stehen nicht im Weg: Sonst träfe man den Turm hinter ihnen nicht.</summary>
        Entity Target(Vector2 m) => Pick(m, Serves);
        bool Serves(Entity u)
        {
            if (W.Hostile(Me, u.Owner)) return true;
            foreach (var e in Selection) if (e != u && e.IsUnit && (e.Kind == Kind.Healer && u.Hp < u.MaxHp || e.Kind == Kind.Settler && World.Mendable(u) || u.Def.Crew > 0 && W.Boards(e, u))) return true; return false;
        }
        /// <summary>Geht dieser Siedler hier mit dem Hammer ans Werk, statt Schutz zu suchen? An der Halle liefert er ab, was er trägt.</summary>
        bool Hammers(Entity e, Entity t) => e.Kind == Kind.Settler && (W.Mends(e, t) || t.IsBuilding && t.Owner >= 0 && !W.Hostile(Me, t.Owner) && (!t.Built || t.Hp < t.MaxHp || t.Kind == Kind.Hall && t.Owner == Me && e.CarryAmount > 0));
        bool Enters(Entity e, Entity t) => !Hammers(e, t) && (W.Boards(e, t) || W.Awaits(e, t));
        /// <summary>Freie Plätze, ohne die der Leute, die schon dorthin unterwegs sind.</summary>
        int Vacant(Entity b) { int n = World.Room(b); foreach (var u in W.Units) if (u.Order == Order.Board && u.Target == b.Id && !Selection.Contains(u)) n--; return n; }

        /// <summary>Kurzer Hinweis neben dem Zeiger: Das geschähe bei einem Rechtsklick. null = nichts Besonderes.</summary>
        public string Prompt { get; private set; } public bool Refused { get; private set; } float promptAt;
        void Foretell(bool quiet)
        {
            if (quiet || Choosing || Dragging || GuardMode || aligning || Rig.Spinning || Selection.Count == 0 || !W.Commands(Me, Selection[0])) { Prompt = null; promptAt = 0; return; }
            if (App.Now < promptAt) return; promptAt = App.Now + .09f; Refused = false; Prompt = Tells(Target(In.Mouse));
        }
        string Tells(Entity t)
        {
            if (t == null || t.Owner < 0 || W.Hostile(Me, t.Owner)) return null;
            if (Selection.TrueForAll(e => e.IsBuilding)) return Gangway(t) && Selection.Exists(Ready) ? "Besatzung hierher" : null;
            if (t.Def.Crew > 0 && (t.Owner == Me || W.Shares(t, Me)) && Selection.Exists(e => Enters(e, t)))
            {
                if (!t.Built) return t.Kind == Kind.Tower ? "Besetzen, sobald er fertig ist" : "Besetzen, sobald sie fertig ist"; Refused = World.Room(t) <= 0; string at = $"  {t.Crew.Count}/{t.Def.Crew}";
                return (Refused ? "Voll besetzt" : t.IsShip ? "An Bord" : t.Kind == Kind.SiegeTower ? "Einsteigen" : t.Kind == Kind.Tunnel ? "In den Stollen" : t.Kind == Kind.Hall ? "In Deckung" : "Besetzen") + at;
            }
            if (t.IsUnit && Selection.Exists(e => W.Mends(e, t))) { int lack = W.Lacking(t, Me); Refused = lack >= 0; return Refused ? "Ausbessern: Es fehlt " + Defs.ResNames[lack] : "Ausbessern" + Price(W.Mending(t)); }
            if (t.IsBuilding && Selection.Exists(e => e.Kind == Kind.Settler)) return !t.Built ? "Mitbauen" : t.Hp < t.MaxHp ? "Ausbessern" : null;
            if (t.Def.Deck && t.Built && t.Kind != Kind.Gate && Selection.Exists(e => e.IsUnit && !e.Up && W.ClimbOf(e) != Climb.None))
            {
                if (Selection.Exists(e => (W.ClimbOf(e) & Climb.Ladders) != 0) || W.Ascends(t.TX, t.TY, P.Team)) return "Auf den Wehrgang"; Refused = true; return "Kein Aufgang: Treppe oder Turm fehlt";
            }
            return null;
        }
        static string Price(Cost c) { string s = ""; for (int i = 0; i < 4; i++) if (c[i] > 0) s += (s == "" ? ": " : ", ") + c[i] + " " + Defs.ResNames[i]; return s; }

        // ------------------------------------------------------------ Besetzen
        /// <summary>Sagt, wenn nicht alle hineinpassen. Wer übrig bleibt, geht in weitere eigene Türme daneben.</summary>
        void Crowded(Entity t, int men)
        {
            if (men > 0 && !t.Built) { Note(t.Kind == Kind.Tower ? "Die Truppe wartet davor, bis der Turm steht." : t.Kind == Kind.Hall ? "Die Truppe wartet davor, bis die Halle steht." : "Die Truppe wartet davor, bis die Feste steht.", Hint); return; }
            int room = 0; foreach (var b in W.Buildings) if (World.Manned(b.Kind) && b.Owner == t.Owner && b.Built && b.Crew != null && (b == t || FMath.Dist(b.X, b.Y, t.X, t.Y) < 14 * Defs.One)) room += World.Room(b);
            if (men > room) Note(room <= 0 ? t.Kind == Kind.Tower ? "Der Wachturm ist voll besetzt." : t.Kind == Kind.Hall ? "Die Markthalle ist voll." : "Die Feste ist voll besetzt." : $"Platz ist nur für {room}, die Übrigen bleiben draußen.", Hint);
        }
        /// <summary>Ruft Schützen ohne Auftrag aus der Nähe in die ausgewählten Wachtürme und Festen. Wer auf der Mauer steht, kommt nur, wenn unten niemand frei ist; wer ein Gebiet bewacht, bleibt dort.</summary>
        public void ManPosts()
        {
            var called = new HashSet<int>(); foreach (var t in Selection.FindAll(e => e.Owner == Me && World.Manned(e.Kind) && e.Crew != null))
            {
                int room = World.Room(t); int Far(Entity u) => FMath.Dist(u.X, u.Y, t.X, t.Y) + (u.Up ? 100 * Defs.One : 0); foreach (var u in W.Units) if (u.Order == Order.Board && u.Target == t.Id) room--;
                var men = W.Units.FindAll(u => u.Def.Pierce && W.Boards(u, t) && (!u.Up || W.Rules > 8) && u.Watch == Watch.None && u.Order != Order.Board && (u.Order != Order.Attack || u.Auto) && !called.Contains(u.Id) && FMath.Dist(u.X, u.Y, t.X, t.Y) < 16 * Defs.One); men.Sort((a, b) => Far(a).CompareTo(Far(b)));
                if (men.Count > room) men.RemoveRange(Mathf.Max(0, room), men.Count - Mathf.Max(0, room)); if (men.Count == 0) continue; foreach (var u in men) called.Add(u.Id); Client.Issue(new Command { Type = Cmd.Board, Ids = men.ConvertAll(u => u.Id).ToArray(), Target = t.Id });
            }
            if (called.Count == 0) Denied("Keine freien Schützen in der Nähe oder kein Platz mehr."); else Sound.I.Play(Sfx.Order, .5f);
        }
        /// <summary>Hat der Spieler etwas, das diese Auswahl besetzen könnte?</summary>
        public bool HasPosts => W.Buildings.Exists(b => World.Keeps(b.Kind) && b.Owner == Me && Selection.Exists(e => Enters(e, b)));
        /// <summary>Schickt die ausgewählte Truppe in die nächsten eigenen Türme und Festen, in denen noch Platz ist; an Baustellen wartet sie nur, wenn sonst nichts frei ist.</summary>
        public void TakePosts()
        {
            var men = Selection.FindAll(e => e.IsUnit && W.Commands(Me, e) && e.Inside == 0); if (men.Count == 0) return; long x = 0, y = 0; foreach (var e in men) { x += e.X; y += e.Y; } int cx = (int)(x / men.Count), cy = (int)(y / men.Count), all = men.Count, sent = 0;
            var posts = W.Buildings.FindAll(b => World.Keeps(b.Kind) && b.Owner == Me && b.Crew != null); int Far(Entity b) => W.DistTo(cx, cy, b) + (b.Built ? 0 : 400 * Defs.One); posts.Sort((a, b) => Far(a).CompareTo(Far(b)));
            foreach (var b in posts)
            {
                int room = Vacant(b); var fit = men.FindAll(e => Enters(e, b)); if (room <= 0 || fit.Count == 0 || !b.Built && sent > 0) continue; fit.Sort((p, q) => W.DistTo(p.X, p.Y, b).CompareTo(W.DistTo(q.X, q.Y, b))); if (fit.Count > room) fit.RemoveRange(room, fit.Count - room);
                Bid(Cmd.Board, b.Id, who: fit.Contains); men.RemoveAll(fit.Contains); sent += fit.Count; if (men.Count == 0) break;
            }
            if (sent == 0) { Denied("In deinen Türmen und Festen ist kein Platz mehr."); return; } if (sent < all) Note($"{(sent == 1 ? "Einer findet" : sent + " finden")} Platz, die Übrigen bleiben hier.", Hint); Sound.I.Play(Sfx.Order, .5f);
        }

        // ------------------------------------------------------------ Auf den Wehrgang
        /// <summary>Kann die Besatzung dieses Bauwerks oben hinaus?</summary>
        public bool Ready(Entity b) => b.Owner == Me && b.Crew != null && b.Crew.Count > 0 && W.Sallies(b) && b.Crew.Exists(c => W.ClimbOf(c) != Climb.None);
        static bool Gangway(Entity t) => t != null && t.Def.Deck && t.Built;
        /// <summary>Schickt die Besatzung der ausgewählten Türme oben hinaus: an diese Stelle der Mauer, sonst gleich neben den Turm.</summary>
        public void Sally(Entity wall, Vector2 g)
        {
            if (wall != null && !Gangway(wall)) return; if (!Selection.Exists(Ready)) { if (wall != null && Selection.Exists(e => e.Crew != null && World.Keeps(e.Kind))) Note("Hier ist niemand, der auf die Mauer könnte.", Hint); return; }
            if (wall != null) { Issue(Cmd.Unload, 0, Fix(g.X), Fix(g.Y), 3, who: Ready); View.Ping(g, false); } else foreach (var b in Selection.FindAll(Ready)) Issue(Cmd.Unload, 0, b.X, b.Y, 3, who: e => e == b); Sound.I.Play(Sfx.Order, .5f);
        }

        // ------------------------------------------------------------ Ausbessern
        float lackAt = -99;
        /// <summary>Meldet, wenn Siedlern beim Ausbessern eines Geräts das Material ausgegangen ist.</summary>
        void Shortage()
        {
            if (App.Now < lackAt + 20) return; foreach (var u in W.Units) if (u.Order == Order.Repair && u.Owner == Me && !u.Working && !u.Moving && W.Get(u.Target) is Entity t && W.Lacking(t, Me) is int r && r >= 0) { lackAt = App.Now; Note($"Zum Ausbessern fehlt {Defs.ResNames[r]}.", Hint); return; }
        }
    }
}
