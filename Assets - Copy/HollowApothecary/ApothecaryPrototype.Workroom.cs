using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 WorkroomPeek = new Vector3(4.89f, 0, WorkroomWindowZ);
        private static readonly Vector3 WorkroomTap = new Vector3(4.61f, 1.65f, WorkroomWindowZ);
        private static readonly Vector3 AlleyCorner = new Vector3(5.12f, 0, 5.30f);

        private void BuildWorkroomWindow()
        {
            const float near = -1.29f, far = -3.51f, sill = 1.10f, top = 2.46f;
            SurfaceWall("Solid wall beyond the workroom window", new Vector3(4.58f, 1.53f, -4.155f),
                new Vector3(.215f, 3.18f, 1.34f), plaster);
            SurfaceWall("East wall, shop and staff door pier", new Vector3(4.58f, 1.53f, 1.83f),
                new Vector3(.215f, 3.18f, 6.24f), plaster);
            SurfaceWall("Workroom window apron", new Vector3(4.58f, sill / 2 - .032f, (far + near) / 2),
                new Vector3(.215f, sill + .064f, near - far), plaster);
            SurfaceWall("Workroom window lintel", new Vector3(4.58f, (top + 3.13f) / 2, (far + near) / 2),
                new Vector3(.215f, 3.13f - top, near - far), plaster);

            Transform reveal = Node("Workroom window reveal", room.transform, new Vector3(4.505f, 0, far)).transform;
            reveal.localRotation = Quaternion.Euler(0, 90f, 0);
            float width = near - far;
            Solid("Wooden interior sill", reveal, new Vector3(-width / 2, sill - .019f, -.070f),
                new Vector3(width + .15f, .088f, .36f), wood);
            Solid("Stone exterior sill", reveal, new Vector3(-width / 2, sill - .048f, .171f),
                new Vector3(width + .09f, .079f, .265f), floor);
            Frame(reveal, -width, 0, sill, top, .057f, darkWood);
            Frame(reveal, -width, -1.55f, sill, top, .09f, painted);
            Pane("Fixed workroom sidelight", reveal, new Vector3(-(width + 1.55f) / 2, (sill + top) / 2, .105f),
                new Vector3(width - 1.55f, top - sill, .022f), rainPane);

            Frame(reveal, -1.55f, -.012f, sill, top, .09f, painted);
            Pane("Fixed workroom glass", reveal, new Vector3(-.778f, (sill + top) / 2f, .105f),
                new Vector3(1.50f, top - sill, .025f), rainPane);

            BuildWorkroomCurtains145();
        }

        private void BuildWorkroomCurtains145()
        {
            // Rod above the real lintel, cloth outside the central glass.
            const float rodX = 4.235f, rodY = 2.585f, rodZ = -2.40f;
            Shape("Window curtain rod", PrimitiveType.Cylinder, room.transform,
                new Vector3(rodX, rodY, rodZ), new Vector3(.032f, 1.37f, .032f), iron)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            foreach (float z in new[] { -3.79f, -1.01f })
            {
                Shape("Curtain rod finial", PrimitiveType.Sphere, room.transform,
                    new Vector3(rodX, rodY, z), new Vector3(.065f, .065f, .075f), iron);
                Cube("Curtain rod support", room.transform, new Vector3(4.36f, rodY, z),
                    new Vector3(.24f, .033f, .038f), iron);
            }
            Material cloth = Fabric125("Curtain125", new Color(.53f, .60f, .52f), .12f);
            for (int side = 0; side < 2; side++)
            {
                const int nx = 41, ny = 31, count = nx * ny;
                var vertices = new System.Collections.Generic.List<Vector3>(count * 2);
                var uv = new System.Collections.Generic.List<Vector2>(count * 2);
                var tris = new System.Collections.Generic.List<int>();
                // Separate front and back vertices keep the normals independent.
                float left = side == 0 ? -3.74f : -1.57f;
                for (int layer = 0; layer < 2; layer++)
                for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    float u = i / (float)(nx - 1), v = j / (float)(ny - 1);
                    float depth = .043f * Mathf.Cos(u * 5f * Mathf.PI * 2f + v * .55f)
                        + .006f * Mathf.Sin(u * 16f + v * 3f);
                    float y = Mathf.Lerp(2.545f, 1.155f, v) + .014f * Mathf.Sin(u * 10f) * v * v;
                    float z = left + u * .51f + (u - .5f) * .045f * v;
                    vertices.Add(new Vector3(rodX + depth + layer * .007f, y, z));
                    uv.Add(new Vector2(u, 1f - v));
                    if (i == 0 || j == 0) continue;
                    int a = layer * count + (j - 1) * nx + i - 1, b = a + nx;
                    if (layer == 0) tris.AddRange(new[] { a, b, a+1, a+1, b, b+1 });
                    else tris.AddRange(new[] { a, a+1, b, a+1, b+1, b });
                }
                // Join seams, hem and header so the cloth is a single closed panel.
                for (int i = 0; i < nx - 1; i++)
                {
                    int a=i, b=i+1, c=(ny-1)*nx+i, d=c+1;
                    tris.AddRange(new[]{a,b,a+count,b,b+count,a+count,c,c+count,d,d,c+count,d+count});
                }
                for (int j=0;j<ny-1;j++)
                {
                    int a=j*nx,b=a+nx,c=a+nx-1,d=b+nx-1;
                    tris.AddRange(new[]{a,a+count,b,b,a+count,b+count,c,d,c+count,d,d+count,c+count});
                }
                Mesh mesh = new Mesh { name = "Sill-length woven curtain 145", vertices = vertices.ToArray(),
                    uv = uv.ToArray(), triangles = tris.ToArray() };
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                runtimeAssets.Add(mesh);
                AttachMesh(Node("Gathered window curtain", room.transform, Vector3.zero), mesh, cloth);
                for (int ring=0;ring<6;ring++)
                    Shape("Curtain hanging tab", PrimitiveType.Cube, room.transform,
                        new Vector3(rodX, 2.561f, left + ring * .10f),
                        new Vector3(.045f, .071f, .026f), cloth);
            }
        }

        private Texture2D RainGlassTexture()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float edge = Mathf.Min(Mathf.Min(x, 255 - x), Mathf.Min(y, 255 - y));
                float mist = Mathf.Exp(-edge / 17f);
                int opacity = 11 + (int)(44 * mist + 9 * Mathf.PerlinNoise(x * .057f, y * .023f));
                pixels[y * size + x] = new Color32(190, 218, 226, (byte)opacity);
            }
            var random = new System.Random(8762);
            for (int i = 0; i < 160; i++)
            {
                int x = random.Next(2, 253), y = random.Next(20, 250);
                int run = random.Next(3, 21);
                for (int j = 0; j < run; j++)
                {
                    int at = (y - j) * size + x + j / 10;
                    pixels[at] = new Color32(157, 196, 207, (byte)(31 + 50 * (1f - j / (float)run)));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            runtimeAssets.Add(texture);
            return texture;
        }

        private void LightWorkroom()
        {
            Light yardLamp = serviceLamp = PutLight("Shielded service lamp", LightType.Spot,
                new Vector3(6.54f, 2.065f, -4.94f), new Color32(184, 196, 173, 255), .87f, 2.6f);
            yardLamp.transform.LookAt(new Vector3(6.45f, .16f, -4.25f));
            yardLamp.spotAngle = 48f;
            yardLamp.innerSpotAngle = 19f;
            SetContactShadows(yardLamp, .08f);
            Shape("Alley light housing", PrimitiveType.Sphere, room.transform, new Vector3(6.54f, 2.22f, -5.01f),
                new Vector3(.228f, .286f, .105f), iron);
        }
    }
}
