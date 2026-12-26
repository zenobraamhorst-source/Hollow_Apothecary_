using UnityEngine;
using System;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private const int CartonBayCount=20;
        private Transform reserveRack;
        private readonly Transform[] cartonBays=new Transform[CartonBayCount];
        private readonly Collider[] cartonBayTargets=new Collider[CartonBayCount];
        private readonly GameObject[] reserveCartons=new GameObject[ApothecaryShift.Medicines.Length];
        private readonly Collider[] reserveCartonTargets=new Collider[ApothecaryShift.Medicines.Length];
        private readonly int[] reserveCartonSlots=new int[ApothecaryShift.Medicines.Length];
        private readonly int[] deliveryCartonSlots=new int[ApothecaryShift.Medicines.Length];
        private readonly bool[] deliveryCartonPresent=new bool[ApothecaryShift.Medicines.Length];
        private int reserveCartonInHand=-1;
        private bool HoldingStockCarton => reserveCartonInHand>=0 || carriedCarton>=0;
        [Serializable] private sealed class CartonPlacement
        {
            public int slot=-1;
            public bool present;
            public Vector3 position;
            public Quaternion rotation;
        }
        private CartonPlacement[] openingReserveCartons, openingDeliveryCartons;

        private bool CartonBayFree(int slot)
        {
            if(slot<0 || slot>=CartonBayCount) return false;
            for(int i=0;i<reserveCartonSlots.Length;i++)
                if(reserveCartonSlots[i]==slot || (deliveryCartonPresent[i] && deliveryCartonSlots[i]==slot)) return false;
            return true;
        }
        private void RefreshCartonBays()
        {
            for(int slot=0;slot<CartonBayCount;slot++)
                if(cartonBayTargets[slot]!=null) cartonBayTargets[slot].enabled=HoldingStockCarton && CartonBayFree(slot);
        }
        private void HoldWholeCarton(GameObject model, Collider target, bool delivered=false)
        {
            StopItemPhysics(model);
            target.enabled=false;
            model.transform.SetParent(roomCamera.transform,false);
            model.transform.SetLocalPositionAndRotation(new Vector3(.10f,-.45f,.79f),Quaternion.Euler(-7f,delivered?180f:0f,0f));
            model.transform.localScale=Vector3.one*.78f;
            model.SetActive(true);
            SetViewModelCasting(model,false);
            effects.PlayOneShot(latch,.23f);
        }
        private void PutCartonInBay(GameObject model,Collider target,int slot,bool delivered)
        {
            StopItemPhysics(model);
            model.transform.SetParent(cartonBays[slot],false);
            model.transform.SetLocalPositionAndRotation(Vector3.zero,delivered?Quaternion.Euler(0,180,0):Quaternion.identity);
            model.transform.localScale=Vector3.one*(delivered?.78f:1f);
            model.SetActive(true); target.enabled=true; SetViewModelCasting(model,true);
        }
        private void PlaceHeldCarton(int slot)
        {
            if(!HoldingStockCarton || !InStockroom || !CartonBayFree(slot)) return;
            if(reserveCartonInHand>=0)
            {
                int i=reserveCartonInHand; reserveCartonInHand=-1;
                reserveCartonSlots[i]=slot; PutCartonInBay(reserveCartons[i],reserveCartonTargets[i],slot,false);
            }
            else
            {
                int i=carriedCarton; carriedCarton=-1;
                deliveryCartonSlots[i]=slot; deliveryCartonPresent[i]=true;
                PutCartonInBay(deliveryBoxes[i].Model,deliveryBoxes[i].Target,slot,true);
            }
            effects.PlayOneShot(latch,.34f); RefreshStock();
            Say("Carton stored.",1.3f);
        }
        private void DropCartonOnFloor(GameObject model,Collider target)
        {
            model.SetActive(true);
            model.transform.localScale=Vector3.one;
            SetViewModelCasting(model,true);
            ActivateFloorPhysics(model,target,ReleasePoint(.32f),Quaternion.Euler(0,yaw,0),false);
        }
        private void DropReserveCarton()
        {
            int i=reserveCartonInHand; if(i<0) return;
            reserveCartonInHand=-1; reserveCartonSlots[i]=-1;
            DropCartonOnFloor(reserveCartons[i],reserveCartonTargets[i]); RefreshCartonBays();
        }
        private void DropDeliveryCarton()
        {
            int i=carriedCarton; if(i<0) return;
            carriedCarton=-1; deliveryCartonSlots[i]=-1; deliveryCartonPresent[i]=true;
            DropCartonOnFloor(deliveryBoxes[i].Model,deliveryBoxes[i].Target); RefreshCartonBays();
        }
        private int HeldCartonMedicine => reserveCartonInHand >= 0 ? reserveCartonInHand : carriedCarton;

        private string CartonShelfPrompt(int index)
        {
            index = HeldCartonMedicine;
            if (index < 0) return "";
            string code=ApothecaryShift.Medicines[index].Code;
            if(shift.ShelfCount(index)>=ApothecaryShift.ShelfCapacity) return code+" · shelf full";
            int count=reserveCartonInHand>=0?shift.ReserveCount(index):delivery[index];
            return count<=0?code+" · carton empty":"[E] Refill "+code+" from carton ("+count+" left)";
        }
        private void RefillFromCarton(int index)
        {
            index = HeldCartonMedicine;
            if (index < 0) return;
            if(shift.ShelfCount(index)>=ApothecaryShift.ShelfCapacity) { Say("This shelf is full.",1.5f); return; }
            bool success;
            if(reserveCartonInHand>=0) success=shift.Restock(index);
            else
            {
                success=delivery[index]>0 && shift.PutPackOnShelf(index);
                if(success) delivery[index]--;
            }
            if(!success) { Say("This carton is empty.",1.5f); return; }
            RefreshStock(); RefreshDeliveryCrates();
            effects.PlayOneShot(latch,.35f);
            Say(ApothecaryShift.Medicines[index].Code+" restocked from carton.",1.4f);
        }
        private CartonPlacement[] CaptureReserveCartons()
        {
            var data=new CartonPlacement[reserveCartons.Length];
            for(int i=0;i<data.Length;i++) data[i]=new CartonPlacement{present=true,slot=reserveCartonSlots[i],position=reserveCartons[i].transform.position,rotation=reserveCartons[i].transform.rotation};
            return data;
        }
        private CartonPlacement[] CaptureDeliveryCartons()
        {
            var data=new CartonPlacement[deliveryBoxes.Length];
            for(int i=0;i<data.Length;i++)
            {
                var box=deliveryBoxes[i];
                if(box!=null && deliveryCartonPresent[i]) data[i]=new CartonPlacement{present=true,slot=deliveryCartonSlots[i],position=box.Model.transform.position,rotation=box.Model.transform.rotation};
            }
            return data;
        }
        private void PrepareCartonLayout(bool advance,bool fresh)
        {
            if(fresh)
            {
                openingReserveCartons=new CartonPlacement[reserveCartons.Length];
                // Shuffle every bay, including the empty ones, only for a fresh game/test night.
                // Saved layouts and the player's arrangement on subsequent nights are unchanged.
                int[] bays=new int[CartonBayCount];
                for(int i=0;i<bays.Length;i++) bays[i]=i;
                for(int i=bays.Length-1;i>0;i--)
                {
                    int j=UnityEngine.Random.Range(0,i+1);
                    int tmp=bays[i]; bays[i]=bays[j]; bays[j]=tmp;
                }
                for(int i=0;i<openingReserveCartons.Length;i++)
                    openingReserveCartons[i]=new CartonPlacement{present=true,slot=bays[i]};
                openingDeliveryCartons=new CartonPlacement[deliveryBoxes.Length];
            }
            else if(advance)
            {
                openingReserveCartons=CaptureReserveCartons(); openingDeliveryCartons=CaptureDeliveryCartons();
                // A new shipment replaces the exhausted delivery carton for this product.
                for(int i=0;i<orders.Length;i++) if(orders[i]>0) openingDeliveryCartons[i]=null;
            }
        }
        private void RestoreCartonLayout(CartonPlacement[] reserve,CartonPlacement[] delivered)
        {
            reserveCartonInHand=-1;
            if(reserve!=null && reserve.Length==reserveCartons.Length)
            {
                for(int i=0;i<reserve.Length;i++) reserveCartonSlots[i]=-1;
                for(int i=0;i<reserve.Length;i++)
                {
                    var d=reserve[i]; var model=reserveCartons[i]; var target=reserveCartonTargets[i];
                    if(d!=null && d.slot>=0 && d.slot<CartonBayCount)
                    {
                        reserveCartonSlots[i]=d.slot; PutCartonInBay(model,target,d.slot,false);
                    }
                    else if(d!=null) RestoreFloorCarton(model,target,d);
                    else { reserveCartonSlots[i]=i; PutCartonInBay(model,target,i,false); }
                }
            }
            if(delivered!=null && delivered.Length==deliveryBoxes.Length)
            {
                for(int i=0;i<delivered.Length;i++)
                {
                    var d=delivered[i]; if(d==null || !d.present) continue;
                    deliveryCartonPresent[i]=true;
                    var box=deliveryBoxes[i] ?? (deliveryBoxes[i]=BuildDeliveryBox(i,i));
                    if(d.slot>=0 && d.slot<CartonBayCount)
                    {
                        deliveryCartonSlots[i]=d.slot; PutCartonInBay(box.Model,box.Target,d.slot,true);
                    }
                    else { deliveryCartonSlots[i]=-1; RestoreFloorCarton(box.Model,box.Target,d); }
                }
            }
            RefreshDeliveryCrates(); RefreshStock();
        }
        private void RestoreFloorCarton(GameObject model,Collider target,CartonPlacement d)
        {
            model.SetActive(true); model.transform.localScale=Vector3.one;
            StopItemPhysics(model); SetViewModelCasting(model,true);
            ActivateFloorPhysics(model,target,d.position,d.rotation,false);
        }
    }
}
