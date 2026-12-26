using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private Mesh grass121, fern121;
        private Material[] timber121;
        private Material brass121, steel121, strap121;

        // Four-sided leaf cross-sections, tapered closed ends and a raised central vein.
        // The small curved solid meshes stay visible from the edge and react to the flashlight.
        private static void LeafVolume121(ForestMesh mesh, Vector3 root, Vector3 tip, float width, Vector3 normal)
        {
            Vector3 axis=tip-root;
            float length=axis.magnitude;
            if(length<.0001f || width<.0001f)return;
            Vector3 direction=axis/length;
            Vector3 across=Vector3.Cross(normal,direction).normalized;
            if(across.sqrMagnitude<.01f)across=Vector3.Cross(Vector3.forward,direction).normalized;
            if(across.sqrMagnitude<.01f)across=Vector3.Cross(Vector3.right,direction).normalized;
            Vector3 face=Vector3.Cross(direction,across).normalized;
            float wave=Mathf.Sin(root.x*18.31f+root.z*7.73f+root.y*31.1f);
            float arch=length*(.065f+.095f*(wave*.5f+.5f));
            int first=mesh.Points.Count;
            const int rings=4, corners=4;
            mesh.Points.Add(root);mesh.Uv.Add(new Vector2(.5f,0));
            for(int i=1;i<=rings;i++)
            {
                float t=i/(rings+1f);
                float taper=Mathf.Pow(Mathf.Sin(Mathf.PI*t),.78f)*(1.08f-.22f*t);
                float w=width*taper;
                Vector3 centre=root+axis*t+face*(arch*Mathf.Sin(t*Mathf.PI))+
                    across*(wave*width*.15f*Mathf.Sin(t*Mathf.PI*2f));
                float curl=w*(.12f+.07f*wave);
                float thickness=Mathf.Min(.006f,Mathf.Max(.0012f,width*.075f))*taper;
                mesh.Points.Add(centre+face*(w*.20f+thickness));
                mesh.Points.Add(centre+across*w-face*curl);
                mesh.Points.Add(centre+face*(w*.12f-thickness));
                mesh.Points.Add(centre-across*(w*(.94f+.055f*wave))+face*(curl*.4f));
                mesh.Uv.Add(new Vector2(.5f,t));mesh.Uv.Add(new Vector2(.98f,t));
                mesh.Uv.Add(new Vector2(.5f,t));mesh.Uv.Add(new Vector2(.02f,t));
                int ring=first+1+(i-1)*corners;
                if(i==1)
                    for(int j=0;j<corners;j++)
                        mesh.Indices.AddRange(new[]{first,ring+j,ring+(j+1)%corners});
                if(i==rings)continue;
                for(int j=0;j<corners;j++)
                {
                    int a=ring+j,c=ring+(j+1)%corners,b=a+corners,d=c+corners;
                    mesh.Indices.AddRange(new[]{a,b,c,c,b,d});
                }
            }
            int last=mesh.Points.Count;
            mesh.Points.Add(tip);mesh.Uv.Add(new Vector2(.5f,1));
            int end=last-corners;
            for(int j=0;j<corners;j++)mesh.Indices.AddRange(new[]{last,end+(j+1)%corners,end+j});
        }

        private Mesh PlantModel121(bool fern)
        {
            Mesh cached=fern?fern121:grass121;
            if(cached!=null)return cached;
            var data=new ForestMesh();
            var rand=new System.Random(fern?164121:221121);
            if(!fern)
            {
                // A bunch of differently curved, folded blades, rather than crossed quads.
                for(int k=0;k<15;k++)
                {
                    float angle=k*2.39996f+Between(rand,-.24f,.24f);
                    Vector3 heading=Direction(angle);
                    float h=Between(rand,.12f,.36f);
                    Vector3 root=heading*Between(rand,.009f,.087f);
                    Vector3 tip=root+heading*Between(rand,.07f,.23f)+Vector3.up*h;
                    LeafVolume121(data,root,tip,Between(rand,.008f,.017f),
                        (Vector3.up+heading*.38f).normalized);
                }
            }
            else
            {
                // Ferns have real articulated, individually curled leaflets on curved rachises.
                for(int f=0;f<7;f++)
                {
                    Vector3 forward=Direction(f*2.39996f+Between(rand,-.28f,.22f));
                    Vector3 across=Vector3.Cross(Vector3.up,forward);
                    float reach=Between(rand,.27f,.47f),height=Between(rand,.20f,.38f);
                    Vector3 At(float t)=>forward*(reach*t)+Vector3.up*(height*Mathf.Sin(t*2.25f));
                    for(int j=0;j<8;j++)
                    {
                        float t=j/8f;
                        Vector3 a=At(t),b=At((j+1)/8f);
                        LeafVolume121(data,a,b,.0058f*(1-t*.58f),Vector3.up);
                        if(j==0)continue;
                        float length=reach*.39f*Mathf.Sin(Mathf.PI*t)*Between(rand,.87f,1.08f);
                        foreach(int side in new[]{-1,1})
                        {
                            Vector3 target=a+across*(side*length)+forward*(length*.42f)+
                                Vector3.up*(length*Between(rand,-.10f,.32f));
                            LeafVolume121(data,a,target,length*.26f,Vector3.up+across*side*.17f);
                        }
                    }
                    LeafVolume121(data,At(.90f),At(1.09f),.018f,Vector3.up);
                }
            }
            var model=new Mesh{name=fern?"Curved individual fern leaflets 121":"Volumetric wild grass blades 121"};
            model.SetVertices(data.Points);model.SetUVs(0,data.Uv);model.SetTriangles(data.Indices,0);
            model.RecalculateNormals();model.RecalculateBounds();
            runtimeAssets.Add(model);
            if(fern)fern121=model;else grass121=model;
            return model;
        }

        private Material TimberFinish121(int seed)
        {
            if(timber121==null)
            {
                timber121=new Material[5];
                var grain=SurfaceTexture("ApothecaryOak");
                for(int i=0;i<timber121.Length;i++)
                {
                    // Real existing oak grain, with distinct washed-out colours and offset per plank.
                    timber121[i]=MakeMaterial(new Color(.98f-i*.031f,1f-i*.021f,.94f+i*.012f,1),
                        .22f+i*.012f,grain);
                    ApplySurfaceNormal(timber121[i],"ApothecaryOakNormal",.66f,Vector2.one);
                    timber121[i].mainTextureOffset=new Vector2(i*.193f,i*.137f);
                    timber121[i].SetTextureOffset("_BumpMap",timber121[i].mainTextureOffset);
                }
            }
            return timber121[Mathf.Abs(seed)%timber121.Length];
        }

        private GameObject Timber121(string name,Transform parent,Vector3 pos,Vector3 size,float bevel,int seed)
        {
            return BeveledBlock(name,parent,pos,size,bevel,TimberFinish121(seed));
        }

        private void GateMetals121()
        {
            if(brass121!=null)return;
            // Scratched/brushed brass, not a featureless yellow cube.
            const int size=128;
            var texels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float grain=Mathf.PerlinNoise(x*.69f,y*.018f);
                float tarnish=Mathf.PerlinNoise(x*.038f+3,y*.036f);
                float s=Mathf.Clamp01(.68f+grain*.25f-tarnish*.15f);
                texels[y*size+x]=new Color(s,s*.93f,s*.79f,1);
            }
            Texture2D texture=FinishTexture("Brushed brass 121",size,texels);
            brass121=MakeMaterial(new Color(.86f,.69f,.40f,1),.43f,texture,.56f);
            steel121=MakeMaterial(new Color(.64f,.65f,.66f,1),.67f,null,.67f);
            strap121=MakeMaterial(new Color(.48f,.44f,.38f,1),.28f,Finish109("Oxide").mainTexture,.43f);
        }

        private void DressGateLeaf121(Transform leaf,float sign,int seed)
        {
            GateMetals121();
            // The original lock and sliding tracks remain separate from this visual timber.
            for(int j=0;j<11;j++)
            {
                float x=(j-5)*.25f;
                float h=1.64f+Mathf.Sin(j*2.67f+seed)*.023f;
                Timber121("Solid oak gate slat",leaf,new Vector3(x,.946f,0),
                    new Vector3(.090f,h,.090f),.006f,seed*11+j);
            }
            foreach(float y in new[]{.22f,.94f,1.65f})
                Timber121("Horizontal oak gate beam",leaf,Vector3.up*y,
                    new Vector3(2.64f,.128f,.134f),.008f,seed+(int)(y*37));
            Timber121("Reinforcing diagonal oak brace",leaf,new Vector3(0,.935f,-.085f),
                new Vector3(2.88f,.116f,.048f),.008f,seed+7)
                .transform.localRotation=Quaternion.Euler(0,0,-sign*28f);
            for(int j=0;j<11;j++)
            foreach(float y in new[]{.22f,.94f,1.65f})
                Shape("Old iron carriage bolt",PrimitiveType.Sphere,leaf,new Vector3((j-5)*.25f,y,-.069f),
                    new Vector3(.027f,.027f,.014f),strap121);
            BeveledBlock("Steel hasp plate",leaf,new Vector3(-1.17f*sign,.98f,-.105f),
                new Vector3(.27f,.23f,.042f),.008f,strap121);
            foreach(float y in new[]{.90f,1.065f})
                Shape("Hasp rivet",PrimitiveType.Sphere,leaf,new Vector3(-1.17f*sign,y,-.132f),
                    new Vector3(.033f,.033f,.019f),steel121);
            // Each hasp end travels with its own leaf; the central lock hides on unlock.
            BeveledBlock("Forged locking staple",leaf,new Vector3(-1.266f*sign,1.075f,-.151f),
                new Vector3(.11f,.052f,.10f),.013f,strap121);
        }

        private void DressPadlock121(Transform pad)
        {
            GateMetals121();
            Material dark=MakeMaterial(new Color(.08f,.072f,.056f,1),.27f);
            BeveledBlock("Rounded cast brass padlock body",pad,Vector3.down*.025f,
                new Vector3(.185f,.159f,.087f),.012f,brass121);
            // Thin joint between the brushed brass casing and the base.
            BeveledBlock("Brass base plate",pad,new Vector3(0,-.106f,0),
                new Vector3(.173f,.017f,.077f),.004f,brass121);
            var path=new List<Vector3>{new Vector3(-.059f,.043f,0),new Vector3(-.059f,.116f,0)};
            for(int i=1;i<=18;i++)
            {
                float angle=Mathf.PI*(1-i/18f);
                path.Add(new Vector3(.059f*Mathf.Cos(angle),.116f+.059f*Mathf.Sin(angle),0));
            }
            path.Add(new Vector3(.059f,.043f,0));
            Tube121("Polished steel U-shackle",pad,path,.011f,steel121,12);
            foreach(int side in new[]{-1,1})
                Shape("Shackle socket",PrimitiveType.Cylinder,pad,new Vector3(side*.059f,.054f,0),
                    new Vector3(.033f,.003f,.033f),dark);
            // Visible recessed cylinder and authentic small keyway on the front and underside.
            AxisWheel("Brass key cylinder",pad,new Vector3(0,-.039f,-.045f),.041f,.003f,steel121);
            BeveledBlock("Recessed keyway",pad,new Vector3(0,-.039f,-.049f),
                new Vector3(.008f,.022f,.003f),.001f,dark);
            BeveledBlock("Offset key tooth recess",pad,new Vector3(.004f,-.043f,-.0505f),
                new Vector3(.010f,.006f,.002f),.0008f,dark);
        }

        private void BatchStaticDecor121(Transform root,string label)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            var sources=new List<GameObject>();
            foreach(MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.transform==root || filter.sharedMesh==null)continue;
                MeshRenderer renderer=filter.GetComponent<MeshRenderer>();
                if(renderer==null || renderer.sharedMaterials.Length!=1 || !renderer.enabled)continue;
                Collider col=filter.GetComponent<Collider>();
                if(col!=null && col.enabled)continue;
                Material material=renderer.sharedMaterial;
                if(material==null)continue;
                if(!groups.TryGetValue(material,out var batch))
                    groups.Add(material,batch=new List<CombineInstance>());
                batch.Add(new CombineInstance{mesh=filter.sharedMesh,
                    transform=root.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                sources.Add(filter.gameObject);
            }
            int index=0;
            foreach(var group in groups)
            {
                var mesh=new Mesh{name=label+" "+index++,indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(group.Value.ToArray(),true,true);
                mesh.RecalculateBounds();runtimeAssets.Add(mesh);
                var obj=Node(mesh.name,root,Vector3.zero);AttachMesh(obj,mesh,group.Key);
                if(group.Key.renderQueue>=(int)RenderQueue.Transparent)
                    obj.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
            // Detach before the arriving car is cloned. Only purely decorative
            // renderers are collected; interactive and physics objects are never removed.
            foreach(GameObject source in sources)
            {
                source.SetActive(false);
                source.transform.SetParent(null,false);
                Destroy(source);
            }
        }

        private GameObject MeshPart121(string title,Transform parent,Material material,
            List<Vector3> vertices,List<int> indices,List<Vector2> uv=null)
        {
            var mesh=new Mesh{name=title,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);
            if(uv!=null)mesh.SetUVs(0,uv);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            runtimeAssets.Add(mesh);
            var node=Node(title,parent,Vector3.zero);AttachMesh(node,mesh,material);
            return node;
        }

        private void Tube121(string title,Transform parent,List<Vector3> route,float radius,Material material,int sides=8)
        {
            var pts=new List<Vector3>();var tris=new List<int>();
            for(int i=0;i<route.Count;i++)
            {
                Vector3 direction=(route[Mathf.Min(i+1,route.Count-1)]-route[Mathf.Max(i-1,0)]).normalized;
                Vector3 across=Vector3.Cross(direction,Vector3.forward).normalized;
                if(across.sqrMagnitude<.01f)across=Vector3.Cross(direction,Vector3.up).normalized;
                Vector3 other=Vector3.Cross(direction,across);
                for(int j=0;j<sides;j++)
                {
                    float a=2*Mathf.PI*j/sides;
                    pts.Add(route[i]+radius*(across*Mathf.Cos(a)+other*Mathf.Sin(a)));
                    if(i==route.Count-1)continue;
                    int at=i*sides+j,next=i*sides+(j+1)%sides;
                    tris.AddRange(new[]{at,next,at+sides,next,next+sides,at+sides});
                }
            }
            MeshPart121(title,parent,material,pts,tris);
        }

        // The compact hatchback faces +X, as the original driver-door target and
        // arrival headlamp mounts do. All new geometry is render-only.
        private void DressHatchback121(Transform car)
        {
            Material paint=MakeMaterial(new Color32(38,77,143,255),.56f,null,.18f);
            Material trim=MakeMaterial(new Color32(65,67,68,255),.30f,null,.02f);
            Material dark=MakeMaterial(new Color32(31,35,39,255),.24f);
            Material seam=MakeMaterial(new Color32(22,31,43,255),.30f);
            Shader glazing=Resources.Load<Shader>("CarGlass143");
            Material glass;
            if(glazing!=null && glazing.isSupported)
            {
                glass=new Material(glazing){name="Clear hatchback glazing 143"};
                glass.SetColor("_Tint",new Color(.31f,.43f,.50f,.15f));
                runtimeAssets.Add(glass);
            }
            else
            {
                // Keep the windows transparent even if a shader import is interrupted.
                glass=MakeMaterial(new Color(.31f,.43f,.50f,.15f),.2f);
                glass.SetFloat("_Mode",3);
                glass.SetInt("_SrcBlend",(int)BlendMode.One);
                glass.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                glass.SetInt("_ZWrite",0);
                glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                glass.renderQueue=(int)RenderQueue.Transparent;
                glass.SetOverrideTag("RenderType","Transparent");
            }
            Material mirrorGlass=MakeMaterial(new Color32(102,112,119,255),.78f,null,.32f);
            Material tyre=MakeMaterial(new Color32(36,36,35,255),.23f);
            Material tread=MakeMaterial(new Color32(21,22,22,255),.20f);
            Material alloy=MakeMaterial(new Color32(154,157,154,255),.46f,null,.42f);
            Material reflector=MakeMaterial(new Color32(186,187,172,255),.65f,null,.16f);
            Material red=MakeMaterial(new Color32(151,35,31,255),.57f);
            Material orange=MakeMaterial(new Color32(193,107,30,255),.51f);
            Material plate=MakeMaterial(new Color32(204,166,63,255),.37f);

            Shell121(car,paint);
            Cabin121(car,paint,glass,dark);
            CarInterior121(car,trim,dark);
            // Separate moulded front and rear bumper shells, as on a 1990s economy car.
            Bumper121(car,trim,1f);
            Bumper121(car,trim,-1f);
            BeveledBlock("Inset black grille",car,new Vector3(1.945f,.654f,0),
                new Vector3(.075f,.125f,.634f),.017f,dark);
            for(int j=0;j<4;j++)
                BeveledBlock("Radiator grille slat",car,new Vector3(1.991f,.609f+j*.030f,0),
                    new Vector3(.018f,.012f,.581f),.003f,trim);
            BeveledBlock("Lower air inlet",car,new Vector3(1.987f,.365f,0),
                new Vector3(.027f,.073f,.67f),.010f,dark);
            for(int s=-1;s<=1;s+=2)
            {
                foreach(float axle in new[]{-1.23f,1.23f})
                {
                    Vector3 wheel=new Vector3(axle,.295f,s*.687f);
                    Wheel121(car,wheel,s,tyre,tread,alloy,trim);
                    // The paint lip follows the wheel opening, not a circle on the body.
                    var arch=new List<Vector3>();
                    for(int i=0;i<=24;i++)
                    {
                        float a=Mathf.PI*i/24f;
                        float x=axle+.337f*Mathf.Cos(a), y=.295f+.337f*Mathf.Sin(a);
                        arch.Add(new Vector3(x,y,s*SideAt121(x,y)));
                    }
                    Tube121("Rolled painted wheel arch",car,arch,.011f,paint,6);
                }
                // Front lens edges share the body contour, with fluted reflector divisions.
                Transform lamp=Node("Rectangular headlamp housing",car,new Vector3(1.881f,.68f,s*.513f)).transform;
                lamp.localRotation=Quaternion.Euler(0,-s*10f,0);
                BeveledBlock("Headlight rubber surround",lamp,Vector3.zero,new Vector3(.185f,.171f,.425f),.031f,dark);
                BeveledBlock("Clear headlamp lens",lamp,new Vector3(.084f,.004f,0),
                    new Vector3(.035f,.138f,.359f),.015f,reflector);
                for(int i=0;i<7;i++)
                    BeveledBlock("Lens reflector flute",lamp,new Vector3(.103f,.004f,(i-3)*.045f),
                        new Vector3(.005f,.108f,.005f),.0014f,alloy);
                BeveledBlock("Amber turn signal",lamp,new Vector3(.073f,-.004f,s*.193f),
                    new Vector3(.044f,.122f,.051f),.010f,orange);
                BeveledBlock("Bumper indicator",car,new Vector3(1.971f,.435f,s*.565f),
                    new Vector3(.028f,.073f,.192f),.010f,orange);

                Transform tail=Node("Combined rear tail light",car,new Vector3(-1.875f,.688f,s*.573f)).transform;
                tail.localRotation=Quaternion.Euler(0,s*10f,0);
                BeveledBlock("Rear lamp gasket",tail,Vector3.zero,new Vector3(.13f,.238f,.287f),.019f,dark);
                BeveledBlock("Red brake lens",tail,new Vector3(-.066f,.047f,0),
                    new Vector3(.039f,.113f,.253f),.010f,red);
                BeveledBlock("Rear amber indicator lens",tail,new Vector3(-.066f,-.025f,0),
                    new Vector3(.039f,.039f,.253f),.007f,orange);
                BeveledBlock("White reverse lens",tail,new Vector3(-.066f,-.068f,0),
                    new Vector3(.039f,.039f,.253f),.007f,reflector);
                for(int i=0;i<6;i++)
                    BeveledBlock("Tail lens moulding",tail,new Vector3(-.086f,.050f,(i-2.5f)*.038f),
                        new Vector3(.004f,.084f,.004f),.0013f,red);

                // Protective rubbing strip follows the convex side rather than floating through it.
                var molding=new List<Vector3>();
                for(int j=0;j<=16;j++){float x=Mathf.Lerp(-1.02f,.91f,j/16f);
                    molding.Add(new Vector3(x,.548f,s*(SideAt121(x,.548f)+.008f)));}
                Tube121("Black side rubbing moulding",car,molding,.019f,trim,8);
                // One long door on each side, consistent with the three-door hatchback.
                var outline=new List<Vector3>();
                Vector2[] outline2={new Vector2(-.83f,.881f),new Vector2(-.82f,.663f),new Vector2(-.74f,.357f),
                    new Vector2(.53f,.348f),new Vector2(.76f,.416f),new Vector2(.80f,.63f),new Vector2(.80f,.862f)};
                foreach(Vector2 pt in outline2)
                    outline.Add(new Vector3(pt.x,pt.y,s*(SideAt121(pt.x,pt.y)+.0015f)));
                for(int i=1;i<outline.Count;i++)
                {
                    var path=new List<Vector3>();
                    for(int j=0;j<=7;j++)
                    {
                        Vector3 p=Vector3.Lerp(outline[i-1],outline[i],j/7f);
                        p.z=s*(SideAt121(p.x,p.y)+.0017f);
                        path.Add(p);
                    }
                    Tube121("Fine door panel shutline",car,path,.0029f,seam,5);
                }
                BeveledBlock("Recessed handle surround",car,new Vector3(-.635f,.766f,s*(SideAt121(-.635f,.766f)+.009f)),
                    new Vector3(.150f,.052f,.024f),.009f,dark);
                BeveledBlock("Pull handle",car,new Vector3(-.635f,.771f,s*(SideAt121(-.635f,.771f)+.024f)),
                    new Vector3(.120f,.024f,.018f),.007f,trim);
                BeveledBlock("Side turn signal",car,new Vector3(1.014f,.714f,s*(SideAt121(1.014f,.714f)+.008f)),
                    new Vector3(.067f,.034f,.015f),.006f,orange);
                // Compact rubber/plastic mirror pedestal and housing, at the base of the A-pillar.
                BeveledBlock("Mirror pedestal",car,new Vector3(.674f,.947f,s*.67f),
                    new Vector3(.087f,.075f,.159f),.020f,dark);
                BeveledBlock("Black mirror housing",car,new Vector3(.64f,.987f,s*.794f),
                    new Vector3(.163f,.103f,.191f),.034f,trim);
                BeveledBlock("Reflective mirror glass",car,new Vector3(.557f,.987f,s*.800f),
                    new Vector3(.015f,.074f,.136f),.006f,mirrorGlass);
            }
            // Rear hatch handle, simple fuel filler and front bonnet seam.
            BeveledBlock("Hatch release",car,new Vector3(-1.943f,.785f,0),new Vector3(.032f,.037f,.205f),.008f,dark);
            float fuelX=-1.52f,fuelY=.777f;
            BeveledBlock("Fuel filler flap",car,new Vector3(fuelX,fuelY,SideAt121(fuelX,fuelY)+.003f),
                new Vector3(.125f,.105f,.014f),.006f,seam);
            BeveledBlock("Painted fuel filler door",car,new Vector3(fuelX,fuelY,SideAt121(fuelX,fuelY)+.011f),
                new Vector3(.114f,.094f,.011f),.004f,paint);
            for(int s=-1;s<=1;s+=2)
            {
                var bonnet=new List<Vector3>();
                for(int i=0;i<=22;i++){float x=Mathf.Lerp(.91f,1.84f,i/22f);
                    BodyProfile121(x,out float top,out float breadth);
                    bonnet.Add(new Vector3(x,top+.0015f,breadth*.71f*s));}
                Tube121("Bonnet shut line",car,bonnet,.0026f,seam,5);
            }
            foreach(int end in new[]{-1,1})
            {
                float depth=end<0?2.003f:2.012f;
                BeveledBlock("Black licence plate backing",car,new Vector3(end*(depth-.009f),.459f,0),
                    new Vector3(.030f,.102f,.317f),.005f,dark);
                BeveledBlock("Yellow period number plate",car,new Vector3(end*depth,.459f,0),
                    new Vector3(.013f,.086f,.294f),.003f,plate);
                TextMesh number=Sign(car,new Vector3(end*(depth+.010f),.460f,0),
                    "97-GF-HP",.052f,new Color32(33,30,21,255));
                number.transform.localRotation=Quaternion.Euler(0,-end*90f,0);
            }
        }

        private void CarInterior121(Transform car,Material plastic,Material dark)
        {
            // Period-correct cloth seats and dashboard descend into the cabin, rather
            // than sitting on top of the opaque body at the window sill.
            const int fabricSize=128;
            var clothPixels=new Color32[fabricSize*fabricSize];
            for(int y=0;y<fabricSize;y++)for(int x=0;x<fabricSize;x++)
            {
                float weave=((x/2+y/2)%2==0?.045f:-.045f);
                float fleck=Mathf.PerlinNoise(x*.59f,y*.71f)*.13f;
                float tone=.78f+weave+fleck;
                clothPixels[y*fabricSize+x]=new Color(tone,tone,tone,1);
            }
            Texture2D cloth=FinishTexture("Period woven automotive upholstery 124",fabricSize,clothPixels);
            Material textile=MakeMaterial(new Color32(81,85,91,255),.17f,cloth);
            Material bolster=MakeMaterial(new Color32(54,59,65,255),.15f,cloth);
            Material insert=MakeMaterial(new Color32(101,107,113,255),.19f,cloth);
            Material carpet=MakeMaterial(new Color32(29,31,34,255),.10f);
            Material display=MakeMaterial(new Color32(20,25,25,255),.20f);
            Material dial=MakeMaterial(new Color32(139,144,139,255),.28f);
            Material needle=MakeMaterial(new Color32(171,93,42,255),.22f);
            Material metal=MakeMaterial(new Color32(123,128,131,255),.42f,null,.3f);
            BeveledBlock("Recessed carpeted passenger floor",car,new Vector3(-.29f,.378f,0),
                new Vector3(2.36f,.075f,1.18f),.018f,carpet);
            BeveledBlock("Front firewall and footwells",car,new Vector3(.86f,.62f,0),
                new Vector3(.07f,.47f,1.15f),.025f,dark);
            BeveledBlock("Rear cabin bulkhead",car,new Vector3(-1.57f,.68f,0),
                new Vector3(.09f,.48f,1.12f),.02f,dark);

            // The broad molded dashboard is at the windscreen base with a vertical,
            // rear-facing fascia. All controls sit below the roof, facing occupants.
            BeveledBlock("Deep lower dashboard fascia",car,new Vector3(.675f,.735f,0),
                new Vector3(.36f,.245f,1.13f),.052f,plastic);
            BeveledBlock("Soft upper dashboard",car,new Vector3(.698f,.881f,0),
                new Vector3(.39f,.128f,1.145f),.047f,dark);
            BeveledBlock("Closed glove compartment",car,new Vector3(.472f,.721f,-.322f),
                new Vector3(.025f,.14f,.38f),.010f,plastic);
            BeveledBlock("Glove compartment latch",car,new Vector3(.452f,.762f,-.318f),
                new Vector3(.014f,.024f,.10f),.004f,dark);

            // Left-hand drive: with the bonnet facing +X the driver's left is +Z.
            float driver=.302f;
            BeveledBlock("Raised curved instrument hood",car,new Vector3(.556f,.938f,driver),
                new Vector3(.25f,.19f,.43f),.057f,dark);
            BeveledBlock("Recessed speedometer binnacle",car,new Vector3(.423f,.937f,driver),
                new Vector3(.02f,.124f,.368f),.008f,display);
            for(int i=0;i<2;i++)
            {
                float z=driver+(i==0?-.087f:.087f);
                Vector3 center=new Vector3(.408f,.944f,z);
                float r=i==0?.049f:.041f;
                var circle=new List<Vector3>();
                for(int k=0;k<=24;k++)
                {
                    float angle=k*2*Mathf.PI/24f;
                    circle.Add(center+new Vector3(0,r*Mathf.Cos(angle),r*Mathf.Sin(angle)));
                }
                Tube121("Gauge bezel",car,circle,.0028f,dial,5);
                for(int k=0;k<11;k++)
                {
                    float angle=Mathf.Lerp(-2.20f,2.20f,k/10f);
                    Vector3 direction=new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle));
                    Tube121("Instrument tick",car,new List<Vector3>{center+direction*(r-.010f),
                        center+direction*(r-.004f)},.0013f,dial,4);
                }
                Tube121("Gauge needle",car,new List<Vector3>{center,center+new Vector3(0,-r*.62f,-r*.42f)},.0018f,needle,5);
            }
            Vector3 wheelCenter=new Vector3(.300f,.825f,driver);
            var wheel=new List<Vector3>();
            for(int k=0;k<=36;k++)
            {
                float a=k*2*Mathf.PI/36f;
                wheel.Add(wheelCenter+new Vector3(.046f*Mathf.Sin(a),.145f*Mathf.Sin(a),.145f*Mathf.Cos(a)));
            }
            Tube121("Padded steering wheel rim",car,wheel,.018f,dark,10);
            Tube121("Steering column",car,new List<Vector3>{wheelCenter,new Vector3(.55f,.80f,driver)},.034f,plastic,10);
            BeveledBlock("Horn centre pad",car,wheelCenter-Vector3.right*.015f,
                new Vector3(.048f,.088f,.131f),.021f,plastic);
            foreach(int side in new[]{-1,1})
                Tube121("Steering wheel spoke",car,new List<Vector3>{wheelCenter,
                    wheelCenter+new Vector3(-.012f,-.012f,side*.123f)},.017f,plastic,6);
            Tube121("Lower steering wheel spoke",car,new List<Vector3>{wheelCenter,
                wheelCenter+new Vector3(-.040f,-.127f,0)},.016f,plastic,6);

            // Air vents and a simple late-90s radio/cassette climate panel.
            foreach(float z in new[]{-.493f,-.094f,.094f,.493f})
            {
                BeveledBlock("Dashboard vent recess",car,new Vector3(.478f,.840f,z),
                    new Vector3(.023f,.066f,.119f),.008f,dark);
                for(int k=0;k<4;k++)
                    BeveledBlock("Vent louvre",car,new Vector3(.463f,.819f+k*.014f,z),
                        new Vector3(.010f,.006f,.095f),.0015f,plastic);
            }
            BeveledBlock("Radio cassette fascia",car,new Vector3(.459f,.752f,0),
                new Vector3(.032f,.070f,.224f),.006f,dark);
            BeveledBlock("Cassette slot",car,new Vector3(.44f,.755f,0),
                new Vector3(.008f,.017f,.146f),.003f,display);
            BeveledBlock("Analog heater control panel",car,new Vector3(.451f,.664f,0),
                new Vector3(.032f,.074f,.226f),.007f,plastic);
            foreach(float z in new[]{-.068f,0,.068f})
                Shape("Rotary heater dial",PrimitiveType.Cylinder,car,new Vector3(.431f,.665f,z),
                    new Vector3(.037f,.009f,.037f),dark).transform.localRotation=Quaternion.Euler(0,0,90);

            BeveledBlock("Centre tunnel",car,new Vector3(.04f,.465f,0),
                new Vector3(.86f,.164f,.175f),.045f,plastic);
            BeveledBlock("Gearshift gaiter",car,new Vector3(.183f,.565f,0),
                new Vector3(.145f,.062f,.135f),.016f,dark);
            Tube121("Manual gear lever",car,new List<Vector3>{new Vector3(.183f,.574f,0),
                new Vector3(.12f,.721f,0)},.013f,metal,8);
            Shape("Gear knob",PrimitiveType.Sphere,car,new Vector3(.118f,.729f,0),
                new Vector3(.063f,.057f,.058f),dark);
            BeveledBlock("Handbrake grip",car,new Vector3(-.229f,.56f,0),
                new Vector3(.195f,.043f,.037f),.012f,dark).transform.localRotation=Quaternion.Euler(0,0,-13);

            for(int side=-1;side<=1;side+=2)
            {
                float z=side*.305f;
                // Lower metal runners, contoured seat foam and cloth bolsters.
                foreach(float rail in new[]{-.125f,.125f})
                    BeveledBlock("Front seat runner",car,new Vector3(-.06f,.445f,z+rail),
                        new Vector3(.48f,.048f,.035f),.008f,metal);
                BeveledBlock("Seat base shell",car,new Vector3(-.06f,.504f,z),
                    new Vector3(.45f,.095f,.396f),.041f,bolster);
                BeveledBlock("Sculpted front seat cushion",car,new Vector3(-.055f,.573f,z),
                    new Vector3(.43f,.105f,.343f),.043f,textile);
                BeveledBlock("Woven central cushion insert",car,new Vector3(-.040f,.619f,z),
                    new Vector3(.34f,.026f,.237f),.011f,insert);
                foreach(int edge in new[]{-1,1})
                    BeveledBlock("Raised seat side bolster",car,new Vector3(-.057f,.622f,z+edge*.153f),
                        new Vector3(.38f,.072f,.071f),.030f,bolster);
                // Build every section on one tilted seat-back transform. Headrests
                // have real posts and sit below the crowned roof.
                Transform back=Node("Contoured front seat back",car,new Vector3(-.257f,.827f,z)).transform;
                back.localRotation=Quaternion.Euler(0,0,11f);
                BeveledBlock("Seat back foam and rear panel",back,Vector3.zero,
                    new Vector3(.138f,.498f,.393f),.058f,bolster);
                BeveledBlock("Cloth backrest central fabric",back,new Vector3(.067f,.002f,0),
                    new Vector3(.044f,.397f,.285f),.019f,textile);
                BeveledBlock("Woven backrest insert",back,new Vector3(.092f,.011f,0),
                    new Vector3(.018f,.328f,.221f),.007f,insert);
                foreach(int edge in new[]{-1,1})
                    BeveledBlock("Seat back lumbar bolster",back,new Vector3(.076f,-.016f,edge*.14f),
                        new Vector3(.067f,.385f,.088f),.030f,bolster);
                foreach(int pin in new[]{-1,1})
                    Tube121("Headrest adjustment post",back,new List<Vector3>{new Vector3(0,.218f,pin*.060f),
                        new Vector3(0,.324f,pin*.060f)},.0065f,metal,6);
                BeveledBlock("Rounded cloth head restraint",back,new Vector3(0,.354f,0),
                    new Vector3(.119f,.146f,.218f),.047f,textile);

                // Full-height door card below the glass includes a handle,
                // armrest, map pocket and old manual window crank.
                BeveledBlock("Interior lower door card",car,new Vector3(-.02f,.645f,side*.605f),
                    new Vector3(1.40f,.38f,.060f),.025f,plastic);
                BeveledBlock("Door padded arm rest",car,new Vector3(-.06f,.735f,side*.554f),
                    new Vector3(.54f,.073f,.105f),.021f,bolster);
                BeveledBlock("Recessed interior pull handle",car,new Vector3(.345f,.807f,side*.565f),
                    new Vector3(.144f,.049f,.035f),.010f,dark);
                BeveledBlock("Door release handle",car,new Vector3(.365f,.811f,side*.543f),
                    new Vector3(.082f,.018f,.014f),.006f,metal);
                BeveledBlock("Door map pocket",car,new Vector3(-.11f,.501f,side*.561f),
                    new Vector3(.64f,.114f,.065f),.019f,dark);
                Tube121("Manual window winder",car,new List<Vector3>{new Vector3(.22f,.704f,side*.555f),
                    new Vector3(.175f,.656f,side*.528f)},.011f,plastic,6);
                Shape("Winder knob",PrimitiveType.Sphere,car,new Vector3(.175f,.656f,side*.516f),
                    new Vector3(.035f,.035f,.025f),dark);
                // Rear quarter trim and seat belt reel are visibly inside the shell.
                BeveledBlock("Rear inner quarter trim",car,new Vector3(-.99f,.647f,side*.596f),
                    new Vector3(.73f,.39f,.055f),.019f,plastic);
                Tube121("Front seat belt",car,new List<Vector3>{new Vector3(-.77f,1.192f,side*.515f),
                    new Vector3(-.70f,.707f,side*.508f),new Vector3(-.60f,.486f,side*.505f)},.012f,dark,6);
            }
            BeveledBlock("Rear seat bench base",car,new Vector3(-1.014f,.526f,0),
                new Vector3(.49f,.142f,1.03f),.05f,bolster);
            BeveledBlock("Rear seat upholstered bench",car,new Vector3(-1.007f,.596f,0),
                new Vector3(.46f,.111f,.98f),.041f,textile);
            Transform rear=Node("Rear folding backrest",car,new Vector3(-1.303f,.820f,0)).transform;
            rear.localRotation=Quaternion.Euler(0,0,15f);
            BeveledBlock("Rear bench back upholstered shell",rear,Vector3.zero,new Vector3(.135f,.46f,.99f),.051f,bolster);
            foreach(int side in new[]{-1,1})
                BeveledBlock("Rear bench fabric panel",rear,new Vector3(.067f,.008f,side*.245f),
                    new Vector3(.041f,.361f,.437f),.018f,textile);
            BeveledBlock("Rear parcel shelf",car,new Vector3(-1.475f,.897f,0),
                new Vector3(.27f,.036f,1.00f),.012f,dark);
        }

        private static readonly float[] CarX121={-1.965f,-1.92f,-1.79f,-1.63f,-1.23f,-.69f,.33f,.92f,1.23f,1.60f,1.83f,1.93f,1.965f};
        private static readonly float[] CarTop121={.67f,.78f,.85f,.88f,.894f,.898f,.897f,.872f,.839f,.802f,.757f,.718f,.659f};
        private static readonly float[] CarWidth121={.59f,.69f,.765f,.786f,.799f,.791f,.791f,.797f,.801f,.786f,.748f,.683f,.59f};

        private static void BodyProfile121(float x,out float top,out float width)
        {
            int k=0;
            while(k<CarX121.Length-2 && x>CarX121[k+1])k++;
            float t=Mathf.InverseLerp(CarX121[k],CarX121[k+1],x);
            top=Mathf.Lerp(CarTop121[k],CarTop121[k+1],t);
            width=Mathf.Lerp(CarWidth121[k],CarWidth121[k+1],t);
        }
        private static float Sill121(float x)
        {
            float d=Mathf.Abs(Mathf.Abs(x)-1.23f);
            // At the edge of the opening the panel rises smoothly into the fender.
            const float radius=.328f;
            return d<radius?.295f+Mathf.Sqrt(radius*radius-d*d):.295f;
        }
        private static float SideAt121(float x,float y)
        {
            BodyProfile121(x,out float top,out float width);float bottom=Sill121(x);
            float[] heights={bottom,Mathf.Lerp(bottom,top,.24f),Mathf.Lerp(bottom,top,.54f),top-.063f,top};
            float[] sides={.941f,.987f,1f,.982f,.80f};
            int i=0;while(i<heights.Length-2&&y>heights[i+1])i++;
            return width*Mathf.Lerp(sides[i],sides[i+1],Mathf.InverseLerp(heights[i],heights[i+1],y));
        }
        private void Shell121(Transform car,Material paint)
        {
            var points=new List<Vector3>();var indices=new List<int>();
            const int bands=10;
            const float cabinRear=-1.65f,cabinFront=.94f;
            var stations124=new List<float>();
            for(int i=0;i<161;i++)
                stations124.Add(Mathf.Lerp(CarX121[0],CarX121[CarX121.Length-1],i/160f));
            stations124.Add(cabinRear);stations124.Add(cabinFront);stations124.Sort();
            int stations=stations124.Count;
            for(int i=0;i<stations;i++)
            {
                float x=stations124[i];
                BodyProfile121(x,out float top,out float width);
                float bottom=Sill121(x);
                float[] h={bottom,Mathf.Lerp(bottom,top,.24f),Mathf.Lerp(bottom,top,.54f),top-.063f,top};
                float[] w={.941f,.987f,1f,.982f,.80f};
                for(int j=0;j<5;j++)points.Add(new Vector3(x,h[j],-width*w[j]));
                for(int j=4;j>=0;j--)points.Add(new Vector3(x,h[j],width*w[j]));
                if(i==stations-1)continue;
                int at=i*bands;
                for(int j=0;j<bands-1;j++)
                {
                    // The old top face ran across the whole cabin, making a false
                    // metal platform just below the glass and burying the seats.
                    if(j==4 && x>=cabinRear && stations124[i+1]<=cabinFront)continue;
                    AddFaceStrip(indices,at+j,at+j+bands,at+j+1,at+j+bands+1);
                }
            }
            // Close the end faces with a centre fan; leave the underbody clear of the wheels.
            for(int end=0;end<2;end++)
            {
                int start=end==0?0:(stations-1)*bands;
                Vector3 center=new Vector3(points[start].x,.49f,0);
                int c=points.Count;points.Add(center);
                for(int j=0;j<bands;j++)
                {
                    int a=start+j,b=start+(j+1)%bands;
                    if(end==0)indices.AddRange(new[]{c,b,a});else indices.AddRange(new[]{c,a,b});
                }
            }
            MeshPart121("Continuous pressed steel body and real wheel openings",car,paint,points,indices);
        }

        private void Bumper121(Transform car,Material plastic,float end)
        {
            var points=new List<Vector3>();var tri=new List<int>();
            // Curved horizontal section rounds back onto the fenders.
            Vector2[] profile={new Vector2(1.84f,-.755f),new Vector2(1.948f,-.707f),new Vector2(1.992f,-.59f),
                new Vector2(2.003f,-.37f),new Vector2(2.003f,.37f),new Vector2(1.992f,.59f),
                new Vector2(1.948f,.707f),new Vector2(1.84f,.755f)};
            int n=profile.Length;
            for(int row=0;row<4;row++)for(int i=0;i<n;i++)
            {
                float y=new[]{.324f,.355f,.491f,.52f}[row];
                float inset=row==0||row==3?.029f:0;
                points.Add(new Vector3(end*(profile[i].x-inset),y,profile[i].y*(row==0||row==3?.98f:1f)));
                if(row==3||i==n-1)continue;
                int a=row*n+i;
                if(end>0)tri.AddRange(new[]{a,a+n,a+1,a+1,a+n,a+n+1});
                else tri.AddRange(new[]{a,a+1,a+n,a+1,a+n+1,a+n});
            }
            // Connect the painted-facing bumper shell back into the body; avoid a visible open rim.
            int original=points.Count;
            for(int i=0;i<original;i++)
            {
                Vector3 p=points[i];
                points.Add(new Vector3(p.x-end*.12f,p.y,p.z*.98f));
            }
            // Duplicate the outer shell in reverse, then close every perimeter edge.
            int originalTriangles=tri.Count;
            for(int i=0;i<originalTriangles;i+=3)
                tri.AddRange(new[]{tri[i]+original,tri[i+2]+original,tri[i+1]+original});
            void Rim(int a,int b)
            {
                if(end>0)tri.AddRange(new[]{a,b,a+original,b,b+original,a+original});
                else tri.AddRange(new[]{a,a+original,b,b,a+original,b+original});
            }
            for(int j=0;j<n-1;j++){Rim(j,j+1);Rim(3*n+j+1,3*n+j);}
            for(int j=0;j<3;j++){Rim((j+1)*n,j*n);Rim(j*n+n-1,(j+1)*n+n-1);}
            MeshPart121(end>0?"Wrapped gray front bumper":"Wrapped gray rear bumper",car,plastic,points,tri);
        }

        private void Panel121(string name,Transform car,Material material,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward)
        {
            var v=new List<Vector3>{a,b,c,d};
            var tris=Vector3.Dot(Vector3.Cross(b-a,c-a),outward)>0?
                new List<int>{0,1,2,0,2,3}:new List<int>{0,2,1,0,3,2};
            MeshPart121(name,car,material,v,tris,new List<Vector2>{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
        }
        private void Window121(Transform car,string title,Material paint,Material glass,Material rubber,
            Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,float edge)
        {
            // Surround and pane share the same plane. Outer full painted border, a narrow
            // rubber gasket and recessed pane are different nonoverlapping geometric rings.
            var outer=new[]{a,b,c,d};Vector3 center=(a+b+c+d)*.25f;
            var inner=new Vector3[4];var pane=new Vector3[4];
            for(int i=0;i<4;i++)
            {
                Vector3 p=outer[i];Vector3 to=center-p;
                inner[i]=p+to.normalized*edge;
                pane[i]=inner[i]+(center-inner[i]).normalized*.013f-outward*.006f;
            }
            for(int i=0;i<4;i++)
            {
                int j=(i+1)%4;
                Panel121(title+" painted frame",car,paint,outer[i],outer[j],inner[j],inner[i],outward);
                Panel121(title+" rubber gasket",car,rubber,inner[i],inner[j],pane[j],pane[i],outward);
            }
            Panel121(title+" recessed glazing",car,glass,pane[0],pane[1],pane[2],pane[3],outward);
            Renderer paneRenderer=car.GetChild(car.childCount-1).GetComponent<Renderer>();
            paneRenderer.shadowCastingMode=ShadowCastingMode.Off;
            paneRenderer.receiveShadows=false;
        }
        private void Cabin121(Transform car,Material paint,Material glass,Material black)
        {
            // Boxy but subtly crowned greenhouse, with a steep hatch and raked windscreen.
            Vector3 A(int s)=>new Vector3(-1.65f,.868f,s*.625f);
            Vector3 B(int s)=>new Vector3(.94f,.865f,s*.627f);
            Vector3 C(int s)=>new Vector3(-1.31f,1.336f,s*.541f);
            Vector3 D(int s)=>new Vector3(.398f,1.343f,s*.540f);
            Vector3 E(int s)=>new Vector3(-1.23f,1.386f,s*.437f);
            Vector3 F(int s)=>new Vector3(.323f,1.393f,s*.437f);
            Panel121("Crowned blue roof panel",car,paint,E(-1),F(-1),F(1),E(1),Vector3.up);
            Panel121("Rear roof rounding",car,paint,C(-1),E(-1),E(1),C(1),Vector3.up);
            Panel121("Front roof rounding",car,paint,F(-1),D(-1),D(1),F(1),Vector3.up);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 outwards=Vector3.forward*side;
                Panel121("Rounded roof shoulder",car,paint,C(side),D(side),F(side),E(side),Vector3.up+outwards);
                // Interpolate matching side-window edges, with a genuine centre pillar.
                Vector3 bottomMid=Vector3.Lerp(A(side),B(side),.33f);
                Vector3 topMid=Vector3.Lerp(C(side),D(side),.34f);
                Window121(car,"Rear quarter window",paint,glass,black,C(side),topMid,bottomMid,A(side),outwards,.028f);
                Window121(car,"Long front door window",paint,glass,black,topMid,D(side),B(side),bottomMid,outwards,.024f);
                var edge=new List<Vector3>{C(side)+Vector3.up*.005f,D(side)+Vector3.up*.005f};
                Tube121("Roof drip rail",car,edge,.008f,paint,6);
            }
            Window121(car,"Wide front windscreen",paint,glass,black,D(-1),D(1),B(1),B(-1),Vector3.right,.035f);
            Window121(car,"Rear hatch window",paint,glass,black,C(1),C(-1),A(-1),A(1),Vector3.left,.040f);
            // Wipers remain inside the windscreen outline and follow its rake.
            Vector3 Front(float t,float z)
            {
                Vector3 p=Vector3.Lerp(B(1),D(1),t);
                return new Vector3(p.x+.006f,p.y+.004f,z);
            }
            foreach(float pivot in new[]{-.31f,.19f})
            {
                Tube121("Wiper arm",car,new List<Vector3>{Front(.072f,pivot),Front(.18f,pivot+.105f)},.008f,black,6);
                Tube121("Windscreen rubber wiper blade",car,new List<Vector3>{Front(.18f,pivot-.09f),Front(.19f,pivot+.23f)},.007f,black,6);
            }
            Vector3 rearLow=Vector3.Lerp(A(1),C(1),.13f), rearHigh=Vector3.Lerp(A(1),C(1),.40f);
            Tube121("Rear hatch wiper",car,new List<Vector3>{new Vector3(rearLow.x-.009f,rearLow.y,.05f),
                new Vector3(rearHigh.x-.009f,rearHigh.y,-.11f)},.007f,black,6);
        }

        private void Wheel121(Transform car,Vector3 wheel,int side,Material tyre,Material tread,Material alloy,Material trim)
        {
            // Rounded toroidal tyre section, with a concave sidewall and tread shoulder.
            Vector2[] profile={new Vector2(.177f,-.075f),new Vector2(.215f,-.092f),
                new Vector2(.264f,-.086f),new Vector2(.289f,-.062f),new Vector2(.295f,-.042f),
                new Vector2(.295f,.042f),new Vector2(.289f,.062f),new Vector2(.264f,.086f),
                new Vector2(.215f,.092f),new Vector2(.177f,.075f)};
            var v=new List<Vector3>();var t=new List<int>();const int steps=48;
            int n=profile.Length;
            for(int i=0;i<steps;i++)
            {
                float a=i*2*Mathf.PI/steps;
                for(int j=0;j<n;j++)
                {
                    float r=profile[j].x;
                    v.Add(wheel+new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),profile[j].y));
                    if(j==n-1)continue;
                    int first=i*n+j,next=((i+1)%steps)*n+j;
                    t.AddRange(new[]{first, next,first+1,next,next+1,first+1});
                }
            }
            MeshPart121("Rounded tyre carcass",car,tyre,v,t);
            // Circumferential grooves plus small patterned tread ribs: real recessed-looking details.
            foreach(float z in new[]{-.038f,0,.038f})
            {
                var groove=new List<Vector3>();
                for(int i=0;i<=steps;i++){float a=i*2*Mathf.PI/steps;
                    groove.Add(wheel+new Vector3(.295f*Mathf.Cos(a),.295f*Mathf.Sin(a),z));}
                Tube121("Circumferential tyre groove",car,groove,.0034f,tread,4);
            }
            for(int j=0;j<32;j++)
            {
                float a=j*2*Mathf.PI/32f;
                var groove=new List<Vector3>();
                for(int k=0;k<3;k++)
                {
                    float z=(k-1)*.059f;
                    float r=k==1?.296f:.289f;
                    float angle=a+(k-1)*.046f;
                    groove.Add(wheel+new Vector3(r*Mathf.Cos(angle),r*Mathf.Sin(angle),z));
                }
                Tube121("Tread chevron",car,groove,.0029f,tread,4);
            }
            AxisWheel("Pressed steel rim outer flange",car,wheel+Vector3.forward*side*.084f,.360f,.012f,alloy);
            AxisWheel("Recessed dark rim",car,wheel+Vector3.forward*side*.099f,.324f,.008f,trim);
            AxisWheel("Dished silver wheel cover",car,wheel+Vector3.forward*side*.108f,.284f,.013f,alloy);
            for(int j=0;j<8;j++)
            {
                float a=j*2*Mathf.PI/8;
                Vector3 p=wheel+new Vector3(.111f*Mathf.Cos(a),.111f*Mathf.Sin(a),side*.123f);
                Shape("Recessed wheel cover vent",PrimitiveType.Sphere,car,p,new Vector3(.043f,.025f,.012f),trim)
                    .transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90);
            }
            AxisWheel("Wheel cover centre",car,wheel+Vector3.forward*side*.122f,.138f,.008f,alloy);
            for(int j=0;j<4;j++)
            {
                float a=j*Mathf.PI*.5f+.31f;
                Vector3 p=wheel+new Vector3(.049f*Mathf.Cos(a),.049f*Mathf.Sin(a),side*.133f);
                AxisWheel("Wheel fastening nut",car,p,.019f,.0045f,trim);
            }
        }
    }
}
