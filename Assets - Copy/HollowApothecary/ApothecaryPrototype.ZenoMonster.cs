using UnityEngine;
namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private static Transform ShadowBone(Transform[] skeleton, string boneName)
        {
            foreach (Transform bone in skeleton) if (bone.name == boneName) return bone;
            throw new System.IO.InvalidDataException("The creature rig is missing bone: " + boneName);
        }

        private static Vector3 ShadowFacePoint(Transform skull) =>
            skull.TransformPoint(new Vector3(0f, .140f, -.185f));

        private int shadowAimIndex;
        private void LookTowardPlayer(Transform skull)
        {
            Vector3 local = skull.InverseTransformDirection(roomCamera.transform.position - skull.position);
            // Keep the original direction when the player is behind the actor.
            if (local.z >= -.01f) return;
            float yaw = Mathf.Clamp(Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg, -32f, 32f);
            float pitch = Mathf.Clamp(Mathf.Atan2(local.y, Mathf.Sqrt(local.x*local.x + local.z*local.z)) * Mathf.Rad2Deg, -15f, 15f);
            skull.localRotation *= Quaternion.Euler(pitch, yaw, 0f);
        }

        private static Bounds ShadowPoseBounds(string animation)
        {
            switch (animation)
            {
                case "Idle": return new Bounds(new Vector3(-0.00204f, 1.15890f, 0.00805f), new Vector3(1.67019f, 2.47781f, 0.85711f));
                case "Walk": return new Bounds(new Vector3(0.00017f, 1.13000f, 0.02495f), new Vector3(1.52255f, 2.42002f, 1.38680f));
                case "EscapeRun": return new Bounds(new Vector3(0.00016f, 1.07787f, 0.02811f), new Vector3(1.38048f, 2.31576f, 1.66148f));
                case "DoorWalk": return new Bounds(new Vector3(-0.00270f, 1.05949f, 0.02771f), new Vector3(0.98542f, 2.27900f, 1.39230f));
                case "Peek": return new Bounds(new Vector3(0.00553f, 1.15796f, 0.00806f), new Vector3(1.78168f, 2.52594f, 1.05707f));
                case "Window": return new Bounds(new Vector3(0.00553f, 1.15796f, 0.00806f), new Vector3(1.78167f, 2.52593f, 1.05707f));
                case "Crouch": return new Bounds(new Vector3(0.00002f, 1.17045f, -0.05291f), new Vector3(1.67621f, 2.50091f, 0.98088f));
                case "Grab": return new Bounds(new Vector3(-0.00304f, 1.15525f, -0.29262f), new Vector3(1.65628f, 2.47052f, 1.45843f));
                case "Pounce": return new Bounds(new Vector3(-0.00047f, 1.12799f, -0.21985f), new Vector3(1.66689f, 2.41600f, 1.50129f));
                case "WindowPeek": return new Bounds(new Vector3(-0.00048f, 1.03792f, -0.06367f), new Vector3(1.53204f, 2.28586f, 1.20212f));
                case "WindowDuck": return new Bounds(new Vector3(0.00256f, 1.03836f, -0.06366f), new Vector3(1.53599f, 2.28672f, 1.20214f));
                case "LowEscape": return new Bounds(new Vector3(0.00024f, 0.94712f, 0.01092f), new Vector3(1.36823f, 2.05426f, 1.66171f));
                default: return new Bounds(Vector3.up * 1.15f, new Vector3(1.8f, 2.5f, 2f));
            }
        }

        private static Vector3 ShadowOutsidePosition(Vector3 position, Quaternion rotation, string animation, bool side)
        {
            Vector3 normal = side ? Vector3.right : Vector3.forward;
            Vector3 localNormal = Quaternion.Inverse(rotation) * normal;
            Bounds bounds = ShadowPoseBounds(animation);
            Vector3 magnitude = new Vector3(Mathf.Abs(localNormal.x), Mathf.Abs(localNormal.y), Mathf.Abs(localNormal.z));
            float nearest = Vector3.Dot(localNormal, bounds.center) - Vector3.Dot(magnitude, bounds.extents);
            float plane = side ? 4.72f : 4.82f;
            float required = plane + .10f - Vector3.Dot(normal, position) - nearest;
            return position + normal * Mathf.Max(0f, required);
        }

        private static void KeepShadowOutside(Transform actor, string animation, bool side) =>
            actor.position = ShadowOutsidePosition(actor.position, actor.rotation, animation, side);
    }
}
