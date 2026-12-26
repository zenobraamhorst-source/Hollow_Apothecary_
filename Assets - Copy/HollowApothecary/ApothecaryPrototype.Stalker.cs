using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private enum StalkState { Hidden, Closing, Escaping }
        private StalkState stalkState;
        private Vector3 lastSpottedAt;
        private float reactionGraceUntil, nextPlanAt, stalkPoseTime, hiddenSince, walkedSinceSpotted;
        private Vector3 steerTo;
        private const int StaffInner = 4, StaffOuter = 5, ShopInner = 13, ShopOuter = 14;
        private const int ReserveInner = 6, ReserveOuter = 24, DisposalInner = 25, DisposalOuter = 26;
        private const float ShadowBreathRange = 1.55f;
        private string locomotionClip;
        private float poseBlendAt;
        private Vector3[] poseFrom;
        private Quaternion[] rotationFrom;
        private int stalkingCycle;
        private const float ShadowFleeDelay = 2.5f, ShadowLookBack = .4f;
        private float fleeStartedAt, lookBackAt = -1f, lookBackYaw;

        private bool PlayerCanReact => screen == ScreenAt.None && !GeneratorWorkActive && !examRunning && dialogueView <= .02f &&
            Cursor.lockState == CursorLockMode.Locked && Time.time >= reactionGraceUntil;

        // Walkable staging points on either side of doors. Edges are queried against the live
        // physical scene, so locks, moving door leaves, counters and the reserve cabinet matter.
        private static readonly Vector3[] StalkPoints = {
            new Vector3(-2.87f,0,-1.47f), new Vector3(-2.62f,0,-3.39f), new Vector3(.86f,0,-3.50f),
            new Vector3(2.94f,0,-3.06f), new Vector3(3.90f,0,-.82f), new Vector3(3.90f,0,1.02f),
            new Vector3(.86f,0,-5.64f), new Vector3(.86f,0,-6.94f), new Vector3(-.72f,0,-6.73f),
            new Vector3(2.76f,0,2.77f), new Vector3(1.05f,0,3.54f), new Vector3(-2.88f,0,3.48f),
            new Vector3(-2.59f,0,1.48f), new Vector3(-.90f,0,3.86f), new Vector3(-.90f,0,5.63f),
            new Vector3(4.05f,0,6.12f), new Vector3(5.85f,0,5.56f), new Vector3(5.82f,0,2.85f),
            new Vector3(5.85f,0,-2.62f), new Vector3(3.82f,0,9.73f), new Vector3(-4.85f,0,10.60f),
            new Vector3(-7.12f,0,6.75f), new Vector3(12.05f,0,10.61f), new Vector3(1.28f,0,-1.84f),
            new Vector3(.86f,0,-4.05f), new Vector3(-5.45f,0,-3.39f),
            new Vector3(-3.78f,0,-3.39f), new Vector3(-6.48f,0,-3.39f)
        };
        private readonly float[] pathCosts = new float[StalkPoints.Length];
        private readonly int[] firstSteps = new int[StalkPoints.Length];
        private readonly bool[] settled = new bool[StalkPoints.Length];

        private void ResetStalker()
        {
            stalkState = StalkState.Hidden;
            nextPlanAt = 0f;
            hiddenSince = -1f;
            locomotionClip = null;
            stalkingCycle = 0;
            fleeStartedAt = lookBackAt = -1f;
        }

        private static ShadowArea StalkArea(Vector3 p)
        {
            if (p.z < StockroomFront && p.x >= StockroomLeft && p.x <= StockroomRight) return ShadowArea.Stockroom;
            if (InDisposalRoom(p)) return ShadowArea.Disposal;
            if (Mathf.Abs(p.x) < 4.5f && p.z >= StockroomFront && p.z < 4.72f)
                return p.z < .37f ? ShadowArea.Staff : ShadowArea.Shop;
            return p.x > 4.70f && p.z < 4.77f ? ShadowArea.Alley : ShadowArea.Street;
        }

        private bool PointInSight(Vector3 point)
        {
            Vector3 v = roomCamera.WorldToViewportPoint(point);
            return v.z > .02f && v.x >= -.035f && v.x <= 1.035f && v.y >= -.035f && v.y <= 1.035f &&
                ClearScareSight(roomCamera.transform.position, point, true);
        }

        private bool StalkerVisible(Vector3 feet)
        {
            Vector3 shoulder = feet + Vector3.up * 1.61f;
            Vector3 reach = roomCamera.transform.right * .46f;
            return PointInSight(shoulder) || PointInSight(feet + Vector3.up * 2.11f) ||
                PointInSight(feet + Vector3.up * .55f) || PointInSight(shoulder + reach) || PointInSight(shoulder - reach);
        }

        private bool BehindOpaqueCover(Vector3 feet)
        {
            Vector3 eye = roomCamera.transform.position;
            return !ClearScareSight(eye, feet + Vector3.up * 2.11f, true) &&
                !ClearScareSight(eye, feet + Vector3.up * 1.55f, true) &&
                !ClearScareSight(eye, feet + Vector3.up * .55f, true);
        }

        private static bool CanTraverse(Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a;
            float distance = delta.magnitude;
            if (distance < .02f) return true;
            return !Physics.CapsuleCast(a + Vector3.up * .39f, a + Vector3.up * 1.74f, .20f,
                delta / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private bool InPounceRange(Vector3 feet)
        {
            Vector3 target = controller.transform.position;
            target.y = feet.y;
            Vector3 delta = target - feet;
            if (delta.magnitude > 1.55f) return false;
            Vector3 end = target - delta.normalized * Mathf.Min(.66f, delta.magnitude);
            return CanTraverse(feet, end) && ClearScareSight(roomCamera.transform.position, feet + Vector3.up * 1.55f, true);
        }

        private void CopyPouncePose(GameObject actor, Transform[] bones)
        {
            Vector3 feet = actor.transform.position;
            feet.y = Mathf.Max(0f, feet.y);
            blackShape.transform.SetPositionAndRotation(feet, actor.transform.rotation);
            for (int i = 0; i < bones.Length; i++)
            {
                shadowRig[i].localPosition = bones[i].localPosition;
                shadowRig[i].localRotation = bones[i].localRotation;
            }
        }

        private bool ClearShadowReturn(Vector3 at, Vector3 player)
        {
            ShadowArea target = StalkArea(player);
            if ((target == ShadowArea.Alley || target == ShadowArea.Street) && !OutdoorAttacksAllowed) return false;
            if (InStreetLight(player) || !ConnectedForStalking(StalkArea(at), target)) return false;
            // Keep the entire route open, including the space below the sight line.
            // The player controller is on Ignore Raycast.
            return ClearScareSight(roomCamera.transform.position, at + Vector3.up * 1.6f, false)
                && CanTraverse(at, player);
        }

        private bool TryShadowLookBack(float now, Vector3 at, Vector3 player, bool seen)
        {
            if (now - fleeStartedAt < ShadowFleeDelay || now < shadowCooldownUntil ||
                !PlayerCanReact || !ClearShadowReturn(at, player))
            {
                // A door closing even on the last warning frame cancels the leap.
                if (lookBackAt >= 0f) nextPlanAt = now;
                lookBackAt = -1f;
                return false;
            }

            bool start = lookBackAt < 0f;
            if (start)
            {
                lookBackAt = now;
                shadowFootsteps.Stop();
                StopShadowApproachLoop();
            }
            float elapsed = now - lookBackAt;
            BlendStalkPose("Idle", now, now);
            // The sculpt faces local -Z. Turn only the neck and skull, keeping the
            // original turn direction when the player crosses directly behind it.
            Vector3 gaze = Vector3.ProjectOnPlane(-shadowHead.forward, Vector3.up);
            Vector3 aim = Vector3.ProjectOnPlane(roomCamera.transform.position - shadowHead.position, Vector3.up);
            float yawToPlayer = Vector3.SignedAngle(gaze, aim, Vector3.up);
            lookBackYaw = start ? yawToPlayer : Mathf.Clamp(lookBackYaw + Mathf.DeltaAngle(lookBackYaw, yawToPlayer), -180f, 180f);
            float turn = lookBackYaw * Mathf.SmoothStep(0f, 1f, elapsed / .27f);
            shadowChest.rotation = Quaternion.AngleAxis(turn * .22f, Vector3.up) * shadowChest.rotation;
            Transform neck = shadowHead.parent;
            neck.rotation = Quaternion.AngleAxis(turn * .30f, Vector3.up) * neck.rotation;
            shadowHead.rotation = Quaternion.AngleAxis(turn * .48f, Vector3.up) * shadowHead.rotation;
            LightBlackShape(seen && lampOn ? .75f : 0f);
            if (elapsed >= ShadowLookBack) BeginShadowLeap(now, isTest: false);
            return true;
        }

        // A campaign's first real generator outage is a warning, not a cheap hit.
        private bool firstBlackoutSeen143, firstBlackoutPlaying143;
        private float firstBlackoutDue143=-1f, firstBlackoutStart143;
        private Vector3 firstBlackoutOrigin143, firstBlackoutEscape143;

        private void ResetFirstBlackout143(bool fresh)
        {
            if(fresh)firstBlackoutSeen143=false;
            firstBlackoutPlaying143=false;
            firstBlackoutDue143=-1f;
        }

        private bool FirstBlackoutSpot143(Vector3 p,Vector3 player)
        {
            ShadowArea area=StalkArea(p);
            if(area==ShadowArea.Alley || area==ShadowArea.Street || StalkArea(player)!=area) return false;
            if(Physics.CheckCapsule(p+Vector3.up*.39f,p+Vector3.up*1.74f,.25f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
            return PointInSight(p+Vector3.up*1.62f) && PointInSight(p+Vector3.up*1.10f);
        }

        private bool DismissFirstBlackout143()
        {
            if(!firstBlackoutPlaying143)return false;
            firstBlackoutPlaying143=false;
            StopBlackShape();
            shadowAppearsAt=Time.time+18f;
            nextShadowHit=shadowAppearsAt+5.2f;
            return true;
        }

        private bool UpdateFirstBlackout143(float now,Vector3 player)
        {
            if(firstBlackoutPlaying143)
            {
                if(!blackShape.activeSelf || !MainsOff || !shopSwitch)
                {
                    firstBlackoutPlaying143=false;
                    return false;
                }
                float age=now-firstBlackoutStart143;
                if(age>=1.55f)
                {
                    DismissFirstBlackout143();
                    return true;
                }
                float turn=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.36f,.61f,age));
                float retreat=Mathf.Max(0f,age-.50f);
                Vector3 travel=firstBlackoutEscape143;
                blackShape.transform.position=firstBlackoutOrigin143+travel*Mathf.Clamp01(retreat/.98f);
                if(travel.sqrMagnitude>.04f)
                    blackShape.transform.rotation=Quaternion.Slerp(
                        Quaternion.LookRotation(firstBlackoutOrigin143-player),Quaternion.LookRotation(-travel),turn);
                BlendShadowRig134(shadowRig,"Idle",age,"LowEscape",retreat,turn,turn<.2f);
                LightBlackShape(.60f*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.88f,1.52f,age))));
                return true;
            }
            if(firstBlackoutSeen143 || !MainsOff || !shopSwitch) return false;
            if(firstBlackoutDue143<0f)firstBlackoutDue143=now+2.55f;
            // Do not turn the warning into a random attack while the player is
            // in a menu, working, or standing outside. Resume when they can see it.
            ShadowArea area=StalkArea(player);
            if(now<firstBlackoutDue143 || !PlayerCanReact || SafeScareInProgress || HorrorSceneInProgress ||
                area==ShadowArea.Street || area==ShadowArea.Alley) return true;
            Vector3 forward=Vector3.ProjectOnPlane(roomCamera.transform.forward,Vector3.up);
            if(forward.sqrMagnitude<.01f)return true;
            forward.Normalize();
            bool found=false; Vector3 spot=Vector3.zero;
            // First prefer a known walkable location; then search clear sightlines
            // from the actual viewpoint, with room and obstacle checks.
            foreach(Vector3 p in StalkPoints)
            {
                float distance=Vector3.Distance(p,player);
                if(distance>=2.1f && distance<=4.2f && FirstBlackoutSpot143(p,player))
                {spot=p;found=true;break;}
            }
            if(!found)
            {
                foreach(float distance in new[]{3.35f,2.65f,2.15f})
                {
                    foreach(float angle in new[]{-18f,18f,0f,-30f,30f})
                    {
                        Vector3 candidate=player+Quaternion.AngleAxis(angle,Vector3.up)*forward*distance;
                        if(!FirstBlackoutSpot143(candidate,player))continue;
                        spot=candidate;found=true;break;
                    }
                    if(found)break;
                }
            }
            if(!found)return true;
            Vector3 away=(spot-player).normalized;
            Vector3 side=Vector3.Cross(Vector3.up,away);
            firstBlackoutEscape143=Vector3.zero;
            foreach(Vector3 direction in new[]{(side+away*.30f).normalized,(-side+away*.30f).normalized,away})
            {
                Vector3 destination=spot+direction*2.15f;
                if(StalkArea(destination)==area && CanTraverse(spot,destination))
                {firstBlackoutEscape143=destination-spot;break;}
            }
            firstBlackoutOrigin143=spot;
            firstBlackoutSeen143=firstBlackoutPlaying143=true;
            firstBlackoutStart143=now;
            firstBlackoutDue143=-1f;
            blackShape.transform.SetPositionAndRotation(spot,Quaternion.LookRotation(away));
            PoseShadowRig(shadowRig,"Idle",0f);
            blackShape.SetActive(true);
            shadowReveal=.50f;
            shadowSkinLighting.SetFloat("_Reveal",shadowReveal);
            shadowSkin.SetPropertyBlock(shadowSkinLighting);
            safeScareUntil=now+1.55f;
            StopShadowApproachLoop();
            return true;
        }

        private void UpdateBlackShape()
        {
            if (generatorSabotage) { StopShadowApproachLoop(); return; }
            // Stage is zero-based. The first four shifts need a genuine outage.
            // Switching the shop off becomes a trigger from the night-five warning.
            bool huntInDark = !mainsOn && (MainsOff || shift.Stage >= 4);
            if (!huntInDark && !(testMode && outdoorStalkerPreview))
            {
                firstBlackoutPlaying143=false;
                firstBlackoutDue143=-1f;
                StopShadowApproachLoop();
                if (blackShape.activeSelf || stalkState != StalkState.Hidden) StopBlackShape();
                return;
            }
            float now = Time.time;
            if (shift.Mode == TurnMode.Arrival || shift.Mode == TurnMode.Finished) return;
            Vector3 player = controller.transform.position;
            player.y = 0f;
            if(!outdoorStalkerPreview && UpdateFirstBlackout143(now,player))return;
            ShadowArea playerArea=StalkArea(player);
            if(!OutdoorAttacksAllowed && (playerArea==ShadowArea.Alley || playerArea==ShadowArea.Street))
            {
                if(blackShape.activeSelf || stalkState!=StalkState.Hidden)StopBlackShape();
                return;
            }
            if(now < shadowAppearsAt || now < shadowCooldownUntil)return;
            if (stalkState == StalkState.Hidden)
            {
                if (!PlayerCanReact || HorrorSceneInProgress || SafeScareInProgress) return;
                StopShadowApproachLoop();
                TryPlaceStalker(now, player);
                return;
            }

            Transform actor = blackShape.transform;
            Vector3 at = actor.position;
            bool seen = StalkerVisible(at);
            if (stalkState == StalkState.Closing && seen)
            {
                // One roll on discovery, never a new random roll every frame.
                if (PlayerCanReact && now >= nextShadowHit && InPounceRange(at) && Random.value < .80f)
                {
                    BeginShadowLeap(now, isTest: false);
                    return;
                }
                StopShadowApproachLoop();
                stalkState = StalkState.Escaping;
                fleeStartedAt = now;
                lookBackAt = -1f;
                lastSpottedAt = at;
                walkedSinceSpotted = 0f;
                hiddenSince = -1f;
                darkExposure = 0f;
                nextPlanAt = 0f;
            }
            bool fleeing = stalkState == StalkState.Escaping;
            if (fleeing)
            {
                if (TryShadowLookBack(now, at, player, seen)) return;
                if (seen) hiddenSince = -1f;
                else if (hiddenSince < 0f) hiddenSince = now;
                bool enteredAnotherRoom = StalkArea(at) != StalkArea(lastSpottedAt);
                bool cover = enteredAnotherRoom && BehindOpaqueCover(at);
                if (hiddenSince >= 0f && now - hiddenSince > .65f && walkedSinceSpotted > 2.2f &&
                    (cover || (walkedSinceSpotted > 5.5f && BehindOpaqueCover(at))))
                {
                    if (testMode && outdoorStalkerPreview) { StopBlackShape(); return; }
                    if (StalkArea(at) == ShadowArea.Stockroom && stockroomDoorOpen && !theftAttempted)
                    {
                        theftAttempted = true;
                        string loss = LoseReserveMedicine(Random.Range(1,3));
                        if (loss != null)
                        {
                            stockNotice = "Stockroom loss · " + loss;
                            shift.RecordIncident("Stockroom theft during the blackout: " + loss + ".");
                            stockroomTheftAudio.PlayOneShot(shuffledCartons, .73f);
                        }
                    }
                    blackShape.SetActive(false);
                    StopShadowApproachLoop();
                    stalkState = StalkState.Hidden;
                    shadowAppearsAt = now + Random.Range(9f,16f);
                    stalkingCycle++;
                    return;
                }
            }

            if (!fleeing && !seen && now >= nextPlanAt && Vector3.Distance(at,steerTo) < .16f &&
                !CanTraverse(at,player) && Vector3.Distance(at,player)>3.2f)
            {
                if (hiddenSince < 0f) hiddenSince = now;
                if (now-hiddenSince > 4f)
                {
                    blackShape.SetActive(false);
                    StopShadowApproachLoop();
                    stalkState = StalkState.Hidden;
                    shadowAppearsAt = now + 5.5f;
                    return;
                }
            }
            else if (!fleeing && Vector3.Distance(at,steerTo) >= .16f) hiddenSince = -1f;
            bool canAct = PlayerCanReact;
            Vector3 delta = player - at;
            bool shelter = StalkArea(player) == ShadowArea.Street &&
                Vector3.Distance(player, Vector3.ProjectOnPlane(StreetLampPool,Vector3.up)) < 1.85f;
            bool ready = !fleeing && canAct && !shelter && now >= nextShadowHit && InPounceRange(at);
            darkExposure = ready ? darkExposure + Time.deltaTime : 0f;
            if (darkExposure >= Mathf.Max(1.0f, 2.0f - .15f * UnprocessedBodyCount)) { BeginShadowLeap(now, isTest: false); return; }

            if (now >= nextPlanAt)
            {
                nextPlanAt = now + (fleeing ? .20f : .45f);
                Vector3 approach = player - (player-at).normalized * .76f;
                if (fleeing && testMode && outdoorStalkerPreview)
                    steerTo = new Vector3(-9f, 0f, 10.61f);
                else
                    steerTo = !fleeing && CanTraverse(at,approach) ? approach : PlanStalkStep(at,player,fleeing);
            }
            float speed = fleeing ? 5.4f : canAct && !shelter && delta.magnitude > .90f ? .82f * (1f + .15f * Mathf.Min(4, UnprocessedBodyCount)) : 0f;
            Vector3 next = Vector3.MoveTowards(at,steerTo,speed * Time.deltaTime);
            float travel = Vector3.Distance(at,next);
            if (!CanTraverse(at,next)) { nextPlanAt = Mathf.Min(nextPlanAt, now + .15f); travel = 0f; }
            if (travel > .0001f)
            {
                actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(at-next), (fleeing ? 670f : 215f) * Time.deltaTime);
                actor.position = next;
                if (fleeing) walkedSinceSpotted += travel;
            }
            float distanceToPlayer = Vector3.Distance(actor.position, player);
            float closeness = Mathf.Clamp01(Mathf.InverseLerp(ShadowBreathRange, .78f, distanceToPlayer));
            bool breath = stalkState == StalkState.Closing && canAct && !shelter && !seen && closeness > 0f && InPounceRange(actor.position);
            UpdateShadowApproachLoop(actor.position, breath, closeness);
            shadowArea = StalkArea(actor.position);
            bool narrow = Mathf.Abs(next.z - StockroomFront) < .68f && Mathf.Abs(next.x-.85f)<.8f ||
                next.x > 3.20f && Mathf.Abs(next.z - .37f) < .75f ||
                Mathf.Abs(next.z - 4.66f) < .75f && Mathf.Abs(next.x+.90f)<1f ||
                Mathf.Abs(next.x - DisposalWallX) < .70f && Mathf.Abs(next.z-DisposalDoorZ)<.8f;
            string clip = travel <= .0001f ? "Idle" : narrow ? "DoorWalk" : fleeing ? "EscapeRun" : "Walk";
            // Carry normalized gait phase through doorways and speed changes.
            float duration = shadowClips[clip].Duration;
            int previousPlant = Mathf.FloorToInt(stalkPoseTime * 2f);
            if (travel > .0001f) stalkPoseTime += travel / (fleeing && !narrow ? 2.15f : 1.16f);
            bool planted = Mathf.FloorToInt(stalkPoseTime * 2f) != previousPlant;
            stalkPoseTime = Mathf.Repeat(stalkPoseTime, 1f);
            BlendStalkPose(clip,clip == "Idle" ? now : stalkPoseTime * duration,now);
            if (planted && sound)
            {
                var foot = ShadowBone(shadowRig, stalkPoseTime < .5f ? "Foot.L" : "Foot.R");
                shadowFootsteps.transform.position = foot.position;
                AudioClip step91 = NextRecordedStep();
                if (step91 != null) shadowFootsteps.PlayOneShot(step91, fleeing ? .40f : .26f);
            }
            LightBlackShape(seen && lampOn ? .75f : 0f);
        }

        // A hidden spawn must be able to enter the player's room. Passage doors can open during
        // escape, but a stalking actor cannot repeatedly spawn behind a locked reserve door.
        private bool ConnectedForStalking(ShadowArea a, ShadowArea b)
        {
            if (a == b) return true;
            if (a == ShadowArea.Disposal || b == ShadowArea.Disposal)
            {
                if (!disposalDoorOpen || disposalDoorAngle < 65f) return false;
                if (a == ShadowArea.Disposal) a = ShadowArea.Staff;
                if (b == ShadowArea.Disposal) b = ShadowArea.Staff;
            }
            if (a == b) return true;
            if (a == ShadowArea.Stockroom || b == ShadowArea.Stockroom)
            {
                if (!stockroomDoorOpen || stockroomDoorAngle < 65f) return false;
                if (a == ShadowArea.Stockroom) a = ShadowArea.Staff;
                if (b == ShadowArea.Stockroom) b = ShadowArea.Staff;
            }
            if (a == b) return true;
            if (a == ShadowArea.Staff || b == ShadowArea.Staff)
            {
                if (!staff.OpenForPassage) return false;
                if (a == ShadowArea.Staff) a = ShadowArea.Shop;
                if (b == ShadowArea.Staff) b = ShadowArea.Shop;
            }
            return a == b || a != ShadowArea.Shop && b != ShadowArea.Shop || frontDoor.OpenForPassage;
        }

        private void TryPlaceStalker(float now, Vector3 player)
        {
            shadowAppearsAt = now + .80f;
            ShadowArea playerArea = StalkArea(player);
            if (playerArea == ShadowArea.Stockroom && !stockroomDoorOpen) return;
            int candidate = -1;
            float best = float.MaxValue;
            float distanceWanted = Mathf.Max(3.25f, 6.3f - stalkingCycle * .8f);
            for (int i = 0; i < StalkPoints.Length; i++)
            {
                Vector3 p = StalkPoints[i];
                ShadowArea spawnArea143=StalkArea(p);
                if(!OutdoorAttacksAllowed && (spawnArea143==ShadowArea.Street || spawnArea143==ShadowArea.Alley))continue;
                float distance = Vector3.Distance(p,player);
                if (distance < 2.9f || distance > 13f || StalkerVisible(p)) continue;
                if (Physics.CheckCapsule(p+Vector3.up*.39f,p+Vector3.up*1.74f,.27f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (!ConnectedForStalking(StalkArea(p), playerArea)) continue;
                float score = Mathf.Abs(distance-distanceWanted) + (StalkArea(player)==StalkArea(p) ? 0f : 3.5f);
                if (score < best) { best=score; candidate=i; }
            }
            if (candidate < 0) return;
            Vector3 feet = StalkPoints[candidate];
            blackShape.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(feet-player));
            PoseShadowRig(shadowRig,"Idle",0f);
            blackShape.SetActive(true);
            shadowArea = StalkArea(feet);
            stalkState = StalkState.Closing;
            locomotionClip = "Idle";
            poseBlendAt = now - 1f;
            nextPlanAt = shadowAppearsAt = now;
            hiddenSince = -1f;
            darkExposure = stalkPoseTime = 0f;
        }

        private static bool EscapePassesPlayer(Vector3 from, Vector3 to, Vector3 player)
        {
            Vector3 segment = to - from;
            if (segment.sqrMagnitude < .001f) return false;
            float t = Mathf.Clamp01(Vector3.Dot(player - from, segment) / segment.sqrMagnitude);
            return t > .01f && (from + segment * t - player).sqrMagnitude < .68f * .68f;
        }

        private static bool PortalPair(int from,int to,int a,int b) => from==a && to==b || from==b && to==a;
        private static int EscapePortal(int from,int to)
        {
            if (PortalPair(from,to,StaffInner,StaffOuter)) return 1;
            if (PortalPair(from,to,ShopInner,ShopOuter)) return 2;
            if (PortalPair(from,to,ReserveInner,ReserveOuter)) return 3;
            if (PortalPair(from,to,DisposalInner,DisposalOuter)) return 4;
            return 0;
        }
        private void OpenEscapePortal(int portal)
        {
            if (portal == 2 && shift.Mode == TurnMode.Closing) return;
            Closure door = portal==1 ? staff : portal==2 ? frontDoor : null;
            if (door!=null)
            {
                if (!door.Open || door.Locked) { door.Locked=false; door.Open=true; door.UseUntil=Time.time+.29f; }
            }
            else if (portal==3 && !stockroomDoorOpen) UseStockroomDoor();
            else if (portal==4 && !disposalDoorOpen) UseDisposalDoor();
        }

        // Dijkstra on the small room layout. Prefer accessible cover in another room.
        // If every door is shut, the best reachable local cover is an intentional fallback.
        private Vector3 PlanStalkStep(Vector3 at, Vector3 player, bool flee)
        {
            int best = -1;
            float bestScore = float.NegativeInfinity;
            for (int i=0;i<StalkPoints.Length;i++)
            {
                float distance=Vector3.Distance(at,StalkPoints[i]);
                pathCosts[i] = distance < 8f && (!flee || !EscapePassesPlayer(at,StalkPoints[i],player)) && CanTraverse(at,StalkPoints[i]) ? distance : float.PositiveInfinity;
                firstSteps[i]=i;
                settled[i]=false;
            }
            for (int pass=0;pass<StalkPoints.Length;pass++)
            {
                int i=-1;
                float cost=float.PositiveInfinity;
                for (int j=0;j<StalkPoints.Length;j++)
                    if (!settled[j] && pathCosts[j]<cost) { cost=pathCosts[j]; i=j; }
                if (i<0) break;
                settled[i]=true;
                Vector3 p=StalkPoints[i];
                float distance=Vector3.Distance(p,player);
                float score = flee ? Mathf.Min(distance,10f) - cost*.33f +
                    (BehindOpaqueCover(p) ? 11f : 0f) + (StalkerVisible(p) ? 0f : 3f) +
                    (StalkArea(p)!=StalkArea(lastSpottedAt) ? 23f : 0f) :
                    -distance - cost*.12f + (CanTraverse(p,player) ? 4f : 0f);
                if (flee && Vector3.Distance(p,lastSpottedAt)<1f) score-=18f;
                if (score>bestScore) { bestScore=score; best=i; }
                for (int j=0;j<StalkPoints.Length;j++)
                {
                    float edge=Vector3.Distance(p,StalkPoints[j]);
                    if (settled[j] || edge>7.5f || cost+edge>=pathCosts[j]) continue;
                    if (flee && EscapePassesPlayer(p,StalkPoints[j],player)) continue;
                    int portal = flee ? EscapePortal(i,j) : 0;
                    if (portal == 2 && shift.Mode == TurnMode.Closing && !frontDoor.OpenForPassage) continue;
                    if (portal == 0 && !CanTraverse(p,StalkPoints[j])) continue;
                    pathCosts[j]=cost+edge;
                    firstSteps[j]=cost<.12f ? j : firstSteps[i];
                }
            }
            if (best<0) return at;
            int stepIndex = firstSteps[best];
            if (flee)
                for (int i=0;i<StalkPoints.Length;i++)
                {
                    int portal = EscapePortal(i,stepIndex);
                    if (portal != 0 && Vector3.Distance(at,StalkPoints[i]) < .46f)
                        OpenEscapePortal(portal);
                }
            return StalkPoints[stepIndex];
        }

        private void BlendStalkPose(string clip,float sample,float now)
        {
            if (poseFrom == null)
            {
                poseFrom=new Vector3[shadowRig.Length];
                rotationFrom=new Quaternion[shadowRig.Length];
            }
            if (clip!=locomotionClip)
            {
                for (int i=0;i<shadowRig.Length;i++)
                {
                    poseFrom[i]=shadowRig[i].localPosition;
                    rotationFrom[i]=shadowRig[i].localRotation;
                }
                poseBlendAt=now;
                locomotionClip=clip;
            }
            PoseShadowRig(shadowRig,clip,sample);
            float weight=Mathf.SmoothStep(0f,1f,(now-poseBlendAt)/.19f);
            if (weight>=1f) return;
            for (int i=0;i<shadowRig.Length;i++)
            {
                shadowRig[i].localPosition=Vector3.Lerp(poseFrom[i],shadowRig[i].localPosition,weight);
                shadowRig[i].localRotation=Quaternion.Slerp(rotationFrom[i],shadowRig[i].localRotation,weight);
            }
        }
    }
}
