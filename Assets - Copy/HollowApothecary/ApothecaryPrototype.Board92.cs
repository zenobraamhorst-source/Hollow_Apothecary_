using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const string Name92="Evelyn";
        private readonly Collider[] pins92=new Collider[10];
        private int reading92=-1,aim92=-1;
        private GameObject photoDamage92;
        private Texture2D portrait92,store92;
        private readonly string[] titles92={"Polaroid","Missing poster","Prescription","Application","News clipping","Road map","Receipt","Pencil note","Police report","Night photograph"};
        private readonly string[] papers92={
            "THE LANTERN   /   12 NOV 1998\n\n"+Name92+" wore the red dress. She moved the candle so I could get the whole table in the picture.\n\nOn the back, in her handwriting:\n\nNext time, you're in it too.",
            "MISSING   /   "+Name92.ToUpperInvariant()+"\n\nAge 27. Brown hair, brown eyes.\n\nLast seen on Thursday evening, November 12, near the Lantern restaurant. Wearing a red dress.\n\nPlease contact the county police desk.\nReference 98-117.",
            "THE HOLLOW APOTHECARY\nRX 0719     /     16 NOV 1998\n\nPatient     "+Name92+"\nItem          H-07   /   Experimental\nIssued by  The Hollow Apothecary\nStatus       Awaiting collection\n\nFour days after she disappeared.",
            "17 NOV 1998   /   CARBON COPY\n\nDear Manager,\n\nI am applying for the overnight clerk position at The Hollow Apothecary. I have my own transport and can start on Thursday the 19th. I am available for all seven nights.\n\nI would be happy to work alone.\n\n[Written in the margin] Check the records.",
            "COUNTY RECORD     14 NOV 1998\n\nTHIRD DISAPPEARANCE THIS AUTUMN\n\nTwo of the missing residents took the last bus towards the old mill. The driver remembers a woman in red asking where the forest road ends.\n\nThe night service was discontinued in August.",
            "COUNTY ROAD 6   /   NORTH WOODS\n\nThe pharmacy is past the mill.\n\nHer prescription has the same address as the job advertisement. The map shows a road behind the shop, but it stops at the trees.",
            "THE LANTERN     12 NOV 1998\nTABLE 07              21:14\n\nTwo dinners                $28.00\nCoffee for one              $1.50\nTOTAL                         $29.50\n\nGuests   2         Covers cleared   1\n\nThere is a ring of candle wax on the back.",
            "She hated taking medication.\nWhy would she need this?\n\nH-07 isn't in the public directory.\n\nAsk the night clerk.\n\n[Crossed out twice]\nI am the night clerk.",
            "COUNTY POLICE  /  FILE 98-117\n18 NOV 1998\n\nMissing person: "+Name92+"\nLast confirmed location: The Lantern.\n\nCase closed pending further evidence. No confirmed sightings after 21:14.\n\nAttachment B: not enclosed.",
            "FOREST ROAD  /  18 NOV 1998\n\nI took this from the car at 02:10.\n\nThere was no one at the counter when the flash went off.\n\nLook at the right window."
        };
        private void Board92()
        {
            portrait92=Resources.Load<Texture2D>("Dinner92/Portrait");
            store92=Resources.Load<Texture2D>("Dinner92/Pharmacy");
            var b=Node("Case 98-117",studio,new Vector3(.10f,1.81f,2.822f)).transform;
            var cork=MakeMaterial(new Color32(167,112,71,255),.07f,floor.mainTexture);
            var pin=MakeMaterial(new Color32(170,26,21,255),.34f);
            var thread=MakeMaterial(new Color32(140,20,19,255),.08f);
            var ink=new Color32(55,40,33,255);
            Cube("Walnut rim",b,Vector3.zero,new Vector3(2.12f,1.12f,.054f),studioDarkTrim);
            Cube("Cork",b,Vector3.back*.030f,new Vector3(2.05f,1.05f,.021f),cork);
            Vector3[] anchors=new Vector3[10];
            for(int i=0;i<10;i++)
            {
                float w=i==6? .223f:.314f,h=i==7? .264f:.398f;
                Vector3 p=new Vector3((i%5-2)*.39f,i<5? .243f:-.244f,-.052f);
                var card=Cube(titles92[i],b,p,new Vector3(w,h,.008f),i==7?homeLinen:paperStock);
                card.transform.localRotation=Quaternion.Euler(0,0,(i*7%11)-5);
                pins92[i]=card.GetComponent<Collider>();
                pins92[i].enabled=true; pins92[i].isTrigger=true;
                var sheet=Node("Printed side",b,p+Vector3.back*.006f).transform;
                sheet.localRotation=card.transform.localRotation;
                anchors[i]=sheet.localPosition+sheet.localRotation*Vector3.up*(h*.43f);
                Shape("Pin",PrimitiveType.Sphere,b,anchors[i]+Vector3.back*.023f,Vector3.one*.026f,pin);
                bool photo=i==0||i==1||i==9;
                var label=Sign(sheet,new Vector3(0,photo?-.15f:h*.31f,-.005f),i==1?"MISSING":titles92[i].ToUpperInvariant(),.017f,ink);
                label.anchor=TextAnchor.MiddleCenter;
                if(photo)
                {
                    Shape("Photograph",PrimitiveType.Quad,sheet,new Vector3(0,.022f,-.003f),
                        new Vector3(.273f,.273f,1),MakeMaterial(Color.white,.24f,i==9?store92:portrait92));
                    if(i==0)
                    {
                        photoDamage92=Node("Scratched emulsion",sheet,new Vector3(0,.066f,-.009f));
                        for(int j=0;j<13;j++)
                            Cube("Scratch",photoDamage92.transform,new Vector3(0,.007f*(j-6),0),new Vector3(.12f+.014f*(j%4),.007f,.002f),j%3==0?homeLinen:rubber)
                                .transform.localRotation=Quaternion.Euler(0,0,j*19%31-15);
                    }
                }
                else
                {
                    for(int j=0;j<8;j++)
                        Cube("Type",sheet,new Vector3(0,h*(.18f-j*.067f),-.003f),new Vector3(w*(.48f+.09f*((i+j*3)%4)),.004f,.001f),iron);
                }
            }
            int[] path={0,6,2,9,5,1,8,4,3,7};
            for(int i=1;i<path.Length;i++)
            {
                Vector3 a=anchors[path[i-1]],c=anchors[path[i]];
                HardwareTube("Red cotton",b,new[]{a+Vector3.back*.021f,c+Vector3.back*.021f},new[]{.0021f,.0021f},6,thread);
            }
        }

        private void Line92(Vector2 a,Vector2 b,float width,Color color)
        {
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
            Fill(new Rect(a.x,a.y,Vector2.Distance(a,b),width),color);
            GUI.matrix=old;
        }
        private void Read92(int n)
        {
            if(n==11){ReadReport93();return;}
            Backdrop();
            bool art=n==0||n==1||n==9||n==5;
            Color paper=new Color32(234,222,193,255),ink=new Color32(49,39,33,255),red=new Color32(133,40,30,255);
            float x=art?156:302, w=1280-2*x;
            Fill(new Rect(x+10,92,w,552),Color.black);
            Fill(new Rect(x,82,w,552),paper);
            Label(x+36,104,w-72,47,n==10?"H-07  /  SEALED CARTON":titles92[n].ToUpperInvariant(),29,red,true);
            Fill(new Rect(x+36,162,w-72,2),red);
            if(art && n!=5)
            {
                GUI.DrawTexture(new Rect(196,202,316,316),n==9?store92:portrait92);
                if(n==0 && dreamDone92) for(int j=0;j<19;j++)
                    Line92(new Vector2(280+j%4*7,260+4*j),new Vector2(430-j%5*5,270+4*(j*7%19)),6,j%4==0?paper:ink);
            }
            if(n==5)
            {
                Vector2[] road={new Vector2(211,488),new Vector2(281,405),new Vector2(364,378),new Vector2(338,297),new Vector2(471,235)};
                for(int i=1;i<road.Length;i++)Line92(road[i-1],road[i],5,ink);
                Line92(road[2],new Vector2(488,462),3,ink);
                for(int i=0;i<32;i++)
                    Line92(road[4]+new Vector2(Mathf.Sin(i*.19635f)*52,Mathf.Cos(i*.19635f)*30),road[4]+new Vector2(Mathf.Sin((i+1)*.19635f)*52,Mathf.Cos((i+1)*.19635f)*30),3,red);
                Label(430,218,100,32,"Pharmacy",16,ink,true);
                Label(373,359,110,28,"Old Mill",17,ink);
                Label(226,486,160,29,"The Lantern",17,ink);
            }
            var style=new GUIStyle(textStyle){wordWrap=true,fontSize=21,alignment=TextAnchor.UpperLeft,fontStyle=FontStyle.Normal};
            style.hover.textColor=style.focused.textColor=style.active.textColor=style.normal.textColor=ink;
            GUI.Label(new Rect(art?550:x+37,196,art?528:w-74,355),n==10?
                "THE HOLLOW APOTHECARY\n\nPatient   "+Name92+"\nMedication   H-07\nStatus   Experimental\n\n16 NOV 1998     /     RX 0719\n\nThe seal is still intact.":papers92[n],style);
            Label(x+36,568,w-72,36,"[E]   Put down",17,red,true,TextAnchor.MiddleRight);
        }
    }
}
