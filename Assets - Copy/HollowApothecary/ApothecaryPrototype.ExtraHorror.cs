using UnityEngine;
using System.Collections.Generic;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // Two generic inventory slots. The original interaction fields always describe only the active slot.
        private int selectedSlot, revolverSlot = -1;
        private bool gunSelected => gunHeld && selectedSlot == revolverSlot;
        private bool ActiveGun => gunSelected && carriedBody < 0;
        private sealed class PocketItem
        {
            public Medicine Medicine;
            public GameObject Model, Card;
            public SheetObject Sheet;
            public int Shelf = -1, Carton = -1, ReserveCarton = -1;
            public bool Fuel, Mop, Flipped;
            public float PaperYaw, PaperPitch, CardYaw, CardPitch;
            public int[] Reserve;
            public GameObject[] Models;
            public bool Occupied => Medicine != null || Fuel || Mop || Carton >= 0 || ReserveCarton >= 0 || Sheet != null || Card != null || (Reserve != null && Reserve.Length > 0);
        }
        private readonly PocketItem[] pockets = { new PocketItem(), new PocketItem() };
        private bool SlotOccupied(int index) => (gunHeld && revolverSlot == index) || (batHeld && batSlot == index) ||
            (index == selectedSlot ? HasItem : pockets[index].Occupied);
        private void SetMopTargets(bool active)
        {
            foreach (BodyRecord entry in bodies)
                if (entry.FallAt < 0 && entry.Blood.activeSelf) entry.StainTarget.enabled = active;
        }
        private void SavePocket()
        {
            var p = new PocketItem { Medicine=heldMedicine, Model=handItem, Shelf=shelfInHand,
                Fuel=carryingFuel, Mop=mopHeld, Carton=carriedCarton, ReserveCarton=reserveCartonInHand, Sheet=heldSheet,
                Card=holdingCard ? visitCard : null, PaperYaw=sheetYaw, PaperPitch=sheetPitch,
                Flipped=sheetFlipped, CardYaw=cardYaw, CardPitch=cardPitch,
                Reserve=reserveStack.ToArray(), Models=stackModels.ToArray() };
            ShowUtilityModels(false);
            if (p.Sheet != null) p.Sheet.Root.SetActive(false);
            if (p.Card != null) p.Card.SetActive(false);
            if (mopHeld) { moppingBody=-1; SetMopTargets(false); }
            pockets[selectedSlot]=p;
            heldMedicine=null; handItem=null; shelfInHand=-1; carryingFuel=false; mopHeld=false;
            carriedCarton=-1; reserveCartonInHand=-1; heldSheet=null; holdingCard=false; reserveStack.Clear(); stackModels.Clear();
        }
        private void LoadPocket()
        {
            var p=pockets[selectedSlot]; pockets[selectedSlot]=new PocketItem();
            heldMedicine=p.Medicine; handItem=p.Model; shelfInHand=p.Shelf; carryingFuel=p.Fuel;
            mopHeld=p.Mop; carriedCarton=p.Carton; reserveCartonInHand=p.ReserveCarton; heldSheet=p.Sheet;
            holdingCard=p.Card != null && p.Card == visitCard;
            sheetYaw=p.PaperYaw; sheetPitch=p.PaperPitch; sheetFlipped=p.Flipped; cardYaw=p.CardYaw; cardPitch=p.CardPitch;
            if(p.Reserve!=null) reserveStack.AddRange(p.Reserve);
            if(p.Models!=null) stackModels.AddRange(p.Models);
            if(heldSheet!=null) heldSheet.Root.SetActive(true);
            if(holdingCard) visitCard.SetActive(true);
            if(mopHeld) SetMopTargets(true);
            playerGrip.transform.localPosition=mopHeld ? new Vector3(.195f,-.155f,.43f) : gripHome;
            ShowUtilityModels(true);
            RefreshCartonBays();
        }
        private void SelectInventory(bool second)
        {
            int next=second ? 1 : 0;
            if(next==selectedSlot || GeneratorWorkActive || carriedBody>=0) return;
            SavePocket(); selectedSlot=next; LoadPocket();
            if(revolverInHand!=null) revolverInHand.SetActive(ActiveGun);
            if(batInHand!=null) batInHand.SetActive(ActiveBat);
            if(rightGrip!=null) rightGrip.SetActive(ActiveGun);
            if(playerGrip!=null) playerGrip.SetActive(!ActiveGun && HasItem && heldSheet==null && !holdingCard && carriedBody<0);
            if(torchModel!=null) torchModel.SetActive(false);
        }
        private bool EnsureInventorySpace()
        {
            if(carriedBody>=0 || GeneratorWorkActive) return false;
            if(!SlotOccupied(selectedSlot)) return true;
            int other=1-selectedSlot;
            if(!SlotOccupied(other)) { SelectInventory(other==1); return !SlotOccupied(selectedSlot); }
            Say("Inventory full. [R] Set items down. Return weapons to the rack.",2.8f); return false;
        }
        private void DropAllUtility()
        {
            if(carriedBody>=0) SetBodyDown();
            if(GeneratorWorkActive) { workEndsAt=0; repairingGenerator=false; }
            for(int i=0;i<2;i++) { SelectInventory(i==1); while(HasItem) DropLeftItem(); }
        }
        private void ClearAllUtility()
        {
            if(carriedBody>=0) SetBodyDown();
            if(GeneratorWorkActive) { workEndsAt=0; repairingGenerator=false; }
            for(int i=0;i<2;i++) { SelectInventory(i==1); ClearHand(); }
            selectedSlot=0;
        }
        private void ShowUtilityModels(bool visible)
        {
            if(handItem!=null) handItem.SetActive(visible);
            foreach(var model in stackModels) if(model!=null) model.SetActive(visible);
            if(carriedCarton>=0 && deliveryBoxes[carriedCarton]!=null) deliveryBoxes[carriedCarton].Model.SetActive(visible);
            if(reserveCartonInHand>=0) reserveCartons[reserveCartonInHand].SetActive(visible);
        }
        private static bool OutsideThreatArea(Vector3 p)
        {
            return p.z > 4.77f || Mathf.Abs(p.x) > 4.65f;
        }
        private static bool InStreetLight(Vector3 p)
        {
            return OutsideThreatArea(p) && Vector2.Distance(new Vector2(p.x,p.z),new Vector2(StreetLampPool.x,StreetLampPool.z)) < 1.85f;
        }
        private readonly RaycastHit[] visitorObstacles = new RaycastHit[40];
        private bool VisitorPathClear(Vector3 a, Vector3 b)
        {
            Vector3 delta = b-a;
            float distance = delta.magnitude;
            if (distance < .00001f) return true;
            int n = Physics.CapsuleCastNonAlloc(a+Vector3.up*.39f,a+Vector3.up*1.52f,.25f,delta/distance,visitorObstacles,distance+.025f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)
            {
                var c=visitorObstacles[i].collider;
                if(c==null || c.transform.IsChildOf(visitor.transform)) continue;
                return false;
            }
            return true;
        }
        private bool VisitorSeparation(Vector3 p, Vector3 old)
        {
            Vector3 player=controller.transform.position; player.y=p.y;
            if (Vector3.Distance(p,player)<.70f && Vector3.Distance(p,player)<Vector3.Distance(old,player)) return false;
            return true;
        }
        private Vector3 SafeVisitorStep(Vector3 from,Vector3 to,float step)
        {
            Vector3 next=Vector3.MoveTowards(from,to,step);
            if(VisitorPathClear(from,next) && VisitorSeparation(next,from)) return next;
            Vector3 delta=to-from;
            if(delta.sqrMagnitude<.0001f) return from;
            // Do not sidestep through door jambs. Wait for the door to clear.
            if(Mathf.Abs(from.x+.9f)<.6f && from.z>3.9f && from.z<5.4f) return from;
            Vector3 side=Vector3.Cross(Vector3.up,delta.normalized);
            foreach(float sign in new[]{1f,-1f})
            {
                next=from+(delta.normalized*.30f+side*sign*.95f).normalized*step;
                if(VisitorPathClear(from,next) && VisitorSeparation(next,from)) return next;
            }
            return from;
        }

        private int lastDamage, bloodNight;
        private float injuryAt=-100f, bloodStarted=-1f;
        private bool bloodEventUsed, flickerWasActive;
        private Texture2D injuryTexture;
        private Material bloodWallMaterial;
        private bool outdoorStalkerPreview, forestScreamPlayed, forestScreamPending;
        private AudioSource forestRefillAudio;
        private static readonly Vector3 ForestScreamSite = new Vector3(5.2f, 1.8f, 17.5f);
        private bool OutdoorAttacksAllowed => shift.Stage >= 4 || (testMode && outdoorStalkerPreview);
        private void ArmForestRefillScream()
        {
            if (!forestScreamPlayed) forestScreamPending = true;
        }
        private void UpdateForestRefillScream()
        {
            if (!forestScreamPending || GeneratorWorkActive) return;
            Vector3 feet = controller.transform.position;
            // Wait until the player has walked back up the alley toward the pharmacy entrance.
            if (feet.z < 1.8f || !OutsideThreatArea(feet)) return;
            forestScreamPending = false;
            forestScreamPlayed = true;
            PlayForestRefillScream();
        }
        private void PlayForestRefillScream()
        {
            if (forestRefillAudio == null)
            {
                forestRefillAudio = AudioAt(room.transform, "First refill scream deep in the forest", ForestScreamSite, true);
                forestRefillAudio.clip = Resources.Load<AudioClip>("Effects/ForestRefillScream");
                forestRefillAudio.spatialBlend = 1f;
                forestRefillAudio.rolloffMode = AudioRolloffMode.Linear;
                forestRefillAudio.minDistance = 12f;
                forestRefillAudio.maxDistance = 46f;
                forestRefillAudio.priority = 28;
                forestRefillAudio.volume = 1.18f;
                var lowpass = forestRefillAudio.gameObject.AddComponent<AudioLowPassFilter>();
                lowpass.cutoffFrequency = 3100f;
            }
            forestRefillAudio.Stop();
            if (forestRefillAudio.clip != null) forestRefillAudio.Play();
        }
        private bool heard110;
        private float wait111;
        private float start110=-1f;
        private int cue110;
        private readonly AudioSource[] emitters110=new AudioSource[8];
        private static readonly float[] times110={.06f,1.13f,2.83f,4.17f,5.85f,6.70f,7.22f,8.64f};
        private static readonly float[] levels110={.70f,.64f,.65f,.59f,.65f,.60f,.57f,.73f};
        private static readonly int[] bearings110={-122,61,-55,142,-160,30,106,-79};
        private static readonly string[] files110={"Voice1","Glass1","Glass2","Glass3","Voice2","Glass4","Glass5","Glass6"};
        private void StopEcho110(){
            start110=-1f;cue110=0;
            foreach(var source in emitters110)if(source!=null)source.Stop();
        }
        private void PauseEcho110(bool paused){
            if(start110<0)return;
            foreach(var source in emitters110)if(source!=null){
                if(paused)source.Pause();else source.UnPause();
            }
        }
        private void StartEcho110(bool preview){
            StopEcho110();
            if(!preview)heard110=true;
            Vector3 ear=roomCamera.transform.position;
            float facing=roomCamera.transform.eulerAngles.y;
            for(int i=0;i<emitters110.Length;i++){
                var source=emitters110[i];
                if(source==null){
                    source=emitters110[i]=AudioAt(room.transform,"Night / "+files110[i],Vector3.zero,true);
                    source.clip=Resources.Load<AudioClip>("Echo110/"+files110[i]);
                    source.rolloffMode=AudioRolloffMode.Linear;
                    source.spatialBlend=1f;source.dopplerLevel=0;source.minDistance=2.3f;source.maxDistance=14f;
                    source.spread=(i==0 || i==4)?32:8;source.volume=levels110[i];
                }
                float range=i==0?4.8f:i==4?3.7f:2.1f+.32f*(i%4);
                source.transform.position=ear+Quaternion.Euler(0,facing+bearings110[i],0)*Vector3.forward*range+
                    Vector3.up*(i%2==0?.34f:-.68f);
            }
            start110=Time.time;
        }
        private void TickEcho110(){
            if(start110<0){
                if(!heard110 && shift.Stage==5 && (shift.Mode==TurnMode.Customer || shift.Mode==TurnMode.AfterCustomer)){
                    wait111-=Time.deltaTime;
                    if((wait111<=0f || shift.Completed>=shift.Total-2) && sound && PlayerCanReact &&
                       !OutsideThreatArea(controller.transform.position) && !HorrorSceneInProgress &&
                       !SafeScareInProgress && !ListeningTestActive)StartEcho110(false);
                }
                return;
            }
            if(shift.Mode==TurnMode.Finished || OnTitle || ListeningTestActive || examRunning || ShadowAttackActive){
                StopEcho110();return;
            }
            float elapsed=Time.time-start110;
            if(elapsed>10.55f){StopEcho110();return;}
            while(cue110<times110.Length && elapsed>=times110[cue110]){
                int i=cue110++;
                var source=emitters110[i];
                if(elapsed-times110[i]<.42f && sound && source!=null && source.clip!=null)source.Play();
            }
        }

        private GameObject bloodWallRoot;
        private bool BloodBlackoutActive => bloodStarted >= 0f && (Time.time - bloodStarted) >= 14.55f && (Time.time - bloodStarted) < 15f;
        private float BloodBlackoutAlpha
        {
            get
            {
                if (bloodStarted < 0f) return 0f;
                float t = Time.time - bloodStarted;
                if (t < 14.55f || t >= 15f) return 0f;
                if (t < 14.63f) return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14.55f, 14.63f, t));
                return 1f;
            }
        }
        private void ResetExtraHorror(bool fresh)
        {
            wait111=shift.Stage==5?Random.Range(16f,96f):0f;
            lastDamage=shift.Damage; injuryAt=-100f;
            StopEcho110();
            if(fresh) { heard110=false; bloodEventUsed=false; bloodNight=Random.Range(2,4); forestScreamPlayed=false; }
            outdoorStalkerPreview = false;
            forestScreamPending = false;
            if (forestRefillAudio != null) forestRefillAudio.Stop();
            EndBloodWall();
        }
        private void DrawDamageEdges()
        {
            if (shift.Damage > lastDamage) { lastDamage=shift.Damage; injuryAt=Time.time; }

            float amount=1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.time-injuryAt)/7f));
            if(amount<=0 || OnTitle) return;
            if(injuryTexture==null)
            {
                const int size=256;
                injuryTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);
                injuryTexture.wrapMode=TextureWrapMode.Clamp;
                var pixels=new Color32[size*size];
                var rng=new System.Random(1703);
                var marks=new Vector4[62];
                for(int i=0;i<marks.Length;i++) { float x=(float)rng.NextDouble(); marks[i]=new Vector4(x<.5f?x*.42f:1f-(1f-x)*.42f,(float)rng.NextDouble(),.015f+(float)rng.NextDouble()*.065f,(float)rng.NextDouble()*.24f-.12f); }
                for(int y=0;y<size;y++) for(int x=0;x<size;x++)
                {
                    float u=x/(float)(size-1),v=y/(float)(size-1);
                    float edge=Mathf.Max(Mathf.Abs(u-.5f)*2f,Mathf.Abs(v-.5f)*1.76f);
                    float noise=Mathf.PerlinNoise(u*39f,v*35f);
                    float alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.64f,.99f,edge))*(.42f+.36f*noise);
                    foreach(var m in marks) { float dy=v-m.y; if(Mathf.Abs(dy)<m.z && Mathf.Abs(u-m.x-dy*m.w)<.0035f) alpha=Mathf.Max(alpha,.82f*(1f-Mathf.Abs(dy)/m.z)); }
                    pixels[y*size+x]=new Color32((byte)(110+noise*74),8,12,(byte)(Mathf.Clamp01(alpha)*255));
                }
                injuryTexture.SetPixels32(pixels);injuryTexture.Apply(false,true);runtimeAssets.Add(injuryTexture);
            }
            Color old=GUI.color;GUI.color=new Color(1,1,1,amount);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),injuryTexture,ScaleMode.StretchToFill,true);GUI.color=old;
        }
        private static bool IsBloodWallSurface(string name)
        {
            return name.StartsWith("Gevel ") || name.StartsWith("Lambrisering") || name == "Plint" ||
                name == "West wall plaster" || name == "West facade pier" || name == "Pier beside the entrance" ||
                name == "Sill wall beneath the left window" || name == "Left window lintel" ||
                name == "Solid wall beyond the workroom window" || name == "East wall, shop and staff door pier" ||
                name == "Workroom window apron" || name == "Workroom window lintel" ||
                name == "Wall above reserve doorway" || name == "Apothecary rear wall" ||
                name == "Processing room rear wall" || name == "Processing room side wall" ||
                name == "Reserve annex back wall" || name == "Reserve annex side wall" ||
                name == "Loket bovenbouw" || name == "Bovenpaneel personeelsdeur" ||
                name.EndsWith("ceiling perimeter trim") || name == "Ceiling perimeter trim";
        }
        private void BuildBloodWall()
        {
            Shader shader = Resources.Load<Shader>("BleedingWalls");
            if (shader == null) return;
            bloodWallMaterial = new Material(shader);
            runtimeAssets.Add(bloodWallMaterial);
            bloodWallRoot = Node("Full-surface bleeding walls", room.transform, Vector3.zero);
            // Reuse the exact meshes of all walls and panelling: no extra colliders,
            // no planes spanning the windows, no alterations to their original materials.
            foreach (var filter in room.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!IsBloodWallSurface(filter.gameObject.name) || filter.sharedMesh == null) continue;
                var overlay = Node("Blood overlay", bloodWallRoot.transform, Vector3.zero);
                overlay.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                overlay.transform.localScale = filter.transform.lossyScale;
                overlay.layer = filter.gameObject.layer;
                overlay.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = overlay.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = bloodWallMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
            bloodWallRoot.SetActive(false);
        }
        private void EndBloodWall()
        {
            StopEcho110();
            if(bloodWallRoot!=null) bloodWallRoot.SetActive(false);
            bloodStarted=-1f;
            if(flickerWasActive) RestoreBloodLights();
        }
        private void RestoreBloodLights()
        {
            flickerWasActive=false;
            foreach(var l in ceilingLights) if(l!=null) l.enabled=mainsOn;
            foreach(var l in ceilingWash) if(l!=null) l.enabled=mainsOn;
            if(entryLight!=null) entryLight.enabled=mainsOn;
            if(counterLamp!=null) counterLamp.enabled=mainsOn;
            if(customerLight!=null) customerLight.enabled=mainsOn;
            if(examinationLamp!=null) examinationLamp.enabled=lampOn;
            shelfLight.enabled = stockroomLight.enabled = stockBenchLamp.enabled = mainsOn;
            paperLight.enabled = mainsOn && deskLampOn;
        }
        private void StartBloodWall(bool preview = false)
        {
            EndBloodWall();
            if (bloodWallRoot == null) BuildBloodWall();
            if (bloodWallRoot == null) return;
            if (!preview) bloodEventUsed = true;
            bloodWallMaterial.SetFloat("_Progress", 0f);
            bloodWallMaterial.SetFloat("_FlowTime", 0f);
            bloodStarted = Time.time;
            bloodWallRoot.SetActive(true);
        }
        private void UpdateExtraHorror()
        {
            UpdateForestRefillScream();
            TickEcho110();
            if (bloodStarted<0 && !bloodEventUsed && shift.Stage>=bloodNight && shift.Stage<=3 && shift.Completed>=2 &&
                screen==ScreenAt.None && !OutsideThreatArea(controller.transform.position) && mainsOn && !HorrorSceneInProgress && !SafeScareInProgress && !examRunning)
            {
                StartBloodWall();
            }
            if(bloodStarted<0) return;
            float t=Time.time-bloodStarted;
            if(t>=15f) { EndBloodWall(); return; }
            // Twelve seconds to cover every wall, then a short hold, then a full blackout.
            bloodWallMaterial.SetFloat("_Progress", Mathf.Clamp01(t / 12f));
            bloodWallMaterial.SetFloat("_FlowTime", t);
            flickerWasActive=true;
            if (BloodBlackoutActive)
            {
                foreach (var l in ceilingLights) if (l != null) l.enabled = false;
                foreach (var l in ceilingWash) if (l != null) l.enabled = false;
                if (entryLight != null) entryLight.enabled = false;
                if (counterLamp != null) counterLamp.enabled = false;
                if (customerLight != null) customerLight.enabled = false;
                shelfLight.enabled = stockroomLight.enabled = stockBenchLamp.enabled = false;
                paperLight.enabled = false;
                if (examinationLamp != null) examinationLamp.enabled = false;
                if (paperFill != null) paperFill.enabled = false;
                return;
            }
            bool on = Mathf.PerlinNoise(t*15f,7.2f)>.44f || (t>12f && t<14.5f);
            foreach(var l in ceilingLights) if (l != null) l.enabled=mainsOn&&on;
            foreach(var l in ceilingWash) if (l != null) l.enabled=mainsOn&&on;
            if (entryLight != null) entryLight.enabled = mainsOn&&on;
            if (counterLamp != null) counterLamp.enabled = mainsOn&&on;
            if (customerLight != null) customerLight.enabled = mainsOn&&on;
            shelfLight.enabled = stockroomLight.enabled = stockBenchLamp.enabled = mainsOn && on;
            paperLight.enabled = mainsOn && deskLampOn && on;
            if (examinationLamp != null) examinationLamp.enabled=lampOn&&(Mathf.PerlinNoise(t*19f,9f)>.40f);
        }
    }
}
