using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        // Spatial effects are shared by other scares. No returning attacker is spawned.
        private AudioSource atThreat;

        private void ResetThreatAudio91()
        {
            if (atThreat != null) atThreat.Stop();
        }

        private void ThreatSound(AudioClip clip, float volume, Vector3 position)
        {
            atThreat.transform.position = position;
            atThreat.PlayOneShot(clip, volume);
        }
    }
}
