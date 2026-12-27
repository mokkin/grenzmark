namespace Grenzmark.Art
{
    /// <summary>
    /// Die Musik des Spiels. Die Stücke sind mit Aufnahmen echter Instrumente eingespielt und liegen als fertige Dateien im Ordner "musik";
    /// Noten, Besetzung und das Werkzeug dazu stehen im Ordner "Kapelle".
    /// </summary>
    public static class Songs
    {
        public enum Mood { Title, Day, Night, Battle, Sea, Win, Lose, Folk }
        public static readonly (string name, Mood mood, string file)[] List =
        {
            ("Am Grenzstein", Mood.Title, "am-grenzstein"), ("Morgen in der Mark", Mood.Day, "morgen-in-der-mark"), ("Markttag", Mood.Day, "markttag"), ("Alte Wälder", Mood.Day, "alte-waelder"),
            ("Abendfeuer", Mood.Night, "abendfeuer"), ("Schilde", Mood.Battle, "schilde"), ("Der lange Weg", Mood.Day, "der-lange-weg"), ("Mondwacht", Mood.Night, "mondwacht"), ("Salzwind", Mood.Sea, "salzwind"),
            ("Trotto", Mood.Day, "trotto"), ("Stella splendens", Mood.Night, "stella-splendens"), ("L’homme armé", Mood.Battle, "lhomme-arme"), ("Sieg", Mood.Win, "sieg"), ("Niederlage", Mood.Lose, "niederlage"),
            ("Ut queant laxis", Mood.Folk, "ut-queant-laxis"), ("Drømte mig en drøm", Mood.Folk, "droemte-mig-en-droem"), ("Marsch der Janitscharen", Mood.Folk, "marsch-der-janitscharen"),
        };
        /// <summary>Mit welchem Stück ein Volk seine Partie beginnt, in der Reihenfolge der Völker. Stücke mit Mood.Folk hört nur das Volk, bei dem sie hier stehen.</summary>
        public static readonly int[] Anthems = { 2, 1, 6, 9, 3, 8, 14, 15, 16 };
        /// <summary>Wann das Stück eines Volkes außer am Tag noch passt: Hymnus und Traumlied in der Nacht, der Marsch der Janitscharen im Kampf.</summary>
        public static Mood Second(int id) => id == 16 ? Mood.Battle : Mood.Night;
        /// <summary>Kurze Signale, ebenfalls eingespielt: Anlass, Dateiname ohne Nummer, Zahl der Fassungen.</summary>
        public static readonly (Sfx tone, string file, int takes)[] Calls =
        {
            (Sfx.Order, "befehl", 5), (Sfx.Chat, "nachricht", 1), (Sfx.Built, "gebaut", 3), (Sfx.Ready, "bereit", 4), (Sfx.Research, "forschung", 2),
            (Sfx.Alarm, "alarm", 2), (Sfx.Capture, "eroberung", 2), (Sfx.Gloom, "sorge", 2), (Sfx.Bell, "glocke", 2),
            (Sfx.Horn, "kriegshorn", 2), (Sfx.Fanfare, "fanfare", 2),
        };
        public static string Path(int id) => "res://musik/" + List[id].file + ".ogg";
        public static string Path(string call, int take) => $"res://musik/signale/{call}-{take + 1}.ogg";
    }
}
