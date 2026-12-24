using System.Collections.Generic;

namespace Grenzmark.Sim
{
    public enum Order : byte { Idle, Move, AttackMove, Attack, Gather, Return, Build, Heal }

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
        public bool Moving;
        public bool Working;

        // Gebäude
        public bool Built = true;
        public int Progress;
        public List<QueueItem> Queue;
        public int RallyX, RallyY, RallyTarget; public bool HasRally;
        public int FieldWorker;
        /// <summary>Treppe: Richtung des Anstiegs (0 +x, 1 −x, 2 +y, 3 −y). Pech: verbleibende Brenndauer.</summary>
        public int Facing, Burn;

        // Umgebung
        public int Amount;
        public int Capture; public int CaptureTeam = -1; public int CaptureBy = -1;

        public bool IsUnit => Def.IsUnit;
        public bool IsBuilding => Def.IsBuilding;
        public bool IsAnimal => Def.IsAnimal;
        public bool IsMilitary => Def.IsUnit && (Def.Tags & Tag.Worker) == 0;
        public int Size => Def.Size;
        public Res Yields => Kind == Kind.Tree ? Res.Wood : Kind == Kind.Berries || Kind == Kind.Field || Def.IsAnimal ? Res.Food
            : Kind == Kind.StoneRock ? Res.Stone : Kind == Kind.SilverRock ? Res.Silver : Res.None;
    }

    public sealed class Projectile
    {
        public int Id, X0, Y0, X1, Y1, Target, Owner, Born, Lands, Damage, Splash;
        public Kind Source;
        public bool Fire;              // am Feuerkorb entzündet
    }

    public sealed class Player
    {
        public int Id, Team;
        public string Name;
        public Faction Faction;
        public bool Active, IsAi, Defeated;
        public int AiLevel;
        public int[] Stock = new int[4];
        public bool[] Techs = new bool[32];
        public int Era = 1;
        public int Pop, PopCap;
        public int Kills, Losses;
        public int StartX, StartY;
        public bool Has(Tech t) => Techs[(int)t];
    }

    public enum Ev : byte { Hit, Shot, Death, Collapse, Built, Trained, Researched, Captured, Attacked, Chop, Info, Trapped, Fire, Pour }
    public struct SimEvent { public Ev Type; public int X, Y, Player; public Kind Kind; public string Text; }
}
