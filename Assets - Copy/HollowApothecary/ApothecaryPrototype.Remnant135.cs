using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private struct RemnantJoint135
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public RemnantJoint135(Vector3 p, Quaternion q) { Position = p; Rotation = q; }
            public static RemnantJoint135 Mix(RemnantJoint135 a, RemnantJoint135 b, float t)
            {
                return new RemnantJoint135(Vector3.Lerp(a.Position,b.Position,t),Quaternion.Slerp(a.Rotation,b.Rotation,t));
            }
        }
        private RemnantJoint135[][][] remnantClips135;
        private Transform[] remnantBones135;
        private Matrix4x4[] remnantBind135;
        private Renderer remnantRenderer135;
        private float remnantGait135, remnantIdle135;

        private bool LoadRemnant135()
        {
            TextAsset data=Resources.Load<TextAsset>("Remnant135/Rig");
            Texture2D skin=Resources.Load<Texture2D>("Remnant135/Skin");
            Texture2D normal=Resources.Load<Texture2D>("Remnant135/Normal");
            if(data==null || skin==null || normal==null) return false;
            try
            {
                using(var stream=new MemoryStream(data.bytes,false))
                using(var r=new BinaryReader(stream))
                {
                    if(r.ReadUInt32()!=0x35314d52u) throw new InvalidDataException("Remnant135 header");
                    int nv=r.ReadInt32(), ni=r.ReadInt32(), nb=r.ReadInt32(), nc=r.ReadInt32();
                    if(nv<3 || nv>150000 || ni<3 || ni>600000 || ni%3!=0 || nb<6 || nb>128 || nc!=7)
                        throw new InvalidDataException("Remnant135 counts");
                    var pos=new Vector3[nv];var norm=new Vector3[nv];var uv=new Vector2[nv];
                    var tri=new int[ni];var bw=new BoneWeight[nv];
                    for(int i=0;i<nv;i++)pos[i]=BlubVector(r);
                    for(int i=0;i<nv;i++)norm[i]=BlubVector(r);
                    for(int i=0;i<nv;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<ni;i++){tri[i]=r.ReadInt32();if(tri[i]<0||tri[i]>=nv)throw new InvalidDataException("Remnant135 index");}
                    for(int i=0;i<nv;i++)
                    {
                        bw[i].boneIndex0=r.ReadInt32();bw[i].boneIndex1=r.ReadInt32();bw[i].boneIndex2=r.ReadInt32();bw[i].boneIndex3=r.ReadInt32();
                        if(bw[i].boneIndex0>=nb||bw[i].boneIndex1>=nb||bw[i].boneIndex2>=nb||bw[i].boneIndex3>=nb)throw new InvalidDataException("Remnant135 joint");
                    }
                    for(int i=0;i<nv;i++)
                    {
                        bw[i].weight0=r.ReadSingle();bw[i].weight1=r.ReadSingle();bw[i].weight2=r.ReadSingle();bw[i].weight3=r.ReadSingle();
                    }
                    remnantBind135=new Matrix4x4[nb];
                    for(int i=0;i<nb;i++)
                    {
                        var m=new Matrix4x4();
                        for(int row=0;row<4;row++)for(int col=0;col<4;col++)m[row,col]=r.ReadSingle();
                        remnantBind135[i]=m;
                    }
                    remnantClips135=new RemnantJoint135[nc][][];
                    for(int c=0;c<nc;c++)
                    {
                        int frames=r.ReadInt32();
                        if(frames<1||frames>120)throw new InvalidDataException("Remnant135 frame count");
                        remnantClips135[c]=new RemnantJoint135[frames][];
                        for(int f=0;f<frames;f++)
                        {
                            remnantClips135[c][f]=new RemnantJoint135[nb];
                            for(int j=0;j<nb;j++)
                            {
                                Vector3 p=BlubVector(r);
                                Quaternion q=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                                remnantClips135[c][f][j]=new RemnantJoint135(p,q);
                            }
                        }
                    }
                    if(stream.Position!=stream.Length)throw new InvalidDataException("Remnant135 trailing bytes");
                    blubMesh=new Mesh{name="Remnant 135 / original six-legged sculpt",indexFormat=IndexFormat.UInt32};
                    blubMesh.vertices=pos;blubMesh.normals=norm;blubMesh.uv=uv;blubMesh.triangles=tri;
                    blubMesh.boneWeights=bw;blubMesh.bindposes=remnantBind135;
                    blubMesh.RecalculateTangents();blubMesh.RecalculateBounds();
                    runtimeAssets.Add(blubMesh);
                    remnantSkin=MakeMaterial(new Color(.86f,.79f,.76f),.31f,skin);
                    remnantSkin.SetTexture("_BumpMap",normal);remnantSkin.SetFloat("_BumpScale",.8f);remnantSkin.EnableKeyword("_NORMALMAP");
                    Texture2D pbr=Resources.Load<Texture2D>("Remnant135/MetallicSmoothness");
                    if(pbr!=null)
                    {
                        remnantSkin.SetTexture("_MetallicGlossMap",pbr);
                        remnantSkin.SetFloat("_GlossMapScale",.72f);
                        remnantSkin.EnableKeyword("_METALLICGLOSSMAP");
                    }
                    remnantSkin.EnableKeyword("_EMISSION");
                }
                return true;
            }
            catch(Exception e)
            {
                remnantClips135=null;remnantBind135=null;
                Debug.LogWarning("Remnant135: using original compatible model: "+e.Message);
                return false;
            }
            finally{Resources.UnloadAsset(data);}
        }
        private void AttachRemnant135()
        {
            remnantBones135=new Transform[remnantBind135.Length];
            for(int j=0;j<remnantBones135.Length;j++)
            {
                var joint=Node("Remnant joint "+j,remnant.transform,Vector3.zero).transform;
                Matrix4x4 m=remnantBind135[j].inverse;
                joint.localPosition=m.GetColumn(3);
                joint.localRotation=m.rotation;
                remnantBones135[j]=joint;
            }
            var renderer=remnant.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=blubMesh;renderer.sharedMaterial=remnantSkin;
            renderer.bones=remnantBones135;renderer.rootBone=remnant.transform;
            renderer.quality=SkinQuality.Bone4;
            renderer.localBounds=new Bounds(Vector3.up*.45f,new Vector3(3.2f,2.4f,3.2f));
            renderer.updateWhenOffscreen=true;
            remnantRenderer135=renderer;
        }
        private RemnantJoint135 SampleRemnant135(int clip,float phase,int j)
        {
            var frames=remnantClips135[clip];
            float frame=Mathf.Repeat(phase,1f)*frames.Length;
            int a=Mathf.Min(frames.Length-1,Mathf.FloorToInt(frame)), b=(a+1)%frames.Length;
            return RemnantJoint135.Mix(frames[a][j],frames[b][j],frame-a);
        }
        private bool PoseRemnant135(float stride,float wind,float blow,float height)
        {
            if(remnantBones135==null)return false;
            float dt=Time.deltaTime;
            remnantIdle135+=dt*.32f;
            // The six legs alternate two staggered tripods. Match the cycle
            // to actual locomotion speed (the existing blubBeat is distance paced).
            remnantGait135=blubBeat*1.52f;
            for(int j=0;j<remnantBones135.Length;j++)
            {
                var pose=RemnantJoint135.Mix(SampleRemnant135(0,remnantIdle135,j),SampleRemnant135(1,remnantGait135,j),Mathf.Clamp01(stride));
                if(remnantMotion==RemnantMotion.Telegraph || remnantMotion==RemnantMotion.Strike || consumption==Consumption.Roar)
                {
                    pose=RemnantJoint135.Mix(pose,SampleRemnant135(2,0,j),wind);
                    pose=RemnantJoint135.Mix(pose,SampleRemnant135(3,0,j),blow);
                }
                else if(remnantMotion==RemnantMotion.Slam)
                {
                    pose=RemnantJoint135.Mix(pose,SampleRemnant135(4,0,j),wind);
                    pose=RemnantJoint135.Mix(pose,SampleRemnant135(5,0,j),blow);
                }
                else if(remnantMotion==RemnantMotion.Recover || remnantMotion==RemnantMotion.Forming)
                    pose=RemnantJoint135.Mix(pose,SampleRemnant135(2,0,j),Mathf.Clamp01(1f-height));
                else if(remnantMotion==RemnantMotion.Collapse)
                    pose=RemnantJoint135.Mix(pose,SampleRemnant135(6,0,j),Mathf.Clamp01(1f-height));
                // Global joint pose is expressed in the actor space. A
                // collapse settles the entire rig instead of flattening its skin.
                
                remnantBones135[j].localPosition=pose.Position;
                remnantBones135[j].localRotation=pose.Rotation;
            }
            remnantSkin.SetColor("_EmissionColor",new Color(.44f,.039f,.012f)*Mathf.Max(wind*.52f,remnantFlash));
            return true;
        }
    }
}
