using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grenzmark.Art;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>
    /// Sieht allen Menschen bei allen Bewegungen auf die Arme: Keine Hand liegt hinter dem Rücken, hinter dem Kopf oder im eigenen Leib, kein Handgelenk knickt ab, keine Schulter reißt aus,
    /// und kein Oberarm steht lange nach hinten. Gemessen wird im Raum des Brustkorbs.
    /// </summary>
    static void PostureTests()
    {
        Console.WriteLine("Haltung"); const float Step = 1 / 15f, Deg = 57.29578f; var moves = new List<(string name, Kind k, int seed, float len, Action<Act, float> set)>();
        void Add(string n, Kind k, int seeds, float len, params Action<Act, float>[] set) { for (int s = 0; s < seeds; s++) moves.Add((k + " " + n, k, s, len, (a, t) => { foreach (var q in set) q(a, t); })); }
        Action<Act, float> Go(float v) => (a, t) => { a.Moving = true; a.Speed = v; a.Moved = v * a.Dt; }; Action<Act, float> Hit(float cool) => (a, t) => { float q = (t + 40 * cool) % cool; a.Combat = true; a.Cool = cool; a.Since = t < -1 ? 99 : q; a.Until = cool - q; };
        void Climb(Act a, float t) { a.Climbing = true; a.Speed = .7f; a.Moved = .7f * a.Dt; } void Load(Act a, float t) => a.Loaded = true;
        foreach (Models.Job j in Enum.GetValues(typeof(Models.Job)))
        {
            void Tool(Act a, float t) => a.Job = j; float beat = j == Models.Job.Hammer ? .8f : j == Models.Job.Rod ? 5 : 1;
            Add("arbeitet " + j, Kind.Settler, 4, 5, Tool, (a, t) => { a.Working = true; a.Beat = (t / beat + 9) % 1; }); Add("geht " + j, Kind.Settler, 3, 2, Tool, Go(1.09f)); Add("trägt " + j, Kind.Settler, 3, 2, Tool, Go(1), Load); Add("kämpft " + j, Kind.Settler, 4, 6.4f, Tool, Hit(1.6f)); Add("steht " + j, Kind.Settler, 2, 16, Tool);
        }
        Add("bar steht", Kind.Settler, 4, 30, (a, t) => a.Bare = true); Add("bar geht", Kind.Settler, 3, 2, (a, t) => a.Bare = true, Go(1.09f)); Add("bar trägt", Kind.Settler, 3, 2, (a, t) => a.Bare = true, Go(1), Load); Add("flieht", Kind.Settler, 3, 2, (a, t) => a.Fleeing = true, Go(1.4f)); Add("sitzt", Kind.Settler, 4, 16, (a, t) => { a.Job = Models.Job.Mug; a.Sit = 1; }); Add("klettert", Kind.Settler, 2, 3, Climb);
        foreach (Kind k in Enum.GetValues(typeof(Kind)))
        {
            if (k == Kind.Settler || !(k.Mobile() || k.Beast())) continue; var rig = Models.Build(k, 0, Faction.Boehmen, 0).Rig; if (rig.Man < 0) continue; float cool = MathF.Max(1.2f, Defs.Get(k).Cooldown / 20f); bool foot = rig.Horse < 0 && rig.Engine < 0 && !rig.Ship && rig.Cart < 0;
            Add("steht", k, 3, 16); Add("geht", k, 3, 2.5f, Go(.9f)); Add("läuft", k, 2, 2.5f, Go(1.6f)); Add("kämpft", k, 5, cool * 4, Hit(cool)); Add("jubelt", k, 2, 12, (a, t) => a.Mood = 1); Add("droht", k, 2, 12, (a, t) => a.Mood = -1); if (foot) Add("klettert", k, 2, 3, Climb);
        }
        foreach (var k in moves.Select(q => q.k).Distinct()) Models.Build(k, 0, Faction.Boehmen, 0); var worst = new SortedDictionary<string, (float v, string where)>(); var bent = new Dictionary<string, (int bad, int all)>();
        Parallel.ForEach(moves, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, q =>
        {
            var rig = Models.Build(q.k, 0, Faction.Boehmen, q.seed).Rig; var J = rig.Joint; var a = new Act { Kind = q.k, Seed = q.seed }; var most = new SortedDictionary<string, (float v, string where)>(); int bad = 0, all = 0; float size = Models.Size(q.k);
            for (float t = -1.5f; t <= q.len; t += Step)
            {
                a.Time = 50 + t; a.Dt = Step; a.Moved = 0; q.set(a, t); a.Step(rig); if (t < 0) continue;
                foreach (int o in new[] { rig.Man, rig.Mate }) if (o >= 0) for (int s = 0; s < 2; s++)
                        {
                            int arm = o + (s == 0 ? Bones.ArmR : Bones.ArmL), side = s == 0 ? 1 : -1, fist = o == rig.Man ? rig.Fist : rig.MateFist; V3 w0 = a.Skin[arm].At(J[arm]), w1 = a.Skin[arm + 1].At(J[arm + 1]), w2 = a.Skin[arm + 2].At(J[arm + 2]), grip = a.Skin[arm + 2].At(new V3(Bones.Grip.X * side, Bones.Grip.Y, Bones.Grip.Z));
                            V3 sh = Within(a.Skin[o + Bones.Chest], w0), el = Within(a.Skin[o + Bones.Chest], w1), g = Within(a.Skin[o + Bones.Chest], grip), u = (el - sh).Normalized(); string where = $"{q.name} {q.seed}@{t:0.0}"; void Put(string w, float v) { if (!most.TryGetValue(w, out var m) || v > m.v) most[w] = (v, where); }
                            bool high = g.Y >= .58f; float wide = MathF.Abs(g.X); Put("Hand hinter dem Rücken", high || wide > .13f ? -1 : -.045f - g.Z); Put("Hand hinter dem Kopf", !high ? -1 : -.045f - g.Z - (wide > .13f ? .10f : 0)); Put("Schulter", (sh - J[arm]).Length() - .03f);
                            Put("Handgelenk", MathF.Acos(Math.Clamp(V3.Dot(a.Skin[fist >= 0 ? fist + s : arm + 2].Dir(new V3(0, -1, 0)).Normalized(), (w2 - w1).Normalized()), -1, 1)) * Deg - 75);
                            Put("Hand im Leib", MathF.Max(MathF.Max(Trunk(g), Loins(Within(a.Skin[o + Bones.Hips], grip))), Skull(Within(a.Skin[o + Bones.Head], grip))) - .012f);
                            float back = MathF.Asin(Math.Clamp(-u.Z, -1, 1)) * Deg, free = u.Y > .35f ? 18 : u.Y > -.3f ? 32 : 52; all++; if (back > free) bad++;
                        }
            }
            lock (worst) { foreach (var kv in most) if (!worst.TryGetValue(kv.Key, out var m) || kv.Value.v > m.v) worst[kv.Key] = kv.Value; bent.TryGetValue(q.name, out var b); bent[q.name] = (b.bad + bad, b.all + all); }
        });
        foreach (var kv in worst) Check(kv.Value.v <= 0, $"{kv.Key}: {moves.Count} Bewegungen sauber (schlechteste {kv.Value.v:0.000} bei {kv.Value.where})");
        var most = bent.OrderByDescending(x => x.Value.bad / (float)Math.Max(1, x.Value.all)).First(); float share = 100f * most.Value.bad / Math.Max(1, most.Value.all); Check(share < 34, $"Oberarme nirgends dauernd nach hinten (höchstens {share:0} % der Zeit: {most.Key})");
    }
    /// <summary>Punkt im Raum eines Knochens; dessen Größe zählt mit.</summary>
    static V3 Within(in Xf m, V3 p) { float f = V3.Dot(m.X, m.X); p -= m.O; return new V3(V3.Dot(m.X, p), V3.Dot(m.Y, p), V3.Dot(m.Z, p)) * (1 / f); }
    /// <summary>Wie tief ein Punkt im Brustkorb, im Becken oder im Kopf steckt.</summary>
    static float Trunk(V3 p) { if (p.Y > .575f || p.Y < .38f) return 0; float w = p.Y > .53f ? .088f - (p.Y - .53f) * .9f : .086f, x = p.X / w, z = (p.Z - .010f) / .062f, q = MathF.Sqrt(x * x + z * z); return q >= 1 ? 0 : MathF.Min((1 - q) * .062f, .6f * (.575f - p.Y)); }
    static float Loins(V3 p) { if (p.Y > .42f || p.Y < .29f) return 0; float x = p.X / .088f, z = (p.Z - .010f) / .060f, q = MathF.Sqrt(x * x + z * z); return q >= 1 ? 0 : (1 - q) * .060f; }
    static float Skull(V3 p) { float x = p.X / .046f, y = (p.Y - .675f) / .075f, z = (p.Z - .022f) / .060f, q = MathF.Sqrt(x * x + y * y + z * z); return q >= 1 ? 0 : (1 - q) * .046f; }
}
