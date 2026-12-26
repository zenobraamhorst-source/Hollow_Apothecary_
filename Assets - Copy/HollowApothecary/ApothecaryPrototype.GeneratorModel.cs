using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private void BuildAlleyGeneratorModel(Transform parent)
        {
            const string folder = "AlleyGenerator/";
            var data = Resources.Load<TextAsset>(folder + "KG3200");
            var paint = Resources.Load<Texture2D>(folder + "GeneratorPaint");
            if (data == null || paint == null)
                throw new FileNotFoundException("Missing the KG 3200 model or texture in Resources/AlleyGenerator.");

            using (var stream = new MemoryStream(data.bytes, false))
            using (var reader = new BinaryReader(stream))
            {
                // Little-endian KGEN, version 1. Three triangle lists share one texture atlas.
                if (reader.ReadUInt32() != 0x4E45474B || reader.ReadInt32() != 1)
                    throw new InvalidDataException("Unknown alley generator model format.");
                int count = reader.ReadInt32();
                var points = new Vector3[count];
                var normals = new Vector3[count];
                var uv = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    points[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                }

                var mesh = new Mesh {
                    name = "Kernwerk KG 3200 and supply leads",
                    indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                    vertices = points, normals = normals, uv = uv, subMeshCount = 3
                };
                runtimeAssets.Add(mesh);
                for (int surface = 0; surface < mesh.subMeshCount; surface++)
                {
                    var indices = new int[reader.ReadInt32()];
                    for (int i = 0; i < indices.Length; i++) indices[i] = reader.ReadInt32();
                    mesh.SetTriangles(indices, surface, false);
                }
                mesh.RecalculateBounds();

                GameObject model = Node("Kernwerk KG 3200", parent, Vector3.zero);
                model.AddComponent<MeshFilter>().sharedMesh = mesh;
                model.AddComponent<MeshRenderer>().sharedMaterials = new[] {
                    MakeMaterial(Color.white, .34f, paint, .22f),
                    MakeMaterial(Color.white, .45f, paint, .52f),
                    MakeMaterial(Color.white, .16f, paint, .02f)
                };
            }
        }
    }
}
