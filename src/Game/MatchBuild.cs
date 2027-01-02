using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Bauplatz: Platz suchen, Gebäude drehen, Linien ziehen und das Ganze als Vorschau zeigen.</summary>
    sealed partial class Match
    {
        readonly List<Node3D> ghosts = new List<Node3D>(); readonly List<long> ghostForm = new List<long>(); static ArrayMesh tile;
        ShaderMaterial ghostOk, ghostBad; Kind ghostKind; MeshInstance3D pointer; StandardMaterial3D pointOk, pointBad;
        Vector2I wallFrom; bool wallDrag;
        /// <summary>Schauseite für Häuser; sie gilt auch für die nächsten. bend ist der Wunsch bei Bauten, die sich sonst nach Mauer, Graben oder Ufer richten, -1 = keiner.</summary>
        int turn = World.South, bend = -1;
        /// <summary>Platz, auf dem die Maustaste gehalten wird: Ziehen dreht, Loslassen baut.</summary>
        Vector2I held; bool holding;
        /// <summary>Vorschau dieses Bilds: Platz, Schauseite, wie viele Seiten hier möglich sind, und der Winkel, in den sie gerade schwenkt.</summary>
        Vector2I spot; bool known, joined; int shown = World.South, choices; float veer = 180;
        /// <summary>Seite, zu der die Vorschau gerade blickt.</summary>
        public int Side => shown;
        /// <summary>Zahl der Felder, die gerade für eine Baulinie gezogen werden.</summary>
        public int Planning; public bool Lining => wallDrag;

        bool Tile(Vector2 m, Kind k, out Vector2I t)
        {
            t = default; if (!Rig.Ground(m, out var g)) return false;
            float o = (Defs.Get(k).Size - 1) * .5f; t = new Vector2I(Mathf.FloorToInt(g.X - o), Mathf.FloorToInt(g.Y - o));
            // Zeigt der Spieler mit Turm, Tor oder Bastion auf ein Stück seiner Mauer, soll es dort hinein, nicht auf das Feld dahinter
            if (World.Inserts(k) && Defs.Get(k).Size < 3 && Pick(m, e => e.IsBuilding && e.Owner == Me && e.Kind is Kind.Wall or Kind.Palisade) is { Kind: Kind.Wall or Kind.Palisade } wall)
            {
                int n = Defs.Get(k).Size; var snug = t; float nearest = 1e9f; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var c = new Vector2I(wall.TX - x, wall.TY - y); float d = (new Vector2(c.X, c.Y) - new Vector2(t.X, t.Y)).LengthSquared() + (Allowed(k, c) ? 0 : 1000); if (d < nearest) { nearest = d; snug = c; } }
                t = snug; return true;
            }
            // Hafen und Reuse suchen sich den nächsten Platz, der passt: Die Uferlinie genau zu treffen wäre Glückssache
            int far = k == Kind.Harbor ? 4 : k == Kind.Weir ? 2 : 0; if (far == 0 || Allowed(k, t)) return true;
            var near = t; float best = 1e9f; for (int y = -far; y <= far; y++) for (int x = -far; x <= far; x++) { var c = new Vector2I(t.X + x, t.Y + y); float d = new Vector2(c.X + o - g.X, c.Y + o - g.Y).LengthSquared(); if (d < best && Allowed(k, c)) { best = d; near = c; } }
            t = near; return true;
        }
        /// <summary>Wer dieses Gebäude errichtet: Reusen setzt der Fischerkahn, alles andere der Siedler.</summary>
        static Kind Builder(Kind k) => Array.IndexOf(Defs.Afloat, k) >= 0 ? Kind.FishingBoat : Kind.Settler;
        /// <summary>Tritt der Bau hier an die Stelle eigener Mauern oder Palisaden?</summary>
        bool Recasts(Kind k, Vector2I t) => !W.CanPlace(Me, k, t.X, t.Y) && W.Recasts(Me, k, t.X, t.Y);
        bool Propped(Vector2I t) { int s = Defs.Get(Placing).Size; for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) if (W.InMap(t.X + x, t.Y + y) && W.Get(W.Occ[(t.Y + y) * W.Size + t.X + x]) is { Kind: Kind.Wall } && W.Leans(t.X + x, t.Y + y)) return true; return false; }
        bool Allowed(Kind k, Vector2I t)
        {
            int s = Defs.Get(k).Size;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) if (!View.Vision.Explored(t.X + x, t.Y + y)) return false;
            return W.CanPlace(Me, k, t.X, t.Y) || W.Recasts(Me, k, t.X, t.Y);
        }

        // ------------------------------------------------------------ Drehen
        /// <summary>Was sich der Spieler für dieses Gebäude wünscht, -1 = es richtet sich selbst aus.</summary>
        int Wish(Kind k) => !World.Turns(k) || World.Fitted(k) || World.Keeps(k) || k == Kind.Weir ? bend : turn;
        /// <summary>Turm oder Feste auf diesem Platz, mit der Tür zum Hof, falls eine Mauer anschließt.</summary>
        Entity Draft(Kind k, Vector2I t, int wish)
        {
            var d = Defs.Get(k); var b = new Entity { Kind = k, Def = d, Owner = Me, TX = t.X, TY = t.Y, X = t.X * Defs.One + d.Size * Defs.One / 2, Y = t.Y * Defs.One + d.Size * Defs.One / 2, Facing = wish >= 0 ? wish : World.South, Wish = wish, Door = -2 }; if (W.Rules > 8) b.Door = W.DoorOf(b); return b;
        }
        /// <summary>So stünde das Gebäude auf diesem Platz: Bauform, Drehung in Grad und Schauseite.</summary>
        (int form, float yaw, int side) Stance(Kind k, Vector2I t, int wish)
        {
            if (World.Keeps(k)) { var b = Draft(k, t, wish); return (0, Models.Front(W, b), b.Door == -2 ? b.Facing : b.Door is >= 0 and < 4 ? b.Door : shown); }
            int side = W.FaceOf(Me, k, t.X, t.Y, wish); if (side < 0) side = shown; if (!Models.Fits(k)) return (0, WorldView.Sides[side], side);
            var (form, yaw) = Models.Shape(W, new Entity { Kind = k, Def = Defs.Get(k), Owner = Me, TX = t.X, TY = t.Y, Facing = side, Wish = wish });
            return (form, yaw, k == Kind.Cauldron ? form >> 10 : k == Kind.Gate || k == Kind.Drawbridge ? Array.IndexOf(WorldView.Sides, yaw) : side);
        }
        /// <summary>Wendet die Schauseite hierhin, falls das an diesem Platz geht.</summary>
        bool Face(int side)
        {
            if (!World.Fitted(Placing) && !World.Keeps(Placing)) { if (Placing == Kind.Weir) bend = side; else turn = side; return true; }
            if (!known || Stance(Placing, spot, side).side != side) return false; bend = side; return true;
        }
        /// <summary>Dreht im Uhrzeigersinn (oder zurück) zur nächsten Seite, die hier möglich ist.</summary>
        void Rotate(bool back)
        {
            for (int i = 0, d = shown; i < 3; i++) { d = World.Clockwise(d); if (back) d = World.Clockwise(World.Clockwise(d)); if (Face(d)) { shown = d; Sound.I.Play(Sfx.Click, .7f); return; } }
            Sound.I.Play(Sfx.Denied, .4f);
        }
        /// <summary>Maustaste gehalten und vom Gebäude weggezogen: Die Schauseite folgt dem Zeiger.</summary>
        void Pull(Vector2 m)
        {
            float h = Defs.Get(Placing).Size * .5f; if (!World.Turns(Placing) || !Rig.Ground(m, out var g)) return; var d = g - new Vector2(held.X + h, held.Y + h); float x = Mathf.Abs(d.X), y = Mathf.Abs(d.Y); if (Mathf.Max(x, y) < h + .55f) return;
            int side = x > y ? d.X > 0 ? 0 : 1 : d.Y > 0 ? 2 : 3; if (Placing == Kind.Gate) side &= 2;     // ein Tor sieht von beiden Seiten gleich aus
            if (side != shown && Face(side)) { Sound.I.Play(Sfx.Click, .5f); shown = side; }
        }
        /// <summary>Zeigt ein Pfeil am Boden, wo vorn ist? Bei Feldern, Treppen und Toren sagt das schon die Form.</summary>
        static bool Points(Kind k) => World.Turns(k) && !Defs.Get(k).Tilled && k != Kind.Stair && k != Kind.Gate && k != Kind.Weir && k != Kind.Brazier;
        /// <summary>Was der Spieler hier mit der Taste R bewirkt.</summary>
        public string TurnHint
        {
            get
            {
                if (Placing == Kind.None || !known) return null; string name = Defs.Get(Placing).Name + ": "; bool old = Recasts(Placing, spot); if (old) name += W.Paths.Deck(spot.X, spot.Y) == 1 || Defs.Get(Placing).Size > 1 ? "ersetzt die Mauer darunter" : "ersetzt, was hier steht"; if (!World.Turns(Placing)) return old ? name : null;
                if (joined) return name + (old ? ". " : "") + (choices > 1 ? "Der Wehrgang führt hindurch. R legt die Tür auf die andere Seite" : "Der Wehrgang führt hindurch, die Tür liegt zum Hof"); if (old && Placing != Kind.Cauldron) return name; if (old) name += ". ";
                if (choices > 1) return name + (Placing == Kind.Stair ? "R lehnt sie an die andere Mauer" : Placing == Kind.Harbor ? "R wählt die andere Seite zum Wasser" : Placing == Kind.Drawbridge ? "R lässt sie zur anderen Seite aufschlagen" : Placing == Kind.Cauldron ? "R hängt ihn zur anderen Seite" : holding ? "loslassen baut, die Vorderseite folgt dem Zeiger" : "R dreht, oder Maustaste halten und ziehen");
                return Placing == Kind.Gate ? name + "richtet sich nach der Mauer" : Placing == Kind.Stair ? name + "lehnt sich an die Mauer" : Placing == Kind.Harbor ? name + "dreht sich zum Wasser" : null;
            }
        }

        // ------------------------------------------------------------ Bauen
        void StartPlace(Vector2 m)
        {
            if (!Tile(m, Placing, out var t)) return;
            if (Defs.Get(Placing).Line) { wallFrom = t; wallDrag = true; return; }
            if (!Allowed(Placing, t)) { Refuse(t); return; }
            held = spot = t; holding = known = true;
        }
        void Refuse(Vector2I t) => Denied(World.Keeps(Placing) && Propped(t) ? $"Hier führt eine Treppe auf die Mauer. {Defs.Get(Placing).Name} daneben setzen oder die Treppe vorher abreißen." : Placing == Kind.Stair ? "Die Treppe muss direkt an einer Mauer, einem Tor oder einer Bastion stehen." : Placing == Kind.Drawbridge ? "Die Zugbrücke braucht ein fertiges Stück deines Grabens." : Placing == Kind.Harbor ? "Der Hafen braucht ein freies Ufer mit offenem Wasser davor." : Placing == Kind.Weir ? "Die Reuse braucht offenes Wasser mit etwas Platz ringsum." : "Hier kann nicht gebaut werden.");
        /// <summary>Maustaste losgelassen: So, wie die Vorschau dasteht, wird gebaut.</summary>
        void Settle(Vector2I t)
        {
            if (Placing == Kind.None) return; if (!Allowed(Placing, t)) { Refuse(t); return; }
            if (!W.CanPay(Me, W.CostOf(Me, Placing))) { Denied("Nicht genug Rohstoffe."); Placing = Kind.None; return; }
            var maker = Builder(Placing); Issue(Cmd.Build, World.Turns(Placing) ? (World.Keeps(Placing) ? bend : Stance(Placing, t, Wish(Placing)).side) + 1 : 0, t.X, t.Y, (byte)Placing, Shift, e => e.Kind == maker);
            Sound.I.Play(Sfx.Order, .5f); if (Placing == Kind.Weir) bend = World.Clockwise(bend);
            if (!Shift) Placing = Kind.None;
        }
        List<Vector2I> Line(Vector2I a, Vector2I b)
        {
            var l = new List<Vector2I>(); int x = a.X, y = a.Y;
            l.Add(a);
            // Treppenförmig, damit diagonal keine Lücken bleiben
            while ((x != b.X || y != b.Y) && l.Count < 60)
            {
                if (Mathf.Abs(b.X - x) >= Mathf.Abs(b.Y - y)) x += Math.Sign(b.X - x); else y += Math.Sign(b.Y - y);
                l.Add(new Vector2I(x, y));
            }
            return l;
        }
        void FinishWall(Vector2 m)
        {
            wallDrag = false;
            if (!Tile(m, Placing, out var t)) return;
            foreach (var p in Line(wallFrom, t)) if (Allowed(Placing, p)) Issue(Cmd.Build, 0, p.X, p.Y, (byte)Placing, true, e => e.Kind == Kind.Settler);
            Sound.I.Play(Sfx.Order, .5f);
            if (!Shift) Placing = Kind.None;
        }

        // ------------------------------------------------------------ Vorschau
        void Ghost(bool hide)
        {
            if (Placing != Kind.None && !Selection.Exists(e => e.Kind == Builder(Placing) && e.Owner == Me)) Placing = Kind.None; if (Placing == Kind.None) wallDrag = holding = false;
            if (Placing != ghostKind) { foreach (var g in ghosts) g.QueueFree(); ghosts.Clear(); ghostForm.Clear(); ghostKind = Placing; known = false; }
            var spots = new List<Vector2I>(); var def = Placing == Kind.None ? null : Defs.Get(Placing); bool was = known;
            if (holding) spots.Add(held); else if (def != null && !hide && Tile(In.Mouse, Placing, out var t)) { if (wallDrag) spots = Line(wallFrom, t); else spots.Add(t); }
            known = spots.Count == 1 && !def.Line; if (known) spot = spots[0]; joined = false;
            View.Veiled.Clear(); if (def != null) foreach (var p in spots) if (Recasts(Placing, p) && Allowed(Placing, p)) for (int y = 0; y < def.Size; y++) for (int x = 0; x < def.Size; x++) View.Veiled.Add(W.Occ[(p.Y + y) * W.Size + p.X + x]);
            Planning = spots.Count; Models.Planned.Clear(); if (def != null && def.Line) foreach (var p in spots) Models.Planned[(p.X, p.Y)] = new Entity { Kind = Placing, Def = def, Owner = Me, TX = p.X, TY = p.Y };
            while (ghosts.Count < spots.Count) { var g = new Node3D(); AddChild(g); ghosts.Add(g); ghostForm.Add(-1); }
            for (int i = 0; i < ghosts.Count; i++)
            {
                ghosts[i].Visible = i < spots.Count; if (i >= spots.Count) continue;
                float h = def.Size * .5f; ghosts[i].Position = Util.At(spots[i].X + h, .06f, spots[i].Y + h); var (shape, yaw, side) = Stance(Placing, spots[i], Wish(Placing)); long form = shape, ties = 0; if (World.Keeps(Placing)) { var b = Draft(Placing, spots[i], bend); joined = known && b.Door > -2; form = ties = Models.Ties(W, b); if (Placing == Kind.Tower && ties != 0) shape = 1; }
                // Die Vorschau schwenkt herum, statt zu springen
                if (known) { shown = side; veer = was ? Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(veer), Mathf.DegToRad(yaw), 1 - Mathf.Exp(-20 * (float)GetProcessDeltaTime()))) : yaw; yaw = veer; }
                ghosts[i].Rotation = Util.Yaw(yaw); if (ties == ghostForm[i] && ties != 0) ghosts[i].GetNode<Node3D>("Joint").Rotation = -ghosts[i].Rotation;
                if (form != ghostForm[i])
                {
                    ghostForm[i] = form; foreach (var c in ghosts[i].GetChildren()) c.Free();
                    // Ein Graben läge unter dem Boden: stattdessen das Feld markieren
                    if (Placing == Kind.Moat) ghosts[i].AddChild(new MeshInstance3D { Mesh = tile ??= Util.ToMesh(new MeshData().Box(.94f, .05f, .94f, new Rgb(1, 1, 1))) }); else ModelCache.Spawn(ModelCache.Get(Placing, Me, P.Faction, shape), ghosts[i], ghostOk, false);
                    if (ties != 0) { var bond = new Node3D { Name = "Joint", Rotation = -ghosts[i].Rotation }; ghosts[i].AddChild(bond); ModelCache.Spawn(ModelCache.Joint(Placing, P.Faction, ties), bond, ghostOk, false); }
                }
                var mat = Allowed(Placing, spots[i]) ? ghostOk : ghostBad;
                Paint(ghosts[i], mat);
            }
            Models.Planned.Clear();
            choices = 0; if (known && World.Turns(Placing)) for (int d = 0; d < 4; d++) if (!World.Fitted(Placing) && !World.Keeps(Placing) || Stance(Placing, spot, d).side == d) choices++;
            Front(def);
        }
        static void Paint(Node n, Material m) { foreach (var c in n.GetChildren()) if (c is MeshInstance3D g) g.MaterialOverride = m; else Paint(c, m); }
        /// <summary>Pfeil vor der Vorschau: Hier ist vorn, hier kommen Leute heraus.</summary>
        void Front(Def def)
        {
            if (pointer == null)
            {
                pointOk = Util.Overlay(new Color(1, .86f, .42f, .95f)); pointBad = Util.Overlay(new Color(1, .42f, .32f, .9f)); pointOk.RenderPriority = pointBad.RenderPriority = 2; var edge = Util.Overlay(new Color(.12f, .07f, .03f, .6f)); edge.RenderPriority = 1;
                pointer = new MeshInstance3D { Mesh = Pointer(0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(pointer); pointer.AddChild(new MeshInstance3D { Mesh = Pointer(.055f), MaterialOverride = edge, Position = Vector3.Down * .01f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            }
            pointer.Visible = known && Points(Placing); if (!pointer.Visible) return; float h = def.Size * .5f, a = Mathf.DegToRad(veer), out_ = h + .72f + .08f * Mathf.Sin(App.Now * 5), x = spot.X + h + Mathf.Sin(a) * out_, y = spot.Y + h + Mathf.Cos(a) * out_;
            pointer.Position = Util.At(x, View.Lay(x, y, .45f) + .08f, y); pointer.Rotation = Util.Yaw(veer); pointer.MaterialOverride = Allowed(Placing, spot) ? pointOk : pointBad;
        }
        /// <summary>Flacher Pfeil, zeigt nach Norden; rim &gt; 0 lässt ihn ringsum so viel überstehen.</summary>
        internal static ArrayMesh Pointer(float rim)
        {
            var v = new List<Vector3>(); void T(float ax, float ay, float bx, float by, float cx, float cy) { v.Add(Util.At(ax, 0, ay)); v.Add(Util.At(bx, 0, by)); v.Add(Util.At(cx, 0, cy)); }
            float tip = .5f + rim * 1.55f, wing = .46f + rim * 2.1f, neck = -.02f - rim, shaft = .17f + rim, end = -.42f - rim; T(0, tip, wing, neck, -wing, neck); T(shaft, neck, shaft, end, -shaft, end); T(shaft, neck, -shaft, end, -shaft, neck);
            var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
        }
    }
}
