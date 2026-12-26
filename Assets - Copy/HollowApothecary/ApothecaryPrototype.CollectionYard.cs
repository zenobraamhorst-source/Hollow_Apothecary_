using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const float DockDrop=.62f, RampFoot=-2.65f, RampEnd=3.25f;
        private static bool InWestYard(Vector3 p) => p.x< -8.88f && p.x> -12f && p.z<4.7f && p.z> -5.3f;
        private static float YardHeight(float z) => -.01f-DockDrop*(1f-Mathf.InverseLerp(RampFoot,RampEnd,z));
        private Transform chuteLip;
        private static Quaternion CartGrade(Vector3 p)
        {
            if(!InWestYard(p)) return Quaternion.identity;
            float grade=(YardHeight(p.z+.36f)-YardHeight(p.z-.36f))/.72f;
            return Quaternion.AngleAxis(-Mathf.Atan(grade)*Mathf.Rad2Deg,Vector3.right);
        }

        private void BuildCollectionYard(Transform dock,Material stripe)
        {
            // Centre line and wheel contacts use the same gradient as the physical floor.
            float run=RampEnd-RampFoot;
            float length=Mathf.Sqrt(run*run+DockDrop*DockDrop);
            var slope=Node("Lower loading lane",room.transform,
                new Vector3(TankBay.x,-.01f-DockDrop*.5f,(RampFoot+RampEnd)*.5f)).transform;
            slope.localRotation=Quaternion.Euler(-Mathf.Atan2(DockDrop,run)*Mathf.Rad2Deg,0,0);
            Material cement=MakeMaterial(new Color32(87,82,70,255),.3f,plaster.mainTexture);
            Solid("Sloping concrete",slope,Vector3.down*.11f,new Vector3(3.35f,.22f,length+.016f),cement);
            Solid("Tank landing",new Vector3(TankBay.x,TankBay.y-.11f,-4f),new Vector3(3.35f,.22f,2.72f),wetRoad);
            Solid("Street apron",new Vector3(TankBay.x,-.12f,4.07f),new Vector3(3.35f,.22f,1.66f),cement);
            for(int s=-1;s<=1;s+=2)
            {
                Solid("Retaining plinth",room.transform,new Vector3(s<0?-12.02f:-8.81f,-.41f,-.72f),
                    new Vector3(.20f,.83f,9f),cement);
                Cube("Faded guide",slope,new Vector3(.87f*s,.006f,0),new Vector3(.047f,.009f,length),stripe);
                Cube("Tank berth",dock,new Vector3(.72f*s,.009f,0),new Vector3(.081f,.012f,1.98f),stripe);
                Solid("Wheel stop",dock,new Vector3(.43f*s,.09f,-.79f),new Vector3(.38f,.18f,.18f),Finish109("Oxide"));
            }
            Solid("Landing kick wall",dock,new Vector3(0,.35f,-1.47f),new Vector3(3.35f,.7f,.20f),cement);
            Cube("Drain channel",dock,new Vector3(0,.005f,.99f),new Vector3(2.55f,.009f,.17f),rubber);
            for(int i=-24;i<=24;i++)
                Cube("Drain bars",dock,new Vector3(i*.052f,.012f,.99f),new Vector3(.023f,.013f,.18f),Finish109("Oxide"));
            var metal=Finish109("Enamel");
            var trim=Finish109("Tar");
            var gasket=MakeMaterial(new Color32(22,21,19,255),.17f);
            var flange=new Vector3(1.405f,2.2f,0);
            BeveledBlock("Wall gasket",dock,flange,new Vector3(.10f,.92f,1.03f),.018f,gasket);
            BeveledBlock("Bolted outlet flange",dock,flange+Vector3.left*.06f,new Vector3(.064f,.86f,.97f),.021f,trim);
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=-1;i<=1;i++)
                    ChuteCap(dock,new Vector3(1.30f,2.2f+i*.344f,s*.413f),.048f,.028f,Finish109("Oxide"));
                ChuteCap(dock,new Vector3(1.30f,2.2f+s*.356f,0),.048f,.028f,Finish109("Oxide"));
            }

            // Sweep a folded rectangular duct through one elbow. Each station is
            // (centre X, centre Y, slope in degrees, half-height). +Z is across the duct.
            Vector4[] stations={
                new Vector4(1.37f,2.20f,0,.263f), new Vector4(1.19f,2.188f,10,.26f),
                new Vector4(1.02f,2.14f,24,.25f),new Vector4(.39f,1.844f,26,.22f),
                new Vector4(.212f,1.73f,44,.213f),new Vector4(.098f,1.59f,62,.204f),
                new Vector4(.045f,1.45f,78,.198f),new Vector4(.030f,1.31f,90,.196f),
                new Vector4(.030f,1.195f,90,.196f)
            };
            BuildDuctSkin(dock,stations,metal);
            foreach(int i in new[]{2,3,7})
            {
                Vector4 p=stations[i];
                float halfWidth=.345f-.009f*i;
                Transform band=Node("Folded seam",dock,new Vector3(p.x,p.y,0)).transform;
                band.localRotation=Quaternion.Euler(0,0,p.z);
                for(int s=-1;s<=1;s+=2)
                {
                    BeveledBlock("Seam",band,new Vector3(0,s*p.w,0),new Vector3(.046f,.035f,2*halfWidth),.008f,trim);
                    BeveledBlock("Seam return",band,new Vector3(0,0,s*halfWidth),new Vector3(.046f,2*p.w+.019f,.035f),.007f,trim);
                    foreach(float y in new[]{-.13f,.13f})
                        Shape("Flush rivet",PrimitiveType.Sphere,band,new Vector3(0,y,s*(halfWidth+.017f)),new Vector3(.03f,.03f,.013f),metal);
                }
            }
            // Only the player needs head clearance. The cart must be able to roll below.
            BoxCollider clearance=Node("Chute clearance",dock,new Vector3(.56f,1.65f,0)).AddComponent<BoxCollider>();
            clearance.size=new Vector3(1.63f,.50f,.75f);
            chuteLip=Node("Sliding discharge sleeve",dock,Vector3.up*1.18f).transform;
            for(int s=-1;s<=1;s+=2)
            {
                Cube("Sleeve",chuteLip,new Vector3(.03f,.014f,.244f*s),new Vector3(.338f,.36f,.023f),trim);
                Cube("Sleeve face",chuteLip,new Vector3(.03f+.16f*s,.014f,0),new Vector3(.024f,.36f,.474f),trim);
            }
            Cube("Dark outlet throat",chuteLip,new Vector3(.03f,.012f,0),new Vector3(.31f,.018f,.476f),gasket);

            // All lamp components share the wall-normal axis through the centre of the bezel.
            Transform panel=Node("Level indicator",dock,new Vector3(1.365f,1.99f,.707f)).transform;
            BeveledBlock("Backplate",panel,Vector3.right*.052f,new Vector3(.054f,.44f,.327f),.012f,trim);
            BeveledBlock("Enamel housing",panel,Vector3.left*.038f,new Vector3(.14f,.38f,.278f),.021f,metal);
            for(int s=-1;s<=1;s+=2)
                ChuteCap(panel,new Vector3(-.111f,.144f*s,0),.026f,.012f,Finish109("Oxide"));
            ChuteCap(panel,Vector3.left*.12f,.211f,.032f,gasket);
            ChuteCap(panel,Vector3.left*.145f,.184f,.033f,trim);
            ChuteCap(panel,Vector3.left*.165f,.138f,.022f,tankPilot);
            Shape("Pilot lens",PrimitiveType.Sphere,panel,Vector3.left*.172f,new Vector3(.045f,.137f,.137f),tankPilot);
            Cube("Metal conduit",dock,new Vector3(1.42f,2.67f,.707f),new Vector3(.049f,1.02f,.049f),trim);
        }

        private static void ChuteCap(Transform holder,Vector3 p,float diameter,float depth,Material material)
        {
            Shape("Turned fitting",PrimitiveType.Cylinder,holder,p,new Vector3(diameter,depth*.5f,diameter),material)
                .transform.localRotation=Quaternion.Euler(0,0,90);
        }

        private void BuildDuctSkin(Transform dock,Vector4[] rings,Material material)
        {
            // Duplicate the corners for crisp pressed edges, but share the normals around the bend.
            var verts=new Vector3[rings.Length*16];
            var uv=new Vector2[verts.Length];
            var faces=new int[(rings.Length-1)*48];
            int k=0;
            float run=0;
            for(int i=0;i<rings.Length;i++)
            {
                Vector4 p=rings[i];
                float angle=p.z*Mathf.Deg2Rad, w=.345f-.009f*i,h=p.w,b=.036f;
                Vector3 c=new Vector3(p.x,p.y,0);
                if(i>0) run+=Vector3.Distance(c,new Vector3(rings[i-1].x,rings[i-1].y,0));
                Vector3 top=new Vector3(-Mathf.Sin(angle),Mathf.Cos(angle),0);
                Vector2[] ring={new Vector2(w-b,h),new Vector2(-w+b,h),new Vector2(-w,h-b),new Vector2(-w,-h+b),
                    new Vector2(-w+b,-h),new Vector2(w-b,-h),new Vector2(w,-h+b),new Vector2(w,h-b)};
                for(int j=0;j<8;j++)
                {
                    int a=i*16+j*2;
                    Vector2 q=ring[j],r=ring[(j+1)%8];
                    verts[a]=c+Vector3.forward*q.x+top*q.y;
                    verts[a+1]=c+Vector3.forward*r.x+top*r.y;
                    uv[a]=new Vector2(0,run); uv[a+1]=new Vector2(Vector2.Distance(q,r),run);
                    if(i==rings.Length-1) continue;
                    faces[k++]=a; faces[k++]=a+1; faces[k++]=a+16;
                    faces[k++]=a+1; faces[k++]=a+17; faces[k++]=a+16;
                }
            }
            Mesh skin=new Mesh {name="Pressed steel chute"};
            skin.vertices=verts; skin.uv=uv; skin.triangles=faces;
            skin.RecalculateNormals(); skin.RecalculateTangents(); runtimeAssets.Add(skin);
            AttachMesh(Node("Discharge elbow",dock,Vector3.zero),skin,material);
        }

        private void SetSleeveDocked(bool docked)
        {
            // Retract inside the lower flange without poking through the bend.
            float scale=docked?1f:.42f;
            chuteLip.localScale=new Vector3(1,scale,1);
            chuteLip.localPosition=Vector3.up*(1.374f-.194f*scale);
        }

        private GameObject woodsKey;
        private bool hasWoodsKey, woodsUnlocked;
        private float gateSlide;
        private const float GateZ=13.22f;
        private static readonly Vector3 KeySite68=new Vector3(-2.54f,1.152f,-.20f);
        private static readonly float[] GateCentres={-10.35f,9.9f};
        private readonly Transform[] gateLeaves=new Transform[4];
        private readonly GameObject[] woodsLocks=new GameObject[2];
        private readonly BoxCollider[] gateStops=new BoxCollider[2];

        private void BuildWoodsKey()
        {
            woodsKey=Node("Forest service key",room.transform,KeySite68);
            var key=woodsKey.transform;
            key.localRotation=Quaternion.Euler(0,-24,0);
            var tag=MakeMaterial(new Color32(221,159,53,255),.26f,emission:.24f);
            Cube("Enamel tag",key,new Vector3(-.065f,0,0),new Vector3(.112f,.013f,.076f),tag);
            Sign(key,new Vector3(-.068f,.008f,0),"03",.011f,Color.black).transform.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Cube("Bow",key,new Vector3(.03f*Mathf.Cos(a),.008f,.03f*Mathf.Sin(a)),new Vector3(.01f,.009f,.018f),brass)
                    .transform.localRotation=Quaternion.Euler(0,-30*i,0);
            }
            Cube("Key shaft",key,new Vector3(.085f,.008f,0),new Vector3(.12f,.014f,.014f),brass);
            for(int i=0;i<3;i++) Cube("Tooth",key,new Vector3(.104f+.017f*i,.008f,-.012f),new Vector3(.012f,.014f,.033f-.006f*(i%2)),brass);
            woodsKey.SetActive(false);
        }

        private void BuildWoodsGates()
        {
            for(int i=0;i<2;i++)
            {
                Transform track=Node("Forest gate",room.transform,new Vector3(GateCentres[i],0,GateZ)).transform;
                gateStops[i]=track.gameObject.AddComponent<BoxCollider>();
                gateStops[i].center=Vector3.up*.93f;
                gateStops[i].size=new Vector3(5.31f,1.86f,.17f);
                for(int j=0;j<2;j++)
                {
                    float sign=2*j-1;
                    Transform leaf=gateLeaves[2*i+j]=Node("Sliding leaf",track,Vector3.right*sign*1.325f).transform;
                    DressGateLeaf121(leaf,sign,i*2+j);
                    BatchStaticDecor121(leaf,"Oak gate finishes");
                }
                woodsLocks[i]=Node("Forest padlock",track,new Vector3(0,.94f,-.19f));
                DressPadlock121(woodsLocks[i].transform);
            }
        }

        private void SetGateSlide(float t)
        {
            gateSlide=t;
            float travel=Mathf.SmoothStep(0,2.74f,t);
            for(int i=0;i<2;i++)
            {
                gateStops[i].enabled=t<1f;
                woodsLocks[i].SetActive(!woodsUnlocked);
                for(int j=0;j<2;j++) gateLeaves[2*i+j].localPosition=Vector3.right*((2*j-1)*(1.325f+travel));
            }
        }

        private void SetWoodsAccess(bool key,bool unlocked,bool offerKey=false)
        {
            hasWoodsKey=key || unlocked;
            woodsUnlocked=unlocked;
            woodsKey.SetActive(!hasWoodsKey && offerKey);
            SetGateSlide(unlocked?1f:0f);
        }

        private bool KeyWithinReach()
        {
            if(!woodsKey.activeSelf || rollingTank) return false;
            Vector3 toKey=KeySite68-roomCamera.transform.position;
            return toKey.sqrMagnitude<2.35f*2.35f && controller.transform.position.z<-.38f &&
                Vector3.Dot(roomCamera.transform.forward,toKey.normalized)>.92f;
        }

        private bool AtWoodsGate()
        {
            Vector3 p=controller.transform.position;
            return !woodsUnlocked && Mathf.Abs(p.z-GateZ)<(rollingTank?2.8f:1.9f) &&
                (Mathf.Abs(p.x-GateCentres[0])<2.55f || Mathf.Abs(p.x-GateCentres[1])<2.55f) &&
                (p.z-GateZ)*controller.transform.forward.z<-.16f;
        }

        private bool Armed111 => batHeld;
        private bool NeedsWeapon111 => (tankPhase==TankPhase.Pickup || tankPhase==TankPhase.Transport) && !Armed111;
        private string WeaponHint111 => "Bring the bat. The revolver is optional."; 
        private bool GateInput()
        {
            if(KeyWithinReach())
            {
                hasWoodsKey=true;
                woodsKey.SetActive(false);
                effects.PlayOneShot(latch,.53f);
                Say("Forest key collected. Bring the bat. The revolver is optional.",3f);
                return true;
            }
            if(!AtWoodsGate() || !hasWoodsKey || !CollectionActive) return false;
            if(NeedsWeapon111 && controller.transform.position.z<GateZ){
                rollingTank=false;tankCollider.enabled=true;wheelSpeed69=0;
                Say(WeaponHint111,3.2f);return true;
            }
            woodsUnlocked=true;
            effects.PlayOneShot(latch,.78f);
            Say("Both forest gates unlocked. Keep the bat with you.",3f);
            return true;
        }

        private void DrawGatePrompt()
        {
            if(KeyWithinReach())
                Caption(new Rect(340,422,600,32),"[E] Take forest key",18,Amber,TextAnchor.MiddleCenter);
            else if(AtWoodsGate() || (woodsUnlocked && gateSlide<1f))
            {
                string hint=woodsUnlocked?"Opening gates...":!CollectionActive?"Forest gate locked":
                    hasWoodsKey && NeedsWeapon111 && controller.transform.position.z<GateZ?WeaponHint111:hasWoodsKey?"[E] Unlock forest gates":"Locked  /  Key beside the phone";
                Caption(new Rect(340,422,600,32),hint,17,Amber,TextAnchor.MiddleCenter);
            }
        }
    }
}
