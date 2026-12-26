using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace HollowApothecary
{
    // Runtime screen-space Canvas: no manual scene wiring or prefab setup required.
    public sealed partial class ApothecaryPrototype
    {
        private CanvasGroup retroGroup;
        private GameObject retroRoot, retroInspection;
        private Text retroName, retroLine, retroInspectionTitle, retroHint;
        private readonly Button[] retroButtons=new Button[3];
        private readonly Text[] retroLabels=new Text[3];
        private bool restoreIcons100;
        private Button retroExtra, retroExtra2, back100;
        private Text retroExtraText, retroExtraText2;
        private Camera retroInspectionCamera;
        private RenderTexture retroInspectionTexture;
        private bool dialogueDocuments;
        private Font retroFont;
        private static readonly Color32 RetroIvory=new Color32(226,223,213,255), RetroBronze=new Color32(151,119,63,255), RetroDark=new Color32(26,29,24,239);

        private RectTransform RetroRect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 low,Vector2 high)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
            var r=(RectTransform)go.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=low;r.offsetMax=high;return r;
        }
        private Image RetroImage(string name,Transform parent,Vector2 min,Vector2 max,Vector2 low,Vector2 high,Color color)
        {
            var r=RetroRect(name,parent,min,max,low,high);var img=r.gameObject.AddComponent<Image>();img.color=color;img.raycastTarget=false;return img;
        }
        private Text RetroText(string name,Transform parent,Vector2 min,Vector2 max,Vector2 low,Vector2 high,int size,Color color,bool bold=false)
        {
            var r=RetroRect(name,parent,min,max,low,high);var t=r.gameObject.AddComponent<Text>();t.font=retroFont;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;t.raycastTarget=false;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=12;t.resizeTextMaxSize=size;
            return t;
        }
        private void RetroFrame(Transform p,Color light,Color dark,float thick)
        {
            RetroImage("Upper bevel",p,new Vector2(0,1),Vector2.one,new Vector2(0,-thick),Vector2.zero,light);
            RetroImage("Left bevel",p,Vector2.zero,new Vector2(0,1),Vector2.zero,new Vector2(thick,0),light);
            RetroImage("Lower bevel",p,Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,thick),dark);
            RetroImage("Right bevel",p,new Vector2(1,0),Vector2.one,new Vector2(-thick,0),Vector2.zero,dark);
        }
        private Button RetroButton(string name,Transform parent,Vector2 min,Vector2 max,Vector2 low,Vector2 high,Color baseColor,out Text label,System.Action action,bool playClick=true)
        {
            var img=RetroImage(name,parent,min,max,low,high,Color.white);img.raycastTarget=true;
            var button=img.gameObject.AddComponent<Button>();button.targetGraphic=img;
            var colors=button.colors;colors.normalColor=baseColor;colors.highlightedColor=new Color32(139,116,62,255);colors.pressedColor=new Color32(48,45,34,255);colors.selectedColor=baseColor;colors.disabledColor=new Color32(44,45,40,255);colors.fadeDuration=.06f;button.colors=colors;
            var nav=button.navigation;nav.mode=Navigation.Mode.None;button.navigation=nav;
            RetroFrame(img.transform,new Color32(153,139,102,255),new Color32(20,21,17,255),3);
            label=RetroText("Label",img.transform,Vector2.zero,Vector2.one,new Vector2(7,4),new Vector2(-7,-4),20,RetroIvory,true);
            button.onClick.AddListener(() =>
            {
                if (retroGroup == null || !retroGroup.interactable) return;
                if (playClick) RetroClick();
                action();
            });
            return button;
        }
        private void RetroClick(){if(sound&&effects!=null&&tap!=null)effects.PlayOneShot(tap,.22f);}
        private void BuildRetroDialogueHUD()
        {
            retroFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            retroRoot=new GameObject("DialogueHUD - 1999",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(CanvasGroup));retroRoot.transform.SetParent(transform,false);
            var canvas=retroRoot.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10;
            var scaler=retroRoot.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=1f;
            retroGroup=retroRoot.GetComponent<CanvasGroup>();retroGroup.alpha=0;retroGroup.interactable=retroGroup.blocksRaycasts=false;
            // The game handles numeric shortcuts and Escape itself. Do not query
            // legacy UI axes (Submit/Cancel), which this project does not define.
            var eventSystem=EventSystem.current;
            if(eventSystem==null)
            {
                var ev=new GameObject("Dialogue EventSystem",typeof(EventSystem));
                ev.transform.SetParent(transform,false);
                eventSystem=ev.GetComponent<EventSystem>();
            }
            eventSystem.sendNavigationEvents=false;
            var module=eventSystem.GetComponent<StandaloneInputModule>();
            if(module==null) module=eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            var pointerInput=eventSystem.GetComponent<DialoguePointerInput>();
            if(pointerInput==null) pointerInput=eventSystem.gameObject.AddComponent<DialoguePointerInput>();
            module.inputOverride=pointerInput;
            // Single safe-area panel, with a header, text, optional exam row and action row.
            var panel=RetroImage("DialoguePanel",retroRoot.transform,new Vector2(.12f,.035f),new Vector2(.88f,.275f),Vector2.zero,Vector2.zero,RetroDark);
            RetroFrame(panel.transform,RetroBronze,new Color32(77,59,32,255),4);
            foreach(float x in new[]{0f,1f})foreach(float y in new[]{0f,1f}){
                Vector2 v=new Vector2(x,y),pos=new Vector2(x==0?13:-13,y==0?13:-13);
                RetroImage("Bronze rivet",panel.transform,v,v,pos-new Vector2(4,4),pos+new Vector2(4,4),RetroBronze);
            }
            var name=RetroImage("NamePlate",panel.transform,new Vector2(.25f,.80f),new Vector2(.75f,1),new Vector2(0,4),new Vector2(0,-5),RetroBronze);
            RetroFrame(name.transform,new Color32(198,166,96,255),new Color32(72,52,27,255),3);
            retroName=RetroText("Patient",name.transform,Vector2.zero,Vector2.one,new Vector2(8,3),new Vector2(-8,-3),25,new Color32(35,27,14,255),true);
            retroLine=RetroText("DialogueText",panel.transform,Vector2.zero,Vector2.one,new Vector2(26,4),new Vector2(-26,-4),28,RetroIvory);
            retroLine.rectTransform.anchorMin=new Vector2(0,.27f);retroLine.rectTransform.anchorMax=new Vector2(1,.80f);
            var shadow=retroLine.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.8f);shadow.effectDistance=new Vector2(2,-2);
            var bar=RetroRect("ButtonBar",panel.transform,new Vector2(0,0),new Vector2(1,.25f),new Vector2(9,8),new Vector2(-9,-4));
            Color olive=new Color32(79,83,66,255);
            for(int i=0;i<3;i++)
            {
                int index=i;
                retroButtons[i]=RetroButton("Action "+(i+1),bar,new Vector2(i/3f,0),new Vector2((i+1)/3f,1),new Vector2(4,0),new Vector2(-4,0),i==3?new Color32(103,46,43,255):olive,out retroLabels[i],()=>QueueRetroAction(index));
                var badge=RetroImage("Action icon",retroButtons[i].transform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(9,-15),new Vector2(37,15),new Color32(44,42,32,255));
                RetroFrame(badge.transform,RetroBronze,new Color32(21,19,15,255),1);
                RetroText("Icon",badge.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,18,RetroIvory,true).text=new[]{"?","+","ID","!"}[i];
                retroLabels[i].rectTransform.offsetMin=new Vector2(42,4);
            }
            back100=RetroButton("Back",panel.transform,new Vector2(.018f,.80f),new Vector2(.22f,1),new Vector2(0,4),new Vector2(0,-5),olive,out Text back,()=>chosenDialogueOption=DialogueChoice.Leave,playClick:false);back.text="ESC  •  BACK";
            retroHint=RetroText("Inspection instruction",retroRoot.transform,new Vector2(.19f,.915f),new Vector2(.75f,.985f),Vector2.zero,Vector2.zero,22,RetroIvory);
            retroExtra=RetroButton("Exam action",panel.transform,new Vector2(.28f,.28f),new Vector2(.72f,.48f),new Vector2(0,2),new Vector2(0,-2),olive,out retroExtraText,()=>chosenDialogueOption=ListeningTestActive?DialogueChoice.Examine:(activeExam==Exam.Light||activeExam==Exam.Throat)?DialogueChoice.Lamp:DialogueChoice.FollowUp);
            retroExtra2=RetroButton("Second exam action",panel.transform,new Vector2(.28f,.28f),new Vector2(.72f,.48f),new Vector2(0,2),new Vector2(0,-2),olive,out retroExtraText2,()=>chosenDialogueOption=DialogueChoice.AskPrescription);
            var inspection=RetroImage("Inspection Window",retroRoot.transform,new Vector2(.765f,.69f),new Vector2(.985f,.97f),Vector2.zero,Vector2.zero,RetroDark);retroInspection=inspection.gameObject;
            RetroFrame(inspection.transform,RetroBronze,new Color32(69,53,30,255),4);
            var header=RetroImage("Header",inspection.transform,new Vector2(0,.85f),Vector2.one,new Vector2(4,0),new Vector2(-4,-4),RetroBronze);
            retroInspectionTitle=RetroText("Inspection label",header.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,22,new Color32(33,25,14,255),true);
            var r=RetroRect("Live hand view",inspection.transform,Vector2.zero,new Vector2(1,.85f),new Vector2(9,9),new Vector2(-9,-5));
            var raw=r.gameObject.AddComponent<RawImage>();raw.raycastTarget=false;
            retroInspectionTexture=new RenderTexture(480,320,24){name="Hand inspection live feed"};retroInspectionTexture.Create();runtimeAssets.Add(retroInspectionTexture);raw.texture=retroInspectionTexture;
            var cameraObject=Node("Hand inspection camera",transform,Vector3.zero);retroInspectionCamera=cameraObject.AddComponent<Camera>();retroInspectionCamera.CopyFrom(roomCamera);retroInspectionCamera.targetTexture=retroInspectionTexture;retroInspectionCamera.enabled=false;retroInspectionCamera.nearClipPlane=.015f;retroInspectionCamera.fieldOfView=35f;
            var reticle=RetroText("Reticle",r, new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-20,-20),new Vector2(20,20),26,new Color(1f,.88f,.58f,.65f));reticle.text="+";
            retroInspection.SetActive(false);
        }
        private bool RetroCanAsk => !examRunning&&answerDue<0f&&answerEnds<Time.time;
        private void QueueRetroAction(int index)
        {
            if(story93==9){Answer100(index);return;}
            if(speakingVisitor==null)return;
            if (ListeningTestActive && index < 2)
            {
                if (!ListeningBusy) chosenDialogueOption=index==0?DialogueChoice.TestRight:DialogueChoice.TestLeft;
                return;
            }
            switch(index){case 0:if(RetroCanAsk)chosenDialogueOption=DialogueChoice.AskAgain;break;case 1:if(examRunning||speakingVisitor.Examination!=Exam.None)chosenDialogueOption=DialogueChoice.Examine;break;case 2:chosenDialogueOption=DialogueChoice.Documents;break;}
        }
        private void ReadRetroDialogueKeys()
        {
            if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1)){RetroClick();QueueRetroAction(0);}
            else if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2)){RetroClick();QueueRetroAction(1);}
            else if(Input.GetKeyDown(KeyCode.Alpha3)||Input.GetKeyDown(KeyCode.Keypad3)){RetroClick();QueueRetroAction(2);}
        }
        private readonly string[] questions100={"1  •  EVELYN?","2  •  I LOOKED FOR YOU","3  •  I CAME TO HELP"};
        private readonly string[] follow100={"1  •  WHY DID YOU LEAVE?","2  •  WHO TOOK YOU?","3  •  I MISSED YOU"};
        private void UpdateRetroDialogueHUD()
        {
            if(shift==null)return;
            bool finalTalk=story93==9 && !pause100;
            bool visible=finalTalk || screen==ScreenAt.Dialogue&&speakingVisitor!=null&&!ShadowAttackActive&&BloodBlackoutAlpha<=.01f;
            if(retroRoot==null){if(!visible)return;BuildRetroDialogueHUD();}
            retroGroup.interactable=retroGroup.blocksRaycasts=visible;
            retroGroup.alpha=visible?Mathf.MoveTowards(retroGroup.alpha,1f,Time.unscaledDeltaTime*8f):0f;
            if(!visible){retroInspectionCamera.enabled=false;retroInspection.SetActive(false);return;}
            back100.gameObject.SetActive(!finalTalk);
            if(finalTalk)
            {
                retroInspectionCamera.enabled=false;retroInspection.SetActive(false);
                retroExtra.gameObject.SetActive(false);retroExtra2.gameObject.SetActive(false);
                retroLine.rectTransform.anchorMin=new Vector2(0,.27f);
                retroName.text=Name92.ToUpperInvariant();restoreIcons100=true;
                retroLine.text="“"+speech100.Substring(0,letters100)+"”";
                retroHint.text="";
                for(int i=0;i<3;i++)
                {
                    retroButtons[i].interactable=line93<2;
                    var icon100=retroButtons[i].transform.Find("Action icon/Icon");
                    if(icon100!=null)icon100.GetComponent<Text>().text=(i+1).ToString();
                    retroLabels[i].text=line93==0?questions100[i]:line93==1?follow100[i]:"";
                    retroButtons[i].gameObject.SetActive(line93<2);
                }
                return;
            }
            if(restoreIcons100)
            {
                for(int i=0;i<3;i++)
                {
                    retroButtons[i].gameObject.SetActive(true);
                    var icon100=retroButtons[i].transform.Find("Action icon/Icon");
                    if(icon100!=null)icon100.GetComponent<Text>().text=i==0?"?":i==1?"+":"ID";
                }
                restoreIcons100=false;
            }
            retroName.text="PATIENT: "+speakingVisitor.Name.ToUpperInvariant();
            string heard=(examRunning||answerDue>0||answerEnds>Time.time)&&Time.time<subtitleUntil?subtitle:null;
            retroLine.text=dialogueDocuments?(speakingVisitor.IsThroatCase?(FocusThroatCard || holdingCard ? "Compare the ID photo with the patient." : "Take out the ID to compare the photo."):speakingVisitor.Rx==null?"Check the ID. No prescription has been presented.":"Check the prescription number, name and ID."):CustomerCaption(heard??speakingVisitor.Request);
            retroLabels[0].text="1  •  ASK SYMPTOMS";retroButtons[0].interactable=RetroCanAsk;
            Exam exam=examRunning?activeExam:speakingVisitor.Examination;
            retroLabels[1].text="2  •  "+(exam==Exam.Light && speakingVisitor.MedicineCode=="L-05" && !examRunning?"INSPECT EYES":exam==Exam.Scrape&&!examRunning?"INSPECT WOUND":ExamLabel(exam,examRunning).ToUpperInvariant());retroButtons[1].interactable=exam!=Exam.None;
            if(exam==Exam.None)retroLabels[1].text="2  •  INSPECT";
            retroLabels[2].text = dialogueDocuments ? "3  •  RETURN TO PATIENT" :
                speakingVisitor.IsThroatCase ? "3  •  CHECK ID" : "3  •  PRESCRIPTION / ID";
            bool listening=ListeningTestActive;
            bool throat = examRunning && activeExam == Exam.Throat;
            bool extra=throat || (examRunning&&(listening||activeExam==Exam.Hand||activeExam==Exam.Cough||activeExam==Exam.Light));
            if (listening)
            {
                retroLabels[0].text=HearingActive?"1  •  TAP RIGHT":"1  •  LISTEN RIGHT";
                retroLabels[1].text=HearingActive?"2  •  TAP LEFT":"2  •  LISTEN LEFT";
                retroButtons[0].interactable=retroButtons[1].interactable=!ListeningBusy;
            }
            retroExtra.gameObject.SetActive(extra);retroExtra.interactable=true;
            retroExtraText.text=listening?"FINISH EXAM":activeExam==Exam.Hand?"ASK FOR A FIST [T]":activeExam==Exam.Cough?"LISTEN AGAIN [T]":lampOn?"LIGHT OFF [F]":"SHINE LIGHT [F]";
            bool missing=!examRunning&&!dialogueDocuments&&RetroCanAsk&&speakingVisitor.PrescriptionRequired&&speakingVisitor.Rx==null;
            retroExtra2.gameObject.SetActive(missing);retroExtra2.interactable=missing;retroExtraText2.text="ASK FOR PRESCRIPTION";
            retroLine.rectTransform.anchorMin=new Vector2(0,extra||missing?.49f:.27f);
            retroHint.text=examRunning && activeExam==Exam.Cheek?"Check for shallow scratches or a cluster of pus-filled bumps.":
                examRunning && activeExam==Exam.Light && speakingVisitor.MedicineCode=="L-05"?"Look for redness and tears. Compare pupils before and after the light.":
                throat && speakingVisitor.IsThroatCase ?
                "Check the inner cheeks and tongue for white patches. Compare eyes and ID." :
                HearingActive?"Watch the patient’s reaction.":listening?"1 / 2 — test right / left":shift.IsGuidedVisit&&examRunning&&activeExam==Exam.Light?PupilGuide():"";
            bool pip=examRunning&&(activeExam==Exam.Hand||activeExam==Exam.Scrape)&&!dialogueDocuments;
            retroInspection.SetActive(pip);retroInspectionCamera.enabled=pip;
            if(pip){retroInspectionTitle.text="INSPECTION: HAND";Vector3 aim=wrist.TransformPoint(new Vector3(0,-.072f,0));Vector3 d=(roomCamera.transform.position-aim).normalized;retroInspectionCamera.transform.position=aim+d*.29f+Vector3.up*.055f;retroInspectionCamera.transform.LookAt(aim,Vector3.up);retroInspectionCamera.cullingMask=roomCamera.cullingMask;}
        }
    }
}
