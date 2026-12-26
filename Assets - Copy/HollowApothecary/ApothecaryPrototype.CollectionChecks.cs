#if UNITY_EDITOR
using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        [UnityEditor.MenuItem("Hollow Apothecary/Run Hotfix 108 checks in Test Mode")]
        private static void RunCollectionChecks()
        {
            var game=UnityEngine.Object.FindFirstObjectByType<ApothecaryPrototype>();
            if(!Application.isPlaying || game==null || !game.testMode || game.screen!=ScreenAt.None)
            {
                Debug.LogWarning("Enter a Test Mode night and close the test menu before running the collection checks.");
                return;
            }
            game.ProbeCollection();
        }

        private static void CheckCollection(bool ok,string condition)
        {
            if(!ok) throw new System.InvalidOperationException("Hotfix 73 check failed: "+condition);
        }

        private void ProbeConsumption73()
        {
            TestCollection(4);
            Physics.SyncTransforms();
            CheckCollection(consumption==Consumption.Roar && remnantHP==50 && !globInFlight,"phase transition at half health");
            AdvanceGoal73(Turn73+.01f);
            CheckCollection(Rushing73 && Mathf.Approximately(Pace73,1.4f),"rush after roar");
            CheckCollection(BlubNearest(ExitCurve124(1f,out _),true)>=0,"forest path from the new crawl exit to the pharmacy");
            CheckCollection(BlubLine(remnant.transform.position,Approach73),"street test route clear");
            remnantHP=40;
            ReactToHit73();
            AdvanceGoal73(2.4f);
            remnantHP=20;
            ReactToHit73();
            CheckCollection(consumption==Consumption.Counter && Mathf.Approximately(phase73,2.4f),"counter cannot be extended");
            AdvanceGoal73(1.61f);
            CheckCollection(Rushing73 && Mathf.Approximately(Pace73,1.61f),"critical health sprint");
            remnant.transform.position=Approach73;
            AdvanceGoal73(.01f);
            AdvanceGoal73(6.91f);
            CheckCollection(consumption==Consumption.Wrap && hushed73 && tissue73.activeSelf,"last chance");
            CheckCollection(membrane73.bounds.size.x>9f && membrane73.bounds.size.y>3f,"both windows covered");
            LookFromTestSpot(new Vector3(.25f,.03f,10.64f),Core73);
            Physics.SyncTransforms();
            CheckCollection(HitRemnant(14,false) && remnantHP==0 && !hushed73 && !Breach73,"last hit cancels blast");
            blubAge=1.6f;
            AnimateRemnant();
            CheckCollection(tankPhase==TankPhase.Return && !facade73.activeSelf,"rescue clears the facade");
            TestCollection(4);
            Physics.SyncTransforms();
            AdvanceGoal73(Turn73+.01f);
            remnant.transform.position=Approach73;
            AdvanceGoal73(.01f);
            AdvanceGoal73(Wrap73+.01f);
            CheckCollection(Breach73 && shift.Aborted && screen==ScreenAt.Results && spray73.activeSelf,"timeout loses shift");
            detonation73-=1.1f;
            UpdateBlast73();
            CheckCollection(roomCamera.transform.localPosition.y<.35f && pauseBlur.enabled,"fall and blur");
            NewShift(false);
            CheckCollection(!Breach73 && !hushed73 && !facade73.activeSelf && !pauseBlur.enabled &&
                tankPhase==TankPhase.Due && clerkHP==ClerkMaxHP,"clean restart with collection still due");
        }

        private void ProbeCollection()
        {
            int original=shift.Stage;
            try
            {
                StartTestNight(original);
                Physics.SyncTransforms();
                CheckCollection(tankWheels.clip!=null && tankWheels.clip.name=="WetWheels" && tankWheels.loop,"trolley audio");
                CheckCollection(!woodsKey.activeSelf && !woodsUnlocked && gateStops[0].enabled && gateStops[1].enabled,"locked before notice");
                CheckCollection(ClerkMaxHP==100 && GlobDamage==20 && HeavyDamage==25 && LungeDamage==35,"health tuning");
                CheckCollection(Mathf.Abs(Ground65(TankBay)-TankBay.y)<.001f && TankBay.y<-.50f,"sunken landing");
                for(int threshold=5;threshold<=6;threshold++)
                {
                    tankPhase=TankPhase.Collect; tankThreshold=threshold; tankLoad=threshold-1;
                    BeginCollectionShift(true,false);
                    CheckCollection(!TankLocked && tankLoad==threshold-1,"partial load crosses nights");
                    for(int i=0;i<4;i++)
                    {
                        tankLoad++;
                        CheckCollection(!TankLocked && !CollectionActive,"overflow remains available");
                    }
                    var save=new CampaignSave();
                    CaptureCollection(save);
                    tankLoad=0;
                    RestoreCollection(JsonUtility.FromJson<CampaignSave>(JsonUtility.ToJson(save)));
                    CheckCollection(!TankLocked && tankLoad==threshold+3 && tankThreshold==threshold,"save preserves overflow");
                    BeginCollectionShift(true,false);
                    CheckCollection(tankPhase==TankPhase.Due && TankLocked,"only the following night locks");
                    FinishInstructions();
                    CheckCollection(extraBriefing && callEndsAt>Time.time && woodsKey.activeSelf,"key with owner message");
                    LookFromTestSpot(new Vector3(-2.4f,.02f,-1.34f),KeySite68);
                    CheckCollection(GateInput() && hasWoodsKey && !woodsKey.activeSelf,"take counter key");
                    FinishInstructions();
                    CheckCollection(tankPhase==TankPhase.Pickup && callEndsAt<0,"one extra message");
                    tankLoad=0;
                    BeginCollectionShift(false,false);
                    CheckCollection(tankPhase==TankPhase.Due && tankLoad==threshold+3,"retry restores opening amount");
                }
                TestCollection(2);
                UseTank();
                CheckCollection(tankPhase==TankPhase.Transport,"disconnected");
                CheckCollection(contentsMesh.bounds.Contains(new Vector3(0,1.049f,0)),"full level in mesh bounds");
                CheckCollection(slurryMaterial.mainTexture!=SurfaceTexture("BlubSkin66"),"continuous contents texture");
                Vector3 gate=new Vector3(GateCentres[0],0,GateZ);
                LookFromTestSpot(gate+Vector3.back*1.65f,gate+Vector3.up);
                Physics.SyncTransforms();
                CheckCollection(!ClearTankStep(gate+Vector3.back,gate),"locked cart path");
                CheckCollection(GateInput() && !woodsUnlocked,"unarmed gate refusal");
                ammo=6;if(!gunHeld)EquipRevolver();
                CheckCollection(!Armed111 && gunHeld,"loaded revolver alone is insufficient");
                CheckCollection(GateInput() && !woodsUnlocked,"refuse gate with revolver alone");
                StowRevolver();
                if(!batHeld)EquipBat();
                CheckCollection(Armed111 && !gunHeld,"bat without revolver accepted");
                CheckCollection(GateInput() && woodsUnlocked,"unlock with key and bat only");
                ammo=6;EquipRevolver();
                SetGateSlide(1f);
                Physics.SyncTransforms();
                CheckCollection(!gateStops[0].enabled && !gateStops[1].enabled,"both gates open");
                CheckCollection(!BlubLine(new Vector3(0,0,10),new Vector3(0,0,16)),"rail blocks pursuit");
                CheckCollection(BlubLine(gate+Vector3.back*2.7f,gate+Vector3.forward*2.7f),"clear gate for pursuit");
                Vector3 last=TankBay;
                for(int i=0;i<=70;i++)
                {
                    Vector3 next=Vector3.Lerp(TankBay,Trails65[0][0],i/70f);
                    CheckCollection(ClearTankStep(last,next),"path out of west alley at "+next);
                    last=next;
                }
                foreach(Vector3[] trail in Trails65)
                {
                    for(int i=1;i<trail.Length;i++)
                        CheckCollection(ClearTankStep(trail[i-1],trail[i]),"track to "+trail[i]);
                }
                wasteTank.position=Rail108;
                var snapshot=new CampaignSave();
                CaptureCollection(snapshot);
                ParkCollection();
                RestoreCollection(JsonUtility.FromJson<CampaignSave>(JsonUtility.ToJson(snapshot)));
                CheckCollection(AtTip && slurryTop.activeSelf && woodsUnlocked && hasWoodsKey,"tank and access restored");
                Physics.SyncTransforms();
                LookFromTestSpot(WasteSite+Vector3.back*3,WasteSite);
                UseTank();
                CheckCollection(dock108 && tankPhase==TankPhase.Transport,"docked without automatic release");
                CaptureCollection(snapshot);
                ParkCollection();
                RestoreCollection(JsonUtility.FromJson<CampaignSave>(JsonUtility.ToJson(snapshot)));
                CheckCollection(dock108 && Vector3.Distance(wasteTank.position,Drop108)<.01f,"docked save and restore");
                CheckCollection(Lever108.x<Rail108.x && Mathf.Abs(Rail108.x-Drop108.x)<.001f &&
                    Mathf.Abs(Drop108.x-Exit108.x)<.001f,"left release beside straight offset rails");
                CheckCollection(Earth108(WasteSite+new Vector3(.65f,0,-.14f))<WasteSite.y-.95f,
                    "deeper right basin");
                CheckCollection(!ClearDisposalTrack124(Rail108,Rail108) &&
                    !ClearDisposalTrack124(WasteSite+Vector3.right*3f,WasteSite+Vector3.left*5f) &&
                    ClearDisposalTrack124(WasteSite+Vector3.right*3f,WasteSite+new Vector3(3,0,-6)),
                    "boss routing avoids the gantry");
                dock108=false; AwakenRemnant();
                CheckCollection(remnant.activeSelf && (remnantBones135!=null ? blubMesh.vertexCount==67951 && blubMesh.triangles.Length==240000 : blubMesh.vertexCount==8830 && blubMesh.triangles.Length==40320),"GLB geometry");
                CheckCollection(blubTell!=null && growth69.clip!=null && roar69.clip!=null && chase69.clip!=null && chase69.loop && blubDeath!=null && System.Array.TrueForAll(blubPull,x=>x!=null),"monster audio");
                CheckCollection(remnantSkin.mainTexture!=null && remnantSkin.GetTexture("_BumpMap")!=null,"skin maps");
                blubAge=1.48f; AnimateRemnant();
                CheckCollection(pourStream.activeSelf && !remnantRenderer135.enabled,"slurry before emergence");
                CheckCollection(Quaternion.Angle(hopperPivot.localRotation,Quaternion.identity)<.01f &&
                    Quaternion.Angle(doors108[0].localRotation,Quaternion.identity)>80f,"bottom gates open with upright cart");
                CheckCollection(Cross108(3,3,2,4) && !Cross108(6,6,2,4),"ring crosses only occupied distance");
                blubAge=3.8f; AnimateRemnant();
                CheckCollection(!remnantRenderer135.enabled &&
                    slurryPool.activeSelf && slurryPool.transform.position.x>Landing124().x+.6f,
                    "low flesh mass slides right before standing");
                blubAge=8.2f; AnimateRemnant();
                CheckCollection(growthStarted69 && roarStarted69 && chaseStarted69,"growth, roar and chase triggered");
                TickCollectionAudio(1f);
                CheckCollection(chase69.volume>=.40f && chase69.spatialBlend==0f,"audible 2D music from emergence");
                CheckCollection(chase69.clip.loadType!=AudioClipLoadType.Streaming && chase69.clip.preloadAudioData,"music preloaded");
                CheckCollection(roar69.volume>=.99f && roar69.spatialBlend<=.25f,"foreground roar");
                CheckCollection(!slurryTop.activeSelf && slurryPool.activeSelf,"trolley drained into pool");
                CheckCollection(Vector3.Distance(wasteTank.position,Exit108)<.01f,"cart cleared pit");
                blubAge=11.4f; AnimateRemnant();
                CheckCollection(remnantMotion==RemnantMotion.Forming &&
                    remnant.transform.position.x>FormingSite124().x &&
                    remnant.transform.position.z<FormingSite124().z,
                    "fixed crawl before the fight");
                blubAge=BlubGrowthDuration+.1f; AnimateRemnant();
                CheckCollection(Vector3.Distance(remnant.transform.position,ExitCurve124(1f,out _))<.035f &&
                    ClearDisposalTrack124(remnant.transform.position,remnant.transform.position),
                    "exit completely clear of the track before combat");
                CheckCollection(remnant.transform.localScale==BlubAdultSize && remnantRenderer135.enabled,
                    "full height");
                CheckCollection(!slurryTop.activeSelf && !pourStream.activeSelf,"empty before return");
                CheckCollection(remnantMotion==RemnantMotion.Hunt,"end of emergence");
                TickCollectionAudio(.5f);
                CheckCollection(chase69.volume>=.69f,"full chase volume");
                Vector3 centre=remnant.transform.position;
                // Deterministic throw on a clear patch. First sidestep it, then stay still.
                Vector3 origin=WasteSite+new Vector3(-1,0,4);
                remnant.transform.position=origin;
                strikeHeading=Vector3.forward;
                Vector3 aim=origin+Vector3.forward*5;
                LookFromTestSpot(aim,origin);
                Physics.SyncTransforms();
                Slam108();TickWave108(.55f);
                CheckCollection(clerkHP==100,"no early impact");
                TickWave108(.44f); TickWave108(.05f);
                CheckCollection(clerkHP==75,"one 25 HP wave hit");
                TickWave108(.7f);
                CheckCollection(!wave108.activeSelf && clerkHP==75,"wave cleanup");
                clerkHP=100;
                LookFromTestSpot(origin+Vector3.forward*7.6f,origin);
                Slam108();TickWave108(1.7f);
                CheckCollection(clerkHP==100,"safe beyond the ring");
                for(int attempt=0;attempt<2;attempt++)
                {
                    LookFromTestSpot(aim+Vector3.right*(attempt==0?1.8f:0f),origin);
                    globAim=aim+Vector3.up*1.22f;
                    WindUpGlob(1); ReleaseGlob();
                    CheckCollection(globInFlight,"throw released");
                    Vector3 initialVelocity=globVelocity;
                    TickGlob(.07f);
                    CheckCollection(Mathf.Abs(initialVelocity.magnitude-15)<.001f && globVelocity==initialVelocity,"constant speed, no gravity");
                    for(int i=0;i<100 && globInFlight;i++) TickGlob(.03f);
                    CheckCollection(!globInFlight && clerkHP==(attempt==0?100:80),"dodge and single impact");
                }
                HurtClerk(LungeDamage,"Lunge");
                HurtClerk(HeavyDamage,"Heavy swing");
                CheckCollection(clerkHP==20,"cumulative health");
                remnant.transform.position=centre;
                LookFromTestSpot(centre+Vector3.back*1.25f,centre+Vector3.up*.51f);
                CheckCollection(HitRemnant(2.1f,true) && remnantHP==90,"melee hit");
                LookFromTestSpot(TestCounter,centre);
                HurtClerk(GlobDamage,"Sheltered");
                CheckCollection(clerkHP==20,"shelter stops damage");
                CheckCollection(!RemnantOutside && !HitRemnant(14,false) && remnantHP==90,"safe interior");
                Vector3 door=new Vector3(.35f,0,6.65f);
                MapBlubRoutes(door);
                CheckCollection(BlubNearest(centre,true)>=0,"forest route to entrance");
                LookFromTestSpot(WasteSite+Vector3.back*4,centre+Vector3.up*.87f);
                for(int i=0;i<4;i++) CheckCollection(HitRemnant(14,false),"ranged hit");
                CheckCollection(remnantHP==0 && remnantMotion==RemnantMotion.Collapse,"victory");
                float beforeFade=chase69.volume;
                TickCollectionAudio(1.6f);
                blubAge=1.6f; AnimateRemnant();
                CheckCollection(chase69.volume>0 && chase69.volume<beforeFade,"chase fades beyond collapse");
                TickCollectionAudio(2f);
                CheckCollection(!chaseStarted69 && !chase69.isPlaying && chase69.volume==0,"chase stops");
                CheckCollection(tankPhase==TankPhase.Return && !remnant.activeSelf,"trolley released");
                wasteTank.position=TankBay;
                UseTank();
                CheckCollection(!slurryTop.activeSelf && tankLoad==0 && !TankLocked && shift.Mode==TurnMode.Customer,"reconnect and start service");
                CheckCollection(!woodsUnlocked && !woodsKey.activeSelf && gateStops[0].enabled,"gate reset");
                var endSave=new CampaignSave();
                CaptureCollection(endSave);
                clerkHP=100;
                RestoreCollection(JsonUtility.FromJson<CampaignSave>(JsonUtility.ToJson(endSave)));
                CheckCollection(clerkHP==20,"HP retained on reload");
                HurtClerk(GlobDamage,"Last hit");
                CheckCollection(clerkHP==0 && shift.Aborted,"zero HP ends shift");
                ProbeConsumption73();
                Debug.Log("Hotfix 73 collection and Consumption checks passed.");
            }
            finally { StartTestNight(original); }
        }
    }
}
#endif
