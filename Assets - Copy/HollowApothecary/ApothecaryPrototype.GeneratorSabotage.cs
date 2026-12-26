using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private bool generatorSabotage, nightSabotageStarted;
        private float scheduledSabotageAt = -1f, sabotageKickAt, sabotageKickStarted;
        private int sabotageStrikes, sabotageMotionIndex;
        private bool sabotageImpactPlayed;
        private const float SabotageMotionPeriod=1.38f, SabotageContact=.46f;
        private AudioClip generatorKickClip;

        private void BeginGeneratorSabotage()
        {
            if (shift.Stage < 2 || generatorSabotage || ShadowAttackActive || shadowRetaliationAt >= 0f) return;
            StopBlackShape();
            generatorSabotage = nightSabotageStarted = true;
            sabotageStrikes = sabotageMotionIndex = 0;
            sabotageImpactPlayed = false;
            sabotageKickStarted = Time.time;
            sabotageKickAt = Time.time + 10f;
            Vector3 feet = GeneratorSite + new Vector3(-.93f,0,0);
            blackShape.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(feet-GeneratorSite));
            blackShape.SetActive(true);
            shadowArea = ShadowArea.Alley;
            Say("Something is outside by the generator.", 2.8f);
        }
        private void UpdateGeneratorSabotage()
        {
            if (!nightSabotageStarted && shift.Stage >= 2 && shift.Mode != TurnMode.Arrival && shift.Mode != TurnMode.Closing)
            {
                if (scheduledSabotageAt < 0f) scheduledSabotageAt = Time.time + Random.Range(95f,145f);
                if (Time.time >= scheduledSabotageAt && !ShadowAttackActive && !HorrorSceneInProgress && !SafeScareInProgress)
                    BeginGeneratorSabotage();
            }
            if (!generatorSabotage) return;
            float now = Time.time;
            // Fuel loss is independent of animation/audio: exactly ten percentage points per ten seconds.
            while (now >= sabotageKickAt)
            {
                sabotageStrikes++;
                double lost = shift.Supply.SabotageStrike(false);
                powerNotice = "GENERATOR UNDER ATTACK";
                if (lost > 0) shift.RecordIncident("Generator sabotage: lost " + System.Math.Ceiling(lost) + "% fuel.");
                sabotageKickAt += 10f;
            }
            float elapsed = now - sabotageKickStarted;
            int motion = Mathf.FloorToInt(elapsed/SabotageMotionPeriod);
            if (motion != sabotageMotionIndex) { sabotageMotionIndex=motion; sabotageImpactPlayed=false; }
            float phase = Mathf.Repeat(elapsed,SabotageMotionPeriod);
            bool kicking = motion % 3 == 0;
            if (!sabotageImpactPlayed && phase >= SabotageContact)
            {
                sabotageImpactPlayed=true;
                generatorEffects.PlayOneShot(generatorKickClip,kicking?1f:.79f);
                lightDipStarted=now;
            }
            PoseShadowRig(shadowRig,"Idle",now);
            float wind = Mathf.Sin(Mathf.PI*Mathf.InverseLerp(0f,.30f,phase));
            float strike = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.16f,SabotageContact,phase)) *
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(SabotageContact,.95f,phase)));
            // Aim the actual articulated limbs at the generator rather than rotate the complete monster.
            Vector3 facing = (GeneratorSite-blackShape.transform.position).normalized;
            Vector3 across=blackShape.transform.right;
            shadowChest.rotation=Quaternion.AngleAxis((kicking?-9f:17f)*strike,across)*shadowChest.rotation;
            if (kicking)
            {
                Transform foot=ShadowBone(shadowRig,"Foot.R");
                Vector3 goal=GeneratorSite+Vector3.up*.39f-facing*.31f;
                AimSabotageLimb(shadowRightLeg,shadowRightShin,foot,goal,strike,wind,Vector3.up);
            }
            else
            {
                bool right=motion%3==1;
                Transform arm=right?shadowRightArm:shadowLeftArm;
                Transform elbow=right?shadowRightElbow:shadowLeftElbow;
                Transform hand=ShadowBone(shadowRig,right?"Hand.R":"Hand.L");
                Vector3 goal=GeneratorSite+Vector3.up*.78f-facing*.40f+across*(right?-.11f:.11f);
                AimSabotageLimb(arm,elbow,hand,goal,strike,wind,across*(right?-1f:1f));
            }
            LightBlackShape(lampOn && StalkerVisible(blackShape.transform.position) ? .75f : 0f);
        }
        private static void AimSabotageLimb(Transform upper,Transform lower,Transform tip,Vector3 contact,float strike,float wind,Vector3 bend)
        {
            Vector3 start=upper.position, joint=lower.position, end=tip.position;
            float a=Vector3.Distance(start,joint), b=Vector3.Distance(joint,end);
            if(a<.001f || b<.001f)return;
            Vector3 target=Vector3.Lerp(end+bend*.13f*wind,contact,strike);
            Vector3 delta=target-start;
            if(delta.sqrMagnitude<.00001f)return;
            Vector3 axis=delta.normalized;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.002f,a+b-.002f);
            float along=(a*a-b*b+d*d)/(2f*d);
            Vector3 pole=Vector3.ProjectOnPlane(joint-start,axis).normalized;
            if(pole.sqrMagnitude<.001f)pole=Vector3.ProjectOnPlane(bend,axis).normalized;
            if(pole.sqrMagnitude<.001f)pole=Vector3.Cross(axis,Vector3.forward).normalized;
            Vector3 nextJoint=start+axis*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(joint-start,nextJoint-start)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(tip.position-lower.position,start+axis*d-lower.position)*lower.rotation;
        }
        private void RepelGeneratorSabotage()
        {
            if (!generatorSabotage) return;
            // Authoritative guard, independent of the weapon, raycast or door state.
            if (InsidePharmacyCombat120(controller.transform.position))
            {
                Say("Go outside to drive it away.", 2.2f);
                return;
            }
            generatorSabotage = false;
            generatorImpacts.Clear();
            StartShadowRetaliation();
            shadowAppearsAt = Time.time + 25f;
            nextShadowHit = shadowAppearsAt + 5f;
            powerNotice = shift.Supply.Leaking ? "FUEL LINE LEAKING" : "";
            Say("The entity is retreating.", 2.5f);
        }
    }
}
