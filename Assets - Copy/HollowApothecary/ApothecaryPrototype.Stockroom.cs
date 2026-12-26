using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private readonly GameObject[,] shelfPacks = new GameObject[ApothecaryShift.Medicines.Length, ApothecaryShift.ShelfCapacity];
        private readonly GameObject[,] reservePacks = new GameObject[ApothecaryShift.Medicines.Length, ApothecaryShift.ReserveCapacity];
        private readonly TextMesh[] reserveCartonLabels = new TextMesh[ApothecaryShift.Medicines.Length];
        private readonly GameObject[] emptySlots = new GameObject[ApothecaryShift.Medicines.Length];
        private int shelfInHand = -1;
        private bool stockroomDoorOpen;
        private Transform stockroomDoor, stockroomHandle;
        private float stockroomDoorAngle, stockroomHandleUntil, stockroomRattleUntil;
        private const float StockroomFront = -4.77f, StockroomBack = -9.83f;
        private const float StockroomHinge = .272f, StockroomDoorWidth = 1.158f, StockroomOpenAngle = 87f;
        private const float StockroomLeft = -1.68f, StockroomRight = 2.13f;
        private static readonly Vector3 StockroomSound = new Vector3(1.04f, 1.54f, -5.19f);
        private bool InStockroom
        {
            get
            {
                Vector3 p = controller.transform.position;
                return p.x > StockroomLeft && p.x < StockroomRight &&
                    p.z < StockroomFront - .16f && p.z > StockroomBack;
            }
        }

        private void BuildRearWall()
        {
            const float left = -4.60f, right = 4.60f, doorLeft = .235f, doorRight = 1.485f;
            BuildRearWallSection(left, doorLeft);
            SurfaceWall("Wall above reserve doorway", new Vector3(.86f, 2.654f, StockroomFront),
                new Vector3(1.27f, .733f, .17f), plaster);
            BuildRearWallSection(doorRight, right);
        }

        private void BuildRearWallSection(float left, float right)
        {
            float center = (left + right) * .5f, width = right - left;
            SurfaceWall("Apothecary rear wall", new Vector3(center, 1.54f, StockroomFront),
                new Vector3(width, 3.2f, .17f), plaster);

        }

        private void BuildStockroom()
        {
            float width = StockroomRight - StockroomLeft;
            float depth = StockroomFront - StockroomBack;
            float x = (StockroomRight + StockroomLeft) * .5f;
            float z = (StockroomFront + StockroomBack) * .5f;
            Solid("Reserve annex floor", new Vector3(x, -.115f, z), new Vector3(width, .21f, depth + .16f), floor);
            // Cover the clear span, with tile edges hidden inside the perimeter walls.
            const float tileSize = .335f;
            LayIndoorTile(new Vector3(x, .002f, z), Mathf.CeilToInt((width - .17f) / tileSize),
                Mathf.CeilToInt((depth - .17f) / tileSize), tileSize);
            Solid("Reserve annex ceiling", new Vector3(x, 2.70f, z), new Vector3(width + .1f, .2f, depth + .10f), plaster);
            SurfaceWall("Reserve annex back wall", new Vector3(x, 1.34f, StockroomBack),
                new Vector3(width + .18f, 2.76f, .18f), plaster);
            foreach (float wall in new[] { StockroomLeft, StockroomRight })
                SurfaceWall("Reserve annex side wall", new Vector3(wall, 1.34f, z),
                    new Vector3(.17f, 2.76f, depth + .16f), plaster);

            foreach (float jamb in new[] { .235f, 1.485f })
            {
                Solid("Stockroom jamb", new Vector3(jamb, 1.14f, StockroomFront),
                    new Vector3(.088f, 2.28f, .21f), darkWood);
                Solid("Door stop", new Vector3(jamb, 1.137f, StockroomFront + .054f),
                    new Vector3(.118f, 2.258f, .034f), wood);
            }
            Solid("Stockroom door header", new Vector3(.86f, 2.264f, StockroomFront),
                new Vector3(1.27f, .065f, .23f), darkWood);
            Cube("Stockroom threshold", room.transform, new Vector3(.86f, .008f, StockroomFront),
                new Vector3(1.22f, .022f, .27f), darkWood);
            Cube("Stockroom sign board", room.transform, new Vector3(.86f, 2.443f, StockroomFront + .104f),
                new Vector3(.68f, .156f, .036f), painted);
            Sign(room.transform, new Vector3(.86f, 2.443f, StockroomFront + .128f), "STOCKROOM", .056f, creamInk.color)
                .transform.localRotation = Quaternion.Euler(0, 180, 0);
            BuildStockroomDoor();
            BuildReserveShelves(x, StockroomBack + .46f);

            // Keep the 95.2 carton layout. The strip and source share the same ceiling position.
            stockroomLight = PutLight("Reserve strip diffuse room light", LightType.Point,
                new Vector3(x, 2.37f, z), new Color32(237, 228, 201, 255), 2.05f, 5.0f);
            stockroomLight.cullingMask = InteriorLightMask;
            stockroomLight.renderMode = LightRenderMode.ForcePixel;
            stockroomLight.shadows = LightShadows.None;
            // A diffuse, broad reflection from the aisle illuminates every carton
            // from the front. Overhead lighting alone is blocked by shelf boards.
            Light rackBounce = PutLight("Reserve cabinet reflected aisle light", LightType.Spot,
                new Vector3(x, 1.23f, StockroomBack + 2.44f),
                new Color32(237, 228, 207, 255), 1.50f, 3.90f);
            rackBounce.transform.LookAt(new Vector3(x, 1.18f, StockroomBack + .46f));
            rackBounce.spotAngle = 110f;
            rackBounce.innerSpotAngle = 100f;
            rackBounce.cullingMask = InteriorLightMask;
            rackBounce.renderMode = LightRenderMode.ForcePixel;
            rackBounce.shadows = LightShadows.None;
            rackBounce.gameObject.AddComponent<RackBounce144>().Follow(stockroomLight, rackBounce, 1.50f);

            // The adjacent fuel cupboard also receives diffuse front lighting;
            // otherwise its top board leaves the cans and lower shelf in shadow.
            Light fuelBounce = PutLight("Fuel cabinet reflected aisle light", LightType.Spot,
                new Vector3(.46f, 1.24f, -7.50f), new Color32(237, 228, 207, 255), 1.20f, 3.10f);
            fuelBounce.transform.LookAt(new Vector3(-1.32f, .84f, -7.65f));
            fuelBounce.spotAngle = 126f;
            fuelBounce.innerSpotAngle = 108f;
            fuelBounce.cullingMask = InteriorLightMask;
            fuelBounce.renderMode = LightRenderMode.ForcePixel;
            fuelBounce.shadows = LightShadows.None;
            fuelBounce.gameObject.AddComponent<RackBounce144>().Follow(stockroomLight, fuelBounce, 1.20f);

            BeveledBlock("Reserve ceiling strip housing", room.transform, new Vector3(x, 2.564f, z),
                new Vector3(.98f, .075f, .219f), .019f, iron);
            BeveledBlock("Fluted opal reserve diffuser", room.transform, new Vector3(x, 2.518f, z),
                new Vector3(.89f, .057f, .168f), .016f, MainsMaterial(new Color32(237,228,201,255), .24f, .62f));

        }

        private void BuildReserveShelves(float centreX, float rackZ)
        {
            reserveRack = Node("Twenty flexible carton bays", room.transform, new Vector3(centreX, 0, rackZ)).transform;
            reserveRack.localRotation = Quaternion.Euler(0,180,0);
            Solid("Cabinet back", reserveRack, new Vector3(0,1.23f,.25f),new Vector3(3.43f,2.38f,.06f),painted);
            foreach(float side in new[]{-1f,1f})
                Solid("Oak end panel",reserveRack,new Vector3(side*1.69f,1.23f,-.015f),new Vector3(.065f,2.38f,.59f),darkWood);
            for(int row=0;row<4;row++)
            {
                float y=.20f+row*.55f;
                Solid("Wide oak shelf",reserveRack,new Vector3(0,y,-.015f),new Vector3(3.34f,.055f,.59f),painted);
                for(int col=0;col<5;col++)
                {
                    int slot=row*5+col;
                    Vector3 p=new Vector3((col-2)*.66f,y+.029f,-.035f);
                    cartonBays[slot]=Node("Flexible shelf space "+(slot+1),reserveRack,p).transform;
                    cartonBayTargets[slot]=HitArea("Put carton here",cartonBays[slot],new Vector3(0,.15f,0),new Vector3(.64f,.30f,.47f),ActionAt.CartonBay,slot);
                    cartonBayTargets[slot].enabled=false;
                }
            }
            Solid("Cabinet crown",reserveRack,new Vector3(0,2.39f,-.015f),new Vector3(3.45f,.085f,.61f),darkWood);
            Material board = MakeMaterial(new Color32(162,123,80,255),.16f,paperStock.mainTexture);
            Material tape = MakeMaterial(new Color32(122,91,52,255),.24f,paperStock.mainTexture);
            for(int medicine=0;medicine<ApothecaryShift.Medicines.Length;medicine++)
            {
                Medicine item=ApothecaryShift.Medicines[medicine];
                Transform box=Node("Reserve carton "+item.Code,cartonBays[medicine],Vector3.zero).transform;
                reserveCartons[medicine]=box.gameObject;
                Cube("Cardboard bottom",box,new Vector3(0,.012f,0),new Vector3(.52f,.024f,.40f),board);
                foreach(float side in new[]{-1f,1f})
                {
                    Cube("Cardboard side",box,new Vector3(side*.252f,.115f,0),new Vector3(.016f,.23f,.40f),board);
                    Cube("Folded side flap",box,new Vector3(side*.26f,.238f,0),new Vector3(.016f,.032f,.40f),board);
                    Cube("Tape",box,new Vector3(side*.18f,.085f,-.202f),new Vector3(.035f,.145f,.004f),tape);
                }
                Cube("Rear cardboard wall",box,new Vector3(0,.115f,.192f),new Vector3(.52f,.23f,.016f),board);
                Cube("Front cardboard wall",box,new Vector3(0,.085f,-.192f),new Vector3(.52f,.17f,.016f),board);
                Cube("Shipping label",box,new Vector3(0,.085f,-.202f),new Vector3(.33f,.146f,.004f),paperStock);
                reserveCartonLabels[medicine]=Sign(box,new Vector3(0,.085f,-.205f),item.Code,.030f,Ink);
                for(int pack=0;pack<ApothecaryShift.ReserveCapacity;pack++)
                {
                    float scale=.43f;
                    GameObject unit=BuildPackage(item.Code+" carton stock",medicine,box,new Vector3(((pack%3)-1)*.15f,.025f+PackageSize(medicine).y*scale*.5f,pack<3?-.081f:.067f));
                    unit.transform.localScale=Vector3.one*scale; reservePacks[medicine,pack]=unit;
                }
                reserveCartonTargets[medicine]=HitArea("Lift whole carton "+item.Code,box,new Vector3(0,.13f,0),new Vector3(.54f,.27f,.42f),ActionAt.StockSupply,medicine*ApothecaryShift.ReserveCapacity);
                reserveCartonSlots[medicine]=medicine;
            }
        }

        private void BuildStockroomDoor()
        {
            Vector3 hinge = new Vector3(StockroomHinge, 0, StockroomFront);
            stockroomDoor = Node("Stockroom door hinges", room.transform, hinge).transform;
            float middle = StockroomDoorWidth * .5f;
            Register(Cube("Solid stockroom door", stockroomDoor, new Vector3(middle, 1.134f, 0),
                new Vector3(StockroomDoorWidth, 2.214f, .071f), darkWood), ActionAt.StockDoor);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 2; i++)
                {
                    float y = i == 0 ? .57f : 1.65f;
                    Cube("Recessed painted door panel", stockroomDoor, new Vector3(middle, y, side * .039f),
                        new Vector3(.90f, i == 0 ? .81f : .90f, .014f), painted);
                }
            }
            DressDoorHinges(stockroomDoor, 2.214f, -1f);
            stockroomHandle = Node("Paired stockroom handles", stockroomDoor, new Vector3(1.048f, 1.08f, 0)).transform;
            foreach (int side in new[] { -1, 1 })
            {
                FitDoorPlate(stockroomDoor, new Vector3(1.048f, 1.08f, side * .043f), side, true);
                Transform lever = Node("Stockroom door handle", stockroomHandle, Vector3.forward * (side * .044f)).transform;
                FitDoorLever(lever, -.126f, side, ActionAt.StockDoor);
            }
        }

        private void ResetStockroomDoor()
        {
            ResetDoorVoice(stockVoice);
            stockroomDoorOpen = false;
            stockroomDoorAngle = stockroomHandleUntil = stockroomRattleUntil = 0;
            stockroomDoor.localRotation = stockroomHandle.localRotation = Quaternion.identity;
        }

        private void UseStockroomDoor()
        {
            stockroomDoorOpen = !stockroomDoorOpen;
            stockroomHandleUntil = Time.time + .29f;
        }

        private bool StockroomDoorClear(float angle)
        {
            Vector3 towardEdge = Quaternion.Euler(0, angle, 0) * Vector3.right;
            Vector3 offset = controller.transform.position - stockroomDoor.position;
            offset.y = 0;
            float along = Mathf.Clamp(Vector3.Dot(offset, towardEdge), 0, StockroomDoorWidth);
            return (offset - towardEdge * along).sqrMagnitude > .32f * .32f;
        }

        private void AnimateStockroomDoor()
        {
            float next = Mathf.MoveTowards(stockroomDoorAngle, stockroomDoorOpen ? StockroomOpenAngle : 0, Time.deltaTime * 168f);
            if (StockroomDoorClear(next))
            {
                SoundDoorMovement(stockVoice, stockroomDoorAngle, next);
                stockroomDoorAngle = next;
                stockroomDoor.localRotation = Quaternion.Euler(0, next, 0);
            }
            float leverPress = Mathf.Sin(Mathf.Clamp01((stockroomHandleUntil - Time.time) / .29f) * Mathf.PI);
            float rattle = Mathf.Clamp01((stockroomRattleUntil - Time.time) * 3f);
            stockroomHandle.localRotation = Quaternion.Euler(0, 0, -24f * leverPress + Mathf.Sin(Time.time * 56f) * rattle * 26f);
        }

        private static readonly Vector3 MedicineGrip = new Vector3(-.25f, -.23f, .52f);
        private bool HoldingReserve => reserveStack.Count > 0;

        // Preserve the actual empty position. Only a stock increase fills an empty spot.
        private static void SyncRow(GameObject[,] row, int index, int wanted, int arriving = -1, bool backFirst = false)
        {
            int count = 0, capacity = row.GetLength(1);
            for (int j = 0; j < capacity; j++)
            {
                if (j == arriving) { row[index,j].SetActive(false); continue; }
                if (row[index,j].activeSelf) count++;
            }
            if (arriving >= 0) wanted--;
            // Cabinet index zero is nearest the customer-facing opening.
            for (int k = 0; count > wanted && k < capacity; k++)
            {
                int j = backFirst ? k : capacity - 1 - k;
                if (row[index,j].activeSelf) { row[index,j].SetActive(false); count--; }
            }
            for (int k = 0; count < wanted && k < capacity; k++)
            {
                int j = backFirst ? capacity - 1 - k : k;
                if (j != arriving && !row[index,j].activeSelf) { row[index,j].SetActive(true); count++; }
            }
        }

        private int FirstEmptyReserveSlot(int index)
        {
            for (int j = 0; j < ApothecaryShift.ReserveCapacity; j++)
                if (!reservePacks[index,j].activeSelf) return j;
            return -1;
        }

        private void RefreshStock()
        {
            for (int i = 0; i < ApothecaryShift.Medicines.Length; i++)
            {
                SyncRow(shelfPacks, i, shift.ShelfCount(i), backFirst: true);
                SyncRow(reservePacks, i, shift.ReserveCount(i), i == slideItem ? slideSlot : -1);
                emptySlots[i].SetActive(shift.ShelfCount(i) == 0);
                if (reserveCartonLabels[i] != null)
                    reserveCartonLabels[i].text = ApothecaryShift.Medicines[i].Name + "\n" + ApothecaryShift.Medicines[i].Code + " / " + shift.ReserveCount(i);
            }
            RefreshCartonBays();
        }

        private void PickShelfPack(int address)
        {
            int index = address / ApothecaryShift.ShelfCapacity;
            if (HoldingReserve || HoldingStockCarton) { RefillSlot(index); return; }
            if (HasItem) { Say("Free your left hand first. [R]", 2f); return; }
            // Take the frontmost available pack, even if the rear pack was targeted.
            GameObject pack = null;
            for (int j = 0; j < ApothecaryShift.ShelfCapacity; j++)
                if (shelfPacks[index,j].activeSelf) { pack = shelfPacks[index,j]; break; }
            if (pack == null || !shift.TakeStock(index, false)) return;
            pack.SetActive(false);
            HoldShelfPack(index);
            RefreshStock();
        }

        private void HoldShelfPack(int index, GameObject recovered = null)
        {
            shelfInHand = index;
            heldMedicine = ApothecaryShift.Medicines[index];
            handItem = recovered ?? BuildPackage("Held " + heldMedicine.Code, index, roomCamera.transform, MedicineGrip);
            handItem.transform.SetParent(roomCamera.transform, false);
            handItem.transform.SetLocalPositionAndRotation(MedicineGrip, Quaternion.identity);
            SetViewModelCasting(handItem, false);
            handItem.transform.localScale = Vector3.one * .83f;
            effects.PlayOneShot(latch, .18f);
        }

        private void PickReserve(int address)
        {
            int index=address/ApothecaryShift.ReserveCapacity;
            if (HoldingReserve && (Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))) { PutReserveBackToStock(index); return; }
            if (index<0 || index>=reserveCartons.Length || reserveCartonInHand==index || pockets[1-selectedSlot].ReserveCarton==index || !EnsureInventorySpace()) return;
            reserveCartonInHand=index;
            reserveCartonSlots[index]=-1;
            HoldWholeCarton(reserveCartons[index],reserveCartonTargets[index]);
            RefreshCartonBays();
            Say("Look at the medicine cabinet to refill, then return the whole carton.",2.5f);
        }

        private bool CanStackPack()
        {
            if (HasItem && !HoldingReserve) { Say("Free your left hand first. [R]", 2f); return false; }
            if (reserveStack.Count < 4) return true;
            Say("Four packs are all I can carry.", 1.8f);
            return false;
        }

        private void StackPack(int index)
        {
            reserveStack.Add(index);
            RefreshStackModels();
            effects.PlayOneShot(latch, .26f);
        }

        private void RefreshStackModels()
        {
            foreach (GameObject model in stackModels) Destroy(model);
            stackModels.Clear();
            for (int i = 0; i < reserveStack.Count; i++)
            {
                int index = reserveStack[i];
                GameObject pack = BuildPackage("Held reserve " + ApothecaryShift.Medicines[index].Code, index,
                    roomCamera.transform, new Vector3(-.25f, -.33f + i*.061f, .55f + i*.009f));
                pack.transform.localScale = Vector3.one * .64f;
                pack.transform.localRotation = Quaternion.Euler(79f, 0f, (i - 1)*7f);
                stackModels.Add(pack);
            }
        }

        private void RefillSlot(int index)
        {
            string code = ApothecaryShift.Medicines[index].Code;
            if (HoldingStockCarton) { RefillFromCarton(index); return; }
            if (!HoldingReserve)
            {
                if (shelfInHand == index && shift.PutPackOnShelf(index)) { ClearHand(); Say(code + " returned to its row.", 1.6f); return; }
                Say(shift.ReserveCount(index) > 0 ? code + " is in the stockroom." : "There is no " + code + " left tonight.", 2.7f);
                return;
            }
            int stackIndex = reserveStack.LastIndexOf(index);
            if (stackIndex < 0) { Say("This row is for " + code + ".", 2f); return; }
            if (!shift.PutPackOnShelf(index)) { Say("This row is full.", 2f); return; }
            reserveStack.RemoveAt(stackIndex);
            RefreshStackModels();
            RefreshStock();
            effects.PlayOneShot(latch, .34f);
            Say(code + " is back on the shelf.", 1.8f);
        }


        private void PutReserveBackToStock(int index)
        {
            if (!HoldingReserve) return;
            string code = ApothecaryShift.Medicines[index].Code;
            int stackIndex = reserveStack.LastIndexOf(index);
            if (stackIndex < 0)
            {
                Say("This reserve row is for " + code + ".", 1.8f);
                return;
            }
            if (!shift.AddReserve(index))
            {
                Say("This reserve row is full.", 2f);
                return;
            }
            reserveStack.RemoveAt(stackIndex);
            RefreshStackModels();
            RefreshStock();
            effects.PlayOneShot(latch, .26f);
            Say(code + " returned to reserve.", 1.6f);
        }

        private void ReleaseStockInHand()
        {
            if (shelfInHand < 0 && !HoldingReserve) return;
            shelfInHand = -1;
            reserveStack.Clear();
            RefreshStackModels();
            RefreshStock();
        }

    }
}
