using UnityEngine;

namespace HollowApothecary
{
    // Match the source through ordinary switch-off and scripted flickers, including
    // blackouts and blood-wall events that toggle the source directly.
    [DisallowMultipleComponent]
    public sealed class RackBounce144 : MonoBehaviour
    {
        private Light source, bounce;
        private float normalPower, referencePower;
        internal void Follow(Light original, Light reflected, float intensity)
        {
            source = original;
            bounce = reflected;
            normalPower = intensity;
            referencePower = Mathf.Max(.001f, original.intensity);
            Sync();
        }

        private void LateUpdate() => Sync();
        private void Sync()
        {
            if (bounce == null) return;
            bounce.enabled = source != null && source.isActiveAndEnabled;
            if (bounce.enabled)
                bounce.intensity = normalPower * Mathf.Clamp(source.intensity / referencePower, 0f, 1.5f);
        }
    }
}
