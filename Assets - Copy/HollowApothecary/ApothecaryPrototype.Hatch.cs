using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const float HatchBeatLength = 1.66f;
        private const float BottleSlideTime = 1.03f;
        private const int TendrilRings = 32, TendrilSides = 20;
        private static readonly Vector3 BottleRest = new Vector3(-.607f, 1.148f, .046f);
        private static readonly Vector3 BottleDisplaced = new Vector3(-.648f, 1.148f, .199f);

        private GameObject hatchBottle, hatchTendrils;
        private Mesh hatchMesh;
        private Vector3[] hatchVertices;
        private AudioSource atBottle;
        private AudioClip bottleScrape;
        private bool hatchScareUsed, hatchScareActive, stockroomTrip;
        private float hatchBeatStarted, nextLightDip, lightDipStarted, stockroomEntered;
        private Visit stockroomVisitor;

        private bool HatchArmVisible => hatchScareActive && !(examRunning && (activeExam == Exam.Hand || activeExam == Exam.Scrape)) &&
            Time.time - hatchBeatStarted >= .32f;

        private void BuildHatchDisturbance()
        {
            hatchBottle = BuildBottle("Small amber dispensing bottle", room.transform, BottleRest, calmGlass, .083f);
            hatchBottle.transform.localScale = new Vector3(1, .56f, 1);
            Sign(hatchBottle.transform, new Vector3(0, .105f, -.0431f), "RINSE", .022f, paintLabel.color);

            hatchTendrils = Node("Arm through hatch", room.transform, Vector3.zero);
            Material hide = TendonSkin();
            hatchVertices = new Vector3[5 * TendrilRings * TendrilSides];
            var uv = new Vector2[hatchVertices.Length];
            var faces = new System.Collections.Generic.List<int>();
            for (int tube = 0; tube < 5; tube++)
            for (int ring = 0; ring < TendrilRings; ring++)
            for (int side = 0; side < TendrilSides; side++)
            {
                int a = (tube * TendrilRings + ring) * TendrilSides + side;
                uv[a] = new Vector2(side / (float)TendrilSides, ring / (float)(TendrilRings - 1));
                if (ring == TendrilRings - 1) continue;
                int b = side == TendrilSides - 1 ? a - side : a + 1;
                AddFaceStrip(faces, b, a, b + TendrilSides, a + TendrilSides);
            }
            hatchMesh = new Mesh { name = "Articulated tentacle hand", vertices = hatchVertices, uv = uv,
                triangles = faces.ToArray() };
            hatchMesh.MarkDynamic();
            runtimeAssets.Add(hatchMesh);
            hatchTendrils.AddComponent<MeshFilter>().sharedMesh = hatchMesh;
            hatchTendrils.AddComponent<MeshRenderer>().sharedMaterial = hide;
            hatchTendrils.SetActive(false);
        }

        private void ResetHatchDisturbance()
        {
            stockroomTrip = hatchScareUsed = hatchScareActive = false;
            stockroomVisitor = null;
            lightDipStarted = -10f;
            nextLightDip = Time.time + Random.Range(12f, 22f);
            hatchBottle.transform.localPosition = BottleRest;
            hatchBottle.transform.localRotation = Quaternion.identity;
            hatchTendrils.SetActive(false);
            examinationHand.SetActive(true);
            atBottle.Stop();
            atBottle.transform.localPosition = BottleRest + Vector3.up * .05f;
        }

        private void UpdateHatchDisturbance()
        {
            float now = Time.time;
            if (now >= nextLightDip)
            {
                if (!hatchScareActive) lightDipStarted = now;
                nextLightDip = now + Random.Range(19f, 43f);
            }
            if (hatchScareActive)
            {
                if (!VisitorReachable || (examRunning && (activeExam == Exam.Hand || activeExam == Exam.Scrape)) || now - hatchBeatStarted >= HatchBeatLength)
                {
                    hatchScareActive = false;
                    atBottle.Stop();
                }
                return;
            }

            // The early visits can have a bad bulb too. The reach needs a later demon and a complete stockroom trip.
            if (examRunning || hatchScareUsed || shift.Stage == 0 || shift.Completed < 3 || !VisitorReachable ||
                shift.Current.Kind != VisitorKind.Demon)
            {
                stockroomTrip = false;
                stockroomVisitor = null;
                return;
            }
            if (stockroomVisitor != shift.Current)
            {
                stockroomVisitor = shift.Current;
                stockroomTrip = false;
            }
            if (InStockroom)
            {
                if (!stockroomTrip) stockroomEntered = now;
                stockroomTrip = true;
                return;
            }
            if (!stockroomTrip || controller.transform.position.z < StockroomFront + 1.20f) return;
            stockroomTrip = false;
            if (now - stockroomEntered < .32f || screen != ScreenAt.None ||
                counterGlimpseActive || !TryTakeScare(QuietScare.HatchHand, now)) return;

            BeginHatchScare(now);
        }

        private void BeginHatchScare(float now)
        {
            hatchScareActive = hatchScareUsed = true;
            hatchBeatStarted = now;
            atBottle.PlayOneShot(bottleScrape, .84f);
        }

        private float HatchPower(float now, float steady)
        {
            if (hatchScareActive)
            {
                float beat = now - hatchBeatStarted;
                if ((beat >= .24f && beat < .39f) || (beat >= 1.16f && beat < 1.30f)) return .15f;
                if (beat < 1.66f) return steady;
            }
            float flicker = now - lightDipStarted;
            return (flicker >= 0 && flicker < .081f) || (flicker > .155f && flicker < .205f) ? steady * .44f : steady;
        }

        private void PoseHatchDisturbance()
        {
            bool extend = HatchArmVisible;
            hatchTendrils.SetActive(extend);
            examinationHand.SetActive(!extend);
            if (!hatchScareActive) return;

            float beat = Time.time - hatchBeatStarted;
            float slide = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.52f, BottleSlideTime, beat));
            Vector3 bottle = Vector3.Lerp(BottleRest, BottleDisplaced, slide);
            hatchBottle.transform.localPosition = bottle;
            hatchBottle.transform.localRotation = Quaternion.Euler(0, slide * -22f, 0);
            atBottle.transform.localPosition = bottle + Vector3.up * .055f;
            if (!extend) return;

            float reach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .60f, beat)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.13f, 1.57f, beat)));
            Vector3 start = room.transform.InverseTransformPoint(wrist.position);
            Vector3 grip = Vector3.Lerp(start + new Vector3(.010f, -.018f, -.032f),
                bottle + new Vector3(.049f, .081f, .059f), reach);
            Vector3 middle = Vector3.Lerp(start, grip, .46f) + Vector3.up * (.038f * reach);
            PoseTendril(0, start + Vector3.up * .008f, middle, grip, .050f, .035f);
            for (int i = 0; i < 4; i++)
            {
                float offset = (i - 1.5f) * .015f;
                Vector3 root = grip + new Vector3(offset, .003f, -.006f);
                Vector3 fold = bottle + new Vector3(.051f + offset * .40f, .098f + offset, -.017f);
                Vector3 tip = bottle + new Vector3(.009f + offset * 1.15f, .063f + offset * .80f, -.046f);
                PoseTendril(i + 1, root, Vector3.Lerp(root, fold, reach), Vector3.Lerp(root + Vector3.back * .018f, tip, reach),
                    .015f - i * .0011f, .0017f);
            }
            Deform(hatchMesh, hatchVertices);
            hatchMesh.RecalculateTangents();
        }

        private void PoseTendril(int tube, Vector3 start, Vector3 bend, Vector3 end, float thick, float thin)
        {
            for (int ring = 0; ring < TendrilRings; ring++)
            {
                float t = ring / (float)(TendrilRings - 1);
                Vector3 before = Vector3.Lerp(start, bend, t);
                Vector3 after = Vector3.Lerp(bend, end, t);
                Vector3 center = Vector3.Lerp(before, after, t);
                Vector3 tangent = (Vector3.Lerp(bend - start, end - bend, t)).normalized;
                Vector3 cross = Vector3.Cross(Vector3.up, tangent).normalized;
                if (cross.sqrMagnitude < .01f) cross = Vector3.right;
                Vector3 up = Vector3.Cross(tangent, cross).normalized;
                float radius = Mathf.Lerp(thick, thin, t) * (1 + Mathf.Sin(t * 25f + tube) * .075f);
                for (int side = 0; side < TendrilSides; side++)
                {
                    float angle = side * (2f * Mathf.PI / TendrilSides);
                    hatchVertices[(tube * TendrilRings + ring) * TendrilSides + side] =
                        center + radius * (Mathf.Cos(angle) * cross + Mathf.Sin(angle) * up);
                }
            }
        }

        private AudioClip MakeBottleScrape()
        {
            const int rate = 24000;
            var samples = new float[(int)(rate * .49f)];
            var noise = new System.Random(8201);
            float previous = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float raw = (float)noise.NextDouble() * 2f - 1f;
                previous = previous * .73f + raw * .27f;
                float sweep = Mathf.Sin(2f * Mathf.PI * (123f * t + 39f * t * t));
                float friction = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.01f, .07f, t)) *
                    (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.29f, .39f, t)));
                float stop = Mathf.Max(0, t - .355f);
                float knock = t < .355f ? 0 : Mathf.Sin(2 * Mathf.PI * 647f * stop) * Mathf.Exp(-stop * 51f);
                samples[i] = friction * (previous * (.17f + .08f * sweep) + sweep * .037f) + .12f * knock;
            }
            return MakeClip("Amber bottle dragged over oak", samples, rate);
        }
    }
}
