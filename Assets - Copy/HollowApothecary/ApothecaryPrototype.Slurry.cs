using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private Transform hopperPivot, hopperShell;
        private GameObject slurryTop, slurryPool, pourStream;
        private Mesh contentsMesh, pourMesh, poolMesh124;
        private Vector3[] slurryRest, slurryPoints, pourPoints, poolRest124, poolPose124;
        private Vector3 cartStart, cartEnd;
        private Quaternion cartFacing, tippedFacing;
        private Light spillLight;
        private Material slurryMaterial;
        private bool framePour, pouredSound;
        private float movingSlurry;
        private const int SlurrySteps=44, PourRings=17, PourSides=12;
        private static readonly Vector3 HopperAxis=new Vector3(0,.35f,.435f);

        // Shared relief field for the colour map and the actual surface. Every texel has
        // a substrate, including the low channels between the brighter fragments.
        private static float ClotField(float u,float v)
        {
            float x=8.3f*u+1.3f*Mathf.PerlinNoise(u*6+31,v*6);
            float y=9.6f*v+1.1f*Mathf.PerlinNoise(u*7,v*7+17);
            float lobe=Mathf.PerlinNoise(x+5,y+9);
            float grain=Mathf.PerlinNoise(x*3.4f,y*3.4f);
            return Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.46f,.70f,lobe+.27f*(grain-.5f)));
        }

        private Texture2D BuildSlurryMap()
        {
            const int n=256;
            Texture2D map=new Texture2D(n,n,TextureFormat.RGBA32,true);
            map.name="Remnant marbling";
            map.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[n*n];
            var dark=new Color32(67,14,20,255);
            var red=new Color32(155,41,40,255);
            var pale=new Color32(211,121,96,255);
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=x/(n-1f),v=y/(n-1f);
                float body=ClotField(u,v);
                float fibre=Mathf.PerlinNoise(47*u,87*v+6*Mathf.PerlinNoise(14*u,13*v));
                float veins=Mathf.PerlinNoise(19*u+2*fibre,17*v);
                Color baseTone=Color.Lerp(dark,red,.12f+.65f*body+.32f*veins);
                Color colour=Color.Lerp(baseTone,pale,Mathf.InverseLerp(.55f,.83f,veins)*(.25f+.57f*body));
                colour*=.71f+.55f*fibre;
                colour.a=1;
                pixels[y*n+x]=colour;
            }
            map.SetPixels32(pixels); map.Apply(true,true); runtimeAssets.Add(map);
            return map;
        }

        private void BuildOpenHopper(Material enamel,Material oxide)
        {
            for(int i=0;i<2;i++){
                float side=i==0?-1:1;
                Cube("Side chassis",wasteTank,new Vector3(.425f*side,.228f,0),new Vector3(.095f,.064f,.90f),Finish109("Tar"));
                Cube("Hopper sill",wasteTank,new Vector3(.395f*side,.296f,0),new Vector3(.13f,.043f,.84f),oxide);
                doors108[i]=Node("Bottom hatch",wasteTank,new Vector3(.31f*side,.296f,0)).transform;
                Cube("Hinged leaf",doors108[i],new Vector3(-side*.155f,0,0),new Vector3(.31f,.044f,.82f),oxide);
                Cube("Hinge",doors108[i],Vector3.zero,new Vector3(.042f,.048f,.85f),Finish109("Oxide"));
            }
            hopperPivot=Node("Fixed chassis",wasteTank,HopperAxis).transform;
            hopperShell=Node("Open hopper",hopperPivot,-HopperAxis).transform;
            for(int s=-1;s<=1;s+=2)
            {
                BeveledBlock("Side panel",hopperShell,new Vector3(.457f*s,.678f,0),new Vector3(.04f,.764f,.87f),.008f,enamel);
                BeveledBlock("End panel",hopperShell,new Vector3(0,.678f,.417f*s),new Vector3(.88f,.764f,.041f),.008f,enamel);
                foreach(float y in new[]{.325f,.96f,1.052f})
                {
                    Cube("Folded rim",hopperShell,new Vector3(.464f*s,y,0),new Vector3(.062f,.038f,.92f),Finish109("Tar"));
                    Cube("Folded rim",hopperShell,new Vector3(0,y,.425f*s),new Vector3(.873f,.038f,.058f),Finish109("Tar"));
                }
                for(int i=-3;i<=3;i++)
                {
                    Cube("Stamped rib",hopperShell,new Vector3(i*.122f,.574f,.437f*s),new Vector3(.035f,.43f,.023f),enamel);
                }
                for(int corner=-1;corner<=1;corner+=2)
                {
                    Cube("Riveted post",hopperShell,new Vector3(.456f*s,.686f,.414f*corner),new Vector3(.061f,.75f,.071f),oxide);
                    Cube("Grip bracket",hopperShell,new Vector3(.4f*corner,.94f,.49f*s),new Vector3(.042f,.048f,.136f),Finish109("Tar"));
                }
                Cube("Rubber handrail",hopperShell,new Vector3(0,.94f,s*.55f),new Vector3(.89f,.045f,.055f),rubber);
                AxisWheel("Hopper trunnion",wasteTank,HopperAxis+Vector3.right*.486f*s,.105f,.034f,Finish109("Oxide"));
            }
            slurryMaterial=MakeMaterial(Color.white,.53f,BuildSlurryMap());
            slurryMaterial.EnableKeyword("_EMISSION");
            slurryMaterial.SetTexture("_EmissionMap",slurryMaterial.mainTexture);
            slurryMaterial.SetColor("_EmissionColor",new Color(.066f,.032f,.028f));
            slurryTop=SlurrySurface("Ground contents",hopperShell,false);
            slurryPool=SlurrySurface("Pooled slurry",room.transform,true);
            pourStream=Node("Bottom discharge",room.transform,Vector3.zero);
            pourMesh=new Mesh {name="Falling slurry"};
            runtimeAssets.Add(pourMesh);
            pourMesh.MarkDynamic();
            pourPoints=new Vector3[PourRings*(PourSides+1)];
            var uv=new Vector2[pourPoints.Length];
            var triangles=new int[(PourRings-1)*PourSides*6];
            int k=0;
            for(int i=0;i<PourRings;i++)
            for(int j=0;j<=PourSides;j++)
            {
                int a=i*(PourSides+1)+j, b=a+PourSides+1;
                uv[a]=new Vector2(j/(float)PourSides,i/(float)(PourRings-1));
                if(i==PourRings-1 || j==PourSides) continue;
                triangles[k++]=a; triangles[k++]=a+1; triangles[k++]=b;
                triangles[k++]=a+1; triangles[k++]=b+1; triangles[k++]=b;
            }
            pourMesh.vertices=pourPoints; pourMesh.uv=uv; pourMesh.triangles=triangles;
            AttachMesh(pourStream,pourMesh,slurryMaterial);
            spillLight=PutLight("Clearing spill glint",LightType.Point,WasteSite,new Color(.74f,.79f,.91f),0f,5.6f);
            spillLight.cullingMask=1<<ExteriorLayer;
            ResetPour();
        }

        private GameObject SlurrySurface(string title,Transform parent,bool pooled)
        {
            var obj=Node(title,parent,Vector3.zero);
            var mesh=new Mesh {name=title};
            runtimeAssets.Add(mesh);
            const int n=SlurrySteps;
            var pts=new Vector3[(n+1)*(n+1)];
            var uv=new Vector2[pts.Length];
            var faces=new int[6*n*n];
            int k=0;
            for(int i=0;i<=n;i++)
            for(int j=0;j<=n;j++)
            {
                int a=i*(n+1)+j,b=a+n+1;
                float u=j/(float)n,v=i/(float)n,x=u*2-1,z=v*2-1;
                float lumps=.046f*ClotField(u,v)+.018f*Mathf.PerlinNoise(27*u,27*v);
                if(pooled)
                {
                    float r=Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
                    float spread=1.38f+.25f*Mathf.PerlinNoise(x*3+5,z*3+3);
                    float h=(1-r*r)*(.10f+2.6f*lumps)-.026f*r*r;
                    pts[a]=new Vector3(x*Mathf.Sqrt(1-z*z*.5f)*spread,h,z*Mathf.Sqrt(1-x*x*.5f)*spread*.9f);
                }
                else pts[a]=new Vector3(.439f*x,lumps-.033f,.399f*z);
                uv[a]=new Vector2(u,v);
                if(i==n || j==n) continue;
                faces[k++]=a; faces[k++]=b; faces[k++]=a+1;
                faces[k++]=a+1; faces[k++]=b; faces[k++]=b+1;
            }
            if(!pooled)
            {
                mesh.MarkDynamic(); contentsMesh=mesh;
                slurryRest=pts; slurryPoints=new Vector3[pts.Length];
            }
            else
            {
                mesh.MarkDynamic();poolMesh124=mesh;
                poolRest124=pts;poolPose124=new Vector3[pts.Length];
            }
            mesh.vertices=pts; mesh.uv=uv; mesh.triangles=faces;
            mesh.RecalculateNormals(); mesh.RecalculateTangents();
            // A flat bind mesh at local y=0 can be culled at the bottom of the view
            // while its displaced vertices at y=1 are still in frame.
            if(!pooled) mesh.bounds=SlurryBounds;
            AttachMesh(obj,mesh,slurryMaterial);
            obj.GetComponent<MeshRenderer>().allowOcclusionWhenDynamic=false;
            return obj;
        }

        private static readonly Bounds SlurryBounds=new Bounds(Vector3.up*.71f,new Vector3(.98f,.88f,.92f));

        private void ResetPour()
        {
            hopperPivot.localRotation=Quaternion.identity;
            slurryPool.SetActive(false); pourStream.SetActive(false);
            slurryTop.SetActive(false); spillLight.enabled=false;
            movingSlurry=0f;
            framePour=pouredSound=false;
        }

        private void RefreshSlurry()
        {
            bool filled=tankLoad>0 && tankPhase!=TankPhase.Return && tankPhase!=TankPhase.Fighting;
            slurryTop.SetActive(filled);
            if(filled) ShapeSlurry(0,0,0);
        }

        private void RippleSlurry(float metres)
        {
            if(!slurryTop.activeSelf || (metres<.0001f && movingSlurry<=0)) return;
            movingSlurry=Mathf.MoveTowards(movingSlurry,metres>.0001f?1f:0f,Time.deltaTime*3.4f);
            ShapeSlurry(0,0,movingSlurry);
        }

        private void ShapeSlurry(float drain,float slope,float motion)
        {
            // Only the visible level saturates. Overflow remains in the same collection cycle.
            float full=Mathf.Clamp01(tankLoad/(float)Mathf.Max(1,tankThreshold));
            float level=Mathf.Lerp(.354f+.623f*full,.337f,drain);
            for(int i=0;i<slurryRest.Length;i++)
            {
                Vector3 p=slurryRest[i];
                float ripple=motion*(.022f*Mathf.Sin(7.5f*Time.time+6*p.z)+.012f*Mathf.Sin(11*Time.time+8*p.x));
                float crest=slope*(p.z-.14f)*1.75f;
                p.y=Mathf.Clamp(level+(p.y+ripple+crest)*(1-drain)+slope*drain*(p.z-.29f)*5.8f,.336f,1.049f);
                slurryPoints[i]=p;
            }
            contentsMesh.vertices=slurryPoints;
            contentsMesh.RecalculateNormals();
            contentsMesh.bounds=SlurryBounds;
        }

        private static float PourEase(float start,float end,float t)
            => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(start,end,t));

        private static Vector3 PitGroundPoint124(float x,float z,float lift=0f)
        {
            Vector3 p=WasteSite+new Vector3(x,0,z);
            p.y=Earth108(p)+lift;
            return p;
        }

        private static Vector3 Landing124()=>PitGroundPoint124(-1.12f,-.27f,.021f);
        private static Vector3 FormingSite124()=>PitGroundPoint124(1.10f,-.16f,.018f);

        // A low sliding mass leaves the rail well before it acquires a full-sized body.
        private static Vector3 SlurrySlide124(float age)
        {
            float u=PourEase(1.16f,4.76f,age);
            float x=Mathf.Lerp(-1.12f,1.10f,u);
            float z=Mathf.Lerp(-.27f,-.16f,u)+.21f*Mathf.Sin(Mathf.PI*u);
            return PitGroundPoint124(x,z,.018f);
        }

        // A deterministic, gently curving climb toward the open right-hand edge.
        // This curve does not track the player or cross the railway.
        private static Vector3 ExitCurve124(float t,out Vector3 tangent)
        {
            Vector3 a=new Vector3(1.10f,0,-.16f),b=new Vector3(1.75f,0,-1.39f),
                c=new Vector3(1.76f,0,-3.72f);
            float u=1f-t;
            Vector3 point=a*(u*u)+b*(2f*u*t)+c*(t*t);
            tangent=(2f*u*(b-a)+2f*t*(c-b)).normalized;
            return PitGroundPoint124(point.x,point.z,.018f);
        }

        private void ShapePool124(Vector3 center,float radius,float swell,float settle)
        {
            slurryPool.transform.position=center;
            slurryPool.transform.localScale=Vector3.one;
            // Keep the entire surface on the actual collision terrain rather than
            // floating horizontally through the rails or disappearing into the slope.
            for(int i=0;i<poolRest124.Length;i++)
            {
                Vector3 p=poolRest124[i];
                Vector3 world=center+new Vector3(p.x*radius,0,p.z*radius);
                // Flow down the slope early, then collect horizontally on the wider floor.
                float floor=Earth108(FormingSite124())+.019f;
                float moving=Earth108(world)+.014f;
                float surface=Mathf.Lerp(moving,floor,settle);
                float y=Mathf.Max(Earth108(world)+.008f,surface)+Mathf.Max(0,p.y)*swell;
                poolPose124[i]=new Vector3(p.x*radius,y-center.y,p.z*radius);
            }
            poolMesh124.vertices=poolPose124;
            poolMesh124.RecalculateNormals();poolMesh124.RecalculateBounds();
        }

        private void BeginPour()
        {
            cartStart=wasteTank.position; cartFacing=wasteTank.rotation;
            Vector3 feet=controller.transform.position;
            Vector3 eyeBase=new Vector3(feet.x,WasteSite.y,feet.z);
            cartEnd=Exit108; tippedFacing=Quaternion.identity;
            emergencePoint=FormingSite124();
            slurryPool.transform.position=Landing124();
            tankCollider.enabled=false;
            slurryPool.SetActive(false); pourStream.SetActive(false);
            hopperPivot.localRotation=Quaternion.identity;
            slurryTop.SetActive(true); ShapeSlurry(0,0,0);
            pouredSound=false; framePour=true;
            spillLight.transform.position=emergencePoint+Vector3.up*2.52f+Flat65(eyeBase-emergencePoint).normalized*1.2f;
            spillLight.enabled=true; spillLight.intensity=0f;
        }

        private void FrameEmergence(float t,float growth)
        {
            if(!framePour || screen!=ScreenAt.None) return;
            // A manual look, zoom or step immediately returns full camera control.
            if((t>.06f && Mathf.Abs(Input.GetAxisRaw("Mouse X"))+Mathf.Abs(Input.GetAxisRaw("Mouse Y"))>.025f) ||
                (t>.22f && Mathf.Abs(Input.GetAxisRaw("Horizontal"))+Mathf.Abs(Input.GetAxisRaw("Vertical"))>.1f) || Input.GetMouseButton(1))
            {
                framePour=false; return;
            }
            Vector3 target=t<4.76f?SlurrySlide124(t):remnant.transform.position;
            Vector3 aim=Vector3.Lerp(Drop108+Vector3.up*.15f,
                target+Vector3.up*(.08f+1.07f*growth),PourEase(.51f,2.52f,t));
            Quaternion q=Quaternion.LookRotation(aim-roomCamera.transform.position);
            float blend=1f-Mathf.Exp(-6.8f*Time.deltaTime);
            yaw=Mathf.LerpAngle(yaw,q.eulerAngles.y,blend);
            pitch=Mathf.LerpAngle(pitch,Mathf.DeltaAngle(0,q.eulerAngles.x),blend);
            controller.transform.rotation=Quaternion.Euler(0,yaw,0);
            roomCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }

        private void BottomFlow108(float t){
            Vector3 lip=Drop108+Vector3.up*.29f;
            Vector3 landing=Landing124()-lip;
            pourStream.transform.position=lip;
            float head=PourEase(.27f,.76f,t),tail=PourEase(1.64f,2.11f,t);
            float width=PourEase(.25f,.59f,t)*(1-PourEase(1.46f,2.08f,t));
            for(int i=0;i<PourRings;i++){
                float u=Mathf.Lerp(tail,head,i/(float)(PourRings-1));
                Vector3 at=new Vector3(landing.x*u*u,landing.y*u,landing.z*u*u);
                for(int j=0;j<=PourSides;j++){
                    float a=2*Mathf.PI*j/PourSides;
                    float r=width*(.23f+.038f*Mathf.Sin(23*u-17*t+3*a));
                    pourPoints[i*(PourSides+1)+j]=at+r*new Vector3(Mathf.Cos(a),0,1.2f*Mathf.Sin(a));
                }
            }
            pourMesh.vertices=pourPoints;pourMesh.RecalculateNormals();pourMesh.RecalculateBounds();
        }

        private float AnimatePour(float t)
        {
            float roll=PourEase(2.58f,4.78f,t);
            Vector3 next=Vector3.Lerp(cartStart,cartEnd,roll);
            float travel=Flat65(wasteTank.position-next).magnitude;
            wasteTank.SetPositionAndRotation(next,Quaternion.Slerp(cartFacing,tippedFacing,roll));
            if(travel>.00001f)
                foreach(Transform tyre in tankTyres) tyre.Rotate(Vector3.right,travel*530,Space.Self);
            float open=PourEase(0,.46f,t)*(1-PourEase(2.04f,2.54f,t));
            handle108.localRotation=Quaternion.Euler(-68*PourEase(0,.28f,t),0,0);
            for(int i=0;i<2;i++)doors108[i].localRotation=Quaternion.Euler(0,0,(i==0?-1:1)*86f*open);
            slurryTop.SetActive(t<1.73f);
            if(t<1.73f)ShapeSlurry(PourEase(.21f,1.73f,t),0,.68f);
            pourStream.SetActive(t>.27f && t<2.09f);
            if(pourStream.activeSelf)BottomFlow108(t);
            for(int i=0;i<chunks108.Length;i++){
                float born=.36f+i*.038f,age=t-born;
                var chunk=chunks108[i];
                bool visible=age>=0f && t<5.05f;
                chunk.gameObject.SetActive(visible);
                if(!visible)continue;
                float a=i*2.4f,u=Mathf.Clamp01(age/.62f);
                Vector3 scatter=new Vector3(.15f*Mathf.Sin(a),0,.19f*Mathf.Cos(a));
                Vector3 lip=Drop108+Vector3.up*.24f+scatter;
                Vector3 land=Landing124()+scatter;
                land.y=Earth108(land)+.05f;
                if(u<1f)
                {
                    Vector3 pos=Vector3.Lerp(lip,land,u*u);
                    pos.y=Mathf.Max(pos.y,Earth108(pos)+.045f);
                    chunk.position=pos;
                }
                else
                {
                    Vector3 pool=SlurrySlide124(t-.11f*(i%5))+scatter*(1f+.45f*PourEase(2,4.5f,t));
                    Vector3 pos=Vector3.Lerp(land,pool,PourEase(.62f,1.22f,age));
                    pos.y=Earth108(pos)+.047f;
                    chunk.position=pos;
                }
                float fade=1f-PourEase(4.62f,5.05f,t);
                chunk.localRotation=Quaternion.Euler(age*100,i*65,age*77);
                chunk.localScale=new Vector3(.13f+.033f*(i%4),.15f,.21f)*fade;
            }
            tankCollider.enabled=t>=4.78f && Flat65(controller.transform.position-Exit108).magnitude>.87f;
            if(!pouredSound && t>.47f)
            {
                pouredSound=true;
                blubFeet.PlayOneShot(blubPull[2],.83f);
            }
            float spread=PourEase(.52f,2.25f,t);
            float growth=PourEase(5.42f,8.85f,t);
            float draw=1f-PourEase(6.65f,9.24f,t);
            slurryPool.SetActive(spread>0 && draw>0);
            float radius=spread*(.59f+.41f*draw)*.78f;
            if(slurryPool.activeSelf)
                ShapePool124(SlurrySlide124(t),radius,spread*draw*(.48f+.055f*Mathf.Sin(8*t)),PourEase(4.38f,4.76f,t));
            spillLight.intensity=1.84f*PourEase(.25f,1.1f,t)*(1-PourEase(7.5f,BlubGrowthDuration,t));
            if(t>=BlubGrowthDuration)spillLight.enabled=false;

            // Stand up only after all of the flesh has shifted to the right of the gantry.
            float rise=PourEase(4.76f,8.85f,t);
            remnantRenderer135.enabled=t>=4.76f;
            remnant.transform.localScale=Vector3.Scale(BlubAdultSize,
                new Vector3(.36f+.64f*rise,.25f+.75f*growth,.36f+.64f*rise));
            if(t<9.0f)
            {
                remnant.transform.position=emergencePoint;
                remnant.transform.rotation=Quaternion.LookRotation(Vector3.back);
            }
            else
            {
                float walk=Mathf.Clamp01((t-9.0f)/(BlubGrowthDuration-9.0f));
                remnant.transform.position=ExitCurve124(walk,out Vector3 heading);
                remnant.transform.rotation=Quaternion.Slerp(Quaternion.LookRotation(Vector3.back),
                    Quaternion.LookRotation(heading),PourEase(9.0f,9.8f,t));
            }
            FrameEmergence(t,growth);
            return .09f+.91f*PourEase(4.82f,8.85f,t);
        }
    }
}
