using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;

namespace Grenzmark.Game
{
    /// <summary>
    /// Vorspiel: Die Grafikkarte benutzt jedes Zeichenprogramm einmal auf einer winzigen, unsichtbaren Bühne, je Bild eines, während der Fortschritt zu sehen ist. Beim allerersten Mal übersetzt sie es dabei.
    /// Das dauert, vor allem unter Windows ohne passendes OpenGL; ohne Vorspiel stünde dafür das erste Bild der Partie still, und im Netz gälte der Rechner so lange als verschwunden.
    /// Danach liegen die Programme auf der Platte, und alles ist in einem Augenblick vorbei. Schatten brauchen eigene Fassungen; schaltet sie jemand um, läuft es noch einmal.
    /// </summary>
    sealed partial class Prelude : Node
    {
        public readonly bool Shadows;
        /// <summary>Wie weit es ist, von 0 bis 1.</summary>
        public float Share => .5f * done / Math.Max(1, all) + .5f * Fabrics.Share;
        /// <summary>Übersetzt die Karte gerade zum ersten Mal?</summary>
        public bool Slow { get; private set; }
        /// <summary>Was es gekostet hat, für Messungen.</summary>
        public static readonly List<(string what, float sec)> Told = new List<(string, float)>();
        static readonly bool[] played = new bool[2]; public static bool Played(bool shadows) => played[shadows ? 1 : 0];
        // Was einmal geladen ist, bleibt: Gibt der Letzte ein Programm frei, muss es neu übersetzt werden
        static readonly List<Material> kept = new List<Material>(); public static void Clear() { kept.Clear(); Util.Forget(); }

        readonly Queue<(string what, Func<Node> make)> acts = new Queue<(string, Func<Node>)>(); readonly List<Node> shown = new List<Node>(); SubViewport stage, easel; int seen, done, all, pace = 1, drawn; ulong since; float calm = 9; string act = "Fenster"; const string Idle = "Warten auf die Oberflächen";

        public Prelude(bool shadows) { Shadows = shadows; }
        public override void _Ready()
        {
            // Dieselbe Sonne und derselbe Himmel wie in der Partie, sonst entstünden andere Fassungen
            stage = new SubViewport { Size = new Vector2I(64, 64), OwnWorld3D = true, Msaa3D = GetViewport().Msaa3D, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; AddChild(stage); View(stage, 6); stage.AddChild(new WorldEnvironment { Environment = App.I.Env }); var sun = (DirectionalLight3D)App.I.Sun.Duplicate(); sun.ShadowEnabled = Shadows; sun.DirectionalShadowMaxDistance = 20; stage.AddChild(sun);
            easel = new SubViewport { Size = new Vector2I(64, 64), OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; AddChild(easel); View(easel, 6); Icons.Studio(easel, .5f);
            var cube = Util.ToMesh(new MeshData().Box(1, 1, 1, new Rgb(0x808080, Mat.Plain)));
            Material Raw(string name, bool through) { var m = new ShaderMaterial { Shader = Util.Shade(name, through) }; kept.Add(m); return m; }
            GeometryInstance3D Put(Material m, bool many, bool cast)
            {
                GeometryInstance3D g; if (many) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = cube, InstanceCount = 1 }; mm.SetInstanceTransform(0, Transform3D.Identity); g = new MultiMeshInstance3D { Multimesh = mm }; } else g = new MeshInstance3D { Mesh = cube };
                g.MaterialOverride = m; if (!cast) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; return g;
            }
            void Play(string what, Func<Material> make, bool one, bool many, bool cast = false, bool icon = false)
            {
                Material m = null; Material M() => m ??= make();
                foreach (bool l in new[] { false, true }) if (l ? many : one) { string how = what + (l ? ", viele" : ", einzeln"); acts.Enqueue((how, () => On(stage, Put(M(), l, false)))); if (cast && Shadows) acts.Enqueue((how + " mit Schatten", () => On(stage, Put(M(), l, true)))); } if (icon) acts.Enqueue((what + ", Symbol", () => On(easel, Put(M(), false, false))));
            }
            void Shader_(string name, bool one, bool many, bool cast = false, bool icon = false, bool through = false) => Play(name + (through ? " (durchscheinend)" : ""), () => Raw(name, through), one, many, cast, icon);
            acts.Enqueue(("leere Bühne", () => null));
            Shader_("lit", true, true, true, true); Shader_("foliage", true, true, true, true); Shader_("terrain", true, false, true); Shader_("grass", false, true); Shader_("figure", false, true, true); Shader_("site", true, false, true); Shader_("water", true, false); Shader_("wake", true, false); Shader_("fish", false, true); Shader_("flame", true, false, false, true);
            foreach (bool through in new[] { false, true }) { Shader_("trail", true, false, through: through); Shader_("zone", true, false, through: through); } Shader_("flare", true, false);
            Play("Markierungen", () => { var m = Util.Overlay(Colors.White); kept.Add(m); return m; }, true, true); foreach (bool glow in new[] { false, true }) Play(glow ? "Funken" : "Rauch", () => WorldView.Puff(glow), false, true); all = acts.Count;
        }
        static void View(SubViewport vp, float far) { var cam = new Camera3D { Position = new Vector3(0, far * .7f, far * .7f), Current = true }; vp.AddChild(cam); cam.LookAt(Vector3.Zero); }
        static Node On(SubViewport vp, Node n) { vp.AddChild(n); return n; }

        /// <summary>Rückt um ein Bild weiter; wahr, wenn alles gezeichnet ist und die Oberflächen bereitliegen.</summary>
        public bool Step()
        {
            // Ist das Fenster verkleinert, wird nichts gezeichnet, also auch nichts übersetzt
            if (RenderingServer.RenderLoopEnabled && Engine.GetFramesDrawn() == drawn) return false; drawn = Engine.GetFramesDrawn();
            ulong now = Time.GetTicksUsec(); float took = since == 0 ? 0 : (now - since) / 1e6f; since = now; if (seen > 1 && act != Idle) Told.Add((act, took)); foreach (var n in shown) n.QueueFree(); shown.Clear();
            // Die ersten Bilder zeigen nur den Fortschritt und messen dabei, wie schnell dieser Rechner ohne besondere Arbeit zeichnet
            if (++seen < 4) { if (seen > 2) calm = took; act = "Fenster"; return false; }
            calm = Mathf.Min(calm, took); bool brisk = took < calm * 1.5f + .03f; pace = brisk && done > 1 ? Math.Min(pace * 2, 8) : 1; if (took > calm + .4f && done > 0 && !act.StartsWith("Oberfl")) Slow = true;
            if (acts.Count > 0)
            {
                act = ""; for (int i = 0; i < pace && acts.Count > 0; i++) { var (what, make) = acts.Dequeue(); act += (act == "" ? "" : "; ") + what; if (make() is Node n) shown.Add(n); done++; } return false;
            }
            if (Fabrics.Ready) { if (act.StartsWith("Oberfl")) { played[Shadows ? 1 : 0] = true; return true; } act = "Oberflächen hochladen"; Fabrics.Load(); return false; }
            act = Idle; return false;
        }
    }
}
