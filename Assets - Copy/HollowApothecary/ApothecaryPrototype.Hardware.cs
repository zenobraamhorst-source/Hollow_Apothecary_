using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private void HardwareTube(string name, Transform parent, Vector3[] spine, float[] radius, int sides, Material material)
        {
            var points = new Vector3[spine.Length * (sides + 1)];
            var normals = new Vector3[points.Length];
            var uv = new Vector2[points.Length];
            var faces = new List<int>((spine.Length - 1) * sides * 6);
            for (int ring = 0; ring < spine.Length; ring++)
            {
                Vector3 tangent = (spine[Mathf.Min(ring + 1, spine.Length - 1)] - spine[Mathf.Max(0, ring - 1)]).normalized;
                Vector3 side = Vector3.Cross(tangent, Mathf.Abs(tangent.y) > .94f ? Vector3.forward : Vector3.up).normalized;
                Vector3 up = Vector3.Cross(tangent, side);
                for (int k = 0; k <= sides; k++)
                {
                    float angle = k * 2f * Mathf.PI / sides;
                    Vector3 radial = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    int vertex = ring * (sides + 1) + k;
                    points[vertex] = spine[ring] + radial * radius[ring];
                    normals[vertex] = radial;
                    uv[vertex] = new Vector2(k / (float)sides, ring / (spine.Length - 1f));
                    if (k < sides && ring < spine.Length - 1)
                        AddFaceStrip(faces, vertex + 1, vertex, vertex + sides + 2, vertex + sides + 1);
                }
            }

            var mesh = new Mesh { name = name, vertices = points, normals = normals, uv = uv, triangles = faces.ToArray() };
            mesh.RecalculateTangents();
            runtimeAssets.Add(mesh);
            AttachMesh(Node(name, parent, Vector3.zero), mesh, material);
        }

        private void SlottedFastener(Transform parent, Vector3 at, float facing)
        {
            Shape("Domed brass screw", PrimitiveType.Sphere, parent, at, new Vector3(.009f, .009f, .0045f), brass);
            Cube("Screwdriver slot", parent, at + Vector3.forward * (facing * .0024f),
                new Vector3(.0062f, .0011f, .0008f), rubber).transform.localRotation = Quaternion.Euler(0, 0, 28);
        }

        private void FitDoorPlate(Transform parent, Vector3 at, float facing, bool keyhole)
        {
            BeveledBlock("Timeworn brass escutcheon", parent, at - Vector3.up * .053f,
                new Vector3(.057f, .204f, .011f), .0045f, brass);
            SlottedFastener(parent, at + new Vector3(0, .034f, facing * .0070f), facing);
            SlottedFastener(parent, at + new Vector3(0, -.139f, facing * .0070f), facing);
            if (!keyhole) return;
            Vector3 center = at + new Vector3(0, -.099f, facing * .008f);
            Shape("Round keyhole", PrimitiveType.Sphere, parent, center, new Vector3(.014f, .018f, .003f), rubber);
            Cube("Keyway throat", parent, center + Vector3.down * .010f, new Vector3(.0072f, .014f, .0035f), rubber);
        }

        private void FitDoorLever(Transform handle, float reach, float facing, ActionAt use, int index = 0)
        {
            Shape("Spindle collar", PrimitiveType.Sphere, handle, new Vector3(0, 0, .012f * facing),
                new Vector3(.046f, .045f, .027f), brass);
            var spine = new[]
            {
                new Vector3(0, 0, facing * .016f),
                new Vector3(0, 0, facing * .044f),
                new Vector3(reach * .18f, .005f, facing * .060f),
                new Vector3(reach * .48f, .004f, facing * .064f),
                new Vector3(reach * .76f, -.004f, facing * .058f),
                new Vector3(reach * .96f, -.012f, facing * .045f),
                new Vector3(reach, -.012f, facing * .038f)
            };
            HardwareTube("Curved cast brass lever", handle, spine,
                new[] { .013f, .016f, .017f, .015f, .012f, .008f, .001f }, 14, brass);
            HitArea("Take hold of the door lever", handle, new Vector3(reach * .50f, 0, facing * .046f),
                new Vector3(Mathf.Abs(reach) + .038f, .058f, .081f), use, index);
        }

        private void DressDoorHinges(Transform door, float height, float facing)
        {
            for (int index = 0; index < 3; index++)
            {
                float y = .29f + (height - .61f) * index * .5f;
                BeveledBlock("Hinge leaf with rounded corners", door, new Vector3(.046f, y, facing * .054f),
                    new Vector3(.101f, .104f, .008f), .003f, brass);
                Shape("Brass hinge knuckle", PrimitiveType.Cylinder, door, new Vector3(0, y, facing * .067f),
                    new Vector3(.022f, .051f, .022f), brass);
                for (int ring = -1; ring <= 1; ring++)
                    Shape("Pin between hinge knuckles", PrimitiveType.Cylinder, door,
                        new Vector3(0, y + ring * .039f, facing * .067f), new Vector3(.024f, .0025f, .024f), iron);
                SlottedFastener(door, new Vector3(.064f, y + .030f, facing * .060f), facing);
                SlottedFastener(door, new Vector3(.064f, y - .030f, facing * .060f), facing);
            }
        }

        private void DressCounterTelephone(Transform phone, Material bakelite, Material keys)
        {
            Material receiver = MakeMaterial(new Color32(38, 35, 29, 255), .51f);
            BeveledBlock("Bakelite desktop telephone body", phone, Vector3.up * .059f,
                new Vector3(.294f, .108f, .243f), .020f, bakelite);
            BeveledBlock("Raised receiver cradle", phone, new Vector3(0, .116f, .049f),
                new Vector3(.279f, .075f, .102f), .021f, bakelite);
            Transform keypad = Node("Recessed dial panel", phone, new Vector3(-.017f, .114f, -.066f)).transform;
            keypad.localRotation = Quaternion.Euler(-14f, 0, 0);
            BeveledBlock("Number pad surround", keypad, Vector3.zero, new Vector3(.152f, .019f, .099f), .006f, rubber);
            for (int i = 0; i < 12; i++)
            {
                float x = (i % 3 - 1) * .039f, z = (i / 3 - 1.5f) * -.0217f;
                BeveledBlock("Telephone dial key", keypad, new Vector3(x, .014f, z),
                    new Vector3(.030f, .010f, .017f), .003f, keys);
                string numeral = i < 9 ? (i + 1).ToString() : i == 9 ? "*" : i == 10 ? "0" : "#";
                Sign(keypad, new Vector3(x, .0198f, z), numeral, .009f, Ink)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Vector3[] arc = { new Vector3(-.151f,.154f,.056f),new Vector3(-.129f,.168f,.054f),
                new Vector3(-.104f,.176f,.051f),new Vector3(-.074f,.185f,.050f),new Vector3(-.033f,.194f,.048f),
                new Vector3(.032f,.194f,.048f),new Vector3(.077f,.185f,.050f),new Vector3(.105f,.176f,.051f),
                new Vector3(.131f,.168f,.054f),new Vector3(.153f,.154f,.056f) };
            HardwareTube("Curved separate Bakelite handset", phone, arc,
                new[] { .004f,.035f,.040f,.026f,.019f,.019f,.025f,.039f,.033f,.004f }, 20, receiver);
            for (int x = -1; x <= 1; x += 2)
            {
                BeveledBlock("Molded earpiece grille", phone, new Vector3(x * .117f, .150f, .079f),
                    new Vector3(.060f, .034f, .036f), .008f, receiver);
                for (int grille = 0; grille < 3; grille++)
                    Cube("Receiver sound slot", phone, new Vector3(x * .117f, .140f + grille * .008f, .098f),
                        new Vector3(.028f, .0019f, .003f), rubber);
            }

            const int coils = 73;
            var coil = new Vector3[coils];
            var thickness = new float[coils];
            for (int i = 0; i < coils; i++)
            {
                float t = i / (coils - 1f), spiral = t * 25f * Mathf.PI;
                float loop = .011f * Mathf.Sin(t * Mathf.PI);
                coil[i] = new Vector3(-.13f - .093f * Mathf.Sin(t * Mathf.PI) + loop * Mathf.Cos(spiral),
                    Mathf.Lerp(.146f, .039f, t) + loop * Mathf.Sin(spiral), Mathf.Lerp(.084f, -.045f, t));
                thickness[i] = .0026f;
            }
            HardwareTube("Coiled handset cord", phone, coil, thickness, 7, rubber);
            HitArea("Answer the counter telephone", phone, Vector3.up * .096f, new Vector3(.335f, .22f, .29f), ActionAt.Phone);
        }
    }
}
