using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int SupplyTab = 3;
        private const int AmmunitionPerBox = 3, AmmunitionPrice = 4500, FuelPrice = 2500;
        // Affordable wholesale tiers for a carton of five packs (all values in cents).
        // Keep supply spending manageable rather than scaling at a fixed retail margin.
        private static int CartonPrice(int index)
        {
            int retail = ApothecaryShift.Medicines[index].PriceCents;
            if (retail <= 800) return 1000;
            if (retail <= 1500) return 1500;
            if (retail <= 2500) return 2500;
            return 3500;
        }
        private const int SupplyRowsOnScreen = 7;

        private int supplySpending, deliveredAmmo, openingDeliveredAmmo;
        private GameObject ammunitionDeliveryBox;
        private TextMesh ammunitionDeliveryLabel, supplyFuelLabel, supplyAmmoLabel;
        private readonly TextMesh[] orderCartonLabels = new TextMesh[SupplyRowsOnScreen];
        private readonly MeshRenderer[] orderCartonPanels = new MeshRenderer[SupplyRowsOnScreen];
        private MeshRenderer supplyFuelPanel, supplyAmmoPanel;
        private static readonly Rect SupplyFuelButton = new Rect(17, 114, 408, 43);
        private static readonly Rect SupplyAmmoButton = new Rect(435, 114, 429, 43);

        // The carried balance remains available for supplies, but spent funds no longer count toward quota.
        private int SupplyBudget => Mathf.Max(0, shift.QuotaCarryInCents + Mathf.Max(0, shift.TakingsCents - shift.QuotaCents) - supplySpending - shift.FuelAccount);
        private bool CanOrderSupplies => screen == ScreenAt.Computer &&
            shift.Mode != TurnMode.Finished && (testMode || !shift.FinalNight);

        private void BuildSupplyScreen()
        {
            supplyFuelPanel = PanelOnCrt("Fuel order", SupplyFuelButton, terminalBox, .0019f);
            supplyAmmoPanel = PanelOnCrt("Ammunition order", SupplyAmmoButton, terminalBox, .0019f);
            supplyFuelLabel = PlaceCrtText(30, 135f, "", 18, CrtBright);
            supplyAmmoLabel = PlaceCrtText(448, 135f, "", 18, CrtBright);
            for (int row = 0; row < SupplyRowsOnScreen; row++)
            {
                Rect button = CartonOrderButton(row);
                orderCartonPanels[row] = PanelOnCrt("Carton order", button, terminalBox, .0019f);
                orderCartonLabels[row] = PlaceCrtText(button.x + 8, button.center.y, "", 15, CrtBright);
            }
        }

        private static Rect CartonOrderButton(int row) => new Rect(640, 199 + 25 * row, 222, 22);

        private void RefreshSupplyControls()
        {
            bool visible = terminalTab == SupplyTab;
            supplyFuelPanel.gameObject.SetActive(visible);
            supplyAmmoPanel.gameObject.SetActive(visible);
            supplyFuelLabel.gameObject.SetActive(visible);
            supplyAmmoLabel.gameObject.SetActive(visible);
            for (int row = 0; row < SupplyRowsOnScreen; row++)
            {
                orderCartonPanels[row].gameObject.SetActive(visible);
                orderCartonLabels[row].gameObject.SetActive(visible);
            }
        }

        private void DrawCrtSupplies()
        {
            bool rescue = NeedsFuelDelivery;
            bool fuelFits = shift.Supply.ReserveCans + orderFuel < GeneratorSupply.ReserveCapacity;
            supplyFuelLabel.text = rescue ? (orderFuel > 0 ? "Release ordered can NOW" : "Fuel NOW  $25 from surplus") : !fuelFits ? "FUEL STORAGE FULL" : "Order fuel can   " + Dollars(FuelPrice);
            supplyFuelLabel.color = rescue ? CrtAlert : CanOrderSupplies && fuelFits && SupplyBudget >= FuelPrice ? CrtBright : CrtDim;
            supplyAmmoLabel.text = "Order ammo box x" + AmmunitionPerBox + "   " + Dollars(AmmunitionPrice);
            supplyAmmoLabel.color = CanOrderSupplies && SupplyBudget >= AmmunitionPrice ? CrtBright : CrtDim;
            terminalSubhead.text = "SUPPLY FUNDS " + Dollars(SupplyBudget) + "     ON ORDER: " +
                orderFuel + " FUEL / " + orderAmmo / AmmunitionPerBox + " AMMO BOXES";

            int count = ApothecaryShift.Medicines.Length;
            terminalOffset = Mathf.Clamp(terminalOffset, 0, Mathf.Max(0, count - SupplyRowsOnScreen));
            for (int row = 0; row < SupplyRowsOnScreen; row++)
            {
                int index = terminalOffset + row;
                Medicine item = ApothecaryShift.Medicines[index];
                crtRows[row].text = item.Code + "  " + item.Name + "    " + (shift.ReserveCount(index)+delivery[index]) + " in cartons";
                TextMesh label = orderCartonLabels[row];
                label.text = orders[index] > 0 ? "ORDERED" : delivery[index] > 0 ? "CARTON IN STOCK" :
                    "ORDER x5 " + Dollars(CartonPrice(index));
                label.color = CanOrderSupplies && CanOrderCarton(index) && SupplyBudget >= CartonPrice(index) ? CrtBright : CrtDim;
            }
            terminalScrollLabel.text = Time.time < supplyFeedbackUntil ? supplyFeedback :
                rescue ? "Emergency delivery to stockroom / Available immediately" :
                shift.FinalNight && !testMode
                ? "No deliveries after the final shift." : shift.FuelAccount > 0 ? "Fuel due from surplus: " + Dollars(shift.FuelAccount) + " / Orders arrive next shift" :
                "Next shift delivery  /  Scroll for more medicine";
        }

        private bool CanOrderCarton(int index) =>
            delivery[index] == 0 && orders[index] == 0;

        private bool HandleSupplyClick(Vector2 pixel)
        {
            if (SupplyFuelButton.Contains(pixel))
            {
                if (NeedsFuelDelivery && screen == ScreenAt.Computer && shift.Mode != TurnMode.Finished)
                {
                    // Honour prepaid orders first. One can at a time, even on the last night.
                    if (orderFuel > 0) orderFuel--;
                    else { shift.FuelAccount += FuelPrice; shift.EmergencyCans++; }
                    shift.Supply.AddReserveCan();
                    RefreshFuelCans();
                    supplyFeedback = "Delivered NOW: pick up your fuel can in the stockroom.";
                    supplyFeedbackUntil = Time.time + 6f;
                    return true;
                }
                if (shift.Supply.ReserveCans + orderFuel >= GeneratorSupply.ReserveCapacity)
                {
                    supplyFeedback = "Fuel shelf is full.";
                    supplyFeedbackUntil = Time.time + 3f;
                }
                else if (BuySupply(FuelPrice)) orderFuel++;
                return true;
            }
            if (SupplyAmmoButton.Contains(pixel))
            {
                if (BuySupply(AmmunitionPrice)) orderAmmo += AmmunitionPerBox;
                return true;
            }
            for (int row = 0; row < SupplyRowsOnScreen; row++)
            {
                if (!CartonOrderButton(row).Contains(pixel)) continue;
                int index = terminalOffset + row;
                if (index < 0 || index >= ApothecaryShift.Medicines.Length || !CanOrderCarton(index)) return false;
                if (BuySupply(CartonPrice(index))) orders[index] = DeliveryCount;
                return true;
            }
            return false;
        }

        private bool BuySupply(int price)
        {
            if (!CanOrderSupplies) return false;
            if (SupplyBudget < price)
            {
                supplyFeedback = "Not enough supply funds.";
                supplyFeedbackUntil = Time.time + 3f;
                return false;
            }

            supplySpending += price;
            shift.SetQuotaFunds(shift.QuotaCarryInCents, supplySpending);
            supplyFeedback = "Order accepted. Delivery is due next shift.";
            supplyFeedbackUntil = Time.time + 3f;
            effects.PlayOneShot(latch, .26f);
            return true;
        }

        private string supplyFeedback;
        private float supplyFeedbackUntil;

        private static readonly Vector3 AmmoSite = new Vector3(-1.25f, .899f, -6.25f);
        private Light stockBenchLamp;

        private void BuildAmmoDelivery()
        {
            Transform worktop = Node("Oak reserve workbench beside the fuel shelf", room.transform, new Vector3(-1.27f, 0f, -6.25f)).transform;
            worktop.localRotation = Quaternion.Euler(0, -90f, 0);
            Solid("Reserve workbench undercroft", worktop, new Vector3(0,.41f,0f),
                new Vector3(1.38f,.822f,.532f), painted);
            BeveledBlock("Wide aged oak work surface", worktop, new Vector3(0,.859f,0),
                new Vector3(1.445f,.079f,.626f), .015f, counterOak);
            for (int side = -1; side <= 1; side += 2)
                FitDrawerFace(worktop, new Vector3(side * .32f,.647f,-.265f), new Vector2(.610f,.226f));

            Transform chest = Node("Permanent ammunition cubby on the reserve workbench", room.transform, AmmoSite).transform;
            chest.localRotation = Quaternion.Euler(0, -90f, 0);
            Material enamel = MakeMaterial(new Color32(35, 44, 38, 255), .39f, SurfaceTexture("WorkshopPaint"), .17f);
            BeveledBlock("Press-formed metal ammunition case", chest, Vector3.up * .092f,
                new Vector3(.419f,.185f,.249f), .015f, enamel);
            BeveledBlock("Raised rim of the hinged case", chest, Vector3.up * .174f,
                new Vector3(.426f,.054f,.256f), .011f, iron);
            for (int side = -1; side <= 1; side += 2)
            {
                BeveledBlock("Brazed metal lid clasp", chest, new Vector3(side * .164f,.154f,-.137f),
                    new Vector3(.042f,.094f,.030f), .005f, brass);
                SlottedFastener(chest, new Vector3(side*.164f,.158f,-.154f), -1f);
            }
            BeveledBlock("Case identification plate", chest, new Vector3(0f,.116f,-.134f),
                new Vector3(.256f,.068f,.011f), .004f, brass);
            Sign(chest, new Vector3(0,.126f,-.141f), "AMMUNITION", .039f, Ink);
            ammunitionDeliveryLabel = Sign(chest, new Vector3(0,.043f,-.140f), "EMPTY", .033f, Cream);
            ammunitionDeliveryBox = Node("Delivered ammunition boxes on case", chest, Vector3.up * .204f);
            Material cartonStock = MakeMaterial(new Color32(115, 86, 59, 255), .23f, paperStock.mainTexture);
            Cube("Small sealed ammunition carton", ammunitionDeliveryBox.transform, Vector3.up * .041f,
                new Vector3(.188f,.080f,.134f), cartonStock);
            Cube("Ivory sleeve", ammunitionDeliveryBox.transform, new Vector3(0,.053f,-.068f),
                new Vector3(.169f,.048f,.003f), paperStock);
            Sign(ammunitionDeliveryBox.transform, new Vector3(0,.051f,-.071f), "3 ROUNDS", .024f, Ink);
            HitArea("Permanent ammunition storage interaction", chest, Vector3.up * .143f,
                new Vector3(.437f,.31f,.273f), ActionAt.AmmoDelivery);
            ammunitionDeliveryBox.SetActive(false);

            BeveledBlock("Amber sconce over the reserve workbench", worktop, new Vector3(.12f,1.90f,.260f),
                new Vector3(.35f,.13f,.106f), .019f, brass);
            BeveledBlock("Opal glass underside of the stockroom sconce", worktop, new Vector3(.12f,1.828f,.250f),
                new Vector3(.318f,.024f,.093f), .009f, MainsGlow);
            // The fixture and its light share the same position; the strip in the
            // ceiling supplies the broader fuel cabinet lighting.
            Vector3 at = worktop.TransformPoint(new Vector3(.12f,1.774f,.180f));
            stockBenchLamp = PutLight("Reserve bench diffuse sconce", LightType.Point,
                at + Vector3.right * .18f, new Color32(245,231,201,255), 1.35f, 3.65f);
            stockBenchLamp.cullingMask = InteriorLightMask;
            stockBenchLamp.renderMode = LightRenderMode.ForcePixel;
            stockBenchLamp.shadows = LightShadows.None;
        }

        private string AmmoStoragePrompt() => deliveredAmmo >= AmmunitionPerBox ?
            "[E] Collect ammo box" : "Ammunition storage · empty";

        private void RefreshAmmoDelivery()
        {
            ammunitionDeliveryBox.SetActive(deliveredAmmo > 0);
            ammunitionDeliveryLabel.text = deliveredAmmo > 0 ? (deliveredAmmo / AmmunitionPerBox).ToString() + " BOXES" : "EMPTY";
        }

        private void CollectAmmoDelivery()
        {
            if (!InStockroom || HasItem) return;
            if (deliveredAmmo < AmmunitionPerBox)
            {
                Say("Order ammo boxes in Supplies on the pharmacy computer.", 2.8f);
                return;
            }
            ammo += AmmunitionPerBox;
            deliveredAmmo -= AmmunitionPerBox;
            RefreshAmmoDelivery();
            effects.PlayOneShot(latch, .31f);
            Say("Ammunition box collected.", 2f);
        }

        private void ReceiveTestSupplies(bool fuel)
        {
            if (!testMode) return;
            if (fuel)
            {
                if (shift.Supply.ReserveCans >= GeneratorSupply.ReserveCapacity)
                {
                    Say("The fuel shelf is full.", 2.8f);
                    return;
                }
                if (orderFuel > 0) orderFuel--;
                shift.Supply.AddReserveCan();
                RefreshFuelCans();
            }
            else
            {
                if (orderAmmo >= AmmunitionPerBox) orderAmmo -= AmmunitionPerBox;
                deliveredAmmo += AmmunitionPerBox;
                RefreshAmmoDelivery();
                LookFromTestSpot(new Vector3(.10f, .012f, -6.06f), AmmoSite + Vector3.up * .16f);
            }
            Say(fuel ? "Fuel can delivered to the stockroom." : "Ammunition box delivered to the stockroom.", 2.8f);
        }
    }
}
