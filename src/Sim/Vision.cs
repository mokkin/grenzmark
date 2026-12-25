using System;

namespace Grenzmark.Sim
{
    /// <summary>Sichtbarkeit für ein Team. Nur für die Darstellung, beeinflusst die Simulation nicht.</summary>
    public sealed class Vision
    {
        public readonly byte[] State;      // 0 unbekannt, 1 erkundet, 2 sichtbar
        readonly World w; readonly int team;
        public bool RevealAll;
        public Vision(World w, int team) { this.w = w; this.team = team; State = new byte[w.Size * w.Size]; }

        public void Update()
        {
            if (RevealAll) { Array.Fill(State, (byte)2); return; }
            for (int i = 0; i < State.Length; i++) if (State[i] == 2) State[i] = 1;
            foreach (var u in w.Units) if (w.TeamOf(u.Owner) == team) Mark(u.X, u.Y, u.Def.Sight + (u.Up ? 2 : 0));
            foreach (var b in w.Buildings) if (w.TeamOf(b.Owner) == team) Mark(b.X, b.Y, b.Built ? b.Def.Sight + b.Size / 2 : 2);
            foreach (var b in w.Buildings) if (b.Kind == Kind.Wonder) Mark(b.X, b.Y, 4);      // ein Wunder bleibt niemandem verborgen
            foreach (var m in w.Markers) if (w.TeamOf(m.Owner) == team) Mark(m.X, m.Y, m.Def.Sight);
        }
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
