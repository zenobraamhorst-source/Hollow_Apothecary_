using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private AudioClip customerCough, imitationCough, playingCough;
        private float[] humanCoughEnvelope, imitationCoughEnvelope, playingCoughEnvelope;
        private Visit coughOwner;
        private float coughPlaybackAt;
        private const float CoughEnvelopeStep = .025f;
        private float coughStartedAt = -1f, coughEndsAt = -1f;

        private void UpdateCoughExam()
        {
            if (!examRunning || activeExam != Exam.Cough || !CanExamine ||
                (coughOwner != null && coughOwner != visibleVisitor))
            {
                if (playingCough != null && dialogueVoice != null && customerLine == null)
                    dialogueVoice.Stop();
                coughStartedAt = coughEndsAt = -1f;
                playingCough = null;
                coughOwner = null;
                return;
            }
            if (coughStartedAt > 0f && Time.time >= coughStartedAt)
            {
                coughStartedAt = -1f;
                bool human = visibleVisitor != null && visibleVisitor.Kind == VisitorKind.Human;
                playingCough = human ? customerCough : imitationCough;
                playingCoughEnvelope = human ? humanCoughEnvelope : imitationCoughEnvelope;
                if (playingCough == null) return;
                coughOwner = visibleVisitor;
                coughPlaybackAt = Time.time;
                coughEndsAt = Time.time + playingCough.length;
                dialogueVoice.Stop();
                dialogueVoice.transform.position = head.position;
                dialogueVoice.pitch = 1f;
                dialogueVoice.PlayOneShot(playingCough, .86f);
            }
            if (playingCough != null) dialogueVoice.transform.position = head.position;
            if (coughEndsAt < 0f || Time.time < coughEndsAt) return;
            // A replay request restarts the sample instead of completing the test early.
            if (coughStartedAt > 0f) return;
            completedExams.Add(Exam.Cough);
            coughEndsAt = -1f;
            playingCough = null;
            coughOwner = null;
        }

        private float CoughJaw()
        {
            if (playingCough == null || coughEndsAt <= Time.time) return 0f;
            float elapsed = Mathf.Max(0f, Time.time - coughPlaybackAt);
            if (playingCoughEnvelope == null || playingCoughEnvelope.Length == 0)
            {
                float t = Mathf.Clamp01(elapsed / playingCough.length);
                return Mathf.Abs(Mathf.Sin(Mathf.PI * t * 2f)) * .39f;
            }
            float frame = elapsed / CoughEnvelopeStep;
            int i = Mathf.Clamp(Mathf.FloorToInt(frame), 0, playingCoughEnvelope.Length - 1);
            int next = Mathf.Min(i + 1, playingCoughEnvelope.Length - 1);
            return Mathf.Lerp(playingCoughEnvelope[i], playingCoughEnvelope[next], frame - Mathf.Floor(frame));
        }

        private static float[] BuildCoughEnvelope(AudioClip clip)
        {
            if (clip == null) return null;
            var samples = new float[clip.samples * clip.channels];
            if (!clip.GetData(samples, 0)) return null;
            int step = Mathf.Max(1, Mathf.RoundToInt(clip.frequency * CoughEnvelopeStep)) * clip.channels;
            var envelope = new float[(samples.Length + step - 1) / step];
            for (int i = 0; i < envelope.Length; i++)
            {
                int end = Mathf.Min(samples.Length, (i + 1) * step);
                float energy = 0f;
                for (int j = i * step; j < end; j++) energy += samples[j] * samples[j];
                float rms = Mathf.Sqrt(energy / Mathf.Max(1, end - i * step));
                envelope[i] = Mathf.Clamp01((rms - .012f) * 5.2f) * .46f;
            }
            return envelope;
        }

        private AudioClip MakeCustomerCough()
        {
            AudioClip real = Resources.Load<AudioClip>("Effects/CustomerCoughReal");
            imitationCough = Resources.Load<AudioClip>("Effects/CustomerCoughFake");
            if (real == null) real = MakeFallbackCough();
            if (imitationCough == null) imitationCough = real;
            humanCoughEnvelope = BuildCoughEnvelope(real);
            imitationCoughEnvelope = BuildCoughEnvelope(imitationCough);
            return real;
        }

        private AudioClip MakeFallbackCough()
        {
            const int rate = 24000;
            var wave = new float[(int)(rate * .87f)];
            var random = new System.Random(7643);
            float low = 0f;
            for (int i = 0; i < wave.Length; i++)
            {
                float t = (float)i / rate;
                float air = (float)random.NextDouble() * 2f - 1f;
                low = low * .91f + air * .09f;
                float attack = Mathf.Exp(-Mathf.Pow((t - .12f) / .064f, 2f)) +
                    .57f * Mathf.Exp(-Mathf.Pow((t - .39f) / .091f, 2f));
                float end = Mathf.Clamp01(t * 27f) * Mathf.Clamp01((.87f - t) * 12f);
                wave[i] = end * attack * (.39f * (air - low) + .21f * Mathf.Sin(t * (620f - 153f * t)));
            }
            return MakeClip("Dry double cough", wave, rate);
        }
    }
}
