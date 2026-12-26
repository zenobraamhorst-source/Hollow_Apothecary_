using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private void LoftShade(string title, Transform parent, Material material, float[] height, float[] width,
            float[] depth, float offsetZ, float asymmetry)
        {
            const int sides = 32;
            var mesh = new Mesh { name = title };
            var points = new Vector3[sides * height.Length];
            var indices = new int[sides * 6 * (height.Length - 1)];
            var uv = new Vector2[points.Length];
            int next = 0;
            for (int row = 0; row < height.Length; row++)
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides;
                float drift = Mathf.Sin(row * .63f) * asymmetry;
                float edge = 1 + .04f * Mathf.Sin(a * 5 + row * 1.41f);
                int v = row * sides + i;
                points[v] = new Vector3(Mathf.Sin(a) * width[row] * edge + drift, height[row],
                    offsetZ - Mathf.Cos(a) * depth[row] * edge + drift * .29f);
                uv[v] = new Vector2(i / (float)sides, row / (float)(height.Length - 1));
                if (row == height.Length - 1) continue;
                int b = row * sides + (i + 1) % sides;
                indices[next++] = v;
                indices[next++] = v + sides;
                indices[next++] = b;
                indices[next++] = b;
                indices[next++] = v + sides;
                indices[next++] = b + sides;
            }
            mesh.vertices = points;
            mesh.triangles = indices;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            runtimeAssets.Add(mesh);
            var obj = Node(title, parent, Vector3.zero);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
