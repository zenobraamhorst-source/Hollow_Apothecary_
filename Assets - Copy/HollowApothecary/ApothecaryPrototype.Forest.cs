using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const float ForestEdge = 12.98f;
        private sealed class ForestMesh
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> Indices = new List<int>();
        }

        private void BuildForest()
        {
            Material bark=Finish109("Beech");
            Material leaf=Finish109("Leaf");
            Material soil=Finish109("Humus");
            BuildCollectionForest(bark,leaf,soil);
            // The road ends at fallen brush, which also prevents circling the thicket along a missing terrain edge.
            for (int side = -1; side <= 1; side += 2)
            {
                var woodMesh = new ForestMesh();
                var leaves = new ForestMesh();
                var random = new System.Random(971 + side);
                for (int index = 0; index < 13; index++)
                {
                    Vector3 root = new Vector3(side * (17.55f + Between(random, -.22f, .5f)), 0, 5.11f + index * .64f);
                    GrowBramble(woodMesh, leaves, random, root, Between(random, 1.15f, 2.16f));
                }
                Branch(woodMesh, new Vector3(side * 17.25f, .16f, 5.3f),
                    new Vector3(side * 17.33f, .37f, 12.9f), .25f, .12f);
                DrawForestMesh("Fallen branches at the edge of the road", woodMesh, bark, false);
                DrawForestMesh("Bramble at the road end", leaves, leaf, true);
                var end = Node("Blocked road end", room.transform, new Vector3(side * 17.60f, 1.22f, 9.10f));
                end.AddComponent<BoxCollider>().size = new Vector3(.83f, 2.50f, 8.05f);
            }
        }

        private static float Between(System.Random random, float a, float b) => a + (b - a) * (float)random.NextDouble();
        private static Vector3 Direction(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        private static void GrowPine(ForestMesh wood, ForestMesh needles, System.Random random, Vector3 root, float height)
        {
            Vector3 lean = Direction(Between(random, 0, Mathf.PI * 2)) * Between(random, .12f, .72f);
            Vector3 last = root;
            float baseWidth = height * Between(random, .020f, .033f);
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f;
                Vector3 current = root + Vector3.up * (height * t) + lean * (t * t) +
                    Direction(i * 2.32f) * (.044f * t);
                Branch(wood, last, current, Mathf.Lerp(baseWidth * 1.34f, .011f, (i - 1f) / 6),
                    Mathf.Lerp(baseWidth, .006f, t));
                last = current;
            }
            for (int ring = 0; ring < 8; ring++)
            {
                float t = .25f + ring * .097f;
                Vector3 stem = root + Vector3.up * (height * t) + lean * (t * t);
                for (int b = 0; b < 4; b++)
                {
                    Vector3 heading = Direction(b * 1.5708f + ring * 1.81f + Between(random, -.26f, .30f));
                    float width = height * (.27f - t * .246f) * Between(random, .73f, 1.24f);
                    Vector3 elbow = stem + heading * width * .57f + Vector3.down * (.10f + .18f * (1 - t));
                    Vector3 tip = stem + heading * width + Vector3.up * Between(random, -.21f, .23f);
                    Branch(wood, stem, elbow, width * .045f, width * .023f);
                    Branch(wood, elbow, tip, width * .023f, .006f);
                    for (int j = 0; j < 3; j++)
                    {
                        float along = j / 2f;
                        Vector3 spray = Vector3.Lerp(elbow, tip, along);
                        Vector3 across = Vector3.Cross(Vector3.up, heading);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 end = spray + across * (width * .33f * (1 - along * .57f) * side) +
                                heading * (width * .25f) + Vector3.up * Between(random, .03f, .19f);
                            NeedleFan(needles, spray, end, width * (.13f + .13f * (1 - along)), random);
                        }
                    }
                }
            }
        }

        private static void GrowBroadleaf(ForestMesh wood, ForestMesh leaves, System.Random random, Vector3 root, float height)
        {
            Vector3 lean = Direction(Between(random, 0, Mathf.PI * 2)) * Between(random, .12f, .85f);
            Vector3 fork = root + Vector3.up * (height * .42f) + lean * .40f;
            Vector3 crown = root + Vector3.up * height + lean;
            Branch(wood, root, fork, height * .040f, height * .021f);
            Branch(wood, fork, crown, height * .021f, .020f);
            for (int rootIndex = 0; rootIndex < 5; rootIndex++)
                Branch(wood, root + Vector3.up * .14f, root + Direction(rootIndex * 1.26f) * Between(random, .34f, .77f),
                    height * .018f, .017f);

            for (int j = 0; j < 10; j++)
            {
                float t = .34f + j * .054f;
                Vector3 at = Vector3.Lerp(root, crown, t);
                Vector3 direction = Direction(j * 2.39996f + Between(random, -.24f, .24f));
                Vector3 tip = at + direction * (height * Between(random, .16f, .34f) * (1 - t * .44f)) +
                    Vector3.up * (height * Between(random, .11f, .22f));
                Vector3 mid = Vector3.Lerp(at, tip, .61f) + Vector3.down * .16f;
                Branch(wood, at, mid, height * .014f * (1 - t * .60f), .035f);
                Branch(wood, mid, tip, .035f, .010f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 ft = Vector3.Lerp(mid, tip, i / 3f);
                    Vector3 twig = ft + Direction(i * 2.7f + j) * Between(random, .32f, .86f) + Vector3.up * .31f;
                    Branch(wood, ft, twig, .017f, .004f);
                    ScatterLeaves(leaves, random, (ft + twig) * .5f, .57f, 12, .15f);
                }
            }
        }

        private static void FillThicketCore(ForestMesh mesh, System.Random random, float start, float length)
        {
            // An irregular deep layer of foliage closes sightlines between the front branches.
            const int columns = 22, rings = 7;
            int seam = mesh.Points.Count;
            for (int row = 0; row < rings; row++)
            for (int col = 0; col < columns; col++)
            {
                float x = start + col / (float)(columns - 1) * length;
                float t = row / (float)(rings - 1);
                float y = t * (3.11f + Mathf.Sin(x * 3.26f) * .26f + Mathf.Cos(x * 1.18f) * .19f);
                float z = ForestEdge + 2.14f + .34f * Mathf.Sin(x * 2.16f + row * 1.33f) + Between(random, -.09f, .09f);
                mesh.Points.Add(new Vector3(x, y, z));
                mesh.Uv.Add(new Vector2(x * 2.25f, y * 2.25f));
                if (row == rings - 1 || col == columns - 1) continue;
                int at = seam + row * columns + col;
                AddFaceStrip(mesh.Indices, at, at + 1, at + columns, at + columns + 1);
            }
        }

        private static void GrowBramble(ForestMesh wood, ForestMesh leaves, System.Random random, Vector3 root, float height)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector3 spread = Direction(i * 1.71f + Between(random, 0, 1.1f));
                Vector3 basePoint = root + spread * Between(random, .025f, .23f);
                float bend = Between(random, .20f, .67f);
                Vector3 mid = basePoint + Vector3.up * height * bend + spread * Between(random, .18f, .45f);
                Vector3 tip = basePoint + Vector3.up * height * Between(random, bend + .16f, 1.04f) +
                    spread * Between(random, .44f, .96f);
                Branch(wood, basePoint, mid, .024f, .012f);
                Branch(wood, mid, tip, .012f, .0036f);
                ScatterLeaves(leaves, random, Vector3.Lerp(basePoint, mid, .77f) + Vector3.up * .09f,
                    .34f, 10, Between(random, .15f, .22f));
                ScatterLeaves(leaves, random, mid, .37f, 12, .20f);
                ScatterLeaves(leaves, random, Vector3.Lerp(mid, tip, .59f), .49f, 13, .21f);
            }
        }

        private static void Branch(ForestMesh mesh, Vector3 start, Vector3 end, float thick, float thin)
        {
            const int sides = 7;
            int first = mesh.Points.Count;
            Vector3 axis = (end - start).normalized;
            Vector3 cross = Vector3.Cross(axis, Mathf.Abs(axis.y) > .86f ? Vector3.right : Vector3.up).normalized;
            Vector3 other = Vector3.Cross(axis, cross);
            for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i <= sides; i++)
            {
                float a = i * 2f * Mathf.PI / sides;
                float radius = ring == 0 ? thick : thin;
                float uneven = 1f + .105f * Mathf.Cos(a * 3 + start.x * 5);
                mesh.Points.Add((ring == 0 ? start : end) + (cross * Mathf.Cos(a) + other * Mathf.Sin(a)) * (radius * uneven));
                mesh.Uv.Add(new Vector2(i / (float)sides,
                    (ring == 0 ? 0 : (end - start).magnitude * .88f) + start.y * .68f));
                if (ring > 0 || i == sides) continue;
                int at = first + i;
                AddFaceStrip(mesh.Indices, at + 1, at, at + sides + 2, at + sides + 1);
            }
        }

        private static void NeedleFan(ForestMesh mesh, Vector3 start, Vector3 tip, float width, System.Random random)
        {
            Vector3 direction = (tip - start).normalized;
            Vector3 face = Vector3.Cross(direction, Vector3.up).normalized;
            for (int i = 0; i < 4; i++)
            {
                float t = i / 4f;
                Vector3 at = Vector3.Lerp(start, tip, t);
                float size = width * (1 - t * .68f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 end = at + direction * size * .96f + face * (side * size * Between(random, .72f, 1.15f)) +
                        Vector3.up * (size * Between(random, .11f, .38f));
                    Leaf(mesh, at, end, size * .265f, Vector3.up);
                }
            }
        }

        private static void ScatterLeaves(ForestMesh mesh, System.Random random, Vector3 at, float radius, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 heading = Direction(Between(random, 0, Mathf.PI * 2));
                Vector3 root = at + heading * (radius * Between(random, .14f, 1f)) +
                    Vector3.up * Between(random, -radius * .78f, radius * .78f);
                float length = size * Between(random, .65f, 1.45f);
                Vector3 outward = heading * length + Vector3.up * (length * Between(random, -.63f, .94f));
                Leaf(mesh, root, root + outward, length * Between(random, .23f, .47f),
                    new Vector3(Between(random, -.5f, .5f), 1, Between(random, -.5f, .5f)));
            }
        }

        private static void Leaf(ForestMesh mesh, Vector3 root, Vector3 tip, float width, Vector3 normal)
        {
            LeafVolume121(mesh,root,tip,width,normal);
        }

        private void DrawForestMesh(string name, ForestMesh data, Material material, bool foliage)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(data.Points);
            mesh.SetUVs(0, data.Uv);
            mesh.SetTriangles(data.Indices, 0);
            mesh.RecalculateNormals();
            if (!foliage) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            runtimeAssets.Add(mesh);
            GameObject root = Node(name, room.transform, Vector3.zero); root.layer=ExteriorLayer;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (foliage) renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private Texture2D ForestSurface(bool foliage)
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float broad = Mathf.PerlinNoise(x * .07f, y * .073f);
                float strands = Mathf.PerlinNoise(x * .317f + Mathf.Sin(y * .043f) * 1.05f, y * .036f);
                float fine = Mathf.PerlinNoise(x * .54f + 31, y * .61f);
                float ribs = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.005f, .059f, Mathf.Abs(x / (float)size - .5f)));
                float use = foliage ? 145 + broad * 49 + fine * 21 + ribs * 24 : 79 + broad * 54 + strands * 96 + fine * 26;
                byte tone = (byte)Mathf.Clamp(use, 0, 255);
                pixels[y * size + x] = new Color32(tone, tone, tone, 255);
            }
            return FinishTexture(foliage ? "Leaf veins and mottling" : "Deep bark fissures and lichen", size, pixels);
        }
    }
}
