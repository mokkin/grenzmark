using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Was nach Einsturz und Wassereinbruch liegen bleibt: Schutt und Lachen. Nur fürs Auge, die Regeln kennen beides nicht.</summary>
    sealed partial class WorldView
    {
        const float RubbleStays = 75, RubbleSinks = 8; const int RubbleMost = 90;
        struct Ruin { public Mesh Mesh; public Transform3D At; public float Born; public int TX, TY, Size, Stuff; }
        readonly List<Ruin> ruins = new List<Ruin>(); readonly Dictionary<int, ArrayMesh> rubble = new Dictionary<int, ArrayMesh>(); readonly HashSet<int> strewn = new HashSet<int>();

        void Strew(Entity e)
        {
            int stuff = Models.RubbleOf(e.Kind), size = e.Def.Size; if (stuff < 0 || !e.Built) return; int form = MeshData.Hash(e.Id, 77) < .5f ? 0 : 1, key = size * 100 + stuff * 10 + form; if (!rubble.TryGetValue(key, out var mesh)) rubble[key] = mesh = Util.ToMesh(Models.Rubble(size, stuff, form + 1));
            float x = e.TX + size * .5f, y = e.TY + size * .5f; if (ruins.Count >= RubbleMost) ruins.RemoveAt(0); ruins.Add(new Ruin { Mesh = mesh, At = Util.At(x, Land.Height(x, y), y) is var p ? new Transform3D(new Basis(Vector3.Up, e.Id % 4 * Mathf.Pi / 2), p) : default, Born = now, TX = e.TX, TY = e.TY, Size = size, Stuff = stuff });
        }
        static float Settled(in Ruin r, float now) => Mathf.Clamp((now - r.Born) / 1.1f, .05f, 1);
        void Ruins()
        {
            strewn.Clear();
            for (int i = ruins.Count - 1; i >= 0; i--)
            {
                var r = ruins[i]; float t = now - r.Born; bool gone = t > RubbleStays + RubbleSinks; for (int b = 0; b < r.Size && !gone; b++) for (int a = 0; a < r.Size; a++) if (W.Occ[(r.TY + b) * W.Size + r.TX + a] != 0) gone = true;     // hier wird neu gebaut
                if (gone) { ruins.RemoveAt(i); continue; }
                strewn.Add(r.TY * W.Size + r.TX); if (!InView(r.At.Origin)) continue; var at = r.At; if (t > RubbleStays) at.Origin += Vector3.Down * ((t - RubbleStays) / RubbleSinks * .5f); at.Basis = at.Basis.ScaledLocal(new Vector3(1, Settled(r, now), 1)); Put(r.Mesh, at);
            }
        }
        /// <summary>So hoch steht, wer über Trümmer steigt.</summary>
        float Debris(float x, float y)
        {
            float top = 0; foreach (var r in ruins) { float half = r.Size * .5f, dx = x - r.TX - half, dy = y - r.TY - half; if (Mathf.Abs(dx) < half + .2f && Mathf.Abs(dy) < half + .2f && now - r.Born < RubbleStays) top = Mathf.Max(top, Models.RubbleAt(r.Size, r.Stuff, dx, dy) * Settled(r, now)); }
            return top * .8f;
        }

        // ------------------------------------------------------------ Wasser im Stollen
        void Jet(Vector3 at, Vector3 dir, float spread, Color a, Color b, int amount, float life, float speed, float size, float fall)
        {
            if (bursts > 30) return; bursts++; var p = Particles(this, at, a, b, amount, life, speed, size, false, true); p.Direction = dir; p.Spread = spread; p.Gravity = Vector3.Down * fall; p.EmissionSphereRadius = .13f; p.Explosiveness = .3f;
            GetTree().CreateTimer(life * 1.7f + .2f).Timeout += () => { bursts--; if (IsInstanceValid(p)) p.QueueFree(); };
        }
        /// <summary>Wasser bricht in den Stollen, schießt aus dem Mundloch und bleibt als Lache stehen.</summary>
        public void Flooded(float x, float y)
        {
            int side = 2; foreach (var v in visuals.Values) if (v.E.Kind == Kind.Tunnel && Mathf.Abs(v.E.X * Util.F - x) < .1f && Mathf.Abs(v.E.Y * Util.F - y) < .1f) side = v.E.Facing;
            var back = new Vector3(-DX[side], 0, DY[side]); var mouth = On(x, y, .2f) + back * .3f;
            void Gush(float force)
            {
                Jet(mouth, back + Vector3.Up * .55f, 24, new Color(.42f, .41f, .33f, .8f), new Color(.5f, .5f, .43f), (int)(34 * force), .8f, 3.6f * force, .2f, 6.5f); Jet(mouth, back + Vector3.Up * .9f, 32, new Color(.78f, .85f, .87f, .85f), new Color(.8f, .87f, .9f), (int)(60 * force), .85f, 4.1f * force, .055f, 7.5f);
                Jet(mouth + back * .4f, back + Vector3.Up * .3f, 60, new Color(.74f, .78f, .76f, .13f), new Color(.8f, .84f, .84f), 8, 1.3f, 1.1f, .8f, .6f);
            }
            Gush(1); foreach (float t in new[] { .25f, .5f, .8f, 1.15f, 1.6f }) GetTree().CreateTimer(t).Timeout += () => { if (IsInstanceValid(this)) Gush(1.05f - t * .4f); };
            var go = new MeshInstance3D { Mesh = scape.Puddle(x - DX[side] * .45f, y - DY[side] * .45f, 1.35f, .075f), MaterialOverride = scape.Water, Position = On(x - DX[side] * .45f, y - DY[side] * .45f, -.03f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(go); puddles.Add((go, now, go.Position.Y));
        }
        readonly List<(MeshInstance3D go, float at, float y)> puddles = new List<(MeshInstance3D, float, float)>();
        /// <summary>Lachen laufen voll und versickern langsam.</summary>
        void Seep()
        {
            for (int i = puddles.Count - 1; i >= 0; i--)
            {
                var (go, at, y) = puddles[i]; float t = now - at; if (t > 40) { go.QueueFree(); puddles.RemoveAt(i); continue; }
                float level = 1 - Mathf.Exp(-t * 1.1f); if (t > 14) level -= (t - 14) / 24; go.Position = go.Position with { Y = y + .09f * level }; float s = .35f + .65f * Util.Clamp01(level); go.Scale = new Vector3(s, 1, s);
            }
        }
    }
}
