using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int EyeSides = 36;
        private sealed class VisitorEye
        {
            public Mesh Surface, Lids;
            public Renderer Renderer;
            public readonly Vector3[] SurfacePoints = new Vector3[EyeSides + 1];
            public readonly Vector2[] SurfaceUv = new Vector2[EyeSides + 1];
            public readonly Vector3[] LidPoints = new Vector3[EyeSides * 3];
            public readonly Vector2[] LidUv = new Vector2[EyeSides * 3];
            public readonly Vector3[] OuterRim = new Vector3[EyeSides];
            public readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();
            public float Blink = -1f, PupilRadius = .004f;
        }

        private readonly VisitorEye[] visitorEyes = new VisitorEye[2];
        private Material eyeMaterial;

        private void BuildEye(int index)
        {
            var eye = visitorEyes[index] = new VisitorEye();
            eye.Surface = new Mesh { name = "Continuous cornea" };
            eye.Lids = new Mesh { name = "Upper and lower eyelids" };
            eye.Surface.MarkDynamic();
            eye.Lids.MarkDynamic();
            runtimeAssets.Add(eye.Surface);
            runtimeAssets.Add(eye.Lids);

            var surfaceTriangles = new List<int>();
            var lidTriangles = new List<int>();
            for (int i = 0; i < EyeSides; i++)
            {
                int next = (i + 1) % EyeSides;
                surfaceTriangles.Add(0);
                surfaceTriangles.Add(next + 1);
                surfaceTriangles.Add(i + 1);
                AddFaceStrip(lidTriangles, i + EyeSides, next + EyeSides, i, next);
                AddFaceStrip(lidTriangles, i + EyeSides * 2, next + EyeSides * 2, i + EyeSides, next + EyeSides);
            }
            eye.Surface.vertices = eye.SurfacePoints;
            eye.Surface.SetTriangles(surfaceTriangles, 0);
            eye.Lids.vertices = eye.LidPoints;
            eye.Lids.SetTriangles(lidTriangles, 0);
            GameObject surface = Node("Eye surface", head, Vector3.zero);
            surface.AddComponent<MeshFilter>().sharedMesh = eye.Surface;
            eye.Renderer = surface.AddComponent<MeshRenderer>();
            eye.Renderer.sharedMaterial = eyeMaterial;
            GameObject lids = Node("Eyelids", head, Vector3.zero);
            lids.AddComponent<MeshFilter>().sharedMesh = eye.Lids;
            lids.AddComponent<MeshRenderer>().sharedMaterial = faceMaterial;
        }

        private void ShapeEye(int index, float blink, bool newFace = false)
        {
            VisitorEye eye = visitorEyes[index];
            if (!newFace && Mathf.Abs(eye.Blink - blink) < .002f) return;
            eye.Blink = blink;
            Look look = CurrentLook;
            float side = index == 0 ? -1f : 1f;
            float centerX = look.Eyes * side;
            float centerY = look.EyeHeight;
            float halfWidth = .0168f * look.EyeWidth;
            float tilt = EyeCornerSlopes[currentLookIndex] * side;
            float depth = FrontOfSkull(centerX, centerY).z;
            float lidDrop = Mathf.Lerp(.0082f, .0057f, look.Age);
            for (int i = 0; i < EyeSides; i++)
            {
                float a = i * (Mathf.PI * 2 / EyeSides);
                float x = Mathf.Cos(a) * halfWidth;
                float arc = Mathf.Sin(a);
                float height = arc > 0 ? lidDrop * UpperLidHeights[currentLookIndex] : .0051f;
                float opened = Mathf.Pow(Mathf.Abs(arc), 1.22f) * Mathf.Sign(arc) * height;
                float y = Mathf.Lerp(opened, -.0017f * Mathf.Abs(arc) + opened * .035f, blink) + x * tilt;
                float center = x / halfWidth;
                Vector3 inner = FrontOfSkull(centerX + x, centerY + y);
                inner.z -= .00145f + .00125f * (1 - center * center);
                eye.SurfacePoints[i + 1] = inner;
                eye.SurfaceUv[i + 1] = new Vector2(x, y - x * tilt);
                if (newFace)
                {
                    Vector3 outer = FrontOfSkull(centerX + x * 1.44f,
                        centerY + arc * (arc > 0 ? .0139f : .0129f) + x * tilt);
                    // Set the outside edge just into the cheek or brow to conceal the mesh join.
                    eye.OuterRim[i] = outer + Vector3.forward * .0013f;
                }
                eye.LidPoints[i] = inner;
                Vector3 crease = Vector3.Lerp(inner, eye.OuterRim[i], .43f);
                float surfaceZ = FrontOfSkull(crease.x, crease.y).z;
                crease.z = Mathf.Min(crease.z, surfaceZ - .00105f);
                eye.LidPoints[i + EyeSides] = crease;
                eye.LidPoints[i + 2 * EyeSides] = eye.OuterRim[i];
                for (int band = 0; band <= 2; band++)
                {
                    int vertex = i + EyeSides * band;
                    eye.LidUv[vertex] = FaceCoordinates(eye.LidPoints[vertex]);
                }
            }
            eye.SurfacePoints[0] = new Vector3(centerX, centerY - .0017f * blink, depth - .0034f - .0038f * (1 - blink));
            eye.SurfaceUv[0] = new Vector2(0, -.0017f * blink);
            eye.Surface.uv = eye.SurfaceUv;
            eye.Lids.uv = eye.LidUv;
            Deform(eye.Surface, eye.SurfacePoints);
            Deform(eye.Lids, eye.LidPoints);
            eye.Lids.RecalculateTangents();
        }

        private static readonly float[] EyeCornerSlopes = { .10f, -.13f, -.04f, -.18f, -.09f, .02f, .20f, -.05f, -.16f, .13f, .05f };
        private static readonly float[] UpperLidHeights = { 1.10f, .95f, .78f, .92f, 1.03f, .90f, 1.15f, .83f, .85f, .96f, 1.12f };

        private void SetEye(int index, float gaze, float radius, bool silver, float demonReveal = 0f)
        {
            VisitorEye eye = visitorEyes[index];
            eye.PupilRadius = radius;
            Color color = silver ? new Color32(143, 155, 126, 255) : CurrentLook.Iris;
            // The ID camera and ApplyLook both use the normal-eye default.
            eye.Properties.SetFloat("_DemonReveal", demonReveal);
            eye.Properties.SetColor("_Iris", color);
            eye.Properties.SetFloat("_MedialSide", index == 0 ? 1f : -1f);
            eye.Properties.SetVector("_EyeState", new Vector4(gaze, 0, radius, silver && index == 1 ? 1.48f : 1f));
            eye.Renderer.SetPropertyBlock(eye.Properties);
        }

        private Vector2 FaceCoordinates(Vector3 point)
        {
            int hi = 1;
            while (hi < FaceHeight.Length - 1 && point.y > FaceHeight[hi]) hi++;
            float blend = Mathf.InverseLerp(FaceHeight[hi - 1], FaceHeight[hi], point.y);
            float width = Mathf.Lerp(SkullPoint(hi - 1, Mathf.PI * .5f).x, SkullPoint(hi, Mathf.PI * .5f).x, blend);
            return new Vector2(.5f + Mathf.Asin(Mathf.Clamp(point.x / width, -.98f, .98f)) / (2f * Mathf.PI),
                FaceV(point.y));
        }
    }
}
