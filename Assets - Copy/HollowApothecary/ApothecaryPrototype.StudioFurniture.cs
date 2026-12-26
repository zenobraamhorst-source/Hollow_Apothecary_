using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static BoxCollider StudioPick(Transform parent, string title, Vector3 pos, Vector3 size)
        {
            BoxCollider target = Node(title,parent,pos).AddComponent<BoxCollider>();
            target.size = size;
            target.center = Vector3.up*(size.y*.5f);
            target.isTrigger = true;
            return target;
        }

        private void StudioDesk()
        {
            var desk = Node("Writing desk",studio,new Vector3(0,0,2.403f)).transform;
            Solid("Desktop",desk,new Vector3(0,.761f,0),new Vector3(2.04f,.074f,.821f),homeOak);
            Solid("Drawer pedestal",desk,new Vector3(-.762f,.363f,0),new Vector3(.431f,.725f,.758f),wood);
            for (int j=0;j<3;j++)
            {
                float y = .149f+j*.225f;
                BeveledBlock("Drawer front",desk,new Vector3(-.762f,y,-.395f),new Vector3(.416f,.21f,.048f),.012f,homeOak);
                BeveledBlock("Brass pull",desk,new Vector3(-.762f,y,-.437f),new Vector3(.156f,.026f,.044f),.009f,brass);
            }
            Solid("Desk end",desk,new Vector3(.952f,.362f,0),new Vector3(.091f,.724f,.764f),wood);
            Solid("Kickboard",desk,new Vector3(0,.35f,.295f),new Vector3(1.82f,.7f,.06f),wood);
            Cube("Leather blotter",desk,new Vector3(0,.801f,-.062f),new Vector3(1.519f,.006f,.637f),homeGreen);
            // Keep each target distinct even when the player is standing against the desk.
            studioNote = StudioPick(desk,"First day reminder",new Vector3(0,.804f,-.115f),new Vector3(.393f,.055f,.431f));
            var note = studioNote.transform;
            note.localRotation = Quaternion.Euler(0,-7f,0);
            Cube("Envelope",note,new Vector3(.028f,.003f,.025f),new Vector3(.32f,.005f,.17f),paperStock)
                .transform.localRotation = Quaternion.Euler(0,17,0);
            Cube("Notepaper",note,new Vector3(0,.008f,0),new Vector3(.275f,.004f,.353f),creamInk);
            Cube("Rule",note,new Vector3(0,.0105f,.087f),new Vector3(.234f,.001f,.002f),homeClay);
            TextMesh memo = studioReminder = Sign(note,new Vector3(0,.012f,0),
                "NOV 19    1998\n\nFirst day at\nThe Hollow Apothecary\n\nDon't forget the keys\nand your flashlight.",.020f,new Color32(35,24,16,255));
            memo.transform.localRotation = Quaternion.Euler(90,0,0);
            memo.alignment = TextAlignment.Left;
            memo.lineSpacing = 1.15f;

            studioKeys = StudioPick(desk,"House and car keys",new Vector3(-.455f,.804f,-.184f),new Vector3(.351f,.114f,.326f));
            Transform keys = studioKeys.transform;
            Transform loop = Node("Split ring",keys,new Vector3(-.054f,.014f,-.045f)).transform;
            for(int i=0;i<18;i++)
            {
                float a=i*20f*Mathf.Deg2Rad;
                Cube("Key ring",loop,new Vector3(.044f*Mathf.Sin(a),0,.044f*Mathf.Cos(a)),new Vector3(.017f,.006f,.006f),homeBrass)
                    .transform.localRotation=Quaternion.Euler(0,20*i,0);
            }
            foreach(int s in new[]{-1,1})
            {
                Transform key = Node("Key",loop,new Vector3(s*.024f,.003f,.035f)).transform;
                key.localRotation = Quaternion.Euler(0,s*38+14,0);
                StudioRound("Bow",key,new Vector3(0,0,.017f),.047f,.012f,s>0 ? rubber : homeBrass);
                StudioRound("Eye",key,new Vector3(0,.0065f,.008f),.009f,.001f,iron);
                Cube("Blade",key,new Vector3(0,0,.071f),new Vector3(.014f,.009f,.073f),homeBrass);
                for(int j=0;j<3;j++)
                    Cube("Tooth",key,new Vector3(.009f,0,.078f+j*.012f),new Vector3(.013f,.009f,.007f),homeBrass);
            }
            BeveledBlock("Red key tag",keys,new Vector3(.019f,.009f,-.078f),new Vector3(.107f,.015f,.046f),.007f,homeClay)
                .transform.localRotation = Quaternion.Euler(0,24,0);

            studioTorch = StudioPick(desk,"Take flashlight",new Vector3(.466f,.804f,-.147f),new Vector3(.399f,.149f,.39f));
            Transform torch = MakePocketTorch(studioTorch.transform).transform;
            torch.localPosition = new Vector3(0,.047f,0);
            torch.localScale = Vector3.one*1.41f;
            torch.localRotation = Quaternion.Euler(0,-52f,0);
            StudioRound("Reflective band",torch,new Vector3(0,0,.052f),.057f,.014f,creamInk)
                .transform.localRotation = Quaternion.Euler(90,0,0);
            BeveledBlock("Light switch",torch,new Vector3(0,.023f,.013f),new Vector3(.018f,.009f,.028f),.004f,homeClay);
            SetViewModelCasting(torch.gameObject,true);

            Transform lamp = Node("Reading lamp",desk,new Vector3(-.819f,.801f,.17f)).transform;
            StudioRound("Lamp foot",lamp,new Vector3(0,.021f,0),.24f,.042f,brass);
            StudioRound("Lamp column",lamp,new Vector3(0,.28f,0),.027f,.54f,homeBrass);
            Cube("Lamp arm",lamp,new Vector3(.114f,.53f,-.041f),new Vector3(.261f,.023f,.023f),brass)
                .transform.localRotation = Quaternion.Euler(0,20,0);
            Transform shade = Node("Green lamp shade",lamp,new Vector3(.221f,.525f,-.17f)).transform;
            SinkSurface(shade,"Enamel shade",homeGreen,new[]{
                new Vector3(.166f,-.145f,.166f),new Vector3(.158f,-.129f,.158f),
                new Vector3(.081f,.008f,.081f),new Vector3(.001f,.01f,.001f)});
            StudioRound("Warm diffuser",lamp,new Vector3(.221f,.377f,-.078f),.299f,.012f,glow);
            StudioLight("Desk lamp",new Vector3(-.59f,1.135f,2.45f),new Color32(255,215,154,255),1.68f,1.92f);
            for (int j=0;j<3;j++)
                BeveledBlock("Paperback",desk,new Vector3(.81f,.827f+.053f*j,.171f),new Vector3(.259f,.052f,.306f),.008f,
                    j==1 ? paperStock : homeClay).transform.localRotation = Quaternion.Euler(0,7*j-8,0);
        }

        private void StudioSink(Transform parent, Vector3 at, float angle, float scale)
        {
            Transform sink=Node("Porcelain washbasin",parent,at).transform;
            sink.localRotation=Quaternion.Euler(0,angle,0);
            sink.localScale=new Vector3(scale,1,.86f);
            BuildRecessedBasin(sink,homeChina);
            StudioRound("Stem",sink,new Vector3(0,1.027f,-.181f),.041f,.234f,brass);
            StudioRound("Faucet",sink,new Vector3(0,1.13f,-.092f),.042f,.21f,brass)
                .transform.localRotation=Quaternion.Euler(90,0,0);
            foreach(int s in new[]{-1,1})
            {
                StudioRound("Tap",sink,new Vector3(.146f*s,.957f,-.175f),.073f,.067f,brass);
                StudioWoodFront("Vanity door",sink,new Vector3(.29f*s,.418f,.397f),
                    new Vector3(.55f,.712f,.046f),.014f,studioWalnut,new Vector2(.5f+s*.236f,.49f));
                Shape("Pull",PrimitiveType.Sphere,sink,new Vector3(.074f*s,.639f,.448f),Vector3.one*.058f,brass);
            }
        }

        private void StudioKitchen()
        {
            // Local +z faces out from the counter.
            Transform unit=Node("Kitchenette",studio,new Vector3(3.28f,0,1.484f)).transform;
            unit.localRotation=Quaternion.Euler(0,-90,0);
            Solid("Fridge",unit,new Vector3(-.943f,.872f,.379f),new Vector3(.738f,1.744f,.714f),homeChina);
            for (int i=0;i<2;i++)
            {
                float y=i==0 ? .625f : 1.492f;
                BeveledBlock("Enamel door",unit,new Vector3(-.943f,y,.75f),new Vector3(.731f,i==0?1.211f:.489f,.105f),.038f,homeChina);
                BeveledBlock("Handle",unit,new Vector3(-.664f,i==0?1.01f:1.425f,.84f),new Vector3(.04f,.26f,.071f),.016f,iron);
            }
            Cube("Shopping list",unit,new Vector3(-1.06f,1.017f,.806f),new Vector3(.163f,.222f,.005f),paperStock)
                .transform.localRotation=Quaternion.Euler(0,0,-8);
            StudioRound("Magnet",unit,new Vector3(-1.053f,1.107f,.816f),.049f,.016f,homeClay)
                .transform.localRotation=Quaternion.Euler(90,0,0);
            for (int i=0;i<4;i++)
            {
                float x=-.313f+i*.476f;
                Solid("Upper cupboard",unit,new Vector3(x,1.978f,.188f),new Vector3(.473f,.826f,.365f),darkWood);
                StudioWoodFront("Oak door",unit,new Vector3(x,1.978f,.381f),
                    new Vector3(.464f,.80f,.05f),.017f,studioVeneer,
                    new Vector2(.23f + .18f*i, i%2==0 ? .35f : .65f));
                Shape("Pull",PrimitiveType.Sphere,unit,new Vector3(x+(i%2==0 ? .158f : -.158f),1.661f,.435f),Vector3.one*.051f,brass);
            }
            Cube("Splashback",unit,new Vector3(.397f,1.23f,.028f),new Vector3(1.89f,.65f,.044f),homeGreen);
            Cube("Counter strip",unit,new Vector3(.38f,1.555f,.304f),new Vector3(1.81f,.019f,.041f),creamInk);
            StudioLight("Counter light",new Vector3(2.81f,1.47f,1.82f),new Color32(255,237,196,255),1.26f,2.24f);
            StudioSink(unit,new Vector3(.785f,0,.285f),0,.875f);
            Solid("Oven",unit,new Vector3(-.161f,.44f,.327f),new Vector3(.78f,.88f,.635f),iron);
            BeveledBlock("Cooktop",unit,new Vector3(-.161f,.898f,.336f),new Vector3(.781f,.047f,.656f),.018f,homeChina);
            Cube("Oven glass",unit,new Vector3(-.161f,.371f,.65f),new Vector3(.654f,.43f,.024f),rubber);
            BeveledBlock("Oven handle",unit,new Vector3(-.161f,.664f,.711f),new Vector3(.642f,.043f,.064f),.016f,brass);
            for(int i=0;i<4;i++)
            {
                float x=-.346f+.37f*(i%2), z=.184f+.3f*(i/2);
                StudioRound("Hotplate",unit,new Vector3(x,.933f,z),i==0 ? .211f : .248f,.025f,iron);
                StudioRound("Burner",unit,new Vector3(x,.948f,z),.148f,.009f,rubber);
                StudioRound("Control",unit,new Vector3(-.439f+i*.18f,.789f,.683f),.086f,.067f,homeChina)
                    .transform.localRotation=Quaternion.Euler(90,0,0);
            }
            // Two cups by the sink.
            foreach(int s in new[]{-1,1})
            {
                var cup=Node("Coffee cup",unit,new Vector3(.368f,.922f,.335f+s*.084f)).transform;
                SinkSurface(cup,"Glazed stoneware",s<0?homeClay:homeGreen,new[]{
                    new Vector3(.041f,0,.041f),new Vector3(.055f,.114f,.055f),
                    new Vector3(.048f,.114f,.048f),new Vector3(.036f,.013f,.036f),new Vector3(.001f,.013f,.001f)});
                foreach(float y in new[]{.034f,.092f})
                    Cube("Cup handle",cup,new Vector3(-.066f,y,.092f),new Vector3(.047f,.011f,.013f),homeChina);
                Cube("Cup handle",cup,new Vector3(-.086f,.063f,.092f),new Vector3(.012f,.064f,.013f),homeChina);
            }
        }

        private void StudioBathroom()
        {
            // Walk-in opening on the west side, 1.09 metres clear.
            StudioWall("Bathroom partition",new Vector3(2.19f,1.35f,-.43f),new Vector3(2.22f,2.7f,.13f),studioPartition);
            StudioWall("Bathroom wall",new Vector3(1.14f,1.35f,-2.324f),new Vector3(.12f,2.7f,1.152f),studioPartition);
            StudioWall("Bathroom jamb",new Vector3(1.14f,1.35f,-.563f),new Vector3(.12f,2.7f,.19f),studioPartition);
            StudioWall("Bathroom header",new Vector3(1.14f,2.443f,-1.196f),new Vector3(.12f,.519f,1.126f),studioPartition);
            Cube("Tile bed",studio,new Vector3(2.24f,.01f,-1.69f),new Vector3(2.119f,.012f,2.389f),iron);
            for(int x=0;x<7;x++)
            for(int z=0;z<8;z++)
                Cube("Bathroom tile",studio,new Vector3(1.35f+.298f*x,.019f,-2.739f+.298f*z),
                    new Vector3(.293f,.009f,.293f),(x+z)%2==0?homeChina:homeGreen);
            StudioSink(studio,new Vector3(2.99f,.02f,-1.18f),-90f,.83f);
            BeveledBlock("Mirror frame",studio,new Vector3(3.244f,1.633f,-1.18f),new Vector3(.087f,.922f,.761f),.033f,brass);
            Cube("Smoked mirror",studio,new Vector3(3.197f,1.633f,-1.18f),new Vector3(.019f,.849f,.697f),
                MakeMaterial(new Color32(103,127,129,255),.81f,plaster.mainTexture,.22f,.07f));
            Cube("Frosted light",studio,new Vector3(3.165f,2.176f,-1.18f),new Vector3(.106f,.092f,.771f),creamInk);
            StudioLight("Bathroom light",new Vector3(2.414f,2.102f,-1.61f),new Color32(198,223,227,255),2.65f,3.8f);
            Transform wc=Node("Toilet",studio,new Vector3(1.894f,.023f,-2.49f)).transform;
            Node("Bowl bounds",wc,new Vector3(0,.251f,.052f)).AddComponent<BoxCollider>().size=new Vector3(.476f,.501f,.781f);
            BeveledBlock("Cistern",wc,new Vector3(0,.651f,-.25f),new Vector3(.496f,.464f,.229f),.053f,homeChina);
            BeveledBlock("Cistern lid",wc,new Vector3(0,.899f,-.25f),new Vector3(.512f,.05f,.245f),.022f,homeChina);
            StudioRound("Flush",wc,new Vector3(0,.931f,-.25f),.06f,.016f,brass);
            Cube("Waste pipe",wc,new Vector3(0,.221f,-.205f),new Vector3(.224f,.431f,.201f),homeChina);
            SinkSurface(wc,"Porcelain pedestal and bowl",homeChina,new[]{
                new Vector3(.176f,0,.214f),new Vector3(.171f,.032f,.202f),new Vector3(.123f,.108f,.136f),
                new Vector3(.125f,.172f,.158f),new Vector3(.198f,.315f,.267f),new Vector3(.218f,.376f,.292f),
                new Vector3(.216f,.414f,.29f),new Vector3(.179f,.418f,.246f),new Vector3(.152f,.344f,.22f),
                new Vector3(.077f,.20f,.105f),new Vector3(.001f,.189f,.001f)});
            SinkSurface(wc,"Oval seat",homeLinen,new[]{
                new Vector3(.209f,.423f,.284f),new Vector3(.217f,.437f,.29f),new Vector3(.207f,.455f,.283f),
                new Vector3(.154f,.455f,.217f),new Vector3(.148f,.44f,.209f),new Vector3(.151f,.42f,.211f)});
            Shape("Water",PrimitiveType.Sphere,wc,new Vector3(0,.263f,.092f),new Vector3(.23f,.015f,.328f),homeBlue);
            StudioRound("Paper holder",wc,new Vector3(-.58f,.69f,.038f),.032f,.245f,iron)
                .transform.localRotation=Quaternion.Euler(0,0,90);
            StudioRound("Toilet roll",wc,new Vector3(-.535f,.69f,.038f),.143f,.136f,homeLinen)
                .transform.localRotation=Quaternion.Euler(0,0,90);
            Cube("Paper",wc,new Vector3(-.535f,.592f,.109f),new Vector3(.133f,.196f,.006f),homeLinen);
            Cube("Towel bar",studio,new Vector3(2.122f,1.512f,-.589f),new Vector3(.78f,.029f,.038f),brass);
            BeveledBlock("Hand towel",studio,new Vector3(2.121f,1.168f,-.619f),new Vector3(.455f,.722f,.052f),.022f,wool125);
            Cube("Towel stripe",studio,new Vector3(2.121f,.879f,-.647f),new Vector3(.438f,.025f,.006f),homeLinen);
        }
    }
}
