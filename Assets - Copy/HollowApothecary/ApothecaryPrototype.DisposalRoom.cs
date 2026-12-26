using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const float DisposalDoorLeft = 2.72f, DisposalDoorRight = 3.98f;
        // Build the room in its own local drafting coordinates, then turn it into the west-wall annex.
        private const float DisposalLeft = 2.62f, DisposalRight = 4.95f, DisposalBack = -8.83f;
        private const float DisposalWallX = -4.58f, DisposalDoorZ = -3.39f;
        private const float DisposalOpeningMin = DisposalDoorZ - .63f, DisposalOpeningMax = DisposalDoorZ + .63f;
        private const float DisposalDraftCenter = (DisposalDoorLeft + DisposalDoorRight) * .5f;
        private Transform disposalDoor, disposalMachine, grinderRollerA, grinderRollerB;
        private Light disposalLight;
        private bool disposalDoorOpen;
        private float disposalDoorAngle, grinderElapsed, grinderBodyHeight;
        private const float GrinderCycle = 5.2f;
        private BodyRecord grinderBody;
        private bool grinderAudioStarted, grinderAudioPaused;
        private readonly Transform[] grinderDrops = new Transform[24];
        private readonly Transform[] grinderMarks = new Transform[12];
        private Material disposalLampFace;
        private AudioSource disposalAudio;
        private int UnprocessedBodyCount
        {
            get { int count=0; foreach(var body in bodies) if(!body.Buried) count++; return count; }
        }
        private static bool InDisposalRoom(Vector3 p) =>
            p.x < DisposalWallX + .10f && p.x > DisposalWallX + DisposalBack - StockroomFront &&
            p.z > DisposalDoorZ - (DisposalRight - DisposalDraftCenter) &&
            p.z < DisposalDoorZ + (DisposalDraftCenter - DisposalLeft);

        private void BuildDisposalRoom()
        {
            int first = room.transform.childCount;
            float w = DisposalRight - DisposalLeft, d = StockroomFront - DisposalBack;
            float x = (DisposalLeft + DisposalRight) * .5f, z = (StockroomFront + DisposalBack) * .5f;
            Solid("Processing room floor", new Vector3(x,-.115f,z),new Vector3(w,.21f,d+.16f),floor);
            LayIndoorTile(new Vector3(x,.002f,z),7,12,.333f);
            Solid("Processing room ceiling",new Vector3(x,2.70f,z),new Vector3(w+.12f,.20f,d+.16f),plaster);
            SurfaceWall("Processing room rear wall",new Vector3(x,1.34f,DisposalBack),new Vector3(w+.18f,2.76f,.18f),plaster);
            BuildBoardRun("Processing rear",new Vector3(x,0,DisposalBack+.092f),Vector3.forward,w-.18f,.96f);
            foreach(float side in new[]{DisposalLeft,DisposalRight})
            {
                // Meet the west wall's exterior surface, not the interior plaster.
                // The old return projected through nearly the whole shared wall.
                const float rearEnd = DisposalBack - .08f;
                const float frontEnd = StockroomFront - .09f;
                SurfaceWall("Processing room side wall",new Vector3(side,1.34f,(rearEnd+frontEnd)*.5f),
                    new Vector3(.17f,2.76f,frontEnd-rearEnd),plaster);
                Vector3 n = side == DisposalLeft ? Vector3.right : Vector3.left;
                BuildBoardRun("Processing side",new Vector3(side+n.x*.087f,0,z),n,d-.18f,.96f);
            }
            float a = DisposalLeft+.09f, b = DisposalDoorLeft-.055f;
            if (b-a > .08f) BuildBoardRun("Processing front left",new Vector3((a+b)*.5f,0,StockroomFront-.087f),Vector3.back,b-a,.96f);
            a = DisposalDoorRight+.055f; b = DisposalRight-.09f;
            BuildBoardRun("Processing front right",new Vector3((a+b)*.5f,0,StockroomFront-.087f),Vector3.back,b-a,.96f);
            foreach(float j in new[]{DisposalDoorLeft,DisposalDoorRight})
                Solid("Processing doorway oak jamb",new Vector3(j,1.125f,StockroomFront),new Vector3(.09f,2.25f,.22f),darkWood);
            float doorX=(DisposalDoorLeft+DisposalDoorRight)*.5f;
            // Butt the jambs into the header; the moving leaf clears its underside.
            Solid("Processing doorway header",new Vector3(doorX,2.291f,StockroomFront),new Vector3(1.38f,.082f,.23f),darkWood);
            Cube("Worn doorway threshold",room.transform,new Vector3(doorX,.007f,StockroomFront),new Vector3(1.24f,.024f,.28f),darkWood);
            Transform sign = Node("Processing room door sign",room.transform,new Vector3(doorX,2.43f,StockroomFront+.12f)).transform;
            sign.localRotation=Quaternion.Euler(0,180f,0);
            Cube("Sign frame",sign,Vector3.zero,new Vector3(.94f,.16f,.034f),darkWood);
            Sign(sign,Vector3.back*.022f,"PROCESSING ROOM",.052f,creamInk.color);
            disposalDoor=Node("Processing room hinges",room.transform,new Vector3(DisposalDoorLeft+.047f,0,StockroomFront)).transform;
            Register(Cube("Solid processing door",disposalDoor,new Vector3(.60f,1.134f,0),new Vector3(1.20f,2.214f,.075f),darkWood),ActionAt.DisposalDoor);
            foreach(int side in new[]{-1,1})
            {
                foreach(float y in new[]{.57f,1.65f})
                    BeveledBlock("Recessed oak panel",disposalDoor,new Vector3(.60f,y,side*.042f),new Vector3(.96f,.83f,.018f),.005f,painted);
                FitDoorPlate(disposalDoor,new Vector3(1.10f,1.08f,side*.044f),side,true);
                Transform lever=Node("Processing door lever",disposalDoor,new Vector3(1.10f,1.08f,side*.05f)).transform;
                FitDoorLever(lever,-.126f,side,ActionAt.DisposalDoor);
            }
            DressDoorHinges(disposalDoor,2.214f,-1f);
            disposalLight=ShopSpot("Processing room fluorescent fixture",new Vector3(x,2.49f,z),new Vector3(x,.75f,DisposalBack+.8f),new Color32(224,225,199,255),3.7f,4.6f,105f,75f);
            BeveledBlock("Aged ceiling lamp frame",room.transform,new Vector3(x,2.56f,z),new Vector3(.98f,.075f,.22f),.019f,iron);
            BeveledBlock("Fluted ceiling lamp diffuser",room.transform,new Vector3(x,2.51f,z),new Vector3(.89f,.057f,.17f),.016f,MainsGlow);
            BuildDisposalMachine(x);
            Transform shelves=Node("Processing supply shelves",room.transform,new Vector3(DisposalRight-.32f,0,-6.45f)).transform;
            shelves.localRotation=Quaternion.Euler(0,90f,0);
            Solid("Supply cabinet base",shelves,new Vector3(0,.35f,0),new Vector3(1.42f,.69f,.48f),darkWood);
            for(int i=0;i<3;i++)
            {
                float y=.75f+i*.53f;
                Solid("Oak shelf",shelves,new Vector3(0,y,0),new Vector3(1.42f,.055f,.45f),painted);
                for(int j=0;j<5;j++)
                {
                    var bottle=BuildBottle("Unmarked specimen jar",shelves,new Vector3(-.55f+j*.25f,y+.028f,-.04f),calmGlass,.115f+(j%3)*.016f);
                    bottle.transform.localScale=Vector3.one*(.78f+.11f*((i+j)%3));
                }
            }
            foreach(float s in new[]{-.70f,.70f}) Solid("Cabinet upright",shelves,new Vector3(s,1.25f,0),new Vector3(.055f,2.50f,.47f),wood);
            BeveledBlock("Old cabinet doors",shelves,new Vector3(0,.35f,-.25f),new Vector3(1.32f,.58f,.04f),.012f,painted);
            FitDrawerPull(shelves,new Vector3(0,.55f,-.28f));
            int last = room.transform.childCount;
            var parts = new Transform[last-first];
            for (int i=first;i<last;i++) parts[i-first]=room.transform.GetChild(i);
            Transform layout=Node("West side processing annex",room.transform,new Vector3(DisposalDraftCenter,0,StockroomFront)).transform;
            foreach(Transform part in parts) part.SetParent(layout,true);
            layout.localRotation=Quaternion.Euler(0,90f,0);
            layout.localPosition=new Vector3(DisposalWallX,0,DisposalDoorZ);
        }

        private void BuildDisposalMachine(float x)
        {
            disposalMachine=Node("Industrial body processor",room.transform,new Vector3(x,0,DisposalBack+.73f)).transform;
            Transform machine=disposalMachine;
            // Visual-only retro horror prop. All animated pivots have unit scale.
            Material cast=MakeMaterial(new Color32(145,151,145,255),.20f,SurfaceTexture("CreepyRegisterCast"),.08f);
            Material black=MakeMaterial(new Color32(18,19,17,255),.08f);
            Material trim=MakeMaterial(new Color32(98,97,88,255),.25f,SurfaceTexture("CreepyRegisterCast"),.15f);
            Material steel=MakeMaterial(new Color32(158,161,158,255),.34f,metal:.15f);
            Material darkSteel=MakeMaterial(new Color32(76,80,78,255),.20f);
            Solid("Processor enclosed base",machine,new Vector3(0,.43f,0),new Vector3(1.34f,.86f,1.05f),cast);
            BeveledBlock("Heavy metal front panel",machine,new Vector3(0,.48f,.54f),new Vector3(1.26f,.66f,.075f),.025f,cast);
            // Recessed, visually open chamber rather than a solid slab over the drums.
            Cube("Dark chamber backing",machine,new Vector3(0,.86f,0),new Vector3(1.14f,.035f,.88f),black);
            foreach(float side in new[]{-1f,1f})
            {
                Solid("Hopper side panel",machine,new Vector3(side*.62f,1.05f,0),new Vector3(.10f,.40f,1.03f),cast);
                Solid("Hopper end panel",machine,new Vector3(0,1.05f,side*.48f),new Vector3(1.15f,.40f,.09f),cast);
                BeveledBlock("Worn hopper side lip",machine,new Vector3(side*.62f,1.27f,0),new Vector3(.13f,.08f,1.10f),.014f,trim);
                BeveledBlock("Worn hopper end lip",machine,new Vector3(0,1.27f,side*.50f),new Vector3(1.20f,.08f,.12f),.014f,trim);
                for(int i=0;i<5;i++) Cube("Dark ventilation recess",machine,new Vector3(side*.50f,.18f+i*.055f,.581f),new Vector3(.20f,.016f,.007f),black);
            }
            grinderRollerA=BuildDecorativeDrum(machine,new Vector3(0,1.105f,.205f),false,steel,darkSteel);
            grinderRollerB=BuildDecorativeDrum(machine,new Vector3(0,1.105f,-.205f),true,steel,darkSteel);

            BeveledBlock("Sealed rear outlet housing",machine,new Vector3(0,.73f,-.58f),new Vector3(.64f,.55f,.43f),.045f,cast);
            Cube("Wall outlet cover",machine,new Vector3(0,.73f,-.64f),new Vector3(.80f,.73f,.12f),trim);
            disposalLampFace=MakeMaterial(new Color32(105,41,26,255),.18f);
            Shape("Processor status indicator",PrimitiveType.Sphere,machine,new Vector3(.43f,.90f,.53f),new Vector3(.06f,.06f,.027f),disposalLampFace);
            Transform label=Node("Processor nameplate",machine,new Vector3(0,.90f,.53f)).transform; label.localRotation=Quaternion.Euler(0,180f,0);
            Cube("Engraved plate",label,Vector3.zero,new Vector3(.55f,.11f,.024f),trim);
            Sign(label,Vector3.back*.016f,"PROCESSOR",.045f,Ink);
            bodyDropTarget=HitArea("Body processor intake",machine,new Vector3(0,1.10f,.12f),new Vector3(1.40f,.82f,1.16f),ActionAt.Pit);
            bodyDropTarget.enabled=false;
            Material warning=MakeMaterial(Color.white,.075f,SurfaceTexture("ProcessorWarning49"));
            BeveledBlock("Old warning poster frame",room.transform,new Vector3(DisposalLeft+.106f,1.73f,DisposalBack+.99f),new Vector3(.035f,.77f,.56f),.008f,darkWood);
            GameObject poster=Cube("Processing room warning poster",room.transform,new Vector3(DisposalLeft+.13f,1.73f,DisposalBack+.99f),new Vector3(.54f,.74f,.008f),warning);
            poster.transform.localRotation=Quaternion.Euler(0,90f,0);
            disposalAudio=machine.gameObject.AddComponent<AudioSource>();
            disposalAudio.spatialBlend=1f; disposalAudio.loop=true; disposalAudio.playOnAwake=false; disposalAudio.minDistance=1.2f; disposalAudio.maxDistance=11f; disposalAudio.volume=.88f;
            disposalAudio.clip=Resources.Load<AudioClip>("Effects/MeatGrinderLoop");
            BuildProcessorEffects(machine);
        }

        private Transform BuildDecorativeDrum(Transform parent, Vector3 position, bool alternate, Material steel, Material darkSteel)
        {
            Transform pivot=Node("Animated drum pivot",parent,position).transform;
            Shape("Dark drum core",PrimitiveType.Cylinder,pivot,Vector3.zero,new Vector3(.20f,.54f,.20f),darkSteel).transform.localRotation=Quaternion.Euler(0,0,90f);
            for(int i=0;i<7;i++)
            {
                float x=(i-3)*.153f + (alternate?.032f:0f);
                Transform disc=Node("Decorative toothed disc",pivot,new Vector3(x,0,0)).transform;
                disc.localRotation=Quaternion.Euler(i*19f+(alternate?28f:0f),0,0);
                Shape("Beveled-looking metal disc",PrimitiveType.Cylinder,disc,Vector3.zero,new Vector3(.37f,.048f,.37f),steel).transform.localRotation=Quaternion.Euler(0,0,90f);
                for(int j=0;j<6;j++)
                {
                    float angle=j*60f;
                    float rad=angle*Mathf.Deg2Rad;
                    GameObject lug=Cube("Stylized cast metal tooth",disc,new Vector3(0,Mathf.Cos(rad)*.181f,Mathf.Sin(rad)*.181f),new Vector3(.092f,.105f,.103f),steel);
                    lug.transform.localRotation=Quaternion.Euler(angle,0,0);
                }
            }
            return pivot;
        }

        private void BuildProcessorEffects(Transform machine)
        {
            // Use the same Standard material path as the existing floor stains. No particle shader dependency.
            Material red=MakeMaterial(new Color32(105,17,13,255),.19f);
            Material dried=MakeMaterial(new Color32(68,12,10,255),.10f);
            for(int i=0;i<grinderDrops.Length;i++)
            {
                GameObject drop=Shape("Red effect droplet",PrimitiveType.Sphere,machine,Vector3.zero,new Vector3(.022f,.033f,.022f),red);
                grinderDrops[i]=drop.transform; drop.SetActive(false);
            }
            for(int i=0;i<grinderMarks.Length;i++)
            {
                float x=Mathf.Sin(i*2.39f)*.51f;
                GameObject mark=Shape("Processor rim stain",PrimitiveType.Sphere,machine,new Vector3(x,1.314f,.50f+Mathf.Sin(i*1.7f)*.033f),new Vector3(.025f+(i%3)*.014f,.002f,.021f+(i%4)*.009f),dried);
                grinderMarks[i]=mark.transform; mark.SetActive(false);
            }
        }

        private void ResetDisposalDoor()
        {
            ResetDoorVoice(disposalVoice);
            disposalDoorOpen=false; disposalDoorAngle=0;
            if(disposalDoor!=null) disposalDoor.localRotation=Quaternion.identity;
            if(grinderBody!=null && grinderBody.Model!=null) grinderBody.Model.SetActive(false);
            grinderBody=null; grinderElapsed=0f; grinderAudioStarted=grinderAudioPaused=false;
            if(disposalAudio!=null) disposalAudio.Stop();
            foreach(Transform drop in grinderDrops) if(drop!=null) drop.gameObject.SetActive(false);
            foreach(Transform mark in grinderMarks) if(mark!=null) mark.gameObject.SetActive(false);
            if(grinderRollerA!=null) grinderRollerA.localRotation=Quaternion.identity;
            if(grinderRollerB!=null) grinderRollerB.localRotation=Quaternion.identity;
        }

        private void UseDisposalDoor()
        {
            disposalDoorOpen=!disposalDoorOpen;
        }

        private void UseBodyProcessor()
        {
            if(TankLocked) { Say("Reconnect the empty tank in the west alley.",2.6f); return; }
            if(grinderBody!=null) { Say("The processor is busy.",1.8f); return; }
            if(carriedBody<0) { Say("Carry a body to the processor.",1.6f); return; }
            BuryBody(); // Performs all acceptance checks before starting the cycle.
        }

        private void StartBodyGrinding(BodyRecord record)
        {
            grinderBody=record; grinderElapsed=0f;
            grinderAudioStarted=grinderAudioPaused=false;
            Transform model=record.Model.transform;
            model.SetParent(disposalMachine,false);
            model.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(!record.Special137) ReleaseFallPose74(record);
            else if(record.FallActor143!=null)
            {
                // Reset the articulated dead pose before the existing head-first
                // processor alignment. Do not feed a sideways floor pose into it.
                record.FallActor143.Pose(0f,0f,0f);
                record.FallActor143.Speak(0f);
            }
            record.Pose.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            // The original customer's frozen appearance, not an unrelated dummy or a camera child.
            record.Model.SetActive(true);
            grinderBodyHeight=1.7f;
            float highest=0f;
            foreach(Renderer part in record.Model.GetComponentsInChildren<Renderer>())
                if(part.enabled) highest=Mathf.Max(highest,part.bounds.max.y-model.position.y);
            if(record.Special137) grinderBodyHeight=Mathf.Clamp(record.Height137,1.0f,2.45f);
            else if(highest>.8f) grinderBodyHeight=Mathf.Clamp(highest,1.0f,2.1f);
            PoseProcessorBody(0f);
            Say("Body accepted. Keep the processing room clear.",2.2f);
        }

        private void PoseProcessorBody(float progress)
        {
            if(grinderBody==null || grinderBody.Model==null) return;
            Transform model=grinderBody.Model.transform;
            float tilt=Mathf.Lerp(-119f,-180f,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(progress/.40f)));
            Quaternion facing=Quaternion.Euler(tilt,0,0);
            // Animation is in the machine's local space, including after the annex is rotated.
            Vector3 headPoint=new Vector3(0,Mathf.Lerp(1.48f,1.09f-grinderBodyHeight,progress),.015f);
            model.SetLocalPositionAndRotation(headPoint-facing*(Vector3.up*grinderBodyHeight),facing);
        }

        private void UpdateProcessorCycle()
        {
            bool busy=grinderBody!=null;
            bool powered=mainsOn && shopSwitch && !MainsOff;
            if(disposalLampFace!=null) disposalLampFace.color=!powered?new Color32(39,37,32,255):(busy || TankLocked)?new Color32(152,64,34,255):new Color32(72,113,61,255);
            if(!busy) return;
            if(!powered)
            {
                if(disposalAudio!=null && grinderAudioStarted && !grinderAudioPaused) { disposalAudio.Pause(); grinderAudioPaused=true; }
                foreach(Transform drop in grinderDrops) if(drop!=null) drop.gameObject.SetActive(false);
                return;
            }
            if(disposalAudio!=null && disposalAudio.clip!=null)
            {
                if(!grinderAudioStarted) { disposalAudio.Play(); grinderAudioStarted=true; }
                else if(grinderAudioPaused) disposalAudio.UnPause();
                grinderAudioPaused=false;
            }
            float dt=Time.deltaTime;
            grinderElapsed=Mathf.Min(GrinderCycle,grinderElapsed+dt);
            float t=grinderElapsed/GrinderCycle;
            float spin=(310f+55f*Mathf.Sin(grinderElapsed*13f))*dt;
            // Turn both drums into the center gap, not away from it.
            grinderRollerA.Rotate(Vector3.right,-spin,Space.Self);
            grinderRollerB.Rotate(Vector3.right,spin,Space.Self);
            PoseProcessorBody(t);
            for(int i=0;i<grinderDrops.Length;i++)
            {
                Transform drop=grinderDrops[i]; if(drop==null) continue;
                float age=Mathf.Repeat(grinderElapsed+i*.093f,.69f);
                bool visible=t>.10f && t<.96f && age<.30f && i%4!=(int)(grinderElapsed*4f)%4;
                drop.gameObject.SetActive(visible);
                if(visible)
                {
                    float side=Mathf.Sin(i*2.17f);
                    drop.localPosition=new Vector3(side*(.10f+age*.72f),1.25f+age*(1.15f+(i%3)*.25f)-3.4f*age*age,.02f+age*(.65f+(i%5)*.12f));
                }
            }
            for(int i=0;i<grinderMarks.Length;i++)
                if(grinderMarks[i]!=null && t>.20f+i*.055f) grinderMarks[i].gameObject.SetActive(true);
            if(t<1f) return;
            grinderBody.Model.SetActive(false);
            grinderBody.Buried=true;
            tankLoad++; // The sole commit point, after the complete powered cycle.
            RefreshSlurry();
            grinderBody=null;
            if(disposalAudio!=null) disposalAudio.Stop();
            grinderAudioStarted=grinderAudioPaused=false;
            foreach(Transform drop in grinderDrops) if(drop!=null) drop.gameObject.SetActive(false);
            Say("Processing complete.",1.6f);
        }

        private void AnimateDisposalRoom(float now)
        {
            if(disposalDoor==null) return;
            float next=Mathf.MoveTowards(disposalDoorAngle,disposalDoorOpen?87f:0f,Time.deltaTime*168f);
            Vector3 edge=disposalDoor.parent.TransformDirection(Quaternion.Euler(0,next,0)*Vector3.right);
            Vector3 offset=controller.transform.position-disposalDoor.position; offset.y=0;
            float along=Mathf.Clamp(Vector3.Dot(offset,edge),0,1.20f);
            if((offset-edge*along).sqrMagnitude>.32f*.32f)
            {
                SoundDoorMovement(disposalVoice, disposalDoorAngle, next);
                disposalDoorAngle=next; disposalDoor.localRotation=Quaternion.Euler(0,next,0);
            }
            UpdateProcessorCycle();
        }

        private void BuildReadableForestTrail(Vector3[] path, Material mud)
        {
            var points=new Vector3[(path.Length+1)*2]; var uv=new Vector2[points.Length]; var tris=new int[path.Length*6];
            float distance=0;
            for(int i=0;i<=path.Length;i++)
            {
                Vector3 p=i==0?new Vector3(path[0].x,.001f,12.13f):path[i-1]+Vector3.up*.016f;
                Vector3 prev=i<=1?new Vector3(path[0].x,0,12.13f):path[i-2];
                Vector3 following=i>=path.Length?p+(p-prev):path[i];
                Vector3 tangent=following-prev; tangent.y=0;
                Vector3 side=Vector3.Cross(Vector3.up,tangent.normalized);
                if(i>0) distance+=Vector3.Distance(p,prev);
                float width=.76f+.05f*Mathf.Sin(i*2.7f);
                points[i*2]=p-side*width; points[i*2+1]=p+side*width;
                uv[i*2]=new Vector2(0,distance*.68f);uv[i*2+1]=new Vector2(1,distance*.68f);
                if(i>0){int k=(i-1)*6,j=(i-1)*2;tris[k]=j;tris[k+1]=j+2;tris[k+2]=j+1;tris[k+3]=j+1;tris[k+4]=j+2;tris[k+5]=j+3;}
            }
            Mesh mesh=new Mesh{name="Continuous woodland trail",vertices=points,uv=uv,triangles=tris};mesh.RecalculateNormals();runtimeAssets.Add(mesh);
            AttachMesh(Node("Readable dirt footpath",room.transform,Vector3.zero),mesh,mud);
            Material stone=MakeMaterial(new Color32(103,99,81,255),.13f,floor.mainTexture);
            Material edgeWood=MakeMaterial(new Color32(84,69,50,255),.12f,SurfaceTexture("ApothecaryOak"));
            for(int i=1;i<path.Length;i++)
            {
                Vector3 span=path[i]-path[i-1]; Vector3 right=Vector3.Cross(Vector3.up,span.normalized);
                int count=Mathf.CeilToInt(span.magnitude/.29f);
                for(int j=0;j<count;j++) foreach(float side in new[]{-1f,1f})
                {
                    Vector3 p=Vector3.Lerp(path[i-1],path[i],(j+.5f)/count)+right*(side*(.81f+.05f*Mathf.Sin(j*3.2f+i)));
                    Shape("Weathered trail edge stone",PrimitiveType.Sphere,room.transform,p+Vector3.up*.035f,new Vector3(.16f+.035f*Mathf.Sin(j),.11f,.21f),stone).transform.localRotation=Quaternion.Euler(0,j*37f,0);
                }
            }
            Transform marker=Node("Woodland path marker",room.transform,new Vector3(8.99f,0,12.32f)).transform;
            Cube("Aged trail marker post",marker,new Vector3(0,.49f,0),new Vector3(.085f,.98f,.085f),edgeWood);
            Cube("Trail marker sign",marker,new Vector3(0,.88f,-.055f),new Vector3(.56f,.19f,.045f),edgeWood);
            Material sign=MakeMaterial(Color.white,.08f,SurfaceTexture("WoodlandSign49"));
            Cube("Printed trail marker",marker,new Vector3(0,.88f,-.081f),new Vector3(.52f,.16f,.006f),sign);
        }
    }
}
