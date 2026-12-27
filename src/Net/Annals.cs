using System.Collections.Generic;
using System.IO;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    /// <summary>
    /// Der Verlauf einer Partie: alle Runden der Reihe nach und nach jeder eine Prüfsumme über alles bis dahin.
    /// Daran erkennen zwei Rechner, ob sie dasselbe erlebt haben. Dann genügt es, einander zu schicken, was fehlt.
    /// </summary>
    sealed class Annals
    {
        readonly List<List<Command>> turns = new List<List<Command>>(); readonly List<uint> sums = new List<uint>();
        public int Count => turns.Count; public List<Command> this[int turn] => turns[turn];
        public Annals() { }
        public Annals(List<List<Command>> from) { foreach (var t in from) Add(t); }
        /// <summary>Prüfsumme über die ersten n Runden.</summary>
        public uint Sum(int n) => n <= 0 ? 0x811C9DC5 : sums[n - 1];
        public void Add(List<Command> t)
        {
            uint h = Sum(turns.Count); void Mix(int v) { unchecked { for (int i = 0; i < 32; i += 8) h = (h ^ (byte)(v >> i)) * 16777619; } }
            Mix(t.Count); foreach (var c in t) { Mix((int)c.Type | c.Player << 8 | c.Arg << 16 | (c.Append ? 1 << 24 : 0)); Mix(c.X); Mix(c.Y); Mix(c.Target); Mix(c.Ids.Length); foreach (int i in c.Ids) Mix(i); }
            turns.Add(t); sums.Add(h);
        }
        /// <summary>Vergisst alles ab dieser Runde.</summary>
        public void Cut(int n) { turns.RemoveRange(n, turns.Count - n); sums.RemoveRange(n, sums.Count - n); }
        public List<List<Command>> First(int n) => turns.GetRange(0, n);
        /// <summary>Packt so viele Runden ab hier, wie in eine Nachricht passen. Liefert die erste, die nicht mehr dabei ist.</summary>
        public int Pack(int from, int to, out byte[] block)
        {
            using (var ms = new MemoryStream()) { var w = new BinaryWriter(ms); while (from < to && ms.Length < 30000) Command.WriteList(w, turns[from++]); block = ms.ToArray(); return from; }
        }
    }
}
