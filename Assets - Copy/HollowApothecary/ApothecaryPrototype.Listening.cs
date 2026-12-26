using UnityEngine;

namespace HollowApothecary
{
    public sealed partial class ApothecaryPrototype
    {
        private enum TestSide { Right, Left }
        private enum HearingReply { Right, Left, FaintLeft }
        private AudioSource leftTestSource, rightTestSource, listeningSource;
        private AudioClip hearingTap, breathingClose, breathingFar, breathingDelayed, breathingExtra;
        private AudioClip remnantFlesh;
        private GameObject stethoscope;
        private TestSide nextListeningSide, testedSide;
        private float hearingReplyAt = -1, prematureReplyAt = -1, listeningStarted = -10;
        private float trialLockUntil, breathingExtraAt = -1, trialFinishesAt = -1;
        private float hearingGestureAt = -10f;
        private HearingReply hearingGesture;
        private bool ListeningBusy => hearingReplyAt >= 0 || Time.time < trialLockUntil;
        private bool HearingActive => examRunning && activeExam == Exam.Hearing && VisitorReachable;
        private bool BreathListeningActive => examRunning && activeExam == Exam.Breath && VisitorReachable;
        private bool ListeningTestActive => HearingActive || BreathListeningActive;

        private void BuildListeningAudio()
        {
            // The customer faces -Z, so positive world X is their left as seen from across the counter.
            rightTestSource = AudioAt(room.transform, "Tap on the patient's right", VisitorAtDesk + new Vector3(-.56f, 1.51f, -.22f), true);
            leftTestSource = AudioAt(room.transform, "Tap on the patient's left", VisitorAtDesk + new Vector3(.56f, 1.51f, -.22f), true);
            rightTestSource.minDistance = leftTestSource.minDistance = 1.1f;
            listeningSource = AudioAt(roomCamera.transform, "Stethoscope earpieces", Vector3.zero, false);
            hearingTap = Sound("Short test click", 460, 920, .166f, 34f);
            remnantFlesh = Resources.Load<AudioClip>("Effects/HA86/RemnantFlesh");
            if (remnantFlesh == null)
            {
                Debug.LogWarning("Missing RemnantFlesh. Using the earlier isolated monster effect.");
                remnantFlesh = Resources.Load<AudioClip>("Effects/HA85/RemnantInhale");
            }
            breathingClose = LungRecording("Close breath", 732, .26f, false);
            breathingFar = LungRecording("Muted breath", 371, .17f, false);
            breathingDelayed = LungRecording("Late breath on the left", 874, .25f, false, .42f);
            breathingExtra = LungRecording("Breath without chest motion", 111, .25f, true);
        }

        private void BuildStethoscope()
        {
            stethoscope = Node("Stethoscope chestpiece", body, Vector3.zero);
            var headpiece = Shape("Steel chestpiece", PrimitiveType.Cylinder, stethoscope.transform, Vector3.zero,
                new Vector3(.071f, .009f, .071f), iron);
            headpiece.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shape("Rubber diaphragm", PrimitiveType.Cylinder, stethoscope.transform, new Vector3(0, 0, -.0097f),
                new Vector3(.058f, .005f, .058f), rubber).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Vector3 previous = new Vector3(0, -.025f, -.008f);
            for (int i = 1; i <= 10; i++)
            {
                float t = i / 10f;
                Vector3 current = new Vector3(-t * (.07f + .06f * t), -.025f - t * .29f, -.008f - t * t * .21f);
                Vector3 span = current - previous;
                Shape("Stethoscope tube", PrimitiveType.Capsule, stethoscope.transform, (previous + current) * .5f,
                    new Vector3(.012f, span.magnitude * .57f, .012f), rubber)
                    .transform.localRotation = Quaternion.FromToRotation(Vector3.up, span);
                previous = current;
            }
            stethoscope.SetActive(false);
        }

        private void ResetListeningExam()
        {
            nextListeningSide = TestSide.Right;
            hearingReplyAt = prematureReplyAt = breathingExtraAt = -1f;
            listeningStarted = -10f;
            hearingGestureAt = -10f;
            trialFinishesAt = -1f;
            trialLockUntil = 0;
            if (stethoscope != null) stethoscope.SetActive(false);
            if (listeningSource != null)
            {
                listeningSource.Stop();
                leftTestSource.Stop();
                rightTestSource.Stop();
            }
        }

        private void QueuePrematureAnswer()
        {
            if (visibleVisitor.Kind != VisitorKind.Human && visibleVisitor.Response != Signal.Typical &&
                ScareAvailable(QuietScare.PrematureAnswer, Time.time))
                prematureReplyAt = Time.time + .92f;
        }

        private void CheckListeningKeys()
        {
            if (!ListeningTestActive) return;
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) PlayListeningTrial(TestSide.Right);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) PlayListeningTrial(TestSide.Left);
        }

        private void PlayListeningTrial(TestSide side)
        {
            if (!ListeningTestActive || !AtCounter() || ListeningBusy) return;
            float now = Time.time;
            CompletePendingListeningTrial(now);
            testedSide = side;
            nextListeningSide = side == TestSide.Right ? TestSide.Left : TestSide.Right;
            if (HearingActive)
            {
                prematureReplyAt = -1;
                RecordHearingTap(now);
                AudioSource source = side == TestSide.Right ? rightTestSource : leftTestSource;
                source.PlayOneShot(hearingTap, .77f);
                hearingReplyAt = now + .47f + PatientDelay;
                trialLockUntil = hearingReplyAt + .38f;
                return;
            }

            listeningStarted = now;
            trialLockUntil = now + 2.05f;
            bool wetCase = visibleVisitor.HasWetInhale;
            TestSide affected = visibleVisitor.AnomalyLeft ? TestSide.Left : TestSide.Right;
            listeningSource.Stop();
            breathingExtraAt = -1f;
            if (wetCase && side == affected)
            {
                // Both phases on this side are entirely organic. Never layer human breath here.
                if (remnantFlesh != null) listeningSource.PlayOneShot(remnantFlesh, .21f);
                trialFinishesAt = trialLockUntil;
                return;
            }

            AudioClip breath = side == TestSide.Right ? breathingClose :
                !wetCase && visibleVisitor.Response == Signal.Delayed ? breathingDelayed : breathingFar;
            listeningSource.PlayOneShot(breath, .91f);
            if (!wetCase && visibleVisitor.Kind != VisitorKind.Human && visibleVisitor.Response != Signal.Typical &&
                TryTakeScare(QuietScare.BreathAfterSilence, now))
            {
                breathingExtraAt = now + 2.03f;
                trialLockUntil = now + 3.05f;
            }
            trialFinishesAt = trialLockUntil;
        }

        private void CompletePendingListeningTrial(float now)
        {
            if (trialFinishesAt < 0 || now < trialFinishesAt) return;
            trialFinishesAt = -1;
            FinishListeningTrial(activeExam, testedSide);
        }

        private void UpdateListeningExam()
        {
            float now = Time.time;
            if (!ListeningTestActive || !AtCounter())
            {
                hearingReplyAt = prematureReplyAt = breathingExtraAt = trialFinishesAt = -1;
                return;
            }

            if (HearingActive)
            {
                if (hearingReplyAt >= 0 && now >= hearingReplyAt)
                {
                    hearingReplyAt = -1;
                    SayHearingReply(EvaluateHearing(testedSide, visibleVisitor.Response), counts: true);
                }
                else if (prematureReplyAt >= 0 && now >= prematureReplyAt)
                {
                    prematureReplyAt = -1;
                    if (TryTakeScare(QuietScare.PrematureAnswer, now))
                        SayHearingReply(HearingReply.Right);
                }
            }
            if (breathingExtraAt >= 0 && now >= breathingExtraAt)
            {
                breathingExtraAt = -1;
                listeningSource.PlayOneShot(breathingExtra, .90f);
            }
            CompletePendingListeningTrial(now);
        }

        private static HearingReply EvaluateHearing(TestSide side, Signal response)
        {
            if (response == Signal.Reversed) return side == TestSide.Right ? HearingReply.Left : HearingReply.Right;
            if (response == Signal.Asymmetric && side == TestSide.Left) return HearingReply.FaintLeft;
            return side == TestSide.Right ? HearingReply.Right : HearingReply.Left;
        }

        private void SayHearingReply(HearingReply reply, bool counts = false)
        {
            hearingGesture = reply;
            hearingGestureAt = Time.time;
            // The player must observe the motion. Never expose the result as text or speech.
            trialLockUntil = hearingGestureAt + 1.65f;
            if (counts) trialFinishesAt = trialLockUntil;
        }

        private float HearingHeadTilt(float now)
        {
            if (!HearingActive) return 0f;
            float age = now - hearingGestureAt;
            float start = hearingGesture == HearingReply.FaintLeft ? .32f : 0f;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, start + .24f, age));
            float release = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(1.05f, 1.55f, age));
            return rise * release * (hearingGesture == HearingReply.Right ? 20f : -20f);
        }

        private void AnimateListeningProp(float now)
        {
            bool pressed = BreathListeningActive && now - listeningStarted < 2.16f;
            stethoscope.SetActive(pressed);
            if (!pressed) return;
            float side = testedSide == TestSide.Right ? -1f : 1f;
            stethoscope.transform.localPosition = new Vector3(side * .112f, 1.385f, -.144f);
        }

        private float ListeningBreath(float now)
        {
            if (!BreathListeningActive) return 0;
            float age = now - listeningStarted;
            if (age > 1.94f || age < .04f) return 0;
            return Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.04f, 1.91f, age));
        }

        private AudioClip LungRecording(string title, int seed, float volume, bool extra, float delay = 0)
        {
            const int rate = 24000;
            int length = (int)(rate * (extra ? .78f : 1.90f));
            var wave = new float[length];
            var rand = new System.Random(seed);
            float low = 0, smooth = 0;
            for (int i = 0; i < wave.Length; i++)
            {
                float t = i / (float)rate;
                float x = Mathf.Clamp01((t - delay) / (wave.Length / (float)rate - delay));
                float raw = (float)rand.NextDouble() * 2f - 1f;
                low = low * .925f + raw * .075f;
                smooth = smooth * .38f + raw * .62f;
                float air = smooth - low;
                float inhale = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.03f, .47f, x));
                float exhale = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.54f, 1f, x));
                float pulse = extra ? Mathf.Sin(x * Mathf.PI) : inhale * .72f + exhale;
                float chest = Mathf.Sin(t * 2f * Mathf.PI * (extra ? 91f : 109f));
                wave[i] = (low * .51f + air * (extra ? .09f : .32f) + chest * .045f) * volume * pulse;
            }
            return MakeClip(title, wave, rate);
        }
    }
}
