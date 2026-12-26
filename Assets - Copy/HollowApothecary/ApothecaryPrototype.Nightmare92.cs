using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // 1 exterior, 2 dining room, 3 seated reveal, 4 taking the seat, 5 apartment. Runs on the title clock,
        // outside the shift simulation. Only the second drive actually advances the ledger.
        private int dream92;
        private bool preview92,dreamDone92,startled92,scared92;
        private float time92;
        private Vector3 leanFrom92;
        private Quaternion viewFrom92;
        private string prompt92="";
        private const string Check92="Sit down";
        private Vector3 seatFrom139;
        private Quaternion seatView139;
        private bool seatStep139;
        private const float SeatZ139=1.02f;
        private const string Inspect92="Inspect H-07";
        private void PreviewDinner92()
        {
            int balance=shift.QuotaCarryInCents;
            StartTestNight(1);
            wallet=balance;
            preview92=true;dreamDone92=false;
            BeginStudio(true);
            studioActive=false;
            Street92();
        }
        private void MoveWalker92(Vector3 feet,float yaw92)
        {
            studioWalker.enabled=false;
            studioWalker.transform.position=feet;
            Physics.SyncTransforms();
            studioWalker.enabled=true;
            homePitch=4;homeYaw=yaw92;homeStride=0;
            roomCamera.fieldOfView=62;
            roomCamera.transform.SetPositionAndRotation(feet+Vector3.up*1.66f,Quaternion.Euler(homePitch,homeYaw,0));
            prompt92="";time92=0;
            LockCursor(true);
        }
        private void Street92()
        {
            dream92=1;
            controller.enabled=false;
            studio.gameObject.SetActive(true);
            ResetClosures();
            roomCamera.farClipPlane=32;
            examinationLamp.enabled=false;
            torchModel.SetActive(false);
            StageRestaurant93();
            MoveWalker92(ArrivalFeet,ArrivalYaw);
            if(sound && doorCloseClip!=null)effects.PlayOneShot(doorCloseClip,.34f);
        }
        private void Enter92()
        {
            if(hall92==null)DiningRoom92();
            key92.intensity=7f*brightness;
            hall92.gameObject.SetActive(true);
            dream92=2;scared92=false;seatStep139=false;
            if(dinnerChair139!=null)dinnerChair139.localPosition=new Vector3(0,0,SeatZ139);
            examinationLamp.enabled=false;torchModel.SetActive(false);
            roomCamera.farClipPlane=16;
            Pose92(0);
            face92.SetActive(false);
            prompt92="";
            ResetClosure(frontDoor);
            frontDoor.Locked=true;
            // No additional synthetic latch sting; the physical door already closes.
            seal93.SetActive(true);
            ambience.volume=.03f;glassRain.volume=gutterRain.volume=0;
            stormThunder.Stop();exteriorWind.Stop();
            // Use Evelyn's recorded breathing, not the old synthetic high tones.
            BeginEvelynBreathing148(air92,.75f);
        }
        private void Leave92(bool wake)
        {
            studioWalker.enabled=false;
            studioWalker.transform.localPosition=StudioFeet;
            studio.gameObject.SetActive(false);
            Stop93();
            RestoreRestaurant93();
            if(flat93!=null)flat93.SetActive(false);
            if(hall92!=null)hall92.gameObject.SetActive(false);
            controller.enabled=true;
            torchModel.SetActive(false);examinationLamp.enabled=false;
            shadowImpactLight.intensity=0;
            reading92=-1;dream92=0;
            AudioListener.pause=false;
            if(wake)
            {
                dreamDone92=true;
                BeginStudio(true,true);
            }
            else ShowTitle();
        }
        private void Tick92()
        {
            float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
            bool e=Input.GetKeyDown(KeyCode.E),esc=Input.GetKeyDown(KeyCode.Escape);
            if(reading92==10)
            {
                if(e||esc){reading92=-1;LockCursor(true);}
                return;
            }
            time92+=dt;
            if(dream92==5){TickFlat93(dt);return;}
            if(dream92==2||dream92==4)TickEvelynBreathing148(dt,dream92==4 && time92>.90f);
            if(dream92>=2)
            {
                float flutter=Mathf.PerlinNoise(3,time92*9);
                candle92.intensity=(.7f+flutter*.66f)*brightness;
                flame92.localScale=new Vector3(.021f,.046f+flutter*.024f,.021f);
            }
            if(dream92==2) AnimateClosure(frontDoor,false);
            if(dream92==3){Reveal92();return;}
            if(dream92==4){Sit139();return;}
            if(Cursor.lockState!=CursorLockMode.Locked)
            {
                if(Input.GetMouseButtonDown(0))LockCursor(true);
                return;
            }
            homeYaw+=Input.GetAxisRaw("Mouse X")*mouseSpeed;
            homePitch=Mathf.Clamp(homePitch-Input.GetAxisRaw("Mouse Y")*mouseSpeed,-79,84);
            Vector3 input=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
            Vector3 before=studioWalker.transform.position;
            Vector3 walk=Quaternion.Euler(0,homeYaw,0)*Vector3.ClampMagnitude(input,1);
            if(dream92==1)
            {
                AnimateClosure(frontDoor,false);AnimateRain();
                if((before.x<-6 && walk.x<0) || (before.x>4.5f && walk.x>0))walk.x=0;
                if(before.z>9.7f && walk.z>0)walk.z=0;
            }
            studioWalker.Move((walk*2.45f-Vector3.up*2.5f)*dt);
            Vector3 feet=studioWalker.transform.position;
            homeStride+=Vector3.ProjectOnPlane(feet-before,Vector3.up).magnitude;
            if(homeStride>.89f)
            {
                homeStride-=.89f;
                var step=NextRecordedStep();
                if(sound && step!=null)effects.PlayOneShot(step,.22f);
            }
            var cam=roomCamera.transform;
            cam.SetPositionAndRotation(feet+Vector3.up*1.66f,Quaternion.Euler(homePitch,homeYaw,0));
            if(Input.GetKeyDown(KeyCode.F))
            {
                examinationLamp.enabled=!examinationLamp.enabled;
                examinationLamp.intensity=2.45f*brightness;
                torchModel.SetActive(examinationLamp.enabled);
            }
            prompt92="";
            if(dream92==1)
            {
                if(frontDoor.Open && feet.z<4.21f && Mathf.Abs(feet.x-Entrance.x)<.84f){Enter92();return;}
                if(feet.y< -1.5f || feet.z<4.19f){MoveWalker92(ArrivalFeet,ArrivalYaw);return;}
                Vector3 toDoor=new Vector3(Entrance.x,1.4f,4.66f)-cam.position;
                if(!frontDoor.Open && toDoor.magnitude<2.48f && Vector3.Dot(cam.forward,toDoor.normalized)>.67f)
                {
                    prompt92="Open front door";
                    if(e||Input.GetMouseButtonDown(0)){frontDoor.Open=true;frontDoor.UseUntil=Time.time+.29f;}
                }
                return;
            }
            Pose92(.011f*(1+Mathf.Sin(time92*1.66f)));
            Vector3 carton=box92.position-cam.position;
            Vector3 target=head92.TransformPoint(new Vector3(0,.134f,0))-cam.position;
            if(carton.magnitude<1.7f && Vector3.Dot(carton.normalized,cam.forward)>.991f)
            {
                prompt92=Inspect92;
                if(e){reading92=10;LockCursor(false);}
            }
            else
            {
                Vector3 seat=hall92.TransformPoint(new Vector3(0,.52f,SeatZ139));
                Vector3 playerLocal=hall92.InverseTransformPoint(feet);
                Vector3 toSeat=seat-cam.position;
                // The place across from Evelyn, not her chair or a table elsewhere.
                bool besideSeat=playerLocal.z>=.80f && playerLocal.z<2.22f &&
                    Mathf.Abs(playerLocal.x)<1.02f &&
                    Vector3.ProjectOnPlane(toSeat,Vector3.up).magnitude<1.25f;
                bool facingSeat=Vector3.Dot(cam.forward,toSeat.normalized)>.34f ||
                    Vector3.Dot(cam.forward,target.normalized)>.58f;
                if(besideSeat && facingSeat)
                {
                    prompt92=Check92;
                    if(e)
                    {
                        dream92=4;time92=0;prompt92="";seatStep139=false;
                        tick92.Stop();ambience.volume=0;
                        torchModel.SetActive(false);examinationLamp.enabled=false;
                        seatFrom139=cam.position;seatView139=cam.rotation;
                        studioWalker.enabled=false;
                    }
                }
            }
        }
        private void Sit139()
        {
            // First step into position above the seat, then lower the eyes as the
            // knees bend. The chair slides back slightly and settles under you.
            float step=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0,.59f,time92));
            float sit=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.50f,1.36f,time92));
            float slide=.16f*step-.06f*sit;
            if(dinnerChair139!=null)dinnerChair139.localPosition=new Vector3(0,0,SeatZ139+slide);
            Vector3 standing=hall92.TransformPoint(new Vector3(0,1.66f,SeatZ139+.19f));
            Vector3 seated=hall92.TransformPoint(new Vector3(0,1.22f,SeatZ139+.10f));
            Vector3 pos=Vector3.Lerp(Vector3.Lerp(seatFrom139,standing,step),seated,sit);
            pos+=Vector3.up*(.028f*Mathf.Sin(step*Mathf.PI)-.022f*Mathf.Sin(sit*Mathf.PI));
            // Settle into a level seated gaze, not a head-tracking camera.
            Vector3 aim=hall92.TransformPoint(new Vector3(0,1.22f,-.89f));
            Quaternion view=Quaternion.Slerp(seatView139,Quaternion.LookRotation(aim-seated,Vector3.up),
                Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0,1.19f,time92)));
            view*=Quaternion.Euler(7f*Mathf.Sin(sit*Mathf.PI),0,1.8f*Mathf.Sin(step*Mathf.PI));
            roomCamera.transform.SetPositionAndRotation(pos,view);
            roomCamera.fieldOfView=62f;
            Pose92(.007f*(1+Mathf.Sin(time92*1.6f)));
            if(!seatStep139 && time92>.31f)
            {
                seatStep139=true;var foot=NextRecordedStep();
                if(sound && foot!=null)effects.PlayOneShot(foot,.20f);
            }
            // Let the player register the silence from their new seated height.
            if(time92>1.76f)
            {
                StopEvelynBreathing148();
                dream92=3;time92=0;leanFrom92=pos;viewFrom92=view;
                scareView138=view;
            }
        }
        private void PlayStorySound138(string key,float volume)
        {
            if(sound93==null)sound93=AudioAt(roomCamera.transform,"Story",Vector3.zero,false);
            sound93.Stop();
            sound93.clip=Resources.Load<AudioClip>("Story138/"+key);
            sound93.volume=volume;
            if(sound && sound93.clip!=null)sound93.Play();
        }
        private Quaternion scareView138;
        // A head-first attack at seated eye level. View is locked to the
        // seated orientation; do not track the moving actor with LookRotation.
        private void Reveal92()
        {
            float t=time92;
            if(t>=.082f && !scared92)
            {
                scared92=true;face92.SetActive(true);
                PlayStorySound138("Dinner",1f);
            }
            float frame;
            if(t<.095f)frame=4f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.095f,t));
            else if(t<.17f)frame=4f+Mathf.InverseLerp(.095f,.17f,t);
            else if(t<.245f)frame=5f+Mathf.InverseLerp(.17f,.245f,t);
            else if(t<.32f)frame=6f+Mathf.InverseLerp(.245f,.32f,t);
            else frame=7f+Mathf.InverseLerp(.32f,.395f,t);
            PoseDinnerFrame140(frame);
            // A small recoil only, on the same axis. No upward pitch or roll.
            float flinch=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.32f,.405f,t));
            Vector3 eye=leanFrom92-(viewFrom92*Vector3.forward)*(.035f*flinch);
            roomCamera.transform.SetPositionAndRotation(eye,viewFrom92);
            roomCamera.fieldOfView=62f;
            shadowImpactLight.intensity=.84f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.20f,.34f,t))*
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.425f,.47f,t)));
            if(t>1.17f){shadowSting.Stop();Leave92(true);}
        }
        private void Hud92()
        {
            if(reading92==10){Read92(10);return;}
            if(dream92==5){FlatHud93();return;}
            if(dream92==4)return;
            if(dream92==3)
            {
                if(time92>.425f)Fill(new Rect(-4000,-4000,9280,8720),Color.black);
                return;
            }
            Fill(new Rect(638,358,4,4),Cream);
            if(prompt92!="")
            {
                Fill(new Rect(428,395,424,44),Dusk);
                Label(428,395,424,44,"[E]  "+prompt92,19,Cream,true,TextAnchor.MiddleCenter);
            }
        }
    }
}
