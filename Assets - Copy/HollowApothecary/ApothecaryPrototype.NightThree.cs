using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private GameObject generatorWarningPoster;
        private float shadowRetaliationAt = -1f;

        private void BuildGeneratorWarningPoster()
        {
            generatorWarningPoster = Node("Night 3 - generator warning", room.transform, new Vector3(-3.12f,.64f,-.433f));
            Transform p = generatorWarningPoster.transform;
            var paper = MakeMaterial(new Color32(194,178,132,255), .05f, floor.mainTexture);
            var border = MakeMaterial(new Color32(87,58,34,255), .07f);
            Cube("Weathered paper",p,Vector3.zero,new Vector3(.43f,.47f,.004f),paper);
            Cube("Header stripe",p,new Vector3(0,.162f,-.003f),new Vector3(.399f,.077f,.002f),border);
            Sign(p,new Vector3(0,.162f,-.005f),"NIGHT SHIFT NOTICE",.041f,new Color32(236,221,176,255));
            Sign(p,new Vector3(0,.063f,-.004f),"IF YOU HEAR\nKICKING",.060f,new Color32(81,35,29,255));
            Sign(p,new Vector3(0,-.046f,-.004f),"CHECK THE GENERATOR.",.040f,new Color32(43,38,28,255));
            Sign(p,new Vector3(0,-.127f,-.004f),"DRIVE THE ENTITY AWAY.",.040f,new Color32(43,38,28,255));
            Sign(p,new Vector3(0,-.193f,-.004f),"DO NOT IGNORE IT.",.030f,new Color32(81,35,29,255));
            foreach(float x in new[]{-.195f,.195f}) foreach(float y in new[]{-.215f,.215f})
                Shape("Poster pin",PrimitiveType.Sphere,p,new Vector3(x,y,-.004f),new Vector3(.010f,.010f,.006f),iron);
            generatorWarningPoster.SetActive(false);
        }

        private void BuildWeaponNails(Transform rack, GameObject weapon)
        {
            // Measure actual model vertices after the rack orientation is applied.
            float minX=float.PositiveInfinity,maxX=float.NegativeInfinity;
            foreach(var filter in weapon.GetComponentsInChildren<MeshFilter>(true))
                if(filter.sharedMesh != null) foreach(var v in filter.sharedMesh.vertices)
                {
                    var p=rack.InverseTransformPoint(filter.transform.TransformPoint(v));
                    minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);
                }
            if(float.IsInfinity(minX)||maxX-minX<.02f)return;
            foreach(float fraction in new[]{.22f,.77f})
            {
                float x=Mathf.Lerp(minX,maxX,fraction), low=float.PositiveInfinity, front=0f;
                foreach(var filter in weapon.GetComponentsInChildren<MeshFilter>(true))
                    if(filter.sharedMesh!=null) foreach(var v in filter.sharedMesh.vertices)
                    {
                        var p=rack.InverseTransformPoint(filter.transform.TransformPoint(v));
                        if(Mathf.Abs(p.x-x)<(maxX-minX)*.12f){low=Mathf.Min(low,p.y);front=Mathf.Min(front,p.z);}
                    }
                if(float.IsInfinity(low))continue;
                float rear=.085f, tip=front-.013f, length=rear-tip;
                Shape("Steel support nail",PrimitiveType.Cylinder,rack,new Vector3(x,low-.005f,(rear+tip)*.5f),new Vector3(.010f,length*.5f,.010f),iron).transform.localRotation=Quaternion.Euler(90f,0,0);
                Shape("Nail head",PrimitiveType.Cylinder,rack,new Vector3(x,low-.005f,tip),new Vector3(.022f,.003f,.022f),iron).transform.localRotation=Quaternion.Euler(90f,0,0);
            }
        }

        private void StartShadowRetaliation()
        {
            if(ShadowAttackActive || !blackShape.activeSelf)return;
            generatorSabotage=false;
            generatorImpacts.Clear();
            BeginShadowLeap(Time.time, isTest:false, retaliation:true);
        }
    }
}
