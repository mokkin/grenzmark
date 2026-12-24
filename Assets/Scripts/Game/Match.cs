using System;
using System.Collections.Generic;
using Grenzmark.Net;
using Grenzmark.Sim;
using UnityEngine;

namespace Grenzmark.Game
{
    /// <summary>Eine laufende Partie: Auswahl, Eingaben und Befehle des lokalen Spielers.</summary>
    sealed class Match : MonoBehaviour
    {
        public GameClient Client; public World W; public WorldView View; public CameraRig Rig; public Hud Hud;
        public int Me; public bool Solo;
        public readonly List<Entity> Selection = new List<Entity>();
        public Kind Placing = Kind.None; public bool AttackMode;
        public Vector2 DragStart; public bool Dragging;
        public readonly List<(string text, float at, Color color)> Log = new List<(string, float, Color)>();
        public Player P => W.Players[Me];
        readonly List<int>[] groups = new List<int>[10];
        readonly List<GameObject> ghosts = new List<GameObject>();
        Material ghostOk, ghostBad; Kind ghostKind;
        Vector3 alarmAt; bool hasAlarm; float lastClick = -1; int lastClickId, lastGroup = -1; float lastGroupAt;
        Vector2Int wallFrom; bool wallDrag; int idleIndex, hallIndex, chatSeen; bool wasOver, wasDefeated, desyncTold;

        public void Init(GameClient c, bool solo, Camera cam)
        {
            Client = c; W = c.World; Me = c.Slot; Solo = solo;
            View = new GameObject("Welt").AddComponent<WorldView>(); View.transform.SetParent(transform); View.Init(c);
            Rig = gameObject.AddComponent<CameraRig>(); Rig.Cam = cam; Rig.Limit = W.Size; Rig.JumpTo(P.StartX, P.StartY);
            Hud = new Hud(this);
            ghostOk = Util.Lit(false); ghostOk.SetColor("_Tint", new Color(.7f, 1.3f, .8f)); ghostBad = Util.Lit(false); ghostBad.SetColor("_Tint", new Color(1.5f, .4f, .35f));
            for (int i = 0; i < 10; i++) groups[i] = new List<int>();
            c.Ticked += OnTick;
            Note("Willkommen in der Grenzmark! F1 zeigt die Steuerung.", Color.white);
        }
        void OnDestroy() { if (Client != null) Client.Ticked -= OnTick; Destroy(ghostOk); Destroy(ghostBad); Hud?.Dispose(); }
        public void Note(string s, Color c) { Log.Add((s, Time.unscaledTime, c)); if (Log.Count > 8) Log.RemoveAt(0); }

        void OnTick()
        {
            if (Client.CatchingUp) return;
            foreach (var e in W.Events)
            {
                float x = e.X * Util.F, z = e.Y * Util.F;
                float vol = Mathf.Clamp01(1.25f - (new Vector2(x, z) - new Vector2(Rig.Focus.x, Rig.Focus.z)).magnitude / 26) * Mathf.Clamp01(26 / Rig.Distance);
                bool seen = View.Vision.Visible(e.X, e.Y), mine = e.Player == Me;
                switch (e.Type)
                {
                    case Ev.Hit: if (seen) Sound.I.Play(e.Kind == Kind.Catapult ? Sfx.Boulder : Sfx.Clash, vol * .7f); break;
                    case Ev.Shot: if (seen) Sound.I.Play(Sfx.Bow, vol * .6f); break;
                    case Ev.Death: if (seen) Sound.I.Play(Sfx.Death, vol * .7f); break;
                    case Ev.Collapse: if (seen) Sound.I.Play(Sfx.Collapse, vol); break;
                    case Ev.Chop: if (seen) Sound.I.Play(e.Kind == Kind.StoneRock || e.Kind == Kind.SilverRock ? Sfx.Dig : Sfx.Chop, vol * .35f); break;
                    case Ev.Built: if (mine) { Sound.I.Play(Sfx.Built, .7f); if (e.Kind != Kind.Wall) Note(Defs.Get(e.Kind).Name + " fertiggestellt.", Color.white); } break;
                    case Ev.Trained: if (mine) Sound.I.Play(Sfx.Ready, .5f); break;
                    case Ev.Researched: if (mine) { Sound.I.Play(Sfx.Research, .9f); Note(e.Text, new Color(.7f, 1, .8f)); } break;
                    case Ev.Captured: Sound.I.Play(Sfx.Capture, .9f); Note(e.Text, Util.Team(e.Player)); break;
                    case Ev.Info: Note(e.Text, Util.Team(e.Player)); break;
                    case Ev.Attacked:
                        if (!mine || Mathf.Abs(x - Rig.Focus.x) < 14 && Mathf.Abs(z - Rig.Focus.z) < 14) break;
                        if (!hasAlarm || (alarmAt - new Vector3(x, 0, z)).magnitude > 12 || Time.unscaledTime - alarmTime > 15)
                        { Note((Defs.Get(e.Kind).IsBuilding ? "Deine Siedlung" : "Deine Leute") + " werden angegriffen! (Leertaste)", new Color(1, .5f, .35f)); Sound.I.Play(Sfx.Alarm, .7f); }
                        alarmAt = new Vector3(x, 0, z); hasAlarm = true; alarmTime = Time.unscaledTime;
                        break;
                }
            }
        }
        float alarmTime = -99;

        void Update()
        {
            if (W == null) return;
            Icons.Process();
            Selection.RemoveAll(e => e.Dead || !View.Shown(e));
            if (Client.Chat.Count > chatSeen)
                for (; chatSeen < Client.Chat.Count; chatSeen++)
                { var (s, t) = Client.Chat[chatSeen]; if (s < 8) { Note(W.Players[s].Name + ": " + t, Util.Team(s)); Sound.I.Play(Sfx.Chat); } }
            if (Client.Desync && !desyncTold) { desyncTold = true; Note("Die Spielstände weichen voneinander ab. Diese Partie ist nicht mehr zuverlässig.", Color.red); }
            if (W.Over && !wasOver) { wasOver = true; View.Vision.RevealAll = true; Hud.ShowEnd = true; Sound.I.Play(W.WinnerTeam == P.Team ? Sfx.Win : Sfx.Lose); }
            if (P.Defeated && !wasDefeated && !W.Over) { wasDefeated = true; View.Vision.RevealAll = true; Hud.ShowEnd = true; Sound.I.Play(Sfx.Lose); }

            if (Client.CatchingUp) { Icons.Process(); View.Vision.Update(); return; }
            bool typing = Hud.Typing, over = Hud.MouseOver, modal = Hud.Modal;
            Rig.Tick(!typing && !modal, !over && !modal);
            if (!typing) Keys(modal);
            if (!modal) Mouse(over);
            Ghost(over || modal);
            View.Tick(Client.Alpha, Selection);
        }

        // ------------------------------------------------------------ Befehle
        public void Issue(Cmd t, int target = 0, int x = 0, int y = 0, byte arg = 0, bool append = false, Predicate<Entity> who = null)
        {
            var ids = new List<int>();
            foreach (var e in Selection) if (e.Owner == Me && (who == null || who(e))) ids.Add(e.Id);
            if (ids.Count == 0) return;
            Client.Issue(new Command { Type = t, Ids = ids.ToArray(), Target = target, X = x, Y = y, Arg = arg, Append = append });
        }
        public void Train(Kind k)
        {
            var c = W.CostOf(Me, k);
            if (!W.CanPay(Me, c)) { Denied("Nicht genug Rohstoffe."); return; }
            if (P.Pop + Defs.Get(k).Pop > P.PopCap) Note(P.PopCap >= Defs.MaxPop ? "Bevölkerungsgrenze erreicht." : "Es fehlt Wohnraum: Baue Hütten.", new Color(1, .8f, .4f));
            Issue(Cmd.Train, arg: (byte)k); Sound.I.Play(Sfx.Click);
        }
        public void Research(Tech t)
        {
            if (!W.CanPay(Me, Defs.Get(t).Cost)) { Denied("Nicht genug Rohstoffe."); return; }
            Issue(Cmd.Research, arg: (byte)t); Sound.I.Play(Sfx.Click);
        }
        public void Trade(int from, int to)
        {
            if (P.Stock[from] < World.TradeLot) { Denied("Dafür brauchst du " + World.TradeLot + " " + Defs.ResNames[from] + "."); return; }
            Issue(Cmd.Trade, arg: (byte)(from * 4 + to)); Sound.I.Play(Sfx.Click);
        }
        public void BeginPlace(Kind k)
        {
            if (!W.CanPay(Me, W.CostOf(Me, k))) { Denied("Nicht genug Rohstoffe."); return; }
            Placing = k; AttackMode = false; Sound.I.Play(Sfx.Click);
        }
        public void Denied(string why) { Note(why, new Color(1, .6f, .5f)); Sound.I.Play(Sfx.Denied); }

        void Keys(bool modal)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { if (Placing != Kind.None || AttackMode) { Placing = Kind.None; AttackMode = false; wallDrag = false; } else Hud.ToggleMenu(); return; }
            if (Input.GetKeyDown(KeyCode.F1)) Hud.ShowHelp = !Hud.ShowHelp;
            if (modal) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { Hud.OpenChat(); return; }
            if (Solo)
            {
                if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Pause)) Client.Paused = !Client.Paused;
                if (Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.Plus)) Client.Speed = Mathf.Min(4, Client.Speed * 2);
                if (Input.GetKeyDown(KeyCode.KeypadMinus) || Input.GetKeyDown(KeyCode.Minus)) Client.Speed = Mathf.Max(.5f, Client.Speed / 2);
                if (Input.GetKeyDown(KeyCode.F5)) App.I.SaveGame();
            }
            if (Input.GetKeyDown(KeyCode.Space) && hasAlarm) Rig.JumpTo(alarmAt.x, alarmAt.z);
            if (Input.GetKeyDown(KeyCode.Tab)) SelectIdle();
            if (Input.GetKeyDown(KeyCode.H)) Cycle(W.Buildings.FindAll(b => b.Owner == Me && b.Kind == Kind.Hall), ref hallIndex);
            if (Input.GetKeyDown(KeyCode.Delete)) DeleteSelected();
            for (int i = 0; i < 10; i++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha0 + i)) continue;
                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) { groups[i].Clear(); foreach (var e in Selection) if (e.Owner == Me) groups[i].Add(e.Id); if (groups[i].Count > 0) Note("Gruppe " + i + " gesetzt.", Color.white); }
                else
                {
                    if (!Shift) Selection.Clear();
                    foreach (int id in groups[i]) { var e = W.Get(id); if (e != null && !Selection.Contains(e)) Selection.Add(e); }
                    if (lastGroup == i && Time.unscaledTime - lastGroupAt < .35f && Selection.Count > 0) Rig.JumpTo(Selection[0].X * Util.F, Selection[0].Y * Util.F);
                    lastGroup = i; lastGroupAt = Time.unscaledTime;
                }
            }
            Hud.Hotkeys();
        }
        static bool Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        public int IdleCount { get { int n = 0; foreach (var u in W.Units) if (u.Owner == Me && u.Kind == Kind.Settler && u.Order == Order.Idle) n++; return n; } }
        public void SelectIdle() => Cycle(W.Units.FindAll(u => u.Owner == Me && u.Kind == Kind.Settler && u.Order == Order.Idle), ref idleIndex);
        void Cycle(List<Entity> l, ref int i)
        {
            if (l.Count == 0) return;
            var e = l[i++ % l.Count]; Selection.Clear(); Selection.Add(e); Rig.JumpTo(e.X * Util.F, e.Y * Util.F);
        }
        public void DeleteSelected()
        {
            // Zur Sicherheit immer nur eines auf einmal, außer mit Umschalt
            var own = Selection.FindAll(e => e.Owner == Me);
            if (own.Count == 0) return;
            if (Shift) Issue(Cmd.Delete); else { int id = own[0].Id; Issue(Cmd.Delete, who: e => e.Id == id); }
        }

        // ------------------------------------------------------------ Maus
        /// <summary>Was liegt unter dem Zeiger? Einheiten nach Bildschirmabstand, Gebäude über die Sichtlinie.</summary>
        Entity Pick(Vector2 m)
        {
            Entity best = null; float bd = 1e9f; float reach = Mathf.Max(18, Screen.height * .9f / Rig.Distance);
            foreach (var u in W.Units)
            {
                if (!View.Shown(u)) continue;
                var s = Rig.Cam.WorldToScreenPoint(View.PosOf(u, Client.Alpha) + Vector3.up * .45f);
                float d = ((Vector2)s - m).magnitude;
                if (s.z > 0 && d < reach && d < bd) { bd = d; best = u; }
            }
            if (best != null) return best;
            var ray = Rig.Cam.ScreenPointToRay(m);
            for (float h = 3.2f; h >= 0; h -= .2f)
            {
                var p = ray.origin + ray.direction * ((h - ray.origin.y) / ray.direction.y);
                int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.z);
                if (!W.InMap(x, z)) continue;
                var e = W.Get(W.Occ[z * W.Size + x]);
                if (e != null && WorldView.HeightOf(e) * .85f >= h && View.Vision.Explored(x, z) && View.Shown(e)) return e;
            }
            return null;
        }

        void Mouse(bool over)
        {
            Vector2 m = Input.mousePosition;
            if (Input.GetMouseButtonDown(0) && !over)
            {
                if (Placing != Kind.None) { StartPlace(m); return; }
                if (AttackMode) { AttackMode = false; if (Rig.Ground(m, out var g)) { var t = Pick(m); if (t != null && W.Hostile(Me, t.Owner)) Issue(Cmd.Attack, t.Id); else Issue(Cmd.AttackMove, 0, Fix(g.x), Fix(g.z)); View.Ping(g, true); Sound.I.Play(Sfx.Order, .5f); } return; }
                Dragging = true; DragStart = m;
            }
            if (Placing != Kind.None && wallDrag && Input.GetMouseButtonUp(0)) { FinishWall(m); return; }
            if (Dragging && Input.GetMouseButtonUp(0)) { Dragging = false; if ((m - DragStart).magnitude > 8) BoxSelect(DragStart, m); else ClickSelect(m); }
            if (Input.GetMouseButtonDown(1) && !over)
            {
                if (Placing != Kind.None || AttackMode) { Placing = Kind.None; AttackMode = false; wallDrag = false; return; }
                if (Rig.Ground(m, out var g)) Context(g, Pick(m));
            }
        }
        static int Fix(float v) => Mathf.RoundToInt(v * Defs.One);

        /// <summary>Rechtsklick auf Ort oder Ziel; auch von der Übersichtskarte aufgerufen.</summary>
        public void Context(Vector3 g, Entity t)
        {
            if (Selection.Count == 0 || Selection[0].Owner != Me) return;
            if (Selection.TrueForAll(e => e.IsBuilding)) { Issue(Cmd.Rally, t != null ? t.Id : 0, Fix(g.x), Fix(g.z)); View.Ping(g, false); return; }
            Predicate<Entity> settler = e => e.Kind == Kind.Settler, rest = e => e.IsUnit && e.Kind != Kind.Settler;
            bool hostile = t != null && W.Hostile(Me, t.Owner) && t.Kind != Kind.Marker;
            if (hostile) Issue(Cmd.Attack, t.Id);
            else
            {
                bool work = true;
                if (t != null && t.Yields != Res.None && t.Owner < 0) Issue(Cmd.Gather, t.Id, who: settler);
                else if (t != null && t.IsBuilding && t.Built && t.Kind == Kind.Field && t.Owner == Me && t.Hp >= t.MaxHp) Issue(Cmd.Gather, t.Id, who: settler);
                else if (t != null && t.IsBuilding && t.Kind != Kind.Gate | !t.Built) Issue(Cmd.Assist, t.Id, who: settler);
                else if (t != null && t.IsUnit && W.TeamOf(t.Owner) == P.Team && Selection.Exists(e => e.Kind == Kind.Healer)) { Issue(Cmd.Assist, t.Id, who: e => e.Kind == Kind.Healer); rest = e => e.IsUnit && e.Kind != Kind.Healer; }
                else work = false;
                if (work) Issue(Cmd.Move, 0, Fix(g.x), Fix(g.z), who: rest); else Issue(Cmd.Move, 0, Fix(g.x), Fix(g.z), who: e => e.IsUnit);
            }
            View.Ping(g, hostile); Sound.I.Play(Sfx.Order, .45f);
        }

        void ClickSelect(Vector2 m)
        {
            var e = Pick(m);
            bool twice = e != null && e.Id == lastClickId && Time.unscaledTime - lastClick < .35f;
            lastClick = Time.unscaledTime; lastClickId = e == null ? 0 : e.Id;
            if (twice && e.Owner == Me)
            {
                Selection.Clear();
                foreach (var o in e.IsUnit ? W.Units : W.Buildings)
                {
                    if (o.Owner != Me || o.Kind != e.Kind) continue;
                    var s = Rig.Cam.WorldToScreenPoint(View.PosOf(o, 1));
                    if (s.z > 0 && s.x > 0 && s.y > 0 && s.x < Screen.width && s.y < Screen.height) Selection.Add(o);
                }
                return;
            }
            if (Shift && e != null && e.Owner == Me && Selection.TrueForAll(o => o.Owner == Me && o.IsUnit == e.IsUnit)) { if (!Selection.Remove(e)) Selection.Add(e); return; }
            Selection.Clear();
            if (e != null) { Selection.Add(e); Sound.I.Play(Sfx.Click, .5f); }
        }
        void BoxSelect(Vector2 a, Vector2 b)
        {
            var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            if (!Shift) Selection.Clear(); else Selection.RemoveAll(e => e.Owner != Me || !e.IsUnit);
            foreach (var u in W.Units)
            {
                if (u.Owner != Me || Selection.Contains(u)) continue;
                var s = Rig.Cam.WorldToScreenPoint(View.PosOf(u, Client.Alpha) + Vector3.up * .4f);
                if (s.z > 0 && r.Contains(s)) Selection.Add(u);
            }
        }

        // ------------------------------------------------------------ Bauplatz
        bool Tile(Vector2 m, Kind k, out Vector2Int t)
        {
            t = default; if (!Rig.Ground(m, out var g)) return false;
            float o = (Defs.Get(k).Size - 1) * .5f; t = new Vector2Int(Mathf.FloorToInt(g.x - o), Mathf.FloorToInt(g.z - o));
            return true;
        }
        bool Allowed(Kind k, Vector2Int t)
        {
            int s = Defs.Get(k).Size;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) if (!View.Vision.Explored(t.x + x, t.y + y)) return false;
            return W.CanPlace(Me, k, t.x, t.y);
        }
        void StartPlace(Vector2 m)
        {
            if (!Tile(m, Placing, out var t)) return;
            if (Placing == Kind.Wall) { wallFrom = t; wallDrag = true; return; }
            if (!Allowed(Placing, t)) { Denied("Hier kann nicht gebaut werden."); return; }
            if (!W.CanPay(Me, W.CostOf(Me, Placing))) { Denied("Nicht genug Rohstoffe."); Placing = Kind.None; return; }
            Issue(Cmd.Build, 0, t.x, t.y, (byte)Placing, Shift, e => e.Kind == Kind.Settler);
            Sound.I.Play(Sfx.Order, .5f);
            if (!Shift) Placing = Kind.None;
        }
        List<Vector2Int> Line(Vector2Int a, Vector2Int b)
        {
            var l = new List<Vector2Int>(); int x = a.x, y = a.y;
            l.Add(a);
            // Treppenförmig, damit diagonal keine Lücken bleiben
            while ((x != b.x || y != b.y) && l.Count < 60)
            {
                if (Mathf.Abs(b.x - x) >= Mathf.Abs(b.y - y)) x += Math.Sign(b.x - x); else y += Math.Sign(b.y - y);
                l.Add(new Vector2Int(x, y));
            }
            return l;
        }
        void FinishWall(Vector2 m)
        {
            wallDrag = false;
            if (!Tile(m, Kind.Wall, out var t)) return;
            foreach (var p in Line(wallFrom, t)) if (Allowed(Kind.Wall, p)) Issue(Cmd.Build, 0, p.x, p.y, (byte)Kind.Wall, true, e => e.Kind == Kind.Settler);
            Sound.I.Play(Sfx.Order, .5f);
            if (!Shift) Placing = Kind.None;
        }
        void Ghost(bool hide)
        {
            if (Placing != Kind.None && !Selection.Exists(e => e.Kind == Kind.Settler && e.Owner == Me)) { Placing = Kind.None; wallDrag = false; }
            if (Placing != ghostKind) { foreach (var g in ghosts) Destroy(g); ghosts.Clear(); ghostKind = Placing; }
            var spots = new List<Vector2Int>();
            if (Placing != Kind.None && !hide && Tile(Input.mousePosition, Placing, out var t)) { if (wallDrag) spots = Line(wallFrom, t); else spots.Add(t); }
            while (ghosts.Count < spots.Count)
            {
                var g = new GameObject("Bauplatz"); g.transform.SetParent(transform); g.transform.rotation = Quaternion.Euler(0, 180, 0);
                ModelCache.Spawn(ModelCache.Get(Placing, Me, P.Faction, 0), g.transform, ghostOk); ghosts.Add(g);
            }
            for (int i = 0; i < ghosts.Count; i++)
            {
                bool on = i < spots.Count; ghosts[i].SetActive(on); if (!on) continue;
                float h = Defs.Get(Placing).Size * .5f; ghosts[i].transform.position = new Vector3(spots[i].x + h, .06f, spots[i].y + h);
                var mat = Allowed(Placing, spots[i]) ? ghostOk : ghostBad;
                foreach (var r in ghosts[i].GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
            }
        }
    }
}
