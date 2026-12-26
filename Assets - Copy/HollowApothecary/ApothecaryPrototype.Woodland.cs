using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 WasteSite=new Vector3(3,.05f,57);
        private static readonly Vector3 TankBay=new Vector3(-10.35f,-.01f-DockDrop,-3.78f);
        private static Vector3 Flat65(Vector3 p) => new Vector3(p.x,0,p.z);
        private static float Ground65(Vector3 p) => InWestYard(p)?YardHeight(p.z):p.z>=12.91f?.05f:-.01f;
        private static Vector3 TrailPoint(float x,float z) => new Vector3(x,.059f,z);
        private static readonly Vector3[][] Trails65={
            new[]{TrailPoint(-10.35f,12.86f),TrailPoint(-10.35f,20),TrailPoint(-6,29),TrailPoint(-7,37),TrailPoint(1,48),TrailPoint(3,57)},
            new[]{TrailPoint(9.9f,12.86f),TrailPoint(9.9f,19),TrailPoint(16,28),TrailPoint(15,39),TrailPoint(9,49),TrailPoint(3,57)},
            new[]{TrailPoint(-10.35f,20),TrailPoint(-23,26),TrailPoint(-32,40),TrailPoint(-24,56),TrailPoint(-12,60),TrailPoint(3,57)},
            new[]{TrailPoint(-7,37),TrailPoint(4,33),TrailPoint(16,28)},
            new[]{TrailPoint(15,39),TrailPoint(28,38),TrailPoint(37,54),TrailPoint(28,74),TrailPoint(12,75),TrailPoint(3,57)},
            new[]{TrailPoint(-24,56),TrailPoint(-34,76),TrailPoint(-12,93),TrailPoint(10,95),TrailPoint(12,75)},
            new[]{TrailPoint(-12,60),TrailPoint(-13,70),TrailPoint(-6,78),TrailPoint(12,75)}
        };

        private static float TrailDistance(Vector3 p)
        {
            float best=99999;
            foreach(var path in Trails65)
            for(int i=1;i<path.Length;i++)
            {
                Vector3 v=Flat65(path[i]-path[i-1]), w=Flat65(p-path[i-1]);
                best=Mathf.Min(best,(w-v*Mathf.Clamp01(Vector3.Dot(w,v)/v.sqrMagnitude)).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        private void WoodlandTrail(Vector3[] route,Material mud,int index)
        {
            var points=new List<Vector3>(); var uv=new List<Vector2>(); var tris=new List<int>();
            float length=0;
            for(int i=0;i<route.Length;i++)
            {
                Vector3 incoming=i==0?route[1]-route[0]:route[i]-route[i-1];
                Vector3 outgoing=i+1<route.Length?route[i+1]-route[i]:incoming;
                Vector3 tangent=(incoming.normalized+outgoing.normalized).normalized;
                Vector3 across=Vector3.Cross(Vector3.up,tangent)*(index<2?1.63f:1.32f);
                Vector3 p=route[i]+Vector3.up*(index*.0017f);
                if(Flat65(p-WasteSite).sqrMagnitude<.01f)p-=Flat65(incoming).normalized*4.55f;
                if(i>0) length+=incoming.magnitude;
                points.Add(p-across); points.Add(p+across);
                uv.Add(new Vector2(0,length*.34f)); uv.Add(new Vector2(1,length*.34f));
                if(i==0) continue;
                int a=i*2;
                tris.AddRange(new[]{a-2,a,a-1,a-1,a,a+1});
            }
            Mesh m=new Mesh {name="Rutted woodland track"};
            m.SetVertices(points); m.SetUVs(0,uv); m.SetTriangles(tris,0); m.RecalculateNormals();
            runtimeAssets.Add(m);
            GameObject go=Node(m.name,room.transform,Vector3.zero);
            go.AddComponent<MeshFilter>().sharedMesh=m;
            go.AddComponent<MeshRenderer>().sharedMaterial=mud;
        }

        private readonly Dictionary<string,Material> finishes109=new Dictionary<string,Material>();
        private readonly Dictionary<string,Mesh> meshes109=new Dictionary<string,Mesh>();
        private readonly Dictionary<string,Material[]> slots109=new Dictionary<string,Material[]>();
        private Material Finish109(string key){
            if(finishes109.TryGetValue(key,out var found))return found;
            Material m;
            if(key=="Red" || key=="Glow"){
                m=MakeMaterial(key=="Red"?new Color(1,.044f,.009f):new Color(1,.55f,.21f),.44f,emission:key=="Red"?1.55f:.86f);
            }else{
                var tex=Resources.Load<Texture2D>("Woods109/"+key);
                if(tex==null)throw new System.IO.InvalidDataException("Missing Woods109/"+key);
                bool metal=key=="Enamel"||key=="Oxide"||key=="Tar";
                if(key=="Grass" || key=="Fern" || key=="Leaf" || key=="Copper" || key=="Ash"){
                    // Real closed leaf geometry uses the regular game light pipeline.
                    // All foliage receives the same standard forward/deferred lighting.
                    var shader=Resources.Load<Shader>("WoodlandFoliage121");
                    m=new Material(shader!=null && shader.isSupported?shader:roomShader77){color=Color.white,mainTexture=tex};
                    runtimeAssets.Add(m);
                }else{
                    m=MakeMaterial(Color.white,key=="Silt"?.58f:metal?.36f:.24f,tex,metal?.29f:0f);
                    if(metal || key=="Beech" || key=="Silt"){
                        var relief=Resources.Load<Texture2D>("Woods109/"+key+"N");
                        if(relief!=null){m.SetTexture("_BumpMap",relief);m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.72f);}
                    }
                }
            }
            finishes109.Add(key,m);return m;
        }
        private Mesh Read109(string key){
            if(meshes109.TryGetValue(key,out var cached))return cached;
            var blob=Resources.Load<TextAsset>("Woods109/"+key);
            if(blob==null)throw new System.IO.InvalidDataException("Missing Woods109/"+key);
            using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(blob.bytes,false))){
                if(r.ReadInt32()!=109)throw new System.IO.InvalidDataException(key);
                int count=r.ReadInt32();
                var verts=new List<Vector3>();var uv=new List<Vector2>();var faces=new int[count][];
                var slots=new Material[count];
                for(int s=0;s<count;s++){
                    string finish=r.ReadString();
                    slots[s]=Finish109(finish);
                    int n=r.ReadInt32(),len=r.ReadInt32(),offset=verts.Count;
                    for(int i=0;i<n;i++){
                        float x=r.ReadSingle(),z=r.ReadSingle(),y=r.ReadSingle();
                        verts.Add(new Vector3(x,y,z));uv.Add(new Vector2(r.ReadSingle(),r.ReadSingle()));
                    }
                    var tris=new int[len];
                    for(int i=0;i<len;i+=3){
                        tris[i]=offset+r.ReadInt32();tris[i+2]=offset+r.ReadInt32();tris[i+1]=offset+r.ReadInt32();
                    }
                    // Older canopy assets use 9-vertex curved leaf fans. Close them with
                    // a second raised centre to give each leaf a true underside. The batch
                    // adds only one vertex per leaf, keeping the large forest lightweight.
                    if(finish=="Leaf" && n%9==0 && len==n/9*24)
                    {
                        var solid=new List<int>(len*2);
                        solid.AddRange(tris);
                        for(int leaf=0;leaf<n;leaf+=9)
                        {
                            int first=offset+leaf,centre=first+8;
                            Vector3 middle=Vector3.zero;
                            for(int j=0;j<8;j++)middle+=verts[first+j];
                            middle/=8f;
                            Vector3 normal=Vector3.Cross(verts[first+1]-verts[centre],
                                verts[first]-verts[centre]).normalized;
                            if(normal.sqrMagnitude<.01f)normal=Vector3.up;
                            float leafLength=Vector3.Distance(verts[first],verts[first+4]);
                            float raise=Mathf.Max(leafLength*.025f,Vector3.Dot(verts[centre]-middle,normal));
                            verts[centre]=middle+normal*raise;
                            int underside=verts.Count;
                            verts.Add(middle-normal*Mathf.Max(.002f,leafLength*.022f));
                            uv.Add(uv[centre]);
                            for(int j=0;j<8;j++)solid.AddRange(new[]{underside,first+j,first+(j+1)%8});
                        }
                        faces[s]=solid.ToArray();
                    }else faces[s]=tris;
                }
                // Changing indexFormat resets Unity's subMeshCount and clears indices.
                // Set it first, then allocate every material slot before writing triangles.
                var mesh=new Mesh{name=key,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.SetVertices(verts);mesh.SetUVs(0,uv);
                mesh.subMeshCount=count;
                for(int i=0;i<count;i++)
                {
                    mesh.SetTriangles(faces[i],i,false);
                    if(mesh.GetIndexCount(i)!=(uint)faces[i].Length)
                        throw new System.IO.InvalidDataException("Woods109/"+key+": incomplete submesh "+i);
                }
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                runtimeAssets.Add(mesh);meshes109.Add(key,mesh);slots109.Add(key,slots);
                return mesh;
            }
        }
        private GameObject Place109(string key,Transform parent,Vector3 position){
            GameObject go=Node(key,parent,position);go.layer=ExteriorLayer;
            go.AddComponent<MeshFilter>().sharedMesh=Read109(key);
            go.AddComponent<MeshRenderer>().sharedMaterials=slots109[key];
            return go;
        }
        private void Cluster109(string key,List<CombineInstance> batch){
            if(batch.Count==0)return;
            var mesh=new Mesh{name=key,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(batch.ToArray(),true,true);runtimeAssets.Add(mesh);
            var obj=Node(key,room.transform,Vector3.zero);obj.layer=ExteriorLayer;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=Finish109(key=="Tuft"?"Grass":"Fern");
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        private readonly Dictionary<string,ForestMesh[]> trees115=new Dictionary<string,ForestMesh[]>();

        private ForestMesh[] TreeParts115(string key)
        {
            if(trees115.TryGetValue(key,out var cached))return cached;
            Mesh model=Read109(key);
            Vector3[] vertices=model.vertices;
            Vector2[] uv=model.uv;
            var parts=new ForestMesh[2];
            for(int sub=0;sub<2;sub++)
            {
                var part=parts[sub]=new ForestMesh();
                int[] indices=model.GetTriangles(sub);
                int lo=int.MaxValue,hi=0;
                foreach(int index in indices){lo=Mathf.Min(lo,index);hi=Mathf.Max(hi,index);}
                if(indices.Length==0)continue;
                for(int index=lo;index<=hi;index++){part.Points.Add(vertices[index]);part.Uv.Add(uv[index]);}
                foreach(int index in indices)part.Indices.Add(index-lo);
            }
            trees115.Add(key,parts);
            return parts;
        }

        private void AppendTree115(string key,ForestMesh wood,ForestMesh leaves,Vector3 position,float h,float yaw)
        {
            ForestMesh[] parts=TreeParts115(key);
            float scale=h/9f;
            Matrix4x4 transform=Matrix4x4.TRS(position,Quaternion.Euler(0,yaw,0),Vector3.one*scale);
            for(int sub=0;sub<2;sub++)
            {
                ForestMesh target=sub==0?wood:leaves,part=parts[sub];
                int offset=target.Points.Count;
                foreach(Vector3 point in part.Points)target.Points.Add(transform.MultiplyPoint3x4(point));
                target.Uv.AddRange(part.Uv);
                foreach(int index in part.Indices)target.Indices.Add(offset+index);
            }
        }

        // Retain the old random stream for position, obstacle and foliage placement.
        // Old broadleaf: 2+5+10*(3+4*(1+12*8)) draws. Old ash: 7*(2+17*8).
        private void AppendBeech115(ForestMesh wood,ForestMesh leaves,System.Random placement,Vector3 position,float h)
        {
            float yaw=Between(placement,0,360);
            int variant=Mathf.Min(2,(int)(placement.NextDouble()*3));
            for(int i=2;i<3917;i++)placement.NextDouble();
            AppendTree115(variant==0?"Tree115A":variant==1?"Tree115B":"Tree115C",wood,leaves,position,h,yaw);
        }

        private void AppendAsh115(ForestMesh wood,ForestMesh leaves,System.Random placement,Vector3 position,float h)
        {
            float yaw=Between(placement,0,360);
            for(int i=1;i<966;i++)placement.NextDouble();
            AppendTree115("Tree115Ash",wood,leaves,position,h,yaw);
        }

        private void Understory109(int sx,int sz,Material bark,Material leaf){
            var rnd=new System.Random(19074+sx*221+sz*31);
            var tuft=new List<CombineInstance>();var ferns=new List<CombineInstance>();
            var copper=new ForestMesh();var gold=new ForestMesh();
            var wood109=new ForestMesh();var buds=new ForestMesh();
            Mesh patch=PlantModel121(false),plant=PlantModel121(true);
            for(int i=0;i<850;i++){
                float x=-50+sx*20+Between(rnd,0,20),z=13+sz*20+Between(rnd,0,20);
                var p=new Vector3(x,.05f,z);float range=Flat65(p-WasteSite).magnitude;
                if(range<2.88f)continue;
                float path=TrailDistance(p);
                if(i<14 && range>8.6f && path>2.42f && z>16){
                    float h=Between(rnd,4.2f,8.7f);
                    AppendAsh115(wood109,buds,rnd,p,h);
                    var trunk=Node("Young ash",room.transform,p).AddComponent<CapsuleCollider>();
                    trunk.height=3;trunk.radius=.116f;trunk.center=Vector3.up*1.5f;
                }
                if(i<216 && path>1.52f && Mathf.Abs(x-Rail108.x)+Mathf.Abs(z-Rail108.z)>1.24f){
                    bool fern=i%10==0 && range>4;
                    float size=Between(rnd,.53f,1.48f)*(path<2.2f?.68f:1f);
                    (fern?ferns:tuft).Add(new CombineInstance{mesh=fern?plant:patch,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,Between(rnd,0,360),0),Vector3.one*size)});
                }
                if(path>2.6f && i%4!=0)continue;
                for(int j=0;j<4;j++){
                    Vector3 start=p+Direction(j*2.39f)*Between(rnd,0,.24f);
                    start.y+=path<1.85f?.037f:.016f;
                    Vector3 tip=start+Direction(Between(rnd,0,6.28f))*Between(rnd,.072f,.185f)+Vector3.up*Between(rnd,0,.018f);
                    Leaf(j==2?gold:copper,start,tip,Between(rnd,.024f,.056f),Vector3.up);
                }
            }
            Cluster109("Tuft",tuft);Cluster109("FernPlant",ferns);
            if(wood109.Points.Count>0)DrawForestMesh("Ash stand",wood109,bark,false);
            if(buds.Points.Count>0)DrawForestMesh("Low branches",buds,leaf,true);
            if(copper.Points.Count>0)DrawForestMesh("Fallen oak",copper,Finish109("Copper"),true);
            if(gold.Points.Count>0)DrawForestMesh("Fallen ash",gold,Finish109("Ash"),true);
        }
        private void TrailLamp(Vector3 p,bool amber){
            if(p.z<12.91f){
                var mount=Node("Wall lamp bracket",room.transform,p).transform;
                Cube("Oxide crook",mount,new Vector3(-.12f,2.1f,0),new Vector3(.69f,.05f,.05f),Finish109("Oxide"));
                Shape("Service light",PrimitiveType.Cylinder,mount,Vector3.up*1.87f,new Vector3(.19f,.20f,.19f),Finish109("Glow"));
                for(int j=0;j<2;j++)Shape("Cap",PrimitiveType.Cylinder,mount,Vector3.up*(1.68f+j*.39f),new Vector3(.27f,.034f,.27f),Finish109("Tar"));
            }else{
                Vector3 dir=amber?(p.x<0?Vector3.right:Vector3.left):Flat65(WasteSite-p).normalized;
                int variant=Mathf.Abs(Mathf.RoundToInt(p.x*11f+p.z*7f))%3;
                var tree=Place109(variant==0?"Lantern":variant==1?"Lantern115B":"Lantern115C",room.transform,p);
                tree.transform.rotation=Quaternion.Euler(0,-Mathf.Atan2(dir.z,dir.x)*Mathf.Rad2Deg,0);
                var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.22f;trunk.height=3.7f;trunk.center=Vector3.up*1.85f;
                p+=dir*.92f;
            }
            Light lamp=PutLight("Caged lantern",LightType.Point,p+Vector3.up*(p.z<12.91f?1.83f:2.13f),new Color(1,.59f,.26f),1.16f,6.65f);
            lamp.cullingMask=1<<ExteriorLayer;
        }

        private void BuildCollectionForest(Material bark,Material leaf,Material soil)
        {
            bark=Finish109("Beech");leaf=Finish109("Leaf");soil=Finish109("Humus");
            Material mud=Finish109("Track");
            for(int i=0;i<Trails65.Length;i++) WoodlandTrail(Trails65[i],mud,i);
            var rnd=new System.Random(61199);
            Material stone=Finish109("Stone");
            for(int sx=0;sx<5;sx++) for(int sz=0;sz<5;sz++)
            {
                Understory109(sx,sz,bark,leaf);
                var trunks=new ForestMesh(); var foliage=new ForestMesh();
                for(int i=0;i<20;i++)
                {
                    float x=-50+sx*20+(i%5)*4+Between(rnd,.65f,3.35f);
                    float z=13+sz*20+(i/5)*5+Between(rnd,1f,4f);
                    Vector3 p=TrailPoint(x,z);
                    float path=TrailDistance(p);
                    float range=Flat65(p-WasteSite).magnitude;
                    if(path<2.85f || range<10 || (x>6 && x<13 && z<19)) continue;
                    float h=Between(rnd,5.9f,11.3f);
                    if(i%7==3)
                    {
                        Vector3 size=new Vector3(1.7f,Between(rnd,1.1f,2.3f),1.3f);
                        var rock=Shape("Mossy outcrop",PrimitiveType.Sphere,room.transform,p,size,stone);
                        rock.transform.rotation=Quaternion.Euler(12,37*i,14);
                        rock.AddComponent<BoxCollider>().size=new Vector3(.75f,.88f,.76f);
                        continue;
                    }
                    if(i%8==4 && path>4.5f)
                    {
                        Vector3 heading=Direction(Between(rnd,0,6.28f));
                        Vector3 centre=p+Vector3.up*.29f;
                        Branch(trunks,centre-heading*1.85f,centre+heading*1.85f,.37f,.26f);
                        var log=Node("Windfall",room.transform,centre);
                        log.transform.rotation=Quaternion.LookRotation(heading);
                        log.AddComponent<BoxCollider>().size=new Vector3(.56f,.59f,3.66f);
                        continue;
                    }
                    AppendBeech115(trunks,foliage,rnd,p,h);
                    var trunk=Node("Beech trunk",room.transform,p).AddComponent<CapsuleCollider>();
                    trunk.radius=.034f*h; trunk.height=3.6f; trunk.center=Vector3.up*1.8f;
                    if(i%2==0 && path>3.6f) GrowBramble(trunks,foliage,rnd,p+Vector3.right*.45f,Between(rnd,.48f,1.16f));
                }
                if(trunks.Points.Count>0) DrawForestMesh("Beech grove",trunks,bark,false);
                if(foliage.Points.Count>0) DrawForestMesh("Wet woodland canopy",foliage,leaf,true);
            }
            BuildWoodsGates();
            // Every solid edge has visible timber. Leave two wide, aligned gates to the street.
            for(int side=-1;side<=1;side+=2)
                ForestRail(new Vector3(50*side,0,13),new Vector3(50*side,0,113));
            ForestRail(new Vector3(-50,0,113),new Vector3(50,0,113));
            ForestRail(new Vector3(-50,0,13),new Vector3(-13,0,13));
            ForestRail(new Vector3(-7.7f,0,13),new Vector3(7.25f,0,13));
            ForestRail(new Vector3(12.55f,0,13),new Vector3(50,0,13));
            foreach(Vector3 p in new[]{TrailPoint(-12.42f,14),TrailPoint(-8.63f,28),TrailPoint(-9.24f,37),
                TrailPoint(-1.38f,48),TrailPoint(12,15),TrailPoint(18.14f,29),TrailPoint(17,41),TrailPoint(11.25f,49)}) TrailLamp(p,true);
            TrailLamp(WasteSite+new Vector3(-3.81f,0,-2.2f),false);
            TrailLamp(WasteSite+new Vector3(4.35f,0,.8f),false);
            Pit108(soil);
            Transform sign=Node("Collection marker",room.transform,WasteSite+new Vector3(1.45f,0,4.14f)).transform;
            Solid("Marker post",sign,Vector3.up*.79f,new Vector3(.15f,1.58f,.15f),Finish109("Oxide"));
            Solid("Marker board",sign,Vector3.up*1.48f,new Vector3(2.8f,.52f,.09f),Finish109("Tar"));
            Sign(sign,new Vector3(0,1.48f,-.051f),"BIOLOGICAL WASTE DISPOSAL",.039f,Cream);
        }

        private const float RailX124=-1.60f;
        private static Vector3 Rail108 => WasteSite+new Vector3(RailX124,.04f,-2.62f);
        private static Vector3 Drop108 => WasteSite+new Vector3(RailX124,.04f,-.46f);
        private static Vector3 Exit108 => WasteSite+new Vector3(RailX124,.04f,2.88f);
        private static Vector3 Lever108 => WasteSite+new Vector3(-2.72f,0,-2.55f);
        private bool dock108,used108;
        private Transform handle108;
        private Light work108;
        private GameObject stain108;
        private readonly Transform[] doors108=new Transform[2],chunks108=new Transform[34],flies108=new Transform[12];
        private bool CanRelease108 => Flat65(controller.transform.position-Lever108).magnitude<1.78f &&
            Vector3.Dot(roomCamera.transform.forward,(Lever108+Vector3.up*1.05f-roomCamera.transform.position).normalized)>.76f;
        private static Vector3[] basin109;
        private static float Earth108(Vector3 p){
            float x=p.x-WasteSite.x,z=p.z-WasteSite.z;
            if(basin109==null || x<=-2.8f || x>=3.8f || Mathf.Abs(z)>=2.8f)return Ground65(p);
            float u=(x+2.8f)*(96f/6.6f),v=(z+2.8f)*(96f/5.6f);
            int i=Mathf.Clamp((int)u,0,95),j=Mathf.Clamp((int)v,0,95),a=j*97+i;
            u-=i;v-=j;
            // Match the exact diagonal of the collision mesh, even at the irregular rim.
            float y=u+v<=1f?basin109[a].y*(1-u-v)+basin109[a+1].y*u+basin109[a+97].y*v:
                basin109[a+98].y*(u+v-1)+basin109[a+1].y*(1-v)+basin109[a+97].y*(1-u);
            return WasteSite.y+y;
        }
        private void Soil109(float left,float right,float south,float north,Material soil){
            var obj=Solid("Forest earth",new Vector3((left+right)*.5f,-.05f,(south+north)*.5f),new Vector3(right-left,.20f,north-south),soil);
            obj.GetComponent<MeshRenderer>().enabled=false;
            var ground=new ForestMesh();
            foreach(Vector3 p in new[]{new Vector3(left,.05f,south),new Vector3(left,.05f,north),
                new Vector3(right,.05f,north),new Vector3(right,.05f,south)}){
                ground.Points.Add(p);ground.Uv.Add(new Vector2(p.x,p.z)*.32f);
            }
            ground.Indices.AddRange(new[]{0,1,2,0,2,3});
            DrawForestMesh("Leaf litter",ground,soil,false);
        }
        private void Pit108(Material soil){
            Soil109(-50.5f,50.5f,12.91f,54.2f,soil);
            Soil109(-50.5f,50.5f,59.8f,113.09f,soil);
            Soil109(-50.5f,.2f,54.2f,59.8f,soil);
            Soil109(6.8f,50.5f,54.2f,59.8f,soil);
            var pit=Node("Disposal 03",room.transform,WasteSite).transform;
            var basin=Place109("Basin125",pit,Vector3.zero);
            basin109=Read109("Basin125").vertices;
            basin.AddComponent<MeshCollider>().sharedMesh=Read109("Basin125");
            Place109("Gantry125",pit,Vector3.zero);
            var dirt=Finish109("Silt");
            var rust=Finish109("Oxide");
            var red=MakeMaterial(new Color32(206,39,14,255),.39f,Finish109("Enamel").mainTexture,emission:.17f);
            var gore=MakeMaterial(new Color32(151,38,27,255),.62f,Finish109("Silt").mainTexture);
            var edge109=new ForestMesh();var rand109=new System.Random(937);
            for(int j=0;j<390;j++){
                float angle=Between(rand109,0,6.283185f);
                Vector3 p=WasteSite+Direction(angle)*Between(rand109,2.24f,3.54f);
                if(Mathf.Abs(p.x-Rail108.x)<.61f)continue;
                Vector3 q=p+Direction(1.7f*j)*Between(rand109,.066f,.17f);
                p.y=Earth108(p)+.019f; q.y=Earth108(q)+.019f;
                Leaf(edge109,p,q,Between(rand109,.018f,.047f),Vector3.up);
            }
            DrawForestMesh("Leaves on the rim",edge109,Finish109("Copper"),true);
            var panel=Node("Gate release",pit,Lever108-WasteSite).transform;
            Sign(panel,new Vector3(0,1.19f,-.16f),"RELEASE",.030f,Cream);
            handle108=Node("Hopper latch",panel,new Vector3(0,1,-.182f)).transform;
            Cube("Lever",handle108,new Vector3(0,.044f,-.09f),new Vector3(.034f,.036f,.205f),rust).transform.localRotation=Quaternion.Euler(25,0,0);
            Cube("Grip",handle108,new Vector3(0,.085f,-.185f),new Vector3(.25f,.073f,.074f),red);
            foreach(int side in new[]{-1,1})
                Cube("Grip cap",handle108,new Vector3(side*.122f,.085f,-.185f),new Vector3(.018f,.079f,.08f),rust);
            work108=PutLight("Disposal flood",LightType.Point,WasteSite+new Vector3(-2.90f,2.72f,-1.76f),new Color(1,.76f,.48f),1.85f,7f);
            work108.cullingMask=1<<ExteriorLayer;
            stain108=Node("Old remains",pit,Vector3.zero);
            for(int j=0;j<34;j++){
                float a=j*2.4f,r=.15f+.89f*(j%11)/11f;
                Vector3 p=new Vector3(.95f+r*Mathf.Cos(a),-.753f,-.20f+r*Mathf.Sin(a));
                p.y=Earth108(WasteSite+p)-WasteSite.y+.002f;
                Transform parent=j<6?pit:stain108.transform;
                Shape("Residue",PrimitiveType.Sphere,parent,p,new Vector3(.19f+.078f*(j%4),j<6?.012f:.02f+.019f*(j%5),.19f+.11f*Mathf.Sin(j*7)),j%6==4?dirt:gore);
                chunks108[j]=Shape("Dropping mass",PrimitiveType.Sphere,pit,Vector3.zero,Vector3.one,gore).transform;
                chunks108[j].gameObject.SetActive(false);
            }
            for(int i=0;i<flies108.Length;i++)flies108[i]=Cube("Fly",pit,Vector3.zero,new Vector3(.013f,.009f,.018f),rubber).transform;
            stain108.SetActive(false);
            BuildWave108(dirt,soil);
            foreach(var tr in pit.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=ExteriorLayer;
            foreach(var tr in wave108.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=ExteriorLayer;
        }
        private void TickPit108()
        {
            if(work108==null)return;
            float t=Time.time;
            bool near=Flat65(controller.transform.position-WasteSite).sqrMagnitude<225;
            work108.enabled=near;
            if(!near && !dock108)return;
            work108.intensity=Mathf.Sin(t*13f)+Mathf.Sin(t*23f)>1.88f?.56f:2.74f;
            for(int j=0;j<flies108.Length;j++){
                float u=t*(1.9f+j*.14f)+j*2.4f;
                flies108[j].localPosition=new Vector3(.84f*Mathf.Sin(u),-.12f+.32f*Mathf.Cos(2*u),.76f*Mathf.Cos(u*.81f));
            }
            if(dock108){
                var old=wasteTank.position;
                wasteTank.position=Vector3.MoveTowards(old,Drop108,Time.deltaTime*1.6f);
                wasteTank.rotation=Quaternion.RotateTowards(wasteTank.rotation,Quaternion.identity,Time.deltaTime*220);
                foreach(var tyre in tankTyres)tyre.Rotate(Vector3.right,(old-wasteTank.position).magnitude*530f,Space.Self);
            }
        }
        private void ResetPit108(){
            dock108=false;
            if(handle108!=null)handle108.localRotation=Quaternion.identity;
            foreach(var part in doors108)if(part!=null)part.localRotation=Quaternion.identity;
            foreach(var part in chunks108)if(part!=null)part.gameObject.SetActive(false);
            StopWave108();
        }
        private void Dock108(){
            rollingTank=false; dock108=true; wheelSpeed69=0; tankCollider.enabled=true;
            Say("Rail locked. Pull the red release lever on the left.",2.6f);
        }

        private void ForestRail(Vector3 a,Vector3 b)
        {
            Vector3 line=b-a;
            var rail=Node("Forest boundary",room.transform,(a+b)*.5f);
            rail.transform.rotation=Quaternion.LookRotation(line);
            int steps=Mathf.CeilToInt(line.magnitude/3.15f);
            float length=line.magnitude;
            for(int i=0;i<=steps;i++)
            {
                float z=(i/(float)steps-.5f)*length;
                Timber121("Weathered fence post",rail.transform,new Vector3(0,.84f,z),
                    new Vector3(.16f,1.73f,.16f),.012f,i);
                if(i==steps)continue;
                float next=((i+1)/(float)steps-.5f)*length;
                foreach(float y in new[]{.38f,.94f,1.44f})
                    Timber121("Weathered horizontal timber",rail.transform,new Vector3(0,y,(z+next)*.5f),
                        new Vector3(.13f,.21f,next-z-.018f),.009f,i+(int)(y*13));
            }
            BatchStaticDecor121(rail.transform,"Batched aged fence timber");
            BoxCollider c=rail.AddComponent<BoxCollider>();
            c.center=Vector3.up*.85f; c.size=new Vector3(.16f,1.7f,line.magnitude);
        }

        // A small flow field over the exterior only. The player is already on Ignore Raycast.
        private const int BlubGrid=167, BlubRows=198, BlubCells=BlubGrid*BlubRows;
        private const float BlubCell=.6f;
        private bool[] blubOpen;
        private int mappedBlubCells;
        private int[] blubNext, blubQueue;
        private float nextBlubRoute;
        private static Vector3 BlubCellAt(int n) => new Vector3((n%BlubGrid-83)*BlubCell,0,n/BlubGrid*BlubCell-5);
        private static bool BlubGround(Vector3 p) => p.z>=13 ? Mathf.Abs(p.x)<49.55f && p.z<112.5f :
            p.z>=5.16f ? Mathf.Abs(p.x)<16.73f :
            (p.x>5.02f && p.x<6.74f && p.z>-4.55f || p.x< -9.32f && p.x> -11.53f && p.z> -4.65f);
        private static bool ClearForestRail(Vector3 p)
        {
            if(p.z>111.12f || Mathf.Abs(p.x)>48.12f) return false;
            if(Mathf.Abs(p.z-13f)>1.94f) return true;
            return Mathf.Abs(p.x-GateCentres[0])<.80f || Mathf.Abs(p.x-GateCentres[1])<.80f;
        }

        // The player and trolley may use the rails, but the huge creature cannot
        // fit between/over them. Reserve the actual track footprint plus body radius.
        private static bool ClearDisposalTrack124(Vector3 p,Vector3 q)
        {
            // Sleeper width 1.11 m, track half-length 3.38 m; leave room for the adult's
            // approximately 1.95 m radius, plus room for limb motion. A segment/AABB slab test
            // prevents diagonal lunge or pathfinding shortcuts through the rails.
            return ClearDisposalSpan124(p,q,2.25f);
        }
        private static bool ClearDisposalSpan124(Vector3 p,Vector3 q,float margin)
        {
            Vector3 a=Flat65(p-WasteSite), d=Flat65(q-p);
            float enter=0f,leave=1f;
            return !TrackSlab124(a.x,d.x,RailX124-.555f-margin,RailX124+.555f+margin,ref enter,ref leave)
                || !TrackSlab124(a.z,d.z,-3.38f-margin,3.38f+margin,ref enter,ref leave);
        }
        private static bool TrackSlab124(float origin,float delta,float min,float max,ref float enter,ref float leave)
        {
            if(Mathf.Abs(delta)<.00001f)return origin>=min && origin<=max;
            float a=(min-origin)/delta,b=(max-origin)/delta;
            if(a>b){float swap=a;a=b;b=swap;}
            enter=Mathf.Max(enter,a);leave=Mathf.Min(leave,b);
            return enter<=leave;
        }
        private static bool BlubFree(Vector3 p) => BlubGround(p) && ClearForestRail(p) &&
            ClearDisposalTrack124(p,p) &&
            !Physics.CheckSphere(Flat65(p)+Vector3.up*.56f,.44f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        private static bool BlubLine(Vector3 p,Vector3 q,float clearance=.425f)
        {
            if(!ClearDisposalTrack124(p,q))return false;
            Vector3 d=Flat65(q-p);
            if(d.sqrMagnitude<.0001f) return true;
            if(Mathf.Min(p.z,q.z)<15f && Mathf.Max(p.z,q.z)>11f)
            {
                // Both ends of the segment that passes through the rail band must use the same gap.
                float lo=Mathf.Max(11.061f,Mathf.Min(p.z,q.z)), hi=Mathf.Min(14.939f,Mathf.Max(p.z,q.z));
                if(lo<=hi)
                {
                    Vector3 a=Vector3.Lerp(p,q,Mathf.InverseLerp(p.z,q.z,lo));
                    Vector3 b=Vector3.Lerp(p,q,Mathf.InverseLerp(p.z,q.z,hi));
                    if(!ClearForestRail(a) || !ClearForestRail(b) || Mathf.Abs(a.x-b.x)>1.61f) return false;
                }
            }
            return !Physics.SphereCast(Flat65(p)+Vector3.up*.56f,clearance,d.normalized,out _,d.magnitude,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        private int BlubNearest(Vector3 p,bool routed)
        {
            int x=Mathf.Clamp(Mathf.RoundToInt(p.x/BlubCell)+83,0,BlubGrid-1);
            int z=Mathf.Clamp(Mathf.RoundToInt((p.z+5)/BlubCell),0,BlubRows-1);
            float best=float.MaxValue; int index=-1;
            for(int j=Mathf.Max(0,z-4);j<=Mathf.Min(z+4,BlubRows-1);j++)
            for(int i=Mathf.Max(0,x-4);i<=Mathf.Min(x+4,BlubGrid-1);i++)
            {
                int n=j*BlubGrid+i;
                if(!blubOpen[n] || (routed && blubNext[n]<0)) continue;
                float ds=(BlubCellAt(n)-p).sqrMagnitude;
                if(ds<best && (!routed || BlubLine(p,BlubCellAt(n)))) {best=ds; index=n;}
            }
            return index;
        }

        private void ScanWoodland(int count)
        {
            if(blubOpen==null)
            {
                blubOpen=new bool[BlubCells]; blubNext=new int[BlubCells]; blubQueue=new int[BlubCells];
            }
            int limit=Mathf.Min(mappedBlubCells+count,BlubCells);
            for(;mappedBlubCells<limit;mappedBlubCells++)
                blubOpen[mappedBlubCells]=BlubFree(BlubCellAt(mappedBlubCells));
        }

        private void MapBlubRoutes(Vector3 goal)
        {
            ScanWoodland(BlubCells);
            for(int i=0;i<BlubCells;i++) blubNext[i]=-1;
            int dest=BlubNearest(goal,false);
            if(dest<0) return;
            int head=0,end=0;
            blubQueue[end++]=blubNext[dest]=dest;
            while(head<end)
            {
                int n=blubQueue[head++];
                for(int k=0;k<4;k++)
                {
                    if((k==0 && n%BlubGrid==BlubGrid-1) || (k==1 && n%BlubGrid==0)) continue;
                    int m=n+(k==0?1:k==1?-1:k==2?BlubGrid:-BlubGrid);
                    if(m<0 || m>=BlubCells || !blubOpen[m] || blubNext[m]>=0) continue;
                    // Fence is thinner than a cell and must only be crossed at a gate.
                    if((BlubCellAt(n).z<13)!=(BlubCellAt(m).z<13) && !BlubLine(BlubCellAt(n),BlubCellAt(m))) continue;
                    blubNext[m]=n; blubQueue[end++]=m;
                }
            }
        }

        private int detour73=-1;
        // The destination is fixed during a rush. Reuse its flow field and only
        // rebuild it after a counterattack or when live geometry blocks a step.
        private Vector3 RushRoute73(Vector3 from)
        {
            if(BlubLine(from,Approach73,.44f) && BlubGround(Vector3.Lerp(from,Approach73,.5f)))
                return Flat65(Approach73-from);
            if(detour73>=0)
            {
                Vector3 step=BlubCellAt(detour73);
                if(Flat65(step-from).sqrMagnitude>.015f && BlubLine(from,step,.44f) && routeStall73<.42f)
                    return Flat65(step-from);
                detour73=-1;
            }
            if(routeStall73>.42f)
            {
                // A moving door or gate can invalidate the original occupancy map.
                int column=Mathf.RoundToInt(from.x/BlubCell)+83;
                int row=Mathf.RoundToInt((from.z+5)/BlubCell);
                for(int z=Mathf.Max(0,row-5);z<=Mathf.Min(BlubRows-1,row+5);z++)
                for(int x=Mathf.Max(0,column-5);x<=Mathf.Min(BlubGrid-1,column+5);x++)
                {
                    int i=z*BlubGrid+x;
                    blubOpen[i]=BlubFree(BlubCellAt(i));
                }
                MapBlubRoutes(Approach73);
                routeStall73=0;
                // Pick a different visible cell, preferring the shortest remaining route.
                // This escapes narrow corners where nearest-cell steering can alternate.
                float best=float.PositiveInfinity;
                for(int z=Mathf.Max(0,row-5);z<=Mathf.Min(BlubRows-1,row+5);z++)
                for(int x=Mathf.Max(0,column-5);x<=Mathf.Min(BlubGrid-1,column+5);x++)
                {
                    int i=z*BlubGrid+x;
                    if(blubNext[i]<0) continue;
                    Vector3 option=BlubCellAt(i);
                    float cost=Flat65(option-from).magnitude;
                    if(cost<.36f || !BlubLine(from,option,.44f) || !BlubGround(Vector3.Lerp(from,option,.5f))) continue;
                    for(int j=i;blubNext[j]!=j && cost<best;j=blubNext[j]) cost+=BlubCell;
                    if(cost<best) { best=cost; detour73=i; }
                }
                if(detour73>=0) return Flat65(BlubCellAt(detour73)-from);
            }
            int n=BlubNearest(from,true);
            if(n<0) return Vector3.zero;
            Vector3 aim=BlubCellAt(n);
            for(int j=0;j<12 && blubNext[n]!=n;j++)
            {
                n=blubNext[n];
                Vector3 option=BlubCellAt(n);
                if(BlubLine(from,option,.44f) && BlubGround(Vector3.Lerp(from,option,.5f))) aim=option;
            }
            return Flat65(aim-from);
        }

        private Vector3 BlubRoute(Vector3 from,Vector3 goal)
        {
            if(BlubLine(from,goal) && BlubGround(Vector3.Lerp(from,goal,.5f))) return Flat65(goal-from);
            if(Time.time>=nextBlubRoute || blubOpen==null)
            {
                nextBlubRoute=Time.time+.41f; MapBlubRoutes(goal);
            }
            int n=BlubNearest(from,true);
            if(n<0) return Vector3.zero;
            Vector3 aim=BlubCellAt(n);
            for(int i=0;i<10 && blubNext[n]!=n;i++)
            {
                n=blubNext[n];
                if(BlubLine(from,BlubCellAt(n))) aim=BlubCellAt(n);
            }
            return Flat65(aim-from);
        }

        private static void MoveBlub(Transform body,Vector3 delta)
        {
            Vector3 next=body.position+delta;
            if(!BlubFree(next) || !BlubLine(body.position,next)) return;
            next.y=Mathf.MoveTowards(body.position.y,Earth108(next),Time.deltaTime*3.8f); body.position=next;
        }
    }
}
