using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioSource shotAudio;
        private AudioClip indoorShot, outdoorShot, emptyCylinder;
        private Light muzzleLight;
        private float shotAt = -10f;

        private void BuildShotFeedback()
        {
            Transform gun = revolverInHand.transform;
            muzzleLight = Node("Short discharge light", gun, new Vector3(.151f, .021f, 0f)).AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.color = new Color32(255, 205, 132, 255);
            muzzleLight.renderMode = LightRenderMode.ForcePixel;
            muzzleLight.range = 2.4f;
            muzzleLight.shadows = LightShadows.None;
            muzzleLight.enabled = false;
        }

        private void SetupShotAudio()
        {
            shotAudio = AudioAt(roomCamera.transform, "Player weapon feedback", Vector3.zero, false);
            shotAudio.priority = 12;
            indoorShot = Resources.Load<AudioClip>("Effects/ShotInterior");
            outdoorShot = Resources.Load<AudioClip>("Effects/ShotExterior");
            emptyCylinder = Resources.Load<AudioClip>("Effects/EmptyClick");
        }

        private void PlayShot(float now)
        {
            Vector3 feet = controller.transform.position;
            shotAudio.PlayOneShot(InDispensary(feet) || InStockroom ? indoorShot : outdoorShot, .88f);
            shotAt = now;
            lightDipStarted = now;
        }

        private void AnimateShotFeedback(float now)
        {
            float age = now - shotAt;
            muzzleLight.enabled = ActiveGun && age < .062f;
            if (muzzleLight.enabled) muzzleLight.intensity = Mathf.Lerp(.95f, .17f, age / .062f);
            if (!ActiveGun) return;
            float kick = Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / .22f)) * Mathf.Exp(-age * 8f);
            revolverInHand.transform.localPosition = new Vector3(.21f, -.24f + kick * .036f, .51f - kick * .081f);
            revolverInHand.transform.localRotation = Quaternion.Euler(0f, -89f, 6f + kick * 18f);
        }
    }
}
