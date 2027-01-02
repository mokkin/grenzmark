using System.Collections.Generic;

namespace Grenzmark.Sim
{
    public enum Order : byte
    {
        Idle, Move, AttackMove, Attack, Gather, Return, Build, Heal,
        /// <summary>Einsteigen (Turm, Stollen), Anlegen und Aussteigen lassen (Turm), Stollen anlegen (Mineur).</summary>
        Board, Dock, Unload, Mine,
        /// <summary>In einer Werkstatt arbeiten und Waren hin- und hertragen; die Siedlung aus Unmut verlassen.</summary>
        Work, Leave,
        /// <summary>Heilkundige: eine Reliquie holen, sie ins Kloster bringen. Handelskarren: zwischen zwei Handelsplätzen pendeln.</summary>
        Fetch, Enshrine, Haul,
        /// <summary>Heilkundige: auf einen Gegner einreden, bis er die Seite wechselt.</summary>
        Convert,
        /// <summary>Siedler: Belagerungsgerät ausbessern.</summary>
        Repair
    }

    public sealed class QueueItem { public Kind Kind; public Tech Tech; public int Left, Total; public Cost Paid; }

    public sealed class Entity
    {
        public int Id;
        public Kind Kind;
        public Def Def;
        public int Owner = -1;
        public int X, Y, PX, PY;       // Mittelpunkt, Vorposition für die Darstellung
        public int TX, TY;             // linkes unteres Feld bei Gebäuden/Umgebung
        public int Hp, MaxHp;
        public bool Dead;

        // Einheiten
        public Order Order;
        public int Target;
        public int DestX, DestY;
        public bool Auto;              // Ziel selbst gewählt
        public bool ResumeAttackMove;
        public int HomeX, HomeY;
        public List<int> Path; public int PathPos; public bool PathComplete; public int PathGoal = -1;
        public int RepathAt;
        public int NextAttack;
        public int LastAttackTick = -100;
        public Res Carry = Res.None; public int CarryAmount;
        public int WorkAcc;
        public int LastNode; public Kind LastNodeKind; public int NodeX, NodeY;
        public int Fails;
        /// <summary>Steht oben auf Mauer oder Treppe; Climb zählt die Ticks auf der Sturmleiter.</summary>
        public bool Up; public int Climb;
        public bool Moving; public int Way;    // geht gerade, Hauptrichtung +x, −x, +y, −y
        public bool Working;
        /// <summary>Zugezogen und noch ohne Arbeit; ohne Kampf fortgegangen. Beides nur für die Darstellung.</summary>
        public bool Fresh, Left;
        /// <summary>Nummer des Turms oder Stollens, in dem jemand steckt; solange steht er nicht in World.Units.</summary>
        public int Inside;
        /// <summary>Insassen eines Turms, einer Feste, eines Schiffs oder Stollens.</summary>
        public List<Entity> Crew;
        /// <summary>Feld, an dem ein Turm anlegt oder ein Stollen beginnen soll oder ein Schütze auf der Mauer Platz sucht. Beim Rammbock genaue Stelle vor dem Bauwerk Stand.</summary>
        public int SpotX, SpotY, Stand;
        /// <summary>Befohlenes Ziel, das nach der Bresche wieder an der Reihe ist.</summary>
        public int Aim;
        /// <summary>Turm: Stand der Fallbrücke (0 oben, World.BridgeTicks liegt auf), Feld, von dem aus er gerade Aufgang ist, und ob auch die Schützen hinaus sollen. Wachturm und Feste: Die Besatzung zieht aus.</summary>
        public int Bridge, RampAt = -1; public bool Empty;
        /// <summary>Wachturm und Feste: nur die Leute dieses Spielers ziehen aus, -1 = alle.</summary>
        public int EmptyOf = -1;
        /// <summary>Wachturm und Feste: Die Besatzung zieht oben hinaus auf den Wehrgang bei SpotX, SpotY statt unten vor die Tür.</summary>
        public bool Above;
        /// <summary>Wachturm und Feste in der Mauer: in welcher Richtung unten die Tür liegt (0 bis 3 gerade wie bei Facing, 4 bis 7 übereck), −1 = zum Hof hin ist kein Platz, −2 = steht frei, und die Tür liegt an der Schauseite. Siehe World.Hang.</summary>
        public int Door = -2;
        /// <summary>Stand der Durchlässe beim letzten Anlauf, siehe World.gaps.</summary>
        public int Seen;
        /// <summary>Schiff: wohin der Bug zeigt (0 = +x, 256 = +y, 1024 = rundum) und wie viel Fahrt es gerade macht, in Festkomma je Tick.</summary>
        public int Course, Pace;
        /// <summary>Schiff, Wachturm, Feste: ab diesem Tick kann der Nächste hinein oder hinaus.</summary>
        public int Gang;

        /// <summary>Dauerbefehl, siehe Watch: Platz, auf den er zurückkehrt, dazu Mitte und Umkreis des bewachten Gebiets.</summary>
        public Watch Watch; public int PostX, PostY, WardX, WardY, WardR;
        /// <summary>Siedler, der sich gerade wehrt: die Arbeit, zu der er danach zurückkehrt.</summary>
        public Order Duty; public int DutyAt;
        /// <summary>Siedler, der vor der Sturmglocke geflohen ist: die Arbeit, die er bei der Entwarnung wieder aufnimmt, und wo er dabei stand.</summary>
        public bool Fled; public Order Job; public int JobAt, JobX, JobY;

        /// <summary>Formation, die diese Einheit einnimmt, und die Richtung, in die sie nach dem Antreten schaut (-1 = beliebig).</summary>
        public Ranks Ranks; public int Front = -1;
        /// <summary>Truppe auf dem Marsch und der Platz darin, von der Mitte nach rechts und nach vorn. Squeeze: wie weit er in der Enge zur Mitte rückt; Late: wie lange er zurückhängt; Stray: hat den Anschluss verloren; Adrift: noch nicht auf seinem Platz.</summary>
        public Squad Squad; public int SlotX, SlotY, Squeeze = -1, Late; public bool Stray, Adrift;
        /// <summary>Was nach dem jetzigen Auftrag an der Reihe ist, und der Befehl, aus dem der jetzige hervorging. Waited: wie lange er an einer Station schon auf die anderen wartet.</summary>
        public List<Errand> Plan; public Errand Stage; public int Waited;

        /// <summary>Heilkundige: Nummer der Reliquie, die sie gerade tragen. Bei der Reliquie selbst steht in Inside, wer oder welches Kloster sie hat.</summary>
        public int Relic;
        /// <summary>Heilkundige: Bis zu diesem Tick sind sie in Andacht und bekehren niemanden. Beim Bekehrten: wie weit er schon überzeugt ist, von wem und wann zuletzt, siehe World.SwayNow.</summary>
        public int Devout, Sway, SwayBy, SwayAt;
        /// <summary>Handelskarren: eigener Handelsplatz und der, mit dem er Handel treibt. Die Ladung steht in CarryAmount.</summary>
        public int Home, Partner;

        // Gebäude
        public bool Built = true;
        /// <summary>Fertiges Wunder: Tick, an dem es die Partie entscheidet.</summary>
        public int Term;
        public int Progress;
        public List<QueueItem> Queue;
        public int RallyX, RallyY, RallyTarget; public bool HasRally;
        /// <summary>Feld und Werkstatt: wer hier arbeitet, siehe World.WorkerOf. In der Werkstatt zählt Amount die Zutaten, die schon drinnen liegen.</summary>
        public int FieldWorker;
        /// <summary>
        /// Schauseite eines Gebäudes (0 +x, 1 −x, 2 +y, 3 −y): Dort liegen Tür und Arbeitsplatz, dort treten Neue heraus. Beim Hafen die Seite zum Wasser, bei der Treppe die Richtung
        /// des Anstiegs, ebenso Fahrtrichtung des Belagerungsturms und Grabrichtung des Stollens. Pech: verbleibende Brenndauer.
        /// </summary>
        public int Facing, Burn;
        /// <summary>Vom Spieler gewünschte Seite, -1 = keine. Tor, Zugbrücke und Pechkessel richten sich danach, soweit die Nachbarn es zulassen (Models.Shape).</summary>
        public int Wish = -1;
        /// <summary>Gebäude: Landmasse, von der aus es zu Fuß zu erreichen ist, 0 mitten im Wasser. Siehe World.IsleAt.</summary>
        public int Isle;

        // Umgebung
        public int Amount;
        public int Capture; public int CaptureTeam = -1; public int CaptureBy = -1;

        public bool IsUnit => Def.IsUnit;
        public bool IsBuilding => Def.IsBuilding;
        public bool IsAnimal => Def.IsAnimal;
        public bool IsShip => (Def.Tags & Tag.Ship) != 0;
        public bool IsMilitary => Def.IsUnit && (Def.Tags & Tag.Worker) == 0;
        public int Size => Def.Size;
        public Res Yields => Def.Tilled ? Def.Grows : Kind == Kind.Tree ? Res.Wood : Kind == Kind.Berries || Kind.Fishy() || Def.IsAnimal ? Res.Food
            : Kind == Kind.StoneRock ? Res.Stone : Kind == Kind.SilverRock ? Res.Silver : Res.None;
    }

    public sealed class Projectile
    {
        public int Id, X0, Y0, X1, Y1, Target, Owner, Born, Lands, Damage, Splash;
        public Kind Source;
        public bool Fire;              // am Feuerkorb entzündet
        public bool High;              // von der Plattform eines Belagerungsturms
    }

    public sealed class Player
    {
        public int Id, Team;
        public string Name;
        public Faction Faction;
        public bool Active, IsAi, Defeated;
        /// <summary>Überfallmodus: führt Angriffswellen heran, hat keine Siedlung und denkt nicht wie ein Computergegner, siehe World.StepRaid. Eager: soll die nächste Welle ruhig kommen?</summary>
        public bool Raider, Eager;
        /// <summary>Die Sturmglocke hat geläutet: Die Siedler sind in Deckung.</summary>
        public bool Alarm;
        /// <summary>Tick, in dem er zuletzt ein Zeichen auf der Karte gab; 0 = noch nie.</summary>
        public int Pointed;
        public int AiLevel;
        public int[] Stock = new int[Defs.Goods];
        public bool[] Techs = new bool[48];
        public int Era = 1;
        public int Pop, PopCap;
        public int Kills, Losses;
        public int StartX, StartY;

        // Leben in der Siedlung, siehe WorldMood
        /// <summary>Stimmung 0 bis 100; Stufe von Steuern und Rationen.</summary>
        public int Mood = 50, Tax, Ration = 2;
        /// <summary>In Prozent: ausgegebene Rationen, davon als Brot, Leute mit Bier.</summary>
        public int Fed = 100, Loaf, Merry;
        /// <summary>Trauer um erschlagene Siedler; wie lange die Leute schon gehen oder kommen wollen.</summary>
        public int Grief, Drift;
        /// <summary>Angefangene Rationen, Biere und Silberstücke, Rest des angeschnittenen Brotes.</summary>
        public int Appetite, Thirst, Purse, Crumbs;
        /// <summary>Seit der letzten Auswertung: Rationen insgesamt, davon Brot, davon ausgefallen; Biere, davon ausgefallen.</summary>
        public int Meals, Loaves, Missed, Rounds, Dry;
        /// <summary>Ist die Forschung abgeschlossen? Mit Schießpulver kennen sich die Osmanen ab der Epoche Reich von Haus aus.</summary>
        public bool Has(Tech t) => Techs[(int)t] || t == Tech.Powder && Faction == Faction.Osmanen && Era > 2;
    }

    public enum Ev : byte { Hit, Shot, Death, Collapse, Built, Trained, Researched, Captured, Attacked, Chop, Info, Trapped, Fire, Pour,
        /// <summary>Fallbrücke schlägt auf; Erschütterung über einem Stollen (Player: wem das Bauwerk gehört); Stollen bricht ein; Stollen läuft voll.</summary>
        Bridge, Rumble, CaveIn, Flood,
        /// <summary>In einer Werkstatt wird gearbeitet; die Leute hungern; ein Siedler geht fort oder zieht zu (alle nur für den Spieler selbst von Belang).</summary>
        Craft, Hunger, Leave, Arrive,
        /// <summary>Netz oder Angel eingeholt; Leute gehen an Bord oder an Land; ein Schiff geht unter; Griechisches Feuer; ein Brander fliegt auf.</summary>
        Catch, Embark, Sink, Flame, Blast,
        /// <summary>Eine Reliquie wechselt den Platz (Player: wessen Leute); eine Frist beginnt, läuft ab oder reißt ab (für alle); ein Wunder wird begonnen, vollendet oder fällt (für alle); Handelssilber kommt an.</summary>
        Relic, Glory, WonderBegun, WonderDone, WonderLost, Coins,
        /// <summary>Eine Hilfslieferung ist angekommen (Player: der Empfänger; Kind: keins).</summary>
        Aid,
        /// <summary>Überfallmodus, für alle: Eine Welle sammelt sich, kommt heran, ist abgewehrt; der Burgherr ist in Gefahr.</summary>
        Herald, Onset, Repelled, Lord,
        /// <summary>Jemand läuft über (Player: zu wem); die Sturmglocke läutet oder gibt Entwarnung (Kind: Settler = Sturm, sonst Entwarnung); ein Heilkundiger beginnt, auf jemanden einzureden (Player: auf wessen Mann).</summary>
        Convert, Bell, Sermon,
        /// <summary>Jemand zeigt seiner Seite eine Stelle (Player: wer; Kind und Text: worauf; Other: was er meint, siehe Plea); ein Computer antwortet darauf (Player: er; Other: wem).</summary>
        Signal, Answer }
    /// <summary>Wodurch die Partie entschieden wurde.</summary>
    public enum Triumph : byte { None, Conquest, Points, Wonder, Relics,
        /// <summary>Überfallmodus: alle Wellen überstanden; der Burgherr ist gefallen.</summary>
        Held, Slain }
    /// <summary>Was in diesem Tick geschah. Other: beim Überlaufen, wem er vorher diente.</summary>
    public struct SimEvent { public Ev Type; public int X, Y, Player, Other; public Kind Kind; public string Text; }
}
