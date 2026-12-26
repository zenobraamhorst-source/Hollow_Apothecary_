using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 StreetLampFoot = new Vector3(2.54f, -.012f, 6.47f);
        private static readonly Vector3 StreetLampPool = new Vector3(2.54f, -.04f, 7.72f);

        private Texture2D ArchitecturalTexture(bool brick)
        {
            const int size = 512;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true);
            texture.name = brick ? "Bonded brick and recessed lime mortar" : "Fine lime plaster and small worn spots";
            var pixels = new Color32[size * size];
            var random = new System.Random(392);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float grit = (float)random.NextDouble();
                float broad = Mathf.PerlinNoise(x * .023f, y * .021f);
                int value = Mathf.RoundToInt(219f + 17f * grit + 7f * broad);
                bool mortar = false;
                if (brick)
                {
                    int row = y / 32;
                    int shifted = (x + (row % 2) * 43) % size;
                    int column = shifted / 86;
                    float seam = Mathf.PerlinNoise(x * .052f + 3, y * .09f) * 2.2f;
                    mortar = y % 32 < 2 + seam || shifted % 86 < 2 + seam;
                    float fired = Mathf.PerlinNoise(column * .722f + 6.15f, row * .665f);
                    value = (int)(138 + fired * 70 + broad * 30 + grit * 23);
                    if (mortar) value = (int)(161 + broad * 24 + grit * 26);
                    else if (y % 32 < 6 || shifted % 86 < 5) value -= 24;
                }
                else if (broad > .71f) value -= (int)((broad - .71f) * 54);
                byte r = (byte)Mathf.Clamp(value, 0, 255);
                pixels[y * size + x] = brick && !mortar
                    ? new Color32(r, (byte)(r * .78f), (byte)(r * .66f), 255)
                    : new Color32(r, (byte)(r * .974f), (byte)(r * .943f), 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            texture.anisoLevel = 8;
            runtimeAssets.Add(texture);
            return texture;
        }

        private void SurfaceWall(string title, Vector3 position, Vector3 size, Material finish)
        {
            var surface = Node(title, room.transform, position);
            var vertices = new Vector3[24];
            var uv = new Vector2[24];
            var triangles = new int[36];
            Vector3[] normals = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
            for (int face = 0; face < normals.Length; face++)
            {
                Vector3 normal = normals[face];
                Vector3 across = face < 4 ? Vector3.Cross(Vector3.up, normal) : Vector3.right;
                Vector3 high = Vector3.Cross(normal, across);
                Vector3 center = Vector3.Scale(normal, size * .5f);
                Vector3 width = Vector3.Scale(across, size * .5f);
                Vector3 height = Vector3.Scale(high, size * .5f);
                int i = face * 4, t = face * 6;
                vertices[i] = center - width - height;
                vertices[i + 1] = center + width - height;
                vertices[i + 2] = center + width + height;
                vertices[i + 3] = center - width + height;
                for (int c = 0; c < 4; c++)
                {
                    Vector3 p = position + vertices[i + c];
                    uv[i + c] = new Vector2(Vector3.Dot(p, across) / 1.64f, Vector3.Dot(p, high) / 1.12f);
                }
                triangles[t] = i;
                triangles[t + 1] = i + 1;
                triangles[t + 2] = i + 2;
                triangles[t + 3] = i;
                triangles[t + 4] = i + 2;
                triangles[t + 5] = i + 3;
            }
            var mesh = new Mesh { name = title, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            if (finish == plaster) mesh.RecalculateTangents();
            runtimeAssets.Add(mesh);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = finish;
            surface.AddComponent<BoxCollider>().size = size;
            AddWallBoards(title, position, size);
        }

        // A continuous orthogonal wall shell. Rectangles are holes in (span, height).
        // Each grid cell contributes the two broad faces and only exposed edge faces;
        // hidden faces at joins are never generated. UVs retain the existing world scale.
        private GameObject BuildJoinedWall(string title, bool alongX, float plane, float thickness,
            float spanMin, float spanMax, float bottom, float top, Rect[] holes,
            Transform parent = null, Material finish = null, bool continuousLeafUv = false,
            bool collision = true)
        {
            var spanCuts = new System.Collections.Generic.SortedSet<float> { spanMin, spanMax };
            var heightCuts = new System.Collections.Generic.SortedSet<float> { bottom, top };
            void AddCut(System.Collections.Generic.SortedSet<float> cuts, float value)
            {
                // Rect's max property is min+size. Merge float-rounding-equivalent
                // boundaries so a shared lintel cannot yield micrometre-wide faces.
                foreach(float previous in cuts)
                    if(Mathf.Abs(previous-value)<.0001f) return;
                cuts.Add(value);
            }
            foreach (Rect hole in holes)
            {
                AddCut(spanCuts, Mathf.Clamp(hole.xMin, spanMin, spanMax));
                AddCut(spanCuts, Mathf.Clamp(hole.xMax, spanMin, spanMax));
                AddCut(heightCuts, Mathf.Clamp(hole.yMin, bottom, top));
                AddCut(heightCuts, Mathf.Clamp(hole.yMax, bottom, top));
            }
            var span = new float[spanCuts.Count]; spanCuts.CopyTo(span);
            var height = new float[heightCuts.Count]; heightCuts.CopyTo(height);
            int cols = span.Length - 1, rows = height.Length - 1;
            var filled = new bool[cols, rows];
            for (int i=0;i<cols;i++)
            for (int j=0;j<rows;j++)
            {
                Vector2 center = new Vector2((span[i]+span[i+1])*.5f,(height[j]+height[j+1])*.5f);
                bool solid = true;
                foreach (Rect hole in holes) if (hole.Contains(center)) { solid=false; break; }
                filled[i,j] = solid;
            }
            bool FilledAt(int i, int j) => i>=0 && i<cols && j>=0 && j<rows && filled[i,j];
            Vector3 Point(float u,float y,float side)
            {
                float depth = plane + thickness*.5f*side;
                return alongX ? new Vector3(u,y,depth) : new Vector3(depth,y,u);
            }

            var vertices = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var indices = new System.Collections.Generic.List<int>();
            Vector3 broad = alongX ? Vector3.forward : Vector3.right;
            Vector3 along = alongX ? Vector3.right : Vector3.forward;
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal)
            {
                if (Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0f)
                { Vector3 swap=b; b=d; d=swap; }
                int start=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                Vector3 across = Mathf.Abs(normal.y)<.5f ? Vector3.Cross(Vector3.up,normal) : Vector3.right;
                Vector3 high = Vector3.Cross(normal,across);
                for(int k=start;k<start+4;k++)
                {
                    Vector3 p=vertices[k];
                    // Door fronts use one uninterrupted full-leaf texture mapping.
                    // Plaster and all other callers retain their original world UVs.
                    if(continuousLeafUv && alongX && Mathf.Abs(normal.z)>.5f)
                        uv.Add(new Vector2((p.x-spanMin)/(spanMax-spanMin),(p.y-bottom)/(top-bottom)));
                    else
                        uv.Add(new Vector2(Vector3.Dot(p,across)/1.64f,Vector3.Dot(p,high)/1.12f));
                }
                indices.Add(start); indices.Add(start+1); indices.Add(start+2);
                indices.Add(start); indices.Add(start+2); indices.Add(start+3);
            }
            for(int i=0;i<cols;i++)
            for(int j=0;j<rows;j++)
            {
                if(!filled[i,j]) continue;
                float a=span[i], b=span[i+1], lo=height[j], hi=height[j+1];
                for(int sign=-1;sign<=1;sign+=2)
                    Quad(Point(a,lo,sign),Point(b,lo,sign),Point(b,hi,sign),Point(a,hi,sign),broad*sign);
                if(!FilledAt(i-1,j))
                    Quad(Point(a,lo,-1),Point(a,lo,1),Point(a,hi,1),Point(a,hi,-1),-along);
                if(!FilledAt(i+1,j))
                    Quad(Point(b,lo,-1),Point(b,lo,1),Point(b,hi,1),Point(b,hi,-1),along);
                if(!FilledAt(i,j-1))
                    Quad(Point(a,lo,-1),Point(b,lo,-1),Point(b,lo,1),Point(a,lo,1),Vector3.down);
                if(!FilledAt(i,j+1))
                    Quad(Point(a,hi,-1),Point(b,hi,-1),Point(b,hi,1),Point(a,hi,1),Vector3.up);
            }
            var surface = Node(title,parent != null ? parent : room.transform,Vector3.zero);
            var mesh = new Mesh { name=title };
            mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            runtimeAssets.Add(mesh);
            surface.AddComponent<MeshFilter>().sharedMesh=mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial=finish != null ? finish : plaster;
            if(!collision) return surface;
            // Combine runs in each row into collision boxes, never covering a hole.
            for(int j=0;j<rows;j++)
            {
                int i=0;
                while(i<cols)
                {
                    if(!filled[i,j]) { i++; continue; }
                    int first=i;
                    while(i<cols && filled[i,j]) i++;
                    float w=span[i]-span[first], h=height[j+1]-height[j];
                    var box=surface.AddComponent<BoxCollider>();
                    box.center=Point((span[i]+span[first])*.5f,(height[j]+height[j+1])*.5f,0f);
                    box.size=alongX ? new Vector3(w,h,thickness) : new Vector3(thickness,h,w);
                }
            }
            return surface;
        }

        private void BuildVillageBlock()
        {
            Material brick = MakeMaterial(new Color32(58, 48, 45, 255), .19f, ArchitecturalTexture(true));
            Material alternate = MakeMaterial(new Color32(52, 50, 49, 255), .22f, brick.mainTexture);
            Material stone = MakeMaterial(new Color32(73, 77, 73, 255), .28f, plaster.mainTexture);
            Material gutter = MakeMaterial(new Color32(34, 40, 42, 255), .68f, wetRoad.mainTexture);
            Solid("Tarmac", new Vector3(0, -.169f, 8.87f), new Vector3(36f, .314f, 5.63f), wetRoad);
            Solid("Near pavement slabs", new Vector3(0, -.084f, 5.77f), new Vector3(36f, .153f, 2.04f), stone);
            Solid("Far pavement", new Vector3(0, -.095f, 12.05f), new Vector3(36f, .161f, 1.85f), stone);
            Solid("East service alley pavement", new Vector3(5.86f, -.114f, -.09f), new Vector3(2.54f, .204f, 10.1f), stone);
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? 6.79f : 11.27f;
                Cube("Wet channel", room.transform, new Vector3(0, -.009f, z), new Vector3(36f, .011f, .27f), gutter);
                for (int i = 0; i < 39; i++)
                {
                    float x = -17.8f + i * .94f;
                    Cube("Stone kerb", room.transform, new Vector3(x, -.027f, z + (side == 0 ? -.065f : .065f)),
                        new Vector3(.926f, .061f, .137f), stone);
                    Cube("Pavement joint", room.transform, new Vector3(x, -.005f, side == 0 ? 5.79f : 12.03f),
                        new Vector3(.014f, .009f, side == 0 ? 1.84f : 1.44f), gutter);
                }
            }
            SurfaceWall("Alley boundary brickwork", new Vector3(7.17f, 1.17f, -.35f),
                new Vector3(.27f, 2.34f, 10.57f), brick);
            Cube("Alley coping stones", room.transform, new Vector3(7.17f, 2.35f, -.35f),
                new Vector3(.31f, .115f, 10.6f), stone);
            SurfaceWall("Storage building beyond alley", new Vector3(6.05f, 1.66f, -5.22f),
                new Vector3(3.38f, 3.42f, .38f), alternate);
            for (int i = 0; i < 5; i++)
            {
                float z = -4.22f + i * 1.59f;
                Cube("Alley paving joint", room.transform, new Vector3(5.85f, -.007f, z),
                    new Vector3(2.53f, .010f, .012f), gutter);
            }
            SurfaceWall("Building neighbouring the pharmacy", new Vector3(-6.66f, 2.45f, 2.40f),
                new Vector3(4.18f, 5.0f, 3.81f), alternate);

            BuildForest();
            
            Transform lamp = Node("Street lamp post", room.transform, StreetLampFoot).transform;
            Shape("Cast iron lamp post", PrimitiveType.Cylinder, lamp, new Vector3(0, 1.92f, 0),
                new Vector3(.099f, 1.94f, .099f), iron);
            Shape("Flared foot", PrimitiveType.Cylinder, lamp, new Vector3(0, .22f, 0),
                new Vector3(.198f, .24f, .193f), iron);
            Cube("Arm", lamp, new Vector3(0f, 3.79f, .17f), new Vector3(.079f, .072f, .41f), iron);
            Shape("Lamp cap", PrimitiveType.Sphere, lamp, new Vector3(0f, 3.823f, .32f),
                new Vector3(.49f, .13f, .33f), iron);
            Shape("Lamp lens", PrimitiveType.Sphere, lamp, new Vector3(0f, 3.772f, .32f),
                new Vector3(.37f, .072f, .23f), glow);

            for (int i = 0; i < 3; i++)
            {
                float z = -4.46f + i * 1.97f;
                var cover = Cube("Iron storm drain", room.transform, new Vector3(6.35f, -.005f, z),
                    new Vector3(.33f, .015f, .244f), iron);
                for (int slat = 0; slat < 5; slat++)
                    Cube("Drain slot", cover.transform, new Vector3(-.36f + slat * .18f, .52f, 0),
                        new Vector3(.068f, .046f, .77f), rubber);
            }
        }

    }
}
