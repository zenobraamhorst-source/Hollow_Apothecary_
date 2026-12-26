using UnityEngine;
using System.Collections.Generic;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private GameObject flat93;
        private float seen93;
        private Vector3 flatStart138,flatAttackDirection138;
        private Quaternion flatRotation138;
        private float flatLungeDistance138,flatStrikeLift142,flatBackstep140;
        private Quaternion flatAttackView142;
        private bool scream93;
        private void BuildFlat93()
        {
            flat93=Node("Apartment B",transform,new Vector3(-185,0,180));
            var space=flat93.transform;
            void Wall(float x,float z,float w,float d)
            {
                Solid("Faded walls",space,new Vector3(x,1.42f,z),new Vector3(w,2.84f,d),plaster);
                Cube("Skirting",space,new Vector3(x,.08f,z),new Vector3(w+.04f,.16f,d+.04f),darkWood);
            }
            Solid("Oak floor",space,new Vector3(0,-.061f,0),new Vector3(10.3f,.12f,8.3f),studioDarkTrim);
            for(int i=0;i<32;i++)
                Cube("Plank",space,new Vector3(0,.001f,-3.875f+i*.25f),new Vector3(10,.005f,.247f),i%4==0?studioWalnut:studioDarkTrim);
            Cube("Ceiling",space,new Vector3(0,2.89f,0),new Vector3(10.2f,.12f,8.2f),homeLinen);
            Wall(-5,0,.14f,8.14f);
            Wall(0,-4,10,.14f);Wall(0,4,10,.14f);
            // East wall split around the physical opening (window clone faces +X).
            Wall(5,-2.88f,.14f,2.38f);
            Wall(5,1.99f,.14f,4.16f);
            Solid("Window lower wall",space,new Vector3(5,.455f,-.89f),new Vector3(.14f,.91f,1.60f),plaster);
            Solid("Window header",space,new Vector3(5,2.575f,-.89f),new Vector3(.14f,.53f,1.60f),plaster);
            Cube("Window skirting",space,new Vector3(5,.08f,-.89f),new Vector3(.18f,.16f,1.60f),darkWood);
            Wall(0,1.86f,.14f,4.28f);Wall(0,-2.84f,.14f,2.32f);
            Wall(-3.89f,1.25f,2.22f,.13f);Wall(-.765f,1.25f,1.53f,.13f);
            Cube("Header",space,new Vector3(0,2.52f,-.98f),new Vector3(.16f,.63f,1.42f),darkWood);
            Cube("Bathroom header",space,new Vector3(-2.16f,2.52f,1.25f),new Vector3(1.3f,.63f,.16f),darkWood);
            Furnish100(space);
            Solid(" Wardrobe",space,new Vector3(-4.52f,1.06f,.23f),new Vector3(.72f,2.12f,1.5f),studioWalnut);
            for(int i=0;i<12;i++)for(int j=0;j<6;j++)
                Cube("Tile",space,new Vector3(-4.7f+i*.4f,.008f,1.61f+j*.4f),new Vector3(.395f,.012f,.395f),(i+j)%2==0?homeChina:homeGreen);
            var bath=Node("Bath",space,new Vector3(-3.37f,.013f,3.37f)).transform;
            SinkSurface(bath,"Enamel",homeChina,new[]{new Vector3(1,.02f,.43f),new Vector3(1.04f,.61f,.46f),new Vector3(.94f,.61f,.39f),new Vector3(.81f,.15f,.31f),new Vector3(.001f,.14f,.001f)});
            bath.gameObject.AddComponent<BoxCollider>().size=new Vector3(2,.99f,.94f);
            StudioSink(space,new Vector3(-.44f,.018f,2.49f),-90,.89f);
            Cube("Mirror",space,new Vector3(-.105f,1.62f,2.49f),new Vector3(.044f,.85f,.74f),calmGlass);
            Solid("Sofa",space,new Vector3(2.39f,.228f,3.17f),new Vector3(2.57f,.45f,.94f),duvet125);
            BeveledBlock("Back",space,new Vector3(2.39f,.69f,3.51f),new Vector3(2.59f,.69f,.28f),.09f,duvet125);
            for(int k=-1;k<=1;k++)BeveledBlock("Cushion",space,new Vector3(2.39f+.82f*k,.49f,3.026f),new Vector3(.81f,.18f,.69f),.065f,duvet125);
            Solid("Cabinet",space,new Vector3(2.45f,.38f,-3.53f),new Vector3(2.15f,.76f,.64f),studioWalnut);
            BeveledBlock("Old TV",space,new Vector3(2.32f,1.103f,-3.5f),new Vector3(.93f,.67f,.54f),.04f,iron);
            Cube("Screen",space,new Vector3(2.32f,1.11f,-3.22f),new Vector3(.77f,.54f,.03f),rubber);
            foreach(Vector3 pt in new[]{new Vector3(-2.2f,2.57f,-1.23f),new Vector3(-2.5f,2.42f,2.52f),new Vector3(1.3f,2.52f,-1),new Vector3(3.83f,1.98f,1.77f)})
            {
                Part92("Opal",space,pt+Vector3.up*.153f,new Vector3(.32f,.18f,.32f),creamInk);
                float cord=2.83f-(pt.y+.21f);
                StudioRound("Pendant cord",space,new Vector3(pt.x,2.83f-cord*.5f,pt.z),.016f,cord,iron);
                StudioRound("Fitting",space,pt+Vector3.up*.234f,.138f,.054f,brass);
                Light l=Node("Old bulb",space,pt).AddComponent<Light>();
                l.range=5.6f;l.intensity=brightness*(pt.x>0?2.45f:1.55f);
                lamps111.Add(l);levels111.Add(l.intensity);
                l.color=pt.z>0?new Color(.56f,.76f,.86f):new Color(1,.78f,.62f);
                if(pt.x>0 && pt.z<0){l.shadows=LightShadows.Soft;l.shadowStrength=.64f;}
            }
            Spill100(space);
            apparition100=Node("Evelyn | apartment",space,new Vector3(2.64f,0,-.93f)).transform;
            apparition100.localRotation=Quaternion.Euler(0,-90,0);
            BuildRise100();
        }
        private Transform apparition100, focus100;
        private SkinnedMeshRenderer rise100;
        private Vector3[] path100;
        private Quaternion[] turn100;
        private Material[] phantomFinish100;
        private void Furnish100(Transform space)
        {
            void Copy(string label,Vector3 position,float yaw100)
            {
                Transform source=studio.Find(label);
                if(source==null)return;
                Transform part=Instantiate(source,space,false);
                part.localPosition=position;part.localRotation=Quaternion.Euler(0,yaw100,0);
            }
            Copy("Single bed",new Vector3(-3.69f,.004f,-2.46f),90);
            Copy("Bedside chest",new Vector3(-4.52f,.008f,-1.34f),0);
            Copy("Toilet",new Vector3(-1.32f,.018f,3.54f),180);
            Copy("Rain on the upstairs window",new Vector3(5f,1.61f,-.89f),90);
            Copy("Kitchenette",new Vector3(.081f,0,2.24f),90);
            // Casings around the bedroom and bathroom openings.
            foreach(float z in new[]{-.29f,-1.67f})
                Cube("Oak jamb",space,new Vector3(0,1.11f,z),new Vector3(.205f,2.22f,.078f),studioWalnut);
            foreach(float x in new[]{-2.78f,-1.53f})
                Cube("Bathroom jamb",space,new Vector3(x,1.11f,1.25f),new Vector3(.078f,2.22f,.204f),studioWalnut);
            foreach(int side in new[]{-1,1})
            {
                BeveledBlock("Wardrobe panel",space,new Vector3(-4.146f,1.05f,.23f+side*.37f),new Vector3(.046f,1.99f,.715f),.016f,studioVeneer);
                Part92("Brass knob",space,new Vector3(-4.072f,1.11f,.23f+side*.068f),Vector3.one*.061f,homeBrass);
                BeveledBlock("Armrest",space,new Vector3(2.39f+side*1.25f,.53f,3.13f),new Vector3(.22f,.50f,.88f),.075f,duvet125);
                BeveledBlock("Sofa pillow",space,new Vector3(2.39f+side*.86f,.76f,3.2f),new Vector3(.48f,.44f,.19f),.074f,side>0?wool125:linen125).transform.localRotation=Quaternion.Euler(-14,0,side*12);
                BeveledBlock("TV cabinet door",space,new Vector3(2.45f+side*.52f,.39f,-3.192f),new Vector3(1,.62f,.046f),.015f,studioVeneer);
                Part92("Cabinet knob",space,new Vector3(2.45f+side*.088f,.50f,-3.15f),Vector3.one*.043f,homeBrass);
            }
            for(int i=0;i<5;i++)
            {
                Cube("VHS case",space,new Vector3(3.14f,.783f+i*.039f,-3.49f),new Vector3(.217f,.036f,.16f),i%2==0?rubber:homeClay).transform.localRotation=Quaternion.Euler(0,i*3,0);
                Cube("Tiled wall strip",space,new Vector3(-4.03f+i*.381f,1.01f,3.914f),new Vector3(.376f,.75f,.025f),homeChina);
            }
            Part92("Standby",space,new Vector3(2.665f,.808f,-3.22f),Vector3.one*.014f,MakeMaterial(new Color32(201,35,16,255),.11f,null,0,.7f));
            Cube("Bath rail",space,new Vector3(-4.885f,1.44f,2.14f),new Vector3(.05f,.04f,1.05f),brass);
            BeveledBlock("Bath towel",space,new Vector3(-4.84f,1.15f,2.14f),new Vector3(.058f,.68f,.57f),.02f,linen125);
            for(int i=0;i<3;i++)
            {
                StudioRound("Glass bottle",space,new Vector3(-4.31f,.718f,3.69f-i*.116f),.073f,.185f,i==0?homeGreen:homeClay);
                StudioRound("Bottle cap",space,new Vector3(-4.31f,.823f,3.69f-i*.116f),.043f,.03f,homeChina);
            }
            Rug125("Woven living-room carpet",space,new Vector3(2.56f,.015f,1.95f),new Vector3(2.82f,.018f,1.63f));
            Solid("Coffee table",space,new Vector3(2.46f,.43f,1.88f),new Vector3(1.44f,.075f,.67f),studioWalnut);
            foreach(int u in new[]{-1,1})foreach(int v in new[]{-1,1})
                Cube("Oak leg",space,new Vector3(2.46f+.61f*u,.21f,1.88f+.24f*v),new Vector3(.067f,.412f,.067f),studioDarkTrim);
            Cube("Journal",space,new Vector3(2.69f,.49f,1.86f),new Vector3(.29f,.04f,.21f),homeClay).transform.localRotation=Quaternion.Euler(0,-14,0);
            StudioRound("Tea",space,new Vector3(2.16f,.522f,1.85f),.099f,.108f,homeChina);
            StudioRound("Cold tea",space,new Vector3(2.16f,.578f,1.85f),.084f,.004f,darkWood);
            foreach(float x in new[]{1.78f,2.43f,3.08f})
            {
                Cube("Framed print",space,new Vector3(x,1.69f,3.89f),new Vector3(.54f,.67f,.045f),studioDarkTrim);
                Cube("Mat",space,new Vector3(x,1.69f,3.86f),new Vector3(.49f,.62f,.018f),homeLinen);
                Cube("Landscape",space,new Vector3(x,1.69f,3.845f),new Vector3(.41f,.47f,.018f),homeGreen);
                Part92("Sun",space,new Vector3(x+.09f,1.79f,3.829f),new Vector3(.118f,.118f,.009f),homeClay);
                for(int i=0;i<3;i++)Part92("Hill",space,new Vector3(x+(i-1)*.093f,1.57f,3.828f-.004f*i),new Vector3(.205f,.13f+.036f*i,.009f),i==1?studioDarkTrim:studioWalnut);
            }
        }
        private void Spill100(Transform space)
        {
            var stain=MakeMaterial(new Color32(82,10,14,255),.59f);
            var vertices=new List<Vector3>();var triangles=new List<int>();
            var random=new System.Random(911);
            void Pool(float x,float z,float radius,float height,int count)
            {
                int first=vertices.Count;
                vertices.Add(new Vector3(x,height,z));
                for(int j=0;j<count;j++)
                {
                    float a=2*Mathf.PI*j/count;
                    float r=radius*(.91f+.08f*Mathf.Sin(7*a)+.048f*Mathf.Sin(13*a)+.083f*(float)random.NextDouble());
                    vertices.Add(new Vector3(x+Mathf.Sin(a)*r,height,z+.68f*Mathf.Cos(a)*r));
                    triangles.Add(first);triangles.Add(first+1+j);triangles.Add(first+1+(j+1)%count);
                }
            }
            Pool(2.67f,-.93f,1.09f,.008f,128);
            for(int j=0;j<68;j++)
            {
                float a=j*2.39f,d=1.11f+.52f*(float)random.NextDouble();
                Pool(2.67f+Mathf.Sin(a)*d,-.93f+.67f*Mathf.Cos(a)*d,.006f+.039f*(float)random.NextDouble(),.006f,9);
            }
            var m=new Mesh{name="Apartment spill",vertices=vertices.ToArray(),triangles=triangles.ToArray()};
            m.RecalculateNormals();m.RecalculateBounds();runtimeAssets.Add(m);
            AttachMesh(Node("Stain",space,Vector3.zero),m,stain);
        }
        // An independent baked rig keeps the dining room and pharmacy poses intact.
        private readonly Transform[] jaws111=new Transform[2];
        private readonly List<Light> lamps111=new List<Light>();
        private readonly List<float> levels111=new List<float>();
        private void Bite111(){
            var file111=Resources.Load<TextAsset>("Story93/Bite111");
            if(file111==null)return;
            Material enamel111=MakeMaterial(new Color(.84f,.76f,.58f),.39f,emission:.16f);
            using(var data111=new System.IO.BinaryReader(new System.IO.MemoryStream(file111.bytes,false))){
                for(int row=0;row<2;row++){
                    int count=data111.ReadInt32(),length=data111.ReadInt32();
                    var points=new Vector3[count];var faces=new int[length];
                    for(int j=0;j<count;j++)points[j]=ReadDinner99(data111);
                    for(int j=0;j<length;j++)faces[j]=data111.ReadInt32();
                    var model=new Mesh{name="Evelyn fangs",vertices=points,triangles=faces};
                    model.RecalculateNormals();model.RecalculateBounds();runtimeAssets.Add(model);
                    var root=Node(row==0?"Upper fangs":"Lower fangs",focus100,Vector3.zero);
                    root.AddComponent<MeshFilter>().sharedMesh=model;
                    root.AddComponent<MeshRenderer>().sharedMaterial=enamel111;
                    jaws111[row]=root.transform;
                }
            }
        }
        private void Jaw111(float frame){
            if(jaws111[0]==null)return;
            float amount=Mathf.Clamp01(frame-13);
            float lower=frame<14?Mathf.Lerp(.063f,.042f,amount):Mathf.Lerp(.042f,-.012f,frame-14);
            float extension=Mathf.Lerp(.38f*amount,1,Mathf.Clamp01(frame-14));
            for(int i=0;i<2;i++){
                var teeth=jaws111[i];teeth.gameObject.SetActive(amount>.09f);
                teeth.localPosition=Vector3.up*(i==0?.065f:lower);
                teeth.localScale=new Vector3(.94f,Mathf.Max(.01f,extension),1);
            }
        }
        private void Flicker111(float t){
            float cut=0;
            foreach(float mark in dips111){
                float phase=Mathf.Abs(t-mark);
                cut=Mathf.Max(cut,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.042f,.152f,phase)));
            }
            for(int i=0;i<lamps111.Count;i++)
                if(lamps111[i]!=null)lamps111[i].intensity=levels111[i]*(1-cut*(i==2?.54f:.94f));
        }
        private static readonly float[] dips111={.84f,2.52f,3.98f,4.52f,4.86f,5.48f};
        private void BuildRise100()
        {
            var bytes=Resources.Load<TextAsset>("Story100/Rise");
            var shader=Resources.Load<Shader>("Cast96/Customer96");
            if(bytes==null || shader==null) throw new System.IO.InvalidDataException("Missing Story100 resources");
            try
            {
                using(var data=new System.IO.BinaryReader(new System.IO.MemoryStream(bytes.bytes,false)))
                {
                    if(data.ReadInt32()!=9901)throw new System.IO.InvalidDataException("Invalid Story100 model");
                    int frames=data.ReadInt32(), groups=data.ReadInt32();
                    var uv=new List<Vector2>();var colors=new List<Color32>();
                    var sections=new int[groups][];
                    phantomFinish100=new Material[groups];
                    for(int i=0;i<groups;i++)
                    {
                        string tex=data.ReadString();int kind=data.ReadByte();
                        string path=(tex=="Hair_bun_brown"?"Dinner99/":"Cast96/")+tex;
                        var image=Resources.Load<Texture2D>(path);
                        if(image==null)throw new System.IO.InvalidDataException("Missing "+path);
                        var material=new Material(shader){name="Evelyn apartment "+tex,mainTexture=image};
                        material.SetFloat("_Kind",kind);
                        runtimeAssets.Add(material);phantomFinish100[i]=material;
                        int first=uv.Count, count=data.ReadInt32(), length=data.ReadInt32();
                        for(int v=0;v<count;v++)
                        {
                            uv.Add(new Vector2(data.ReadSingle(),data.ReadSingle()));
                            colors.Add(new Color32(data.ReadByte(),data.ReadByte(),0,255));
                        }
                        var indices=sections[i]=new int[length];
                        for(int j=0;j<length;j++)indices[j]=first+data.ReadInt32();
                    }
                    int n=uv.Count;
                    var rest=new Vector3[n];var normal=new Vector3[n];
                    var delta=new Vector3[n];var direction=new Vector3[n];
                    var mesh=new Mesh{name="Evelyn apartment 100",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                    runtimeAssets.Add(mesh);
                    path100=new Vector3[frames];turn100=new Quaternion[frames];
                    for(int i=0;i<frames;i++)
                    {
                        path100[i]=ReadDinner99(data);
                        turn100[i]=Quaternion.LookRotation(ReadDinner99(data),ReadDinner99(data));
                        for(int v=0;v<n;v++)
                        {
                            delta[v]=ReadDinner99(data)-rest[v];
                            direction[v]=ReadDinner99(data)-normal[v];
                        }
                        if(i==0)
                        {
                            System.Array.Copy(delta,rest,n);System.Array.Copy(direction,normal,n);
                            mesh.vertices=rest;mesh.normals=normal;mesh.SetUVs(0,uv);mesh.SetColors(colors);
                            var weights=new BoneWeight[n];
                            for(int v=0;v<n;v++)weights[v]=new BoneWeight{boneIndex0=0,weight0=1f};
                            mesh.bindposes=new[]{Matrix4x4.identity};mesh.boneWeights=weights;
                            mesh.subMeshCount=groups;
                            for(int j=0;j<groups;j++)mesh.SetTriangles(sections[j],j,false);
                            mesh.RecalculateBounds();
                        }
                        else mesh.AddBlendShapeFrame("Rise",100f*i/(frames-1),delta,direction,null);
                    }
                    var holder=Node("Evelyn in apartment",apparition100,Vector3.zero);
                    rise100=holder.AddComponent<SkinnedMeshRenderer>();
                    rise100.sharedMesh=mesh;rise100.sharedMaterials=phantomFinish100;
                    rise100.bones=new[]{apparition100};rise100.rootBone=apparition100;
                    rise100.localBounds=new Bounds(new Vector3(0,.92f,.20f),new Vector3(2.7f,2.8f,3.8f));
                    rise100.updateWhenOffscreen=true;
                    focus100=Node("Apartment head anchor",apparition100,Vector3.zero).transform;
                    Bite111();PoseRise100(0f);
                }
            }
            finally { Resources.UnloadAsset(bytes); }
        }
        private void PoseRise100(float lift)
        {
            float t=Mathf.Clamp01(lift);
            rise100.SetBlendShapeWeight(0,t*100f);
            float frame=t*(path100.Length-1);
            int i=Mathf.Min(Mathf.FloorToInt(frame),path100.Length-2);
            Jaw111(frame);
            focus100.localPosition=Vector3.Lerp(path100[i],path100[i+1],frame-i);
            focus100.localRotation=Quaternion.Slerp(turn100[i],turn100[i+1],frame-i);
            float shadow=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(12.0f,15f,frame));
            foreach(var m in phantomFinish100)m.SetFloat("_Identity",1f-.93f*shadow);
        }
        private void Flat93()
        {
            if(flat93==null)BuildFlat93();
            flat93.SetActive(true);
            dream92=5;studioActive=false;seen93=-1;scream93=false;
            HideHands100();
            apparition100.localPosition=new Vector3(2.64f,0,-.93f);
            apparition100.localRotation=Quaternion.Euler(0,-90,0);
            Flicker111(0);PoseRise100(0);
            if(apartmentBreath148==null)apartmentBreath148=CreateEvelynBreath148(focus100,new Vector3(0,.09f,.07f));
            BeginEvelynBreathing148(apartmentBreath148,2.95f);
            controller.enabled=false;
            MoveWalker92(flat93.transform.TransformPoint(new Vector3(-2.19f,.012f,-1.38f)),88);
            studioWalker.enabled=false;
            TickFlat93(0);
        }
        private void TickFlat93(float dt)
        {
            Transform cam=roomCamera.transform;
            TickEvelynBreathing148(dt,seen93>=0f && time92-seen93>.58f);
            if(time92<3.12f)
            {
                float sit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,2.95f,time92));
                Transform home=flat93.transform;
                Vector3 bed=home.TransformPoint(new Vector3(-4.35f,.86f,-2.46f));
                Vector3 edge=home.TransformPoint(new Vector3(-2.94f,1.21f,-2.06f));
                float up=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.68f,3.10f,time92));
                Vector3 pos=Vector3.Lerp(bed,edge,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.57f,2.08f,time92)));
                cam.SetPositionAndRotation(Vector3.Lerp(pos,studioWalker.transform.position+Vector3.up*1.66f,up),
                    Quaternion.Euler(Mathf.Lerp(-64,4,sit)+6*Mathf.Sin(up*Mathf.PI),Mathf.Lerp(71,88,sit),10*(1-sit)));
                return;
            }
            if(seen93<0 && !studioWalker.enabled)studioWalker.enabled=true;
            if(seen93<0)
            {
                if(Cursor.lockState!=CursorLockMode.Locked){if(Input.GetMouseButtonDown(0))LockCursor(true);return;}
                homeYaw+=Input.GetAxisRaw("Mouse X")*mouseSpeed;
                homePitch=Mathf.Clamp(homePitch-Input.GetAxisRaw("Mouse Y")*mouseSpeed,-79,84);
                Vector3 move=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
                var before=studioWalker.transform.position;
                studioWalker.Move((Quaternion.Euler(0,homeYaw,0)*Vector3.ClampMagnitude(move,1)*2.22f-Vector3.up*2.5f)*dt);
                Vector3 feet=studioWalker.transform.position;
                homeStride+=Vector3.Distance(feet,before);
                if(homeStride>.89f){homeStride=0;var step=NextRecordedStep();if(sound && step!=null)effects.PlayOneShot(step,.23f);}
                cam.SetPositionAndRotation(feet+Vector3.up*1.66f,Quaternion.Euler(homePitch,homeYaw,0));
                var delta=apparition100.position+Vector3.up*.22f-cam.position;
                Vector3 local=flat93.transform.InverseTransformPoint(feet);
                if(local.x>.4f && Mathf.Abs(local.z+.93f)<1.76f && delta.magnitude<3.32f &&
                    Vector3.ProjectOnPlane(delta,Vector3.up).sqrMagnitude>.16f &&
                    Vector3.Dot(cam.forward,delta.normalized)>.57f)
                {
                    seen93=time92;leanFrom92=cam.position;viewFrom92=cam.rotation;
                    scareView138=viewFrom92;
                    flatStart138=apparition100.position;
                    flatRotation138=apparition100.rotation;
                    Vector3 toward=Vector3.ProjectOnPlane(cam.position-flatStart138,Vector3.up);
                    flatAttackDirection138=toward.normalized;
                    // Final head is at eye level. A close trigger backs her
                    // away during the blackout only, leaving room for a pounce.
                    Quaternion attackFacing=Quaternion.LookRotation(flatAttackDirection138,Vector3.up);
                    int last=path100.Length-1;
                    Vector3 finalFace=attackFacing*(path100[last]+turn100[last]*new Vector3(0,.13f,.069f));
                    float faceOffset=Vector3.Dot(finalFace,flatAttackDirection138);
                    float travel=toward.magnitude-faceOffset-.24f;
                    flatBackstep140=Mathf.Max(0f,.55f-travel);
                    flatLungeDistance138=Mathf.Max(.55f,travel);
                    flatStrikeLift142=leanFrom92.y-.025f-flatStart138.y-finalFace.y;
                    // Look towards her during the existing blackout; after
                    // that the camera holds this exact direction.
                    flatAttackView142=Quaternion.LookRotation(-flatAttackDirection138+Vector3.down*.025f,Vector3.up);
                    studioWalker.enabled=false;
                    // Do not play the old synthetic high-pitched impact on detection.
                }
                return;
            }
            float t=time92-seen93;
            // Keep the rise in the darkness, but use a short horizontal head-first
            // attack once she has lifted her head. No high root arc or camera tilt.
            float frame;
            if(t<.72f)frame=4f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.72f,t));
            else if(t<1.17f)frame=4+8*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1.17f,t));
            else if(t<1.42f)frame=12+Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.17f,1.42f,t));
            else if(t<1.50f)frame=13+Mathf.InverseLerp(1.42f,1.50f,t);
            else if(t<1.59f)frame=14+Mathf.InverseLerp(1.50f,1.59f,t);
            else if(t<1.68f)frame=15+Mathf.InverseLerp(1.59f,1.68f,t);
            else if(t<1.77f)frame=16+Mathf.InverseLerp(1.68f,1.77f,t);
            else frame=17+Mathf.InverseLerp(1.77f,1.86f,t);
            float progress=Mathf.InverseLerp(1.50f,1.86f,t);
            float leap=progress*progress*(2f-progress);
            float height=flatStrikeLift142*Mathf.SmoothStep(0f,1f,progress);
            float withdraw=flatBackstep140*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.59f,1.07f,t));
            apparition100.position=flatStart138+flatAttackDirection138*(leap*flatLungeDistance138-withdraw)+Vector3.up*height;
            if(flatAttackDirection138.sqrMagnitude>.01f)
                apparition100.rotation=Quaternion.Slerp(flatRotation138,
                    Quaternion.LookRotation(flatAttackDirection138,Vector3.up),
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(.60f,1.17f,t)));
            PoseRise100(frame/(path100.Length-1));
            ApartmentLight140(t);
            float recoil=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.76f,1.88f,t));
            Vector3 eye=leanFrom92+flatAttackDirection138*(.045f*recoil);
            scareView138=Quaternion.Slerp(viewFrom92,flatAttackView142,
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1.12f,t)));
            cam.SetPositionAndRotation(eye,scareView138);
            roomCamera.fieldOfView=62f;
            shadowImpactLight.intensity=.83f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.61f,1.81f,t))*
                (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.89f,1.96f,t)));
            if(t>1.45f && !scream93){StopEvelynBreathing148();scream93=true;PlayStorySound138("Apartment139",1f);}
            if(t>2.66f){Stop93();Leave92(true);}
        }
        private void ApartmentLight140(float t)
        {
            float dark=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.69f,t))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.02f,1.27f,t)));
            float end=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.89f,1.98f,t));
            float baseLevel=Mathf.Lerp(1f,.42f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,1.28f,t)));
            float blackout=Mathf.Max(dark,end);
            for(int i=0;i<lamps111.Count;i++)
                if(lamps111[i]!=null)lamps111[i].intensity=levels111[i]*baseLevel*Mathf.Lerp(1f,.027f,blackout);
        }
        private void FlatHud93()
        {
            float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,1.1f,time92));
            if(seen93>=0 && time92-seen93>=1.89f)alpha=1f;
            if(alpha>0)Fill(new Rect(-4200,-4200,8400,8400),new Color(0,0,0,alpha));
        }
    }
}
