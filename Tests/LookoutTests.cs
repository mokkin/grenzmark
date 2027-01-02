using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Art;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Die Besatzung oben auf Wachturm und Feste: Plätze, Aufstieg und was ihr im Weg steht, geprüft am Modell selbst.</summary>
    static void LookoutTests()
    {
        Console.WriteLine("Ausguck");
        // Liegt ein Stück des Dreiecks im Quader? Nacheinander an seinen sechs Seiten abgeschnitten, muss etwas übrig bleiben
        bool Hits(MeshData m, V3 lo, V3 hi)
        {
            for (int i = 0; i + 2 < m.Pos.Count; i += 3)
            {
                V3 a = m.Pos[i], b = m.Pos[i + 1], c = m.Pos[i + 2]; if (MathF.Max(a.X, MathF.Max(b.X, c.X)) < lo.X || MathF.Min(a.X, MathF.Min(b.X, c.X)) > hi.X || MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) < lo.Y || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) > hi.Y || MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) < lo.Z || MathF.Min(a.Z, MathF.Min(b.Z, c.Z)) > hi.Z) continue;
                var poly = new List<V3> { a, b, c }; for (int s = 0; s < 6 && poly.Count > 0; s++) { float D(V3 p) => s == 0 ? p.X - lo.X : s == 1 ? hi.X - p.X : s == 2 ? p.Y - lo.Y : s == 3 ? hi.Y - p.Y : s == 4 ? p.Z - lo.Z : hi.Z - p.Z; var next = new List<V3>(); for (int j = 0; j < poly.Count; j++) { V3 p = poly[j], q = poly[(j + 1) % poly.Count]; float d = D(p), e = D(q); if (d >= 0) next.Add(p); if (d < 0 != e < 0) next.Add(p + (q - p) * (d / (d - e))); } poly = next; }
                if (poly.Count > 0) return true;
            }
            return false;
        }
        // Rumpf eines Schützen vom Knie bis zur Schulter
        bool Body(Model m, float x, float y, float z, float half = .06f) => m.Parts.Any(p => Hits(p.Mesh, new V3(x - half, y + .2f, z - half), new V3(x + half, y + .58f, z + half)));

        foreach (var k in new[] { Kind.Tower, Kind.Fortress })
        {
            var at = Models.Lookouts(k); string name = k == Kind.Tower ? "Wachturm" : "Feste"; string bad = null, lost = null, rude = null; int exits = 0;
            foreach (int folk in new[] { 0, 2, 6, 7, 8 }) foreach (int v in k == Kind.Tower ? new[] { 0, 1 } : new[] { 0 }) { var m = Models.Build(k, 0, (Faction)folk, v); for (int i = 0; i < at.Length; i++) if (Body(m, at[i].X, at[i].Y, at[i].Z)) bad ??= $"Platz {i}, Volk {folk}, Spielart {v}"; }
            for (int i = 0; i < at.Length; i++) foreach (bool around in new[] { false, true })
                {
                    var way = Models.Ascent(k, i, out bool hatch, out int exit, around); exits = Math.Max(exits, exit); var end = way[way.Length - 1]; if (end.X != at[i].X || end.Z != at[i].Z || way.Any(p => MathF.Abs(p.Y - at[i].Y) > .001f) || exit > 7) lost ??= $"Platz {i}";
                    // Durch die Luke kommt er mitten im Schacht herauf, auf dem Weg steckt er nirgends in Mauerwerk, und wer der Reihe nach kommt, geht an niemandem vorbei, der schon steht
                    if (hatch && (k == Kind.Tower ? MathF.Sqrt(way[0].X * way[0].X + way[0].Z * way[0].Z) > .28f : MathF.Abs(way[0].X) > .27f)) lost ??= $"Luke bei Platz {i}";
                    for (int s = 1; s < way.Length; s++) for (int t = 0; t <= 10; t++) { var p = way[s - 1] + (way[s] - way[s - 1]) * (t / 10f); if (k == Kind.Tower ? MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Z)) < .20f : false) lost ??= $"Platz {i} führt durch die Dachstützen"; if (!around) for (int j = 0; j < i; j++) if (MathF.Sqrt((p.X - at[j].X) * (p.X - at[j].X) + (p.Z - at[j].Z) * (p.Z - at[j].Z)) < .13f) rude ??= $"Platz {i} an {j} vorbei"; }
                }
            Check(bad == null, $"{name}: an allen {at.Length} Plätzen steht man frei, bei jedem Volk {bad}"); Check(lost == null, $"{name}: jeder Weg führt an seinen Platz {lost}"); Check(rude == null, $"{name}: niemand drängt sich an einem anderen vorbei {rude}");
        }
        // Der Vorbau, in dem ein Wehrgang an der Feste endet, kostet Plätze: genau die, an denen er wirklich steht
        {
            string wrong = null; int taken = 0, cases = 0; var at = Models.Lookouts(Kind.Fortress);
            foreach (float yaw in new[] { 0f, 90, 180, 270 }) for (int d = 0; d < 4; d++) for (int i = 0; i < 4; i++)
                    {
                        long ties = 1L << 2 * (d * 4 + i); var joint = Models.Joint(Kind.Fortress, ties, Faction.Boehmen); float s = MathF.Sin(yaw / 57.29578f), c = MathF.Cos(yaw / 57.29578f); cases++; var up = Models.Ascent(Kind.Fortress, 0, out _, out _)[0]; float hx = up.X * c + up.Z * s, hy = up.Z * c - up.X * s;
                        for (int p = 0; p < at.Length; p++) { float x = at[p].X * c + at[p].Z * s, y = at[p].Z * c - at[p].X * s; bool stuck = Body(joint, x, at[p].Y, y, .05f), said = Models.Blocked(ties, yaw, p); if (stuck && !said) wrong ??= $"Platz {p} steckt im Vorbau (Seite {d}, Feld {i}, {yaw} Grad)"; if (said) { taken++; if (!Body(joint, x, at[p].Y, y, .16f) && !(p < 3 && Body(joint, hx, at[p].Y, hy))) wrong ??= $"Platz {p} ist ohne Grund gesperrt (Seite {d}, Feld {i}, {yaw} Grad)"; } }
                        // Auch der Weg an einen freien Platz führt nicht durch den Vorbau
                        for (int p = 0; p < at.Length; p++) if (!Models.Blocked(ties, yaw, p)) { var way = Models.Ascent(Kind.Fortress, p, out _, out _, Models.Detour(ties, yaw, p)); for (int g = 1; g < way.Length; g++) for (int t = 0; t <= 8; t++) { var q = way[g - 1] + (way[g] - way[g - 1]) * (t / 8f); if (Body(joint, q.X * c + q.Z * s, q.Y, q.Z * c - q.X * s, .03f)) wrong ??= $"der Weg zu Platz {p} führt durch den Vorbau (Seite {d}, Feld {i}, {yaw} Grad)"; } }
                    }
            Check(wrong == null && taken > 0, $"Feste in der Mauer: gesperrt sind nur Plätze im Vorbau ({taken} in {cases} Fällen) {wrong}");
        }
    }
}
