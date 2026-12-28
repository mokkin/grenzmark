using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>
    /// Abschnitt „anlauf“: Wie lange übersetzt die Grafikkarte an jedem Shader? Jedes Material wird auf einer winzigen Bühne zum ersten Mal gezeichnet, dann einmal ohne einzelne Bausteine.
    /// Ins Gewicht fällt das vor allem unter Windows, wo mancher Rechner über Direct3D zeichnet.
    /// </summary>
    sealed partial class SelfTest
    {
        async Task Compiling(float cx)
        {
            GD.Print($"  Info: {RenderingServer.GetVideoAdapterName()}, {RenderingServer.GetVideoAdapterApiVersion()}"); RenderingServer.RenderLoopEnabled = false;
            ulong t0 = Time.GetTicksUsec(); Util.Shaded("lit"); GD.Print($"  Info: Oberflächen bereit nach {Sec(t0):0.00} s Warten; {Fabrics.Took}");
            var vp = new SubViewport { Size = new Vector2I(64, 64), OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = GetViewport().Msaa3D }; AddChild(vp);
            var cam = new Camera3D { Position = new Vector3(0, 3, 3), Current = true }; vp.AddChild(cam); cam.LookAt(Vector3.Zero); var sun = new DirectionalLight3D { Rotation = new Vector3(-1, .4f, 0) }; vp.AddChild(sun); vp.AddChild(new WorldEnvironment { Environment = (Godot.Environment)App.I.Env.Duplicate() });
            var mesh = ModelCache.Get(Sim.Kind.Settler, 0, Sim.Faction.Boehmen, 0).Meshes[0]; var one = new MeshInstance3D { Mesh = mesh, Visible = false }; vp.AddChild(one);
            var many = new MultiMeshInstance3D { Visible = false, Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = 2 } }; for (int i = 0; i < 2; i++) many.Multimesh.SetInstanceTransform(i, Transform3D.Identity); vp.AddChild(many);
            float Draw() { ulong t = Time.GetTicksUsec(); RenderingServer.ForceDraw(false); vp.GetTexture().GetImage(); return Sec(t); }
            await Frames(2); GD.Print($"  Info: leere Bühne {Draw():0.00} s, noch einmal {Draw():0.00} s"); float all = 0;
            async Task Show(string name, Material m, bool brief = false)
            {
                string s = ""; float sum = 0; foreach (GeometryInstance3D g in brief ? new GeometryInstance3D[] { one } : new GeometryInstance3D[] { one, many })
                {
                    g.MaterialOverride = m; g.Visible = true; sun.Visible = sun.ShadowEnabled = false; await Frames(1); float a = Draw(); sun.Visible = true; await Frames(1); float b = Draw(); sun.ShadowEnabled = true; await Frames(1); float c = Draw(), d = Draw(); g.Visible = false;
                    s += $"{(g == one ? "  einzeln" : "  viele")} ohne Licht {a:0.00}, Licht {b:0.00}, Schatten {c:0.00}, danach {d:0.00}"; sum += a + b + c - 3 * d;
                }
                all += sum; GD.Print($"  Info: {name,-26}{sum,6:0.00} s:{s}");
            }
            await Show("leerer Shader", new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial; void fragment() { ALBEDO = COLOR.rgb; }" } }); all = 0;
            foreach (string n in new[] { "lit", "figure", "foliage", "site", "terrain", "grass", "water", "flame", "wake", "fish" }) await Show(n, Util.Shaded(n)); GD.Print($"  Info: zusammen {all:0.0} s");

            // Was kostet welcher Baustein? Dieselben Shader ohne ihn
            Material Less(string name, params (string from, string to)[] cuts)
            {
                string code = GD.Load<Shader>($"res://shaders/{name}.gdshader").Code; for (int i = 0; i < 3; i++) code = Regex.Replace(code, "#include \"([a-z.]+)\"", x => GD.Load<ShaderInclude>("res://shaders/" + x.Groups[1].Value).Code);
                foreach (var (from, to) in cuts) { if (!code.Contains(from)) GD.Print($"  FEHLER  {name}: „{from}“ kommt nicht vor"); code = code.Replace(from, to); }
                var m = new ShaderMaterial { Shader = new Shader { Code = code } }; m.SetShaderParameter("detail", Util.Detail); Fabrics.Give(m); return m;
            }
            var pane = ("else if (id == PANE)", "else if (false)"); var water = ("else if (id == WATER)", "else if (false)"); var silver = ("if (id == SILVER) {", "if (false) {"); var folds = ("#define FOLDS", ""); var glow = ("if (id == GLOW)", "if (false)");
            var moss = ("if (id >= THATCH && id < PLANKS || id == SHAKE || id == CLAY) {", "if (false) {"); var flag = ("if (id == FLAG)", "if (false)"); var tables = ("vec3(uv * SCALE[id], LAYER[id])", "vec3(uv, float(id))"); var clouds = ("c *= clouds(world, TIME);", "");
            await Show("lit, ganz", Less("lit"), true); await Show("lit ohne Fenster", Less("lit", pane), true); await Show("lit ohne Wasser", Less("lit", water), true); await Show("lit ohne Silber", Less("lit", silver), true); await Show("lit ohne Falten", Less("lit", folds), true); await Show("lit ohne Moos", Less("lit", moss), true);
            await Show("lit ohne Fahnen", Less("lit", flag), true); await Show("lit ohne Tabellen", Less("lit", tables), true); await Show("lit ohne Wolken", Less("lit", clouds), true); await Show("lit ohne F, W, S", Less("lit", pane, water, silver), true); await Show("lit ohne alles", Less("lit", pane, water, silver, folds, moss, flag, glow, clouds), true);
            await Show("terrain, eine Lage", Less("terrain", ("if (lean > 0.01)", "if (false)"), ("if (w.y > 0.02)", "if (false)"), ("if (wood > 0.02)", "if (false)"), ("if (beach > 0.01 || bank * sea > 0.01)", "if (false)"), ("if (bank * (1.0 - sea) > 0.01)", "if (false)"), ("if (stones > 0.01)", "if (false)")), true);

            // Zum Vergleich: das erste Bild einer echten Partie, nachdem die Bühne schon alles einmal gezeichnet hat
            vp.QueueFree(); await Start(cx); ulong t1 = Time.GetTicksUsec(); await Shot("anlauf", 1); GD.Print($"  Info: erstes Bild der Partie {Sec(t1):0.0} s"); t1 = Time.GetTicksUsec(); await Shot("anlauf", 1); GD.Print($"  Info: zweites Bild {Sec(t1):0.0} s"); Check(true, "Messung beendet");
        }
        static float Sec(ulong since) => (Time.GetTicksUsec() - since) / 1e6f;
    }
}
