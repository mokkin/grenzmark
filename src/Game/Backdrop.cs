using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Kleine Siedlung als Hintergrund des Hauptmenüs, langsam umkreist. Sie liegt mitten auf einer echten Karte: Das Titelbild zeigt, was auch im Spiel zu sehen ist.</summary>
    sealed partial class Backdrop : Node3D
    {
        public Camera3D Cam; float t = .6f, now; Crowd crowd; readonly List<Actor> cast = new List<Actor>(); readonly List<Node3D> sails = new List<Node3D>();
        /// <summary>Wessen Dorf zu sehen ist.</summary>
        public Faction Folk; readonly List<Node3D> homes = new List<Node3D>(); readonly List<Actor> guards = new List<Actor>();
        static readonly (Kind kind, int v, float x, float y, float yaw)[] Village = { (Kind.Hall, 0, 0, 1.5f, 180), (Kind.Hut, 1, -3.4f, -.6f, 120), (Kind.Hut, 2, -3.2f, 2.6f, 80), (Kind.Smithy, 0, 3.4f, 2.4f, 230), (Kind.Market, 0, 3.2f, -1.6f, 200), (Kind.Tower, 0, -4.8f, -3.6f, 180), (Kind.Depot, 0, -.8f, -3.6f, 180), (Kind.Mill, 0, 2.6f, 5.6f, 205) };
        /// <summary>Entwirft das Dorf eines anderen Volkes im Hintergrund, während das alte noch steht; danach ziehen die neuen Leute ein.</summary>
        public void Welcome(Faction f)
        {
            if (f == Folk) return; bool all = true; foreach (var h in Village) all &= ModelCache.Ahead(h.kind, 0, f, h.v); if (!all) return;
            foreach (var h in Village) if (!ModelCache.Has(h.kind, 0, f, h.v)) { ModelCache.Get(h.kind, 0, f, h.v); return; } Settle(f);
        }
        void Settle(Faction f)
        {
            Folk = f; foreach (var n in homes) n.QueueFree(); homes.Clear(); sails.Clear(); var lit = Util.Lit(); foreach (var h in Village) homes.Add(Put(h.kind, 0, f, h.v, h.x, h.y, h.yaw, lit));
            var own = Showpiece.Own(f).troop; foreach (var a in guards) { a.Model = ModelCache.Get(own, 0, Faction.Boehmen, a.Act.Seed / 5); a.Act = new Act { Kind = own, Seed = a.Act.Seed }; for (int i = 0; i < 20; i++) Play(a, .05f); }
        }
        Node3D Put(Kind k, int owner, Faction f, int v, float x, float y, float yaw, Material m)
        {
            var n = new Node3D { Position = At(x, y), Rotation = Util.Yaw(yaw) }; AddChild(n); var model = ModelCache.Get(k, owner, f, v); var parts = ModelCache.Spawn(model, n, m);
            for (int i = 0; i < parts.Length; i++) if (model.Source.Rig == null && model.Source.Parts[i].Motion == Motion.Sails) sails.Add(parts[i]);
            if (model.Source.Smoke.Count > 0) WorldView.Chimney(n, model.Source.Smoke[0]); return n;
        }
        /// <summary>Figur des Titelbilds: arbeitet, steht oder läuft ihren Weg ab.</summary>
        sealed class Actor { public ModelCache.Baked Model; public Act Act; public Vector2[] Path; public float Speed, Yaw, Beat = 1; public int Leg, Load = -1; public Vector2 Pos; }
        const int Mid = 44; Terrain land; Landscape scape; Grove grove; ShaderMaterial ground, leaf; int planted = -1;
        /// <summary>Stelle auf dem Boden, gemessen von der Mitte des Dorfs.</summary>
        Vector3 At(float x, float y) => Util.At(x + Mid, land.Height(x + Mid, y + Mid), y + Mid);
        /// <summary>Teich am Dorfrand.</summary>
        static bool Pool(float x, float y) { float a = (x + 9.5f) / 3.4f, b = (y - 9.5f) / 2.6f, c = (x + 12.5f) / 2.4f, d = (y - 7) / 3.4f; return a * a + b * b < 1 || c * c + d * d < 1; }
        /// <summary>Legt Wiese, Dorfplatz, Teich und Wald an; weiter draußen bleibt die Karte, wie der Zufall sie gab.</summary>
        void Till(ShaderMaterial lit)
        {
            var setup = new GameSetup { Seed = 5, Map = MapType.Freiland, Glory = false }; for (int i = 0; i < 2; i++) { setup.Slots[i].Type = SlotType.Human; setup.Slots[i].Team = (byte)i; } var w = new World(setup); int n = w.Size; var px = new byte[n * n * 4];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    int q = y * n + x; px[q * 4] = 255; float a = x + .5f - Mid, b = y + .5f - Mid, r = MathF.Sqrt(a * a + b * b), h = MeshData.Hash(x, y); if (r > 27) continue; w.Occ[q] = 0;
                    w.Ground[q] = Pool(a, b) ? Sim.Ground.Water : r < 3.6f + 1.8f * h ? Sim.Ground.Dirt : MeshData.Hash(x / 4 + 3, y / 4 + 8) > .55f ? Sim.Ground.Meadow : Sim.Ground.Grass; if (r < 4) px[q * 4 + 1] = (byte)(120 + 90 * h);
                }
            void Tread(float x, float y, int size, byte much) { for (int j = 0; j < size; j++) for (int i = 0; i < size; i++) px[((int)(y + Mid - size * .5f + .01f) + j) * n * 4 + ((int)(x + Mid - size * .5f + .01f) + i) * 4 + 1] = much; }
            foreach (var v in Village) Tread(v.x, v.y, Defs.Get(v.kind).Size, 255); foreach (float y in new[] { .6f, 2.8f, 4.9f }) Tread(5.8f, y, 2, 150);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float a = x + .5f - Mid, b = y + .5f - Mid, r = MathF.Sqrt(a * a + b * b); if (r > 27 || r < 9.4f || Pool(a - .7f, b) || Pool(a + .7f, b) || Pool(a, b - .7f) || Pool(a, b + .7f)) continue;
                    float thick = MathF.Min(1, (r - 9.4f) / 5) * .55f + .42f * (MeshData.Hash(x / 3 + 5, y / 3 + 1) - .5f); if (MeshData.Hash(x + 31, y + 7) < thick) w.AddNode(Kind.Tree, x, y);
                }
            w.AddNode(Kind.Tree, Mid - 7, Mid - 8);     // an ihm arbeitet der Holzfäller
            var fog = ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgba8, px)); land = new Terrain(w); ground = Util.Lit(); leaf = Util.Shaded("foliage"); foreach (var m in new[] { ground, leaf }) { m.SetShaderParameter("fog_map", fog); m.SetShaderParameter("fog_scale", 1f / n); }
            scape = new Landscape(w, land, fog); AddChild(scape); grove = new Grove(); AddChild(grove);
            foreach (var e in w.Nodes) if (!e.Kind.Fishy() && w.Occ[e.TY * n + e.TX] == e.Id) { float p = MeshData.Hash(e.Id, 5), q = MeshData.Hash(e.Id, 6), jitter = e.Kind == Kind.Tree ? .45f : .12f; grove.Add(e, new Transform3D(new Basis(Vector3.Up, p * 6.28f).Scaled(Vector3.One * (.92f + .2f * q)), At(e.TX + .5f - Mid + (p - .5f) * jitter, e.TY + .5f - Mid - (q - .5f) * jitter)), e.Kind == Kind.Tree || e.Kind == Kind.Berries ? leaf : ground); }
        }
        public override void _Ready()
        {
            var lit = Util.Lit(); var corn = Util.Grown(Kind.Wheat); var greens = Util.Grown(Kind.Field); Till(lit);
            Put(Kind.Field, 0, Folk, 0, 5.8f, .6f, 0, greens); Put(Kind.Wheat, 0, Folk, 0, 5.8f, 2.8f, 0, corn); Put(Kind.Wheat, 0, Folk, 2, 5.8f, 4.9f, 0, corn);
            crowd = new Crowd(); AddChild(crowd); int id = 0;
            Actor Cast(Kind k, float yaw, float speed, params float[] xy)
            {
                var a = new Actor { Model = ModelCache.Get(k, k.Beast() ? -1 : 0, Faction.Boehmen, id), Act = new Act { Kind = k, Seed = id * 5 + 2 }, Yaw = yaw, Speed = speed, Path = new Vector2[xy.Length / 2] }; id++; for (int i = 0; i < a.Path.Length; i++) a.Path[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]); a.Pos = a.Path[0]; a.Act.Moving = a.Path.Length > 1; cast.Add(a); return a;
            }
            void Work(Models.Job j, float yaw, float x, float y, float beat = 1) { var a = Cast(Kind.Settler, yaw, 0, x, y); a.Act.Job = j; a.Act.Working = true; a.Beat = beat; }
            Work(Models.Job.Hoe, 40, 5.2f, .4f); Work(Models.Job.Scythe, 300, 6.6f, 3.9f, 1.1f); Work(Models.Job.Basket, -20, -6.1f, 4.1f); Work(Models.Job.Pick, 10, -3.3f, 4.5f); Work(Models.Job.Hammer, 60, 2.2f, 3.1f, .8f); Work(Models.Job.Axe, 210, -5.8f, -6.9f);
            var hauler = Cast(Kind.Settler, 0, 1.0f, -5.2f, -6f, -2.2f, -4.1f, -.8f, -2.6f, -2.2f, -4.2f); hauler.Load = 0; hauler.Act.Loaded = true; hauler.Act.Job = Models.Job.Axe; var miner = Cast(Kind.Settler, 0, .95f, -3f, 4f, -1.9f, -.2f, -1f, -2.5f, -1.9f, -.2f); miner.Load = 1; miner.Act.Loaded = true; miner.Act.Job = Models.Job.Pick;
            guards.Add(Cast(Kind.Swordsman, 170, 0, -1.25f, -1f)); guards.Add(Cast(Kind.Swordsman, 185, 0, 1.2f, -1.05f)); Cast(Kind.Archer, 160, 0, -4.1f, -4f); Cast(Kind.Healer, 200, .8f, 2.1f, .2f, .8f, -2.2f, -1.6f, -1.9f, .8f, -2.2f); Cast(Kind.Spearman, 0, .95f, 1.5f, -5f, 5f, -3.6f, 7.6f, -.6f, 7.7f, 4.2f, 3f, 5f, -1.5f, 4.6f, -5f, 1f, -5.6f, -3f, -2.4f, -5f); Cast(Kind.Spearman, 0, .95f, .6f, -5f, 5f, -3.6f, 7.6f, -.6f, 7.7f, 4.2f, 3f, 5f, -1.5f, 4.6f, -5f, 1f, -5.6f, -3f, -2.4f, -5f);
            Cast(Kind.Rider, 0, 1.75f, -7f, -3.5f, -3f, -6.4f, 2f, -6.4f, 7f, -4f, 8.8f, 1f, 7.4f, 6f, 1f, 7.2f, -5.5f, 6.4f, -8f, 1.5f); Cast(Kind.Scout, 0, 1.75f, -7.3f, -2.4f, -3f, -6.4f, 2f, -6.4f, 7f, -4f, 8.8f, 1f, 7.4f, 6f, 1f, 7.2f, -5.5f, 6.4f, -8f, 1.5f);
            for (int i = 0; i < 5; i++) Cast(Kind.Sheep, 40 + 70 * i, 0, -5.6f - .9f * (i % 3), .4f + .8f * (i / 2)); Cast(Kind.Deer, 130, 0, 8.6f, -6.5f); Cast(Kind.Deer, 60, 0, 9.5f, -5.6f);
            Settle(Folk); foreach (var a in cast) for (float q = 0; q < 1; q += .05f) Play(a, .05f);
            for (int i = 0; i < 5; i++) Put(i < 3 ? Kind.Berries : Kind.StoneRock, -1, Faction.Boehmen, i, -6.5f + .9f * i, 4.8f + .5f * (i % 2), i * 60, i < 3 ? leaf : lit);
        }
        void Play(Actor a, float dt)
        {
            var act = a.Act; act.Time = now + act.Seed; act.Dt = dt; act.Beat = (act.Time / a.Beat) % 1; act.Moved = 0; act.Speed = a.Speed;
            if (a.Path.Length > 1) { var to = a.Path[(a.Leg + 1) % a.Path.Length] - a.Pos; float step = a.Speed * dt; if (to.Length() <= step + .02f) a.Leg = (a.Leg + 1) % a.Path.Length; else { a.Pos += to.Normalized() * step; act.Moved = step; } a.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(a.Yaw), Mathf.Atan2(to.X, to.Y), 1 - Mathf.Exp(-4 * dt))); }
            act.Step(a.Model.Source.Rig);
        }
        /// <summary>Steht die Landschaft und ist sie schon gezeichnet?</summary>
        public bool Standing => turns > 3; int turns;
        public void Turn(float dt)
        {
            turns++; now += dt; Sky.Blow(now); foreach (var s in sails) s.Rotation = new Vector3(0, 0, now * .7f); foreach (var a in cast) { Play(a, dt); crowd.Draw(a.Model, new Transform3D(Basis.FromEuler(Util.Yaw(a.Yaw)), At(a.Pos.X, a.Pos.Y)), a.Act, false, a.Load); } crowd.Flush();
            t += dt * .035f; var at = Util.At(Mid, .4f, Mid); Cam.Position = at + new Vector3(Mathf.Sin(t) * 13f, 7.4f, Mathf.Cos(t) * 13f); Cam.LookAt(at);
            if (planted != Options.Detail) { planted = Options.Detail; scape.Plant(ground, leaf, planted == 0 ? 0 : planted == 1 ? 8 : 18); } grove.Show(Cam, App.I.Sun.GlobalBasis.Z, Grove.Rough * .5f);
        }
    }
}
