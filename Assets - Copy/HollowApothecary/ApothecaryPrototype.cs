using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype : MonoBehaviour
    {
        private enum ActionAt
        {
            Computer, Box, Face, Hands, Paper, PaperLamp,
            Phone, ShopSwitch, Charge, Fax, Revolver, Body, Pit, Delivery, ReserveDelivery, AmmoDelivery, Mop, BloodStain, StaffDoor, StaffBolt, StaffKey, StreetPanel, StreetLatch, StockSupply, StockSlot, IdentityCard, StockDoor, FuelCan, Generator, CounterBell, Car, OutsideKey, LooseItem, WindowBarricade, Bat, DisposalDoor, CartonBay
        }
        private enum ScreenAt { None, Dialogue, Computer, Pause, Departure, Results, Fax, Title, Options, Credits, Drive, TestSetup, TestTools }

        private readonly Dictionary<Collider, (ActionAt Action, int Index)> targets =
            new Dictionary<Collider, (ActionAt, int)>();

        private ApothecaryShift shift;
        private ScreenAt screen;
        private CharacterController controller;
        private Camera roomCamera;
        private Light examinationLamp;
        private bool lampOn, sound = true, showControls;
        private float yaw, pitch, fallingSpeed, nextCustomerAt, subtitleUntil, firstTipsUntil;
        private string subtitle;
        private int session;
        private TurnMode previousMode;
        private AudioSource effects, ambience, atDoor, atCounter;
        private AudioClip doorbell, tap, hit, latch;
        private Medicine heldMedicine;
        private GameObject handItem;
        private GameObject handedItem;
        private Vector3 handoverStart;
        private float handoverTime;

        private void Start()
        {
            try
            {
                BuildRoom();
                SetupAudio();
                NewShift();
                ShowTitle();
                Debug.Log("[HA 77] Main menu ready.");
            }
            catch (System.Exception error)
            {
                enabled = false;
                gameObject.AddComponent<ApothecaryStartupError77>().Show(error);
            }
        }

        private void NewShift(bool advance = true, int testNight = -1)
        {
            fallAt111=-1;ResetStory93();
            ResetClosingChase137(); RestoreSpecial137();
            StopDeparturePresentation();
            SetPausePresentation(false);
            Time.timeScale = 1;
            if (!advance && session > 0) session--;
            if (testNight >= 0) session = testNight;
            bool fresh = session == 0 || testNight >= 0;
            ResetFirstBlackout143(fresh);
            BeginCollectionShift(advance,fresh);
            if (shift != null) ClearAllUtility();
            PrepareCartonLayout(advance, fresh);
            PrepareFloorForShift(advance, fresh);
            PrepareNightSupplies(advance, fresh);
            ApothecaryShift.StockLevels stock = fresh ? null : advance ? shift.CurrentStock : shift.OpeningStock;
            int rating = fresh ? 40 : advance ? shift.Rating : shift.OpeningRating;
            if (fresh) openingReviews = null;
            else if (advance) openingReviews = new List<string>(shift.Reviews);
            GeneratorSupply supply = fresh ? new GeneratorSupply(100, 1) :
                advance ? new GeneratorSupply(shift.Supply.Fuel, shift.Supply.ReserveCans + orderFuel, shift.Supply.Leaking) :
                    shift.OpeningSupply;
            orderFuel = 0;
            int due = fresh ? 0 : advance ? shift.FuelAccount - shift.FuelPaid : shift.OpeningFuelAccount;
            shift = new ApothecaryShift(session++, Random.Range(0, int.MaxValue), stock,
                openingSupply: supply, startOutside: true, rating: rating, priorReviews: openingReviews, deliveredStock: openingDelivery);
            shift.OpeningFuelAccount = shift.FuelAccount = due;
            shift.SetQuotaFunds(wallet, supplySpending);
            previousMode = TurnMode.Finished;
            screen = ScreenAt.None;
            ClearHand();
            ClearHandedItem();
            ResetSheets();
            ResetClosures();
            ResetBoardWindows();
            shopSwitch = false;
            deskLampOn = true;
            ResetPowerQuest();
            ResetFieldAudio();
            StopBlackShape();
            ResetStockroomDoor();
            ResetDisposalDoor();
            ResetHatchDisturbance();
            ResetCounterBell();
            ResetDecisionEffects();
            ResetThreatAudio91();
            ResetConversationScare();
            ResetAmbientScares();
            ResetScareDirector();
            ClearVisitCard();
            RefreshStock();
            visitor.SetActive(false);
            subtitle = "";
            handoverTime = -1;
            yaw = ArrivalYaw;
            pitch = 3;
            fallingSpeed = 0;
            controller.enabled = false;
            controller.transform.position = safeFeet = ArrivalFeet;
            controller.transform.rotation = Quaternion.Euler(0, yaw, 0);
            controller.enabled = true;
            roomCamera.transform.localPosition = Vector3.up * 1.66f;
            roomCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            roomCamera.fieldOfView = 62;
            lampOn = false;
            ResetNightWork();
            RestoreOpeningFloor();
            RestoreCartonLayout(openingReserveCartons, openingDeliveryCartons);
            damageShownUntil = 0;
            selectedSlot = gunHeld ? revolverSlot : 0;
            ResetExtraHorror(fresh);
            firstTipsUntil = Time.time + 14f;
            ResetTerminal();
            ResetDialogue();
            LockCursor(true);
            RefreshMode();
        }

        private void Update()
        {
            if (shift == null) return;
            if (screen == ScreenAt.TestTools)
            {
                if (Input.GetKeyDown(KeyCode.F8) || Input.GetKeyDown(KeyCode.Escape)) CloseTestTools();
                return;
            }
            if (CanOpenTest146 && Input.GetKeyDown(KeyCode.F8))
            {
                OpenTestTools();
                return;
            }
            if (StoryPauseInput100()) return;
            if (OnTitle)
            {
                UpdateTitleScene();
                if(dream92<2) UpdateWeatherAudio();
                return;
            }
            if(Falling111){Fall111();return;}
            if(shift.Aborted && !Breach73 && screen!=ScreenAt.Results){RefreshMode();return;}
            if (TickStory93()) return;
            if (Breach73) { UpdateBlast73(); return; }
            if (ShadowAttackActive)
            {
                AnimateShadowLeap(Time.time);
                UpdateProcessorCycle();
                UpdateFlashlight();
                UpdateWeatherAudio();
                return;
            }
            if (screen == ScreenAt.Results) { UpdateDepartureDrive(); return; }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (screen == ScreenAt.Pause && pausePage != 0) { pausePage = 0; return; }
                SetScreen(screen == ScreenAt.None ? ScreenAt.Pause : ScreenAt.None);
                return;
            }

            if (screen == ScreenAt.Pause) return;
            // Flashlight is player equipment, not part of either inventory slot.
            if (Input.GetKeyDown(KeyCode.F)) ToggleUtilityLight();
            if (screen == ScreenAt.Dialogue) UpdateDialogue();
            else if (screen == ScreenAt.None && Cursor.lockState == CursorLockMode.Locked) UpdatePlayer();
            if (ShadowAttackActive) return;
            UpdateShiftFlow();
            if (shift.Mode != previousMode) RefreshMode();
            if (screen == ScreenAt.Results) return;
            if (closingPhase137 != 0 || shift.Mode == TurnMode.Closing && shift.ClosingChaseCleared137)
            {
                if (closingPhase137 != 0) TickClosingChase137();
                AnimateRoom();
                UpdateWeatherAudio();
                AnimateFallenCustomers();
                return;
            }
            UpdatePowerQuest();
            UpdateNightWork();
            if (tankPhase==TankPhase.Fighting) AnimateRemnant();
            if (Breach73) return;
            TickCollectionAudio(Time.deltaTime);
            if (shift.Mode == TurnMode.Finished) { if (screen != ScreenAt.Results) RefreshMode(); return; }
            if (!CollectionActive) UpdateBlackShape();
            if (ShadowAttackActive) return;
            UpdateListeningExam();
            UpdateCoughExam();
            UpdateStockroomScare();
            UpdateHatchDisturbance();
            UpdateCustomerSpeech();
            AnimateVisitor();
            if (atCounter != null) atCounter.volume = Mathf.Max(atCounter.volume, .92f);
            PoseHatchDisturbance();
            UpdateCustomerGap();

            if (ShadowAttackActive) return;
            if (!CollectionActive) UpdateScareDirector();
            UpdateDecisionEffects();
            if (shift.Mode != previousMode) RefreshMode();
            if (screen == ScreenAt.Results) return;

            AnimateDialogueCamera();
            UpdateTerminalView();
            TrackVisibleExam(Time.time);
            UpdateConversationScare();
            AnimateRoom();
            if (!CollectionActive) UpdateExtraHorror();
            UpdateWeatherAudio();
            AnimateHandover();
            AnimateDeliveryPlacement();
            AnimateFallenCustomers();
        }

        private void UpdatePlayer()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (!rollingTank && carriedBody < 0 && !GeneratorWorkActive)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) SelectInventory(false);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectInventory(true);
                else if (Mathf.Abs(scroll) > .01f) SelectInventory(selectedSlot == 0);
            }
            bool rotatingPaper = (heldSheet != null || holdingCard) && Input.GetMouseButton(1);
            if (!rotatingPaper)
            {
                yaw += Input.GetAxisRaw("Mouse X") * mouseSpeed;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * mouseSpeed, -72f, 76f);
            }
            UpdateHeldSheet();
            UpdateHeldCard();
            Quaternion heading = Quaternion.Euler(0, yaw, 0);
            controller.transform.rotation = heading;
            roomCamera.transform.localPosition = Vector3.up * 1.66f;
            roomCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            bool zoom = heldSheet == null && !holdingCard && Input.GetMouseButton(1);
            roomCamera.fieldOfView = Mathf.Lerp(roomCamera.fieldOfView, zoom ? 33f : 62f, Time.deltaTime * 12f);

            Vector3 move = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            fallingSpeed = controller.isGrounded && fallingSpeed < 0 ? -2f : fallingSpeed - 16f * Time.deltaTime;
            Vector3 feetBefore = controller.transform.position;
            bool sprint = carriedBody < 0 && !zoom && !GeneratorWorkActive && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            float speed = rollingTank ? 2.12f : carriedBody >= 0 ? 2.55f : zoom ? 1.25f : sprint ? 3.65f : 2.55f;
            controller.Move((heading * Vector3.ClampMagnitude(move, 1f) * speed
                + Vector3.up * fallingSpeed) * Time.deltaTime);

            if(NeedsWeapon111 && feetBefore.z<GateZ && controller.transform.position.z>=GateZ){
                controller.Move(Flat65(feetBefore-controller.transform.position));
                Say(WeaponHint111,2.8f);
                return;
            }
            RollTank(feetBefore);
            TrackBodyRoute(feetBefore);
            // E returns the selected document, even when looking at empty space.
            // Keep deliberate placement under the reading lamp and opening the computer.
            if (Input.GetKeyDown(KeyCode.E) && (holdingCard || heldSheet != null))
            {
                if (TryTarget(out var documentTarget) &&
                    (documentTarget.Action == ActionAt.Computer ||
                    documentTarget.Action == ActionAt.PaperLamp && heldSheet != null && mainsOn))
                    Interact(documentTarget.Action, documentTarget.Index);
                else DropLeftItem();
                return;
            }
            if (TankInput()) return;
            if (Input.GetKeyDown(KeyCode.F1)) showControls = !showControls;
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (ActiveBat) DropBat();
                else if (ActiveGun) DropRightItem();
                else if (!gunSelected && HasItem) DropLeftItem();
                return;
            }
            // G used to drop the revolver, even when it was in the inactive slot.
            // Keep it as a harmless reminder for players accustomed to the old control.
            if (Input.GetKeyDown(KeyCode.G) && gunHeld) { DropRightItem(); return; }
            if (ActiveGun && Input.GetMouseButtonDown(0)) FireGameRevolver();
            if (ActiveBat && Input.GetMouseButtonDown(0)) SwingBat();
            if (ShadowAttackActive) return;
            if (heldSheet == null && Input.GetKeyDown(KeyCode.T)) RequestExamAction();
            if (heldSheet == null) CheckListeningKeys();
            if (Input.GetKeyDown(KeyCode.Q) && CanExamine &&
                (examRunning || shift.Current.Examination != Exam.None))
            {
                BeginDialogue(shift.Current);
                if (!examRunning) StartOrEndExam(shift.Current.Examination);
                return;
            }
            if (Input.GetKeyDown(KeyCode.V) && VisitorReachable && AtCounter()) StartOrEndExam(Exam.Throat);
            if (Input.GetKeyDown(KeyCode.C) && AtCounter() && VisitorReachable) shift.ToggleSuspicion();
            if ((Input.GetKeyDown(KeyCode.E) || !ActiveGun && !ActiveBat && Input.GetMouseButtonDown(0)) && TryTarget(out var target))
                Interact(target.Action, target.Index);
        }

        private bool HasItem => reserveCartonInHand >= 0 || carriedCarton >= 0 || mopHeld || heldMedicine != null || heldSheet != null || HasNightItem || holdingCard || carryingFuel;
        private bool VisitorReachable => shift.Mode == TurnMode.Customer && visitorArrived;
        private bool CanExamine => VisitorReachable && AtCounter();
        private bool AtCounter() => InBooth && controller.transform.position.z > -1.99f &&
            Mathf.Abs(controller.transform.position.x - VisitorAtDesk.x) < 1.88f;

        private float fallAt111=-1;
        private Quaternion view111;
        private Vector3 eyes111;
        private float fov111,land111;
        private bool impact111;
        private bool Falling111 => fallAt111>=0 && screen==ScreenAt.Results && !Breach73;
        private void BeginFall111(){
            fallAt111=Time.unscaledTime;impact111=false;departureDriving=false;
            var cam=roomCamera.transform;
            view111=cam.localRotation;eyes111=cam.localPosition;fov111=roomCamera.fieldOfView;
            land111=.23f;
            if(Physics.Raycast(cam.position,Vector3.down,out RaycastHit floor111,2.8f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                land111=Mathf.Clamp(cam.localPosition.y-floor111.distance+.21f,.16f,eyes111.y);
            }
            SetScreen(ScreenAt.Results);
            HideHands100();StopEcho110();StopCustomerSpeech();StopWave108();
            if(revolverInHand!=null)revolverInHand.SetActive(false);
            if(batInHand!=null)batInHand.SetActive(false);
            if(tankWheels!=null)tankWheels.Stop();
            ResetRemnantSound();StopBlackShape();ResetThreatAudio91();
            if(phoneAudio!=null)phoneAudio.Stop();
        }
        private void Fall111(){
            float age=Time.unscaledTime-fallAt111;
            float progress=Mathf.Clamp01((age-.12f)/.77f);
            float impact=PourEase(.89f,.97f,age)*(1-PourEase(.97f,1.21f,age));
            if(!impact111 && age>=.89f){impact111=true;if(sound)effects.PlayOneShot(hit,.48f);}
            var cam=roomCamera.transform;
            cam.localPosition=Vector3.Lerp(eyes111,Vector3.up*land111,progress*progress)+Vector3.up*(impact*.055f);
            cam.localRotation=Quaternion.Slerp(view111,Quaternion.Euler(6,-13,82),PourEase(0,.91f,age))*
                Quaternion.Euler(12*Mathf.Sin(progress*Mathf.PI),0,-5*impact);
            roomCamera.fieldOfView=Mathf.Lerp(fov111,68,progress);
        }
        private void DeathScreen111(){
            float age=Time.unscaledTime-fallAt111;
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.012f,.004f,.003f,.97f*PourEase(1.05f,3.52f,age)));
            if(age<2.55f)return;
            PrepareStyles(); PrepareRetroMenu();
            var old=GUI.matrix;var tint=GUI.color;
            float k=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*k)*.5f,(Screen.height-720*k)*.5f,0),Quaternion.identity,Vector3.one*k);
            GUI.color=new Color(1,1,1,PourEase(2.55f,3.85f,age));
            Label(0,187,1280,114,"YOU DIED",68,new Color32(189,53,42,255),true,TextAnchor.MiddleCenter);
            bool again=false,menu=false;
            if(age>3.65f){
                GUI.color=new Color(1,1,1,PourEase(3.65f,4.19f,age));
                again=RetroMenuItem(516,378,"Restart Shift");
                menu=RetroMenuItem(516,436,"Main Menu");
            }
            GUI.matrix=old;GUI.color=tint;
            if(again)NewShift(false);
            else if(menu){fallAt111=-1;ShowTitle();}
        }
        private void RefreshMode()
        {
            previousMode = shift.Mode;
            switch (shift.Mode)
            {
                case TurnMode.Customer:
                    ClearHandedItem();
                    tillDisplay.text = stagedMedicine == null ? "$0.00" : Dollars(stagedMedicine.PriceCents);
                    if (screen == ScreenAt.None) subtitle = "";
                    ResetTrainingVisit();
                    PresentVisitor(shift.Current);
                    break;
                case TurnMode.AfterCustomer:
                    nextCustomerAt = -1f;
                    MoveVisitorOut();
                    if (shift.Feedback.StartsWith("‘", System.StringComparison.Ordinal)) SayCustomer(shift.Feedback, 3.2f);
                    else Say(shift.Feedback, 3.2f);
                    break;
                case TurnMode.Closing:
                    ClearHandedItem();
                    Say("Shift over. Close the front door and return to your car.", 5f);
                    break;
                case TurnMode.Finished:
                    ResetClosingChase137();
                    if(shift.Aborted && !Breach73){if(!Falling111)BeginFall111();return;}
                    ParkCollection();
                    MoveVisitorOut();
                    lampOn = false;
                    DropAllUtility();
                    PutStagedPackOnFloor();
                    ClearHandedItem();
                    StopBlackShape();
                    StowBat();
                    ResetThreatAudio91();
                    ResetNightHorror();
                    if (shift.Passed && !earningsSettled)
                    {
                        wallet = shift.QuotaCarryOutCents;
                        earningsSettled = true;
                    }
                    StartDeparturePresentation();
                    break;
            }
        }

        private void Interact(ActionAt action, int index)
        {
            if (carriedBody >= 0 && action != ActionAt.Pit && action != ActionAt.StreetPanel && action != ActionAt.StreetLatch &&
                action != ActionAt.StockDoor && action != ActionAt.DisposalDoor && action != ActionAt.StaffBolt && action != ActionAt.StaffDoor && action != ActionAt.OutsideKey) { Say("Set the body down first.", 1.7f); return; }
            switch (action)
            {
                case ActionAt.LooseItem: PickLooseItem(index); break;
                case ActionAt.Phone: AnswerPhone(); break;
                case ActionAt.ShopSwitch: ToggleShopPower(); break;
                case ActionAt.Charge: ChargeCustomer(); break;
                case ActionAt.Fax: UseFax(); break;
                case ActionAt.Revolver: EquipRevolver(); break;
                case ActionAt.Bat: EquipBat(); break;
                case ActionAt.Body: LiftBody(index); break;
                case ActionAt.Pit: UseBodyProcessor(); break;
                case ActionAt.DisposalDoor: UseDisposalDoor(); break;
                case ActionAt.Delivery: PickDelivery(index); break;
                case ActionAt.AmmoDelivery: CollectAmmoDelivery(); break;
                case ActionAt.ReserveDelivery: PutDeliveryInReserve(index); break;
                case ActionAt.Mop: TakeMop(); break;
                case ActionAt.BloodStain: StartMopping(index); break;
                case ActionAt.Computer:
                    OpenPhysicalTerminal();
                    break;
                case ActionAt.Paper:
                    PickSheet(index);
                    break;
                case ActionAt.PaperLamp:
                    UsePaperLamp();
                    break;
                case ActionAt.Box:
                    PickShelfPack(index);
                    break;
                case ActionAt.StockDoor:
                    UseStockroomDoor();
                    break;
                case ActionAt.FuelCan:
                    TakeFuelCan(index);
                    break;
                case ActionAt.Generator:
                    UseGenerator();
                    break;
                case ActionAt.StockSupply:
                    if (HoldingStockCarton) { Say("Choose an empty shelf space.",1.6f); break; }
                    PickReserve(index);
                    break;
                case ActionAt.CartonBay: PlaceHeldCarton(index); break;
                case ActionAt.StockSlot:
                    RefillSlot(index);
                    break;
                case ActionAt.IdentityCard:
                    PickVisitCard();
                    break;
                case ActionAt.Face:
                    if (CanExamine) BeginDialogue(shift.Current);
                    break;
                case ActionAt.Hands:
                    if (stagedMedicine != null && heldMedicine == null) { PickStagedMedicine(); break; }
                    if (!VisitorReachable) return;
                    if (heldMedicine != null && AtCounter()) StageMedicine();
                    else if (CanExamine) BeginDialogue(shift.Current);
                    break;
                case ActionAt.Car:
                    UseCar();
                    break;
                case ActionAt.OutsideKey:
                    UseOutsideKey(index);
                    break;
                case ActionAt.CounterBell:
                    RingCounterBell();
                    break;
                case ActionAt.StreetPanel:
                case ActionAt.StreetLatch:
                    UseFrontDoor(action == ActionAt.StreetLatch);
                    break;
                case ActionAt.StaffDoor:
                case ActionAt.StaffBolt:
                    UseStaff(action == ActionAt.StaffBolt);
                    break;
                case ActionAt.StaffKey:
                    hasStaffKey = true;
                    staffKey.SetActive(false);
                    effects.PlayOneShot(latch, .35f);
                    break;
            }
        }

        private void SendCustomer(Medicine medicine)
        {
            Visit departing = shift.Current;
            if (!shift.Resolve(medicine, alreadyPicked: medicine != null)) return;
            OnVisitorResolved(departing);
            // All ordinary-looking sales use the same departure animation. No attack
            // or generator sabotage is triggered by an incorrect sale yet.
            leavingWithMedicineToTake = medicine != null && shift.Reaction == DecisionReaction.None && Random.value < .29f;
            if (medicine != null && stagedBox != null)
            {
                handedItem = stagedBox;
                stagedBox = null;
                stagedMedicine = null;
                handedItem.transform.SetParent(room.transform, true);
                handoverStart = handedItem.transform.position;
                handoverTime = Time.time;
                atCounter.PlayOneShot(latch, .2f);
            }
            // A sale moves the staged pack. Both hands keep their own items.
            RefreshStock();
            RefreshMode();
            ReactToDecision();
        }

        private void AnimateHandover()
        {
            if (handedItem == null || visitor == null) return;
            if (!visitor.activeSelf) { ClearHandedItem(); return; }
            if (leavingWithMedicineToTake && medicineTakingAt >= 0f)
            {
                float pass = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .29f, Time.time - medicineTakingAt));
                Vector3 otherGrip = leftWrist.TransformPoint(new Vector3(0f, -.061f, -.028f));
                handedItem.transform.position = Vector3.Lerp(handGrip.position, otherGrip, pass);
                handedItem.transform.rotation = Quaternion.Slerp(handGrip.rotation, leftWrist.rotation, pass);
                return;
            }
            float t = Mathf.Clamp01((Time.time - handoverTime) / .35f);
            Vector3 tray = new Vector3(-.83f, 1.31f, .24f);
            handedItem.transform.position = t < .56f
                ? Vector3.Lerp(handoverStart, tray, t / .56f) + Vector3.up * (.09f * Mathf.Sin(t / .56f * Mathf.PI))
                : Vector3.Lerp(tray, handGrip.position, (t - .56f) / .44f);
            handedItem.transform.rotation = Quaternion.Slerp(handedItem.transform.rotation,
                handGrip.rotation, Time.deltaTime * 14f);
        }

        private void ClearHandedItem()
        {
            if (handedItem != null) Destroy(handedItem);
            handedItem = null;
        }

        private enum LooseKind { Medicine, Reserve, Fuel, Revolver, Bat }
        private sealed class FloorItem
        {
            public LooseKind Kind;
            public int Index;
            public GameObject Model;
            public Collider Target;
        }

        private readonly Dictionary<int, FloorItem> floorItems = new Dictionary<int, FloorItem>();
        private readonly List<(LooseKind kind, int index, Vector3 at, Quaternion facing)> openingItems =
            new List<(LooseKind, int, Vector3, Quaternion)>();
        private readonly Dictionary<int, (Vector3 at, Quaternion facing)> openingCartons =
            new Dictionary<int, (Vector3, Quaternion)>();
        private (Vector3 at, Quaternion facing)? openingMop;
        private int floorSerial;
        private bool openingArmed;
        private GameObject rightGrip, torchModel;

        private bool HasLooseKind(LooseKind kind)
        {
            foreach (var item in floorItems.Values) if (item.Kind == kind) return true;
            return false;
        }

        private void PutStagedPackOnFloor()
        {
            if (stagedBox == null) return;
            int index = System.Array.IndexOf(ApothecaryShift.Medicines, stagedMedicine);
            var position = stagedBox.transform.position + Vector3.up * .06f;
            PlaceLoose(LooseKind.Medicine, index, stagedBox, position, stagedBox.transform.rotation, false);
            stagedBox = null;
            stagedMedicine = null;
        }

        private void ToggleUtilityLight()
        {
            lampOn = !lampOn;
        }

        private GameObject MakePocketTorch(Transform parent)
        {
            GameObject torch = Node("Pocket flashlight", parent, new Vector3(.25f, -.293f, .52f));
            // The equipment still exists for story and inventory logic. Only the
            // desk pickup needs geometry; the camera-mounted light is invisible.
            if(roomCamera!=null && parent==roomCamera.transform)return torch;
            var handle = Shape("Rubber grip", PrimitiveType.Cylinder, torch.transform, Vector3.zero,
                new Vector3(.047f,.077f,.047f), rubber);
            handle.transform.localRotation = Quaternion.Euler(90f,0f,0f);
            var rim = Shape("Reflector rim", PrimitiveType.Cylinder, torch.transform, Vector3.forward*.081f,
                new Vector3(.067f,.024f,.067f), iron);
            rim.transform.localRotation = handle.transform.localRotation;
            Shape("Glass lens", PrimitiveType.Sphere, torch.transform, Vector3.forward*.105f,
                new Vector3(.057f,.057f,.008f), brass);
            SetViewModelCasting(torch, parent == room.transform);
            return torch;
        }

        private static bool IsOnFloor(GameObject obj)
        {
            return obj != null && obj.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic;
        }

        private static void StopItemPhysics(GameObject obj)
        {
            if (!IsOnFloor(obj)) return;
            var body = obj.GetComponent<Rigidbody>();
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
        }

        private void ActivateFloorPhysics(GameObject model, Collider hit, Vector3 position, Quaternion rotation, bool toss)
        {
            model.transform.SetParent(room.transform, false);
            model.transform.SetPositionAndRotation(position, rotation);
            model.SetActive(true);
            hit.enabled = true;
            hit.isTrigger = false;
            // UnityEngine.Object can represent a missing component as a fake null in the Editor.
            if (!model.TryGetComponent<Rigidbody>(out var body) || body == null)
                body = model.AddComponent<Rigidbody>();
            body.isKinematic = false;
            body.useGravity = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = toss ? roomCamera.transform.forward * 1.9f + Vector3.up * .32f : Vector3.zero;
            body.angularVelocity = toss ? roomCamera.transform.right * 2.1f : Vector3.zero;
            Physics.IgnoreCollision(hit, controller);
        }

        // Sweep from inside the player's capsule to avoid placing a tossed prop through a wall.
        private Vector3 ReleasePoint(float radius)
        {
            Vector3 start = controller.transform.position + Vector3.up * .99f;
            Vector3 direction = roomCamera.transform.forward;
            float distance = .66f;
            if (Physics.SphereCast(start, radius, direction, out var obstruction, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0f, obstruction.distance - .025f);
            return start + direction * distance;
        }

        private GameObject FloorModel(LooseKind kind, int index)
        {
            switch (kind)
            {
                case LooseKind.Revolver: return Instantiate(revolverStored, room.transform);
                case LooseKind.Bat: return MakeBatModel(room.transform, Vector3.zero);
                case LooseKind.Fuel: return FuelCan(room.transform, Vector3.zero);
                default: return BuildPackage(ApothecaryShift.Medicines[index].Code, index, room.transform, Vector3.zero);
            }
        }

        private static bool IsRackWeapon(LooseKind kind) => kind == LooseKind.Revolver || kind == LooseKind.Bat;

        private void PlaceLoose(LooseKind kind, int index, GameObject model, Vector3 at, Quaternion facing, bool toss)
        {
            // Keep the old enum values for saves, but never spawn a dropped weapon.
            if (IsRackWeapon(kind)) return;
            if (model == null) model = FloorModel(kind, index);
            bool pack = kind == LooseKind.Reserve || kind == LooseKind.Medicine;
            model.transform.localScale = Vector3.one * (pack ? .56f : 1f);
            // Held packages are mesh-only until dropped; explicitly create their physics collider.
            if (!model.TryGetComponent<BoxCollider>(out var box) || box == null)
                box = model.AddComponent<BoxCollider>();
            switch (kind)
            {
                case LooseKind.Fuel: box.center = Vector3.up * .036f; box.size = new Vector3(.20f,.38f,.31f); break;
                case LooseKind.Bat: box.center = Vector3.up * .32f; box.size = new Vector3(.08f,.68f,.08f); break;
                case LooseKind.Revolver: box.center = new Vector3(.012f,-.027f,0); box.size = new Vector3(.30f,.16f,.064f); break;
                default: box.center = Vector3.zero; box.size = PackageSize(index); break;
            }
            int serial = ++floorSerial;
            floorItems.Add(serial, new FloorItem { Kind=kind, Index=index, Model=model, Target=box });
            targets[box] = (ActionAt.LooseItem, serial);
            SetViewModelCasting(model, true);
            ActivateFloorPhysics(model, box, at, facing, toss);
        }

        private string LoosePrompt(int id)
        {
            if (!floorItems.TryGetValue(id, out var item)) return "";
            string label = item.Kind == LooseKind.Medicine || item.Kind == LooseKind.Reserve
                ? ApothecaryShift.Medicines[item.Index].Code : item.Kind == LooseKind.Fuel ? "fuel can" : item.Kind.ToString();
            return "[E] Pick up " + label;
        }

        private void RemoveLoose(int id, FloorItem item)
        {
            targets.Remove(item.Target);
            floorItems.Remove(id);
            item.Target.enabled = false;
            StopItemPhysics(item.Model);
        }

        private void PickLooseItem(int id)
        {
            if (!floorItems.TryGetValue(id, out var item)) return;
            if (item.Kind == LooseKind.Revolver)
            {
                if (gunHeld || !EnsureInventorySpace()) return;
            }
            else if (item.Kind == LooseKind.Bat) { if (batHeld || !EnsureInventorySpace()) return; }
            else if (item.Kind == LooseKind.Reserve) { if (!CanStackPack()) return; }
            else if (!EnsureInventorySpace()) return;
            RemoveLoose(id, item);
            switch (item.Kind)
            {
                case LooseKind.Medicine: HoldShelfPack(item.Index, item.Model); return;
                case LooseKind.Fuel: HoldFuelCan(item.Model); return;
                case LooseKind.Reserve: StackPack(item.Index); break;
                case LooseKind.Revolver: EquipRevolver(); break;
                case LooseKind.Bat: EquipBat(); break;
            }
            item.Model.SetActive(false);
            Destroy(item.Model);
        }

        private void DropRightItem()
        {
            if (!gunHeld) return;
            Say("Return the revolver to its rack. [E]", 2.6f);
        }

        private void DropLeftItem()
        {
            if (carriedBody >= 0) { SetBodyDown(); return; }
            ShowUtilityModels(true);
            if (reserveCartonInHand >= 0) { DropReserveCarton(); return; }
            Quaternion facing = roomCamera.transform.rotation;
            if (carriedCarton >= 0)
            {
                DropDeliveryCarton();
                return;
            }
            if (mopHeld)
            {
                ResetMop();
                ActivateFloorPhysics(mopStand, mopPickup, ReleasePoint(.23f), Quaternion.Euler(0,yaw,12f), true);
                return;
            }
            if (heldSheet != null)
            {
                var sheet = heldSheet;
                heldSheet = null;
                PutSheetDown(sheet);
                return;
            }
            if (holdingCard)
            {
                SetCardOnCounter();
                return;
            }
            if (HoldingReserve)
            {
                int n = reserveStack.Count - 1;
                PlaceLoose(LooseKind.Reserve, reserveStack[n], stackModels[n], ReleasePoint(.14f), facing, true);
                reserveStack.RemoveAt(n);
                stackModels.RemoveAt(n);
            }
            else if (heldMedicine != null || carryingFuel)
            {
                bool fuel = carryingFuel;
                PlaceLoose(fuel ? LooseKind.Fuel : LooseKind.Medicine, fuel ? 0 : shelfInHand, handItem,
                    ReleasePoint(fuel ? .25f : .14f), facing, true);
                handItem = null;
                heldMedicine = null;
                shelfInHand = -1;
                carryingFuel = false;
                if (fuel && !repairingGenerator) workEndsAt = 0;
            }
        }

        private void PrepareFloorForShift(bool advance, bool fresh)
        {
            // An ordinary next night inherits loose items. Retrying restores the opening snapshot.
            if (fresh || advance)
            {
                openingItems.Clear();
                openingCartons.Clear();
                openingMop = null;
                openingArmed = !fresh && gunHeld;
                if (!fresh)
                {
                    foreach (var item in floorItems.Values)
                        openingItems.Add((item.Kind, item.Index, item.Model.transform.position, item.Model.transform.rotation));
                    if (IsOnFloor(mopStand)) openingMop = (mopStand.transform.position, mopStand.transform.rotation);
                    for (int i = 0; i < deliveryBoxes.Length; i++)
                    {
                        var box = deliveryBoxes[i];
                        if (delivery[i] > 0 && box != null && IsOnFloor(box.Model))
                            openingCartons.Add(i, (box.Model.transform.position, box.Model.transform.rotation));
                    }
                }
            }
            foreach (var item in floorItems.Values)
            {
                targets.Remove(item.Target);
                item.Model.SetActive(false);
                Destroy(item.Model);
            }
            floorItems.Clear();
            if (IsOnFloor(mopStand))
            {
                StopItemPhysics(mopStand);
                mopStand.transform.SetLocalPositionAndRotation(mopWallPosition, mopWallRotation);
            }
        }

        private void RestoreOpeningFloor()
        {
            foreach (var item in openingItems)
                PlaceLoose(item.kind, item.index, null, item.at, item.facing, false);
            if (openingMop.HasValue)
                ActivateFloorPhysics(mopStand, mopPickup, openingMop.Value.at, openingMop.Value.facing, false);
            foreach (var entry in openingCartons)
            {
                var box = deliveryBoxes[entry.Key];
                if (box != null && delivery[entry.Key] > 0)
                    ActivateFloorPhysics(box.Model, box.Target, entry.Value.at, entry.Value.facing, false);
            }
            revolverStored.SetActive(!HasLooseKind(LooseKind.Revolver));
            RefreshBatRack();
            if (openingArmed) EquipRevolver();
        }

        private void ClearHand()
        {
            ShowUtilityModels(true);
            PutDownDeliveryCarton();
            if(reserveCartonInHand>=0) DropReserveCarton();
            ResetMop();
            if (handItem != null) Destroy(handItem);
            handItem = null;
            heldMedicine = null;
            ClearHeldFuel();
            ReleaseStockInHand();
            if (holdingCard) SetCardOnCounter();
            if (heldSheet != null)
            {
                PutSheetDown(heldSheet);
                heldSheet = null;
            }
        }

        private bool TryTarget(out (ActionAt Action, int Index) target)
        {
            target = default;
            Ray ray = roomCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            if (!Physics.Raycast(ray, out RaycastHit hitInfo, 2.55f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return false;
            // Explicit hardware interactions (bolts, keys) always take priority.
            if (targets.TryGetValue(hitInfo.collider, out target)) return true;
            Transform part = hitInfo.collider.transform;
            // Only a selected whole carton enables the broad cabinet target.
            // The nearest ray hit still blocks interactions through walls or other objects.
            if (HoldingStockCarton && medicineCabinet95 != null && part.IsChildOf(medicineCabinet95))
            {
                target = (ActionAt.StockSlot, HeldCartonMedicine);
                return true;
            }
            if (frontDoor != null && frontDoor.Pivot != null && part.IsChildOf(frontDoor.Pivot))
                target = (ActionAt.StreetPanel, FrontDoor);
            else if (staff != null && staff.Pivot != null && part.IsChildOf(staff.Pivot))
                target = (ActionAt.StaffDoor, 0);
            else if (stockroomDoor != null && part.IsChildOf(stockroomDoor))
                target = (ActionAt.StockDoor, 0);
            else if (disposalDoor != null && part.IsChildOf(disposalDoor))
                target = (ActionAt.DisposalDoor, 0);
            else if (disposalMachine != null && part.IsChildOf(disposalMachine))
                target = (ActionAt.Pit, 0);
            else return false;
            return true;
        }

        private void Register(GameObject obj, ActionAt action, int index = 0)
        {
            Collider collider = obj.GetComponent<Collider>();
            collider.enabled = true;
            targets.Add(collider, (action, index));
        }

        private void Say(string line, float duration)
        {
            subtitle = line;
            subtitleUntil = Time.time + duration;
        }

        private void SetScreen(ScreenAt next)
        {
            if (screen == ScreenAt.Pause || screen == ScreenAt.TestTools)
            {
                Time.timeScale = 1;
                if (ventAudio != null && creatureWarningAt >= 0f) ventAudio.UnPause();
            }
            if (screen == ScreenAt.Dialogue && next != ScreenAt.Dialogue) EndDialogue();
            if (screen == ScreenAt.Computer && next != ScreenAt.Computer) RestoreFromTerminal();
            if (next == ScreenAt.None && screen != ScreenAt.None) reactionGraceUntil = Time.time + 1.35f;
            if (next==ScreenAt.TestTools || screen==ScreenAt.TestTools)
            {
                if (next==ScreenAt.TestTools)
                {
                    tankWheels.Pause();
                    PauseRemnantSound(true);
                }
                else
                {
                    tankWheels.UnPause();
                    PauseRemnantSound(false);
                }
            }
            if(next==ScreenAt.Title || next==ScreenAt.Results || next==ScreenAt.Departure || next==ScreenAt.Drive)StopEcho110();
            else if(next==ScreenAt.TestTools || screen==ScreenAt.TestTools)PauseEcho110(next==ScreenAt.TestTools);
            screen = next;
            SetPausePresentation(next == ScreenAt.Pause);
            if (screen == ScreenAt.Pause || screen == ScreenAt.TestTools)
            {
                Time.timeScale = 0;
                if (ventAudio != null && creatureWarningAt >= 0f) ventAudio.Pause();
            }
            LockCursor(next == ScreenAt.None);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused && !pause100 && shift != null && screen == ScreenAt.None) LockCursor(true);
        }

        private void OnDestroy()
        {
            if(hushed73 || Breach73) AudioListener.volume=sound?masterVolume:0f;
            Time.timeScale = 1;
            LockCursor(false);
            Font.textureRebuilt -= SyncWorldFont;
            ResetClosingChase137();
            ClearWindowCopy();
            foreach (BodyRecord record in bodies)
                foreach (Object asset in record.Appearance)
                    if (asset != null) Destroy(asset);
            foreach (Object resource in runtimeAssets)
                if (resource != null) Destroy(resource);
        }
    }
}
