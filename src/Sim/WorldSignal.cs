using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Was ein Zeichen auf der Karte sagt: Seht her; hier greifen wir an; hier wird Hilfe gebraucht.</summary>
    public enum Plea : byte { Look, Strike, Aid }
    /// <summary>Ein Zeichen, das jemand seiner Seite auf der Karte gegeben hat.</summary>
    public sealed class Beacon { public int Id, By, At, X, Y, Target; public Plea What; }

    /// <summary>
    /// Zeichen auf der Karte: Jemand zeigt seinen Verbündeten eine Stelle. Menschen sehen und hören es, Computer richten sich danach, siehe Ai.Heed.
    /// Was gemeint ist, ergibt sich daraus, worauf er zeigt. Ab den Regeln 8.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>So viele Ticks liegen mindestens zwischen zwei Zeichen desselben Spielers; so lange reagieren Computer noch darauf.</summary>
        public const int BeaconPause = 20, BeaconLife = 200;
        internal readonly List<Beacon> Beacons = new List<Beacon>(); int beacons;

        void Point(Player p, int x, int y, int target)
        {
            if (p.Pointed != 0 && Tick - p.Pointed < BeaconPause) return; p.Pointed = Math.Max(1, Tick); var t = Get(target); var what = Plea.Look; string on = null; if (t != null && (t.Dead || t.Kind == Kind.Tree)) t = null;
            if (t != null)
            {
                x = t.X; y = t.Y; on = t.Def.Name; if (t.Kind == Kind.Marker || t.Owner >= 0) what = TeamOf(t.Owner) == p.Team ? Plea.Aid : Plea.Strike; if (what == Plea.Strike && t.Kind != Kind.Marker) on += " von " + Players[t.Owner].Name;
            }
            Beacons.RemoveAll(b => Tick - b.At > BeaconLife); Beacons.Add(new Beacon { Id = ++beacons, By = p.Id, At = Tick, X = x, Y = y, Target = t == null ? 0 : t.Id, What = what }); Raise(Ev.Signal, x, y, p.Id, t == null ? Kind.None : t.Kind, on, (int)what);
        }
        /// <summary>Ein Computer antwortet auf ein Zeichen; er ruft selbst um Hilfe. Das erfahren nur Menschen, andere Computer hören nicht darauf.</summary>
        internal void Answer(Player p, Beacon to, string text) => Raise(Ev.Answer, to.X, to.Y, p.Id, Kind.None, text, to.By);
        internal void Plead(Player p, Entity at) => Raise(Ev.Signal, at.X, at.Y, p.Id, at.Kind, at.Def.Name, (int)Plea.Aid);
    }
}
