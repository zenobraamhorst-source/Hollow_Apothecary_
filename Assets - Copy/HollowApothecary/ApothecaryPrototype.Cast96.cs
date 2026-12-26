using System.IO;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // Indexed by the existing Visit.Appearance, including deliberately mismatched ID photos.
        private static readonly int[] Roster96 = {8,6,11,10,7,5,3,1,4,9,2};
        private sealed class Model96
        {
            public Mesh mesh;
            public Material[] materials;
            public int eye;
            public Material handSkin;
        }
        private readonly Model96[] library96 = new Model96[35];
        private SkinnedMeshRenderer actor96;
        private Material eyes96;
        private readonly SkinnedMeshRenderer[] skins98 = new SkinnedMeshRenderer[33];
        private Transform oral96;
        private Material tongue97, handSkin100;
        private static Vector3 XYZ96(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());

        static float Arm106(int j) => ((j>=1 && j<=4)||j>=10)?1f:0f;

        private Model96 Load96(int number, Matrix4x4[] bind,int group=0)
        {
            int cache=group==0?number:1+group*11+number;
            if(library96[cache]!=null) return library96[cache];
            string id=number.ToString("D2");
            var asset=Resources.Load<TextAsset>("Cast96/"+(number==12?id:"Person"+(group*11+number).ToString("D2")));
            var shader=Resources.Load<Shader>("Cast96/Customer96");
            if(asset==null || shader==null || !shader.isSupported) throw new InvalidDataException("Missing Cast96 asset or shader for "+id);
            try
            {
                using(var r=new BinaryReader(new MemoryStream(asset.bytes,false)))
                {
                    if(r.ReadInt32()!=9602) throw new InvalidDataException("Cast96 header");
                    int n=r.ReadInt32(),slots=r.ReadInt32();
                    var points=new Vector3[n]; var normals=new Vector3[n]; var uv=new Vector2[n];
                    var weights=new BoneWeight[n];var tags=new Color32[n];
                    var jaw=new Vector3[n];var left=new Vector3[n];var right=new Vector3[n];
                    for(int i=0;i<n;i++)
                    {
                        Vector3 p=points[i]=XYZ96(r); normals[i]=XYZ96(r);
                        uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                        weights[i]=new BoneWeight{
                            boneIndex0=r.ReadByte(),boneIndex1=r.ReadByte(),boneIndex2=r.ReadByte(),boneIndex3=r.ReadByte(),
                            weight0=r.ReadSingle(),weight1=r.ReadSingle(),weight2=r.ReadSingle(),weight3=r.ReadSingle()};
                        // Undo the export spread continuously before binding the mesh.
                        if(number!=12){
                            var bw=weights[i];
                            float armWeight=Arm106(bw.boneIndex0)*bw.weight0+Arm106(bw.boneIndex1)*bw.weight1+
                                Arm106(bw.boneIndex2)*bw.weight2+Arm106(bw.boneIndex3)*bw.weight3;
                            p.x-=Mathf.Sign(p.x)*.040f*Mathf.Clamp01((1.45f-p.y)/.44f)*armWeight;
                            points[i]=p;
                        }
                        float a=r.ReadSingle(), blink=r.ReadSingle();
                        jaw[i]=new Vector3(0,-.038f,.007f)*a;
                        if(number==12)jaw[i]=new Vector3(0,-.009f,-.001f)*a;
                        if(p.x<0)left[i]=Vector3.up*blink;else right[i]=Vector3.up*blink;
                        tags[i]=new Color32((byte)(p.y>1.49f?255:0),(byte)(p.x>0?255:0),0,255);
                    }
                    // The rear of the inner mouth is part of the original MPFB skin.
                    // Darken only the recessed mucosa, keeping the outer face unchanged.
                    bool patient=number!=12;
                    float seam=(number%2==0)?1.630f:1.620f;
                    if(patient)
                    for(int i=0;i<n;i++)
                    {
                        Vector3 p=points[i];
                        float dx=Mathf.Abs(p.x);
                        float edge=Mathf.Pow(Mathf.Clamp01(dx/.026f),3f);
                        jaw[i].y*=1f-(.016f/.038f)*edge*Mathf.Clamp01(1f-Mathf.Abs(p.y-seam)/.04f);
                        float recess=Mathf.InverseLerp(-.087f,-.044f,p.z)*Mathf.InverseLerp(.002f,-.008f,p.z);
                        recess*=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.019f,.039f,dx));
                        recess*=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.024f,.043f,Mathf.Abs(p.y-seam)));
                        tags[i].b=(byte)Mathf.RoundToInt(255f*recess);
                    }
                    // Apply the per-identity waist fitting before binding the mesh.
                    // Vertex indices were measured against the actual 33 Cast96 meshes.
                    if(patient) FitCastWaist138(points,group*11+number,n);
                    int totalSlots=slots+(patient?2:0);
                    var oralTriangles=new int[2][];
                    if(patient)
                    {
                        TextAsset supplement=Resources.Load<TextAsset>("Cast96/Mouth"+id);
                        if(supplement==null)throw new InvalidDataException("Missing Oral97/"+id);
                        try
                        {
                            using(var input=new BinaryReader(new MemoryStream(supplement.bytes,false)))
                            for(int part=0;part<2;part++)
                            {
                                int count=input.ReadInt32(), length=input.ReadInt32();
                                if(count<=0||count>50000||length<=0||length>300000||length%3!=0)
                                    throw new InvalidDataException("Invalid oral geometry "+id);
                                int first=points.Length, end=first+count;
                                System.Array.Resize(ref points,end); System.Array.Resize(ref normals,end);
                                System.Array.Resize(ref uv,end); System.Array.Resize(ref tags,end);
                                System.Array.Resize(ref weights,end); System.Array.Resize(ref jaw,end);
                                System.Array.Resize(ref left,end); System.Array.Resize(ref right,end);
                                for(int i=first;i<end;i++)
                                {
                                    points[i]=XYZ96(input); normals[i]=XYZ96(input);
                                    uv[i]=new Vector2(input.ReadSingle(),input.ReadSingle());
                                    jaw[i]=new Vector3(0,input.ReadSingle(),input.ReadSingle());
                                    float marker101=input.ReadSingle(); byte patch=(byte)Mathf.RoundToInt(255f*Mathf.Clamp01(marker101));
                                    byte depth=(byte)Mathf.RoundToInt(255f*Mathf.InverseLerp(-.089f,-.043f,points[i].z));
                                    tags[i]=new Color32(255,depth,patch,(byte)(marker101<0?0:255));
                                    weights[i]=new BoneWeight{boneIndex0=9,weight0=1f};
                                }
                                int[] faces=oralTriangles[part]=new int[length];
                                for(int i=0;i<length;i++)faces[i]=first+input.ReadInt32();
                            }
                        }
                        finally { Resources.UnloadAsset(supplement); }
                    }
                    var mesh=new Mesh{name="Cast96 "+id,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,
                        vertices=points,normals=normals,uv=uv,colors32=tags,bindposes=bind,boneWeights=weights,subMeshCount=totalSlots};
                    if(patient)
                    {
                        // Skin-space coordinates stay on the back of the hand while it rotates.
                        var dorsum=new System.Collections.Generic.List<Vector3>(points.Length);
                        Vector3 wristRest=bind[11].inverse.MultiplyPoint3x4(Vector3.zero);
                        for(int v=0;v<points.Length;v++)
                        {
                            int bone=weights[v].boneIndex0;
                            Vector3 local=points[v]-wristRest;
                            float back=(bone==11||bone>=24)?Mathf.Clamp01((-normals[v].z-.08f)*2.1f):0f;
                            dorsum.Add(new Vector3(local.x*1000f,local.y*1000f,back));
                        }
                        mesh.SetUVs(1,dorsum);
                        var coords=new System.Collections.Generic.List<Vector3>(points.Length);
                        foreach(var p in points)coords.Add(new Vector3(p.x,p.y-seam,p.z)*1000f);
                        mesh.SetUVs(2,coords);
                    }
                    runtimeAssets.Add(mesh);
                    var result=new Model96{mesh=mesh,materials=new Material[totalSlots],eye=-1};
                    for(int j=0;j<slots;j++)
                    {
                        string tex=r.ReadString(); int kind=r.ReadByte();
                        if(group==0 && number==1 && kind==1) tex="brownlight_eye";
                        var texture=Resources.Load<Texture2D>("Cast96/"+tex);
                        if(texture==null) throw new InvalidDataException("Missing Cast96 texture "+tex);
                        var m=new Material(shader){mainTexture=texture,name="Cast96 "+tex};
                        runtimeAssets.Add(m);result.materials[j]=m;
                        m.SetFloat("_Kind",kind);
                        if(kind==1)result.eye=j;
                        if(kind==0)result.handSkin=m;
                        int count=r.ReadInt32();var tri=new int[count];
                        for(int i=0;i<count;i++)tri[i]=r.ReadInt32();
                        mesh.SetTriangles(tri,j,false);
                    }
                    if(patient)
                    for(int part=0;part<2;part++)
                    {
                        string key=part==0?"teeth":"tongue01_diffuse";
                        Texture2D texture=Resources.Load<Texture2D>("Oral97/"+key);
                        if(texture==null)throw new InvalidDataException("Missing Oral97/"+key);
                        var surface=new Material(shader){mainTexture=texture,name="MPFB "+key};
                        surface.SetFloat("_Kind",4+part);
                        runtimeAssets.Add(surface);result.materials[slots+part]=surface;
                        mesh.SetTriangles(oralTriangles[part],slots+part,false);
                    }
                    mesh.AddBlendShapeFrame("Jaw",100,jaw,null,null);
                    mesh.AddBlendShapeFrame("Blink0",100,left,null,null);
                    mesh.AddBlendShapeFrame("Blink1",100,right,null,null);
                    mesh.RecalculateBounds();
                    if(result.eye<0)throw new InvalidDataException("Missing eyes for "+id);
                    return library96[cache]=result;
                }
            }
            finally { Resources.UnloadAsset(asset); }
        }

        private void FitCastWaist138(Vector3[] points,int person,int originalCount)
        {
            TextAsset fitting=Resources.Load<TextAsset>("Story138/Waist"+person.ToString("D2"));
            if(fitting==null)return; // Dresses and already-clear waistlines need no change.
            try
            {
                using(var reader=new BinaryReader(new MemoryStream(fitting.bytes,false)))
                {
                    if(reader.ReadInt32()!=originalCount)return;
                    int count=reader.ReadInt32();
                    if(count<0 || count>points.Length || reader.BaseStream.Length!=8L+12L*count)return;
                    for(int i=0;i<count;i++)
                    {
                        int vertex=reader.ReadInt32();float x=reader.ReadSingle(),z=reader.ReadSingle();
                        if(vertex<0 || vertex>=points.Length)continue;
                        // No topology or skin-weight changes; only tuck the overlapping waistband in.
                        points[vertex]=new Vector3(x,points[vertex].y,z);
                    }
                }
            }
            finally { Resources.UnloadAsset(fitting); }
        }

        private void Outfit96(int index)
        {
            var rest=CustomerRestJoints(.184f*ModelFrames[index]);
            var bind=new Matrix4x4[rest.Length];
            for(int j=0;j<rest.Length;j++)
            {
                var p=rest[j];
                bind[j]=Matrix4x4.Translate(-p);
            }
            var model=Load96(Roster96[index],bind,identity101/11);
            // An ID photo can select two different topologies in one frame.
            // Each renderer owns one mesh for its entire lifetime.
            if(actor96!=null && actor96!=skins98[identity101]) actor96.gameObject.SetActive(false);
            if(skins98[identity101]==null)
            {
                var node98=Node("MPFB customer 96",body,Vector3.zero);
                node98.SetActive(false);
                var fixedSkin=node98.AddComponent<SkinnedMeshRenderer>();
                fixedSkin.sharedMesh=model.mesh;
                fixedSkin.rootBone=body;
                fixedSkin.bones=customerBones;
                fixedSkin.sharedMaterials=model.materials;
                fixedSkin.quality=SkinQuality.Bone4;
                fixedSkin.updateWhenOffscreen=true;
                fixedSkin.localBounds=new Bounds(Vector3.up,Vector3.one*3.4f);
                skins98[identity101]=fixedSkin;
            }
            if(actor96==null)
            {
                oral96=head.Find("Beweegbare mond");
                if(oral96!=null)
                {
                    // Only the timed supernatural tip is still driven by the original rig.
                    forkedTongue.transform.SetParent(head,false);
                    oral96.gameObject.SetActive(false);
                }
            }
            actor96=skins98[identity101];
            actor96.gameObject.SetActive(true);
            actor96.enabled=true;
            eyes96=model.materials[model.eye];
            handSkin100=model.handSkin;
            head.localScale=Vector3.one;
            // Keep the original actors' transforms and clinical props for exams, IK and snapshots.
            // MPFB is the authoritative visible customer. The previous wardrobe, head,
            // hats and primitive hands must never overlap it; keep the transforms for
            // hand/face animation and the actual clinical/medicine props.
            wardrobeRenderer.enabled=false;
            foreach(var item in body.GetComponentsInChildren<Renderer>(true))
            {
                if(item==actor96 || item.transform.IsChildOf(actor96.transform)) continue;
                if(item.transform==tablet.transform || item.transform.IsChildOf(tablet.transform) ||
                   item.transform==forkedTongue.transform || item.transform.IsChildOf(forkedTongue.transform) ||
                   (stethoscope!=null && (item.transform==stethoscope.transform || item.transform.IsChildOf(stethoscope.transform)))) continue;
                item.enabled=false;
            }
            if(bareWrist!=null)bareWrist.SetActive(false);
            tongue97=model.materials[model.materials.Length-1];
            Sync96(true);
        }

        private void Sync96(bool portrait)
        {
            if(actor96==null)return;
            bool showScrape=!portrait && visibleVisitor!=null &&
                (visibleVisitor.Examination==Exam.Scrape || (examRunning && activeExam==Exam.Scrape));
            var patient101=portrait?null:visibleVisitor;
            float variant101=patient101==null?0:(patient101.Appearance+(patient101.Request?.Length??0))%5;
            if(handSkin100!=null){
                handSkin100.SetFloat("_Scrape",showScrape?1f+variant101:0f);
                handSkin100.SetFloat("_Cheek",patient101!=null && patient101.Examination==Exam.Cheek ?
                    (patient101.Kind==VisitorKind.Human?1f:2f)*(patient101.Appearance%2==0?1f:-1f):0f);
            }
            if(eyes96!=null)eyes96.SetFloat("_Wet",patient101!=null && patient101.MedicineCode=="L-05"?1f:0f);
            float amount=portrait?0:Mathf.Clamp01(lastMouthOpening);
            actor96.SetBlendShapeWeight(0,amount*100);
            float plaques=(!portrait && pillarInflamed) ?
                Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.47f,.61f,amount)) : 0f;
            if(handSkin100!=null)handSkin100.SetFloat("_Patches",plaques);
            tongue97.SetFloat("_Patches",plaques); tongue97.SetFloat("_Wet",variant101<2?0f:1f);
            if(!portrait && forkedTongue.activeSelf)
            {
                Vector3 tip=forkedTongue.transform.localPosition;
                tip.y+=.013f;
                forkedTongue.transform.localPosition=tip;
            }
            for(int j=0;j<2;j++)
            {
                var e=visitorEyes[j];
                actor96.SetBlendShapeWeight(1+j,portrait?0:Mathf.Clamp01(e.Blink)*100);
                var state=portrait?new Vector4(0,0,.004f,1):e.Properties.GetVector("_EyeState");
                bool human98=portrait || visibleVisitor==null || visibleVisitor.Kind==VisitorKind.Human;
                state.y=(!human98 && visibleVisitor.HasDemonEyes && examRunning &&
                    activeExam==Exam.Throat && mouthRequested && amount>.60f)
                    ? e.Properties.GetFloat("_DemonReveal") : 0f;
                if(human98)
                {
                    state.w=1f;
                    state.z=portrait ? .0034f : Mathf.Clamp(visitorEyes[0].PupilRadius,.00225f,.00365f);
                }
                eyes96.SetVector(j==0?"_Eye0":"_Eye1",state);
            }
        }

        private void Evelyn96(Figure93 f,Transform[] bones)
        {
            var bind=new Matrix4x4[bones.Length];
            for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*f.root.localToWorldMatrix;
            var model=Load96(12,bind);
            f.cast96=new Material[model.materials.Length];
            for(int i=0;i<f.cast96.Length;i++)
            {
                f.cast96[i]=new Material(model.materials[i]);
                runtimeAssets.Add(f.cast96[i]);
            }
            f.portrait=f.cast96[0];
            f.model=f.root.gameObject.AddComponent<SkinnedMeshRenderer>();
            f.model.sharedMesh=model.mesh;f.model.sharedMaterials=f.cast96;
            f.model.bones=bones;f.model.rootBone=f.hips;
            f.model.quality=SkinQuality.Bone4;f.model.updateWhenOffscreen=true;
            f.model.localBounds=new Bounds(Vector3.zero,Vector3.one*4f);
        }
    }
}
