using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private sealed class CustomerMesh
        {
            public Mesh Mesh;
            public int[] MaterialSlots;
            public WardrobePose Wardrobe;
        }

        // Rest geometry stays independent of the displayed pose during customer and ID swaps.
        private sealed class WardrobePose
        {
            public Vector3[] Points, Normals, CuffOffsets, RestJoints;
            public BoneWeight[] Weights;
            public Vector3[] DisplayPoints, DisplayNormals;
        }

        private sealed class BlenderCustomer
        {
            public readonly Vector3[] Face = new Vector3[SkullSides * FaceHeight.Length];
            public readonly CustomerMesh[] Parts = new CustomerMesh[4];
        }

        private readonly BlenderCustomer[] blenderCustomers = new BlenderCustomer[11];
        private readonly Transform[] palmRoots = new Transform[2];
        private readonly Transform[,,] fingerBones = new Transform[2, 4, 3];
        private readonly SkinnedMeshRenderer[] customerPalms = new SkinnedMeshRenderer[2];
        private readonly Transform[] customerBones = new Transform[36];
        private MeshFilter customerClothes;
        private MeshRenderer wardrobeRenderer;
        private CustomerMesh activeWardrobe;
        private readonly Matrix4x4[] wardrobePoseMatrices = new Matrix4x4[36];
        private Material shoeUpper, shoeSole;

        private static readonly float[] ModelFrames =
            { .97f, .94f, 1.08f, 1.03f, 1.01f, .99f, .98f, 1.02f, 1.09f, .92f, .99f };

        private void BuildCustomerRenderers()
        {
            Transform[] major = { body, leftArm, leftForearm, rightArm, forearm, leftFoot, knees[0],
                rightFoot, knees[1], head, palmRoots[0], palmRoots[1] };
            major.CopyTo(customerBones, 0);
            for (int side = 0; side < 2; side++)
                for (int finger = 0; finger < 4; finger++)
                    for (int joint = 0; joint < 3; joint++)
                        customerBones[12 + side * 12 + finger * 3 + joint] = fingerBones[side, finger, joint];

            shoeUpper = MakeMaterial(new Color32(69, 53, 44, 255), .16f);
            shoeSole = MakeMaterial(new Color32(43, 40, 37, 255), .06f);
            GameObject clothes = Node("Customer clothing and shoes", body, Vector3.zero);
            customerClothes = clothes.AddComponent<MeshFilter>();
            wardrobeRenderer = clothes.AddComponent<MeshRenderer>();
            for (int side = 0; side < 2; side++)
                customerPalms[side] = CreateSkin("Articulated hand", palmRoots[side]);
        }

        private SkinnedMeshRenderer CreateSkin(string label, Transform parent)
        {
            var renderer = Node(label, parent, Vector3.zero).AddComponent<SkinnedMeshRenderer>();
            renderer.bones = customerBones;
            renderer.rootBone = body;
            renderer.quality = SkinQuality.Bone4;
            renderer.updateWhenOffscreen = true;
            return renderer;
        }

        private Material[] CustomerMaterials(CustomerMesh part)
        {
            Material[] palette = { coat, customerBinding, customerInsert, customerFastener, customerTrousers,
                shoeUpper, shoeSole, customerSkirtMat, skin, nailMaterial, hair, lockMaterial };
            var materials = new Material[part.MaterialSlots.Length];
            for (int i = 0; i < materials.Length; i++)
                materials[i] = palette[part.MaterialSlots[i]];
            return materials;
        }

        private void SelectBlenderModel(int identity)
        {
            float shoulder = .184f * ModelFrames[identity];
            leftArm.localPosition = new Vector3(-shoulder, 1.449f, .010f);
            rightArm.localPosition = new Vector3(shoulder, 1.449f, .010f);
            BlenderCustomer customer = blenderCustomers[identity];
            if (customer == null)
            {
                customer = LoadBlenderCustomer(identity, shoulder);
                blenderCustomers[identity] = customer;
            }

            activeWardrobe = customer.Parts[0];
            customerClothes.sharedMesh = activeWardrobe.Mesh;
            wardrobeRenderer.sharedMaterials = CustomerMaterials(activeWardrobe);
            PoseCustomerWardrobe();
            for (int side = 0; side < 2; side++)
                SetCustomerMesh(customerPalms[side], customer.Parts[side + 2]);
        }

        private void PoseCustomerWardrobe()
        {
            SkinClothes74(activeWardrobe.Wardrobe,customerBones,activeWardrobe.Mesh,Mathf.Clamp01(rolledSleeve));
        }

        // A fallen customer uses a private output buffer and mesh. Only rest data is shared.
        private void SkinClothes74(WardrobePose pose,Transform[] bones,Mesh mesh,float cuff)
        {
            Matrix4x4 toBody = bones[0].worldToLocalMatrix;
            // Wardrobe vertices are bound only to the torso, arms and legs.
            for (int i = 0; i < bones.Length; i++)
            {
                Matrix4x4 local = toBody * bones[i].localToWorldMatrix;
                wardrobePoseMatrices[i] = local * Matrix4x4.Translate(-pose.RestJoints[i]);
            }
            for (int i = 0; i < pose.Points.Length; i++)
            {
                Vector3 p = pose.Points[i] + cuff * pose.CuffOffsets[i];
                Vector3 n = pose.Normals[i];
                BoneWeight w = pose.Weights[i];
                Vector3 position = Vector3.zero, normal = Vector3.zero;
                AddWardrobeInfluence(w.boneIndex0, w.weight0, p, n, ref position, ref normal);
                if (w.weight1 > 0) AddWardrobeInfluence(w.boneIndex1, w.weight1, p, n, ref position, ref normal);
                if (w.weight2 > 0) AddWardrobeInfluence(w.boneIndex2, w.weight2, p, n, ref position, ref normal);
                if (w.weight3 > 0) AddWardrobeInfluence(w.boneIndex3, w.weight3, p, n, ref position, ref normal);
                pose.DisplayPoints[i] = position;
                pose.DisplayNormals[i] = normal.normalized;
            }
            mesh.vertices = pose.DisplayPoints;
            mesh.normals = pose.DisplayNormals;
            mesh.RecalculateBounds();
        }

        private void AddWardrobeInfluence(int joint, float weight, Vector3 p, Vector3 n,
            ref Vector3 position, ref Vector3 normal)
        {
            Matrix4x4 transform = wardrobePoseMatrices[joint];
            position += weight * transform.MultiplyPoint3x4(p);
            normal += weight * transform.MultiplyVector(n);
        }

        private void SetCustomerMesh(SkinnedMeshRenderer renderer, CustomerMesh part)
        {
            renderer.sharedMesh = part.Mesh;
            renderer.sharedMaterials = CustomerMaterials(part);
            // The moving hands share the body root for culling.
            renderer.localBounds = new Bounds(new Vector3(0, .96f, -.15f), new Vector3(1.75f, 2.45f, 1.9f));
        }

        private Vector3[] CustomerRestJoints(float shoulder)
        {
            var joints = new Vector3[customerBones.Length];
            joints[9] = new Vector3(0, 1.690f, -.006f);
            for (int side = 0; side < 2; side++)
            {
                int sign = side == 0 ? -1 : 1;
                int arm = 1 + side * 2, leg = 5 + side * 2;
                joints[arm] = new Vector3(sign * shoulder, 1.449f, .010f);
                joints[arm + 1] = joints[arm] + new Vector3(sign * .020f, -.275f, -.008f);
                joints[10 + side] = joints[arm + 1] + new Vector3(sign * .012f, -.235f, -.008f);
                joints[leg] = new Vector3(sign * .106f, .835f, .023f);
                joints[leg + 1] = joints[leg] + new Vector3(0, -.391f, -.012f);
                for (int finger = 0; finger < 4; finger++)
                {
                    Vector3 joint = joints[10 + side] + fingerBones[side, finger, 0].localPosition;
                    for (int segment = 0; segment < 3; segment++)
                    {
                        joints[12 + side * 12 + finger * 3 + segment] = joint;
                        joint.y -= FingerLengths[finger] * PhalanxLengths[segment];
                    }
                }
            }
            return joints;
        }

        private BlenderCustomer LoadBlenderCustomer(int identity, float shoulder)
        {
            string path = "Customers30/Customer" + identity.ToString("D2");
            TextAsset asset = Resources.Load<TextAsset>(path);
            if (asset == null) throw new FileNotFoundException("Missing Blender customer resource " + path);
            var customer = new BlenderCustomer();
            Vector3[] joints = CustomerRestJoints(shoulder);
            using (var stream = new MemoryStream(asset.bytes, false))
            using (var reader = new BinaryReader(stream))
            {
                // ASCII HA30, followed by little-endian fields written by build_customers.py.
                if (reader.ReadUInt32() != 0x30334148 || reader.ReadInt32() != identity)
                    throw new InvalidDataException("Incorrect customer mesh in " + path);
                for (int i = 0; i < customer.Face.Length; i++) customer.Face[i] = ReadCustomerPoint(reader);
                for (int part = 0; part < customer.Parts.Length; part++)
                    customer.Parts[part] = ReadCustomerMesh(reader, identity, part, joints);
                if (stream.Position != stream.Length) throw new InvalidDataException("Unexpected data in " + path);
            }
            return customer;
        }

        private static Vector3 ReadCustomerPoint(BinaryReader reader) =>
            new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        private CustomerMesh ReadCustomerMesh(BinaryReader reader, int identity, int part, Vector3[] joints)
        {
            int count = reader.ReadInt32(), triangles = reader.ReadInt32();
            var points = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var cuffOffsets = new Vector3[count];
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = ReadCustomerPoint(reader);
                normals[i] = ReadCustomerPoint(reader);
                uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                cuffOffsets[i].y = reader.ReadSingle();
                weights[i] = new BoneWeight {
                    boneIndex0 = reader.ReadByte(), boneIndex1 = reader.ReadByte(),
                    boneIndex2 = reader.ReadByte(), boneIndex3 = reader.ReadByte(),
                    weight0 = reader.ReadSingle(), weight1 = reader.ReadSingle(),
                    weight2 = reader.ReadSingle(), weight3 = reader.ReadSingle()
                };
            }

            var surfaces = new SortedDictionary<int, List<int>>();
            for (int i = 0; i < triangles; i++)
            {
                int slot = reader.ReadByte();
                if (!surfaces.TryGetValue(slot, out var indices))
                {
                    indices = new List<int>();
                    surfaces.Add(slot, indices);
                }
                indices.Add(reader.ReadUInt16());
                indices.Add(reader.ReadUInt16());
                indices.Add(reader.ReadUInt16());
            }

            var mesh = new Mesh { name = GroomNames[identity] + " " + new[] { "wardrobe", "hair", "left hand", "right hand" }[part],
                vertices = points, normals = normals, uv = uv, subMeshCount = surfaces.Count };
            runtimeAssets.Add(mesh);
            var partSlots = new List<int>(surfaces.Count);
            foreach (var surface in surfaces)
            {
                mesh.SetTriangles(surface.Value, partSlots.Count, false);
                partSlots.Add(surface.Key);
            }
            if (part >= 2)
            {
                Vector3 origin = part == 0 ? Vector3.zero : joints[10 + part - 2];
                var bind = new Matrix4x4[joints.Length];
                for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(origin - joints[i]);
                mesh.bindposes = bind;
                mesh.boneWeights = weights;
            }
            WardrobePose wardrobe = null;
            if (part == 0)
            {
                mesh.MarkDynamic();
                wardrobe = new WardrobePose {
                    Points = points, Normals = normals, CuffOffsets = cuffOffsets, RestJoints = joints,
                    Weights = weights, DisplayPoints = new Vector3[count], DisplayNormals = new Vector3[count]
                };
            }
            mesh.RecalculateBounds();
            return new CustomerMesh { Mesh = mesh, MaterialSlots = partSlots.ToArray(), Wardrobe = wardrobe };
        }
    }
}
