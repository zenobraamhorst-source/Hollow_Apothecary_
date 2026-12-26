using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const float MedicineTakenAt = .64f, MedicineGestureLength = 1.18f;
        private GameObject visitor, minerCap, tablet;
        private bool leavingWithMedicineToTake;
        private float medicineTakingAt = -1f;
        private readonly GameObject[] hairCuts = new GameObject[Looks.Length];
        private Transform body, head, handGrip;
        private readonly Transform[] knees = new Transform[2];
        private Transform leftArm, rightArm, leftFoot, rightFoot, leftForearm, leftWrist, forearm, wrist;
        private BoxCollider examinationTarget, handTarget;
        private Material coat, lining, skin, faceMaterial, hair, lips;
        private Visit visibleVisitor;
        private bool coming, visitorArrived, mouthRequested, leavingAtDoor, rangBell;
        private float opening, visitTime, walkPhase, walkWeight, lastBlink;
        private float customerLookYaw, customerLookPitch;
        private bool visitorStreetApproach, visitorStreetLeaving;
        private static readonly Vector3 StreetArrival = new Vector3(13.3f, 0, 5.65f);
        private static readonly Vector3 DoorApproach = new Vector3(-.9f, 0, 5.65f);

        private void BuildVisitor()
        {
            Texture2D fabric = MakeFabricSurface();
            coat = MakeMaterial(new Color32(109, 88, 69, 255), .12f, fabric);
            lining = MakeMaterial(new Color32(73, 62, 55, 255), .18f, fabric);
            BuildWardrobeMaterials(fabric);
            skin = MakeMaterial(new Color32(187, 136, 112, 255), .27f, SurfaceTexture("SkinPores"));
            ApplySurfaceNormal(skin, "SkinPoresNormal", .24f, Vector2.one);
            BuildHairMaterials();
            lips = MakeMaterial(new Color32(115, 71, 65, 255), .28f);
            eyeMaterial = new Material(Resources.Load<Shader>("EyeSurface"));
            runtimeAssets.Add(eyeMaterial);
            visitor = Node("Bezoeker", room.transform, Entrance);
            visitor.SetActive(false);
            body = Node("Lichaam", visitor.transform, Vector3.zero).transform;
            for (int side = -1; side <= 1; side += 2)
            {
                Transform arm = Node(side < 0 ? "Left shoulder" : "Right shoulder", body,
                    new Vector3(side * .203f, 1.454f, -.004f)).transform;
                Transform elbow = Node("Elbow", arm, new Vector3(side * .020f, -.275f, -.008f)).transform;
                Transform hand = Node("Pols", elbow, new Vector3(side * .012f, -.235f, -.008f)).transform;
                BuildHand(hand, side);
                Transform leg = Node(side < 0 ? "Linkerheup" : "Rechterheup", body, new Vector3(side * .106f, .835f, .023f)).transform;
                Transform knee = knees[side < 0 ? 0 : 1] = Node("Knee", leg, new Vector3(0, -.391f, -.012f)).transform;
                if (side < 0)
                {
                    leftArm = arm;
                    leftForearm = elbow;
                    leftWrist = hand;
                    leftFoot = leg;
                }
                else
                {
                    rightArm = arm;
                    rightFoot = leg;
                    forearm = elbow;
                    wrist = hand;
                    handGrip = Node("Uitgifte in hand", hand, new Vector3(0, -.061f, -.028f)).transform;
                }
            }

            tablet = Shape("Tablet between the fingers", PrimitiveType.Sphere, wrist,
                new Vector3(.012f, -.115f, -.024f), new Vector3(.014f, .007f, .012f), paperStock);
            tablet.SetActive(false);
            head = Node("Hoofd", body, new Vector3(0, 1.690f, -.006f)).transform;
            BuildCustomerRenderers();
            SelectBlenderModel(0);
            BuildCustomerNeck();
            BuildFaceMesh();
            minerCap = Node("Mijnwerkerspet", head, new Vector3(0, .114f, .008f));
            Shape("Pet", PrimitiveType.Sphere, minerCap.transform, new Vector3(0, .021f, .009f),
                new Vector3(.237f, .084f, .224f), lining);
            Shape("Klep", PrimitiveType.Sphere, minerCap.transform, new Vector3(0, -.012f, -.078f),
                new Vector3(.20f, .022f, .144f), lining);
            BuildMouth();
            BuildExamProps();

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                BuildEye(i);
                ears[i] = BuildPinna(side);
                ears[i].localRotation = Quaternion.Euler(9, side * 13f, side * -12f);
            }

            examinationTarget = HitArea("Customer interaction", visitor.transform, new Vector3(0, 1.57f, -.10f),
                new Vector3(.52f, .53f, .27f), ActionAt.Face);
            handTarget = HitArea("Geef bij de handen af", visitor.transform, new Vector3(0, 1.235f, -.265f),
                new Vector3(.60f, .209f, .23f), ActionAt.Hands);
        }

        private BoxCollider HitArea(string title, Transform parent, Vector3 position, Vector3 size, ActionAt action,
            int index = 0)
        {
            GameObject area = Node(title, parent, position);
            BoxCollider hitArea = area.AddComponent<BoxCollider>();
            hitArea.size = size;
            Register(area, action, index);
            return hitArea;
        }

        private void PresentVisitor(Visit visit)
        {
            RestoreSpecial137();
            visibleVisitor = visit;
            restHands100=1f;
            for(int i=0;i<2;i++)palmRoots[i].localRotation=Quaternion.Euler(0,i==0?64f:-64f,0);
            leavingWithMedicineToTake = false;
            medicineTakingAt = -1f;
            tablet.SetActive(false);
            coming = true;
            visitorArrived = leavingAtDoor = rangBell = false;
            opening = 0;
            mouthRequested = false;
            visitTime = Time.time;
            lastBlink = -10f;
            nextBlink = visitTime + Random.Range(1.05f, 2.7f);
            walkPhase = walkWeight = 0;
            customerLookYaw = customerLookPitch = 0f;
            ResetCustomerBell();
            ResetExam();
            visitorStreetApproach = true;
            visitorStreetLeaving = false;
            visitor.transform.localPosition = StreetArrival;
            visitor.transform.localRotation = Quaternion.Euler(0,90,0);
            visitor.transform.localScale = Vector3.one * (visit.Appearance == 1 || visit.Appearance == 3 ? .955f
                : visit.Appearance == 4 ? 1.045f : 1f);
            visitor.SetActive(true);
            examinationTarget.enabled = handTarget.enabled = false;
            ApplyLook(visit.Appearance);
            PrepareThroat(visit);
            AnimateMouth(0, 0, false);
            PresentSpecial137(visit);
        }

        private void MoveVisitorOut()
        {
            coming = false;
            visitorArrived = false;
            mouthRequested = false;
            examinationTarget.enabled = handTarget.enabled = false;
            ClearVisitSheet();
            ClearVisitCard();
            ResetExam();
        }

        // Lowest edge of the shoe sole after hip and knee flexion, in body space.
        // Using the planted leg keeps both shoes from lifting together mid-stride.
        private static float SoleHeight(float hipDegrees, float kneeDegrees)
        {
            float hip = hipDegrees * Mathf.Deg2Rad;
            float shin = (hipDegrees + kneeDegrees) * Mathf.Deg2Rad;
            return .835f - .391f * Mathf.Cos(hip) + .012f * Mathf.Sin(hip)
                - .429f * Mathf.Cos(shin) + .031f * Mathf.Sin(shin) - .126f * Mathf.Abs(Mathf.Sin(shin));
        }

        private void UpdateCustomerGap()
        {
            if (shift.Mode != TurnMode.AfterCustomer || visitor.activeSelf) return;
            if (nextCustomerAt < 0f)
            {
                float gap = 0f;
                if (shift.Completed < shift.Total)
                {
                    if (shift.IsGuidedVisit) gap = Random.Range(4f, 8f);
                    else
                    {
                        float roll = Random.value;
                        gap = roll < .12f ? Random.Range(3f, 5f) :
                            roll > .87f ? Random.Range(14f, 22f) : Random.Range(6f, 13f);
                    }
                }
                nextCustomerAt = Time.time + gap;
            }
            if (Time.time < nextCustomerAt) return;
            if(shift.FinalNight && shift.Completed==shift.Total && !finished93)
            {
                if(screen==ScreenAt.None && !ShadowAttackActive && !HorrorSceneInProgress && !SafeScareInProgress) Finale93();
                return;
            }
            shift.Continue();
            RefreshMode();
        }

        private float restHands100;
        private void RelaxHands100(bool drinking)
        {
            // Twist the palm in the wrist frame. All clinical IK and handoff poses stay authoritative.
            bool busy=drinking || (examRunning && (activeExam==Exam.Hand || activeExam==Exam.Scrape)) || HatchArmVisible || handReach>.01f ||
                handSupination>.01f || Time.time<handoverTime+.52f || (customerBellStarted>=0f && Time.time-customerBellStarted<.78f);
            restHands100=Mathf.MoveTowards(restHands100,busy?0f:1f,Time.deltaTime*(busy?10f:5f));
            for(int side=0;side<2;side++)
            {
                float sign=side==0?-1f:1f;
                palmRoots[side].localRotation=Quaternion.Euler(0,-sign*64f*restHands100,0);
                if(!busy && restHands100>0f){
                    Transform upper=side==0?leftArm:rightArm;
                    Transform lower=side==0?leftForearm:forearm;
                    float t=restHands100;
                    upper.localRotation*=Quaternion.Euler(-4f*t,0,0);
                    lower.localRotation*=Quaternion.Euler((side==0?7f:8f)*t,-sign*34f*t,0);
                }
                if(restHands100<.001f)continue;
                for(int digit=0;digit<4;digit++)for(int joint=0;joint<3;joint++)
                {
                    Transform finger=fingerBones[side,digit,joint];
                    float angle=(joint==0?7f:joint==1?13f:6f)+digit*2.7f;
                    finger.localRotation=Quaternion.Slerp(finger.localRotation,Quaternion.Euler(-angle,0,0),restHands100);
                }
            }
        }

        private void AnimateVisitor()
        {
            if (!visitor.activeSelf) return;
            float now = Time.time;
            Vector3 position = visitor.transform.localPosition;
            if (!coming && !visitorStreetLeaving && position.z >= Entrance.z - .06f)
            {
                if (!leavingWithMedicineToTake)
                {
                    visitorStreetLeaving = true;
                }
                else
                {
                    if (medicineTakingAt < 0f) medicineTakingAt = now;
                    if (now - medicineTakingAt >= MedicineGestureLength)
                    {
                        leavingWithMedicineToTake = false;
                        tablet.SetActive(false);
                        visitorStreetLeaving = true;
                        medicineTakingAt = -1f;
                    }
                }
            }
            if (visitorStreetLeaving && Vector3.Distance(position, StreetArrival) < .10f)
            { visitor.SetActive(false); return; }
            if (visitorStreetApproach && Vector3.Distance(position, DoorApproach) < .06f) visitorStreetApproach = false;
            float takingMedicine = medicineTakingAt < 0f ? -1f : now - medicineTakingAt;
            bool obstructed = frontDoor.Locked;
            Vector3 target = coming ? VisitorAtDesk : Entrance;
            // The desk is a stationary service state, not a navigation target.
            // An unexpected card may change the document, never the customer's footing.
            if (coming && visitorArrived) target = position;
            if (coming && !visitorStreetApproach && !visitorArrived && position.z > 4.67f && obstructed)
            {
                target = Entrance;
                if (now >= customerKnockAt)
                {
                    atDoor.PlayOneShot(glassTwo, .48f);
                    SayCustomer("‘Hello? The front door is locked.’", 3f);
                    customerKnockAt = now + 6f;
                }
            }
            if (!coming && position.z < 4.61f && obstructed)
            {
                target.z = 3.98f;
                if (!leavingAtDoor && position.z > 3.80f)
                {
                    SayCustomer("‘Could you unlock the front door?’", 3.2f);
                    leavingAtDoor = true;
                }
            }

            bool walking = (target - position).sqrMagnitude > .0025f;
            if (walking && !visitorStreetApproach && !visitorStreetLeaving && position.z > 3.88f && !obstructed)
            {
                customerDoorUntil = now + .36f;
                if (coming && !rangBell)
                {
                    atDoor.PlayOneShot(doorbell, .30f);
                    rangBell = true;
                }
            }
            if (!obstructed && !frontDoor.OpenForPassage)
            {
                if (coming && position.z > 4.66f) target.z = Mathf.Max(5.09f, target.z);
                if (!coming && position.z < 4.66f) target.z = Mathf.Min(4.10f, target.z);
            }
            if (visitorStreetApproach) target = DoorApproach;
            if (visitorStreetLeaving) target = position.z < 5.60f ? DoorApproach : StreetArrival;
            if (!coming && !visitorStreetLeaving && medicineTakingAt >= 0f) target = position;
            walking = (target - position).sqrMagnitude > .0025f;
            float speed = !coming && ActiveGun ? 2.82f : visibleVisitor.Appearance == 3 ? 1.43f : 1.58f + .055f * (visibleVisitor.Appearance % 6);
            if (!coming && DepartureHold > 0) speed *= Mathf.Lerp(1f, .04f, DepartureHold);
            bool atServiceDesk = coming && visitorArrived;
            bool nearDesk = coming && !visitorStreetApproach &&
                (position - VisitorAtDesk).sqrMagnitude <= .0144f;
            // A small arrival tolerance avoids repeated sidesteps against the counter's edge.
            // Keep the accepted, collision-free position instead of snapping into geometry.
            Vector3 next = atServiceDesk || nearDesk || !walking ? position :
                SafeVisitorStep(position, target, Time.deltaTime * speed);
            float travelled = Vector3.Distance(position, next);
            walking = travelled > .0003f;
            visitor.transform.localPosition = next;
            walkWeight = Mathf.MoveTowards(walkWeight, walking ? 1f : 0f, Time.deltaTime * 8f);
            if (walking) walkPhase += travelled * (5.45f + (visibleVisitor.Appearance % 4) * .19f);
            if (walkWeight <= .001f) walkPhase = 0f;
            float walk = Mathf.Sin(walkPhase) * walkWeight;
            float rotateTo = takingMedicine >= 0f ? 34f :
                coming || now < handoverTime + .48f || DepartureHold > .16f ? 0f : 180f;
            if (walking && (visitorStreetApproach || visitorStreetLeaving || Mathf.Abs(next.x-position.x) > .001f))
                rotateTo = Quaternion.LookRotation(position-next).eulerAngles.y;
            visitor.transform.localRotation = Quaternion.Slerp(visitor.transform.localRotation,
                Quaternion.Euler(0, rotateTo, 0), Time.deltaTime * 8f);
            leftFoot.localRotation = Quaternion.Euler(walk * 25f, 0, 0);
            rightFoot.localRotation = Quaternion.Euler(-walk * 25f, 0, 0);
            float swing = Mathf.Cos(walkPhase) * walkWeight;
            float leftBend = -Mathf.Max(0, swing) * 29f, rightBend = -Mathf.Max(0, -swing) * 29f;
            knees[0].localRotation = Quaternion.Euler(leftBend, 0, 0);
            knees[1].localRotation = Quaternion.Euler(rightBend, 0, 0);
            float strideHeight = (.009f - Mathf.Min(SoleHeight(walk * 25f, leftBend),
                SoleHeight(-walk * 25f, rightBend))) * walkWeight;
            leftArm.localRotation = Quaternion.Euler(-walk * 13f, 0, -6);
            leftForearm.localRotation = Quaternion.Euler(7f - Mathf.Min(0, walk) * 8f, 0, 0);
            leftWrist.localRotation = Quaternion.identity;
            float breath = ListeningBreath(now);
            float idle = visitorArrived && !examRunning && visibleVisitor.Kind == VisitorKind.Human
                ? (1f - walkWeight) * Mathf.Sin((now - visitTime) * .91f + visibleVisitor.Appearance * 1.47f) : 0f;
            body.localPosition = new Vector3(walk * .008f + idle * .011f, strideHeight +
                Mathf.Sin(now * 2.18f) * (BreathListeningActive ? .0012f : .0045f) + breath * .019f,
                BreathListeningActive ? -.047f - breath * .011f : 0);
            body.localRotation = Quaternion.Euler(BreathListeningActive ? -5f - breath * 1.5f : 0,
                idle * 2f, idle * 1.55f);
            if (coming && !visitorArrived && !visitorStreetApproach &&
                (next - VisitorAtDesk).sqrMagnitude <= .0144f)
            {
                visitorArrived = true;
                examinationTarget.enabled = handTarget.enabled = true;
                PresentPaper(visibleVisitor);
                PresentVisitCard(visibleVisitor, unexpected: true);
            }

            float shake = visibleVisitor.Nervous ? Mathf.Sin(now * 18) * 1.25f : 0;
            float layHand = examRunning && (activeExam == Exam.Hand || activeExam == Exam.Scrape) ? 1f : 0f;
            float giving = now < handoverTime + .48f ? Mathf.Clamp01(1 - (now - handoverTime) * 1.9f) : 0f;
            float takingBottle = HatchArmVisible ? .86f : 0;
            AnimateExam(now, walk, Mathf.Max(layHand, Mathf.Max(giving, takingBottle)), false);
            UpdateCustomerBell(now);

            float take = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, .55f, takingMedicine)) *
                Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(MedicineTakenAt, .83f, takingMedicine));
            float desired = mouthRequested ? 1f : Mathf.Max(take * .57f, Mathf.Max(CoughJaw(), Mathf.Max(DialogueJaw(now), ListeningBreath(now) * .15f)));
            opening = Mathf.Lerp(opening, desired, Time.deltaTime * 11f);
            AnimateMouth(opening, 0, false, now < cornerLockedUntil ? .0045f : 0f);
            UpdateForkedTongue(now);
            float tilt = Mathf.Lerp(1f + ListeningBreath(now) * 3.4f, 9f, opening) +
                DepartureHold * (visibleVisitor.Kind == VisitorKind.Human ? 11f : -10f) - take * 17f;
            // Only idle patients at the service counter track the clerk. The face is
            // modelled along local -Z; compute angles in the body's local frame.
            Vector3 clerkFeet = controller.transform.position;
            bool trackClerk = coming && visitorArrived && !walking && walkWeight < .05f &&
                VisitorReachable && takingMedicine < 0f && InBooth && InDispensary(clerkFeet) &&
                !HearingActive;
            float targetYaw = 0f, targetPitch = 0f;
            if (trackClerk)
            {
                Vector3 toClerk = body.InverseTransformDirection(clerkFeet + Vector3.up * 1.66f - head.position);
                float horizontal = new Vector2(toClerk.x, toClerk.z).magnitude;
                if (horizontal > .01f)
                {
                    targetYaw = Mathf.Clamp(Mathf.Atan2(-toClerk.x, -toClerk.z) * Mathf.Rad2Deg, -65f, 65f);
                    targetPitch = Mathf.Clamp(Mathf.Atan2(toClerk.y, horizontal) * Mathf.Rad2Deg, -16f, 16f);
                }
            }
            float follow = 1f - Mathf.Exp(-Time.deltaTime * 8f);
            customerLookYaw = Mathf.Lerp(customerLookYaw, targetYaw, follow);
            customerLookPitch = Mathf.Lerp(customerLookPitch, targetPitch, follow);
            float hearingTilt = HearingHeadTilt(now);
            // An examination must not be masked by the normal gaze-follow system.
            float yawPose = HearingActive ? hearingTilt * .70f : walking ? walk * 3f :
                customerLookYaw + (trackClerk ? 0f : Mathf.Sin(now * 1.57f) * 1.55f);
            head.localRotation = Quaternion.Euler(tilt + (HearingActive || walking ? 0f : customerLookPitch),
                yawPose, HearingActive ? hearingTilt : shake);
            if (takingMedicine >= 0f) PoseMedicineTaking(takingMedicine, take);
            RelaxHands100(takingMedicine>=0f);
            UpdateCustomerNeck();
            PoseCustomerWardrobe();
            AnimateEyes(now, false);
            Sync96(false);
            AnimateSpecial137();
            if (!visitorArrived)
            {
                examinationTarget.enabled = false;
                handTarget.enabled = false;
            }
            else examinationTarget.enabled = handTarget.enabled = true;
        }

        private void PoseMedicineTaking(float elapsed, float take)
        {
            float steady = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .24f, elapsed)) *
                Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.82f, MedicineGestureLength, elapsed));
            Vector3 cartonAt = new Vector3(-.075f, 1.19f, -.195f);
            AimArm(leftArm, leftForearm, leftWrist, cartonAt, new Vector3(-1f, -.45f, .24f), steady);
            leftWrist.rotation = Quaternion.Slerp(leftWrist.rotation,
                body.rotation * Quaternion.Euler(44f, 7f, -8f), steady);

            Quaternion turnWrist = body.rotation * Quaternion.Euler(147f, -14f, -17f);
            Vector3 nearMouth = head.TransformPoint(new Vector3(.003f, -.084f, -.113f));
            Vector3 tabletOffset = turnWrist * (tablet.transform.localPosition * visitor.transform.localScale.x);
            Vector3 reach = body.InverseTransformPoint(nearMouth - tabletOffset);
            Vector3 fromCarton = new Vector3(.032f, 1.255f, -.227f);
            AimArm(rightArm, forearm, wrist, Vector3.Lerp(fromCarton, reach, take),
                new Vector3(1f, -.55f, .25f), steady);
            wrist.rotation = Quaternion.Slerp(wrist.rotation, turnWrist, take);
            tablet.SetActive(elapsed >= .34f && elapsed < MedicineTakenAt);
        }
    }
}
