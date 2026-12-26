using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private GameObject mopStand;
        private Collider bodyDropTarget, mopPickup;
        private Vector3 mopWallPosition, gripHome;
        private Quaternion mopWallRotation;
        private Transform mopSocket;
        private const float GripHeight = .78f, HeldMopScale = .72f;
        private bool mopHeld;
        private int moppingBody = -1;
        private float mopAt;

        private void BuildMop()
        {
            mopStand = BuildMopModel(room.transform, new Vector3(4.24f, .03f, -.74f));
            mopStand.transform.localRotation = Quaternion.Euler(-9f, 0f, -8f);
            mopWallPosition = mopStand.transform.localPosition;
            mopWallRotation = mopStand.transform.localRotation;
            gripHome = playerGrip.transform.localPosition;
            mopSocket = Node("Mop grip socket", playerGrip.transform, new Vector3(.003f,.017f,.009f)).transform;
            mopPickup = HitArea("Take wall mop", mopStand.transform, Vector3.up * .73f,
                new Vector3(.28f, 1.33f, .29f), ActionAt.Mop);
        }

        private GameObject BuildMopModel(Transform parent, Vector3 position)
        {
            GameObject mop = Node("Cotton floor mop", parent, position);
            Shape("Mop handle", PrimitiveType.Cylinder, mop.transform, new Vector3(0f, .77f, 0f),
                new Vector3(.037f, .642f, .037f), wood);
            Cube("Mop head", mop.transform, new Vector3(0f, .086f, 0f), new Vector3(.23f, .055f, .12f), iron);
            for (int i = 0; i < 9; i++)
                Shape("Cotton strand", PrimitiveType.Capsule, mop.transform,
                    new Vector3((i - 4) * .024f, .034f, Mathf.Sin(i) * .027f),
                    new Vector3(.032f, .034f, .084f), paperStock);
            return mop;
        }

        private void TakeMop()
        {
            if (mopHeld || pockets[1-selectedSlot].Mop || !EnsureInventorySpace()) return;
            StopItemPhysics(mopStand);
            mopHeld = true;
            mopPickup.enabled = false;
            playerGrip.SetActive(true);
            playerGrip.transform.localPosition = new Vector3(.195f, -.155f, .43f);
            mopSocket.localRotation = Quaternion.Euler(-83f, -4f, 12f);
            // The socket rotates about the shaft at palm height. The cotton head stays out in front.
            mopStand.transform.SetParent(mopSocket, false);
            mopStand.transform.localScale = Vector3.one * HeldMopScale;
            mopStand.transform.localRotation = Quaternion.identity;
            mopStand.transform.localPosition = Vector3.down * (GripHeight * HeldMopScale);
            SetViewModelCasting(mopStand, false);
            handItem = mopStand;
            foreach (BodyRecord entry in bodies)
                if (entry.FallAt < 0 && entry.Blood.activeSelf) entry.StainTarget.enabled = true;
        }

        private void ResetMop()
        {
            if (!mopHeld) return;
            mopHeld = false;
            moppingBody = -1;
            handItem = null; // ClearHand destroys disposable held items; this mop is the reusable world prop.
            mopStand.transform.SetParent(room.transform, false);
            mopStand.transform.localPosition = mopWallPosition;
            mopStand.transform.localRotation = mopWallRotation;
            mopStand.transform.localScale = Vector3.one;
            playerGrip.transform.localPosition = gripHome;
            mopPickup.enabled = true;
            SetViewModelCasting(mopStand, true);
            foreach (BodyRecord entry in bodies) entry.StainTarget.enabled = false;
        }

        private void StartMopping(int index)
        {
            if (!mopHeld || moppingBody >= 0 || !bodies[index].Blood.activeSelf) return;
            moppingBody = index;
            mopAt = Time.time;
            effects.PlayOneShot(latch, .18f);
        }

        private void AnimateMop()
        {
            if (!mopHeld || moppingBody < 0) return;
            float age = Mathf.Clamp01((Time.time - mopAt) / 1.05f);
            float sweep = Mathf.Sin(age * 4f * Mathf.PI) * Mathf.Sin(age * Mathf.PI);
            mopSocket.localRotation = Quaternion.Euler(-83f + sweep * 10f, -4f + sweep * 21f, 12f);
            if (age < 1f) return;
            BodyRecord entry = bodies[moppingBody];
            entry.StainTarget.enabled = false;
            entry.Blood.SetActive(false);
            moppingBody = -1;
            Say("Blood cleaned up.", 1.8f);
        }
    }
}
