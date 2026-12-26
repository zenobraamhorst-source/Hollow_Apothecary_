using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Hollow Apothecary/Run 0.16.6 checks in Test Mode")]
        private static void RunFixChecks()
        {
            var game = UnityEngine.Object.FindFirstObjectByType<ApothecaryPrototype>();
            if (!Application.isPlaying || game == null || !game.testMode)
            {
                Debug.LogWarning("Start a separate Test Mode session before running the gameplay checks.");
                return;
            }
            game.ProbeFixes();
        }

        private static void VerifyFix(bool condition, string requirement)
        {
            if (!condition) throw new System.InvalidOperationException("0.16.6 check failed: " + requirement);
        }

        [UnityEditor.MenuItem("Hollow Apothecary/Run Hotfix 118 ledger checks")]
        private static void RunLedger118Checks()
        {
            Medicine med = ApothecaryShift.Medicines[0];
            foreach (VisitorKind kind in new[] { VisitorKind.Human, VisitorKind.Double, VisitorKind.Demon })
            {
                foreach (bool alreadyPicked in new[] { false, true })
                {
                    var ledger = new ApothecaryShift(1, 116);
                    ledger.SelectTestVisit(0, new Visit("Ledger test", "Sore throat", med.Code, 0,
                        Exam.Throat, kind));
                    int stock = ledger.ShelfCount(0);
                    if (alreadyPicked) VerifyFix(ledger.TakeStock(0, false), "stage 116 medicine");
                    VerifyFix(ledger.Resolve(med, alreadyPicked), "all visitor types can complete Charge");
                    bool human = kind == VisitorKind.Human;
                    VerifyFix(ledger.Completed == 1 && ledger.Mode == TurnMode.AfterCustomer &&
                        ledger.ShelfCount(0) == stock - 1 && ledger.RegisterCents == med.PriceCents &&
                        ledger.Reaction == DecisionReaction.None && ledger.Feedback == "‘Thank you.’",
                        "same transaction and departure, exactly one stock deduction");
                    VerifyFix(ledger.PenaltyCents == 0 &&
                        ledger.TakingsCents == med.PriceCents &&
                        ledger.SalesCents == med.PriceCents &&
                        ledger.QuotaFundsCents == med.PriceCents &&
                        ledger.IntrudersSupplied == (human ? 0 : 1) &&
                        ledger.Rating == 41,
                        "human, double and demon all give normal revenue, quota credit and rating");
                    ledger.SettleIntruderPenalties();
                    VerifyFix(ledger.PenaltyCents == 0, "cannot apply fine before closing");
                    VerifyFix(!ledger.Resolve(med, alreadyPicked), "a completed transaction cannot charge twice");
                    var restored = ApothecaryShift.RestoreShift(ledger.CaptureShift());
                    VerifyFix(restored.PenaltyCents == 0 &&
                        restored.TakingsCents == med.PriceCents &&
                        restored.IntrudersSupplied == ledger.IntrudersSupplied &&
                        restored.ShelfCount(0) == ledger.ShelfCount(0), "pending ledger survives mid-night save");
                    restored.SelectTestVisit(restored.Total);
                    int expectedFine = human ? 0 : 4000;
                    var withoutFax = ApothecaryShift.RestoreShift(restored.CaptureShift());
                    withoutFax.Finish();
                    VerifyFix(withoutFax.PenaltyCents == expectedFine &&
                        withoutFax.TakingsCents == med.PriceCents - expectedFine &&
                        withoutFax.QuotaFundsCents == med.PriceCents - expectedFine,
                        "driving home without a fax applies the fine");
                    restored.SettleIntruderPenalties();
                    VerifyFix(restored.PenaltyCents == expectedFine &&
                        restored.TakingsCents == med.PriceCents - expectedFine,
                        "fax applies the fine");
                    // Saving after the fax, reading it again, and then driving home
                    // must not debit the fine a second time.
                    var afterFax = ApothecaryShift.RestoreShift(restored.CaptureShift());
                    afterFax.SettleIntruderPenalties();
                    afterFax.Finish();
                    VerifyFix(afterFax.PenaltyCents == expectedFine &&
                        afterFax.TakingsCents == med.PriceCents - expectedFine,
                        "fax and departure cannot double-charge, even across save/load");
                }
            }
            // Several wrong sales accumulate a single end-of-night fine.
            var multiple = new ApothecaryShift(1, 117);
            multiple.SelectTestVisit(0, new Visit("Double", "Sore throat", med.Code, 0, Exam.Throat, VisitorKind.Double));
            VerifyFix(multiple.Resolve(med), "first wrong sale");
            multiple.SelectTestVisit(1, new Visit("Demon", "Sore throat", med.Code, 0, Exam.Throat, VisitorKind.Demon));
            VerifyFix(multiple.Resolve(med), "second wrong sale");
            VerifyFix(multiple.PenaltyCents == 0 && multiple.TakingsCents == 2*med.PriceCents, "both sales are paid");
            multiple.SelectTestVisit(multiple.Total);
            multiple.Finish();
            VerifyFix(multiple.PenaltyCents == 8000 && multiple.TakingsCents == 2*med.PriceCents-8000 &&
                multiple.IntruderPenaltyTotalCents == 8000,
                "two wrong sales result in two $40 fines at closing");
            Debug.Log("Hotfix 118: ordinary revenue, deferred $40 fines, save/load, fax, and no-fax departure checks passed.");
        }

        [UnityEditor.MenuItem("Hollow Apothecary/Run Hotfix 116 controls checks in Test Mode")]
        private static void RunControls116Checks()
        {
            var game = UnityEngine.Object.FindFirstObjectByType<ApothecaryPrototype>();
            if (!Application.isPlaying || game == null || !game.testMode || game.screen != ScreenAt.None)
            {
                Debug.LogWarning("Start a separate Test Mode night with the F8 panel closed. These checks reset the customer and inventory.");
                return;
            }
            game.ProbeControls116();
        }

        private void ProbeControls116()
        {
            // Use an isolated test night; this resets the current test customer.
            StowBat();
            TestCustomer(0, new Visit("Ivo Kreek", "There is a ring in my left ear.",
                "V-11", 7, Exam.Hearing, rx: "RX-516"));
            SelectInventory(false);
            int loose = floorItems.Count;
            EquipRevolver();
            EquipBat();
            VerifyFix(gunHeld && batHeld && revolverSlot != batSlot, "weapons use distinct slots");
            DropRightItem();
            DropBat();
            PlaceLoose(LooseKind.Revolver, 0, null, Vector3.zero, Quaternion.identity, false);
            PlaceLoose(LooseKind.Bat, 0, null, Vector3.zero, Quaternion.identity, false);
            VerifyFix(gunHeld && batHeld && floorItems.Count == loose, "weapons cannot be dropped or restored to floor");
            EquipBat();
            EquipRevolver();
            VerifyFix(!gunHeld && !batHeld && revolverStored.activeSelf && batStored.activeSelf,
                "both rack interactions return their weapon");
            VerifyFix(visitCard != null && sheets[VisitSheetSlot] != null, "test visitor has both documents");
            for (int pass = 0; pass < 2; pass++)
            {
                SelectInventory(false);
                if (pass == 0) { PickVisitCard(); PickSheet(VisitSheetSlot); }
                else { PickSheet(VisitSheetSlot); PickVisitCard(); }
                VerifyFix(SlotOccupied(0) && SlotOccupied(1), "documents can occupy both slots");
                OpenPhysicalTerminal();
                VerifyFix(screen == ScreenAt.Computer && !SlotOccupied(0) && !SlotOccupied(1) &&
                    visitCard.activeSelf && visitCardTarget.enabled &&
                    sheets[VisitSheetSlot].Root.activeSelf && sheets[VisitSheetSlot].Target.enabled &&
                    visitCard.transform.parent == room.transform &&
                    sheets[VisitSheetSlot].Root.transform.parent == room.transform,
                    "opening CRT returns both visible and pocketed documents");
                VerifyFix(terminalQuota.text.Contains(shift.QuotaCents == 0 ?
                    "NONE TONIGHT" : Dollars(shift.QuotaCents)), "computer shows active quota");
                SetScreen(ScreenAt.None);
            }
            Debug.Log("Hotfix 116: rack, document and terminal checks passed.");
        }

        [UnityEditor.MenuItem("Hollow Apothecary/Run Hotfix 118 wall checks in Test Mode")]
        private static void RunWall118Checks()
        {
            var game = UnityEngine.Object.FindFirstObjectByType<ApothecaryPrototype>();
            if (!Application.isPlaying || game == null)
            {
                Debug.LogWarning("Start a Unity play session to check the generated walls.");
                return;
            }
            game.ProbeWalls118();
        }
        private void ProbeWalls118()
        {
            Transform front = room.transform.Find("Gevel continuous plaster");
            Transform west = room.transform.Find("West wall plaster");
            VerifyFix(front!=null && west!=null,"joined structural walls exist");
            var frontBoxes=front.GetComponents<BoxCollider>();
            var westBoxes=west.GetComponents<BoxCollider>();
            bool Covered(BoxCollider[] boxes,Vector3 point)
            {
                foreach(BoxCollider box in boxes)
                {
                    Vector3 delta=box.transform.InverseTransformPoint(room.transform.TransformPoint(point))-box.center;
                    Vector3 half=box.size*.5f;
                    if(Mathf.Abs(delta.x)<half.x && Mathf.Abs(delta.y)<half.y && Mathf.Abs(delta.z)<half.z) return true;
                }
                return false;
            }
            VerifyFix(!Covered(frontBoxes,new Vector3(-.90f,1.10f,FrontWallZ)) &&
                !Covered(frontBoxes,new Vector3(-2.95f,1.80f,FrontWallZ)) &&
                !Covered(frontBoxes,new Vector3(2.10f,1.65f,FrontWallZ)),
                "front door and both windows are cut out");
            for(int i=0;i<80;i++)
            {
                // Sample upper facade along its span, except on cell boundaries.
                float x=-4.66f+i*.11617f;
                VerifyFix(Covered(frontBoxes,new Vector3(x,2.77f,FrontWallZ)),
                    "continuous lintel above front door and windows");
            }
            VerifyFix(!Covered(westBoxes,new Vector3(DisposalWallX,1.12f,DisposalDoorZ)) &&
                !Covered(westBoxes,new Vector3(DisposalWallX,StaffVent.y,StaffVent.z)) &&
                !Covered(westBoxes,new Vector3(DisposalWallX,CustomerVent.y,CustomerVent.z)),
                "processing doorway and both vents are not blocked by plaster");
            VerifyFix(Covered(westBoxes,new Vector3(DisposalWallX,2.89f,DisposalDoorZ)) &&
                Covered(westBoxes,new Vector3(DisposalWallX,1.15f,-2.26f)),
                "continuous processing-room header and adjacent wall");
            VerifyFix(front.GetComponent<MeshFilter>().sharedMesh.vertexCount>0 &&
                west.GetComponent<MeshFilter>().sharedMesh.vertexCount>0,"continuous wall meshes generated");
            Debug.Log("Hotfix 118: joined facade and west wall, apertures and colliders checked.");
        }

        [UnityEditor.MenuItem("Hollow Apothecary/Run Hotfix 120 window checks in Test Mode")]
        private static void RunWindows120Checks()
        {
            Vector3 counter = new Vector3(1f, 0f, -1.5f);
            Vector3 reserve = new Vector3(.86f, 0f, -7f);
            Vector3 processing = new Vector3(-6f, 0f, -3.39f);
            Vector3 doorstep = new Vector3(-.90f, 0f, 4.79f);
            Vector3 street = new Vector3(-.90f, 0f, 5.34f);
            Vector3 alley = GeneratorSite + Vector3.left;
            foreach(Vector3 inside in new[] { counter, reserve, processing, doorstep })
            {
                VerifyFix(InsidePharmacyCombat120(inside), "indoors / doorway classification");
                VerifyFix(!CanStrikeShadow120(inside, alley, true) &&
                    !CanStrikeShadow120(inside, street, false),
                    "outdoor shadow cannot be driven away from any indoor room");
                VerifyFix(CanStrikeShadow120(inside, counter, false),
                    "indoor shadow remains attackable");
            }
            VerifyFix(!InsidePharmacyCombat120(street) && !InsidePharmacyCombat120(alley) &&
                CanStrikeShadow120(street, alley, true), "outdoors can still repel generator sabotage");

            var game = UnityEngine.Object.FindFirstObjectByType<ApothecaryPrototype>();
            if (!Application.isPlaying || game == null || !game.testMode)
            {
                Debug.Log("Hotfix 120: combat envelope checks passed. Start a test night for glass checks.");
                return;
            }
            VerifyFix(game.boardWindows.Count>0, "glass panes generated");
            foreach(var pane in game.boardWindows)
            {
                pane.Shattered = true;
                pane.Glass.GetComponent<Renderer>().enabled = false;
            }
            game.ResetBoardWindows();
            foreach(var pane in game.boardWindows)
            {
                var collider = pane.Glass.GetComponent<Collider>();
                var renderer = pane.Glass.GetComponent<Renderer>();
                VerifyFix(!pane.Shattered && renderer.enabled && collider.enabled,
                    "legacy broken glass repaired");
                for(int attempt=0;attempt<2;attempt++)
                    VerifyFix(game.StopExteriorGlassImpact120(collider) && !pane.Shattered &&
                        renderer.enabled && collider.enabled, "repeated impacts do not break exterior glass");
            }
            Transform leaf=game.staff.Pivot.Find("Continuous staff door leaf");
            Transform paneRoot=game.staff.Pivot.Find("Matglas personeelsdeur");
            VerifyFix(leaf!=null && paneRoot!=null && leaf.parent==paneRoot.parent,
                "one door leaf and its seated pane move on the same hinge");
            bool leafCoversAperture=false;
            foreach(BoxCollider box in leaf.GetComponents<BoxCollider>())
            {
                Vector3 p=new Vector3(-.427f,1.626f,0f)-box.center,half=box.size*.5f;
                if(Mathf.Abs(p.x)<half.x && Mathf.Abs(p.y)<half.y && Mathf.Abs(p.z)<half.z)
                    leafCoversAperture=true;
            }
            VerifyFix(!leafCoversAperture && paneRoot.GetComponent<BoxCollider>().enabled,
                "actual door opening is sealed by glass, not a second wooden surface");
            VerifyFix(paneRoot.GetComponent<MeshFilter>().sharedMesh.vertexCount==8 &&
                game.staff.Pivot.Find("Onderblad personeelsdeur")==null,
                "single two-sided pane and no old overlapping wooden sections");
            Debug.Log("Hotfix 120: outdoor-only shadow combat, old glass repair, repeat impacts and unified staff door checked.");
        }

        private void CheckIndependentHands()
        {
            int opening = shift.ShelfCount(0);
            EquipRevolver();
            ToggleUtilityLight();
            VerifyFix(lampOn && !HasItem && gunHeld, "flashlight does not consume either slot");
            PickShelfPack(0);
            VerifyFix(gunHeld && heldMedicine == ApothecaryShift.Medicines[0] && shift.ShelfCount(0) == opening - 1,
                "right revolver and left pack coexist");
            VerifyFix(lampOn, "medicine can be picked up with flashlight on");
            ToggleUtilityLight();
            VerifyFix(!lampOn && heldMedicine != null, "switch off with medicine in hand");
            ToggleUtilityLight();
            customerDoorUntil = 0f;
            bool wasOpen = frontDoor.Open;
            frontDoor.Locked = false;
            Interact(ActionAt.StreetPanel, FrontDoor);
            VerifyFix(frontDoor.Open != wasOpen && gunHeld && heldMedicine != null, "door toggles with both hands full");
            Interact(ActionAt.StreetPanel, FrontDoor);
            VerifyFix(frontDoor.Open == wasOpen, "door toggles back");
            for (int pass = 0; pass < 2; pass++)
            {
                DropLeftItem();
                int id = floorSerial;
                VerifyFix(gunHeld && lampOn && IsOnFloor(floorItems[id].Model) && floorItems[id].Target.enabled,
                    "live physics pickup while flashlight remains on");
                PickLooseItem(id);
                VerifyFix(gunHeld && heldMedicine != null && shift.ShelfCount(0) == opening - 1 &&
                    !shelfPacks[0,0].activeSelf && !floorItems.ContainsKey(id), "repick does not debit or refill shelf");
            }
            int occupied = System.Array.FindIndex(new[] { shelfPacks[0,0].activeSelf, shelfPacks[0,1].activeSelf }, active => active);
            if (occupied >= 0) Interact(ActionAt.Box, occupied);
            else Interact(ActionAt.StockSlot, 0);
            VerifyFix(shift.ShelfCount(0) == opening && !HasItem && gunHeld, "interacting with the row returns exactly one pack");
            LookFromTestSpot(new Vector3(.10f, .012f, -6.06f), AmmoSite);
            int fuel = shift.Supply.ReserveCans;
            int slot = System.Array.FindIndex(fuelCans, can => can.activeSelf);
            TakeFuelCan(slot);
            VerifyFix(carryingFuel && gunHeld && shift.Supply.ReserveCans == fuel - 1, "can is withdrawn on pickup");
            DropLeftItem();
            PickLooseItem(floorSerial);
            VerifyFix(carryingFuel && !fuelCans[slot].activeSelf && shift.Supply.ReserveCans == fuel - 1,
                "dropped fuel can cannot respawn on its shelf");
            DropLeftItem();
            LookFromTestSpot(TestCounter, VisitorAtDesk + Vector3.up * 1.6f);
            VerifyFix(gunHeld && lampOn && !HasItem, "flashlight and revolver");
            int looseCount = floorItems.Count;
            DropLeftItem();
            VerifyFix(lampOn && floorItems.Count == looseCount, "flashlight cannot be dropped");
            DropRightItem();
            VerifyFix(lampOn && !revolverStored.activeSelf && gunHeld && floorItems.Count == looseCount,
                "the revolver cannot be dropped");
            EquipRevolver();
            VerifyFix(!gunHeld && revolverStored.activeSelf, "rack interaction returns revolver");
            EquipRevolver();
            VerifyFix(gunHeld && !revolverStored.activeSelf, "revolver can be taken from its rack again");
            ToggleUtilityLight();
            StowRevolver();
        }

        private void CheckGenericInventory()
        {
            DropAllUtility();
            if (gunHeld) StowRevolver();
            SelectInventory(false);
            int opening = shift.ShelfCount(0);
            PickShelfPack(0);
            VerifyFix(heldMedicine != null && selectedSlot == 0, "first slot holds medicine");
            TakeMop();
            VerifyFix(mopHeld && selectedSlot == 1 && pockets[0].Medicine != null, "second slot accepts mop while first holds medicine");
            SelectInventory(false);
            VerifyFix(heldMedicine != null && !mopHeld && !mopStand.activeSelf, "only active item visible");
            RefillSlot(0);
            VerifyFix(shift.ShelfCount(0) == opening && !HasItem && pockets[1].Mop, "returning a medicine preserves other slot");
            SelectInventory(true);
            VerifyFix(mopHeld && mopStand.activeSelf, "mop restored from second slot");
            ClearHand();
        }

        [UnityEditor.MenuItem("Hollow Apothecary/Run Hotfix 91 checks in Test Mode")]
        private static void RunNight91Checks()
        {
            var game = UnityEngine.Object.FindFirstObjectByType<ApothecaryPrototype>();
            if (!Application.isPlaying || game == null || !game.testMode || game.screen != ScreenAt.None)
            {
                Debug.LogWarning("Run during a separate test night with the F8 panel closed.");
                return;
            }
            int night = game.shift.Stage;
            try { game.ProbeNight91(); }
            finally { game.StartTestNight(night); }
        }

        private void ProbeNight91()
        {
            int[] lo={1,1,2,2,3,3,4}, hi={2,3,4,5,6,7,8};
            for (int night=0;night<7;night++)
            for (int seed=0;seed<64;seed++)
            {
                var data = new ApothecaryShift(night,seed).CaptureShift();
                int intruders=System.Array.FindAll(data.visits,v=>v.kind!=(int)VisitorKind.Human).Length;
                VerifyFix(intruders>=lo[night] && intruders<=hi[night],"visitor count for night "+(night+1));
                if (night==0) VerifyFix(data.visits[0].appearance==0 && data.visits[1].appearance==7 &&
                    data.visits[2].appearance==3,"guided visits");
            }
            StartTestNight(2);
            shift.Supply.Restore(0,0,false);
            RefreshFuelCans();
            SetMains(false);
            AnswerPhone();
            VerifyFix(callAnswered && !mainsOn,"phone without mains");
            OpenPhysicalTerminal();
            VerifyFix(terminalTab==SupplyTab && terminalDisplay.gameObject.activeInHierarchy && !terminalTyping,"backup terminal");
            HandleSupplyClick(SupplyFuelButton.center);
            VerifyFix(shift.Supply.ReserveCans==1 && shift.FuelAccount==FuelPrice && !NeedsFuelDelivery,"immediate emergency can");
            var restored=ApothecaryShift.RestoreShift(shift.CaptureShift());
            VerifyFix(restored.FuelAccount==FuelPrice && restored.Supply.ReserveCans==1,"saved fuel account");
            restored.SetQuotaFunds(restored.QuotaCents+1000,0);
            VerifyFix(restored.QuotaMet && restored.FuelPaid==1000 && restored.QuotaCarryOutCents==0,"partial fuel repayment");
            restored.SetQuotaFunds(restored.QuotaCents+5000,1000);
            VerifyFix(restored.FuelPaid==FuelPrice && restored.QuotaCarryOutCents==1500,"carry after fuel and orders");
            shift.Supply.TakeCan();
            orderFuel=1;
            HandleSupplyClick(SupplyFuelButton.center);
            VerifyFix(orderFuel==0 && shift.Supply.ReserveCans==1 && shift.FuelAccount==FuelPrice,"no double billing");
            SetScreen(ScreenAt.None);
            Debug.Log("Hotfix 91 checks passed.");
        }

        private void ProbeFixes()
        {
            // Use an isolated test night. Synthetic times exercise event boundaries without waiting minutes.
            StartTestNight(3);
            try
            {
                WarnOfTentacle(Time.time,true);
                VerifyFix(creatureWarningAt < 0 && !tentacleActive,"empty room suppresses the warning");
                TestCustomer(0);
                VerifyFix(VisitorReachable && visitor.activeInHierarchy,"test customer reached the desk");
                foreach (bool customer in new[] {true,false})
                {
                    WarnOfTentacle(Time.time,customer);
                    VerifyFix(ventVisit == shift.Current && creatureWarningAt >= 0,"warning binds to live visit");
                    VerifyFix(Vector3.Distance(ActiveRail.Sample(VentRouteLength),VentAmbush)<.001f,"vent route reaches ambush");
                    BeginTentacle(Time.time);
                    UpdateTentacleAttack(creatureAt+2.0f);
                    VerifyFix(creatureRoot.activeSelf && creatureLength>0 && creatureLength<VentRouteLength,"creep precedes strike");
                    visitorArrived=false;
                    UpdateNightHorror();
                    VerifyFix(!tentacleActive && creatureRetreatAt>=0 && nextCreatureAt-Time.time>=47.9f && nextCreatureAt-Time.time<=86.1f,"departed customer cancels attack");
                    ResetNightHorror();
                    visitorArrived=true;
                }

                CheckIndependentHands();
                CheckGenericInventory();
                ClearHand();
                ToggleUtilityLight();
                if (visitCard != null)
                {
                    Vector3 home = visitCard.transform.position;
                    PickVisitCard();
                    VerifyFix(holdingCard && lampOn, "ID can be inspected with flashlight on");
                    DropLeftItem();
                    VerifyFix(!holdingCard && lampOn && visitCardTarget.enabled && !IsOnFloor(visitCard) &&
                        Vector3.Distance(visitCard.transform.position, home) < .001f, "ID returns to its counter position");
                }
                if (sheets[VisitSheetSlot] != null)
                {
                    var sheet = sheets[VisitSheetSlot];
                    PickSheet(VisitSheetSlot);
                    VerifyFix(heldSheet == sheet && lampOn, "prescription can be inspected with flashlight on");
                    DropLeftItem();
                    VerifyFix(heldSheet == null && lampOn && sheet.Target.enabled && !IsOnFloor(sheet.Root) &&
                        Vector3.Distance(sheet.Root.transform.localPosition, sheet.DeskPosition) < .001f, "prescription returns to desk");
                }
                for(int pass=0;pass<2;pass++)
                {
                    TakeMop();
                    VerifyFix(handItem==mopStand && mopStand.transform.IsChildOf(playerGrip.transform) && !mopPickup.enabled,"held mop socket");
                    Vector3 pixel=roomCamera.WorldToViewportPoint(mopStand.transform.TransformPoint(Vector3.up*.086f));
                    VerifyFix(pixel.z>roomCamera.nearClipPlane && pixel.x>0 && pixel.x<1 && pixel.y>0 && pixel.y<1,"mop head is in frame");
                    DropLeftItem();
                    VerifyFix(!mopHeld && lampOn && mopPickup.enabled && IsOnFloor(mopStand), "physical mop can be picked up again");
                }
                var previewVisitors = ApothecaryShift.StandardVisitors();
                for (int i = 0; i < previewVisitors.Length; i++)
                {
                    TestCustomer(0, previewVisitors[i]);
                    var replacement96 = library96[Roster96[i]];
                    VerifyFix(currentLookIndex == i && replacement96 != null && actor96 != null &&
                        actor96.enabled && actor96.sharedMesh == replacement96.mesh &&
                        actor96.bones.Length == actor96.sharedMesh.bindposes.Length &&
                        actor96.sharedMesh.blendShapeCount == 3 && !wardrobeRenderer.enabled,
                        "MPFB body and facial controls for " + GroomNames[i]);
                    foreach (var mat96 in actor96.sharedMaterials)
                        VerifyFix(mat96 != null && mat96.shader.isSupported && mat96.mainTexture != null,
                            "MPFB textures for " + GroomNames[i]);
                    CaptureIdPhoto((i + 1) % previewVisitors.Length);
                    VerifyFix(currentLookIndex == i && actor96.sharedMesh == replacement96.mesh &&
                        actor96.enabled, "restored live model after mismatched ID");
                    BeginDialogue(previewVisitors[i]);
                    nextLetterAt = nextVoiceAt = Time.time - 1f;
                    UpdateCustomerSpeech();
                    VerifyFix(revealed > 0 && voicePulseAt == Time.time, "typed speech and jaw pulse");
                    StartOrEndExam(Exam.Hearing);
                    VerifyFix(customerLine == null && !dialogueVoice.isPlaying, "quiet hearing test");
                    SetScreen(ScreenAt.None);
                    ResetExam();
                }
                AnimateMouth(1f,0f,false);
                VerifyFix(mouthMesh.subMeshCount==5 && mouthMesh.vertexCount==MouthSides*CavityRings,"continuous mouth cavity");
                VerifyFix(tongue.gameObject.activeSelf && !float.IsNaN(tongue.localPosition.z),"tongue pose");
                Vector3 watching = new Vector3(-1.85f,0f,2.4f);
                Vector3 subject = new Vector3(.25f,0f,2.4f);
                LookFromTestSpot(watching, subject+Vector3.up*1.63f);
                Physics.SyncTransforms();
                VerifyFix(StalkerVisible(subject),"unobstructed shape in camera view");
                LookFromTestSpot(watching, watching+Vector3.left*2f+Vector3.up*1.63f);
                VerifyFix(!StalkerVisible(subject),"shape behind the camera");
                VerifyFix(!CanTraverse(watching, new Vector3(-5.2f,0f,2.4f)),"west wall blocks escape");
                VerifyFix(shadowImpactLight.shadows == LightShadows.None &&
                    examinationLamp.shadows == LightShadows.Soft,"fill and flashlight shadow roles");
                VerifyFix(ApothecaryShift.Medicines[3].Name == "Hushbell" &&
                    ApothecaryShift.Medicines[7].Name == "Stillstep","directory names");
                int damage=shift.Damage;
                TestShadowPounce();
                AnimateShadowLeap(shadowLeapAt+ShadowContact+.01f);
                VerifyFix(shadowStingPlayed && shadowImpactPlayed,"sting and impact reached");
                AnimateShadowLeap(shadowLeapAt+ShadowWake+.02f);
                VerifyFix(wokeOutside && Vector3.Distance(controller.transform.position,ArrivalFeet)<.01f,"outdoor wake");
                AnimateShadowLeap(shadowLeapAt+ShadowLeapLength+.01f);
                VerifyFix(!ShadowAttackActive && shift.Damage==damage,"test recovery preserves damage");
                Debug.Log("Hollow Apothecary 0.16.6 gameplay checks passed.");
            }
            finally
            {
                StartTestNight(3);
            }
        }
#endif
    }
}
