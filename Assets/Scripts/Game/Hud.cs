using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using UnityEngine;

namespace Grenzmark.Game
{
    sealed class Hud
    {
        readonly Match m; World W => m.W;
        public bool ShowHelp, ShowEnd; bool menu, options, chat, focusChat; string chatText = "";
        public bool Typing => chat; public bool Modal => menu || ShowHelp || ShowEnd;
        Texture2D map; Color32[] px; float mapAt = -9;
        const float BottomH = 178, MapR = 118;
        static readonly KeyCode[] Keys = { KeyCode.Q, KeyCode.W, KeyCode.E, KeyCode.R, KeyCode.T, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.F, KeyCode.G, KeyCode.Y, KeyCode.X, KeyCode.C, KeyCode.V, KeyCode.B };
        sealed class Card { public string Label, Info; public Kind Icon; public Cost Cost; public bool HasCost, Enabled = true; public Action Do; }
        readonly List<Card> cards = new List<Card>();

        public Hud(Match match) { m = match; map = new Texture2D(W.Size, W.Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; px = new Color32[W.Size * W.Size]; }
        public void Dispose() => UnityEngine.Object.Destroy(map);

        Rect Bottom => new Rect(0, Ui.H - BottomH, Ui.W, BottomH);
        Vector2 MapCenter => new Vector2(Ui.W - MapR - 12, Ui.H - MapR - 8);
        public bool MouseOver
        {
            get
            {
                var p = Ui.Mouse;
                return p.y < 36 || Bottom.Contains(p) || (p - MapCenter).magnitude < MapR + 6 || new Rect(Ui.W - 150, 40, 150, 34).Contains(p);
            }
        }
        public void ToggleMenu()
        {
            if (options) { options = false; return; }
            if (ShowHelp) { ShowHelp = false; return; }
            menu = !menu; if (m.Solo) m.Client.Paused = menu;
        }
        public void OpenChat() { chat = true; focusChat = true; chatText = ""; }

        // ------------------------------------------------------------ Befehlskarten
        void BuildCards()
        {
            cards.Clear();
            var sel = m.Selection; if (sel.Count == 0 || sel[0].Owner != m.Me || m.P.Defeated) return;
            var p = m.P;
            if (sel.Exists(e => e.Kind == Kind.Settler))
            {
                foreach (var k in Defs.Buildable)
                {
                    var d = Defs.Get(k); var kk = k;
                    cards.Add(new Card { Label = d.Name, Icon = k, Cost = W.CostOf(m.Me, k), HasCost = true, Enabled = p.Era >= d.Era, Info = d.Info + (p.Era < d.Era ? "\nBenötigt Epoche: " + Defs.EraNames[d.Era] : ""), Do = () => m.BeginPlace(kk) });
                }
                cards.Add(new Card { Label = "Halt", Info = "Alle Tätigkeiten abbrechen.", Do = () => m.Issue(Cmd.Stop) });
            }
            else if (sel[0].IsUnit)
            {
                cards.Add(new Card { Label = "Angriffs-\nmarsch", Info = "Zum Ziel ziehen und unterwegs jeden Feind bekämpfen.", Do = () => m.AttackMode = true });
                cards.Add(new Card { Label = "Halt", Info = "Stehen bleiben.", Do = () => m.Issue(Cmd.Stop) });
            }
            else if (sel[0].Built)
            {
                var b = sel[0];
                foreach (var k in b.Def.Trains)
                {
                    if (!W.Knows(m.Me, k)) continue;
                    var d = Defs.Get(k); var kk = k;
                    cards.Add(new Card { Label = d.Name, Icon = k, Cost = W.CostOf(m.Me, k), HasCost = true, Enabled = p.Era >= d.Era, Info = d.Info + Stats(d) + (p.Era < d.Era ? "\nBenötigt Epoche: " + Defs.EraNames[d.Era] : ""), Do = () => m.Train(kk) });
                }
                if (b.Kind == Kind.Market)
                    for (int i = 0; i < 6; i++)
                    {
                        int from = i < 3 ? i : 3, to = i < 3 ? 3 : i - 3;
                        cards.Add(new Card { Label = Defs.ResNames[from] + "\n→ " + Defs.ResNames[to], Info = $"{World.TradeLot} {Defs.ResNames[from]} gegen {W.TradeYield(m.Me)} {Defs.ResNames[to]} tauschen.", Do = () => m.Trade(from, to) });
                    }
                foreach (var t in b.Def.Techs)
                {
                    if (p.Has(t)) continue; var d = Defs.Get(t); var tt = t;
                    if (d.Requires != Tech.None && !p.Has(d.Requires)) continue;
                    cards.Add(new Card { Label = d.Name, Cost = d.Cost, HasCost = true, Enabled = W.TechAvailable(m.Me, t), Info = d.Info + (p.Era < d.Era ? "\nBenötigt Epoche: " + Defs.EraNames[d.Era] : ""), Do = () => m.Research(tt) });
                }
            }
        }
        static string Stats(Def d) => $"\nLeben {d.Hp}  Angriff {d.Attack}  Rüstung {d.Armor}/{d.PierceArmor}" + (d.Range > 2000 ? $"  Reichweite {d.Range / 1024f:0.#}" : "") + $"  Bevölkerung {d.Pop}";
        public void Hotkeys()
        {
            if (Input.GetKey(KeyCode.LeftControl)) return;
            BuildCards();
            for (int i = 0; i < cards.Count && i < Keys.Length; i++)
                if (Input.GetKeyDown(Keys[i])) { if (cards[i].Enabled) cards[i].Do(); else m.Denied("Noch nicht verfügbar."); return; }
        }

        // ------------------------------------------------------------ Zeichnen
        public void Draw()
        {
            Ui.Begin();
            if (m.Client.CatchingUp)
            {
                Ui.Rect(new Rect(0, 0, Ui.W, Ui.H), new Color(.05f, .06f, .07f)); int t = W.Tick / 20;
                GUI.Label(new Rect(0, Ui.H / 2 - 60, Ui.W, 40), "Du steigst in eine laufende Partie ein …", Ui.CenterHead);
                GUI.Label(new Rect(0, Ui.H / 2 - 10, Ui.W, 30), $"Spielzeit {t / 60:00}:{t % 60:00} nachgeholt, noch {m.Client.BehindTurns / 10} Sekunden Spielzeit", Ui.Center);
                if (Ui.Btn(new Rect(Ui.W / 2 - 90, Ui.H / 2 + 50, 180, 40), "Abbrechen")) App.I.Leave();
                return;
            }
            HealthBars(); DragBox(); TopBar(); LogLines();
            GUI.Box(Bottom, GUIContent.none, Ui.Panel);
            BuildCards(); string tip = CardGrid(); Info(); Minimap(); Points();
            if (tip != null) { float h = Ui.Text.CalcHeight(new GUIContent(tip), 340) + 18; var r = new Rect(8, Bottom.y - h - 6, 360, h); GUI.Box(r, GUIContent.none, Ui.Panel); GUI.Label(new Rect(r.x + 10, r.y + 8, 340, h), tip, Ui.Text); }
            Chat();
            if (m.Client.WaitingFor != "") Banner("Warte auf " + m.Client.WaitingFor + " …");
            else if (m.Client.Paused && !menu) Banner("Pause (P)");
            else if (m.AttackMode) Banner("Ziel für den Angriffsmarsch wählen");
            if (ShowHelp) Help(() => ShowHelp = false); else if (menu) Menu(); else if (ShowEnd) End();
        }
        void Banner(string s) => Ui.Shadow(new Rect(Ui.W / 2 - 300, 120, 600, 40), s, Ui.Center, Ui.Gold);

        void TopBar()
        {
            Ui.Rect(new Rect(0, 0, Ui.W, 34), new Color(.1f, .09f, .08f, .92f));
            var p = m.P; var dots = new[] { new Color(.9f, .35f, .45f), new Color(.6f, .42f, .25f), new Color(.72f, .7f, .64f), new Color(.8f, .9f, 1f) };
            float x = 12;
            for (int i = 0; i < 4; i++)
            {
                int on = 0; foreach (var u in W.Units) if (u.Owner == m.Me && u.Kind == Kind.Settler && (u.Order == Order.Gather || u.Order == Order.Return) && (int)u.Carry == i) on++;
                Ui.Rect(new Rect(x, 11, 12, 12), dots[i]); GUI.Label(new Rect(x + 18, 8, 150, 24), $"{Defs.ResNames[i]} {p.Stock[i]}  <{on}>", Ui.Text); x += 158;
            }
            var pop = p.Pop >= p.PopCap ? new Color(1, .5f, .4f) : Color.white;
            Ui.Shadow(new Rect(x, 8, 160, 24), $"Bevölkerung {p.Pop}/{p.PopCap}", Ui.Text, pop); x += 165;
            GUI.Label(new Rect(x, 8, 260, 24), $"Epoche: {Defs.EraNames[p.Era]}", Ui.Text);
            int s = W.Tick / 20; string sp = m.Client.Speed != 1 ? $"  ×{m.Client.Speed:0.#}" : "";
            GUI.Label(new Rect(Ui.W - 240, 5, 130, 24), $"{s / 60:00}:{s % 60:00}{sp}", Ui.Right);
            if (Ui.Btn(new Rect(Ui.W - 98, 4, 92, 26), "Menü")) ToggleMenu();
            int idle = m.IdleCount;
            if (idle > 0 && Ui.Btn(new Rect(Ui.W - 146, 42, 140, 28), $"Untätig: {idle} (Tab)")) m.SelectIdle();
        }
        void Points()
        {
            if (W.Setup.PointLimit <= 0) return;
            float y = 44; var done = new bool[GameSetup.MaxPlayers];
            foreach (var p in W.Players)
            {
                if (!p.Active || done[p.Team]) continue; done[p.Team] = true;
                float f = Mathf.Clamp01(W.TeamPoints[p.Team] / (float)W.Setup.PointLimit); var r = new Rect(12, y, 210, 18);
                Ui.Rect(r, new Color(0, 0, 0, .55f)); Ui.Rect(new Rect(r.x, r.y, r.width * f, r.height), Util.Team(p.Id) * new Color(1, 1, 1, .75f));
                string names = ""; foreach (var q in W.Players) if (q.Active && q.Team == p.Team) names += (names == "" ? "" : " + ") + q.Name;
                Ui.Shadow(new Rect(18, y + 1, 230, 18), $"{names}: {W.TeamPoints[p.Team]}/{W.Setup.PointLimit}", Ui.Small, Color.white); y += 21;
            }
        }
        void LogLines()
        {
            float y = Bottom.y - 30;
            for (int i = m.Log.Count - 1; i >= 0; i--)
            {
                var (t, at, c) = m.Log[i]; float age = Time.unscaledTime - at; if (age > 10) break;
                c.a = Mathf.Clamp01(10 - age); Ui.Shadow(new Rect(Ui.W / 2 - 330, y, 660, 22), t, Ui.Center, c); y -= 22;
            }
        }
        void HealthBars()
        {
            foreach (var e in m.Selection) if (e.Owner >= 0 && e.Kind != Kind.Marker) Bar(e);
            foreach (var u in W.Units) if (u.Hp < u.MaxHp && !m.Selection.Contains(u) && m.View.Shown(u)) Bar(u);
            foreach (var b in W.Markers)
                if (b.Capture > 0 && m.View.Shown(b) && Screen_(b, out var p)) { Ui.Rect(new Rect(p.x - 31, p.y - 1, 62, 8), Color.black); Ui.Rect(new Rect(p.x - 30, p.y, .6f * b.Capture, 6), Util.Team(b.CaptureBy)); }
        }
        bool Screen_(Entity e, out Vector2 p)
        {
            var s = m.Rig.Cam.WorldToScreenPoint(m.View.PosOf(e, m.Client.Alpha) + Vector3.up * (WorldView.HeightOf(e) + .2f));
            p = new Vector2(s.x, Screen.height - s.y) / Ui.Scale; return s.z > 0;
        }
        void Bar(Entity e)
        {
            if (!Screen_(e, out var p)) return;
            float w = e.IsUnit ? 26 : 26 + e.Size * 14, f = Mathf.Clamp01(e.Hp / (float)e.MaxHp);
            Ui.Rect(new Rect(p.x - w / 2 - 1, p.y - 1, w + 2, 6), new Color(0, 0, 0, .7f)); Ui.Rect(new Rect(p.x - w / 2, p.y, w * f, 4), Color.Lerp(new Color(.9f, .25f, .2f), new Color(.4f, .85f, .35f), f));
        }
        void DragBox()
        {
            if (!m.Dragging) return;
            Vector2 a = new Vector2(m.DragStart.x, Screen.height - m.DragStart.y) / Ui.Scale, b = Ui.Mouse; if ((a - b).magnitude < 6) return;
            var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)); var c = new Color(1, 1, .8f, .9f);
            Ui.Rect(r, new Color(1, 1, .8f, .1f)); Ui.Rect(new Rect(r.x, r.y, r.width, 1), c); Ui.Rect(new Rect(r.x, r.yMax, r.width, 1), c); Ui.Rect(new Rect(r.x, r.y, 1, r.height), c); Ui.Rect(new Rect(r.xMax, r.y, 1, r.height), c);
        }

        string CardGrid()
        {
            string tip = null; const float S = 54;
            for (int i = 0; i < cards.Count && i < 15; i++)
            {
                var c = cards[i]; var r = new Rect(10 + i % 5 * (S + 3), Bottom.y + 6 + i / 5 * (S + 2), S, S);
                bool pay = !c.HasCost || W.CanPay(m.Me, c.Cost);
                bool old = GUI.enabled; GUI.enabled = c.Enabled; if (!pay) GUI.color = new Color(1, .65f, .6f);
                if (GUI.Button(r, GUIContent.none, Ui.Slot)) c.Do();
                if (c.Icon != Kind.None) GUI.DrawTexture(new Rect(r.x + 5, r.y + 5, S - 10, S - 10), Icons.Get(c.Icon, m.Me, m.P.Faction)); else GUI.Label(new Rect(r.x + 2, r.y + 10, S - 4, S - 12), c.Label, Ui.Slot2);
                GUI.color = Color.white; GUI.enabled = old;
                Ui.Shadow(new Rect(r.x + 4, r.y + 2, 20, 14), Keys[i].ToString(), Ui.Small, Ui.Gold);
                if (r.Contains(Event.current.mousePosition))
                {
                    tip = c.Label.Replace("-\n", "").Replace("\n", " ") + $"  [{Keys[i]}]\n";
                    if (c.HasCost) { string k = ""; for (int j = 0; j < 4; j++) if (c.Cost[j] > 0) k += (k == "" ? "" : ", ") + c.Cost[j] + " " + Defs.ResNames[j]; tip += "Kosten: " + k + "\n"; }
                    tip += c.Info;
                }
            }
            return tip;
        }

        void Info()
        {
            var sel = m.Selection; float x = 312, y = Bottom.y + 10; if (sel.Count == 0) { GUI.Label(new Rect(x, y, 420, 60), "Nichts ausgewählt.\nLinksklick wählt aus, Rechtsklick erteilt Befehle. F1: Hilfe", Ui.Small); return; }
            if (sel.Count > 1)
            {
                var kinds = new SortedDictionary<Kind, List<Entity>>(); foreach (var e in sel) { if (!kinds.TryGetValue(e.Kind, out var l)) kinds[e.Kind] = l = new List<Entity>(); l.Add(e); }
                GUI.Label(new Rect(x, y, 300, 24), sel.Count + " ausgewählt", Ui.Head); int i = 0;
                foreach (var kv in kinds)
                {
                    var r = new Rect(x + i++ * 68, y + 34, 64, 78);
                    if (GUI.Button(r, kv.Value.Count.ToString(), Ui.Slot)) { bool drop = Input.GetKey(KeyCode.LeftShift); var k = kv.Key; sel.RemoveAll(e => (e.Kind == k) == drop); return; }
                    GUI.DrawTexture(new Rect(r.x + 5, r.y + 3, 54, 54), Icons.Get(kv.Key, m.Me, m.P.Faction));
                }
                GUI.Label(new Rect(x, y + 120, 420, 20), "Klick: nur diese Art, Umschalt+Klick: diese Art abwählen", Ui.Small);
                return;
            }
            var s = sel[0]; var f = s.Owner < 0 ? Faction.Talweber : W.Players[s.Owner].Faction;
            GUI.DrawTexture(new Rect(x, y, 90, 90), Icons.Get(s.Kind, s.Owner, f));
            GUI.Label(new Rect(x + 102, y, 330, 26), s.Def.Name, Ui.Head);
            string t = s.Owner >= 0 ? W.Players[s.Owner].Name + " · " + Defs.FactionNames[(int)f] : s.Kind == Kind.Marker ? "Noch in niemandes Hand" : "Vorrat: " + s.Amount;
            if (s.Kind == Kind.Marker) t += "\nZum Einnehmen Krieger in die Nähe stellen. Bringt laufend Silber und Siegpunkte.";
            else if (s.Owner >= 0)
            {
                t += $"\nLeben {s.Hp}/{s.MaxHp}";
                if (s.Def.Attack > 0) t += $"   Angriff {W.AttackOf(s)}   Rüstung {W.ArmorOf(s, false)}/{W.ArmorOf(s, true)}" + (s.Def.Pierce || s.Kind == Kind.Catapult ? $"   Reichweite {W.RangeOf(s) / 1024f:0.#}" : "");
                if (s.CarryAmount > 0) t += $"\nTrägt {s.CarryAmount} {Defs.ResNames[(int)s.Carry]}";
                if (!s.Built) t += $"\nIm Bau: {100 * s.Progress / s.Def.BuildTicks} %";
            }
            GUI.Label(new Rect(x + 102, y + 30, 400, 80), t, Ui.Text);
            if (s.Queue != null && s.Owner == m.Me && s.Queue.Count > 0)
            {
                for (int i = 0; i < s.Queue.Count; i++)
                {
                    var q = s.Queue[i]; var r = new Rect(x + i * 46, y + 106, 44, 44);
                    if (GUI.Button(r, q.Kind == Kind.None ? "✦" : "", Ui.Slot)) m.Issue(Cmd.CancelQueue, arg: (byte)i);
                    if (q.Kind != Kind.None) GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, 38, 38), Icons.Get(q.Kind, m.Me, f));
                }
                var h = s.Queue[0]; float d = 1 - h.Left / (float)h.Total; Ui.Rect(new Rect(x, y + 153, 300, 7), Color.black); Ui.Rect(new Rect(x, y + 153, 300 * d, 7), Ui.Gold);
                GUI.Label(new Rect(x + 308, y + 148, 240, 20), (h.Kind != Kind.None ? Defs.Get(h.Kind).Name : Defs.Get(h.Tech).Name) + $" {d * 100:0} %", Ui.Small);
            }
        }

        // ------------------------------------------------------------ Übersichtskarte
        void Minimap()
        {
            if (Time.unscaledTime - mapAt > .3f && Event.current.type == EventType.Repaint) { mapAt = Time.unscaledTime; PaintMap(); }
            var c = MapCenter; float side = MapR * 1.41f;
            Ui.Rect(new Rect(Ui.W - MapR * 2 - 24, Bottom.y, MapR * 2 + 24, BottomH), new Color(.13f, .12f, .11f, 1));
            var old = GUI.matrix; GUIUtility.RotateAroundPivot(-m.Rig.Yaw, c);
            var r = new Rect(c.x - side / 2, c.y - side / 2, side, side);
            Ui.Rect(new Rect(r.x - 3, r.y - 3, side + 6, side + 6), new Color(.45f, .38f, .26f)); GUI.DrawTexture(r, map);
            var f = m.Rig.Focus / W.Size; float w = m.Rig.Distance * 1.1f / W.Size * side, h = w * .6f; var fc = new Vector2(r.x + f.x * side, r.yMax - f.z * side);
            GUI.matrix = old;
            // Sichtausschnitt bleibt am Bildschirm ausgerichtet
            fc = Spin(fc - c, -m.Rig.Yaw) + c; var v = new Rect(fc.x - w / 2, fc.y - h / 2, w, h); var col = new Color(1, 1, 1, .8f);
            Ui.Rect(new Rect(v.x, v.y, w, 1), col); Ui.Rect(new Rect(v.x, v.yMax, w, 1), col); Ui.Rect(new Rect(v.x, v.y, 1, h), col); Ui.Rect(new Rect(v.xMax, v.y, 1, h), col);

            var e = Event.current;
            if (Modal || e.type != EventType.MouseDown && e.type != EventType.MouseDrag) return;
            var q = Spin(e.mousePosition - c, m.Rig.Yaw) / side; if (Mathf.Abs(q.x) > .5f || Mathf.Abs(q.y) > .5f) return;
            var world = new Vector3((q.x + .5f) * W.Size, 0, (.5f - q.y) * W.Size);
            if (e.button == 0) m.Rig.JumpTo(world.x, world.z); else if (e.button == 1 && e.type == EventType.MouseDown) m.Context(world, null);
            e.Use();
        }
        static Vector2 Spin(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        void PaintMap()
        {
            var st = m.View.Vision.State; int n = W.Size;
            for (int i = 0; i < px.Length; i++)
            {
                if (st[i] == 0) { px[i] = new Color32(12, 12, 14, 255); continue; }
                var g = W.Ground[i]; Color c = g == Ground.Water ? new Color(.25f, .55f, .68f) : g == Ground.Dirt ? new Color(.62f, .53f, .36f) : new Color(.45f, .6f, .3f);
                var o = W.Get(W.Occ[i]);
                if (o != null) { if (o.Kind == Kind.Tree) c = new Color(.16f, .36f, .22f); else if (o.Kind == Kind.SilverRock) c = new Color(.85f, .92f, 1); else if (o.Kind == Kind.StoneRock) c = new Color(.7f, .68f, .62f); else if (o.Kind == Kind.Berries) c = new Color(.85f, .3f, .5f); else if (o.IsBuilding && m.View.Shown(o)) c = Util.Team(o.Owner); }
                px[i] = st[i] == 1 ? c * .6f + new Color(0, 0, 0, 1) : c;
            }
            void Dot(int x, int y, int r, Color c) { for (int b = y - r; b <= y + r; b++) for (int a = x - r; a <= x + r; a++) if (a >= 0 && b >= 0 && a < n && b < n) px[b * n + a] = c; }
            foreach (var k in W.Markers) if (m.View.Shown(k) && m.View.Vision.Explored(k.TX, k.TY)) { Dot(k.TX, k.TY, 2, Color.black); Dot(k.TX, k.TY, 1, Util.Team(k.Owner)); }
            foreach (var u in W.Units) if (m.View.Shown(u)) Dot(u.X >> 10, u.Y >> 10, 0, Color.Lerp(Util.Team(u.Owner), Color.white, .35f));
            map.SetPixels32(px); map.Apply(false);
        }

        // ------------------------------------------------------------ Fenster
        void Chat()
        {
            if (!chat) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { if (chatText.Trim() != "") m.Client.Say(chatText); App.I.StartCoroutine(Later(() => chat = false)); GUIUtility.keyboardControl = 0; e.Use(); return; }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { App.I.StartCoroutine(Later(() => chat = false)); GUIUtility.keyboardControl = 0; e.Use(); return; }
            GUI.SetNextControlName("chat"); chatText = GUI.TextField(new Rect(Ui.W / 2 - 250, Bottom.y - 250, 500, 30), chatText, 160, Ui.Field);
            if (focusChat) { GUI.FocusControl("chat"); if (e.type == EventType.Repaint) focusChat = false; }
        }
        // Erst im nächsten Bild schließen, sonst löst dieselbe Taste gleich wieder etwas aus
        static System.Collections.IEnumerator Later(Action a) { yield return null; yield return null; a(); }

        static Rect Window(float w, float h) { Ui.Rect(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, .5f)); var r = new Rect((Ui.W - w) / 2, (Ui.H - h) / 2, w, h); GUI.Box(r, GUIContent.none, Ui.Panel); return r; }
        void Menu()
        {
            if (options) { var o = Window(560, 420); App.DrawOptions(new Rect(o.x + 30, o.y + 20, 500, 330)); if (Ui.Btn(new Rect(o.x + 180, o.yMax - 54, 200, 38), "Zurück")) options = false; return; }
            var r = Window(340, 380); GUI.Label(new Rect(r.x, r.y + 14, r.width, 34), "Pause", Ui.CenterHead); float y = r.y + 62;
            bool B(string s, bool on = true) { bool h = Ui.Btn(new Rect(r.x + 40, y, 260, 40), s, on); y += 50; return h; }
            if (B("Weiterspielen")) ToggleMenu();
            if (B("Spiel speichern", m.Solo && !W.Over)) App.I.SaveGame();
            if (B("Optionen")) options = true;
            if (B("Steuerung")) { ToggleMenu(); ShowHelp = true; }
            if (B("Aufgeben", !m.P.Defeated && !W.Over)) { m.Client.Issue(new Command { Type = Cmd.Resign }); ToggleMenu(); }
            if (B("Zum Hauptmenü")) App.I.Leave();
        }
        void End()
        {
            var r = Window(760, 540); bool won = W.Over && W.WinnerTeam == m.P.Team;
            GUI.Label(new Rect(r.x, r.y + 16, r.width, 60), won ? "Sieg!" : W.Over ? "Niederlage" : "Du bist besiegt", Ui.Big); float y = r.y + 96;
            void Row(string a, string b, string c, string d, string e, Color col) { Ui.Shadow(new Rect(r.x + 30, y, 230, 24), a, Ui.Text, col); GUI.Label(new Rect(r.x + 270, y, 130, 24), b, Ui.Text); GUI.Label(new Rect(r.x + 400, y, 100, 24), c, Ui.Text); GUI.Label(new Rect(r.x + 500, y, 100, 24), d, Ui.Text); GUI.Label(new Rect(r.x + 600, y, 130, 24), e, Ui.Text); y += 32; }
            Row("Spieler", "Epoche", "Besiegt", "Verluste", "Siegpunkte", Ui.Gold);
            foreach (var p in W.Players) if (p.Active) Row(p.Name + (p.Defeated ? " (besiegt)" : ""), Defs.EraNames[p.Era], p.Kills.ToString(), p.Losses.ToString(), W.TeamPoints[p.Team].ToString(), Util.Team(p.Id));
            if (Ui.Btn(new Rect(r.x + 130, r.yMax - 60, 230, 40), "Weiter zusehen")) ShowEnd = false; if (Ui.Btn(new Rect(r.x + 400, r.yMax - 60, 230, 40), "Zum Hauptmenü")) App.I.Leave();
        }
        public static void Help(Action close)
        {
            var r = Window(860, 640); GUI.Label(new Rect(r.x + 30, r.y + 16, 700, 34), "Steuerung und Regeln", Ui.Head);
            GUI.Label(new Rect(r.x + 30, r.y + 62, 390, 520),
                "Linksklick / Rahmen – auswählen\nDoppelklick – alle dieser Art im Bild\nUmschalt – Auswahl erweitern\nRechtsklick – gehen, sammeln, bauen, angreifen;\n    bei Gebäuden: Sammelpunkt setzen\nQ W E R T / A S D F G / Y X C V B – Befehlsfelder\nEntf – ausgewähltes abreißen / entlassen\nStrg+Zahl, Zahl – Gruppe setzen, wählen\n\nPfeiltasten, Bildrand, mittlere Maustaste – Kamera\nMausrad – Abstand,  Komma/Punkt – drehen, Pos1 – zurück\nTab – untätige Siedler,  H – Markhalle\nLeertaste – letzter Angriff\nEnter – Nachricht,  Esc – abbrechen / Menü\n\nNur im Einzelspiel:\nP – Pause,  + / − – Tempo,  F5 – speichern", Ui.Text);
            GUI.Label(new Rect(r.x + 440, r.y + 62, 390, 520),
                "Ziel\nJeder gegen jeden oder in Teams: Besiege alle Gegner oder erreiche mit Marksteinen die nötigen Siegpunkte. Einen Markstein nimmst du ein, indem nur deine Krieger in seiner Nähe stehen.\n\nWirtschaft\nSiedler sammeln Nahrung, Holz, Stein und Silber und bringen alles zur Markhalle oder zum Lagerhaus. Kurze Wege lohnen sich. Beeren sind schnell, aber endlich; Äcker bleiben. Hütten schaffen Wohnraum.\n\nKampf\nSpeerträger schlagen Berittene, Berittene schlagen Schützen, Schützen und Schildkämpfer schlagen Speerträger. Rammböcke und Steinwerfer brechen Mauern. Heilkundige versorgen Verletzte. Jedes Volk hat eine Spezialtruppe.\n\nHandel\nDer Handelsplatz tauscht Rohstoffe gegen Silber und zurück.\n\nEpochen\nIn der Markhalle steigst du von der Siedlung zur Mark und zum Reich auf.", Ui.Text);
            if (Ui.Btn(new Rect(r.x + 330, r.yMax - 54, 200, 38), "Schließen")) close();
        }
    }
}
