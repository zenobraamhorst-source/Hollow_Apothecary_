using System.IO;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioSource chase69, growth69, roar69;
        private const float ChaseFade69=3.25f, ChaseLevel69=.70f, ChaseIntro70=.43f;
        private float chaseRetry70;
        private bool growthStarted69, roarStarted69, chaseStarted69;
        private float chaseOutro69, chaseGain69, wheelSpeed69;

        private void BuildRemnantSound()
        {
            // The score must outlive the creature when the collapse animation ends.
            chase69=AudioAt(room.transform,"Predator and Prey",Vector3.zero,false);
            chase69.clip=Resources.Load<AudioClip>("Remnant69/Chase");
            chase69.loop=true;
            chase69.volume=0;
            chase69.priority=12;
            chase69.spatialBlend=0f;
            if(chase69.clip==null) Debug.LogError("Remnant music missing: Resources/Remnant69/Chase.ogg");
            else if(chase69.clip.loadState==AudioDataLoadState.Unloaded) chase69.clip.LoadAudioData();
            growth69=AudioAt(remnant.transform,"Slurry knitting",Vector3.up*.29f,true);
            roar69=AudioAt(remnant.transform,"Emergence roar",Vector3.up*.83f,true);
            growth69.clip=Resources.Load<AudioClip>("Remnant69/Growth");
            roar69.clip=Resources.Load<AudioClip>("Remnant69/Roar");
            growth69.volume=.76f; roar69.volume=1f;
            foreach(var source in new[]{growth69,roar69})
            {
                source.rolloffMode=AudioRolloffMode.Linear;
                source.minDistance=3.6f; source.maxDistance=23;
                source.priority=43;
            }
            // Keep the roar prominent even if the player backs away during emergence.
            roar69.spatialBlend=.20f;
            roar69.minDistance=10f;
            roar69.priority=8;
        }

        private void ResetRemnantSound()
        {
            growthStarted69=roarStarted69=chaseStarted69=false;
            chaseRetry70=chaseOutro69=chaseGain69=0;
            if(chase69==null) return;
            chase69.Stop(); chase69.volume=0;
            growth69.Stop(); roar69.Stop();
        }

        private void SoundEmergence(float age)
        {
            if(age>=1.94f && !growthStarted69)
            {
                growthStarted69=true;
                growth69.Play();
                if(chase69.clip!=null)
                {
                    chaseStarted69=true;
                    chase69.volume=ChaseIntro70;
                    EnsureChasePlaying70();
                }
            }
            if(age>=8.07f && !roarStarted69)
            {
                roarStarted69=true;
                roar69.Play();
            }
        }

        private void EnsureChasePlaying70()
        {
            if(!chaseStarted69 || chaseOutro69>0f || chase69.isPlaying || chaseRetry70>0f ||
               AudioListener.pause || screen==ScreenAt.TestTools || screen==ScreenAt.Pause) return;
            AudioClip music=chase69.clip;
            if(music==null || music.loadState==AudioDataLoadState.Failed)
            {
                chaseStarted69=false;
                Debug.LogError("Could not load Remnant chase music. Reimport Remnant69/Chase.ogg.");
                return;
            }
            if(music.loadState==AudioDataLoadState.Unloaded) music.LoadAudioData();
            if(music.loadState!=AudioDataLoadState.Loaded) return;
            chase69.Play();
            chaseRetry70=.5f;
        }

        private void StartChaseOutro()
        {
            growth69.Stop(); roar69.Stop();
            if(!chaseStarted69) return;
            chaseGain69=chase69.volume;
            chaseOutro69=ChaseFade69;
        }

        private void TickCollectionAudio(float dt)
        {
            TickPit108();
            if(tankWheels!=null)
            {
                float speed=rollingTank?wheelSpeed69:0;
                wheelSpeed69=0;
                bool moving=speed>.035f;
                tankWheels.pitch=Mathf.Lerp(tankWheels.pitch,Mathf.Clamp(.81f+.09f*speed,.83f,1.19f),Mathf.Clamp01(14f*dt));
                float desired=moving?Mathf.Lerp(.26f,.57f,Mathf.Clamp01(speed/2.12f)):0;
                if(moving && !tankWheels.isPlaying) tankWheels.Play();
                tankWheels.volume=Mathf.MoveTowards(tankWheels.volume,desired,dt*4.8f);
                if(!moving && tankWheels.volume<=0 && tankWheels.isPlaying) tankWheels.Stop();
            }
            if(!chaseStarted69) return;
            if(chaseOutro69>0)
            {
                chaseOutro69=Mathf.Max(0,chaseOutro69-dt);
                chase69.volume=chaseGain69*Mathf.SmoothStep(0f,1f,chaseOutro69/ChaseFade69);
                if(chaseOutro69<=0) ResetRemnantSound();
                return;
            }
            chaseRetry70=Mathf.Max(0,chaseRetry70-dt);
            EnsureChasePlaying70();
            // The score is already audible on the first beat. Briefly duck for the attack cue.
            float target=consumption==Consumption.Roar ? .37f : remnantMotion==RemnantMotion.Forming ? ChaseIntro70 :
                remnantMotion==RemnantMotion.Telegraph ? .54f : ChaseLevel69;
            chase69.volume=Mathf.MoveTowards(chase69.volume,target,dt*.85f);
        }

        private void PauseRemnantSound(bool pause)
        {
            if(chase69==null) return;
            foreach(var src in new[]{chase69,growth69,roar69,blubMouth,blubFeet,blubWhisper,cue73})
            {
                if(pause) src.Pause();
                else src.UnPause();
            }
        }

        private const int RemnantMax = 100, RemnantRound = 25, RemnantSwing = 10;
        private enum RemnantMotion { Forming, Hunt, Telegraph, Strike, Recover, Collapse, Slam }
        private RemnantMotion remnantMotion;
        private GameObject remnant;
        private Mesh blubMesh;
        private Vector3[] blubBind, blubPose;
        private Vector4[] blubWeights;
        private Material remnantSkin;
        private AudioSource blubMouth, blubFeet, blubWhisper;
        private readonly AudioClip[] blubPull = new AudioClip[4];
        private AudioClip blubTell, blubDeath;
        private Vector3 strikeHeading, emergencePoint;
        private static readonly Vector3 BlubAdultSize=new Vector3(1.63f,1.90f,1.63f);
        private const float BlubGrowthDuration=14.6f;
        private float blubAge, blubBeat, blubStride, remnantFlash, nextBlubVoice;
        private bool remnantLunge, struckClerk, wasSheltered;
        private int remnantHP, remnantSwings, pullIndex;

        private static Vector3 BlubVector(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());

        // Read only the original mesh from Hotfix 65. Unity imports both maps at build time.
        // The soft rig uses continuous vertex weights so the UV splits stay joined during a pull.
        private void BuildRemnant()
        {
            if (remnant != null) return;
            bool rigged135=LoadRemnant135();
            if(!rigged135)
            {
            var data = Resources.Load<TextAsset>("Remnant65/Blub");
            using (var r = new BinaryReader(new MemoryStream(data.bytes)))
            {
                int count=r.ReadInt32(), indices=r.ReadInt32();
                blubBind=new Vector3[count]; blubPose=new Vector3[count]; blubWeights=new Vector4[count];
                var normal=new Vector3[count]; var uv=new Vector2[count]; var triangles=new int[indices];
                // The original sculpt faces 34 degrees off its reversed Z axis.
                // Align both arms with local +Z before deriving the crawl weights.
                Quaternion toForward=Quaternion.AngleAxis(180f-34f,Vector3.up);
                for(int i=0;i<count;i++)
                {
                    // Rotate the bind pose and its normals together. Navigation and strikes still use local +Z.
                    Vector3 original=BlubVector(r), n=BlubVector(r);
                    Vector3 p=blubBind[i]=toForward*original;
                    normal[i]=toForward*n;
                    uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    float side=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.78f,Mathf.Abs(p.x)));
                    float bottom=1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.65f,p.y));
                    float arm=bottom*Mathf.Clamp01(side+Mathf.InverseLerp(.46f,1.03f,p.z));
                    blubWeights[i]=new Vector4(arm,Mathf.Clamp01(.5f+2.6f*p.x),
                        Mathf.Clamp01(p.y*1.6f),Mathf.InverseLerp(.05f,-1.15f,p.z));
                }
                for(int i=0;i<indices;i++) triangles[i]=r.ReadUInt16();
                blubMesh=new Mesh {name="The Remnant / Blub"};
                blubMesh.MarkDynamic();
                blubMesh.vertices=blubBind; blubMesh.normals=normal; blubMesh.uv=uv; blubMesh.triangles=triangles;
                blubMesh.RecalculateTangents();
                blubMesh.bounds=new Bounds(Vector3.up*.68f,new Vector3(4.2f,2.8f,5.6f));
                runtimeAssets.Add(blubMesh);
                remnantSkin=MakeMaterial(new Color(.79f,.38f,.37f),.48f,SurfaceTexture("BlubSkin66"));
                ApplySurfaceNormal(remnantSkin,"BlubNormal66",.8f,Vector2.one);
                remnantSkin.EnableKeyword("_EMISSION");
            }
            }
            BuildGlob();
            remnant=Node("THE REMNANT",room.transform,Vector3.zero);
            remnant.layer=ExteriorLayer;
            if(rigged135) AttachRemnant135();
            else
            {
                remnant.AddComponent<MeshFilter>().sharedMesh=blubMesh;
                var renderer=remnant.AddComponent<MeshRenderer>();renderer.sharedMaterial=remnantSkin;remnantRenderer135=renderer;
            }
            blubFeet=AudioAt(remnant.transform,"Adhesion",Vector3.up*.15f,true);
            blubMouth=AudioAt(remnant.transform,"Air sac",Vector3.up*.68f,true);
            blubWhisper=AudioAt(remnant.transform,"Swallowed voices",Vector3.up*.57f,true);
            foreach(var s in new[]{blubFeet,blubMouth,blubWhisper})
            {
                s.rolloffMode=AudioRolloffMode.Linear; s.minDistance=2f; s.maxDistance=17f;
                s.spatialBlend=1f; s.priority=42;
            }
            for(int i=0;i<4;i++) blubPull[i]=Resources.Load<AudioClip>("Remnant65/Pull"+i);
            blubTell=Resources.Load<AudioClip>("Remnant65/Tell");
            BuildRemnantSound();
            BuildCues73();
            BuildFacade73();
            blubDeath=Resources.Load<AudioClip>("Remnant65/Collapse");
            remnant.SetActive(false);
        }

        private void PoseBlub(float stride, float wind, float blow, float height)
        {
            if(PoseRemnant135(stride,wind,blow,height)) return;
            float a=blubBeat*Mathf.PI, t=Time.time;
            float sway=Mathf.Sin(a)*stride, reach=Mathf.Cos(a)*stride, squeeze=Mathf.Cos(a*2f)*stride;
            float breath=.059f*Mathf.Sin(3.7f*t)+.028f*Mathf.Sin(7.46f*t)+.094f*squeeze;
            float side=remnantSwings%2==0?1f:-1f;
            float armLift=.25f*wind+.15f*blow;
            // During a strike the extended fingertips can reach past the body clearance.
            Transform actor=remnant.transform;
            Vector3 anchor=actor.position;
            bool rail=anchor.z>8.5f && anchor.z<17.5f;
            bool disposal=Mathf.Abs(anchor.x-WasteSite.x)<4.5f && Mathf.Abs(anchor.z-WasteSite.z)<5.5f;
            Matrix4x4 toWorld=actor.localToWorldMatrix, toLocal=actor.worldToLocalMatrix;
            for(int i=0;i<blubBind.Length;i++)
            {
                Vector3 p=blubBind[i]; Vector4 w=blubWeights[i];
                float lr=2f*w.y-1f, arm=w.x;
                float high=w.z, tail=w.w;
                float push=lr*reach;
                float swing=remnantMotion==RemnantMotion.Slam?0f:arm*(.5f+.5f*lr*side);
                float ripple=.036f*Mathf.Sin(t*5f-p.z*4.4f+p.x*2.7f)*high;
                float x=p.x*(1f+breath*.56f+.19f*(1-height))+.095f*sway*(tail-high)
                    +side*swing*(.18f*wind-.46f*blow);
                float z=p.z*(1f-.097f*squeeze-.10f*wind)+arm*(.275f*lr*sway-.17f*squeeze)
                    +.13f*tail*squeeze + (remnantLunge?arm:swing)*(.72f*blow-.25f*wind);
                float y=p.y*(1f+breath+.34f*wind-.18f*blow)+ripple
                    +arm*.19f*Mathf.Max(0f,push)+swing*armLift+high*.042f*sway*lr;
                if(remnantMotion==RemnantMotion.Slam){
                    y+=arm*(1.07f*wind-.38f*blow);
                    z+=arm*.29f*wind;
                }
                if(remnantMotion==RemnantMotion.Forming){
                    float heave=PourEase(5.6f,6.6f,blubAge)*(1-PourEase(7.1f,8.35f,blubAge));
                    y+=arm*heave*1.14f;
                    x+=lr*arm*.24f*heave;
                }
                Vector3 posed=new Vector3(x,Mathf.Max(-.012f,y*height),z);
                if(rail)
                {
                    Vector3 world=toWorld.MultiplyPoint3x4(posed);
                    if(Mathf.Abs(world.x-GateCentres[0])>2.48f && Mathf.Abs(world.x-GateCentres[1])>2.48f &&
                       (world.z-13f)*(anchor.z<13f?-1f:1f)<.16f)
                    {
                        world.z=anchor.z<13f?12.84f:13.16f;
                        posed=toLocal.MultiplyPoint3x4(world);
                    }
                }
                if(disposal)
                {
                    // The underside conforms to the real basin as the monster clambers
                    // up the slope. Do not let animated limbs disappear into the earth.
                    Vector3 world=toWorld.MultiplyPoint3x4(posed);
                    float ground=Earth108(world)+.008f;
                    if(world.y<ground)
                    {
                        world.y=ground;
                        posed=toLocal.MultiplyPoint3x4(world);
                    }
                }
                blubPose[i]=posed;
            }
            blubMesh.SetVertices(blubPose,0,blubPose.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            remnantSkin.SetColor("_EmissionColor",new Color(.44f,.039f,.012f)*Mathf.Max(wind*.52f,remnantFlash));
        }

        private GameObject wave108;
        private readonly Transform[] haze108=new Transform[20];
        private readonly Transform[] clods108=new Transform[56],dust108=new Transform[28];
        private Vector3 origin108;
        private float radius108,previousDistance108,nextSlam108;
        private bool struck108;
        private void BuildWave108(Material dirt,Material soil){
            wave108=Node("Ground slam",room.transform,Vector3.zero);
            for(int j=0;j<clods108.Length;j++){
                clods108[j]=Cube("Broken earth",wave108.transform,Vector3.zero,Vector3.one,j%3==0?soil:dirt).transform;
                clods108[j].localRotation=Quaternion.Euler(13+j%4*7,j*360f/56f,17*(j%3-1));
            }
            for(int j=0;j<dust108.Length;j++)
                dust108[j]=Shape("Loose grit",PrimitiveType.Sphere,wave108.transform,Vector3.zero,Vector3.one,dirt).transform;
            var grit=new Texture2D(64,64,TextureFormat.RGBA32,true);
            runtimeAssets.Add(grit);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float falloff=Mathf.Clamp01(1-new Vector2(x-31.5f,y-31.5f).magnitude/31.5f);
                grit.SetPixel(x,y,new Color(1,1,1,falloff*Mathf.PerlinNoise(.124f*x,.124f*y)));
            }
            grit.Apply(true,true);
            var dust=Glazing(new Color(.66f,.49f,.31f,.68f),0,grit);
            for(int i=0;i<haze108.Length;i++)
                haze108[i]=Shape("Dust plume",PrimitiveType.Quad,wave108.transform,Vector3.zero,Vector3.one,dust).transform;
            wave108.SetActive(false);
        }
        private void StopWave108(){
            if(wave108!=null)wave108.SetActive(false);
        }
        private void Slam108(){
            origin108=Flat65(remnant.transform.position);
            previousDistance108=Flat65(controller.transform.position-origin108).magnitude;
            wave108.transform.position=origin108;
            radius108=0;struck108=false;
            wave108.SetActive(true);
            nextSlam108=Time.time+8f;
            blubFeet.pitch=.67f;blubFeet.PlayOneShot(blubPull[2],1f);
            effects.PlayOneShot(hit,.86f);
        }
        private static bool Cross108(float before,float after,float oldR,float newR){
            return Mathf.Max(before-oldR,after-newR)>=-.26f && Mathf.Min(before-oldR,after-newR)<=.26f;
        }
        private void TickWave108(float dt){
            if(wave108==null || !wave108.activeSelf)return;
            float oldR=radius108;
            radius108+=dt*5.25f;
            float r=Mathf.Min(7f,radius108);
            Vector3 feet=controller.transform.position;
            float distance=Flat65(feet-origin108).magnitude;
            if(!struck108 && oldR<7f && RemnantOutside && distance<=7f &&
                Cross108(previousDistance108,distance,oldR,r) &&
                ClearScareSight(origin108+Vector3.up*(Ground65(origin108)+.85f),
                    Flat65(feet)+Vector3.up*(Ground65(feet)+.85f),false)){
                struck108=true; HurtClerk(25,"Ground slam");
            }
            previousDistance108=distance;
            float force=(1f-PourEase(7f,8.35f,radius108))*PourEase(0,.62f,r);
            for(int j=0;j<56;j++){
                float angle=j*Mathf.PI/28f;
                Vector3 dir=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                Vector3 point=origin108+dir*(r+.09f*Mathf.Sin(21*j));
                float h=force*(.34f+.12f*Mathf.Sin(j*19+radius108*4));
                point.y=Earth108(point)+h*.19f;
                clods108[j].position=point;
                clods108[j].localScale=new Vector3(.122f*r,h,.46f)*force;
                if(j%2==0){
                    Vector3 chip=point-dir*(.45f+.31f*Mathf.Sin(17*j));
                    chip.y=Earth108(chip)+force*(.48f+.37f*Mathf.Sin(radius108*3+j));
                    dust108[j/2].position=chip;
                    dust108[j/2].localScale=new Vector3(.095f,.074f,.11f)*force;
                }
            }
            for(int i=0;i<haze108.Length;i++){
                float a=i*Mathf.PI*.1f;
                Vector3 p=origin108+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*Mathf.Max(0,r-.56f);
                p.y=Earth108(p)+.31f+.13f*Mathf.Sin(7*i+r);
                haze108[i].position=p;haze108[i].rotation=roomCamera.transform.rotation;
                haze108[i].localScale=new Vector3(1.7f,.93f,1f)*force;
            }
            if(screen==ScreenAt.None && distance<10f){
                float shake=(1-distance*.1f)*(.034f*(1-PourEase(0,2,radius108))+.022f*force*(1-Mathf.Clamp01(Mathf.Abs(distance-r))));
                roomCamera.transform.localPosition=Vector3.up*1.66f+new Vector3(Mathf.Sin(radius108*13f),Mathf.Cos(radius108*18f),0)*shake;
            }
            if(radius108>=8.35f)StopWave108();
        }

        private void BlubState(RemnantMotion state)
        {
            remnantMotion=state; blubAge=0;
        }

        private void AwakenRemnant()
        {
            ResetConsumption73();
            BuildRemnant();
            StopWave108();nextSlam108=Time.time;
            ClearGlob(); globCooldown=.5f;
            rollingTank=false;
            tankPhase=TankPhase.Fighting;
            wheelSpeed69=0;
            tankCollider.enabled=true;
            remnantHP=RemnantMax; remnantSwings=pullIndex=0;
            blubStride=blubBeat=remnantFlash=0f;
            remnantGait135=remnantIdle135=0f;
            nextBlubVoice=Time.time+BlubGrowthDuration+.15f;
            wasSheltered=struckClerk=remnantLunge=false;
            BeginPour();
            remnant.transform.SetPositionAndRotation(emergencePoint,Quaternion.LookRotation(Vector3.back));
            remnant.transform.localScale=Vector3.one*.01f;
            remnantRenderer135.enabled=false;
            remnant.SetActive(true);
            BlubState(RemnantMotion.Forming);
            blubMouth.pitch=1f;
            PoseBlub(0,0,0,.055f);
            ResetRemnantSound();
            mappedBlubCells=0;
            nextBlubRoute=0f;
        }

        private bool RemnantOutside => controller.transform.position.z>=4.77f ||
            controller.transform.position.x < -8.88f || controller.transform.position.x>4.74f;

        private bool HitRemnant(float reach,bool melee)
        {
            if(Breach73 || tankPhase!=TankPhase.Fighting || !RemnantOutside || remnantHP<=0 ||
                remnantMotion==RemnantMotion.Forming) return false;
            Transform body=remnant.transform;
            // Match the taller torso and both low ends of the rotated surface.
            Vector3 centre=body.position+Vector3.up*(.50f*BlubAdultSize.y);
            float margin=melee?.16f:0f;
            if(consumption==Consumption.Wrap && phase73>=.88f) centre=Core73;
            if(!InShot(centre,.94f+margin,reach) &&
                !InShot(centre+body.forward*1.08f-Vector3.up*.52f,.55f+margin,reach) &&
                !InShot(centre-body.forward*.91f-Vector3.up*.24f,.72f+margin,reach) &&
                !(remnantBones135!=null && (InShot(centre+body.right*1.13f-Vector3.up*.63f,.44f+margin,reach) ||
                    InShot(centre-body.right*1.13f-Vector3.up*.63f,.44f+margin,reach)))) return false;
            remnantHP=Mathf.Max(0,remnantHP-(melee?RemnantSwing:RemnantRound));
            remnantFlash=1f;
            blubFeet.PlayOneShot(blubPull[(pullIndex++)%4],.81f);
            ReactToHit73();
            if(remnantHP==0)
            {
                ClearGlob();
                StopWave108();
                StartChaseOutro();
                BlubState(RemnantMotion.Collapse);
                blubWhisper.Stop(); blubMouth.Stop(); blubMouth.PlayOneShot(blubDeath,.94f);
            }
            return true;
        }

        private void AnimateRemnant()
        {
            float dt=Time.deltaTime;
            remnantFlash=Mathf.Max(0,remnantFlash-5f*dt);
            if(remnantMotion!=RemnantMotion.Forming && !tankCollider.enabled && Flat65(controller.transform.position-wasteTank.position).magnitude>.87f)
                tankCollider.enabled=true;
            TickWave108(dt);
            if(shift.Mode==TurnMode.Finished || AdvanceGoal73(dt)) return;
            TickGlob(dt);
            if(shift.Mode==TurnMode.Finished) return;
            blubAge+=dt;
            Transform body=remnant.transform;
            bool outside=RemnantOutside && !Rushing73;
            Vector3 goal=Rushing73?Approach73:outside?controller.transform.position:new Vector3(.35f,0,6.65f);
            Vector3 gap=Flat65(goal-body.position);
            float distance=gap.magnitude, speed=0, wind=0, blow=0, height=1;
            if(remnantHP>0 && remnantMotion!=RemnantMotion.Forming)
            {
                if(!outside && remnantMotion!=RemnantMotion.Hunt)
                {
                    ClearGlob();
                    BlubState(RemnantMotion.Hunt);
                }
                if(outside && wasSheltered) BlubState(RemnantMotion.Recover);
                if(outside && Time.time>=nextBlubVoice)
                {
                    blubWhisper.pitch=.48f+.08f*(pullIndex%3);
                    blubWhisper.PlayOneShot(syllables[pullIndex%syllables.Length],.44f);
                    blubWhisper.PlayOneShot(syllables[(pullIndex+2)%syllables.Length],.26f);
                    nextBlubVoice=Time.time+3.1f+.83f*(pullIndex%4);
                }
            }
            wasSheltered=!outside && !Rushing73;
            bool clear=distance<4.2f && ClearDisposalSpan124(body.position,goal,.09f) &&
                ClearScareSight(body.position+Vector3.up*.6f,goal+Vector3.up*.78f,false);
            switch(remnantMotion)
            {
                case RemnantMotion.Forming:
                    ScanWoodland(800); // Spread physics queries over the emergence.
                    Vector3 previous=body.position;
                    height=AnimatePour(blubAge);
                    // Animate alternating crawls while the fixed exit spline moves the body.
                    if(blubAge>=9.0f)
                        speed=Mathf.Min(1.35f,Flat65(body.position-previous).magnitude/Mathf.Max(.0001f,dt));
                    SoundEmergence(blubAge);
                    if(blubAge>=BlubGrowthDuration){nextSlam108=Time.time+.75f;BlubState(RemnantMotion.Hunt);}
                    break;
                case RemnantMotion.Slam:
                    wind=PourEase(0,1.04f,blubAge)*(1-PourEase(1.05f,1.30f,blubAge));
                    blow=PourEase(1.05f,1.30f,blubAge);
                    height=1+.09f*wind-.31f*blow;
                    if(blubAge>=1.30f && !struckClerk){
                        struckClerk=true;
                        Slam108();
                    }
                    if(blubAge>=1.52f)BlubState(RemnantMotion.Recover);
                    break;
                case RemnantMotion.Hunt:
                    if(outside && PlayerCanReact && !globInFlight && distance<=5f && Time.time>=nextSlam108 &&
                        ClearScareSight(body.position+Vector3.up*1.42f,goal+Vector3.up*1.18f,false)){
                        struckClerk=false;remnantLunge=throwingGlob=false;
                        BlubState(RemnantMotion.Slam);
                        blubMouth.pitch=.70f;blubMouth.PlayOneShot(blubTell,.94f);
                    }
                    else if(outside && PlayerCanReact && !globInFlight && globCooldown<=0 && distance>=4.15f && distance<13f &&
                        ClearScareSight(body.position+Vector3.up*1.52f,goal+Vector3.up*.92f,false))
                    {
                        strikeHeading=gap.normalized;
                        globAim=goal+Vector3.up*1.22f;
                        throwingGlob=true; remnantLunge=false;
                        BlubState(RemnantMotion.Telegraph);
                        blubMouth.pitch=1.21f; blubMouth.PlayOneShot(blubTell,.88f);
                    }
                    else if(outside && clear && distance<3.32f && PlayerCanReact && !globInFlight)
                    {
                        strikeHeading=distance>.01f?gap.normalized:body.forward;
                        remnantLunge=distance>1.82f;
                        remnantSwings++; struckClerk=false;
                        BlubState(RemnantMotion.Telegraph);
                        blubMouth.pitch=remnantLunge?1.09f:.87f;
                        blubMouth.PlayOneShot(blubTell,.88f);
                    }
                    else if(Rushing73 || distance>(outside?1.12f:.55f))
                    {
                        Vector3 heading=Rushing73?RushRoute73(body.position):BlubRoute(body.position,goal);
                        if(heading.sqrMagnitude>.0001f)
                        {
                            body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(heading),dt*360f);
                            float alignment=Mathf.InverseLerp(.50f,.98f,Vector3.Dot(body.forward,heading.normalized));
                            float drive=(outside && !Rushing73?2.592f:Rushing73?2.16f:1.86f)*alignment*Pace73;
                            Vector3 before=body.position;
                            float step=drive*dt*(remnantBones135!=null?1f:1f-.68f*Mathf.Cos(blubBeat*6.28318f));
                            MoveBlub(body,heading.normalized*(Rushing73?Mathf.Min(heading.magnitude,step):step));
                            speed=Flat65(body.position-before).magnitude/Mathf.Max(.0001f,dt);
                        }
                    }
                    break;
                case RemnantMotion.Telegraph:
                    float warning=throwingGlob?GlobWindup:remnantLunge?1.05f:.86f;
                    body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(strikeHeading),dt*270);
                    wind=Mathf.SmoothStep(0,1,blubAge/warning);
                    if(throwingGlob)
                    {
                        WindUpGlob(wind);
                        if(blubAge>=warning)
                        {
                            ReleaseGlob(); BlubState(RemnantMotion.Recover);
                        }
                    }
                    else
                    {
                        if(remnantLunge) height=1f-.30f*wind;
                        if(blubAge>=warning) BlubState(RemnantMotion.Strike);
                    }
                    break;
                case RemnantMotion.Strike:
                    float phase=Mathf.Clamp01(blubAge/.39f);
                    blow=Mathf.Sin(phase*Mathf.PI); wind=1f-Mathf.Clamp01(phase*3);
                    if(remnantLunge)
                    {
                        height=.70f+.30f*Mathf.Clamp01(phase*3f)+.17f*blow;
                        // Integrate the push-off over each frame, independent of render rate.
                        float u0=Mathf.Clamp01((blubAge-dt)/.34f);
                        float u1=Mathf.Clamp01(blubAge/.34f);
                        float travel=2.06f*(Mathf.SmoothStep(0,1,u1)-Mathf.SmoothStep(0,1,u0));
                        MoveBlub(body,strikeHeading*Mathf.Min(travel,Mathf.Max(0f,distance-1.10f)));
                    }
                    gap=Flat65(goal-body.position);
                    if(!struckClerk && outside && phase>.19f && blubAge-dt<.363f &&
                        gap.magnitude<(remnantLunge?1.42f:2.08f) &&
                        (gap.magnitude<.65f || Vector3.Dot(gap.normalized,strikeHeading)>(remnantLunge?.54f:.03f)) &&
                        ClearDisposalSpan124(body.position,goal,.09f) &&
                        ClearScareSight(body.position+Vector3.up*.55f,goal+Vector3.up*.87f,false))
                    {
                        struckClerk=true;
                        HurtClerk(remnantLunge?LungeDamage:HeavyDamage,remnantLunge?"Lunge":"Heavy swing");
                    }
                    if(phase>=1) BlubState(RemnantMotion.Recover);
                    break;
                case RemnantMotion.Recover:
                    // Track the player again after the committed attack has ended.
                    if(outside && distance>.01f)
                        body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(gap),dt*210f);
                    height=.69f+.31f*Mathf.SmoothStep(0,1,blubAge/1.365f);
                    if(blubAge>1.365f) BlubState(RemnantMotion.Hunt);
                    break;
                case RemnantMotion.Collapse:
                    height=1f-Mathf.SmoothStep(0,1,blubAge/1.45f);
                    if(retreatSkin73>0f)
                    {
                        float pull=1f-PourEase(0f,1.22f,blubAge);
                        DressFacade73(retreatSkin73*pull);
                        stainLight73.intensity*=pull;
                        body.position=Flat65(body.position)+Vector3.up*(retreatY73*pull);
                        if(pull<=0f) { facade73.SetActive(false); retreatSkin73=0f; }
                    }
                    if(blubAge>=1.5f)
                    {
                        remnant.SetActive(false); tankPhase=TankPhase.Return;
                        ResetPour();used108=true;stain108.SetActive(true);
                        Say("Bring the empty tank back to the west alley.",3.4f);
                        return;
                    }
                    break;
            }
            if(Rushing73) routeStall73=speed<.01f?routeStall73+dt:0f;
            blubStride=Mathf.MoveTowards(blubStride,Mathf.Clamp01(speed),dt*5);
            float old=blubBeat;
            blubBeat+=speed*dt*.93f;
            if((int)old!=(int)blubBeat)
            {
                blubFeet.pitch=.91f+.054f*(pullIndex%4);
                blubFeet.PlayOneShot(blubPull[(pullIndex++)%4],.77f);
            }
            PoseBlub(blubStride,wind,blow,height);
        }
    }
}
