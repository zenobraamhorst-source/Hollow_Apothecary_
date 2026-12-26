using System;
using System.Globalization;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Color Ink = new Color32(13, 20, 21, 255);
        private static readonly Color PanelInk = new Color32(26, 38, 36, 255);
        private static readonly Color Edge = new Color32(56, 76, 71, 255);
        private static readonly Color Cream = new Color32(238, 228, 201, 255);
        private static readonly Color Muted = new Color32(166, 182, 166, 255);
        private static readonly Color Mint = new Color32(177, 224, 177, 255);
        private static readonly Color Amber = new Color32(238, 190, 118, 255);
        private static readonly Color Dusk = new Color32(9, 15, 16, 183);

        private GUIStyle textStyle, buttonStyle;

        private Vector2 auditScroll;

        private void OnGUI()
        {
            if (shift == null) return;
            // Test Tools own their frame: no HUD, damage vignette or blackout passes on top.
            if (screen==ScreenAt.TestTools)
            {
                PrepareStyles();
                float testScale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                Matrix4x4 testMatrix=GUI.matrix;
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*testScale)*.5f,
                    (Screen.height-720*testScale)*.5f,0),Quaternion.identity,new Vector3(testScale,testScale,1));
                DrawTestTools();
                GUI.matrix=testMatrix;
                return;
            }
            if(Falling111){DeathScreen111();return;}
            if(pause100)
            {
                PrepareStyles();
                float factor=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                var prior=GUI.matrix;
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*factor)*.5f,(Screen.height-720*factor)*.5f,0),Quaternion.identity,Vector3.one*factor);
                DrawRetroPause();
                GUI.matrix=prior;
                return;
            }
            if (StoryOverlay93()) return;
            if (Breach73) { DrawLoss73(); return; }
            if (ShadowAttackActive)
            {
                DrawShadowAttack();
                DrawDamageEdges();
                return;
            }
            PrepareStyles();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Vector2 offset = new Vector2((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2);
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1));
            switch (screen)
            {
                case ScreenAt.Dialogue: break; // DialogueHUD owns the overlay.
                case ScreenAt.Computer: break;
                case ScreenAt.Pause: DrawPause(); break;
                case ScreenAt.TestSetup: DrawTestSetup(); break;
                case ScreenAt.Departure: break; // Legacy screen; departure now starts directly.
                case ScreenAt.Results: DrawDepartureResults(); break;
                case ScreenAt.Fax: DrawNightReport(true); break;
                case ScreenAt.Title:
                case ScreenAt.Options:
                case ScreenAt.Credits:
                case ScreenAt.Drive: DrawTitle(); break;
                default: DrawWorldHud(); break;
            }
            if (screen == ScreenAt.Computer || screen == ScreenAt.Dialogue)
                DrawPhoneCaption113();
            if (screen == ScreenAt.None && shift.Mode != TurnMode.Finished)
                DrawHandInventory(scale, offset);
            else if (!OnTitle && screen != ScreenAt.Pause && shift.Mode != TurnMode.Finished)
            {
                float right = (Screen.width - offset.x) / scale - 16f;
                float bottom = (Screen.height - offset.y) / scale - 12f;
                // Stay independent of the dialogue Canvas. On narrow screens or with
                // a long amount, move above the panel instead of covering its buttons.
                if (screen == ScreenAt.Dialogue)
                {
                    textStyle.fontSize = 18;
                    textStyle.fontStyle = FontStyle.Bold;
                    float needed = textStyle.CalcSize(new GUIContent("Earned  " + Dollars(shift.SalesCents + shift.BonusCents))).x + 8f;
                    if (Mathf.Max(needed,174f) > Screen.width / scale * .12f - 24f)
                        bottom = (Screen.height * .725f - offset.y) / scale - 8f;
                }
                DrawEarnedAmount(new Rect(right - 280f, bottom - 28f, 280f, 28f));
            }
            if (testMode && !OnTitle && screen != ScreenAt.TestTools && screen != ScreenAt.Pause && screen != ScreenAt.Results)
                Caption(new Rect(1040, 60, 214, 27), "TEST TOOLS [F8]", 14, Amber, TextAnchor.MiddleRight);
            GUI.matrix = original;
            if (screen != ScreenAt.Pause && screen != ScreenAt.Results) DrawDamageEdges();
            // Blackout is the final full-screen layer, including the inventory and test label.
            float blackout = BloodBlackoutAlpha;
            if (blackout > 0f)
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, blackout));
        }

        private void DrawWorldHud()
        {

            bool targeted = TryTarget(out var target);
            bool documentHeld = holdingCard || heldSheet != null;
            bool documentUse = targeted && (target.Action == ActionAt.Computer ||
                target.Action == ActionAt.PaperLamp && heldSheet != null && mainsOn);
            bool showTarget = !rollingTank && targeted && TargetHasLight(target.Action) &&
                (!documentHeld || documentUse);
            Color reticle = showTarget ? Cream : new Color(1, 1, 1, .37f);
            Fill(new Rect(638, 358, 4, 4), reticle);
            if (showTarget)
            {
                string prompt = TargetPrompt(target.Action, target.Index);
                if (prompt.Length > 0)
                {
                    Caption(new Rect(392, 518, 496, 31), prompt, 16, Cream, TextAnchor.MiddleCenter);
                }
            }

            if (!DrawPhoneCaption113() && subtitle != "" && Time.time < subtitleUntil)
                Caption(new Rect(269, 552, 742, 58), CustomerCaption(subtitle), 18, Cream, TextAnchor.MiddleCenter);

            Label(26, 20, 420, 28, "SHIFT " + session + "     /     CARRIED IN  " + Dollars(shift.QuotaCarryInCents), 15, Cream, true);
            if(!CollectionActive) DrawCurrentGoal();
            DrawCollectionHud();
            if (holdingCard)
                Caption(new Rect(390, 651, 500, 35), "[E] Put back ID   /   [Hold RMB + move] Rotate", 14, Cream, TextAnchor.MiddleCenter);
            else if (heldSheet != null)
                Caption(new Rect(390, 651, 500, 35), "[E] Put back document   /   [T] Flip   /   [Hold RMB + move] Tilt", 14, Cream, TextAnchor.MiddleCenter);
            else if (ActiveGun || ActiveBat)
                Caption(new Rect(390, 651, 500, 35), "[E at weapon rack] Hang up weapon", 14, Cream, TextAnchor.MiddleCenter);
            if (VisitorReachable && AtCounter())
            {
                Label(26, 659, 348, 32, "[C] " + (shift.Suspicious ? "Flagged ✓" : "Flag customer"),
                    14, shift.Suspicious ? Amber : Cream);
                string prompt = ExamPrompt();
                if (prompt != null) Label(26, 633, 489, 26, prompt, 14, Cream);
                if (examRunning && heldSheet == null)
                    Label(26, 607, 489, 26, ExamControlHint(), 14, Cream);
            }
            if (!showControls && shift.Stage != 0 && Time.time < firstTipsUntil)
                Caption(new Rect(26, 87, 420, 26), "E interact    ·    F1 controls", 13, Muted, TextAnchor.MiddleLeft);
            if (showControls)
            {
                Surface(new Rect(24, 95, 370, 165), new Color32(15, 20, 19, 221), Edge);
                Label(38, 104, 342, 23, "WASD  Move  ·  Shift  Run  ·  Mouse  Look", 15, Cream);
                Label(38, 128, 342, 23, "E  Use / return document  ·  Click  Use / Fire", 14, Cream);
                Label(38, 152, 342, 23, "F  Flashlight    ·    F1  Controls", 14, Cream);
                Label(38, 176, 342, 23, "Q  Examine    ·    V  Open mouth", 14, Cream);
                Label(38, 200, 342, 23, "R  Set item down  ·  RMB  Zoom", 14, Cream);
                Label(38, 224, 342, 23, "E at rack  Return weapon", 14, Cream);
            }
            if (lampOn)
                Label(1040, 24, 214, 27, "Flashlight on", 13, Cream, false, TextAnchor.MiddleRight);
        }

        private bool DrawPhoneCaption113()
        {
            string line = PhoneCaption113();
            if (line == null) return false;
            Surface(new Rect(241, 545, 710, 101), Dusk, Edge);
            Label(263, 550, 666, 23, "THE OWNER · TELEPHONE", 13, Amber, true);
            Caption(new Rect(263, 575, 666, 61), line, 19, Cream, TextAnchor.MiddleCenter);
            return true;
        }

        private Texture2D inventoryAtlas;
        private bool inventoryAtlasLoaded;

        private void DrawHandInventory(float scale, Vector2 offset)
        {
            // Anchor to the real screen edge, including ultrawide and non-16:9 displays.
            float right = (Screen.width - offset.x) / scale - 24f;
            float bottom = (Screen.height - offset.y) / scale - 49f;
            const float size = 94f, gap = 9f;
            Rect rightSlot = new Rect(right - size, bottom - size, size, size);
            Rect leftSlot = new Rect(right - 2f * size - gap, bottom - size, size, size);
            Rect hp=new Rect(leftSlot.x,bottom+7f,right-leftSlot.x,20f);
            Fill(hp,new Color32(21,8,10,246));
            Fill(new Rect(hp.x+2,hp.y+2,(hp.width-4)*clerkHP/ClerkMaxHP,16),new Color32(170,30,35,255));
            Caption(hp,clerkHP+" / "+ClerkMaxHP+" HP",13,Color.white,TextAnchor.MiddleCenter);
            DrawEarnedAmount(new Rect(right - 280f, leftSlot.y - 32f, 280f, 28f));
            if (!inventoryAtlasLoaded)
            {
                inventoryAtlas = Resources.Load<Texture2D>("HUD/HandItems");
                inventoryAtlasLoaded = true;
            }
            for (int i=0;i<2;i++)
            {
                int icon=-1, medicine=-1; string name="", count="";
                var p=i==selectedSlot ? new PocketItem { Medicine=heldMedicine, Shelf=shelfInHand, Fuel=carryingFuel, Mop=mopHeld, Carton=carriedCarton, ReserveCarton=reserveCartonInHand, Sheet=heldSheet, Card=holdingCard?visitCard:null, Reserve=reserveStack.ToArray() } : pockets[i];
                if (gunHeld && revolverSlot==i) { icon=0; name="Revolver"; count=ammo.ToString(); }
                else if (batHeld && batSlot==i) { name="Bat"; }
                else if (i==selectedSlot && carriedBody>=0) { icon=6; name="Body"; }
                else if(p.Medicine!=null) { medicine=p.Shelf; name=p.Medicine.Code; }
                else if(p.Fuel) { icon=1; name="Fuel can"; }
                else if(p.Mop) { icon=2; name="Mop"; }
                else if(p.Carton>=0) { icon=5; name=ApothecaryShift.Medicines[p.Carton].Code; count=delivery[p.Carton].ToString(); }
                else if(p.ReserveCarton>=0) { icon=5; name=ApothecaryShift.Medicines[p.ReserveCarton].Code; count=shift.ReserveCount(p.ReserveCarton).ToString(); }
                else if(p.Sheet!=null) { icon=3; name="Prescription"; }
                else if(p.Card!=null) { icon=4; name="ID card"; }
                else if(p.Reserve!=null && p.Reserve.Length>0) { medicine=p.Reserve[p.Reserve.Length-1]; name="Reserve"; count=p.Reserve.Length.ToString(); }
                DrawHandSlot(i==0?leftSlot:rightSlot, (i+1).ToString(), name, icon, medicine, count, i==selectedSlot);
            }
        }

        private void DrawEarnedAmount(Rect area)
        {
            string funds = "Balance  " + Dollars(SupplyBudget);
            Label(area.x+1,area.y-22,area.width,24,funds,16,Color.black,true,TextAnchor.MiddleRight);
            Label(area.x,area.y-23,area.width,24,funds,16,Mint,true,TextAnchor.MiddleRight);
            string amount = "Earned  " + Dollars(shift.SalesCents + shift.BonusCents);
            Label(area.x + 1f, area.y + 1.5f, area.width, area.height, amount,
                18, new Color(0, 0, 0, .85f), true, TextAnchor.MiddleRight);
            Label(area.x, area.y, area.width, area.height, amount,
                18, Color.white, true, TextAnchor.MiddleRight);
        }

        private void DrawHandSlot(Rect r, string key, string name, int icon, int medicine, string count, bool selected)
        {
            Fill(r, new Color(0,0,0,.92f));
            Color border = new Color(1f, 1f, 1f, selected ? 1f : .38f);
            if (selected) Fill(new Rect(r.x+2,r.y+2,r.width-4,2), Color.white);
            Fill(new Rect(r.x, r.y, r.width, 1), border);
            Fill(new Rect(r.x, r.yMax - 1, r.width, 1), border);
            Fill(new Rect(r.x, r.y, 1, r.height), border);
            Fill(new Rect(r.xMax - 1, r.y, 1, r.height), border);
            Label(r.x + 5, r.y + 2, 20, 17, key, 12, Color.white, true);
            if (count.Length > 0)
                Label(r.xMax - 32, r.y + 2, 26, 17, count, 12, Color.white, true, TextAnchor.MiddleRight);
            if (name.Length == 0) return;
            Rect art = new Rect(r.x + 17, r.y + 19, r.width - 34, r.height - 42);
            Color old = GUI.color;
            GUI.color = Color.white;
            if (medicine >= 0 && medicine < medicinePrint.Length && medicinePrint[medicine] != null && medicinePrint[medicine].mainTexture != null)
                GUI.DrawTexture(art, medicinePrint[medicine].mainTexture, ScaleMode.ScaleToFit, true);
            else if (icon >= 0 && inventoryAtlas != null)
                GUI.DrawTextureWithTexCoords(art, inventoryAtlas, new Rect(icon / 8f, 0, 1f / 8f, 1f), true);
            GUI.color = old;
            Label(r.x + 3, r.yMax - 20, r.width - 6, 18, name, 12, Color.white, false, TextAnchor.MiddleCenter);
        }

        private string TargetPrompt(ActionAt action, int index)
        {
            switch (action)
            {
                case ActionAt.Computer: return OnBackup ? "[E] Emergency power / Supplies" : "[E] Use computer";
                case ActionAt.FuelCan: return "[E] Take fuel can · " + shift.Supply.ReserveCans + " in reserve";
                case ActionAt.Car:
                    if (shift.Mode != TurnMode.Closing) return "Your car";
                    if (ClosingChaseActive137) return "Car is locked";
                    return ExitDoorClosed ? "[E] Get in and drive home" : "Close the front door first";
                case ActionAt.OutsideKey:
                    Closure keyedDoor = index == 0 ? frontDoor : staff;
                    return keyedDoor.Shut ? keyedDoor.Locked ? "[E] Unlock with key" : "[E] Lock with key" : "Close the door first";
                case ActionAt.Generator: return GeneratorPrompt();
                case ActionAt.Phone: return !callAnswered && shift.Mode == TurnMode.Arrival ? "[E] Answer phone" : "Counter telephone";
                case ActionAt.ShopSwitch: return shopSwitch ? "[E] Turn off lights" : "[E] Turn on lights";
                case ActionAt.Charge: return stagedMedicine == null ? "Cash register" : "[E] Charge " + Dollars(stagedMedicine.PriceCents);
                case ActionAt.Fax: return faxPrinted ? "[E] Read end of shift fax" : "[E] Print end of shift fax";
                case ActionAt.LooseItem: return LoosePrompt(index);
                case ActionAt.Bat: return HasLooseKind(LooseKind.Bat) ? "Empty bat rack" : batHeld ? "[E] Hang up bat" : "[E] Take bat";
                case ActionAt.Revolver: if (HasLooseKind(LooseKind.Revolver)) return "Empty holster"; return gunHeld ? "[E] Put revolver in holster" : "[E] Take revolver";
                case ActionAt.Body: return "[E] Lift body";
                case ActionAt.Pit: return TankLocked ? "Processor - tank disconnected or full" : carriedBody >= 0 ? (MainsOff || !shopSwitch ? "Processor - no power" : "[E] Dispose of body") : "Body processor";
                case ActionAt.DisposalDoor: return disposalDoorOpen ? "[E] Close processing room" : "[E] Open processing room";
                case ActionAt.Delivery: return DeliveryPrompt(index);
                case ActionAt.AmmoDelivery: return AmmoStoragePrompt();
                case ActionAt.ReserveDelivery: return ReserveDeliveryPrompt(index);
                case ActionAt.Mop: return mopHeld ? "Mop stand" : "[E] Take mop";
                case ActionAt.BloodStain: return mopHeld ? "[E] Mop up blood" : "Blood on the floor";
                case ActionAt.CounterBell: return "[E] Ring counter bell";
                case ActionAt.Paper: return index == VisitSheetSlot ? "[E] Pick up prescription"
                    : "[E] Pick up paper";
                case ActionAt.IdentityCard: return "[E] Pick up identity card";
                case ActionAt.StockDoor: return stockroomDoorOpen ? "[E] Close stockroom door" : "[E] Open stockroom door";
                case ActionAt.StockSupply:
                    int medicine=index/ApothecaryShift.ReserveCapacity;
                    return HoldingStockCarton ? "Choose a free shelf space" : "[E] Lift carton · "+ApothecaryShift.Medicines[medicine].Code+" · "+shift.ReserveCount(medicine)+" packs";
                case ActionAt.CartonBay: return HoldingStockCarton ? "[E] Place whole carton here" : "Empty shelf space";
                case ActionAt.StockSlot:
                    return ShelfPrompt(index, false);
                case ActionAt.PaperLamp:
                    if (MainsOff && litSheet == null) return "Desk lamp · no power";
                    return heldSheet != null && mainsOn ? "[E] Place document at lamp" : litSheet != null ? "[E] Pick up sheet" : "[E] Use desk lamp";
                case ActionAt.Box:
                    return ShelfPrompt(index / ApothecaryShift.ShelfCapacity, true);
                case ActionAt.Face: return CanExamine ? "[E] Talk" : "";
                case ActionAt.Hands:
                    if (stagedMedicine != null && (!SlotOccupied(selectedSlot) || !SlotOccupied(1-selectedSlot)) && AtCounter()) return "[E] Pick up " + stagedMedicine.Code;
                    if (!CanExamine) return "";
                    if (heldMedicine != null) return "[E] Put " + heldMedicine.Name + " on the table";
                    return HasItem ? "" : "[E] Talk";
                case ActionAt.StaffKey: return "[E] Take staff key";
                case ActionAt.StaffDoor:
                    if (staff.Open) return "[E] Close staff door";
                    if (staff.Locked && !InBooth && !hasStaffKey) return "Staff door · key required";
                    if (staff.Locked && InBooth) return "Staff door · bolted";
                    return "[E] Open staff door";
                case ActionAt.StaffBolt: return InBooth ? LockPrompt(staff, "staff door") : "";
                case ActionAt.StreetPanel:
                    Closure closure = frontDoor;
                    return closure.Locked ? "Front door · locked" :
                        ((closure.Open || Time.time < customerDoorUntil) ? "[E] Close " : "[E] Open ") + "front door";
                case ActionAt.StreetLatch:
                    return LockPrompt(frontDoor, "front door");
                default: return "";
            }
        }

        private string ShelfPrompt(int index, bool onPack)
        {
            Medicine item = ApothecaryShift.Medicines[index];
            int count = shift.ShelfCount(index);
            if (heldMedicine != null)
                return shelfInHand != index ? item.Code + " · wrong row" : count >= ApothecaryShift.ShelfCapacity
                    ? item.Code + " · row full" : "[E] Return " + item.Code + " to its row";
            if (HoldingStockCarton) return CartonShelfPrompt(index);
            if (HoldingReserve) return reserveStack.Contains(index) && count < ApothecaryShift.ShelfCapacity
                ? "[E] Refill " + item.Code : item.Code + " · " + count + " / " + ApothecaryShift.ShelfCapacity;
            return count > 0 && (onPack || shelfInHand != index)
                ? (onPack ? "[E] " : "") + item.Code + " · " + item.Name + " · " + count + " left"
                : item.Code + " · empty";
        }

        private static string LockPrompt(Closure closure, string target)
        {
            if (!closure.Shut) return target + " · close first";
            return closure.Locked ? "Locked  ·  [E] Unlock " + target : "Unlocked  ·  [E] Lock " + target;
        }

        private static bool MatchesQuery(string entered, string searchable)
        {
            string[] tokens = entered.Split(new[] { ' ', ',', '/', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
                if (searchable.IndexOf(token, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return tokens.Length > 0;
        }

        private static string RatingText(int rating) => (rating / 10m).ToString("0.0", CultureInfo.InvariantCulture);

        private void DrawPause() => DrawRetroPause();

        private void DrawNightReport(bool atMachine)
        {
            Backdrop();
            Surface(new Rect(335, 128, 610, 466), Ink, Edge);
            Label(371, 151, 538, 48, "End of shift fax", 30, Cream, true);
            Label(371, 203, 538, 30, "Sales: " + Dollars(shift.SalesCents), 21, Cream);
            Label(371, 237, 538, 30, "Imitators supplied: " + shift.IntrudersSupplied +
                "   /   Fine: -" + Dollars(shift.IntruderPenaltyTotalCents), 19, shift.IntrudersSupplied>0?Amber:Cream);
            Label(371, 271, 538, 30, "Earned after penalties: " + Dollars(shift.TakingsCents), 21, Cream);
            Label(371, 305, 538, 30, "Carried in: " + Dollars(shift.QuotaCarryInCents), 21, Cream);
            Label(371, 339, 538, 30, "Supply orders: -" + Dollars(shift.QuotaSpendingCents), 21, Cream);
            Label(371, 373, 538, 30, "Quota: " + (shift.QuotaCents==0?"None":Dollars(shift.QuotaCents)), 21, Cream);
            Label(371, 407, 538, 30, shift.QuotaMet?"QUOTA MET":"QUOTA NOT MET", 23, shift.QuotaMet?Mint:Amber, true);
            Label(371, 441, 538, 30, "Surplus: " + Dollars(shift.QuotaCarryOutCents), 21, Cream);
            if (Button(new Rect(371, 515, 538, 46), "Put the fax down", true)) SetScreen(ScreenAt.None);
        }

        private static string Dollars(int cents) =>
            (cents < 0 ? "-$" : "$") + (Math.Abs(cents) / 100m).ToString("0.00", CultureInfo.InvariantCulture);

        private void PrepareStyles()
        {
            if (textStyle != null) return;
            textStyle = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = true };
            buttonStyle = new GUIStyle(GUIStyle.none);
            buttonStyle.alignment = TextAnchor.MiddleCenter;
            buttonStyle.fontSize = 15;
            buttonStyle.padding = new RectOffset(10, 10, 5, 5);
            buttonStyle.normal.textColor = Cream;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Mint;
            buttonStyle.focused.textColor = Cream;
        }

        private void Label(float x, float y, float width, float height, string text, int size, Color color,
            bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            textStyle.fontSize = size;
            textStyle.hover.textColor = textStyle.active.textColor = textStyle.focused.textColor = textStyle.normal.textColor = color;
            textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            textStyle.alignment = align;
            GUI.Label(new Rect(x, y, width, height), text, textStyle);
        }

        private bool Button(Rect bounds, string caption, bool selected = false)
        {
            bool hover = bounds.Contains(Event.current.mousePosition);
            Surface(bounds, hover ? new Color32(43, 57, 50, 255) : PanelInk, selected ? Mint : Edge);
            return GUI.Button(bounds, caption, buttonStyle);
        }

        private static void Backdrop() => Fill(new Rect(-4000, -4000, 9280, 8720), Dusk);

        private static void Surface(Rect rect, Color color, Color border)
        {
            Fill(rect, border);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), color);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
