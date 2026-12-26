using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private readonly Transform[,] handJoints = new Transform[4, 3];
        private Material palmCrease, nailMaterial;
        private GameObject examinationHand;
        private float handSupination;

        private void BuildHand(Transform attach, int side)
        {
            if (palmCrease == null)
            {
                palmCrease = MakeMaterial(new Color32(117, 75, 63, 255), .25f);
                nailMaterial = MakeMaterial(new Color32(196, 155, 132, 255), .52f);
            }
            Transform hand = Node("Palm and articulated fingers", attach, Vector3.zero).transform;
            if (side > 0) examinationHand = hand.gameObject;

            // Register both palms and every finger joint before BuildCustomerRenderers.
            int handIndex = side < 0 ? 0 : 1;
            palmRoots[handIndex] = hand;
            for (int finger = 0; finger < 4; finger++)
            {
                Transform parent = hand;
                Vector3 pivot = new Vector3(side * (-.0255f + finger * .017f),
                    -.093f + Mathf.Abs(finger - 1) * .0022f, -.002f);
                for (int segment = 0; segment < 3; segment++)
                {
                    Transform joint = Node("Finger joint", parent, pivot).transform;
                    fingerBones[handIndex, finger, segment] = joint;
                    if (side > 0) handJoints[finger, segment] = joint;
                    parent = joint;
                    pivot = Vector3.down * FingerLengths[finger] * PhalanxLengths[segment];
                }
            }
        }

        private static readonly float[] FingerLengths = { .057f, .065f, .061f, .048f };
        private static readonly float[] PhalanxLengths = { .43f, .33f, .24f };

        private GameObject BuildBareWrist()
        {
            const int segments = 24;
            float[] length = { .132f, .153f, .176f, .211f, .235f, .254f };
            float[] width = { .041f, .038f, .034f, .028f, .025f, .024f };
            float[] depth = { .032f, .031f, .029f, .025f, .022f, .021f };
            var points = new Vector3[length.Length * segments];
            var uv = new Vector2[points.Length];
            var triangles = new System.Collections.Generic.List<int>();
            for (int ring = 0; ring < length.Length; ring++)
            for (int side = 0; side < segments; side++)
            {
                float angle = side * (Mathf.PI * 2 / segments);
                int i = ring * segments + side;
                points[i] = new Vector3(Mathf.Sin(angle) * width[ring], -length[ring], Mathf.Cos(angle) * depth[ring]);
                uv[i] = new Vector2(side / (float)segments, ring / (float)(length.Length - 1));
                if (ring == length.Length - 1) continue;
                int next = ring * segments + (side + 1) % segments;
                AddFaceStrip(triangles, i, next, i + segments, next + segments);
            }
            var mesh = new Mesh { name = "Forearm taper below rolled sleeve", vertices = points, uv = uv,
                triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            runtimeAssets.Add(mesh);
            GameObject bare = Node("Exposed forearm", forearm, new Vector3(0, 0, 0));
            bare.AddComponent<MeshFilter>().sharedMesh = mesh;
            bare.AddComponent<MeshRenderer>().sharedMaterial = skin;
            return bare;
        }

        private void PoseFingers(float now, bool handExam)
        {
            float elapsed = now - actionAt - PatientDelay;
            for (int i=0;i<4;i++)
            {
                float t=elapsed-i*.035f;
                float close=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t/.42f));
                float open=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-1.10f)/.46f));
                float bend=handExam ? close*(1f-open) : 0f;
                float direction=visibleVisitor.Response == Signal.Reversed && i<2 ? -.47f :
                    visibleVisitor.Response == Signal.Asymmetric && i==3 ? -.27f : 1f;
                float flex=bend*direction;
                handJoints[i,0].localRotation=Quaternion.Euler(-5f-i-67f*flex,0,(i-1.5f)*2.2f*(1f-bend));
                handJoints[i,1].localRotation=Quaternion.Euler(-7f-78f*flex,0,0);
                handJoints[i,2].localRotation=Quaternion.Euler(-5f-45f*flex,0,0);
            }
            // The Blender hand mesh has no independent thumb bones.
            // Its thumb follows the palm; do not create duplicate procedural geometry.
        }
    }
}
