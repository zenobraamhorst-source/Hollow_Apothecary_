using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private GameObject counterShade;
        private SkinnedMeshRenderer counterShadeSkin;
        private Transform counterMonsterHead;
        private MaterialPropertyBlock counterShadeLighting;
        private bool counterGlimpseActive, forceConversationScare146;
        private float forcedPassUntil147=-1f, forcedPeekAt147=-1f, forcedPassRetry147;
        private bool counterTestView148, suddenPass148;
        private float suddenDue148=-1f, glimpseGait148, glimpseSpeed148, glimpseRetry148;
        private Vector3[] glimpseRoute148;
        private int glimpseSegment148;
        private readonly Collider[] schimOverlaps148=new Collider[48];
        private readonly RaycastHit[] schimCasts148=new RaycastHit[48];

        private void BuildCounterShade()
        {
            counterShade = Instantiate(blackShape, room.transform);
            counterShade.name = "The Black Shape — continuous waiting-room pass";
            counterShadeSkin = counterShade.GetComponent<SkinnedMeshRenderer>();
            counterMonsterHead = ShadowBone(counterShadeSkin.bones, "Head");
            counterShadeLighting = new MaterialPropertyBlock();
        }

        private void ResetConversationScare()
        {
            counterGlimpseActive=forceConversationScare146=counterTestView148=suddenPass148=false;
            forcedPassUntil147=forcedPeekAt147=suddenDue148=-1f;
            forcedPassRetry147=0f;
            glimpseRoute148=null;
            counterShade.SetActive(false);
        }

        private void UpdateConversationScare()
        {
            if(counterGlimpseActive)
            {
                AnimateCounterPass148();
                return;
            }

            // This stand-alone preview stages a free aisle, rather than trying
            // to create a route through the counter or the reserve cabinets.
            if(testMode && suddenDue148>=0f)
            {
                if(screen!=ScreenAt.None){suddenDue148=-1f;return;}
                if(Time.time<suddenDue148)return;
                suddenDue148=-1f;
                if(TryWaitingPass148(true,out Vector3[] route))
                    BeginCounterPass148(route,true);
                else
                {
                    Debug.LogWarning("Schim preview: waiting-room route is obstructed.");
                    Say("Schim preview blocked. Reopen F8 to reset the room.",4f);
                }
                return;
            }

            if(testMode && forcedPeekAt147>=0f)
            {
                UpdateForcedPeek148();
                return;
            }
            bool forced=testMode && forceConversationScare146;
            if(forced && (screen!=ScreenAt.Dialogue || Time.time>=forcedPassUntil147))
            {
                // A failed preview must never throw the player out of dialogue.
                if(screen==ScreenAt.Dialogue)
                    Debug.LogWarning("Schim preview: no clear waiting-room pass after route search.");
                forceConversationScare146=counterTestView148=false;
                forcedPassUntil147=-1f;
                return;
            }

            if ((!forced && (shift.Stage<1 || shift.Completed==0)) || screen!=ScreenAt.Dialogue ||
                dialogueDocuments || ListeningTestActive || roomCamera.fieldOfView<26f ||
                speakingVisitor==null || speakingVisitor.Kind!=VisitorKind.Double ||
                Time.time<dialogueStarted+1.5f || dialogueView<.7f ||
                (!forced && !ScareAvailable(QuietScare.CounterShape,Time.time)))return;

            if(Time.time<forcedPassRetry147)return;
            forcedPassRetry147=Time.time+.32f;
            if(!TryWaitingPass148(false,out Vector3[] pass))return;
            if(!forced && !TryTakeScare(QuietScare.CounterShape,Time.time))return;
            forceConversationScare146=false;
            forcedPassUntil147=-1f;
            BeginCounterPass148(pass,false);
        }

        private void UpdateForcedPeek148()
        {
            if(screen!=ScreenAt.Dialogue || !VisitorReachable)
            {forcedPeekAt147=-1f;return;}
            if(Time.time<forcedPeekAt147 || dialogueView<.7f)return;
            if(!dialogueDocuments && !ListeningTestActive && roomCamera.fieldOfView>=26f)
            {
                Vector3 anchor=BehindVisitorEyes();
                if(Framed(anchor,.04f))
                {
                    forcedPeekAt147=-1f;
                    StartSafeScare(QuietScare.EyesBehindVisitor,Time.time,controller.transform.position);
                    return;
                }
            }
            if(Time.time>=forcedPeekAt147+4f)
            {
                forcedPeekAt147=-1f;
                Debug.LogWarning("Schim preview: consultation camera could not frame the peek.");
            }
        }

        // Do not mistake invisible interaction boxes for furniture or walls.
        // Doors, furniture and structural colliders remain solid.
        private bool SchimObstacle148(Collider hit)
        {
            if(hit==null || hit.isTrigger)return false;
            if(hit.transform.IsChildOf(controller.transform))return false;
            if(hit.GetComponent<Renderer>()==null &&
                (targets.ContainsKey(hit) || hit.transform.IsChildOf(visitor.transform)))return false;
            return true;
        }

        private bool SchimBodyClear148(Vector3 a,Vector3 b)
        {
            const float radius=.265f;
            Vector3 low=Vector3.up*.39f, high=Vector3.up*1.52f;
            int n=Physics.OverlapCapsuleNonAlloc(a+low,a+high,radius,schimOverlaps148,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)if(SchimObstacle148(schimOverlaps148[i]))return false;
            n=Physics.OverlapCapsuleNonAlloc(b+low,b+high,radius,schimOverlaps148,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)if(SchimObstacle148(schimOverlaps148[i]))return false;
            Vector3 delta=b-a;
            if(delta.sqrMagnitude<.0004f)return true;
            n=Physics.CapsuleCastNonAlloc(a+low,a+high,radius,delta.normalized,schimCasts148,
                delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)if(SchimObstacle148(schimCasts148[i].collider))return false;
            return true;
        }

        // Use the baked low-run envelope, rotated into the actual travel
        // direction. The old 2.28m cube wrongly rejected usable room edges.
        private bool SchimRunHidden148(Vector3 feet,Quaternion facing)
        {
            Bounds local=ShadowPoseBounds("LowEscape");
            Vector3 centre=feet+facing*local.center;
            Vector3 ext=local.extents;
            bool left=true,right=true,below=true,above=true,behind=true;
            for(int x=-1;x<=1;x+=2)
            for(int y=-1;y<=1;y+=2)
            for(int z=-1;z<=1;z+=2)
            {
                Vector3 v=roomCamera.WorldToViewportPoint(centre+facing*new Vector3(
                    x*(ext.x+.03f),y*(ext.y+.03f),z*(ext.z+.03f)));
                if(v.z<=.02f)continue;
                behind=false;
                left&=v.x<-.012f;right&=v.x>1.012f;
                below&=v.y<-.012f;above&=v.y>1.012f;
            }
            return behind||left||right||below||above;
        }

        private bool SchimRouteClear148(Vector3[] route)
        {
            for(int i=0;i<route.Length;i++)
                if(StalkArea(route[i])!=ShadowArea.Shop)return false;
            for(int i=1;i<route.Length;i++)
                if(!SchimBodyClear148(route[i-1],route[i]))return false;
            return true;
        }

        // Fixed room-aware lanes. The central curve passes well behind the
        // visitor; the tails move closer to the counter and leave the frame.
        // Direction can be reversed without moving or scaling the monster.
        private bool TryWaitingPass148(bool sudden,out Vector3[] result)
        {
            result=null;
            float first=roomCamera.transform.position.x<-.91f?-1f:1f;
            foreach(float sign in new[]{first,-first})
            foreach(float edgeZ in sudden?new[]{1.14f,1.26f,1.93f}:new[]{1.14f,1.03f,.92f})
            foreach(float midZ in sudden?new[]{2.65f,2.82f,2.45f}:new[]{1.88f,1.73f,2.04f})
            foreach(float edgeX in new[]{3.46f,3.60f,3.66f})
            {
                Vector3[] path={
                    new Vector3(-sign*edgeX,0,edgeZ),
                    new Vector3(-sign*2.35f,0,midZ),
                    new Vector3(-.91f,0,midZ),
                    new Vector3(sign*2.35f,0,midZ),
                    new Vector3(sign*edgeX,0,edgeZ)
                };
                // On one side avoid a doubled-back segment when passing
                // the visitor; the central x coordinate lies between lanes.
                Quaternion entry=Quaternion.LookRotation(path[0]-path[1]);
                Quaternion exit=Quaternion.LookRotation(path[3]-path[4]);
                if(!SchimRunHidden148(path[0],entry)||!SchimRunHidden148(path[4],exit))continue;
                if(!SchimRouteClear148(path))continue;
                // At least one shoulder-height point either side of the
                // customer must be visible through the actual hatch.
                bool visible=false;
                foreach(float off in new[]{-.72f,.72f,-1.1f,1.1f})
                {
                    Vector3 point=new Vector3((sudden?0f:-.91f)+off,1.57f,midZ);
                    if(Framed(point,.055f)&&ClearScareSight(roomCamera.transform.position,point,true))
                    {visible=true;break;}
                }
                if(!visible && !sudden && !forceConversationScare146)continue;
                result=path;return true;
            }
            return false;
        }

        private void BeginCounterPass148(Vector3[] route,bool sudden)
        {
            glimpseRoute148=route;
            glimpseSegment148=1;
            glimpseSpeed148=1.1f;
            glimpseGait148=0f;
            glimpseRetry148=0f;
            suddenPass148=sudden;
            counterShade.transform.SetPositionAndRotation(route[0],Quaternion.LookRotation(route[0]-route[1]));
            PoseShadowRig(counterShadeSkin.bones,"LowEscape",0f);
            QuietSchimLight148(counterShadeSkin,counterShadeLighting,.42f,.09f);
            counterShade.SetActive(true);
            counterGlimpseActive=true;
            PlayCreaturePassby(route[0]);
        }

        private void AnimateCounterPass148()
        {
            Transform actor=counterShade.transform;
            Vector3 at=actor.position;
            if(glimpseRoute148==null){ResetConversationScare();return;}
            bool finished=glimpseSegment148>=glimpseRoute148.Length;
            if(finished)
            {
                if(SchimRunHidden148(at,actor.rotation)||SchimBehindCover148(at))
                {ResetConversationScare();return;}
                // If the player follows the apparition, keep it in the room
                // and move toward another clear edge. Never pop off on a timer.
                if(Time.time>=glimpseRetry148)
                {
                    glimpseRetry148=Time.time+.35f;
                    foreach(Vector3 p in new[]{
                        new Vector3(at.x>0?3.56f:-3.56f,0,3.45f),
                        new Vector3(at.x>0?3.56f:-3.56f,0,1.16f),
                        new Vector3(at.x>0?-3.56f:3.56f,0,2.18f)})
                    {
                        if(Vector3.Distance(at,p)<.65f || !SchimBodyClear148(at,p))continue;
                        glimpseRoute148=new[]{at,p};glimpseSegment148=1;finished=false;break;
                    }
                }
            }
            if(!finished)
            {
                Vector3 target=glimpseRoute148[glimpseSegment148];
                if(Vector3.Distance(at,target)<.12f)
                {
                    glimpseSegment148++;
                    if(glimpseSegment148>=glimpseRoute148.Length)return;
                    target=glimpseRoute148[glimpseSegment148];
                }
                Vector3 delta=target-at;
                if(delta.sqrMagnitude>.0001f)
                {
                    float desired=suddenPass148?4.7f:3.85f;
                    glimpseSpeed148=Mathf.MoveTowards(glimpseSpeed148,desired,Time.deltaTime*9.5f);
                    Vector3 next=Vector3.MoveTowards(at,target,glimpseSpeed148*Time.deltaTime);
                    if(SchimBodyClear148(at,next))
                    {
                        actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(-delta),Time.deltaTime*420f);
                        actor.position=next;
                        glimpseGait148+=Vector3.Distance(at,next);
                    }
                    else {glimpseSegment148=glimpseRoute148.Length;glimpseSpeed148=0f;}
                }
            }
            if(finished)glimpseSpeed148=Mathf.MoveTowards(glimpseSpeed148,0f,Time.deltaTime*9.5f);
            float cycle=glimpseGait148/1.58f*shadowClips["LowEscape"].Duration;
            BlendShadowRig134(counterShadeSkin.bones,"Idle",Time.time,"LowEscape",cycle,
                Mathf.Clamp01(glimpseSpeed148/2.5f),false);
            if(!suddenPass148)
            {
                // Keep the torso in the direction of travel; only the neck and
                // head glance at the player as the body crosses the hatch.
                float glance=(1f-Mathf.SmoothStep(0f,1f,
                    Mathf.InverseLerp(.25f,1.6f,Mathf.Abs(actor.position.x-VisitorAtDesk.x))))*.75f;
                SchimGlance148(counterShadeSkin.bones,actor,glance);
            }
            QuietSchimLight148(counterShadeSkin,counterShadeLighting,.44f,.10f);
        }

        private bool SchimBehindCover148(Vector3 feet)
        {
            Vector3 eye=roomCamera.transform.position;
            return !ClearScareSight(eye,feet+Vector3.up*1.85f,true) &&
                !ClearScareSight(eye,feet+Vector3.up*1.15f,true) &&
                !ClearScareSight(eye,feet+Vector3.up*.40f,true);
        }
    }
}
