using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // A per-instance light treatment. Damage/chase actors retain the
        // existing material settings; quiet sightings are charcoal silhouettes.
        private static void QuietSchimLight148(SkinnedMeshRenderer skin,MaterialPropertyBlock block,
            float darkness,float reveal)
        {
            block.SetFloat("_GlimpseShade",Mathf.Clamp(darkness,.12f,1f));
            block.SetFloat("_Reveal",Mathf.Clamp01(reveal));
            block.SetVector("_ClipPlane",new Vector4(0,0,0,1));
            skin.SetPropertyBlock(block);
        }

        // Lower the actual pelvis, not the mesh scale. Foot targets are
        // captured before the lowering and re-solved by the existing two-bone
        // IK routine, so knees bend and feet remain planted.
        private void TuckSchim148(Transform actor,Transform[] bones,float depth,float lean,float roll=0f)
        {
            if(depth<=.001f&&Mathf.Abs(lean)<.001f&&Mathf.Abs(roll)<.001f)return;
            Transform root=bones[0],pelvis=ShadowBone(bones,"Pelvis");
            Transform lFoot=ShadowBone(bones,"Foot.L"),rFoot=ShadowBone(bones,"Foot.R");
            Vector3 left=lFoot.position,right=rFoot.position;
            Quaternion lf=lFoot.rotation,rf=rFoot.rotation;
            root.position-=Vector3.up*Mathf.Clamp(depth,0f,.88f);
            AimSabotageLimb(ShadowBone(bones,"Thigh.L"),ShadowBone(bones,"Shin.L"),lFoot,left,1f,0f,-actor.forward);
            AimSabotageLimb(ShadowBone(bones,"Thigh.R"),ShadowBone(bones,"Shin.R"),rFoot,right,1f,0f,-actor.forward);
            lFoot.rotation=lf;rFoot.rotation=rf;
            Transform spine=ShadowBone(bones,"Spine"),chest=ShadowBone(bones,"Chest");
            Transform neck=ShadowBone(bones,"Neck");
            spine.rotation=Quaternion.AngleAxis(-.58f*lean,actor.right)*spine.rotation;
            chest.rotation=Quaternion.AngleAxis(-.42f*lean,actor.right)*chest.rotation;
            chest.rotation=Quaternion.AngleAxis(roll,actor.forward)*chest.rotation;
            neck.rotation=Quaternion.AngleAxis(.62f*lean,actor.right)*neck.rotation;
            float tuck=Mathf.SmoothStep(0f,1f,depth/.68f);
            if(tuck>.001f)
            {
                // Pull both hands inward toward the waist. The long arms
                // retain their real lengths and no bone scale is changed.
                Vector3 goal=pelvis.position-actor.forward*.22f+Vector3.up*.08f;
                AimSabotageLimb(ShadowBone(bones,"UpperArm.L"),ShadowBone(bones,"Forearm.L"),
                    ShadowBone(bones,"Hand.L"),goal+actor.right*.18f,tuck*.92f,0f,actor.right);
                AimSabotageLimb(ShadowBone(bones,"UpperArm.R"),ShadowBone(bones,"Forearm.R"),
                    ShadowBone(bones,"Hand.R"),goal-actor.right*.18f,tuck*.92f,0f,-actor.right);
            }
        }

        // Distribute a limited gaze turn through chest, neck and head rather
        // than snapping the complete character or twisting one joint 180 degrees.
        private void SchimGlance148(Transform[] bones,Transform actor,float amount)
        {
            if(amount<=.001f)return;
            Transform chest=ShadowBone(bones,"Chest"),neck=ShadowBone(bones,"Neck"),skull=ShadowBone(bones,"Head");
            Vector3 forward=Vector3.ProjectOnPlane(-skull.forward,Vector3.up);
            Vector3 toward=Vector3.ProjectOnPlane(roomCamera.transform.position-skull.position,Vector3.up);
            if(forward.sqrMagnitude<.001f||toward.sqrMagnitude<.001f)return;
            float yawDelta=Mathf.Clamp(Vector3.SignedAngle(forward,toward,Vector3.up),-74f,74f)*amount;
            chest.rotation=Quaternion.AngleAxis(yawDelta*.18f,Vector3.up)*chest.rotation;
            neck.rotation=Quaternion.AngleAxis(yawDelta*.33f,Vector3.up)*neck.rotation;
            skull.rotation=Quaternion.AngleAxis(yawDelta*.49f,Vector3.up)*skull.rotation;
        }

        private void PoseTuckedPeek148(Transform actor,SkinnedMeshRenderer skin,float age,float crouch,float roll,float glance)
        {
            Transform[] bones=skin.bones;
            // Blend in a slight breathing cycle without replacing the
            // pose every time the actor changes direction.
            BlendShadowRig134(bones,"WindowPeek",.36f,"Idle",age,.13f,false);
            TuckSchim148(actor,bones,crouch,22f+Mathf.Clamp01(crouch/.86f)*40f,roll);
            SchimGlance148(bones,actor,glance);
        }
    }
}
