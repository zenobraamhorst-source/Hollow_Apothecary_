using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private GameObject facade73, tissue73, spray73;
        private Mesh membrane73, vessels73, inner73;
        private Vector3[] surface73, tubes73;
        private Light stainLight73;
        private const int Rays73=144, Rings73=26, Veins73=28, Links73=25, Sides73=7;
        private const int Clots73=76;
        private readonly Transform[] clots73=new Transform[Clots73];
        private readonly Vector3[] origins73=new Vector3[Clots73], impulses73=new Vector3[Clots73];
        private readonly Vector3[] axes73=new Vector3[Clots73];

        private Mesh TissueMesh73(string label,Material finish,Vector3[] points,Vector2[] uv,int[] faces)
        {
            GameObject part=Node(label,tissue73.transform,Vector3.zero);
            part.layer=ExteriorLayer;
            var mesh=new Mesh {name=label};
            runtimeAssets.Add(mesh);
            mesh.MarkDynamic();
            mesh.vertices=points;
            mesh.uv=uv;
            mesh.triangles=faces;
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=finish;
            return mesh;
        }

        private void BuildFacade73()
        {
            if(facade73!=null) return;
            facade73=Node("The Consumption",room.transform,Vector3.zero);
            facade73.SetActive(false);
            tissue73=Node("Vascular growth",facade73.transform,Vector3.zero);
            spray73=Node("Rupture",facade73.transform,Vector3.zero);
            stainLight73=Node("Reflected pulse",facade73.transform,new Vector3(-.25f,2.7f,7.3f)).AddComponent<Light>();
            stainLight73.type=LightType.Point;
            stainLight73.shadows=LightShadows.None;
            stainLight73.range=9.6f;
            stainLight73.color=new Color(1f,.42f,.29f);
            var cords=new Material(remnantSkin);
            cords.color=new Color(.49f,.16f,.19f);
            cords.SetFloat("_Glossiness",.78f);
            cords.SetColor("_EmissionColor",new Color(.045f,.004f,.003f));
            runtimeAssets.Add(cords);

            // A radial surface with a folded rim. The last ring curls into the wall.
            surface73=new Vector3[(Rings73+2)*Rays73];
            var uv=new Vector2[surface73.Length];
            var faces=new int[(Rings73+1)*Rays73*6];
            int k=0;
            for(int i=0;i<Rays73;i++)
            {
                float a=i*2f*Mathf.PI/Rays73;
                Vector2 dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                for(int r=0;r<=Rings73+1;r++)
                {
                    int n=r*Rays73+i, m=r*Rays73+(i+1)%Rays73;
                    uv[n]=new Vector2(.5f,.5f)+dir*(Radius73(dir)*r/(Rings73*2.9f));
                    if(r>Rings73) continue;
                    faces[k++]=n; faces[k++]=n+Rays73; faces[k++]=m;
                    faces[k++]=m; faces[k++]=n+Rays73; faces[k++]=m+Rays73;
                }
            }
            membrane73=TissueMesh73("Blub / spreading membrane",remnantSkin,surface73,uv,faces);
            // Give the spreading skin an opaque back so it also swallows the view from inside.
            int[] back=new int[faces.Length];
            for(int i=0;i<faces.Length;i++) back[i]=faces[faces.Length-1-i];
            inner73=TissueMesh73("Window lining",cords,surface73,uv,back);

            tubes73=new Vector3[Veins73*(Links73+1)*(Sides73+1)];
            uv=new Vector2[tubes73.Length];
            faces=new int[Veins73*Links73*Sides73*6];
            k=0;
            for(int v=0;v<Veins73;v++)
            for(int j=0;j<=Links73;j++)
            for(int s=0;s<=Sides73;s++)
            {
                int n=(v*(Links73+1)+j)*(Sides73+1)+s, m=n+Sides73+1;
                uv[n]=new Vector2((float)s/Sides73,(float)j/Links73*2f);
                if(j==Links73 || s==Sides73) continue;
                faces[k++]=n; faces[k++]=n+1; faces[k++]=m;
                faces[k++]=m; faces[k++]=n+1; faces[k++]=m+1;
            }
            vessels73=TissueMesh73("Branching vessels",cords,tubes73,uv,faces);

            var random=new System.Random(7371);
            float Sample(float min,float max) => Mathf.Lerp(min,max,(float)random.NextDouble());
            for(int i=0;i<Clots73;i++)
            {
                bool timber=i%5==0, drop=!timber && i%3==0;
                float size=drop?Sample(.023f,.067f):Sample(.054f,.24f);
                Vector3 shape=new Vector3(size, size*Sample(.49f,1.08f), size*Sample(1.13f,2.24f));
                if(timber) shape=new Vector3(.048f,.055f,Sample(.19f,.60f));
                GameObject fragment=Shape("Debris",timber?PrimitiveType.Cube:PrimitiveType.Sphere,
                    spray73.transform,Vector3.zero,shape,timber?darkWood:drop?cords:remnantSkin);
                fragment.layer=ExteriorLayer;
                fragment.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                clots73[i]=fragment.transform;
                origins73[i]=new Vector3(Sample(-4.2f,4.2f),Sample(.3f,3.05f),Sample(5.15f,5.6f));
                impulses73[i]=new Vector3(Sample(-4.8f,4.8f),Sample(-1.7f,5.3f),Sample(2f,drop?16f:10.4f));
                axes73[i]=new Vector3(Sample(-460,460),Sample(-460,460),Sample(-460,460));
            }
        }

        private static float Radius73(Vector2 dir)
        {
            // Strike point is left of centre. Wrap the two windows at different rates.
            float side=(dir.x<0f?3.77f:5.57f)/Mathf.Max(.001f,Mathf.Abs(dir.x));
            float height=(dir.y<0f?1.39f:1.88f)/Mathf.Max(.001f,Mathf.Abs(dir.y));
            return Mathf.Min(side,height);
        }

        private static Vector3 Flesh73(float angle,float radius,float t)
        {
            Vector2 dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            float span=Radius73(dir);
            float delay=.21f*Mathf.Sin(7f*angle)+.18f*Mathf.Sin(13f*angle+.7f)+.09f*Mathf.Sin(23f*angle);
            float progress=PourEase(.80f,3.05f+.48f*span+delay,t);
            float distance=radius*span*Mathf.Lerp(.022f,1f,progress);
            float x=dir.x*distance, y=dir.y*distance;
            float grain=Mathf.PerlinNoise(7.5f+x*1.35f,4.8f+y*1.7f);
            float folds=.039f*Mathf.Sin(12*x+3*y+.6f*Mathf.Sin(t*4f))+.024f*Mathf.Sin(17*y-3*x);
            float pulse=.051f*Mathf.Sin(t*(7f+.53f*t)-distance*3.1f);
            float bulge=.33f*grain+.21f/(1f+distance*distance)+folds+pulse+PourEase(5.78f,6.94f,t)*(.38f+.25f*grain);
            return new Vector3(Core73.x+x,Core73.y+y,5.015f+bulge*(1f-.62f*PourEase(.88f,1f,radius)));
        }

        private static void SkinFrame73(Mesh mesh,Vector3[] points)
        {
            mesh.vertices=points;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        private void DressFacade73(float t)
        {
            if(!Breach73) spray73.SetActive(false);
            tissue73.SetActive(t>=.8f);
            stainLight73.intensity=1.6f+.38f*Mathf.Sin(t*9f)+1.85f*PourEase(5f,7f,t);
            if(t<.8f) return;
            for(int i=0;i<Rays73;i++)
            {
                float a=i*2f*Mathf.PI/Rays73;
                for(int r=0;r<=Rings73;r++)
                    surface73[r*Rays73+i]=Flesh73(a,r/(float)Rings73,t);
                Vector3 edge=surface73[Rings73*Rays73+i];
                edge.z=4.78f;
                surface73[(Rings73+1)*Rays73+i]=edge;
            }
            SkinFrame73(membrane73,surface73);
            for(int i=0;i<surface73.Length;i++) surface73[i].z=4.94f+.05f*(surface73[i].z-5f);
            SkinFrame73(inner73,surface73);
            // Branches share their parent's attachment, then diverge on the living surface.
            for(int v=0;v<Veins73;v++)
            {
                bool branch=(v&1)==1;
                int root=v/2;
                float angle=root*2f*Mathf.PI/(Veins73/2)+.087f*Mathf.Sin(root*8.15f);
                float start=branch?.39f:0f;
                float grow=PourEase((branch?3.31f:2.68f)+.12f*(root%4),5.24f+.19f*(root%5),t);
                Vector3 previous=Core73;
                for(int j=0;j<=Links73;j++)
                {
                    float f=j/(float)Links73;
                    float r=Mathf.Lerp(start,.995f,f*grow);
                    float a=angle+.072f*Mathf.Sin(r*11f+root)+.03f*Mathf.Sin(r*19f);
                    if(branch) a+=(root%2==0?1f:-1f)*.38f*(r-start);
                    Vector3 centre=Flesh73(a,r,t);
                    Vector3 tangent=j==0?new Vector3(Mathf.Cos(a),Mathf.Sin(a),0f):(centre-previous).normalized;
                    previous=centre;
                    Vector3 side=Vector3.Cross(Vector3.forward,tangent).normalized;
                    Vector3 up=Vector3.Cross(tangent,side);
                    float width=(branch?.058f:.115f)*Mathf.Sqrt(1f-f)*Mathf.Min(1f,5f*grow)*
                        (1f+.24f*Mathf.Sin(11f*t-19f*r)+.1f*Mathf.Sin(43f*r));
                    for(int s=0;s<=Sides73;s++)
                    {
                        float b=s*2f*Mathf.PI/Sides73;
                        tubes73[(v*(Links73+1)+j)*(Sides73+1)+s]=centre+
                            (side*Mathf.Cos(b)+up*Mathf.Sin(b))*width;
                    }
                }
            }
            SkinFrame73(vessels73,tubes73);
        }
    }
}
