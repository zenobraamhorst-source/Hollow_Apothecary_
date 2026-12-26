using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 TestCounter = new Vector3(-.92f, 0f, -1.26f);
        private bool testMode;
        private int testTab, testOrder, testShadowPage147;
        private int testCustomerIndex;
        private VisitorKind testCustomerKind = VisitorKind.Human;
        private bool testForceCough;
        private bool testThroatPatches, testAnomalyLeft;
        private int testRxFaultIndex;
        private static readonly Visit[] TestCustomerPool = ApothecaryShift.Preview101();
        private ScreenAt testReturn;
        private static readonly string[] TestTabs = { "Shift & results", "Customers", "Exams & documents", "Stock & counter", "Power & lights", "Schim jumpscares", "Other scares", "Remnant", "Story & dreams", "Player & locations", "Listening & cues", "Interactions" };

        // F8 is available in the developer studio even during a normal
        // campaign. Merely opening/resuming does not change testMode or the
        // campaign ledger; selecting a scenario starts a separate test night.
        private bool testFromStudio141,testStudioCursor141;
        private int testStudioNight141;
        private float testOpenedUnscaled146;
        private bool StudioTestAccess141 => !FriendsBuild && studioActive && dream92==0 &&
            screen==ScreenAt.Drive;
        private bool TestPresentation146 => testMode && (screen==ScreenAt.Drive ||
            studioActive || dream92!=0 || story93!=0 || departureDriving);
        private bool CanOpenTest146 => !FriendsBuild && !pause100 &&
            (StudioTestAccess141 || TestPresentation146 ||
             (testMode && !OnTitle && !Falling111 && !Breach73 && !ShadowAttackActive));

        private void OpenTestTools()
        {
            if(!CanOpenTest146)return;
            testFromStudio141=StudioTestAccess141 || TestPresentation146;
            testOpenedUnscaled146=Time.unscaledTime;
            if(testFromStudio141)
            {
                testStudioNight141=studioActive || dream92!=0?Mathf.Clamp(HomeNight-1,0,6):shift.Stage;
                testStudioCursor141=Cursor.lockState==CursorLockMode.Locked;
                testReturn=screen;
            }
            else testReturn=screen==ScreenAt.Results?ScreenAt.Results:ScreenAt.None;
            SetScreen(ScreenAt.TestTools);
        }

        private void CloseTestTools()
        {
            bool presentation=testFromStudio141;
            testFromStudio141=false;
            if(departureDriving)departureStarted+=Time.unscaledTime-testOpenedUnscaled146;
            SetScreen(testReturn);
            if(presentation)LockCursor(testStudioCursor141);
        }

        private void DiscardStudioTestOrigin141()
        {
            if(!testFromStudio141)return;
            testFromStudio141=false;
            testReturn=ScreenAt.None;
            studioActive=readingNote=false;
            reading92=aim92=-1;
            if(studioWalker!=null)studioWalker.enabled=false;
            if(studio!=null)studio.gameObject.SetActive(false);
            if(flat93!=null)flat93.SetActive(false);
            if(hall92!=null)hall92.gameObject.SetActive(false);
            Stop93();
            examinationLamp.enabled=false;
            torchModel.SetActive(false);
            shadowImpactLight.intensity=0f;
            continuingNight=preview92=dreamDone92=false;
            dream92=0;
            arrivalCar.SetActive(false);
            parkedCar.gameObject.SetActive(true);
            driveFill.enabled=false;
            titleAudio.Stop();
        }

        private void TestReturnToTitle141()
        {
            DiscardStudioTestOrigin141();
            ShowTitle();
        }

        private void TestAction141(System.Action action)
        {
            if(testFromStudio141)StartTestNight(testStudioNight141);
            action();
        }

        private void TestStudioTentacle141(bool targetPlayer)
        {
            if(testFromStudio141)
            {
                StartTestNight(testStudioNight141);
                TestCustomer(0);
            }
            TestTentacle(targetPlayer);
        }

        private void StartTestNight(int night)
        {
            if (FriendsBuild) return;
            DiscardStudioTestOrigin141();
            testMode = true;
            if(screen==ScreenAt.TestTools)SetScreen(ScreenAt.None);
            NewShift(testNight: Mathf.Clamp(night,0,6));
            titleFacadeFill.enabled = false;
            roomCamera.farClipPlane = 27f;
        }

        private void DrawTestSetup()
        {
            Backdrop();
            Surface(new Rect(306, 179, 668, 332), Ink, Edge);
            Label(341, 210, 596, 51, "Test Mode", 36, Cream, true);
            Label(341, 279, 596, 34, "Choose a night. Press F8 during play to open Test Tools.", 18, Muted);
            DrawTestNights(342, 342);
            if (Button(new Rect(342, 432, 170, 42), "Back")) SetScreen(ScreenAt.Title);
        }

        private void DrawTestNights(float x, float y)
        {
            for (int i = 0; i < NightWarnings.Length; i++)
            {
                if (Button(new Rect(x + i * 86, y, 80, 40), "Night " + (i + 1), !OnTitle && i == (testFromStudio141?testStudioNight141:shift.Stage)))
                {StartTestNight(i);return;}
            }
        }

        // Fixed 1280x720 logical canvas: a dedicated sidebar plus independent scenario panels.
        private void DrawTestTools()
        {
            Backdrop();
            Surface(new Rect(40,25,1200,670), Ink, Edge);
            Label(62,42,650,40,"Test Tools",32,Cream,true);
            int night = testFromStudio141 ? testStudioNight141 : shift.Stage;
            Label(62,85,1010,27,"NIGHT "+(night+1)+"   /   HP "+clerkHP+"   /   FUEL "+Mathf.RoundToInt((float)shift.Supply.Fuel)+"%   /   "+shift.Completed+" of "+shift.Total+" customers",16,Muted);
            if(Button(new Rect(1024,44,194,44),"Resume [F8 / Esc]")){CloseTestTools();return;}
            for(int i=0;i<TestTabs.Length;i++)
                if(Button(new Rect(60,125+i*43,224,38),TestTabs[i],testTab==i))testTab=i;
            Surface(new Rect(300,125,920,522),PanelInk,Edge);
            Label(318,140,884,30,TestTabs[testTab],22,Cream,true);
            Label(62,655,1155,25,"Selecting a scenario can reset the test night. Campaign saves are not overwritten.",15,Muted);
            switch(testTab)
            {
                case 0: DrawShiftTests146(night);break;
                case 1: DrawCustomerTests();break;
                case 2: DrawExamTests146();break;
                case 3: DrawStockTests146();break;
                case 4: DrawPowerTests146();break;
                case 5: DrawShadowTests146();break;
                case 6: DrawOtherScares146();break;
                case 7: DrawRemnantTests146();break;
                case 8: DrawStoryTests146();break;
                case 9: DrawPlayerTests146();break;
                case 10: DrawListeningTests146();break;
                case 11: DrawInteractionTests146();break;
            }
        }

        private void TestHint146(string text)
        {
            Label(318,176,884,28,text,15,Muted);
        }

        private bool TestButton146(int col,int row,string caption,System.Action action)
        {
            if(!Button(new Rect(318+col*448,216+row*53,436,45),caption))return false;
            TestAction141(action);
            return true;
        }

        private void DrawShiftTests146(int night)
        {
            TestHint146("Start a fresh night, skip a customer or test the final report.");
            for(int i=0;i<7;i++)
                if(Button(new Rect(318+i*127,216,119,45),"Night "+(i+1),i==night))
                {StartTestNight(i);return;}
            if(TestButton146(0,1,"Replay phone instructions",TestPhone146))return;
            if(TestButton146(1,1,"Restart this night",()=>StartTestNight(night)))return;
            if(TestButton146(0,2,"Serve current customer",()=>TestCustomer(shift.Completed)))return;
            if(TestButton146(1,2,"Skip to next customer",()=>TestCustomer(shift.Completed+1)))return;
            if(TestButton146(0,3,"Start closing",()=>TestCustomer(shift.Total)))return;
            if(TestButton146(1,3,"Closing chase / locked car",TestClosingChase137))return;
            if(TestButton146(0,4,"End shift - all correct",TestPerfectEndShift))return;
            if(TestButton146(1,4,"End shift - quota not met",TestQuotaFailure146))return;
            if(TestButton146(0,5,"Imitator sale / $40 penalty",()=>TestSale146(false,true)))return;
            if(Button(new Rect(766,481,436,45),"Return to title"))TestReturnToTitle141();
        }

        private void DrawCustomerTests()
        {
            TestHint146("Choose a customer, type and optional clue, then spawn at the counter.");
            int pages=(TestCustomerPool.Length+10)/11;
            for(int page=0;page<pages;page++)
                if(Button(new Rect(318+page*122,213,112,36),"Page "+(page+1),testCustomerIndex/11==page))
                {
                    testCustomerIndex=Mathf.Min(page*11+testCustomerIndex%11,TestCustomerPool.Length-1);
                    testForceCough=false;
                }
            for(int cell=0;cell<11;cell++)
            {
                int i=11*(testCustomerIndex/11)+cell;
                if(i>=TestCustomerPool.Length)break;
                Visit customer=TestCustomerPool[i];
                if(Button(new Rect(318+(cell%3)*296,258+(cell/3)*40,286,35),
                    customer.Name,testCustomerIndex==i))
                {
                    if(testCustomerIndex!=i)testForceCough=false;
                    testCustomerIndex=i;
                }
            }
            DrawTestKinds146(425);
            Visit selected=TestCustomerPool[testCustomerIndex];
            bool human=testCustomerKind==VisitorKind.Human;
            if(selected.IsThroatCase)
            {
                if(human)Label(318,473,882,34,"Normal eyes / white throat patches",15,Cream);
                else
                {
                    if(Button(new Rect(318,473,436,33),"White patches",testThroatPatches))testThroatPatches=true;
                    if(Button(new Rect(766,473,436,33),"No patches",!testThroatPatches))testThroatPatches=false;
                }
                if(testCustomerKind==VisitorKind.Demon)DrawAnomalySide("Oval pupil");
                else Label(318,511,882,31,human?"Matching ID":"Wrong ID photo",15,Muted);
            }
            else
            {
                if(Button(new Rect(318,473,436,33),"Original exam",!testForceCough))testForceCough=false;
                if(Button(new Rect(766,473,436,33),"Force cough exam",testForceCough))testForceCough=true;
                if(testCustomerKind==VisitorKind.Demon && selected.Examination==Exam.Breath && !testForceCough)
                    DrawAnomalySide("Wet inhale");
                else if(testCustomerKind==VisitorKind.Demon && selected.Rx!=null)
                {
                    string[] faults={"Misspelled name","Wrong database record","Missing database record"};
                    if(Button(new Rect(318,511,884,33),"RX fault: "+faults[testRxFaultIndex]+"  >"))
                        testRxFaultIndex=(testRxFaultIndex+1)%faults.Length;
                }
                else Label(318,511,884,33,selected.Name+" / "+(testForceCough?"Cough":selected.Examination.ToString()),15,Muted);
            }
            if(Button(new Rect(318,550,884,42),"Spawn at counter: "+selected.Name))
            {TestAction141(SpawnSelectedTestCustomer);return;}
            if(Button(new Rect(318,600,436,35),"Passenger / Night 2"))
            {TestAction141(()=>TestSpecial146(1,false));return;}
            if(Button(new Rect(766,600,436,35),"Smiler / Night 4"))
                TestAction141(()=>TestSpecial146(2,false));
        }

        private void DrawTestKinds146(float y)
        {
            if(Button(new Rect(318,y,286,39),"Human",testCustomerKind==VisitorKind.Human))testCustomerKind=VisitorKind.Human;
            if(Button(new Rect(614,y,286,39),"Imitator",testCustomerKind==VisitorKind.Double))testCustomerKind=VisitorKind.Double;
            if(Button(new Rect(910,y,292,39),"Entity",testCustomerKind==VisitorKind.Demon))testCustomerKind=VisitorKind.Demon;
        }

        private void DrawAnomalySide(string clue)
        {
            if(Button(new Rect(318,511,884,33),clue+" / patient's "+(testAnomalyLeft?"left":"right")+"  >"))
                testAnomalyLeft=!testAnomalyLeft;
        }

        private void DrawExamTests146()
        {
            TestHint146("Pick normal or abnormal, then spawn a suitable customer for the actual examination.");
            DrawTestKinds146(211);
            if(TestButton146(0,1,"Throat / white patches",()=>TestExam146(Exam.Throat)))return;
            if(TestButton146(1,1,"Eyes / light reaction",()=>TestExam146(Exam.Light)))return;
            if(TestButton146(0,2,"Skin / scraped skin",()=>TestExam146(Exam.Scrape)))return;
            if(TestButton146(1,2,"Hands",()=>TestExam146(Exam.Hand)))return;
            if(TestButton146(0,3,"Cough",()=>TestExam146(Exam.Cough)))return;
            if(TestButton146(1,3,"Breathing / wet inhale",()=>TestExam146(Exam.Breath)))return;
            if(TestButton146(0,4,"Hearing / ringing ear",()=>TestExam146(Exam.Hearing)))return;
            if(TestButton146(1,4,"Mouth / cheeks",()=>TestExam146(Exam.Cheek)))return;
            if(TestButton146(0,5,"Matching ID",()=>TestId146(false)))return;
            if(TestButton146(1,5,"Wrong ID photo",()=>TestId146(true)))return;
            if(TestButton146(0,6,"Valid prescription",()=>TestRx146(PrescriptionFault.None)))return;
            if(TestButton146(1,6,"RX - misspelled name",()=>TestRx146(PrescriptionFault.MisspelledName)))return;
            if(TestButton146(0,7,"RX - wrong database record",()=>TestRx146(PrescriptionFault.WrongRecord)))return;
            TestButton146(1,7,"RX - missing database record",()=>TestRx146(PrescriptionFault.MissingRecord));
        }

        private void DrawStockTests146()
        {
            TestHint146("Select a medicine for delivery, or open the live checkout / stock system.");
            for(int i=0;i<ApothecaryShift.Medicines.Length;i++)
            {
                Medicine item=ApothecaryShift.Medicines[i];
                if(Button(new Rect(318+i%3*296,212+i/3*39,286,34),item.Code+"  "+item.Name,testOrder==i))testOrder=i;
            }
            int y=212+((ApothecaryShift.Medicines.Length+2)/3)*39+6;
            if(Button(new Rect(318,y,436,40),"Deliver 5 packs now"))
            {TestAction141(()=>{ResumeTestWorld();ReceiveTestDelivery(testOrder);});return;}
            if(Button(new Rect(766,y,436,40),"Deliver fuel can now"))
            {TestAction141(()=>{ResumeTestWorld();ReceiveTestSupplies(true);});return;}
            if(Button(new Rect(318,y+48,436,40),"Deliver ammo box now"))
            {TestAction141(()=>{ResumeTestWorld();ReceiveTestSupplies(false);});return;}
            if(Button(new Rect(766,y+48,436,40),"Open register / supplies"))
            {TestAction141(()=>TestTerminal146(false));return;}
            if(Button(new Rect(318,y+96,436,40),"Correct medicine - ready to charge"))
            {TestAction141(()=>TestSale146(false,false));return;}
            if(Button(new Rect(766,y+96,436,40),"Wrong medicine - ready to charge"))
            {TestAction141(()=>TestSale146(true,false));return;}
            if(Button(new Rect(318,y+144,436,40),"Storage / refill shelves"))
            {TestAction141(()=>TestLocation146(2));return;}
            if(Button(new Rect(766,y+144,436,40),"Documents / pickup and return"))
                TestAction141(()=>TestRx146(PrescriptionFault.None));
        }

        private void DrawPowerTests146()
        {
            TestHint146("Check room lighting, fuel, blackout and the generator's actual mechanics.");
            if(TestButton146(0,0,"Restore fuel to 100%",()=>TestPower(true)))return;
            if(TestButton146(1,0,"Drain generator to 0%",()=>TestPower(false)))return;
            if(TestButton146(0,1,"Low fuel (20%)",()=>TestFuel146(false)))return;
            if(TestButton146(1,1,"Leaking generator (20%)",()=>TestFuel146(true)))return;
            if(TestButton146(0,2,"Generator sabotage / Night 3+",TestSabotage146))return;
            if(TestButton146(1,2,"Blackout / Schim",()=>TestPower(false,true)))return;
            if(TestButton146(0,3,"Flicker hatch light",()=>{ResumeTestWorld();lightDipStarted=Time.time;}))return;
            if(TestButton146(1,3,"Toggle wall light switch",()=>{ResumeTestWorld();ToggleShopPower();}))return;
            if(TestButton146(0,4,"Computer / backup power",()=>TestTerminal146(true)))return;
            if(TestButton146(1,4,"Fuel refill - empty generator",()=>{TestPower(false);TestLocation146(2);}))return;
            if(TestButton146(0,5,"Inspect pharmacy lighting",()=>{TestPower(true);TestLocation146(0);}))return;
            TestButton146(1,5,"Inspect storage lighting",()=>{TestPower(true);TestLocation146(2);});
        }

        private void DrawShadowTests146()
        {
            if(Button(new Rect(318,176,286,33),"Appearances",testShadowPage147==0))testShadowPage147=0;
            if(Button(new Rect(614,176,286,33),"Attacks & blackouts",testShadowPage147==1))testShadowPage147=1;
            if(Button(new Rect(910,176,286,33),"Crawler & chase",testShadowPage147==2))testShadowPage147=2;
            if(testShadowPage147==0)
            {
                if(TestButton146(0,0,"Schim runs behind customer",TestExamShadow146))return;
                if(TestButton146(1,0,"Schim peeks behind customer",TestBehindCustomerPeek147))return;
                if(TestButton146(0,1,"Sudden shadow apparition",TestShadowApparition))return;
                if(TestButton146(1,1,"Customer copy at window",TestWindowCopy))return;
                if(TestButton146(0,2,"Schim at front window",()=>TestWindow(false)))return;
                if(TestButton146(1,2,"Schim at workroom window",()=>TestWindow(true)))return;
                if(TestButton146(0,3,"Schim at forest edge",TestForestEyes))return;
                if(TestButton146(1,3,"Schim by gutter",()=>TestSafeCue146(QuietScare.EyesByGutter)))return;
                if(TestButton146(0,4,"Schim behind generator",()=>TestSafeCue146(QuietScare.EyesBehindGenerator)))return;
                TestButton146(1,4,"Stockroom door shadow",()=>TestSafeCue146(QuietScare.StockroomShadow));
                return;
            }
            if(testShadowPage147==1)
            {
                if(TestButton146(0,0,"First blackout / warning",TestFirstBlackout147))return;
                if(TestButton146(1,0,"Later blackout / stalking",TestLaterBlackout147))return;
                if(TestButton146(0,1,"Indoor jumpscare / pounce",TestShadowPounce))return;
                if(TestButton146(1,1,"Street stalker / flee",TestOutdoorStalker147))return;
                if(TestButton146(0,2,"Street pounce",TestOutdoorPounce147))return;
                if(TestButton146(1,2,"Street look-back and pounce",TestLookBack147))return;
                if(TestButton146(0,3,"Generator attack",TestSabotage146))return;
                if(TestButton146(1,3,"Generator retaliation",TestGeneratorRetaliation147))return;
                if(TestButton146(0,4,"Front window / retaliation",()=>TestWindowAttack147(false)))return;
                TestButton146(1,4,"Workroom window / retaliation",()=>TestWindowAttack147(true));
                return;
            }
            if(TestButton146(0,0,"Crawler behind computer",()=>{TestPower(true);TestCrawler127();}))return;
            if(TestButton146(1,0,"Blackout crawler / vent escape",TestBlackoutCrawler128))return;
            if(TestButton146(0,1,"Closing chase / locked car",TestClosingChase137))return;
            if(TestButton146(0,2,"Restaurant jumpscare / Night 2",()=>TestStory93(2)))return;
            if(TestButton146(1,2,"Apartment jumpscare / Night 5",()=>TestStory93(5)))return;
            TestButton146(0,3,"Final visitor / Night 7",()=>TestStory93(7));
        }

        private void DrawOtherScares146()
        {
            TestHint146("Sound, tentacles and environmental scares. Schim scenes are in their own tab.");
            if(TestButton146(0,0,"Extra footsteps",TestFootstep))return;
            if(TestButton146(1,0,"Alley starter sound",()=>TestSafeCue146(QuietScare.AlleyStarter)))return;
            if(TestButton146(0,1,"Forest scream (refill return)",TestForestRefillScream))return;
            if(TestButton146(1,1,"Screams and breaking glass",PreviewEcho111))return;
            if(TestButton146(0,2,"Waiting room vent / customer",()=>TestTentacleReady146(false)))return;
            if(TestButton146(1,2,"Dispensary vent / player",()=>TestTentacleReady146(true)))return;
            if(TestButton146(0,3,"Tentacle hand at hatch",TestBottleReach))return;
            if(TestButton146(1,3,"Bleeding walls + flicker",TestBleedingWalls))return;
            if(Button(new Rect(318,428,436,45),"Play jumpscare sound"))
            {
                if(!sound||masterVolume<=.001f)ChangeAudioVolume(.75f);
                AudioListener.pause=false;PlayShadowSting();
            }
            if(Button(new Rect(766,428,436,45),"Preview Evelyn breathing"))
            {
                if(!sound||masterVolume<=.001f)ChangeAudioVolume(.75f);
                AudioListener.pause=false;
                AudioClip breath=Resources.Load<AudioClip>("Story138/EvelynBreath148");
                if(breath!=null)effects.PlayOneShot(breath,.63f);
            }
        }

        private void DrawRemnantTests146()
        {
            TestHint146("Test every phase of waste removal, gate requirements and boss encounter.");
            if(TestButton146(0,0,"Fill tank / still usable",()=>TestCollection(0)))return;
            if(TestButton146(1,0,"Full tank + owner call",()=>TestCollection(1)))return;
            if(TestButton146(0,1,"West alley / cart & locked gate",()=>TestCollection(2)))return;
            if(TestButton146(1,1,"Revolver only / bat required",()=>{TestCollection(2);if(batHeld)StowBat();ammo=6;if(!gunHeld)EquipRevolver();}))return;
            if(TestButton146(0,2,"Dock + release / bat and revolver",()=>TestCollection(3)))return;
            if(TestButton146(1,2,"Dock + release / bat only",()=>{TestCollection(3);if(gunHeld)StowRevolver();}))return;
            if(TestButton146(0,3,"Direct boss fight",()=>TestCollection(5)))return;
            if(TestButton146(1,3,"Consumption / 50% HP",()=>TestCollection(4)))return;
        }

        private void DrawStoryTests146()
        {
            TestHint146("Launch each story sequence directly; F8 returns here from test presentations.");
            if(TestButton146(0,0,"Night 1 / studio introduction",()=>{StartTestNight(0);BeginStudio(false);}))return;
            if(TestButton146(1,0,"Car arrival cutscene",()=>{StartTestNight(0);StartArrivalDrive();}))return;
            if(TestButton146(0,1,"Night 2 / restaurant nightmare",()=>TestStory93(2)))return;
            if(TestButton146(1,1,"Night 3 / wall message",()=>TestStory93(3)))return;
            if(TestButton146(0,2,"Night 4 / torn report",()=>TestStory93(4)))return;
            if(TestButton146(1,2,"Night 5 / apartment",()=>TestStory93(5)))return;
            if(TestButton146(0,3,"Night 6 / screams & glass",()=>TestStory93(6)))return;
            if(TestButton146(1,3,"Night 7 / final visitor",()=>TestStory93(7)))return;
            TestButton146(0,4,"Ending / final night report",()=>{StartTestNight(6);TestPerfectEndShift();});
        }

        private void DrawPlayerTests146()
        {
            TestHint146("Teleport, test inventory, combat, body handling and damage.");
            if(TestButton146(0,0,"Pharmacy counter",()=>TestLocation146(0)))return;
            if(TestButton146(1,0,"Waiting room",()=>TestLocation146(1)))return;
            if(TestButton146(0,1,"Storage room",()=>TestLocation146(2)))return;
            if(TestButton146(1,1,"Processing room",()=>TestLocation146(3)))return;
            if(TestButton146(0,2,"Generator / alley",()=>TestLocation146(4)))return;
            if(TestButton146(1,2,"Player car / street",()=>TestLocation146(5)))return;
            if(TestButton146(0,3,"Weapon rack / equip both",()=>{TestLocation146(0);if(!batHeld)EquipBat();if(!gunHeld)EquipRevolver();ammo=6;}))return;
            if(TestButton146(1,3,"Refill revolver to 6",()=>{ResumeTestWorld();ammo=6;}))return;
            if(TestButton146(0,4,"Entity combat / carry & shred",()=>TestArmed146(0)))return;
            if(TestButton146(1,4,"Passenger combat / shred",()=>TestArmed146(1)))return;
            if(TestButton146(0,5,"Smiler combat / shred",()=>TestArmed146(2)))return;
            if(TestButton146(1,5,"Damage screen preview",TestDamageEdges))return;
            if(TestButton146(0,6,"Take 20 HP damage",()=>{ResumeTestWorld();ApplyClerkDamage(20,"Test damage","Death preview");RefreshMode();}))return;
            if(TestButton146(1,6,"Heal to 100 HP",()=>{ResumeTestWorld();clerkHP=ClerkMaxHP;}))return;
            if(TestButton146(0,7,"Death / fall and fade",()=>{ResumeTestWorld();ApplyClerkDamage(clerkHP,"Test damage","Death preview");RefreshMode();}))return;
            if(Button(new Rect(766,587,436,45),"Return to title"))TestReturnToTitle141();
        }

        private void DrawListeningTests146()
        {
            TestHint146("Test audio clues independently of the randomly scheduled night scares.");
            if(TestButton146(0,0,"Premature hearing answer",()=>TestListeningCue146(Exam.Hearing)))return;
            if(TestButton146(1,0,"Breath after silence",()=>TestListeningCue146(Exam.Breath)))return;
            if(TestButton146(0,1,"Echo of hearing taps",TestHearingEcho146))return;
            if(TestButton146(1,1,"Stockroom bell / ID appears",TestStockroomBell146))return;
            if(TestButton146(0,2,"Wet inhale - left side",()=>{testCustomerKind=VisitorKind.Demon;testAnomalyLeft=true;TestExam146(Exam.Breath);}))return;
            if(TestButton146(1,2,"Wet inhale - right side",()=>{testCustomerKind=VisitorKind.Demon;testAnomalyLeft=false;TestExam146(Exam.Breath);}))return;
            if(TestButton146(0,3,"Oval pupil - left",()=>{testCustomerKind=VisitorKind.Demon;testAnomalyLeft=true;TestExam146(Exam.Throat);}))return;
            if(TestButton146(1,3,"Oval pupil - right",()=>{testCustomerKind=VisitorKind.Demon;testAnomalyLeft=false;TestExam146(Exam.Throat);}))return;
            if(TestButton146(0,4,"Normal cough",()=>{testCustomerKind=VisitorKind.Human;TestExam146(Exam.Cough);}))return;
            TestButton146(1,4,"Abnormal cough",()=>{testCustomerKind=VisitorKind.Demon;TestExam146(Exam.Cough);});
        }

        private void DrawInteractionTests146()
        {
            TestHint146("Stage an object or task at a useful starting position; use the normal controls.");
            if(TestButton146(0,0,"Pick up / return ID",()=>TestId146(false)))return;
            if(TestButton146(1,0,"Pick up / return prescription",()=>TestRx146(PrescriptionFault.None)))return;
            if(TestButton146(0,1,"Medicine / drop & pick up",()=>TestSale146(false,false)))return;
            if(TestButton146(1,1,"Window impact / exterior glass",TestGlass146))return;
            if(TestButton146(0,2,"Body / carry to grinder",()=>TestCleanup146(0,false)))return;
            if(TestButton146(1,2,"Floor stain / mop",()=>TestCleanup146(0,true)))return;
            if(TestButton146(0,3,"Passenger body / carry & shred",()=>TestCleanup146(1,false)))return;
            if(TestButton146(1,3,"Smiler body / carry & shred",()=>TestCleanup146(2,false)))return;
            if(TestButton146(0,4,"Refuel from held jerrycan",TestRefill146))return;
            if(TestButton146(1,4,"Repair leaking fuel line",()=>{TestFuel146(true);TestLocation146(4);}))return;
            if(TestButton146(0,5,"Fax / closing report",()=>TestCustomer(shift.Total)))return;
            TestButton146(1,5,"Forest gate / key and bat",()=>TestCollection(2));
        }

        private void TestListeningCue146(Exam exam)
        {
            StartTestNight(Mathf.Max(1,shift.Stage));
            Visit source=System.Array.Find(TestCustomerPool,v=>v.Examination==exam);
            if(source==null)return;
            TestCustomer(0,new Visit(source.Name,source.Request,source.MedicineCode,source.Appearance,
                exam,VisitorKind.Double,Signal.Reversed,rx:source.Rx));
            ResetAmbientScares();
            quietScareAfter=Time.time-1f;
            tryScareAt=Time.time+20f;
            BeginDialogue(shift.Current);
            StartOrEndExam(exam);
        }

        private void TestHearingEcho146()
        {
            StartTestNight(Mathf.Max(1,shift.Stage));
            testCustomerKind=VisitorKind.Human;TestExam146(Exam.Hearing);
            RecordHearingTap(Time.time-.82f);RecordHearingTap(Time.time-.20f);
            OnVisitorResolved(shift.Current);
            echoDue=Time.time+1.5f;
        }

        private void TestStockroomBell146()
        {
            StartTestNight(Mathf.Max(1,shift.Stage));
            testCustomerKind=VisitorKind.Human;TestExam146(Exam.Hand);
            TestLocation146(2);
            ClearVisitCard();
            ResetAmbientScares();
            quietScareAfter=Time.time-1f;tryScareAt=Time.time+18f;
            behindDoorSince=Time.time-2f;
        }

        private void TestGlass146()
        {
            StartTestNight(shift.Stage);
            TestCustomer(0);
            TestWindow(true);
            ammo=6;
            if(!gunHeld)EquipRevolver();
        }

        private void TestCleanup146(int special,bool mop)
        {
            TestArmed146(special);
            if(gunHeld)StowRevolver();
            if(batHeld)StowBat();
            FinishCounterIncident(false,true);
            LookFromTestSpot(new Vector3(-2.87f,0f,2.62f),VisitorAtDesk+Vector3.up*.38f);
            if(mop)TakeMop();
            Say(mop?"Wait for the blood pool, then mop with E.":"Wait for the fall to finish, then lift the body with E.",4f);
        }

        private void TestRefill146()
        {
            StartTestNight(shift.Stage);
            TestPower(false);
            TestLocation146(2);
            TakeFuelCan(0);
            TestLocation146(4);
            lampOn=true;
        }

        private void TestPhone146()
        {
            StartTestNight(shift.Stage);
            LookFromTestSpot(TestCounter,PhoneSite);
            if(!shopSwitch)ToggleShopPower();
            AnswerPhone();
        }

        private void TestQuotaFailure146()
        {
            StartTestNight(Mathf.Max(1,shift.Stage));
            wallet=0;supplySpending=0;shift.SetQuotaFunds(0,0);
            TestCustomer(shift.Total);shift.Finish();RefreshMode();
        }

        private void TestSpecial146(int type,bool armed)
        {
            StartTestNight(type==1?1:3);
            TestCustomer(0,ApothecaryShift.SpecialVisit137(type));
            if(armed){if(!batHeld)EquipBat();ammo=6;if(!gunHeld)EquipRevolver();}
        }

        private void TestArmed146(int special)
        {
            if(special!=0){TestSpecial146(special,true);return;}
            StartTestNight(Mathf.Max(1,shift.Stage));
            testCustomerKind=VisitorKind.Demon;
            SpawnSelectedTestCustomer();
            if(!batHeld)EquipBat();
            ammo=6;if(!gunHeld)EquipRevolver();
        }

        private void TestExam146(Exam exam)
        {
            int index=System.Array.FindIndex(TestCustomerPool,v=>v.Examination==exam &&
                (exam!=Exam.Light || !v.PrescriptionRequired));
            if(index<0){ResumeTestWorld();Say("No customer has this exam.",3f);return;}
            testCustomerIndex=index;testForceCough=false;
            Visit source=TestCustomerPool[index];
            if(source.IsThroatCase){SpawnSelectedTestCustomer();return;}
            bool human=testCustomerKind==VisitorKind.Human;
            Visit replacement=new Visit(source.Name,source.Request,source.MedicineCode,source.Appearance,exam,
                testCustomerKind,human?source.Response:Signal.Reversed,nervous:source.Nervous,rx:source.Rx,
                documentAppearance:testCustomerKind==VisitorKind.Double?(source.Appearance+4)%TestCustomerPool.Length:source.Appearance,
                anomalyLeft:testAnomalyLeft);
            TestCustomer(Mathf.Clamp(Mathf.Max(shift.Stage==0?3:0,shift.Completed),0,shift.Total-1),replacement);
            shift.Supply.SetTestFuel(true);UpdateMainsState();RefreshGeneratorGauge();
        }

        private void TestId146(bool wrong)
        {
            TestCustomer(Mathf.Clamp(Mathf.Max(3,shift.Completed),0,shift.Total-1),
                new Visit("Ivo Kreek","There is a ring in my left ear.","V-11",7,Exam.Hearing,
                    wrong?VisitorKind.Double:VisitorKind.Human,documentAppearance:wrong?2:7));
        }

        private void TestRx146(PrescriptionFault fault)
        {
            int index=System.Array.FindIndex(TestCustomerPool,v=>v.Rx!=null && v.PrescriptionRequired && !v.IsThroatCase);
            if(index<0){ResumeTestWorld();Say("No prescription customer found.",3f);return;}
            testCustomerIndex=index;
            testForceCough=false;
            testCustomerKind=fault==PrescriptionFault.None?VisitorKind.Human:VisitorKind.Demon;
            if(fault!=PrescriptionFault.None)testRxFaultIndex=(int)fault-1;
            SpawnSelectedTestCustomer();
        }

        private void TestSale146(bool wrong,bool intruder)
        {
            StartTestNight(shift.Stage);
            int index=System.Array.FindIndex(TestCustomerPool,v=>!v.PrescriptionRequired&&!v.IsThroatCase);
            if(index<0)return;
            testCustomerIndex=index;testForceCough=false;
            testCustomerKind=intruder?VisitorKind.Double:VisitorKind.Human;
            SpawnSelectedTestCustomer();
            int medicine=System.Array.FindIndex(ApothecaryShift.Medicines,m=>m.Code==shift.Current.MedicineCode);
            if(medicine<0)return;
            if(wrong)medicine=(medicine+1)%ApothecaryShift.Medicines.Length;
            PickShelfPack(medicine*ApothecaryShift.ShelfCapacity);
            StageMedicine();
            Say("Use the Charge button to test the real checkout.",4f);
        }

        private void TestFuel146(bool leaking)
        {
            TestPower(true);
            shift.Supply.Restore(20,shift.Supply.ReserveCans,leaking);
            UpdateMainsState();RefreshGeneratorGauge();RefreshFuelCans();
        }

        private void TestSabotage146()
        {
            StartTestNight(Mathf.Max(2,shift.Stage));
            TestCustomer(0);
            LookFromTestSpot(new Vector3(5.82f,0f,-1.65f),GeneratorSite+Vector3.up*.83f);
            lampOn=true;BeginGeneratorSabotage();
        }

        private void TestTerminal146(bool backup)
        {
            TestPower(!backup);
            if(shift.Mode==TurnMode.Arrival && !backup)TestCustomer(shift.Completed);
            Vector3 feet=terminalDisplay.position-terminalDisplay.forward*.9f;feet.y=0f;
            LookFromTestSpot(feet,terminalDisplay.position);
            OpenPhysicalTerminal();
        }

        private void TestTentacleReady146(bool player)
        {
            if(!VisitorReachable || !visitor.activeInHierarchy)
                TestCustomer(Mathf.Min(shift.Completed,shift.Total-1));
            TestTentacle(player);
        }

        private void PrepareCustomerScare147()
        {
            StartTestNight(Mathf.Max(1,shift.Stage));
            testCustomerKind=VisitorKind.Double;
            testCustomerIndex=System.Array.FindIndex(TestCustomerPool,v=>v.Examination==Exam.Hand);
            if(testCustomerIndex<0)testCustomerIndex=0;
            testForceCough=false;
            SpawnSelectedTestCustomer();
            // Just behind the front edge of the counter, in a real conversation.
            // A closer camera leaves enough room beyond the customer for entry/exit.
            LookFromTestSpot(new Vector3(-.91f,0f,-.86f),VisitorAtDesk+Vector3.up*1.6f);
            Physics.SyncTransforms();
            BeginDialogue(shift.Current);
            tryScareAt=quietScareAfter=Time.time+30f;
        }

        private void TestExamShadow146()
        {
            PrepareCustomerScare147();
            counterTestView148=true;
            forceConversationScare146=true;
            forcedPassUntil147=Time.time+7f;
        }

        private void TestBehindCustomerPeek147()
        {
            PrepareCustomerScare147();
            forcedPeekAt147=Time.time+1.6f;
        }

        private void PrepareBlackout147()
        {
            StartTestNight(shift.Stage);
            TestPower(false,true);
            LookFromTestSpot(new Vector3(-2.59f,0f,1.48f),new Vector3(1.05f,1.62f,3.54f));
            lampOn=true;
            reactionGraceUntil=Time.time;
            Physics.SyncTransforms();
        }

        private void TestFirstBlackout147()
        {
            PrepareBlackout147();
            ResetFirstBlackout143(true);
            firstBlackoutDue143=Time.time+.75f;
        }

        private void TestLaterBlackout147()
        {
            PrepareBlackout147();
            firstBlackoutSeen143=true;
            firstBlackoutPlaying143=false;
            firstBlackoutDue143=-1f;
            shadowAppearsAt=Time.time;
        }

        private void TestOutdoorStalker147()
        {
            StartTestNight(Mathf.Max(4,shift.Stage));
            TestOutdoorStalker();
            // Demonstrate flight first, rather than the random immediate leap.
            nextShadowHit=Time.time+10f;
        }

        private void TestOutdoorPounce147()
        {
            TestOutdoorStalker147();
            Vector3 point=controller.transform.position+Vector3.left*1.45f;
            blackShape.transform.SetPositionAndRotation(point,
                Quaternion.LookRotation(point-controller.transform.position));
            PoseShadowRig(shadowRig,"Idle",0f);
            BeginShadowLeap(Time.time,isTest:true);
        }

        private void TestLookBack147()
        {
            TestOutdoorStalker147();
            // Start the live fleeing state just after its minimum escape delay.
            stalkState=StalkState.Escaping;
            lastSpottedAt=blackShape.transform.position;
            fleeStartedAt=Time.time-ShadowFleeDelay-.1f;
            lookBackAt=-1f;
            reactionGraceUntil=Time.time;
        }

        private void TestGeneratorRetaliation147()
        {
            TestSabotage146();
            RepelGeneratorSabotage();
        }

        private void TestWindowAttack147(bool workroom)
        {
            StartTestNight(Mathf.Max(1,shift.Stage));
            TestCustomer(0);
            TestWindow(workroom);
            testWindowRetaliation147=true;
        }

        private void TestSafeCue146(QuietScare cue)
        {
            ResumeTestWorld();
            Vector3 feet=TestCounter,target=VisitorAtDesk+Vector3.up*1.6f;
            if(cue==QuietScare.StockroomShadow)
            {feet=new Vector3(.86f,0f,-3.30f);target=new Vector3(.86f,.04f,StockroomFront+.25f);lampOn=true; if(stockroomDoorOpen)ResetStockroomDoor();}
            else if(cue==QuietScare.EyesBehindVisitor)
            {TestBehindCustomerPeek147();return;}
            else
            {feet=cue==QuietScare.EyesByGutter?new Vector3(5.86f,0f,1.30f):new Vector3(6.45f,0f,-1.65f);
                target=cue==QuietScare.EyesByGutter?GutterEyes:GeneratorEyes;lampOn=true;}
            LookFromTestSpot(feet,target);
            StartSafeScare(cue,Time.time,feet);
        }

        private void TestLocation146(int id)
        {
            ResumeTestWorld();
            if(shift.Mode==TurnMode.Arrival)TestCustomer(shift.Completed);
            switch(id)
            {
                case 0:LookFromTestSpot(TestCounter,VisitorAtDesk+Vector3.up*1.6f);break;
                case 1:LookFromTestSpot(new Vector3(1.05f,0f,3.54f),new Vector3(-.92f,1.3f,.25f));break;
                case 2:LookFromTestSpot(new Vector3(.30f,0f,-7.2f),new Vector3(-2.2f,1.3f,-8.6f));break;
                case 3:LookFromTestSpot(new Vector3(-5.45f,0f,-3.39f),new Vector3(-6.7f,1.5f,-3.39f));break;
                case 4:LookFromTestSpot(new Vector3(5.95f,0f,-2.50f),GeneratorSite+Vector3.up*.8f);break;
                case 5:LookFromTestSpot(ArrivalFeet,parkedCar.position+Vector3.up*.8f);break;
            }
        }

        private void SpawnSelectedTestCustomer()
        {
            Visit source = TestCustomerPool[testCustomerIndex];
            bool human = testCustomerKind == VisitorKind.Human;
            bool imitator = testCustomerKind == VisitorKind.Double;
            bool documentFault = testCustomerKind == VisitorKind.Demon && source.Rx != null;
            Visit replacement = source.IsThroatCase
                ? ApothecaryShift.ThroatVariant(source, testCustomerKind, human || testThroatPatches,
                    (source.Appearance + 4) % TestCustomerPool.Length, testAnomalyLeft)
                : new Visit(source.Name, source.Request, source.MedicineCode,
                source.Appearance, testForceCough ? Exam.Cough : source.Examination,
                testCustomerKind, human || documentFault ? source.Response :
                    imitator || (source.Examination == Exam.Breath && !testForceCough) ? Signal.Typical : Signal.Reversed,
                nervous: source.Nervous, soreThroat: source.SoreThroat, rx: source.Rx,
                documentName: source.DocumentName,
                documentAppearance: imitator ? (source.Appearance + 4) % TestCustomerPool.Length : source.DocumentAppearance,
                prescriptionFault: documentFault ? (PrescriptionFault)(1 + testRxFaultIndex) : PrescriptionFault.None,
                anomalyLeft: testAnomalyLeft);
            // Avoid the first-night tutorial forcing an unrelated guided examination.
            int position = Mathf.Clamp(Mathf.Max(shift.Stage == 0 ? 3 : 0, shift.Completed), 0, shift.Total - 1);
            TestCustomer(position, replacement);
            // A repeatable customer preview starts with the normal room lighting available.
            shift.Supply.SetTestFuel(true);
            UpdateMainsState();
            RefreshGeneratorGauge();
        }

        private void PreviewEcho111(){
            if(screen==ScreenAt.TestTools)ResumeTestWorld();
            if(shift.Mode==TurnMode.Arrival)TestCustomer(shift.Completed);
            EndBloodWall();
            LookFromTestSpot(new Vector3(1.05f,0f,3.54f),new Vector3(4.37f,1.65f,2.4f));
            StartEcho110(true);
        }
        private void TestBleedingWalls()
        {
            ResumeTestWorld();
            if (shift.Mode == TurnMode.Arrival) TestCustomer(shift.Completed);
            if (!shopSwitch) ToggleShopPower();
            shift.Supply.SetTestFuel(true);
            UpdateMainsState();
            RefreshGeneratorGauge();
            LookFromTestSpot(new Vector3(1.05f, 0f, 3.54f), new Vector3(4.37f, 1.65f, 2.4f));
            lampOn = true;
            StartBloodWall(preview: true);
        }

        private void TestDamageEdges()
        {
            ResumeTestWorld();
            // Preview the same overlay without altering the shift's damage tally.
            lastDamage = shift.Damage;
            injuryAt = Time.time;
        }

        private void TestOutdoorStalker()
        {
            ResumeTestWorld();
            if (shift.Mode == TurnMode.Arrival) TestCustomer(shift.Completed);
            if (!shopSwitch) ToggleShopPower();
            shift.Supply.SetTestFuel(true);
            UpdateMainsState();
            RefreshGeneratorGauge();
            Vector3 feet = new Vector3(8.67f, 0f, 10.61f);
            // Stage a sighting along the open street. Use the live flee, warning and leap code.
            Vector3 start = feet + Vector3.left * 3f;
            LookFromTestSpot(feet, start + Vector3.up * 1.66f);
            lampOn = true;
            blackShape.transform.SetPositionAndRotation(start, Quaternion.LookRotation(start - feet));
            PoseShadowRig(shadowRig, "Idle", 0f);
            blackShape.SetActive(true);
            shadowArea = ShadowArea.Street;
            stalkState = StalkState.Closing;
            locomotionClip = "Idle";
            poseBlendAt = Time.time - 1f;
            stalkPoseTime = 0f;
            outdoorStalkerPreview = true;
            reactionGraceUntil = Time.time;
            nextShadowHit = Time.time;
            shadowAppearsAt = Time.time;
        }

        private void TestForestRefillScream()
        {
            ResumeTestWorld();
            if (shift.Mode == TurnMode.Arrival) TestCustomer(shift.Completed);
            if (!shopSwitch) ToggleShopPower();
            shift.Supply.SetTestFuel(true);
            UpdateMainsState();
            RefreshGeneratorGauge();
            LookFromTestSpot(new Vector3(5.82f, 0f, 2.85f), ForestScreamSite);
            lampOn = true;
            PlayForestRefillScream();
        }

        private void ResumeTestWorld()
        {
            if(testFromStudio141)StartTestNight(testStudioNight141);
            ResetClosingChase137();
            if (shift.Mode == TurnMode.Finished || TankLocked) StartTestNight(shift.Stage);
            SetScreen(ScreenAt.None);
            // A selected test starts one scenario, retaining the current shift and stock.
            shadowCooldownUntil = 0f;
            EndBloodWall();
            outdoorStalkerPreview = false;
            if (forestRefillAudio != null) forestRefillAudio.Stop();
            injuryAt = -100f;
            StopBlackShape();
            ResetNightHorror();
            ResetScareDirector();
            ResetThreatAudio91();
            ResetConversationScare();
            ResetHatchDisturbance();
            shadowAppearsAt = Time.time + 12f;
            if (shadowSting != null) shadowSting.Stop();
        }

        private void LookFromTestSpot(Vector3 feet, Vector3 target)
        {
            controller.enabled = false;
            controller.transform.position = safeFeet = feet;
            Vector3 direction = target - (feet + Vector3.up * 1.66f);
            Quaternion view = Quaternion.LookRotation(direction);
            yaw = view.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0f, view.eulerAngles.x);
            fallingSpeed = 0f;
            controller.transform.rotation = Quaternion.Euler(0, yaw, 0);
            controller.enabled = true;
            roomCamera.transform.localPosition = Vector3.up * 1.66f;
            roomCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        private void TestCustomer(int position, Visit replacement = null, bool keepRevolver = false)
        {
            ResumeTestWorld();
            if (!keepRevolver && gunHeld) StowRevolver();
            gunVisibleAt = -1f;
            if (lampOn) lampOn = false;
            DropAllUtility();
            PutStagedPackOnFloor();
            ClearHandedItem();
            ResetNightHorror();
            ResetScareDirector();
            ResetThreatAudio91();
            ResetConversationScare();
            ResetDecisionEffects();
            ResetHatchDisturbance();
            callAnswered = true;
            nextPhoneRing = callEndsAt = -1f;
            phoneAudio.Stop();
            if (!shopSwitch) ToggleShopPower();
            MoveVisitorOut();
            shift.SelectTestVisit(position, replacement);
            LookFromTestSpot(TestCounter, VisitorAtDesk + Vector3.up * 1.6f);
            if (shift.Mode == TurnMode.Closing)
            {
                EndTestHorrorScenes();
                visitor.SetActive(false);
            }
            RefreshMode();
            if (shift.Mode != TurnMode.Customer) return;
            visitor.transform.position = VisitorAtDesk;
            visitor.transform.localRotation = Quaternion.identity;
            visitorStreetApproach = visitorStreetLeaving = false;
            visitorArrived = coming = true;
            walkPhase = walkWeight = 0f;
            examinationTarget.enabled = handTarget.enabled = true;
            StopCustomerSpeech();
            coughStartedAt = coughEndsAt = -1f;
            playingCough = null;
            coughOwner = null;
            PresentPaper(shift.Current);
            PresentVisitCard(shift.Current, unexpected: true);
        }

        private void TestPerfectEndShift()
        {
            if (!testMode) return;
            int night = shift.Stage;
            int savedWallet = earningsSettled ? wallet : shift.QuotaCarryInCents;
            int savedDebt = shift.FuelAccount - (earningsSettled ? shift.FuelPaid : 0);
            int spent = earningsSettled ? 0 : supplySpending, fuel = orderFuel, boxes = orderAmmo;
            int[] queued = (int[])orders.Clone();
            StartTestNight(night);
            wallet = savedWallet;
            supplySpending = spent;
            orderFuel = fuel;
            orderAmmo = boxes;
            queued.CopyTo(orders,0);
            shift.FuelAccount = shift.OpeningFuelAccount = savedDebt;
            shift.SetQuotaFunds(wallet, spent);
            if (!shift.CompletePerfectTest(2500, out _))
            {
                Say("Test roster could not meet quota with available stock.", 4f);
                return;
            }
            callAnswered = true;
            nextPhoneRing = callEndsAt = -1f;
            phoneAudio.Stop();
            MoveVisitorOut();
            visitor.SetActive(false);
            RefreshStock();
            EndTestHorrorScenes();
            shift.Finish();
            RefreshMode();
        }

        private void EndTestHorrorScenes()
        {
            if (blackShape.activeSelf) StopBlackShape();
            hatchTendrils.SetActive(false);
        }

        private void TestWindow(bool workroom)
        {
            ResumeTestWorld();
            ResetScareDirector();
            lampOn = true;
            Vector3 eye = workroom ? WindowEyes : StreetWindowEyes;
            Vector3 feet = workroom ? new Vector3(3.21f, 0f, -2.54f) : new Vector3(1.33f, 0f, 3.13f);
            LookFromTestSpot(feet, eye);
            StartSafeScare(workroom ? QuietScare.EyesAtWindow : QuietScare.EyesAtStreetWindow, Time.time, feet);
        }

        private void TestFootstep()
        {
            ResumeTestWorld();
            ResetScareDirector();
            StartSafeScare(QuietScare.ExtraFootstep, Time.time, controller.transform.position);
        }

        private void TestWindowCopy()
        {
            TestCustomer(Mathf.Min(shift.Completed, shift.Total - 1));
            LookFromTestSpot(new Vector3(-2.87f, 0, 2.62f), CopySite + Vector3.up * 1.72f);
            lampOn = true;
            tryCopyAt = Time.time;
            UpdateWindowCopy(Time.time);
        }

        private void TestForestEyes()
        {
            ResumeTestWorld();
            ResetScareDirector();
            lampOn = true;
            Vector3 feet = new Vector3(9.9f, 0f, 11.25f);
            LookFromTestSpot(feet, ForestEyes);
            StartSafeScare(QuietScare.EyesInTrees, Time.time, feet);
        }

        private void TestTentacle(bool targetPlayer)
        {
            // A forced attack bypasses pacing, never the live-customer requirement.
            if (!VisitorReachable || !visitor.activeInHierarchy)
            {
                CloseTestTools();
                Say("Call a customer to the counter before testing a vent.", 3f);
                return;
            }
            ResumeTestWorld();
            Vector3 feet = targetPlayer ? new Vector3(-1.95f, 0f, -2.45f) : TestCounter;
            LookFromTestSpot(feet, targetPlayer ? StaffVent : CustomerVent);
            reactionGraceUntil = Time.time;
            WarnOfTentacle(Time.time, !targetPlayer);
        }

        private void TestPower(bool full, bool showShadow = false)
        {
            ResumeTestWorld();
            if (shift.Mode == TurnMode.Arrival && !full) TestCustomer(shift.Completed);
            if (!shopSwitch) ToggleShopPower();
            if (showShadow)
            {
                Vector3 feet = new Vector3(-.97f, 0, -1.37f);
                LookFromTestSpot(feet, new Vector3(-.43f, 1.96f, -3.72f));
                lampOn = true;
            }
            shift.Supply.SetTestFuel(full);
            UpdateMainsState();
            RefreshGeneratorGauge();
            if (showShadow)
            {
                StopBlackShape();
                ResetConversationScare();
                shadowAppearsAt = Time.time;

            }
        }

        private void TestShadowApparition()
        {
            StartTestNight(shift.Stage);
            TestCustomer(0);
            LookFromTestSpot(new Vector3(0f,0f,1.15f),new Vector3(0f,1.55f,2.85f));
            lampOn=false;
            roomCamera.fieldOfView=62f;
            Physics.SyncTransforms();
            suddenDue148=Time.time+.75f;
            tryScareAt=quietScareAfter=Time.time+25f;
        }

        private void TestShadowPounce()
        {
            TestPower(full: false, showShadow: true);
            blackShape.transform.position = new Vector3(-.43f, 0f, -3.72f);
            shadowArea = ShadowArea.Staff;
            BeginShadowLeap(Time.time, isTest: true);
        }

        private void TestBottleReach()
        {
            TestCustomer(Mathf.Min(shift.Completed, shift.Total - 1));
            if (MainsOff)
            {
                shift.Supply.SetTestFuel(true);
                UpdateMainsState();
                RefreshGeneratorGauge();
            }
            Vector3 feet = TestCounter + new Vector3(.20f, 0f, .22f);
            LookFromTestSpot(feet, BottleRest + Vector3.up * .092f);
            lampOn = false;
            BeginHatchScare(Time.time);
        }
    }
}
