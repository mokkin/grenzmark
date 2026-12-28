using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>
    /// Bewegte Einstellungen für ein Vorführvideo: FILM=25 lässt die Schauszenen von „siedlung“, „land“, „burg“, „sturm“ und „see“ laufen, statt sie anzuhalten; der Abschnitt „gefecht“ besteht nur aus einer Einstellung.
    /// Aufnehmen mit --write-movie ZIEL.avi --fixed-fps 25, dieselbe Zahl wie FILM. Die Zeilen „Schnitt“ nennen Name, erstes und letztes Bild jeder Einstellung.
    /// </summary>
    sealed partial class SelfTest
    {
        /// <summary>Bilder je Sekunde, 0 = es wird nicht gefilmt.</summary>
        static readonly int Film = OS.GetEnvironment("FILM") is { Length: > 0 } f ? f.ToInt() : 0;
        /// <summary>Wohin die Kamera sieht: Kartenpunkt, Abstand und Blickrichtung.</summary>
        readonly record struct Eye(float X, float Y, float Zoom, float Yaw);
        CanvasLayer shade;
        /// <summary>Zwischen den Einstellungen bleibt das Bild schwarz und die Landschaft ungezeichnet: Das spart Zeit und Platz, denn aufgenommen wird jedes Bild.</summary>
        void Dark(bool on)
        {
            if (shade == null) { var r = new ColorRect { Color = Colors.Black }; r.SetAnchorsPreset(Control.LayoutPreset.FullRect); shade = new CanvasLayer { Layer = 100 }; shade.AddChild(r); AddChild(shade); }
            shade.Visible = on; GetViewport().Disable3D = on;
        }
        /// <summary>Eine Einstellung: Die Partie läuft im gewöhnlichen Tempo, die Kamera zieht weich von einem Blick zum anderen.</summary>
        async Task Reel(string name, float sec, Eye from, Eye to)
        {
            if (!Wants(name)) return; while (!Sound.I.Complete) { OS.DelayMsec(100); await Frames(1); }
            var m = App.I.Match; m.Selection.Clear(); m.Log.Clear(); App.Clean = true; m.View.Still = false; m.Client.Speed = 1; m.Client.Paused = false; Dark(false); RenderingServer.RenderLoopEnabled = true; int n = Mathf.RoundToInt(sec * Film); ulong first = 0;
            for (int i = -4; i <= n; i++)
            {
                float t = Mathf.Clamp(i / (float)n, 0, 1); t = Mathf.Lerp(t, Mathf.SmoothStep(0, 1, t), .6f); m.Rig.JumpTo(Mathf.Lerp(from.X, to.X, t), Mathf.Lerp(from.Y, to.Y, t)); m.Rig.Zoom(Mathf.Lerp(from.Zoom, to.Zoom, t)); m.Rig.Yaw = Mathf.Lerp(from.Yaw, to.Yaw, t);
                await Frames(1); if (i == 0) first = Engine.GetProcessFrames();
            }
            GD.Print($"  Schnitt: {name} {first} {Engine.GetProcessFrames()}"); m.Client.Paused = true; Dark(true); await Frames(2); RenderingServer.RenderLoopEnabled = !lazy; await Frames(1);
        }
        /// <summary>Zwei Haufen Fußvolk laufen aufeinander zu, jeder hat seinen Gegner; dahinter stehen Schützen, von der Seite kommen Reiter.</summary>
        async Task Clash()
        {
            const int N = 13; var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = .54f; int foe = m.Me == 1 ? 2 : 1; w.Players[m.Me].Era = w.Players[foe].Era = 3; var (ox, oy) = Cleared(w, 26);
            Entity U(Kind k, float x, float y, int owner, float yaw, int tough = 24) { var u = w.AddUnit(k, owner, (int)((ox + x) * 1024), (int)((oy + y) * 1024)); u.MaxHp = u.MaxHp * tough / 10; u.Hp = u.MaxHp; u.Course = (int)(yaw * 1024 / 360) & 1023; return u; }
            void Go(Entity u, Entity at) => w.Execute(new Command { Type = Cmd.Attack, Player = (byte)u.Owner, Ids = new[] { u.Id }, Target = at.Id }); float Stray(int i) => Art.MeshData.Hash(i, 517);
            var a = new List<Entity>(); var b = new List<Entity>(); var kinds = new[] { Kind.Swordsman, Kind.Spearman, Kind.Swordsman, Kind.Hammerer, Kind.Swordsman };
            for (int i = 0; i < N; i++) { float x = 6 + i * 1.08f; a.Add(U(kinds[i % 5], x + Stray(i) * .3f, 9.7f + Stray(i + 40) * .9f, m.Me, 90, i % 5 == 3 ? 6 : 24)); b.Add(U(kinds[(i + 2) % 5], x + .2f + Stray(i + 80) * .3f, 14.6f - Stray(i + 120) * .9f, foe, 270, i % 3 == 1 ? 4 : 24)); }
            for (int i = 0; i < N; i++) { Go(a[i], b[i]); Go(b[i], a[i]); if (i % 2 == 0) { Go(U(i % 4 == 0 ? Kind.Spearman : Kind.Swordsman, 6.4f + i * 1.08f, 8.1f + Stray(i + 160) * .7f, m.Me, 90), b[i]); Go(U(i % 4 == 0 ? Kind.Swordsman : Kind.Spearman, 6.7f + i * 1.08f, 16.2f - Stray(i + 200) * .7f, foe, 270), a[i]); } }
            for (int i = 0; i < 7; i++) { Go(U(i % 2 == 0 ? Kind.Crossbow : Kind.Archer, 6.8f + i * 1.8f, 5.9f + i % 2 * .7f, m.Me, 90), b[(i * 2 + 1) % N]); Go(U(Kind.Archer, 6.6f + i * 1.8f, 18.6f - i % 2 * .7f, foe, 270), a[(i * 2 + 2) % N]); }
            for (int i = 0; i < 5; i++) Go(U(i % 2 == 0 ? Kind.Lancer : Kind.Rider, 24.5f + i * 1.2f, 11.6f + i % 2 * 1.5f, m.Me, 180), b[N - 1 - i]);
            await Reel("gefecht", 7, new(ox + 13.5f, oy + 12, 13, 28), new(ox + 14.2f, oy + 12.8f, 7.5f, 72));
        }
    }
}
