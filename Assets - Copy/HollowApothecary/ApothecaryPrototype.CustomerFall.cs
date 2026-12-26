using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private sealed class CustomerFall74
        {
            public float Duration, Side, Heading, Roll, Fold, Cuff, Reach, Stagger;
            public readonly Transform[] Bones = new Transform[10];
            public readonly Quaternion[] Initial = new Quaternion[10];
            public readonly Quaternion[] Rest = new Quaternion[10];
            public readonly Transform[] Hands = new Transform[2];
            public Vector3 Idle, HeadOrigin;
            public Quaternion StartFacing;
            public Mesh Cloth, Neck;
            public WardrobePose Skin;
            public Vector3[] OriginalNeck, NeckPoints;
        }

        private float lastFall74;
        private static readonly float[] FallAngles74={-73f,73f,-47f,47f,-23f,23f};

        // Use the clone hierarchy, never the active visitor or the next customer's rig.
        private Transform CopiedJoint74(Transform original,Transform copy)
        {
            if(original==visitor.transform) return copy;
            return CopiedJoint74(original.parent,copy).GetChild(original.GetSiblingIndex());
        }

        private float ChooseFall74(Vector3 feet)
        {
            float best=float.NegativeInfinity, chosen=0f;
            foreach(float angle in FallAngles74)
            {
                Vector3 travel=Quaternion.Euler(0,angle,0)*Vector3.forward;
                float score=Random.value*2f;
                if(Mathf.Abs(lastFall74-angle)<10f) score-=4f;
                if(lastFall74*angle>0) score-=.62f;
                // Check the whole landing corridor at knee and shoulder height.
                if(Physics.CapsuleCast(feet+Vector3.up*.29f,feet+Vector3.up*.97f,.225f,
                    travel,out RaycastHit obstacle,1.98f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    score-=12f*(2f-obstacle.distance);
                foreach(BodyRecord other in bodies)
                {
                    if(other.Buried || other.Model==null || !other.Model.activeInHierarchy) continue;
                    Vector3 middle=other.Model.transform.TransformPoint(Vector3.forward);
                    float overlap=Flat65(middle-(feet+travel)).magnitude;
                    score-=Mathf.Max(0f,1.12f-overlap)*6f;
                }
                if(score>best) { best=score; chosen=angle; }
            }
            lastFall74=chosen;
            return chosen;
        }

        private void PrepareCustomerFall74(BodyRecord record)
        {
            var f=new CustomerFall74();
            record.Fall=f;
            f.Heading=ChooseFall74(record.Model.transform.position);
            f.Side=Mathf.Sign(f.Heading);
            f.Duration=Random.Range(.97f,1.23f);
            f.Fold=Random.Range(32f,53f);
            f.Stagger=Random.Range(.02f,.10f);
            f.Reach=Random.Range(.82f,1.13f);
            f.Roll=f.Heading+Random.Range(-12f,12f);
            f.Cuff=Mathf.Clamp01(rolledSleeve);
            // The parent points along the actual landing direction. The child's inverse
            // rotation keeps the first frame identical to the pose at the counter.
            Quaternion standing=record.Pose.rotation;
            record.Model.transform.rotation=Quaternion.Euler(0,f.Heading,0);
            record.Pose.rotation=standing;
            f.StartFacing=record.Pose.localRotation;
            for(int i=0;i<f.Bones.Length;i++)
            {
                f.Bones[i]=CopiedJoint74(customerBones[i],record.Pose);
                f.Initial[i]=f.Bones[i].localRotation;
            }
            f.Idle=f.Bones[0].localPosition;
            f.HeadOrigin=f.Bones[9].localPosition;
            for(int s=0;s<2;s++) f.Hands[s]=CopiedJoint74(palmRoots[s],record.Pose);
            f.Cloth=CopiedJoint74(customerClothes.transform,record.Pose).GetComponent<MeshFilter>().sharedMesh;
            f.Neck=f.Bones[0].Find("Neck and trapezius").GetComponent<MeshFilter>().sharedMesh;
            f.OriginalNeck=f.Neck.vertices;
            f.NeckPoints=new Vector3[f.OriginalNeck.Length];
            WardrobePose source=activeWardrobe.Wardrobe;
            f.Skin=new WardrobePose {
                Points=source.Points, Normals=source.Normals, CuffOffsets=source.CuffOffsets,
                RestJoints=source.RestJoints, Weights=source.Weights,
                DisplayPoints=new Vector3[source.Points.Length], DisplayNormals=new Vector3[source.Points.Length]
            };
            PlanLimbs74(f);
        }

        private static Quaternion TrunkEnd74(CustomerFall74 f)
            => Quaternion.AngleAxis(93.5f,Vector3.right)*Quaternion.Euler(0,-f.Roll,0);

        // Orient the two segments separately, keeping their original lengths. A lower
        // shoulder reaches out, the upper arm relaxes across the front of the torso.
        private static void PlanLimbs74(CustomerFall74 f)
        {
            Quaternion trunk=TrunkEnd74(f);
            for(int s=0;s<2;s++)
            {
                int arm=1+s*2, leg=5+s*2;
                float sign=s==0?-1f:1f;
                bool low=sign==f.Side;
                float sideOn=Mathf.InverseLerp(12f,73f,Mathf.Abs(f.Roll));
                float outward=Mathf.Lerp(sign,f.Side,low?.75f:sideOn*.88f);
                Vector3 shoulder=trunk*(f.Bones[arm].localPosition-new Vector3(0,.835f,.023f));
                float elbowY=low?.079f:.115f+.105f*sideOn;
                float reach=Mathf.Lerp(.54f,.91f,sideOn)*f.Reach;
                Vector3 upper=new Vector3(outward*reach,0,-.84f);
                Vector3 lower=new Vector3(low?f.Side*.91f:outward*.57f,0,low?.32f:-.87f);
                int elbow=arm+1;
                f.Rest[arm]=AimSegment74(trunk,f.Bones[elbow].localPosition,upper,elbowY-(.175f+shoulder.y));
                f.Rest[elbow]=AimSegment74(trunk*f.Rest[arm],f.Hands[s].parent.localPosition,lower,
                    (low?.06f:.105f)-elbowY);

                Vector3 hip=trunk*(f.Bones[leg].localPosition-new Vector3(0,.835f,.023f));
                float kneeY=low?.085f:.115f+.075f*sideOn;
                float flex=Mathf.Lerp(.12f,.58f,sideOn)*(low?1.06f:.57f);
                Vector3 thigh=new Vector3(f.Side*flex+sign*.145f,0,-1f);
                Vector3 shin=new Vector3(-f.Side*flex*.78f+sign*.11f,0,-1f);
                f.Rest[leg]=AimSegment74(trunk,f.Bones[leg+1].localPosition,thigh,kneeY-(.175f+hip.y));
                f.Rest[leg+1]=AimSegment74(trunk*f.Rest[leg],new Vector3(0,-.376f,.003f),shin,
                    (low?.079f:.098f)-kneeY);
            }
        }

        private static Quaternion AimSegment74(Quaternion parent,Vector3 bind,Vector3 planar,float vertical)
        {
            float length=bind.magnitude;
            float y=Mathf.Clamp(vertical,-length*.91f,length*.91f);
            Vector3 end=planar.normalized*Mathf.Sqrt(length*length-y*y)+Vector3.up*y;
            return Quaternion.FromToRotation(bind,Quaternion.Inverse(parent)*end);
        }

        private static void BendJoint74(CustomerFall74 f,int i,Quaternion bend,float response,float release)
        {
            f.Bones[i].localRotation=Quaternion.Slerp(Quaternion.Slerp(f.Initial[i],bend,response),f.Rest[i],release);
        }

        private void PoseCustomerFall74(BodyRecord item,float t)
        {
            CustomerFall74 f=item.Fall;
            Transform pose=item.Pose;
            Transform torso=f.Bones[0];
            float size=pose.localScale.y;
            float give=PourEase(.035f,.38f,t);
            float tip=Mathf.Clamp01((t-.085f)/.65f);
            float impact=PourEase(.708f,.794f,t)*(1f-PourEase(.794f,.96f,t));
            float turn=PourEase(.07f,.73f,t);
            float dip=Mathf.Sin(Mathf.PI*PourEase(0f,.46f,t));
            // An accelerating tip followed by short shoulder recoil and later head settling.
            float tilt=93.5f*tip*tip*(1.55f-.55f*tip)-3.4f*impact;
            torso.localPosition=f.Idle*(1f-give);
            torso.localRotation=Quaternion.Slerp(f.Initial[0],Quaternion.identity,give);
            pose.localRotation=Quaternion.AngleAxis(tilt,Vector3.right)*
                Quaternion.Slerp(f.StartFacing,Quaternion.Euler(0,-f.Roll,0),turn)*
                Quaternion.Euler(-13f*dip,0,-5f*dip*f.Side);
            for(int s=0;s<2;s++)
            {
                float sign=s==0?-1f:1f;
                bool low=sign==f.Side;
                float lag=low?0f:f.Stagger;
                int leg=5+2*s,arm=1+2*s;
                float flex=f.Fold*(low?1f:.79f);
                float bend=PourEase(.025f+lag,.35f+lag,t);
                BendJoint74(f,leg,Quaternion.Euler(flex+10,0,sign*4f),bend,PourEase(.30f+lag,.75f+lag,t));
                BendJoint74(f,leg+1,Quaternion.Euler(-2f*flex,0,0),bend,PourEase(.36f+lag,.78f+lag,t));
                BendJoint74(f,arm,Quaternion.Euler(low?22f:38f,0f,sign*(low?38f:19f)),PourEase(.05f+lag,.37f,t),
                    PourEase(.27f+lag,.72f+lag,t));
                BendJoint74(f,arm+1,Quaternion.Euler(low?18f:51f,0,0),PourEase(.12f+lag,.42f,t),
                    PourEase(.39f+lag,.86f+lag,t));
            }
            float nod=PourEase(.09f,.33f,t)*(1-PourEase(.36f,.68f,t));
            float settle=PourEase(.49f,.95f,t);
            Quaternion headPose=Quaternion.Euler(-17f*nod+5f*impact,-f.Side*settle*16f,
                f.Side*(nod*8f-settle*7f));
            f.Bones[9].localRotation=Quaternion.Slerp(f.Initial[9],headPose,PourEase(0,.32f,t));
            f.Bones[9].localPosition=f.HeadOrigin+Quaternion.Inverse(pose.localRotation)*Vector3.down*(.022f*settle);
            FollowNeck74(f);
            SkinClothes74(f.Skin,f.Bones,f.Cloth,f.Cuff);
            Vector3 pivot=new Vector3(0,.835f,.023f);
            Vector3 hip=Vector3.Lerp(f.StartFacing*pivot,new Vector3(0,.835f,.96f),PourEase(.07f,.75f,t));
            // Preserve the model's floor contact through every pose, including shoes and hands.
            pose.localPosition=(hip-pose.localRotation*pivot)*size;
            Transform model=item.Model.transform;
            Matrix4x4 toModel=model.worldToLocalMatrix;
            Matrix4x4 cloth=toModel*torso.localToWorldMatrix;
            float bottom=float.PositiveInfinity, nearEdge=float.PositiveInfinity;
            Matrix4x4 world=torso.localToWorldMatrix;
            foreach(Vector3 p in f.Skin.DisplayPoints)
            {
                bottom=Mathf.Min(bottom,cloth.m10*p.x+cloth.m11*p.y+cloth.m12*p.z+cloth.m13);
                nearEdge=Mathf.Min(nearEdge,world.m20*p.x+world.m21*p.y+world.m22*p.z+world.m23);
            }
            float support=toModel.MultiplyPoint3x4(f.Bones[9].position).y-size*.105f;
            for(int s=0;s<2;s++)
            {
                Vector3 hand=f.Hands[s].TransformPoint(Vector3.down*.14f);
                support=Mathf.Min(support,toModel.MultiplyPoint3x4(hand).y-.029f);
                nearEdge=Mathf.Min(nearEdge,hand.z-.04f);
            }
            // Let soft layers compress on contact. One long skirt fold must not
            // suspend the entire character above the tiles.
            float planted=Mathf.Min(support,bottom);
            float sink=Mathf.Min(.052f*size,support-planted)*PourEase(.66f,.92f,t);
            float lift=(.006f-planted-sink)*PourEase(0f,.12f,t)+.012f*impact;
            pose.localPosition+=Vector3.up*lift;
            if(nearEdge<.46f && Mathf.Abs(model.position.z-VisitorAtDesk.z)<.32f)
                pose.position+=Vector3.forward*((.46f-nearEdge)*PourEase(0f,.2f,t));
            if(sink>.00001f)
            {
                Vector3 up=cloth.inverse.MultiplyVector(Vector3.up);
                for(int i=0;i<f.Skin.DisplayPoints.Length;i++)
                {
                    Vector3 p=f.Skin.DisplayPoints[i];
                    float y=cloth.m10*p.x+cloth.m11*p.y+cloth.m12*p.z+cloth.m13+lift;
                    if(y<.022f)
                        f.Skin.DisplayPoints[i]=p+up*(.004f+.018f*Mathf.Exp((y-.022f)/.018f)-y);
                }
                f.Cloth.vertices=f.Skin.DisplayPoints;
                f.Cloth.RecalculateBounds();
            }
        }

        private static void FollowNeck74(CustomerFall74 f)
        {
            Transform skull=f.Bones[9];
            Quaternion turn=skull.localRotation*Quaternion.Inverse(f.Initial[9]);
            for(int i=0;i<f.NeckPoints.Length;i++)
            {
                Vector3 p=f.OriginalNeck[i];
                f.NeckPoints[i]=Vector3.Lerp(p,skull.localPosition+turn*(p-f.HeadOrigin),PourEase(1.54f,1.63f,p.y));
            }
            f.Neck.vertices=f.NeckPoints;
            f.Neck.RecalculateNormals();
            f.Neck.RecalculateBounds();
        }

        private static void SettleCustomer74(BodyRecord item)
        {
            // Derive the interaction box from the final asymmetric silhouette.
            Transform root=item.Model.transform;
            CustomerFall74 f=item.Fall;
            Matrix4x4 local=root.worldToLocalMatrix*f.Bones[0].localToWorldMatrix;
            var bounds=new Bounds(root.InverseTransformPoint(f.Bones[9].position),Vector3.one*.23f);
            foreach(Vector3 p in f.Skin.DisplayPoints) bounds.Encapsulate(local.MultiplyPoint3x4(p));
            var area=(BoxCollider)item.Target;
            area.center=bounds.center;
            area.size=bounds.size+new Vector3(.10f,.14f,.10f);
            Vector3 chest=f.Bones[0].TransformPoint(0,1.22f,0);
            chest.y=item.Blood.transform.position.y;
            item.Blood.transform.position=chest;
        }

        private void ReleaseFallPose74(BodyRecord item)
        {
            CustomerFall74 f=item.Fall;
            if(f==null) return;
            f.Bones[0].localPosition=f.Idle;
            f.Bones[9].localPosition=f.HeadOrigin;
            for(int i=0;i<f.Bones.Length;i++) f.Bones[i].localRotation=f.Initial[i];
            SkinClothes74(f.Skin,f.Bones,f.Cloth,f.Cuff);
            FollowNeck74(f);
            item.Fall=null;
        }
    }
}
