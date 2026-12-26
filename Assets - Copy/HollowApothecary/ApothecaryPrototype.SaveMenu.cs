using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const string SaveKey = "HollowApothecary.Save.v1";
        private bool HasSavedShift => !FriendsBuild && PlayerPrefs.HasKey(SaveKey);
        private string saveNotice = "";
        private int pausePage;
        private bool pause100, cursor100;
        private float timeScale100, pausedAt100;
        private bool StoryPauseInput100()
        {
            if(!pause100 && screen!=ScreenAt.Drive && story93==0 && !studioActive && dream92==0 && !departureDriving)return false;
            bool esc=Input.GetKeyDown(KeyCode.Escape);
            if(pause100)
            {
                if(esc && Application.isFocused)
                {
                    if(pausePage!=0)pausePage=0;
                    else Resume100();
                }
                return true;
            }
            if(!esc && Application.isFocused)return false;
            cursor100=Cursor.lockState==CursorLockMode.Locked;
            pausedAt100=Time.unscaledTime;timeScale100=Time.timeScale;
            pause100=true;Time.timeScale=0;SetPausePresentation(true);LockCursor(false);
            return true;
        }
        private void Resume100()
        {
            if(!pause100){SetScreen(ScreenAt.None);return;}
            if(departureDriving)departureStarted+=Time.unscaledTime-pausedAt100;
            pause100=false;Time.timeScale=timeScale100;SetPausePresentation(false);
            LockCursor(cursor100);
        }
        private void ExitScene100()
        {
            if(pause100)
            {
                Resume100();
                if(dream92!=0){Leave92(false);return;}
                if(studioActive){EndStudio(false);return;}
            }
            ShowTitle();
        }
        private RetroPauseBlur pauseBlur;
        private GUIStyle retroMenu, retroHeading, retroResult, retroShadow;
        private float departureStarted;
        private bool departureDriving;

        [Serializable] private sealed class PropSave
        {
            public int kind,index;
            public Vector3 position;
            public Quaternion rotation;
            public PropSave(int k,int i,Vector3 p,Quaternion r) { kind=k;index=i;position=p;rotation=r; }
        }
        [Serializable] private sealed class WindowSave
        {
            public bool shattered;
            // Legacy barricade health is intentionally ignored when loading.
            public int[] health;
        }
        [Serializable] private sealed class CampaignSave
        {
            public int version=1;
            public bool firstBlackoutSeen143;
            public int processingLoad, processingLimit, initialProcessingLoad, initialProcessingLimit, collectionPhase;
            public bool yardState68, forestKey68, gatesOpen68;
            public int clerkHP68;
            public bool docked108,used108,heard110,planned111;
            public float remaining111;
            public float shadowCooldown72;
            public Vector3 tankPosition;
            public Quaternion tankRotation;
            public ApothecaryShift.ShiftSave shift;
            public Vector3 feet;
            public float yaw,pitch,stockAngle,frontAngle,staffAngle,disposalAngle;
            public bool disposalOpen;
            public bool shop,torch,desk,frontOpen,frontLocked,staffOpen,staffLocked,stockOpen,staffKey,fax;
            public bool gun,bat,openingGun,sabotageStarted,bloodUsed,forestUsed,customerAtDesk;
            public int gunSlot,batSlot,selected,ammo,openingAmmo,wallet,deliveredAmmo,openingDeliveredAmmo,orderFuel,orderAmmo,spending;
            public int[] orders,delivery,openingDelivery;
            public string[] openingReviews;
            public PropSave[] floor,cartons,openingFloor,openingCartons;
            public CartonPlacement[] reserveCartonLayout, deliveryCartonLayout, openingReserveLayout, openingDeliveryLayout;
            public PropSave mop,openingMop;
            public bool mopOnFloor,openingMopOnFloor;
            public WindowSave[] windows;
            public int remainingAttacksPlusOne;
        }

        private void SetPausePresentation(bool active)
        {
            if (roomCamera == null) return;
            if (active && pauseBlur == null) pauseBlur = roomCamera.gameObject.AddComponent<RetroPauseBlur>();
            if (pauseBlur != null) pauseBlur.enabled = active;
            AudioListener.pause = active;
            if (active) { pausePage=0; saveNotice=""; }
        }

        private void PrepareRetroMenu()
        {
            if(retroMenu!=null) return;
            retroMenu=new GUIStyle(GUIStyle.none) { font=menuFont, fontSize=30, alignment=TextAnchor.MiddleLeft };
            retroMenu.normal.textColor=Color.white;
            retroMenu.hover.textColor=new Color32(223,239,218,255);
            retroMenu.active.textColor=new Color32(174,218,182,255);
            retroHeading=new GUIStyle(GUIStyle.none) { font=titleFont, fontSize=64, alignment=TextAnchor.MiddleLeft };
            retroHeading.normal.textColor=Color.white;
            retroResult=new GUIStyle(GUIStyle.none) { font=menuFont, fontSize=36, alignment=TextAnchor.MiddleLeft };
            retroResult.normal.textColor=Color.white;
            retroShadow=new GUIStyle(retroResult); retroShadow.normal.textColor=Color.black;
        }
        private bool RetroMenuItem(float x,float y,string value,int size=30)
        {
            retroMenu.fontSize=size;
            var r=new Rect(x,y,440,48);
            if(r.Contains(Event.current.mousePosition)) Fill(new Rect(x-13,y+10,3,28),Color.white);
            return GUI.Button(r,value,retroMenu);
        }
        private void DrawRetroPause()
        {
            PrepareRetroMenu();
            Fill(new Rect(0,0,1280,720),new Color(.015f,.018f,.02f,.43f));
            if(titleFade!=null) GUI.DrawTexture(new Rect(-16,0,910,720),titleFade);
            GUI.Label(new Rect(68,78,820,88),"The Hollow",retroHeading);
            GUI.Label(new Rect(65,151,850,92),"Apothecary",retroHeading);
            Label(74,250,650,32,"PAUSED   /   NIGHT "+(studioActive||dream92!=0?HomeNight:shift.Stage+1),17,Color.white);
            if(pausePage==1)
            {
                Label(74,305,650,38,"Quota: "+(shift.QuotaCents==0?"None":Dollars(shift.QuotaCents)),26,Color.white,true);
                Label(74,347,650,34,"Earned tonight: "+Dollars(shift.TakingsCents),23,Color.white);
                Label(74,385,650,34,"Carried in: "+Dollars(shift.QuotaCarryInCents),23,Color.white);
                Label(74,423,650,34,"Supply orders: -"+Dollars(shift.QuotaSpendingCents),23,Color.white);
                Label(74,461,690,34,shift.QuotaMet?"Quota met":"Remaining: "+Dollars(shift.QuotaRemainingCents),24,Color.white,true);
                Label(74,499,690,34,"Surplus available: "+Dollars(shift.QuotaCarryOutCents),23,Color.white);
                if(shift.FuelAccount>0) Label(74,535,690,30,"Emergency fuel charged to surplus: "+Dollars(shift.FuelPaid)+"   /   Due: "+Dollars(shift.FuelAccount-shift.FuelPaid),18,Color.white);
                if(RetroMenuItem(74,571,"Back",26)) pausePage=0;
                return;
            }
            if(pausePage==2)
            {
                Label(74,315,550,32,"Master volume  "+Mathf.RoundToInt(masterVolume*100)+"%",19,Color.white);
                float volume=GUI.HorizontalSlider(new Rect(76,350,333,20),masterVolume,0,1);
                if(Mathf.Abs(volume-masterVolume)>.0001f) ChangeAudioVolume(volume);
                Label(74,390,550,30,"Mouse sensitivity",19,Color.white);
                mouseSpeed=GUI.HorizontalSlider(new Rect(76,424,333,20),mouseSpeed,.7f,4.6f);
                Label(74,465,550,30,"Brightness",19,Color.white);
                brightness=GUI.HorizontalSlider(new Rect(76,499,333,20),brightness,.65f,1.5f);
                if(RetroMenuItem(74,555,"Back",26)) pausePage=0;
                return;
            }
            if(pausePage==3)
            {
                Label(74,315,750,54,FriendsBuild
                    ? "Return to the main menu? You will start over on Night 1."
                    : "Return to the main menu? Unsaved progress will be lost.",23,Color.white);
                if(RetroMenuItem(74,400,"End game",30)) { saveNotice=""; ExitScene100(); }
                if(RetroMenuItem(74,456,"Back",26)) pausePage=0;
                return;
            }
            if(RetroMenuItem(74,302,"Continue")) Resume100();
            if(!FriendsBuild && RetroMenuItem(74,356,"Save")) SaveCurrentShift();
            int y = FriendsBuild ? 356 : 410;
            if(RetroMenuItem(74,y,"Quota")) pausePage=1;
            if(RetroMenuItem(74,y+54,"Settings")) pausePage=2;
            if(RetroMenuItem(74,y+108,"End game")) pausePage=3;
            if(!string.IsNullOrEmpty(saveNotice)) Label(74,590,950,64,saveNotice,18,Color.white);
        }
        private string SaveBlockReason()
        {
            if(pause100) return "Save at the pharmacy after the scene.";
            if(testMode) return "Test mode cannot overwrite your campaign save.";
            if(shift.Mode==TurnMode.Finished) return "This shift has ended.";
            if(ClosingChaseActive137) return "Get back inside and turn on the lights before saving.";
            if(tankPhase==TankPhase.Fighting) return "Finish the Remnant encounter before saving.";
            if(rollingTank) return "Release the processing tank before saving.";
            if(HorrorSceneInProgress || SafeScareInProgress || hatchScareActive || generatorSabotage || shadowRetaliationAt>=0f)
                return "Wait until the danger has passed before saving.";
            if(!AllBodiesBuried) return "Clear the bodies before saving.";
            if(HasItem || pockets[1-selectedSlot].Occupied || stagedMedicine!=null || deliverySlide!=null || GeneratorWorkActive)
                return "Put away or drop items and finish any transaction before saving.";
            if(callEndsAt>0f || faxEndsAt>0f) return "Finish the current phone call or fax before saving.";
            return null;
        }
        private void SaveCurrentShift()
        {
            if(FriendsBuild) return;
            string reason=SaveBlockReason();
            if(reason!=null) {saveNotice=reason;return;}
            try
            {
                var d=new CampaignSave { firstBlackoutSeen143=firstBlackoutSeen143, shift=shift.CaptureShift(),feet=controller.transform.position,yaw=yaw,pitch=pitch,
                    shop=shopSwitch,torch=lampOn,desk=deskLampOn,frontOpen=frontDoor.Open,frontLocked=frontDoor.Locked,
                    staffOpen=staff.Open,staffLocked=staff.Locked,stockOpen=stockroomDoorOpen,stockAngle=stockroomDoorAngle,
                    frontAngle=frontDoor.Position,staffAngle=staff.Position,staffKey=hasStaffKey,fax=faxPrinted,
                    disposalOpen=disposalDoorOpen,disposalAngle=disposalDoorAngle,
                    gun=gunHeld,bat=batHeld,gunSlot=revolverSlot,batSlot=batSlot,selected=selectedSlot,
                    ammo=ammo,openingAmmo=openingAmmo,wallet=wallet,deliveredAmmo=deliveredAmmo,openingDeliveredAmmo=openingDeliveredAmmo,
                    orderFuel=orderFuel,orderAmmo=orderAmmo,spending=supplySpending,orders=(int[])orders.Clone(),delivery=(int[])delivery.Clone(),
                    openingDelivery=(int[])openingDelivery.Clone(),openingReviews=openingReviews==null?null:new List<string>(openingReviews).ToArray(),
                    openingGun=openingArmed,sabotageStarted=nightSabotageStarted,bloodUsed=bloodEventUsed,heard110=this.heard110,planned111=true,remaining111=wait111,forestUsed=forestScreamPlayed,
                    customerAtDesk=VisitorReachable };
                CaptureCollection(d);
                d.reserveCartonLayout=CaptureReserveCartons(); d.deliveryCartonLayout=CaptureDeliveryCartons();
                d.openingReserveLayout=openingReserveCartons; d.openingDeliveryLayout=openingDeliveryCartons;
                var props=new List<PropSave>();
                foreach(var f in floorItems.Values) props.Add(new PropSave((int)f.Kind,f.Index,f.Model.transform.position,f.Model.transform.rotation));
                d.floor=props.ToArray(); props.Clear();
                for(int i=0;i<deliveryBoxes.Length;i++) if(delivery[i]>0 && deliveryBoxes[i]!=null && IsOnFloor(deliveryBoxes[i].Model))
                    props.Add(new PropSave(0,i,deliveryBoxes[i].Model.transform.position,deliveryBoxes[i].Model.transform.rotation));
                d.cartons=props.ToArray(); props.Clear();
                if(IsOnFloor(mopStand)) { d.mopOnFloor=true; d.mop=new PropSave(0,0,mopStand.transform.position,mopStand.transform.rotation); }
                foreach(var f in openingItems) props.Add(new PropSave((int)f.kind,f.index,f.at,f.facing));
                d.openingFloor=props.ToArray(); props.Clear();
                foreach(var f in openingCartons) props.Add(new PropSave(0,f.Key,f.Value.at,f.Value.facing));
                d.openingCartons=props.ToArray();
                if(openingMop.HasValue) { d.openingMopOnFloor=true; d.openingMop=new PropSave(0,0,openingMop.Value.at,openingMop.Value.facing); }
                var windows=new List<WindowSave>();
                foreach(var w in boardWindows) windows.Add(new WindowSave {shattered=w.Shattered,health=Array.Empty<int>()});
                d.windows=windows.ToArray();
                d.remainingAttacksPlusOne=plannedAttacks91+1;
                PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(d)); PlayerPrefs.Save();
                saveNotice="Game saved. You can continue from the main menu.";
            }
            catch(Exception e) { Debug.LogWarning("Save failed: "+e.Message); saveNotice="Save failed. Your previous save has not been deliberately cleared."; }
        }
        private void RestoreSavedShift()
        {
            if(FriendsBuild) return;
            CampaignSave d;
            ApothecaryShift restored;
            try
            {
                d=JsonUtility.FromJson<CampaignSave>(PlayerPrefs.GetString(SaveKey));
                if(d==null || d.version!=1 || d.shift==null || d.shift.mode==(int)TurnMode.Finished ||
                    d.orders==null || d.delivery==null || d.openingDelivery==null ||
                    d.orders.Length!=orders.Length || d.delivery.Length!=delivery.Length || d.openingDelivery.Length!=openingDelivery.Length)
                    throw new ArgumentException("Incompatible save");
                restored=ApothecaryShift.RestoreShift(d.shift);
            }
            catch(Exception e) {Debug.LogWarning(e.Message);saveNotice="Cannot load this save. Start a new game or restore a valid save.";return;}
            StopDeparturePresentation(); titleFacadeFill.enabled=false; titleAudio.Stop();
            testMode=false;
            // Rebuild ordinary night state before applying persistent progress.
            NewShift(testNight:d.shift.stage);
            shift=restored; session=shift.Stage+1;
            RestoreCollection(d);
            openingReviews=d.openingReviews; openingAmmo=d.openingAmmo; openingDeliveredAmmo=d.openingDeliveredAmmo;
            wallet=Mathf.Max(0,d.wallet); ammo=d.ammo; deliveredAmmo=d.deliveredAmmo; orderFuel=d.orderFuel; orderAmmo=d.orderAmmo; supplySpending=Mathf.Max(0,d.spending);
            // Older saves already store the opening wallet and this shift's spending.
            shift.SetQuotaFunds(wallet, supplySpending);
            Array.Copy(d.orders,orders,orders.Length); Array.Copy(d.delivery,delivery,delivery.Length); Array.Copy(d.openingDelivery,openingDelivery,openingDelivery.Length);
            ResetDeliveryCartons(); RefreshAmmoDelivery(); RefreshStock();
            openingItems.Clear(); if(d.openingFloor!=null) foreach(var f in d.openingFloor)
                if(!IsRackWeapon((LooseKind)f.kind)) openingItems.Add(((LooseKind)f.kind,f.index,f.position,f.rotation));
            openingCartons.Clear(); if(d.openingCartons!=null) foreach(var f in d.openingCartons) openingCartons[f.index]=(f.position,f.rotation);
            openingMop=null;
            if(d.openingMopOnFloor && d.openingMop!=null) openingMop=(d.openingMop.position,d.openingMop.rotation);
            openingArmed=d.openingGun;
            if(d.floor!=null) foreach(var f in d.floor) PlaceLoose((LooseKind)f.kind,f.index,null,f.position,f.rotation,false);
            if(d.cartons!=null) foreach(var f in d.cartons) if(delivery[f.index]>0 && deliveryBoxes[f.index]!=null)
                ActivateFloorPhysics(deliveryBoxes[f.index].Model,deliveryBoxes[f.index].Target,f.position,f.rotation,false);
            if(d.openingReserveLayout!=null) openingReserveCartons=d.openingReserveLayout;
            if(d.openingDeliveryLayout!=null) openingDeliveryCartons=d.openingDeliveryLayout;
            RestoreCartonLayout(d.reserveCartonLayout,d.deliveryCartonLayout);
            if(d.mopOnFloor && d.mop!=null) ActivateFloorPhysics(mopStand,mopPickup,d.mop.position,d.mop.rotation,false);
            gunHeld=d.gun; revolverSlot=d.gunSlot; batHeld=d.bat; batSlot=d.batSlot; selectedSlot=Mathf.Clamp(d.selected,0,1);
            revolverStored.SetActive(!gunHeld && !HasLooseKind(LooseKind.Revolver)); revolverInHand.SetActive(ActiveGun); RefreshBatRack(); batInHand.SetActive(ActiveBat);
            RestoreDoor(frontDoor,d.frontOpen,d.frontLocked,d.frontAngle); RestoreDoor(staff,d.staffOpen,d.staffLocked,d.staffAngle);
            stockroomDoorOpen=d.stockOpen; stockroomDoorAngle=d.stockAngle; stockroomDoor.localRotation=Quaternion.Euler(0,d.stockAngle,0);
            disposalDoorOpen=d.disposalOpen; disposalDoorAngle=Mathf.Clamp(d.disposalAngle,0f,87f);
            disposalDoor.localRotation=Quaternion.Euler(0,disposalDoorAngle,0);
            hasStaffKey=d.staffKey; staffKey.SetActive(!hasStaffKey);
            // Repair panes in pre-120 saves. Their old broken state would otherwise
            // bypass the indoor/outdoor combat restriction and leave invisible glass.
            ResetBoardWindows();
            shopSwitch=d.shop; deskLampOn=d.desk; wallRocker.localRotation=Quaternion.Euler(shopSwitch?13f:-13f,0,0);
            callAnswered=CollectionActive || shift.Mode!=TurnMode.Arrival; callEndsAt=-1f; nextPhoneRing=Time.time+.2f;
            faxPrinted=d.fax; faxPage.SetActive(faxPrinted); faxStatus.text=faxPrinted?"REPORT PRINTED":"END OF SHIFT FAX";
            ResetFirstBlackout143(false); firstBlackoutSeen143=d.firstBlackoutSeen143;
            ResetPowerQuest(); nightSabotageStarted=d.sabotageStarted; bloodEventUsed=d.bloodUsed; heard110=d.planned111 && d.heard110;if(d.planned111)wait111=d.remaining111; forestScreamPlayed=d.forestUsed;
            if(d.remainingAttacksPlusOne>0) plannedAttacks91=Mathf.Clamp(d.remainingAttacksPlusOne-1,0,maximumAttacks91[shift.Stage]);
            Vector3 savedFeet=d.feet;
            if(InWestYard(savedFeet)) savedFeet.y=Ground65(savedFeet)+.035f;
            if(!woodsUnlocked && savedFeet.z>=12.82f)
                savedFeet=new Vector3(-10.35f,.04f,11.25f);
            // Hotfix 49/50 placed this annex behind the rear wall; those floors no longer exist.
            if(savedFeet.z<StockroomFront && savedFeet.z>DisposalBack &&
                ((savedFeet.x>2.16f && savedFeet.x<4.56f)||(savedFeet.x>-4.56f && savedFeet.x<-1.78f)))
                savedFeet=new Vector3(-3.65f,.03f,DisposalDoorZ);
            controller.enabled=false; controller.transform.position=safeFeet=savedFeet; yaw=d.yaw; pitch=d.pitch;
            controller.transform.rotation=Quaternion.Euler(0,yaw,0); controller.enabled=true; fallingSpeed=0;
            roomCamera.transform.localPosition=Vector3.up*1.66f; roomCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
            roomCamera.fieldOfView=62; roomCamera.farClipPlane=27;
            lampOn=d.torch; UpdateFlashlight(); subtitle=""; firstTipsUntil=0; lastDamage=shift.Damage;
            if(shift.Mode==TurnMode.Customer)
            {
                RefreshMode();
                // Restore an already waiting customer at the service point, instead of forcing a second entrance.
                if(d.customerAtDesk)
                {
                    visitor.transform.position=VisitorAtDesk; visitor.transform.localRotation=Quaternion.identity;
                    visitorStreetApproach=visitorStreetLeaving=false;
                    visitorArrived=coming=rangBell=true; walkPhase=walkWeight=0f;
                    examinationTarget.enabled=handTarget.enabled=true;
                    PresentPaper(shift.Current); PresentVisitCard(shift.Current,unexpected:true);
                    StopCustomerSpeech(); subtitle="";
                }
            }
            else {previousMode=shift.Mode; visitor.SetActive(false); nextCustomerAt=-1f;}
            saveNotice=""; SetScreen(ScreenAt.None);
        }
        private void RestoreDoor(Closure door,bool open,bool locked,float angle)
        {
            door.Open=open; door.Locked=locked; door.Position=angle; door.BoltAmount=locked?1f:0f;
            door.Pivot.localRotation=Quaternion.Euler(0,door.ClosedYaw+angle,0);
            door.Bolt.localPosition=door.BoltRest+Vector3.right*(door.BoltAmount*door.Throw);
            door.LockFlag.sharedMaterial=locked?lockedHardware:unlockedHardware;
        }

        private void StartDeparturePresentation()
        {
            departureStarted=Time.unscaledTime;
            auditScroll=Vector2.zero;
            PrepareDepartureAudit();
            departureDriving=!shift.Aborted;
            SetScreen(ScreenAt.Results);
            if(!departureDriving) return;
            SetMains(false); shopSwitch=false;
            examinationLamp.enabled=paperFill.enabled=false;
            if(torchModel!=null) torchModel.SetActive(false);
            if(playerGrip!=null) playerGrip.SetActive(false);
            if(rightGrip!=null) rightGrip.SetActive(false);
            if(revolverInHand!=null) revolverInHand.SetActive(false);
            if(batInHand!=null) batInHand.SetActive(false);
            titleFacadeFill.enabled=false; parkedCar.gameObject.SetActive(false); arrivalCar.SetActive(true); driveFill.enabled=true;
            EnsureDepartureRoad();
            departureRoad.SetActive(true);
            roomCamera.farClipPlane=43f; roomCamera.fieldOfView=52f;
            titleAudio.Stop(); titleAudio.clip=generatorAudio.clip; titleAudio.pitch=1.34f; titleAudio.volume=.44f; titleAudio.loop=true; titleAudio.Play();
            UpdateDepartureDrive();
        }
        private void UpdateDepartureDrive()
        {
            if(!departureDriving)return;
            // The camera and car stay steady. Only scenery moves; chunks recycle past the far clip plane.
            float travelled=(Time.unscaledTime-departureStarted)*9.4f;
            UpdateDepartureRoad(travelled);
            Vector3 car=DepartureRoadOrigin;
            arrivalCar.transform.SetPositionAndRotation(car,Quaternion.identity);
            roomCamera.transform.SetPositionAndRotation(car+new Vector3(1.26f,9.2f,.95f),Quaternion.Euler(87f,0,0));
            driveFill.transform.position=car+Vector3.up*10f;
        }
        private void StopDeparturePresentation()
        {
            if(!departureDriving)return;
            departureDriving=false;
            if(departureRoad!=null) departureRoad.SetActive(false);
            arrivalCar.SetActive(false); parkedCar.gameObject.SetActive(true); driveFill.enabled=false; titleAudio.Stop();
            roomCamera.farClipPlane=27f;
        }
        private void ResultLine(float x,float y,string value,float delay,int size)
        {
            float age=Time.unscaledTime-departureStarted-delay;
            if(age<0)return;
            float alpha=Mathf.Clamp01(age/.4f);
            int length=Mathf.Min(value.Length,Mathf.FloorToInt(age*43f)+1);
            retroResult.fontSize=retroShadow.fontSize=size; Color old=GUI.color; GUI.color=new Color(1,1,1,alpha);
            GUI.Label(new Rect(x+2,y+2,1120,66),value.Substring(0,length),retroShadow);
            GUI.Label(new Rect(x,y,1120,66),value.Substring(0,length),retroResult); GUI.color=old;
        }
        private void DrawDepartureResults()
        {
            PrepareRetroMenu();
            float age=Time.unscaledTime-departureStarted;
            if(departureDriving)
                Fill(new Rect(0,0,1280,720),new Color(0,0,0,.24f+.76f*(1f-Mathf.Clamp01(age/.6f))));
            else Fill(new Rect(0,0,1280,720),new Color(0,0,0,.82f));
            ResultLine(64,46,"NIGHT "+(shift.Stage+1)+(shift.Aborted?" — FAILED":" — COMPLETE"),.25f,40);
            ResultLine(64,103,"CARRIED IN     " + Dollars(shift.QuotaCarryInCents),.65f,23);
            ResultLine(64,139,"SALES               +" + Dollars(shift.SalesCents),1.1f,23);
            ResultLine(64,175,"BONUSES          +" + Dollars(shift.BonusCents),1.55f,23);
            ResultLine(64,211,"PENALTIES        -" + Dollars(shift.PenaltyCents),2f,23);
            ResultLine(64,247,"EARNED TONIGHT     " + Dollars(shift.TakingsCents),2.5f,24);
            ResultLine(64,288,"SUPPLY ORDERS     -" + Dollars(shift.QuotaSpendingCents),3f,22);
            ResultLine(64,323,"QUOTA     " + (shift.QuotaCents==0?"NONE":"-"+Dollars(shift.QuotaCents)),3.45f,22);
            if(shift.FuelAccount>0)
            {
                int paid=shift.Passed ? shift.FuelPaid : 0;
                ResultLine(64,358,"FUEL PAID   -"+Dollars(paid)+"    /    DUE   "+Dollars(shift.FuelAccount-paid),4f,20);
                ResultLine(64,388,"Previous due "+Dollars(shift.OpeningFuelAccount)+"   +   "+shift.EmergencyCans+" emergency cans at "+Dollars(FuelPrice),4.3f,17);
            }
            string result=shift.Aborted?"YOU DID NOT SURVIVE":shift.Fired?"QUOTA NOT MET — YOU ARE FIRED":shift.CampaignComplete?"FINAL SHIFT COMPLETE":shift.QuotaCents==0?"NO QUOTA TONIGHT":"QUOTA MET";
            ResultLine(64,432,result,5.1f,25);
            if(shift.Passed)
                ResultLine(64,478,(shift.FinalNight?"FINAL SURPLUS    ":"CARRY TO NEXT SHIFT    ")+Dollars(shift.QuotaCarryOutCents),6f,26);
            DrawDepartureAudit(age);
            if(age<8.2f)return;
            if(shift.Aborted)
            {
                if(RetroMenuItem(64,550,"Restart this shift")) NewShift(false);
                if(RetroMenuItem(64,607,"Main menu",25)) ShowTitle();
            }
            else if(shift.Fired || shift.CampaignComplete)
            {
                if(RetroMenuItem(64,550,"Main menu")) ShowTitle();
            }
            else if(RetroMenuItem(64,550,"Return Home",34)) BeginStudio(true);
        }
    }
}
