using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private class Figure93
        {
            public Transform root,hips,torso,head,mouth;
            public Material portrait;
            public Material[] cast96;
            public SkinnedMeshRenderer model;
            public Transform[] thighs=new Transform[2],shins=new Transform[2],arms=new Transform[2],elbows=new Transform[2];
        }
        private Figure93 phantom93,guest93;
        private Figure93 MakeFigure93(Transform parent,bool nightmare)
        {
            var f=new Figure93();
            Transform Joint(string name,Transform t,float x,float y,float z)=>Node(name,t,new Vector3(x,y,z)).transform;
            f.root=Joint(Name92,parent,0,0,0);
            f.hips=Joint("Pelvis",f.root,0,.89f,0);
            f.torso=Joint("Spine",f.hips,0,0,0);
            f.head=Joint("Head",f.torso,0,.504f,0);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                f.arms[i]=Joint("Shoulder",f.torso,.179f*side,.408f,0);
                f.elbows[i]=Joint("Elbow",f.arms[i],0,-.298f,0);
                f.thighs[i]=Joint("Hip",f.hips,.091f*side,0,0);
                f.shins[i]=Joint("Knee",f.thighs[i],0,-.407f,0);
            }
            Bind94(f);
            if(nightmare)
            {
                var mark=MakeMaterial(new Color32(93,52,68,255),.12f);
                var lips=MakeMaterial(new Color32(106,25,32,255),.26f);
                var enamel=MakeMaterial(new Color32(231,213,167,255),.32f,emission:.11f);
                for(int i=0;i<2;i++)
                {
                    int side=i*2-1;
                    Part92("Bruise",f.arms[i],new Vector3(.026f*side,-.206f,.029f),new Vector3(.041f,.076f,.027f),mark);
                    Part92("Bruise",f.elbows[i],new Vector3(0,-.073f-.058f*i,.033f),new Vector3(.047f,.077f,.018f),mark);
                    Part92("Bruise",f.shins[i],new Vector3(.018f*side,-.133f,.049f),new Vector3(.052f,.085f,.025f),mark);
                }
                f.mouth=Joint("Scream",f.head,0,.119f,.111f);
                Part92("Lip",f.mouth,Vector3.zero,new Vector3(.227f,.306f,.073f),lips);
                Part92("Throat",f.mouth,Vector3.forward*.013f,new Vector3(.205f,.279f,.073f),rubber);
                for(int row=0;row<2;row++)
                for(int k=0;k<32;k++)
                {
                    float a=(k+.5f*row)*Mathf.PI/16;
                    var point=new Vector3(Mathf.Cos(a)*(.098f-row*.019f),Mathf.Sin(a)*(.131f-row*.024f),.043f-row*.003f);
                    var tip=point*.64f;tip.z=.062f;tip.y+=.009f*Mathf.Sin(13*k);
                    HardwareTube("Tooth",f.mouth,new[]{point,Vector3.Lerp(point,tip,.47f),tip},new[]{.0103f,.0072f,.0007f},7,enamel);
                }
                f.mouth.localScale=Vector3.one*.82f;
                f.mouth.gameObject.SetActive(false);
            }
            return f;
        }
        private static void Rise93(Figure93 f,float age)
        {
            float sit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,1.52f,age));
            float crouch=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.93f,1.87f,age));
            float stand=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.76f,2.77f,age));
            foreach(var material in f.cast96)material.SetFloat("_Identity",1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,1.73f,age)));
            float hip=-87+sit*22+crouch*6+59*stand;
            float knee=7+106*crouch-113*stand;
            float h=.49f+.407f*Mathf.Cos(hip*Mathf.Deg2Rad)+.407f*(Mathf.Cos((hip+knee)*Mathf.Deg2Rad)-1);
            f.hips.localPosition=Vector3.up*Mathf.Lerp(.158f,h,crouch);
            f.torso.localRotation=Quaternion.Euler(-87+99*sit+23*crouch-35*stand,0,0);
            f.head.localRotation=Quaternion.Euler(2+21*sit-24*stand,0,7-6*stand);
            for(int j=0;j<2;j++)
            {
                f.thighs[j].localRotation=Quaternion.Euler(hip,0,0);
                f.shins[j].localRotation=Quaternion.Euler(knee,0,0);
                f.arms[j].localRotation=Quaternion.Euler(-5-28*sit+26*stand,0,(j*2-1)*(19-14*stand));
                f.elbows[j].localRotation=Quaternion.Euler(-7-25*sit+23*stand,0,0);
            }
        }
    }
}
