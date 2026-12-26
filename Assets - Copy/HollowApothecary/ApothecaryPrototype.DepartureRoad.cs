using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // Presentation-only landscape, far from the playable village. No changes to the playable forest.
        private static readonly Vector3 DepartureRoadOrigin = new Vector3(220f,0,-160f);
        private const float DepartureChunkLength=48f;
        private const int DepartureChunkCount=6;
        private GameObject departureRoad;
        private readonly Transform[] departureChunks=new Transform[DepartureChunkCount];
        private sealed class DepartureAuditRow
        {
            public string Name, Identity, Outcome, Status;
        }
        private readonly List<DepartureAuditRow> departureAudit=new List<DepartureAuditRow>();
        private GUIStyle departureAuditName, departureAuditDetail;

        private void EnsureDepartureRoad()
        {
            if(departureRoad!=null)return;
            departureRoad=Node("End of shift — endless woodland road",room.transform,DepartureRoadOrigin);
            departureRoad.transform.position=DepartureRoadOrigin;
            Texture2D barkTexture=ForestSurface(false);
            Material bark=MakeMaterial(new Color32(91,82,67,255),.20f,barkTexture);
            Material soil=MakeMaterial(new Color32(46,43,33,255),.16f,barkTexture);
            Material asphalt=MakeMaterial(new Color32(52,57,58,255),.73f,wetRoad.mainTexture,.10f);
            Material marking=MakeMaterial(new Color32(145,141,118,255),.25f);
            Shader foliageShader=Resources.Load<Shader>("ForestFoliage");
            Material leaves=foliageShader!=null?new Material(foliageShader):new Material(bark);
            leaves.color=new Color32(69,83,54,255);leaves.mainTexture=ForestSurface(true);runtimeAssets.Add(leaves);
            for(int i=0;i<DepartureChunkCount;i++)
            {
                var chunk=Node("Woodland road section "+i,departureRoad.transform,Vector3.zero).transform;
                departureChunks[i]=chunk;
                DepartureRoadStrip(chunk,"Forest verge",-16f,16f,-.035f,soil,2.4f);
                DepartureRoadStrip(chunk,"Rain darkened asphalt",-3.1f,4.7f,.003f,asphalt,2.5f);
                for(int j=0;j<12;j++)
                    Cube("Faded centre marking",chunk,new Vector3(j*4f+1.1f,.009f,1.10f),new Vector3(1.65f,.008f,.075f),marking);
                var random=new System.Random(6081+i*329);
                var trunks=new ForestMesh();var crowns=new ForestMesh();
                // Irregular spacing, differing silhouettes and a second line of distant trees.
                foreach(int side in new[]{-1,1})
                {
                    for(int j=0;j<8;j++)
                    {
                        float x=j*6f+Between(random,1.1f,4.8f);
                        float z=side<0?-Between(random,5.1f,7.8f):Between(random,6.6f,9.0f);
                        Vector3 root=new Vector3(x,-.045f,z);
                        float height=Between(random,4.7f,8.8f);
                        if((j+i)%3==0) GrowBroadleaf(trunks,crowns,random,root,height);
                        else GrowPine(trunks,crowns,random,root,height);
                    }
                    for(int j=0;j<4;j++)
                    {
                        float x=j*12f+Between(random,2f,9f);
                        GrowPine(trunks,crowns,random,new Vector3(x,-.045f,side*Between(random,10f,14f)),Between(random,5.4f,9f));
                    }
                }
                // Reuse the game's existing forest geometry and foliage shader; reparent just the two new objects.
                int first=room.transform.childCount;
                DrawForestMesh("Departure tree trunks",trunks,bark,false);
                DrawForestMesh("Departure tree crowns",crowns,leaves,true);
                while(room.transform.childCount>first)
                    room.transform.GetChild(first).SetParent(chunk,false);
                foreach(Transform part in chunk.GetComponentsInChildren<Transform>(true)) part.gameObject.layer=ExteriorLayer;
            }
            departureRoad.SetActive(false);
        }

        private void DepartureRoadStrip(Transform parent,string name,float z0,float z1,float y,Material material,float tile)
        {
            var mesh=new Mesh{name=name};
            mesh.vertices=new[]{new Vector3(0,y,z0),new Vector3(0,y,z1),new Vector3(DepartureChunkLength,y,z0),new Vector3(DepartureChunkLength,y,z1)};
            mesh.uv=new[]{Vector2.zero,new Vector2(0,(z1-z0)/tile),new Vector2(DepartureChunkLength/tile,0),new Vector2(DepartureChunkLength/tile,(z1-z0)/tile)};
            mesh.triangles=new[]{0,1,2,2,1,3};mesh.RecalculateNormals();runtimeAssets.Add(mesh);
            AttachMesh(Node(name,parent,Vector3.zero),mesh,material);
        }

        private void UpdateDepartureRoad(float travelled)
        {
            float length=DepartureChunkCount*DepartureChunkLength;
            float phase=Mathf.Repeat(travelled,length);
            for(int i=0;i<DepartureChunkCount;i++)
            {
                // [-96,192): the entire chunk is behind the 43m far clip when recycled.
                float x=Mathf.Repeat(i*DepartureChunkLength-phase+2*DepartureChunkLength,length)-2*DepartureChunkLength;
                departureChunks[i].localPosition=new Vector3(x,0,0);
            }
        }

        private void PrepareDepartureAudit()
        {
            departureAudit.Clear();
            foreach(string line in shift.Audit)
            {
                if(string.IsNullOrEmpty(line))continue;
                int split=line.IndexOf(" · ",StringComparison.Ordinal);
                if(split<0)continue;
                string who=line.Substring(0,split), outcome=line.Substring(split+3);
                bool human=who.EndsWith(" (human)",StringComparison.Ordinal);
                bool entity=who.EndsWith(" (imitator)",StringComparison.Ordinal);
                // Ignore return-attack incidents; only actual completed customer decisions are listed.
                if(!human&&!entity)continue;
                int end=who.LastIndexOf(" (",StringComparison.Ordinal);
                bool correct=(human&&outcome.IndexOf(" correctly dispensed ",StringComparison.Ordinal)>=0)||
                    (entity&&(outcome=="Refused"||outcome.StartsWith("Imitator stopped.",StringComparison.Ordinal)));
                bool lost=outcome.StartsWith("Taken at the hatch.",StringComparison.Ordinal);
                departureAudit.Add(new DepartureAuditRow{Name=who.Substring(0,end),Identity=human?"HUMAN":"IMITATOR",
                    Outcome=outcome.Contains("penalty") ? "PENALTY   " + outcome :
                        outcome.Contains("bonus") ? "BONUS   " + outcome : outcome,Status=lost?"LOST":correct?"CORRECT":"INCORRECT"});
            }
        }

        private void DrawDepartureAudit(float age)
        {
            if(age<2.1f)return;
            if(departureAuditName==null)
            {
                departureAuditName=new GUIStyle(retroResult){fontSize=19,alignment=TextAnchor.MiddleLeft};
                departureAuditDetail=new GUIStyle(retroResult){fontSize=15,alignment=TextAnchor.UpperLeft,wordWrap=true};
            }
            float alpha=Mathf.Clamp01((age-2.1f)/.5f);
            Color old=GUI.color;GUI.color=new Color(1,1,1,alpha);
            Fill(new Rect(646,112,2,525),new Color(1,1,1,.22f*alpha));
            ResultLine(675,95,"CUSTOMERS  /  REWARDS & PENALTIES",2.1f,23);
            int good=0,bad=0,lost=0;
            foreach(var row in departureAudit){if(row.Status=="CORRECT")good++;else if(row.Status=="LOST")lost++;else bad++;}
            GUI.Label(new Rect(675,151,550,28),good+" correct   /   "+bad+" incorrect"+(lost>0?"   /   "+lost+" lost":""),departureAuditName);
            if(departureAudit.Count==0)
                GUI.Label(new Rect(675,200,510,60),"No completed customer visits.",departureAuditDetail);
            else
            {
                const float width=530f,rowHeight=80f;
                var view=new Rect(675,190,560,436);
                auditScroll=GUI.BeginScrollView(view,auditScroll,new Rect(0,0,width,Mathf.Max(view.height-1,departureAudit.Count*rowHeight)));
                for(int i=0;i<departureAudit.Count;i++)
                {
                    var row=departureAudit[i];float y=i*rowHeight;
                    if(y+rowHeight<auditScroll.y||y>auditScroll.y+view.height)continue;
                    GUI.Label(new Rect(0,y,width,26),(i+1).ToString("00")+"  "+row.Name+"  —  "+row.Identity,departureAuditName);
                    GUI.Label(new Rect(0,y+26,width,46),row.Status+" · "+row.Outcome,departureAuditDetail);
                    Fill(new Rect(0,y+75,width,1),new Color(1,1,1,.16f));
                }
                GUI.EndScrollView();
                if(departureAudit.Count*rowHeight>view.height)GUI.Label(new Rect(675,638,540,24),"Scroll for individual sales, penalties, bonuses and ratings",departureAuditDetail);
            }
            GUI.color=old;
        }
    }
}
