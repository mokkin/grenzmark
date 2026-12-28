using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Bildfolgen aller Bewegungen: je Zeile ein Ablauf, von links nach rechts die Zeit.</summary>
    sealed partial class SelfTest
    {
        /// <summary>Spielt einen Ablauf bis zum Zeitpunkt t vor; set trägt wie das Spiel ein, was die Figur gerade tut.</summary>
        static Act Until(Kind k, int seed, float t, Action<Act, float> set)
        {
            var rig = ModelCache.Get(k, 0, k == Kind.Lord ? (Faction)Math.Min(seed, 8) : Faction.Boehmen, seed).Source.Rig; var a = new Act { Kind = k, Seed = seed }; const float h = 1 / 30f; for (float q = -3; q <= t + 1e-4f; q += h) { a.Time = 20 + q; a.Dt = h; set(a, q); a.Moved = a.Moving ? a.Speed * h : 0; a.Step(rig); } return a;
        }
        static Action<Act, float> Walk(float speed) => (a, t) => { a.Moving = true; a.Speed = speed; };
        static Action<Act, float> Hit(float cool, float at) => (a, t) => { a.Combat = true; a.Cool = cool; float q = t - at + 40 * cool; a.Since = t < -2 ? 99 : q % cool; a.Until = cool - q % cool; };
        static Action<Act, float> Work(Models.Job j, float beat, bool load = false) => (a, t) => { a.Working = true; a.Job = j; a.Beat = ((t / beat) % 1 + 1) % 1; a.Loaded = load; };
        static Action<Act, float> Fall() => (a, t) => a.Dead = t < 0 ? -1 : t;
        async Task Moves()
        {
            var vp = new SubViewport { Size = new Vector2I(1800, 1000), OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; AddChild(vp); var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal }; vp.AddChild(cam); cam.Current = true; Daylight(vp); var crowd = new Crowd(); vp.AddChild(crowd); int broken = 0;
            string only = OS.GetEnvironment("NUR");
            async Task Sheet(string name, float gap, float yaw, params (Kind k, int seed, float from, float to, Action<Act, float> set)[] rows)
            {
                if (only != "" && !Array.Exists(only.Split('|'), name.Contains)) return; int cols = OS.GetEnvironment("SPALTEN") is string wantCols && wantCols != "" ? wantCols.ToInt() : 10; bool spin = name.EndsWith("rundum"); float high = MathF.Max(gap * 1.12f, spin ? 1.32f : 1.08f); var ground = new List<Node>();
                for (int r = 0; r < rows.Length; r++)
                {
                    var g = new MeshData(); g.At(0, -.02f, 0).Box(cols * gap + .6f, .02f, gap * .9f, new Rgb(0x86A552, Mat.Grass)); var n = new MeshInstance3D { Mesh = Util.ToMesh(g), MaterialOverride = Util.Lit(), Position = new Vector3((cols - 1) * gap / 2, -r * high, 0) }; vp.AddChild(n); ground.Add(n);
                }
                void Fill()
                {
                    for (int r = 0; r < rows.Length; r++) for (int c = 0; c < cols; c++)
                        {
                            var (k, seed, from, to, set) = rows[r]; float t = from + (to - from) * c / (cols - 1); var a = Until(k, seed, t, set); var baked = ModelCache.Get(k, r % 8, k == Kind.Lord ? (Faction)Math.Min(seed, 8) : Faction.Boehmen, seed); if (k >= Kind.Sheep && k != Kind.Lord) baked = ModelCache.Get(k, -1, Faction.Boehmen, seed); for (int i = 0; i < baked.Source.Rig.Count; i++) if (!a.Skin[i].Finite) broken++;
crowd.Draw(baked, new Transform3D(Basis.FromEuler(Util.Yaw(spin ? yaw + 36 * c : yaw)), new Vector3(c * gap, -r * high, 0)), a, OS.GetEnvironment("GROB") != "", !a.Loaded ? -1 : OS.GetEnvironment("LAST") is string pack && pack != "" ? pack.Split(',')[r % pack.Split(',').Length].ToInt() : 1);
                        }
                    crowd.Flush();
                }
                float mid = (cols - 1) * gap / 2, midY = -(rows.Length - 1) * high / 2 + high * .4f; cam.Size = Mathf.Max(rows.Length * high + .1f, (cols * gap + .3f) / 1.8f); cam.Position = new Vector3(mid, midY, 0) + new Vector3(0, .32f, 1).Normalized() * 20; cam.LookAt(new Vector3(mid, midY, 0)); Fill(); await Frames(2); Fill(); await Frames(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); vp.GetTexture().GetImage().SavePng(Folder + "/" + name + ".png"); foreach (var n in ground) n.QueueFree(); await Frames(1);
            }
            // FOLGE=Art:Nummer:Ablauf:von:bis;… zeigt beliebige Abläufe aus der Richtung DREH im Abstand WEITE; LAST=Ware,… gibt je Zeile die Traglast vor
            if (OS.GetEnvironment("FOLGE") is string wish && wish != "")
            {
                float F(string s, float d) => string.IsNullOrEmpty(s) ? d : s.ToFloat(); var list = new List<(Kind, int, float, float, Action<Act, float>)>(); foreach (var one in wish.Split(';'))
                {
                    var q = one.Split(':'); string how = q.Length > 2 ? q[2] : "steh"; float pace = q.Length > 5 ? q[5].ToFloat() : 1.09f; Action<Act, float> set = how switch { "geh" => Walk(pace), "hieb" => Hit(2, .55f), "schuss" => Hit(2.1f, 0), "fall" => Fall(), "sitz" => (a, t) => { a.Job = Models.Job.Mug; a.Sit = Math.Clamp(t / 1.2f, 0, 1); }, "last" => (a, t) => { Walk(pace)(a, t); a.Loaded = true; }, "halt" => (a, t) => { a.Moving = t < 0; a.Speed = a.Moving ? pace : 0; }, "los" => (a, t) => { a.Moving = t > 0; a.Speed = a.Moving ? pace : 0; }, _ => Enum.TryParse<Models.Job>(how, out var job) ? Work(job, 1) : (a, t) => { } };
                    list.Add((Enum.Parse<Kind>(q[0]), q.Length > 1 ? q[1].ToInt() : 1, q.Length > 3 ? q[3].ToFloat() : 0, q.Length > 4 ? q[4].ToFloat() : .6f, set));
                }
                only = ""; await Sheet("folge", F(OS.GetEnvironment("WEITE"), 1.05f), F(OS.GetEnvironment("DREH"), 125), list.ToArray()); Check(broken == 0, "alle Knochenlagen gültig"); return;
            }
            await Sheet("b13-nah", .56f, 150, (Kind.Settler, 1, 0, .6f, Walk(1.09f)), (Kind.Swordsman, 1, 0, .6f, Walk(1.05f)));
            await Sheet("b14-nah", .56f, 160, (Kind.Archer, 2, 0, 9, (a, t) => { }), (Kind.Hammerer, 1, 0, 9, (a, t) => { }));
            await Sheet("b01-gehen", 1.05f, 125, (Kind.Settler, 1, 0, .6f, Walk(1.09f)), (Kind.Swordsman, 1, 0, .6f, Walk(1.05f)), (Kind.Stalker, 1, 0, .6f, Walk(1.6f)), (Kind.Archer, 2, 0, 9, (a, t) => { }), (Kind.Healer, 1, 0, 9, (a, t) => { }));
            await Sheet("b02-nahkampf", 1.05f, 118, (Kind.Spearman, 1, 0, 1, Hit(2, .55f)), (Kind.Swordsman, 1, 0, 1, Hit(2, .55f)), (Kind.Swordsman, 5, 0, 1, Hit(2, .55f)), (Kind.Hammerer, 3, 0, 1, Hit(2.6f, .6f)), (Kind.Thresher, 2, 0, 1, Hit(2, .55f)));
            await Sheet("b03-fernkampf", 1.05f, 118, (Kind.Archer, 1, 0, 2, Hit(2, 0)), (Kind.Crossbow, 1, 0, 3.2f, Hit(3.3f, 0)), (Kind.Stalker, 2, 0, 1.7f, Hit(1.7f, 0)), (Kind.Harpooner, 1, 0, 2.5f, Hit(2.5f, .6f)), (Kind.Healer, 1, 0, 2, Work(Models.Job.Hoe, 1)));
            await Sheet("b04-arbeit", 1.05f, 118, (Kind.Settler, 1, 0, 1, Work(Models.Job.Axe, 1)), (Kind.Settler, 2, 0, 1, Work(Models.Job.Pick, 1)), (Kind.Settler, 3, 0, 1, Work(Models.Job.Hoe, 1)), (Kind.Settler, 4, 0, .8f, Work(Models.Job.Hammer, .8f)), (Kind.Settler, 5, 0, 1, Work(Models.Job.Basket, 1)));
            await Sheet("b05-arbeit2", 1.05f, 118, (Kind.Settler, 1, 0, 1, Work(Models.Job.Knife, 1)), (Kind.Settler, 2, 0, 1.6f, (a, t) => { Hit(1.6f, .6f)(a, t); a.Job = Models.Job.Javelin; }), (Kind.Settler, 3, 0, .6f, (a, t) => { Walk(1.09f)(a, t); a.Loaded = true; a.Job = Models.Job.Axe; }), (Kind.Settler, 4, 0, 9, (a, t) => { a.Job = Models.Job.Pick; }), (Kind.Settler, 7, 0, 9, (a, t) => { }));
            await Sheet("b06-sterben", 1.3f, 118, (Kind.Spearman, 3, 0, 1.3f, Fall()), (Kind.Swordsman, 4, 0, 1.3f, Fall()), (Kind.Archer, 5, 0, 1.3f, Fall()), (Kind.Rider, 4, 0, 1.3f, Fall()));
            await Sheet("b07-reiter", 1.45f, 110, (Kind.Scout, 1, 0, .57f, Walk(2.19f)), (Kind.Lancer, 2, 0, .75f, Walk(1.6f)), (Kind.Rider, 1, 0, .8f, Walk(.95f)), (Kind.Rider, 1, 0, 9, (a, t) => { }));
            await Sheet("b08-reiterkampf", 1.45f, 110, (Kind.Rider, 1, 0, 1, Hit(2, .5f)), (Kind.Lancer, 2, 0, 1, Hit(2, .5f)), (Kind.Cataphract, 3, 0, 1, Hit(2, .5f)), (Kind.HorseArcher, 1, 0, 2.1f, Hit(2.1f, 0)));
            await Sheet("b09-tiere", 1.0f, 105, (Kind.Sheep, 0, 0, .3f, Walk(.6f)), (Kind.Deer, 0, 0, .6f, (a, t) => { Walk(1.7f)(a, t); a.Fleeing = true; }), (Kind.Deer, 1, 0, .8f, Walk(.6f)), (Kind.Boar, 1, 0, .6f, (a, t) => { Walk(1.3f)(a, t); a.Fleeing = true; }), (Kind.Boar, 0, 0, .8f, Hit(1.6f, .2f)));
            await Sheet("b10-tiere-ruhe", 1.0f, 105, (Kind.Sheep, 1, 0, 40, (a, t) => { }), (Kind.Sheep, 2, 0, 60, (a, t) => { }), (Kind.Deer, 0, 0, 60, (a, t) => { }), (Kind.Boar, 0, 0, 20, (a, t) => { }), (Kind.Deer, 0, 0, 1.1f, Fall()));
            await Sheet("b11-katapult", 2.3f, 120, (Kind.Catapult, 1, 0, 7.4f, Hit(7.5f, 0)), (Kind.BoltThrower, 1, 0, 3.4f, Hit(3.5f, 0)), (Kind.Cannon, 1, 0, 6.9f, Hit(7, 0)));
            await Sheet("b12-geraete", 2.3f, 120, (Kind.Catapult, 1, 0, .9f, Walk(.66f)), (Kind.Cannon, 1, 0, .9f, Walk(.8f)), (Kind.Ram, 1, 0, 3, Hit(3, 1)), (Kind.Catapult, 2, 0, 1.4f, Fall()));
            await Sheet("b15-turm", 2.9f, 105, (Kind.SiegeTower, 1, 0, 2.2f, (a, t) => { a.Bridge = Math.Clamp(t / 1.5f, 0, 1); }), (Kind.SiegeTower, 2, 0, 2.1f, Fall()));
            await Sheet("b16-mineur", 1.05f, 118, (Kind.Sapper, 1, 0, .6f, Walk(1.1f)), (Kind.Sapper, 2, 0, 1, Hit(2, .55f)), (Kind.Sapper, 3, 0, 9, (a, t) => { }), (Kind.Sapper, 4, 0, 1.3f, Fall()));
            await Sheet("b17-versorgung", 1.05f, 118, (Kind.Settler, 1, 0, 1.65f, Work(Models.Job.Scythe, 1)), (Kind.Settler, 2, 0, 2.5f, Work(Models.Job.Peel, 1)), (Kind.Settler, 3, 0, 2.4f, Work(Models.Job.Paddle, 1)), (Kind.Settler, 4, 0, .6f, (a, t) => { Walk(1.09f)(a, t); a.Loaded = true; a.Job = Models.Job.Stick; }), (Kind.Settler, 5, 0, 9, (a, t) => { a.Job = Models.Job.Mug; a.Sit = Math.Clamp(t * .7f, 0, 1); }));
            Action<Act, float> Mad(Action<Act, float> set) => (a, t) => { set(a, t); a.Rage = 1; };
            await Sheet("b19-rundum", .56f, 180, (Kind.Axeman, 0, 0, 9, (a, t) => { }), (Kind.Berserker, 0, 0, 9, (a, t) => { }), (Kind.Janissary, 0, 0, 9, (a, t) => { }));
            await Sheet("b20-rundum", .56f, 180, (Kind.Axeman, 1, 0, 9, (a, t) => { }), (Kind.Berserker, 1, 0, 9, (a, t) => { }), (Kind.Janissary, 1, 0, 9, (a, t) => { }));
            await Sheet("b21-rundum", .56f, 180, (Kind.Axeman, 2, 0, 9, (a, t) => { }), (Kind.Berserker, 2, 0, 9, (a, t) => { }), (Kind.Janissary, 2, 0, 9, (a, t) => { }));
            await Sheet("b22-voelker", 1.05f, 118, (Kind.Axeman, 1, 0, 2, Hit(2, .3f)), (Kind.Berserker, 1, 0, 1, Hit(1.7f, .55f)), (Kind.Berserker, 2, 0, 1, Hit(1.7f, .55f)), (Kind.Berserker, 3, 0, 1, Mad(Hit(1.7f, .55f))), (Kind.Berserker, 4, 0, 1, Hit(1.7f, .55f)));
            await Sheet("b23-muskete", 1.05f, 118, (Kind.Janissary, 1, 0, 1.6f, Hit(5, 0)), (Kind.Janissary, 1, 1.7f, 5, Hit(5, 0)), (Kind.Janissary, 3, 0, 5, Hit(5, 0)), (Kind.Janissary, 1, 0, .6f, Walk(1.1f)), (Kind.Janissary, 2, 0, 1.3f, Fall()));
            await Sheet("b24-voelker", 1.05f, 118, (Kind.Axeman, 1, 0, .6f, Walk(1.2f)), (Kind.Berserker, 1, 0, .6f, Walk(1.25f)), (Kind.Berserker, 2, 0, 9, Mad((a, t) => { })), (Kind.Axeman, 3, 0, 1.3f, Fall()), (Kind.Berserker, 4, 0, 1.3f, Fall()));
            for (int i = 0; i < 4; i++) { int v = i * 3; await Sheet($"b{25 + i}-rundum", .56f, 180, i < 3 ? new (Kind, int, float, float, Action<Act, float>)[] { (Kind.Lord, v, 0, 9, (a, t) => { }), (Kind.Lord, v + 1, 0, 9, (a, t) => { }), (Kind.Lord, v + 2, 0, 9, (a, t) => { }) } : new (Kind, int, float, float, Action<Act, float>)[] { (Kind.Lord, Models.Warlord, 0, 9, (a, t) => { }), (Kind.Hammerer, 1, 0, 9, (a, t) => { }) }); }
            await Sheet("b29-burgherr", 1.05f, 118, (Kind.Lord, 0, 0, .7f, Walk(1.05f)), (Kind.Lord, 6, 0, 1, Hit(2, .55f)), (Kind.Lord, 4, 0, 1, Hit(2, .55f)), (Kind.Lord, 1, 0, 1, Hit(2, .55f)), (Kind.Lord, 3, 0, 1, Hit(2, .55f)));
            await Sheet("b30-heerfuehrer", 1.05f, 118, (Kind.Lord, 9, 0, .7f, Walk(1.05f)), (Kind.Lord, 9, 0, 1, Hit(2, .55f)), (Kind.Lord, 7, 0, 1, Hit(2, .55f)), (Kind.Lord, 8, 0, 1.3f, Fall()), (Kind.Lord, 9, 0, 1.3f, Fall()));
            await Sheet("b18-laune", 1.05f, 160, (Kind.Settler, 1, 0, 9, (a, t) => { a.Mood = 1; }), (Kind.Settler, 2, 0, 9, (a, t) => { a.Mood = -1; }), (Kind.Settler, 3, 0, .6f, (a, t) => { Walk(1.09f)(a, t); a.Loaded = true; a.Job = Models.Job.Scythe; }), (Kind.Settler, 4, 0, .6f, (a, t) => { Walk(1.09f)(a, t); a.Bare = true; }), (Kind.Settler, 5, 0, 9, (a, t) => { a.Bare = true; }));
            Check(broken == 0, "alle Knochenlagen gültig");
        }
    }
}
