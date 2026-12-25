namespace Grenzmark.Sim
{
    /// <summary>
    /// Spielstärke eines Computergegners, je Platz wählbar. Bis "schwer" gelten für ihn dieselben Regeln wie für Menschen;
    /// nur "meisterlich" bekommt einen offen ausgewiesenen Zuschlag beim Sammeln.
    /// </summary>
    public sealed class Skill
    {
        /// <summary>Ticks zwischen zwei Überlegungen, angestrebte Siedler, gleichzeitige Baustellen, Markthallen.</summary>
        public int Interval, Workers, Sites, Halls = 1;
        /// <summary>Größtes Heer; frühester Angriff in Minuten; Größe der ersten Welle und Zuwachs je Welle.</summary>
        public int Army, Calm, Wave, Growth;
        /// <summary>Höchste Epoche, Türme, Ausbildungsstätten je Art.</summary>
        public int Era = 3, Towers, Camps = 1;
        /// <summary>Burgbau: 0 keiner, 1 Palisade mit Toren, 2 Steinmauer mit Bastion, Treppen und Feuerkörben; Schützen, die darauf Wache halten.</summary>
        public int Castle, Guards;
        /// <summary>Belagerungstürme gegen ummauerte Gegner; dazu ein Mineur mehr.</summary>
        public int Storm;
        /// <summary>Versorgung: 0 nur Felder, 1 Brot, 2 Brot und Bier.</summary>
        public int Larder;
        /// <summary>Seekarten: Fischerkähne, Kriegsschiffe (auf Inseln; sonst halb so viele) und Lastkähne für Überfahrten.</summary>
        public int Boats = 3, Fleet = 2, Ferries;
        /// <summary>Zuschlag beim Abliefern in Prozent.</summary>
        public int Bonus;
        /// <summary>Greift nie an und beansprucht keine Marksteine; forscht; wählt Truppen passend zum Gegner und weicht einer Übermacht aus.</summary>
        public bool Peaceful, Learns, Clever;

        public const int Count = 5, Normal = 2;
        public static readonly string[] Names = { "friedlich", "leicht", "mittel", "schwer", "meisterlich" };
        public static readonly string[] Infos =
        {
            "Friedlich: greift nie an und lässt die Marksteine frei, verteidigt aber seine Siedlung.",
            "Leicht: wächst langsam, forscht kaum und zieht frühestens nach 14 Minuten mit wenigen Leuten aus.",
            "Mittel: solide Wirtschaft, zieht frühestens nach 9 Minuten aus, danach mit immer mehr Truppen. Umzäunt sein Dorf mit einer Palisade.",
            "Schwer: wächst schnell, wählt passende Truppen, kommt ab Minute 6, baut eine Burgmauer und stürmt deine mit Turm und Mineuren.",
            "Meisterlich: wie schwer, dazu schneller, mit zweiter Markthalle und 20 % mehr Ertrag beim Sammeln."
        };
        static readonly Skill[] all =
        {
            new Skill { Interval = 60, Workers = 18, Sites = 1, Army = 10, Era = 2, Peaceful = true },
            new Skill { Interval = 60, Workers = 18, Sites = 1, Army = 16, Era = 2, Calm = 14, Wave = 5, Growth = 2, Towers = 1, Ferries = 1 },
            new Skill { Interval = 30, Workers = 28, Sites = 2, Army = 40, Calm = 9, Wave = 8, Growth = 3, Towers = 2, Castle = 1, Larder = 1, Boats = 5, Fleet = 5, Ferries = 2, Learns = true },
            new Skill { Interval = 15, Workers = 44, Sites = 3, Army = 70, Calm = 6, Wave = 10, Growth = 4, Towers = 3, Castle = 2, Guards = 4, Storm = 1, Camps = 2, Larder = 2, Boats = 8, Fleet = 9, Ferries = 3, Learns = true, Clever = true },
            new Skill { Interval = 10, Workers = 56, Sites = 4, Army = 80, Calm = 5, Wave = 10, Growth = 5, Towers = 4, Castle = 2, Guards = 8, Storm = 2, Camps = 3, Halls = 2, Larder = 2, Boats = 10, Fleet = 13, Ferries = 4, Bonus = 20, Learns = true, Clever = true }
        };
        public static Skill Of(int level) => all[level < 0 ? 0 : level >= Count ? Count - 1 : level];
    }
}
