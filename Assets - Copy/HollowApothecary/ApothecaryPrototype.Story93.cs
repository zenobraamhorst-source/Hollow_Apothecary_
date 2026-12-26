using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioSource sound93;
        private int story93,line93;
        private float clock93,stageTime93;
        private bool finished93,pan93;
        private Light fill93;
        private Quaternion initial93;
        private void Stop93(){if(sound93!=null)sound93.Stop();StopEvelynBreathing148();}
        private void Play93(string key,float volume)
        {
            if(sound93==null)sound93=AudioAt(roomCamera.transform,"Story",Vector3.zero,false);
            sound93.Stop();
            sound93.clip=Resources.Load<AudioClip>("Story93/"+key);
            sound93.volume=volume;
            if(sound && sound93.clip!=null)sound93.Play();
        }
        private void ResetStory93()
        {
            Stop93();
            if(pause100)Resume100();
            if(guest93!=null)guest93.root.gameObject.SetActive(false);
            if(fill93!=null)fill93.enabled=false;
            if(story93==10)SetOutageLights(0);
            finished93=false;story93=0;line93=-1;
        }
        private void TestStory93(int night)
        {
            if(night==2){PreviewDinner92();return;}
            if(night<=5)
            {
                StartTestNight(night-2);
                BeginStudio(true);
                return;
            }
            StartTestNight(night-1);
            if(night==6){PreviewEcho111();return;}
            shift.SelectTestVisit(shift.Total);
            callAnswered=true;
            previousMode=TurnMode.Closing;
            if(!shopSwitch)ToggleShopPower();
            LookFromTestSpot(TestCounter,VisitorAtDesk+Vector3.up*1.65f);
            Finale93();
        }

        private void Finale93()
        {
            if(story93!=0)return;
            if(!AtCounter())
            {
                if(Time.time>=subtitleUntil)Say("One last visitor. Return to the counter.",3f);
                return;
            }
            StopBlackShape();
            if(guest93==null)
            {
                guest93=MakeFigure93(room.transform,false);
                fill93=Node("Last visitor",guest93.root,new Vector3(0,1.81f,.46f)).AddComponent<Light>();
                fill93.type=LightType.Point;fill93.range=1.55f;fill93.intensity=.87f;
                fill93.color=new Color(1,.78f,.69f);
            }
            guest93.root.gameObject.SetActive(false);fill93.enabled=false;
            guest93.model.SetBlendShapeWeight(0,0);
            guest93.head.localRotation=Quaternion.identity;
            for(int i=0;i<2;i++)
            {
                guest93.arms[i].localRotation=Quaternion.Euler(-3,0,(2*i-1)*6);
                guest93.elbows[i].localRotation=Quaternion.Euler(-7,0,0);
            }
            story93=7;clock93=0;line93=-1;talk100=false;
            pan93=Vector3.Dot(roomCamera.transform.forward,(VisitorAtDesk+Vector3.up*1.56f-roomCamera.transform.position).normalized)>.55f;
            HideHands100();LockCursor(true);
        }
        private void HideHands100()
        {
            if(playerGrip!=null)playerGrip.SetActive(false);
            if(rightGrip!=null)rightGrip.SetActive(false);
            if(torchModel!=null)torchModel.SetActive(false);
            if(examinationLamp!=null)examinationLamp.enabled=false;
        }

        private bool TickStory93()
        {
            if(story93==0)return false;
            float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
            clock93+=dt;
            Transform cam=roomCamera.transform;
            if(story93==7 || story93==8)
            {
                if(Cursor.lockState!=CursorLockMode.Locked){if(Input.GetMouseButtonDown(0))LockCursor(true);return true;}
                yaw+=Input.GetAxisRaw("Mouse X")*mouseSpeed;
                pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*mouseSpeed,-72f,76f);
                controller.transform.rotation=Quaternion.Euler(0,yaw,0);
                cam.localRotation=Quaternion.Euler(pitch,0,0);
                Vector3 look=Vector3.ProjectOnPlane(cam.forward,Vector3.up).normalized;
                Vector3 dir=Vector3.ProjectOnPlane(VisitorAtDesk-cam.position,Vector3.up).normalized;
                float alignment=Vector3.Dot(look,dir);
                if(story93==7)
                {
                    if(alignment>.57f)pan93=true;
                    if(pan93 && alignment<-.24f)
                    {
                        guest93.root.SetPositionAndRotation(VisitorAtDesk,Quaternion.LookRotation(-dir));
                        guest93.root.gameObject.SetActive(true);
                        fill93.enabled=true;
                        story93=8;stageTime93=clock93;
                    }
                    return true;
                }
                Vector3 target=guest93.root.TransformPoint(new Vector3(0,1.59f,.085f));
                Vector3 sight=(target-cam.position).normalized;
                talk100=Vector3.Dot(sight,cam.forward)>.915f;
                guest93.head.localRotation=Quaternion.Euler(3+Mathf.Sin(clock93*1.35f),0,-3);
                if(talk100 && (Input.GetKeyDown(KeyCode.E)||Input.GetMouseButtonDown(0)))
                {
                    initial93=cam.rotation;field100=roomCamera.fieldOfView;
                    story93=9;stageTime93=clock93;line93=0;
                    LockCursor(false);
                    Line100("You still come here every night.");
                }
                return true;
            }
            float age=clock93-stageTime93;
            if(story93==9)
            {
                float focus=Mathf.SmoothStep(0,1,age/.46f);
                Vector3 target=guest93.root.TransformPoint(new Vector3(0,1.56f,.085f));
                cam.rotation=Quaternion.Slerp(initial93,Quaternion.LookRotation(target-cam.position),focus);
                roomCamera.fieldOfView=Mathf.Lerp(field100,41,focus);
                if(letters100<speech100.Length && clock93>=nextLetter100)
                {
                    char ch=speech100[letters100++];
                    nextLetter100=clock93+CharacterDelay(ch);
                    int vowel="aeiouy".IndexOf(char.ToLowerInvariant(ch));
                    if(vowel>=0 && clock93>=nextVoice100)
                    {
                        nextVoice100=clock93+.122f;
                        dialogueVoice.transform.position=guest93.head.position;
                        dialogueVoice.pitch=1.53f+.065f*Mathf.Sin(letters100*.8f);
                        if(sound)dialogueVoice.PlayOneShot(syllables[vowel],.85f);
                    }
                    if(letters100==speech100.Length)doneAt100=clock93;
                }
                bool speaking=letters100<speech100.Length;
                guest93.model.SetBlendShapeWeight(0,speaking?28+23*Mathf.Sin(31*clock93):0);
                guest93.head.localRotation=Quaternion.Euler(2+Mathf.Sin(clock93*1.45f),0,-3);
                if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Space))Answer100(0);
                else if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1))Answer100(0);
                else if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2))Answer100(1);
                else if(Input.GetKeyDown(KeyCode.Alpha3)||Input.GetKeyDown(KeyCode.Keypad3))Answer100(2);
                if(line93==2 && !speaking && clock93-doneAt100>2.65f)Blink100();
                return true;
            }
            bool lit=age<.13f || (age>.23f && age<.42f) || (age>.51f && age<.63f) || age>1.10f;
            if(age>=.63f)guest93.root.gameObject.SetActive(false);
            fill93.enabled=lit && age<.63f;
            SetOutageLights(lit && mainsOn?1f:0f);
            float back=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,1.56f,age));
            roomCamera.fieldOfView=Mathf.Lerp(41,field100,back);
            cam.rotation=Quaternion.Slerp(view100,initial93,back);
            if(age>=1.65f)
            {
                Stop93();story93=0;finished93=true;line93=-1;
                cam.rotation=initial93;roomCamera.fieldOfView=field100;LockCursor(true);
                shift.Continue();RefreshMode();
            }
            return true;
        }

        private string speech100="";
        private int letters100;
        private float nextLetter100,nextVoice100,doneAt100,field100;
        private Quaternion view100;
        private bool talk100;
        private void Line100(string text)
        {
            speech100=text;letters100=0;nextVoice100=nextLetter100=clock93+.06f;
            doneAt100=float.PositiveInfinity;
        }
        private void Answer100(int choice)
        {
            if(pause100 || story93!=9 || clock93-stageTime93<.23f)return;
            if(letters100<speech100.Length)
            {
                letters100=speech100.Length;doneAt100=clock93;return;
            }
            if(clock93-doneAt100<.15f)return;
            if(line93==0)
            {
                line93=1;
                Line100(choice==1?"I knew you'd come looking. You should never have followed me.":
                    choice==2?"You thought you were helping. You should never have followed me.":
                    "It's me. You should never have followed me.");
            }
            else if(line93==1)
            {
                line93=2;
                Line100(choice==1?"Nobody took me. I ran away from you.":
                    choice==2?"Then why didn't you listen when I said goodbye? I ran away from you.":
                    "I wasn't missing. I ran away from you.");
            }
            else Blink100();
        }
        private void Blink100()
        {
            if(story93!=9)return;
            story93=10;stageTime93=clock93;view100=roomCamera.transform.rotation;
            dialogueVoice.Stop();guest93.model.SetBlendShapeWeight(0,0);LockCursor(true);
        }
        private bool StoryOverlay93()
        {
            if(story93==0)return false;
            PrepareStyles();
            float w=Screen.width,h=Screen.height;
            if(story93==7 && clock93>6)
                Caption(new Rect(0,h*.84f,w,48),pan93?"Turn around.":"Look at the counter.",18,Cream,TextAnchor.MiddleCenter);
            if(story93==8)
            {
                Fill(new Rect(w*.5f-2,h*.5f-2,4,4),Cream);
                if(talk100)Caption(new Rect(0,h*.74f,w,48),"[E]  Talk",20,Cream,TextAnchor.MiddleCenter);
                else if(clock93-stageTime93>5)Caption(new Rect(0,h*.84f,w,48),"Look back at the counter.",18,Cream,TextAnchor.MiddleCenter);
            }
            if(story93==10 && clock93-stageTime93>=.63f && clock93-stageTime93<=1.10f)
                Fill(new Rect(0,0,w,h),Color.black);
            return true;
        }
    }
}
