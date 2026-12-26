using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private void BuildLapel(int side)
        {
            var points = new[]
            {
                new Vector3(side * .049f, 1.588f, -.053f),
                new Vector3(side * .087f, 1.553f, -.084f),
                new Vector3(side * .116f, 1.492f, -.106f),
                new Vector3(side * .085f, 1.484f, -.121f),
                new Vector3(side * .102f, 1.456f, -.111f),
                new Vector3(side * .037f, 1.348f, -.137f),
                new Vector3(side * .024f, 1.483f, -.132f),
                new Vector3(side * .057f, 1.509f, -.142f)
            };
            int[] indices = { 7, 0, 1, 7, 1, 2, 7, 2, 3, 7, 3, 4, 7, 4, 5, 7, 5, 6, 7, 6, 0 };
            if (side < 0) System.Array.Reverse(indices);
            var uv = new[] { new Vector2(.13f, 1), new Vector2(.5f, .89f), new Vector2(1, .57f),
                new Vector2(.69f, .51f), new Vector2(.83f, .40f), new Vector2(.2f, 0),
                new Vector2(.08f, .53f), new Vector2(.37f, .65f) };
            var mesh = new Mesh { name = "Rolled jacket lapel", vertices = points, uv = uv, triangles = indices };
            mesh.RecalculateNormals();
            runtimeAssets.Add(mesh);
            GameObject lapel = Node("Rolled lapel", body, Vector3.zero);
            lapel.AddComponent<MeshFilter>().sharedMesh = mesh;
            lapel.AddComponent<MeshRenderer>().sharedMaterial = lining;
        }

        private void DressRoom()
        {
            DressWorkSink();
            Material clockFace = MakeMaterial(new Color32(195, 180, 144, 255), .12f);
            Transform clock = Node("Wandklok", room.transform, new Vector3(CabinetSite.x, 2.764f, -4.632f)).transform;
            clock.localRotation = Quaternion.Euler(0, 180, 0);
            Shape("Bakelieten rand", PrimitiveType.Cylinder, clock, Vector3.zero, new Vector3(.433f, .027f, .433f), darkWood)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shape("Wijzerplaat", PrimitiveType.Cylinder, clock, new Vector3(0, 0, -.029f),
                new Vector3(.357f, .013f, .357f), clockFace).transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                Cube("Uurmarkering", clock, new Vector3(Mathf.Sin(angle) * .148f, Mathf.Cos(angle) * .148f, -.046f),
                    new Vector3(.011f, .016f, .003f), iron).transform.localRotation = Quaternion.Euler(0, 0, -i * 30f);
            }
            Cube("Uurwijzer", clock, new Vector3(-.036f, -.017f, -.050f), new Vector3(.013f, .082f, .004f), iron)
                .transform.localRotation = Quaternion.Euler(0, 0, -64f);
            Cube("Minuutwijzer", clock, new Vector3(.043f, .044f, -.053f), new Vector3(.009f, .124f, .004f), iron)
                .transform.localRotation = Quaternion.Euler(0, 0, -45f);
        }
        // A contour goes from the outside edge towards the drain. The first
        // four rings use a rectangular outline with a small chamfer.
        private void SinkSurface(Transform parent, string label, Material finish,
            Vector3[] rings, int rectangular = 0)
        {
            const int sides = 80;
            var vertices = new Vector3[rings.Length * sides];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(rings.Length - 1) * sides * 6];
            int cursor = 0;
            for (int j = 0; j < rings.Length; ++j)
            for (int i = 0; i < sides; ++i)
            {
                float a = i * (2f * Mathf.PI / sides);
                float x = Mathf.Cos(a), z = Mathf.Sin(a);
                bool square = j < rectangular;
                float norm = square ? 1f / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) : 1f;
                Vector3 p = rings[j];
                int v = j * sides + i;
                vertices[v] = new Vector3(x * norm * p.x, p.y, (square ? .05f : .092f) + z * norm * p.z);
                uv[v] = new Vector2(vertices[v].x + .64f, vertices[v].z + .325f);
                if (j == 0) continue;
                int next = j * sides + (i + 1) % sides;
                indices[cursor++] = v - sides;
                indices[cursor++] = v;
                indices[cursor++] = next;
                indices[cursor++] = v - sides;
                indices[cursor++] = next;
                indices[cursor++] = next - sides;
            }
            Mesh surface = new Mesh { name = label, vertices = vertices, triangles = indices, uv = uv };
            surface.RecalculateNormals();
            surface.RecalculateBounds();
            runtimeAssets.Add(surface);
            var piece = Node(label, parent, Vector3.zero);
            piece.AddComponent<MeshFilter>().sharedMesh = surface;
            piece.AddComponent<MeshRenderer>().sharedMaterial = finish;
        }

        private void BuildRecessedBasin(Transform sink, Material enamel)
        {
            // Keep the original solid collision volume, with an open upper cabinet.
            var bounds = Node("Utility cabinet", sink, new Vector3(0, .425f, .05f));
            bounds.AddComponent<BoxCollider>().size = new Vector3(1.19f, .84f, .67f);
            Cube("Lower cabinet", sink, new Vector3(0, .315f, .05f), new Vector3(1.19f, .62f, .67f), painted);
            for (int side = -1; side <= 1; side += 2)
            {
                Cube("Cabinet side", sink, new Vector3(side * .573f, .729f, .05f),
                    new Vector3(.044f, .23f, .67f), painted);
                Cube("Cabinet rail", sink, new Vector3(0, .729f, .05f + side * .313f),
                    new Vector3(1.104f, .23f, .044f), painted);
            }
            var porcelain = MakeMaterial(new Color32(209, 208, 187, 255), .64f);
            var metal = MakeMaterial(new Color32(124, 120, 99, 255), .61f, null, .68f);
            var dark = MakeMaterial(new Color32(25, 23, 18, 255), .17f);
            SinkSurface(sink, "Cut stone counter", enamel, new[] {
                new Vector3(.629f,.814f,.365f), new Vector3(.638f,.825f,.373f),
                new Vector3(.638f,.909f,.373f), new Vector3(.627f,.919f,.362f),
                new Vector3(.399f,.919f,.256f), new Vector3(.352f,.919f,.213f)
            }, 4);
            SinkSurface(sink, "Rolled porcelain and recessed bowl", porcelain, new[] {
                new Vector3(.377f,.917f,.235f), new Vector3(.374f,.929f,.232f),
                new Vector3(.364f,.938f,.222f), new Vector3(.351f,.941f,.209f),
                new Vector3(.341f,.938f,.199f), new Vector3(.331f,.928f,.189f),
                new Vector3(.324f,.911f,.182f), new Vector3(.316f,.867f,.174f),
                new Vector3(.296f,.810f,.157f), new Vector3(.270f,.778f,.142f),
                new Vector3(.231f,.752f,.124f), new Vector3(.175f,.737f,.104f),
                new Vector3(.092f,.726f,.074f), new Vector3(.043f,.721f,.043f),
                new Vector3(.037f,.716f,.037f)
            });
            SinkSurface(sink, "Recessed drain flange", metal, new[] {
                new Vector3(.044f,.7215f,.044f), new Vector3(.040f,.724f,.040f),
                new Vector3(.030f,.724f,.030f), new Vector3(.027f,.720f,.027f),
                new Vector3(.026f,.701f,.026f)
            });
            Shape("Drain opening", PrimitiveType.Cylinder, sink, new Vector3(0,.700f,.092f),
                new Vector3(.056f,.002f,.056f), dark);
            for (int i = -2; i <= 2; ++i)
                Cube("Drain grille", sink, new Vector3(.009f * i,.715f,.092f),
                    new Vector3(.003f,.003f,2f * Mathf.Sqrt(.027f * .027f - i*i*.009f*.009f)), metal);
            // The brass outlet projects over the bowl.
            Shape("Tap outlet", PrimitiveType.Cylinder, sink, new Vector3(0,1.103f,-.003f),
                new Vector3(.044f,.026f,.044f), brass);
            Shape("Tap aerator", PrimitiveType.Cylinder, sink, new Vector3(0,1.077f,-.003f),
                new Vector3(.032f,.0015f,.032f), dark);
        }

        private void DressWorkSink()
        {
            Transform sink = Node("Porcelain work sink", room.transform, new Vector3(2.49f, 0, -4.32f)).transform;
            Material enamel = MakeMaterial(new Color32(180, 179, 158, 255), .39f, plaster.mainTexture);
            Material grout = MakeMaterial(new Color32(125, 123, 104, 255), .13f);
            Cube("Backsplash grout", sink, new Vector3(0, 1.446f, -.277f), new Vector3(1.38f, .887f, .046f), grout);
            for (int row = 0; row < 5; row++)
            for (int column = 0; column < 8; column++)
            {
                float x = -.587f + column * .167f;
                float y = 1.102f + row * .167f;
                Cube("Cream backsplash tile", sink, new Vector3(x, y, -.242f), new Vector3(.161f, .161f, .025f), enamel);
            }
            BuildRecessedBasin(sink, enamel);
            Transform faucet = Node("Aged brass faucet", sink, new Vector3(0, .912f, -.181f)).transform;
            Shape("Faucet foot", PrimitiveType.Cylinder, faucet, new Vector3(0, .016f, 0),
                new Vector3(.118f, .024f, .117f), brass);
            Shape("Faucet stem", PrimitiveType.Capsule, faucet, new Vector3(0, .112f, .002f),
                new Vector3(.047f, .111f, .054f), brass);
            Shape("Spout", PrimitiveType.Capsule, faucet, new Vector3(0, .207f, .087f),
                new Vector3(.036f, .105f, .043f), brass).transform.localRotation = Quaternion.Euler(83, 0, 0);
            for (int i = -1; i <= 1; i += 2)
            {
                Shape("Round tap", PrimitiveType.Cylinder, sink, new Vector3(i * .145f, .943f, -.176f),
                    new Vector3(.075f, .031f, .075f), brass);
                BeveledBlock("Oak sink cabinet door", sink, new Vector3(i * .288f, .421f, .391f),
                    new Vector3(.509f, .696f, .043f), .014f, darkWood);
                var pull = Node("Basin cupboard hardware", sink, new Vector3(i * .20f, .642f, .425f)).transform;
                pull.localRotation = Quaternion.Euler(0, 180, 0);
                FitDrawerPull(pull, Vector3.zero);
            }
            BuildBottle("Hand soap", sink, new Vector3(.455f, .925f, -.104f), calmGlass, .101f).transform.localScale *= .78f;
        }
    }
}
