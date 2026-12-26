using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private enum TankPhase { Collect, Due, Pickup, Transport, Fighting, Return }
        private TankPhase tankPhase;
        private int tankLoad, tankThreshold, initialLoad, initialThreshold;
        private bool rollingTank, extraBriefing;
        private Transform wasteTank;
        private readonly Transform[] tankTyres=new Transform[4];
        private AudioSource tankWheels;
        private Material tankPilot;
        private BoxCollider tankCollider;
        private bool TankCloseEnough => Flat65(controller.transform.position-wasteTank.position).magnitude<1.78f;
        private bool TankLocked => tankPhase!=TankPhase.Collect;
        private bool CollectionActive => tankPhase>=TankPhase.Pickup;

        private void BuildWasteAlley(Material brick)
        {
            SurfaceWall("West wall past collection gate",new Vector3(-14.91f,.89f,4.65f),new Vector3(5.8f,1.82f,.24f),brick);
            SurfaceWall("West wall beside collection gate",new Vector3(-6.71f,.89f,4.65f),new Vector3(4.28f,1.82f,.24f),brick);
            SurfaceWall("West service boundary",new Vector3(-12.02f,1.48f,-.27f),new Vector3(.24f,3,10.15f),brick);
            SurfaceWall("Alley behind processing annex",new Vector3(-8.81f,1.55f,-.28f),new Vector3(.19f,3.2f,10.16f),brick);
            SurfaceWall("Service court end",new Vector3(-10.40f,1.62f,-5.24f),new Vector3(3.35f,3.38f,.21f),brick);
            Material oxide=Finish109("Oxide");
            Material enamel=Finish109("Enamel");
            Material stripe=MakeMaterial(new Color32(132,129,111,255),.19f,plaster.mainTexture);
            tankPilot=MakeMaterial(Color.white,.22f,emission:.24f);
            Transform bay=Node("Collection station 03",room.transform,TankBay).transform;
            BuildCollectionYard(bay,stripe);
            TrailLamp(new Vector3(-11.64f,0,4.55f),true);
            TrailLamp(new Vector3(-11.60f,TankBay.y,-3.48f),true);
            Transform plate=Node("Waste directions",room.transform,new Vector3(-7.12f,1.39f,4.82f)).transform;
            plate.localRotation=Quaternion.Euler(0,180,0);
            Cube("Service sign",plate,Vector3.zero,new Vector3(2.6f,.51f,.05f),paintLabel);
            Sign(plate,Vector3.back*.032f,"WASTE   03     >",.058f,Cream);

            wasteTank=Node("Mobile processing tank",room.transform,TankBay).transform;
            tankCollider=Node("Parked tank collision",wasteTank,new Vector3(0,.62f,0)).AddComponent<BoxCollider>();
            tankCollider.size=new Vector3(.94f,1.04f,.93f);
            BuildOpenHopper(enamel,oxide);
            for(int i=0;i<4;i++)
            {
                float side=i%2==0?1:-1, front=i<2?1:-1;
                Vector3 p=new Vector3(side*.39f,.112f,front*.325f);
                Cube("Castor fork",wasteTank,p+Vector3.up*.103f,new Vector3(.13f,.106f,.18f),Finish109("Oxide"));
                Transform axle=Node("Axle",wasteTank,p).transform;
                tankTyres[i]=axle;
                AxisWheel("Rubber castor",axle,Vector3.zero,.216f,.049f,rubber);
                AxisWheel("Hub",axle,Vector3.right*.052f*side,.113f,.018f,brass);
                Cube("Wheel spoke",axle,Vector3.right*.073f*side,new Vector3(.01f,.095f,.017f),Finish109("Oxide"));
            }
            tankWheels=AudioAt(wasteTank,"Uneven castors",Vector3.up*.15f,true);
            tankWheels.clip=Resources.Load<AudioClip>("Remnant69/WetWheels");
            tankWheels.loop=true; tankWheels.volume=0; tankWheels.minDistance=2.15f;
        }

        private void ParkCollection()
        {
            ResetPit108();
            ResetConsumption73();
            rollingTank=extraBriefing=false;
            tankWheels.Stop(); tankWheels.volume=0; wheelSpeed69=0;
            ResetRemnantSound();
            // The player collides with the parked trolley. Queries for grabbing it ignore its own box.
            tankCollider.gameObject.layer=2;
            tankCollider.enabled=true;
            wasteTank.SetPositionAndRotation(TankBay,Quaternion.identity);
            ResetPour();
            ClearGlob();
            SetWoodsAccess(false,false);
            SetSleeveDocked(true);
            if(remnant!=null) remnant.SetActive(false);
        }

        private void BeginCollectionShift(bool advance,bool fresh)
        {
            // Build after the exterior pass so the counter key receives indoor lighting.
            if(woodsKey==null) BuildWoodsKey();
            ParkCollection();
            if(fresh)used108=false;
            stain108.SetActive(used108);
            clerkHP=ClerkMaxHP;
            shadowCooldownUntil=0f;
            if(!advance && initialThreshold>0)
            {
                tankLoad=initialLoad; tankThreshold=initialThreshold;
            }
            else if(fresh || tankThreshold==0)
            {
                tankLoad=0; tankThreshold=Random.Range(5,7);
            }
            initialLoad=tankLoad; initialThreshold=tankThreshold;
            // Crossing the threshold only schedules the next shift. Never clamp the total.
            tankPhase=tankLoad>=tankThreshold?TankPhase.Due:TankPhase.Collect;
            UpdateTankPilot();
        }

        private void CaptureCollection(CampaignSave d)
        {
            d.docked108=dock108;d.used108=used108;
            d.yardState68=true; d.forestKey68=hasWoodsKey; d.gatesOpen68=woodsUnlocked;
            d.clerkHP68=clerkHP;
            d.shadowCooldown72=Mathf.Max(0f,shadowCooldownUntil-Time.time);
            d.processingLoad=tankLoad; d.processingLimit=tankThreshold; d.collectionPhase=(int)tankPhase;
            d.initialProcessingLoad=initialLoad; d.initialProcessingLimit=initialThreshold;
            d.tankPosition=wasteTank.position; d.tankRotation=wasteTank.rotation;
        }

        private void RestoreCollection(CampaignSave d)
        {
            // A legacy v1 save inherits the new, empty tank from NewShift.
            if(d.processingLimit!=5 && d.processingLimit!=6) return;
            tankLoad=Mathf.Max(0,d.processingLoad); tankThreshold=d.processingLimit;
            initialLoad=Mathf.Max(0,d.initialProcessingLoad);
            initialThreshold=d.initialProcessingLimit==5 || d.initialProcessingLimit==6?d.initialProcessingLimit:tankThreshold;
            tankPhase=(TankPhase)d.collectionPhase;
            if(tankPhase==TankPhase.Transport || tankPhase==TankPhase.Return)
            {
                Vector3 p=d.tankPosition;
                // Old saves may have the emptied tank sitting on the pre-124 exit track.
                if(tankPhase==TankPhase.Return && Mathf.Abs(p.x-(WasteSite.x-.69f))<.32f &&
                    Mathf.Abs(p.z-(WasteSite.z+2.88f))<.42f)p=Exit108;
                p.y=Ground65(p);
                if(tankPhase==TankPhase.Return && Flat65(p-Exit108).sqrMagnitude<.035f)
                    wasteTank.SetPositionAndRotation(Exit108,Quaternion.identity);
                else wasteTank.SetPositionAndRotation(p,CartGrade(p)*Quaternion.Euler(0,d.tankRotation.eulerAngles.y,0));
                SetSleeveDocked(false);
            }
            dock108=d.docked108 && tankPhase==TankPhase.Transport;
            used108=d.used108 || tankPhase==TankPhase.Return;
            stain108.SetActive(used108);
            if(dock108)wasteTank.SetPositionAndRotation(Drop108,Quaternion.identity);
            clerkHP=d.yardState68?Mathf.Clamp(d.clerkHP68,1,ClerkMaxHP):ClerkMaxHP;
            shadowCooldownUntil=Time.time+Mathf.Clamp(d.shadowCooldown72,0f,ShadowCooldown);
            // Do not trap a legacy save that was already beyond the gate.
            bool legacyOpen=!d.yardState68 && (tankPhase==TankPhase.Return ||
                (tankPhase==TankPhase.Transport && (d.tankPosition.z>12.45f || d.feet.z>12.75f)));
            SetWoodsAccess(CollectionActive && d.forestKey68,legacyOpen || (CollectionActive && d.gatesOpen68),CollectionActive);
            UpdateTankPilot();
        }

        private void UpdateTankPilot()
        {
            Color c=TankLocked?new Color32(224,91,36,255):new Color32(108,171,115,255);
            RefreshSlurry();
            tankPilot.color=c; tankPilot.SetColor("_EmissionColor",c*.48f);
        }

        private void FinishInstructions()
        {
            if(tankPhase==TankPhase.Due)
            {
                if(!extraBriefing)
                {
                    extraBriefing=true;
                    SetWoodsAccess(false,false,true);
                    StartPhoneSpeech113(remnantPhoneCall, RemnantWarnings, RemnantPhoneTime);
                    return;
                }
                tankPhase=TankPhase.Pickup;
                extraBriefing=false;
            }
            else shift.StartService();
            callEndsAt=-1f;
            activePhoneLines=null;
            phoneAudio.Stop();
        }

        private bool NearTank => Flat65(controller.transform.position-wasteTank.position).sqrMagnitude<2.1f*2.1f &&
            ClearScareSight(roomCamera.transform.position,wasteTank.position+Vector3.up*.81f,false);
        private bool AtTip => tankPhase==TankPhase.Transport && !dock108 && Flat65(wasteTank.position-Rail108).magnitude<.95f;
        private bool AtBay => tankPhase==TankPhase.Return && Flat65(wasteTank.position-TankBay).magnitude<1.38f;

        private void UseTank()
        {
            if(tankPhase==TankPhase.Pickup)
            {
                tankPhase=TankPhase.Transport;
                SetSleeveDocked(false);
                Say(hasWoodsKey?"Tank disconnected. Follow the track to the hanging lanterns.":"Get the key beside the phone before leaving.",3f);
            }
            else if(AtTip)
            {
                Dock108();
            }
            else if(AtBay)
            {
                ParkCollection();
                tankLoad=0; tankThreshold=Random.Range(5,7);
                tankPhase=TankPhase.Collect;
                UpdateTankPilot();
                shift.StartService();
                shift.RecordIncident("Processing tank emptied and reconnected.");
            }
            else
            {
                if(!rollingTank && (HasItem || GeneratorWorkActive))
                {
                    Say("Put the item down first.",1.8f);
                    return;
                }
                if(!rollingTank && !TankCloseEnough) { Say("Move closer to the handle.",1.6f); return; }
                rollingTank=!rollingTank;
            }
            tankCollider.enabled=!rollingTank;
            if(!rollingTank) wheelSpeed69=0;
            effects.PlayOneShot(latch,.54f);
        }

        private bool TankInput()
        {
            if(dock108){
                if(Flat65(controller.transform.position-Lever108).magnitude>2.1f)return false;
                if(Input.GetKeyDown(KeyCode.E)){
                    if(CanRelease108 && (wasteTank.position-Drop108).sqrMagnitude<.001f){
                        if(!Armed111){Say(WeaponHint111,3.2f);return true;}
                        dock108=false;effects.PlayOneShot(latch,.8f);AwakenRemnant();
                    }else Say("Wait for the cart to lock, then face the red lever on the left.",1.5f);
                    return true;
                }
                return false;
            }
            if(woodsUnlocked && gateSlide<1f) SetGateSlide(Mathf.MoveTowards(gateSlide,1f,Time.deltaTime*1.32f));
            if(Input.GetKeyDown(KeyCode.E) && GateInput()) return true;
            if(!CollectionActive || tankPhase==TankPhase.Fighting) return false;
            if(rollingTank && woodsUnlocked && gateSlide<1f) return true;
            if(Input.GetKeyDown(KeyCode.E) && (rollingTank || NearTank))
            {
                UseTank();
                return true;
            }
            return rollingTank;
        }

        private static bool ClearTankStep(Vector3 from,Vector3 to)
        {
            if(!BlubGround(to) || (to.z<5.68f && to.x> -9.3f)) return false;
            Vector3 start=Flat65(from)+Vector3.up*(Ground65(from)+.73f);
            Vector3 end=Flat65(to)+Vector3.up*(Ground65(to)+.73f);
            Vector3 d=end-start;
            return !Physics.CheckSphere(end,.60f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                (d.sqrMagnitude<.000001f || !Physics.SphereCast(start,.59f,d.normalized,out _,d.magnitude,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore));
        }

        private void RollTank(Vector3 previous)
        {
            if(!rollingTank) return;
            Vector3 player=controller.transform.position;
            Vector3 old=wasteTank.position;

            // Looking around while stationary must not swing the trolley through the player.
            if(Flat65(previous-player).sqrMagnitude<.00000001f)
            {
                RippleSlurry(0); wheelSpeed69=0; return;
            }
            Vector3 gap=Flat65(old-player);
            Vector3 direction=gap.sqrMagnitude>.001f?gap.normalized:controller.transform.forward;
            Vector3 next=old;
            float delta=4.4f*Time.deltaTime;
            // Move along an arc around the clerk, including when reversing out of the bay.
            float angle=Vector3.SignedAngle(direction,controller.transform.forward,Vector3.up);
            Vector3 turn=Quaternion.AngleAxis(Mathf.Clamp(angle,-155*Time.deltaTime,155*Time.deltaTime),Vector3.up)*direction;
            float boomLength=Mathf.Lerp(1.24f,.94f,Mathf.Clamp01(Mathf.Abs(angle)/38f));
            Vector3 target=player+turn*boomLength;
            Vector3 candidate=Vector3.MoveTowards(old,Flat65(target)+Vector3.up*old.y,delta);
            if(ClearTankStep(old,candidate)) next=candidate;
            else
            {
                candidate=old+Flat65(player-previous);
                if(ClearTankStep(old,candidate)) next=candidate;
            }
            // The cart can cross the opening only once the wheels are locked to the rails.
            if(Earth108(next)<Ground65(next)-.1f && Earth108(old)>=Ground65(old)-.1f){
                controller.Move(Flat65(previous-player));
                wheelSpeed69=0;return;
            }
            next.y=Ground65(next);
            float separation=Flat65(next-player).magnitude;
            if((separation<.81f && separation<Flat65(old-previous).magnitude) || separation>1.82f || !ClearScareSight(player+Vector3.up*.95f,next+Vector3.up*.78f,false))
            {
                controller.Move(Flat65(previous-player));
                next=old;
                if(gap.magnitude>1.96f) { rollingTank=false; tankCollider.enabled=true; wheelSpeed69=0; return; }
            }
            float metres=Flat65(next-old).magnitude;
            RippleSlurry(metres);
            wasteTank.position=next;
            float yawNow=Mathf.MoveTowardsAngle(wasteTank.eulerAngles.y,controller.transform.eulerAngles.y,180*Time.deltaTime);
            wasteTank.rotation=CartGrade(next)*Quaternion.Euler(0,yawNow,0);
            foreach(var tyre in tankTyres) tyre.Rotate(Vector3.right,metres*530,Space.Self);
            wheelSpeed69=metres/Mathf.Max(.001f,Time.deltaTime);
        }

        private void DrawCollectionHud()
        {
            DrawGatePrompt();
            if(dock108){
                if(!Armed111){Caption(new Rect(155,474,970,34),WeaponHint111,17,Amber,TextAnchor.MiddleCenter);return;}
                Caption(new Rect(300,474,680,34),(wasteTank.position-Drop108).sqrMagnitude>.001f?"Positioning tank...":
                    CanRelease108?"[E] Release container":"Face the red lever on the left of the rails",17,Cream,TextAnchor.MiddleCenter);
                return;
            }
            if(!CollectionActive) return;
            if(tankPhase==TankPhase.Fighting && (RemnantOutside || consumption!=Consumption.Off) && remnantMotion!=RemnantMotion.Forming)
            {
                if(consumption!=Consumption.Off) DrawUrgency73();
                else Caption(new Rect(425,24,430,29),"THE REMNANT",19,Color.white,TextAnchor.MiddleCenter);
                Fill(new Rect(435,56,410,12),new Color32(29,13,12,242));
                Fill(new Rect(437,58,406f*remnantHP/RemnantMax,8),new Color32(148,29,30,255));
                if(remnantMotion==RemnantMotion.Slam)
                    Caption(new Rect(350,73,580,29),"GROUND SLAM   /   RUN OUT OF RANGE",16,Amber,TextAnchor.MiddleCenter);
                else if(remnantMotion==RemnantMotion.Telegraph)
                    Caption(new Rect(425,71,430,26),throwingGlob?"GLOB  /  DODGE":remnantLunge?"LUNGE":"HEAVY SWING",14,Amber,TextAnchor.MiddleCenter);
            }
            if(tankPhase!=TankPhase.Fighting && (rollingTank || NearTank))
            {
                string label=tankPhase==TankPhase.Pickup?"Disconnect tank":AtTip?"Lock tank onto rails":AtBay?"Reconnect tank":
                    rollingTank?"Release tank":"Push tank";
                if(rollingTank && Flat65(wasteTank.position-TankBay).sqrMagnitude<8f && tankPhase==TankPhase.Transport)
                    Caption(new Rect(328,443,624,28),"Back up with [S], then turn towards the street.",15,Muted,TextAnchor.MiddleCenter);
                if((!AtWoodsGate() || !hasWoodsKey) && (!woodsUnlocked || gateSlide>=1f))
                    Caption(new Rect(365,474,550,34),"[E] "+label,17,Cream,TextAnchor.MiddleCenter);
            }
            if(tankPhase==TankPhase.Fighting && remnantMotion==RemnantMotion.Forming) return;
            Vector3 target=tankPhase==TankPhase.Fighting?remnant.transform.position:
                !rollingTank?wasteTank.position:tankPhase==TankPhase.Transport?Rail108:TankBay;
            string objective=tankPhase==TankPhase.Pickup?"West alley  /  Disconnect tank":
                tankPhase==TankPhase.Fighting?(consumption!=Consumption.Off?"The Remnant":RemnantOutside?"Survive":"Sheltered  /  Return outside"):
                !rollingTank?"Retrieve tank":tankPhase==TankPhase.Transport?"Disposal pit  /  Lock tank onto rails":"West alley  /  Reconnect";
            if(!hasWoodsKey && !woodsUnlocked)
            {
                target=KeySite68;
                objective="Take the key beside the phone";
            }
            else if(NeedsWeapon111)
            {
                target=batRackTarget.transform.position;
                objective="Take the bat from the weapon rack";
            }
            else if(rollingTank && !woodsUnlocked && tankPhase==TankPhase.Transport)
            {
                target=new Vector3(GateCentres[0],0,GateZ);
                objective="Unlock the forest gate";
            }
            Vector3 dir=Flat65(target-controller.transform.position);
            float angle=Vector3.SignedAngle(controller.transform.forward,dir,Vector3.up);
            string bearing=Mathf.Abs(angle)<19?"Ahead":Mathf.Abs(angle)>145?"Behind":angle<0?"Left":"Right";
            Caption(new Rect(26,79,620,28),objective+"    "+bearing+"  "+Mathf.RoundToInt(dir.magnitude)+" m",15,Cream,TextAnchor.MiddleLeft);
        }

        private void TestCollection(int step)
        {
            StartTestNight(shift.Stage);
            tankLoad=tankThreshold;
            RefreshSlurry();
            if(step==0)
            {
                Say("Threshold reached. Processing stays open until the next shift.",5f);
                return;
            }
            initialLoad=tankLoad;
            tankPhase=TankPhase.Due;
            UpdateTankPilot();
            if(step==1)
            {
                if(!shopSwitch) ToggleShopPower();
                LookFromTestSpot(new Vector3(-2.20f,.02f,-1.34f),PhoneSite);
                return;
            }
            callAnswered=true; callEndsAt=nextPhoneRing=-1f; phoneAudio.Stop();
            if(!shopSwitch) ToggleShopPower();
            lampOn=true;
            tankPhase=TankPhase.Pickup;
            SetWoodsAccess(true,step>2);
            if(step==2)
            {
                LookFromTestSpot(TankBay+new Vector3(0,.10f,1.6f),TankBay+Vector3.up*.75f);
                return;
            }
            if(!batHeld)EquipBat();
            ammo=6;if(!gunHeld)EquipRevolver();
            SetSleeveDocked(false);
            tankPhase=TankPhase.Transport;
            wasteTank.SetPositionAndRotation(Rail108,Quaternion.identity);
            LookFromTestSpot(Rail108+Vector3.back*1.36f,Rail108+Vector3.up*.83f);
            if(step==3){Say("Press E to dock, then use the red lever.",3f);return;}
            wasteTank.position=Drop108;
            AwakenRemnant();
            if(step==4) StageConsumption73();
        }
    }
}
