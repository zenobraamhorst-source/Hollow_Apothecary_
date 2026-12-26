using UnityEngine;
using System.Collections.Generic;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int CreatureSides = 20, CreatureStride = CreatureSides + 1;
        private const int CreatureRings = 49, HookRings = 18, HookCount = 3, LimbCount = 5;
        private const int CoreRings = 27, CoreFirstRing = LimbCount * CreatureRings + HookCount * HookRings;
        private const int CupCount = 72, CupSteps = 10, CupRings = 4;
        private readonly Vector3[] creatureSpine = new Vector3[CreatureRings];
        private readonly float[] creatureRadii = new float[CreatureRings];
        private readonly Vector3[] limbPath = new Vector3[CreatureRings];
        private readonly float[] limbRadius = new float[CreatureRings];
        private Mesh creatureMesh, cupMesh;
        private Vector3[] creatureVertices, cupVertices;
        private int[] creatureShotTriangles, cupShotTriangles;
        private Matrix4x4 creatureToLocal;

        private Material TendonSkin()
        {
            var surface = MakeMaterial(new Color32(115, 116, 154, 255), .80f, SurfaceTexture("NightTendon"));
            ApplySurfaceNormal(surface, "NightTendonNormal", .91f, Vector2.one);
            return surface;
        }

        private void BuildCreatureSkin()
        {
            creatureRoot = Node("Door and vent organism", room.transform, Vector3.zero);
            creatureVertices = new Vector3[(CoreFirstRing + CoreRings) * CreatureStride];
            var uv = new Vector2[creatureVertices.Length];
            var indices = new List<int>();
            for (int i = 0; i < LimbCount; i++)
                AddCreatureSkinStrip(i * CreatureRings, CreatureRings, uv, indices);
            for (int i = 0; i < HookCount; i++)
                AddCreatureSkinStrip(LimbCount * CreatureRings + i * HookRings, HookRings, uv, indices);
            AddCreatureSkinStrip(CoreFirstRing, CoreRings, uv, indices);
            creatureShotTriangles = indices.ToArray();
            creatureMesh = new Mesh { name = "Five anatomically folded appendages", vertices = creatureVertices,
                uv = uv, triangles = creatureShotTriangles };
            creatureMesh.MarkDynamic();
            runtimeAssets.Add(creatureMesh);
            creatureRoot.AddComponent<MeshFilter>().sharedMesh = creatureMesh;
            creatureRoot.AddComponent<MeshRenderer>().sharedMaterial = TendonSkin();
            BuildCreatureCups();
            creatureRoot.SetActive(false);
        }

        private static void AddCreatureSkinStrip(int firstRing, int ringCount, Vector2[] uv, List<int> indices)
        {
            for (int ring = 0; ring < ringCount; ring++)
            for (int side = 0; side <= CreatureSides; side++)
            {
                int a = (firstRing + ring) * CreatureStride + side;
                uv[a] = new Vector2(side / (float)CreatureSides, ring * .072f);
                if (side < CreatureSides && ring + 1 < ringCount)
                    AddFaceStrip(indices, a + 1, a, a + 1 + CreatureStride, a + CreatureStride);
            }
        }

        private void BuildCreatureCups()
        {
            cupVertices = new Vector3[CupCount * CupSteps * CupRings];
            var cupTones = new Color32[cupVertices.Length];
            var indices = new List<int>();
            for (int cup = 0; cup < CupCount; cup++)
            for (int ring = 0; ring < CupRings; ring++)
            for (int step = 0; step < CupSteps; step++)
            {
                int a = (cup * CupRings + ring) * CupSteps + step;
                int b = (cup * CupRings + ring) * CupSteps + (step + 1) % CupSteps;
                cupTones[a] = ring == 0 ? new Color32(53, 46, 60, 255) : ring == 1 ?
                    new Color32(99, 84, 106, 255) : ring == 2 ? new Color32(87, 67, 93, 255) :
                    new Color32(28, 19, 34, 255);
                if (ring + 1 < CupRings) AddFaceStrip(indices, a, b, a + CupSteps, b + CupSteps);
            }
            cupShotTriangles = indices.ToArray();
            cupMesh = new Mesh { name = "Recessed gripping cups", vertices = cupVertices, colors32 = cupTones,
                triangles = cupShotTriangles };
            cupMesh.MarkDynamic();
            runtimeAssets.Add(cupMesh);
            GameObject cups = Node("Sculpted cup rims and inner walls", creatureRoot.transform, Vector3.zero);
            var material = new Material(Resources.Load<Shader>("TentacleCups"));
            runtimeAssets.Add(material);
            cups.AddComponent<MeshFilter>().sharedMesh = cupMesh;
            cups.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void PoseCreature(Vector3 start, Vector3 end, float age)
        {
            creatureToLocal = creatureRoot.transform.worldToLocalMatrix;
            Vector3 line = end - start;
            float length = line.magnitude;
            Vector3 forward = Vector3.right; // The duct opens into the room along +X.
            Vector3 lateral = Vector3.Cross(Vector3.up, forward).normalized;
            if (lateral.sqrMagnitude < .01f) lateral = Vector3.right;
            Vector3 up = Vector3.Cross(forward, lateral);
            float extension = Mathf.Clamp01(length / .75f);
            float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, 1.50f, age));
            int cup = 0;

            for (int limb = 0; limb < LimbCount; limb++)
            {
                bool major = limb == 0;
                float seed = limb * 1.83f;
                float delay = major ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(limb * .115f, .65f + limb * .24f, age));
                float emerge = extension * delay;
                float reach = major ? creatureLength : Mathf.Min(creatureLength * (.45f + .06f * limb), 1.35f) * delay;
                const float width = .72f;
                float flare = major ? 0f : Mathf.Sin(seed) * .76f * width;
                float lift = major ? .20f : Mathf.Cos(seed) * .62f * width;
                for (int i = 0; i < CreatureRings; i++)
                {
                    float t = i / (float)(CreatureRings - 1);
                    float sine = Mathf.Sin(t * Mathf.PI);
                    float curl = Mathf.Sin(t * (major ? 7.4f : 5.7f) - age * .87f + seed);
                    float tipCurl = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, 1f, t));
                    Vector3 drift = lateral * (sine * (.055f * curl + .22f * flare * t) + (!major ? tipCurl * flare * .32f : 0f));
                    drift += up * (sine * (.28f * lift + .038f * Mathf.Sin(t * 6f - age * .93f + seed)) -
                        (!major ? tipCurl * (.23f + .18f * Mathf.Sin(seed)) : 0f));
                    limbPath[i] = VentPoint(reach * t) + drift * emerge;
                    limbPath[i].y = Mathf.Max(.12f, limbPath[i].y);
                    float basal = major ? .224f : .151f;
                    float thick = Mathf.Lerp(basal * Mathf.Lerp(.66f, 1f, Mathf.InverseLerp(0, .28f, t)) * width,
                        major ? .033f : .002f, Mathf.Pow(t, 1.16f));
                    float fold = 1f + .077f * Mathf.Sin(t * 67f + seed) + .040f * Mathf.Sin(t * 180f + seed);
                    limbRadius[i] = thick * fold * emerge;
                }
                for (int i = 0; i < CreatureRings; i++)
                {
                    Vector3 tangent = (limbPath[Mathf.Min(CreatureRings - 1, i + 1)] - limbPath[Mathf.Max(0, i - 1)]).normalized;
                    Vector3 cross = Vector3.Cross(Vector3.up, tangent).normalized;
                    WriteCreatureRing(limb * CreatureRings + i, limbPath[i], tangent, cross, limbRadius[i], age);
                }
                if (major)
                {
                    System.Array.Copy(limbPath, creatureSpine, CreatureRings);
                    System.Array.Copy(limbRadius, creatureRadii, CreatureRings);
                }
                int cupPairs = major ? 12 : 6;
                for (int p = 0; p < cupPairs; p++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int i = 7 + p * (major ? 3 : 6) + (side < 0 ? 1 : 0);
                    Vector3 tangent = (limbPath[i + 1] - limbPath[i - 1]).normalized;
                    Vector3 w = Vector3.Cross(Vector3.up, tangent).normalized;
                    Vector3 bottom = -Vector3.Cross(tangent, w).normalized;
                    Vector3 facing = (bottom + w * (side * .64f)).normalized;
                    WriteCup(cup++, limbPath[i] + facing * (limbRadius[i] * .83f), facing, tangent, limbRadius[i] * .37f);
                }
            }

            float coreReach = Mathf.Min(.41f, length * .82f);
            const float coreSize = .14f;
            for (int i = 0; i < CoreRings; i++)
            {
                float t = i / (float)(CoreRings - 1);
                float body = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * t)), .75f);
                float breathing = 1f + .065f * Mathf.Sin(age * 5.2f - t * 9f);
                Vector3 center = start + forward * Mathf.Lerp(-.13f * extension, coreReach, t)
                    + up * (body * .074f * extension);
                WriteCreatureRing(CoreFirstRing + i, center, forward, lateral,
                    (.002f + body * coreSize * breathing) * extension, age, .88f);
            }

            Vector3 wrist = creatureSpine[CreatureRings - 3];
            if (length > .02f)
            {
                forward = (creatureSpine[CreatureRings - 1] - wrist).normalized;
                lateral = Vector3.Cross(Vector3.up, forward).normalized;
                up = Vector3.Cross(forward, lateral);
            }
            for (int hook = 0; hook < HookCount; hook++)
            {
                float fan = (hook - 1) * .095f;
                Vector3 root = wrist + lateral * (fan * .24f * extension);
                Vector3 bend = root + extension * (forward * .23f + lateral * fan + up * (.064f + .027f * hook));
                Vector3 tip = root + extension * (forward * (.24f - .11f * close) +
                    lateral * (fan * (1f - .50f * close)) - up * (.018f + .16f * close));
                for (int i = 0; i < HookRings; i++)
                {
                    float t = i / (float)(HookRings - 1);
                    Vector3 between = Vector3.Lerp(root, bend, t);
                    Vector3 second = Vector3.Lerp(bend, tip, t);
                    WriteCreatureRing(LimbCount * CreatureRings + hook * HookRings + i, Vector3.Lerp(between, second, t),
                        (second - between).normalized, lateral, Mathf.Lerp(.031f, .0005f, t) * extension, age);
                }
            }

            Deform(creatureMesh, creatureVertices);
            creatureMesh.RecalculateTangents();
            Deform(cupMesh, cupVertices);
        }

        private void WriteCreatureRing(int ring, Vector3 center, Vector3 tangent, Vector3 basis, float radius, float age, float verticalScale = .88f)
        {
            Vector3 side = Vector3.ProjectOnPlane(basis, tangent).normalized;
            if (side.sqrMagnitude < .01f) side = basis;
            Vector3 vertical = Vector3.Cross(tangent, side);
            for (int i = 0; i <= CreatureSides; i++)
            {
                float angle = 2f * Mathf.PI * i / CreatureSides;
                float surface = 1f + .135f * Mathf.Sin(angle * 3f + ring * .061f) +
                    .065f * Mathf.Cos(angle * 7f - ring * .24f + age) + .043f * Mathf.Sin(angle * 11f + ring * .54f);
                creatureVertices[ring * CreatureStride + i] = creatureToLocal.MultiplyPoint3x4(center +
                    side * (radius * surface * Mathf.Cos(angle)) + vertical * (radius * surface * Mathf.Sin(angle) * verticalScale));
            }
        }

        private void WriteCup(int cup, Vector3 center, Vector3 normal, Vector3 axis, float radius)
        {
            Vector3 across = Vector3.Cross(normal, axis).normalized;
            for (int ring = 0; ring < CupRings; ring++)
            {
                float r = radius * (ring == 0 ? 1.13f : ring == 1 ? 1f : ring == 2 ? .70f : .29f);
                float rise = radius * (ring == 1 ? .57f : ring == 2 ? .52f : ring == 3 ? .18f : .07f);
                for (int i = 0; i < CupSteps; i++)
                {
                    float angle = i * 2f * Mathf.PI / CupSteps;
                    Vector3 at = center + normal * rise + axis * (Mathf.Cos(angle) * r * 1.10f) +
                        across * (Mathf.Sin(angle) * r);
                    cupVertices[(cup * CupRings + ring) * CupSteps + i] = creatureToLocal.MultiplyPoint3x4(at);
                }
            }
        }

        private bool CreatureInShot(float reach)
        {
            if (!tentacleActive || creatureRoot == null || !creatureRoot.activeInHierarchy || creatureLength <= .01f) return false;
            Transform eye = roomCamera.transform;
            Vector3 worldOrigin = eye.position, worldDirection = eye.forward.normalized;
            // Limit the shot to the first solid obstacle, using the actual shot ray.
            // A visible edge can be hit even if the centre of its limb is behind a wall.
            float limit = ScareSightDistance(worldOrigin, worldOrigin + worldDirection * reach, false);
            if (limit <= .001f) return false;
            Matrix4x4 toLocal = creatureRoot.transform.worldToLocalMatrix;
            Vector3 origin = toLocal.MultiplyPoint3x4(worldOrigin);
            Vector3 direction = toLocal.MultiplyVector(worldDirection);
            // Do not normalize the transformed direction: t remains in world metres.
            // Test the same deformed triangles that are rendered, including all five limbs,
            // the central body, three hooks and the gripping cups. No mesh collider recook.
            return HitsCreatureTriangles(origin, direction, creatureVertices, creatureShotTriangles, limit) ||
                HitsCreatureTriangles(origin, direction, cupVertices, cupShotTriangles, limit);
        }

        private static bool HitsCreatureTriangles(Vector3 origin, Vector3 direction, Vector3[] vertices, int[] indices, float limit)
        {
            if (vertices == null || indices == null) return false;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]], ab = vertices[indices[i+1]] - a, ac = vertices[indices[i+2]] - a;
                Vector3 p = Vector3.Cross(direction, ac);
                float det = Vector3.Dot(ab, p);
                if (Mathf.Abs(det) < 1e-9f) continue;
                float inv = 1f / det;
                Vector3 ao = origin - a;
                float u = Vector3.Dot(ao, p) * inv;
                if (u < -.0001f || u > 1.0001f) continue;
                Vector3 q = Vector3.Cross(ao, ab);
                float v = Vector3.Dot(direction, q) * inv;
                if (v < -.0001f || u + v > 1.0001f) continue;
                float distance = Vector3.Dot(ac, q) * inv;
                if (distance > .001f && distance <= limit) return true;
            }
            return false;
        }
    }
}
