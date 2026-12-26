using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private GameObject batStored, batInHand;
        private Collider batRackTarget;
        private Material batWood;
        private bool batHeld;
        private int batSlot = -1;
        private float batSwingAt = -10f;
        private bool ActiveBat => batHeld && batSlot == selectedSlot && carriedBody < 0;
        private GameObject MakeBatModel(Transform parent, Vector3 at)
        {
            var model = Node("Worn wooden bat",parent,at);
            // Lathed hardwood profile with a tapered handle and a rounded barrel.
            float[] y={0,.018f,.035f,.055f,.19f,.32f,.48f,.61f,.65f,.67f};
            float[] r={.019f,.027f,.021f,.014f,.014f,.024f,.033f,.037f,.034f,.003f};
            const int sides=16; var vertices=new Vector3[y.Length*sides]; var uv=new Vector2[vertices.Length];
            var tris=new System.Collections.Generic.List<int>();
            for(int j=0;j<y.Length;j++) for(int i=0;i<sides;i++)
            {
                float a=i*2f*Mathf.PI/sides; int k=j*sides+i;
                vertices[k]=new Vector3(Mathf.Sin(a)*r[j],y[j],Mathf.Cos(a)*r[j]); uv[k]=new Vector2(i/(float)sides,y[j]*2f);
                if(j+1<y.Length) {int n=j*sides+(i+1)%sides; tris.Add(k);tris.Add(n);tris.Add(k+sides);tris.Add(n);tris.Add(n+sides);tris.Add(k+sides);}
            }
            var mesh=new Mesh{name="Turned hardwood bat",vertices=vertices,uv=uv,triangles=tris.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();runtimeAssets.Add(mesh);
            model.AddComponent<MeshFilter>().sharedMesh=mesh;model.AddComponent<MeshRenderer>().sharedMaterial=batWood;
            return model;
        }
        private void BuildBat(Transform holster)
        {
            batWood=MakeMaterial(new Color32(148,106,65,255),.11f,SurfaceTexture("ApothecaryOak"));
            var mount=Node("Bat hooks below revolver",holster,new Vector3(-.29f,-.27f,-.02f)).transform;
            mount.localRotation=Quaternion.Euler(0,0,-90f);
            batStored=MakeBatModel(mount,Vector3.zero);
            BuildWeaponNails(holster, batStored);
            batRackTarget=HitArea("Take wooden bat",mount,Vector3.up*.32f,new Vector3(.13f,.72f,.13f),ActionAt.Bat);
            batInHand=MakeBatModel(roomCamera.transform,new Vector3(.28f,-.36f,.42f));
            SetViewModelCasting(batInHand,false);batInHand.SetActive(false);
        }
        private void RefreshBatRack()
        {
            if(batStored==null)return;
            bool onRack=!batHeld && !HasLooseKind(LooseKind.Bat);
            batStored.SetActive(onRack);batRackTarget.enabled=onRack || batHeld;
        }
        private void EquipBat()
        {
            if(batHeld){StowBat();return;}
            if(HasLooseKind(LooseKind.Bat)||!EnsureInventorySpace())return;
            batHeld=true;batSlot=selectedSlot;RefreshBatRack();batInHand.SetActive(true);
        }
        private void StowBat()
        {
            batHeld=false;batSlot=-1;batSwingAt=-10f;
            if(batInHand!=null)batInHand.SetActive(false);RefreshBatRack();
        }
        private void DropBat()
        {
            if(!batHeld)return;
            Say("Return the bat to its rack. [E]", 2.6f);
        }
        private void AnimateBat(float now)
        {
            if(batInHand==null)return;
            batInHand.SetActive(ActiveBat);
            if(!ActiveBat)return;
            float age=now-batSwingAt;
            float swing=age<.55f?Mathf.Sin(Mathf.Clamp01(age/.55f)*Mathf.PI):0f;
            batInHand.transform.localPosition=new Vector3(.28f-.25f*swing,-.36f+.13f*swing,.42f+.18f*swing);
            batInHand.transform.localRotation=Quaternion.Euler(18f+72f*swing,0,-18f+78f*swing);
        }
        private void SwingBat()
        {
            if(Time.time-batSwingAt<.68f)return;
            batSwingAt=Time.time;effects.PlayOneShot(tap,.45f);
            const float reach=2.1f;
            if(HitRemnant(reach,true)) return;
            if(HitClosingRunner137(reach))return;
            // A bat can drive the shadow away, but the vent creature is immune.
            if(blackShape.activeSelf && (InShot(shadowChest.position,.58f,reach)||InShot(ShadowFacePoint(shadowHead),.35f,reach)))
            {
                if(!CanStrikeBlackShapeFromHere120()) { Say("Go outside to drive it away.",2.2f); return; }
                effects.PlayOneShot(hit,.9f);
                if(DismissFirstBlackout143())return;
                if(generatorSabotage)RepelGeneratorSabotage();
                else StartShadowRetaliation();
                return;
            }
            if(tentacleActive && CreatureInShot(reach)) {effects.PlayOneShot(hit,.6f);return;}
            if(VisitorReachable && (SpecialHit137(reach) || InShot(head.position+Vector3.down*.26f,.50f,reach)))
            {effects.PlayOneShot(hit,.85f);FinishCounterIncident(fled:false,creature:false);}
        }
    }
}
