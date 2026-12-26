using UnityEngine;
using System.Collections.Generic;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private readonly Material[] medicinePrint = new Material[ApothecaryShift.Medicines.Length];
        private readonly Material[] medicineCapPrint = new Material[ApothecaryShift.Medicines.Length];
        private readonly Mesh[] medicineBodies = new Mesh[ApothecaryShift.Medicines.Length];
        private readonly Mesh[] medicineFaces = new Mesh[ApothecaryShift.Medicines.Length];
        private readonly Mesh[] medicineCaps = new Mesh[ApothecaryShift.Medicines.Length];

        private void BuildPackageArt()
        {
            for (int i = 0; i < ApothecaryShift.Medicines.Length; i++)
            {
                string key = ApothecaryShift.Medicines[i].Code.Replace("-", "");
                medicinePrint[i] = MakeMaterial(Color.white, .19f, SurfaceTexture("Pack" + key));
                medicineCapPrint[i] = MakeMaterial(Color.white, .18f, SurfaceTexture("Cap" + key));
                Vector3 size = PackageSize(i);
                medicineBodies[i] = BeveledMesh(size, .0031f, "Folded carton " + key);
                medicineFaces[i] = PrintedCardMesh(size.x - .009f, size.y - .009f, "Carton image " + key);
                medicineCaps[i] = PrintedCardMesh(size.x - .009f, size.z - .009f, "Top code " + key);
            }
        }

        private static Vector3 PackageSize(int index)
        {
            switch (index % 4)
            {
                case 0: return new Vector3(.224f, .330f, .135f);
                case 1: return new Vector3(.264f, .277f, .122f);
                case 2: return new Vector3(.258f, .237f, .128f);
                default: return new Vector3(.209f, .346f, .135f);
            }
        }

        private GameObject BuildPackage(string title, int index, Transform parent, Vector3 position, ActionAt? action = null, int address = 0)
        {
            Vector3 size = PackageSize(index);
            var box = Node(title, parent, position + Vector3.down * ((.346f - size.y) * .23f));
            AttachMesh(box, medicineBodies[index], carton[index]);
            if (action.HasValue)
            {
                var collider = box.AddComponent<BoxCollider>();
                collider.size = size;
                Register(box, action.Value, address);
            }
            var face = Node("Printed carton face", box.transform, Vector3.back * (size.z * .5f + .0007f));
            AttachMesh(face, medicineFaces[index], medicinePrint[index]);
            var cap = Node("Ink code on top flap", box.transform, Vector3.up * (size.y * .5f + .0007f));
            cap.transform.localRotation = Quaternion.Euler(90, 0, 0);
            AttachMesh(cap, medicineCaps[index], medicineCapPrint[index]);
            // Ink follows the carton surface; its thousandth-of-a-metre offset is not a second caster.
            face.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cap.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Cube("Glued carton seam", box.transform, new Vector3(-size.x * .50f, 0, size.z * .32f),
                new Vector3(.001f, size.y * .92f, .008f), paperStock);
            return box;
        }

        private Mesh PrintedCardMesh(float width, float height, string title)
        {
            float x = width * .5f, y = height * .5f;
            var mesh = new Mesh
            {
                name = title,
                vertices = new[] { new Vector3(-x, -y, 0), new Vector3(-x, y, 0), new Vector3(x, y, 0), new Vector3(x, -y, 0) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.RecalculateNormals();
            runtimeAssets.Add(mesh);
            return mesh;
        }

        private static void AttachMesh(GameObject obj, Mesh mesh, Material material)
        {
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private GameObject BeveledBlock(string title, Transform parent, Vector3 at, Vector3 size, float edge, Material material)
        {
            GameObject block = Node(title, parent, at);
            AttachMesh(block, BeveledMesh(size, edge, title), material);
            return block;
        }

        private Mesh BeveledMesh(Vector3 size, float edge, string title)
        {
            Vector3 half = size * .5f;
            Vector3 core = half - Vector3.one * edge;
            var vertices = new List<Vector3>(96);
            var normals = new List<Vector3>(96);
            var uv = new List<Vector2>(96);
            var faces = new List<int>(324);
            Vector3[] axes = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

            foreach (Vector3 normal in axes)
            {
                Vector3 right = Mathf.Abs(normal.y) > .9f ? Vector3.right : Vector3.Cross(Vector3.up, normal);
                Vector3 up = Vector3.Cross(normal, right);
                float width = Mathf.Abs(Vector3.Dot(half, right));
                float height = Mathf.Abs(Vector3.Dot(half, up));
                Vector3 depth = Vector3.Scale(half, normal);
                float[] xs = { -width, -width + edge, width - edge, width };
                float[] ys = { -height, -height + edge, height - edge, height };
                int offset = vertices.Count;
                for (int row = 0; row < 4; row++)
                for (int column = 0; column < 4; column++)
                {
                    Vector3 corner = depth + right * xs[column] + up * ys[row];
                    Vector3 nearest = Vector3.Max(-core, Vector3.Min(core, corner));
                    Vector3 curve = (corner - nearest).normalized;
                    vertices.Add(nearest + curve * edge);
                    normals.Add(curve);
                    uv.Add(width >= height ? new Vector2(.5f + ys[row] / .70f, .5f + xs[column] / .70f) :
                        new Vector2(.5f + xs[column] / .70f, .5f + ys[row] / .70f));
                    if (row == 3 || column == 3) continue;
                    int a = offset + row * 4 + column;
                    faces.Add(a); faces.Add(a + 1); faces.Add(a + 5);
                    faces.Add(a); faces.Add(a + 5); faces.Add(a + 4);
                }
            }

            var mesh = new Mesh { name = title, vertices = vertices.ToArray(), normals = normals.ToArray(),
                uv = uv.ToArray(), triangles = faces.ToArray() };
            mesh.RecalculateTangents();
            runtimeAssets.Add(mesh);
            return mesh;
        }

        private void DressWaitingBench()
        {
            Transform bench = Node("Two-seat bench along the waiting-room wall", room.transform, new Vector3(4.102f, 0f, 2.64f)).transform;
            bench.localRotation = Quaternion.Euler(0, 90f, 0);
            Material upholstery = MakeMaterial(new Color32(43, 62, 49, 255), .32f, SurfaceTexture("WaitingVinyl"));
            ApplySurfaceNormal(upholstery, "WaitingVinylNormal", .49f, Vector2.one);
            Material piping = MakeMaterial(new Color32(51, 65, 49, 255), .32f);
            BeveledBlock("Oak seat cradle", bench, new Vector3(0, .418f, 0), new Vector3(1.63f, .103f, .503f), .015f, darkWood);
            BeveledBlock("Shaped upholstered back", bench, new Vector3(0, .737f, .221f), new Vector3(1.47f, .334f, .088f),
                .035f, upholstery).transform.localRotation = Quaternion.Euler(6.7f, 0f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .362f;
                BeveledBlock("Stitched waiting-room seat", bench, new Vector3(x, .492f, -.018f),
                    new Vector3(.708f, .107f, .438f), .029f, upholstery);
                HardwareTube("Seat piping along the rounded front", bench, new[] {
                    new Vector3(x-.323f,.480f,-.210f),new Vector3(x-.291f,.472f,-.230f),
                    new Vector3(x+.291f,.472f,-.230f),new Vector3(x+.323f,.480f,-.210f) },
                    new[] { .0035f,.0035f,.0035f,.0035f }, 7, piping);
                for (int end = -1; end <= 1; end += 2)
                {
                    Transform leg = BeveledBlock("Taper-shaped dark oak leg", bench,
                        new Vector3(side * .721f, .217f, end * .190f), new Vector3(.072f, .434f, .079f), .011f, wood).transform;
                    leg.localRotation = Quaternion.Euler(end * 1.8f, 0, side * 2.3f);
                }
                BeveledBlock("Curved-back side stile", bench, new Vector3(side * .77f, .622f, .208f),
                    new Vector3(.072f, .56f, .090f), .017f, wood).transform.localRotation = Quaternion.Euler(5.5f, 0, 0);
                HardwareTube("Sculpted oak arm rail", bench, new[] {
                    new Vector3(side*.77f,.436f,-.207f),new Vector3(side*.77f,.564f,-.219f),
                    new Vector3(side*.77f,.665f,-.181f),new Vector3(side*.77f,.695f,-.097f),
                    new Vector3(side*.77f,.698f,.077f),new Vector3(side*.77f,.705f,.204f) },
                    new[] { .024f,.027f,.035f,.036f,.033f,.027f }, 15, wood);
            }
            bench.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.59f, .89f, .48f);
            bench.gameObject.GetComponent<BoxCollider>().center = Vector3.up * .445f;
        }

        private void FitDrawerFace(Transform cabinet, Vector3 at, Vector2 measurements)
        {
            BeveledBlock("Raised oak drawer frame", cabinet, at,
                new Vector3(measurements.x, measurements.y, .057f), .013f, darkWood);
            BeveledBlock("Inset oak face", cabinet, at + Vector3.back * .031f,
                new Vector3(measurements.x - .079f, measurements.y - .066f, .024f), .008f, wood);
            FitDrawerPull(cabinet, at + Vector3.back * .063f);
        }

        private void MedicineCaseTrim(Transform cabinet)
        {
            foreach (float y in new[] {.112f,.472f,.848f})
                BeveledBlock("Continuous oak drawer rail",cabinet,new Vector3(0,y,-.324f),new Vector3(2.02f,.052f,.066f),.008f,wood);
            BeveledBlock("Centre stile between upper drawers",cabinet,new Vector3(0,.665f,-.324f),new Vector3(.043f,.30f,.065f),.007f,wood);
            BeveledBlock("Dark oak toe kick", cabinet, new Vector3(0, .093f, -.119f),
                new Vector3(2.16f, .17f, .582f), .021f, darkWood);
            FitDrawerFace(cabinet, new Vector3(0f, .292f, -.298f), new Vector2(1.940f,.286f));
            for (int side = -1; side <= 1; side += 2)
            {
                FitDrawerFace(cabinet, new Vector3(side * .49f, .665f, -.298f), new Vector2(.939f,.265f));
                BeveledBlock("Carved upright stile", cabinet, new Vector3(side * 1.037f, 1.31f,-.369f),
                    new Vector3(.115f,2.38f,.072f), .015f, darkWood);
                BeveledBlock("Reeded bead on the upright", cabinet, new Vector3(side * 1.040f,1.53f,-.414f),
                    new Vector3(.024f,1.614f,.026f), .008f, wood);
            }
            for (int row = 0; row < 2; row++)
            {
                float y = .93f + row * .68f;
                BeveledBlock("Bullnose dispensing shelf edge", cabinet, new Vector3(0f,y-.021f,-.356f),
                    new Vector3(1.997f,.076f,.048f), .013f, wood);
            }
            BeveledBlock("Wide molded crown", cabinet,new Vector3(0,2.406f,-.104f),
                new Vector3(2.281f,.155f,.644f), .020f, darkWood);
            BeveledBlock("Crown beading", cabinet,new Vector3(0,2.427f,-.446f),
                new Vector3(2.22f,.054f,.055f), .016f, wood);
            BeveledBlock("Curved brass cabinet light", cabinet,new Vector3(0,2.278f,-.356f),
                new Vector3(1.74f,.052f,.096f), .017f, brass);
            BeveledBlock("Warm opal lens below brass lamp", cabinet,new Vector3(0,2.244f,-.369f),
                new Vector3(1.67f,.020f,.058f), .009f, MainsGlow);
        }

        private void FitDrawerPull(Transform parent, Vector3 at)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Shape("Drawer pull stud", PrimitiveType.Sphere, parent, at + Vector3.right * (side * .050f),
                    new Vector3(.025f, .025f, .017f), brass);
                SlottedFastener(parent, at + new Vector3(.050f * side, 0, -.009f), -1f);
            }
            HardwareTube("Rounded unlacquered drawer pull", parent, new[] {
                at + new Vector3(-.05f,0f,-.008f), at + new Vector3(-.038f,-.009f,-.024f),
                at + new Vector3(0f,-.018f,-.033f), at + new Vector3(.038f,-.009f,-.024f),
                at + new Vector3(.05f,0f,-.008f) }, new[] { .007f,.0095f,.011f,.0095f,.007f }, 12, brass);
        }
    }
}
