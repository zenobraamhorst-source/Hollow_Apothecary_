using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 DeliverySite = new Vector3(-4.02f, .014f, 3.80f);
        private const int DeliveryCount = ApothecaryShift.ReserveCapacity;

        private sealed class DeliveryBox
        {
            public GameObject Model;
            public TextMesh Label;
            public Collider Target;
            public readonly GameObject[] Packs = new GameObject[DeliveryCount];
            public Transform PackSource;
        }

        private readonly DeliveryBox[] deliveryBoxes = new DeliveryBox[ApothecaryShift.Medicines.Length];
        private Material deliveryBoard, deliveryTape;
        private GameObject deliverySlide;
        private int carriedCarton = -1, slideItem = -1, slideSlot = -1;

        private void BuildOrderCrates()
        {
            deliveryBoard = MakeMaterial(new Color32(162, 123, 80, 255), .16f, paperStock.mainTexture);
            deliveryTape = MakeMaterial(new Color32(122, 91, 52, 255), .32f, paperStock.mainTexture);
        }

        private Vector3 CartonSite(int slot) => DeliverySite + new Vector3((slot % 3) * .75f, 0f, -(slot / 3) * .63f);

        private DeliveryBox BuildDeliveryBox(int index, int slot)
        {
            var box = new DeliveryBox { Model = Node("Delivery " + ApothecaryShift.Medicines[index].Code, room.transform, CartonSite(slot)) };
            Transform model = box.Model.transform;
            Cube("Corrugated carton bottom", model, Vector3.up * .021f, new Vector3(.59f, .038f, .40f), deliveryBoard);
            foreach (int side in new[] { -1, 1 })
            {
                Cube("Corrugated side", model, new Vector3(side * .286f, .135f, 0), new Vector3(.020f, .27f, .41f), deliveryBoard);
                Cube("Corrugated end", model, new Vector3(0, .135f, side * .202f), new Vector3(.59f, .27f, .019f), deliveryBoard);
                Cube("Scored lid flap", model, new Vector3(side * .331f, .302f, 0),
                    new Vector3(.13f, .015f, .406f), deliveryBoard).transform.localRotation = Quaternion.Euler(0, 0, side * 33f);
                Cube("Packing tape remnant", model, new Vector3(side * .184f, .106f, .215f),
                    new Vector3(.052f, .205f, .002f), deliveryTape);
            }
            Cube("Delivery slip", model, new Vector3(0, .16f, .215f), new Vector3(.32f, .145f, .003f), paperStock);
            box.Label = Sign(model, new Vector3(0, .16f, .218f), "", .029f, Ink);
            box.Label.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            for (int i = 0; i < box.Packs.Length; i++)
            {
                box.Packs[i] = BuildPackage("Sealed delivery stock", index, model, new Vector3((i - 2) * .102f, .131f, 0));
                box.Packs[i].transform.localScale = Vector3.one * .55f;
            }
            box.PackSource = Node("Pack lifted from carton", model, new Vector3(0f, .205f, 0f)).transform;
            box.Target = HitArea("Pick up the whole carton", model, Vector3.up * .15f,
                new Vector3(.63f, .32f, .43f), ActionAt.Delivery, index);
            return box;
        }

        private void RefreshDeliveryCrates()
        {
            for(int index=0, slot=0;index<delivery.Length;index++)
            {
                if(delivery[index]>0) deliveryCartonPresent[index]=true;
                if(!deliveryCartonPresent[index])
                {
                    if(deliveryBoxes[index]!=null) deliveryBoxes[index].Model.SetActive(false);
                    continue;
                }
                var box=deliveryBoxes[index] ?? (deliveryBoxes[index]=BuildDeliveryBox(index,slot));
                slot++;
                box.Model.SetActive(pockets[1-selectedSlot].Carton!=index);
                box.Label.text=ApothecaryShift.Medicines[index].Name+"\n"+ApothecaryShift.Medicines[index].Code+" / "+delivery[index];
                for(int i=0;i<box.Packs.Length;i++) box.Packs[i].SetActive(i<delivery[index]);
            }
            RefreshCartonBays();
        }

        private void ResetDeliveryCartons()
        {
            carriedCarton=-1;
            for(int index=0,slot=0;index<delivery.Length;index++)
            {
                deliveryCartonSlots[index]=-1;
                deliveryCartonPresent[index]=delivery[index]>0;
                DeliveryBox box=deliveryBoxes[index];
                if(box!=null)
                {
                    StopItemPhysics(box.Model);
                    box.Model.transform.SetParent(room.transform,false);
                    box.Model.transform.SetLocalPositionAndRotation(CartonSite(slot),Quaternion.identity);
                    box.Model.transform.localScale=Vector3.one;
                    box.Target.enabled=true;
                    SetViewModelCasting(box.Model,true);
                }
                if(delivery[index]>0) slot++;
            }
            RefreshDeliveryCrates();
        }

        private string DeliveryPrompt(int index) =>
            "[E] Lift carton · " + ApothecaryShift.Medicines[index].Code + " · " + delivery[index] + " packs";

        private void PickDelivery(int index)
        {
            if(!deliveryCartonPresent[index] || deliveryBoxes[index]==null || carriedCarton==index || pockets[1-selectedSlot].Carton==index || !EnsureInventorySpace()) return;
            carriedCarton=index;
            deliveryCartonSlots[index]=-1;
            var box=deliveryBoxes[index];
            HoldWholeCarton(box.Model,box.Target,true);
            RefreshCartonBays();
            Say("Carry the whole carton to a free shelf or look at the medicine cabinet to refill.",2.7f);
        }

        private void PutDownDeliveryCarton()
        {
            if(carriedCarton>=0) DropDeliveryCarton();
        }

        private string ReserveDeliveryPrompt(int index)
        {
            return HoldingStockCarton ? "Choose a free shelf space" : "Carton";
        }

        private void PutDeliveryInReserve(int index)
        {
            if(carriedCarton>=0) Say("Place the entire carton in any free shelf space.",2f);
        }

        private void AnimateDeliveryPlacement() { }

        private void ClearDeliveryPlacement()
        {
            if (deliverySlide != null) Destroy(deliverySlide);
            deliverySlide = null;
            slideItem = slideSlot = -1;
        }

        private void ReceiveTestDelivery(int index)
        {
            if (!testMode) return;
            if (carriedCarton >= 0) DropLeftItem();
            ClearDeliveryPlacement();
            // Expedite a pending order, or create one sample carton for a test.
            // A partially unpacked carton and the existing reserve stay accounted for.
            if (delivery[index] == 0)
            {
                if(deliveryBoxes[index]!=null && deliveryCartonPresent[index])
                {
                    var model=deliveryBoxes[index].Model; StopItemPhysics(model); model.transform.SetParent(room.transform,false);
                    model.transform.SetLocalPositionAndRotation(CartonSite(index),Quaternion.identity); model.transform.localScale=Vector3.one;
                    deliveryBoxes[index].Target.enabled=true; deliveryCartonSlots[index]=-1;
                }
                delivery[index] = orders[index] > 0 ? orders[index] : DeliveryCount;
                orders[index] = 0;
            }
            RefreshDeliveryCrates();
            Vector3 spot = deliveryBoxes[index].Model.transform.position;
            LookFromTestSpot(spot + Vector3.back * 1.18f, spot + Vector3.up * .32f);
            RefreshStock();
            Say("Carton ready. Carry it to any free shelf space.",3f);
        }
    }
}
