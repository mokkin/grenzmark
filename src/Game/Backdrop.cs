using System;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Kleine Siedlung als Hintergrund des Hauptmenüs, langsam umkreist.</summary>
    sealed partial class Backdrop : Node3D
    {
        public Camera3D Cam; float t = .6f;
        public override void _Ready()
        {
            var lit = Util.Lit(); var leaf = Util.Shaded("foliage"); var rng = new Random(11); float R() => (float)rng.NextDouble();
            void Put(Kind k, int owner, Faction f, int v, float x, float y, float yaw) { var n = new Node3D { Position = Util.At(x, 0, y), Rotation = Util.Yaw(yaw) }; AddChild(n); ModelCache.Spawn(ModelCache.Get(k, owner, f, v), n, k == Kind.Tree || k == Kind.Berries || k == Kind.Field ? leaf : lit); }
            var g = new MeshData(); g.At(0, -.2f, 0).Cone(60, 60, .2f, 40, new Rgb(0x7F9C4E, Mat.Grass)); g.At(.3f, .012f, .2f).Cone(5.2f, 4.9f, .004f, 28, new Rgb(0xA98A60, Mat.Dirt)); AddChild(new MeshInstance3D { Mesh = Util.ToMesh(g), MaterialOverride = lit });
            Put(Kind.Hall, 0, Faction.Talweber, 0, 0, 1.5f, 180); Put(Kind.Hut, 0, Faction.Talweber, 1, -3.4f, -.6f, 120); Put(Kind.Hut, 0, Faction.Talweber, 2, -3.2f, 2.6f, 80); Put(Kind.Smithy, 0, Faction.Talweber, 0, 3.4f, 2.4f, 230); Put(Kind.Market, 0, Faction.Talweber, 0, 3.2f, -1.6f, 200); Put(Kind.Tower, 0, Faction.Talweber, 0, -4.8f, -3.6f, 180); Put(Kind.Depot, 0, Faction.Talweber, 0, -.8f, -3.6f, 180);
            Put(Kind.Field, 0, Faction.Talweber, 0, 5.8f, .6f, 0); Put(Kind.Field, 0, Faction.Talweber, 1, 5.8f, 2.8f, 0);
            foreach (var (k, x, y, a) in new[] { (Kind.Settler, 1f, -1.2f, 200f), (Kind.Settler, 5.2f, .4f, 40f), (Kind.Swordsman, -1.2f, -1.3f, 170f), (Kind.Spearman, -.7f, -1.4f, 185f), (Kind.Archer, -1.7f, -1.1f, 160f), (Kind.Rider, .9f, -2.6f, 120f), (Kind.Healer, 2.1f, .2f, 220f) }) Put(k, 0, Faction.Talweber, (int)(x * 3 + 9) % 3, x, y, a);
            var trees = new System.Collections.Generic.List<Transform3D>[9]; for (int i = 0; i < 9; i++) trees[i] = new System.Collections.Generic.List<Transform3D>();
            for (int i = 0; i < 200; i++) { float a = R() * 6.283f, r = 8.5f + 20 * R() * R() + 3 * R(); trees[i % 9].Add(new Transform3D(new Basis(Vector3.Up, R() * 6.28f), Util.At(MathF.Cos(a) * r, 0, MathF.Sin(a) * r))); }
            for (int i = 0; i < 9; i++) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = ModelCache.Get(Kind.Tree, -1, Faction.Talweber, i).Meshes[0], InstanceCount = trees[i].Count }; for (int j = 0; j < trees[i].Count; j++) mm.SetInstanceTransform(j, trees[i][j]); AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = leaf }); }
            for (int i = 0; i < 5; i++) Put(i < 3 ? Kind.Berries : Kind.StoneRock, -1, Faction.Talweber, i, -6.5f + .9f * i, 4.8f + .5f * (i % 2), i * 60);
        }
        public void Turn(float dt)
        {
            t += dt * .035f; var at = new Vector3(0, .4f, 0); Cam.Position = at + new Vector3(Mathf.Sin(t) * 13f, 7.4f, Mathf.Cos(t) * 13f); Cam.LookAt(at);
        }
    }
}
