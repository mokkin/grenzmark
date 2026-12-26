using System;
using System.Collections.Generic;
using System.Reflection;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    /// <summary>
    /// Hält den vollständigen Zustand einer Welt fest und stellt ihn an Ort und Stelle wieder her: Alle Objekte bleiben dieselben, nur ihre Inhalte springen zurück.
    /// Was an der Welt hängt, wird selbsttätig gefunden; neue Felder der Simulation brauchen hier keine Pflege.
    /// </summary>
    public sealed class Snapshot
    {
        /// <summary>Felder einer Klasse: alle, und die, über die sich weitere Objekte erreichen lassen.</summary>
        sealed class Shape { public readonly List<FieldInfo> All = new List<FieldInfo>(), Links = new List<FieldInfo>(); }
        [ThreadStatic] static Dictionary<Type, Shape> shapes; [ThreadStatic] static Dictionary<Type, bool> plain;
        static readonly Func<object, object> copy = (Func<object, object>)Delegate.CreateDelegate(typeof(Func<object, object>), typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic));
        readonly List<(object Live, object Saved)> parts = new List<(object, object)>();
        /// <summary>Spielzeit des Zustands in Takten.</summary>
        public readonly int Tick;

        public Snapshot(World world)
        {
            Tick = world.Tick; var seen = new HashSet<object>(ReferenceEqualityComparer.Instance); var open = new Stack<object>(); Look(world);
            while (open.Count > 0)
            {
                object o = open.Pop();
                if (o is Array a) { parts.Add((o, a.Clone())); if (!Plain(o.GetType().GetElementType())) foreach (object v in a) Look(v); }
                else { parts.Add((o, copy(o))); foreach (var f in Of(o.GetType()).Links) Look(f.GetValue(o)); }
            }
            void Look(object v)
            {
                if (v == null) return; var t = v.GetType(); if (Plain(t)) return;
                if (t.IsValueType) { foreach (var f in Of(t).Links) Look(f.GetValue(v)); } else if (seen.Add(v)) open.Push(v);
            }
        }
        /// <summary>Alles steht wieder wie im Augenblick der Aufnahme. Was danach entstanden ist, hängt nicht mehr an der Welt.</summary>
        public void Restore()
        {
            foreach (var (live, saved) in parts)
                if (live is Array a) Array.Copy((Array)saved, a, a.Length); else foreach (var f in Of(live.GetType()).All) f.SetValue(live, f.GetValue(saved));
        }

        static Shape Of(Type t)
        {
            shapes ??= new Dictionary<Type, Shape>(); if (shapes.TryGetValue(t, out var s)) return s; s = new Shape();
            for (var c = t; c != null && c != typeof(object); c = c.BaseType) foreach (var f in c.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) { s.All.Add(f); if (!Plain(f.FieldType)) s.Links.Add(f); }
            return shapes[t] = s;
        }
        /// <summary>Führt von hier kein Weg zu veränderlichen Objekten? Zahlen, Texte, Funktionen und die festen Werttabellen.</summary>
        static bool Plain(Type t)
        {
            if (t.IsPrimitive || t.IsEnum || t.IsPointer || t == typeof(string) || t == typeof(decimal) || t == typeof(Def) || t == typeof(TechDef) || t == typeof(Skill) || typeof(Delegate).IsAssignableFrom(t) || typeof(Type).IsAssignableFrom(t)) return true;
            if (!t.IsValueType) return false; plain ??= new Dictionary<Type, bool>(); if (plain.TryGetValue(t, out bool p)) return p;
            p = true; foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) p &= Plain(f.FieldType); return plain[t] = p;
        }
    }
}
