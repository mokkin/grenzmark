using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;
using UnityEngine;
using Motion = Grenzmark.Art.Motion;

namespace Grenzmark.Game
{
    /// <summary>Bildet die Simulation in der Szene ab. Liest nur, schreibt nie in die Welt.</summary>
    sealed class WorldView : MonoBehaviour
    {
        sealed class Visual
        {
            public Entity E; public GameObject Go; public Transform[] Parts; public ModelCache.Baked Model;
            public float Yaw, Phase; public int Owner; public bool Seen; public float DeadAt = -1;
        }
        public World W; public Vision Vision; public Grenzmark.Art.Terrain Land; public int Me;
        readonly Dictionary<int, Visual> visuals = new Dictionary<int, Visual>();
        readonly List<Visual> dying = new List<Visual>();
        readonly List<int> gone = new List<int>();
        readonly HashSet<int> alive = new HashSet<int>();
        readonly Dictionary<int, Transform> shots = new Dictionary<int, Transform>();
        Material lit, ringMat, rallyMat, pingMat; Mesh ring, arrow, stone;
        readonly List<Transform> rings = new List<Transform>();
        Transform ping, rally; float pingAt = -9;
        Texture2D fog; Color32[] fogPx; float[] fogNow;
        int lastVision = -99;

        public void Init(GameClient c)
        {
            W = c.World; Me = c.Slot; Vision = new Vision(W, W.TeamOf(Me)); Land = new Grenzmark.Art.Terrain(W);
            lit = Util.Lit(); ringMat = Util.Overlay(new Color(1, 1, .85f, .85f)); rallyMat = Util.Overlay(new Color(.4f, 1, .9f, .8f)); pingMat = Util.Overlay(new Color(.5f, 1, .5f, .9f));
            var g = new GameObject("Gelände"); g.transform.SetParent(transform);
            g.AddComponent<MeshFilter>().sharedMesh = Util.ToMesh(Land.Build()); g.AddComponent<MeshRenderer>().sharedMaterial = lit;
            fog = new Texture2D(W.Size, W.Size, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            fogPx = new Color32[W.Size * W.Size]; fogNow = new float[fogPx.Length];
            Shader.SetGlobalTexture("_GmFog", fog); Shader.SetGlobalFloat("_GmFogScale", 1f / W.Size);
            ring = Util.Ring(.44f, .5f, 28);
            var a = new MeshData(); a.At(0, 0, -.25f, 0, 90).Box(.03f, .5f, .03f, new Rgb(0x6E4B33)); a.At(0, 0, .25f, 0, 90).Cone(.05f, 0, .12f, 4, new Rgb(0x9AA5AD)); arrow = Util.ToMesh(a);
            stone = Util.ToMesh(new MeshData().Blob(.17f, .16f, .17f, new Rgb(0x8C867A), 4, .2f));
            ping = Flat("Zielmarke", pingMat); rally = Flat("Sammelpunkt", rallyMat);
            Refresh();
        }
        Transform Flat(string n, Material m)
        {
            var g = new GameObject(n); g.transform.SetParent(transform);
            g.AddComponent<MeshFilter>().sharedMesh = ring; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.SetActive(false);
            return g.transform;
        }
        void OnDestroy() { Destroy(fog); Destroy(lit); Destroy(ringMat); Destroy(rallyMat); Destroy(pingMat); }

        public Vector3 PosOf(Entity e, float alpha)
        {
            float x = Mathf.Lerp(e.PX, e.X, alpha) * Util.F, z = Mathf.Lerp(e.PY, e.Y, alpha) * Util.F;
            return new Vector3(x, Mathf.Max(Land.Height(x, z), -.1f), z);
        }
        public static float HeightOf(Entity e) => ModelCache.Get(e.Kind, e.Owner, Faction.Talweber, 0).Source.Height;
        public bool Shown(Entity e) => e.Owner < 0 || W.TeamOf(e.Owner) == W.TeamOf(Me) || Vision.RevealAll || Vision.Visible(e) || e.Kind == Kind.Marker && Vision.Explored(e.TX, e.TY)
            || e.IsBuilding && visuals.TryGetValue(e.Id, out var v) && v.Seen;
        public void Ping(Vector3 p, bool hostile) { p.y = Land.Height(p.x, p.z) + .04f; ping.position = p; pingAt = Time.time; pingMat.SetColor("_Tint", hostile ? new Color(1, .35f, .2f, .9f) : new Color(.5f, 1, .5f, .9f)); }

        /// <summary>Gleicht Objekte mit der Welt ab (nach jedem Tick bzw. jedem Bild günstig genug).</summary>
        void Refresh()
        {
            alive.Clear();
            Sync(W.Nodes); Sync(W.Markers); Sync(W.Buildings); Sync(W.Units);
            gone.Clear();
            foreach (var kv in visuals) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone)
            {
                var v = visuals[id]; visuals.Remove(id);
                if (v.Go.activeSelf && v.E.Def.IsUnit | v.E.IsBuilding) { v.DeadAt = Time.time; dying.Add(v); } else Destroy(v.Go);
            }
        }
        void Sync(List<Entity> list)
        {
            foreach (var e in list)
            {
                alive.Add(e.Id);
                if (visuals.TryGetValue(e.Id, out var v)) { if (v.Owner == e.Owner) continue; Destroy(v.Go); }
                v = new Visual { E = e, Owner = e.Owner, Go = new GameObject(e.Def.Name), Yaw = e.IsUnit ? (e.Id * 77) % 360 : e.IsBuilding ? 180 : 0, Phase = e.Id };
                v.Go.transform.SetParent(transform);
                v.Model = ModelCache.Get(e.Kind, e.Owner, e.Owner < 0 ? Faction.Talweber : W.Players[e.Owner].Faction, e.Id);
                v.Parts = ModelCache.Spawn(v.Model, v.Go.transform, lit);
                v.Go.transform.SetPositionAndRotation(PosOf(e, 1), Quaternion.Euler(0, v.Yaw, 0));
                visuals[e.Id] = v;
            }
        }

        public void Tick(float alpha, List<Entity> selection)
        {
            if (W.Tick - lastVision >= 4 || W.Tick < lastVision) { lastVision = W.Tick; Vision.Update(); }
            UpdateFog();
            Refresh();
            float dt = Time.deltaTime;
            foreach (var v in visuals.Values)
            {
                var e = v.E;
                if (e.IsUnit)
                {
                    bool show = Shown(e);
                    if (v.Go.activeSelf != show) v.Go.SetActive(show);
                    if (show) Animate(v, alpha, dt);
                }
                else if (e.IsBuilding)
                {
                    if (!v.Seen && (W.TeamOf(e.Owner) == W.TeamOf(Me) || Vision.Visible(e))) v.Seen = true;
                    if (v.Go.activeSelf != v.Seen) v.Go.SetActive(v.Seen);
                    float grow = e.Built ? 1 : .12f + .8f * e.Progress / e.Def.BuildTicks;
                    if (!Mathf.Approximately(v.Go.transform.localScale.y, grow)) v.Go.transform.localScale = new Vector3(1, grow, 1);
                }
            }
            for (int i = dying.Count - 1; i >= 0; i--)
            {
                var v = dying[i]; float t = Time.time - v.DeadAt; var tr = v.Go.transform;
                if (t > 1.6f) { Destroy(v.Go); dying.RemoveAt(i); continue; }
                if (v.E.IsUnit) { tr.rotation = Quaternion.Euler(0, v.Yaw, Mathf.Min(1, t * 3) * 85); if (t > .8f) tr.position += Vector3.down * (dt * .5f); }
                else tr.localScale = new Vector3(1, Mathf.Max(.02f, 1 - t / 1.2f), 1);
            }
            Shots(alpha);
            Rings(alpha, selection);
        }

        void Animate(Visual v, float alpha, float dt)
        {
            var e = v.E; float dx = e.X - e.PX, dz = e.Y - e.PY, want = v.Yaw;
            bool moving = e.Moving && dx * dx + dz * dz > 60;
            if (moving) want = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
            else if (e.Target != 0) { var t = W.Get(e.Target); if (t != null && (t.X != e.X || t.Y != e.Y)) want = Mathf.Atan2(t.X - e.X, t.Y - e.Y) * Mathf.Rad2Deg; }
            v.Yaw = Mathf.LerpAngle(v.Yaw, want, 1 - Mathf.Exp(-12 * dt));
            v.Go.transform.SetPositionAndRotation(PosOf(e, alpha), Quaternion.Euler(0, v.Yaw, 0));
            bool horse = (e.Def.Tags & Tag.Mounted) != 0;
            v.Phase += dt * (moving ? horse ? 15 : 11 : 0);
            float swing = moving ? Mathf.Sin(v.Phase) * 38 : 0, since = W.Tick + alpha - e.LastAttackTick;
            float strike = since < 9 ? Mathf.Sin(since / 9 * Mathf.PI) : 0;
            for (int i = 1; i < v.Parts.Length; i++)
            {
                float a = 0;
                switch (v.Model.Source.Parts[i].Motion)
                {
                    case Motion.LegA: a = swing; break;
                    case Motion.LegB: a = -swing; break;
                    case Motion.Arm: a = e.Working ? -35 + 45 * Mathf.Sin(Time.time * 9 + e.Id) : horse ? strike * 12 : e.Kind == Kind.Archer ? -strike * 25 : strike * 75 - (moving ? swing * .3f : 0); break;
                    case Motion.Throw: a = strike * 85; break;
                }
                v.Parts[i].localRotation = Quaternion.Euler(a, 0, 0);
            }
        }

        void Shots(float alpha)
        {
            alive.Clear();
            foreach (var p in W.Projectiles)
            {
                if (!Vision.Visible(p.X1, p.Y1) && !Vision.Visible(p.X0, p.Y0)) continue;
                alive.Add(p.Id);
                bool big = p.Source == Kind.Catapult;
                if (!shots.TryGetValue(p.Id, out var t))
                {
                    var g = new GameObject("Geschoss"); g.transform.SetParent(transform);
                    g.AddComponent<MeshFilter>().sharedMesh = big ? stone : arrow; g.AddComponent<MeshRenderer>().sharedMaterial = lit;
                    shots[p.Id] = t = g.transform;
                }
                float k = Mathf.Clamp01((W.Tick + alpha - p.Born) / Mathf.Max(1, p.Lands - p.Born));
                float d = new Vector2(p.X1 - p.X0, p.Y1 - p.Y0).magnitude * Util.F, h0 = p.Source == Kind.Tower ? 2.1f : p.Source == Kind.Hall ? 2.4f : .6f;
                Vector3 At(float q) => new Vector3(Mathf.Lerp(p.X0, p.X1, q) * Util.F, Mathf.Lerp(h0, .4f, q) + d * (big ? .9f : .35f) * q * (1 - q), Mathf.Lerp(p.Y0, p.Y1, q) * Util.F);
                var pos = At(k); var dir = At(k + .03f) - pos;
                t.position = pos; if (dir.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(dir);
            }
            gone.Clear();
            foreach (var kv in shots) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { Destroy(shots[id].gameObject); shots.Remove(id); }
        }

        void Rings(float alpha, List<Entity> sel)
        {
            for (int i = 0; i < Mathf.Max(rings.Count, sel.Count); i++)
            {
                if (i >= rings.Count) rings.Add(Flat("Auswahl", ringMat));
                bool on = i < sel.Count;
                if (rings[i].gameObject.activeSelf != on) rings[i].gameObject.SetActive(on);
                if (!on) continue;
                var e = sel[i]; var p = PosOf(e, alpha); p.y += .05f;
                rings[i].position = p;
                float s = e.IsUnit ? (e.Def.Tags & (Tag.Mounted | Tag.Siege)) != 0 ? 1.25f : .8f : e.Size * 1.35f;
                rings[i].localScale = new Vector3(s, 1, s);
            }
            bool r = sel.Count == 1 && sel[0].HasRally && sel[0].Owner == Me;
            if (rally.gameObject.activeSelf != r) rally.gameObject.SetActive(r);
            if (r) { float x = sel[0].RallyX * Util.F, z = sel[0].RallyY * Util.F; rally.position = new Vector3(x, Land.Height(x, z) + .06f, z); rally.localScale = Vector3.one * (.7f + .1f * Mathf.Sin(Time.time * 5)); }
            float t = Time.time - pingAt; bool pg = t < .45f;
            if (ping.gameObject.activeSelf != pg) ping.gameObject.SetActive(pg);
            if (pg) ping.localScale = Vector3.one * (1.3f - t * 2.4f);
        }

        void UpdateFog()
        {
            float k = 1 - Mathf.Exp(-6 * Time.deltaTime);
            var s = Vision.State;
            for (int i = 0; i < s.Length; i++)
            {
                float want = s[i] == 2 ? 1 : s[i] == 1 ? .5f : 0;
                fogNow[i] += (want - fogNow[i]) * k;
                byte b = (byte)(fogNow[i] * 255); fogPx[i] = new Color32(b, b, b, 255);
            }
            fog.SetPixels32(fogPx); fog.Apply(false);
        }
    }
}
