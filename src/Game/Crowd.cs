using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;

namespace Grenzmark.Game
{
    /// <summary>
    /// Zeichnet alle Figuren mit Skelett. Die Knochenlagen jeder Figur stehen als Zeile in einer Textur, die Haut verformt die Grafikkarte;
    /// gleiche Figuren teilen sich einen Zeichenaufruf.
    /// </summary>
    sealed partial class Crowd : Node3D
    {
        const int Wide = Rig.Most * 3; public readonly ShaderMaterial Material = Util.Shaded("figure");
        readonly Dictionary<Mesh, Batch> batches = new Dictionary<Mesh, Batch>(); float[] texels = new float[Wide * 4 * 64]; byte[] bytes; int rows; Image img; ImageTexture tex;
        static Mesh[] tools, loads;
        /// <summary>Werkzeug und Last eines Siedlers: eigene Netze an denselben Knochen.</summary>
        public static Mesh Tool(Models.Job j) { if (tools == null) { tools = new Mesh[Models.Jobs]; for (int i = 0; i < Models.Jobs; i++) tools[i] = Util.ToMesh(Models.ToolOf((Models.Job)i), null, true); } return tools[(int)j]; }
        public static Mesh Load(int res) { if (loads == null) { loads = new Mesh[Models.Loads]; for (int i = 0; i < Models.Loads; i++) loads[i] = Util.ToMesh(Models.LoadOf(i), null, true); } return loads[res]; }
        public static void Clear() { tools = loads = null; }
        /// <summary>Trägt die Knochen einer Figur ein und liefert ihre Zeile.</summary>
        public int Bones(Xf[] skin, int count)
        {
            if ((rows + 1) * Wide * 4 > texels.Length) Array.Resize(ref texels, texels.Length * 2); int o = rows * Wide * 4;
            for (int i = 0; i < count; i++, o += 12)
            {
                // Kartenlage -> Godot: Z ist gespiegelt
                ref var m = ref skin[i]; texels[o] = m.X.X; texels[o + 1] = m.Y.X; texels[o + 2] = -m.Z.X; texels[o + 3] = m.O.X; texels[o + 4] = m.X.Y; texels[o + 5] = m.Y.Y; texels[o + 6] = -m.Z.Y; texels[o + 7] = m.O.Y; texels[o + 8] = -m.X.Z; texels[o + 9] = -m.Y.Z; texels[o + 10] = m.Z.Z; texels[o + 11] = -m.O.Z;
            }
            return rows++;
        }
        public void Draw(Mesh mesh, in Transform3D at, int row, Color team = default) { if (!batches.TryGetValue(mesh, out var b)) batches[mesh] = b = new Batch(this, mesh, Material, true); b.Add(at, row, team); }
        /// <summary>Ganze Figur samt Werkzeug und Last; load -1 = keine.</summary>
        public void Draw(ModelCache.Baked m, in Transform3D at, Act act, bool far = false, int load = -1)
        {
            int row = Bones(act.Skin, m.Source.Rig.Count); Draw(far ? m.Far : m.Meshes[0], at, row, m.Team); if (act.Kind != Sim.Kind.Settler) { if (load >= 0) Draw(Load(load), at, row); return; } if (!act.HideTool && !act.Bare) Draw(Tool(act.Job), at, row); if (load >= 0 && act.Job != Models.Job.Basket && act.Job != Models.Job.Hops) Draw(Load(load), at, row);
        }
        /// <summary>Schickt alles Gesammelte an die Grafikkarte.</summary>
        public void Flush()
        {
            int high = texels.Length / (Wide * 4); if (img == null || img.GetHeight() != high) { bytes = new byte[texels.Length * 4]; img = Image.CreateFromData(Wide, high, false, Image.Format.Rgbaf, bytes); tex = ImageTexture.CreateFromImage(img); Material.SetShaderParameter("bones", tex); }
            if (rows > 0) { Buffer.BlockCopy(texels, 0, bytes, 0, rows * Wide * 16); img.SetData(Wide, high, false, Image.Format.Rgbaf, bytes); tex.Update(img); } rows = 0; foreach (var b in batches.Values) b.Flush();
        }
    }
}
