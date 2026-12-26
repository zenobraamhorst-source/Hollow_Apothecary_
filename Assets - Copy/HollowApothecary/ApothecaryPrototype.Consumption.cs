using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // This goal is independent of the existing animation/attack state.
        private enum Consumption { Off, Roar, Rush, Counter, Wrap, Blast }
        private Consumption consumption;
        private const float Turn73=1.35f, Counter73=4f, Wrap73=7f;
        private static readonly Vector3 Approach73=new Vector3(-.90f,0f,6.06f);
        private static readonly Vector3 Core73=new Vector3(-.90f,1.34f,5.31f);
        private float phase73, routeStall73;
        private Vector3 jumpFrom73;
        private Quaternion jumpFacing73;
        private bool provoke73;
        private float retreatSkin73, retreatY73;
        private bool Rushing73 => consumption==Consumption.Rush;
        private bool Breach73 => consumption==Consumption.Blast;
        private float Pace73 => consumption==Consumption.Off ? 1f :
            1.4f*(remnantHP*5<=RemnantMax ? 1.15f : 1f);

        private void BeginGoal73(Consumption goal)
        {
            consumption=goal;
            phase73=routeStall73=nextBlubRoute=0f;
            detour73=-1;
            ClearGlob();
            remnantLunge=struckClerk=false;
            BlubState(RemnantMotion.Hunt);
            if(goal==Consumption.Counter)
            {
                globCooldown=0f;
                blubMouth.pitch=1.12f;
                blubMouth.PlayOneShot(blubTell,.85f);
            }
            if(goal==Consumption.Rush)
            {
                // Invalidate a path calculated for the player, even if they just went inside.
                wasSheltered=false;
                MapBlubRoutes(Approach73);
                nextBlubRoute=Time.time+.41f;
            }
        }

        private void ReactToHit73()
        {
            if(remnantHP<=0)
            {
                float growth=consumption==Consumption.Wrap ? phase73 : 0f;
                ResetConsumption73();
                if(growth>.8f)
                {
                    retreatSkin73=growth;
                    retreatY73=remnant.transform.position.y;
                    facade73.SetActive(true);
                }
                return;
            }
            if(consumption==Consumption.Off && remnantHP*2<=RemnantMax)
            {
                BeginGoal73(Consumption.Roar);
                provoke73=false;
                growth69.Stop();
                roar69.Play();
                cue73.PlayOneShot(alarm73,.78f);
            }
            else if(consumption==Consumption.Roar) provoke73=true;
            else if(Rushing73) BeginGoal73(Consumption.Counter);
            // Counter hits do not extend the clock. Attachment is irreversible unless killed.
        }

        private void BeginWrap73()
        {
            BeginGoal73(Consumption.Wrap);
            jumpFrom73=remnant.transform.position;
            jumpFacing73=remnant.transform.rotation;
            blubFeet.Stop();
            blubWhisper.Stop();
            blubMouth.Stop();
            facade73.SetActive(true);
            DressFacade73(0f);
        }

        private bool AdvanceGoal73(float dt)
        {
            if(consumption==Consumption.Off) return false;
            float old=phase73;
            phase73+=dt;
            Transform body=remnant.transform;
            if(consumption==Consumption.Roar)
            {
                Vector3 heading=Flat65(Approach73-body.position);
                if(heading.sqrMagnitude>.0001f)
                    body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(heading),
                        245f*dt*PourEase(.12f,.48f,phase73));
                float pulse=Mathf.Sin(Mathf.PI*Mathf.Clamp01(phase73/Turn73));
                PoseBlub(0f,pulse*(.66f+.23f*Mathf.Sin(21f*phase73)),0f,1f);
                if(phase73>=Turn73) BeginGoal73(provoke73 ? Consumption.Counter : Consumption.Rush);
                return true;
            }
            if(consumption==Consumption.Counter && (phase73>=Counter73 || !RemnantOutside))
                BeginGoal73(Consumption.Rush);
            if(Rushing73)
            {
                Vector3 delta=Flat65(Approach73-body.position);
                if(delta.sqrMagnitude<=.52f*.52f && BlubLine(body.position,Approach73,.44f))
                {
                    BeginWrap73();
                    return true;
                }
                return false;
            }
            if(consumption!=Consumption.Wrap) return Breach73;

            float fly=PourEase(0f,.88f,phase73);
            float flatten=PourEase(.68f,1.62f,phase73);
            float swell=PourEase(5.8f,6.88f,phase73);
            body.position=Vector3.Lerp(jumpFrom73,Core73-Vector3.up*.71f,fly)
                +Vector3.up*(.83f*Mathf.Sin(fly*Mathf.PI));
            body.rotation=Quaternion.Slerp(jumpFacing73,Quaternion.LookRotation(Vector3.forward),fly);
            body.localScale=Vector3.Scale(BlubAdultSize,new Vector3(1f+.27f*flatten,.99f-.19f*flatten,1f-.62f*fly))*
                (1f+swell*.39f+.035f*Mathf.Sin(phase73*12f));
            PoseBlub(0f,0f,0f,1f);
            if(old<.82f && phase73>=.82f)
            {
                cue73.PlayOneShot(hit,.83f);
                growth69.Play();
            }
            DressFacade73(phase73);
            if(phase73>=5f)
            {
                float shake=PourEase(5f,6.85f,phase73);
                if(mainsOn) SetOutageLights(Mathf.Sin(phase73*23f)+.6f*Mathf.Sin(phase73*47f)<-.45f?0f:1f);
                if(screen==ScreenAt.None)
                    roomCamera.transform.localPosition=Vector3.up*1.66f+
                        new Vector3(.016f*Mathf.Sin(phase73*64f),.024f*Mathf.Sin(phase73*49f),0f)*shake;
            }
            if(phase73>=6.82f && !hushed73)
            {
                hushed73=true;
                AudioListener.volume=0f;
            }
            if(phase73>=Wrap73) Detonate73();
            return true;
        }

        private void ResetConsumption73()
        {
            if(consumption==Consumption.Wrap || Breach73)
            {
                if(mainsOn) SetOutageLights(1f);
                if(roomCamera!=null) roomCamera.transform.localPosition=Vector3.up*1.66f;
                if(remnant!=null) remnant.transform.localScale=BlubAdultSize;
            }
            if(hushed73 || Breach73) AudioListener.volume=sound?masterVolume:0f;
            if(Breach73 && pauseBlur!=null) pauseBlur.enabled=false;
            if(facade73!=null) facade73.SetActive(false);
            if(cue73!=null) cue73.Stop();
            hushed73=provoke73=false;
            consumption=Consumption.Off;
            retreatSkin73=phase73=routeStall73=0f;
        }

        private void DrawUrgency73()
        {
            bool attached=consumption==Consumption.Wrap;
            string line=attached?"STOP IT BEFORE IT CONSUMES THE PHARMACY":"DON'T LET IT REACH THE PHARMACY";
            float beat=.5f+.5f*Mathf.Sin(Time.time*6.4f);
            Fill(new Rect(313,5,654,41),new Color(.036f,.003f,.006f,.88f));
            Caption(new Rect(314,7,652,38),line,23,new Color(1f,.21f+.12f*beat,.17f),TextAnchor.MiddleCenter);
            if(consumption==Consumption.Counter && remnantMotion!=RemnantMotion.Telegraph)
                Caption(new Rect(425,71,430,26),"COUNTERATTACK",14,Amber,TextAnchor.MiddleCenter);
        }

        // Fast, reproducible street scenario, using the same controller as a normal fight.
        private void StageConsumption73()
        {
            framePour=false;
            AnimatePour(BlubGrowthDuration);
            SoundEmergence(BlubGrowthDuration);
            blubStride=0f;
            remnant.transform.SetPositionAndRotation(new Vector3(3.41f,0f,8.52f),Quaternion.LookRotation(Vector3.left));
            remnantHP=RemnantMax/2;
            LookFromTestSpot(new Vector3(-.5f,.03f,10.64f),new Vector3(1.78f,1.27f,6.17f));
            lampOn=true;
            ReactToHit73();
        }
    }
}
