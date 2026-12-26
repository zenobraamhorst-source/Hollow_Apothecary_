using UnityEngine;
using System.Collections.Generic;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private Transform hall92,head92,box92,flame92;
        private Transform dinnerChair139;
        private GameObject face92;
        private Light candle92,key92;
        private Material linen92,red92,cutlery92;
        private AudioSource air92,tick92;
        private Transform Part92(string title,Transform parent,Vector3 at,Vector3 size,Material finish)
            => Shape(title,PrimitiveType.Sphere,parent,at,size,finish).transform;
        private Light Lamp92(string title,Vector3 position,float range,float power)
        {
            var l=Node(title,hall92,position).AddComponent<Light>();
            l.type=LightType.Point;
            l.range=range;l.intensity=power*brightness;
            l.color=new Color32(255,199,139,255);
            l.renderMode=LightRenderMode.ForcePixel;
            return l;
        }
        private void DiningRoom92()
        {
            hall92=Node("The Lantern",transform,Vector3.zero).transform;
            linen92=MakeMaterial(new Color32(248,241,222,255),.11f, floor.mainTexture);
            cutlery92=MakeMaterial(new Color32(199,195,186,255),.54f,null,.42f);
            red92=MakeMaterial(new Color32(183,12,24,255),.32f);
            var wine=MakeMaterial(new Color32(106,26,34,255),.12f,plaster.mainTexture);
            Solid("Floor",hall92,new Vector3(0,-.085f,0),new Vector3(9.2f,.16f,9.42f),darkWood);
            for(int i=0;i<38;i++)
                Cube("Walnut board",hall92,new Vector3((i-18.5f)*.24f,0,0),new Vector3(.238f,.008f,9.4f),i%3==0?studioWalnut:studioDarkTrim);
            Cube("Ceiling",hall92,new Vector3(0,3.55f,0),new Vector3(9.3f,.14f,9.6f),rubber);
            for(int i=1;i<4;i++)
            {
                Transform wall=Node("Wall",hall92,Vector3.zero).transform;
                wall.localRotation=Quaternion.Euler(0,i*90,0);
                float z=i%2==0?4.7f:4.54f;
                Solid("Wine plaster",wall,new Vector3(0,1.73f,z),new Vector3(9.56f,3.5f,.14f),wine);
                Cube("Wainscot",wall,new Vector3(0,.465f,z-.087f),new Vector3(9.32f,.93f,.05f),studioDarkTrim);
                Cube("Picture rail",wall,new Vector3(0,.95f,z-.14f),new Vector3(9.25f,.037f,.043f),homeBrass);
                for(int j=-4;j<=4;j++) Cube("Stile",wall,new Vector3(j,.46f,z-.132f),new Vector3(.037f,.91f,.048f),darkWood);
                if(i==2)continue;
                foreach(float x in new[]{-2.44f,2.44f})
                {
                    Cube("Window surround",wall,new Vector3(x,1.96f,z-.10f),new Vector3(2.36f,1.87f,.1f),darkWood);
                    Cube("Black glass",wall,new Vector3(x,1.96f,z-.16f),new Vector3(2.22f,1.73f,.02f),MakeMaterial(Color.black,.025f));
                    Cube("Mullion",wall,new Vector3(x,1.96f,z-.18f),new Vector3(.046f,1.77f,.06f),darkWood);
                }
            }
            foreach(int side in new[]{-1,1})
            {
                foreach(float z in new[]{-2.72f,0f,2.72f})
                    Table92(new Vector3(side*(z==0?3.16f:2.87f),0,z),false);
                Lamp92("Dim bounce",new Vector3(side*2.7f,2.41f,0),6.5f,.74f);
            }
            Table92(Vector3.zero,true);
            key92=Lamp92("Table for two",new Vector3(.08f,3.31f,.42f),5.5f,7f);
            key92.type=LightType.Spot;key92.spotAngle=55;key92.innerSpotAngle=32;
            key92.transform.localRotation=Quaternion.Euler(78,180,0);
            key92.shadows=LightShadows.Soft;key92.shadowStrength=.78f;
            StudioRound("Shade",hall92,new Vector3(.08f,3.39f,.42f),.34f,.15f,darkWood);
            seal93=Node("Blackout beyond the front glass",hall92,new Vector3(0,1.6f,4.92f));
            Cube("Midnight",seal93.transform,Vector3.zero,new Vector3(9.7f,3.8f,.05f),rubber);
            Solid("Locked threshold",seal93.transform,new Vector3(0,0,-.26f),new Vector3(9.4f,3.6f,.06f),darkWood).GetComponent<Renderer>().enabled=false;
            seal93.SetActive(false);
            Woman92();
            air92=CreateEvelynBreath148(head92,new Vector3(0,.09f,.07f));
            tick92=AudioAt(hall92,"Clock",new Vector3(0,2.1f,-4f),true);
            tick92.minDistance=3f;tick92.volume=.23f;tick92.clip=Resources.Load<AudioClip>("Story93/Clock");
            var dial=StudioRound("Clock",hall92,new Vector3(0,2.1f,-4.55f),.51f,.049f,homeLinen);
            dial.transform.localRotation=Quaternion.Euler(90,0,0);
            foreach(float a in new[]{-84f,83f})
            {
                Transform arm=Node("Hand",hall92,new Vector3(0,2.1f,-4.51f)).transform;
                arm.localRotation=Quaternion.Euler(0,0,a);
                float length=a<0? .19f:.125f;
                Cube("Clock hand",arm,Vector3.up*length*.5f,new Vector3(.012f,length,.01f),iron);
            }
        }
        private void Table92(Vector3 at,bool main)
        {
            var table=Node("Linen table",hall92,at).transform;
            float radius=main? .77f:.58f;
            var top=StudioRound("Tabletop",table,new Vector3(0,.392f,0),radius*2,.76f,linen92);
            top.GetComponent<Collider>().enabled=true;
            // Hide the support cylinder behind a fluted hem and a flat porcelain-white top.
            var cloth=Node("Hem",table,Vector3.zero).transform;
            var vs=new Vector3[3*81];var tris=new List<int>();var uv=new Vector2[vs.Length];
            for(int j=0;j<3;j++)for(int i=0;i<=80;i++)
            {
                float a=i*Mathf.PI/40,fold=Mathf.Cos(a*16);
                float r=radius+(j==0? .056f+.033f*fold:j==1? .015f:0);
                int k=j*81+i;
                vs[k]=new Vector3(Mathf.Sin(a)*r,j==0? .066f+.025f*fold:j==1? .752f:.773f,Mathf.Cos(a)*r);
                uv[k]=new Vector2(i/16f,j*.5f);
                if(j>0 && i>0) tris.AddRange(new[]{k-82,k-81,k,k-82,k,k-1});
            }
            Mesh drape=new Mesh{name="Pleats",vertices=vs,uv=uv,triangles=tris.ToArray()};
            drape.RecalculateNormals();runtimeAssets.Add(drape);AttachMesh(cloth.gameObject,drape,linen92);
            foreach(int s in new[]{-1,1})
            {
                var chair=Node("Chair",table,new Vector3(0,0,s*(radius+.25f))).transform;
                if(main && s>0)dinnerChair139=chair;
                Solid("Seat",chair,new Vector3(0,.437f,0),new Vector3(.455f,.06f,.44f),darkWood);
                foreach(int u in new[]{-1,1}) foreach(int w in new[]{-1,1})
                    Cube("Leg",chair,new Vector3(.194f*u,.21f,.19f*w),new Vector3(.045f,.424f,.045f),darkWood);
                var backStop=Node("Chair bounds",chair,new Vector3(0,.55f,0)).AddComponent<BoxCollider>();
                backStop.size=new Vector3(.454f,1.1f,.42f);
                Cube("Velvet seat",chair,new Vector3(0,.48f,0),new Vector3(.46f,.058f,.442f),homeClay);
                for(int k=-2;k<=2;k++)
                    Cube("Spindle",chair,new Vector3(k*.101f,.792f,s*.196f),new Vector3(.028f,.649f,.034f),studioDarkTrim);
                Cube("Back",chair,new Vector3(0,1.115f,s*.196f),new Vector3(.48f,.093f,.051f),studioWalnut);
                if(!main)continue;
                var place=Node("Setting",table,new Vector3(s<0?0f:.088f,.774f,s<0 ? -.295f : .38f)).transform;
                if(s<0)place.localRotation=Quaternion.Euler(0,180,0);
                StudioRound("Porcelain",place,Vector3.up*.008f,.286f,.014f,homeChina);
                var rim=Node("Rim",place,new Vector3(0,0,-.092f)).transform;
                SinkSurface(rim,"China",homeChina,new[]{new Vector3(.14f,.01f,.14f),new Vector3(.145f,.03f,.145f),new Vector3(.136f,.031f,.136f),new Vector3(.096f,.015f,.096f)});
                foreach(int hand in new[]{-1,1})
                {
                    float x=hand*(s<0 ? .314f : .198f);
                    Cube("Handle",place,new Vector3(x,.007f,.049f),new Vector3(.016f,.009f,.124f),cutlery92);
                    if(hand==1) Cube("Knife",place,new Vector3(x,.007f,-.062f),new Vector3(.024f,.005f,.108f),cutlery92);
                    else
                    {
                        Cube("Fork",place,new Vector3(x,.007f,-.039f),new Vector3(.032f,.005f,.057f),cutlery92);
                        for(int t=0;t<4;t++) Cube("Tine",place,new Vector3(x+.009f*(t-1.5f),.007f,-.089f),new Vector3(.004f,.005f,.046f),cutlery92);
                    }
                }
            }
            if(!main)return;
            StudioRound("Brass saucer",table,new Vector3(-.41f,.789f,0),.128f,.03f,homeBrass);
            StudioRound("Wax",table,new Vector3(-.41f,.905f,0),.042f,.212f,homeChina);
            flame92=Part92("Flame",table,new Vector3(-.41f,1.035f,0),new Vector3(.021f,.054f,.021f),MakeMaterial(new Color(1,.56f,.16f),0,emission:3));
            candle92=Lamp92("Candle",new Vector3(-.41f,1.07f,0),1.63f,1.1f);
            box92=Cube("H-07",table,new Vector3(.49f,.803f,.059f),new Vector3(.184f,.058f,.093f),homeChina).transform;
            Cube("Red stripe",box92,new Vector3(.32f,.52f,0),new Vector3(.19f,.04f,1),red92);
            var stamp=Sign(table,new Vector3(.46f,.835f,.059f),"H-07",.022f,Color.black);
            stamp.transform.localRotation=Quaternion.Euler(90,180,0);
        }

        private void Woman92()
        {
            DinnerModel99();
            Mesh mesh = LoadDinnerSchim134();
            face92 = Node("Complete Schim head", head92, Vector3.zero);
            Quaternion facing = Quaternion.Euler(0, 180, 0);
            face92.transform.localRotation = facing;
            Bounds human = dinnerHeadFit134;
            // Fit to the real seated woman's skull, not the biggest of
            // all three ratios (which used to produce an oversized bald mask).
            Vector3 scale = new Vector3(.50f,.53f,.52f);
            Vector3 centre = human.size.y > .10f ? human.center : new Vector3(0,.135f,-.008f);
            if(human.size.y>.10f && human.size.x>.08f)
            {
                scale = new Vector3(human.size.x*.88f/mesh.bounds.size.x,
                    human.size.y*1.12f/mesh.bounds.size.y,
                    human.size.z*.99f/mesh.bounds.size.z);
                // Fix the crown at the existing hairline. Elongation is
                // towards the jaw; the scalp stays under the original bun.
                centre.y = human.max.y-.006f - mesh.bounds.size.y*scale.y*.5f;
                centre.z = human.center.z+.003f;
            }
            face92.transform.localScale=scale;
            face92.transform.localPosition=centre-facing*Vector3.Scale(mesh.bounds.center,scale);
            var finish = new Material(shadowSkin.sharedMaterial);
            runtimeAssets.Add(finish);
            finish.SetFloat("_Reveal", 1f);
            finish.SetVector("_ClipPlane", new Vector4(0, 0, 0, 1));
            AttachMesh(face92, mesh, finish);
            face92.SetActive(false);
        }

        private Bounds dinnerHeadFit134;

        private Mesh LoadDinnerSchim134()
        {
            TextAsset asset = Resources.Load<TextAsset>("Dinner136/Face");
            if (asset == null) throw new System.IO.InvalidDataException("Dinner136/Face is missing.");
            using var stream = new System.IO.MemoryStream(asset.bytes, false);
            using var read = new System.IO.BinaryReader(stream);
            if (read.ReadUInt32() != 0x34334853u)
                throw new System.IO.InvalidDataException("Invalid Schim134 head format.");
            int count = read.ReadInt32(), indexCount = read.ReadInt32();
            var vertices = new Vector3[count]; var normals = new Vector3[count]; var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = ReadDinner99(read); normals[i] = ReadDinner99(read);
                uv[i] = new Vector2(read.ReadSingle(), read.ReadSingle());
            }
            var triangles = new int[indexCount];
            for (int i = 0; i < indexCount; i++) triangles[i] = read.ReadInt32();
            if (stream.Position != stream.Length) throw new System.IO.InvalidDataException("Invalid Schim134 head length.");
            var mesh = new Mesh { name = "Schim134: complete closed head",
                indexFormat = count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
                vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.RecalculateBounds(); mesh.RecalculateTangents(); runtimeAssets.Add(mesh);
            return mesh;
        }

        // Original seated poses plus four low, head-first attack poses.
        private SkinnedMeshRenderer seated99;
        private Material[] finishes99;
        private bool[] dinnerKeepHair136;
        private Vector3[] headPath99;
        private Quaternion[] headTurn99;

        private static Vector3 ReadDinner99(System.IO.BinaryReader reader)
            => new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());

        private void DinnerModel99()
        {
            var bytes=Resources.Load<TextAsset>("Dinner99/Seated");
            var shader=Resources.Load<Shader>("Cast96/Customer96");
            if(bytes==null || shader==null) throw new System.IO.InvalidDataException("Missing Dinner99 resources");
            try
            {
                using(var data=new System.IO.BinaryReader(new System.IO.MemoryStream(bytes.bytes,false)))
                {
                    if(data.ReadInt32()!=9901)throw new System.IO.InvalidDataException("Invalid Dinner99 model");
                    int frames=data.ReadInt32(), groups=data.ReadInt32();
                    var uv=new List<Vector2>();var colors=new List<Color32>();
                    var skinVertex134 = new List<bool>();
                    var sections=new int[groups][];
                    finishes99=new Material[groups];
                    dinnerKeepHair136=new bool[groups];
                    for(int i=0;i<groups;i++)
                    {
                        string tex=data.ReadString();int kind=data.ReadByte();
                        dinnerKeepHair136[i]=tex=="Hair_bun_brown";
                        string path=(tex=="Hair_bun_brown"?"Dinner99/":"Cast96/")+tex;
                        var image=Resources.Load<Texture2D>(path);
                        if(image==null)throw new System.IO.InvalidDataException("Missing "+path);
                        var material=new Material(shader){name="Evelyn seated "+tex,mainTexture=image};
                        material.SetFloat("_Kind",kind);
                        runtimeAssets.Add(material);finishes99[i]=material;
                        int first=uv.Count, count=data.ReadInt32(), length=data.ReadInt32();
                        for(int v=0;v<count;v++)
                        {
                            uv.Add(new Vector2(data.ReadSingle(),data.ReadSingle()));
                            colors.Add(new Color32(data.ReadByte(),data.ReadByte(),0,255));
                            skinVertex134.Add(kind == 0);
                        }
                        var indices=sections[i]=new int[length];
                        for(int j=0;j<length;j++)indices[j]=first+data.ReadInt32();
                    }
                    int n=uv.Count;
                    var rest=new Vector3[n];var normal=new Vector3[n];
                    var delta=new Vector3[n];var direction=new Vector3[n];
                    var mesh=new Mesh{name="Evelyn seated 99",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                    runtimeAssets.Add(mesh);
                    headPath99=new Vector3[frames];headTurn99=new Quaternion[frames];
                    bool foundFit134 = false;
                    dinnerHeadFit134 = new Bounds();
                    for(int i=0;i<frames;i++)
                    {
                        headPath99[i]=ReadDinner99(data);
                        headTurn99[i]=Quaternion.LookRotation(ReadDinner99(data),ReadDinner99(data));
                        for(int v=0;v<n;v++)
                        {
                            Vector3 position = ReadDinner99(data);
                            delta[v]=position-rest[v];
                            direction[v]=ReadDinner99(data)-normal[v];
                            if (i == 4 && skinVertex134[v] && colors[v].r >= 128)
                            {
                                Vector3 local = Quaternion.Inverse(headTurn99[i]) * (position - headPath99[i]);
                                if (!foundFit134) { dinnerHeadFit134 = new Bounds(local, Vector3.zero); foundFit134 = true; }
                                else dinnerHeadFit134.Encapsulate(local);
                            }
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
                        else mesh.AddBlendShapeFrame("Look up",100f*i/(frames-1),delta,direction,null);
                    }
                    var holder=Node("Evelyn at dinner",hall92,Vector3.zero);
                    seated99=holder.AddComponent<SkinnedMeshRenderer>();
                    seated99.sharedMesh=mesh;seated99.sharedMaterials=finishes99;
                    seated99.bones=new[]{hall92};seated99.rootBone=hall92;
                    seated99.localBounds=new Bounds(new Vector3(0,1.16f,-.10f),new Vector3(1.7f,2.6f,3.5f));
                    seated99.updateWhenOffscreen=true;
                    head92=Node("Dinner head anchor",hall92,Vector3.zero).transform;
                    Pose92(0f);
                }
            }
            finally { Resources.UnloadAsset(bytes); }
        }
        private void Pose92(float lift) => PoseDinnerFrame140(Mathf.Clamp01(lift)*4f);
        private void PoseDinnerFrame140(float frame)
        {
            frame=Mathf.Clamp(frame,0f,headPath99.Length-1);
            seated99.SetBlendShapeWeight(0,frame*100f/(headPath99.Length-1));
            int i=Mathf.Min(Mathf.FloorToInt(frame),headPath99.Length-2);
            head92.localPosition=Vector3.Lerp(headPath99[i],headPath99[i+1],frame-i);
            head92.localRotation=Quaternion.Slerp(headTurn99[i],headTurn99[i+1],frame-i);
            bool reveal=dream92==3 && scared92;
            for(int materialIndex=0;materialIndex<finishes99.Length;materialIndex++)
                finishes99[materialIndex].SetFloat("_Visible",reveal&&!dinnerKeepHair136[materialIndex]?0f:1f);
        }
    }
}
