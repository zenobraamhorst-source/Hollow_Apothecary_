using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private Material[] boardFinishes;
        // Retain the old glass state for compatibility with existing saved games.
        // Exterior glass can no longer be shattered by the player's revolver.
        private sealed class BoardWindow
        {
            public GameObject Glass;
            public bool Shattered;
        }
        private readonly List<BoardWindow> boardWindows = new List<BoardWindow>();

        // Actual seam coordinates in the three supplied 1254px wood atlases.
        private static readonly int[][] BoardEdges = {
            new[]{0,121,244,374,501,626,753,877,1004,1131,1254},
            new[]{0,153,310,468,625,783,939,1096,1254},
            new[]{0,97,207,312,417,522,627,732,836,941,1046,1155,1254}
        };
        private Material[] BoardFinishes()
        {
            if (boardFinishes != null) return boardFinishes;
            string[] names = { "AgedDarkWoodPlanks", "AgedMoldyWoodPlanks", "AgedWetWoodPanels" };
            boardFinishes = new Material[12];
            for (int source=0; source<names.Length; source++)
            {
                Texture2D texture = SurfaceTexture(names[source]);
                for (int tone=0; tone<4; tone++)
                {
                    float tint = .79f + tone*.065f;
                    boardFinishes[source*4+tone] = MakeMaterial(new Color(tint,tint,tint,1f), .12f+tone*.025f,
                        texture != null ? texture : wood.mainTexture);
                }
            }
            return boardFinishes;
        }

        private static int BoardSeed(string label, Vector3 bottom)
        {
            unchecked
            {
                int seed = 17;
                foreach (char c in label) seed = seed*31+c;
                seed = seed*31+Mathf.RoundToInt(bottom.x*100f);
                seed = seed*31+Mathf.RoundToInt(bottom.z*100f);
                return seed*31+Mathf.RoundToInt(bottom.y*100f);
            }
        }

        // Map each solid plank to the inside of a different photographed board.
        // Do not stretch an entire sheet of multiple boards across each single plank.
        private static void VaryBoardUV(Mesh mesh, int source, int strip, float shortSide, float longSide, System.Random rng)
        {
            int[] edges = BoardEdges[source];
            float u0 = (edges[strip]+7f)/1254f;
            float u1 = (edges[strip+1]-7f)/1254f;
            float span = .72f+(float)rng.NextDouble()*.24f;
            float v0 = (float)rng.NextDouble()*(1f-span);
            bool flipU = rng.Next(2)==0, flipV = rng.Next(2)==0;
            Vector2[] uv = mesh.uv;
            for (int i=0; i<uv.Length; i++)
            {
                float u = Mathf.Clamp01((uv[i].x-.5f)*.70f/Mathf.Max(.01f,shortSide)+.5f);
                float v = Mathf.Clamp01((uv[i].y-.5f)*.70f/Mathf.Max(.01f,longSide)+.5f);
                uv[i] = new Vector2(Mathf.Lerp(u0,u1,flipU?1f-u:u), v0+span*(flipV?1f-v:v));
            }
            mesh.uv=uv;
            mesh.RecalculateTangents();
        }

        // During power loss, the wire must not be lit by unrelated fill lights.
        // Actual direct lighting and shadowing are still handled by Unity.
        private void LateUpdate()
        {
            GuardCrawler127();
            UpdateOutageFlicker();
            UpdateRetroDialogueHUD();
            if (counterWireFinish==null || examinationLamp==null) return;
            Transform beam=examinationLamp.transform;
            Vector3 at=beam.position, forward=beam.forward;
            counterWireFinish.SetFloat("_WireMains", mainsOn ? 1f : 0f);
            counterWireFinish.SetVector("_WireBeamPosition",new Vector4(at.x,at.y,at.z,examinationLamp.enabled?1f:0f));
            counterWireFinish.SetVector("_WireBeamDirection",new Vector4(forward.x,forward.y,forward.z,
                Mathf.Cos(examinationLamp.spotAngle*Mathf.Deg2Rad*.5f)));
        }

        // Actual bevelled solid boards; combine each stain group into one mesh to limit draw calls.
        private void BuildBoardRun(string label, Vector3 bottom, Vector3 normal, float width, float height)
        {
            if (width < .045f || height < .20f) return;
            Quaternion rotation = Quaternion.LookRotation(normal, Vector3.up);
            Transform group = Node("Lambrisering " + label, room.transform, bottom).transform;
            group.localRotation = rotation;
            Material[] finishes = BoardFinishes();
            var batches = new List<CombineInstance>[finishes.Length];
            for (int i=0; i<batches.Length; i++) batches[i] = new List<CombineInstance>();
            int count = Mathf.Max(1, Mathf.RoundToInt(width / .157f));
            float cursor = -width * .5f;
            float baseWidth = width / count;
            int seed = BoardSeed(label,bottom);
            var rng = new System.Random(seed);
            int lastSource=-1, lastStrip=-1;
            // Continuous opaque timber backing, behind the board faces and rails.
            // Extend a little beyond each end to seal corners and construction tolerances.
            // No new colliders: the existing structural walls still define movement.
            BeveledBlock("Lambrisering recessed backing",group,new Vector3(0,(height-.012f)*.5f,.009f),
                new Vector3(width+.036f,height+.020f,.016f),.0005f,darkWood);
            for (int i=0; i<count; i++)
            {
                float next = i == count - 1 ? width * .5f : -width*.5f + (i+1)*baseWidth +
                    Mathf.Sin((i+seed%997)*4.37f)*Mathf.Min(.014f,baseWidth*.08f);
                float w = next-cursor;
                float depth = .028f + .010f * (.5f+.5f*Mathf.Sin((i+seed%997)*2.71f));
                float gap = Mathf.Min(.005f, w*.08f);
                float h = height - .112f;
                Mesh m = BeveledMesh(new Vector3(w-gap,h,depth), Mathf.Min(.0045f,depth*.23f), "Old solid oak plank");
                int source=rng.Next(3), strip=rng.Next(BoardEdges[source].Length-1);
                if(source==lastSource && strip==lastStrip) strip=(strip+1)%(BoardEdges[source].Length-1);
                lastSource=source; lastStrip=strip;
                int variant=source*4+rng.Next(4);
                VaryBoardUV(m,source,strip,w-gap,h,rng);
                batches[variant].Add(new CombineInstance { mesh=m, transform=Matrix4x4.TRS(
                    new Vector3((cursor+next)*.5f,.07f+h*.5f,depth*.5f), Quaternion.identity,Vector3.one) });
                cursor=next;
            }
            for (int i=0; i<batches.Length; i++)
            {
                if (batches[i].Count == 0) continue;
                Mesh joined = new Mesh { name = "Solid planks - " + label };
                joined.CombineMeshes(batches[i].ToArray(),true,true);
                joined.RecalculateBounds();
                foreach (var part in batches[i]) { runtimeAssets.Remove(part.mesh); Destroy(part.mesh); }
                runtimeAssets.Add(joined);
                AttachMesh(Node("Lambrisering 3D planks " + i,group,Vector3.zero),joined,finishes[i]);
            }
            BeveledBlock("Lambrisering skirting",group,new Vector3(0,.067f,.028f),new Vector3(width,.134f,.056f),.009f,darkWood);
            BeveledBlock("Lambrisering top rail",group,new Vector3(0,height-.032f,.027f),new Vector3(width,.075f,.070f),.009f,darkWood);
            BeveledBlock("Lambrisering cap bead",group,new Vector3(0,height+.004f,.035f),new Vector3(width,.026f,.087f),.007f,wood);
        }

        private void AddWallBoards(string title, Vector3 p, Vector3 size)
        {
            if (p.y-size.y*.5f > .10f) return; // Above a window, door or vent.
            // The wall meshes are split around the windows and vents. The lower
            // cladding is not: use continuous runs so the skirting, cap and
            // backing never stop at an otherwise invisible plaster mesh join.
            if (title=="West facade pier" || title=="Gevel tussen deur en raam")
            {
                float a=title=="West facade pier" ? -4.58f : -.133f;
                float b=title=="West facade pier" ? -1.53f : 4.57f;
                BuildBoardRun(title+" continuous",new Vector3((a+b)*.5f,0,p.z-size.z*.5f-.002f),
                    Vector3.back,b-a,.69f);
                return;
            }
            if (title.StartsWith("Gevel ") || title=="Pier beside the entrance" ||
                title=="Sill wall beneath the left window") return;
            if (title=="West wall plaster")
            {
                // Only the first full-height west segment starts this run. Both
                // vent openings are above the .96m panelling.
                if (p.z-size.z*.5f <= -5.04f)
                {
                    const float a=-4.685f,b=4.605f;
                    float innerX=p.x+size.x*.5f+.002f;
                    BuildBoardRun("West wall before processing door",new Vector3(innerX,0,(a+DisposalOpeningMin)*.5f),
                        Vector3.right,DisposalOpeningMin-a,.96f);
                    BuildBoardRun("West wall after processing door",new Vector3(innerX,0,(DisposalOpeningMax+b)*.5f),
                        Vector3.right,b-DisposalOpeningMax,.96f);
                }
                return;
            }
            if (title=="Solid wall beyond the workroom window")
            {
                const float a=-4.685f,b=4.605f;
                BuildBoardRun("East wall continuous",new Vector3(p.x-size.x*.5f-.002f,0,(a+b)*.5f),
                    Vector3.left,b-a,.96f);
                return;
            }
            if (title=="East wall, shop and staff door pier" || title=="Workroom window apron") return;
            if (title=="Apothecary rear wall")
            {
                BuildBoardRun(title,new Vector3(p.x,0,p.z+size.z*.5f+.002f),Vector3.forward,size.x-.008f,.96f);
                float a=Mathf.Max(StockroomLeft+.09f,p.x-size.x*.5f), b=Mathf.Min(StockroomRight-.09f,p.x+size.x*.5f);
                if(b>a) BuildBoardRun("Reserve front",new Vector3((a+b)*.5f,0,p.z-size.z*.5f-.002f),Vector3.back,b-a-.008f,.96f);
            }
            if (title=="Reserve annex back wall")
                BuildBoardRun(title,new Vector3(p.x,0,p.z+size.z*.5f+.002f),Vector3.forward,size.x-.20f,.96f);
            if (title=="Reserve annex side wall")
            {
                Vector3 n=p.x<0?Vector3.right:Vector3.left;
                BuildBoardRun(title,new Vector3(p.x+n.x*(size.x*.5f+.002f),0,p.z),n,size.z-.20f,.96f);
            }
        }

        private static bool IsExteriorBoardWindow(string title) => title=="Fixed left shop window" || title=="Vaste ruit straat" ||
            title=="Fixed shop window" || title=="Fixed workroom sidelight" || title=="Fixed workroom glass";

        private void BuildBoardWindow(GameObject glass, Transform parent, Vector3 at, Vector3 size)
        {
            boardWindows.Add(new BoardWindow { Glass=glass });
            Transform trim=Node("Aged wooden window casing",parent,at).transform;
            float w=size.x,h=size.y;
            // Moulded timber casing on the room side, independent of the existing wet glass.
            for(int side=-1;side<=1;side+=2)
            {
                BeveledBlock("Oak casing stile",trim,new Vector3(side*(w*.5f+.018f),0,-.055f),new Vector3(.105f,h+.19f,.105f),.014f,darkWood);
                BeveledBlock("Oak casing rail",trim,new Vector3(0,side*(h*.5f+.020f),-.055f),new Vector3(w+.09f,.10f,.105f),.014f,darkWood);
                BeveledBlock("Glazing bead",trim,new Vector3(side*(w*.5f-.025f),0,-.097f),new Vector3(.026f,h,.034f),.005f,wood);
                BeveledBlock("Glazing bead",trim,new Vector3(0,side*(h*.5f-.025f),-.097f),new Vector3(w,.026f,.034f),.005f,wood);
            }
            int columns=Mathf.Clamp(Mathf.RoundToInt(w/.49f),1,3);
            for(int i=1;i<columns;i++)
                BeveledBlock("Old oak glazing muntin",trim,new Vector3(-w*.5f+w*i/columns,0,-.020f),new Vector3(.032f,h,.045f),.006f,darkWood);
            if(w>.75f) BeveledBlock("Old oak cross rail",trim,new Vector3(0,0,-.020f),new Vector3(w,.037f,.047f),.006f,darkWood);
            if (parent==room.transform)
                BeveledBlock("Deep aged oak sill",trim,new Vector3(0,-h*.5f-.035f,-.15f),new Vector3(w+.16f,.075f,.29f),.012f,darkWood);
        }

        private void ResetBoardWindows()
        {
            foreach (var window in boardWindows)
            {
                window.Shattered = false;
                window.Glass.GetComponent<Renderer>().enabled = true;
                window.Glass.GetComponent<Collider>().enabled = true;
            }
        }

        // An exterior pane absorbs a shot without opening a firing loophole.
        // The shot has already used one round; the glass and its collider stay intact.
        private bool HitBoardWindow(float reach)
        {
            if (!Physics.Raycast(roomCamera.transform.position, roomCamera.transform.forward,
                out RaycastHit impact, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            return StopExteriorGlassImpact120(impact.collider);
        }

        private bool StopExteriorGlassImpact120(Collider impact)
        {
            if (impact == null) return false;
            foreach (var window in boardWindows)
            {
                if (window.Glass != impact.gameObject) continue;
                window.Shattered = false;
                window.Glass.GetComponent<Renderer>().enabled = true;
                window.Glass.GetComponent<Collider>().enabled = true;
                effects.PlayOneShot(hit, .55f);
                Say("The glass stopped the shot.", 1.8f);
                return true;
            }
            return false;
        }

        private bool IsShatteredWindow(Collider c)
        {
            foreach (var window in boardWindows)
                if (window.Shattered && window.Glass == c.gameObject) return true;
            return false;
        }
    }
}
