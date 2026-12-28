using System.Collections.Generic;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Reliquienschreine auf der Karte und die Strecke eines ausgewählten Handelskarrens.</summary>
    sealed partial class WorldView
    {
        readonly List<Entity> loose = new List<Entity>();
        /// <summary>Nur was frei herumliegt, steht als Schrein auf der Karte; der Rest wird getragen oder ruht im Kloster.</summary>
        void Shrines() { loose.Clear(); foreach (var r in W.Relics) if (r.Inside == 0) loose.Add(r); Sync(loose); }
        void Shrine(Visual v)
        {
            bool see = Shown(v.E); if (v.Go.Visible != see) v.Go.Visible = see; if (!see) return;
            var at = PosOf(v.E, 1); if (!v.Go.Position.IsEqualApprox(at)) v.Go.Position = at;
            // Einzelne Goldfunken steigen auf und verglimmen; ein breiter Schein sähe über Gras wie Rauch aus
            if (v.Blaze == null) { var gleam = Particles(v.Go, Vector3.Up * .42f, new Color(1, .84f, .5f, 1), new Color(1, .6f, .2f), 14, 2.6f, .26f, .07f, true); gleam.EmissionSphereRadius = .4f; gleam.Spread = 25; v.Blaze = gleam; }
            v.Blaze.Visible = Vision.RevealAll || Vision.Visible(v.E.X, v.E.Y);
        }
        /// <summary>Zeigt zu jedem ausgewählten Karren und zu jedem Handelsplatz mit Sammelpunkt, wohin die Fahrt geht.</summary>
        void Routes(List<Entity> sel)
        {
            int shown = 0; foreach (var c in sel)
            {
                if (c.Kind != Kind.TradeCart || c.Owner != Me || c.Order != Order.Haul || shown > 3) continue; var home = W.Get(c.Home); var far = W.Get(c.Partner); if (home == null || far == null || home.Dead || far.Dead) continue;
                shown++; Lead(-c.Id, Brink(home, far), Brink(far, home));
            }
        }
        /// <summary>Punkt am Rand eines Gebäudes, der einem anderen zugewandt ist.</summary>
        static Vector2 Brink(Entity b, Entity to)
        {
            float dx = (to.X - b.X) * Util.F, dy = (to.Y - b.Y) * Util.F, most = Mathf.Max(.01f, Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy))), k = Mathf.Min(.45f, (b.Size * .5f + .15f) / most); return new Vector2(b.X * Util.F + dx * k, b.Y * Util.F + dy * k);
        }
        /// <summary>Staubwolke, wenn ein großer Schrein abgelegt oder ein Wunder zerstört wird.</summary>
        public void Billow(float x, float y, float size) => Burst(Util.At(x, Land.Height(x, y) + .2f, y), new Color(.72f, .66f, .56f, .8f), new Color(.6f, .55f, .48f), Mathf.RoundToInt(12 + 14 * size), 1.4f + size * .5f, .8f + .5f * size, .5f + .4f * size, false);
        /// <summary>Goldregen über einem Kloster, das eine Reliquie aufnimmt, oder über einem vollendeten Wunder.</summary>
        public void Glory(float x, float y, float high, int amount) => Burst(Util.At(x, Land.Height(x, y) + high, y), new Color(1, .93f, .62f, 1), new Color(1, .68f, .25f), amount, 1.6f, 2.2f, .13f, true);
    }
}
