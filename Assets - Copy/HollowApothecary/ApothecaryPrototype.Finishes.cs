using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private Material wornOak, counterOak;
        private Material streetPane;
        private Material hatchBulbMaterial;

        private static Texture2D SurfaceTexture(string name) => Resources.Load<Texture2D>("Surfaces/" + name);

        private static void ApplySurfaceNormal(Material material, string name, float strength, Vector2 scale)
        {
            Texture2D normal = SurfaceTexture(name);
            if (normal == null) return;
            material.SetTexture("_BumpMap", normal);
            material.SetTextureScale("_BumpMap", scale);
            material.SetFloat("_BumpScale", strength);
            material.EnableKeyword("_NORMALMAP");
        }

        private static void ApplyAgedWood(Material material, float strength)
        {
            ApplySurfaceNormal(material, "ApothecaryOakNormal", strength, Vector2.one);
            Texture2D finish = SurfaceTexture("ApothecaryOakFinish");
            if (finish == null) return;
            material.SetTexture("_MetallicGlossMap", finish);
            material.SetFloat("_GlossMapScale", .76f);
            material.EnableKeyword("_METALLICGLOSSMAP");
        }

        private void BuildOakCountertop()
        {
            var board = Node("Beveled solid oak counter", room.transform, new Vector3(-.51f, 1.085f, -.035f));
            Vector2[] corners =
            {
                new Vector2(-1,-1), new Vector2(-1,1), new Vector2(1,1), new Vector2(1,-1)
            };
            var points = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();
            const float halfX = 3.98f, halfZ = .435f;

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool top)
            {
                int start = points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                foreach (Vector3 v in new[] { a, b, c, d })
                    uv.Add(top ? new Vector2((v.x - .51f) / 1.64f, -(v.z - .035f) / 1.12f) : new Vector2((v.x + v.z) / 1.64f, (v.y + 1.085f) / 1.12f));
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
            }
            Vector3 Corner(int i, float edge, float y) => new Vector3(corners[i].x * (halfX - edge), y,
                corners[i].y * (halfZ - edge));

            AddQuad(Corner(0, .011f, .060f), Corner(1, .011f, .060f), Corner(2, .011f, .060f), Corner(3, .011f, .060f), true);
            for (int i = 0; i < corners.Length; i++)
            {
                int j = (i + 1) % corners.Length;
                AddQuad(Corner(j, .011f, .060f), Corner(i, .011f, .060f), Corner(i, 0, .043f), Corner(j, 0, .043f), false);
                AddQuad(Corner(j, 0, .043f), Corner(i, 0, .043f), Corner(i, 0, -.044f), Corner(j, 0, -.044f), false);
                AddQuad(Corner(j, 0, -.044f), Corner(i, 0, -.044f), Corner(i, .010f, -.060f), Corner(j, .010f, -.060f), false);
            }

            AddQuad(Corner(3, .010f, -.060f), Corner(2, .010f, -.060f),
                Corner(1, .010f, -.060f), Corner(0, .010f, -.060f), true);

            var mesh = new Mesh { name = "Chamfered oak board", vertices = points.ToArray(), uv = uv.ToArray(),
                triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            runtimeAssets.Add(mesh);
            board.AddComponent<MeshFilter>().sharedMesh = mesh;
            board.AddComponent<MeshRenderer>().sharedMaterial = plaster;
            board.AddComponent<BoxCollider>().size = new Vector3(halfX * 2, .12f, halfZ * 2);
        }

        private Texture2D MakeFabricSurface()
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float yarn = (x / 3 + y / 3) % 2 == 0
                    ? Mathf.Sin((x + .5f) * Mathf.PI / 3f)
                    : Mathf.Sin((y + .5f) * Mathf.PI / 3f);
                float slub = Mathf.PerlinNoise(x * .19f, y * .48f);
                float creases = Mathf.PerlinNoise(x * .036f, y * .023f);
                float edge = Mathf.Min(x, size - 1 - x);
                float stitch = edge < 3 && y % 10 < 5 ? 12 : 0;
                byte tone = (byte)Mathf.Clamp(186f + yarn * 13f + slub * 30f + creases * 21f + stitch, 0, 255);
                pixels[y * size + x] = new Color32(tone, tone, tone, 255);
            }
            return FinishTexture("Wool weave and sleeve stitching", size, pixels);
        }

        private Texture2D MakePatina(string title, bool woodgrain)
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float waviness = Mathf.Sin(y * .036f) * 3.3f + Mathf.PerlinNoise(x * .033f, y * .019f) * 7f;
                float grain = woodgrain ? Mathf.PerlinNoise((y + waviness) * .43f, x * .014f) : .5f;
                float cloud = Mathf.PerlinNoise(x * .037f + 19, y * .038f);
                float grainFine = Mathf.PerlinNoise(x * .43f + 7, y * .46f);
                float scuff = Mathf.PerlinNoise(x * .018f, y * .63f) * (.35f + .65f * cloud);
                float value = woodgrain ? 157f + grain * 54f + cloud * 26f + scuff * 18f
                    : 218f + cloud * 20f + grainFine * 14f - Mathf.Pow(scuff, 4) * 47f;
                byte tone = (byte)Mathf.Clamp(value, 0, 255);
                pixels[y * size + x] = new Color32(tone, tone, tone, 255);
            }
            return FinishTexture(title, size, pixels);
        }

        private Texture2D FinishTexture(string title, int size, Color32[] pixels, bool linear = false)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, linear)
            {
                name = title,
                anisoLevel = 8,
                filterMode = FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            runtimeAssets.Add(texture);
            return texture;
        }

        private static float TileRelief(int x, int y, int step)
        {
            int tx = (x + step) % step, ty = (y + step) % step;
            int edge = Mathf.Min(Mathf.Min(tx, step - 1 - tx), Mathf.Min(ty, step - 1 - ty));
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 3f, edge)) + Mathf.PerlinNoise(x * .09f, y * .09f) * .11f;
        }

        private Texture2D TileNormals(int size, int step)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = TileRelief(x + 1, y, step) - TileRelief(x - 1, y, step);
                float dy = TileRelief(x, y + 1, step) - TileRelief(x, y - 1, step);
                Vector3 direction = new Vector3(-dx * .65f, -dy * .65f, 1f).normalized;
                pixels[y * size + x] = new Color(direction.x * .5f + .5f, direction.y * .5f + .5f,
                    direction.z * .5f + .5f, 1);
            }
            return FinishTexture("Tile bevel and recessed grout normals", size, pixels, true);
        }

        private void DressCounterEdge()
        {
            Transform at = room.transform;
            Cube("Carved oak bead underneath the counter", at, new Vector3(-.51f, 1.051f, -.465f),
                new Vector3(7.96f, .019f, .022f), wornOak);
        }

        private void LayOakScuffs(Transform parent, Vector3 center, float spread, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var offset = new Vector3(Mathf.Sin(i * 16.86f) * spread, 0, Mathf.Cos(i * 9.7f) * .022f);
                Transform scratch = Cube("Wear in the oak varnish", parent, center + offset,
                    new Vector3(.020f + (i % 7) * .008f, .0006f, .0011f + i % 3 * .00034f),
                    i % 4 == 0 ? darkWood : wornOak).transform;
                scratch.localRotation = Quaternion.Euler(0, i % 5 * 4f - 10f, 0);
                scratch.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
