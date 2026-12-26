using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private Mesh customerNeckMesh;
        private Vector3[] customerNeckPoints;
        private const int NeckSides = 32;
        private static readonly float[] NeckHeight = {1.485f,1.505f,1.525f,1.545f,1.565f,1.585f,1.603f,1.621f,1.640f};
        private static readonly float[] NeckWidth = {.084f,.071f,.058f,.050f,.044f,.042f,.044f,.049f,.037f};
        private static readonly float[] NeckDepth = {.066f,.060f,.052f,.045f,.042f,.041f,.043f,.044f,.030f};
        private static readonly float[] NeckBuild = {1.00f,.98f,1.04f,.99f,1.02f,1.00f,.97f,1.03f,1.01f,.99f,.98f};

        private void BuildCustomerNeck()
        {
            customerNeckPoints = new Vector3[NeckSides*NeckHeight.Length];
            var uv = new Vector2[customerNeckPoints.Length];
            var triangles = new List<int>();
            for(int r=0;r<NeckHeight.Length;r++) for(int c=0;c<NeckSides;c++)
            {
                int a=r*NeckSides+c, b=r*NeckSides+(c+1)%NeckSides;
                uv[a]=new Vector2(c/(float)NeckSides, r/(float)(NeckHeight.Length-1));
                if(r+1<NeckHeight.Length) AddFaceStrip(triangles,a,b,a+NeckSides,b+NeckSides);
            }
            customerNeckMesh=new Mesh {name="Anatomical neck with jaw and shoulder transitions",vertices=customerNeckPoints,uv=uv,triangles=triangles.ToArray()};
            customerNeckMesh.MarkDynamic();
            runtimeAssets.Add(customerNeckMesh);
            var obj=Node("Neck and trapezius",body,Vector3.zero);
            obj.AddComponent<MeshFilter>().sharedMesh=customerNeckMesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=skin;
            UpdateCustomerNeck();
        }

        private void UpdateCustomerNeck()
        {
            if(customerNeckMesh==null || head==null) return;
            float build=NeckBuild[currentLookIndex]*(FeminineFrame(currentLookIndex)?.91f:1f);
            for(int r=0;r<NeckHeight.Length;r++)
            for(int c=0;c<NeckSides;c++)
            {
                float a=c*2f*Mathf.PI/NeckSides;
                float y=NeckHeight[r]+(head.localScale.y-.91f)*-.08f*(r/(float)(NeckHeight.Length-1));
                float taper=Mathf.Lerp(1f,build,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.50f,1.58f,y)));
                // The throat is slightly ahead of the back of the skull, not centered under the chin.
                float centerZ=Mathf.Lerp(.010f,.014f,Mathf.InverseLerp(1.48f,1.64f,y));
                float tendon=Mathf.Exp(-Mathf.Pow((y-1.56f)/.050f,2))*Mathf.Pow(Mathf.Abs(Mathf.Sin(a)),5f)*.0014f;
                var p=new Vector3(Mathf.Sin(a)*(NeckWidth[r]*taper+tendon),y,centerZ-Mathf.Cos(a)*NeckDepth[r]*taper);
                Vector3 posed=head.localPosition+head.localRotation*(p-head.localPosition);
                float follow=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.54f,1.635f,y));
                customerNeckPoints[r*NeckSides+c]=Vector3.Lerp(p,posed,follow);
            }
            Deform(customerNeckMesh,customerNeckPoints);
        }
    }
}
