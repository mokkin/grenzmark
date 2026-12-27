using System;

namespace Grenzmark.Sim
{
    /// <summary>Sichtbarkeit für ein Team. Nur für die Darstellung, beeinflusst die Simulation nicht.</summary>
    public sealed class Vision
    {
        public readonly byte[] State;      // 0 unbekannt, 1 erkundet, 2 sichtbar
        readonly World w; int team;
        public bool RevealAll;
        /// <summary>Nur beim Ansehen einer Aufzeichnung: ab welchem Zeitabschnitt die Seite ein Feld kannte (0 = nie).</summary>
        ushort[] known; public const int Span = 100;
        public Vision(World w, int team) { this.w = w; this.team = team; State = new byte[w.Size * w.Size]; }
        /// <summary>Wechselt die Seite. since: was sie wann schon erkundet hatte.</summary>
        public void Take(int side, ushort[] since) { team = side; known = since; Array.Clear(State, 0, State.Length); Update(); }
        /// <summary>Kennt von nun an auch, was hier schon einmal zu sehen war.</summary>
        public void Learn(ushort[] since) { for (int i = 0; i < State.Length; i++) if (State[i] == 0 && since[i] != 0) State[i] = 1; }
        /// <summary>Hält fest, welche Felder jetzt zum ersten Mal zu sehen sind.</summary>
        public void Note(ushort[] since) { ushort now = (ushort)Math.Min(ushort.MaxValue, w.Tick / Span + 1); for (int i = 0; i < State.Length; i++) if (State[i] == 2 && since[i] == 0) since[i] = now; }

        public void Update()
        {
            if (RevealAll) { Array.Fill(State, (byte)2); return; }
            for (int i = 0; i < State.Length; i++) if (State[i] == 2) State[i] = 1;
            foreach (var u in w.Units) if (w.TeamOf(u.Owner) == team) Mark(u.X, u.Y, u.Def.Sight + (u.Up ? 2 : 0));
            foreach (var b in w.Buildings) if (w.TeamOf(b.Owner) == team) Mark(b.X, b.Y, b.Built ? b.Def.Sight + b.Size / 2 : 2);
            foreach (var b in w.Buildings) if (b.Kind == Kind.Wonder) Mark(b.X, b.Y, 4);      // ein Wunder bleibt niemandem verborgen
            foreach (var m in w.Markers) if (w.TeamOf(m.Owner) == team) Mark(m.X, m.Y, m.Def.Sight);
            // Im Überfallmodus kennen alle die Gegend um ihre Burg, und ein anrückendes Heer bleibt nicht verborgen
            bool home = w.Setup.Raid && team != World.Foe; if (home) foreach (var b in w.Bands) foreach (var u in b.Men) if (!u.Dead) Mark(u.X, u.Y, 4);
            if (known == null) { Homeland(); return; } int now = w.Tick / Span + 1; for (int i = 0; i < State.Length; i++) if (State[i] != 2) State[i] = known[i] != 0 && known[i] <= now ? (byte)1 : (byte)0;
            Homeland();
        }
        void Homeland() { if (w.Setup.Raid && team != World.Foe) for (int i = 0; i < State.Length; i++) if (State[i] == 0) State[i] = 1; }
        void Mark(int fx, int fy, int r)
        {
            int cx = fx >> 10, cy = fy >> 10, rr = r * r + r;
            for (int y = Math.Max(0, cy - r); y <= Math.Min(w.Size - 1, cy + r); y++)
                for (int x = Math.Max(0, cx - r); x <= Math.Min(w.Size - 1, cx + r); x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rr) State[y * w.Size + x] = 2;
        }
        public bool Visible(int fx, int fy) { int x = fx >> 10, y = fy >> 10; return w.InMap(x, y) && State[y * w.Size + x] == 2; }
        public bool Visible(Entity e)
        {
            if (!e.IsBuilding) return Visible(e.X, e.Y);
            for (int y = e.TY; y < e.TY + e.Size; y++) for (int x = e.TX; x < e.TX + e.Size; x++) if (State[y * w.Size + x] == 2) return true;
            return false;
        }
        public bool Explored(int tx, int ty) => w.InMap(tx, ty) && State[ty * w.Size + tx] > 0;
    }
}
