using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private struct Pose137
        {
            public Vector3 P;
            public Quaternion Q;
            public Pose137(Vector3 p,Quaternion q) { P=p; Q=q; }
            public static Pose137 Mix(Pose137 a,Pose137 b,float t) =>
                new Pose137(Vector3.Lerp(a.P,b.P,t),Quaternion.Slerp(a.Q,b.Q,t));
        }

        private sealed class Rig137
        {
            public Mesh Mesh;
            public Material Material;
            public float Height,HeadHeight;
            public Pose137[][][] Clips;
            public float[] Durations;
        }

        private sealed class Actor137
        {
            public GameObject Root;
            public Rig137 Asset;
            public Transform[] Joints;
            public SkinnedMeshRenderer Skin;
            public void Speak(float amount)
            {
                if(Skin!=null && Asset.Mesh.blendShapeCount>0)
                    Skin.SetBlendShapeWeight(0,Mathf.Clamp01(amount)*100f);
            }
            public void Pose(float idleTime,float gaitTime,float blend)
            {
                Pose137[][] idle=Asset.Clips[0], gait=Asset.Clips[1];
                float ip=Mathf.Repeat(idleTime/Asset.Durations[0],1f)*idle.Length;
                float gp=Mathf.Repeat(gaitTime/Asset.Durations[1],1f)*gait.Length;
                int a=(int)ip,b=(int)gp;
                for(int j=0;j<Joints.Length;j++)
                {
                    Pose137 u=Pose137.Mix(idle[a][j],idle[(a+1)%idle.Length][j],ip-a);
                    Pose137 v=Pose137.Mix(gait[b][j],gait[(b+1)%gait.Length][j],gp-b);
                    Pose137 p=Pose137.Mix(u,v,blend);
                    Joints[j].SetLocalPositionAndRotation(p.P,p.Q);
                }
            }
        }

        private readonly Dictionary<string,Rig137> rigCache137 = new Dictionary<string,Rig137>();
        private Actor137 specialActor137;
        private float specialGait137;
        private bool ClosingChaseActive137 => closingPhase137 == 1 || closingPhase137 == 2;
        private int closingPhase137;
        private GameObject closingHuman137;
        private Actor137 closingRunner137;
        private Light closingLight137;
        private AudioSource closingVoice137,closingSteps137;
        private float closingTime137, closingGait137, closingBlend137, closingHit137, closingStagger137, closingStep137;
        private Vector3 closingLocation137;
        private bool closingNear138;
        private float closingWarningUntil138, closingAttackAt138, closingRecoveryUntil138, closingSpeed138;
        private Vector3 closingStrikeGoal138,closingStrikeDirection139,closingDetourDirection139;
        private float closingDetourUntil139;
        private int closingCircle139=1;
        private bool closingWasInside139;
        private const float ClosingWarningRange138=4.5f;
        private const float ClosingWindup138=.38f;
        private const float ClosingStrikeReach138=1.10f;
        private readonly List<UnityEngine.Object> closingAppearance137 = new List<UnityEngine.Object>();
        private readonly RaycastHit[] closingHits137 = new RaycastHit[40];
        private static readonly Vector3 ClosingStreetSpawn137 = new Vector3(-13.35f,.015f,8.90f);
        private const int ClosingDamage137=40;
        private static readonly float[] ClosingSteer137={0f,30f,-30f,65f,-65f,95f,-95f,140f,-140f};
        private static Vector3 Read137(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());

        private Rig137 Load137(string key)
        {
            if(rigCache137.TryGetValue(key,out Rig137 cached)) return cached;
            TextAsset data=Resources.Load<TextAsset>("Special137/"+key);
            Texture2D texture=Resources.Load<Texture2D>("Special137/"+key+"Color");
            if(data==null || texture==null) { Debug.LogWarning("Missing customer rig "+key); return null; }
            try
            {
                using(var stream=new MemoryStream(data.bytes,false))
                using(var r=new BinaryReader(stream))
                {
                    if(r.ReadInt32()!=137042) throw new InvalidDataException("Customer rig header");
                    int nv=r.ReadInt32(), ni=r.ReadInt32(), nb=r.ReadInt32(), nc=r.ReadInt32();
                    if(nv<3 || nv>200000 || ni<3 || ni%3!=0 || ni>1000000 || nb<1 || nb>128 || (nc!=2 && nc!=3))
                        throw new InvalidDataException("Customer rig counts");
                    var asset=new Rig137 { Height=r.ReadSingle(),HeadHeight=r.ReadSingle() };
                    var pos=new Vector3[nv];var norm=new Vector3[nv];var uv=new Vector2[nv];
                    var tri=new int[ni];var bw=new BoneWeight[nv];var bind=new Matrix4x4[nb];
                    for(int i=0;i<nv;i++)pos[i]=Read137(r);
                    for(int i=0;i<nv;i++)norm[i]=Read137(r);
                    for(int i=0;i<nv;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<ni;i++)
                    {
                        tri[i]=r.ReadInt32();if(tri[i]<0||tri[i]>=nv)throw new InvalidDataException("Customer triangle index");
                    }
                    for(int i=0;i<nv;i++)
                    {
                        bw[i].boneIndex0=r.ReadInt32();bw[i].boneIndex1=r.ReadInt32();
                        bw[i].boneIndex2=r.ReadInt32();bw[i].boneIndex3=r.ReadInt32();
                        if(bw[i].boneIndex0<0||bw[i].boneIndex1<0||bw[i].boneIndex2<0||bw[i].boneIndex3<0||
                            bw[i].boneIndex0>=nb||bw[i].boneIndex1>=nb||bw[i].boneIndex2>=nb||bw[i].boneIndex3>=nb)
                            throw new InvalidDataException("Customer bone index");
                    }
                    for(int i=0;i<nv;i++)
                    {
                        bw[i].weight0=r.ReadSingle();bw[i].weight1=r.ReadSingle();
                        bw[i].weight2=r.ReadSingle();bw[i].weight3=r.ReadSingle();
                    }
                    for(int i=0;i<nb;i++)
                    {
                        var matrix=new Matrix4x4();
                        // The source exporter stores matrices column-major.
                        for(int col=0;col<4;col++)for(int row=0;row<4;row++)matrix[row,col]=r.ReadSingle();
                        bind[i]=matrix;
                    }
                    asset.Clips=new Pose137[nc][][];
                    asset.Durations=new float[nc];
                    for(int c=0;c<nc;c++)
                    {
                        int frames=r.ReadInt32();asset.Durations[c]=r.ReadSingle();
                        if(frames<2||frames>120||asset.Durations[c]<=0)throw new InvalidDataException("Customer animation");
                        asset.Clips[c]=new Pose137[frames][];
                        for(int f=0;f<frames;f++)
                        {
                            asset.Clips[c][f]=new Pose137[nb];
                            for(int k=0;k<nb;k++)
                            {
                                Vector3 p=Read137(r);
                                Quaternion q=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                                asset.Clips[c][f][k]=new Pose137(p,q);
                            }
                        }
                    }
                    if(stream.Position!=stream.Length)throw new InvalidDataException("Customer rig trailing data");
                    // IndexFormat must be established before assigning triangles.
                    asset.Mesh=new Mesh{name=key+" / 137 rig",indexFormat=IndexFormat.UInt32};
                    asset.Mesh.vertices=pos;asset.Mesh.normals=norm;asset.Mesh.uv=uv;
                    asset.Mesh.subMeshCount=1;asset.Mesh.SetTriangles(tri,0);
                    asset.Mesh.boneWeights=bw;asset.Mesh.bindposes=bind;
                    if(key=="Passenger")
                    {
                        // The imported rig has eye and head joints, but no jaw or lip bones.
                        // A localized morph follows the existing speech envelope. Its support
                        // is limited to the lower face, measured on the original mesh.
                        var delta=new Vector3[nv];
                        for(int v=0;v<nv;v++)
                        {
                            Vector3 point=pos[v];
                            float center=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.024f,.052f,Mathf.Abs(point.x)));
                            float front=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-.065f,-.104f,point.z));
                            float lower=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.954f,1.991f,point.y)) *
                                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.003f,2.012f,point.y)));
                            float upper=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.005f,2.013f,point.y)) *
                                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.014f,2.031f,point.y)));
                            delta[v]=new Vector3(0f,(-.019f*lower+.0038f*upper)*center*front,
                                -.003f*lower*center*front);
                        }
                        asset.Mesh.AddBlendShapeFrame("Passenger speech 143",100f,delta,null,null);
                    }
                    asset.Mesh.RecalculateTangents();asset.Mesh.RecalculateBounds();
                    runtimeAssets.Add(asset.Mesh);
                    asset.Material=MakeMaterial(key=="Runner"?new Color(.72f,.70f,.68f):Color.white,.19f,texture);
                    Texture2D normal=Resources.Load<Texture2D>("Special137/"+key+"Normal");
                    if(normal!=null)
                    {
                        asset.Material.SetTexture("_BumpMap",normal);asset.Material.SetFloat("_BumpScale",.8f);
                        asset.Material.EnableKeyword("_NORMALMAP");
                    }
                    rigCache137.Add(key,asset);
                    return asset;
                }
            }
            catch(Exception e) { Debug.LogWarning("HF137 rig "+key+": "+e.Message); return null; }
            finally { Resources.UnloadAsset(data); }
        }

        private Actor137 CreateActor137(string key,Transform parent,Vector3 position)
        {
            Rig137 asset=Load137(key);
            if(asset==null) return null;
            var actor=new Actor137 { Root=Node(key+" animated rig 137",parent,position),Asset=asset,
                Joints=new Transform[asset.Mesh.bindposes.Length] };
            for(int j=0;j<actor.Joints.Length;j++)
                actor.Joints[j]=Node("Joint "+j,actor.Root.transform,Vector3.zero).transform;
            var skin137=actor.Root.AddComponent<SkinnedMeshRenderer>();
            skin137.sharedMesh=asset.Mesh;skin137.sharedMaterial=asset.Material;actor.Skin=skin137;
            skin137.rootBone=actor.Root.transform;skin137.bones=actor.Joints;
            skin137.quality=SkinQuality.Bone4;skin137.updateWhenOffscreen=true;
            skin137.localBounds=asset.Clips.Length>2 ? new Bounds(new Vector3(.75f,asset.Height*.5f,0f),new Vector3(4.4f,asset.Height+1.4f,3f)) : new Bounds(Vector3.up*(asset.Height*.5f),new Vector3(3f,asset.Height+1.4f,3f));
            actor.Pose(0,0,0);
            return actor;
        }

        private void RestoreSpecial137()
        {
            if(specialActor137==null)return;
            specialActor137.Root.SetActive(false);
            Destroy(specialActor137.Root);specialActor137=null;
            body.gameObject.SetActive(true);
            examinationTarget.transform.localPosition=new Vector3(0,1.57f,-.10f);
            examinationTarget.size=new Vector3(.52f,.53f,.27f);
        }
        private void PresentSpecial137(Visit visit)
        {
            if(visit.Special137==0)return;
            specialActor137=CreateActor137(visit.Special137==1?"Passenger":"Smiler",visitor.transform,Vector3.zero);
            if(specialActor137==null)return;
            specialGait137=0f;
            visitor.transform.localScale=Vector3.one;
            body.gameObject.SetActive(false);
            float top=specialActor137.Asset.Height;
            examinationTarget.transform.localPosition=new Vector3(0,(top+1.12f)*.5f,-.10f);
            examinationTarget.size=new Vector3(.60f,top-1.0f,.46f);
        }
        private bool SuspendSpecial137()
        {
            if(specialActor137==null)return false;
            specialActor137.Root.SetActive(false);body.gameObject.SetActive(true);return true;
        }
        private void ResumeSpecial137()
        {
            if(specialActor137==null)return;
            body.gameObject.SetActive(false);specialActor137.Root.SetActive(true);
        }
        private void AnimateSpecial137()
        {
            if(specialActor137==null)return;
            specialGait137+=Time.deltaTime*Mathf.Lerp(.30f,1.05f,walkWeight);
            // The skeleton is separate from the procedural customer's head/arms.
            specialActor137.Pose(Time.time,specialGait137,walkWeight);
            specialActor137.Speak(opening);
            if(body.gameObject.activeSelf)body.gameObject.SetActive(false);
        }
        private bool SpecialHit137(float reach)
        {
            if(specialActor137==null||!specialActor137.Root.activeInHierarchy)return false;
            Transform target=specialActor137.Root.transform;
            return InShot(target.position+Vector3.up*Mathf.Min(specialActor137.Asset.Height-.10f,specialActor137.Asset.HeadHeight+.13f),.30f,reach)
                ||InShot(target.position+Vector3.up*(specialActor137.Asset.Height*.59f),.44f,reach);
        }

        private void ReleaseClosingHuman137()
        {
            if(closingHuman137!=null){closingHuman137.SetActive(false);Destroy(closingHuman137);}
            closingHuman137=null;
            foreach(var asset in closingAppearance137)if(asset!=null)Destroy(asset);
            closingAppearance137.Clear();
        }
        private void ResetClosingChase137()
        {
            closingPhase137=0;
            closingNear138=false;closingWarningUntil138=closingAttackAt138=closingRecoveryUntil138=closingSpeed138=0f;
            closingDetourUntil139=0f;closingDetourDirection139=Vector3.zero;closingCircle139=1;
            closingWasInside139=false;
            ReleaseClosingHuman137();
            if(closingRunner137!=null)
            {closingRunner137.Root.SetActive(false);Destroy(closingRunner137.Root);closingRunner137=null;}
            if(closingLight137!=null){closingLight137.enabled=false;Destroy(closingLight137.gameObject);closingLight137=null;}
            if(closingVoice137!=null)closingVoice137.Stop();
            if(closingSteps137!=null)closingSteps137.Stop();
        }

        private bool TryBeginClosingChase137()
        {
            if(shift.ClosingChaseCleared137 || shift.ClosingImitator137==null)return false;
            if(ClosingChaseActive137)return true;
            // Allocate everything before locking the car; a missing resource must never trap the player.
            closingRunner137=CreateActor137("Runner",room.transform,ClosingStreetSpawn137);
            if(closingRunner137==null)return false;
            closingRunner137.Root.SetActive(false);
            StopBlackShape();ResetNightHorror();ResetScareDirector();ResetThreatAudio91();
            ResetConversationScare();ResetHatchDisturbance();EndBloodWall();
            StopCustomerSpeech();
            // The returning customer uses the actual identity that received medicine, not a random innocent visitor.
            Visit returning=shift.ClosingImitator137;
            PresentVisitor(returning);
            visitor.transform.SetPositionAndRotation(ClosingStreetSpawn137,
                ClosingFacing137(ClosingStreetSpawn137,controller.transform.position));
            body.localPosition=Vector3.zero;body.localRotation=Quaternion.identity;
            if(specialActor137==null)
            {
                head.localRotation=Quaternion.identity;leftFoot.localRotation=rightFoot.localRotation=Quaternion.identity;
                knees[0].localRotation=knees[1].localRotation=Quaternion.identity;
                leftArm.localRotation=Quaternion.Euler(0,0,-6f);rightArm.localRotation=Quaternion.Euler(0,0,6f);
                leftForearm.localRotation=forearm.localRotation=Quaternion.Euler(7f,0,0);
                PoseCustomerWardrobe();Sync96(false);
            }
            closingHuman137=Instantiate(visitor,room.transform);
            closingHuman137.name="Returned imitator on the street";
            closingHuman137.transform.SetPositionAndRotation(ClosingStreetSpawn137,visitor.transform.rotation);
            foreach(Collider col in closingHuman137.GetComponentsInChildren<Collider>(true))col.enabled=false;
            FreezeCustomerAppearance(closingHuman137,closingAppearance137);
            MoveVisitorOut();visitor.SetActive(false);
            RestoreSpecial137();

            // Lockout must stay solvable even if the player finished an already-empty generator.
            // Five percent is only an emergency reserve, never a full free refill.
            if(MainsOff)shift.Supply.Restore(5d,shift.Supply.ReserveCans,shift.Supply.Leaking);
            shopSwitch=false;wallRocker.localRotation=Quaternion.Euler(-13f,0,0);
            SetMains(false);RefreshGeneratorGauge();
            if(closingVoice137==null)
            {
                closingVoice137=AudioAt(room.transform,"Closing imitator scream",ClosingStreetSpawn137+Vector3.up*1.6f,true);
                closingVoice137.spatialBlend=1f;closingVoice137.minDistance=5.5f;closingVoice137.maxDistance=42f;
                closingVoice137.rolloffMode=AudioRolloffMode.Linear;
            }
            if(closingSteps137==null)
            {
                closingSteps137=AudioAt(room.transform,"Closing imitator running steps",ClosingStreetSpawn137,true);
                closingSteps137.minDistance=2.4f;closingSteps137.maxDistance=24f;
            }
            closingLocation137=ClosingStreetSpawn137;
            closingLight137=Node("Faint moonlight on the returned customer",room.transform,closingLocation137+Vector3.up*2.7f).AddComponent<Light>();
            closingLight137.type=LightType.Point;closingLight137.color=new Color(.64f,.71f,.82f);
            closingLight137.range=4.2f;closingLight137.intensity=.7f;closingLight137.shadows=LightShadows.None;
            closingTime137=Time.time;closingPhase137=1;closingGait137=0;closingBlend137=0;
            closingHit137=closingStagger137=closingStep137=0f;
            closingNear138=false;closingWarningUntil138=closingAttackAt138=closingRecoveryUntil138=closingSpeed138=0f;
            closingDetourUntil139=0f;closingDetourDirection139=Vector3.zero;closingCircle139=1;
            closingWasInside139=false;
            PlayClosingScream138("Far");
            Say("Car is locked.",1.8f);
            return true;
        }
        private static Quaternion ClosingFacing137(Vector3 at,Vector3 to)
        {
            Vector3 direction=at-to;direction.y=0f;
            return direction.sqrMagnitude>.0001f?Quaternion.LookRotation(direction):Quaternion.identity;
        }
        private void PlayClosingScream138(string cue)
        {
            if(!sound || closingVoice137==null)return;
            AudioClip scream=Resources.Load<AudioClip>("Story138/Closing"+cue);
            if(scream==null)return;
            closingVoice137.Stop();
            closingVoice137.transform.position=closingLocation137+Vector3.up*1.72f;
            closingVoice137.pitch=1f;
            closingVoice137.PlayOneShot(scream,cue=="Near"?1f:.94f);
        }
        private bool ClosingPathClear137(Vector3 position,Vector3 direction,float distance)
        {
            int count=Physics.SphereCastNonAlloc(position+Vector3.up*.65f,.29f,direction,closingHits137,
                distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                Collider c=closingHits137[i].collider;
                if(c==null || c.transform.IsChildOf(controller.transform))continue;
                if(c.GetComponent<Renderer>()==null && targets.ContainsKey(c) && !c.transform.IsChildOf(parkedCar))continue;
                if(closingHits137[i].distance<distance)return false;
            }
            return true;
        }
        private bool TryClosingDirection139(Vector3 at,Vector3 direction,float travel,float probe,out Vector3 next)
        {
            next=at;
            if(direction.sqrMagnitude<.01f || !ClosingPathClear137(at,direction,probe))return false;
            Vector3 candidate=at+direction*travel;
            if(InsidePharmacyCombat120(candidate))return false;
            next=candidate;return true;
        }

        private Vector3 ClosingMove137(Vector3 at,Vector3 goal,float speed)
        {
            Vector3 d=goal-at;d.y=0f;
            if(d.sqrMagnitude<.0025f || speed<=.01f)return at;
            Vector3 direct=d.normalized;float travel=Mathf.Min(d.magnitude,speed*Time.deltaTime);
            // Do not get stuck alternating left and right at a post, car or wall.
            // A short committed tangent carries the runner around the obstacle.
            Vector3 next;
            if(Time.time<closingDetourUntil139 &&
                Vector3.Dot(direct,closingDetourDirection139)>-.65f &&
                TryClosingDirection139(at,closingDetourDirection139,travel,Mathf.Max(travel,.38f),out next))
                return next;
            if(TryClosingDirection139(at,direct,travel,Mathf.Max(travel,.48f),out next))
            {
                closingDetourUntil139=0f;return next;
            }
            // Fall back to the actual next step if every long lookahead is blocked.
            for(int pass=0;pass<2;pass++)
            {
                float probe=Mathf.Max(travel,pass==0?.48f:.11f);
                foreach(float offset in ClosingSteer137)
                {
                    Vector3 steer=Quaternion.Euler(0,offset,0)*direct;
                    if(!TryClosingDirection139(at,steer,travel,probe,out next))continue;
                    closingDetourDirection139=steer;closingDetourUntil139=Time.time+.34f;
                    return next;
                }
            }
            closingDetourUntil139=0f;
            return at;
        }
        private void TickClosingChase137()
        {
            if(closingRunner137==null){ResetClosingChase137();return;}
            Vector3 player=controller.transform.position;
            bool inside=InsidePharmacyCombat120(player);
            float now=Time.time, age=now-closingTime137;
            if(closingPhase137==3)
            {
                if(age>3.1f || Vector3.Distance(closingLocation137,ClosingStreetSpawn137)<.8f)
                {ResetClosingChase137();return;}
                Vector3 old=closingLocation137;
                closingLocation137=ClosingMove137(old,ClosingStreetSpawn137,6.8f);
                float retreatTravel137=Vector3.Distance(old,closingLocation137);
                Transform retreat=closingRunner137.Root.transform;
                if(retreatTravel137>.0005f)retreat.rotation=Quaternion.Slerp(retreat.rotation,ClosingFacing137(old,closingLocation137),Time.deltaTime*14f);
                retreat.position=closingLocation137;closingGait137+=retreatTravel137/4.2f;
                closingRunner137.Pose(now,closingGait137,retreatTravel137>.0005f?1f:0f);
                if(closingLight137!=null){closingLight137.transform.position=closingLocation137+Vector3.up*2.7f;closingLight137.intensity=Mathf.Lerp(.7f,0f,age/3.1f);}
                return;
            }
            if(inside && shopSwitch && mainsOn)
            {
                shift.CompleteClosingChase137();
                // If the player has already reached the switch, the threat bolts into the dark.
                ReleaseClosingHuman137();
                closingRunner137.Root.SetActive(true);
                closingRunner137.Root.transform.position=closingLocation137;
                closingPhase137=3;closingTime137=now;closingDetourUntil139=0f;
                closingVoice137.Stop();closingSteps137.Stop();
                shadowAppearsAt=Time.time+22f;
                Say("You're safe.",4.2f);
                return;
            }
            if(closingPhase137==1)
            {
                if(age>=1.5f && age-Time.deltaTime<1.5f) Say("GET BACK INSIDE.",5f);
                if(closingHuman137!=null)
                {
                    closingHuman137.transform.rotation=Quaternion.Slerp(closingHuman137.transform.rotation,ClosingFacing137(closingLocation137,player),Time.deltaTime*6f);
                    if(age>.85f)
                    {
                        float change=Mathf.SmoothStep(0f,1f,(age-.85f)/1.1f);
                        closingHuman137.transform.rotation=ClosingFacing137(closingLocation137,player)*
                            Quaternion.Euler(8f*change,0,Mathf.Sin(age*43f)*4f*change);
                        if(closingLight137!=null) closingLight137.intensity=age>1.72f?.10f:.70f+.18f*Mathf.Sin(age*31f);
                    }
                }
                if(age<1.95f)return;
                Quaternion facing=closingHuman137!=null?closingHuman137.transform.rotation:ClosingFacing137(closingLocation137,player);
                ReleaseClosingHuman137();
                closingRunner137.Root.transform.SetPositionAndRotation(closingLocation137,facing);
                closingRunner137.Root.SetActive(true);
                closingPhase137=2;
                if(closingLight137!=null)closingLight137.intensity=.7f;
                PlayClosingScream138("Change");
                Say("GET BACK INSIDE.",4.5f);
            }
            // The threshold is shelter: stop at the current outdoor point
            // the instant the player is inside. No pacing, circling, attack,
            // or running footsteps until the player steps outside again.
            if(inside)
            {
                closingWasInside139=true;closingAttackAt138=0f;
                closingDetourUntil139=0f;closingSpeed138=0f;
                if(closingSteps137!=null && closingSteps137.isPlaying)closingSteps137.Stop();
                Transform waiting=closingRunner137.Root.transform;
                Quaternion face=ClosingFacing137(closingLocation137,Entrance);
                waiting.rotation=Quaternion.Slerp(waiting.rotation,face,1f-Mathf.Exp(-6f*Time.deltaTime));
                closingBlend137=Mathf.MoveTowards(closingBlend137,0f,Time.deltaTime*12f);
                closingRunner137.Pose(now,closingGait137,closingBlend137);
                return;
            }
            if(closingWasInside139){closingWasInside139=false;closingDetourUntil139=0f;}
            Vector3 goal=player;
            goal.y=closingLocation137.y;
            // Follow the street around the facade instead of aiming through the walls.
            if(goal.z<5.25f && goal.x>4.95f && closingLocation137.x<5.4f)
                goal=new Vector3(5.85f,goal.y,5.75f);
            else if(goal.z<5.25f && goal.x< -4.95f && closingLocation137.x> -5.4f)
                goal=new Vector3(-6.3f,goal.y,5.75f);
            Vector3 toPlayer=Vector3.ProjectOnPlane(player-closingLocation137,Vector3.up);
            float playerRange=toPlayer.magnitude;
            bool lineClear=playerRange<.08f || ClosingPathClear137(closingLocation137,
                toPlayer.normalized,Mathf.Max(.08f,playerRange-.33f));
            if(!inside && !closingNear138 && playerRange<=ClosingWarningRange138 && lineClear)
            {
                closingNear138=true;
                closingWarningUntil138=now+.70f;
                PlayClosingScream138("Near");
            }
            // The one near scream is the only scripted stop. Attack windup
            // and recovery no longer disable locomotion or reduce pursuit
            // speed below the player's sprint speed.
            if(now<closingStagger137)closingAttackAt138=0f;
            bool warning=now<closingWarningUntil138;
            if(!inside && closingNear138 && !warning &&
                now>=closingHit137 && now>=closingRecoveryUntil138 && now>=closingStagger137 &&
                closingAttackAt138<=0f && playerRange<=1.95f && playerRange>.08f && lineClear)
            {
                closingAttackAt138=now+ClosingWindup138;
                closingStrikeDirection139=toPlayer.normalized;
                // Aim at where the player is now, not a homing strike. A
                // sprint or sideways dodge can leave the committed attack.
                closingStrikeGoal138=player-closingStrikeDirection139*.65f;
                closingStrikeGoal138.y=closingLocation137.y;
                closingDetourUntil139=0f;
            }
            bool winding=closingAttackAt138>0f;
            bool striking=winding && now>=closingAttackAt138-.16f;
            float targetSpeed=4.25f;
            if(!inside && playerRange<1.10f)targetSpeed=2.85f;
            if(winding)targetSpeed=3.65f;
            if(warning || now<closingStagger137)targetSpeed=0f;
            closingSpeed138=Mathf.MoveTowards(closingSpeed138,targetSpeed,
                Time.deltaTime*(targetSpeed>closingSpeed138?14f:25f));
            Vector3 previous=closingLocation137;
            if(!warning && now>=closingStagger137)
            {
                Vector3 runGoal=winding?closingStrikeGoal138:goal;
                float stopRange=playerRange;
                if(winding && Vector3.Dot(runGoal-closingLocation137,closingStrikeDirection139)<.10f)
                {
                    // Do not run through the player, or idle when the
                    // locked point is reached before the strike lands.
                    Vector3 tangent=Vector3.Cross(Vector3.up,closingStrikeDirection139)*closingCircle139;
                    runGoal=closingLocation137+tangent*.55f;
                }
                else if(stopRange<.92f)
                {
                    // Keep circling a stationary player during cooldown.
                    Vector3 radial=stopRange>.025f?toPlayer.normalized:closingStrikeDirection139;
                    if(radial.sqrMagnitude<.01f)radial=Vector3.forward;
                    Vector3 tangent=Vector3.Cross(Vector3.up,radial)*closingCircle139;
                    runGoal=closingLocation137+(tangent-radial*.24f)*.65f;
                }
                closingLocation137=ClosingMove137(closingLocation137,runGoal,closingSpeed138);
            }
            float travelled=Vector3.Distance(previous,closingLocation137);
            bool moving=travelled>.0005f;
            Transform runner=closingRunner137.Root.transform;
            if(moving)
            {
                runner.rotation=Quaternion.Slerp(runner.rotation,ClosingFacing137(previous,closingLocation137),Time.deltaTime*13f);
                closingGait137+=travelled/3.15f;
            }
            else
            {
                Quaternion facing=ClosingFacing137(closingLocation137,winding?closingStrikeGoal138:player);
                runner.rotation=Quaternion.Slerp(runner.rotation,facing,1f-Mathf.Exp(-9f*Time.deltaTime));
            }
            runner.position=closingLocation137;
            closingBlend137=Mathf.MoveTowards(closingBlend137,moving?Mathf.Clamp01(closingSpeed138/3.2f):0f,Time.deltaTime*4.8f);
            closingRunner137.Pose(now,closingGait137,closingBlend137);
            // Lean the actual rig into the committed strike, without changing its proportions.
            if(winding)
            {
                float anticipation=1f-Mathf.Clamp01((closingAttackAt138-now)/ClosingWindup138);
                Quaternion attackRotation=ClosingFacing137(Vector3.zero,closingStrikeDirection139);
                runner.rotation=Quaternion.Slerp(runner.rotation,attackRotation,1f-Mathf.Exp(-16f*Time.deltaTime))*
                    Quaternion.Euler(striking?-10f:4f*Mathf.Sin(anticipation*Mathf.PI),0,0);
            }
            if(closingLight137!=null)closingLight137.transform.position=closingLocation137+Vector3.up*2.7f;
            closingVoice137.transform.position=closingLocation137+Vector3.up*1.72f;
            if(moving && now>=closingStep137 && recordedSteps.Length>0)
            {
                closingSteps137.transform.position=closingLocation137;
                AudioClip step=recordedSteps[UnityEngine.Random.Range(0,recordedSteps.Length)];
                if(step!=null){closingSteps137.pitch=.83f;closingSteps137.PlayOneShot(step,.75f);}
                closingStep137=now+.26f;
            }
            if(winding && now>=closingAttackAt138)
            {
                closingAttackAt138=0f;
                closingHit137=now+1.35f;closingRecoveryUntil138=now+1.10f;
                closingCircle139=-closingCircle139;
                Vector3 hitDelta=Vector3.ProjectOnPlane(player-closingLocation137,Vector3.up);
                float strikeRange=hitDelta.magnitude;
                bool onAim=strikeRange<.12f ||
                    Vector3.Dot(hitDelta.normalized,closingStrikeDirection139)>.52f;
                if(!inside && strikeRange<=ClosingStrikeReach138 && onAim &&
                    (strikeRange<.08f || ClosingPathClear137(closingLocation137,hitDelta.normalized,Mathf.Max(.08f,strikeRange-.32f))))
                {
                    ApplyClerkDamage(ClosingDamage137,"The returning imitator","The imitator caught you before you reached the pharmacy.");
                    if(sound)effects.PlayOneShot(hit,.95f);
                }
            }
        }

        private bool HitClosingRunner137(float reach)
        {
            if(closingPhase137!=2 || closingRunner137==null || InsidePharmacyCombat120(controller.transform.position))return false;
            if(!InShot(closingLocation137+Vector3.up*1.45f,.48f,reach) &&
                !InShot(closingLocation137+Vector3.up*2.15f,.35f,reach))return false;
            closingStagger137=Mathf.Max(closingStagger137,Time.time+.72f);
            closingAttackAt138=0f;closingRecoveryUntil138=Mathf.Max(closingRecoveryUntil138,Time.time+.72f);
            effects.PlayOneShot(hit,.76f);
            return true;
        }

        private void TestClosingChase137()
        {
            TestCustomer(shift.Total);
            ResetClosures();
            shift.ArmTestClosingChase137();
            LookFromTestSpot(ArrivalFeet,parkedCar.position+Vector3.up*.75f);
            // Arrive beside the parked car with the front door closed; use the same E interaction as campaign.
            Say("Press [E] at the car to test the closing chase.",4f);
        }
    }
}
