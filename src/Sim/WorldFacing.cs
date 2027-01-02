using System;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Ausrichtung der Gebäude. Der Spieler wählt beim Platzieren, wohin die Schauseite zeigt; Treppe und Hafen schauen dorthin, wo Mauer und Wasser liegen,
    /// Tor, Zugbrücke und Pechkessel richten sich nach ihren Nachbarn und nur im Zweifel nach dem Wunsch.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>So stehen Gebäude, wenn niemand etwas anderes wünscht.</summary>
        public const int South = 3;
        /// <summary>Vierteldrehungen gegen den Uhrzeigersinn, von Süden aus gezählt, je Seite.</summary>
        static readonly int[] Quarters = { 1, 3, 2, 0 };
        /// <summary>Im Uhrzeigersinn die nächste Seite: Süden, Westen, Norden, Osten.</summary>
        public static int Clockwise(int side) => side == 3 ? 1 : side == 1 ? 2 : side == 2 ? 0 : 3;

        /// <summary>Ob es bei dieser Art überhaupt etwas zu drehen gibt: Mauern, Gräben und Flächen schließen von selbst aneinander an.</summary>
        public static bool Turns(Kind k) => k.Structure() && k != Kind.Wall && k != Kind.Bastion && k != Kind.Palisade && k != Kind.Moat && k != Kind.Trap && k != Kind.Pitch && k != Kind.Tunnel;
        /// <summary>Bauten, die sich zuerst nach ihrer Umgebung richten.</summary>
        public static bool Fitted(Kind k) => k == Kind.Stair || k == Kind.Harbor || k == Kind.Gate || k == Kind.Drawbridge || k == Kind.Cauldron;
        /// <summary>Seite, zu der ein Gebäude hier schauen würde; -1, wenn es hier gar nicht stehen kann.</summary>
        public int FaceOf(int player, Kind k, int tx, int ty, int wish)
        {
            if (k == Kind.Stair) return StairFacing(player, tx, ty, wish);
            if (k == Kind.Harbor) return Quay(tx, ty, out int sea, wish) ? sea : -1;
            return wish >= 0 ? wish : South;
        }
        /// <summary>Punkt ein Stück vor der Schauseite: Ihm am nächsten treten Neue ins Freie, und dort laufen Schiffe vom Stapel.</summary>
        public void Doorstep(Entity b, out int x, out int y)
        {
            if (b.Door == -1) { x = b.HomeX; y = b.HomeY; return; } if (b.Door >= 0) { x = b.X + DX[b.Door] * 4 * One; y = b.Y + DY[b.Door] * 4 * One; return; }
            x = b.X + SX[b.Facing] * 4 * One; y = b.Y + SY[b.Facing] * 4 * One;
        }
        /// <summary>Schauseite eines Gebäudes, das von hier aus zu einem Punkt hin blicken soll.</summary>
        internal static int Toward(int x, int y, int px, int py) => Math.Abs(px - x) > Math.Abs(py - y) ? px > x ? 0 : 1 : py > y ? 2 : 3;
    }
}
