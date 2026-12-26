using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private void BuildExteriorFinish144()
        {
            // New exterior-only surfaces; the interior plaster, doors, frames,
            // window panes and all their original colliders remain in place.
            Material masonry = MakeMaterial(Color.white, .13f, SurfaceTexture("WeatheredBrick144"));
            ApplySurfaceNormal(masonry, "WeatheredBrick144N", .74f, Vector2.one);
            Material limestone = MakeMaterial(new Color32(153, 145, 127, 255), .19f,
                SurfaceTexture("ApothecaryPlaster"));
            ApplySurfaceNormal(limestone, "ApothecaryPlasterNormal", .37f, Vector2.one);
            Material footing = MakeMaterial(new Color32(83, 87, 79, 255), .15f,
                (Texture)SurfaceTexture("DampPlaster") ?? plaster.mainTexture);
            ApplySurfaceNormal(footing, "DampPlasterNormal", .38f, Vector2.one);
            Material zinc = MakeMaterial(new Color32(75, 79, 77, 255), .37f,
                iron.mainTexture, .27f);
            Material roofing = MakeMaterial(new Color32(55, 58, 56, 255), .22f,
                (Texture)SurfaceTexture("DampPlaster") ?? plaster.mainTexture);
            Material green = MakeMaterial(new Color32(45, 59, 49, 255), .29f,
                (Texture)SurfaceTexture("AgedMoldyWoodPlanks") ?? wood.mainTexture);

            // Select exact outward-facing triangles of the existing wall meshes.
            // No added coplanar faces, no recut openings, no new wall collisions.
            int originalCount = room.transform.childCount;
            for (int i = 0; i < originalCount; i++)
            {
                Transform part = room.transform.GetChild(i);
                switch (part.name)
                {
                    case "Gevel continuous plaster":
                        RefaceExteriorWall144(part, Vector3.forward, masonry);
                        break;
                    case "Solid wall beyond the workroom window":
                    case "East wall, shop and staff door pier":
                    case "Workroom window apron":
                    case "Workroom window lintel":
                        RefaceExteriorWall144(part, Vector3.right, masonry);
                        break;
                    case "West wall plaster":
                        RefaceExteriorWall144(part, Vector3.left, masonry);
                        break;
                }
            }

            // The original openings run from x=-1.58 to -.22 (door),
            // x=-3.61 to -2.29 and x=.417 to 3.79 (windows).
            Transform front = Node("1998 masonry shopfront exterior finish", room.transform, Vector3.zero).transform;
            float face = FrontWallZ + FrontWallDepth * .5f;

            // Raised masonry base deliberately stops at both sides of the doorway.
            ExteriorBase144(front, -4.67f, FrontDoorOpeningLeft - .09f, face, footing, limestone);
            ExteriorBase144(front, FrontDoorOpeningRight + .09f, 4.688f, face, footing, limestone);

            // Projecting cut-stone sills and modest lintels, clear of the panes.
            WindowStone144(front, -3.61f, -2.29f, 1.05f, 2.49f, face, limestone);
            WindowStone144(front, .417f, 3.79f, .746f, 2.54f, face, limestone);
            foreach (float x in new[] { FrontDoorOpeningLeft - .19f, FrontDoorOpeningRight + .19f })
                BeveledBlock("Door masonry reveal", front, new Vector3(x, 1.252f, face+.025f),
                    new Vector3(.105f, 2.49f, .07f), .012f, limestone);
            BeveledBlock("Entrance stone lintel", front,
                new Vector3((FrontDoorOpeningLeft+FrontDoorOpeningRight)*.5f, 2.62f, face+.043f),
                new Vector3(1.70f,.135f,.14f), .017f, limestone);
            BeveledBlock("Stone pilaster at left corner", front, new Vector3(-4.52f,1.67f,face+.02f),
                new Vector3(.22f,2.52f,.085f), .013f, limestone);
            BeveledBlock("Stone pilaster at right corner", front, new Vector3(4.55f,1.67f,face+.02f),
                new Vector3(.22f,2.52f,.085f), .013f, limestone);

            // Continuous moulded cornice and parapet cap, above the old sign and
            // ceiling only; the underside of the existing ceiling is untouched.
            BeveledBlock("Weathered green cornice fascia", front, new Vector3(.009f,3.257f,face+.10f),
                new Vector3(9.43f,.216f,.275f),.022f,green);
            BeveledBlock("Limestone cornice lower moulding", front, new Vector3(.009f,3.19f,face+.104f),
                new Vector3(9.49f,.070f,.29f),.010f,limestone);
            BeveledBlock("Folded zinc drip edge", front, new Vector3(.009f,3.391f,face+.09f),
                new Vector3(9.59f,.071f,.36f),.010f,zinc);
            BeveledBlock("Flat asphalt roof above old ceiling", front, new Vector3(.009f,3.259f,-.020f),
                new Vector3(9.40f,.085f,9.79f),.018f,roofing);
            foreach(float side in new[] {-1f, 1f})
            {
                float x = side*4.68f;
                BeveledBlock("Returning fascia on side wall", front,new Vector3(x,3.257f,-.025f),
                    new Vector3(.20f,.216f,9.79f),.022f,green);
                BeveledBlock("Metal flashing over side fascia",front,new Vector3(x,3.391f,-.025f),
                    new Vector3(.30f,.071f,9.83f),.009f,zinc);
            }
            // Pipe is external only, not a blocking or interactable object.
            float pipeX=4.37f, pipeZ=face+.075f;
            Shape("Rainwater downpipe", PrimitiveType.Cylinder, front, new Vector3(pipeX,1.64f,pipeZ),
                new Vector3(.094f,1.46f,.094f),zinc);
            for (int n=0;n<3;n++)
                Shape("Downpipe retaining collar", PrimitiveType.Cylinder, front,
                    new Vector3(pipeX,.59f+n*.92f,pipeZ), new Vector3(.117f,.018f,.117f),iron);
            Shape("Downpipe lower outlet", PrimitiveType.Cylinder, front,
                new Vector3(pipeX,.135f,pipeZ+.057f),new Vector3(.096f,.11f,.096f),zinc)
                .transform.localRotation=Quaternion.Euler(72f,0f,0f);

            // Same side window opening; just a shallow exterior surround.
            Transform east = Node("Alley external window stonework", room.transform,
                new Vector3(4.6875f,0,-2.40f)).transform;
            east.localRotation=Quaternion.Euler(0,90f,0);
            WindowStone144(east,-1.11f,1.11f,1.10f,2.46f,0f,limestone);

            // Dim, independent street-side lanterns, restricted to exterior
            // geometry: no light spill to the shop floor or interior blackouts.
            Material lampGlass=MakeMaterial(new Color32(186,163,120,255),.36f,emission:.24f);
            foreach (float x in new[] {-4.10f, 4.15f})
            {
                Vector3 at = new Vector3(x, 2.72f, face+.105f);
                BeveledBlock("Small weathered facade lamp backplate",front,at,
                    new Vector3(.25f,.31f,.10f),.016f,zinc);
                BeveledBlock("Shielded exterior lamp cap",front,at+new Vector3(0,.075f,.10f),
                    new Vector3(.33f,.115f,.24f),.020f,iron);
                BeveledBlock("Recessed amber exterior lamp lens",front,at+new Vector3(0,-.045f,.095f),
                    new Vector3(.235f,.10f,.15f),.012f,lampGlass);
                Light small=PutLight("Low exterior wall grazing light",LightType.Spot,at+new Vector3(0,-.13f,.095f),
                    new Color32(231,199,151,255),.85f,2.85f);
                small.transform.LookAt(new Vector3(x,1.02f,face+.012f));
                small.spotAngle=78f;
                small.innerSpotAngle=51f;
                small.cullingMask=1<<ExteriorLayer;
                small.shadows=LightShadows.None;
            }
        }

        private void ExteriorBase144(Transform parent,float left,float right,float face,Material baseMat,Material cap)
        {
            if(right<=left) return;
            float x=(left+right)*.5f, w=right-left;
            BeveledBlock("Low damp masonry plinth",parent,new Vector3(x,.185f,face+.030f),
                new Vector3(w,.37f,.09f),.011f,baseMat);
            BeveledBlock("Bevelled stone plinth cap",parent,new Vector3(x,.377f,face+.035f),
                new Vector3(w,.045f,.12f),.007f,cap);
        }

        private void WindowStone144(Transform parent,float left,float right,float low,float top,float face,Material stone)
        {
            float w=right-left, x=(left+right)*.5f;
            BeveledBlock("Cut stone exterior sill",parent,new Vector3(x,low-.049f,face+.087f),
                new Vector3(w+.20f,.095f,.27f),.018f,stone);
            BeveledBlock("Cut stone exterior lintel",parent,new Vector3(x,top+.07f,face+.052f),
                new Vector3(w+.17f,.12f,.18f),.015f,stone);
        }

        private void RefaceExteriorWall144(Transform original, Vector3 outward, Material outside)
        {
            MeshFilter filter = original.GetComponent<MeshFilter>();
            MeshRenderer renderer = original.GetComponent<MeshRenderer>();
            if(filter==null || renderer==null || filter.sharedMesh==null) return;
            Mesh wall=filter.sharedMesh;
            if(wall.subMeshCount!=1) return;
            Vector3[] normals=wall.normals;
            int[] all=wall.GetTriangles(0);
            if(normals.Length!=wall.vertexCount) return;
            var inner=new List<int>(all.Length);
            var outer=new List<int>(all.Length/2);
            // Wall meshes are local-space and unrotated; every face is flat.
            for(int i=0;i<all.Length;i+=3)
            {
                int a=all[i], b=all[i+1], c=all[i+2];
                List<int> target=Vector3.Dot(normals[a],outward)>.99f &&
                    Vector3.Dot(normals[b],outward)>.99f &&
                    Vector3.Dot(normals[c],outward)>.99f ? outer : inner;
                target.Add(a); target.Add(b); target.Add(c);
            }
            if(outer.Count==0 || inner.Count==0) return;

            Mesh skin=Instantiate(wall);
            skin.name=original.name+" - original outward triangles";
            skin.SetTriangles(outer,0);
            runtimeAssets.Add(skin);
            GameObject outerObject=Node("Exterior masonry: "+original.name,original.parent,original.localPosition);
            outerObject.transform.localRotation=original.localRotation;
            outerObject.transform.localScale=original.localScale;
            outerObject.layer=ExteriorLayer;
            outerObject.AddComponent<MeshFilter>().sharedMesh=skin;
            MeshRenderer outerRenderer=outerObject.AddComponent<MeshRenderer>();
            outerRenderer.sharedMaterial=outside;
            outerRenderer.shadowCastingMode=renderer.shadowCastingMode;
            outerRenderer.receiveShadows=renderer.receiveShadows;
            // Do not change the original collider, interior material, UVs or
            // normals. One submesh per mesh avoids extra material/index issues.
            wall.SetTriangles(inner,0);
        }
    }
}
