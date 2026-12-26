using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private void BuildEnvironmentDressing()
        {
            DressReserveRoom(); DressClerkBench(); DressWaitingRoom();
        }
        private void DressReserveRoom()
        {
            // Enclose the usable fuel reserve. All parts stay inside StockroomLeft/Right.
            Transform fuel = Node("Oak cabinet around the fuel reserve", room.transform, new Vector3(-1.32f, 0, -7.65f)).transform;
            foreach (float z in new[] { -.605f, .605f })
                BeveledBlock("Fuel cabinet end panel", fuel, new Vector3(0,.60f,z), new Vector3(.50f,1.09f,.055f), .012f, darkWood);
            BeveledBlock("Fuel cabinet back", fuel, new Vector3(-.251f,.65f,0), new Vector3(.035f,1.19f,1.25f), .005f, painted);
            BeveledBlock("Fuel cabinet plinth", fuel, new Vector3(0,.10f,0), new Vector3(.52f,.16f,1.27f), .012f, darkWood);
            BeveledBlock("Fuel cabinet lower shelf", fuel, new Vector3(0,.22f,0), new Vector3(.50f,.055f,1.25f), .009f, wood);
            BeveledBlock("Fuel cabinet crown", fuel, new Vector3(0,1.28f,0), new Vector3(.54f,.07f,1.30f), .012f, wood);
            // Long wall shelves and their brackets give the room the enclosure of the reference.
            Material bottle = MakeMaterial(new Color32(54,35,17,255), .36f, null, .08f);
            for (int row = 0; row < 2; row++)
            {
                float y = 1.48f + row * .54f;
                BeveledBlock("Oak wall stock shelf", room.transform, new Vector3(-1.40f,y,-6.69f),
                    new Vector3(.43f,.060f,2.88f), .009f, darkWood);
                for (int bracket = 0; bracket < 3; bracket++)
                    Cube("Iron shelf bracket", room.transform, new Vector3(-1.55f,y-.14f,-5.56f-bracket*.94f),
                        new Vector3(.21f,.24f,.033f), iron);
                for (int i = 0; i < 7; i++)
                {
                    float z = -5.48f-i*.38f;
                    if (i%3==0)
                    {
                        Transform box = BeveledBlock("Closed paper supply carton", room.transform,
                            new Vector3(-1.37f,y+.13f,z), new Vector3(.25f,.20f,.30f), .007f, paperStock).transform;
                        Cube("Cotton tape around supply carton", box, Vector3.up*.103f,new Vector3(.04f,.003f,.30f), creamInk);
                    }
                    else BuildBottle("Amber stockroom bottle", room.transform, new Vector3(-1.36f,y+.033f,z),bottle,.085f);
                }
            }
            // A workbench has a solid plinth and actual door panels below its two drawers.
            Transform lower = Node("Reserve workbench lower joinery", room.transform,new Vector3(-1.27f,0,-6.25f)).transform;
            lower.localRotation=Quaternion.Euler(0,-90,0);
            BeveledBlock("Reserve workbench toe kick",lower,new Vector3(0,.07f,0),new Vector3(1.40f,.13f,.54f),.012f,darkWood);
            for(int side=-1;side<=1;side+=2)
            {
                BeveledBlock("Framed lower cupboard door",lower,new Vector3(side*.32f,.32f,-.275f),new Vector3(.60f,.41f,.045f),.010f,darkWood);
                BeveledBlock("Recessed cupboard panel",lower,new Vector3(side*.32f,.32f,-.303f),new Vector3(.49f,.31f,.012f),.007f,wood);
                Shape("Cupboard knob",PrimitiveType.Sphere,lower,new Vector3(side*.08f,.40f,-.326f),new Vector3(.027f,.027f,.025f),brass);
            }
            // Small work supplies stay on the bench, outside the ammunition interaction volume.
            DressLedger(lower,new Vector3(.42f,.925f,.04f),.28f);
            for(int i=0;i<3;i++)
                BeveledBlock("Folded linen on workbench",lower,new Vector3(-.46f,.923f+i*.022f,.04f),new Vector3(.24f,.022f,.20f),.009f,paperStock);
        }
        private void DressClerkBench()
        {
            Transform at = Node("Clerk preparation shelf",room.transform,new Vector3(-3.40f,0,-4.39f)).transform;
            at.localRotation=Quaternion.Euler(0,180,0);
            Solid("Oak preparation cabinet",at,new Vector3(0,.42f,0),new Vector3(1.45f,.83f,.49f),darkWood);
            BeveledBlock("Aged preparation worktop",at,new Vector3(0,.87f,-.025f),new Vector3(1.52f,.075f,.57f),.014f,wood);
            for(int side=-1;side<=1;side+=2)
                FitDrawerFace(at,new Vector3(side*.35f,.64f,-.258f),new Vector2(.66f,.22f));
            DressLedger(at,new Vector3(.43f,.946f,0),.30f);
            Shape("Porcelain mortar",PrimitiveType.Cylinder,at,new Vector3(-.05f,.965f,-.02f),new Vector3(.19f,.065f,.19f),paperStock);
            Shape("Dark mortar hollow",PrimitiveType.Cylinder,at,new Vector3(-.05f,1.030f,-.02f),new Vector3(.145f,.003f,.145f),darkWood);
            Transform pestle=Shape("Porcelain pestle",PrimitiveType.Capsule,at,new Vector3(-.10f,1.075f,-.025f),new Vector3(.034f,.10f,.034f),paperStock).transform;
            pestle.localRotation=Quaternion.Euler(0,0,-32);
            Material amber=MakeMaterial(new Color32(76,42,18,255),.30f,null,.07f);
            for(int i=0;i<3;i++)BuildBottle("Preparation bottle",at,new Vector3(-.52f+i*.14f,.915f,.10f),amber,.085f);
            Transform scale=Node("Mechanical balance",at,new Vector3(.20f,.925f,.05f)).transform;
            BeveledBlock("Balance foot",scale,new Vector3(0,.02f,0),new Vector3(.22f,.035f,.15f),.008f,brass);
            Cube("Balance column",scale,new Vector3(0,.17f,0),new Vector3(.013f,.31f,.013f),brass);
            Cube("Balance beam",scale,new Vector3(0,.31f,0),new Vector3(.31f,.010f,.012f),brass);
            for(int side=-1;side<=1;side+=2)
            {
                Cube("Balance suspension",scale,new Vector3(side*.127f,.25f,0),new Vector3(.003f,.12f,.003f),iron);
                Shape("Brass balance pan",PrimitiveType.Cylinder,scale,new Vector3(side*.127f,.19f,0),new Vector3(.10f,.006f,.10f),brass);
            }
        }
        private void DressWaitingRoom()
        {
            Transform display=Node("Old pharmacy bottle vitrine",room.transform,new Vector3(-4.15f,0,2.10f)).transform;
            display.localRotation=Quaternion.Euler(0,-90,0);
            Solid("Vitrine lower cabinet",display,new Vector3(0,.43f,0),new Vector3(1.49f,.86f,.40f),darkWood);
            BeveledBlock("Vitrine cornice",display,new Vector3(0,2.16f,0),new Vector3(1.58f,.10f,.45f),.013f,wood);
            Cube("Vitrine backboard",display,new Vector3(0,1.51f,.18f),new Vector3(1.48f,1.28f,.035f),painted);
            Material amber=MakeMaterial(new Color32(62,34,13,255),.36f,null,.12f);
            for(int side=-1;side<=1;side+=2)
                BeveledBlock("Vitrine door stile",display,new Vector3(side*.73f,1.52f,-.19f),new Vector3(.055f,1.27f,.065f),.008f,wood);
            for(int row=0;row<3;row++)
            {
                float y=.92f+row*.36f;
                BeveledBlock("Vitrine shelf",display,new Vector3(0,y,0),new Vector3(1.44f,.039f,.37f),.006f,wood);
                for(int i=0;i<6;i++)BuildBottle("Historic pharmacy jar",display,new Vector3(-.59f+i*.23f,y+.019f,0),amber,.09f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                FitDrawerFace(display,new Vector3(side*.36f,.59f,-.222f),new Vector2(.65f,.24f));
                Cube("Vitrine glass door",display,new Vector3(side*.35f,1.52f,-.205f),new Vector3(.65f,1.15f,.009f),clearPane);
            }
            Transform table=Node("Waiting room magazine table",room.transform,new Vector3(3.32f,0,3.83f)).transform;
            BeveledBlock("Magazine table top",table,new Vector3(0,.50f,0),new Vector3(.59f,.055f,.49f),.013f,wood);
            for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2)
                BeveledBlock("Magazine table leg",table,new Vector3(sx*.22f,.25f,sz*.17f),new Vector3(.042f,.49f,.042f),.006f,darkWood);
            AddWorkshopCollider(table,new Vector3(0,.25f,0),new Vector3(.59f,.53f,.49f));
            DressLedger(table,new Vector3(0,.55f,0),.30f);
            Transform stand=Node("Waiting room coat stand",room.transform,new Vector3(4.05f,0,3.98f)).transform;
            Shape("Coat stand foot",PrimitiveType.Cylinder,stand,new Vector3(0,.035f,0),new Vector3(.34f,.035f,.34f),iron);
            Shape("Coat stand upright",PrimitiveType.Cylinder,stand,new Vector3(0,.91f,0),new Vector3(.033f,.88f,.033f),darkWood);
            for(int i=0;i<4;i++)
            {
                float angle=i*Mathf.PI*.5f;
                Shape("Coat hook finial",PrimitiveType.Sphere,stand,new Vector3(Mathf.Cos(angle)*.13f,1.69f,Mathf.Sin(angle)*.13f),new Vector3(.043f,.043f,.043f),brass);
                Cube("Coat hook arm",stand,new Vector3(Mathf.Cos(angle)*.065f,1.67f,Mathf.Sin(angle)*.065f),new Vector3(i%2==0?.14f:.018f,.018f,i%2==0?.018f:.14f),darkWood);
            }
        }
        private void DressLedger(Transform parent,Vector3 position,float width)
        {
            Transform book=Node("Bound paper ledger",parent,position).transform;
            BeveledBlock("Ledger pages",book,Vector3.zero,new Vector3(width,.036f,width*.75f),.004f,paperStock);
            foreach(float y in new[]{-.021f,.021f})BeveledBlock("Worn cloth book cover",book,new Vector3(0,y,0),new Vector3(width+.012f,.008f,width*.77f),.003f,painted);
            Cube("Ledger spine",book,new Vector3(-width*.5f,0,0),new Vector3(.012f,.047f,width*.77f),darkWood);
        }
    }
}
