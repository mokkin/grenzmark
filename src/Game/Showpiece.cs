using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>
    /// Schaustück eines Volkes: Markthalle, Wunder und Feste oder Schiff auf einer Platte, davor übt die Sondertruppe.
    /// Drei Kameras sehen dieselbe Welt: das Ganze, die Truppe und das Schiff aus der Nähe.
    /// </summary>
    static class Showpiece
    {
        sealed class Figure { public ModelCache.Baked Model; public Act Act; public Vector3 At; public float Yaw, Cool, Shift, Size = 1; public bool Ship; }
        public enum View { All, Troop, Ship }
        static readonly SubViewport[] views = new SubViewport[3]; static readonly Camera3D[] cams = new Camera3D[3]; static Node3D stand; static Crowd crowd; static ShaderMaterial lit, leaf; static readonly List<Figure> cast = new List<Figure>();
        static readonly List<(Kind kind, int owner, Faction folk)> brought = new List<(Kind, int, Faction)>(); static int shown = -1; static float last, turn, zoom = 1, fade; static bool mounted; static Vector2 grip;
        /// <summary>Sondertruppe und Sonderschiff eines Volkes, None, wenn es keins hat.</summary>
        public static (Kind troop, Kind ship) Own(Faction f) { var own = Defs.All.Where(d => d.Only == (int)f).ToArray(); return (own.First(d => !d.IsShip).Kind, own.FirstOrDefault(d => d.IsShip)?.Kind ?? Kind.None); }
        static Kind[] Parts(Faction f) => Own(f).ship == Kind.None ? new[] { Kind.Hall, Kind.Wonder, Kind.Fortress } : new[] { Kind.Hall, Kind.Wonder };

        /// <summary>Rückt das Schaustück ein Bild weiter. Liefert, wie deutlich es zu sehen ist: Neue Bauten entstehen erst im Hintergrund, dann blendet das Volk ein.</summary>
        public static float Show(Faction f, int owner)
        {
            if (views[0] == null) Make(); int key = (int)f << 4 | owner; float now = App.Now, dt = Mathf.Clamp(now - last, 0, .1f); last = now; bool there = key == shown;
            if (!there) foreach (var k in Parts(f)) if (!ModelCache.Has(k, owner, f) && !brought.Contains((k, owner, f))) brought.Add((k, owner, f));
            if (!there && Parts(f).All(k => ModelCache.Ahead(k, owner, f))) { var next = Parts(f).FirstOrDefault(k => !ModelCache.Has(k, owner, f)); if (next != Kind.None) ModelCache.Get(next, owner, f, 0); else { Raise(f, owner); shown = key; there = true; fade = 0; } }
            fade = there ? Mathf.Min(1, fade + dt * 4) : Mathf.Max(0, fade - dt * 8);
            foreach (var c in cast)
            {
                var a = c.Act; a.Time = now + a.Seed; a.Dt = Mathf.Max(dt, .001f); if (c.Ship) { a.Moving = true; a.Speed = 1; a.Moved = dt * .8f; a.Wind = -58; } else { a.Combat = true; a.Cool = c.Cool; a.Since = (now + c.Shift) % c.Cool; a.Until = c.Cool - a.Since; }
                a.Step(c.Model.Source.Rig); var at = c.At; var turned = Util.Yaw(c.Yaw); if (c.Ship) { at.Y += .012f * Mathf.Sin(now * 1.1f); turned.Z = .02f * Mathf.Sin(now * .9f); } crowd.Draw(c.Model, new Transform3D(Basis.FromEuler(turned).Scaled(Vector3.One * c.Size), at), a);
            }
            crowd.Flush(); return there ? fade : fade * .95f;
        }
        /// <summary>Das Bild einer Kamera in der gewünschten Größe.</summary>
        public static Texture2D Picture(View v, Vector2 size)
        {
            var vp = views[(int)v]; var cam = cams[(int)v]; vp.Size = new Vector2I(Mathf.Max(16, (int)size.X), Mathf.Max(16, (int)size.Y)); vp.Msaa3D = Options.Detail > 0 ? Viewport.Msaa.Msaa4X : Viewport.Msaa.Disabled; vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            void From(Vector3 look, float dist, float pitch, float yaw) { pitch = Mathf.DegToRad(pitch); yaw = Mathf.DegToRad(yaw); cam.Position = look + new Vector3(Mathf.Cos(pitch) * Mathf.Sin(yaw), Mathf.Sin(pitch), Mathf.Cos(pitch) * Mathf.Cos(yaw)) * dist; cam.LookAt(look); }
            float wide = size.X / size.Y; if (v == View.All) From(new Vector3(0, 1.2f, .5f).Lerp(new Vector3(0, .9f, 2.4f), 1 - zoom), Mathf.Max(41.5f / wide, 17.8f) * Mathf.Lerp(.42f, 1, zoom), 23, turn + 9 * Mathf.Sin(App.Now * .35f)); else if (v == View.Troop) From(new Vector3(0, mounted ? .72f : .5f, 4.05f), mounted ? 4.3f : 2.75f, 13, -24); else From(new Vector3(5.05f, .75f, .55f), 7.6f, 15, 14);
            return vp.GetTexture();
        }
        /// <summary>Ziehen mit gedrückter linker Taste dreht, das Mausrad holt die Truppe heran.</summary>
        public static void Handle(Rect r)
        {
            bool over = Ui.Hover(r); if (over && In.Down(MouseButton.Left)) grip = Ui.Mouse; if (grip != Vector2.Zero) { if (In.Hold(MouseButton.Left)) { turn -= (Ui.Mouse.X - grip.X) * .4f; grip = Ui.Mouse; } else grip = Vector2.Zero; }
            if (over && In.Wheel != 0) zoom = Mathf.Clamp(zoom - In.Wheel * .12f, 0, 1);
        }

        static void Make()
        {
            var world = new World3D(); for (int i = 0; i < 3; i++) { views[i] = new SubViewport { World3D = world, TransparentBg = true, Size = new Vector2I(64, 64), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled }; App.I.AddChild(views[i]); cams[i] = new Camera3D { Fov = 26, Near = .3f, Far = 90 }; views[i].AddChild(cams[i]); cams[i].Current = true; }
            var sun = App.Light(views[0], out var env); sun.DirectionalShadowMaxDistance = 34; sun.ShadowEnabled = Options.Shadows; env.BackgroundColor = new Color(0, 0, 0, 0); env.GlowEnabled = false; lit = Util.Lit(); leaf = Util.Shaded("foliage"); crowd = new Crowd(); views[0].AddChild(crowd); turn = 0; zoom = 1; last = App.Now;
        }
        static void Raise(Faction f, int owner)
        {
            stand?.QueueFree(); stand = new Node3D(); views[0].AddChild(stand); cast.Clear(); var (troop, ship) = Own(f); var d = Defs.Get(troop); mounted = (d.Tags & Tag.Mounted) != 0;
            void Put(Kind k, int who, int v, float x, float z, float yaw, Material m) { var n = new Node3D { Position = Util.At(x, 0, z), Rotation = Util.Yaw(yaw) }; stand.AddChild(n); ModelCache.Spawn(ModelCache.Get(k, who, f, v), n, m); }
            stand.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(Models.Stand(ship != Kind.None)), MaterialOverride = lit }); Put(Kind.Hall, owner, 0, -4.95f, 0, 180, lit); Put(Kind.Wonder, owner, 0, 0, .55f, 180, lit); if (ship == Kind.None) Put(Kind.Fortress, owner, 0, 4.95f, 0, 180, lit);
            foreach (var (x, z, v) in new[] { (-7.1f, 2.1f, 1), (-5.6f, 3.1f, 4), (-3.6f, 3.6f, 2), (3.7f, 3.5f, 5), (5.7f, 3.0f, 0), (7.2f, 2.0f, 7) }) Put(Kind.Tree, -1, v, x, z, v * 70, leaf);
            int n = mounted ? 3 : 5; float gap = mounted ? 1.7f : 1.15f; for (int i = 0; i < n; i++) cast.Add(new Figure { Model = ModelCache.Get(troop, owner, f, i), Act = new Act { Kind = troop, Seed = i * 5 + 2, Rage = i % 2 }, At = Util.At((i - n / 2) * gap, 0, -4.05f + .22f * Mathf.Abs(i - n / 2)), Yaw = 180 - 9 * (i - n / 2), Cool = Mathf.Max(1.4f, d.Cooldown / 20f), Shift = i * .37f });
            if (ship != Kind.None) cast.Add(new Figure { Model = ModelCache.Get(ship, owner, f, 0), Act = new Act { Kind = ship, Seed = 3 }, At = new Vector3(5.05f, -.03f, .55f), Yaw = 100, Ship = true });
            foreach (var c in cast) for (int i = 0; i < 50; i++) { c.Act.Time = App.Now + c.Act.Seed + (i - 50) * .04f; c.Act.Dt = .04f; c.Act.Combat = !c.Ship; c.Act.Moving = c.Ship; c.Act.Speed = c.Ship ? 1 : 0; c.Act.Moved = c.Ship ? .03f : 0; c.Act.Wind = -58; c.Act.Cool = 2; c.Act.Step(c.Model.Source.Rig); }
        }
        /// <summary>Räumt ab, wenn niemand mehr hinsieht.</summary>
        public static void Rest() { if (views[0] != null && App.Now - last > 4) Clear(); }
        public static void Clear()
        {
            for (int i = 0; i < 3; i++) { if (GodotObject.IsInstanceValid(views[i])) views[i].QueueFree(); views[i] = null; cams[i] = null; }
            stand = null; crowd = null; lit = leaf = null; cast.Clear(); shown = -1; fade = 0;
            // Neun Völker mit Wunder und Feste sind viel Speicher: Behalten wird nur, was die laufende Partie braucht
            var w = App.I?.Match?.W; foreach (var (k, o, f) in brought) if (w == null || w.Players[o].Faction != f) ModelCache.Drop(k, o, f); brought.Clear();
        }
    }
}
