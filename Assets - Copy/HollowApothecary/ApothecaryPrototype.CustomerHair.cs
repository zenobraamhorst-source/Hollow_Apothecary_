using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly string[] GroomNames =
            { "Noor", "Mara", "Bas", "Ada", "Wim", "Daan", "Cato", "Ivo", "Ella", "Sef", "Fien" };
        private Material lockMaterial;

        private void BuildHairMaterials()
        {
            Texture2D strands = Resources.Load<Texture2D>("Customers30/HairGrain");
            hair = MakeMaterial(Color.white, .09f, strands);
            lockMaterial = MakeMaterial(Color.white, .055f, strands);
        }

        private GameObject BuildCustomerHair(int appearance)
        {
            GameObject root = Node(GroomNames[appearance] + " hair", head, Vector3.zero);
            CustomerMesh part = blenderCustomers[appearance].Parts[1];
            root.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = CustomerMaterials(part);
            return root;
        }

        private Transform BuildPinna(float side)
        {
            const int segments = 36;
            // Each loop describes a landmark from the outer helix into the bowl of the concha.
            float[] radius = { 1f, .86f, .70f, .53f, .34f, .13f };
            float[] relief = { -.003f, .0052f, .001f, .0041f, -.0015f, -.004f };
            var points = new Vector3[segments * radius.Length + 1];
            var uv = new Vector2[points.Length];
            var indices = new System.Collections.Generic.List<int>();
            for (int r = 0; r < radius.Length; r++)
            for (int i = 0; i < segments; i++)
            {
                int k = r * segments + i;
                float a = i * 2f * Mathf.PI / segments;
                float y = Mathf.Sin(a), z = Mathf.Cos(a);
                float tragus = Mathf.Max(0f, -z) * Mathf.Max(0f, 1f - 3f * Mathf.Abs(y));
                points[k] = new Vector3(side * (.007f + relief[r] + .0022f * tragus),
                    .028f * y * radius[r], .016f * z * radius[r] * (.88f + .16f * y) + .0044f * y);
                uv[k] = new Vector2(.5f + z * radius[r] * .46f, .5f + y * radius[r] * .46f);
                int next = r * segments + (i + 1) % segments;
                if (r + 1 < radius.Length) AddFaceStrip(indices, k, next, k + segments, next + segments);
                else { indices.Add(k); indices.Add(points.Length - 1); indices.Add(next); }
            }
            points[points.Length-1] = Vector3.right * side * .002f;
            uv[points.Length-1] = Vector2.one * .5f;
            if (side < 0) indices.Reverse();
            var mesh = new Mesh { name = "Helix, antihelix and concha", vertices = points, uv = uv, triangles = indices.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            runtimeAssets.Add(mesh);
            GameObject ear = Node("Ear", head, Vector3.zero);
            ear.AddComponent<MeshFilter>().sharedMesh = mesh;
            ear.AddComponent<MeshRenderer>().sharedMaterial = skin;
            return ear.transform;
        }
    }
}
