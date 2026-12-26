using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int ClerkMaxHP=100, GlobDamage=20, LungeDamage=35, HeavyDamage=25;
        private const float GlobRadius=.17f, GlobWindup=1.16f, GlobSpeed69=15f;
        private int clerkHP=ClerkMaxHP;
        private GameObject glob68;
        private bool throwingGlob, globInFlight;
        private float globCooldown, globAge;
        private Vector3 globAim, globVelocity;

        private void BuildGlob()
        {
            glob68=Node("Remnant glob",room.transform,Vector3.zero);
            Transform root=glob68.transform;
            Shape("Clot",PrimitiveType.Sphere,root,Vector3.zero,new Vector3(.35f,.32f,.41f),slurryMaterial);
            for(int i=0;i<6;i++)
            {
                float a=i*2.39f;
                Vector3 p=new Vector3(.107f*Mathf.Cos(a),.105f*Mathf.Sin(a),.06f-.047f*i);
                Shape("Trailing clot",PrimitiveType.Sphere,root,p,new Vector3(.135f,.14f,.22f),slurryMaterial);
            }
            foreach(Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer=ExteriorLayer;
            glob68.SetActive(false);
        }

        private void ClearGlob()
        {
            throwingGlob=globInFlight=false;
            if(glob68!=null) glob68.SetActive(false);
        }

        private void HurtClerk(int amount,string cause)
        {
            if(clerkHP<=0 || !RemnantOutside || shift.Mode==TurnMode.Finished) return;
            effects.PlayOneShot(hit,.76f);
            ApplyClerkDamage(amount,cause,"The Remnant caught you.");
            if(clerkHP>0) Say(cause+"   -"+amount+" HP",1.65f);
        }

        private void ApplyClerkDamage(int amount,string cause,string fatalMessage)
        {
            if(clerkHP<=0 || shift.Mode==TurnMode.Finished) return;
            clerkHP=Mathf.Max(0,clerkHP-amount);
            injuryAt=Time.time; damageShownUntil=Time.time+.64f;
            shift.RecordIncident(cause+" (-"+amount+" HP).");
            if(clerkHP==0) { ClearGlob(); shift.Abort(fatalMessage); }
        }

        private Vector3 GlobOrigin => remnant.transform.position+Vector3.up*1.52f+strikeHeading*.72f;
        private void WindUpGlob(float t)
        {
            Transform g=glob68.transform;
            g.position=GlobOrigin;
            g.localScale=Vector3.one*Mathf.SmoothStep(.13f,1f,t);
            g.rotation=Quaternion.LookRotation(strikeHeading);
            glob68.SetActive(true);
        }

        private void ReleaseGlob()
        {
            throwingGlob=false;
            globCooldown=3.825f;
            // Keep the aim sampled at the beginning of the warning. No homing after release.
            Vector3 start=GlobOrigin;
            Vector3 from=remnant.transform.position+Vector3.up*1.52f;
            if(!RemnantOutside || Physics.SphereCast(from,GlobRadius,strikeHeading,out _, .72f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                ClearGlob(); return;
            }
            Vector3 d=globAim-start;
            globVelocity=(d.sqrMagnitude>.0001f?d.normalized:strikeHeading)*GlobSpeed69;
            globAge=0; globInFlight=true;
            glob68.transform.position=start;
            glob68.transform.localScale=Vector3.one;
            glob68.SetActive(true);
            blubMouth.PlayOneShot(blubPull[1],.95f);
        }

        private void TickGlob(float dt)
        {
            globCooldown=Mathf.Max(0,globCooldown-dt);
            if(!globInFlight) return;
            if(!RemnantOutside || remnantHP<=0) { ClearGlob(); return; }
            Vector3 start=glob68.transform.position;
            Vector3 step=globVelocity*dt;
            globAge+=dt;
            float length=step.magnitude;
            if(length<.000001f) return;
            Vector3 dir=step/length;
            bool blocked=Physics.SphereCast(start,GlobRadius,dir,out RaycastHit obstacle,length,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float travel=blocked?obstacle.distance:length;
            // The controller and trolley are on Ignore Raycast. Include the parked trolley as cover.
            Ray ray=new Ray(start,dir);
            if(tankCollider.enabled && tankCollider.Raycast(ray,out RaycastHit cart,travel))
            {
                travel=cart.distance; blocked=true;
            }
            Vector3 end=start+dir*travel;
            // Sample the swept ball against the upright player capsule, including long frames.
            Vector3 centre=controller.transform.TransformPoint(controller.center);
            float spine=controller.height*.5f-controller.radius, radius=controller.radius+GlobRadius;
            int samples=Mathf.Max(1,Mathf.CeilToInt(travel/.09f));
            for(int i=0;i<=samples;i++)
            {
                Vector3 gap=Vector3.Lerp(start,end,i/(float)samples)-centre;
                gap.y-=Mathf.Clamp(gap.y,-spine,spine);
                if(gap.sqrMagnitude>radius*radius) continue;
                ClearGlob();
                HurtClerk(GlobDamage,"Glob hit");
                return;
            }
            if(blocked || globAge>1.55f)
            {
                ClearGlob();
                blubFeet.PlayOneShot(blubPull[2],.42f);
                return;
            }
            glob68.transform.SetPositionAndRotation(end,Quaternion.LookRotation(globVelocity));
        }
    }
}
