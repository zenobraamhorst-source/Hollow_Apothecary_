using System.Collections.Generic;
using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static readonly Vector3 ArrivalFeet = new Vector3(9.20f, .03f, 11.63f);
        private const float ArrivalYaw = -125f;
        private Vector3 safeFeet;
        // The last customer can briefly hold the panel open after passing through.
        private bool ExitDoorClosed => frontDoor.Shut && Time.time >= customerDoorUntil;
        private readonly RaycastHit[] sightHits = new RaycastHit[28];

        private void BuildArrivalExterior()
        {
            Material brick = MakeMaterial(new Color32(56, 49, 45, 255), .19f, ArchitecturalTexture(true));
            BuildWasteAlley(brick);
            SurfaceWall("Rear boundary past the alley", new Vector3(12.41f, .89f, 4.65f),
                new Vector3(10.73f, 1.82f, .24f), brick);
            for (int side = -1; side <= 1; side += 2)
                SurfaceWall("End of village street", new Vector3(side * 17.60f, .89f, 5.13f),
                    new Vector3(.74f, 1.82f, 1.14f), brick);
            BuildCar();

        }

        private void BuildCar()
        {
            Transform car = Node("Parked 1990s hatchback", room.transform, new Vector3(9.20f, 0, 10.06f)).transform;
            parkedCar = car;
            car.localRotation = Quaternion.Euler(0, 180f, 0);
            DressHatchback121(car);
            BatchStaticDecor121(car,"Hatchback finish");
            BoxCollider bodyCollider = car.gameObject.AddComponent<BoxCollider>();
            bodyCollider.center = Vector3.up * .55f;
            bodyCollider.size = new Vector3(3.82f, .62f, 1.53f);
            GameObject roofCollider = Node("Cabin collision", car, new Vector3(-.34f, 1.09f, 0f));
            roofCollider.AddComponent<BoxCollider>().size = new Vector3(2.07f, .51f, 1.19f);
            Register(car.gameObject, ActionAt.Car);
            Register(roofCollider, ActionAt.Car);
            HitArea("Exit shift at the driver door", car, new Vector3(-.08f, .76f, -.827f),
                new Vector3(.91f, .55f, .068f), ActionAt.Car);
        }

        private void AxisWheel(string title, Transform parent, Vector3 center, float diameter, float halfDepth, Material material)
        {
            Shape(title, PrimitiveType.Cylinder, parent, center, new Vector3(diameter, halfDepth, diameter), material)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private bool InDispensary(Vector3 at) => (Mathf.Abs(at.x) < 4.44f && at.z > StockroomFront && at.z < 4.48f) || InDisposalRoom(at);

        private void UpdateShiftFlow()
        {
            Vector3 at = controller.transform.position;
            if (at.y < -1f)
            {
                controller.enabled = false;
                controller.transform.position = safeFeet + Vector3.up * .035f;
                fallingSpeed = 0f;
                controller.enabled = true;
                return;
            }

            if (controller.isGrounded && ((at.y > -.14f || InWestYard(at) && at.y>-.79f) && Mathf.Abs(at.x) < 17.1f && at.z < ForestEdge - .31f ||
                at.y > -.14f && Mathf.Abs(at.x)<50f && at.z>=12.5f && at.z<113f))
                safeFeet = at;

        }

        private string ShiftFlowGoal()
        {
            if (shift.Mode == TurnMode.Arrival)
            {
                if (CollectionActive) return null;
                if (callAnswered) return "Listen to the night instructions.";
                if (InBooth || shopSwitch) return "Answer the phone on the counter.";
                if (InDispensary(controller.transform.position))
                    return "Go through the staff door to the counter.";
                return "Enter the dispensary through the front door.";
            }
            if (shift.Mode != TurnMode.Closing) return null;
            if (ClosingChaseActive137)
                return InsidePharmacyCombat120(controller.transform.position) ? "Turn on the lights." : "GET BACK INSIDE.";
            if (shift.ClosingChaseCleared137 && !InDispensary(controller.transform.position))
                return ExitDoorClosed ? "Return to your car." : "Close the front door behind you.";
            if (InDispensary(controller.transform.position) || InStockroom)
                return "Leave through the front door and close it behind you.";
            return ExitDoorClosed ? "Go to your car and press [E] to drive home." :
                "Close the front door behind you. No key needed.";
        }

        private void UseCar()
        {
            if (shift.Mode != TurnMode.Closing)
            {
                Say(shift.Mode == TurnMode.Arrival ? "My shift starts inside." : "The dispensary is still open.", 2.5f);
                return;
            }
            if (ClosingChaseActive137) { Say("Car is locked. Get back inside.", 3f); return; }
            if (!ExitDoorClosed)
            {
                Say("Close the front door first. You don't need to lock it.", 3f);
                return;
            }
            if (TryBeginClosingChase137()) return;
            shift.Finish();
            RefreshMode();
        }

        private bool ClearScareSight(Vector3 origin, Vector3 target, bool throughGlass)
        {
            return ScareSightDistance(origin, target, throughGlass) >= Vector3.Distance(origin, target);
        }

        private float ScareSightDistance(Vector3 origin, Vector3 target, bool throughGlass)
        {
            Vector3 ray = target - origin;
            float clearDistance = ray.magnitude;
            if (clearDistance < .001f) return clearDistance;
            int hits = Physics.RaycastNonAlloc(origin, ray / clearDistance, sightHits,
                clearDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                var hit = sightHits[i].collider;
                // Even a stale broken-pane flag must not provide a projectile path.
                if (throughGlass && IsShatteredWindow(hit)) continue;
                var surface = hit.GetComponent<Renderer>();
                if (surface == null && (targets.ContainsKey(hit) || hit.transform.IsChildOf(visitor.transform))) continue;
                if (throughGlass && surface != null && (surface.sharedMaterial == clearPane || surface.sharedMaterial == rainPane ||
                    surface.sharedMaterial == streetPane)) continue;
                clearDistance = Mathf.Min(clearDistance, sightHits[i].distance);
            }
            return clearDistance;
        }

        private string LoseReserveMedicine(int amount, bool atOpening = false)
        {
            var available = new List<int>();
            for (int i = 0; i < ApothecaryShift.Medicines.Length; i++)
                if (!reserveStack.Contains(i) && shift.ReserveCount(i) > 0) available.Add(i);
            if (available.Count == 0) return null;
            int medicine = available[Random.Range(0, available.Count)];
            if (!shift.TryStealReserve(medicine, amount, out int stolen, atOpening)) return null;
            RefreshStock();
            return stolen + " × " + ApothecaryShift.Medicines[medicine].Code + " " +
                ApothecaryShift.Medicines[medicine].Name;
        }
    }
}
