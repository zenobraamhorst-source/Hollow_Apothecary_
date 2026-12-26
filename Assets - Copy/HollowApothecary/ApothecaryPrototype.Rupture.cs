using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioSource cue73;
        private AudioClip alarm73, rupture73;
        private bool hushed73;
        private float detonation73, pushed73;
        private Quaternion initialLook73, finalLook73;
        private Vector3 recoil73;
        private GUIStyle defeatTitle73, defeatButton73;

        private void BuildCues73()
        {
            cue73=AudioAt(room.transform,"The Consumption / alarm and impact",Vector3.zero,false);
            cue73.priority=6;
            const int rate=24000;
            var bell=new float[rate];
            var wave=new float[rate*4];
            var random=new System.Random(38373);
            float low=0f, mid=0f, tau=2f*Mathf.PI;
            for(int i=0;i<wave.Length;i++)
            {
                float t=(float)i/rate;
                if(i<bell.Length)
                {
                    float d=t%.33333334f;
                    bell[i]=(.29f*Mathf.Sin(tau*615f*d)+.18f*Mathf.Sin(tau*818f*d))*
                        PourEase(0,.009f,d)*(1-PourEase(.11f,.28f,d))*(1-PourEase(.91f,1f,t));
                }
                float noise=2f*(float)random.NextDouble()-1f;
                low+=.032f*(noise-low);
                mid+=.36f*(noise-mid);
                float body=Mathf.Sin(tau*(39f*t+6f*(1-Mathf.Exp(-16*t))));
                float crack=(.53f*noise+.72f*mid)*Mathf.Exp(-16f*t);
                float rumble=(.68f*body+3.1f*low)*Mathf.Exp(-3.75f*t);
                float fall=Mathf.Max(0f,t-.48f);
                float thump=PourEase(.46f,.49f,t)*(.30f*Mathf.Sin(tau*63*fall)+1.2f*low)*Mathf.Exp(-12*fall);
                float ringing=.079f*Mathf.Sin(tau*2460f*t)*PourEase(.18f,.54f,t)*(1-PourEase(.72f,3.8f,t));
                wave[i]=Mathf.Clamp((crack+rumble+thump)*PourEase(0,.002f,t)+ringing,-.94f,.94f);
            }
            alarm73=MakeClip("Emergency chime",bell,rate);
            rupture73=MakeClip("Rupture / impact and ringing",wave,rate);
        }

        private void Detonate73()
        {
            consumption=Consumption.Blast;
            shift.Abort("The Remnant consumed the pharmacy.");
            previousMode=TurnMode.Finished;
            SetScreen(ScreenAt.Results);
            departureDriving=false;
            detonation73=Time.unscaledTime;
            pushed73=0f;
            ResetRemnantSound();
            remnant.SetActive(false);
            // Leave the membrane over the windows behind the debris.
            tissue73.SetActive(true);
            remnantSkin.SetColor("_EmissionColor",Color.black);
            spray73.SetActive(true);
            if(mainsOn) SetOutageLights(0f);
            lampOn=false;
            examinationLamp.enabled=paperFill.enabled=false;
            foreach(GameObject prop in new[]{torchModel,playerGrip,rightGrip,revolverInHand,batInHand})
                if(prop!=null) prop.SetActive(false);
            Vector3 source=Core73-roomCamera.transform.position;
            recoil73=-Flat65(source).normalized;
            if(recoil73.sqrMagnitude<.01f) recoil73=-controller.transform.forward;
            initialLook73=roomCamera.transform.rotation;
            finalLook73=Quaternion.LookRotation(-recoil73,Vector3.up)*Quaternion.Euler(-9f,0f,-48f);
            if(pauseBlur==null) pauseBlur=roomCamera.gameObject.AddComponent<RetroPauseBlur>();
            pauseBlur.enabled=false;
            hushed73=false;
            AudioListener.volume=sound?masterVolume:0f;
            cue73.PlayOneShot(rupture73,.96f);
            UpdateBlast73();
        }

        private void UpdateBlast73()
        {
            float t=Time.unscaledTime-detonation73;
            if(t>2.65f && pushed73>=1.86f)
            {
                spray73.SetActive(false);
                stainLight73.intensity=.22f;
                return;
            }
            if(t<.34f) DressFacade73(7f-1.25f*PourEase(0f,.34f,t));
            spray73.SetActive(true);
            stainLight73.intensity=15f*Mathf.Exp(-8f*t)+.22f;
            for(int i=0;i<Clots73;i++)
            {
                float vy=impulses73[i].y;
                float down=Mathf.Sqrt(vy*vy+19.62f*(origins73[i].y-.03f));
                float land=(vy+down)/9.81f;
                float flight=Mathf.Min(t,land);
                Vector3 p=origins73[i]+impulses73[i]*flight+Vector3.down*(4.905f*flight*flight);
                float rebound=Mathf.Clamp(t-land,0f,.26f*down/9.81f);
                p+=Flat65(impulses73[i])*(rebound*.25f)+Vector3.up*(.13f*down*rebound-4.905f*rebound*rebound);
                clots73[i].SetPositionAndRotation(p,Quaternion.Euler(axes73[i]*(flight+rebound)));
            }

            // Sweep the actual controller to avoid knocking the player through a closed door.
            float travel=1.86f*(1-Mathf.Pow(1-Mathf.Clamp01(t/.58f),3f));
            if(travel>pushed73 && controller.enabled)
                controller.Move(recoil73*(travel-pushed73));
            pushed73=travel;
            float fall=PourEase(.11f,.56f,t), hitFloor=PourEase(.55f,.61f,t)*(1f-PourEase(.61f,.80f,t));
            Transform eye=roomCamera.transform;
            eye.localPosition=Vector3.up*(1.66f+.18f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.42f))-1.43f*fall+.084f*hitFloor);
            eye.rotation=Quaternion.Slerp(initialLook73,finalLook73,PourEase(0f,.59f,t))*
                Quaternion.Euler(-17f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.4f)),0f,6f*hitFloor);
            roomCamera.fieldOfView=62f+17f*(1-PourEase(.06f,.79f,t));
            pauseBlur.enabled=t>.23f;
        }

        private void DrawLoss73()
        {
            float age=Time.unscaledTime-detonation73;
            float fade=PourEase(1f,1.54f,age);
            Rect full=new Rect(0,0,Screen.width,Screen.height);
            Fill(full,new Color(1f,.52f,.34f,.78f*(1-PourEase(0,.18f,age))));
            Fill(full,new Color(.018f,.004f,.007f,.76f*PourEase(.46f,1.55f,age)));
            if(age<1f) return;
            if(defeatTitle73==null)
            {
                defeatTitle73=new GUIStyle(GUIStyle.none){font=titleFont,alignment=TextAnchor.MiddleCenter,fontSize=76};
                defeatTitle73.normal.textColor=new Color32(226,65,56,255);
                defeatButton73=new GUIStyle(GUIStyle.none){font=menuFont,alignment=TextAnchor.MiddleCenter,fontSize=23};
                defeatButton73.normal.textColor=Cream;
                defeatButton73.hover.textColor=Color.white;
                defeatButton73.active.textColor=Amber;
            }
            PrepareStyles();
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            Matrix4x4 oldMatrix=GUI.matrix;
            Color oldColor=GUI.color;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            GUI.color=new Color(1f,1f,1f,fade);
            GUI.Label(new Rect(0,168,1280,124),"YOU LOST",defeatTitle73);
            Label(0,295,1280,50,"The Remnant consumed the pharmacy.",24,Cream,false,TextAnchor.MiddleCenter);
            bool restart=false, title=false;
            if(age>=1.45f)
            {
                GUI.color=new Color(1,1,1,PourEase(1.45f,1.8f,age));
                restart=GUI.Button(new Rect(476,405,328,52),"Restart Shift",defeatButton73);
                title=GUI.Button(new Rect(476,464,328,52),"Main Menu",defeatButton73);
            }
            GUI.matrix=oldMatrix;
            GUI.color=oldColor;
            if(restart) NewShift(false);
            else if(title) ShowTitle();
        }
    }
}
