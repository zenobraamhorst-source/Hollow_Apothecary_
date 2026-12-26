using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int SkullSides = 64, MouthHalfWidth = 8, ChinRow = 1, NoseRow = 5;
        private static readonly float[] FaceHeight = { -.127f, -.107f, -.093f, -.078f, -.059f, -.043f,
            -.027f, -.010f, .010f, .028f, .047f, .067f, .090f, .112f, .132f, .145f, .149f };
        private static readonly float[] FaceWidth = { .029f, .045f, .056f, .066f, .074f, .079f,
            .082f, .083f, .082f, .079f, .079f, .080f, .079f, .072f, .054f, .031f, .001f };
        private static readonly float[] FaceDepth = { .050f, .072f, .083f, .089f, .091f, .092f,
            .089f, .087f, .085f, .085f, .087f, .088f, .087f, .081f, .063f, .040f, .001f };
        private readonly int[] mouthBorder = new int[MouthSides];
        private Vector3[] faceRest, facePoints;
        private float[] mouthAngles;
        private Mesh faceMesh;

        private void BuildFaceMesh()
        {
            int skull = SkullSides * FaceHeight.Length;
            faceRest = new Vector3[skull + MouthSides];
            facePoints = new Vector3[faceRest.Length];
            var uv = new Vector2[facePoints.Length];
            var triangles = new List<int>();
            for (int row = 0; row < FaceHeight.Length; row++)
            for (int i = 0; i < SkullSides; i++)
            {
                // The UV seam is behind the ear. The mouth contour is welded into the skin.
                int side = i - SkullSides / 2;
                int a = SkullIndex(row, side);
                faceRest[a] = SkullPoint(row, side * 2f * Mathf.PI / SkullSides);
                uv[a] = new Vector2((side / (float)SkullSides + .5f), FaceV(faceRest[a].y));
                bool cutout = row >= ChinRow && row < NoseRow && side >= -MouthHalfWidth && side < MouthHalfWidth;
                if (row == FaceHeight.Length - 1 || cutout) continue;
                int b = SkullIndex(row, side + 1);
                AddFaceStrip(triangles, a, b, a + SkullSides, b + SkullSides);
            }

            int midpoint = (ChinRow + NoseRow) / 2, k = 0;
            for (int row = midpoint; row < NoseRow; row++) mouthBorder[k++] = SkullIndex(row, MouthHalfWidth);
            for (int col = MouthHalfWidth; col > -MouthHalfWidth; col--) mouthBorder[k++] = SkullIndex(NoseRow, col);
            for (int row = NoseRow; row > ChinRow; row--) mouthBorder[k++] = SkullIndex(row, -MouthHalfWidth);
            for (int col = -MouthHalfWidth; col < MouthHalfWidth; col++) mouthBorder[k++] = SkullIndex(ChinRow, col);
            for (int row = ChinRow; row < midpoint; row++) mouthBorder[k++] = SkullIndex(row, MouthHalfWidth);

            mouthAngles = new float[MouthSides];
            for (int i = 0; i < MouthSides; i++)
            {
                int boundary = mouthBorder[i];
                int row = boundary / SkullSides;
                int col = boundary % SkullSides - SkullSides / 2;
                mouthAngles[i] = Mathf.Atan2((row - midpoint) / (float)(NoseRow - midpoint), col / (float)MouthHalfWidth);
                uv[skull + i] = new Vector2(Mathf.Lerp(.436f, .564f, (Mathf.Cos(mouthAngles[i]) + 1f) / 2),
                    FaceV(-.071f + Mathf.Sin(mouthAngles[i]) * .017f));
                int next = (i + 1) % MouthSides;
                AddFaceStrip(triangles, boundary, mouthBorder[next], skull + i, skull + next);
            }

            faceMesh = new Mesh { name = "Welded face and articulated jaw", vertices = faceRest, uv = uv,
                triangles = triangles.ToArray() };
            faceMesh.MarkDynamic();
            runtimeAssets.Add(faceMesh);
            faceMaterial = MakeMaterial(skin.color, .10f);
            ApplySurfaceNormal(faceMaterial, "SkinPoresNormal", .07f, new Vector2(2.3f, 1.7f));
            GameObject model = Node("Head skin", head, Vector3.zero);
            model.AddComponent<MeshFilter>().sharedMesh = faceMesh;
            model.AddComponent<MeshRenderer>().sharedMaterial = faceMaterial;
        }

        private static int SkullIndex(int row, int side) =>
            row * SkullSides + (side + SkullSides / 2 + SkullSides) % SkullSides;

        private static void AddFaceStrip(List<int> indices, int a, int b, int c, int d)
        {
            indices.Add(a);
            indices.Add(c);
            indices.Add(b);
            indices.Add(b);
            indices.Add(c);
            indices.Add(d);
        }

        private static float FaceV(float height) => Mathf.InverseLerp(FaceHeight[0], FaceHeight[FaceHeight.Length - 1], height);

        private Vector3 SkullPoint(int row, float angle)
        {
            float column = Mathf.Repeat(angle * (SkullSides / (2f * Mathf.PI)) + SkullSides * .5f, SkullSides);
            int i = Mathf.FloorToInt(column) % SkullSides;
            Vector3[] grid = blenderCustomers[currentLookIndex].Face;
            int start = row * SkullSides;
            return Vector3.Lerp(grid[start + i], grid[start + (i + 1) % SkullSides], column - Mathf.Floor(column));
        }

        private void BeginJawDeformation(float amount)
        {
            int skull = faceRest.Length - MouthSides;
            for (int i = 0; i < skull; i++)
            {
                Vector3 rest = faceRest[i];
                float chin = Mathf.InverseLerp(-.044f, -.119f, rest.y);
                float front = Mathf.InverseLerp(.03f, -.087f, rest.z);
                float deformation = chin * front * amount;
                facePoints[i] = rest + new Vector3(0, -.028f * deformation, .012f * deformation);
            }
        }

    }
}
