using System.Collections.Generic;
using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private GameObject seal93,wall93;
        private Collider report93;
        private readonly List<Renderer> hidden93=new List<Renderer>();
        private readonly List<Collider> disabled93=new List<Collider>();
        private bool BehindFront93(Component part,Bounds b)
        {
            if(part.transform.IsChildOf(frontDoor.Pivot)||part.transform.IsChildOf(controller.transform))return false;
            Vector3 p=b.center;
            return Mathf.Abs(p.x)<4.59f && p.z<4.52f && p.z> -4.85f && p.y>-.24f && p.y<3.64f
                && b.size.x<12 && b.size.z<14;
        }
        private void StageRestaurant93()
        {
            if(hall92==null) DiningRoom92();
            hall92.gameObject.SetActive(false);
            // The street, frame, threshold and working door remain in the same scene.
            foreach(var r in room.GetComponentsInChildren<Renderer>())
                if(r.enabled && BehindFront93(r,r.bounds)){hidden93.Add(r);r.enabled=false;}
            foreach(var c in room.GetComponentsInChildren<Collider>())
                if(c.enabled && BehindFront93(c,c.bounds)){disabled93.Add(c);c.enabled=false;}
            hall92.gameObject.SetActive(true);
            seal93.SetActive(false);
            key92.intensity=7f*brightness;
            Pose92(0);face92.SetActive(false);
            Physics.SyncTransforms();
        }
        private void RestoreRestaurant93()
        {
            foreach(var r in hidden93)if(r!=null)r.enabled=true;
            foreach(var c in disabled93)if(c!=null)c.enabled=true;
            hidden93.Clear();disabled93.Clear();
            if(hall92!=null)hall92.gameObject.SetActive(false);
        }
        private void Clues93()
        {
            if(wall93==null)
            {
                var ink=new Material(Resources.Load<Shader>("Story93/Ink93"));
                runtimeAssets.Add(ink);
                ink.mainTexture=Resources.Load<Texture2D>("Story93/Wall");
                wall93=Shape("A broken promise",PrimitiveType.Quad,studio,new Vector3(-2.01f,1.66f,-2.876f),new Vector3(1.94f,.843f,1),ink);
                wall93.transform.localRotation=Quaternion.Euler(0,180,-5);
                var page=Node("Torn report",studio,new Vector3(.38f,.04f,-1.62f));
                page.transform.localRotation=Quaternion.Euler(0,-24,0);
                var hitBox=page.AddComponent<BoxCollider>();hitBox.size=new Vector3(.36f,.023f,.412f);
                hitBox.isTrigger=true;report93=hitBox;
                Cube("Report",page.transform,Vector3.zero,new Vector3(.334f,.003f,.338f),paperStock);
                for(int i=0;i<30;i++)
                {
                    float d=.012f+.051f*Mathf.PerlinNoise(i*.68f,8.3f);
                    Cube("Tear",page.transform,new Vector3((i-14.5f)*.0111f,0,-.169f-d*.5f),new Vector3(.0112f,.002f,d),paperStock);
                }
                var print=Sign(page.transform,new Vector3(0,.004f,0),"COUNTY POLICE\n98-117   /   B\n\n...blood everywhere...",.018f,Color.black);
                print.transform.localRotation=Quaternion.Euler(90,180,0);
            }
            wall93.SetActive(HomeNight==3);
            report93.gameObject.SetActive(HomeNight==4);
        }
        private void ReadReport93()
        {
            Backdrop();
            Color sheet=new Color32(219,209,182,255),ink=new Color32(44,45,43,255);
            Fill(new Rect(313,96,654,434),sheet);
            for(int i=0;i<109;i++)
                Fill(new Rect(313+i*6,529,6.1f,7+Mathf.PerlinNoise(i*.39f,1.21f)*65),sheet);
            Label(355,125,580,46,"COUNTY POLICE    /    ATTACHMENT B",23,ink,true);
            Label(355,173,580,35,"CASE 98-117             12 NOV 1998      22:06",17,ink);
            Fill(new Rect(355,217,555,2),ink);
            Label(355,243,545,66,"Statement recorded at the scene.\nThe witness recalls hearing",20,ink);
            Fill(new Rect(644,282,236,16),ink);
            Label(355,327,552,65,"“... blood everywhere ...”",31,new Color32(112,29,25,255),true);
            Label(355,408,542,74,"When the officers entered the living room,\nthe only person still inside was",20,ink);
            Fill(new Rect(660,452,187,17),ink);
            Label(365,603,550,40,"[E]  Put down",19,Cream,true,TextAnchor.MiddleCenter);
        }
    }
}
