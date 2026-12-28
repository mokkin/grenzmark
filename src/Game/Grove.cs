using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>
    /// Bäume, Büsche und Gestein. Gezeichnet wird nur, was im Bild steht oder seinen Schatten hineinwirft, je Art in einem Aufruf;
    /// aus der Ferne genügt eine gröbere Fassung.
    /// </summary>
    sealed partial class Grove : Node3D
    {
        const int Cell = 6;
        /// <summary>Abstand vom Auge, ab dem die gröbere Fassung genügt; FERN=0 bis 99 stellt ihn für Prüfbilder um.</summary>
        public static float Rough => forced ?? (Options.Detail > 1 ? 46 : Options.Detail > 0 ? 27 : 0);
        static readonly float? forced = OS.GetEnvironment("FERN") is { Length: > 0 } f ? f.ToFloat() : null;
        /// <summary>Eine Spielart mit beiden Fassungen.</summary>
        sealed class Form { public Mesh Mesh; public Batch Near, Far; }
        struct Stand { public Entity E; public Form Form; public Transform3D Pose; }
        /// <summary>Stück der Karte; Low und High umfassen die Füße aller Gewächse darin.</summary>
        sealed class Patch { public readonly List<Stand> All = new List<Stand>(); public Vector3 Low = Vector3.Inf, High = -Vector3.Inf; }
        readonly Dictionary<int, Patch> patches = new Dictionary<int, Patch>(); readonly Dictionary<int, Form> forms = new Dictionary<int, Form>();
        Transform3D seen; Vector3 light; bool stale = true; float fov, aspect, far;
        /// <summary>Wie viele Gewächse zuletzt gezeichnet wurden.</summary>
        public int Drawn { get; private set; }

        public void Add(Entity e, in Transform3D pose, Material mat)
        {
            int kind = (int)e.Kind << 8 | e.Id % 9, at = e.TX / Cell << 16 | e.TY / Cell;
            if (!forms.TryGetValue(kind, out var f))
            {
                var m = ModelCache.Get(e.Kind, -1, Faction.Boehmen, e.Id); forms[kind] = f = new Form { Mesh = m.Meshes[0], Near = new Batch(this, m.Meshes[0], mat), Far = new Batch(this, ModelCache.Rough(e.Kind, e.Id % 9), mat) };
            }
            if (!patches.TryGetValue(at, out var p)) patches[at] = p = new Patch(); p.All.Add(new Stand { E = e, Form = f, Pose = pose }); p.Low = p.Low.Min(pose.Origin); p.High = p.High.Max(pose.Origin); stale = true;
        }
        /// <summary>Entfernt, was nicht mehr steht, und meldet es mit Netz und Lage.</summary>
        public void Thin(Action<Entity, Mesh, Transform3D> gone)
        {
            foreach (var p in patches.Values) for (int i = p.All.Count - 1; i >= 0; i--) if (p.All[i] is { E.Dead: true } s) { p.All[i] = p.All[^1]; p.All.RemoveAt(p.All.Count - 1); stale = true; gone(s.E, s.Form.Mesh, s.Pose); }
        }
        /// <summary>Sammelt neu ein, wenn sich der Ausschnitt, der Stand der Sonne oder der Bewuchs geändert hat. Was weiter als rough entfernt ist, erscheint in der groben Fassung.</summary>
        public void Show(Camera3D cam, Vector3 sun, float rough)
        {
            var size = GetViewport().GetVisibleRect().Size; float wide = size.X / Mathf.Max(1, size.Y); if (!stale && far == rough && cam.GlobalTransform == seen && light.DistanceSquaredTo(sun) < 1e-4f && fov == cam.Fov && aspect == wide) return;
            seen = cam.GlobalTransform; light = sun; far = rough; fov = cam.Fov; aspect = wide; stale = false; Drawn = 0; var planes = cam.GetFrustum(); Span<Plane> cut = stackalloc Plane[planes.Count]; for (int i = 0; i < cut.Length; i++) cut[i] = planes[i];
            // Kronen ragen über den Fuß hinaus; Schatten fallen von der Sonne weg, je tiefer sie steht, desto weiter
            var round = new Vector3(1.2f, 1.7f, 1.2f); var fall = sun * (3.3f / Mathf.Max(sun.Y, .35f));
            foreach (var p in patches.Values)
            {
                if (p.All.Count == 0) continue; var mid = (p.Low + p.High) / 2 + Vector3.Up * 1.55f; var half = (p.High - p.Low) / 2 + round; bool outside = false;
                foreach (var c in cut) { float d = c.DistanceTo(mid), r = Mathf.Abs(c.Normal.X) * half.X + Mathf.Abs(c.Normal.Y) * half.Y + Mathf.Abs(c.Normal.Z) * half.Z; if (Mathf.Min(d, d - c.Normal.Dot(fall)) > r) { outside = true; break; } }
                if (outside) continue; Drawn += p.All.Count; bool dim = mid.DistanceSquaredTo(seen.Origin) > rough * rough; foreach (var s in p.All) (dim ? s.Form.Far : s.Form.Near).Add(s.Pose);
            }
            foreach (var f in forms.Values) { f.Near.Flush(); f.Far.Flush(); }
        }
    }
}
