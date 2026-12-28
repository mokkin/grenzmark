using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>
    /// Abschnitt „anlauf“: Wie lange dauert der Start, und bleibt danach das erste Bild der Partie flüssig? Ins Gewicht fällt das vor allem unter Windows, wo mancher Rechner über Direct3D zeichnet und lange an den Shadern übersetzt.
    /// Mit SHADER=ORDNER vergleicht er stattdessen Fassungen eines Shaders von der Festplatte.
    /// </summary>
    sealed partial class SelfTest
    {
        async Task Compiling(float cx)
        {
            GD.Print($"  Info: {RenderingServer.GetVideoAdapterName()}, {RenderingServer.GetVideoAdapterApiVersion()}"); GD.Print("  Info: Oberflächen " + Fabrics.Took); void Jit(string when) => GD.Print($"  Info: .NET bis {when}: {System.Runtime.JitInfo.GetCompiledMethodCount()} Methoden übersetzt in {System.Runtime.JitInfo.GetCompilationTime().TotalSeconds:0.0} s, davon im Hauptfaden {System.Runtime.JitInfo.GetCompilationTime(true).TotalSeconds:0.0} s; Rechenzeit {System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds:0.0} s"); Jit("zum Titel");
            if (OS.GetEnvironment("SHADER") is { Length: > 0 } root) { await Versions(root); return; }
            float sum = 0; foreach (var (what, sec) in Prelude.Told) { sum += sec; if (sec > .15f) GD.Print($"  Info: {sec,6:0.00} s  {what}"); } GD.Print($"  Info: Vorspiel zusammen {sum:0.0} s in {Prelude.Told.Count} Bildern");
            if (Options.Shadows)
            {
                lazy = false; RenderingServer.RenderLoopEnabled = true; Options.Shadows = false; Options.Apply(); await Frames(3); Check(App.I.Sun.ShadowEnabled && App.I.Prelude != null, "Schatten ausgeschaltet: Sie bleiben, bis die Grafik dafür vorbereitet ist"); await Shot("01-umschalten", 2); ulong t = Time.GetTicksUsec();
                Check(await Until(() => App.I.Prelude == null, 60) && !App.I.Sun.ShadowEnabled, $"dann gehen sie aus ({Sec(t):0.0} s)"); Options.Shadows = true; Options.Apply(); Check(App.I.Sun.ShadowEnabled && App.I.Prelude == null, "Wieder eingeschaltet: sofort"); lazy = true; RenderingServer.RenderLoopEnabled = false;
            }
            var before = Stored(); await Start(cx); for (int i = 0; i < 6; i++) { ulong t = Time.GetTicksUsec(); await Frames(1); if (Sec(t) > .05f) GD.Print($"  Info: Schritt {i} ohne Zeichnen {Sec(t):0.00} s"); } foreach (string which in new[] { "erstes", "zweites" }) { ulong t = Time.GetTicksUsec(); await Shot("anlauf", 1); GD.Print($"  Info: {which} Bild der Partie {Sec(t):0.0} s"); }
            Jit("zum zweiten Bild"); var fresh = Stored(); GD.Print($"  Info: {before.Count} Fassungen nach dem Vorspiel, {fresh.Count} nach dem ersten Bild der Partie"); fresh.ExceptWith(before); Check(fresh.Count == 0, "Die Partie braucht keine Fassung, die das Vorspiel nicht schon übersetzt hat" + (fresh.Count == 0 ? "" : ": " + string.Join(", ", fresh)));
        }
        /// <summary>Welche Fassungen der Zeichenprogramme im Speicher auf der Platte liegen: Programm, Variante und Kennzahl.</summary>
        static System.Collections.Generic.SortedSet<string> Stored()
        {
            var set = new System.Collections.Generic.SortedSet<string>(); string root = OS.GetUserDataDir() + "/shader_cache"; if (!System.IO.Directory.Exists(root)) return set;
            foreach (string f in System.IO.Directory.GetFiles(root, "*.cache", System.IO.SearchOption.AllDirectories))
            {
                if (!f.Contains("SceneShader")) continue; using var r = new System.IO.BinaryReader(System.IO.File.OpenRead(f)); r.ReadUInt64(); uint n = r.ReadUInt32();
                for (uint i = 0; i < n; i++) for (uint m = r.ReadUInt32(); m > 0; m--) { ulong key = r.ReadUInt64(); uint size = r.ReadUInt32(); if (size == 0) continue; r.BaseStream.Seek(size + 4, System.IO.SeekOrigin.Current); set.Add($"{System.IO.Path.GetFileName(f)[..8]} {i}/{key:x}"); }
            }
            return set;
        }
        /// <summary>Je Unterordner eine vollständige Sammlung der Shader; gezeichnet werden die aus NUR (sonst lit) auf einer winzigen Bühne, erst ohne Licht, dann mit Licht, dann mit Schatten.</summary>
        async Task Versions(string root)
        {
            RenderingServer.RenderLoopEnabled = false; var vp = new SubViewport { Size = new Vector2I(64, 64), OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = GetViewport().Msaa3D }; AddChild(vp);
            var cam = new Camera3D { Position = new Vector3(0, 3, 3), Current = true }; vp.AddChild(cam); cam.LookAt(Vector3.Zero); var sun = new DirectionalLight3D { Rotation = new Vector3(-1, .4f, 0), DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal }; vp.AddChild(sun); vp.AddChild(new WorldEnvironment { Environment = (Godot.Environment)App.I.Env.Duplicate() });
            var one = new MeshInstance3D { Mesh = ModelCache.Get(Sim.Kind.Settler, 0, Sim.Faction.Boehmen, 0).Meshes[0], Visible = false }; vp.AddChild(one); float Draw() { ulong t = Time.GetTicksUsec(); RenderingServer.ForceDraw(false); vp.GetTexture().GetImage(); return Sec(t); }
            async Task Show(string name, string code)
            {
                ulong t = Time.GetTicksUsec(); var m = new ShaderMaterial { Shader = new Shader { Code = code } }; Fabrics.Give(m); float load = Sec(t); one.MaterialOverride = m; one.Visible = true; sun.Visible = sun.ShadowEnabled = false; await Frames(1); float a = Draw(); sun.Visible = true; await Frames(1); float b = Draw(); sun.ShadowEnabled = true; await Frames(1); float c = Draw(), d = Draw(); one.Visible = false;
                GD.Print($"  Info: {name,-26}{load + a + b + c - 3 * d,6:0.00} s: laden {load:0.00}, ohne Licht {a:0.00}, Licht {b:0.00}, Schatten {c:0.00}, danach {d:0.00}");
            }
            await Frames(2); Draw(); await Show("leerer Shader", "shader_type spatial; void fragment() { ALBEDO = COLOR.rgb; }"); var dirs = System.IO.Directory.GetDirectories(root); System.Array.Sort(dirs, System.StringComparer.Ordinal);
            foreach (string d in dirs) foreach (string n in wanted ?? new[] { "lit" }) { string Text(string file) => System.IO.File.ReadAllText(System.IO.Path.Combine(d, file)); string code = Text(n + ".gdshader"); for (int i = 0; i < 3; i++) code = Regex.Replace(code, "#include \"([a-z.]+)\"", x => Text(x.Groups[1].Value)); await Show(System.IO.Path.GetFileName(d) + " " + n, code); }
        }
        static float Sec(ulong since) => (Time.GetTicksUsec() - since) / 1e6f;
    }
}
