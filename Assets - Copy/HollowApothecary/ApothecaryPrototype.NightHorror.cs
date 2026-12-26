using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 CopySite = new Vector3(-2.95f, 0f, 5.03f);
        // West is left when looking from the dispensary towards the street windows.
        private static readonly Vector3 CustomerVent = new Vector3(-4.44f, 2.55f, 3.88f);
        private static readonly Vector3 StaffVent = new Vector3(-4.44f, 2.54f, -2.22f);
        private GameObject windowCopy, windowShade, creatureRoot;
        private readonly System.Collections.Generic.List<Object> windowAppearance = new System.Collections.Generic.List<Object>();
        private Transform windowMonsterHead;
        private SkinnedMeshRenderer windowShadowSkin;
        private Transform windowCopyHead;
        private bool copyObserved148;
        private Quaternion copyHeadRest;
        private MaterialPropertyBlock faceLighting;
        private Material titleSignFinish;
        private AudioSource scenarioAudio, ventAudio;
        private AudioClip copyTaps, ventWarning, ventOpening;
        private bool ventOpeningPlayed;
        private float tryCopyAt, copyAt, copyFoundAt, nextCreatureAt, creatureWarningAt, creatureAt;
        private bool copyUsed, tentacleActive, tentacleTargetsVisitor;
        private const float CreatureLifetime = 23f, CreatureReach = 4.35f;
        private float VentLeadDuration => ventWarning != null ? ventWarning.length : 3.2f;
        private float VentOpenDuration => ventOpening != null ? Mathf.Max(.65f, ventOpening.length) : 1f;
        private const float TentacleContactDelay = 3.2f, InitialTentacleAttack = 6.25f;
        private const int FatalTentacleHits = 3;
        private int tentacleHits;
        private Visit ventVisit, lastVentVisit, arrivalObserved;
        private float visitSettlesAt;
        private bool customerDuct;
        private Transform customerGrille, staffGrille;
        private float retreatFromLength;
        private float creatureLashAt, creatureLength, outOfReachAt, lastLashCue, lastContactLash;
        private Vector3 creatureOrigin, creatureEnd, creatureAim;
        private float creatureRetreatAt = -1f;
        private bool HorrorSceneInProgress => CrawlerBusy128 || bloodStarted >= 0f || tentacleActive || creatureWarningAt >= 0f || creatureRetreatAt >= 0f ||
            windowCopy != null || windowShade.activeSelf || blackShape.activeSelf;

        private void BuildCopyWindow()
        {
            const float a = -3.61f, b = -2.29f, low = 1.05f, high = 2.49f;
            // The continuous front wall already contains the window opening.
            Frame(room.transform, a, b, low, high, 4.67f, darkWood);
            Pane("Fixed left shop window", room.transform, new Vector3((a+b)/2f, (low+high)/2f, 4.68f),
                new Vector3(b-a-.08f, high-low-.08f, .027f), streetPane);
        }

        private void BuildForestPath()
        {
            Material mud = MakeMaterial(Color.white, .18f, SurfaceTexture("WoodlandFootpath49") ?? wood.mainTexture as Texture2D);
            Vector3[] path =
            {
                new Vector3(9.9f, .059f, 12.91f), new Vector3(9.9f, .059f, 14.51f),
                new Vector3(10.49f, .059f, 15.77f), new Vector3(11.45f, .059f, 16.61f),
                new Vector3(11.85f, .059f, 17.68f)
            };
            BuildReadableForestTrail(path, mud);
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 span = path[i] - path[i - 1];
                var trail = Node("Trail segment boundary", room.transform, (path[i] + path[i - 1]) * .5f);
                trail.transform.rotation = Quaternion.LookRotation(span);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 sideOffset = trail.transform.right * (side * .95f);
                    var edge = Node("Thicket beside the footpath", room.transform, trail.transform.position + sideOffset + Vector3.up);
                    edge.transform.rotation = trail.transform.rotation;
                    edge.AddComponent<BoxCollider>().size = new Vector3(.13f, 2.15f, span.magnitude + .56f);
                }
            }

            var random = new System.Random(8125);
            var branches = new ForestMesh();
            var leaves = new ForestMesh();
            for (int i = 0; i < 13; i++)
            {
                Vector3 root = new Vector3(8.93f + i * .11f, .075f, 16.13f + Mathf.Sin(i * 1.43f) * .19f);
                GrowBramble(branches, leaves, random, root, Between(random, 1.35f, 2.02f));
            }
            DrawForestMesh("Low wet branches by the bend", branches, mud, false);
            var foliage = new Material(Resources.Load<Shader>("ForestFoliage"))
                { color = new Color32(61, 72, 47, 255), mainTexture = ForestSurface(true) };
            runtimeAssets.Add(foliage);
            DrawForestMesh("Bushes screening the clearing", leaves, foliage, true);
            Solid("End of the woodland footpath", new Vector3(11.85f, 1.18f, 18.33f),
                new Vector3(2.15f, 2.25f, .16f), mud);
            // The clearing is scenery; bodies are now handled in the indoor processing room.
        }

        private void BuildNightHorror()
        {
            faceLighting = new MaterialPropertyBlock();
            windowShade = Instantiate(blackShape, room.transform);
            windowShade.name = "Shadow beneath the borrowed face";
            windowShadowSkin = windowShade.GetComponent<SkinnedMeshRenderer>();
            windowMonsterHead = ShadowBone(windowShadowSkin.bones, "Head");
            windowShade.SetActive(false);
            BuildCounterShade();

            BuildCreatureSkin();
            customerGrille = BuildPredatorVent(CustomerVent, "Waiting room ventilation shaft");
            staffGrille = BuildPredatorVent(StaffVent, "Dispensary ventilation shaft");
            customerRail = new VentRail(CustomerVent, ShopAmbush);
            staffRail = new VentRail(StaffVent, StaffAmbush);
        }

        private void SetupNightHorrorAudio()
        {
            scenarioAudio = AudioAt(room.transform, "Directional creature and window cues", CopySite + Vector3.up * 1.6f, true);
            scenarioAudio.minDistance = 1.38f;
            copyTaps = RecordedEffect("HA79/WindowSequence");
            ventAudio = AudioAt(room.transform, "Directional ventilation sounds", StaffVent, true);
            ventAudio.spatialBlend = 1f;
            ventAudio.minDistance = 2.2f;
            ventWarning = Resources.Load<AudioClip>("Effects/VentWarningRecorded") ?? MakeCounterSting();
            ventOpening = Resources.Load<AudioClip>("Effects/VentOpeningRecorded") ?? Sound("Vent metal latch", 150, 260, .21f, 34f);
        }

        private void ClearWindowCopy()
        {
            if (windowCopy != null) Destroy(windowCopy);
            windowCopy = null;
            foreach (Object asset in windowAppearance) Destroy(asset);
            windowAppearance.Clear();
        }

        private int plannedAttacks91;
        // The recorded night-four phone briefing introduces the ventilation monster.
        // Stage is zero-based: nights 1–3 are silent; night 4 teaches the customer attack.
        private const int FirstVentNight126 = 3, FirstClerkVentNight126 = 4;
        private static readonly int[] minimumAttacks91 = {0,0,0,1,2,3,3};
        private static readonly int[] maximumAttacks91 = {0,0,0,2,5,6,7};
        private void ResetNightHorror()
        {
            CancelCrawler128();
            ClearWindowCopy();
            windowShade.SetActive(false);
            creatureRoot.SetActive(false);
            if (ventVisit != null) SetGrilleAngle(0f);
            ventVisit = lastVentVisit = arrivalObserved = null;
            tentacleHits = 0;
            tentacleActive = tentacleTargetsVisitor = copyUsed = false;
            copyAt = copyFoundAt = creatureWarningAt = creatureRetreatAt = -1f;
            tryCopyAt = Time.time + 35f;
            int stage91 = shift == null ? 0 : shift.Stage;
            plannedAttacks91 = Random.Range(minimumAttacks91[stage91], maximumAttacks91[stage91]+1);
            nextCreatureAt = Time.time + Random.Range(38f, 71f);
            scenarioAudio.Stop();
            ventAudio.Stop();
            ventOpeningPlayed = false;
        }

        private void UpdateNightHorror()
        {
            float now = Time.time;
            Visit present = VisitorReachable && visitor.activeInHierarchy ? shift.Current : null;
            if (arrivalObserved != present)
            {
                arrivalObserved = present;
                visitSettlesAt = now + Random.Range(6f, 13f);
            }
            if (shift.Mode == TurnMode.Arrival || shift.Mode == TurnMode.Finished) return;
            if (shift.Stage >= 2 || testMode && (windowCopy != null || windowShade.activeSelf))
                UpdateWindowCopy(now);
            if (creatureRetreatAt >= 0f)
            {
                float retract = Mathf.SmoothStep(0f, 1f, (now - creatureRetreatAt) / 1.05f);
                creatureLength = retreatFromLength * (1f - retract);
                PoseVentCreature(now);
                SetGrilleAngle(76f * (1f - retract));
                if (retract >= 1f)
                {
                    creatureRoot.SetActive(false);
                    creatureRetreatAt = -1f;
                    ventVisit = null;
                }
                return;
            }
            if (tentacleActive || creatureWarningAt >= 0f)
            {
                // A resolved/replaced visitor cannot inherit an attack from the previous visit.
                if (present == null || present != ventVisit) { RepelTentacle(); return; }
                if (!tentacleTargetsVisitor && !PlayerCanReact)
                {
                    if (screen != ScreenAt.None || examRunning || GeneratorWorkActive) { RepelTentacle(); return; }
                    // Restore the warning/attack timeline after a paused or temporarily unfocused game.
                    if (tentacleActive) { creatureAt += Time.deltaTime; creatureLashAt += Time.deltaTime; }
                    else creatureWarningAt += Time.deltaTime;
                    return;
                }
                if (tentacleActive) UpdateTentacleAttack(now);
                else
                {
                    float age = now - creatureWarningAt;
                    if (age < VentLeadDuration) return; // Listen before the grille starts moving.
                    if (!ventOpeningPlayed)
                    {
                        ventOpeningPlayed = true;
                        ventAudio.Stop();
                        ventAudio.clip = ventOpening;
                        ventAudio.volume = 1f;
                        ventAudio.Play();
                    }
                    float windup = Mathf.InverseLerp(0f, VentOpenDuration, age - VentLeadDuration);
                    SetGrilleAngle(76f * Mathf.SmoothStep(0f, 1f, windup));
                    if (windup >= 1f) BeginTentacle(now);
                }
                return;
            }

            // This is the automatic scheduler only. F8/manual test calls may still force either attack.
            if (shift.Stage < FirstVentNight126 || plannedAttacks91 <= 0 || shift.IsGuidedVisit || generatorSabotage || present == null || present == lastVentVisit || now < nextCreatureAt ||
                now < visitSettlesAt || HorrorSceneInProgress || ShadowAttackActive ||
                SafeScareInProgress || hatchScareActive || counterGlimpseActive ||
                !PlayerCanReact || !InDispensary(controller.transform.position)) return;
            bool stalkClerk = shift.Stage >= FirstClerkVentNight126 && InBooth && Random.value < .30f &&
                Vector3.Distance(controller.transform.position, StaffAmbush) < CreatureReach;
            WarnOfTentacle(now, !stalkClerk);
            if (creatureWarningAt >= 0f) plannedAttacks91--;
        }

        private void WarnOfTentacle(float now, bool aimAtCustomer)
        {
            if (!VisitorReachable || !visitor.activeInHierarchy || shift.Current == null) return;
            ventVisit = lastVentVisit = shift.Current;
            customerDuct = tentacleTargetsVisitor = aimAtCustomer;
            creatureOrigin = ActiveRail.Sample(0f);
            creatureLength = 0f;
            creatureEnd = creatureAim = creatureOrigin;
            creatureWarningAt = now;
            ventOpeningPlayed = false;
            SetGrilleAngle(0f);
            ventAudio.transform.position = customerDuct ? CustomerVent : StaffVent;
            ventAudio.Stop();
            ventAudio.clip = ventWarning;
            ventAudio.volume = .95f;
            ventAudio.Play();
        }

        private void UpdateTentacleAttack(float now)
        {
            float age = now - creatureAt;
            if (age >= CreatureLifetime) { RepelTentacle(); return; }
            Vector3 target = tentacleTargetsVisitor ? visitor.transform.position + Vector3.up * 1.35f :
                controller.transform.position + Vector3.up * 1.28f;
            Vector3 ambush = VentAmbush;
            bool line = ClearScareSight(ambush, target, false);
            if (!line || Vector3.Distance(ambush, target) > CreatureReach)
            {
                if (outOfReachAt < 0f) outOfReachAt = now;
                if (now - outOfReachAt > 2.8f) { RepelTentacle(); return; }
            }
            else outOfReachAt = -1f;

            // Track during the stalk, then commit to one point so a sidestep actually works.
            float untilStrike = creatureLashAt - now;
            if (untilStrike > .60f) creatureAim = Vector3.MoveTowards(creatureAim, target, Time.deltaTime * 4f);
            float available = Mathf.Min(CreatureReach, ScareSightDistance(ambush, creatureAim, false));
            float creep = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 3.65f, age));
            float wind = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.35f, .60f, untilStrike));
            float strike = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.60f, 0f, untilStrike));
            float recoil = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.12f, -.67f, untilStrike));
            float poised = VentRouteLength - .24f * wind;
            creatureLength = Mathf.Lerp(poised * creep, VentRouteLength + available, strike * (1f - recoil));
            PoseVentCreature(now);
            if (!tentacleTargetsVisitor && untilStrike <= .15f && lastLashCue != creatureLashAt)
            {
                lastLashCue = creatureLashAt;
                PlayCreaturePassby(creatureEnd);
            }
            if (untilStrike < -.70f) { creatureLashAt = now + TentacleContactDelay; return; }
            if (lastContactLash == creatureLashAt || untilStrike > .12f || untilStrike < -.18f || !line ||
                (creatureEnd - target).sqrMagnitude > .42f * .42f) return;
            if (tentacleTargetsVisitor)
            {
                RepelTentacle();
                FinishCounterIncident(fled: false, creature: true);
            }
            else RegisterTentacleHit(now);
        }

        private void RegisterTentacleHit(float now)
        {
            tentacleHits++;
            lastContactLash = creatureLashAt; // One hit, then finish the physical recoil.
            damageShownUntil = now + .64f;
            ThreatSound(hit, .52f, creatureEnd);
            shift.RecordIncident("The creature struck the clerk (" + tentacleHits + "/" + FatalTentacleHits + ").");
            if (tentacleHits >= FatalTentacleHits)
            {
                RepelTentacle();
                shift.Abort("The creature caught you.");
                return;
            }
            Say("The tentacle struck you. Get out of its reach.  " +
                (FatalTentacleHits - tentacleHits) + " hits left.", 2.6f);
        }

        private void UpdateWindowCopy(float now)
        {
            if (windowCopy == null && !windowShade.activeSelf)
            {
                if (copyUsed || now < tryCopyAt || !VisitorReachable || examRunning ||
                    HorrorSceneInProgress || SafeScareInProgress || hatchScareActive || counterGlimpseActive ||
                    (screen != ScreenAt.None && screen != ScreenAt.Dialogue)) return;
                copyUsed = true;
                copyAt = now;
                copyFoundAt = -1f;
                copyObserved148=false;
                windowCopy = Instantiate(visitor, room.transform);
                FreezeCustomerAppearance(windowCopy, windowAppearance);
                windowCopy.name = "The customer's exact copy";
                windowCopyHead = windowCopy.transform.Find("Lichaam/Hoofd");
                if (windowCopyHead != null) copyHeadRest = windowCopyHead.localRotation;
                windowCopy.transform.SetPositionAndRotation(CopySite+Vector3.down*.98f+Vector3.forward*.35f,Quaternion.identity);
                foreach (Collider collision in windowCopy.GetComponentsInChildren<Collider>(true)) collision.enabled = false;
                scenarioAudio.transform.position = CopySite + Vector3.up * 1.62f;
                scenarioAudio.PlayOneShot(copyTaps, .64f);
                if (screen == ScreenAt.Dialogue) SetScreen(ScreenAt.None);
            }
            if (windowCopy != null)
            {
                Transform camera = roomCamera.transform;
                Vector3 face = CopySite + Vector3.up * 1.71f;
                bool looking = Vector3.Dot(camera.forward, (face - camera.position).normalized) > .966f &&
                    ClearScareSight(camera.position, face, true);
                if(copyFoundAt<0)
                {
                    float rise=PaneEase(0f,.68f,now-copyAt);
                    windowCopy.transform.SetPositionAndRotation(CopySite+Vector3.down*(.98f*(1f-rise))+
                        Vector3.forward*(.35f*(1f-rise)),Quaternion.Euler(-10f*(1f-rise),0,0));
                    if(looking&&now>=copyAt+.68f){copyFoundAt=now;copyObserved148=true;}
                    else if(now>copyAt+8.5f){copyFoundAt=now;copyObserved148=false;}
                }
                if (copyFoundAt >= 0f)
                {
                    float age = now - copyFoundAt;
                    float motion = PaneEase(.08f,.52f,age);
                    float fold=PaneEase(.27f,1.02f,age);
                    windowCopy.transform.SetPositionAndRotation(CopySite+Vector3.down*(.96f*fold)+Vector3.forward*(.65f*fold),
                        Quaternion.Euler(-22f*fold,0f,0f));
                    if (windowCopyHead != null)
                        windowCopyHead.localRotation = copyHeadRest * Quaternion.Euler(14f * motion, motion * -12f, motion * 12f);
                    if (age >= 1.04f)
                    {
                        windowCopy.SetActive(false);
                        ClearWindowCopy();
                        if(!copyObserved148)return;
                        PoseAtPane(windowShade.transform, windowShadowSkin.bones, windowMonsterHead,
                            CopySite + Vector3.up * 1.71f, false, true, 0f);
                        QuietSchimLight148(windowShadowSkin,faceLighting,.34f,.03f);
                        windowShade.SetActive(true);
                        copyAt = now;
                    }
                }
            }
            else if (windowShade.activeSelf)
            {
                float age = now - copyAt;
                if (age >= WindowCopyLength148) { windowShade.SetActive(false); return; }
                float reveal = PoseAtPane(windowShade.transform, windowShadowSkin.bones, windowMonsterHead,
                    CopySite + Vector3.up * 1.71f, false, true, age);
                Vector3 face = ShadowFacePoint(windowMonsterHead);
                Vector3 ray = face - roomCamera.transform.position;
                float beam = lampOn ? Mathf.InverseLerp(.93f, .99f, Vector3.Dot(ray.normalized, roomCamera.transform.forward)) : 0f;
                QuietSchimLight148(windowShadowSkin,faceLighting,.36f+.09f*reveal,.07f*beam*reveal);
            }
        }

        private void BeginTentacle(float now)
        {
            if (!VisitorReachable || !visitor.activeInHierarchy || ventVisit != shift.Current)
            {
                if (creatureWarningAt >= 0f) RepelTentacle();
                return;
            }
            tentacleActive = true;
            tentacleHits = 0;
            outOfReachAt = -1f;
            creatureAt = now;
            creatureLashAt = now + InitialTentacleAttack;
            lastLashCue = lastContactLash = -1f;
            creatureLength = 0f;
            creatureAim = tentacleTargetsVisitor ? visitor.transform.position + Vector3.up * 1.35f :
                controller.transform.position + Vector3.up * 1.28f;

            creatureEnd = creatureOrigin;
            creatureWarningAt = -1f;
            SetGrilleAngle(76f);
            PoseVentCreature(now);
            creatureRoot.SetActive(true);
            if (screen == ScreenAt.Dialogue || screen == ScreenAt.Computer) SetScreen(ScreenAt.None);
            // The recorded grille opening is the reveal cue; no overlapping synthetic sting.
        }

        private void RepelTentacle()
        {
            tentacleActive = tentacleTargetsVisitor = false;
            ventAudio.Stop();
            ventOpeningPlayed = false;
            creatureWarningAt = -1f;
            retreatFromLength = creatureLength;
            if (!creatureRoot.activeSelf)
            {
                scenarioAudio.Stop();
                SetGrilleAngle(0f);
                ventVisit = null;
            }
            creatureRetreatAt = creatureRoot.activeSelf ? Time.time : -1f;
            ThreatSound(latch, .43f, creatureOrigin);
            nextCreatureAt = Time.time + Random.Range(48f, 86f);
        }

        private void LightWindowShade(float reveal)
        {
            faceLighting.SetFloat("_GlimpseShade",1f);
            faceLighting.SetFloat("_Reveal", reveal);
            windowShadowSkin.SetPropertyBlock(faceLighting);
        }
    }
}
