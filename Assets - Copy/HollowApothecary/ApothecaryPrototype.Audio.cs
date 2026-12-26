using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioClip glassOne, glassTwo, breathSting, breachSting;
        private AudioSource glassRain, gutterRain, atScare;
        private AudioLowPassFilter rainMuffle;
        private AudioClip audioTestTone;
        private const string VolumeSetting = "HollowApothecary.MasterVolume";
        private readonly AudioClip[] waterDrops = new AudioClip[5];
        private float nextGlassDrop, nextGutterDrop;

        private void SetupAudio()
        {
            effects = AudioAt(roomCamera.transform, "Player feedback and audio test", Vector3.zero, false);
            effects.ignoreListenerPause = true;
            effects.priority = 28;
            audioTestTone = Sound("Output test chime", 570f, 850f, .58f, 4f, true);
            atDoor = AudioAt(room.transform, "Geluid aan de deur", Entrance + Vector3.up * 1.4f, true);
            atCounter = AudioAt(room.transform, "Geluid aan de balie", VisitorAtDesk + Vector3.up * 1.25f, true);
            atThreat = AudioAt(room.transform, "Geluid bij de insluiper", Vector3.zero, true);
            atDoor.minDistance = 2.5f;
            atCounter.minDistance = 2.1f;
            atThreat.minDistance = 2.2f;
            atDoor.priority = atCounter.priority = atThreat.priority = 52;
            ambience = AudioAt(room.transform, "Rain on the street", new Vector3(.52f, 1.22f, 4.83f), true);
            ambience.spatialBlend = .67f;
            ambience.minDistance = 3.2f;
            rainMuffle = ambience.gameObject.AddComponent<AudioLowPassFilter>();
            rainMuffle.cutoffFrequency = 3700f;
            rainMuffle.lowpassResonanceQ = .75f;
            glassRain = AudioAt(room.transform, "Rain hitting window", WorkroomTap, true);
            gutterRain = AudioAt(room.transform, "Gutter in the alley", new Vector3(5.19f, .58f, -3.2f), true);
            atScare = AudioAt(room.transform, "Scare accents", Vector3.zero, true);
            dialogueVoice = AudioAt(room.transform, "Customer speech", VisitorAtDesk + Vector3.up * 1.65f, true);
            dialogueVoice.spatialBlend = .38f;
            dialogueVoice.minDistance = 2.85f;
            dialogueVoice.priority = 38;
            customerCough = MakeCustomerCough();
            for (int i = 0; i < syllables.Length; i++) syllables[i] = SpeechSyllable(i);
            for (int i = 0; i < waterDrops.Length; i++) waterDrops[i] = WaterDrop(i);
            breathSting = MakeScare(false);
            breachSting = MakeScare(true);
            SetupDoorAudio();
            BuildReactionAudio();
            BuildListeningAudio();
            SetupPowerAudio();
            SetupScareAudio();
            SetupCounterBellAudio();
            SetupNightAudio();
            SetupNightHorrorAudio();
            SetupTitleAudio();
            phoneAudio.minDistance = 2.4f;
            phoneAudio.priority = 45;
            SetupBlackShapeAudio();
            atBottle = AudioAt(room.transform, "Sound of a bottle at the hatch", BottleRest, true);
            atBottle.minDistance = 1.22f;
            atBottle.maxDistance = 10.5f;
            bottleScrape = MakeBottleScrape();
            doorbell = Sound("Deurbel", 674, 1102, .72f, 11f);
            tap = RecordedEffect("HA82/Click");
            glassOne = RecordedEffect("HA79/WindowSingle");
            glassTwo = RecordedEffect("HA79/WindowDouble");
            hit = Sound("Dreun", 43, 68, .74f, 12f);
            latch = Sound("Metaal", 150, 260, .21f, 34f);
            SetupFieldAudio();
            ambience.clip = Resources.Load<AudioClip>("Effects/RecordedRain") ?? RainLoop();
            ambience.loop = true;
            ambience.volume = .52f;
            ambience.Play();
            ApplyAudioSettings();
        }

        private static AudioSource AudioAt(Transform parent, string title, Vector3 position, bool spatial)
        {
            AudioSource source = Node(title, parent, position).AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? .9f : 0f;
            source.minDistance = 1.6f;
            source.maxDistance = 16f;
            source.dopplerLevel = 0;
            return source;
        }

        private void RestoreAudioSettings()
        {
            AudioListener.pause = false;
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeSetting, .92f));
            sound = masterVolume > .001f;
            AudioListener.volume = masterVolume;
        }

        private void ChangeAudioVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            sound = masterVolume > .001f;
            PlayerPrefs.SetFloat(VolumeSetting, masterVolume);
            ApplyAudioSettings();
        }

        private void ApplyAudioSettings()
        {
            AudioListener.volume = sound ? masterVolume : 0f;
            UpdateSound();
        }

        private void PlayAudioTest()
        {
            if (!sound || masterVolume <= .001f) ChangeAudioVolume(.75f);
            AudioListener.pause = false;
            ApplyAudioSettings();
            effects.PlayOneShot(audioTestTone, .85f);
        }

        private void UpdateSound()
        {
            frontVoice.Source.mute = staffVoice.Source.mute = stockVoice.Source.mute = disposalVoice.Source.mute = !sound;
            titleAudio.mute = phoneAudio.mute = roomReportAudio.mute = scenarioAudio.mute = ventAudio.mute =
                ambience.mute = effects.mute = atDoor.mute = atCounter.mute = atThreat.mute =
                glassRain.mute = gutterRain.mute =
                atScare.mute = dialogueVoice.mute = atBottle.mute = reactionVoice.mute = fromAnnex.mute =
                leftTestSource.mute = rightTestSource.mute = listeningSource.mute = generatorAudio.mute = safeScareAudio.mute = counterBellAudio.mute = generatorEffects.mute =
                shadowFootsteps.mute = stockroomTheftAudio.mute = shotAudio.mute =
                exteriorWind.mute = stormThunder.mute = creaturePassby.mute = shadowSting.mute = shadowApproach.mute = !sound;
        }

        private AudioClip Sound(string title, float low, float high, float duration, float decay, bool repeated = false)
        {
            const int rate = 22050;
            var data = new float[Mathf.CeilToInt(rate * duration)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float age = repeated && t > .43f ? t - .43f : repeated && t > .23f ? t - .23f : t;
                float envelope = Mathf.Clamp01(age * 125f) * Mathf.Exp(-age * decay);
                data[i] = envelope * (.53f * Mathf.Sin(age * low * Mathf.PI * 2) +
                    .31f * Mathf.Sin(age * high * Mathf.PI * 2));
            }
            var clip = AudioClip.Create(title, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            runtimeAssets.Add(clip);
            return clip;
        }

        // The hinge carries the sound, regardless of who moved the door.
        private sealed class DoorVoice
        {
            public AudioSource Source;
            public bool Opening;
        }

        private DoorVoice frontVoice, staffVoice, stockVoice, disposalVoice;
        private AudioClip doorOpenClip, doorCloseClip, woodImpact;
        private readonly AudioClip[] doorCreaks = new AudioClip[4];
        private readonly System.Random doorRandom = new System.Random();
        private const double DoorCreakChance = .40;

        private AudioClip RecordedEffect(string path)
        {
            AudioClip clip = Resources.Load<AudioClip>("Effects/" + path);
            if (clip != null) return clip;
            Debug.LogWarning("Missing audio in Resources/Effects/" + path);
            // Keep the game playable on an incomplete installation.
            clip = AudioClip.Create("Missing " + path, 128, 1, 44100, false);
            runtimeAssets.Add(clip);
            return clip;
        }

        private DoorVoice MakeDoorVoice(Transform hinge)
        {
            AudioSource source = AudioAt(hinge, "Door movement", Vector3.up * 1.12f, true);
            source.minDistance = 1.85f;
            source.maxDistance = 13f;
            source.rolloffMode = AudioRolloffMode.Linear;
            return new DoorVoice { Source = source };
        }

        private void SetupDoorAudio()
        {
            doorOpenClip = RecordedEffect("HA82/Open");
            doorCloseClip = RecordedEffect("HA82/Close");
            woodImpact = RecordedEffect("HA82/Wood");
            for (int i = 0; i < doorCreaks.Length; ++i)
                doorCreaks[i] = RecordedEffect("HA82/Creak" + (i + 1));
            frontVoice = MakeDoorVoice(frontDoor.Pivot);
            staffVoice = MakeDoorVoice(staff.Pivot);
            stockVoice = MakeDoorVoice(stockroomDoor);
            disposalVoice = MakeDoorVoice(disposalDoor);
        }

        private static void ResetDoorVoice(DoorVoice voice)
        {
            if (voice == null) return;
            voice.Source.Stop();
            voice.Opening = false;
        }

        private void SoundDoorMovement(DoorVoice voice, float before, float after)
        {
            // The staff door opens in the opposite direction. A blocked door
            // keeps its previous angle and must not retrigger on every frame.
            float from = Mathf.Abs(before), to = Mathf.Abs(after);
            if (from == to || voice == null) return;
            if (to > from)
            {
                if (voice.Opening) return;
                voice.Opening = true;
                voice.Source.Stop();
                voice.Source.PlayOneShot(doorOpenClip, .70f);
                if (doorRandom.NextDouble() < DoorCreakChance)
                    voice.Source.PlayOneShot(doorCreaks[doorRandom.Next(doorCreaks.Length)], .46f);
                return;
            }
            if (voice.Opening) voice.Source.Stop();
            voice.Opening = false;
            // MoveTowards reaches zero exactly, even after a blocked swing.
            if (to == 0f) voice.Source.PlayOneShot(doorCloseClip, .53f);
        }

        private void UpdateWeatherAudio()
        {
            bool hearingFocus = ListeningTestActive && Time.time < trialLockUntil;
            float focus = hearingFocus ? .37f : dialogueVoice.isPlaying ? .48f : 1f;
            bool inside = InDispensary(controller.transform.position) || InStockroom;
            float amount = inside ? (frontDoor.Shut ? .32f : .44f) : .57f;
            ambience.volume = Mathf.MoveTowards(ambience.volume, amount * focus, Time.deltaTime * 1.2f);
            rainMuffle.cutoffFrequency = Mathf.MoveTowards(rainMuffle.cutoffFrequency, inside ? 1650f : 3900f, Time.deltaTime * 4800f);
            glassRain.volume = gutterRain.volume = focus;
            UpdateFieldAudio(inside, focus);
            if (Time.time >= nextGlassDrop)
            {
                glassRain.pitch = Random.Range(.91f, 1.08f);
                glassRain.PlayOneShot(waterDrops[Random.Range(0, 3)], Random.Range(.11f, .24f));
                nextGlassDrop = Time.time + Random.Range(.58f, 2.9f);
            }
            if (Time.time >= nextGutterDrop)
            {
                gutterRain.pitch = Random.Range(.82f, 1.09f);
                gutterRain.PlayOneShot(waterDrops[Random.Range(3, 5)], Random.Range(.14f, .26f));
                nextGutterDrop = Time.time + Random.Range(1.7f, 5.8f);
            }
        }

        private void AccentScare(Vector3 position, bool breach)
        {
            atScare.transform.position = position;
            atScare.PlayOneShot(breach ? breachSting : breathSting, breach ? .43f : .34f);
        }

        private AudioClip RainLoop()
        {
            const int rate = 24000, seconds = 29;
            var samples = new float[rate * seconds];
            var random = new System.Random(1907);
            float fine = 0f, wash = 0f, rumble = 0f;
            // Warm up the filters with the tail of the same noise sequence to keep the loop continuous.
            int preroll = rate / 4;
            var noise = new float[samples.Length];
            for (int i = 0; i < noise.Length; i++) noise[i] = (float)random.NextDouble() * 2f - 1f;
            for (int i = -preroll; i < samples.Length; i++)
            {
                float raw = noise[(i + samples.Length) % samples.Length];
                fine += (raw - fine) * .46f;
                wash += (raw - wash) * .16f;
                rumble += (raw - rumble) * .018f;
                if (i < 0) continue;
                float phase = i * (2f * Mathf.PI / samples.Length);
                float drift = .84f + Mathf.Sin(phase * 3f) * .084f + Mathf.Sin(phase * 7f + .7f) * .070f;
                samples[i] = ((wash - rumble) * .53f + (fine - wash) * .09f + rumble * .23f) * drift;
            }
            for (int i = 0; i < 2250; i++)
            {
                int start = random.Next(samples.Length);
                float weight = .028f + (float)random.NextDouble() * .072f;
                float falloff = .991f - (float)random.NextDouble() * .015f;
                float band = 0f, tail = 1f;
                for (int k = 0; k < 340; k++)
                {
                    band += ((float)random.NextDouble() * 2f - 1f - band) * .237f;
                    float envelope = Mathf.Min(1f, k * .038f) * tail * Mathf.Min(1f, (340 - k) * .09f);
                    samples[(start + k) % samples.Length] += band * envelope * weight;
                    tail *= falloff;
                }
            }
            return MakeClip("Steady rain on wet paving", samples, rate);
        }

        private AudioClip WaterDrop(int variation)
        {
            const int rate = 22050;
            var samples = new float[rate / 4];
            bool gutter = variation >= 3;
            var random = new System.Random(811 + variation * 37);
            float phase = 0;
            float damped = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float age = i / (float)rate;
                float frequency = (gutter ? 495f : 850f) + variation * 49f;
                phase += Mathf.PI * 2f * (frequency + (gutter ? 1120f : -420f) * age) / rate;
                damped += ((float)random.NextDouble() * 2f - 1f - damped) * .22f;
                float attack = Mathf.SmoothStep(0f, 1f, age / .008f);
                float splash = damped * Mathf.Exp(-age * (gutter ? 42f : 71f));
                float tone = Mathf.Sin(phase) * Mathf.Exp(-age * (gutter ? 67f : 98f));
                samples[i] = attack * (tone * (gutter ? .14f : .073f) + splash * .24f);
            }
            return MakeClip(gutter ? "Gutter drop" : "Small drop on glass", samples, rate);
        }

        private AudioClip MakeScare(bool breach)
        {
            const int rate = 24000;
            var samples = new float[(int)(rate * (breach ? .78f : .56f))];
            var random = new System.Random(breach ? 4892 : 4891);
            float previous = 0, phase1 = 0, phase2 = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float ratio = i / (float)samples.Length;
                float noise = (float)random.NextDouble() * 2 - 1;
                previous += (noise - previous) * .18f;
                float pulse = Mathf.Sin(Mathf.PI * ratio) * Mathf.Exp(-t * (breach ? 2f : 3f));
                phase1 += Mathf.PI * 2f * ((breach ? 117 : 201) + 67 * ratio - 100 * ratio * ratio) / rate;
                phase2 += Mathf.PI * 2f * ((breach ? 164 : 309) - 89 * ratio + Mathf.Sin(t * 32) * 8) / rate;
                samples[i] = pulse * (Mathf.Sin(phase1) * .35f + Mathf.Sin(phase2) * .22f + previous * .47f);
            }
            return MakeClip(breach ? "Short scrape at the breach" : "Breath at the window", samples, rate);
        }

        private AudioClip MakeCounterSting()
        {
            const int rate = 24000;
            var wave = new float[(int)(rate * .48f)];
            float ragged = 0f;
            var noise = new System.Random(607);
            for (int i = 0; i < wave.Length; i++)
            {
                float t = i / (float)rate;
                float hiss = (float)noise.NextDouble() * 2f - 1f;
                ragged = Mathf.Lerp(ragged, hiss, .41f);
                float attack = Mathf.Clamp01(t / .005f);
                float knock = Mathf.Exp(-t * 20f) * Mathf.Sin(2f * Mathf.PI * (148f * t - 67f * t * t));
                float scrape = Mathf.Exp(-t * 10f) * (
                    Mathf.Sin(2f * Mathf.PI * (509f * t - 181f * t * t)) * .16f + ragged * .38f);
                wave[i] = attack * (.47f * knock + scrape);
            }
            return MakeClip("Sudden breath behind the customer", wave, rate);
        }

        private AudioClip MakeClip(string title, float[] samples, int rate)
        {
            var clip = AudioClip.Create(title, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            runtimeAssets.Add(clip);
            return clip;
        }
    }
}
