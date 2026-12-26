using UnityEngine;
using System.Collections.Generic;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private readonly Dictionary<string, Mesh> workshopMeshes = new Dictionary<string, Mesh>();
        private void AddWorkshopCollider(Transform parent, Vector3 center, Vector3 size)
        {
            var collider = Node("Cabinet collision", parent, center).AddComponent<BoxCollider>();
            collider.size = size;
        }
        private GameObject BuildWorkshopAsset(string name, Transform parent, Vector3 position, Material[] materials)
        {
            if (!workshopMeshes.TryGetValue(name, out Mesh mesh))
            {
                TextAsset data = Resources.Load<TextAsset>("Interiors/" + name);
                if (data == null) throw new System.IO.InvalidDataException("Missing workshop asset: " + name);
                using var stream = new System.IO.MemoryStream(data.bytes);
                using var reader = new System.IO.BinaryReader(stream);
                if (reader.ReadUInt32() != 0x31504148u) throw new System.IO.InvalidDataException("Invalid workshop mesh: " + name);
                int count = reader.ReadInt32(), parts = reader.ReadInt32();
                if (parts != materials.Length || count < 3) throw new System.IO.InvalidDataException("Invalid mesh palette: " + name);
                var lengths = new int[parts];
                for (int i = 0; i < parts; i++) lengths[i] = reader.ReadInt32();
                var vertices = new Vector3[count]; var normals = new Vector3[count]; var uv = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                }
                mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
                    vertices = vertices, normals = normals, uv = uv, subMeshCount = parts };
                for (int part = 0; part < parts; part++)
                {
                    var faces = new int[lengths[part]];
                    for (int j = 0; j < faces.Length; j++) faces[j] = reader.ReadInt32();
                    mesh.SetTriangles(faces, part);
                }
                if (stream.Position != stream.Length) throw new System.IO.InvalidDataException("Unread workshop data: " + name);
                mesh.RecalculateBounds(); mesh.RecalculateTangents();
                workshopMeshes.Add(name, mesh); runtimeAssets.Add(mesh);
            }
            var asset = Node(name, parent, position);
            asset.AddComponent<MeshFilter>().sharedMesh = mesh;
            asset.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return asset;
        }
    }
}
