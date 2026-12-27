using System;
using System.Collections.Generic;
using System.IO;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    /// <summary>
    /// Zeichnet eine Partie fortlaufend auf: Startdaten und alle Befehle wie im Spielstand, dazu Namen, Nachrichten und der Ausgang.
    /// Alle paar Sekunden steht alles auf der Platte. Stürzt das Spiel ab, fehlen höchstens die letzten Augenblicke, und die Partie lässt sich von dort weiterspielen.
    /// </summary>
    public sealed class Recorder : IDisposable
    {
        internal const int Magic = 0x4442474D; internal const ushort Mark = 0xFFFF;
        internal enum Tag : byte { Name = 1, Chat, Saved, End, Crew, Guest }
        readonly FileStream file; readonly BinaryWriter w; int fresh;
        public readonly string Path;
        /// <summary>So viele Runden stehen schon darin, mitgebrachte eingeschlossen.</summary>
        public int Turns { get; private set; }
        /// <summary>Ging beim Schreiben etwas schief (Platte voll)? Dann ruht die Aufzeichnung.</summary>
        public bool Broken { get; private set; }

        /// <param name="start">Bei einem geladenen Spielstand mit allem, was bis dahin geschah.</param>
        public Recorder(string path, SaveGame start, bool solo)
        {
            Path = path; Turns = start.Turns.Count; file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 1 << 16); w = new BinaryWriter(file);
            Put(() => { w.Write(Magic); w.Write(Protocol.Oldest + start.Setup.Rules - 1); w.Write((byte)start.Slot); w.Write(solo); w.Write(DateTime.Now.Ticks); start.Setup.Write(w, start.Setup.Rules); foreach (var t in start.Turns) Command.WriteList(w, t); foreach (var (tick, slot, text) in start.Lines) Line(tick, slot, text); if (!solo) Crew_(start.Marks); if (start.Guest) Head(Tag.Guest); });
        }
        void Put(Action write, bool now = true)
        {
            if (Broken) return;
            try { write(); if (now || ++fresh >= 20) { fresh = 0; w.Flush(); file.Flush(); } } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ObjectDisposedException) { Broken = true; }
        }
        void Head(Tag t) { w.Write(Mark); w.Write((byte)t); }
        void Line(int tick, int slot, string text) { Head(Tag.Chat); w.Write(tick); w.Write((byte)slot); w.Write(text); }
        public void Turn(List<Command> t) { Turns++; Put(() => Command.WriteList(w, t), false); }
        /// <summary>Jemand ist nachträglich eingestiegen oder heißt anders.</summary>
        public void Name(int slot, string name) => Put(() => { Head(Tag.Name); w.Write((byte)slot); w.Write(name); });
        public void Chat(int tick, int slot, string text) => Put(() => Line(tick, slot, text));
        void Crew_(uint[] marks) { Head(Tag.Crew); foreach (uint m in marks) w.Write(m); }
        /// <summary>Wer in einer Netzpartie auf den Plätzen sitzt, damit sie sich mit denselben Leuten fortsetzen lässt.</summary>
        public void Crew(uint[] marks) => Put(() => Crew_(marks));
        /// <summary>Der Spieler hat selbst gespeichert: Bis hierher braucht es den selbsttätig gesicherten Stand nicht.</summary>
        public void Saved() => Put(() => Head(Tag.Saved));
        public void End(int team, Triumph how) => Put(() => { Head(Tag.End); w.Write((sbyte)team); w.Write((byte)how); });
        public void Dispose()
        {
            Put(() => { }); try { file.Dispose(); } catch (IOException) { }
        }

        /// <summary>Liest eine Aufzeichnung; bricht sie mitten im Satz ab, gilt alles davor.</summary>
        internal static SaveGame Read(BinaryReader r)
        {
            int rules = Protocol.RulesOf(r.ReadInt32()); var g = new SaveGame { Recorded = true, Slot = r.ReadByte(), Solo = r.ReadBoolean(), Began = new DateTime(Math.Clamp(r.ReadInt64(), 0, DateTime.MaxValue.Ticks)), Setup = GameSetup.Begun(r, rules) }; g.Net = !g.Solo;
            if (g.Slot >= GameSetup.MaxPlayers) throw new InvalidDataException("Ungültige Aufzeichnung");
            try
            {
                while (true)
                {
                    int n = r.ReadUInt16();
                    if (n != Mark) { var t = new List<Command>(); for (int i = 0; i < n; i++) t.Add(Command.Read(r)); g.Turns.Add(t); continue; }
                    switch ((Tag)r.ReadByte())
                    {
                        case Tag.Name: { int s = r.ReadByte(); string name = r.ReadString(); if (s < GameSetup.MaxPlayers) g.Setup.Slots[s].Name = Protocol.Clean(name, 20); break; }
                        case Tag.Chat: { int tick = r.ReadInt32(), s = r.ReadByte(); g.Lines.Add((tick, s, Protocol.Clean(r.ReadString(), 160))); break; }
                        case Tag.Saved: g.Kept = g.Turns.Count; break;
                        case Tag.Crew: for (int i = 0; i < g.Marks.Length; i++) g.Marks[i] = r.ReadUInt32(); break;
                        case Tag.Guest: g.Guest = true; break;
                        case Tag.End: g.Winner = r.ReadSByte(); g.How = (Triumph)r.ReadByte(); break;
                        default: throw new InvalidDataException("Ungültige Aufzeichnung");
                    }
                }
            }
            catch (EndOfStreamException) { return g; }
        }
    }
}
