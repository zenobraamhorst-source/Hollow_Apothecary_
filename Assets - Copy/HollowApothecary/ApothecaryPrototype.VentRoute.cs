using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 StaffAmbush = new Vector3(-3.52f, 1.65f, -1.60f);
        private static readonly Vector3 ShopAmbush = new Vector3(-3.51f, 1.78f, 1.10f);
        private Vector3 VentAmbush => customerDuct ? ShopAmbush : StaffAmbush;
        private VentRail customerRail, staffRail;
        private VentRail ActiveRail => customerDuct ? customerRail : staffRail;
        private float VentRouteLength => ActiveRail.Length;

        // Fillet the two bends once. Each ring of the live skinned tube samples the same arc
        // length as contact and withdrawal, rather than cutting diagonally across the room.
        private sealed class VentRail
        {
            private readonly Vector3[] points;
            private readonly float[] distances;
            public float Length => distances[distances.Length - 1];

            public VentRail(Vector3 mouth, Vector3 ambush)
            {
                Vector3 elbow = mouth + .32f * Vector3.right;
                Vector3 turn = new Vector3(elbow.x, mouth.y, ambush.z);
                Vector3[] corners = { mouth - Vector3.right * .22f, elbow, turn, ambush };
                var path = new System.Collections.Generic.List<Vector3> { corners[0] };
                for (int i = 1; i < corners.Length - 1; i++)
                {
                    Vector3 corner = corners[i];
                    Vector3 entry = Vector3.MoveTowards(corner, corners[i-1], .14f);
                    Vector3 exit = Vector3.MoveTowards(corner, corners[i+1], .14f);
                    for (int k = 0; k <= 6; k++)
                    {
                        float t = k / 6f;
                        path.Add(Vector3.Lerp(Vector3.Lerp(entry,corner,t), Vector3.Lerp(corner,exit,t), t));
                    }
                }
                path.Add(ambush);
                points = path.ToArray();
                distances = new float[points.Length];
                for (int i=1;i<points.Length;i++) distances[i]=distances[i-1]+Vector3.Distance(points[i-1],points[i]);
            }

            public Vector3 Sample(float distance)
            {
                int i = System.Array.BinarySearch(distances, Mathf.Clamp(distance, 0f, Length));
                if (i >= 0) return points[i];
                i = ~i;
                float t = Mathf.InverseLerp(distances[i-1],distances[i],distance);
                return Vector3.Lerp(points[i-1],points[i],t);
            }
        }

        private Vector3 VentPoint(float distance)
        {
            if (distance <= VentRouteLength) return ActiveRail.Sample(distance);
            return VentAmbush + (creatureAim - VentAmbush).normalized * (distance - VentRouteLength);
        }

        private void PoseVentCreature(float now)
        {
            creatureEnd = VentPoint(creatureLength);
            PoseCreature(creatureOrigin, creatureEnd, Mathf.Max(0f, now - creatureAt));
        }

        private void BuildVentedWestWall()
        {
            const float bottom = -.06f, top = 3.14f;
            // Actual opening in the side wall; leave both ventilation shafts in place.
            WestWallSection(-5.05f,DisposalOpeningMin,bottom,top);
            WestWallSection(DisposalOpeningMin,DisposalOpeningMax,2.30f,top);
            float start = DisposalOpeningMax;
            foreach (Vector3 opening in new[] { StaffVent, CustomerVent })
            {
                float left = opening.z - .46f, right = opening.z + .46f;
                WestWallSection(start,left,bottom,top);
                WestWallSection(left,right,bottom,opening.y-.340f);
                WestWallSection(left,right,opening.y+.340f,top);
                start = right;
            }
            WestWallSection(start,5.05f,bottom,top);
        }

        private void WestWallSection(float left, float right, float bottom, float top)
        {
            if(right-left<=.001f || top-bottom<=.001f)return;
            SurfaceWall("West wall plaster",new Vector3(-4.58f,(bottom+top)*.5f,(left+right)*.5f),
                new Vector3(.18f,top-bottom,right-left),plaster);
        }

        private Transform BuildPredatorVent(Vector3 at, string title)
        {
            Transform duct = Node(title, room.transform, at).transform;
            duct.localRotation = Quaternion.Euler(0, -90f, 0);
            BuildCrawlerDeepDuct129(duct);
            for (int side = -1; side <= 1; side += 2)
            {
                Cube("Shaft side lining", duct, new Vector3(side*.46f,0,.05f), new Vector3(.018f,.68f,.14f), iron);
                Cube("Shaft return lining", duct, new Vector3(0,side*.339f,.05f), new Vector3(.93f,.018f,.14f), iron);
                Cube("Duct jamb", duct, new Vector3(side * .465f, 0, 0), new Vector3(.035f, .73f, .10f), iron);
                Cube("Duct lip", duct, new Vector3(0, side * .349f, 0), new Vector3(.96f, .035f, .10f), iron);
            }
            // One rigid, framed louvered door. The hinge is on its top edge,
            // not along an arbitrary strip in the middle of the grate.
            Material frame = MakeMaterial(new Color(.29f,.30f,.29f),.30f,iron.mainTexture,.35f);
            Transform grille = Node("Hinged louvered ventilation panel", duct, new Vector3(0, .334f, -.059f)).transform;
            for (int side=-1;side<=1;side+=2)
            {
                Cube("Rigid side stile",grille,new Vector3(side*.435f,-.334f,0),new Vector3(.034f,.668f,.038f),frame);
                Cube("Top or bottom frame rail",grille,new Vector3(0,side<0?-.653f:-.015f,0),new Vector3(.90f,.034f,.041f),frame);
            }
            for (int i=0;i<10;i++)
            {
                GameObject slat=Cube("Folded ventilation louver",grille,new Vector3(0,-.061f-.0605f*i,.002f),
                    new Vector3(.838f,.053f,.032f),iron);
                slat.transform.localRotation=Quaternion.Euler(-22f,0,0);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Cube("Hinge leaf mounted to jamb",duct,new Vector3(side*.31f,.347f,-.050f),
                    new Vector3(.13f,.047f,.055f),frame);
                Cube("Hinge leaf mounted to panel",grille,new Vector3(side*.31f,-.029f,.014f),
                    new Vector3(.13f,.056f,.025f),frame);
            }
            Cube("Small grille catch",grille,new Vector3(0,-.623f,-.024f),new Vector3(.09f,.026f,.022f),frame);
            return grille;
        }

        private void SetGrilleAngle(float angle)
        {
            (customerDuct ? customerGrille : staffGrille).localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
