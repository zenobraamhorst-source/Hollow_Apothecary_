using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private Material homeOak, homeLinen, homeGreen, homeClay, homeChina, homeBrass, homeBlue;

        private Material studioPaneling, studioPartition, studioWalnut, studioVeneer, studioDarkTrim;
        private Material linen125, duvet125, wool125, curtain125, rug125;

        private void StudioWoodFinishes()
        {
            Texture oak = SurfaceTexture("StudioOakPanels") ?? homeOak.mainTexture;
            Texture walnut = SurfaceTexture("StudioWalnut") ?? homeOak.mainTexture;
            studioPaneling = MakeMaterial(new Color32(228,243,255,255), .19f, oak);
            studioPartition = MakeMaterial(new Color32(184,210,220,255), .21f, oak);
            studioWalnut = MakeMaterial(new Color32(227,235,243,255), .34f, walnut);
            studioVeneer = MakeMaterial(Color.white, .37f, walnut);
            studioDarkTrim = MakeMaterial(new Color32(154,157,166,255), .29f, walnut);
        }

        // Project all sections in the same room coordinates, including the bathroom header.
        // Ten boards per two metres, with a single run from skirting to ceiling.
        private void StudioWall(string title, Vector3 at, Vector3 size, Material finish)
        {
            var wall = Solid(title, studio, at, size, finish);
            var mesh = wall.GetComponent<MeshFilter>().mesh; // Per-instance copy of the cube.
            runtimeAssets.Add(mesh);
            if (!mesh.isReadable) return;
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; ++i)
            {
                Vector3 p = at + Vector3.Scale(vertices[i], size);
                Vector3 n = normals[i];
                float across = Mathf.Abs(n.x) > .5f ? p.z : p.x;
                float along = Mathf.Abs(n.y) > .5f ? p.z : p.y;
                uv[i] = new Vector2(across * .5f + .035f, along / 2.7f);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
        }

        // The beveled fronts have their own meshes. Cut each from a different
        // area of the same sheet so adjacent doors don't repeat a knot.
        private void StudioWoodFront(string title, Transform parent, Vector3 at, Vector3 size,
            float edge, Material finish, Vector2 centre)
        {
            var front = BeveledBlock(title, parent, at, size, edge, finish);
            Mesh mesh = front.GetComponent<MeshFilter>().sharedMesh;
            Vector2[] uv = mesh.uv;
            for (int i = 0; i < uv.Length; ++i)
                uv[i] = centre + (uv[i] - new Vector2(.5f,.5f)) * .56f;
            mesh.uv = uv;
            mesh.RecalculateTangents();
        }

        private static GameObject StudioRound(string name, Transform parent, Vector3 pos, float diameter,
            float height, Material material)
        {
            return Shape(name, PrimitiveType.Cylinder, parent, pos, new Vector3(diameter, height*.5f, diameter), material);
        }

        private Light StudioLight(string title, Vector3 pos, Color color, float power, float radius)
        {
            Light bulb = Node(title, studio, pos).AddComponent<Light>();
            bulb.type = LightType.Point;
            bulb.color = color;
            bulb.intensity = power * brightness;
            bulb.range = radius;
            bulb.renderMode = LightRenderMode.ForcePixel;
            return bulb;
        }

        private void BuildStudio()
        {
            // Completely enclosed set far beyond the arrival camera and the pharmacy road.
            studioBrightness = brightness;
            studio = Node("Home | November 19", transform, new Vector3(180, 0, 180)).transform;
            GameObject walker = Node("Studio footsteps", studio, StudioFeet);
            walker.layer = 2;
            studioWalker = walker.AddComponent<CharacterController>();
            studioWalker.enabled = false;
            studioWalker.height = 1.77f;
            studioWalker.center = new Vector3(0, .885f, 0);
            studioWalker.radius = .245f;
            studioWalker.skinWidth = .023f;
            studioWalker.stepOffset = .16f;
            studioWalker.minMoveDistance = 0f;

            homeOak = MakeMaterial(new Color32(184,139,92,255), .32f, SurfaceTexture("ApothecaryOak") ?? wood.mainTexture);
            homeLinen = MakeMaterial(new Color32(221,205,173,255), .095f, floor.mainTexture);
            homeGreen = MakeMaterial(new Color32(80,113,102,255), .23f, floor.mainTexture);
            homeClay = MakeMaterial(new Color32(148,68,46,255), .12f, floor.mainTexture);
            homeChina = MakeMaterial(new Color32(226,224,200,255), .56f);
            homeBrass = MakeMaterial(new Color32(232,176,77,255), .47f, null,.31f,.08f);
            homeBlue = MakeMaterial(new Color32(42,65,84,255),.38f,null,0,.49f);
            StudioWoodFinishes();
            linen125 = Fabric125("Linen125", new Color(.86f,.86f,.82f), .12f);
            duvet125 = Fabric125("Duvet125", new Color(.53f,.68f,.61f), .16f);
            wool125 = Fabric125("Wool125", new Color(.76f,.51f,.37f), .11f);
            curtain125 = Fabric125("Curtain125", new Color(.80f,.68f,.64f), .19f);
            rug125 = Fabric125("Rug125", Color.white, .09f);
            Material ceilingPlaster = MakeMaterial(new Color32(193,175,144,255), .12f, plaster.mainTexture);
            Solid("Subfloor",studio,new Vector3(0,-.08f,0),new Vector3(6.7f,.16f,5.9f),darkWood);
            for (int n=0; n<29; n++)
            {
                float seam = -1.72f + ((n*7)%11)*.34f;
                float z = -2.80f + .2f*n;
                Cube("Oak strip",studio,new Vector3((seam-3.3f)/2,.001f,z),new Vector3(3.296f+seam,.005f,.197f),homeOak);
                Cube("Oak strip",studio,new Vector3((seam+3.3f)/2,.001f,z),new Vector3(3.296f-seam,.005f,.197f),homeOak);
            }
            Cube("Plaster ceiling",studio,new Vector3(0,2.77f,0),new Vector3(6.7f,.14f,5.95f),ceilingPlaster);
            foreach (int side in new[]{-1,1})
            {
                StudioWall("Side wall",new Vector3(3.37f*side,1.35f,0),new Vector3(.14f,2.7f,5.9f),studioPaneling);
                if(side<0)
                    StudioWall("End wall",new Vector3(0,1.35f,-2.97f),new Vector3(6.6f,2.7f,.14f),studioPaneling);
                else
                {
                    // True opening: no opaque wall or skyline immediately behind the pane.
                    StudioWall("Window left wall",new Vector3(-3.13f,1.35f,2.97f),new Vector3(.34f,2.7f,.14f),studioPaneling);
                    StudioWall("Window right wall",new Vector3(.97f,1.35f,2.97f),new Vector3(4.66f,2.7f,.14f),studioPaneling);
                    StudioWall("Window lower wall",new Vector3(-2.16f,.546f,2.97f),new Vector3(1.60f,1.092f,.14f),studioPaneling);
                    StudioWall("Window header",new Vector3(-2.16f,2.596f,2.97f),new Vector3(1.60f,.208f,.14f),studioPaneling);
                }
                foreach (float y in new[]{.065f,2.645f})
                {
                    Cube("Side moulding",studio,new Vector3(3.272f*side,y,0),new Vector3(.056f,.112f,5.8f),darkWood);
                    Cube("End moulding",studio,new Vector3(0,y,2.872f*side),new Vector3(6.6f,.112f,.056f),darkWood);
                }
            }
            Rug125("Woven area rug",studio,new Vector3(-.25f,.015f,.1f),new Vector3(2.42f,.018f,2.92f));
            StudioBed();
            StudioWindow();
            StudioDesk();
            Board92();
            StudioKitchen();
            StudioBathroom();
            StudioExit();

            StudioRound("Ceiling rose",studio,new Vector3(-.68f,2.66f,.15f),.31f,.07f,brass);
            StudioRound("Pendant flex",studio,new Vector3(-.68f,2.54f,.15f),.014f,.25f,rubber);
            Shape("Opal pendant",PrimitiveType.Sphere,studio,new Vector3(-.68f,2.405f,.15f),new Vector3(.40f,.21f,.40f),glow);
            Light main = StudioLight("Pendant light",new Vector3(-.68f,2.25f,.15f),new Color32(255,215,164,255),3.7f,6.8f);
            main.shadows = LightShadows.Soft;
            main.shadowStrength = .63f;
            main.shadowNearPlane = .17f;
            main.shadowBias = .032f;
            main.shadowNormalBias = .06f;
            StudioLight("Window fill",new Vector3(.12f,1.99f,2.43f),new Color32(126,164,216,255),1.6f,4.4f);
            StudioLight("Reflected light",new Vector3(-1.85f,1.44f,-1.69f),new Color32(220,179,146,255),1.06f,4.25f);
        }

        private void StudioBed()
        {
            Transform bed = Node("Single bed",studio,new Vector3(-2.51f,0,-1.64f)).transform;
            var support=Solid("Bedstead",bed,new Vector3(0,.176f,0),new Vector3(1.38f,.34f,2.21f),darkWood);
            support.GetComponent<Renderer>().enabled=false;
            BeveledBlock("Walnut bed base",bed,new Vector3(0,.20f,0),new Vector3(1.40f,.25f,2.22f),.027f,studioWalnut);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                BeveledBlock("Bed foot",bed,new Vector3(x*.58f,.065f,z*.93f),new Vector3(.115f,.13f,.115f),.014f,studioDarkTrim);
            BeveledBlock("Rounded walnut headboard",bed,new Vector3(0,.56f,-1.105f),new Vector3(1.46f,1.12f,.10f),.035f,studioWalnut);
            BeveledBlock("Inset headboard",bed,new Vector3(0,.70f,-1.044f),new Vector3(1.32f,.60f,.036f),.012f,studioVeneer);
            BeveledBlock("Fitted linen mattress",bed,new Vector3(0,.422f,0),new Vector3(1.35f,.239f,2.154f),.060f,linen125);
            var mattressSeam=new List<Vector3>();
            for(int i=0;i<=64;i++)
            {
                float a=i*2*Mathf.PI/64;
                mattressSeam.Add(new Vector3(.650f*SignedPow125(Mathf.Cos(a),.16f),.477f,1.052f*SignedPow125(Mathf.Sin(a),.16f)));
            }
            Tube121("Mattress piping",bed,mattressSeam,.004f,linen125,6);
            Transform pillow=Node("Soft linen pillow",bed,new Vector3(.015f,.602f,-.742f)).transform;
            pillow.localRotation=Quaternion.Euler(0,-5,0);
            Pillow125(pillow);
            Duvet125(bed,false);
            Duvet125(bed,true);

            Transform shelf = Node("Bedside chest",studio,new Vector3(-2.886f,0,.002f)).transform;
            Solid("Bedside chest",shelf,new Vector3(0,.29f,0),new Vector3(.65f,.58f,.64f),wood);
            for(int n=0;n<2;n++)
            {
                BeveledBlock("Drawer",shelf,new Vector3(.337f,.17f+n*.26f,0),new Vector3(.04f,.247f,.601f),.013f,homeOak);
                Shape("Drawer pull",PrimitiveType.Sphere,shelf,new Vector3(.372f,.17f+n*.26f,0),Vector3.one*.054f,brass);
            }
            BeveledBlock("Clock radio",shelf,new Vector3(0,.675f,0),new Vector3(.19f,.18f,.346f),.032f,iron);
            Cube("Display",shelf,new Vector3(.096f,.68f,0),new Vector3(.009f,.113f,.278f),rubber);
            Material digits = MakeMaterial(new Color32(235,77,41,255),.18f,null,0,1.4f);
            // Seven-segment clock, facing the bed's open side.
            int[] time = { 0x5b, 0x06, 0x6d, 0x3f };
            for(int digit=0;digit<4;digit++)
            for(int seg=0;seg<7;seg++)
            {
                if((time[digit] & (1<<seg))==0) continue;
                float z = (digit-1.5f)*.057f + (digit<2 ? -.007f : .007f);
                bool vertical = seg!=0 && seg!=3 && seg!=6;
                if(vertical) z += (seg==1 || seg==2) ? .017f : -.017f;
                float y = seg==0 ? .036f : seg==3 ? -.036f : seg==6 ? 0 : (seg==1 || seg==5) ? .018f : -.018f;
                Cube("LED",shelf,new Vector3(.102f,.68f+y,z),new Vector3(.003f,vertical ? .028f : .005f,vertical ? .005f : .028f),digits);
            }
            foreach(int s in new[]{-1,1}) Cube("LED",shelf,new Vector3(.102f,.68f+s*.014f,0),Vector3.one*.006f,digits);
        }

        private Material Fabric125(string texture,Color tint,float gloss)
        {
            Material fabric=MakeMaterial(tint,gloss,SurfaceTexture(texture));
            ApplySurfaceNormal(fabric,texture+"N",.53f,Vector2.one);
            return fabric;
        }

        private void Rug125(string name,Transform parent,Vector3 position,Vector3 size)
        {
            var obj=BeveledBlock(name,parent,position,size,.004f,rug125);
            Mesh mesh=obj.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] p=mesh.vertices;
            var uv=new Vector2[p.Length];
            for(int i=0;i<p.Length;i++)uv[i]=new Vector2(p[i].x/size.x+.5f,p[i].z/size.z+.5f);
            mesh.uv=uv;mesh.RecalculateTangents();
        }

        private static float SignedPow125(float a,float exponent)
            => Mathf.Sign(a)*Mathf.Pow(Mathf.Abs(a),exponent);

        private void Pillow125(Transform parent)
        {
            const int rings=22, segments=48;
            var p=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            p.Add(new Vector3(0,-.064f,0));uv.Add(new Vector2(.5f,0));
            for(int r=1;r<rings;r++)
            {
                float lat=-Mathf.PI*.5f+Mathf.PI*r/rings;
                float radius=Mathf.Pow(Mathf.Max(0,Mathf.Cos(lat)),.43f);
                for(int j=0;j<=segments;j++)
                {
                    float a=2*Mathf.PI*j/segments;
                    float x=.441f*radius*SignedPow125(Mathf.Cos(a),.59f);
                    float z=.242f*radius*SignedPow125(Mathf.Sin(a),.57f);
                    float height=.075f*Mathf.Sin(lat);
                    float corner=Mathf.Clamp01(Mathf.Abs(x)/.441f)*Mathf.Clamp01(Mathf.Abs(z)/.242f);
                    height+=.008f*corner*Mathf.Sin(a*5+lat);
                    height-=.012f*Mathf.Max(0,Mathf.Sin(lat))*Mathf.Exp(-11*(x*x+z*z));
                    p.Add(new Vector3(x,height,z));uv.Add(new Vector2(j/(float)segments,r/(float)rings));
                }
            }
            int top=p.Count;p.Add(new Vector3(0,.063f,0));uv.Add(new Vector2(.5f,1));
            for(int j=0;j<segments;j++)
            {
                faces.AddRange(new[]{0,1+j,2+j});
                for(int r=0;r<rings-2;r++)
                {
                    int a=1+r*(segments+1)+j,b=a+segments+1;
                    faces.AddRange(new[]{a,b,a+1,a+1,b,b+1});
                }
                int t=1+(rings-2)*(segments+1)+j;
                faces.AddRange(new[]{t,top,t+1});
            }
            Mesh m=new Mesh{name="Shaped pillow",vertices=p.ToArray(),uv=uv.ToArray(),triangles=faces.ToArray()};
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();runtimeAssets.Add(m);
            AttachMesh(Node("Woven pillowcase",parent,Vector3.zero),m,linen125);
            var seam=new List<Vector3>();
            for(int j=0;j<=64;j++)
            {
                float a=j*Mathf.PI*2/64;
                seam.Add(new Vector3(.441f*SignedPow125(Mathf.Cos(a),.59f),0,.242f*SignedPow125(Mathf.Sin(a),.57f)));
            }
            Tube121("Pillow stitched edge",parent,seam,.0037f,linen125,6);
        }

        private static float BedRipple125(float x,float z)
        {
            // Irregular softly overlapping folds rather than a repeating corrugation.
            return .014f*Mathf.Sin(x*9.3f+z*4.7f)+.008f*Mathf.Sin(x*18.1f-z*8.6f)
                +.019f*Mathf.Exp(-45f*(x+.26f+.17f*Mathf.Sin(3*z))*(x+.26f+.17f*Mathf.Sin(3*z)));
        }

        private void Duvet125(Transform bed,bool throwBlanket)
        {
            int nx=45,nz=throwBlanket?19:45;
            var pts=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            int count=nx*nz;
            for(int layer=0;layer<2;layer++)
            for(int j=0;j<nz;j++)for(int i=0;i<nx;i++)
            {
                float u=i/(float)(nx-1),v=j/(float)(nz-1);
                float x=(u*2-1)*(throwBlanket?.76f:.82f);
                float z=Mathf.Lerp(throwBlanket?.61f:-.405f,throwBlanket?1.00f:1.215f,v);
                z+=.018f*Mathf.Sin(5.1f*x+v)*Mathf.Sin(Mathf.PI*v*.5f)+.008f*Mathf.Sin(12*x);
                float side=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.674f,throwBlanket?.76f:.82f,Mathf.Abs(x)));
                float foot=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.075f,1.205f,z));
                float fold=throwBlanket?0:.025f*Mathf.Exp(-370f*(z+.29f)*(z+.29f));
                float y=(throwBlanket?.666f:.592f)+BedRipple125(x,z)+fold
                    -Mathf.Max(side*(throwBlanket?.17f:.24f),foot*.22f);
                if(layer==1)y-=throwBlanket?.016f:.028f;
                pts.Add(new Vector3(x,y,z));uv.Add(new Vector2(u,v));
                if(i==0||j==0)continue;
                int a=layer*count+(j-1)*nx+i-1,b=a+nx;
                if(layer==0)faces.AddRange(new[]{a,b,a+1,a+1,b,b+1});
                else faces.AddRange(new[]{a,a+1,b,a+1,b+1,b});
            }
            // Closed perimeter keeps the drape from being paper-thin from below.
            var perimeter=new List<int>();
            for(int i=0;i<nx;i++)perimeter.Add(i);
            for(int j=1;j<nz;j++)perimeter.Add(j*nx+nx-1);
            for(int i=nx-2;i>=0;i--)perimeter.Add((nz-1)*nx+i);
            for(int j=nz-2;j>0;j--)perimeter.Add(j*nx);
            for(int i=0;i<perimeter.Count;i++)
            {
                int a=perimeter[i],b=perimeter[(i+1)%perimeter.Count];
                faces.AddRange(new[]{a,b,a+count,b,b+count,a+count});
            }
            Mesh m=new Mesh{name=throwBlanket?"Folded wool blanket":"Full draped duvet",vertices=pts.ToArray(),uv=uv.ToArray(),triangles=faces.ToArray()};
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();runtimeAssets.Add(m);
            Material cloth=throwBlanket?wool125:duvet125;
            AttachMesh(Node(m.name,bed,Vector3.zero),m,cloth);
            var hem=new List<Vector3>();foreach(int i in perimeter)hem.Add(pts[i]-Vector3.up*.005f);
            hem.Add(hem[0]);Tube121("Sewn fabric hem",bed,hem,.0032f,cloth,5);
        }

        private void Curtain125(Transform window,int side)
        {
            const int nx=37,ny=26;
            var p=new List<Vector3>();var uv=new List<Vector2>();var f=new List<int>();
            int count=nx*ny;
            for(int layer=0;layer<2;layer++)
            for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
            {
                float u=i/(float)(nx-1),v=j/(float)(ny-1);
                float x=(side<0?-1.60f:1.03f)+u*.57f;
                float fold=.060f*Mathf.Cos(u*6*Mathf.PI*2+v*.63f)+.010f*Mathf.Sin(u*11+v*5);
                float y=.75f-1.69f*v+.013f*Mathf.Sin(13*u)*v*v;
                p.Add(new Vector3(x,y,-.235f+fold+(layer==0?0:.009f)));
                uv.Add(new Vector2(u,v));
                if(i==0||j==0)continue;
                int a=layer*count+(j-1)*nx+i-1,b=a+nx;
                if(layer==0)f.AddRange(new[]{a,a+1,b,a+1,b+1,b});
                else f.AddRange(new[]{a,b,a+1,a+1,b,b+1});
            }
            Mesh m=new Mesh{name="Gathered curtain",vertices=p.ToArray(),uv=uv.ToArray(),triangles=f.ToArray()};
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();runtimeAssets.Add(m);
            AttachMesh(Node("Gathered woven curtain",window,Vector3.zero),m,curtain125);
            for(int i=0;i<7;i++)
                StudioRound("Curtain ring",window,new Vector3((side<0?-1.59f:1.03f)+i*.09f,.78f,-.22f),.046f,.024f,brass);
        }

        private void StudioWindow()
        {
            Transform w=Node("Rain on the upstairs window",studio,new Vector3(-2.16f,1.792f,2.97f)).transform;
            w.localScale=new Vector3(.65f,1,1);
            Material frame=studioWalnut;
            foreach(int side in new[]{-1,1})
            {
                BeveledBlock("Window jamb",w,new Vector3(side*1.225f,0,0),new Vector3(.14f,1.54f,.24f),.018f,frame);
                BeveledBlock("Window jamb",w,new Vector3(0,side*.714f,0),new Vector3(2.45f,.13f,.24f),.018f,frame);
                BeveledBlock("Interior timber casing",w,new Vector3(side*1.31f,0,-.101f),new Vector3(.13f,1.62f,.075f),.013f,studioVeneer);
            }
            BeveledBlock("Upper casing",w,new Vector3(0,.785f,-.101f),new Vector3(2.72f,.125f,.075f),.013f,studioVeneer);
            BeveledBlock("Deep window sill",w,new Vector3(0,-.775f,-.115f),new Vector3(2.82f,.085f,.36f),.017f,studioVeneer);
            BeveledBlock("Central sash",w,new Vector3(0,0,-.052f),new Vector3(.090f,1.37f,.105f),.012f,frame);
            BeveledBlock("Horizontal sash",w,new Vector3(0,0,-.057f),new Vector3(2.34f,.085f,.108f),.010f,frame);
            Material glass=Glazing(new Color(.68f,.82f,.87f,.11f),.88f);
            foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})
            {
                GameObject pane=Solid("Clear night glass",w,new Vector3(x*.60f,y*.35f,.014f),new Vector3(1.20f,.68f,.018f),glass);
                pane.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Full collision panel covers the complete opening, even across the sash.
            var bounds=Node("Closed window collision",w,Vector3.zero).AddComponent<BoxCollider>();
            bounds.size=new Vector3(2.49f,1.46f,.10f);
            BeveledBlock("Sash brass catch",w,new Vector3(.075f,-.045f,-.128f),new Vector3(.14f,.041f,.037f),.009f,homeBrass);
            StudioRound("Curtain rod",w,new Vector3(0,.827f,-.23f),.032f,3.22f,brass).transform.localRotation=Quaternion.Euler(0,0,90);
            Curtain125(w,-1);Curtain125(w,1);

            // The same volumetric original woodland assets as the exterior map,
            // behind a real wall opening. The window clone includes its own grove.
            Transform grove=Node("Woodland outside the home",w,new Vector3(0,0,.20f)).transform;
            grove.localScale=new Vector3(1/.65f,1,1);
            Material sky=MakeMaterial(new Color(.066f,.100f,.125f),0,null,0,.60f);
            var backdrop=Cube("Distant night atmosphere",grove,new Vector3(0,2,12.5f),new Vector3(39,23,.12f),sky);
            backdrop.layer=ExteriorLayer;
            backdrop.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var outdoors=Cube("Forest ground",grove,new Vector3(0,-3.15f,7),new Vector3(35,.12f,15),Finish109("Humus"));
            outdoors.layer=ExteriorLayer;
            string[] trees={"Tree115A","Tree115B","Tree115Ash","Tree115C"};
            Vector3[] placements={new Vector3(-2.3f,-3.08f,2.95f),new Vector3(1.85f,-3.08f,4.2f),
                new Vector3(-.18f,-3.08f,7.15f),new Vector3(-4.8f,-3.08f,6.7f),
                new Vector3(4.9f,-3.08f,6.25f),new Vector3(-2.9f,-3.08f,10.1f),
                new Vector3(3.0f,-3.08f,10.4f),new Vector3(.9f,-3.08f,11.4f),
                new Vector3(-7.3f,-3.08f,9.3f),new Vector3(7.5f,-3.08f,8.7f)};
            for(int i=0;i<placements.Length;i++)
            {
                var tree=Place109(trees[i%trees.Length],grove,placements[i]);
                tree.transform.localScale=Vector3.one*(.77f+.08f*(i%4));
                tree.transform.localRotation=Quaternion.Euler(0,29+i*83,0);
                tree.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Light moon=Node("Cool woodland moonlight",grove,new Vector3(-1.5f,4.0f,5.6f)).AddComponent<Light>();
            moon.type=LightType.Point;moon.range=14;moon.intensity=2.1f*brightness;
            moon.color=new Color(.40f,.57f,.76f);moon.cullingMask=1<<ExteriorLayer;
            moon.renderMode=LightRenderMode.ForcePixel;
        }

        private void StudioExit()
        {
            Transform frame = Node("Front door",studio,new Vector3(-.30f,0,-2.80f)).transform;
            // A fixed panel. The door itself is the leave interaction, never a hinged shop door.
            studioDoor = Solid("Leave for work",frame,new Vector3(0,1.051f,0),new Vector3(1.02f,2.102f,.087f),studioWalnut)
                .GetComponent<Collider>();
            foreach(int s in new[]{-1,1})
            {
                Cube("Casing",frame,new Vector3(s*.557f,1.093f,0),new Vector3(.094f,2.186f,.158f),studioDarkTrim);
                foreach(float y in new[]{.509f,1.534f})
                {
                    var cut = new Vector2(s < 0 ? .25f : .75f, y < 1f ? .34f : .66f);
                    StudioWoodFront("Door trim",frame,new Vector3(s*.215f,y,.049f),
                        new Vector3(.376f,.78f,.026f),.009f,studioDarkTrim,cut);
                    StudioWoodFront("Recessed panel",frame,new Vector3(s*.215f,y,.067f),
                        new Vector3(.337f,.742f,.018f),.006f,studioVeneer,cut);
                }
            }
            // Turn the grain along the top of the frame.
            Cube("Lintel",frame,new Vector3(0,2.157f,0),new Vector3(.107f,1.21f,.158f),studioDarkTrim)
                .transform.localRotation = Quaternion.Euler(0,0,90);
            Cube("Lock plate",frame,new Vector3(-.415f,1.01f,.077f),new Vector3(.088f,.209f,.033f),brass);
            Shape("Door knob",PrimitiveType.Sphere,frame,new Vector3(-.415f,1.045f,.137f),Vector3.one*.102f,homeBrass);
            StudioRound("Peephole",frame,new Vector3(0,1.60f,.053f),.044f,.035f,brass)
                .transform.localRotation=Quaternion.Euler(90,0,0);
            Cube("Coir mat",frame,new Vector3(0,.013f,.46f),new Vector3(1.157f,.018f,.655f),paintLabel);
        }
    }
}
