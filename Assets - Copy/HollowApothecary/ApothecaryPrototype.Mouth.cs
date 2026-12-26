using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int MouthSides = 40;
        private Mesh lipMesh, mouthMesh;
        private Vector3[] lipVertices, innerMouth;
        private Transform upperTeeth, lowerTeeth, tongue, extraTeeth;
        private float lastSwallow = -1f;
        private const int CavityRings = 10;
        private Material throatSurface;
        private GameObject throatSpots, forkedTongue;
        private readonly System.Collections.Generic.List<(Transform Part, float Across, float Height, bool Lower, bool Extra)> teethInRows =
            new System.Collections.Generic.List<(Transform Part, float Across, float Height, bool Lower, bool Extra)>();
        private float tongueExamStart = -1f;
        private bool forkedThroat;
        private float lastMouthOpening = -1f, lastMouthCorner;

        private void BuildMouth()
        {
            Transform model = Node("Beweegbare mond", head, Vector3.zero).transform;
            Material cavityMaterial = MakeMaterial(new Color32(51, 23, 25, 255), .38f);
            Material wetTissue = MakeMaterial(new Color32(107, 58, 57, 255), .33f);
            Material enamel = MakeMaterial(new Color32(175, 160, 139, 255), .22f);
            throatSurface = MakeMaterial(new Color32(140, 76, 71, 255), .48f);
            lipVertices = new Vector3[MouthSides * 3];
            innerMouth = new Vector3[MouthSides * CavityRings];
            lipMesh = MakeMouthMesh("Lippenrand", model, lips, lipVertices, 3);
            Material gum = MakeMaterial(new Color32(101, 48, 47, 255), .29f);
            Material darkThroat = MakeMaterial(new Color32(28, 12, 17, 255), .13f);
            mouthMesh = MakeMouthMesh("Continuous jaw, dental ridges, soft palate and pharynx", model, gum, innerMouth, CavityRings);
            SetCavityBands(model, gum, wetTissue, throatSurface, cavityMaterial, darkThroat);

            upperTeeth = Node("Bovenste tandboog", model, Vector3.zero).transform;
            lowerTeeth = Node("Onderste tandboog", model, Vector3.zero).transform;
            extraTeeth = Node("Smalle tanden", model, Vector3.zero).transform;
            for (int i = 0; i < 10; i++)
            {
                float across = (i - 4.5f) * .155f;
                float size = 1f - .29f * Mathf.Abs(across);
                BuildTooth(upperTeeth, enamel, across, .0065f * size, .0063f * size * (1f + .06f * Mathf.Sin(i * 2.4f)), false, false);
                BuildTooth(lowerTeeth, enamel, across + .017f, .0061f * size, .0057f * size, true, false);
                if (i == 2 || i == 6)
                    BuildTooth(extraTeeth, enamel, across, .0034f, .0084f, false, true);
            }

            tongue = BuildTongueSurface(model, wetTissue, false);
            forkedTongue = BuildTongueSurface(model, wetTissue, true).gameObject;
            throatSpots = Node("Surface patches on the palatal pillars", model, Vector3.zero);
            BuildPillarPatches(MakeMaterial(new Color32(238, 233, 209, 255), .29f));
            throatSpots.SetActive(false);
            forkedTongue.SetActive(false);
            AnimateMouth(0, 0, false);
        }

        private void BuildTooth(Transform row, Material enamel, float across, float width, float height, bool lower, bool extra)
        {
            Transform tooth = Node("Tooth root", row, Vector3.zero).transform;
            tooth.localScale = new Vector3(width, height, extra ? .0039f : .0058f);
            float variation = Mathf.Sin(across * 11.7f);
            tooth.localRotation = Quaternion.Euler(0f, -across * 32f, variation * 5.5f);
            LoftShade("Rounded tooth crown", tooth, enamel,
                new[] { -.5f, -.43f, -.26f, .24f, .42f, .5f },
                new[] { .04f, .38f, .49f, .5f, .42f, .05f },
                new[] { .04f, .34f, .43f, .5f, .41f, .05f }, 0f, .021f);
            teethInRows.Add((tooth, across, height, lower, extra));
        }

        private Mesh MakeMouthMesh(string title, Transform parent, Material material, Vector3[] vertices, int rings)
        {
            var uv = new Vector2[vertices.Length];
            var indices = new int[(rings - 1) * MouthSides * 6];
            int next = 0;
            for (int ring = 0; ring < rings; ring++)
            for (int i = 0; i < MouthSides; i++)
            {
                int a = ring * MouthSides + i;
                uv[a] = new Vector2(i / (float)MouthSides, ring / (float)(rings - 1));
                if (ring == rings - 1) continue;
                int b = ring * MouthSides + (i + 1) % MouthSides;
                indices[next++] = a;
                indices[next++] = a + MouthSides;
                indices[next++] = b;
                indices[next++] = b;
                indices[next++] = a + MouthSides;
                indices[next++] = b + MouthSides;
            }

            var mesh = new Mesh { name = title, vertices = vertices, uv = uv, triangles = indices };
            mesh.MarkDynamic();
            runtimeAssets.Add(mesh);
            var obj = Node(title, parent, Vector3.zero);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            return mesh;
        }

        private void PrepareThroat(Visit visit)
        {
            throatSurface.color = visit.IsThroatCase || visit.SoreThroat ? new Color32(150, 58, 60, 255) : new Color32(134, 76, 70, 255);
            pillarInflamed = visit.SoreThroat;
            throatSpots.SetActive(false);
            forkedThroat = visit.Name == "Noor Brak" && visit.Kind == VisitorKind.Double &&
                visit.Response != Signal.Typical;
            tongueExamStart = -1f;
            forkedTongue.SetActive(false);
        }

        private float LipDepth(float x, float lowerArc, float amount)
        {
            return FrontOfSkull(x * .027f * CurrentLook.LipWidth, -.075f).z - .0062f +
                Mathf.Max(0f, -lowerArc) * .010f * amount;
        }

        private void FitTeeth(float width, float middle, float height, float amount)
        {
            foreach (var tooth in teethInRows)
            {
                // Inset the crown against the inside of the lip at its particular point on the arch.
                float across = Mathf.Abs(tooth.Across) + .085f;
                float inset = Mathf.Sqrt(Mathf.Max(0f, 1f - across * across));
                float row = tooth.Lower ? -1f : 1f;
                float clearance = tooth.Height * .70f + .0007f;
                float y = middle + row * (height * inset - clearance);
                float z = LipDepth(tooth.Across, row, amount) + (tooth.Extra ? .021f : .0115f + across * across * .006f);
                tooth.Part.localPosition = new Vector3(tooth.Across * width, y, z);
            }
        }

        private void UpdateForkedTongue(float now)
        {
            Vector3 toMouth = head.position + Vector3.down * .077f - roomCamera.transform.position;
            bool illuminated = lampOn && toMouth.sqrMagnitude <= examinationLamp.range * examinationLamp.range &&
                Vector3.Dot(roomCamera.transform.forward, toMouth.normalized) >= .943f;
            if (!forkedThroat || !mouthRequested || opening < .64f || !illuminated)
            {
                tongueExamStart = -1f;
                forkedTongue.SetActive(false);
                return;
            }

            if (tongueExamStart < 0) tongueExamStart = now;
            float phase = Mathf.Repeat(now - tongueExamStart, 2.8f);
            forkedTongue.SetActive(phase >= .47f && phase <= 1.04f);
            float outwards = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.47f, 1.04f, phase));
            forkedTongue.transform.localPosition = new Vector3(.001f, -.098f + outwards * .003f, -.103f - outwards * .019f);
        }

        private void AnimateMouth(float amount, float swallow, bool extra, float corner = 0f)
        {
            if (Mathf.Abs(amount - lastMouthOpening) > .005f || amount == 0 && lastMouthOpening != 0 || corner != lastMouthCorner || Mathf.Abs(swallow - lastSwallow) > .003f)
            {
                lastMouthOpening = amount;
                lastMouthCorner = corner;
                lastSwallow = swallow;
                BeginJawDeformation(amount);
                float middle = -.073f - amount * .018f;
                float height = .0004f + amount * .019f;
                float width = CurrentLook.LipWidth * (.030f + .0032f * amount);
                for (int i = 0; i < MouthSides; i++)
                {
                    float angle = mouthAngles[i];
                    float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                    float z = LipDepth(x, y, amount);
                    float cupid = .0013f * Mathf.Sin(Mathf.Abs(x) * Mathf.PI * 2.4f);
                    var lip = new Vector3(x * width, middle + y * height + cupid + Mathf.Max(0f, x) * corner, z);
                    float fullness = y > 0f ? .0028f + .0017f * Mathf.Abs(x) : .0046f;
                    float vermilion = .0011f + fullness * (1f - x * x);
                    var outerLip = new Vector3(lip.x * 1.035f, lip.y + y * vermilion, z + .0014f);
                    facePoints[facePoints.Length - MouthSides + i] = outerLip;
                    lipVertices[i] = outerLip;
                    lipVertices[MouthSides + i] = Vector3.Lerp(outerLip, lip, .52f) + Vector3.back * .00055f;
                    lipVertices[MouthSides * 2 + i] = lip;
                    innerMouth[i] = lip;
                    for (int ring = 1; ring < CavityRings; ring++)
                        innerMouth[ring * MouthSides + i] = OralSurface(angle, ring, amount, swallow, width, height, middle);
                }
                FitPillarPatches(amount, swallow, width, height, middle);
                tongue.localPosition = new Vector3(0f, middle - height * .78f, LipDepth(0, -1f, amount) + .0085f);
                tongue.localScale = new Vector3(CurrentLook.LipWidth, amount, 1f);
                tongue.localRotation = Quaternion.Euler(4f * amount - swallow * 9f,0f,0f);
                Deform(faceMesh, facePoints);
                faceMesh.RecalculateTangents();
                Deform(lipMesh, lipVertices);
                Deform(mouthMesh, innerMouth);
                FitTeeth(width, middle, height, amount);
            }

            bool visible = amount > .43f;
            upperTeeth.gameObject.SetActive(visible);
            lowerTeeth.gameObject.SetActive(visible);
            tongue.gameObject.SetActive(amount > .12f);
            throatSpots.SetActive(amount > .47f && pillarInflamed);
            extraTeeth.gameObject.SetActive(extra && amount > .60f);
        }

        private static void Deform(Mesh mesh, Vector3[] vertices)
        {
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
