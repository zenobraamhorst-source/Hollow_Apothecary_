using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // Millimetre-scale cross sections measured from the inner lip. Adjacent bands share vertices.
        private static readonly float[] OralDepth = {0,.0045f,.0085f,.013f,.020f,.026f,.031f,.037f,.047f,.060f};
        private static readonly float[] OralWidth = {1,.98f,.95f,.97f,.92f,.85f,.74f,.60f,.38f,.024f};
        private static readonly float[] OralHeight = {1,.94f,.87f,.95f,.94f,.90f,.82f,.72f,.52f,.025f};
        private Mesh pillarPatchMesh;
        private Vector3[] patchVertices;
        private bool pillarInflamed;
        private const int PatchSides = 13;
        private static readonly Vector2[] PatchSites = {
            new Vector2(2.69f,6.51f), new Vector2(3.08f,6.22f), new Vector2(3.39f,6.86f),
            new Vector2(.32f,6.38f), new Vector2(-.11f,6.73f)
        };

        private Vector3 OralSurface(float angle, int ring, float open, float swallow, float width, float height, float mid)
        {
            if (ring == CavityRings - 1) return new Vector3(0f,mid,LipDepth(0f,0f,open) + OralDepth[ring]);
            float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
            // The lateral pillars share the cheek wall. The uvular fold descends from the midline of the soft palate.
            float arch = ring == 6 ? 1f : ring == 5 || ring == 7 ? .42f : 0f;
            float uvula = Mathf.Exp(-x*x*54f) * Mathf.Max(0f,y) * arch;
            float side = Mathf.Pow(Mathf.Abs(x),4f) * arch;
            float z = LipDepth(x,y,open) + OralDepth[ring] - .0032f*side;
            return new Vector3(width*x*(OralWidth[ring] - side*.14f),
                mid + height*(y*OralHeight[ring] - .56f*uvula + .12f*swallow*arch), z);
        }

        private void SetCavityBands(Transform parent, params Material[] finishes)
        {
            int[] all = mouthMesh.triangles;
            // Each material owns consecutive rings. No overlay shells or duplicate shadow surfaces.
            int[] counts = {3,2,2,1,1};
            mouthMesh.subMeshCount = counts.Length;
            int start = 0;
            for (int i=0;i<counts.Length;i++)
            {
                int count = counts[i]*MouthSides*6;
                int[] section = new int[count];
                System.Array.Copy(all,start,section,0,count);
                mouthMesh.SetTriangles(section,i);
                start += count;
            }
            parent.Find(mouthMesh.name).GetComponent<MeshRenderer>().sharedMaterials = finishes;
        }

        private void BuildPillarPatches(Material tissue)
        {
            patchVertices = new Vector3[PatchSites.Length*(PatchSides+1)];
            int[] faces = new int[PatchSites.Length*PatchSides*3];
            int t=0;
            for(int p=0;p<PatchSites.Length;p++)
                for(int i=0;i<PatchSides;i++)
                {
                    int root=p*(PatchSides+1), a=root+1+i, b=root+1+(i+1)%PatchSides;
                    faces[t++]=root; faces[t++]=b; faces[t++]=a;
                }
            pillarPatchMesh = new Mesh {name="Irregular mucosal marks", vertices=patchVertices, triangles=faces};
            runtimeAssets.Add(pillarPatchMesh);
            AttachMesh(throatSpots,pillarPatchMesh,tissue);
            throatSpots.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void FitPillarPatches(float open,float swallow,float width,float height,float mid)
        {
            for(int p=0;p<PatchSites.Length;p++)
                for(int i=0;i<=PatchSides;i++)
                {
                    float t=(i-1)*Mathf.PI*2f/PatchSides;
                    float r=i==0 ? 0f : .89f+.11f*Mathf.Sin(3*t+p);
                    float a=PatchSites[p].x+(p%2==0?.152f:.183f)*r*Mathf.Cos(t);
                    float depth=PatchSites[p].y+.51f*r*Mathf.Sin(t);
                    int k=Mathf.FloorToInt(depth);
                    Vector3 point=Vector3.Lerp(OralSurface(a,k,open,swallow,width,height,mid),
                        OralSurface(a,k+1,open,swallow,width,height,mid),depth-k);
                    point.x *= .948f;
                    patchVertices[p*(PatchSides+1)+i]=point+Vector3.back*.00050f;
                }
            Deform(pillarPatchMesh,patchVertices);
        }

        private Transform BuildTongueSurface(Transform parent,Material tissue,bool split)
        {
            // A tapered closed loft with a shallow central groove, anchored on the jaw floor.
            const int rows=21, sides=32;
            var vertices=new Vector3[rows*sides];
            var triangles=new System.Collections.Generic.List<int>();
            for(int row=0;row<rows;row++)
            {
                float t=row/(float)(rows-1);
                float radius=row == 0 || row == rows-1 ? 0f : Mathf.Pow(Mathf.Max(0f,Mathf.Sin(Mathf.PI*t)),.55f);
                for(int j=0;j<sides;j++)
                {
                    float a=j*Mathf.PI*2f/sides, x=Mathf.Cos(a), y=Mathf.Sin(a);
                    float groove=Mathf.Max(0f,y)*Mathf.Exp(-x*x*25f);
                    float notch=split ? .014f*(1f-t)*(1f-t)*Mathf.Exp(-x*x*8f) : 0f;
                    vertices[row*sides+j]=new Vector3(x*radius*(split ? .009f : .0205f),
                        radius*(y*.0053f-groove*.0015f)+.0018f*t, .045f*t+notch);
                    if(row==rows-1) continue;
                    int u=row*sides+j,v=row*sides+(j+1)%sides;
                    triangles.Add(u);triangles.Add(v);triangles.Add(u+sides);
                    triangles.Add(v);triangles.Add(v+sides);triangles.Add(u+sides);
                }
            }
            var mesh=new Mesh {name=split ? "Bifid tongue tip" : "Lingual dorsum",vertices=vertices,triangles=triangles.ToArray()};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            runtimeAssets.Add(mesh);
            GameObject surface=Node(mesh.name,parent,Vector3.zero);
            AttachMesh(surface,mesh,tissue);
            return surface.transform;
        }
    }
}
