using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;

namespace Grenzmark.Game
{
    /// <summary>
    /// Oberflächen aus echten Aufnahmen (Ordner „stoffe“, entstanden in „Werkstatt“). Jede Lage besteht aus zwei Dateien: Farbe und Form.
    /// Beim Start werden sie entpackt und in ein Blockformat der Grafikkarte gebracht.
    /// </summary>
    static class Fabrics
    {
        /// <summary>Lagen in fester Reihenfolge; die Nummern stehen auch in common.gdshaderinc.</summary>
        public static readonly string[] Names = { "wiese", "trift", "erde", "hof", "wald", "matsch", "sand", "kiesel", "dach", "schindel", "ziegel", "bretter", "balken", "mauer", "quader", "putz", "stroh", "borke", "kiefer", "birke", "fels", "silber", "geflecht", "leinen", "wolle", "wams", "leder", "kette", "stahl", "haut", "haar", "fell", "vlies", "eiche", "buche", "birkenlaub", "ahorn", "fichte", "kiefernadeln", "strauch", "halme", "kraut", "findling", "leute0", "leute1", "leute2", "tiere0", "tiere1", "tiere2", "tiere3", "feldfrucht" };
        /// <summary>In diesen Lagen steckt im vierten Kanal die Deckkraft von Laub.</summary>
        static bool Leafy(int i) => i >= 33 && i <= 41 || i == 50;
        const int N = 1024;
        static Texture2DArray hue, form, detail; static Task work; static Image[] hues, forms, grains; static int unpacked;

        /// <summary>Wie viel schon entpackt ist, von 0 bis 1.</summary>
        public static float Share => unpacked / (Names.Length + 1f);
        /// <summary>Alles entpackt? Ein Fehler dabei fällt auf, sobald die Bilder gebraucht werden.</summary>
        public static bool Ready => work != null && work.IsCompleted;
        /// <summary>Rechnet etwas im Hintergrund, aber erst nach dem Entpacken: Darauf wartet der Spieler, auf alles andere nicht.</summary>
        public static Task Later(System.Action what) { Prepare(); return work.ContinueWith(_ => what(), TaskContinuationOptions.LongRunning); }

        /// <summary>Wie lange Entpacken und Hochladen gedauert haben, für Messungen.</summary>
        public static string Took = "";
        /// <summary>Beginnt im Hintergrund mit dem Entpacken.</summary>
        public static void Prepare() { if (work == null) { bool five = RenderingServer.HasOsFeature("rgtc") && RenderingServer.GetCurrentRenderingDriverName() == "opengl3", three = RenderingServer.HasOsFeature("s3tc"); work = Task.Run(() => Unpack(three, five)); } }
        /// <param name="three">Kennt die Grafikkarte die Blockformate BC1 bis BC3?</param>
        /// <param name="five">Und BC5 in Bildstapeln? Über Direct3D nimmt Godot sie nicht an; dann kommen die Neigungen gleich ungepackt hin, sonst täte es das beim Hochladen und ließe so lange das Bild stehen.</param>
        static void Unpack(bool three, bool five)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); long reading = 0, packing = 0; static long Tick() => System.Diagnostics.Stopwatch.GetTimestamp();
            Shapes.Open = name => FileAccess.GetFileAsBytes($"res://formen/{name}.netz");
            hues = new Image[Names.Length]; forms = new Image[Names.Length];
            // Dazu kommen im Code erzeugte Lagen: Rauschen und Wasser
            var noise = Task.Run(() => { var px = Textures.All(); var l = new Image[px.Length]; for (int i = 0; i < l.Length; i++) { l[i] = Image.CreateFromData(Textures.Size, Textures.Size, false, Image.Format.Rgba8, px[i]); l[i].GenerateMipmaps(); } grains = l; System.Threading.Interlocked.Increment(ref unpacked); });
            Parallel.For(0, Names.Length, i =>
            {
                long t0 = Tick(); byte[] rgb = Read(i, "farbe", Image.Format.Rgb8), all = Read(i, "form", Image.Format.L8); long t1 = Tick(); byte[] Part(int k) { var p = new byte[N * N]; System.Array.Copy(all, k * N * N, p, 0, p.Length); return p; }
                var c = Image.CreateFromData(N, N, true, Image.Format.Dxt5, Blocks.Color(rgb, Part(2), N, Leafy(i) ? 105 : 0)); var f = Image.CreateFromData(N, N, true, Image.Format.RgtcRg, Blocks.Pair(Part(0), Part(1), N, Leafy(i))); if (!three) c.Decompress(); if (!five) f.Decompress(); hues[i] = c; forms[i] = f;
                System.Threading.Interlocked.Add(ref reading, t1 - t0); System.Threading.Interlocked.Add(ref packing, Tick() - t1); System.Threading.Interlocked.Increment(ref unpacked);
            });
            noise.Wait();
            Took = $"entpackt in {clock.ElapsedMilliseconds} ms (über alle Kerne {reading * 1000 / System.Diagnostics.Stopwatch.Frequency} ms Lesen, {packing * 1000 / System.Diagnostics.Stopwatch.Frequency} ms Packen{(three ? "" : ", ohne BC3")}{(five ? "" : ", ohne BC5")})";
        }
        static byte[] Read(int i, string kind, Image.Format f)
        {
            var im = new Image(); im.LoadWebpFromBuffer(FileAccess.GetFileAsBytes($"res://stoffe/{i:00}-{Names[i]}.{kind}")); if (im.GetFormat() != f) im.Convert(f); return im.GetData();
        }
        /// <summary>Das Bild, das beim Start steht. Aufgenommen im Spiel, siehe SelfTest.Portraits.</summary>
        public static Image Title() { var im = new Image(); im.LoadWebpFromBuffer(FileAccess.GetFileAsBytes("res://stoffe/titel.farbe")); return im; }
        /// <summary>Bringt alle Bildstapel auf die Grafikkarte; wartet, falls noch entpackt wird.</summary>
        public static void Load()
        {
            if (hue != null) return; Prepare(); work.Wait(); var clock = System.Diagnostics.Stopwatch.StartNew(); Texture2DArray Stack(Image[] l) { var t = new Texture2DArray(); t.CreateFromImages(new Godot.Collections.Array<Image>(l)); return t; }
            detail = Stack(grains); hue = Stack(hues); Took += $", Farben hochgeladen in {clock.ElapsedMilliseconds} ms"; clock.Restart(); form = Stack(forms); Took += $", Neigungen in {clock.ElapsedMilliseconds} ms"; hues = forms = grains = null;
        }
        /// <summary>Gibt einem Material alle Bildstapel.</summary>
        public static void Give(ShaderMaterial m) { Load(); m.SetShaderParameter("detail", detail); m.SetShaderParameter("hue", hue); m.SetShaderParameter("form", form); }
        /// <summary>Eine Lage als Bild in der angegebenen mittleren Farbe, etwa Holz für die Tafeln der Oberfläche.</summary>
        public static Image Picture(string name, Color mean)
        {
            int i = System.Array.IndexOf(Names, name); var px = Read(i, "farbe", Image.Format.Rgb8); var m = mean.SrgbToLinear(); var table = new byte[3][];
            for (int c = 0; c < 3; c++) { table[c] = new byte[256]; for (int v = 0; v < 256; v++) { float l = v / 255f * (v / 255f) * 4 * (c == 0 ? m.R : c == 1 ? m.G : m.B); table[c][v] = (byte)(Mathf.Clamp(new Color(l, l, l).LinearToSrgb().R, 0, 1) * 255 + .5f); } }
            for (int k = 0; k < px.Length; k++) px[k] = table[k % 3][px[k]]; return Image.CreateFromData(N, N, false, Image.Format.Rgb8, px);
        }
    }
}
