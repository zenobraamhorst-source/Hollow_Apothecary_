using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private readonly List<QuietScare> possibleScares = new List<QuietScare>(8);
        private readonly HashSet<QuietScare> playedScares = new HashSet<QuietScare>();
        private readonly float[] testTaps = new float[3], echoBeats = new float[3];
        private int tapCount, echoCount, echoIndex, safeScaresThisShift;
        private float tryScareAt, windowEchoAt, echoDue, safeScareUntil, eyeCueUntil, eyeFlashAt;
        private AudioSource safeScareAudio;
        private AudioClip starterGhost, pipeTick;
        private readonly AudioClip[] recordedSteps = new AudioClip[8];
        private int stepCursor;

        private AudioClip NextRecordedStep()
        {
            AudioClip clip = recordedSteps[stepCursor];
            stepCursor = (stepCursor + 1) % recordedSteps.Length;
            return clip;
        }
        private Transform whiteEyes, doorShadow;
        private GameObject windowPresence;
        private bool testWindowRetaliation147;
        private SkinnedMeshRenderer presenceSkin;
        private Transform presenceHead;
        private MaterialPropertyBlock presenceLighting;
        private float windowKnockAt;
        private const float WindowPresenceLength = 2.65f, WindowCopyLength148=2.25f;
        private Material doorShadowMaterial148;
        private float doorShadowAt148;
        private Vector3 quietHidden148,quietVisible148,quietExit148;
        private Quaternion quietFacing148;
        private float quietLength148;
        private Vector3 eyesAnchor, movingFrom;
        private float movingSince, movementStoppedAt, nextPlayerStep;
        private bool eyesUsed, eyeCue, wasMoving;
        private float eyeVisibleFor;
        private QuietScare activeScare;

        private static readonly Vector3 WindowEyes = new Vector3(5.012f, 1.73f, -2.62f);
        private static readonly Vector3 StreetWindowEyes = new Vector3(1.33f, 1.72f, 5.02f);
        private static readonly Vector3 GutterEyes = new Vector3(5.82f, 1.72f, 5.32f);
        private static readonly Vector3 ForestEyes = new Vector3(9.89f, 2.18f, ForestEdge + 1.67f);
        private static readonly Vector3 GeneratorEyes = new Vector3(5.85f, 1.50f, -4.05f);

        private bool SafeScareInProgress => windowEchoAt >= 0f || Time.time < safeScareUntil;

        private void BuildScareDirector()
        {
            whiteEyes = BuildSchimGlimpse("Schim glimpse in the dark");

            BuildWindowPresence();
            doorShadow = Node("Passing shadow under the stockroom door", room.transform, Vector3.zero).transform;
            Shader shadowShader=Resources.Load<Shader>("SchimFloorShadow148");
            if(shadowShader!=null)
            {
                doorShadowMaterial148=new Material(shadowShader);
                runtimeAssets.Add(doorShadowMaterial148);
                var mesh=new Mesh{name="Diffuse shadow across the threshold",
                    vertices=new[]{new Vector3(-.42f,0,0),new Vector3(.42f,0,0),new Vector3(.42f,0,.79f),new Vector3(-.42f,0,.79f)},
                    uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)},
                    triangles=new[]{0,2,1,0,3,2}};
                mesh.RecalculateNormals();
                runtimeAssets.Add(mesh);
                AttachMesh(doorShadow.gameObject,mesh,doorShadowMaterial148);
                doorShadow.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
            doorShadow.gameObject.SetActive(false);
        }

        private void BuildWindowPresence()
        {
            windowPresence = Instantiate(blackShape, room.transform);
            windowPresence.name = "The Black Shape — beyond fixed glass";
            presenceSkin = windowPresence.GetComponent<SkinnedMeshRenderer>();
            presenceHead = ShadowBone(presenceSkin.bones, "Head");
            presenceLighting = new MaterialPropertyBlock();
            windowPresence.SetActive(false);
        }

        private bool WindowScare => activeScare == QuietScare.EyesAtWindow || activeScare == QuietScare.EyesAtStreetWindow;

        private Transform BuildSchimGlimpse(string title)
        {
            Transform anchor = Node(title, room.transform, Vector3.zero).transform;
            GameObject actor = Instantiate(blackShape, anchor);
            actor.name = "Schim glimpse";
            actor.SetActive(true);
            anchor.gameObject.SetActive(false);
            return anchor;
        }

        private void SetupScareAudio()
        {
            safeScareAudio = AudioAt(room.transform, "Harmless disturbances", Vector3.zero, true);
            safeScareAudio.minDistance = 1.4f;
            safeScareAudio.maxDistance = 14f;
            safeScareAudio.rolloffMode = AudioRolloffMode.Linear;
            AudioClip fallbackStep = null;
            for (int i = 0; i < recordedSteps.Length; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>("Effects/HA79/Step" + (i + 1));
                if (clip == null)
                {
                    if (fallbackStep == null) fallbackStep = Sound("Heel strike on tile", 66, 156, .29f, 19f);
                    clip = fallbackStep;
                }
                recordedSteps[i] = clip;
            }
            starterGhost = Sound("Two metallic starter clicks", 53, 166, .54f, 16f, true);
            pipeTick = Sound("Tap from inside the downpipe", 257, 630, .23f, 22f);
        }

        private void ResetScareDirector()
        {
            testWindowRetaliation147=false;
            playedScares.Clear();
            eyeVisibleFor = 0f;
            safeScaresThisShift = tapCount = echoCount = echoIndex = 0;
            tryScareAt = Time.time + Random.Range(12f, 23f);
            windowEchoAt = echoDue = eyeFlashAt = movementStoppedAt = -1f;
            movingSince = -1f;
            nextPlayerStep = Time.time + .49f;
            safeScareUntil = 0f;
            eyesUsed = eyeCue = wasMoving = false;
            windowPresence.SetActive(false);
            whiteEyes.gameObject.SetActive(false);
            doorShadow.gameObject.SetActive(false);
            safeScareAudio.Stop();
        }

        private void RecordHearingTap(float now)
        {
            if (tapCount > 0 && now - testTaps[tapCount - 1] > 4f) tapCount = 0;
            if (tapCount == testTaps.Length)
            {
                testTaps[0] = testTaps[1];
                testTaps[1] = testTaps[2];
                tapCount--;
            }
            testTaps[tapCount++] = now;
        }

        private void OnVisitorResolved(Visit leaving)
        {
            if (leaving.Examination == Exam.Hearing && tapCount >= 2 && echoDue < 0f &&
                !playedScares.Contains(QuietScare.HearingEcho))
            {
                echoCount = tapCount;
                for (int i = 0; i < echoCount; i++) echoBeats[i] = testTaps[i] - testTaps[0];
                echoDue = Time.time + Random.Range(2.4f, 8.5f);
            }
            tapCount = 0;
        }

        private void UpdateScareDirector()
        {
            float now = Time.time;
            Vector3 at = controller.transform.position;
            Vector3 eye = roomCamera.transform.position;
            TrackWalking(at, now);
            if (eyeCue || windowPresence.activeSelf || whiteEyes.gameObject.activeSelf)
                AnimateEyeCue(eye, now);
            if (doorShadow.gameObject.activeSelf)
            {
                if (now >= safeScareUntil || stockroomDoorOpen) doorShadow.gameObject.SetActive(false);
                else
                {
                    float age=now-doorShadowAt148;
                    doorShadow.position=new Vector3(Mathf.Lerp(.28f,1.44f,PaneEase(0f,1.1f,age)),.022f,StockroomFront+.06f);
                    if(doorShadowMaterial148!=null)
                        doorShadowMaterial148.SetFloat("_Opacity",.52f*PaneEase(0f,.26f,age)*(1f-PaneEase(.79f,1.1f,age)));
                }
            }

            if (windowEchoAt >= 0f)
            {
                if (echoIndex < echoCount && now >= windowEchoAt + echoBeats[echoIndex])
                {
                    PlaySafeSound(WorkroomTap, glassOne, .70f);
                    echoIndex++;
                }
                if (echoIndex == echoCount && now > windowEchoAt + echoBeats[echoCount - 1] + .55f) windowEchoAt = -1f;
                return;
            }

            if (screen != ScreenAt.None && screen != ScreenAt.Dialogue || shift.Mode == TurnMode.Arrival ||
                shift.Mode == TurnMode.Closing || shift.Mode == TurnMode.Finished || counterGlimpseActive || hatchScareActive ||
                SafeScareInProgress || HorrorSceneInProgress || ListeningTestActive) return;

            // The echo copies the actual timing of the taps. It waits during a power trip or another scene.
            if (!MainsOff && echoDue >= 0f && now >= echoDue && InBooth && AtInsideWorkroom(at) &&
                screen == ScreenAt.None)
            {
                echoDue = -1f;
                playedScares.Add(QuietScare.HearingEcho);
                windowEchoAt = now;
                echoIndex = 0;
                DelayDisturbances(now);
                return;
            }
            bool followingStep = movementStoppedAt >= 0f && now - movementStoppedAt >= .22f &&
                now - movementStoppedAt < .45f && !wasMoving;
            if (now < tryScareAt || safeScaresThisShift >= 3 || (!followingStep && now < quietScareAfter)) return;

            possibleScares.Clear();
            bool alley = at.x > WorkroomWall + .28f && at.z > -5.05f && at.z < 4.65f;
            if (MainsOff)
            {
                if (darkExposure > 1.1f) return;
                if (carryingFuel && alley && at.z < -.48f)
                {
                    Consider(QuietScare.AlleyStarter);
                    if (at.z < -1.35f && lampOn) ConsiderEye(QuietScare.EyesBehindGenerator, GeneratorEyes, 4.35f);
                }
            }
            else if (screen == ScreenAt.None)
            {
                if (AtInsideWorkroom(at))
                {
                    if (followingStep && !visitor.activeSelf) Consider(QuietScare.ExtraFootstep);
                    if (!stockroomDoorOpen && at.z >= StockroomFront && at.z < -2.80f && Mathf.Abs(at.x - .86f) < 1.13f &&
                        Framed(new Vector3(.86f, .04f, StockroomFront + .15f), .04f)) Consider(QuietScare.StockroomShadow);
                    if (lampOn && Vector3.Distance(at, WorkroomTap) < 4.3f && at.z < -.85f)
                        ConsiderEye(QuietScare.EyesAtWindow, WindowEyes, 4.5f, false);
                }
                if (lampOn && at.z > .66f && at.z < 4.53f)
                    ConsiderEye(QuietScare.EyesAtStreetWindow, StreetWindowEyes, 4.6f, false);
                if (alley && lampOn && at.z < 1f) ConsiderEye(QuietScare.EyesByGutter, GutterEyes, 5.3f, false);
                if (at.z > 5.1f && at.z < ForestEdge - .28f && lampOn)
                    ConsiderEye(QuietScare.EyesInTrees, ForestEyes, 8.8f);
            }
            else if (screen == ScreenAt.Dialogue && !examRunning && VisitorReachable && dialogueView > .63f &&
                Time.time > dialogueStarted + 1.3f && shift.Completed > 0)
                ConsiderEye(QuietScare.EyesBehindVisitor, BehindVisitorEyes(), 3f);

            if (possibleScares.Count == 0)
            {
                tryScareAt = now + .19f;
                return;
            }
            if (Random.value < .29f)
            {
                tryScareAt = now + Random.Range(3.2f, 7.7f);
                return;
            }
            StartSafeScare(possibleScares[Random.Range(0, possibleScares.Count)], now, at);
        }

        private static bool AtInsideWorkroom(Vector3 at) => Mathf.Abs(at.x) < 4.44f && at.z < .22f && at.z > StockroomFront;

        private void TrackWalking(Vector3 at, float now)
        {
            Vector3 delta = at - movingFrom;
            bool walking = new Vector2(delta.x, delta.z).sqrMagnitude > Mathf.Pow(.45f * Time.deltaTime, 2f);
            movingFrom = at;
            if (walking && !wasMoving)
            {
                movingSince = now;
                nextPlayerStep = now + .25f;
            }
            if (walking && now >= nextPlayerStep && screen == ScreenAt.None)
            {
                effects.PlayOneShot(NextRecordedStep(), at.z > 4.70f || at.x > WorkroomWall ? .12f : .17f);
                nextPlayerStep = now + (Input.GetMouseButton(1) ? .56f : .43f);
            }
            if (!walking && wasMoving && now - movingSince > 1.06f) movementStoppedAt = now;
            wasMoving = walking;
        }

        private void Consider(QuietScare scare)
        {
            if (!playedScares.Contains(scare)) possibleScares.Add(scare);
        }

        private void ConsiderEye(QuietScare scare, Vector3 anchor, float distance, bool needsView = true)
        {
            if (eyesUsed || Vector3.Distance(roomCamera.transform.position, anchor) > distance ||
                (needsView && !Framed(anchor, .13f))) return;
            Consider(scare);
        }

        private bool Framed(Vector3 anchor, float border)
        {
            Vector3 vp = roomCamera.WorldToViewportPoint(anchor);
            return vp.z > .10f && vp.x > border && vp.x < 1f - border && vp.y > border && vp.y < 1f - border;
        }

        private Vector3 BehindVisitorEyes()
        {
            Vector3 eye=roomCamera.transform.position;
            Vector3 away=Vector3.ProjectOnPlane(VisitorAtDesk-eye,Vector3.up).normalized;
            Vector3 across=Vector3.ProjectOnPlane(roomCamera.transform.right,Vector3.up).normalized;
            float side=eye.x<VisitorAtDesk.x?1f:-1f;
            return VisitorAtDesk+away*.93f+across*(side*.55f)+Vector3.up*1.80f;
        }

        private void StartSafeScare(QuietScare scare, float now, Vector3 player)
        {
            activeScare = scare;
            if (scare < QuietScare.EyesAtWindow)
            {
                playedScares.Add(scare);
                safeScaresThisShift++;
            }
            DelayDisturbances(now);
            switch (scare)
            {
                case QuietScare.ExtraFootstep:
                    safeScareUntil = now + .39f;
                    Vector3 behind = Vector3.ProjectOnPlane(roomCamera.transform.forward, Vector3.up).normalized;
                    PlaySafeSound(player - 1.24f * behind + Vector3.up * .11f, NextRecordedStep(), .73f);
                    return;
                case QuietScare.StockroomShadow:
                    safeScareUntil = now + 1.1f;
                    doorShadowAt148=now;
                    if(doorShadowMaterial148!=null)doorShadowMaterial148.SetFloat("_Opacity",0f);
                    doorShadow.position = new Vector3(.28f, .022f, StockroomFront + .06f);
                    doorShadow.gameObject.SetActive(true);
                    PlaySafeSound(StockroomSound, NextRecordedStep(), .54f);
                    return;
                case QuietScare.AlleyStarter:
                    safeScareUntil = now + .54f;
                    PlaySafeSound(GeneratorSite + Vector3.up * .39f, starterGhost, .80f);
                    return;
                case QuietScare.EyesAtWindow:
                    eyesAnchor = WindowEyes;

                    PlaySafeSound(WorkroomTap, glassOne, .75f);
                    break;
                case QuietScare.EyesAtStreetWindow:
                    eyesAnchor = StreetWindowEyes;

                    PlaySafeSound(eyesAnchor, glassTwo, .65f);
                    break;
                case QuietScare.EyesByGutter:
                    eyesAnchor = GutterEyes;

                    PlaySafeSound(eyesAnchor, pipeTick, .65f);
                    break;
                case QuietScare.EyesInTrees:
                    eyesAnchor = ForestEyes;

                    break;
                case QuietScare.EyesBehindGenerator:
                    eyesAnchor = GeneratorEyes;

                    PlaySafeSound(eyesAnchor, pipeTick, .60f);
                    break;
                case QuietScare.EyesBehindVisitor:
                    eyesAnchor = BehindVisitorEyes();

                    break;
            }
            if (WindowScare) whiteEyes.gameObject.SetActive(false);
            eyeCue = true;
            windowKnockAt = now;
            eyeFlashAt = -1f;
            eyeCueUntil = now + 5.3f;
            safeScareUntil = eyeCueUntil;
            eyeVisibleFor = 0f;
        }

        private void AnimateEyeCue(Vector3 eye,float now)
        {
            if(eyeCue&&(now>eyeCueUntil||(activeScare==QuietScare.EyesBehindVisitor&&
                (screen!=ScreenAt.Dialogue||!VisitorReachable))))
            {eyeCue=false;safeScareUntil=now;}
            bool flashlightCatches=lampOn&&Vector3.Dot(roomCamera.transform.forward,(eyesAnchor-eye).normalized)>.90f;
            if(eyeCue&&(!WindowScare||now>=windowKnockAt+.24f)&&
                (flashlightCatches||WindowScare||activeScare==QuietScare.EyesBehindVisitor)&&
                Framed(eyesAnchor,.055f)&&
                (activeScare==QuietScare.EyesInTrees||activeScare==QuietScare.EyesBehindVisitor||
                    ClearScareSight(eye,eyesAnchor,true)||testMode))
            {
                eyeFlashAt=now;eyeCue=false;
                if(WindowScare)
                {
                    safeScareUntil=now+WindowPresenceLength;
                    PoseAtPane(windowPresence.transform,presenceSkin.bones,presenceHead,eyesAnchor,
                        activeScare==QuietScare.EyesAtWindow,false,0f);
                    QuietSchimLight148(presenceSkin,presenceLighting,.36f,.04f);
                    windowPresence.SetActive(true);
                }
                else
                {
                    PrepareQuietCue148(eye);
                    safeScareUntil=now+quietLength148;
                    AnimateQuietCue148(0f);
                    whiteEyes.gameObject.SetActive(true);
                }
            }
            if(eyeFlashAt<0f)return;
            float age=now-eyeFlashAt;
            if(WindowScare){AnimateWindowPresence(age);return;}
            AnimateQuietCue148(age);
        }

        private void PrepareQuietCue148(Vector3 eye)
        {
            quietLength148=1.94f;
            if(activeScare==QuietScare.EyesBehindVisitor)
            {
                quietVisible148=new Vector3(eyesAnchor.x,0f,eyesAnchor.z);
                Vector3 away=Vector3.ProjectOnPlane(VisitorAtDesk-eye,Vector3.up).normalized;
                quietHidden148=VisitorAtDesk+away*.93f;
                quietExit148=quietHidden148+away*.18f;
            }
            else if(activeScare==QuietScare.EyesInTrees)
            {
                quietHidden148=new Vector3(9.89f,0f,ForestEdge+1.67f);
                quietVisible148=quietHidden148+Vector3.back*.12f;
                quietExit148=quietHidden148+new Vector3(.28f,0f,1.45f);
                quietLength148=2.2f;
            }
            else if(activeScare==QuietScare.EyesBehindGenerator)
            {
                quietHidden148=new Vector3(6.42f,0f,-4.51f);
                quietVisible148=new Vector3(5.78f,0f,-4.30f);
                quietExit148=quietHidden148;
            }
            else
            {
                quietHidden148=new Vector3(3.55f,0f,5.86f);
                quietVisible148=new Vector3(5.82f,0f,5.44f);
                quietExit148=quietHidden148;
                quietLength148=2.60f;
            }
            Vector3 awayFromEye=Vector3.ProjectOnPlane(quietVisible148-eye,Vector3.up);
            quietFacing148=Quaternion.LookRotation(awayFromEye.sqrMagnitude>.001f?awayFromEye:Vector3.forward);
        }

        private void AnimateQuietCue148(float age)
        {
            Transform actor=whiteEyes.GetChild(0);
            var skin=actor.GetComponent<SkinnedMeshRenderer>();
            if(age>=quietLength148)
            {
                whiteEyes.gameObject.SetActive(false);eyeFlashAt=-1f;
                return;
            }
            float approach=PaneEase(0f,.70f,age);
            float withdraw=PaneEase(1.02f,quietLength148,age);
            float peek=approach*(1f-withdraw);
            Vector3 at=Vector3.Lerp(Vector3.Lerp(quietHidden148,quietVisible148,approach),quietExit148,withdraw);
            float low=.86f;
            float high=activeScare==QuietScare.EyesInTrees?.02f:
                activeScare==QuietScare.EyesBehindGenerator?.36f:.25f;
            actor.SetPositionAndRotation(at,quietFacing148);
            if(activeScare==QuietScare.EyesByGutter)
            {
                float arrive=PaneEase(0f,.92f,age),depart=PaneEase(1.43f,quietLength148,age);
                Vector3 corner=new Vector3(5.82f,0,5.86f);
                at=age<.76f?Vector3.Lerp(quietHidden148,corner,PaneEase(0f,.76f,age)):
                    age<1.43f?Vector3.Lerp(corner,quietVisible148,PaneEase(.76f,.99f,age)):
                    age<1.71f?Vector3.Lerp(quietVisible148,corner,PaneEase(1.43f,1.71f,age)):
                    Vector3.Lerp(corner,quietExit148,PaneEase(1.71f,quietLength148,age));
                float motion=age<.76f?PaneEase(0f,.76f,age):depart;
                Quaternion face=Quaternion.Slerp(Quaternion.LookRotation(Vector3.left),quietFacing148,PaneEase(.63f,1.0f,age));
                face=Quaternion.Slerp(face,Quaternion.LookRotation(Vector3.right),PaneEase(1.36f,1.71f,age));
                actor.SetPositionAndRotation(at,face);
                float walking=1f-PaneEase(.63f,1.0f,age)*(1f-PaneEase(1.36f,1.71f,age));
                BlendShadowRig134(skin.bones,"WindowPeek",.36f,"LowEscape",
                    motion*2.35f/1.58f*shadowClips["LowEscape"].Duration,walking,false);
                SchimGlance148(skin.bones,actor,.8f*(1f-walking));
                peek=arrive*(1f-depart);
            }
            else
            {
                if(activeScare==QuietScare.EyesBehindGenerator)
                {
                    // Move behind the housing while folded low; don't pass
                    // through its side panel on a diagonal.
                    float sideStep=PaneEase(0f,.45f,age)*(1f-PaneEase(1.37f,quietLength148,age));
                    peek=PaneEase(.35f,.83f,age)*(1f-PaneEase(1.05f,1.40f,age));
                    at=Vector3.Lerp(quietHidden148,new Vector3(quietVisible148.x,0f,quietHidden148.z),sideStep);
                    at.z=Mathf.Lerp(at.z,quietVisible148.z,peek);
                    actor.position=at;
                }
                PoseTuckedPeek148(actor,skin,age,Mathf.Lerp(low,high,peek),-9f*peek,peek);
            }
            // The dark skin supplements actual cover; opacity is never switched or dissolved.
            QuietSchimLight148(skin,presenceLighting,Mathf.Lerp(.16f,.46f,peek),.08f*peek);
            if(!eyesUsed&&age>.53f&&age<1.48f&&
                Framed(ShadowFacePoint(skin.bones[shadowAimIndex]),.03f))
            {
                eyesUsed=true;playedScares.Add(activeScare);safeScaresThisShift++;
            }
        }

        private static float PaneEase(float start, float end, float age)
        {
            float t = Mathf.InverseLerp(start, end, age);
            return t*t*t*(t*(6f*t-15f)+10f);
        }

        // A brief look over the sill, a real knee bend, then a lateral getaway.
        // Ground height never follows the head anchor: the old descent put feet underground.
        private float PoseAtPane(Transform actor, Transform[] bones, Transform skull,
            Vector3 anchor, bool side, bool copy, float age)
        {
            Vector3 outward=side?Vector3.right:Vector3.forward;
            Vector3 across=side?Vector3.forward:Vector3.right;
            Vector3 middle=anchor;
            middle.y=0f;
            middle+=outward*((side?5.67f:5.82f)-Vector3.Dot(middle,outward));
            Quaternion look=Quaternion.Euler(0f,side?90f:0f,0f);
            if(copy)
            {
                float lift=PaneEase(0f,.65f,age);
                float turn=PaneEase(.88f,1.20f,age);
                float travel=2.85f*PaneEase(1.04f,2.25f,age);
                actor.SetPositionAndRotation(middle-across*travel+outward*(.10f*travel),
                    Quaternion.Slerp(look,Quaternion.LookRotation(across),turn));
                float run=PaneEase(.99f,1.25f,age);
                BlendShadowRig134(bones,"WindowPeek",.36f,"LowEscape",travel/1.58f*shadowClips["LowEscape"].Duration,run,false);
                TuckSchim148(actor,bones,Mathf.Lerp(.88f,.18f,lift)*(1f-run),(25f+34f*(1f-lift))*(1f-run));
                SchimGlance148(bones,actor,lift*(1f-turn));
                return lift*(1f-PaneEase(1.35f,2.25f,age));
            }
            float span=side?3.42f:3.98f;
            float approach=PaneEase(0f,.96f,age),turnAway=PaneEase(1.37f,1.70f,age);
            float leave=PaneEase(1.57f,WindowPresenceLength,age);
            float offset=span*(1f-approach+leave);
            Vector3 at=middle+across*offset+outward*(.12f*offset);
            Quaternion facing=Quaternion.Slerp(Quaternion.LookRotation(across),look,PaneEase(.66f,.98f,age));
            facing=Quaternion.Slerp(facing,Quaternion.LookRotation(-across),turnAway);
            actor.SetPositionAndRotation(at,facing);
            float peek=PaneEase(.59f,.98f,age)*(1f-PaneEase(1.40f,1.78f,age));
            float travelled=span*(approach+leave);
            BlendShadowRig134(bones,"LowEscape",travelled/1.58f*shadowClips["LowEscape"].Duration,
                "WindowPeek",.36f,peek,false);
            TuckSchim148(actor,bones,.20f*peek,18f*peek,-7f*peek);
            SchimGlance148(bones,actor,peek);
            return .25f+.75f*peek;
        }

        private void AnimateWindowPresence(float age)
        {
            if (age >= WindowPresenceLength)
            {
                windowPresence.SetActive(false);
                eyeFlashAt = -1f;
                return;
            }
            bool side = activeScare == QuietScare.EyesAtWindow;
            float reveal = PoseAtPane(windowPresence.transform, presenceSkin.bones, presenceHead,
                eyesAnchor, side, false, age);
            QuietSchimLight148(presenceSkin,presenceLighting,.38f+.10f*reveal,.09f*reveal);

            // The test uses the same rig hand-off and leap as shooting the live apparition.
            // Allow the peek to be seen before launching the attack.
            if(testMode && testWindowRetaliation147 && age>=1.13f)
            {
                testWindowRetaliation147=false;
                CopyPouncePose(windowPresence,presenceSkin.bones);
                eyeCue=false;
                eyeFlashAt=-1f;
                safeScareUntil=Time.time;
                windowPresence.SetActive(false);
                BeginShadowLeap(Time.time,isTest:true);
                return;
            }

            if (!eyesUsed && age >= .84f)
            {
                eyesUsed = true;
                playedScares.Add(activeScare);
                safeScaresThisShift++;
            }
        }

        private void DelayDisturbances(float now)
        {
            tryScareAt = now + Random.Range(17f, 34f);
            quietScareAfter = Mathf.Max(quietScareAfter, now + 12f);
        }

        private void PlaySafeSound(Vector3 at, AudioClip clip, float volume)
        {
            safeScareAudio.transform.position = at;
            safeScareAudio.PlayOneShot(clip, volume);
        }
    }
}
