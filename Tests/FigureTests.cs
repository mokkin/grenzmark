using System;
using System.Diagnostics;
using System.Linq;
using Grenzmark.Art;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Baut alle Gebäude und Burgteile in allen Baustilen: Kein Teil darf weit neben dem Bauplatz liegen oder in der Luft hängen.</summary>
    static void BuildingTests()
    {
        Console.WriteLine("Gebäude"); var worst = new System.Collections.Generic.SortedDictionary<string, (float over, string where)>(); int count = 0, broken = 0; string bad = "";
        foreach (Kind k in Enum.GetValues(typeof(Kind)))
        {
            if (!k.Structure()) continue; var d = Defs.Get(k); bool fits = Models.Fits(k); int forms = !fits ? 1 : k == Kind.Bastion ? 256 : k == Kind.Wall || k == Kind.Moat ? 256 : k == Kind.Cauldron ? 4096 : k == Kind.Pitch ? 128 : k == Kind.Palisade ? 48 : 16;
            for (int f = 0; f < 9; f++) for (int v = 0; v < forms; v += forms > 1000 ? 73 : f > 0 && forms > 16 ? 37 : 1)
                {
                    var m = Models.Build(k, 0, (Faction)f, v); count++; float half = d.Size * .5f, over = 0;
                    foreach (var part in m.Parts) foreach (var p in part.Mesh.Pos)
                        {
                            float x = p.X + part.Pivot.X, y = p.Y + part.Pivot.Y, z = p.Z + part.Pivot.Z; if (!(x > -99 && x < 99 && y > -99 && y < 99 && z > -99 && z < 99)) { broken++; bad = k + " " + v; continue; }
                            over = Math.Max(over, Math.Max(Math.Abs(x), Math.Abs(z)) - half);
                        }
                    string key = k.ToString(); if (!worst.TryGetValue(key, out var w) || over > w.over) worst[key] = (over, (Faction)f + " Form " + v);
                }
        }
        int empty = 0; foreach (Tech t in Enum.GetValues(typeof(Tech))) if (t != Tech.None) { var e = Models.Emblem(t, Models.TeamColor(1)); count++; if (e.Pos.Count < 900) { empty++; bad = t + " fast leer"; } foreach (var p in e.Pos) if (!(Math.Abs(p.X) < 1 && Math.Abs(p.Y) < 1 && Math.Abs(p.Z) < 1)) { broken++; bad = t + " ragt hinaus"; break; } }
        Check(empty == 0, "jede Forschung hat ein Sinnbild " + bad);
        foreach (var kv in worst) Console.WriteLine($"  Info: {kv.Key,-12} ragt {kv.Value.over:0.00} Felder über den Bauplatz ({kv.Value.where})");
        for (int size = 1; size < 5; size++) for (int stuff = 0; stuff < 3; stuff++) for (int seed = 1; seed < 3; seed++)
                {
                    count++; foreach (var p in Models.Rubble(size, stuff, seed).Pos) if (!(Math.Abs(p.X) < size * .5f + .75f && Math.Abs(p.Z) < size * .5f + .75f && p.Y > -.4f && p.Y < .9f)) { broken++; bad = $"Schutt {size} {stuff}: {p.X:0.00} {p.Y:0.00} {p.Z:0.00}"; }
                }
        Check(broken == 0, $"{count} Bauformen ohne ungültige Ecken {bad}"); Check(worst.Values.All(w => w.over < .55f), "kein Bauteil liegt neben dem Bauplatz");
    }

    /// <summary>Baut alle Figuren und spielt alle Bewegungen durch: gültige Knochen, fester Stand, Waffe in der Hand, Rechenzeit.</summary>
    static void FigureTests()
    {
        Console.WriteLine("Figuren und Bewegungen"); var sw = Stopwatch.StartNew(); double near = 0, far = 0, worst = 0; string slow = ""; int n = 0, badBone = 0, badSkin = 0, badSpot = 0, thick = 0; string spot = ""; long tn = 0, tf = 0;
        var kinds = ((Kind[])Enum.GetValues(typeof(Kind))).Where(k => k.Mobile() || k.Beast()).ToArray();
        Models.Build(Kind.Settler, 0, Faction.Boehmen, 0);
        foreach (var k in kinds) for (int v = 0; v < (k == Kind.Lord ? Models.Warlord + 1 : 3); v++)
            {
                double t0 = sw.Elapsed.TotalMilliseconds; var m = Models.Build(k, 0, Faction.Boehmen, v); double t1 = sw.Elapsed.TotalMilliseconds; MeshData.Coarse = true; var c = Models.Build(k, 0, Faction.Boehmen, v); MeshData.Coarse = false; double t2 = sw.Elapsed.TotalMilliseconds; near += t1 - t0; far += t2 - t1; n++; if (t2 - t0 > worst) { worst = t2 - t0; slow = k + " " + v; }
                foreach (var d in new[] { m.Parts[0].Mesh, c.Parts[0].Mesh }) { if (d.Skin.Count != d.Pos.Count) badSkin++; for (int i = 0; i < d.Pos.Count; i++) if (!(d.Pos[i].Length() < 20) || !(d.Nor[i].Length() < 3)) { badSpot++; spot = $"{k} {v}, Ecke {i} von {d.Pos.Count}: {d.Pos[i].X} {d.Pos[i].Y} {d.Pos[i].Z}, Richtung {d.Nor[i].X} {d.Nor[i].Y} {d.Nor[i].Z}"; } foreach (var (a, b, w) in d.Skin) if (a < 0 || b < 0 || a >= m.Rig.Count || b >= m.Rig.Count || !(w >= 0 && w <= 1)) badBone++; }
                int a0 = m.Parts[0].Mesh.Pos.Count, a1 = c.Parts[0].Mesh.Pos.Count; tn += a0; tf += a1; if (a1 > a0 * .7f) thick++;
            }
        foreach (var k in kinds.Where(k => Defs.Get(k).IsShip)) { var m = Models.Build(k, 0, Faction.Boehmen, 0); MeshData.Coarse = true; var c = Models.Build(k, 0, Faction.Boehmen, 0); MeshData.Coarse = false; Console.WriteLine($"  Info: {k,-12} {m.Parts[0].Mesh.Pos.Count / 3,6} Dreiecke nah, {c.Parts[0].Mesh.Pos.Count / 3,6} fern, {m.Rig.Count} Knochen"); }
        Console.WriteLine($"  Info: {n} Figuren, je {near / n:0.0} + {far / n:0.0} ms Bauzeit, längste {worst:0} ms ({slow}); Ecken nah {tn / n}, fern {tf / n}"); Check(badSkin == 0 && badBone == 0, "alle Ecken hängen an gültigen Knochen"); Check(badSpot == 0, $"alle Ecken und Flächenrichtungen sind gültige Zahlen {spot}"); Check(thick == 0, "grobe Fassung deutlich leichter");
        int broken = 0, steps = 0; double sum = 0; float slip = 0, deep = 0, lost = 0, loose = 0, aimed = 1; string whereLoose = "", where = "", whereSlip = "", whereDeep = "", whereLost = "";
        foreach (var k in kinds)
        {
            var rig = Models.Build(k, 0, Faction.Boehmen, 0).Rig; for (int mode = 0; mode < (rig.Man >= 0 && rig.Horse < 0 && rig.Engine < 0 ? 12 : 9); mode++) for (int seed = 0; seed < 4; seed++)
                {
                    var a = new Act { Kind = k, Seed = seed }; float speed = rig.Horse >= 0 ? (seed + 1) * .5f : .5f + .4f * seed; float[] px = new float[4], py = new float[4]; var wasBack = new bool[4]; double w0 = sw.Elapsed.TotalMilliseconds;
                    for (int i = 0; i < 160; i++)
                    {
                        const float h = 1 / 40f; float t = i * h; a.Time = 50 + t; a.Dt = h; a.Moving = mode == 1 || mode == 6; a.Speed = a.Moving ? speed : 0; a.Climbing = mode == 9; a.Moved = a.Moving || a.Climbing ? speed * h : 0; a.Combat = mode == 2 || mode == 6; a.Cool = 1.6f + .4f * seed; a.Since = a.Combat ? t % a.Cool : 99; a.Until = a.Combat && !a.Moving ? a.Cool - a.Since : 99; a.Working = mode == 3 || mode == 7 || mode == 10; a.Job = (Models.Job)(mode == 7 ? 3 + seed : mode == 10 ? 7 + seed : mode == 11 ? 10 + seed % 2 : seed); a.Sit = mode == 11 && seed % 2 == 0 ? Math.Min(1, i / 40f) : 0; a.Bare = mode == 9 && seed == 1; a.Mood = seed % 3 - 1; a.Beat = t % 1; a.Loaded = mode == 5; a.Hurt = mode == 4 ? Math.Max(0, 1 - t % 1 * 3) : 0; a.Dead = mode == 8 ? t : -1; a.Fleeing = mode == 1 && seed > 1; a.Step(rig); steps++;
                        for (int b = 0; b < rig.Count; b++) if (!a.Skin[b].Finite) { broken++; where = k + " " + mode; }
                        // Fester Stand: ein Fuß am Boden darf unter dem Körper nur so schnell zurückwandern, wie der Körper vorankommt
                        if (mode == 1 && i > 60 && rig.Engine < 0)
                        {
                            int feet = rig.Horse >= 0 || rig.Beast >= 0 ? 4 : 2, q = rig.Horse >= 0 ? rig.Horse : rig.Beast; for (int f = 0; f < feet; f++) { int b = feet == 4 ? q + Bones.Legs + f * Bones.Leg + 3 : rig.Man + (f == 0 ? Bones.FootR : Bones.FootL); var p = a.Skin[b].At(new V3(rig.Joint[b].X, feet == 2 ? -.086f : 0, rig.Joint[b].Z)); if (feet == 4) { var heel = a.Skin[b].At(rig.Tread[f * 2 + 1]); p = a.Skin[b].At(rig.Tread[f * 2]); bool back = heel.Y < p.Y - .0005f; if (back) p = heel; if (back != wasBack[f]) py[f] = 1; wasBack[f] = back; } if (p.Y < deep) { deep = p.Y; whereDeep = k + " " + speed; } if (i > 61 && p.Y < .006f && py[f] < .006f) { float s = Math.Abs(p.Z - px[f] + a.Moved) / h; if (s > slip) { slip = s; whereSlip = $"{k} {speed} Fuß {f}"; } } px[f] = p.Z; py[f] = p.Y; }
                        }
                        // Zweihandwaffen: beide Hände am Schaft
                        if (mode == 2 && (k == Kind.Hammerer || k == Kind.Thresher || k == Kind.Sapper || k == Kind.Lord)) { var hr = a.Skin[Bones.HandR]; var gl = a.Skin[Bones.HandL].At(new V3(-Bones.Grip.X, Bones.Grip.Y, Bones.Grip.Z)); var d = gl - hr.At(Bones.Grip); var ax = hr.Dir(new V3(0, 0, 1)).Normalized(); float o = (d - ax * V3.Dot(d, ax)).Length(); if (o > lost) { lost = o; whereLost = $"{k} {seed} {a.Since:0.00}"; } }
                        // Muskete: Die Linke führt sie beim Zielen wie beim Laden, und der Lauf zeigt beim Zielen nach vorn
                        if (mode == 2 && k == Kind.Janissary && i > 20) { var gun = a.Skin[rig.Man + Bones.Extra]; var ax = gun.Dir(new V3(0, 0, 1)).Normalized(); var d = a.Skin[Bones.HandL].At(new V3(-Bones.Grip.X, Bones.Grip.Y, Bones.Grip.Z)) - gun.At(rig.Joint[rig.Man + Bones.Extra]); float o = (d - ax * V3.Dot(d, ax)).Length(); if (o > loose) { loose = o; whereLoose = $"{seed} {a.Since / a.Cool:0.00}"; } if (a.Since / a.Cool > .96f) aimed = Math.Min(aimed, ax.Z); }
                    }
                    sum += sw.Elapsed.TotalMilliseconds - w0;
                }
        }
        Console.WriteLine($"  Info: {steps} Schritte, je {sum / steps * 1000:0.0} Mikrosekunden; größtes Rutschen {slip:0.00} Felder/s ({whereSlip}), tiefster Fuß {deep:0.000} ({whereDeep}), Handabstand vom Schaft {lost:0.000} ({whereLost})");
        Check(broken == 0, "alle Haltungen gültig " + where); Check(slip < .4f, "Füße rutschen nicht"); Check(deep > -.03f, "Füße bleiben über dem Boden"); Check(lost < .02f, "beide Hände bleiben an der Waffe"); Check(loose < .035f && aimed > .97f, $"die Muskete bleibt in der Hand ({loose:0.000} bei {whereLoose}) und zielt nach vorn ({aimed:0.00})");
    }
}
