using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>Marschrouten: die angestellten Befehle und Patrouillen der Auswahl als Strecke von Station zu Station, dazu die Vorschau einer Aufstellung.</summary>
    sealed partial class WorldView
    {
        /// <summary>Station einer Route: Ort, wievielte sie ist und was dort geschieht. Loop: gehört zu einer Patrouille.</summary>
        public struct Stop { public Vector2 At; public int Number; public Cmd Type; public bool Loop; public float Size; }
        public readonly List<Stop> Stops = new List<Stop>(); public readonly List<(Vector2 From, Vector2 To)> Legs = new List<(Vector2, Vector2)>();
        readonly Dictionary<Errand, int> met = new Dictionary<Errand, int>(); readonly HashSet<(Errand, Errand)> walked = new HashSet<(Errand, Errand)>(); readonly List<Errand> tour = new List<Errand>(); readonly List<(Errand First, Vector2 Sum, int Men)> heads = new List<(Errand, Vector2, int)>();
        readonly List<MeshInstance3D> posts = new List<MeshInstance3D>(); StandardMaterial3D redMark; const int MaxLegs = 48;

        /// <summary>Wo diese Station liegt. false: Sie hat keinen Ort, oder er ist nicht zu sehen.</summary>
        bool Whereto(Errand n, out Vector2 at, out float size)
        {
            at = new Vector2(n.X, n.Y) * Util.F; size = 1; bool aimed = n.Type == Cmd.Attack || n.Type == Cmd.Gather || n.Type == Cmd.Assist || n.Type == Cmd.Board; if (!aimed) return n.X != 0 || n.Y != 0;
            var t = W.Get(n.Target); if (t == null || t.Dead || !Shown(t)) return false; at = new Vector2(t.X, t.Y) * Util.F; size = t.IsBuilding ? t.Size * 1.3f : t.IsShip ? 2 : 1; return true;
        }
        /// <summary>Was noch vor dieser Einheit liegt. Einen einzelnen laufenden Befehl zeigt nur die gehaltene Umschalttaste: Daran lässt sich dann anknüpfen.</summary>
        bool Ahead(Entity e)
        {
            bool busy = e.Stage != null && e.Order != Order.Idle && (!e.Auto || e.ResumeAttackMove); tour.Clear(); if (e.Plan == null && !(busy && In.Shift)) return false; if (World.Patrols(e)) { foreach (var n in e.Plan) if (n.Round) tour.Add(n); return true; }
            if (busy) tour.Add(e.Stage); if (e.Plan != null) tour.AddRange(e.Plan); return false;
        }
        void Marches(List<Entity> sel, float alpha)
        {
            Stops.Clear(); Legs.Clear(); met.Clear(); walked.Clear(); heads.Clear();
            foreach (var e in sel)
            {
                if (!W.Commands(Me, e) || !e.IsUnit || Legs.Count >= MaxLegs) continue; bool loop = Ahead(e); Errand last = null; Vector2 from = default; int number = 0;
                void Leg(Errand n, bool draw)
                {
                    if (!Whereto(n, out var at, out float size)) return; if (!met.ContainsKey(n)) { met[n] = Stops.Count; Stops.Add(new Stop { At = at, Number = number + 1, Type = n.Type, Loop = loop, Size = size }); }
                    number++; if (last == null) { if (!loop) Head(n, e); } else if (draw && walked.Add((last, n)) && Legs.Count < MaxLegs) Legs.Add((from, at)); last = n; from = at;
                }
                foreach (var n in tour) Leg(n, true);
                // Eine Runde schließt sich; zwischen nur zwei Punkten genügt eine Linie
                if (loop && tour.Count > 2) Leg(tour[0], true);
            }
            void Head(Errand n, Entity e) { var p = PosOf(e, alpha); var at = new Vector2(p.X, -p.Z); int i = heads.FindIndex(h => h.First == n); if (i < 0) heads.Add((n, at, 1)); else heads[i] = (n, heads[i].Sum + at, heads[i].Men + 1); }
            // Von der Mitte der Leute zur ersten Station
            foreach (var (first, sum, men) in heads) if (Legs.Count < MaxLegs && Whereto(first, out var at, out _)) Legs.Add((sum / men, at));
            for (int i = 0; i < Legs.Count; i++) Lead(int.MinValue + i, Legs[i].From, Legs[i].To);
            redMark ??= Util.Overlay(new Color(1, .38f, .22f, .9f)); while (posts.Count < Stops.Count) posts.Add(Flat(target)); float far = Mathf.Sqrt(Mathf.Clamp(Distance / 22, 1, 1.9f));
            for (int i = 0; i < posts.Count; i++)
            {
                posts[i].Visible = i < Stops.Count; if (i >= Stops.Count) continue; var s = Stops[i]; float r = s.Size * (s.Size > 1 ? 1 : far); posts[i].Mesh = s.Size > 1.2f ? wide : ring; posts[i].MaterialOverride = s.Type == Cmd.Attack || s.Type == Cmd.AttackMove && !s.Loop ? redMark : target;
                posts[i].Position = Util.At(s.At.X, Mathf.Max(Stand(s.At), Lay(s.At.X, s.At.Y, r * .4f)) + .07f, s.At.Y); posts[i].Scale = new Vector3(r, 1, r);
            }
        }

        // ------------------------------------------------------------ Vorschau einer Aufstellung
        /// <summary>Plätze, die gerade vorgeschlagen werden, null = keine; Ort, Blickrichtung in Grad und ob es im Angriffsmarsch dorthin geht.</summary>
        public List<(Entity Who, int X, int Y)> Parade; public Vector2 ParadeAt; public float ParadeYaw; public bool ParadeHostile;
        MultiMeshInstance3D berth; MeshInstance3D lead; StandardMaterial3D calm, fierce; float swung;
        void Lineup()
        {
            if (berth == null)
            {
                calm = Util.Overlay(Util.Team(Me).Lerp(Colors.White, .45f) with { A = .92f }); fierce = Util.Overlay(new Color(1, .55f, .3f, .95f)); calm.RenderPriority = fierce.RenderPriority = 2;
                AddChild(berth = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Footing(), InstanceCount = 256, VisibleInstanceCount = 0 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-10, -10, -400), new Vector3(420, 40, 420)) });
                AddChild(lead = new MeshInstance3D { Mesh = Match.Pointer(0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
            }
            var list = Parade; berth.Visible = lead.Visible = list != null && list.Count > 0; if (!berth.Visible) { swung = ParadeYaw; return; }
            berth.MaterialOverride = lead.MaterialOverride = ParadeHostile ? fierce : calm; var mesh = berth.Multimesh; int n = Math.Min(mesh.InstanceCount, list.Count); mesh.VisibleInstanceCount = n; var turned = Basis.FromEuler(Util.Yaw(ParadeYaw)); Vector2 sum = default; float ahead = 0, a = Mathf.DegToRad(ParadeYaw); var fore = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            for (int i = 0; i < list.Count; i++) sum += new Vector2(list[i].X, list[i].Y) * Util.F; sum /= list.Count;
            for (int i = 0; i < n; i++)
            {
                var (who, x, y) = list[i]; var p = new Vector2(x, y) * Util.F; bool big = (who.Def.Tags & (Tag.Mounted | Tag.Siege)) != 0; float s = big ? 1.35f : 1; ahead = Mathf.Max(ahead, (p - sum).Dot(fore)); mesh.SetInstanceTransform(i, new Transform3D(turned.Scaled(new Vector3(s, 1, s)), Util.At(p.X, Lay(p.X, p.Y, .22f) + .09f, p.Y)));
            }
            // Der große Pfeil vor der Mitte schwenkt weich nach
            swung = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(swung), a, .35f)); var tip = sum + fore * (ahead + 1.5f + .1f * Mathf.Sin(now * 5)); lead.Position = Util.At(tip.X, Lay(tip.X, tip.Y, .6f) + .1f, tip.Y); lead.Rotation = Util.Yaw(swung); lead.Scale = new Vector3(1.7f, 1, 1.7f);
        }
        /// <summary>Standplatz eines Mannes: ein kleiner Ring mit einer Spitze nach vorn (Norden).</summary>
        static ArrayMesh Footing()
        {
            var v = new List<Vector3>(); void T(Vector2 a, Vector2 b, Vector2 c) { v.Add(Util.At(a.X, 0, a.Y)); v.Add(Util.At(b.X, 0, b.Y)); v.Add(Util.At(c.X, 0, c.Y)); } Vector2 P(float deg, float r) { float q = Mathf.DegToRad(deg); return new Vector2(Mathf.Sin(q), Mathf.Cos(q)) * r; }
            for (int i = 0; i < 20; i++) { float a = i * 18, b = a + 18; T(P(a, .21f), P(a, .27f), P(b, .27f)); T(P(a, .21f), P(b, .27f), P(b, .21f)); } T(P(0, .47f), P(36, .3f), P(-36, .3f));
            var arr = new GArray(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
        }
    }
}
