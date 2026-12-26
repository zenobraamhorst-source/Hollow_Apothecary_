using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int LegSides=28,LegRings=15;
        private readonly Mesh[] humanLegMeshes=new Mesh[2];
        private readonly Vector3[][] humanLegPoints=new Vector3[2][];
        private void BuildHumanLeg(Transform leg,Transform knee,int side)
        {
            int index=side<0?0:1;
            var pts=humanLegPoints[index]=new Vector3[LegSides*LegRings];
            var uv=new Vector2[pts.Length];var tris=new List<int>();
            for(int r=0;r<LegRings;r++)for(int c=0;c<LegSides;c++)
            {
                int a=r*LegSides+c,b=r*LegSides+(c+1)%LegSides;
                uv[a]=new Vector2(c/(float)LegSides,r/(float)(LegRings-1));
                if(r+1<LegRings)AddFaceStrip(tris,a,b,a+LegSides,b+LegSides);
            }
            var mesh=humanLegMeshes[index]=new Mesh{name="Continuous knee-deforming trouser leg",vertices=pts,uv=uv,triangles=tris.ToArray()};
            mesh.MarkDynamic();runtimeAssets.Add(mesh);
            var obj=Node("Continuous trouser leg",body,Vector3.zero);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=customerTrousers;
            // Low, asymmetric shoe: heel behind the ankle and toe ahead of it. Closed sole.
            float[] height={-.429f,-.425f,-.413f,-.395f,-.379f,-.359f,-.337f};
            float[] width={.045f,.055f,.057f,.055f,.049f,.041f,.039f};
            float[] front={.142f,.150f,.151f,.145f,.117f,.066f,.045f};
            float[] back={.052f,.055f,.056f,.054f,.050f,.045f,.039f};
            var shoe=new Vector3[height.Length*LegSides+1];var su=new Vector2[shoe.Length];var st=new List<int>();
            for(int r=0;r<height.Length;r++)for(int c=0;c<LegSides;c++)
            {
                float a=c*Mathf.PI*2f/LegSides,co=Mathf.Cos(a),si=Mathf.Sin(a);
                int i=r*LegSides+c,j=r*LegSides+(c+1)%LegSides;
                shoe[i]=new Vector3(si*width[r]*(co>0?1f:.85f),height[r],-co*(co>0?front[r]:back[r]));
                su[i]=new Vector2(c/(float)LegSides,r/(float)(height.Length-1));
                if(r+1<height.Length)AddFaceStrip(st,i,j,i+LegSides,j+LegSides);
                if(r==0){st.Add(i);st.Add(j);st.Add(shoe.Length-1);}
            }
            shoe[shoe.Length-1]=new Vector3(0,height[0],-.035f);
            var sm=new Mesh{name="Low leather shoe",vertices=shoe,uv=su,triangles=st.ToArray()};sm.RecalculateNormals();sm.RecalculateBounds();runtimeAssets.Add(sm);
            var so=Node("Leather shoe",knee,Vector3.zero);so.AddComponent<MeshFilter>().sharedMesh=sm;so.AddComponent<MeshRenderer>().sharedMaterial=rubber;
        }
        private void UpdateHumanLegs()
        {
            if(humanLegMeshes[0]==null||humanLegMeshes[1]==null)return;
            float[] length={-.045f,0f,.056f,.120f,.188f,.260f,.327f,.375f,.405f,.454f,.513f,.586f,.665f,.723f,.755f};
            float[] radiusX={.076f,.084f,.087f,.084f,.078f,.070f,.060f,.054f,.051f,.052f,.056f,.053f,.047f,.045f,.043f};
            float[] radiusZ={.088f,.094f,.097f,.093f,.083f,.076f,.065f,.058f,.056f,.058f,.062f,.059f,.051f,.048f,.046f};
            Matrix4x4 toBody=body.worldToLocalMatrix;
            for(int i=0;i<2;i++)
            {
                Transform leg=i==0?leftFoot:rightFoot;
                var upper=toBody*leg.localToWorldMatrix;var lower=toBody*knees[i].localToWorldMatrix;
                var pts=humanLegPoints[i];float f=FeminineFrame(currentLookIndex)?.91f:1f;
                for(int r=0;r<LegRings;r++)for(int c=0;c<LegSides;c++)
                {
                    float a=c*Mathf.PI*2f/LegSides,d=length[r];
                    float bend=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.329f,.463f,d));
                    float fold=Mathf.Sin(a*4f+r*1.1f)*.002f;
                    Vector3 radial=new Vector3(Mathf.Sin(a)*(radiusX[r]*f+fold),0,Mathf.Cos(a)*(radiusZ[r]*f+fold));
                    Vector3 p=upper.MultiplyPoint3x4(radial+new Vector3(0,-d,-.012f*Mathf.Clamp01(d/.391f)));
                    Vector3 q=lower.MultiplyPoint3x4(radial+new Vector3(0,.391f-d,0));
                    pts[r*LegSides+c]=Vector3.Lerp(p,q,bend);
                }
                Deform(humanLegMeshes[i],pts);
            }
        }
    }
}
