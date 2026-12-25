using Godot;

namespace Grenzmark.Game
{
    /// <summary>Kamera über der Karte. Focus liegt in Kartenkoordinaten (x, y).</summary>
    sealed class CameraRig
    {
        public Camera3D Cam; public Vector2 Focus; public float Distance = 24, Limit = 72;
        /// <summary>Übliche Blickrichtung: Die Karte steht auf der Spitze, Norden liegt links oben.</summary>
        public const float Upright = 45;
        float want = 24, shake, time, yaw = Upright, aim = Upright; Vector2 anchor; bool dragging; float grip;
        /// <summary>Die Karte wird gerade mit Strg und gedrückter linker Maustaste gedreht; bis zum Loslassen wählt und baut die Maus nichts.</summary>
        public bool Spinning { get; private set; }
        /// <summary>Blickrichtung in Kompassgrad. Setzen springt sofort dorthin, <see cref="Turn"/> schwenkt weich.</summary>
        public float Yaw { get => yaw; set => yaw = aim = value; }
        /// <summary>Schwenkt den Blick um so viele Grad; positiv: Die Karte dreht sich gegen den Uhrzeigersinn.</summary>
        public void Turn(float by) => aim += by;
        /// <summary>Auf kürzestem Weg zurück in die übliche Richtung.</summary>
        public void Straighten() => aim = Upright + 360 * Mathf.Round((yaw - Upright) / 360);
        public bool Askew => Mathf.Abs(yaw - Upright - 360 * Mathf.Round((yaw - Upright) / 360)) > .5f;
        /// <summary>Kurze Erschütterung, 0 bis 1.</summary>
        public void Shake(float force) => shake = Mathf.Max(shake, Util.Clamp01(force));

        public void JumpTo(float x, float y) => Focus = new Vector2(x, y);
        public void Zoom(float d) { want = Distance = d; }
        /// <summary>Kartenpunkt in Höhe h unter einem Bildpunkt.</summary>
        public bool Ground(Vector2 screen, out Vector2 p, float h = 0)
        {
            var o = Cam.ProjectRayOrigin(screen); var d = Cam.ProjectRayNormal(screen); p = default;
            if (d.Y > -.01f) return false;
            var q = o + d * ((h - o.Y) / d.Y); p = new Vector2(q.X, -q.Z);
            return true;
        }
        public bool Project(Vector3 world, out Vector2 s) { s = Cam.UnprojectPosition(world); return !Cam.IsPositionBehind(world); }

        public void Tick(float dt, bool keys, bool mouseFree)
        {
            shake = Mathf.MoveToward(shake, 0, dt * 1.1f); time += dt; var move = Vector2.Zero; var size = Cam.GetViewport().GetVisibleRect().Size; var m = In.Mouse;
            if (keys)
            {
                bool Held(Key arrow, Key letter) => In.Held(arrow) || In.Held(letter) && !In.Ctrl;
                if (Held(Key.Left, Key.A)) move.X--; if (Held(Key.Right, Key.D)) move.X++; if (Held(Key.Down, Key.S)) move.Y--; if (Held(Key.Up, Key.W)) move.Y++;
                if (In.Held(Key.Comma)) Turn(95 * dt); if (In.Held(Key.Period)) Turn(-95 * dt);
                if (In.Pressed(Key.Home)) Straighten();
            }
            // Eine halbe Bildbreite ist eine halbe Drehung; die Karte folgt der Hand ohne Nachlauf
            bool grab = mouseFree && In.Ctrl && In.Down(MouseButton.Left); if (grab) { Spinning = true; grip = m.X; } else if (!In.Hold(MouseButton.Left) && !In.Up(MouseButton.Left)) Spinning = false;
            if (Spinning && m.X != grip) { Yaw = yaw + (m.X - grip) * 360 / size.X; grip = m.X; }
            if (Options.Edge && keys && App.MouseInside && !Spinning)
            { if (m.X < 4) move.X--; if (m.X > size.X - 5) move.X++; if (m.Y < 4) move.Y++; if (m.Y > size.Y - 5) move.Y--; }
            if (mouseFree && In.Ctrl) Turn(In.Wheel * 15); else if (mouseFree) want = Mathf.Clamp(want * (1 - In.Wheel * .1f), 9, 60);
            yaw = Mathf.Abs(aim - yaw) < .02f ? aim : Mathf.Lerp(yaw, aim, 1 - Mathf.Exp(-11 * dt));
            Distance = Mathf.Lerp(Distance, want, 1 - Mathf.Exp(-12 * dt));
            float a = Mathf.DegToRad(Yaw); move = move.LimitLength(1) * (Distance * 1.1f * Options.Scroll * dt);
            Focus += new Vector2(move.X * Mathf.Cos(a) + move.Y * Mathf.Sin(a), -move.X * Mathf.Sin(a) + move.Y * Mathf.Cos(a));
            Place();
            if (In.Down(MouseButton.Middle) && Ground(m, out anchor)) dragging = true;
            if (!In.Hold(MouseButton.Middle)) dragging = false;
            if (dragging && Ground(m, out var now)) Focus += anchor - now;
            Focus = Focus.Clamp(Vector2.Zero, new Vector2(Limit, Limit));
            Place();
        }
        void Place()
        {
            float pitch = Mathf.Lerp(42, 56, (Distance - 9) / 51);
            var b = Basis.FromEuler(new Vector3(-Mathf.DegToRad(pitch), -Mathf.DegToRad(Yaw), 0));
            float q = shake * shake * Distance * .006f; var jolt = q > 0 ? b.X * (q * Mathf.Sin(time * 47)) + b.Y * (q * Mathf.Sin(time * 61 + 1)) : Vector3.Zero;
            Cam.Transform = new Transform3D(b, Util.At(Focus.X, 0, Focus.Y) + b.Z * Distance + jolt);
        }
    }
}
