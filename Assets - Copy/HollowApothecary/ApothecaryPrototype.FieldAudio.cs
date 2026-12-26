using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioSource exteriorWind, stormThunder, creaturePassby, shadowSting, shadowApproach;
        private AudioLowPassFilter thunderMuffle, passbyMuffle;
        private readonly AudioClip[] thunderClips = new AudioClip[2];
        private readonly System.Random weatherRandom = new System.Random();
        private float exteriorWindBlend, nextStormThunder;
        private int lastThunder = -1;

        private void SetupFieldAudio()
        {
            exteriorWind = AudioAt(roomCamera.transform, "Wind rising outside the pharmacy", Vector3.zero, false);
            exteriorWind.clip = Resources.Load<AudioClip>("Effects/OutsideWind");
            exteriorWind.loop = true;
            exteriorWind.priority = 142;
            exteriorWind.volume = 0f;

            stormThunder = AudioAt(room.transform, "Distant storm behind the trees", new Vector3(3.2f, 4.1f, 13.2f), true);
            stormThunder.spatialBlend = .42f;
            stormThunder.minDistance = 11f;
            stormThunder.maxDistance = 39f;
            stormThunder.rolloffMode = AudioRolloffMode.Linear;
            stormThunder.priority = 121;
            thunderMuffle = stormThunder.gameObject.AddComponent<AudioLowPassFilter>();
            thunderMuffle.cutoffFrequency = 820f;
            thunderMuffle.lowpassResonanceQ = .78f;
            thunderClips[0] = Resources.Load<AudioClip>("Effects/StormThunderNear");
            thunderClips[1] = Resources.Load<AudioClip>("Effects/StormThunderFar");

            creaturePassby = AudioAt(room.transform, "Creature leap and near miss", Vector3.zero, true);
            creaturePassby.clip = Resources.Load<AudioClip>("Effects/CreaturePassby");
            creaturePassby.minDistance = 2.45f;
            creaturePassby.maxDistance = 13f;
            creaturePassby.rolloffMode = AudioRolloffMode.Linear;
            creaturePassby.priority = 27;
            passbyMuffle = creaturePassby.gameObject.AddComponent<AudioLowPassFilter>();
            passbyMuffle.lowpassResonanceQ = .75f;
            shadowSting = AudioAt(roomCamera.transform, "Supplied jump scare at the player", Vector3.zero, false);
            shadowSting.clip = Resources.Load<AudioClip>("Effects/ShadowJumpscare62");

            shadowSting.spatialBlend = 0f;
            shadowSting.priority = 0;
            shadowSting.bypassEffects = true;
            shadowSting.bypassListenerEffects = true;
            shadowSting.volume = .94f;

            shadowApproach = AudioAt(room.transform, "Black Shape breathing in the dark", Vector3.zero, true);
            shadowApproach.clip = Resources.Load<AudioClip>("Effects/ShadowApproachBreath62");
            shadowApproach.loop = true;
            shadowApproach.spatialBlend = 1f;
            shadowApproach.minDistance = .45f;
            shadowApproach.maxDistance = 1.65f;
            shadowApproach.rolloffMode = AudioRolloffMode.Linear;
            shadowApproach.priority = 16;
            shadowApproach.playOnAwake = false;
            shadowApproach.volume = 0f;
        }

        private void ResetFieldAudio()
        {
            exteriorWindBlend = 0f;
            exteriorWind.volume = 0f;
            exteriorWind.Stop();
            stormThunder.Stop();
            creaturePassby.Stop();
            shadowSting.Stop();
            StopShadowApproachLoop();
            nextStormThunder = Time.time + 18f + (float)weatherRandom.NextDouble() * 15f;
            lastThunder = -1;
        }

        private void UpdateFieldAudio(bool inside, float focus)
        {
            Vector3 feet = controller.transform.position;
            bool outside = !OnTitle && !inside && (feet.z > 4.79f || Mathf.Abs(feet.x) > WorkroomWall + .24f);
            exteriorWindBlend = Mathf.MoveTowards(exteriorWindBlend, outside ? 1f : 0f, Time.deltaTime / (outside ? 7f : 2.2f));
            exteriorWind.volume = Mathf.SmoothStep(0f, .29f, exteriorWindBlend) * focus;
            if (exteriorWindBlend > 0f && exteriorWind.clip != null && !exteriorWind.isPlaying) exteriorWind.Play();
            if (exteriorWindBlend <= 0f && exteriorWind.isPlaying) exteriorWind.Stop();

            stormThunder.volume = Mathf.MoveTowards(stormThunder.volume, (inside ? .26f : .52f) * focus, Time.deltaTime * .95f);
            thunderMuffle.cutoffFrequency = Mathf.MoveTowards(thunderMuffle.cutoffFrequency, inside ? 935f : 4600f, Time.deltaTime * 3100f);
            if (OnTitle || focus < .71f || Time.time < nextStormThunder || stormThunder.isPlaying) return;

            int selection = lastThunder < 0 ? weatherRandom.Next(thunderClips.Length) : 1 - lastThunder;
            lastThunder = selection;
            nextStormThunder = Time.time + 42f + (float)weatherRandom.NextDouble() * 30f;
            var clip = thunderClips[selection];
            if (clip == null) return;
            stormThunder.PlayOneShot(clip, selection == 0 ? .70f : .57f);
        }

        private void StopShadowApproachLoop()
        {
            if (shadowApproach == null) return;
            shadowApproach.volume = 0f;
            if (shadowApproach.isPlaying) shadowApproach.Stop();
        }

        private void UpdateShadowApproachLoop(Vector3 position, bool active, float closeness)
        {
            if (shadowApproach == null || shadowApproach.clip == null) return;
            if (!active)
            {
                StopShadowApproachLoop();
                return;
            }
            shadowApproach.transform.position = position + Vector3.up * 1.55f;
            shadowApproach.pitch = 1f;
            shadowApproach.volume = Mathf.MoveTowards(shadowApproach.volume, Mathf.Clamp01(closeness) * .16f, Time.deltaTime*.65f);
            if (!shadowApproach.isPlaying)
            {
                shadowApproach.time = 0f;
                shadowApproach.Play();
            }
        }

        private void PlayShadowSting()
        {
            StopShadowApproachLoop();
            if (shadowSting == null || shadowSting.clip == null) return;
            shadowSting.Stop();
            shadowSting.time = 0f;
            shadowSting.Play();
        }

        private void PlayCreaturePassby(Vector3 position, bool throughGlass = false)
        {
            if (creaturePassby.clip == null)
            {
                AccentScare(position, false);
                return;
            }
            creaturePassby.Stop();
            creaturePassby.transform.position = position;
            creaturePassby.spatialBlend = throughGlass ? .91f : .61f;
            passbyMuffle.cutoffFrequency = throughGlass ? 3900f : 8600f;
            creaturePassby.volume = throughGlass ? .37f : .68f;
            creaturePassby.Play();
        }
    }
}
