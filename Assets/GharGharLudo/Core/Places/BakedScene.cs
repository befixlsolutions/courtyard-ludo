using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GharGharLudo.Core
{
    /// <summary>
    /// A baked place's meshes, read from scene.bytes (written by tools/haveli/bake_place.py). Positions are in the 3D
    /// board's own space: one unit per square, y up, the board centred on 0. The 3D view turns each part into a Unity mesh.
    /// Triangles are wound for Unity: a face's front is the side its Cross(b - a, c - a) points to. Older "CLS1" files had
    /// every face inside out and are refused, so a file can never be flipped twice.
    /// Layout (little-endian): "CLS2", int32 part count; per part: int32 name length, UTF-8 name, byte atlas,
    /// int32 vertex count, int32 index count, float32[3] min, float32[3] max, uint16[3] per vertex position
    /// (quantised between min and max), uint16[2] per vertex uv (0..65535 is 0..1), uint16 per index.
    /// </summary>
    public sealed class BakedScene
    {
        public sealed class Part
        {
            public string Name = "";
            public int Atlas;
            /// <summary>x, y, z per vertex.</summary>
            public float[] Positions;
            /// <summary>u, v per vertex.</summary>
            public float[] Uvs;
            public int[] Indices;
            public int VertexCount => Positions.Length / 3;
        }

        public readonly List<Part> Parts = new List<Part>();

        public int Triangles { get { int n = 0; foreach (var p in Parts) n += p.Indices.Length / 3; return n; } }

        public static BakedScene Read(byte[] data)
        {
            var scene = new BakedScene();
            using (var r = new BinaryReader(new MemoryStream(data)))
            {
                string magic = data.Length < 8 ? "" : Encoding.ASCII.GetString(r.ReadBytes(4));
                if (magic == "CLS1") throw new InvalidDataException("old scene with inside-out faces: re-export it with bake_place.py");
                if (magic != "CLS2") throw new InvalidDataException("not a Courtyard Ludo scene");
                int count = r.ReadInt32();
                if (count < 0 || count > 1000) throw new InvalidDataException("bad part count");
                for (int m = 0; m < count; m++)
                {
                    var p = new Part();
                    p.Name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    p.Atlas = r.ReadByte();
                    int vc = r.ReadInt32(), ic = r.ReadInt32();
                    if (vc < 0 || ic < 0 || ic % 3 != 0) throw new InvalidDataException("bad sizes in " + p.Name);
                    var lo = new[] { r.ReadSingle(), r.ReadSingle(), r.ReadSingle() };
                    var hi = new[] { r.ReadSingle(), r.ReadSingle(), r.ReadSingle() };
                    p.Positions = new float[vc * 3];
                    for (int i = 0; i < vc; i++)
                        for (int k = 0; k < 3; k++)
                            p.Positions[i * 3 + k] = lo[k] + r.ReadUInt16() / 65535f * (hi[k] - lo[k]);
                    p.Uvs = new float[vc * 2];
                    for (int i = 0; i < vc * 2; i++) p.Uvs[i] = r.ReadUInt16() / 65535f;
                    p.Indices = new int[ic];
                    for (int i = 0; i < ic; i++)
                    {
                        p.Indices[i] = r.ReadUInt16();
                        if (p.Indices[i] >= vc) throw new InvalidDataException("index out of range in " + p.Name);
                    }
                    scene.Parts.Add(p);
                }
            }
            return scene;
        }
    }
}
