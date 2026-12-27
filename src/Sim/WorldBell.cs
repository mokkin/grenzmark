using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Sturmglocke: Läutet sie, lassen alle Siedler die Arbeit liegen und suchen Schutz in Markthallen, Türmen und Festen. Die Entwarnung schickt jeden dorthin zurück,
    /// wo er aufgehört hat. Ab den Regeln 7.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Was jemand noch schleppt, wenn er in einer Halle Schutz sucht, kommt gleich ins Lager. So weit läuft niemand zu einem Haus, das nicht seine Halle ist.</summary>
        const int Refuge = 22 * One;

        void Toll(Player p, bool on)
        {
            if (p.Alarm == on) return; p.Alarm = on; Entity tower = null; foreach (var b in Buildings) if (b.Owner == p.Id && b.Built && !b.Dead && Manned(b.Kind) && (tower == null || b.Kind == Kind.Hall && tower.Kind != Kind.Hall)) tower = b;
            Raise(Ev.Bell, tower == null ? p.StartX * One : tower.X, tower == null ? p.StartY * One : tower.Y, p.Id, on ? Kind.Settler : Kind.None);
            if (!on) { foreach (var e in Units) if (e.Owner == p.Id && e.Fled && !e.Dead) Resume(e); return; }
            var folk = Units.FindAll(e => e.Owner == p.Id && e.Kind == Kind.Settler && !e.Dead && !e.Fled && e.Order != Order.Leave); foreach (var e in folk) Recall(e); Shelter(folk);
        }
        /// <summary>Merkt sich, womit er gerade beschäftigt war und wo.</summary>
        static void Recall(Entity e)
        {
            bool fights = e.Order == Order.Attack && e.Duty != Order.Idle, walks = e.Order == Order.Move && !e.Auto; e.Fled = true; e.Job = fights ? e.Duty : e.Order == Order.Attack || e.Order == Order.Board ? Order.Idle : e.Order; e.JobAt = fights ? e.DutyAt : e.Target;
            e.JobX = walks ? e.DestX : fights ? e.HomeX : e.X; e.JobY = walks ? e.DestY : fights ? e.HomeY : e.Y;
        }
        /// <summary>Entwarnung: zurück an die Arbeit, die er beim Läuten liegen ließ.</summary>
        void Resume(Entity e) { e.Fled = false; e.HomeX = e.JobX; e.HomeY = e.JobY; e.Duty = e.Job; e.DutyAt = e.JobAt; e.Job = Order.Idle; e.JobAt = 0; BackToWork(e); }

        /// <summary>Verteilt Leute auf die nächsten Häuser mit Platz, eigene vor denen der Verbündeten; wer keins mehr findet, wartet vor der Halle.</summary>
        void Shelter(List<Entity> folk)
        {
            if (folk.Count == 0) return; int owner = folk[0].Owner, team = TeamOf(owner); var safe = Buildings.FindAll(b => b.Built && !b.Dead && b.Crew != null && Manned(b.Kind) && (b.Owner == owner || Shares(b, owner)));
            var room = new int[safe.Count]; for (int i = 0; i < room.Length; i++) { room[i] = Room(safe[i]); foreach (var u in Units) if (u.Order == Order.Board && u.Target == safe[i].Id && !folk.Contains(u)) room[i]--; }
            var ways = new List<(int D, int Who, int Where)>();
            for (int i = 0; i < folk.Count; i++) for (int k = 0; k < safe.Count; k++)
                {
                    var b = safe[k]; if (room[k] <= 0 || !Boards(folk[i], b) || b.Isle != 0 && IsleOf(folk[i]) != b.Isle) continue; int d = DistTo(folk[i].X, folk[i].Y, b); if (d > Refuge && !(b.Kind == Kind.Hall && b.Owner == owner)) continue;
                    ways.Add((d + (b.Kind == Kind.Hall ? 0 : 2 * One) + (b.Owner == owner ? 0 : 5 * One), i, k));
                }
            ways.Sort(); var housed = new bool[folk.Count]; foreach (var (_, i, k) in ways) if (!housed[i] && room[k] > 0) { housed[i] = true; room[k]--; SetOrder(folk[i], Order.Board, safe[k].Id, safe[k].X, safe[k].Y); }
            // Für diese ist nirgends mehr Platz: dicht an die eigene Halle, dort helfen die Pfeile
            var rest = new List<Entity>(); for (int i = 0; i < folk.Count; i++) if (!housed[i]) rest.Add(folk[i]);
            while (rest.Count > 0)
            {
                Entity hall = null; int bd = int.MaxValue; foreach (var b in safe) if (b.Owner == owner && (b.Isle == 0 || IsleOf(rest[0]) == b.Isle)) { int d = DistTo(rest[0].X, rest[0].Y, b) + (b.Kind == Kind.Hall ? 0 : 60 * One); if (d < bd) { bd = d; hall = b; } }
                if (hall == null) { SetOrder(rest[0], Order.Idle, 0, rest[0].X, rest[0].Y); rest.RemoveAt(0); continue; }
                var here = rest.FindAll(e => IsleOf(e) == IsleOf(rest[0])); rest.RemoveAll(here.Contains); Doorstep(hall, out int rx, out int ry); if (!FindFree(hall.TX, hall.TY, hall.Size, rx, ry, team, out int fx, out int fy)) continue;
                var spots = Formation(fx, fy, here.Count, team, here[0].X >> 10, here[0].Y >> 10); for (int i = 0; i < here.Count; i++) SetOrder(here[i], Order.Move, 0, spots[i].Item1 * One + 512, spots[i].Item2 * One + 512);
            }
        }
        /// <summary>Ist die Luft rein, tritt einer nach dem anderen vor die Tür und geht wieder an die Arbeit.</summary>
        void Dismiss(Entity b)
        {
            if (Tick < b.Gang) return; var e = b.Crew.Find(c => c.Fled && !Players[c.Owner].Alarm); if (e == null) return; b.Gang = Tick + 4; if (StepOut(b, e)) Resume(e);
        }
    }
}
