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
        static Texture2DArray hue, form; static Task work; static Image[] hues, forms;

        /// <summary>Wie lange Entpacken und Hochladen gedauert haben, für Messungen.</summary>
        public static string Took = "";
        /// <summary>Beginnt im Hintergrund mit dem Entpacken.</summary>
        public static void Prepare() => work ??= Task.Run(() =>
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Shapes.Open = name => FileAccess.GetFileAsBytes($"res://formen/{name}.netz");
            hues = new Image[Names.Length]; forms = new Image[Names.Length];
            Parallel.For(0, Names.Length, i =>
            {
                byte[] rgb = Read(i, "farbe", Image.Format.Rgb8), all = Read(i, "form", Image.Format.L8); byte[] Part(int k) { var p = new byte[N * N]; System.Array.Copy(all, k * N * N, p, 0, p.Length); return p; }
                hues[i] = Image.CreateFromData(N, N, true, Image.Format.Dxt5, Blocks.Color(rgb, Part(2), N, Leafy(i) ? 105 : 0)); forms[i] = Image.CreateFromData(N, N, true, Image.Format.RgtcRg, Blocks.Pair(Part(0), Part(1), N, Leafy(i)));
            });
            Took = $"entpackt in {clock.ElapsedMilliseconds} ms";
        });
        static byte[] Read(int i, string kind, Image.Format f)
        {
            var im = new Image(); im.LoadWebpFromBuffer(FileAccess.GetFileAsBytes($"res://stoffe/{i:00}-{Names[i]}.{kind}")); if (im.GetFormat() != f) im.Convert(f); return im.GetData();
        }
        /// <summary>Gibt einem Material beide Bildstapel.</summary>
        public static void Give(ShaderMaterial m)
        {
            if (hue == null)
            {
                Prepare(); work.Wait(); var clock = System.Diagnostics.Stopwatch.StartNew(); hue = new Texture2DArray(); hue.CreateFromImages(new Godot.Collections.Array<Image>(hues)); Took += $", Farben hochgeladen in {clock.ElapsedMilliseconds} ms"; clock.Restart(); form = new Texture2DArray(); form.CreateFromImages(new Godot.Collections.Array<Image>(forms)); Took += $", Neigungen in {clock.ElapsedMilliseconds} ms"; hues = forms = null;
            }
            m.SetShaderParameter("hue", hue); m.SetShaderParameter("form", form);
        }
        /// <summary>Eine Lage als Bild in der angegebenen mittleren Farbe, etwa Holz für die Tafeln der Oberfläche.</summary>
        public static Image Picture(string name, Color mean)
        {
            int i = System.Array.IndexOf(Names, name); var px = Read(i, "farbe", Image.Format.Rgb8); var m = mean.SrgbToLinear(); var table = new byte[3][];
            for (int c = 0; c < 3; c++) { table[c] = new byte[256]; for (int v = 0; v < 256; v++) { float l = v / 255f * (v / 255f) * 4 * (c == 0 ? m.R : c == 1 ? m.G : m.B); table[c][v] = (byte)(Mathf.Clamp(new Color(l, l, l).LinearToSrgb().R, 0, 1) * 255 + .5f); } }
            for (int k = 0; k < px.Length; k++) px[k] = table[k % 3][px[k]]; return Image.CreateFromData(N, N, false, Image.Format.Rgb8, px);
        }
    }
}
